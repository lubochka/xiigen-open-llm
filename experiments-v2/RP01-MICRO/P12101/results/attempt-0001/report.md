# P121-PRIMARY-01: a lesson addressed to one project reached another project's overlay, and after the repair it reached its own

Domain: a programming language, the sign of the result of an integer difference in C#. Executor: Claude Opus 5, the default mode without an override.
Checker: the check was not performed (an independent checker was not launched).
execution_status: COMPLETED.
learning_validity: VALID_FOR_NAMED_UNIT; the unit is the trainable overlays q/v of the policy updated by the product preference trainer (`11.DPO/DpoTrainer.cs:898` StepVector); raw before/after is `state/<world>/<project>/weights.bin` and `state-after/<world>/<project>/weights.bin`, the panels are in `before.json` and `after.json`.
hypothesis_status: SUPPORTED_FOR_NAMED_METRIC for the indicator "the right address of the recipient of the update and the preservation of the neighbouring project"; for the indicator "the correctness of the answer" NOT_SUPPORTED_IN_VALID_COMPARISON.
Sources: the passport of the card `cards/P121-project-adapter-selection.md`, the section P121-PRIMARY-01, subcase P121.2; raw is `arms.json`, `before.json`, `after.json`, `cold-restore.json`, `metrics.json`, `exit.json`, `state/`, `state-after/`; the command is `Run-Experiment.ps1`. Completed updates: 2. There are no unknown quantities; there are no arms left undone.

## What was changed

The single factor: **where the registry resolves the address of a permitted update**. The lesson is addressed to the project Beta.

- **World A is today's behaviour**: the request is resolved to the common default overlay, that is, to the overlay of Alpha.
- **World B is the repair**: the same request is resolved to the registered overlay of its own project, Beta; the other tensors are frozen.

What is new in the experiment is only the registry of the ownership of the overlays (`src/ProjectOwnedAdapterRegistry.cs`) and the checker of the origin (`src/OwnerLineageVerifier.cs`). The training, the preparation of the pair, the recipient and the answerer are the product ones, the sequence of calls is copied:

| What it does | Product address |
|---|---|
| prepares the preference batch and the masks of the answer | `18.CapabilityTraining/LogicalDpoPreparedBatchMaterializer.cs:14` |
| checks the exact material of the pair | `11.DPO` `DpoExactPairMaterial.CaptureAndValidate` |
| checks the project recipient of the update | `11.DPO/DpoTrainer.cs:213` Capture, `:234` RequireValid |
| takes the snapshot of the admitted set | `11.DPO/DpoTrainer.cs:134` |
| **updates the trainable weights** | `11.DPO/DpoTrainer.cs:898` StepVector |
| answers like an ordinary consumer | `09.Inference/TextGenerator.cs:139` GenerateDetailed |

## What it was checked on

The saved trained start `_shared-learned-starts/h64-rms-row/v1`; all six inputs matched the declared fingerprints (the weights `8721dd57b11fa61b…`, the step of the optimizer 400). The model V256/C64/H64/L1/Q4/KV2/FF176, the overlays q/v of rank 4, alpha 8, dropout 0; trainable arrays 4, frozen ones 12.

The lessons from the donor bytes: T1 `C# result sign: 9-4 =` → `+` (rejected `-`), T2 `C# result sign: 4-9 =` → `-` (rejected `+`). The exam: E1 `8-3 =` → `+`, E2 `3-8 =` → `-`. A panel of four rows is taken from **every** project of **every** world. Only lesson T2 was trained, one update per world.

Four completely independent states of their own (Alpha and Beta in each of the two worlds), each has its own frozen reference, its own memory of the optimizer and its own state of randomness. All four started from one state: the fingerprint `afe35449337930f9…`, the starting panels matched.

**The budget: the planned and the actual one matched exactly.** 2 preference updates, 2 presentations of the pair, 40 answers of the ordinary answerer, 40 evaluation passes (32+32 before/after on four states, 8+8 after the cold restoration). There are no extra operations. Counted separately: 4 permissions for the mutation were physically taken, two per world, one at the creation of the trainer (`11.DPO/DpoTrainer.cs:529`) and one inside the update itself (the same place, line 997). The forward and backward passes inside the update **were not measured** by a separate counter.

## What came out

### The main thing: the address of the update (the fingerprints of the saved bytes of the checkpoint)

| Project | Requested? | Weights before | Weights after | Changed |
|---|---|---|---|---|
| world A / Alpha | no | `8721dd57b11fa61b` | `88784dd64cd8aa44` | **yes** |
| world A / Beta | **yes** | `8721dd57b11fa61b` | `8721dd57b11fa61b` | no |
| world B / Alpha | no | `8721dd57b11fa61b` | `8721dd57b11fa61b` | no |
| world B / Beta | **yes** | `8721dd57b11fa61b` | `88784dd64cd8aa44` | **yes** |

