# P114: a zero weight of a pair does NOT exclude its contribution in the source code, and the proposed exclusion of the zero matches training without this pair byte for byte

Domain: a programming language, the sign of the result of an integer difference in C#.
Executor: Claude Opus 5 (the exact name of the model is `claude-opus-5`), the default session mode, without an override of the model and the effort.
Checker: **the check was not performed**. An independent checker in a separate session was not engaged for this run; everything below is the work of the executor.
execution_status: **COMPLETED**.
learning_validity: **VALID_FOR_NAMED_UNIT**. The trainable unit is the low-rank adapters (of the fourth rank) on the query and value projections of the model H64; the weight optimizer is the product AdamW. The raw values before and after: the fingerprint of the trainable weights is the same in all three arms BEFORE the update, after the update it is `9d8bef7c14d933ab…` in the arm of the source code and `de5eff220ee5dd02…` in the arms of the repair and the control; the step of the optimizer 400 → 401 in every arm; the frozen weights did not change in any arm.
hypothesis_status: **NOT_SUPPORTED_IN_VALID_COMPARISON** for the hypothesis "a zero weight excludes the contribution" in the source code. For the proposed contract of excluding the zero: **SUPPORTED_FOR_NAMED_METRIC**: it gives exactly the training without the extra pair.
Sources: the passport is the card of the experiment about the zero weight of a pair, the section of the primary assignment (the subcase about the lower threshold of one hundredth against a real zero, the check profile based on the C# documentation); the raw data are in `raw/` next to this file; the command is `Run-Experiment.ps1`. The performed updates (three) are recorded separately from a reconciliation error that I found in my own work and corrected by a recomputation; there are no unknown quantities; there are no arms left undone.

## What was changed

The single factor: the policy of the weight of a pair before the averaging.

The source place is the product file of preference training `11.DPO/DpoTrainer.cs`, the method `DpoTrainer.StepVectorCore`. There the weight of every pair passes twice through the lower threshold of one hundredth:

* line 958, the denominator of the averaging: `var totalWeight = Math.Max(1e-6f, batches.Sum(batch => Math.Max(0.01f, batch.Weight)));`
* line 963, the weight of the pair itself: `var vectorWeight = Math.Max(0.01f, vectorBatch.Weight) / totalWeight;`

The lesson is written into the low-rank adapters by the product weight optimizer (called once for the whole set, line 1047), and they are read by the product generator of the answer when the panel is read. This is the chain "who teaches → what changes → who reads".

Three arms are restored from one and the same trained start **independently**: their own weights, their own frozen reference, their own moments of the optimizer, their own state of randomness.

* **A** is the source code: both pairs at the input, the lower threshold of one hundredth. Pair P with the weight one, pair Q with the weight zero.
* **B** is the repair: both pairs at the input, but a weight of exactly zero is excluded **before** the loss, the gradient and the averaging.
* **C** is the assigned control: a real update by pair P only, the source code without an edit.

The edit lives only in the experimental copy of the sequence of calls (`src/ZeroWeightStepCopy.cs`, the functions of selecting the active pairs and of the denominator). The product code and the product tests were not changed by a single byte. The copy was needed at all because the product step takes a live server permission to change the weights (line 939), and there is no means to issue it to an external host of the experiment.

## What it was checked on

The training pairs are bytes from the donor file of the shared start: pair P "C# result sign: 9-4 =" with the preferred answer "+" and the rejected "−"; pair Q "C# result sign: 4-9 =" with the preferred "−" and the rejected "+". Both pairs are prepared by the **product** preparer of exact pairs, both have an admission: pair Q is an admitted valid pair with the weight zero and not a rejected pair. The weight does not replace the admission.

The reading panel is four rows: two training ones for retention (the same 9-4 and 4-9) and two exam ones for generalization (8-3 → "+", 3-8 → "−"). The reading is by the product's own generator, one new token, temperature zero, the selection by the top candidates is switched off, the end marker is not set; next to it the logarithms of the probabilities of the characters "+" and "−" on the same prompt are recorded. The reference is not passed to the generation.

The initial state: the shared trained start H64 (vocabulary 256, context 64, hidden size 64, one layer), the fingerprint of the weights `8721dd57b11fa61b…` matched the passport; the step of the optimizer 400. The training settings from the passport: summation over the answer, the preference coefficient one tenth, the learning rate one hundred-thousandth, the weight decay one hundredth.

**The budget: assigned against actual.**

| Quantity | Assigned | Actual |
|---|---:|---:|
| Updates | 3 | **3** |
| Presentations of processed pairs | 4 | **4** |
| Raw training material | 5 | **5** |
| Forward passes of the training | ≤ 16 | **16** |
| Backward passes of the training | ≤ 8 | **8** |
| Generations of the reading | 24 | **24** |
| Evaluation forward passes | 24 | **24** |
| Warm-ups | 0 | **0** |

Beyond the assigned budget: **16 forward passes** for a one-time reconciliation of the copy with the product evaluation (stage 4). They are not included in the main result and are listed separately in `raw/budget-audit.json`.

Timing: the build 95.6 s (limit 600), the run 10.7 s (limit 1200), in total about 107 s (limit 1800). The peak of the working set of the process 62.1 MB; 193.5 MB allocated in total.

## What came out

| Indicator, unit and area | A (source code) | B (repair) | C (control, only P) | Change and meaning |
|---|---:|---:|---:|---|
| Denominator of the averaging | **1.01** | **1.0** | **1.0** | the zero pair inflates the denominator in the source code |
| Relative weight of pair P | **0.990099** | **1.0** | **1.0** | P loses 0.99 % of its weight because of the presence of the zero pair |
| Relative weight of pair Q (weight zero) | **0.00990099** | **0** | no pair | the zero pair receives almost a per cent of influence |
| Gradient for pair P | **−0.53630364** | **−0.5416667** | **−0.5416667** | the gradient of the needed pair itself is weakened |
| Gradient for pair Q | **−0.0053630364** | was not computed | no pair | the zero pair really moves the weights |
| Forward/backward passes for pair Q | **4 / 2** | **0 / 0** | no pair | the source code pays the full price for a pair with the weight zero |
| Loss of the step | **0.75090945** | **0.75090945** | **0.75090945** | **the loss is the same in all three arms: the leak is not visible in it** |
| Fingerprint of the trainable weights after the update | `9d8bef7c14d933ab…` | `de5eff220ee5dd02…` | `de5eff220ee5dd02…` | **B matched C byte for byte; A differs** |
| Fingerprint of the moments of the optimizer after | differs from C | **matched C** | — | the same divergence in the accumulator of the corrections |
| Step of the optimizer | 400 → **401** | 400 → **401** | 400 → **401** | the update took place in every arm |
| Frozen weights | **did not change** | **did not change** | **did not change** | only what is permitted is trained |
| The largest divergence of the value of a trainable weight from C | **3.2037 · 10⁻⁷** | **0** | — | A ≠ C, B = C |
| Right answers of the panel before / after | 2 / 2 | 2 / 2 | 2 / 2 | the quality did not change in any arm |

**The threshold of degeneration: 2 rows of 4 (50 %).** A constant answerer that always answers "+" covers exactly half of the panel. The blind evaluator gave 12 right ones over all 24 cases, that is, **exactly 0.5**: this is precisely the threshold of degeneration. Therefore **there is no claim of an improvement of the accuracy in this experiment and there cannot be one**: one update at a rate of one hundred-thousandth did not shift a single answer.

The blind evaluator: `src/BlindEvaluator.cs`, the fingerprint `b58b39dc5cb52e06c4f8b8d9363d5985…`. Its input record contains exactly four fields: an opaque key, the prompt, the actual answer, the reference. The name of the arm, the name of the damage and the expected outcome are physically not in the type, therefore it cannot know which branch "must lose".

**The fingerprints: what must match matched.** The trainable weights of the start, the frozen weights of the start, the moments of the start, the step of the start, the frozen reference and the answers of the panel BEFORE the update are the same in all three arms. What is measured differs exactly where it must: the trained weights and the moments of arm A against arm C.

**A negative expectation is refuted by the facts.** The expectation "a weight of zero means zero calls of the optimizer and unchanged weights" is wrong: in the arm of the repair the optimizer was called once, the step grew 400 → 401, the trainable weights changed. What is excluded is exactly the contribution of pair Q and not the whole step; at the same time the excluded pair cost not a single forward and not a single backward pass.

**The check of the receipts.** The honest receipt of the arm of the repair is accepted. Its corrupted copy, where pair Q was returned into the active set with the weight one hundredth while the mark of excluding the zero was kept, is **rejected** by the unchanged checker with five reasons: the raw weight did not match the weight of the admitted material, the membership was not confirmed by a recomputation, the denominator was not confirmed (1.01 against 1.0), the number of active pairs was not confirmed (2 against 1), the normalized weights diverged by 0.0099. The presence of a row in a receipt does not prove its contribution.

**The analytical checks of the policy (not a single call of the model, there is no fourth update).**

| Case | Denominator | Normalized weights | Meaning |
|---|---:|---|---|
| weight one millionth, the source threshold | 1.01 | 0.990099 / 0.00990099 | below the threshold all weights are the same |
| weight one millionth, the exclusion of the zero | 1.01 | 0.990099 / 0.00990099 | **the exclusion of the zero does not cure this** |
| all weights zero, the source threshold | 0.02 | 0.5 / 0.5 | **a set of only zeros trains as strongly as a set of ones** |
| all weights zero, the exclusion of the zero | 10⁻⁶ | 0 / 0 | there are no active pairs: the case without an update |

**The reconciliation of the copy with the product.** The loss without the density multiplier in my copy matched the product evaluation **exactly, bit for bit** (0.6931472 against 0.6931472, the divergence 0.0). The full loss of the copy equals this number multiplied by the density of the training vector 1.0833334, exactly the multiplier that the training step applies (line 1029) and the product evaluation does not; the divergence is 6.3 · 10⁻⁸ with a tolerance of 10⁻⁵.

## The gains and the deteriorations

**The gain in the reliability of the measurement.** The experiment gave an unambiguous, reproducible answer to its question: in the source code a zero weight does **not** exclude the contribution of the pair, and the proposed exclusion of the zero gives byte for byte the same trained state as training without the extra pair. This is a checkable oracle and not an opinion.

**The gain in the cost of the training.** In the source code a pair with the weight zero costs 4 forward and 2 backward passes, the full price of an ordinary pair. The repair lowers the price of the step from 8 forward and 4 backward passes to 4 and 2, that is, **twofold** on this set, and at the same time does not change the result of the training by a single bit in comparison with the control. This is a measured gain in the computing expenses of the training.

**The deteriorations side by side.** The accuracy did not grow: 2 of 4 before and 2 of 4 after in all three arms, which equals the threshold of degeneration. One update at the assigned learning rate does not change the answers, and this is expected for a budget of three updates. The exclusion of the zero does **not** cure the second half of the problem: the lower threshold still raises any positive weight below one hundredth to one hundredth, that is, a weight of one millionth and a weight of one hundredth stay indistinguishable. A set of only zero weights under the source threshold trains at full strength (half of the weight for each pair); the exclusion of the zero turns this case into an absence of an update, but a separate run of this case is not in the passport and I did not do it.

## The limit of the conclusion and the candidate of a change

**What the measurement proves.** On the exact material of two pairs, on one restored trained start, with one update per arm: the lower threshold of one hundredth in lines 958 and 963 of the product file of preference training lets through the contribution of a pair with the weight zero in two ways: through the pair's own gradient (−0.0053630364) and through a dilution of the denominator, because of which the needed pair loses 0.99 % of its weight. The final divergence of the trained weights from the control is 3.2 · 10⁻⁷ with fingerprints that differ in bytes. The exclusion of an exactly zero weight before the loss, the gradient and the averaging reproduces the control byte for byte.

**What the measurement does NOT prove.**
It does not prove that the leak is important for the subject quality: with three updates the answers did not change, and the threshold of degeneration is not exceeded. It proves nothing about negative weights, not-a-numbers and infinities: this is a separate subcase of the card, it was not launched. It does not prove the behaviour of the case "all weights zero" in real work: this case is examined only arithmetically. It does not prove that the copy reproduces the server permission to change the weights, the reservation of the name of a checkpoint and the publication: these parts of the product step are not part of the copy. **The limit of the build path:** everything measured was obtained in a separate host of the experiment built with references to the product projects in the release mode; it is not a run of the product step as a whole and not a proof of the behaviour of the product build, the product tests or the continuous build. The difference in the time of the build and the run is an observation without an established cause; "noise" and the jitter of machine code are not declared a proven cause of anything.

**The candidate for a change, for the decision of the owner.** The exact source method is `11.DPO/DpoTrainer.cs::DpoTrainer.StepVectorCore`. The proposed edit: before line 958 select the active pairs by the condition "the raw weight does not equal zero" and compute the denominator and the normalized weights only over the active pairs; treat an empty active set as the case without an update under the chosen contract. Normalize positive weights as now. The main code is not changed automatically: this is the decision of the owner.

**The consumer in the product: there is one.** The measured mechanism is called by two ordinary product paths, the training logical unit of the preparation of capabilities (`18.CapabilityTraining/LlmIngredientLogicalUnits.cs`, line 1626) and the continuous training on code documentation (`14.ContinuousLearning/Training/CodeDocumentationSimulationDpoExperiment.cs`, line 186). The state of the transfer: **not transferred**, the reason is that the card explicitly forbids changing the product code on the basis of the result of the experiment without a separate decision of the owner.

## My own errors and the deviations from the card

1. **My error in the reconciliation.** In the first check of the match of the copy with the product I compared the field of the full loss of the copy with the full loss of the product evaluation, while these are two quantities that differ by construction. Because of this `copy_matches_product=false` and a warning about a mismatch stayed in `metrics.json`. Corrected by a recomputation over the already saved numbers **without a single call of the model**: `raw/calibration-correction.json`. The run was not reissued.
2. **The snapshot of the source.** The card names the snapshot of the design `6e58d068db…`; the actual head of the tree at the moment of the run is `21007e25ec3f6f6634dd8733fc8631ae267e518c`. The actual fingerprints of the source and the edit of the arm are pinned before the first call of the model, as the card requires (`raw/source-identity.json`).
3. **The word-piece vocabulary.** The file `tokenizer.json` in the shared start is a description of the way of encoding (a byte identity on 256 values) and not a loadable vocabulary. The loadable vocabulary is materialized in the host's own directory `src/byte-identity-tokenizer.json`; it matches byte for byte the one that experiment 101 used (the fingerprint `6b7179cc7a134042…`) and is checked against the material of the start at the first stage.
4. **The launch.** A direct call of the build from the shell is forbidden by the security policy of the environment; the entry command assigned by the card is used without changes, through the PowerShell shell.
5. **The expense beyond the budget.** 16 forward passes for a one-time reconciliation with the product. It is named separately and not included in the main result.
6. **An independent check was not performed.** It is recorded honestly; I did not look for another model and did not delay the writing-up because of this.
7. **There is no fourth update.** The edge cases (a small positive weight, all zeros) are examined analytically, as the card requires.
8. **My second error: the format of the text evidence.** The first version of my entry script wrote the logs and the receipts by the default means of the shell, and they received carriage returns. The pre-publication whitespace check of the diffs **failed** on this (four files: `build-1.receipt.json`, `build-1.stdout.log`, `run-1.receipt.json`, `runtime.stdout.log`). No commit was made before the repair. Both the consequence and the cause are repaired: the four files are brought to an encoding without a byte order mark, to line ends of a single character and to no trailing spaces with the content kept (the parsing of the values is rechecked), and two functions for writing and editing the evidence are added to `Run-Experiment.ps1`, so that the next run writes text fit for publication from the first write. The content of the run was not changed, the training was not repeated.
9. **Another session's unfinished work in the tree.** At the moment of the publication the working tree turned out to contain files of another parallel session: two files of the translation area and three documents of the analysis of past experiments. At the direct word of the owner, `git add --all` was performed without objections, and this acknowledgement is written into the body of the commit. I did not change the content of the other session's files and did not edit even their format.

The raw data: `metrics.json`, `status.json`, `raw/arms.json`, `raw/source-identity.json`, `raw/measurer-calibration.json`, `raw/material-and-admission.json`, `raw/copy-versus-product-calibration.json`, `raw/calibration-correction.json`, `raw/fingerprints-and-comparisons.json`, `raw/blind-evaluation.json`, `raw/receipt-controls.json`, `raw/policy-controls.json`, `raw/negative-expectation.json`, `raw/budget-audit.json`, `raw/product-consumer-check.json`, the snapshots of the state of the arms `state/arm-{A,B,C}.weights.bin` and `state/arm-{A,B,C}.optimizer.bin`, the logs `build-1.stdout.log` and `runtime.stdout.log`, the receipts `build-1.receipt.json`, `run-1.receipt.json`, `exit.json`.
