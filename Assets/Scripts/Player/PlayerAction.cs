using CareerQuest;
using UnityEngine;

// An actor-local effect object; PlayerController forwards physics callbacks.
public abstract class PlayerAction
{
    protected PlayerController Player { get; }
    protected PlayerActionController Actions => Player.Actions;
    public abstract AbilityId Id { get; }
    internal PlayerActionDefinition Definition { get; }

    protected PlayerAction(PlayerController player, PlayerActionDefinition definition)
    {
        Player = player;
        Definition = definition;
    }
    internal ActionDefinition CreateDefinition()
    {
        if (Definition != null && Definition.Id == Id) return Definition.CreateRuntimeDefinition();
        Debug.LogError("Assign a matching action definition for " + Id + " in PlayerController's Action Settings.", Player);
        return null;
    }
    internal virtual void Begin(ActionExecution execution) { }
    internal abstract void ApplyEffect(ActionExecution execution);
    internal virtual void End(ActionExecution execution, ActionEndReason reason) { }
    internal virtual void Enter(Collider2D other) { }
    internal virtual void Exit(Collider2D other) { }
    internal virtual void Collide(Collision2D collision) { }
    internal virtual void ClearTargets() { }
}
