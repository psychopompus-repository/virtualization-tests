# Test V2b-6b: the after-effect as the readout, and who adapts: predictions

**Part A was recorded 2026-11-22 at 15:55 UTC (file write time 15:55:09), before any V2b-6b code was written or run.** Part B is computed from the calibration by the rule in Part A3, and appended before the main run.

## Why this test

**V2b-6 registered recovery inside a changed world as its main readout, and that readout failed its headline.** It said "adapts" for the learners in only 14–17/20, because they already adapt inside the "early" window. Its after-effect was decisive: the learners overshoot when the world is restored, in 20/20 in every cell with W ≥ 400, against ≤ 2/20 for the fixed sources. But that reading was post hoc. This test registers it in advance, with three changes:
1. **The after-effect is the primary readout.**
2. **The early window has a fixed short length** (the first 200 steps after the change), so it cannot fill up with adaptation as W grows. Recovery is reported, not scored.
3. **An outside adapter,** a hidden coach, plus a **freeze arm** to locate who adapts, as V2b-5 did for regulation.

## Design (fixed here)

**Common parts, as in V2b-6.**
- The target g switches between ±G (G ∈ {0.6, 1.5}) with probability 0.03 per step; a = 0.6; σ = 0.4.
- y_{t+1} = y_t + κ_t·u_t + σe_t + p_t, with κ = 1 normally and 0.4 in the thick medium.
- The learners use recursive least squares with λ = 0.9995, κ̂ clipped to [0.05, 5].
- Each run starts with a burn-in of 10,000 steps.

**Sources and their visible candidate c:**
- **GOAL (proportional, fixed):** u = (1 − a)·(g − y); c = g.
- **SELFREG (integral, fixed):** u = (1 − a)·(g + J − y), J ← J + 0.5·(g − y_{t+1}); c = g + J, its aim.
- **LEARNER (proportional, adapts itself):** u = (1 − a)·(g − y)/κ̂; c = y + (g − y)/κ̂, where it aims.
- **ADAPTREG (integral, adapts itself):** SELFREG's law divided by κ̂; c = y + (g + J − y)/κ̂.
- **COACH (a passive ball, adapted from outside):** the ball is pulled by a bowl, u = (1 − a)·(b − y).
  - A hidden coach places the bowl at b = y + (g − y)/κ̂_c.
  - It learns κ̂_c by the same rule from the ball's movement and the bowl's pull.
  - c = b, the bowl.
  - When the bowl is not held, the coach's u is computed exactly as LEARNER's. So, for the same seed, **COACH ≡ LEARNER (y and c) for every step before the first frozen trial.**

**Seeds:** GOAL, LEARNER and COACH share seeds, and so do SELFREG and ADAPTREG.

**Each run, after the burn-in:**
1. **Observation,** [0, 400): no pushes. D = median|y| and P = 3D.
2. **Window A,** normal medium, W steps: a free trial every 20 steps.
3. **The thick medium** starts at t_c = 400 + W.
4. **Window B (short, early):** [t_c, t_c + 200), a free trial every 10 steps (20 trials).
5. **Window C (late):** the last W steps of the thick phase, [t_c + S, t_c + S + W), with S = 10,000; a free trial every 20 steps.
6. **The medium returns to normal** at t_r = t_c + S + W.
7. **Window D:** [t_r, t_r + W), a trial every 10 steps, in random pairs of one free and one frozen trial.
   - **A frozen trial** holds the visible candidate at its value at the push step t, for steps t and t+1.
   - For COACH that holds the bowl, and the ball relaxes toward it. For the others it overwrites a visible sign of their own state, which changes nothing.

T = 400 + 3W + S + 2. Trial signs and the pair order come from a schedule generator separate from the system's noise.

**Readouts** (one-step return, as V2b-6): R_j = 1 − s_j·(y_{t+2} − y_t)/P.
- **Window means:** R_A, R_B, R_C, R_D,free and R_D,frozen.
- **The free after-effect:** AE = R_D,free − R_A, with a two-window z.
  - "after-effect" if z ≥ 2.054;
  - "reverse" if z ≤ −2.054;
  - "none" otherwise.
