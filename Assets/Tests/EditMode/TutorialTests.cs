using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Jam.Core.Tests
{
    /// <summary>Mr. Love's tutorial: each board, what its moment shows, the order, and the way into normal play.</summary>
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
            // Past Mr. Love's introduction: most tests start at the first board.
            tutorial.Dismiss();
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(config);

        /// <summary>Plays the run as the GameManager does: nothing moves while the tutorial holds it.</summary>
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

        /// <summary>Matches the board's only pair and lets the moment come.</summary>
        (User, User) MatchTheOnlyPair()
        {
            Assert.That(state.Users, Has.Count.EqualTo(2));
            var (a, b) = (state.Users[0], state.Users[1]);
            Assert.That(state.TryMatch(a, b), Is.Not.Null);
            Play(config.cupidDelaySeconds + 0.2f);
            return (a, b);
        }

        /// <summary>Moves on, and waits for the next board to be dealt once the last one's cards have gone.</summary>
        void DismissAndWait()
        {
            tutorial.Dismiss();
            Play(config.tutorialNextBoardSeconds + 0.15f);
        }

        /// <summary>Seconds until the out-of-time board's customer walks out, and a little more.</summary>
        float RunsOut => config.tutorialOutOfTimeSeconds / config.highPatienceDrain + 0.5f;

        void PlayToOutOfTime()
        {
            MatchTheOnlyPair();
            DismissAndWait();
        }

        void PlayToPartial()
        {
            PlayToOutOfTime();
            Play(RunsOut);
            DismissAndWait();
        }

        void PlayToFreePlay()
        {
            PlayToPartial();
            MatchTheOnlyPair();
            tutorial.Dismiss();
            DismissAndWait();
        }

        static bool SameColour(User a, User b) => a.Color == b.Color;
        static bool SameShape(User a, User b) => a.Traits[0].Shape == b.Traits[0].Shape;

        [Test]
        public void Begin_MrLoveIntroducesHimselfOnAnEmptyBoard_ThenThePerfectPairIsDealt()
        {
            var fresh = new GameState(config, seed: 7);
            var intro = new Tutorial(fresh, config);
            intro.Begin();

            Assert.That(intro.Current, Is.EqualTo(Tutorial.Board.Intro));
            Assert.That(intro.Showing, Is.EqualTo(TutorialMoment.Intro));
            Assert.That(intro.Spotlight, Is.Empty);
            Assert.That(fresh.Users, Is.Empty);
            Assert.That(fresh.IsHeld && !fresh.CanInteract, Is.True);
            Assert.That(intro.ShowCounters, Is.False, "the counters come with his punchline");

            intro.Dismiss();

            Assert.That(intro.Current, Is.EqualTo(Tutorial.Board.Perfect));
            Assert.That(intro.ShowCounters, Is.True);
            Assert.That(fresh.IsHeld, Is.False);
            Assert.That(fresh.Users, Has.Count.EqualTo(2));
            Assert.That(fresh.Preview(fresh.Users[0], fresh.Users[1]), Is.EqualTo(MatchResult.Perfect));
        }

        [Test]
        public void TheOrder_GainARating_LoseOne_MakeMoney_ThenPatience_ThenTheShift()
        {
            var fresh = new GameState(config, seed: 3);
            var run = new Tutorial(fresh, config);
            var finished = 0;
            run.OpeningFinished += () => finished++;
            var seen = new List<TutorialMoment>();
            void Note()
            {
                if (run.IsShowing && (seen.Count == 0 || seen[^1] != run.Showing)) seen.Add(run.Showing);
            }
            void Wait(float seconds)
            {
                for (float t = 0f; t < seconds && !fresh.IsHeld; t += 0.1f)
                {
                    fresh.Tick(0.1f);
                    run.Tick(0.1f);
                }
                Note();
            }

            run.Begin();
            Note();
            // A prompt player: matches every pair at once and presses on at once.
            for (int i = 0; i < 20 && run.Current != Tutorial.Board.FreePlay; i++)
            {
                if (run.IsShowing)
                {
                    run.Dismiss();
                    Note();
                }
                else if (fresh.Users.Count == 2 && run.AwaitsMatch)
                    fresh.TryMatch(fresh.Users[0], fresh.Users[1]);
                Wait(config.tutorialOutOfTimeSeconds + 2f);
            }

            Assert.That(seen, Is.EqualTo(new[]
            {
                TutorialMoment.Intro, TutorialMoment.PerfectMatch, TutorialMoment.OutOfTime,
                TutorialMoment.PartialMatch, TutorialMoment.Patience,
            }));
            Assert.That(run.Current, Is.EqualTo(Tutorial.Board.FreePlay));
            Assert.That(finished, Is.EqualTo(1));
        }

        [Test]
        public void PerfectBoard_OneIdenticalPair_NothingDrainsNobodyArrives()
        {
            Assert.That(tutorial.AwaitsMatch, Is.True);
            Assert.That(state.Users.All(user => user.Traits.Count == 1));
            Assert.That(state.Users.Select(user => user.Traits[0]),
                Is.EqualTo(new[] { new Trait(Shape.Triangle, TraitColor.First), new Trait(Shape.Triangle, TraitColor.First) }),
                "two blue diamonds, as the MATCH page draws them");
            Assert.That(state.Reputation, Is.LessThan(state.MaxReputation), "room for the perfect match to raise it");

            Play(60f);

            Assert.That(state.Users, Has.Count.EqualTo(2), "nobody arrives");
            Assert.That(state.Users.All(user => user.Patience01 == 1f), "patience doesn't drain");
            Assert.That(state.Elapsed, Is.Zero, "the run's clock waits for the shift");
            Assert.That(state.Stats.Arrivals, Is.Zero, "the tutorial's cards aren't arrivals");
        }

        [Test]
        public void PerfectMatch_FreezesAtOnce_WithTheReputationItWasBefore()
        {
            var reputation = state.Reputation;
            var (a, b) = MatchTheOnlyPair();

            Assert.That(tutorial.Showing, Is.EqualTo(TutorialMoment.PerfectMatch));
            Assert.That(tutorial.Spotlight, Is.EquivalentTo(new[] { a, b }), "the pair that just left");
            Assert.That(state.Reputation, Is.GreaterThan(reputation));
            Assert.That(tutorial.ReputationBefore, Is.EqualTo(reputation), "the star flies in on continue");
            Assert.That(state.IsHeld, Is.True);
            state.SetPaused(true);
            Assert.That(state.IsPaused, Is.False, "pause is ignored while held");
        }

        [Test]
        public void OutOfTimeBoard_OneCustomerAlone_WalksOutWhenTheirPatienceRunsOut_AndAStarGoes()
        {
            PlayToOutOfTime();

            Assert.That(tutorial.Current, Is.EqualTo(Tutorial.Board.OutOfTime));
            Assert.That(tutorial.AwaitsMatch, Is.False);
            Assert.That(state.Users, Has.Count.EqualTo(1), "alone: nobody to match them with");
            var user = state.Users[0];
            Assert.That(user.PatienceDuration, Is.EqualTo(config.tutorialOutOfTimeSeconds));
            Assert.That(user.Patience01, Is.EqualTo(1f).Within(0.05f));
            var reputation = state.Reputation;

            Play(config.tutorialOutOfTimeSeconds * 0.8f);
            Assert.That(tutorial.IsShowing, Is.False);
            Assert.That(user.Patience01, Is.LessThan(0.5f), "it drains");

            Play(config.tutorialOutOfTimeSeconds * 0.2f + 0.5f);
            Assert.That(tutorial.Showing, Is.EqualTo(TutorialMoment.OutOfTime));
            Assert.That(tutorial.Spotlight, Is.EqualTo(new[] { user }), "the one who walked out");
            Assert.That(state.Reputation, Is.EqualTo(reputation - config.churnReputationLoss));
            Assert.That(tutorial.ReputationBefore, Is.EqualTo(reputation), "the star breaks off on the press");
            Assert.That(state.Stats.UsersChurned, Is.EqualTo(1));
        }

        [Test]
        public void PartialBoard_SameColourOtherShape_FullPatienceThatDoesntDrain_AndTheMatchMakesMoney()
        {
            PlayToPartial();

            Assert.That(tutorial.Current, Is.EqualTo(Tutorial.Board.Partial));
            Assert.That(tutorial.AwaitsMatch, Is.True);
            var (a, b) = (state.Users[0], state.Users[1]);
            Assert.That(SameColour(a, b) && !SameShape(a, b), Is.True);
            Assert.That(new[] { a.Traits[0], b.Traits[0] },
                Is.EqualTo(new[] { new Trait(Shape.Triangle, TraitColor.Third), new Trait(Shape.Circle, TraitColor.Third) }),
                "a pink diamond and a pink circle, as the page's \"same color\" row");
            Play(5f);
            Assert.That(a.Patience01, Is.EqualTo(1f), "nothing drains");

            var money = state.Money;
            MatchTheOnlyPair();

            Assert.That(tutorial.Showing, Is.EqualTo(TutorialMoment.PartialMatch));
            Assert.That(tutorial.Spotlight, Is.EquivalentTo(new[] { a, b }));
            Assert.That(state.Money, Is.GreaterThan(money));
            Assert.That(tutorial.MoneyBefore, Is.EqualTo(money), "the bill flies in on continue");
            Assert.That(a.PatienceLevel, Is.EqualTo(PatienceLevel.Mid), "and it cost them a level (the next moment)");
        }

        [Test]
        public void PartialMatch_GoesStraightOnToPatience_SamePairSameHold_ThenTheShift()
        {
            var finished = 0;
            tutorial.OpeningFinished += () => finished++;
            PlayToPartial();
            var (a, b) = MatchTheOnlyPair();
            var money = tutorial.MoneyBefore;

            tutorial.Dismiss();

            Assert.That(tutorial.Showing, Is.EqualTo(TutorialMoment.Patience));
            Assert.That(tutorial.Spotlight, Is.EquivalentTo(new[] { a, b }), "the same pair");
            Assert.That(state.IsHeld, Is.True, "the same hold");
            Assert.That(tutorial.MoneyBefore, Is.EqualTo(money));
            Assert.That(finished, Is.Zero);

            tutorial.Dismiss();
            Assert.That(tutorial.IsShowing, Is.False);
            Assert.That(state.IsHeld, Is.False);
            Assert.That(state.Users, Is.Empty, "the pair leaves at once");
            Play(config.tutorialNextBoardSeconds + 0.15f);

            Assert.That(tutorial.Current, Is.EqualTo(Tutorial.Board.FreePlay));
            Assert.That(tutorial.OnLadder, Is.False);
            Assert.That(finished, Is.EqualTo(1));
            Assert.That(state.Users, Has.Count.EqualTo(config.startingUsers));
            Assert.That(state.Stats.Arrivals, Is.EqualTo(config.startingUsers), "only the shift's cards count");
            Play(config.initialSpawnInterval + 0.5f);
            Assert.That(state.Elapsed, Is.GreaterThan(0f));
            Assert.That(state.Stats.Arrivals, Is.GreaterThan(config.startingUsers), "arrivals have started");
        }

        [Test]
        public void EveryMoment_WaitsForThePlayer_HoweverLongTheyTake()
        {
            var fresh = new GameState(config, seed: 11);
            var run = new Tutorial(fresh, config);
            run.Begin();
            var waited = new List<TutorialMoment>();
            for (int i = 0; i < 40 && run.Current != Tutorial.Board.FreePlay; i++)
            {
                if (run.IsShowing)
                {
                    var showing = run.Showing;
                    var patience = fresh.Users.Select(user => user.PatienceRemaining).ToArray();
                    var elapsed = fresh.Elapsed;
                    // A minute without a press: nothing moves on by itself.
                    for (int tick = 0; tick < 600; tick++)
                    {
                        fresh.Tick(0.1f);
                        run.Tick(0.1f);
                    }
                    Assert.That(run.Showing, Is.EqualTo(showing), showing.ToString());
                    Assert.That(fresh.IsHeld, Is.True, showing.ToString());
                    Assert.That(fresh.Users.Select(user => user.PatienceRemaining), Is.EqualTo(patience), showing.ToString());
                    Assert.That(fresh.Elapsed, Is.EqualTo(elapsed), showing.ToString());
                    waited.Add(showing);
                    run.Dismiss();
                }
                else if (fresh.Users.Count == 2 && run.AwaitsMatch)
                    fresh.TryMatch(fresh.Users[0], fresh.Users[1]);
                for (float t = 0f; t < config.tutorialOutOfTimeSeconds + 2f && !fresh.IsHeld; t += 0.1f)
                {
                    fresh.Tick(0.1f);
                    run.Tick(0.1f);
                }
            }
            Assert.That(waited, Is.EqualTo(new[]
            {
                TutorialMoment.Intro, TutorialMoment.PerfectMatch, TutorialMoment.OutOfTime,
                TutorialMoment.PartialMatch, TutorialMoment.Patience,
            }));
        }

        [Test]
        public void EverySeed_DealsBoardsThatTeachOneRuleEach()
        {
            for (int seed = 1; seed <= 40; seed++)
            {
                var run = new GameState(config, seed);
                var tutorialRun = new Tutorial(run, config);
                tutorialRun.Begin();
                tutorialRun.Dismiss();

                var (a, b) = (run.Users[0], run.Users[1]);
                Assert.That(SameColour(a, b) && SameShape(a, b), Is.True, $"seed {seed}: perfect");
                Assert.That(a.Traits[0], Is.EqualTo(Tutorial.PerfectExample), $"seed {seed}: the page's example");
                run.TryMatch(a, b);
                tutorialRun.Tick(0.1f);
                tutorialRun.Dismiss();
                for (int i = 0; i < 200 && tutorialRun.Current == Tutorial.Board.Perfect; i++)
                {
                    run.Tick(0.1f);
                    tutorialRun.Tick(0.1f);
                }
                Assert.That(tutorialRun.Current, Is.EqualTo(Tutorial.Board.OutOfTime), $"seed {seed}");
                Assert.That(run.Users, Has.Count.EqualTo(1), $"seed {seed}: alone");

                for (int i = 0; i < 200 && !tutorialRun.IsShowing; i++)
                {
                    run.Tick(0.1f);
                    tutorialRun.Tick(0.1f);
                }
                tutorialRun.Dismiss();
                for (int i = 0; i < 200 && tutorialRun.Current == Tutorial.Board.OutOfTime; i++)
                {
                    run.Tick(0.1f);
                    tutorialRun.Tick(0.1f);
                }
                Assert.That(tutorialRun.Current, Is.EqualTo(Tutorial.Board.Partial), $"seed {seed}");
                (a, b) = (run.Users[0], run.Users[1]);
                Assert.That(SameColour(a, b) && !SameShape(a, b), Is.True, $"seed {seed}: same colour, another shape");
                Assert.That(new[] { a.Traits[0], b.Traits[0] }, Is.EqualTo(Tutorial.PartialExample), $"seed {seed}: the page's example");
                Assert.That(run.Preview(a, b), Is.EqualTo(MatchResult.Partial), $"seed {seed}");
            }
        }

        [Test]
        public void FreePlay_MatchesOfEveryKindPlayOnWithoutAMoment()
        {
            PlayToFreePlay();
            foreach (var result in new[] { MatchResult.Bad, MatchResult.Partial, MatchResult.Perfect })
            {
                var (a, b) = FindPair(result);
                state.TryMatch(a, b);
                Play(config.cupidDelaySeconds + 0.5f);
                Assert.That(tutorial.IsShowing, Is.False, result.ToString());
            }
            state.SpawnUser(new[] { new Trait(Shape.Circle, TraitColor.First), new Trait(Shape.Square, TraitColor.First) });
            Play(2f);
            Assert.That(tutorial.IsShowing, Is.False, "no lesson for customers with more shapes");
        }

        [Test]
        public void Skip_MidTutorial_ClearsTheBoardAndStartsTheShift_AndNothingMoreShows()
        {
            var finished = false;
            tutorial.OpeningFinished += () => finished = true;
            MatchTheOnlyPair();

            tutorial.Skip();

            Assert.That(finished, Is.True);
            Assert.That(tutorial.IsShowing, Is.False);
            Assert.That(tutorial.Current, Is.EqualTo(Tutorial.Board.FreePlay));
            Assert.That(tutorial.ShowCounters, Is.True);
            Assert.That(state.Users, Has.Count.EqualTo(config.startingUsers));
            Assert.That(state.IsHeld, Is.False);

            var (a, b) = FindPair(MatchResult.Partial);
            state.TryMatch(a, b);
            Play(2f);
            Assert.That(tutorial.IsShowing, Is.False);
        }

        /// <summary>A pair on the board with this result, adding users until there is one.</summary>
        (User, User) FindPair(MatchResult result)
        {
            for (int tries = 0; tries < 200; tries++)
            {
                foreach (var a in state.Users)
                    foreach (var b in state.Users)
                        if (a != b && !a.IsChatting && !b.IsChatting && state.Preview(a, b) == result)
                            return (a, b);
                state.DebugSpawn();
            }
            Assert.Fail($"No {result} pair on the board.");
            return default;
        }
    }
}
