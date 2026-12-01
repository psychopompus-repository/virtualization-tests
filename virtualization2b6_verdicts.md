# Test V2b-6: verdicts (2026-11-22)

**Timeline (UTC; file times):**

| Step | Time |
|---|---|
| Part A predictions | 15:43:46, before any code |
| Code and smoke test (seed 77) | after 15:43; no design change |
| Calibration | 15:45:41 (14 s) |
| Part B appended, with the at-risk headlines stated | by 15:46:43 |
| Main run | 15:46:45, 1 s |

**Files** (all `virtualization2b6_*`):
- `_predictions.md` (Parts A and B);
- `_calibration.txt`, `_calibration.csv` and `_calibration_freq.csv`;
- `_results.txt`;
- `_perseed_G0.6/1.5.csv`;
- the code, `Virtualization2b6.cs` (standalone).

## Result

**Changing how an entity's actions work separates an entity that relearns how to act from one whose way of acting is fixed. But the readout I registered as the main one, recovery inside the changed world, is the weaker of the two. The after-effect, seen when the change is undone, is the strong one.**

**Scores:**
- **Part A1 (analytic): 32 of 32.**
- **Part A2 (headline): 24 pass, 5 fail.**
  - **H1:** LEARNER and ADAPTREG "adapts" in ≥ 18/20 at G = 1.5. It failed at both W: LEARNER got 15/20 and 14/20, ADAPTREG 16/20 and 17/20.
  - **H3:** LEARNER's label in ≥ 16/20. It got 14/20 and failed.
  - **The calibration had predicted these failures before the main run.** It gave "adapts" rates of 64–81 %, and this was written into the predictions file. They are still failures of my registered predictions.
- **Part B (intervals): 48 of 48.**

At G = 1.5, W = 1600 (80 trials per window):

| | one-step return, normal → thick early → thick late → normal again | κ̂ (learned) in B, C, D | recovery verdict | after-effect | label |
|---|---|---|---|---|---|
| GOAL (proportional, fixed) | 0.41 → 0.16 → 0.16 → 0.40 | — | fixed 20/20 | 0/20 | fixed policy, 20/20 |
| SELFREG (integral, fixed) | 0.59 → 0.24 → 0.24 → 0.60 | — | fixed 20/20 | 0/20 | fixed policy, 19/20 |
| LEARNER (proportional, adaptive) | 0.41 → 0.26 → 0.40 → 0.75 | 0.64, 0.40, 0.54 | adapts 14/20 | 20/20 | adapts its policy, 14/20 |
| ADAPTREG (integral, adaptive) | 0.60 → 0.42 → 0.59 → 1.16 | 0.59, 0.40, 0.53 | adapts 17/20 | 20/20 | adapts its policy, 17/20 |

- **The after-effect is decisive.** The learners show it in 20/20 seeds in every cell with W ≥ 400, at both G. The fixed sources show it in at most 2/20 in any cell, the expected false-positive rate.
- **The recovery verdict never errs; it just often abstains.** No fixed source is ever called "adapts", and no learner is ever called "fixed". The learners' misses are all "neither".
- **Why recovery is weak: the learner adapts inside the "early" window.** Its estimate κ̂ had already fallen to 0.64–0.88 there, depending on W. So the comparison point moves toward the late value, and more data does not help: a longer window means more adaptation within it. LEARNER got "adapts" in 15/20 at W = 800 and 14/20 at W = 1600.
- **The medium works on all of them:** the return drops in 20/20 seeds for every source.
- **At G = 0.6 the recovery verdict is weak for every source.** The fixed sources get "fixed" in only 7–17/20, and the learners mostly get "neither". The after-effect still separates them: 20/20 for the learners and ≤ 2/20 for the fixed sources.

## The law behind it (Part A1; 32 checks, all pass)

- **Fixed sources follow the linear values exactly:** the one-step return is 0.4·κ (proportional) and 0.6·κ (integral). The thick medium takes 60 % of it, and nothing comes back.
- **Learners:**
  - **before the change,** they equal their fixed partners (within 0.001);
  - **late in the thick medium,** they recover fully (within 0.002, κ̂ = 0.401);
  - **when the medium is restored,** they overshoot, at 2.0–2.1 times their baseline return. They are still acting as if the world were thick (κ̂ ≈ 0.5).
- **Where my analysis was off:** adaptation during the early window is faster than I estimated (κ̂ 0.65–0.76 against my 0.8 at W = 800). It stayed inside the registered bound, but it is what sank H1.

## What this does and does not establish

**Established, in simulation,** a sixth rung of the ladder. It is the first with a real failure in its main readout:

| Rung | What the observer does | What it can tell apart | Test |
|---|---|---|---|
| 0 | watch | own states vs none | V2, V2E, V2b-2 |
| 1 | small pushes | compensates vs keeps the push | V2b |
| 2 | push across a seen boundary | an attractor that ignores the position vs a landscape | V2b-3 |
| 3 | clamp a candidate carrier, with sham controls | carried by the candidate vs not, and how much | V2b-4 |
| 4 | a sustained load, free and with the candidate frozen | carries a model of the disturbance vs only pulled, and where | V2b-5 |
| 5 | change how its actions work, then change it back | adapts its policy vs a fixed one; the after-effect is the reliable sign | V2b-6 |

**Not established:**
- **The registered recovery criterion as a reliable classifier.** It failed its headline for the learners. The after-effect criterion separates them perfectly here, but **that is a post-hoc reading of this run.** It needs its own registered test, V2b-6b.
- **Who adapts.** A hidden coach that retunes a passive ball's bowl could produce the same recovery and after-effect. V2b-5's freezing logic would apply, but it was not run.
- **A clean intervention in real cases.** The observer must change how the entity's drive moves it without touching its target.
- **The prior work, still to check** ○:
  - the self-tuning regulator (Åström & Wittenmark 1973);
  - after-effects as the signature of motor adaptation (Shadmehr & Mussa-Ivaldi 1994).
- **The learner's κ̂ as a minimal self-model** ("how much my actions move me") is a remark **[H]**, not a result.
- **Not independently rebuilt,** like V2E–V2b-5.

## Next candidates

1. **V2b-6b,** registered fresh: the after-effect as the primary readout, and an early window of fixed short length (for example, the first 200 steps after the change). Include a hidden coach (outside adaptation) with a freeze arm, to locate the adapter.
2. **Fold V2b-6 into the thesis and Part 1** (EN + ES), with the failure stated:
   - rung 5 of the ladder;
   - the after-effect as the sign of a changed policy;
   - the link to the self-model of controllability, marked [H].
3. **V3:** the learner builds its own self from its own parts. The κ̂ result suggests a concrete start: a self-model of controllability learned from the action record.
