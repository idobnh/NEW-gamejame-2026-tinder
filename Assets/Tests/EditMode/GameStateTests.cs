using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using static Jam.Core.Tests.TestTraits;

namespace Jam.Core.Tests
{
    public class GameStateTests
    {
        GameConfig config;

        [SetUp]
        public void SetUp() => config = ScriptableObject.CreateInstance<GameConfig>();

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(config);

        GameState StartedState()
        {
            var state = new GameState(config, seed: 1);
            state.Start();
            return state;
        }

        // ---- Start, users and patience ----

        [Test]
        public void Start_SpawnsStartingUsersWithOneTraitAndFullPatience()
        {
            var state = new GameState(config, seed: 1);
            var spawned = 0;
            state.UserSpawned += _ => spawned++;

            state.Start();

            Assert.That(spawned, Is.EqualTo(config.startingUsers));
            Assert.That(state.Users, Has.Count.EqualTo(config.startingUsers));
            Assert.That(state.Stats.PeakUsers, Is.EqualTo(config.startingUsers));
            foreach (var user in state.Users)
            {
                Assert.That(user.Traits, Has.Count.EqualTo(1));
                Assert.That(user.Patience01, Is.EqualTo(1f));
                Assert.That(user.PatienceDuration, Is.InRange(config.patienceMinSeconds, config.patienceMaxSeconds));
            }
        }

        [Test]
        public void UserIds_KeepRisingAcrossRuns()
        {
            var ids = new HashSet<int>();
            var last = 0;
            for (var run = 0; run < 2; run++)
            {
                foreach (var user in StartedState().Users)
                {
                    Assert.That(ids.Add(user.Id), $"id {user.Id} was reused");
                    Assert.That(user.Id, Is.GreaterThan(last));
                    last = user.Id;
                }
            }
        }

        [Test]
        public void SameSeed_GivesTheSameRun()
        {
            var a = StartedState();
            var b = StartedState();
            a.Tick(12f);
            b.Tick(12f);

            Assert.That(b.Users, Has.Count.EqualTo(a.Users.Count));
            for (var i = 0; i < a.Users.Count; i++)
            {
                Assert.That(b.Users[i].Traits, Is.EqualTo(a.Users[i].Traits));
                Assert.That(b.Users[i].PatienceDuration, Is.EqualTo(a.Users[i].PatienceDuration));
            }
        }

        [Test]
        public void Tick_DrainsPatience()
        {
            var state = StartedState();
            var user = state.Users[0];

            state.Tick(2f);

            Assert.That(user.PatienceRemaining, Is.EqualTo(user.PatienceDuration - 2f).Within(1e-4f));
        }

        [Test]
        public void Tick_DrainsPatienceAtTheGlobalDrainSpeed()
        {
            config.patienceDrainSpeed = 1.5f;
            var state = StartedState();
            var user = state.Users[0];

            state.Tick(2f);

            Assert.That(user.PatienceRemaining, Is.EqualTo(user.PatienceDuration - 3f).Within(1e-4f));
        }

        [Test]
        public void ImperfectMatches_SpeedUpACardsDrainUpToTheCap()
        {
            config.drainIncreasePerImperfectMatch = 0.25f;
            config.maxCardDrainMultiplier = 1.6f;
            config.patienceDrainSpeed = 2f;
            var state = StartedState();
            var a = state.SpawnUser(new[] { BlueCircle });
            var b = state.SpawnUser(new[] { BlueSquare });
            // c never shares BlueCircle, so it is a bad match for a both before and after a gains a trait.
            var c = state.SpawnUser(new[] { PurpleSquare, OrangeTriangle, PurpleTriangle });

            state.TryMatch(a, b); // partial
            Assert.That(a.ImperfectMatches, Is.EqualTo(1));
            Assert.That(state.DrainSpeed(a), Is.EqualTo(2f * 1.25f).Within(1e-4f));

            Assert.That(state.TryMatch(a, c).Value.Result, Is.EqualTo(MatchResult.Bad));
            state.TryMatch(a, c);
            Assert.That(a.ImperfectMatches, Is.EqualTo(3));
            Assert.That(c.ImperfectMatches, Is.EqualTo(2));
            Assert.That(state.DrainSpeed(a), Is.EqualTo(2f * 1.6f).Within(1e-4f));

            var before = a.PatienceRemaining;
            state.Tick(1f);
            Assert.That(a.PatienceRemaining, Is.EqualTo(before - 3.2f).Within(1e-4f));
        }

