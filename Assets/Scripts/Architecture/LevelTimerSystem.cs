using System;
using QFramework;

namespace CareerQuest
{
    public struct TimerChanged { }
    public sealed class LevelTimerSystem : AbstractSystem
    {
        private LevelProgressModel _progress;
        public float RemainingSeconds => _progress.RemainingSeconds;
        public float ElapsedSeconds { get; private set; }
        public bool IsRunning { get; private set; }
        public bool IsVisible { get; private set; }
        public int DisplaySeconds => (int)Math.Ceiling(RemainingSeconds);
        public string DisplayTime => $"{DisplaySeconds / 60:00}:{DisplaySeconds % 60:00}";
        protected override void OnInit() => _progress = this.GetModel<LevelProgressModel>();
        public void BeginScene(float defaultDuration) =>
            BeginLevel(_progress.HasCompletedLevel ? RemainingSeconds : defaultDuration);
        public void BeginLevel(float remainingSeconds)
        {
            _progress.SetRemainingTime(remainingSeconds);
            ElapsedSeconds = 0;
            IsRunning = false;
            IsVisible = false;
            this.SendEvent<TimerChanged>();
        }
        public void Play()
        {
            IsRunning = RemainingSeconds > 0;
            IsVisible = true;
            this.SendEvent<TimerChanged>();
        }
        public void Pause() { IsRunning = false; this.SendEvent<TimerChanged>(); }
        // Driven once per frame by the persistent services host, never by UI.
        public void Tick(float deltaTime)
        {
            if (!IsRunning || deltaTime <= 0) return;
            int before = DisplaySeconds;
            float elapsed = Math.Min(deltaTime, RemainingSeconds);
            ElapsedSeconds += elapsed;
            _progress.SetRemainingTime(RemainingSeconds - elapsed);
            if (RemainingSeconds <= 0) IsRunning = false;
            if (before != DisplaySeconds || !IsRunning) this.SendEvent<TimerChanged>();
        }
    }
}
