using System.Collections.Generic;
using Jam.Core;
using UnityEngine;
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
    /// Cupid, on the left, reacts with an emoji in a speech bubble and a croak. A click (after a short
    /// pause) sends a gained star or bill flying into its HUD pill, which only then fills, glides the
    /// cards back, and time picks up again; the star it fills or empties bursts. A walk-out runs the
    /// other way: a star leaves the stars pill and breaks under the card that ran out, beside the one
    /// that still has patience; then, as a "what if", the other stars blink out one by one, the pill
    /// turns red and Cupid shows a skull, before they come back. The first multi-shape customer is shown
    /// beside a see-through twin (a star), which then loses a shape (only money). Cupid's
    /// introduction, on the empty board, has his frog hand point at the two pills in turn while his
    /// bubble shows a star, then a bill. Soon after a moment is built, a frog hand taps the empty
    /// table low on the left, a ring rippling out from each tap: a click anywhere moves on. In play, the first time the stars are nearly gone, the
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
        [Tooltip("Walk-out, after the star has broken: this long, then the other stars blink out one at a time, " +
                 "the pill turns red and Cupid shows a skull; then they come back.")]
        [SerializeField, Min(0)] private float doomAfter = 0.5f;
        [SerializeField, Min(0.01f)] private float doomStarSeconds = 0.2f;
        [SerializeField, Min(0)] private float doomHoldSeconds = 0.9f;
        [SerializeField, Min(0.01f)] private float doomBackSeconds = 0.5f;
        [SerializeField] private Sprite doomReaction;
        [Tooltip("The dimmed board turns this colour while the stars are out.")]
        [SerializeField] private Color doomDimColour = new Color(0.35f, 0.02f, 0.05f);
        [Tooltip("In play, the first time reputation falls to this share of the most (2 of 5 stars), the stars pill flashes red and shakes.")]
        [SerializeField, Range(0, 1)] private float warnBelow = 0.4f;

        [Header("More than one shape")]
        [Tooltip("After the twin's equation (a star): this long, then the twin loses a shape (fading over the second time) and the equation shows only money.")]
        [SerializeField, Min(0)] private float nearMissAfter = 0.9f;
        [SerializeField, Min(0.01f)] private float nearMissFadeSeconds = 0.35f;

        [Header("Moving on")]
        [Tooltip("Seconds after everything is shown before a click moves on.")]
        [SerializeField, Min(0)] private float continueDelay = 0.6f;
        [Tooltip("Seconds after everything is shown before the tapping hand appears, if the player hasn't clicked.")]
        [SerializeField, Min(0)] private float tapHintAfter = 1.2f;
        [Tooltip("A frog hand that taps the empty table (where the prefab puts it, clear of Cupid, the cards and the equation): a click anywhere moves on.")]
        [SerializeField] private RectTransform tapHint;
        [Tooltip("A ring under the fingertip that ripples out from each tap.")]
        [SerializeField] private Image tapRing;
        [Tooltip("Seconds of the tap's loop, how far it presses down (canvas units), and how big the ring grows.")]
        [SerializeField, Min(0.1f)] private float tapCycleSeconds = 0.9f;
        [SerializeField] private float tapPress = 18f;
        [SerializeField] private float tapRingScale = 1.6f;
        [Tooltip("The multi-shape moment moves on by itself this long after it is shown (a click is quicker).")]
        [SerializeField, Min(0)] private float multiShapeHoldSeconds = 1.6f;
        [Tooltip("How much faster the multi-shape moment's equation builds than the ladder's.")]
        [SerializeField, Min(0.1f)] private float multiShapeSpeed = 1.6f;

        [Header("Cupid")]
        [Tooltip("Cupid, his speech bubble and his hand, in the left half of the screen.")]
        [SerializeField] private CanvasGroup dialogue;
        [SerializeField] private RectTransform cupid;
        [SerializeField] private RectTransform bubble;
        [SerializeField] private Image bubbleIcon;
        [Tooltip("How far Cupid slides in from the left, in canvas units.")]
        [SerializeField] private float cupidSlide = 420f;
        [SerializeField, Min(0.01f)] private float dialogueInSeconds = 0.35f;
        [SerializeField, Min(0.01f)] private float dialogueOutSeconds = 0.2f;
        [Tooltip("Seconds after Cupid starts to come in that his bubble pops up with his reaction.")]
        [SerializeField, Min(0)] private float bubbleAt = 0.25f;
        [Tooltip("His reaction to each moment: an emoji in his bubble.")]
        [SerializeField] private Sprite perfectReaction;
        [SerializeField] private Sprite partialReaction;
        [SerializeField] private Sprite badReaction;
        [SerializeField] private Sprite walkOutReaction;
        [Tooltip("How high Cupid hops (canvas units) and for how long, on a perfect match; half on a partial one.")]
        [SerializeField] private float hopHeight = 40f;
        [SerializeField, Min(0.01f)] private float hopSeconds = 0.45f;
        [Tooltip("On a walk-out he shakes: this far (canvas units), for this long.")]
        [SerializeField] private float shakeDistance = 14f;
        [SerializeField, Min(0.01f)] private float shakeSeconds = 0.6f;
        [Tooltip("On a bad match he sinks and turns away a little (canvas units, degrees).")]
        [SerializeField] private float droopDistance = 24f;
        [SerializeField] private float droopDegrees = 8f;
        [Tooltip("Croaks with each reaction (his talking sound, Audio prefab → Cupid Talk), this far apart in seconds. 0 for a silent Cupid.")]
        [SerializeField, Min(0)] private int croaks = 3;
        [SerializeField, Min(0.01f)] private float croakGap = 0.11f;

        [Header("Introduction")]
        [Tooltip("Cupid's frog hand that points at the HUD pills.")]
        [SerializeField] private RectTransform pointer;
        [Tooltip("Shown in his bubble while the hand points at the stars, then at the money.")]
        [SerializeField] private Sprite starIcon;
        [SerializeField] private Sprite moneyIcon;
        [Tooltip("Seconds into the introduction: the hand reaches the stars, then the money, then is done.")]
        [SerializeField] private float pointStarsAt = 0.9f;
        [SerializeField] private float pointMoneyAt = 1.8f;
        [SerializeField] private float pointerDoneAt = 2.4f;
        [Tooltip("Seconds the hand takes from one place to the next.")]
        [SerializeField, Min(0.01f)] private float pointerMoveSeconds = 0.4f;
        [Tooltip("Where the fingertip stops, from the pill's middle, in canvas units.")]
        [SerializeField] private Vector2 pointerOffset = new Vector2(10f, -40f);
        [Tooltip("For the introduction Cupid is centred on the screen, this much lower (canvas units), so his hand has room to reach up to the pills.")]
        [SerializeField] private float introDrop = 170f;
        [Tooltip("Seconds after the hand is done before the first board comes by itself.")]
        [SerializeField, Min(0)] private float introAutoSeconds = 2.5f;

        private readonly List<ShownCard> shown = new();
        private readonly List<GameObject> hiddenPopups = new();
        private readonly List<(SpriteRenderer renderer, float alpha)> twinSprites = new();
        private readonly List<(SpriteRenderer renderer, float alpha)> nearSprites = new();
        private GameObject twin, nearTwin;
        private float nearAt, nearBlend, pictogramFrom, bubbleFrom;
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
        private Vector2 cupidHome, bubbleHome;
        private Vector2 columnAnchorMin, columnAnchorMax, columnPosition;
        private Vector2 tapHome;
        private float dim;
        private float readyAt;
        private float actAt;
        private int croaksLeft;
        private float nextCroak;
        private bool flying;
        private Vector3 flightFrom;
        private float? heldReputation;
        private double? heldMoney;
        private bool introMoney;
        private bool starLanded;
        private float unit;
        private float lastPhaseTime;

        /// <summary>
        /// Real time since the last frame, at most a tenth of a second: a hitch, or a browser tab that
        /// was in the background, doesn't skip the moment it is showing.
        /// </summary>
        private static float Step => Mathf.Min(Time.unscaledDeltaTime, 0.1f);

        private void Awake()
        {
            if (cupid != null) cupidHome = cupid.anchoredPosition;
            if (bubble != null) bubbleHome = bubble.anchoredPosition;
            if (tapHint != null) tapHome = tapHint.anchoredPosition;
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
            SetActive(tapHint, false);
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
            if (topBar != null) topBar.SetMoneyVisible(tutorial == null || tutorial.ShowMoney || introMoney, instant: newRun);

            if (phase == Phase.Idle && tutorial != null && tutorial.IsShowing)
                Begin();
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
            Croak();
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
            colour.a = dimAlpha * dim;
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
            ShowDialogue();
            croaksLeft = croaks;
            nextCroak = bubbleAt;
            bubbleFrom = bubbleAt;
            pictogramFrom = 0f;
            nearAt = float.PositiveInfinity;
            nearBlend = 0f;
            doom = 0f;
            readyAt = 0f;
            if (moment == TutorialMoment.Intro)
            {
                readyAt = pointerDoneAt;
                return;
            }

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
                pictogram.Show(moment, a.Traits, b.Traits, left, right, bottom, unit, board.Config,
                    moment == TutorialMoment.MultiShape ? multiShapeSpeed : 1f);
            }

            actAt = pictogram.RowsDoneAt;
            readyAt = moment switch
            {
                TutorialMoment.PartialMatch => actAt + refillSeconds + refillHoldSeconds + levelDropSeconds,
                TutorialMoment.BadMatch => actAt - lossLead + lossFallSeconds,
                TutorialMoment.WalkOut => DoomStart + DoomStars * doomStarSeconds + doomHoldSeconds + doomBackSeconds,
                // Ready once the twin has lost its shape and the equation is rebuilt (StartNearMiss).
                TutorialMoment.MultiShape => float.PositiveInfinity,
                _ => actAt,
            };
            if (moment == TutorialMoment.MultiShape) nearAt = actAt + nearMissAfter;
        }

        /// <summary>
        /// The multi-shape moment's second half: the twin fades into a copy of the card with one shape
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
            pictogram.Show(moment, user.Traits, fewer, left, right, bottom, unit, board.Config, multiShapeSpeed, keepColourRow: true);
            pictogramFrom = phaseTime;
            readyAt = phaseTime + pictogram.RowsDoneAt;

            // Cupid takes it back: a thumbs up, as for any partial match.
            bubbleFrom = phaseTime;
            croaksLeft = croaks;
            nextCroak = phaseTime;
            if (bubbleIcon != null) bubbleIcon.sprite = partialReaction;
        }

        /// <summary>One frame of the moment on show, t seconds in.</summary>
        private void Show(float t)
        {
            AnimateDialogue(t);
            if (moment == TutorialMoment.Intro)
                Introduce(t);
            else if (pictogram != null)
            {
                if (moment == TutorialMoment.MultiShape && t >= nearAt && lastPhaseTime < nearAt) StartNearMiss();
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

            float waited = t - readyAt;
            ShowTapHint(moment != TutorialMoment.MultiShape && waited >= tapHintAfter ? waited - tapHintAfter : -1f);
            bool done = waited >= continueDelay && PointerInput.WasPressedThisFrame
                        || moment == TutorialMoment.MultiShape && waited >= multiShapeHoldSeconds
                        || moment == TutorialMoment.Intro && waited >= introAutoSeconds;
            if (!done) return;

            ShowTapHint(-1f);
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
            SetActive(pointer, false);
            if (pictogram != null) pictogram.SetAlpha(fade, includeOutcome: !flying);
            Glide(1f - Ease.InOutSine(Mathf.Clamp01(t / glideSeconds)));
            if (moment == TutorialMoment.MultiShape) ShowTwin(fade);
            if (flying) Fly(Mathf.Clamp01(t / flightSeconds));
            if (t < glideSeconds || flying) return;

            ReleaseShownCards();
            heldReputation = null;
            heldMoney = null;
            introMoney = false;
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

        private float DoomStart => actAt + starBreakSeconds + doomAfter;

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
        /// red, the board darkens to red and Cupid shows a skull (no stars, no job); then they come back.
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
                if (bubbleIcon != null && bubbleIcon.sprite != doomReaction && doomReaction != null)
                {
                    bubbleIcon.sprite = doomReaction;
                    bubbleFrom = t;
                    croaksLeft = croaks;
                    nextCroak = t;
                    GameAudio.Play(SoundEvent.UserLeft);
                }
            }
            else
            {
                heldReputation = null;
                doom = 1f - Mathf.Clamp01((d - outFor - doomHoldSeconds) / doomBackSeconds);
                if (bubbleIcon != null && bubbleIcon.sprite == doomReaction) bubbleIcon.sprite = walkOutReaction;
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

        /// <summary>
        /// The introduction: Cupid hops in, then his frog hand points at the stars pill (his bubble shows a
        /// star, the pill lights up and swells), then at the money pill (a bill; the pill fades in).
        /// </summary>
        private void Introduce(float t)
        {
            bool atStars = t >= pointStarsAt;
            bool atMoney = t >= pointMoneyAt;
            introMoney = t >= pointMoneyAt - pointerMoveSeconds * 0.5f;
            if (topBar != null)
            {
                topBar.SetDimmed(!atStars, !atMoney);
                if (atStars && lastPhaseTime < pointStarsAt) { topBar.Pulse(true, false); CroakOnce(); }
                if (atMoney && lastPhaseTime < pointMoneyAt) { topBar.Pulse(false, true); CroakOnce(); }
            }
            if (bubbleIcon != null)
            {
                bubbleIcon.sprite = atMoney ? moneyIcon : starIcon;
                bubbleIcon.enabled = atStars;
            }
            if (bubble != null) bubble.localScale = Vector3.one * (atStars ? PopScale((t - pointStarsAt) / 0.25f) : 0f);
            if (atMoney && bubble != null && t - pointMoneyAt < 0.25f) bubble.localScale = Vector3.one * PopScale((t - pointMoneyAt) / 0.25f);

            if (pointer == null || topBar == null || cupid == null) return;
            float start = pointStarsAt - pointerMoveSeconds;
            SetActive(pointer, t >= start && t < pointerDoneAt + 0.25f);
            if (!pointer.gameObject.activeSelf) return;
            var canvas = pointer.GetComponentInParent<Canvas>().rootCanvas;
            float s = canvas.scaleFactor;
            var stars = topBar.StarScreenPosition(0.5f) + (Vector3)(pointerOffset * s);
            var money = topBar.MoneyScreenPosition() + (Vector3)(pointerOffset * s);
            var home = cupid.position + new Vector3(140f, 40f, 0f) * s;
            Vector3 at;
            if (t < pointStarsAt) at = Vector3.Lerp(home, stars, Ease.InOutSine((t - start) / pointerMoveSeconds));
            else if (t < pointMoneyAt - pointerMoveSeconds) at = stars;
            else if (t < pointMoneyAt) at = Vector3.Lerp(stars, money, Ease.InOutSine((t - pointMoneyAt + pointerMoveSeconds) / pointerMoveSeconds));
            else at = money;
            // A little poke each time it arrives.
            float poke = Mathf.Max(Poke(t - pointStarsAt), Poke(t - pointMoneyAt));
            pointer.position = at + Vector3.up * (poke * 10f * s);
            var group = pointer.GetComponent<CanvasGroup>();
            if (group != null) group.alpha = Mathf.Clamp01((pointerDoneAt + 0.25f - t) / 0.25f);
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

        /// <summary>Grows past full size and settles, as t goes 0 to 1; 0 before.</summary>
        private static float PopScale(float t)
        {
            if (t <= 0f) return 0f;
            if (t >= 1f) return 1f;
            return t < 0.6f ? Mathf.Lerp(0f, 1.15f, Ease.OutQuad(t / 0.6f)) : Mathf.Lerp(1.15f, 1f, Ease.InOutSine((t - 0.6f) / 0.4f));
        }

        /// <summary>The hand taps the empty table where the prefab puts it, and a ring ripples out from each tap.</summary>
        private void ShowTapHint(float t)
        {
            if (tapHint == null) return;
            SetActive(tapHint, t >= 0f);
            if (t < 0f) return;
            float cycle = t % tapCycleSeconds / tapCycleSeconds;
            float press = cycle < 0.25f ? Mathf.Sin(cycle / 0.25f * Mathf.PI) : 0f;
            tapHint.anchoredPosition = tapHome + Vector2.down * (press * tapPress);
            tapHint.localScale = Vector3.one * (1f - 0.08f * press);
            var group = tapHint.GetComponent<CanvasGroup>();
            if (group != null) group.alpha = Mathf.Clamp01(t / 0.3f);
            if (tapRing == null) return;
            // From the moment the finger is down, for most of the loop.
            float ripple = Mathf.Repeat(cycle - 0.125f, 1f) / 0.7f;
            tapRing.enabled = ripple < 1f && t > tapCycleSeconds * 0.125f;
            tapRing.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.3f, tapRingScale, Ease.OutQuad(Mathf.Clamp01(ripple)));
            var colour = tapRing.color;
            colour.a = 1f - Mathf.Clamp01(ripple);
            tapRing.color = colour;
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
        }

        private void ShowDialogue()
        {
            if (dialogue == null) return;
            dialogue.gameObject.SetActive(true);
            PlaceColumn(centred: moment == TutorialMoment.Intro);
            if (bubbleIcon != null)
            {
                bubbleIcon.sprite = Reaction(moment);
                bubbleIcon.enabled = bubbleIcon.sprite != null;
            }
            if (bubble != null) bubble.localScale = Vector3.zero;
            if (topBar != null)
            {
                // The pills the moment isn't about dim (the introduction lights them itself).
                bool stars = moment is TutorialMoment.PerfectMatch or TutorialMoment.WalkOut or TutorialMoment.MultiShape;
                bool money = moment == TutorialMoment.PartialMatch;
                if (moment != TutorialMoment.Intro) topBar.SetDimmed(!stars, !money);
            }
            AnimateDialogue(0f);
        }

        private Sprite Reaction(TutorialMoment shownMoment) => shownMoment switch
        {
            TutorialMoment.PerfectMatch or TutorialMoment.MultiShape => perfectReaction,
            TutorialMoment.PartialMatch => partialReaction,
            TutorialMoment.BadMatch => badReaction,
            TutorialMoment.WalkOut => walkOutReaction,
            _ => null,
        };

        /// <summary>Cupid slides in, his bubble pops up, and he acts his reaction out: hops, a nod, a droop or a shake.</summary>
        private void AnimateDialogue(float t)
        {
            if (dialogue == null) return;
            float slide = Mathf.Clamp01(t / dialogueInSeconds);
            dialogue.alpha = Mathf.Clamp01(slide * 2f);
            if (cupid == null) return;
            var position = cupidHome + Vector2.left * (cupidSlide * (1f - Ease.OutQuad(slide)));
            float angle = 0f;
            float r = t - bubbleFrom;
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
                    // Once as the star breaks, again at the skull.
                    float shakeFrom = bubbleFrom > bubbleAt ? bubbleFrom : actAt - starBreakSeconds;
                    float shake = Mathf.Clamp01((t - shakeFrom) / shakeSeconds);
                    if (shake > 0f && shake < 1f) position += Vector2.right * (Mathf.Sin(shake * Mathf.PI * 8f) * shakeDistance * (1f - shake));
                    break;
            }
            cupid.anchoredPosition = position;
            cupid.localRotation = Quaternion.Euler(0f, 0f, angle);
            if (bubble != null && moment != TutorialMoment.Intro)
            {
                // A new reaction pops the bubble again.
                bubble.localScale = Vector3.one * PopScale(r / 0.25f);
                bubble.anchoredPosition = bubbleHome + (position - cupidHome);
            }
        }

        private float Hops(float t, int count)
        {
            float hop = t / hopSeconds;
            if (hop < 0f || hop >= count) return 0f;
            return hopHeight * Mathf.Abs(Mathf.Sin(Mathf.PI * hop)) * (hop < 1f ? 1f : 0.5f);
        }

        /// <summary>Cupid's croaks: a few, one after another, as his bubble pops up.</summary>
        private void Croak()
        {
            if (phase != Phase.Showing || moment == TutorialMoment.Intro || croaksLeft <= 0 || phaseTime < nextCroak) return;
            croaksLeft--;
            nextCroak += croakGap;
            GameAudio.Play(SoundEvent.CupidTalk);
        }

        private void CroakOnce()
        {
            if (croaks > 0) GameAudio.Play(SoundEvent.CupidTalk);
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
            column.anchoredPosition = columnPosition + Vector2.left * cupidHome.x + Vector2.down * introDrop;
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
            introMoney = false;
            if (pictogram != null) pictogram.Hide();
            if (dialogue != null) dialogue.gameObject.SetActive(false);
            SetActive(pointer, false);
            SetActive(tapHint, false);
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
