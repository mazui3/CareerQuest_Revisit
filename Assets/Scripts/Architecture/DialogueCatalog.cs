using System;
using System.Collections.Generic;
using QFramework;

namespace CareerQuest
{
    [Serializable]
    public struct DialogueLine
    {
        public string Speaker;
        public string Text;
        public override string ToString() => string.IsNullOrEmpty(Speaker) ? Text : Speaker + ": " + Text;
        public static DialogueLine FromLegacy(string line)
        {
            line = line ?? string.Empty;
            int colon = line.IndexOf(':');
            if (colon > 0 && colon < 24 && !line.StartsWith("New skill acquired:", StringComparison.Ordinal))
                return new DialogueLine { Speaker = line.Substring(0, colon), Text = line.Substring(colon + 1).TrimStart() };
            return new DialogueLine { Speaker = string.Empty, Text = line };
        }
    }
    [Serializable]
    public sealed class DialogueEntry
    {
        public string Id;
        public DialogueLine[] Lines;
    }
    public interface IDialogueCatalog : IUtility { DialogueLine[] Get(string id); }
    public sealed class DialogueCatalog : IDialogueCatalog
    {
        private readonly Dictionary<string, DialogueLine[]> _entries = new Dictionary<string, DialogueLine[]>();
        public DialogueCatalog(IEnumerable<DialogueEntry> entries)
        {
            foreach (var entry in entries)
            {
                if (entry == null || string.IsNullOrEmpty(entry.Id) || entry.Lines == null || _entries.ContainsKey(entry.Id))
                    throw new ArgumentException("Dialogue IDs must be unique and contain lines.");
                _entries.Add(entry.Id, entry.Lines);
            }
        }
        public DialogueLine[] Get(string id)
        {
            if (!_entries.TryGetValue(id, out var lines)) throw new ArgumentException("Dialogue not found: " + id);
            return lines;
        }
    }
    public sealed class PlayConfiguredDialogueCommand : AbstractCommand
    {
        private readonly string _id;
        private readonly Action _completed;
        public PlayConfiguredDialogueCommand(string id, Action completed = null) { _id = id; _completed = completed; }
        protected override void OnExecute() => this.GetSystem<DialogueSystem>().Play(this.GetUtility<IDialogueCatalog>().Get(_id), _completed);
    }
}
