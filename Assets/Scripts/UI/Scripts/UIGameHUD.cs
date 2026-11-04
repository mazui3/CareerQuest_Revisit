using CareerQuest.UI;
using DG.Tweening;
using TMPro;
using UnityEngine;

namespace QFramework.Example
{
    public class UIGameHUDData : GameplayPanelData { }

    public partial class UIGameHUD : GameplayPanel
    {
        [SerializeField] private TMP_Text _interactionPrompt;
        [SerializeField] private Color _urgentColor = new Color(1, 0.28f, 0.25f);
        private Color _normalColor;
        private Vector3 _timerScale;
        private Tween _pulse;
        private bool _urgent;

        protected override void OnInit(IUIData uiData = null)
        {
            mData = new UIGameHUDData();
            if (Timer != null)
            {
                _normalColor = Timer.color;
                _timerScale = Timer.transform.localScale;
            }
            // Optional binding: provide a readable prompt until a designed HUD field is added.
            if (_interactionPrompt == null)
            {
                var prompt = new GameObject("InteractionPrompt", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
                prompt.transform.SetParent(transform, false);
                var rect = (RectTransform)prompt.transform;
                rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0);
                rect.pivot = new Vector2(0.5f, 0);
                rect.anchoredPosition = new Vector2(0, 48);
                rect.sizeDelta = new Vector2(900, 70);
                _interactionPrompt = prompt.GetComponent<TextMeshProUGUI>();
                if (Timer != null) _interactionPrompt.font = Timer.font;
                _interactionPrompt.fontSize = 28;
                _interactionPrompt.alignment = TextAlignmentOptions.Center;
                _interactionPrompt.raycastTarget = false;
            }
            var rootGraphic = GetComponent<UnityEngine.UI.Graphic>();
            if (rootGraphic != null) rootGraphic.raycastTarget = false;
        }
        protected override void OnOpen(IUIData uiData = null)
        {
            mData = uiData as UIGameHUDData ?? new UIGameHUDData { State = (uiData as GameplayPanelData)?.State };
            base.OnOpen(mData);
        }
        protected override void Render()
        {
            if (Timer != null)
            {
                Timer.gameObject.SetActive(Countdown.IsVisible);
                Timer.text = Countdown.DisplayTime;
                bool urgent = Countdown.IsVisible && Countdown.RemainingSeconds > 0 && Countdown.RemainingSeconds <= 60;
                Timer.color = Countdown.RemainingSeconds <= 60 ? _urgentColor : _normalColor;
                if (_urgent != urgent)
                {
                    StopPulse();
                    _urgent = urgent;
                    if (urgent) _pulse = Timer.transform.DOScale(_timerScale * 1.06f, 0.55f)
                        .SetLoops(-1, LoopType.Yoyo).SetEase(Ease.InOutSine).SetUpdate(true);
                }
            }
            if (_interactionPrompt != null)
            {
                _interactionPrompt.text = ViewState?.Prompt ?? string.Empty;
                _interactionPrompt.gameObject.SetActive(ViewState != null && !Dialogue.IsActive &&
                    !string.IsNullOrEmpty(ViewState.Prompt));
            }
        }
        private void StopPulse()
        {
            _pulse?.Kill();
            _pulse = null;
            _urgent = false;
            if (Timer != null) Timer.transform.localScale = _timerScale;
        }
        protected override void OnHide() { StopPulse(); base.OnHide(); }
        protected override void OnBeforeDestroy() { StopPulse(); base.OnBeforeDestroy(); }
    }
}
