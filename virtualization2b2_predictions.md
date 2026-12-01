# Test V2b-2: hidden memory from the longer past — predictions

**Recorded 2026-11-22, after the calibration (`virtualization2b2_calibration.txt`, on seeds disjoint from the main run) and before the main run.** The code is `Virtualization2b.cs` (`Calibrate`, `Run2`).

## Why this test

In V2b, the lag-2 hidden-memory test never detected GOAL's or MOOD's hidden target. A diagnostic put its true value at ≈ 0.0035 nats. The follow-up proposed in `virtualization2b_verdicts.md` was a long-past window:

M_W = I(y_t ; w_t | y_{t−1}), with w_t = the mean of y_{t−2} … y_{t−21}.

- **M_W is exactly 0 for any first-order Markov source** [D].
- **The hidden-state flag** uses 49 local permutations of w within blocks of 4 after sorting by y_{t−1}, with p ≤ 0.02.
- **The compensation axis K and the labels** are as in V2b.
- **Same data:** V2b's generators and seeds.

## What the calibration found (before these predictions)

| Target size G | GOAL true M_W (partial-correlation estimate) | MOOD | KSG at N = 8000, GOAL / MOOD medians |
|---|---|---|---|
| 0.6 (V2b) | 0.0053 nats | 0.0060 | 0.0105 / 0.0023 |
| 1.0 | 0.0014 | 0.0020 | 0.0028 / −0.0036 |
| 1.5 | 0.0001 | 0.0000 | 0.0060 / 0.0031 |

- **SPRING and DEVICE:** 0.0000, as derived.
- **False positives of the window test:** 2–5 per 100 at N = 400 and 800, on white noise and AR(1).

**Interpretation, stated before the run.** A larger target makes M_W *smaller*.
- **When the target is large,** the present position already shows which target is active, so the past adds nothing. The process is then close to a first-order Markov, double-well (bistable) system.
- **When the target is small,** it barely moves the next step: (1 − a)·g = 0.24 against noise 0.4.
- **Either way,** information beyond the present stays at or below about 0.01 nats.

With the validated power (0.047 nats was detected in 9/20 runs at N = 800), the window test should not detect it at N ≤ 1600.

## Predictions (main run: G = 0.6 as registered for V2b, and G = 1.5; N = 50 … 1600; 20 seeds)

- **C3. The window test does not find the hidden target.** GOAL's and MOOD's M_W is flagged in ≤ 5/20 seeds at N = 800 and 1600, for both G.
- **C4. No false alarms.** SPRING's and DEVICE's M_W is flagged in ≤ 3/20 at N = 800 and 1600. That allows for the calibrated rate of up to 5 %.
- **C5. The four-way readout still fails for goal and mood.** At N = 1600, GOAL gets "goal" and MOOD gets "mood" in ≤ 5/20 each. SPRING gets "regulated" and DEVICE "passive" in ≥ 18/20.
- **C6. GOAL and MOOD stay indistinguishable without pushes.** At N = 1600, their median M_W differ by < 0.02 nats.

## What this test can and cannot show

- **It can show that observational non-Markovianity is the wrong criterion for "has a goal of its own"** in this family: the goal's set point is either too faint to see or visible in the present, where it mimics a bistable physical system.
- **It cannot separate GOAL from a double-well system,** which has no goal. That needs an intervention that crosses the boundary between set points. Proposed as V2b-3: a large push across 0 sends a double-well system into the other basin, while a goal returns to *its own* target (Heider's equifinality).
