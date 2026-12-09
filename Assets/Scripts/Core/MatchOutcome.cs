namespace Jam.Core
{
    public enum MatchResult { Perfect, Partial, Bad }

    public readonly struct MatchOutcome
    {
        public readonly User A;
        public readonly User B;
        public readonly MatchResult Result;

        /// <summary>The trait A gained. Partial matches only; null if A was already at the cap.</summary>
        public readonly Trait? TraitAddedToA;

        /// <summary>The trait B gained. Partial matches only; null if B was already at the cap.</summary>
        public readonly Trait? TraitAddedToB;

        internal MatchOutcome(User a, User b, MatchResult result, Trait? traitAddedToA, Trait? traitAddedToB)
        {
            A = a;
            B = b;
            Result = result;
            TraitAddedToA = traitAddedToA;
            TraitAddedToB = traitAddedToB;
        }
    }

    /// <summary>Counts shown in the game-over breakdown.</summary>
    public sealed class RunStats
    {
        public int PerfectMatches { get; internal set; }
        public int PartialMatches { get; internal set; }
        public int BadMatches { get; internal set; }
        public int UsersChurned { get; internal set; }
        public int PeakUsers { get; internal set; }
        public int UsersReachedMaxTraits { get; internal set; }
    }
}
