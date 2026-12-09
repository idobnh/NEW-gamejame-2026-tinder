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

- Main target: **WebGL** for itch.io, mouse only. Keep a desktop build working as a backup.
- Unity's 2D URP template (URP **2D Renderer**, `Assets/Settings/Renderer2D.asset`): orthographic
  camera and `SpriteRenderer`s using sprite assets from `Assets/Art/`. Sprites use the lit sprite
  material, so the scene keeps one **Global Light 2D** at intensity 1.
- HUD, pause overlay, game-over screen and debug overlay: **uGUI Canvas** with **TextMeshPro**
  (both come with the `com.unity.ugui` package), English text. Canvas Scaler set to Scale With
  Screen Size, 1920×1080 reference, match 0.5. (Replaces the earlier UI Toolkit choice, so the UI
  can be laid out and tweaked by hand in the Scene view.)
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
2. Counts differ (by any amount) → **Partial** if the two share at least one identical trait (same
   shape and colour), otherwise **Bad**.
3. Counts equal → **Partial** if all traits but one are shared and the two leftover traits share a
   shape or a colour, otherwise **Bad**. (With one trait each, this is "share a shape or colour".)

Changed on 2026-12-09: counts 2 or more apart used to be Bad, and counts 1 apart needed the smaller
set inside the larger, so cards with different trait counts could rarely interact.

**A partial match** refills both users and **they keep their traits**. Each partial match makes
that user's patience drain 25% faster (`drainIncreasePerPartialMatch`, capped at 3×), which their
patience bar's colour shows. Changed on 2026-12-09: a partial match used to add a trait to each
user.

### Traits

- Users keep the traits they arrive with. Traits are picked evenly from all 9, without repeats.
- The starting board and early arrivals have 1 trait. Once 16 users have arrived in the run
  (`multiTraitAfterArrivals`, the starting board counts), each arrival has a 30% chance of 2 traits
  and a 10% chance of 3 (`twoTraitChance`, `threeTraitChance`).
- Trait colours are **blue, orange and purple**, not red, green and blue. Green and red are
  reserved for the patience bar.
- The purple is a light purple, so the colours stay apart for colour-blind players. In a
  protanopia and deuteranopia simulation, a saturated purple next to the blue was
  indistinguishable. Check any new colour the same way (B11 in `PLAN-DEV-B.md`).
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

- **Space** toggles pause. Pause freezes everything: patience, money, spawns **and** dragging.
- Matching while paused is a config option, **off** by default. (With it on, a player can pause and
  refresh everyone, which removes the time pressure entirely.)

### Settings to flip during playtests (all in `GameConfig`, doc defaults first)

| Setting | Default (doc) | Alternative |
|---|---|---|
| Partial-match refill | Full | Add a fixed number of seconds |
| Repeat matches between the same pair | Allowed | Banned (the pair previews and plays as Bad) |
| Spawn ramp | Interval shrinks 0.5 s every 30 s | Arrival rate rises linearly |
| Starting reputation | 100 | Any value below the maximum |
| Matching while paused | Off | On |
| Adaptive spawn | Off | Gap stretches on a crowded board, shrinks on a sparse one (target 10) |
| Patience drain speed | 1 (real time) | Any multiplier |
| Drain increase per partial match | 0.25: each partial match drains that card 25% faster, capped at 3× | 0 turns it off |
| Multi-trait arrivals | After 16 arrivals: 30% two traits, 10% three | Any threshold and chances |

## Board and camera (doc 3, 10)

- While dragging, all card separation pauses so targets stay still. On release, resolve the drop
  against the visible target first, then let surviving overlapping cards gently spread apart.
- Drop target: the card under the mouse pointer; otherwise the card the dragged card overlaps most.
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
- Zoom-out stops before trait icons drop below 28 px at 1080p. After that the board stops growing
  and new cards go to the least crowded spot.
- New cards appear at a random free spot, away from the mouse pointer.

## Cards (doc 4)

- 3:4 card. **Top two-thirds: portrait** from the artists. Bottom third: 1–3 trait icons and the
  patience bar.
- Portraits: square PNGs, at least 512×512, in `Assets/Art/Portraits/`. A portrait is never shown
  on two cards at once. Generated placeholder silhouettes until the art arrives.
- Patience bar: its colour shows how worn out the user is, not how much time is left. Green with no
  partial matches, orange after 1, red after 2 or more (each makes their patience drain faster).
  The colour stays the same as the bar drains.
- A card about to leave (below 20% patience) tilts gently back and forth, faster as it runs out. No
  colour: the red pulsing frame it used to have gave too much away.

## Audio

- Background music (a playlist: tracks play in turn and the list repeats; one track loops) and
  sound effects, on separate Music and SFX mixer groups. **M** mutes the music; it plays at half
  volume while paused and on the game over screen.
- **Adding sounds:** select the `Audio` object in `Game.unity` (prefab:
  `Assets/Prefabs/Systems/Audio.prefab`; edit the prefab so the change isn't a scene override)
  and drop files onto it. The drop box sorts files into sounds by file name (`perfect_match_2.wav`
  goes to Perfect Match; a name with "music" goes to the music tracks); dropping on a sound's row
  adds to that sound. Each sound has a ▶ button to hear it, and picks one of its clips at random.
- Sounds: card pickup, drop on empty space, perfect match, partial match, bad match, user about to
  leave, user left, user arrived, board grew, game over, button click. A missing clip plays
  nothing.
- Music that intensifies with pressure is a later idea, after the first playtest.

## Playtest support

- The game-over screen adds a run breakdown: perfect, partial and bad matches, users churned, peak
  users.
- Development builds only: **F1** stats overlay, **+ / −** game speed, **N** spawns a user.

## Risks to watch in playtests

1. **Multi-trait users rarely find a perfect partner.** Identical 2- and 3-trait sets are rare with
   random traits, so they mostly leave by churning. Watch whether that feels unfair; lower the
   multi-trait chances if so.
2. **Partial-match pairs refill each other.** The faster drain after each partial match limits
   this; if not enough, raise `drainIncreasePerPartialMatch`, ban repeat pairs, or use the
   fixed-seconds refill.
3. **Bad matches only happen by accident.** A bad match has no upside. The drag outline no longer
   shows the result, so they may happen more often now.
4. **Perfect matches are pointless while reputation is full.** Try a starting reputation of 60–70.
5. **The spawn curve hits a wall around minute 4–5** (2 arrivals per second). Try the rate ramp.
6. **Drag speed caps the population** at roughly 30 users, which turns the late game into a speed
   test.
7. **Portraits may mislead.** Players may match faces instead of traits; traits get a third of the
   card.
