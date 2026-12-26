# 121. Addressed plan after P102: the checker, the execution and the product boundaries

<!-- POST107-ROOT-AUDIT-2026-11-02:START -->
## Refinement after P107: 2 November 2026

This is a **historical slice after P102**. The later state is described in [audit 123](codex-123-post107-transfer-and-experiment-audit-2026-11-02.md) and [plan 124](codex-124-post107-addressed-repair-plan-2026-11-02.md): R09 terminal metrics is already implemented; the build of Tests is corrected; the targeted P85/facade remains open. Now 107 recorded/23 future, nextQ108. The other requirements below are preserved in the part that is not closed; the old dates, budgets and results are not rewritten.
<!-- POST107-ROOT-AUDIT-2026-11-02:END -->


Ground: [audit 120](120-post102-transfer-and-executor-audit-2026-11-02.md), core `15745b357e055055ee9bc58b52cc374d90580961`. Status: **PLANNED_PRODUCT_WORK / NOT_EXECUTED**. The documentary interpretation is corrected now; the runtime changes listed below are not made. No item is launched by the existence of this plan. The original doses/Q are kept; the correction of the saved evidence gives no permission to repeat the training.

## Priority and order

First make the acceptance reliable and the recovery of an attempt safe (R01–R04). Then close the product losses of data and the errors of admission (R06–R09), in parallel under permitted independent assignments. R05 is a limited native acceptance of the already implemented P85. R10 is a separate scoped-expression boundary. R11 keeps these rules in the task for the executor. The old 118/RF remain the sources of the detailed fixtures; this plan makes them more precise and does not create repeated FIX/PRIMARY.

## R01. One checker of the text and a full decoder receipt — priority P0

**Owner:** the experimental harness `experiments-v2/RP01-MICRO/P10201/src/P102TrainingStepBridgeCopy.cs` and the future host/evaluator helpers. Product `09.Inference/TextGenerator.cs` only for a separate agreed addition of an actual-token receipt, without a hidden change of the generation.

1. Extract a named pure function `(prompt, actualText, goldFacts, stopInfo) → verdict`; both procedures, the calibration and the acceptance, call it. Separate the exact text from the facts stdout/postfix, contradiction and completeness. For the limited rubric define the supported wordings; outside it UNJUDGEABLE is kept in the denominator.
2. Feed the positive canonical one and a lawful paraphrase, the negative 10/120/new-value/contradicting tail/empty/truncated through the real callable. A corruption of the text must change its verdict. Do not use bool-vs-bool instead of a check of the input.
3. Add a correcting receipt for the four saved texts, with a reference to the unchanged historical attempt. The expected facts TRAIN correct, EXAM numeric wrong are checked by an independent program, not by the model output.
4. Before a future launch check the cap against the canonical IDs; collect the actual chosen IDs, the decoded text, the reencoded IDs and the stop reason separately. Do not change the historical cap46. A full repetition of the readings from S0/S1 requires a separate bounded continuation with an additional 0Train; without it the fields of the actual trace remain UNKNOWN.

**Red check:** a gold with an opposite tail is mistakenly true on the old StartsWith; the new evaluator gives false. **Retention:** a correct paraphrase passes by its meaning, the canonical one remains exact. **Done:** the calibration and the final assembly of the result use one function, the mutation is detected, all existing answers are evaluated again without training. This corrects the evaluation, not the EXAM result of the model.

## R02. One attempt, a confirmed stage and recovery — P0

**Owner:** `P10201/Run-Experiment.ps1`, the admission in the bridge; the common run-binding contract `experiments-v2/_runners/run-binding/` after a check of the entry scripts that are really used. Do not invent the absent Invoke-BoundRun.ps1.

