using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerJump : MonoBehaviour
{
    [SerializeField] private float _jumpPower = 3.0f;

    [Header("Ground Check")]
    [SerializeField] private Transform _groundCheck;
    [SerializeField] private LayerMask _groundMask;
    [SerializeField] private float _groundCheckDistance = 0.15f;

    private Rigidbody2D _rb;
    private PlayerController _player;
    private bool _isGrounded = true;

    public void OnJump(InputAction.CallbackContext context)
    {
        if (context.performed && !_player.Movement.UsesWalkableArea && _isGrounded &&
            _player.GameplayEnabled && !_player.Actions.BlocksJump)
        {
            _rb.AddForce(Vector2.up * _jumpPower, ForceMode2D.Impulse);
        }
    }

    private void Awake()
    {
        _rb = GetComponent<Rigidbody2D>();
        _player = GetComponent<PlayerController>();
    }

    private void Update()
    {
        GroundCheck();
    }

    private void GroundCheck()
    {
        _isGrounded = Physics2D.OverlapCircle(_groundCheck.position, _groundCheckDistance, _groundMask);
    }
}
