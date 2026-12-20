using System;
using System.Collections.Generic;
using System.Text;
using Jam.Core;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Jam.View
{
    /// <summary>
    /// Shows Mr. Love's tutorial (GameManager.Tutorial). When the tutorial holds the run
    /// (Tutorial.Showing), the moment freezes: time slows to a stop with a soft flash, the cards it is
    /// about glide to the right of the screen, tilted a little, and every other card is hidden, so the
    /// table stays clean. Its page builds up on the left, piece by piece: the title at the top, then a
    /// white panel with the rule drawn on it (the artists' tiles, signs and outcomes). Mr. Love stands
    /// small at the bottom left and writes his two lines beside himself, letter by letter, each letter
    /// hopping into place (the second after a short pause). A press while he writes shows the rest;
    /// once it's all there, "Press anything to continue" fades in under his lines, and a press (any
    /// key, any mouse button or a touch) moves on.
    /// <list type="bullet">
    /// <item>Introduction, on the empty board: WELCOME with Mr. Love big beside it, his first line; a
    /// press, then his second line (if any) and his punchline popping into a white pill, as the stars
    /// and money counters fade in; a press.</item>
    /// <item>Perfect match: MATCH; the star flies into the stars counter on the press.</item>
    /// <item>Out of time: OUT OF TIME; the panel's bar drains in step with the card's own, then "=" and
    /// a lost star pop in; as Mr. Love says the stars running out is the end, a second row pops in:
    /// no stars = FIRED!. The drain loops until the press, when a star breaks off the counter.</item>
    /// <item>Partial match: PARTIAL MATCH; the bill flies into the money counter on the press, and the
    /// same freeze goes on to the patience page.</item>
    /// <item>Patience: PATIENCE; the panel's green, orange and red bars drain together, red fastest, and
    /// the pair's bars drop from green to orange as the orange one swells.</item>
    /// </list>
    /// Mr. Love's lines are on this component (the prefab), with the game's star, bill, down arrow and
    /// heart written in by sprite tags. In play, the first time the stars are nearly gone, the stars
    /// pill flashes red and shakes. On the Tutorial prefab, placed in Game.unity;
    /// AgentScripts/BuildTutorial.cs builds its pages.
    /// </summary>
    // After the board and drag code, so the click that moves on can't also pick up a card.
    [DefaultExecutionOrder(200)]
    public sealed class TutorialView : MonoBehaviour
    {
        private enum Phase { Idle, Freezing, GlidingOut, Showing, GlidingBack, Resuming }

        private struct ShownCard
        {
            public Transform Root;
            public CardView Card;
            public Vector3 Home;
            public Vector3 HomeScale;
            public Quaternion HomeRotation;
            public Vector3 Target;
            public Vector3 TargetScale;
            public Quaternion TargetRotation;
        }

        /// <summary>One moment's page: its pieces pop in one after another.</summary>
        [Serializable]
        private sealed class Page
        {
            public CanvasGroup root;
            [Tooltip("In the order they pop in: the title, the panel, then what's on the panel.")]
            public RectTransform[] pieces;
        }

        /// <summary>Mr. Love's two lines for a moment: the second is written after the first, after a pause.</summary>
        [Serializable]
        private sealed class Lines
        {
            [TextArea(1, 3)] public string first;
            [TextArea(1, 3)] public string second;

            public Lines() { }

            public Lines(string first, string second)
            {
                this.first = first;
                this.second = second;
            }
        }

        [Tooltip("Falls back to GameManager.Instance when empty.")]
        [SerializeField] private GameManager manager;
        [Tooltip("Falls back to the BoardView in the scene when empty.")]
        [SerializeField] private BoardView board;
        [Tooltip("Falls back to the TopBarView in the scene when empty.")]
        [SerializeField] private TopBarView topBar;

        [Header("Freeze")]
        [Tooltip("Seconds time takes to slow to a stop when the tutorial steps in.")]
        [SerializeField, Min(0.01f)] private float freezeSeconds = 0.35f;
        [Tooltip("A soft full-screen flash as time stops.")]
        [SerializeField] private Image flash;
        [SerializeField, Range(0, 1)] private float flashAlpha = 0.35f;
        [SerializeField, Min(0.01f)] private float flashSeconds = 0.5f;
        [Tooltip("Seconds time takes to get back to full speed afterwards.")]
        [SerializeField, Min(0.01f)] private float resumeSeconds = 0.3f;
        [Tooltip("Seconds after time is back to full speed before the run goes on, so exits that were frozen finish first.")]
        [SerializeField, Min(0)] private float settleSeconds = 0.35f;

        [Header("Cards on show")]
        [Tooltip("Middle of the cards on show, as a point on the screen (0–1): right of the page's panel.")]
        [SerializeField] private Vector2 showAt = new Vector2(0.76f, 0.47f);
        [Tooltip("Height of a card on show, as a share of the screen's height, unless the row needs to be smaller to fit.")]
        [SerializeField, Range(0.1f, 0.9f)] private float showHeight = 0.29f;
        [Tooltip("Space between two cards on show, as a share of the screen's height.")]
        [SerializeField, Range(0, 0.5f)] private float showGap = 0.05f;
        [Tooltip("The most width the row of cards on show takes, as a share of the screen's width.")]
        [SerializeField, Range(0.1f, 1f)] private float showWidth = 0.36f;
        [Tooltip("How far the cards on show lean, in degrees: the left one one way, the right one the other, a lone one a little.")]
        [SerializeField] private float showTilt = 6f;
        [Tooltip("Seconds the cards take to glide over, and back.")]
        [SerializeField, Min(0.01f)] private float glideSeconds = 0.5f;

        [Header("Pages")]
        [SerializeField] private Page introPage;
        [SerializeField] private Page perfectPage;
        [SerializeField] private Page outOfTimePage;
        [SerializeField] private Page partialPage;
        [SerializeField] private Page patiencePage;
        [Tooltip("Seconds after the moment opens that its first piece pops in, the seconds between pieces, and how long a pop takes.")]
        [SerializeField, Min(0)] private float pageDelay = 0.1f;
        [SerializeField, Min(0)] private float pieceStep = 0.1f;
        [SerializeField, Min(0.01f)] private float popSeconds = 0.35f;
        [Tooltip("Seconds the page takes to fade out when the moment is over.")]
        [SerializeField, Min(0.01f)] private float pageOutSeconds = 0.2f;

        [Header("Introduction")]
        [Tooltip("The white pill Mr. Love's punchline pops into, after the first press.")]
        [SerializeField] private RectTransform punchlinePill;
        [SerializeField] private TMP_Text punchlineText;

        [Header("Out of time")]
        [Tooltip("The panel's patience bar: it drains, in step with the card's own, and fills again, until the press.")]
        [SerializeField] private Image drainFill;
        [Tooltip("\"=\" and the lost star: they pop in the first time the bar is empty.")]
        [SerializeField] private RectTransform[] drainOutcome;
        [Tooltip("The panel's second row, \"rating\": no stars = FIRED!. It pops in as Mr. Love starts his " +
                 "second line (no stars left, out of business), once the lost star is in.")]
        [SerializeField] private RectTransform[] firedRow;
        [SerializeField, Min(0.01f)] private float drainSeconds = 1.5f;
        [Tooltip("Seconds the bar (on the patience page, the bars) stays empty, then takes to fill again, each time round.")]
        [SerializeField, Min(0)] private float drainHoldSeconds = 1f;
        [SerializeField, Min(0.01f)] private float drainRefillSeconds = 0.4f;

        [Header("Patience")]
        [Tooltip("The fills of the panel's three bars, green, orange and red: they drain together, each at its " +
                 "level's rate (GameConfig), so red runs out first and green last, and fill again, until the press.")]
        [SerializeField] private Image[] patienceRows;
        [Tooltip("Seconds the green bar takes to run out; orange and red take less, by their drain rates.")]
        [SerializeField, Min(0.1f)] private float patienceDrainSeconds = 3f;
        [Tooltip("Seconds after the page is built that the cards' bars drop to orange, and how long the drop's flash takes.")]
        [SerializeField, Min(0)] private float levelDropAfter = 0.5f;
        [SerializeField, Min(0.01f)] private float levelDropSeconds = 0.45f;
        [Tooltip("How much the panel's orange bar swells, once, as the cards' bars turn orange.")]
        [SerializeField] private float litScale = 1.15f;

        [Header("Star and bill")]
        [Tooltip("What flies from the page into its counter on the press: a star (perfect match), a bill (partial match).")]
        [SerializeField] private Image flyer;
        [Tooltip("Where they set off from: the star of \"★ rating\", the first money tile.")]
        [SerializeField] private RectTransform starFrom;
        [SerializeField] private RectTransform moneyFrom;
        [SerializeField] private Sprite starIcon;
        [SerializeField] private Sprite moneyIcon;
        [Tooltip("Seconds a star or bill takes to fly into its counter, and how high its path arcs (canvas units).")]
        [SerializeField, Min(0.01f)] private float flightSeconds = 0.6f;
        [SerializeField] private float flightArc = 140f;
        [Tooltip("Where a star (or bill) lands in its counter, or a star leaves it: a big copy that grows and fades, " +
                 "and sparks that fly out, so the change shows even when it is a quarter of a star.")]
        [SerializeField] private RectTransform burst;
        [SerializeField, Min(0.01f)] private float burstSeconds = 0.7f;
        [SerializeField] private float burstScale = 2.6f;
        [Tooltip("How far the sparks fly, in canvas units.")]
        [SerializeField] private float sparkDistance = 110f;
        [SerializeField] private Color lossBurstColour = new Color(1f, 0.35f, 0.35f);
        [Tooltip("In play, the first time reputation falls to this share of the most (2 of 5 stars), the stars pill flashes red and shakes.")]
        [SerializeField, Range(0, 1)] private float warnBelow = 0.4f;

        [Header("Moving on")]
        [Tooltip("Seconds after the moment is built and the lines written before a press moves on.")]
        [SerializeField, Min(0)] private float continueDelay = 0.6f;
        [Tooltip("\"Press anything to continue\": fades in once a press moves on, this far under the lines (or the punchline).")]
        [SerializeField] private TMP_Text continueText;
        [SerializeField] private float continueGap = 14f;
        [SerializeField, Min(0.01f)] private float continueFadeSeconds = 0.4f;

        [Header("Mr. Love")]
        [Tooltip("Mr. Love and his lines.")]
        [SerializeField] private CanvasGroup dialogue;
        [SerializeField] private RectTransform cupid;
        [Tooltip("Where Mr. Love stands, and how big: in the introduction (beside WELCOME), and in every other moment (bottom left).")]
        [SerializeField] private RectTransform cupidIntroSpot;
        [SerializeField] private RectTransform cupidSpot;
        [Tooltip("How far Mr. Love slides in from the left, in canvas units.")]
        [SerializeField] private float cupidSlide = 300f;
        [SerializeField, Min(0.01f)] private float dialogueInSeconds = 0.35f;
        [Tooltip("How high Mr. Love hops (canvas units) and for how long.")]
        [SerializeField] private float hopHeight = 30f;
        [SerializeField, Min(0.01f)] private float hopSeconds = 0.4f;
        [Tooltip("When a customer walks out he shakes: this far (canvas units), for this long.")]
        [SerializeField] private float shakeDistance = 12f;
        [SerializeField, Min(0.01f)] private float shakeSeconds = 0.6f;

        [Header("Mr. Love's lines")]
        [Tooltip("Written letter by letter (TextReveal on it hops each new letter in).")]
        [SerializeField] private TMP_Text lineText;
        [Tooltip("Where his lines are written: in the introduction (centred under WELCOME), and beside him in every other moment.")]
        [SerializeField] private RectTransform lineIntroSpot;
        [SerializeField] private RectTransform lineSpot;
        [SerializeField] private TextAlignmentOptions introAlignment = TextAlignmentOptions.Top;
        [SerializeField] private TextAlignmentOptions lineAlignment = TextAlignmentOptions.MidlineLeft;
        [Tooltip("Letters a second; the pause after a full stop and after a comma, and between his two lines (seconds).")]
        [SerializeField, Min(1)] private float lettersPerSecond = 30f;
        [SerializeField, Min(0)] private float sentencePause = 0.25f;
        [SerializeField, Min(0)] private float commaPause = 0.1f;
        [SerializeField, Min(0)] private float linePause = 0.5f;
        [Tooltip("Seconds after the moment opens that he starts writing.")]
        [SerializeField, Min(0)] private float writeAfter = 0.35f;
        [Tooltip("Breaks a line that doesn't fit into rows of about the same length, instead of leaving a word alone on the last.")]
        [SerializeField] private bool balanceLines = true;

        [Header("Lines (sprite tags: star, money, down, heart)")]
        [Tooltip("The first is written on the empty board; the second (may be empty) after the press, as the punchline pops in.")]
        [SerializeField] private Lines introLines = new(
            "Hi! I'm Mr. Love <sprite name=\"heart\"> In my app, I care about one thing only\u2026", "");
        [Tooltip("In the white pill, after the introduction's first press.")]
        [SerializeField] private string punchline = "<sprite name=\"money\"> MONEY & RATINGS <sprite name=\"star\">";
        [SerializeField] private Lines perfectLines = new(
            "Same color + same shape = True Love <sprite name=\"star\">", "Great for our ratings!");
        [SerializeField] private Lines outOfTimeLines = new(
            "Out of patience \u2192 they leave <sprite name=\"star\"><sprite name=\"down\">", "No stars left = out of business.");
        [SerializeField] private Lines partialLines = new(
            "Same color OR same shape = <sprite name=\"money\">", "Almost love. They'll keep paying.");
        [SerializeField] private Lines patienceLines = new(
            "Every partial match makes them less patient.", "Keep an eye on the red ones!");

        private readonly List<ShownCard> shown = new();
        private readonly List<GameObject> hiddenPopups = new();
        private readonly List<GameObject> hiddenChats = new();
        private readonly List<GameObject> hiddenCards = new();
        private readonly List<CardView> staged = new();
        private readonly Dictionary<RectTransform, Vector3> pieceScales = new();
        // Mr. Love's lines: letters in them, where the second starts, how far they're written, and up
        // to where (the introduction stops after the first until the press), a pause at a phrase's
        // end, when they were done.
        private int letters, secondFrom, writeTo;
        private float written, pauseLeft, lineDoneAt;
        private bool autoSizeLine;
        private bool warned;
        private float burstTime = float.PositiveInfinity;
        private Image burstImage;
        private Image[] sparks;
        private Phase phase;
        private float phaseTime, lastPhaseTime;
        private float sinceFreeze = float.PositiveInfinity;
        private Tutorial tutorial;
        private TutorialMoment moment;
        private Page page;
        // When this moment opened, when Mr. Love started to come in and to write, and when a press can move on.
        private float momentFrom, cupidFrom, writeFrom, readyAt;
        private bool secondStep;
        // The introduction's punchline: when it popped in.
        private float punchlineAt = float.PositiveInfinity;
        // Out of time: when the bar starts its first round, and when it first ran out.
        private float drainFrom, drainOutcomeAt;
        private float firedAt = float.PositiveInfinity;
        // Patience: when the cards' bars drop to orange.
        private float levelDropAt = float.PositiveInfinity;
        private float patienceFrom = float.PositiveInfinity;
        private float reactFrom;
        private float? heldReputation;
        private double? heldMoney;
        // The star or bill on its way to its counter.
        private bool flying, flyingStar;
        private float flightTime;
        private Vector3 flightFrom;

        /// <summary>
        /// Real time since the last frame, at most a tenth of a second: a hitch, or a browser tab that
        /// was in the background, doesn't skip the moment it is showing.
        /// </summary>
        private static float Step => Mathf.Min(Time.unscaledDeltaTime, 0.1f);

        private void Awake()
        {
            if (lineText != null) autoSizeLine = lineText.enableAutoSizing;
            if (dialogue != null) dialogue.gameObject.SetActive(false);
            if (burst != null)
            {
                burstImage = burst.GetComponent<Image>();
                var images = burst.GetComponentsInChildren<Image>(true);
                sparks = Array.FindAll(images, image => image != burstImage);
                burst.gameObject.SetActive(false);
            }
            foreach (var each in Pages)
            {
                if (each?.root == null) continue;
                foreach (var piece in each.pieces)
                    if (piece != null) pieceScales[piece] = piece.localScale;
                each.root.gameObject.SetActive(false);
            }
            foreach (var piece in Extras)
                if (piece != null) pieceScales[piece] = piece.localScale;
            SetActive(flyer, false);
            SetContinue(-1f);
            SetFlash(0f);
        }

        private IEnumerable<Page> Pages => new[] { introPage, perfectPage, outOfTimePage, partialPage, patiencePage };

        /// <summary>Pieces that pop in on cue rather than in their page's order.</summary>
        private IEnumerable<RectTransform> Extras
        {
            get
            {
                if (punchlinePill != null) yield return punchlinePill;
                if (drainOutcome != null)
                    foreach (var piece in drainOutcome) yield return piece;
                if (firedRow != null)
                    foreach (var piece in firedRow) yield return piece;
            }
        }

        private void OnDisable() => Abort();

        private void Update()
        {
            if (manager == null) manager = GameManager.Instance;
            if (board == null) board = FindAnyObjectByType<BoardView>();
            if (topBar == null) topBar = FindAnyObjectByType<TopBarView>(FindObjectsInactive.Include);
            if (manager == null || board == null) return;

            // A new run, or the tutorial turned off mid-moment: put everything back at once.
            bool newRun = manager.Tutorial != tutorial;
            if (newRun || (phase != Phase.Idle && (tutorial == null || !tutorial.IsShowing)))
                Abort();
            tutorial = manager.Tutorial;
            if (newRun) warned = false;
            WarnIfNearlyFired();

            if (phase == Phase.Idle && tutorial != null && tutorial.IsShowing)
                Begin();
            if (topBar != null)
            {
                // The counters come in with the introduction's punchline.
                bool counters = tutorial == null || tutorial.ShowCounters || PunchlineIn;
                topBar.SetVisible(counters, counters, instant: newRun);
            }
            lastPhaseTime = phaseTime;
            phaseTime += Step;
            sinceFreeze += Step;

            switch (phase)
            {
                case Phase.Freezing:
                    Time.timeScale = 1f - Ease.OutQuad(Mathf.Clamp01(phaseTime / freezeSeconds));
                    if (phaseTime < freezeSeconds) break;
                    Time.timeScale = 0f;
                    LayOutShownCards();
                    Enter(Phase.GlidingOut);
                    break;

                case Phase.GlidingOut:
                    Glide(Ease.InOutSine(Mathf.Clamp01(phaseTime / glideSeconds)));
                    if (phaseTime < glideSeconds) break;
                    Enter(Phase.Showing);
                    StartMoment(moment);
                    break;

                case Phase.Showing:
                    Glide(1f);
                    Show(phaseTime);
                    break;

                case Phase.GlidingBack:
                    GlideBack(phaseTime);
                    break;

                case Phase.Resuming:
                    Time.timeScale = Ease.InQuad(Mathf.Clamp01(phaseTime / resumeSeconds));
                    if (phaseTime < resumeSeconds + settleSeconds) break;
                    Time.timeScale = 1f;
                    Enter(Phase.Idle);
                    moment = TutorialMoment.None;
                    secondStep = false;
                    tutorial?.Dismiss();
                    break;
            }

            StageBars();
            Fly();
            if (topBar != null) topBar.Hold(heldReputation, heldMoney);
            AnimateBurst();
        }

        private void LateUpdate() =>
            SetFlash(sinceFreeze < flashSeconds ? flashAlpha * FlashCurve(sinceFreeze / flashSeconds) : 0f);

        /// <summary>In play, the first time the stars are nearly gone: the stars pill flashes red and shakes.</summary>
        private void WarnIfNearlyFired()
        {
            var state = manager.State;
            if (warned || tutorial == null || tutorial.OnLadder || state == null || state.IsOver) return;
            if (state.Reputation > state.MaxReputation * warnBelow) return;
            warned = true;
            if (topBar != null) topBar.Warn();
            GameAudio.Play(SoundEvent.UserAboutToLeave);
        }

        /// <summary>The tutorial has just started holding the run: freeze, or for the introduction just open.</summary>
        private void Begin()
        {
            moment = tutorial.Showing;
            secondStep = false;
            heldReputation = moment is TutorialMoment.PerfectMatch or TutorialMoment.OutOfTime ? tutorial.ReputationBefore : null;
            heldMoney = moment == TutorialMoment.PartialMatch ? tutorial.MoneyBefore : null;
            if (moment == TutorialMoment.Intro)
            {
                // Nothing happened to freeze: it just opens, on the empty board.
                Time.timeScale = 0f;
                Enter(Phase.Showing);
                StartMoment(moment);
            }
            else
                Enter(Phase.Freezing);
        }

        private void Enter(Phase next)
        {
            phase = next;
            phaseTime = 0f;
            if (next == Phase.Freezing) sinceFreeze = 0f;
        }

        private Page PageOf(TutorialMoment of) => of switch
        {
            TutorialMoment.Intro => introPage,
            TutorialMoment.PerfectMatch => perfectPage,
            TutorialMoment.OutOfTime => outOfTimePage,
            TutorialMoment.PartialMatch => partialPage,
            TutorialMoment.Patience => patiencePage,
            _ => null,
        };

        private Lines LinesOf(TutorialMoment of) => of switch
        {
            TutorialMoment.Intro => introLines,
            TutorialMoment.PerfectMatch => perfectLines,
            TutorialMoment.OutOfTime => outOfTimeLines,
            TutorialMoment.PartialMatch => partialLines,
            TutorialMoment.Patience => patienceLines,
            _ => null,
        };

        /// <summary>Opens a moment's page (the cards are in place): its pieces start to pop in and Mr. Love to write.</summary>
        private void StartMoment(TutorialMoment next)
        {
            bool cupidWasThere = dialogue != null && dialogue.gameObject.activeSelf && dialogue.alpha > 0f;
            moment = next;
            momentFrom = phaseTime;
            reactFrom = phaseTime + 0.2f;
            punchlineAt = float.PositiveInfinity;
            levelDropAt = float.PositiveInfinity;
            drainOutcomeAt = float.PositiveInfinity;
            firedAt = float.PositiveInfinity;
            patienceFrom = float.PositiveInfinity;

            foreach (var each in Pages)
                if (each?.root != null) each.root.gameObject.SetActive(false);
            page = PageOf(moment);
            if (page?.root != null)
            {
                page.root.gameObject.SetActive(true);
                page.root.alpha = 1f;
                foreach (var piece in page.pieces) Pop(piece, -1f);
            }
            foreach (var piece in Extras) Pop(piece, -1f);
            SetPatienceBars(float.NegativeInfinity);

            float built = pageDelay + Mathf.Max(0, PieceCount - 1) * pieceStep + popSeconds;
            readyAt = momentFrom + built;
            switch (moment)
            {
                case TutorialMoment.OutOfTime:
                    // The bar's first round starts as soon as it has popped in.
                    drainFrom = momentFrom + pageDelay + (PieceCount - 1) * pieceStep + popSeconds * 0.5f;
                    drainOutcomeAt = drainFrom + drainRefillSeconds + drainSeconds;
                    // Ready once the fired row is in (it sets the time when it pops).
                    readyAt = firedRow != null && firedRow.Length > 0 ? float.PositiveInfinity : drainOutcomeAt + pieceStep + popSeconds;
                    break;
                case TutorialMoment.Patience:
                    // The bars start draining as soon as the last one has popped in.
                    patienceFrom = momentFrom + pageDelay + (PieceCount - 1) * pieceStep + popSeconds * 0.5f;
                    levelDropAt = readyAt + levelDropAfter;
                    readyAt = levelDropAt + levelDropSeconds;
                    break;
            }

            if (!cupidWasThere) cupidFrom = phaseTime;
            // Going on from another moment (the same freeze), he starts writing almost at once.
            writeFrom = phaseTime + (cupidWasThere ? 0.15f : writeAfter);
            if (dialogue != null)
            {
                dialogue.gameObject.SetActive(true);
                if (!cupidWasThere) dialogue.alpha = 0f;
                bool intro = moment == TutorialMoment.Intro;
                Place(cupid, intro ? cupidIntroSpot : cupidSpot);
                if (lineText != null)
                {
                    Place(lineText.rectTransform, intro ? lineIntroSpot : lineSpot);
                    lineText.alignment = intro ? introAlignment : lineAlignment;
                }
            }
            WriteLine();
            if (topBar != null)
                // The counter the moment isn't about dims.
                topBar.SetDimmed(moment is TutorialMoment.PartialMatch, moment is TutorialMoment.PerfectMatch or TutorialMoment.OutOfTime);
            AnimateDialogue(phaseTime);
        }

        private bool PunchlineIn => moment == TutorialMoment.Intro && !float.IsPositiveInfinity(punchlineAt);

        private int PieceCount => page?.pieces?.Length ?? 0;

        /// <summary>The introduction's press: his second line (if any), then the punchline pops in with the counters.</summary>
        private void StartIntroPunchline()
        {
            secondStep = true;
            writeTo = letters;
            // Nothing to move on to until the punchline is in.
            readyAt = float.PositiveInfinity;
            if (IsLineWritten) PopPunchline();
            else lineDoneAt = float.PositiveInfinity;
        }

        private void PopPunchline()
        {
            punchlineAt = phaseTime;
            reactFrom = phaseTime;
            readyAt = phaseTime + popSeconds;
            if (punchlineText != null)
            {
                punchlineText.text = punchline;
                // All at once: its TextReveal ripples the letters in.
                punchlineText.ForceMeshUpdate();
                punchlineText.maxVisibleCharacters = 0;
            }
            GameAudio.Play(SoundEvent.PerfectMatch);
        }

        /// <summary>One frame of the moment on show, t seconds into the Showing phase.</summary>
        private void Show(float t)
        {
            float m = t - momentFrom;
            AnimateDialogue(t);
            AnimatePage(m);
            if (t >= writeFrom) WriteOn(Step);
            switch (moment)
            {
                case TutorialMoment.Intro:
                    if (secondStep && IsLineWritten && float.IsPositiveInfinity(punchlineAt)) PopPunchline();
                    if (!float.IsPositiveInfinity(punchlineAt))
                    {
                        Pop(punchlinePill, (t - punchlineAt) / popSeconds);
                        if (punchlineText != null && t - punchlineAt > popSeconds * 0.3f) punchlineText.maxVisibleCharacters = int.MaxValue;
                    }
                    break;
                case TutorialMoment.OutOfTime:
                    DrainOutcome(t);
                    break;
                case TutorialMoment.Patience:
                    SetPatienceBars(t);
                    break;
            }
            PlayOutcomeSound(m);

            bool press = AnyPress();
            if (press && !IsLineWritten && t >= writeFrom)
            {
                // The rest of the line at once; the next press moves on.
                FinishLine();
                press = false;
            }
            float waited = t - Mathf.Max(readyAt, lineDoneAt) - continueDelay;
            SetContinue(waited);
            if (!press || waited < 0f) return;

            SetContinue(-1f);
            switch (moment)
            {
                case TutorialMoment.Intro when !secondStep:
                    StartIntroPunchline();
                    return;
                case TutorialMoment.PartialMatch:
                    // The bill flies in, and the same freeze goes on to what the match cost the pair.
                    TakeOff(star: false);
                    tutorial.Dismiss();
                    StartMoment(TutorialMoment.Patience);
                    return;
                case TutorialMoment.PerfectMatch:
                    TakeOff(star: true);
                    break;
                case TutorialMoment.OutOfTime:
                    StarBreaksOff();
                    break;
            }
            Enter(Phase.GlidingBack);
        }

        /// <summary>The page's pieces pop in, one after another, m seconds into the moment.</summary>
        private void AnimatePage(float m)
        {
            if (page?.pieces == null) return;
            for (int i = 0; i < page.pieces.Length; i++)
                Pop(page.pieces[i], (m - pageDelay - i * pieceStep) / popSeconds);
        }

        /// <summary>A piece at k of its pop (0 to 1): from nothing, past its size and back. Negative hides it.</summary>
        private void Pop(RectTransform piece, float k)
        {
            if (piece == null) return;
            bool on = k > 0f;
            if (piece.gameObject.activeSelf != on) piece.gameObject.SetActive(on);
            if (!on) return;
            var home = pieceScales.TryGetValue(piece, out var scale) ? scale : Vector3.one;
            piece.localScale = home * Ease.OutBack(Mathf.Clamp01(k));
        }

        /// <summary>The match's own sound as the page's outcome pops in, so the sound means the outcome.</summary>
        private void PlayOutcomeSound(float m)
        {
            float last = lastPhaseTime - momentFrom;
            float at = moment switch
            {
                TutorialMoment.PerfectMatch or TutorialMoment.PartialMatch => pageDelay + (PieceCount - 1) * pieceStep,
                TutorialMoment.OutOfTime => drainOutcomeAt + pieceStep - momentFrom,
                TutorialMoment.Patience => levelDropAt - momentFrom,
                _ => float.PositiveInfinity,
            };
            if (last >= at || m < at) return;
            switch (moment)
            {
                case TutorialMoment.PerfectMatch: GameAudio.Play(SoundEvent.PerfectMatch); break;
                case TutorialMoment.PartialMatch: GameAudio.Play(SoundEvent.PartialMatch); break;
                case TutorialMoment.OutOfTime: GameAudio.Play(SoundEvent.UserLeft); break;
                case TutorialMoment.Patience: GameAudio.Play(SoundEvent.CardDropEmpty); break;
            }
        }

        /// <summary>
        /// Out of time, t seconds in: how full the bar is now. Each round it fills, drains over
        /// drainSeconds, and stays empty a moment; before the first round it's empty, as the card's was
        /// when they walked out.
        /// </summary>
        private float DrainFraction(float t)
        {
            float d = t - drainFrom;
            if (d < 0f) return 0f;
            d %= drainRefillSeconds + drainSeconds + drainHoldSeconds;
            if (d < drainRefillSeconds) return Ease.OutQuad(d / drainRefillSeconds);
            d -= drainRefillSeconds;
            return d < drainSeconds ? 1f - d / drainSeconds : 0f;
        }

        /// <summary>The panel's bar drains as the card's does; the first time it's empty, "=" and the lost star pop in.</summary>
        private void DrainOutcome(float t)
        {
            if (drainFill != null) drainFill.fillAmount = DrainFraction(t);
            if (drainOutcome == null) return;
            for (int i = 0; i < drainOutcome.Length; i++)
                Pop(drainOutcome[i], (t - drainOutcomeAt - i * pieceStep) / popSeconds);
            // Mr. Love shakes as the star is lost.
            if (lastPhaseTime < drainOutcomeAt && t >= drainOutcomeAt) reactFrom = t;
            ShowFired(t);
        }

        /// <summary>
        /// And with no stars left: once the lost star is in and Mr. Love starts his second line, the
        /// panel's second row pops in, the empty stars = FIRED!, and he shakes again.
        /// </summary>
        private void ShowFired(float t)
        {
            if (firedRow == null || firedRow.Length == 0) return;
            float lostStarIn = drainOutcomeAt + (drainOutcome?.Length ?? 0) * pieceStep + popSeconds;
            if (float.IsPositiveInfinity(firedAt) && t >= lostStarIn && written >= secondFrom && t >= writeFrom)
            {
                firedAt = t;
                readyAt = firedAt + (firedRow.Length - 1) * pieceStep + popSeconds;
                reactFrom = t;
                GameAudio.Play(SoundEvent.GameOver);
            }
            for (int i = 0; i < firedRow.Length; i++)
                Pop(firedRow[i], (t - firedAt - i * pieceStep) / popSeconds);
        }

        /// <summary>
        /// Patience, t seconds in: the panel's three bars drain together, each at its level's own rate,
        /// so red runs out first, then orange, then green; they stay empty a moment and fill again. As the
        /// cards' bars turn orange, the orange bar swells once.
        /// </summary>
        private void SetPatienceBars(float t)
        {
            if (patienceRows == null) return;
            var state = manager != null ? manager.State : null;
            float green = state != null ? Mathf.Max(state.DrainSpeed(PatienceLevel.High), 1e-4f) : 1f;
            for (int i = 0; i < patienceRows.Length; i++)
            {
                if (patienceRows[i] == null) continue;
                var level = i == 0 ? PatienceLevel.High : i == 1 ? PatienceLevel.Mid : PatienceLevel.Low;
                float rate = state != null ? state.DrainSpeed(level) / green : 1f + 0.25f * i;
                patienceRows[i].fillAmount = PatienceFraction(t, rate);
            }

            if (patienceRows.Length < 2 || patienceRows[1] == null || t < levelDropAt) return;
            var track = (RectTransform)patienceRows[1].rectTransform.parent;
            var home = pieceScales.TryGetValue(track, out var scale) ? scale : Vector3.one;
            float k = Mathf.Clamp01((t - levelDropAt) / levelDropSeconds);
            track.localScale = home * (1f + (litScale - 1f) * Mathf.Sin(Mathf.PI * k));
        }

        /// <summary>How full a patience-page bar is, t seconds in, draining rate times as fast as the green one.</summary>
        private float PatienceFraction(float t, float rate)
        {
            float d = t - patienceFrom;
            if (d < 0f) return 1f;
            d %= patienceDrainSeconds + drainHoldSeconds + drainRefillSeconds;
            if (d < patienceDrainSeconds) return Mathf.Max(0f, 1f - d * rate / patienceDrainSeconds);
            d -= patienceDrainSeconds + drainHoldSeconds;
            return d < 0f ? 0f : Ease.OutQuad(d / drainRefillSeconds);
        }

        /// <summary>
        /// Draws the shown cards' patience bars as the moment acts them out; every other bar draws
        /// itself. Out of time: the card's bar drains with the panel's. Partial match: the pair's bars
        /// stay green (they're orange already). Patience: they drop to orange with a flash, then hand
        /// back to the users' own patience, which by then matches, so nothing jumps.
        /// </summary>
        private void StageBars()
        {
            Unstage();
            if (tutorial == null || phase is Phase.Idle or Phase.Resuming or Phase.GlidingBack) return;
            var users = tutorial.Spotlight;
            float t = phase == Phase.Showing ? phaseTime : -1f;
            foreach (var user in users)
            {
                var card = board.FindCard(user);
                if (card == null) continue;
                staged.Add(card);
                switch (moment)
                {
                    case TutorialMoment.OutOfTime:
                        card.StagePatience(t < 0f ? 0f : DrainFraction(t));
                        break;
                    case TutorialMoment.PartialMatch:
                        card.StagePatience(user.Patience01);
                        break;
                    case TutorialMoment.Patience:
                        float drop = (t - levelDropAt) / levelDropSeconds;
                        if (drop < 0f) card.StagePatience(user.Patience01);
                        else if (drop < 1f) card.StagePatience(user.Patience01, user.PatienceLevel, 1f - drop);
                        else card.StagePatience(null);
                        break;
                }
            }
        }

        private void GlideBack(float t)
        {
            float fade = 1f - Mathf.Clamp01(t / pageOutSeconds);
            if (dialogue != null)
            {
                dialogue.alpha = Mathf.Min(dialogue.alpha, fade);
                if (fade <= 0f) dialogue.gameObject.SetActive(false);
            }
            if (page?.root != null)
            {
                page.root.alpha = fade;
                if (fade <= 0f) page.root.gameObject.SetActive(false);
            }
            Glide(1f - Ease.InOutSine(Mathf.Clamp01(t / glideSeconds)));
            if (t < glideSeconds) return;

            ReleaseShownCards();
            if (topBar != null) topBar.SetDimmed(false, false);
            Enter(Phase.Resuming);
        }

        /// <summary>The page's star (or bill) sets off for its counter, which fills as it lands.</summary>
        private void TakeOff(bool star)
        {
            var from = star ? starFrom : moneyFrom;
            if (flyer == null || from == null || topBar == null)
            {
                Land(star);
                return;
            }
            flying = true;
            flyingStar = star;
            flightTime = 0f;
            flightFrom = from.position;
            flyer.sprite = star ? starIcon : moneyIcon;
            flyer.preserveAspect = true;
            flyer.transform.SetAsLastSibling();
            SetActive(flyer, true);
        }

        /// <summary>The star or bill on its way: along an arc into its counter.</summary>
        private void Fly()
        {
            if (!flying || flyer == null) return;
            flightTime += Step;
            float k = Mathf.Clamp01(flightTime / flightSeconds);
            var to = flyingStar
                ? topBar.StarScreenPosition(manager.State.Reputation / Mathf.Max(manager.State.MaxReputation, 1e-4f))
                : topBar.MoneyScreenPosition();
            float e = Ease.InOutSine(k);
            float scale = flyer.canvas != null ? flyer.canvas.scaleFactor : 1f;
            flyer.transform.position = Vector3.Lerp(flightFrom, to, e) + Vector3.up * (Mathf.Sin(e * Mathf.PI) * flightArc * scale);
            flyer.transform.localScale = Vector3.one * Mathf.Lerp(1.2f, 0.7f, e);
            if (k < 1f) return;
            flying = false;
            SetActive(flyer, false);
            Land(flyingStar);
        }

        /// <summary>The counter takes the star or bill: it fills, swells and bursts.</summary>
        private void Land(bool star)
        {
            if (star) heldReputation = null;
            else heldMoney = null;
            if (topBar == null) return;
            var state = manager.State;
            Burst(star ? topBar.StarScreenPosition(state.Reputation / Mathf.Max(state.MaxReputation, 1e-4f)) : topBar.MoneyScreenPosition(),
                star ? starIcon : moneyIcon, Color.white);
        }

        /// <summary>Out of time, on the press: a star breaks off the counter, which drops.</summary>
        private void StarBreaksOff()
        {
            heldReputation = null;
            GameAudio.Play(SoundEvent.UserLeft);
            if (topBar == null) return;
            var state = manager.State;
            Burst(topBar.StarScreenPosition(tutorial.ReputationBefore / Mathf.Max(state.MaxReputation, 1e-4f)), starIcon, lossBurstColour);
        }

        /// <summary>A big copy of the star (or bill) at this point on the screen grows and fades as sparks fly out.</summary>
        private void Burst(Vector3 screen, Sprite sprite, Color colour)
        {
            if (burst == null || sprite == null) return;
            burst.gameObject.SetActive(true);
            burst.SetAsLastSibling();
            burst.position = screen;
            burstTime = 0f;
            if (burstImage != null)
            {
                burstImage.sprite = sprite;
                burstImage.color = colour;
            }
            // Sparks are little stars: only for a star.
            foreach (var spark in sparks)
            {
                spark.color = colour;
                spark.enabled = sprite == starIcon;
            }
            burst.localScale = Vector3.one * (sprite == starIcon ? 1f : 0.7f);
        }

        private void AnimateBurst()
        {
            if (burst == null || !burst.gameObject.activeSelf) return;
            burstTime += Step;
            float k = Mathf.Clamp01(burstTime / burstSeconds);
            if (k >= 1f)
            {
                burst.gameObject.SetActive(false);
                return;
            }
            float grow = Ease.OutQuad(k);
            if (burstImage != null)
            {
                burstImage.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.8f, burstScale, grow);
                var colour = burstImage.color;
                colour.a = 1f - k;
                burstImage.color = colour;
            }
            for (int i = 0; i < sparks.Length; i++)
            {
                float angle = (i / (float)sparks.Length * 360f + 15f) * Mathf.Deg2Rad;
                var spark = sparks[i].rectTransform;
                spark.anchoredPosition = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (grow * sparkDistance);
                spark.localScale = Vector3.one * (1f - k);
                spark.localRotation = Quaternion.Euler(0f, 0f, k * 180f);
                var colour = sparks[i].color;
                colour.a = 1f - k * k;
                sparks[i].color = colour;
            }
        }

        /// <summary>
        /// "Press anything to continue", t seconds after a press would move on: it fades in under
        /// Mr. Love's lines (or the punchline, once it's in), its letters hopping into place, and a
        /// gentle hop runs through them every few seconds while it waits (its TextReveal). Negative hides it.
        /// </summary>
        private void SetContinue(float t)
        {
            if (continueText == null) return;
            if (t >= 0f && !continueText.gameObject.activeSelf && lineText != null) PlaceContinue();
            SetActive(continueText, t >= 0f);
            if (t >= 0f) continueText.alpha = Mathf.Clamp01(t / continueFadeSeconds);
        }

        /// <summary>Just under the last thing written, where the reader's eye ends up, lined up with it.</summary>
        private void PlaceContinue()
        {
            var rect = continueText.rectTransform;
            var parent = (RectTransform)rect.parent;
            var line = lineText.rectTransform;
            var bounds = lineText.textBounds;
            bool left = lineText.alignment is TextAlignmentOptions.MidlineLeft or TextAlignmentOptions.TopLeft
                or TextAlignmentOptions.Left or TextAlignmentOptions.BottomLeft;
            Vector3 under = letters > 0
                ? line.TransformPoint(new Vector3(left ? bounds.min.x : bounds.center.x, bounds.min.y, 0f))
                : line.position;
            if (moment == TutorialMoment.Intro && secondStep && punchlinePill != null)
            {
                var corners = new Vector3[4];
                punchlinePill.GetWorldCorners(corners);
                under = new Vector3(punchlinePill.position.x, corners[0].y, 0f);
                left = false;
            }
            var local = parent.InverseTransformPoint(under);
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(left ? 0f : 0.5f, 1f);
            rect.anchoredPosition = (Vector2)local - parent.rect.center + Vector2.down * continueGap;
            continueText.alignment = left ? TextAlignmentOptions.TopLeft : TextAlignmentOptions.Top;
        }

        /// <summary>Any key, any mouse button or a touch went down this frame.</summary>
        private static bool AnyPress()
        {
            if (PointerInput.WasPressedThisFrame) return true;
            var mouse = Mouse.current;
            if (mouse != null && (mouse.rightButton.wasPressedThisFrame || mouse.middleButton.wasPressedThisFrame
                                  || mouse.backButton.wasPressedThisFrame || mouse.forwardButton.wasPressedThisFrame))
                return true;
            var keyboard = Keyboard.current;
            return keyboard != null && keyboard.anyKey.wasPressedThisFrame;
        }

        /// <summary>A quick rise and a long, soft fall.</summary>
        private static float FlashCurve(float t) => t < 0.12f ? t / 0.12f : 1f - Ease.OutQuad((t - 0.12f) / 0.88f);

        private void SetFlash(float alpha)
        {
            if (flash == null) return;
            var colour = flash.color;
            colour.a = alpha;
            flash.color = colour;
            flash.enabled = alpha > 0f;
        }

        /// <summary>
        /// Finds the cards the moment is about (on the board or frozen on their way out) and lines them
        /// up side by side right of the page, left to right as they were, whole, leaning a little, at a
        /// size that reads well. Every other card is hidden, and so are the effects caught mid-air.
        /// </summary>
        private void LayOutShownCards()
        {
            shown.Clear();
            HideEffectsInFlight();
            var view = Camera.main;
            if (view == null || tutorial == null) return;

            var cards = new List<CardView>();
            foreach (var user in tutorial.Spotlight)
            {
                var card = board.FindCard(user);
                if (card != null && !cards.Contains(card)) cards.Add(card);
            }
            cards.Sort((a, b) => a.transform.position.x.CompareTo(b.transform.position.x));
            foreach (var card in board.Cards)
            {
                if (cards.Contains(card) || !card.gameObject.activeSelf) continue;
                card.gameObject.SetActive(false);
                hiddenCards.Add(card.gameObject);
            }
            if (cards.Count == 0) return;

            int slots = cards.Count;
            float screenHeight = view.orthographicSize * 2f;
            float screenWidth = screenHeight * view.aspect;
            var cardSize = board.Config.cardSize;
            float gap = showGap * screenHeight;
            float scale = showHeight * screenHeight / cardSize.y;
            float gaps = Mathf.Max(0, slots - 1) * gap;
            scale = Mathf.Min(scale, Mathf.Max(showWidth * screenWidth - gaps, 0.01f) / (slots * cardSize.x));
            float width = cardSize.x * scale;
            float rowWidth = slots * width + gaps;
            var centre = view.ViewportToWorldPoint(new Vector3(showAt.x, showAt.y, 0f));

            for (int i = 0; i < slots; i++)
            {
                var card = cards[i];
                var home = card.transform.position;
                float x = centre.x - rowWidth * 0.5f + width * (i + 0.5f) + gap * i;
                // The left card leans back, the right one forward; a lone one a little forward.
                float tilt = slots == 1 ? -showTilt * 0.5f : i == 0 ? showTilt : -showTilt * 0.7f;
                card.SetSpotlit(true);
                shown.Add(new ShownCard
                {
                    Root = card.transform,
                    Card = card,
                    Home = home,
                    HomeScale = card.transform.localScale,
                    HomeRotation = card.transform.rotation,
                    // Lower on the right of a pair, as dealt by hand.
                    Target = new Vector3(x, centre.y - (slots > 1 && i > 0 ? width * 0.08f : 0f), home.z),
                    // Whole, even if caught shrinking away on its way out.
                    TargetScale = Vector3.one * scale,
                    TargetRotation = Quaternion.Euler(0f, 0f, tilt),
                });
            }
        }

        /// <summary>
        /// Hides the effects' popups caught mid-air by the freeze (the page stands in for them; they're
        /// removed when the moment is over) and the cards' chats (they carry on afterwards).
        /// </summary>
        private void HideEffectsInFlight()
        {
            foreach (var popup in FindObjectsByType<Popup>())
            {
                if (!popup.gameObject.activeSelf) continue;
                popup.gameObject.SetActive(false);
                hiddenPopups.Add(popup.gameObject);
            }
            foreach (var chat in FindObjectsByType<ChatBubble>())
            {
                if (!chat.gameObject.activeSelf) continue;
                chat.gameObject.SetActive(false);
                hiddenChats.Add(chat.gameObject);
            }
        }

        private void Glide(float t)
        {
            foreach (var entry in shown)
            {
                if (entry.Root == null) continue;
                entry.Root.position = Vector3.LerpUnclamped(entry.Home, entry.Target, t);
                entry.Root.localScale = Vector3.LerpUnclamped(entry.HomeScale, entry.TargetScale, t);
                entry.Root.rotation = Quaternion.SlerpUnclamped(entry.HomeRotation, entry.TargetRotation, t);
            }
        }

        /// <summary>Puts every card exactly back where it was, at its own size and sorting, and brings back what was hidden.</summary>
        private void ReleaseShownCards()
        {
            foreach (var entry in shown)
            {
                if (entry.Card == null) continue;
                entry.Card.transform.SetPositionAndRotation(entry.Home, entry.HomeRotation);
                entry.Card.transform.localScale = entry.HomeScale;
                entry.Card.SetSpotlit(false);
            }
            shown.Clear();
            foreach (var card in hiddenCards)
                if (card != null) card.SetActive(true);
            hiddenCards.Clear();
            foreach (var popup in hiddenPopups)
                if (popup != null) Destroy(popup);
            hiddenPopups.Clear();
            foreach (var chat in hiddenChats)
                if (chat != null) chat.SetActive(true);
            hiddenChats.Clear();
        }

        private static void Place(RectTransform rect, RectTransform spot)
        {
            if (rect == null || spot == null) return;
            rect.anchorMin = spot.anchorMin;
            rect.anchorMax = spot.anchorMax;
            rect.pivot = spot.pivot;
            rect.anchoredPosition = spot.anchoredPosition;
            rect.sizeDelta = spot.sizeDelta;
        }

        /// <summary>
        /// Starts writing the moment's lines, from the first letter: both laid out now and revealed bit
        /// by bit, so nothing already written moves. The introduction stops after the first until the
        /// press.
        /// </summary>
        private void WriteLine()
        {
            written = 0f;
            pauseLeft = 0f;
            letters = secondFrom = writeTo = 0;
            lineDoneAt = float.PositiveInfinity;
            if (lineText != null)
            {
                var lines = LinesOf(moment);
                string first = lines?.first ?? string.Empty, second = lines?.second ?? string.Empty;
                PlaceLine(first + "\n" + second);
                if (balanceLines)
                {
                    first = Balanced(first);
                    second = Balanced(second);
                }
                // Where the second starts: after the first and the break between them.
                lineText.text = first;
                lineText.ForceMeshUpdate();
                secondFrom = string.IsNullOrEmpty(first) ? 0 : lineText.textInfo.characterCount;
                lineText.text = string.IsNullOrEmpty(second) ? first : first + "\n" + second;
                lineText.ForceMeshUpdate();
                letters = lineText.textInfo.characterCount;
                lineText.maxVisibleCharacters = 0;
            }
            writeTo = moment == TutorialMoment.Intro ? secondFrom : letters;
            if (IsLineWritten) lineDoneAt = phaseTime;
        }

        private bool IsLineWritten => written >= writeTo;

        /// <summary>The rest of what he's writing now at once.</summary>
        private void FinishLine()
        {
            written = writeTo;
            pauseLeft = 0f;
            if (lineText != null) lineText.maxVisibleCharacters = writeTo;
            lineDoneAt = phaseTime;
        }

        /// <summary>Writes on by this much time, stopping for a moment at the end of each phrase and between his lines.</summary>
        private void WriteOn(float deltaTime)
        {
            if (IsLineWritten) return;
            if (pauseLeft > 0f)
            {
                pauseLeft -= deltaTime;
                return;
            }
            int before = Mathf.FloorToInt(written);
            written += deltaTime * lettersPerSecond;
            int after = Mathf.Min(writeTo, Mathf.FloorToInt(written));
            if (lineText != null)
            {
                var characters = lineText.textInfo.characterInfo;
                for (int i = before; i < after; i++)
                {
                    float pause = PauseAfter(characters, i);
                    if (pause <= 0f) continue;
                    // Stop just after the punctuation; the next letter waits for the pause.
                    written = after = i + 1;
                    pauseLeft = pause;
                    break;
                }
                lineText.maxVisibleCharacters = after;
            }
            if (IsLineWritten) lineDoneAt = phaseTime;
        }

        /// <summary>The pause after letter i: between his two lines, and at a full stop, !, ? or comma that ends a phrase, not mid "...".</summary>
        private float PauseAfter(TMP_CharacterInfo[] characters, int i)
        {
            if (i + 1 >= writeTo) return 0f;
            if (i + 1 == secondFrom) return linePause;
            char next = characters[i + 1].character;
            if (next != ' ' && next != '\n') return 0f;
            return characters[i].character switch
            {
                '.' or '!' or '?' or '\u2026' => sentencePause,
                ',' or ';' or ':' or '\u2014' => commaPause,
                _ => 0f,
            };
        }

        /// <summary>
        /// Lays the text out at the size it will be written in: the size is settled for the whole of
        /// it, then held, so it doesn't change as letters appear.
        /// </summary>
        private void PlaceLine(string text)
        {
            lineText.text = text;
            lineText.maxVisibleCharacters = int.MaxValue;
            if (autoSizeLine) lineText.enableAutoSizing = true;
            lineText.ForceMeshUpdate();
            if (!autoSizeLine) return;
            float size = lineText.fontSize;
            lineText.enableAutoSizing = false;
            lineText.fontSize = size;
            lineText.ForceMeshUpdate();
        }

        /// <summary>
        /// The line with its own breaks kept and more added if it doesn't fit, so every sentence of it is
        /// set in as few rows as it needs, of about the same length: no word left alone on a short last
        /// row. Measured with the line's own font, at the size it will be written in.
        /// </summary>
        private string Balanced(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return raw;
            // A hair narrower than the box, so a row measured to fit is never wrapped again.
            float width = lineText.rectTransform.rect.width - lineText.margin.x - lineText.margin.z - 1f;
            var paragraphs = raw.Split('\n');
            for (int i = 0; i < paragraphs.Length; i++)
                paragraphs[i] = BalancedParagraph(paragraphs[i], width);
            return string.Join("\n", paragraphs);
        }

        /// <summary>The words of a paragraph: split at spaces, but never inside a tag (a sprite's name).</summary>
        private static string[] Words(string paragraph)
        {
            var words = new List<string>();
            var word = new StringBuilder();
            bool inTag = false;
            foreach (char c in paragraph)
            {
                if (c == '<') inTag = true;
                else if (c == '>') inTag = false;
                if (c == ' ' && !inTag)
                {
                    if (word.Length > 0) words.Add(word.ToString());
                    word.Clear();
                }
                else
                    word.Append(c);
            }
            if (word.Length > 0) words.Add(word.ToString());
            return words.ToArray();
        }

        private string BalancedParagraph(string paragraph, float width)
        {
            var words = Words(paragraph);
            int n = words.Length;
            if (n < 2) return paragraph;
            // spans[i, j]: the width of words i to j-1 on one row; NaN once they no longer fit.
            var spans = new float[n + 1, n + 1];
            for (int i = 0; i < n; i++)
            {
                for (int j = i + 1; j <= n; j++)
                {
                    float w = j == i + 1 || !float.IsNaN(spans[i, j - 1])
                        ? lineText.GetPreferredValues(string.Join(" ", words, i, j - i), float.PositiveInfinity, float.PositiveInfinity).x
                        : float.NaN;
                    spans[i, j] = w <= width ? w : float.NaN;
                }
            }
            if (!float.IsNaN(spans[0, n])) return paragraph;

            // As few rows as filling them would take...
            int rows = 0;
            for (int i = 0; i < n; rows++)
            {
                int j = i + 1;
                while (j < n && !float.IsNaN(spans[i, j + 1])) j++;
                if (float.IsNaN(spans[i, j])) return paragraph; // A word wider than the row: leave it to wrap.
                i = j;
            }

            // ...each as close as can be to an even share of the words' width, preferring to break
            // where a reader pauses (after a full stop, then a comma) and never right after "a" or "the".
            float target = 0f;
            for (int i = 0; i < n; i++) target += spans[i, i + 1];
            target /= rows;
            var cost = new float[n + 1, rows + 1];
            var from = new int[n + 1, rows + 1];
            for (int j = 0; j <= n; j++)
                for (int m = 0; m <= rows; m++)
                    cost[j, m] = float.PositiveInfinity;
            cost[0, 0] = 0f;
            for (int m = 1; m <= rows; m++)
                for (int j = 1; j <= n; j++)
                    for (int i = 0; i < j; i++)
                    {
                        float w = spans[i, j];
                        if (float.IsNaN(w) || float.IsPositiveInfinity(cost[i, m - 1])) continue;
                        float c = cost[i, m - 1] + (w - target) * (w - target);
                        if (j < n) c += BreakCost(words[j - 1], words[j], target);
                        if (c < cost[j, m]) { cost[j, m] = c; from[j, m] = i; }
                    }
            if (float.IsPositiveInfinity(cost[n, rows])) return paragraph;

            var broken = new string[rows];
            for (int m = rows, j = n; m > 0; m--)
            {
                int i = from[j, m];
                broken[m - 1] = string.Join(" ", words, i, j - i);
                j = i;
            }
            return string.Join("\n", broken);
        }

        // Short words that read badly at the end of a row, cut off from the words they lead into.
        private static readonly HashSet<string> LeadingWords = new(StringComparer.OrdinalIgnoreCase)
        {
            "a", "an", "the", "for", "and", "or", "but", "of", "to", "in", "on", "at", "by", "with",
            "our", "your", "their", "we", "it", "is", "if", "so", "than", "that", "my", "i'm", "+", "=", "\u2192",
        };

        /// <summary>
        /// What a break between these two words costs, in the same units as an uneven row (pixels
        /// squared): less than nothing after the end of a sentence or a comma; a lot after a word that
        /// leads into the next, or before a word that ends a clause.
        /// </summary>
        private static float BreakCost(string lastWord, string nextWord, float target)
        {
            float unit = target * target;
            if (EndsSentence(lastWord)) return -0.09f * unit;
            if (EndsClause(lastWord)) return -0.05f * unit;
            float cost = LeadingWords.Contains(lastWord) ? 0.09f * unit : 0f;
            if (EndsSentence(nextWord) || EndsClause(nextWord)) cost += 0.09f * unit;
            return cost;
        }

        private static bool EndsSentence(string word) => word[word.Length - 1] is '.' or '!' or '?' or '\u2026';

        private static bool EndsClause(string word) => word[word.Length - 1] is ',' or ';' or ':' or '\u2014';

        /// <summary>Mr. Love comes in (slides in from the left, or pops up in the introduction) and acts his reaction out.</summary>
        private void AnimateDialogue(float t)
        {
            if (dialogue == null || cupid == null) return;
            var spot = moment == TutorialMoment.Intro ? cupidIntroSpot : cupidSpot;
            var home = spot != null ? spot.anchoredPosition : cupid.anchoredPosition;
            float slide = Mathf.Clamp01((t - cupidFrom) / dialogueInSeconds);
            dialogue.alpha = Mathf.Clamp01(slide * 2f);
            var position = home;
            if (moment != TutorialMoment.Intro) position += Vector2.left * (cupidSlide * (1f - Ease.OutQuad(slide)));
            float r = t - reactFrom;
            switch (moment)
            {
                case TutorialMoment.Intro:
                case TutorialMoment.PerfectMatch:
                    position += Vector2.up * Hops(r, 2);
                    break;
                case TutorialMoment.PartialMatch:
                    position += Vector2.up * (Hops(r, 1) * 0.6f);
                    break;
                case TutorialMoment.OutOfTime:
                    float shake = Mathf.Clamp01(r / shakeSeconds);
                    if (shake > 0f && shake < 1f) position += Vector2.right * (Mathf.Sin(shake * Mathf.PI * 8f) * shakeDistance * (1f - shake));
                    break;
            }
            cupid.anchoredPosition = position;
        }

        private float Hops(float t, int count)
        {
            float hop = t / hopSeconds;
            if (hop < 0f || hop >= count) return 0f;
            return hopHeight * Mathf.Abs(Mathf.Sin(Mathf.PI * hop)) * (hop < 1f ? 1f : 0.5f);
        }

        private static void SetActive(Component component, bool active)
        {
            if (component != null && component.gameObject.activeSelf != active) component.gameObject.SetActive(active);
        }

        /// <summary>Ends whatever was playing and puts the cards, time, the HUD and Mr. Love back at once.</summary>
        private void Abort()
        {
            ReleaseShownCards();
            if (phase != Phase.Idle) Time.timeScale = 1f;
            phase = Phase.Idle;
            moment = TutorialMoment.None;
            secondStep = false;
            page = null;
            flying = false;
            heldReputation = null;
            heldMoney = null;
            foreach (var each in Pages)
                if (each?.root != null) each.root.gameObject.SetActive(false);
            if (dialogue != null) dialogue.gameObject.SetActive(false);
            SetActive(flyer, false);
            SetContinue(-1f);
            if (burst != null) burst.gameObject.SetActive(false);
            if (topBar != null)
            {
                topBar.SetDimmed(false, false);
                topBar.Hold(null, null);
            }
            Unstage();
        }

        /// <summary>Hands the bars the moment drew back to their users.</summary>
        private void Unstage()
        {
            foreach (var card in staged)
                if (card != null) card.StagePatience(null);
            staged.Clear();
        }
    }
}