Replace "if there is no successful exit, it is allowed to start" with a terminal ledger of the exact ID: process identity, stage, issued actions, saved state, exit/timeout. An atomic claim does not get a new suffix to bypass an occupied ID. A live/unknown process requires waiting for the original handle. A nonzero exit allows a repetition only with a proven PRE_MODEL and a permitted host repair. After UPDATE_ISSUED/STATE_SAVED the recovery reads the same S1 without a new Train. The timer limits a specific child, the receipt confirms the stop; the comment 600s does not count as a control.

**Cheap acceptance:** a dummy child without a model increments a persistent counter instead of the update. Check an active claim, a pre-model failure, a post-counter/report failure, a stale/unknown PID, a timeout and a repeated request. In all the late cases the counter remains 1; an early repair does not erase the price of the first attempt. The test must call the real admission runner, not a separate copy of the condition. **Done:** a repetition does not call the paid callback, the terminal receipt is sufficient for the recovery, the all-attempt cost ledger is kept.

## R03. The real inputs of the build and of the consumption — P0, a continuation of RF02

**Owner:** `experiments-v2/_runners/run-binding/New-RunBinding.ps1`, the reader of the corresponding runner; P102 `Run-Experiment.ps1` and `src/ContinuousLearning.csproj` as a concrete failure witness.

Assemble the evaluated project instance `(path, effective properties)` with the actual Compile, imports, props/targets and the reference closure. Sign exactly the snapshot that the compiler/child receives. A manifest-only rehash does not prove the absence of a change between the check and the opening. Implement explicitly the strategy of an immutable snapshot or of a refusal of the reader when there is a change; name the external dependencies and the toolchain versions separately.

**Red check:** exclude the directly connected `CodeDocumentationGenerationConfiguration.cs`; change a mandatory Compile Include after the preparation; evaluate one csproj with two different properties. The outcome must be a non-admission/different instances and not a common PASS by the signature of the path alone. Keep the already corrected extra/optional drift cases. The test child really reads the fixture bytes and reports the digest; the test checks the receipt of this reader. **Done:** no mandatory input that is actually read is absent, an unknown input does not become 0/ignored. New model training is not required for the check.

## R04. Correct the meaning of the report and the price of the attempts — P0, without Train

**Owner:** a separate correcting evidence record for P102 and summary/registry, the future reporter. The historical report/raw remain the original document.

Name separately the TF position accuracy, the free prefix length, the independent semantic verdict, NLL, the actual/reencoded IDs. Correct changed-weights→nonzero-gradients and "only two Backward→the other logits without a signal". Give the inventory together with the concrete array: do not mix argmax4/6 and best-unnamed1/9. Mark the optimizer moments after step1 as NOT_MEASURED until the payload is read and bound to the checkpoint.

The all-attempt ledger includes 6build/4runtime; the successful 109.939367s/32 188 097 352allocated bytes must not be renamed into the whole session. Do not restore the unknown total CPU/peak/allocations with an invented zero; cumulative allocations are not equal to the peak. Keep separately the source-derived 192 calls and the proven PRE_MODEL boundary of the three failures. **Acceptance:** a recalculation from the saved JSON and the logs, exact definitions/denominators, raw unchanged. The documentary part of this item is done by audit 120; the runtime reporter remains a future repair.

## R05. Accept the already introduced P85 through the real project — P1

**Owner:** `12.SemanticCompiler/Prediction/MethodKnn.cs`, `12.SemanticCompiler/SemanticCompilerFacade.cs`, the existing `Tests/ExperimentFixes/MethodKnnTieIsResolvedByDistanceTests.cs`.

Do not rewrite the already added distance tiebreak. Execute the existing targeted tests with the ordinary test project/toolchain; add one ordinary facade witness with UseMethodKnn=true, CSharp, a sufficient native training size and a call of the real consumer method. The test must reach the predictor and not the keyword ClassifyDomain. Keep the current-label last-in-alphabet, k1/k5 and the 24 untied retention cases from the oracle.

