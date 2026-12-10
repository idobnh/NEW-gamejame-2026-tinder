using NUnit.Framework;
using UnityEngine;

namespace Jam.Core.Tests
{
    public class CupidTutorialTests
    {
        GameConfig config;
        GameState state;

        [SetUp]
        public void SetUp()
        {
            config = ScriptableObject.CreateInstance<GameConfig>();
            state = new GameState(config, 42);
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(config);

        [Test]
        public void GuidedOpeningHoldsEachOutcomeUntilDismissalAndKeepsTheSameRun()
        {
            state.Start(true, true);
            var reputation = state.Reputation;
            Assert.AreEqual(2, state.Users.Count);
            Assert.IsFalse(state.ShowPatience);
            state.Tick(100);
            Assert.AreEqual(1f, state.Users[0].Patience01);
            state.TryMatch(state.Users[0], state.Users[1]);
            state.Tick(100);
            Assert.AreEqual(2, state.Users.Count);
            Assert.AreEqual(TutorialStep.PerfectDialogue, state.Tutorial);
            Assert.AreEqual(reputation, state.Reputation);
            state.DismissCupid();
            Assert.AreEqual(0, state.Users.Count);
            Assert.Greater(state.Reputation, reputation);
            state.Tick(1);
            state.TryMatch(state.Users[0], state.Users[1]);
            Assert.AreEqual(TutorialStep.PartialDialogue, state.Tutorial);
            Assert.AreEqual(0, state.Stats.PartialMatches);
            state.DismissCupid();
            Assert.AreEqual(1, state.Stats.PartialMatches);
            state.Tick(1);
            Assert.AreEqual(1, state.Users.Count);
            Assert.IsTrue(state.ShowPatience);
            Assert.IsTrue(state.CanInteract, "The player can move the customer while its timer runs.");
            state.Tick(5);
            Assert.AreEqual(0f, state.Users[0].Patience01);
            Assert.AreEqual(0, state.Stats.UsersChurned);
            Assert.AreEqual(TutorialStep.ChurnDialogue, state.Tutorial);
            Assert.IsFalse(state.CanInteract, "Cupid's explanation holds the card still.");
            state.DismissCupid();
            Assert.AreEqual(TutorialStep.Play, state.Tutorial);
            Assert.AreEqual(1, state.Stats.UsersChurned);
            Assert.AreEqual(2, state.Users.Count);
            Assert.AreEqual(MatchResult.Partial, state.Preview(state.Users[0], state.Users[1]));
            Assert.AreEqual(0f, state.Elapsed);
            Assert.AreEqual(10d, state.Money);
            state.Tick(0.1f);
            Assert.AreEqual(10d, state.Money);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void BurnoutLessonIsOptionalAndQueuesOneNormalArrival(bool enabled)
        {
            config.banRepeatPairs = false;
            config.lowPatienceAfterPartialMatches = 2;
            state.Start(false, enabled);
            Assert.AreEqual(config.startingUsers, state.Users.Count);
            var a = state.SpawnUser(new[] {new Trait(Shape.Circle, TraitColor.First)});
            var b = state.SpawnUser(new[] {new Trait(Shape.Circle, TraitColor.Second)});
            state.TryMatch(a, b);
            state.TryMatch(a, b);
            Assert.AreEqual(PatienceLevel.Low, a.PatienceLevel);
            Assert.AreEqual(enabled, state.ShowingCupid);
            if (!enabled) return;
            state.Tick(100);
            Assert.AreEqual(0f, state.Elapsed);
            state.DismissCupid();
            var count = state.Users.Count;
            state.Tick(state.SpawnInterval + 0.01f);
            Assert.AreEqual(count + 1, state.Users.Count);
            Assert.AreEqual(MatchResult.Perfect, state.Preview(a, state.Users[count]));
            state.TryMatch(a, b);
            Assert.IsFalse(state.ShowingCupid);
        }
    }
}
