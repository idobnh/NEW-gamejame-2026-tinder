using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace Jam.Core.Tests
{
    public class StartingBoardTests
    {
        GameConfig config;

        [SetUp]
        public void SetUp() => config = ScriptableObject.CreateInstance<GameConfig>();

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(config);

        [Test]
        public void Roll_StartsWithAPartialMatchAndHasTwoPartialPairs([NUnit.Framework.Range(1, 50)] int seed)
        {
            var board = StartingBoard.Roll(config, new System.Random(seed));

            Assert.That(board.Count, Is.EqualTo(config.startingUsers));
            foreach (var traits in board)
                Assert.That(traits, Has.Count.EqualTo(config.startingTraitsPerUser));
            Assert.That(MatchRules.Classify(board[0], board[1]), Is.EqualTo(MatchResult.Partial));
            Assert.That(CountPairs(board, MatchResult.Partial), Is.GreaterThanOrEqualTo(2));
        }

        [Test]
        public void Roll_TwoStartingUsersAlwaysFormAPartialMatch(
            [NUnit.Framework.Range(1, 50)] int seed,
            [NUnit.Framework.Range(1, 3)] int traitCount)
        {
            config.startingUsers = 2;
            config.startingTraitsPerUser = traitCount;
            var board = StartingBoard.Roll(config, new System.Random(seed));

            Assert.That(board.Count, Is.EqualTo(2));
            Assert.That(board[0], Has.Count.EqualTo(traitCount));
            Assert.That(board[1], Has.Count.EqualTo(traitCount));
            Assert.That(MatchRules.Classify(board[0], board[1]), Is.EqualTo(MatchResult.Partial));
        }

        [Test]
        public void Roll_SameSeedGivesTheSameBoard()
        {
            var first = StartingBoard.Roll(config, new System.Random(7));
            var second = StartingBoard.Roll(config, new System.Random(7));

            for (var i = 0; i < first.Count; i++)
                Assert.That(second[i], Is.EqualTo(first[i]));
        }

        static int CountPairs(IReadOnlyList<IReadOnlyList<Trait>> board, MatchResult result)
        {
            var count = 0;
            for (var i = 0; i < board.Count; i++)
                for (var j = i + 1; j < board.Count; j++)
                    if (MatchRules.Classify(board[i], board[j]) == result)
                        count++;
            return count;
        }
    }
}
