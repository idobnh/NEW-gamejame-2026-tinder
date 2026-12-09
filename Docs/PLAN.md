# Team Plan

The shared plan for both developers. Read this first, then your own plan:
[`PLAN-DEV-A.md`](PLAN-DEV-A.md) (rules, game flow, HUD, audio, builds) or
[`PLAN-DEV-B.md`](PLAN-DEV-B.md) (board, cards, drag and drop, camera, effects, art).
What we decided and why is in [`DESIGN-DECISIONS.md`](DESIGN-DECISIONS.md).

## Who owns what

| Area | Owner | Folder / files |
|---|---|---|
| Rules: state, traits, matching, patience, reputation, economy, spawner | A | `Assets/Scripts/Core/` |
| Match rule tests | A | `Assets/Tests/EditMode/` |
| `GameConfig` (all balance values) | A | `Assets/Config/GameConfig.asset` |
| `GameManager`: game loop, pause, game over, restart, high score, debug keys | A | `Assets/Scripts/View/Game/` |
| HUD, pause overlay, game-over screen, debug overlay | A | `Assets/Prefabs/UI/`, `Assets/Scripts/View/Hud/` |
| `GameManager` and audio prefabs | A | `Assets/Prefabs/Systems/` |
| Audio manager, mixer, sound library | A | `Assets/Scripts/View/Audio/`, `Assets/Audio/` |
| WebGL and desktop builds, itch.io upload | A | build settings only |
| `Game.unity` | B (anyone, after announcing) | `Assets/Scenes/` |
| Card, board and effect prefabs | B | `Assets/Prefabs/Board/`, `Assets/Prefabs/Effects/`, `Assets/Prefabs/Card.prefab` |
| Card view, trait icons, patience bar | B | `Assets/Scripts/View/Cards/` |
| Drag and drop, drop target, preview colour | B | `Assets/Scripts/View/Board/` |
| Push-apart, spawn placement, board growth, camera | B | `Assets/Scripts/View/Board/` |
| Match and churn effects, near-leave flashing | B | `Assets/Scripts/View/Effects/` |
| Portraits: import, placeholders, assignment | B | `Assets/Art/` |
| `BoardConfig` (visual tuning) | B | `Assets/Config/BoardConfig.asset` |
| The shared contract (below) | **both** | change only after agreeing |

**Scripts and config assets:** never edit one the other person owns. If you need a change in their
area, ask, or open a pull request and let them review it.

**Prefabs and the scene:** anyone on the team, artists included, may tweak them by hand in the
Editor (positions, sizes, sprites, colours, fonts, timings exposed in the Inspector). The owner
reviews the pull request. Changing what a prefab is wired to, or adding scripts to it, goes through
the owner. Always claim the file in the team chat first: `.unity`, `.prefab` and `.asset` files
don't merge well. The full rules are in `DESIGN-DECISIONS.md`, "Working in the Editor".

## Git workflow

- Branch from `main`: `a/<topic>` or `b/<topic>`. Keep branches short: aim for a few hours.
- Merge into `main` through a pull request at least twice a day. Pull `main` into your branch before
  you open the pull request.
- **`main` must always open in Unity, compile, and play.** Run the game once before merging.
- Dev A: run the Edit Mode tests before every merge that touches `Assets/Scripts/Core/`.
- Optional before merging: `/deslop` and `/thermo-nuclear-code-quality-review`, which compare your
  branch with `main`.
- Commit the `.meta` file with every new asset or script.

## The shared contract

Merged into `main` in the first hour, before the split (milestone M0). Dev A writes it with a stub
implementation that already behaves roughly right, so Dev B can build the board against real calls
from minute one. Dev A then replaces the stub logic without changing these signatures.

Assemblies: `Assets/Scripts/Core/Jam.Core.asmdef` (rules) and
`Assets/Scripts/View/Jam.View.asmdef` (everything else, references `Jam.Core`).

### `Jam.Core` (Dev A)

```csharp
namespace Jam.Core
{
    public enum Shape { Circle, Square, Triangle }

    // Displayed as blue / orange / purple; the actual colours are in BoardConfig.
    public enum TraitColor { First, Second, Third }

    public readonly struct Trait : IEquatable<Trait>
    {
        public readonly Shape Shape;
        public readonly TraitColor Color;
        // constructor, Equals, GetHashCode, ToString
    }

    public enum MatchResult { Perfect, Partial, Bad }

    public sealed class User
    {
        public int Id { get; }
        public IReadOnlyList<Trait> Traits { get; }
        public float PatienceDuration { get; }    // seconds, rolled once at spawn
        public float PatienceRemaining { get; }   // seconds
        public float Patience01 { get; }          // PatienceRemaining / PatienceDuration
    }

    public readonly struct MatchOutcome
    {
        public readonly User A;
        public readonly User B;
        public readonly MatchResult Result;
        public readonly Trait? TraitAddedToA;     // Partial only; null if A was at the cap
        public readonly Trait? TraitAddedToB;
    }

    public sealed class RunStats
    {
        public int PerfectMatches, PartialMatches, BadMatches, UsersChurned, PeakUsers, UsersReachedMaxTraits;
    }

    public sealed class GameState
    {
        public GameState(GameConfig config, int seed);

        public IReadOnlyList<User> Users { get; }
        public double Money { get; }
        public float IncomePerSecond { get; }
        public float Reputation { get; }
        public float MaxReputation { get; }
        public float Elapsed { get; }             // seconds of unpaused play
        public bool IsPaused { get; }
        public bool IsOver { get; }
        public bool CanInteract { get; }          // false when over, or paused without the option
        public RunStats Stats { get; }

        public event Action<User> UserSpawned;    // also fired for the starting users, from Start()
        public event Action<MatchOutcome> Matched;
        public event Action<User> UserChurned;    // fired after the user is removed from Users
        public event Action GameOver;

        public void Start();                      // spawns the starting users; subscribe first
        public void Tick(float deltaTime);        // does nothing while paused or over
        public void SetPaused(bool paused);
        public MatchResult Preview(User a, User b);      // pure; used for the drag colour
        public MatchOutcome? TryMatch(User a, User b);   // null if !CanInteract or a user is gone
        public void DebugSpawn();
    }
}
```

