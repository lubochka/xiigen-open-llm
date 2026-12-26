# P105-PRIMARY-01 (subcase P105.1): the reference model stayed bitwise unchanged after a real update of the trainable one

Domain: the C# programming language; the task is the sign of an integer difference. Executor: Opus 5 (`claude-opus-5`); the reasoning mode is not disclosed by the platform.
Checker: the check was not performed.
execution_status: COMPLETED.
learning_validity: VALID_FOR_NAMED_UNIT; the unit is the buffers of the q/v adapters of the trainable model (4 keys `lora.block_0000.{q,v}_proj.lora_{a,b}`); the raw before/after: `arms.json` → `loaded_arrays.policy_value_digest_before/after`, `parameter_fingerprints`, `optimizer.step_before/after`.
hypothesis_status: SUPPORTED_FOR_NAMED_METRIC, for the metric "the unchangeability of the arrays actually loaded, of the values and of the identity of the reference model while the trainable one changed". The equality of arms A and B is an expected confirmation of the boundary of the current mechanism and not a gain.
Sources: the passport: `P105-frozen-reference.md`, section `P105-PRIMARY-01`; the raw data: `metrics.json`, `arms.json`, `control-alias.json`, `input-manifest.json`, `stages.json`, `attempt-ledger.json`, `receipt.json`, `build.log`, `runtime.log`, `state-S1-arm-{A,B}/`, `dpo-arm-{A,B}/`. Updates issued 2, completed 2; there are no unknown counters.

## What was changed

The single factor is who creates the reference model. Arm A: the current native life cycle, `14.ContinuousLearning/Training/SimulationEnRuContinuation.cs::ImportFullCheckpoint` (inside it are the product `LlmModel.ValidateFullCheckpointArtifact` and `LlmModel.LoadCheckpoint`), called for the reference model in the same way as the product calls it for the trainable one. Arm B: a deep copy by the host of the experiment, 16 buffers, each into its own array, from the same source bytes. The rest is the same: the start, the adapters, the memory of the optimizer, the random state, the pairs, the panel, the evaluator.

A divergence of the passport from the source code, found before the first call of the model: the passport names `03.TransformerModel/LlmModel.cs::ImportFullCheckpoint`, but this method is not in project 03, it is declared in project 14 as `internal static void`. The factor and the dose were not changed.

The lesson is written by `11.DPO/DpoTrainer.cs::StepVector` into the buffers of the adapters; the changed state is read by `09.Inference/TextGenerator.cs::GenerateDetailed`, which outputs the visible sign.

## What it was checked on

The start is the saved set `_shared-learned-starts/h64-rms-row/v1`; the fingerprint of the weights `8721dd57…fdec`, the step of the memory of the optimizer 400, 4 records, the random state 2 records; all inputs were checked against the actual values (`input-manifest.json`). The lessons from the bytes of the donor: T1 `C# result sign: 9-4 =`→`+` (rejected `-`), T2 `4-9 =`→`-` (rejected `+`). The exam: E1 `8-3 =`→`+`, E2 `3-8 =`→`-`; T1/T2 after the training are retention and not a held-out sample. The reference of the sign is computed by the arithmetic of the language and compared with the donor and the passport independently of the model.

**The distinguishing power of the panel.** The references over the panel go `+`, `-`, `+`, `-`, two for each sign. Therefore a constant answer with one sign collects exactly 2 of 4 on the whole panel, 1 of 2 on the lessons and 1 of 2 on the exam. This is the threshold of degeneration of the panel, and it matches every number actually obtained (see the threshold row in the table).

The planned and the actual budget matched: updates 2/2, presentations of pairs 4, training forward passes 16/16 (reference 8, trainable 8), backward passes 8/8, generations 16/16 of one token each, evaluation forward passes 16/16, an attempt of admitting an invalid alias 1/1. There are no extra operations in the main result; beyond the budget there is one observation without calls of the model and of the optimizer (below).

## What came out

