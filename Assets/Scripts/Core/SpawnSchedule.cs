using System;

namespace Jam.Core
{
    /// <summary>How often new users arrive.</summary>
    public static class SpawnSchedule
    {
        /// <summary>
        /// Seconds between arrivals after <paramref name="elapsed"/> seconds of play with
        /// <paramref name="boardUsers"/> users on the board.
        /// </summary>
        public static float Interval(GameConfig config, float elapsed, int boardUsers)
            => Interval(config, elapsed) * BoardSizeMultiplier(config, boardUsers);

        /// <summary>
        /// What adaptive spawning multiplies the gap by: above 1 on a crowded board, below 1 on a
        /// sparse one, exactly 1 at the target or when adaptive spawning is off.
        /// </summary>
        public static float BoardSizeMultiplier(GameConfig config, int boardUsers)
        {
            if (!config.adaptiveSpawn)
                return 1f;
            var target = Math.Max(1, config.targetBoardUsers);
            var multiplier = 1f + config.adaptiveSpawnStrength * (boardUsers - target) / target;
            return Math.Clamp(multiplier, config.adaptiveSpawnMinMultiplier, config.adaptiveSpawnMaxMultiplier);
        }

        /// <summary>Seconds between arrivals after <paramref name="elapsed"/> seconds of play, from the time ramp alone.</summary>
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
