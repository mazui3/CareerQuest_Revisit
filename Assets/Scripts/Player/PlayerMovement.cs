using System;
using UnityEngine;

[Serializable]
public sealed class PlayerMovement
{
    [SerializeField] private float _moveSpeed = 5;
    [SerializeField] private Transform _footPoint;
    private Collider2D _walkableArea;
    private Vector2[][] _boundary;
    private float _facing = 1;
    private Vector2 _moveInput;
    private Vector2 _scriptedVelocity;
    private bool _scriptedWalking;
    private Vector2 EffectiveMoveInput => _scriptedWalking ? _scriptedVelocity : _moveInput;
    private Rigidbody2D _body;
    private PlayerController _player;
    private Vector2 _flightStartBody;
    private Vector2 _flightStartFoot;
    public bool IsDashFlying { get; private set; }
    public bool UsesWalkableArea => _walkableArea != null;
    public bool HasMoveInput => UsesWalkableArea ? EffectiveMoveInput.sqrMagnitude > 0.0001f : Mathf.Abs(EffectiveMoveInput.x) > 0.01f;
    public float MoveDirection => UsesWalkableArea ? _facing : Mathf.Sign(EffectiveMoveInput.x);
    public Vector2 WalkDirection => _moveInput.sqrMagnitude > 0.0001f ? _moveInput.normalized : Vector2.right * _facing;
    private bool IsBusy => _player.Actions.BlocksMovement;

    internal void Initialize(PlayerController player)
    {
        _player = player;
        _body = player.Body;
    }
    public void SetMoveInput(Vector2 input) => _moveInput = input;
    public void ClearInput() => _moveInput = Vector2.zero;
    // Intro sequences use the same boundary and animation logic while player input is locked.
    public void BeginScriptedWalk(Vector2 velocity)
    {
        ClearInput();
        _scriptedVelocity = velocity;
        _scriptedWalking = true;
    }
    public void StopScriptedWalk()
    {
        _scriptedWalking = false;
        _scriptedVelocity = Vector2.zero;
        ClearInput();
        if (_body != null) _body.velocity = Vector2.zero;
    }
    public void SetWalkableArea(Collider2D area)
    {
        if (area == null || !area.isActiveAndEnabled)
        {
            Debug.LogError("Assign an active PolygonCollider2D or BoxCollider2D as the walkable area.", _player);
            return;
        }
        Vector2[][] boundary;
        if (area is PolygonCollider2D polygon)
        {
            boundary = new Vector2[polygon.pathCount][];
            for (int path = 0; path < polygon.pathCount; path++)
                boundary[path] = polygon.GetPath(path);
        }
        else if (area is BoxCollider2D box && box.edgeRadius == 0f)
        {
            Vector2 half = box.size * 0.5f;
            boundary = new[] { new[]
            {
                new Vector2(-half.x, -half.y),
                new Vector2(half.x, -half.y),
                new Vector2(half.x, half.y),
                new Vector2(-half.x, half.y)
            } };
        }
        else
        {
            Debug.LogError("Walkable areas support PolygonCollider2D or BoxCollider2D with Edge Radius = 0.", _player);
            return;
        }

        foreach (var points in boundary)
        {
            for (int i = 0; i < points.Length; i++)
                points[i] = area.transform.TransformPoint(points[i] + area.offset);
        }
        _walkableArea = area;
        _boundary = boundary;
        _body.gravityScale = 0;
        _body.velocity = Vector2.zero;
        KeepFootInside();
    }

    private Vector2 FootPosition => _footPoint != null ? (Vector2)_footPoint.position : _body.position;

    internal void BeginDashFlight(Vector2 velocity)
    {
        _flightStartBody = _body.position;
        _flightStartFoot = FootPosition;
        IsDashFlying = true;
        _body.velocity = velocity;
    }

    internal void EndDashFlight()
    {
        if (IsDashFlying)
        {
            // Find a reachable landing point on the original floor row. The
            // airborne sprite may leave the area, but must land on the floor.
            Vector2 landing = ConstrainMove(_flightStartFoot,
                Vector2.right * (_body.position.x - _flightStartBody.x));
            _body.position = _flightStartBody + landing - _flightStartFoot;
            IsDashFlying = false;
        }
        _body.velocity = Vector2.zero;
    }

    private void KeepFootInside()
    {
        Vector2 foot = FootPosition;
        if (!_walkableArea.OverlapPoint(foot))
            _body.position += _walkableArea.ClosestPoint(foot) - foot;
    }

