# Plan for correcting the transfers and the experimental contracts

Date: 9 November 2026. Ground: [audit](2026-11-09-experiment-transfer-audit.md), core `f37a8faa338a705c340579a2ad225dfd27b42cf7`, planning `b6fd49de851432389df834744a245d970ec57cf6`.

## The limit of this delivery

The repair of the setups and of the navigation is done. Below are the future code changes and their acceptance, **UNRUN**. There are no new PRIMARY, model calls, Train, DPO/SFT or external teacher calls in this session. The executor continues the existing work, keeping its original limitations; historical results are not rerun to reproduce a nice number.

The owners below denote a role and an area of responsibility, not the assignment of a specific person. Before the implementation, reconcile the current source with the stated slice: do not reproduce an already corrected defect artificially and do not apply a repeated patch. Regular refinement of tests within the assigned repair does not require separate permission; a disputed change of product policy must not be masked by a test expected value.

## A01. Make the published proofs immutable

**Priority:** P0. **Owner:** QA automation + owner of the test infrastructure. **Link:** F01. **Dependency:** before a broad native regression that can write receipts.

**Places.** `Tests/ExperimentFixes/TranslationLateCorrectionAnnotationConsistencyTests.cs`: `EvidenceDirectory`, `WriteReceipt`, the hard-coded `AttemptId`; similar writers in `TranslationBatchJsonLearningTests`, `TranslationExactTopicMemoryTests`, `TranslationRequiredWholeTermLearningTests`, `TranslationSourcePolarityLearningTests`. Search for the other writers starting from the real write (`WriteAllText`, checkpoint/save/copy), not only by the name `attempt-0001`; include `ProbeNeuralNetworkGradientTests` in the inventory.

The late handover record in `68e4b2ce3e9c7fbd1e7b86fa4c7dd96dbddc4c91` additionally names an accumulation of temporary fixtures in three versioned roots: the DPO stage durations, the exclusion of zero-weight pairs and the bounded launcher. This is a separate kind of writer hygiene, not a reason to delete published files or to add them to ignore. During the repair, find the exact writers and assign a temporary directory with clean-up or a new saved attempt; for the third root, the handover itself does not yet name the writer. The sizes/counts given there were not recomputed independently by this session.

**Change.** Introduce a single owner of the current run's directory: the output root comes from the run or is allocated once automatically in a non-public work area. Uniqueness must withstand two processes; a timestamp by itself is not enough. Known published paths are available only as input. If the path is taken: exclusive creation/refusal before the first write; not «clean the directory and repeat». The manifest links the run ID, the sources/build, the purpose, the start/end and the full list of written files. The publication of a finished attempt is a separate action after the terminal outcome.

**Controls without the model.** Two sequential writer runs; two concurrent ones; one existing directory; coinciding input and output; a wrong output inside an accepted attempt. The positive control must save a complete receipt in a new directory. The negative ones must refuse before the existing bytes change. A report error after training does not allow the training to be repeated.

**Acceptance.** Take the SHA256 of the accepted receipts before and after, and get exact equality of the set of paths and bytes. All new attempts are distinct; none is adopted only by PID/name. Check not only the JSON, but also the snapshot, TRX, logs and the intermediate copy/save. Then one assigned regression run into a new output root. Writer tests: Train=0, model calls=0. The budget of the regression itself is the existing set; do not retrain the saved experiment artifacts.

## A02. Close the two recurring baseline causes

**Priority:** P1. **Owner:** test debug + the owners of DPO admission/checkpoint. **Link:** F04. **Dependency:** A01 before running a set with writers.

**A02a — the fragile call counter.** In `TranslationDpoTrainerBridgeApiBoundaryTests` the current failure belongs to `CountOccurrences`, not to the reflection check of the public overloads. Analyse the three existing calls of `TranslationDpoTrainEvaluateRunner`: two of the main training and one of the checkpoint continuation. Record where the lease is obtained, the capability checked, the snapshot accepted and the mutation may begin. Replace «exactly two substrings» with a structural/behavioural check of these obligations. Keep the ban on a bypassing public path. A control without admission must confirm a refusal before mutation; a deliberately corrupted bypass of the admission must fail this check. The lawful continuation passes its own admission. It is not allowed to stop at replacing the constant with 3.

**A02b — a wrong or outdated classification of the damage.** `Run_RepositoryOwnedModelCheckpointUnsafeParentsFailBeforeTraining("corrupt")` changes the weights after sealing. Establish from loader/schema the independent semantics of `MANIFEST_INVALID` and `CANDIDATE_INVALID`: what exactly is corrupted and at which stage it is noticed. If the test is outdated, correct fixture/expected according to this contract; if the mapper is wrong, correct the mapper. Damaged bytes, a malformed manifest and an incompatible version need distinguishable causes, the original input/actual/stack and the absence of model/trainer/output mutation. The checks of the absence of mutations must run even with a wrong diagnostic code; one early assertion does not close the other promises.

