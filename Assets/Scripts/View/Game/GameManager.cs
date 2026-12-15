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
        const string BestTimeKey = "BestTime";
        const string TutorialKey = "Tutorial";

        [SerializeField] GameConfig config;

        [Tooltip("Whether a player who has never changed the setting gets the tutorial. Players turn it on " +
                 "and off on the pause screen, and that choice is remembered.")]
        [SerializeField] bool tutorialByDefault = true;
        [Tooltip("Every run starts with the tutorial, whatever the saved setting: for working on it. " +
                 "To replay it once, use Replay Tutorial in this component's menu, or press T in play.")]
        [SerializeField] bool alwaysPlayTutorial;

        [Header("Milestones")]
        [Tooltip("Money amounts that each stop the run once for the milestone screen (\"AWESOME, you've made " +
                 "me rich\"), in any order. The money pill shows the next one (412/2,500$). Empty for none.")]
        [SerializeField] float[] moneyMilestones = { 2500f };

        [Tooltip("The title screen shown at launch: the first run starts when the player clicks it. " +
                 "Leave empty to start the first run at once.")]
        [SerializeField] StartScreenView startScreen;

        public static GameManager Instance { get; private set; }

        /// <summary>The current run. Replaced on every restart: never cache it across one.</summary>
        public GameState State { get; private set; }

        /// <summary>The current run's money milestones. Replaced on every restart, like State.</summary>
        public Milestones Milestones { get; private set; }

        /// <summary>The current run's tutorial, or null when the run has none.</summary>
        public Tutorial Tutorial { get; private set; }

        /// <summary>
        /// Whether runs start with the tutorial. Remembered between sessions, and turned off once a
        /// player has seen the opening scenes. Turning it off mid-tutorial skips the rest; turning it
        /// on takes effect from the next run.
        /// </summary>
        public bool TutorialEnabled
        {
            get => PlayerPrefs.GetInt(TutorialKey, tutorialByDefault ? 1 : 0) != 0;
            set
            {
                SaveTutorialSetting(value);
                if (!value)
                    Tutorial?.Skip();
            }
        }

        /// <summary>A new run was created. Fired before its starting users spawn.</summary>
        public event Action<GameState> GameStarted;

        /// <summary>The player went back to the title screen from a run (not at launch). The next run starts with GameStarted.</summary>
        public event Action MainMenuShown;

        /// <summary>The best money total of any finished run, this one included once it ends.</summary>
        public double HighScore { get; private set; }

        /// <summary>The run that just ended beat the previous best.</summary>
        public bool IsNewHighScore { get; private set; }

        /// <summary>The longest any finished run lasted, in seconds, this one included once it ends.</summary>
        public float BestTime { get; private set; }

        /// <summary>The run that just ended lasted longer than any before it.</summary>
        public bool IsNewBestTime { get; private set; }

        /// <summary>Multiplies the time the run advances each frame. Changed by the debug keys.</summary>
        public float Speed { get; set; } = 1f;

        public void Restart() => StartNewGame();

        /// <summary>
        /// Back to the title screen; the next run starts when the player clicks it. Starts a run at
        /// once when there is no title screen.
        /// </summary>
        public void ShowMainMenu()
        {
            if (startScreen != null)
            {
                startScreen.Show(StartNewGame);
                MainMenuShown?.Invoke();
            }
            else
                StartNewGame();
        }

        /// <summary>Turns the tutorial on and starts a new run with it, now.</summary>
        [ContextMenu("Replay Tutorial")]
        public void ReplayTutorial()
        {
            SaveTutorialSetting(true);
            if (Application.isPlaying)
                StartNewGame();
        }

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
            BestTime = PlayerPrefs.GetFloat(BestTimeKey, 0f);
            if (Debug.isDebugBuild)
                gameObject.AddComponent<DebugControls>();
        }

        void Start()
        {
            if (startScreen != null)
                startScreen.Show(StartNewGame);
            else
                StartNewGame();
        }

        void Update()
        {
            if (State == null)
                return;

            var keyboard = Keyboard.current;
            // No pausing over the milestone screen: it holds the run already.
            if (keyboard != null && keyboard.spaceKey.wasPressedThisFrame && !State.IsOver && !Milestones.IsShowing)
                State.SetPaused(!State.IsPaused);

            var deltaTime = Time.deltaTime * Speed;
            State.Tick(deltaTime);
            Tutorial?.Tick(deltaTime);
            Milestones.Tick();
        }

        void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        void StartNewGame()
        {
            // A run started some other way (Replay Tutorial) also takes the title screen away.
            if (startScreen != null)
                startScreen.Hide();
            if (State != null)
                State.GameOver -= OnGameOver;
            IsNewHighScore = false;
            IsNewBestTime = false;

            State = new GameState(config, config.seed);
            State.GameOver += OnGameOver;
            Milestones = new Milestones(State, moneyMilestones);
            Tutorial = TutorialEnabled || alwaysPlayTutorial ? new Tutorial(State, config) : null;
            if (Tutorial != null)
                Tutorial.OpeningFinished += () => SaveTutorialSetting(false);
            GameStarted?.Invoke(State);
            if (Tutorial != null)
                Tutorial.Begin();
            else
                State.Start();
        }

        static void SaveTutorialSetting(bool enabled)
        {
            PlayerPrefs.SetInt(TutorialKey, enabled ? 1 : 0);
            // WebGL keeps PlayerPrefs only after an explicit save.
            PlayerPrefs.Save();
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
            if (State.Elapsed > BestTime)
            {
                BestTime = State.Elapsed;
                IsNewBestTime = true;
                PlayerPrefs.SetFloat(BestTimeKey, BestTime);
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
