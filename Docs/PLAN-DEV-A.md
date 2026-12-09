# Plan: Dev A (rules, game flow, HUD, audio, builds)

Read [`PLAN.md`](PLAN.md) first for ownership, the git workflow and the shared contract. Rules and
values come from [`DESIGN-DECISIONS.md`](DESIGN-DECISIONS.md) and the root design doc.

Your files: `Assets/Scripts/Core/`, `Assets/Tests/EditMode/`, `Assets/Config/GameConfig.asset`,
`Assets/Scripts/View/Game/`, `Assets/Scripts/View/Hud/`, `Assets/Scripts/View/Audio/`,
`Assets/Audio/`, and the prefabs in `Assets/Prefabs/UI/` and `Assets/Prefabs/Systems/`. Build
everything visible as a prefab in the Editor, never from code; anyone may tweak your prefabs by
hand (see `DESIGN-DECISIONS.md`, "Working in the Editor"). Claim a prefab before you open it.
`Game.unity` is Dev B's: announce before placing your prefab instances there.

Each step lists what to build and how to know it's done. Estimates are in working hours.

---

## M0: Setup (h0–1, with Dev B)

### A0. Contract and stub (1 h)

Branch: `a/contract`.

1. Create the assemblies (the Test Framework package is already in the project):
   - `Assets/Scripts/Core/Jam.Core.asmdef`
   - `Assets/Scripts/View/Jam.View.asmdef`, referencing `Jam.Core` and `Unity.InputSystem`
   - `Assets/Tests/EditMode/Jam.Core.Tests.asmdef`: Editor platform only, references `Jam.Core`,
     with the test assemblies option enabled
2. Write every type in the contract in `PLAN.md`, with stub logic that's roughly right:
   - `Start()` spawns 8 users with one random trait each and 30 s patience.
   - `Tick` drains patience, removes users at zero (firing `UserChurned`), adds money.
   - `Preview`: identical traits → Perfect; first traits share shape or colour → Partial;
     otherwise Bad.
   - `TryMatch` applies the obvious effect and fires `Matched`.
3. Write `GameConfig` with all fields from step A2, so the asset can be created now.
4. Write `GameManager` with `Instance`, `State`, `GameStarted` and `Restart()`, ticking the state in
   `Update`. Write `GameAudio.Play` as an empty method.
5. Review the contract with Dev B, then merge.

**Done when:** `main` compiles, Dev B can read `GameManager.Instance.State.Users` and call `TryMatch`,
and the test assembly shows up in the Test Runner.

---

## M1: Real rules (h1–8)

### A1. Traits and trait sets (1 h)

Branch: `a/match-rules` (A1–A3 can share it).

- `Trait.All`: the 9 traits.
- Helpers on a user's trait list: `Contains`, `SetEquals` (ignores order), "traits this user doesn't
  have".
- `TraitRandom`: picks evenly from a list using the state's seeded `System.Random`. Never use
  `UnityEngine.Random` in Core, so a seed reproduces a run.

### A2. `GameConfig` (0.5 h)

`Assets/Scripts/Core/GameConfig.cs`, a ScriptableObject. Create the asset at
`Assets/Config/GameConfig.asset`. Group the fields with `[Header]`, and add a `[Tooltip]` to each.

| Field | Default |
|---|---|
| `startingUsers` | 8 |
| `startingReputation` | 100 |
| `maxReputation` | 100 |
| `revenuePerUserPerSecond` | 1 |
| `patienceMinSeconds` / `patienceMaxSeconds` | 24 / 36 |
| `perfectMatchReputationGain` | 5 |
| `churnReputationLoss` | 10 |
| `badMatchPatiencePenaltySeconds` | 5 |
| `partialRefill` (enum `Full`, `FixedSeconds`) | `Full` |
| `partialRefillSeconds` | 10 |
| `newTraitSource` (enum `Random`, `FromPartner`) | `Random` |
| `banRepeatPairs` | false |
| `startingTraitsPerUser` / `maxTraitsPerUser` | 1 / 3 |
| `spawnRamp` (enum `Interval`, `Rate`) | `Interval` |
| `initialSpawnInterval` | 5 |
| `spawnIntervalReduction` / `spawnIntervalReductionEvery` | 0.5 / 30 |
| `minSpawnInterval` | 0.5 |
| `spawnRateIncreasePerMinute` (Rate mode, arrivals per second) | 0.2 |
| `maxSpawnRate` (Rate mode, arrivals per second) | 2 |
| `allowMatchingWhilePaused` | false |
| `seed` (0 = random each run) | 0 |