**Acceptance.** Keep the original two failures, targeted red/green, and a before/after comparison of the named set on one base. Do not change the gold, do not add Skip and do not rename the test so that it disappears from the filter. «Did not add a regression» and «the whole set is green» are separate results. The refusal controls do not require training; additional model steps are not assigned.

## A03. Retention of paraphrases after the correct plan changes

**Priority:** P1. **Owner:** orchestration architecture + owner of `PromptFlowGroundingModel`. **Link:** F02; card 15/FIX-RET.

**First the contract.** Distinguish the historical journal of lessons from the active revision of the target for `FlowRef`. A change of the normalised body/mode/target FlowRef starts a new compatible group; a regular paraphrase of the same target adds features inside it. This is a proposal to clarify the contract, not an existing API `TargetRevisionId`. Choose its representation during implementation, including the checkpoint schema and a migration or an explicit refusal of the old incompatible schema. Do not choose the «newest» lesson by sorting PairId: the current export sorts by name, not by time.

**Change.** `Train` must check compatibility with the active group, not with all historical targets. `TryGround` and the output of the body must read the same revision as its features. Do not delete the proofs of the old training and do not mix the body of the old plan with the features of the new one. A repeat of lesson ID/restore must not switch the active target by accident.

**Deciding scenario.** Extend the existing `ChangedPositivePlan` with later compatible lessons and a checkpoint continuation. Name the old and the new revisions of the target A/B, so as not to confuse them with the competing route `LAB-B`. This is a new limited fixture of the technical acceptance of FIX-RET, not a repeat of PRIMARY N61 and not a claim of generalisation.

Five presented pairs: the former `LessonB()` and `LessonA1()`; B1 is the existing `LessonA2WithChangedPlan()`; B2 is a new PairId with the former input `validate payment approval ledger`, but already with the approved new target B; B3 after Load is a new PairId with the input `confirm audited reconciliation entry` that already exists in the continuation test, with the same target B. B2 is at the same time a paraphrase of the current target and a targeted correction of the old input; it must not be presented as a new independent EXAM. For all B pairs the exact chosen body is taken from the pre-approved `LessonA2WithChangedPlan`: `Persist the journal first, then collect the consent.` The rejected sides are also set in the fixture before the run, not generated from actual.

**Panel and an independent stage-by-stage gold.** Five requests: RQ1/RQ2/RQ3/RQ4 from the existing test and a separate request B3 `confirm audited reconciliation entry audit`. Before the run, write down the full table of the expected route/body and of the obligation of each assertion by stage. The existing `Exam()/Grade()` hard-codes `LabABody` for RQ1/RQ2; its `Correct` must not be used after the change of target without this separate table. It is forbidden to copy actual into gold or to replace the fixture of the historical nine tests.

| State | What must be confirmed by the same panel of five requests |
|---|---|
| S0: two common pairs, before the correction | RQ1 returns the old target A; the competitor and the negative request are kept. B1/B3 are not learned yet: the answers are recorded, acquisition is not claimed |
| After B1 | RQ2 returns the new B; the old unique features of A are replaced. RQ1 is not yet retrained to B, therefore keeping its old `Correct` is not required |
| After B2 | RQ1 and RQ2 return the full body of B; the features of B1 and B2 coexist; the competitor and the negative request are kept |
| Fresh-load of the same state after B2 | The same obligations and full answers without Train; the active revision and its group are restored |
| After B3 on the loaded object | RQ1, RQ2 and the separate request B3 return the full body of B; all three feature sets are retained; the competitor and the negative request are kept |

In all states after B1 the old body of A cannot count as the correct current target; the absence of the not yet learned B3 is not declared a failure of training B1/B2. A counterexample is the current all-history guard, which loses B1 at B2. Another counterexample is an unconditional union that keeps the features of the former revision right after B1 or returns the old body of A. When the former input is later explicitly retrained in B2, its features are lawful again, but they now belong to B.

**Budget of the proposed additional scenario.** Five calls of `TrainOrchestrationBatchAsync` with one pair each: the two original ones, B1, B2, B3; five assigned Mode1 presentations. Five requests × five listed states = **25 regular `GeneratePlanAsync` readouts**. There is no separate cold panel before the two common pairs here: S0 means the state before the correction, not an untrained machine. One save after B2 and one load of a new object; at Load, zero Train. Reads of the vocabulary/snapshot and internal calls are counted separately from these 25 answers; the five external Train calls are not presented as a full count of an unknown nested expense. An external teacher and DPO/SFT/BPE are not assigned for this fixture. If the actual chain requires such operations or another nested expense, first clarify the full budget of the card; do not hide it in a helper. The nine former checks keep their own assigned budget and are listed separately before the run.

