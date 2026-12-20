using System.Collections.Generic;
using Jam.Core;
using UnityEngine;

namespace Jam.View
{
    /// <summary>
    /// Match and churn effects on the board. Perfect: both cards slide together, a +star pops up and
    /// they shrink away. Partial: both bounce, a +money popup rises, and while their users are locked
    /// (GameConfig.partialMatchChatSeconds) the two cards, side by side (CardSeparation), chat: speech
    /// bubbles appear one under another in the gap between them, like a message thread. Bad: both
    /// shake and a small cross pops up between them. Churn: a −star pops up and the card greys out
    /// and shrinks away (on the tutorial's out-of-time board, only once the tutorial has shown the
    /// customer who walked out as they were). Moves the card root only; the card's own motion (CardMotion) works on its
    /// visual child, so the two don't fight.
    /// </summary>
    public sealed class CardEffects : MonoBehaviour
    {
        [Tooltip("Falls back to the BoardView in the scene when empty.")]
        [SerializeField] private BoardView board;

        [Header("Popups")]
        [Tooltip("Pops up where the two cards meet on a perfect match.")]
        [SerializeField] private Popup starGainPrefab;
        [Tooltip("Pops up over a card whose user runs out of patience.")]
        [SerializeField] private Popup starLossPrefab;
        [Tooltip("Pops up between the two cards on a partial match.")]
        [SerializeField] private Popup moneyGainPrefab;
        [Tooltip("Pops up between the two cards on a bad match.")]
        [SerializeField] private Popup crossPrefab;
        [Tooltip("Where the star and money popups start, relative to the card or pair.")]
        [SerializeField] private Vector3 popupOffset = new Vector3(0f, 0.4f, 0f);

        [Header("Perfect")]
        [Min(0)] [SerializeField] private float slideSeconds = 0.18f;
        [Tooltip("How far each card slides toward the midpoint: 1 meets in the middle.")]
        [Range(0, 1)] [SerializeField] private float slideShare = 0.7f;
        [Min(0.01f)] [SerializeField] private float vanishSeconds = 0.32f;

        [Header("Partial")]
        [Min(0.01f)] [SerializeField] private float bounceSeconds = 0.25f;
        [SerializeField] private float bounceScale = 1.12f;

        [Header("Partial: chat")]
        [Tooltip("Said by the card on the left of the pair: its tail points down-left, at the speaker.")]
        [SerializeField] private ChatBubble leftSpeakerBubble;
        [Tooltip("Said by the card on the right of the pair: its tail points down-right, at the speaker.")]
        [SerializeField] private ChatBubble rightSpeakerBubble;
        [Tooltip("Bubbles in one chat, taking turns; the card that was dropped speaks first. They stay until the chat ends.")]
        [Min(1)] [SerializeField] private int chatLines = 3;
        [Tooltip("Share of the chat before the first bubble, while the cards slide side by side and the money popup rises.")]
        [Range(0f, 0.5f)] [SerializeField] private float chatLeadIn = 0.25f;
        [Tooltip("Height of the first bubble's centre above the middle of the pair, in world units.")]
        [SerializeField] private float threadTop = 0.62f;
        [Tooltip("How much lower each next bubble sits, in world units.")]
        [Min(0)] [SerializeField] private float lineSpacing = 0.62f;
        [Tooltip("How far each bubble sits from the middle toward its speaker's side, in world units.")]
        [SerializeField] private float bubbleStagger = 0.08f;

        [Header("Bad")]
        [Min(0.01f)] [SerializeField] private float shakeSeconds = 0.25f;
        [Tooltip("Sideways reach of the shake, in world units.")]
        [SerializeField] private float shakeDistance = 0.09f;
        [Min(1)] [SerializeField] private int shakeCycles = 3;

