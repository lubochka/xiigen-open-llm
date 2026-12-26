# Preserving the learned KNN answer: additions based on P17, P18 and P19

<!-- AUDIT-XFER-17I-KNN-SOURCE:START -->
## Addressed addition of 17 November: the protection of an array must reach the source of the continuation

The protection of the three arrays inside the trained `KnnLogicalUnit` has already been accepted; it does not need to be repeated. On the current slice the new Q12 lesson store again uses a shallow `ToList()` on Register/Read/Commit. Therefore the preservation of the current answer does not prove the preservation of the corpus of the **next** correction. Transfer the same ownership principle to these three methods without widening the separate work on the mutable TOutput.

The exact owner of the repair and the minimal acceptance: [Q12, card 74](74-knn-domain-constructor-transfer.md#q12-continuation-material-20261117). One store-only case with a change of the external arrays and a repeated read is sufficient; native Train=0. Use the check of the saved neighbour in the correction that is already assigned; do not repeat the KNN/transformer experiments. This is an additional boundary of the sources, not a cancellation of the accepted result and not a proven regression of the published training.
<!-- AUDIT-XFER-17I-KNN-SOURCE:END -->


### R29 and R31. The answer of the index and the answer of the unit · morning of 15 November

In `ee92d588fe4` and `23c9d3c6c5c` the acceptance of the assigned read was performed. R29: one reopened index gave u1 before and after the named refusal on 63 coordinates where 64 were expected. R31: for u5 an ordinary text call of the live unit gave u5 and `implement → review`. The mixed index returned u9, to which the test lookup table maps the reverse order.

**Good example.** For the opened HNSW, record the returned IDs and the original similarity. For a claim about the steps, call the unit separately. The saved raw similarity 1.0000001 and the standard confidence 1 belong to different methods.

**Bad example.** Take the steps from the harness dictionary by ID and call that the text answer after a cold opening. A check of the raw `score <= 1` would reject the correct neighbour here. [Readers and receipts](<C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/replanning/possibleDifs/codex-2026-11-15-weekly-transfer-sources.md>).

### R29 and R31. How to tell an updated index apart · reconciliation of 9–15 November

In the week-long transfer of Q13 even a correct route and a correct neighbour hid lost coordinates. For R31 the former query u5 is known; it distinguishes a stale index from a rebuilt one.

**Good example.** R29: query a known vector through the opened index, then remove one coordinate and read the reason of the refusal. R31: after the assigned refit, ask the former u5 and read the order `implement → review` of the neighbour that was really selected.

**Bad example.** Use only the new u9 or the number of records. A correct answer to u9 is compatible with stale coordinates of the former lessons. [The history and the primary sources](audits/2026-11-15/weekly-transfer-audit.md).

### What the answer of the trained unit is checked for · 15 November

**R29. Good example.** In a freshly reopened index a vector of normal length reads the ID of a known neighbour. A query shortened by one coordinate gets the provided refusal. If the path reaches the unit, state separately the answer that the unit actually returned. **Bad example.** Accept the exception about the dimension or the found numeric ID as a confirmation of the content of the learned answer.

**R31. Good example.** After a full refit and the opening of the saved unit, ask the former u5 `implement change then review code`. With stale coordinates the answer is u9, which has the reverse order. With a full refit u5 returns `implement → review`. For the new u9 record the stored entry and the meaning of the actual answer separately: in the donor the correct answer was read from the old u2. **Bad example.** Check only u9 or only EXAM 4/4. Both variants of the index succeed there, although in one of them two old lessons are corrupted.

**What reopening means.** State whether the index was loaded for a search by coordinates or the whole unit for a text query. In the current check, after the index is loaded, the route and the steps are taken from the lookup table. This condition matters if the next card promises the restoration of the full text answer.

<!-- transfer-entry-reload -->
**Entry point for the executor.** [R29](01-registry.md#work-r31-qd), [R31](01-registry.md#work-r31-rf). The mechanism already exists. For this order the observation named below on the working path is sufficient. Before every transfer and after a restoration of the context, read again completely the agent files, the assigned skills, the corrected list of Luba, the current index and the card. [How to apply what was read to this work](03-test-and-execution-contract.md#read-and-apply) · [What to take now](01-registry.md#executor-next).

<a id="r29-r31"></a>
## R29 and R31. Acceptance of two kinds of read

**R29.** Performed on one opened index. A query of dimension 64 returned u1 before the named refusal on 63 and after it.

**R31.** Performed on the eight original lessons and the ninth lesson. In the live unit u5 gave u5 with the order `implement → review`, and u9 gave u2 with the order `review → implement`. A direct query to the freshly reopened index returned an ID by which the test found the description of the steps.

**Corrected criterion.** The reverse order of the steps is distinguished on u5. On u9, when the encodings are mixed, the ID of the neighbour changes, but the order of the steps stays `review → implement`. Read the result of the facade from the live unit. For the reopened HNSW, give the IDs and distances that were read. [Receipts of R29 and R31](<C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/replanning/possibleDifs/codex-2026-11-15-weekly-transfer-sources.md>).

In the [registry](01-registry.md#all-work-status) both rows belong to the acceptance of an existing mechanism.

<!-- EXECUTOR-CONTEXT-120:START -->
## The mandatory entry into the chosen transfer or owner section

[Contract 120](120-executor-context-and-test-repair-contract-2026-11-02.md) is mandatory: before a new audit/assignment read freshly and in full local/canonical AGENTS, CLAUDE, the 12 main skills and the additional experiment-design/test-integrity by role; restore truncations. The model is the default one without an override. This entry does not permit a run and does not change the data, budget, commands or the queue.

**Area:** this entry relates to each FIX/TEST/R/RF/C chosen below and to its own acceptance, and does not turn the whole file into one order. Do not reopen the already accepted parts; first reconcile the current source and the saved receipts of exactly the chosen owner.

**Applicable risks STATE:** Check the full typed learned payload and the applicable RNG/tokenizer/index/maps, the state directly after the intervention and a separate fresh-load only through the assigned API. The positive old answer is kept; an external mutation/a foreign identity must be detected. Count/hash by themselves do not prove a restoration.

**What is expected from the test.** Use the data of this ID and the ordinary path named in its current row. The initial evidence is preserved. Open the additional diagnostics from the former plan at a concrete divergence. For a training result write down what was before the lesson and what came after. Call a technical check of a format or of a route exactly that.

**The check by the executor.** Build the affected project and perform the assigned small scenario on your own build. State the called method, the input and the actual result. For trained behaviour compare the meaning of the answer and of the chosen receiver. For a resource measure the named value over the same call. If the check fails, save the input, the expectation and the error. The executor can repair a defect of the test by an independent criterion and repeat this check. A fingerprint is needed when the provenance of a file or of a build is analysed. Wait for the started check to finish. Then move on by the current queue. The right to perform the transfer is determined by the assignment in force.
<!-- EXECUTOR-CONTEXT-120:END -->


Date: 29.10.2026. Phase: planning; code, tests and training were not run by this document. The reconciliation of the native points was performed on the repository state with HEAD `72b283e0145`. Other people's current changes are not part of this plan.

These are three addressed additions to [plan 95](95-experiment-transfers-repair-plan-2026-10-29.md), not a repetition of its repair of the `Add` input, of the DPO cache or of the external feature lists. The grounds are the measured results P17/P18/P19; unconfirmed generalisations do not get the status of a correction. Here "memory" means the learned examples, their vectors and answers; "answer snapshot" means an independent copy of a mutable value, not a weights file.

## Queue and admission

The blockers of real training that are already assigned in 88/95 remain first. Then the following works are performed in the stated order. This is a queue of **transfers**; it does not reorder the queue of the Q experiments.

| Order / ID | Ground | What is allowed to be planned | Restriction |
|---|---|---|---|
| 1 / R31-QD | P18-PRIMARY-01, Q019 | An explicit refusal of a query of incompatible length to the trained HNSW | A correction of the diagnostics; the accuracy of ordinary queries did not grow |
| 2 / R31-OO | P19-PRIMARY-01, Q020 | Explicit ownership of a mutable answer in training and output | Protection against a change of the source object was measured; protection of the returned object is a mandatory future check, not yet a result of P19 |
| 3 / R31-RF | P17-PRIMARY-01, Q018 | A training regression test of the already correct full re-encoding | The native `Train` already implements the positive arm; there is no new algorithmic transfer |

Any measured improvement of a useful metric is recognised as a success exactly on this metric and domain, even without a growth of accuracy. Admission into the product is a separate decision: all deteriorations are shown too. The significance threshold is more than 5%; next to shares state the raw numbers, the percentage points and the relative change, and do not mix them. A growth of CPU by itself does not forbid a transfer. A growth of allocations/memory does not become a CPU exception.

P17 and P19 are considered here under the exception that the user allowed for the logical integrity of correct answers. Their resource deteriorations are not hidden and are not declared a passed general resource admission.

## Primary grounds and limits

| Experiment / published commit | Measured useful change | Inconvenient results and the limit of the conclusion |
|---|---|---|
| [P18, report](../../../../experiments-v2/RP01-MICRO/P1801/results/attempt-0001/report.md), `336b907a5af6ee1f8418c631542aa069a50ab6b9` | An explicit refusal of a query of length 63 at the trained dimension 64: 0/1 → 1/1. All 12 ordinary answers were kept | The removed coordinate was zero. This is a detection of an incompatible input, not a correction of a wrong answer. For an ordinary call the allocations are the same, 107848 bytes; time +3.169%. One fixed order of the arms gives no causal estimate of speed |
| [P19, report](../../../../experiments-v2/RP01-MICRO/P1901/results/attempt-0001/report.md), `6efd52571a5b7b811af402d7679dfc50f8df5c01` | After the change of the source DTO, A kept 9/12, B 12/12. Acquired relative to A: `u1`, `e1`, `e2`; lost 0 | Allocations of the panel +0.0143%, RSS/peak +8.543%; CPU +66.667%, time +8.896%. The fixed order A→B does not isolate the causal contribution of the copy. A change of an object previously returned by `Execute` was not checked |
| [P17, report](../../../../experiments-v2/RP01-MICRO/P1701/results/attempt-0001/report.md), `12d13b460d4775bd5629ec7b5b98d817817fb40a` | After the new lesson, the old TRAIN: A 6/8, B 8/8; acquired `u5`, `u6`, lost 0. EXAM 4/4 and the new lesson are correct in both arms | Allocations of the re-encoding 26944 → 66128 bytes, +145.43%; time +19.90%. B already corresponds to the native full `Train`. The new lesson has a bag representation that coincides with an existing one; a transfer of a general rule is not proven by this |

The domain of these training sets is orchestration; the output is the route/steps of a plan. The arithmetic contract of the dimension and the ownership of the object do not depend on the language, but the measured numbers belong to these sets. This document does not attribute results for C# or EN/RU/HE to these experiments.

**Data and model for the executor:** the definitions `Lessons()`/`Exam()` are located respectively in [P1701/Program.cs](../../../../experiments-v2/RP01-MICRO/P1701/Program.cs), [P1801/Program.cs](../../../../experiments-v2/RP01-MICRO/P1801/Program.cs), [P1901/Program.cs](../../../../experiments-v2/RP01-MICRO/P1901/Program.cs). Do not invent new texts or labels. Common parameters of the original call: `unitId=order-memory`, `unitRole=action-order`, `domainTag=code-work-orchestration`, `textSelector=x=>x`, `vectorDimensions=64`, `k=1`, `confidenceFloor=0`, BPE vocabSize 320. In P19 `MutablePlan` and an independent `OutputCapture` are also defined in Program; the experimental snapshot argument is not an existing native overload. Do not create a neural model instead of this example memory. For these small tests real training from scratch with the stated doses is assigned; no ready neural checkpoint replaces these states.

## R31-QD — the query must belong to the dimension of the trained memory

<!-- OWNER-CONTEXT-120 --> **Self-check of the chosen section:** STATE by contract 120 in the entry of the file; this row's own source/caller/data/dose and negative+positive are obligatory. Do not reopen an old completed result; on a failure keep input/expected/actual/stack+SHA, do not change the oracle for the sake of green. Examples of another owner do not add checks or Train to this section.

**Link with training.** In [KnnLogicalUnit.cs](../../../../21.AgentInfrastructure/Logical/KnnLogicalUnit.cs) `Train` trains the BPE and the index (lines 150–174), and `Execute` builds the query and reads this index (243–244). In [HnswIndex.cs](../../../../06.VectorSearch/HnswIndex.cs) `Search` (99–110) starts the traversal without a length check; the cosine runs over the length of the query. A short query thereby changes the space of comparison and can be accepted as a full one. The standard `Vectorize` creates 64 coordinates; the experiment does not prove that the standard text input itself creates 63.

**Mathematical ground.** The cosine is defined for two vectors of one space R^d. The sum over 63 coordinates and the normalisation in this slice are not the promised comparison in R^64, even if the dropped coordinate happens to be zero. Equality of lengths is necessary but not sufficient for equality of the tokenizer/feature-scheme version.

**Exact edit.** In `HnswIndex.Search(float[] query, int topK)`, before the first distance computation, check `query.Length` against the dimension of the learned index. For a non-empty index the source is the dimension of the accepted training vector; reconcile this source with the pre-mutation check of `Add` from 95, section 7. Do not create two different definitions of the dimension. A mismatch is `ArgumentException` with `ParamName=query` and the expected and actual length. Do not silently truncate, pad with zeros or return a confident answer. The existing result of an empty index `[]` is kept; changing it is not justified by this experiment. Null/nonfinite, an equal length under another scheme and a damaged file are separate contracts; do not declare them checked by P18.

**New test:** `Tests/KnnLearnedStateIntegrityTests.cs`, method `TrainedIndex_RejectsWrongQueryDimension_AndRetainsAnswers`. Project: `Tests/LlmFromScratch.Tests.csproj`. Use the common internal `TrainWithIndexFactory` from [50](50-hnsw-training-query-norm.md); if it is not implemented yet, include exactly this already planned seam, without a second competing API. The factory captures the same real `HnswIndex` that the public logic then trains; the search and the cosine must not be replaced. Reflection to obtain the private field is not needed.

1. Take the unchanged 8 TRAIN and 4 EXAM from `P1801`, with real training of BPE+index; record 12/12 before the intervention. Set the expected routes from the fixture, not from the answers obtained from the model.
2. Feed one 63-dimensional query into **this trained** index according to the original recipe of P18. Check the type of the refusal/the parameter/the lengths. Do not count an accidental exception late in the traversal.
3. Feed one correct 64-dimensional query: it must pass. This control does not allow "correcting" the test by forbidding all queries.
4. On the same live instance repeat the 12 ordinary queries; every ID/answer and 12/12 must be kept. Between steps 2–4 it is forbidden to retrain or to restore a clean model.

Budget of one main test: 1 BPE fit, 8 additions, 24 `Execute`, 2 direct `Search` calls, 26 search attempts in total; 32 standard `Vectorize` (8 training + 24 ordinary). Do not count a direct refusal as a completed search. The first attempt of the test on the old code must reveal the absence of an early refusal. After the edit the test checks the acquired diagnostic result and the preserved training. These are future budgets, not counters executed here.

If an old test allowed silent processing of 63 coordinates, replace exactly that expectation. Do not change the expected correct answers and do not remove the positive control. The existence of such a failing test on the current branch is not claimed: tests were not run in this session.

## R31-OO — the answer belongs to the trained unit, not to an external list

<!-- OWNER-CONTEXT-120 --> **Self-check of the chosen section:** STATE by contract 120 in the entry of the file; this row's own source/caller/data/dose and negative+positive are obligatory. Do not reopen an old completed result; on a failure keep input/expected/actual/stack+SHA, do not change the oracle for the sake of green. Examples of another owner do not add checks or Train to this section.

**Link with training: the original defect before IKnnAnswerSnapshot.** At that time `Train` copied the metadata arrays but kept the mutable `TOutput`, and `Execute` returned the same reference. An external mutation rewrote the learned answer without a new lesson; P19 proved this for the DTO `Route` + a nested `List<string> Steps` at the input. **As of 30.10 this conclusion can no longer be attributed to all calls:** `ForStorage/ForRead` and a copying policy have appeared. The remaining boundary is the compatible `DeclaredShared` for an unknown mutable type and the check of real consumers; their migration belongs to 102/R2. The old line numbers 167–173/270 described the former slice, not the current implementation.

The fresh [P39](../../../../experiments-v2/RP01-MICRO/P3901/results/attempt-0001/report.md) already takes into account the closing of the old channel through the arrays: the control uses a separately trained unit with a changed lesson. It must not be cited as a repeated confirmation of a still open metadata mutation or as a check of the mutable `TOutput`. The ground of R31-OO remains P19 plus the current code cited.

**Mathematical ground.** For training M = Train(D), a later `D[i].Output.Steps[0]=...` performed by an external party is not an update operator of M. If the result of `Answer(M,q)` changes, the state of M is not separated from the owner of D. The same reference leaked from `Answer` creates a reverse write channel. A copy of only the `record` or only the top-level array does not separate the nested mutable objects.

**Reconciliation of 30.10.2026: one contract in force.** The only owner of the mechanism is R2 of [plan 102](102-late-transfer-repair-plan-2026-10-29.md) and the already existing `21.AgentInfrastructure/Logical/IKnnAnswerSnapshot.cs`: `IKnnAnswerSnapshot<TOutput>`, `ForStorage`, `ForRead`. R31-OO keeps the training controls of P19 and the migration of real mutable consumers. The former proposal `IOutputSnapshotPolicy`, `Capture`, `TrainOwned` is superseded by this decision; do not create a second interface.

Use the existing overload `KnnLogicalUnit.Train(..., IKnnAnswerSnapshot<TOutput>, ...)`. The current code calls `ForStorage` on write and `ForRead` on output. Check each boundary and the nested mutable fields separately: a copy of the top-level record is not sufficient. The compatible overload for an unknown mutable type chooses `DeclaredShared`, therefore the existence of the new API does not prove the isolation of all calls. Do not introduce universal JSON cloning, reflection over all `TOutput` or serialisation of a delegate. The identity/version of the policy for saving belongs to the concrete carrier under plan 74, not to a new parallel API.

**Limit of the rollout.** `TransformerEmbeddingKnnLogicalUnit<string>` was found in the product points that were read: `DefaultLogicalCapabilityTrainer`, `TeachingRegistryPersistence`, `ProductHostCapabilityServingCompositionRoot`. They do not prove the existence of a deployed mutable-output consumer of exactly `KnnLogicalUnit`. The typed `SecurityArbiterVerdict` in `Tests/KnnLogicalUnitTests.cs` belongs to `35.ExperimentsV2/LogicalFlow`, not to a proven product model. The common contract already exists; the remaining work is its training coverage and the migration of real mutable consumers to the overload with a copying `IKnnAnswerSnapshot<TOutput>`. Old calls with `DeclaredShared` are **not to be declared corrected** automatically. Until such consumers are checked, do not write "all models are protected"; do not change the chosen copying policy to shared for the sake of test compatibility.

**New tests:** `Tests/KnnLearnedStateIntegrityTests.cs`, two separate methods `OwnedTraining_IsolatesCallerOutput` and `OwnedExecute_IsolatesReturnedOutput`.

1. Use the exact 8 TRAIN/4 EXAM and the DTO from P19, with separate objects and separate lists for each lesson. Copy independent expected values before the mutations; the model object is not an oracle.
2. In the first test really train the owned unit, obtain 12/12, change the source `u1.Route` and `u1.Steps[0]` as in P19, repeat the 12 queries. Requirement: 12/12, including that `u1/e1/e2` do not change. There is no restore/training between the reads.
3. In the second test independently train the unit, obtain 12/12; keep the DTO actually returned for `u1`, change both its `Route` and the nested `Steps[0]`, repeat the panel. Requirement: 12/12. A repeated output does not share a mutable list with the previous one. This is a **new check of the transfer**, not a measured conclusion of P19.
4. Separately keep the existing string example: two lessons and one query, without changing the expected string. Do not count this control as proof of a universal deep copy.

Budget of the two main tests: 2 BPE fit, 16 lessons/additions, 48 `Execute/Search`, 64 `Vectorize`. The string control separately adds 1 fit, 2 lessons, 1 query. In total 3 fit, 18 lessons, 49 queries if all three are executed. Do not hide additional training in the "preparation". Removing the input `Capture` must break the first test, removing the output one must break the second; such control runs, if they are performed, are counted separately, and each repeats the training dose of its own test.

Change failing checks that expected reference identity, but only for the owned contract. The checks of content, types and the order of steps are kept. Do not replace the answer with `ToString()` and do not serialise it into a string for the sake of a green test. New test DTOs and their explicit policy are allowed, but an edit of the original results of P19 is not.

**Save/restore and the domain constructor.** P19 did not show a roundtrip of a mutable answer with a saved policy. It is forbidden to pretend that the common class already has a `Save/Restore`. When connected to the persistent domain constructor, the owner [74](74-knn-domain-constructor-transfer.md) must store the identifier/version of the policy and the schema of the output type together with the identity of the model/tokenizer/domain; the policy code is resolved by an installed catalogue. An unknown/foreign policy is a refusal before the model is published. The existing string KNN experiments do not prove this mutable roundtrip. An in-process correction is allowed separately; saving a mutable model stays open until there is a concrete carrier and a training check after the restore.

## R31-RF — pin the working full refit with a training test

<!-- OWNER-CONTEXT-120 --> **Self-check of the chosen section:** STATE by contract 120 in the entry of the file; this row's own source/caller/data/dose and negative+positive are obligatory. Do not reopen an old completed result; on a failure keep input/expected/actual/stack+SHA, do not change the oracle for the sake of green. Examples of another owner do not add checks or Train to this section.

**The code is already correct.** The native `KnnLogicalUnit.Train` trains the BPE on the whole passed set and calls `Vectorize` again for every example (150–174). This is arm B of P17. It is forbidden to transfer the experimental A into the product and then "correct" it, to add a second tokenizer or to change the semantics of `Train` to an accumulating one under the guise of this result.

**Mathematical ground.** A new BPE changes the encoding E_old → E_new. A comparison of E_new(q) with E_old(x) has no promised interpretation, even with the same 64 coordinates. With a full retraining of the vocabulary both the memory and the query must be recomputed consistently. This is not a proof that a concrete mismatch will necessarily spoil every answer.

**New test:** `Tests/KnnLearnedRefitRetentionTests.cs`, `FullTrainRefit_ReencodesOldLessons_WithNewTokenizer`.

1. Train the original 8 lessons of P17 with the real public `Train`, check 8 TRAIN + 4 EXAM = 12/12.
2. Pass all the old 8 and `u9 = inspect change then implement code`, with the original answer `review-first`, into a separate new instance with the public `Train`. Take the data and the expected fields from P17 without mixing the subject topics.
3. Check the 8 old TRAIN, 4 EXAM and u9: 13/13; separately require that u5/u6 are kept. Show the acquired/lost IDs, not only the overall percentage. Do not compute the new expected answers with the unit under test itself.
4. The original P17 A remains the proof of sensitivity to mixed encodings. In the test do not call the old saved vectors "training", and do not add a fictitious defect to the product for the sake of a red test.

Budget of the main test: 2 BPE fit, 17 presentations of lessons/additions (8 + 9), 25 `Execute/Search` (12 + 13), 42 `Vectorize`. The model is really trained before and after; a cold 0→0 panel does not replace this check. No existing failing tests are established here; the missing training protection is added without a change of the algorithm. Do not turn the growth of allocations of P17 into a requirement to speed up the test, and do not move it into CI as a time threshold of a single run.

## E2E, launch of the future acceptance and the executor's report

Routing stays with the owner [74](74-knn-domain-constructor-transfer.md): the trained router chooses the domain, the concrete model and the KNN functions. Add to its acceptance the correspondence of the dimension of the learned index and the owned policy of the output type. Check a query without a hinted correct domain, a new lesson only in the chosen model and the unchanged answers of other domains. Perform the restore check through the actual product carrier. It is forbidden to pass off a search error as OOD, or a foreign policy as an admissible universal one; it is forbidden to train the model on EXAM answers for the sake of passing the route.

Before the implementation, reread the applicable `AGENTS.md`, `CLAUDE.md`, `docs/skills/architect-behavior-classifier-SKILL.md`, `planning-session-startup-SKILL.md`, `plan-review-SKILL.md`, `generated-code-review-SKILL.md`, `output-readability-gate-SKILL.md` and the development/testing skills at their real paths in the repository. On a change of stage do not declare selective excerpts a full reading. The executor's model is not replaced without a direct instruction of the user.

After the implementation of the chosen ID, from `C:/Projects/llm_mvp_core`, the assigned narrow command:

```powershell
dotnet test Tests/LlmFromScratch.Tests.csproj --filter "FullyQualifiedName~KnnLearnedStateIntegrityTests|FullyQualifiedName~KnnLearnedRefitRetentionTests"
```

This is a **future** command: the classes above are proposed for creation and are not declared existing now. Before the launch, restrict the filter to a concrete finished ID so as not to pass off a missing class as a performed check. The build and the standard mandatory checks of the transfer are performed after a proven change according to the rules of the product; an additional aimless wide run is not required. Do not change the historical experiments and their cards.

The report in Russian: the exact ID, the source experiment/commit, the files actually changed, the training dose, the correct answers before/after by ID, refusals separately from wrong answers, the useful change and all deteriorations, the counters of attempts/completed calls, the real limitations. Do not call experimental results a new measurement of the product. On the user's command «стоп» (stop) cease all actions; on the command to move to the next ID do not keep widening the finished one. Wait for a long launch with the standard handle/wait, do not start a duplicate and do not end the round with the phrase «ожидаю» (I am waiting) instead of waiting. An error or the absence of a result does not permit deleting the old attempt.

## What was checked by this documentary session

The primary reports P17/P18/P19 and the addressed places of the code were read and compared with 50/74/94/95/96. This is a plan of three additions, not an audit of all cards and not an independent review. A check of the plan by the parent is not a check by a subagent. A full repeated reading of all large skill files is not claimed in this planning part. New tests, the build, training and a product edit were not performed.
