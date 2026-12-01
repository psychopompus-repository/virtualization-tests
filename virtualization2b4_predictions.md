# Test V2b-4: whose attractor (an own goal vs an external carrier): predictions

**Part A was recorded 2026-11-22 at 13:17 UTC (file write time 13:17:04), before any V2b-4 code was written or run.** Part B (numeric intervals for the main run) is computed from the calibration by the rule fixed in Part A3, and appended before the main run.

## Why this test

V2b-3 showed that a push across the boundary separates an attractor of the entity's own from a landscape (a double well), where watching and small pushes cannot. Its verdicts left one question open: **whose attractor is it?**

An agent's own goal and an *external* moving attractor both ignore the entity's position. Think of a ball in a bowl that someone moves. Push the ball across, and it returns, exactly as a goal-directed entity does. Telling the two apart needs an intervention on the attractor's *carrier*: move the candidate carrier and see whether the entity's end state moves with it.

This is the fourth rung of the ladder: watch → push a little → push across a seen boundary → **intervene on a candidate carrier.**

## Design (fixed here)

**Common parts.** Targets ±G with G ∈ {0.6, 1.5}; relaxation a = 0.6; noise σ = 0.4; a switching variable flips with probability 0.03 per step (Stay = 0.97). Each source has a visible world variable c, the *candidate carrier*, that the observer sees and can clamp.

**Sources.**
- **GOAL (own target, visible sign).** The target g is internal and switches on its own. The world shows a sign of it: c_t = g_t (think of the direction an animal faces). y_{t+1} = g_t + a·(y_t − g_t) + σe_t + p_t.
- **BOWL (external carrier).** The target is the bowl, an external variable c that switches on its own. y_{t+1} = c_t + a·(y_t − c_t) + σe_t + p_t.
  - **For the same seed, GOAL and BOWL consume the same random numbers in the same order.** Their y and c series are therefore *identical, number for number*, until the first clamp. No readout of watching or pushing the entity can separate them, not just the readouts used so far.
- **SHARED (half own, half external).** An own target g and an external c, independent, each switching on its own. The target is (g_t + c_t)/2.
- **DWB (landscape control).** V2b-3's double well with matched switching: target G·sgn(y_t), noise σ_B = 0.375201 at G = 0.6 and 0.727885 at G = 1.5 (V2b-3 calibration v2). The visible c_t = G·sgn(y_t) shows which side it is on.

**Phases, per run** (T = 4N + 1):
1. **Observation,** [0, N): no interventions.
2. **Crossing pushes,** [N, 2N): as V2b-3's primary readout. Every 10 steps, p_t = −sgn(y_t)·P with boundary b = 0 (the family's centre of symmetry, V2b-3 Amendment 1) and P = 2·median|y| over the observation phase.
3. **Carrier trials,** [2N, 4N): a trial starts every 20 steps (N/10 trials), in consecutive pairs. Each pair has one **clamp** and one **sham** trial, in random order, drawn from a schedule generator separate from the system's noise (seeded identically for GOAL and BOWL).
   - **Clamp.** At the onset t, with s = sgn(c_t), the observer holds c at −s·Q for steps t … t+9, where Q = median|c| over the observation phase.
     - For BOWL and SHARED this moves the bowl, which afterwards continues its own switching from where it was put.
     - For GOAL and DWB it overwrites the visible sign for those steps. The goal g, or the position, is untouched.
   - **Sham.** Nothing is done; the same quantities are recorded. Sham trials are the concurrent, randomized control.
   - Ten free steps follow each trial window.

Nothing in the observer's procedure uses G, the source's identity or its parameters. The boundary b = 0 uses the family's known symmetry, as in V2b-3. The small-push phase of V2b-3 is dropped: this family has no passive sources, so that rung has nothing to separate.

**Readouts.**
- **ν** = sgn(Σ_{t<N} c_t·y_t), the observed direction of association. +1 if the entity sits on the candidate's side.
- **A hit** is a trial whose entity ends where the clamp points: sgn(y_{t+10}) = −ν·s. **φ_c** is the hit rate in clamp trials, **φ_s** in sham trials (the natural rate).
- **ψ_s** is the fraction of sham trials in which the candidate itself ends on the other side, sgn(c_{t+9}) = −s.
- **Carrier verdict** (on the n_c clamp trials, against ½):
  - "follows" if P(Bin(n_c, ½) ≥ hits) ≤ 0.02;
  - "ignores" if P(Bin(n_c, ½) ≤ hits) ≤ 0.02;
  - "neither" otherwise.
