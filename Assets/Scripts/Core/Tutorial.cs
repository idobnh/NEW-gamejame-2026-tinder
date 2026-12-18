using System;
using System.Collections.Generic;

namespace Jam.Core
{
    /// <summary>What the tutorial holds the run to show. The view draws each one without words.</summary>
    public enum TutorialMoment { None, Intro, PerfectMatch, PartialMatch, BadMatch, WalkOut, MultiShape }

    /// <summary>
    /// The first-time tutorial, "Cupid's ladder": a ladder of tiny boards before the shift, each
    /// teaching one rule so nothing else could explain what the player sees. Cupid introduces
    /// himself on an empty board; then a perfect pair (identical cards), a colour-only partial pair,
    /// a shape-only partial pair, a pair with nothing in common, and one customer alone who runs out
    /// of patience. Each board's match (or walk-out) freezes the run while the view shows why it came
    /// out as it did (TutorialMoment); Dismiss moves on. Then the normal shift starts, and the first
    /// customer with more than one shape gets a short moment of their own.
    /// While a moment shows, the run is held (GameState.IsHeld).
    /// </summary>
    public sealed class Tutorial
    {
        public enum Board { Intro, Perfect, ColourPartial, ShapePartial, Bad, WalkOut, FreePlay }

        readonly GameState state;
        readonly GameConfig config;
        readonly Random random;
        readonly List<User> spotlight = new List<User>();
        readonly List<float> patienceBefore = new List<float>();

        // A moment that shows once its delay has passed.
        TutorialMoment queued;
        readonly List<User> queuedUsers = new List<User>();
        readonly List<float> queuedPatience = new List<float>();
        float queuedDelay;

        // After the colour partial: the pair chats, then the next board is dealt.
        User advanceAfterChat;
        float advanceDelay;

        // The run as it was at the end of the last tick, before whatever happens next.
        float reputationSeen;
        double moneySeen;
        readonly Dictionary<User, float> patienceSeen = new Dictionary<User, float>();

        bool moneyIntroduced, multiShapeTaught, skipped;

        public Tutorial(GameState state, GameConfig config)
        {
            this.state = state ?? throw new ArgumentNullException(nameof(state));
            this.config = config ? config : throw new ArgumentNullException(nameof(config));
            random = new Random(state.Seed);
        }

        public Board Current { get; private set; }

        /// <summary>What the run is held for right now; None while the player plays.</summary>
        public TutorialMoment Showing { get; private set; }

        public bool IsShowing => Showing != TutorialMoment.None;

        /// <summary>
        /// The users the moment is about, left to right as dealt. They may have just left the board
        /// (a perfect match, a walk-out): the view shows them frozen on their way out.
        /// </summary>
        public IReadOnlyList<User> Spotlight => spotlight;

        /// <summary>How full each spotlit user's patience was just before the moment (0–1), so the view can act the change out.</summary>
        public IReadOnlyList<float> PatienceBefore => patienceBefore;

        /// <summary>Reputation just before the moment: the view holds the stars there until the star lands or leaves.</summary>
        public float ReputationBefore { get; private set; }

        /// <summary>Money just before the moment: the view holds the money bar there until the bill lands.</summary>
        public double MoneyBefore { get; private set; }

        /// <summary>Patience bars are hidden on the first board and show from the first partial board on.</summary>
        public bool ShowPatience => Current >= Board.ColourPartial;

        /// <summary>The money pill shows once the first partial match has made some.</summary>
        public bool ShowMoney => moneyIntroduced || Current == Board.FreePlay;

        /// <summary>A ladder board where the player has a pair to match (the drag hint's boards).</summary>
        public bool AwaitsMatch => Current >= Board.Perfect && Current <= Board.Bad;

        /// <summary>The ladder is over (or was skipped) and normal play has begun.</summary>
        public event Action OpeningFinished;

        /// <summary>Starts the run with Cupid's introduction, instead of GameState.Start.</summary>
        public void Begin()
        {
            state.Matched += OnMatched;
            state.UserChurned += OnChurned;
            state.UserSpawned += OnSpawned;
            state.StartScripted();
            state.PatienceDrains = false;
            // Leave room for the perfect match to raise reputation.
            state.Reputation = Math.Max(1f, Math.Min(state.Reputation, state.MaxReputation - config.perfectMatchReputationGain));

            Current = Board.Intro;
            Remember();
            Show(TutorialMoment.Intro);
        }

