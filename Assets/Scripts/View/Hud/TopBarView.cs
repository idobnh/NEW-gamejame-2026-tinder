using Jam.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Jam.View
{
    /// <summary>
    /// The HUD in the table's top notch: reputation as stars in the left pill, and in the right pill a
    /// bar that fills green as the money nears the next milestone, with the money and the milestone
    /// written over it ("412/2,500$").
    /// On the TopBar prefab; the HudView calls Bind on every new run and Show every frame. Each pill
    /// follows its anchor on the table (BoardBounds), so it sits in its notch at every board size and
    /// window shape. Needs a Screen Space - Overlay canvas.
    /// </summary>
    public sealed class TopBarView : MonoBehaviour
    {
        [Tooltip("Falls back to the BoardBounds in the scene when empty.")]
        [SerializeField] BoardBounds board;
        [Tooltip("Placed over the table's stars pill anchor and scaled to its width.")]
        [SerializeField] RectTransform starsPill;
        [Tooltip("Placed over the table's money pill anchor and scaled to its width.")]
        [SerializeField] RectTransform moneyPill;
        public RectTransform StarsRewardTarget => starsPill;
        public RectTransform MoneyRewardTarget => moneyPill;
        [Tooltip("The money and the next milestone over the bar (\"412/2,500$\"). Shrinks to fit; set Font Size Max on it.")]
        [SerializeField] TMP_Text money;

        [Header("Money bar")]
        [Tooltip("The green in the money pill: an Image of Filled type, Horizontal, from the left.")]
        [SerializeField] Image moneyFill;
        [Tooltip("The dark line at the green's edge: the same shape, dark, behind it and filled slightly further.")]
        [SerializeField] Image moneyEdge;
        [Tooltip("Width of the dark line, as a share of the bar.")]
        [SerializeField, Range(0f, 0.1f)] float moneyEdgeWidth = 0.005f;
        [Tooltip("Seconds the bar takes to glide most of the way (95%) to a new amount.")]
        [SerializeField, Min(0.01f)] float moneyFillSeconds = 1f;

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

        [Header("Low-star warning")]
        [SerializeField, Range(0, 5)] float warningAtStars = 2f;
        [SerializeField, Min(0.1f)] float warningPulseSeconds = 0.4f;
        [SerializeField, Range(0, 0.2f)] float warningPulseAmount = 0.12f;
        bool lowStars;
        float warningTime;

        [Header("Tutorial")]
        [Tooltip("Fades the stars pill. Falls back to a CanvasGroup on the stars pill.")]
        [SerializeField] CanvasGroup starsGroup;
        [Tooltip("Fades the money pill. Falls back to a CanvasGroup on the money pill.")]
        [SerializeField] CanvasGroup moneyGroup;
        [Tooltip("Opacity of a pill the tutorial's moment isn't about.")]
        [SerializeField, Range(0, 1)] float dimmedAlpha = 0.3f;
        [SerializeField, Min(0.01f)] float fadeSeconds = 0.3f;
        [Tooltip("The stars pill's colour when the stars are about to run out: the tutorial's game-over preview, and its warning in play.")]
        [SerializeField] Color dangerColour = new Color(1f, 0.32f, 0.32f);
        [Tooltip("The warning: seconds it lasts, how many times the pill flashes red, and how far it shakes (canvas units).")]
        [SerializeField, Min(0.01f)] float warnSeconds = 1.6f;
        [SerializeField, Min(1)] int warnFlashes = 3;
        [SerializeField] float warnShake = 10f;
        [Tooltip("How much bigger the pill swells at each of the warning's flashes.")]
        [SerializeField, Min(0)] float warnSwell = 0.18f;

        Camera view;
        Graphic[] starsGraphics;
        Color[] starsColours;
        float danger, warn;
        bool starsVisible = true, moneyVisible = true, dimStars, dimMoney;
        float lastReputation;
        float shownFraction;
        float shownMoney;
        float pulse, moneyPulse;
        float? heldReputation;
        double? heldMoney;
        [Header("Reward arrival")]
        [SerializeField, Min(0.01f)] float rewardPunchSeconds = 0.32f;
        [SerializeField, Range(0, 0.3f)] float rewardPunchAmount = 0.12f;
        float starsPunchAge = float.PositiveInfinity;
        float moneyPunchAge = float.PositiveInfinity;

        public void PunchReward(RectTransform target)
        {
            if (target == starsPill) starsPunchAge = 0;
            else if (target == moneyPill) moneyPunchAge = 0;
        }

        float RewardScale(float age)
        {
            float t = Mathf.Clamp01(age / rewardPunchSeconds);
            return 1f + Mathf.Sin(t * Mathf.PI * 3f) * (1f - t) * rewardPunchAmount;
        }

        /// <summary>The tutorial hides the stars and the money until it introduces them; a pill fades in when shown.</summary>
        public void SetVisible(bool stars, bool money, bool instant = false)
        {
            starsVisible = stars;
            moneyVisible = money;
            if (!instant) return;
            if (starsGroup != null) starsGroup.alpha = stars ? 1f : 0f;
            if (moneyGroup != null) moneyGroup.alpha = money ? 1f : 0f;
        }

        /// <summary>Dims the pills the tutorial's moment isn't about.</summary>
        public void SetDimmed(bool stars, bool money)
        {
            dimStars = stars;
            dimMoney = money;
        }

        /// <summary>
        /// The tutorial shows the stars at this reputation, and the bar at this money, until its star
        /// or bill reaches the pill; null shows the run's own. Letting go swells the pill as it changes.
        /// </summary>
        internal void Hold(float? reputation, double? money)
        {
            heldReputation = reputation;
            if (heldMoney.HasValue && !money.HasValue) moneyPulse = 1f;
            heldMoney = money;
        }

        /// <summary>Swells a pill once, as reputation changing does: the tutorial pointing at it.</summary>
        internal void Pulse(bool stars, bool money)
        {
            if (stars) pulse = 1f;
            if (money) moneyPulse = 1f;
        }

        /// <summary>How many stars the pill shows when reputation is full.</summary>
        internal int StarCount => starCount;

        /// <summary>Tints the stars pill red, 0 to 1: the tutorial's game-over preview.</summary>
        internal void SetDanger(float amount) => danger = Mathf.Clamp01(amount);

        /// <summary>The stars are nearly gone: the pill flashes red and shakes a few times. Doesn't stop play.</summary>
        internal void Warn() => warn = warnSeconds;

        /// <summary>Where on the screen the star holding this much reputation (0–1) is: the one a gain fills or a loss empties.</summary>
        internal Vector3 StarScreenPosition(float reputation01)
        {
            var rect = starsFill.rectTransform;
            var corners = new Vector3[4];
            rect.GetWorldCorners(corners);
            int star = Mathf.Clamp(Mathf.CeilToInt(Mathf.Clamp01(reputation01) * starCount - 0.001f) - 1, 0, starCount - 1);
            float pitch = starCount > 1 ? (1f - starWidth) / (starCount - 1) : 0f;
            float x = star * pitch + starWidth * 0.5f;
            return Vector3.Lerp(Vector3.Lerp(corners[0], corners[3], x), Vector3.Lerp(corners[1], corners[2], x), 0.5f);
        }

        /// <summary>Where on the screen the money pill is.</summary>
        internal Vector3 MoneyScreenPosition() => moneyPill.position;

        public void Bind(GameState state)
        {
            lastReputation = state.Reputation;
            shownFraction = state.Reputation / state.MaxReputation;
            pulse = 0f;
            shownMoney = 0f;
            lowStars = false;
            warningTime = 0f;
            starsPunchAge = moneyPunchAge = float.PositiveInfinity;
        }

        /// <param name="goal">The next money milestone, where the bar is full; null for none left.</param>
        public void Show(GameState state, float? goal = null)
        {
            var delta = Time.unscaledDeltaTime;
            ShowMoney(heldMoney ?? state.Money, goal, delta);

            var reputation = heldReputation ?? state.Reputation;
            lowStars = !state.IsOver && reputation > 0
                && reputation * starCount <= state.MaxReputation * warningAtStars;
            if (reputation != lastReputation)
            {
                pulse = 1f;
                lastReputation = reputation;
            }

            shownFraction = Mathf.MoveTowards(shownFraction, reputation / state.MaxReputation, delta / fillSeconds);
            starsFill.fillAmount = StarsFill(shownFraction);
            pulse = Mathf.MoveTowards(pulse, 0f, delta / pulseSeconds);
            moneyPulse = Mathf.MoveTowards(moneyPulse, 0f, delta / pulseSeconds);
        }

        void ShowMoney(double amount, float? goal, float delta)
        {
            money.text = goal.HasValue
                ? $"{Format.Number(amount)}/{Format.Money(goal.Value)}"
                : Format.Money(amount);

            float target = goal.HasValue ? Mathf.Clamp01((float)(amount / goal.Value)) : 1f;
            // Eases out: 3 time constants cover 95% of the way.
            shownMoney = Mathf.Lerp(shownMoney, target, 1f - Mathf.Exp(-3f * delta / moneyFillSeconds));
            moneyFill.fillAmount = shownMoney;
            // No line on an empty bar; it grows in with the first of the green.
            moneyEdge.fillAmount = shownMoney + Mathf.Min(shownMoney, moneyEdgeWidth);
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

            starsPunchAge += Time.unscaledDeltaTime;
            moneyPunchAge += Time.unscaledDeltaTime;
            warningTime = lowStars ? warningTime + Time.unscaledDeltaTime : 0f;
            float warning = lowStars ? 1f + warningPulseAmount *
                (0.5f - 0.5f * Mathf.Cos(warningTime * Mathf.PI * 2f / warningPulseSeconds)) : 1f;
            Place(starsPill, board.StarsPillAnchor, Vector2.Lerp(Vector2.one, pulseScale, pulse) * (RewardScale(starsPunchAge) * warning));
            Warning();
            Place(moneyPill, board.MoneyPillAnchor, Vector2.Lerp(Vector2.one, pulseScale, moneyPulse) * RewardScale(moneyPunchAge));

            if (starsGroup == null && starsPill != null) starsGroup = starsPill.GetComponent<CanvasGroup>();
            if (moneyGroup == null && moneyPill != null) moneyGroup = moneyPill.GetComponent<CanvasGroup>();
            Fade(starsGroup, !starsVisible ? 0f : dimStars ? dimmedAlpha : 1f);
            Fade(moneyGroup, !moneyVisible ? 0f : dimMoney ? dimmedAlpha : 1f);
        }

        /// <summary>The red of the game-over preview and of the warning, and the warning's shake.</summary>
        void Warning()
        {
            if (starsPill == null) return;
            if (starsGraphics == null)
            {
                starsGraphics = starsPill.GetComponentsInChildren<Graphic>(true);
                starsColours = new Color[starsGraphics.Length];
                for (int i = 0; i < starsGraphics.Length; i++) starsColours[i] = starsGraphics[i].color;
            }
            float red = danger;
            if (warn > 0f)
            {
                warn = Mathf.Max(0f, warn - Time.unscaledDeltaTime);
                float t = 1f - warn / warnSeconds;
                float flash = Mathf.Abs(Mathf.Sin(t * warnFlashes * Mathf.PI));
                red = Mathf.Max(red, flash);
                float shake = Mathf.Sin(t * Mathf.PI * warnFlashes * 6f) * warnShake * (1f - t) * starsPill.lossyScale.x;
                starsPill.position += Vector3.right * shake;
                starsPill.localScale *= 1f + warnSwell * flash;
            }
            for (int i = 0; i < starsGraphics.Length; i++)
                if (starsGraphics[i] != null)
                    starsGraphics[i].color = Color.Lerp(starsColours[i], starsColours[i] * dangerColour, red);
        }

        void Fade(CanvasGroup group, float alpha)
        {
            if (group == null) return;
            group.alpha = Mathf.MoveTowards(group.alpha, alpha, Time.unscaledDeltaTime / fadeSeconds);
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
