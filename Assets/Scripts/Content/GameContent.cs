using UnityEngine;

namespace CareerQuest
{
    [CreateAssetMenu(menuName = "Career Quest/Game Content")]
    public sealed class GameContent : ScriptableObject
    {
        public bool UseUIKit = true;
        [Min(0)] public float StartingSeconds = LevelFlowSystem.DefaultStartingSeconds;
        public GameObject DialoguePanelPrefab;
        public GameObject HudPanelPrefab;
        public DialogueEntry[] Dialogues;
        public LevelRoute[] Levels;
        public static GameContent Load() => Resources.Load<GameContent>("CareerQuest/GameContent");
    }
}