Add `OnValidate` checks: minimum ≤ maximum, and `startingReputation` ≤ `maxReputation`.

### A3. Match rules, test first (2 h)

`Assets/Scripts/Core/MatchRules.cs`: a static, pure method
`MatchResult Classify(IReadOnlyList<Trait> a, IReadOnlyList<Trait> b)`.

```
if SetEquals(a, b)                    → Perfect
diff = |a.Count − b.Count|
if diff ≥ 2                           → Bad
if diff == 1                          → Partial if every trait of the smaller set is in the larger, else Bad
// equal counts, n:
shared = count of traits in both
if shared ≠ n − 1                     → Bad
x = the one trait only in a, y = the one trait only in b
→ Partial if x.Shape == y.Shape or x.Color == y.Color, else Bad
```

`GameState.Preview` calls `Classify`. If `banRepeatPairs` is on and the pair has had a partial
match before, it returns Bad instead. Remember pairs as an ordered `(minId, maxId)` key.

Write `Assets/Tests/EditMode/MatchRulesTests.cs` **before** the code. Cover at least these cases:

| Case | Expected |
|---|---|
| blue circle + blue circle | Perfect |
| {blue circle, orange square} + {orange square, blue circle} (different order) | Perfect |
| blue circle + blue square (same colour) | Partial |
| blue circle + orange circle (same shape) | Partial |
| blue circle + orange square | Bad |
| {blue circle} + {blue circle, orange square} | Partial |
| {orange square} + {blue circle, purple triangle} | Bad |
| {blue circle} + {blue circle, orange square, purple triangle} (counts differ by 2) | Bad |
| {blue circle, orange square} + {blue circle, orange triangle} | Partial (same colour) |
| {blue circle, orange square} + {blue circle, purple triangle} | Bad |
| {blue circle, orange square} + {blue square, orange circle} | Bad (nothing shared) |
| 3 traits, two shared, leftovers share a shape | Partial |
| The rule is symmetric: Classify(a, b) == Classify(b, a) for every case above | — |

Also test that with `banRepeatPairs` on, a pair that has had a partial match previews as Bad, and
that `Preview` never changes state.

**Done when:** all tests pass and `Preview` uses `Classify`.

### A4. Users and patience (1 h)

- `User` gets an id from a counter that keeps rising and is never reused, even across restarts.
- The patience duration is rolled evenly between `patienceMinSeconds` and `patienceMaxSeconds` once
  at spawn; the user starts with the bar full.
- `Tick(dt)`: subtract `dt` from every user's `PatienceRemaining`. Users at 0 or below are removed
  from `Users`. For each: `Reputation −= churnReputationLoss`, `Stats.UsersChurned++`, fire
  `UserChurned`.
- After churns, if `Reputation ≤ 0`: clamp it to 0, set `IsOver`, and fire `GameOver` once.

### A5. Match outcomes (1.5 h)

`TryMatch(a, b)` returns null if `!CanInteract`, if `a == b`, or if either user is no longer in
`Users`. Otherwise:

- **Perfect:** remove both. `Reputation = min(max, Reputation + perfectMatchReputationGain)`.
  `Stats.PerfectMatches++`.
- **Partial:** refill both: set them to full when `partialRefill` is `Full`, otherwise add
  `partialRefillSeconds` and clamp to the duration. Add a trait to each user below
  `maxTraitsPerUser`:
  - `Random`: picked evenly from the traits the user doesn't have.
  - `FromPartner`: picked evenly from the partner's traits the user doesn't have. If there are none,
    fall back to `Random`.

  Pick both new traits from the users' traits **before** either is changed. Record the pair for
  `banRepeatPairs`. `Stats.PartialMatches++`. Count each user who reaches the trait cap in
  `UsersReachedMaxTraits` (once per user).
- **Bad:** subtract `badMatchPatiencePenaltySeconds` from both. Don't churn here: let the next
  `Tick` do it, so there's one churn path. `Stats.BadMatches++`.
- Fire `Matched` with the outcome, and return it.

