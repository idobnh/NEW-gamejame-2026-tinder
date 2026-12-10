using System.Collections.Generic;
using Jam.Core;
using UnityEngine;

namespace Jam.View
{
    /// <summary>
    /// Spreads overlapping cards apart and keeps every card on the board. The whole board holds
    /// still while a card is dragged, so the highlighted target stays under the pointer. After a
    /// partial match the two cards slide side by side, with a gap between them for their chat, and
    /// hold still there until the chat ends; other cards are pushed out of the pair's space, and two
    /// chatting pairs push each other apart, each moving as one block. No card is left on another.
    /// </summary>
    [RequireComponent(typeof(BoardView), typeof(BoardBounds), typeof(CardDragger))]
    public sealed class CardSeparation : MonoBehaviour
    {
        [Tooltip("How quickly an overlap closes, per second, before BoardConfig.separationSpeed caps it.")]
        [SerializeField] private float stiffness = 20f;
        [Tooltip("How long a partially matched pair takes to slide side by side, in seconds.")]
        [SerializeField] private float pushApartSeconds = 0.3f;
        [Tooltip("Space between two chatting cards, for their speech bubbles (CardEffects lays them out), in world units.")]
        [Min(0)] [SerializeField] private float chatGap = 1.2f;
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
        private readonly List<(CardView Left, CardView Right)> chattingPairs = new();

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
            if (outcome.Result == MatchResult.Partial) SitSideBySide(a, b);
        }

        private void Update()
        {
            ApplyNudges(Time.deltaTime);
            chattingPairs.RemoveAll(pair => pair.Left == null || pair.Right == null || !pair.Left.IsLocked);
            if (dragger.IsDragging) return;

            cards.Clear();
            cards.AddRange(board.Cards);
            var size = PaddedCardSize;
            float maxStep = board.Config.separationSpeed * Time.deltaTime;

            for (int i = 0; i < cards.Count; i++)
            {
                // Chatting cards move only as a pair (SeparateChats); PushOutOfChats keeps the others clear of them.
                if (InChat(cards[i])) continue;
                for (int j = i + 1; j < cards.Count; j++)
                {
                    if (InChat(cards[j])) continue;
                    var a = cards[i].transform;
                    var b = cards[j].transform;
                    Vector2 delta = b.localPosition - a.localPosition;
                    float overlap = Mathf.Min(size.x - Mathf.Abs(delta.x), size.y - Mathf.Abs(delta.y));
                    if (overlap <= 0f) continue;

                    var direction = Direction(delta, cards[i], cards[j]);
                    // Never more than the overlap in one frame, so a slow frame can't overshoot.
                    float step = Mathf.Min(overlap * Mathf.Min(stiffness * Time.deltaTime, 1f), maxStep) * 0.5f;
                    a.localPosition -= (Vector3)(direction * step);
                    b.localPosition += (Vector3)(direction * step);
                }
            }

            SeparateChats(maxStep);
            PushOutOfChats(maxStep);

            foreach (var card in cards)
                if (!InChat(card))
                    card.transform.localPosition = bounds.Clamp(card.transform.localPosition, card.transform.localScale.x);
            foreach (var (left, right) in chattingPairs)
                ClampPair(left, right);
        }

        private bool InChat(CardView card)
        {
            foreach (var (left, right) in chattingPairs)
                if (card == left || card == right) return true;
            return false;
        }

        /// <summary>A chatting pair's space: both cards and the gap between them, padded like a card.</summary>
        private (Vector2 Centre, Vector2 Half) PairBox(CardView left, CardView right)
        {
            Vector2 pl = left.transform.localPosition;
            Vector2 pr = right.transform.localPosition;
            var card = PaddedCardSize;
            return ((pl + pr) * 0.5f, new Vector2(Mathf.Abs(pr.x - pl.x) + card.x, Mathf.Abs(pr.y - pl.y) + card.y) * 0.5f);
        }

        /// <summary>
        /// Two chatting pairs that overlap move apart, each as one block (its cards keep their places
        /// in it), along whichever way is shorter.
        /// </summary>
        private void SeparateChats(float maxStep)
        {
            for (int i = 0; i < chattingPairs.Count; i++)
            for (int j = i + 1; j < chattingPairs.Count; j++)
            {
                var (ci, hi) = PairBox(chattingPairs[i].Left, chattingPairs[i].Right);
                var (cj, hj) = PairBox(chattingPairs[j].Left, chattingPairs[j].Right);
                var delta = cj - ci;
                float overlapX = hi.x + hj.x - Mathf.Abs(delta.x);
                float overlapY = hi.y + hj.y - Mathf.Abs(delta.y);
                if (overlapX <= 0f || overlapY <= 0f) continue;

                bool sideways = overlapX < overlapY;
                float overlap = sideways ? overlapX : overlapY;
                float along = sideways ? delta.x : delta.y;
                float sign = Mathf.Abs(along) > 1e-4f ? Mathf.Sign(along)
                    : chattingPairs[i].Left.User.Id < chattingPairs[j].Left.User.Id ? 1f : -1f;
                float step = Mathf.Min(overlap * Mathf.Min(stiffness * Time.deltaTime, 1f), maxStep) * 0.5f;
                var move = sideways ? new Vector3(sign * step, 0f) : new Vector3(0f, sign * step);
                MovePair(chattingPairs[i], -move);
                MovePair(chattingPairs[j], move);
            }
        }

