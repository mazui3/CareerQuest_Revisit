using QFramework;

namespace CareerQuest
{
    public sealed class CareerQuestArchitecture : Architecture<CareerQuestArchitecture>
    {
        internal static void ResetForPlayMode() => mArchitecture?.Deinit();

        protected override void Init()
        {
            RegisterUtility<ISceneGateway>(new InactiveSceneGateway());
            RegisterUtility<IGameSaveStorage>(new MemorySaveStorage());
            RegisterUtility<IDialogueCatalog>(new DialogueCatalog(new DialogueEntry[0]));
            RegisterModel(new GameSessionModel());
            RegisterModel(new LevelProgressModel());
            RegisterSystem(new DialogueSystem());
            RegisterSystem(new LevelTimerSystem());
            RegisterSystem(new GameSaveSystem());
            RegisterSystem(new LevelFlowSystem());
        }
    }
}
