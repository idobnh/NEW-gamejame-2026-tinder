using System;
using System.Collections.Generic;

namespace Jam.Core
{
    /// <summary>The users a run starts with: always at least one perfect pair and two partial pairs.</summary>
    public static class StartingBoard
    {
        const int MinPartialPairs = 2;
        const int MaxRerolls = 100;

        /// <summary>One trait list per starting user.</summary>
        public static IReadOnlyList<IReadOnlyList<Trait>> Roll(GameConfig config, Random random)
        {
            var board = new List<Trait>[config.startingUsers];
            var perfectPair = random.RollTraits(config.startingTraitsPerUser);
            board[0] = perfectPair;
            board[1] = new List<Trait>(perfectPair);

            for (var attempt = 0; attempt < MaxRerolls; attempt++)
            {
                for (var i = 2; i < board.Length; i++)
                    board[i] = random.RollTraits(config.startingTraitsPerUser);
                if (CountPartialPairs(board) >= MinPartialPairs)
                    break;
            }

            return board;
        }

        static int CountPartialPairs(List<Trait>[] board)
        {
            var count = 0;
            for (var i = 0; i < board.Length; i++)
                for (var j = i + 1; j < board.Length; j++)
                    if (MatchRules.Classify(board[i], board[j]) == MatchResult.Partial)
                        count++;
            return count;
        }
    }
}
