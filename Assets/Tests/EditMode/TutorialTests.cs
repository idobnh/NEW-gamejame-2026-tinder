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
            tutorial.Dismiss();
            Play(config.partialMatchChatSeconds + config.tutorialAfterChatSeconds + 0.5f);
            Play(config.tutorialPatienceSeconds + 2f);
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

            tutorial.Dismiss();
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
            tutorial.Dismiss();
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
        public void FreePlay_TheFirstImpatientCustomerIsExplained_AfterTheirChat()
        {
            PlayToFreePlay();
            var (a, b) = FindPair(MatchResult.Partial);

            state.TryMatch(a, b);
            Play(config.partialMatchChatSeconds - 0.5f);
            Assert.That(tutorial.IsSpeaking, Is.False);
            Play(config.cupidDelaySeconds + 1f);

            Assert.That(tutorial.Speaking, Is.EqualTo(CupidLine.Impatient));
            Assert.That(tutorial.Spotlight, Has.Count.EqualTo(1));
            Assert.That(tutorial.Spotlight[0].PatienceLevel, Is.Not.EqualTo(PatienceLevel.High));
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
