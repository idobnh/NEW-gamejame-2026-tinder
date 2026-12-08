# NEW-gamejame-2026-tinder

A Unity 6000.6.12f1 project (Universal Render Pipeline, 2D), set up for building the game with
[Claude Code](https://claude.com/claude-code) and the Unity CLI.

The design doc and the team plans are in [`Docs/`](Docs/): start with
[`Docs/PLAN.md`](Docs/PLAN.md).

## Set up

1. **Install the Unity CLI and sign in.**

   ```bash
   curl -fsSL https://unity.com/install.sh | bash      # Windows: irm https://unity.com/install.ps1 | iex
   unity auth login
   ```

2. **Install the Editor this project uses**, then read and accept its terms.

   ```bash
   unity projects require .                  # installs 6000.6.12f1 if it is missing
   unity terms accept 6000.6.12f1 --yes      # terms: https://unity.com/legal/editor-terms-of-service/software
   ```

3. **Install Unity's skills for Claude Code.**

   ```bash
   unity skill install claude-code
   ```

   Use this command, not `unity setup claude`: that one installs Unity's plugin, whose skills have
   different names (`unity:…`) from the ones the `unity-game-dev` skill routes to.

4. **Set up Git LFS and Unity's scene merge tool** once per clone.

   ```bash
   git lfs install
   unity vcs merge-setup
   ```

5. **Open the project**: `unity open .`, then start `claude` in this folder.

## Claude Code skills in this repo

Claude Code loads every skill in `.claude/skills/` when it runs in this folder. Type `/<name>` to
run one; skills marked *auto* also load on their own when a request matches.

| Skill | Use | Run |
|---|---|---|
| `unity-game-dev` | The map for building the game: what the Unity CLI can do, the edit → recompile → play → test loop, which Unity skill fits each task, and how to simulate keyboard input in Play mode | auto, `/unity-game-dev` |
| `grill-me` | Interviews you about a plan, one round of questions at a time, until every decision is made | `/grill-me` |
| `grilling` | The interview itself, which `grill-me` and `improve-codebase-architecture` call | auto |
| `deslop` | Cleans AI-generated clutter out of the current branch's changes | auto, `/deslop` |
| `thermo-nuclear-code-quality-review` | A very strict maintainability review of the current branch | `/thermo-nuclear-code-quality-review` |
| `improve-codebase-architecture` | Finds refactoring opportunities, presents them as an HTML report, then interviews you on one | `/improve-codebase-architecture` |
| `codebase-design`, `domain-modeling` | Vocabulary and glossary rules that `improve-codebase-architecture` uses | auto |

`deslop` and `thermo-nuclear-code-quality-review` compare a branch with `main`, so work on a branch.

## Third-party skills

Copied on 2026-12-07. Each skill folder keeps its license file.

| Skills | Source | License |
|---|---|---|
| `grill-me`, `grilling`, `improve-codebase-architecture`, `codebase-design`, `domain-modeling` | [mattpocock/skills](https://github.com/mattpocock/skills) | MIT |
| `deslop`, `thermo-nuclear-code-quality-review` | [cursor/plugins](https://github.com/cursor/plugins), `cursor-team-kit/skills/` | MIT |

`unity-game-dev` was written for this project.
