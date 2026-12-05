# Test T-LT1: fading along a learned tower. Design v0.1 and fixed thresholds

**Written on 2026-12-05 at about 05:44 UTC, before any T-LT1 code existed.**
- **Where it comes from:** Maria Smith asked, under Part 2 (*Recursive Theory of Mind*), whether a learned-tower run would be pre-registered. Part 2 §9 lists "fading along a learned tower, and depth chosen by cost" as untested (V4's parts (a)–(c), never run). Milo chose to design it on 2026-12-04 ("Yes, write the design").
- **What this file fixes:** the world, the learned levels, the readouts, every threshold, and the seeds.
- **What it leaves open:** the predictions. Each forecaster (Milo, Alisha Rigsby, Maria Smith) fills in their own sheet, one line per prediction, before any scoring seed runs. Claude's priors go in a separate file, `lt1_claude-priors.md`, and its SHA-256 is recorded in `lt1_predictions.md`. The sheets do not show those priors.
- **There is no calibration.** Every number below is fixed here.

## What the test can and cannot show

Part 2's bound is a theorem. Along a Markov chain X → V⁰ → V¹ → … → Vⁿ, if every step loses information with a strong data-processing constant η_k < 1, then

  I(X; Vᵏ) ≤ I₀ · η₁ · η₂ · … · η_k, with I₀ = I(X; V⁰).

With a uniform η, a level can carry more than ε nats about the world only if k < R = ln(I₀/ε) / ln(1/η). So the deepest possibly useful level is ⌈R⌉ − 1.

**No run can break this bound while its assumptions hold.** A pure chain that seemed to beat it would show a bug, not a discovery. So T-LT1 asks three other questions:
1. **How tight is the bound** when the levels are learned from finite data, and not given? How far apart are the true useful depth and the bound's depth?
2. **What shape does the fading take** under different loss schedules: a steady half-life, a power law, or a plateau?
3. **What happens when the assumption fails?** That is, when every level also gets fresh contact with the world, so that the chain is broken.

It also checks that the useful depth can be **found by measurement** with a standard estimator. That is the practical version of "depth chosen by cost".

## The world

- **The world:** X ∈ ℝ⁸, X ~ N(0, Λ), with Λ = diag(λ₁ … λ₈) and λ_i = 0.7^(i−1). The world's directions differ in strength, from 1 down to about 0.082.
- **Level 0 (the senses):** V⁰ = X + Z₀, with Z₀ ~ N(0, 0.1·I). So I₀ = Σ ½ ln(1 + λ_i/0.1) ≈ 5.66 nats.

Everything stays jointly Gaussian. This is chosen on purpose: it makes every information value **exact**, with no estimator, so the test cannot fall into the estimator trap (estimators of mutual information are badly biased in many dimensions).

## The learned levels

Level k (k ≥ 1) learns from **N fresh samples** of the tower below it. Fresh X and fresh noise are drawn for each sample and passed through the levels already learned, 1 … k−1. From those N samples of V^(k−1), the level:
1. computes the sample covariance Ĉ (mean removed, divided by N − 1);
2. finds its eigenvectors P̂ and eigenvalues D̂, and keeps the top r;
3. sets its map M_k = D̂_r^(−1/2) P̂_rᵀ (principal components, then whitening);
4. outputs **Vᵏ = M_k V^(k−1) + Z_k**, with Z_k ~ N(0, σ_k²·I_r) fresh at every use.

After training, M_k is fixed. Each level is a standard unsupervised learner (PCA with whitening). It never sees X.

## Exact information

Write Vᵏ = A_k X + W_k, where W_k is Gaussian noise independent of X, with covariance N_k. Then:
- A₀ = I and N₀ = 0.1·I;
- A_k = M_k A_(k−1), and N_k = M_k N_(k−1) M_kᵀ + σ_k²·I;
- **I_k = I(X; Vᵏ) = ½ Σ_j log1p(μ_j)**, where μ_j are the eigenvalues of L⁻¹ A_k Λ A_kᵀ L⁻ᵀ, and L is the Cholesky factor of N_k.

This form stays accurate when I_k is tiny (about 10⁻⁷ nats at level 40). Given the learned maps, I_k is exact: the only randomness is in the training samples.

- **The step constant η_k:** the largest squared canonical correlation between V^(k−1) and Vᵏ. That is the top eigenvalue of Σ_k⁻¹ M_k Σ_(k−1) M_kᵀ, where Σ is each level's covariance. For jointly Gaussian pairs this is the strong data-processing constant for mutual information (checked numerically in A0).
- **The bound:** B_k = I₀ · ∏_(j ≤ k) η_j.
- **Slack:** S_k = I_k / B_k. In a pure chain, S_k ≤ 1 always.
- **Step ratio:** q_k = I_k / I_(k−1).
- **ε = 0.1 nats** (about 0.14 bits): the line between a useful and a useless level.
- **True useful depth:** k_true is the largest k ≤ 40 with I_k > ε.
- **Bound depth:** k_B is the largest k ≤ 40 with B_k > ε. In a pure chain, k_true ≤ k_B always.

## Arms

All arms: depth 40, the world above, 20 scoring seeds (5000–5019). Every arm uses the same seeds.

| Arm | Levels | Noise σ_k² | Rank r | Training N |
|---|---|---|---|---|
| **A0** | checks (below) | — | — | — |
| **A1, uniform** | learned | 0.5 at every level | 8 (full) | 200 |
| **A1r, rank-limited** | learned | 0.5 | 4 (level 1 keeps the top 4 of 8 directions) | 200, and separately 20 |
| **A2s, shrinking fast** | learned | 0.5 / k² (the losses add up to a finite total) | 8 | 200 |
| **A2h, shrinking slowly** | learned | 0.5 / k (the losses add up without limit) | 8 | 200 |
| **A3, fresh contact** | learned, see below | 0.5 | 8 | 200 |
| **A4, depth by measurement** | the A1 towers | — | — | evaluation sample N_eval = 2000 |

**A3, fresh contact.** Each level also gets its own fresh, very noisy look at the world: C_k = X + E_k, with E_k ~ N(0, 4·I), new for each level and each sample.
- From the same N samples, the level learns one whitening for V^(k−1) and one for C_k.
- It stacks the two whitened inputs (16 numbers) and takes principal components of the stack, keeping the top 8.
- It whitens those and adds N(0, 0.5·I).
- The information stays exact. Each E_k is independent noise, so the bookkeeping is A_k = M_k [A_(k−1); I] and N_k = M_k blockdiag(N_(k−1), 4·I) M_kᵀ + 0.5·I, with the two block whitenings folded into M_k.
- **This breaks the chain.** Each level has a path to X that skips the levels below, so the chain bound B_k no longer applies. It is still computed, for comparison.
- I_c = Σ ½ ln(1 + λ_i/4) is the information in one fresh contact alone.
- **The floor** is the mean of I_k over levels 31–40.

**A4, depth by measurement.** For each A1 tower and each level, draw 2,000 fresh samples of (X, Vᵏ) from a separate random stream. Estimate the information with the standard Gaussian plug-in:

  Î_k = ½ ln( det Ĉ_X · det Ĉ_V / det Ĉ_(X,V) ).

Its bias is about d_X·d_V / (2·N_eval) = 0.016 nats, well below ε. Then k_stop is the last level before Î first falls to ε or below.

## A0: code checks (a failure means a bug; nothing is scored until they pass)

1. **Closed form.** With population whitening (the true covariance in place of Ĉ, i.e. N = ∞) and σ² = 0.5, each direction's signal share shrinks by exactly η = 1/(1 + σ²) = 2/3 per level. So I_k = −½ Σ ln(1 − f_i·η^k), with f_i = λ_i/(λ_i + 0.1). The code must match this to a relative error of 10⁻⁹ for k = 0 … 40.
2. **The theorem holds.** In every pure-chain arm (A1, A1r, A2s, A2h), every seed and every level: q_k ≤ η_k and S_k ≤ 1, up to 10⁻⁹.
3. **η_k is the right constant.** At levels 1, 5 and 10 of A1, seed 5000:
   - for 1,000 random scalar Gaussian U that depend on X only through V^(k−1), the ratio I(U; Vᵏ) / I(U; V^(k−1)) never exceeds η_k;
   - a weak U along the top canonical direction comes within 1 % of η_k.
4. **Population slack settles.** In the population tower of check 1, |S₄₀/S₂₀ − 1| < 0.01.
5. **Smoke run** (seeds 9500–9501, depth 10, every arm) finishes without error.

**Reported, not scored:**
- a KSG estimate (k = 3) beside the plug-in, at A1 levels 0–10, to show the estimator trap in numbers;
- the mean variance of each level's whitened output (its trace over r), since a whitening learned from N samples has scale errors of its own;
- every I_k, η_k, B_k, S_k and q_k, per arm, seed and level, in CSV.

## Predictions to forecast (each one is TRUE or FALSE)

The thresholds are fixed here. A prediction scores TRUE if the line holds.

| # | Arm | In plain words | Exactly |
|---|---|---|---|
| **P1** | A1 | Deep in the uniform tower, knowledge shrinks by a steady factor per level, like a half-life. | For k = 21 … 40, every q_k is within ±0.05 of that seed's mean q over those levels, in ≥ 18 of 20 seeds. |
| **P2** | A1 | The bound gets looser the deeper you go. | ln S₄₀ − ln S₂₀ < −0.5 (the gap between bound and truth grows more than 1.6-fold from level 20 to level 40), in ≥ 18 of 20 seeds. |
| **P3** | A1 | The bound's deepest useful level is at most 3 levels too deep. | k_B − k_true ≤ 3, in ≥ 15 of 20 seeds. |
| **P4** | A2s | When each level adds much less noise than the last, knowledge stops fading and levels off, well above the usefulness line. | I₄₀ ≥ 0.9·I₂₀, and I_k > ε at every level up to 40, in all 20 seeds. |
| **P5** | A2h | When the noise shrinks only slowly, knowledge fades like a power law, not a half-life. | The least-squares slope of ln I_k against ln k over k = 10 … 40 lies between −0.7 and −0.35, with R² ≥ 0.95, in ≥ 18 of 20 seeds. |
| **P6** | A3 | With fresh contact, knowledge settles at a floor higher than one fresh look gives. | floor > I_c, in ≥ 18 of 20 seeds. |
| **P7** | A3 | That floor is steady. | \|I₄₀ − I₃₁\| ≤ 0.10 · floor, in ≥ 18 of 20 seeds. |
| **P8** | A1r | Levels that learn from 20 samples instead of 200 run out of useful knowledge sooner. | k_true(N = 20) < k_true(N = 200), in ≥ 15 of 20 seeds (a tie counts as not sooner). |
| **P9** | A4 | Measuring with 2,000 test samples finds the deepest useful level to within one level. | \|k_stop − k_true\| ≤ 1, in ≥ 18 of 20 seeds. |

**Reported, not scored:**
- in A3, whether I_k > B_k at some level (built in: B_k goes to 0 and the floor does not);
- k_true, k_B and R for every arm and seed;
- the population reference values from check 1.

Forecasters may also add predictions of their own, in their own words. Those are recorded verbatim, dated, and scored where the run's outputs can decide them.

## How the results will be read (fixed now)

- **P2 TRUE, P3 FALSE:** with learned levels, Part 2's bound is safe but loose, and looser the deeper you go. Its useful depth is an upper limit, not an estimate. Depth then has to be found by measurement: P9 says whether that works.
- **P2 FALSE, P3 TRUE:** the bound is a good guide even for learned levels.
- **P4 and P5:** whether the fading follows the loss schedule the way Part 2's product bound says it should: a plateau when the losses add up to a finite total, a power law when they shrink like 1/k.
- **P6 and P7:** whether fresh contact turns "fades to nothing" into "holds at a floor", and whether that floor is more than the latest contact alone. Part 2's failsafes rest on this point.
- **P8:** what learning from little data does to the depth. Note that a whitening learned from few samples has scale errors, and the added noise has a fixed size, so starved levels do not simply have "more noise".

## What is built in, said before running

- **The bound cannot fail in a pure chain.** S_k ≤ 1 and k_true ≤ k_B are checks (A0), not predictions.
- **With population levels (N = ∞), the uniform tower is closed-form** (A0 check 1). Learning enters only through the finite-sample estimates of PCA and whitening. So A1 asks what finite learning does to the fading and to the bound's tightness.
- **The A3 bound violation is built in:** a broken chain is not covered by the theorem.
- **Linear-Gaussian levels are the easiest case:** information is exact, and the levels are optimal compressors for Gaussian data. The results do not transfer automatically to nonlinear learned levels (neural networks).
- **Part 2 §3's marginal-gain rule is left out:** in a pure chain it is trivial, since by the data-processing inequality no level knows more about X than the one below it. It becomes a real question only with fresh contact, and is planned for v0.2.

**Limits:**
- one world (8 Gaussian directions);
- one learner type (PCA with whitening);
- one ε;
- 20 seeds;
- every design, code file and score is Claude's at Milo's direction, checked by the A0 code checks. Two Claudes agreeing is not a check.

## Welfare

Caution level 0 under the welfare protocol in force. Nothing here is an agent: the levels are fixed linear maps on Gaussian numbers, with no goals, no reward and no persistence.

## Procedure and amendments

1. This design (v0.1) and `lt1_claude-priors.md` are dated before any code. The priors file's SHA-256 is recorded in `lt1_predictions.md`.
2. Milo, Alisha Rigsby and Maria Smith each fill in their own sheet (`milo-predictions\PREDICTIONS_LT1_<name>.ods`). Their answers are copied verbatim into `lt1_predictions.md`, with each sheet's time. A forecaster who saw Claude's priors first is marked as such.
3. Code (C#, `theseus\LT1.cs`): A0 first, then the smoke run. Scoring seeds 5000–5019 run only when every forecaster has answered or chosen to skip.
4. Any change before the scoring seeds run is an amendment: dated, explained, and listed here. Nothing changes after they run.
5. Every prediction is scored with its hits and misses, for every forecaster, Claude included.

## v0.2, planned and not fixed

- nonlinear learned levels (small autoencoders), where information must be estimated and the estimator trap matters;
- Part 2 §3's marginal-gain depth rule, in fresh-contact towers;
- non-Gaussian worlds.

## Amendments

None yet.

## Run log

Nothing has run.
