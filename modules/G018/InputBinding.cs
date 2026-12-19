using System;
using System.Collections.Generic;

namespace StarGate.Proposals.G018
{
    public enum ConflictPolicy { Reject, Swap, UnbindExisting }

    public enum BindingError { None, InvalidConfig, InvalidAction, InvalidInput, LimitExceeded, DuplicateConflict, UnknownAction }

    public sealed class BindingResult
    {
        public bool Success { get; private set; }
        public BindingError Error { get; private set; }
        public InputBindingState State { get; private set; }
        public string ConflictingAction { get; private set; }

        internal BindingResult(bool ok, BindingError err, InputBindingState state, string conflict) { Success = ok; Error = err; State = state; ConflictingAction = conflict; }
    }

    public sealed class InputBindingState
    {
        private readonly Dictionary<string, string> _defaults;
        private readonly Dictionary<string, string> _bindings;
        private readonly int _maxBindings;

        public int Count { get { return _bindings.Count; } }
        public int MaxBindings { get { return _maxBindings; } }

        private InputBindingState(Dictionary<string, string> defaults, Dictionary<string, string> bindings, int maxBindings) { _defaults = defaults; _bindings = bindings; _maxBindings = maxBindings; }

        public static BindingResult Create(IDictionary<string, string> defaults, int maxBindings)
        {
            if (defaults == null || maxBindings <= 0) { return Fail(BindingError.InvalidConfig, null, null); }
            if (defaults.Count > maxBindings) { return Fail(BindingError.LimitExceeded, null, null); }
            Dictionary<string, string> defCopy = new Dictionary<string, string>(StringComparer.Ordinal);
            HashSet<string> used = new HashSet<string>(StringComparer.Ordinal);
            foreach (KeyValuePair<string, string> kv in defaults)
            {
                if (!IsValidKey(kv.Key)) { return Fail(BindingError.InvalidAction, null, null); }
                if (!IsValidKey(kv.Value)) { return Fail(BindingError.InvalidInput, null, null); }
                if (!used.Add(kv.Value)) { return Fail(BindingError.DuplicateConflict, null, kv.Key); }
                defCopy[kv.Key] = kv.Value;
            }
            return Ok(new InputBindingState(defCopy, new Dictionary<string, string>(defCopy, StringComparer.Ordinal), maxBindings), null);
        }

        public string GetInput(string action)
        {
            string val;
            return action != null && _bindings.TryGetValue(action, out val) ? val : string.Empty;
        }

        public string GetAction(string input)
        {
            if (!IsValidKey(input)) { return string.Empty; }
            foreach (KeyValuePair<string, string> kv in _bindings)
            {
                if (string.Equals(kv.Value, input, StringComparison.Ordinal)) { return kv.Key; }
            }
            return string.Empty;
        }

        public BindingResult Rebind(string action, string input, ConflictPolicy policy)
        {
            if (!IsValidKey(action)) { return Fail(BindingError.InvalidAction, this, null); }
            if (!IsValidKey(input)) { return Fail(BindingError.InvalidInput, this, null); }
            string current;
            if (!_bindings.TryGetValue(action, out current)) { return Fail(BindingError.UnknownAction, this, null); }
            if (string.Equals(current, input, StringComparison.Ordinal)) { return Ok(this, null); }
            string other = GetAction(input);
            if (other.Length > 0 && policy == ConflictPolicy.Reject) { return Fail(BindingError.DuplicateConflict, this, other); }
            Dictionary<string, string> next = new Dictionary<string, string>(_bindings, StringComparer.Ordinal);
            if (other.Length > 0) { next[other] = policy == ConflictPolicy.Swap ? current : string.Empty; }
            next[action] = input;
            return Ok(new InputBindingState(_defaults, next, _maxBindings), other.Length > 0 ? other : null);
        }

        public BindingResult Unbind(string action)
        {
            if (!IsValidKey(action)) { return Fail(BindingError.InvalidAction, this, null); }
            string current;
            if (!_bindings.TryGetValue(action, out current)) { return Fail(BindingError.UnknownAction, this, null); }
            if (current.Length == 0) { return Ok(this, null); }
            Dictionary<string, string> next = new Dictionary<string, string>(_bindings, StringComparer.Ordinal);
            next[action] = string.Empty;
            return Ok(new InputBindingState(_defaults, next, _maxBindings), null);
        }

        public BindingResult ResetAction(string action, ConflictPolicy policy)
        {
            if (!IsValidKey(action)) { return Fail(BindingError.InvalidAction, this, null); }
            string defInput;
            if (!_defaults.TryGetValue(action, out defInput)) { return Fail(BindingError.UnknownAction, this, null); }
            return Rebind(action, defInput, policy);
        }

        public BindingResult ResetAll() { return Ok(new InputBindingState(_defaults, new Dictionary<string, string>(_defaults, StringComparer.Ordinal), _maxBindings), null); }

        private static bool IsValidKey(string key) { return !string.IsNullOrEmpty(key) && key.Trim().Length == key.Length && key.Length <= 64; }
        private static BindingResult Ok(InputBindingState s, string c) { return new BindingResult(true, BindingError.None, s, c); }
        private static BindingResult Fail(BindingError e, InputBindingState s, string c) { return new BindingResult(false, e, s, c); }
    }
}
