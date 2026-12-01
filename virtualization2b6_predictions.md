# Test V2b-6: does it change how it acts? (policy adaptation): predictions

**Part A was recorded 2026-11-22 at 15:43 UTC (file write time 15:43:46), before any V2b-6 code was written or run.** Part B (numeric intervals for the main run) is computed from the calibration by the rule fixed in Part A3, and appended before the main run.

## Why this test

V2b-5 found that a regulator cancels a sustained load with a *fixed* way of acting; its control law never changes. Kenton et al. (2023) define agents causally, as systems that would *change their policy* if their actions affected the world differently. That is the next rung of the ladder:

> Change how the entity's actions affect the world, and see whether it changes how it acts.

**The intervention: a thick medium.** The observer scales the effect of the entity's own drive (its deterministic step) by κ = 0.4, like moving it from air into syrup. The noise and the observer's own pushes are not scaled.
- **A passive pull** (a ball in a bowl, or an agent with a fixed proportional pull) simply becomes slower.
- **So does a fixed regulator.**
- **An entity that learns how much its actions move it** pushes harder until it moves at its usual speed again. When the medium is put back, it overshoots for a while: an **after-effect**, the classic signature of motor adaptation.

The learner's estimate of how much its actions move it is also a minimal self-model of controllability, the thing that singles out the self in the thesis (§2 of Part 1). That link is a remark here, not a test.

## Design (fixed here)

**Common parts.** The entity's own target g switches between ±G (G ∈ {0.6, 1.5}) with probability 0.03 per step. The relaxation coefficient is a = 0.6 and the noise σ = 0.4. The entity's position moves as y_{t+1} = y_t + κ_t·u_t + σe_t + p_t, where u_t is its drive, κ_t the medium (1 normally, 0.4 when thick) and p_t the observer's push.

**Sources.** The four form a 2 × 2 design, proportional or integral, by fixed or adaptive:
- **GOAL (proportional, fixed):** u_t = (1 − a)·(g_t − y_t). It is also exactly a ball in a bowl at g.
- **SELFREG (integral, fixed):** V2b-5's regulator, u_t = (1 − a)·(g_t + J_t − y_t) with J_{t+1} = J_t + 0.5·(g_t − y_{t+1}).
- **LEARNER (proportional, adaptive):** u_t = (1 − a)·(g_t − y_t)/κ̂_t.
  - κ̂ is its own running estimate of how much its drive moves it: recursive least squares of Δy_t on u_t with forgetting λ = 0.9995, clipped to [0.05, 5].
  - It learns only from its own record of drive and movement; it is not told κ.
- **ADAPTREG (integral, adaptive):** SELFREG's law divided by κ̂, with κ̂ learned the same way.

**Paired seeds.** LEARNER shares its seeds with GOAL, and ADAPTREG with SELFREG. That pairs the noise, the target switches and the pushes. They are not bit-identical even in the normal medium, because κ̂ jitters around 1.

**Each run** has a burn-in of 10,000 steps in the normal medium, so that κ̂ has settled. Then:
1. **Observation,** [0, 400): no pushes. D = median|y|; the push size is P = 3D.
2. **Window A,** normal medium: W steps of push trials.
3. **Window B:** the medium turns thick at its start; W steps of push trials.
4. **A gap** of S − W steps in the thick medium, with no trials. S = 10,000 = 5/(1 − λ).
5. **Window C,** still thick: W steps of push trials, late.
6. **Window D:** the medium returns to normal at its start; W steps of push trials.

T = 400 + 3W + S. **Push trials** come every 20 steps. Each is a push of ±P with an independent random sign, drawn from a schedule generator separate from the system's noise.

Nothing in the observer's procedure uses G, a, κ̂ or the source's identity. The observer knows only when it changed the medium.

**Readouts.**
- **One-step return of trial j** (push at t, entering y_{t+1}): R_j = 1 − s_j·(y_{t+2} − y_t)/P.
  - For a proportional source, R = (1 − a)·g_eff = 0.4·g_eff.
  - For an integral source, R = 0.6·g_eff.
  - Here g_eff = κ/κ̂ is the effective strength of its drive, with κ̂ ≡ 1 for fixed sources.

  R is linear in g_eff for both kinds, so the medium's effect, the adaptation and the after-effect all read as ratios.
