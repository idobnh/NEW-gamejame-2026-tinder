using UnityEngine;

namespace Jam.View
{
    /// <summary>
    /// The board rectangle, centred on the Board object. Everything that keeps cards on the board
    /// asks this for the current size. The board grows a step when it gets crowded, until trait
    /// icons would get too small to read, and shrinks a step, never below its starting size, once it
    /// has stayed sparse for a while. The table, the camera and the space cards may use all ease
    /// toward the new size together, so a card is never off the visible table.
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
        private int step;
        private Vector2 easeFrom;
        private float easeTime;
        private float sparseSeconds;

        /// <summary>The size the board is heading for. Jumps a step at a time.</summary>
        public Vector2 TargetSize => SizeAt(step);

        /// <summary>The size on screen and the space cards are kept inside, easing toward TargetSize.</summary>
        public Vector2 Size { get; private set; }

        /// <summary>Growth steps taken from the starting size.</summary>
        public int Step => step;

        /// <summary>Cards' area over the target size's area.</summary>
        public float Occupancy => OccupancyAt(TargetSize);

        /// <summary>Whether one more growth step would keep trait icons readable.</summary>
        public bool CanGrow => Config.TraitIconPixels(SizeAt(step + 1)) >= Config.minTraitIconPixels;

        /// <summary>Whether the board is sparse enough to shrink a step without setting off a growth.</summary>
        public bool WantsToShrink =>
            step > 0
            && Occupancy < Config.boardShrinkAtOccupancy
            && OccupancyAt(SizeAt(step - 1)) <= Config.boardGrowAtOccupancy;

        private BoardConfig Config => (board != null ? board : board = GetComponent<BoardView>()).Config;

        private void Awake()
        {
            dragger = GetComponent<CardDragger>();
            if (Size == Vector2.zero) ResetSize();
        }

        /// <summary>Back to the starting size, straight away, for a new run.</summary>
        public void ResetSize()
        {
            step = 0;
            sparseSeconds = 0f;
            Size = easeFrom = TargetSize;
            easeTime = float.PositiveInfinity;
            SetBackgroundSize(Size);
        }

        private void Update()
        {
            // A change that comes due mid-drag waits for the drop.
            if (!dragger.IsDragging)
            {
                if (Occupancy > Config.boardGrowAtOccupancy && CanGrow)
                {
                    ChangeStep(+1);
                    GameAudio.Play(SoundEvent.BoardGrew);
                }
                else if (WantsToShrink)
                {
                    sparseSeconds += Time.deltaTime;
                    if (sparseSeconds >= Config.boardShrinkDelaySeconds)
                    {
                        ChangeStep(-1);
                        GameAudio.Play(SoundEvent.BoardShrank);
                    }
                }
                else
                {
                    sparseSeconds = 0f;
                }
            }

            if (Size == TargetSize) return;
            var previous = Size;
            easeTime += Time.deltaTime;
            float t = Config.cameraEaseSeconds > 0f ? Mathf.Clamp01(easeTime / Config.cameraEaseSeconds) : 1f;
            Size = Vector2.Lerp(easeFrom, TargetSize, Mathf.SmoothStep(0f, 1f, t));
            SetBackgroundSize(Size);

            // The table closing in herds the cards with it. Card separation does the same each frame,
            // but pauses during a drag.
            if (Size.x < previous.x || Size.y < previous.y)
            {
                foreach (var card in board.Cards)
                {
                    if (card == dragger.DraggedCard) continue;
                    card.transform.localPosition = Clamp(card.transform.localPosition, card.transform.localScale.x);
                }
            }
        }

        private void ChangeStep(int change)
        {
            step += change;
            sparseSeconds = 0f;
            easeFrom = Size;
            easeTime = 0f;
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

        private Vector2 SizeAt(int growthSteps) =>
            Config.boardStartSize * Mathf.Pow(Config.boardGrowAreaFactor, growthSteps * 0.5f);

        private float OccupancyAt(Vector2 size)
        {
            var cardSize = Config.cardSize;
            return board.Cards.Count * cardSize.x * cardSize.y / (size.x * size.y);
        }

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
