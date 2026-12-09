# Plan: Dev B (board, cards, drag and drop, camera, effects, art)

Read [`PLAN.md`](PLAN.md) first for ownership, the git workflow and the shared contract. Rules and
values come from [`DESIGN-DECISIONS.md`](DESIGN-DECISIONS.md) and the root design doc.

Your files: `Assets/Scenes/`, `Assets/Prefabs/`, `Assets/Scripts/View/Cards/`,
`Assets/Scripts/View/Board/`, `Assets/Scripts/View/Effects/`, `Assets/Art/`,
`Assets/Config/BoardConfig.asset`, `Game.unity`, and the card, board and effect prefabs. Build
everything visible as a prefab in the Editor, never from code; anyone may tweak your prefabs by
hand, and anyone may make a small scene change after announcing it (see `DESIGN-DECISIONS.md`,
"Working in the Editor"). Claim a prefab before you open it.

You only read `GameState` and call `Preview`, `TryMatch` and `GameAudio.Play`. You never change
rules. If the rules seem wrong, tell Dev A.

Each step lists what to build and how to know it's done. Estimates are in working hours.

---

## M0: Setup (h0–1, with Dev A)

### B0. Project cleanup and scene (1 h)

Branch: `b/setup`.

1. Rename the template's `Assets/Scenes/SampleScene.unity` to `Game.unity` (keep its `.meta` file
   with it). Leave the template's files in `Assets/Settings/` alone: the 2D Renderer and the scene
   templates live there.
2. Create these folders: `Assets/Scenes`, `Assets/Prefabs`, `Assets/Config`, `Assets/Art/Portraits`,
   `Assets/Art/Generated`, and `Assets/Scripts/View/{Cards,Board,Effects}`.
3. Set up `Game.unity` to contain:
   - **Main Camera:** orthographic, solid-colour background (a calm dark tone), at position
     (0, 0, −10).
   - **Global Light 2D** at intensity 1, white (the template scene already has one). Without it,
     lit sprites render black.
   - An empty **GameManager** object. Add Dev A's `GameManager` component once the contract merges,
     and assign `GameConfig.asset`.
   - A **Board** object for your board scripts, with a child background `SpriteRenderer` sized to
     `boardStartSize`, so the play area is visible and editable in the Scene view.
   - Prefab instances for the HUD and audio once Dev A has built them.
4. Set `Game.unity` as the only scene in Build Settings.
5. Check that the URP asset in use (`Assets/Settings/UniversalRP.asset`, with `Renderer2D`) is
   assigned for every quality level, including WebGL.

**Done when:** `main` opens straight into `Game.unity` and it plays without errors.

---

## M1: Cards on the board (h1–8)

Build against Dev A's stub. It behaves roughly right, so you never need to wait.

### B1. `BoardConfig` and generated shapes (1 h)

Branch: `b/cards`.

- `BoardConfig` ScriptableObject at `Assets/Config/BoardConfig.asset`:

  | Field | Default |
  |---|---|
  | `traitColors[3]` | blue `#3B82F6`, orange `#F59E0B`, light purple `#C4B5FD` (was `#8B5CF6`, which merged with the blue for red-green colour blindness; see B11) |
  | `cardSize` (world units, 3:4) | 1.5 × 2 |
  | `previewColors` (perfect / partial / bad) | teal `#2DD4BF` / yellow `#FACC15` / red `#EF4444` (pure green and yellow merged for red-green colour blindness) |
  | `patienceYellowBelow` / `patienceRedBelow` | 0.5 / 0.25 |
  | `warningFlashBelow` | 0.2 |
  | `separationPadding` / `separationSpeed` | 0.1 / 6 |
  | `boardStartSize` (world units) | fits 8 cards comfortably at 16:9 |
  | `boardGrowAtOccupancy` / `boardGrowAreaFactor` | 0.65 / 1.25 |
  | `boardShrinkAtOccupancy` / `boardShrinkDelaySeconds` | 0.3 / 4 s (added later: the board shrinks back when sparse) |
  | `cameraEaseSeconds` | 1.5 |
  | `minTraitIconPixels` (at 1080p reference height) | 28 |

- Shape sprites: an Editor menu item **Jam → Generate Shape Sprites** draws 128×128 white PNGs for
  the circle, square, triangle and a rounded rectangle into `Assets/Art/Generated/`, with
  anti-aliased edges computed from the distance to the shape's edge. Commit the PNGs. Tint them
  with `SpriteRenderer.color`. `BoardConfig` holds a sprite field per `Shape`; nothing draws
  textures at runtime. An artist can replace a PNG to restyle every card.

### B2. Card prefab and `CardView` (2.5 h)

`Assets/Prefabs/Card.prefab`, `Assets/Scripts/View/Cards/CardView.cs`.

Layout of the 3:4 card (`cardSize` 1.5 × 2):

