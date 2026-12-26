# 110. New results after P55 and the actual state of the transfers

1 November 2026. The stage is READ_ONLY_RESEARCH and the requested documents. In this work no training, inference, tests or builds were launched, the product code and the old results were not changed. The current branch is `codex/dpo-implementation`, the HEAD that was read is `0b799cdc19b` (P56). The working tree contains numerous foreign changes; they are kept. The presence of a source or a report in it does not mean the publication of a commit or a successful acceptance.

## First: what has already changed in the sources

Plan 109 must not be executed anew as a whole by the old description. The current working tree already has two of its parts, but this is not yet a proven full transfer.

| Assignment | What was directly read on 01.11 | The limit of the conclusion |
|---|---|---|
| FIX-P53-BATCH-JSON | `TranslationMachine.TrainStructuredBatchAsync` calls `ValidateStructuredBatchRowsReadable` before the first trainer; an unreadable Input/Chosen JSON of a trained row returns BATCH_ROW_UNREADABLE | This is a working uncommitted implementation of the preflight and not the former measured staging B. It checks the syntax; held-out and unknown-unit are skipped. Full atomicity is not proven |
| FIX-P54-PHRASE-COVERAGE | `ExecutorUnit.TryComposeFromPhraseMappings` still sorts the phrases by length and chooses FirstOrDefault from left to right | The full planner from 109 was not found in this consumer; it must not be closed by the presence of an experimental composer |
| FIX-P55-SOURCE-POLARITY | `TranslationMemorySourceLaw.Compare` and the store cascade have an optional `enableEnglishPolarityField`; the EN_RU executor passes true | The opt-in code is in the working tree. The presence of the flag alone does not prove native quality, resources or a fresh-load |

Primary sources: [the training machine](../../../../27.TranslationDomain/TranslationMachine.cs:89), [the translation executor](../../../../27.TranslationDomain/TranslationTrainedUnits.cs), [the admission rule](../../../../27.TranslationDomain/TranslationMemorySourceLaw.cs:52), [the memory cascade](../../../../27.TranslationDomain/TranslationUnitContracts.cs:249). The directory `artifacts/fbe` planned in 109 was absent at the moment of reading. This is not proof that there were no other runs; saved logs in other places require a separate reconciliation.

For the next executor: first compare this working code with the original requirements of 109 and with the actual receipts below. Do not create a second preflight/a second polarity flag, do not roll back foreign work for the sake of reproducing the old A, do not record the former measurements of the copied B as results of the present native code.

## The native acceptance of P53/P55 that was found: what is confirmed, what remains

The logs were found in `experiments-v2/_runners` and not in the planned `artifacts/fbe`. These are saved foreign runs that were read on 01.11; there is no new launch in this audit.

| Transfer | Saved red → green | Training evidence | Remainder |
|---|---|---|---|
| P53 | [directory](../../../../experiments-v2/_runners/FIX-P53-BATCH-JSON-attempt-0001): the new set 2/3 →3/3 | Before the correction the erroneous batch added identity1→2, the pairs KNN3→6 and exact1→2, although version/history stayed as before. After the preflight all these values are preserved; then the correct batch gives 3/3, the fresh load 3/3 | Only an unreadable JSON of trained rows; held-out, typed DTOs and arbitrary exceptions of the trainer are not closed by this |
| P55 | [directory](../../../../experiments-v2/_runners/FIX-P55-SOURCE-POLARITY-attempt-0001): the new set 2/3 →3/3 | Three real lessons; the panel 0/4 before Train, 3/4 after the old A, 4/4 after the corrected B; retention3/3, fresh-load4/4 and 3/3 | The assigned EN_RU profile is proven. The whole English language/other directions are not proven; the common set 313/315 |

For the historical A take `receipts/01-before-fix/arm-A-receipt.json`, for B `receipts/03-after-fix/arm-B-receipt.json`. The root `arm-A-receipt.json` are overwritten by a late state: P55 A is already 4/4 there. The name of an arm without the phase and the source identity does not define the baseline. Do not call root A→root B an independent confirmation of the gain 3→4.