**Red check:** a removed distance ThenBy returns the former wrong answer; the farthest mutation fails too. A majority of the votes remains a majority; at a full equality the declared ordinal fallback is admissible. The other boundary of equal distances at the cutoff and the sibling StructuralKnn/FileActionKnn are not mended automatically. **Done:** exact native commands/exit and ordinary consumer evidence on the final bytes. Now 35/35 is saved component evidence, native_acceptance=NOT_EXECUTED. A repetition of the original training of P85 is not needed.

## R06. An atomic batch of Translation — P1, RF01

**Owner:** `27.TranslationDomain/TranslationMachine.cs` (`TrainStructuredBatchAsync`, preflight, heldout evaluation), the state of the trained units/history/version/readiness.

The syntax preflight of the training rows exists already. The remainder: check all the DTO that are used, including heldout, and provide a common transaction state→metrics→history→version. A preflight alone does not protect against a late exception of Evaluate/save. What is needed is a staged state/clone or an equivalent rollback of the whole set, then a single publication of the snapshot; the runtime readers must see a consistent version. First describe the ownership/serialization and only then choose the mechanism.

**Red checks:** a new lawful lesson + malformed heldout; JSON42 instead of the expected DTO; a late failure of the evaluation; a late failure of the persistence. After every rejected batch the hash of the memory/identity/version/history/readiness and the answers are equal to S0. After a lawful batch the new lesson is visible exactly once, also in the live/fresh child state. Q129 examines only the syntax-heldout boundary, it does not prove the whole transaction. Do not extend its dose of 4batch/4lessons. **Done:** the test uses the public batch entry and the ordinary Execute, and not the preflight function alone.

## R07. Admission of a candidate before the cap and the choice of the tier — P1, RF06

**Owner:** `TranslationUnitContracts.cs` / `TranslationKnnStore.FindNearestCascade`, `TranslationTrainedUnits.cs` / `ExecutorUnit.TrySelectKnnCandidate` and its caller.

Assemble a common admission by direction, target law and SourceTokenSimilarity before the top limit and before the decision "the tier is found". Do not hide the minimum-source threshold after the final choice. Count the logical lesson identity and the repeated signature/prefix/structure records separately; dedup does not replace the admission.

**Red checks:** the first 5 candidates are unlawful, the sixth is lawful; the full tier has source0.50, passes store0.35 but not caller0.60, while the prefix candidate 1.0 is lawful. The lawful candidate must be found. The panel goes around the exact/word/phrase early returns with an explicit path receipt; otherwise NOT_REACHED. An all-invalid case keeps the honest refusal. Do not turn «Фиолетовый фонарь сейчас светится» (the purple lantern is shining now) with "now" absent from the saved targets into a full semantic PASS because of the availability of KNN alone; do not fit the gold and the lessons. **Done:** the ordinary translation output observes all the conditions, the existing exact positives are retained.

## R08. Typed decode and multi-token UTF-8 — P1

**Owner:** `01.Tokenizer/BpeTokenizer.cs` (Decode), `09.Inference/TextGenerator.cs` and the actual caller of the strict result.

Explicitly separate the legacy tolerant decode and a strict result with the unknown IDs, the UTF-8 remainder and a status of completeness. Choose the call-site policy, carry it through to the greedy and the stochastic branches and to the final answer that is output. Do not invent an EOS, do not replace the whole vocabulary with an ASCII range; Russian letters and multi-byte characters can be assembled from several tokens.

**Red checks:** an unknown ID between correct tokens must not disappear without a status even if the final text matched the gold; a valid Russian multi-token sequence passes; an unfinished suffix at LENGTH_LIMIT is explicitly marked; an invalid candidate does not win by a greedy argmax that goes around the check. **Done:** a real user, the strict consumer, distinguishes a correct translation from the loss of a token. P99 is not declared a neural check: its recorded scope is different. Separate exact tests may use the saved trained tokenizer without a repeated BPETrain; a new PRIMARY follows its own dose.

