# Audit of the transfer of experiments into code — 9 November 2026

## The conclusion

The examined slice contains real corrections confirmed by sources and saved runs. At the same time, the closing of a single mechanism is too easily read as the completion of the whole product chain. The most urgent problem is that the tests themselves can overwrite the published proofs of a past acceptance. In addition, two gaps were found in the description of the lifecycle: the accumulation of paraphrases after a change of the correct plan, and the proof of the provenance of the rejected answer.

This audit keeps the accepted narrow results. It does not assign a PASS to the whole branch: the broad checks contain two recurring failures, some regular product calls are not connected yet, and some of the saved states are restored only by an experimental reader.

**What was done here:** reading the sources and the history, checking the Git blobs of the received files, analysing the saved TRX and JSON, an independent recomputation of selected observations, an inventory of the queues, clarification of the cards and a concrete repair plan. **What was not done:** a new C# build, a run of xUnit/PowerShell, new training, loading numerical weights into the model. The available environment has no `dotnet` and no `pwsh`; all future native checks below have the status UNRUN. The numbers from old TRX are checked saved results, not results of a new session.

## 1. Recorded sources and coverage

| Source | Checked version | Meaning of the limit |
|---|---|---|
| `llm_mvp_core`, `codex/dpo-implementation` | [`f37a8faa338a705c340579a2ad225dfd27b42cf7`](https://github.com/lubochka/llm_mvp_core/commit/f37a8faa338a705c340579a2ad225dfd27b42cf7) | Also contains a later correction of the accounting of overwritten receipts. This is not only the list of commits from the task. |
| `xiigen-planning`, `llm_plan3` | [`b6fd49de851432389df834744a245d970ec57cf6`](https://github.com/lubochka/xiigen-planning/commit/b6fd49de851432389df834744a245d970ec57cf6) | The historical planning side as of 4 November. The later core is not attributed to this version of planning. |
| Transfer queue | 124 unique `work-*` in the registry | 114 original work items, seven additions 115–121 and three 122–124; this is the number of work items, not the number of successful transfers. |
| Experiment queue | 131 unique Q rows | All have RESULT_RECORDED. This is the presence of a result record, not 131 correct experiments and not 131 QA PASSes. |
| In-depth scientific analysis | 22 selected rows | For 19 the report and/or the sources related to it were checked; for P48, P49, P50 the saved JSON were additionally recomputed. The other 109 did not get an independent re-assessment of the scientific result in this analysis. |

The full row-by-row scope of the check is stated in [experiment-coverage-131.csv](experiment-coverage-131.csv). The inventory does not replace a check of the correctness of each of the 131 experiments. For the transfers, [transfer-inventory-124.csv](transfer-inventory-124.csv) is kept: the historical status text is not converted automatically into a current PASS.

The Q number in the transfer queue and the Q number in the experiment queue belong to different spaces. For example, transfer Q12 is targeted delivery; experiment Q048 is P48. The report therefore names the mechanism or the P/FIX-ID next to the number.

**Check before publication.** The core branch moved forward to [`a8ae59f5a2a8d6df68daeed8ad4eca839700e94f`](https://github.com/lubochka/llm_mvp_core/commit/a8ae59f5a2a8d6df68daeed8ad4eca839700e94f). The two added commits change only `Tests/DpoReferenceScoreCacheTests.cs` and the handover; the cards prepared for clarification did not change. The late record separately confirms the writers of the old attempts and reports three more families that leave fixtures in the versioned tree. The second commit adds the acceptance of the reference-model cache; it was not recomputed by this audit. The documents are published on top of the new head without rolling back these changes, and the main conclusions keep the limit `f37a8faa` stated above.

The method of the check is taken from the applicable project skills: architectural and code analysis, plan checking, experiment-design, test-integrity, test-failure-triage, learning-path-audit, claim-verification, prompt-patch-authoring and human communication. The concrete decisions and limitations are listed in [card-strengthening.md](card-strengthening.md). The audit does not claim to have read all 195 files of the skills catalogue and does not carry the general examples of the skills over into a new training budget.

## 2. Priority findings

### F01. Tests keep writing into the published first attempt — high priority

**Observation.** `TranslationLateCorrectionAnnotationConsistencyTests` hard-codes `AttemptId = "attempt-0001"`, finds the repository root, creates the path `artifacts/fbe/<FixId>/<AttemptId>` and writes through `File.WriteAllText`. Such a repeated run replaces the file of the same attempt. A similar scheme was found in `TranslationBatchJsonLearningTests`, `TranslationExactTopicMemoryTests`, `TranslationRequiredWholeTermLearningTests` and `TranslationSourcePolarityLearningTests`.

This is confirmed not only by reading the code. The last checked commit and the handover describe a real repeated run: 30 writes in seven places, 12 differences; the new results were saved separately, the old ones restored. Restoring the bytes removed the consequences, but did not change the writing code. The historical and the new result can both be correct for their versions; the danger lies in losing the ability to tell them apart.

**Why the cards missed the error.** What was checked was the presence of the report and the preservation of the produced artefact after the run, but not the right of the next run to write into the same directory. The negative control did not include a repeat or a parallel writer.

**Repair.** A common mechanism that allocates a unique run directory, a ban on writing into published evidence roots, exclusive creation and a tie to source/assembly/attempt. Check two sequential and two concurrent writers without new training; the old hashes must stay the same. After that the allowed broad regression writes only into the new directory. The detailed task A01 is in the plan.

Source: [writing test](https://github.com/lubochka/llm_mvp_core/blob/f37a8faa338a705c340579a2ad225dfd27b42cf7/Tests/ExperimentFixes/TranslationLateCorrectionAnnotationConsistencyTests.cs), [handover](https://github.com/lubochka/llm_mvp_core/blob/f37a8faa338a705c340579a2ad225dfd27b42cf7/docs/plans/replanning-possible-diffs/SESSION-HANDOVER-2026-11-03.md), [restoration commit](https://github.com/lubochka/llm_mvp_core/commit/f37a8faa338a705c340579a2ad225dfd27b42cf7).

### F02. After the correct plan changes, old lessons permanently forbid accumulation — high priority

**Proven mechanics.** In `PromptFlowGroundingModel.Train` all historical pairs with the same `FlowRef` are collected. Accumulation of features is allowed only if each of them has the same body of the chosen plan. `OrchestrationKnnStore.Add` does not delete the former pairs. Therefore the sequence looks like this:

| Step | Content of the lesson for one FlowRef | Action of the current code |
|---|---|---|
| 1 | Correct plan A | Create the features of A |
| 2 | Correct the right plan to B, input B1 | The historical A is incompatible; replace the features with B1 |
| 3 | One more paraphrase of the same new B, input B2 | The historical A is still incompatible; replace again, lose the features of B1 |
| 4 | The next compatible B3 | The same permanent veto of A |

This is a conclusion from the branching of the source, not a new native run. The direct loss of the vocabulary is proven mechanically; the final user answer to each concrete request must be checked by a separate test of the regular consumer.

**What remains accepted.** The saved 9/9 of FIX-RET confirm the merging of paraphrases with an unchanged target. The plan-change control ends right after the replacement and even records that three historical pairs are kept. It does not check the next compatible lesson. The card itself prescribed the comparison with all former pairs: this is a gap of the composite scenario in the plan, not proof of a dishonest execution of the plan.

**Repair.** Explicitly define the active revision of the target and its group of compatible lessons. Keep the history; do not use the old revision as a permanent ban on accumulating the new one. The features and the full body of the answer must belong to one active revision. After A→B1, check B2, saving, loading of a new object and B3. Do not declare `max` a universal mechanism for resolving conflicts.

Sources: [Train and CanAccumulateCompatibleInputFeatures](https://github.com/lubochka/llm_mvp_core/blob/f37a8faa338a705c340579a2ad225dfd27b42cf7/42.ProjectWikiDomain/PromptFlowGroundingModel.cs), [storage of historical pairs](https://github.com/lubochka/llm_mvp_core/blob/f37a8faa338a705c340579a2ad225dfd27b42cf7/42.ProjectWikiDomain/OrchestrationKnnStore.cs), [current plan 15](https://github.com/lubochka/llm_mvp_core/blob/f37a8faa338a705c340579a2ad225dfd27b42cf7/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/15-prompt-flow-retention.md).

### F03. Equality to the request text is wrongly used as proof of a substituted answer — high priority

`TranslationCorrectionLearningAdapter.BuildLesson` rejects the correction if `ActualRejectedAnswer` coincides with `SourceText`. But a real failed translation can return the source phrase untranslated. In that case the value of rejected equals the source lawfully: this very answer is the one that must be corrected. The opposite situation is also possible: an arbitrary other text will not coincide with the source, but that does not make it an answer that was actually issued.

Hence a check of the content does not prove the provenance. The current contract implements this ban on purpose and tests it; what was found is precisely a gap of the DTO/plan. The regular automatic producer is not yet connected to the adapter, therefore this is not declared an observed end-to-end regression of the current user flow.

**Repair.** Tie the correction to the receipt of the issued answer: request/answer identity, the recipient and its version, the actual answer, the provenance of the check. Two mandatory opposite checks: a real answer equal to the source is admitted with a confirmed correction; a source substituted for another answer that was actually issued is rejected before the write. Simply removing the condition `rejected == source` does not close the task.

The already accepted results of the delivery of two corrections and of the restoration of 8+2 answers are kept. They check known corrected rows, not generalisation. A repeated delivery of a lesson ID and the regular call site are still separate open contracts.

Source: [BuildLesson](https://github.com/lubochka/llm_mvp_core/blob/f37a8faa338a705c340579a2ad225dfd27b42cf7/27.TranslationDomain/TranslationCorrectionLearningAdapter.cs), [card R34-FB](https://github.com/lubochka/llm_mvp_core/blob/f37a8faa338a705c340579a2ad225dfd27b42cf7/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/106-feedback-and-transition-memory-plan-2026-10-30.md), [saved attempt2](https://github.com/lubochka/llm_mvp_core/tree/f37a8faa338a705c340579a2ad225dfd27b42cf7/artifacts/fbe/R34-FB/attempt-0002).

### F04. Recurring baseline failures must not be turned into a general green status

In the saved TRX of R34-FB: before the change 542/544, after it 553/555. The two names and causes coincide:

1. `TrainWithStepMany_HasNoUndocumentedPublicDirectTrainerMutationOverload` fails on line 91: 2 text occurrences of `TrainAdmittedWithStepMany` are expected, 3 are found. The checks of the public overloads run earlier; this particular failure does not prove the appearance of a third public bypass. The third call is in the continuation of the checkpoint lifecycle. The admission boundary in each path must be checked, then the fragile counter replaced by a semantic contract. A simple change `2→3` is not enough.
2. `Run_RepositoryOwnedModelCheckpointUnsafeParentsFailBeforeTraining("corrupt")` corrupts the bytes of the weights, expects `CANDIDATE_INVALID`, gets `MANIFEST_INVALID`. Both results are a refusal, but the semantics of the classification are not agreed. The failure happens before the later assertions of the absence of output/checkpoint: this TRX does not by itself confirm that they were executed. First establish an independent loader contract, then check the diagnostics and the absence of mutations.

The before/after coincidence supports the conclusion «this transfer did not add an observable failure» in this set. It does not make the set successful and does not release anyone from a separate repair of the original fault.

Sources: [TRX before](https://github.com/lubochka/llm_mvp_core/blob/f37a8faa338a705c340579a2ad225dfd27b42cf7/artifacts/fbe/R34-FB/attempt-0001/baseline-before-fix.trx), [TRX after](https://github.com/lubochka/llm_mvp_core/blob/f37a8faa338a705c340579a2ad225dfd27b42cf7/artifacts/fbe/R34-FB/attempt-0001/regression-after-fix.trx), [API test](https://github.com/lubochka/llm_mvp_core/blob/f37a8faa338a705c340579a2ad225dfd27b42cf7/Tests/TranslationDpoTrainerBridgeApiBoundaryTests.cs), [unsafe parents test](https://github.com/lubochka/llm_mvp_core/blob/f37a8faa338a705c340579a2ad225dfd27b42cf7/Tests/TranslationDpoTrainEvaluateRunnerTests.cs).

### F05. Corrected arithmetic does not automatically correct the measurement contract

In P48 the historical copy of the backward pass diverged into NaN. These are training attempts that took place and ended in a numerical failure, not «there was no training». In the current product `ProbeNeuralNetwork` the derivative is already corrected by an earlier commit. Repairing it again on the basis of the old copy is not required.

**Concrete open defect of the P49 instrument.** In `P4901/attempt-0002/Program.cs` the final `weights_all_finite` is computed, but is part neither of the 12 `guard` checks (518–537) nor of the choice of `learningValidity` (660–663). An acquisition in at least one arm does not exclude a corrupted other arm. Therefore adding finite to the report is not enough: the finiteness of the final state and of the assigned readouts of **each** arm must be a mandatory condition of `VALID_FOR_NAMED_UNIT`; on a violation the scientific hypothesis stays `OPEN`. A distinguishing control is needed: NaN/Inf only in A or only in B, with the correct answers of the other arm kept. This is a gap of the machine admission, not a claim of a false positive result of the saved P49: the published diagnostics of this experiment are finite. [Verdict chain in the source](https://github.com/lubochka/llm_mvp_core/blob/f37a8faa338a705c340579a2ad225dfd27b42cf7/experiments-v2/RP01-MICRO/P4901/attempt-0002/Program.cs#L518).

The recomputation of the saved P48/P49 showed two general dangers: EXAM repeats TRAIN; identical inputs available to the model have different targets. Therefore even a correct algorithm has an accuracy ceiling below 100%, and the name EXAM does not make the check independent. In future cards the state of the numbers, the overlap of the sets and the ceiling of distinguishability must affect the admissible conclusion, not remain footnotes after PASS.

Detailed numbers: section 4. Sources: [P48 attempt2](https://github.com/lubochka/llm_mvp_core/tree/f37a8faa338a705c340579a2ad225dfd27b42cf7/experiments-v2/RP01-MICRO/P4801/results/attempt-0002), [P49 attempt2](https://github.com/lubochka/llm_mvp_core/tree/f37a8faa338a705c340579a2ad225dfd27b42cf7/experiments-v2/RP01-MICRO/P4901/results/attempt-0002).

### F06. Mechanism, real call and restoration remain different obligations

For the targeted delivery Q12, the presence of the coordinator and of its local tests does not prove inclusion in the regular product producer. For R34-FB the adapter and an explicit entry point exist, but the place of the automatic call is not assigned. For Q06 the agreed format is accepted narrowly; the product reader/stop-policy and the quality on the assigned donor should not be considered finished on the basis of a test helper. For Q11 the architectural record about placing the common contracts in `00.Core` already exists; it need not be turned into an «unknown owner» again. Concrete questions of wiring and of the selection policy before the trained path remain.

P50 shows a useful effect of reading the trained memory and a separate experimental reader. Reflection restoration of the experimental structure is not equal to a check of the standard native Import/Load and of the regular `ExecuteAsync`. The clarifications of the cards forbid transferring one kind of restoration onto another.

Sources: [registry and late acceptances](https://github.com/lubochka/llm_mvp_core/blob/f37a8faa338a705c340579a2ad225dfd27b42cf7/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/01-registry.md), [E2E plan](https://github.com/lubochka/llm_mvp_core/blob/f37a8faa338a705c340579a2ad225dfd27b42cf7/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/20-prompt-domain-e2e.md), [SFT format/readout](https://github.com/lubochka/llm_mvp_core/blob/f37a8faa338a705c340579a2ad225dfd27b42cf7/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/62-supervised-framing-and-learning-readout.md).

### F07. The current navigation contradicts the late acceptances

The top instructions of the README/registry keep directing to Q03, although late acceptances are already recorded below. Rows next to each other can carry «ДЕЛАТЬ» (DO), the historical «Не реализовано» (not implemented) and a later ROOT_ACCEPT. The experiment index still has 11/131 and an unassigned Q012 at the top, while later records exist. It already has a protection: the dated NEXT and the numbers are declared historical, and the current count is prescribed to be taken from the Q table. Therefore this audit establishes an ambiguity of the entry point and an excessive cost of reconciliation, not the fact of an unlawful run according to the old NEXT. A separate current projection is needed that keeps the history and this protection.

A dated warning and a separate slice were added. A full automatic reconstruction of all accepted areas is not replaced by a search for the word ROOT_ACCEPT: it can occur in a negation, a reference and a narrow partial admission. Each work item needs separate fields «mechanism», «regular consumer», «restore», «native run», «scientific conclusion», «open remainder».

### F08. The source bindings are wrong, not the very possibility of referring to a commit SHA

The registry itself admits a debt of 109 bindings; the sample given there has lines beyond the end of the file and wrong places. A text search helps to find a symbol in a changed tree. For proof, consistent repository/commit/path/blob/symbol are still needed; a line range is only a convenient navigation inside the checked version. The wrong pair «commit + line» should not be replaced by arbitrary current text, losing the version.

This session checked the blob SHAs of the received sources and JSON; it does not present a full repeated verification of all 109 historical bindings as done. Task A08 assigns their one-by-one check without training.

**Rejected finding.** 18 registry links to `../fixes-based-on-experimentsperiments/` at first looked wrong because of the spelling of the directory. A check of the exact tree at the pinned SHA confirmed: such a directory exists, and all four target files 41/51/53/55 are in it. The links work; they were not corrected. An unusual name and the absence of a locally downloaded file do not prove a broken link. This is a separate check of navigation, not part of the number of 109 source bindings. [Checked directory](https://github.com/lubochka/llm_mvp_core/tree/f37a8faa338a705c340579a2ad225dfd27b42cf7/docs/plans/replanning-possible-diffs/fixes-based-on-experimentsperiments).

## 3. Which transfers are confirmed by saved results

The numbers in the table are **test outcomes**, unless stated otherwise. They are not an estimate of quality on the user distribution.

| Transfer | Checked saved results | Admissible conclusion and limit |
|---|---|---|
| FIX-RET: merging of features | Target 4/9 before → 9/9 after; related regression 57/57 before and after | Compatible paraphrases of one target are retained. The composite chain after a change of target is F02. |
| FIX-NG: a number does not mean a null-check | 7/10 → 10/10; regression 62/62 → 62/62 | The concrete labelling of a direct non-nullable int relational pattern is corrected. Not a universal analysis of nullable/alias/composite. |
| FIX-P108-CARRIER: feature carrier | 3/8 → 8/8; related regression 8/8 | The assigned sequence is accepted; an incorrect carrier is not lost silently. |
| FIX-P52-TAGS: former annotation | Red set 0/5; extended green 13/13 | Sets of different size: one must not write «all 13 were red». Broad check 443/445. |
| FIX-124-S05: role of the noun | 1/10 → 10/10 | Parse, keys and checkpoint are made consistent. Broad check 453/455. |
| FIX-P64: full admission before the cap | In the published report 29/36 → 36/36; broad 453/455 → 464/466 | For this row the report and the code change were checked; the whole raw log was not recomputed separately here. The two former failures remain. |
| R34-FB: delivery of the correction | 5/11 → 11/11; broad 542/544 → 553/555; attempt2 contains separate snapshot/process checks | Two known corrections are read, eight former answers are retained. Not held-out quality and not an automatic producer. |

The paths and the extracted counters are available in [saved-receipts.json](saved-receipts.json). In P52 and in the Unicode transfer, the change of set size requires a comparison by names, not a subtraction of aggregates. A mutation or red control can fail because of a missing API; such a control proves the presence of the contract, but does not replace a behavioural counterexample on a wrong value.

## 4. Check of the accuracy and execution of the experiments

### P48: lesson weights and the wrong derivative

The saved attempt2 contains the old and the corrected copies. From the raw answers, the old arms give 2/16; all 16 readout rows are marked non-numeric. The recorded weight diagnostics report 1971 and 1974 NaN out of 2486 values; the consistency of these counters was checked here, the weight payloads themselves were not loaded independently. The corrected arms both give 12/16 and 3/4 on EXAM; their answers coincide in all 16 rows.

The deterministic ceiling from the available input equals 12/16 because of conflicting targets. All four EXAM pairs occur in TRAIN. Therefore the current conclusion: the corrected arithmetic restored meaningful training on this panel; **the benefit of weighting A against B is not distinguished**. The success of the derivative repair must not be attributed to the curriculum factor, and 12/16 must not be declared under-training without analysis.

### P49: the warm start kept the local benefit, but did not prove generalisation

When the two backward orders were compared, all 64 matched answer records coincided. For the corrected variant:

| Panel | Cold arm after | Warm arm after | Interpretation |
|---|---:|---:|---|
| New material B, including the designated EXAM rows | 6/8 | 7/8 | +1 row, +12.5 percentage points; local benefit kept |
| Only new training rows | 4/6 | 5/6 | Repeated reading of training material |
| Whole panel | 6/16 | 11/16 | Mixes acquisition of the new and retention of the old |
| EXAM | 2/4 | 3/4 | All 4/4 pairs overlap with TRAIN; not independent generalisation |
| Old training rows of warm: before → after | — | 6/6 → 3/6 | There is forgetting; the overall gain does not cancel it |

The constant-answer ceiling of the whole panel is 6/16; the cold arm gives the same. The ceiling of a deterministic answer from the actual input is 12/16. The change of all warm rows relative to warm-before: seven acquisitions and four losses. The `old_only` sub-panel keeps 4/4, but it does not include all old training obligations: showing only it as «retention of everything earlier» is forbidden.

Both arms get 60 new updates each; preparing the warm state cost another 600 updates. This price must not be excluded from a conclusion about savings. A comparison at one dose point does not measure the sample-efficiency curve or a stable speed of reaching the same quality.

**Conclusion:** the thesis of a local benefit of the warm start survived on the correct derivative; the theses of an independent EXAM, of no forgetting and of universal quality do not follow. +12.5 p.p. is not equal to a +12.5% relative change: relative to 6/8 it is +16⅔%.

### P50: the effect in the consumer exists, the restoration limit is narrower

According to the saved data, the regular consumer inside the experiment: cold 2/4, A 2/4, B 4/4. A has one action journal, B two; there is no literal overlap of the four EXAM inputs with TRAIN. The accuracy of the trained unit itself is 8/8 TRAIN, 4/4 EXAM. A separate experimental reader returns 16/16 routes with a recorded Train=0.

This is a positive effect for this experimental path. It does not prove native serialisation, the loading of `KnnLogicalUnit` and a subsequent `ExecuteAsync` in the product: the reader restores the experimental representation. The card is required to name the API and the type of the restored object, not to write a general «restore passed».

All calculations are given in [experiment-saved-recomputation.json](experiment-saved-recomputation.json); the script [recompute_experiment_evidence.py](recompute_experiment_evidence.py) reads the saved JSON and does not run training. 13 input blobs were checked exactly. For the other selected experiments see the separate [experiment-review.md](experiment-review.md), where the corrected current defects and the historical limitations are kept separately.

## 5. What was corrected in the descriptions and how to continue

Dated additions were made to the common check contract, to the cards of retention, feedback, SFT format, E2E and P36/P37/P48/P49/P50, and also to the navigation of the two repositories. The old results and the assigned budgets were not rewritten. The new composite check is explicitly marked as future; the diagnostic recomputations are not called training.

Order of repair: **A01 preservation of evidence → A02 two baseline causes → A03/A04 lifecycle and provenance → A05 scientific admission → A06 product calls → A07/A08 current statuses and bindings**. A07/A08 and the preparation of A05 can be done in parallel by reading; the run of the broad tests depends on A01. The code repair and the new native acceptance are described in [repair-plan.md](repair-plan.md) and were not performed here.

For each correction a concrete promise must be closed: what changed in the answer, where the lesson is written, which consumer reads it, what is restored and which counterexample is detected. A test counter, a hash and a correct identifier do not prove this on their own.
