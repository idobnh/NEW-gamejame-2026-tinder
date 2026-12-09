using UnityEngine;

namespace Jam.View
{
    /// <summary>
    /// The board rectangle, centred on the Board object. Everything that keeps cards on the board
    /// asks this for the current size. The board grows when it gets crowded, until trait icons
    /// would get too small to read; the background and the camera ease toward the new size.
    /// </summary>
    [RequireComponent(typeof(BoardView), typeof(CardDragger))]
    public sealed class BoardBounds : MonoBehaviour
    {
        [Tooltip("The table drawn under the cards. Use Sliced draw mode so its corners keep their shape.")]
        [SerializeField] private SpriteRenderer background;
        [Tooltip("How far the background reaches past the board on each side, in world units.")]
        [SerializeField] private float backgroundMargin = 0.35f;

        private BoardView board;
        private CardDragger dragger;
        private Vector2 easeFrom;
        private float easeTime;

        /// <summary>The size cards are kept inside. Jumps when the board grows.</summary>
        public Vector2 Size { get; private set; }

        /// <summary>The size shown on screen, easing toward Size after the board grows.</summary>
        public Vector2 DisplayedSize { get; private set; }

        /// <summary>Cards' area over the board's area.</summary>
        public float Occupancy => board.Cards.Count * Config.cardSize.x * Config.cardSize.y / (Size.x * Size.y);

        /// <summary>Whether one more growth step would keep trait icons readable.</summary>
        public bool CanGrow => Config.TraitIconPixels(NextSize) >= Config.minTraitIconPixels;

        private Vector2 NextSize => Size * Mathf.Sqrt(Config.boardGrowAreaFactor);
        private BoardConfig Config => (board != null ? board : board = GetComponent<BoardView>()).Config;

        private void Awake()
        {
            dragger = GetComponent<CardDragger>();
            if (Size == Vector2.zero) ResetSize();
        }

        /// <summary>Back to the starting size, straight away, for a new run.</summary>
        public void ResetSize()
        {
            Size = DisplayedSize = easeFrom = Config.boardStartSize;
            easeTime = float.PositiveInfinity;
            SetBackgroundSize(Size);
        }

        private void Update()
        {
            // Growth that comes due mid-drag waits for the drop.
            if (!dragger.IsDragging && Occupancy > Config.boardGrowAtOccupancy && CanGrow)
            {
                easeFrom = DisplayedSize;
                easeTime = 0f;
                Size = NextSize;
                GameAudio.Play(SoundEvent.BoardGrew);
            }

            if (DisplayedSize == Size) return;
            easeTime += Time.deltaTime;
            float t = Config.cameraEaseSeconds > 0f ? Mathf.Clamp01(easeTime / Config.cameraEaseSeconds) : 1f;
            DisplayedSize = Vector2.Lerp(easeFrom, Size, Mathf.SmoothStep(0f, 1f, t));
            SetBackgroundSize(DisplayedSize);
        }

        /// <summary>The nearest local position that keeps a card of this scale fully on the board.</summary>
        public Vector3 Clamp(Vector3 local, float cardScale = 1f)
        {
            var extent = CardExtent(cardScale);
            return new Vector3(Mathf.Clamp(local.x, -extent.x, extent.x), Mathf.Clamp(local.y, -extent.y, extent.y), local.z);
        }

        /// <summary>How far a card's centre can be from the board's centre on each axis.</summary>
        public Vector2 CardExtent(float cardScale = 1f) =>
            Vector2.Max(Vector2.zero, (Size - Config.cardSize * cardScale) * 0.5f);

        private void SetBackgroundSize(Vector2 boardSize)
        {
            if (background == null) return;
            var size = boardSize + Vector2.one * (2f * backgroundMargin);
            if (background.drawMode != SpriteDrawMode.Simple)
            {
                background.size = size;
                return;
            }

            var spriteSize = background.sprite != null ? (Vector2)background.sprite.bounds.size : Vector2.one;
            background.transform.localScale = new Vector3(size.x / spriteSize.x, size.y / spriteSize.y, 1f);
        }
    }
}
