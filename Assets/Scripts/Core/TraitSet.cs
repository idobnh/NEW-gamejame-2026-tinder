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

        static readonly Shape[] Shapes = (Shape[])Enum.GetValues(typeof(Shape));
        static readonly TraitColor[] Colors = (TraitColor[])Enum.GetValues(typeof(TraitColor));

        /// <summary>
        /// A card's traits: one colour, picked evenly, and <paramref name="count"/> different shapes
        /// in it, picked evenly (at most one of each shape). With one trait, each of the 9 is equally likely.
        /// </summary>
        public static List<Trait> RollTraits(this Random random, int count)
        {
            count = Math.Min(count, Shapes.Length);
            var color = random.Pick(Colors);
            var shapes = new List<Shape>(Shapes);
            var traits = new List<Trait>(count);
            while (traits.Count < count)
            {
                var shape = random.Pick(shapes);
                shapes.Remove(shape);
                traits.Add(new Trait(shape, color));
            }
            return traits;
        }
    }
}
