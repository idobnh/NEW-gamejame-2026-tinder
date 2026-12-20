# Patch Notes

Short notes on changes players will notice, newest first. The full reasoning and the settings are
in [`DESIGN-DECISIONS.md`](DESIGN-DECISIONS.md).

## 2026-12-20: Mr. Love's tutorial, first round of fixes

- **Mr. Love speaks up:** his lines are in big black capitals, as a block beside him, and he is
  bigger too, as in the artists' pages.
- **A star won or lost shows once:** the tutorial's own star (or bill) flies to the counter as you
  go on; the match's usual popup no longer follows it.
- **The patience page races the three bars:** green, orange and red drain together, so you see the
  red run out first and the orange next.
- **The partial-match page has more room** around its rows, signs and tiles.
- **The lesson cards match their pictures:** the match lesson always deals two blue diamonds, and
  the partial-match lesson a pink diamond and a pink circle, exactly as the white panels show them.
- **The out-of-time page shows how you lose:** Mr. Love's second line is now the five empty stars
  = FIRED!, with the lose sound.
- **A new font for the whole game: Bebas Neue,** tall condensed capitals like the titles. Mr.
  Love's lines are bigger, and the panels, "Press anything to continue", the lose and milestone
  screens and the pause screen use it too; the money and time numbers keep their own font. The
  star, bill and the five empty stars in his lines now sit at the letters' height.

## 2026-12-20: Mr. Love's tutorial

- **A new, shorter tutorial with the artists' new pages.** Mr. Love (the frog Cupid) welcomes you:
  "In my app, I care about one thing only…", and on your press "MONEY & RATINGS" pops into a pill
  as the stars and money counters appear.
- **Four lessons, in the order they matter:** a perfect match (gain a star), a customer running out
  of patience (lose a star), a partial match (make money), then what the patience colours mean.
  Each freezes on a page: a big title, a white panel that draws the rule with coloured tiles, and
  the real cards beside it. Mr. Love says the rule in one line, with the game's own star and bill
  in it, then adds his take ("Almost love. They'll keep paying.").
- **The out-of-time page acts it out:** its patience bar drains in step with the customer's own,
  then "= a lost star", and a star breaks off your rating when you go on.
- **The patience page** turns the pair's bars from green to orange as the panel's orange bar
  lights up.
- **No dark overlay:** the other cards simply step aside for the moment.
- **Gone:** the bad-match and several-shapes lessons, the picture equations, the pointing hand
  and the "what if you lose every star" scene. Six presses take about half a minute.

## 2026-12-19: Cupid speaks again, and the tutorial waits for you

- **Cupid writes a line in every tutorial moment**: the story and his take on it as the boss of
  the dating app (true love is bad for business, so-so dates keep them paying), never a rule.
  Each letter hops into place. No talking sound.
- **"Press anything to continue"** replaces the tapping hand: small, just under Cupid's line, a
  little wave running through its letters while it waits. Any key, mouse button or touch goes on;
  a press while Cupid writes shows his whole line first.
- **Each lesson shows its own counter**: no stars or money at the start. Cupid points out the
  stars pill as the first perfect match earns a star, and the money pill as the first partial
  match earns money; each appears at his touch.
- **The lesson on customers with several shapes is slower and waits for you**: the board goes
  dark, the twin's star, then (on your press) the near miss's money, each built at the usual pace.
- **The what-if of losing every star waits for your press** after a customer walks out.
- **Cupid's emoji bubble is gone**; he hops, droops and shakes instead.

## 2026-12-19: The tutorial, clearer at a glance

- **The tutorial's last board races a red customer against a green one**: the red one, marked
  ▼▼ (two levels down), runs out at 4 s while the green one still has a third of its bar.
- **A bad match shows its cost**: a red broken bar beside the red ✗, and the piece of each card's
  bar breaks off and stays lying under the gap.
- **The colour in the tutorial's picture equation is a little card** whose window has the card's
  colour, instead of a paint drop.
- **Every tutorial customer has a face of their own.**
- **The "tap to go on" hand taps the empty table**, with a ripple, instead of pointing at the result.
- **Why.** Someone who had never played read the tutorial's screenshots alone: they couldn't tell
  what orange meant, what a bad match cost or what the drop stood for, took the hand to mean "tap
  the star", and thought faces came back with new symbols.

## 2026-12-19: The wordless tutorial covers every rule

- **The tutorial's pairs are dealt side by side in the middle**, and the next pair only once the
  last one has gone.
- **The star you win bursts** where it lands in the stars pill (and a star you lose bursts red as
  it leaves), so a quarter of a star shows.
- **A partial match acts out its cost in two steps**: the bars fill back up green, then drop to
  orange with a thud.
- **The last tutorial board has two customers**, one green and one orange, draining side by side:
  the orange one runs out first. Then Cupid shows what happens with no stars left: they blink out,
  the pill turns red, a skull. They come back.
