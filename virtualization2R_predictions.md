# Predictions for V2R: robustness of the V2 readout (written before the code change and the run)

*Recorded 2026-11-21 by Claude, before changing the code or running anything. Milo's slots are blank on purpose.*

**Purpose.** V2's thresholds (R²_u ≥ 0.5 and < 0.2; the merge gap 0.75; the slope window [0.4, 1.2]) were chosen knowing the generating parameters. V2R keeps the learner, the readout and every threshold **frozen** and changes the world, to test whether the six labels were tuned to that one world.

## The changed world

Every number changes from V2. The structure (`virtualization2_predictions.md`) does not.

| Parameter | V2 | V2R |
|---|---|---|
| consequence slope β | 0.8 | 0.6 |
| consequence noise sd | 0.5 | 0.6 |
| context offsets m_c | ±1.2 | ±1.0 |
| SELF | y1 = u + N(0, 0.2²) | u + N(0, 0.3²) |
| TOOL | 0.8u + N(0, 0.4²) | 0.65u + N(0, 0.45²) |
| AGENT specialist actions w | (−1.5, 0, 1.5), sd 0.5 | (−1.0, 0, 1.0), sd 0.45 |
| DEVICE | N(0, 0.8²) | N(0, 1.0²) |
| MIXED | 0.8u + h + N(0, 0.3²), h = ±1.0 | 0.7u + h + N(0, 0.35²), h = ±0.8 |
| STICKY | h + N(0, 0.5²), h = ±1.0 | h + N(0, 0.45²), h = ±0.8 |
| mood stickiness, context stickiness | 0.97, 0.9 | unchanged |

**The expected values of R²_u** (population, within states) under V2R:

| SELF | TOOL | MIXED | AGENT, DEVICE, STICKY |
|---|---|---|---|
| 0.92 | 0.68 | 0.80 | 0 |

All lie on the same side of the frozen thresholds as in V2. Margins are smaller:
- **TOOL:** 0.68 against the 0.5 threshold.
- **AGENT:** specialist means 1.0 apart against the 0.75 merge gap.
- **The slope window:** β = 0.6 sits inside [0.4, 1.2] but nearer its lower edge.

## Runs
- **Data sizes:** N ∈ {200, 800, 1600}.
- **Seeds:** 20 per N per source.
- **Seeding:** a different seed formula from V2, so no seed is shared.
- **Everything else:** learner, selection and readout exactly as in V2.

## Predictions
- **V2R.1.** At N ≥ 800, SELF, TOOL, DEVICE, MIXED and STICKY each get their V2 label in ≥ 90 % of seeds.
- **V2R.2.** At N ≥ 800, AGENT is labelled agent in ≥ 80 % of seeds. It is the most at risk, because its specialists sit only 1.0 apart against the 0.75 merge gap.
- **V2R.3.** At N = 200, overall accuracy across the six sources is lower than V2's at N = 200 (119/120). The smaller separations need more data.
- **V2R.4.** Consequence coverage (every state's slope of y2 on y1 in [0.4, 1.2]) holds in ≥ 80 % of seeds at N ≥ 800 for every source. This is lower than V2's 90 % because β = 0.6 sits nearer the window's lower edge.

## What would count against the V2 readout
Any source below 70 % at N = 1600 would mean the V2 thresholds do not carry over to this world, and the article would have to say so.

Milo's predictions: ______

## Outcome (added after the run, 2026-11-21; raw output in `virtualization2R_results.txt`)

**The run.** One run, 20 seeds, as registered (585 s).

**Regression check.** Before it, V2 was re-run with 2 seeds after the code was parametrized. It reproduced the earlier 2-seed smoke output line for line (`v2_regression_check.txt`), so the change did not alter V2.

| | Prediction | Result | |
|---|---|---|---|
| V2R.1 | SELF, TOOL, DEVICE, MIXED and STICKY each keep their V2 label in ≥ 90 % of seeds at N ≥ 800 | N = 800: 20, 20, 18, 20, 20 out of 20. N = 1600: 20/20 for all five | ✓ (DEVICE exactly at 90 % at N = 800) |
| V2R.2 | AGENT labelled agent in ≥ 80 % of seeds at N ≥ 800 | 20/20 at 800 and at 1600 | ✓ |
| V2R.3 | accuracy at N = 200 below V2's 119/120 | 113/120: AGENT 14/20, TOOL 19/20, the rest 20/20 | ✓ |
| V2R.4 | consequence coverage in ≥ 80 % of seeds at N ≥ 800 for every source | AGENT **14/20 (70 %)** at 800 and **15/20 (75 %)** at 1600; all others ≥ 17/20 | ✗ |

**The "count against" criterion.** No source fell below 70 % on its *label* at N = 1600; every source was 20/20.

**What this says:**
- **The labels survive.** With the learner, selection, readout and every threshold frozen, a world with different numbers everywhere still gets all six labels right at N ≥ 800 (≥ 18/20 per source). So the V2 labels were not tuned to the V2 world.
- **Coverage does not hold up as well.** The consequence-coverage readout (the slope of y2 on y1 in every state) is less robust for AGENT. Its specialists are closer together and β is lower, so over-split states have distorted slopes. This is the same failure as V1.3. The labels do not depend on coverage, but any claim that "the consequence structure is recovered the same way for every source" needs this caveat.
