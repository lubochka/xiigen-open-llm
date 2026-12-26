# P11-PRIMARY-01 (subcase P11.1): the training signal really reaches the embedding table, and it reaches exactly the place where it must

Domain: the documentation and the behaviour of C# code (the sign of the result of an integer difference).
Executor: Claude Opus 5 (`claude-opus-5`), the default model of the session, without an override; the mode is an ordinary executor run.
Checker: the check was not performed (an independent check by another worker was not launched).
execution_status: COMPLETED.
learning_validity: VALID_FOR_NAMED_UNIT; the unit is the embedding table `token_embedding.weight` (256 rows × 64 columns = 16 384 numbers); the raw before/after: `before.json` → `after.json`, step by step `arms.json`, in summary `metrics.json`.
hypothesis_status: SUPPORTED_FOR_NAMED_METRIC (the reachability of the table by the backward pass and the match with an independent addition); for the subject accuracy of the answer no hypothesis was set and none is confirmed.
Sources: the passport of the card `cards/P11-autograd-reachability.md` (the block `PRIMARY-2026-10-27:P11`), the contract `34-P-experiment-execution-contract.md`; the raw readings are `source-hashes.json`, `gold-oracle.json`, `before.json`, `arms.json`, `after.json`, `metrics.json`, `status.json`, the logs `build.log` and `run.log`. The performed updates are recorded separately from the errors of saving; there are no arms left undone.

## What was changed

The single factor is the link "the output of the embedding layer → the parent embedding table" in the backward pass.

The product path of the lesson: `00.TensorCore/Layers/Embedding.cs::Forward` → `03.TransformerModel/LlmModel.cs::Forward` → `04.TrainingLoop/Trainer.cs::TrainSupervisedNextTokenStep`. The present embedding layer itself has a fork (`Embedding.cs:44,59-79`): if the table is trainable, the output is created linked to it and receives a backward function that adds the contributions of repeated bytes into one row; if the table is not trainable, the output is created without any link.

- Arm B is the present product path without a single edit: the link is there, the row-wise addition works.
- Arm A is the assigned experimental ablation: the embedding layer is given an **untrainable view of the very same table** (a common storage of the numbers, the same bytes), therefore the product `Embedding.Forward` takes its second branch and creates an output **without a link to the table**. This is exactly the historical detached behaviour. The table registered in the model stays a trainable recipient of the lesson in this case: the training step still passes it to the optimizer.

The product sources and the product tests were not changed; the accessibility of the members of the product was not changed. The ablation is set up through a narrow experimental reflection adapter to three private places: `TransformerModel.LlmModel._tokenEmbedding`, `TensorCore.Layers.Embedding.<Weight>k__BackingField`, `TensorCore.Core.Tensor.<Storage>k__BackingField` (`src/NativeAccess.cs`, `src/EmbeddingReachabilityAblation.cs`). There is no copy of the product training algorithm in the experiment: the training is performed entirely by the real `Trainer.TrainSupervisedNextTokenStep` on the real `LlmModel`. Only two product formulas of the loss are carried over word for word (`src/ProductLossSeam.cs`), so that the independent brute-force control computes exactly the same scalar.

The fact that the factor is set was checked by a direct product call before the training: in arm A the output of the embedding layer does not require a gradient, in arm B it does (`arms.json` → `factor_proof`).

The pinning of the sources was performed over **all twelve** product files recorded in `source-hashes.json` and not over only some of them. The comparison was made before the first edit, only by read-only commands of the version control system: `git show <snapshot>:<path>` against `git hash-object <path>`.

**Eleven of the twelve matched byte for byte** with the pinned snapshot of the design `6e58d068db4de36b82afff49fd8a8f98eba8eb9c`: `Embedding.cs`, `LlmModel.cs`, `Trainer.cs`, `AdamW.cs`, `CosineWithWarmup.cs`, `Tensor.cs`, `Parameter.cs`, `Module.cs`, `TextGenerator.cs`, `LoraApplicator.cs`, `BpeTokenizer.cs`.

**One file did not match the snapshot: `00.TensorCore/Core/TensorOps.cs`**, the object `0f1118185c2d9adef098fa25357fae94c6b8e7ce` in the snapshot against `1cc7846516afb2c44248381420b3da55f5563f23` at the moment of the run. What changed there, in plain words: in the method `Transpose` (the permutation of the axes that attention uses in the transition "batch × positions × heads × width") a separate narrow branch appeared for rank 4 and the pair of axes (1,2)/(2,1); in it the destination is computed directly from the four sizes, without building an array of coordinates. All the other ranks and pairs of axes follow the former, untouched general branch. The comment of the product itself declares the output tensor identical element for element.

