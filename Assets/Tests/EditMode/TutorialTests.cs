using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Jam.Core.Tests
{
    /// <summary>The ladder of "Cupid's ladder": each board, what its moment shows, and the way into normal play.</summary>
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
            // Past Cupid's introduction: most tests start at the first board.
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

        /// <summary>From the first board to the walk-out board, as a prompt player would.</summary>
        void PlayToWalkOut()
        {
            MatchTheOnlyPair();
            tutorial.Dismiss();
            MatchTheOnlyPair();
            tutorial.Dismiss();
            Play(config.partialMatchChatSeconds + config.tutorialAfterChatSeconds + 0.5f);
            MatchTheOnlyPair();
            tutorial.Dismiss();
            MatchTheOnlyPair();
            tutorial.Dismiss();
        }

        void PlayToFreePlay()
        {
            PlayToWalkOut();
            Play(config.tutorialPatienceSeconds + 1f);
            tutorial.Dismiss();
        }

        static bool SameColour(User a, User b) => a.Color == b.Color;
        static bool SameShape(User a, User b) => a.Traits[0].Shape == b.Traits[0].Shape;

        [Test]
        public void Begin_CupidIntroducesHimselfOnAnEmptyBoard_ThenThePerfectPairIsDealt()
        {
            var fresh = new GameState(config, seed: 7);
            var intro = new Tutorial(fresh, config);
            intro.Begin();

            Assert.That(intro.Current, Is.EqualTo(Tutorial.Board.Intro));
            Assert.That(intro.Showing, Is.EqualTo(TutorialMoment.Intro));
            Assert.That(intro.Spotlight, Is.Empty);
            Assert.That(fresh.Users, Is.Empty);
            Assert.That(fresh.IsHeld && !fresh.CanInteract, Is.True);
            Assert.That(intro.ShowMoney || intro.ShowPatience, Is.False);

            intro.Dismiss();

            Assert.That(intro.Current, Is.EqualTo(Tutorial.Board.Perfect));
            Assert.That(fresh.IsHeld, Is.False);
            Assert.That(fresh.Users, Has.Count.EqualTo(2));
            Assert.That(fresh.Preview(fresh.Users[0], fresh.Users[1]), Is.EqualTo(MatchResult.Perfect));
        }

        [Test]
        public void PerfectBoard_OneIdenticalPair_NoBarsNoMoneyNoDrainNoArrivals()
        {
            Assert.That(tutorial.AwaitsMatch, Is.True);
            Assert.That(state.Users.All(user => user.Traits.Count == 1));
            Assert.That(tutorial.ShowPatience || tutorial.ShowMoney, Is.False);
            Assert.That(state.Reputation, Is.LessThan(state.MaxReputation), "room for the perfect match to raise it");

            Play(60f);

            Assert.That(state.Users, Has.Count.EqualTo(2), "nobody arrives");
            Assert.That(state.Users.All(user => user.Patience01 == 1f), "patience doesn't drain");
            Assert.That(state.Elapsed, Is.Zero, "the run's clock waits for the shift");
            Assert.That(state.Stats.Arrivals, Is.Zero, "the ladder's cards aren't arrivals");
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
        public void ColourPartialBoard_SameColourOtherShape_BarsHalfFull_AndTheMatchCostsALevel()
        {
            MatchTheOnlyPair();
            tutorial.Dismiss();

            Assert.That(tutorial.Current, Is.EqualTo(Tutorial.Board.ColourPartial));
            var (a, b) = (state.Users[0], state.Users[1]);
            Assert.That(SameColour(a, b) && !SameShape(a, b), Is.True);
            Assert.That(tutorial.ShowPatience, Is.True);
            Assert.That(tutorial.ShowMoney, Is.False, "money comes with the first partial match");
            Assert.That(a.Patience01, Is.EqualTo(config.tutorialPartialPatience).Within(1e-4f));
            Play(5f);
            Assert.That(a.Patience01, Is.EqualTo(config.tutorialPartialPatience).Within(1e-4f), "nothing drains yet");

            MatchTheOnlyPair();

            Assert.That(tutorial.Showing, Is.EqualTo(TutorialMoment.PartialMatch));
            Assert.That(tutorial.ShowMoney, Is.True);
            Assert.That(tutorial.PatienceBefore, Is.EqualTo(new[] { config.tutorialPartialPatience, config.tutorialPartialPatience }).Within(1e-4f));
            Assert.That(a.Patience01, Is.EqualTo(1f), "refilled");
            Assert.That(a.PatienceLevel, Is.EqualTo(PatienceLevel.Mid), "and a level down");
            Assert.That(tutorial.MoneyBefore, Is.EqualTo(state.Money - config.moneyPerPartialMatch));
        }

        [Test]
        public void ColourPartial_TheChatPlaysOut_ThenTheShapePartialIsDealt()
        {
            MatchTheOnlyPair();
            tutorial.Dismiss();
            var (a, _) = MatchTheOnlyPair();
            var loggedOff = new List<User>();
            state.UserLoggedOff += loggedOff.Add;

            tutorial.Dismiss();
            Play(config.partialMatchChatSeconds - 0.5f);
            Assert.That(a.IsChatting, Is.True);
            Assert.That(tutorial.Current, Is.EqualTo(Tutorial.Board.ColourPartial), "still chatting");

            Play(0.6f);
            Assert.That(state.Users, Is.Empty, "the pair leaves as its chat ends, so it can't be matched again");
            Assert.That(tutorial.Current, Is.EqualTo(Tutorial.Board.ColourPartial), "the next board follows a moment later");

            Play(config.tutorialAfterChatSeconds + 1f);
            Assert.That(loggedOff, Has.Count.EqualTo(2), "the pair leaves without a walk-out");
            Assert.That(state.Stats.UsersChurned, Is.Zero);
            Assert.That(tutorial.Current, Is.EqualTo(Tutorial.Board.ShapePartial));
            var (c, d) = (state.Users[0], state.Users[1]);
            Assert.That(SameShape(c, d) && !SameColour(c, d), Is.True);
        }

        [Test]
        public void ShapePartial_MovesStraightOn_ToTheBadPair()
        {
            MatchTheOnlyPair();
            tutorial.Dismiss();
            MatchTheOnlyPair();
            tutorial.Dismiss();
            Play(config.partialMatchChatSeconds + config.tutorialAfterChatSeconds + 0.5f);

            MatchTheOnlyPair();
            Assert.That(tutorial.Showing, Is.EqualTo(TutorialMoment.PartialMatch));
            tutorial.Dismiss();

            Assert.That(tutorial.Current, Is.EqualTo(Tutorial.Board.Bad));
            var (a, b) = (state.Users[0], state.Users[1]);
            Assert.That(state.Preview(a, b), Is.EqualTo(MatchResult.Bad));
            Assert.That(a.Patience01, Is.EqualTo(1f), "full, so the lost seconds show");
        }

        [Test]
        public void BadMatch_ShowsTheBarsBeforeTheLoss_ThenTheWalkOutBoard()
        {
            MatchTheOnlyPair();
            tutorial.Dismiss();
            MatchTheOnlyPair();
            tutorial.Dismiss();
            Play(config.partialMatchChatSeconds + config.tutorialAfterChatSeconds + 0.5f);
            MatchTheOnlyPair();
            tutorial.Dismiss();

            var (a, _) = MatchTheOnlyPair();
            Assert.That(tutorial.Showing, Is.EqualTo(TutorialMoment.BadMatch));
            Assert.That(tutorial.PatienceBefore[0], Is.EqualTo(1f));
            Assert.That(a.PatienceRemaining, Is.EqualTo(a.PatienceDuration - config.badMatchPatiencePenaltySeconds).Within(1e-3f));

            tutorial.Dismiss();
            Assert.That(tutorial.Current, Is.EqualTo(Tutorial.Board.WalkOut));
            Assert.That(tutorial.AwaitsMatch, Is.False);
            Assert.That(state.Users, Has.Count.EqualTo(1));
            var alone = state.Users[0];
            Assert.That(alone.PatienceDuration, Is.EqualTo(config.tutorialPatienceSeconds));
            Assert.That(alone.Patience01, Is.EqualTo(config.tutorialWalkOutPatience).Within(1e-4f));
        }

        [Test]
        public void WalkOut_TheLoneCustomerLeaves_AStarGoes_ThenTheShiftStarts()
        {
            var finished = 0;
            tutorial.OpeningFinished += () => finished++;
            PlayToWalkOut();
            var alone = state.Users[0];
            var reputation = state.Reputation;

            Play(config.tutorialPatienceSeconds * config.tutorialWalkOutPatience + 0.5f);

            Assert.That(tutorial.Showing, Is.EqualTo(TutorialMoment.WalkOut));
            Assert.That(tutorial.Spotlight, Is.EquivalentTo(new[] { alone }));
            Assert.That(state.Reputation, Is.EqualTo(reputation - config.churnReputationLoss));
            Assert.That(tutorial.ReputationBefore, Is.EqualTo(reputation), "the star leaves the pill on show");
            Assert.That(state.Stats.UsersChurned, Is.EqualTo(1));

            tutorial.Dismiss();
            Assert.That(tutorial.Current, Is.EqualTo(Tutorial.Board.FreePlay));
            Assert.That(finished, Is.EqualTo(1));
            Assert.That(state.Users, Has.Count.EqualTo(config.startingUsers));
            Assert.That(state.Stats.Arrivals, Is.EqualTo(config.startingUsers), "only the shift's cards count");

            Play(config.initialSpawnInterval + 0.5f);
            Assert.That(state.Elapsed, Is.GreaterThan(0f));
            Assert.That(state.Stats.Arrivals, Is.GreaterThan(config.startingUsers), "arrivals have started");
        }

        [Test]
        public void EverySeed_DealsBoardsThatTeachOneRuleEach()
        {
            for (int seed = 1; seed <= 40; seed++)
            {
                var run = new GameState(config, seed);
                var ladder = new Tutorial(run, config);
                ladder.Begin();
                ladder.Dismiss();
                var results = new List<MatchResult>();
                var relations = new List<(bool colour, bool shape)>();
                while (ladder.AwaitsMatch)
                {
                    var (a, b) = (run.Users[0], run.Users[1]);
                    results.Add(run.Preview(a, b));
                    relations.Add((a.Color == b.Color, a.Traits[0].Shape == b.Traits[0].Shape));
                    run.TryMatch(a, b);
                    ladder.Tick(0.1f);
                    ladder.Dismiss();
                    for (int i = 0; i < 100 && run.Users.Count > 0 && run.Users[0].IsChatting; i++)
                    {
                        run.Tick(0.1f);
                        ladder.Tick(0.1f);
                    }
                    for (int i = 0; i < 20 && ladder.Current == Tutorial.Board.ColourPartial; i++)
                    {
                        run.Tick(0.1f);
                        ladder.Tick(0.1f);
                    }
                }
                Assert.That(results, Is.EqualTo(new[] { MatchResult.Perfect, MatchResult.Partial, MatchResult.Partial, MatchResult.Bad }), $"seed {seed}");
                Assert.That(relations, Is.EqualTo(new[] { (true, true), (true, false), (false, true), (false, false) }), $"seed {seed}");
                Assert.That(ladder.Current, Is.EqualTo(Tutorial.Board.WalkOut), $"seed {seed}");
            }
        }

        [Test]
        public void FreePlay_TheFirstCustomerWithSeveralShapesGetsAMoment_OnceSettled_Once()
        {
            PlayToFreePlay();
            state.SpawnUser(new[] { new Trait(Shape.Circle, TraitColor.First) });
            Play(config.tutorialArrivalDelaySeconds + 1f);
            Assert.That(tutorial.IsShowing, Is.False, "one shape: nothing new");

            var picky = state.SpawnUser(new[] { new Trait(Shape.Circle, TraitColor.First), new Trait(Shape.Square, TraitColor.First) });
            Play(config.tutorialArrivalDelaySeconds - 0.3f);
            Assert.That(tutorial.IsShowing, Is.False, "their card is still popping in");
            Play(config.cupidDelaySeconds + 0.6f);

            Assert.That(tutorial.Showing, Is.EqualTo(TutorialMoment.MultiShape));
            Assert.That(tutorial.Spotlight, Is.EquivalentTo(new[] { picky }));
            Assert.That(state.IsHeld, Is.True);
            tutorial.Dismiss();
            Assert.That(state.IsHeld, Is.False);

            state.SpawnUser(new[] { new Trait(Shape.Circle, TraitColor.Second), new Trait(Shape.Triangle, TraitColor.Second) });
            Play(config.tutorialArrivalDelaySeconds + 1f);
            Assert.That(tutorial.IsShowing, Is.False);
        }

        [Test]
        public void FreePlay_ACustomerWithSeveralShapesWhoLeavesAtOnce_IsSkipped_TheNextOneIsShown()
        {
            PlayToFreePlay();
            var first = state.SpawnUser(new[] { new Trait(Shape.Circle, TraitColor.First), new Trait(Shape.Square, TraitColor.First) });
            state.LogOff(first);
            Play(config.tutorialArrivalDelaySeconds + 1f);
            Assert.That(tutorial.IsShowing, Is.False);

            var next = state.SpawnUser(new[] { new Trait(Shape.Circle, TraitColor.Third), new Trait(Shape.Square, TraitColor.Third) });
            Play(config.tutorialArrivalDelaySeconds + 1f);
            Assert.That(tutorial.Showing, Is.EqualTo(TutorialMoment.MultiShape));
            Assert.That(tutorial.Spotlight, Is.EquivalentTo(new[] { next }));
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
                // Spawning a pair may bring the first multi-shape customer's moment; nothing else shows.
                Assert.That(tutorial.Showing, Is.EqualTo(TutorialMoment.None).Or.EqualTo(TutorialMoment.MultiShape), result.ToString());
                tutorial.Dismiss();
            }
        }

        [Test]
        public void Skip_MidLadder_ClearsTheBoardAndStartsTheShift_AndNothingMoreShows()
        {
            var finished = false;
            tutorial.OpeningFinished += () => finished = true;
            MatchTheOnlyPair();

            tutorial.Skip();

            Assert.That(finished, Is.True);
            Assert.That(tutorial.IsShowing, Is.False);
            Assert.That(tutorial.Current, Is.EqualTo(Tutorial.Board.FreePlay));
            Assert.That(state.Users, Has.Count.EqualTo(config.startingUsers));
            Assert.That(state.IsHeld, Is.False);

            state.SpawnUser(new[] { new Trait(Shape.Circle, TraitColor.First), new Trait(Shape.Square, TraitColor.First) });
            Play(config.tutorialArrivalDelaySeconds + 1f);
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
