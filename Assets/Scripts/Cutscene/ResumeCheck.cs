using System.Collections;
using CareerQuest;
using DG.Tweening;
using UnityEngine;
using TMPro;

public class ResumeCheck : MonoBehaviour
{
    [SerializeField] private GameObject _resume;
    [SerializeField] private GameObject _fly;
    [SerializeField] private GameObject _gameOptions;
    [SerializeField] private GameObject _normal;
    [SerializeField] private GameObject _tie;
    [SerializeField] private GameObject _socks;
    [SerializeField] private GameObject _tieAndSocks;
    [SerializeField] private TMP_Text _timeText;
    [SerializeField] private TMP_Text _sneezeText;
    [SerializeField] private TMP_Text _bowText;
    [SerializeField] private TMP_Text _helloText;
    [SerializeField] private TMP_Text _dashText;
    [SerializeField] private Transform _flower;

    [Header("Resume reveal")]
    [SerializeField, Min(0)] private float _revealDelay = 2f;
    [SerializeField, Min(0.01f)] private float _firstMoveDuration = 1.5f;
    [SerializeField, Min(0.01f)] private float _rowMoveDuration = 0.5f;
    [SerializeField, Min(0)] private float _rowPause = 0.35f;
    [Tooltip("Screen height at which each row's bottom edge stops (0 = bottom, 1 = top).")]
    [SerializeField, Range(0, 1)] private float _rowViewportY = 0.1f;
    [SerializeField, Min(1)] private float _stampStartScale = 3f;
    [SerializeField, Min(0)] private float _stampDropHeight = 0.15f;
    [SerializeField, Min(0.01f)] private float _stampDuration = 0.35f;
    private Sequence _resumeSequence;

    private void Start()
    {
        var game = CareerQuestArchitecture.Interface;
        var session = game.GetModel<GameSessionModel>();
        var progress = game.GetModel<LevelProgressModel>();
        _gameOptions.SetActive(false);
        bool resume = session.HasItem(ItemId.Resume);
        _resume.SetActive(resume);
        _fly.SetActive(!resume);
        bool tie = session.HasItem(ItemId.Tie), socks = session.HasItem(ItemId.Socks);
        SetVisible(_normal, !tie && !socks);
        SetVisible(_tie, tie && !socks);
        SetVisible(_socks, socks && !tie);
        SetVisible(_tieAndSocks, tie && socks);
        if (resume)
        {
            int seconds = Mathf.CeilToInt(progress.TotalTime);
            _timeText.text = $"Made it to the interview! {seconds / 60:00}:{seconds % 60:00}";
            _sneezeText.text = "Super Sneeze: " + session.GetUses(AbilityId.Sneeze);
            _bowText.text = "Hard Bow: " + session.GetUses(AbilityId.Bow);
            _helloText.text = "Dynamic Wave: " + session.GetUses(AbilityId.Wave);
            _dashText.text = "Power Dash: " + session.GetUses(AbilityId.Dash);
            AnimateResume();
        }
        else StartCoroutine(DisplayGameOptions());
    }

    private void AnimateResume()
    {
        var camera = Camera.main;
        if (camera == null)
        {
            Debug.LogError("Resume reveal requires the scene's Main Camera.", this);
            StartCoroutine(DisplayGameOptions());
            return;
        }

        Canvas.ForceUpdateCanvases();
        var paper = _resume.transform;
        var rows = new[] { _timeText, _sneezeText, _helloText, _bowText, _dashText };
        float depth = camera.WorldToViewportPoint(paper.position).z;
        float revealY = camera.ViewportToWorldPoint(new Vector3(0.5f, _rowViewportY, depth)).y;
        float initialY = paper.position.y;
        float previousY = initialY;
        var corners = new Vector3[4];
        _resumeSequence = DOTween.Sequence().SetUpdate(true);
        _resumeSequence.AppendInterval(_revealDelay);
        for (int i = 0; i < rows.Length; i++)
        {
            var row = rows[i];
            if (row == null) continue;
            row.rectTransform.GetWorldCorners(corners);
            float bottom = Mathf.Min(Mathf.Min(corners[0].y, corners[1].y),
                Mathf.Min(corners[2].y, corners[3].y));
            // Derive every stop from the authored layout, without animation keyframes.
            float targetY = Mathf.Max(previousY, initialY + revealY - bottom);
            previousY = targetY;
            row.gameObject.SetActive(false);
            _resumeSequence.AppendCallback(() => row.gameObject.SetActive(true));
            _resumeSequence.Append(paper.DOMoveY(targetY, i == 0 ? _firstMoveDuration : _rowMoveDuration)
                .SetEase(Ease.InOutSine));
            _resumeSequence.AppendInterval(_rowPause);
        }

        if (_flower != null)
        {
            Vector3 stampPosition = _flower.localPosition;
            Vector3 stampScale = _flower.localScale;
            _flower.gameObject.SetActive(false);
            _flower.localPosition = stampPosition + Vector3.up * _stampDropHeight;
            _flower.localScale = stampScale * _stampStartScale;
            _resumeSequence.AppendCallback(() => _flower.gameObject.SetActive(true));
            _resumeSequence.Append(_flower.DOLocalMove(stampPosition, _stampDuration).SetEase(Ease.InQuad));
            _resumeSequence.Join(_flower.DOScale(stampScale, _stampDuration).SetEase(Ease.OutBack));
        }
        _resumeSequence.AppendInterval(1f);
        _resumeSequence.AppendCallback(() => _gameOptions.SetActive(true));
    }

    private void OnDestroy() => _resumeSequence?.Kill();
    private static void SetVisible(GameObject target, bool visible) { if (target != null) target.SetActive(visible); }
    private IEnumerator DisplayGameOptions()
    {
        yield return new WaitForSeconds(8);
        _gameOptions.SetActive(true);
    }
}