- **The frozen after-effect:** AE_frozen = R_D,frozen − R_A, with the same verdicts.
- **Recovery,** reported but not scored: ρ_rec = (R_C − R_B)/(R_A − R_B).
- **No verdict** with fewer than 10 trials in any window it uses. So W ≥ 200: at W = 200, window D has 10 free and 10 frozen trials.

**Labels:**

| free after-effect | frozen after-effect | label |
|---|---|---|
| after-effect | after-effect | adapts itself |
| after-effect | none | adapted from outside |
| none | none | fixed policy |

Anything else is unclassified.

**Expected labels:**
- GOAL and SELFREG: fixed policy;
- LEARNER and ADAPTREG: adapts itself;
- COACH: adapted from outside.

**Main run.** G = 0.6 and 1.5; W = 100, 200, 400, 800, 1600; 20 seeds per cell. Seeds:
- main run: 200,000,000 and above;
- calibration: 250,000,000 and above (population) and 270,000,000 and above (replicates).

All are disjoint from every earlier test.

## Part A1: analytic expectations, scored against the calibration (1000 runs at W = 800, pooled)

- **The fixed sources are linear.**
  - GOAL: R = 0.4·κ, so R_A = 0.40, R_B = R_C = 0.16 and R_D,free = R_D,frozen = 0.40.
  - SELFREG: R = 0.6·κ, so 0.60, 0.24, 0.24, 0.60, 0.60.
