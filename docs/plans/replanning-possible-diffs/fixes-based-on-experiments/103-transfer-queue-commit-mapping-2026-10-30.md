# 103. Comparison of the transfer queues with the real commits — 30 October 2026

<!-- POSTQ003-2026-11-03:START -->
## A refinement after Q003 — ACCEPTED-CODE-VERSUS-CURRENT-DONOR

The historical 29-D3/29-W1 commits and results are kept. The current shared p11/p12 S1.weights have an OID/size that does not match the assigned manifest; their reuse requires an exact restoration by 155§2. The preservation of the artifact is an open question here, this is not an automatic reopening of the implemented embedding/warmup algorithm. The transfer/Q01 stays 135-R01; no new queue rows are added.

Ground: [154](codex-154-postq003-artifact-and-transfer-audit-2026-11-03.md), the action of the existing owner: [155](codex-155-postq003-addressed-repair-plan-2026-11-03.md), the mandatory [contract 50](../experimets/codex-50-postq003-binary-and-historical-evidence-contract-2026-11-03.md). Include this addressed case, positive/negative and the refusal criterion in the passed assignment. Keep the actual source/bytes/commands/exit, separate statuses artifact/native/science/product; do not repeat PRIMARY for the sake of a file or a report.
<!-- POSTQ003-2026-11-03:END -->


<!-- EFFECTIVE-AUDIT-2026-11-01:START -->
## The current reconciliation — 1 November 2026

Core `790228c256168a336b01abae4387e28391048c0c`: **6 DONE / 2 PARTIAL / 1 OPEN / 1 CONDITIONAL** in the queue of 102. R2 is accepted; R6 does not close reference-only imports and a legacy terminal without a new claim; R7 keeps the constant-tie defect. Therefore neither the old 5/3/1/1 nor the late 8/0/1/1 is the current acceptance.

- [107 — the evidence, the accepted transfers and the accuracy of P55–P81](107-transfer-and-experiment-audit-2026-11-01.md).
- [108 — the concrete owners, decisions and closing checks](108-addressed-repair-plan-2026-11-01.md).
- [109 — the addressed additions to 89 cards and the check of their preservation](109-card-hardening-and-coverage-2026-11-01.md).

All earlier slices below remain history at their dates. This block does not assign a new scientific NEXT, a launch or a repetition of training.

**The difference of the counters:** the historical 8/10 meant the presence of commits; the current 6/10 means a closed acceptance of the requirements. R6/R7 are implemented partly. The phrases of 31 October "carried out in full" and "in force" below describe the withdrawn conclusion of that comparison; they must not be used to close the remainder 108.
<!-- EFFECTIVE-AUDIT-2026-11-01:END -->

**The limit of this comparison.** Below the historical map of the commits for the 14 slots of 88/95 is kept. It is not an acceptance of the whole queue 102, of the full solution or of product behavior. Warmup is counted in two queues; HOLD/a negative experiment remain their own outcomes. The later R5/R6f and new findings at `cbf3b1d834cbf28baa2bb13baeb1bddc17e21019` are reflected in [104](104-transfer-and-experiment-audit-2026-10-30.md); the current remainder is [105](105-addressed-repair-plan-2026-10-30.md). The historical commit mappings below are not rewritten.

## Why this file exists

The progress scale showed the owner of the project "transfers: 5 of 5 and 9 of 9 done". The denominators were
checked, the numerators were not. Worse, both plans write about themselves that they are **not** a
statement of performed work: the repair plan for gradient warm-up (number 88) begins with the words
"an implementation plan, **not a performed implementation**", and the repair plan of the experiment transfers (number 95)
ends with the words "This is not a declaration that the native fixes are performed" and
"The GitHub branch is not changed by this package". That is, the scale could lie: the plans could have remained mere text.

This file checks every row of both plans separately and answers one question: **is there on the**
**canonical branch `codex/dpo-implementation` a commit that really carried this row out.**
The repair plan after the late audit (number 102) is added as a third table: until today it
existed only on the side branch of the audit, and its return to the canonical branch is the second part
of this same work.

**What this file proves.** That on the canonical branch there is a commit with a change of working code or
of test code that closes the named row, and that this commit is an ancestor of the current head of the branch,
and does not hang on a side branch.

**What this file does NOT prove.** That the transferred changes really work correctly; that
they close exactly the error for the sake of which they were started; that the test runs claimed in the commits
were real. The limits are honestly listed in the last section.

The rule by which every verdict is given: **the presence of a plan, a report, a row in a journal or the word**
**"done" in a document is not a proof.** A proof is a change of code or of a
test in a commit on the canonical branch. If a row of the plan by its essence does not require a change of code
(for example, to record an architectural decision), this is written so, and it is shown where the decision is recorded.

## The final count

| Plan | Rows in total | Carried out by a commit | Carried out partly | Not carried out | Not a code change |
|---|---|---|---|---|---|
| The repair for gradient warm-up (number 88) | 5 | 5 | 0 | 0 | 0 |
| The repair of the experiment transfers (number 95) | 9 | 8 | 0 | 0 | 1 |
| The repair after the late audit (number 102) — **historical, 30.10.2026** | 10 | 4 | 0 | 5 | 1 |
| The repair after the late audit (number 102) — **a historical conclusion, 31.10.2026** | 10 | **8** | 0 | **1** | 1 |

> **Note 31.10.2026 (executor).** The row with the historical count is kept
> as it is and marked historical: it is not rewritten. The count in force stands
> next to it: four of the five rows that the comparison of 30 October called
> not carried out are in fact closed by real commits. The reason of the error is
> not a carelessness of the comparison but that the check went by the local head
> of the working directory, and that lags behind the published canonical branch by 31
> commits. The analysis is in the section "The recheck of the third table on 31 October" below;
> the readings are in `experiments-v2/_runners/TRANSFER-PLAN102-RECHECK-attempt-0001/`.

In words: **the scale "5 of 5 and 9 of 9" turned out to be truthful.** All five rows of the first plan and all nine
items of the second one are closed by real commits on the canonical branch, except one item of the second
plan that by its nature was not an edit of code but a recorded architectural decision, and this
decision is really recorded. Work not carried out was found in another place: in the repair plan
after the late audit (number 102), of ten rows four are closed, five remain not carried out, and
exactly this plan was absent on the canonical branch until today.

