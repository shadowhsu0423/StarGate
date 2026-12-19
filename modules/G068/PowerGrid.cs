using System;
using System.Collections.Generic;

namespace StarGate.Proposals.G068
{
    public enum NodePowerState { Powered, Shortage, Disconnected }

    public sealed class PowerConsumer
    {
        public readonly string Id;
        public readonly int Priority;
        public readonly long Demand;
        public readonly bool IsConnected;
        public PowerConsumer(string id, int priority, long demand, bool isConnected)
        {
            Id = id; Priority = priority; Demand = demand; IsConnected = isConnected;
        }
    }

    public sealed class NodeAllocation
    {
        public readonly string Id;
        public readonly long Allocated;
        public readonly long Deficit;
        public readonly NodePowerState State;
        public NodeAllocation(string id, long allocated, long deficit, NodePowerState state)
        {
            Id = id; Allocated = allocated; Deficit = deficit; State = state;
        }
    }

    public sealed class PowerSnapshot
    {
        public readonly int Revision;
        public readonly long TotalSupply;
        public readonly long TotalDemand;
        public readonly long TotalAllocated;
        public readonly long RemainingSupply;
        public readonly IList<NodeAllocation> Allocations;
        public readonly IList<string> AlertKeys;
        public PowerSnapshot(int revision, long totalSupply, long totalDemand, long totalAllocated,
            long remainingSupply, IList<NodeAllocation> allocations, IList<string> alertKeys)
        {
            Revision = revision; TotalSupply = totalSupply; TotalDemand = totalDemand;
            TotalAllocated = totalAllocated; RemainingSupply = remainingSupply;
            Allocations = allocations; AlertKeys = alertKeys;
        }
    }

    public sealed class PowerGrid
    {
        public long ReserveWarningThreshold { get; private set; }
        public PowerSnapshot Current { get; private set; }

        public PowerGrid(long reserveWarningThreshold)
        {
            if (reserveWarningThreshold < 0) throw new ArgumentOutOfRangeException("reserveWarningThreshold");
            ReserveWarningThreshold = reserveWarningThreshold;
            Current = new PowerSnapshot(0, 0, 0, 0, 0, Array.AsReadOnly(new NodeAllocation[0]), Array.AsReadOnly(new string[0]));
        }

        public bool TryEvaluate(long totalSupply, IList<PowerConsumer> consumers, out PowerSnapshot snapshot, out string errorKey)
        {
            snapshot = null; errorKey = null;
            if (totalSupply < 0 || consumers == null) { errorKey = "power.err.invalid_input"; return false; }
            if (Current.Revision == int.MaxValue) { errorKey = "power.err.overflow"; return false; }
            var seen = new HashSet<string>(StringComparer.Ordinal);
            var ordered = new List<PowerConsumer>(consumers.Count);
            long totalDemand = 0;
            for (int i = 0; i < consumers.Count; i++)
            {
                PowerConsumer c = consumers[i];
                if (c == null || string.IsNullOrEmpty(c.Id) || c.Demand < 0) { errorKey = "power.err.invalid_input"; return false; }
                if (!seen.Add(c.Id)) { errorKey = "power.err.duplicate_id"; return false; }
                if (c.IsConnected)
                {
                    if (c.Demand > long.MaxValue - totalDemand) { errorKey = "power.err.overflow"; return false; }
                    totalDemand += c.Demand;
                }
                ordered.Add(c);
            }
            ordered.Sort(CompareConsumers);
            long remaining = totalSupply, allocatedSum = 0;
            bool hasShortage = false, hasDisconnected = false;
            var allocs = new List<NodeAllocation>(ordered.Count);
            for (int i = 0; i < ordered.Count; i++)
            {
                PowerConsumer c = ordered[i];
                if (!c.IsConnected)
                {
                    hasDisconnected = true;
                    allocs.Add(new NodeAllocation(c.Id, 0, c.Demand, NodePowerState.Disconnected));
                }
                else if (remaining >= c.Demand)
                {
                    remaining -= c.Demand; allocatedSum += c.Demand;
                    allocs.Add(new NodeAllocation(c.Id, c.Demand, 0, NodePowerState.Powered));
                }
                else
                {
                    long given = remaining; remaining = 0; allocatedSum += given; hasShortage = true;
                    allocs.Add(new NodeAllocation(c.Id, given, c.Demand - given, NodePowerState.Shortage));
                }
            }
            var alerts = new List<string>();
            if (hasDisconnected) alerts.Add("power.alert.disconnected");
            if (hasShortage) alerts.Add("power.alert.shortage");
            else if (remaining < ReserveWarningThreshold) alerts.Add("power.alert.low_reserve");
            snapshot = new PowerSnapshot(Current.Revision + 1, totalSupply, totalDemand,
                allocatedSum, remaining, allocs.AsReadOnly(), alerts.AsReadOnly());
            Current = snapshot;
            return true;
        }

        private static int CompareConsumers(PowerConsumer a, PowerConsumer b)
        {
            int cmp = a.Priority.CompareTo(b.Priority);
            return cmp != 0 ? cmp : StringComparer.Ordinal.Compare(a.Id, b.Id);
        }
    }
}
