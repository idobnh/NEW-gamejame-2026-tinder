using System;
using System.Collections.Generic;

namespace Jam.Core
{
    /// <summary>The matching rule from Docs/DESIGN-DECISIONS.md, "Matching".</summary>
    public static class MatchRules
    {
        /// <summary>What matching these two trait sets gives. Pure and symmetric.</summary>
        public static MatchResult Classify(IReadOnlyList<Trait> a, IReadOnlyList<Trait> b)
        {
            if (a.SetEquals(b))
                return MatchResult.Perfect;

            switch (Math.Abs(a.Count - b.Count))
            {
                case 0:
                    return LeftoversMatch(a, b) ? MatchResult.Partial : MatchResult.Bad;
                case 1:
                    var smaller = a.Count < b.Count ? a : b;
                    var larger = a.Count < b.Count ? b : a;
                    return smaller.IsSubsetOf(larger) ? MatchResult.Partial : MatchResult.Bad;
                default:
                    return MatchResult.Bad;
            }
        }

        /// <summary>
        /// For sets of equal size: all traits but one are shared, and the one left over on each side
        /// shares a shape or a colour with the other.
        /// </summary>
        static bool LeftoversMatch(IReadOnlyList<Trait> a, IReadOnlyList<Trait> b)
        {
            var onlyInA = b.Missing(a);
            var onlyInB = a.Missing(b);
            if (onlyInA.Count != 1 || onlyInB.Count != 1)
                return false;
            var x = onlyInA[0];
            var y = onlyInB[0];
            return x.Shape == y.Shape || x.Color == y.Color;
        }
    }
}