> **Note 31.10.2026 (executor).** The paragraph above is kept as the historical
> wording of 30 October and is not rewritten. The wording in force: the conclusion about
> the first two queues remains right, and the conclusion about the third queue does not. In the
> repair plan after the late audit not four rows are closed but eight; one
> remained open: about one ordinary path of route recognition instead of two
> overloads (queue row 9). The tenth is, as before, not a code change.

All eighteen found commits are checked for belonging to the canonical branch by the command
`git merge-base --is-ancestor <hash> codex/dpo-implementation`: all eighteen returned "yes".
Not a single side commit passed off as a carrying out was found.

## Table 1. The repair plan for gradient warm-up (number 88), a queue of five rows

| Row | What it requires, in plain language | The required change | The found commit | Proof | Status | What remains |
|---|---|---|---|---|---|---|
| The first step of continued training with warm-up must reach the weights (queue row 1, working label 29-W1) | With warm-up the first training step was rejected before the optimizer, and the lesson did not reach the model. The learning rate of step 1 must be taken only at step zero, and the check of the fitness of the rate must be moved before the computations | `04.TrainingLoop/Trainer.cs`, the method `TrainSupervisedNextTokenStep`; the new test class `Tests/ExperimentFixes/WarmupFirstSupervisedUpdateTests.cs` | `2a8d9a0fbf` · 2026-10-29 · "The first lesson of continued training with warm-up reaches the weights (work item 29-W1, section 1 of plan 95)" | `git log --format='%h %s' codex/dpo-implementation -- 04.TrainingLoop/Trainer.cs` → the upper line `2a8d9a0fbf`; in the diff 25 changed lines of the working file, 617 lines of the new test class, 93 lines in `Tests/ContinuousLearningTests.cs`, 110 in `Tests/TrainerTests.cs`; the trained start `_shared-learned-starts/p12-warmup4-r29/v1/` is saved (a weights file of 320 620 bytes, a real binary, not a pointer); the journals of the runs before and after the edit lie in `experiments-v2/_runners/R29-W1-attempt-0001/` | The algorithm is carried out historically; the preservation of S1 is open, R42/157 | Exact S1 p12 and a separate readback without training: R42/155§2/157; do not repeat the algorithm |
| The receipt of the fifth experiment must check the data, and not only their number (queue row 2, working labels 29-Q1 and 29-Q2) | The receipt counted the panels as matching by the number of rows, therefore a substitution of `[T1,T2]` by `[T1,T1]` passed. Unique and matching row identifiers and an unchanged kind and reference must be required, and the fields "performed", "there was training", "the panel is whole", "the goal is closed" must be separated | `experiments-v2/RP01-MICRO/P0501/src/P0501LearningQualificationReport.cs`, the new addition `results/attempt-0001/audit-correction-r29/` | `8649f0790f` · 2026-10-28 · «P05: fix qualification receipt; P05Q01 trains 400 steps with 0/6 complete answers» | `git log -S'P0501_QUALIFICATION_DUPLICATE_ROW' codex/dpo-implementation -- experiments-v2/RP01-MICRO/P0501/` → exactly one commit `8649f0790f`; the builder got the refusals `P0501_QUALIFICATION_DUPLICATE_ROW` (line 363), `..._ROW_SET_DIFFERS` (367), `..._KIND_DIFFERS` (371), `..._GOLD_DIFFERS` (373) and the separated fields `execution_complete`, `panel_integrity`, `learning_qualification`, `real_training_performed`, `hypothesis_status`, `learning_goal`; the file `audit-correction-r29/semantic-controls.json` contains all eight mandatory controls with the status "passed" and the record "calls to the model 0"; the former folder `audit-correction-79/` is not overwritten | carried out | The limit: the eight controls are executed by the code of the experiment itself (`P0501/src/P0501AuditCorrectionR29.cs`), and not by the permanent test set of the project. A future breakage of the builder will not be caught by an ordinary run of the tests |
| The mandatory controls of the eleventh experiment must affect the verdict (queue row 3, working labels 29-G1, 29-G2, 29-B1) | The acceptor declared "all mandatory checks are accepted" when a part of the controls had failed, and hid the failure of the numerical reconciliation of the derivative behind a true particular field. An explicit set of mandatory controls must be introduced and the full budget of calls restored | `experiments-v2/RP01-MICRO/P1101/Program.cs`, the new builder `P1101/src/P1101DiagnosticReceipt.cs`, the tests `Tests/ExperimentFixes/P1101DiagnosticReceiptTests.cs` | `9e91fdb1a6` · 2026-10-29 · "The acceptance of the diagnostics of the eleventh experiment: a failure of a mandatory check no longer passes by the verdict" | `git log --format='%h %s' codex/dpo-implementation -- experiments-v2/RP01-MICRO/P1101/src/P1101DiagnosticReceipt.cs` → the only commit `9e91fdb1a6`; in the diff 396 lines of the new builder, 344 lines of tests, 181 lines of the code of the correction, 86 changed lines of the program of the experiment, the new addition `P1101/results/attempt-0001/audit-correction-r29/`; the journals in `experiments-v2/_runners/R29-G1-attempt-0001/`, including a run with deliberately broken logic (`mutation-fd-and-readout-not-gating.exit.txt`) | carried out | — |
| The accuracy of the derived numbers of the tenth experiment (queue row 4, working label 29-D1) | The report claimed that the margin on the absolute tolerance is not less than four times, while by the saved data it equals 3.713. The numbers must be recomputed from the saved comparison file and an addition to the report issued, without touching the historical report | The addition `P1001/results/attempt-0001/audit-correction-r29/`, the recomputation from `derivative-comparison.json` | `8bfede6f24` · 2026-10-29 · "The derived accuracy numbers of the tenth experiment are computed by code, and the claimed limit is reconciled with the measured one" | `git log --format='%h %s' codex/dpo-implementation -- experiments-v2/RP01-MICRO/P1001/src/P1001AuditCorrectionR29.cs` → the only commit `8bfede6f24`; the file `corrected-derived-figures.json` records `MaxAbsoluteError = 2,6932268261364856E-05` and `AbsoluteToleranceMarginFactor = 3,7130181175067603`, exactly the numbers that the plan required; plus 343 lines of the permanent test `Tests/ExperimentFixes/P1001DerivativeAccuracySummaryTests.cs`, 261 lines of the computation code and the journals in `experiments-v2/_runners/R29-D1-attempt-0001/` with a separate run on the former wrong logic | carried out | — |
| Regression coverage of the soundly working mechanisms of preference training and of the embedding table (queue row 5) | Two mechanisms work correctly, but are proven only by one-off experiments. They must be covered by permanent code tests, without touching anything in the mechanisms themselves | The new `Tests/ExperimentFixes/ComposedDpoGradientTests.cs` and `Tests/ExperimentFixes/EmbeddingLearningReachabilityTests.cs` | `cfef8a9650` · 2026-10-29 · "The derivative of a real step of preference training is now permanently reconciled by code, and not only by a one-off experiment" and `1cb9c87ec9` · 2026-10-29 · "The reachability of training down to the embedding table is now permanently rechecked by code, and not only by a one-off experiment" | `git log --format='%h %s' codex/dpo-implementation -- Tests/ExperimentFixes/ComposedDpoGradientTests.cs` → `cfef8a9650` (1216 lines of the new test); `git log … -- Tests/ExperimentFixes/EmbeddingLearningReachabilityTests.cs` → `1cb9c87ec9` (1745 lines of the new test, plus the saved trained start `_shared-learned-starts/p11-embedding-r29/v1/` with a description of the bundle and a separate step counter); both have runs on deliberately broken logic (`broken-logic.exit.txt`) in `experiments-v2/_runners/R29-D2-attempt-0001/` and `R29-D3-attempt-0001/` | The coverage is written historically; the donor P11 requires the repair 29-D3/155§2/157 | Exact S1 p11 and a separate readback without training: 29-D3/155§2/157; do not delete the coverage |

