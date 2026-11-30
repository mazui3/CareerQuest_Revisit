using System.Collections;
using CareerQuest;
using CareerQuest.UI;
using Cinemachine;
using UnityEngine;

// Lives on EventCheckpoint, so it can show the initially inactive thief.
[RequireComponent(typeof(Collider2D))]
public sealed class DiamondTheftCutscene : MonoBehaviour
{
    [SerializeField] private Camera _camera;
    [SerializeField] private CinemachineBrain _brain;
    [SerializeField] private Transform _painting;
    [SerializeField] private GameObject _paintingGood;
    [SerializeField] private GameObject _paintingBroken;
    [SerializeField] private Transform _sculpture;
    [SerializeField] private Animator _thief;
    [SerializeField] private AnimationClip _thiefJump;
    [SerializeField] private AnimationClip _thiefStandUp;
    [SerializeField, Min(0)] private float _thiefFallDistance = 4f;
    [SerializeField, Min(0.1f)] private float _thiefFallDuration = 0.45f;
    [SerializeField] private Animator _security;
    [SerializeField] private GameObject _withDiamond;
    [SerializeField] private GameObject _stolen;
    [SerializeField] private SecurityLaser _laser;
    [SerializeField] private AlarmOverlay _alarmOverlay;
    [SerializeField, Min(0.1f)] private float _approachSpeed = 3f;
    [SerializeField, Min(0.1f)] private float _thiefRunSpeed = 8f;
    [SerializeField, Min(0.1f)] private float _securityRunSpeed = 10f;
    [SerializeField, Min(0.1f)] private float _cameraMoveDuration = 0.7f;

    private PlayerController _player;
    private bool _started;
    private bool _active;
    private bool _brainEnabled;
    private bool _timerWasRunning;
    private Vector3 _cameraPosition;
    private bool _dialogueDone;
    private float _actorHeight;
    private float _floorY;

    private void Awake()
    {
        _thief.gameObject.SetActive(false);
        _paintingGood.SetActive(true);
        _paintingBroken.SetActive(false);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        var player = other.GetComponentInParent<PlayerController>();
        if (_started || player == null) return;
        _started = true;
        _player = player;
        StartCoroutine(Perform());
    }

    private IEnumerator Perform()
    {
        yield return new WaitUntil(() => _player == null || _player.GameplayEnabled);
        if (_player == null) yield break;
        _active = true;
        _player.InputMode.Acquire(this);
        _player.Movement.ClearInput();
        _player.Body.velocity = Vector2.zero;
        var timer = CareerQuestArchitecture.Interface.GetSystem<LevelTimerSystem>();
        _timerWasRunning = timer.IsRunning;
        timer.Pause();
        _cameraPosition = _camera.transform.position;
        _brainEnabled = _brain.enabled;
        _brain.enabled = false;
        var guardRenderer = _security.GetComponent<SpriteRenderer>();
        _actorHeight = guardRenderer.bounds.size.y;
        _floorY = guardRenderer.bounds.min.y;
        // Hide the guard before the camera pans back across his original position.
        // Moving him later must not retrigger the bow tutorial.
        var tutorial = _security.GetComponent<SecurityBowTutorial>();
        if (tutorial != null) tutorial.enabled = false;
        foreach (var collider in _security.GetComponents<Collider2D>()) collider.enabled = false;
        _security.gameObject.SetActive(false);
        // Preserve the gameplay camera's height; Painting's pivot is high on the wall.
        var framing = _cameraPosition;
        framing.x = _painting.position.x;
        yield return MoveCamera(framing);

        _paintingGood.SetActive(false);
        _paintingBroken.SetActive(true);
        _thief.transform.localScale = Vector3.one * 0.8f;
        _thief.gameObject.SetActive(true);
        _thief.Play("theif jump", 0, 0);
        yield return new WaitForSeconds(_thiefJump.length);
        yield return ThiefFall();
        _thief.Play("theif stand up", 0, 0);
        yield return new WaitForSeconds(_thiefStandUp.length);
        _thief.transform.localScale = Vector3.one * 0.34f;
        var runningPosition = _thief.transform.position;
        runningPosition.y = -1.6f;
        _thief.transform.position = runningPosition;
        _thief.Play("Running", 0, 0);
        var thiefRenderer = _thief.GetComponent<SpriteRenderer>();
        thiefRenderer.sortingLayerID = _stolen.GetComponent<SpriteRenderer>().sortingLayerID;
        thiefRenderer.sortingOrder = 2;
        // Keep the adjusted running height while moving horizontally to the sculpture.
        var pickup = _thief.transform.position;
        pickup.x = _sculpture.position.x;
        yield return MoveActor(_thief.transform, pickup, _approachSpeed);
        _withDiamond.SetActive(false);
        _stolen.SetActive(true);
        CareerQuestArchitecture.Interface.GetUtility<GameplayUIService>()
            .SetMission("Dodge the lasers and head upstairs.");
        _thief.Play("RunningWithDiamond", 0, 0);
        BeginDialogue("Company.diamondTheft");
        yield return ExitRight(_thief, _thiefRunSpeed);
        yield return new WaitUntil(() => _dialogueDone);

        // Activate, apply the running pose and place him offscreen in the same frame.
        _security.gameObject.SetActive(true);
        _security.Play("Running", 0, 0);
        FitRunningSprite(_security);
        var renderer = _security.GetComponent<SpriteRenderer>();
        float left = _camera.ViewportToWorldPoint(new Vector3(0, 0.5f,
            Mathf.Abs(_security.transform.position.z - _camera.transform.position.z))).x;
        var entry = _security.transform.position;
        entry.x = left - renderer.bounds.extents.x - 0.5f;
        _security.transform.position = entry;
        BeginDialogue("Company.securityChase");
        yield return ExitRight(_security, _securityRunSpeed);
        yield return new WaitUntil(() => _dialogueDone);

        BeginDialogue("Company.securityAlert");
        // Start with the first "Security alert!" line, before waiting for dialogue completion.
        _alarmOverlay.StartAlarm();
        yield return new WaitUntil(() => _dialogueDone);
        yield return MoveCamera(_cameraPosition);
        Finish();
        _laser.StartAlarm();
    }

