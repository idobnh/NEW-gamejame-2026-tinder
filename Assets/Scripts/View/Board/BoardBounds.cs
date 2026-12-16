using UnityEngine;
using UnityEngine.Serialization;

namespace Jam.View
{
    /// <summary>
    /// The board rectangle, centred on the Board object. Everything that keeps cards on the board
    /// asks this for the current size. The board grows a step when it gets crowded, until trait
    /// icons would get too small to read, and shrinks a step, never below its starting size, once it
    /// has stayed sparse for a while. The table, the camera and the space cards may use all ease
    /// toward the new size together, so a card is never off the visible table.
    /// The table art (table top, surround, the notches the HUD sits in) is one object scaled evenly
    /// to cover the board, so the artists' layout keeps its proportions at every board size.
    /// </summary>
    [RequireComponent(typeof(BoardView), typeof(CardDragger))]
    public sealed class BoardBounds : MonoBehaviour
    {
        [Header("Table")]
        [Tooltip("Parent of the table art. Scaled evenly so the table top covers the board plus Table Padding; " +
                 "everything under it scales along.")]
        [SerializeField] private Transform table;
        [Tooltip("The table top under the cards. Swap its sprite to restyle the table; the board keeps its size.")]
        [SerializeField] private SpriteRenderer tableTop;
        [Tooltip("Drawn around the table, at the same scale. The camera fits it to the window; set the camera's " +
                 "background to its colour so wider or taller windows blend in. Optional.")]
        [SerializeField] private SpriteRenderer surround;
        [Tooltip("Table showing past the board's edge on each side, as a share of the board's width and height.")]
        [SerializeField] private Vector2 tablePadding = new Vector2(0.035f, 0f);
        [Tooltip("Areas cards are pushed out of, such as the notches the HUD pills sit in: children of the table, " +
                 "positioned at the area's centre and scaled to its size. Shown as gizmos.")]
        [SerializeField] private Transform[] keepOut = System.Array.Empty<Transform>();
        [Tooltip("Where the reputation pill sits (the left of the top notch): a child of the table, scaled to the pill's width and height.")]
        [FormerlySerializedAs("topPillAnchor")]
        [SerializeField] private Transform starsPillAnchor;
        [Tooltip("Where the money pill sits (the right of the top notch): a child of the table, scaled to the pill's width and height.")]
        [FormerlySerializedAs("bottomPillAnchor")]
        [SerializeField] private Transform moneyPillAnchor;
        [Tooltip("Where the pause button sits (the notch in the table's top-left corner): a child of the table, scaled to the button's width.")]
        [SerializeField] private Transform pauseButtonAnchor;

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

        /// <summary>The board's size at the start of a run, before any growth.</summary>
        public Vector2 StartSize => SizeAt(0);
        /// <summary>Growth steps taken from the starting size.</summary>
        public int Step => step;

        /// <summary>Cards' area over the target size's area.</summary>
        public float Occupancy => OccupancyAt(TargetSize);

        /// <summary>Whether one more growth step would keep trait icons readable.</summary>
        public bool CanGrow => Config.TraitIconPixels(FramedSize(SizeAt(step + 1))) >= Config.minTraitIconPixels;

        public Transform StarsPillAnchor => starsPillAnchor;
        public Transform MoneyPillAnchor => moneyPillAnchor;
        public Transform PauseButtonAnchor => pauseButtonAnchor;

        /// <summary>The area the camera shows for a board this size: the surround, or the table without one.</summary>
        public Vector2 FramedSize(Vector2 boardSize)
        {
            var art = surround != null && surround.sprite != null ? surround : tableTop;
            if (art == null || art.sprite == null) return boardSize;
            return Vector2.Scale(LocalSize(art), Vector2.one * TableScale(boardSize));
        }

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
            SetTableSize(Size);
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
            SetTableSize(Size);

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

        /// <summary>
        /// The nearest local position that keeps a card of this scale fully on the board and out of the
        /// keep-out areas. A card under a keep-out area at the top is pushed down, at the bottom pushed up.
        /// </summary>
        public Vector3 Clamp(Vector3 local, float cardScale = 1f)
        {
            var extent = CardExtent(cardScale);
            float x = Mathf.Clamp(local.x, -extent.x, extent.x);
            float y = Mathf.Clamp(local.y, -extent.y, extent.y);

            var half = Config.cardSize * (cardScale * 0.5f);
            foreach (var area in keepOut)
            {
                if (area == null) continue;
                var rect = LocalRect(area);
                if (x + half.x <= rect.xMin || x - half.x >= rect.xMax || y + half.y <= rect.yMin || y - half.y >= rect.yMax)
                    continue;
                y = rect.center.y > 0f ? Mathf.Min(y, rect.yMin - half.y) : Mathf.Max(y, rect.yMax + half.y);
            }
            return new Vector3(x, y, local.z);
        }

        /// <summary>A keep-out area in the board's local space.</summary>
        private Rect LocalRect(Transform area)
        {
            var centre = (Vector2)transform.InverseTransformPoint(area.position);
            var size = (Vector2)transform.InverseTransformVector(area.lossyScale);
            size = new Vector2(Mathf.Abs(size.x), Mathf.Abs(size.y));
            return new Rect(centre - size * 0.5f, size);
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

        /// <summary>The even scale at which the table top covers a board this size plus the padding.</summary>
        private float TableScale(Vector2 boardSize)
        {
            if (tableTop == null || tableTop.sprite == null) return 1f;
            var needed = Vector2.Scale(boardSize, Vector2.one + 2f * tablePadding);
            var art = LocalSize(tableTop);
            return Mathf.Max(needed.x / art.x, needed.y / art.y);
        }

        /// <summary>A renderer's size in the table's space, before the table is scaled.</summary>
        private static Vector2 LocalSize(SpriteRenderer art)
        {
            var size = art.drawMode == SpriteDrawMode.Simple ? (Vector2)art.sprite.bounds.size : art.size;
            return Vector2.Scale(size, art.transform.localScale);
        }

        private void SetTableSize(Vector2 boardSize)
        {
            if (table == null) return;
            float scale = TableScale(boardSize);
            table.localScale = new Vector3(scale, scale, 1f);
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.cyan;
            Gizmos.matrix = transform.localToWorldMatrix;
            var size = Application.isPlaying ? Size : (board != null || TryGetComponent(out board)) && board.Config != null ? board.Config.boardStartSize : Vector2.zero;
            Gizmos.DrawWireCube(Vector3.zero, size);
            Gizmos.color = Color.red;
            Gizmos.matrix = Matrix4x4.identity;
            foreach (var area in keepOut)
                if (area != null) Gizmos.DrawWireCube(area.position, area.lossyScale);
            Gizmos.color = Color.green;
            foreach (var anchor in new[] { starsPillAnchor, moneyPillAnchor, pauseButtonAnchor })
                if (anchor != null) Gizmos.DrawWireCube(anchor.position, anchor.lossyScale);
        }
    }
}
