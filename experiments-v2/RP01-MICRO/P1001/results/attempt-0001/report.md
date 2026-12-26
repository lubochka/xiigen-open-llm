# P10-PRIMARY-01: the derivative of a real step of preference training matched an independent "brute-force" check

The domain: documentation, an explanation of the behaviour of an expression in the C# language through the sign of the result of a subtraction.
The executor: Claude Opus 5 (the identifier of the model `claude-opus-5`), the default mode of the session, without an override of the model and of the reasoning effort.
Checker: the check was not performed.
execution_status: COMPLETED.
learning_validity: VALID_FOR_NAMED_UNIT; the unit is the low-rank adapters of the query projection and of the value projection of the first layer of the model being trained; the raw data before and after: `before.json`, `after.json`, `metrics.json` (the step counter of the optimizer 0 → 1, the adapters changed, the frozen base and the reference model did not change).
hypothesis_status: SUPPORTED_FOR_NAMED_METRIC; an invalid comparison would always leave the goal open, but here the comparison is valid.
The sources: the passport of the experiment `docs/plans/replanning-possible-diffs/experimets/cards/P10-composed-gradient.md`; the training recipe "native preference training" from the program of diagnostic training programs (document 36, the row of the table "H64 composed gradient: P10"); the raw data are in this same folder; the command is `pwsh -NoProfile -File .../P1001/Run-Experiment.ps1`. The completed updates are counted separately from the errors of saving; there are no unperformed arms.

## What was changed

One axis is checked: **the numerical agreement of two ways of obtaining one and the same derivative** of the exact loss function of preference training with respect to two weights pinned in advance.

In plain words. A model is trained to prefer a right answer to a wrong one: it is shown a pair "good answer / bad answer", and by one step the weights are shifted towards the good one. For such a step to make sense, the direction and the size of the shift that the training code derives by a formula must match the same quantity computed crudely and independently: we change one weight by a tiny quantity in the plus direction and in the minus direction, recompute the loss twice and divide the difference in half.

- **Arm A** is the analytical derivative that the product preference trainer computed by its backward pass inside the only real step on the training row "the sign of the difference 9−4". It is recovered exactly from the first accumulator of the optimizer: in a fresh optimizer the accumulators begin from zero, therefore after exactly one update the first accumulator equals the product of the share (1 − 0.9) and the derivative, and the second the product of the share (1 − 0.95) and its square. This gives two independent restorations: the sign and the size from the first accumulator, only the size from the second.
- **Arm B** is an independent central finite difference of the same loss value on separate copies of the common start. The finite difference does not call the optimizer and does not touch the executed graph of the real step.

The source code: the preference trainer `11.DPO/DpoTrainer.cs` (the sum of the logarithmic probabilities of the answer is lines 1116–1149; the exact loss function lines 1215–1231; the backward pass over the logarithmic probabilities lines 1152–1201; the application of the optimizer lines 1299–1306) over the composite model `03.TransformerModel/LlmModel.cs` with the adapters of the query projection and of the value projection.

Where the lesson writes the skill: into the named matrices of the low-rank adapters of the first layer. Who reads it: the ordinary generator of text `09.Inference/TextGenerator.cs` in the panel before and after the step.

A and B are not two copies of the code. There are no copies of the product training algorithm in the experiment at all: the admission of the data, the projection of the content, the materialisation of the exact pair, the recipient, the profile of execution, the legal admission of the teacher, the lease of the training, the mandate for a change, the trainer and the step itself are real product objects. Only three product functions (the sum of the logarithmic probabilities of the answer; the exact loss function together with the stable logarithm; the strength of the contribution of the training vector) are transferred into a separate file `P1001/src/DiagnosticSeam.cs` literally, without a single change of the formulas, so that arm B computes exactly the same scalar. That the transfer is faithful is proved by a direct comparison: the loss of the seam and the loss of the real step without the multiplier of the contribution matched up to the ninth digit: 0.693147182 against 0.693147182.

A separate finding about the method: **in this product path there is no limitation of the gradient by the norm**. The application of the optimizer calls the AdamW step without a cut-off of the length of the gradient, therefore "the raw derivative before the limitation" and "the applied one" are identical here, and the demand of the passport to take the derivative before the limitation is fulfilled trivially.

