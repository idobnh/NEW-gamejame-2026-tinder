using NUnit.Framework;
using UnityEngine;

namespace Jam.Core.Tests
{
    public class GameStateTests
    {
        GameConfig config;

        [SetUp]
        public void SetUp() => config = ScriptableObject.CreateInstance<GameConfig>();

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(config);

        [Test]
        public void Start_SpawnsStartingUsersWithOneTraitAndFullPatience()
        {
            var state = new GameState(config, seed: 1);
            var spawned = 0;
            state.UserSpawned += _ => spawned++;

            state.Start();

            Assert.That(spawned, Is.EqualTo(config.startingUsers));
            Assert.That(state.Users, Has.Count.EqualTo(config.startingUsers));
            foreach (var user in state.Users)
            {
                Assert.That(user.Traits, Has.Count.EqualTo(1));
                Assert.That(user.Patience01, Is.EqualTo(1f));
                Assert.That(user.PatienceDuration, Is.InRange(config.patienceMinSeconds, config.patienceMaxSeconds));
            }
        }

        [Test]
        public void Tick_UserWhoRunsOutOfPatienceChurnsAndCostsReputation()
        {
            var state = new GameState(config, seed: 1);
            state.Start();
            var churned = 0;
            state.UserChurned += _ => churned++;

            state.Tick(config.patienceMaxSeconds + 1f);

            Assert.That(churned, Is.EqualTo(config.startingUsers));
            Assert.That(state.Reputation,
                Is.EqualTo(config.startingReputation - config.startingUsers * config.churnReputationLoss));
        }
    }
}
