using System;

namespace Jam.Core
{
    /// <summary>How often new users arrive.</summary>
    public static class SpawnSchedule
    {
        /// <summary>Seconds between arrivals after <paramref name="elapsed"/> seconds of play.</summary>
        public static float Interval(GameConfig config, float elapsed)
        {
            switch (config.spawnRamp)
            {
                case SpawnRampMode.Rate:
                    var rate = 1f / config.initialSpawnInterval + config.spawnRateIncreasePerMinute * elapsed / 60f;
                    return 1f / Math.Min(config.maxSpawnRate, rate);

                default:
                    var steps = (float)Math.Floor(elapsed / config.spawnIntervalReductionEvery);
                    return Math.Max(config.minSpawnInterval, config.initialSpawnInterval - config.spawnIntervalReduction * steps);
            }
        }
    }
}
