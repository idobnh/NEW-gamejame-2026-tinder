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
| Tutorial: walk-out customers' patience (full bar) and starting fill, the partial boards' bars, pause before Cupid's freeze, wait before the multi-shape moment, pause between boards | 6 s, 100 %, 50 %, 0 s, 0.8 s, 0.6 s | Any |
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
  Hidden on the title, lose and milestone screens, and while Cupid shows a match, when a tap is for him. A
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
- The run is held (`GameState.IsHeld`, as when Cupid shows a match) by `Milestones` (Core), which
  `GameManager` makes for every run.
- Plays in on unscaled time, about 1.8 s: the screen dims, the card pops up, the Cupids fly in, the
  stars spin in one by one from the left, AWESOME bounces in with a wobble, then the line and the
  buttons. Then the Cupids bob and a twinkle runs along the stars. A click, Space or Esc skips the
  entrance; Enter then plays on. The buttons feel like the lose screen's (`ButtonFeel`). Timings:
  `MilestoneView` on the `MilestonePanel` prefab, nested in the Hud prefab.
- Built by `AgentScripts/BuildMilestoneScreen.cs` (the prefab and its place in the Hud prefab; no
  scene changes).

## Tutorial

**Cupid's ladder** (2026-12-18, reworked twice on 2026-12-19 after a review against every rule and
a blind read of its screenshots, then tuned the same day after the team played it; replaces the
written tutorial of 2026-12-10 to 2026-12-16). No words explain a mechanic. Each rule is a small
board the player acts on, then a **picture equation** under the two cards says why it came out that
way. Five tiny boards, each changing one thing, then the real game. **Cupid writes one line per
moment**, in character (the boss of the dating app: cynical, theatrical, money-mad): the story and
his take on what just happened, never a rule. Every moment waits for the player's press, so the
length is theirs: for a player who matches at once and presses as soon as they may, about 45–55 s
from the introduction to free play (a rough measure, 2026-12-19; it was 49 s before the lines).

- **The equation** (`MatchPictogram`, a child of the Tutorial prefab, drawn on the table above the
  dimmer): under the two cards, a row per trait, built one row at a time (0.5 s each, popping in):
  - the colour row: under each card a **little card** whose portrait window is that card's colour
    (as the colour fills the window behind a portrait), **=** and a green **✓**, or **≠** and a grey
    **✗**. A paint drop was read as "the coloured dot on the card", not "this card's colour";
  - the shape row: each card's shapes in cream, what the two share lit and pulsing, the rest
    greyed. **=** and a green ✓ when the shapes are the very same, **≈** and an **orange ✓** when
    they share some but not all (only cards with several shapes), **≠** and a grey ✗ when they
    share none;
  - a **↓**, then what the match is worth, from the game's own rule (`MatchRules`): **+★** (every ✓
    green), **+$** (any ✓), a red **✗** and beside it a red **broken patience bar** (no ✓: lost
    seconds).
  Every board uses the same equation, so after the first one the player reads only what changed.
- **Ladder boards are dealt side by side in the middle of the table** (`BoardView` → Ladder
  Spacing, 1.6 card widths from middle to middle), so both cards are taken in at once. Each board
  is dealt 0.6 s after the last one's cards have gone (`tutorialNextBoardSeconds`), never on top of
  cards still leaving. **Every ladder customer has a face of their own**: the ladder hands out the
  portrait used longest ago (`PortraitPicker.Take`, least recent), so no one seems to come back
  with other traits (with 11 portraits, the shift then reuses them).
- **Beat 0, Cupid:** the empty, dimmed board and no counters at all (both HUD pills hidden).
  Cupid hops in, in the middle, and writes his welcome. Nothing else: it waits for a press.
- **Each lesson reveals its own counter.** The stars pill is hidden until board 1's moment, the
  money pill until board 2's (`Tutorial.ShowStars`, `ShowMoney`). In that moment, as the equation's
  +★ (or +$) pops in, the frog's own hand (the cursor art, `Art/Tutorial/Cupid Hand.png`) reaches
  from Cupid to the pill's place and touches it; the pill fades in there, lit and swelling, for the
  first time (`TutorialView` → Pointing at the pills). The hand stays until the press and lets go as
  the star or bill flies in. Skipping or turning the tutorial off shows both pills at once; a run
  without the tutorial has them from the start.
- **Beat 1, perfect match.** Two identical cards, no bars, no counters. Reputation starts one
  perfect match below the maximum (95: the last star is three-quarters full). On the match time
  freezes, the cards glide to the right half, the equation builds (= ✓, = ✓, ↓, +★), Cupid hops
  twice and points out the stars pill as above. On the press the +★ flies into it; where it lands,
  a big star grows and fades as six little stars fly out, so a quarter of a star reads as a gain.
