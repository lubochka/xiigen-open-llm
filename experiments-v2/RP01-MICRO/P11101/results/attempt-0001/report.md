# P111-PRIMARY-01: the correction of the answer changed the memory of the very owner that had given it, but only when the dispatcher looked for the owner using the execution trace

Domain: Orchestration (the order of actions of a unit; the check profile D08). Executor: Opus 5 (`claude-opus-5`), the default session mode, without a reassignment of the model.
Checker: the check was not performed (a separate independent worker was not launched; the self-check is named as such).
execution_status: COMPLETED.
learning_validity: VALID_FOR_NAMED_UNIT; the unit is the native `KnnLogicalUnit<string,string>`, the raw "before/after": `before.json`, `arms.json`, `after.json`.
hypothesis_status: SUPPORTED_FOR_NAMED_METRIC, for the metric "the reward hits the chosen owner"; this does not extend to other consumers of the reward.
Sources: the passport `P111-reward-credit.md` (SHA256 `e28fb83a…6adf`, 99 390 bytes), the source mechanism `21.AgentInfrastructure/Logical/KnnLogicalUnit.cs` (SHA256 `3dfc1e9f…d70a`, 28 052 bytes), the policy of owning the answer `21.AgentInfrastructure/Logical/IKnnAnswerSnapshot.cs` (SHA256 `a36324e2…9932`, 21 209 bytes), the command `pwsh -NoProfile -File .../P11101/Run-Experiment.ps1`, the assembly `P11101Experiment` (SHA256 `c8ee432b0a282f5e…`), exit code 0. The trainings that took place are counted separately from the errors of writing; unknown quantities are recorded as `null` with the cause, an arm left undone is "not measured".

## Five separate results

| Result | Value | What it means in plain words |
|---|---|---|
| process_status | COMPLETED | the process completed by itself, exit code 0 was read right after it (`exit.json`) |
| measurement_status | VALID | all 13 mandatory checks assigned in advance are accepted, including two controls of a corruption |
| budget_status | WITHIN_ASSIGNMENT | the expense is exact: 6 presentations of lessons, 14 native requests, 2 cold observations |
| hypothesis_result | SUPPORTED_FOR_ADDRESSING_METRIC | the addressing of the reward is measured and distinguished the arms |
| transfer_status | NOT_ATTEMPTED | there is no product consumer of this dispatcher: the passport calls it an experimental seam |

## What was changed

The single factor is **the addressing of the reward** and not the training algorithm. The training mechanism of the two arms is one and the same, byte for byte.

The source file and the method: `21.AgentInfrastructure/Logical/KnnLogicalUnit.cs`, the method `KnnLogicalUnit<TInput,TOutput>.Train` (line 160). The lesson writes the skill into three places at once: the word-piece vocabulary is trained (`BpeTokenizer.Train(text, vocabSize: 320)`, line 252), the neighbour index is built (`HnswIndex`, the addition of a vector, line 281) and the mapping of a request to an answer is put together. This skill is read by the ordinary consumer, `KnnLogicalUnit.ExecuteAsync` (line 351) through the contract `ILogicalUnit` from `00.Core/LogicalContracts.cs`. There are no neural updates here and there cannot be any by construction: it is a memory of a unit and not a weight model.

- **A**: the experimental dispatcher updates **the first registered** owner and ignores the chosen identifier. This is the ablation of the addressing assigned by the passport.
- **B**: the same dispatcher **looks for the owner by the chosen identifier**, which the execution trace carries explicitly.

The correction is performed in the same way in both arms: a native training on **the full set** of the owner chosen by the dispatcher with one replaced row, then a replacement of **only its** instance in the registry. The publication happens only after a successful training. An unknown owner is rejected **before** the training.

The product code is not changed by a single byte: two of its files are compiled into the host of the experiment with the same bytes (`Compile Include`), and their dependencies are connected by ordinary references to the projects `00.Core`, `01.Tokenizer`, `06.VectorSearch`.

## What it was checked on

Two different trained memories with **the same text of the request** and **different right answers**: exactly this makes the text of the request unfit to serve as the key of the owner:

- U1: the lesson "approve report" → "review";
- U2: the same request "approve report" → "archive";
- the correction for the case "U1 is chosen": → "review then notify";
- the correction for the case "U2 is chosen": → "archive then notify" (from an independent initial state);
- the third case: the chosen identifier `U-MISSING`, which is not in the registry.