        [Header("Churn")]
        [Min(0.01f)] [SerializeField] private float greySeconds = 0.12f;
        [Min(0.01f)] [SerializeField] private float churnVanishSeconds = 0.3f;
        [SerializeField] private Color churnGrey = new Color(0.42f, 0.42f, 0.45f);

        private readonly Tweener tweener = new();
        private readonly HashSet<CardView> pairedExits = new();
        private readonly List<Chat> chats = new();
        // Walk-outs the tutorial is showing: their exit waits until it's done.
        private readonly List<CardView> heldChurns = new();
        private GameState state;
        private TopBarView rewardHud;

        private void Awake()
        {
            if (board == null) board = FindAnyObjectByType<BoardView>();
            if (board == null)
            {
                Debug.LogError("CardEffects found no BoardView.", this);
                enabled = false;
            }
        }

        private void OnEnable()
        {
            if (board == null) return;
            board.CardsMatched += OnMatched;
            board.CardLeaving += OnLeaving;
        }

        private void OnDisable()
        {
            if (board == null) return;
            board.CardsMatched -= OnMatched;
            board.CardLeaving -= OnLeaving;
        }

        private void Update()
        {
            TrackRun();
            // While the tutorial freezes time, effects hold where they are and the tutorial may move
            // the cards; their tweens pick up again when time does.
            if (Time.deltaTime > 0f) tweener.Update(Time.deltaTime);
            ReleaseChurns();
            UpdateChats();
        }

        /// <summary>A new run destroys every card, so forget what was playing.</summary>
        private void TrackRun()
        {
            if (board.State == state) return;
            state = board.State;
            tweener.Clear();
            pairedExits.Clear();
            heldChurns.Clear();
            foreach (var popup in GetComponentsInChildren<Popup>()) Destroy(popup.gameObject);
            foreach (var chat in chats)
                foreach (var bubble in chat.Bubbles)
                    if (bubble != null) Destroy(bubble.gameObject);
            chats.Clear();
        }

        private void OnMatched(MatchOutcome outcome, CardView a, CardView b)
        {
            TrackRun();
            // In a tutorial lesson the tutorial flies the star or bill in itself, as the player goes on.
            bool reward = !InTutorialLesson;
            switch (outcome.Result)
            {
                case MatchResult.Perfect:
                    // Both cards leave right after this; OnLeaving skips them.
                    pairedExits.Add(a);
                    pairedExits.Add(b);
                    var middle = (a.transform.position + b.transform.position) * 0.5f;
                    SlideAndVanish(a, middle, star: reward);
                    SlideAndVanish(b, middle, star: false);
                    break;
                case MatchResult.Partial:
                    Bounce(a);
                    Bounce(b);
                    if (reward) Pop(moneyGainPrefab, (a.transform.position + b.transform.position) * 0.5f + popupOffset);
                    if (a.IsLocked) chats.Add(new Chat(a, b));
                    break;
                case MatchResult.Bad:
                    Shake(a);
                    Shake(b);
                    if (crossPrefab != null)
                        Instantiate(crossPrefab, transform).Play((a.transform.position + b.transform.position) * 0.5f);
                    break;
            }
        }

        private void OnLeaving(CardView card)
        {
            TrackRun();
            if (pairedExits.Remove(card)) return;
            tweener.CancelAll(card);

            // Logged off by the tutorial, with patience to spare: no star lost, no grey.
            if (card.User != null && card.User.PatienceRemaining > 0f)
            {
                var quietTint = new CardTint(card);
                var quietScale = card.transform.localScale;
                tweener.Add(card, Tweener.Channel.Scale, churnVanishSeconds, t =>
                {
                    card.transform.localScale = quietScale * Mathf.Max(0f, 1f - Ease.InBack(t));
                    quietTint.Apply(1f - Ease.InQuad(t), Color.white, 0f);
                }, () => board.Retire(card));
                return;
            }

            // Churned. On the tutorial's out-of-time board it shows the card as it was, its bar running
            // out again, and the exit follows when the tutorial is done.
            var tutorial = GameManager.Instance != null ? GameManager.Instance.Tutorial : null;
            if (tutorial != null && tutorial.Current == Tutorial.Board.OutOfTime)
            {
                heldChurns.Add(card);
                return;
            }
            Churn(card, starLost: true);
        }

