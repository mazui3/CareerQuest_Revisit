using CareerQuest;
using CareerQuest.UI;
using UnityEngine;

public class Level2Manager : MonoBehaviour
{
    [SerializeField] private PlayerController _player;
    [SerializeField] private Collider2D _walkableArea;
    private bool _waveTutorialStarted;
    private bool _elevatorDialogStarted;
    private static GameplayUIService UI => CareerQuestArchitecture.Interface.GetUtility<GameplayUIService>();

    private void Start()
    {
        _player.Movement.SetWalkableArea(_walkableArea);
        UI.OpenFor(_player);
        UI.SetMission("Take the elevator downstairs.");
        _player.Actions.SetEnabled(AbilityId.Sneeze, true);
        CareerQuestArchitecture.Interface.SendCommand(new ControlTimerCommand(TimerOperation.Play));
        PlayDialogue("Hallway.introDialog");
    }
    public void StartNeighbour1Dialog() => PlayDialogue("Hallway.neighbour1Dialog");
    public void StartNeighbour2Dialog() => PlayDialogue("Hallway.neighbour2Dialog");
    public void StartNeighbour3Dialog() => PlayDialogue("Hallway.neighbour3Dialog");
    public void StartElevatorDialog()
    {
        if (_elevatorDialogStarted) return;
        _elevatorDialogStarted = true;
        PlayDialogue("Hallway.elevatorDialog");
    }
    public void StartDialog(string[] lines) => CareerQuestArchitecture.Interface.SendCommand(new PlayDialogueCommand(lines));
    public void StartWaveTutorialDialog()
    {
        if (_waveTutorialStarted) return;
        _waveTutorialStarted = true;
        PlayDialogue("Hallway.waveTutorialDialog", () => _player.Actions.SetEnabled(AbilityId.Wave, true));
    }
    public void EndLevel() => CareerQuestArchitecture.Interface.SendCommand(new CompleteLevelCommand());
    private static void PlayDialogue(string id, System.Action completed = null) =>
        CareerQuestArchitecture.Interface.SendCommand(new PlayConfiguredDialogueCommand(id, completed));
}
