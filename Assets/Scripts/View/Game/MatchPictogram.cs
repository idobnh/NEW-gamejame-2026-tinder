using System.Collections.Generic;
using Jam.Core;
using UnityEngine;

namespace Jam.View
{
    /// <summary>
    /// The tutorial's wordless "equation" under the cards on show: why a match came out as it did. A
    /// row for colour (a paint drop in each card's colour, = or ≠ between them, ✓ or ✗ after) and a
    /// row for shapes (each card's shapes in plain cream, the ones they share lit, the others greyed),
    /// then an arrow down to the outcome: the +star, the +money, the red cross, or the −star of a
    /// walk-out. The pieces pop in one after another so the eye follows the reasoning; what the two
    /// cards share keeps pulsing. Drawn with the game's own art and the glyphs in Art/Tutorial/Glyphs
    /// (no letters). World-space sprites above the tutorial's dimmer. On the Tutorial prefab, driven by
    /// TutorialView; AgentScripts/BuildTutorial.cs builds its pieces.
    /// </summary>
    public sealed class MatchPictogram : MonoBehaviour
    {
        [Header("Pieces")]
        [SerializeField] private SpriteRenderer colourA;
        [SerializeField] private SpriteRenderer colourSign;
        [SerializeField] private SpriteRenderer colourB;
        [SerializeField] private SpriteRenderer colourMark;
        [Tooltip("Up to three shapes for each card.")]
        [SerializeField] private SpriteRenderer[] shapesA = new SpriteRenderer[3];
        [SerializeField] private SpriteRenderer shapeSign;
        [SerializeField] private SpriteRenderer[] shapesB = new SpriteRenderer[3];
        [SerializeField] private SpriteRenderer shapeMark;
        [SerializeField] private SpriteRenderer arrow;
        [SerializeField] private SpriteRenderer outcome;
        [Tooltip("The ▼ beside each card's patience bar when a partial match drops its level.")]
        [SerializeField] private SpriteRenderer[] chevrons = new SpriteRenderer[2];

        [Header("Glyphs")]
        [SerializeField] private Sprite equalsSprite;
        [SerializeField] private Sprite notEqualSprite;
        [SerializeField] private Sprite checkSprite;
        [SerializeField] private Sprite crossMarkSprite;

        [Header("Outcomes")]
        [SerializeField] private Sprite starGain;
        [SerializeField] private Sprite moneyGain;
        [SerializeField] private Sprite badCross;
        [SerializeField] private Color badCrossColour = new Color(0.95f, 0.35f, 0.35f);
        [SerializeField] private Sprite starLoss;
        [Tooltip("The whole star a walk-out takes from the stars pill, before it breaks into the −star.")]
        [SerializeField] private Sprite star;

        [Header("Colours")]
        [Tooltip("Shapes are drawn in this, not in the card's colour, so the shape row is about shape alone.")]
        [SerializeField] private Color shapeColour = new Color32(0xFF, 0xF6, 0xE8, 255);
        [Tooltip("= and the shared pieces.")]
        [SerializeField] private Color litColour = Color.white;
        [Tooltip("≠ and the pieces the cards don't share.")]
        [SerializeField] private Color greyColour = new Color(0.62f, 0.58f, 0.64f, 0.55f);
        [SerializeField] private Color checkColour = new Color32(0x00, 0xBC, 0x78, 255);
        [SerializeField] private Color crossMarkColour = new Color(0.62f, 0.58f, 0.64f, 0.8f);
        [SerializeField] private Color chevronColour = new Color32(0xFF, 0x9D, 0x00, 255);

        [Header("Layout (shares of the screen's height)")]
        [Tooltip("Height of a paint drop, a shape row's shapes, and a sign.")]
        [SerializeField] private float chipSize = 0.075f;
        [Tooltip("A paint drop is this much taller than the chip size: it is narrow.")]
        [SerializeField] private float dropScale = 1.2f;
        [Tooltip("Space between the bottom of the cards and the top of the first row.")]
        [SerializeField] private float topGap = 0.035f;
        [Tooltip("From one row's middle to the next.")]
        [SerializeField] private float rowSpacing = 0.095f;
        [Tooltip("How far right of the right-hand column the ✓ or ✗ sits.")]
        [SerializeField] private float markOffset = 0.115f;
        [SerializeField] private float markSize = 0.05f;
        [SerializeField] private float arrowSize = 0.055f;
        [SerializeField] private float outcomeSize = 0.11f;
        [Tooltip("Space between the shapes in a row.")]
        [SerializeField] private float shapeGap = 0.012f;

        [Header("Timing (seconds)")]
        [SerializeField] private float firstRowAt = 0.15f;
        [Tooltip("Between one row starting and the next.")]
        [SerializeField] private float rowSeconds = 0.5f;
        [Tooltip("How long a piece takes to pop in.")]
        [SerializeField] private float popSeconds = 0.25f;
        [Tooltip("After the last row starts: the arrow, then the outcome.")]
        [SerializeField] private float arrowAfterRow = 0.5f;
        [SerializeField] private float outcomeAfterArrow = 0.2f;
        [Tooltip("What the cards share pulses this much bigger, this many times a second.")]
        [SerializeField] private float pulseAmount = 0.1f;
        [SerializeField] private float pulseSpeed = 1.6f;

