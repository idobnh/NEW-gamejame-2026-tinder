using Jam.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Jam.View
{
    /// <summary>
    /// The HUD in the table's top notch: reputation as stars in the left pill, money in the right pill.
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
        [Tooltip("Shrinks to fit the pill when the money and the next milestone are long. Set Font Size Max on it.")]
        [SerializeField] TMP_Text money;
        [Tooltip("Size of the next milestone after the money (\"/2,500$\"), compared with the money, in percent.")]
        [SerializeField, Min(10)] float goalSize = 70f;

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
        [Tooltip("Opacity of a pill the tutorial isn't talking about while Cupid talks.")]
        [SerializeField, Range(0, 1)] float dimmedAlpha = 0.3f;
        [SerializeField, Min(0.01f)] float fadeSeconds = 0.3f;

        Camera view;
        bool moneyVisible = true, dimStars, dimMoney;
        float lastReputation;
        float shownFraction;
        float pulse;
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

        /// <summary>The tutorial hides money until it introduces it; the pill fades in when shown.</summary>
        public void SetMoneyVisible(bool visible, bool instant = false)
        {
            moneyVisible = visible;
            if (instant && moneyGroup != null) moneyGroup.alpha = visible ? 1f : 0f;
        }

        /// <summary>Dims the pills Cupid isn't talking about.</summary>
        public void SetDimmed(bool stars, bool money)
        {
            dimStars = stars;
            dimMoney = money;
        }

        public void Bind(GameState state)
        {
            lastReputation = state.Reputation;
            shownFraction = state.Reputation / state.MaxReputation;
            pulse = 0f;
            lowStars = false;
            warningTime = 0f;
            starsPunchAge = moneyPunchAge = float.PositiveInfinity;
        }

        /// <param name="goal">The next money milestone, shown after the money ("412/2,500$"); null for none.</param>
        public void Show(GameState state, float? goal = null)
        {
            // The goal a little smaller, so the money itself still reads first.
            money.text = goal.HasValue
                ? $"{Format.Number(state.Money)}<size={goalSize}%>/{Format.Money(goal.Value)}</size>"
                : Format.Money(state.Money);

            var reputation = state.Reputation;
            lowStars = !state.IsOver && reputation > 0
                && reputation * starCount <= state.MaxReputation * warningAtStars;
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

            starsPunchAge += Time.unscaledDeltaTime;
            moneyPunchAge += Time.unscaledDeltaTime;
            warningTime = lowStars ? warningTime + Time.unscaledDeltaTime : 0f;
            float warning = lowStars ? 1f + warningPulseAmount *
                (0.5f - 0.5f * Mathf.Cos(warningTime * Mathf.PI * 2f / warningPulseSeconds)) : 1f;
            Place(starsPill, board.StarsPillAnchor, Vector2.Lerp(Vector2.one, pulseScale, pulse) * (RewardScale(starsPunchAge) * warning));
            Place(moneyPill, board.MoneyPillAnchor, Vector2.one * RewardScale(moneyPunchAge));

            if (starsGroup == null && starsPill != null) starsGroup = starsPill.GetComponent<CanvasGroup>();
            if (moneyGroup == null && moneyPill != null) moneyGroup = moneyPill.GetComponent<CanvasGroup>();
            Fade(starsGroup, dimStars ? dimmedAlpha : 1f);
            Fade(moneyGroup, !moneyVisible ? 0f : dimMoney ? dimmedAlpha : 1f);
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
