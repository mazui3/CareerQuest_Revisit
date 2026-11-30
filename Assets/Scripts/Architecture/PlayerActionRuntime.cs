using System;
using System.Collections.Generic;

namespace CareerQuest
{
    public enum ActionMovementRequirement { Any, Stationary, Moving }
    public enum ActionEndReason { Completed, Cancelled, Collision }

    // Immutable settings copied from content; execution state never lives in an asset/model.
    public sealed class ActionDefinition
    {
        public float Duration { get; }
        public float EffectDelay { get; }
        public float Cooldown { get; }
        public ActionMovementRequirement Movement { get; }
        public bool BlocksMovement { get; }
        public bool BlocksJump { get; }

        public ActionDefinition(float duration, float effectDelay, float cooldown,
            ActionMovementRequirement movement, bool blocksMovement = true, bool blocksJump = true)
        {
            Duration = NonNegative(duration);
            EffectDelay = Math.Min(Duration, NonNegative(effectDelay));
            Cooldown = NonNegative(cooldown);
            Movement = movement;
            BlocksMovement = blocksMovement;
            BlocksJump = blocksJump;
        }

        private static float NonNegative(float value) =>
            float.IsNaN(value) || float.IsInfinity(value) ? 0 : Math.Max(0, value);
    }

    public struct ActionContext
    {
        public bool GameplayEnabled, Unlocked, Blocked, Moving;
        public ActionContext(bool gameplayEnabled, bool unlocked, bool blocked, bool moving)
        {
            GameplayEnabled = gameplayEnabled;
            Unlocked = unlocked;
            Blocked = blocked;
            Moving = moving;
        }
    }

    public sealed class ActionExecution
    {
        public AbilityId Id { get; }
        public ActionDefinition Definition { get; }
        public float StartedAt { get; }
        public bool EffectApplied { get; internal set; }
        internal ActionExecution(AbilityId id, ActionDefinition definition, float now)
        { Id = id; Definition = definition; StartedAt = now; }
    }

    // One instance per actor. Cooldown starts on acceptance, independently of execution duration.
    public sealed class PlayerActionRuntime
    {
        private sealed class ActionState
        {
            public ActionDefinition Definition;
            public bool Enabled;
            public float CooldownUntil;
        }

        private readonly Dictionary<AbilityId, ActionState> _actions = new Dictionary<AbilityId, ActionState>();
        public ActionExecution Current { get; private set; }
        public bool IsPerforming => Current != null;
        public bool BlocksMovement => Current != null && Current.Definition.BlocksMovement;
        public bool BlocksJump => Current != null && Current.Definition.BlocksJump;
        public event Action<ActionExecution> Started;
        public event Action<ActionExecution> Effect;
        public event Action<ActionExecution, ActionEndReason> Finished;

        public void Register(AbilityId id, ActionDefinition definition)
        {
            if (definition == null) throw new ArgumentNullException(nameof(definition));
            if (_actions.ContainsKey(id)) throw new InvalidOperationException("Duplicate action: " + id);
            _actions.Add(id, new ActionState { Definition = definition });
        }

        public void SetEnabled(AbilityId id, bool enabled)
        {
            if (!_actions.TryGetValue(id, out var state)) return;
            state.Enabled = enabled;
            if (!enabled && Current != null && Current.Id == id) Cancel();
        }

        public float CooldownRemaining(AbilityId id, float now) =>
            _actions.TryGetValue(id, out var state) ? Math.Max(0, state.CooldownUntil - now) : 0;

        public bool CanPerform(AbilityId id, ActionContext context, float now, bool ignoreMovementRestriction = false)
        {
            if (IsPerforming || !context.GameplayEnabled || !context.Unlocked || context.Blocked ||
                !_actions.TryGetValue(id, out var state) || !state.Enabled || now < state.CooldownUntil) return false;
            return ignoreMovementRestriction || state.Definition.Movement == ActionMovementRequirement.Any ||
                (state.Definition.Movement == ActionMovementRequirement.Moving ? context.Moving : !context.Moving);
        }

        public bool TryPerform(AbilityId id, ActionContext context, float now, bool ignoreMovementRestriction = false)
        {
            if (!CanPerform(id, context, now, ignoreMovementRestriction)) return false;
            var state = _actions[id];
            var execution = new ActionExecution(id, state.Definition, now);
            Current = execution;
            state.CooldownUntil = now + state.Definition.Cooldown;
            Started?.Invoke(execution);
            // Start callbacks can cancel/reset or even start another action.
            if (ReferenceEquals(Current, execution)) Tick(now);
            return true;
        }

        public void Tick(float now, bool allowCompletion = true)
        {
            var execution = Current;
            if (execution == null) return;
            float elapsed = now - execution.StartedAt;
            if (!execution.EffectApplied && elapsed >= execution.Definition.EffectDelay)
            {
                execution.EffectApplied = true;
                Effect?.Invoke(execution);
            }
            if (allowCompletion && ReferenceEquals(Current, execution) && elapsed >= execution.Definition.Duration)
                End(execution, ActionEndReason.Completed);
        }

        public void Cancel(ActionEndReason reason = ActionEndReason.Cancelled)
        {
            if (Current != null) End(Current, reason);
        }

        private void End(ActionExecution execution, ActionEndReason reason)
        {
            Current = null;
            Finished?.Invoke(execution, reason);
        }

        public void Reset(bool clearAvailability = true)
        {
            foreach (var state in _actions.Values)
            {
                if (clearAvailability) state.Enabled = false;
                state.CooldownUntil = 0;
            }
            Cancel();
        }
    }
}
