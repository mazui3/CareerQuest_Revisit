using System;
using QFramework;

namespace CareerQuest.UI
{
    // Scene context and presentation state shared by the UIKit panels.
    public sealed class GameplayUIState
    {
        public event Action Changed;
        public PlayerController Player;
        public PlayerInteract Interaction;
        public string Prompt = string.Empty;
        public string Mission = string.Empty;
        public void Refresh() => Changed?.Invoke();
    }

    public class GameplayPanelData : UIPanelData
    {
        public GameplayUIState State;
    }
}
