# Test V2b-6c: verdicts (2026-11-22)

**Timeline (UTC; file times):**

| Step | Time |
|---|---|
| Part A predictions | 16:32:55, before any code |
| Code and smoke test (seed 51) | after 16:32; no design change |
| Calibration | 16:34:30 (21 s) |
| Part B appended, with the at-risk headlines stated | by 16:35:36 |
| Main run | 16:35:38, 2 s |

**Files** (all `virtualization2b6c_*`):
- `_predictions.md`;
- `_calibration.txt`, `_calibration.csv` and `_calibration_freq.csv`;
- `_results.txt`;
- `_perseed_G0.6/1.5.csv`;
- the code, `Virtualization2b6c.cs` (standalone).

## Result

**Two fixes for V2b-6b's small-data failures were registered. One worked everywhere; the other only where the signal is strong.**

**Scores:**
- **Part A1: 19 pass, 1 fail.**
- **Part A2 (headline): 18 of 18.**
- **Part B (intervals): 60 of 60.**

**Fix 1: a well-measured baseline (40 trials, whatever W is).** This removed the gate's failures.
- **With enough data:** in every cell with W ≥ 200, at both G, the adaptive sources show the after-effect in 20/20.
- **With little data:** the fixed sources show it in at most 1/20. That is H1, all 10 checks.
- **The contrast with V2b-6b:** there, with a 10-trial baseline at W = 200, the same gate gave 3/20 false after-effects and 2/20 misses.

**Most of V2b-6b's small-data failures came from the baseline, not from the locator.**

**Fix 2: the midpoint locator** (Rule 2: are the frozen trials closer to the adapted or the unadapted value?) against V2b-6b's (Rule 1: are the frozen trials significantly above baseline?).

**The decisive evidence is the calibration's paired comparison** (1200 adaptive replicates per cell, both rules on the same runs). Misattributions:

| G | W | Rule 1 | Rule 2 | |
|---|---|---|---|---|
| 1.5 | 200 | 8 | 1 | Rule 2 better |
| 1.5 | 400 | 12 | 0 | Rule 2 better |
| 0.6 | 400 | 12 | 11 | a tie |
| 0.6 | 200 | 31 | 33 | a tie (the registered A1 check failed) |

- **The midpoint rule is clearly better where the signal is strong:** 1 misattribution against 20 in 2400 at G = 1.5.
- **At the weak target it is not better:** 44 against 43 in 2400.
- **My registered estimate of Rule 2's error was wrong at the weak target.** I put it under 1 %; it is 2.5–5 % at G = 0.6, W = 200.
- **The main run's H2 passed, but only just:** Rule 2 had 2 misattributions against Rule 1's 3, in 240 seed-cells. I had put the chance of passing at about 40 % before the run. The calibration's 4800-replicate comparison is the more reliable answer, and it says "better at strong signal, tied at weak".

**My post-hoc proposal from V2b-6b is therefore half right.**
- **Comparing within the window helps when there is enough signal.**
- **At the weak target, what failed in V2b-6b was mostly the baseline,** and the bigger fix was simply to measure it well.

## What this does and does not establish

**Established, in simulation:**
- **Rung 5's after-effect gate is clean at small data once the baseline is well measured** (20/20 against ≤ 1/20 in every cell with W ≥ 200).
- **Locating the adapter works with either rule** at moderate and large data. The midpoint rule is preferred, because it is no worse anywhere and clearly better at a strong signal.

**Not established:**
- **A locator that is reliable at a weak signal with little data.** Both rules misattribute 2.5–5 % at G = 0.6, W = 200. More frozen trials per pair, or a longer window D, are the obvious levers. They are untested.
- **"Adapts itself"** is still relative to the candidates frozen.
- **Not independently rebuilt,** like V2E–V2b-6b.

## Next candidates

1. **Fold V2b-6c into the thesis and Part 1.** It is a short addition to the rung 5 subsection: the baseline was the main fix, and the midpoint rule helps at a strong signal.
2. **V3:** the learner builds its own self from its own parts, starting from the learned controllability κ̂.
