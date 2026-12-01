# Test V2E: the V2 readout without a model — predictions

**Recorded 2026-11-22 04:20 UTC, before any V2E code was written or run.**
Lead F1 of my private notes (connections, 2026-11-22). The code is `Virtualization2E.cs`; the results will go in `virtualization2E_results.txt`.

## Question

V2's readout reads two axes off a fitted Gaussian HMM:
- **controllability R²_u:** the occupancy-weighted squared correlation of u with y₁ inside each state;
- **own persistent states L:** state means of y₁ that differ by at least 0.75.

Can both axes be measured **without any model**, as information quantities estimated straight from the data? And do the two readouts disagree on a source that violates the HMM's linear-Gaussian assumption?

## Definitions, fixed before the run

**The data.** For each source and seed, V2E uses exactly the training sequence V2's HMM sees (same seed formula, `Virtualization2.Generate`). From it come the lag-1 points (u_t, y₁_t, y₁_{t−1}, u_{t−1}), t = 2…N, each coordinate z-scored. y₂ (the consequence) is not used: both axes concern the entity's own movement y₁.

**The two axes:**
- **Controllability, C = I(u_t ; y₁_t | y₁_{t−1}, u_{t−1}):** the information my current action carries about the entity's current movement, beyond what its last step already tells me.
- **Own memory, M = I(y₁_t ; y₁_{t−1}, u_{t−1} | u_t):** the information the entity's last step carries about its present movement, beyond my current action. M > 0 iff the input–output process has memory, i.e. its ε-transducer has more than one causal state (Barnett & Crutchfield 2015), as far as lag 1 can see.

**The estimator.** The Kraskov–Stögbauer–Grassberger estimator in its conditional form (Frenzel & Pompe 2007), with k = 4 and the max-norm. One joint k-nearest-neighbour pass in 4-D serves both C and M.

**The readout.** Its thresholds are V2's, translated by C = −½ ln(1 − R²):
- C ≥ ½ ln 2 = 0.347 nats ⇒ controlled (R² ≥ 0.5);
- C < −½ ln 0.8 = 0.112 nats ⇒ not controlled (R² < 0.2);
- in between ⇒ unclassified;
- own states ⇔ M exceeds all 49 surrogates, obtained by permuting the past block (y₁_{t−1}, u_{t−1}) against (u_t, y₁_t), so p ≤ 0.02.

The labels then follow V2's table: extension / mixed / device / agent.

**A new source, SYMTOOL**, a direction-blind tool such as a crank that charges either way: y₁ = u² − 1 + 0.2ε.
- My action fully drives it.
- It has no own states.
- Its effect is non-monotone, so the *linear* correlation between u and y₁ is zero in the population: Cov(u, u²) = E[u³] = 0.

