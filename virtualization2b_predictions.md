# Test V2b: goal versus mood, by intervention — predictions

**Recorded 2026-11-22 04:47 UTC, before any V2b code was written or run.**
The code is `Virtualization2b.cs`; the results will go in `virtualization2b_results.txt`.

## Question

Part 1 left this open: "whether a learner can tell a goal from a mood … Separating them requires interventions, not just observation."
- **Heider (1958):** a goal-directed agent reaches the same end by different means, so it compensates when perturbed.
- **My earlier notes:** recursive attractors "resist perturbation".

V2 read both a council of specialists and a hidden mood as "agent". V2b asks three things:
- (i) whether observation alone *can* separate a goal from a mood when the two are built to look identical;
- (ii) whether a push test separates them;
- (iii) whether compensation alone is enough. A spring also returns after a push.

## The four sources (none is moved by my ordinary action; all can be pushed)

**Shared hidden target.** g_t ∈ {−0.6, +0.6} keeps its value with probability 0.97 per step (V2's mood persistence). Noise ε ~ N(0, 1). The push p_t ~ N(0, 0.5²) is applied between t and t+1, only in the intervention phase.

| Source | Dynamics | Pushed |
|---|---|---|
| **GOAL** | x_{t+1} = g_t + 0.6 (x_t − g_t) + 0.4 ε_t + p_t, with y_t = x_t | it tracks a hidden, switching target and returns to it after a push |
| **MOOD** | m_{t+1} = g_t + 0.6 (m_t − g_t) + 0.4 ε_t (**the same law as GOAL**) and D_{t+1} = D_t + p_t, with y_t = m_t + D_t | it stays where it is pushed. Its hidden state keeps driving its movement but defends no end |
| **SPRING** | x_{t+1} = 0.6 x_t + 0.625 ε_t + p_t, with y_t = x_t | it returns to a *fixed* rest point. It compensates, but has no hidden state |
| **DEVICE** | y_t = 0.781 ε_t + D_t, with D as in MOOD | passive noise; it stays pushed |

The noise scales 0.625 and 0.781 give SPRING and DEVICE roughly the marginal variance of GOAL (0.6² + 0.4²/(1 − 0.6²) = 0.61).

**Two phases per seed.**
- An **observation phase** of N steps with no pushes; the observation-based axes are computed on it.
- An **intervention phase** of N further steps with pushes on every step; the compensation axis is computed on it.

**Data sizes.** N = 50, 100, 200, 400, 800, 1600 per phase, with 20 seeds.

## Measures, fixed before the run (all model-free)

- **M, lag-1 memory (V2E's axis, without u):** M = I(y_t ; y_{t−1}), by the KSG estimator (k = 4). Significance comes from 49 global permutations of y_{t−1} (p ≤ 0.02).
- **M₂, hidden memory, the new axis:** M₂ = I(y_t ; y_{t−2} | y_{t−1}), by the conditional KSG estimator (k = 4).
  - M₂ > 0 iff the movement is not first-order Markov, i.e. its past holds information about its future beyond the present position: the source has states the observer cannot see in the present.
  - Significance comes from 49 *local* permutations: y_{t−2} is shuffled within blocks of 4 consecutive points, after sorting by y_{t−1}, which approximates a conditional permutation (Runge 2018); p ≤ 0.02.
- **K, the compensation index.** β_k is the OLS slope of (y_{t+k} − y_t) on p_t over the intervention phase. K = 1 − β₆/β₁ is the fraction of a push undone after 6 steps. Because the pushes are randomized, β_k is the causal effect of a push.

**Readouts.**
- **Observation only, V2E-style:** memory (M) → "agent", none → "device". The sources are uncontrolled by construction.
- **V2b readout:** hidden memory (M₂) × compensation (K ≥ 0.5 compensates, K < 0.2 passive, otherwise unclassified):

| | compensates | passive |
|---|---|---|
| **hidden states** | **goal** | **mood** |
| **no hidden states** | **regulated** (spring, thermostat) | **passive** |

The expected labels are GOAL → goal, MOOD → mood, SPRING → regulated and DEVICE → passive.

## Analytic values [D]

- **Compensation.** GOAL and SPRING have β_k = 0.6^{k−1}, so K = 1 − 0.6⁵ = 0.922. MOOD and DEVICE have β_k = 1, so K = 0. All four have β₁ = 1.
- **Lag-1 memory.** SPRING's is M = −½ ln(1 − 0.36) = 0.223 nats. DEVICE's is 0. GOAL's and MOOD's are positive (not computed).
- **Hidden memory.** M₂ = 0 for SPRING (first-order Markov) and DEVICE. M₂ > 0 for GOAL and MOOD, whose value is not computed in advance.
- **GOAL and MOOD in the observation phase.** They have the *same* law, so no observational statistic can separate them.

## Predictions

**B1. Validation on known cases**, before the main run:
- (a) **False positives:** the local-permutation M₂ test flags at most 5/100 at N = 400, separately for white noise and for a Gaussian AR(1) process (φ = 0.6).
- (b) **Accuracy:** on a Gaussian AR(2) process with partial autocorrelation 0.3 at lag 2, the true M₂ is −½ ln(1 − 0.09) = 0.047 nats. The median estimate is within ±0.03 at N = 800, and the test detects it in ≥ 15/20 repetitions at N = 800.
- (c) **Push response:** on GOAL and MOOD, the median β₁ at N = 800 is within ±0.15 of 1.

**B2. Observation alone cannot separate GOAL from MOOD** [D, a consistency check]. At N = 1600 the median M₂ of the two differs by < 0.02 nats, and both read "agent" observationally in ≥ 18/20 seeds at N ≥ 800.

**B3. The observation-only (V2E-style) readout calls the spring an agent.** SPRING reads "agent" in ≥ 18/20 at N ≥ 800, because lag-1 memory counts inertia as an own state. This is a limitation of V2/V2E's axis, registered in advance.

**B4. Hidden memory separates states from inertia.** At N ≥ 800:
- M₂ is flagged for GOAL and MOOD in ≥ 18/20 seeds;
- M₂ is flagged for SPRING and DEVICE in ≤ 2/20.

**B5. The push test works.** At N ≥ 800, K ≥ 0.5 for GOAL and SPRING, and K < 0.2 for MOOD and DEVICE, each in ≥ 18/20 seeds.

**B6. The V2b readout gets all four right.** At N ≥ 800, each source gets its expected label (goal, mood, regulated, passive) in ≥ 18/20 seeds.

**B7. Resolution comes from data.** At N = 100, GOAL and MOOD together get their expected labels in fewer seeds than SPRING and DEVICE together. Hidden states need more data than inertia.

## What is built in, said in advance

- **The sources are designed:**
  - the observational identity of GOAL and MOOD is by construction;
  - the K values follow from the dynamics;
  - SPRING exists to show that compensation alone is not a goal.
- **The thresholds** (K: 0.5 and 0.2; p ≤ 0.02) are chosen by analogy with V2's, not tuned on V2b data.
- **What is tested** is whether model-free estimators recover these properties from finite data, and whether the three axes, used together, separate four cases that two axes cannot.

**Not tested:**
- **The "variable means" half of Heider's equifinality:** here a goal returns by the same dynamics, not by different routes;
- **agents whose goals respond to the push itself** (adaptive or adversarial ones);
- **anything beyond lag 2** (the hidden-state test sees only lag-2 information).

## References

- Heider, F. (1958). *The Psychology of Interpersonal Relations*. Wiley.
- Kraskov, A., Stögbauer, H. & Grassberger, P. (2004). Estimating mutual information. *Physical Review E* 69, 066138.
- Frenzel, S. & Pompe, B. (2007). Partial mutual information for coupling analysis of multivariate time series. *Physical Review Letters* 99, 204101.
- Runge, J. (2018). Conditional independence testing based on a nearest-neighbor estimator of conditional mutual information. *Proceedings of AISTATS 2018*, PMLR 84. (from memory; check before citing)
- Rosenblueth, A., Wiener, N. & Bigelow, J. (1943). Behavior, purpose and teleology. *Philosophy of Science* 10(1), 18–24. (from memory; the cybernetic definition of purpose as negative feedback; check before citing)