```
┌───────────────┐
│               │
│   portrait    │  top 2/3: portrait, clipped by a SpriteMask
│               │
├───────────────┤
│  ●   ■   ▲    │  bottom 1/3: 1–3 trait icons, centred, as large as fit
│▓▓▓▓▓▓▓░░░░░░░ │  patience bar: a thin strip along the bottom edge
└───────────────┘
```

- **Children:** background (rounded rectangle), portrait plus `SpriteMask`, up to 3 trait icons,
  patience bar background and fill, and a target outline (hidden by default). Add a `BoxCollider2D`
  the size of the card for picking. Build and lay these out by hand in Prefab Mode.
- **Layout numbers are serialized fields on `CardView`**, not literals: trait icon spacing and
  sizes for 1 and for 2–3 traits, and the portrait frame. Anyone can tune the card in the Inspector
  without touching code.
- `Bind(User user)` stores the user. `Update` reads from it:
  - **Trait icons:** rebuilt only when `user.Traits.Count` changes. With 1 trait, centre it and make
    it large; with 2 or 3, place them evenly in a row.
  - **Patience bar:** fill width is `Patience01`, coloured green, yellow or red using the
    `BoardConfig` thresholds.
- **Sorting:** each card gets its own sorting order; the card picked up most recently goes on top.
  Make the order relative inside the card, using a `SortingGroup` on the card root.
- Keep cards in a `Dictionary<int, CardView>` keyed by user id inside `BoardView`.

### B3. `BoardView`: spawn and remove cards (1 h)

`Assets/Scripts/View/Board/BoardView.cs`, on the Board object.

- On `GameManager.GameStarted(state)`: destroy all cards, subscribe to `UserSpawned`, `Matched` and
  `UserChurned` on the new state, and unsubscribe from the old one.
- `UserSpawned`: create a card. Position it at a temporary random spot for now; step B6 replaces
  this.
