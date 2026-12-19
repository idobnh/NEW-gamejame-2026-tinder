using UnityEngine;
using UnityEngine.Serialization;

namespace Jam.Core
{
    public enum PartialRefillMode { Full, FixedSeconds }
    public enum SpawnRampMode { Interval, Rate, Curve }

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
        [Tooltip("Money a partial match earns. It is the only way to earn money: perfect matches give " +
                 "reputation instead, and users on the board earn nothing by waiting.")]
        [Min(0)] public float moneyPerPartialMatch = 25f;

        [Header("Patience")]
        [Tooltip("Shortest patience a user can roll, in seconds.")]
        [Min(1)] public float patienceMinSeconds = 24f;

        [Tooltip("Longest patience a user can roll, in seconds.")]
        [Min(1)] public float patienceMaxSeconds = 36f;

        [Tooltip("How fast every card's timer drains. 1 is real time; 1.5 drains 50% faster; 0.5 half as fast.")]
        [Min(0)] public float patienceDrainSpeed = 1f;

        [Header("Patience levels")]
        [Tooltip("Partial matches that take a user from the High (green) level to Mid (orange).")]
        [Min(1)] public int midPatienceAfterPartialMatches = 1;

        [Tooltip("Partial matches that take a user to the Low (red) level.")]
        [Min(1)] public int lowPatienceAfterPartialMatches = 2;

        [Tooltip("Drain speed at the High (green) level, times patienceDrainSpeed. Every user at a level drains at the same rate.")]
        [Min(0)] public float highPatienceDrain = 1f;

        [Tooltip("Drain speed at the Mid (orange) level, times patienceDrainSpeed.")]
        [Min(0)] public float midPatienceDrain = 1.25f;

        [Tooltip("Drain speed at the Low (red) level, times patienceDrainSpeed.")]
        [Min(0)] public float lowPatienceDrain = 1.5f;

        [Tooltip("Seconds of patience both users lose on a bad match.")]
        [Min(0)] public float badMatchPatiencePenaltySeconds = 5f;

        [Tooltip("Full: a partial match refills patience completely. FixedSeconds: it adds partialRefillSeconds. Either way the users keep their traits.")]
        public PartialRefillMode partialRefill = PartialRefillMode.Full;

        [Tooltip("Seconds added by a partial match when partialRefill is FixedSeconds.")]
        [Min(0)] public float partialRefillSeconds = 10f;

        [Tooltip("Seconds two users chat after a partial match. Until it ends neither can be dragged or matched, " +
                 "and their patience doesn't drain. 0 turns chatting off.")]
        [Min(0)] public float partialMatchChatSeconds = 3f;

        [Header("Reputation")]
        [Tooltip("Reputation gained for each perfect match.")]
        [Min(0)] public float perfectMatchReputationGain = 5f;

        [Tooltip("Reputation lost for each user who runs out of patience.")]
        [Min(0)] public float churnReputationLoss = 10f;

        [Header("Traits")]
        [Tooltip("Traits each user on the starting board, and each early arrival, has. Users keep their traits for life.")]
        [Range(1, User.MaxTraits)] public int startingTraitsPerUser = 1;

        [Tooltip("Once this many users have arrived in the run (the starting board counts), new arrivals can have 2 or 3 traits.")]
        [Min(0)] public int multiTraitAfterArrivals = 16;

        [Tooltip("From then on, the chance a new arrival has 2 traits.")]
        [Range(0, 1)] public float twoTraitChance = 0.3f;

        [Tooltip("From then on, the chance a new arrival has 3 traits. The rest arrive with startingTraitsPerUser.")]
        [Range(0, 1)] public float threeTraitChance = 0.1f;

        [Tooltip("When on, a pair that already had a partial match counts as a bad match from then on.")]
        public bool banRepeatPairs;

        [Header("Spawning")]
        [Tooltip("Click to edit the graph. X is minutes of active play and Y is new cards per second. " +
                 "The first and last rates hold outside the graph. Zero pauses arrivals. Rates above 20 are capped.")]
        public AnimationCurve spawnRateOverMinutes = new();

