# Test V2b: verdicts (2026-11-22)

The predictions were registered at 04:47 UTC (`virtualization2b_predictions.md`), the estimators were validated (`virtualization2b_validation.txt`), and the main run started at 04:49 and took 474 s.

**Files:** `virtualization2b_results.txt`, `virtualization2b_perseed.csv` and `Virtualization2b.cs`.

## In one paragraph

**Pushing the entity separates a goal from a mood, which observation provably cannot.**
- GOAL and MOOD share one law when unpushed, and both read "agent" from observation (B2 ✓).
- Under randomized pushes, GOAL undoes about 94 % of a push within 6 steps, and MOOD about 0 %, in 20/20 seeds at N ≥ 800 (B5 ✓).

**The full four-way readout failed, though.** The hidden-memory test M₂ = I(y_t ; y_{t−2} | y_{t−1}) never detected the hidden target (B4 ✗). As a result:
- GOAL was read as "regulated" (spring-like) in 20/20;
- MOOD was read as "passive" in 18–20/20 (B6 ✗).

As implemented, the readout cannot tell a goal from a spring, or a mood from a passive device.

## Why lag 2 is blind here (diagnostic, not a re-score)

On one 200,000-step GOAL series:
- the lag-2 partial autocorrelation is 0.083, i.e. M₂ ≈ 0.0035 nats in Gaussian terms;
- the lag-1 autocorrelation is 0.82.

The hidden target (±0.6, persistence 0.97) moves the set point slowly, and its effect on y_t given y_{t−1} is only (1 − a)·g = 0.24 against noise 0.4. Most of the hidden state's trace lies in the *long* past, not at lag 2. At 0.0035 nats the test has almost no power: validation (B1b) detected even 0.047 nats in only 9/20 runs at N = 800.

I never computed M₂'s true value before the run. That was the design error.

## Verdicts

| | Result | |
|---|---|---|
| B1a false positives of the M₂ test (white noise, AR(1)) | 3/100 and 1/100 | ✓ |
| B1b AR(2) estimate; detection | 0.039 vs 0.047 ✓; detected 9/20 (needed ≥ 15) | **✗** |
| B1c β₁ ≈ 1 | 1.009 and 1.007 | ✓ |
| B2 GOAL vs MOOD indistinguishable by observation | ΔM₂ = 0.007; both "agent" 20/20 | ✓ |
| B3 lag-1 memory calls the spring an "agent" | 20/20 | ✓ (V2/V2E limitation confirmed) |
| B4 M₂ flags GOAL and MOOD; not SPRING and DEVICE | 0/20, 2/20 / 0/20, 0/20 | **✗** for GOAL and MOOD |
| B5 compensation index separates them | all 8 cells 20/20 | ✓ |
| B6 four-way labels | SPRING and DEVICE 20/20; GOAL 0/20; MOOD 2/20 and 0/20 | **✗** |
| B7 hidden states need more data | 0/40 vs 32/40 | ✓, but vacuous: GOAL and MOOD never pass |

## Consequences and next step

- **For Part 1.** Heider's question is answered in the toy: a goal is told from a mood by intervention, not by observation. Compensation alone is not a goal, though: SPRING compensates too.
- **The next test should be a registered follow-up (V2b-2), with a new prediction.** Its hidden-memory axis should look at the longer past, for instance I(y_t ; mean of y_{t−2…t−21} | y_{t−1}), which is still 0 for any first-order Markov source.
  - **Run it on the same generators**, and compute its true value *before* the run.
  - **Push-based alternative:** check whether the level the source returns to after a push varies with its history. A goal's set point moves; a spring's does not.

## References checked

- Runge, J. (2018). *Proceedings of AISTATS 2018*, PMLR 84, 938–947. Its local permutation uses nearest neighbours; this test used blocks of 4, a simpler stand-in.
- Rosenblueth, A., Wiener, N. & Bigelow, J. (1943). Behavior, purpose and teleology. *Philosophy of Science* 10(1), 18–24.
