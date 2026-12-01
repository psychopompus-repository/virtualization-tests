# Predictions for `Virtualization2.cs`, test V2 (written before the code)

*Recorded 2026-11-21 by Claude, before writing or running the code. Milo's slots are blank on purpose.*

**Purpose.** Test thesis §2 (`Virtualization-thesis_2026-11-21.md`). One learner uses one model class, one learning rule and one readout, and meets different sources. Does the hub test, run on its virtualization V(e), sort the sources into self/tool, agent, device and mixed from the data alone?

## World

**Shared by every source:**
- **The learner's action.** At each step the learner emits an exploratory action u_t ~ N(0, 1), the same for every source. It always has this record of its own action.
- **The entity.** It emits a movement y1_t.
- **The consequence.** y2_t = m_c + β·y1_t + N(0, 0.5²), with β = 0.8:
  - **Hidden context:** c_t ∈ {0..5} follows a sticky Markov chain (stays with probability 0.9, otherwise jumps uniformly to one of the other five).
  - **Offset:** m_c = −1.2 for even c and +1.2 for odd c.

  The consequence structure is the same for every source.
- **What the learner sees:** x_t = (u_t, y1_t, y2_t). It never sees c or any other latent variable.

**How y1 is generated (the only difference between sources):**

| Source | y1_t |
|---|---|
| SELF (own body) | u_t + N(0, 0.2²) |
| TOOL | 0.8·u_t + N(0, 0.4²) |
| AGENT (a council with its own action as hub) | w_{⌊c/2⌋} + N(0, 0.5²), with w = (−1.5, 0, +1.5): specialist k governs contexts 2k and 2k+1, as in V1 |
| DEVICE | N(0, 0.8²), independent of everything |
| MIXED (a temperamental machine) | 0.8·u_t + h_z + N(0, 0.3²), where z is the machine's own sticky 2-state "mood" (stays with probability 0.97), h = ±1.0, independent of c |
| STICKY DEVICE (no goals; a persistent hidden offset) | h_z + N(0, 0.5²), with z as in MIXED, not driven by u |