- **More than one shape:** the twin that makes a star then loses a shape, and the same pair only
  makes money (≈ and an orange ✓).
- **The first time your stars fall to two**, the stars pill flashes red and shakes.
- **The "tap to go on" hand** is bigger, pulses, and shows right beside the result, sooner.
- **Why.** A review against every rule found the tutorial didn't show that losing all stars
  ends the game, that orange drains faster, or that sharing only some shapes is not a perfect
  match.

## 2026-12-18: A tutorial without words

- **Cupid doesn't talk any more.** The tutorial is five tiny boards, each changing one thing:
  two identical cards, two that share only a colour, two that share only a shape, two with
  nothing in common, and a lone customer whose patience runs out.
- **After each match, a picture equation** builds under the two cards: a paint drop and the
  shapes of each, = or ≠ between them, ✓ or ✗, then what it was worth (+★, +$ or ✗). The bars act
  out what the match did to patience, and the star or bill flies into its pill.
- **Cupid reacts with an emoji** (heart eyes, thumbs up, hands over face, angry) and a croak, and
  points at the two pills with his frog hand at the start.
- **The first customer with more shapes** is shown next to a twin of themselves: all shapes
  equal, +★. It lets go by itself.
- **Why.** We decided the tutorial should teach with pictures only, and stay short: about 40
  seconds from the first card to the real game.

## 2026-12-16: Pause toggle in the corner, a knock on the table

- **The pause button is a toggle** in a new notch at the table's top-left corner (the artists'
  new frame): the pause icon while you play, the play icon while paused. It stays above the pause
  screen, so the same button plays on.
- **Tapping the empty board knocks on the table**: cards nearby jolt a little, and a small puff of
  dust flies out from your finger. It replaces the ink ring and strokes.
- **Why.** The ring drew too much attention for a click on nothing. Now the table itself answers,
  as boards do in other card games. The button belongs where the artists made room for it, and
  toggles as Space does.

## 2026-12-15: A frog-hand cursor and thicker emoji

- **The cursor is Cupid's frog hand.** It points everywhere, opens over a card you can pick up, and
  grabs while you drag one.
- **Tapping the empty board shows a little "tap"**: an ink ring and three short strokes pop out
  from the fingertip, with the click sound.
- **Why.** The plain arrow didn't belong in the game, and the open hand shows which cards can be
  dragged.
- **The chat emoji are redrawn with a thicker outline** (the artists' new set), so they read
  better at their small size.

## 2026-12-15: The money is a bar

- **The money pill fills green as you earn**, towards the next milestone (2,500$), and is full when
  you reach it. The money and the goal are still written over it, now the same size
  (`412/2,500$`), so it's clear what the bar is.
- **Why.** A bar shows at a glance how close the milestone is; two numbers had to be read and
  compared.
- Once every milestone is reached the bar stays full with the money over it (`2,530$`).
- Tunable on the TopBar prefab: `TopBarView` → Money Fill Seconds (1) and Money Edge Width.

## 2026-12-15: Partially matched cards are thrown apart

- **When a pair finishes chatting, the two cards fly apart**, about a card's width further than
  they sat, fast at first and slowing to a stop.
- **Why.** The pair used to stay side by side after the chat, so the board looked like they were
  still together, and they were the easiest two cards to drop on each other again.
- Tunable on the Board prefab: `CardSeparation` → Throw Apart Distance (1.5; 0 turns it off) and
  Throw Apart Seconds (0.35).

## 2026-12-15: The music follows the rating

- **The intense music now plays only when the rating is low:** it starts at 1.5 stars and the
  calm music comes back at 2.5 stars. It used to start when 12 users were on the board.
- **Why.** The intense music should mean "you are about to be fired", and a full board didn't
  always mean that.
- Both numbers are on the Audio prefab (Intense At Stars, Calm At Stars).

## 2026-12-15: Cupid's voice

- **Cupid talks as he writes.** A short blip for every second letter, at a slightly different
  pitch each time, as in Undertale. It stops at spaces, punctuation and his pauses between
  phrases, so the sound follows the writing. Skipping to the end of a line is silent.
- **He sounds like a frog.** The sounds are the sound artist's three blips, made deeper (about 5.5
  semitones) and croaky: a pulsing, slightly raspy sound that rises in pitch.
- How often they play is on the Tutorial prefab (`TutorialView` → Letters Per Sound); their
  volume and pitch are on the Audio prefab (Cupid Talk). Every sound there now has a Pitch
  slider.
- **Why.** His lines were silent while everything else in the game makes a sound, and a voice
  gives him more character than the text alone.
- **Not yet checked:** by ear in a Web build, and the volume against the music.

## 2026-12-15: Play by touch

