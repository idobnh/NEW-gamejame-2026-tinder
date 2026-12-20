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
        /// <summary>Earned only by partial matches (GameConfig.moneyPerPartialMatch).</summary>
        public double Money { get; internal set; }
        public float Reputation { get; internal set; }
        public float MaxReputation => config.maxReputation;

        /// <summary>Seconds of unpaused play.</summary>
        public float Elapsed { get; private set; }

        /// <summary>Seconds between arrivals right now: the time ramp, adjusted for board size.</summary>
        public float SpawnInterval => SpawnSchedule.Interval(config, Elapsed, users.Count);

        /// <summary>Seconds of patience this user loses per second of play.</summary>
        public float DrainSpeed(User user) => DrainSpeed(user.PatienceLevel);

        /// <summary>Seconds of patience a user at this level loses per second of play.</summary>
        public float DrainSpeed(PatienceLevel level)
        {
            var rate = level switch
            {
                PatienceLevel.Low => config.lowPatienceDrain,
                PatienceLevel.Mid => config.midPatienceDrain,
                _ => config.highPatienceDrain,
            };
            return config.patienceDrainSpeed * rate;
        }

        public bool IsPaused { get; private set; }
        public bool IsOver { get; private set; }

        /// <summary>
        /// The tutorial is holding the run while Cupid talks: nothing moves, the player can't drag,
        /// and pausing is ignored.
        /// </summary>
        public bool IsHeld { get; internal set; }

        /// <summary>
        /// A scripted tutorial scene is running: nobody arrives on their own and the run's clock
        /// (Elapsed) doesn't advance. The tutorial places users itself.
        /// </summary>
        internal bool Scripted { get; set; }

        /// <summary>While false, patience doesn't drain (tutorial scenes before patience is introduced).</summary>
        internal bool PatienceDrains { get; set; } = true;

        /// <summary>Whether the player may drag and match right now.</summary>
        public bool CanInteract => !IsHeld && !IsOver && (!IsPaused || config.allowMatchingWhilePaused);

        public RunStats Stats { get; } = new RunStats();

        /// <summary>A user joined the board. Also fired for the starting users, from Start().</summary>
        public event Action<User> UserSpawned;

        public event Action<MatchOutcome> Matched;

        /// <summary>A user ran out of patience. Fired after the user is removed from Users.</summary>
        public event Action<User> UserChurned;

        /// <summary>
        /// A user left the app with patience to spare (the tutorial clearing its board). Costs no
        /// reputation. Fired after the user is removed from Users.
        /// </summary>
        public event Action<User> UserLoggedOff;

        public event Action GameOver;

        /// <summary>Spawns the starting users. Subscribe to the events first.</summary>
        public void Start()
        {
            if (started)
                throw new InvalidOperationException("GameState.Start was already called.");
            started = true;
            SpawnStartingBoard();
        }

        /// <summary>Starts the run with an empty board, in a scripted tutorial scene.</summary>
        internal void StartScripted()
        {
            if (started)
                throw new InvalidOperationException("GameState.Start was already called.");
            started = true;
            Scripted = true;
        }

        internal void SpawnStartingBoard()
        {
            foreach (var traits in StartingBoard.Roll(config, random))
                SpawnUser(traits);
        }

        /// <summary>Takes a user off the board without a churn: no reputation lost, not counted.</summary>
        internal void LogOff(User user)
        {
            if (users.Remove(user))
                UserLoggedOff?.Invoke(user);
        }

        /// <summary>Advances the run. Does nothing while paused or over.</summary>
        public void Tick(float deltaTime)
        {
            if (!started || IsPaused || IsOver || IsHeld || deltaTime <= 0f)
                return;

            if (!Scripted)
                Elapsed += deltaTime;

            DrainPatience(deltaTime);
            if (IsOver || Scripted)
                return;

            spawnProgress += deltaTime / SpawnInterval;
            while (spawnProgress >= 1f)
            {
                spawnProgress -= 1f;
                SpawnUser(random.RollTraits(ArrivalTraitCount()));
            }
        }

        public void SetPaused(bool paused)
        {
            if (!IsOver && !IsHeld)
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
        /// either user is no longer on the board, or either is still chatting after a partial match.
        /// </summary>
        public MatchOutcome? TryMatch(User a, User b)
        {
            if (!CanInteract || a == null || b == null || a == b || !users.Contains(a) || !users.Contains(b))
                return null;
            if (a.IsChatting || b.IsChatting)
                return null;

            var result = Preview(a, b);

            switch (result)
            {
                case MatchResult.Perfect:
                    users.Remove(a);
                    users.Remove(b);
                    Reputation = Math.Min(MaxReputation, Reputation + config.perfectMatchReputationGain);
                    Stats.PerfectMatches++;
                    break;

                case MatchResult.Partial:
                    // Both keep their traits.
                    Refill(a);
                    Refill(b);
                    partialPairs.Add(PairKey(a, b));
                    CountPartialMatch(a);
                    CountPartialMatch(b);
                    StartChat(a);
                    StartChat(b);
                    Money += config.moneyPerPartialMatch;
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
            if (started && !IsOver)
                SpawnUser(random.RollTraits(ArrivalTraitCount()));
        }

        /// <summary>Adds a user with these traits and a freshly rolled patience, or the given one.</summary>
        internal User SpawnUser(IReadOnlyList<Trait> traits, float? patienceSeconds = null)
        {
            var duration = patienceSeconds ?? config.patienceMinSeconds
                + (float)random.NextDouble() * (config.patienceMaxSeconds - config.patienceMinSeconds);
            var user = new User(nextUserId++, traits, duration);
            users.Add(user);
            // The tutorial's ladder doesn't count, so multi-shape arrivals start when they would without it.
            if (!Scripted)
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
                // A chatting user waits, without draining, until the chat is over.
                if (user.IsChatting)
                {
                    user.ChatRemaining = Math.Max(0f, user.ChatRemaining - deltaTime);
                    continue;
                }
                if (!PatienceDrains)
                    continue;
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

        void Refill(User user)
        {
            user.PatienceRemaining = config.partialRefill == PartialRefillMode.Full
                ? user.PatienceDuration
                : Math.Min(user.PatienceDuration, user.PatienceRemaining + config.partialRefillSeconds);
        }

        void StartChat(User user)
        {
            user.ChatDuration = config.partialMatchChatSeconds;
            user.ChatRemaining = config.partialMatchChatSeconds;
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
            if (Stats.Arrivals < config.multiTraitAfterArrivals)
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
