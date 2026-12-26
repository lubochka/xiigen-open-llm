# P119-PRIMARY-01 (subcase P119.1): a triple learning rate shifted the trained state exactly threefold, and the stop guard hardly saw this

Domain: a programming language, the sign of the result of an integer difference in C#.
Executor: Opus 5 (the exact name of the model according to the platform is `claude-opus-5`), the requested reasoning effort is the maximum.
Checker: **the check was not performed**; there was no independent checker in this task, there is one executor, without nested sub-agents. A self-check is not called an independent check.

execution_status: **COMPLETED**.
learning_validity: **VALID_FOR_NAMED_UNIT**; the unit is the LoRA adapters of rank 4 on the projections `q_proj` and `v_proj` of the model H64 (4 trainable tensors, 1,024 numbers), the optimizer is the product `AdamW` of the project `04.TrainingLoop`. The raw before/after: `raw/arms.json` (the fingerprints of the weights, the moments and the answers before and after), `state/arm-A.weights.bin`, `state/arm-B.weights.bin`, `state/arm-*.optimizer.bin`.
hypothesis_status: **SUPPORTED_FOR_NAMED_METRIC**: a different learning rate with the same start, the same data and the same number of updates gives different trained states, and the size of the shift is linear in the learning rate within this budget.

Sources: the passport is `cards/P119-learning-dynamics.md`, the section `P119-PRIMARY-01`; the raw data are `raw/*.json` of this folder; the command is `pwsh -NoProfile -File .../P11901/Run-Experiment.ps1 -Attempt attempt-0002`. The completed updates (8) are counted separately from the errors of saving (there were none); there are no unknown quantities; there are no arms left undone.

## What was changed

The single factor is **the learning rate**. It is the multiplier of the step with which the weight optimizer moves the weights against the gradient. Arm A is one hundred-thousandth (the product default value), arm B is three hundred-thousandths. Nothing more: the same shared start, the same moments of the optimizer with the same step number 400, the same state of randomness, the same frozen reference, the same ten training pairs in the same order, the same preference coefficient one tenth, the same minibatch size ten, the same four updates.

The title of the card names three possible causes: the learning rate, the preference coefficient and the minibatch size. These are **three independent comparisons** of the card (subcases P119.1, P119.2, P119.3), and the passport assigns exactly the first one for execution. Therefore the preference coefficient and the minibatch size are fixed here and are not factors: to mix three causes in one arm means to lose the ability to tell them apart.

The source mechanism: `11.DPO/DpoTrainer.cs::StepVector` → `04.TrainingLoop/Optimizers/AdamW.cs::Step`. The factor enters through a single path, `11.DPO/DpoTrainer.cs:1418-1425`, `_optimizer.Step(..., lr: _learningRate)`, where `_learningRate` sets the fourth parameter of the constructor (`11.DPO/DpoTrainer.cs:414`). The lesson is written into the LoRA adapters, and they are read by an ordinary product consumer, the generator `09.Inference/TextGenerator.cs` and the forward pass of the model.

**A deviation, named directly.** The product `StepVector` is not called directly: it requires a live server permission to change the weights (`11.DPO/DpoTrainer.cs:997` and `1407-1416`), while the member that issues it is internal (`11.DPO/DpoMutationAdmissionCapability.cs:33`) and visible only to the assemblies `ContinuousLearning`, `CapabilityTraining` and `LlmFromScratch.Tests` (`11.DPO/DPO.csproj:19-28`). An external host of the experiment has no means to obtain this permission. Therefore what is measured is **a copy of the sequence of calls** of today's product step (`src/LrStepVectorCopy.cs`, the source is lines 919-1141 and the helpers 1201-1366), while all the arithmetic of the model stays the product one and is connected by a reference to eight product projects. So that the deviation does not break the conclusion about the product, the measurement of the copy is compared with the product evaluation `DpoTrainer.EvaluateMany` on one and the same state: a match within one hundred-thousandth in the loss, both rewards, the preference difference and the accuracy (`raw/copy-versus-product-calibration.json`, `copy_matches_product: true`). The copy does not reproduce the repeated capture of the material, the publication of the receipt of the step and the memory of the answers of the reference: each is named in `metrics.json`, the field `deviations`.

## What it was checked on

