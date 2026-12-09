using System;
using Jam.Core;
using UnityEngine;
using UnityEngine.Serialization;

namespace Jam.View
{
    [CreateAssetMenu(menuName = "Jam/Board Config")]
    public sealed class BoardConfig : ScriptableObject
    {
        [Header("Effect artwork")]
        public Sprite reputationStar;
        public Sprite[] dollarIcons = new Sprite[3];
        public Texture2D textingHeartFull;
        public Texture2D textingHeartEmpty;
        public Texture2D textingBubbleLeft;
        public Texture2D textingBubbleRight;
        /// <summary>The artists' icons for one shape, one per colour.</summary>
        [Serializable]
        public sealed class TraitIconRow
        {
            [HideInInspector] public string name;
            [Tooltip("In First, Second, Third colour order.")]
            public Sprite[] byColor = new Sprite[3];
        }

        [Header("Cards")]
        [Tooltip("Matches the card frame art (931 x 1306 px). The Card prefab's artwork is laid out for this size.")]
        public Vector2 cardSize = new Vector2(1.4257f, 2f);

        [Tooltip("The artists' trait icons: a row per shape (Circle = ball, Square = cocktail, Triangle = diamond) " +
                 "and a sprite per colour (First = blue, Second = green, Third = pink). Drop a new sprite here to " +
                 "restyle every card. An empty entry falls back to the shape sprite below, tinted with the colour.")]
        public TraitIconRow[] traitIcons = new TraitIconRow[3];

        [Tooltip("Fallback tints in First, Second, Third order, for trait icons that have no sprite above. " +
                 "Taken from the artists' icons.")]
        public Color[] traitColors =
        {
            new Color32(29, 92, 160, 255),
            new Color32(39, 93, 71, 255),
            new Color32(232, 101, 167, 255)
        };

        [Tooltip("Fallback shape sprites in Circle, Square, Triangle order, tinted with the colours above. " +
                 "Jam > Generate Shape Sprites draws them into Assets/Art/Generated.")]
        public Sprite[] traitSprites = new Sprite[3];

        [Tooltip("Below this share of its patience a card tilts back and forth and the about-to-leave sound plays.")]
        [FormerlySerializedAs("warningFlashBelow")]
        [Range(0, 1)] public float warningBelow = 0.2f;

        [Header("Card separation after release")]
        [Tooltip("How long a partially matched pair exchanges messages before separating.")]
        [Min(0)] public float textingSeconds = 5f;
        [Tooltip("Random delay between emoji messages, in seconds.")]
        public Vector2 textingMessageInterval = new Vector2(1.6f, 2f);
        [Min(0.1f)] public float textingMessageLifetime = 1f;
        [Min(0)] public float textingDepartureDistance = 1f;
        [Min(0)] public float textingDepartureHeight = 0.35f;
        [Min(0.05f)] public float textingDepartureSeconds = 0.28f;
        public Texture2D[] textingEmojis;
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
        [Tooltip("World height of the smallest trait icon on a card (the Card prefab's Trait Height, with 2 or 3 " +
                 "traits). Keep it in step with the prefab: the board stops growing before this gets too small.")]
        [Min(0.01f)] public float smallestTraitIconSize = 0.309f;
        [Tooltip("The board's size limit is worked out for this screen, so gameplay doesn't change with the window.")]
        public Vector2 referenceResolution = new Vector2(1920, 1080);

        /// <summary>The artists' icon for this trait, or the tinted shape sprite when there is none.</summary>
        public Sprite TraitIcon(Trait trait, out Color tint)
        {
            int shape = (int)trait.Shape, color = (int)trait.Color;
            var row = traitIcons != null && shape < traitIcons.Length ? traitIcons[shape] : null;
            var icon = row?.byColor != null && color < row.byColor.Length ? row.byColor[color] : null;
            if (icon != null)
            {
                tint = Color.white;
                return icon;
            }

            tint = color < traitColors.Length ? traitColors[color] : Color.white;
            return shape < traitSprites.Length ? traitSprites[shape] : null;
        }

        /// <summary>The orthographic size that shows all of an area this size in a window of this shape.</summary>
        public static float OrthoSizeToFit(Vector2 shownSize, float aspect) =>
            Mathf.Max(shownSize.y, shownSize.x / Mathf.Max(aspect, 0.01f)) * 0.5f;

        /// <summary>How tall the smallest trait icon is, in pixels, on the reference screen, when the camera shows an area this size.</summary>
        public float TraitIconPixels(Vector2 shownSize)
        {
            float ortho = OrthoSizeToFit(shownSize, referenceResolution.x / referenceResolution.y);
            return smallestTraitIconSize * referenceResolution.y / (2f * ortho);
        }

        private void OnValidate()
        {
            var shapes = (Shape[])Enum.GetValues(typeof(Shape));
            if (traitIcons == null || traitIcons.Length != shapes.Length)
                Array.Resize(ref traitIcons, shapes.Length);
            for (int i = 0; i < shapes.Length; i++)
            {
                traitIcons[i] ??= new TraitIconRow();
                traitIcons[i].name = shapes[i].ToString();
                if (traitIcons[i].byColor == null || traitIcons[i].byColor.Length != 3)
                    Array.Resize(ref traitIcons[i].byColor, 3);
            }
        }
    }
}