## What it was checked on

The common trained start: the saved checkpoint `_shared-learned-starts/h64-rms-row/v1`. The fingerprint of the weights matched the one named in the passport: `8721dd57b11fa61b11acf37c337611129891a1d3096ae0392a89455d6d58fdec`. All the other inputs are reconciled with the manifest of the set before the first access to the model. The configuration: vocabulary 256, context 64, hidden size 64, one layer, 4 query heads, 2 key-value heads, intermediate size 176; low-rank adapters only at the query projection and the value projection, rank 4, amplification 8, dropout 0.

The donor optimizer of supervised training (the step counter 400) is kept as provenance and **not imported**: for the new epoch of preference training a separate fresh optimizer with the counter 0 is created. The reference model got the same weights of the common start and did not change even once.

The parameters of the preference training are the actual ones, read from the trainer itself: learning rate 1e-5, weight decay 0.01, AdamW 0.9 / 0.95 / 1e-8, the coefficient of the divergence from the reference 0.1, the exact sum over the answer.

The training row is taken as bytes from the donor file: the prompt "C# result sign: 9-4 =", the preferred answer "+", the rejected one "-". The material of the pair is compared with the donor one: the prompt is 21 characters, the answer 1 character, the token number of the preferred character is 43, of the rejected one 45, the mask of the answer covers exactly one position. The fingerprint of the exact pair: `cd65b09cbe7a643103cec3d21af863ea20cbd5d237263c0c6ba11182b33c6c39`.

The panel of four rows was read before and after the step: two training ones ("9−4", "4−9") are counted separately as the retention of the previous skill, two examination ones ("8−3", "3−8"). The reference of the answer, the literal sign of an ordinary integer difference, is computed independently, written to disk **earlier** than its consumer and read back already from disk; it was not passed into the generation.

The coordinates are pinned in advance and were not chosen after seeing the result: the zero index of the matrix B of the adapter of the query projection of the first layer (the binding `lora.block_0000.q_proj.lora_b`) and the zero index of the matrix B of the adapter of the value projection of the first layer (the binding `lora.block_0000.v_proj.lora_b`).

**The planned and the actual budget** (they matched completely, there are no superfluous operations):

| Operation | Plan | Fact |
|---|---:|---:|
| Forward passes of the model, in all | 36 | 36 |
| — the panel before the step | 4 | 4 |
| — the reference model inside the step | 2 | 2 |
| — the model being trained inside the step | 2 | 2 |
| — the finite difference | 24 | 24 |
| — the panel after the step | 4 | 4 |
| Backward passes | 4 | 4 |
| — training ones inside the step | 2 | 2 |
| — control ones with a zero upper gradient | 2 | 2 |
| Updates of the optimizer | 1 | 1 |
| Ordinary outputs of one character each | 8 | 8 |
| Computations of the loss by the finite difference | 12 | 12 |
| Initial runs | 0 | 0 |

The counters of the forward and backward pass of the step itself are not assumed but recorded by the product observer of the step phases: reference passes 2, passes of the model being trained 2, backward passes 2, applications of the optimizer 1.

## What came out

The main table is the agreement of two ways of obtaining the derivative. Arm A is one and the same for all the rows: it is the derivative of the step itself. Arm B was computed separately at each value of the perturbation step.

| Indicator, unit and scope | A before | A after | B before | B after | Change and meaning |
|---|---:|---:|---:|---:|---|
| Derivative of the loss with respect to the weight of the query adapter, zero index, step 0.001 | not applicable | −0.169275938 | not applicable | −0.169277191 | absolute error 1.25e-6; agrees |
| The same, step 0.003 | not applicable | −0.169275938 | not applicable | −0.169267257 | absolute error 8.68e-6; agrees |
| The same, step 0.01 | not applicable | −0.169275938 | not applicable | −0.169250369 | absolute error 2.56e-5; agrees |
| Derivative of the loss with respect to the weight of the value adapter, zero index, step 0.001 | not applicable | −0.066283235 | not applicable | −0.066310167 | absolute error 2.69e-5; agrees |
| The same, step 0.003 | not applicable | −0.066283235 | not applicable | −0.066290299 | absolute error 7.06e-6; agrees |
| The same, step 0.01 | not applicable | −0.066283235 | not applicable | −0.066283345 | absolute error 1.10e-7; agrees |