The training set is ten pairs from the passport: for n from one to five the positive prompt `C# result sign: {n+5}-{n} =` with the preferred answer "plus" and the negative one `C# result sign: {n}-{n+5} =` with the preferred "minus"; the rejected answer is the opposite sign; the order of n is ascending, the positive pair goes before the negative one. The pairs are prepared by the **product** preparer of exact pairs (`18.CapabilityTraining/LogicalDpoPreparedBatchMaterializer.Prepare`), the version of the material is `segmented-byte-BPE-v2`, all ten have an admission passport.

The reading panel is four rows: T1 `9-4 =` → "+" and T2 `4-9 =` → "−" (this is the pair n=4 from the training set, that is, **retention of a training row**), E1 `11-6 =` → "+" and E2 `6-11 =` → "−" (they do not belong to the training set, that is, **generalization**). The reference is kept separately from the answer of the model, the evaluator is blind.

**The cold memory was checked before the lessons** (`raw/cold-memory.json`): the shared start answers "+" on all four rows, exact ones 2 of 4. The bundle of the start declares only T1 acquired.

**The threshold of degeneration is recorded: 2 rows of 4, that is, 0.5.** A constant answerer that always answers "+" covers exactly these two rows. No claim about the accuracy at the level 2/4 is an improvement.

**The calibration of the measuring instrument before the model** (`raw/measurer-calibration.json`, `raw/rubric-calibration.json`, `raw/metric-identity-calibration.json`): the codec is checked over the material of the start byte for byte; "+" equals 43, "−" equals 45; two equal logits give the natural logarithm of one half; the rubric is checked by six calibration cases, among them the trap "the answer `C# result sign: 9-4 = +` with the reference `−`", on which a substring rubric errs and the right one does not; the distinction of the two metrics is checked by a recomputation from the raw probabilities, and a copy of the receipt with swapped names of the metrics is rejected.

**The control of blindness** (`raw/blind-evaluation.json`): the input record of the evaluator has exactly four fields, an opaque key, the prompt, the actual answer, the reference; there are no computed properties; a search for forbidden traces (the name of the arm, the value of the factor, the name of the stage, the name of the corruption, the words of the expected outcome) gave zero findings. The opaque key is a truncated SHA-256 and not `String.GetHashCode`.

**The budget: assigned against actual.** Updates 8 of 8; presentations of pairs 80 of 80; training forward passes 320 of 320; backward ones 160 of 160; generations 16 of 16; evaluation passes 16 of 16; warm-ups 0. **The overspending as a separate line: 88 forward passes beyond the assigned budget**: forty for the product evaluation, forty for the same evaluation by the copy and eight for the cold reading of the start; they are not included in the main result. The time 9.9 s, the processor time 6.1 s, the peak of the working set 71.5 MB, 974.3 MB allocated in total.
## What came out

| Indicator, unit and scope | A before | A after | B before | B after | Change and meaning |
|---|---:|---:|---:|---:|---|
| Relative shift of the trainable weights, share | 0 | 6.21267e-5 | 0 | 1.86403e-4 | B/A = **3.00037**: a triple learning rate gave exactly a triple shift |
| Preference difference at the last step (before the update) | 0 | 3.7260e-5 | 0 | 1.11662e-4 | B/A = 2.997 |
| Training loss, weighted (the stop guard sees it) | 0.7509095 | 0.7508893 | 0.7509095 | 0.7508490 | the difference of the arms 4.03e-5, this is **0.0054 %** |
| Training loss without the density of the vector | 0.6931472 | 0.6931286 | 0.6931472 | 0.6930913 | the difference of the arms 3.73e-5, this is 0.0054 % |
| Share of the pairs with a positive difference at step 4 | — | 0.600 | — | 0.600 | **the same**: the factor changes the size and not the sign over the set |
| Exact answers of the panel, of 4 | 2 | 2 | 2 | 2 | **no change**, and this is exactly the threshold of degeneration |
| Retention of a training row, of 2 | 1 | 1 | 1 | 1 | no change |
| Generalization, of 2 | 1 | 1 | 1 | 1 | no change |
| Step of the optimizer | 400 | 404 | 400 | 404 | four real updates in each arm |
| Frozen weights, fingerprint | — | did not change | — | did not change | only the adapters were trained |

In detail by the rows of the panel, separately by two metrics, the absolute logarithm of the probability of the reference sign and the log odds ratio "the reference against the other sign":

