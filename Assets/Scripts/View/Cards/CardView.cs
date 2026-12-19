using Jam.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace Jam.View
{
    /// <summary>
    /// Shows one user: portrait, trait icons, patience bar and the match-target outline, tilts
    /// the card back and forth when the user is about to leave, and greys it while it is locked. Reads its user every frame. Layout numbers and colours are fields, so the
    /// card can be tuned in the Inspector.
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D), typeof(SortingGroup))]
    public sealed class CardView : MonoBehaviour
    {
        [SerializeField] private BoardConfig config;
        [SerializeField] private Transform artwork;
        [SerializeField] private SpriteRenderer portrait;
        [Tooltip("Fills the portrait window behind the (transparent) portrait with the card's colour, " +
                 "BoardConfig.traitColors. Hidden while a card shows a placeholder.")]
        [SerializeField] private SpriteRenderer portraitBackdrop;
        [SerializeField] private GameObject placeholder;
        [SerializeField] private SpriteRenderer[] traitSlots;
        [SerializeField] private SpriteRenderer patienceFill;
        [SerializeField] private SpriteRenderer targetOutline;
        [SerializeField] private CardMotion motion;

        [Header("Layout")]
        [Tooltip("The card size the artwork is laid out for. It is stretched to BoardConfig.cardSize, so keep " +
                 "the two the same shape.")]
        [SerializeField] private Vector2 artworkDesignSize = new Vector2(1.4257f, 2f);
        [Tooltip("Height every trait icon is scaled to, with two or three traits; each keeps its own width. " +
                 "Keep BoardConfig.smallestTraitIconSize in step.")]
        [SerializeField, Min(0.01f)] private float traitHeight = 0.309f;
        [Tooltip("A lone trait icon is this much bigger.")]
        [SerializeField, Min(0.1f)] private float singleTraitScale = 1.15f;
        [Tooltip("Space between neighbouring trait icons' edges; the row is centred on the card.")]
        [SerializeField, Min(0)] private float traitGap = 0.074f;
        [Tooltip("Centre of the portrait window, in artwork space.")]
        [SerializeField] private Vector2 portraitCentre = new Vector2(0f, 0.2884f);
        [Tooltip("Size of the portrait window an artist's portrait is scaled to fill.")]
        [SerializeField] private Vector2 portraitSize = new Vector2(1.294f, 1.294f);
        [Tooltip("Multiplies every portrait. Darken or grey it if players read faces before traits.")]
        [SerializeField] private Color portraitTint = Color.white;

        [Header("Locked")]
        [Tooltip("A grey film over the whole card, faded in while the user chats after a partial match " +
                 "and can't be used. Its colour is set here; its alpha is driven by Locked Tint Alpha.")]
        [SerializeField] private SpriteRenderer lockedTint;
        [Tooltip("How strong the grey film is while the card is locked.")]
        [SerializeField, Range(0, 1)] private float lockedTintAlpha = 0.35f;
        [Tooltip("Seconds the film takes to fade in or out.")]
        [SerializeField, Min(0.01f)] private float lockedTintSeconds = 0.2f;

        [Header("Target outline pulse")]
        [SerializeField, Min(0)] private float targetPulseAmount = 0.03f;
        [SerializeField, Min(0)] private float targetPulseSpeed = 7f;

        [Header("Tutorial")]
        [Tooltip("The whole patience bar, hidden until the tutorial introduces patience.")]
        [SerializeField] private GameObject patienceBar;
        [Tooltip("Sorting order of a card the tutorial spotlights: above the tutorial's dimmer (Tutorial prefab).")]
        [SerializeField] private int spotlightSortingOrder = 31000;

        [Header("Patience bar")]
        [Tooltip("Colour of the patience left at the High patience level. The colour shows the user's level, not the time left: " +
                 "partial matches move a user down a level, and each level drains at its own speed (GameConfig).")]
        [SerializeField] private Color patienceHigh = new Color32(0x49, 0xC1, 0x7A, 255);
        [Tooltip("Bar colour at the Mid patience level.")]
        [SerializeField] private Color patienceMid = new Color32(0xD1, 0x57, 0x29, 255);
        [Tooltip("Bar colour at the Low patience level.")]
        [SerializeField] private Color patienceLow = new Color32(0xCC, 0x39, 0x32, 255);
        [Tooltip("On, the patience left sits at the bar's right end and shrinks toward it; off (the game's " +
                 "choice), it sits at the left end and the bar drains from right to left.")]
        [SerializeField] private bool patienceFromRight;
        [Tooltip("A thin line at the edge between the patience left and the part used up. Optional; a sibling " +
                 "of the fill, so it moves with it.")]
        [SerializeField] private Transform patienceDivider;
        [Tooltip("Shows the part of the bar a bad match just took away.")]
        [SerializeField] private SpriteRenderer patienceLoss;
        [Tooltip("Seconds a refill takes to fill the bar.")]
        [SerializeField, Min(0.01f)] private float refillSeconds = 0.3f;
        [Tooltip("Seconds the lost part of the bar stays visible while it fades.")]
        [SerializeField, Min(0.01f)] private float lossFlashSeconds = 0.35f;
        [Tooltip("A change bigger than this in one frame is a refill or a loss, not normal draining.")]
        [SerializeField, Range(0, 1)] private float jumpThreshold = 0.02f;

        public User User { get; private set; }

        /// <summary>The user is chatting after a partial match, so the card can't be dragged or matched.</summary>
        internal bool IsLocked => User != null && User.IsChatting;
        private int displayedTraitCount;
        private SortingGroup sorting;
        private bool lifted;
        private Vector3 targetOutlineScale;
        private float shownPatience;
        private float refillFrom;
        private float refillTime = float.PositiveInfinity;
        private float lossFrom;
        private float lossTime = float.PositiveInfinity;
        // The full bar, for fills drawn in Sliced mode (they change size instead of scale).
        private Vector2 patienceFullSize;
        private float lockedAmount;
        private bool spotlit;
        private bool patienceStaged;
        private float stagedPatience;
        private PatienceLevel stagedLevel;
        private float stagedFlash;
        private float stagedLossFrom = -1f;
        private float stagedLossFall;
        private SpriteMaskInteraction lossMask;
        private Color lossColour;
        private Color stagedLossColour;
        internal BoxCollider2D Hitbox { get; private set; }

        public void Bind(User user)
        {
            User = user;
            displayedTraitCount = -1;
            shownPatience = user.Patience01;
            refillTime = lossTime = float.PositiveInfinity;
            lockedAmount = 0f;
            UpdateLockedTint(0f);
            motion.Snap(user.Id);
            if (portraitBackdrop != null && user.Traits.Count > 0)
                portraitBackdrop.color = config.traitColors[(int)user.Color];
            Refresh();
        }

        private void Awake()
        {
            artwork.localScale = new Vector3(config.cardSize.x / artworkDesignSize.x, config.cardSize.y / artworkDesignSize.y, 1f);
            Hitbox = GetComponent<BoxCollider2D>();
            Hitbox.size = config.cardSize;
            sorting = GetComponent<SortingGroup>();
            targetOutlineScale = targetOutline.transform.localScale;
            if (patienceLoss != null)
            {
                patienceLoss.enabled = false;
                lossMask = patienceLoss.maskInteraction;
                lossColour = patienceLoss.color;
            }
            if (lockedTint != null) lockedTint.enabled = false;
            patienceFullSize = patienceFill.drawMode == SpriteDrawMode.Simple ? Vector2.one : patienceFill.size;
        }

        private void LateUpdate()
        {
            // The held card on top, then the card it would match with, so its whole outline shows.
            sorting.sortingOrder = lifted ? short.MaxValue : targetOutline.enabled ? short.MaxValue - 1
                : spotlit ? spotlightSortingOrder + transform.GetSiblingIndex() : transform.GetSiblingIndex();
            if (User != null) Refresh();
            if (targetOutline.enabled)
            {
                var pulse = 1f + (Mathf.Sin(Time.unscaledTime * targetPulseSpeed) * 0.5f + 0.5f) * targetPulseAmount;
                targetOutline.transform.localScale = targetOutlineScale * pulse;
            }
        }

        private void Refresh()
        {
            if (patienceStaged)
            {
                // Handed back as it is drawn now, so the bar doesn't jump or replay a refill.
                shownPatience = stagedPatience;
                refillTime = lossTime = float.PositiveInfinity;
                SetPatience(shownPatience);
                StagedLoss();
            }
            else
                UpdatePatience(User.Patience01, Time.deltaTime);
            var level = patienceStaged ? stagedLevel : User.PatienceLevel;
            patienceFill.color = Color.Lerp(PatienceColour(level), Color.white, patienceStaged ? stagedFlash : 0f);
            UpdateWarning(User.Patience01);
            UpdateLockedTint(Time.deltaTime);
            if (displayedTraitCount == User.Traits.Count) return;

            displayedTraitCount = User.Traits.Count;
            for (int i = 0; i < Mathf.Min(displayedTraitCount, traitSlots.Length); i++)
            {
                var icon = config.TraitIcon(User.Traits[i], out var tint);
                traitSlots[i].sprite = icon;
                traitSlots[i].color = tint;
            }
            SetTraitCount(displayedTraitCount);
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
            patienceLoss.maskInteraction = lossMask;
            if (lossTime >= lossFlashSeconds || lossFrom <= target)
            {
                patienceLoss.enabled = false;
                return;
            }

            lossTime += deltaTime;
            float fade = 1f - Mathf.Clamp01(lossTime / lossFlashSeconds);
            PlaceSegment(patienceLoss, target, lossFrom);
            var colour = lossColour;
            colour.a *= fade;
            patienceLoss.color = colour;
            patienceLoss.enabled = true;
        }

        private void UpdateLockedTint(float deltaTime)
        {
            if (lockedTint == null) return;
            // Not while Cupid shows the card: it's on show, not busy. Unscaled then, as time is frozen.
            if (spotlit) deltaTime = Time.unscaledDeltaTime;
            lockedAmount = Mathf.MoveTowards(lockedAmount, IsLocked && !spotlit ? 1f : 0f, deltaTime / lockedTintSeconds);
            lockedTint.enabled = lockedAmount > 0f;
            var colour = lockedTint.color;
            colour.a = lockedTintAlpha * lockedAmount;
            lockedTint.color = colour;
        }

        /// <summary>Below BoardConfig.warningBelow the card tilts, faster as patience runs out.</summary>
        private void UpdateWarning(float patience)
        {
            float threshold = config.warningBelow;
            bool warn = patience < threshold && patience > 0f;
            motion.SetExpiring(warn ? 1f - patience / Mathf.Max(threshold, 1e-4f) : -1f);
        }

        internal void SetLifted(bool value)
        {
            lifted = value;
            transform.SetAsLastSibling();
            sorting.sortingOrder = value ? short.MaxValue : transform.GetSiblingIndex();
            motion.SetLifted(value);
        }

        internal void SetHovered(bool value) => motion.SetHovered(value);

        /// <summary>A knock on the table nearby: the card's picture jolts, its place on the board doesn't move.</summary>
        internal void Bump(float strength, Vector2 away) => motion.Bump(strength, away);

        /// <summary>Shows or hides the patience bar (the tutorial hides it at first).</summary>
        internal void SetPatienceVisible(bool visible)
        {
            if (patienceBar != null && patienceBar.activeSelf != visible) patienceBar.SetActive(visible);
        }

        /// <summary>
        /// Draws the patience bar as the tutorial stages it (how full, 0 to 1, and at which level)
        /// instead of as the user has it; null hands the bar back to the user.
        /// </summary>
        /// <param name="flash">How far the bar's colour is washed to white, 0 to 1: a flash as its level changes.</param>
        internal void StagePatience(float? fraction, PatienceLevel level = PatienceLevel.High, float flash = 0f)
        {
            patienceStaged = fraction.HasValue;
            stagedPatience = Mathf.Clamp01(fraction ?? 0f);
            stagedLevel = level;
            stagedFlash = Mathf.Clamp01(flash);
            if (!patienceStaged) stagedLossFrom = -1f;
        }

        /// <summary>
        /// While the bar is staged: the piece between the staged patience and <paramref name="from"/>
        /// breaks off, turns <paramref name="colour"/> and drops to rest just under the bar as
        /// <paramref name="fall"/> goes 0 to 1 (a bad match's lost seconds, acted out by the tutorial).
        /// It stays there, so the gap it left and the piece itself both show. A negative from shows none.
        /// </summary>
        internal void StagePatienceLoss(float from, float fall, Color colour)
        {
            stagedLossFrom = from;
            stagedLossFall = Mathf.Clamp01(fall);
            stagedLossColour = colour;
        }

        /// <summary>The bar's colour at this patience level.</summary>
        internal Color PatienceColour(PatienceLevel level) =>
            level == PatienceLevel.Low ? patienceLow : level == PatienceLevel.Mid ? patienceMid : patienceHigh;

        private void StagedLoss()
        {
            if (patienceLoss == null) return;
            bool show = stagedLossFrom > stagedPatience;
            patienceLoss.enabled = show;
            // Out of the bar's mask while it falls, so it can leave the bar.
            patienceLoss.maskInteraction = show ? SpriteMaskInteraction.None : lossMask;
            if (!show) return;
            PlaceSegment(patienceLoss, stagedPatience, stagedLossFrom);
            float height = patienceFill.drawMode == SpriteDrawMode.Simple ? 1f : patienceFullSize.y;
            // Drops straight down with a little bounce, and rests a bar and a half down.
            float fall = stagedLossFall;
            float drop = fall < 0.7f ? Ease.InQuad(fall / 0.7f) : 1f - 0.12f * Mathf.Sin((fall - 0.7f) / 0.3f * Mathf.PI);
            patienceLoss.transform.localPosition += new Vector3(0f, -drop * height * 1.6f, 0f);
            patienceLoss.color = Color.Lerp(lossColour, stagedLossColour, Mathf.Clamp01(fall * 3f));
        }

        /// <summary>
        /// Draws the card above the tutorial's dimmer while Cupid points at it. Applied at once, so it
        /// also works on a card that is leaving (and no longer updates itself).
        /// </summary>
        internal void SetSpotlit(bool value)
        {
            spotlit = value;
            if (sorting != null && !lifted)
                sorting.sortingOrder = value ? spotlightSortingOrder + transform.GetSiblingIndex() : transform.GetSiblingIndex();
        }

        public void SetPortrait(Sprite sprite)
        {
            portrait.sprite = sprite;
            portrait.color = portraitTint;
            placeholder.SetActive(sprite == null);
            if (portraitBackdrop != null) portraitBackdrop.enabled = sprite != null;
            if (sprite == null) return;

            // Fill the window without stretching the artist's portrait.
            Vector2 size = sprite.bounds.size;
            float scale = Mathf.Max(portraitSize.x / size.x, portraitSize.y / size.y);
            portrait.transform.localScale = new Vector3(scale, scale, 1f);
            portrait.transform.localPosition = (Vector3)portraitCentre - sprite.bounds.center * scale;
        }

        /// <summary>
        /// Shows the first <paramref name="count"/> icons in a row centred on the card, each scaled to
        /// the trait height (keeping its shape) with an even gap between neighbours' edges.
        /// </summary>
        public void SetTraitCount(int count)
        {
            count = Mathf.Clamp(count, 0, traitSlots.Length);
            float height = count == 1 ? traitHeight * singleTraitScale : traitHeight;
            float rowWidth = 0f;
            for (int i = 0; i < count; i++)
                rowWidth += IconWidth(traitSlots[i], height) + (i > 0 ? traitGap : 0f);

            float left = -rowWidth * 0.5f;
            for (int i = 0; i < traitSlots.Length; i++)
            {
                var slot = traitSlots[i];
                slot.enabled = i < count;
                if (i >= count) continue;
                float width = IconWidth(slot, height);
                float scale = slot.sprite != null ? height / slot.sprite.bounds.size.y : height;
                slot.transform.localScale = new Vector3(scale, scale, 1f);
                var centre = slot.sprite != null ? (Vector2)slot.sprite.bounds.center * scale : Vector2.zero;
                slot.transform.localPosition = new Vector3(left + width * 0.5f - centre.x, -centre.y, 0f);
                left += width + traitGap;
            }
        }

        private static float IconWidth(SpriteRenderer slot, float height)
        {
            if (slot.sprite == null) return height;
            var size = slot.sprite.bounds.size;
            return height * size.x / size.y;
        }

        public void SetPatience(float fraction)
        {
            fraction = Mathf.Clamp01(fraction);
            PlaceSegment(patienceFill, 0f, fraction);
            if (patienceDivider == null) return;
            bool show = fraction > 0f && fraction < 1f;
            if (patienceDivider.gameObject.activeSelf != show) patienceDivider.gameObject.SetActive(show);
            float edge = (patienceFromRight ? 1f - fraction : fraction) - 0.5f;
            float length = patienceFill.drawMode == SpriteDrawMode.Simple ? 1f : patienceFullSize.x;
            var position = patienceDivider.localPosition;
            patienceDivider.localPosition = new Vector3(edge * length, position.y, position.z);
        }

        /// <summary>
        /// Stretches a bar piece over [from, to] of the patience (0 = none, 1 = full): measured from the
        /// bar's right end with Patience From Right, else from its left end.
        /// </summary>
        private void PlaceSegment(SpriteRenderer piece, float from, float to)
        {
            if (patienceFromRight) (from, to) = (1f - to, 1f - from);
            float length = to - from, middle = (from + to) * 0.5f - 0.5f;
            piece.transform.localRotation = Quaternion.identity;
            if (piece.drawMode == SpriteDrawMode.Simple)
            {
                piece.transform.localScale = new Vector3(length, 1f, 1f);
                piece.transform.localPosition = new Vector3(middle, 0f, 0f);
                return;
            }

            piece.size = new Vector2(length * patienceFullSize.x, patienceFullSize.y);
            piece.transform.localPosition = new Vector3(middle * patienceFullSize.x, 0f, 0f);
        }

        /// <summary>Outlines this card as where the held card would land. Its colour is set on the prefab.</summary>
        public void ShowTarget() => targetOutline.enabled = true;

        public void HideTarget()
        {
            targetOutline.enabled = false;
            targetOutline.transform.localScale = targetOutlineScale;
        }
    }
}