**The design.**
- Sources: SELF, TOOL, AGENT, DEVICE, MIXED and STICKY (V2's parameters), plus SYMTOOL.
- Data: N = 50, 100, 200, 400, 800, 1600, with 20 seeds each.
- V2's HMM learner and readout are re-run on the same data (unchanged code), for paired comparison and to check that V2 reproduces.

## Analytic values, derived by hand before the run [D]

Within a state, y₁ = g·u + σε with u ~ N(0, 1), so C_within = −½ ln(1 − R²) = ½ ln(1 + g²/σ²).

| source | within-state R² | C_within (nats) |
|---|---|---|
| SELF (g = 1, σ = 0.2) | 0.9615 | 1.629 |
| TOOL (g = 0.8, σ = 0.4) | 0.80 | 0.805 |
| MIXED (g = 0.8, σ = 0.3) | 0.877 | 1.047 |
| AGENT, DEVICE, STICKY | 0 | 0 |

- **MIXED, with lag-1 conditioning:** the past identifies the mood only up to the 3 % switch chance, so C should fall a little below 1.047, by at most about H(switch) ≈ 0.14 nats.
- **SYMTOOL:** I(u; y₁) = h(y₁) − h(0.2ε) ≥ h(χ²₁) − h(0.2ε) = 0.784 + 0.190 = 0.974 nats. The exact value will be computed by numerical integration in the validation step and reported.

## Predictions

**E1. The estimator works on known answers** (validation step, run before the main run), on synthetic 4-D data with known C and M, 20 repetitions each:
- (a) at N = 800 and 1600, the median estimate is within ±0.08 nats of the true value in each case:
  - C = 0.830 (ρ = 0.9), with M = 0;
  - C = 1.614 (ρ = 0.98);
  - M = 0.337 (ρ = 0.7), with C = 0;
  - the null, C = M = 0;
  - a common-cause case where u_t and y₁_t share a past-dependent term, so the unconditional MI is positive but C = 0.
- (b) the surrogate test's false-positive rate on the null is ≤ 5 % over 100 repetitions at N = 200.

**E2. The identity holds on V2's own sources** [D → N]:
- (a) at N = 1600, median C for SELF is within ±0.10 nats of 1.629, and TOOL within ±0.10 of 0.805;
- (b) MIXED's median C lies in [0.85, 1.10];
- (c) paired per seed, for SELF and TOOL at N ≥ 800: |C − (−½ ln(1 − R²_u,HMM))| < 0.15 nats in ≥ 18/20 seeds.

**E3. The model-free readout reproduces V2.** At N = 800 and 1600, each of the six V2 sources gets its expected label in ≥ 18/20 seeds.

**E4. SYMTOOL separates the two readouts.** This is the decisive prediction.
- (a) The pooled linear R² of y₁ on u is < 0.05 in 20/20 seeds at N ≥ 800 [D: E[u³] = 0].
- (b) The model-free readout labels SYMTOOL "extension" in ≥ 18/20 seeds at N ≥ 800, with median C ≥ 0.85 nats at N = 1600.
- (c) **V2's HMM readout labels SYMTOOL "extension" in at most 10/20 seeds at N ≥ 800. This one is a low-confidence guess.** I expect the Gaussian HMM to cut the curve into linear pieces. Pieces with different y₁ means would read as own states ("mixed"), or a single state would show R² ≈ 0 ("device").

**E5. Resolution comes from data** (V2's ordering, model-free). At N = 50, the sources with own states (AGENT, MIXED, STICKY) get their expected label in fewer seeds, summed, than the sources without (SELF, TOOL, DEVICE).

**E6. Built-in.** C(SELF) > C(TOOL) in 20/20 paired seeds at every N. This follows from the design (g and σ), as V2.3 did.

**Reproduction check (not a prediction about V2E).** The re-run HMM labels for the six V2 sources should equal the counts in `virtualization2_results.txt` exactly. The code is deterministic per seed.

## What is built in, said in advance

- **Thresholds and settings.** The thresholds are V2's, translated through the Gaussian identity; nothing was tuned on V2E data. k = 4, lag 1 and 49 surrogates were fixed above.
- **E2 is a consistency check, not a discovery.** For linear-Gaussian sources the identity is exact, so E2 checks the estimator and the conditioning.
- **E4(a) is guaranteed by construction.** E4(b) and E4(c) are the real tests.

**What lag 1 cannot see.**
- **A tool with a delay:** y₁_t depending on u_{t−1} would read as "agent", because C uses only the current action. The full ε-transducer conditions on the whole input history. This case is not tested here.
- **Memory longer than one step:** it is detected only through its lag-1 trace.

## References

- Barnett, N. & Crutchfield, J. P. (2015). Computational mechanics of input–output processes: structured transformations and the ε-transducer. *Journal of Statistical Physics* 161, 404–451.
- Frenzel, S. & Pompe, B. (2007). Partial mutual information for coupling analysis of multivariate time series. *Physical Review Letters* 99, 204101. (from memory; check before citing)
- Kraskov, A., Stögbauer, H. & Grassberger, P. (2004). Estimating mutual information. *Physical Review E* 69, 066138. (from memory; check before citing)
- Klyubin, A. S., Polani, D. & Nehaniv, C. L. (2005). Empowerment: a universal agent-centric measure of control. *Proc. IEEE CEC 2005*, 128–135.
