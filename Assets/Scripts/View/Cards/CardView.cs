using Jam.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace Jam.View
{
    /// <summary>
    /// Shows one user: portrait, trait icons, patience bar, the match-target outline and the
    /// patience warning. Reads its user every frame. Layout numbers and colours are fields, so the
    /// card can be tuned in the Inspector.
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D), typeof(SortingGroup))]
    public sealed class CardView : MonoBehaviour
    {
        [SerializeField] private BoardConfig config;
        [SerializeField] private Transform artwork;
        [SerializeField] private SpriteRenderer portrait;
        [SerializeField] private GameObject placeholder;
        [SerializeField] private SpriteRenderer[] traitSlots;
        [SerializeField] private SpriteRenderer patienceFill;
        [SerializeField] private SpriteRenderer targetOutline;
        [SerializeField] private CardMotion motion;

        [Header("Layout")]
        [Tooltip("The card size the artwork is laid out for. It is stretched to BoardConfig.cardSize.")]
        [SerializeField] private Vector2 artworkDesignSize = new Vector2(1.5f, 2f);
        [Tooltip("Distance between trait icon centres.")]
        [SerializeField] private float traitSpacing = 0.43f;
        [Tooltip("Icon size with one trait.")]
        [SerializeField] private float singleTraitSize = 0.40f;
        [Tooltip("Icon size with two or three traits. Keep BoardConfig.smallestTraitIconSize in step.")]
        [SerializeField] private float traitSize = 0.35f;
        [Tooltip("Centre of the portrait window, in artwork space.")]
        [SerializeField] private Vector2 portraitCentre = new Vector2(0f, 0.31f);
        [Tooltip("Size of the portrait window an artist's portrait is scaled to fill.")]
        [SerializeField] private Vector2 portraitSize = new Vector2(1.4f, 1.27f);
        [Tooltip("Multiplies every portrait. Darken or grey it if players read faces before traits.")]
        [SerializeField] private Color portraitTint = Color.white;

        [Header("Target outline pulse")]
        [SerializeField, Min(0)] private float targetPulseAmount = 0.03f;
        [SerializeField, Min(0)] private float targetPulseSpeed = 7f;

        [Header("Patience bar")]
        [SerializeField] private Color patienceHigh = new Color(0.30f, 0.85f, 0.45f);
        [SerializeField] private Color patienceMid = new Color(0.98f, 0.80f, 0.25f);
        [SerializeField] private Color patienceLow = new Color(0.95f, 0.30f, 0.30f);
        [Tooltip("Shows the part of the bar a bad match just took away.")]
        [SerializeField] private SpriteRenderer patienceLoss;
        [Tooltip("Seconds a refill takes to fill the bar.")]
        [SerializeField, Min(0.01f)] private float refillSeconds = 0.3f;
        [Tooltip("Seconds the lost part of the bar stays visible while it fades.")]
        [SerializeField, Min(0.01f)] private float lossFlashSeconds = 0.35f;
        [Tooltip("A change bigger than this in one frame is a refill or a loss, not normal draining.")]
        [SerializeField, Range(0, 1)] private float jumpThreshold = 0.02f;

        [Header("Patience warning")]
        [Tooltip("Frame that pulses while patience is below BoardConfig.warningFlashBelow.")]
        [SerializeField] private SpriteRenderer warningFrame;
        [Tooltip("Pulses per second just below the threshold.")]
        [SerializeField, Min(0)] private float warningSlowHz = 2f;
        [Tooltip("Pulses per second at zero patience.")]
        [SerializeField, Min(0)] private float warningFastHz = 5f;

        [Header("New trait")]
        [SerializeField, Min(0.01f)] private float iconPopSeconds = 0.25f;
        [SerializeField, Min(1)] private float iconPopOvershoot = 1.2f;

        public User User { get; private set; }
        private int displayedTraitCount;
        private SortingGroup sorting;
        private bool lifted;
        private Vector3 targetOutlineScale;
        private float shownPatience;
        private float refillFrom;
        private float refillTime = float.PositiveInfinity;
        private float lossFrom;
        private float lossTime = float.PositiveInfinity;
        private float warningPhase;
        private Color warningColour;
        private float[] iconPopTime;
        internal BoxCollider2D Hitbox { get; private set; }

        public void Bind(User user)
        {
            User = user;
            displayedTraitCount = -1;
            shownPatience = user.Patience01;
            refillTime = lossTime = float.PositiveInfinity;
            motion.Snap(user.Id);
            Refresh();
        }

        private void Awake()
        {
            artwork.localScale = new Vector3(config.cardSize.x / artworkDesignSize.x, config.cardSize.y / artworkDesignSize.y, 1f);
            Hitbox = GetComponent<BoxCollider2D>();
            Hitbox.size = config.cardSize;
            sorting = GetComponent<SortingGroup>();
            targetOutlineScale = targetOutline.transform.localScale;
            iconPopTime = new float[traitSlots.Length];
            for (int i = 0; i < iconPopTime.Length; i++) iconPopTime[i] = float.PositiveInfinity;
            if (warningFrame != null)
            {
                warningColour = warningFrame.color;
                warningFrame.enabled = false;
            }
            if (patienceLoss != null) patienceLoss.enabled = false;
        }

        private void LateUpdate()
        {
            // The held card on top, then the card it would match with, so its whole outline shows.
            sorting.sortingOrder = lifted ? short.MaxValue : targetOutline.enabled ? short.MaxValue - 1 : transform.GetSiblingIndex();
            if (User != null) Refresh();
            if (targetOutline.enabled)
            {
                var pulse = 1f + (Mathf.Sin(Time.unscaledTime * targetPulseSpeed) * 0.5f + 0.5f) * targetPulseAmount;
                targetOutline.transform.localScale = targetOutlineScale * pulse;
            }
        }

        private void Refresh()
        {
            UpdatePatience(User.Patience01, Time.deltaTime);
            UpdateWarning(User.Patience01, Time.deltaTime);
            UpdateIconPops(Time.deltaTime);
            if (displayedTraitCount == User.Traits.Count) return;

            // A trait added after the card first showed pops in.
            for (int i = Mathf.Max(0, displayedTraitCount); displayedTraitCount >= 0 && i < Mathf.Min(User.Traits.Count, traitSlots.Length); i++)
                iconPopTime[i] = 0f;
            displayedTraitCount = User.Traits.Count;
            SetTraitCount(displayedTraitCount);
            for (int i = 0; i < Mathf.Min(displayedTraitCount, traitSlots.Length); i++)
            {
                var trait = User.Traits[i];
                SetTrait(i, config.TraitSprite(trait.Shape), (int)trait.Color);
            }
            UpdateIconPops(0f);
        }

        /// <summary>
        /// Normal draining shows as is. A refill fills the bar over refillSeconds; a sudden loss
        /// drops it at once and flashes the lost part.
        /// </summary>
        private void UpdatePatience(float target, float deltaTime)
        {
            if (target > shownPatience + jumpThreshold && refillTime >= refillSeconds)
            {
                refillFrom = shownPatience;
                refillTime = 0f;
            }

            if (refillTime < refillSeconds)
            {
                refillTime += deltaTime;
                float t = Mathf.Clamp01(refillTime / refillSeconds);
                shownPatience = Mathf.Lerp(refillFrom, target, 1f - (1f - t) * (1f - t));
            }
            else
            {
                if (shownPatience - target > jumpThreshold)
                {
                    lossFrom = shownPatience;
                    lossTime = 0f;
                }
                shownPatience = target;
            }

            SetPatience(shownPatience);
            UpdateLoss(target, deltaTime);
        }

        private void UpdateLoss(float target, float deltaTime)
        {
            if (patienceLoss == null) return;
            if (lossTime >= lossFlashSeconds || lossFrom <= target)
            {
                patienceLoss.enabled = false;
                return;
            }

            lossTime += deltaTime;
            float fade = 1f - Mathf.Clamp01(lossTime / lossFlashSeconds);
            var segment = patienceLoss.transform;
            segment.localScale = new Vector3(lossFrom - target, 1f, 1f);
            segment.localPosition = new Vector3((lossFrom + target) * 0.5f - 0.5f, 0f, 0f);
            var colour = patienceLoss.color;
            colour.a = fade;
            patienceLoss.color = colour;
            patienceLoss.enabled = true;
        }

        private void UpdateWarning(float patience, float deltaTime)
        {
            if (warningFrame == null) return;
            float threshold = config.warningFlashBelow;
            bool warn = patience < threshold && patience > 0f;
            warningFrame.enabled = warn;
            if (!warn)
            {
                warningPhase = 0f;
                return;
            }

            // Faster as patience runs out; the phase carries over so the speed-up doesn't jump.
            float urgency = 1f - patience / Mathf.Max(threshold, 1e-4f);
            warningPhase += Mathf.Lerp(warningSlowHz, warningFastHz, urgency) * deltaTime;
            var colour = warningColour;
            colour.a *= 0.5f - 0.5f * Mathf.Cos(warningPhase * 2f * Mathf.PI);
            warningFrame.color = colour;
        }

        private void UpdateIconPops(float deltaTime)
        {
            int count = Mathf.Clamp(displayedTraitCount, 0, traitSlots.Length);
            for (int i = 0; i < traitSlots.Length; i++)
            {
                if (iconPopTime[i] > iconPopSeconds) continue;
                iconPopTime[i] += deltaTime;
                float t = Mathf.Clamp01(iconPopTime[i] / iconPopSeconds);
                float pop = t < 0.6f
                    ? Mathf.Lerp(0f, iconPopOvershoot, t / 0.6f)
                    : Mathf.Lerp(iconPopOvershoot, 1f, (t - 0.6f) / 0.4f);
                float size = TraitSize(count) * pop;
                traitSlots[i].transform.localScale = new Vector3(size, size, 1f);
            }
        }

        internal void SetLifted(bool value)
        {
            lifted = value;
            transform.SetAsLastSibling();
            sorting.sortingOrder = value ? short.MaxValue : transform.GetSiblingIndex();
            motion.SetLifted(value);
        }

        internal void SetHovered(bool value) => motion.SetHovered(value);

        public void SetPortrait(Sprite sprite)
        {
            portrait.sprite = sprite;
            portrait.color = portraitTint;
            placeholder.SetActive(sprite == null);
            if (sprite == null) return;

            // Fill the window without stretching the artist's portrait.
            Vector2 size = sprite.bounds.size;
            float scale = Mathf.Max(portraitSize.x / size.x, portraitSize.y / size.y);
            portrait.transform.localScale = new Vector3(scale, scale, 1f);
            portrait.transform.localPosition = (Vector3)portraitCentre - sprite.bounds.center * scale;
        }

        public void SetTraitCount(int count)
        {
            count = Mathf.Clamp(count, 0, traitSlots.Length);
            float size = TraitSize(count);
            for (int i = 0; i < traitSlots.Length; i++)
            {
                var slot = traitSlots[i];
                slot.enabled = i < count;
                float x = (i - (count - 1) * 0.5f) * traitSpacing;
                slot.transform.localPosition = new Vector3(x, 0, 0);
                slot.transform.localScale = new Vector3(size, size, 1f);
            }
        }

        private float TraitSize(int count) => count == 1 ? singleTraitSize : traitSize;

        public void SetTrait(int slot, Sprite shape, int colorIndex)
        {
            traitSlots[slot].sprite = shape;
            traitSlots[slot].color = config.traitColors[colorIndex];
        }

        public void SetPatience(float fraction)
        {
            fraction = Mathf.Clamp01(fraction);
            var fill = patienceFill.transform;
            fill.localScale = new Vector3(fraction, 1, 1);
            fill.localPosition = new Vector3((fraction - 1f) * 0.5f, 0, 0);
            patienceFill.color = fraction < config.patienceRedBelow ? patienceLow
                : fraction < config.patienceYellowBelow ? patienceMid : patienceHigh;
        }

        public void ShowTarget(Color color)
        {
            targetOutline.color = color;
            targetOutline.enabled = true;
        }

        public void HideTarget()
        {
            targetOutline.enabled = false;
            targetOutline.transform.localScale = targetOutlineScale;
        }
    }
}