Add tests: a perfect match removes both users and caps reputation; a partial match refills both and
adds a trait to each user below the cap (none for capped users, never a duplicate); a bad match
subtracts 5 seconds; `FromPartner` picks from the partner's traits.

### A6. Economy, spawner and the starting board (1.5 h)

- **Money:** `Money += Users.Count × revenuePerUserPerSecond × dt` on each tick.
  `IncomePerSecond = Users.Count × revenuePerUserPerSecond`. Keep `Money` as a `double`.
- **Elapsed time** and `Stats.PeakUsers` are updated on each tick.
- **Spawner:** a countdown timer. Spawn when it reaches 0, then reset it to the current interval:
  - `Interval` mode: `interval = max(minSpawnInterval, initialSpawnInterval −
    spawnIntervalReduction × floor(Elapsed / spawnIntervalReductionEvery))`.
  - `Rate` mode: `rate = min(maxSpawnRate, 1/initialSpawnInterval + spawnRateIncreasePerMinute ×
    Elapsed / 60)`, and `interval = 1 / rate`.

  Put the interval formula in a pure static method and test both modes at 0 s, 30 s, 270 s and
  600 s.
- **Starting board** (`Start()`): generate `startingUsers` users with 1 trait each. Choose one trait
  for two of them, so there's a perfect pair, and roll the rest. Then count pairs that classify as
  Partial; if there are fewer than 2, roll the random ones again (up to 100 tries). Fire
  `UserSpawned` for each. Test it with 50 seeds.
- `DebugSpawn()` spawns one user immediately.

### M1 check with Dev B

Merge, then play on `main` with Dev B's board. Every match type must behave as specified.

---

## M2: Full loop (h8–15)

### A7. GameManager: loop, pause, restart, high score (2 h)

Branch: `a/game-flow`.

- `Awake`: set `Instance`. Load `GameConfig` from a serialized field; Dev B assigns the asset in
  the scene.
- `StartNewGame()`: create `new GameState(config, seed)`, where seed 0 means use the time. Fire
  `GameStarted(state)` **before** `state.Start()`, so the board is subscribed when the starting users
  spawn.
- `Update`: `State.Tick(Time.deltaTime × debugSpeed)`.
- **Space** toggles `SetPaused`. Ignore it after game over.
- On `GameOver`: if `Money` beats `PlayerPrefs` `"HighScore"`, save it and call
  `PlayerPrefs.Save()`; WebGL needs the explicit save to keep it. Show the game-over screen.
- `Restart()`: start a new game. Nothing else needs to reset, because every view rebuilds on
  `GameStarted`.

**Done when:** you can pause, lose, see the game-over screen, restart, and the high score survives
quitting.

### A8. HUD, pause overlay, game-over screen (3 h)

Branch: `a/hud`. Files: `Assets/Prefabs/UI/Hud.prefab` and its nested `TopBar`, `PauseOverlay`,
`GameOverPanel` and `DebugOverlay` prefabs, `Assets/Scripts/View/Hud/HudView.cs`.

- **Canvas:** a uGUI Canvas, Screen Space - Overlay, with a Canvas Scaler set to Scale With Screen
  Size, reference resolution 1920×1080, match 0.5. The HUD stays the same size whatever the board
  zoom. Use TextMeshPro for all text. The scene needs an `EventSystem` using the Input System UI
  Input Module, for the Restart button.
- **Built by hand in Prefab Mode:** lay out every panel, label, bar and button in the Editor.
  `HudView` holds `[SerializeField]` references to the labels, the reputation fill `Image`, the
  panels and the Restart `Button`. It only sets text, fill amount, colours and `SetActive`; it
  never positions anything.
- **Top bar:** total money (`$12,345`), income per second (`+$14/s`), a reputation bar (0–max, shows
  the number), active users, elapsed time (`m:ss`).
- **Reputation bar feedback:** pulse green when it goes up and red when it goes down. Compare with
  the previous frame's value; you don't need an event for this.
- **Pause overlay:** a dark translucent layer and a "PAUSED: Space to resume" label. It must not
  block the top bar.
- **Game-over panel:** total money, personal best (with "New best!" when beaten), survival time, the
  run breakdown (perfect / partial / bad / churned / peak users / reached 3 traits), and a Restart
  button that calls `GameManager.Restart()` and plays `ButtonClick`.
