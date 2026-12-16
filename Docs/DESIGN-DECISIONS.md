# Design Decisions

The design doc in the repo root (`Initial Description`, Hebrew) is the spec. This file records
every decision made on top of it, and every place we changed it. Where the two disagree, this file
wins.

Agreed on 2026-12-09.

## Team and workflow

| Role | Who | Owns |
|---|---|---|
| Dev A | You (repo owner) | Rules, game flow, HUD, audio, builds |
| Dev B | Second programmer | Board, cards, drag and drop, camera, effects, art integration |
| Art | Artists | Portraits, card, board and HUD art, fonts (see `ART-ASSETS.md`) |
| Audio | Team | Background music, sound effects |

- Both developers use Claude Code. Each step in the plans can be handed to Claude.
- Each developer works on short-lived feature branches off `main` (`a/<topic>`, `b/<topic>`) and
  merges small pull requests at least twice a day. `main` must always open and play.
- **Scripts have one owner each; prefabs can be tweaked by anyone.** Each prefab has an owner who
  wires it up and reviews changes to it, but anyone on the team may adjust its visuals in the
  Editor. Claim a prefab before you open it (see "Working in the Editor" below).
- `Game.unity` stays thin and changes rarely. Dev B keeps it; anyone may make a small change after
  announcing it.
- Artists and audio send files; a developer commits them (LFS is already configured). Artists may
  also tweak prefabs directly in the Editor.
- The shared interface between the rules and the views is agreed and merged in the first hour,
  before the split. See `Docs/PLAN.md`.

## Platform and tech

- Main target: **WebGL** for itch.io, played with a mouse or by touch (a tablet's browser; added
  2026-12-15). Not a tablet version: the same build, and the same 16:9 layout, letterboxed on a
  4:3 screen. Keep a desktop build working as a backup.
- The Web build uses the project's own page, `Assets/WebGLTemplates/Responsive` (Player Settings →
  Web → Resolution and Presentation → WebGL Template). The game fills the browser window or itch.io
  frame on every screen, and the page never scrolls, zooms, selects text or opens a long-press menu
  under a finger. The canvas renders at no more than 2 screen pixels per page pixel. (Unity's
  Default page used a fixed 1920×1080 box on desktop browsers, and an iPad's Safari says it is a
  Mac, so it got that box too.)
- Unity's 2D URP template (URP **2D Renderer**, `Assets/Settings/Renderer2D.asset`): orthographic
  camera and `SpriteRenderer`s using sprite assets from `Assets/Art/`. Sprites use the lit sprite
  material, so the scene keeps one **Global Light 2D** at intensity 1.
- HUD, pause overlay, game-over screen and debug overlay: **uGUI Canvas** with **TextMeshPro**
  (both come with the `com.unity.ugui` package), English text. Canvas Scaler set to Scale With
  Screen Size, 1920×1080 reference, match 0.5. (Replaces the earlier UI Toolkit choice, so the UI
  can be laid out and tweaked by hand in the Scene view.)
- One scene, `Game.unity`, replacing the template's `SampleScene`. The camera is a plain script
  (no Cinemachine).
- Input: the Input System package. Presses and the pointer's position come from `PointerInput`
  (`Pointer.current`: the mouse, pen or finger used last), never from `Mouse.current`, so every
  click is also a tap; `Keyboard.current` for the keys. The uGUI buttons take both through the
  EventSystem's input module. A finger only points while it touches, so nothing is hovered by
  touch, and a browser's pretend mouse click just after a tap is ignored.
- Keys are shortcuts only: everything can be done by touch (Space has the pause button; M, mute,
  has no button yet).

## Code structure

- **Rules:** plain C# classes in `Assets/Scripts/Core` (no MonoBehaviours, no scene access). Driven
  by `GameState.Tick` from the `GameManager`.
- **Views:** thin MonoBehaviours in `Assets/Scripts/View` that display state and turn input into
  calls on `GameState`.
- **Balance:** every value from doc section 15 lives in one `GameConfig` ScriptableObject (Dev A).
  Visual tuning that only the board reads (trait colours, board growth, camera, bar colours)
  lives in a separate `BoardConfig` asset (Dev B), so the two developers never edit the same
  asset file.
- **Tests:** Edit Mode tests for the match rules (and the spawn curve) only.

## Working in the Editor

Agreed on 2026-12-09, replacing the earlier "views build what they need from code" approach. The
team wants to tweak the game by hand in Unity, not only through code.

### Everything you can see is a prefab

- Every visible thing is built in the Editor as a prefab: cards, the board background, effects,
  each UI screen. Code **instantiates prefabs and fills in data**; it never builds visuals with
  `new GameObject` and `AddComponent`, and never draws textures at runtime.
- Things that exist many times or come and go (cards, floating "+5" text, hearts) are prefabs that
  a view instantiates. Things that exist once (HUD canvas, board background, `GameManager`, audio)
  are prefab instances placed in `Game.unity`.
- **Layout and look live in the prefab, not in scripts.** Positions, sizes, sprites, colours, fonts
  and sorting are set in the Inspector. A script may only move or resize something at runtime when
  that is the behaviour itself (the patience bar filling, trait icons re-centring for 1–3 traits,
  a tween); even then, the numbers it uses are `[SerializeField]` fields or `BoardConfig` values,
  not literals.
- Scripts reach their children through `[SerializeField]` references wired in the prefab, not
  `transform.Find` or names, so renaming or rearranging the hierarchy can't silently break them.
- Art is imported from files. Placeholder art (trait shapes, card background, placeholder
  portraits) is generated **once**, by an Editor menu item, into PNGs under `Assets/Art/Generated/`
  and committed. Anyone can then replace a PNG or swap the sprite in the prefab.
