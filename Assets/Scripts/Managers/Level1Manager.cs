using CareerQuest;
using CareerQuest.UI;
using UnityEngine;

public class Level1Manager : MonoBehaviour
{
    [SerializeField] private PlayerController _player;

    private static GameplayUIService UI => CareerQuestArchitecture.Interface.GetUtility<GameplayUIService>();
    private void Start()
    {
        UI.OpenFor(_player);
        PlayDialogue("Home.introDialog");
    }
    public void StartSneezeTriggerDialog() => PlayDialogue("Home.sneezeTriggerDialog", () =>
    {
        _player.Actions.SetEnabled(AbilityId.Sneeze, true);
        _player.Actions.TryPerform(AbilityId.Sneeze, true);
        PlayDialogue("Home.sneezeTutorialDialog", StartTimer);
    });
    public void StartComputerDialog() => PlayDialogue("Home.computerDialog", StartTimer);
    public void CheckForMissingItems()
    {
        if (!_player.HasTie || !_player.HasSocks || !_player.HasResume)
            PlayDialogue("Home.missingItemsDialog");
    }
    public void EndLevel() => CareerQuestArchitecture.Interface.SendCommand(new CompleteLevelCommand());
    private static void PlayDialogue(string id, System.Action completed = null) =>
        CareerQuestArchitecture.Interface.SendCommand(new PlayConfiguredDialogueCommand(id, completed));
    private static void StartTimer() => CareerQuestArchitecture.Interface.SendCommand(new ControlTimerCommand(TimerOperation.Play));
}
