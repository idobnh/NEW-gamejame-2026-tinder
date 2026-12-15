using UnityEngine;
using UnityEngine.InputSystem;

namespace Jam.View
{
    /// <summary>
    /// Marks the topmost card under the mouse as hovered, while nothing is being dragged.
    /// On the Board, next to the BoardView and CardDragger.
    /// </summary>
    [RequireComponent(typeof(BoardView), typeof(CardDragger))]
    public sealed class CardHover : MonoBehaviour
    {
        private BoardView board;
        private CardDragger dragger;
        private Camera boardCamera;
        private CardView hovered;

        /// <summary>The card under the mouse that a click would pick up, or null.</summary>
        public CardView Hovered => hovered;

        private void Awake()
        {
            board = GetComponent<BoardView>();
            dragger = GetComponent<CardDragger>();
            boardCamera = Camera.main;
        }

        private void Update()
        {
            var mouse = Mouse.current;
            CardView next = null;
            if (mouse != null && board.State != null && board.State.CanInteract && !dragger.IsDragging)
            {
                Vector3 screen = mouse.position.ReadValue();
                screen.z = boardCamera.WorldToScreenPoint(transform.position).z;
                next = TopmostAt(boardCamera.ScreenToWorldPoint(screen));
            }

            if (next == hovered) return;
            if (hovered != null) hovered.SetHovered(false);
            hovered = next;
            if (hovered != null) hovered.SetHovered(true);
        }

        private CardView TopmostAt(Vector2 pointer)
        {
            CardView top = null;
            foreach (var card in board.Cards)
            {
                if (card.IsLocked || !card.Hitbox.OverlapPoint(pointer)) continue;
                if (top == null || card.transform.GetSiblingIndex() > top.transform.GetSiblingIndex()) top = card;
            }
            return top;
        }

        private void OnDisable()
        {
            if (hovered != null) hovered.SetHovered(false);
            hovered = null;
        }
    }
}
