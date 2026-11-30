using System.Collections.Generic;
using CareerQuest;
using UnityEngine;

// One screen-wide horizontal beam, sweeping down and back up after the alarm.
public sealed class SecurityLaser : MonoBehaviour
{
    [SerializeField] private Camera _camera;
    [SerializeField, Range(0, 1)] private float _stopViewportY = 1f / 3f;
    [SerializeField, Min(0.01f)] private float _width = 0.2f;
    [SerializeField, Min(0.01f)] private float _downDuration = 0.9f;
    [SerializeField, Min(0)] private float _bottomPause = 1f;
    [SerializeField, Min(0.01f)] private float _upDuration = 0.45f;
    [SerializeField, Min(0)] private float _topPause = 2f;
    private readonly HashSet<PlayerController> _hitThisCycle = new HashSet<PlayerController>();
    private GameObject _beam;
    private BoxCollider2D _collider;
    private SpriteRenderer _renderer;
    private Sprite _sprite;
    private Material _material;
    private float _elapsed;
    private int _cycle = -1;
    private bool _alarmed;

    public void StartAlarm()
    {
        if (_alarmed) return;
        _alarmed = true;
        _elapsed = 0;
        _beam = new GameObject("Security Laser Beam");
        _beam.transform.SetParent(transform, false);
        _renderer = _beam.AddComponent<SpriteRenderer>();
        _sprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 1, 1), Vector2.one * 0.5f, 1);
        _renderer.sprite = _sprite;
        _renderer.color = Color.red;
        _renderer.sortingLayerName = "Foreground";
        _renderer.sortingOrder = 50;
        var shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default") ?? Shader.Find("Sprites/Default");
        _material = new Material(shader);
        _renderer.sharedMaterial = _material;
        _collider = _beam.AddComponent<BoxCollider2D>();
        _collider.size = Vector2.one;
        _collider.isTrigger = true;
        _collider.enabled = false;
        // The player's Rigidbody2D supplies trigger callbacks; no solid collision response.
        _beam.AddComponent<SecurityLaserContact>().Initialize(this);
    }

    private void LateUpdate()
    {
        if (!_alarmed || _camera == null) return;
        _elapsed += Time.deltaTime;
        float depth = SecurityLaserCycle.Depth(_elapsed, _downDuration, _bottomPause,
            _upDuration, _topPause, out int cycle);
        if (cycle != _cycle)
        {
            _cycle = cycle;
            _hitThisCycle.Clear();
        }
        float distance = Mathf.Abs(_camera.transform.position.z);
        Vector3 top = _camera.ViewportToWorldPoint(new Vector3(0.5f, 1.05f, distance));
        Vector3 bottom = _camera.ViewportToWorldPoint(new Vector3(0.5f, _stopViewportY, distance));
        Vector3 left = _camera.ViewportToWorldPoint(new Vector3(-0.05f, 0.5f, distance));
        Vector3 right = _camera.ViewportToWorldPoint(new Vector3(1.05f, 0.5f, distance));
        _beam.transform.position = Vector3.Lerp(top, bottom, depth);
        // The sprite and trigger share this transform, so the hitbox stays horizontal too.
        _beam.transform.localScale = new Vector3(Mathf.Max(0.0001f, right.x - left.x), _width, 1);
        _renderer.enabled = depth > 0;
        _collider.enabled = depth > 0;
    }

    internal void Touch(Collider2D other)
    {
        if (!_alarmed || !isActiveAndEnabled || !_collider.enabled) return;
        var player = other.GetComponentInParent<PlayerController>();
        if (player == null || _hitThisCycle.Contains(player)) return;
        // Bow immunity is checked on Stay too, so standing up inside the beam is unsafe.
        if (player.Shock.TryShock()) _hitThisCycle.Add(player);
    }

    private void OnDisable()
    {
        if (_beam != null) _beam.SetActive(false);
    }

    private void OnEnable()
    {
        if (_beam != null) _beam.SetActive(_alarmed);
    }

    private void OnDestroy()
    {
        if (_sprite != null) Destroy(_sprite);
        if (_material != null) Destroy(_material);
    }
}
