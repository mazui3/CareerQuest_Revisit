using System;
using UnityEngine;

[Serializable]
public sealed class PlayerMovement
{
    [SerializeField] private float _moveSpeed = 5;
    private Vector2 _moveInput;
    private Rigidbody2D _body;
    private PlayerController _player;
    public bool HasMoveInput => Mathf.Abs(_moveInput.x) > 0.01f;
    public float MoveDirection => Mathf.Sign(_moveInput.x);
    private bool IsBusy => _player.Actions.BlocksMovement;

    internal void Initialize(PlayerController player)
    {
        _player = player;
        _body = player.Body;
    }
    public void SetMoveInput(Vector2 input) => _moveInput = input;
    public void ClearInput() => _moveInput = Vector2.zero;
    internal void FixedTick()
    {
        if (IsBusy) return;
        float horizontal = _player.GameplayEnabled ? _moveInput.x : 0;
        _body.velocity = new Vector2(horizontal * _moveSpeed, _body.velocity.y);
    }
    internal void Tick()
    {
        Animator animator = _player.Appearance.CurrentAnimator;
        if (animator == null) return;
        bool walking = _player.GameplayEnabled && HasMoveInput && !IsBusy;
        animator.SetBool("IsWalking", walking);
        if (walking) animator.SetBool("IsGoingRight", _moveInput.x > 0);
    }
    internal void Reset()
    {
        ClearInput();
        if (_body != null) _body.velocity = new Vector2(0, _body.velocity.y);
        if (_player.Appearance.CurrentAnimator != null) _player.Appearance.CurrentAnimator.SetBool("IsWalking", false);
    }
}