- **Window means** R_A, R_B, R_C, R_D.
- **Adaptation verdict.** Δ = R_C − ½·(R_A + R_B), with its standard error from the three windows' trial variances and z = Δ/SE.
  - "adapts" if z ≥ 2.054: late in the thick medium it has recovered more than half of what the medium took;
  - "fixed" if z ≤ −2.054;
  - "neither" otherwise.
- **After-effect verdict.** AE = R_D − R_A, with z from the two windows.
  - "after-effect" if z ≥ 2.054;
  - "reverse" if z ≤ −2.054;
  - "none" otherwise.
- **No verdicts with fewer than 10 trials in a window** (W < 200).

**Labels:**
- adapts and after-effect: **"adapts its policy"**;
- fixed and none: **"fixed policy"**;
- anything else: unclassified.

**Expected labels:**
- GOAL and SELFREG: fixed policy;
- LEARNER and ADAPTREG: adapts its policy.

**Main run.** G = 0.6 and 1.5; W = 100, 200, 400, 800, 1600 (5, 10, 20, 40 and 80 trials per window); 20 seeds per cell. Seeds:
- main run: 300,000,000 and above;
- calibration: 400,000,000 and above (population) and 450,000,000 and above (replicates);
- schedules: offset by 50,000,000 or 100,000,000.

All are disjoint from every earlier test.

## Part A1: analytic expectations, scored against the calibration

The population values come from 1000 runs at W = 800 per source and G, pooled.
- **Fixed sources, exact by linearity:**
  - GOAL: R = 0.4·κ, so R_A = 0.40, R_B = R_C = 0.16 and R_D = 0.40.
  - SELFREG: the one-step error after a unit push is e = 1 − 0.4κ − 0.2κ, so R = 0.6κ. That gives R_A = 0.60, R_B = R_C = 0.24 and R_D = 0.60.
- **Adaptive sources:**
  - **Window A:** κ̂ ≈ 1, so R_A equals the fixed partner's.
  - **Window C:** after S = 5/(1 − λ) steps the old information weighs about e⁻⁵, so κ̂ ≈ 0.4 and R_C ≈ R_A.
  - **Window B is mostly unadapted.** Information in the thick medium accumulates about 2× faster than before (larger corrections after each push), so the weight of the old estimate after t steps is about λ^t/(λ^t + 2(1 − λ^t)). Averaged over the first 800 steps, κ̂ ≈ 0.8, so R_B ≈ 0.20 (LEARNER) and 0.30 (ADAPTREG).
  - **Window D:** κ̂ starts at 0.4 in a normal medium, so g_eff starts at 2.5. LEARNER becomes dead-beat (R = 1.0) and ADAPTREG gets R = 1.5. Re-adaptation is slower, because the corrections are now small, so κ̂ averages about 0.5 over 800 steps. R_D ≈ 0.8 (LEARNER) and 1.2 (ADAPTREG).

The checks:
- **A1. Fixed sources:** R_A, R_B, R_C and R_D each within ±0.02 of 0.40, 0.16, 0.16 and 0.40 (GOAL) and of 0.60, 0.24, 0.24 and 0.60 (SELFREG), at both G. That is 16 checks.
- **A2. Adaptive sources** (8 checks per G, 16 in all):
  - R_A within 0.02 of the fixed partner's R_A;
  - R_C within 0.03 of its own R_A;
  - R_B ≤ the midpoint of the fixed partner's R_A and R_B: ≤ 0.28 for LEARNER, ≤ 0.42 for ADAPTREG;
  - R_D ≥ 0.60 (LEARNER) and ≥ 0.90 (ADAPTREG).

That makes 32 checks.

## Part A2: headline predictions for the main run (fixed now, independent of the calibration)

- **H1. Changing how its actions work separates adaptive from fixed.** At G = 1.5, W = 800 and 1600:
  - GOAL and SELFREG "fixed" in ≥ 18/20;
  - LEARNER and ADAPTREG "adapts" in ≥ 18/20.
- **H2. After-effects.** At G = 1.5, W = 1600:
  - LEARNER and ADAPTREG show an "after-effect" in ≥ 18/20;
  - GOAL and SELFREG in ≤ 2/20.
