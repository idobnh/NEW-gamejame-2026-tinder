using Jam.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Jam.View
{
    /// <summary>
    /// The HUD in the table's notches: reputation as stars in the top pill, money in the bottom pill.
    /// On the TopBar prefab; the HudView calls Bind on every new run and Show every frame. Each pill
    /// follows its anchor on the table (BoardBounds), so it sits in its notch at every board size and
    /// window shape. Needs a Screen Space - Overlay canvas.
    /// </summary>
    public sealed class TopBarView : MonoBehaviour
    {
        [Tooltip("Falls back to the BoardBounds in the scene when empty.")]
        [SerializeField] BoardBounds board;
        [Tooltip("Placed over the table's top pill anchor and scaled to its width.")]
        [SerializeField] RectTransform starsPill;
        [Tooltip("Placed over the table's bottom pill anchor and scaled to its width.")]
        [SerializeField] RectTransform moneyPill;
        [SerializeField] TMP_Text money;

        [Header("Reputation stars")]
        [Tooltip("The filled stars over the empty ones: an Image of Filled type, Horizontal, from the left.")]
        [SerializeField] Image starsFill;
        [SerializeField, Min(1)] int starCount = 5;
        [Tooltip("One star's width as a share of the stars sprite's width, with even gaps between stars " +
                 "(0.1907 for the artists' stars). Each star is an equal share of reputation and fills smoothly.")]
        [SerializeField, Range(0.01f, 1f)] float starWidth = 0.1907f;

        [Header("Reputation feedback")]
        [Tooltip("The stars pill swells to this scale when reputation changes, then settles back.")]
        [SerializeField] Vector2 pulseScale = new Vector2(1.06f, 1.06f);
        [SerializeField, Min(0.01f)] float pulseSeconds = 0.3f;
        [Tooltip("Seconds the stars take to fill or empty completely.")]
        [SerializeField, Min(0.01f)] float fillSeconds = 0.25f;

        Camera view;
        float lastReputation;
        float shownFraction;
        float pulse;
        CanvasGroup starsGroup, moneyGroup;

        void Awake()
        {
            starsGroup = GroupFor(starsPill);
            moneyGroup = GroupFor(moneyPill);
        }

        static CanvasGroup GroupFor(RectTransform pill) => pill.TryGetComponent<CanvasGroup>(out var group)
            ? group : pill.gameObject.AddComponent<CanvasGroup>();

        public void Bind(GameState state)
        {
            lastReputation = state.Reputation;
            shownFraction = state.Reputation / state.MaxReputation;
            pulse = 0f;
        }

        public void Show(GameState state)
        {
            money.text = $"{Format.Money(state.Money)}  <size=50%>+{Format.Money(state.IncomePerSecond)}/s</size>";
            starsGroup.alpha = state.Tutorial == TutorialStep.PartialDialogue || state.Tutorial == TutorialStep.BurnoutDialogue ? 0.22f : 1f;
            moneyGroup.alpha = state.Tutorial == TutorialStep.ChurnDialogue || state.Tutorial == TutorialStep.BurnoutDialogue ? 0.22f : 1f;

            var reputation = state.Reputation;
            if (reputation != lastReputation)
            {
                pulse = 1f;
                lastReputation = reputation;
            }

            var delta = Time.unscaledDeltaTime;
            shownFraction = Mathf.MoveTowards(shownFraction, reputation / state.MaxReputation, delta / fillSeconds);
            starsFill.fillAmount = StarsFill(shownFraction);
            pulse = Mathf.MoveTowards(pulse, 0f, delta / pulseSeconds);
        }

        /// <summary>
        /// The share of the stars sprite to fill for this share of reputation: whole stars for each full
        /// step, part of the next star for the rest, so the empty gaps between stars don't count.
        /// </summary>
        float StarsFill(float fraction)
        {
            float stars = Mathf.Clamp01(fraction) * starCount;
            int whole = Mathf.FloorToInt(stars);
            if (whole >= starCount) return 1f;
            float pitch = starCount > 1 ? (1f - starWidth) / (starCount - 1) : 0f;
            return whole * pitch + (stars - whole) * starWidth;
        }

        void LateUpdate()
        {
            if (board == null) board = FindAnyObjectByType<BoardBounds>();
            if (view == null) view = Camera.main;
            if (board == null || view == null) return;

            var swell = Vector2.Lerp(Vector2.one, pulseScale, pulse);
            Place(starsPill, board.TopPillAnchor, swell);
            Place(moneyPill, board.BottomPillAnchor, Vector2.one);
        }

        /// <summary>Puts a pill over its anchor on the table, as wide on screen as the anchor.</summary>
        void Place(RectTransform pill, Transform anchor, Vector2 swell)
        {
            if (pill == null || anchor == null) return;
            var centre = view.WorldToScreenPoint(anchor.position);
            var edge = view.WorldToScreenPoint(anchor.position + anchor.right * (anchor.lossyScale.x * 0.5f));
            float pixels = 2f * Vector2.Distance(centre, edge);
            float parentScale = pill.parent != null ? pill.parent.lossyScale.x : 1f;
            float scale = pixels / Mathf.Max(pill.rect.width * parentScale, 0.01f);

            pill.position = new Vector3(centre.x, centre.y, pill.position.z);
            pill.localScale = new Vector3(scale * swell.x, scale * swell.y, 1f);
        }
    }
}
