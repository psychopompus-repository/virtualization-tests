# Test V2b-3: verdicts (2026-11-22)

**Timeline (UTC; file times):**

| Step | Time |
|---|---|
| Part A predictions | 11:10, before any code |
| Calibration v1 | 11:14. It found a design flaw. |
| Amendment 1 | 11:15 |
| Calibration v2 | 11:16:11 |
| Part B appended | 11:16:46 |
| Main run | 11:16–11:21, 276 s, both readouts on the same seeds |

**Files** (all `virtualization2b3_*`):
- `_predictions.md` (Parts A and B and the amendment);
- `_calibration_v1.txt`/`.csv` and `_calibration_v2.txt`, plus `_calibration.csv` (v2);
- `_results.txt`;
- `_perseed_G0.6/1.5.csv` and `_perseed_median_G0.6/1.5.csv`;
- the code, `Virtualization2b3.cs`, which uses `Virtualization2b.cs`.

## Result

**A push across the boundary separates a goal from a double-well object, where observation and small pushes cannot.**

**Primary readout** (boundary at the centre of symmetry, Amendment 1):
- **Part A2: all 44 headline checks pass.**
- **Part B: all 44 interval checks pass,** against about 0.5 failures expected by chance.

At target size G = 1.5, N ≥ 800:

| | crossing push | small pushes K_s | observation M_W flagged | label |
|---|---|---|---|---|
| GOAL | "returns" 20/20 | 0.90–0.91 | 1–3/20 | "goal" 20/20 |
| DWA (same noise) | "stays" 20/20 | 0.64–0.67 | 0/20 | "landscape" 20/20 |
| DWB (matched switching) | "stays" 20/20 | 0.56–0.57 | 1–2/20 | "landscape" 14–17/20 |

- **The DWB labels are limited by K_s, not by the crossing axis.** Its K_s falls below 0.5 in 3–6 seeds, which makes those seeds "unclassified".
- **There are no false goals anywhere.** DWA, DWB, MOOD and DEVICE get "goal" in 0/20 in every cell. SPRING's worst cell is 1/20.
- **A weak target (G = 0.6) needs more data.** GOAL "returns" in 12/20 at N = 800 and 17/20 at N = 1600. DWA and DWB "stay" in 15–17/20 at N = 800 and 20/20 at N = 1600. All counts are inside the Part B intervals.
- **With little data, a goal reads as a spring.** At N ≤ 400 with G = 0.6, GOAL gets "regulated" in 18–20/20: there are too few trials to reach p ≤ 0.02.

## The law behind it (Part A1; calibration v2, 30 checks, 28 pass)

The two-state account, written before any simulation, holds closely:
- **A goal ends as if it had not been pushed:** ρ = ρ0, within 0.014 at both G.
- **A double well ends as if it had started on the other side:** ρ = 1 − ρ0, within 0.007.
- **The spring has no sides:** ρ ≈ ρ0 ≈ 0.5.
- **Offsets are kept:** MOOD ρ = 0.10–0.17 and DEVICE ρ = 0.22.

That is Heider's equifinality in measurable form. **The readout asks whether the push changed where the entity ends up.** For a goal it did not; for a landscape it did, completely.

**Two absolute estimates failed:**
- **DWA(0.6) hops less than I estimated:** ρ = 0.355, against [0.38, 0.52].
- **Small pushes see the landscape partly** (DWA(1.5) K_s = 0.65, against ≥ 0.85). Dense pushes add variance, which causes occasional crossings, and the double well keeps them. **This corrects V2b-2's verdict that "both return after a small push"**: they mostly do, but at N ≥ 800 a double well's K_s is 0.56–0.70 against a goal's 0.90–0.95. That gap is a hint, not a criterion: a slower spring would also lower K_s.

## The design flaw found by calibration, and the secondary readout

**The boundary as first registered, the median of the observed positions, fails for a double well that rarely switches.** In a finite window the double well sits mostly in one basin, so the median lands inside it.

**In calibration v1:**
- it voided the σ_B matching, because side persistence became non-monotone in the noise;
- it mixed the DWA(1.5) runs.

**Amendment 1, made before the main run:**
- the matching and the primary readout use the centre of symmetry;
- the median readout is kept as registered;
- a new prediction was added: with the median, DWA(1.5) fails H1.

**The secondary readout (median boundary):** Part A2 29 pass, 3 fail.
- **The 3 failures are exactly DWA(1.5)**, as Amendment 1 predicted: "stays" 2/20, "regulated" 18/20.
- **Everything else holds,** including DWB "stays" 19–20/20 and GOAL "returns" 18/20.

**The lesson is practical and general:**
- **An observer can only push across a boundary it has seen crossed.**
- A double well that never left its basin reads as a spring, which is correct for what was observed, and it is never read as a goal.
- This makes the test's prerequisite explicit. The observer needs enough observation to have seen both basins *before* it intervenes.

## What this does and does not establish

**Established, in simulation,** a ladder of three readouts:

| Rung | Readout | What it can tell apart |
|---|---|---|
| 1 | observation | cannot see a switching goal's hidden target (V2b-2) |
| 2 | small pushes (K_s) | compensating vs passive (V2b) |
| 3 | crossing pushes (ρ vs ρ0) | an attractor of its own vs one read off the position (here) |

Each rung needs the one before it: the boundary has to be seen before it can be crossed.

**Not established:**
- **Whose attractor it is.** An agent's own goal and an external moving attractor (a bowl being moved) both ignore the position. Telling them apart needs an intervention on the attractor's carrier, or a measure of what the entity spends to get back.
- **Anything about real agents.** The sources were built to differ in exactly the tested way. What was tested is:
  - my analytic account;
  - an observer procedure that does not know G;
  - its behaviour at finite data.
- **Part B's 44/44 is near-replication,** with the same code and new seeds. It confirms that the finite-sample behaviour matches the binomial model, and nothing more.

## Next candidates

1. **V2b-4: whose attractor.** Add a "moving bowl" source, where the target is an external variable the observer can also push. Then ask whether intervening on the candidate carrier moves the end state.
2. **Fold V2E–V2b-3 into the thesis and Part 1 (EN + ES):**
   - the readout defined by information quantities;
   - the intervention ladder;
   - the "seen both basins" prerequisite;
   - the missing §9 prior work (empowerment, contingency detection).
