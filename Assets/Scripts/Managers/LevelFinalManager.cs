using CareerQuest;
using CareerQuest.UI;
using UnityEngine;

public class LevelFinalManager : MonoBehaviour
{
    [SerializeField] private PlayerController _player;
    [SerializeField] private HiringManager _hiringManager;
    [SerializeField] private OfficeChairSpawner _chairSpawner;

    private enum Phase { Intro, Following, Briefing, Active, Closing, Complete }
    private Phase _phase;
    private bool _hitByChairIntroCompleted;
    private int _numberOfWhiteboardsCleaned;
    private static GameplayUIService UI => CareerQuestArchitecture.Interface.GetUtility<GameplayUIService>();

    private void Start()
    {
        UI.OpenFor(_player);
        _chairSpawner.StopSpawning();
        PlayDialogue("Interview.introDialog", () =>
        {
            _phase = Phase.Following;
            _hiringManager.MoveToPosition2();
        });
    }
    public void StartInterviewDialog()
    {
        if (_phase != Phase.Following) return;
        _phase = Phase.Briefing;
        PlayDialogue("Interview.interviewDialog", () =>
        {
            if (_phase != Phase.Briefing) return;
            _phase = Phase.Active;
            _player.Actions.SetEnabled(AbilityId.Sneeze, true);
            _player.Actions.SetEnabled(AbilityId.Wave, true);
            _player.Actions.SetEnabled(AbilityId.Dash, true);
            CareerQuestArchitecture.Interface.SendCommand(new ControlTimerCommand(TimerOperation.Play));
            _chairSpawner.StartSpawning();
        });
    }
    public void StartHitByChairIntroDialog()
    {
        if (_hitByChairIntroCompleted || _phase != Phase.Active) return;
        _hitByChairIntroCompleted = true;
        _chairSpawner.StopSpawning();
        PlayDialogue("Interview.hitByChairIntroDialog", () =>
        {
            if (_phase == Phase.Active) _chairSpawner.StartSpawning();
        });
    }
    public void UpdateWhiteboardTask()
    {
        if (_phase != Phase.Active || ++_numberOfWhiteboardsCleaned < 3) return;
        _phase = Phase.Closing;
        _chairSpawner.StopSpawning();
        _hiringManager.MoveCloseToPlayer(_player.transform);
        PlayDialogue("Interview.interviewClosingDialog", () =>
        {
            if (_phase != Phase.Closing) return;
            _phase = Phase.Complete;
            CareerQuestArchitecture.Interface.SendCommand(new CompleteLevelCommand());
        });
    }
    private static void PlayDialogue(string id, System.Action completed = null) =>
        CareerQuestArchitecture.Interface.SendCommand(new PlayConfiguredDialogueCommand(id, completed));
}
