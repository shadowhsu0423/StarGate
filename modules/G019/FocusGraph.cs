using System;
using System.Collections.Generic;

namespace StarGate.Proposals.G019
{
    public enum FocusDir { Up = 0, Down = 1, Left = 2, Right = 3 }

    public sealed class FocusGraph
    {
        private sealed class Node
        {
            public readonly string Id;
            public bool Enabled;
            public readonly string[] Links = new string[4];
            public Node(string id, bool enabled) { Id = id; Enabled = enabled; }
        }

        private sealed class DialogFrame
        {
            public readonly string DialogId;
            public readonly string SavedFocusId;
            public DialogFrame(string dialogId, string savedFocusId) { DialogId = dialogId; SavedFocusId = savedFocusId; }
        }

        private readonly Dictionary<string, Node> _nodes = new Dictionary<string, Node>(StringComparer.Ordinal);
        private readonly List<string> _order = new List<string>();
        private readonly List<DialogFrame> _dialogs = new List<DialogFrame>();
        private readonly int _maxNodes;
        private readonly int _maxDialogDepth;

        public string CurrentId { get; private set; }
        public int NodeCount { get { return _order.Count; } }
        public int DialogDepth { get { return _dialogs.Count; } }

        public FocusGraph(int maxNodes, int maxDialogDepth)
        {
            if (maxNodes <= 0) throw new ArgumentOutOfRangeException("maxNodes");
            if (maxDialogDepth <= 0) throw new ArgumentOutOfRangeException("maxDialogDepth");
            _maxNodes = maxNodes;
            _maxDialogDepth = maxDialogDepth;
        }

        public bool AddNode(string id, bool enabled)
        {
            if (string.IsNullOrWhiteSpace(id) || _order.Count >= _maxNodes || _nodes.ContainsKey(id)) return false;
            _nodes.Add(id, new Node(id, enabled));
            _order.Add(id);
            return true;
        }

        public bool Link(string fromId, FocusDir dir, string toId)
        {
            int d = (int)dir;
            if (d < 0 || d > 3 || fromId == null || toId == null || !_nodes.ContainsKey(fromId) || !_nodes.ContainsKey(toId)) return false;
            _nodes[fromId].Links[d] = toId;
            return true;
        }

        public bool SetFocus(string id)
        {
            Node node;
            if (id == null || !_nodes.TryGetValue(id, out node) || !node.Enabled) return false;
            CurrentId = id;
            return true;
        }

        public bool SetEnabled(string id, bool enabled)
        {
            Node node;
            if (id == null || !_nodes.TryGetValue(id, out node)) return false;
            node.Enabled = enabled;
            if (!enabled && CurrentId == id) CurrentId = FindFirstEnabled();
            return true;
        }

        public bool Move(FocusDir dir)
        {
            int d = (int)dir;
            if (d < 0 || d > 3 || CurrentId == null || !_nodes.ContainsKey(CurrentId)) return false;
            string cursor = CurrentId;
            HashSet<string> visited = new HashSet<string>(StringComparer.Ordinal);
            visited.Add(cursor);
            for (int step = 0; step < _order.Count; step++)
            {
                string nextId = _nodes[cursor].Links[d];
                if (nextId == null || !visited.Add(nextId)) return false;
                Node next;
                if (!_nodes.TryGetValue(nextId, out next)) return false;
                if (next.Enabled) { CurrentId = nextId; return true; }
                cursor = nextId;
            }
            return false;
        }

        public bool PushDialog(string dialogId, string initialFocusId)
        {
            Node target;
            if (string.IsNullOrWhiteSpace(dialogId) || _dialogs.Count >= _maxDialogDepth) return false;
            for (int i = 0; i < _dialogs.Count; i++) if (_dialogs[i].DialogId == dialogId) return false;
            if (initialFocusId == null || !_nodes.TryGetValue(initialFocusId, out target) || !target.Enabled) return false;
            _dialogs.Add(new DialogFrame(dialogId, CurrentId));
            CurrentId = initialFocusId;
            return true;
        }

        public bool PopDialog()
        {
            if (_dialogs.Count == 0) return false;
            int last = _dialogs.Count - 1;
            string saved = _dialogs[last].SavedFocusId;
            _dialogs.RemoveAt(last);
            Node node;
            CurrentId = (saved != null && _nodes.TryGetValue(saved, out node) && node.Enabled) ? saved : FindFirstEnabled();
            return true;
        }

        private string FindFirstEnabled()
        {
            for (int i = 0; i < _order.Count; i++) if (_nodes[_order[i]].Enabled) return _order[i];
            return null;
        }
    }
}
