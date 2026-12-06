<p align="center"><img src="assets/logo.png" width="120" alt="Psychopompus logo"></p>

# Virtualization tests

The simulations behind my two-part series on one mechanism for every mind we model:

- **Part 1:** [One Mechanism for Theory of Mind, Anthropomorphism and the Self](https://psychopompus.substack.com/p/one-mechanism-for-theory-of-mind)
- **Part 2:** [Recursive Theory of Mind: Why Models of Models Don't Go On Forever](https://psychopompus.substack.com/p/recursive-theory-of-mind)

The claim is that one learning rule, applied to whatever it observes, builds every model we hold: of machines, of other people, of the LLMs we talk to, and of ourselves. These tests check pieces of that claim in small, fully specified worlds.

**Every test was designed, and its predictions dated, before its code was run.** Each one has a `*_predictions.md` (the design and the predictions), the original output (`*_results.txt`, `*_perseed.csv`, `*_calibration*`) and, where scored, a `*_verdicts.md`. Failures are reported as failures.

## The tests

| Code | Test | What it asks |
|---|---|---|
| `Virtualization.cs` | V1 | Does the model of an entity grow with data, from a single "trait" to a council of specialists, while the hub that acts in every context is visible from the start? |
| `Virtualization2.cs` | V2, V2R | Can one learner and one readout sort six kinds of source? V2R repeats it in a changed world with the readout frozen |
| `Virtualization2E.cs` (+ `Virtualization2.cs`) | V2E | The same readout without a model: information estimates (KSG) and a nonlinear tool |
| `Virtualization2b.cs` | V2b, V2b-2 | Goal or mood? Randomized pushes, and a window on the long past |
| `Virtualization2b3.cs` (+ `Virtualization2b.cs`) | V2b-3 | A push across the boundary: a goal against a double well |
| `Virtualization2b4.cs` | V2b-4 | Whose attractor is it? Clamping a candidate carrier, with sham controls |
| `Virtualization2b5.cs` | V2b-5 | Who does the pulling? A sustained load, free and with the candidate frozen |
| `Virtualization2b6.cs`, `2b6b.cs`, `2b6c.cs` | V2b-6, -6b, -6c | Policy adaptation under a thick medium; the after-effect as the readout; a well-measured baseline. V2b-6 failed its headline |
| `Virtualization4.cs` | V4 (d), (e) | A fixed point against a tower of models of models; forced opacity |

## Pre-registered, not yet run

| Files | Test | What it asks |
|---|---|---|
| `learned-tower/lt1_design.md`, `learned-tower/lt1_predictions.md`, `learned-tower/PREDICTIONS_T-LT1_2026-12-05.ods`, `learned-tower/PREDICTIONS_T-LT1_2026-12-05.xlsx` | T-LT1 (registered 2026-12-05) | Part 2's bound says knowledge must fade up a tower of models. How tight is that bound when every level is **learned** from finite data? What shape does the fading take, and what happens when each level also gets fresh contact with the world? Nine TRUE/FALSE predictions, fixed before any code. Anyone can forecast: download the sheet (the .ods for LibreOffice, the .xlsx for Excel; same questions and dropdowns), put your name on it, and send it back to me; the register records every sheet before the scored runs |

The AI's priors for T-LT1 are sealed: their SHA-256 is in `lt1_predictions.md`, so when the file is shown it can be checked against that fingerprint. Any change to the design before the runs is dated and listed under "Amendments" in the design.

## Running them (Windows)

The code is plain C# 5 with no packages. It compiles with Windows PowerShell 5.1's `Add-Type`, so nothing needs installing.

```powershell
powershell -NoProfile -File run\run-all.ps1        # every test, each in its own process, then the comparison
powershell -NoProfile -File run\run-v1.ps1         # or one test at a time (see run\)
powershell -NoProfile -File run\compare-rerun.ps1  # checks a rerun against the registered originals
```

Reruns go to `rerun\<test>\`; the registered originals are never overwritten. `rerun\` holds my own rerun of 2026-11-22 and its comparison report. Everything is deterministic for a given seed. V2E takes about 15–20 minutes; the rest take a few minutes each.

**Two things the current files cannot reproduce:** V2b-3's first calibration ran on the code before its amendment (its output is kept), and one extra line in V2E's validation note was a hand-run check.

## Notes

- The predictions refer to a working thesis note (`Virtualization-thesis_…md`). It is not published; the two articles are its public form.
- Four records named a private note of mine. Those few words were replaced; `REDACTIONS.md` lists each change. Nothing else differs from the originals.
- **Who did what.** The code, the numerical checks and the predictions recorded before each run were produced with Claude (Anthropic), an AI assistant, from my formulations. The research questions, the design decisions and the interpretation are mine.

## License

MIT. See `LICENSE`. More of my work: [psychopompus.substack.com](https://psychopompus.substack.com) · all repositories: [psychopompus-repository](https://github.com/psychopompus-repository).