- **Causal contrast:** a one-sided Fisher exact test of clamp hits against sham hits. "Effect" if p ≤ 0.02.
- **Carrier share** λ̂ = [mean D_y(clamp) − mean D_y(sham)] / [mean D_c(clamp) − mean D_c(sham)], with
  - D_y = −ν·s·(y_{t+10} − y_t), the entity's displacement toward the side the clamp points to;
  - D_c = −s·(c_{t+9} − c_t), the candidate's displacement, with c_t its natural value at onset.

  It is the fraction of the candidate's forced displacement that reaches the entity's end state: a Wald (instrumental-variable) ratio with the randomized clamp as the instrument. A full carrier gives about 1, a non-carrier 0.
- **Crossing verdict and ρ0:** as V2b-3 (returns / stays / neither; b = 0).

**Labels.**

| crossing \ carrier | follows | ignores | neither |
|---|---|---|---|
| returns | external | own | unclassified |
| stays | unclassified | landscape | unclassified |
| neither | unclassified | unclassified | unclassified |

**Expected labels:**
- GOAL: own;
- BOWL: external;
- SHARED: external by this binary rule, while its share should say ½ (see H6);
- DWB: landscape.

**Main run.** G = 0.6 and 1.5; N = 50, 100, 200, 400, 800, 1600; 20 seeds per cell. Seeds are 600,000,000 and above, disjoint from every earlier test (all below 20,000,000) and from the calibration (1,600,000,000 and above). GOAL and BOWL share seeds by design.

## Part A1: analytic expectations, scored against the calibration

These come from the two-state approximation and the linear filter y_t = (1 − a)·Σ_j a^j·target_{t−1−j}, worked out before any simulation. With m = 1 − 2·0.03 = 0.94:
- **The candidate's natural switching** over the 9 steps from onset to t+9: ψ_s = (1 − m⁹)/2 = 0.2135.
- **A non-carrier's hit rate is its natural rate:** the clamp changes nothing, so φ_c = φ_s.
  - GOAL: about P(g ends on the other side) = 0.2135, less a lag correction (a flip in the last step has not yet moved y), plus noise crossings at G = 0.6 (within-basin sd 0.5, so 11.5 % on the wrong side). That gives about 0.20 at G = 1.5 and 0.27 at G = 0.6.
  - DWB: φ = 1 − ρ0, the double well's own side switching: 0.223 at G = 1.5 and 0.337 at G = 0.6 (V2b-3 calibration).
- **A full carrier's hit rate** is the probability that y ends on the clamped side after ten steps toward it: Φ(0.989·G/0.5), which is 0.9987 at G = 1.5 and 0.88 at G = 0.6.
- **The share.** For BOWL, E[s·y_t] = (1 − a)·m/(1 − m·a)·G = 0.862·G. The clamp moves y by 1.851·G on average, a sham trial by 0.231·G. The candidate moves by 2·G and 0.427·G. So **λ_BOWL = 1.620/1.573 = 1.030**, a little above 1 because y lags c, both at onset and in sham trials. G cancels.
  - SHARED's target is linear in c with weight ½, so **λ_SHARED = λ_BOWL/2 = 0.515.**
  - GOAL and DWB: λ = 0.
- **SHARED's hit rates.** After a clamp, the target is −s·G when g is also on the clamped side (½) and 0 otherwise (a coin), so φ_c ≈ 0.75 at G = 1.5 and 0.68 at G = 0.6. Its natural rate is φ_s ≈ 0.36 and 0.39.

The checks:
- **A1. Natural switching:** ψ_s in [0.20, 0.23] for GOAL, BOWL and SHARED, at both G.
- **A2. GOAL:**
  - |φ_c − φ_s| ≤ 0.02;
  - φ_s in [0.17, 0.23] at G = 1.5 and [0.22, 0.31] at G = 0.6;
  - λ in [−0.03, 0.03].
- **A3. BOWL:**
  - φ_c ≥ 0.995 at G = 1.5 and in [0.85, 0.91] at G = 0.6;
  - |φ_s − GOAL's φ_s| ≤ 0.02;
  - λ in [0.98, 1.08] at both G.
- **A4. SHARED:**
  - φ_c in [0.68, 0.78] at G = 1.5 and [0.62, 0.72] at G = 0.6;
  - φ_s in [0.31, 0.40] at G = 1.5 and [0.35, 0.44] at G = 0.6;
  - λ in [0.47, 0.56] at both G.
- **A5. DWB:**
  - |φ_c − φ_s| ≤ 0.02;
  - φ_s in [0.19, 0.26] at G = 1.5 and [0.30, 0.38] at G = 0.6;
  - λ in [−0.03, 0.03];
  - |ρ0 − GOAL's ρ0| ≤ 0.02 (the V2b-3 matching carries over).