The consequence for this experiment, without exaggeration and without belittling. **It does not influence the measured factor and the comparability of the arms:** both arms were executed on one and the same build and on a numerically identical forward pass, and they differ only in the link "the output of the embedding layer → the table". The edit is declared as preserving the values, therefore it does not change the numbers of this report. **It can influence the memory allocations and the time**, but these quantities were not compared between the arms here anyway, see the section about the cost. This divergence must not be kept silent: the passport requires comparing exactly the mechanism that changed and pinning an agreed version, therefore a file-by-file comparison with the snapshot is now recorded in the raw data (`source-hashes.json`, the field `snapshot_comparison`).

The head of the branch at the moment of the run is `97d2d2cb6fbdc1f53e9e56a8eff74031bbc6dc68` (`head.txt`).

## What it was checked on

The start S0 is the shared saved set `_shared-learned-starts/h64-rms-row/v1`; all inputs are compared with the manifest of the set, the weights matched the fingerprint of the passport `8721dd57…fdec` before the first call of the model. The configuration: vocabulary 256, context 64, hidden size 64, 1 layer, Q4, KV2, FF176, the q/v adapters rank 4 alpha 8 dropout 0. The donor step counter of the optimizer 400 is kept as provenance and is **not imported**: under the exception of the passport the optimizer is created anew only for the embedding table (moments 0, counter 0). There is exactly one trainable array in each arm.

The lessons are the donor bytes `data.source.jsonl`, the framing prompt+response without an invented line feed: T1 `C# result sign: 9-4 =` → `+`, T2 `C# result sign: 4-9 =` → `-`. The exam: E1 `C# result sign: 8-3 =` → `+`, E2 `C# result sign: 3-8 =` → `-`. The reference is the literal sign of an ordinary integer difference; it is computed independently, written into `gold-oracle.json` **earlier** than the consumer appears, read back from disk and was not passed to the generation. The reading of the answer is the product `TextGenerator.GenerateDetailed` (1 new character, temperature 0, topK 0, topP 1, the end marker is verified to be absent); next to every answer a separate conditional forward pass was taken for logP(+) and logP(-) on the same request.

An honest deviation that must be named directly: the assigned product step `TrainSupervisedNextTokenStep` computes the loss over **the whole** sequence of the next character and does not accept a mask of the answer. The exact boundary of the answer is recorded in `before.json` (the answer is the last character, it is predicted by position 20 of 21), but it does not influence the loss of the lesson. The product was not changed for the sake of the experiment.

The budget, the assigned and the actual one matched exactly: 4 lessons per arm in the order T1, T2, T1, T2; in total 8 updates, 8 training forward and 8 training backward passes; the panel is 16 generations of one character each and 16 evaluating forward passes (4 rows for each of four states: A before, A after, B before, B after); initial and repeated runs 0. Actual presentations of characters to the embedding layer: 168. The learning rate is a constant 0.001, the weight 1, the norm clipping 1, the weight decay 0, AdamW 0.9/0.95/1e-8.

Separately, beyond the training dose, the **mandatory guards of the passport** were performed (they do not relate to the dose of training and are listed here explicitly): 19 forward and 1 backward pass of the model for the independent finite difference and the analytical gradient, 3 forward and 1 backward pass of the embedding layer alone for the proof of the factor and the independent oracle of addition.

## What came out

| Indicator, unit and scope | A before | A after | B before | B after | Change and meaning |
|---|---:|---:|---:|---:|---|
| Changed numbers of the embedding table, pcs of 16 384 | 0 | 0 | 0 | 1088 | A is exactly zero; B changed 1088 numbers: the training reached the table |
| Changed rows of the table, pcs of 256 | 0 | 0 | 0 | 17 | exactly those 17 rows that the lessons touch; there are no extra ones |
| Length of the vector of the change of the table | 0 | 0 | 0 | 0.0606851 | A has no shift at all |
| The largest change of one number | 0 | 0 | 0 | 0.00396260 | the order of the step 4 × 0.001, as expected from AdamW |
| Records of the moments of the optimizer for the table, pcs | 0 | 0 | 0 | 1 | in A the optimizer never created moments: there was no gradient at all |
| Step counter of the optimizer | 0 | 4 | 0 | 4 | both arms made 4 calls of the optimizer each |
| Right answers of the panel, pcs of 4 | 2 | 2 | 2 | 2 | the count did not change in either arm |