        private static void MovePair((CardView Left, CardView Right) pair, Vector3 move)
        {
            pair.Left.transform.localPosition += move;
            pair.Right.transform.localPosition += move;
        }

        /// <summary>Keeps a chatting pair on the board as one block, so its two cards are never pushed into each other.</summary>
        private void ClampPair(CardView left, CardView right)
        {
            Vector3 pl = left.transform.localPosition, pr = right.transform.localPosition;
            var fixLeft = bounds.Clamp(pl, left.transform.localScale.x) - pl;
            var fixRight = bounds.Clamp(pr, right.transform.localScale.x) - pr;
            var fix = new Vector3(Mathf.Abs(fixLeft.x) > Mathf.Abs(fixRight.x) ? fixLeft.x : fixRight.x,
                Mathf.Abs(fixLeft.y) > Mathf.Abs(fixRight.y) ? fixLeft.y : fixRight.y, 0f);
            left.transform.localPosition = pl + fix;
            right.transform.localPosition = pr + fix;
        }

        /// <summary>
        /// Slides a partially matched pair side by side within pushApartSeconds, around where they
        /// were, keeping whichever was on the left on the left. The two stay level even when one
        /// would be pushed out of a keep-out area.
        /// </summary>
        private void SitSideBySide(CardView a, CardView b)
        {
            Vector2 pa = a.transform.localPosition;
            Vector2 pb = b.transform.localPosition;
            bool aOnLeft = pa.x < pb.x || (Mathf.Approximately(pa.x, pb.x) && a.User.Id < b.User.Id);
            var left = aOnLeft ? a : b;
            var right = aOnLeft ? b : a;

            float half = (board.Config.cardSize.x + chatGap) * 0.5f;
            var centre = (pa + pb) * 0.5f;
            float room = Mathf.Max(0f, bounds.CardExtent().x - half);
            centre.x = Mathf.Clamp(centre.x, -room, room);
            var leftTarget = bounds.Clamp(new Vector3(centre.x - half, centre.y));
            var rightTarget = bounds.Clamp(new Vector3(centre.x + half, centre.y));
            float y = Mathf.Abs(leftTarget.y - centre.y) > Mathf.Abs(rightTarget.y - centre.y) ? leftTarget.y : rightTarget.y;

            Slide(left, new Vector3(centre.x - half, y));
            Slide(right, new Vector3(centre.x + half, y));
            if (left.IsLocked) chattingPairs.Add((left, right));
        }

        private void Slide(CardView card, Vector3 target)
        {
            nudges.RemoveAll(nudge => nudge.Card == card);
            var velocity = (target - card.transform.localPosition) / pushApartSeconds;
            velocity.z = 0f;
            nudges.Add(new Nudge { Card = card, Velocity = velocity, TimeLeft = pushApartSeconds });
        }

        /// <summary>Pushes every free card out of the space a chatting pair and its chat take up.</summary>
        private void PushOutOfChats(float maxStep)
        {
            var card = PaddedCardSize;
            foreach (var (left, right) in chattingPairs)
            {
                var (centre, half) = PairBox(left, right);
                // The pair's box plus half a free card: a card centred outside it doesn't overlap.
                var reach = half + card * 0.5f;
                foreach (var other in cards)
                {
                    if (InChat(other)) continue;
                    Vector3 position = other.transform.localPosition;
                    Vector2 delta = (Vector2)position - centre;
                    float overlapX = reach.x - Mathf.Abs(delta.x);
                    float overlapY = reach.y - Mathf.Abs(delta.y);
                    if (overlapX <= 0f || overlapY <= 0f) continue;

                    // Out the nearest side the board's edge doesn't block (a card pinned there against
                    // the pair goes round it instead).
                    float signX = delta.x >= 0f ? 1f : -1f, signY = delta.y >= 0f ? 1f : -1f;
                    var exits = new[]
                    {
                        (new Vector3(signX, 0f), overlapX), (new Vector3(0f, signY), overlapY),
                        (new Vector3(-signX, 0f), 2f * reach.x - overlapX), (new Vector3(0f, -signY), 2f * reach.y - overlapY),
                    };
                    System.Array.Sort(exits, (a, b) => a.Item2.CompareTo(b.Item2));
                    var (direction, distance) = exits[0];
                    foreach (var exit in exits)
                    {
                        var outside = position + exit.Item1 * exit.Item2;
                        if ((bounds.Clamp(outside, other.transform.localScale.x) - outside).sqrMagnitude < 1e-6f)
                        {
                            (direction, distance) = exit;
                            break;
                        }
                    }
                    float step = Mathf.Min(distance * Mathf.Min(stiffness * Time.deltaTime, 1f), maxStep);
                    other.transform.localPosition = position + direction * step;
                }
            }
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