- `HudView` rebinds on `GameStarted`. Update the labels each frame from the state; it's cheap at
  this size.
- Place one `Hud.prefab` instance in `Game.unity` (announce it first: the scene is Dev B's). Don't
  create the HUD from `GameManager`. `HudView` finds the manager through `GameManager.Instance` or a
  serialized reference.
- Expose the pulse colours and duration as serialized fields, so they can be tuned in the
  Inspector.

**Done when:** every value matches the state while playing, the HUD is readable at 1280×720 and
2560×1440, and Restart works.

### M2 check: first internal playtest

Play three full runs together. Write down how long each run lasted, the peak number of users and
anything confusing.

---

## M3: Audio, playtest tools, first build (h15–22)

### A9. Audio (2.5 h)

Branch: `a/audio`.

- `Assets/Audio/Mixer.mixer` with `Music` and `SFX` groups. Expose a volume parameter for each.
- `AudioManager`: an `Assets/Prefabs/Systems/Audio.prefab` instance in `Game.unity`, kept across
  restarts. It holds the clips itself: one entry per `SoundEvent`, each with a clip list (pick one
  at random), volume and pitch variation, plus a list of music tracks. A music source on the Music
  mixer group, plus a pool of 8 SFX sources on the SFX group, are children of the prefab. (Done
  later than A9: the clips first lived in a `SoundLibrary` asset and the manager was built from
  code; moved so files can be dropped onto the Audio object.)
- `GameAudio.Play(sound)` forwards to the manager. Missing clips are silently skipped.
- Subscribe to state events on each `GameStarted`:

  | Event | Sound |
  |---|---|
  | `Matched` | `PerfectMatch`, `PartialMatch` or `BadMatch`, by result |
  | `UserChurned` | `UserLeft` |
  | `UserSpawned` (not during `Start()`) | `UserArrived` |
  | `GameOver` | `GameOver` |

  Limit `UserArrived` to once every 0.3 s; late-game spawns come every half-second.
- **M** toggles music mute. Pause ducks the music by about 6 dB.
- **WebGL:** browsers block audio until the first click or key press. Start the music on the first
  input, not in `Awake`.

### A10. Playtest tools (1.5 h)

- Debug keys, only when `Debug.isDebugBuild` or in the Editor:
  - **F1:** a stats overlay (the `DebugOverlay` prefab inside the HUD canvas) with users by trait
    count (1/2/3), spawn interval,
    the stats so far, and the seed.
  - **+ / −:** game speed ×0.5 / ×1 / ×2 / ×4.
  - **N:** `DebugSpawn()`.
- Log one line per run on game over: seed, duration, money and the full breakdown. Testers can then
  paste it into the shared notes.

### A11. Builds (2 h)

- Build Settings: `Game.unity` only.
- **WebGL:** compression Brotli with a decompression fallback, the default template, 1920×1080 canvas
  scaled to the browser window. Check that there are no errors in the browser console.
- Upload to itch.io as a private (draft) page. Share the link with Dev B and the testers.
- Make a desktop build for your OS as the backup.

**M3 check:** playtest the WebGL build with at least two people from outside the team.

---

## M4: Tune (h22–28)

### A12. Balance passes (ongoing)

- Change only `GameConfig` values. Write down each change and its reason in a "Balance log" section
  at the end of this file.
- Test the design-decision risks one at a time, playing at least three runs per setting:

  | Run | Change | Question it answers |
  |---|---|---|
  | 1 | Defaults | Baseline |
  | 2 | `spawnRamp = Rate` | Does the middle game get longer? |
  | 3 | `startingReputation = 65` | Do early perfect matches become a real choice? |
  | 4 | `newTraitSource = FromPartner` | Do complex users become matchable? Can players plan? |
  | 5 | `banRepeatPairs = true` | Does the 3-trait-pair loop go away, or does the game get too hard? |
  | 6 | `partialRefill = FixedSeconds` | Same question, with a gentler change |

- Write the answers to doc section 17's questions in `Docs/PLAYTEST-NOTES.md`.

## M5: Freeze (h28–30)

- From h28: bug fixes only. Run the tests, make the final WebGL and desktop builds, update the
  itch.io page (description, controls: drag, Space, M), and make it public when the team agrees.

## Balance log

| When | Change | Why | Result |
|---|---|---|---|
