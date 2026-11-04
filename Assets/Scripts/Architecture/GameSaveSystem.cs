using System;
using System.Collections.Generic;
using QFramework;

namespace CareerQuest
{
    [Serializable]
    public sealed class LevelRecord
    {
        public int Stage;
        public float Seconds;
    }
    [Serializable]
    public sealed class GameSaveData
    {
        public const int CurrentVersion = 1;
        public int Version = CurrentVersion;
        public float MasterVolume = 1;
        public int UnlockedStage = 1;
        public int SuccessfulRuns;
        public float BestRunSeconds = -1;
        public List<LevelRecord> BestLevels = new List<LevelRecord>();

        public bool IsValid()
        {
            if (Version != CurrentVersion || !Finite(MasterVolume) || MasterVolume < 0 || MasterVolume > 1 ||
                UnlockedStage < 1 || UnlockedStage > 5 || SuccessfulRuns < 0 ||
                !Finite(BestRunSeconds) || BestRunSeconds < -1 || BestLevels == null) return false;
            var stages = new HashSet<int>();
            foreach (var record in BestLevels)
                if (record == null || record.Stage < 1 || record.Stage > 4 || !Finite(record.Seconds) ||
                    record.Seconds < 0 || !stages.Add(record.Stage)) return false;
            return true;
        }
        private static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
    }
    public interface IGameSaveStorage : IUtility
    {
        GameSaveData Load();
        void Save(GameSaveData data);
    }
    public struct SaveFailed { public string Message; }
    public struct SettingsChanged { }

    public sealed class GameSaveSystem : AbstractSystem
    {
        private GameSaveData _data = new GameSaveData();
        public float MasterVolume => _data.MasterVolume;
        public int UnlockedStage => _data.UnlockedStage;
        public int SuccessfulRuns => _data.SuccessfulRuns;
        public float BestRunSeconds => _data.BestRunSeconds;
        public bool ReadOnly { get; private set; }
        protected override void OnInit() { }

        public void Load()
        {
            try
            {
                var loaded = this.GetUtility<IGameSaveStorage>().Load();
                if (loaded != null && loaded.Version > GameSaveData.CurrentVersion)
                {
                    ReadOnly = true;
                    throw new InvalidOperationException("Save was created by a newer version; it will not be overwritten.");
                }
                if (loaded != null && !loaded.IsValid()) throw new InvalidOperationException("Invalid save data.");
                _data = loaded ?? new GameSaveData();
                ReadOnly = false;
            }
            catch (Exception exception) { Report(exception); }
            this.SendEvent<SettingsChanged>();
        }
        public bool Save()
        {
            if (ReadOnly) return false;
            try { this.GetUtility<IGameSaveStorage>().Save(_data); return true; }
            catch (Exception exception) { Report(exception); return false; }
        }
        public void SetMasterVolume(float value)
        {
            if (float.IsNaN(value) || float.IsInfinity(value)) return;
            _data.MasterVolume = Math.Max(0, Math.Min(1, value));
            this.SendEvent<SettingsChanged>();
            Save();
        }
        public void RecordLevel(int stage, float seconds)
        {
            if (stage < 1 || stage > 4 || seconds < 0 || float.IsNaN(seconds) || float.IsInfinity(seconds))
                throw new ArgumentOutOfRangeException(nameof(seconds), "Level results need a valid stage and elapsed time.");
            _data.UnlockedStage = Math.Max(_data.UnlockedStage, Math.Min(5, stage + 1));
            var previous = _data.BestLevels.Find(record => record.Stage == stage);
            if (previous == null) _data.BestLevels.Add(new LevelRecord { Stage = stage, Seconds = seconds });
            else previous.Seconds = Math.Min(previous.Seconds, seconds);
            Save();
        }
        public void FinishRun(float seconds, bool success)
        {
            if (!success) return;
            if (seconds < 0 || float.IsNaN(seconds) || float.IsInfinity(seconds)) throw new ArgumentOutOfRangeException(nameof(seconds));
            _data.SuccessfulRuns++;
            if (_data.BestRunSeconds < 0 || seconds < _data.BestRunSeconds) _data.BestRunSeconds = seconds;
            Save();
        }
        private void Report(Exception exception) => this.SendEvent(new SaveFailed { Message = exception.Message });
    }

    // Defaults keep the architecture usable in isolated logic tests.
    internal sealed class MemorySaveStorage : IGameSaveStorage
    {
        private GameSaveData _data;
        public GameSaveData Load() => _data;
        public void Save(GameSaveData data) => _data = data;
    }
    internal sealed class InactiveSceneGateway : ISceneGateway
    {
        public string CurrentScene => "Opening";
        public bool IsLoading => false;
        public void Load(string scene) => throw new InvalidOperationException("Scene gateway has not been configured.");
    }
}