        private sealed class Piece
        {
            public SpriteRenderer Renderer;
            public Vector3 Scale;
            public Color Colour;
            public float At;
            public bool Pulses;
        }

        private readonly List<Piece> pieces = new();
        private float speed = 1f;
        private float alpha = 1f;

        /// <summary>When the outcome has popped in (or, for a walk-out, where the star is to land), in seconds from Show.</summary>
        public float RowsDoneAt { get; private set; }

        /// <summary>The outcome's sprite, for the flights to and from the HUD.</summary>
        public SpriteRenderer Outcome => outcome;

        /// <summary>Where the outcome sits in the equation, and its size there.</summary>
        public Vector3 OutcomeHome { get; private set; }
        public Vector3 OutcomeScale { get; private set; }

        public Sprite WholeStar => star;
        public Sprite BrokenStar => starLoss;

        private void Awake() => Hide();

        /// <summary>Hides every piece.</summary>
        public void Hide()
        {
            pieces.Clear();
            foreach (var renderer in GetComponentsInChildren<SpriteRenderer>(true))
                renderer.enabled = false;
        }

        /// <summary>
        /// Lays the equation out for this moment under the cards on show and starts it (Animate(0)).
        /// leftX and rightX are the middles of the two cards (equal for one card), bottom the world
        /// height of their lower edge, unit the screen's height in world units. b is null for a
        /// walk-out, which shows only the arrow and where the star lands.
        /// </summary>
        public void Show(TutorialMoment moment, User a, User b, float leftX, float rightX, float bottom, float unit, BoardConfig config, float timeScale = 1f)
        {
            Hide();
            this.config = config;
            speed = Mathf.Max(timeScale, 0.01f);
            alpha = 1f;
            float middle = (leftX + rightX) * 0.5f;
            float y = bottom - (topGap + chipSize * 0.5f) * unit;
            float at = firstRowAt;

            if (b != null)
            {
                // Colour: a paint drop in each card's colour.
                bool sameColour = a.Color == b.Color;
                Add(colourA, config.traitColors[(int)a.Color], new Vector3(leftX, y), chipSize * dropScale * unit, at, sameColour, dim: !sameColour);
                Add(colourB, config.traitColors[(int)b.Color], new Vector3(rightX, y), chipSize * dropScale * unit, at, sameColour, dim: !sameColour);
                AddSign(colourSign, colourMark, sameColour, new Vector3(middle, y), new Vector3(rightX + markOffset * unit, y), unit, at);
                at += rowSeconds;
                y -= rowSpacing * unit;

                // Shapes: plain, the shared ones lit.
                bool sameShapes = a.Traits.SetEquals(b.Traits) || ShareAShape(a, b);
                AddShapes(shapesA, a, b, leftX, y, unit, at);
                AddShapes(shapesB, b, a, rightX, y, unit, at);
                AddSign(shapeSign, shapeMark, sameShapes, new Vector3(middle, y), new Vector3(rightX + markOffset * unit, y), unit, at);
                y -= (chipSize * 0.5f + 0.02f + arrowSize * 0.5f) * unit;
                at += arrowAfterRow;
            }
            else
            {
                y = bottom - (topGap + arrowSize * 0.5f) * unit;
            }

            Add(arrow, litColour, new Vector3(middle, y), arrowSize * unit, at, pulses: false, dim: false);
            at += outcomeAfterArrow;
            y -= (arrowSize * 0.5f + 0.015f + outcomeSize * 0.5f) * unit;

            var sprite = moment switch
            {
                TutorialMoment.PerfectMatch or TutorialMoment.MultiShape => starGain,
                TutorialMoment.PartialMatch => moneyGain,
                TutorialMoment.BadMatch => badCross,
                _ => starLoss,
            };
            outcome.sprite = sprite;
            var colour = moment == TutorialMoment.BadMatch ? badCrossColour : Color.white;
            OutcomeHome = new Vector3(middle, y, transform.position.z);
            OutcomeScale = Fit(sprite, outcomeSize * unit);
            if (moment == TutorialMoment.WalkOut)
            {
                // The star flies down from the HUD instead (TutorialView); it lands about now.
                RowsDoneAt = at / speed + 0.8f;
                outcome.color = colour;
                return;
            }
            Add(outcome, colour, OutcomeHome, outcomeSize * unit, at, pulses: false, dim: false);
            RowsDoneAt = (at + popSeconds) / speed;
            Animate(0f);
        }

        private static bool ShareAShape(User a, User b)
        {
            foreach (var x in a.Traits)
                foreach (var y in b.Traits)
                    if (x.Shape == y.Shape) return true;
            return false;
        }

