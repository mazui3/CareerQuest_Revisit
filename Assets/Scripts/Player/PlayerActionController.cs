using System;
using System.Collections.Generic;
using CareerQuest;
using QFramework;
using UnityEngine;

[Serializable]
public sealed class PlayerActionSettings
{
    public PlayerActionDefinition Sneeze;
    public PlayerActionDefinition Wave;
    public PlayerActionDefinition Dash;
    public PlayerActionDefinition Bow;
    public float HorizontalDashForce = 10;
    public float VerticalDashForce = 10;
}

public sealed class PlayerActionController
{
    private readonly PlayerActionRuntime _runtime = new PlayerActionRuntime();
    private readonly Dictionary<AbilityId, PlayerAction> _actions = new Dictionary<AbilityId, PlayerAction>();
    private readonly PlayerController _player;
    private Animator _actionAnimator;
    private string _animationBool;
    private string _animationTrigger;
    public bool IsPerformingAction => _runtime.IsPerforming;
    public AbilityId? CurrentAction => _runtime.Current?.Id;
    public bool BlocksMovement => _runtime.BlocksMovement;
    public bool BlocksJump => _runtime.BlocksJump;
    public bool IsBowing
    {
        get
        {
            // Cover input acceptance before the Animator updates, and the full
            // visible bow/held pose even if action timing or playback speed changes.
            if (IsPerforming(AbilityId.Bow)) return true;
            var animator = _player.Appearance.CurrentAnimator;
            if (animator == null || !animator.isActiveAndEnabled) return false;
            if (IsBowState(animator.GetCurrentAnimatorStateInfo(0))) return true;
            return animator.IsInTransition(0) && IsBowState(animator.GetNextAnimatorStateInfo(0));
        }
    }

    private static bool IsBowState(AnimatorStateInfo state) =>
        state.IsName("Player_Bowing") || state.IsName("Player_BowingIdle");

    internal PlayerActionController(PlayerController player, PlayerActionSettings settings)
    {
        _player = player;
        Register(new PlayerSneeze(player, settings.Sneeze));
        Register(new PlayerWave(player, settings.Wave));
        Register(new PlayerBow(player, settings.Bow));
        Register(new PlayerDash(player, settings.Dash, settings.HorizontalDashForce, settings.VerticalDashForce));
        _runtime.Started += OnStarted;
        _runtime.Effect += OnEffect;
        _runtime.Finished += OnFinished;
    }

    private void Register(PlayerAction action)
    {
        var definition = action.CreateDefinition();
        if (definition == null) return;
        _actions.Add(action.Id, action);
        _runtime.Register(action.Id, definition);
    }

    private ActionContext Context(AbilityId id) => new ActionContext(
        _player.GameplayEnabled,
        CareerQuestArchitecture.Interface.GetModel<GameSessionModel>().IsUnlocked(id),
        _player.AbilityStatus.IsBlocked, _player.Movement.HasMoveInput);

    public bool CanPerform(AbilityId id, bool ignoreMovementRestriction = false) =>
        _player != null && _player.isActiveAndEnabled && _actions.ContainsKey(id) &&
        _runtime.CanPerform(id, Context(id), Time.time, ignoreMovementRestriction ||
            (id == AbilityId.Dash && _player.Movement.UsesWalkableArea));

    public bool TryPerform(AbilityId id, bool ignoreMovementRestriction = false) =>
        CanPerform(id, ignoreMovementRestriction) && _runtime.TryPerform(id, Context(id), Time.time,
            ignoreMovementRestriction || (id == AbilityId.Dash && _player.Movement.UsesWalkableArea));

    public bool IsPerforming(AbilityId id) => CurrentAction == id;
    internal bool IsCurrent(ActionExecution execution) => ReferenceEquals(_runtime.Current, execution);
    public float CooldownRemaining(AbilityId id) => _runtime.CooldownRemaining(id, Time.time);

