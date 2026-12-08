# Skill map

Every Unity skill in `~/.claude/skills/`, grouped by area. Load a skill by name before the work it
covers, and follow it over this table.

## Start, iterate, ship

| Skill | Use it to |
|---|---|
| `new-unity-project` | Go from a game idea to a project with source control, packages and a first playable loop |
| `craft-game-floors` | Build the game in order: camera rig, character motion, the playable loop with win and lose, then art, lighting, feel, VFX, sound, menus and saves |
| `unity-cli` | Run any `unity` command: Editors, licenses, projects, builds, tests, version control, docs |
| `unity-pipeline` | Drive a running Editor or dev Player: C#, recompile, tests, Play mode, capture |
| `unity-package-management` | Add, remove, upgrade and choose packages |
| `project-auditor-fixes` | Run a Project Auditor scan and fix what it finds in small batches |
| `manage-cloud-build` | Set up Unity Build Automation targets and diagnose failed cloud builds |
| `generate-editor-search-query` | Find assets or scene objects with Unity Search |

## Gameplay systems

| Skill | Use it to |
|---|---|
| `create-2d-physics` | Build or fix 2D physics, with 2D Physics Core or Rigidbody 2D |
| `fix-3d-physics-collisions` | Fix collisions, triggers and raycasts in 3D physics |
| `initialize-ai-navigation` | Set up NavMesh surfaces, agents, obstacles and links for pathfinding |
| `build-multiplayer-game` | Add online play, from matchmaking to gameplay sync |
| `setup-vivox-voice-chat` | Add voice and text chat to a multiplayer game |
| `build-gtk` | Build node-graph editors and their runtime assets with Graph Toolkit |

## 2D art

| Skill | Use it to |
|---|---|
| `configure-2d-pixel-perfect` | Fix blurry, jittery or misaligned pixel art |
| `create-tile-palette-or-rule-tiles` | Make tile palettes and tiles that connect to their neighbours |
| `sprite-editor` | Slice sprite sheets, or set pivots, borders and outlines |
| `manage-sprite-atlas` | Create and tune sprite atlases |
| `sprite-segment-3x3grid` | Analyse a sprite's structure as a 3x3 grid |

## Rendering and look

| Skill | Use it to |
|---|---|
| `light-scene` | Light a scene, fix its lighting, or change its mood |
| `urp-postprocessing` | Add or tune bloom, tonemapping, depth of field and other Volume effects |
| `migrate-birp-to-urp` | Move a project from the Built-in Render Pipeline to URP |
| `shader-graph-create-custom-node` | Turn HLSL into a Shader Graph node |
| `validate-urp-render-graph-renderer-feature` | Review a URP Render Graph renderer feature |

## UI, text and languages

| Skill | Use it to |
|---|---|
| `create-ui` | Build or change menus, HUDs and editor UI in the framework the project uses |
| `optimize-text-mesh-pro` | Fix TextMeshPro fonts, fallbacks, quality and memory |
| `localize-unity-project` | Add languages and translate text |

## Audio

| Skill | Use it to |
|---|---|
| `optimize-audio` | Cut audio memory and CPU cost through import and mixer settings |
| `route-audio-to-mixer-groups` | Route Audio Sources into the right mixer groups |

## Platforms and performance

| Skill | Use it to |
|---|---|
| `optimize-web` | Shrink and speed up WebGL and WebGPU builds |
| `create-xr` | Set up XR, OpenXR or Quest |

## Live games and revenue

| Skill | Use it to |
|---|---|
| `build-live-game` | Add sign-in, server-side logic, player progress, remote config and leaderboards |
| `implement-in-app-purchases` | Add real-money purchases and subscriptions |
| `levelplay-unity-integration` | Add rewarded, interstitial and banner ads |
| `instrument-game-telemetry` | Add analytics events for retention, difficulty and economy |

## CAD and 3D file conversion

| Skill | Use it to |
|---|---|
| `import-and-optimize-cad-models` | Import CAD models and point clouds into a project |
| `transform-cli` | Convert or optimize CAD and 3D files from the shell, without the Editor |

## Not covered by a skill

No skill covers gameplay code architecture, animation beyond character motion, general
profiling, or the look of a 2D game (`craft-game-floors` says so at those steps). For these, read
the manual for the project's version with `unity docs <topic>`, check the installed packages in
`Packages/manifest.json`, and still follow the loop in SKILL.md.
