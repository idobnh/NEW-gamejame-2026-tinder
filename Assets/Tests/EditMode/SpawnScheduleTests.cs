using NUnit.Framework;
using UnityEngine;

namespace Jam.Core.Tests
{
    public class SpawnScheduleTests
    {
        GameConfig config;

        [SetUp]
        public void SetUp() => config = ScriptableObject.CreateInstance<GameConfig>();

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(config);

        [TestCase(0f, 5f)]
        [TestCase(29.9f, 5f)]
        [TestCase(30f, 4.5f)]
        [TestCase(270f, 0.5f)]
        [TestCase(600f, 0.5f)]
        public void IntervalMode_ShrinksInStepsDownToTheMinimum(float elapsed, float expected)
        {
            config.spawnRamp = SpawnRampMode.Interval;

            Assert.That(SpawnSchedule.Interval(config, elapsed), Is.EqualTo(expected).Within(1e-4f));
        }

        // rate = min(2, 0.2 + 0.2 * elapsed / 60) arrivals per second
        [TestCase(0f, 5f)]
        [TestCase(30f, 1f / 0.3f)]
        [TestCase(270f, 1f / 1.1f)]
        [TestCase(600f, 0.5f)]
        public void RateMode_RaisesArrivalsSteadilyUpToTheMaximumRate(float elapsed, float expected)
        {
            config.spawnRamp = SpawnRampMode.Rate;

            Assert.That(SpawnSchedule.Interval(config, elapsed), Is.EqualTo(expected).Within(1e-4f));
        }

        [Test]
        public void CurveUsesMinutesAndKeepsItsLastRate()
        {
            config.spawnRateOverMinutes = AnimationCurve.Linear(0f, 0.2f, 8f, 1f);
            config.spawnRateOverMinutes.postWrapMode = WrapMode.Loop;
            config.adaptiveSpawn = true;

            Assert.That(SpawnSchedule.Interval(config, 0f, 0), Is.EqualTo(5f).Within(1e-4f));
            Assert.That(SpawnSchedule.Interval(config, 240f, 0), Is.EqualTo(1f / 0.6f).Within(1e-4f));
            Assert.That(SpawnSchedule.Interval(config, 540f, 0), Is.EqualTo(1f).Within(1e-4f));
        }

        [TestCase(0f)]
        [TestCase(-1f)]
        public void NonPositiveCurveRatesPauseArrivals(float rate)
        {
            config.spawnRamp = SpawnRampMode.Curve;
            config.spawnRateOverMinutes = AnimationCurve.Constant(0f, 1f, rate);

            Assert.That(SpawnSchedule.Interval(config, 30f), Is.EqualTo(float.PositiveInfinity));
        }

        [Test]
        public void BoardSize_DoesNothingWhenAdaptiveSpawnIsOff()
        {
            config.adaptiveSpawn = false;

            Assert.That(SpawnSchedule.Interval(config, 0f, boardUsers: 40), Is.EqualTo(config.initialSpawnInterval));
        }

        // target 10, strength 1, clamped to [0.5, 3]: multiplier = 1 + (users - 10) / 10
        [TestCase(10, 1f)]
        [TestCase(15, 1.5f)]
        [TestCase(7, 0.7f)]
        [TestCase(0, 0.5f)]
        [TestCase(100, 3f)]
        public void BoardSize_StretchesTheGapOnACrowdedBoardAndShrinksItOnASparseOne(int users, float multiplier)
        {
            config.adaptiveSpawn = true;
            config.targetBoardUsers = 10;
            config.adaptiveSpawnStrength = 1f;
            config.adaptiveSpawnMinMultiplier = 0.5f;
            config.adaptiveSpawnMaxMultiplier = 3f;

            Assert.That(SpawnSchedule.Interval(config, 0f, users),
                Is.EqualTo(config.initialSpawnInterval * multiplier).Within(1e-4f));
        }
    }
}