    public void SetEnabled(AbilityId id, bool enabled)
    {
        if (!_actions.ContainsKey(id)) return;
        _runtime.SetEnabled(id, enabled);
        if (enabled) CareerQuestArchitecture.Interface.SendCommand(new UnlockAbilityCommand(id));
    }

    public void Cancel(AbilityId id, ActionEndReason reason = ActionEndReason.Cancelled)
    { if (IsPerforming(id)) _runtime.Cancel(reason); }
    public void CancelCurrent() => _runtime.Cancel();

    internal void Tick()
    {
        // Input/dialogue locks prevent new actions; accepted tutorial effects still finish.
        SynchronizeAnimation();
        _runtime.Tick(Time.time, !_player.Movement.IsDashFlying);
    }

    private void OnStarted(ActionExecution execution)
    {
        var action = _actions[execution.Id];
        CareerQuestArchitecture.Interface.SendCommand(new RecordAbilityUseCommand(execution.Id));
        try
        {
            var definition = action.Definition;
            _actionAnimator = _player.Appearance.CurrentAnimator;
            _animationBool = definition.AnimationBool;
            _animationTrigger = definition.AnimationTrigger;
            if (_actionAnimator != null)
            {
                if (!string.IsNullOrEmpty(_animationTrigger)) _actionAnimator.SetTrigger(_animationTrigger);
                if (!string.IsNullOrEmpty(_animationBool)) _actionAnimator.SetBool(_animationBool, true);
            }
            action.Begin(execution);
            if (IsCurrent(execution) && definition.StartSound != null && definition.SoundVolume > 0)
                AudioKit.PlaySound(definition.StartSound, volume: Mathf.Clamp01(definition.SoundVolume),
                    playSoundMode: AudioKit.PlaySoundModes.EveryOne);
        }
        catch (Exception exception) { FailAction(exception); }
    }

    private void OnEffect(ActionExecution execution)
    {
        try { _actions[execution.Id].ApplyEffect(execution); }
        catch (Exception exception) { FailAction(exception); }
    }

    private void OnFinished(ActionExecution execution, ActionEndReason reason)
    {
        ClearAnimation();
        try { _actions[execution.Id].End(execution, reason); }
        catch (Exception exception) { Debug.LogException(exception, _player); }
    }

    private void FailAction(Exception exception)
    {
        _runtime.Cancel();
        Debug.LogException(exception, _player);
    }

    private void SynchronizeAnimation()
    {
        if (!_runtime.IsPerforming || _actionAnimator == _player.Appearance.CurrentAnimator) return;
        ClearAnimator(_actionAnimator);
        _actionAnimator = _player.Appearance.CurrentAnimator;
        if (_actionAnimator != null && !string.IsNullOrEmpty(_animationBool)) _actionAnimator.SetBool(_animationBool, true);
    }

    private void ClearAnimation()
    {
        ClearAnimator(_actionAnimator);
        if (_player != null) ClearAnimator(_player.Appearance.CurrentAnimator);
        _actionAnimator = null;
        _animationBool = null;
        _animationTrigger = null;
    }

    private void ClearAnimator(Animator animator)
    {
        if (animator == null) return;
        if (!string.IsNullOrEmpty(_animationBool)) animator.SetBool(_animationBool, false);
        if (!string.IsNullOrEmpty(_animationTrigger)) animator.ResetTrigger(_animationTrigger);
    }

    internal void Enter(Collider2D other) { foreach (var action in _actions.Values) action.Enter(other); }
    internal void Exit(Collider2D other) { foreach (var action in _actions.Values) action.Exit(other); }
    internal void Collide(Collision2D collision) { foreach (var action in _actions.Values) action.Collide(collision); }
    internal void Reset(bool clearTargets)
    {
        _runtime.Reset(false);
        if (clearTargets) foreach (var action in _actions.Values) action.ClearTargets();
    }
}
