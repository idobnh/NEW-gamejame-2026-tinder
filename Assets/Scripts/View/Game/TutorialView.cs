using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using Jam.Core;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Jam.View
{
    /// <summary>
    /// Shows the tutorial (GameManager.Tutorial). Hides the patience bars until the tutorial
    /// introduces them, and money until the partial-match scene. When Cupid has something to say,
    /// the moment freezes: time slows to a stop with a soft flash, the board dims, and the cards he
    /// talks about glide to the right half of the screen, side by side and whole, with the scene's
    /// icon (a star, money, a cross) above them. Cupid slides in on the
    /// left, and the HUD pill he isn't talking about dims. A click (after a short reading delay) glides the cards
    /// back to where they were, time picks up again, and the run goes on. On the Tutorial prefab,
    /// placed in Game.unity.
    /// </summary>
    // After the board and drag code, so the click that dismisses Cupid can't also pick up a card.
    [DefaultExecutionOrder(200)]
    public sealed class TutorialView : MonoBehaviour
    {
        private enum Phase { Idle, Freezing, GlidingOut, Talking, GlidingBack, Resuming }

        /// <summary>A word Cupid's lines colour, with a small icon after it.</summary>
        [Serializable]
        private struct Keyword
        {
            [Tooltip("Matched as a whole word, any case; \"money\" also matches \"Money\" but not \"moneybags\".")]
            public string word;
            public Color colour;
            [Tooltip("Name of a sprite in the line's TMP sprite asset, shown after the word; empty for none.")]
            public string icon;
        }

        private struct ShownCard
        {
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

        [Header("Freeze")]
        [Tooltip("Seconds time takes to slow to a stop when Cupid steps in.")]
        [SerializeField, Min(0.01f)] private float freezeSeconds = 0.35f;
        [Tooltip("A soft full-screen flash as time stops.")]
        [SerializeField] private Image flash;
        [SerializeField, Range(0, 1)] private float flashAlpha = 0.35f;
        [SerializeField, Min(0.01f)] private float flashSeconds = 0.5f;
        [Tooltip("Seconds time takes to get back to full speed after Cupid.")]
        [SerializeField, Min(0.01f)] private float resumeSeconds = 0.3f;
        [Tooltip("Seconds after time is back to full speed before the run goes on, so exits that were frozen finish first.")]
        [SerializeField, Min(0)] private float settleSeconds = 0.35f;

        [Header("Dimmer")]
        [Tooltip("Covers the camera's view while Cupid talks. Keep its sorting order below CardView's Spotlight Sorting Order.")]
        [SerializeField] private SpriteRenderer dimmer;
        [SerializeField, Range(0, 1)] private float dimAlpha = 0.82f;
        [SerializeField, Min(0.01f)] private float dimFadeSeconds = 0.3f;

        [Header("Cards on show")]
        [Tooltip("Middle of the cards Cupid talks about, as a point on the screen (0–1): the right half.")]
        [SerializeField] private Vector2 showAt = new Vector2(0.75f, 0.44f);
        [Tooltip("Height of a card on show, as a share of the screen's height, unless the row needs to be smaller to fit.")]
        [SerializeField, Range(0.1f, 0.9f)] private float showHeight = 0.42f;
        [Tooltip("Space between cards on show, as a share of the screen's height.")]
        [SerializeField, Range(0, 0.5f)] private float showGap = 0.05f;
        [Tooltip("The most width the row of cards on show takes, as a share of the screen's width.")]
        [SerializeField, Range(0.1f, 1f)] private float showWidth = 0.44f;

        [Header("Icon on show")]
        [Tooltip("Shown above the cards for each line; empty for none. The match effects' popups, held still.")]
        [SerializeField] private Popup perfectMatchIcon;
        [SerializeField] private Popup partialMatchIcon;
        [SerializeField] private Popup churnIcon;
        [SerializeField] private Popup badMatchIcon;
        [Tooltip("Size of the icon, compared with the popup's size next to a card of normal size.")]
        [SerializeField, Min(0)] private float iconScale = 1f;
        [Tooltip("Space between the top of the cards and the icon's middle, as a share of the screen's height.")]
        [SerializeField] private float iconGap = 0.12f;
        [Tooltip("Seconds the cards take to glide over, and back.")]
        [SerializeField, Min(0.01f)] private float glideSeconds = 0.5f;

        [Header("Cupid")]
        [Tooltip("Cupid and his line, in the left half of the screen.")]
        [SerializeField] private CanvasGroup dialogue;
        [SerializeField] private RectTransform cupid;
        [SerializeField] private TMP_Text lineText;
        [Tooltip("How far Cupid slides in from the left, in canvas units.")]
        [SerializeField] private float cupidSlide = 420f;
        [Tooltip("Seconds Cupid takes to slide in. His line starts being written halfway through.")]
        [SerializeField, Min(0.01f)] private float dialogueInSeconds = 0.4f;
        [Tooltip("Seconds Cupid and his line take to fade away.")]
        [SerializeField, Min(0.01f)] private float dialogueOutSeconds = 0.2f;
        [Tooltip("How fast Cupid's line is written, in letters per second. 0 shows it all at once.")]
        [SerializeField, Min(0)] private float lettersPerSecond = 40f;
        [Tooltip("A click while the line is still being written shows the rest of it at once.")]
        [SerializeField] private bool clickFinishesLine = true;
        [Tooltip("Seconds after the whole line is written before a click moves on, so the player reads it first.")]
        [SerializeField, Min(0)] private float continueDelay = 1.2f;

        [Header("Words")]
        [Tooltip("Words coloured in Cupid's lines, each with a small icon after it.")]
        [SerializeField] private Keyword[] keywords =
        {
            new Keyword { word = "money", colour = new Color32(0x7C, 0xE0, 0x8E, 255), icon = "money" },
            new Keyword { word = "rating", colour = new Color32(0xFF, 0xC9, 0x3C, 255), icon = "rating" },
        };
        [Tooltip("Space between a word and its icon, in ems.")]
        [SerializeField] private float iconSpace = 0.12f;

        [Header("Lines")]
        [Tooltip("Cupid introduces himself before the first scene, on an empty board.")]
        [TextArea(2, 4)] [SerializeField] private string introLine =
            "Welcome! I'm Cupid, the boss around here.\nAnd in this dating app, there are only two things we care about...";
        [Tooltip("Revealed on its own, bigger, by the first click after the intro line.")]
        [SerializeField] private string introPunchline = "RATING AND MONEY!";
        [Tooltip("Size of the punchline, compared with the rest of the line, in percent.")]
        [SerializeField, Min(10)] private float punchlineSize = 130f;
        [Tooltip("Seconds after the punchline appears before a click moves on.")]
        [SerializeField, Min(0)] private float punchlineDelay = 0.6f;
        [Tooltip("How high Cupid hops when he delivers the punchline, in canvas units, and for how long.")]
        [SerializeField] private float hopHeight = 40f;
        [SerializeField, Min(0.01f)] private float hopSeconds = 0.5f;
        [TextArea(2, 4)] [SerializeField] private string perfectMatchLine =
            "True love! Same color AND same shape.\nGreat for our rating, bad for business. We just lost two paying customers!";
        [TextArea(2, 4)] [SerializeField] private string partialMatchLine =
            "Same color or same shape. Close enough!\nThat's how we make money and keep them in the app!";
        [TextArea(2, 4)] [SerializeField] private string churnLine =
            "Out of patience! That customer just left, and our rating took a hit.\nLose all our stars, and we're out of business!";
        [TextArea(2, 4)] [SerializeField] private string impatientLine =
            "Uh-oh, this one's getting impatient.\nTheir patience drains faster now. Don't let our money walk away!";
        [TextArea(2, 4)] [SerializeField] private string badMatchLine =
            "Nothing in common? Yikes.\nBad dates burn their patience and make us no money.";

        private readonly List<ShownCard> shown = new();
        private readonly List<GameObject> hiddenPopups = new();
        private Popup icon;
        private Vector3 iconScaleShown;
        private Phase phase;
        private float phaseTime;
        private float sinceFreeze = float.PositiveInfinity;
        private Tutorial tutorial;
        private Vector2 cupidHome;
        private float written;
        private float writtenAt;
        private int letters;
        private int allLetters;
        private Vector2 lineHome;
        private Vector2 columnAnchorMin, columnAnchorMax, columnPosition;
        private bool autoSizeLine;
        private bool punchlinePending;
        private float readingDelay;
        private float hopAt = float.NegativeInfinity;
        private float dim;

        private void Awake()
        {
            if (cupid != null) cupidHome = cupid.anchoredPosition;
            if (dialogue != null)
            {
                var column = (RectTransform)dialogue.transform;
                columnAnchorMin = column.anchorMin;
                columnAnchorMax = column.anchorMax;
                columnPosition = column.anchoredPosition;
            }
            if (lineText != null)
            {
                lineHome = lineText.rectTransform.anchoredPosition;
                autoSizeLine = lineText.enableAutoSizing;
            }
            if (dialogue != null) dialogue.gameObject.SetActive(false);
            if (dimmer != null) dimmer.enabled = false;
            SetFlash(0f);
        }

        private void OnDisable() => Abort();

        private void Update()
        {
            if (manager == null) manager = GameManager.Instance;
            if (board == null) board = FindAnyObjectByType<BoardView>();
            if (topBar == null) topBar = FindAnyObjectByType<TopBarView>(FindObjectsInactive.Include);
            if (manager == null || board == null) return;

            // A new run, or the tutorial turned off mid-sentence: put everything back at once.
            bool newRun = manager.Tutorial != tutorial;
            if (newRun || (phase != Phase.Idle && (tutorial == null || !tutorial.IsSpeaking)))
                Abort();
            tutorial = manager.Tutorial;

            bool showPatience = tutorial == null || tutorial.ShowPatience;
            foreach (var card in board.Cards) card.SetPatienceVisible(showPatience);
            if (topBar != null) topBar.SetMoneyVisible(tutorial == null || tutorial.ShowMoney, instant: newRun);

            if (phase == Phase.Idle && tutorial != null && tutorial.IsSpeaking)
            {
                // Nothing happened to freeze before the introduction: it just opens dimmed.
                if (tutorial.Speaking == CupidLine.Intro)
                {
                    Time.timeScale = 0f;
                    LayOutShownCards();
                    Enter(Phase.GlidingOut);
                }
                else
                    Enter(Phase.Freezing);
            }
            phaseTime += Time.unscaledDeltaTime;
            sinceFreeze += Time.unscaledDeltaTime;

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
                    ShowIcon(Mathf.Clamp01(phaseTime / glideSeconds), 1f);
                    if (phaseTime < glideSeconds) break;
                    ShowDialogue();
                    Enter(Phase.Talking);
                    break;

                case Phase.Talking:
                    // Held in place: the board would otherwise keep big cards inside its edges.
                    Glide(1f);
                    AnimateDialogueIn(Mathf.Clamp01(phaseTime / dialogueInSeconds));
                    bool click = Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
                    if (!IsLineWritten)
                    {
                        // Written letter by letter once Cupid is half in.
                        if (phaseTime >= dialogueInSeconds * 0.5f)
                            written += Time.unscaledDeltaTime * (lettersPerSecond > 0f ? lettersPerSecond : float.PositiveInfinity);
                        if (click && clickFinishesLine && phaseTime >= dialogueInSeconds)
                            written = letters;
                        if (lineText != null) lineText.maxVisibleCharacters = Mathf.Min(letters, Mathf.FloorToInt(written));
                        if (IsLineWritten) writtenAt = Time.unscaledTime;
                    }
                    else if (click && Time.unscaledTime - writtenAt >= readingDelay)
                    {
                        if (punchlinePending) RevealPunchline();
                        else Enter(Phase.GlidingBack);
                    }
                    break;

                case Phase.GlidingBack:
                    if (dialogue != null)
                    {
                        dialogue.alpha = 1f - Mathf.Clamp01(phaseTime / dialogueOutSeconds);
                        if (dialogue.alpha <= 0f) dialogue.gameObject.SetActive(false);
                    }
                    Glide(1f - Ease.InOutSine(Mathf.Clamp01(phaseTime / glideSeconds)));
                    ShowIcon(1f, 1f - Mathf.Clamp01(phaseTime / dialogueOutSeconds));
                    if (phaseTime < glideSeconds) break;
                    ReleaseShownCards();
                    Enter(Phase.Resuming);
                    break;

                case Phase.Resuming:
                    Time.timeScale = Ease.InQuad(Mathf.Clamp01(phaseTime / resumeSeconds));
                    if (phaseTime < resumeSeconds + settleSeconds) break;
                    Time.timeScale = 1f;
                    Enter(Phase.Idle);
                    tutorial.Dismiss();
                    break;
            }

            // The pills Cupid isn't talking about dim while he talks.
            var focus = phase is Phase.GlidingOut or Phase.Talking && tutorial != null ? tutorial.Focus : TutorialFocus.None;
            if (topBar != null)
                topBar.SetDimmed(focus != TutorialFocus.None && (focus & TutorialFocus.Reputation) == 0,
                                 focus != TutorialFocus.None && (focus & TutorialFocus.Money) == 0);
        }

        private void LateUpdate()
        {
            SetFlash(sinceFreeze < flashSeconds ? flashAlpha * FlashCurve(sinceFreeze / flashSeconds) : 0f);

            if (dimmer == null) return;
            bool dimmed = phase is Phase.Freezing or Phase.GlidingOut or Phase.Talking or Phase.GlidingBack;
            dim = Mathf.MoveTowards(dim, dimmed ? 1f : 0f, Time.unscaledDeltaTime / dimFadeSeconds);
            dimmer.enabled = dim > 0f;
            if (!dimmer.enabled) return;

            var colour = dimmer.color;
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

        private void Enter(Phase next)
        {
            phase = next;
            phaseTime = 0f;
            if (next == Phase.Freezing) sinceFreeze = 0f;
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
        /// Finds the cards Cupid talks about (on the board or frozen on their way out) and lines them
        /// up side by side in the right half of the screen, left to right as they were, whole and at
        /// a size that reads well. Also puts the scene's icon above them and hides the effects caught
        /// mid-air.
        /// </summary>
        private void LayOutShownCards()
        {
            shown.Clear();
            var view = Camera.main;
            if (view == null) return;

            var cards = new List<CardView>();
            foreach (var user in tutorial.Spotlight)
            {
                var card = board.FindCard(user);
                if (card != null && !cards.Contains(card)) cards.Add(card);
            }
            cards.Sort((a, b) => a.transform.position.x.CompareTo(b.transform.position.x));

            HideEffectsInFlight();
            if (cards.Count == 0) return;

            float screenHeight = view.orthographicSize * 2f;
            float screenWidth = screenHeight * view.aspect;
            var cardSize = board.Config.cardSize;
            float gap = showGap * screenHeight;
            float scale = showHeight * screenHeight / cardSize.y;
            // Narrow enough for the whole row to fit its half of the screen.
            float gaps = Mathf.Max(0, cards.Count - 1) * gap;
            scale = Mathf.Min(scale, Mathf.Max(showWidth * screenWidth - gaps, 0.01f) / (cards.Count * cardSize.x));
            float width = cardSize.x * scale;
            float rowWidth = cards.Count * width + gaps;
            var centre = view.ViewportToWorldPoint(new Vector3(showAt.x, showAt.y, 0f));

            for (int i = 0; i < cards.Count; i++)
            {
                var card = cards[i];
                var home = card.transform.position;
                float x = centre.x - rowWidth * 0.5f + width * (i + 0.5f) + gap * i;
                card.SetSpotlit(true);
                shown.Add(new ShownCard
                {
                    Card = card,
                    Home = home,
                    HomeScale = card.transform.localScale,
                    Target = new Vector3(x, centre.y, home.z),
                    TargetScale = card.transform.localScale * scale,
                });
            }

            var iconPrefab = IconFor(tutorial.Speaking);
            if (iconPrefab == null) return;
            icon = Instantiate(iconPrefab, transform);
            // Held still: the popup's own animation never runs.
            icon.enabled = false;
            icon.transform.position = new Vector3(centre.x, centre.y + cardSize.y * 0.5f * scale + iconGap * screenHeight, 0f);
            iconScaleShown = iconPrefab.transform.localScale * (scale * iconScale);
            ShowIcon(0f, 1f);
        }

        /// <summary>Pops the icon in as t goes 0 to 1, and fades it by alpha.</summary>
        private void ShowIcon(float t, float alpha)
        {
            if (icon == null) return;
            float size = t < 0.6f ? Mathf.Lerp(0f, 1.15f, Ease.OutQuad(t / 0.6f)) : Mathf.Lerp(1.15f, 1f, Ease.InOutSine((t - 0.6f) / 0.4f));
            icon.transform.localScale = iconScaleShown * size;
            foreach (var sprite in icon.GetComponentsInChildren<SpriteRenderer>())
            {
                var colour = sprite.color;
                colour.a = alpha;
                sprite.color = colour;
            }
            foreach (var text in icon.GetComponentsInChildren<TMP_Text>())
                text.alpha = alpha;
        }

        /// <summary>
        /// Hides the effects' popups caught mid-air by the freeze: the icon above the cards stands in
        /// for them, and they're removed when Cupid is done.
        /// </summary>
        private void HideEffectsInFlight()
        {
            foreach (var popup in FindObjectsByType<Popup>(FindObjectsSortMode.None))
            {
                if (popup == icon || !popup.gameObject.activeSelf) continue;
                popup.gameObject.SetActive(false);
                hiddenPopups.Add(popup.gameObject);
            }
        }

        private Popup IconFor(CupidLine line) => line switch
        {
            CupidLine.PerfectMatch => perfectMatchIcon,
            CupidLine.PartialMatch => partialMatchIcon,
            CupidLine.Churn => churnIcon,
            CupidLine.BadMatch => badMatchIcon,
            _ => null,
        };

        private void Glide(float t)
        {
            foreach (var entry in shown)
            {
                if (entry.Card == null) continue;
                entry.Card.transform.position = Vector3.LerpUnclamped(entry.Home, entry.Target, t);
                entry.Card.transform.localScale = Vector3.LerpUnclamped(entry.HomeScale, entry.TargetScale, t);
            }
        }

        /// <summary>
        /// Puts every card exactly back where it was, at its own size and sorting, and removes the
        /// icon and the effects it stood in for.
        /// </summary>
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

            // The icon stood in for them, so they don't play again.
            foreach (var popup in hiddenPopups)
                if (popup != null) Destroy(popup);
            hiddenPopups.Clear();
            if (icon != null) Destroy(icon.gameObject);
            icon = null;
        }

        private void ShowDialogue()
        {
            if (dialogue == null) return;
            dialogue.gameObject.SetActive(true);
            PlaceColumn(centred: shown.Count == 0);
            written = 0f;
            letters = 0;
            readingDelay = continueDelay;
            punchlinePending = tutorial.Speaking == CupidLine.Intro && !string.IsNullOrWhiteSpace(introPunchline);
            if (lineText != null)
            {
                var line = Styled(Line(tutorial.Speaking));
                // Icons count as one letter each; tags don't count.
                lineText.text = line;
                lineText.ForceMeshUpdate();
                letters = lineText.textInfo.characterCount;
                // The whole line, punchline and all, is laid out now and only revealed bit by bit, so
                // nothing already written moves.
                lineText.text = punchlinePending ? line + Punchline() : line;
                PlaceLine();
                allLetters = lineText.textInfo.characterCount;
                lineText.maxVisibleCharacters = 0;
            }
            if (IsLineWritten) writtenAt = Time.unscaledTime;
            AnimateDialogueIn(0f);
        }

        private bool IsLineWritten => written >= letters;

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
            // The same width, moved to the middle; Cupid and his line are offset inside it, so undo that too.
            float width = columnAnchorMax.x - columnAnchorMin.x;
            column.anchorMin = new Vector2(0.5f - width * 0.5f, columnAnchorMin.y);
            column.anchorMax = new Vector2(0.5f + width * 0.5f, columnAnchorMax.y);
            column.anchoredPosition = columnPosition + Vector2.left * cupidHome.x;
        }

        private string Punchline() => $"\n<size={punchlineSize}%>{Styled(introPunchline)}</size>";

        /// <summary>
        /// Top-aligned under Cupid, so the line is written downwards from a fixed first line and
        /// always starts the same distance below him.
        /// </summary>
        private void PlaceLine()
        {
            var rect = lineText.rectTransform;
            rect.anchoredPosition = lineHome;
            lineText.alignment = TextAlignmentOptions.Top;
            lineText.maxVisibleCharacters = int.MaxValue;
            // Auto-size picks the size for the whole line, then the size is held: auto-size would
            // otherwise settle on a slightly different size as letters appear, nudging the text.
            if (autoSizeLine) lineText.enableAutoSizing = true;
            lineText.ForceMeshUpdate();
            if (autoSizeLine)
            {
                float size = lineText.fontSize;
                lineText.enableAutoSizing = false;
                lineText.fontSize = size;
                lineText.ForceMeshUpdate();
            }
        }

        /// <summary>The intro's punchline: all at once, big, under the line, with a hop from Cupid.</summary>
        private void RevealPunchline()
        {
            punchlinePending = false;
            readingDelay = punchlineDelay;
            writtenAt = Time.unscaledTime;
            hopAt = Time.unscaledTime;
            if (lineText == null) return;
            // Already laid out in its place; just shown.
            letters = allLetters;
            written = letters;
            lineText.maxVisibleCharacters = letters;
        }

        /// <summary>Colours each keyword and puts its icon after it.</summary>
        private string Styled(string line)
        {
            foreach (var keyword in keywords)
            {
                if (string.IsNullOrWhiteSpace(keyword.word)) continue;
                var colour = ColorUtility.ToHtmlStringRGBA(keyword.colour);
                var icon = string.IsNullOrEmpty(keyword.icon) ? "" : $"<space={iconSpace}em><sprite name=\"{keyword.icon}\">";
                line = Regex.Replace(line, $@"\b{Regex.Escape(keyword.word.Trim())}\b",
                    match => $"<color=#{colour}>{match.Value}</color>{icon}", RegexOptions.IgnoreCase);
            }
            return line;
        }

        private void AnimateDialogueIn(float t)
        {
            if (dialogue == null) return;
            dialogue.alpha = Mathf.Clamp01(t * 2f);
            if (cupid == null) return;
            cupid.anchoredPosition = cupidHome + Vector2.left * (cupidSlide * (1f - Ease.OutQuad(t)));
            // Two quick hops after the punchline.
            float hop = (Time.unscaledTime - hopAt) / hopSeconds;
            if (hop >= 0f && hop < 2f)
                cupid.anchoredPosition += Vector2.up * (hopHeight * Mathf.Abs(Mathf.Sin(Mathf.PI * hop)) * (hop < 1f ? 1f : 0.5f));

        }

        /// <summary>Ends whatever was playing and puts the cards, time and Cupid back at once.</summary>
        private void Abort()
        {
            ReleaseShownCards();
            if (phase != Phase.Idle) Time.timeScale = 1f;
            phase = Phase.Idle;
            if (dialogue != null) dialogue.gameObject.SetActive(false);
            if (topBar != null) topBar.SetDimmed(false, false);
        }

        private string Line(CupidLine line) => line switch
        {
            CupidLine.Intro => introLine,
            CupidLine.PerfectMatch => perfectMatchLine,
            CupidLine.PartialMatch => partialMatchLine,
            CupidLine.Churn => churnLine,
            CupidLine.Impatient => impatientLine,
            CupidLine.BadMatch => badMatchLine,
            _ => string.Empty,
        };
    }
}
