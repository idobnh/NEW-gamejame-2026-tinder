using System.Collections.Generic;
using Jam.Core;
using UnityEngine;

namespace Jam.View
{
    /// <summary>
    /// The tutorial's wordless "equation" under the cards on show: why a match came out as it did. A
    /// row for colour (a little card under each card, its portrait window in that card's colour, = and
    /// a green ✓, or ≠ and a grey ✗) and a
    /// row for shapes (each card's shapes in plain cream, the ones they share lit, the others greyed:
    /// = and a green ✓ when the shapes are the very same, ≈ and an orange ✓ when they share some but
    /// not all, ≠ and a grey ✗ when they share none), then an arrow down to the outcome: the +star
    /// (every ✓ green), the +money (any ✓), the red cross and a broken red patience bar (no ✓: lost
    /// seconds), or the −star of a walk-out. The pieces pop in one after another so the eye follows the reasoning; what the two
    /// cards share keeps pulsing. Drawn with the game's own art and the glyphs in Art/Tutorial/Glyphs
    /// (no letters). World-space sprites above the tutorial's dimmer. On the Tutorial prefab, driven by
    /// TutorialView; AgentScripts/BuildTutorial.cs builds its pieces.
    /// </summary>
    public sealed class MatchPictogram : MonoBehaviour
    {
        [Header("Pieces")]
        [Tooltip("Each card's colour: a little card (its frame), whose portrait window (Colour A, B) takes the card's colour.")]
        [SerializeField] private SpriteRenderer colourFrameA;
        [SerializeField] private SpriteRenderer colourA;
        [SerializeField] private SpriteRenderer colourSign;
        [SerializeField] private SpriteRenderer colourFrameB;
        [SerializeField] private SpriteRenderer colourB;
        [SerializeField] private SpriteRenderer colourMark;
        [Tooltip("Up to three shapes for each card.")]
        [SerializeField] private SpriteRenderer[] shapesA = new SpriteRenderer[3];
        [SerializeField] private SpriteRenderer shapeSign;
        [SerializeField] private SpriteRenderer[] shapesB = new SpriteRenderer[3];
        [SerializeField] private SpriteRenderer shapeMark;
        [SerializeField] private SpriteRenderer arrow;
        [SerializeField] private SpriteRenderer outcome;
        [Tooltip("Beside a bad match's red cross: a broken patience bar, the seconds it costs.")]
        [SerializeField] private SpriteRenderer badPiece;
        [Tooltip("The ▼ marks beside a patience bar: one for each level it has dropped.")]
        [SerializeField] private SpriteRenderer[] chevrons = new SpriteRenderer[2];

        [Header("Glyphs")]
        [SerializeField] private Sprite equalsSprite;
        [SerializeField] private Sprite notEqualSprite;
        [Tooltip("≈: the cards share some shapes, not all.")]
        [SerializeField] private Sprite almostEqualSprite;
        [SerializeField] private Sprite checkSprite;
        [SerializeField] private Sprite crossMarkSprite;

        [Header("Outcomes")]
        [SerializeField] private Sprite starGain;
        [SerializeField] private Sprite moneyGain;
        [SerializeField] private Sprite badCross;
        [SerializeField] private Color badCrossColour = new Color(0.95f, 0.35f, 0.35f);
        [SerializeField] private Sprite brokenBar;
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
        [Tooltip("The little card's frame, like a card's.")]
        [SerializeField] private Color frameColour = Color.white;
        [Tooltip("≈ and its ✓: some shapes in common, which is money but not a star.")]
        [SerializeField] private Color someColour = new Color32(0xFF, 0x9D, 0x00, 255);

        [Header("Layout (shares of the screen's height)")]
        [Tooltip("Height of a shape row's shapes, and a sign.")]
        [SerializeField] private float chipSize = 0.075f;
        [Tooltip("The little card is this much taller than the chip size.")]
        [SerializeField] private float swatchScale = 1.15f;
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
            alpha = 1f;
            foreach (var renderer in GetComponentsInChildren<SpriteRenderer>(true))
                renderer.enabled = false;
        }

