using System;
using System.IO;
using CareerQuest;
using QFramework;

internal static partial class Regression
{
    private sealed class Scenes : ISceneGateway
    {
        public string CurrentScene { get; private set; } = "Opening";
        public bool IsLoading { get; private set; }
        public string Requested;
        public int Loads;
        public bool FailLoads;
        public void Load(string scene) { Requested = scene; Loads++; IsLoading = !FailLoads; }
        public void Arrive(LevelFlowSystem flow) => Enter(Requested, flow);
        public void Enter(string scene, LevelFlowSystem flow)
        {
            CurrentScene = scene;
            IsLoading = false;
            flow.EnterScene(scene);
        }
    }
    private sealed class FutureSave : IGameSaveStorage
    {
        public bool Written;
        public GameSaveData Load() => new GameSaveData { Version = GameSaveData.CurrentVersion + 1 };
        public void Save(GameSaveData data) => Written = true;
    }
    private static void CheckMigration(IArchitecture game)
    {
        var scenes = new Scenes();
        game.RegisterUtility<ISceneGateway>(scenes);
        var flow = game.GetSystem<LevelFlowSystem>();
        var timer = game.GetSystem<LevelTimerSystem>();
        var session = game.GetModel<GameSessionModel>();
        var saves = game.GetSystem<GameSaveSystem>();
        saves.Load();
        flow.StartNewGame();
        Check(scenes.Requested == "Level1", "new game uses the configured home route");
        scenes.Arrive(flow);
        timer.Play(); timer.Tick(10);
        game.SendCommand(new CollectItemCommand(ItemId.Resume));
        flow.CompleteCurrentLevel();
        int loads = scenes.Loads;
        flow.CompleteCurrentLevel();
        Check(scenes.Loads == loads && scenes.Requested == "Level2", "duplicate exit events do not load or settle twice");
        Check(saves.UnlockedStage == 2, "completing home saves unlocked progress");
        scenes.Arrive(flow); timer.Play(); timer.Tick(20);
        flow.CompleteCurrentLevel();
        Check(scenes.Requested == "MiniLevels" && flow.TransitionSegment == 1, "hallway uses the first map transition");
        scenes.Arrive(flow); flow.ContinueTransition();
        Check(scenes.Requested == "Level3Cutscene", "map continues to the explicit travel route");
        scenes.Arrive(flow); flow.CompleteCurrentLevel(22.5f);
        Check(scenes.Requested == "MiniLevels" && flow.TransitionSegment == 2, "travel uses measured time and the second map transition");
        scenes.Arrive(flow); flow.ContinueTransition(); scenes.Arrive(flow);
        Check(scenes.CurrentScene == "LevelFinal", "travel map continues to the interview");
        timer.Play(); timer.Tick(30);
        flow.CompleteCurrentLevel();
        Check(scenes.Requested == "FinalCutscene" && Near(game.GetModel<LevelProgressModel>().TotalTime, 82.5f), "final result includes measured times from all four stages");
        Check(saves.SuccessfulRuns == 1 && Near(saves.BestRunSeconds, 82.5f), "successful runs persist best total and completion count");
        flow.CompleteCurrentLevel();
        Check(saves.SuccessfulRuns == 1, "duplicate final events cannot increment successful runs");
        scenes.Arrive(flow); flow.StartNewGame(); scenes.Arrive(flow);
        Check(!session.HasItem(ItemId.Resume) && flow.TransitionSegment == 1 && saves.SuccessfulRuns == 1 && saves.UnlockedStage == 5, "new run resets transient state and transition segment while preserving permanent progress");

        var catalog = new DialogueCatalog(new[] { new DialogueEntry { Id = "sample", Lines = new[] {
            new DialogueLine { Speaker = "Alex", Text = "Hello" },
            new DialogueLine { Speaker = "", Text = "New skill acquired: Wave" } } } });
        game.RegisterUtility<IDialogueCatalog>(catalog);
        var dialogue = game.GetSystem<DialogueSystem>();
        game.SendCommand(new PlayConfiguredDialogueCommand("sample"));
        Check(dialogue.CurrentSpeaker == "Alex" && dialogue.CurrentText == "Hello", "configured dialogue separates speaker and body");
        dialogue.Advance();
        Check(dialogue.CurrentSpeaker == "" && dialogue.CurrentText == "New skill acquired: Wave", "tutorial announcements do not become speaker names");
        dialogue.Cancel();

        string directory = Path.Combine(Environment.CurrentDirectory, "Temp", "CareerQuestVerification", "Saves-" + Guid.NewGuid().ToString("N"));
        var storage = new FileSaveStorage(directory);
        Check(storage.Load() == null, "first launch works without a save file");
        var snapshot = new GameSaveData { MasterVolume = 0.4f, UnlockedStage = 2 };
        snapshot.BestLevels.Add(new LevelRecord { Stage = 1, Seconds = 12 });
        storage.Save(snapshot);
        snapshot.MasterVolume = 0.8f;
        storage.Save(snapshot);
        var fresh = new FileSaveStorage(directory);
        Check(Near(fresh.Load().MasterVolume, 0.8f), "JSON save reloads in a fresh storage instance");
        File.WriteAllText(Path.Combine(directory, "save.json"), "{ corrupt");
        Check(Near(fresh.Load().MasterVolume, 0.4f), "damaged primary save falls back to the last valid backup");
        snapshot.MasterVolume = 0.6f;
        fresh.Save(snapshot);
        File.WriteAllText(Path.Combine(directory, "save.json"), "null");
        Check(Near(fresh.Load().MasterVolume, 0.4f), "recovery writes preserve the valid backup instead of backing up corrupt data");
        Check(!File.Exists(Path.Combine(directory, "save.json.tmp")), "atomic save leaves no temporary file");

        game.RegisterUtility<IGameSaveStorage>(fresh);
        string saveError = null;
        var saveErrors = game.RegisterEvent<SaveFailed>(e => saveError = e.Message);
        saves.Load(); saves.SetMasterVolume(0.25f);
        Check(saveError == null, "recovered save can be updated without storage errors: " + saveError);
        Check(Near(new FileSaveStorage(directory).Load().MasterVolume, 0.25f), "settings changes persist through the save system");

        var lockedStorage = new FileSaveStorage(directory);
        var lockedSnapshot = lockedStorage.Load();
        lockedSnapshot.MasterVolume = 0.35f;
        var heldFile = new FileStream(Path.Combine(directory, "save.json"), FileMode.Open, FileAccess.Read, FileShare.Read);
        var release = new System.Threading.Thread(() => { System.Threading.Thread.Sleep(60); heldFile.Dispose(); });
        release.Start();
        try { lockedStorage.Save(lockedSnapshot); }
        finally { release.Join(); heldFile.Dispose(); }
        Check(Near(new FileSaveStorage(directory).Load().MasterVolume, 0.35f), "atomic save survives a temporary file lock");

        var future = new FutureSave();
        game.RegisterUtility<IGameSaveStorage>(future);
        saves.Load(); saves.SetMasterVolume(0.5f);
        Check(saves.ReadOnly && !future.Written && saveError != null, "newer-version saves are reported and not overwritten");
        saveErrors.UnRegister();
    }
}
