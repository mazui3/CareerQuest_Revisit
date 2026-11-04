using CareerQuest;
using QFramework;

internal static partial class Regression
{
    private static void CheckPlayerInput(IArchitecture game)
    {
        var dialogue = game.GetSystem<DialogueSystem>();
        dialogue.Cancel();
        // No device is needed to verify the managed module's lock/subscription lifecycle.
        string map = null;
        var input = new PlayerInputMode(value => map = value);
        input.Enable(); input.Enable();
        Check(input.GameplayEnabled && map == "Player", "managed input module selects gameplay without a device or initial dialogue");
        var loading = new object();
        input.Acquire(loading);
        dialogue.Play(new[] { "line" });
        dialogue.Advance();
        Check(!input.GameplayEnabled && map == "UI", "dialogue completion preserves an independent loading lock and UI map");
        input.Release(loading);
        Check(input.GameplayEnabled, "releasing the last managed input owner restores gameplay");
        input.Disable();
        dialogue.Play(new[] { "while disabled" });
        Check(input.GameplayEnabled, "disabled input module unsubscribes from dialogue events");
        input.Enable();
        Check(!input.GameplayEnabled && map == "UI", "reenabling the module immediately observes an existing dialogue and UI map");
        dialogue.Advance();
        Check(input.GameplayEnabled, "reenabled module responds to dialogue completion");
        input.Acquire(loading);
        input.Disable(); input.Enable();
        Check(input.GameplayEnabled, "actor disable clears stale managed input owners");
        input.Disable();
    }
}