- The scene stays a short list of prefab instances. Do your work inside prefabs (open them in
  Prefab Mode), not on scene objects; an override on a scene instance is easy to lose and hard to
  merge. Apply overrides to the prefab, or revert them.

### Avoiding merge conflicts

`.prefab`, `.unity` and `.asset` files are YAML and merge badly. The rules:

1. **Claim before you edit.** Say in the team chat which prefab or scene you are opening, and say
   again when it's merged. One person per file at a time; this includes Claude sessions.
2. **Keep prefabs small.** Split big ones with nested prefabs (the HUD is a canvas holding a
   `TopBar`, `PauseOverlay`, `GameOverPanel` and `DebugOverlay` prefab each), so two people can work
   on different parts.
3. **Try alternatives as prefab variants**, not by editing the base prefab.
4. **Commit prefab changes on their own**, in small commits, and merge them quickly.
5. **If a conflict happens anyway**, don't hand-merge the YAML: keep one side whole (`git checkout
   --ours` or `--theirs`) and redo the other side's tweak in the Editor. `unity vcs merge-setup`
   (Unity Smart Merge) can resolve simple cases.
6. Serialized field renames break prefab wiring. Use `[FormerlySerializedAs]` when renaming a
   serialized field.
7. **UI in the scene: anchors, not screen-wide layout groups.** Unity writes values a layout group
   controls into the scene as overrides whenever they differ from the prefab, so a layout group
   whose result depends on the screen size (a full-width bar laying out its children) adds
   overrides on every scene save. Place screen-wide pieces with anchors; keep layout groups for
   fixed-size or content-sized boxes (a stat, a panel). After editing a UI prefab, save it from
   Prefab Mode, save the scene, and check `git diff Assets/Scenes/Game.unity` shows no new
   overrides.

### Claude and the Editor

- Claude edits scenes and prefabs **through the open Editor** with `unity command` (`prefab`,
  `gameobject`, `component`, `scene`), never by writing `.prefab` or `.unity` YAML directly.
- Claude must not move layout or visuals back into code. When a task needs a new visual, Claude
  adds it to a prefab and exposes a serialized field, and says in its summary what it changed in
  which prefab so a human can adjust it.
- Before Claude saves a prefab, a human should not have the same prefab open with unsaved changes.

## Rules: additions and changes to the doc

### Matching (doc 5)

Checked in this order:

1. **Perfect:** both users have exactly the same set of traits.
2. **Partial:** otherwise, if the two cards are the same colour or have a symbol in common,
   whatever the symbol counts. (In code: some trait on one card shares a shape or a colour with
   some trait on the other.)
3. **Bad:** different colours and no symbol in common.

Changed on 2026-12-09, twice: first, different counts needed an identical trait in common; then
every card was given the single-trait rule. Bad matches between multi-trait cards are now rare (a
card with all three shapes can never be a bad match).

**A partial match** refills both users and **they keep their traits**. It also moves each user
down a **patience level**: High (green bar), Mid (orange) after 1 partial match, Low (red) after
2 or more. Every user at a level drains at the same rate: 1×, 1.25× and 1.5×
(`highPatienceDrain`, `midPatienceDrain`, `lowPatienceDrain`; the thresholds are
`midPatienceAfterPartialMatches` and `lowPatienceAfterPartialMatches`). Changed on 2026-12-09: a
partial match used to add a trait to each user.

**Money comes only from partial matches**: 25$ each (`moneyPerPartialMatch`), so partial matches
are worth making. Perfect matches give reputation, not money, and users earn nothing by waiting on
the board. Changed on 2026-12-10: each user on the board used to earn 1$ a second.

**After a partial match the two users chat for 3 seconds** (`partialMatchChatSeconds`). The two
cards slide side by side with a gap between them, and speech bubbles with emoji appear one under
another in the gap, like a message thread: the dropped card speaks first, each card's bubbles lean
toward it and point at it (white on the left, green on the right). Until the chat ends both cards
are tinted dark wine (`#60001b` at 50%, from the artists' palette), can't be picked up or dropped on, and don't lose patience; the pair holds still and
other cards are pushed out of its space. Then the bubbles go and **the two cards are thrown apart**:
each flies straight away from the other, fast at first and slowing to a stop, so the pair ends up
1.5 world units (about a card's width) further apart than they chatted, in 0.35 s. A card the
board's edge stops leaves the rest of the distance to the other. After that they are back on the
board as usual. Set the chat to 0 to turn chatting off; the cards then slide straight to the
thrown-apart spacing. Throw added 2026-12-15, so a pair that has dated doesn't sit right next to
each other, inviting the same match again (`CardSeparation` → Throw Apart Distance, Throw Apart
Seconds; 0 turns it off). Added on 2026-12-10. Tuning: the gap is on the Board
(`CardSeparation` → Chat Gap), the thread layout on the Effects prefab (`CardEffects` → Partial: chat),
the tint on the Card prefab (`Locked Tint`, and `CardView` → Locked).
Made compact on 2026-12-10: the bubbles are 60% of their art and the emoji about 60% of theirs; the
thread is one straight column (no stagger) **between** the two cards, never over them, and the gap
between the cards is the bubbles' width plus 0.03 a side (0.63, was 1.2). The thread stays within
the cards' height. `AgentScripts/ShrinkChat.cs` sets all of it from the bubble size.

**No card ever sits on another.** Free cards push each other apart; a chatting pair moves only as
one block: two pairs that overlap push each other apart, a pair is kept on the board as a block (so
its two cards are never squeezed together at an edge), and a free card is pushed out of a pair's
space through the nearest side the board's edge doesn't block (`CardSeparation`). Overlaps close at
`BoardConfig` → Separation Speed, so a crowded drop takes a moment to settle. (Before 2026-12-10 two
chatting pairs could stay on top of each other until their chats ended.)

**What each event shows** (the `Effects` prefab, art from the artists' second drop):

| Event | On screen |
|---|---|
| Perfect match | The cards slide together and shrink away; a **+star** pops up where they meet (it used to be a heart and a "+5") |
| Partial match | Both cards bounce and slide side by side, greyed; a **+money** popup (a dollar bill) rises between them, then the chat thread |
| Bad match | Unchanged: both cards shake and a small red cross pops up between them |
| A user runs out of patience | A **−star** (an empty star) pops up over the card as it greys out and shrinks away (it used to be "−10") |

### Traits

- **Each card has one colour**, picked evenly; all its symbols are in that colour, with no symbol
  twice. So a 1-symbol card is any of the 9 traits, equally likely, and a 3-symbol card has all three
  symbols. Changed on 2026-12-10: each symbol used to have its own colour. Watch in playtests:
  multi-symbol cards match perfectly far more often now (any two 3-symbol cards of the same colour
  are identical) and are almost never a bad match.
- Users keep the traits they arrive with.
- The starting board and early arrivals have 1 trait. Once 16 users have arrived in the run
  (`multiTraitAfterArrivals`, the starting board counts), each arrival has a 30% chance of 2 traits
  and a 10% chance of 3 (`twoTraitChance`, `threeTraitChance`).
- Traits are flat shapes in the card's colour (the artists' restyled card, 2026-12-10): **Circle =
  circle, Square = tall rectangle, Triangle = diamond**, in **blue `#5cc9ff`, yellow `#fcce08` and
  pink `#ff49a9`** (First, Second, Third, from the artists' palette). The shapes are white sprites in
  `Assets/Art/Cards/Traits/` (`BoardConfig` → Trait Sprites) tinted with `BoardConfig` → Trait
  Colors; Trait Icons is left empty (it takes finished per-colour icons, if the art ever has them).
  The diamond is drawn a little shorter than the others, as in the reference. (Before: ball,
  cocktail glass and diamond icons in blue, dark green and pink; before the art: blue, orange,
  light purple.)
- The card's colour also fills the window behind its portrait (`Card` → `Portrait Backdrop`, coloured
  with `BoardConfig` → Trait Colors).
- The game is not adapted for colour blindness (decided 2026-12-09).
- **The drag target outline is one light grey**, whatever the match would be: the player reads the
  traits, not a coloured hint. (It used to be teal, yellow or red by result.)

### Starting board

- 8 users with 1 trait each, guaranteed to include at least one perfect pair and at least two
  partial pairs.

### Patience (doc 6)

- Every card starts with a **full bar but its own duration**, rolled once at spawn, evenly between
  **24 and 36 seconds** (30 ± 20%). This includes the starting eight, so they don't all expire at
  once.
- A bad match costs **5 seconds** (absolute), so it hurts short-duration users more.

### Pause

- **Space** toggles pause, and so does the **pause button** in the table's top-left corner (for
  touch; added 2026-12-15, a toggle in the corner since 2026-12-16). Pause freezes everything: patience, money, spawns **and** dragging.
