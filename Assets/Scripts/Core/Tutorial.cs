using System;
using System.Collections.Generic;

namespace Jam.Core
{
    /// <summary>What the tutorial holds the run to show (TutorialView draws each one).</summary>
    public enum TutorialMoment { None, Intro, PerfectMatch, OutOfTime, PartialMatch, Patience }

    /// <summary>
    /// The first-time tutorial, Mr. Love's: a few tiny boards before the shift, in the order the
    /// player needs them. Mr. Love introduces himself on an empty board (what he cares about:
    /// money and ratings); then a perfect pair (identical cards) earns a star; a customer alone on
    /// the board, with a short bar, runs out of patience and costs one; a same-colour pair makes
    /// money with a partial match; and that same match shows what it cost the pair's patience (their
    /// bars drop a colour). Each board's match (or walk-out) holds the run while the view shows it
    /// (TutorialMoment); Dismiss moves on, and the next board is dealt once the last one's cards
    /// have gone. Then the normal shift starts. While a moment shows, the run is held
    /// (GameState.IsHeld).
    /// </summary>
    public sealed class Tutorial
    {
        public enum Board { Intro, Perfect, OutOfTime, Partial, FreePlay }

        readonly GameState state;
        readonly GameConfig config;
        readonly Random random;
        readonly List<User> spotlight = new List<User>();

        // A moment that shows once its delay has passed.
        TutorialMoment queued;
        readonly List<User> queuedUsers = new List<User>();
        float queuedDelay;

        // The board dealt next, once the last one's cards have gone, and a short pause after that.
        Board? next;
        float nextDelay;

        // The run as it was at the end of the last tick, before whatever happens next.
        float reputationSeen;
        double moneySeen;

        bool skipped;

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

        /// <summary>A moment shows, or is about to (its delay is running).</summary>
        public bool IsShowingOrQueued => IsBusy;

        /// <summary>
        /// The users the moment is about, left to right as dealt. They may have just left the board
        /// (a perfect match, a walk-out): the view shows them frozen on their way out.
        /// </summary>
        public IReadOnlyList<User> Spotlight => spotlight;

        /// <summary>Reputation just before the moment: the view holds the stars there until the star lands or leaves.</summary>
        public float ReputationBefore { get; private set; }

        /// <summary>Money just before the moment: the view holds the money bar there until the bill lands.</summary>
        public double MoneyBefore { get; private set; }

        /// <summary>
        /// The stars and money counters show from the first board on. During the introduction the
        /// view brings them in with Mr. Love's punchline.
        /// </summary>
        public bool ShowCounters => Current != Board.Intro;

        /// <summary>A board where the player has a pair to match (the drag hint's boards).</summary>
        public bool AwaitsMatch => Current is Board.Perfect or Board.Partial;

        /// <summary>Still on the tutorial's boards: their cards are dealt in the middle of the table.</summary>
        public bool OnLadder => Current != Board.FreePlay;

        /// <summary>The tutorial's boards are over (or were skipped) and normal play has begun.</summary>
        public event Action OpeningFinished;

        /// <summary>Starts the run with Mr. Love's introduction, instead of GameState.Start.</summary>
        public void Begin()
        {
            state.Matched += OnMatched;
            state.UserChurned += OnChurned;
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
            if (next != null)
            {
                // The last board's cards leave at once (so they can't be matched again), and the
                // next board follows once they're gone.
                ClearBoard();
                nextDelay -= deltaTime;
                if (nextDelay > 0f)
                    return;
                var board = next.Value;
                next = null;
                Deal(board);
                return;
            }
            if (queued == TutorialMoment.None || IsShowing)
                return;
            queuedDelay -= deltaTime;
            if (queuedDelay > 0f)
                return;

            spotlight.Clear();
            spotlight.AddRange(queuedUsers);
            var moment = queued;
            queued = TutorialMoment.None;
            queuedUsers.Clear();
            Show(moment);
        }

