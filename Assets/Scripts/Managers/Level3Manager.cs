using CareerQuest;
using CareerQuest.UI;
using UnityEngine;
using System.Collections;

public sealed class Level3Manager : MonoBehaviour
{
    [SerializeField] private PlayerController _player;
    [SerializeField] private Collider2D _walkableArea;
    [SerializeField, Min(0)] private float _introWalkDistance = 1.5f;
    [SerializeField, Min(0.1f)] private float _introWalkSpeed = 2f;
    private bool _introActive;

    private IEnumerator Start()
    {
        if (_player == null)
        {
            Debug.LogError("Assign the scene Player to Level3Manager.", this);
            yield break;
        }

        _player.Movement.SetWalkableArea(_walkableArea);

        var game = CareerQuestArchitecture.Interface;
        game.GetUtility<GameplayUIService>().OpenFor(_player);
        _player.Actions.SetEnabled(AbilityId.Sneeze, true);
        _player.Actions.SetEnabled(AbilityId.Wave, true);

        _introActive = true;
        _player.InputMode.Acquire(this);
        game.SendCommand(new ControlTimerCommand(TimerOperation.Pause));
        float startX = _player.Body.position.x;
        float speed = Mathf.Max(0.1f, _introWalkSpeed);
        float distance = Mathf.Max(0, _introWalkDistance);
        _player.Movement.BeginScriptedWalk(Vector2.right * speed);
        var fixedUpdate = new WaitForFixedUpdate();
        // A timeout also lets the intro finish if a scene obstacle blocks the short walk.
        float remaining = distance / speed + 1f;
        while (_player.Body.position.x - startX < distance && remaining > 0)
        {
            yield return fixedUpdate;
            remaining -= Time.fixedDeltaTime;
        }
        _player.Movement.StopScriptedWalk();
        game.SendCommand(new PlayConfiguredDialogueCommand("Company.introDialog", () =>
        {
            if (!_introActive || !isActiveAndEnabled) return;
            _introActive = false;
            _player.InputMode.Release(this);
            game.SendCommand(new ControlTimerCommand(TimerOperation.Play));
        }));
    }

    private void OnDisable()
    {
        StopAllCoroutines();
        if (!_introActive || _player == null) return;
        _introActive = false;
        _player.Movement.StopScriptedWalk();
        _player.InputMode.Release(this);
    }

    public void EndLevel() => CareerQuestArchitecture.Interface.SendCommand(new CompleteLevelCommand());
}
