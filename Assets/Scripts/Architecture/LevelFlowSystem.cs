using System;
using System.Collections.Generic;
using QFramework;

namespace CareerQuest
{
    public enum LevelId { Opening, Home, Hallway, Travel, Interview, Results, Transition }

    [Serializable]
    public sealed class LevelRoute
    {
        public LevelId Id;
        public string Scene;
        public LevelId Next;
        public bool UseTransition;
        public int Stage;
    }

    public interface ISceneGateway : IUtility
    {
        string CurrentScene { get; }
        bool IsLoading { get; }
        void Load(string scene);
    }

    public sealed class LevelFlowSystem : AbstractSystem
    {
        public const float DefaultStartingSeconds = 1800f;
        private readonly Dictionary<LevelId, LevelRoute> _routes = new Dictionary<LevelId, LevelRoute>();
        private LevelId _pending = LevelId.Home;
        public float StartingSeconds { get; private set; } = DefaultStartingSeconds;
        public int TransitionSegment { get; private set; } = 1;
        public LevelId CurrentLevel
        {
            get
            {
                string scene = this.GetUtility<ISceneGateway>().CurrentScene;
                foreach (var route in _routes.Values) if (route.Scene == scene) return route.Id;
                throw new InvalidOperationException("No route configured for scene: " + scene);
            }
        }

        protected override void OnInit() => Configure(DefaultRoutes());
        public void Configure(IEnumerable<LevelRoute> routes, float startingSeconds = DefaultStartingSeconds)
        {
            if (float.IsNaN(startingSeconds) || float.IsInfinity(startingSeconds) || startingSeconds < 0)
                throw new ArgumentOutOfRangeException(nameof(startingSeconds), "Starting time must be finite and nonnegative.");
            _routes.Clear();
            foreach (var route in routes)
            {
                if (route == null || string.IsNullOrWhiteSpace(route.Scene) || _routes.ContainsKey(route.Id) ||
                    route.Stage < 0 || route.Stage > 4)
                    throw new ArgumentException("Level routes need unique IDs and non-empty scene names.");
                _routes.Add(route.Id, route);
            }
            foreach (var route in _routes.Values)
                if (!_routes.ContainsKey(route.Next)) throw new ArgumentException("Missing next route: " + route.Next);
            StartingSeconds = startingSeconds;
        }

        public void StartNewGame()
        {
            if (this.GetUtility<ISceneGateway>().IsLoading) return;
            Load(LevelId.Home);
        }

        // Called once by the services host after an actual scene load, before level Start methods.
        public void EnterScene(string scene)
        {
            foreach (var route in _routes.Values)
            {
                if (route.Scene != scene) continue;
                if (route.Id == LevelId.Home) { BeginRun(); return; }
                if (route.Id == LevelId.Hallway || route.Id == LevelId.Travel || route.Id == LevelId.Interview)
                {
                    // Travel receives a budget when played directly, but stays paused like other scene entries.
                    this.GetSystem<LevelTimerSystem>().BeginScene(StartingSeconds);
                    return;
                }
                break;
            }
            this.GetSystem<LevelTimerSystem>().Pause();
        }

        private void BeginRun()
        {
            _pending = LevelId.Home;
            TransitionSegment = 1;
            this.GetSystem<DialogueSystem>().Cancel();
            this.GetModel<GameSessionModel>().ResetRun();
            this.GetModel<LevelProgressModel>().ResetRun(StartingSeconds);
            this.GetSystem<LevelTimerSystem>().BeginLevel(StartingSeconds);
        }

        public void CompleteCurrentLevel(float elapsedOverride = -1)
        {
            if (this.GetUtility<ISceneGateway>().IsLoading) return;
            var route = _routes[CurrentLevel];
            if (route.Id == LevelId.Opening) { StartNewGame(); return; }
            if (route.Id == LevelId.Transition) { ContinueTransition(); return; }
            if (route.Id == LevelId.Results) { Load(LevelId.Opening); return; }
            var timer = this.GetSystem<LevelTimerSystem>();
            timer.Pause();
            float elapsed = elapsedOverride >= 0 ? elapsedOverride : timer.ElapsedSeconds;
            var progress = this.GetModel<LevelProgressModel>();
            progress.RecordLevelTime(route.Stage, elapsed);
            var saves = this.GetSystem<GameSaveSystem>();
            saves.RecordLevel(route.Stage, elapsed);
            if (route.Id == LevelId.Interview)
                saves.FinishRun(progress.TotalTime, this.GetModel<GameSessionModel>().HasItem(ItemId.Resume));
            this.GetSystem<DialogueSystem>().Cancel();
            _pending = route.Next;
            TransitionSegment = Math.Max(1, route.Stage - 1);
            Load(route.UseTransition ? LevelId.Transition : route.Next);
        }

        public void ContinueTransition()
        {
            if (!this.GetUtility<ISceneGateway>().IsLoading) Load(_pending);
        }
        public void GoToMenu()
        {
            if (!this.GetUtility<ISceneGateway>().IsLoading) Load(LevelId.Opening);
        }
        private void Load(LevelId id) => this.GetUtility<ISceneGateway>().Load(_routes[id].Scene);
        public static LevelRoute[] DefaultRoutes() => new[]
        {
            new LevelRoute { Id = LevelId.Opening, Scene = "Opening", Next = LevelId.Home },
            new LevelRoute { Id = LevelId.Home, Scene = "Level1", Next = LevelId.Hallway, Stage = 1 },
            new LevelRoute { Id = LevelId.Hallway, Scene = "Level2", Next = LevelId.Travel, Stage = 2, UseTransition = true },
            new LevelRoute { Id = LevelId.Travel, Scene = "Level3Cutscene", Next = LevelId.Interview, Stage = 3, UseTransition = true },
            new LevelRoute { Id = LevelId.Interview, Scene = "LevelFinal", Next = LevelId.Results, Stage = 4 },
            new LevelRoute { Id = LevelId.Results, Scene = "FinalCutscene", Next = LevelId.Opening },
            new LevelRoute { Id = LevelId.Transition, Scene = "MiniLevels", Next = LevelId.Home }
        };
    }

    public sealed class CompleteLevelCommand : AbstractCommand
    {
        private readonly float _elapsed;
        public CompleteLevelCommand(float elapsed = -1) => _elapsed = elapsed;
        protected override void OnExecute() => this.GetSystem<LevelFlowSystem>().CompleteCurrentLevel(_elapsed);
    }
}
