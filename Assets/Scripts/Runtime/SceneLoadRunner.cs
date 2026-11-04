using System.Collections;
using CareerQuest.UI;
using QFramework;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CareerQuest
{
    public sealed class SceneLoadRunner : MonoBehaviour, ISceneGateway
    {
        private IUnRegister _saveErrors;
        private IUnRegister _settings;
        private GameplayUIService _gameplayUI;
        private LevelTimerSystem _timer;
        private LevelFlowSystem _flow;
        public string CurrentScene => SceneManager.GetActiveScene().name;
        public bool IsLoading { get; private set; }

        internal void Configure()
        {
            var game = CareerQuestArchitecture.Interface;
            _gameplayUI = new GameplayUIService();
            game.RegisterUtility(_gameplayUI);
            _timer = game.GetSystem<LevelTimerSystem>();
            _flow = game.GetSystem<LevelFlowSystem>();
            game.RegisterUtility<ISceneGateway>(this);
            game.RegisterUtility<IGameSaveStorage>(new FileSaveStorage(System.IO.Path.Combine(Application.persistentDataPath, "CareerQuest")));
            var content = GameContent.Load();
            if (content != null)
            {
                game.RegisterUtility<IDialogueCatalog>(new DialogueCatalog(content.Dialogues));
                _flow.Configure(content.Levels, content.StartingSeconds);
            }
            else Debug.LogError("Missing Resources/CareerQuest/GameContent.asset.");
            _saveErrors = game.RegisterEvent<SaveFailed>(e => Debug.LogWarning("Career Quest save: " + e.Message));
            _settings = game.RegisterEvent<SettingsChanged>(_ => AudioListener.volume = game.GetSystem<GameSaveSystem>().MasterVolume);
            game.GetSystem<GameSaveSystem>().Load();
            SceneManager.sceneLoaded += OnSceneLoaded;
            SceneManager.sceneUnloaded += OnSceneUnloaded;
        }
        private void Update() { if (_timer != null && !IsLoading) _timer.Tick(Time.deltaTime); }
        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            _gameplayUI.Close();
            _flow.EnterScene(scene.name);
        }
        private void OnSceneUnloaded(Scene scene) => _gameplayUI.CloseScene(scene);
        public void Load(string scene)
        {
            if (IsLoading) return;
            if (!Application.CanStreamedLevelBeLoaded(scene))
            {
                Debug.LogError("Scene is missing from Build Settings: " + scene);
                return;
            }
            IsLoading = true;
            _gameplayUI.Close();
            _timer.Pause();
            CareerQuestArchitecture.Interface.GetSystem<DialogueSystem>().Cancel();
            var player = FindObjectOfType<PlayerController>();
            if (player != null)
            {
                player.InputMode.Acquire(this);
                player.Actions.CancelCurrent();
            }
            StartCoroutine(LoadAsync(scene));
        }
        private IEnumerator LoadAsync(string scene)
        {
            try { yield return SceneManager.LoadSceneAsync(scene, LoadSceneMode.Single); }
            finally { IsLoading = false; }
        }
        private void OnApplicationPause(bool paused) { if (paused) CareerQuestArchitecture.Interface.GetSystem<GameSaveSystem>().Save(); }
        private void OnApplicationQuit() => CareerQuestArchitecture.Interface.GetSystem<GameSaveSystem>().Save();
        private void OnDestroy()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneUnloaded -= OnSceneUnloaded;
            _gameplayUI?.Close();
            _saveErrors?.UnRegister();
            _settings?.UnRegister();
        }
    }
}