## The learning rule (the same for every source)
- **Model:** a Gaussian HMM on x with full 3×3 covariances, k ∈ {1, …, 12}.
- **Size guard:** k is skipped when its parameter count k² + 8k − 1 exceeds N. This is registered here, unlike in V1. *(Note added 2026-11-21: the model's true parameter count is k² + 9k − 1. The guard as registered and coded uses k² + 8k − 1.)*
- **Fitting:** Baum–Welch, 3 random restarts, at most 80 iterations, tolerance 1e-4 per step.
- **Selection:** held-out log-likelihood on an independent second sequence of the same length.
- **Data sizes and seeds:** N ∈ {50, 100, 200, 400, 800, 1600}; 20 seeds per N per source.

## Readout: the hub test on V(e)

Only fitted states with occupancy ≥ 2 % are used.
- **Controllability by the learner, R²_u:** the occupancy-weighted mean, over fitted states, of the within-state R² of y1 on u.
- **Own persistent latent states, L:** the number of distinct y1 means among the fitted states. Sorted means are merged when the gap is < 0.75.
- **Consequence coverage:** every state's within-state slope of y2 on y1 lies in [0.4, 1.2].

**Classification:**

| | L = 1 | L ≥ 2 |
|---|---|---|
| R²_u ≥ 0.5 | **extension** (self or tool) | **mixed** |
| R²_u < 0.2 | **device** | **agent** |

Anything else is unclassified.

**Correct labels:**
- SELF and TOOL → extension;
- AGENT → agent;
- DEVICE → device;
- MIXED → mixed;
- STICKY DEVICE → agent. This is the predicted "anthropomorphic" reading; see V2.5.

## Predictions
- **V2.1.** At N ≥ 800, every source gets its label in ≥ 90 % of seeds.
- **V2.2, the low-data limit.** At N = 50, AGENT is read as device, and MIXED as extension, in ≥ 30 % of seeds each. The latent policy is not yet resolved, so the virtualization is the simpler thing.
- **V2.3.** R²_u(SELF) > R²_u(TOOL) in ≥ 95 % of paired seeds at N ≥ 200. The self is the most controllable virtualization, and a tool differs from it in degree, not in kind.
- **V2.4, one mechanism and one shared world.** Consequence coverage holds in ≥ 90 % of seeds at N ≥ 800 for all six sources. The consequence structure is virtualized the same way whatever the source of y1.
- **V2.5, anthropomorphism.** STICKY DEVICE is read as agent in ≥ 80 % of seeds at N ≥ 800, and as device in ≤ 50 % at N = 50.

## Built in, said in advance
- **The classification.** It follows from the readout once the HMM has recovered the generating structure. V2 checks that one fixed rule recovers that structure for all six sources from data alone, and how much data each source needs.
- **V2.5 is by construction.** The readout can't separate a goal-free persistent hidden state from a policy, so V2.5 is built in. Its point is the reason. Without the entity's action record, the only marker of another's agency is persistent latent structure in its outputs (predictive-processing article, Proposition 1: coverage alone cannot identify a self). A machine with hidden persistent states is therefore virtualized as an agent. That is where Waytz et al. (2010) find that people anthropomorphize.
- **The definition of agency.** "Persistent latent states that are not controlled by me" is my operational definition of the entity's own agency in this toy. It is not a general definition.
- **The limit.** Six sources, one learner, one world. This is a sufficiency demonstration, not evidence about brains.

Milo's predictions: ______

## Outcome (added after the run, 2026-11-21; raw output in `virtualization2_results.txt`)

One run, 20 seeds, exactly as registered (606 s). No deviations.

| | Prediction | Result | |
|---|---|---|---|
| V2.1 | every source correctly labelled in ≥ 90 % of seeds at N ≥ 800 | 20/20 for all six sources at 800 and at 1600 | ✓ |
| V2.2 | at N = 50, AGENT read as device in ≥ 30 % of seeds, MIXED read as extension in ≥ 30 % | AGENT: device 14/20 (70 %). MIXED: extension 10/20 (50 %), with 4 unclassified | ✓ |
| V2.3 | R²_u(SELF) > R²_u(TOOL) in ≥ 95 % of paired seeds at N ≥ 200 | 20/20 at every N (medians 0.96 vs 0.80) | ✓ |
| V2.4 | consequence coverage in ≥ 90 % of seeds at N ≥ 800 for all sources | 20/20 everywhere, except STICKY at N = 800 with 19/20 | ✓ |
| V2.5 | STICKY read as agent in ≥ 80 % of seeds at N ≥ 800, and as device in ≤ 50 % at N = 50 | agent 20/20 at 800 and 1600 ✓; but device in 15/20 (75 %) at N = 50 ✗ | ✗ (second half) |

**Why the second half of V2.5 failed.** It contradicted V2.2's own logic. With little data, STICKY's hidden states are not resolved, so it is read as what it looks like at low resolution: a device, the same as AGENT (14/20 device at N = 50). So the result agrees with the thesis (resolution comes from data), and the registered prediction was wrong.

**What V2 adds to V1:**
- **One learner, one rule, one readout, six labels.** From the data alone, at N ≥ 200, it sorts all six sources into the expected classes in ≥ 95 % of seeds (19/20 for STICKY at 200, 20/20 for the rest).
- **The self is a virtualization like the others.** It is the most controllable one (R²_u = 0.96). A tool differs from it in degree (0.80), not in kind.
- **The low-data limit of an agent is a device.** Agency appears in the virtualization only once there is enough data to resolve its persistent latent states: AGENT is read as agent in 5/20 seeds at N = 50, 13/20 at 100 and 20/20 at 200. Together with V1 (traits → council), this is one data-driven gradient: device → agent with traits → agent with a council.
- **Consequences are virtualized alike.** The consequence structure (y2 on y1) is recovered the same way for every source.

**Still built in, as said in advance:**
- **The labels follow from the readout.** The thresholds (0.5, 0.2, 0.75) were chosen knowing the generating parameters.
- **STICKY is read as agent by construction.** The readout can't tell a mood from a goal.

**The next test this points to (V2b, not run).** In Heider's sense, an agent reaches the same end by different means, so it compensates when perturbed. A device with a mood does not. If the learner perturbs y1, an AGENT whose specialists pursue goals should correct back, while STICKY should not. That would separate a goal from a mood, which is Orseau et al.'s criterion and needs interventions, not observation alone.