        /// <summary>
        /// A tutorial lesson's board (perfect, out of time, partial): the tutorial shows the star or bill
        /// itself, so the match's own popup would be a second one.
        /// </summary>
        private static bool InTutorialLesson
        {
            get
            {
                var tutorial = GameManager.Instance != null ? GameManager.Instance.Tutorial : null;
                return tutorial != null && tutorial.Current is Tutorial.Board.Perfect or Tutorial.Board.OutOfTime
                    or Tutorial.Board.Partial;
            }
        }

        /// <summary>The walk-outs the tutorial held leave once it no longer holds (or is about to hold) the run.</summary>
        private void ReleaseChurns()
        {
            if (heldChurns.Count == 0) return;
            var tutorial = GameManager.Instance != null ? GameManager.Instance.Tutorial : null;
            if (tutorial != null && tutorial.IsShowingOrQueued) return;
            // The tutorial broke the star off the counter already.
            foreach (var card in heldChurns)
                if (card != null) Churn(card, starLost: false);
            heldChurns.Clear();
        }

        /// <summary>A −star pops up (unless the tutorial showed it) and the card greys out and shrinks away.</summary>
        private void Churn(CardView card, bool starLost)
        {
            if (starLost) Pop(starLossPrefab, card.transform.position + popupOffset);
            var tint = new CardTint(card);
            tweener.Add(card, Tweener.Channel.Colour, greySeconds, t => tint.Apply(1f, churnGrey, Ease.OutQuad(t)));
            var startScale = card.transform.localScale;
            tweener.Add(card, Tweener.Channel.Scale, churnVanishSeconds, t =>
            {
                float e = Ease.InBack(t);
                card.transform.localScale = startScale * Mathf.Max(0f, 1f - e);
                tint.Apply(1f - Ease.InQuad(t), churnGrey, 1f);
            }, () => board.Retire(card), greySeconds);
        }

        private void SlideAndVanish(CardView card, Vector3 middle, bool star)
        {
            tweener.CancelAll(card);
            var from = card.transform.position;
            var to = Vector3.Lerp(from, middle, slideShare);
            tweener.Add(card, Tweener.Channel.Position, slideSeconds, t =>
                card.transform.position = Vector3.Lerp(from, to, Ease.OutQuad(t)), () =>
            {
                if (star) Pop(starGainPrefab, middle + popupOffset);
            });

            var tint = new CardTint(card);
            var startScale = card.transform.localScale;
            tweener.Add(card, Tweener.Channel.Scale, vanishSeconds, t =>
            {
                card.transform.localScale = startScale * Mathf.Max(0f, 1f - Ease.InBack(t));
                tint.Apply(1f - Ease.InQuad(t), Color.white, 0f);
            }, () => board.Retire(card), slideSeconds);
        }

        private void Bounce(CardView card)
        {
            tweener.Cancel(card, Tweener.Channel.Scale);
            card.transform.localScale = Vector3.one;
            tweener.Add(card, Tweener.Channel.Scale, bounceSeconds, t =>
                card.transform.localScale = Vector3.one * Mathf.LerpUnclamped(1f, bounceScale, Mathf.Sin(Mathf.PI * t)));
        }

        private void Shake(CardView card)
        {
            tweener.Cancel(card, Tweener.Channel.Position);
            // Applied as a change from last frame's offset, so push-apart can still move the card.
            float applied = 0f;
            tweener.Add(card, Tweener.Channel.Position, shakeSeconds, t =>
            {
                float offset = Mathf.Sin(t * shakeCycles * 2f * Mathf.PI) * shakeDistance * (1f - t);
                card.transform.localPosition += Vector3.right * (offset - applied);
                applied = offset;
            });
        }