- `Matched`, `UserChurned`: remove the card or cards from the dictionary straight away (so they
  can't be dragged), then destroy them. Effects come in step B8.

### B4. Drag and drop with preview (2 h)

`Assets/Scripts/View/Board/CardDragger.cs`.

- Read the mouse through the Input System (`Mouse.current`). Convert screen to world coordinates with
  the main camera.
- **Press:** if `state.CanInteract`, find the topmost card under the pointer
  (`Physics2D.OverlapPointAll` plus the highest sorting order). Remember the offset between the
  pointer and the card's centre. Bring the card to the top, scale it to 1.05, and play
  `GameAudio.Play(SoundEvent.CardPickup)`.
- **Drag:** the card follows the pointer, plus the offset, clamped inside the board. Find the
  target: the card under the pointer (other than this one), or else the card with the biggest
  overlap with this card's rectangle. Show the target's outline in the preview colour for
  `state.Preview(dragged, target)`.
- **Release:** if there's a target, call `state.TryMatch(dragged, target)`. If there's no target,
  just place the card and play `CardDropEmpty`.
- **Pause or game over while dragging:** if `CanInteract` becomes false, drop the card where it is,
  with no match.
- Expose `IsDragging` and `DraggedCard` for the push-apart and board-growth code.

**Done when:** you can make perfect, partial and bad matches with the right preview colour, and the
dragged card never goes under another card.

### B5. Push-apart (1.5 h)

`Assets/Scripts/View/Board/CardSeparation.cs`.

- Skip separation for the whole board while a card is being dragged. Resolve the drop before
  resuming separation so the highlighted target stays under the pointer.
- While idle, for each pair of cards whose rectangles (plus
  `separationPadding`) overlap: move both apart along the line between their centres, in proportion
  to the overlap, at most `separationSpeed × dt`. If their centres coincide, use a random direction.
- Then clamp every card inside the board rectangle.
- Checking every pair is fine: there are at most about 100 cards.
- **After a partial match** (`Matched` with Partial): give the two cards an immediate push apart, so
  both end up clear and grabbable within about 0.3 s.

**Done when:** dropping a card on a pile spreads it out smoothly with no jitter, and no card is ever
fully hidden.

### M1 check with Dev A

Merge, then play on `main` with the real rules. Every match type must behave as specified.

---

## M2: The board grows (h8–15)

### B6. Spawn placement (1 h)

Branch: `b/board-growth`.

- For each new card, try 30 random points inside the board. Score each one: distance to the nearest
  card, minus a penalty for being close to the mouse pointer. Choose the best.
- If even the best point overlaps a card (the board is full and can't grow), place the card there
  anyway; push-apart and clamping will spread the pile.
- Starting users: same rule, so the eight spread out at the start.

### B7. Board growth and camera (2.5 h)

`Assets/Scripts/View/Board/BoardBounds.cs`, `Assets/Scripts/View/Board/BoardCamera.cs`.

- The board is a rectangle centred on the origin, with the reference screen's 16:9 aspect.
- **Occupancy:** number of cards × card area ÷ board area. Check it every frame.
- **Growth:** if occupancy is above `boardGrowAtOccupancy`, you're not dragging, and the board can
  still grow: multiply the board's width and height by √`boardGrowAreaFactor`. Play `BoardGrew`.
  If growth is due mid-drag, it happens on the drop.
- **Camera:** the orthographic size eases (smoothstep over `cameraEaseSeconds`) to fit the board plus
  a margin. Leave room at the top for the HUD bar, about 8% of the screen height. It never zooms
  back in, even if the board empties.
- **Maximum size:** compute the zoom limit from the **1080p reference height**, not the real window,
  so gameplay doesn't change with window size. Pixels per world unit at 1080p is `1080 / (2 ×
  orthoSize)`, and an icon's on-screen size is the icon's world size × pixels per unit. Stop growing
  when the next step would put an icon below `minTraitIconPixels`.
- No player zoom or pan.
- If the real window isn't 16:9, fit the board inside it (letterbox, don't crop).

**Done when:** with the F1/N debug spawns from Dev A, or a temporary key of your own, the board
grows in smooth steps, stops at the limit, and trait icons stay readable at the limit on a 1080p
screen.

### B8. Patience warning (1 h)

- Below `warningFlashBelow`, the card's frame pulses red, at about 2 Hz, getting faster as it nears
  zero.
- The first time a user crosses the threshold, call `GameAudio.Play(SoundEvent.UserAboutToLeave)`.
  Remember that it fired, and reset that when the user is refilled above the threshold.

### M2 check: first internal playtest with Dev A

Play three full runs together. Check how readable the late game is, and whether the board growth
feels smooth.

---

## M3: Feel and art (h15–22)

### B9. Match and churn effects (3 h)

Branch: `b/effects`. Write a small tween helper (an Update-driven list of animations, with easing
functions) instead of adding a package. The heart and the floating "+5" / "−10" text are prefabs in
`Assets/Prefabs/Effects/` (TextMeshPro for the text), and every duration, scale and colour below is
a serialized field, so effects can be tuned by hand.

**Dying cards:** when a user is removed, move its card into a "leaving" state. It can't be dragged,
it's ignored by push-apart and targeting, and it's destroyed when its animation ends.

| Event | Effect |
|---|---|
| Perfect | Both cards slide toward their midpoint, a heart sprite pops up and floats away, and both cards shrink and fade (about 0.5 s). Also show a small green "+5" floating toward the top of the screen. |
| Partial | Both cards bounce (scale 1 → 1.12 → 1, about 0.25 s). The patience bar refills over about 0.3 s rather than jumping. The new trait icon pops in (scale 0 → 1.2 → 1). Then the push apart from step B5. |
| Bad | Both cards shake sideways (about 0.25 s, a few cycles). The patience bar visibly drops, with a quick red flash on the lost part. |
| Churn | The card turns grey, then shrinks and fades (about 0.4 s). Show a red "−10" floating toward the top. |

The reputation bar's own pulse belongs to Dev A's HUD.

### B10. Portraits (2 h)

- **Import:** an `AssetPostprocessor` (in an Editor folder) that imports everything in
  `Assets/Art/Portraits/` as Sprite (single), with max size 512 and compression on. Artists'
  files then need no manual setup.
- `PortraitLibrary`: a list of sprites, filled by an Editor menu item **Jam → Refresh Portraits**
  that collects every sprite in the folder into `Assets/Config/PortraitLibrary.asset`.
- **Assignment:** a random portrait that no card on the board currently uses. If every portrait is
  in use, pick the one used least recently. A user keeps its portrait for life; store it in the
  view, keyed by user id.
- **Placeholders:** while the library is empty, use simple head-and-shoulders silhouettes on
  varied muted backgrounds, generated once as PNGs into `Assets/Art/Generated/` by an Editor menu
  item, not at runtime. Avoid the trait colours, so the portraits never look like a
  trait.
- **Portraits must not compete with the traits:** keep portraits slightly desaturated or darkened
  if playtests show players reading faces instead of traits.

**M3 check:** playtest the WebGL build with outsiders.

---

## M4: Tune (h22–28)

### B11. Readability and feel pass

- At the maximum board size on a 1080p screen, every trait icon is still identifiable within half a
  second. If not, raise `minTraitIconPixels` or shrink the portrait area.
- Check the trait colours against the feedback colours with a colour-blindness simulator (for
  example, the Rendering Debugger or a screenshot through an online simulator).
- Tune the effect timings so a late game with 2 arrivals per second doesn't turn into a mess of
  animations.
- Drop in the final art as it arrives, then run **Jam → Refresh Portraits** and commit.

## M5: Freeze (h28–30)

- From h28: bug fixes only. Play the final WebGL build that Dev A uploads, start to finish, and
  report anything broken.
