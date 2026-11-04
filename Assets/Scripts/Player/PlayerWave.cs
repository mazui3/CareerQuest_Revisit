using System.Collections.Generic;
using CareerQuest;
using UnityEngine;

public sealed class PlayerWave : PlayerAction
{
    private readonly NearbyAbilityTargets<IWaveTarget> _targets = new NearbyAbilityTargets<IWaveTarget>();
    private List<IWaveTarget> _snapshot;
    public override AbilityId Id => AbilityId.Wave;
    internal PlayerWave(PlayerController player, PlayerActionDefinition definition) : base(player, definition) { }
    internal override void Begin(ActionExecution execution) => _snapshot = _targets.Snapshot();
    internal override void ApplyEffect(ActionExecution execution)
    {
        foreach (var target in _snapshot)
        {
            if (!Actions.IsCurrent(execution)) break;
            if (NearbyAbilityTargets<IWaveTarget>.IsAlive(target)) target.ReceiveWave();
        }
    }
    internal override void End(ActionExecution execution, ActionEndReason reason) => _snapshot = null;
    internal override void Enter(Collider2D other) => _targets.Enter(other);
    internal override void Exit(Collider2D other) => _targets.Exit(other);
    internal override void ClearTargets() { _targets.Clear(); _snapshot = null; }
}
