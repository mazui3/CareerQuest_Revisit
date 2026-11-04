using System;
using System.Collections.Generic;
using QFramework;

namespace CareerQuest
{
    public sealed class LevelProgressModel : AbstractModel
    {
        private readonly Dictionary<int, float> _levelTimes = new Dictionary<int, float>();
        public bool HasCompletedLevel => _levelTimes.Count > 0;
        public float RemainingSeconds { get; private set; }
        public float TotalTime
        {
            get
            {
                float total = 0;
                foreach (float time in _levelTimes.Values) total += time;
                return total;
            }
        }
        protected override void OnInit() { }
        public void SetRemainingTime(float seconds) => RemainingSeconds = Math.Max(0, seconds);
        public void RecordLevelTime(int level, float seconds)
        {
            // Preserve the old best-time-within-this-run behavior.
            if (!_levelTimes.TryGetValue(level, out float previous) || seconds < previous)
                _levelTimes[level] = Math.Max(0, seconds);
        }
        public void ResetStatistics() => _levelTimes.Clear();
        public void ResetRun(float startingSeconds)
        {
            SetRemainingTime(startingSeconds);
            ResetStatistics();
        }
    }
}
