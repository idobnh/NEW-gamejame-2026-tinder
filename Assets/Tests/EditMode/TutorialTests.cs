using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Jam.Core.Tests
{
    public class TutorialTests
    {
        GameConfig config;
        GameState state;
        Tutorial tutorial;

        [SetUp]
        public void SetUp()
        {
            config = ScriptableObject.CreateInstance<GameConfig>();
            state = new GameState(config, seed: 7);
            tutorial = new Tutorial(state, config);
            tutorial.Begin();
            // Past Cupid's introduction: most tests start at the first scene.
            tutorial.Dismiss();
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(config);

        /// <summary>Plays the run as the GameManager does: nothing moves while Cupid holds it.</summary>
        void Play(float seconds, float step = 0.1f)
        {
            for (float t = 0f; t < seconds; t += step)
            {
                if (state.IsHeld)
                    return;
                state.Tick(step);
                tutorial.Tick(step);
            }
        }

        MatchOutcome? MatchTheOnlyPair()
        {
            Assert.That(state.Users, Has.Count.EqualTo(2));
            return state.TryMatch(state.Users[0], state.Users[1]);
        }

        void PlayToFreePlay()
        {
            MatchTheOnlyPair();
            Play(2f);
            tutorial.Dismiss();
            MatchTheOnlyPair();
            Play(1f);
            DismissBothPartialLessons();
            Play(config.partialMatchChatSeconds + config.tutorialAfterChatSeconds + 0.5f);
            Play(config.tutorialPatienceSeconds + 2f);
            tutorial.Dismiss();
        }

        /// <summary>The money lesson, then the patience lesson that follows it at once.</summary>
        void DismissBothPartialLessons()
        {
            tutorial.Dismiss();
            tutorial.Dismiss();
        }

        [Test]
        public void Begin_CupidIntroducesHimselfOnAnEmptyBoard_ThenThePerfectPairArrives()
        {
            var fresh = new GameState(config, seed: 7);
            var intro = new Tutorial(fresh, config);
            intro.Begin();

            Assert.That(intro.Current, Is.EqualTo(Tutorial.Scene.Intro));
            Assert.That(intro.Speaking, Is.EqualTo(CupidLine.Intro));
            Assert.That(intro.Spotlight, Is.Empty);
            Assert.That(fresh.Users, Is.Empty);
            Assert.That(fresh.IsHeld, Is.True);
            Assert.That(intro.ShowMoney || intro.ShowPatience, Is.False);

            intro.Dismiss();

            Assert.That(intro.Current, Is.EqualTo(Tutorial.Scene.PerfectMatch));
            Assert.That(fresh.IsHeld, Is.False);
            Assert.That(fresh.Users, Has.Count.EqualTo(2));
            Assert.That(fresh.Preview(fresh.Users[0], fresh.Users[1]), Is.EqualTo(MatchResult.Perfect));
        }

        [Test]
        public void Begin_ShowsOnePerfectPair_WithNoPatienceAndNoArrivals()
        {
            Assert.That(tutorial.Current, Is.EqualTo(Tutorial.Scene.PerfectMatch));
            Assert.That(state.Users, Has.Count.EqualTo(2));
            Assert.That(state.Preview(state.Users[0], state.Users[1]), Is.EqualTo(MatchResult.Perfect));
            Assert.That(tutorial.ShowPatience, Is.False);
            Assert.That(state.Reputation, Is.LessThan(state.MaxReputation), "room for the perfect match to raise it");

            Play(60f);

            Assert.That(state.Users, Has.Count.EqualTo(2), "nobody arrives");
            Assert.That(state.Users.All(user => user.Patience01 == 1f), "patience doesn't drain");
            Assert.That(state.Elapsed, Is.Zero, "the run's clock waits for normal play");
        }

        [Test]
        public void PerfectMatch_CupidSpeaksAfterTheDelay_AndHoldsTheRun()
        {
            var reputation = state.Reputation;
            Assert.That(MatchTheOnlyPair()?.Result, Is.EqualTo(MatchResult.Perfect));
            Assert.That(state.Reputation, Is.GreaterThan(reputation));
            Assert.That(tutorial.IsSpeaking, Is.False, "the match plays out first");

            Play(config.cupidDelaySeconds + 0.2f);

            Assert.That(tutorial.Speaking, Is.EqualTo(CupidLine.PerfectMatch));
            Assert.That(tutorial.Focus, Is.EqualTo(TutorialFocus.Reputation));
            Assert.That(tutorial.Spotlight, Has.Count.EqualTo(2), "the pair that just left, shown beside Cupid");
            Assert.That(state.IsHeld && !state.CanInteract, Is.True);
            state.SetPaused(true);
            Assert.That(state.IsPaused, Is.False, "pause is ignored while Cupid talks");
        }

        [Test]
        public void PartialScene_CupidSpeaksBeforeTheChat_ThenTheChatPlaysOut()
        {
            MatchTheOnlyPair();
            Play(2f);
            tutorial.Dismiss();

            Assert.That(tutorial.Current, Is.EqualTo(Tutorial.Scene.PartialMatch));
            var a = state.Users[0];
            var b = state.Users[1];
            Assert.That(state.Preview(a, b), Is.EqualTo(MatchResult.Partial));
            state.TryMatch(a, b);

            Play(config.cupidDelaySeconds + 0.2f);
            Assert.That(tutorial.Speaking, Is.EqualTo(CupidLine.PartialMatch));
            Assert.That(tutorial.Spotlight, Is.EquivalentTo(new[] { a, b }));
            Assert.That(tutorial.Focus, Is.EqualTo(TutorialFocus.Money));
            Assert.That(state.Money, Is.EqualTo((double)config.moneyPerPartialMatch));
            var chatLeft = a.ChatRemaining;
            Assert.That(chatLeft, Is.GreaterThan(config.partialMatchChatSeconds - 0.5f), "the chat waits for Cupid");
            Assert.That(tutorial.HasMoreToSay, Is.True);

            // The patience lesson follows at once, about the same pair, and the run stays held.
            tutorial.Dismiss();
            Assert.That(tutorial.Speaking, Is.EqualTo(CupidLine.Impatient));
            Assert.That(tutorial.Spotlight, Is.EquivalentTo(new[] { a, b }));
            Assert.That(tutorial.Focus, Is.EqualTo(TutorialFocus.Patience));
            Assert.That(tutorial.HasMoreToSay, Is.False);
            Assert.That(state.IsHeld, Is.True);
            Play(1f);
            Assert.That(a.ChatRemaining, Is.EqualTo(chatLeft), "the chat still waits");

            tutorial.Dismiss();
            Assert.That(tutorial.IsSpeaking, Is.False);
            Assert.That(state.IsHeld, Is.False);
            Play(config.partialMatchChatSeconds - 0.5f);
            Assert.That(a.IsChatting, Is.True);
            Assert.That(tutorial.Current, Is.EqualTo(Tutorial.Scene.PartialMatch), "the pair is still chatting");

            Play(config.tutorialAfterChatSeconds + 1f);
            Assert.That(tutorial.Current, Is.EqualTo(Tutorial.Scene.Patience));
        }

        [Test]
        public void MoneyIsHidden_UntilThePartialScene()
        {
            Assert.That(tutorial.ShowMoney, Is.False);
            MatchTheOnlyPair();
            Play(1f);
            tutorial.Dismiss();
            Assert.That(tutorial.ShowMoney, Is.True);
        }

        [Test]
        public void PatienceBarsShow_FromThePartialScene_AndTheMatchTurnsThemOrange()
        {
            Assert.That(tutorial.ShowPatience, Is.False);
            MatchTheOnlyPair();
            Play(1f);
            tutorial.Dismiss();
            Assert.That(tutorial.ShowPatience, Is.True);
            Assert.That(state.Users.All(user => user.PatienceLevel == PatienceLevel.High));

            var (a, b) = (state.Users[0], state.Users[1]);
            MatchTheOnlyPair();
            Play(1f);

            Assert.That(tutorial.Speaking, Is.EqualTo(CupidLine.PartialMatch));
            Assert.That(a.PatienceLevel, Is.EqualTo(PatienceLevel.Mid));
            Assert.That(b.PatienceLevel, Is.EqualTo(PatienceLevel.Mid));
            Assert.That(a.Patience01, Is.EqualTo(1f), "full: nothing drains yet");
        }

        [Test]
        public void PatienceScene_OneCustomerRunsOut_ThenNormalPlayStarts()
        {
            var loggedOff = new List<User>();
            state.UserLoggedOff += loggedOff.Add;
            var finished = false;
            tutorial.OpeningFinished += () => finished = true;

            MatchTheOnlyPair();
            Play(2f);
            tutorial.Dismiss();
            MatchTheOnlyPair();
            Play(1f);
            DismissBothPartialLessons();
            Play(config.partialMatchChatSeconds + config.tutorialAfterChatSeconds + 0.5f);

            Assert.That(loggedOff, Has.Count.EqualTo(2), "the partial pair leaves without a churn");
            Assert.That(tutorial.Current, Is.EqualTo(Tutorial.Scene.Patience));
            Assert.That(tutorial.ShowPatience, Is.True);
            Assert.That(state.Users, Has.Count.EqualTo(1));
            Assert.That(state.Users[0].PatienceDuration, Is.EqualTo(config.tutorialPatienceSeconds));

            var reputation = state.Reputation;
            Play(config.tutorialPatienceSeconds + 2f);
            Assert.That(tutorial.Speaking, Is.EqualTo(CupidLine.Churn));
            Assert.That(tutorial.Spotlight, Has.Count.EqualTo(1));
            Assert.That(state.Reputation, Is.EqualTo(reputation - config.churnReputationLoss));
            Assert.That(state.Stats.UsersChurned, Is.EqualTo(1));

            tutorial.Dismiss();
            Assert.That(tutorial.Current, Is.EqualTo(Tutorial.Scene.FreePlay));
            Assert.That(finished, Is.True);
            Assert.That(state.Users, Has.Count.EqualTo(config.startingUsers));

            Play(config.initialSpawnInterval + 0.5f);
            Assert.That(state.Elapsed, Is.GreaterThan(0f));
            Assert.That(state.Stats.Arrivals, Is.GreaterThan(5 + config.startingUsers), "arrivals have started");
        }

        [Test]
        public void FreePlay_TheFirstBadMatchIsExplainedOnce()
        {
            PlayToFreePlay();
            var (a, b) = FindPair(MatchResult.Bad);

            state.TryMatch(a, b);
            Play(config.cupidDelaySeconds + 0.2f);
            Assert.That(tutorial.Speaking, Is.EqualTo(CupidLine.BadMatch));
            Assert.That(tutorial.Spotlight, Is.EquivalentTo(new[] { a, b }));
            tutorial.Dismiss();

            state.TryMatch(a, b);
            Play(config.cupidDelaySeconds + 0.2f);
            Assert.That(tutorial.IsSpeaking, Is.False);
        }

        [Test]
        public void FreePlay_TheFirstCustomerWithSeveralShapesIsExplainedOnce_OnceSettled()
        {
            PlayToFreePlay();
            state.SpawnUser(new[] { new Trait(Shape.Circle, TraitColor.First) });
            Play(config.tutorialArrivalDelaySeconds + 1f);
            Assert.That(tutorial.IsSpeaking, Is.False, "one shape: nothing new");

            var picky = state.SpawnUser(new[] { new Trait(Shape.Circle, TraitColor.First), new Trait(Shape.Square, TraitColor.First) });
            Play(config.tutorialArrivalDelaySeconds - 0.3f);
            Assert.That(tutorial.IsSpeaking, Is.False, "their card is still popping in");
            Play(config.cupidDelaySeconds + 0.6f);

            Assert.That(tutorial.Speaking, Is.EqualTo(CupidLine.MultiTrait));
            Assert.That(tutorial.Spotlight, Is.EquivalentTo(new[] { picky }));
            Assert.That(tutorial.Focus, Is.EqualTo(TutorialFocus.Traits));
            Assert.That(state.IsHeld, Is.True);
            tutorial.Dismiss();
            Assert.That(state.IsHeld, Is.False);

            state.SpawnUser(new[] { new Trait(Shape.Circle, TraitColor.Second), new Trait(Shape.Triangle, TraitColor.Second) });
            Play(config.tutorialArrivalDelaySeconds + 1f);
            Assert.That(tutorial.IsSpeaking, Is.False);
        }

        [Test]
        public void FreePlay_ACustomerWithSeveralShapesWhoLeavesAtOnce_IsNotExplained_TheNextOneIs()
        {
            PlayToFreePlay();
            var first = state.SpawnUser(new[] { new Trait(Shape.Circle, TraitColor.First), new Trait(Shape.Square, TraitColor.First) });
            state.LogOff(first);
            Play(config.tutorialArrivalDelaySeconds + 1f);
            Assert.That(tutorial.IsSpeaking, Is.False);

            var next = state.SpawnUser(new[] { new Trait(Shape.Circle, TraitColor.Third), new Trait(Shape.Square, TraitColor.Third) });
            Play(config.tutorialArrivalDelaySeconds + 1f);
            Assert.That(tutorial.Speaking, Is.EqualTo(CupidLine.MultiTrait));
            Assert.That(tutorial.Spotlight, Is.EquivalentTo(new[] { next }));
        }

        [Test]
        public void FreePlay_APartialMatchBringsNoLesson()
        {
            PlayToFreePlay();
            var (a, b) = FindPair(MatchResult.Partial);

            state.TryMatch(a, b);
            Play(config.partialMatchChatSeconds + config.cupidDelaySeconds + 1f);

            Assert.That(a.PatienceLevel, Is.Not.EqualTo(PatienceLevel.High));
            Assert.That(tutorial.IsSpeaking, Is.False);
            Assert.That(state.IsHeld, Is.False);
        }

        [Test]
        public void Skip_DuringTheOpening_StartsNormalPlayAndCupidStaysQuiet()
        {
            var finished = false;
            tutorial.OpeningFinished += () => finished = true;

            tutorial.Skip();

            Assert.That(finished, Is.True);
            Assert.That(tutorial.Current, Is.EqualTo(Tutorial.Scene.FreePlay));
            Assert.That(state.Users, Has.Count.EqualTo(config.startingUsers));
            Assert.That(state.IsHeld, Is.False);

            var (a, b) = FindPair(MatchResult.Bad, allowSpawning: true);
            state.TryMatch(a, b);
            Play(2f);
            Assert.That(tutorial.IsSpeaking, Is.False);
        }

        /// <summary>A pair on the board with this result, adding users until there is one.</summary>
        (User, User) FindPair(MatchResult result, bool allowSpawning = true)
        {
            for (int tries = 0; tries < 50; tries++)
            {
                foreach (var a in state.Users)
                    foreach (var b in state.Users)
                        if (a != b && !a.IsChatting && !b.IsChatting && state.Preview(a, b) == result)
                            return (a, b);
                if (!allowSpawning)
                    break;
                state.DebugSpawn();
            }
            Assert.Fail($"No {result} pair on the board.");
            return default;
        }
    }
}
