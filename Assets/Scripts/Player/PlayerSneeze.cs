using System.Collections.Generic;
using CareerQuest;
using UnityEngine;

public sealed class PlayerSneeze : PlayerAction
{
    private readonly NearbyAbilityTargets<ISneezeTarget> _targets = new NearbyAbilityTargets<ISneezeTarget>();
    private List<ISneezeTarget> _snapshot;
    public override AbilityId Id => AbilityId.Sneeze;
    internal PlayerSneeze(PlayerController player, PlayerActionDefinition definition) : base(player, definition) { }
    internal override void Begin(ActionExecution execution) => _snapshot = _targets.Snapshot();
    internal override void ApplyEffect(ActionExecution execution)
    {
        foreach (var target in _snapshot)
        {
            if (!Actions.IsCurrent(execution)) break;
            if (NearbyAbilityTargets<ISneezeTarget>.IsAlive(target)) target.ReceiveSneeze();
        }
    }
    internal override void End(ActionExecution execution, ActionEndReason reason) => _snapshot = null;
    internal override void Enter(Collider2D other) => _targets.Enter(other);
    internal override void Exit(Collider2D other) => _targets.Exit(other);
    internal override void ClearTargets() { _targets.Clear(); _snapshot = null; }
}
