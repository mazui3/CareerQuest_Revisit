using CareerQuest;
using CareerQuest.UI;
using UnityEngine;

public class LevelFinalManager : MonoBehaviour
{
    [SerializeField] private PlayerController _player;
    [SerializeField] private Collider2D _walkableArea;
    [SerializeField] private HiringManager _hiringManager;
    [SerializeField] private OfficeChairSpawner _chairSpawner;

    private enum Phase { Intro, Following, Briefing, Active, Closing, Complete }
    private Phase _phase;
    private bool _hitByChairIntroCompleted;
    private int _numberOfWhiteboardsCleaned;
    private PaperPile[] _paperPiles;
    private readonly System.Collections.Generic.HashSet<PaperPile> _sortedPaperPiles = new System.Collections.Generic.HashSet<PaperPile>();
    private static GameplayUIService UI => CareerQuestArchitecture.Interface.GetUtility<GameplayUIService>();

    private void Start()
    {
        _paperPiles = System.Array.FindAll(FindObjectsByType<PaperPile>(FindObjectsSortMode.None),
            pile => pile.gameObject.scene == gameObject.scene);
        foreach (var pile in _paperPiles) pile.Sorted += OnPaperPileSorted;
        _player.Movement.SetWalkableArea(_walkableArea);
        _player.Actions.SetEnabled(AbilityId.Dash, false);
        _player.Actions.SetEnabled(AbilityId.Bow, true);
        UI.OpenFor(_player);
        UI.SetMission(string.Empty);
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
            foreach (var pile in _paperPiles) pile.SetTaskActive(true);
            UpdateMission();
            _player.Actions.SetEnabled(AbilityId.Sneeze, true);
            _player.Actions.SetEnabled(AbilityId.Wave, true);
            CareerQuestArchitecture.Interface.SendCommand(new ControlTimerCommand(TimerOperation.Play));
            _chairSpawner.StartSpawning();
        });
    }
    public void StartHitByChairIntroDialog()
    {
        if (_phase != Phase.Active) return;
        _hiringManager.RecordChairHit();
        if (_hitByChairIntroCompleted) return;
        _hitByChairIntroCompleted = true;
        _player.Actions.SetEnabled(AbilityId.Dash, true);
        _chairSpawner.StopSpawning();
        PlayDialogue("Interview.hitByChairIntroDialog", () =>
        {
            if (_phase == Phase.Active) _chairSpawner.StartSpawning();
        });
    }
    public void UpdateWhiteboardTask()
    {
        if (_phase != Phase.Active) return;
        _numberOfWhiteboardsCleaned++;
        UpdateMission();
        TryCompleteInterview();
    }
    private void OnPaperPileSorted(PaperPile pile)
    {
        if (_phase != Phase.Active || !_sortedPaperPiles.Add(pile)) return;
        UpdateMission();
        TryCompleteInterview();
    }
    private void UpdateMission() => UI.SetMission(
        $"Clean whiteboards: {_numberOfWhiteboardsCleaned}/3 | Sort paper piles: {_sortedPaperPiles.Count}/{_paperPiles.Length}");

    private void OnDestroy()
    {
        if (_paperPiles == null) return;
        foreach (var pile in _paperPiles)
            if (pile != null) pile.Sorted -= OnPaperPileSorted;
    }
    private void TryCompleteInterview()
    {
        if (_phase != Phase.Active || _numberOfWhiteboardsCleaned < 3 ||
            _sortedPaperPiles.Count < _paperPiles.Length) return;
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
