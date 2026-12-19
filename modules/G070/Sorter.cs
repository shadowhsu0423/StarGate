using System;
using System.Collections.Generic;

namespace StarGate.Proposals.G070
{
    public enum SortStatus { Routed, RoutedToDefault, DuplicateRequest, InvalidInput, OutputNotFound, OutputFull, CycleDetected }

    public sealed class OutputSlot
    {
        public readonly string Id;
        public readonly int Capacity;
        public readonly int Used;
        public OutputSlot(string id, int capacity, int used)
        {
            if (string.IsNullOrEmpty(id) || capacity < 0 || used < 0 || used > capacity) throw new ArgumentException("Invalid slot.");
            Id = id; Capacity = capacity; Used = used;
        }
        public bool CanFit(int amount) { return amount > 0 && (Capacity - Used) >= amount; }
        public OutputSlot WithAdded(int amount) { if (!CanFit(amount)) throw new InvalidOperationException("Overflow or full."); return new OutputSlot(Id, Capacity, Used + amount); }
    }

    public sealed class SorterConfig
    {
        public readonly string NodeId;
        public readonly string DefaultOutputId;
        public readonly bool FallbackToDefaultWhenFull;
        public readonly int MaxHops;
        public readonly Dictionary<string, string> Rules;
        public SorterConfig(string nodeId, string defaultOutputId, bool fallbackToDefaultWhenFull, int maxHops, Dictionary<string, string> rules)
        {
            if (string.IsNullOrEmpty(nodeId) || maxHops <= 0) throw new ArgumentException("Invalid config.");
            NodeId = nodeId; DefaultOutputId = defaultOutputId ?? string.Empty;
            FallbackToDefaultWhenFull = fallbackToDefaultWhenFull; MaxHops = maxHops;
            Rules = rules != null ? new Dictionary<string, string>(rules, StringComparer.Ordinal) : new Dictionary<string, string>(StringComparer.Ordinal);
        }
    }

    public sealed class SortRequest
    {
        public readonly string RequestId;
        public readonly string ItemKey;
        public readonly int Amount;
        public readonly string[] VisitedNodes;
        public SortRequest(string requestId, string itemKey, int amount, string[] visitedNodes)
        {
            RequestId = requestId ?? string.Empty; ItemKey = itemKey ?? string.Empty;
            Amount = amount; VisitedNodes = visitedNodes ?? new string[0];
        }
    }

    public sealed class SortResult
    {
        public readonly SortStatus Status;
        public readonly string TargetOutputId;
        public readonly int RoutedAmount;
        public SortResult(SortStatus status, string targetOutputId, int routedAmount)
        {
            Status = status; TargetOutputId = targetOutputId ?? string.Empty; RoutedAmount = routedAmount;
        }
    }

    public sealed class ItemSorter
    {
        private readonly SorterConfig _config;
        private readonly Dictionary<string, OutputSlot> _outputs;
        private readonly HashSet<string> _processedIds;
        public ItemSorter(SorterConfig config, IEnumerable<OutputSlot> outputs)
        {
            if (config == null || outputs == null) throw new ArgumentNullException("config");
            _config = config;
            _outputs = new Dictionary<string, OutputSlot>(StringComparer.Ordinal);
            foreach (OutputSlot slot in outputs)
            {
                if (slot == null || _outputs.ContainsKey(slot.Id)) throw new ArgumentException("Invalid or duplicate slot.");
                _outputs.Add(slot.Id, slot);
            }
            _processedIds = new HashSet<string>(StringComparer.Ordinal);
        }

        public OutputSlot GetOutput(string outputId) { OutputSlot s; return outputId != null && _outputs.TryGetValue(outputId, out s) ? s : null; }
        public bool SetOutput(OutputSlot slot) { if (slot == null || !_outputs.ContainsKey(slot.Id)) return false; _outputs[slot.Id] = slot; return true; }

        public SortResult Route(SortRequest request)
        {
            if (request == null || string.IsNullOrEmpty(request.ItemKey) || request.Amount <= 0) return new SortResult(SortStatus.InvalidInput, string.Empty, 0);
            if (!string.IsNullOrEmpty(request.RequestId) && _processedIds.Contains(request.RequestId)) return new SortResult(SortStatus.DuplicateRequest, string.Empty, 0);
            if (request.VisitedNodes.Length >= _config.MaxHops || ContainsNode(request.VisitedNodes, _config.NodeId)) return new SortResult(SortStatus.CycleDetected, string.Empty, 0);
            string mappedId;
            bool hasRule = _config.Rules.TryGetValue(request.ItemKey, out mappedId) && !string.IsNullOrEmpty(mappedId);
            string primaryId = hasRule ? mappedId : _config.DefaultOutputId;
            string chosenId; SortStatus status;
            if (!TryPickTarget(primaryId, request.Amount, request.VisitedNodes, !hasRule, out chosenId, out status))
            {
                bool canFallback = hasRule && status == SortStatus.OutputFull && _config.FallbackToDefaultWhenFull && !string.Equals(primaryId, _config.DefaultOutputId, StringComparison.Ordinal);
                if (!canFallback || !TryPickTarget(_config.DefaultOutputId, request.Amount, request.VisitedNodes, true, out chosenId, out status)) return new SortResult(status, string.Empty, 0);
            }
            _outputs[chosenId] = _outputs[chosenId].WithAdded(request.Amount);
            if (!string.IsNullOrEmpty(request.RequestId)) _processedIds.Add(request.RequestId);
            return new SortResult(status, chosenId, request.Amount);
        }

        private bool TryPickTarget(string targetId, int amount, string[] visited, bool isDefault, out string chosenId, out SortStatus status)
        {
            chosenId = string.Empty;
            if (string.IsNullOrEmpty(targetId)) { status = SortStatus.OutputNotFound; return false; }
            if (string.Equals(targetId, _config.NodeId, StringComparison.Ordinal) || ContainsNode(visited, targetId)) { status = SortStatus.CycleDetected; return false; }
            OutputSlot slot;
            if (!_outputs.TryGetValue(targetId, out slot)) { status = SortStatus.OutputNotFound; return false; }
            if (!slot.CanFit(amount)) { status = SortStatus.OutputFull; return false; }
            chosenId = targetId; status = isDefault ? SortStatus.RoutedToDefault : SortStatus.Routed; return true;
        }

        private static bool ContainsNode(string[] nodes, string id) { for (int i = 0; i < nodes.Length; i++) if (string.Equals(nodes[i], id, StringComparison.Ordinal)) return true; return false; }
    }
}