## R09. The final Wiki metrics separately from the averages over the training — P1

**Owner:** `42.ProjectWikiDomain/ProjectWikiDpoMetricRunner.cs`, `CrossStackBusinessFlowGraphTrainingPipeline.cs`, `CrossStackBusinessFlowGraphManifestPublisher.cs`.

Keep the correct pair-weighted averaging as TrajectoryAverage*. For Final* either measure the final state on a given frozen panel or leave it unknown; renaming the mean into final is inadmissible. The publication gate must consume the needed terminal metric with its origin and panel ID, together with the heldout that is already mandatory. Plan the Compatibility/serializer change explicitly, do not rewrite the old reports as new measurements.

**Red check:** trajectories with the same weighted average but with a different final checkpoint must give different terminal verdicts when the threshold is crossed. An absent final observation blocks its comparison with 0.75 and does not turn into 0. Do not compute the final truth and the test expectation with the same averaging helper. **Done:** a trace from the endpoint reader to the gate, nullable/typed missing, the saved trajectory values without a loss of history.

## R10. Expression body scoped-target and the common tie policy — P2

**Owner:** `MethodKnn.ExtractOuterBodyKindBag`, `TrainWithTargetScope`; the current Q130. Current/input extraction and Next/target extraction are different roles. The current ordinary expression fix P83 does not close Body=null in the scoped target.

The only factor is the projection of the outer body of the target method. The expression body is read without including nested lambda/local function; do not add an artificial Ret for the sake of the needed label. The new distance tie rule P85 is common in A/B; do not change the majority panel Q130 into a hidden tie experiment. **Acceptance:** the assigned 4pairs,4fits/32pair presentations/32Predict, k1/k5, the expected 2/4→4/4 is a forecast so far; the nested callable controls remain. The component acquired-pair accuracy does not mean unseen generalization or a restore that the API does not provide.

## R11. Apply the skills through a checkable task — P0, the documentation is ready

**Owner:** [40](../experimets/40-effective-executor-context-2026-11-02.md), start prompt, 34/39, transfer02/03/04/90, addressed cards. Before it is entered, every future work has owner/caller, one factor, a named state, the full budget, a shared scorer, WRONG/CORRECT and a reaction to a failure. The loaded roles of the skills are connected with concrete decisions; a percentage of lines is not declared to be the quality of a review.

**Check:** the next executor explains, for his own exact ID, one expected positive example and one false PASS, names the actual consumer and the recovery after update. If this is absent, the package is not ready, even with all the fields filled in. A correction of the source/test does not mean a weakening of the gold; a negative scientific result is kept. This check does not create a new queue and does not permit an automatic launch of Q104.

## R12. Reconcile the additional area of P103 — P0 for the reporting, without Train

**Source:** concurrent c8f3908f and a separate [input check](../../../../experiments-v2/_audits/2026-11-02-post102-executor-audit/p103-concurrent-intake.md). **Owner:** supplemental evidence/summary of P103; the future host admission and cost ledger. The main A/B 0→3 recipients and 0/3→3/3named is kept.

Do not call the whole host executed exactly in PRIMARY: shown are 29observations, 22offered/19admitted lesson rows, 15 non-empty Unit.Train, 1rejected empty call and 1standaloneBPEfit. The nested 15BPEfits and 18source-derivedExecute are counted on separate axes. Before a future paid call the remainder of the common budget is checked; additional "diagnostic" fits do not become free. R02 separately implements the actual deadline, not only its printing.

Correct the causal statement about forgetting: two different factory results with the sizes 3/1 are not before/after of one trained state. For a future check of continuation first name the real API/owner/state identity; if such an API is absent, record CONTRACT_ABSENT, do not create a second singleton as an allegedly restored first one. The current report is made more precise by the source without additional fits; a new continuation program is not assigned by this item. The check that the correction is ready is the identity lineage and a full counter of the saved actions, not a desired answer after new training.
