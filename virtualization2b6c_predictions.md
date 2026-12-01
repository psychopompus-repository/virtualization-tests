# Test V2b-6c: locating the adapter at small data: predictions

**Part A was recorded 2026-11-22 at 16:32 UTC (file write time 16:32:55), before any V2b-6c code was written or run.** Part B is computed from the calibration by the rule in Part A3, and appended before the main run.

## Why this test

**V2b-6b failed five checks, all at small data, and all from one cause.** Both of its after-effect tests compared window D with a single baseline window A of only W/20 trials. When R_A came out high or low by chance:
- fixed sources showed false after-effects;
- learners missed theirs;
- one learner was misattributed to an outside coach.

After the run I proposed a fix: locate the adapter *within* window D, where free and frozen trials are interleaved. That proposal was post hoc, and I based it on two seeds. This test registers it, and compares it against V2b-6b's rule on the same runs. **The rule may not be better.** A within-window contrast needs power of its own, which V2b-6b's rule did not.

**Two changes, both fixed here:**
1. **A well-measured baseline.** Window A has a fixed length of 800 steps (40 trials), whatever W is. Measuring the baseline well before intervening costs only time. W now varies only the windows after the change (C and D), which is where data is short in practice.
2. **Two locators, scored on the same runs.**
   - **Rule 1 (V2b-6b's):** the frozen after-effect is R_D,frozen − R_A, with a z-test.
     - "adapts itself" if both the free and the frozen after-effects are significant;
     - "adapted from outside" if the free one is significant and the frozen one is "none".
   - **Rule 2 (the midpoint rule):** given a significant free after-effect, ask whether the frozen trials sit closer to the adapted value or to the unadapted one.
     - Z₂ = [R_D,frozen − ½·(R_D,free + R_A)]/SE.
     - "adapts itself" if Z₂ ≥ 0, "adapted from outside" if Z₂ < 0.
     - It never abstains, the baseline enters with half weight, and the errors are symmetric: a coach's frozen trials sit at the unadapted value, a learner's at the adapted one.

## Design (fixed here)

**Sources, dynamics and seeds-pairing are as in V2b-6b:** GOAL, SELFREG, LEARNER, ADAPTREG and COACH, with the thick medium κ = 0.4 and RLS with λ = 0.9995.

**Each run,** after the 10,000-step burn-in:
1. **Observation,** [0, 400): D = median|y| and P = 3D.
2. **Window A:** 800 steps, a free trial every 20 (40 trials).
3. **The thick medium** starts at t_c = 1200.
4. **Window B:** [t_c, t_c + 200), every 10 steps.
5. **Window C:** the last W steps of the thick phase, which lasts S + W with S = 10,000; every 20 steps.
6. **The medium returns** at t_r = t_c + S + W.
7. **Window D:** W steps, every 10, in random pairs of one free and one frozen trial. The visible candidate is held for steps t and t+1.

**Readouts.**
- **The gate (free after-effect):** R_D,free − R_A, with a two-window z.
  - "after-effect" if z ≥ 2.054;
  - "reverse" if z ≤ −2.054;
  - "none" otherwise.
- **Rule 1 and Rule 2,** as above.
- **Labels under either rule:**
  - gate "none": fixed policy;
  - gate "reverse": unclassified;
  - gate "after-effect": as the rule says.

  Rule 1 can also give unclassified, if the frozen after-effect is "reverse".
- **No verdict with fewer than 10 free trials in D,** so W ≥ 200.
- **A misattribution** is an adaptive source given the wrong adapter: LEARNER or ADAPTREG labelled "adapted from outside", or COACH labelled "adapts itself".

**Main run.** G = 0.6 and 1.5; W = 100, 200, 400, 800, 1600; 20 seeds per cell. Seeds:
- main run: 100,000,000 and above;
- calibration: 120,000,000 and above (population) and 130,000,000 and above (replicates).

All are disjoint from every earlier test.

## Part A1: expectations scored against the calibration

**Population values** come from 1000 runs at W = 800, pooled; for each G:
- **GOAL and SELFREG:** |R_D,free − R_A| ≤ 0.02 and |R_D,frozen − R_A| ≤ 0.02.
- **LEARNER and ADAPTREG:** |R_D,frozen − R_D,free| ≤ 0.03.
- **COACH:** |R_D,frozen − R_A| ≤ 0.02 and R_D,free − R_A ≥ 0.30.

That is 8 checks per G, 16 in all.

**The comparison,** on the calibration's 400 replicates per cell, is paired: both rules are scored on the same runs. **Rule 2's misattribution rate is lower than Rule 1's** at W = 200 and at W = 400, for each G (4 checks).

My rough estimate, written before any simulation:
- **Rule 1's errors** come mostly from the coach's frozen trials testing falsely "significant" against the baseline, about 2–4 % of coach seeds.
- **Rule 2's errors** are about Φ(−margin/SE), under 1 % at these sizes.
- **I am not confident in this.** It rests on per-trial noise I have estimated only roughly.

That makes 20 A1 checks.

## Part A2: headline predictions for the main run (fixed now, independent of the calibration)

- **H1. With a well-measured baseline, the gate is clean at small data.** Taking the worst cell over W ∈ {200, 400, 800, 1600}, for each G:
  - GOAL and SELFREG get "after-effect" in ≤ 1/20;
  - LEARNER, ADAPTREG and COACH get "after-effect" in ≥ 19/20.

  That is 10 checks.
- **H2. The midpoint rule misattributes less.** Pooled over W ∈ {200, 400} and both G, that is 240 adaptive seed-cells. Rule 2's misattributions must be strictly fewer than Rule 1's, and at most 2. This is the registered test of my post-hoc proposal. If it fails, the proposal was wrong or not shown.
- **H3. Labels under Rule 2.** At G = 1.5, W = 1600:
  - GOAL and SELFREG "fixed policy" in ≥ 17/20;
  - LEARNER and ADAPTREG "adapts itself" in ≥ 18/20;
  - COACH "adapted from outside" in ≥ 18/20.

  That is 5 checks.
- **H4. Identity, true by construction.** COACH ≡ LEARNER (y and c) before the first frozen trial, in every seed and cell.
- **H5. Sanity check, true by construction.** At W = 100 (5 free trials in D), no seed gets a gate verdict.

## Part A3: the rule for Part B

For each source, G and W in {200, 400}, 400 replicates on calibration seeds. Small data is the point of this test, so these sizes replace the earlier {800, 1600}. p̂ is the replicate frequency of:
- the most frequent gate verdict;
- the most frequent Rule 1 label;
- the most frequent Rule 2 label.

A check passes if the main-run count falls inside the 99 % central interval of Bin(20, p̂). That makes 60 checks.

## What this test can and cannot show

- **It can show** whether locating the adapter by the midpoint rule, which depends on the baseline only at half weight, misattributes less than V2b-6b's rule at small data, with the baseline well measured for both.
- **It cannot rescue V2b-6b's failures.** Those stand as registered.
- **The comparison is within this family,** and the rules' relative merit could change with other noise levels.
- **It is a simulation.** What can fail is the following:
  - my rough error estimates (A1's comparison);
  - the gate at small data (H1);
  - the head-to-head (H2).

## Calibration (run 16:34:30 UTC, 21 s) and Part B (appended by 16:36 UTC, before the main run)

**Calibration** is in `virtualization2b6c_calibration.txt`, `_calibration.csv` and `_calibration_freq.csv`. The code was smoke-tested on seed 51; nothing in the design changed.

**Part A1: 19 pass, 1 fail.**
- **All 16 population checks pass.**
  - Fixed sources: no after-effect, free or frozen, within 0.006.
  - Learners: frozen equals free within 0.003.
  - The coach's frozen trials sit at its baseline within 0.006.
- **The registered comparison: 3 of 4 pass, 1 fails.** Misattributions per 1200 adaptive replicates:

| G | W | Rule 1 | Rule 2 | A1 check |
|---|---|---|---|---|
| 1.5 | 200 | 8 | 1 | pass |
| 1.5 | 400 | 12 | 0 | pass |
| 0.6 | 400 | 12 | 11 | pass (barely) |
| 0.6 | 200 | 31 | 33 | **fail** |

**What this says, before the main run:**
- **The midpoint rule is clearly better where the signal is strong** (G = 1.5): 1 against 20 misattributions in 2400.
- **At the weak target with the least data, the two rules tie.**
- **My estimate that Rule 2 errs in under 1 % was wrong at G = 0.6, W = 200.** It misattributes the coach in 5 % and LEARNER in 2.5 % there. The noise at the weak target is larger than I assumed.

**Headlines now at risk** (no prediction changed):
- **H2** needs Rule 2 fewer than Rule 1 and at most 2, pooled over W ∈ {200, 400} and both G. The calibration rates imply about 2.3 against 3.2 expected misattributions in 240 seed-cells, so H2 passes with probability of only about 40 %.
- **H1 for the fixed sources** needs at most 1/20 false gate after-effects in every cell. The calibration's false-positive rate is 1.75–3.75 % per seed. So the worst of four cells exceeds 1/20 with probability around 50 %.
- **H1 for LEARNER and COACH at G = 0.6, W = 200** needs ≥ 19/20, at a calibrated 96 %, which is about 81 % likely.

**Part B,** produced by `PartB()` with the rule in Part A3:

| G | source | W | gate: p, 99 % interval of 20 | Rule 1 label: p, interval | Rule 2 label: p, interval |
|---|---|---|---|---|---|
| 0.6 | GOAL | 200 | "none" p = 0.943, [16, 20] | "fixed policy" p = 0.900, [14, 20] | "fixed policy" p = 0.943, [16, 20] |
| 0.6 | GOAL | 400 | "none" p = 0.970, [17, 20] | "fixed policy" p = 0.938, [15, 20] | "fixed policy" p = 0.970, [17, 20] |
| 0.6 | SELFREG | 200 | "none" p = 0.933, [15, 20] | "fixed policy" p = 0.888, [14, 20] | "fixed policy" p = 0.933, [15, 20] |
| 0.6 | SELFREG | 400 | "none" p = 0.965, [17, 20] | "fixed policy" p = 0.925, [15, 20] | "fixed policy" p = 0.965, [17, 20] |
| 0.6 | LEARNER | 200 | "after-effect" p = 0.960, [16, 20] | "adapts itself" p = 0.918, [15, 20] | "adapts itself" p = 0.935, [15, 20] |
| 0.6 | LEARNER | 400 | "after-effect" p = 0.993, [18, 20] | "adapts itself" p = 0.988, [18, 20] | "adapts itself" p = 0.985, [18, 20] |
| 0.6 | ADAPTREG | 200 | "after-effect" p = 1.000, [20, 20] | "adapts itself" p = 1.000, [20, 20] | "adapts itself" p = 0.993, [18, 20] |
| 0.6 | ADAPTREG | 400 | "after-effect" p = 1.000, [20, 20] | "adapts itself" p = 1.000, [20, 20] | "adapts itself" p = 1.000, [20, 20] |
| 0.6 | COACH | 200 | "after-effect" p = 0.960, [16, 20] | "adapted from outside" p = 0.908, [14, 20] | "adapted from outside" p = 0.910, [14, 20] |
| 0.6 | COACH | 400 | "after-effect" p = 0.993, [18, 20] | "adapted from outside" p = 0.953, [16, 20] | "adapted from outside" p = 0.973, [17, 20] |
| 1.5 | GOAL | 200 | "none" p = 0.958, [16, 20] | "fixed policy" p = 0.903, [14, 20] | "fixed policy" p = 0.958, [16, 20] |
| 1.5 | GOAL | 400 | "none" p = 0.960, [16, 20] | "fixed policy" p = 0.925, [15, 20] | "fixed policy" p = 0.960, [16, 20] |
| 1.5 | SELFREG | 200 | "none" p = 0.953, [16, 20] | "fixed policy" p = 0.888, [14, 20] | "fixed policy" p = 0.953, [16, 20] |
| 1.5 | SELFREG | 400 | "none" p = 0.940, [15, 20] | "fixed policy" p = 0.883, [13, 20] | "fixed policy" p = 0.940, [15, 20] |
| 1.5 | LEARNER | 200 | "after-effect" p = 1.000, [20, 20] | "adapts itself" p = 1.000, [20, 20] | "adapts itself" p = 1.000, [20, 20] |
| 1.5 | LEARNER | 400 | "after-effect" p = 1.000, [20, 20] | "adapts itself" p = 1.000, [20, 20] | "adapts itself" p = 1.000, [20, 20] |
| 1.5 | ADAPTREG | 200 | "after-effect" p = 1.000, [20, 20] | "adapts itself" p = 1.000, [20, 20] | "adapts itself" p = 1.000, [20, 20] |
| 1.5 | ADAPTREG | 400 | "after-effect" p = 1.000, [20, 20] | "adapts itself" p = 1.000, [20, 20] | "adapts itself" p = 1.000, [20, 20] |
| 1.5 | COACH | 200 | "after-effect" p = 1.000, [20, 20] | "adapted from outside" p = 0.968, [17, 20] | "adapted from outside" p = 0.998, [19, 20] |
| 1.5 | COACH | 400 | "after-effect" p = 1.000, [20, 20] | "adapted from outside" p = 0.953, [16, 20] | "adapted from outside" p = 1.000, [20, 20] |
