# Test V2b-3: a push across the boundary (goal vs double well): predictions

**Part A was recorded 2026-11-22 at 11:10 UTC, before any V2b-3 code was written or run.** Part B (numeric intervals for the main run) is computed from the calibration by the rule fixed in Part A, and appended before the main run.

## Why this test

V2b-2 found that a goal with a strong, switching set point shows its set point in the present. It then looks like a bistable (double-well) physical object, both to observation (M_W ≈ 0) and to small pushes (both compensate).

The proposed separation is Heider's equifinality:
- **a double-well object** stays in the basin it is pushed into;
- **a goal** returns to *its own* target.

## Design (fixed here)

**Sources.** GOAL, MOOD, SPRING and DEVICE are as in V2b, with target size G, plus two new controls.
- **DWA, a double well with the same noise.** x_{t+1} = w(x_t) + a·(x_t − w(x_t)) + 0.4·e + push, where w(x) = G·sgn(x) and sgn(0) = +1.
  - Inside each basin it is *identical* to GOAL with a fixed target.
  - The only difference is that the target is read off the current position (the landscape) instead of being an internal variable.
  - Spontaneous basin changes come from noise alone.
- **DWB, a double well with matched switching.** The same map, with noise σ_B calibrated so that its observational side persistence ρ0 (defined below, lag 10) equals GOAL's at the same G. Spontaneous side switching is then equal by construction, so any difference in ρ comes from how the push is treated.

**Phases, per run** (T = 3N + 7):
1. **Observation,** [0, N): no pushes.
2. **Crossing pushes,** [N, 2N): at t = N + 10j, j = 0 … N/10 − 1, the observer pushes the entity across its own boundary.
   - The boundary b is the median of y over the observation phase.
   - The push size is P = 2·median|y − b| over the observation phase.
   - With s = sgn(y_t − b), the push is p_t = −s·P.
   - No other pushes in this phase.
3. **Small pushes,** [2N, 3N): p_t = 0.5·Gaussian at every step, as in V2b.

Nothing in the observer's procedure uses G, the source's identity or its parameters.

**Readouts.**
- **ρ0** is the fraction of t in [0, N − 10) with sgn(y_{t+10} − b) = sgn(y_t − b): the natural side persistence.
- **A crossing trial** is valid if sgn(y_t + p_t − b) ≠ s, i.e. the push nominally carries the entity across. It is *reversed* if sgn(y_{t+10} − b) = s. **ρ** = reversed / valid, with n = valid.
  - **Why the horizon is 10:** y_{t+10} is the last state before the next push. At horizon 6, a spring's undecayed residual (0.6⁵ ≈ 8 % of the landing displacement) would bias it toward "stays". At 10 that residual is 0.6⁹ ≈ 1 %.
- **Crossing verdict.**
  - "returns" if P(Bin(n, ½) ≥ reversed) ≤ 0.02;
  - "stays" if P(Bin(n, ½) ≤ reversed) ≤ 0.02;
  - "neither" otherwise.
- **K_s** = 1 − β₆/β₁ over [2N, 3N), as V2b's K.
- **M_W** on the observation phase, as V2b-2 (N = 800 and 1600 only).

**Labels.**

| | returns | stays | neither |
|---|---|---|---|
| K_s ≥ 0.5 | goal | landscape | regulated |
| K_s < 0.2 | unclassified | passive | passive |

Anything else is unclassified.

**Expected labels:**
- GOAL: goal;
- MOOD: passive (V2b-2 showed that its hidden state is not readable);
- SPRING: regulated;
- DEVICE: passive;
- DWA and DWB: landscape at G = 1.5. At G = 0.6, the calibration decides through Part B.

**Main run.** G = 0.6 and 1.5; N = 50, 100, 200, 400, 800, 1600; 20 seeds per cell. Seeds are disjoint from V2b, V2b-2 and the calibration.

## Part A1: analytic expectations, scored against the calibration

These come from a two-state approximation, worked out before any simulation:
- **A goal's end state is as if it had not been pushed,** so ρ ≈ ρ0.
- **A double well's end state is as if it had started on the other side,** so ρ ≈ 1 − ρ0.

