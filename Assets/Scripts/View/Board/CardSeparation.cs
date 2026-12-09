using System.Collections.Generic;
using Jam.Core;
using UnityEngine;

namespace Jam.View
{
    /// <summary>
    /// Spreads overlapping cards apart and keeps every card on the board. The whole board holds
    /// still while a card is dragged, so the highlighted target stays under the pointer.
    /// </summary>
    [RequireComponent(typeof(BoardView), typeof(BoardBounds), typeof(CardDragger))]
    public sealed class CardSeparation : MonoBehaviour
    {
        [Tooltip("How quickly an overlap closes, per second, before BoardConfig.separationSpeed caps it.")]
        [SerializeField] private float stiffness = 20f;
        [Tooltip("How long a partially matched pair takes to push clear of each other, in seconds.")]
        [SerializeField] private float pushApartSeconds = 0.3f;
        [Tooltip("Sideways lean, as a fraction of the distance, for two cards almost exactly in line. " +
                 "Without it, cards lined up against an edge push straight into each other and stay stuck.")]
        [Range(0f, 1f)]
        [SerializeField] private float alignedLean = 0.3f;

        private struct Nudge
        {
            public CardView Card;
            public Vector3 Velocity;
            public float TimeLeft;
        }

        private BoardView board;
        private BoardBounds bounds;
        private CardDragger dragger;
        private readonly List<CardView> cards = new();
        private readonly List<Nudge> nudges = new();

        private Vector2 PaddedCardSize => board.Config.cardSize + Vector2.one * board.Config.separationPadding;

        private void Awake()
        {
            board = GetComponent<BoardView>();
            bounds = GetComponent<BoardBounds>();
            dragger = GetComponent<CardDragger>();
        }

        private void OnEnable() => board.CardsMatched += OnMatched;
        private void OnDisable() => board.CardsMatched -= OnMatched;

        private void OnMatched(MatchOutcome outcome, CardView a, CardView b)
        {
            // The conversation releases the pair after its message timer.
        }

        internal void FinishConversation(CardView a, CardView b) => PushApart(a, b);

        private void Update()
        {
            if (board.State == null || board.State.ShowingCupid) return;
            ApplyNudges(Time.deltaTime);
            if (dragger.IsDragging) return;

            cards.Clear();
            cards.AddRange(board.Cards);
            var size = PaddedCardSize;
            float maxStep = board.Config.separationSpeed * Time.deltaTime;

            for (int i = 0; i < cards.Count; i++)
            {
                for (int j = i + 1; j < cards.Count; j++)
                {
                    if (cards[i].IsTexting && cards[j].IsTexting) continue;
                    var a = cards[i].transform;
                    var b = cards[j].transform;
                    Vector2 delta = b.localPosition - a.localPosition;
                    float overlap = Mathf.Min(size.x - Mathf.Abs(delta.x), size.y - Mathf.Abs(delta.y));
                    if (overlap <= 0f) continue;

                    var direction = Direction(delta, cards[i], cards[j]);
                    // Never more than the overlap in one frame, so a slow frame can't overshoot.
                    float step = Mathf.Min(overlap * Mathf.Min(stiffness * Time.deltaTime, 1f), maxStep) * 0.5f;
                    if (cards[i].IsTexting || cards[j].IsTexting) step *= 2f;
                    if (!cards[i].IsTexting) a.localPosition -= (Vector3)(direction * step);
                    if (!cards[j].IsTexting) b.localPosition += (Vector3)(direction * step);
                }
            }

            foreach (var card in cards)
                if (!card.IsTexting) card.transform.localPosition = bounds.Clamp(card.transform.localPosition, card.transform.localScale.x);
        }

        /// <summary>After a partial match the pair is pushed clear of each other within pushApartSeconds.</summary>
        private void PushApart(CardView a, CardView b)
        {
            Vector2 delta = b.transform.localPosition - a.transform.localPosition;
            var direction = Direction(delta, a, b);
            var size = PaddedCardSize;

            // The distance along this direction at which the two rectangles stop overlapping.
            float clear = Mathf.Min(
                Mathf.Abs(direction.x) > 1e-4f ? size.x / Mathf.Abs(direction.x) : float.PositiveInfinity,
                Mathf.Abs(direction.y) > 1e-4f ? size.y / Mathf.Abs(direction.y) : float.PositiveInfinity);
            float missing = clear - Vector2.Dot(delta, direction);
            if (missing <= 0f) return;

            var velocity = (Vector3)(direction * (missing * 0.5f / pushApartSeconds));
            nudges.Add(new Nudge { Card = a, Velocity = -velocity, TimeLeft = pushApartSeconds });
            nudges.Add(new Nudge { Card = b, Velocity = velocity, TimeLeft = pushApartSeconds });
        }

        private void ApplyNudges(float deltaTime)
        {
            for (int i = nudges.Count - 1; i >= 0; i--)
            {
                var nudge = nudges[i];
                if (nudge.Card == null || !nudge.Card.isActiveAndEnabled || nudge.TimeLeft <= 0f)
                {
                    nudges.RemoveAt(i);
                    continue;
                }

                float step = Mathf.Min(deltaTime, nudge.TimeLeft);
                if (nudge.Card != dragger.DraggedCard)
                {
                    var card = nudge.Card.transform;
                    card.localPosition = bounds.Clamp(card.localPosition + nudge.Velocity * step, card.localScale.x);
                }
                nudge.TimeLeft -= step;
                nudges[i] = nudge;
            }
        }

        /// <summary>
        /// Which way to push b away from a: along the line between their centres. When the two are
        /// almost exactly in line, the push leans sideways: the card nearer the middle of the board
        /// slides toward the middle, the other one away. Without this, a column of cards pressed
        /// against an edge pushes straight into itself and stays stuck. The side only depends on
        /// where the cards are, so it doesn't flip from frame to frame.
        /// </summary>
        private Vector2 Direction(Vector2 delta, CardView a, CardView b)
        {
            if (delta.sqrMagnitude < 1e-6f)
            {
                float angle = Random.value * 2f * Mathf.PI;
                return new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            }

            // Compare in card-shaped space, so a vertical stack counts the same as a horizontal row.
            var size = PaddedCardSize;
            bool vertical = Mathf.Abs(delta.y) / size.y > Mathf.Abs(delta.x) / size.x;
            int alongAxis = vertical ? 1 : 0;
            int acrossAxis = 1 - alongAxis;
            float along = delta[alongAxis];
            float across = delta[acrossAxis];
            float lean = Mathf.Abs(along) * alignedLean;
            if (Mathf.Abs(across) < lean)
            {
                Vector2 pa = a.transform.localPosition;
                Vector2 pb = b.transform.localPosition;
                float middle = (pa[acrossAxis] + pb[acrossAxis]) * 0.5f;
                float towardMiddle = Mathf.Abs(middle) > 1e-3f ? -Mathf.Sign(middle) : a.User.Id < b.User.Id ? 1f : -1f;
                bool bIsInner = Mathf.Abs(pb[alongAxis]) < Mathf.Abs(pa[alongAxis]);
                // b moves by +direction and a by -direction.
                across = (bIsInner ? towardMiddle : -towardMiddle) * lean;
            }

            var direction = Vector2.zero;
            direction[alongAxis] = along;
            direction[acrossAxis] = across;
            return direction.normalized;
        }
    }
}
