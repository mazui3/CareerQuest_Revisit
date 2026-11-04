using CareerQuest;
using UnityEngine;

public sealed class PlayerDash : PlayerAction
{
    private readonly float _horizontalForce;
    private readonly float _verticalForce;
    public override AbilityId Id => AbilityId.Dash;
    internal PlayerDash(PlayerController player, PlayerActionDefinition definition, float horizontalForce, float verticalForce)
        : base(player, definition)
    { _horizontalForce = horizontalForce; _verticalForce = verticalForce; }
    internal override void ApplyEffect(ActionExecution execution)
    {
        var body = Player.Body;
        var movement = Player.Movement;
        float direction = movement != null && movement.HasMoveInput ? movement.MoveDirection :
            body.velocity.x < 0 ? -1 : 1;
        if (Player.Appearance.CurrentAnimator != null) Player.Appearance.CurrentAnimator.SetBool("IsGoingRight", direction > 0);
        body.AddForce(new Vector2(direction * _horizontalForce, _verticalForce), ForceMode2D.Impulse);
    }
    internal override void Collide(Collision2D collision)
    {
        if (collision.gameObject.CompareTag("Ground") || collision.gameObject.CompareTag("OfficeChair"))
            Actions?.Cancel(Id, ActionEndReason.Collision);
    }
}