- **The Web build plays on a tablet.** Drag cards with a finger, tap through Cupid's lines and the
  title screen, and tap the buttons, as with a mouse. Before, only the buttons answered a touch:
  cards couldn't be dragged and Cupid's introduction never ended.
- **A pause button** in the table's top-right corner, as Space does. It hides while Cupid talks
  and on the other screens.
- **The game fills the browser window** (or the itch.io frame) on every screen, and the page no
  longer scrolls or zooms under a finger. On a 4:3 tablet the table has bars above and below.
- **Why.** Players open the itch.io link on tablets, which have no mouse and no Space key.
- **Not yet checked:** on a real tablet (tested with simulated touches in the Editor), and the music
  starting on the first tap on an iPad.

## 2026-12-14: Milestones, start screen and polish

- **Money milestone at 2,500$.** The run stops for an "AWESOME, you've made me rich" screen (the
  artists' art): play on with **Make Me Even Richer**, or go to the **Main Menu**. The money pill
  shows the goal until then: `412/2,500$`. The amounts are a list on the `GameManager`.
- **The guy on the start screen swipes right** on his phone when you click, then the game starts.
- **Tutorial: a drag hint.** If the first pair isn't matched within 3 seconds, a faint copy of one
  card glides onto the other, so players see that cards are dragged onto each other.
- **Tutorial: Cupid's lines read better.**
  - **Layout:** the gaps between lines are even, and each sentence is split into lines of about
    equal length, breaking at full stops and commas.
  - **Speed:** he writes at an average reader's pace (22 letters a second, was 40), pausing
    briefly after each phrase.
  - **Letters animate in:** pink ink, jelly pop or hop, picked on the Tutorial's `TextReveal`.
    "Rating" and "money" wave gently once written.
  - **The multi-shape lesson** now reads "More shapes, same rules!" (see below).
- **Fixed:** the title music now comes back when you return to the main menu.

## 2026-12-14: Tutorial text

**Why.** Playtesters enjoyed Cupid but came out of the tutorial not understanding some of the
rules. His lines said what had happened, in character, but often not why it happened or what to do
about it, and where a joke and a rule shared a sentence the joke won. Three things had no
explanation at all: that a partial match refills patience, what the bar's colour means, and cards
with more than one shape.

**The rule we wrote to.** Cupid's greed is the instruction: what he wants should always be the
right move. The first sentence of a line states the rule in plain words; the second is his take,
and carries the consequence and what to do.

### Lines changed

| Lesson | Before | Now | Why |
|---|---|---|---|
| Perfect match | True love! Same color AND same shape. / Great for our rating, bad for business. We just lost two paying customers! | True love! Same color AND same shape. / They leave happy and our rating goes up. It's the only way to win stars back. Sadly. | "Bad for business" read as "avoid this", but a perfect match is the only way to regain stars. "Paying customers" suggested the per-second income the game no longer has. |
| Customer runs out of patience | Out of patience! That customer just left, and our rating took a hit. / Lose all our stars, and we're out of business! | Out of patience! That customer walked out, and our rating took a hit. / Keep them dating, or we lose every star and you're fired! | It stated the loss but not the remedy. The lose screen says "FIRED!", so the stakes now match it. |

Unchanged: the introduction, the partial-match line ("Same color or same shape. Close enough! /
That's how we make money and keep them in the app!") and the bad-match line.

### Lessons added

- **Patience, straight after the partial-match lesson** (one more click, same two cards): "That bar
  is their patience. A so-so date fills it right back up! / But string them along and it turns
  orange, then red, and drains faster." It is a separate lesson so neither one is much to read.
  While he says it, the two bars run down and fill back up orange, because the refill could not be
  seen otherwise: nothing drains in that scene.
- **The first card with more than one shape**, once, in normal play: "More shapes, same rules! /
  True love: same color AND all the same shapes. / Close enough: the same color, or just one shape
  in common. Still money!" It reuses the words of the perfect- and partial-match lessons, so the one
  new rule stands out: true love needs every shape. (A first draft, "Ooh, a picky one… True love
  needs the very same card", was confusing: these cards are the easiest to make money from, and
  "the very same card" didn't say what has to match.)

### Lesson removed

- **The first impatient customer**, in normal play ("Uh-oh, this one's getting impatient. / Their
  patience drains faster now. Don't let our money walk away!"). It came up on the first partial
  match of normal play, just after Cupid had called partial matches good business, and never said
  what caused it. The patience lesson above replaces it. Removed for now; it could come back for
  the first red bar.

### Shown differently, to support the text

- Patience bars now appear in the partial-match scene (green, full, not draining) instead of in the
  patience scene, so the player sees the bar before Cupid names it.

### Still open

- The opening is now six clicks and an 8-second wait before normal play. Further changes should
  replace words, not add slides.
- Not yet checked with fresh players. Record what they miss in
  [`PLAYTEST-NOTES.md`](PLAYTEST-NOTES.md), "Other observations".
