using System;
using CareerQuest;
using QFramework;

internal static partial class Regression
{
    private static void CheckRunInitialization(IArchitecture game)
    {
        var scenes = new Scenes();
        game.RegisterUtility<ISceneGateway>(scenes);
        game.RegisterUtility<IGameSaveStorage>(new MemorySaveStorage());
        var flow = game.GetSystem<LevelFlowSystem>();
        var session = game.GetModel<GameSessionModel>();
        var progress = game.GetModel<LevelProgressModel>();
        var timer = game.GetSystem<LevelTimerSystem>();
        var dialogue = game.GetSystem<DialogueSystem>();
        var saves = game.GetSystem<GameSaveSystem>();
        saves.Load(); saves.SetMasterVolume(0.4f); saves.RecordLevel(1, 9); saves.FinishRun(80, true);
        var routes = LevelFlowSystem.DefaultRoutes();
        routes[1].Scene = "CustomHome";
        flow.Configure(routes, 240);
        scenes.Enter("CustomHome", flow);
        session.SetItem(ItemId.Tie, true); session.Unlock(AbilityId.Sneeze); session.RecordUse(AbilityId.Sneeze);
        timer.Play(); timer.Tick(17); progress.RecordLevelTime(1, 17);
        flow.GoToMenu(); scenes.Arrive(flow);
        int inventoryResets = 0, abilityResets = 0, timerBegins = 0, oldCompletion = 0;
        var inventoryEvents = game.RegisterEvent<InventoryChanged>(_ => inventoryResets++);
        var abilityEvents = game.RegisterEvent<AbilitiesChanged>(_ => abilityResets++);
        var timerEvents = game.RegisterEvent<TimerChanged>(_ => timerBegins++);
        dialogue.Play(new[] { "old run" }, () => oldCompletion++);
        game.SendCommand(new NewGameCommand());
        Check(scenes.Requested == "CustomHome" && scenes.IsLoading, "new-game command requests the configured home scene");
        Check(session.HasItem(ItemId.Tie) && Near(timer.RemainingSeconds, 223) && inventoryResets == 0,
            "requesting a load does not discard the previous run before arrival");
        int loads = scenes.Loads;
        game.SendCommand(new NewGameCommand());
        Check(scenes.Loads == loads, "repeated new-game clicks cannot request a second load");
        scenes.Arrive(flow);
        Check(inventoryResets == 1 && abilityResets == 1 && timerBegins == 1,
            "home arrival resets inventory, abilities and timer exactly once");
        Check(!session.HasItem(ItemId.Tie) && !session.IsUnlocked(AbilityId.Sneeze) && session.GetUses(AbilityId.Sneeze) == 0 &&
            !progress.HasCompletedLevel && Near(progress.TotalTime, 0), "home arrival clears all transient run data");
        Check(Near(timer.RemainingSeconds, 240) && Near(timer.ElapsedSeconds, 0) && !timer.IsRunning && !timer.IsVisible,
            "new run uses configured time and waits for the tutorial to start counting");
        dialogue.Advance();
        Check(!dialogue.IsActive && oldCompletion == 0, "new run drops old dialogue completion callbacks");
        Check(Near(saves.MasterVolume, 0.4f) && saves.UnlockedStage == 2 && saves.SuccessfulRuns == 1 && Near(saves.BestRunSeconds, 80),
            "new run preserves permanent settings, unlocks and best results");
        inventoryEvents.UnRegister(); abilityEvents.UnRegister(); timerEvents.UnRegister();

        flow.Configure(routes, 510);
        game.SendCommand(new ControlTimerCommand(TimerOperation.BeginLevel));
        Check(Near(timer.RemainingSeconds, 510), "timer initialization commands also use the configured starting budget");
        session.SetItem(ItemId.Resume, true); session.Unlock(AbilityId.Dash); session.RecordUse(AbilityId.Dash);
        timer.Play(); timer.Tick(20); progress.RecordLevelTime(1, 20);
        loads = scenes.Loads;
        scenes.Enter("CustomHome", flow);
        Check(scenes.Loads == loads && !session.HasItem(ItemId.Resume) && !session.IsUnlocked(AbilityId.Dash) &&
            session.GetUses(AbilityId.Dash) == 0 && !progress.HasCompletedLevel && Near(timer.RemainingSeconds, 510) && !timer.IsRunning,
            "direct editor home entry initializes the same fresh run without requesting another scene load");
        session.SetItem(ItemId.Socks, true); timer.Play(); timer.Tick(3);
        scenes.Enter("CustomHome", flow);
        Check(!session.HasItem(ItemId.Socks) && Near(timer.RemainingSeconds, 510) && Near(timer.ElapsedSeconds, 0),
            "actually reloading home starts another fresh run");

        session.SetItem(ItemId.Tie, true); session.Unlock(AbilityId.Sneeze); session.RecordUse(AbilityId.Sneeze);
        timer.Play(); timer.Tick(9);
        flow.CompleteCurrentLevel(); scenes.Arrive(flow);
        Check(scenes.CurrentScene == "Level2" && session.HasItem(ItemId.Tie) && session.GetUses(AbilityId.Sneeze) == 1 &&
            Near(progress.TotalTime, 9) && Near(timer.RemainingSeconds, 501) && Near(timer.ElapsedSeconds, 0) && !timer.IsRunning,
            "next-level entry preserves inventory, statistics and remaining time while resetting only level elapsed time");
        timer.Play(); timer.Tick(4);
        flow.GoToMenu(); scenes.Arrive(flow);
        Check(!timer.IsRunning && session.HasItem(ItemId.Tie) && Near(timer.RemainingSeconds, 497),
            "returning to menu pauses the run without clearing it prematurely");
        scenes.FailLoads = true;
        game.SendCommand(new NewGameCommand());
        Check(!scenes.IsLoading && session.HasItem(ItemId.Tie) && Near(progress.TotalTime, 9) && Near(timer.RemainingSeconds, 497),
            "failed new-game scene loading leaves transient progress intact");
        scenes.FailLoads = false;
        game.SendCommand(new NewGameCommand()); scenes.Arrive(flow);
        Check(!session.HasItem(ItemId.Tie) && !progress.HasCompletedLevel && Near(timer.RemainingSeconds, 510),
            "retry after failed loading initializes on successful arrival");

        flow.Configure(routes, 0); scenes.Enter("CustomHome", flow);
        Check(Near(timer.RemainingSeconds, 0) && !timer.IsRunning && !timer.IsVisible, "zero configured starting time is honored without substituting a default");
        timer.Play();
        Check(!timer.IsRunning, "zero-budget new run cannot start a negative countdown");
        foreach (float invalid in new[] { -1f, float.NaN, float.PositiveInfinity })
        {
            bool rejected = false;
            try { flow.Configure(routes, invalid); }
            catch (ArgumentOutOfRangeException) { rejected = true; }
            Check(rejected && Near(flow.StartingSeconds, 0), "invalid starting budget is rejected without changing the previous configuration");
        }
        flow.Configure(routes, 400);
        foreach (string directScene in new[] { "Level2", "Level3Cutscene", "LevelFinal" })
        {
            progress.ResetRun(0);
            scenes.Enter(directScene, flow);
            timer.Tick(100);
            Check(Near(timer.RemainingSeconds, 400) && !timer.IsRunning && Near(timer.ElapsedSeconds, 0),
                "direct gameplay scene entry gets configured budget and stays paused: " + directScene);
        }
        timer.Play(); scenes.Enter("UnconfiguredDebugScene", flow);
        Check(!timer.IsRunning, "unknown editor scenes safely pause gameplay timing");

        flow.Configure(LevelFlowSystem.DefaultRoutes());
        game.RegisterUtility<IGameSaveStorage>(new MemorySaveStorage());
        saves.Load();
    }
}
