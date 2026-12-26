# Audit of the XIIGEN experiment transfers — 9 November 2026

**Result:** the saved data of five experiments, the key parts of the transfer into the product and the new results that appeared during the audit were checked again. A targeted repair plan and 15 additions to the cards were prepared. Defects were found in the protection of the instruments, in the provenance of the corrective lesson and in the choice of the active target; the useful results of the corrections already made are kept.

This is an addition to the existing audit of 9 November, not a re-declaration of the whole queue as accepted. The inventory covers 124 work IDs and 131 Q rows. The deep numerical re-check applies to P48, P49, P50, P52 and P58; the transfers listed below were checked against concrete sources and saved evidence. The other rows did not get a new scientific or native acceptance.

## 1. Slice, materials and the limit of reliability

| Source | Immutable revision | Use |
|---|---|---|
| llm_mvp_core, codex/dpo-implementation | 54f23d501b5dec3454637573f8856dd664ca1bdf | Main slice of the code, the cards and the saved attempts |
| xiigen-planning, llm_plan3 | 04ae31e9232d7c8763bd393a36fc163ac2fd0149 | Original setups and the clarifications already made |
| Late arrival of core | 35790cae1d3b1617833dc6b3808d10b0957edb1b | Separate package P49 attempt-0003; the limit is described in section 7 |