The tolerance of the passport is a largest absolute error of 1e-4 or a relative one of 1e-2 at least on an agreed range of the step. All six comparisons fitted into the absolute tolerance with a margin of no less than four times; the largest relative error is 4.1e-4. Not one finite difference turned out to be near zero (threshold 1e-6), therefore the rule "compare a near-zero quantity only by the absolute error" was not applied; it was ready and written in the code.

The second, independent restoration of the size of the derivative is from the second accumulator of the optimizer: 0.169275942 against 0.169275938 (the divergence 4.6e-9) and 0.066283237 against 0.066283235 (the divergence 2.4e-9). The two accumulators are filled by different formulas, therefore this is a separate comparison and not a repetition of the first.

The multiplier of the contribution of the training vector equals 1.0833334 (the normalised weight of the pair 1, the strength of the contribution 1.0833334). It is exactly by this that the trainer multiplies the derivative of the loss, therefore the numbers −0.183382273 and −0.071806841 came into the optimizer, and the same numbers without the multiplier were compared with the finite difference.

**The link "derivative → transition of the optimizer → change of the weights and accumulators → fingerprint of the pair" is saved entirely**: the step counter of the optimizer 0 → 1; the weight of the query adapter 0.02612099 → 0.026130987, the weight of the value adapter −0.059857797 → −0.05984779 (the shift is +1.0e-5 in both, which corresponds to the learning rate 1e-5 with a saturated ratio of the accumulators); the first accumulator −0.018338231 and −0.0071806856; the second 0.0016814533 and 0.0002578112; the fingerprint of the exact pair is recorded. The observer of the checkpoints received the same step 1 and the same accumulators as the public export of the trainer. An omission of the derivative or a substitution of the transition of the optimizer would have failed this link.

**The guards and the oracles: all of them were satisfied:**

| Guard | Result |
|---|---|
| A zero external upper gradient does not change the derivative on an already built graph | changed arrays 0, the largest change is exactly 0 |
| The saving and the restoration of the real numbers of the gradient around the control | restored exactly, bit for bit |
| The values of the untouched coordinates after the restoration match exactly | 12 of 12 perturbations |
| The reference model is unchanged | fingerprint before = fingerprint after |
| The frozen base is unchanged | fingerprint before = fingerprint after |
| The state does not change during the reading of the panel | proved by the fingerprints of the weights, the base, the accumulators, the generator and the adapters before and after each panel |
| The margin of the preference at the start equals zero | 0.000000: the model being trained and the reference model start identically |
| The half-sum of the margins under a symmetric perturbation is close to zero | no worse than 3.6e-4; this confirms that the scores of the reference are taken right |

**The panel before and after the step** (the actual answer and the independent reference):

| Row | Prompt | Reference | Answer before | Answer after | Preference of the right sign before | after | Meaning |
|---|---|---|---|---|---:|---:|---|
| Training 1 | "C# result sign: 9-4 =" | + | + (right) | + (right) | 1.861236 | 1.874308 | the skill is retained, the confidence grew by 0.013072 |
| Training 2 | "C# result sign: 4-9 =" | − | + (wrong) | + (wrong) | −0.198426 | −0.207451 | 0 → 0: neither an acquisition nor a retention |
| Examination 1 | "C# result sign: 8-3 =" | + | − (wrong) | − (wrong) | −0.478857 | −0.470832 | 0 → 0: neither an acquisition nor a retention |
| Examination 2 | "C# result sign: 3-8 =" | − | − (right) | − (right) | 0.386183 | 0.378269 | the answer is retained, the confidence decreased by 0.007914 |

The cost of the real transition of the training: one step took 670.9 ms by the wall clock, 234.4 ms of processor time and 9 864 816 bytes of allocations. The whole run of the host of the experiment: 7 004 ms of wall clock, 2 844 ms of processor time, the peak of the working set of the process 71 073 792 bytes. The build is 250.2 s (limit 600), the run 18.9 s (limit 1200). Layers of the model 1; trainable arrays of parameters 4, frozen 12; named bindings of adapters 4. The levels of a logical unit and of a logical flow are not applicable: the experiment works at the level of the model, its preference trainer and its output.

