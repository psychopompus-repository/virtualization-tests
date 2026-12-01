# Test V2b-6b: verdicts (2026-11-22)

**Timeline (UTC; file times):**

| Step | Time |
|---|---|
| Part A predictions | 15:55:09, before any code |
| Code and smoke test (seed 91) | after 15:55; no design change |
| Calibration | 15:57:00 (25 s) |
| Part B appended | by 15:58:05 |
| Main run | 15:58:08, 2 s |

**Files** (all `virtualization2b6b_*`):
- `_predictions.md` (Parts A and B);
- `_calibration.txt`, `_calibration.csv` and `_calibration_freq.csv`;
- `_results.txt`;
- `_perseed_G0.6/1.5.csv`;
- the code, `Virtualization2b6b.cs` (standalone).

## Result

**Registered in advance this time, the after-effect separates an entity whose way of acting changed from one whose way is fixed. Freezing the visible candidate during the after-effect shows who changed: the entity, or a hidden coach that moves its bowl.** Watching cannot tell the coach from the learner: they are the same numbers until a freeze.

**Scores:**
- **Part A1 (analytic): 46 of 46.**
- **Part A2 (headline): 40 pass, 3 fail.** All three failures are in the smallest-data cell, W = 200 (10 trials per window), at the weak target G = 0.6:
  - GOAL showed a false after-effect in 3/20 (limit 2);
  - LEARNER showed no after-effect in 2/20 (limit 1);
  - COACH showed no after-effect in 2/20 (limit 1).
- **Part B (intervals): 58 pass, 2 fail.**
  - At G = 0.6, W = 800, one LEARNER seed out of 20 lacked a significant frozen after-effect. It was therefore labelled "adapted from outside", a misattribution.
  - Both checks had p̂ = 400/400 and the interval [20, 20]. This was the rule's known risk, but the misattribution is real.

At G = 1.5, W = 1600 (medians; the one-step return in each window):

| | normal → thick (first 200) → thick (late) → normal free / normal frozen | free after-effect | frozen after-effect | label |
|---|---|---|---|---|
| GOAL | 0.40 → 0.18 → 0.16 → 0.40 / 0.40 | 0/20 | 0/20 | fixed policy, 20/20 |
| SELFREG | 0.60 → 0.23 → 0.23 → 0.60 / 0.60 | 0/20 | 1/20 | fixed policy, 18/20 |
| LEARNER | 0.40 → 0.21 → 0.40 → 0.70 / 0.70 | 20/20 | 20/20 | adapts itself, 20/20 |
| ADAPTREG | 0.60 → 0.28 → 0.59 → 1.06 / 1.05 | 20/20 | 20/20 | adapts itself, 20/20 |
| COACH | 0.40 → 0.21 → 0.40 → 0.72 / **0.40** | 20/20 | 1/20 | adapted from outside, 19/20 |

- **The after-effect works as a registered readout.** H1 passed all 20 of its checks. At both G and W = 800 and 1600:
  - the three adaptive sources show it in 20/20;
  - the fixed ones in at most 1/20.
- **Freezing locates the adapter.** H2 passed all 6 of its checks.
  - Holding the coach's bowl removes its after-effect exactly: 0.40, the unadapted value, in 18–19/20.
  - Holding the learners' visible aim changes nothing (20/20).
- **The coach and the learner are the same numbers before the first freeze.** That held in all 200 seed-cells (H3), through the whole adaptation.
- **Recovery, reported but not scored,** is now clean with the short early window: about 1 for the learners and about 0 for the fixed sources.

## What failed, and why

**All five failures share one cause: a single, noisy baseline.** Both after-effect tests compare window D with window A.
- **At W = 200,** window A has only 10 trials. At G = 0.6 a trial's noise is about the size of the effect.
- **When R_A comes out low by chance,** a fixed source shows a false after-effect, and the coach shows a false frozen one, so it is labelled "adapts itself".
- **When R_A comes out high,** a learner's after-effect misses significance.
- **The W = 800 misattribution** is the same mechanism: that seed's R_A was 0.57, against a true 0.40.

**A better locator, noticed after the run (post hoc):** compare frozen with free trials *within* window D. They are interleaved in random pairs, so they share time and drift.
- In the failing seeds, the learner's frozen and free returns are close (0.71 against 0.82).
- The coach's differ by about 0.4.
- This contrast does not depend on window A at all.

It is the natural primary readout for a registered V2b-6c.

## The law behind it (Part A1; 46 checks, all pass)

- **The fixed sources sit on the linear values** within 0.007.
- **The learners' short early window is mostly unadapted:** κ̂ 0.78–0.90 over the first 200 steps.
- **They recover fully late,** and overshoot when the world is restored: R_D = 0.76–0.81 (LEARNER) and 1.14–1.22 (ADAPTREG).
- **Freezing their own visible aim changes nothing,** within 0.005.
- **The coach** is identical to the learner through window C. It shows the same free after-effect (0.78–0.82), and **0.397–0.398 with its bowl held**, against the analytic 0.40. The adaptation sat in the hand that moves the bowl.

## What this does and does not establish

**Established, in simulation,** rung 5 of the ladder, now with a registered readout and a locator:

| Rung | What the observer does | What it can tell apart | Test |
|---|---|---|---|
| 5 | change how its actions work, then change it back, freezing the candidate on some trials | adapts its policy vs fixed (the after-effect), and whether the adaptation is its own or an outside adapter's (freezing) | V2b-6, V2b-6b |

**Not established:**
- **Reliability at low data.** At 10 trials per window, a noisy shared baseline produces misattributions in both directions. The within-window contrast is the proposed fix, and it is untested.
- **"Adapts itself" means "not undone by freezing any candidate I tested",** as before.
- **The prior work, still to check** ○: Shadmehr & Mussa-Ivaldi 1994 (after-effects as the signature of motor adaptation); Åström & Wittenmark 1973 (the self-tuning regulator).
- **The learner's κ̂ as a minimal self-model** of controllability is a remark **[H]**.
- **Not independently rebuilt,** like V2E–V2b-6.

## Next candidates

1. **Fold V2b-6 and V2b-6b into the thesis and Part 1** (EN + ES), with both sets of failures stated.
2. **V2b-6c, registered:** the within-window free/frozen contrast as the locator, at small W.
3. **V3:** the self built from the action record. The learners' κ̂ is a concrete starting point.