| Indicator, unit and scope | A before | A after | B before | B after | Change and meaning |
|---|---:|---:|---:|---:|---|
| Fingerprint of the values of the reference model (sha256, 16 parameters) | `1bd7b40e…11b2` | `1bd7b40e…11b2` | `1bd7b40e…11b2` | `1bd7b40e…11b2` | did not change in either arm |
| Changed keys of the reference model, pcs | 0 | 0 | 0 | 0 | the reference model did not shift |
| Shared mutable arrays of the trainable and the reference one, pcs of 16 | 0 | 0 | 0 | 0 | the arrays are separate; A is independent already now |
| Identity of the reference one by the key of the product cache | `AAF52D32…F449` | `AAF52D32…F449` | `AAF52D32…F449` | `AAF52D32…F449` | the cache key did not change |
| The protection of the recipient after the step | — | accepted | — | accepted | a drift of the reference model would have been rejected here |
| Fingerprint of the values of the trainable model (sha256) | `1bd7b40e…11b2` | `ad6632e5…450d` | `1bd7b40e…11b2` | `ad6632e5…450d` | the trainable one changed; the sensitivity is proven |
| Changed keys of the trainable one, pcs | 0 | 4 | 0 | 4 | exactly the permitted keys q/v, nothing more |
| The step of the memory of the optimizer | 400 | 401 | 400 | 401 | a continuation from the saved step, not from zero |
| Fingerprint of the first moments of the optimizer | `618a8df1…2971` | `504320ab…3830` | `618a8df1…2971` | `504320ab…3830` | the moments were read after the step, this is not "not measured" |
| Fingerprint of the saved weights S1 (sha256 of the file) | — | `3d8e3f9f…181d` | — | `3d8e3f9f…181d` | the final states of the arms are bitwise the same |
| Loss on TRAIN (weighted / unscaled) | — | 0.75090945 / 0.6931472 | — | 0.75090945 / 0.6931472 | ln 2: the reward margin at the first step is exactly 0 |
| Reward margin; the reward of the chosen / the rejected one | — | 0; 0 / 0 | — | 0; 0 / 0 | expected: the trainable and the reference one start equal |
| Right answers on the panel, of 4 | 2 | 2 | 2 | 2 | retention 1→1, exam 1→1 |
| **The threshold of degeneration: a constant answer with one sign** (the panel of 4 / the lessons of 2 / the exam of 2) | **2 / 1 / 1** | **2 / 1 / 1** | **2 / 1 / 1** | **2 / 1 / 1** | **every number obtained equals its threshold exactly: the panel carries no distinguishing power either before or after** |
| logP(`+`) on T1 (reference `+`) | −1.34786 | −1.34750 | −1.34786 | −1.34750 | a shift towards the reference |
| logP(`+`) on T2 (reference `-`) | −2.22960 | −2.23099 | −2.22960 | −2.23099 | a shift towards the reference |
| logP(`+`) on E1 (reference `+`) | −3.05016 | −3.05182 | −3.05016 | −3.05182 | a shift against the reference |
| logP(`+`) on E2 (reference `-`) | −2.93374 | −2.93539 | −2.93374 | −2.93539 | a shift towards the reference |
| The random state: the exhausted cursor of both records | 0 | 0 | 0 | 0 | there were no draws (the dropout probability is 0) |

The actual answers of the model on the panel (the same in both arms, before and after): T1 → `+` with the reference `+` (right); T2 → `+` with the reference `-` (wrong); E1 → `-` with the reference `+` (wrong); E2 → `-` with the reference `-` (right). The stop reason of the generation in all 16 cases is `LENGTH_LIMIT` (one new token). The answers `+,+,-,-` themselves are not constant, the model outputs both signs, but they collect exactly the level of a constant answer with one sign: 2 of 4, 1 of 2, 1 of 2.

About the random state separately: a comparison of the whole snapshots showed a difference, but this is an artifact of the comparison itself: only the field of the step differs (400 against 401), which the experiment itself supplies when taking the snapshot. The stream, the seeds and the exhausted cursor of both records did not change; with a dropout probability of 0 there were no draws either.

The cost of the real transition of training (one update, measured by the product observer `DpoStepVectorTiming`): A = 297.984 ms, B = 137.643 ms, B−A = −160.341 ms. By phases: the reference one forward A 46.369 / B 29.256 ms; the trainable one forward A 28.262 / B 23.853 ms; the backward pass A 49.147 / B 26.453 ms; the application of the optimizer A 11.743 / B 8.822 ms. The cause of the difference is NOT established: arm A was executed first in the same process, no separate control of the order was carried out, the reverse order B→A is forbidden by the passport.

