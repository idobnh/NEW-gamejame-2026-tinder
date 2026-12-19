using System;

namespace Jam.Core
{
    /// <summary>How often new users arrive.</summary>
    public static class SpawnSchedule
    {
        const float MaxCurveRate = 20f;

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
            if (UsesCurve(config) || !config.adaptiveSpawn)
                return 1f;
            var target = Math.Max(1, config.targetBoardUsers);
            var multiplier = 1f + config.adaptiveSpawnStrength * (boardUsers - target) / target;
            return Math.Clamp(multiplier, config.adaptiveSpawnMinMultiplier, config.adaptiveSpawnMaxMultiplier);
        }

        /// <summary>Seconds between arrivals after <paramref name="elapsed"/> seconds of play, from the time ramp alone.</summary>
        public static float Interval(GameConfig config, float elapsed)
        {
            if (UsesCurve(config))
                return CurveInterval(config.spawnRateOverMinutes, elapsed);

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

        static bool UsesCurve(GameConfig config) =>
            config.spawnRamp == SpawnRampMode.Curve || config.spawnRateOverMinutes?.length > 0;

        static float CurveInterval(UnityEngine.AnimationCurve curve, float elapsed)
        {
            if (curve == null || curve.length == 0)
                return float.PositiveInfinity;

            var minutes = elapsed / 60f;
            var first = curve[0];
            var last = curve[curve.length - 1];
            var cardsPerSecond = minutes <= first.time ? first.value
                : minutes >= last.time ? last.value
                : curve.Evaluate(minutes);
            var rate = Math.Min(cardsPerSecond, MaxCurveRate);
            return rate > 0f ? 1f / rate : float.PositiveInfinity;
        }
    }
}