        private void Pop(Popup prefab, Vector3 position)
        {
            if (prefab == null) return;
            var popup = Instantiate(prefab, transform);
            if (rewardHud == null) rewardHud = FindAnyObjectByType<TopBarView>();
            RectTransform target = null;
            if (rewardHud != null)
            {
                if (prefab == moneyGainPrefab) target = rewardHud.MoneyRewardTarget;
                else if (prefab == starGainPrefab || prefab == starLossPrefab) target = rewardHud.StarsRewardTarget;
            }
            if (target != null)
            {
                var hud = rewardHud;
                popup.FlyTo(position, target, Camera.main, () =>
                {
                    if (hud != null) hud.PunchReward(target);
                });
            }
            else popup.Play(position);
        }

        /// <summary>
        /// Adds each chat's bubbles in turn, timed by the users' own chat (so pause and game speed
        /// apply), and clears them when the users are free again.
        /// </summary>
        private void UpdateChats()
        {
            for (int i = chats.Count - 1; i >= 0; i--)
            {
                var chat = chats[i];
                if (chat.A == null || chat.B == null || !chat.A.IsLocked)
                {
                    foreach (var bubble in chat.Bubbles)
                        if (bubble != null) bubble.Hide();
                    chats.RemoveAt(i);
                    continue;
                }

                float talked = (chat.A.User.Chat01 - chatLeadIn) / (1f - chatLeadIn);
                int lines = talked < 0f ? 0 : Mathf.Min(chatLines, (int)(talked * chatLines) + 1);
                while (chat.Bubbles.Count < lines) AddLine(chat);
            }
        }

        private void AddLine(Chat chat)
        {
            int line = chat.Bubbles.Count;
            var speaker = line % 2 == 0 ? chat.A : chat.B;
            var listener = line % 2 == 0 ? chat.B : chat.A;
            bool onLeft = speaker.transform.position.x <= listener.transform.position.x;
            var prefab = onLeft ? leftSpeakerBubble : rightSpeakerBubble;
            ChatBubble bubble = null;
            if (prefab != null)
            {
                bubble = Instantiate(prefab, transform);
                var offset = new Vector3(onLeft ? -bubbleStagger : bubbleStagger, threadTop - line * lineSpacing, 0f);
                bubble.Show(chat.A.transform, chat.B.transform, offset);
            }
            chat.Bubbles.Add(bubble);
        }

        /// <summary>Two cards chatting after a partial match. A is the card that was dropped.</summary>
        private sealed class Chat
        {
            public readonly CardView A;
            public readonly CardView B;
            public readonly List<ChatBubble> Bubbles = new();

            public Chat(CardView a, CardView b)
            {
                A = a;
                B = b;
            }
        }

        /// <summary>Fades and greys every sprite on a card, from the colours it had when the effect began.</summary>
        private readonly struct CardTint
        {
            private readonly SpriteRenderer[] renderers;
            private readonly Color[] colours;

            public CardTint(CardView card)
            {
                renderers = card.GetComponentsInChildren<SpriteRenderer>();
                colours = new Color[renderers.Length];
                for (int i = 0; i < renderers.Length; i++) colours[i] = renderers[i].color;
            }

            public void Apply(float alpha, Color grey, float greyAmount)
            {
                for (int i = 0; i < renderers.Length; i++)
                {
                    if (renderers[i] == null) continue;
                    var original = colours[i];
                    float luminance = original.r * 0.3f + original.g * 0.59f + original.b * 0.11f;
                    var greyed = new Color(grey.r * luminance * 1.6f, grey.g * luminance * 1.6f, grey.b * luminance * 1.6f);
                    var colour = Color.Lerp(original, greyed, greyAmount);
                    colour.a = original.a * alpha;
                    renderers[i].color = colour;
                }
            }
        }
    }
}
