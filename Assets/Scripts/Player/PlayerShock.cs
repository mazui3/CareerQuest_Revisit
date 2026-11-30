using System;
using CareerQuest;
using QFramework;
using UnityEngine;

// Owned and ticked by PlayerController, like movement and ability status.
[Serializable]
public sealed class PlayerShock
{
    [SerializeField] private AnimationClip _animation;
    [SerializeField] private AudioClip _sound;
    [SerializeField, Range(0, 1)] private float _soundVolume = 1f;
    private PlayerController _player;
    private Animator _animator;
    private float _endsAt;
    public bool IsShocked { get; private set; }

    internal void Initialize(PlayerController player) => _player = player;

    public bool TryShock()
    {
        if (_player == null || !_player.GameplayEnabled || IsShocked ||
            _player.Actions.IsBowing) return false;
        if (_animation == null)
        {
            Debug.LogError("Assign the PlayerDefault_Shock clip on the Player prefab.", _player);
            return false;
        }
        _player.Actions.CancelCurrent();
        _player.Movement.StopScriptedWalk();
        IsShocked = true;
        _endsAt = Time.time + _animation.length;
        _player.InputMode.Acquire(this);
        PlayShock(0);
        if (_sound != null && _soundVolume > 0)
            AudioKit.PlaySound(_sound, volume: Mathf.Clamp01(_soundVolume),
                playSoundMode: AudioKit.PlaySoundModes.EveryOne);
        return true;
    }

    private void PlayShock(float normalizedTime)
    {
        _animator = _player.Appearance.CurrentAnimator;
        if (_animator != null) _animator.Play("PlayerDefault_Shock", 0, normalizedTime);
    }

    internal void Tick()
    {
        if (!IsShocked) return;
        if (Time.time >= _endsAt) Reset();
        else if (_animator != _player.Appearance.CurrentAnimator)
            PlayShock(1 - (_endsAt - Time.time) / _animation.length);
    }

    internal void Reset()
    {
        if (!IsShocked) return;
        IsShocked = false;
        if (_animator != null && _animator.isActiveAndEnabled) _animator.Play("Player_Idle", 0, 0);
        _animator = null;
        _player.InputMode.Release(this);
    }
}
