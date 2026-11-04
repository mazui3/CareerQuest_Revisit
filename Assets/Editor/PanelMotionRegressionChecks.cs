using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CareerQuest.EditorChecks
{
    // These checks need Unity's native Object null semantics, not the standalone logic runner.
    internal static class PanelMotionRegressionChecks
    {
        private static string OutputDirectory => Path.GetFullPath(Path.Combine(Application.dataPath, "../Temp/CareerQuestVerification"));

        [InitializeOnLoadMethod]
        private static void Initialize() => EditorApplication.delayCall += RunRequested;

        private static void RunRequested()
        {
            string request = Path.Combine(OutputDirectory, "PanelMotion.request");
            if (EditorApplication.isPlayingOrWillChangePlaymode || !File.Exists(request)) return;
            File.Delete(request);
            Run();
        }

        [MenuItem("Tools/Career Quest/Verify Panel Motion")]
        private static void Run()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("Run Panel Motion checks outside Play Mode.");
                return;
            }
            Scene preview = EditorSceneManager.NewPreviewScene();
            GameObject content = null;
            string result;
            try
            {
                content = new GameObject("Dialog regression", typeof(RectTransform));
                SceneManager.MoveGameObjectToScene(content, preview);
                Type motionType = typeof(GameContent).Assembly.GetType("CareerQuest.UI.PanelMotion", true);
                object motion = Activator.CreateInstance(motionType, new object[] { content });
                var group = content.GetComponent<CanvasGroup>();
                Check(group != null, "Missing CanvasGroup is created");

                Activator.CreateInstance(motionType, new object[] { content });
                Check(content.GetComponents<CanvasGroup>().Length == 1, "Existing CanvasGroup is reused");

                UnityEngine.Object.DestroyImmediate(group);
                motionType.GetMethod("SetVisible").Invoke(motion, new object[] { false });
                Check(content.GetComponent<CanvasGroup>() != null, "Destroyed CanvasGroup is recovered");

                UnityEngine.Object.DestroyImmediate(content.GetComponent<CanvasGroup>());
                motionType.GetMethod("Reset").Invoke(motion, null);
                Check(content.GetComponent<CanvasGroup>() == null, "Cleanup does not recreate destroyed components");

                UnityEngine.Object.DestroyImmediate(content);
                motionType.GetMethod("SetVisible").Invoke(motion, new object[] { false });
                motionType.GetMethod("Reset").Invoke(motion, null);
                result = "PASS: 5 native Unity PanelMotion checks (missing, existing, destroyed component and content teardown).";
                Debug.Log(result);
            }
            catch (Exception exception)
            {
                if (exception is TargetInvocationException invocation && invocation.InnerException != null) exception = invocation.InnerException;
                result = "FAIL: " + exception;
                Debug.LogError(result);
            }
            finally
            {
                if (content != null) UnityEngine.Object.DestroyImmediate(content);
                EditorSceneManager.ClosePreviewScene(preview);
            }
            Directory.CreateDirectory(OutputDirectory);
            File.WriteAllText(Path.Combine(OutputDirectory, "PanelMotion-result.txt"), result);
        }

        private static void Check(bool passed, string message)
        {
            if (!passed) throw new InvalidOperationException(message);
        }
    }
}
