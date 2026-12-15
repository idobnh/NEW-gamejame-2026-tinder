using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;

namespace Jam.View
{
    [RequireComponent(typeof(BoardView), typeof(BoardBounds))]
    public sealed class CardDragger : MonoBehaviour
    {
        public CardView DraggedCard { get; private set; }
        public bool IsDragging => DraggedCard != null && DraggedCard.isActiveAndEnabled;

        /// <summary>A click on the board where there is no card, at this world point.</summary>
        public event System.Action<Vector3> EmptyBoardTapped;

        private BoardView board;
        private BoardBounds bounds;
        private Camera boardCamera;
        private CardView target;
        private Vector3 grabOffset;

        private void Awake()
        {
            board = GetComponent<BoardView>();
            bounds = GetComponent<BoardBounds>();
            boardCamera = Camera.main;
        }

        private void Update()
        {
            var mouse = Mouse.current;
            if (mouse == null || board.State == null || !board.State.CanInteract)
            {
                EndDrag();
                return;
            }

            if (!IsDragging && (DraggedCard != null || target != null)) EndDrag();
            if (!IsDragging && !mouse.leftButton.wasPressedThisFrame) return;

            Vector3 screen = mouse.position.ReadValue();
            screen.z = boardCamera.WorldToScreenPoint(transform.position).z;
            Vector3 pointer = boardCamera.ScreenToWorldPoint(screen);
            Physics2D.SyncTransforms();

            if (!IsDragging)
            {
                DraggedCard = Pick(pointer);
                if (DraggedCard == null)
                {
                    if (IsEmptyBoardPoint(pointer))
                    {
                        GameAudio.Play(SoundEvent.BoardClick);
                        EmptyBoardTapped?.Invoke(pointer);
                    }
                    return;
                }
                grabOffset = DraggedCard.transform.position - pointer;
                DraggedCard.SetLifted(true);
                GameAudio.Play(SoundEvent.CardPickup);
            }

            var local = transform.InverseTransformPoint(pointer + grabOffset);
            DraggedCard.transform.localPosition = bounds.Clamp(new Vector3(local.x, local.y), DraggedCard.transform.localScale.x);
            Physics2D.SyncTransforms();
            var next = Pick(pointer);
            if (target != next && target != null) target.HideTarget();
            target = next;
            // One colour whatever the outcome: the player reads the traits, not a hint.
            if (target != null) target.ShowTarget();

            // A release can be missed (for example when focus changes), so a button that is up also drops.
            if (mouse.leftButton.wasReleasedThisFrame || !mouse.leftButton.isPressed)
            {
                var source = DraggedCard.User;
                var partner = target != null ? target.User : null;
                EndDrag();
                if (partner != null) board.State.TryMatch(source, partner);
            }
        }

        private bool IsEmptyBoardPoint(Vector3 pointer)
        {
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return false;
            var local = transform.InverseTransformPoint(pointer);
            var half = bounds.Size * 0.5f;
            if (Mathf.Abs(local.x) > half.x || Mathf.Abs(local.y) > half.y) return false;
            foreach (var card in board.Cards)
                if (card.Hitbox.OverlapPoint(pointer)) return false;
            return true;
        }

        private CardView Pick(Vector2 pointer)
        {
            CardView best = null;
            float bestArea = 0f;
            foreach (var card in board.Cards)
            {
                if (card == DraggedCard) continue;
                // Chatting after a partial match: can't be picked up or matched until the chat ends.
                if (card.IsLocked) continue;
                float area;
                if (card.Hitbox.OverlapPoint(pointer)) area = float.PositiveInfinity;
                else if (IsDragging)
                {
                    var a = DraggedCard.Hitbox.bounds;
                    var b = card.Hitbox.bounds;
                    var overlap = Vector3.Min(a.max, b.max) - Vector3.Max(a.min, b.min);
                    area = Mathf.Max(0, overlap.x) * Mathf.Max(0, overlap.y);
                }
                else continue;
                if (area <= 0 || area < bestArea) continue;
                if (area == bestArea && card.transform.GetSiblingIndex() < best.transform.GetSiblingIndex()) continue;
                best = card;
                bestArea = area;
            }
            return best;
        }

        private void EndDrag()
        {
            if (target != null) target.HideTarget();
            if (IsDragging) DraggedCard.SetLifted(false);
            target = null;
            DraggedCard = null;
        }

        private void OnDisable() => EndDrag();

        private void OnApplicationFocus(bool focused)
        {
            if (!focused) EndDrag();
        }
    }
}
