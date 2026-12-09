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
    }
}
