using System;
using System.Collections.Generic;

namespace StarGate.Proposals.G057
{
    public enum SocketKind { Inventory, Weapon, Machine, Portal }
    public enum MoveStatus { Ok, NoOp, DuplicateRequest, InvalidInput, CoreNotFound, SocketNotFound, DuplicateCore, TargetOccupied, VersionOverflow }

    public sealed class SocketSpec
    {
        public string Id { get; private set; }
        public SocketKind Kind { get; private set; }
        public int Capacity { get; private set; }
        public SocketSpec(string id, SocketKind kind, int capacity)
        {
            if (string.IsNullOrEmpty(id) || capacity <= 0) throw new ArgumentException("Invalid socket spec.");
            Id = id; Kind = kind; Capacity = capacity;
        }
    }

    public sealed class MoveOp
    {
        public string CoreId { get; private set; }
        public string TargetSocketId { get; private set; }
        public MoveOp(string coreId, string targetSocketId) { CoreId = coreId; TargetSocketId = targetSocketId; }
    }

    public sealed class MoveResult
    {
        public MoveStatus Status { get; private set; }
        public SocketState State { get; private set; }
        public bool Changed { get; private set; }
        public MoveResult(MoveStatus status, SocketState state, bool changed) { Status = status; State = state; Changed = changed; }
    }

    public sealed class SocketState
    {
        internal readonly Dictionary<string, SocketSpec> Sockets;
        internal readonly Dictionary<string, string> CoreToSocket;
        internal readonly HashSet<string> AppliedRequests;
        public int Version { get; private set; }
        public int CoreCount { get { return CoreToSocket.Count; } }

        internal SocketState(int version, Dictionary<string, SocketSpec> sockets, Dictionary<string, string> coreToSocket, HashSet<string> appliedRequests)
        {
            Version = version; Sockets = sockets; CoreToSocket = coreToSocket; AppliedRequests = appliedRequests;
        }

        public static SocketState Create(IEnumerable<SocketSpec> specs, IDictionary<string, string> initialCores, int initialVersion = 0)
        {
            if (specs == null || initialCores == null || initialVersion < 0) throw new ArgumentException("Invalid state.");
            Dictionary<string, SocketSpec> sMap = new Dictionary<string, SocketSpec>(StringComparer.Ordinal);
            Dictionary<string, int> loads = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (SocketSpec spec in specs)
            {
                if (spec == null || sMap.ContainsKey(spec.Id)) throw new ArgumentException("Invalid socket.");
                sMap[spec.Id] = spec; loads[spec.Id] = 0;
            }
            Dictionary<string, string> cMap = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (KeyValuePair<string, string> kv in initialCores)
            {
                if (string.IsNullOrEmpty(kv.Key) || string.IsNullOrEmpty(kv.Value) || !sMap.ContainsKey(kv.Value))
                    throw new ArgumentException("Invalid core.");
                int next = checked(loads[kv.Value] + 1);
                if (next > sMap[kv.Value].Capacity) throw new ArgumentException("Capacity exceeded.");
                loads[kv.Value] = next; cMap[kv.Key] = kv.Value;
            }
            return new SocketState(initialVersion, sMap, cMap, new HashSet<string>(StringComparer.Ordinal));
        }

        public bool TryGetCoreSocket(string coreId, out string socketId)
        {
            socketId = null;
            return !string.IsNullOrEmpty(coreId) && CoreToSocket.TryGetValue(coreId, out socketId);
        }

        public int GetSocketLoad(string socketId)
        {
            int count = 0;
            foreach (string s in CoreToSocket.Values)
                if (string.Equals(s, socketId, StringComparison.Ordinal)) count = checked(count + 1);
            return count;
        }
    }

    public static class SocketMover
    {
        public static MoveResult ApplyBatch(SocketState state, string requestId, IList<MoveOp> ops)
        {
            if (state == null || ops == null || ops.Count == 0) return new MoveResult(MoveStatus.InvalidInput, state, false);
            if (!string.IsNullOrEmpty(requestId) && state.AppliedRequests.Contains(requestId)) return new MoveResult(MoveStatus.DuplicateRequest, state, false);
            if (state.Version == int.MaxValue) return new MoveResult(MoveStatus.VersionOverflow, state, false);
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            bool anyChange = false;
            for (int i = 0; i < ops.Count; i++)
            {
                MoveOp op = ops[i];
                if (op == null || string.IsNullOrEmpty(op.CoreId) || string.IsNullOrEmpty(op.TargetSocketId))
                    return new MoveResult(MoveStatus.InvalidInput, state, false);
                if (!seen.Add(op.CoreId)) return new MoveResult(MoveStatus.DuplicateCore, state, false);
                string src;
                if (!state.CoreToSocket.TryGetValue(op.CoreId, out src)) return new MoveResult(MoveStatus.CoreNotFound, state, false);
                if (!state.Sockets.ContainsKey(op.TargetSocketId)) return new MoveResult(MoveStatus.SocketNotFound, state, false);
                if (!string.Equals(src, op.TargetSocketId, StringComparison.Ordinal)) anyChange = true;
            }
            if (!anyChange) return new MoveResult(MoveStatus.NoOp, state, false);
            Dictionary<string, string> nextMap = new Dictionary<string, string>(state.CoreToSocket, StringComparer.Ordinal);
            Dictionary<string, int> loads = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (string id in state.Sockets.Keys) loads[id] = 0;
            foreach (string s in state.CoreToSocket.Values) loads[s] = checked(loads[s] + 1);
            for (int i = 0; i < ops.Count; i++) loads[nextMap[ops[i].CoreId]]--;
            for (int i = 0; i < ops.Count; i++)
            {
                string dst = ops[i].TargetSocketId;
                int nextLoad = checked(loads[dst] + 1);
                if (nextLoad > state.Sockets[dst].Capacity) return new MoveResult(MoveStatus.TargetOccupied, state, false);
                loads[dst] = nextLoad; nextMap[ops[i].CoreId] = dst;
            }
            HashSet<string> reqs = new HashSet<string>(state.AppliedRequests, StringComparer.Ordinal);
            if (!string.IsNullOrEmpty(requestId)) reqs.Add(requestId);
            return new MoveResult(MoveStatus.Ok, new SocketState(checked(state.Version + 1), state.Sockets, nextMap, reqs), true);
        }
    }
}