The full expense of the saved new tests **before and after** differs from the minimal recipe of plan 109. P53: 9 native batch calls, 14 assigned rows, 10 lessons in successful receipts **and also 1 actually applied lesson of the crashed batch**, 42 ordinary-flow readings. P55: 4 native batch calls, 12 lessons, 48 ordinary-flow readings and 3 sensitivity readings; separately 20 law probes before and 20 after, without Train. These diagnostic probes support the training experiment, they are not one themselves. It is forbidden to hide the lesson of the crashed batch from the dose on the ground that the final result did not return.

The resource data are saved, but the order/JIT do not permit declaring a measured acceleration of the native path. For example, P53 valid-party allocation164160→164440 bytes (+0.17%), wall47.715→3.015ms; P55 Train allocation552016→328088, wall149.862→5.213ms. These are single stages of different phases, not a stable benchmark. The checkpoint sizes P53=4586 and P55=5681 bytes belong to their own corpora and do not form an A/B comparison. An explicit correction of the preservation of the learned state/of the right answer has a separate ground of admission; the absence of a full resource comparison should not be passed off as a proven non-deterioration of all axes.

### Two red tests: first tie the log to the source

In both directories the common set has 313/315 before and after, with the same two failures. This is not proof of new regressions of P53/P55 and not proof that the current build is green.

1. `TranslationDpoTrainerBridgeApiBoundaryTests.TrainWithStepMany_HasNoUndocumentedPublicDirectTrainerMutationOverload`: the log reports expected2/actual3 public overloads. The current [TranslationDpoTrainerBridge.cs](../../../../27.TranslationDomain/TranslationDpoTrainerBridge.cs:480) has two public `TrainWithStepMany` and an internal `TrainAdmittedStepMany`. The expected number must not be changed to 3 by the old log. In a future permitted check tie together the test assembly, project/configuration and the source commit/dirty diff; if a third public bypass of the admission really appeared, correct its boundary, keeping the check of the exact signatures and of the obsolete API.
2. `TranslationDpoTrainEvaluateRunnerTests.Run_RepositoryOwnedModelCheckpointUnsafeParentsFailBeforeTraining`, case=`corrupt`: `...CHECKPOINT_CANDIDATE_INVALID` was expected, the log got `...CHECKPOINT_MANIFEST_INVALID`. The test corrupts a real sealed weights file and requires a refusal before the training. The current [loader](../../../../14.ContinuousLearning/Training/RepositoryOwnedModelCheckpointLoader.cs:165) returns `CorruptCandidateErrorCode` after the diagnostics of the candidate. First establish the actual branch of the error on the same build. Do not widen the assertion to "any error" and do not accept both codes without an established contract and a check of zero mutations/training calls on the refusal.

In this audit these tests were not launched. The cause of the discrepancy between the logs and the current code is **not established**; a stale DLL is only a possible explanation, not a finding. By the current data it is not required to change the existing assertions. The next executor keeps the red logs and records the exact new terminal outcome; the broad gate stays open until such a confirmation.

## C03: the correction of the false success of the child test already has a result

[C03-PUB-REPAIR-attempt-0001](../../../../experiments-v2/_runners/C03-PUB-REPAIR-attempt-0001) contains baseline/red/green logs, a report and a TSV of the stages. The saved green set is 3/3. By the TSV both participants reached `trainer_invoked`: one returned success=true, the second `GENERATED_CAPABILITY_ARTIFACT_ALREADY_EXISTS`. These are two calls of `TrainAndRegisterAsync` and not two completed trainings. The control without GO recorded `trainer_called=false` and the expected refusal.

The current [child test](../../../../Tests/DefaultLogicalCapabilityTrainerTests.cs:5004), after recording GO_TIMEOUT, calls `Assert.Fail` instead of the former successful return. The direct code and the stages confirm the correction of the diagnostics. The parent waited for readiness37755ms with deadline240000ms; this explains why the former 30 s were insufficient for this launch. Do not assign a repetition of the already done repair of the waiting. It does not close R9, the ordinary prompt→trained router→domain, and does not prove a success of the full common set.

## A new testable boundary: an error of the held-out evaluation after the update of the memory