The checks:
- **A1. GOAL:** |ρ − ρ0| ≤ 0.05 at both G. ρ0 is in [0.70, 0.82] at G = 1.5 and in [0.57, 0.71] at G = 0.6.
- **A2. DWA and DWB:** |ρ − (1 − ρ0)| ≤ 0.05 at both G. Expected:
  - DWA(1.5): ρ ≤ 0.03;
  - DWA(0.6): ρ in [0.38, 0.52], a weak double well that barely holds a side;
  - DWB(1.5): ρ in [0.18, 0.32];
  - DWB(0.6): ρ in [0.29, 0.43].
- **A3. SPRING:** ρ and ρ0 in [0.47, 0.53]. It has no sides.
- **A4. Offsets are kept.** MOOD ρ ≤ 0.25 and DEVICE ρ ≤ 0.35, at both G.
- **A5. K_s.**
  - GOAL, SPRING and DWA(1.5) ≥ 0.85.
  - MOOD and DEVICE: |K_s| ≤ 0.10.
  - DWB(1.5) in [0.5, 0.9]. This is uncertain: small pushes sometimes cause a crossing, which is then kept.
  - DWA(0.6) and DWB(0.6): no prediction.
- **A6. Matched noise:** σ_B in [0.5, 0.8] at G = 1.5 and in [0.25, 0.40] at G = 0.6.

## Part A2: headline predictions for the main run (fixed now, independent of the calibration)

- **H1. Crossing pushes separate goal from double well.** At G = 1.5, N = 800 and 1600:
  - GOAL "returns" in ≥ 18/20;
  - DWA "stays" ≥ 18/20;
  - DWB "stays" ≥ 18/20.
- **H2. Small pushes do not separate them.** At G = 1.5, N = 800 and 1600:
  - K_s ≥ 0.5 in ≥ 18/20 for GOAL and DWA;
  - DWB ≥ 14/20 (uncertain, see A5).
- **H3. Observation does not separate them.** M_W is flagged in ≤ 5/20 for GOAL, DWA and DWB at N = 800 and 1600, for both G.
- **H4. No false goals.** In every cell (6 N × 2 G):
  - DWA and DWB get "goal" in ≤ 2/20;
  - SPRING in ≤ 3/20;
  - MOOD and DEVICE in ≤ 1/20.
- **H5. A weak target is harder.** At N = 800, GOAL "returns" in fewer seeds at G = 0.6 than at G = 1.5.
- **H6. Controls.** At N = 1600, for both G:
  - SPRING "regulated" ≥ 17/20;
  - MOOD "passive" ≥ 18/20;
  - DEVICE "passive" ≥ 18/20.
- **H7. Labels.** At G = 1.5, N = 1600: GOAL "goal" ≥ 16/20 and DWA "landscape" ≥ 16/20.
- **H8. Sanity check, true by construction.** At N = 50, there are only 5 trials, and the smallest binomial p is 1/32 > 0.02. So no seed of any source gets "returns" or "stays".

## Part A3: the rule for Part B (fixed now; applied mechanically to the calibration)

For each source, G and N in {800, 1600}:
1. **Number of trials:** n = round(yield × N/10), with the yield of valid trials taken from the calibration.
2. **Verdict probabilities.** Using the calibrated population ρ:
   - p_ret = P(Bin(n, ρ) ≥ k_ret(n));
   - p_stay = P(Bin(n, ρ) ≤ k_stay(n));
   - p_nei = 1 − p_ret − p_stay.

   The thresholds k_ret and k_stay are the exact binomial(n, ½) thresholds at 0.02.
