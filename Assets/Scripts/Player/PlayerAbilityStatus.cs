using System;
using CareerQuest;
using UnityEngine;
using UnityEngine.Events;

// Serialized settings and actor-local hit state, driven by PlayerController.
[Serializable]
public sealed class PlayerAbilityStatus
{
    [SerializeField, Min(0)] private float _blockDuration = 2;
    [SerializeField, Min(0)] private float _collisionImpactThreshold = 10;
    public UnityEvent OnHitByChair = new UnityEvent();
    private readonly AbilityBlockWindow _block = new AbilityBlockWindow();
    private PlayerAppearance _appearance;
    public bool IsBlocked => _block.IsBlocked(Time.time);

    internal void Initialize(PlayerAppearance appearance) => _appearance = appearance;
    public void BlockFor(float seconds)
    {
        _block.Block(Time.time, seconds);
        if (_appearance != null) _appearance.SetHurt(IsBlocked);
    }
    internal void Tick() { if (_appearance != null) _appearance.SetHurt(IsBlocked); }
    internal void Collide(Collision2D collision)
    {
        if (!collision.gameObject.CompareTag("OfficeChair") || collision.relativeVelocity.magnitude < _collisionImpactThreshold) return;
        BlockFor(_blockDuration);
        OnHitByChair?.Invoke();
    }
    internal void Reset()
    {
        _block.Clear();
        if (_appearance != null) _appearance.SetHurt(false);
    }
}