- **H3. Labels.** At G = 1.5, W = 1600, each source's expected label in ≥ 16/20 (4 checks).
- **H4. No false adapters and no false fixed policies.** Taking the worst cell over W ≥ 200, for each G:
  - GOAL and SELFREG "adapts" in ≤ 1/20;
  - LEARNER and ADAPTREG "fixed" in ≤ 1/20.
- **H5. The medium works on all of them.** At G = 1.5, W = 1600, R_B < R_A in ≥ 19/20 seeds for every source.
- **H6. Sanity check, true by construction.** At W = 100 (5 trials per window), no seed gets an adaptation or after-effect verdict.

## Part A3: the rule for Part B (fixed now; applied mechanically to the calibration)

For each source, G and W in {800, 1600}, 400 replicates of the full main-run procedure on calibration seeds. p̂ is the replicate frequency of:
- the most frequent adaptation verdict;
- the most frequent after-effect verdict;
- the most frequent label.

A check passes if the main-run count out of 20 falls inside the 99 % central interval of Bin(20, p̂). That makes 48 checks, with the same caveats as V2b-4 and V2b-5 about p̂ = 400/400.

## What this test can and cannot show

- **It can show** that changing how the world answers an entity's own drive separates an entity that relearns how to act from one whose way of acting is fixed, whether that fixed way is passive or regulating. The adaptive entity recovers its usual speed and shows an after-effect when the change is undone. This is Kenton et al.'s criterion, made operational in this toy.
- **Watching in an unchanging world cannot separate them.** An adapted learner behaves like a fixed source tuned to that world. Only a change of the world reveals the policy's dependence on it.
- **It does not locate the adapter.** A hidden coach that retunes a passive ball's bowl could produce the same recovery and after-effect. V2b-5's freezing logic would apply, but it is not run here.
- **The intervention needs access to the medium.** The observer must change how the entity's drive moves it without changing its target. In real cases that is hard to do cleanly.
- **The learner's κ̂ is a self-model of controllability** (how much my actions move me). That V2b-6 thereby tests a minimal self is a remark **[H]**, not a result.
- **Prior work to check before any publication** ○:
  - adaptive control and the self-tuning regulator (Åström & Wittenmark 1973);
  - after-effects as the signature of motor adaptation (for example, Shadmehr & Mussa-Ivaldi 1994).
- **It is a simulation.** The sources are built to differ in exactly this way. What can fail is the following:
  - my analytic account (Part A1), above all the adaptation speeds in windows B and D;
  - the observer's procedure;
  - the finite-data behaviour (Parts A2 and B).

## Calibration (run 15:45:41 UTC, 14 s) and Part B (appended by 15:47 UTC, before the main run)

**Calibration** is in `virtualization2b6_calibration.txt`, `virtualization2b6_calibration.csv` (population values) and `virtualization2b6_calibration_freq.csv` (replicate frequencies). The code was smoke-tested on seed 77 before the calibration; nothing in the design changed.

**Part A1: all 32 checks pass.**
- **The fixed sources sit on the linear values,** within 0.003: GOAL 0.40, 0.16, 0.16, 0.40 and SELFREG 0.60, 0.24, 0.24, 0.60.
- **The learners:**
  - start equal to their fixed partners (R_A within 0.001);
  - recover fully late in the thick medium (R_C within 0.002 of R_A, κ̂ = 0.401);
  - show large after-effects: R_D = 0.81–0.84 (LEARNER) and 1.23–1.28 (ADAPTREG), against 0.40 and 0.60.

**An analytic estimate was off in a way that matters, though it was inside the registered bound.** Adaptation during window B is faster than I estimated: κ̂ averages 0.65–0.76 there, not about 0.8, so R_B = 0.21–0.23 (LEARNER) and 0.36–0.38 (ADAPTREG). The A2 bounds (≤ 0.28 and ≤ 0.42) still pass. But the margin left for the recovery statistic Δ is small.

