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
        [Tooltip("Falls back to GameManager.Instance when empty.")]
        [SerializeField] private GameManager manager;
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
            var card = Instantiate(cardPrefab, transform);
            var half = bounds.CardExtent();
            card.transform.localPosition = new Vector3(UnityEngine.Random.Range(-half.x, half.x), UnityEngine.Random.Range(-half.y, half.y));
            card.Bind(user);
            cards.Add(user.Id, card);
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
