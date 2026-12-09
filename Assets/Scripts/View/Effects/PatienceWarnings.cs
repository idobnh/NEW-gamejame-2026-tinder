using System.Collections.Generic;
using Jam.Core;
using UnityEngine;

namespace Jam.View
{
    /// <summary>
    /// Plays the "about to leave" sound the first time a user's patience drops below
    /// BoardConfig.warningFlashBelow. It can play again for that user only after they are refilled
    /// above the threshold.
    /// </summary>
    public sealed class PatienceWarnings : MonoBehaviour
    {
        [Tooltip("Falls back to the BoardView in the scene when empty.")]
        [SerializeField] private BoardView board;

        private readonly HashSet<int> warned = new();
        private GameState state;

        private void Awake()
        {
            if (board == null) board = FindAnyObjectByType<BoardView>();
            if (board == null)
            {
                Debug.LogError("PatienceWarnings found no BoardView.", this);
                enabled = false;
            }
        }

        private void Update()
        {
            if (board.State != state)
            {
                state = board.State;
                warned.Clear();
            }
            if (state == null || state.IsOver) return;

            float threshold = board.Config.warningFlashBelow;
            foreach (var card in board.Cards)
            {
                var user = card.User;
                if (user == null) continue;
                if (user.Patience01 >= threshold) warned.Remove(user.Id);
                else if (warned.Add(user.Id)) GameAudio.Play(SoundEvent.UserAboutToLeave);
            }
        }
    }
}