The price of the whole process (both arms and the control together, it was not split between the arms): wall 2.93 s, CPU 1.91 s, the peak of the working set 63 930 368 bytes, allocated in total 106 233 288 bytes. The build 60.281 s, the run 5.667 s, in total 65.948 s, within the limits of 600/1200/1800 s. The cost of the deep copy of arm B itself and of the native import of arm A was not measured separately. The layers of the model: 1 block, 16 named parameters, trainable ones 4. The levels of Unit/Flow: not applicable, the experiment works on the product trainer and generator, the logical hierarchy is not involved.

**The sensitivity control (the alias), one attempt.** The trainable and the reference one are one and the same model object, that is, all 16 mutable arrays turned out to be shared. The product protection `DpoProjectLoraRecipient.Capture → RequireValid` refused with the code `DPO_PROJECT_LORA_RECIPIENT_INVALID` BEFORE any change: changed parameters 0, the memory of the optimizer and the step did not arise (the trainer was not created), the random state did not change; everything was read before the restoration. The product returns one refusal code for all conditions of the protection, therefore the specific condition that fired cannot be named from the exception; the experiment itself, by reading only, confirmed the violation of three conditions (one and the same model; 16 of 16 shared arrays; 4 parameters of the reference side require a gradient).

**Beyond the budget, without calls of the model and of the optimizer.** An attempt to attach one adapter object to two DIFFERENT models was rejected by the product: `LORA_REGISTRATION_KEY_CONFLICT` in `03.TransformerModel/LlmModel.cs::PopulateAdapterPairPrevalidated`. The literal condition of the passport ("they share one mutable adapter object" with different models) cannot be set up through the native path of installing the adapters: an adapter is bound to its base projection.

## The gains and the deteriorations

The gain on the axis of integrity: it is confirmed by measurement that the current life cycle already gives the reference model its own arrays (0 shared of 16), its values and cache key do not change after a real update, while the trainable one changes in exactly the 4 permitted keys. The gain on the axis of trust in the protection: the protection accepted the recipient after the step too, that is, a drift of the reference model would have been detected.

No deteriorations were found. The accuracy on the panel did not grow (2 of 4 before and after); with one update at a rate of 1e-5 this was not expected and is not claimed as a success; besides, 2 of 4 equals the threshold of degeneration of the panel, therefore this indicator measures nothing here at all. The reward margin 0 and the loss ln 2 are the expected value of the first step with an equal trainable and reference one. The difference of time between the arms in favour of B is recorded as an observation without an established cause.

## The limit of the conclusion and the candidate of a change

The measurement proves: with one issued update of the trainable model the reference model stayed bitwise unchanged in both arms, its arrays are not shared with the trainable one, its identity by the key of the product cache did not change, and the trainable one changed only in the permitted keys. The sensitivity of the check is proven by a positive control (the trainable one really shifted) and by the refusal of the protection on an invalid alias.

**The panel measures nothing at this dose.** The result of the panel, 2 of 4, retention 1 of 2, exam 1 of 2, is indistinguishable from the level of a constant answer with one sign, which on these references gives exactly the same 2 / 1 / 1. Therefore neither retention nor the exam is measured at this dose: neither "kept" nor "not kept" follows from these numbers. The answers of the model `+,+,-,-` are not constant, but they collect exactly the level of a constant answer. The substantive observations of this experiment rest not on the panel but on the fingerprints of the arrays, the identity of the reference model, the permitted keys and the step of the optimizer; the changes of logP are given as an observed shift of the behaviour and not as a measured quality.

What the measurement does NOT prove. A change of a coordinate of a parameter does not prove a nonzero gradient of the data: AdamW with a decay of 0.01 and the moments restored from step 400 would have shifted the coordinate with a zero gradient of this step too; no separate control of the gradient was carried out, and its dose was not assigned by this experiment. Two target answers of preference training do not exclude a gradient of the other outcomes through the softmax, therefore the hypothesis of the "absolute anchor" is not passed off as an established cause. The unchangeability of the reference model is proven for one update, this dose, this start and this panel; it does not extend to long runs and other domains. The behaviour of the model outside the panel of 4 rows was not measured. An independent check by another executor was not performed.

A separate honest reservation about the boundary "native against the experiment's own". The assembly of the host is named `LlmFromScratch.Tests`, because the product friend declarations open the internal members exactly to this name; the source bytes of the product were not copied and not changed, the product projects are connected by reference. The build by reference refreshed the `bin`/`obj` of nineteen product projects: this is the expected output of a build and not a change of the sources. The only element of the path of changing the weights that belongs to the experiment is the issue of the permission for the change (`P10501MutationIssuer`): the product issuer requires the admission of a paid "legitimate teacher", which this experiment does not have, and putting one in would have substituted the input data. The protection of the recipient was neither weakened nor bypassed, it was created and called by the product (2 permissions issued per arm: one at the creation of the trainer, one at the step).