        /// <summary>
        /// Lays the equation out under the cards on show and starts it (Animate(0)): why matching a
        /// card with traits a to one with traits b comes out as it does. leftX and rightX are the
        /// middles of the two cards, bottom the world height of their lower edge, unit the screen's
        /// height in world units. b is null for a walk-out, which shows only the arrow, at leftX, and
        /// where the star lands. keepColourRow shows the colour row and the arrow as already there and
        /// builds only the shapes and the outcome: the same pair again, with other shapes.
        /// </summary>
        public void Show(TutorialMoment moment, IReadOnlyList<Trait> a, IReadOnlyList<Trait> b, float leftX, float rightX, float bottom, float unit,
            BoardConfig config, float timeScale = 1f, bool keepColourRow = false)
        {
            Hide();
            this.config = config;
            speed = Mathf.Max(timeScale, 0.01f);
            alpha = 1f;
            float middle = (leftX + rightX) * 0.5f;
            float y = bottom - (topGap + chipSize * 0.5f) * unit;
            float at = firstRowAt;
            float shown = -10f;

            if (b != null)
            {
                // Colour: a little card under each card, its window in that card's colour.
                var colourOfA = a[0].Color;
                var colourOfB = b[0].Color;
                bool sameColour = colourOfA == colourOfB;
                float colourAt = keepColourRow ? shown : at;
                float swatch = chipSize * swatchScale * unit;
                Add(colourFrameA, frameColour, new Vector3(leftX, y), swatch, colourAt, sameColour, dim: !sameColour);
                Add(colourA, config.traitColors[(int)colourOfA], new Vector3(leftX, y), swatch, colourAt, sameColour, dim: !sameColour);
                Add(colourFrameB, frameColour, new Vector3(rightX, y), swatch, colourAt, sameColour, dim: !sameColour);
                Add(colourB, config.traitColors[(int)colourOfB], new Vector3(rightX, y), swatch, colourAt, sameColour, dim: !sameColour);
                AddSign(colourSign, colourMark, sameColour ? Overlap.All : Overlap.None, new Vector3(middle, y), new Vector3(rightX + markOffset * unit, y), unit, colourAt);
                if (!keepColourRow) at += rowSeconds;
                y -= rowSpacing * unit;

                // Shapes: plain, the shared ones lit.
                var shapes = ShapeOverlap(a, b);
                AddShapes(shapesA, a, b, leftX, y, unit, at);
                AddShapes(shapesB, b, a, rightX, y, unit, at);
                AddSign(shapeSign, shapeMark, shapes, new Vector3(middle, y), new Vector3(rightX + markOffset * unit, y), unit, at);
                y -= (chipSize * 0.5f + 0.02f + arrowSize * 0.5f) * unit;
                at += arrowAfterRow;
            }
            else
            {
                middle = leftX;
                y = bottom - (topGap + arrowSize * 0.5f) * unit;
            }

            Add(arrow, litColour, new Vector3(middle, y), arrowSize * unit, keepColourRow ? shown : at, pulses: false, dim: false);
            at += outcomeAfterArrow;
            y -= (arrowSize * 0.5f + 0.015f + outcomeSize * 0.5f) * unit;

            var result = b != null ? MatchRules.Classify(a, b) : (MatchResult?)null;
            var sprite = result switch
            {
                MatchResult.Perfect => starGain,
                MatchResult.Partial => moneyGain,
                MatchResult.Bad => badCross,
                _ => starLoss,
            };
            outcome.sprite = sprite;
            var colour = result == MatchResult.Bad ? badCrossColour : Color.white;
            OutcomeHome = new Vector3(middle, y, transform.position.z);
            OutcomeScale = Fit(sprite, outcomeSize * unit);
            if (moment == TutorialMoment.WalkOut)
            {
                // The star flies down from the HUD instead (TutorialView); it lands about now.
                RowsDoneAt = at / speed + 0.8f;
                outcome.color = colour;
                return;
            }
            if (result == MatchResult.Bad && badPiece != null)
            {
                // The cross and, beside it, the broken bar: no match, and seconds lost.
                badPiece.sprite = brokenBar;
                float half = outcomeSize * 0.55f * unit;
                OutcomeHome += Vector3.left * half;
                Add(badPiece, colour, new Vector3(middle + half, y), outcomeSize * 1.1f * unit, at + popSeconds * 0.8f, pulses: false, dim: false);
            }
            Add(outcome, colour, OutcomeHome, outcomeSize * unit, at, pulses: false, dim: false);
            RowsDoneAt = (at + popSeconds * (result == MatchResult.Bad ? 1.8f : 1f)) / speed;
            Animate(0f);
        }

