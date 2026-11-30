using System;

namespace CareerQuest
{
    // Frame-rate independent timing shared by the visual and collision geometry.
    public static class SecurityLaserCycle
    {
        public static float Depth(float elapsed, float down, float hold, float up, float rest, out int cycle)
        {
            down = Math.Max(0.01f, down);
            up = Math.Max(0.01f, up);
            hold = Math.Max(0, hold);
            rest = Math.Max(0, rest);
            float duration = down + hold + up + rest;
            elapsed = Math.Max(0, elapsed);
            cycle = (int)(elapsed / duration);
            float phase = elapsed - cycle * duration;
            if (phase < down) { float t = phase / down; return t * t; }
            phase -= down;
            if (phase < hold) return 1;
            phase -= hold;
            if (phase < up) { float t = 1 - phase / up; return t * t; }
            return 0;
        }
    }
}
