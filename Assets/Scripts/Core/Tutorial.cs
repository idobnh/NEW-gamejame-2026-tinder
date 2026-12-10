using System;
using System.Collections.Generic;

namespace Jam.Core
{
    /// <summary>What Cupid is saying. The words themselves are on the Tutorial prefab.</summary>
    public enum CupidLine { None, Intro, PerfectMatch, PartialMatch, Churn, Impatient, BadMatch }

    /// <summary>What Cupid points at while he talks, besides the users in the spotlight.</summary>
    [Flags]
    public enum TutorialFocus { None = 0, Reputation = 1, Money = 2, Patience = 4 }

    /// <summary>
    /// The first-time tutorial (`start screen tutorial.txt`). Cupid introduces himself, then three
    /// scripted scenes, each a small
    /// board the player acts on before Cupid explains what happened: a perfect match, a partial
    /// match, and a customer running out of patience. Then normal play starts, and Cupid explains
    /// the first impatient customer and the first bad match, once each. While Cupid talks the run
    /// is held (GameState.IsHeld); Dismiss lets it go on.
    /// </summary>
    public sealed class Tutorial
    {
        public enum Scene { Intro, PerfectMatch, PartialMatch, Patience, FreePlay }

        readonly GameState state;
        readonly GameConfig config;
        readonly Random random;
        readonly List<User> spotlight = new List<User>();

        // Something Cupid will say once its delay has passed and, if set, waitForChat has stopped chatting.
        CupidLine queued;
        TutorialFocus queuedFocus;
        readonly List<User> queuedUsers = new List<User>();
        float queuedDelay;
        User waitForChat;

        // After the partial scene's explanation: the pair chats, then the patience scene starts.
        User advanceAfterChat;
        float advanceDelay;

        bool impatientTaught, badMatchTaught, skipped;
        User lastPair;

        public Tutorial(GameState state, GameConfig config)
        {
            this.state = state ?? throw new ArgumentNullException(nameof(state));
            this.config = config ? config : throw new ArgumentNullException(nameof(config));
            random = new Random(state.Seed);
        }

        public Scene Current { get; private set; }

        /// <summary>What Cupid is saying right now; None when he is quiet.</summary>
        public CupidLine Speaking { get; private set; }

        public bool IsSpeaking => Speaking != CupidLine.None;

        /// <summary>
        /// The users Cupid talks about, shown beside him. They may have just left the board (a
        /// perfect match, a churn): the view shows them frozen on their way out.
        /// </summary>
        public IReadOnlyList<User> Spotlight => spotlight;

        public TutorialFocus Focus { get; private set; }

        /// <summary>Patience bars are hidden until the patience scene introduces them.</summary>
        public bool ShowPatience => Current >= Scene.Patience;

        /// <summary>Money is hidden until the partial-match scene introduces it.</summary>
        public bool ShowMoney => Current >= Scene.PartialMatch;

        /// <summary>The three scripted scenes are over (or were skipped) and normal play has begun.</summary>
        public event Action OpeningFinished;

        /// <summary>Starts the run with Cupid's introduction, instead of GameState.Start.</summary>
        public void Begin()
        {
            state.Matched += OnMatched;
            state.UserChurned += OnChurned;
            state.StartScripted();
            state.PatienceDrains = false;
            // Leave room for the perfect match to raise reputation.
            state.Reputation = Math.Max(1f, Math.Min(state.Reputation, state.MaxReputation - config.perfectMatchReputationGain));

            // Cupid introduces himself on an empty board; the first pair arrives when he's done.
            Current = Scene.Intro;
            Speaking = CupidLine.Intro;
            Focus = TutorialFocus.None;
            state.IsHeld = true;
        }

        /// <summary>Advances Cupid's timing. Call after GameState.Tick, with the same time.</summary>
        public void Tick(float deltaTime)
        {
            if (advanceAfterChat != null && !state.IsPaused && !state.IsOver && !state.IsHeld)
            {
                if (advanceAfterChat.IsChatting && OnBoard(advanceAfterChat))
                    return;
                advanceDelay -= deltaTime;
                if (advanceDelay > 0f)
                    return;
                advanceAfterChat = null;
                StartPatienceScene();
                return;
            }
            if (queued == CupidLine.None || IsSpeaking || state.IsPaused || state.IsOver || state.IsHeld)
                return;
            if (waitForChat != null && waitForChat.IsChatting && OnBoard(waitForChat))
                return;
            queuedDelay -= deltaTime;
            if (queuedDelay > 0f)
                return;

            Speaking = queued;
            Focus = queuedFocus;
            spotlight.Clear();
            spotlight.AddRange(queuedUsers);
            queued = CupidLine.None;
            queuedUsers.Clear();
            waitForChat = null;
            state.IsHeld = true;
        }