        [Test]
        public void PerfectMatch_DoesNotCountAsImperfect()
        {
            var state = StartedState();
            var a = state.SpawnUser(new[] { BlueCircle });
            var b = state.SpawnUser(new[] { BlueCircle });

            state.TryMatch(a, b);

            Assert.That(a.ImperfectMatches, Is.Zero);
        }

        [Test]
        public void Tick_UserWhoRunsOutOfPatienceChurnsAndCostsReputation()
        {
            var state = StartedState();
            var churned = new List<User>();
            state.UserChurned += user =>
            {
                Assert.That(state.Users, Has.No.Member(user), "fired before removal");
                churned.Add(user);
            };

            state.Tick(config.patienceMaxSeconds + 1f);

            Assert.That(churned, Has.Count.EqualTo(config.startingUsers));
            Assert.That(state.Stats.UsersChurned, Is.EqualTo(config.startingUsers));
            Assert.That(state.Reputation,
                Is.EqualTo(config.startingReputation - config.startingUsers * config.churnReputationLoss));
        }

        [Test]
        public void Tick_ReputationAtZeroEndsTheRunOnce()
        {
            config.churnReputationLoss = 60f;
            var state = StartedState();
            var gameOvers = 0;
            state.GameOver += () => gameOvers++;

            state.Tick(config.patienceMaxSeconds + 1f);
            state.Tick(1f);

            Assert.That(state.IsOver);
            Assert.That(state.Reputation, Is.EqualTo(0f));
            Assert.That(gameOvers, Is.EqualTo(1));
            Assert.That(state.CanInteract, Is.False);
        }

        [Test]
        public void Tick_DoesNothingWhilePaused()
        {
            var state = StartedState();
            var user = state.Users[0];
            state.SetPaused(true);

            state.Tick(10f);

            Assert.That(state.Elapsed, Is.EqualTo(0f));
            Assert.That(state.Money, Is.EqualTo(0d));
            Assert.That(user.Patience01, Is.EqualTo(1f));
            Assert.That(state.Users, Has.Count.EqualTo(config.startingUsers));
        }

        // ---- Economy and spawning ----

        [Test]
        public void Tick_EarnsMoneyPerUserPerSecond()
        {
            var state = StartedState();

            state.Tick(2f);

            Assert.That(state.IncomePerSecond, Is.EqualTo(config.startingUsers * config.revenuePerUserPerSecond));
            Assert.That(state.Money, Is.EqualTo(2d * config.startingUsers * config.revenuePerUserPerSecond).Within(1e-4));
            Assert.That(state.Elapsed, Is.EqualTo(2f));
        }

        [Test]
        public void Tick_SpawnsANewUserEachInterval()
        {
            var state = StartedState();
            var spawned = new List<User>();
            state.UserSpawned += spawned.Add;

            state.Tick(config.initialSpawnInterval - 0.1f);
            Assert.That(spawned, Is.Empty);

            state.Tick(0.2f);
            Assert.That(spawned, Has.Count.EqualTo(1));
            Assert.That(spawned[0].Traits, Has.Count.EqualTo(config.startingTraitsPerUser));
            Assert.That(state.Stats.PeakUsers, Is.EqualTo(config.startingUsers + 1));
        }

        [Test]
        public void Tick_AdaptiveSpawnSlowsArrivalsOnACrowdedBoard()
        {
            config.adaptiveSpawn = true;
            config.targetBoardUsers = config.startingUsers / 2; // board starts at twice the target
            config.adaptiveSpawnStrength = 1f;
            var state = StartedState();
            var spawned = new List<User>();
            state.UserSpawned += spawned.Add;

            Assert.That(state.SpawnInterval, Is.EqualTo(config.initialSpawnInterval * 2f).Within(1e-4f));
            state.Tick(config.initialSpawnInterval + 0.1f);
            Assert.That(spawned, Is.Empty);
        }

