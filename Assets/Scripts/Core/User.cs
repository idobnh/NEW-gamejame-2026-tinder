using System;
using System.Collections.Generic;

namespace Jam.Core
{
    /// <summary>
    /// How worn out a user is. Partial matches move a user down a level; each level has its own
    /// drain speed (GameConfig) and its own patience bar colour.
    /// </summary>
    public enum PatienceLevel { High, Mid, Low }

    /// <summary>One person using the app: a card on the board.</summary>
    public sealed class User
    {
        /// <summary>The most traits a user can have.</summary>
        public const int MaxTraits = 3;

        readonly List<Trait> traits = new List<Trait>(MaxTraits);

        internal User(int id, IEnumerable<Trait> startingTraits, float patienceDuration)
        {
            Id = id;
            traits.AddRange(startingTraits);
            PatienceDuration = patienceDuration;
            PatienceRemaining = patienceDuration;
        }

        public int Id { get; }
        public IReadOnlyList<Trait> Traits => traits;

        /// <summary>The card's colour: every trait on a card has the same one.</summary>
        public TraitColor Color => traits[0].Color;

        /// <summary>Seconds of patience when full. Rolled once at spawn.</summary>
        public float PatienceDuration { get; }

        public float PatienceRemaining { get; internal set; }

        /// <summary>Partial matches this user has been in.</summary>
        public int PartialMatches { get; internal set; }

        /// <summary>Set from PartialMatches by the GameState. Decides how fast patience drains.</summary>
        public PatienceLevel PatienceLevel { get; internal set; }

        public float Patience01 => Math.Clamp(PatienceRemaining / PatienceDuration, 0f, 1f);

        /// <summary>Seconds left of the chat a partial match starts. 0 when not chatting.</summary>
        public float ChatRemaining { get; internal set; }

        /// <summary>Length of the current or last chat, in seconds.</summary>
        public float ChatDuration { get; internal set; }

        /// <summary>Chatting after a partial match: can't be dragged or matched, and patience doesn't drain.</summary>
        public bool IsChatting => ChatRemaining > 0f;

        /// <summary>How far through the chat: 0 as it starts, 1 once it is over.</summary>
        public float Chat01 => ChatDuration > 0f ? 1f - Math.Clamp(ChatRemaining / ChatDuration, 0f, 1f) : 1f;

        public override string ToString() => $"User {Id} [{string.Join(", ", traits)}]";
    }
}