- Matching while paused is a config option, **off** by default. (With it on, a player can pause and
  refresh everyone, which removes the time pressure entirely.)

### Settings to flip during playtests (all in `GameConfig`, doc defaults first)

| Setting | Default (doc) | Alternative |
|---|---|---|
| Partial-match refill | Full | Add a fixed number of seconds |
| Money per partial match | 25$ | Any amount |
| Chat after a partial match | 3 s | Any length; 0 turns it off |
| Tutorial: patience of the scene-3 customer, pause before Cupid's freeze, wait before the multi-shape lesson | 8 s, 0 s, 0.8 s | Any |
| Repeat matches between the same pair | Allowed | Banned (the pair previews and plays as Bad) |
| Spawn ramp | Interval shrinks 0.5 s every 30 s | Arrival rate rises linearly |
| Starting reputation | 100 | Any value below the maximum |
| Matching while paused | Off | On |
| Adaptive spawn | Off | Gap stretches on a crowded board, shrinks on a sparse one (target 10) |
| Patience drain speed | 1 (real time) | Any multiplier |
| Patience level drains (High / Mid / Low) | 1 / 1.25 / 1.5 | Set all three to 1 to turn levels off |
| Multi-trait arrivals | After 16 arrivals: 30% two traits, 10% three | Any threshold and chances |

## Board and camera (doc 3, 10)

- While dragging, all card separation pauses so targets stay still. On release, resolve the drop
  against the visible target first, then let surviving overlapping cards gently spread apart.
- Drop target: the card under the mouse pointer or finger; otherwise the card the dragged card overlaps most.
  Dropping on empty space just moves the card.
- The board grows by about 25% area once cards cover about 65% of it. The camera eases out over
  about 1.5 seconds. Growth due during a drag waits for the drop.
- The board shrinks a step (never below its starting size) once cards have covered less than 30%
  of it for 4 seconds, and the camera eases back in. A shrink that would set off a growth is
  skipped. Added on 2026-12-09: in playtests the late-game flood grew the board to its limit, and
  it stayed huge and empty after the player cleared it.
- Cards are kept inside the size the table has eased to, not the size it is heading for, so a card
  is never off the visible table while it grows or shrinks.
