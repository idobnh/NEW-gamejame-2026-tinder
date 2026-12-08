---
name: unity-game-dev
description: Playbook and router for building Unity games with the Unity CLI and its skills. Use when starting, building or iterating on a Unity game, or when unsure which Unity skill or command applies. For one narrow task, such as a collider, a shader node or an ad unit, load that task's skill directly.
---

# Unity game development

From this shell you can build a Unity game end to end: create the project, write C#, edit scenes
in a live Editor, play the game and inspect it while it runs, test it and build it. This skill is
the map. The detail lives in other skills under `~/.claude/skills/<skill>/`. Load the one a step
names before doing that step: their commands and rules are newer than your training.

## What you can do

| Power | Command | Detail |
|---|---|---|
| Create a project on the right Editor | `unity projects create`, `unity editors` | `new-unity-project` |
| Edit scenes, GameObjects, components, prefabs and assets in the open Editor | `unity command scene` / `gameobject` / `component` / `prefab` / `asset` | `unity-pipeline` §6 |
| Run C# inside the Editor or a dev Player | `unity command script eval`, `script run` | `unity-pipeline` §4–5 |
| Recompile and read compile errors | `unity command script recompile`, then `recompile_status` | `unity-pipeline` §2 |
| Play the game and read its state while it runs | `unity command editor.playmode start`, `script eval` | `unity-cli` references/playmode-verification-loop.md |
| Swap a method body in the running game | `[MethodReload]`, `unity command script.methodreload reload` | `unity-pipeline` §3 |
| See the game | `unity command capture game_view` | `unity-pipeline` §8 |
| Read the console | `unity command console status`, `console get` | `unity-pipeline` Final checks |
| Run EditMode and PlayMode tests | `unity command test run`, `unity test`, `unity watch test` | `unity-pipeline` §2, `unity-cli` references/build-run-test.md |
| Build and launch a player | `unity build`, `unity build run` | `unity-cli` references/build-run-test.md |
| Diff, blame and merge scenes and prefabs; LFS; worktrees | `unity vcs` | `unity-cli` references/version-control.md |
| Read docs for the project's Unity version | `unity docs` | `unity-cli` references/docs-workflow.md |
| Add or upgrade packages | | `unity-package-management` |
| Cloud builds and CI | `unity pipeline cloud-build`, `unity ci init` | `manage-cloud-build` |

For anything else, search: `unity commands --grep <one or two words>`. Never grep `unity --help`.
The search also lists catalog plugins that are not installed yet.

## The loop

Every change to a game goes round this loop.

1. **Orient.** Read `ProjectSettings/ProjectVersion.txt`, and run
   `unity status --project-path <project>` to see whether an Editor is open and ready. No project
   yet: load `new-unity-project` and follow it instead of this loop.
2. **Restore point.** Start from a clean `git status`, or commit first, and tell the user how to
   return to it.
3. **Connect.** Load `unity-pipeline`. If `com.unity.pipeline` is missing from
   `Packages/manifest.json`, run `unity pipeline install`. Save the cursor that
   `unity command console status` returns.
4. **Write C#** in files on disk. One-off builder and check scripts go outside `Assets/`, for
   example in `AgentScripts/`, and run with `script run` or `script eval --file`. Screenshots go
   in `Temp/`. Delete `AgentScripts/` when you finish.
5. **Recompile** with `script recompile` and poll `recompile_status`. Compile errors put the Editor
   in Safe Mode, where `unity command` cannot connect: `unity status` lists the errors.
6. **Build the scene through the Editor** with the `gameobject`, `component`, `prefab` and `scene`
   commands, then `unity command scene save`. Never hand-edit `.unity` or `.prefab` files while an
   Editor is available.
7. **Prove it runs.** Follow playmode-verification-loop.md: enter Play mode, confirm frames advance,
   read the state that should change with `script eval`, then stop Play mode. A screenshot alone
   proves nothing: it can show a frozen first frame. To prove keyboard controls, simulate the keys
   with [references/play-mode-input.md](references/play-mode-input.md): the Input System ignores
   them by default while the Editor is in the background.
8. **Test** with `unity command test run` while the Editor is open, or `unity test` when it is not.
9. **Finish.** `console status` reports zero errors since your cursor, scratch code is gone from
   the user's scripts, and the report says what changed, what verified it, and what is still
   running.

To ship, `unity build` then `unity build run`.

## Which skill

| Task | Skill |
|---|---|
| Start a new game or prototype | `new-unity-project` |
| Build the game itself: camera, character motion, the core loop with win and lose, then art, feel, sound, menus and saves | `craft-game-floors` |
| Menus, HUD, any UI | `create-ui` |
| Drive or inspect the Editor, C#, tests | `unity-pipeline` |
| Any other `unity` command: Editors, licenses, builds, version control, docs | `unity-cli` |
| Lighting | `light-scene` |
| 2D or 3D physics | `create-2d-physics`, `fix-3d-physics-collisions` |
| Online multiplayer | `build-multiplayer-game` |

Every other skill, grouped by area, and the gaps no skill covers: [references/skill-map.md](references/skill-map.md).

## Guardrails

- Do only what the user asked.
- Ask first before you install or uninstall an Editor or module, accept Editor terms, sign in or
  out, activate a license, install a catalog plugin, publish, run `unity bug`, upgrade a project
  to another Editor version, or delete or overwrite project files.
- Pass `--project-path` on every Editor command. One Editor per project or worktree.
- Read only your own console entries, from your saved cursor. Never run `console clear`.
- When a command times out or the Editor fails, report what you ran and what failed. Do not retry
  in a loop or fall back to hand-editing scene files.
- Leave no verification code or logging in the user's scripts. Checks drive the game through its
  real inputs; never add public members to game code only so a check can reach them.

## Unity 6000.6

- Use 6000.6.12f1, on the Supported stream rather than LTS, for new projects unless the user names
  another. An existing project keeps the version in its `ProjectVersion.txt`.
- Pick URP templates: `com.unity.template.urp-blank` for 3D, `com.unity.template.universal-2d` for
  2D. The Built-in Render Pipeline templates are deprecated and gone in 6.7.
- The 6000.6.12f1 Linux install has no offline docs. `unity docs` fetches pages for the project's
  version.
- `create-ui` is written for 6000.7 and asks before it continues on an older Editor. Pass the
  question to the user rather than answering it yourself.
- Not available until 6000.7: the Graph Toolkit State Machine API (`build-gtk` covers the Graph API
  on 6.6) and the 2D Physics Core components (`create-2d-physics` covers Rigidbody 2D).
- Multiplayer Roles, for client and server code stripping, need 6000.6 or later: `unity-pipeline` §7.
