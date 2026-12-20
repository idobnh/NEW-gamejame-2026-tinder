using System;
using System.Collections.Generic;

namespace Jam.Core
{
    /// <summary>The users a run starts with: the first two form a partial match.</summary>
    public static class StartingBoard
    {
        const int MinPartialPairs = 2;
        const int MaxRerolls = 100;

        /// <summary>One trait list per starting user.</summary>
        public static IReadOnlyList<IReadOnlyList<Trait>> Roll(GameConfig config, Random random)
        {
            var board = new List<Trait>[config.startingUsers];
            board[0] = random.RollTraits(config.startingTraitsPerUser);
            board[1] = PartialPartner(board[0], random);
            int requiredPairs = Math.Min(MinPartialPairs, board.Length * (board.Length - 1) / 2);

            for (var attempt = 0; attempt < MaxRerolls; attempt++)
            {
                for (var i = 2; i < board.Length; i++)
                    board[i] = random.RollTraits(config.startingTraitsPerUser);
                if (CountPartialPairs(board) >= requiredPairs)
                    break;
            }

            return board;
        }

        static List<Trait> PartialPartner(List<Trait> first, Random random)
        {
            var partner = new List<Trait>(first.Count);
            // One-symbol cards can share either colour or shape. For larger sets,
            // changing the colour keeps their symbols shared without copying the whole set.
            bool changeColour = first.Count > 1 || random.Next(2) == 0;
            int offset = random.Next(1, 3);
            foreach (var trait in first)
                partner.Add(changeColour
                    ? new Trait(trait.Shape, (TraitColor)(((int)trait.Color + offset) % 3))
                    : new Trait((Shape)(((int)trait.Shape + offset) % 3), trait.Color));
            return partner;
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
