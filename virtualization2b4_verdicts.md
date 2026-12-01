# Test V2b-4: verdicts (2026-11-22)

**Timeline (UTC; file times):**

| Step | Time |
|---|---|
| Part A predictions | 13:17:04, before any code |
| Code and smoke test | after 13:17. One rename was needed before the code ran (a field `p` clashed with `P` in PowerShell). |
| Calibration | 13:21:06 (1 s) |
| Part B appended | by 13:22:03 |
| Main run | 13:22:10, under 1 s |

**Files** (all `virtualization2b4_*`):
- `_predictions.md` (Parts A and B);
- `_calibration.txt`, `_calibration.csv` (population values) and `_calibration_freq.csv` (400-replicate frequencies);
- `_results.txt`;
- `_perseed_G0.6.csv` and `_perseed_G1.5.csv`;
- the code, `Virtualization2b4.cs` (standalone).

## Result

**Intervening on a candidate carrier separates an attractor of the entity's own from one carried by something outside it.** Watching the entity and pushing it cannot do this: for GOAL and BOWL they see the same numbers.

**Every registered check passes:**
- Part A1 (analytic): 37 of 37.
- Part A2 (headline): 25 of 25.
- Part B (intervals): 48 of 48, against about 0.5 failures expected by chance.

At target size G = 1.5, N ≥ 800:

| | watching and pushing the entity | crossing push | carrier clamp | share λ̂ (median) | label |
|---|---|---|---|---|---|
| GOAL (own goal, visible sign) | identical to BOWL, number for number | "returns" 20/20 | "ignores" 20/20 | 0.02–0.03 | "own" 20/20 |
| BOWL (moving bowl) | identical to GOAL | "returns" 20/20 | "follows" 20/20 | 1.03–1.04 | "external" 20/20 |
| SHARED (half own, half external) | | "returns" 7–13/20 | "follows" 19–20/20 | 0.50 | "external" 7–13/20, else "unclassified" |
| DWB (double well) | | "stays" 20/20 | "ignores" 19–20/20 | −0.06 to 0.07 | "landscape" 19–20/20 |

- **The identity is exact.** In all 240 GOAL/BOWL seed pairs, the entity's path and the candidate's path over [0, 2N) are bit-identical. No observational statistic and no push on the entity can separate them; this holds for any readout, not just the ones used here.
- **No false carriers and no false owners.**
  - GOAL and DWB get "follows" in 0/20 in every cell.
  - BOWL gets "ignores" in 0/20 in every cell.
  - The causal contrast (clamp against sham) gives a false "effect" in at most 2/20 (DWB, G = 1.5, N = 400).
- **The share is graded and accurate.**
  - SHARED's median λ̂ is 0.50 at G = 1.5. It falls in (0.25, 0.75) in 20/20 seeds at N ≥ 800, and in 17/20 at G = 0.6.
  - The binary verdict cannot see a half carrier. SHARED "follows" in 20/20 at N = 1600, exactly like BOWL; only the share separates them (0.50 against 1.04). That was registered as H6.
- **Showing that a candidate is *not* the carrier takes more data than showing that it is.** At G = 1.5 with 10 clamp trials (N = 200), BOWL "follows" in 20/20 but GOAL "ignores" in only 11/20. A non-carrier's hit rate (about 0.2) sits much closer to ½ than a carrier's (about 1). This follows from the binomial model the calibration confirmed; it was not a separate prediction.
- **A weak attractor needs more data.** At G = 0.6:
  - GOAL "own" in 10/20 at N = 800 and 18/20 at N = 1600;
  - DWB "landscape" in 6/20 and 14/20;
  - BOWL "external" in 13/20 and 18/20.

  All of these counts are inside the Part B intervals. As in V2b-3, the crossing rung is what limits the labels at low data. The carrier clamp alone decides earlier.
- **The observer read the association backwards in one seed** with N ≥ 100 (SHARED, G = 0.6, N = 100, seed 15). Its carrier verdict was "neither", so no label was affected.

## The law behind it (Part A1; 37 checks, all pass)

The same idea as V2b-3's equifinality, one level up: **intervene on the candidate and ask whether the end state moved.**
- **A non-carrier's clamp changes nothing:** φ_c = φ_s within 0.004 for GOAL and DWB.
- **A full carrier takes the entity where the clamp points:** BOWL φ_c = 0.9985 at G = 1.5 and 0.877 at G = 0.6. The analytic values were 0.9987 and 0.88.
- **The share comes out as derived:**
  - BOWL λ = 1.03 (analytic 1.030). It is slightly above 1 because the entity lags the carrier, both at onset and in sham trials.
  - SHARED λ = 0.51 (analytic 0.515). It is half of BOWL's, because the target is linear in c with weight ½.
  - GOAL and DWB λ = 0, within 0.012.
- **V2b-3's crossing law replicates** on new seeds: GOAL ρ = ρ0 within 0.013; DWB ρ = 1 − ρ0 within 0.012.

## What this does and does not establish

**Established, in simulation,** a fourth rung of the ladder:

| Rung | Readout | What it can tell apart | Test |
|---|---|---|---|
| 1 | observation | cannot see a switching goal's hidden target | V2b-2 |
| 2 | small pushes (K_s) | compensating vs passive | V2b |
| 3 | crossing pushes (ρ vs ρ0) | an attractor that ignores the position vs a landscape | V2b-3 |
| 4 | carrier clamp with sham controls (φ_c vs φ_s, and the share λ̂) | an attractor carried by the candidate vs not, and how much of it | V2b-4 |

Each rung needs the one before it. Rung 4 also has a prerequisite of its own: the observer needs a candidate it can see and move.

**Not established:**
- **"Own" means only "not carried by any candidate I tested."** In this family, GOAL is the same system as a bowl moved by something the observer cannot reach, with c as that bowl's visible shadow. An observer can only rule out carriers it can intervene on, as in V2b-3 it could only push across a boundary it had seen crossed.
- **Who produces the pull.** BOWL is also exactly an agent that follows c with a proportional pull. The clamp locates the attractor; it does not say whether the entity or the world does the pulling.
  - That needs an intervention on the *mechanism*: change how the world responds to the entity and see whether its policy adapts (Kenton et al. 2023).
  - Or a sustained load. An entity that fully cancels a *sustained* push must carry an internal model of it (the internal model principle, Francis & Wonham 1976, *Automatica* 12(5), 457–465; checked by web search after the run). A passive bowl, and V2b's proportional goal, cannot.
- **The binary label is coarse.** SHARED is "external" in only 7–13/20 at G = 1.5, N ≥ 800, and "unclassified" otherwise, because its crossing verdict is often "neither". Its share, ½, is the readout that describes it.
- **Anything about real agents.** The sources were built to differ in exactly the tested way. What was tested is:
  - my analytic account;
  - an observer procedure that estimates Q and ν from data and does not know G;
  - its behaviour at finite data.
- **Part B's 48/48 is near-replication,** with the same code and new seeds. It confirms the finite-sample model, and nothing more.
- **Not independently rebuilt,** like V2E–V2b-3.

## Next candidates

1. **V2b-5: who produces the pull.** Add an agent with integral control (it cancels a sustained push) alongside the proportional goal and the bowl, and test with a sustained load. Then ask whether a mechanism intervention, in the sense of Kenton et al., separates a follower agent from a moving bowl.
2. **Fold V2b-4 into the thesis and Part 1** (EN + ES):
   - rung 4 of the ladder;
   - the share;
   - the limit that "own" means "not carried by anything I can move".