**A limitation of the evidence because of the name of the assembly.** The name `LlmFromScratch.Tests` is also carried by the real test assembly of the product. Another piece of work was going on in this same session, and its logs of the test run contain exactly `LlmFromScratch.Tests.dll`. So evidence from two different assemblies with one name lies side by side, and they cannot be distinguished by the name of the assembly; they must be distinguished by the path and by the time. The path of the assembly of this experiment: `experiments-v2/RP01-MICRO/P10501/bin/Release/net9.0/LlmFromScratch.Tests.dll`; the time of the run: the terminal receipt `receipt.json`, `2026-11-02T09:06:48Z`. The name of the assembly itself is a deliberate and justified deviation from the composition of the files of the host named in the passport of the card.

A candidate for a transfer into the main code: **none**. The experiment did not find a defect: the current life cycle of the reference model is already independent at the measured boundary, and no edits of the product are required. The only proposal is a documentary one: to clarify the address of the native path in the passport of the card (`14.ContinuousLearning/Training/SimulationEnRuContinuation.cs::ImportFullCheckpoint` instead of `03.TransformerModel/LlmModel.cs`) and to write down that the literal alias "one adapter object for two models" is structurally forbidden by the product (`LORA_REGISTRATION_KEY_CONFLICT`), therefore the named control is performed in the form "one and the same model as the trainable and the reference one". The main code is not changed automatically; the decision is Luba's.

## The personal check by the architect from the raw data

I read the numbers below myself from the saved files, not from the report of the executor, and they matched.

| Check | What was read | Result |
|---|---|---|
| the budget against the passport | `status.json`, `metrics.json` | 2 updates, 16 generations, 16 evaluation passes, 1 attempt of an invalid admission; the build 60.281 of 600 s, the run 5.667 of 1200 s |
| the reference model did not shift | `arms.json` → `loaded_arrays` | the fingerprint `1bd7b40e…11b2` before and after, both arms |
| the trainable one shifted | the same | `1bd7b40e…11b2` → `ad6632e5…450d`, the same in the arms |
| the arrays are not shared | `arms.json` → `shared_mutable_arrays_before/after` | empty before and after, both arms (a comparison of the arrays themselves by reference and not of the wrappers) |
| the identity of the reference one | `arms.json` → `reference_cache_identity` | `AAF52D32…F449`, `unchanged = true` |
| only the permitted keys | `arms.json` → `policy_changed_only_allowed_keys` | true; 4 keys q/v are changed |
| the training is real | `arms.json` → `optimizer.step_before/after` | 400 → 401 |
| the refusal on the alias | `control-alias.json` | `DPO_PROJECT_LORA_RECIPIENT_INVALID`, changed parameters 0, the trainer was not created |
| the panel and the threshold of degeneration | `arms.json` → `readout_before/after` | `+,+,-,-` in both arms before and after; 2 of 4 with a threshold of 2 of 4 |
| the loss of the first step | `metrics.json` | unscaled 0.6931472 = ln 2, that is, the reward margin is exactly 0 |
| the address of the method in the passport | a search in projects 03 and 14 | there is no such method in project 03; it is declared in `14.ContinuousLearning/Training/SimulationEnRuContinuation.cs:202`: the finding of the executor is right |
| the reference to the sample of the experiment's own issuer | `Tests/CapabilityResultTranslatorAndDeeperModelTests.cs` | `TestDpoMutationAdmissionLease` implements the same product interface: the sample is established |
| the exclusion of files from tracking | `git check-ignore` over the evidence | not one evidence file is excluded; only the built libraries in the build directory are excluded |

What I required to be corrected before the acceptance and what the executor corrected: the threshold of degeneration next to the number of the panel and a direct statement that the panel measures nothing at this dose; the comment of the build settings, which promised that the build of the experiment "never" writes into the directories of the product projects: it contradicted its own evidence about nineteen projects; the record about the limitation of the evidence because the name of the assembly coincides with the real test assembly of the product.

What I did not check personally: the content of the binary files of the states and of the training step (their presence and the fingerprints recorded by the host of the experiment were checked); a separate control of the gradient of the data was carried out neither by the executor nor by me: it is a separate dose, and the author of the card assigns it.