    private IEnumerator ThiefFall()
    {
        Vector3 start = _thief.transform.position;
        Vector3 landing = start + Vector3.down * Mathf.Max(0, _thiefFallDistance);
        float duration = Mathf.Max(0.1f, _thiefFallDuration);
        for (float elapsed = 0; elapsed < duration; elapsed += Time.deltaTime)
        {
            float progress = elapsed / duration;
            _thief.transform.position = Vector3.Lerp(start, landing, progress * progress);
            yield return null;
        }
        _thief.transform.position = landing;
    }

    private void BeginDialogue(string id)
    {
        _dialogueDone = false;
        CareerQuestArchitecture.Interface.SendCommand(new PlayConfiguredDialogueCommand(id, () =>
        {
            if (_active) _dialogueDone = true;
        }));
    }

    private void FitRunningSprite(Animator actor)
    {
        // The new PNGs have different canvas sizes. Keep character height and feet
        // consistent when switching from the standing sprite to a running pose.
        actor.Update(0);
        var renderer = actor.GetComponent<SpriteRenderer>();
        if (renderer.bounds.size.y > 0)
            actor.transform.localScale *= _actorHeight / renderer.bounds.size.y;
        actor.transform.position += Vector3.up * (_floorY - renderer.bounds.min.y);
        renderer.sortingLayerID = _stolen.GetComponent<SpriteRenderer>().sortingLayerID;
        renderer.sortingOrder = 2;
    }

    private IEnumerator MoveActor(Transform actor, Vector3 target, float speed)
    {
        while ((actor.position - target).sqrMagnitude > 0.0001f)
        {
            actor.position = Vector3.MoveTowards(actor.position, target, Mathf.Max(0.1f, speed) * Time.deltaTime);
            yield return null;
        }
        actor.position = target;
    }

    private IEnumerator ExitRight(Animator actor, float speed)
    {
        // Allow the new animation to apply before measuring the running sprite.
        yield return null;
        var renderer = actor.GetComponent<SpriteRenderer>();
        float right = _camera.ViewportToWorldPoint(new Vector3(1, 0.5f,
            Mathf.Abs(actor.transform.position.z - _camera.transform.position.z))).x;
        var target = actor.transform.position;
        target.x = Mathf.Max(target.x, right + renderer.bounds.extents.x + 0.5f);
        yield return MoveActor(actor.transform, target, speed);
        actor.gameObject.SetActive(false);
    }

    private IEnumerator MoveCamera(Vector3 target)
    {
        Vector3 start = _camera.transform.position;
        float duration = Mathf.Max(0.1f, _cameraMoveDuration);
        for (float elapsed = 0; elapsed < duration; elapsed += Time.deltaTime)
        {
            _camera.transform.position = Vector3.Lerp(start, target, Mathf.SmoothStep(0, 1, elapsed / duration));
            yield return null;
        }
        _camera.transform.position = target;
    }

    private void Finish()
    {
        if (!_active) return;
        _active = false;
        if (_camera != null) _camera.transform.position = _cameraPosition;
        if (_brain != null) _brain.enabled = _brainEnabled;
        if (_player != null) _player.InputMode.Release(this);
        if (_timerWasRunning) CareerQuestArchitecture.Interface.GetSystem<LevelTimerSystem>().Play();
    }

    private void OnDisable()
    {
        StopAllCoroutines();
        Finish();
    }
}
