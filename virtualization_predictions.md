# Predictions for `Virtualization.cs`, test V1 (written before the code)

*Recorded 2026-11-21 by Claude, before writing or running the code. Milo's slots are blank on purpose.*

**Purpose.** Test thesis §3 (`Virtualization-thesis_2026-11-21.md`): an entity's virtualization grows from a single "trait" hub to a virtual council as data accumulate, with one fixed learning rule.

## World
- **The entity: a council with a hub.**
  - **Hidden context:** c_t ∈ {0..5}. It is a sticky Markov chain: it stays with probability 0.9, otherwise it jumps uniformly to one of the other five.
  - **Three specialists:** specialist k = ⌊c/2⌋ governs contexts 2k and 2k+1.
  - **The entity's action:** a_t ~ N(w_k, 0.5²), with w = (−1.5, 0, +1.5).
  - **The outcome:** o_t = m_c + β·a_t + N(0, 0.5²), with m_c = −1.2 for even c and +1.2 for odd c, and β = 0.8 in every context. The entity's own action enters every context, so it is the hub.
- **What the observer sees:** only (a_t, o_t). It never sees c_t or k.

## The learning rule (the same for every N, and later for every source)
- **Model:** a Gaussian HMM with k states and full 2×2 covariances, k ∈ {1, …, 8}.
- **Fitting:** Baum–Welch, 3 random restarts. Initial means are drawn from the data, initial covariances are the pooled covariance, the initial self-transition is 0.8, and there are at most 80 iterations (tolerance 1e-4 per step).
- **Selection:** the k with the best log-likelihood on a second, independent sequence of the same length from the same entity (a second encounter). BIC is reported alongside.
- **Data sizes and seeds:** N ∈ {25, 50, 100, 200, 400, 800, 1600, 3200}; 20 seeds per N.

## Measures
- **k\*:** the selected number of states.
- **Trait-compression cost:** held-out log-likelihood per step of the selected model minus that of k = 1.
- **Virtual specialists:** the number of distinct action means among the fitted states with occupancy ≥ 2 %. Sorted means are merged when the gap between them is < 0.75.
- **Virtual hub:** the per-state slope β̂_j = Σ_j[a,o] / Σ_j[a,a]. The hub is "recovered" if every state with occupancy ≥ 2 % has β̂_j ∈ [0.5, 1.1].

## Predictions
- **V1.1.** Median k\* = 1 at N = 25. Median k\* ≥ 3 at N ≥ 400. Median k\* = 6 at N ≥ 1600.
- **V1.2.** Median virtual specialists = 1 at N = 25, and = 3 at N ≥ 400 in ≥ 80 % of seeds.
- **V1.3.** The hub is visible at every resolution: recovered in ≥ 90 % of seeds at every N ≥ 100, including the seeds where k\* = 1. Reason: the action couples to the outcome in every context, so even the one-state "trait" model carries it. The council needs data; the hub does not.
- **V1.4.** The trait-compression cost grows with N and is ≥ 0.3 nats per step at N = 3200.

## Built in, said in advance
- **Mixture models.** That likelihood-based selection picks more components when there is more data is a standard property of mixture models. V1.1 and V1.4 mostly check that the toy behaves as intended.
- **What V1 adds:**
  - whether the selected structure is the council *with its hub*: specialists counted by action means, and β̂ in every state;
  - whether the hub can be read from a low-resolution virtualization before the council can (V1.3).
- **The limit.** This is a sufficiency demonstration for one learner and one world. It is not evidence about brains.

Milo's predictions: ______

## Outcome (added after the run, 2026-11-21; raw output in `virtualization_results.txt`)

**One deviation from the registered design.** The code skips any k with k(k + 4) > N, which caps k at 3 for N = 25 and at 5 for N = 50. *(Corrected 2026-11-21: this note first called k² + 4k − 1 "the parameter count". The model's true parameter count is k² + 5k − 1; the guard is simply k(k + 4) > N, as coded.)* I added that guard while writing the code, after the predictions but before any run. It affects only N ≤ 50.

**One run, 20 seeds, as registered otherwise** (about 30 s in total).

| | Prediction | Result | |
|---|---|---|---|
| V1.1 | median k\* = 1 at N = 25; ≥ 3 at N ≥ 400; = 6 at N ≥ 1600 | 1 (14/20 seeds pick k = 1); 6 already at N = 400; 6 at 800–3200 | ✓ (faster than predicted) |
| V1.2 | 1 virtual specialist at N = 25; 3 specialists in ≥ 80 % of seeds at N ≥ 400 | median 1 at N = 25; 3 in 18/20 at 400 and 20/20 at 800–3200 | ✓ |
| V1.3 | hub recovered in ≥ 90 % of seeds at every N ≥ 100, in the selected model and in the k = 1 model | selected model: 10/20, 13/20, 9/20 at N = 100, 200, 400; 18/20 at 800; 20/20 from 1600. k = 1 model: 15/20 at 100, 18/20 at 200, 20/20 from 400 | ✗ |
| V1.4 | trait-compression cost grows with N; ≥ 0.3 nats/step at N = 3200 | 0.000, 0.17, 0.72, 1.10, 1.29, 1.40, 1.45, 1.46 | ✓ |

**What V1.3's failure shows:**
- **Spurious states.** At intermediate N the selected model often includes an extra state with occupancy ≥ 2 % whose within-state slope is distorted (outside [0.5, 1.1]). The over-split council misreads the hub locally, and it settles only once the council is fully resolved (N ≥ 800).
- **The coarse model reads the hub first.** The one-state "trait" model reads the hub slope correctly earlier than the council is resolved: 15/20 at N = 100, when only 8/20 seeds have the 3 specialists. So the order the thesis predicted (hub before council) appears in the coarse model, but not at the registered threshold, and not in the selected model.

**Built in, found after the run.** In this world the context offsets m_c are independent of the specialist, so the pooled slope of o on a equals β in expectation. That is why the k = 1 model carries the hub. If the offsets were correlated with the specialists, the coarse model would mix the hub with the council. A variant with correlated offsets is needed before "the hub is readable at low resolution" can be claimed beyond this design.

**What this supports.** With one fixed learning rule, the virtualization of a council-with-hub entity goes from a single "trait" state (N = 25) to the full six-state council, grouped into three virtual specialists (N ≥ 400). The cost of staying at trait resolution then rises to about 1.46 nats per step. This is a sufficiency demonstration in one toy world **[N]**. It is the standard behaviour of mixture-model selection, plus the check that the selected structure is the entity's actual council.
