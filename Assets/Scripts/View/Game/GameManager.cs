using System;
using Jam.Core;
using UnityEngine;

namespace Jam.View
{
    /// <summary>
    /// Owns the current run and drives it. Views subscribe to GameStarted in Awake or OnEnable:
    /// the first run starts in Start, and every Restart starts a new one.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public sealed class GameManager : MonoBehaviour
    {
        [SerializeField] GameConfig config;

        public static GameManager Instance { get; private set; }

        /// <summary>The current run. Replaced on every restart: never cache it across one.</summary>
        public GameState State { get; private set; }

        /// <summary>A new run was created. Fired before its starting users spawn.</summary>
        public event Action<GameState> GameStarted;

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
        }

        void Start() => StartNewGame();

        void Update() => State?.Tick(Time.deltaTime);

        void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        void StartNewGame()
        {
            State = new GameState(config, config.seed);
            GameStarted?.Invoke(State);
            State.Start();
        }
    }
}
