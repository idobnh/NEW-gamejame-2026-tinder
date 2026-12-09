using System.Collections.Generic;
using Jam.Core;
using UnityEngine;

namespace Jam.View
{
    public sealed class BoardView : MonoBehaviour
    {
        [SerializeField] private BoardConfig config;
        [SerializeField] private CardView cardPrefab;
        [SerializeField] private GameManager manager;
        private readonly Dictionary<int, CardView> cards = new();
        private GameState state;
        internal GameState State => state;
        internal BoardConfig Config => config;
        internal Dictionary<int, CardView>.ValueCollection Cards => cards.Values;

        private void OnEnable()
        {
            manager.GameStarted += Connect;
            if (manager.State != null) Connect(manager.State);
        }

        private void OnDisable()
        {
            manager.GameStarted -= Connect;
            Disconnect();
        }

        private void Connect(GameState next)
        {
            Disconnect();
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
            var half = Vector2.Max(Vector2.zero, (config.boardStartSize - config.cardSize) * 0.5f);
            card.transform.localPosition = new Vector3(Random.Range(-half.x, half.x), Random.Range(-half.y, half.y));
            card.Bind(user);
            cards.Add(user.Id, card);
        }

        private void OnMatched(MatchOutcome outcome)
        {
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
