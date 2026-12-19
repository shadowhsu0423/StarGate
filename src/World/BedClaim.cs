using System;
using System.Collections.Generic;

namespace StarGate.Proposals.G049
{
    public struct GridPos
    {
        public readonly int X, Y, Z;
        public GridPos(int x, int y, int z) { X = x; Y = y; Z = z; }
        public bool SameAs(GridPos o) { return X == o.X && Y == o.Y && Z == o.Z; }
        public static bool TryOffset(GridPos o, int dx, int dy, int dz, out GridPos r)
        {
            long nx = (long)o.X + dx, ny = (long)o.Y + dy, nz = (long)o.Z + dz;
            if (nx < int.MinValue || nx > int.MaxValue || ny < int.MinValue || ny > int.MaxValue || nz < int.MinValue || nz > int.MaxValue) { r = o; return false; }
            r = new GridPos((int)nx, (int)ny, (int)nz); return true;
        }
    }
    public enum ClaimError { None, InvalidInput, BedNotFound, BedBroken, BedOccupied, BedConflict }
    public enum RespawnSource { None, BoundBed, NearbyFallback, WorldOrigin }
    public sealed class BedClaimConfig
    {
        public readonly int ChunkSize, FallbackRadius, MaxVerticalOffset;
        public readonly GridPos WorldOrigin;
        public BedClaimConfig(int chunkSize, int fallbackRadius, int maxVerticalOffset, GridPos worldOrigin)
        { ChunkSize = chunkSize; FallbackRadius = fallbackRadius; MaxVerticalOffset = maxVerticalOffset; WorldOrigin = worldOrigin; }
        public bool IsValid() { return ChunkSize > 0 && FallbackRadius >= 0 && FallbackRadius <= 32 && MaxVerticalOffset >= 0 && MaxVerticalOffset <= 16; }
    }
    public struct BedRecord
    {
        public readonly string BedId, OwnerId;
        public readonly GridPos Pos;
        public readonly bool IsIntact;
        public BedRecord(string bedId, GridPos pos, bool isIntact, string ownerId) { BedId = bedId; Pos = pos; IsIntact = isIntact; OwnerId = ownerId; }
    }
    public struct RespawnResult
    {
        public readonly bool Ok;
        public readonly GridPos Pos;
        public readonly RespawnSource Source;
        public readonly string ReasonKey;
        public RespawnResult(bool ok, GridPos pos, RespawnSource source, string reasonKey) { Ok = ok; Pos = pos; Source = source; ReasonKey = reasonKey; }
    }
    public sealed class BedClaimMachine
    {
        private readonly BedClaimConfig _cfg;
        private readonly Dictionary<string, BedRecord> _beds = new Dictionary<string, BedRecord>();
        private readonly Dictionary<string, string> _ownerBed = new Dictionary<string, string>();
        private readonly Dictionary<string, GridPos> _lastPos = new Dictionary<string, GridPos>();
        public BedClaimMachine(BedClaimConfig config)
        { if (config == null || !config.IsValid()) throw new ArgumentException("invalid config", "config"); _cfg = config; }
        public ClaimError RegisterBed(string bedId, GridPos pos)
        {
            if (string.IsNullOrWhiteSpace(bedId)) return ClaimError.InvalidInput;
            BedRecord cur;
            if (_beds.TryGetValue(bedId, out cur)) return cur.IsIntact && cur.Pos.SameAs(pos) ? ClaimError.None : ClaimError.BedConflict;
            _beds[bedId] = new BedRecord(bedId, pos, true, null);
            return ClaimError.None;
        }
        public ClaimError ClaimBed(string ownerId, string bedId)
        {
            if (string.IsNullOrWhiteSpace(ownerId) || string.IsNullOrWhiteSpace(bedId)) return ClaimError.InvalidInput;
            BedRecord t;
            if (!_beds.TryGetValue(bedId, out t)) return ClaimError.BedNotFound;
            if (!t.IsIntact) return ClaimError.BedBroken;
            if (t.OwnerId == ownerId) return ClaimError.None;
            if (t.OwnerId != null) return ClaimError.BedOccupied;
            string prevId;
            if (_ownerBed.TryGetValue(ownerId, out prevId) && prevId != bedId)
            {
                BedRecord p = _beds[prevId];
                _beds[prevId] = new BedRecord(p.BedId, p.Pos, p.IsIntact, null);
            }
            _beds[bedId] = new BedRecord(t.BedId, t.Pos, true, ownerId);
            _ownerBed[ownerId] = bedId;
            _lastPos[ownerId] = t.Pos;
            return ClaimError.None;
        }
        public ClaimError DestroyBed(string bedId)
        {
            if (string.IsNullOrWhiteSpace(bedId)) return ClaimError.InvalidInput;
            BedRecord t;
            if (!_beds.TryGetValue(bedId, out t)) return ClaimError.BedNotFound;
            if (!t.IsIntact) return ClaimError.None;
            if (t.OwnerId != null) _ownerBed.Remove(t.OwnerId);
            _beds[bedId] = new BedRecord(t.BedId, t.Pos, false, null);
            return ClaimError.None;
        }
        public bool TryGetBoundBed(string ownerId, out BedRecord record)
        {
            string bedId;
            if (!string.IsNullOrWhiteSpace(ownerId) && _ownerBed.TryGetValue(ownerId, out bedId)) return _beds.TryGetValue(bedId, out record);
            record = default(BedRecord); return false;
        }
        public RespawnResult ResolveRespawn(string ownerId, Func<GridPos, bool> isSafe)
        {
            if (string.IsNullOrWhiteSpace(ownerId) || isSafe == null) return new RespawnResult(false, _cfg.WorldOrigin, RespawnSource.None, "respawn.error.invalid_input");
            BedRecord bound;
            GridPos spot, last;
            if (TryGetBoundBed(ownerId, out bound) && bound.IsIntact)
            {
                if (isSafe(bound.Pos)) return new RespawnResult(true, bound.Pos, RespawnSource.BoundBed, "respawn.bed.bound");
                if (TryFindNearby(bound.Pos, isSafe, out spot)) return new RespawnResult(true, spot, RespawnSource.NearbyFallback, "respawn.fallback.bed_blocked");
            }
            else if (_lastPos.TryGetValue(ownerId, out last))
            {
                if (isSafe(last)) return new RespawnResult(true, last, RespawnSource.NearbyFallback, "respawn.fallback.bed_broken");
                if (TryFindNearby(last, isSafe, out spot)) return new RespawnResult(true, spot, RespawnSource.NearbyFallback, "respawn.fallback.bed_broken");
            }
            if (isSafe(_cfg.WorldOrigin)) return new RespawnResult(true, _cfg.WorldOrigin, RespawnSource.WorldOrigin, "respawn.fallback.origin");
            if (TryFindNearby(_cfg.WorldOrigin, isSafe, out spot)) return new RespawnResult(true, spot, RespawnSource.WorldOrigin, "respawn.fallback.origin_nearby");
            return new RespawnResult(false, _cfg.WorldOrigin, RespawnSource.None, "respawn.error.no_safe_spot");
        }
        private bool TryFindNearby(GridPos center, Func<GridPos, bool> isSafe, out GridPos found)
        {
            for (int r = 1; r <= _cfg.FallbackRadius; r++)
                for (int s = 0; s <= _cfg.MaxVerticalOffset * 2; s++)
                {
                    int dy = (s % 2 == 0) ? (s / 2) : -((s + 1) / 2);
                    for (int dx = -r; dx <= r; dx++)
                        for (int dz = -r; dz <= r; dz++)
                        {
                            if (Math.Abs(dx) != r && Math.Abs(dz) != r) continue;
                            GridPos c;
                            if (GridPos.TryOffset(center, dx, dy, dz, out c) && isSafe(c)) { found = c; return true; }
                        }
                }
            found = center; return false;
        }
    }
}
