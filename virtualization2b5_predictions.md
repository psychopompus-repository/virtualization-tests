# Test V2b-5: who does the pulling (a sustained load, and where the regulator sits): predictions

**Part A was recorded 2026-11-22 at 14:22 UTC (file write time 14:22:15), before any V2b-5 code was written or run.** Part B (numeric intervals for the main run) is computed from the calibration by the rule fixed in Part A3, and appended before the main run.

## Why this test

V2b-4 located the attractor: clamping a candidate carrier tells an attractor of the entity's own from one carried by something outside it. It left open **who produces the pull.** A ball in a moving bowl is also exactly an agent that follows the bowl with a proportional pull; the clamp cannot tell them apart.

The proposed handle is the **internal model principle** of control theory (Francis & Wonham 1976): a regulator that fully cancels a persistent disturbance must contain a model of that disturbance. A proportional pull, whether physical or an agent's, cannot do this. Under a sustained push it settles displaced by push/(1 − a). An entity with integral action cancels the push and ends where it would have ended without it: equifinality under a lasting change instead of a single push.

So the questions are:
1. **Does the entity carry a model of the disturbance?** It does if it cancels a sustained load.
2. **Where does that model sit?** Freeze the candidate carrier during the load and see whether the cancellation survives.

## Design (fixed here)

**Common parts.** A switching reference ±G with G ∈ {0.6, 1.5} that flips with probability 0.03 per step; relaxation a = 0.6; noise σ = 0.4. Each source has one visible variable c, the *candidate*, that the observer sees and can freeze or clamp.

**Two kinds of pull.**
- **Proportional (P):** y_{t+1} = m_t + a·(y_t − m_t) + σe_t + d_t, where m_t is the target and d_t the observer's load.
- **Integral (I):** the same, but the pull aims at m_t = ref_t + J_t, where J is an integrator updated by J_{t+1} = J_t + k·(ref_t − y_{t+1}), with k = 0.5. That is integral gain (1 − a)·k = 0.2 on y. Closed-loop poles are z² − 1.4z + 0.6 = 0, so |z| = 0.775. Under a constant load d it settles at y = ref with J = −d/(1 − a).

**Sources.**
- **GOAL (P, own target):** V2b-4's GOAL. Its own reference g; the visible c = g, a sign of it.
- **BOWL (P, outside target):** V2b-4's BOWL. A passive ball in a bowl that switches on its own; c is the bowl. It is also exactly an agent that follows c with a proportional pull.
- **SELFREG (I, own target, own regulator):** its own reference g and its own integrator. The visible c = g + J, where it aims: it visibly leans against a load.
- **HAND (I, outside target, outside regulator):** a passive ball in a bowl. The bowl is moved by a hidden outside regulator (a hand) with reference r and integrator J; the visible c = r + J is the bowl.
- **DOG (I, outside target, own regulator):** an agent with its own integrator that follows an outside reference, its owner; the visible c is the owner.