**Acceptance.** The old 9/9 are not re-declared a failure. The new scenario is red on the current all-history guard and green after the repair; B1/B2/B3 are retained in the active revision, A does not return as the correct target, restore and continuation coincide in the full answer. Measure the growth of the vocabulary as the number of keys/bytes; do not declare performance improved without measurement.

## A04. Confirm which answer was actually issued

**Priority:** P1. **Owner:** translation + owner of the feedback ingress. **Link:** F03; R34-FB/card 106.

**Change of the contract.** A correction must refer to a provable fact of issuing the answer. Choose the names of the new fields/API during implementation; the required meaning: request ID, issued-answer ID, receiver/state identity, the actual answer, the checked corrected text and the provenance of the check. The source of the fact of issuing is the producer, not a string filled in anew by the checker. The check ties exactly this receipt to the lesson ID and the recipient. A hash confirms bytes only after the source of the receipt is established; a hash by itself does not prove issuing.

**Change of the code.** `TranslationCorrectionLearningAdapter.BuildLesson` replaces the conclusion «rejected == source means a substitution» with a provenance check. Keep the refusals when correction/source/rejected/verified/provenance is absent, when the recipient is unknown and when there is no substantive correction. Do not connect a global auto-retry and do not invent teacher output.

**BuildLesson controls, without Train.** (1) A real issued untranslated source + a confirmed correction: accepted. (2) The source substituted for another issued answer: refusal. (3) Another arbitrary rejected with a wrong answer ID: refusal. (4) Another party's receiver/state: refusal. (5) No issued receipt: refusal. (6) Only a negative verdict without corrected text: refusal. All negative cases have zero writes/deliveries; the positive one creates exactly the side that was actually rejected.

**Real training.** Keep the existing acceptance of the eight original lessons and the two corrections of R34-FB, its assigned 60 flow calls, 8 verifier calls, 2 save/3 load and the separate process receipts. Do not multiply it for each admission control. These two corrected rows are TRAIN/replay. The regular producer and the repeated delivery of a lesson ID get separate acceptance rows; the idempotency contract must not be replaced by deduplication by text.

## A05. Make the scientific admission distinguishing

**Priority:** P1. **Owner:** experiment design + QA measurement. **Link:** F05; P48/P49 and prevention for other numerical/training cards.

**First without training.** For the saved data, recompute the coincidences of inputs/targets, the TRAIN/EXAM overlap, the majority/constant baseline, the number of acquired and lost RowIds. The ceiling of a deterministic classifier with the same available input: the sum of the maximal target frequency in each group of inputs, divided by the size of the panel. Group by the actual input of the model, not by file names or an external project ID that the model does not see. The results of the current session are already given in JSON; do not run PRIMARY for such a recomputation.

**Numbers.** Before/after the assigned training stage, record finite/NaN/Inf for the loss, logits, gradients and the changed state, with the exact area of measurement. Do not turn NaN into zero; a missing measurement is null/NOT_MEASURED. Separate attempted/completed updates, numerical validity, reaching the target and the benefit of A against B. If the historical experiment diverged numerically, keep the failure result itself and the price of its attempts.

**Derivative.** An independent analytic/finite-difference oracle checks the chosen formula and the state before the update; both arms of the target experiment use one corrected baseline. The correction of the derivative must not be mixed with the weighting of lessons into one factor. A mutation of the old order must break the oracle, but this structural control does not replace training.

**P48.** Keep the conclusion 12/16=12/16 and 0/16 differences between A/B. A new distinguishing panel for the curriculum is a separate research proposal with data/factor/dose set in advance; it is not assigned here and is not required for the edit of the report.

**P49: a concrete machine gate.** In `P4901/attempt-0002/Program.cs`, tie the numerical check to the verdict calculator: `VALID_FOR_NAMED_UNIT` is admissible only with a finite final state of A **and** B and finite assigned loss/logits/readouts of each arm. Now `weights_all_finite` is written, but is absent from `guard` and `learningValidity`. The success of one arm does not compensate for NaN/Inf in the other. A violation of numerical fitness makes `hypothesis_status=OPEN`; a normally completed observation of divergence may keep `execution_status=COMPLETED`, without pretending to be successful training. The original statuses of the old attempts are kept as history.

For this gate the positive control is both saved finite sides and the former narrow conclusion. The negative ones: NaN only in A, only in B, Inf only in A, only in B, with unchanged successful answers of the other arm. First the pure verdict calculator is checked over the saved copies; a separate future native control ties the scanner to a really corrupted coordinate of the state/readout, without Train. A mere change of the summary text without reading the numerical state under check does not prove this second link.

Keep the benefit of +1/8 on the new material, and show separately 6/6→3/6 of the old training rows, the 4/4 overlap and the price of 600 warm-up updates. Do not present old_only as the whole retention. A new independent EXAM is a separate future experiment; describe the existing EXAM as a control of familiar mappings, without replacing RowId, raw gold and history.

