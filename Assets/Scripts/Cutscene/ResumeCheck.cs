using System.Collections;
using CareerQuest;
using UnityEngine;
using TMPro;

public class ResumeCheck : MonoBehaviour
{
    [SerializeField] private GameObject _resume;
    [SerializeField] private GameObject _fly;
    [SerializeField] private GameObject _gameOptions;
    [SerializeField] private GameObject _normal;
    [SerializeField] private GameObject _tie;
    [SerializeField] private GameObject _socks;
    [SerializeField] private GameObject _tieAndSocks;
    [SerializeField] private TMP_Text _timeText;
    [SerializeField] private TMP_Text _sneezeText;
    [SerializeField] private TMP_Text _helloText;
    [SerializeField] private TMP_Text _dashText;

    private void Start()
    {
        var game = CareerQuestArchitecture.Interface;
        var session = game.GetModel<GameSessionModel>();
        var progress = game.GetModel<LevelProgressModel>();
        _gameOptions.SetActive(false);
        bool resume = session.HasItem(ItemId.Resume);
        _resume.SetActive(resume);
        _fly.SetActive(!resume);
        bool tie = session.HasItem(ItemId.Tie), socks = session.HasItem(ItemId.Socks);
        SetVisible(_normal, !tie && !socks);
        SetVisible(_tie, tie && !socks);
        SetVisible(_socks, socks && !tie);
        SetVisible(_tieAndSocks, tie && socks);
        if (resume)
        {
            int seconds = Mathf.CeilToInt(progress.TotalTime);
            _timeText.text = $"Time taken: {seconds / 60:00}:{seconds % 60:00}";
            _sneezeText.text = "Super Sneeze: " + session.GetUses(AbilityId.Sneeze);
            _helloText.text = "Dynamic Wave: " + session.GetUses(AbilityId.Wave);
            _dashText.text = "Power Dash: " + session.GetUses(AbilityId.Dash);
        }
        StartCoroutine(DisplayGameOptions());
    }
    private static void SetVisible(GameObject target, bool visible) { if (target != null) target.SetActive(visible); }
    private IEnumerator DisplayGameOptions()
    {
        yield return new WaitForSeconds(8);
        _gameOptions.SetActive(true);
    }
}
