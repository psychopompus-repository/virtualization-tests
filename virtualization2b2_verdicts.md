# Test V2b-2: verdicts (2026-11-22)

**Timeline:**
- calibration (`virtualization2b2_calibration.txt`, on seeds disjoint from the main run);
- predictions (`virtualization2b2_predictions.md`);
- the main run at 07:25 UTC, 411 s, for target sizes G = 0.6 (V2b's) and G = 1.5.

**Files:** `virtualization2b2_results.txt`, `virtualization2b2_perseed_G0.6.csv`, `virtualization2b2_perseed_G1.5.csv` and `Virtualization2b.cs` (`Calibrate`, `Run2`).

## Result

**All 26 registered checks pass. The predictions were negative, and they held.**

A long-past window, M_W = I(y_t ; mean y_{t−2…t−21} | y_{t−1}), does not find a goal's hidden set point:
- **GOAL and MOOD** are flagged at the false-alarm rate: 0–2/20 at N = 800 and 1600, for both G;
- **SPRING and DEVICE** stay at 0–1/20;
- **without pushes,** GOAL and MOOD remain indistinguishable (median M_W within 0.005 nats).

**The labels are unchanged from V2b.** GOAL reads "regulated" and MOOD "passive" in 19–20/20. The push axis (K) still separates GOAL from MOOD perfectly.

## What was learned, and it came from the calibration rather than the run

**A stronger hidden target makes the past *less* informative.** The true M_W was 0.005 nats at G = 0.6, 0.002 at 1.0 and ≈ 0 at 1.5.
- **When the set point is faint,** it barely moves the next step.
- **When the set point is strong,** the present position already shows it. The process then becomes nearly first-order Markov: in effect a bistable (double-well) system that hops between two basins.

So **"information in the past beyond the present" (non-Markovianity) is the wrong observational criterion for "has a goal of its own"** in this family. At any strength, a goal with a switching set point looks either like noise or like physics.

This sharpens what an intervention has to do.
- **A small push** separates compensation from passivity: V2b's K.
- **It cannot separate a goal from a double-well object.** Both return after a small push.

## Next: V2b-3, a push across the boundary

- **The setup.** Add a DOUBLEWELL source, a bistable physical system: x_{t+1} = x_t + α(x_t − x_t³/c²) + noise, with wells at ±c. Use occasional *large* pushes that carry the entity across 0.
- **The prediction.**
  - **A double-well object settles in the basin it was pushed into.**
  - **GOAL returns to *its own* target,** because the set point is the agent's and not the landscape's.
  - **The readout axis:** the fraction of boundary-crossing pushes that are reversed.
- **Why it matters.** This is Heider's equifinality in its sharp form: the same end, whatever basin the agent is put in. It is also my earlier notes' "resists perturbation" made precise.
- **How to run it.** Register first. Compute the true reversal rates analytically or on disjoint seeds before the run.
