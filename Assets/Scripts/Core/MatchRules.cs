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
            return ShareAShapeOrColour(a, b) ? MatchResult.Partial : MatchResult.Bad;
        }

        /// <summary>
        /// Some trait on one card has the same shape or the same colour as some trait on the other,
        /// whatever the trait counts. Every card has one colour, so this is "same colour, or a
        /// symbol in common".
        /// </summary>
        static bool ShareAShapeOrColour(IReadOnlyList<Trait> a, IReadOnlyList<Trait> b)
        {
            foreach (var x in a)
                foreach (var y in b)
                    if (x.Shape == y.Shape || x.Color == y.Color)
                        return true;
            return false;
        }
    }
}