- **Beat 2, same colour only.** Two cards with one colour, different shapes; the patience bars show
  for the first time, at half, and don't drain. Equation: = ✓, ≠ ✗, ↓, +$; Cupid hops once and
  points out the money pill. Then the bars act it out in two steps: they **fill back up green**
  (0.6 s) and stay full for 0.7 s, then **drop to orange** with a flash, a thud and a ▼ beside each
  bar (the level a partial match leaves; `TutorialView` → Refill Seconds, Refill Hold Seconds,
  Level Drop Seconds). On the press the +$ flies into the money pill (25$). The pair then chats as
  in the game and logs off quietly.
- **Beat 3, same shape only.** The same with the shape shared instead (≠ ✗, = ✓), so the player
  sees that **either** trait is enough for money.
- **Beat 4, nothing in common.** Full bars; ≠ ✗, ≠ ✗, ↓, red ✗ and a red broken bar. The lost
  seconds (`badMatchPatiencePenaltySeconds`) break off the end of each bar, turn red and drop to lie
  just under the gap they left, and stay there until the moment is over, so both the shorter bar
  and the missing piece show (`TutorialView` → Loss Piece Colour); Cupid droops.
- **Beat 5, walking out, and what "fired" is.** Two customers with full bars, one **red** (on the
  left; the Low level two partial matches leave) and one **green**, with nothing in common (matching
  them only costs patience). The red card wears **▼▼** beside its bar, the same mark (twice) that
  appeared when the partial matches dropped a bar to orange. Their bars drain side by side for the
  first time (6 s when full, `tutorialPatienceSeconds`; full at the start,
  `tutorialWalkOutPatience`): the red one drains 1.5× as fast and walks out after 4 s, while the
  green one still has a third left. A red bar against an orange one was too close a race to read.
  Time freezes on both cards, the ▼▼ still beside the empty bar: a star leaves the stars pill (a
  red burst where it was), falls under the empty card and breaks; Cupid shakes. On the press, as a
  second step, a "what if": the other stars blink out one at a time, the stars pill turns red, the
  board darkens to red and Cupid shakes again while he writes about being fired. The stars come
  back (`TutorialView` → What if the stars run out). The next press starts the run; the green
  customer logs off quietly first.
- **Free play, once: more than one shape.** The first customer who arrives with two or three
  shapes (0.8 s after their card pops in, `tutorialArrivalDelaySeconds`; if they're gone by then,
  the next one) is a lesson of its own, in two steps that each wait for a press. The board goes
  fully black (`TutorialView` → Crowded Dim Alpha, 1; at 0.96 the busy board still showed through)
  and card chats are hidden till it's over. Step 1: the customer beside a see-through twin of
  themselves, the equation building at the ladder's pace: = ✓, = ✓, ↓, +★. Step 2, on the press:
  the twin **loses a shape** (it fades into a copy with one shape fewer) and the shape row and
  outcome build again, as slowly: the missing shape greyed, ≈, an orange ✓, **+$**, and the lit pill
  changes from the stars to the money. The same comparison before and after: a star needs every
  shape; some in common is only money. The next press lets the run go.
- **Free play, once: nearly fired.** The first time the rating falls to 2 stars
  (`TutorialView` → Warn Below), the stars pill flashes red three times, swells and shakes, with the
  about-to-leave sound. Play doesn't stop (`TopBarView` → Danger Colour, Warn Seconds, Warn
  Flashes, Warn Shake, Warn Swell). Only in a run that had the tutorial.
- **Cupid freezes the moment** (0.35 s slow-down, a soft flash, the board dims; `TutorialView` →
  Freeze, Dimmer); the cards glide (0.5 s) to the right half, whole and readable, left to right as
  they were. Cupid slides in on the left (`TutorialView` → Cupid) and acts his reaction out: two
  hops for a star, one for money, a droop for a bad match, a shake for a walk-out. (His emoji speech
  bubble is gone, 2026-12-19: the team didn't like it, and his line and his moves carry it.) The
  HUD pill that isn't involved dims. Nothing on the board moves, dragging and Space are off, and
  the pause button hides.
- **Cupid's line** is written under him letter by letter (30 a second, a short stop after each
  sentence and comma), every letter hopping up into place (`TextReveal`), in TeX Gyre Heros Bold,
  cream with a plum outline and soft shadow (`TeX Gyre Heros Bold SDF Cupid.mat`), auto-sized 26–36
  and broken into even lines. It starts as the equation does, so they build together. The lines
  are fields on the Tutorial prefab (`TutorialView` → Lines), one per moment and step; edit them
  there. They never state a rule (no "same colour", no "drag", no numbers).
