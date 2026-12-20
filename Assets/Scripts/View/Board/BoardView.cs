using System;
using System.Collections.Generic;
using Jam.Core;
using UnityEngine;

namespace Jam.View
{
    [RequireComponent(typeof(BoardBounds))]
    public sealed class BoardView : MonoBehaviour
    {
        [SerializeField] private BoardConfig config;
        [SerializeField] private CardView cardPrefab;
        [Tooltip("Portraits for new cards. Without one, cards show the placeholder built into the Card prefab.")]
        [SerializeField] private PortraitLibrary portraitLibrary;
        [Tooltip("Falls back to GameManager.Instance when empty.")]
        [SerializeField] private GameManager manager;

        [Header("Placing new cards")]
        [Tooltip("Random spots tried for each new card. The one furthest from other cards wins.")]
        [Min(1)] [SerializeField] private int placementTries = 30;
        [Tooltip("New cards avoid landing within this distance of the mouse pointer (or a finger on the screen), in world units.")]
        [Min(0)] [SerializeField] private float pointerAvoidRadius = 2.5f;
        [Tooltip("How much a spot right under the pointer is penalised, in card sizes of distance.")]
        [Min(0)] [SerializeField] private float pointerPenalty = 1.5f;
        [Tooltip("The tutorial's pairs: from one card's middle to the other's, in card widths.")]
        [Min(1)] [SerializeField] private float ladderSpacing = 1.6f;
        private readonly Dictionary<int, CardView> cards = new();
        private readonly List<CardView> leaving = new();
        private readonly Dictionary<int, Sprite> portraits = new();
        private readonly PortraitPicker portraitPicker = new();
        private GameState state;
        private BoardBounds bounds;
        internal GameState State => state;
        internal BoardConfig Config => config;
        internal Dictionary<int, CardView>.ValueCollection Cards => cards.Values;

        /// <summary>Two cards on the board were matched. Raised before perfectly matched cards leave.</summary>
        internal event Action<MatchOutcome, CardView, CardView> CardsMatched;

        /// <summary>
        /// A card left the board (perfect match, churn, or logged off by the tutorial). It is no longer in Cards, can't be
        /// dragged and no longer updates itself. A handler plays its exit and calls Retire at the
        /// end; with no handler the card is destroyed at once.
        /// </summary>
        internal event Action<CardView> CardLeaving;

        private void Awake() => bounds = GetComponent<BoardBounds>();

        private void OnEnable()
        {
            if (manager == null) manager = GameManager.Instance;
            if (manager == null)
            {
                Debug.LogError("BoardView found no GameManager.", this);
                enabled = false;
                return;
            }

            manager.GameStarted += Connect;
            if (manager.State != null) Connect(manager.State);
        }

        private void OnDisable()
        {
            if (manager != null) manager.GameStarted -= Connect;
            Disconnect();
        }

        private void Connect(GameState next)
        {
            Disconnect();
            bounds.ResetSize();
            state = next;
            state.UserSpawned += Spawn;
            state.UserChurned += Remove;
            state.UserLoggedOff += Remove;
            state.Matched += OnMatched;
            foreach (var user in state.Users) Spawn(user);
        }

        private void Disconnect()
        {
            if (state == null) return;
            state.UserSpawned -= Spawn;
            state.UserChurned -= Remove;
            state.UserLoggedOff -= Remove;
            state.Matched -= OnMatched;
            state = null;
            foreach (var card in cards.Values) Retire(card);
            cards.Clear();
            foreach (var card in leaving.ToArray()) Retire(card);
            portraits.Clear();
            portraitPicker.ReleaseAll();
        }

        private void Spawn(User user)
        {
            bool ladder = manager.Tutorial != null && manager.Tutorial.OnLadder;
            var position = ladder ? LadderSpot() : FindSpot();
            var card = Instantiate(cardPrefab, transform);
            card.transform.localPosition = position;
            card.Bind(user);
            // A user keeps its portrait for life. On the tutorial's ladder no face comes back, so no
            // one seems to return with other traits.
            if (portraitLibrary != null)
            {
                var portrait = portraitPicker.Take(portraitLibrary.Pool, leastRecent: ladder);
                portraits[user.Id] = portrait;
                card.SetPortrait(portrait);
            }
            cards.Add(user.Id, card);
        }

