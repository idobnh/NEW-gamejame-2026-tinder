using System;
using System.Collections.Generic;

namespace Jam.Core
{
    /// <summary>
    /// One run of the game: every rule lives here. Views read it and call Preview / TryMatch;
    /// the GameManager drives it with Tick.
    /// </summary>
    public sealed class GameState
    {
        // Ids keep rising across runs, so a view never confuses a user from an earlier run.
        static int nextUserId = 1;

        readonly GameConfig config;
        readonly Random random;
        readonly List<User> users = new List<User>();
        readonly List<User> churned = new List<User>();
        readonly HashSet<(int, int)> partialPairs = new HashSet<(int, int)>();
        float spawnTimer;
        bool started;

        /// <param name="seed">0 picks a new random seed; read it back from <see cref="Seed"/>.</param>
        public GameState(GameConfig config, int seed)
        {
            this.config = config ? config : throw new ArgumentNullException(nameof(config));
            Seed = seed != 0 ? seed : NewSeed();
            random = new Random(Seed);
            Reputation = Math.Min(config.startingReputation, config.maxReputation);
            spawnTimer = SpawnSchedule.Interval(config, 0f);
        }

        /// <summary>The seed this run uses. Passing it to a new GameState with the same config replays the run.</summary>
        public int Seed { get; }

        public IReadOnlyList<User> Users => users;
        public double Money { get; private set; }
        public float IncomePerSecond => users.Count * config.revenuePerUserPerSecond;
        public float Reputation { get; private set; }
        public float MaxReputation => config.maxReputation;

        /// <summary>Seconds of unpaused play.</summary>
        public float Elapsed { get; private set; }

        /// <summary>Seconds between arrivals right now.</summary>
        public float SpawnInterval => SpawnSchedule.Interval(config, Elapsed);

        /// <summary>The most traits a user can have.</summary>
        public int MaxTraitsPerUser => config.maxTraitsPerUser;

        public bool IsPaused { get; private set; }
        public bool IsOver { get; private set; }

        /// <summary>Whether the player may drag and match right now.</summary>
        public bool CanInteract => !IsOver && (!IsPaused || config.allowMatchingWhilePaused);

        public RunStats Stats { get; } = new RunStats();

        /// <summary>A user joined the board. Also fired for the starting users, from Start().</summary>
        public event Action<User> UserSpawned;

        public event Action<MatchOutcome> Matched;

        /// <summary>A user ran out of patience. Fired after the user is removed from Users.</summary>
        public event Action<User> UserChurned;

        public event Action GameOver;

        /// <summary>Spawns the starting users. Subscribe to the events first.</summary>
        public void Start()
        {
            if (started)
                throw new InvalidOperationException("GameState.Start was already called.");
            started = true;
            foreach (var traits in StartingBoard.Roll(config, random))
                SpawnUser(traits);
        }

        /// <summary>Advances the run. Does nothing while paused or over.</summary>
        public void Tick(float deltaTime)
        {
            if (!started || IsPaused || IsOver || deltaTime <= 0f)
                return;

            Elapsed += deltaTime;
            Money += IncomePerSecond * (double)deltaTime;

            DrainPatience(deltaTime);
            if (IsOver)
                return;

            spawnTimer -= deltaTime;
            while (spawnTimer <= 0f)
            {
                SpawnUser(random.RollTraits(config.startingTraitsPerUser));
                spawnTimer += SpawnInterval;
            }
        }

        public void SetPaused(bool paused)
        {
            if (!IsOver)
                IsPaused = paused;
        }

        /// <summary>What dropping a on b would do. Changes nothing.</summary>
        public MatchResult Preview(User a, User b)
        {
            var result = MatchRules.Classify(a.Traits, b.Traits);
            // The ban targets the loop where two users refill each other forever; a perfect match
            // ends the loop by itself, so it stays allowed.
            if (result == MatchResult.Partial && config.banRepeatPairs && partialPairs.Contains(PairKey(a, b)))
                return MatchResult.Bad;
            return result;
        }

        /// <summary>
        /// Matches a with b. Returns null if interaction isn't allowed, a and b are the same user,
        /// or either user is no longer on the board.
        /// </summary>
        public MatchOutcome? TryMatch(User a, User b)
        {
            if (!CanInteract || a == null || b == null || a == b || !users.Contains(a) || !users.Contains(b))
                return null;

            var result = Preview(a, b);
            Trait? addedToA = null;
            Trait? addedToB = null;

            switch (result)
            {
                case MatchResult.Perfect:
                    users.Remove(a);
                    users.Remove(b);
                    Reputation = Math.Min(MaxReputation, Reputation + config.perfectMatchReputationGain);
                    Stats.PerfectMatches++;
                    break;

                case MatchResult.Partial:
                    // Both picks read the traits from before either user changes.
                    addedToA = PickNewTrait(a, b);
                    addedToB = PickNewTrait(b, a);
                    Refill(a);
                    Refill(b);
                    GiveTrait(a, addedToA);
                    GiveTrait(b, addedToB);
                    partialPairs.Add(PairKey(a, b));
                    Stats.PartialMatches++;
                    break;

                case MatchResult.Bad:
                    // Users this drops to zero churn on the next Tick, so churning has one path.
                    a.PatienceRemaining -= config.badMatchPatiencePenaltySeconds;
                    b.PatienceRemaining -= config.badMatchPatiencePenaltySeconds;
                    Stats.BadMatches++;
                    break;
            }

            var outcome = new MatchOutcome(a, b, result, addedToA, addedToB);
            Matched?.Invoke(outcome);
            return outcome;
        }

        /// <summary>Spawns one user immediately (debug key N).</summary>
        public void DebugSpawn()
        {
            if (started && !IsOver)
                SpawnUser(random.RollTraits(config.startingTraitsPerUser));
        }

        /// <summary>Adds a user with these traits and a freshly rolled patience.</summary>
        internal User SpawnUser(IReadOnlyList<Trait> traits)
        {
            var duration = config.patienceMinSeconds
                + (float)random.NextDouble() * (config.patienceMaxSeconds - config.patienceMinSeconds);
            var user = new User(nextUserId++, traits, duration);
            users.Add(user);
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
                user.PatienceRemaining -= deltaTime;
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

        void Refill(User user)
        {
            user.PatienceRemaining = config.partialRefill == PartialRefillMode.Full
                ? user.PatienceDuration
                : Math.Min(user.PatienceDuration, user.PatienceRemaining + config.partialRefillSeconds);
        }

        Trait? PickNewTrait(User user, User partner)
        {
            if (user.Traits.Count >= config.maxTraitsPerUser)
                return null;

            if (config.newTraitSource == NewTraitSource.FromPartner)
            {
                var fromPartner = user.Traits.Missing(partner.Traits);
                if (fromPartner.Count > 0)
                    return random.Pick(fromPartner);
            }

            var missing = user.Traits.Missing();
            return missing.Count > 0 ? random.Pick(missing) : (Trait?)null;
        }

        void GiveTrait(User user, Trait? trait)
        {
            if (trait == null)
                return;
            user.AddTrait(trait.Value);
            if (user.Traits.Count == config.maxTraitsPerUser)
                Stats.UsersReachedMaxTraits++;
        }

        static (int, int) PairKey(User a, User b) => a.Id < b.Id ? (a.Id, b.Id) : (b.Id, a.Id);

        static int NewSeed()
        {
            var seed = Guid.NewGuid().GetHashCode();
            return seed != 0 ? seed : 1;
        }
    }
}
