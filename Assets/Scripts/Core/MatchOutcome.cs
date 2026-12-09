namespace Jam.Core
{
    public enum MatchResult { Perfect, Partial, Bad }

    public readonly struct MatchOutcome
    {
        public readonly User A;
        public readonly User B;
        public readonly MatchResult Result;

        internal MatchOutcome(User a, User b, MatchResult result)
        {
            A = a;
            B = b;
            Result = result;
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

        /// <summary>Users who have arrived in this run, the starting board included.</summary>
        public int Arrivals { get; internal set; }
    }
}
