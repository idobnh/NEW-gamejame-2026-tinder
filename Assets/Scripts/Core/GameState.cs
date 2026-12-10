using System;
using System.Collections.Generic;

namespace Jam.Core
{
    /// <summary>
    /// One run of the game: every rule lives here. Views read it and call Preview / TryMatch;
    /// the GameManager drives it with Tick.
    /// </summary>
    public sealed partial class GameState
    {
        // Ids keep rising across runs, so a view never confuses a user from an earlier run.
        static int nextUserId = 1;

        readonly GameConfig config;
        readonly Random random;
        readonly List<User> users = new List<User>();
        readonly List<User> churned = new List<User>();
        readonly HashSet<(int, int)> partialPairs = new HashSet<(int, int)>();
        // 0 → 1 towards the next arrival. Progress (not a countdown) so a gap that changes with
        // board size takes effect at once, not only after the next arrival.
        float spawnProgress;
        bool started;

        /// <param name="seed">0 picks a new random seed; read it back from <see cref="Seed"/>.</param>
        public GameState(GameConfig config, int seed)
        {
            this.config = config ? config : throw new ArgumentNullException(nameof(config));
            Seed = seed != 0 ? seed : NewSeed();
            random = new Random(Seed);
            Reputation = Math.Min(config.startingReputation, config.maxReputation);
        }

        /// <summary>The seed this run uses. Passing it to a new GameState with the same config replays the run.</summary>
        public int Seed { get; }

        public IReadOnlyList<User> Users => users;
        public double Money { get; private set; }
        public float IncomePerSecond => 0f;
        public float PartialMatchReward => config.partialMatchReward;
        public float Reputation { get; private set; }
        public float MaxReputation => config.maxReputation;

        /// <summary>Seconds of unpaused play.</summary>
        public float Elapsed { get; private set; }

        /// <summary>Seconds between arrivals right now: the time ramp, adjusted for board size.</summary>
        public float SpawnInterval => SpawnSchedule.Interval(config, Elapsed, users.Count);

        /// <summary>Seconds of patience this user loses per second of play.</summary>
        public float DrainSpeed(User user)
        {
            var level = user.PatienceLevel switch
            {
                PatienceLevel.Low => config.lowPatienceDrain,
                PatienceLevel.Mid => config.midPatienceDrain,
                _ => config.highPatienceDrain,
            };
            return config.patienceDrainSpeed * level;
        }

        public bool IsPaused { get; private set; }
        public bool IsOver { get; private set; }

        /// <summary>Whether the player may drag and match right now.</summary>
        public bool CanInteract => !TutorialBlocksInput && !IsOver && (!IsPaused || config.allowMatchingWhilePaused);

        public RunStats Stats { get; } = new RunStats();

        /// <summary>A user joined the board. Also fired for the starting users, from Start().</summary>
        public event Action<User> UserSpawned;

        public event Action<MatchOutcome> Matched;

        /// <summary>A user ran out of patience. Fired after the user is removed from Users.</summary>
        public event Action<User> UserChurned;

        public event Action GameOver;

        /// <summary>Spawns the starting users. Subscribe to the events first.</summary>
        public void Start() => Start(false, false);

        public void Start(bool guidedOpening, bool teachBurnout)
        {
            if (started)
                throw new InvalidOperationException("GameState.Start was already called.");
            started = true;
            watchBurnout = teachBurnout;
            if (guidedOpening)
            {
                Reputation = Math.Min(Reputation, Math.Max(1f, MaxReputation - config.perfectMatchReputationGain));
                SpawnLessonPair(TutorialStep.PerfectPair);
                return;
            }
            foreach (var traits in StartingBoard.Roll(config, random))
                SpawnUser(traits);
        }

        /// <summary>Advances the run. Does nothing while paused or over.</summary>
        public void Tick(float deltaTime)
        {
            if (!started || IsPaused || IsOver || deltaTime <= 0f)
                return;

            if (TickTutorial(deltaTime)) return;
            Elapsed += deltaTime;

            DrainPatience(deltaTime);
            if (IsOver)
                return;

            spawnProgress += deltaTime / SpawnInterval;
            while (spawnProgress >= 1f)
            {
                spawnProgress -= 1f;
                SpawnArrival();
            }
        }

        public void SetPaused(bool paused)
        {
            if (!IsOver && !ShowingCupid)
                IsPaused = paused;
        }

        /// <summary>What dropping a on b would do. Changes nothing. A user against itself is Bad.</summary>
        public MatchResult Preview(User a, User b)
        {
            if (a == b)
                return MatchResult.Bad;
            // With the ban on, a pair that has had a partial match previews and plays as Bad.
            if (config.banRepeatPairs && partialPairs.Contains(PairKey(a, b)))
                return MatchResult.Bad;
            return MatchRules.Classify(a.Traits, b.Traits);
        }

        /// <summary>
        /// Matches a with b. Returns null if interaction isn't allowed, a and b are the same user,
        /// or either user is no longer on the board. The opening lessons also return null
        /// while Cupid holds the pair; dismissal resolves the match and raises Matched.
        /// </summary>
        public MatchOutcome? TryMatch(User a, User b)
        {
            if (!CanInteract || a == null || b == null || a == b || a.IsDating || b.IsDating || !users.Contains(a) || !users.Contains(b))
                return null;

            var result = Preview(a, b);
            if (Tutorial == TutorialStep.PerfectPair || Tutorial == TutorialStep.PartialPair)
            {
                FocusUser = a;
                lessonPartner = b;
                Tutorial = Tutorial == TutorialStep.PerfectPair ? TutorialStep.PerfectDialogue : TutorialStep.PartialDialogue;
                return null;
            }
            return ResolveMatch(a, b, result);
        }