        [Test]
        public void DebugSpawn_AddsAUserImmediately()
        {
            var state = StartedState();

            state.DebugSpawn();

            Assert.That(state.Users, Has.Count.EqualTo(config.startingUsers + 1));
        }

        // ---- Preview ----

        [Test]
        public void Preview_UsesTheMatchRulesAndChangesNothing()
        {
            var state = StartedState();
            var a = state.SpawnUser(new[] { BlueCircle });
            var b = state.SpawnUser(new[] { BlueSquare });
            var remaining = a.PatienceRemaining;
            var stats = (state.Stats.PartialMatches, state.Stats.BadMatches);

            Assert.That(state.Preview(a, b), Is.EqualTo(MatchResult.Partial));
            Assert.That(state.Preview(a, b), Is.EqualTo(MatchResult.Partial));

            Assert.That(a.Traits, Has.Count.EqualTo(1));
            Assert.That(a.PatienceRemaining, Is.EqualTo(remaining));
            Assert.That((state.Stats.PartialMatches, state.Stats.BadMatches), Is.EqualTo(stats));
        }

        [Test]
        public void Preview_WithRepeatPairsBanned_APairThatPartiallyMatchedBecomesBad()
        {
            config.banRepeatPairs = true;
            config.maxTraitsPerUser = 1; // traits stay the same after the partial match
            var state = StartedState();
            var a = state.SpawnUser(new[] { BlueCircle });
            var b = state.SpawnUser(new[] { BlueSquare });
            var c = state.SpawnUser(new[] { OrangeCircle });

            state.TryMatch(a, b);

            Assert.That(state.Preview(a, b), Is.EqualTo(MatchResult.Bad));
            Assert.That(state.Preview(b, a), Is.EqualTo(MatchResult.Bad));
            Assert.That(state.Preview(a, c), Is.EqualTo(MatchResult.Partial));
            Assert.That(state.TryMatch(b, a)?.Result, Is.EqualTo(MatchResult.Bad));
        }

        [Test]
        public void Preview_WithRepeatPairsBanned_APairThatPartiallyMatchedIsBadEvenWhenItWouldBePerfect()
        {
            config.banRepeatPairs = true;
            config.newTraitSource = NewTraitSource.FromPartner; // each takes the other's trait: both become {blue circle, blue square}
            var state = StartedState();
            var a = state.SpawnUser(new[] { BlueCircle });
            var b = state.SpawnUser(new[] { BlueSquare });

            state.TryMatch(a, b);

            Assert.That(MatchRules.Classify(a.Traits, b.Traits), Is.EqualTo(MatchResult.Perfect));
            Assert.That(state.Preview(a, b), Is.EqualTo(MatchResult.Bad));
        }

        [Test]
        public void Preview_AUserAgainstItselfIsBad()
        {
            var state = StartedState();
            var a = state.SpawnUser(new[] { BlueCircle });

            Assert.That(state.Preview(a, a), Is.EqualTo(MatchResult.Bad));
        }

        [Test]
        public void Preview_WithRepeatPairsAllowed_APairCanPartiallyMatchAgain()
        {
            config.maxTraitsPerUser = 1;
            var state = StartedState();
            var a = state.SpawnUser(new[] { BlueCircle });
            var b = state.SpawnUser(new[] { BlueSquare });

            state.TryMatch(a, b);

            Assert.That(state.Preview(a, b), Is.EqualTo(MatchResult.Partial));
        }

        // ---- TryMatch ----

        [Test]
        public void TryMatch_Perfect_RemovesBothAndRaisesReputationUpToTheMaximum()
        {
            config.startingReputation = 97f;
            var state = StartedState();
            var a = state.SpawnUser(new[] { BlueCircle, OrangeSquare });
            var b = state.SpawnUser(new[] { OrangeSquare, BlueCircle });
            MatchOutcome? fired = null;
            state.Matched += outcome => fired = outcome;

            var result = state.TryMatch(a, b);

            Assert.That(result?.Result, Is.EqualTo(MatchResult.Perfect));
            Assert.That(fired?.Result, Is.EqualTo(MatchResult.Perfect));
            Assert.That(fired?.A, Is.SameAs(a));
            Assert.That(fired?.B, Is.SameAs(b));
            Assert.That(state.Users, Has.No.Member(a).And.No.Member(b));
            Assert.That(state.Reputation, Is.EqualTo(config.maxReputation));
            Assert.That(state.Stats.PerfectMatches, Is.EqualTo(1));
        }