    internal void FixedTick()
    {
        if (IsDashFlying)
        {
            // Floor movement keeps Rigidbody gravity off; integrate flight
            // separately and bypass the walkable-area clamp until landing.
            Vector2 velocity = _body.velocity;
            velocity.y -= Mathf.Max(0.01f, Mathf.Abs(Physics2D.gravity.y)) * Time.fixedDeltaTime;
            _body.velocity = velocity;
            if (velocity.y <= 0 && _body.position.y + velocity.y * Time.fixedDeltaTime <= _flightStartBody.y)
            {
                _player.Actions.Cancel(CareerQuest.AbilityId.Dash, CareerQuest.ActionEndReason.Completed);
            }
            return;
        }
        if (UsesWalkableArea)
        {
            // Also constrain action velocity, so a dash cannot leave the area.
            KeepFootInside();
            Vector2 velocity = !_player.GameplayEnabled && !_scriptedWalking ? Vector2.zero :
                IsBusy ? (_player.Actions.IsPerforming(CareerQuest.AbilityId.Dash) ? _body.velocity : Vector2.zero) :
                _scriptedWalking ? _scriptedVelocity : Vector2.ClampMagnitude(_moveInput, 1) * _moveSpeed;
            Vector2 foot = FootPosition;
            _body.velocity = (ConstrainMove(foot, velocity * Time.fixedDeltaTime) - foot) / Time.fixedDeltaTime;
            return;
        }
        if (IsBusy) return;
        float horizontal = _player.GameplayEnabled ? _moveInput.x : 0;
        _body.velocity = new Vector2(horizontal * _moveSpeed, _body.velocity.y);
    }
    internal void Tick()
    {
        Animator animator = _player.Appearance.CurrentAnimator;
        if (animator == null) return;
        bool walking = (_player.GameplayEnabled || _scriptedWalking) && HasMoveInput && !IsBusy;
        animator.SetBool("IsWalking", walking);
        if (walking && Mathf.Abs(EffectiveMoveInput.x) > 0.01f)
        {
            _facing = Mathf.Sign(EffectiveMoveInput.x);
            animator.SetBool("IsGoingRight", _facing > 0);
        }
    }
    internal void Reset()
    {
        _scriptedWalking = false;
        _scriptedVelocity = Vector2.zero;
        ClearInput();
        if (_body != null) _body.velocity = UsesWalkableArea ? Vector2.zero : new Vector2(0, _body.velocity.y);
        if (_player.Appearance.CurrentAnimator != null) _player.Appearance.CurrentAnimator.SetBool("IsWalking", false);
    }

    private Vector2 ConstrainMove(Vector2 position, Vector2 delta)
    {
        // Sweep against every edge, rather than checking only the endpoint:
        // a concave polygon must not allow movement across its outside corners.
        for (int slide = 0; slide < 3 && delta.sqrMagnitude > 0.00000001f; slide++)
        {
            float firstHit = 1;
            Vector2 tangent = Vector2.zero;
            bool hit = false;
            foreach (var path in _boundary)
            {
                for (int i = 0; i < path.Length; i++)
                {
                    Vector2 a = path[i];
                    Vector2 edge = path[(i + 1) % path.Length] - a;
                    float denominator = Cross(delta, edge);
                    if (Mathf.Abs(denominator) < 0.0000001f) continue;
                    float t = Cross(a - position, edge) / denominator;
                    float u = Cross(a - position, delta) / denominator;
                    if (t < 0 || t > firstHit || u < 0 || u > 1) continue;
                    // Ignore entering crossings, including an inward move when
                    // the spawn point was projected exactly onto the boundary.
                    if (_walkableArea.OverlapPoint(position + delta * t + delta.normalized * 0.0001f)) continue;
                    firstHit = t;
                    tangent = edge.normalized;
                    hit = true;
                }
            }
            if (!hit)
            {
                Vector2 target = position + delta;
                return _walkableArea.OverlapPoint(target) ? target : position;
            }
            float safeHit = Mathf.Max(0, firstHit - 0.0001f / delta.magnitude);
            position += delta * safeHit;
            delta = tangent * Vector2.Dot(delta * (1 - safeHit), tangent);
        }
        return position;
    }

    private static float Cross(Vector2 a, Vector2 b) => a.x * b.y - a.y * b.x;
}
