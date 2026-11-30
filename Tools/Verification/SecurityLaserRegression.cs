using System;
using CareerQuest;

internal static class SecurityLaserRegression
{
    private static void Expect(float elapsed, float expected, int expectedCycle)
    {
        float actual = SecurityLaserCycle.Depth(elapsed, 1, 1, 1, 2, out int cycle);
        if (Math.Abs(actual - expected) > 0.0001f || cycle != expectedCycle)
            throw new Exception("Laser cycle mismatch at " + elapsed + " seconds.");
    }

    internal static void Run()
    {
        Expect(0, 0, 0);
        Expect(0.5f, 0.25f, 0); // Ease in rather than linear motion.
        Expect(1, 1, 0);
        Expect(1.999f, 1, 0); // Full one-second hold at the bottom.
        Expect(2.5f, 0.25f, 0);
        Expect(3, 0, 0);
        Expect(4.999f, 0, 0); // Full two-second rest at the top.
        Expect(5, 0, 1);
        Expect(15.5f, 0.25f, 3); // Skip multiple cycles after a long frame.
        float value = SecurityLaserCycle.Depth(1, 0, 0, 0, 0, out _);
        if (float.IsNaN(value) || value < 0 || value > 1)
            throw new Exception("Zero-duration laser settings must remain finite.");
        Console.WriteLine("PASS: laser easing, pauses, rebound, repeat and long-frame timing.");
    }
}