        [Test]
        public void TryMatch_Perfect_AddsReputationBelowTheMaximum()
        {
            config.startingReputation = 50f;
            var state = StartedState();

            state.TryMatch(state.SpawnUser(new[] { BlueCircle }), state.SpawnUser(new[] { BlueCircle }));

            Assert.That(state.Reputation, Is.EqualTo(50f + config.perfectMatchReputationGain));
        }

        [Test]
        public void TryMatch_Partial_RefillsBothAndAddsANewTraitToEach()
        {
            var state = StartedState();
            var a = state.SpawnUser(new[] { BlueCircle });
            var b = state.SpawnUser(new[] { BlueSquare });
            a.PatienceRemaining = 3f;
            b.PatienceRemaining = 1f;

            var outcome = state.TryMatch(a, b).Value;

            Assert.That(outcome.Result, Is.EqualTo(MatchResult.Partial));
            Assert.That(a.Patience01, Is.EqualTo(1f));
            Assert.That(b.Patience01, Is.EqualTo(1f));
            AssertGainedOneNewTrait(a, new[] { BlueCircle }, outcome.TraitAddedToA);
            AssertGainedOneNewTrait(b, new[] { BlueSquare }, outcome.TraitAddedToB);
            Assert.That(state.Users, Has.Member(a).And.Member(b));
            Assert.That(state.Stats.PartialMatches, Is.EqualTo(1));
        }

        [Test]
        public void TryMatch_Partial_UserAtTheCapGainsNothing()
        {
            var state = StartedState();
            var capped = state.SpawnUser(new[] { BlueCircle, OrangeSquare, PurpleTriangle });
            var other = state.SpawnUser(new[] { BlueCircle, OrangeSquare });

            var outcome = state.TryMatch(capped, other).Value;

            Assert.That(outcome.Result, Is.EqualTo(MatchResult.Partial));
            Assert.That(outcome.TraitAddedToA, Is.Null);
            Assert.That(capped.Traits, Has.Count.EqualTo(3));
            AssertGainedOneNewTrait(other, new[] { BlueCircle, OrangeSquare }, outcome.TraitAddedToB);
            Assert.That(state.Stats.UsersReachedMaxTraits, Is.EqualTo(1));
        }

        [Test]
        public void TryMatch_Partial_NeverAddsADuplicateTrait([NUnit.Framework.Range(1, 20)] int seed)
        {
            var state = new GameState(config, seed);
            state.Start();
            var a = state.SpawnUser(new[] { BlueCircle, OrangeSquare });
            var b = state.SpawnUser(new[] { BlueCircle, OrangeTriangle });

            state.TryMatch(a, b);

            Assert.That(a.Traits, Is.Unique);
            Assert.That(b.Traits, Is.Unique);
        }

        [Test]
        public void TryMatch_Partial_FixedSecondsRefillAddsSecondsUpToTheDuration()
        {
            config.partialRefill = PartialRefillMode.FixedSeconds;
            var state = StartedState();
            var a = state.SpawnUser(new[] { BlueCircle });
            var b = state.SpawnUser(new[] { BlueSquare });
            a.PatienceRemaining = 3f;
            b.PatienceRemaining = b.PatienceDuration - 1f;

            state.TryMatch(a, b);

            Assert.That(a.PatienceRemaining, Is.EqualTo(3f + config.partialRefillSeconds));
            Assert.That(b.PatienceRemaining, Is.EqualTo(b.PatienceDuration));
        }

        [Test]
        public void TryMatch_Partial_FromPartnerTakesTheTraitFromThePartner()
        {
            config.newTraitSource = NewTraitSource.FromPartner;
            var state = StartedState();
            var a = state.SpawnUser(new[] { BlueCircle });
            var b = state.SpawnUser(new[] { BlueSquare });

            var outcome = state.TryMatch(a, b).Value;

            Assert.That(outcome.TraitAddedToA, Is.EqualTo(BlueSquare));
            Assert.That(outcome.TraitAddedToB, Is.EqualTo(BlueCircle));
        }

