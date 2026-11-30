using System;
using CareerQuest;
using QFramework;

internal static partial class Regression
{
    private static int _checks;
    private static void Check(bool condition, string description)
    {
        if (!condition) throw new Exception("FAIL: " + description);
        _checks++;
    }
    private static bool Near(float a, float b) => Math.Abs(a - b) < 0.001f;
    private static int Main()
    {
        try
        {
            SecurityLaserRegression.Run();
            ManagerImpressionRegression.Run();
            IArchitecture game = CareerQuestArchitecture.Interface;
            var session = game.GetModel<GameSessionModel>();
            // Every declared skill must support fresh state, unlocks, statistics and reset.
            session.ResetRun();
            foreach (AbilityId ability in Enum.GetValues(typeof(AbilityId)))
            {
                Check(!session.IsUnlocked(ability) && session.GetUses(ability) == 0, "fresh skill state: " + ability);
                session.Unlock(ability);
                session.RecordUse(ability);
                Check(session.IsUnlocked(ability) && session.GetUses(ability) == 1, "unlock and record skill: " + ability);
            }
            session.ResetStatistics();
            foreach (AbilityId ability in Enum.GetValues(typeof(AbilityId)))
                Check(session.IsUnlocked(ability) && session.GetUses(ability) == 0, "reset skill statistics: " + ability);
            session.ResetRun();
            foreach (AbilityId ability in Enum.GetValues(typeof(AbilityId)))
                Check(!session.IsUnlocked(ability) && session.GetUses(ability) == 0, "reset skill state: " + ability);
            Console.WriteLine("PASS: session state covers every ability, including Bow.");

            var progress = game.GetModel<LevelProgressModel>();
            var timer = game.GetSystem<LevelTimerSystem>();
            var dialogue = game.GetSystem<DialogueSystem>();

            game.SendCommand(new CollectItemCommand(ItemId.Tie));
            game.SendCommand(new UnlockAbilityCommand(AbilityId.Sneeze));
            game.SendCommand(new RecordAbilityUseCommand(AbilityId.Sneeze));
            progress.RecordLevelTime(1, 20);
            session.ResetStatistics();
            progress.ResetStatistics();
            Check(session.HasItem(ItemId.Tie) && session.IsUnlocked(AbilityId.Sneeze), "statistics reset preserves inventory/unlocks");
            Check(session.GetUses(AbilityId.Sneeze) == 0 && Near(progress.TotalTime, 0), "statistics reset clears counters");
            game.GetSystem<LevelFlowSystem>().EnterScene("Level1");
            Check(!session.HasItem(ItemId.Tie) && !session.IsUnlocked(AbilityId.Sneeze), "new game resets inventory and unlocks");
            Check(!progress.HasCompletedLevel && Near(timer.RemainingSeconds, 900), "new game resets progress and timer");

            timer.BeginLevel(100);
            timer.Play(); timer.Tick(2.5f); timer.Pause(); timer.Tick(10);
            Check(Near(timer.RemainingSeconds, 97.5f) && Near(timer.ElapsedSeconds, 2.5f), "paused time does not count");
            timer.BeginLevel(97.5f); timer.Play(); timer.Tick(1);
            Check(Near(timer.ElapsedSeconds, 1) && Near(timer.RemainingSeconds, 96.5f), "next level measures only its own elapsed time");
            progress.RecordLevelTime(1, timer.ElapsedSeconds);
            timer.BeginScene(900);
            Check(Near(timer.RemainingSeconds, 96.5f) && Near(timer.ElapsedSeconds, 0), "scene timer initialization preserves the previous level's remaining time");
            timer.Play();
            timer.Tick(1000);
            Check(!timer.IsRunning && Near(timer.RemainingSeconds, 0) && Near(timer.ElapsedSeconds, 96.5f), "timer clamps at zero");
            timer.BeginLevel(60.1f);
            Check(timer.DisplayTime == "01:01", "display rounds remaining time up consistently");

            int finished = 0;
            dialogue.Play(new[] { "computer", "interview" }, () => finished++);
            dialogue.Play(new[] { "tutorial" }, () => finished += 10);
            Check(dialogue.CurrentLine == "computer", "first dialogue is displayed immediately");
            dialogue.Advance();
            Check(dialogue.CurrentLine == "interview" && finished == 0, "queued trigger does not overwrite the active dialogue");
            dialogue.Advance();
            Check(dialogue.CurrentLine == "tutorial" && finished == 1, "completion callback precedes queued dialogue");
            dialogue.Advance(); dialogue.Advance();
            Check(!dialogue.IsActive && finished == 11, "callbacks run exactly once");
            dialogue.Play(new[] { "cancel" }, () => finished++);
            dialogue.Play(new[] { "pending" }, () => finished++);
            dialogue.Cancel(); dialogue.Advance();
            Check(!dialogue.IsActive && finished == 11, "scene cancellation drops active and pending callbacks");
            dialogue.Play(new[] { "sneeze trigger" }, () => dialogue.Play(new[] { "sneeze tutorial" }));
            dialogue.Advance();
            Check(dialogue.IsActive && dialogue.CurrentLine == "sneeze tutorial", "completion can start the next tutorial");
            dialogue.Cancel();
            dialogue.Play(new string[0], () => finished++);
            Check(!dialogue.IsActive && finished == 12, "empty dialogue completes without locking input");

            var locks = new InputLockSet();
            object cinematic = new object(), conversation = new object();
            locks.Acquire(cinematic); locks.Acquire(conversation); locks.Acquire(conversation);
            locks.Release(cinematic);
            Check(!locks.GameplayEnabled, "releasing one owner does not release another input lock");
            locks.Release(conversation);
            Check(locks.GameplayEnabled, "same owner cannot accidentally acquire duplicate locks");
            var block = new AbilityBlockWindow();
            block.Block(10, 2); block.Block(11, 2);
            Check(block.IsBlocked(12.5f) && !block.IsBlocked(13), "repeated hits extend the skill block");
            block.Block(12, 0.1f);
            Check(block.IsBlocked(12.5f), "shorter hits cannot shorten an existing block");
            Check(!session.IsUnlocked(AbilityId.Wave) && !session.IsUnlocked(AbilityId.Dash), "blocking/recovery never unlocks skills");
            CheckActions();
            CheckPlayerInput(game);
            CheckRunInitialization(game);
            CheckMigration(game);
            Console.WriteLine("PASS: " + _checks + " gameplay regression checks.");
            game.Deinit();
            return 0;
        }
        catch (Exception exception) { Console.Error.WriteLine(exception); return 1; }
    }
}
