using CareerQuest;
using UnityEngine;

// UnityEvent entry points used by the existing menu buttons.
public class GameManager : MonoBehaviour
{
    private static GameManager instance;
    public static GameManager GetInstance() => instance;
    private void Awake() => instance = this;
    private void OnDestroy() { if (instance == this) instance = null; }
    public void StartGame() => CareerQuestArchitecture.Interface.SendCommand(new NewGameCommand());
    public void GoToMenu() => CareerQuestArchitecture.Interface.GetSystem<LevelFlowSystem>().GoToMenu();
    public void QuitGame()
    {
        CareerQuestArchitecture.Interface.GetSystem<GameSaveSystem>().Save();
        Application.Quit();
    }
    public void SetMasterVolume(float volume) => CareerQuestArchitecture.Interface.GetSystem<GameSaveSystem>().SetMasterVolume(volume);
    public float GetMasterVolume() => CareerQuestArchitecture.Interface.GetSystem<GameSaveSystem>().MasterVolume;
    public void helloWorld() => Debug.Log("Hello world.");
}