        private enum Overlap { None, Some, All }

        /// <summary>The very same shapes, some in common, or none.</summary>
        private static Overlap ShapeOverlap(IReadOnlyList<Trait> a, IReadOnlyList<Trait> b)
        {
            bool any = false, aInB = true, bInA = true;
            foreach (var x in a)
            {
                bool found = HasShape(b, x.Shape);
                any |= found;
                aInB &= found;
            }
            foreach (var y in b)
                bInA &= HasShape(a, y.Shape);
            return aInB && bInA ? Overlap.All : any ? Overlap.Some : Overlap.None;
        }

        private static bool HasShape(IReadOnlyList<Trait> traits, Shape shape)
        {
            foreach (var trait in traits)
                if (trait.Shape == shape) return true;
            return false;
        }

        private void AddSign(SpriteRenderer sign, SpriteRenderer mark, Overlap overlap, Vector3 at, Vector3 markAt, float unit, float time)
        {
            sign.sprite = overlap switch { Overlap.All => equalsSprite, Overlap.Some => almostEqualSprite, _ => notEqualSprite };
            var signColour = overlap switch { Overlap.All => litColour, Overlap.Some => someColour, _ => greyColour };
            Add(sign, signColour, at, chipSize * 0.8f * unit, time + popSeconds, overlap != Overlap.None, dim: false);
            mark.sprite = overlap == Overlap.None ? crossMarkSprite : checkSprite;
            var markColour = overlap switch { Overlap.All => checkColour, Overlap.Some => someColour, _ => crossMarkColour };
            Add(mark, markColour, markAt, markSize * unit, time + popSeconds * 1.8f, pulses: false, dim: false);
        }

        /// <summary>The card's shapes in a row centred on x: lit where the other card has the same shape, grey where not.</summary>
        private void AddShapes(SpriteRenderer[] slots, IReadOnlyList<Trait> traits, IReadOnlyList<Trait> other, float x, float y, float unit, float time)
        {
            int count = Mathf.Min(traits.Count, slots.Length);
            float height = chipSize * (count == 1 ? 0.9f : 0.7f) * unit;
            var widths = new float[count];
            float total = 0f;
            for (int i = 0; i < count; i++)
            {
                slots[i].sprite = ShapeSprite(traits[i]);
                var size = slots[i].sprite != null ? slots[i].sprite.bounds.size : Vector3.one;
                widths[i] = height * size.x / size.y;
                total += widths[i] + (i > 0 ? shapeGap * unit : 0f);
            }
            float left = x - total * 0.5f;
            for (int i = 0; i < count; i++)
            {
                bool shared = HasShape(other, traits[i].Shape);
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

        /// <summary>How many ▼ marks there are to show at once.</summary>
        public int ChevronCount => chevrons.Length;

        /// <summary>A ▼ beside a card's bar, in the bar's colour: popped in by t (0 to 1) at this world position and height; 0 hides it.</summary>
        public void ShowChevron(int index, Vector3 position, float height, float t, Color colour)
        {
            if (index < 0 || index >= chevrons.Length || chevrons[index] == null) return;
            var chevron = chevrons[index];
            chevron.enabled = t > 0f;
            if (t <= 0f) return;
            chevron.transform.position = new Vector3(position.x, position.y, transform.position.z);
            chevron.transform.localScale = Fit(chevron.sprite, height) * (t < 1f ? Pop(t) : 1f);
            colour.a *= alpha;
            chevron.color = colour;
        }

        /// <summary>Grows past full size and settles: 0 → 1.2 → 1.</summary>
        private static float Pop(float t) =>
            t < 0.6f ? Mathf.Lerp(0f, 1.2f, Ease.OutQuad(t / 0.6f)) : Mathf.Lerp(1.2f, 1f, Ease.InOutSine((t - 0.6f) / 0.4f));
    }
}
