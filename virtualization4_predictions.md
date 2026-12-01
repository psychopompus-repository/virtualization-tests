# Predictions for `Virtualization4.cs`, test V4 parts (d) and (e) (written before the code)

*Recorded 2026-11-21 by Claude, before writing or running the code. Milo's slots are blank on purpose.*

**Purpose.** Test thesis v0.2 §5.3 and §5.4.
- **§5.3:** self-reference resolved by a fixed point instead of an unrolled tower.
- **§5.4:** exact self-prediction with feedback fails, a hidden part restores convergence, and self-description without feedback converges.

Parts (a)–(c) of the V4 design (fading along a tower) are not run here; the data-processing inequality guarantees them in expectation.

## V4d: fixed point against tower

**The learner.**
- **Each step:** it sees an input x_t ~ N(0, 1).
- **Its self-model:** a parameter θ that predicts its own output, m_t = θ·x_t.
- **Its output:** y_t = a·x_t + b·m_t + N(0, 0.3²), with a = 1. Its behaviour depends on its own self-prediction, so the self-model must model a system that contains it.

**The fixed point.** The self-consistent self-model is θ\* = a/(1 − b). It exists for b ≠ 1.

**Arm "single" (one self-referential model, constant memory).**
- **Updating:** θ is refitted every step by least squares of y on x, with exponential forgetting λ = 0.999. Its memory is two running sums.
- **Run length:** T = 5000 steps, starting at θ = 0.

**Arm "tower" (unrolled levels).**
- **Level 0:** θ₀ = 0 (no self-model).
- **Level k:** the regression of y on x, on N = 5000 fresh samples generated with m = θ_{k−1}·x. The tower keeps every level.

**Conditions and seeds.** b ∈ {0.5, 0.9, −0.5, −0.9, 1.1}, 20 seeds each.

**Predictions:**
- **V4d.1.** For |b| < 1, the single model's final relative error |θ_T − θ\*|/|θ\*| has a median ≤ 5 % in each condition.
- **V4d.2.** For b = 1.1 (no contraction), the single model diverges (|θ| > 100 before T) in ≥ 95 % of seeds.
- **V4d.3.** The tower's error at level k is close to |b|^k. The first level within 5 % of θ\* is k\* = ⌈ln 0.05 / ln|b|⌉, which is 5 for |b| = 0.5 and 29 for |b| = 0.9. This holds within ±1 level in ≥ 90 % of seeds. For b = 1.1 the tower's levels diverge too.
- **V4d.4.** The single model reaches V4d.1's accuracy with 2 stored numbers. The tower needs k\* stored levels for the same accuracy.

**Built in, said in advance.** θ_k = a + bθ_{k−1} is a Banach iteration, so V4d.1–V4d.3 follow from the contraction mapping theorem up to sampling noise. The run checks that *online learning with forgetting*, which is not the clean iteration, also finds the fixed point. It also shows the tower/fixed-point equivalence in numbers. That is a demonstration, not a discovery.

## V4e: forced opacity with binary self-prediction

**The setup.** The learner predicts its own next binary output y_t ∈ {0, 1}. Its record p̂ is the frequency of y = 1 with forgetting λ = 0.99, starting at 0.5.

**Arms.**
- **EXACT.** It predicts a definite output, m_t = 1 if p̂ ≥ 0.5, else 0. It then acts contrarily to its own prediction: y_t = 1 − m_t. This is the diagonal, "predict what I'll do, then do the opposite".
- **HIDDEN.** It predicts a probability p̂ and acts with a part it cannot see: y_t = 1 if u_t < 1 − p̂_t, with u_t ~ U(0, 1) hidden from the self-model. The behaviour is still contrarian on average.
- **NOFEEDBACK, the quine control.** It describes itself without feedback: y_t = 1 if u_t < 0.3, independent of the self-model. Both a definite predictor (majority) and a probability predictor are scored.

**Run length and seeds.** T = 5000 steps, 20 seeds.

**Predictions:**
- **V4e.1. EXACT.** The self-prediction is right in 0 % of steps in every seed: it never becomes consistent. p̂ does not settle: it stays within about 0.01 of 0.5 while the predicted output keeps flipping.
- **V4e.2. HIDDEN.** p̂ converges to the fixed point 0.5. The median |p̂_T − 0.5| is ≤ 0.05. The mean log score over the last 1000 steps is within 0.01 of ln 0.5 = −0.693, the best achievable given the hidden part.
- **V4e.3. NOFEEDBACK.** p̂ converges to 0.3 (median |p̂_T − 0.3| ≤ 0.05). The definite predictor's accuracy over the last 1000 steps is between 0.66 and 0.74: it predicts the majority output and is right about 70 % of the time, the best possible.

**Built in, said in advance.**
- **V4e.1** is the diagonal argument itself: negation has no fixed point (Lawvere). Its accuracy is 0 by construction.
- **V4e.2** shows the way out: once part of the self is hidden from the self-model and the model predicts only a distribution, a fixed point exists (p = 1 − p ⇒ p = ½), and learning finds it.
- **V4e.3** is the quine case: self-description without feedback converges.

