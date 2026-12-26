# E-OPT-STEP: the optimizer step number is read without copying the accumulated estimates m and v

Domain: documentation of C# code. Executor: Kiro, the Autopilot mode (the name of the base model is not presented in the session).
Checker: the check was not performed.
Status: completed. Sources: [the passport card](../../../cards/N62-neural-update-costs.md#queue-opt), [the launch passport](study.json), [provenance](provenance.json), [input](train.jsonl), raw data [arm A](A/arm-result.json) and [arm B](B/arm-result.json), [the source manifest](C:/Projects/llm_mvp_core/35.ExperimentsV2/Experiments/Rp01Micro/E-OPT-STEP/source-manifest.json).

## What was changed

One factor. In `DpoTrainer.ExecuteWithPublication` (lines 1228–1245 at ref `62bcc8f`) the step number for the RNG capture callback is taken by the expression `ExportOptimizerState().Step`. This export, for the sake of one number, creates a full portable copy of the accumulated estimates m and v. A separate snapshot for the rollback is made after it and is still needed.

A: full original copies of three files. B: only the first reading of the step at the project-LoRA recipient goes through checked metadata without copies of m and v. The changes, all only in arm B:

- `public AdamWPortableMetadata ReadPortableMetadata(...)` was added to `TrainingLoop.Optimizers.AdamW`; it repeats the order and the kinds of refusals of `ExportPortableState`: the checks of bindings, skipping parameters without an accumulated state, then `ValidateStateEntry`, `HasValidShape` and the reconciliation of `TotalElements`;
- the immutable types `AdamWPortableParameterMetadata` and `AdamWPortableMetadata` were added to `AdamWPortableState.cs`: the name, shape and lengths of the estimates, but without the arrays themselves; the header checks are the same: format version, non-negative step, limit of the number of records, limit of the name length in UTF-8, a ban on repetitions. Two limits were opened from `private` to `internal` inside the copy, so that the metadata are checked with exactly the same values;
- `RequireAllowedMetadata` was added to `DpoProjectLoraRecipient`, repeating `RequireValid` and the reconciliation of each name, shape and length from `RequireAllowedState`;
- a private `ReadOptimizerStepForRandomState()` was added to `DpoTrainer`: for project-LoRA the metadata reader and this validator, for the others the former full export.

Only the argument expression was switched. At a null callback the operator `?.` does not evaluate the argument, therefore the metadata reader is not called either. The transfer of the estimates themselves, publication, rollback and the external calls `ExportOptimizerState` at the owner did not change and cost the same in both arms.

## What it was checked on

The two lessons of the card verbatim, the order D-T1 → D-T2, batch 1, exactly two updates per arm. The input sha256 `abb353b3…` is the same as in N62-R1 and N62-R2. The initial state is the real saved B0 `rp01-csharp-small/v1` of step 1, weights `a65887cc…`, manifest `c5f4f7da…`, 55 tensors and 39 base ones, three canonical loads per arm.

The build: three full experimental libraries of 101 files plus a thin executable on the boundary of 27 ready assemblies; three files enter the arms here, because the factor touches both the optimizer and the trainer. The provenance check of the replaced assemblies passed in all projects of both arms. External teachers, scorers, Evaluate and Generate: zero.

The cold step 1 starts with empty m and v, therefore there is no saving of the payload there; step 2 reads the already accumulated estimates after the first real lesson. There are 53 248 trainable coordinates in 16 adapter tensors.

The budget by the plan: one build per arm, 4 calls of `StepVector`. Actually the same. Beyond the budget, separately: the build and the run were divided into two scripts after the case in N62-R2, where a long combined process broke off between the build and the training; one launch of the build script was started before the file itself was written and was stopped without consequences; the preparation script is tooling beyond the exact list of Host-root files.

## What came out

The training took place and matched fully in the arms.

| Indicator, unit and scope | A before | A after | B before | B after | Change and meaning |
|---|---:|---:|---:|---:|---|
| Policy hash, all 55 tensors | `2ba6bd6d…` | `7676e8b1…` | `2ba6bd6d…` | `7676e8b1…` | matched bytewise |
| Changed adapter tensors, of 16 | — | 16 | — | 16 | a real writing of the parameters |
| Changed base tensors, of 39 | — | 0 | — | 0 | the base is frozen bitwise |
| Reference hash | `2ba6bd6d…` | `2ba6bd6d…` | `2ba6bd6d…` | `2ba6bd6d…` | the reference did not change |
| DPO loss, steps 1 and 2 | — | 0.91264373 / 0.9189987 | — | 0.91264373 / 0.9189987 | matched |
| Preference margin, step 2 | — | −0.009629821 | — | −0.009629821 | matched and is still negative |
| Pair accuracy, step 2 | — | 0 | — | 0 | matched |

Readback in both arms: optimizer step 2, the optimizer bytes equal the live ones, the fresh weights equal the live ones, the RNG state is reopened.

The cost of two real updates:

| Reading and scope | A | B | B−A |
|---|---:|---:|---:|
| **Bytes allocated** | 3 764 994 488 | 3 764 526 544 | **−467 944** |
| Backward pass, ms | 12 124.42 | 8 307.64 | −3 816.78 — the factor does not change this |
| Forward pass of the reference, ms | 9 929.33 | 9 037.39 | −891.94 — the factor does not change this |
| Forward pass of the policy, ms | 9 699.43 | 8 364.67 | −1 334.76 — the factor does not change this |
| `applyOptimizer`, ms | 3 222.78 | 1 900.47 | −1 322.31 — the factor does not change this |
| Rest of the step outside these phases, where the step reading lies, ms | 11 629.63 | 10 159.81 | −1 469.82 (−12.6 %) |
| Total training time, ms | 50 068.55 | 40 665.43 | observation, causality not established |
| CPU time, ms | 37 687.50 | 35 828.13 | observation, causality not established |
| Peak working set of the process, bytes | 840 916 992 | 1 045 463 040 | **+204 546 048 — worse in B** |
| Generation 0 garbage collections | 193 | 189 | four fewer |

## The gains and the deteriorations

There is a gain in allocations and it is deterministic: **−467 944 bytes**. The card's computation for 53 248 accumulated coordinates gives `8M ≈ 425 984` bytes of the payload of the two arrays only. The measured value is larger than the computation, which agrees with the fact that together with the payload 16 record objects with their read-only wrappers are also not created; I do not make an exact decomposition of the remainder. The share of the total volume is small: 0.012 % of 3.76 GB. There are four fewer generation 0 garbage collections.

The training did not change at all: the final weights, moments, both losses, margin, accuracy matched; 16 of 16 adapter tensors changed; the base stayed frozen; the state was saved and reopened.

A worsening, and a large one: the peak working set of the process in B is higher by 204 546 048 bytes. The card warned about this: removed allocations change the memory risk profile, and the process peak might not decrease. Smaller allocations gave a larger peak here.

## The limit of the conclusion and the candidate of a change

The measurement proves: reading the step number through checked metadata does not change the training at all and deterministically removes about 468 KB of allocations per two updates, keeping the same checks of the recipient, names, shapes and lengths.

The measurement does **not** prove a gain in time, and here this is seen even more clearly than in N62-R2. The area of the step where the changed reading lies fell by 12.6 %, and the untouched phases more: `applyOptimizer` by 41.0 %, the backward pass by 31.5 %, the forward pass of the policy by 13.8 %. That is, the common difference between the processes is larger than the effect of the factor and covers it completely. With one process per arm and a fixed order, the time axis does not resolve this.

Also not measured: the quality of answers (the card sets Evaluate and Generate to zero), the behaviour with big models, where `M` is large and the saving would grow linearly, and the cause of the growth of the memory peak.

The transfer candidate: `11.DPO/DpoTrainer.cs` and `04.TrainingLoop/Optimizers/AdamW.cs`: for the project-LoRA recipient take the step number for the RNG capture from the checked metadata, without creating a portable copy of m and v. The mandatory conditions, not checked by this experiment: keeping all former checks and the order of refusals, unchangedness of the external calls `ExportOptimizerState` at the owner and unchangedness of the full codec for the transfer itself, publication and restoration. The growth of the memory peak requires a separate analysis before the transfer. The main code is not changed by this experiment, the decision about the transfer is up to Luba.
