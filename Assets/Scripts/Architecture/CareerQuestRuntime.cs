using UnityEngine;

namespace CareerQuest
{
    internal static class CareerQuestRuntime
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetArchitecture() => CareerQuestArchitecture.ResetForPlayMode();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void InitializeServices()
        {
            var runner = new GameObject("Career Quest Services").AddComponent<SceneLoadRunner>();
            Object.DontDestroyOnLoad(runner.gameObject);
            runner.Configure();
        }
    }
}