**Acceptance.** On saved copies of the report, a controlled NaN, a repeat of TRAIN under the name EXAM and conflicting targets must change the classification of the corresponding conclusion. The useful observations themselves are not deleted. Recomputation/writer contract: Train=0, model calls=0. Any new scientific training requires a separate full budget.

## A06. Close the link with the product through named calls

**Priority:** P1 for the next dependent transfer; do not block independent work. **Owner:** architecture + the corresponding consumer.

| Area | What already exists | What must be in the next card |
|---|---|---|
| Q06, SFT framing | Accepted common format and test readouts | A real product writer/reader; source and hash of the donor; assigned reads without new updates; a separate stop-policy contract |
| Q11, prompt→domain E2E | Earlier decision on shared contracts in `00.Core` | No cyclic references, concrete typed contracts/catalog/caller; an explicit policy for the two static selectors before the learned path; while the question is not decided, only the dependent leg is BLOCKED |
| Q12, addressed correction | Coordinator and local admission | Regular producer, receiver/version binding, actual delivery/reading, commit/ack order and the behaviour on repeat |
| R34-FB | Adapter + explicit entry point + snapshot readback | A producer of issuing/checking/delivery; provenance A04; a policy for repeated delivery, not a conclusion from the presence of `LessonId` |
| P50 | Trained experimental memory and a separate reader | Name the native save/load/import API and the type of the restored object; the regular consumer after loading without Train; do not declare the reflection reader a product restore |

**Acceptance.** For each leg, in one table: producer→payload→learner→state→consumer→fresh-load, the real calls/bytes and the named missing links. The positive control uses the saved full payload. Another item's body under the former ID, an empty state and a substituted receiver must be detected before a wrong output. A call counter by itself is not an oracle. Do not add a static route to hide the absence of a trainable decision. Do not put the existing architectural decision to the owner again as if it were unknown.

## A07. Separate the current status from the history

**Priority:** P2; can be done by reading right away. **Owner:** planning + QA evidence. **Link:** F07.

For all 124 work IDs and 131 Q rows, make one current projection with an exact date/version. Columns: implemented mechanism, checked ordinary consumer, kind of restore, native receipt, scientific conclusion, open remainder, source of acceptance. Label the historical column «not implemented» with its date; do not hide a late acceptance in it. The «next work» navigation must rely on the last concrete setup, not on the first Q in the old heading. This delivery adds a warning and an inventory; it does not invent a new queue in place of the owner's current decision.

**Acceptance.** Unique IDs, no lost rows/duplicates, referential integrity, an explicit NOT_RECHECKED where there was no independent reading. A matching number of rows does not mean completeness of the scientific audit. Negative fixtures: `ROOT_ACCEPTED` inside a quotation/negation/narrow scope does not turn into a global PASS; RESULT_RECORDED is not equal to QA. The two repositories are linked by immutable references, not by mutual claims without a primary source. Train=0.

## A08. Correct the bindings to the sources

**Priority:** P2, reading in parallel with A07. **Owner:** code review + planning. **Link:** F08.

For the 109 old bindings, keep the original locator, find the actual place, write down repository/commit/path/blob/symbol and the checked fragment. A text search is a discovery tool; tie the result to a concrete version. If the symbol is absent or the meaning has changed, mark ABSENT/CHANGED and the dependent card, instead of substituting the nearest line. A link beyond the end of the file and a correct symbol in a wrong commit must fail the check.

**Acceptance.** A one-by-one list of the 109 with the final state and an independent sample no smaller than the former problem places. Do not declare the new SHAs «unreliable» because of the old error in composing links. In this delivery the exact blob checks cover the received files, not all historical pins. Train=0.

## Common format of handover and completion

Before each chosen repair, the executor receives: the concrete problem and its meaning for the user; the current source; its own fixtures and an independent oracle; positive and negative examples; the implementation and its limits; the full outer/nested budget; the output root; commands checked in the available environment; the criterion of the terminal outcome. Do not invent a universal `dotnet test` command for the whole branch before A01.

In the report the result and its scope come first, then the evidence. Mandatory separate statuses: `SOURCE_REVIEWED`, `SAVED_RECEIPT_REVIEWED`, `SAVED_DATA_RECOMPUTED`, `NATIVE_UNRUN`, `PRODUCT_BINDING_OPEN`. These designations are fields of this audit, not a replacement of the established vocabulary of the queues. Neither a new card number nor the presence of a test method means closure.

The plan counts as executed after the repair of the corresponding code, a positive and a distinguishing negative control, a check of the regular consumer/restore where promised, and the publication of a new immutable attempt. Until then the current delivery remains a completed **audit and repair of the descriptions**, and the code tasks remain open.