`GameConfig` (a ScriptableObject in `Jam.Core`) holds every balance value. Its fields are listed in
`PLAN-DEV-A.md`, step A2.

### `Jam.View` (shared pieces)

```csharp
// Dev A. One instance in Game.unity (Dev B adds the object in M0).
public sealed class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; }
    public GameState State { get; }
    public event Action<GameState> GameStarted;   // fired on first start and on every restart
    public void Restart();
}

// Dev A. Dev B calls Play() for the board-only sounds.
public enum SoundEvent
{
    CardPickup, CardDropEmpty, PerfectMatch, PartialMatch, BadMatch,
    UserAboutToLeave, UserLeft, UserArrived, BoardGrew, GameOver, ButtonClick
}

public static class GameAudio
{
    public static void Play(SoundEvent sound);   // stub does nothing until step A9
}
```

**Who triggers which sound:** Dev A's audio manager plays the sounds that come from `GameState`
events (perfect, partial, bad, user left, user arrived, game over) and HUD button clicks. Dev B calls
`GameAudio.Play` for card pickup, drop on empty space, user about to leave, and board grew.

**Restarts:** on `GameStarted`, the board destroys every card and subscribes to the new state.
Never cache a `GameState` across a restart.

## Milestones

Hours are working hours from the start of the jam, assuming about 30 working hours each. If you
fall behind, cut from M3 and M4, never from M2.

| Milestone | Target | Dev A | Dev B | Done when |
|---|---|---|---|---|
| **M0 Setup** | h0–1, together | Contract + stub, asmdefs | Project cleanup, `Game.unity`, folders | `main` opens, plays an empty scene, contract compiles |
| **M1 Rules on screen** | h1–8 | Real rules + tests, `GameConfig` | Cards from state, drag and drop with preview, push-apart | You can make perfect, partial and bad matches with the real rules |
| **M2 Full loop** | h8–15 | GameManager, pause, HUD, game over, restart, high score | Spawn placement, board growth, camera, patience bar colours and flashing | A full run from start to game over and restart. **First internal playtest.** |
| **M3 Feel** | h15–22 | Audio, run breakdown, debug keys, first WebGL build | Match and churn effects, portraits and placeholders | Playtest with outsiders on the WebGL build |
| **M4 Tune** | h22–28 | Balance passes, playtest alternatives | Effect tuning, final art, readability at max zoom-out | Playtest answers written down |
| **M5 Freeze** | h28–30 | Final builds, itch.io page | Bug fixes only | Uploaded. No new features after h28 |

## Integration checkpoints

At the end of every milestone, both of you:

1. Merge everything into `main`.
2. Play one full run together on `main` (from M2 on, also on the WebGL build from M3 on).
3. Write down bugs in a shared list and agree who fixes each.
4. Agree on any contract change before either of you makes it.

## Changing the contract

Adding something is fine: tell the other person and merge it quickly. **Renaming or removing
anything needs both of you**, and the person changing it fixes all callers in the same pull request.

## Moving to editor-first

The first version built several visuals from code. Move them into prefabs so they can be tweaked by
hand (see `DESIGN-DECISIONS.md`, "Working in the Editor"). One pull request each:

| Change | Owner | Replaces |
|---|---|---|
| HUD as a uGUI Canvas prefab with nested `TopBar`, `PauseOverlay`, `GameOverPanel`, `DebugOverlay` prefabs; `HudView` gets serialized references to TextMeshPro labels and the Restart button | A | `Hud.uxml`, `Hud.uss`, `PanelSettings.asset`, `RuntimeTheme.tss`, the `UIDocument` lookups in `HudView` |
| HUD and audio objects placed in `Game.unity` as prefab instances | A (asks B for the scene) | `GameManager.CreateHud()` and `CreateAudio()` |
| Trait shapes from the PNGs in `Assets/Art/Generated/`, referenced from `BoardConfig` | B | `ShapeSprites` drawing textures at startup |
| Card layout numbers (trait spacing and size, portrait framing, artwork scale) as serialized fields on the card prefab | B | Literals in `CardView` |
| A board background sprite on the `Board` object, sized to `boardStartSize` | B | The empty `Board` object |

## Using Claude Code

- Each step in the plans is written so you can paste it to Claude as the task.
- Point Claude at `Docs/DESIGN-DECISIONS.md` and your plan file at the start of each session.
- The `unity-game-dev` skill covers compiling, entering Play mode, running tests and taking
  screenshots from the command line.
- Claude edits prefabs and the scene only through the open Editor (`unity command prefab`,
  `gameobject`, `component`, `scene`), and only after the file is claimed. Tell it which prefab it
  may touch. Ask it to list the prefab changes it made so you can check them in the Editor.
