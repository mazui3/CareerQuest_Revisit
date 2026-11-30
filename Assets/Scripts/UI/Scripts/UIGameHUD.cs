using CareerQuest.UI;
using CareerQuest;
using System.Collections.Generic;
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
        private CanvasGroup _visibility;
        private Tween _missionSlide;
        private Vector2 _missionPosition;
        private string _missionText;
        private bool _missionSlidePending;
        [SerializeField] private ActionIcon _actionIconPrefab;
        [SerializeField] private Sprite _sneezeIcon;
        [SerializeField] private Sprite _waveIcon;
        [SerializeField] private Sprite _bowIcon;
        [SerializeField] private Sprite _fartIcon;
        private IUnRegister _abilitiesSubscription;
        private readonly Dictionary<AbilityId, ActionIcon> _actionIcons = new Dictionary<AbilityId, ActionIcon>();

        // Temporary display mapping. Dash is the existing fart ability ID.
        private static readonly AbilityId[] DisplayActions = { AbilityId.Sneeze, AbilityId.Wave, AbilityId.Dash, AbilityId.Bow };

        private void RefreshActions()
        {
            if (_actionIconPrefab == null || ActionUI == null) return;
            var session = CareerQuestArchitecture.Interface.GetModel<GameSessionModel>();
            // A run reset clears the list; ordinary unlocks only append, preserving existing positions.
            if (!session.IsUnlocked(AbilityId.Sneeze) && !session.IsUnlocked(AbilityId.Wave) && !session.IsUnlocked(AbilityId.Dash) && !session.IsUnlocked(AbilityId.Bow))
            {
                foreach (var icon in _actionIcons.Values)
                {
                    icon.gameObject.SetActive(false);
                    Destroy(icon.gameObject);
                }
                _actionIcons.Clear();
            }
            foreach (var ability in DisplayActions)
            {
                if (!session.IsUnlocked(ability) || _actionIcons.ContainsKey(ability)) continue;
                var icon = Instantiate(_actionIconPrefab, ActionUI.transform, false);
                icon.name = "ActionIcon_" + ability;
                switch (ability)
                {
                    case AbilityId.Sneeze: icon.Display(_sneezeIcon, "F"); break;
                    case AbilityId.Bow: icon.Display(_bowIcon, "B"); break;
                    case AbilityId.Wave: icon.Display(_waveIcon, "Q"); break;
                    case AbilityId.Dash: icon.Display(_fartIcon, "Space"); break;
                }
                icon.transform.SetAsLastSibling();
                icon.gameObject.SetActive(true);
                _actionIcons.Add(ability, icon);
            }
        }

        protected override void OnShow()
        {
            base.OnShow();
            _abilitiesSubscription?.UnRegister();
            _abilitiesSubscription = CareerQuestArchitecture.Interface.RegisterEvent<AbilitiesChanged>(_ => RefreshActions());
            RefreshActions();
        }

        private void UnsubscribeActions()
        {
            _abilitiesSubscription?.UnRegister();
            _abilitiesSubscription = null;
        }

        protected override void OnInit(IUIData uiData = null)
        {
            mData = new UIGameHUDData();
            _visibility = GetComponent<CanvasGroup>();
            if (_visibility == null) _visibility = gameObject.AddComponent<CanvasGroup>();
            if (Mission != null)
            {
                Mission.raycastTarget = false;
                _missionPosition = Mission.rectTransform.anchoredPosition;
            }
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
            // Keep the panel subscribed while hidden so dialogue completion can show it again.
            bool visible = !Dialogue.IsActive;
            if (_visibility != null)
            {
                _visibility.alpha = visible ? 1 : 0;
                _visibility.interactable = visible;
                _visibility.blocksRaycasts = visible;
            }
            if (Mission != null)
            {
                string mission = ViewState?.Mission ?? string.Empty;
                if (_missionText != mission)
                {
                    StopMissionSlide();
                    _missionText = mission;
                    _missionSlidePending = !string.IsNullOrEmpty(mission);
                }
                Mission.text = mission;
                Mission.gameObject.SetActive(visible && !string.IsNullOrEmpty(mission));
                if (!visible) StopMissionSlide();
                else if (_missionSlidePending && !string.IsNullOrEmpty(mission))
                {
                    _missionSlidePending = false;
                    PlayMissionSlide();
                }
            }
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
        private void PlayMissionSlide()
        {
            StopMissionSlide();
            Canvas.ForceUpdateCanvases();
            var rect = Mission.rectTransform;
            var parent = rect.parent as RectTransform;
            var canvas = Mission.GetComponentInParent<Canvas>();
            if (parent == null || canvas == null) return;
            var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            // Convert screen top to the text parent's coordinates, respecting
            // Canvas scaling and anchors. Move the entire text above that edge.
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(parent,
                new Vector2(Screen.width * 0.5f, Screen.height), camera, out var screenTop)) return;
            var corners = new Vector3[4];
            rect.GetWorldCorners(corners);
            float bottom = float.PositiveInfinity;
            foreach (var corner in corners) bottom = Mathf.Min(bottom, parent.InverseTransformPoint(corner).y);
            rect.anchoredPosition = _missionPosition + Vector2.up * Mathf.Max(0, screenTop.y - bottom + 24f);
            _missionSlide = rect.DOAnchorPos(_missionPosition, 0.45f)
                .SetEase(Ease.OutCubic).SetUpdate(true).OnComplete(() => _missionSlide = null);
        }
        private void StopMissionSlide()
        {
            _missionSlide?.Kill();
            _missionSlide = null;
            if (Mission != null) Mission.rectTransform.anchoredPosition = _missionPosition;
        }
        protected override void OnHide() { UnsubscribeActions(); StopPulse(); StopMissionSlide(); base.OnHide(); }
        protected override void OnClose() { UnsubscribeActions(); StopPulse(); StopMissionSlide(); base.OnClose(); }
        protected override void OnBeforeDestroy() { UnsubscribeActions(); StopPulse(); StopMissionSlide(); base.OnBeforeDestroy(); }
    }
}