Sources: [main core](https://github.com/lubochka/llm_mvp_core/tree/54f23d501b5dec3454637573f8856dd664ca1bdf), [planning](https://github.com/lubochka/xiigen-planning/tree/04ae31e9232d7c8763bd393a36fc163ac2fd0149), [late core](https://github.com/lubochka/llm_mvp_core/tree/35790cae1d3b1617833dc6b3808d10b0957edb1b). The old [audit and plan](https://github.com/lubochka/llm_mvp_core/tree/54f23d501b5dec3454637573f8856dd664ca1bdf/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/audits/2026-11-09) are kept as history.

The work distinguishes four kinds of evidence: reading the exact source; an independent recomputation of saved data; a historical execution log; a new native run. For the files, the Git blob SHAs were checked. The main auditor has 48 received files, the numerical reviewer 62; these sets partly overlap and do not add up to the number of unique sources. The 10 late files of P49 were checked separately. The manifests list the exact paths and hashes.

There are no new native builds and tests in this environment: the commands dotnet --info and pwsh -NoLogo -NoProfile -Command '$PSVersionTable.PSVersion.ToString()' both ended with exit 127, command not found. The Python recomputation is not presented as C# execution. This limitation of this audit does not deny the author's historical runs. New calls of training and of the model in the audit: 0. Details in evidence/native_runtime.json.

The current project rules of architecture, of planning and its checking, code examination, prompt engineering, QA/QA automation, test diagnostics and human communication were applied. The archived rules were compared with the current November contracts; the requirements of another product were not carried over automatically. An independent reviewer separately recomputed the data and checked the documentary corrections; this is a division of tasks within one team, not a panel of different models.

## 2. Main conclusions and the order of corrections

| ID | Conclusion | Level of confirmation | Action |
|---|---|---|---|
| F01 | The tests write into the published attempt again; changing the number constant protects only the first write | Current writers and File.WriteAllText | First, exclusive allocation of a run root and a separate publication |
| F02 | The historical target A hinders the accumulation of B1/B2; with an identical request, KNN can return the old body of A | Source and limited reproducible counterexamples, without native E2E | A common active revision for the features, the choice of the pair and the answer |
| F03 | The equality of rejected and source wrongly replaces the check of the answer's provenance | Current adapter and a reachable echo fallback | Check the answer actually issued against the receipt, keeping the other refusals |
| F04 | The returned clipped loss and p−y belong to different functions in the saturated region | Formula, source, an independent finite difference | Reconcile the objective and the diagnostic; keep the corrected backward |
| F05 | In P48 a3 the finite flag does not govern the result; Infinity is missed by the predicate | Current code that forms the status | A single validator → status/verdict/exit; negative controls of one arm |
| F06 | P52/P58 call the cold score the limit of the constant answer; after the correction, P58 mixes the familiar row with the unfamiliar ones | Recomputation of the gold and of the answer route | Correct baseline, separate exposure counters and an erratum |
| F07 | The self-written «2/2» and the incomplete expense scope do not prove the execution of the class | Report templates and a static count of calls | External terminal receipt and a full expense register |
| F08 | The saved regression has two known failures before and after the change | Analysis of two TRX | Analyse the contracts; do not rename the red package as green |

F01, F05 and F07 are corrected first: they determine whether the check can be repeated safely and whether its conclusion can be trusted. F02–F04 require targeted changes in the respective owners. F06 is corrected without retraining: the original data are kept, the new calculation is published as a correction. The [full plan](repair-plan.md) contains the limits, controls and closing conditions.

## 3. Errors on the path from the experiment into the product

### F01. The immutability of evidence remains an unenforced requirement

In P48 a3, a single AttemptNumber="0003" does remove the mismatch of the number in several places. But the same test on the next run again creates the path of the published attempt and calls File.WriteAllText. Similar hard-coded directories remain in P52 a2, P58 a2, five old translation families and the gradient runner attempt-0001. The presence of a directory or the message «do not write into the tracked attempt» is not a write lock.

The consequence is practical: a checker can replace the evidence under check with their own run. Later it is impossible to tell the original result from the result of the check. Because of this, a general dotnet test is not assigned automatically before the writers are eliminated.

A single run root is needed, allocated by exclusive creation before setup. All measurements of one run get one run ID; the original attempt is opened only for reading. Moving from the temporary run into the published attempt is a separate operation after terminal. A repeated or concurrent writer must refuse before training or get another root, keeping the original hashes. A failure of saving must not start Train again. The scope of the correction includes the helper and all users found, not only the new number of P48.

Sources: [P48 writer](https://github.com/lubochka/llm_mvp_core/blob/54f23d501b5dec3454637573f8856dd664ca1bdf/Tests/ExperimentFixes/P4801WeightingCurriculumCeilingTests.cs), [P52](https://github.com/lubochka/llm_mvp_core/blob/54f23d501b5dec3454637573f8856dd664ca1bdf/Tests/ExperimentFixes/P5201RejectedAnnotationAddressArmsTests.cs), [P58](https://github.com/lubochka/llm_mvp_core/blob/54f23d501b5dec3454637573f8856dd664ca1bdf/Tests/ExperimentFixes/P5801CorrectiveLessonCounterExampleArmsTests.cs), [old translation writer](https://github.com/lubochka/llm_mvp_core/blob/54f23d501b5dec3454637573f8856dd664ca1bdf/Tests/ExperimentFixes/TranslationLateCorrectionAnnotationConsistencyTests.cs).

### F02. The active target must determine both the feature memory and the body of the answer

The correction for the retention of compatible paraphrases is useful: merging the features prevents the former overwriting in the narrow accepted scenario. But Train checks compatibility with every saved lesson of the same FlowRef. After A→B1 the old A stays in the history. When a compatible B2 arrives, the all-history check rejects the merge again, and the features of B1 are replaced.

There is a second, separate gap. FindLearnedPair limits the candidates by FlowRef, but not by the current revision of the target. If B1 corrects exactly the same visible request as A, both pairs have the same closeness. Then the lexical PairId can select A. The regular consumer uses the selected chosen body: correct features of the new target do not yet guarantee a new answer text.

This is not a hypothesis about a duplicate PairId: the wrapper already excludes a repeated identifier. The counterexample uses different identifiers and an identical request. The check is reduced to the actual rules of the current selector; the full C# consumer was not executed in this environment.

The repair must introduce an explicit active compatible revision of the target and apply it at the same time in Train, grounding, KNN and restore. The history is kept for audit. Re-sorting PairId, deleting the history or unconditionally merging incompatible targets do not restore the contract. The plan provides one distinguishing scenario of five batches and 25 regular readouts; B2 has a separate paraphrase and a unique feature, so that identical B1/B2 do not make the check degenerate.

Sources: [PromptFlowGroundingModel](https://github.com/lubochka/llm_mvp_core/blob/54f23d501b5dec3454637573f8856dd664ca1bdf/42.ProjectWikiDomain/PromptFlowGroundingModel.cs), [OrchestrationKnnStore](https://github.com/lubochka/llm_mvp_core/blob/54f23d501b5dec3454637573f8856dd664ca1bdf/42.ProjectWikiDomain/OrchestrationKnnStore.cs); reproducible mechanical examples: evidence/source_counterexamples.py and the JSON next to it.

### F03. The provenance of rejected cannot be established by comparing two strings

TranslationCorrectionLearningAdapter.BuildLesson refuses when ActualRejectedAnswer equals SourceText. But the real fallback can output exactly the source text. In that case the corrective lesson is lawful, and the current heuristic blocks it. At the same time, an arbitrary invented rejected that differs from the source does not become genuine merely because of the inequality.

An identifier of the answer actually issued is needed, and the link request/answer/receiver/state version. The positive control is a confirmed correction of a real echo; the opposite one: the source is substituted for another issued answer. Simply removing the equality guard without a provenance check is not enough. The refusals are kept when there is no confirmed correction and no admissible recipient.

A separate limit is the training signal. P58 shows a difference in the content of rejected, but the two main arms get the same trained state and answers. The existing translation trainable units use chosen. This does not cancel the supervised acquisition of the correction or the targeted delivery; it means that the presence of rejected in the DTO does not by itself prove preference training. Such an extension needs a separate named consumer and objective.

Source: [correction adapter](https://github.com/lubochka/llm_mvp_core/blob/54f23d501b5dec3454637573f8856dd664ca1bdf/27.TranslationDomain/TranslationCorrectionLearningAdapter.cs), [P58 a2](https://github.com/lubochka/llm_mvp_core/tree/54f23d501b5dec3454637573f8856dd664ca1bdf/experiments-v2/RP01-MICRO/P5801/results/attempt-0002). The accepted targeted mechanism and the saved restore check 8+2 are not declared absent; the regular producer and the idempotency of the lesson remain separate open limits.

### F04. The corrected backward is kept; the objective needs clarification

ProbeNeuralNetwork already computes the upstream derivatives from the state before the update; «correcting» the order again is not required. The remaining mathematical problem: the returned loss equals −log(max(p, 1e−7)), while the gradient p−y corresponds to the unclipped cross-entropy.

For logits [0, −20] and target=1 the probability is about 2.061×10⁻⁹. Clipped loss ≈16.11809565, stable cross-entropy ≈20.00000000. The finite difference of the clipped loss equals 0, while the derivative of the stable CE and p−y are close to −1. This is a pure arithmetic counterexample, not a claim that the saved random fixture was already in saturation.

The main gradient tests cover embedding, W1/b1 and W2/b2, but use a stable unclipped objective on a moderate fixture. The additional oracle of P48 a3 checks only 704 coordinates of W2. It is useful in its area, but does not replace the upstream checks. Repair: choose a consistent objective or explicitly name the clipped quantity a separate diagnostic; add a saturated control and state the parameter families exactly. Zeroing the correct gradient for the sake of agreement with the clamp is not proposed.

Sources: [ProbeNeuralNetwork](https://github.com/lubochka/llm_mvp_core/blob/54f23d501b5dec3454637573f8856dd664ca1bdf/35.ExperimentsV2/Core/ProbeNeuralNetwork.cs), [full gradient tests](https://github.com/lubochka/llm_mvp_core/blob/54f23d501b5dec3454637573f8856dd664ca1bdf/Tests/ExperimentFixes/ProbeNeuralNetworkGradientTests.cs), [additional oracle](https://github.com/lubochka/llm_mvp_core/blob/54f23d501b5dec3454637573f8856dd664ca1bdf/experiments-v2/RP01-MICRO/P4801/src/WeightingCeilingAndOracle.cs). The general problem is already named in the current planning amendments; the new part here is the exact tie to P48 a3 and to the limit of its oracle.

## 4. Accuracy of the experiments and the instruments

### F05. P48 a3: the computed finite flag does not determine the scientific verdict

In P4801WeightingCurriculumCeilingTests the comparison is considered numerically valid when NotNumber is zero in both arms and the loss on the steps is finite. The helper counts Infinite separately, but the predicate does not use it. More important is that comparisonNumericallyValid is then printed and serialised, while learning_validity=VALID_FOR_NAMED_UNIT, hypothesis_status=NOT_SUPPORTED_IN_VALID_COMPARISON, exit_code=0 and problems=[] are written as literals. There is no assert or fork that ties this flag to a refusal.

Both saved arms have 2486/2486 finite values; this audit does not cancel their result. The defect concerns the ability of the instrument to reject a future erroneous attempt. The test of the NaN/Infinity counter does not check the chain validator→writer→verdict→exit.

Acceptance must deliberately corrupt exactly one block of one arm with NaN, +Infinity and −Infinity while the second arm is intact. All fields of the saved status must consistently mark an invalid comparison and an open hypothesis; the external scientific run must end with a refusal. The positive control leaves both arms finite. Checks of these ready structures do not require training. A negative unit test of the validator itself, which expects the correct refusal, must at the same time pass as a test.

Source: [P48 a3 test](https://github.com/lubochka/llm_mvp_core/blob/54f23d501b5dec3454637573f8856dd664ca1bdf/Tests/ExperimentFixes/P4801WeightingCurriculumCeilingTests.cs). The late P49 a3 has its own finite-governed validator; its improvement does not change the code of P48.

### Recomputation of the results

| Experiment and exact comparison | Checked number | Correct meaning |
|---|---|---|
| P48 a2, weighted / equal, corrected backward | 12/16 in both; actual coincided 16/16 | The final accuracy does not distinguish the arms on this panel |
| P48 a2, probabilities and loss | Change in all 16 rows | One must not conclude that the factor has no effect at all |
| P48 a3, equal / repetition of rows | 12/16 both; gained 3, lost 3 | A separate control of repetition, not a repeat of the weighted arm |
| P49 a2, warm / cold on new material | 7/8 against 6/8 | The narrow benefit of +1 row at the stated dose holds |
| P49 a2, NEW_ONLY | 3/4 in both arms; four rows, two new input tokens | The part unfamiliar to warm shows no advantage |
| P49 a2, old TRAIN after the new training | 6/6→3/6 | The loss of the old material must stand next to the improvement |
| P50 a2, regular consumer A/B | 2/4→4/4, gained 2/lost 0 | The narrow benefit of the learned dependencies holds |
| P52 a2, text / tense address | Text 4/4→4/4; address 1/4→3/4 | The address metainformation improved, not the accuracy of the text |
| P58 a2, lesson / answer | Usable rejected 0→1; answers A=B=1/8 | The correction is acquired; the rejected factor does not distinguish the learned state |

Data and independent calculations: numerical_review/recomputation.json and the [detailed note](numerical_review/numeric_review.md). Saved sources: [P48](https://github.com/lubochka/llm_mvp_core/tree/54f23d501b5dec3454637573f8856dd664ca1bdf/experiments-v2/RP01-MICRO/P4801/results), [P49](https://github.com/lubochka/llm_mvp_core/tree/54f23d501b5dec3454637573f8856dd664ca1bdf/experiments-v2/RP01-MICRO/P4901/results/attempt-0002), [P50](https://github.com/lubochka/llm_mvp_core/tree/54f23d501b5dec3454637573f8856dd664ca1bdf/experiments-v2/RP01-MICRO/P5001/results/attempt-0002), [P52](https://github.com/lubochka/llm_mvp_core/tree/54f23d501b5dec3454637573f8856dd664ca1bdf/experiments-v2/RP01-MICRO/P5201/results/attempt-0002), [P58](https://github.com/lubochka/llm_mvp_core/tree/54f23d501b5dec3454637573f8856dd664ca1bdf/experiments-v2/RP01-MICRO/P5801/results/attempt-0002).

P48 has a ceiling of 12/16 from the actually available input and 6/16 for one constant answer. All four EXAM pairs coincide with TRAIN in input and gold. In a2 the same argmax coexists with changed probabilities: for example, the gold probability of train-f3-07 grows 0.560651720→0.954799950, while the loss of train-f2-04 worsens 0.866690814→3.145728350. The usefulness of a probability change requires its own metric and an account of regressions. In a3 gained: exam-t1, train-f1-00, train-f1-02; lost: exam-t3, train-f3-06, train-f3-08.

For P49 the corrected derivative oracle keeps the 64/64 match of actual with the historical branch: the wrong former diagnostic does not mean that the local benefit of the warm start itself is false. But the warm setup cost 600 updates, EXAM overlaps with training, and old-only 4/4 does not replace the whole old TRAIN. For P50 the restoration of 16/16 in a fresh experimental reader at Train=0 holds; the experiment's reflection readback is not declared a standard product import.

### F06. Cold score, ceiling and exposure are different quantities

The P52 metrics write 0 as the limit of the constant answer, although two gold equal He checked the file and two equal He checks the file. The best constant full answer gives 2/4. In P58 the eight gold differ: the ceiling equals 1/8, not cold 0/8. The cold fallback changes the answer between rows, therefore it is not even a constant model.

Separate cold_observed_correct and constant_answer_ceiling=max over the gold frequencies are needed, with the same comparison rule and an independent denominator. The historical receipts are kept; the recomputation is issued as a correction, and the generator is corrected. The equality of the P58 trained score and the constant ceiling does not mean that the actual answers became constant; it limits the strength of one aggregated number.

After the P58 correction, e1 had already been presented as a lesson and is read through executor-en_ru-exact-source. Its acquisition is useful. The other seven requests not yet presented give 0/7. The after panel must show the acquired correction and the remaining held-out separately. In P52, too, the exact-source route of the text should not be mixed with the improvement of the address; one row with a full stop keeps the wrong tense.

## 5. Execution and cost: what can be confirmed

### F07. The string «2/2» inside the test does not replace the runner's result

The main Fact P48/P52/P58 writes the report itself, with a preset «two tests passed» and code 0. It cannot know whether the second Fact finished. The two Fact declarations in the source confirm that the checks exist, not that they were actually executed. The received packages of these attempts have a custom stdout, status and report, but no independent TRX confirming the whole class. This is unknown coverage, not proof that the second test was skipped.

Before the external completion, only local results of the experiment are allowed. After terminal, the finaliser attaches the source/build identity, discovery, the exact FQNs, the test results, the run ID, the time and the real exit. The check of the receipts adapter on the scenarios «only main passed», «main passed, sibling failed», «both passed» is performed without training.

| Area | Price from the saved data / source | Limitation |
|---|---:|---|
| P48 a2 | 9629 updates = 9600 arms +24 identity +5 oracle | Already disclosed correctly by the original attempt |
| P48 a3, main Fact | 4801 updates = 4800 arms +1 oracle | Static count; the separate control Fact does not train |
| P49 a2, two main runs | 1440 updates | Two packages of 720 each |
| P49 a2, corrected oracle | 1224 updates | The warm setup of the diagnostic is included |
| P49, rejected old oracle | 7224 updates, reconstruction | The historical source of this revision was not received |
| P49, both runs + both oracles | 9888, reconstruction | Not an instrumented actual total and not a new allowed budget |
| P50 a2 | 54 unit lessons; the Train calls are disclosed separately | A lesson is not equal to an optimizer update |
| P52 a2 | 12 lessons main; 24 sibling; 36 class | The full class only if both Facts were executed |
| P58 a2 | 105 lessons main; 132 sibling; 237 class | The setup-probe and the controls are included; the execution of the class is not certified |

Lessons and optimizer updates must not be added up into one «training price». The next run must have a count of events by stage, including constructors, fixtures, oracle, negative controls and repetitions. A static budget helps to detect hidden work, but does not replace the actual counter.

### F08. Two red tests remain in the saved regression

The files baseline-before-fix.trx and regression-after-fix.trx from R34-FB/attempt-0001 were analysed. Before the change: 544 executed, 542 passed, 2 failed. After: 555 executed, 553 passed, 2 failed. The names of the two failures coincide. This is the absence of new failures in this saved comparison, not a full green result.

The first failure expects two text mentions of TrainAdmittedWithStepMany and gets three. This is not yet proof of a third public overload: the test requires a check of the real API/admission, not a mechanical replacement of the expected number. The second expects CANDIDATE_INVALID and gets MANIFEST_INVALID on a corrupted parent. Both statuses mean a refusal, but the required priority of the classification is not determined by this difference; the later no-write assertions were not executed because of the early failure. The correct contract must be established and the absence of a write certified separately.

Source: [saved TRX](https://github.com/lubochka/llm_mvp_core/tree/54f23d501b5dec3454637573f8856dd664ca1bdf/artifacts/fbe/R34-FB/attempt-0001), machine analysis: evidence/saved_trx_summary.json.

## 6. What is already corrected and must not be lost

**Causal attention.** The new check loads the real trained donor, compares the keys/shapes and the bits of the weights, the AdamW state at step 400, RNG/topology/config, then compares two Forward panels with the saved dense gold. The rectangular unsupported case is rejected. This is substantially stronger than one kernel test. In this audit the code was checked; the historical 1/1 and 9/9 remain the author's results, not a fresh run by the auditor. The remainder: four continuations of training in each arm A/B, eight updates in total, step 400→404 in each arm, and the resource panel. They are not performed by the existing restore Fact.

**Reference cache.** The current tests distinguish a successful restore with clearing and a later miss, a refusal before mutation with the hit kept, and an exception after the change has begun with rollback/clear and a miss. The last two lifecycle branches are already added; it must not be written again that they are absent. The main DpoReferenceScoreCacheTests has ten checks; five more comparator tests in the same file do not turn this into «15 lifecycle tests». The open questions of the regular caller and of the two-arm resource estimate remain separate.

**Compatible paraphrases, targeted correction and the correct backward.** The narrow former acceptances are kept. The new counterexamples widen the area of the contract under check and do not rewrite their history. Useful memorisation and the correction of metadata are not disqualified merely because they are not generalisation.

Sources: [causal restore](https://github.com/lubochka/llm_mvp_core/blob/54f23d501b5dec3454637573f8856dd664ca1bdf/Tests/ExperimentFixes/CausalScoreTrainedStateRestoreTests.cs), [cache tests](https://github.com/lubochka/llm_mvp_core/blob/54f23d501b5dec3454637573f8856dd664ca1bdf/Tests/DpoReferenceScoreCacheTests.cs), [handover](https://github.com/lubochka/llm_mvp_core/blob/54f23d501b5dec3454637573f8856dd664ca1bdf/docs/plans/replanning-possible-diffs/SESSION-HANDOVER-2026-11-03.md).

## 7. Late arrival: P49 attempt-0003

During the final reconciliation, core moved forward by two commits. Its new files did not change the 15 prepared cards. Ten files of P49 a3 were received separately and checked against their blob SHAs: test, validator, arms, metrics, status, negative-control, overlap, passport, report and stdout.

The new attempt already contains a finite-governed verdict and checking assertions: in the saved negative examples, a non-number in exactly one arm turns the learning validity into INVALID_NON_FINITE_STATE_OR_READOUT and the hypothesis into OPEN, although the second arm acquired the skill. This is a positive example of the required link finite→verdict. The current class has 720 updates and 96 readouts: 64 main and 32 additional negative ones; the sibling Fact checks pure helpers, without training and readouts. This is the scope of the current class, not the full cost of the history of repeats: the package mentions an earlier unsuccessful run without a full raw/cost ledger. The detailed late reconciliation is recorded separately; this package is not mixed with the dose of attempt-0002.

Two evidence problems remain: the writer again uses the published attempt-0003, and status/report are saved before the last assertions. Therefore a failed later check can leave COMPLETED/VALID files behind. They need the same common allocator and the external terminal finaliser R1/R2. The improvement of the scientific validator is not cancelled by this.

For warm, EXAM repeats the preparation/training in input and in the input/target pair in 4/4 rows. For cold the input overlap is 3/4, the pair overlap 2/4. Only e-t2 has a completely new input; e-t1 is a known input with a new target. One helper control calls the unknown pair an «unfamiliar input», although this input was already in the warm setup. Both identities must be counted separately.

The last commit corrected the wording of the comparison of the overall result and the unfounded explanation of the timing. The warm preparation is 35.415 ms, cold new training 3.238 ms, warm new training 3.58 ms in this saved run. The order/JIT was not controlled, therefore no speed-up is derived from these numbers. The local benefit of 7/8 against 6/8 on the new material holds together with the loss of the old TRAIN 6/6→3/6.

These same late commits include RmsRowReductionLearningTests, RmsRowStateFixture, the donor manifest and a change of the test project. Their new training/resource acceptance was not re-checked by this audit. The presence of a late commit does not automatically widen the main checked area.

Source: [P49 a3 at the late revision](https://github.com/lubochka/llm_mvp_core/tree/35790cae1d3b1617833dc6b3808d10b0957edb1b/experiments-v2/RP01-MICRO/P4901/results/attempt-0003), [test](https://github.com/lubochka/llm_mvp_core/blob/35790cae1d3b1617833dc6b3808d10b0957edb1b/Tests/ExperimentFixes/P4901FinitenessGovernedWarmStartTests.cs).

## 8. Performed changes of documents and further acceptance

11 additions in core and 4 in planning were prepared. Each is inserted as a separate marked block; the original bytes outside the block are kept. Changed: the contracts of execution, retention, correction, reference cache and causal resources, the cards P48/P49/P52/P58, the README and the index; in planning, three original scientific cards and the historical correspondence table. The detailed matrix: [card-strengthening.md](card-strengthening.md).

The additions name a concrete negative example, the axis under check, the expense and the closing condition. They do not change the historical raw, the existing acceptance statuses or budgets under the guise of work already done. The new product changes and native scenarios have the status UNRUN.

Further order: first the safe writer and honest finalisation; then the finite validator and the correction of the report arithmetic without training; then targeted product repairs and their limited native checks; last, the remaining continuation/resource/caller proofs. Each acceptance is tied to the final source/build and saved before moving to the next stage.

## 9. Saving during the work

| Stage | Saved content | Status at the moment of saving |
|---|---|---|
| 01 | Task, slice, initial limitations | Research started |
| 02 | Sources, first counterexamples, limits of the accepted changes | Check continues |
| 03 | Numerical defects, baselines, loss, analysis of the saved TRX | Plan of corrections being formed |
| 04 | Fifteen concrete corrections, patches, an independent numerical review | Check of the documents continues |
| Final | Combined audit, repair plan, card matrix, review and publication check | Documentary result; native acceptance separately |

The previous stages are saved in checkpoints/. The package contains the checking scripts and their results, the source manifests, the patches, the exact environment errors and a separate review. The recomputation scripts read the pinned source data; they do not run the XIIGEN model and do not replace the native tests.

