using System;
using System.Collections.Generic;

namespace Jam.Core
{
    /// <summary>
    /// One run of the game: every rule lives here. Views read it and call Preview / TryMatch;
    /// the GameManager drives it with Tick.
    /// </summary>
    /// <remarks>
    /// Stub (step A0): the matching rule is simplified and the playtest options in GameConfig
    /// (refill mode, trait source, repeat-pair ban, rate ramp) are ignored. Steps A1–A6 replace
    /// the logic without changing this public surface.
    /// </remarks>
    public sealed class GameState
    {
        // Ids keep rising across runs, so a view never confuses a user from an earlier run.
        static int nextUserId = 1;

        readonly GameConfig config;
        readonly Random random;
        readonly List<User> users = new List<User>();
        readonly List<User> churned = new List<User>();
        float spawnTimer;
        bool started;

        public GameState(GameConfig config, int seed)
        {
            this.config = config ? config : throw new ArgumentNullException(nameof(config));
            random = new Random(seed != 0 ? seed : Environment.TickCount);
            Reputation = config.startingReputation;
            spawnTimer = config.initialSpawnInterval;
        }

        public IReadOnlyList<User> Users => users;
        public double Money { get; private set; }
        public float IncomePerSecond => users.Count * config.revenuePerUserPerSecond;
        public float Reputation { get; private set; }
        public float MaxReputation => config.maxReputation;

        /// <summary>Seconds of unpaused play.</summary>
        public float Elapsed { get; private set; }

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
            for (var i = 0; i < config.startingUsers; i++)
                Spawn();
        }

        /// <summary>Advances the run. Does nothing while paused or over.</summary>
        public void Tick(float deltaTime)
        {
            if (!started || IsPaused || IsOver || deltaTime <= 0f)
                return;

            Elapsed += deltaTime;
            Money += IncomePerSecond * deltaTime;

            DrainPatience(deltaTime);
            if (IsOver)
                return;

            spawnTimer -= deltaTime;
            while (spawnTimer <= 0f)
            {
                Spawn();
                spawnTimer += CurrentSpawnInterval();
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
            // Stub rule: replaced by MatchRules.Classify in step A3.
            if (SameTraits(a, b))
                return MatchResult.Perfect;
            var x = a.Traits[0];
            var y = b.Traits[0];
            return x.Shape == y.Shape || x.Color == y.Color ? MatchResult.Partial : MatchResult.Bad;
        }

        /// <summary>Matches a with b. Returns null if interaction isn't allowed or either user is gone.</summary>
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
                    a.PatienceRemaining = a.PatienceDuration;
                    b.PatienceRemaining = b.PatienceDuration;
                    addedToA = PickNewTrait(a);
                    addedToB = PickNewTrait(b);
                    GiveTrait(a, addedToA);
                    GiveTrait(b, addedToB);
                    Stats.PartialMatches++;
                    break;

                case MatchResult.Bad:
                    a.PatienceRemaining -= config.badMatchPatiencePenaltySeconds;
                    b.PatienceRemaining -= config.badMatchPatiencePenaltySeconds;
                    Stats.BadMatches++;
                    break;
            }

            var outcome = new MatchOutcome(a, b, result, addedToA, addedToB);
            Matched?.Invoke(outcome);
            return outcome;
        }

        public void DebugSpawn()
        {
            if (started && !IsOver)
                Spawn();
        }

        void Spawn()
        {
            var duration = config.patienceMinSeconds
                + (float)random.NextDouble() * (config.patienceMaxSeconds - config.patienceMinSeconds);
            var user = new User(nextUserId++, Trait.All[random.Next(Trait.All.Count)], duration);
            users.Add(user);
            Stats.PeakUsers = Math.Max(Stats.PeakUsers, users.Count);
            UserSpawned?.Invoke(user);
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

            foreach (var user in churned)
            {
                Reputation -= config.churnReputationLoss;
                Stats.UsersChurned++;
                UserChurned?.Invoke(user);
            }

            if (Reputation <= 0f)
            {
                Reputation = 0f;
                IsOver = true;
                GameOver?.Invoke();
            }
        }

        float CurrentSpawnInterval()
        {
            var steps = (float)Math.Floor(Elapsed / config.spawnIntervalReductionEvery);
            return Math.Max(config.minSpawnInterval, config.initialSpawnInterval - config.spawnIntervalReduction * steps);
        }

        Trait? PickNewTrait(User user)
        {
            if (user.Traits.Count >= config.maxTraitsPerUser)
                return null;
            var missing = new List<Trait>(Trait.All.Count);
            foreach (var trait in Trait.All)
                if (!Contains(user, trait))
                    missing.Add(trait);
            return missing[random.Next(missing.Count)];
        }

        void GiveTrait(User user, Trait? trait)
        {
            if (trait == null)
                return;
            user.AddTrait(trait.Value);
            if (user.Traits.Count == config.maxTraitsPerUser)
                Stats.UsersReachedMaxTraits++;
        }

        static bool SameTraits(User a, User b)
        {
            if (a.Traits.Count != b.Traits.Count)
                return false;
            foreach (var trait in a.Traits)
                if (!Contains(b, trait))
                    return false;
            return true;
        }

        static bool Contains(User user, Trait trait)
        {
            foreach (var own in user.Traits)
                if (own == trait)
                    return true;
            return false;
        }
    }
}
