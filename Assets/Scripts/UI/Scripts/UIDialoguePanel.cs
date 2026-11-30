using CareerQuest.UI;
using DG.Tweening;
using UnityEngine;

namespace QFramework.Example
{
    public class UIDialoguePanelData : GameplayPanelData { }

    // Keep this script's GUID and the existing Designer bindings.
    public partial class UIDialoguePanel : GameplayPanel
    {
        [SerializeField, Min(0)] private float _charactersPerSecond = 40;
        private PanelMotion _motion;
        private Tween _reveal;
        private string _renderedLine;
        public bool IsRevealing => _reveal != null && _reveal.IsActive() && _reveal.IsPlaying();

        protected override void OnInit(IUIData uiData = null)
        {
            mData = new UIDialoguePanelData();
            if (DialogText != null) _motion = new PanelMotion(DialogText.transform.parent.gameObject);
        }
        protected override void OnOpen(IUIData uiData = null)
        {
            mData = uiData as UIDialoguePanelData ?? new UIDialoguePanelData { State = (uiData as GameplayPanelData)?.State };
            base.OnOpen(mData);
        }
        protected override void Render()
        {
            _motion?.SetVisible(Dialogue.IsActive);
            if (NameText != null)
            {
                NameText.text = Dialogue.CurrentSpeaker;
                NameText.transform.parent.gameObject.SetActive(
                    Dialogue.IsActive && !string.IsNullOrEmpty(Dialogue.CurrentSpeaker));
            }
            if (!Dialogue.IsActive)
            {
                _reveal?.Kill();
                _reveal = null;
                _renderedLine = null;
                return;
            }
            if (DialogText == null || _renderedLine == Dialogue.CurrentLine) return;
            _renderedLine = Dialogue.CurrentLine;
            _reveal?.Kill();
            DialogText.text = Dialogue.CurrentText;
            DialogText.maxVisibleCharacters = int.MaxValue;
            DialogText.ForceMeshUpdate();
            int count = DialogText.textInfo.characterCount;
            if (_charactersPerSecond <= 0 || count == 0) { _reveal = null; return; }
            DialogText.maxVisibleCharacters = 0;
            _reveal = DOVirtual.Int(0, count, count / _charactersPerSecond,
                    visible => { if (DialogText != null) DialogText.maxVisibleCharacters = visible; })
                .SetEase(Ease.Linear).SetUpdate(true).OnComplete(() => _reveal = null);
        }
        public void CompleteReveal() => _reveal?.Complete();
        protected override void OnHide()
        {
            _reveal?.Kill();
            _reveal = null;
            _renderedLine = null;
            _motion?.Reset();
            base.OnHide();
        }
        protected override void OnBeforeDestroy()
        {
            _reveal?.Kill();
            _motion?.Reset();
            base.OnBeforeDestroy();
        }
    }
}
