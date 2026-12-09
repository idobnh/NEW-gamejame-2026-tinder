using System;
using UnityEngine;

namespace Jam.View
{
    /// <summary>
    /// The board rectangle, centred on the Board object. Everything that keeps cards on the board
    /// asks this for the current size, and the background sprite is resized to match it.
    /// </summary>
    [RequireComponent(typeof(BoardView))]
    public sealed class BoardBounds : MonoBehaviour
    {
        [Tooltip("The table drawn under the cards. Use Sliced draw mode so its corners keep their shape.")]
        [SerializeField] private SpriteRenderer background;
        [Tooltip("How far the background reaches past the board on each side, in world units.")]
        [SerializeField] private float backgroundMargin = 0.35f;

        private BoardView board;

        public Vector2 Size { get; private set; }

        /// <summary>The board changed size. The flag is true when it should snap (a new run).</summary>
        public event Action<bool> Resized;

        private BoardConfig Config => (board != null ? board : board = GetComponent<BoardView>()).Config;

        private void Awake()
        {
            if (Size == Vector2.zero) ResetSize();
        }

        /// <summary>Back to the starting size, for a new run.</summary>
        public void ResetSize()
        {
            Size = Config.boardStartSize;
            SetBackgroundSize(Size);
            Resized?.Invoke(true);
        }

        internal void Grow(Vector2 size)
        {
            Size = size;
            Resized?.Invoke(false);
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

        /// <summary>Resizes the background to a board of this size, so it can follow an easing camera.</summary>
        internal void SetBackgroundSize(Vector2 boardSize)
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
