using System;
using System.Collections.Generic;
using UnityEngine;

public sealed class PlayerInteract
{
    public event Action TargetChanged;
    private readonly List<Collider2D> _candidates = new List<Collider2D>();
    private readonly PlayerController _player;
    private Collider2D _selected;
    private IInteractable _target;
    public bool HasTarget => _player != null && _player.isActiveAndEnabled && IsValid(_selected);
    public bool IsDoor => HasTarget && _selected.CompareTag("Door");

    internal PlayerInteract(PlayerController player) => _player = player;
    public void Interact()
    {
        if (_player == null || !_player.GameplayEnabled) return;
        SelectTarget();
        if (_target == null) return;
        IInteractable used = _target;
        used.Interact();
        _candidates.RemoveAll(c => !IsValid(c) || ReferenceEquals(c.GetComponent<IInteractable>(), used));
        _selected = null;
        _target = null;
        TargetChanged?.Invoke();
        if (_player != null && _player.isActiveAndEnabled) SelectTarget();
    }
    internal void Tick() => SelectTarget();
    internal void Enter(Collider2D other)
    {
        if (!IsValid(other) || _candidates.Contains(other)) return;
        _candidates.Add(other);
        if (_player.isActiveAndEnabled) SelectTarget();
    }
    internal void Exit(Collider2D other)
    {
        if (_candidates.Remove(other) && _player.isActiveAndEnabled) SelectTarget();
    }
    private static bool IsValid(Collider2D collider) => collider != null && collider.enabled &&
        collider.gameObject.activeInHierarchy && (collider.CompareTag("HiddenItem") || collider.CompareTag("Door")) &&
        collider.GetComponent<IInteractable>() != null;

    private void SelectTarget()
    {
        _candidates.RemoveAll(c => !IsValid(c));
        Collider2D closest = null;
        float distance = float.PositiveInfinity;
        foreach (Collider2D candidate in _candidates)
        {
            float sqrDistance = ((Vector2)_player.transform.position - candidate.ClosestPoint(_player.transform.position)).sqrMagnitude;
            if (sqrDistance < distance) { closest = candidate; distance = sqrDistance; }
        }
        if (_selected == closest && (_selected != null || _target == null)) return;
        _selected = closest;
        _target = closest != null ? closest.GetComponent<IInteractable>() : null;
        TargetChanged?.Invoke();
    }
    internal void Reset(bool clearTargets)
    {
        if (clearTargets) _candidates.Clear();
        _selected = null;
        _target = null;
        TargetChanged?.Invoke();
    }
}