        /// <summary>
        /// The player pressed on. The partial match's moment goes straight on to the patience one
        /// (same pair, same hold: that match is what cost them); after any other moment the run goes
        /// on, and the next board is dealt when this one is done.
        /// </summary>
        public void Dismiss()
        {
            if (!IsShowing)
                return;
            var moment = Showing;
            if (moment == TutorialMoment.PartialMatch && !skipped)
            {
                Show(TutorialMoment.Patience);
                return;
            }
            Showing = TutorialMoment.None;
            spotlight.Clear();
            state.IsHeld = false;
            if (skipped)
                return;

            switch (moment)
            {
                case TutorialMoment.Intro:
                    Deal(Board.Perfect);
                    break;
                case TutorialMoment.PerfectMatch:
                    DealNext(Board.OutOfTime);
                    break;
                case TutorialMoment.OutOfTime:
                    DealNext(Board.Partial);
                    break;
                case TutorialMoment.Patience:
                    DealNext(Board.FreePlay);
                    break;
            }
            // The new board as dealt, in case it's matched before the next tick.
            Remember();
        }

        /// <summary>Ends the tutorial now: its boards give way to normal play, and nothing more is shown.</summary>
        public void Skip()
        {
            skipped = true;
            queued = TutorialMoment.None;
            queuedUsers.Clear();
            next = null;
            Showing = TutorialMoment.None;
            spotlight.Clear();
            state.IsHeld = false;
            if (Current == Board.FreePlay)
                return;
            ClearBoard();
            FinishOpening();
        }

        void Show(TutorialMoment moment)
        {
            Showing = moment;
            // The patience moment carries on from the partial match's, whose bill has landed by then.
            if (moment != TutorialMoment.Patience)
            {
                ReputationBefore = reputationSeen;
                MoneyBefore = moneySeen;
            }
            state.IsHeld = true;
        }

        /// <summary>The last board's cards leave now, and the next board is dealt a moment after they have gone.</summary>
        void DealNext(Board board)
        {
            next = board;
            nextDelay = config.tutorialNextBoardSeconds;
            ClearBoard();
        }

        void Deal(Board board)
        {
            switch (board)
            {
                case Board.Perfect: DealPerfect(); break;
                case Board.OutOfTime: DealOutOfTime(); break;
                case Board.Partial: DealPartial(); break;
                default: FinishOpening(); break;
            }
        }

        // Boards. Each card is one trait. The lessons' pairs are the very examples their pages draw, so
        // the cards on show look like the tiles beside them.

        /// <summary>The perfect board's pair, both this: blue, one diamond (the MATCH page's two tiles).</summary>
        public static readonly Trait PerfectExample = new Trait(Shape.Triangle, TraitColor.First);

        /// <summary>The partial board's pair: pink diamond and pink circle (the PARTIAL MATCH page's "same color" row).</summary>
        public static readonly Trait[] PartialExample =
        {
            new Trait(Shape.Triangle, TraitColor.Third),
            new Trait(Shape.Circle, TraitColor.Third),
        };

        void DealPerfect()
        {
            Current = Board.Perfect;
            state.SpawnUser(new[] { PerfectExample });
            state.SpawnUser(new[] { PerfectExample });
        }

        /// <summary>
        /// One customer, alone (nobody to match them with), whose short patience drains: they walk
        /// out after GameConfig.tutorialOutOfTimeSeconds.
        /// </summary>
        void DealOutOfTime()
        {
            Current = Board.OutOfTime;
            state.PatienceDrains = true;
            state.SpawnUser(new[] { random.Pick(Trait.All) }, config.tutorialOutOfTimeSeconds);
        }

        /// <summary>The page's same-colour pair, in its order, at full patience that doesn't drain.</summary>
        void DealPartial()
        {
            Current = Board.Partial;
            state.PatienceDrains = false;
            foreach (var trait in PartialExample)
                state.SpawnUser(new[] { trait });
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
            if (skipped || IsBusy || next != null)
                return;
            if (Current == Board.Perfect && outcome.Result == MatchResult.Perfect)
                Queue(TutorialMoment.PerfectMatch, outcome.A, outcome.B);
            else if (Current == Board.Partial && outcome.Result == MatchResult.Partial)
                Queue(TutorialMoment.PartialMatch, outcome.A, outcome.B);
        }

        void OnChurned(User user)
        {
            if (skipped || Current != Board.OutOfTime || IsBusy || next != null)
                return;
            Queue(TutorialMoment.OutOfTime, user);
        }

        bool IsBusy => IsShowing || queued != TutorialMoment.None;

        void Queue(TutorialMoment moment, params User[] users)
        {
            queued = moment;
            queuedDelay = config.cupidDelaySeconds;
            queuedUsers.Clear();
            queuedUsers.AddRange(users);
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
        }
    }
}