## Table 2. The repair plan of the experiment transfers (number 95), nine items

| Item | What it requires, in plain language | The required change | The found commit | Proof | Status | What remains |
|---|---|---|---|---|---|---|
| The first useful step of continued training (item 1) | The same repair as the first row of plan 88: to bring the first lesson of continued training with warm-up to the weights | `04.TrainingLoop/Trainer.cs` | `2a8d9a0fbf` · 2026-10-29 | The commit directly names both belongings in its title: "work item 29-W1, section 1 of plan 95". The proof is the same as in table 1 | The algorithm is carried out historically; the preservation of S1 is open, R42/157 | Exact S1 p12 and a separate readback without training: R42/155§2/157; do not repeat the algorithm |
| To forbid dropped tokens in the upper tail of the sampler (item 2) | The sampler of the next token could return a candidate with a zero probability if the random number fell into the very top of the range. The admissible mass must be summed once, the random number multiplied by it and the traversal done with a strict comparison, and an inadmissible mass must be refused before the generator is called | `09.Inference/Sampler.cs`, the new class `Tests/ExperimentFixes/SamplerUpperTailRegressionTests.cs` | `e9e491d009` · 2026-10-29 · "The token sampler no longer gives out a dropped candidate in the upper tail (section 2 of plan 95)" | `git log --format='%h %s' codex/dpo-implementation -- 09.Inference/Sampler.cs` → the upper line `e9e491d009`; 40 changed lines of the working file, 302 lines of the new test class; in `experiments-v2/_runners/R95-S2-attempt-0001/` lie the runs before the edit, after the edit and a separate run on the returned old algorithm (`mutation-old-algorithm.exit.txt`), that is, the sensitivity of the test is shown | carried out | — |
| To close the ownership of the labels in the nearest-neighbour memory (item 3) | The trained memory stored references of the calling side: a change of a foreign array from outside changed the lesson. Own copies must be taken at admission and new copies given out at reading | `18.CapabilityTraining/LlmIngredientLogicalUnits.cs`, the new tests | `51add391e2` · 2026-10-29 · "The memory of the nearest-neighbour module owns its labels (section 3 of plan 95)" | `git log --format='%h %s' codex/dpo-implementation -- 18.CapabilityTraining/LlmIngredientLogicalUnits.cs` → the upper line `51add391e2`; 23 changed lines of the working file and 195 lines of the new class `Tests/ExperimentFixes/KnnTrainingExampleMetadataOwnershipTests.cs`; the runs before and after are in `experiments-v2/_runners/R95-S3-attempt-0001/` | carried out | A difference from the letter of the plan: the tests are put into a separate addressed class, and not into `Tests/KnnDomainPrincipleLearningTests.cs`. The plan directly allowed "or a separate addressed class", so this is not a deviation |
| To clear the memory of the reference answers after an accepted restoration (item 4) | The preference trainer left a warmed cache of the reference answers after it had accepted a foreign continuation snapshot, and the next step read old numbers. The cache must be cleared in the successful branch before "accepted" is returned | `11.DPO/DpoTrainer.cs`, the method `TryRestoreContinuationState`; the scenario in `Tests/DpoReferenceScoreCacheTests.cs` | `9c0edc7f80` · 2026-10-29 · "An accepted restoration of the continuation resets the memory of the reference answers (section 4 of plan 95)" | `git log --format='%h %s' codex/dpo-implementation -- 11.DPO/DpoTrainer.cs` → `9c0edc7f80` in the second place from the top; 9 added lines of the working file and 131 lines of the new test scenario; in `experiments-v2/_runners/R95-S4-attempt-0001/` there is a run "without my edit" (`baseline-without-my-change`), that is, it is shown that without the edit the test fails | carried out | — |
| To finish two real consumer checks (item 5) | Two checks relied on numbers saved in advance instead of a real restored model: the choice of a token took recorded logits, and the reading by windows did not use the trained state. Both must be run on a real restored model | `Tests/ExperimentFixes/P08SamplerCompositionTests.cs` and `Tests/CacheAwareForwardTests.cs` | `2b804e4e74` · 2026-10-29 · "The numbers of a real restored model go into the choice of a token (section 5 of plan 95)" and `4b40c25cb8` · 2026-10-29 · "The trained state is read by three windows in a row and gives the same answer (section 5 of plan 95)" | `git log --format='%h %s' codex/dpo-implementation -- Tests/CacheAwareForwardTests.cs` → the upper line `4b40c25cb8` (37 added lines; the method `RestoredTrainedStateOfTheReadingExperiment_EmptyCachePrefillMatchesOrdinaryForward` is present in the file at line 300); for the choice of a token, 164 changed lines in `P08SamplerCompositionTests.cs`; both works have run manifests `source-hashes-and-receipt.json` and runs on deliberately spoiled inputs (`mutation-untrained-weights`, `mutation-window-offset-zero`) in `experiments-v2/_runners/R31-S1-attempt-0001/` and `R31-C1-attempt-0001/` | carried out | — |
| To make the check of the graph pruning reachable without a repeated training of the tokenizer (item 6) | The old adapter could only save and trained the tokenizer anew every time, therefore the check of the edge protection could not be set up. A separate assembly of the state from the saved files must be made and both structures built from the frozen trained vectors | The new `experiments-v2/RP01-MICRO/P2001/reachability-control/` with the adapter `ReindexedExperimentStateAdapter.cs` | `cf8f286e5a` · 2026-10-29 · "The check of the graph pruning became reachable; the protection still prevents nothing (section 6 of plan 95)" | `git log --format='%h %s' codex/dpo-implementation -- experiments-v2/RP01-MICRO/P2001/reachability-control` → the lower (first in time) line `cf8f286e5a`; 310 lines of the new program, 146 lines of the adapter, 565 lines of measurements, the state file of the run; the measured result is recorded in the description of the commit: pruning 20 of 20, prevented 0, reachable 8 of 8, right answers 12 of 12 | carried out | The substantive result is negative: the edge protection still prevents nothing. This is a measured result, and not unfinished work |
| To bring the check of the shape guard to the admission of a right input (item 7) | The shape guard was checked only on the refusal of a wrong vector. The second side must be proven: a right vector is accepted, gets into the memory and is read back by the new identifier | The new `experiments-v2/RP01-MICRO/P2101/shape-preflight-acceptance/` with the adapter `BoundedAcceptanceAdapter.cs` | `fd6054de53` · 2026-10-29 · "The shape guard is proven from two sides: it rejects the wrong and lets the right through (section 7 of plan 95)" | `git log --format='%h %s' codex/dpo-implementation -- experiments-v2/RP01-MICRO/P2101/shape-preflight-acceptance` → the line first in time `fd6054de53`; 305 lines of the new program, 73 lines of the adapter, 97 lines of measurements; by the description of the neighbouring commit it is measured: the composition is 8 and 9, one refusal by the shape, the search with a margin finds the new designation, the mapping knows nine, both controls fail for different reasons | carried out | — |
| To record the boundary between the native and the adapted random number generator (item 8) | This is not an edit of code but an architectural decision: until the owner of the random number stream is chosen, the common transfer stays on hold, because nobody has proven a bitwise transition from the present generator to the new one | The decision and the assigned acceptance cases recorded in the project | `7d0817d469` · 2026-10-29 · "The contract about the random number generator and the binding of the runs to the executed bytes (sections 8-9 of plan 95)" | `git show 7d0817d469`: the body of the commit records the decision verbatim: "the requirements of the section for the passport of the experiment … I checked by the recorded files, and no edits were required"; "What remains is the choice of the owner: an own stream for every structure … or a deliberately compatible common stream. The second variant is not provided"; "Until the contract is accepted, the common transfer of the generator stays on hold"; the acceptance cases are assigned: independent alternating structures, a continued addition, saving and loading, a refusal on a foreign version. In the diff there are 26 added lines of the study journal `docs/plans/replanning-possible-diffs/2026-10-28-transfer-audit-study-log.md` | is not a code change | The hold is lifted only by a separate work: the owner of the stream is chosen, the version and the name of the algorithm got into the snapshot, the refusal on a foreign version is checked |
| To bind the results to the really executed bytes (item 9) | A report could refer to a branch head that does not determine the uncommitted code of the run. Before the build the fingerprints of the project, the sources and the input data must be taken, after the build the fingerprints of the built libraries, and before the only launch they must be reconciled anew | The common run binding `experiments-v2/_runners/run-binding/New-RunBinding.ps1`, connected to both new hosts of the checks | `7d0817d469` · 2026-10-29 (the same commit) | `git log --format='%h %s' codex/dpo-implementation -- experiments-v2/_runners/run-binding/` → `7d0817d469`; 142 lines of the new common binding, 169 lines of the binding manifest for each of the two hosts, both launching scripts and both programs are changed; the numbers of the runs are named in the body of the commit: `332b1d7f13` for the reachability control and `de612a8b71` for the admission check | carried out | — |

