using CareerQuest;
using UnityEngine;

public sealed class PlayerBow : PlayerAction
{
    private readonly NearbyAbilityTargets<IBowTarget> _targets = new NearbyAbilityTargets<IBowTarget>();
    public override AbilityId Id => AbilityId.Bow;
    internal PlayerBow(PlayerController player, PlayerActionDefinition definition) : base(player, definition) { }
    internal override void ApplyEffect(ActionExecution execution)
    {
        foreach (var target in _targets.Snapshot())
        {
            if (!Actions.IsCurrent(execution)) break;
            if (NearbyAbilityTargets<IBowTarget>.IsAlive(target)) target.ReceiveBow();
        }
    }
    internal override void Enter(Collider2D other)
    {
        if (other is BoxCollider2D && other.isTrigger) _targets.Enter(other);
    }
    internal override void Exit(Collider2D other) => _targets.Exit(other);
    internal override void ClearTargets() => _targets.Clear();
}
