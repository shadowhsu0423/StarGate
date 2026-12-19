using System;
using System.Collections.Generic;

namespace StarGate.Proposals.PortalTransit
{
    public enum TransitState { Idle, LoadingTarget, Arrived, Cancelled, Failed }

    public enum TransitReason
    {
        None, InvalidInput, InsufficientBalance, TargetNotReady,
        Unloaded, PortalDestroyed, PermissionExpired, CancelledByPlayer
    }

    public struct Vec3i
    {
        public int X;
        public int Y;
        public int Z;

        public Vec3i(int x, int y, int z) { X = x; Y = y; Z = z; }
    }

    public sealed class PortalConfig
    {
        public int ChunkSize = 32;
        public int MaxRequestIdLength = 64;
        public int MaxHistory = 256;
        public int MaxCoord = 1000000;
    }

    public sealed class PortalEndpoint
    {
        public int Id;
        public int LinkedId;
        public Vec3i Pos;
        public int SafeOffsetY = 1;
        public bool Intact = true;
        public bool ChunkLoaded = true;
    }

    public sealed class TransitRequest
    {
        public string RequestId;
        public int FromPortalId;
        public int Cost;
        public int PermissionExpiresAtTick;
    }

    public sealed class TransitOutcome
    {
        public TransitState State;
        public TransitReason Reason;
        public Vec3i Position;
        public int Charged;
        public bool Replayed;
    }

    public sealed class PortalTransitMachine
    {
        private readonly PortalConfig _config;
        private readonly Dictionary<int, PortalEndpoint> _portals = new Dictionary<int, PortalEndpoint>();
        private readonly Dictionary<string, TransitOutcome> _history = new Dictionary<string, TransitOutcome>();
        private readonly Queue<string> _historyOrder = new Queue<string>();
        private int _balance;
        private Vec3i _playerPos;
        private TransitState _state = TransitState.Idle;
        private TransitRequest _active;
        private int _activeToId;

        public PortalTransitMachine(PortalConfig config, int initialBalance, Vec3i startPos)
        {
            _config = config ?? new PortalConfig();
            _balance = initialBalance < 0 ? 0 : initialBalance;
            _playerPos = startPos;
        }

        public int Balance { get { return _balance; } }
        public Vec3i PlayerPos { get { return _playerPos; } }
        public TransitState State { get { return _state; } }

        public void RegisterPortal(PortalEndpoint portal) { if (portal != null) _portals[portal.Id] = portal; }
        public void SetPortalIntact(int id, bool intact) { PortalEndpoint p; if (_portals.TryGetValue(id, out p)) p.Intact = intact; }
        public void SetChunkLoaded(int id, bool loaded) { PortalEndpoint p; if (_portals.TryGetValue(id, out p)) p.ChunkLoaded = loaded; }

        public TransitOutcome BeginTransit(TransitRequest req, int nowTick)
        {
            if (req == null || string.IsNullOrEmpty(req.RequestId) || req.RequestId.Length > _config.MaxRequestIdLength || req.Cost < 0)
                return Fail(null, TransitReason.InvalidInput);
            TransitOutcome prev;
            if (_history.TryGetValue(req.RequestId, out prev))
                return new TransitOutcome { State = prev.State, Reason = prev.Reason, Position = prev.Position, Charged = 0, Replayed = true };
            if (_state == TransitState.LoadingTarget) return Fail(null, TransitReason.InvalidInput);
            PortalEndpoint from, to;
            if (!TryGetPair(req.FromPortalId, out from, out to)) return Fail(req.RequestId, TransitReason.InvalidInput);
            _active = req;
            _activeToId = to.Id;
            _state = TransitState.LoadingTarget;
            return Step(nowTick);
        }

        public TransitOutcome Step(int nowTick)
        {
            if (_state != TransitState.LoadingTarget || _active == null)
                return new TransitOutcome { State = _state, Reason = TransitReason.None, Position = _playerPos };
            PortalEndpoint from, to;
            if (!TryGetPair(_active.FromPortalId, out from, out to)) return Fail(_active.RequestId, TransitReason.PortalDestroyed);
            if (nowTick > _active.PermissionExpiresAtTick) return Fail(_active.RequestId, TransitReason.PermissionExpired);
            if (!from.Intact || !to.Intact) return Fail(_active.RequestId, TransitReason.PortalDestroyed);
            if (!from.ChunkLoaded) return Fail(_active.RequestId, TransitReason.Unloaded);
            if (_balance < _active.Cost) return Fail(_active.RequestId, TransitReason.InsufficientBalance);
            if (!to.ChunkLoaded)
                return new TransitOutcome { State = TransitState.LoadingTarget, Reason = TransitReason.TargetNotReady, Position = _playerPos };
            int cost = _active.Cost;
            string reqId = _active.RequestId;
            _balance -= cost;
            _playerPos = new Vec3i(to.Pos.X, to.Pos.Y + to.SafeOffsetY, to.Pos.Z);
            _state = TransitState.Arrived;
            _active = null;
            return Record(reqId, new TransitOutcome { State = TransitState.Arrived, Reason = TransitReason.None, Position = _playerPos, Charged = cost });
        }

        public TransitOutcome Cancel()
        {
            if (_state != TransitState.LoadingTarget || _active == null)
                return new TransitOutcome { State = _state, Reason = TransitReason.None, Position = _playerPos };
            string reqId = _active.RequestId;
            _active = null;
            _state = TransitState.Cancelled;
            return Record(reqId, new TransitOutcome { State = TransitState.Cancelled, Reason = TransitReason.CancelledByPlayer, Position = _playerPos });
        }

        private bool TryGetPair(int fromId, out PortalEndpoint from, out PortalEndpoint to)
        {
            to = null;
            if (!_portals.TryGetValue(fromId, out from) || !_portals.TryGetValue(from.LinkedId, out to)) return false;
            return to.LinkedId == from.Id && InBounds(from.Pos) && InBounds(to.Pos);
        }

        private bool InBounds(Vec3i p)
        {
            int m = _config.MaxCoord;
            return Math.Abs(p.X) <= m && Math.Abs(p.Y) <= m && Math.Abs(p.Z) <= m;
        }

        private TransitOutcome Fail(string reqId, TransitReason reason)
        {
            _active = null;
            _state = TransitState.Failed;
            TransitOutcome o = new TransitOutcome { State = TransitState.Failed, Reason = reason, Position = _playerPos };
            return reqId == null ? o : Record(reqId, o);
        }

        private TransitOutcome Record(string reqId, TransitOutcome outcome)
        {
            if (_config.MaxHistory > 0 && !_history.ContainsKey(reqId))
            {
                while (_historyOrder.Count >= _config.MaxHistory) _history.Remove(_historyOrder.Dequeue());
                _historyOrder.Enqueue(reqId);
                _history[reqId] = outcome;
            }
            return outcome;
        }
    }
}
