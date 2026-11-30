using QFramework;
using UnityEngine;
using UnityEngine.SceneManagement;
using DialoguePanel = QFramework.Example.UIDialoguePanel;
using HudPanel = QFramework.Example.UIGameHUD;

namespace CareerQuest.UI
{
    // Owned by the persistent services host, not by a GameObject in each level.
    public sealed class GameplayUIService : IUtility
    {
        private GameplayUIState _view;
        private DialoguePanel _dialoguePanel;
        private HudPanel _hud;
        private Scene _scene;
        private int _lastAdvanceFrame = -1;
        public bool IsOpen => _dialoguePanel != null && _hud != null;

        public void OpenFor(PlayerController player)
        {
            if (player == null) throw new System.ArgumentNullException(nameof(player));
            if (IsOpen && _view != null && _view.Player == player) return;
            Close();
            var content = GameContent.Load();
            if (content == null || !content.UseUIKit || content.DialoguePanelPrefab == null || content.HudPanelPrefab == null ||
                content.DialoguePanelPrefab.GetComponent<DialoguePanel>() == null || content.HudPanelPrefab.GetComponent<HudPanel>() == null)
                throw new System.InvalidOperationException("GameContent must enable UIKit and reference the dialogue and HUD prefabs.");

            _scene = player.gameObject.scene;
            _view = new GameplayUIState { Player = player, Interaction = player.Interaction };
            if (_view.Interaction != null)
            {
                _view.Interaction.TargetChanged += RefreshPrompt;
            }
            GameUIRoot.Ensure();
            if (UIKit.Config.PanelLoaderPool is GamePanelLoaderPool existing) existing.Configure(content);
            else UIKit.Config.PanelLoaderPool = new GamePanelLoaderPool(content, UIKit.Config.PanelLoaderPool);
            var data = new GameplayPanelData { State = _view };
            _dialoguePanel = UIKit.OpenPanel<DialoguePanel>(UILevel.PopUI, data, prefabName: "UIDialoguePanel");
            _hud = UIKit.OpenPanel<HudPanel>(UILevel.Common, data, prefabName: "UIGameHUD");
            RefreshPrompt();
        }

        public bool AdvanceDialogue()
        {
            var game = CareerQuestArchitecture.Interface;
            var dialogue = game.GetSystem<DialogueSystem>();
            if (_lastAdvanceFrame == Time.frameCount) return dialogue.IsActive;
            _lastAdvanceFrame = Time.frameCount;
            if (_dialoguePanel != null && _dialoguePanel.IsRevealing)
            {
                _dialoguePanel.CompleteReveal();
                return true;
            }
            game.SendCommand(new AdvanceDialogueCommand());
            return dialogue.IsActive;
        }

        public void SetMission(string text)
        {
            if (_view == null) return;
            _view.Mission = text ?? string.Empty;
            _view.Refresh();
        }

        public void ShowInteractionPrompt(string text)
        {
            if (_view == null) return;
            _view.Prompt = text;
            _view.Refresh();
        }
        private void RefreshPrompt()
        {
            if (_view == null) return;
            var interaction = _view.Interaction;
            if (interaction != null && interaction.HasTarget)
                ShowInteractionPrompt(interaction.IsDoor ? "Press E to open the door." : "Press E to pick up item.");
            else
            {
                _view.Prompt = string.Empty;
                _view.Refresh();
            }
        }
        public void CloseScene(Scene scene) { if (_view != null && _scene == scene) Close(); }
        public void Close()
        {
            if (_view != null && _view.Interaction != null)
            {
                _view.Interaction.TargetChanged -= RefreshPrompt;
            }
            if (_dialoguePanel != null) UIKit.ClosePanel(_dialoguePanel);
            if (_hud != null) UIKit.ClosePanel(_hud);
            bool hadContext = _view != null;
            _dialoguePanel = null;
            _hud = null;
            _view = null;
            _lastAdvanceFrame = -1;
            if (hadContext) CareerQuestArchitecture.Interface.GetSystem<DialogueSystem>().Cancel();
        }
    }
}
