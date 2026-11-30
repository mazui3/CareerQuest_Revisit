using System;
using System.Collections.Generic;
using CareerQuest;
using UnityEngine;
using UnityEngine.Events;

// Serialized settings and actor-local hit state, driven by PlayerController.
[Serializable]
public sealed class PlayerAbilityStatus
{
    public UnityEvent OnHitByChair = new UnityEvent();
    private readonly AbilityBlockWindow _block = new AbilityBlockWindow();
    private PlayerAppearance _appearance;
    private readonly HashSet<Collider2D> _chairContacts = new HashSet<Collider2D>();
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
        if (!collision.gameObject.CompareTag("OfficeChair")) return;
        _chairContacts.RemoveWhere(collider => collider == null || !collider.isActiveAndEnabled);
        // A chair has multiple colliders. One continuous contact is one impression penalty.
        bool alreadyTouching = false;
        foreach (var collider in _chairContacts)
            if (collider.attachedRigidbody == collision.rigidbody) alreadyTouching = true;
        _chairContacts.Add(collision.collider);
        if (alreadyTouching) return;
        OnHitByChair?.Invoke();
    }
    internal void ExitCollision(Collision2D collision) => _chairContacts.Remove(collision.collider);
    internal void Reset()
    {
        _block.Clear();
        _chairContacts.Clear();
        if (_appearance != null) _appearance.SetHurt(false);
    }
}
