using System;
using System.Collections.Generic;
using QFramework;

namespace CareerQuest
{
    public sealed class NewGameCommand : AbstractCommand
    {
        protected override void OnExecute()
        {
            this.GetSystem<LevelFlowSystem>().StartNewGame();
        }
    }
    public sealed class CollectItemCommand : AbstractCommand
    {
        private readonly ItemId _item;
        private readonly bool _collected;
        public CollectItemCommand(ItemId item, bool collected = true) { _item = item; _collected = collected; }
        protected override void OnExecute() => this.GetModel<GameSessionModel>().SetItem(_item, _collected);
    }
    public sealed class UnlockAbilityCommand : AbstractCommand
    {
        private readonly AbilityId _ability;
        public UnlockAbilityCommand(AbilityId ability) => _ability = ability;
        protected override void OnExecute() => this.GetModel<GameSessionModel>().Unlock(_ability);
    }
    public sealed class RecordAbilityUseCommand : AbstractCommand
    {
        private readonly AbilityId _ability;
        public RecordAbilityUseCommand(AbilityId ability) => _ability = ability;
        protected override void OnExecute() => this.GetModel<GameSessionModel>().RecordUse(_ability);
    }
    public sealed class PlayDialogueCommand : AbstractCommand
    {
        private readonly IEnumerable<string> _lines;
        private readonly Action _completed;
        public PlayDialogueCommand(IEnumerable<string> lines, Action completed = null) { _lines = lines; _completed = completed; }
        protected override void OnExecute() => this.GetSystem<DialogueSystem>().Play(_lines, _completed);
    }
    public sealed class AdvanceDialogueCommand : AbstractCommand
    {
        protected override void OnExecute() => this.GetSystem<DialogueSystem>().Advance();
    }
    public enum TimerOperation { BeginLevel, BeginScene, Play, Pause }
    public sealed class ControlTimerCommand : AbstractCommand
    {
        private readonly TimerOperation _operation;
        private readonly float? _remaining;
        public ControlTimerCommand(TimerOperation operation, float? remaining = null) { _operation = operation; _remaining = remaining; }
        protected override void OnExecute()
        {
            var timer = this.GetSystem<LevelTimerSystem>();
            switch (_operation)
            {
                case TimerOperation.BeginLevel: timer.BeginLevel(_remaining ?? this.GetSystem<LevelFlowSystem>().StartingSeconds); break;
                case TimerOperation.BeginScene: timer.BeginScene(_remaining ?? this.GetSystem<LevelFlowSystem>().StartingSeconds); break;
                case TimerOperation.Play: timer.Play(); break;
                case TimerOperation.Pause: timer.Pause(); break;
            }
        }
    }
}
