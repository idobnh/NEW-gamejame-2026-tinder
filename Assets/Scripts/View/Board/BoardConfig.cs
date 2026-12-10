using System;
using Jam.Core;
using UnityEngine;
using UnityEngine.Serialization;

namespace Jam.View
{
    [CreateAssetMenu(menuName = "Jam/Board Config")]
    public sealed class BoardConfig : ScriptableObject
    {
        /// <summary>The artists' icons for one shape, one per colour.</summary>
        [Serializable]
        public sealed class TraitIconRow
        {
            [HideInInspector] public string name;
            [Tooltip("In First, Second, Third colour order.")]
            public Sprite[] byColor = new Sprite[3];
        }

        [Header("Cards")]
        [Tooltip("The card with its patience bar below it (931 x 1241 px of the artists' card at 653 px per unit). " +
                 "The Card prefab's artwork is laid out for this size.")]
        public Vector2 cardSize = new Vector2(1.4257f, 1.9005f);

        [Tooltip("Optional finished icons: a row per shape and a sprite per colour. Empty (the current art), every " +
                 "card uses the white shape sprites below, tinted with its colour.")]
        public TraitIconRow[] traitIcons = new TraitIconRow[3];

        [Tooltip("The card colours, in First, Second, Third order (blue, yellow, pink, from the artists' palette): " +
                 "each card has one, filling its portrait window and tinting its shapes.")]
        public Color[] traitColors =
        {
            new Color32(0x5C, 0xC9, 0xFF, 255),
            new Color32(0xFC, 0xCE, 0x08, 255),
            new Color32(0xFF, 0x49, 0xA9, 255)
        };

        [Tooltip("White shape sprites in Circle, Square, Triangle order (the artists' circle, rectangle and " +
                 "diamond, Assets/Art/Cards/Traits), tinted with the card's colour.")]
        public Sprite[] traitSprites = new Sprite[3];

        [Tooltip("Below this share of its patience a card tilts back and forth and the about-to-leave sound plays.")]
        [FormerlySerializedAs("warningFlashBelow")]
        [Range(0, 1)] public float warningBelow = 0.2f;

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