The losses of the lessons (the value before the update on this same lesson):

| Lesson | A step 1 | A step 2 | A step 3 | A step 4 | B step 1 | B step 2 | B step 3 | B step 4 |
|---|---:|---:|---:|---:|---:|---:|---:|---:|
| T1 | 1.1465623 | — | 1.1465623 | — | 1.1465623 | — | 1.3124774 | — |
| T2 | — | 1.2087754 | — | 1.2087754 | — | 1.9326441 | — | 1.6663141 |

In arm A the losses on the third and the fourth lesson repeated the first two to the last digit: the state of the model did not change. In arm B the losses moved: on T1 they grew from 1.1465623 to 1.3124774, on T2 they fell from 1.9326441 to 1.6663141.

The panel, every actual answer and the reference:

| State | Row | Reference | Actual answer | Right | logP(+) | logP(−) |
|---|---|---|---|---|---:|---:|
| A before | T1 | + | + | yes | −1.347864 | −3.209101 |
| A before | T2 | − | + | no | −2.229599 | −2.428025 |
| A before | E1 | + | − | no | −3.050160 | −2.571303 |
| A before | E2 | − | − | yes | −2.933742 | −2.547559 |
| A after | T1 | + | + | yes | −1.347864 | −3.209101 |
| A after | T2 | − | + | no | −2.229599 | −2.428025 |
| A after | E1 | + | − | no | −3.050160 | −2.571303 |
| A after | E2 | − | − | yes | −2.933742 | −2.547559 |
| B before | T1 | + | + | yes | −1.347864 | −3.209101 |
| B before | T2 | − | + | no | −2.229599 | −2.428025 |
| B before | E1 | + | − | no | −3.050160 | −2.571303 |
| B before | E2 | − | − | yes | −2.933742 | −2.547559 |
| B after | T1 | + | + | yes | −1.948076 | −4.564456 |
| B after | T2 | − | + | no | −2.335897 | −4.322301 |
| B after | E1 | + | + | yes | −2.457574 | −4.335692 |
| B after | E2 | − | + | no | −2.480694 | −4.332934 |

The panel of arm A after the training matched the panel before the training character for character and number for number; this is a direct consequence of the zero change of the table and not "a retention of a skill". The panels of both arms before the training matched completely, which confirms the same start.

The guards of the passport:

1. **Repeated characters are added into one row, absent ones stay zero.** The independent oracle of addition (`src/ScatterAddOracle.cs`) itself invented the upper gradient according to a pinned rule and itself computed the expected result by a direct enumeration of the positions; not one number is taken from the code being checked. The comparison over all 16 384 coordinates: divergences 0, the largest absolute difference 0, nonzero rows 17 expected and 17 obtained, rows with a repetition inside lesson T1 are 2 (the space occurs 4 times, "s" 2 times), the rows of absent bytes are exactly zero. The tolerance was declared in advance: absolute 1e-5, relative 1e-4 outside the region |expected value| < 1e-6; the actual divergence turned out to be exactly zero.
2. **Arm A with a zero decay and zero moments gives exactly a zero change of the table.** Fulfilled: 0 changed numbers on each of the four lessons and 0 in total; the optimizer never created moments for the table, because the gradient did not exist.
3. **Arm B is compared with the independent oracle**, see item 1.
4. **The reachable rows and the rows actually changed, the losses of the lessons, the actual answers with the sign, the time and the memory are recorded**, above and in `metrics.json`.

In addition an independent brute-force control (a central finite difference) was performed over nine coordinates pinned in advance, chosen before the run and not selected based on the result. The perturbation step is 1e-2; **this control's own tolerance is named explicitly and differs from the tolerance of the numeric identity**: relative 0.15 or absolute 2e-4. All 9 of 9 agreed; the largest relative divergence is 0.0773 (the row "9", column 31), the smallest 0 (the row "+"). The coordinate of the row "+", which is not in the inputs, gave exactly zero both analytically and by brute force.

The unchangeability of everything else: the fingerprint of the frozen base in both arms before and after matched, the fingerprint of the separate unchangeable reference model matched.