**Two headlines are now at risk, stated before the main run.** No prediction is changed.
- **The recovery verdict is weak for the learners.** It gives "adapts" in only 64 % and 74 % of replicates for LEARNER at G = 1.5 (W = 800 and 1600), and in 75 % and 81 % for ADAPTREG.
  - **H1** needs ≥ 18/20 for both. The chance of that is under 10 % at these rates, so H1 for the learners is expected to fail.
  - **H3** needs ≥ 16/20 for their labels: about 36 % likely for LEARNER and 63 % for ADAPTREG.
- **The after-effect is the strong readout.** It is present in 399–400 of 400 replicates for both learners at both G and both W, and in only 1–3 % for the fixed sources (with about 2 % "reverse").

That a learner gives itself away more reliably when the change is *undone* than while it is in place is a post-hoc observation from the calibration. The registered verdicts and labels remain the measure.

**At G = 0.6, the recovery verdict is weak for every source.** The fixed sources get "fixed" in only 43–90 % of replicates; there is no headline at this G.

**Part B,** produced by `PartB()` with the rule in Part A3:

| G | source | W | adaptation: p, 99 % interval of 20 | after-effect: p, interval | label: p, interval |
|---|---|---|---|---|---|
| 0.6 | GOAL | 800 | "neither" p = 0.568, [6, 17] | "none" p = 0.968, [17, 20] | "unclassified" p = 0.583, [6, 17] |
| 0.6 | GOAL | 1600 | "fixed" p = 0.723, [9, 19] | "none" p = 0.958, [16, 20] | "fixed policy" p = 0.695, [8, 19] |
| 0.6 | SELFREG | 800 | "fixed" p = 0.638, [7, 18] | "none" p = 0.950, [16, 20] | "fixed policy" p = 0.613, [7, 17] |
| 0.6 | SELFREG | 1600 | "fixed" p = 0.895, [14, 20] | "none" p = 0.958, [16, 20] | "fixed policy" p = 0.858, [13, 20] |
| 0.6 | LEARNER | 800 | "neither" p = 0.765, [10, 19] | "after-effect" p = 0.998, [19, 20] | "unclassified" p = 0.765, [10, 19] |
| 0.6 | LEARNER | 1600 | "neither" p = 0.705, [9, 19] | "after-effect" p = 1.000, [20, 20] | "unclassified" p = 0.705, [9, 19] |
| 0.6 | ADAPTREG | 800 | "neither" p = 0.653, [7, 18] | "after-effect" p = 1.000, [20, 20] | "unclassified" p = 0.653, [7, 18] |
| 0.6 | ADAPTREG | 1600 | "neither" p = 0.563, [6, 17] | "after-effect" p = 1.000, [20, 20] | "unclassified" p = 0.565, [6, 17] |
| 1.5 | GOAL | 800 | "fixed" p = 0.973, [17, 20] | "none" p = 0.970, [17, 20] | "fixed policy" p = 0.943, [16, 20] |
| 1.5 | GOAL | 1600 | "fixed" p = 1.000, [20, 20] | "none" p = 0.953, [16, 20] | "fixed policy" p = 0.953, [16, 20] |
| 1.5 | SELFREG | 800 | "fixed" p = 0.993, [18, 20] | "none" p = 0.948, [16, 20] | "fixed policy" p = 0.940, [15, 20] |
| 1.5 | SELFREG | 1600 | "fixed" p = 1.000, [20, 20] | "none" p = 0.953, [16, 20] | "fixed policy" p = 0.953, [16, 20] |
| 1.5 | LEARNER | 800 | "adapts" p = 0.638, [7, 18] | "after-effect" p = 1.000, [20, 20] | "adapts its policy" p = 0.638, [7, 18] |
| 1.5 | LEARNER | 1600 | "adapts" p = 0.743, [9, 19] | "after-effect" p = 1.000, [20, 20] | "adapts its policy" p = 0.743, [9, 19] |
| 1.5 | ADAPTREG | 800 | "adapts" p = 0.745, [10, 19] | "after-effect" p = 1.000, [20, 20] | "adapts its policy" p = 0.745, [10, 19] |
| 1.5 | ADAPTREG | 1600 | "adapts" p = 0.810, [11, 20] | "after-effect" p = 1.000, [20, 20] | "adapts its policy" p = 0.810, [11, 20] |

Nine checks have the interval [20, 20]. All of them are after-effects of the learners, or "fixed" for the fixed sources at G = 1.5, W = 1600.
