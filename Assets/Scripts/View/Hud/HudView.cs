using Jam.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Jam.View
{
    /// <summary>
    /// The HUD canvas: shows the top bar, pause overlay, milestone screen, game-over panel and F1 stats overlay, and
    /// rebinds on every GameStarted. On the root of the Hud prefab; each panel is a nested prefab
    /// with its own view.
    /// </summary>
    public sealed class HudView : MonoBehaviour
    {
        [Tooltip("Falls back to GameManager.Instance when empty.")]
        [SerializeField] GameManager manager;
        [SerializeField] TopBarView topBar;
        [SerializeField] GameObject pauseOverlay;
        [SerializeField] GameOverView gameOver;
        [Tooltip("Shown when the money reaches a milestone. Empty for none.")]
        [SerializeField] MilestoneView milestone;
        [SerializeField] DebugOverlayView debugOverlay;

        GameState state;
        // Shown once per run: the player can leave it for the title screen before the next run.
        bool gameOverShown;

        void OnEnable()
        {
            if (manager == null)
                manager = GameManager.Instance;
            if (manager == null)
            {
                Debug.LogError("HudView found no GameManager.", this);
                enabled = false;
                return;
            }

            manager.GameStarted += Bind;
            if (manager.State != null)
                Bind(manager.State);
        }

        void OnDisable()
        {
            if (manager != null)
                manager.GameStarted -= Bind;
        }

        void Bind(GameState newState)
        {
            state = newState;
            topBar.Bind(state);
            gameOver.Hide();
            gameOverShown = false;
            if (milestone != null)
            {
                milestone.Hide();
                // A new run comes with new milestones; the old run's never fire again.
                manager.Milestones.MilestoneReached += _ => milestone.Show(manager);
            }
        }

        void Update()
        {
            if (state == null)
                return;

            topBar.Show(state, manager.Milestones?.Next);
            SetActive(pauseOverlay, state.IsPaused && !state.IsOver);
            if (state.IsOver && !gameOverShown)
            {
                gameOverShown = true;
                gameOver.Show(state, manager);
            }

            var debug = debugOverlay.gameObject;
            var keyboard = Keyboard.current;
            if (Debug.isDebugBuild && keyboard != null && keyboard.f1Key.wasPressedThisFrame)
                SetActive(debug, !debug.activeSelf);
            if (debug.activeSelf)
                debugOverlay.Show(state, manager);
        }

        static void SetActive(GameObject target, bool active)
        {
            if (target.activeSelf != active)
                target.SetActive(active);
        }
    }
}
