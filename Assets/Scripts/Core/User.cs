using System;
using System.Collections.Generic;

namespace Jam.Core
{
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

        /// <summary>Seconds of patience when full. Rolled once at spawn.</summary>
        public float PatienceDuration { get; }

        public float PatienceRemaining { get; internal set; }

        /// <summary>Partial matches this user has been in. Each one can speed up its patience drain.</summary>
        public int PartialMatches { get; internal set; }

        public float Patience01 => Math.Clamp(PatienceRemaining / PatienceDuration, 0f, 1f);

        public override string ToString() => $"User {Id} [{string.Join(", ", traits)}]";
    }
}
