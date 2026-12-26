# 15. Preserve the former paraphrase when training for the same plan

<a id="active-revision-reader-restored-20261118"></a>
## 18 November: the reader is restored, the narrow check is passed

In [ffe65a9cd39b761358f56595b1219ba66870e2b6](https://github.com/lubochka/llm_mvp_core/commit/ffe65a9cd39b761358f56595b1219ba66870e2b6) the restoration of FindLearnedPair is published: the composition ActiveTargetRevision.MemberPairIds limits the candidates before the choice of the body; without an admitted revision the trained body is not returned. The saved addressed test is **1/1**, four one-element batches, 0 Train at the load. [The report and the primary evidence](../../../../artifacts/fbe/FIX-RET-ACTIVE-REVISION/codex-reader-repair-20261118-01/codex-repair-report.ru.md).

Root accepted the narrow delta by reading the code and the raw results; the subsequent independent REVIEW_ACCEPT from /root/review_active_revision was received **after the publication**. This is a process gap, and not a preliminary independent acceptance. The test does not distinguish the switching off of the member filter on its data and did not execute the cases of a closer old A and of an ambiguous legacy. The full card is not closed; this status does not change the requirements and the original program. The checks of card 15 were not repeated for the sake of this record.

> Note of 18 November 2026 (executor): the remaining three readings are made on one saved state, without repeating the four trainings for every assertion. A closer old target is not read if it is not in the composition of the active revision. A snapshot with several groups of targets and without an order of acceptance names the ambiguity and does not give out a proven body. The same state with the composition and without the composition is read as different bodies. A new type of revision was not introduced.

<!-- TRANSFER-PARTIAL-601A534-20261118:START -->
<a id="active-revision-partial-601a534"></a>
## The historical state of 601a534 before the restoration of the reader

The next block describes the state before ffe65a9; its instruction to restore is fulfilled by the narrow repair above. The other limitations and requirements are kept.

In [601a534](https://github.com/lubochka/llm_mvp_core/commit/601a534d528e16463bf4d31f49aeec54a1cce9aa) `ActiveTargetRevision`, the accumulation by the active target, the transfer of the revision through weights/checkpoint and the search with `allowedPairIds` are already added. There is no need to create them anew. **However, the published `FindLearnedPair` is left in the state of the temporary corruption B:** it calls the search only by mode/FlowRef and does not pass the composition of the active revision. Therefore the transfer of this card is not accepted.

This is established by reading the source and by one reconciliation of the saved fingerprints: the SHA256 of the published `PromptFlowGroundingModel.cs` = `7a9b9f9d54539708d4d65dd2e05fd4d31f4bd195436478b6f04e9f734a106a7f` matches [state-B-mutated-delivery](../../../../artifacts/fbe/FIX-RET-ACTIVE-REVISION/attempt-0001/resources/fingerprints-state-B-mutated-delivery.txt); [state-A-repaired](../../../../artifacts/fbe/FIX-RET-ACTIVE-REVISION/attempt-0001/resources/fingerprints-state-A-repaired.txt) contains a different fingerprint for this file. The other three listed source/test files match A. The saved [10/10](../../../../artifacts/fbe/FIX-RET-ACTIVE-REVISION/attempt-0001/tests/state-A-repaired.trx) refer to A and do not confirm the published B. In this package there is no result of B and no acceptance of the restored source.

**The nearest small action inside this card:** restore the restriction of `FindLearnedPair` by the composition `ActiveTargetRevision.MemberPairIds`, using the overload already added; keep the refusal when there is no admitted revision. Do not roll back the accumulation B1/B2, the checkpoint fields, max and the accepted own snapshots. Check the code of the part that was put back and its original version, then the existing addressed method `Retention_ActiveRevisionRulesTrainingAndDeliveryAfterTargetCorrection`. This is the same scenario of four one-element batches when there is no compatible ready state, with the former readings on a new loaded object; not the full class and not a new program of mutations. At the load Train remains 0. Until there is a result on the restored code the status remains "partly done, not accepted". This clarification does not rearrange the queue of other cards.
<!-- TRANSFER-PARTIAL-601A534-20261118:END -->

<!-- TRANSFER-CONSUMER-CONTRACTS-20261117:START -->
## A clarification of the already assigned B1/B2 readings · 17 November 2026

The accepted max, the copying of 8 dictionaries and the separate snapshots of 4 sets of ID are kept. In the existing small A→B1→B2 scenario the receipt is formed from the **actual body of the answer of the ordinary reader** and the active revision. A correct FlowRef, a lesson that is present or a consumed mark do not permit calling the output updated if the body still refers to A. The source of expected is the already set correction B, not the ID/flag returned by the reader. The number of lessons and readings is as before; an additional check or training is not assigned. This is a transfer of the lesson of [the classification of the actual answer 115](https://github.com/lubochka/xiigen-planning/tree/llm_plan3/llm%20mvp/design%20to%20code%20session/replanning/possibleDifs/2026-11-17-transfer-consumer-contracts/04-actual-answer-finding.ru.md) to the existing card.


**The application of the expense lesson 115 to this card.** In the assigned A→B1→B2 keep one state for all readings; do not call TrainedMachineAsync anew for each assertion and do not launch the whole old training class for the sake of the revision field. If there is no compatible snapshot, use the four one-element records already assigned below, do not add a preparation. Load is still 0 Train. A permutation/repetition, if needed by the existing contract for a concrete risk, has its own declared expense; these are not free readings. This clarification does not assign new tests/launches/an increase of the training budget.

<!-- TRANSFER-CONSUMER-CONTRACTS-20261117:END -->

<!-- AUDIT-XFER-17L-WEIGHT-OWNERSHIP:START -->
<a id="snapshot-ownership-20261117l"></a>
## The ownership of the weights and of the consumption marks: done at 77c8495; the remainder on the revision is kept

[2baf675](https://github.com/lubochka/llm_mvp_core/commit/2baf675d0bac9e3a2ee9ad26021df33d0f05cb12) transfers its own copies of all 8 nested dictionaries into ExportWeights/ImportState. The keys and the values are kept; the comparer is kept for its own Dictionary<string,float>, for another IReadOnlyDictionary the regular OrdinalIgnoreCase fallback remains. [77c8495](https://github.com/lubochka/llm_mvp_core/commit/77c8495b7c72abb7402c9a80caea567ee3cc87c1) gives out separate snapshots of TrainedPairIds and of three sets of promoted ID. These are checked changes of the source; the repeated assignment of these two repairs is withdrawn. The old ground 17L is kept in Git and in the [report](https://github.com/lubochka/xiigen-planning/blob/llm_plan3/llm%20mvp/design%20to%20code%20session/replanning/possibleDifs/2026-11-17-transfer-audit-state-consumption/01-current-delta.ru.md).

The ordinary TryGround already creates its own arrays EvidenceFeatures/Phases/Artifacts/Gates; a leak of the dictionaries through these lists is not established. A new check of this safe output is not assigned. On the historical slice of 17 November the copies and the ID alone were not sufficient for the active revision of the target. Writer/reader were later restored within [the narrow acceptance of 18 November](#active-revision-reader-restored-20261118); the full card is not closed. [The historical contract A→B1→B2](#q20-current-boundary), max and the former successful transfer are kept, a repetition of the completed repair is not assigned.

**A correction of the expense:** the new ID tests 677/733 call TrainedMachineAsync, which each time creates a machine and calls TrainOrchestrationBatchAsync. One launch of the two methods gives 2 batch calls; this is not the number of optimizer steps. The new Export/Import tests also train the source in the setup. Therefore their 0 Train is not confirmed by the source code. The product repair is kept; do not rewrite the old raw/logs.

For the remaining check take a compatible saved start or add assertions to the already assigned setup, do not create a second preparatory Train under the words "reuse of the helper". The scenario of the active revision keeps its own small budget below. There is no additional training for the sake of recounting history.
<!-- AUDIT-XFER-17L-WEIGHT-OWNERSHIP:END -->

<!-- TRANSFER-AUDIT-20261116-M3:START -->
<a id="audit-20261116-next"></a>
## The historical contract of the transfer of the active revision of the target · 16 November

**The current status at cc8acae:** the writer and the reader are already restored within [the narrow acceptance of 18 November](#active-revision-reader-restored-20261118). The instructions of this section are kept as history and criteria; they do not assign a repetition of the transfer or of the full A→B1→B2 scenario. The full card is not closed; the limitations of the distinguishing power of the saved test are stated in the current status. The next action is chosen through [executor-next](01-registry.md#executor-next).

The accepted accumulation of compatible paraphrases through `Math.Max` is kept. The remainder A→B1→B2 is corrected consistently in `Train` and `FindLearnedPair`: the features and the body must refer to the active corrected target B. The old A remains history and does not take part in the admission of the paraphrase B2 or in the choice of the body that is given out. The order of the revisions is not derived from the lexicographic PairId.

The ordinary `TrainOrchestrationBatchAsync` already cuts off the known `_trainedPairIds`. Keep this deduplication. If the direct component `Train` is changed, reconcile the behaviour of the pair and of the weights at a repeated ID; this is a prevention at the boundary that is being changed, not a new defect of the ordinary batch.

**A clarification of the ordinary consumer, 17 November.** In the same A→B1→B2 check that the ordinary reader after the publication of the accepted memory gives out the body B, and not only a correct FlowRef from the new features. The recorded active revision must govern both the writer and the actually used `FindLearnedPair`; a separate helper table without this reader does not complete the transfer. Additional training or a new matrix is not required for this. [The ground](audits/2026-11-17/ordinary-transfer-continuation/04-current-transfer-acceptance-and-repair-queue.md#repair-queue).

Use [the small scenario already set](#q20-current-boundary): a ready state after the correction plus one B2; without a ready start, the four named one-element records. Read B1 before/after, B2 after and the saved competing route. For a separate check of max the common token `validate` is needed; the additional 25/50 readings are not a mandatory input. [The code and the boundary](audits/2026-11-16/four-week-transfer-review/02-transfer-findings.md#q20) · [The minimal change](audits/2026-11-16/four-week-transfer-review/03-repair-plan.md#q20-plan).
<!-- TRANSFER-AUDIT-20261116-M3:END -->

### Q20. Which answers were preserved · reconciliation of 9–15 November

Behind the total 3/4 → 3/4 in the original A stand the acquisition of RQ2 and the loss of RQ1. In B RQ1 remained on LAB-A, the new RQ2 is mastered.

**A good example.** After the new lesson read once the former RQ1 and the new RQ2, reconcile the route and the text of the plan for each.

**A bad example.** Compare only the number of correct ones on the panel. An exchange of one correct answer for another is invisible to such a check. [History and primary sources](audits/2026-11-15/weekly-transfer-audit.md).

<a id="q20-current-boundary"></a>
## The historical boundary of Q20 · slice of 15 November

This direct entry describes the state before 601a534 and ffe65a9. The up-to-date restoration of the writer/reader and the narrow acceptance are [at the top of the card](#active-revision-reader-restored-20261118). The information below keeps the original contract and the boundaries of the tests that were found; it does not return the completed implementation or a repetition of the training to the queue.

**The accumulation of compatible paraphrases is transferred in `159368208eb`; there is no need to transfer max anew and to repeat the original A/B.** The saved `retention-m1-final-red.trx` contains 5 failures out of 9; `retention-m1.trx` is 9/9; the neighbouring checks are 57/57 before and after. All these files are dated **9 November**, these are not today's launches. [The results](../../../../artifacts/fbe/FIX-RET/attempt-0001/tests/).

On the slice of 15 November the `PromptFlowGroundingModel.cs` and `OrchestrationKnnStore.cs` that were read confirmed the remaining contract from the section of 11 November: the accumulation is checked against the whole history of FlowRef, there is no active revision of the target yet. Therefore the retention after "A → correction B1 → paraphrase B2" remains a separate remainder of FIX-RET. This is not a reason to cancel the accepted benefit for consistent lessons.

**The small acceptance of the remainder.** The order is set: `LessonB → LessonA1 → LessonA2WithChangedPlan → new B2` from [the test](../../../../Tests/ExperimentBasedPromptFlowRetentionTests.cs). For B2 use the new PairId `30-a3-corrected`, the former LAB-A, **the same corrected body and RejectedText as in LessonA2WithChangedPlan**, but the prompt `confirm audited reconciliation entry`; the other fields are the same contract Pair. Read the request B1 before and after B2 and the familiar request B2 after; both must choose the corrected plan, not the old target A. Leave the competing LessonB and its RQ3 as a guard example. In total four one-element trainings, if there is no suitable ready start. This is a check of the composition of the repair, not a repetition of the old experiment; it is not required to measure separately the quality on a large set. The preservation of the active revision is part of this same small scenario: `OrchestrationPlanMachineCheckpoint → ExportCheckpoint/SaveCheckpointAsync → LoadCheckpointAsync/ImportCheckpoint → PromptFlowGroundingModel.ImportState`. Perform the already assigned post-B2 readings of B1/B2 and of the competitor on a new loaded machine through `GeneratePlanAsync → FindLearnedPair`, without duplicating the readings and without adding Train at the load. A helper table outside this state is not sufficient. This is a clarification of the existing checkpoint/fresh-load contract below, not a new runtime finding. Do not derive an unknown revision from the sorting of PairId; the compatibility of the old start is preserved or is explicitly migrated/refuses. The full program of B3, of permutations and of 25/50 readings below is extended diagnostics by its purpose, not a mandatory input to every small transfer.

**A narrow gap of the existing test.** In `Retention_MergeTouchesOnlyInputFeatureWeights`, lines 259–299, `validate=1` and `payment=1` are checked as if these were common words of the two lessons. But `LessonA1` = `validate payment approval ledger`, and `LessonA2` = `check invoice consent journal`: the intersection is empty. On these data the sum and the maximum give the same weights. This is a gap of the check of the operation, not a proven defect of the implemented `Math.Max`.

The addressed edit when a repair of the test is assigned: keep the original retention panel; for the check of max take two compatible lessons of one LAB-A with different ID and the prompt `validate payment approval ledger` / `validate invoice consent journal`, with the same `LabABody`. After two Train the common `validate` has weight 1, and not 2; the unique `ledger` and `journal` are kept. These are two records of memory for a strict arithmetic contract, without new neural training, a selection of seed and a requirement of old logits. Do not delete the old test and do not increase the common research program for the sake of this check.

**What "answer" means.** The tests of this card call the real Train/Generate and read PlanText. A strict comparison with the saved body is lawful here: the contract is the extraction of this body from memory, and not a free generation of text. `OrchestrationPlanOrchestrator.RunAsync` wraps GeneratePlanAsync; it does not execute the actions named in the text and does not prove the training of the links of DynamicGraph. A check of such an execution should be taken from the owner of the graph, not added to the acceptance of max.

**Good:** one old and one new paraphrase are read from the same trained memory; for max there is a really common key. **Bad:** the number of features is called a proof of the correct plan, or a test without common keys is called a protection against summation. After your own small transfer go on by the [current registry](01-registry.md#executor-next); the old FIX-WC/NEXT in the archived recipe below does not choose today's work.

<!-- XIIGEN-AUDIT-FOLLOWUP-20261111-RET15:START -->
## The integrity of IDs and the atomic import of a revision: a clarification of 11 November 2026

It supplements the draft of the active revision already published on 11 November; the accepted narrow FIX-RET is kept. The source OrchestrationKnnStore.Add silently ignores a repetition of PairId, whereas PromptFlowGroundingModel.Train further builds fresh weights. Therefore the new revision contract must not be limited to the presence of MemberPairIds: an inconsistency of the new target with a pair saved earlier is possible. This is a checked boundary of the draft of the repair, without a statement about a new native failure of the ordinary batch caller.

**Before any changes** the owner checks the immutable PairId→canonical payload. An exact repetition returns an explicit idempotent result without a second dose/a new revision. A repetition of an ID with another target, prompt, mode or FlowRef is refused before the writing of weights/pairs/revision; a legal change of the target gets a new lesson ID and a new RevisionId by the rule of the card. Do not delete the dedup guard.

Import builds a separate candidate and before the publication checks the uniqueness of the ID, all the references of the members, the consistency of their FlowRef/mode/normalized target with the revision and the schema. A conflicting duplicate, a missing member, a foreign mode/target or an ambiguous legacy history leave the former state intact. A check of the reference without a check of the payload is not sufficient.

New negative controls: B reuses the ID of A; an identical duplicate; a checkpoint with two different payloads of one ID; a member with a correct ID but a wrong body/mode/FlowRef; a failure before the publication of the candidate. A repetition of an ID with a changed payload is rejected before Train; the preservation of the normal A→B1→B2 acquisition is checked by the existing separate budget and is not masked by structural Train=0 tests. [The plan](audits/2026-11-11/repair-plan.md) and the [review](audits/2026-11-11/followup/final-review.md).
<!-- XIIGEN-AUDIT-FOLLOWUP-20261111-RET15:END -->


<!-- XIIGEN-AUDIT-2026-11-11-INSERT -->
## Clarification of the contract in force — audit of 11 November 2026

The ground: `llm_mvp_core@009bf226174441fa0fbf0336e74ad2f2b7174d92`. This is an addition to the card, and not a statement about a completed repair. The accepted narrow FIX-RET and its saved results remain the historical positive ground. Below the next concrete boundary is assigned: a correction of the target, then a new paraphrase of this corrected target. A native launch was not performed in the present audit.

### What exactly remains wrong

In `PromptFlowGroundingModel.Train`:25–38 the comparison goes with **all** the former lessons of the same FlowRef. `CanAccumulateCompatibleInputFeatures`:202–243 rejects the accumulation if at least one old positive target differs. Therefore the sequence "old target A → correction B with the feature beta → compatible paraphrase of B with the feature gamma" leaves only gamma. The old A forever forbids the accumulation of the features of the new B. This is not a repeated absence of the union: the union through max is already implemented and is accepted for its compatible set.

The second side of the same state: `FindLearnedPair`:154–168 limits the search by FlowRef, but not by the active revision of the body. The preservation of the correct route does not by itself guarantee the reading of the up-to-date plan. `OrchestrationKnnStore`:48–59 chooses, at a tie, the first result by PairId; a renaming of PairId must not return an obsolete target.

### The chosen form of the repair

The owner remains the existing `PromptFlowGroundingModel` inside `OrchestrationPlanMachine`; new separate trainers, a teacher, a classifier and an exact table of ready answers are not introduced. The deterministic comparison of targets is a service check of the compatibility of the state, and not a proof of semantic understanding.

A **new** typed record `ActiveFlowTargetRevision` is proposed with the fields `FlowRef`, `RevisionId`, `ChosenFlowRef`, `ExpectedRouteMode`, `NormalizedPlanText`, `MemberPairIds`. The names denote the contract that is being designed, not an existing API. `RevisionId` is the identifier of a change of the accepted target; a match of the content is determined by the same explicit tuple and the same normalization of spaces that the current code uses. Hash/PairId are not used as an evaluation of quality.

1. At the first lesson create the active revision. When the tuple matches the active revision, unite **only** the input features of this revision through max, as in the accepted FIX-RET, and add PairId to its composition.
2. At a real correction of the target begin a new revision and fresh input features. Leave the old pairs in the history, but exclude them from the admission of the accumulation and from the choice of the executed body. Do not unite the features of A with B.
3. `FindLearnedPair` gets the already chosen FlowRef and chooses the body only among the `MemberPairIds` of its active revision. If there is no such pair, it returns the absence of a proven learned body; the calling code uses its own explicit fallback. Do not add the predicted FlowRef to the input features of the request.
4. The saving/loading of the state transfers the weights, the pairs and the active revision together. Extend the existing checkpoint contract in its owner; assign a version of the schema and a check of the referential integrity. The new DTO must not live only in the test or next to the real state.
5. For an old checkpoint it is permitted to restore the revision automatically only if FlowRef has exactly one compatible group of targets. If there are several groups and the snapshot has no reliable order of acceptance, do not guess the "last" one by PairId, by the file name or by the order of JSON: return an explicit state of ambiguity and the absence of a proven active body. If the calling code uses the existing Mode2 fallback, explicitly save the cause of the transition; its semantic safety is not proven by this addition. To continue the training an explicitly chosen up-to-date snapshot/a repeated input of the accepted target is needed; do not overwrite the old bytes.

### The checks that really distinguish the repair

The main owner of the tests is the existing `Tests/ExperimentBasedPromptFlowRetentionTests.cs`; the neighbouring checks of the body of the route from card 48 must read the same contract. The following scenarios are **proposed** ones, their execution is not claimed:

| Scenario | Mandatory observation |
|---|---|
| A → B1 → B2 with one FlowRef | After B2 the input features of B1 and B2 are available; the features of A do not return; the body corresponds to B |
| Compatible B1/B2 in the reverse order | The composition of the features is the same; not one paraphrase is lost because of the order |
| The old PairId is sorted before the new one, then the ID are renamed | The executed revision does not change from the lexicographic order of the ID |
| Save → a new object Load without Train | The revision, the positive readings and the negative control are preserved together |
| Load → the next compatible B3 | B continues, and not A anew; the dose of the training is explicitly accounted for |
| An old ambiguous checkpoint A+B without an order | There is no silent choice of the old body; the cause of the ambiguity is visible |
| The restriction by revision is switched off | Exactly the test of the up-to-date body must turn red; a match of only the number of pairs is not sufficient |

The training scenario keeps the budget already proposed: **5 one-element batches = A + the competing route C + B1 + B2 + B3**. Five states for reading: after A/C, after B1, after B2, after Save/Load without Train, after B3. On each one the same five requests set in advance: the paraphrases B1/B2/B3, the route C and the negative request; in total 25 readouts, 1 save, 1 load. The expectations of each state are fixed before the execution; the future B3 before its lesson is not counted as learned merely by the name of the request. The former 9 tests keep a separate, historically assigned expense.

The renaming of ID and the ambiguous legacy schema are checked separately with Train=0; disclose their import/load calls and readings separately, do not hide them in the 25 scientific readings. A check of the **reverse order B1/B2 through the real Train** requires a second independent attempt with the same 5 one-element batches, 25readouts, 1save/1load; together the two orders cost 10batches, 50readouts, 2save/2load. An import of a dictionary united in advance does not replace this check. The mutation runs also have their own full expense. If a new scientific set beyond the named one is needed, first assign its dose separately. Do not remove the negative checks of compatibility and no-leakage that are already in force.

### The neighbouring boundary of an empty/unconfirmed neighbour

`OrchestrationKnnStore.Jaccard`:69–78 now gives 1.0 to two empty sets. A text of punctuation alone can be a non-empty string and have empty tokens. The search itself also does not exclude a zero intersection. Empty lexical information is not a confirmation of the route. This is a separate row of the repair of the common store/caller, not a ground to lower the threshold of the current learned grounding. Before the change record the distinction: the similarity empty/empty, the absence of a neighbour, a weak neighbour and a permitted fallback. Check the ordinary Mode2 caller, empty/punctuation requests, a positive non-empty example and a negative pair of another route; do not claim native reachability only by the Jaccard formula.

**The condition of the acceptance:** the source and the checkpoint of one candidate, the build/discovery/assigned tests of the same DLL, the positive and negative readings through the ordinary consumer, a mutation of the filter of the active revision, a full accounting of the dose and the final result of the runner. The Python model of the predicate from the audit explains the defect, but does not replace this acceptance.

---


<!-- SNAPSHOT-AUDIT-2026-11-09-F37A:START -->
## Clarification of the audit: 9 November 2026

**Keep the accepted narrow area of FIX-RET:** the saved 9/9 prove the accumulation of compatible paraphrases of one target. The additional defect is [F02](audits/2026-11-09/2026-11-09-experiment-transfer-audit.md); the repair is [A03](audits/2026-11-09/repair-plan.md). It is established by the source `f37a8faa`, a native reproduction was not launched in this audit.

`Train` compares the new lesson with all the historical pairs of the same FlowRef. After A→B1 the historical A remains in `OrchestrationKnnStore` and forbids the union at the next compatible B2. Therefore the present test of the replacement of the target and the present test of the accumulation, taken separately, do not cover their composition.

**A clarification of the contract:** the active revision of the target and its compatible group are separated from the historical journal. The features and the full PlanText belong to one revision. A historical incompatible target does not give a permanent veto to the new one; an unconditional union of conflicting targets is also forbidden. The order of PairId does not count as time or as an authority to change the target. The representation of the revision/of the checkpoint schema is a proposed future implementation, not an already existing API.

**The acceptance of the open remainder:** the original setup→correction B1→compatible B2→Save/Load of a new object→compatible B3. The reference after the change of the target contains the new plan B in advance; the old `Exam()/Grade` with the former body hard-coded are not used as an oracle of the new target. Check B1/B2/B3, the competing route and the negative request, the body/order/features, without a substitution of actual into gold. The distinguishing controls: the current all-history guard and an unlawful union of the old target A.

It is proposed to limit the additional scenario to 5 one-element training batches, 5 requests on 5 states (25 readouts), 1 save/1 load; Train at the load=0, external teacher/DPO/SFT/BPE=0. The exact composition and the nested expense are checked before the launch; the former 9 tests keep their own budget. All these new checks are UNRUN. Retention after a correction should not be declared a common resolver of conflicts or a proven saving of memory.
<!-- SNAPSHOT-AUDIT-2026-11-09-F37A:END -->


<!-- EXECUTOR-CONTEXT-120:START -->
## The mandatory entry into the chosen transfer or owner section

[Contract 120](120-executor-context-and-test-repair-contract-2026-11-02.md) is mandatory: before a new audit/assignment read freshly and in full local/canonical AGENTS, CLAUDE, the 12 main skills and the additional experiment-design/test-integrity by role; restore truncations. The model is the default one without an override. This entry does not permit a run and does not change the data, budget, commands or the queue.

**Area:** this entry relates to each FIX/TEST/R/RF/C chosen below and to its own acceptance, and does not turn the whole file into one order. Do not reopen the already accepted parts; first reconcile the current source and the saved receipts of exactly the chosen owner.

**Applicable risks FLOW/STATE:** The right string Unit/FlowRef does not replace the executed result: typed refs→called nodes, learned edge→Retry/Stop, graph order→sink. The positive control uses the trained payload, the negative reveals its loss/a foreign body; the trivial baseline and exact recall are shown separately. Check the full typed learned payload and the applicable RNG/tokenizer/index/maps, the state directly after the intervention and a separate fresh-load only through the assigned API. The positive old answer is kept; an external mutation/a foreign identity must be detected. Count/hash by themselves do not prove a restoration.

**What is expected from the tests:** this card's own data/positive/negative and the named ordinary caller have priority over the examples of 120. An example of another family does not add a fixture, Train or a new API. The full set of outer/nested Train/BPE/Grammar, readouts, restore and stages stays within the existing budget. A structural guard with Train0 is not declared new training.

**The order of the self-check:** source SHA + dirty bytes → named producer/caller/learner/state/consumer → own positive/negative witnesses → full outer/nested expense → assigned ordinary/restore/E2E checks. On a failure save input/expected/actual/stack + source/assembly SHA before restore; fixture/outdated contract/regression/infrastructure separately, gold/threshold/Skip do not cure an error. An assigned transfer/QA/repair includes the build, discovery, tests and the correction of a filter, fixture or expected value according to an independent contract; a repeated permission for this is not needed. Compare the mandatory names with discovery and the results of the same build, keeping the whole assigned coverage. Hand over to the author any unavailable source data, a disputed contract or the need for a new API/scientific experiment; do not replace them with a convenient analogue. With the current task for documents only, a run is not permitted. The terminal of the same handle, a report in Russian, STOP/NEXT are immediate; future checks remain UNRUN.
<!-- EXECUTOR-CONTEXT-120:END -->
<!-- POST107-ROOT-AUDIT-2026-11-02:START -->
## Refinement after P107: 2 November 2026

**Retention is the preservation of the content of the answers of the same trained state.** The counterexample P104: any array of two wrong steps passes the check of the length. For `PromptFlow` save the full ordered plan, the input, the logical lesson identity and the state lineage before the intervention; after it compare the required actions and their order through the ordinary consumer.

**Corruption:** replace the check of the result with a repetition of the building at the same length; delete a mandatory step; rearrange dependent steps. An unchanged evaluator must name the concrete loss. The control does not get the enum of the corruption. Two independently trained units are not the before/after of one memory.

**Save/Load:** a call of the same object after Save is labelled SAME_LIVE_OBJECT_READ. For restored retention create a new object, load the concrete state and execute the former inputs without Train. All the fields that determine the plan are part of the checkpoint; the component index save does not by itself prove this. Node calls are counted by the actually accepted plans, refusals do not execute non-existent steps. An error at the report does not permit repeating the update.

Ground: [audit 123](codex-123-post107-transfer-and-experiment-audit-2026-11-02.md), [plan 124](codex-124-post107-addressed-repair-plan-2026-11-02.md), [context 41](../experimets/codex-41-post107-executor-checks-2026-11-02.md). This is a refinement of the acceptance of a future transfer; the former results and the assigned dose are kept.
<!-- POST107-ROOT-AUDIT-2026-11-02:END -->


<!-- BEGIN audit-91-applicability -->
## Addition of 28.10: the actual output and the provenance of the readings

Check the reading of exactly the memory changed by the assigned Train, with real keys and payload up to the consumer and after the restore. The lawful kNN retrieval is preserved; it is forbidden to substitute the gold/the archive oracle for the current search in the trained memory. A separate PASS of the structure or a constant counter does not prove this consumer or new updates.

For FIX-RET the original data, the doses, the model, the domain area and the oracle of the owner are kept. This is an addressed condition of a future acceptance, not evidence of an already passed check and not a new run. The source of the error and the exact repairs are in [91/92](92-positive-transfer-followup-plan-2026-10-28.md).
<!-- END audit-91-applicability -->


<!-- BEGIN audit-84-applicability -->
## Clarification of the execution by the audit P02/P08/P09

Save the row-by-row outcomes and the independent gold of the chosen domain together with the final share. The same overall accuracy can hide the loss of a former lesson and an accidental gain of another row; a change of scorer/support does not by itself prove training. For this card confirm the assigned Train and the reading of its result by a real consumer; strengthen the existing check with the saved learned state instead of duplicating an artificial test.

Applicability: FIX-RET. The ground and the addressed checks are in [plan 85](85-reporting-sampling-cache-repair-plan-2026-10-27.md) and [the common contract 03](03-test-and-execution-contract.md). This is a strengthening of the setup, not a statement about the presence of a defect in every given source and not a new run. The initial experiment/budget/admission status are preserved; a continuation of a missed stage uses the same trained state; a new independent program must contain the assigned real training. On STOP/NEXT, follow the direct instruction of the user; do not continue the former task.
<!-- END audit-84-applicability -->


<!-- BEGIN audit-87-applicability -->
## Acceptance and the state of training: the audit of 28 October

The panel must preserve the exact set of unique RowId, Kind and gold. The counterexample of P05: [T1,T2]→[T1,T1] has the same size, but hides a lost lesson. The counterexample of P11: 2/4→2/4 hides an E1 gain and an E2 loss; count the constant-answer baseline separately. 1→0 after real training remains a valid regression. A shift of the weights does not by itself qualify the result, PARTIAL and a zero assigned Train do not close the training goal.

Applicability: FIX-RET. The control of the report: the exact panel, a real training stage, a terminal completion and the performed mandatory checks are separate fields; the success of one axis does not equal the overall admission. The requirements of [plan 88](88-gradient-warmup-transfer-repair-plan-2026-10-28.md) are added to the original recipe, do not change the historical results and do not assign a repetition of the training. The checks of a saved receipt use the raw of the already performed training; a new independent program must contain the assigned Train. If a new call of the model is needed, first assign the full budget explicitly, and do not hide it in the diagnostics. This is a preventive applicability, not an established defect of every given source. STOP/NEXT and the waiting for the original process handle from the card are preserved.
<!-- END audit-87-applicability -->

**The check of the body with FlowRef kept, 27 October 2026.** To the existing assertions of the body add a distinguishing control of the scorer on copies of the outputs already obtained: delete only PlanText, replace it with a foreign plan and with an old incompatible body, leaving FlowRef/PairId/Mode as before. Each copy must fail in answer parity. The real OrchestrationPlanOrchestrator.RunAsync from §4 must return the independent literal "Validate approval, then persist the ledger.", and not only print LAB-A. After a fresh load the body and the features are taken from the saved checkpoint; BuildLessons must not "supplement" the missing fields. This is a strengthening of the existing body/restore assertions without new Generate/Train; max for consistent paraphrases is not declared a mechanism for resolving a conflicting correction.

**Clarification of the execution, 27 October 2026.** In `Retention_AfterCompatibleParaphrasePreservesOldAnswer` read RQ1/RQ2 immediately after the single new lesson; it is forbidden before this to repeat the old lesson or to load S0 over the result. Counts can remain as before when the old body is lost, therefore the oracle includes FlowRef, the full PlanText and the input features. In `Retention_ChangedPositivePlanKeepsReplacementSemantics` chosen must really differ: a repetition of the same plan does not detect the error "never replace". Use the already assigned lessons and readouts, do not add a repeated fit for the sake of assertions.

Common examples of a right and an erroneous check are in [contract 03§24](03-test-and-execution-contract.md#transfer-audit-20261027). This is an addition to the plan; new checks were not launched now.

<details>
<summary>The historical recipe of the original transfer FIX-RET: executed on 9 November; not the current queue and not a command of a repeated launch</summary>

ID: **FIX-RET**. The historical next ID is **FIX-WC**, then FIX-WK. Today's assignment is taken only from the [registry 01](01-registry.md#executor-next), a direct assignment by the user has priority.

The historical status at the time of writing: **the plan of the candidate RETENTION-M1-01**. There were no changes of production, of tests and no repeated launches when the document was originally written. Today the code and the test exist; see the current boundary above. The record of the candidate is in [required-changes.md](../required-changes.md); the link with the [end-to-end check](20-prompt-domain-e2e.md) does not mean its automatic execution.

## 1. The measured cause and the useful result

The topic is orchestration: the choice of a learned plan. The recipient is `PromptFlowGroundingModel` inside `OrchestrationPlanMachine`. This is a training of a memory with retrieval, and not LoRA/a neural DPO. The laboratory names LAB-A/LAB-B denote two different plans, not two arms of the experiment and not two subject domains.

After two common lessons both arms answered the former request RQ1 correctly. Then the third lesson gave another paraphrase of **the same** LAB-A. The control replaced the input features of LAB-A; the change kept the former features and added the new ones by the maximum for each token.

| Check | Control before→after | Change before→after |
|---|---|---|
| RQ1: the former request, the route and the full body of the plan | correct → wrong (the foreign LAB-B) | correct → correct |
| RQ2: a new paraphrase | wrong → correct | wrong → correct |
| RQ3: the competing plan | correct → correct | correct → correct |
| RQ4: a negative request | correct → correct | correct → correct |
| Total of correct ones | 3/4 → 3/4 | 3/4 → 4/4 |
| Input features of the two routes | 8 → 8 | 8 → 12 |

The aggregate 3/4→3/4 hides the loss of RQ1: therefore retention is measured by the transition of a concrete task. The common trained start of both arms has the same semantic hash `5856573d504f...`. The full answer is checked by `RouteMode`, `FlowGrounding.FlowRef`, the top-level `FLOW_REF` in the result and the body of the plan after the normalization of spaces; the identifier alone is not sufficient.

Sources: [A/raw-answers.json](https://github.com/lubochka/llm_mvp_core/blob/4f35cb71b3db482bfe7ebe611c652c78d89d5db1/experiments-v2/RP01-MICRO/N61-MODE1/results/RETENTION-M1-01/A/raw-answers.json), [B/raw-answers.json](https://github.com/lubochka/llm_mvp_core/blob/4f35cb71b3db482bfe7ebe611c652c78d89d5db1/experiments-v2/RP01-MICRO/N61-MODE1/results/RETENTION-M1-01/B/raw-answers.json), [the states of B](https://github.com/lubochka/llm_mvp_core/blob/4f35cb71b3db482bfe7ebe611c652c78d89d5db1/experiments-v2/RP01-MICRO/N61-MODE1/results/RETENTION-M1-01/B/states.json), [the manifest with the exact projection](https://github.com/lubochka/llm_mvp_core/blob/4f35cb71b3db482bfe7ebe611c652c78d89d5db1/experiments-v2/RP01-MICRO/N61-MODE1/results/RETENTION-M1-01/B/manifest.json), [the report](https://github.com/lubochka/llm_mvp_core/blob/4f35cb71b3db482bfe7ebe611c652c78d89d5db1/experiments-v2/RP01-MICRO/N61-MODE1/results/RETENTION-M1-01/report.md).

The price is the growth of the input dictionary, in this set by four tokens. The one-time latency/alloc/peak observations are contradictory and are not turned into a norm of performance. Contradicting corrections, save/load, the wrapper `GetOrchestratorAsync`, the plugin and the real execution of the flow historically **were not checked**. The success by retention remains a success by this metric and topic; the other axes and the regressions are always next to it.

## 2. Where to transfer and how to limit it

In [PromptFlowGroundingModel.cs:17–24](https://github.com/lubochka/llm_mvp_core/blob/4f35cb71b3db482bfe7ebe611c652c78d89d5db1/42.ProjectWikiDomain/PromptFlowGroundingModel.cs#L17) `Train` after `_knn.Add(pair)` unconditionally does `_weights[pair.FlowRef] = BuildWeights(pair)`. It is exactly this write that erases the previous input dictionary. The real consumer is [OrchestrationPlanMachine.GeneratePlanAsync:60–132](https://github.com/lubochka/llm_mvp_core/blob/4f35cb71b3db482bfe7ebe611c652c78d89d5db1/42.ProjectWikiDomain/OrchestrationPlanMachine.cs#L60): `TryGround → FindLearnedPair → RenderLearnedFlowPlan`.

The plan of the measured core: compute the fresh weights, for a compatible paraphrase of the same flow unite **only** `InputFeatureWeights`: for each key without regard to case `max(old,new)`; treat an absent key as an absence, not as a subtraction. All the other fields of `OrchestrationFlowGroundingWeights` remain from the fresh `BuildWeights`. Do not change KNN, confidence, query text, the deduplication of PairId, tokenizer and composer in this slice.

### A compatible paraphrase and a correction are different operations

The experiment proved the benefit for two consistent formulations of one plan. It does not permit making the union a common policy of corrections.

The transfer needs a narrow, checkable admission of the accumulation: `Mode1LearnedFlowGrounding`, the same non-empty `FlowRef`, the same `Chosen.FlowRef`, the same `ExpectedRouteMode` and the same normalized `Chosen.PlanText` of the lessons being accumulated. The source, PairId and the formulation of the prompt can differ: it was so in the experiment. The comparison of positive targets is performed **only at training** and does not pass gold into inference.

This is a proposed protective layer of the integration, and not a new measured gain. The concrete implementation: before `_knn.Add(pair)` read the existing pairs of this FlowRef from `ExportPairs()`; if their positive targets are compatible and there are old weights, apply max; otherwise perform the former replacement `BuildWeights(pair)`. The new private function `CanAccumulateCompatibleInputFeatures` is **planned, absent so far**. It is forbidden to introduce into it semantic heuristics by the words of the request. The old behaviour at a change of the body of the plan is kept; the former KNN pairs are not deleted. The correctness of resolving contradicting lessons is not claimed by this: it is a separate task that is not closed, not an additional candidate of this package.

## 3. One preparation and an exact continuation

The order of the original lessons: `00-b` (LAB-B, “validate payment receipt email”), `10-a1` (LAB-A, “validate payment approval ledger”), `20-a2` (LAB-A, “check invoice consent journal”). The only source of the full DTO and EXAM is [experiments-v2/RP01-MICRO/N61-MODE1/Program.cs:133–168](https://github.com/lubochka/llm_mvp_core/blob/4f35cb71b3db482bfe7ebe611c652c78d89d5db1/experiments-v2/RP01-MICRO/N61-MODE1/Program.cs#L133): `BuildLessons`, `BuildExam`, `Pair`. The files in `35.ExperimentsV2/Experiments/Rp01Micro/N61Mode1/RETENTION/B/` contain a learner variant, not the author's DTO.

In both LAB-A lessons `Chosen.PlanText` is literally the same: `Validate approval, then persist the ledger.`; `RejectedText` is the same: `Persist the ledger before validating approval.`. `Pair` sets for both `Mode1LearnedFlowGrounding`, `Chosen.FlowRef=FlowRef=LAB-A`, `ExpectedRouteMode=LearnedFlowGrounding`. Consequently the proposed compatibility guard **lets through exactly the measured accumulation** 10-a1→20-a2, although SourcePath/SourceBundleId/PairId differ. The normalization is only of whitespace: `string.Join(" ", text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries))`, like [the original scorer:314–315](https://github.com/lubochka/llm_mvp_core/blob/4f35cb71b3db482bfe7ebe611c652c78d89d5db1/experiments-v2/RP01-MICRO/N61-MODE1/Program.cs#L314). It is forbidden to change the case or the content of the positive in order to carry through an incompatible lesson. The measured max itself is in [B/PromptFlowGroundingModel.cs:17–39](https://github.com/lubochka/llm_mvp_core/blob/4f35cb71b3db482bfe7ebe611c652c78d89d5db1/35.ExperimentsV2/Experiments/Rp01Micro/N61Mode1/RETENTION/B/PromptFlowGroundingModel.cs#L17).

The future files: `Tests/Fixtures/ExperimentFixes/v1/RETENTION-M1-01/lessons.json`, `exam.json`, `s0.checkpoint.json`, `provenance.json`. The common S0 is the result of the first **two** native lessons. The existing `states.json` contains observations, but by itself is not declared a ready loadable checkpoint. Therefore one producer creates S0 through the real `OrchestrationPlanMachine.ExportCheckpoint/SaveCheckpointAsync`; after a fresh load it checks RQ1/RQ3/RQ4 and saves the receipt. All the continuations read this S0. If a compatible S0 of full composition is already registered by the [common contract](02-learning-state-and-fixtures.md), it is forbidden to produce it again. The new report and resources are `artifacts/fbe/FIX-RET/attempt-0001/`; the test logs are `tests/`, the costs are `resources/`.

S0 includes pairs, weights, PairIds and the version of the schema; neither EXAM nor the reference answers are added to the training. After restore the third lesson is presented exactly once. In the original experiment the budget is 3 Train/8 Generate/3 Export per arm; the future common preparation separates the two common lessons and one lesson of the continuation, does not pass off the saved counters as new updates. In this algorithm there are no optimizer/RNG: mark their absence as N/A, do not create fictitious files.

## 4. The checks of the training, the restoration and the existing tests

The new file after the introduction is approved: `Tests/ExperimentBasedPromptFlowRetentionTests.cs`.

| Planned test | Mandatory result |
|---|---|
| `Retention_AfterCompatibleParaphrasePreservesOldAnswer` | S0: RQ1 is correct, RQ2 is wrong; after the single lesson RQ1 and RQ2 are correct; RQ3/RQ4 are preserved. Check the body, not only the label |
| `Retention_InputFeaturesUseMaxWithoutChangingOtherFields` | The full 10-a1/20-a2 pass the compatibility guard; the old input keys are kept, a repeated token gets max, not the sum; the other seven fields are taken from the fresh weights |
| `Retention_ChangedPositivePlanKeepsReplacementSemantics` | An incompatible chosen does not switch on the max accumulation. This is a protection of the boundary, not a proof of a trained correction |
| `Retention_FreshLoadAndOneContinuationPreserveResult` | S0 save→new machine load→20-a2; the same item-by-item answers, counts and state; a duplicate PairId does not create a fourth lesson |
| `Retention_EmptyWeightsAblationRemovesLearnedAnswer` | Without trained weights RQ1 is not counted as a learned correct plan; `MlGenerated=true` by itself is not a PASS |
| `Retention_OrchestratorReturnsSameWholePlan` | The real `GetOrchestratorAsync → OrchestrationPlanOrchestrator.RunAsync` returns the same LAB-A and body for RQ1/RQ2; the expectations are not fed into the request |

The existing checks [Tests/OrchestrationPlanTests.cs](https://github.com/lubochka/llm_mvp_core/blob/4f35cb71b3db482bfe7ebe611c652c78d89d5db1/Tests/OrchestrationPlanTests.cs):

- `Mode1Grounding_ExportImport_Survives`, `ContinueTraining_AfterImport_AddsNewPairs`, `Checkpoint_ContainsPromptGroundingState`: strengthen with separate assertions for the already learned **body** and for the preservation of the features at the continuation. Leave the old checks of counts as structural ones, do not pass them off as quality.
- `Mode1Grounding_Ablation_EmptyWeightsDegrade`: keep the switching off of the state as a causal control.
- `PromptFlowGroundingModel_DoesNotGroundFromChosenTitleOnly`, `PromptFlowGroundingModel_DoesNotUsePredictedFlowRefAsKnnQueryFeature`, `PromptFlowGroundingModel_ConfidenceUsesInputOnlyFeatures`: keep the protection against a leak of the target. The union does not include Title/PlanText/FlowRef in the input features.
- `OrchestrationPlanMachine_TrainingAfterPassedEvaluationInvalidatesExportAccuracy`: a new lesson still cancels the former evaluation of the export; the saved accuracy is not carried over as a measurement after a new Train.

No fresh runtime failures are established here. The plan does not prescribe changing expected values before the corresponding failure is reproduced. If the new check of RQ1 is red on the old code, this is a substantive regression test from the experiment. It must not be replaced with `WeightsSize>0`, with a common `3/4` or with the presence of the marker `MlGenerated`.

The historical commands of the original acceptance from the root of the repository; the occupied attempt-0001 is not used for a new launch:

```powershell
dotnet test .\Tests\LlmFromScratch.Tests.csproj -c Release --filter "FullyQualifiedName~ExperimentBasedPromptFlowRetentionTests" --logger "trx;LogFileName=retention-m1.trx" --results-directory .\artifacts\fbe\FIX-RET\attempt-0001\tests\learning
dotnet test .\Tests\LlmFromScratch.Tests.csproj -c Release --filter "FullyQualifiedName~OrchestrationPlanTests" --logger "trx;LogFileName=retention-impact.trx" --results-directory .\artifacts\fbe\FIX-RET\attempt-0001\tests\regression
```

When the recipe was written, the filter of the new file did not exist yet; now the file is there and the results of 9 November are saved. For an assigned correction launch only the addressed up-to-date test in a new free results directory, keeping the former data. The full project suite is not required for the sake of three lessons.

## 5. The order and the behaviour of the executor

The stages: fixture/S0 → the transfer of max for compatible paraphrases → item-by-item training → native save/load/continuation → the wrapper from the [E2E plan](20-prompt-domain-e2e.md). At each stage the concrete missing check is recorded; a static viewing is not called a performed training. The deadlines/repeated runs are not extended because of a wish to get PASS.

The executor is the current default model of the session without an override; the native learner is the named memory. Skills: `intent-to-plan-SKILL.md`, `phase-planning-SKILL.md`, `plan-review-SKILL.md`, `generated-code-review-SKILL.md`, `test-integrity-SKILL.md`, `human-communication-GLOSSARY.md` in `docs/skills`. The report in Russian: RQ1 retention and RQ2 acquisition separately, then the other answers, the sizes, the cost and the limitations. If new DPO are needed, the pairs are created by an external open Chinese model; the choice and the evaluation are done by CODEX with `astra 6 ultracode`. The historical simulation does not get such provenance retroactively.

Any measured improvement of a useful metric is a success exactly by it and by the topic, even without a growth of accuracy; the regressions are not hidden. STOP/NEXT immediately stops the actions of the former card: no finishing of its report, tests, commit or cleanup. Briefly report the state already known; at NEXT go to the exact assigned ID from the [registry](01-registry.md), at STOP launch nothing more. The full roles of the skills, the Russian template of the report and the waiting are in the [common contract](03-test-and-execution-contract.md). Wait for the same live handle until exit/deadline, do not end the turn with an invented refusal, do not repeat the launch because of silence. Do not delete and do not replace the existing experiments and raw. The late completed IDENTITY-M1-01 got a separate [plan FIX-IM](48-learned-route-body-identity.md); its reader factor is not added covertly to RET.

</details>