        /// <summary>Advances the tutorial's timing. Call after GameState.Tick, with the same time.</summary>
        public void Tick(float deltaTime)
        {
            Advance(deltaTime);
            Remember();
        }

        void Advance(float deltaTime)
        {
            if (state.IsPaused || state.IsOver || state.IsHeld)
                return;
            if (advanceAfterChat != null)
            {
                if (advanceAfterChat.IsChatting && OnBoard(advanceAfterChat))
                    return;
                // The chat is over: the pair leaves at once (so it can't be matched again), and
                // the next board follows a moment later.
                ClearBoard();
                advanceDelay -= deltaTime;
                if (advanceDelay > 0f)
                    return;
                advanceAfterChat = null;
                DealShapePartial();
                return;
            }
            if (queued == TutorialMoment.None || IsShowing)
                return;
            queuedDelay -= deltaTime;
            if (queuedDelay > 0f)
                return;
            if (queued == TutorialMoment.MultiShape && !OnBoard(queuedUsers[0]))
            {
                // Gone before the moment came: the next one gets it instead.
                queued = TutorialMoment.None;
                queuedUsers.Clear();
                multiShapeTaught = false;
                return;
            }

            spotlight.Clear();
            spotlight.AddRange(queuedUsers);
            patienceBefore.Clear();
            patienceBefore.AddRange(queuedPatience);
            var moment = queued;
            queued = TutorialMoment.None;
            queuedUsers.Clear();
            queuedPatience.Clear();
            Show(moment);
        }

        /// <summary>The player clicked on: the run goes on, and the next board is dealt when this one is done.</summary>
        public void Dismiss()
        {
            if (!IsShowing)
                return;
            var moment = Showing;
            Showing = TutorialMoment.None;
            spotlight.Clear();
            patienceBefore.Clear();
            state.IsHeld = false;
            if (skipped)
                return;

            switch (moment)
            {
                case TutorialMoment.Intro:
                    DealPerfect();
                    break;
                case TutorialMoment.PerfectMatch:
                    DealColourPartial();
                    break;
                case TutorialMoment.PartialMatch when Current == Board.ColourPartial:
                    // The first partial's chat plays out, so the player sees what a date does.
                    advanceAfterChat = state.Users.Count > 0 ? state.Users[0] : null;
                    advanceDelay = config.tutorialAfterChatSeconds;
                    if (advanceAfterChat == null)
                        DealShapePartial();
                    break;
                case TutorialMoment.PartialMatch:
                    // The second one is known by now: straight on.
                    ClearBoard();
                    DealBad();
                    break;
                case TutorialMoment.BadMatch:
                    ClearBoard();
                    DealWalkOut();
                    break;
                case TutorialMoment.WalkOut:
                    FinishOpening();
                    break;
            }
            // The new board as dealt, in case it's matched before the next tick.
            Remember();
        }

        /// <summary>Ends the tutorial now: the ladder gives way to normal play, and nothing more is shown.</summary>
        public void Skip()
        {
            skipped = true;
            queued = TutorialMoment.None;
            queuedUsers.Clear();
            queuedPatience.Clear();
            advanceAfterChat = null;
            Showing = TutorialMoment.None;
            spotlight.Clear();
            patienceBefore.Clear();
            state.IsHeld = false;
            if (Current == Board.FreePlay)
                return;
            ClearBoard();
            FinishOpening();
        }

        void Show(TutorialMoment moment)
        {
            Showing = moment;
            ReputationBefore = reputationSeen;
            MoneyBefore = moneySeen;
            state.IsHeld = true;
        }

        // Boards. Each 1-shape card is one trait; the pair's relation is fixed, the traits random.

        void DealPerfect()
        {
            Current = Board.Perfect;
            var trait = random.Pick(Trait.All);
            state.SpawnUser(new[] { trait });
            state.SpawnUser(new[] { trait });
        }

