using CareerQuest;
using QFramework;

namespace CareerQuest.UI
{
    public abstract class GameplayPanel : UIPanel
    {
        private IUnRegister _dialogueSubscription;
        private IUnRegister _timerSubscription;
        protected GameplayUIState ViewState { get; private set; }
        protected DialogueSystem Dialogue => CareerQuestArchitecture.Interface.GetSystem<DialogueSystem>();
        protected LevelTimerSystem Countdown => CareerQuestArchitecture.Interface.GetSystem<LevelTimerSystem>();

        protected override void OnOpen(IUIData uiData = null)
        {
            Unsubscribe();
            ViewState = (uiData as GameplayPanelData)?.State;
        }
        protected override void OnShow()
        {
            Unsubscribe();
            if (ViewState == null) return;
            ViewState.Changed += Render;
            _dialogueSubscription = CareerQuestArchitecture.Interface.RegisterEvent<DialogueChanged>(_ => Render());
            _timerSubscription = CareerQuestArchitecture.Interface.RegisterEvent<TimerChanged>(_ => Render());
            Render();
        }
        protected override void OnHide() => Unsubscribe();
        protected override void OnClose() { Unsubscribe(); ViewState = null; }
        protected override void OnBeforeDestroy() { Unsubscribe(); base.OnBeforeDestroy(); }
        private void Unsubscribe()
        {
            if (ViewState != null) ViewState.Changed -= Render;
            _dialogueSubscription?.UnRegister();
            _timerSubscription?.UnRegister();
            _dialogueSubscription = null;
            _timerSubscription = null;
        }
        protected abstract void Render();
    }
}