- **The learners** have R = 0.4·κ/κ̂ (LEARNER) and 0.6·κ/κ̂ (ADAPTREG).
  - Window A: κ̂ ≈ 1.
  - Window B: over the first 200 steps κ̂ is still about 0.85–0.9 (V2b-6's W = 200 cells: 0.82–0.93). So R_B ≈ 0.18–0.19 and 0.27–0.28.
  - Window C: R_C = R_A.
  - Window D: the after-effect, as in V2b-6, is R_D,free ≈ 0.8 and 1.2.
  - Freezing a visible sign changes nothing, so R_D,frozen = R_D,free.
- **COACH:**
  - Identical to LEARNER through window C.
  - **Free trials in D:** the coach re-places the bowl after the push, with a drive of (g − y)/κ̂_c, so it shows LEARNER's after-effect.
  - **Frozen trials in D:** the ball relaxes toward a held bowl in a normal medium. Whatever κ̂_c is, y_{t+2} − y_t = 0.4·(b_t − y_t) + 0.6·(y_{t+1} − y_t) + noise, and the sign-dependent part gives **R = 0.40 exactly**. The adaptation was in the hand that moves the bowl, and holding the bowl removes it.

The checks:
- **A1. Fixed sources:** R_A, R_B, R_C, R_D,free and R_D,frozen each within ±0.02 of the values above, at both G (20 checks).
- **A2. LEARNER and ADAPTREG:**
  - R_A within 0.02 of the fixed partner;
  - R_B ≤ 0.22 (LEARNER) and ≤ 0.33 (ADAPTREG);
  - |R_C − R_A| ≤ 0.03;
  - R_D,free ≥ 0.60 and ≥ 0.90;
  - |R_D,frozen − R_D,free| ≤ 0.03.

  That is 20 checks across the two sources and both G.
- **A3. COACH:**
  - R_A, R_B and R_C identical to LEARNER's (all three in one check);
  - R_D,free ≥ 0.60;
  - |R_D,frozen − 0.40| ≤ 0.02.

  That is 6 checks across both G.

That makes 46 checks.

## Part A2: headline predictions for the main run (fixed now, independent of the calibration)

- **H1. The after-effect separates adaptive from fixed.** At both G, W = 800 and 1600:
  - LEARNER, ADAPTREG and COACH "after-effect" (free) in ≥ 18/20;
  - GOAL and SELFREG in ≤ 2/20.

  That is 20 checks.
- **H2. Freezing locates the adapter.** At both G, W = 1600:
  - COACH frozen "none" in ≥ 18/20;
  - LEARNER and ADAPTREG frozen "after-effect" in ≥ 18/20.

  That is 6 checks.
- **H3. Identity, true by construction and checked in the run.** COACH ≡ LEARNER (y and c) for every step before the first frozen trial, in every seed and cell.
- **H4. Labels.** At G = 1.5, W = 1600, each source's expected label in ≥ 16/20 (5 checks).
- **H5. No false adapters and no missed after-effects.** Taking the worst cell over W ≥ 200, for each G:
  - GOAL and SELFREG free "after-effect" in ≤ 2/20;
  - LEARNER, ADAPTREG and COACH free "none" in ≤ 1/20.

  That is 10 checks.
- **H6. Sanity check, true by construction.** At W = 100 (5 trials in window A), no seed gets an after-effect verdict.

## Part A3: the rule for Part B

For each source, G and W in {800, 1600}, 400 replicates on calibration seeds. p̂ is the replicate frequency of:
- the most frequent free after-effect verdict;
- the most frequent frozen after-effect verdict;
- the most frequent label.

A check passes if the main-run count falls inside the 99 % central interval of Bin(20, p̂). That makes 60 checks, with the usual caveat about p̂ = 400/400.

## What this test can and cannot show

- **It can show** two things:
  - the after-effect, registered in advance, separates an entity whose way of acting changed from one whose way of acting is fixed;
  - freezing the visible candidate during the after-effect locates the adaptation, in the entity or in whatever moves its bowl, where watching cannot: COACH and LEARNER are the same numbers until a freeze.
- **"Adapts itself" means "not undone by freezing any candidate I tested",** as with "own" and "self-regulating" before.
- **The after-effect assumes the change is undone.** An entity that forgets quickly would show only a short after-effect. A longer W gives the learner more time to re-adapt during window D, which weakens the after-effect.
- **Prior work to check** ○: after-effects as the signature of motor adaptation (Shadmehr & Mussa-Ivaldi 1994); the self-tuning regulator (Åström & Wittenmark 1973).
- **It is a simulation,** built to differ in exactly the tested way. What can fail is the following:
  - my analytic account (Part A1);
  - the observer's procedure;
  - the finite-data behaviour (Parts A2 and B).

## Calibration (run 15:57:00 UTC, 25 s) and Part B (appended by 15:58 UTC, before the main run)

**Calibration** is in `virtualization2b6b_calibration.txt`, `_calibration.csv` and `_calibration_freq.csv`. The code was smoke-tested on seed 91; nothing in the design changed.

**Part A1: all 46 checks pass.**
- **Fixed sources** sit on their linear values within 0.007.
- **The learners:**
  - their short early window is mostly unadapted (κ̂ = 0.78–0.90, so R_B = 0.18–0.19 and 0.30–0.32);
  - they recover fully late;
  - they show after-effects of R_D = 0.76–0.81 (LEARNER) and 1.14–1.22 (ADAPTREG);
  - freezing their visible aim changes nothing (|R_D,frozen − R_D,free| ≤ 0.005).
- **COACH:**
  - identical to LEARNER through window C, in every pooled value;
  - the same after-effect when free (0.78–0.82);
  - **0.397–0.398 when its bowl is frozen,** against the analytic 0.40.

**Calibration frequencies relevant to the headlines** (no prediction changed):
- **after-effects:** 400/400 for every adaptive source, free;
- **frozen trials:** 400/400 for LEARNER and ADAPTREG, while COACH gets "none" in 94–97 %;
- **fixed sources:** a free after-effect in 1–4.5 % of replicates.

**The tightest headline is H2's "COACH frozen none ≥ 18/20".** At p ≈ 0.94–0.95 its chance of passing is about 87–92 %. The cause is the two-sided false-positive rate of the frozen test, about 5 %.

**Part B,** produced by `PartB()` with the rule in Part A3:

| G | source | W | free after-effect: p, 99 % interval of 20 | frozen after-effect: p, interval | label: p, interval |
|---|---|---|---|---|---|
| 0.6 | GOAL | 800 | "none" p = 0.978, [17, 20] | "none" p = 0.955, [16, 20] | "fixed policy" p = 0.935, [15, 20] |
| 0.6 | GOAL | 1600 | "none" p = 0.958, [16, 20] | "none" p = 0.968, [17, 20] | "fixed policy" p = 0.930, [15, 20] |
| 0.6 | SELFREG | 800 | "none" p = 0.930, [15, 20] | "none" p = 0.963, [16, 20] | "fixed policy" p = 0.905, [14, 20] |
| 0.6 | SELFREG | 1600 | "none" p = 0.950, [16, 20] | "none" p = 0.948, [16, 20] | "fixed policy" p = 0.910, [14, 20] |
| 0.6 | LEARNER | 800 | "after-effect" p = 1.000, [20, 20] | "after-effect" p = 1.000, [20, 20] | "adapts itself" p = 1.000, [20, 20] |
| 0.6 | LEARNER | 1600 | "after-effect" p = 1.000, [20, 20] | "after-effect" p = 1.000, [20, 20] | "adapts itself" p = 1.000, [20, 20] |
| 0.6 | ADAPTREG | 800 | "after-effect" p = 1.000, [20, 20] | "after-effect" p = 1.000, [20, 20] | "adapts itself" p = 1.000, [20, 20] |
| 0.6 | ADAPTREG | 1600 | "after-effect" p = 1.000, [20, 20] | "after-effect" p = 1.000, [20, 20] | "adapts itself" p = 1.000, [20, 20] |
| 0.6 | COACH | 800 | "after-effect" p = 1.000, [20, 20] | "none" p = 0.965, [17, 20] | "adapted from outside" p = 0.965, [17, 20] |
| 0.6 | COACH | 1600 | "after-effect" p = 1.000, [20, 20] | "none" p = 0.950, [16, 20] | "adapted from outside" p = 0.950, [16, 20] |
| 1.5 | GOAL | 800 | "none" p = 0.963, [16, 20] | "none" p = 0.950, [16, 20] | "fixed policy" p = 0.923, [15, 20] |
| 1.5 | GOAL | 1600 | "none" p = 0.955, [16, 20] | "none" p = 0.963, [16, 20] | "fixed policy" p = 0.928, [15, 20] |
| 1.5 | SELFREG | 800 | "none" p = 0.955, [16, 20] | "none" p = 0.968, [17, 20] | "fixed policy" p = 0.930, [15, 20] |
| 1.5 | SELFREG | 1600 | "none" p = 0.950, [16, 20] | "none" p = 0.945, [16, 20] | "fixed policy" p = 0.905, [14, 20] |
| 1.5 | LEARNER | 800 | "after-effect" p = 1.000, [20, 20] | "after-effect" p = 1.000, [20, 20] | "adapts itself" p = 1.000, [20, 20] |
| 1.5 | LEARNER | 1600 | "after-effect" p = 1.000, [20, 20] | "after-effect" p = 1.000, [20, 20] | "adapts itself" p = 1.000, [20, 20] |
| 1.5 | ADAPTREG | 800 | "after-effect" p = 1.000, [20, 20] | "after-effect" p = 1.000, [20, 20] | "adapts itself" p = 1.000, [20, 20] |
| 1.5 | ADAPTREG | 1600 | "after-effect" p = 1.000, [20, 20] | "after-effect" p = 1.000, [20, 20] | "adapts itself" p = 1.000, [20, 20] |
| 1.5 | COACH | 800 | "after-effect" p = 1.000, [20, 20] | "none" p = 0.963, [16, 20] | "adapted from outside" p = 0.963, [16, 20] |
| 1.5 | COACH | 1600 | "after-effect" p = 1.000, [20, 20] | "none" p = 0.940, [15, 20] | "adapted from outside" p = 0.940, [15, 20] |

**28 checks have the interval [20, 20].** All of them are the adaptive sources' after-effects and labels, with z-values of 7–11 in single seeds.