| Row | Reference | Logarithm of the probability of the reference: A | the same: B | Log odds ratio: A | the same: B | Ratio B/A in the odds |
|---|---|---:|---:|---:|---:|---:|
| T1 (retention) | + | +1.907e-3 better | +5.669e-3 better | +4.355e-3 better | +1.302e-2 better | 2.990 |
| T2 (retention) | − | −1.496e-3 **worse** | −4.508e-3 **worse** | +6.890e-4 better | +2.109e-3 better | 3.060 |
| E1 (generalization) | + | +9.801e-4 better | +2.930e-3 better | +1.343e-3 better | +4.017e-3 better | 2.992 |
| E2 (generalization) | − | −3.133e-4 **worse** | −9.419e-4 **worse** | −1.504e-3 **worse** | −4.503e-3 **worse** | 2.994 |

The actual answers of the panel: in both arms both before and after the updates the model answers "+" on all four rows. Not one answer was changed by the updates.

What had to match matched (`raw/fingerprints-and-comparisons.json`): the initial trainable and frozen weights, the initial moments, the initial step number 400, the reference, the answers before the updates, the loss and the preference difference at the first step, the census of the gradient at the first step. At the first step the preference difference equals exactly zero, and the loss without the density exactly 0.6931472, that is, the natural logarithm of two: the policy matches the reference at this moment, and this is an independent arithmetic check of the correctness of the set-up.

The mandatory technical acceptance of the passport: all four identifications reached the common finalizer and are credited (`raw/finalizer.json`):

- **the first step is recomputed independently** by the formula of the optimizer over every element of every trainable tensor; the largest ratio of the divergence to the tolerance is 0.584; the census of the gradient is confirmed separately from the first moment (the ratio 0.103) and from the second moment on 245 elements of 256, where it is physically distinguishable; the honest receipt is accepted (the divergence 2.457e-9 with a size of the step of 1.535e-6), **a copy of the receipt with a tripled learning rate is rejected** (the divergence 3.077e-6 with a tolerance of 1.535e-8);
- **the two metrics are distinguished**: a copy of the receipt with swapped names is rejected by a semantic check that recomputes both metrics from the raw probabilities;
- **the final numbers are bound to the state after the last update**, a substitution with the state before the last update is rejected on the basis of the provenance;
- **the panel is complete**: 16 reading records (4 rows × 2 arms × 2 stages), there is no selection of lucky rows.

## My errors and deviations

**The measuring instrument failed itself, and this is corrected in the measuring instrument and not in the reference and not in the threshold.** The first attempt (`results/attempt-0001`) is **kept as a historical one** and not deleted. In it the finalizer did not credit the identification of the first step, and rightly did not: the measuring instrument had two defects of the tolerance, both mine.

1. The tolerance of the reconciliation of the step was **absolute**, one hundred-thousandth. But the step of the weight being checked itself equals approximately 1.5e-6 with a weight of 0.113, that is, the tolerance was approximately six times **larger** than everything being checked. The consequence was observed directly: a copy of the receipt with a tripled learning rate passed the check (the divergence 3.08e-6 turned out to be inside the tolerance 1e-5). The repair: the tolerance is scaled by the size of the step itself (one hundredth of the step), the single-precision interval near the value of the weight serves as the lower threshold. After the repair the same corruption is rejected.
2. The census of the gradient from the second moment was checked with the same absolute tolerance on all elements. But the true increment of the second moment equals one twentieth of the square of the gradient, and with a small gradient and a large accumulated moment this increment is **smaller than the single-precision interval**: the restored value there is rounding noise and not a measurement. The consequence: the largest divergence 3.33e-5 with a tolerance of 1e-5, that is, a false refusal to credit a sound training. The repair: the census from the first moment stayed a hard check (the condition is well conditioned: the difference equals one tenth of the gradient), and the census from the second moment is checked only where the true increment exceeds the resolution at least sixteen times; the other elements are honestly marked as indistinguishable and not brought under an extended tolerance. In the final run 245 elements of 256 are distinguishable.

The reference answers, the threshold of degeneration, the budget, the factor, the data and their order, the product code and the product tests were not changed in this repair (`raw/measurer-repair.json`).

**An honest limitation of the measuring instrument that I do not pass off as a credited corruption.** The numeric checker does not distinguish a copy of the receipt with a shifted step number of the optimizer from the honest one. The cause is arithmetic: at the step number 400 and above the bias corrections of the moments are already practically equal to one (1 − 0.9^401 differs from one by less than 1e-18), therefore a shift of the step number does not change the result of the formula at all. This is a limit of the resolution of the measurement at such a step number and not a passed corruption; this case is not part of the condition for crediting the identification, the credit is given only by the rejection of the corruption of the learning rate.