## Table 3. The repair plan after the late audit (number 102), a queue of ten rows

This plan is returned to the canonical branch today (the second part of the work, see below). At the moment
the plan was written, all ten of its rows had the mark "remaining", that is, they were not carried out. The check
shows that since then the executors have closed the first four.

> **Note 31.10.2026 (executor).** The paragraph above and all the cells of the table below
> are kept as the historical comparison of 30 October and are not rewritten. Fresh verdicts
> are added next to them, in the same cell of the column "Status", with a date. The result in force:
> not the first four rows are closed but eight of ten. The full analysis with a
> proof for every row and for each of the six sub-items of queue
> row 6 is in the section "The recheck of the third table on 31 October" right after
> this table.

| Row | What it requires, in plain language | The required change | The found commit | Proof | Status | What remains |
|---|---|---|---|---|---|---|
| One lesson is one record of the memory (queue row 1) | Two lessons under one name were accepted: the dictionary was overwritten while the index kept growing, and one name meant different lessons in different parts of the memory. A batch with repeating names must be refused before the tokenizer and the index are built | `21.AgentInfrastructure/Logical/KnnLogicalUnit.cs`, the refusal code `TRAINING_EXAMPLE_ID_DUPLICATE`; the new class `Tests/ExperimentFixes/KnnExampleIdentityAdmissionTests.cs` | `3814bf1fd4` · 2026-10-30 · "Two lessons under one name are no longer accepted, and for an accepted memory all four counters are reconciled" | `grep -n TRAINING_EXAMPLE_ID_DUPLICATE 21.AgentInfrastructure/Logical/KnnLogicalUnit.cs` → line 213; `git log --format='%h %s' codex/dpo-implementation -- Tests/ExperimentFixes/KnnExampleIdentityAdmissionTests.cs` → the only commit `3814bf1fd4`; 56 added lines of the working file, 358 lines of the new test class, a separate run script | carried out | — |
| An answer given out must not rewrite the memory (queue row 2) | The copying separated the labels, but the answer itself was given out by a shared reference: a change of the received answer from outside rewrote the lesson. An explicit snapshot policy of the answer must be introduced | The new contract `21.AgentInfrastructure/Logical/IKnnAnswerSnapshot.cs`, changes in `KnnLogicalUnit.cs` | `78b1820177` · 2026-10-30 · "The answer of the trained memory is no longer given out by a foreign reference, and changing it from outside does not rewrite the lesson" | `git log --format='%h %s' codex/dpo-implementation -- 21.AgentInfrastructure/Logical/IKnnAnswerSnapshot.cs` → the only commit `78b1820177`; 272 lines of the new contract, 97 changed lines of the working file, 406 lines of tests `Tests/ExperimentFixes/KnnAnswerOwnershipTests.cs`, the documentation of project 21 is updated | carried out | — |
| Separate the memory of the dataset router from the input arrays (queue row 3) | The admission of a batch stored references of the calling side. An edit of a foreign array of features or labels after the training silently changed the answer to the same request. A new private table with own copies of both arrays must be built | `22.AgentAlgorithms/Context/PredicateDatasetRouter.cs`, the new class `Tests/ExperimentFixes/DatasetRouterMemoryOwnershipTests.cs` | `a218264d66` · 2026-10-30 · "The memory of the dataset router now owns the features and the labels of a lesson, and an edit of these arrays from outside does not change it" | `git log --format='%h %s' codex/dpo-implementation -- 22.AgentAlgorithms/Context/PredicateDatasetRouter.cs` → the upper line `a218264d66`; 33 changed lines of the working file, 231 lines of new tests; the body of the commit directly names this plan: "closes the third finding of the repair plan after the late audit of the twenty-ninth of October (plan number 102 …)"; a control run with the copying removed is recorded: exactly two tests of 47 failed, the other 45 are green | carried out | — |
| The refusal of a new batch keeps the accepted model (queue row 4) | The clearing of the memory went before the check of the new batch, therefore an unfit batch erased what was already trained. The new batch must be fully read and copied into a local variable, and only then the published table replaced as a whole | The sequence in `PredicateDatasetRouter.Train`, the new class `Tests/ExperimentFixes/DatasetRouterTrainingAtomicityTests.cs` | `2320613f85` · 2026-10-30 · "The tests pinned it: an unfit batch of lessons does not erase the trained memory of the dataset router" | `git log --format='%h %s' codex/dpo-implementation -- Tests/ExperimentFixes/DatasetRouterTrainingAtomicityTests.cs` → the only commit `2320613f85`, 389 lines of new tests | carried out | An honest reservation: the reordering "first assemble, then publish" itself came together with the previous row (commit `a218264d66`), and this commit added only the proving tests. The invariant is closed by two commits, and not by one |
| Check the state of the random number generator by fields, and not by its text form (queue row 5) | The test compared the snapshots of the generator through a text representation. They must be compared by fields, reusing the already existing sample of the comparison | `Tests/DpoReferenceScoreCacheTests.cs`, lines 210–212; the sample `DpoTrainerOptimizerStateHandoffTests.AssertRandomStateEqual` | not found | `grep -n 'ToString()' Tests/DpoReferenceScoreCacheTests.cs` → lines 211 and 212 still compare `CaptureRandomState(...).ToString()`; `grep -n AssertRandomStateEqual Tests/DpoReferenceScoreCacheTests.cs` → not a single match | not carried out (historical, 30.10) · **carried out** (in force, 31.10; commit `703e3c5dd3a`, the common helper `Tests/RandomStateFieldAssertions.cs`) | The historical requirement of 30.10, already fulfilled: Replace the comparison by text with a comparison by fields: the format version, the algorithm, the topology fingerprint, the fingerprint of the adapter setting, the state step, the number of entries, and for every key the stream domain, the initialization seed, the dropout seed and the consumption position. Check by a cheap acceptance: an unchanged copy passes, a change of the position, the seed, the key, an addition and a removal of an entry are rejected |
| To close the real consumer and the one-time launch in the binding of runs (queue row 6, six sub-items) | The common binding of runs has six things left undone: a single output root of the launching script and of the program; mandatory input files of the parent; the one-time right of a launch; the comparison of the whole recorded set of libraries; the honest completeness of the inputs of the build; the priority of a nonzero exit code over the analysis of the selection | Two launching scripts and two programs in `P2001/reachability-control` and `P2101/shape-preflight-acceptance`, the common helper `experiments-v2/_runners/run-binding/` | not found | `git log --format='%h %s' codex/dpo-implementation -- experiments-v2/_runners/run-binding/` → two commits in all, `7d0817d469` and `72b283e0145`, both of 2026-10-29, that is, both are already taken into account by the plan as a ground, and not as its fulfilment. A concrete failed check of the sub-item "the priority of a nonzero exit code": in `Assert-TestRunDiscovery.ps1` the function `Resolve-TestRunVerdict` checks an empty selection at line 128 EARLIER than a nonzero exit code at line 143, therefore the combination "an empty selection plus a real code 1" will return 9, while the plan requires 1. The sub-item "the one-time right of a launch" is absent: in `New-RunBinding.ps1` the atomic creation is applied to the reservation and to the completion (lines 769 and 1055), but there is no claim for a launch with the run number in `Invoke-BoundRun` | not carried out (historical, 30.10) · **historically declared carried out; PARTIAL by 107** (31.10; commits `5068766db7d` and `087ed2b9cea`) | A historical requirement of 30.10; the limit of the fulfilment is clarified by audit 107: Six addressed sub-items. The cheapest and the most dangerous one is the priority of a nonzero exit code: now an honest red run with an empty selection turns into the process code 9 |
| The verdict of an experiment must be computed from the observations (queue row 7) | In the thirtieth and fortieth experiments the verdict was assigned, and not derived from the saved observations. A separate evaluator that reads the saved observations, with its own record of the correction version, must be introduced | A new evaluator file in the hosts `P3001` and `P4001` | not found | `git ls-tree -r --name-only HEAD experiments-v2/RP01-MICRO/P3001/ experiments-v2/RP01-MICRO/P4001/` → the sources contain only `Bm25EpisodeMatcherCopy.cs`, `HybridFusionCopy.cs`, `P4001Fixtures.cs`; not a single file with signs of an evaluator or a correction | not carried out (historical, 30.10) · **historically declared carried out; PARTIAL by 107** (31.10; commit `2afbfd7d43c`, the scripts `Run-VerdictFromObservations.ps1` and the evaluators `verdict/` in both hosts) | A historical requirement of 30.10; the limit of the fulfilment is clarified by audit 107: Introduce an evaluator with three controls at zero training: the present saved data give exactly the separate conclusions; equal full-fledged panels do not give a constant conclusion about a difference of the split; an absence of the memory after the training does not get the verdict "fit" when the operation counters are right |
| A correction of a result must be read unambiguously (queue row 8) | In the thirty-first experiment the right numbers lie in the correction file (6 lessons, 21 requests in the budget, 4 extra, 25 in total), and the wrong 27 remained in the historical fields. One resolver of the effective result, bound to the fingerprint of the initial data, must be assigned | A resolver within the host `P3101` or of the common evidence reader | not found | `git ls-tree -r --name-only HEAD experiments-v2/RP01-MICRO/P3101/` → of the related files there is only the correction data itself `results/attempt-0001/metrics-budget-correction.json`; there is no code of a resolver | not carried out (historical, 30.10) · **carried out** (in force, 31.10; commit `aab5e5143f2`, the resolver `P3101/effective/EffectiveResultsResolver.cs`) | The historical requirement of 30.10, already fulfilled: Make a resolver: the input is the immutable initial data plus a correction bound to the fingerprint of the initial data; the output is separate typed counters and a record of the applied version. Acceptance: without the correction the historical fields are visible with a note; with the right correction 6, 21, 4, 25 come out; a correction for a foreign fingerprint is rejected |
| Check one ordinary path instead of two different overloads (queue row 9) | The semantic compiler calls the route recogniser on raw words, and this overload does not read the trained memory: another one reads it. On one and the same raw text the ordinary public entry must be called before and after the training, and the features, the called member, the state fingerprint and the final answer must be saved | `29.SemanticCompiler/Pipeline/SemanticCompilerPipeline.cs` and the corresponding route recogniser | not found | `git log --format='%h %s' codex/dpo-implementation -- 29.SemanticCompiler/Pipeline/SemanticCompilerPipeline.cs` → the last changes are `e6e838e21e0` of 2026-07-23 (adding the licence headers) and `7435932cb02` of 2026-05-01; after 29 October the file did not change | not carried out | Before changing the default path choose a concrete existing allowed owner and record by a separate limited architectural task: the initial public request, the producer of the real features, the schema, the concrete trained state, the called member, the final decision and the path of saving and restoring |
| New measurements only for the remaining questions (queue row 10) | This is not an edit of code but a list of the four remaining empirical questions (morphology, the benefit of training the mixing parameter, the benefit of trained segmentation on a real text, the sensitivity to the split) with a recipe for each and with a list of what must not be counted as a solution | Conditional work after rows 1–9 | not found and not required now | The plan itself (lines 177–186 of the returned file) calls this row conditional: "Conditional work after R1–R9; do not repeat all the completed experiments" and "These rows are the remaining empirical questions. They do not create new executable passports without a full limited recipe" | is not a code change | Nothing, until rows 1–9 are closed. Every question requires a separate full recipe with panels and metrics assigned in advance |