- **The player cannot zoom or pan.**
- Zoom-out stops before trait icons drop below 19 px at 1080p (`minTraitIconPixels`; it was 28 with
  the bigger icons, lowered with the flat shapes so the board's largest size stays the same). After that the board stops growing
  and new cards go to the least crowded spot.
- New cards appear at a random free spot, away from the mouse pointer.
- **Look (the artists' restyled board, `Incoming/assets new/play screen/ref 2.png`, 2026-12-10):** a
  pink scratched table (`Table Scratched.png`, `#ffadef`) inside a red frame (`Surround.png`,
  `#ff0046`) with one notch at the top centre holding both HUD pills. The frame's middle is open and
  it is drawn over the table (the table is cut to the opening). The table art is one object (`Board`
  → `Table`) scaled evenly to cover the board, so it keeps its proportions as the board grows; the
  camera fits the frame to the window and its background is the frame's red, so other window shapes
  blend in. Swap any sprite on `Table`'s children to restyle it. (Before: a dark pink surround with a
  notch at the top and the bottom.)
- Cards are kept out of the notch (`BoardBounds` → Keep Out: `Top Notch`, shown as a red gizmo), so
  the HUD pills never hide a card.
- **Parallax (2026-12-10):** the table's scratches are their own layer (`Table` → `Scratches`, drawn
  only inside the table by `Table Mask`, under the frame). As the board grows and the camera pulls
  back, they zoom out less than the cards (on the largest board the cards are 57% of their starting
  size on screen, the scratches 76%), so they seem to sit deeper; shrinking reverses it.
  `ParallaxLayer` → Depth (0 = painted on the table, 1 = far away) and Start Scale (room to zoom
  out); it never lets the layer get smaller than the table. Purely visual: the table top (now plain
  pink, `Table Plain.png`, the same size and pivot as before) still sizes the board.
  `AgentScripts/BuildParallax.cs`.

## Cards (doc 4)

- Laid out as in the artists' restyled card (`Incoming/assets new/play screen/ref 2 icon.png`,
  2026-12-10): a white card (931×1115 px) with a framed square portrait window on the card's colour,
  a row of 1–3 flat shapes below it, and the patience bar **under the card**, outside it (930×109 px,
  17 px below). Together 931×1241 px at 653 px a unit, so `cardSize` is 1.4257 × 1.9005. The prefab
  places each piece as drawn (`AgentScripts/BuildPlayScreen.cs` holds the measurements). Shapes in
  the row are all one height, keep their own widths and have even gaps between their edges; a lone
  shape is 15% bigger. The dashed match-target outline goes round the card and its bar.
- Portraits: square PNGs in `Assets/Art/Portraits/`, **with a transparent background**, shown in a
  rounded window (`Portrait Window.png`, also the mask that clips them) with a dark outline drawn
  over them (`Portrait Frame.png`), so every portrait looks the same whatever its own framing.
  Dropping one in is enough (imported automatically and added to the portrait library). A portrait
  is never shown on two cards at once. Eleven from the artists: the first six and five new ones
  (Curly, Giraffe — his head is out of frame on purpose —, Beanie, Covered Ears, Glasses). Only
  portraits directly in the folder are used: the older white- and coloured-background sets in
  `Portraits/White Background/` and `Portraits/Colored Background/` are kept but unused.
- Patience bar: the patience left is the coloured part at the **left** end, so the bar drains from
  right to left, over a dark green track (`#006143`), with a dark line at its edge (`CardView` →
  Patience From Right, off; Patience Divider). The artists' mockup has it at the right end; the
  team chose right to left (2026-12-10). Its colour is the user's patience level, not how much time is left:
  green `#00bc78` (High), orange `#ff9d00` (Mid), red `#ff0046` (Low), from the artists' palette.
  The colour stays the same as the bar drains.
- A card about to leave (below 20% patience) wiggles slightly back and forth, about 3° each way,
  faster as it runs out (sliders on the Card prefab's CardMotion). No colour: the red pulsing frame
  it used to have gave too much away.

## HUD

- As in the artists' board reference: **only the reputation stars and the money, side by side in the
  top notch** (stars on the left). Users, time and income are no longer shown during play; the lose screen shows the
  time survived.
- Five stars, gold filled over white empty (the artists' stars, laid out as two matching rows:
  `Hud/Stars Gold.png`, `Hud/Stars Empty.png`). Each star is a fifth of reputation and fills
  smoothly, so every loss shows (70 reputation is three and a half stars). The pill swells briefly
  when reputation changes.
- Money is written with the sign after the number (`400$`), everywhere. In the pill it is in the
  artists' numbers font, Almoni Tzar Light (`Assets/Fonts/Almoni Tzar Light.otf`, a commercial font
  the team may use and ship, confirmed 2026-12-10), dark ink on the white pill.
- The pills follow anchors on the table (`Stars Pill Anchor`, `Money Pill Anchor`), so they stay in
  the notch at every board size and window shape.
- **Pause button**, a toggle (2026-12-16, the artists' "כפתור עצירה"): the pause icon while the run
  plays, the play icon while it's paused (`Art/Hud/Pause Button.png`, `Play Button.png`), and a tap
  switches, as Space does. It sits in a **notch at the table's top-left corner** that the artists
  added to the frame for it (`Board/Surround.png`), in the red where the frame and the notch meet,
  as tall as the pills. It follows `Pause Button Anchor` on the table, like the pills; cards are
  kept out of the notch (`Corner Notch`, a keep-out area like `Top Notch`). It takes touches a
  little beyond its edge.
- It shows while a run is on, paused or not, and stays above the pause screen so it can unpause.
  Hidden on the title, lose and milestone screens, and while Cupid talks, when a tap is for him. A
  press on any button is the button's: the card under it isn't picked up. `Hud` prefab →
  `PauseButton`; `AgentScripts/BuildPauseButton.cs` made it, `AgentScripts/BuildPauseCorner.cs`
  moved it to the corner and made it a toggle.

## Cursor

- The mouse cursor is **Cupid's frog hand** (2026-12-15, the artists' Drive folder "עכבר"), in
  three poses: **pointing** everywhere (menus, buttons, the empty board), **open** over a card that
  can be picked up, **grabbing** while a card is dragged. A locked card (chatting) shows no open hand.
