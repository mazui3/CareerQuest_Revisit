using UnityEngine;
using CareerQuest;

public class HiringManager : MonoBehaviour, IBowTarget
{
    [SerializeField] private GameObject _heartPrefab;
    [SerializeField] private Vector3 _heartOffset = new Vector3(0, 0.35f, 0);
    private readonly ManagerImpression _impression = new ManagerImpression();
    public int ImpressionScore => _impression.Score;

    public void RecordChairHit() => _impression.RecordChairHit();

    public void ReceiveBow()
    {
        if (!isActiveAndEnabled || !_impression.ReceiveBow()) return;
        if (_heartPrefab == null)
        {
            Debug.LogError("Assign the ManagerHeart prefab on HiringManager.", this);
            return;
        }
        var renderer = GetComponent<SpriteRenderer>();
        Vector3 origin = renderer != null
            ? new Vector3(renderer.bounds.center.x, renderer.bounds.max.y, transform.position.z)
            : transform.position;
        // Every bow creates an independent instance; older hearts finish naturally.
        var heart = Instantiate(_heartPrefab, origin + _heartOffset, Quaternion.identity);
        heart.transform.localScale = Vector3.Scale(_heartPrefab.transform.localScale, transform.lossyScale);
    }

    public Transform position1;
    public Transform position2;
    public float speed = 5.5f;

    private Transform _target;
    private Animator _animator;
    private Rigidbody2D _body;
    private float _stoppingDistance;
    private bool _isMoving = false;

    public void MoveToPosition2()
    {
        _isMoving = true;
        _target = position2;
        _stoppingDistance = 0.1f;
        _animator.SetBool("IsWalking", true);
        _animator.SetBool("IsGoingRight", true);
    }

    public void MoveCloseToPlayer(Transform playerTransform)
    {
        _isMoving = true;
        _target = playerTransform;
        _stoppingDistance = 5.0f;
        _animator.SetBool("IsWalking", true);
        _animator.SetBool("IsGoingRight", false);
    }

    private void Awake()
    {
        _animator = GetComponent<Animator>();
        _body = GetComponent<Rigidbody2D>();
        if (_body != null)
        {
            // Scripted walking owns movement; gravity and collision impulses must not move this NPC.
            _body.velocity = Vector2.zero;
            _body.angularVelocity = 0;
            _body.gravityScale = 0;
            _body.bodyType = RigidbodyType2D.Kinematic;
        }
        _target = transform;
    }

    private void FixedUpdate()
    {
        if (_isMoving && _target != null)
        {
            Vector2 position = _body != null ? _body.position : (Vector2)transform.position;
            Vector2 delta = (Vector2)_target.position - position;
            float remaining = delta.magnitude - _stoppingDistance;
            if (remaining <= 0.001f)
            {
                _animator.SetBool("IsWalking", false);
                _isMoving = false;
                return;
            }
            if (Mathf.Abs(delta.x) > 0.01f) _animator.SetBool("IsGoingRight", delta.x > 0);
            Vector2 next = position + delta.normalized * Mathf.Min(Mathf.Max(0, speed) * Time.fixedDeltaTime, remaining);
            if (_body != null) _body.MovePosition(next);
            else transform.position = new Vector3(next.x, next.y, transform.position.z);
        }
    }
}
