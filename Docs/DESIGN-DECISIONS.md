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
| Art | Artists | Card portraits |
| Audio | Team | Background music, sound effects |

- Both developers use Claude Code. Each step in the plans can be handed to Claude.
- Each developer works on short-lived feature branches off `main` (`a/<topic>`, `b/<topic>`) and
  merges small pull requests at least twice a day. `main` must always open and play.
- **Dev B owns `Game.unity` and every prefab.** Dev A works in code, UXML/USS and the `GameConfig`
  asset, and asks B for scene changes.
- Artists and audio send files; a developer commits them (LFS is already configured).
- The shared interface between the rules and the views is agreed and merged in the first hour,
  before the split. See `Docs/PLAN.md`.

## Platform and tech

- Main target: **WebGL** for itch.io, mouse only. Keep a desktop build working as a backup.
- Unity's 2D URP template (URP **2D Renderer**, `Assets/Settings/Renderer2D.asset`): orthographic
  camera, `SpriteRenderer`s, shapes drawn in code. Sprites use the lit sprite material, so the scene
  keeps one **Global Light 2D** at intensity 1.
- HUD and game-over screen: **UI Toolkit**, English text, scaled for 1920×1080.
- One scene, `Game.unity`, replacing the template's `SampleScene`. The camera is a plain script
  (no Cinemachine).
- Input: the Input System package, reading `Mouse.current` / `Keyboard.current` directly.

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

## Rules: additions and changes to the doc

### Matching (doc 5)

Checked in this order:

1. **Perfect:** both users have exactly the same set of traits.
2. Trait counts differ by 2 or more → **Bad**.
3. Counts differ by 1 → **Partial** if every trait of the smaller set is in the larger one,
   otherwise **Bad**. The extra trait is unrestricted.
4. Counts equal → **Partial** if all traits but one are shared and the two leftover traits share a
   shape or a colour, otherwise **Bad**. (With one trait each, this is "share a shape or colour".)

### Traits

- A random trait is picked evenly from the traits the user does not already have. New users pick
  from all 9.
- Trait colours are **blue, orange and purple**, not red, green and blue. Green, yellow and red are
  reserved for feedback (match preview, patience bar).

### Starting board

- 8 users with 1 trait each, guaranteed to include at least one perfect pair and at least two
  partial pairs.

### Patience (doc 6)

- Every card starts with a **full bar but its own duration**, rolled once at spawn, evenly between
  **24 and 36 seconds** (30 ± 20%). This includes the starting eight, so they don't all expire at
  once.
- A bad match costs **5 seconds** (absolute), so it hurts short-duration users more.

### Pause

- **Space** toggles pause. Pause freezes everything: patience, money, spawns **and** dragging.
- Matching while paused is a config option, **off** by default. (With it on, a player can pause and
  refresh everyone, which removes the time pressure entirely.)

### Settings to flip during playtests (all in `GameConfig`, doc defaults first)

| Setting | Default (doc) | Alternative |
|---|---|---|
| Partial-match refill | Full | Add a fixed number of seconds |
| New trait on partial match | Random | Taken from the partner's traits |
| Repeat matches between the same pair | Allowed | Banned (the pair previews and plays as Bad) |
| Spawn ramp | Interval shrinks 0.5 s every 30 s | Arrival rate rises linearly |
| Starting reputation | 100 | Any value below the maximum |
| Matching while paused | Off | On |
| Adaptive spawn | Off | Gap stretches on a crowded board, shrinks on a sparse one (target 10) |
| Patience drain speed | 1 (real time) | Any multiplier |
| Drain increase per partial/bad match | 0 | e.g. 0.25: each imperfect match drains that card 25% faster, capped at 3× |

## Board and camera (doc 3, 10)

- While dragging, all card separation pauses so targets stay still. On release, resolve the drop
  against the visible target first, then let surviving overlapping cards gently spread apart.
- Drop target: the card under the mouse pointer; otherwise the card the dragged card overlaps most.
  Dropping on empty space just moves the card.
- The board grows by about 25% area once cards cover about 65% of it. The camera eases out over
  about 1.5 seconds and never zooms back in. Growth due during a drag waits for the drop.
- **The player cannot zoom or pan.**
- Zoom-out stops before trait icons drop below 28 px at 1080p. After that the board stops growing
  and new cards go to the least crowded spot.
- New cards appear at a random free spot, away from the mouse pointer.

## Cards (doc 4)

- 3:4 card. **Top two-thirds: portrait** from the artists. Bottom third: 1–3 trait icons and the
  patience bar.
- Portraits: square PNGs, at least 512×512, in `Assets/Art/Portraits/`. A portrait is never shown
  on two cards at once. Generated placeholder silhouettes until the art arrives.
- Patience bar: green above 50%, yellow above 25%, red below. The card flashes when close to
  leaving.

## Audio

- Background music (one loop for now) and sound effects, on separate Music and SFX mixer groups.
  **M** mutes the music.
- Sounds: card pickup, drop on empty space, perfect match, partial match, bad match, user about to
  leave, user left, user arrived, board grew, game over, button click. A missing clip plays
  nothing.
- Music that intensifies with pressure is a later idea, after the first playtest.

## Playtest support

- The game-over screen adds a run breakdown: perfect, partial and bad matches, users churned, peak
  users, users who reached 3 traits.
- Development builds only: **F1** stats overlay, **+ / −** game speed, **N** spawns a user.

## Risks to watch in playtests

1. **Perfect matches only happen between newcomers.** Identical 2- and 3-trait sets almost never
   form with random traits, so complex users can only leave by churning. Try "trait from partner".
2. **3-trait pairs keep each other alive forever.** They partial-match, never change, and refill
   each other. Try "ban repeat pairs" or the fixed-seconds refill.
3. **Bad matches only happen by accident.** The drag preview shows the result, and a bad match has
   no upside.
4. **Perfect matches are pointless while reputation is full.** Try a starting reputation of 60–70.
5. **The spawn curve hits a wall around minute 4–5** (2 arrivals per second). Try the rate ramp.
6. **Drag speed caps the population** at roughly 30 users, which turns the late game into a speed
   test.
7. **Portraits may mislead.** Players may match faces instead of traits; traits get a third of the
   card.