        // Older configs keep their serialized spawn modes and settings.
        [HideInInspector]
        [Tooltip("Interval: the gap between arrivals shrinks in steps. Rate: arrivals per second rise steadily.")]
        public SpawnRampMode spawnRamp = SpawnRampMode.Interval;

        [Tooltip("Seconds between arrivals at the start of a run.")]
        [HideInInspector, Min(0.05f)] public float initialSpawnInterval = 5f;

        [Tooltip("Interval mode: seconds taken off the gap at each step.")]
        [HideInInspector, Min(0)] public float spawnIntervalReduction = 0.5f;

        [Tooltip("Interval mode: seconds of play between steps.")]
        [HideInInspector, Min(1)] public float spawnIntervalReductionEvery = 30f;

        [Tooltip("Interval mode: the gap never drops below this.")]
        [HideInInspector, Min(0.05f)] public float minSpawnInterval = 0.5f;

        [Tooltip("Rate mode: arrivals per second added each minute.")]
        [HideInInspector, Min(0)] public float spawnRateIncreasePerMinute = 0.2f;

        [Tooltip("Rate mode: arrivals per second never go above this.")]
        [HideInInspector, Min(0.01f)] public float maxSpawnRate = 2f;

        [HideInInspector]
        [Tooltip("When on, arrivals slow down while the board holds more than targetBoardUsers and speed up while it holds fewer, on top of the ramp above.")]
        public bool adaptiveSpawn;

        [Tooltip("The board size adaptive spawning steers towards.")]
        [HideInInspector, Min(1)] public int targetBoardUsers = 10;

        [Tooltip("How hard board size pushes. The gap between arrivals is multiplied by 1 + strength × (users − target) / target.")]
        [HideInInspector, Min(0)] public float adaptiveSpawnStrength = 1f;

        [Tooltip("The gap is never multiplied by less than this (fastest arrivals, on a near-empty board).")]
        [HideInInspector, Range(0.05f, 1f)] public float adaptiveSpawnMinMultiplier = 0.5f;

        [Tooltip("The gap is never multiplied by more than this (slowest arrivals, on a crowded board).")]
        [HideInInspector, Min(1)] public float adaptiveSpawnMaxMultiplier = 3f;

        [Header("Tutorial")]
        [Tooltip("Patience of the two customers on the tutorial's last board (one green, one orange), in seconds when full.")]
        [Min(1)] public float tutorialPatienceSeconds = 6f;

        [Tooltip("How full their bars are when they arrive (0–1). The orange one runs out first, after this times " +
                 "tutorialPatienceSeconds divided by midPatienceDrain.")]
        [Range(0.05f, 1)] public float tutorialWalkOutPatience = 1f;

        [Tooltip("How full the bars of the tutorial's two partial-match boards start (0–1), so the match's refill shows.")]
        [Range(0.05f, 1)] public float tutorialPartialPatience = 0.5f;

        [Tooltip("Seconds between a tutorial match (or walk-out) and the freeze that shows why. 0 freezes the moment itself.")]
        [Min(0)] public float cupidDelaySeconds = 0f;
        [Tooltip("Seconds the first customer with more than one shape is on the board before their moment, " +
                 "so their card has popped in.")]
        [Min(0)] public float tutorialArrivalDelaySeconds = 0.8f;
        [Tooltip("Seconds between one tutorial board's cards leaving (or, after the first partial match, its chat ending) and the next board.")]
        [FormerlySerializedAs("tutorialAfterChatSeconds")]
        [Min(0)] public float tutorialNextBoardSeconds = 0.6f;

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
            twoTraitChance = Mathf.Min(twoTraitChance, 1f - threeTraitChance);
            lowPatienceAfterPartialMatches = Mathf.Max(lowPatienceAfterPartialMatches, midPatienceAfterPartialMatches);
            initialSpawnInterval = Mathf.Max(initialSpawnInterval, minSpawnInterval);
        }
    }
}