- **Moving on:** once the moment is built, Cupid's line written and 0.6 s more have passed
  (`TutorialView` → Continue Delay), a small **"Press anything to continue"** fades in just under
  his line, where the eye ends up after reading him (`continueGap`, 30), its letters hopping in;
  every 1.8 s a small hop runs through its letters again while it waits (the Continue text's
  `TextReveal` → Again and again). Any key, any mouse button or a touch moves on. A press while he
  is still writing shows the rest of his line at once; presses before that count for nothing, and
  the press or drop that set the moment off never does. (Replaced on 2026-12-19 the frog hand that
  tapped the table with a ring; the prompt sat at the bottom of the screen first, but read as
  apart from everything else.) The cards glide back and time eases back up, so frozen exits finish.
  The HUD shows the stars and money from before the match until the outcome lands in its pill.
- **Stuck on a board:** if a pair isn't matched, a see-through copy of one card glides onto the
  other: after 1.5 s on the first board, 6 s on the later ones, then every 3 s (`DragHint` → First
  Idle Seconds, Later Idle Seconds). It stops the moment a card is picked up. No board waits on
  the player without it (the walk-out board needs no move).
- **Sound:** the match's own sound plays again as the outcome pops in, so it comes to mean the
  outcome; the user-left sound plays as the "what if" stars run out. Cupid has no voice (his
  talking blips were dropped on 2026-12-19).
- **Tunables:** the ladder's patience values in `GameConfig` → Tutorial (the walk-out customers'
  patience and starting fill, the partial boards' bars, wait before the multi-shape moment, the
  pause between boards, `cupidDelaySeconds`); the look and timing on the Tutorial prefab:
  `TutorialView` (freeze, dimmer, where the cards go, refill and loss timings, star fall, flight,
  burst, the "what if", the warning's threshold, continue delay and prompt, pointing, Cupid's
  line and its writing speed, the multi-shape dim, the ▼ marks' size) and `MatchPictogram` (sizes,
  colours, row timing). The ghost drag is `DragHint` on the same prefab.
  `AgentScripts/BuildTutorial.cs` builds the prefab's hand, line, prompt, burst and equation and
  leaves the lines' words alone (safe to re-run); `AgentScripts/tutorial_glyphs.py` draws the
  glyphs.
- **Removed, and why:** the old tutorial's rule-explaining lines, the coloured "rating"/"money"
  words and their TMP icon sheet (`Line Icons`): the tutorial teaches with pictures only (no
  reading needed for any rule) and stays short. Cupid's lines came back on 2026-12-19 as story
  only. Also gone that day: his emoji bubble, the tapping hand and its ring, his talking sound, and
  the Pink Ink and Jelly Pop writing styles (Hop was chosen, so `TextReveal` has only it). The separate patience lesson is
  gone too: the bars act it out on boards 2 to 5 instead. The first bad match in normal play is no
  longer a lesson (board 4 is). Ladder cards aren't counted as arrivals, so customers with more
  than one shape start when they would without the tutorial.
- **Replaying it while working on it:** tick **Always Play Tutorial** on the GameManager (every
  run starts with it), use **Replay Tutorial** in the GameManager's ⋮ menu, or press **T** in play
  (Editor and development builds).
- **On and off:** the pause screen has a **Tutorial: On / Off** button, remembered between sessions.
  New players start with it on (`GameManager` → Tutorial By Default). It turns itself off once the
  ladder is done; turning it off mid-tutorial skips the rest, and turning it on takes effect from
  the next run.
- Code: the rules are `Jam.Core.Tutorial` (driven by the `GameManager` beside `GameState`); the
  look is `TutorialView` and `MatchPictogram` on `Assets/Prefabs/Systems/Tutorial.prefab` in
  `Game.unity`. Added to the shared contract: `GameState.IsHeld`, `GameState.UserLoggedOff`,
  `GameManager.Tutorial`, `GameManager.TutorialEnabled` and `Tutorial.OnLadder` (read by
  `BoardView` to deal the ladder's pairs side by side).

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
  leave, user left, user arrived, board grew, game over, button click, board click. A missing clip
  plays nothing.
- **Every sound has its own pitch** (`Audio` prefab → a sound's row → Pitch; 1 plays the clips as
  they are, lower is deeper and slower). The ▶ button plays at that pitch.
- **Cupid's talking sound was dropped** (2026-12-19: it didn't work well enough). Its clips
  (`Cupid Croak 1–3.wav`), its sound, its Voice source on the Audio prefab and the scripts that
  made them (`BuildCupidTalk.cs`, `cupid_croak.py`) are gone; the sound artist's originals are
  still in `Assets/Incoming/SOUNDS/Cupid Talk/`.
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