## The gains and the deteriorations

**A gain on the axis being checked.** The analytical derivative of the exact loss function of preference training on the real product path is numerically confirmed by an independent central finite difference at both coordinates pinned in advance and at all three values of the perturbation step, with a margin under the tolerance of no less than four times. It is additionally confirmed by the second accumulator of the optimizer. This is a success on this axis and in this domain.

**What improved next to it.** The confidence in the right answer on the training row of the step grew: the preference of the right sign 1.861236 → 1.874308.

**The deteriorations next to it, named honestly.** On the second training row the model answers wrong both before and after, and its preference of the wrong sign strengthened slightly (−0.198426 → −0.207451). On the second examination row the answer remained right, but the confidence decreased (0.386183 → 0.378269). The first examination row is wrong both before and after. Two rows, "4−9" and "8−3", are 0 → 0; they are **not** declared either an acquisition or a retention.

A growth of the accuracy of the answers was not promised and not obtained: the panel before and after gives the same 2 right answers of 4. This is expected: one step with a learning rate of 1e-5 shifts the weights by 1e-5, and the experiment checks the correctness of the derivative and not the quality.

## The limit of the conclusion and the candidate of a change

**What the measurement proves.** On this common start, on this preference pair, for these two coordinates of the first layer the derivative that the product preference trainer computed and gave to the optimizer is numerically right: it matches the independently recomputed quantity. The transition of the training took place for real: the regular chain of the admission is passed entirely, the step counter of the optimizer 0 → 1, the adapters changed, the reference and the frozen base did not.

**What the measurement does not prove and what remained open.**

1. **Two** coordinates of four trainable arrays are checked: this is neither a law about all the weights nor a check of the other layers (there is one layer here).
2. One common start, one seed of randomness, one run; the spread was not estimated.
3. The agreement of the derivatives says nothing about the quality of the answers; a growth of the accuracy is not measured and not obtained.
4. **The way of taking the analytical derivative.** It is restored exactly from the first accumulator of a fresh optimizer after the only transition 0 → 1 and is not intercepted between the backward pass and the optimizer. It cannot be intercepted: the product step provides no point of observation between the backward pass and the application of the optimizer: the observation of the phases of the step (`DpoStepVectorTiming`) is private and has no callbacks, the observer of the publication (`DpoTrainerPublicationObserver.BeforePolicyFinalMove`) fires already after the application of the optimizer and the zeroing of the gradients, and the application itself (`DpoTrainer.ApplyOptimizer`, line 1299) is private and cannot be overridden. The restoration is exact, but it is a restoration and not an interception.
5. **The place of the control of the zero upper gradient.** It is performed on an already built graph of an independent copy of the common start and not on the graph of the step itself, for the same reason: the product step does not expose its graph. The saving and the restoration of the real numbers of the gradient around the control is performed and checked bit for bit.
6. **The way of access to the regular chain.** Some of its steps are declared visible only to the projects' "own" assemblies: the project of preference training opens its internal members to three assemblies, the project of continuous training to four others, and a separate isolated host of the experiment is not in these lists. The accessibility of the product did not change, not one guard was switched off: the internal members are called by reflection as a narrow experimental adapter, by exact names, with all the checks. The list of the members actually reached is recorded in `metrics.json`.
7. The time, the processor time and the allocations of memory are taken in one run and are noisy; no causality is established by them.
8. An independent check by another worker was not performed.

**A candidate change for Luba's decision.** The experiment does not require an edit of the product code: the derivative being checked is right. The candidate is not a correction of a defect but a **permanent point of observation**: add to `11.DPO/DpoTrainer.cs` an optional observer of the step that is called exactly between the last backward pass and the application of the optimizer (between lines 985 and 1001) and exposes the gradients read-only. This would make such a check an interception instead of a restoration, would allow the control of the zero upper gradient to be performed on the graph of the step itself and would not require reflection. The main code is not changed automatically; no new runs were performed for the sake of composing the report.

The raw data: `before.json`, `arms.json`, `after.json`, `metrics.json`, `status.json`, `derivative-comparison.json`, `gold-oracle.json`, `source-hashes.json`, `build.log`, `run.log`, `head.txt`, `authority-salt.bin`, the directory `checkpoints`.