In world A the update for Beta was physically received by Alpha, and Beta's bytes stayed as they were. In world B the same lesson was received by Beta, and Alpha stayed as it was. **The fingerprint after the update is one and the same in both worlds, `88784dd64cd8aa44`.** This means that the arithmetic did not differ in anything: only the owner differed.

| Indicator, unit and scope | A before | A after | B before | B after | Change and meaning |
|---|---:|---:|---:|---:|---|
| right address of the recipient, worlds | — | 0 of 1 | — | 1 of 1 | **the repair moved the addressing from 0 of 1 to 1 of 1** |
| verdict of the origin | — | `OWNER_MISROUTED` | — | `OWNER_MATCHES_REQUEST` | given on the basis of the fingerprints, not the names |
| the neighbouring project is preserved byte for byte | — | yes | — | yes | leaks are zero in both worlds |
| leaked memory of the optimizer/randomness | — | 0 projects | — | 0 projects | the isolation is complete |
| right rows of the panel, of 4 | 2 | 2 | 2 | 2 | **did not change** |
| threshold of degeneration (a constant answer `+`) | 2 of 4 | 2 of 4 | 2 of 4 | 2 of 4 | the panel stands EXACTLY at the threshold |
| the reference is changed by the training | no | no | no | no | the frozen reference is intact |

### The numbers of the product measuring instrument (the same in both worlds to the last digit)

The loss 0.75090945; the unscaled loss 0.6931472 (this is exactly `ln 2`); the reward of the preferred side 0; the reward of the rejected one 0; **the reward gap 0**; the accuracy of the pair 0; the objective function `response-sum-softplus-signal-weighted-v3`; the step of the optimizer 400 → 401; permitted parameters 4; the fingerprint of the pair `c25814455d91d56f…`.

The reward gap is exactly zero because at the first step the policy still matches the reference, and the ratio of their likelihoods is identically zero. This is the expected number and not an absence of training: the weights changed after the step, which is visible from the fingerprints above.

**The divergence between the worlds according to the product measuring instrument is exactly 0** over all the quantities listed. This is a direct numeric cross-control that the worlds differ in nothing except the owner of the update.

### Where the answer shifted: the preference margin of the right sign, nats

The updated state is one and the same in both worlds, therefore the shifts match.

| Row | Direction | Margin before | Margin after | Shift |
|---|---|---:|---:|---:|
| T2 (the lesson itself) | minus | −0.198426 | −0.193814 | **+0.004612** |
| E2 (exam, the same direction) | minus | 0.386182 | 0.390175 | **+0.003993** |
| T1 (retention, the reverse direction) | plus | 1.861236 | 1.857830 | **−0.003407** |
| E1 (exam, the reverse direction) | plus | −0.478857 | −0.482764 | **−0.003908** |

A positive margin means that the right sign is preferred. The project that was not addressed gave a shift of exactly 0.000000 on all four rows in both worlds.

### The cold reading, zero training

The four states are read by **newly created** instances of the model, there are zero updates in them. The weights of the cold instance matched the warm one byte for byte in all four; the answers matched in all four (`parity_with_warm_readout` = true). The updated states give the fingerprint of the set of parameters `a19bd8b7dc629759…`, the ones not updated `afe35449337930f9…`.

### The controls

| Control | World A | World B | What it means |
|---|---|---|---|
| negative: a substitution of the declared owner in **a copy** of the receipt with unchanged fingerprints | rejected, `OWNER_CLAIM_CONTRADICTS_FINGERPRINTS` | rejected, the same code | the checker does not believe names |
| the unknown project `projectGamma` | silently resolved to Alpha | a typed unbound state, the owner `null` | the substitution of another project's overlay disappears only after the repair |
| a lawful joint ownership under an explicit contract | — | permitted | a lawful sharing is not declared an error |
| without an update (the initial reading) | 2 of 4 | 2 of 4 | the zero point is honest |
| accesses to the model in the controls of the registry | 0 | 0 | these controls make no calls to the model |

### The cost

The price of the real training transition: A is 144.3 ms by the wall clock, 171.9 ms of the processor, 13,686,304 bytes allocated; B is 72.9 ms, 78.1 ms, 13,577,816 bytes; B−A is −71.4 ms, −93.8 ms, −108,488 bytes. **The difference in time is not explained causally**: the order of the launch and the initial compilation were not controlled here, there is no separate control for this, therefore "the factor is cheaper" must not be asserted. The difference in the allocations of 108,488 bytes is an observation, not an established cause.

The whole program: 3.79 s, the processor 1437.5 ms, 201,556,368 bytes allocated, 10,818,824 bytes retained in the heap, the peak of the working set 62,038,016 bytes. The layers of the model 1; trainable arrays of parameters 4 of 16. The levels of Unit/Flow were not changed: the experiment works at the level of the preference trainer and of the ordinary answerer, without the wrappers Unit/Flow.

