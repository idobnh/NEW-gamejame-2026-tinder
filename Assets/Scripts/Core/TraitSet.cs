using System;
using System.Collections.Generic;

namespace Jam.Core
{
    /// <summary>
    /// Set operations on a user's traits. A trait list never holds the same trait twice,
    /// so these treat it as a set and ignore order.
    /// </summary>
    public static class TraitSet
    {
        public static bool Contains(this IReadOnlyList<Trait> traits, Trait trait)
        {
            for (var i = 0; i < traits.Count; i++)
                if (traits[i] == trait)
                    return true;
            return false;
        }

        /// <summary>Every trait of <paramref name="traits"/> is also in <paramref name="other"/>.</summary>
        public static bool IsSubsetOf(this IReadOnlyList<Trait> traits, IReadOnlyList<Trait> other)
        {
            for (var i = 0; i < traits.Count; i++)
                if (!other.Contains(traits[i]))
                    return false;
            return true;
        }

        /// <summary>Same traits, in any order.</summary>
        public static bool SetEquals(this IReadOnlyList<Trait> traits, IReadOnlyList<Trait> other) =>
            traits.Count == other.Count && traits.IsSubsetOf(other);

        /// <summary>The traits in <paramref name="from"/> that <paramref name="traits"/> doesn't have.</summary>
        public static List<Trait> Missing(this IReadOnlyList<Trait> traits, IReadOnlyList<Trait> from)
        {
            var missing = new List<Trait>(from.Count);
            for (var i = 0; i < from.Count; i++)
                if (!traits.Contains(from[i]))
                    missing.Add(from[i]);
            return missing;
        }

        /// <summary>The traits of the nine that <paramref name="traits"/> doesn't have.</summary>
        public static List<Trait> Missing(this IReadOnlyList<Trait> traits) => traits.Missing(Trait.All);
    }

    /// <summary>
    /// Random picks for the rules. Always the run's seeded <see cref="Random"/>, never
    /// UnityEngine.Random, so a seed reproduces a run.
    /// </summary>
    static class TraitRandom
    {
        public static T Pick<T>(this Random random, IReadOnlyList<T> items) => items[random.Next(items.Count)];

        /// <summary><paramref name="count"/> different traits, picked evenly.</summary>
        public static List<Trait> RollTraits(this Random random, int count)
        {
            var traits = new List<Trait>(count);
            while (traits.Count < count)
                traits.Add(random.Pick(traits.Missing()));
            return traits;
        }
    }
}