**Same seed, same numbers.** For the same seed, GOAL and BOWL draw the same random numbers in the same order, and so do SELFREG, HAND and DOG. So, up to the first freeze:
- GOAL ≡ BOWL and SELFREG ≡ HAND, in both y and c;
- DOG's y ≡ SELFREG's y (only DOG's visible candidate differs).

**Phases, per run** (T = 7N + 1):
1. **Observation,** [0, N): no interventions.
2. **Free loads,** [N, 3N): blocks of 40 steps. A load d = s_j·D is applied for steps t_j … t_j+19, then 20 free steps follow.
   - The signs s_j = ±1 are balanced in random pairs, drawn from a schedule generator separate from the system's noise (seeded identically within each pair or trio of sources).
   - D = median|y| over the observation phase.
3. **Frozen loads,** [3N, 5N): the same blocks, but the candidate is held at its onset value for the 20 load steps.
   - For BOWL the bowl's own switching is suspended. For HAND the bowl is held and the hand is blocked: its integrator is held too, an anti-windup choice fixed here. For DOG the owner stands still.
   - For GOAL and SELFREG the visible sign is overwritten; the entity is untouched.
4. **Plain clamps,** [5N, 7N): V2b-4's procedure, unchanged. Every 20 steps, in random pairs, either the candidate is held on the other side (at −sgn(c_t)·Q, Q = median|c|) for 10 steps, or nothing is done. For HAND the hand is blocked while the bowl is held.

Nothing in the observer's procedure uses G, the source's identity or its parameters. As before, sides are taken relative to 0, the family's centre of symmetry.

**Readouts, per load block** (y_pre = mean y over the 5 steps before onset):
- **Early displacement:** E_j = s_j·(mean y over steps t_j+1 … t_j+3 − y_pre)/D.
- **Late displacement:** L_j = s_j·(mean y over steps t_j+11 … t_j+20 − y_pre)/D.
- **Z_j = L_j − ½·E_j.** Negative means the entity removed more than half of its early displacement while the load was still on.
- **Load verdict** (separately for free and frozen blocks): a one-sample t-test of the Z_j against 0, exact Student t, two one-sided tests at p ≤ 0.02. "Cancels" if mean Z < 0, "keeps" if mean Z > 0, "neither" otherwise. No verdict with fewer than 10 blocks (N < 200).
- **The kept fraction** κ = mean L / mean E (descriptive).
- **The candidate's response to the load** (free blocks): Γc = mean of s_j·(mean c over t_j+11 … t_j+20 − mean c over the 5 steps before onset)/D.
- **The plain-clamp verdict and the share λ̂:** as V2b-4 ("follows" / "ignores" / "neither").

**Labels.**

| free load | frozen load | plain clamp | label |
|---|---|---|---|
| keeps | keeps | ignores | pulled, own target |
| keeps | keeps | follows | pulled, outside target |
| cancels | cancels | ignores | self-regulating, own target |
| cancels | cancels | follows | self-regulating, outside target |
| cancels | keeps | follows | regulated from outside |

Anything else is unclassified.

**Expected labels:**
- GOAL: pulled, own target;
- BOWL: pulled, outside target;
- SELFREG: self-regulating, own target;
- HAND: regulated from outside;
- DOG: self-regulating, outside target.

**Main run.** G = 0.6 and 1.5; N = 50, 100, 200, 400, 800, 1600; 20 seeds per cell. Seeds are 800,000,000 and above; calibration seeds are 1,000,000,000 and above (population) and 1,100,000,000 and above (replicates). All are disjoint from every earlier test.

## Part A1: analytic expectations, scored against the calibration

The sources are linear, so the expected block displacements are the deterministic step responses, in units of D. Switches of the reference and the noise average out, because the load sign is randomized.
- **P, response to a unit step:** e_k = (1 − a^k)/(1 − a). So E = (1 + 1.6 + 1.96)/3 = **1.52** and L = 2.5·(1 − mean_{k=11..20} 0.6^k) = **2.498**, giving κ ≈ 1.64.
- **I, by iterating e_{k+1} = 0.6·e_k + J̃_k + 1 with J̃_{k+1} = J̃_k − 0.2·e_{k+1}:**
  - e = 1, 1.4, 1.36, … so **E = 1.253**;
  - e_11 … e_20 = −0.179 … +0.010, so **L = −0.020** and κ ≈ 0.
  - The aim offset is J̃/(1 − a), with mean −0.990/0.4 over k = 11 … 20, so the visible lean is **Γc = −2.475** for SELFREG and HAND.
- **Frozen loads:**
  - HAND's ball relaxes proportionally toward the frozen bowl, so it gives the P values.
  - SELFREG and DOG are unaffected by the freeze, so they give the I values.
  - GOAL and BOWL give the P values.

The checks:
- **A1. P-type responses:** E in [1.42, 1.62] and L in [2.35, 2.65], at both G, for GOAL (free, frozen), BOWL (free, frozen) and HAND (frozen).
- **A2. I-type responses:** E in [1.15, 1.35] and L in [−0.15, 0.15], at both G, for SELFREG (free, frozen), HAND (free) and DOG (free, frozen).
- **A3. The candidate's response to the load:**
  - Γc in [−2.65, −2.30] for SELFREG and HAND;
  - |Γc| ≤ 0.10 for GOAL, BOWL and DOG.
- **A4. Plain clamps (V2b-4 replicated):**
  - λ in [−0.05, 0.05] for GOAL and SELFREG;
  - λ in [0.98, 1.08] for BOWL;
  - λ in [0.85, 1.25] for HAND and DOG. This range is wide because an integrator overshoots a moved reference.

That makes 60 checks.

## Part A2: headline predictions for the main run (fixed now, independent of the calibration)

- **H1. A sustained load separates regulating from pulled.** At G = 1.5, N = 800 and 1600, free loads:
  - GOAL and BOWL "keeps" in ≥ 18/20;
  - SELFREG, HAND and DOG "cancels" in ≥ 18/20.
- **H2. Identity, true by construction and checked in the run.** For every seed and cell, over [0, 3N):
  - GOAL ≡ BOWL (y and c);
  - SELFREG ≡ HAND (y and c);
  - DOG's y ≡ SELFREG's y.

  So watching, and loading without freezing, cannot separate the regulator from a sign of it, or a proportional agent from a ball.
- **H3. Freezing the candidate locates the regulator.** At G = 1.5, N = 1600, frozen loads:
  - HAND "keeps" in ≥ 18/20;
  - SELFREG and DOG "cancels" in ≥ 18/20;
  - GOAL and BOWL "keeps" in ≥ 18/20.
- **H4. Labels.** At G = 1.5, N = 1600, each source's expected label in ≥ 16/20 (5 checks).
- **H5. No false regulators and no false pulls.** Taking the worst cell over N ≥ 200, for each G:
  - GOAL and BOWL get "cancels" (free or frozen) in ≤ 1/20;
  - HAND frozen gets "cancels" in ≤ 1/20;
  - SELFREG, HAND and DOG free get "keeps" in ≤ 1/20.
- **H6. Watching the candidate is not enough.** At G = 1.5, N = 1600:
  - the candidate leans against the load (Γc ≤ −1.5) in ≥ 18/20 for both SELFREG and HAND, although it is the regulator only in HAND;
  - DOG's candidate stays put (|Γc| ≤ 0.5) in ≥ 18/20, although DOG cancels the load.
- **H7. Sanity check, true by construction.** At N ≤ 100 there are fewer than 10 blocks, so no seed gets a load verdict.

## Part A3: the rule for Part B (fixed now; applied mechanically to the calibration)

1. **Population values** (scored against Part A1): 8 runs with N = 50,000 per source and G, pooled over blocks.
2. **Verdict frequencies:** for each source, G and N in {800, 1600}, 400 replicates of the full main-run procedure on calibration seeds.
3. **What is predicted:** p̂ = the replicate frequency of
   - the most frequent free-load verdict;
   - the most frequent frozen-load verdict;
   - the most frequent label.
4. **What is scored:** a check passes if the main-run count out of 20 falls inside the 99 % central interval of Bin(20, p̂).

That makes 60 checks. About 0.6 failures are expected by chance, a little more because p̂ has a standard error of up to 0.025, and more where p̂ = 400/400 (see V2b-4's note on that rule).

## What this test can and cannot show

- **It can show** two things:
  - a sustained load separates entities that carry a model of the disturbance (they cancel it) from entities that are only pulled;
  - freezing a candidate during the load shows whether that model sits in the candidate.

  Watching, even watching the candidate lean against the load, cannot do the second: SELFREG and HAND are the same numbers until something is frozen.
- **"Pulled" covers both a ball and a proportional agent.** BOWL is exactly an agent following c with a proportional pull, and nothing in this family separates them, because they are the same equations. The test answers "who does the pulling" only for regulators. For a pure pull there is nothing in the behaviour to answer it with.
- **"Self-regulating" means "not removed by freezing any candidate I tested."** As with "own" in V2b-4, an observer can only locate a regulator in what it can freeze.
- **A load is not Kenton et al.'s mechanism intervention.** A sustained load is an added disturbance, not a change in how the entity's actions affect the world. An integrator cancels it without changing its control law. Whether an entity *adapts its policy* when its actions work differently (Kenton et al. 2023) needs adaptive sources and is not tested here.
- **The ½ threshold** in Z is set for first-order pulls, whose response only grows. A passive system with strong overshoot could fall below it.
- **It is a simulation.** The sources are built to differ in exactly this way. What can fail is the following:
  - my analytic account (Part A1);
  - the observer's procedure, which must work without knowing G or a (D, Q and ν are estimated from data);
  - the finite-data behaviour (Parts A2 and B).

## Calibration (run 14:25:15 UTC, 3 s) and Part B (appended by 14:26 UTC, before the main run)

**Calibration** is in `virtualization2b5_calibration.txt`, `virtualization2b5_calibration.csv` (population values) and `virtualization2b5_calibration_freq.csv` (replicate frequencies). Before the calibration, the code was compiled and smoke-tested on seed 4242:
- the pairs were bit-identical over [0, 3N);
- the frozen bowl held;
- the Student t CDF matched reference values.

Nothing in the design changed.

**Part A1: all 60 checks pass.**
- **Pulled sources** (GOAL, BOWL, HAND with its bowl frozen): E = 1.51–1.54 and L = 2.49–2.52, against the analytic 1.52 and 2.498. They keep the load: κ ≈ 1.64.
- **Regulating sources** (SELFREG, DOG, and HAND with its bowl free): E = 1.23–1.24 and L = −0.03 to −0.04, against the analytic 1.253 and −0.020. They cancel the load: κ ≈ −0.03.
  - **The small offset has a known cause.** The load signs come in balanced pairs, so the second block of each pair follows a block of the opposite sign. The integrator's slow tail from that block (about +0.03 of the load, 15–20 steps after it ends) sits in the pre-window. That shifts E and L by about −0.015 on average. The analytic account ignored this carry-over. Pulled sources have no such tail (0.6¹⁵ ≈ 0).
- **The lean:** Γc = −2.49 for SELFREG and HAND (analytic −2.475), and |Γc| ≤ 0.006 for the others.
- **Plain clamps:** λ = 0.00 ± 0.01 for GOAL and SELFREG, 1.03 for BOWL, and 0.98–1.03 for HAND and DOG.

**Part B,** produced by `PartB()` with the rule in Part A3:

| G | source | N | free load: p, 99 % interval of 20 | frozen load: p, interval | label: p, interval |
|---|---|---|---|---|---|
| 0.6 | GOAL | 800 | "keeps" p = 1.000, [20, 20] | "keeps" p = 1.000, [20, 20] | "pulled/own" p = 0.883, [13, 20] |
| 0.6 | GOAL | 1600 | "keeps" p = 1.000, [20, 20] | "keeps" p = 1.000, [20, 20] | "pulled/own" p = 0.988, [18, 20] |
| 0.6 | BOWL | 800 | "keeps" p = 1.000, [20, 20] | "keeps" p = 1.000, [20, 20] | "pulled/outside" p = 1.000, [20, 20] |
| 0.6 | BOWL | 1600 | "keeps" p = 1.000, [20, 20] | "keeps" p = 1.000, [20, 20] | "pulled/outside" p = 1.000, [20, 20] |
| 0.6 | SELFREG | 800 | "cancels" p = 0.958, [16, 20] | "cancels" p = 0.960, [16, 20] | "unclassified" p = 0.525, [5, 16] |
| 0.6 | SELFREG | 1600 | "cancels" p = 1.000, [20, 20] | "cancels" p = 0.998, [19, 20] | "self-regulating/own" p = 0.763, [10, 19] |
| 0.6 | HAND | 800 | "cancels" p = 0.958, [16, 20] | "keeps" p = 1.000, [20, 20] | "regulated from outside" p = 0.958, [16, 20] |
| 0.6 | HAND | 1600 | "cancels" p = 1.000, [20, 20] | "keeps" p = 1.000, [20, 20] | "regulated from outside" p = 1.000, [20, 20] |
| 0.6 | DOG | 800 | "cancels" p = 0.958, [16, 20] | "cancels" p = 1.000, [20, 20] | "self-regulating/outside" p = 0.958, [16, 20] |
| 0.6 | DOG | 1600 | "cancels" p = 1.000, [20, 20] | "cancels" p = 1.000, [20, 20] | "self-regulating/outside" p = 1.000, [20, 20] |
| 1.5 | GOAL | 800 | "keeps" p = 1.000, [20, 20] | "keeps" p = 1.000, [20, 20] | "pulled/own" p = 0.988, [18, 20] |
| 1.5 | GOAL | 1600 | "keeps" p = 1.000, [20, 20] | "keeps" p = 1.000, [20, 20] | "pulled/own" p = 1.000, [20, 20] |
| 1.5 | BOWL | 800 | "keeps" p = 1.000, [20, 20] | "keeps" p = 1.000, [20, 20] | "pulled/outside" p = 1.000, [20, 20] |
| 1.5 | BOWL | 1600 | "keeps" p = 1.000, [20, 20] | "keeps" p = 1.000, [20, 20] | "pulled/outside" p = 1.000, [20, 20] |
| 1.5 | SELFREG | 800 | "cancels" p = 0.973, [17, 20] | "cancels" p = 0.978, [17, 20] | "self-regulating/own" p = 0.933, [15, 20] |
| 1.5 | SELFREG | 1600 | "cancels" p = 1.000, [20, 20] | "cancels" p = 1.000, [20, 20] | "self-regulating/own" p = 1.000, [20, 20] |
| 1.5 | HAND | 800 | "cancels" p = 0.973, [17, 20] | "keeps" p = 1.000, [20, 20] | "regulated from outside" p = 0.973, [17, 20] |
| 1.5 | HAND | 1600 | "cancels" p = 1.000, [20, 20] | "keeps" p = 1.000, [20, 20] | "regulated from outside" p = 1.000, [20, 20] |
| 1.5 | DOG | 800 | "cancels" p = 0.973, [17, 20] | "cancels" p = 1.000, [20, 20] | "self-regulating/outside" p = 0.973, [17, 20] |
| 1.5 | DOG | 1600 | "cancels" p = 1.000, [20, 20] | "cancels" p = 1.000, [20, 20] | "self-regulating/outside" p = 1.000, [20, 20] |

**A risk in the rule, stated before the run.** 41 of the 60 checks have p̂ = 400/400 and so the interval [20, 20]: a single miss fails them.
- **Most of these are effectively certain.** The pulled sources' "keeps" has t ≈ 9–14 in single seeds.
- **Some are not certain.** The regulating sources at N = 1600 are only near-certain. If such a cell's true p were 0.9975, it would fail with probability 0.05.
- **So a failure or two in Part B would not, by itself, mean the model is wrong.** The rule is kept as registered.

**What the calibration already says** (no prediction changed):
- **Telling an own target from an outside one is the weak step for a regulator at G = 0.6.** SELFREG "ignores" the plain clamp in only 52 % (N = 800) and 76 % (N = 1600) of replicates, against GOAL's 88 % and 99 %. Its visible candidate is its aim, g + J, whose sign sometimes differs from its target's. Each trial's "other side" is therefore sometimes the side it is already heading to.
- **The load step itself is strong** at both G, because D scales with the observed spread.
