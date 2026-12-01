# Test V2E: verdicts (2026-11-22)

The predictions were registered at 04:20 UTC (`virtualization2E_predictions.md`), the estimator was validated at 04:21 (`virtualization2E_validation.txt`), and the main run started at 04:22 and took 1,130 s.

**Files:**
- `virtualization2E_results.txt`: per-cell results and automatic scoring;
- `virtualization2E_perseed.csv`: 840 rows;
- `Virtualization2E.cs`: the code.

## In one paragraph

The readout's two axes can be measured **without any model**:
- **controllability:** C = I(u_t ; y₁_t | past);
- **own memory:** M = I(y₁_t ; past | u_t).

Both are estimated by kNN directly from the data. This model-free readout reproduces V2's labels for all six sources and matches the analytic identity C = −½ ln(1 − R²). On a new source, it is right where V2's readout is wrong. SYMTOOL is a direction-blind tool (y₁ = u² − 1 + noise): fully controlled by my action, with no states of its own. V2's Gaussian-HMM readout labels it **"mixed" in 20/20 seeds at every N ≥ 400**, inventing 2–5 "own states" out of the curve's nonlinearity. The model-free readout labels it **"extension" in 19/20**.

**What this means for the readout.**
- **V2's L counts the pieces of a fitted model, not the entity's states.** It is reliable only when the model's linear-Gaussian assumptions hold.
- **The readout should therefore be defined by the information quantities**, with any model as one way to estimate them.

## Verdicts

| | Prediction | Result | Verdict |
|---|---|---|---|
| E1a | estimator within ±0.08 nats of the known answer, 5 cases, N = 800 and 1600 | 4 of 5 cases pass. **Strong dependence (true 1.614) reads 1.266 and 1.374** | **✗** |
| E1b | surrogate false positives ≤ 5 % on the null | 1/100 | ✓ |
| E2a | SELF median C at N = 1600 within ±0.10 of 1.629; TOOL within ±0.10 of 0.805 | 1.544; 0.789 | ✓ |
| E2b | MIXED median C in [0.85, 1.10] | 0.901 | ✓ |
| E2c | per seed, \|C − (−½ ln(1 − R²_u,HMM))\| < 0.15 in ≥ 18/20, SELF and TOOL, N ≥ 800 | 19, 20, 20, 20 | ✓ |
| E3 | the six V2 sources correct in ≥ 18/20 at N = 800 and 1600 | 12 of 12 cells; lowest 19/20 | ✓ |
| E4a | SYMTOOL linear R² < 0.05 in 20/20 at N ≥ 800 [D] | **19/20 at N = 800** (seed 16: 0.0525); 20/20 at 1600 | **✗** |
| E4b | SYMTOOL model-free "extension" ≥ 18/20 at N ≥ 800; median C ≥ 0.85 at N = 1600 | 19/20 and 19/20; 1.113 | ✓ |
| E4c | V2's HMM readout labels SYMTOOL "extension" in ≤ 10/20 at N ≥ 800 (a low-confidence guess) | 0/20 and 0/20; "mixed" in 20/20 | ✓ |
| E5 | at N = 50, sources with own states correct less often than sources without | 33/60 vs 57/60 | ✓ |
| E6 | C(SELF) > C(TOOL) paired, 20/20 at every N (built in) | 20/20 at every N | ✓ |
| — | the re-run HMM reproduces V2's label counts exactly | 36 of 36 cells | ✓ |

**Two predictions failed, and both failures are about my error bars, not about the readout.**
- **E1a** registered a ±0.08 tolerance the estimator cannot meet when dependence is strong.
  - The kNN estimators need sample sizes that grow exponentially with the true information (Gao, Ver Steeg & Galstyan 2015).
  - In V2E, SELF fared better than the validation case, probably because its two conditioning variables are nearly redundant (y₁ ≈ u), which effectively lowers the dimension. This explanation is not checked.
  - SYMTOOL's estimate (1.113 at N = 1600) sits well below its true value, 1.439, which was checked by numerical integration and Monte Carlo.
  - **The labels are unaffected.** The thresholds (0.35 and 0.11 nats) lie far below where the bias matters. Absolute values above about 1 nat should be read as lower bounds.
- **E4a** turned a population fact (Cov(u, u²) = 0) into a claim about every sample. Sample R² for this heavy-tailed product has a long tail, and one seed in 20 reached 0.0525.

## Further observations (not predicted, exploratory)

1. **The model-free readout sees own states with less data than the HMM.** The memory test needs no choice of the number of states.

   | | N = 50 | N = 100 |
   |---|---|---|
   | AGENT, model-free | 16/20 | 20/20 |
   | AGENT, HMM | 5/20 | 13/20 |
   | STICKY, model-free | 10/20 | 18/20 |
   | STICKY, HMM | 5/20 | 11/20 |

   MIXED is about equal: 7 vs 6 at N = 50, and 15 vs 16 at N = 100.
2. **The false-positive rate for own states is 2.9 %** (14 of 480 tests on memoryless sources), against a nominal 2 % for p ≤ 1/50. That is about 1.4 binomial standard deviations high. All five model-free misses at N ≥ 800 are of this kind: SELF 2, DEVICE 1 and SYMTOOL 2, across both N.
3. **Resolution comes from data here too.** The estimate of C rises with N toward its true value: SELF reads 0.875 at N = 50 and 1.544 at 1600. This is V2's gradient, now in the measurement itself.
4. **Unconditional linear R² misreads MIXED** (0.37 at N ≥ 800, below the 0.5 threshold). Conditioning on the entity's own past restores it: C = 0.90 nats, equivalent to R² ≈ 0.83. This is why controllability has to be measured *given* the entity's own state, as V2 does within states and V2E does through the past.

## What is built in, and what is not shown

- **The thresholds** are V2's, translated through the Gaussian identity. **SYMTOOL** was designed to break a linear-Gaussian model; a Gaussian HMM with nonlinear emissions would likely not fail on it. The claim is narrower: a readout defined by a model inherits that model's blind spots, and one defined by information quantities does not.
- **C is not empowerment.** C is the information my *actual* action policy (u ~ N(0, 1)) carries. Empowerment is the maximum over policies. The two coincide for a linear-Gaussian channel with a power constraint; for SYMTOOL, empowerment is at least 1.44 nats.
- **What lag 1 cannot see**, as registered: a delayed tool would read as "agent", and longer memory is seen only through its lag-1 trace. The full ε-transducer would condition on the whole input history.
- **Same data generator.** V2E reuses V2's generator, so the robustness of V2R (a changed world) is not re-tested here.

## Consequences

- **For Part 1.**
  - §6 lists "a nonlinear tool" as a stronger check of the readout. V2E ran it: the readout *as implemented* fails it, and the readout *as defined by information* passes.
  - §9's list of new contributions should also cite the prior work on the controllability axis: empowerment (Klyubin et al. 2005) and infant contingency detection (Bahrick & Watson 1985). (The source is my private notes.)
- **For the next tests.**
  - V2b (goal vs mood) should use the model-free axes, plus a compensation index under perturbation.
  - V3 (the self-hub) can use M on the agent's own parts.