The readability check explicitly skips `HeldOut=true`. The loop then applies the real lessons, and only after that calls `MeasureHeldOutAccuracy`; the version, the history and the final result are written later. The measurement calls `trainer.MeasureAccuracy`. Consequently, if the reading of a held-out row throws an exception, an already changed memory is possible in the absence of an accepted batch receipt. This is a separate question from the corrupted JSON of a trained row in P53.

Sources: [the order of Train/evaluation](../../../../27.TranslationDomain/TranslationMachine.cs:119), [MeasureHeldOutAccuracy](../../../../27.TranslationDomain/TranslationMachine.cs:868), [ExecutorUnit.MeasureAccuracy](../../../../27.TranslationDomain/TranslationTrainedUnits.cs:476). There is no measured effect of a new correction here. It is forbidden to consider this hypothesis a successful transfer, to change the product or to launch an experiment on the basis of this analysis.

A search for combinations of held-out with malformed/unreadability/atomicity did not find a separate recipe in the Markdown of the repository and in 1028 Markdown/text files of `possibleDifs`. This is the limit of a concrete search, not a statement about exhaustive novelty among all former materials and branches. A future card is assigned, [Q129 HELDOUT-ADMISSION-ATOMICITY-01](../experimets/cards/HELDOUT-ADMISSION-ATOMICITY-01.md): one saved trained start, A/B from it, an erroneous held-out row, a refusal before the mutation in B and a correct batch after the refusal. The status is NOT_RUN; do not include it in the successful transfers. A zero Train of the whole programme is not suitable.

## The scope of this audit

The researcher `/root/late_positive_evidence_review` separately reconciles P56–P65 by the original reports/raw/runner and the current native source. The local commit HEAD/P56 was read; the remote publication was not checked by this session. P57–P65 were read from the working tree. The package of evidence is the [review](reviews/2026-11-01-post-p55-evidence-review.md), the addressed assignments are [111](111-post-p55-transfer-plan-2026-11-01.md). The historical packages 104–109 are kept; new hypotheses do not replace their measured results.

The skills were used in an addressed way: the current AGENTS/CLAUDE, task-slice-golden-rule, architect-behavior-classifier, planning-session-startup, plan-review, generated-code-review, prompt-patch-authoring, human-readable-architecture-audit, output-readability-gate; the dictionary of human communication was read in full. A full reload of all the governance/skill files of many thousands of lines is not claimed. The direct task in force limits the work to research and Markdown.

## The order of the remaining preparation

1. Do not repeat P53/P55/C03. For the broad gate keep the two concrete failures and first establish the correspondence to the current build; a ready corrective product diff for these tests is not assigned yet.
2. The new successful grounds are the five addresses of 111. P56/P65 have a narrow plan of correctness; P60 stays conditional because of the loss of `please`; P62/P64 do not get the full-flow status by a component lookup. P61 requires a coordinated version of the keys and a separate design, without passing to the executor the task "find another set". The mathematical causes and the original losses are kept in the review.
3. P54 and Q128 keep the former owner 109. The new Q129 stands after Q128 in the single index, does not push back the current PRIMARY and is not considered a success before the measurement.
4. For the e2e prompt→domain the concrete path 108 is in force: `InternalLlmGateway.InspectRouting → SemanticTeachingPromptCompiler → DomainClassifierUnit → Classify(int[]) → MapDomain → ResolveAdapterWithFallback`, with 4 real Train and 10 ordinary InspectRouting. The publication of C03 and the narrow translation flow of 111 do not replace this router plan. Its native checkpoint/generalization and the LLM generation stay separate unclosed axes; do not promise them by a routing receipt.

The active 108/109, the README/the registry of transfers, the contract 03 and the queue of experiments are coordinated. The table contains 129 Q and 65 RESULT_RECORDED; the next unperformed PRIMARY is Q066. For P05/P48 the separate status of an unclosed training repair is kept. The new Q129 was checked by the researcher `/root/late_positive_evidence_review` against the API/the doses/the identity oracle; his package is in the named review. This is one analysis of P56–P65 and of one new setup, not a repeated audit of the whole directory or of all branches.
