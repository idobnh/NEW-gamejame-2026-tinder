using Jam.Core;
using UnityEngine;

namespace Jam.View
{
    [CreateAssetMenu(menuName = "Jam/Board Config")]
    public sealed class BoardConfig : ScriptableObject
    {
        [Header("Cards")]
        public Vector2 cardSize = new Vector2(1.5f, 2f);
        [Tooltip("Trait colours in First, Second, Third order. Checked with colour-blindness simulation: keep " +
                 "the three apart in lightness as well as hue, or blue and purple merge for red-green colour blindness.")]
        public Color[] traitColors =
        {
            new Color32(59, 130, 246, 255),
            new Color32(245, 158, 11, 255),
            new Color32(196, 181, 253, 255)
        };

        [Tooltip("Trait icon sprites in Circle, Square, Triangle order. Jam > Generate Shape Sprites draws " +
                 "the defaults into Assets/Art/Generated; replace those PNGs or these sprites to restyle every card.")]
        public Sprite[] traitSprites = new Sprite[3];

        [Tooltip("Match preview colours in Perfect, Partial, Bad order. Teal rather than pure green, so " +
                 "perfect and partial stay apart for red-green colour blindness.")]
        public Color[] previewColors =
        {
            new Color32(45, 212, 191, 255),
            new Color32(250, 204, 21, 255),
            new Color32(239, 68, 68, 255)
        };

        [Header("Patience as a fraction of starting patience")]
        [Range(0, 1)] public float patienceYellowBelow = 0.5f;
        [Range(0, 1)] public float patienceRedBelow = 0.25f;
        [Range(0, 1)] public float warningFlashBelow = 0.2f;

        [Header("Card separation after release")]
        [Min(0)] public float separationPadding = 0.1f;
        [Min(0)] public float separationSpeed = 6f;

        [Header("Board and camera")]
        public Vector2 boardStartSize = new Vector2(10f, 5.625f);
        [Tooltip("The board grows one step once cards cover more than this share of it.")]
        [Range(0, 1)] public float boardGrowAtOccupancy = 0.65f;
        [Tooltip("Each growth step multiplies the board's area by this; each shrink step divides by it.")]
        [Min(1)] public float boardGrowAreaFactor = 1.25f;
        [Tooltip("The board shrinks one step, never below boardStartSize, once cards have covered less than this " +
                 "share of it for boardShrinkDelaySeconds. Keep it below boardGrowAtOccupancy / boardGrowAreaFactor, or " +
                 "a shrink would set off a growth; the board skips any shrink that would.")]
        [Range(0, 1)] public float boardShrinkAtOccupancy = 0.3f;
        [Tooltip("How long the board must stay that empty before it shrinks, so a burst of matches doesn't shrink it.")]
        [Min(0)] public float boardShrinkDelaySeconds = 4f;
        [Tooltip("How long the table and the camera take to reach a new board size.")]
        [Min(0)] public float cameraEaseSeconds = 1.5f;
        [Min(1)] public int minTraitIconPixels = 28;
        [Tooltip("World size of the smallest trait icon on a card (the Card prefab's icon size with 2 or 3 " +
                 "traits). Keep it in step with the prefab: the board stops growing before this gets too small.")]
        [Min(0.01f)] public float smallestTraitIconSize = 0.35f;
        [Tooltip("The board's size limit is worked out for this screen, so gameplay doesn't change with the window.")]
        public Vector2 referenceResolution = new Vector2(1920, 1080);
        [Tooltip("Space the camera shows around the board, in world units.")]
        [Min(0)] public float cameraMargin = 0.4f;
        [Tooltip("Share of the screen height kept free at the top for the HUD bar.")]
        [Range(0, 0.5f)] public float hudTopFraction = 0.1f;

        public Sprite TraitSprite(Shape shape) => traitSprites[(int)shape];

        /// <summary>The orthographic size that fits a board of this size, plus the margin, below the HUD.</summary>
        public float OrthoSizeToFit(Vector2 boardSize, float aspect)
        {
            var shown = boardSize + Vector2.one * (2f * cameraMargin);
            float height = Mathf.Max(shown.y / (1f - hudTopFraction), shown.x / Mathf.Max(aspect, 0.01f));
            return height * 0.5f;
        }

        /// <summary>How tall the smallest trait icon is, in pixels, on the reference screen.</summary>
        public float TraitIconPixels(Vector2 boardSize)
        {
            float ortho = OrthoSizeToFit(boardSize, referenceResolution.x / referenceResolution.y);
            return smallestTraitIconSize * referenceResolution.y / (2f * ortho);
        }
    }
}