The settings of the memory: 64 dimensions of the vector, one neighbour, the threshold of ordering a lesson 0. The initial state is two unchangeable trained memories; before every independent case **references** to them were returned into the registry, there was not a single repeated training for a restoration.

**The planned and the actual expense (they matched).** The scientific passport: 6 presentations of lessons (2 preparations + 2 cases × 2 arms × 1 correction), 6 native training calls, 14 native requests (2 initial + 8 after the publications + 4 in the case of an absent owner), 2 cold observations, in total 16 observations, of which 2 are not outputs of the model. Warm-ups 0, trainings for a restoration 0. The different inputs among the 14 requests are 2.

**The implementation controls are counted separately and are not part of the scientific passport:** 5 native requests, 1 cancelled request, **0 trainings**. Among them is one **deliberately extra** call with the same input: it increased the count of calls from 2 to 3 with an unchanged number of different inputs (2). There were no extra operations beyond this.

**The cold observations.** Before the registration `KnnLogicalUnit.Train` with an empty set returned the refusal `TRAINING_EXAMPLES_REQUIRED` ("At least one training example is required."), an empty model was not created, memory reads 0. This is an observation of the infrastructure `NO_TRAINED_UNIT` and not a prediction of the model; it must not be passed off as a performed update of the model, and it is not passed off as one here.

## What came out

| Indicator, unit and scope | A before | A after | B before | B after | Change and meaning |
|---|---|---|---|---|---|
| The answer of U1, the case "U1 is chosen" (literally) | review | review then notify | review | review then notify | the same: the chosen and the first registered one are one person, the arms matched lawfully |
| The answer of U2, the case "U1 is chosen" | archive | archive | archive | archive | the neighbour is kept in both arms |
| **The answer of U2, the case "U2 is chosen"** | archive | **archive** | archive | **archive then notify** | **arm A did not train the chosen owner; arm B did** |
| **The answer of U1, the case "U2 is chosen"** | review | **archive then notify** | review | **review** | **arm A gave the reward to another owner** |
| The reward hits the chosen owner, cases of 2 | not measured before the run | **1 of 2** | not measured before the run | **2 of 2** | +1 case in B |
| Updates of an owner that was not chosen, pcs | — | **1** | — | **0** | −1 in B |
| Lost cases (the chosen owner did not master the lesson) | — | 1 (U2 stayed at "archive") | — | 0 | the only training loss is in A |
| The refusal with an absent owner | — | before the training, `UNKNOWN_SELECTED_OWNER` | — | before the training, `UNKNOWN_SELECTED_OWNER` | both memories and the version of the registry are unchanged (6 → 6) |
| The identity of the memory object of the updated owner | 31249235 (U1) | 3400449 / 37804992 | 31249235 (U1) / 3586874 (U2) | 44205838 / 21702860 | the replacement of the instance is visible; the original objects are not touched |
| The confidence of the neighbour on its own request | 1 | 1 | 1 | 1 | did not change |
| The number of lessons per correction | 1 | 1 | 1 | 1 | the same |
| The time of one training transition, ms | 0.2567 and 0.1753 | — | 0.2401 and 0.1912 | — | the sum of A 0.4320, of B 0.4313, B−A = −0.0007 ms: below the resolution of the measurement, the difference is not established |
| Allocations per training transition, bytes | 33 752 | — | 33 752 | — | **B−A = 0**: the factor lies in the addressing and not in the price |
| The native time of the training from the manifest of the model, ms | 0.1669…0.2399 | — | 0.1849…0.2226 | — | the same order; the differences are not attributed to the arm |

**The cost of the real training transition.** A = 33 752 bytes and 0.2567 / 0.1753 ms per correction; B = 33 752 bytes and 0.2401 / 0.1912 ms; B−A in the allocations = 0 bytes. The preparation of the two initial memories: 85.202 ms and 284 344 bytes (2 lessons, 0 trainings for a restoration). The reading of the initial level: 40.188 ms, 17 464 bytes, 2 requests. The whole run: 681.586 ms by the clock, 3 457 232 bytes of allocations of the thread, 406.25 ms of the processor time **of the process**, the peak of the working set of the process 41 996 288 bytes, the retained heap at the end 4 183 176 bytes. The processor time and the peak of the working set **per arm are not measured (`null`)**: the first is below the step of the counter of the process, the second is measured by the process as a whole; the retained heap per arm is not measured either, because a forced garbage collection between the arms would have changed the conditions of the measurement.