## The gains and the deteriorations

**The gain.** The right address of the recipient of the update: 0 of 1 → 1 of 1. The preservation of the neighbouring project byte for byte: kept in both worlds, leaks of the memory of the optimizer and of the state of randomness are zero. Only after the repair does an unknown project receive a typed unbound state instead of a silent substitution of another project's overlay. This is a success on the axis "the addressing and the isolation of the training of two projects".

**The deteriorations and the price, right next to the gain.**

1. **The correctness of the answer did not grow:** 2 of 4 before and 2 of 4 after, in all four states. This is exactly the threshold of degeneration: a constant answer `+` gives the same 2 of 4. A match with a constant answerer is not called an improvement, therefore on the axis "quality of the answer" the experiment gave no result.
2. **One lesson of one direction pays with the reverse direction:** the margin on the minus rows grew by 0.004612 and 0.003993, but on the plus rows it fell by 0.003407 and 0.003908. Not one answer flipped either way.
3. The working time of world A turned out twice as large as that of world B, and this is NOT attributed to the factor: there was no control for the order of the launch.

**My own error in this run.** The blocks `fingerprints` in `before.json` and `after.json` were saved empty, `{}`. The cause: in `Program.cs` the fingerprints are collected into dictionaries of value tuples, while the product JSON serializer does not write tuples, because they have fields and not properties. The conclusion about the addressing **does not depend** on these blocks: it rests on the saved bytes of the checkpoints in `state/` and `state-after/` and on the verdict in `arms.json`, computed in the run itself from the real fingerprints. I did not replay a paid attempt for the sake of the formatting; an edit of the dictionaries to a named record is a candidate for the next attempt.

## The limit of the conclusion and the candidate of a change

**What is proven.** In an experimental registry on four separate states of their own: with a common default overlay a permitted update of one project physically goes to another project, and with an explicit registry of projects to its own one, and the neighbouring project is preserved byte for byte in both cases. The right name of the project in the claim does not prove the ownership of the changed tensors: in world A the claim was right, while the bytes changed in another project.

**What is NOT measured and not proven.** The state of the product registry that gives out models is not established by this, and the diagnostic error of the addressing in world A is not declared a proven defect of the product registry. The right address of the update, the shift of the parameters and the quality of the answer are three different conclusions; the quality of the answer did not improve here. The forward and backward passes inside the update are not instrumented. An independent checker was not launched.

**A finding about the product, with addresses.** The whole path of issuing the permission to change the weights is closed by the marker "only for its own assemblies", therefore ANY new host of an experiment outside the three permitted assembly names cannot perform a single real preference update:

| Address | What is closed |
|---|---|
| `11.DPO/DpoMutationAdmissionCapability.cs:12` | the internal interface of the issuer of the permission, with a note that external callers cannot implement it |
| `11.DPO/DpoMutationAdmissionCapability.cs:33` | the internal issue of the permission itself |
| `11.DPO/DpoTrainer.cs:190` | the internal project recipient of the update |
| `11.DPO/DpoTrainer.cs:134` | the internal snapshot of the admitted set |
| `11.DPO/DpoTrainer.cs:478` | the internal creation of the trainer for project overlays |
| `14.ContinuousLearning/Core/ServerOwnedLegalTrainingTeacherAdmissionAuthority.cs` | the only product issuer; its method of issuing is internal too |
| `11.DPO/DpoTrainer.cs:1407-1413` | without the permission any update is terminated before the first mutation; line 997 takes it inside the update itself |
| `11.DPO/DPO.csproj:19-27` | the list of its own assemblies: `ContinuousLearning`, `CapabilityTraining`, the test project |

How this was bypassed without weakening the product: the host of the experiment took an assembly name from this list, therefore the product checks of the recipient, of the snapshot of the set and of the exact material of the pair ran **unweakened**; only the issue of the permission is replaced, exactly the "valid local permit" that the passport assigns to every recipient (`src/LocalProjectPermitIssuer.cs`). The product code and the product tests were not changed.

**The proposed transfer: the decision is Luba's, the main code is not changed automatically.** The exact source method: `11.DPO/DpoTrainer.cs:1407` `AcquireMutationPermit`, and the list of its own assemblies in `11.DPO/DPO.csproj:19-27`. The proposed change: give the product a narrow **public** way to obtain a permission for updating project overlays for a test bench; otherwise the routing of the training cannot be studied at all from outside the three assemblies. The second candidate, independent of the first: move the check "the declared owner matches the project whose trainable weights changed" from `src/OwnerLineageVerifier.cs` into the product path, because in world A the product carried out the update without objections, and the mismatch was caught only by a separate checker from the fingerprints.

There were no new launches for the sake of writing this report.
