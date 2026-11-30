using System.Collections;
using CareerQuest;
using CareerQuest.UI;
using QFramework;
using UnityEngine;

// One encounter per scene visit, shared by every collider on the guard.
public sealed class SecurityBowTutorial : MonoBehaviour
{
    private const float DemonstrationDuration = 1f;
    [SerializeField] private PlayerActionDefinition _bow;
    private PlayerController _player;
    private bool _started;
    private bool _active;
    private Animator _bowAnimator;
    private Animator _securityAnimator;

    private void Awake() => _securityAnimator = GetComponent<Animator>();

    private void OnTriggerEnter2D(Collider2D other)
    {
        var player = other.GetComponentInParent<PlayerController>();
        if (_started || player == null) return;
        _started = true;
        _player = player;
        StartCoroutine(BeginWhenReady());
    }

    private IEnumerator BeginWhenReady()
    {
        // Let the level intro or another conversation finish first.
        yield return new WaitUntil(() => _player == null || _player.GameplayEnabled);
        if (_player == null) yield break;
        _active = true;
        if (_securityAnimator != null) _securityAnimator.Play("Security_IdleSide", 0, 0);
        _player.InputMode.Acquire(this);
        CareerQuestArchitecture.Interface.SendCommand(new PlayConfiguredDialogueCommand(
            "Company.securityGreeting", () =>
            {
                if (_active && isActiveAndEnabled) StartCoroutine(DemonstrateBow());
            }));
    }

    private IEnumerator DemonstrateBow()
    {
        // This demonstration runs while gameplay input is locked, before the skill unlock.
        _bowAnimator = _player.Appearance.CurrentAnimator;
        if (_bowAnimator != null)
        {
            _bowAnimator.SetBool("HoldBow", true);
            _bowAnimator.SetTrigger(_bow.AnimationTrigger);
        }
        if (_bow.StartSound != null && _bow.SoundVolume > 0)
            AudioKit.PlaySound(_bow.StartSound, volume: Mathf.Clamp01(_bow.SoundVolume),
                playSoundMode: AudioKit.PlaySoundModes.EveryOne);
        yield return new WaitForSeconds(DemonstrationDuration);
        ReleaseBow();
        if (_player == null) yield break;
        _player.Actions.SetEnabled(AbilityId.Bow, true);
        CareerQuestArchitecture.Interface.SendCommand(new PlayConfiguredDialogueCommand(
            "Company.securityBowLearned", ContinueAfterReveal));
    }

    private void ContinueAfterReveal()
    {
        if (!_active || !isActiveAndEnabled) return;
        ReleaseBow();
        CareerQuestArchitecture.Interface.SendCommand(new PlayConfiguredDialogueCommand(
            "Company.securityIdentity", CompleteConversation));
    }

    private void CompleteConversation()
    {
        if (!_active || !isActiveAndEnabled) return;
        CareerQuestArchitecture.Interface.GetUtility<GameplayUIService>()
            .SetMission("Take the elevator upstairs.");
        Finish();
    }

    private void ReleaseBow()
    {
        if (_bowAnimator == null) return;
        _bowAnimator.SetBool("HoldBow", false);
        _bowAnimator.ResetTrigger(_bow.AnimationTrigger);
        _bowAnimator = null;
    }

    private void Finish()
    {
        if (!_active) return;
        _active = false;
        ReleaseBow();
        if (_securityAnimator != null) _securityAnimator.Play("Security_Idle", 0, 0);
        if (_player != null) _player.InputMode.Release(this);
    }

    private void OnDisable()
    {
        StopAllCoroutines();
        Finish();
    }
}
