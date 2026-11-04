using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using CareerQuest.UI;
using QFramework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace CareerQuest.EditorChecks
{
    internal static class LevelSceneIsolationChecks
    {
        private static string DirectoryPath => Path.GetFullPath(Path.Combine(Application.dataPath, "../Temp/CareerQuestVerification"));
        private const string RunningKey = "CareerQuest.IsolationCheck.Running";
        private const string PreviousStartKey = "CareerQuest.IsolationCheck.PreviousStart";

        [InitializeOnLoadMethod]
        private static void Initialize()
        {
            SceneManager.sceneLoaded -= OnLoaded;
            SceneManager.sceneLoaded += OnLoaded;
            EditorApplication.playModeStateChanged -= RestoreStartScene;
            EditorApplication.playModeStateChanged += RestoreStartScene;
        }
        [MenuItem("Tools/Career Quest/Run Isolated Level1 Startup Check")]
        private static void StartIsolatedRun()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            SessionState.SetString(PreviousStartKey, EditorSceneManager.playModeStartScene == null
                ? string.Empty : AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene));
            SessionState.SetBool(RunningKey, true);
            System.IO.Directory.CreateDirectory(DirectoryPath);
            File.WriteAllText(Path.Combine(DirectoryPath, "LevelIsolation.request"), "Verify Level1 startup without legacy UI objects.");
            EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/Scenes/Level1.unity");
            EditorApplication.isPlaying = true;
        }
        private static void RestoreStartScene(PlayModeStateChange state)
        {
            if (state != PlayModeStateChange.EnteredEditMode || !SessionState.GetBool(RunningKey, false)) return;
            string previous = SessionState.GetString(PreviousStartKey, string.Empty);
            EditorSceneManager.playModeStartScene = string.IsNullOrEmpty(previous) ? null : AssetDatabase.LoadAssetAtPath<SceneAsset>(previous);
            SessionState.SetBool(RunningKey, false);
        }
        private static void OnLoaded(Scene scene, LoadSceneMode mode)
        {
            string request = Path.Combine(DirectoryPath, "LevelIsolation.request");
            if (!Application.isPlaying || scene.name != "Level1" || !File.Exists(request)) return;
            File.Delete(request);
            var runner = Object.FindObjectOfType<SceneLoadRunner>();
            if (runner != null) runner.StartCoroutine(Check(scene));
        }

        [MenuItem("Tools/Career Quest/Verify Level1 Without Legacy UI")]
        private static void Run()
        {
            var scene = SceneManager.GetActiveScene();
            var runner = Object.FindObjectOfType<SceneLoadRunner>();
            if (!Application.isPlaying || scene.name != "Level1" || runner == null)
            {
                Debug.LogWarning("Run this check in a freshly started Level1 in Play Mode.");
                return;
            }
            runner.StartCoroutine(Check(scene));
        }

        private static IEnumerator Check(Scene scene)
        {
            var game = CareerQuestArchitecture.Interface;
            var timer = game.GetSystem<LevelTimerSystem>();
            if (timer.IsRunning || timer.ElapsedSeconds != 0)
            {
                Debug.LogWarning("Isolation check requires a fresh level before its timer starts.");
                yield break;
            }
            var previous = new Dictionary<GameObject, bool>();
            foreach (var root in scene.GetRootGameObjects())
            foreach (var node in root.GetComponentsInChildren<Transform>(true))
            {
                var target = node.gameObject;
                bool retiredComponent = false;
                foreach (var component in target.GetComponents<MonoBehaviour>())
                {
                    if (component == null) continue;
                    string type = component.GetType().FullName;
                    if (type == "UIManager" || type == "DataTracker" || type == "Timer" || type == "DictionaryDialogs")
                        retiredComponent = true;
                }
                bool legacy = retiredComponent || (target.GetComponent<Canvas>() != null && target.GetComponentInParent<UIRoot>() == null) ||
                    target.name.StartsWith("Mobile Controls", StringComparison.OrdinalIgnoreCase);
                if (legacy) previous[target] = target.activeSelf;
            }
            float remaining = timer.RemainingSeconds;
            string failure = null;
            try
            {
                foreach (var target in previous.Keys) target.SetActive(false);
                yield return null; // Let all level Start methods run with the old objects disabled.
                var ui = game.GetUtility<GameplayUIService>();
                var dialogue = game.GetSystem<DialogueSystem>();
                if (ui == null || !ui.IsOpen || !dialogue.IsActive) failure = "Panels/dialogue need a legacy object to start.";
                timer.Play();
                float before = timer.ElapsedSeconds;
                yield return null;
                yield return null;
                if (timer.ElapsedSeconds <= before) failure = "Countdown stopped without the old Timer object.";
                var root = UIRoot.Instance;
                if (root.GetComponentsInChildren<QFramework.Example.UIDialoguePanel>(true).Length != 1 ||
                    root.GetComponentsInChildren<QFramework.Example.UIGameHUD>(true).Length != 1)
                    failure = "Duplicate/missing UIKit panels.";
                if (typeof(Level1Manager).GetField("_uIManager", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic) != null)
                    failure = "Level1Manager still has the legacy UIManager field.";
            }
            finally
            {
                timer.BeginLevel(remaining);
                foreach (var pair in previous) if (pair.Key != null) pair.Key.SetActive(pair.Value);
            }
            string result = failure == null
                ? "PASS: Level1 opens UIKit dialogue/HUD and advances its timer with legacy UIManager, Canvas, DataTracker and Mobile Controls disabled; no legacy Level1Manager reference."
                : "FAIL: " + failure;
            if (failure == null) Debug.Log(result); else Debug.LogError(result);
            System.IO.Directory.CreateDirectory(DirectoryPath);
            File.WriteAllText(Path.Combine(DirectoryPath, "LevelIsolation-result.txt"), result);
            if (SessionState.GetBool(RunningKey, false)) EditorApplication.isPlaying = false;
        }
    }
}
