# Playtest Notes

Answers to the design doc's playtesting questions (section 17), and the runs behind them. Dev A
keeps this file; anyone who playtests adds to it. Balance changes themselves go in the "Balance
log" at the end of [`PLAN-DEV-A.md`](PLAN-DEV-A.md).

## How to record a run

At game over the game writes one line to the console (the browser console on WebGL), for example:

```
Run over | seed 426634682 | 0:38 | $358 | perfect 0 | partial 0 | bad 0 | churned 10 | peak users 13 | arrivals 18
```

Paste it into the table for the setting you were testing, with a short note on what you saw. The
seed replays the same users when you set it as `seed` in `GameConfig`.

In the Editor and development builds: **F1** shows live stats, **+ / −** change the game speed,
**N** spawns a user.

## Setting runs (step A12)

Change one `GameConfig` value at a time from the defaults, and play at least three runs each.

### 1. Defaults (baseline)

| Tester | Run line | Notes |
|---|---|---|
| | | |

### 2. `spawnRamp = Rate`: does the middle game get longer?

| Tester | Run line | Notes |
|---|---|---|
| | | |

### 3. `startingReputation = 65`: do early perfect matches become a real choice?

| Tester | Run line | Notes |
|---|---|---|
| | | |

### 4. `midPatienceDrain = lowPatienceDrain = 1`: do players keep cards alive with endless partial matches?

(Replaces "`newTraitSource = FromPartner`": partial matches no longer add traits, since 2026-12-09.)

| Tester | Run line | Notes |
|---|---|---|
| | | |

### 5. `banRepeatPairs = true`: does the 3-trait-pair loop go away, or does the game get too hard?

| Tester | Run line | Notes |
|---|---|---|
| | | |

### 6. `partialRefill = FixedSeconds`: the same question, with a gentler change

| Tester | Run line | Notes |
|---|---|---|
| | | |

## Answers to the design questions (doc section 17)

Answer from what players actually did, not from theory. The doc asks us not to design fixes for
these in advance.

| # | Question | Answer | Evidence (runs, observations) |
|---|---|---|---|
| 1 | Is there a real reason to choose a partial match over a perfect one? | | |
| 2 | Does making only perfect matches become the best economic strategy? | | |
| 3 | Does the player make interesting decisions at the start of the game too? | | |
| 4 | Do 2- and 3-trait arrivals create depth, or only make matches harder to spot? (Traits no longer accumulate.) | | |
| 5 | Do users with three traits become impossible to match? | | |
| 6 | Can players exploit repeat matches between the same two users to keep them forever? | | |
| 7 | Does the difficulty rise gradually and satisfyingly? | | |
| 8 | Does the game feel strategic, or mostly like a speed test? | | |

## Other observations

Anything confusing, any bug, any moment a tester hesitated. Note who fixes each bug.

| Observation | Seen by | Owner | Status |
|---|---|---|---|
| | | | |
