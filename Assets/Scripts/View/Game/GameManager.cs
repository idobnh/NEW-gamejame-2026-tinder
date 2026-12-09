using System;
using System.Globalization;
using Jam.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Jam.View
{
    /// <summary>
    /// Owns the current run and drives it. Views subscribe to GameStarted in Awake or OnEnable:
    /// the first run starts in Start, and every Restart starts a new one.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public sealed class GameManager : MonoBehaviour
    {
        const string HighScoreKey = "HighScore";

        [SerializeField] GameConfig config;
        [Header("First-time tutorial")]
        [Tooltip("Enable the guided opening and the one-time burnout lesson on new runs.")]
        [SerializeField] bool tutorialEnabled = true;
        [Tooltip("Cupid's portrait. Leave empty to use the pink placeholder box.")]
        [SerializeField] Sprite cupidSprite;
        const string OpeningKey = "CupidTutorial.Opening.v1";
        const string BurnoutKey = "CupidTutorial.Burnout.v1";
        const string EnabledKey = "CupidTutorial.Enabled";
        internal bool TutorialAvailable => tutorialEnabled;
        internal bool TutorialsOn => tutorialEnabled && PlayerPrefs.GetInt(EnabledKey, 1) != 0;

        internal void SetTutorialPreference(bool enabled)
        {
            PlayerPrefs.SetInt(EnabledKey, enabled ? 1 : 0);
            PlayerPrefs.Save();
        }

        public static GameManager Instance { get; private set; }

        /// <summary>The current run. Replaced on every restart: never cache it across one.</summary>
        public GameState State { get; private set; }

        /// <summary>A new run was created. Fired before its starting users spawn.</summary>
        public event Action<GameState> GameStarted;

        /// <summary>The best money total of any finished run, this one included once it ends.</summary>
        public double HighScore { get; private set; }

        /// <summary>The run that just ended beat the previous best.</summary>
        public bool IsNewHighScore { get; private set; }

        /// <summary>Multiplies the time the run advances each frame. Changed by the debug keys.</summary>
        public float Speed { get; set; } = 1f;

        public void Restart() => StartNewGame();

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Debug.LogError("There is more than one GameManager in the scene.", this);
                Destroy(gameObject);
                return;
            }
            Instance = this;

            if (config == null)
            {
                Debug.LogWarning("GameManager has no GameConfig assigned; using default values.", this);
                config = ScriptableObject.CreateInstance<GameConfig>();
            }

            HighScore = LoadHighScore();
            gameObject.AddComponent<CupidTutorialView>().Initialize(this, cupidSprite);
            if (Debug.isDebugBuild)
                gameObject.AddComponent<DebugControls>();
        }

        void Start() => StartNewGame();

        void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.spaceKey.wasPressedThisFrame && !State.IsOver)
                State.SetPaused(!State.IsPaused);

            State.Tick(Time.deltaTime * Speed);
        }

        void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        void StartNewGame()
        {
            if (State != null)
                State.GameOver -= OnGameOver;
            IsNewHighScore = false;

            State = new GameState(config, config.seed);
            State.GameOver += OnGameOver;
            GameStarted?.Invoke(State);
            State.OpeningCompleted += SaveOpening;
            State.BurnoutExplained += SaveBurnout;
            State.Start(TutorialsOn && !PlayerPrefs.HasKey(OpeningKey),
                TutorialsOn && !PlayerPrefs.HasKey(BurnoutKey));
        }

        static void SaveOpening() { PlayerPrefs.SetInt(OpeningKey, 1); PlayerPrefs.Save(); }
        static void SaveBurnout() { PlayerPrefs.SetInt(BurnoutKey, 1); PlayerPrefs.Save(); }

        [ContextMenu("Replay Cupid tutorial")]
        public void ReplayTutorial()
        {
            PlayerPrefs.DeleteKey(OpeningKey);
            PlayerPrefs.DeleteKey(BurnoutKey);
            SetTutorialPreference(true);
            tutorialEnabled = true;
            if (Application.isPlaying && Instance == this) Restart();
        }

        void OnGameOver()
        {
            if (State.Money > HighScore)
            {
                HighScore = State.Money;
                IsNewHighScore = true;
                PlayerPrefs.SetString(HighScoreKey, HighScore.ToString("R", CultureInfo.InvariantCulture));
                // WebGL keeps PlayerPrefs only after an explicit save.
                PlayerPrefs.Save();
            }
            Debug.Log(RunSummary(State));
        }

        static double LoadHighScore() =>
            double.TryParse(PlayerPrefs.GetString(HighScoreKey, "0"), NumberStyles.Float, CultureInfo.InvariantCulture, out var score)
                ? score
                : 0d;

        /// <summary>One line per run, for testers to paste into the playtest notes.</summary>
        static string RunSummary(GameState state)
        {
            var stats = state.Stats;
            return FormattableString.Invariant(
                $"Run over | seed {state.Seed} | {Format.Duration(state.Elapsed)} | {Format.Money(state.Money)} | perfect {stats.PerfectMatches} | partial {stats.PartialMatches} | bad {stats.BadMatches} | churned {stats.UsersChurned} | peak users {stats.PeakUsers} | arrivals {stats.Arrivals}");
        }
    }
}
