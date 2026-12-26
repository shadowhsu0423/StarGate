using System;
using System.Collections.Generic;

namespace StarGate.Business.Loot
{
    public enum DropStep
    {
        Rejected, Started, HitRecorded, DuplicateHit, Spawned, Replay,
        NotReady, RetryPickup, Collected, AlreadyCollected, Busy
    }

    // Single game thread. One guard per run. T is an immutable experiment snapshot.
    public sealed class DropReceipt<T> where T : class
    {
        private readonly HashSet<string> hits = new HashSet<string>(StringComparer.Ordinal);
        private Func<T> roll;
        private bool busy;

        public long Run { get; private set; }
        public string Encounter { get; private set; }
        public int HitCount { get { return hits.Count; } }
        public bool Spawned { get; private set; }
        public bool Collected { get; private set; }
        public T Snapshot { get; private set; }
        public Exception RollError { get; private set; }

        // A repeated start must never reset a collected receipt.
        public DropStep Begin(long run, string encounter, Func<T> experiment)
        {
            if (busy) return DropStep.Busy;
            if (run <= 0 || String.IsNullOrWhiteSpace(encounter) || experiment == null)
                return DropStep.Rejected;
            if (run <= Run) return Matches(run, encounter) ? DropStep.Replay : DropStep.Rejected;
            Run = run;
            Encounter = encounter;
            hits.Clear();
            Spawned = Collected = false;
            Snapshot = null;
            RollError = null;
            roll = experiment;
            return DropStep.Started;
        }

        private bool Matches(long run, string encounter)
        {
            return Run > 0 && Run == run && Encounter == encounter;
        }

        // Use stable event IDs if this layer counts hits.
        public DropStep Hit(long run, string encounter, string hitId)
        {
            if (busy) return DropStep.Busy;
            if (!Matches(run, encounter) || String.IsNullOrWhiteSpace(hitId))
                return DropStep.Rejected;
            if (Spawned) return DropStep.Replay;
            if (!hits.Add(hitId)) return DropStep.DuplicateHit;
            return hits.Count == 7 ? Defeated(run, encounter) : DropStep.HitRecorded;
        }

        // Alternative entry point for an authoritative defeat from B001's seventh hit.
        public DropStep Defeated(long run, string encounter)
        {
            if (busy) return DropStep.Busy;
            if (!Matches(run, encounter)) return DropStep.Rejected;
            if (Spawned) return DropStep.Replay;

            busy = true;
            try
            {
                Snapshot = roll();
                if (Snapshot == null) RollError = new InvalidOperationException("Missing snapshot");
            }
            catch (Exception error)
            {
                // Experiment failure must not remove the base crystal or permit a reroll.
                RollError = error;
            }
            finally
            {
                roll = null;
                busy = false;
            }
            Spawned = true;
            return DropStep.Spawned;
        }

        // canCollect is a precondition, not a request to transfer any inventory.
        public DropStep PickUp(long run, string encounter, bool canCollect)
        {
            if (busy) return DropStep.Busy;
            if (!Matches(run, encounter)) return DropStep.Rejected;
            if (!Spawned) return DropStep.NotReady;
            if (Collected) return DropStep.AlreadyCollected;
            if (!canCollect) return DropStep.RetryPickup;
            Collected = true;
            return DropStep.Collected;
        }
    }
}