## The recheck of the third table on 31 October

This recheck was added on 31 October and rewrites nothing in the comparison of 30
October. It answers one question: is it true that of the ten rows of the repair plan
after the late audit five are not carried out.

### Why the comparison of 30 October understated what was carried out

The rule of the verdict stayed the same: a proof is a change of working
or test code in a commit that is an ancestor of the head of the canonical
branch. What changed is **which head is counted as the head**.

The comparison of 30 October checked the belonging by the local head of the working
directory. And the local head lags behind the published canonical branch:

| What | Value |
|---|---|
| The local head of the working directory | `0b799cdc19b` |
| The head of the published canonical branch `origin/codex/dpo-implementation` | `84db9575e13` (31 October) |
| The common ancestor | `70a1c253113` |
| The local head is ahead by | 3 commits |
| The local head is behind by | 31 commits |

Among these 31 commits lies the main closing commit of the binding of runs:
"The launch of an attempt of an experiment got one real owner and an honest binding to the
bytes" (`087ed2b9cea` of 30 October). It is an ancestor of the published head and **not**
an ancestor of the local one, therefore the check "only locally" did not see it.

A side consequence that is easy to take for someone else's unfinished work: in the
working directory 125 files are shown as changed, but nine files of the binding
of runs and of the two consumer experiments are **byte for byte equal** to the content of this
commit: this is not work in progress but a lag of the branch pointer.