        /// <summary>The player clicked Cupid away: the run goes on, and the next scene starts.</summary>
        public void Dismiss()
        {
            if (!IsSpeaking)
                return;
            var line = Speaking;
            Speaking = CupidLine.None;
            Focus = TutorialFocus.None;
            spotlight.Clear();
            state.IsHeld = false;

            switch (line)
            {
                case CupidLine.Intro:
                    StartPerfectScene();
                    break;
                case CupidLine.PerfectMatch:
                    StartPartialScene();
                    break;
                case CupidLine.PartialMatch:
                    // Their chat plays out first, so the player sees what a partial match does.
                    advanceAfterChat = lastPair;
                    advanceDelay = config.tutorialAfterChatSeconds;
                    if (advanceAfterChat == null)
                        StartPatienceScene();
                    break;
                case CupidLine.Churn:
                    FinishOpening();
                    break;
            }
        }

        /// <summary>Ends the tutorial now: the scripted scenes give way to normal play, and Cupid says nothing more.</summary>
        public void Skip()
        {
            skipped = true;
            queued = CupidLine.None;
            queuedUsers.Clear();
            waitForChat = null;
            advanceAfterChat = null;
            Speaking = CupidLine.None;
            Focus = TutorialFocus.None;
            spotlight.Clear();
            state.IsHeld = false;
            if (Current == Scene.FreePlay)
                return;
            foreach (var user in new List<User>(state.Users))
                state.LogOff(user);
            FinishOpening();
        }

        void StartPerfectScene()
        {
            Current = Scene.PerfectMatch;
            var trait = random.Pick(Trait.All);
            state.SpawnUser(new[] { trait });
            state.SpawnUser(new[] { trait });
        }

        void StartPartialScene()
        {
            Current = Scene.PartialMatch;
            // Same colour or same shape, never both.
            var first = random.Pick(Trait.All);
            var sameColour = random.Next(2) == 0;
            var others = new List<Trait>();
            foreach (var trait in Trait.All)
                if (trait != first && (sameColour ? trait.Color == first.Color : trait.Shape == first.Shape))
                    others.Add(trait);
            state.SpawnUser(new[] { first });
            state.SpawnUser(new[] { random.Pick(others) });
        }

        void StartPatienceScene()
        {
            foreach (var user in new List<User>(state.Users))
                state.LogOff(user);
            Current = Scene.Patience;
            state.PatienceDrains = true;
            state.SpawnUser(new[] { random.Pick(Trait.All) }, config.tutorialPatienceSeconds);
        }

        void FinishOpening()
        {
            Current = Scene.FreePlay;
            state.Scripted = false;
            state.PatienceDrains = true;
            state.SpawnStartingBoard();
            OpeningFinished?.Invoke();
        }

        void OnMatched(MatchOutcome outcome)
        {
            if (skipped)
                return;
            switch (Current)
            {
                case Scene.PerfectMatch when outcome.Result == MatchResult.Perfect:
                    Queue(CupidLine.PerfectMatch, TutorialFocus.Reputation, outcome.A, outcome.B);
                    break;
                case Scene.PartialMatch when outcome.Result == MatchResult.Partial && !IsBusy && advanceAfterChat == null:
                    // Before their chat: the chat plays out once Cupid is done.
                    Queue(CupidLine.PartialMatch, TutorialFocus.Money, outcome.A, outcome.B);
                    lastPair = outcome.A;
                    break;
                case Scene.FreePlay when outcome.Result == MatchResult.Bad && !badMatchTaught && !IsBusy:
                    badMatchTaught = true;
                    Queue(CupidLine.BadMatch, TutorialFocus.Patience, outcome.A, outcome.B);
                    break;
                case Scene.FreePlay when outcome.Result == MatchResult.Partial && !impatientTaught && !IsBusy:
                    var user = outcome.A.PatienceLevel >= outcome.B.PatienceLevel ? outcome.A : outcome.B;
                    if (user.PatienceLevel == PatienceLevel.High)
                        break;
                    impatientTaught = true;
                    Queue(CupidLine.Impatient, TutorialFocus.Patience, user);
                    waitForChat = user;
                    break;
            }
        }

        void OnChurned(User user)
        {
            if (!skipped && Current == Scene.Patience && !IsBusy)
                Queue(CupidLine.Churn, TutorialFocus.Reputation, user);
        }

        bool OnBoard(User user)
        {
            foreach (var other in state.Users)
                if (other == user)
                    return true;
            return false;
        }

        bool IsBusy => IsSpeaking || queued != CupidLine.None;

        void Queue(CupidLine line, TutorialFocus focus, params User[] users)
        {
            queued = line;
            queuedFocus = focus;
            queuedDelay = config.cupidDelaySeconds;
            queuedUsers.Clear();
            queuedUsers.AddRange(users);
        }
    }
}