A separate observation on time that is **not explained**: the very first training (U1) took 83.064 ms with 244 184 bytes, and the next one of the same form (U2) 0.454 ms with 33 752 bytes. This is the first call against the following ones; there is no separate control for the cause in the passport, therefore I do not declare step-by-step compilation, the order of the launch or "noise" a proven cause here.

**The layers and the levels.** There are no layers of a model: `model_layers_total` and `model_layers_trainable` = `null` with the cause "the path of a trainable memory of a unit". The level of the contract is the second one (`ILogicalUnit`), the same before and after; the executed depth is 1. The levels of a flow = `null`: a flow does not take part in this subcase, it is subcase P111.2, which is not assigned by this passport.

## The controls: the honest one, the corrupted one, a refusal and liveness

| Control | What was done | Result |
|---|---|---|
| The positive one | the honest receipt of the case "U2 is chosen", arm B, was given to the same checker | accepted: `ADDRESSED_CORRECTLY`. A checker that rejects everything would not be a correct acceptance |
| Corruption 1 | in **a copy** of the receipt the answer and the identity of the object of an owner **that was not addressed** were substituted, with the number of owners and the identifiers left unchanged | **rejected**: «после одной публикации изменилось владельцев: 2 (U1, U2); ожидается ровно один» ("after one publication the number of owners that changed is 2 (U1, U2); exactly one is expected") |
| Corruption 2 | in **a copy** of the receipt the name of the updated owner was substituted while the changed state stayed the same | **rejected**: «квитанция заявляет обновление U2, а фактически изменилась память U1» ("the receipt claims an update of U2, while in fact the memory of U1 changed"), and without a single new training |
| The independence of the checker | the checker received neither the name of the mutation, nor the name of the arm, nor a ready "yes/no" from the dispatcher; the right answer was brought by the passport as a separate field and was not recomputed from the corrupted data | fulfilled |
| The once-only delivery | one and the same reward was delivered to the same owner three times | the first is accepted, the second and the third are an empty operation with the explicit receipt `DUPLICATE_DELIVERY_IDEMPOTENT_NO_OP`; **new trainings 0** |
| The liveness of the memory of the neighbour | a separate control input "close ticket" | U2 answers "archive" with the confidence **0.6093** against 1 on its own request. The memory is alive, and the input is really consumed: the confidence changes with the input |
| Cancellation | a request with an already cancelled flag | the refusal `CANCELLED`, there was no access to the memory |

**An important honest reservation about the consumption of the input.** The answer of U1 to another text ("close ticket") stayed "review", the same as to its own request. With the assigned set of one row per owner and one neighbour the only row stays the nearest neighbour of any request, therefore **the answer is constant across inputs**. This is a limit of the assigned composition of the data and not a property of the addressing; a distinction of different requests is not measured by this passport. That the input is still read is visible from the confidence: 1 on its own request against 0.6093 on another one.

## The sensitivity of the families of the state

The conclusion about the addressing rests **only** on families verified to be sensitive; the ones not measured are not included in the denominator.

| Family of the state | Sensitivity | Why |
|---|---|---|
| The identity of the memory object | SENSITIVE | the correction creates a new instance, the replacement is visible |
| The actual answer to an ordinary consumer | SENSITIVE | the only family that reads the learned content in the ordinary way |
| The provenance of the given set | SENSITIVE | but it is **an input** of the training and not a reading of the memory: it serves as provenance, not as a proof of the state |
| The structural description of the trained model | **VACUOUS** | it is by construction insensitive to a correction of only the target answer: the number of rows, the dimensions, the number of neighbours and the composition of the ingredients are the same |
| The bytes of the trained word-piece vocabulary | **UNMEASURED** | the trained unit has no public way to output them; changing the accessibility of the product code is forbidden, and an invented fingerprint is forbidden |
| The bytes of the trained neighbour index | **UNMEASURED** | the same reason |

## The gains and the deteriorations