        void DealColourPartial()
        {
            Current = Board.ColourPartial;
            var first = random.Pick(Trait.All);
            DealPair(first, Other(trait => trait.Color == first.Color && trait.Shape != first.Shape), config.tutorialPartialPatience);
        }

        void DealShapePartial()
        {
            Current = Board.ShapePartial;
            var first = random.Pick(Trait.All);
            DealPair(first, Other(trait => trait.Shape == first.Shape && trait.Color != first.Color), config.tutorialPartialPatience);
        }

        void DealBad()
        {
            Current = Board.Bad;
            var first = random.Pick(Trait.All);
            DealPair(first, Other(trait => trait.Shape != first.Shape && trait.Color != first.Color), 1f);
        }

        void DealWalkOut()
        {
            Current = Board.WalkOut;
            state.PatienceDrains = true;
            var user = state.SpawnUser(new[] { random.Pick(Trait.All) }, config.tutorialPatienceSeconds);
            user.PatienceRemaining = user.PatienceDuration * config.tutorialWalkOutPatience;
        }

        void DealPair(Trait first, Trait second, float patience01)
        {
            foreach (var trait in new[] { first, second })
            {
                var user = state.SpawnUser(new[] { trait });
                user.PatienceRemaining = user.PatienceDuration * patience01;
            }
        }

        Trait Other(Predicate<Trait> fits)
        {
            var options = new List<Trait>();
            foreach (var trait in Trait.All)
                if (fits(trait))
                    options.Add(trait);
            return random.Pick(options);
        }

        void ClearBoard()
        {
            foreach (var user in new List<User>(state.Users))
                state.LogOff(user);
        }

        void FinishOpening()
        {
            Current = Board.FreePlay;
            state.Scripted = false;
            state.PatienceDrains = true;
            state.SpawnStartingBoard();
            OpeningFinished?.Invoke();
        }

        void OnMatched(MatchOutcome outcome)
        {
            if (skipped || IsBusy || advanceAfterChat != null)
                return;
            var expected = Current switch
            {
                Board.Perfect => MatchResult.Perfect,
                Board.ColourPartial or Board.ShapePartial => MatchResult.Partial,
                Board.Bad => MatchResult.Bad,
                _ => (MatchResult?)null,
            };
            if (outcome.Result != expected)
                return;
            if (outcome.Result == MatchResult.Partial)
                moneyIntroduced = true;
            var moment = outcome.Result switch
            {
                MatchResult.Perfect => TutorialMoment.PerfectMatch,
                MatchResult.Partial => TutorialMoment.PartialMatch,
                _ => TutorialMoment.BadMatch,
            };
            Queue(moment, outcome.A, outcome.B);
        }

        void OnSpawned(User user)
        {
            if (skipped || Current != Board.FreePlay || multiShapeTaught || IsBusy || user.Traits.Count < 2)
                return;
            multiShapeTaught = true;
            Queue(TutorialMoment.MultiShape, user);
            queuedDelay += config.tutorialArrivalDelaySeconds;
        }

        void OnChurned(User user)
        {
            if (!skipped && Current == Board.WalkOut && !IsBusy)
                Queue(TutorialMoment.WalkOut, user);
        }

        bool OnBoard(User user)
        {
            foreach (var other in state.Users)
                if (other == user)
                    return true;
            return false;
        }

        bool IsBusy => IsShowing || queued != TutorialMoment.None;

        void Queue(TutorialMoment moment, params User[] users)
        {
            queued = moment;
            queuedDelay = config.cupidDelaySeconds;
            queuedUsers.Clear();
            queuedUsers.AddRange(users);
            queuedPatience.Clear();
            foreach (var user in users)
                queuedPatience.Add(patienceSeen.TryGetValue(user, out var seen) ? seen : user.Patience01);
        }

        /// <summary>
        /// Notes the run as it is now, so the next event can be shown from what came before it. Not
        /// while an event waits to show: what was seen before it is what the moment needs.
        /// </summary>
        void Remember()
        {
            if (IsBusy)
                return;
            reputationSeen = state.Reputation;
            moneySeen = state.Money;
            patienceSeen.Clear();
            if (Current == Board.FreePlay)
                return;
            foreach (var user in state.Users)
                patienceSeen[user] = user.Patience01;
        }
    }
}
