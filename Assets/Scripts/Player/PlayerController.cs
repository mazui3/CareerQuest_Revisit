using CareerQuest;
using CareerQuest.UI;
using QFramework;
using UnityEngine;
using UnityEngine.InputSystem;

[DisallowMultipleComponent]
[RequireComponent(typeof(PlayerInput), typeof(Rigidbody2D))]
public sealed class PlayerController : MonoBehaviour
{
    [SerializeField] private PlayerAppearance _appearance;
    [SerializeField] private PlayerMovement _movement = new PlayerMovement();
    [SerializeField] private PlayerAbilityStatus _abilityStatus = new PlayerAbilityStatus();
    [SerializeField] private PlayerActionSettings _actionSettings = new PlayerActionSettings();
    [SerializeField] private PlayerShock _shock = new PlayerShock();
    private PlayerInput _playerInput;
    private PlayerInputMode _inputMode;
    private PlayerActionController _actions;
    private PlayerInteract _interaction;
    private bool _initialized;

    public PlayerInputMode InputMode => _inputMode;
    public PlayerAppearance Appearance => _appearance;
    public PlayerAbilityStatus AbilityStatus => _abilityStatus;
    public PlayerActionController Actions => _actions;
    public PlayerMovement Movement => _movement;
    public PlayerInteract Interaction => _interaction;
    public PlayerShock Shock => _shock;
    public Rigidbody2D Body { get; private set; }
    public bool GameplayEnabled => _initialized && isActiveAndEnabled && _inputMode.GameplayEnabled;
    private GameSessionModel Session => CareerQuestArchitecture.Interface.GetModel<GameSessionModel>();
    public bool HasTie => Session.HasItem(ItemId.Tie);
    public bool HasSocks => Session.HasItem(ItemId.Socks);
    public bool HasResume => Session.HasItem(ItemId.Resume);

    private void Awake()
    {
        if (_appearance == null)
        {
            Debug.LogError("Assign PlayerAppearance in the Player prefab.", this);
            enabled = false;
            return;
        }
        Body = GetComponent<Rigidbody2D>();
        _playerInput = GetComponent<PlayerInput>();
        _inputMode = new PlayerInputMode(SwitchActionMap);
        _appearance.RefreshInventory();
        _movement.Initialize(this);
        _interaction = new PlayerInteract(this);
        _abilityStatus.Initialize(_appearance);
        _actions = new PlayerActionController(this, _actionSettings);
        _shock.Initialize(this);
        _initialized = true;
    }

    private void OnEnable()
    {
        if (!_initialized) return;
        _inputMode.Enable();
        _interaction.Tick();
    }
    private void SwitchActionMap(string map)
    {
        if (_playerInput.isActiveAndEnabled && _playerInput.actions != null &&
            _playerInput.currentActionMap?.name != map && _playerInput.actions.FindActionMap(map) != null)
            _playerInput.SwitchCurrentActionMap(map);
    }
    private void Start() { if (_initialized) _inputMode.Refresh(); }
    private void Update()
    {
        if (!_initialized) return;
        _actions.Tick();
        _abilityStatus.Tick();
        _movement.Tick();
        _interaction.Tick();
        _shock.Tick();
    }
    private void FixedUpdate() { if (_initialized) _movement.FixedTick(); }
    private void OnDisable()
    {
        if (!_initialized) return;
        // Keep nearby colliders when only this component is disabled; relay their exits below.
        bool clearTargets = !gameObject.activeInHierarchy;
        _shock.Reset();
        _actions.Reset(clearTargets);
        _movement.Reset();
        _interaction.Reset(clearTargets);
        _abilityStatus.Reset();
        _inputMode.Disable();
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!_initialized) return;
        _interaction.Enter(other);
        _actions.Enter(other);
    }
    private void OnTriggerExit2D(Collider2D other)
    {
        if (!_initialized) return;
        _interaction.Exit(other);
        _actions.Exit(other);
    }
    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (!_initialized || !isActiveAndEnabled) return;
        _actions.Collide(collision);
        _abilityStatus.Collide(collision);
    }

    // PlayerInput binds here; ordinary C# modules own the implementation.
    private void OnCollisionExit2D(Collision2D collision)
    {
        if (_initialized) _abilityStatus.ExitCollision(collision);
    }

    public void OnMove(InputAction.CallbackContext context)
    {
        if (_initialized) _movement.SetMoveInput(GameplayEnabled ? context.ReadValue<Vector2>() : Vector2.zero);
    }
    public void OnSneeze(InputAction.CallbackContext context) => Perform(context, AbilityId.Sneeze);
    public void OnBow(InputAction.CallbackContext context) => Perform(context, AbilityId.Bow);
    public void OnWave(InputAction.CallbackContext context) => Perform(context, AbilityId.Wave);
    public void OnDash(InputAction.CallbackContext context) => Perform(context, AbilityId.Dash);
    private void Perform(InputAction.CallbackContext context, AbilityId action)
    {
        if (context.performed && GameplayEnabled) _actions.TryPerform(action);
    }
    public void OnInteract(InputAction.CallbackContext context)
    {
        if (context.performed && GameplayEnabled) _interaction.Interact();
    }
    public void OnAdvanceDialogue(InputAction.CallbackContext context)
    {
        if (_initialized && isActiveAndEnabled && context.performed)
            CareerQuestArchitecture.Interface.GetUtility<GameplayUIService>().AdvanceDialogue();
    }

    // Existing item UnityEvents use these model commands.
    public void CollectTie() => CareerQuestArchitecture.Interface.SendCommand(new CollectItemCommand(ItemId.Tie));
    public void CollectSocks() => CareerQuestArchitecture.Interface.SendCommand(new CollectItemCommand(ItemId.Socks));
    public void CollectResume() => CareerQuestArchitecture.Interface.SendCommand(new CollectItemCommand(ItemId.Resume));
}