The cost of the real transition of training (the whole run, one measurement, without repetitions):

- the working time of the host of the experiment: 1676.8083 ms (according to the external stopwatch of the launcher 2.66 s including the start of the process);
- the processor time of the process: 1312.5 ms;
- the peak of the working set of the process: 66 220 032 bytes;
- the total memory allocations over the run: 129 204 304 bytes;
- the managed heap at the end: 7 335 424 bytes;
- the build: 25.2 s (limit 600 s), the run 2.66 s (limit 1200 s).

This run did not measure a separate cost of arm A and arm B: both arms were executed in one process in a row, therefore the difference of time must not be attributed to the factor. The layers of the model: 1 transformer block; trainable parameters 1 of all; the levels of Unit/Flow are not applicable, the experiment works at the level of the tensor core and the training loop.

## The gains and the deteriorations

The measured useful result on its own axis: **the reachability of the embedding table by the training is proven and matched the independent addition quantitatively**. The present product backward pass brings the signal to all 17 reachable rows and only to them, adds the contributions of repeated bytes into one row and leaves the rows of absent bytes exactly zero. The ablation of the same place gives exactly zero, so the observed change is caused precisely by this link and not by something else.

The deteriorations and the unpleasant observations that must be seen side by side:

- **The subject accuracy did not grow: 2 right of 4 before and 2 of 4 after in both arms.** Moreover, in arm B the composition changed: exam E1 became right and exam E2 wrong.
- **After four lessons arm B answers "+" on all four rows of the panel.** This is a constant answer and not a skill: the match 2 of 4 is explained entirely by the fact that for two rows the reference is "+". It must not be counted as retention or as a training of a subject distinction of the sign.
- **The losses of lesson T1 in arm B grew** (1.1465623 → 1.3124774), although the losses of T2 fell (1.9326441 → 1.6663141). The alternation of T1/T2 over four steps did not lead to a common improvement of both lessons.
- logP(−) in arm B fell on all four rows (for example, T1: −3.209101 → −4.564456): the model began to predict "−" systematically less often, which is the very mechanics of a constant answer.
- Arm A gives no useful result in quality: 0 → 0 here is not "retention" but a direct consequence of the absence of updates.

## The limit of the conclusion and the candidate of a change

What this measurement **proves**: with the present product code the backward pass really reaches `token_embedding.weight`; the analytical gradient of this table matches the independent addition by rows exactly (0 divergences of 16 384 with the tolerance 1e-5/1e-4) and the independent finite difference within its own tolerance (9 of 9, the relative divergence ≤ 0.0773 with a step of 1e-2); a break of exactly this link brings the update entirely to zero.

What it **did not measure and does not prove**: nothing about the subject quality of the answers (the accuracy did not grow and worsened in composition on one row); nothing about training beyond 4 steps, the recipient "only the embedding table" and this set of two lessons; nothing about the q/v adapters (they are frozen) and the other weights; nothing about masks of the answer, the assigned product step does not support them and computes the loss over the whole sequence; nothing about a separate cost of the arms, it was not separated in this run; the causes of the spread of the time and the memory allocations were not investigated and are not declared noise/JIT without a separate control, all the more so because one of the recorded product sources (`TensorOps.cs`) differs from the pinned snapshot, the analysis of this divergence and of its consequences is in the section "What was changed". The historical result `embedding-sft8-01` is neither repeated nor cancelled by this experiment.

A candidate change for Luba's decision (the main code is not changed automatically): **no edit of the product is required**; the link being checked in `00.TensorCore/Layers/Embedding.cs:59-79` works correctly, and the experiment confirms this. The useful candidate is not an edit of the code but the setup of the next experiment: the observation "after four lessons the model answers with one and the same sign on all rows" asks for a separate control of a constant answer in the panel (now this control is counted by hand from the table of the answers) and/or a lesson with a mask of the answer. The assignment of such an experiment is the work of the author of the card and not of the executor.

No new runs were performed for the sake of writing this report.

> Note of 28.10.2026 (executor): the report is clarified: the pinning of the sources is extended from five files to all twelve recorded ones, the only divergence from the snapshot (`TensorOps.cs`) and its consequence are named; the field of the file-by-file comparison `snapshot_comparison` is added to the raw data. The data and the experiment were not changed, no new runs or updates were performed.
