using System;
using System.Collections.Generic;
using Jam.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Jam.View
{
    [RequireComponent(typeof(BoardBounds))]
    public sealed class BoardView : MonoBehaviour
    {
        [SerializeField] private BoardConfig config;
        [SerializeField] private CardView cardPrefab;
        [Tooltip("Falls back to GameManager.Instance when empty.")]
        [SerializeField] private GameManager manager;

        [Header("Placing new cards")]
        [Tooltip("Random spots tried for each new card. The one furthest from other cards wins.")]
        [Min(1)] [SerializeField] private int placementTries = 30;
        [Tooltip("New cards avoid landing within this distance of the mouse pointer, in world units.")]
        [Min(0)] [SerializeField] private float pointerAvoidRadius = 2.5f;
        [Tooltip("How much a spot right under the pointer is penalised, in card sizes of distance.")]
        [Min(0)] [SerializeField] private float pointerPenalty = 1.5f;
        private readonly Dictionary<int, CardView> cards = new();
        private GameState state;
        private BoardBounds bounds;
        internal GameState State => state;
        internal BoardConfig Config => config;
        internal Dictionary<int, CardView>.ValueCollection Cards => cards.Values;

        /// <summary>Two cards on the board had a partial match.</summary>
        internal event Action<CardView, CardView> PartialMatched;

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
            state.Matched += OnMatched;
            foreach (var user in state.Users) Spawn(user);
        }

        private void Disconnect()
        {
            if (state == null) return;
            state.UserSpawned -= Spawn;
            state.UserChurned -= Remove;
            state.Matched -= OnMatched;
            state = null;
            foreach (var card in cards.Values) Retire(card);
            cards.Clear();
        }

        private void Spawn(User user)
        {
            var position = FindSpot();
            var card = Instantiate(cardPrefab, transform);
            card.transform.localPosition = position;
            card.Bind(user);
            cards.Add(user.Id, card);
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
            var mouse = Mouse.current;
            var view = Camera.main;
            if (mouse == null || view == null) return null;
            Vector3 screen = mouse.position.ReadValue();
            screen.z = view.WorldToScreenPoint(transform.position).z;
            return transform.InverseTransformPoint(view.ScreenToWorldPoint(screen));
        }

        private void OnMatched(MatchOutcome outcome)
        {
            if (outcome.Result == MatchResult.Partial
                && cards.TryGetValue(outcome.A.Id, out var a) && cards.TryGetValue(outcome.B.Id, out var b))
                PartialMatched?.Invoke(a, b);
            if (outcome.Result != MatchResult.Perfect) return;
            Remove(outcome.A);
            Remove(outcome.B);
        }

        private void Remove(User user)
        {
            if (cards.Remove(user.Id, out var card)) Retire(card);
        }

        private static void Retire(CardView card)
        {
            card.gameObject.SetActive(false);
            Destroy(card.gameObject);
        }
    }
}