        [Test]
        public void TryMatch_Partial_FromPartnerFallsBackToRandomWhenThePartnerHasNothingNew()
        {
            config.newTraitSource = NewTraitSource.FromPartner;
            var state = StartedState();
            var small = state.SpawnUser(new[] { BlueCircle });
            var large = state.SpawnUser(new[] { BlueCircle, OrangeSquare });

            var outcome = state.TryMatch(small, large).Value;

            Assert.That(outcome.TraitAddedToA, Is.EqualTo(OrangeSquare));
            AssertGainedOneNewTrait(large, new[] { BlueCircle, OrangeSquare }, outcome.TraitAddedToB);
        }

        [Test]
        public void TryMatch_Partial_PicksBothNewTraitsBeforeEitherUserChanges([NUnit.Framework.Range(1, 20)] int seed)
        {
            config.newTraitSource = NewTraitSource.FromPartner;
            var state = new GameState(config, seed);
            state.Start();
            var large = state.SpawnUser(new[] { BlueCircle, OrangeSquare });
            var small = state.SpawnUser(new[] { BlueCircle });

            // large has nothing new to take from small, so it gets a random trait. small must take
            // orange square, the only trait large had before the match, never large's new one.
            var outcome = state.TryMatch(large, small).Value;

            Assert.That(outcome.TraitAddedToB, Is.EqualTo(OrangeSquare));
        }

        [Test]
        public void TryMatch_Bad_TakesPatienceFromBothWithoutChurningUntilTheNextTick()
        {
            var state = StartedState();
            var a = state.SpawnUser(new[] { BlueCircle });
            var b = state.SpawnUser(new[] { OrangeSquare });
            a.PatienceRemaining = 3f;
            b.PatienceRemaining = 20f;
            var churned = new List<User>();
            state.UserChurned += churned.Add;

            var outcome = state.TryMatch(a, b).Value;

            Assert.That(outcome.Result, Is.EqualTo(MatchResult.Bad));
            Assert.That(a.PatienceRemaining, Is.EqualTo(3f - config.badMatchPatiencePenaltySeconds));
            Assert.That(b.PatienceRemaining, Is.EqualTo(20f - config.badMatchPatiencePenaltySeconds));
            Assert.That(state.Users, Has.Member(a));
            Assert.That(state.Stats.BadMatches, Is.EqualTo(1));

            state.Tick(0.01f);

            Assert.That(churned, Is.EqualTo(new[] { a }));
        }

        [Test]
        public void TryMatch_ReturnsNullForTheSameUserOrAUserWhoLeft()
        {
            var state = StartedState();
            var a = state.SpawnUser(new[] { BlueCircle });
            var b = state.SpawnUser(new[] { BlueCircle });
            var c = state.SpawnUser(new[] { BlueCircle });
            state.TryMatch(a, b);

            Assert.That(state.TryMatch(c, c), Is.Null);
            Assert.That(state.TryMatch(a, c), Is.Null);
            Assert.That(state.TryMatch(c, b), Is.Null);
        }

        [Test]
        public void TryMatch_WhilePaused_OnlyWorksWhenTheOptionAllowsIt()
        {
            var state = StartedState();
            var a = state.SpawnUser(new[] { BlueCircle });
            var b = state.SpawnUser(new[] { BlueSquare });
            state.SetPaused(true);

            Assert.That(state.CanInteract, Is.False);
            Assert.That(state.TryMatch(a, b), Is.Null);

            config.allowMatchingWhilePaused = true;

            Assert.That(state.CanInteract);
            Assert.That(state.TryMatch(a, b), Is.Not.Null);
        }

        static void AssertGainedOneNewTrait(User user, Trait[] before, Trait? added)
        {
            Assert.That(added, Is.Not.Null);
            Assert.That(before, Has.No.Member(added.Value));
            Assert.That(user.Traits, Has.Count.EqualTo(before.Length + 1));
            Assert.That(user.Traits, Is.SupersetOf(before).And.Member(added.Value));
        }
    }
}
