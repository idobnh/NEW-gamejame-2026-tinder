using UnityEngine;
using UnityEngine.UI;

namespace Jam.View
{
    /// <summary>
    /// The on-screen pause button, for players without a keyboard (a tablet): does what Space does.
    /// Sits in the table's top-right corner at every board size and window shape, and shows only
    /// while a run can be paused, and not while Cupid talks (a tap then is for him). On the
    /// PauseButton in the Hud prefab, which it places and scales; the Button, with its ButtonFeel,
    /// is a child, as ButtonFeel scales its own transform. Needs a Screen Space - Overlay canvas.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class PauseButtonView : MonoBehaviour
    {
        [SerializeField] Button button;
        [Tooltip("Falls back to the BoardBounds in the scene when empty.")]
        [SerializeField] BoardBounds board;
        [Tooltip("The button's height as a share of the table's height on screen, surround included.")]
        [SerializeField, Range(0.02f, 0.3f)] float size = 0.085f;
        [Tooltip("How far the button's centre is from the table's top and right edges, as a share of the table's height.")]
        [SerializeField] Vector2 inset = new Vector2(0.12f, 0.12f);
        [SerializeField, Min(0.01f)] float fadeSeconds = 0.2f;

        CanvasGroup group;
        Camera view;

        void Awake()
        {
            group = GetComponent<CanvasGroup>();
            group.alpha = 0f;
        }

        void OnEnable() => button.onClick.AddListener(Pause);
        void OnDisable() => button.onClick.RemoveListener(Pause);

        static bool CanPause()
        {
            var manager = GameManager.Instance;
            var state = manager != null ? manager.State : null;
            return state != null && !state.IsOver && !state.IsPaused
                   && (manager.Milestones == null || !manager.Milestones.IsShowing)
                   && (manager.Tutorial == null || !manager.Tutorial.IsSpeaking);
        }

        void Pause()
        {
            if (!CanPause()) return;
            GameAudio.Play(SoundEvent.ButtonClick);
            GameManager.Instance.State.SetPaused(true);
        }

        void LateUpdate()
        {
            bool shown = CanPause();
            group.alpha = Mathf.MoveTowards(group.alpha, shown ? 1f : 0f, Time.unscaledDeltaTime / fadeSeconds);
            group.interactable = group.blocksRaycasts = shown;

            if (board == null) board = FindAnyObjectByType<BoardBounds>();
            if (view == null) view = Camera.main;
            if (board == null || view == null) return;

            // The table's top-right corner and its height, in screen pixels.
            var half = board.FramedSize(board.Size) * 0.5f;
            var centre = board.transform.position;
            Vector2 corner = view.WorldToScreenPoint(centre + new Vector3(half.x, half.y));
            Vector2 bottom = view.WorldToScreenPoint(centre + new Vector3(half.x, -half.y));
            float height = corner.y - bottom.y;

            var rect = (RectTransform)transform;
            float parentScale = rect.parent != null ? rect.parent.lossyScale.x : 1f;
            float scale = size * height / Mathf.Max(rect.rect.height * parentScale, 0.01f);
            rect.position = new Vector3(corner.x - inset.x * height, corner.y - inset.y * height, rect.position.z);
            rect.localScale = new Vector3(scale, scale, 1f);
        }
    }
}