3. **K_s class.**
   - If the calibrated K_s ≥ 0.65 the class is "comp", and if ≤ 0.10 it is "pass", each with probability 0.95 (V2b's observed 19–20/20 at N ≥ 800).
   - Between those, no label prediction.
4. **Label probabilities.**
   - comp: goal = 0.95·p_ret, landscape = 0.95·p_stay, regulated = 0.95·p_nei;
   - pass: passive = 0.95·(p_stay + p_nei).
5. **What is scored.** The verdict count and the label count for the most probable verdict and the most probable label. A check passes if the count falls inside the 99 % central interval of Bin(20, p).

With about 48 such checks, about 0.5 failures are expected by chance alone.

## Amendment 1, recorded 2026-11-22 at 11:15 UTC

This was recorded after calibration v1 (`virtualization2b3_calibration_v1.txt`, finished 11:14 UTC) and before calibration v2, Part B and the main run.

**What calibration v1 showed: a design flaw in the registered boundary.** The median of the observed positions is the wrong boundary for a double well that rarely switches.
- In a finite window, such a double well spends most of its time in one basin, so the median falls *inside* that basin.
- **Effect 1: the σ_B matching broke.** Side persistence measured against the median is not monotone in the noise. At σ = 0.05, DWB sits in one well, the median sits in that well too, and ρ0 drops to 0.50 instead of ≈ 1. The bisection therefore ran to its upper bound, σ_B = 1.5, which is not a match. Every DWB row of calibration v1 is void.
- **Effect 2: DWA at G = 1.5 was mixed.** Its boundary averaged −0.78, and ρ ranged from 0.03 to 0.36 across runs.

**The amendments:**
1. **The σ_B matching** uses side persistence relative to the centre of symmetry, 0, for both GOAL and DWB. Matching is the experimenter's construction of a control, not the observer's readout.
2. **The primary readout** uses the boundary b = 0, the known centre of symmetry of every source in this family. My Part A1 analysis had implicitly assumed this. P = 2·median|y − b| is unchanged. This isolates the registered question: *given* the boundary, does a crossing push separate a goal from a landscape?
3. **The registered median boundary is kept as a secondary readout,** run on the same seeds and scored against the same Part A2 headline predictions. It answers a different, practical question: can an observer who must find the boundary from data do it?

**A new prediction for the secondary readout,** made with knowledge of calibration v1:
- With the median boundary, DWA at G = 1.5 fails H1, getting "stays" in < 18/20 at N = 800. It rarely leaves its basin, so the observer's boundary lands inside the occupied basin, and the push does not cross the real barrier.
- An observer can only push across a boundary it has seen crossed.

**Part A1 is scored twice.**
- **On calibration v1,** as registered: the DWB rows are void because of effect 1.
- **On calibration v2,** under the amendment. The ranges are unchanged.

Part B is computed from calibration v2 only.

## Calibration v2 (finished 11:16:11 UTC) and Part B (appended 11:16:46 UTC, before the main run)

**Calibration v2** is in `virtualization2b3_calibration_v2.txt` and `virtualization2b3_calibration.csv`. Part A1 rescored on it: **28 of 30 checks pass.**

- **The structural predictions hold closely.**
  - **GOAL:** ρ = ρ0 within 0.014 at both target sizes. A goal ends as if it had not been pushed.
  - **DWA and DWB:** ρ = 1 − ρ0 within 0.007. A double well ends as if it had started on the other side.
- **The matched noise:** σ_B = 0.375 at G = 0.6 and 0.728 at G = 1.5.
- **Two failures.**
  - **DWA(0.6):** ρ = 0.355, against the predicted [0.38, 0.52]. I overestimated how often a weak double well hops.
  - **DWA(1.5):** K_s = 0.647, against ≥ 0.85. I ignored that dense small pushes add variance. That causes occasional crossings, which a double well keeps, so small pushes partly see the landscape after all.

**Part B,** produced by `PartB()` with the rule in Part A3:

| G | source | N | trials n | calibrated ρ | K_s | verdict: predicted p, 99 % interval of 20 | label: predicted p, 99 % interval of 20 |
|---|---|---|---|---|---|---|---|
| 0.6 | GOAL | 800 | 70 | 0.647 | 0.93 | "returns" p = 0.585, [6, 17] | "goal" p = 0.555, [5, 17] |
| 0.6 | GOAL | 1600 | 140 | 0.647 | 0.93 | "returns" p = 0.923, [15, 20] | "goal" p = 0.877, [13, 20] |
| 0.6 | MOOD | 800 | 58 | 0.174 | 0.00 | "stays" p = 1.000, [19, 20] | "passive" p = 0.950, [16, 20] |
| 0.6 | MOOD | 1600 | 117 | 0.174 | 0.00 | "stays" p = 1.000, [20, 20] | "passive" p = 0.950, [16, 20] |
| 0.6 | SPRING | 800 | 66 | 0.492 | 0.92 | "neither" p = 0.963, [16, 20] | "regulated" p = 0.915, [14, 20] |
| 0.6 | SPRING | 1600 | 131 | 0.492 | 0.92 | "neither" p = 0.961, [16, 20] | "regulated" p = 0.913, [14, 20] |
| 0.6 | DEVICE | 800 | 50 | 0.220 | 0.00 | "stays" p = 0.983, [18, 20] | "passive" p = 0.950, [16, 20] |
| 0.6 | DEVICE | 1600 | 100 | 0.220 | 0.00 | "stays" p = 1.000, [20, 20] | "passive" p = 0.950, [16, 20] |
| 0.6 | DWA | 800 | 73 | 0.355 | 0.70 | "stays" p = 0.653, [7, 18] | "landscape" p = 0.621, [7, 18] |
| 0.6 | DWA | 1600 | 146 | 0.355 | 0.70 | "stays" p = 0.931, [15, 20] | "landscape" p = 0.885, [13, 20] |
| 0.6 | DWB | 800 | 74 | 0.330 | 0.68 | "stays" p = 0.781, [10, 20] | "landscape" p = 0.742, [9, 19] |
| 0.6 | DWB | 1600 | 147 | 0.330 | 0.68 | "stays" p = 0.981, [17, 20] | "landscape" p = 0.932, [15, 20] |
| 1.5 | GOAL | 800 | 80 | 0.768 | 0.92 | "returns" p = 0.999, [19, 20] | "goal" p = 0.949, [16, 20] |
| 1.5 | GOAL | 1600 | 160 | 0.768 | 0.92 | "returns" p = 1.000, [20, 20] | "goal" p = 0.950, [16, 20] |
| 1.5 | MOOD | 800 | 70 | 0.100 | −0.01 | "stays" p = 1.000, [20, 20] | "passive" p = 0.950, [16, 20] |
| 1.5 | MOOD | 1600 | 141 | 0.100 | −0.01 | "stays" p = 1.000, [20, 20] | "passive" p = 0.950, [16, 20] |
| 1.5 | SPRING | 800 | 66 | 0.499 | 0.92 | "neither" p = 0.964, [17, 20] | "regulated" p = 0.916, [15, 20] |
| 1.5 | SPRING | 1600 | 131 | 0.499 | 0.92 | "neither" p = 0.964, [17, 20] | "regulated" p = 0.916, [15, 20] |
| 1.5 | DEVICE | 800 | 50 | 0.223 | 0.00 | "stays" p = 0.981, [17, 20] | "passive" p = 0.950, [16, 20] |
| 1.5 | DEVICE | 1600 | 100 | 0.223 | 0.00 | "stays" p = 1.000, [20, 20] | "passive" p = 0.950, [16, 20] |
| 1.5 | DWA | 800 | 80 | 0.011 | 0.65 | "stays" p = 1.000, [20, 20] | no prediction (K_s between 0.10 and 0.65) |
| 1.5 | DWA | 1600 | 160 | 0.011 | 0.65 | "stays" p = 1.000, [20, 20] | no prediction (K_s between 0.10 and 0.65) |
| 1.5 | DWB | 800 | 76 | 0.225 | 0.59 | "stays" p = 0.998, [19, 20] | no prediction (K_s between 0.10 and 0.65) |
| 1.5 | DWB | 1600 | 153 | 0.225 | 0.59 | "stays" p = 1.000, [20, 20] | no prediction (K_s between 0.10 and 0.65) |

**An unchanged headline is now at risk.** H2 is still as registered, but K_s for DWB(1.5) is 0.587 and for DWA(1.5) 0.647, close to the 0.5 threshold. So H2, "K_s ≥ 0.5 in ≥ 18/20 for DWA" and "≥ 14/20 for DWB", may fail on seed spread alone.

## What this test can and cannot show

- **It can show** that a push across the boundary separates "the attractor follows the position" (a landscape) from "the attractor ignores the position" (an attractor of its own), where observation and small pushes cannot.
- **It cannot show whose attractor it is.** An agent's own goal and an *external* moving attractor both ignore the position; think of a ball in a bowl that someone moves.
  - Telling those apart needs an intervention on the attractor's carrier, or evidence of what the entity spends to get back.
  - Neither is in this family.
- **It is a simulation.** The sources are built to differ in exactly this way. What can fail is the following:
  - my analytic account (Part A1);
  - the observer's procedure, which must work without knowing G (b and P are estimated from data);
  - the finite-data behaviour (Parts A2 and B).

## Post-run corrections (2026-11-22, about 11:25 UTC)

No prediction, threshold or interval was changed. Two things were corrected:
- **The timestamps** of the amendment, calibration v1 and v2, and Part B were made exact from the file write times. Before, they were within a minute.
- **The Part A1 count on calibration v2** was miscounted as "20 of 22". It is 28 of 30: 30 checks, with 2 failures.
