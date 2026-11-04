using System;
using System.Collections.Generic;
using System.Linq;
using QFramework;

namespace CareerQuest
{
    public struct DialogueChanged { }
    public sealed class DialogueSystem : AbstractSystem
    {
        private sealed class Request
        {
            public readonly Queue<DialogueLine> Lines;
            public readonly Action Completed;
            public Request(IEnumerable<DialogueLine> lines, Action completed)
            { Lines = new Queue<DialogueLine>(lines); Completed = completed; }
        }
        private readonly Queue<Request> _pending = new Queue<Request>();
        private Request _current;
        public bool IsActive => _current != null;
        public string CurrentLine { get; private set; } = string.Empty;
        public string CurrentSpeaker { get; private set; } = string.Empty;
        public string CurrentText { get; private set; } = string.Empty;
        protected override void OnInit() { }
        public void Play(IEnumerable<string> lines, Action completed = null)
        {
            if (lines == null) throw new ArgumentNullException(nameof(lines));
            Play(lines.Select(DialogueLine.FromLegacy), completed);
        }
        public void Play(IEnumerable<DialogueLine> lines, Action completed = null)
        {
            if (lines == null) throw new ArgumentNullException(nameof(lines));
            var request = new Request(lines, completed);
            if (IsActive) _pending.Enqueue(request);
            else Begin(request);
        }
        private void Begin(Request request) { _current = request; Advance(); }
        public bool Advance()
        {
            if (_current == null) return false;
            if (_current.Lines.Count > 0)
            {
                var line = _current.Lines.Dequeue();
                CurrentLine = line.ToString();
                CurrentSpeaker = line.Speaker ?? string.Empty;
                CurrentText = line.Text ?? string.Empty;
                this.SendEvent<DialogueChanged>();
                return true;
            }
            Action completed = _current.Completed;
            _current = null;
            CurrentLine = string.Empty;
            CurrentSpeaker = CurrentText = string.Empty;
            this.SendEvent<DialogueChanged>();
            completed?.Invoke();
            if (!IsActive && _pending.Count > 0) Begin(_pending.Dequeue());
            return IsActive;
        }
        // Scene teardown never runs gameplay completion callbacks.
        public void Cancel()
        {
            _pending.Clear();
            _current = null;
            CurrentLine = string.Empty;
            CurrentSpeaker = CurrentText = string.Empty;
            this.SendEvent<DialogueChanged>();
        }
    }
}