- **A6. The crossing rung (V2b-3's law, replicated):**
  - GOAL: |ρ − ρ0| ≤ 0.03;
  - DWB: |ρ − (1 − ρ0)| ≤ 0.03;
  - SHARED at G = 1.5: ρ in [0.55, 0.70]. When its target is 0, a crossing push lands on a coin flip, which pulls ρ toward ½. No prediction at G = 0.6.

## Part A2: headline predictions for the main run (fixed now, independent of the calibration)

- **H1. The carrier clamp separates own from external.** At G = 1.5, N = 800 and 1600: GOAL "ignores" in ≥ 18/20; BOWL "follows" in ≥ 18/20.
- **H2. Nothing before the clamp separates them** (true by construction, checked in the run). For every seed and cell, GOAL's and BOWL's y series are bit-identical over [0, 2N). So every observational statistic and every crossing verdict is the same.
- **H3. Labels.** At G = 1.5, N = 1600: GOAL "own" ≥ 17/20; BOWL "external" ≥ 18/20; DWB "landscape" ≥ 17/20.
- **H4. No false carriers and no false owners.** Taking the worst cell over the six N, for each G:
  - GOAL and DWB get "follows" in ≤ 1/20;
  - BOWL gets "ignores" in ≤ 1/20;
  - GOAL and DWB get a causal "effect" in ≤ 3/20.
- **H5. The share.** At G = 1.5, N = 1600:
  - BOWL λ̂ ≥ 0.75 in ≥ 18/20;
  - SHARED λ̂ in [0.25, 0.75] in ≥ 18/20;
  - GOAL and DWB λ̂ ≤ 0.25 in ≥ 18/20.
- **H6. The binary verdict cannot see a half carrier.** At G = 1.5, N = 1600, SHARED gets "follows" in ≥ 15/20. The binary verdict then treats it like BOWL; only the share separates them.
- **H7. A weak attractor is harder.** At N = 400, GOAL "ignores" in fewer seeds at G = 0.6 than at G = 1.5.
- **H8. Sanity check, true by construction.** At N ≤ 100 there are at most 5 clamp trials. The smallest binomial p is then 1/32 > 0.02, so no seed gets "follows" or "ignores".

## Part A3: the rule for Part B (fixed now; applied mechanically to the calibration)

1. **Population values** (scored against Part A1): 8 runs with N = 50,000 per source and G, pooled.
2. **Verdict frequencies:** for each source, G and N in {800, 1600}, 400 replicates of the full main-run procedure on calibration seeds. Each replicate gives a carrier verdict, a label and a causal-contrast result.
3. **What is predicted:** p̂ = the replicate frequency of
   - the most frequent carrier verdict;
   - the most frequent label;
   - a causal "effect".
4. **What is scored:** a check passes if the main-run count out of 20 falls inside the 99 % central interval of Bin(20, p̂).

That makes 48 checks. About 0.5 failures are expected by chance, a little more because p̂ itself has a standard error of up to 0.025.

## What this test can and cannot show

- **It can show** that intervening on a candidate carrier separates an attractor that the candidate carries from one it does not. Watching and pushing the entity cannot do this; for GOAL and BOWL they see the same numbers.
- **"Own" means "not carried by any candidate I tested."** GOAL is the same system as a bowl moved by something the observer cannot reach, with c as that bowl's visible shadow. An observer can only rule out carriers it can intervene on, just as, in V2b-3, it could only push across a boundary it had seen crossed.
- **It cannot show who produces the pull.** BOWL is also exactly an agent that follows c with a proportional pull. The carrier clamp locates the attractor; it does not say whether the entity or the world does the pulling.
  - That needs an intervention on the *mechanism*: change how the world responds to the entity and see whether its policy adapts (Kenton et al. 2023).
  - Or a measure of what the entity spends to get back. An entity that cancels a *sustained* push completely must carry an internal model of that push (the internal model principle of control theory, Francis & Wonham 1976 ○ not yet checked). A passive bowl cannot do this.
  - This is the candidate for V2b-5.
- **It is a simulation.** The sources are built to differ in exactly this way. What can fail is the following:
  - my analytic account (Part A1);
  - the observer's procedure, which must work without knowing G (Q and ν are estimated from data);
  - the finite-data behaviour (Parts A2 and B).

## Calibration (finished 13:21:06 UTC) and Part B (appended by 13:22 UTC, before the main run)

**Calibration** is in `virtualization2b4_calibration.txt`, `virtualization2b4_calibration.csv` (population values) and `virtualization2b4_calibration_freq.csv` (replicate frequencies). The code needed one fix before it ran: a field named `p` clashed with `P` in PowerShell, so it was renamed `pu`. A smoke test on seed 12345 then confirmed the clamp mechanics and the GOAL/BOWL identity. Nothing in the design changed.

**Part A1: all 37 checks pass.**
- **The share, as derived:** BOWL λ = 1.030 and 1.029 (analytic 1.030); SHARED 0.511 and 0.515 (analytic 0.515); GOAL and DWB within 0.012 of 0.
- **A non-carrier's hit rate is its natural rate:** |φ_c − φ_s| ≤ 0.004 for GOAL and DWB.
- **A full carrier:** BOWL φ_c = 0.9985 at G = 1.5 and 0.877 at G = 0.6 (analytic 0.9987 and 0.88).
- **V2b-3's crossing law replicates:** GOAL ρ = ρ0 within 0.013; DWB ρ = 1 − ρ0 within 0.012.

**Part B,** produced by `PartB()` with the rule in Part A3:

| G | source | N | carrier verdict: p, 99 % interval of 20 | label: p, interval | causal effect: p, interval |
|---|---|---|---|---|---|
| 0.6 | GOAL | 800 | "ignores" p = 0.883, [13, 20] | "own" p = 0.528, [5, 16] | p = 0.008, [0, 2] |
| 0.6 | GOAL | 1600 | "ignores" p = 0.995, [19, 20] | "own" p = 0.913, [14, 20] | p = 0.013, [0, 2] |
| 0.6 | BOWL | 800 | "follows" p = 1.000, [20, 20] | "external" p = 0.613, [7, 17] | p = 1.000, [20, 20] |
| 0.6 | BOWL | 1600 | "follows" p = 1.000, [20, 20] | "external" p = 0.918, [15, 20] | p = 1.000, [20, 20] |
| 0.6 | SHARED | 800 | "follows" p = 0.685, [8, 19] | "unclassified" p = 0.933, [15, 20] | p = 0.685, [8, 19] |
| 0.6 | SHARED | 1600 | "follows" p = 0.938, [15, 20] | "unclassified" p = 0.830, [12, 20] | p = 0.975, [17, 20] |
| 0.6 | DWB | 800 | "neither" p = 0.538, [5, 16] | "unclassified" p = 0.623, [7, 18] | p = 0.015, [0, 2] |
| 0.6 | DWB | 1600 | "ignores" p = 0.798, [11, 20] | "landscape" p = 0.783, [11, 20] | p = 0.010, [0, 2] |
| 1.5 | GOAL | 800 | "ignores" p = 0.983, [18, 20] | "own" p = 0.978, [17, 20] | p = 0.015, [0, 2] |
| 1.5 | GOAL | 1600 | "ignores" p = 1.000, [20, 20] | "own" p = 1.000, [20, 20] | p = 0.020, [0, 3] |
| 1.5 | BOWL | 800 | "follows" p = 1.000, [20, 20] | "external" p = 0.995, [19, 20] | p = 1.000, [20, 20] |
| 1.5 | BOWL | 1600 | "follows" p = 1.000, [20, 20] | "external" p = 1.000, [20, 20] | p = 1.000, [20, 20] |
| 1.5 | SHARED | 800 | "follows" p = 0.940, [15, 20] | "unclassified" p = 0.610, [7, 17] | p = 0.968, [17, 20] |
| 1.5 | SHARED | 1600 | "follows" p = 1.000, [20, 20] | "external" p = 0.683, [8, 18] | p = 1.000, [20, 20] |
| 1.5 | DWB | 800 | "ignores" p = 0.958, [16, 20] | "landscape" p = 0.958, [16, 20] | p = 0.008, [0, 2] |
| 1.5 | DWB | 1600 | "ignores" p = 1.000, [20, 20] | "landscape" p = 1.000, [20, 20] | p = 0.015, [0, 2] |

**A risk in the rule, stated before the run.** Fifteen checks have p̂ = 400/400 and so the interval [20, 20]: a single miss fails them. 400/400 is consistent with a true p as low as about 0.993, and at that value 20/20 has probability 0.86. So these checks carry more than the nominal 1 % chance of failing. The rule is kept as registered.

**What the calibration already says about the open questions** (no prediction changed):
- **SHARED's label is mostly decided by the crossing rung, not the carrier rung.** Its carrier verdict is "follows" in 94–100 % of replicates at G = 1.5. But a crossing push often lands it on a target of 0, so its crossing verdict is often "neither", and then it is "unclassified". At G = 1.5, N = 1600 it is "external" in 68 %.
- **A weak landscape needs more data.** At G = 0.6, DWB's carrier verdict is mostly "neither" at N = 800. Its natural switching, 0.33, sits close to ½, so "ignores" needs many trials.
