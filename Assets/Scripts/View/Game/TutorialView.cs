using System;
using System.Collections.Generic;
using Jam.Core;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace Jam.View
{
    /// <summary>
    /// Shows the tutorial (GameManager.Tutorial), "Cupid's ladder", without a word. Hides the patience
    /// bars and the money until the ladder brings them in. When the tutorial holds the run
    /// (Tutorial.Showing), the moment freezes: time slows to a stop with a soft flash, the board dims,
    /// and the cards it is about glide to the right half of the screen and grow. Under them a
    /// pictogram equation (MatchPictogram) builds up piece by piece: colour = or ≠, shapes = or ≠,
    /// an arrow, and the outcome. A partial match then acts out its cost on the cards' own bars (they
    /// fill up, then drop to orange with a ▼); a bad match's lost seconds break off the bars, turn red
    /// and stay lying under them, beside the cross and a broken bar in the equation. On the walk-out
    /// board the red card (two levels down) wears ▼▼ beside its bar, on the board and on show.
    /// Cupid, on the left, acts his reaction out (hops, a droop, a shake) and writes a line under
    /// himself, letter by letter, each letter hopping into place: the story and his take on what happened, never
    /// a rule (one line per moment, on the prefab). A press of anything while he writes shows the rest
    /// of the line; once the moment is built, his line written and a short pause gone by, a small
    /// "Press anything to continue" fades in just under his line, and a press (any key, any mouse button or a touch) sends a
    /// gained star or bill flying into its HUD pill, which only then fills, glides the cards back, and
    /// time picks up again; the star it fills or empties bursts. A walk-out runs the
    /// other way: a star leaves the stars pill and breaks under the card that ran out, beside the one
    /// that still has patience; then, on the next press, as a "what if", the other stars blink out one
    /// by one, the pill turns red and the board darkens to red while Cupid shakes, before they come back. The first
    /// multi-shape customer is shown, on a fully dimmed board, beside a see-through twin (a star); on
    /// the next press the twin loses a shape and the same equation builds again (only money). Cupid's
    /// introduction, on the empty board, is just him and his line. On the first perfect match his frog
    /// hand points at the stars pill as the star appears, on the first partial one at the money pill as
    /// the bill appears, each pill lighting up as it's pointed at. Card chats caught by a moment are hidden until it's over. In play, the first time the stars are nearly gone, the
    /// stars pill flashes red and shakes. On the Tutorial prefab, placed in Game.unity.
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
            public Vector3 Target;
            public Vector3 TargetScale;
        }

        [Tooltip("Falls back to GameManager.Instance when empty.")]
        [SerializeField] private GameManager manager;
        [Tooltip("Falls back to the BoardView in the scene when empty.")]
        [SerializeField] private BoardView board;
        [Tooltip("Falls back to the TopBarView in the scene when empty.")]
        [SerializeField] private TopBarView topBar;
        [SerializeField] private MatchPictogram pictogram;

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

        [Header("Dimmer")]
        [Tooltip("Covers the camera's view while the run is held. Keep its sorting order below CardView's Spotlight Sorting Order.")]
        [SerializeField] private SpriteRenderer dimmer;
        [SerializeField, Range(0, 1)] private float dimAlpha = 0.82f;
        [Tooltip("The multi-shape lesson dims the busy board to black, so only its cards show.")]
        [SerializeField, Range(0, 1)] private float crowdedDimAlpha = 1f;
        [SerializeField, Min(0.01f)] private float dimFadeSeconds = 0.3f;

        [Header("Cards on show")]
        [Tooltip("Middle of the cards on show, as a point on the screen (0–1): the right half, high enough for the equation under them.")]
        [SerializeField] private Vector2 showAt = new Vector2(0.75f, 0.63f);
        [Tooltip("Height of a card on show, as a share of the screen's height, unless the row needs to be smaller to fit.")]
        [SerializeField, Range(0.1f, 0.9f)] private float showHeight = 0.34f;
        [Tooltip("Space between the two cards on show, as a share of the screen's height: room for the = or ≠ between them.")]
        [SerializeField, Range(0, 0.5f)] private float showGap = 0.17f;
        [Tooltip("The most width the row of cards on show takes, as a share of the screen's width.")]
        [SerializeField, Range(0.1f, 1f)] private float showWidth = 0.46f;
        [Tooltip("Seconds the cards take to glide over, and back.")]
        [SerializeField, Min(0.01f)] private float glideSeconds = 0.5f;
        [Tooltip("How see-through the twin of the first multi-shape customer is.")]
        [SerializeField, Range(0, 1)] private float twinAlpha = 0.7f;

        [Header("Acting it out")]
        [Tooltip("Partial match, after the outcome pops in: the bars fill up from where they were (seconds), hold " +
                 "full and green, then drop a level (orange) with a flash, a thud and a ▼ beside each bar.")]
        [SerializeField, Min(0.01f)] private float refillSeconds = 0.6f;
        [SerializeField, Min(0)] private float refillHoldSeconds = 0.7f;
        [SerializeField, Min(0.01f)] private float levelDropSeconds = 0.45f;
        [Tooltip("Height of a ▼ beside a bar, as a share of the card's height.")]
        [SerializeField] private float chevronShare = 0.16f;
        [Tooltip("Bad match: seconds the lost piece of each bar takes to break off and drop under the bar, starting this long before the outcome is in.")]
        [SerializeField, Min(0.01f)] private float lossFallSeconds = 0.7f;
        [SerializeField, Min(0)] private float lossLead = 0.15f;
        [Tooltip("The colour the broken-off piece turns as it drops.")]
        [SerializeField] private Color lossPieceColour = new Color(0.95f, 0.35f, 0.35f);
        [Tooltip("Walk-out: seconds the star takes from the stars pill down to the equation, and to break once there.")]
        [SerializeField, Min(0.01f)] private float starFallSeconds = 0.7f;
        [SerializeField, Min(0.01f)] private float starBreakSeconds = 0.25f;
        [Tooltip("Seconds a gained star or bill takes to fly into its pill, and how high its path arcs (share of the screen's height).")]
        [SerializeField, Min(0.01f)] private float flightSeconds = 0.55f;
        [SerializeField] private float flightArc = 0.12f;
        [Tooltip("Where a star (or bill) lands in its pill, or a star leaves it: a big copy that grows and fades, " +
                 "and sparks that fly out, so the change shows even when it is a quarter of a star.")]
        [SerializeField] private RectTransform burst;
        [SerializeField, Min(0.01f)] private float burstSeconds = 0.7f;
        [SerializeField] private float burstScale = 2.6f;
        [Tooltip("How far the sparks fly, in canvas units.")]
        [SerializeField] private float sparkDistance = 110f;
        [SerializeField] private Color lossBurstColour = new Color(1f, 0.35f, 0.35f);

        [Header("What if the stars run out")]
        [Tooltip("Walk-out, on the press after the star has broken: this long, then the other stars blink out one at a time, " +
                 "the pill turns red and Cupid shakes; then they come back.")]
        [SerializeField, Min(0)] private float doomAfter = 0.5f;
        [SerializeField, Min(0.01f)] private float doomStarSeconds = 0.2f;
        [SerializeField, Min(0)] private float doomHoldSeconds = 0.9f;
        [SerializeField, Min(0.01f)] private float doomBackSeconds = 0.5f;
        [Tooltip("The dimmed board turns this colour while the stars are out.")]
        [SerializeField] private Color doomDimColour = new Color(0.35f, 0.02f, 0.05f);
        [Tooltip("In play, the first time reputation falls to this share of the most (2 of 5 stars), the stars pill flashes red and shakes.")]
        [SerializeField, Range(0, 1)] private float warnBelow = 0.4f;

        [Header("More than one shape")]
        [Tooltip("On the press after the twin's equation (a star), the twin loses a shape, fading over this long, and the equation shows only money.")]
        [SerializeField, Min(0.01f)] private float nearMissFadeSeconds = 0.5f;

        [Header("Moving on")]
        [Tooltip("Seconds after the moment is built and Cupid's line written before a press moves on.")]
        [SerializeField, Min(0)] private float continueDelay = 0.6f;
        [Tooltip("\"Press anything to continue\": fades in once a press moves on, this far under Cupid's line.")]
        [SerializeField] private TMP_Text continueText;
        [SerializeField] private float continueGap = 30f;
        [SerializeField, Min(0.01f)] private float continueFadeSeconds = 0.4f;

        [Header("Cupid")]
        [Tooltip("Cupid and his line, in the left half of the screen.")]
        [SerializeField] private CanvasGroup dialogue;
        [SerializeField] private RectTransform cupid;
        [Tooltip("How far Cupid slides in from the left, in canvas units.")]
        [SerializeField] private float cupidSlide = 420f;
        [SerializeField, Min(0.01f)] private float dialogueInSeconds = 0.35f;
        [SerializeField, Min(0.01f)] private float dialogueOutSeconds = 0.2f;
        [Tooltip("Seconds after Cupid starts to come in that he acts his reaction out.")]
        [SerializeField, Min(0)] private float reactAt = 0.25f;
        [Tooltip("How high Cupid hops (canvas units) and for how long, on a perfect match; half on a partial one.")]
        [SerializeField] private float hopHeight = 40f;
        [SerializeField, Min(0.01f)] private float hopSeconds = 0.45f;
        [Tooltip("On a walk-out he shakes: this far (canvas units), for this long.")]
        [SerializeField] private float shakeDistance = 14f;
        [SerializeField, Min(0.01f)] private float shakeSeconds = 0.6f;
        [Tooltip("On a bad match he sinks and turns away a little (canvas units, degrees).")]
        [SerializeField] private float droopDistance = 24f;
        [SerializeField] private float droopDegrees = 8f;

        [Header("Cupid's line")]
        [Tooltip("Written under Cupid, letter by letter (TextReveal on it inks each new letter).")]
        [SerializeField] private TMP_Text lineText;
        [Tooltip("Letters a second, and the pause after a full stop and after a comma (seconds).")]
        [SerializeField, Min(1)] private float lettersPerSecond = 30f;
        [SerializeField, Min(0)] private float sentencePause = 0.25f;
        [SerializeField, Min(0)] private float commaPause = 0.1f;
        [Tooltip("Breaks each sentence into lines of about the same length, instead of leaving a word alone on the last.")]
        [SerializeField] private bool balanceLines = true;

        [Header("Lines (the story and Cupid's take, never a rule)")]
        [TextArea(2, 4)] [SerializeField] private string introLine =
            "Welcome aboard! I'm Cupid, and this little dating app is my baby. Love is in the air... and so is money.";
        [TextArea(2, 4)] [SerializeField] private string perfectLine =
            "Ugh, true love. Two happy customers who'll delete my app tonight. At least the reviews will be nice.";
        [TextArea(2, 4)] [SerializeField] private string colourPartialLine =
            "Ooh, sparks! Not too many, not too few.\nThey'll be back for more, and so will their credit cards.";
        [TextArea(2, 4)] [SerializeField] private string shapePartialLine =
            "Another so-so date.\nKeep them hopeful, keep them paying.\nThat's romance, baby!";
        [TextArea(2, 4)] [SerializeField] private string badLine =
            "Yikes. Awkward.\nNobody pays for a date like that.";
        [TextArea(2, 4)] [SerializeField] private string walkOutLine =
            "Did they just walk out on me? Nobody walks out on Cupid!";
        [Tooltip("The walk-out's \"what if\": the stars blink out one by one.")]
        [TextArea(2, 4)] [SerializeField] private string doomLine =
            "Lose all our stars and the app goes under.\nAnd you? You're fired.";
        [TextArea(2, 4)] [SerializeField] private string multiShapeLine =
            "Ooh, a picky one.\nThey know exactly who they want.";
        [Tooltip("The multi-shape lesson's second step: the twin with a shape fewer.")]
        [TextArea(2, 4)] [SerializeField] private string nearMissLine =
            "Almost their type.\nAlmost pays the bills too!";

        [Header("Pointing at the pills")]
        [Tooltip("Cupid's frog hand: on the first perfect match it points at the stars pill, on the first partial one at the money pill, " +
                 "arriving as the gained star or bill appears; it lets go when the moment moves on.")]
        [SerializeField] private RectTransform pointer;
        [Tooltip("What bursts over a pill as it fills or empties: a star, a bill.")]
        [SerializeField] private Sprite starIcon;
        [SerializeField] private Sprite moneyIcon;
        [Tooltip("Seconds the hand takes from Cupid to the pill.")]
        [SerializeField, Min(0.01f)] private float pointerMoveSeconds = 0.4f;
        [Tooltip("Where the fingertip stops, from the pill's middle, in canvas units.")]
        [SerializeField] private Vector2 pointerOffset = new Vector2(10f, -40f);

        private readonly List<ShownCard> shown = new();
        private readonly List<GameObject> hiddenPopups = new();
        private readonly List<GameObject> hiddenChats = new();
        private readonly List<(SpriteRenderer renderer, float alpha)> twinSprites = new();
        private readonly List<(SpriteRenderer renderer, float alpha)> nearSprites = new();
        private GameObject twin, nearTwin;
        private float nearAt, nearBlend, pictogramFrom, reactFrom;
        // The second step of a two-step moment (the walk-out's "what if", the near miss) has started.
        private bool secondStep;
        private float stepAt;
        // Cupid's line: letters in it, how far it is written, a pause at a phrase's end, when it was done.
        private int letters;
        private float written, pauseLeft, lineDoneAt;
        private Vector2 lineHome;
        private bool autoSizeLine;
        private bool warned;
        private Color dimmerColour;
        private float burstTime = float.PositiveInfinity;
        private Image burstImage;
        private Image[] sparks;
        private Phase phase;
        private float phaseTime;
        private float sinceFreeze = float.PositiveInfinity;
        private Tutorial tutorial;
        private TutorialMoment moment;
        private Vector2 cupidHome;
        private Vector2 columnAnchorMin, columnAnchorMax, columnPosition;
        private float dim;
        private float readyAt;
        private float actAt;
        private bool flying;
        private Vector3 flightFrom;
        private float? heldReputation;
        private double? heldMoney;
        private bool starLanded;
        private float unit;
        private float lastPhaseTime;
        private bool pointed;

        /// <summary>
        /// Real time since the last frame, at most a tenth of a second: a hitch, or a browser tab that
        /// was in the background, doesn't skip the moment it is showing.
        /// </summary>
        private static float Step => Mathf.Min(Time.unscaledDeltaTime, 0.1f);

        private void Awake()
        {
            if (cupid != null) cupidHome = cupid.anchoredPosition;
            if (lineText != null)
            {
                lineHome = lineText.rectTransform.anchoredPosition;
                autoSizeLine = lineText.enableAutoSizing;
            }
            if (dialogue != null)
            {
                var column = (RectTransform)dialogue.transform;
                columnAnchorMin = column.anchorMin;
                columnAnchorMax = column.anchorMax;
                columnPosition = column.anchoredPosition;
                dialogue.gameObject.SetActive(false);
            }
            if (dimmer != null)
            {
                dimmerColour = dimmer.color;
                dimmer.enabled = false;
            }
            if (burst != null)
            {
                burstImage = burst.GetComponent<Image>();
                var images = burst.GetComponentsInChildren<Image>(true);
                sparks = System.Array.FindAll(images, image => image != burstImage);
                burst.gameObject.SetActive(false);
            }
            SetActive(pointer, false);
            SetContinue(-1f);
            SetFlash(0f);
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

            bool showPatience = tutorial == null || tutorial.ShowPatience;
            foreach (var card in board.Cards)
                card.SetPatienceVisible(showPatience);

            if (phase == Phase.Idle && tutorial != null && tutorial.IsShowing)
                Begin();
            if (topBar != null)
            {
                bool stars = tutorial == null || tutorial.ShowStars;
                bool money = tutorial == null || tutorial.ShowMoney;
                // The pill Cupid is about to point at first appears as his hand touches it.
                if (phase != Phase.Idle && !pointed && PointedPill is bool pointing)
                {
                    if (pointing) stars = false;
                    else money = false;
                }
                topBar.SetVisible(stars, money, instant: newRun);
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
                    StartShowing();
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
                    tutorial?.Dismiss();
                    break;
            }

            StageBars();
            ShowLevelMarks();
            if (topBar != null) topBar.Hold(heldReputation, heldMoney);
            AnimateBurst();
        }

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

        private void LateUpdate()
        {
            SetFlash(sinceFreeze < flashSeconds ? flashAlpha * FlashCurve(sinceFreeze / flashSeconds) : 0f);

            if (dimmer == null) return;
            bool dimmed = phase is Phase.Freezing or Phase.GlidingOut or Phase.Showing or Phase.GlidingBack;
            dim = Mathf.MoveTowards(dim, dimmed ? 1f : 0f, Time.unscaledDeltaTime / dimFadeSeconds);
            dimmer.enabled = dim > 0f;
            if (!dimmer.enabled) return;

            var colour = Color.Lerp(dimmerColour, doomDimColour, moment == TutorialMoment.WalkOut ? doom : 0f);
            colour.a = (moment == TutorialMoment.MultiShape ? crowdedDimAlpha : dimAlpha) * dim;
            dimmer.color = colour;

            // Cover the whole view, whatever the board's size and the window's shape.
            var view = Camera.main;
            if (view == null || dimmer.sprite == null) return;
            var position = view.transform.position;
            dimmer.transform.position = new Vector3(position.x, position.y, dimmer.transform.position.z);
            float height = view.orthographicSize * 2f * 1.05f;
            var size = dimmer.sprite.bounds.size;
            dimmer.transform.localScale = new Vector3(height * view.aspect / size.x, height / size.y, 1f);
        }

        /// <summary>The tutorial has just started holding the run: freeze, or for the introduction just open dimmed.</summary>
        private void Begin()
        {
            moment = tutorial.Showing;
            pointed = false;
            heldReputation = moment is TutorialMoment.PerfectMatch or TutorialMoment.WalkOut ? tutorial.ReputationBefore : null;
            heldMoney = moment == TutorialMoment.PartialMatch ? tutorial.MoneyBefore : null;
            starLanded = false;
            if (moment == TutorialMoment.Intro)
            {
                // Nothing happened to freeze: it just opens dimmed, on the empty board.
                Time.timeScale = 0f;
                LayOutShownCards();
                Enter(Phase.GlidingOut);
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

        /// <summary>The cards are in place: Cupid comes in and the equation starts to build.</summary>
        private void StartShowing()
        {
            Enter(Phase.Showing);
            secondStep = false;
            stepAt = float.PositiveInfinity;
            ShowDialogue();
            reactFrom = reactAt;
            pictogramFrom = 0f;
            nearAt = float.PositiveInfinity;
            nearBlend = 0f;
            doom = 0f;
            readyAt = 0f;
            if (moment == TutorialMoment.Intro) return;

            var cards = new List<ShownCard>(shown);
            if (cards.Count == 0 || pictogram == null) return;
            var view = Camera.main;
            unit = view.orthographicSize * 2f;
            float bottom = cards[0].Target.y - board.Config.cardSize.y * 0.5f * cards[0].TargetScale.y;
            var users = tutorial.Spotlight;
            float left = cards[0].Target.x, right = cards[cards.Count - 1].Target.x;
            if (moment == TutorialMoment.WalkOut)
            {
                // The arrow and the star under the one who walked out; the other is there to compare bars.
                var leaver = cards.Find(card => card.Card != null && card.Card.User == users[0]);
                float x = leaver.Card != null ? leaver.Target.x : left;
                pictogram.Show(moment, users[0].Traits, null, x, x, bottom, unit, board.Config);
            }
            else
            {
                User a = users.Count > 0 ? users[0] : null;
                User b = moment == TutorialMoment.MultiShape ? a : users.Count > 1 ? users[1] : null;
                // Left to right as shown.
                if (b != null && moment != TutorialMoment.MultiShape && cards[0].Card != null && cards[0].Card.User != a)
                    (a, b) = (b, a);
                pictogram.Show(moment, a.Traits, b.Traits, left, right, bottom, unit, board.Config);
            }

            actAt = pictogram.RowsDoneAt;
            readyAt = moment switch
            {
                TutorialMoment.PartialMatch => actAt + refillSeconds + refillHoldSeconds + levelDropSeconds,
                TutorialMoment.BadMatch => actAt - lossLead + lossFallSeconds,
                // Once the star has broken; the "what if" is the second step.
                TutorialMoment.WalkOut => actAt + starBreakSeconds,
                _ => actAt,
            };
        }

        private bool HasSecondStep => moment is TutorialMoment.WalkOut or TutorialMoment.MultiShape;

        /// <summary>The press after a two-step moment's first step: the "what if", or the near miss.</summary>
        private void StartSecondStep(float t)
        {
            secondStep = true;
            stepAt = t;
            if (moment == TutorialMoment.MultiShape)
                StartNearMiss();
            else
                readyAt = DoomStart + DoomStars * doomStarSeconds + doomHoldSeconds + doomBackSeconds;
            WriteLine();
        }

        /// <summary>
        /// The multi-shape lesson's second step: the twin fades into a copy of the card with one shape
        /// fewer, and the equation's shapes and outcome build again for that pair: ≈, an orange ✓, money.
        /// </summary>
        private void StartNearMiss()
        {
            nearAt = phaseTime;
            var card = shown.Count > 0 ? shown[0].Card : null;
            var user = card != null ? card.User : null;
            if (card == null || user == null || user.Traits.Count < 2 || twin == null)
            {
                readyAt = phaseTime;
                return;
            }
            int count = user.Traits.Count;
            card.SetTraitCount(count - 1);
            nearTwin = DragHint.CopyLook(card, 31000 - 1, nearSprites);
            card.SetTraitCount(count);
            nearTwin.name = "Tutorial Twin, One Shape Fewer";
            nearTwin.SetActive(true);

            var fewer = new List<Trait>(user.Traits);
            fewer.RemoveAt(count - 1);
            float left = shown[0].Target.x, right = shown[shown.Count - 1].Target.x;
            float bottom = shown[0].Target.y - board.Config.cardSize.y * 0.5f * shown[0].TargetScale.y;
            // After the twin has faded into its new look, the shapes and the outcome build again.
            pictogram.Show(moment, user.Traits, fewer, left, right, bottom, unit, board.Config, keepColourRow: true);
            pictogramFrom = phaseTime + nearMissFadeSeconds;
            readyAt = pictogramFrom + pictogram.RowsDoneAt;

            // Cupid takes it back: one small hop, as for any partial match; now it's about money.
            reactFrom = phaseTime;
            if (topBar != null) topBar.SetDimmed(true, false);
        }

        /// <summary>One frame of the moment on show, t seconds in.</summary>
        private void Show(float t)
        {
            AnimateDialogue(t);
            WriteOn(Step);
            if (moment != TutorialMoment.Intro && pictogram != null)
            {
                Point(t);
                pictogram.Animate(t - pictogramFrom);
                // The match's own sound again as its outcome pops in, so the sound means the outcome.
                float pop = pictogramFrom + pictogram.RowsDoneAt - 0.2f;
                if (lastPhaseTime < pop && t >= pop) PlayOutcomeSound();
                if (moment == TutorialMoment.WalkOut)
                {
                    StarLeavesThePill(t);
                    Doom(t);
                }
                if (moment == TutorialMoment.PartialMatch) ThudAtLevelDrop(t);
            }
            if (moment == TutorialMoment.MultiShape)
            {
                nearBlend = nearTwin != null ? Mathf.Clamp01((t - nearAt) / nearMissFadeSeconds) : 0f;
                ShowTwin(1f);
            }

            bool press = AnyPress();
            if (press && !IsLineWritten && t >= dialogueInSeconds * 0.5f)
            {
                // The rest of the line at once; the next press moves on.
                FinishLine();
                press = false;
            }
            float waited = t - Mathf.Max(readyAt, lineDoneAt) - continueDelay;
            SetContinue(waited);
            if (!press || waited < 0f) return;
            if (HasSecondStep && !secondStep)
            {
                SetContinue(-1f);
                StartSecondStep(t);
                return;
            }

            SetContinue(-1f);
            flying = pictogram != null && moment is TutorialMoment.PerfectMatch or TutorialMoment.PartialMatch && pictogram.Outcome.enabled;
            doom = 0f;
            if (topBar != null) topBar.SetDanger(0f);
            if (flying) flightFrom = pictogram.Outcome.transform.position;
            Enter(Phase.GlidingBack);
        }

        private void GlideBack(float t)
        {
            float fade = 1f - Mathf.Clamp01(t / dialogueOutSeconds);
            if (dialogue != null)
            {
                dialogue.alpha = fade;
                if (fade <= 0f) dialogue.gameObject.SetActive(false);
            }
            // The hand lets go as the star or bill sets off.
            if (pointer != null && pointer.TryGetComponent(out CanvasGroup hand)) hand.alpha = Mathf.Min(hand.alpha, fade);
            if (fade <= 0f) SetActive(pointer, false);
            if (pictogram != null) pictogram.SetAlpha(fade, includeOutcome: !flying);
            Glide(1f - Ease.InOutSine(Mathf.Clamp01(t / glideSeconds)));
            if (moment == TutorialMoment.MultiShape) ShowTwin(fade);
            if (flying) Fly(Mathf.Clamp01(t / flightSeconds));
            if (t < glideSeconds || flying) return;

            ReleaseShownCards();
            heldReputation = null;
            heldMoney = null;
            if (pictogram != null) pictogram.Hide();
            if (topBar != null) topBar.SetDimmed(false, false);
            Enter(Phase.Resuming);
        }

        /// <summary>The gained star or bill flies along an arc into its pill, which then fills and swells.</summary>
        private void Fly(float t)
        {
            var outcome = pictogram.Outcome;
            var to = PillWorldPosition(moment == TutorialMoment.PerfectMatch);
            float e = Ease.InOutSine(t);
            var position = Vector3.Lerp(flightFrom, to, e) + Vector3.up * (Mathf.Sin(e * Mathf.PI) * flightArc * unit);
            outcome.transform.position = new Vector3(position.x, position.y, flightFrom.z);
            outcome.transform.localScale = pictogram.OutcomeScale * Mathf.Lerp(1f, 0.55f, e);
            if (t < 1f) return;
            outcome.enabled = false;
            flying = false;
            heldReputation = null;
            heldMoney = null;
            bool stars = moment == TutorialMoment.PerfectMatch;
            Burst(stars ? topBar.StarScreenPosition(manager.State.Reputation / Mathf.Max(manager.State.MaxReputation, 1e-4f)) : topBar.MoneyScreenPosition(),
                stars ? starIcon : moneyIcon, Color.white);
        }

        /// <summary>A big copy of the star (or bill) at this point on the screen grows and fades as sparks fly out.</summary>
        private void Burst(Vector3 screen, Sprite sprite, Color colour)
        {
            if (burst == null || sprite == null) return;
            burst.gameObject.SetActive(true);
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

        // The game-over preview, 0 to 1: how far out the stars are.
        private float doom;

        private float DoomStart => secondStep ? stepAt + doomAfter : float.PositiveInfinity;

        private int StarCount => topBar != null ? Mathf.Max(1, topBar.StarCount) : 5;

        /// <summary>The stars left after the walk-out, counting a part star as one.</summary>
        private int DoomStars
        {
            get
            {
                var state = manager.State;
                return Mathf.Max(1, Mathf.CeilToInt(state.Reputation / Mathf.Max(state.MaxReputation, 1e-4f) * StarCount - 0.001f));
            }
        }

        /// <summary>
        /// The walk-out's "what if": the stars left blink out one at a time from the right, the pill turns
        /// red, the board darkens to red and Cupid shakes (no stars, no job); then they come back.
        /// </summary>
        private void Doom(float t)
        {
            float d = t - DoomStart;
            if (d < 0f || topBar == null) return;
            var state = manager.State;
            int stars = DoomStars;
            float outFor = stars * doomStarSeconds;
            float perStar = state.MaxReputation / StarCount;
            if (d < outFor)
            {
                int left = stars - 1 - Mathf.FloorToInt(d / doomStarSeconds);
                heldReputation = Mathf.Min(state.Reputation, left * perStar);
                doom = Mathf.Clamp01(d / outFor);
            }
            else if (d < outFor + doomHoldSeconds)
            {
                heldReputation = 0f;
                doom = 1f;
                if (reactFrom < DoomStart)
                {
                    reactFrom = t;
                    GameAudio.Play(SoundEvent.UserLeft);
                }
            }
            else
            {
                heldReputation = null;
                doom = 1f - Mathf.Clamp01((d - outFor - doomHoldSeconds) / doomBackSeconds);
            }
            topBar.SetDanger(doom);
        }

        /// <summary>A walk-out: a whole star leaves the stars pill (which drops as it goes), falls to the equation and breaks.</summary>
        private void StarLeavesThePill(float t)
        {
            var outcome = pictogram.Outcome;
            float leaveAt = actAt - starFallSeconds - starBreakSeconds;
            if (t < leaveAt)
            {
                outcome.enabled = false;
                return;
            }
            if (lastPhaseTime < leaveAt)
                Burst(topBar != null ? topBar.StarScreenPosition(tutorial.ReputationBefore / Mathf.Max(manager.State.MaxReputation, 1e-4f)) : Vector3.zero,
                    starIcon, lossBurstColour);
            if (t < DoomStart) heldReputation = null;
            outcome.enabled = true;
            float fall = Mathf.Clamp01((t - leaveAt) / starFallSeconds);
            if (fall < 1f)
            {
                var from = StarWorldPosition(tutorial.ReputationBefore / Mathf.Max(manager.State.MaxReputation, 1e-4f));
                var to = pictogram.OutcomeHome;
                float e = Ease.InQuad(fall);
                var position = Vector3.Lerp(from, to, e) + Vector3.right * (Mathf.Sin(fall * Mathf.PI) * 0.06f * unit);
                outcome.sprite = pictogram.WholeStar;
                outcome.transform.position = new Vector3(position.x, position.y, to.z);
                outcome.transform.localScale = FitScale(outcome.sprite, pictogram.OutcomeScale, pictogram.BrokenStar) * Mathf.Lerp(0.6f, 1f, e);
                outcome.transform.rotation = Quaternion.Euler(0f, 0f, fall * 200f);
                return;
            }
            if (!starLanded)
            {
                starLanded = true;
                GameAudio.Play(SoundEvent.UserLeft);
            }
            float crack = Mathf.Clamp01((t - leaveAt - starFallSeconds) / starBreakSeconds);
            outcome.sprite = pictogram.BrokenStar;
            outcome.transform.position = pictogram.OutcomeHome + Vector3.right * (Mathf.Sin(crack * Mathf.PI * 6f) * (1f - crack) * 0.012f * unit);
            outcome.transform.rotation = Quaternion.identity;
            outcome.transform.localScale = pictogram.OutcomeScale * (1f + 0.25f * Mathf.Sin(crack * Mathf.PI));
        }

        /// <summary>The scale that gives this sprite the height another sprite has at that scale.</summary>
        private static Vector3 FitScale(Sprite sprite, Vector3 scale, Sprite like)
        {
            if (sprite == null || like == null) return scale;
            return scale * (like.bounds.size.y / Mathf.Max(sprite.bounds.size.y, 1e-4f));
        }

        private void ThudAtLevelDrop(float t)
        {
            float dropAt = actAt + refillSeconds + refillHoldSeconds;
            if (lastPhaseTime < dropAt && t >= dropAt) GameAudio.Play(SoundEvent.CardDropEmpty);
        }

        /// <summary>
        /// The ▼ marks beside a patience bar, one for each level it is down, in the bar's colour: as a
        /// partial match drops the shown cards a level; and on the walk-out board, beside the red card's
        /// bar while it races the green one, and beside its empty bar on show. Left alone while the
        /// moment fades out (the equation fades them).
        /// </summary>
        private void ShowLevelMarks()
        {
            if (pictogram == null || phase == Phase.GlidingBack) return;
            int next = 0;
            if (phase == Phase.Showing && moment == TutorialMoment.PartialMatch)
            {
                float drop = (phaseTime - actAt - refillSeconds - refillHoldSeconds) / levelDropSeconds;
                foreach (var entry in shown)
                    if (entry.Card != null)
                        Mark(ref next, entry.Root.position, entry.Root.localScale.y, entry.Card.User, Mathf.Clamp01(drop * 1.5f));
            }
            else if (phase is Phase.Freezing or Phase.GlidingOut or Phase.Showing && moment == TutorialMoment.WalkOut && tutorial.Spotlight.Count > 0)
            {
                // The one who walked out, frozen on the way out, then on show.
                var card = board.FindCard(tutorial.Spotlight[0]);
                if (card != null) Mark(ref next, card.transform.position, card.transform.localScale.y, card.User, 1f);
            }
            else if (phase == Phase.Idle && tutorial != null && tutorial.Current == Tutorial.Board.WalkOut)
            {
                foreach (var card in board.Cards)
                    if (card.User != null && card.enabled)
                        Mark(ref next, card.transform.position, card.transform.localScale.y, card.User, 1f);
            }
            for (int i = next; i < pictogram.ChevronCount; i++)
                pictogram.ShowChevron(i, Vector3.zero, 0f, 0f, Color.clear);
        }

        /// <summary>The user's level marks beside the bar of a card at this place and scale, from mark index on.</summary>
        private void Mark(ref int index, Vector3 centre, float scale, User user, float t)
        {
            int count = user.PatienceLevel == PatienceLevel.Low ? 2 : user.PatienceLevel == PatienceLevel.Mid ? 1 : 0;
            if (count == 0) return;
            var card = board.FindCard(user);
            var colour = card != null ? card.PatienceColour(user.PatienceLevel) : Color.white;
            var size = board.Config.cardSize * scale;
            float height = size.y * chevronShare;
            // Beside the bar's right end; the bar is the bottom 9% of the card's height.
            var first = centre + new Vector3(size.x * 0.5f + height * 0.6f, -size.y * 0.5f + size.y * 0.045f, 0f);
            for (int i = 0; i < count; i++)
                pictogram.ShowChevron(index++, first + Vector3.right * (height * 0.95f * i), height, t, colour);
        }

        /// <summary>
        /// Draws the shown cards' patience bars as the moment acts them out; every other bar draws itself.
        /// Partial: the bars wait where they were, fill up, then drop to orange with a flash. Bad: they
        /// wait full, then the lost seconds break off and drop, red, to lie under the bar. Each hands
        /// back to the user's own patience, which by then matches, so nothing jumps.
        /// </summary>
        private void StageBars()
        {
            foreach (var card in board.Cards)
                card.StagePatience(null);
            if (tutorial == null || phase is Phase.Idle or Phase.Resuming or Phase.GlidingBack) return;
            if (moment is not (TutorialMoment.PartialMatch or TutorialMoment.BadMatch)) return;

            float t = phase == Phase.Showing ? phaseTime : -1f;
            var users = tutorial.Spotlight;
            for (int i = 0; i < users.Count; i++)
            {
                var card = board.FindCard(users[i]);
                if (card == null || i >= tutorial.PatienceBefore.Count) continue;
                float before = tutorial.PatienceBefore[i];
                var user = users[i];
                if (moment == TutorialMoment.PartialMatch)
                {
                    float fill = (t - actAt) / refillSeconds;
                    float drop = (t - actAt - refillSeconds - refillHoldSeconds) / levelDropSeconds;
                    if (drop >= 1f) continue;
                    if (drop >= 0f)
                        card.StagePatience(user.Patience01, user.PatienceLevel, 1f - drop);
                    else
                        card.StagePatience(Mathf.Lerp(before, user.Patience01, Ease.OutQuad(Mathf.Clamp01(fill))), PatienceLevel.High);
                }
                else
                {
                    float fall = (t - actAt + lossLead) / lossFallSeconds;
                    if (fall < 0f)
                        card.StagePatience(before, user.PatienceLevel);
                    else
                    {
                        // The piece stays where it dropped until the moment is over.
                        card.StagePatience(user.Patience01, user.PatienceLevel);
                        card.StagePatienceLoss(before, fall, lossPieceColour);
                    }
                }
            }
        }

        /// <summary>The pill Cupid points at in this moment, if any: the stars on the first perfect match, the money on the first partial one.</summary>
        private bool? PointedPill => moment switch
        {
            TutorialMoment.PerfectMatch when tutorial.Current == Tutorial.Board.Perfect => true,
            TutorialMoment.PartialMatch when tutorial.Current == Tutorial.Board.ColourPartial => false,
            _ => null,
        };

        /// <summary>
        /// Cupid's frog hand goes from him to the pill the moment is about, arriving as the equation's
        /// star or bill pops in; the pill lights up and swells as it's touched, and the hand stays there.
        /// </summary>
        private void Point(float t)
        {
            if (PointedPill is not bool stars || pointer == null || topBar == null || cupid == null) return;
            float arriveAt = pictogramFrom + pictogram.RowsDoneAt - 0.2f;
            float start = arriveAt - pointerMoveSeconds;
            bool arrived = t >= arriveAt;
            pointed |= arrived;
            topBar.SetDimmed(!stars || !arrived, stars || !arrived);
            if (arrived && lastPhaseTime < arriveAt) topBar.Pulse(stars, !stars);

            SetActive(pointer, t >= start);
            if (!pointer.gameObject.activeSelf) return;
            float s = pointer.GetComponentInParent<Canvas>().rootCanvas.scaleFactor;
            var pill = (stars ? topBar.StarScreenPosition(0.5f) : topBar.MoneyScreenPosition()) + (Vector3)(pointerOffset * s);
            var home = cupid.position + new Vector3(140f, 40f, 0f) * s;
            var at = Vector3.Lerp(home, pill, Ease.InOutSine(Mathf.Clamp01((t - start) / pointerMoveSeconds)));
            // A little poke as it arrives.
            pointer.position = at + Vector3.up * (Poke(t - arriveAt) * 10f * s);
            if (pointer.TryGetComponent(out CanvasGroup group)) group.alpha = Mathf.Clamp01((t - start) / 0.15f);
        }

        private void PlayOutcomeSound()
        {
            switch (moment)
            {
                case TutorialMoment.PerfectMatch:
                case TutorialMoment.MultiShape:
                    GameAudio.Play(SoundEvent.PerfectMatch);
                    break;
                case TutorialMoment.PartialMatch:
                    GameAudio.Play(SoundEvent.PartialMatch);
                    break;
                case TutorialMoment.BadMatch:
                    GameAudio.Play(SoundEvent.BadMatch);
                    break;
            }
        }

        private static float Poke(float t) => t >= 0f && t < 0.3f ? Mathf.Sin(t / 0.3f * Mathf.PI) : 0f;

        /// <summary>
        /// "Press anything to continue", t seconds after a press would move on: it fades in under
        /// Cupid's line, its letters hopping into place, and a gentle hop runs through them every few
        /// seconds while it waits (its TextReveal). Negative hides it.
        /// </summary>
        private void SetContinue(float t)
        {
            if (continueText == null) return;
            if (t >= 0f && !continueText.gameObject.activeSelf && lineText != null)
            {
                // Just under the last line Cupid wrote, where the reader's eye ends up.
                float bottom = letters > 0 ? lineText.textBounds.min.y : 0f;
                continueText.rectTransform.anchoredPosition = lineText.rectTransform.anchoredPosition + Vector2.down * (continueGap - bottom);
            }
            SetActive(continueText, t >= 0f);
            if (t >= 0f) continueText.alpha = Mathf.Clamp01(t / continueFadeSeconds);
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

        /// <summary>Where on the board (world) a HUD pill is: the star the reputation fills, or the money bar.</summary>
        private Vector3 PillWorldPosition(bool stars)
        {
            if (topBar == null) return flightFrom;
            if (stars) return StarWorldPosition(manager.State.Reputation / Mathf.Max(manager.State.MaxReputation, 1e-4f));
            return ScreenToWorld(topBar.MoneyScreenPosition());
        }

        private Vector3 StarWorldPosition(float reputation01) =>
            topBar != null ? ScreenToWorld(topBar.StarScreenPosition(reputation01)) : Vector3.zero;

        private static Vector3 ScreenToWorld(Vector3 screen)
        {
            var view = Camera.main;
            var world = view.ScreenToWorldPoint(new Vector3(screen.x, screen.y, -view.transform.position.z));
            world.z = 0f;
            return world;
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
        /// up side by side in the right half of the screen, left to right as they were, whole and at a
        /// size that reads well, with room under them for the equation. The first multi-shape customer
        /// gets a see-through twin beside them. Also hides the effects caught mid-air.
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
            if (cards.Count == 0) return;

            bool withTwin = moment == TutorialMoment.MultiShape;
            int slots = cards.Count + (withTwin ? 1 : 0);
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
                var card = cards[Mathf.Min(i, cards.Count - 1)];
                bool isTwin = i >= cards.Count;
                var home = card.transform.position;
                float x = centre.x - rowWidth * 0.5f + width * (i + 0.5f) + gap * i;
                Transform root = card.transform;
                if (isTwin)
                {
                    twin = DragHint.CopyLook(card, 31000 - 1, twinSprites);
                    twin.name = "Tutorial Twin";
                    twin.transform.position = home;
                    twin.SetActive(true);
                    ShowTwin(0f);
                    root = twin.transform;
                }
                else
                    card.SetSpotlit(true);
                shown.Add(new ShownCard
                {
                    Root = root,
                    Card = isTwin ? null : card,
                    Home = home,
                    HomeScale = card.transform.localScale,
                    Target = new Vector3(x, centre.y, home.z),
                    // Whole, even if caught shrinking away on its way out.
                    TargetScale = Vector3.one * scale,
                });
            }
        }

        private void ShowTwin(float alpha)
        {
            Fade(twinSprites, alpha * (1f - nearBlend));
            if (nearTwin == null || twin == null) return;
            nearTwin.transform.SetPositionAndRotation(twin.transform.position, twin.transform.rotation);
            nearTwin.transform.localScale = twin.transform.localScale;
            Fade(nearSprites, alpha * nearBlend);
        }

        private void Fade(List<(SpriteRenderer renderer, float alpha)> sprites, float alpha)
        {
            foreach (var (renderer, own) in sprites)
            {
                if (renderer == null) continue;
                var colour = renderer.color;
                colour.a = own * alpha * twinAlpha;
                renderer.color = colour;
            }
        }

        /// <summary>
        /// Hides the effects' popups caught mid-air by the freeze: the equation's outcome stands in for
        /// them, and they're removed when the moment is over.
        /// </summary>
        private void HideEffectsInFlight()
        {
            foreach (var popup in FindObjectsByType<Popup>())
            {
                if (!popup.gameObject.activeSelf) continue;
                popup.gameObject.SetActive(false);
                hiddenPopups.Add(popup.gameObject);
            }
            // The cards' chats would float above the dimmed board; they carry on once the moment is over.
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
            }
        }

        /// <summary>Puts every card exactly back where it was, at its own size and sorting, and removes the twin and the effects the equation stood in for.</summary>
        private void ReleaseShownCards()
        {
            foreach (var entry in shown)
            {
                if (entry.Card == null) continue;
                entry.Card.transform.position = entry.Home;
                entry.Card.transform.localScale = entry.HomeScale;
                entry.Card.SetSpotlit(false);
            }
            shown.Clear();
            if (twin != null) Destroy(twin);
            if (nearTwin != null) Destroy(nearTwin);
            twin = nearTwin = null;
            twinSprites.Clear();
            nearSprites.Clear();
            nearBlend = 0f;

            foreach (var popup in hiddenPopups)
                if (popup != null) Destroy(popup);
            hiddenPopups.Clear();
            foreach (var chat in hiddenChats)
                if (chat != null) chat.SetActive(true);
            hiddenChats.Clear();
        }

        private void ShowDialogue()
        {
            if (dialogue == null) return;
            dialogue.gameObject.SetActive(true);
            PlaceColumn(centred: moment == TutorialMoment.Intro);
            WriteLine();
            if (topBar != null)
            {
                // The pills the moment isn't about dim (the one Cupid points at lights up as he touches it).
                bool stars = moment is TutorialMoment.PerfectMatch or TutorialMoment.WalkOut or TutorialMoment.MultiShape;
                bool money = moment == TutorialMoment.PartialMatch;
                topBar.SetDimmed(!stars || PointedPill == true, !money || PointedPill == false);
            }
            AnimateDialogue(0f);
        }

        /// <summary>What Cupid says now: the moment's line, or its second step's.</summary>
        private string Line() => moment switch
        {
            TutorialMoment.Intro => introLine,
            TutorialMoment.PerfectMatch => perfectLine,
            TutorialMoment.PartialMatch => tutorial.Current == Tutorial.Board.ShapePartial ? shapePartialLine : colourPartialLine,
            TutorialMoment.BadMatch => badLine,
            TutorialMoment.WalkOut => secondStep ? doomLine : walkOutLine,
            TutorialMoment.MultiShape => secondStep ? nearMissLine : multiShapeLine,
            _ => string.Empty,
        };

        /// <summary>Starts writing what Cupid says now, from its first letter.</summary>
        private void WriteLine()
        {
            written = 0f;
            pauseLeft = 0f;
            letters = 0;
            lineDoneAt = float.PositiveInfinity;
            if (lineText != null)
            {
                var raw = Line() ?? string.Empty;
                if (balanceLines) raw = Balanced(raw);
                lineText.text = raw;
                // Laid out whole now and only revealed bit by bit, so nothing already written moves.
                PlaceLine();
                letters = lineText.textInfo.characterCount;
                lineText.maxVisibleCharacters = 0;
            }
            if (IsLineWritten) lineDoneAt = phaseTime;
        }

        private bool IsLineWritten => written >= letters;

        /// <summary>The rest of the line at once.</summary>
        private void FinishLine()
        {
            written = letters;
            if (lineText != null) lineText.maxVisibleCharacters = letters;
            lineDoneAt = phaseTime;
        }

        /// <summary>Writes on by this much time, once Cupid is half in, stopping for a moment at the end of each phrase.</summary>
        private void WriteOn(float deltaTime)
        {
            if (IsLineWritten || phaseTime - (secondStep ? stepAt : 0f) < dialogueInSeconds * 0.5f) return;
            if (pauseLeft > 0f)
            {
                pauseLeft -= deltaTime;
                return;
            }
            int before = Mathf.FloorToInt(written);
            written += deltaTime * lettersPerSecond;
            int after = Mathf.Min(letters, Mathf.FloorToInt(written));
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

        /// <summary>The pause after letter i: at a full stop, !, ? or comma that ends a phrase, not mid "...".</summary>
        private float PauseAfter(TMP_CharacterInfo[] characters, int i)
        {
            if (i + 1 >= letters) return 0f;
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
        /// Top-aligned under Cupid, so the line is written downwards from a fixed first line. The size
        /// is settled for the whole line, then held, so it doesn't change as letters appear.
        /// </summary>
        private void PlaceLine()
        {
            lineText.rectTransform.anchoredPosition = lineHome;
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
        /// The line with its own breaks kept and more added, so every sentence of it is set in as few
        /// lines as it needs, of about the same length: no word left alone on a short last line.
        /// Measured with the line's own font, at the size it will be written in.
        /// </summary>
        private string Balanced(string raw)
        {
            lineText.text = raw;
            PlaceLine();
            // A hair narrower than the box, so a line measured to fit is never wrapped again.
            float width = lineText.rectTransform.rect.width - lineText.margin.x - lineText.margin.z - 1f;
            var paragraphs = raw.Split('\n');
            for (int i = 0; i < paragraphs.Length; i++)
                paragraphs[i] = BalancedParagraph(paragraphs[i], width);
            return string.Join("\n", paragraphs);
        }

        private string BalancedParagraph(string paragraph, float width)
        {
            var words = paragraph.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            int n = words.Length;
            if (n < 2) return paragraph;
            // spans[i, j]: the width of words i to j-1 on one line; NaN once they no longer fit.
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

            // As few lines as filling them would take...
            int lines = 0;
            for (int i = 0; i < n; lines++)
            {
                int j = i + 1;
                while (j < n && !float.IsNaN(spans[i, j + 1])) j++;
                if (float.IsNaN(spans[i, j])) return paragraph; // A word wider than the line: leave it to wrap.
                i = j;
            }

            // ...each as close as can be to an even share of the words' width, preferring to break
            // where a reader pauses (after a full stop, then a comma) and never right after "a" or "the".
            float target = 0f;
            for (int i = 0; i < n; i++) target += spans[i, i + 1];
            target /= lines;
            var cost = new float[n + 1, lines + 1];
            var from = new int[n + 1, lines + 1];
            for (int j = 0; j <= n; j++)
                for (int m = 0; m <= lines; m++)
                    cost[j, m] = float.PositiveInfinity;
            cost[0, 0] = 0f;
            for (int m = 1; m <= lines; m++)
                for (int j = 1; j <= n; j++)
                    for (int i = 0; i < j; i++)
                    {
                        float w = spans[i, j];
                        if (float.IsNaN(w) || float.IsPositiveInfinity(cost[i, m - 1])) continue;
                        float c = cost[i, m - 1] + (w - target) * (w - target);
                        if (j < n) c += BreakCost(words[j - 1], words[j], target);
                        if (c < cost[j, m]) { cost[j, m] = c; from[j, m] = i; }
                    }
            if (float.IsPositiveInfinity(cost[n, lines])) return paragraph;

            var broken = new string[lines];
            for (int m = lines, j = n; m > 0; m--)
            {
                int i = from[j, m];
                broken[m - 1] = string.Join(" ", words, i, j - i);
                j = i;
            }
            return string.Join("\n", broken);
        }

        // Short words that read badly at the end of a line, cut off from the words they lead into.
        private static readonly HashSet<string> LeadingWords = new(StringComparer.OrdinalIgnoreCase)
        {
            "a", "an", "the", "for", "and", "or", "but", "of", "to", "in", "on", "at", "by", "with",
            "our", "your", "their", "we", "it", "is", "if", "so", "than", "that", "my", "i'm",
        };

        /// <summary>
        /// What a break between these two words costs, in the same units as an uneven line (pixels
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

        /// <summary>Cupid slides in and acts his reaction out: hops, a small hop, a droop or a shake.</summary>
        private void AnimateDialogue(float t)
        {
            if (dialogue == null) return;
            float slide = Mathf.Clamp01(t / dialogueInSeconds);
            dialogue.alpha = Mathf.Clamp01(slide * 2f);
            if (cupid == null) return;
            var position = cupidHome + Vector2.left * (cupidSlide * (1f - Ease.OutQuad(slide)));
            float angle = 0f;
            float r = t - reactFrom;
            switch (moment)
            {
                case TutorialMoment.MultiShape when nearTwin != null:
                    position += Vector2.up * (Hops(r, 1) * 0.5f);
                    break;
                case TutorialMoment.Intro:
                case TutorialMoment.PerfectMatch:
                case TutorialMoment.MultiShape:
                    position += Vector2.up * Hops(r, 2);
                    break;
                case TutorialMoment.PartialMatch:
                    position += Vector2.up * (Hops(r, 1) * 0.5f);
                    break;
                case TutorialMoment.BadMatch:
                    float droop = Ease.OutQuad(Mathf.Clamp01(r / 0.4f));
                    position += Vector2.down * (droop * droopDistance);
                    angle = -droopDegrees * droop;
                    break;
                case TutorialMoment.WalkOut:
                    // Once as the star breaks, again when the stars are all out.
                    float shakeFrom = reactFrom > reactAt ? reactFrom : actAt - starBreakSeconds;
                    float shake = Mathf.Clamp01((t - shakeFrom) / shakeSeconds);
                    if (shake > 0f && shake < 1f) position += Vector2.right * (Mathf.Sin(shake * Mathf.PI * 8f) * shakeDistance * (1f - shake));
                    break;
            }
            cupid.anchoredPosition = position;
            cupid.localRotation = Quaternion.Euler(0f, 0f, angle);
        }

        private float Hops(float t, int count)
        {
            float hop = t / hopSeconds;
            if (hop < 0f || hop >= count) return 0f;
            return hopHeight * Mathf.Abs(Mathf.Sin(Mathf.PI * hop)) * (hop < 1f ? 1f : 0.5f);
        }

        /// <summary>
        /// Cupid's column sits in the left half, beside the cards on show; with no cards (the
        /// introduction) it's centred on the screen instead.
        /// </summary>
        private void PlaceColumn(bool centred)
        {
            var column = (RectTransform)dialogue.transform;
            if (!centred)
            {
                column.anchorMin = columnAnchorMin;
                column.anchorMax = columnAnchorMax;
                column.anchoredPosition = columnPosition;
                return;
            }
            float width = columnAnchorMax.x - columnAnchorMin.x;
            column.anchorMin = new Vector2(0.5f - width * 0.5f, columnAnchorMin.y);
            column.anchorMax = new Vector2(0.5f + width * 0.5f, columnAnchorMax.y);
            column.anchoredPosition = columnPosition + Vector2.left * cupidHome.x;
        }

        private static void SetActive(Component component, bool active)
        {
            if (component != null && component.gameObject.activeSelf != active) component.gameObject.SetActive(active);
        }

        /// <summary>Ends whatever was playing and puts the cards, time, the HUD and Cupid back at once.</summary>
        private void Abort()
        {
            ReleaseShownCards();
            if (phase != Phase.Idle) Time.timeScale = 1f;
            phase = Phase.Idle;
            moment = TutorialMoment.None;
            flying = false;
            heldReputation = null;
            heldMoney = null;
            if (pictogram != null) pictogram.Hide();
            if (dialogue != null) dialogue.gameObject.SetActive(false);
            SetActive(pointer, false);
            SetContinue(-1f);
            doom = 0f;
            if (burst != null) burst.gameObject.SetActive(false);
            if (topBar != null)
            {
                topBar.SetDimmed(false, false);
                topBar.Hold(null, null);
                topBar.SetDanger(0f);
            }
            if (board != null)
                foreach (var card in board.Cards)
                    card.StagePatience(null);
        }
    }
}