        /// <summary>
        /// The tutorial's boards are dealt in the middle of the table, so the player takes them in at
        /// once: a pair side by side, the first card left of the middle, the second right of it; the
        /// out-of-time board's lone customer in the middle.
        /// </summary>
        private Vector3 LadderSpot()
        {
            if (manager.Tutorial.Current == Tutorial.Board.OutOfTime) return Vector3.zero;
            float half = config.cardSize.x * ladderSpacing * 0.5f;
            return new Vector3(cards.Count == 0 ? -half : half, 0f, 0f);
        }

        /// <summary>
        /// The best of several random spots: far from other cards and away from the pointer. When
        /// the board is full the best spot may still overlap a card; push-apart spreads it out.
        /// </summary>
        private Vector3 FindSpot()
        {
            var extent = bounds.CardExtent();
            Vector2? pointer = PointerOnBoard();
            var best = Vector3.zero;
            float bestScore = float.NegativeInfinity;
            for (int i = 0; i < placementTries; i++)
            {
                var spot = new Vector3(UnityEngine.Random.Range(-extent.x, extent.x), UnityEngine.Random.Range(-extent.y, extent.y));
                float score = Spacing(spot);
                if (pointer.HasValue && pointerAvoidRadius > 0f)
                {
                    float distance = Vector2.Distance(spot, pointer.Value);
                    score -= pointerPenalty * Mathf.Max(0f, 1f - distance / pointerAvoidRadius);
                }
                if (score <= bestScore) continue;
                bestScore = score;
                best = spot;
            }
            return best;
        }

        /// <summary>Distance to the nearest card in card sizes: 1 or more means no overlap.</summary>
        private float Spacing(Vector3 spot)
        {
            // Far enough that one more card makes no difference.
            float spacing = 3f;
            foreach (var card in cards.Values)
            {
                Vector2 delta = card.transform.localPosition - spot;
                spacing = Mathf.Min(spacing, Mathf.Max(Mathf.Abs(delta.x) / config.cardSize.x, Mathf.Abs(delta.y) / config.cardSize.y));
            }
            return spacing;
        }

        private Vector2? PointerOnBoard()
        {
            var view = Camera.main;
            if (view == null || !PointerInput.TryGetPosition(out var position)) return null;
            Vector3 screen = position;
            screen.z = view.WorldToScreenPoint(transform.position).z;
            return transform.InverseTransformPoint(view.ScreenToWorldPoint(screen));
        }

        private void OnMatched(MatchOutcome outcome)
        {
            if (cards.TryGetValue(outcome.A.Id, out var a) && cards.TryGetValue(outcome.B.Id, out var b))
                CardsMatched?.Invoke(outcome, a, b);
            if (outcome.Result != MatchResult.Perfect) return;
            Remove(outcome.A);
            Remove(outcome.B);
        }

        private void Remove(User user)
        {
            if (!cards.Remove(user.Id, out var card)) return;
            if (portraits.Remove(user.Id, out var portrait)) portraitPicker.Release(portrait);
            card.HideTarget();
            card.Hitbox.enabled = false;
            card.enabled = false;
            if (CardLeaving == null)
            {
                Retire(card);
                return;
            }

            leaving.Add(card);
            CardLeaving(card);
        }

        /// <summary>The card showing this user, on the board or still on its way out; null if it's gone.</summary>
        internal CardView FindCard(User user)
        {
            if (user == null) return null;
            if (cards.TryGetValue(user.Id, out var card)) return card;
            foreach (var exiting in leaving)
                if (exiting != null && exiting.User == user) return exiting;
            return null;
        }

        /// <summary>Destroys a card. Effects call this when a leaving card's exit ends.</summary>
        internal void Retire(CardView card)
        {
            leaving.Remove(card);
            if (card == null) return;
            card.gameObject.SetActive(false);
            Destroy(card.gameObject);
        }
    }
}