Other deviations: the product step is measured by a copy of the sequence of calls (the reason and the addresses are named above); the copy does not reproduce the repeated capture of the material, the publication of the receipt of the step and the memory of the answers of the reference; 88 forward passes were spent beyond the assigned budget on the reconciliation with the product and the cold reading and are listed separately.
## The gains and the deteriorations

**The gain on the axis "the size of the trained shift for one and the same budget".** A triple learning rate gave exactly a triple relative shift of the trainable weights (3.00037) and a threefold larger preference difference (2.997) with the same eight updates, the same 80 presentations of pairs and the same cost in time and memory. This is a useful measured result on its own axis: if more movement is needed for the same training budget, the learning rate gives it linearly, and no steps need to be added for this.

**The gain on the axis "learning the training rows".** On both rows with the reference "+" and on both metrics it became better, in B three times more strongly. On the training row T2 with the reference "−" the odds ratio improved too, in B three times more strongly.

**The deteriorations side by side, and they must not be hidden.** On both rows with the reference "−" **the absolute logarithm of the probability of the reference sign became worse**: T2 by −1.496e-3 in A and by −4.508e-3 in B, E2 by −3.133e-4 and −9.419e-4. On the exam row E2 the odds ratio worsened too: −1.504e-3 in A and −4.503e-3 in B. That is, a triple learning rate strengthened threefold not only the gains but also the losses. Row T2 is exactly the case that the passport describes with an arithmetic illustration: the odds ratio improves while the absolute probability of the reference falls. This report has no right to write "there are no deteriorations", and it does not.

**The accuracy neither grew nor fell: 2 of 4 before and 2 of 4 after, in both arms.** And this is exactly the threshold of degeneration: a constant answerer "+" covers the same two rows. Therefore 2/4 does not prove a skill here, the answers of the panel were not changed by the updates in any arm, and this experiment makes no claim of an improvement of the quality of the answer.

## The limit of the conclusion and the candidate of a change

What the measurement proves: with this shared start, these ten pairs, the preference coefficient one tenth, a minibatch of ten and four updates the learning rate is the only cause of the difference of the trained states, and the size of the shift is linear in it with an exactness better than 0.04 per cent. The copy of the step matches the product evaluation, so the conclusion relates to the product mechanism and not only to the copy.

What the measurement did **not** measure: the behaviour with another preference coefficient and another minibatch size (these are subcases P119.2 and P119.3, they were not executed by this run); the behaviour on a larger number of updates: after four steps the trajectories are already different, and the observed triple proportion is not an oracle for large budgets; a trained capability to answer rightly: the accuracy stayed at the threshold of degeneration; a fresh load of the saved state, a continuation of training from a checkpoint and the path through a real extension host. Therefore this is not "a trained capability is ready" but a measured training transition on the named unit. The causes of the difference in time and memory between the arms were not established: there was no separate control for noise and ahead-of-time compilation.

**The candidate for a change, for the decision of Luba; no transfer into the product is performed.** The guard that stops the training reads a quantity that is almost insensitive to this factor. The address: `18.CapabilityTraining/LlmIngredientLogicalUnits.cs:1378` and `:1388` pass to the guard `lastMetrics.Loss` from `StepVector`, and this loss is computed in `11.DPO/DpoTrainer.cs:891-896` **before** `ApplyOptimizer` (line 1112). Measured: a triple learning rate changed this loss by 0.0054 per cent and the actual training shift by 200 per cent. That is, the quantity by which the decision about the stop is taken is in this mode approximately thirty-seven thousand times less sensitive to the real course of the training than the preference difference by the rows of the panel. The proposed edit: pass to the guard, together with the loss, the preference difference (`DpoMetrics.RewardMargin`, it is already returned by the same step) and decide by it or by the pair of quantities. This is a candidate and not a conclusion of the experiment: such an edit does not have its own passport yet, and the edit's own hypothesis "before and after one and the same weighted objective on an unchanged panel" is marked in the card as a separate future check, which this experiment did not execute.

No new launches were made for the sake of writing the report. The old raw data and receipts, including the historical first attempt, are kept as they are.