**The gain on the axis of addressing, the domain "orchestration":** the reward hits the chosen owner in 1 of 2 cases in A against 2 of 2 in B; updates of an owner that was not chosen 1 in A against 0 in B; lost training cases 1 in A against 0 in B. This is a success of exactly this metric and this subject topic; a growth of the accuracy of the answer was not required here and was not measured as a separate goal.

**The deteriorations and the zeros side by side.** There is no gain in price: the allocations per training transition are the same (33 752 bytes, B−A = 0), the difference in time −0.0007 ms is below the resolution of the measurement and is not explained by a cause. In the case "U1 is chosen" the arms **matched** lawfully (both hit U1, because the chosen owner is the first registered one): this is not a gain of B but a control of the invariant. Two families of the state stayed **unmeasured**. A distinction of different texts of the request was not measured at all. An independent check by a separate worker **was not performed**.

## The limit of the conclusion and the candidate of a change

**What the measurement proves.** On two native trained units with the same text of the request and different right answers a dispatcher that ignores the chosen identifier trained **another owner's** memory in one of the two cases: the chosen one was U2, while "archive then notify" was learned by U1, and U2 itself stayed at "archive". A dispatcher that looks for the owner using the execution trace hit the chosen owner in both cases, and the other owner's memory stayed unchanged both times: it was read **right after the publication, before the references were returned** to the initial states, with the same literal answer and the same identity of the object. The unknown owner is rejected **before** the training in both arms, both memories and the version of the registry are kept.

**What the measurement did not measure.** Arm A is **an assigned ablation of the addressing** and not a proven fault of the current product training coordinator `21.AgentInfrastructure/Loop/LearningEventScheduler.cs`: this coordinator only puts training events into a queue by domain and gives them out when idle, it does not choose an owner unit at all, therefore it cannot be called the culprit on the basis of this experiment. The new mechanism of a typed replacement **is not declared** a correction of all consumers of the reward. Subcases P111.2 (an edge of a flow) and P111.3 (a full negative control of the branches not chosen) **are not performed** by this run. What was checked is the behaviour of the experimental dispatcher over two memories with one row of the set each; the constancy of the answer across inputs is a limit of this composition of the data. **A separate limit of the measurement, set by the work order:** the mechanism under study is measured on THE SAME BYTES of the product files but through a COPIED COMPILATION PATH (`Compile Include` of the two source files in the host of the experiment) and not through an ordinary reference to the product project `21.AgentInfrastructure`. Therefore the result speaks of the behaviour of the mechanism itself but does NOT prove the behaviour of the same assembly built through the regular path of project 21 with all its thirteen dependencies.

**The exact transfer candidate for Luba's decision (the main code is not changed automatically).**

1. **Expose the identity of the trained state.** `KnnLogicalUnit` keeps the word-piece vocabulary and the neighbour index in private fields, while both have native outputs of their bytes (`BpeTokenizer.Save(Stream)` and `BpeTokenizer.ComputeStateSha256()`, `HnswIndex.Save(path)`). The proposed edit: add to `KnnLogicalUnit` one public method of the form `OperationResult<string> ComputeTrainedStateSha256()` that brings together the fingerprint of the vocabulary, the fingerprint of the exported index and the ordered mapping of the answers. This would close the two families of the state that now stay `UNMEASURED` and would give a proof of the replacement of the memory that does not depend on the identity of the object in the memory of the process.
2. **An explicit key of the owner in the reward.** In this experiment exactly one technique worked: the reward carries the chosen identifier of the owner, and the recipient is looked up in the registry and not by the order of registration or by the text of the request. If such a dispatcher is ever transferred into the product, its admission must reject an unknown owner **before** the training and provide once-only delivery by the key (launch, reward, owner); both properties are measured here.

No new runs were performed for the sake of writing this report. The raw evidence: `before.json`, `arms.json`, `after.json`, `metrics.json`, `status.json`, `stages.json`, `exit.json`, `raw/pre-call-budget.json`, `raw/source-identity.json`, `raw/cold-observations.json`, `raw/component-controls.json`, `raw/state-family-sensitivity.json`, `raw/budget-audit.json`, `raw/call-ledger.json`, `raw/progress-packets.json`, `state/S0.identity.json`, the logs `build-1.stdout.log` and `runtime.stdout.log`.
The text is clarified: a separate limit of the measurement about the copied compilation path, which the work order required, is added. The data and the experiment itself were not changed; the technical receipts of the run are left as they are.
