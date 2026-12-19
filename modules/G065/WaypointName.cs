using System;
using System.Collections.Generic;
using System.Globalization;

namespace StarGate.Proposals.G065
{
    public enum WaypointError
    {
        None = 0, InvalidInput = 1, NotFound = 2, DuplicateId = 3,
        CapacityFull = 4, NameOverflow = 5, InvalidDestination = 6
    }

    public struct WaypointConfig
    {
        public readonly int MaxWaypoints, MaxNameLength, MaxSuffix;
        public WaypointConfig(int maxWaypoints, int maxNameLength, int maxSuffix)
        {
            MaxWaypoints = maxWaypoints < 1 ? 1 : maxWaypoints;
            MaxNameLength = maxNameLength < 1 ? 1 : maxNameLength;
            MaxSuffix = maxSuffix < 2 ? 2 : maxSuffix;
        }
    }

    public struct WaypointEntry
    {
        public readonly int Id, X, Y, Z;
        public readonly string Name;
        public readonly bool DestinationValid;
        public WaypointEntry(int id, string name, int x, int y, int z, bool destinationValid)
        { Id = id; Name = name; X = x; Y = y; Z = z; DestinationValid = destinationValid; }
    }

    public struct WaypointResult
    {
        public readonly bool Ok;
        public readonly WaypointError Error;
        public readonly WaypointEntry Entry;
        public WaypointResult(bool ok, WaypointError error, WaypointEntry entry)
        { Ok = ok; Error = error; Entry = entry; }
    }

    public sealed class WaypointRegistry
    {
        private readonly WaypointConfig _config;
        private readonly Dictionary<int, WaypointEntry> _byId = new Dictionary<int, WaypointEntry>();
        private readonly Dictionary<string, int> _idByName = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        public WaypointRegistry(WaypointConfig config)
        { _config = new WaypointConfig(config.MaxWaypoints, config.MaxNameLength, config.MaxSuffix); }
        public int Count { get { return _byId.Count; } }
        public bool TryGet(int id, out WaypointEntry entry) { return _byId.TryGetValue(id, out entry); }
        public WaypointResult Add(int id, string rawName, int x, int y, int z, bool destinationValid)
        {
            if (id <= 0) return Fail(WaypointError.InvalidInput);
            if (_byId.ContainsKey(id)) return Fail(WaypointError.DuplicateId);
            if (_byId.Count >= _config.MaxWaypoints) return Fail(WaypointError.CapacityFull);
            string resolved;
            WaypointError err = ResolveUniqueName(rawName, -1, out resolved);
            if (err != WaypointError.None) return Fail(err);
            WaypointEntry entry = new WaypointEntry(id, resolved, x, y, z, destinationValid);
            _byId.Add(id, entry); _idByName.Add(resolved, id);
            return new WaypointResult(true, WaypointError.None, entry);
        }
        public WaypointResult Rename(int id, string rawName)
        {
            WaypointEntry cur;
            if (!_byId.TryGetValue(id, out cur)) return Fail(WaypointError.NotFound);
            string resolved;
            WaypointError err = ResolveUniqueName(rawName, id, out resolved);
            if (err != WaypointError.None) return Fail(err);
            WaypointEntry updated = new WaypointEntry(id, resolved, cur.X, cur.Y, cur.Z, cur.DestinationValid);
            if (!StringComparer.OrdinalIgnoreCase.Equals(cur.Name, resolved))
            { _idByName.Remove(cur.Name); _idByName.Add(resolved, id); }
            _byId[id] = updated;
            return new WaypointResult(true, WaypointError.None, updated);
        }
        public WaypointResult SetDestinationValidity(int id, bool isValid)
        {
            WaypointEntry cur;
            if (!_byId.TryGetValue(id, out cur)) return Fail(WaypointError.NotFound);
            return new WaypointResult(true, WaypointError.None, _byId[id] = new WaypointEntry(id, cur.Name, cur.X, cur.Y, cur.Z, isValid));
        }
        public WaypointResult Navigate(int id)
        {
            WaypointEntry cur;
            if (!_byId.TryGetValue(id, out cur)) return Fail(WaypointError.NotFound);
            return cur.DestinationValid ? new WaypointResult(true, WaypointError.None, cur) : new WaypointResult(false, WaypointError.InvalidDestination, cur);
        }
        public WaypointResult Remove(int id)
        {
            WaypointEntry cur;
            if (!_byId.TryGetValue(id, out cur)) return Fail(WaypointError.NotFound);
            _byId.Remove(id); _idByName.Remove(cur.Name);
            return new WaypointResult(true, WaypointError.None, cur);
        }
        private WaypointError ResolveUniqueName(string rawName, int ignoreId, out string resolved)
        {
            resolved = null;
            if (rawName == null) return WaypointError.InvalidInput;
            string trimmed = rawName.Trim();
            if (trimmed.Length == 0 || trimmed.Length > _config.MaxNameLength) return WaypointError.InvalidInput;
            int owner;
            if (!_idByName.TryGetValue(trimmed, out owner) || owner == ignoreId) { resolved = trimmed; return WaypointError.None; }
            for (int n = 2; ; n++)
            {
                string suffix = " (" + n.ToString(CultureInfo.InvariantCulture) + ")";
                int baseLen = _config.MaxNameLength - suffix.Length;
                if (baseLen < 1) return WaypointError.NameOverflow;
                string prefix = trimmed.Length > baseLen ? trimmed.Substring(0, baseLen).TrimEnd() : trimmed;
                if (prefix.Length > 0 && (!_idByName.TryGetValue(prefix + suffix, out owner) || owner == ignoreId))
                { resolved = prefix + suffix; return WaypointError.None; }
                if (n >= _config.MaxSuffix) return WaypointError.NameOverflow;
            }
        }
        private static WaypointResult Fail(WaypointError error) { return new WaypointResult(false, error, default(WaypointEntry)); }
    }
}