None of this is new mathematics. What V4 contributes is the three cases side by side in one learner, as a concrete picture of §5.3 and §5.4.

**A note on the continuous case.** With continuous outputs, the contrarian case b = −1 *has* a fixed point (θ\* = a/2). Only the discrete, deterministic version has none. So hidden parts are forced specifically when self-predictions are definite and fed back. This was said before the run and is not one of the predictions.

Milo's predictions: ______

## Outcome (added after the run, 2026-11-21; raw output in `virtualization4_results.txt`)

One registered run, 20 seeds, exactly as designed (7 s in total). After it, one **exploratory** run, which was not pre-registered (see below).

| | Prediction | Result | |
|---|---|---|---|
| V4d.1 | single model's median relative error ≤ 5 % for every \|b\| < 1 | b = 0.5: 0.24 %; b = −0.5: 0.45 %; b = −0.9: 0.70 %; **b = 0.9: 27.9 %** | ✗ (fails for b = 0.9) |
| V4d.2 | b = 1.1: single model diverges (\|θ\| > 100) in ≥ 95 % of seeds within T = 5000 | 0/20 diverged within T | ✗ |
| V4d.3 | tower reaches 5 % at level k\* = ⌈ln 0.05/ln\|b\|⌉ ± 1 in ≥ 90 % of seeds; tower diverges for b = 1.1 | b = 0.5: 20/20; b = 0.9: 20/20; b = −0.5: 20/20; **b = −0.9: 2/20** (median 27, predicted 29); b = 1.1 tower diverged 20/20 | ✗ (fails for b = −0.9) |
| V4d.4 | the single model matches V4d.1 accuracy with 2 stored numbers; the tower needs k\* levels | true where V4d.1 held; not for b = 0.9 within T. **The comparison was not at equal data** (see below) | partial |
| V4e.1 | EXACT: self-prediction right in 0 % of steps; p̂ stays within about 0.01 of 0.5 while the prediction flips | 0.0 % in every seed; \|p̂ − 0.5\| ≤ 0.0025 (median of maxima); the predicted output flipped at every step (4999 flips per run) | ✓ (by construction) |
| V4e.2 | HIDDEN: median \|p̂_T − 0.5\| ≤ 0.05; log score within 0.01 of ln 0.5 | 0.027 (max 0.060); −0.6969 vs −0.6931 | ✓ |
| V4e.3 | NOFEEDBACK: median \|p̂_T − 0.3\| ≤ 0.05; definite-predictor accuracy 0.66–0.74 | 0.016; 0.699 (range 0.670–0.724) | ✓ |

### Exploratory follow-up (not pre-registered; added after seeing V4d.1 and V4d.2 fail)

The single model was run longer: 20 seeds, new seed formula, T ∈ {5000, 20 000, 100 000}.

| b | T = 5000 | T = 20 000 | T = 100 000 |
|---|---|---|---|
| 0.5 | 0.2 % error | 0.0 % | 0.0 % |
| 0.9 | 30.5 % | 6.5 % (1/20 seeds diverged) | **0.0 %** (median θ = 10.004) |
| 1.1 | 1/20 diverged | 19/20 diverged | **20/20 diverged**, running away from θ\* = −10 towards +∞ |

### What the failures show

**1. Critical slowing near b = 1.** The failures of V4d.1 and V4d.2 come from the *speed* of the online self-model, not from its fixed point.
- **The speed.** With forgetting λ, an online self-model moves towards its fixed point at a rate of about (1 − λ)(1 − b) per step. That is 5 × 10⁻⁴ for b = 0.5, but only 10⁻⁴ for b = 0.9.
- **Strong self-feedback.** Near b = 1 the self-model settles very slowly. Past b = 1 it runs away just as slowly. One seed at b = 0.9 even blew up by T = 20 000, so near the edge noise can tip it over.
- **Status.** This rate is a post-hoc reading. The rate formula is a standard linearization, not checked here beyond these runs. **[H]**, supported by the exploratory runs.
- **For the thesis:** a self-model's own feedback strength sets how fast its fixed point is reached, and whether it exists at all. **[A]** to rumination stays an analogy.

**2. The tower at b = −0.9.**
- **What happened.** θ\* = 0.526 is small, so per-level sampling noise (about 1.8 % of θ\*) is large relative to the 5 % band, and the tower entered the band early (median level 27).
- **What was wrong.** The prediction ignored sampling noise relative to θ\*. The |b|^k law itself held for the other three conditions.

**3. The comparison was not fair on data.**
- **The cost.** Each tower level used 5000 fresh samples, so reaching k\* = 29 cost 145 000 samples. The single model used 5000 in total, and about 100 000 for b = 0.9.
- **What survives.** "Constant memory" (2 numbers against k\* levels) is true.
- **What does not.** A claim about equal *data* efficiency is not supported and must not be made from this run.

**4. V4e confirms §5.4's picture, built in as said.**
- **EXACT** self-prediction with feedback never becomes consistent.
- **HIDDEN:** with a hidden part and a distributional self-model, it converges to the fixed point ½.
- **NOFEEDBACK:** self-description without feedback converges to the truth.
