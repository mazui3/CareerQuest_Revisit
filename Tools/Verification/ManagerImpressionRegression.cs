using System;
using CareerQuest;

internal static class ManagerImpressionRegression
{
    internal static void Run()
    {
        var score = new ManagerImpression();
        if (score.Score != 0) throw new Exception("Manager impression must start at zero.");
        score.RecordChairHit();
        score.RecordChairHit();
        score.RecordChairHit();
        if (score.Score != -3) throw new Exception("Every chair hit must deduct one point.");
        if (score.ReceiveBow() || score.Score != -2) throw new Exception("Negative impression must not show a heart.");
        if (score.ReceiveBow() || score.Score != -1) throw new Exception("One bow must restore only one point.");
        if (!score.ReceiveBow() || score.Score != 0) throw new Exception("The bow that restores zero must show a heart.");
        if (!score.ReceiveBow() || score.Score != 1) throw new Exception("Positive impression must also show a heart.");
        score.RecordChairHit();
        score.RecordChairHit();
        if (score.Score != -1 || !score.ReceiveBow() || score.Score != 0)
            throw new Exception("Hits after recovery must still deduct and require recovery.");
        if (new ManagerImpression().Score != 0) throw new Exception("A new scene must have a fresh impression score.");
        Console.WriteLine("PASS: manager impression deductions, one-bow recovery, negative/zero/positive heart thresholds and reset.");
    }
}