### Fresh verdicts on all ten rows

| Row, human name | What is actually in the tree at the origin head | Commit and belonging | Verdict 30.10 | Verdict 31.10 |
|---|---|---|---|---|
| 1. One lesson is one record of the memory | the refusal `TRAINING_EXAMPLE_ID_DUPLICATE` in `21.AgentInfrastructure/Logical/KnnLogicalUnit.cs` line 213; the class `Tests/ExperimentFixes/KnnExampleIdentityAdmissionTests.cs` | `3814bf1fd4`, an ancestor: yes | carried out | **carried out** |
| 2. An answer given out does not rewrite the memory | a contract with the actions `ForStorage` and `ForRead` in `21.AgentInfrastructure/Logical/IKnnAnswerSnapshot.cs` lines 50–58; the class `Tests/ExperimentFixes/KnnAnswerOwnershipTests.cs` | `78b1820177`, an ancestor: yes | carried out | **carried out** |
| 3. The dataset router has its own copy of the features and labels | two element-wise copies in the method of admitting a batch `22.AgentAlgorithms/Context/PredicateDatasetRouter.cs` lines 28–55; the class `Tests/ExperimentFixes/DatasetRouterMemoryOwnershipTests.cs` | `a218264d66`, an ancestor: yes | carried out | **carried out** |
| 4. The refusal of a new batch keeps the accepted model | the publication of the locally assembled table as a whole, the same method line 54; the former clearing of the memory before the check is not in the code; the class `Tests/ExperimentFixes/DatasetRouterTrainingAtomicityTests.cs` | `2320613f85` and `a218264d66`, ancestors: yes | carried out | **carried out** |
| 5. The state of the random number generator by fields | the common helper `Tests/RandomStateFieldAssertions.cs`: a listing of the differences (line 50) and a requirement of equality (line 150); `Tests/DpoReferenceScoreCacheTests.cs` calls it at lines 218 and 298 | `703e3c5dd3a`, an ancestor: yes | not carried out | **carried out** |
| 6. The binding of runs, six sub-items | see the analysis of the sub-items below | `5068766db7d` and `087ed2b9cea`, ancestors of the origin head: yes; ancestors of the local head: no | not carried out | **carried out in full** |
| 7. The verdict of an experiment from the observations | `experiments-v2/RP01-MICRO/P3001/Run-VerdictFromObservations.ps1` and `verdict/AlphaPanelEvaluator.cs`; `experiments-v2/RP01-MICRO/P4001/Run-VerdictFromObservations.ps1` and `verdict/SplitSensitivityEvaluator.cs` | `2afbfd7d43c`, an ancestor: yes | not carried out | **carried out** |
| 8. An unambiguous resolver of the effective result | `experiments-v2/RP01-MICRO/P3101/Run-EffectiveResults.ps1` and `effective/EffectiveResultsResolver.cs`; the acceptance readings `P3101-acceptance-controls.json` | `aab5e5143f2`, an ancestor: yes | not carried out | **carried out** |
| 9. One ordinary path instead of two overloads | `29.SemanticCompiler/Pipeline/SemanticCompilerPipeline.cs` line 70 calls the recognition on raw words; in `29.SemanticCompiler/Routing/RouteClassifier.cs` the overload by words (line 54) does not read the trained memory, it is read by the overload by numbers (line 116) | there is no commit; the file of the semantic compiler has not changed since 23 July | not carried out | **not carried out** |
| 10. New measurements for the remaining questions | the plan itself calls the work conditional after the first nine rows | not required now | not a code change | **not a code change** |

