using UnityEngine;
using UnityEngine.UI;

namespace Jam.View
{
    /// <summary>
    /// The on-screen pause button, a toggle: the pause icon while the run plays, the play icon while it
    /// is paused, and a tap switches, as Space does (for players without a keyboard, on a tablet).
    /// Sits in the notch at the table's top-left corner (BoardBounds.PauseButtonAnchor) at every board
    /// size and window shape. Shows while a run is on, paused or not, but not while the tutorial holds the run
    /// (a tap then moves it on), over the milestone screen or after the run. Above the pause overlay, so it can
    /// unpause. On the PauseButton in the Hud prefab, which it places and scales; the Button, with its
    /// ButtonFeel, is a child, as ButtonFeel scales its own transform. Needs a Screen Space - Overlay canvas.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class PauseButtonView : MonoBehaviour
    {
        [SerializeField] Button button;
        [Tooltip("The button's picture, switched between the two icons.")]
        [SerializeField] Image icon;
        [Tooltip("Shown while the run plays: a tap pauses.")]
        [SerializeField] Sprite pauseIcon;
        [Tooltip("Shown while the run is paused: a tap plays on.")]
        [SerializeField] Sprite playIcon;
        [Tooltip("Falls back to the BoardBounds in the scene when empty.")]
        [SerializeField] BoardBounds board;
        [SerializeField, Min(0.01f)] float fadeSeconds = 0.2f;

        CanvasGroup group;
        Camera view;

        void Awake()
        {
            group = GetComponent<CanvasGroup>();
            group.alpha = 0f;
        }

        void OnEnable() => button.onClick.AddListener(Toggle);
        void OnDisable() => button.onClick.RemoveListener(Toggle);

        static bool CanToggle()
        {
            var manager = GameManager.Instance;
            var state = manager != null ? manager.State : null;
            return state != null && !state.IsOver
                   && (manager.Milestones == null || !manager.Milestones.IsShowing)
                   && (manager.Tutorial == null || !manager.Tutorial.IsShowing);
        }

        void Toggle()
        {
            if (!CanToggle()) return;
            GameAudio.Play(SoundEvent.ButtonClick);
            var state = GameManager.Instance.State;
            state.SetPaused(!state.IsPaused);
        }

        void LateUpdate()
        {
            bool shown = CanToggle();
            group.alpha = Mathf.MoveTowards(group.alpha, shown ? 1f : 0f, Time.unscaledDeltaTime / fadeSeconds);
            group.interactable = group.blocksRaycasts = shown;

            var state = GameManager.Instance != null ? GameManager.Instance.State : null;
            if (icon != null && state != null)
            {
                var sprite = state.IsPaused ? playIcon : pauseIcon;
                if (sprite != null && icon.sprite != sprite) icon.sprite = sprite;
            }

            if (board == null) board = FindAnyObjectByType<BoardBounds>();
            if (view == null) view = Camera.main;
            if (board == null || view == null || board.PauseButtonAnchor == null) return;
            Place(board.PauseButtonAnchor);
        }

        /// <summary>Puts the button over its anchor on the table, as wide on screen as the anchor.</summary>
        void Place(Transform anchor)
        {
            var rect = (RectTransform)transform;
            var centre = view.WorldToScreenPoint(anchor.position);
            var edge = view.WorldToScreenPoint(anchor.position + anchor.right * (anchor.lossyScale.x * 0.5f));
            float pixels = 2f * Vector2.Distance(centre, edge);
            float parentScale = rect.parent != null ? rect.parent.lossyScale.x : 1f;
            float scale = pixels / Mathf.Max(rect.rect.width * parentScale, 0.01f);
            rect.position = new Vector3(centre.x, centre.y, rect.position.z);
            rect.localScale = new Vector3(scale, scale, 1f);
        }
    }
}