        private void AddSign(SpriteRenderer sign, SpriteRenderer mark, bool same, Vector3 at, Vector3 markAt, float unit, float time)
        {
            sign.sprite = same ? equalsSprite : notEqualSprite;
            Add(sign, same ? litColour : greyColour, at, chipSize * 0.8f * unit, time + popSeconds, same, dim: false);
            mark.sprite = same ? checkSprite : crossMarkSprite;
            Add(mark, same ? checkColour : crossMarkColour, markAt, markSize * unit, time + popSeconds * 1.8f, pulses: false, dim: false);
        }

        /// <summary>The card's shapes in a row centred on x: lit where the other card has the same shape, grey where not.</summary>
        private void AddShapes(SpriteRenderer[] slots, User user, User other, float x, float y, float unit, float time)
        {
            int count = Mathf.Min(user.Traits.Count, slots.Length);
            float height = chipSize * (count == 1 ? 0.9f : 0.7f) * unit;
            var widths = new float[count];
            float total = 0f;
            for (int i = 0; i < count; i++)
            {
                slots[i].sprite = ShapeSprite(user.Traits[i]);
                var size = slots[i].sprite != null ? slots[i].sprite.bounds.size : Vector3.one;
                widths[i] = height * size.x / size.y;
                total += widths[i] + (i > 0 ? shapeGap * unit : 0f);
            }
            float left = x - total * 0.5f;
            for (int i = 0; i < count; i++)
            {
                bool shared = false;
                foreach (var trait in other.Traits)
                    if (trait.Shape == user.Traits[i].Shape) shared = true;
                Add(slots[i], shapeColour, new Vector3(left + widths[i] * 0.5f, y), height, time + i * 0.06f, shared, dim: !shared);
                left += widths[i] + shapeGap * unit;
            }
        }

        private BoardConfig config;

        private Sprite ShapeSprite(Trait trait) =>
            config != null && (int)trait.Shape < config.traitSprites.Length ? config.traitSprites[(int)trait.Shape] : null;

        private void Add(SpriteRenderer renderer, Color colour, Vector3 position, float height, float at, bool pulses, bool dim)
        {
            if (renderer == null) return;
            if (dim) colour = new Color(colour.r * greyColour.r, colour.g * greyColour.g, colour.b * greyColour.b, colour.a * greyColour.a);
            renderer.transform.position = new Vector3(position.x, position.y, transform.position.z);
            pieces.Add(new Piece { Renderer = renderer, Scale = Fit(renderer.sprite, height), Colour = colour, At = at / speed, Pulses = pulses });
        }

        private static Vector3 Fit(Sprite sprite, float height)
        {
            float own = sprite != null ? sprite.bounds.size.y : 1f;
            float scale = height / Mathf.Max(own, 1e-4f);
            return new Vector3(scale, scale, 1f);
        }

        /// <summary>Shows the pieces as they are this many seconds after Show: popped in on time, the shared ones pulsing.</summary>
        public void Animate(float time)
        {
            foreach (var piece in pieces)
            {
                float t = (time - piece.At) / (popSeconds / speed);
                piece.Renderer.enabled = t > 0f;
                if (t <= 0f) continue;
                float size = t < 1f ? Pop(t) : 1f;
                if (piece.Pulses && t >= 1f)
                    size *= 1f + pulseAmount * 0.5f * (1f - Mathf.Cos((time - piece.At - popSeconds / speed) * pulseSpeed * Mathf.PI * 2f));
                piece.Renderer.transform.localScale = piece.Scale * size;
                var colour = piece.Colour;
                colour.a *= alpha;
                piece.Renderer.color = colour;
            }
        }

        /// <summary>Fades the whole equation (and leaves the outcome alone if it's flying).</summary>
        public void SetAlpha(float value, bool includeOutcome)
        {
            alpha = Mathf.Clamp01(value);
            foreach (var piece in pieces)
            {
                if (!includeOutcome && piece.Renderer == outcome) continue;
                var colour = piece.Colour;
                colour.a *= alpha;
                piece.Renderer.color = colour;
            }
            foreach (var chevron in chevrons)
                if (chevron != null && chevron.enabled)
                {
                    var colour = chevron.color;
                    colour.a = alpha;
                    chevron.color = colour;
                }
        }

        /// <summary>The ▼ beside a card's bar: popped in by t (0 to 1) at this world position and height.</summary>
        public void ShowChevron(int index, Vector3 position, float height, float t)
        {
            if (index < 0 || index >= chevrons.Length || chevrons[index] == null) return;
            var chevron = chevrons[index];
            chevron.enabled = t > 0f;
            if (t <= 0f) return;
            chevron.transform.position = new Vector3(position.x, position.y, transform.position.z);
            chevron.transform.localScale = Fit(chevron.sprite, height) * (t < 1f ? Pop(t) : 1f);
            var colour = chevronColour;
            colour.a *= alpha;
            chevron.color = colour;
        }

        /// <summary>Grows past full size and settles: 0 → 1.2 → 1.</summary>
        private static float Pop(float t) =>
            t < 0.6f ? Mathf.Lerp(0f, 1.2f, Ease.OutQuad(t / 0.6f)) : Mathf.Lerp(1.2f, 1f, Ease.InOutSine((t - 0.6f) / 0.4f));
    }
}