### The six sub-items of queue row 6, one by one

The comparison of 30 October called the whole row not carried out and separately showed two
failed sub-items. A check by the published head shows that
all six are closed.

| Sub-item | What is actually in the code | Verdict 31.10 |
|---|---|---|
| a. A single output root of the script and of the program | a new common file of the boundary of the settings `experiments-v2/_runners/run-binding/RunOutputBinding.cs` is included into both programs of the experiments; without the root the entry refuses with the code `RUN_OUTPUT_BINDING_OUTPUT_ROOT_MISSING` before a single file is created | **carried out** |
| b. Mandatory input files of the parent | `Run-Reachability-Control.ps1` line 53: the indicators of the former run stand among the mandatory inputs, the list of optional ones is empty. The comment next to it says directly that earlier they stood among the optional ones and their substitution passed by the signature | **carried out** |
| c. The one-time right of a launch with the number of the run | `New-RunBinding.ps1`: the indivisible operation of the admission `Request-RunBindingLaunchAdmission`, a separate file of the claim `run-binding.launch.claim.json` with the number of the run, the refusals `LAUNCH_ALREADY_CONSUMED`, `LAUNCH_OWNER_LIVE`, `LAUNCH_OWNER_UNKNOWN`, `LAUNCH_CLAIM_CORRUPT` | **carried out** |
| d. The comparison of the whole recorded set of libraries | before the launch the file of the dependencies and each built library next to it are checked again, the refusal `RUNTIME_DEPENDENCY_CHANGED` | **carried out** |
| e. The honest completeness of the inputs of the build | the imports of the build are taken from its real graph through the preprocessing of the setting of the build (`Get-RunBindingRealImportGraph`, the source `MSBUILD_PREPROCESS`) instead of a list of seven constant names | **carried out** |
| f. The priority of a nonzero exit code | `Assert-TestRunDiscovery.ps1`: the branch of a real nonzero code stands before the analysis of the selection, for the combination "a real failure plus an empty selection" a separate name of the verdict `REAL_FAILURE_PRESERVED_EMPTY_SELECTION` is introduced | **carried out** |

The fulfilment of the sub-items is proven not only by the presence of code. The folder of readings
`experiments-v2/_runners/C01-RUN-BINDING-attempt-0001/` contains a frozen
set of 27 acceptance checks: **the red run: 9 passed, 18 failed** (exactly those
18 that are named in the prediction written before the run), **the green run:**
**27 passed, 0 failed**, plus a separate check of the contract of the launchers 5 of 5 with
a negative control on the former text of the scripts.

### What proves this recheck itself

The verdicts are given not by prose but by the script
`experiments-v2/_runners/TRANSFER-PLAN102-RECHECK-attempt-0001/Assert-Plan102RowVerdicts.ps1`,
which reads only the tree and the history of commits and reconciles the result with a
prediction frozen before the first run.

| Run | Checks in total | Matched the prediction | Diverged | Exit code |
|---|---|---|---|---|
| The first | 17 | 15 | 2 | **1** |
| The second | 17 | 17 | 0 | **0** |

The first run was red because of two defects of the script itself, not of the tree:
the search for the list of mandatory inputs broke off at the first element of the list, and
pouring the bytes of an object through a shell redirection distorted them by converting
the line ends. Both are mended, the journal of the first run is saved under a name with
a note about the defect of the tool, the frozen prediction was not rewritten.

### What this recheck does not prove

- **The correctness of the transferred changes.** The presence of the mechanisms, refusal codes
  and places in the code named by the plan is checked. There is no line-by-line analysis of the logic.
- **The genuineness of the runs from other people's commits.** The journals of the red and the green
  runs of the binding of runs are read as evidence with their numbers; they were not
  launched anew.
- **The state of the build and of the checking platform.** Neither the build nor the checking platform
  was launched in the course of this recheck.
- **That queue row 9 cannot be closed.** It is open and can be closed, but before a change of the
  default path it requires a separate limited architectural task:
  the plan itself requires this, otherwise it is easy to introduce an arbitrary wrapper instead of
  the real trained path.

## What remains to be done

> **Note 31.10.2026 (executor).** The list below is kept as the historical
> queue of 30 October and is not rewritten. Its items 1–4 are closed: the queue
> in force stands right after it, in the section
> "What remains to be done — in force on 31 October".

By importance, from the most important:

1. **An honest red run must not turn into a process code** (the sub-item "the priority of a nonzero
   exit code" of queue row 6 of plan 102). Now the common binding of runs checks an empty selection
   earlier than the real exit code, therefore a run that has really failed will, with an
   empty selection, report the code 9 "the selection is not proven" instead of the code 1 "the tests failed". This is a direct
   road to an unnoticed breakage, and the edit is cheap.
2. **The other five sub-items of the binding of runs** (queue row 6 of plan 102): a single output
   root, mandatory input files of the parent, the one-time right of a launch, the comparison of the whole recorded
   set of libraries, the honest completeness of the inputs of the build. Without them the run manifest promises more than it
   checks.
3. **The comparison of the state of the random number generator by fields** (queue row 5 of plan 102).
   A comparison by the text form passes by a substitution of the consumption position, exactly the field because of
   which the twenty-fourth experiment could not continue exactly.
4. **The verdict from the observations in the thirtieth and fortieth experiments** (queue row 7 of plan 102) and
   **an unambiguous reading of the correction in the thirty-first** (queue row 8). Both are about the report
   having to be a function of the saved numbers, and not a separately written text.
5. **The check of the ordinary path of route recognition** (queue row 9 of plan 102). The most expensive one:
   it requires a preliminary architectural task, because otherwise it is easy to introduce an arbitrary
   wrapper instead of the real trained path.
6. **Permanent coverage of the eight controls of the receipt of the fifth experiment** (the limit of queue row 2
   of plan 88). The controls exist and pass, but live in the code of the experiment itself: an ordinary run of the tests of the
   project will not catch a future breakage of the builder.
7. **Lift the hold on the transfer of the random number generator** (item 8 of plan 95). This is a decision, and not
   an edit: the owner of the stream must be chosen, the version and the name of the algorithm recorded in the snapshot, and
   the refusal on a foreign version checked.

## What remains to be done — in force on 31 October

Items 1–4 of the historical queue above are closed: an honest red run no longer
turns into a process code, the other five sub-items of the binding of runs
are introduced, the comparison of the state of the random number generator goes by fields, the verdict
from the observations and the unambiguous reading of the correction are done. The following remains, by
importance:

1. **Remove the lag of the working directory behind the published canonical branch.**
   This is not product work but hygiene, but it is more important than the rest: as long as
   the local head is behind by 31 commits and ahead by 3, any comparison "by the
   local head" will lie to the owner in the same way as this map lied on 30
   October. Until the lag is removed, the verdicts on what is carried out must
   be given by the reference `origin/codex/dpo-implementation`, and not by the local
   head.
2. **The check of the ordinary path of route recognition** (queue row 9 of plan
   102). The only really open row of this plan. The most expensive one:
   it requires a preliminary limited architectural task, because
   otherwise it is easy to introduce an arbitrary wrapper instead of the real trained
   path. The task must name a concrete existing allowed owner
   and record the initial public request, the producer of the real features,
   the schema, the concrete trained state, the called member, the final decision and
   the path of saving and restoring.
3. **Permanent coverage of the eight controls of the receipt of the fifth experiment** (the limit
   of queue row 2 of plan 88). It has not changed: the controls exist and pass, but live
   in the code of the experiment itself, and an ordinary run of the tests of the project will not catch a future breakage
   of the builder.
4. **Lift the hold on the transfer of the random number generator** (item 8 of plan 95).
   It has not changed: this is a decision, and not an edit: the owner of the stream must be chosen,
   the version and the name of the algorithm recorded in the snapshot, and the refusal on a foreign
   version checked.
5. **New measurements for the four remaining empirical questions** (queue
   row 10 of plan 102). Conditional work: every question requires a separate
   full recipe with panels and metrics assigned in advance.

## The limit of this check

What this comparison did **not** look at and what it does **not** prove:

- **The correctness of the transferred changes.** It is checked that the commit exists, lies on the canonical
  branch and touches the files named by the plan. Whether the code of these changes is read line by line and whether the
  logic is right: no, this was not checked.
- **The genuineness of the claimed runs.** In the commits lie the journals of runs with exit codes,
  including runs on deliberately broken logic. These journals are read as evidence of presence, but
  not a single test run was launched in the course of this comparison. The build and `dotnet test` were not performed.
- **The correspondence of the letter of the plan to the letter of the edit.** It was checked that the file named by the plan is changed and that
  the identifiers named by the plan appeared (names of refusals, names of test classes, numbers in the correction
  files). A full correspondence of every line of the plan's requirements to every line of the code was not checked.
- **The budgets of calls assigned by the plans.** The plans set exact budgets (for example, 32 forward calls to the
  model, 8 backward, 8 updates). Whether they were kept in reality was not checked.
- **The preservation of large binary files.** For the two saved trained starts it is checked only
  that the weights file is a real binary file of the claimed size, and not a pointer to nothing. The match
  of the fingerprint with the description of the bundle was not recomputed.
- **The rows marked "not carried out".** For them the absence of a commit is checked and the current
  state of the code is shown. It cannot be excluded that a part of the work is done in another place under another name and
  the search did not find it: the search went by the paths and identifiers named in the plans themselves.
- **The substantive result of the works.** I note separately: the row "check of the graph pruning" (item 6 of plan 95)
  is carried out, but its measured result is negative: the edge protection prevents nothing.
  That a work is carried out and that its result is useful are different things.

> **Note 31.10.2026 (executor), the limits of the recheck itself.** The list above
> is kept as the limits of the comparison of 30 October and is not rewritten. To it is added
> the main limit found: **the belonging of a commit must not be checked by the**
> **local head of the working directory.** The comparison of 30 October did exactly this, and
> exactly therefore it called four closed rows not carried out. The right
> reference is `origin/codex/dpo-implementation`.
>
> In addition, for the one who will publish this edit: the published
> version of this file contains two lines more than the local one: a note about the
> limit of the comparison right after the heading, added by commit `69032ac1e0a`. This
> note declares the historical correspondences of commits not to be rewritten and
> points to the current remainder in the next two files. The edits of 31 October are made
> in other sections of the file and do not touch it, but at the publication it **must not**
> **be lost**. A separate finding there: the names of the two files that this
> note refers to are **different** on the published branch and in the working directory,
> therefore the links from the note do not open in the working directory. This is someone else's
> wording, and it must not be corrected silently here: a separate work is needed.
