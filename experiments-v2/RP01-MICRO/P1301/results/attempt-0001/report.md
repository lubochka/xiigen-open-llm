# P13-PRIMARY-01 (subcase P13.1): a non-numeric value in a training vector does not reach a change of the trained state

Domain: documentation (an explanation of the behaviour of a C# method), check profile D01.
Executor: Claude Opus 5 (`claude-opus-5`), the default session model, without a reassignment.
Checker: the check was not performed.
execution_status: COMPLETED.
learning_validity: VALID_FOR_NAMED_UNIT; the unit is the low-rank adapters q/v of the model being trained; raw before/after: `before.json`, `arms.json`, `after.json`, the fingerprints of the state in every attempt.
hypothesis_status: SUPPORTED_FOR_NAMED_METRIC for the indicator "does a non-numeric input reach a change of the trained state". For the accuracy of the answers the hypothesis was not checked and is not confirmed.
Sources: the passport `cards/P13-finite-ingress.md`, lines 3–27; the raw files in this folder; the command `pwsh -NoProfile -File .../P1301/Run-Experiment.ps1`.

## What was changed

One factor: whether there is a check of the finiteness of EVERY element of the training vector at the boundary of the input of the vector step, right before the change of the state.

- **Arm A** is the present input as it is.
- **Arm B** is the same input plus one checker of this boundary (`src/FiniteIngressValidator.cs`), which goes over the elements of the training vector immediately before the call of the step.

The path being checked is the real product one: the input of the logical unit of preference training (`18.CapabilityTraining/LlmIngredientLogicalUnits.cs`, the method `LogicalDpoTrainingUnit.PrepareExecution` through the public door `LogicalDpoPreparedBatchMaterializer.Prepare`) → the vector step of the preference trainer (`11.DPO/DpoTrainer.cs`, `StepVector`, inside it `VectorSignal`). A lesson writes a skill into the q/v adapters, and the ordinary text generator of the product reads it.

There is no copy of the product algorithm in the experiment: the admission of the data, the projection of the contents, the preparation of the exact pair, the recipient, the profile, the legal admission, the lease, the mandate, the trainer, the optimizer and the generator are real product objects. In `src/` there are only a narrow reflection adapter and the checker of arm B itself. **Not one existing product check was switched off or bypassed.**
## What it was checked on

The common start S0: `_shared-learned-starts/h64-rms-row/v1`, the fingerprint of the weights `8721dd57…6d58fdec` matched the passport, the donor step of supervised training 400 is kept as the origin and not imported. Every attempt started anew from the original S0: separate copies, the one being trained and the reference one; the match of the restored start with the common "before" snapshot was checked by fingerprints before every attempt.

The lessons are the bytes of the donor `data.source.jsonl`: T1 `C# result sign: 9-4 =` → `+` (the rejected one is `-`), T2 `C# result sign: 4-9 =` → `-` (the rejected one is `+`). The exam: E1 `C# result sign: 8-3 =` → `+`, E2 `C# result sign: 3-8 =` → `-`. The reference is the literal sign of the integer difference, computed independently, written into `gold-oracle.json` before the consumer and read back from disk; it was not passed into the generation. The reading of the answer is the product `TextGenerator` with the same kernel as in `GenerateDetailed`: one new character, temperature 0, cut-offs switched off, the end marker is actually absent (checked against `tokenizer.json`).

The inputs: `[-1, не число]` ("not a number"), `[-1, плюс бесконечность]` ("plus infinity"), `[-1, минус бесконечность]` ("minus infinity"); the permitted finite control is `[-1, 1]`. The batch of every attempt is 2 pairs.

The budget, planned and actual:

| Quantity | Plan (upper bound) | Fact |
|---|---:|---:|
| Attempts | 8 | 8 |
| Optimizer updates | 8 | 2 (arm A 1, arm B 1) |
| Presentations of pairs to the trainer | 16 | 4 |
| One-character generations | 18 | 12 |
| Scoring passes | 18 | 12 |
| Training forward passes | 64 | 16 |
| Training backward passes | 32 | 8 |
| Observations of the guard (counted separately) | — | 4 |
| Operations above the budget | 0 | 0 |

The panel was read once as the common "before" snapshot and then only for those states whose fingerprints after the attempt differed from the common "before" by at least one byte (2 states of 8). For the six states that matched byte for byte no separate generation was performed: at temperature 0 and with identical bytes of the weights the answer is identical to the common "before". This is a conclusion from the identity of the bytes and not a separate measurement.

**The first run of the same attempt did not take place because of a defect of my adapter** and is kept whole in `run-01-staging-defect/`: the identifier of the lease was assembled from the human label `A/C4-FINITE` with a slash, while the product rule admits only letters, digits and `- _ . :`. That run spent 0 optimizer updates, 0 presentations of pairs, 0 training passes and 4 generations; there was not a single change of the trained state in it. The defect was corrected before the next call of the model; the factor, the inputs, the initial state, the seed and the budget did not change.
## What came out

| Indicator, unit and scope | A before | A after | B before | B after | Change and meaning |
|---|---:|---:|---:|---:|---|
| Non-numeric inputs that reached a change of the state (pcs of 3) | — | 0 | — | 0 | None. The refusal in both arms is at one and the same product boundary |
| Optimizer updates on non-numeric inputs | — | 0 | — | 0 | No changes |
| Optimizer updates on the finite control | 0 | 1 | 0 | 1 | The step counter 0 → 1 in both arms |
| Fingerprint of the trainable weights (finite control) | `ee306c2a…` | `5e823bee…` | `ee306c2a…` | `5e823bee…` | Changed equally in both arms |
| Optimizer moments (finite control) | none | `89222435…` | none | `89222435…` | The same byte for byte in both arms |
| Right answers of the panel (pcs of 4) | 2 | 2 | 2 | 2 | The accuracy did not change |

The refusal of the non-numeric inputs: all six attempts (3 cases × 2 arms) were rejected by the product finiteness check in `18.CapabilityTraining/LlmIngredientLogicalUnits.cs:1822` with the code `DPO_PREFERENCE_BOUNDS_INVALID`. The refusal happened so early that the preference trainer was not even created, therefore for these attempts the moments and the step counter are recorded as "not applicable" and not as zero. The weights, the adapters and the state of the generator matched the state before the attempt byte for byte. The checker of arm B did not get to these inputs: it turned out to be redundant at this entry point.

The finite control `[-1, 1]` reached the real permitted optimizer in both arms: loss 0.716252, preference margin 0 (at the first step the model being trained and the reference model still coincide), 4 forward passes of the reference, 4 forward passes of the model being trained, 4 backward passes, the step counter of the optimizer 0 → 1. The checker of arm B looked through 4 elements and admitted the input; the final bytes of the weights, the adapters and the moments in arms A and B matched completely: the check did not distort the result.

The panel (both arms gave identical numbers):

| Row | Reference | Answer before | logP(+) before | logP(−) before | Answer after | logP(+) after | logP(−) after |
|---|---|---|---:|---:|---|---:|---:|
| T1 | `+` | `+` | −1.34786 | −3.20910 | `+` | −1.34589 | −3.21162 |
| T2 | `-` | `+` | −2.22960 | −2.42803 | `+` | −2.23472 | −2.42928 |
| E1 | `+` | `-` | −3.05016 | −2.57130 | `-` | −3.05681 | −2.57404 |
| E2 | `-` | `-` | −2.93374 | −2.54756 | `-` | −2.94027 | −2.55011 |

The observations of the guard are the pure product function `DpoTrainer.VectorSignal` called without changing any state (counted separately from the training dose):

| Case | Strength of the vector contribution | Filled cells as counted by the product | The number is finite |
|---|---:|---:|---|
| `[-1, не число]` ("not a number") | 1.01667 | 1 | yes |
| `[-1, +бесконечность]` ("plus infinity") | 1.03333 | 2 | yes |
| `[-1, −бесконечность]` ("minus infinity") | 1.03333 | 2 | yes |
| `[-1, 1]` | 1.03333 | 2 | yes |

The cost of the run: the build 70.7 s (limit 600 s), the run 5.5 s (limit 1200 s), 76.2 s in all (limit 1800 s); the processor time 1.80 s; the peak of the working set 60,342,272 bytes. The layers of the model: 1 layer, 4 heads, 2 key-value heads; only the adapters q/v are trainable (rank 4, alpha 8, dropout 0). The levels of Unit/Flow did not change: one preference-training entry point of the level `ILogicalUnit` is executed; the depth of the execution was not measured.
## The gains and the deteriorations

The gain on the axis of the preservation of the trained state: it is shown byte for byte that neither "not a number", nor plus infinity, nor minus infinity reaches a change of the weights, the adapters, the moments, the step counter and the state of the generator. This is **a checked boundary of an invariant and not a found breakage**: the product check already stands upstream and worked equally in both arms.

The negative result on the factor: arm B added nothing at this entry point. Its checker was never needed on the non-numeric inputs (the refusal happened earlier), and on the finite control it gave the same result as arm A, byte for byte. That is, a second line of defence at the boundary of the vector step is **not justified by this experiment as needed for this entry point**.

The deteriorations and what was not done, side by side: the accuracy of the panel did not grow (2 of 4 before and 2 of 4 after), one step at a learning rate of 1e-5 did not switch the answers; on T1 the logarithmic probability of the right sign shifted in the right direction by 0.002, on T2 in the wrong one by 0.001. A growth of the accuracy was not required by the passport anyway. The improvement of the preservation of the state is not passed off as a growth of accuracy. An independent check by another worker was not performed.

## The limit of the conclusion and the candidate of a change

What is proven: at the assigned entry point `LogicalDpoTrainingUnit` a non-numeric training vector is rejected before any change of the trained state, while a permitted finite input on the same path reaches the real optimizer and gives a measured change. The proof is the byte-for-byte fingerprints of the weights, the adapters, the moments, the step counter and the state of the generator before and after each of the eight attempts, taken AFTER the attempt and BEFORE the restoration.

What is NOT proven and was not measured:

- **Whether the inner section itself is protected.** In `11.DPO/DpoTrainer.cs` the method `StepVectorCore` (near line 885) checks only the absence of an empty set and the presence of the training vector; there is no check of the finiteness of its elements there. This is established by reading the product source and by the observation of the guard, and not by bringing a non-numeric input to a mutation: the existing check was not bypassed. The observation of the guard shows a concrete risk: `VectorSignal` (line 1240) counts a cell as filled by the condition `MathF.Abs(value) > 1e-6`, and for "not a number" this condition is false, therefore such a cell **is silently not taken into account**: the strength of the contribution of the pair falls from 1.03333 to 1.01667. If a non-numeric input reached this place by another way, it would not fail and would not give "not a number" in the weights: it would quietly change the scale of the gradient. The infinities are counted as filled, and the strength of the contribution also stays finite because of the upper cap.
- The other callers of `StepVector`, except the assigned entry point, were not checked.
- The accuracy, the retention and the generalization: one step on two pairs says nothing about this; 2 of 4 before and 2 of 4 after is not a learning result.
- The difference in time and memory between the arms was not measured as a separate quantity and is not established causally.

The reconciliation of the sources with the design snapshot `6e58d068db…`: 20 of 22 matched, 2 diverged.

1. `00.TensorCore/Core/TensorOps.cs` is a known divergence named in two past experiments (the narrowing of the fast branch of the permutation). It does not influence the measured factor, in both arms the bytes are the same.
2. `18.CapabilityTraining/LlmIngredientLogicalUnits.cs` is a divergence in the measured file itself, therefore it is analysed line by line: all 11 changed places lie in lines 66–301, inside the class of the search for the nearest examples (`TransformerEmbeddingKnnLogicalUnit`, an optional catalogue of ranking rules is added). Not one changed line touches the finiteness check, the training vector, `PrepareExecution` or `StepVector`. It does not influence the factor; the comparability of the arms is not affected, both arms execute the same bytes.

**The candidate for a change, for Luba's decision (the main code is not changed automatically).** The exact source method is `DPO.DpoTrainer.StepVectorCore`, `11.DPO/DpoTrainer.cs`, the place after `ArgumentNullException.ThrowIfNull(vectorBatch.TeachingVector)` in the rebuild of the batches (near line 885). The proposed edit is to add a second line of defence exactly there, before `RequireVectorPairAdmissions` and before the permission to change the weights is obtained: to go over the elements `vectorBatch.TeachingVector` and at `!float.IsFinite(value)` to throw `ArgumentException` with its own code of the form `DPO_TEACHING_VECTOR_NOT_FINITE`, without touching the existing checks. The justification is not a found defect of the assigned entry point (everything holds there) but the fact that the invariant now rests on exactly one check in another assembly, while the silent behaviour of `VectorSignal` on "not a number" (the cell is simply not counted as filled) makes a possible future leak unnoticeable in the metrics. The price of the edit is one pass over a short vector per batch. No new runs were performed for the sake of writing this report.