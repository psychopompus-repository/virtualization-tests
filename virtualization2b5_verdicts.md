# Test V2b-5: verdicts (2026-11-22)

**Timeline (UTC; file times):**

| Step | Time |
|---|---|
| Part A predictions | 14:22:15, before any code |
| Code and smoke test (seed 4242) | after 14:22; no design change |
| Calibration | 14:25:15 (3 s) |
| Part B appended | by 14:26:20 |
| Main run | 14:26:21, under 1 s |

**Files** (all `virtualization2b5_*`):
- `_predictions.md` (Parts A and B);
- `_calibration.txt`, `_calibration.csv` (population values) and `_calibration_freq.csv` (400-replicate frequencies);
- `_results.txt`;
- `_perseed_G0.6/1.5.csv`;
- the code, `Virtualization2b5.cs` (standalone).

## Result

**A sustained load separates an entity that carries a model of the disturbance from one that is only pulled. Freezing a candidate during the load shows where that model sits.** Watching cannot do the second, even watching the candidate lean against the load.

**Every registered check passes:**
- Part A1 (analytic): 60 of 60.
- Part A2 (headline): 39 of 39.
- Part B (intervals): 60 of 60.

At target size G = 1.5, N ≥ 800:

| | free load | frozen load | plain clamp | lean of the candidate (Γc) | label |
|---|---|---|---|---|---|
| GOAL (own target, proportional pull) | keeps 20/20 (κ 1.6–1.7) | keeps 20/20 | ignores 19–20/20 | ≈ 0 | pulled, own target, 19–20/20 |
| BOWL (ball in a moving bowl) | keeps 20/20 | keeps 20/20 | follows 20/20 | ≈ 0 | pulled, outside target, 20/20 |
| SELFREG (own target, own integrator) | cancels 20/20 (κ ≈ −0.06) | cancels 20/20 | ignores 20/20 | −2.5 | self-regulating, own target, 20/20 |
| HAND (ball in a bowl moved by a hidden regulator) | cancels 20/20 | keeps 20/20 (κ 1.6) | follows 20/20 | −2.5 | regulated from outside, 20/20 |
| DOG (follows its owner, own integrator) | cancels 20/20 | cancels 20/20 | follows 20/20 | ≈ 0 | self-regulating, outside target, 20/20 |

- **The identities are exact.** Over [0, 3N), in all 240 seed pairs:
  - GOAL ≡ BOWL;
  - SELFREG ≡ HAND, in both the entity and the candidate;
  - DOG's path ≡ SELFREG's.

  Watching and loading without freezing see the same numbers.
- **Watching the candidate does not locate the regulator.**
  - SELFREG's visible aim and HAND's bowl lean against the load identically (Γc = −2.5 in 20/20). Only in HAND is the leaning thing the regulator, and only freezing shows it: HAND's cancellation disappears, while SELFREG's survives.
  - DOG cancels the load while its owner stays put (|Γc| ≤ 0.5 in 20/20).
- **No false regulators and no false pulls** in any cell with N ≥ 200, at either G.
  - The pulled sources never "cancel", free or frozen.
  - HAND never "cancels" with its bowl frozen.
  - The regulators never "keep" a free load.
- **The load rung is strong; the own-or-outside rung is the bottleneck at low data.** At G = 0.6, SELFREG is labelled correctly in only 7/20 at N = 800 and 16/20 at N = 1600, because its plain-clamp verdict is often "neither". The calibration had shown this before the run: its visible aim is a noisier sign of its target than GOAL's.

  All of these counts are inside the Part B intervals.

## The law behind it (Part A1; 60 checks, all pass)

**Equifinality under a lasting change: a regulator ends where it would have ended without the load, and a pull ends displaced.**

| | analytic (before any simulation) | calibration (long runs) |
|---|---|---|
| a pull: early and late displacement (units of the load) | 1.52 and 2.498 | 1.51–1.54 and 2.49–2.52 |
| a regulator: early and late displacement | 1.253 and −0.020 | 1.23–1.24 and −0.03 to −0.04 |
| a regulator's visible aim, SELFREG and HAND (Γc) | −2.475 | −2.49 |
| HAND with its bowl frozen | the pull's values | 1.53–1.54 and 2.51–2.52 |

**The regulators' small offset has a known cause:** carry-over between paired blocks of opposite sign. The integrator's slow tail sits in the next block's baseline. It is within the registered ranges and is explained in the predictions file.

This is the internal model principle (Francis & Wonham 1976) made observable from outside. **An entity that cancels a sustained push must hold a model of it.** Here that model is the integrator, whose value, −2.5 times the load, can be read off whenever it is visible.

## What this does and does not establish

**Established, in simulation,** a fifth rung of the ladder:

| Rung | What the observer does | What it can tell apart | Test |
|---|---|---|---|
| 0 | watch | own states vs none | V2, V2E, V2b-2 |
| 1 | small pushes | compensates vs keeps the push | V2b |
| 2 | push across a seen boundary | an attractor that ignores the position vs a landscape | V2b-3 |
| 3 | clamp a candidate carrier, with sham controls | carried by the candidate vs not, and how much (the share) | V2b-4 |
| 4 | a sustained load, free and with the candidate frozen | carries a model of the disturbance vs only pulled, and where that model sits | V2b-5 |

**Not established:**
- **Who does the pulling, for a pure pull.** BOWL is exactly an agent that follows its bowl with a proportional pull, and GOAL is exactly a ball whose bowl is carried inside it. Nothing in this family separates either pair, because they are the same equations. **The test answers "who does the pulling" only for regulators.** For a pure pull, the behaviour holds no answer.
- **"Self-regulating" means "not undone by freezing any candidate I tested."** A regulator acting through something I cannot freeze would read as self-regulating.
- **Policy adaptation in the sense of Kenton et al. (2023).** A load is an added disturbance, and an integrator cancels it with a fixed control law. Whether an entity changes *how it acts* when its actions work differently needs adaptive sources, and it was not tested.
- **The ½ threshold** is set for first-order pulls. A passive system with strong overshoot could fall below it.
- **Most checks were near-certain by design.** The sources were built to differ in exactly the tested way, and the effects are large. The substance is in three places:
  - the analytic account;
  - the identities;
  - the observer's procedure working without knowing a or G.

  A clean sweep says the procedure works where the design says it should. It is not evidence about real agents.
- **Not independently rebuilt,** like V2E–V2b-4.

## Next candidates

1. **Fold V2b-5 into the thesis and Part 1** (EN + ES): the fifth rung; the "pulled" limit; the lean that does not locate the regulator.
2. **V2b-6, policy adaptation.** Compare an agent that relearns how much its actions move it (adaptive gain) with a fixed regulator, when the world changes that gain. That is Kenton et al.'s criterion in this family.
3. **V3:** the learner builds its own self from its own parts.