- The pointing hand clicks with its fingertip; the other two with the palm (hotspots on the Board
  prefab's `GameCursor`, measured from the 64×64 art). Pixel art: point filtering.
- **Tapping the empty board** (no card under the pointer) **knocks on the table**, with the
  board-click sound (2026-12-16). As in card games where a poke at the board makes the board itself
  answer (Hearthstone's boards), the click acts on the table, not on the screen:
  - **Nearby cards jolt**: within 2.4 units, the closer the harder, a card's picture hops a little,
    wobbles and is nudged away from the knock, then springs back (`CardMotion.Bump`, using the
    springs that hover and pickup use). Its place on the board doesn't change, and a lifted card
    isn't touched.
  - **A puff of dust**: six white specks (white like the table's scratches) fly out from the
    fingertip, slow and fade, over a soft, very faint dent (dark at 10%). All of it is gone in 0.45 s.
  - It replaced a ring and ink strokes drawn over the table (2026-12-15), which read as a symbol on
    the screen, too big and too noticeable for a click on nothing.
- `TapBurst` on the Board prefab (reach, dent and dust settings), fed by
  `CardDragger.EmptyBoardTapped`; the jolt's strength is on `CardMotion` (`bumpHop`,
  `bumpWobbleDegrees`, `bumpNudge`). Above the table, below the cards. Its one shape is
  `Effects/Tap Puff.png`, a soft round spot (`AgentScripts/tap_puff_art.py`,
  `AgentScripts/BuildTapBurst.cs`).
- `GameCursor` reads `CardHover.Hovered` and `CardDragger.IsDragging`. Built by
  `AgentScripts/BuildCursor.cs`. Browsers show custom cursors up to 128 px, so 64 is safe on the Web.

## Start screen

- From the artists' reference (`assets new/start/ref.png`): the red scribbled background, "MISMATCH",
  and a guy in a green hoodie tapping his phone, his head in front of the title, and "CLICK TO START"
  above it. Added 2026-12-10.
- Shown at launch, over everything (`StartScreen` prefab, Canvas order 100). The first run starts
  only when the player clicks anywhere, or presses Enter or Space. The click also lets the browser
  play sound, so the opening music starts with the run.
- The tutorial and Replay Tutorial don't go through it: any new run hides it.
- Cupid (the tutorial's art) flies back and forth in front of the guy, 600 px to each side, at
  250 px a second on average (`StartScreenView` → Cupid Speed), slowing into each end and turning round to face the way he flies,
  with a small bob. Fades in once the guy has risen. Settings: `StartScreenView` → Cupid.
- Motion: the guy rises in and bobs gently, the title pops in, "CLICK TO START" blinks; on the click
  **he swipes right on his phone** (added 2026-12-14): his fingertip presses into the screen
  (0.12 s), drags right across it and flicks up off it (0.28 s), the hand turning a little as the
  wrist follows, the dating-app "like". Then everything fades out (0.35 s) while the hand eases
  back, and the run starts. His hand is the artists' separate piece (with its sleeve, the forearm
  coming up from below the screen), a child of the body (`Character` → `Hand`, pivot at the
  fingertip); settings: `StartScreenView` → Swipe (distance 170 px, lift 30 px, turn 8°). Its
  resting pose matches the old one-piece art's, turned 10° clockwise about the fingertip and slid
  down the arm so the sleeve's cut end stays below the screen. `AgentScripts/BuildStartHand.cs`. All on unscaled time, as the tutorial changes
  `Time.timeScale`. The timings are on the prefab's `StartScreenView`.
- `GameManager` → Start Screen: empty it to skip the screen while working on the game.

## Lose screen

- From the artists' reference (`Art/Reference/Lose Screen.png`, Drive `הפסד/`), added 2026-12-10:
  the white card (`Lose/Panel.png`), a frog Cupid at each top corner facing the middle, five stars,
  the artists' **FIRED!** as the headline (`Lose/Fired.png`, in place of the reference's "ZERO
  RATINGS"), "THE STARS ARE GONE, YOU'RE FIRED!", then TIME and SCORE with the bests under them in
  pink, and **MAIN MENU** / **PLAY AGAIN**.
- The score is only the money reached (`412$`, whole dollars), not "out of" a target. Under each
  number: "Best …", or "New best!" in a deeper pink, gently pulsing. The best time is new: it is kept
  like the best money (`GameManager` → Best Time, PlayerPrefs `BestTime`).
- Plays in on unscaled time, about 2.5 s: the screen dims, the card pops up, the Cupids fly in from
  the sides, the stars go out one by one from the right (each swells, then shrinks away with a
  twist), FIRED! slams down and the card shakes, then the time and money count up and the buttons
  pop in. Afterwards the Cupids bob gently, out of step. A click, Space or Esc skips to the end;
  Enter then plays again. Timings and feel: `GameOverView` on the `GameOverPanel` prefab.
- Buttons (`ButtonFeel`): grow a little and tilt under the pointer, squash when pressed and spring
  back. Main Menu goes back to the title screen, and its click starts the next run; Play Again
  starts one at once.
- Text in TeX Gyre Heros Regular (Helvetica's design, as in the reference), numbers in Almoni Tzar
  Light (as in the money pill). The run breakdown the old screen had is gone; it is still written to
  the console at the end of every run.
- Built by `AgentScripts/BuildLoseScreen.cs` (rebuilds the prefab's contents, no scene changes).

## Milestone screen

- From the artists' reference (`Art/Reference/Milestone Screen.png`, Drive `win/`), added
  2026-12-14: when the money reaches **2500$**, the run stops and a celebration comes up. It has the
  white card, a Cupid at each top corner, five gold stars, **AWESOME**, "YOU'VE MADE ME RICH", and
  **MAIN MENU** / **MAKE ME EVEN RICHER**, all the artists' art (`Art/Milestone/`).
- Make Me Even Richer: the screen shrinks away and the run goes on exactly where it stopped. Main
  Menu: back to the title screen, leaving the run; its click starts a new one.
- The money pill is a **bar that fills green towards the next milestone** (2026-12-15), with the
  money and the milestone written over it, both the same size (`412/2,500$`). The numbers say what
  the bar is; a bar alone didn't.
- One flat green all along (`#00bc78`, the patience bar's and the dollar bill's), in the shape of the
  pill's inside (`Hud/Pill Fill.png`), with a thin dark line where it ends (about 2 of the pill's
  414, under half its outline). It glides to each new amount over about a second (`TopBarView` →
  Money Fill Seconds, Money Edge Width).
- Tried and dropped (2026-12-15): the dollar bill at the bar's left end (too big, and it vanished
  into the green, being the same green), and the bill's metallic sheen on the bar.
- The numbers stay one size up to `9,999/9,999$` (Font Size Max 80; the widest fits at 84);
  longer ones shrink to fit.
- Once every milestone is reached the bar stays full with plain money over it (`2,530$`).
- Built by `AgentScripts/BuildMoneyBar.cs` (TopBar prefab only).
- Milestones are a list on the `GameManager` (Money Milestones, now just 2500), in any order. Each shows once a run;
  money that jumps past several at once shows only the highest. They wait while the run is paused,
  and while Cupid is talking, and Space can't pause over the screen.
- The run is held (`GameState.IsHeld`, as when Cupid talks) by `Milestones` (Core), which
  `GameManager` makes for every run.
- Plays in on unscaled time, about 1.8 s: the screen dims, the card pops up, the Cupids fly in, the
  stars spin in one by one from the left, AWESOME bounces in with a wobble, then the line and the
  buttons. Then the Cupids bob and a twinkle runs along the stars. A click, Space or Esc skips the
  entrance; Enter then plays on. The buttons feel like the lose screen's (`ButtonFeel`). Timings:
  `MilestoneView` on the `MilestonePanel` prefab, nested in the Hud prefab.
- Built by `AgentScripts/BuildMilestoneScreen.cs` (the prefab and its place in the Hud prefab; no
  scene changes).

## Tutorial

Baseline of the flow in `start screen tutorial.txt`, added on 2026-12-10; we expect to change it as
we play it.

- **Scene 0, Cupid introduces himself** on the dimmed, empty board, centred on the screen (with no
  cards on show there's nothing for the right half): "Welcome! I'm Cupid, the boss
  around here. And in this dating app, there are only two things we care about..." A click reveals
  "RATING AND MONEY!" on its own line (bigger; "RATING" gold with the star, "MONEY" green with the
  bill) and Cupid hops; the next click deals scene 1. (Was "MONEY!" alone, changed 2026-12-10.)
- **Three scripted scenes**, each a small board the player acts on before Cupid explains it. Nobody
  arrives and the run's clock (time survived, spawn ramp) doesn't run until they're over.
  1. **Perfect match:** two identical cards, no patience bars, no draining, and no money counter
     yet. Reputation starts one perfect match below the maximum so the gain shows.
     **If the player hasn't matched them after 3 seconds, the game shows what to do** (added
     2026-12-14: some players didn't guess that dragging one card onto another is the game): a
     see-through copy of the left card lifts off it and glides along a small arc onto the right
     card in 1.4 s, which shows the drop outline as a real drag would, then fades; again every 3 s. It
     stops the moment a card is picked up, waits the 3 seconds again after a drop that didn't
     match, and never shows after this scene. `DragHint` on the Tutorial prefab (Idle Seconds,
     Ghost Alpha, the glide's timing and arc).
  2. **Partial match:** two cards sharing a colour or a shape, not both; the money counter fades
     in. The patience bars show for the first time, full and green, and still don't drain; the
     match turns them orange. Cupid speaks the moment they match, before their chat, and gives
     **two lessons, one after the other**: the money ("Same color or same shape. Close enough! /
     That's how we make money and keep them in the app!"), then, on a click, the patience bar
     ("That bar is their patience. A so-so date fills it right back up! / But string them along
     and it turns orange, then red, and drains faster."). The same two cards stay on show;
     only his line is rewritten, and the money pill dims for the second. **The bars act out the
     second lesson:** nothing drains in this scene, so the match's refill wouldn't show. The
     tutorial draws the bars green and full until the patience lesson, then runs them down to a
     quarter and fills them back up orange as he says it (about 2 s; a click can't move on until
     it's done). That is how the match really left them, so play goes on from there. Timings:
     `TutorialView` → Patience lesson; the hook on the card is `CardView.StagePatience`. Once he's done the chat
     plays out, and 0.6 s after it (`tutorialAfterChatSeconds`) the pair logs off quietly (no star
     lost). (Changed 2026-12-14: the bars used to stay hidden until scene 3, and patience levels
     were a separate lesson in normal play; players didn't understand the bar's colour. Two short
     lessons, so neither is much to read.)
  3. **Patience:** one customer with an 8-second patience bar (`tutorialPatienceSeconds`) and no
     one to match. The bar drains for the first time. They run out and a star is lost.
  Then the normal starting board is dealt and play begins, patience bars and all.
- **Two lessons during normal play, once each:** the first bad match, and the first customer who
  arrives with more than one shape ("More shapes, same rules! / True love: same color AND all the
  same shapes. / Close enough: the same color, or just one shape in common. Still money!"). It
  echoes the perfect- and partial-match lessons' words, so the one new thing stands out: true love
  needs every shape. (Reworded the same day: "Ooh, a picky one… True love needs the very same card"
  confused players, as these cards are the easiest to make money from, and "the very same card"
  didn't say what must match.) Cupid waits 0.8 s
  (`tutorialArrivalDelaySeconds`) so their card has popped in; both HUD pills dim, and no icon
  shows. If they're gone by then, he explains the next one instead. Added 2026-12-14: these cards
  had no explanation at all. (The first impatient customer was a lesson here until 2026-12-14; it
  is now the patience lesson of scene 2, and removed from normal play for now.)
- **The lines say what to do, in Cupid's voice** (reworded 2026-12-14, after players missed
  mechanics the jokes had crowded out). Perfect match: "True love! Same color AND same shape. /
  They leave happy and our rating goes up. It's the only way to win stars back. Sadly." (it used
  to read as "avoid this", and "paying customers" suggested the passive income the game no longer
  has). Churn: "Out of patience! That customer walked out, and our rating took a hit. / Keep them
  dating, or we lose every star and you're fired!" (the remedy, and the lose screen's "FIRED!").
- **Cupid freezes the moment.** When something happens that he explains, time slows to a stop
  (0.35 s) with a soft white flash and the board dims. Matches and churns freeze the instant they
  happen, so leaving cards are caught mid-exit. (`cupidDelaySeconds`, 0 by default, can put a pause before the freeze.)
- **Layout:** the cards he talks about glide (0.5 s) to the **right half** of the screen and grow
  to a readable size, side by side and whole (left to right as they were on the board). Every card
  holds its pose (tilt, size) while frozen, and the busy grey tint is off while it is on show. The scene's
  icon sits above them: +star for a perfect match, +money for a partial one, −star for a churn,
  the cross for a bad match. The effect popups caught mid-air are hidden, and dropped when he's
  done. Cupid slides in on the **left half**, centred, with his line written under him (no bubble,
  a column kept clear of the table's edge), in Helvetica's design, TeX Gyre Heros Bold
  (cream, with a plum outline and a soft shadow so it reads on the dimmed board). The team asked for
  Helvetica (2026-12-10; before, the goofy Chewy); Helvetica itself is commercial, and Heros is a
  free font of the same design that the game can ship. A licensed Helvetica can replace it in
  `AgentScripts/BuildTutorial.cs` (`FontSource`). Nothing pulses: the HUD
  pill he isn't talking about dims instead (the stars while he explains money, the money while he
  explains stars, both for patience). Nothing on the board moves while he talks, and dragging and
  Space are off.
- **His lines are set like a typesetter would** (2026-12-14): the same space between every two lines
  (no extra gap where he starts a new sentence), and each sentence broken into lines of about the
  same length, centred, instead of filling a line and leaving "you're fired!" alone on the next.
  Breaks fall after a full stop or a comma where they can, never right after "a", "for", "the" and
  the like, and never one word before a comma ("walked / out,"). Same number of lines as before,
  measured with the real font, icons included, so it holds for any line the team writes.
  `TutorialView` → Balance Lines turns it off.
- **His line is written letter by letter** (22 letters a second, spaces included: an average
  reader's pace, 238 words a minute in Brysbaert's 2019 review of 190 studies, at about 5.7
  characters a word; it was 40 until 2026-12-14, too fast to read along. `TutorialView` → Letters Per
  Second; 0 shows it all at once). A click while it's being written shows the rest at once. The
  words "money" (green) and "rating" (gold) are coloured, each followed by a small icon (a dollar
  bill, a star); the words, colours and icons are a list on `TutorialView` → Words. The lines
  (agreed on 2026-12-10) say "rating" for reputation so the star shows; they're on the Tutorial
  prefab (`TutorialView` → Lines).
- **New letters appear in pink ink** (2026-12-14): each letter appears in the game's hot pink
  (`#ff49a9`) and cools to its own colour (cream, or a keyword's gold or green) over about half a
  second, so the writing head glows pink as Cupid writes and nothing moves under the reader's eyes.
  Icons keep their colours. Chosen after two bouncier styles were tried and dropped: a hop (each
  letter rose from below its line and settled) and a jelly pop (each grew with a squash-and-stretch
  wobble). Both are still there to compare (`TextReveal` → Style: Pink Ink, Jelly Pop or Hop;
  switchable while playing). Letters shown together (the punchline, or a click that finishes the
  line) ripple in one after another, the whole ripple at most 0.35 s. Once written, "rating" and
  "money" and their icons keep a gentle wave while he waits for the click. Writing stops for 0.3 s
  after a full stop, ! or ?, and 0.12 s after a comma, so he speaks in phrases (`TutorialView` →
  Sentence Pause, Comma Pause). The reveal and the wave are `TextReveal` on the line (settings
  there), which works on any TextMeshPro text revealed letter by letter; the layout never moves,
  only how the letters are drawn.
- **Cupid has a voice** (2026-12-15): a short talking sound as his line is written, as in
  Undertale. One sound for every 2 letters (`TutorialView` → Letters Per Sound; 1 is every letter,
  0 a silent Cupid), which at 22 letters a second is 11 a second: the sounds are 70 to 100 ms long,
  so they barely run into each other. Spaces, punctuation and the star and bill icons make no
  sound, and each phrase starts with one, so his voice stops and starts with the writing. A click
  that shows the rest of the line at once is silent; the punchline, shown at once, gets one sound.
  The sound is one of the sound artist's three blips, made into a frog's croak (see Audio), picked
  at random, at a pitch up to 5% higher or lower (`Audio` prefab → Cupid Talk: clips, volume,
  pitch, pitch variation). They play on their own
  source (`Audio` → Voice): a source has one pitch, and on the shared effect sources 11 pitch
  changes a second would bend the match sound still playing under him.
- **Moving on:** clicks are ignored for 1.2 s after the whole line is written, so the player reads
  it first. After that a click anywhere fades him out, glides the cards back to exactly where they were, and
  eases time back up, so the frozen exits finish. There is no "click to continue" text.
- Timings, the dim and flash strength, where the cards go and how big they get, and Cupid's lines
  are all on the Tutorial prefab (`TutorialView`).
- **Replaying it while working on it:** tick **Always Play Tutorial** on the GameManager (every
  run starts with it), use **Replay Tutorial** in the GameManager's ⋮ menu, or press **T** in play
  (Editor and development builds).
- **On and off:** the pause screen has a **Tutorial: On / Off** button, remembered between sessions.
  New players start with it on (`GameManager` → Tutorial By Default). It turns itself off once the
  opening scenes are done; turning it off mid-tutorial skips the rest, and turning it on takes
  effect from the next run.
- Code: the rules are `Jam.Core.Tutorial` (driven by the `GameManager` beside `GameState`); the
  look is `TutorialView` on `Assets/Prefabs/Systems/Tutorial.prefab` in `Game.unity`. Added to the
  shared contract: `GameState.IsHeld`, `GameState.UserLoggedOff`, `GameManager.Tutorial` and
  `GameManager.TutorialEnabled`.

## Audio

- The artists' music follows the rating: **the opening plays once and runs into the main (chill)
  loop. When the rating is down to 1.5 stars, the speedup plays once and runs into the intense
  loop; when the player wins it back up to 2.5 stars, the main loop fades back in.** A new run
  starts calm. Both numbers (`Audio` → Intense At Stars, Calm At Stars) and the fades are on the
  Audio prefab. The two are a star apart on purpose: a customer leaving costs half a star and a
  perfect match wins a quarter back, so any closer and the music would flip back and forth.
  (Changed 2026-12-15. It used to follow the board: intense at 12 users, calm below 6. The team
  wanted the intense music to mean danger, and a crowded board is not always a losing one.)
- The title screen has its own music (Main Menu opening, then the menu loop), at launch and
  **every time the player goes back to it** (Main Menu on the lose or milestone screen; fixed
  2026-12-14, when the run's music kept playing there). It plays at full volume, and the game music
  starts again with the next run.
- Music and sound effects are on separate Music and SFX mixer groups. **M** mutes the music; it
  plays at half volume while paused and on the game over screen.
- **Adding sounds:** select the `Audio` object in `Game.unity` (prefab:
  `Assets/Prefabs/Systems/Audio.prefab`; edit the prefab so the change isn't a scene override)
  and drop files onto it. The drop box sorts files into sounds by file name (`perfect_match_2.wav`
  goes to Perfect Match; music by its name: opening/intro, speedup, intense/fast, main/chill/music); dropping on a sound's row
  adds to that sound. Each sound has a ▶ button to hear it, and picks one of its clips at random.
- Sounds: card pickup, drop on empty space, perfect match, partial match, bad match, user about to
  leave, user left, user arrived, board grew, game over, button click, Cupid's talking sound
  (see Tutorial). A missing clip plays nothing.
- **Every sound has its own pitch** (`Audio` prefab → a sound's row → Pitch; 1 plays the clips as
  they are, lower is deeper and slower). Added 2026-12-15 to tune Cupid's voice by ear; the ▶
  button plays at that pitch.
- **Cupid's talking sound** (`Assets/Audio/FX/Cupid Croak 1–3.wav`) is the sound artist's second
  delivery, changed to suit a frog (2026-12-15; the plain blips sounded too light for him):
  - made mono and brought to one loudness (his second blip was about 6 dB quieter than the others);
  - **deeper:** about 5.5 semitones down, from 250–285 Hz to 180–215 Hz, which also makes them
    longer (70 to 100 ms);
  - **a croak:** the pitch glides up through each blip, the sound pulses 46 times a second, and
    it is slightly overdriven for a raspier throat.
  `AgentScripts/cupid_croak.py` does this (the numbers are at its top), from the levelled blips in
  `Assets/Incoming/SOUNDS/Cupid Talk/v2/ready/` to `…/v2/frog/`, where `preview_frog.wav` plays
  them in the rhythm of his introduction. `AgentScripts/BuildCupidTalk.cs` then brings them into
  the game: imported uncompressed and preloaded, as they are tiny and play many times a second, at
  0.35 volume, which puts them level with the other effects. The sound artist's originals are in
  `Assets/Incoming/SOUNDS/Cupid Talk/v2/`.
- Known Web limitation: a looping clip can click slightly at its loop point in Web builds (Unity
  re-encodes audio to AAC there). If it's audible, the fix is in the audio file, not the code.

## Playtest support

- Every run ends with a line in the console: seed, time, money, perfect, partial and bad matches,
  users churned, peak users and arrivals, to paste into the playtest notes.
- Development builds only: **F1** stats overlay, **+ / −** game speed, **N** spawns a user.

## Risks to watch in playtests

1. **Multi-trait users rarely find a perfect partner.** Identical 2- and 3-trait sets are rare with
   random traits, so they mostly leave by churning. Watch whether that feels unfair; lower the
   multi-trait chances if so.
2. **Partial-match pairs refill each other.** The faster drain at lower patience levels limits
   this; if not enough, raise `midPatienceDrain` / `lowPatienceDrain`, ban repeat pairs, or use
   the fixed-seconds refill.
3. **Bad matches only happen by accident.** A bad match has no upside. The drag outline no longer
   shows the result, so they may happen more often now.
4. **Perfect matches are pointless while reputation is full.** Try a starting reputation of 60–70.
5. **The spawn curve hits a wall around minute 4–5** (2 arrivals per second). Try the rate ramp.
6. **Drag speed caps the population** at roughly 30 users, which turns the late game into a speed
   test.
7. **Portraits may mislead.** Players may match faces instead of traits; traits get a third of the
   card.
