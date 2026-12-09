using UnityEngine;

namespace Jam.Core
{
    public enum PartialRefillMode { Full, FixedSeconds }
    public enum NewTraitSource { Random, FromPartner }
    public enum SpawnRampMode { Interval, Rate }

    /// <summary>Every balance value. Change these, never the rules code, to rebalance.</summary>
    [CreateAssetMenu(fileName = "GameConfig", menuName = "Jam/Game Config")]
    public sealed class GameConfig : ScriptableObject
    {
        [Header("Start")]
        [Tooltip("Users on the board when a run starts.")]
        [Min(2)] public int startingUsers = 8;

        [Tooltip("Reputation when a run starts. Set below the maximum to make early perfect matches worth something.")]
        [Min(1)] public float startingReputation = 100f;

        [Tooltip("Reputation can never go above this.")]
        [Min(1)] public float maxReputation = 100f;

        [Header("Economy")]
        [Tooltip("Money each user on the board earns per second.")]
        [Min(0)] public float revenuePerUserPerSecond = 1f;

        [Header("Patience")]
        [Tooltip("Shortest patience a user can roll, in seconds.")]
        [Min(1)] public float patienceMinSeconds = 24f;

        [Tooltip("Longest patience a user can roll, in seconds.")]
        [Min(1)] public float patienceMaxSeconds = 36f;

        [Tooltip("Seconds of patience both users lose on a bad match.")]
        [Min(0)] public float badMatchPatiencePenaltySeconds = 5f;

        [Tooltip("Full: a partial match refills patience completely. FixedSeconds: it adds partialRefillSeconds.")]
        public PartialRefillMode partialRefill = PartialRefillMode.Full;

        [Tooltip("Seconds added by a partial match when partialRefill is FixedSeconds.")]
        [Min(0)] public float partialRefillSeconds = 10f;

        [Header("Reputation")]
        [Tooltip("Reputation gained for each perfect match.")]
        [Min(0)] public float perfectMatchReputationGain = 5f;

        [Tooltip("Reputation lost for each user who runs out of patience.")]
        [Min(0)] public float churnReputationLoss = 10f;

        [Header("Traits")]
        [Tooltip("Traits a new user starts with.")]
        [Range(1, 3)] public int startingTraitsPerUser = 1;

        [Tooltip("A user never gains traits beyond this.")]
        [Range(1, 9)] public int maxTraitsPerUser = 3;

        [Tooltip("Random: a partial match adds any trait the user lacks. FromPartner: one of the partner's traits the user lacks.")]
        public NewTraitSource newTraitSource = NewTraitSource.Random;

        [Tooltip("When on, a pair that already had a partial match counts as a bad match from then on.")]
        public bool banRepeatPairs;

        [Header("Spawning")]
        [Tooltip("Interval: the gap between arrivals shrinks in steps. Rate: arrivals per second rise steadily.")]
        public SpawnRampMode spawnRamp = SpawnRampMode.Interval;

        [Tooltip("Seconds between arrivals at the start of a run.")]
        [Min(0.05f)] public float initialSpawnInterval = 5f;

        [Tooltip("Interval mode: seconds taken off the gap at each step.")]
        [Min(0)] public float spawnIntervalReduction = 0.5f;

        [Tooltip("Interval mode: seconds of play between steps.")]
        [Min(1)] public float spawnIntervalReductionEvery = 30f;

        [Tooltip("Interval mode: the gap never drops below this.")]
        [Min(0.05f)] public float minSpawnInterval = 0.5f;

        [Tooltip("Rate mode: arrivals per second added each minute.")]
        [Min(0)] public float spawnRateIncreasePerMinute = 0.2f;

        [Tooltip("Rate mode: arrivals per second never go above this.")]
        [Min(0.01f)] public float maxSpawnRate = 2f;

        [Header("Pause")]
        [Tooltip("When on, the player can drag and match while the game is paused.")]
        public bool allowMatchingWhilePaused;

        [Header("Debug")]
        [Tooltip("Random seed for a run. 0 picks a new seed every run.")]
        public int seed;

        void OnValidate()
        {
            patienceMaxSeconds = Mathf.Max(patienceMaxSeconds, patienceMinSeconds);
            startingReputation = Mathf.Min(startingReputation, maxReputation);
            maxTraitsPerUser = Mathf.Max(maxTraitsPerUser, startingTraitsPerUser);
            initialSpawnInterval = Mathf.Max(initialSpawnInterval, minSpawnInterval);
        }
    }
}