        MatchOutcome ResolveMatch(User a, User b, MatchResult result)
        {

            switch (result)
            {
                case MatchResult.Perfect:
                    users.Remove(a);
                    users.Remove(b);
                    Reputation = Math.Min(MaxReputation, Reputation + config.perfectMatchReputationGain);
                    Stats.PerfectMatches++;
                    break;

                case MatchResult.Partial:
                    Money += config.partialMatchReward;
                    // Both keep their traits.
                    Refill(a);
                    Refill(b);
                    partialPairs.Add(PairKey(a, b));
                    CountPartialMatch(a);
                    CountPartialMatch(b);
                    if (watchBurnout && Tutorial == TutorialStep.Play && (a.PatienceLevel == PatienceLevel.Low || b.PatienceLevel == PatienceLevel.Low))
                    {
                        FocusUser = a.PatienceLevel == PatienceLevel.Low ? a : b;
                        Tutorial = TutorialStep.BurnoutDialogue;
                        watchBurnout = false;
                    }
                    Stats.PartialMatches++;
                    break;

                case MatchResult.Bad:
                    // Users this drops to zero churn on the next Tick, so churning has one path.
                    a.PatienceRemaining -= config.badMatchPatiencePenaltySeconds;
                    b.PatienceRemaining -= config.badMatchPatiencePenaltySeconds;
                    Stats.BadMatches++;
                    break;
            }

            var outcome = new MatchOutcome(a, b, result);
            Matched?.Invoke(outcome);
            return outcome;
        }

        /// <summary>Spawns one user immediately (debug key N).</summary>
        public void DebugSpawn()
        {
            if (started && !IsOver && Tutorial == TutorialStep.Play) SpawnArrival();
        }

        void SpawnArrival()
        {
            var partner = nextPartner;
            nextPartner = null;
            SpawnUser(partner != null && users.Contains(partner)
                ? partner.Traits : random.RollTraits(ArrivalTraitCount()));
        }

        /// <summary>Adds a user with these traits and a freshly rolled patience.</summary>
        internal User SpawnUser(IReadOnlyList<Trait> traits, float? lessonDuration = null)
        {
            var duration = config.patienceMinSeconds
                + (float)random.NextDouble() * (config.patienceMaxSeconds - config.patienceMinSeconds);
            var user = new User(nextUserId++, traits, lessonDuration ?? duration);
            users.Add(user);
            Stats.Arrivals++;
            Stats.PeakUsers = Math.Max(Stats.PeakUsers, users.Count);
            UserSpawned?.Invoke(user);
            return user;
        }

        void DrainPatience(float deltaTime)
        {
            churned.Clear();
            for (var i = users.Count - 1; i >= 0; i--)
            {
                var user = users[i];
                if (user.IsDating) continue;
                user.PatienceRemaining -= deltaTime * DrainSpeed(user);
                if (user.PatienceRemaining > 0f)
                    continue;
                users.RemoveAt(i);
                churned.Add(user);
            }

            // The loop above walks backwards; report churns in board order.
            for (var i = churned.Count - 1; i >= 0; i--)
            {
                Reputation -= config.churnReputationLoss;
                Stats.UsersChurned++;
                UserChurned?.Invoke(churned[i]);
            }

            if (Reputation <= 0f)
            {
                Reputation = 0f;
                IsOver = true;
                GameOver?.Invoke();
            }
        }

        public void SetDating(User user, bool dating)
        {
            if (user != null && users.Contains(user)) user.IsDating = dating;
        }

        void Refill(User user)
        {
            user.PatienceRemaining = config.partialRefill == PartialRefillMode.Full
                ? user.PatienceDuration
                : Math.Min(user.PatienceDuration, user.PatienceRemaining + config.partialRefillSeconds);
        }

        void CountPartialMatch(User user)
        {
            user.PartialMatches++;
            user.PatienceLevel = user.PartialMatches >= config.lowPatienceAfterPartialMatches ? PatienceLevel.Low
                : user.PartialMatches >= config.midPatienceAfterPartialMatches ? PatienceLevel.Mid
                : PatienceLevel.High;
        }

        /// <summary>
        /// How many traits the next arrival has: startingTraitsPerUser early in the run, then
        /// sometimes 2 or 3 once multiTraitAfterArrivals users have arrived.
        /// </summary>
        int ArrivalTraitCount()
        {
            if (Stats.Arrivals - demonstrationArrivals < config.multiTraitAfterArrivals)
                return config.startingTraitsPerUser;
            var roll = random.NextDouble();
            if (roll < config.threeTraitChance)
                return 3;
            if (roll < config.threeTraitChance + config.twoTraitChance)
                return 2;
            return config.startingTraitsPerUser;
        }

        static (int, int) PairKey(User a, User b) => a.Id < b.Id ? (a.Id, b.Id) : (b.Id, a.Id);

        static int NewSeed()
        {
            var seed = Guid.NewGuid().GetHashCode();
            return seed != 0 ? seed : 1;
        }
    }
}
