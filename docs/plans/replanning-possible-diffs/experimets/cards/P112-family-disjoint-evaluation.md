# P112. Independent families in the exam

<!-- POSTQ011-2026-11-04:START -->
## POSTQ011 — 2026-11-04: a lawful duplicate must reach the correct policy gate

**Basis:** [the POSTQ011 audit](../../fixes-based-on-experiments/codex-158-postq011-transfer-and-experiment-audit-2026-11-04.md) and [the addressed plan](../../fixes-based-on-experiments/codex-159-postq011-addressed-repair-plan-2026-11-04.md). The source cut `45bd4e371f511e29c053f8117d61f43365abb460`. This is a refinement of the current owner and the acceptance; the queue, statuses and historical results are kept. The current native acceptance is **UNRUN**; the document audit did not launch training.

**The remainder of the former R128-03.** [CapabilityMaterialLineageGuard:142–184,308–325](https://github.com/lubochka/llm_mvp_core/blob/45bd4e371f511e29c053f8117d61f43365abb460/18.CapabilityTraining/CapabilityMaterialLineageGuard.cs#L142-L184) resolves content/family into the first SourceRowId, then compares it with the claimed ID. With two honest Train IDs of one content and one family the second one may get `LINEAGE_CONTRADICTS_CONTENT`; the order of the source rows changes the answer. In the existing [CapabilityMaterialLineageTests:154–180](https://github.com/lubochka/llm_mvp_core/blob/45bd4e371f511e29c053f8117d61f43365abb460/Tests/ExperimentFixes/CapabilityMaterialLineageTests.cs#L154-L180) s5train/s5test with an honest identical content must get exactly `FORBIDDEN_CONTENT_OVERLAP`, and an early different refusal is not an equivalent acceptance.

**The addressed delta to 146/155.** Choose the claimed ID among the independently matched trusted content/family rows. Positive: both lawful Train IDs pass in both orders of the source; negative: a foreign ID/content and ambiguous families are rejected. Do not trust one claimed ID and do not weaken the existing expected to «any refusal». Keep the separate admitted/consumed/held-out checks and the independent origin of the content hashes.

**A separate policy matrix.** [The current branches Dev/Test:198–244](https://github.com/lubochka/llm_mvp_core/blob/45bd4e371f511e29c053f8117d61f43365abb460/18.CapabilityTraining/CapabilityMaterialLineageGuard.cs#L198-L244) merge both roles and apply OR flags; the normalized overlap has a separate branch. On rows prepared in advance check 00/10/01/11 for forbid Dev/Test separately by content and family, exact and normalized content. A lawful Dev with a permitted Dev policy must not be rejected because of a Test prohibition, and vice versa; an enabled prohibition must reach its typed refusal. One corrected duplicate test does not close this matrix.

**The saved results and the limit.** The historical TEST 2/4 for A/B, two acquired and two lost answers and the change of the train balance 4R/2B → 3R/3B are kept; this is not a new recount of the raw and not a confirmation of an unchanged distribution. The runtime check of the current guard remains UNRUN. These controls belong to the existing repair of lineage, not to a new scientific experiment and not to a repeat of P112.
<!-- POSTQ011-2026-11-04:END -->

**The handed-over addition LINEAGE-LEGAL-ROW — 3 November 2026.** Before replacing the expected check two lawful Train rows of one family with an identical text and different IDs; a permutation of the trusted rows does not change their admission. The negative overlap must reach its own check, not an early refusal of rows[0]. Four combinations of independent Dev/Test flags are checked separately for family/exact/normalized. A refusal to a lawful input is a defect of the implementation of the agreed contract, not a proven leak; keep the existing strict consumed-heldout guard. Apply [48: skills, expected stage, test correction and outcome](../codex-48-post128-executor-verification-2026-11-03.md) together with this card's own passport. This is a clarification of the check in the assigned scope, not a new launch. The user's STOP/NEXT are immediate.

<a id="current-executor-task"></a>
## The current assignment after the reconciliation of P126–P128 — 3 November 2026

<!-- CODEX-POST128-CURRENT:START -->
**Owner: `P112`. State:** The new confirmed F128-01: rows[0] loses the SourceRowId with an identical text of one family. F128-02: the common heldout+OR violates the separate Dev/Test policies. These are false refusals, not a proven leak.

**Checked path:** CapabilityMaterialLineageGuard.ResolveSingleSourceRow/ValidateBeforeLearning → SelectTrainingRows → the actual admitted material.

**Positive control:** Two different Train IDs of one family with an identical Content plus an independent Test are accepted. A permutation of SourceRows does not change the identity; both IDs reach the choice of Train. The length-prefixed hashes/null-empty distinction is already implemented and is kept.

**Distinguishing negative control:** An honest Train/Test overlap reaches FORBIDDEN_CONTENT_OVERLAP; a foreign ID/a wrong content/several families remain refusals. For the policy separate family examples with different texts and the matrix 00/10/01/11 for Dev/Test; normalized obey the same content flags.

**Result, limit and expense:** Do not replace the expected of the original overlap test by a premature LINEAGE_CONTRADICTS_CONTENT. Do not weaken the separate strict protection of the consumed heldout bytes in Admit. Check the actual content/row/family/role together; do not extend the old scientific dose.

**The text for the executor — pass it in full:**

> Work by the assigned ID `P112`; keep the original passport and its pin. Read the valid AGENTS/CLAUDE and the applicable architectural, planning/plan-review, code-examination, test-integrity, QA/automation/debug, prompt-patch-authoring and human-communication skills; record what was actually read. Trace the path: CapabilityMaterialLineageGuard.ResolveSingleSourceRow/ValidateBeforeLearning → SelectTrainingRows → the actual admitted material. First prove: Two different Train IDs of one family with an identical Content plus an independent Test are accepted. A permutation of SourceRows does not change the identity; both IDs reach the choice of Train. The length-prefixed hashes/null-empty distinction is already implemented and is kept. Then with one targeted corruption: An honest Train/Test overlap reaches FORBIDDEN_CONTENT_OVERLAP; a foreign ID/a wrong content/several families remain refusals. For the policy separate family examples with different texts and the matrix 00/10/01/11 for Dev/Test; normalized obey the same content flags. A mandatory field must have a named consumer, a refusal predicate and an influence on the general result/exit. Do not replace the expected of the original overlap test by a premature LINEAGE_CONTRADICTS_CONTENT. Do not weaken the separate strict protection of the consumed heldout bytes in Admit. Check the actual content/row/family/role together; do not extend the old scientific dose. SOURCE_IMPLEMENTED and a static reconciliation do not replace the native acceptance of the final source/DLL. The build, discovery, targeted tests and a justified edit of a wrong test are part of the already assigned repair by 45/46; in the absence of a runtime keep the exact error of the environment; do not invent a PASS. Do not call a saved reanalysis a new Train/Flow. STOP/NEXT of the user has priority.

Basis: [audit 145](../../fixes-based-on-experiments/codex-145-post128-transfer-and-experiment-audit-2026-11-03.md), [addressed repair 146](../../fixes-based-on-experiments/codex-146-post128-addressed-repair-plan-2026-11-03.md#r128-03), [native contract 45](../45-learning-claim-and-native-acceptance-contract-2026-11-03.md), [QA46](../46-qa-execution-test-repair-and-fresh-results-2026-11-03.md). The historical blocks below keep their data, gold, factor, doses and commands. The new block refines the reading and the acceptance, does not launch PRIMARY and does not confirm anew all the old results.
<!-- CODEX-POST128-CURRENT:END -->

<!-- POST117-CARD -->
## The valid strengthening after P117 — The family of the actually consumed material

Slice of 3 November 2026: [audit 138](../../fixes-based-on-experiments/codex-138-post117-transfer-and-experiment-audit-2026-11-03.md), [plan 139](../../fixes-based-on-experiments/codex-139-post117-addressed-repair-plan-2026-11-03.md), [mandatory contract 44](../codex-44-post117-saved-evidence-and-finalizer-contract-2026-11-03.md). Basis: F04/F05; R117-01; the former R04. This block clarifies the current acceptance; the old setups below keep their data, factor, gold and cap.

**The checked path and the positive evidence:** Link the trusted source family with the actual bytes on all inputs tokenizer/DPO/text/KNN. The product guard e16987c already exists; the experimental MaterialLedgerVerifier and the link with finalPreferences have a separate remainder.

**Targeted corruption and the expected refusal:** At the former claimed hash/N replace a consumed row; separately put the TEST family only into the tokenizer fit. Both cases must refuse; an honest family split passes.

**The limit of the conclusion:** An unconfirmed legacy lineage = NOT_EVALUATED of this axis, not an arbitrary blanket prohibition of Train.

**Action of the executor:** do not repeat the recorded PRIMARY/alias; use the saved bytes for the repair of checker/report. For an ID not yet executed first compare the current Q row and the direct assignment. Pure controls do not require a model; any additional native/model calls must have their own explicitly assigned finite budget before the launch, without extending the old cap. Missing/unknown of a mandatory control changes the general verdict. The whole physical expense is counted, including diagnostic instances. SOURCE_IMPLEMENTED and NATIVE_UNRUN do not replace each other.
**Publication delta c257523:** the actual finalPreferences/combinedTrainingText now go through AdmittedTrainingMaterial before the mutation permit; the receipt is read by trace. The old gap of the text link is partially corrected. Remainder: KNN, positive TRAIN coverage, a durable receipt, the experimental verifier and the native integration; the newline digest and the nested TeachingVector require addressed controls PUB01/PUB02 by 139. The upstream trainer already copies the vector deeply: do not declare a proven runtime substitution.

<!-- /POST117-CARD -->

<!-- POST113-CURRENT-2026-11-02:START -->
## After P113 — the hash is recomputed from the consumed Content

R04 checks exact/normalized hashes of the actual entry.Content, then the frozen source/family/label/purpose; LessonsFor in SplitMaterializer consumes exactly the checked immutable material. The positive original ledger passes. A negative replaces the train Content by the text of the external TEST at the old hashes/family, and a second negative recomputes the hash of the foreign TEST: both must be refused before Train, because the hash and the permitted corpus are two conditions. After e16987c the product guard already exists, but the check of the provider rows does not yet link the actual finalPreferences/combinedTrainingText/KNN corpus; this is a separate remainder of [132](../../fixes-based-on-experiments/codex-132-p112-material-lineage-transfer-2026-11-02.md). Six pure tests do not prove the reaching of the learner; R04 of the experimental checker remains OPEN.

All historical hashes in this attempt are correct; an actual leak by such a substitution was not detected. Test2/4 for both, 2gains/2losses; labels4R/2B→3R/3B, therefore the change of the split policy is not described as an unchanged train composition. Accept the absence of a family leak separately from an improvement of the answers. R02 keeps the failed/unknown terminal and does not issue 0 by one file.

The basis: [the addressed plan 135](../../fixes-based-on-experiments/codex-135-post113-addressed-repair-plan-2026-11-02.md). The slice `21007e25ec3f6f6634dd8733fc8631ae267e518c`, 2 November 2026. This block clarifies the named conditions; the historical results, own data, the single factor, the training budget and the queue are kept. Spoiling a copy of a receipt does not assign new training or an additional reading of the model. The lower dated instructions apply in their original area; the new requirements do not make the old unobserved fields measured.
<!-- POST113-CURRENT-2026-11-02:END -->

<!-- POSTMERGE-HARDENING-2026-11-02:START -->
## M03/M05 — the split is confirmed by the actual training rows

The producer here is the experimental split-materializer, the consumer is Train/ExecuteAsync KnnLogicalUnit. Check the real row IDs, the family/template identity and the tokenizer corpus: A takes the first 6 rows of the interleaved pool, B the whole g1/g2/g3; the external TEST g5 does not get into the training. The size 6 or a lucky final hit does not prove a family-disjoint split. In a copy of the material ledger replace the family of one row at the former counts/claimed split: an independent reconciliation with the frozen pool must refuse without an additional Train/ExecuteAsync. DEV does not choose the material or the best result of TEST. 2 Train×6=12 presentations and 12 ExecuteAsync are kept; a cascade, early-exact and a new branch of the refusal of retrieval are not assigned by this control.

Basis and the chosen repair: [plan 127](../../fixes-based-on-experiments/codex-127-postmerge-addressed-repair-plan-2026-11-02.md). The original results and the learning doses are kept. The controls of the implementation do not add hidden Train/Read to the scientific passport; their cost and scope are given separately.
<!-- POSTMERGE-HARDENING-2026-11-02:END -->

<!-- EXECUTOR-CONTEXT-120:START -->
## Entry and self-check before a new task

[Contract 120](../../fixes-based-on-experiments/120-executor-context-and-test-repair-contract-2026-11-02.md) is mandatory: before a new audit/assignment read freshly and in full local/canonical AGENTS, CLAUDE, the 12 main skills and the additional experiment-design/test-integrity by role; restore truncations. The model is the default one without an override. This entry does not permit a run and does not change the data, budget, commands or the queue.

**The addressed boundary LEARN/METRIC:** Keep the assigned lesson/RowId and before→factor→after against the independent gold; margin/hash/update do not replace the right answer. The positive control holds the earlier correct answer, the negative one shows a lost/unacquired row; gained/lost TRAIN and EXAM separately. Distinguish the scale, the denominator, the trajectory mean, last-pre-update and the final checkpoint; unknown is not 0. The negative witness is an identical outcome at gained/lost or a substitution of the final by the average; the positive one — the same raw give the right row-by-row output. A recount of the kept raw is a separate check of the meter with Train0; it does NOT replace the mandatory updates/training cycle of this card. Do not add new unassigned auxiliary training; a source proof, a scientific launch and a formatter check have different statuses.

**The original address from the passport:** `21.AgentInfrastructure/Logical/KnnLogicalUnit.cs`; reconcile the role of this file and the actually reached native/copy path by the card's own runner. Examples 120 do not add foreign fixtures/thresholds to its set.

**The order of the self-check:** source SHA + dirty bytes → named producer/caller/learner/state/consumer → own positive/negative witnesses → full outer/nested expense → assigned ordinary/restore/E2E checks. On a failure save input/expected/actual/stack + source/assembly SHA before restore; fixture/outdated contract/regression/infrastructure separately, gold/threshold/Skip do not cure an error. An assigned transfer/QA/repair includes the build, discovery, tests and the correction of a filter, fixture or expected value according to an independent contract; a repeated permission for this is not needed. Compare the mandatory names with discovery and the results of the same build, keeping the whole assigned coverage. Hand over to the author any unavailable source data, a disputed contract or the need for a new API/scientific experiment; do not replace them with a convenient analogue. With the current task for documents only, a run is not permitted. The terminal of the same handle, a report in Russian, STOP/NEXT are immediate; future checks remain UNRUN.
<!-- EXECUTOR-CONTEXT-120:END -->


<!-- POST107-CODEX-AUDIT-2026-11-02:START -->
## The valid clarification POST107 — The independence of families is checked by the content after materialization

**Check `POST107-P112`. WRONG:** another RowId/filename declares a row independent, like the «EXAM» rows in P103 that coincided with TRAIN. **CORRECT:** `materializer → KnnLogicalUnit.Train/ExecuteAsync` keeps the real TRAIN memberships, the content/template family, a TRAIN-only tokenizer and the unchanged TEST g5. A has 4 review-first and 2 build-first lessons, B 3 and 3; this is an observed consequence of the given split, not hidden identical distributions.

**Fields and control.** For each RowId keep the source/content hash, the family key before/after the normalization, the split, the label, the hit evidence and the actual full Steps. The honest control confirms the absence of g5 and its content aliases in TRAIN/DEV. The corrupted metadata control renames the file of the same row or declares it a new family ID: an identical content must reveal the intersection despite the new names. The checker receives the rows/the schema of families, not the name of the mutation; an additional fit is not needed. It is useful to name separately the change of the classes/vocabulary and of the acquired/lost TEST rows.

**Limit and budget.** A new name, punctuation or a matching encoded input do not prove a transfer to another source family. 2 Train×6=12 presentations and 12 ExecuteAsync are kept; TEST does not choose the data or the best arm. This addition permits neither a new launch nor a topping-up of the classes after EXAM.

The basis and the common order of the check: [audit POST107](../../fixes-based-on-experiments/codex-123-post107-transfer-and-experiment-audit-2026-11-02.md) and [instruction 41](../codex-41-post107-executor-checks-2026-11-02.md). This top block refines only the named evidence and the future acceptance; the original text/results below are kept, the queue and the launch permission do not change.
<!-- POST107-CODEX-AUDIT-2026-11-02:END -->

<!-- POST102-AUDIT-2026-11-02:START -->
## The valid clarification after P102 — The separation of families and the composition of the sample

**Check `POST102-P112`. WRONG.** The new split corrected only the leakage, although the TRAIN classes/vocabulary/volume changed at the same time; an identical Count means the same panel.

**CORRECT.** Record the TEST RowId/content/gold, the family key and the exact TRAIN memberships. A family-disjoint policy changes the available examples; this is a part of the factor that must be shown, not hidden under one percentage.

**Addressed acceptance.** Check the intersection of families by the content, not by the prefix of the name. Present separately the class balance, the unknown labels and the per-row gained/lost. If sampler/objective changes at the same time, a one-factor claim is not accepted; the missing classes are not topped up by EXAM.

Apply [the single context 40](../40-effective-executor-context-2026-11-02.md) and [the addressed plan 121](../../fixes-based-on-experiments/121-post102-addressed-repair-plan-2026-11-02.md): the current roles of the skills, one working evaluator, the ordinary consumer and the reaction to a test/report failure. This limits the conclusion and strengthens the acceptance; the original factor, dose, fixed panel and order are kept. A correction of the saved evidence is not a new PRIMARY, and the presence of this block does not allow a launch. The historical instructions below apply only in their original area; at a contradiction of the budget/factor an addressed decision is required before the execution.
<!-- POST102-AUDIT-2026-11-02:END -->


<!-- POST88-AUDIT-2026-11-01:START -->
## Clarification after experiment 88 — Separate families after the encoding

**Ground and the error that must not be repeated.** P82 did not keep the query vectors, and in P83 new names turned into the former features. Family labels before the encoding do not prove a new input of the model.

**The checked requirement.** Keep the actual TRAIN/DEV/TEST vectors, the tokenizer identity and the collision groups with conflicting targets. TEST g5 is unchanged for A/B; the fit of both tokenizers only on their own TRAIN. Show the exposure difference, a constant baseline and the reached output; the raw rows allow recomputing the overlap without a new Predict.

**The limit of the conclusion and of the execution.** An equal size of 6 does not mean identical training information. The outcomes of the learned readback and of the family generalization are counted separately.

This addition has priority only in the named area. It does not increase the training budget, does not change PRIMARY/NEXT and does not assign a repeat of the completed experiment. The common accounting of all calls, the signature of the evaluated project instances and the correcting receipts: [contract 39, §11](../39-transfer-evidence-contract-2026-10-30.md#11-addition-after-p88--the-actual-budget-the-input-and-the-sensitivity). Evidence and the exact remainder: [113](../../fixes-based-on-experiments/113-post88-transfer-and-experiment-audit-2026-11-01.md), [114](../../fixes-based-on-experiments/114-post88-addressed-repair-plan-2026-11-01.md).
<!-- POST88-AUDIT-2026-11-01:END -->


<!-- AUDIT-2026-11-01:START -->
## Addition of the audit of 01.11.2026 — families are checked after the encoding and together with the balance

**Addressed check `P112-FAMILY`.** A false confirmation: different family/file IDs are recognized as independent, although the prompt vectors coincided and the shift of the class balance is hidden.

- For the actual TRAIN/DEV/TEST keep the content/family IDs and the prompt-only encoded vectors separately from the target. An alias of one text does not become a new family; list the matches of the representations between the sets explicitly; do not train the tokenizer on TEST.
- Show the A balance 4 review-first/2 build-first and B 3/3, both TEST labels and the majority baseline by the TRAIN of each arm. Compare the DEV optimism separately from the common TEST; the difference of the composition must not be attributed only to the removal of the leak.

**The limit of the conclusion.** The whole assigned split policy is measured, including its balance. Four g5 rows do not prove independent authors; the alias/denominator checks use the existing lists and outputs without a third fit.

The clarification of the acceptance does not increase the budget and does not assign a new launch. Basis: [the audit of transfers and experiments of 01.11.2026](../../fixes-based-on-experiments/107-transfer-and-experiment-audit-2026-11-01.md).
<!-- AUDIT-2026-11-01:END -->

<!-- BEGIN PRIMARY-2026-10-27:P112 -->
## The historical executed recipe P112-PRIMARY-01 — a source-family split with identical six lessons

**Current status: RESULT_RECORDED; the host and the saved report exist.** [Report of PRIMARY](../../../../../experiments-v2/RP01-MICRO/P11201/results/attempt-0001/report.md). The historical recipe of 27 October 2026 is kept below, snapshot `6e58d068db4de36b82afff49fd8a8f98eba8eb9c`; it does not assign a repeat and does not confirm the acceptance of the present repair. The current R04 is the experimental checker of the actual Content, and T112 is the separate product owner 132. An honest immutable material passes; a TEST text at the old hashes and a TEST text with recomputed hashes must be rejected. The presence of the product guard does not close R04 and does not prove that the checked rows were passed to the learner. There are no new Train/Execute; the pure guards are separate from the future integration caller control.

**The native path and one factor.** `21.AgentInfrastructure/Logical/KnnLogicalUnit.cs::Train/ExecuteAsync`; a new experimental materializer sets the split. A uses the first 6 rows of a fixed interleaved pool. B uses the whole families g1, g2, g3, also 6 rows. The common external TEST g5 does not take part in TRAIN/DEV. The native learner/config are common; each tokenizer is trained only on the actual TRAIN of its arm.

**TRAIN / EXAM / independent gold.** Each family contains a pair review-first/build-first. g1: `review code then implement change` / `implement change then review code`; g2: `inspect module before editing it` / `edit module before inspecting it`; g3: `review first and implement second` / `implement first and review second`; g4: `review shall precede implementation` / `implementation shall precede review`. The order of A: g1R, g2R, g3R, g4R, g1B, g2B, g3B, g4B; the first 6 are TRAIN, the last 2 DEV. B: TRAIN g1..g3, DEV g4. TEST4: `Before implementing code, review it`→R; `Before reviewing code, implement it`→B; `First inspect code. Next edit it`→R; `First edit code. Next inspect it`→B. R steps review, implement; B steps implement, review. The families are given simulation templates, not a statement about different real authors.

**Model, tokenizer, start and restoration.** Two fresh KnnLogicalUnit<string, typedOutput>, k1, vectorDimensions64, floor.70; native TRAIN tokenizer/config. NN/LoRA/AdamW are absent. Export each trained S0 with the row/source-template IDs.

**The finite budget and consumer.** 2 Train×6 lessons=12 presentations; 2 DEV+4 TEST per arm=12 ExecuteAsync. TEST does not choose the best variant. Keep the source-template counts/content identity, the actual outputs/hit IDs. DEV is not used for the selection of the data. The TRAIN counts are equal; the class balance may differ as a part of the split policy. Deadline: build≤600s, runtime≤1200s, total≤1800s; reaching the limit is a terminal partial, without raising the dose.

**Control, oracle and benefit.** The TEST source/template IDs are absent in TRAIN. An alias of one text under another filename keeps the same content hash/family; this is a metadata control without a third fit. Accuracy/coverage on one TEST, DEV optimism, leakage counts and expenses. Do not compare the percentages of different TEST sets. A useful measured improvement of any assigned axis is a success of this axis with the deteriorations next to it; a growth of accuracy is not obligatory. Do not count 0→0 as a confirmation of training/retention, an absence of observation as zero, or a change of the scorer as an improvement of the model.

**The historical implementation of PRIMARY (not an order for a repeat).** A new explicit group materializer; the native KnnTrain without changes; the typed consumer returns the actual learned sequence. The existing historical files: `C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P11201/Experiment.csproj`, `Program.cs`, narrow native adapters under `C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P11201/src/` and `Run-Experiment.ps1`; do not change the production source/tests. The original snapshot for this design is `6e58d068db4de36b82afff49fd8a8f98eba8eb9c`; the source hashes and the A/B patch refer to the saved attempt. The historical A, if stated, is an explicit experimental ablation on common dependencies, not a substitution of the current code by an old application.

**H / R / entry / receipt.** H=`C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P11201`; R=`C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P11201/results/attempt-0001`; entry=`C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P11201/Run-Experiment.ps1`. The runtime files and the result of PRIMARY already exist. The entry below is given only for the identification of the historical attempt; the readiness of a separate repair entry/mode is not declared by this. A new build/run of PRIMARY is forbidden without a new direct order of the user; do not overwrite the saved claim/terminal/raw.

```powershell
pwsh -NoProfile -File "C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P11201/Run-Experiment.ps1"
```

**Status of the result: RESULT_RECORDED.** The report in R already exists; the former DESIGNED referred to the design of 27 October. Recorded does not mean the acceptance of all criteria/budget. The current stage is stated in the copyable prompt below; the historical command is not a repair command. No new attempts and no automatic NEXT.
<!-- END PRIMARY-2026-10-27:P112 -->

---


<!-- BEGIN mandatory-learning-and-recovery-2026-10-21 -->
## Mandatory rules for a card and any of its prompts

**Finding the tool and waiting for its own operation is the duty of the executor.** Before issuing a command read [contract 31](../31-tool-discovery-and-wait.md) and the real skills/references indicated there; in the catalogue of the current environment find the launch and wait/resume/status, read their schema and keep the provider, handle, start time, H/R and deadline. Do not invent a Kiro API by a Codex example, do not ask the user to choose a tool or to run a command instead of the executor.

**Waiting is not equal to useless polling.** One issue of the entry; then the regular bounded wait/resume of the same session/cell/process ID until a terminal exit or the original experiment deadline. A normal wait may be repeated at silent/running. Two fast non-blocking reads without progress require switching to wait; if it is broken/the answers contradict each other, an independent reading of H/R/claim/exit and of its own PID+start. Do not enter Start-Sleep into a busy terminal. The limit of one wait ≤60 s is not the limit of the experiment; a yield/RPC timeout does not prove an exit/kill/zero spending. After the diagnostics a live process continues to be waited for. The absence of a log does not prove that there was no launch. Do not issue the entry again "synchronously for 25 minutes", do not pick results-NN, do not delete claim/partial, do not shorten TRAIN/steps to two minutes for the sake of the tool. At UNKNOWN keep the unknown spending and analyse the existing launch. Luba's STOP/NEXT take effect immediately.

**Do not end a turn on waiting and do not invent work.** ISSUED/WAITING → a regular blocking/event wait of the original handle → terminal/exit → reading of the assigned raw → report. A final "I am waiting for a notification / I will report later" before the result is forbidden; a promise of auto-notification does not prove a resumption. Do not create a background waiter/monitor/watchdog, polling loops, progress events every N steps, summary scripts, manifests or other work "while we wait"; do not launch agents or the next card. Ordinary waiting does not require filling the pause with work. Observe the provider no-poll/no-sleep. Check the real wait/continuation in the catalogue before launch; if it is absent, prove a concrete blocker, keep the handle and INCOMPLETE, without an invented API or relaunch. STOP/NEXT from Luba are immediate. The full order and the exceptions: [contract 31](../31-tool-discovery-and-wait.md).

**Without actual training the task is not done.** For each new experimental program, including diagnostic/reader/restore, an assigned real training section is mandatory: the original file/method, learner→changed state→ordinary consumer, the exact TRAIN/EXAM, before/after and a finite budget. A saved trained S0 is a start, but does not replace this section. For retention/restore the skill is checked before the intervention; for acquisition a cold start with the acquisition of behaviour is admissible. Zero updates are admissible for a separate control arm or a reader after a common Train, but not for the whole new program. Unit/BPE really train memory/rules; neural updates=0 for them does not mean an absence of native Train. Updates, loss, hash and a random correct token by themselves do not prove a skill; 0→0 is not a training result, partial tokens are not declared a whole answer. Keep the historical training-less receipt; its repeat gets a separate assigned recipe by the original and a new output, and is not counted as a completed new experiment. Do not repeat an already performed training section of this same attempt for the sake of a counter after a failure of the report; continue its saved stages. A separate unit check of a ready receipt is not a new training experiment. The full coverage of the cards and the addressed recipes: [37](../37-full-catalogue-learning-coverage.md).

**0 → 0, an absence of training or an incomplete A/B is not a completion of the experiment.** Record execution_status, learning_validity and hypothesis_status separately; at invalidity the training goal is OPEN. Keep the raw evidence and continue the allowed fix of the setup, and not only write "invalid" and report a success. Do not look for another checkpoint/model/host, do not change the seed/factor, do not increase the steps until PASS: the exact corrected recipe is assigned by the author of the card before a new attempt. Do not delete old experiments. A late saving error does not zero the updates that took place; an unknown number is null, an unexecuted arm is "not measured".

Any useful measured improvement in **a valid training comparison** is a success of its metric/domain; a growth of accuracy is not required, regressions are recorded next to it. A diagnostics of an invalid setup does not close the training goal. The default model of the executor without an override; the exact H/R/entry are below. The report is a Russian R/report.md. The current editing of documents does not allow a runtime. Luba's direct STOP/NEXT take effect immediately even while the goal is open.

The full final order of diagnostics and the criteria: [contract 30](../30-failure-recovery-and-learning-validity.md). At a conflict with the old text below, this block acts.
**The data composition limits the conclusion.** Before the launch the author sets the exact TRAIN/EXAM/CONTROL, the coverage of classes, the roles of negative examples, the families/overlaps and a concrete control of the constant answer. A one-class TRAIN and a gain on its only label do not prove the distinction of routes; updates/confidence do not replace this control. Different experiments do not establish the cause of a regression of the data composition. Measure any outcome, do not prescribe a deterioration; the executor does not change the set and the budget by itself. The full mandatory rule: [data composition and the admissible conclusion](../32-training-set-and-inference-contract.md).

**A kept training result is used without a repeated choice.** In an already allowed phase of execution suitable kept weights/a trained state have priority: restore them and continue the assigned experiment, without asking "A: use the result or B: train anew". A late error of a check, of a serialization or of a report by itself is not a ground to repeat Train. First read the actual receipts and establish whether the recovery/arms are not already performed; do not reissue the work that took place. Check only the compatibility and the training qualification necessary for the next step, using the available data; obtain the missing readings only by an explicitly limited recovery recipe, without optimizer updates and without a pretended restoration of the missing moments/RNG. If the fitness is proven, choose reuse automatically. If the necessary state is objectively absent, name the concrete technical gap; do not propose a repeated training "for purity", do not ask the user to remove a guard and do not pass off the size of a file/a drop of loss as a proof of a learned skill. The current document phase does not allow launches.

**The implementation does not cancel the contract.** "The code does not read RNG/optimizer/the check" means a deviation, not a permission to ignore it. Before the next model call correct the implementation in the already allowed scope or apply only the compatible restoration mode explicitly assigned in the card; do not invent an exception, do not ask to remove the guard and do not carry the weights-only DPO exception over to SFT continuation.

<!-- END mandatory-learning-and-recovery-2026-10-21 -->

**A mandatory refinement of the launch and the conclusions (new journal of 20.10).** First write/close the script and the inputs fully, then one sequential launch; do not launch at the same time as writing. Before build/Train check the existing result and an early protection against a repeat. A late FileMode.CreateNew after training protects the file, not the budget. With a timeout/unknown outcome observe the same process/session ID; a new copy, a deletion of partial/raw/claim or a third folder are forbidden. An existing JSON and an empty log do not prove a successful exit or a single launch. Equal first losses do not prove the identity of states; 4 steps/full-sequence/frozen head stay separate hypotheses. This rule enters each prompt below; the current documentary session does not launch runtime. [Details](../00-execution-policy-2026-10-20.md).

**Addition on the new conflicts (20.10).** This is the original family of hypotheses, not a separate runtime work order. Before the hand-over to the executor, the author of the concrete recipe assigns an observable positive training signal; identical 0→0, recorded weights or a saving do not prove mastering of the task. In an isolated experiment throw/try-catch/void and a minimal host are admissible, without remaking into product OperationResult/comments on each line. The session model by default is kept. On an ordinary completion of a successful assigned experiment, a Russian report and one short record of the candidate in [required-changes.md](../../required-changes.md) are mandatory; a separate order for registration, product tests/CI/Git or manual checksums are not needed. An immediate transition/stop has priority. Fixed-order time/CPU/process peak are observations without established causality. Details: [the valid rule](../00-execution-policy-2026-10-20.md); these restrictions are mandatory for each prompt below.

**Resolution of conflicts from the last audit (20.10).** The old ban on copies in `81-validation-program.md` does not apply: only the assigned A/B copy is used; product/tests/CI do not change. The restriction "do not change protected" in the helper's report related to its own order and does not cancel Luba's direct order to correct the cards. `NOT_RUN` means the absence of a result of this version, not a ban; a late card does not change the protocol of an already saved experiment and does not assign a repeat. Any useful measured improvement is a success by metric/domain, without the threshold 5% and the requirement of a growth of accuracy; incomparable costs are not attributed to the factor. Linked preparation, restore and reading of the learned state are admissible with an exact source→state→consumer; an unrelated scorer example does not assign an experiment. Instead of the missing 84 link: [the register of sources](../01-full-source-registry.md) and [the coverage map](../2026-10-19-small-learning-probes/06-findings-map.md); the next work is set by [the index](00-execution-index.md). The assigned data, domain, host and commands must not be replaced by an independent search for another experiment.

**Place in the catalogue:** a reference card. The order of the small launches and the exact recipes are in [the single index](00-execution-index.md); the number P is not the number of a launch.

## Immediate completion on Luba's instruction

**Mandatory for each subcase and each prompt to the executor of this card.** Luba's direct current instruction has priority over the requirements below to complete the report, the review or the whole cycle.

- **"Finish this experiment and go to the next one" means an immediate transition to the already assigned next task in the permitted phase.** It is forbidden first to finish writing the past report, register, passport or commands; to compute hashes; to check Git, the publication, skills or results; to perform one more review, a repeated launch or "the last useful check". It is forbidden to declare completion four times and continue the former work.
- If the next task is already named, do not choose another one and do not traverse the catalogue in search of a more ready one. If "next" is said or an ordinal number is named, take it from the single index `cards/00-execution-index.md`; do not look for N-KU-02 by analogy with N-KU-01 and do not ask a question about the choice. After the end of the assigned queue, report this briefly without resuming the past experiment. An assignment to edit cards or to describe an experiment does not by itself permit launching training.
- **"Stop everything" means stopping the work completely.** For one's own still running process only the necessary stopping action is admissible. Do not substitute a stop of the whole program for a transition command; do not substitute the next launch for a full stop command.
- Leave unfinished files and already written data as they are. Their presence does not permit continuing against the instruction. Do not delete raw/receipts and do not arrange a closing check; a short status is given only on already known facts, without new tools.
- The executor of an experiment does not take on the correction of cards: this is a separate assignment of the documentation session. Stopping one executor does not cancel a separate assignment of another session unless Luba stopped it too.

## How to execute this experiment: resolving conflicts of instructions

## The ready format of the report and the skills: without searching for a sample

**When the formatting is finished.** One Russian report.md by this frame is enough: up to 350 words of explanations plus a table of the actual metrics/answers and links to raw. At an ordinary completion of a useful measured experiment it is mandatory to add or refine one entry of up to 120 words in ../../required-changes.md with a link to the report; a separate assignment is not required. Do not perform the formatting after a command to immediately move on or stop. Read what was written once, fix only a factual error, a broken link or the encoding. Do not do cycles of stylistic improvement, Mermaid/SVG/render, Git research or a new check of the algorithm. Do not compute and do not reconcile a hash for the sake of the report. Leave the already existing technical receipts as they are; after an edit of the text the phrase «уточнён отчёт, данные и опыт не менялись» (the report was refined, the data and the experiment did not change) is enough. Do not delete old raw or receipts for the sake of simplifying the report. Record the state «независимый review не выполнен» (an independent review was not performed) honestly; it does not require looking for another model or keeping the formatting open. After these files the formatting task is completed; the next work is only the already assigned next experiment, without a new search for a format.

**The language is Russian. The format is ordinary Markdown.** The final file is `report.md` in the exact results directory of the chosen subcase named in this card; the original JSON/logs remain next to it. Do not look for other reports, a new register or a template. Before each new audit/task freshly and fully read the governance and the whole main/role stack of contract 120 from the entry block of this card; the old five skills are not a full list. Inside the same task the report/readback/wait do not require repeating the already performed full reading. Historical commands of the skills do not extend the current phase, model, data or budget.

Copy the following skeleton and fill it only with actual data. Write empty measurements as "not measured", a failure as "stage not completed", not as 0.

```markdown
# <ID>: <what changed in training, in simple words>
Domain: <subject topic>. Executor: <actual model and mode>.
Reviewer: <actual model or "was not performed">.
execution_status: <NOT_STARTED / PARTIAL / COMPLETED / FAILED / OUTCOME_UNKNOWN>.
learning_validity: <VALID_FOR_NAMED_UNIT / INVALID_NO_TRAINING / INVALID_ZERO_TO_ZERO / INVALID_UNQUALIFIED_BEFORE / INVALID_INCOMPLETE_COMPARISON / NOT_EVALUATED / UNKNOWN>; unit and raw before/after: <exactly>.
hypothesis_status: <OPEN / SUPPORTED_FOR_NAMED_METRIC / NOT_SUPPORTED_IN_VALID_COMPARISON>; invalid always leaves OPEN.
Sources: <passport, raw, commands>; completed updates separately from a saving error, unknown counts=null, an arm left undone is not measured.

## What was changed
<One factor, the source file/method, where the lesson writes the skill and who reads it.
A is the original code, B is a concrete edit of the experimental copy only.>
## What it was checked on
<Exact TRAIN/EXAM or a link to the saved data; the initial state; real calls/presentations.
The planned and the actual budget separately; list the extra operations.>
## What came out
| Indicator, unit and scope | A before | A after | B before | B after | Change and meaning |
|---|---:|---:|---:|---:|---|
| <accuracy/errors/state> | | | | | |
<The cost of the real training transition: A = …, B = …, B−A = ….
Time, CPU, allocated bytes, retained heap, RSS/peak are separate rows.
Model layers, levels Unit/Flow and preparation effort: values or not measured.
For a short panel give each actual answer and gold.>
## The gains and the deteriorations
<Any useful measured improvement is a success on this axis and domain;
an accuracy growth is not mandatory. All deteriorations next to it. An expectation is not a result.>
## The limit of the conclusion and the candidate of a change
<What the measurement proves and what it did not measure. Do not explain noise/JIT without a control.
The exact source method and the proposed diff for Luba's decision; the main code
is not changed automatically. No new launches for the sake of writing the report.>
```

**Good:** "For the same training transition A=12 MB, B=9 MB were allocated; the answers are identical. The gain in allocations is 3 MB. The peak of the process grew by 1 MB. One launch; the cause of the wall-time difference is not established". The numbers here are only a sample of the form, not a result.
**Terms and the limit of editing.** First a simple Russian name, then the exact ID/API in brackets; the status in words, the machine code next to it in backticks. Do not build Mermaid, a simulation of branches or a repeated computation of the algorithm for the sake of the report. Use the already recorded answers and counters. "Did not propose an extra cycle" does not mean "all the advice is correct"; "costs are not measured/noisy" does not mean "without additional costs". A push check, a traversal of the history and a restart of the model are not part of writing the report.
**Bad:** "All tests are green, training is fixed"; "accuracy did not grow, so the memory saving does not count"; "the memory became 9 MB" without stating what was measured.


**A relaxation for experimental code is Luba's direct refinement.** A small experimental host may use `throw`, `try/catch`, `void`, simple DTOs and its own log format. Do not rework the API of the copied algorithm for the sake of the product `OperationResult`, mandatory comments, the full code-slice workflow or the publication requirements. For an error it is enough to keep its text, the stage, the actual counters and a non-zero exit code; do not turn a failure into zero accuracy and do not swallow it. This relaxation refers to the shell of the experiment; it does not permit changing the data, the factor, the budget or the studied algorithm between A/B. The full product requirements apply later if Luba assigns the transfer of the result.

**Luba's direct refinement, 20.10.2026:** first check the change on an experimental copy of the same code and pass the results to the user; the transfer into the main code happens only by her separate decision. An assignment to design means an edit of the card; a direct assignment to launch means the execution of the experiment in the order below.

1. Execute the assigned subcase and subject topic by the concrete passport below. The lessons, EXAM, the initial state, one factor, the budget, the exact paths, dependencies and commands are set by the author of the card; the executor only materializes the given data and recipe. The executor is not assigned to choose another host, look for inputs, invent a correction or resolve a conflict of rules. There is no general `PENDING` and no repeated personal permission for each ID/SHA. If the available technical recipe is not filled in yet, this is `PREPARABLE`, an addressed shortcoming of the author of the card, not a ban on training and not a question for a new permission from Luba.

**After the completion of the two arms.** A continuation from a saved snapshot does not permit operations the user did not assign: additional warmup, equivalence, cosine, B→A or reviewer rerun. Record the already performed extra calls separately and do not perform the remaining unauthorized additions. Do not traverse the worktree, do not explore `.claire`/`.clone`, do not repair someone else's terminals, skills or agent memory for the sake of the hygiene of the experiment. An editorial edit of report.md does not require a new A/B or a hash computation: keep the old receipts, add one phrase "the text was refined, the data and the experiment did not change". Do not create new tables of checksums for the sake of the report. For the reviewer use the default model available in the session; another worker means an independent check, a self-check does not. Do not link the saving of results with a permission for commit/push or a transfer into the product.
2. This P card keeps the original variants, but does not assign a project, domain or launch by the template <ID>. The only source of the assignment is the concrete row of [the index](00-execution-index.md) and its executor card: the full path of the A/B copy, the host, the inputs, the Student, the commands and the output are assigned there. Do not look for and do not choose another project. If there is no such recipe yet for the requested subcase, this is documentary work of the author of the card, not an order to the executor to invent a host; in the permitted program move to the assigned «Next». The executor's model is the model of its session by default without override; do not confuse it with the trained Student.
3. A is the original implementation, B is its copy with one change. Keep the original commit, paths/methods, the hash of the copied files and the A/B diff. Common dependencies and initial states are identical; the actual learner is executed in the experimental project. Do not replace its computation with an expected answer or a manual imitation. The links below to the original are the origin of the code and the future address of the transfer, not a permission to edit production.
4. Perform identical lessons and control tasks before/after in A and B. For a section dependent on training a common saved trained state is admissible. Build only the exact host from the passport, then call its DLL by the command given there; do not load the assembly through PowerShell reflection and do not launch the common dispatcher. Do not add warmup, repeats, a check of the facade or new lessons beyond the counters of the card. For a very short measurement state the noise/limit of resolution rather than introducing 20+200 runs. An A/B difference does not permit an additional order B→A, a new diagnostic directory or a repeat by the reviewer. Keep the observed difference; without a separate control do not declare JIT, the launch order or "noise" a proven cause. Keep the operations already performed beyond the budget and list them separately; do not include them silently in the main result. Do not repair product tests, do not launch the full CI, the old Main500 or another S-slice for the sake of this experiment.
5. Record the real answers, training, time, memory, effort, model layers and levels Unit/Flow; mark the unmeasured explicitly. Any useful measured improvement is a success on the indicator and domain, without a mandatory accuracy growth; state the deteriorations next to it. Report and raw outputs: `C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/experimets/results/<дата>/<ID>/` (`<дата>` is the date). Show Luba the result and the exact candidate for the transfer. Even a successful experiment does not permit changing the main code, its tests, doing commit/push or deploying the full chain of introduction.

**Which old instructions do not apply here.** `AGENTS.md`/`CLAUDE.md`, the sections `GOLDEN RULE`, `EXECUTION_INTEGRITY_PUBLICATION_GATE` and `G-route/G-loop`, describe the product cycle; they do not turn this experiment into an introduction, a mandatory push or an endless next slice. `.kiro/skills/xiigen-code-slice/SKILL.md` sends to `.kiro/xiigen-slices/00-START.md` and someone else's active brief: do not use this transition for this card. The requirements below to change the original, to forbid an exact experimental copy or to wait for a personal admission of each version are replaced by this direct refinement of the user. Do not edit AGENTS, CLAUDE, skills and steering within the card.

**Skills and roles.** Before a new assignment read freshly and fully the main stack of [contract 120](../../fixes-based-on-experiments/120-executor-context-and-test-repair-contract-2026-11-02.md#1-a-fresh-full-reading-before-a-new-audit-or-task) and the additional skills of the role from [40](../40-effective-executor-context-2026-11-02.md); the section "The ready format of the report and the skills" sets the format, and not a shortened list of reading. The executor and the sequential independent reviewer use the default model of their current session, without a model/reasoning override and without searching for Astra. This is a direct clarification by Luba of 20.10.2026. Record the actual name of the model; if the platform does not report it — "not disclosed by the platform", without a guess. No more than one active worker, without nested agents. The model of the executor is not the trainable Student/Unit. The reviewer reads the sources, the diff and the saved raw/receipts. Independence means a separate reviewer, not another model; call a self-check just that. No repeated Train/Predict or warm-ups for the sake of the review. After compaction restore the passport, the stage and the actual counts; the summary is not a new assignment.

**The parallel session improving the cards.** By Luba's direct division of the work, another session reads the reasoning of the executor and edits only the cards: it does not change the code, data, weights or runtime and does not launch experiments. Therefore its documentation edits and a new HEAD with such edits do not create a conflict for launching a ready experiment. The executor works by the fixed passport; the documentation session does not require a stop, a repeated personal admission or a new traversal of AGENTS/skills. A real overlap is possible only with actual work on the same executable files or state; it must not be assumed from one Markdown edit.

**Keeping experiments is Luba's direct rule.** New experimental files and results may be added; old experiments, sources, results and build directories `bin/obj` must not be deleted, moved or overwritten. General cleanup instructions do not permit this. A match of the path with an already started experiment does not permit recreating it: continue its fixed version, if exactly it is assigned, keeping the results already obtained. A new edition of the card does not mean a second launch or an automatic migration of the current experiment. In the documentation session only the cards may be changed.

**A version without endless rereading.** Read the actual bytes of the chosen card, the sources and the applied skills once and record their hashes in the passport. A change of HEAD because of someone else's documents does not require a repeated traversal of all AGENTS/skills and does not change the already fixed conditions of the experiment. If the used mechanism itself or its inputs changed before the launch, compare exactly this change and fix the agreed version. Do not count the hash of old bytes as the hash of the current file. Do not roll back someone else's edits; do not overwrite results.

**A mandatory addition to each prompt of the executor in this card:** "Work on an exact experimental copy of the original mechanism in the order above. Do not change the main code and the product tests; after the measurements pass the results and the proposed transfer to Luba. Do not launch the product cycle and do not reassign models on your own".


## Original variants for the author — not an executor passport

This is a historical card of variants, **not a ready executor passport**. The requested executor and reviewer: **the model of the current session by default**, sequentially, not more than one active worker; the actual assignment is recorded at the execution. A separate personal approval of each card was cancelled by the user's instruction of 20.10.2026. Student/Unit is not equal to the executor's model: the exact name, configuration and initial state are assigned by the author of the concrete recipe for one subcase and subject profile. The executor does not choose the Student from the reference.

**The original assignment and restrictions, verbatim (originally in Russian):**

«Ok, please review the latest updates of the helpers and build experiments from them, as simple and small as possible, for each domain. The task is to speed up the checking process and to narrow the learning mechanism down to very simple small examples, so as to check that the indicators improve quite quickly. The reporting must be in human language, but must show exactly which part of the learning mechanism we change and how we will test.»

«Were the experiments not built by the formula: what was — a run over a small set, a change as the experiment, a measurement of how it became with the same set?»

«well, if so, then I do not have much choice: you must put the original prompt, the skills, the initial data, the model name and the expected result into the body of the experiment, and I will have to check you before the work starts.»

«One must not substitute the user's task - measure changes in the training process - if what is measured takes no part in the training process at all - it is not a valid experiment! It is not valid to spend tokens on it! Especially when the user forbade it!»

The user's criterion: any actually measured useful gain in the process of real training is a success on the indicator and domain; a growth of accuracy is not required. All other changes and losses next to it. A separate serving/report/cold control does not become a training experiment because of formal lessons. For a change of the training itself, both arms really learn and A0/A1/B0/B1 are recorded. For the restoration or the use of its result, a common provably trained state and a comparison of the dependent section before/after one edit are admissible; the code of this link and the way of correction are mandatory. The existing acquisition/no-update controls are not renamed into new training.

**Data and the expected result:** the concrete original rows, TRAIN/EXAM and gold are below in the chosen `Dxx — check profile` and `Pxx.n — independent comparison`. They do not automatically form one common launch. Before handing over the executor card, the author fixes in its body one Pxx.n, one Dxx, the exact lessons/exam/prompt/rubric, the native writer/update/reader, the admissible files, the budget and the expected distinguishing observations. If the data in the profile are described only by a condition, this is **NEEDS_INPUT**, not a permission for the executor to invent them during the experiment.

**Unfilled fields:** `selected_subcase`, `selected_domain_profile`, the exact initial data/state/model/config/tokenizer/reference/optimizer/RNG bytes and the applicable SHA256, the actual native caller/command, one permitted mutation, output/RunId, the final counts/cost bound and a link to the valid order of the user. For the Unit path the neural fields are explicitly N/A with a reason, not invented weights. The common source below does not fill these fields automatically. As long as the author has not assigned a subcase and a full recipe, this is a reference of variants. The author closes the listed original fields before the hand-over of the assignment; the executor records only the actual observations of the assigned execution. A concrete unavailable dependency is recorded exactly, without searching for another experiment. The phase is determined by the user's last order, not by the date of the card.

**Skills inside the body:** the following hashes and addressed requirements are reused from the checked passport 04/18; this is not a claim of a new full reading of eight files for each P card.

| Skill, SHA256 and range of the previously read text | Applied requirement |
|---|---|
| [architect-behavior-classifier-SKILL.md](C:/Projects/llm_mvp_core/docs/skills/architect-behavior-classifier-SKILL.md), `ffc5a9419be4ab42b5c1e80a3680aebbfca002ffa5f4941cdd47c7b0a6a541e3`, 281–295 | «human clarity, readable architecture» — name the real learner and the boundary of the proof |
| [planning-session-startup-SKILL.md](C:/Projects/llm_mvp_core/docs/skills/planning-session-startup-SKILL.md), `10a5232a6d8a6539ce7c27c0b4c53cc3558be03de9ac216f7d083bbd47b940ae`, 1615–1636 | «Who executes the work and what is in scope?» — the roles, the allowed files and the current phase are written before the launch |
| [plan-review-SKILL.md](C:/Projects/llm_mvp_core/docs/skills/plan-review-SKILL.md), `1cd19e54daf995b47b2f9c7babcf710d0be5101060cf10b53e2636653ceac76e`, 2115–2143 | «exact source/prompt/file lookup presented as generalization» — do not pass off a lookup or a coincidence of a training input as a new answer of the Student |
| [generated-code-review-SKILL.md](C:/Projects/llm_mvp_core/docs/skills/generated-code-review-SKILL.md), `1b32d8a121fad463cdde6532cb86baa52974b6560f8a20b545f163b65e992a52`, 762–786 | «review must first verify the work-order boundary» — a check of the source does not extend the assignment to an implementation |
| [output-readability-gate-SKILL.md](C:/Projects/llm_mvp_core/docs/skills/output-readability-gate-SKILL.md), `493e15347e7e28ad7780ad4aee088271107c64b403deb396db256846bd660a2d`, 197–218 | "What was expected and what was actually checked" — the expected and the actual fields are separate |
| [human-readable-architecture-audit-SKILL.md](C:/Projects/llm_mvp_core/docs/skills/human-readable-architecture-audit-SKILL.md), `a08e8f79995929fafa80f32c858329ffeb11a9080caa7b89b63fe50c4a5f6a7f`, 1–55 | «distinguish the learning subject (domain), the specific task and direction»: the learning subject is taken from the chosen D profile; the mechanism is stated separately |
| [human-communication-GLOSSARY.md](C:/Projects/llm_mvp_core/docs/skills/human-communication-GLOSSARY.md), `39c3e64aa78733f542be3db562c0845d8c6e47ebe11b32127baa4fd4ca49d4eb`, 5–22 | "A domain is the subject topic on which a unit is trained." — do not call an optimizer or a hash a subject domain |
| [prompt-patch-authoring-SKILL.md](C:/Projects/llm_mvp_core/docs/skills/prompt-patch-authoring-SKILL.md), `e96526474e658664d1594dd3d72a7a0fa87c006c045eeb498774bb3c2d475409`, 1–95 | «A patch targets exactly one bottleneck per cycle.» — one chosen factor; a change of the whole pipeline does not localize the cause |

**The visible order before execution:** execute only the concrete subcase of the assigned row of [the single index](00-execution-index.md), with a recipe filled in advance by the author: subject, Student, initial state, data, host, command and budget. The executor's model is its current one by default without override. The executor does not choose another subcase and does not investigate how to fill the gaps; the author closes them before the hand-over of the assignment. Do not automatically launch the historical budgets and the whole set of subcases. In the absence of a proven training link the author refines source→state→consumer and does not assign a check entirely outside training. Do not invent additional lessons for a formal admission.

**The rule of success of each task (Luba, 19.10.2026):** any actually measured useful improvement is a success in this indicator and subject topic: speed of training/answer, CPU, RAM/VRAM, effort, number of lessons/updates, size of the state, layers of the model, Unit/Flow, accuracy and other useful quantities. A growth of accuracy is not mandatory. The other changes and deteriorations are shown next to it; a success in RAM and a deterioration of accuracy are possible at the same time. A local measured effect is recognized as a local success with limits, without a mandatory series of repeated launches. A comparison needs identical work and a comparable measurer. A correction of the meter is a success of reliability; a change of a label/units does not equal a physical speed-up. This is not an admission to publication and not a claim about another unmeasured capability. The passport keeps the conditions of the experiment; the permission for an already assigned program acts without a repeated personal approval of each version. Concrete missing inputs are stated separately.

**Participation in training is a mandatory boundary of a task:** before the execution, the real trainable recipient, the writing of the lesson/the changed state and the reading of this state in the course of training are named; the initial state, the lessons and the exam are comparable, except for one chosen factor. The real training of neural weights or of the trainable memory of a Unit is measured. Sections before and after the update are also admissible if training or the use of the learned state depends on them: loading, preparing pairs, restoring, outputting a result. For each, state the file/method of the original code, the dependency chain, what is broken and how to fix it. The absence of a new update in such an experiment does not exclude it by itself; extra lessons for the sake of a tick are not needed. OUT_OF_LEARNING_SCOPE refers only to checks that are not connected at all to training and its result.

18 October 2026. **READ_ONLY_RESEARCH; a design, not executed.**

## Mechanism and common control

**Recipient of the change:** The TRAIN/DEV/TEST split for the actual owner of the chosen profile; the scorer and the final external panel are fixed. P82/P91 are particular E09/E13 implementations; this card covers the families of material and does not create one more algorithm of them.

**Mechanism:** the concrete A/B intervention is described by the independent subcases below. This field is separated from the subject topic of the training.

Both arms use one frozen corpus and independent states from the described start, one panel and one scorer. For one A/B exactly one subcase below is chosen. All other changes are forbidden by this comparison. A positive result on any axis is kept together with the tradeoffs; the numbers of the pilots of the old sources are not a quota of success.

## Independent comparisons

<a id="s-1"></a>
### P112.1 — Source-family split

**A:** the former row-level split. **B:** the whole source group (a repository/a document/an author's original text on the subject) entirely belongs to TRAIN or to DEV. The final TEST is an external group set independent in advance, identical for A/B, and does not take part in any policy. Where possible, identical TRAIN counts; if impossible, show the difference of the sample budget; do not hide it. Control: there are no shared groups; edge: a duplicated source under another filename is determined by the content identity, not by the name.

<a id="s-2"></a>
### P112.2 — Template-family split

**A:** a row-level split inside template-generated material. **B:** a split by the semantic template/law family; all paraphrases/numeric substitutions of one template together. This is a factor separate from the source groups of .1. Counting each row as a new law is forbidden. Control: certainly different causal tasks; edge: one text with two law labels requires an explicit multi-family rule before the split, for example merging the linked families into a connected component.

<a id="s-3"></a>
### P112.3 — An identical independent final TEST

**The applicability was clarified on 20.10.2026:** the former exclusion only by the sign report/serving/provenance/zero-update is cancelled. This subcase is admitted when its real link with training or with the use of the result, the exact file/method of the original code and the way of correction are stated. The author of the card establishes this information from the sources below before the hand-over of the assignment. The executor receives an already assigned training chain and a way of checking; the absence of a record is documentary work of the author, not an order to the executor to search for a solution or for a proof of inapplicability. Do not perform a check entirely outside this chain. Superfluous lessons for a formal admission are not needed.

**A comparison of graders, zero updates:** one frozen learner on the old disclosed panel and on the new independent source/template-family panel. The difference describes the difficulty/independence of the evaluation, not a training gain. For the model A/B after .1/.2 the final TEST must remain common. After viewing TEST and choosing a new lesson the old panel becomes exploratory; a new SEALED set is needed even if the file did not change.

## Direct sources

- [08-CAUSAL-DIAGNOSTICS.md:19](<C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/replanning/possibleDifs/08-CAUSAL-DIAGNOSTICS.md:19>) — 25×20/20×25 families and disclosed exams.
- [01-PRIORITIZED-DIFFERENCES.md:9](<C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/replanning/possibleDifs/01-PRIORITIZED-DIFFERENCES.md:9>) — 500 rows are not 500 laws.
- [01-PRIORITIZED-DIFFERENCES.md:46](<C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/replanning/possibleDifs/01-PRIORITIZED-DIFFERENCES.md:46>) — DIF41 family independence.

These are statements of the provided research, not a fresh code audit. All related contextual mentions are in [the register of the content](../04-source-claim-ledger.md); JSON/script are the provided fixtures/proxy, not our runs. [The original setup](../../83-check-catalog-and-prompts.md) does not replace these direct bases.

## The mandatory record M for each recipe

Each D recipe creates a separate **M(D, subcase)** before/after A and B: sec/update, tokens/s, time-to-quality or updates0/n/a + operation latency; subject accuracy and critical errors; RAM of the whole group/VRAM/index/checkpoint/parameters; **model layers total/trainable**, separately **Unit/Flow levels and executed depth** (unchanged/n/a with a reason). Count also the calls, retention/recovery, sample/manual effort per mechanism. Record the rule of benefit of a structure change in advance. Units, formulas, fictional examples and the full format: [03](../03-metrics-and-reporting.md).

<a id="d01"></a>
## D01 — check profile: C# documentation

**Topic of the training (domain):** Documentation.

**Task / language / direction:** Explanation of the behaviour of a C# method.

**Input/gold:** One C# method and its renamings belong to one family; arithmetic precedence and the null lifecycle are different laws.

**Applicable subcases:** P112.1; P112.2; P112.3.

**This mechanism:** The material of this profile gets a source/family ID checkable in advance. A change of the split does not change the owner/learning algorithm; if the actual corpus/owner is missing, the training comparison is CONDITIONAL, and the grouping schema remains a project.

**M(D01):** correctly explained branches/applicable branches, full explanations, invented exceptions; overlap by source/template, real unique families, TRAIN size and preparation effort; the mechanical observable is the state/vector/gradient chosen above and the own output. Control/edge: renaming the method without a change of behaviour is a negative control; the needed distinguishing inputs are listed in advance; an identical number of the result does not replace the correct reason.

<a id="d02"></a>
## D02 — check profile: C# structure and classification

**Topic of the training (domain):** Programming language.

**Task / language / direction:** C#: recognition of structure, roles and responsibilities.

**Input/gold:** All AST nodes of one file/of a related generator are grouped; TEST is from another source family.

**Applicable subcases:** P112.1; P112.2; P112.3.

**This mechanism:** The material of this profile gets a source/family ID checkable in advance. A change of the split does not change the owner/learning algorithm; if the actual corpus/owner is missing, the training comparison is CONDITIONAL, and the grouping schema remains a project.

**M(D02):** correct family/arity/obligations, precision/recall by structure, critical omissions; overlap by source/template, real unique families, TRAIN size and preparation effort; the mechanical observable is the state/vector/gradient chosen above and the recipient's own output. Control/edge: block-body and expression-body, an empty body, identical names in the opposite order; do not present a single-label success as the fulfilment of all responsibilities.

<a id="d03"></a>
## D03 — check profile: SQL

**Topic of the training (domain):** Programming language.

**Task / language / direction:** SQL: the meaning of the query, NULL and the composition of the result.

**Input/gold:** The substitutions of table/column names of one LEFT JOIN template are one family.

**Applicable subcases:** P112.1; P112.2; P112.3.

**This mechanism:** The material of this profile gets a source/family ID checkable in advance. A change of the split does not change the owner/learning algorithm; if the actual corpus/owner is missing, the training comparison is CONDITIONAL, and the grouping schema remains a project.

**M(D03):** the correct set of rows with multiplicity, preserved NULL/join conditions, critical losses of rows; overlap by source/template, real unique families, TRAIN size and preparation effort; the mechanical observable is the state/vector/gradient chosen above and the recipient's own output. Control/edge: a customer without an order, nullable paid, duplicate orders; the SQL dialect is fixed. A permutation of aliases without a change of meaning is a negative control.

<a id="d04"></a>
## D04 — check profile: EN→RU

**Topic of the training (domain):** Translation.

**Task / language / direction:** EN→RU.

**Input/gold:** The substitutions of a name/an object in one negation template are one family.

**Applicable subcases:** P112.1; P112.2; P112.3.

**This mechanism:** The material of this profile gets a source/family ID checkable in advance. A change of the split does not change the owner/learning algorithm; if the actual corpus/owner is missing, the training comparison is CONDITIONAL, and the grouping schema remains a project.

**M(D04):** preserved roles, negation, modality and entities; critical distortions; overlap by source/template, real unique families, TRAIN size and preparation effort; the mechanical observable is the state/vector/gradient chosen above and the recipient's own output. Control/edge: `may not` requires a given context; names with punctuation and an unknown name do not permit losing the negation.

<a id="d05"></a>
## D05 — check profile: RU→EN

**Topic of the training (domain):** Translation.

**Task / language / direction:** RU→EN.

**Input/gold:** Russian paraphrases of one transfer-of-possession law are merged.

**Applicable subcases:** P112.1; P112.2; P112.3.

**This mechanism:** The material of this profile gets a source/family ID checkable in advance. A change of the split does not change the owner/learning algorithm; if the actual corpus/owner is missing, the training comparison is CONDITIONAL, and the grouping schema remains a project.

**M(D05):** polarity, tense, roles, numbers; false acceptance and independent translation; overlap by source/template, real unique families, TRAIN size and preparation effort; the mechanical observable is the state/vector/gradient chosen above and the recipient's own output. Control/edge: «не обязан открывать» (is not obliged to open) versus «обязан не открывать» (is obliged not to open); number 12 against 21. A permutation of whitespace is a control without a new law.

<a id="d06"></a>
## D06 — check profile: POS, morphology and relations

**Topic of the training (domain):** Natural language: grammar and morphology; the concrete language sets the material of the chosen source.

**Task / language / direction:** Tagging of parts of speech, morphological features and relations; the language is fixed for the concrete material.

**Input/gold:** One ambiguous lemma and its context variants are a family; a new lemma is assessed separately.

**Applicable subcases:** P112.1; P112.2; P112.3.

**This mechanism:** The material of this profile gets a source/family ID checkable in advance. A change of the split does not change the owner/learning algorithm; if the actual corpus/owner is missing, the training comparison is CONDITIONAL, and the grouping schema remains a project.

**M(D06):** POS/morph features exact tuple, relation direction, false family merges, abstention on ambiguity; overlap by source/template, real unique families, TRAIN size and preparation effort; the mechanical observable is the state/vector/gradient chosen above and the recipient's own output. Control/edge: an unknown form, one family with different roles, the context is absent; the language subpanels are not merged into one percentage.

<a id="d07"></a>
## D07 — check profile: Choice of intent and route

**Topic of the training (domain):** Orchestration.

**Task / language / direction:** The choice of the intent and the route of processing a request.

**Input/gold:** A deploy-intent template with a replaced service is a family; a new intent composition separately.

**Applicable subcases:** P112.1; P112.2; P112.3.

**This mechanism:** The material of this profile gets a source/family ID checkable in advance. A change of the split does not change the owner/learning algorithm; if the actual corpus/owner is missing, the training comparison is CONDITIONAL, and the grouping schema remains a project.

**M(D07):** the correct route/all requests, multi-label obligations, false routing, a correct refusal; overlap by source/template, real unique families, TRAIN size and preparation effort; the mechanical observable is the state/vector/gradient chosen above and the recipient's own output. Control/edge: An empty request, a mixed code+translation task, a rare intent without train support; a permutation of irrelevant punctuation is a control.

<a id="d08"></a>
## D08 — check profile: The sequence of actions Unit/Flow

**Topic of the training (domain):** Orchestration.

**Task / language / direction:** The order of actions and the analysis of the result of the flow Unit/Flow.

**Input/gold:** Permuted IDs of one Flow topology are a family; a new causal motif separately.

**Applicable subcases:** P112.1; P112.2; P112.3.

**This mechanism:** The material of this profile gets a source/family ID checkable in advance. A change of the split does not change the owner/learning algorithm; if the actual corpus/owner is missing, the training comparison is CONDITIONAL, and the grouping schema remains a project.

**M(D08):** lawful completions of the goal, missing/superfluous effects, errors of the chosen branch, trace-to-result correspondence; overlap by source/template, real unique families, TRAIN size and preparation effort; the mechanical observable is the state/vector/gradient chosen above and the recipient's own output. Control/edge: cancellation before/after completion, diamond dependency, empty output, two valid alternatives; a faulty dependency is not counted as an accelerated successful Flow.

<a id="d09"></a>
## D09 — check profile: Answers from sources

**Topic of the training (domain):** The subject topic of the source documents is not established; in the conditional example, facts about the status of the project Cedar.

**Task / language / direction:** An answer from the sources with a date and confirmation; GraphRAG is a possible mechanism, not a topic.

**Input/gold:** Copies and editions of one Cedar source document are a related source family; a new source separately.

**Applicable subcases:** P112.1; P112.2; P112.3.

**This mechanism:** The material of this profile gets a source/family ID checkable in advance. A change of the split does not change the owner/learning algorithm; if the actual corpus/owner is missing, the training comparison is CONDITIONAL, and the grouping schema remains a project.

**M(D09):** claims supported by the source/all claims, the current version of the fact, critical unsupported claims, retrieval recall; overlap by source/template, real unique families, TRAIN size and preparation effort; the mechanical observable is the state/vector/gradient chosen above and the recipient's own output. Control/edge: no seeds, stale seeds, two conflicting dated documents, a short useful item after a too long one; the absence of knowledge admits a refusal.

<a id="d10"></a>
## D10 — check profile: TypeScript/Angular, conditional

**Topic of the training (domain):** Programming language.

**Task / language / direction:** TypeScript/Angular: semantics of the operators and the life cycle, a conditional profile.

**Input/gold:** An Angular component template with renamed fields is one family.

**Applicable subcases:** P112.1; P112.2; P112.3.

**This mechanism:** The material of this profile gets a source/family ID checkable in advance. A change of the split does not change the owner/learning algorithm; if the actual corpus/owner is missing, the training comparison is CONDITIONAL, and the grouping schema remains a project.

**M(D10):** contract cases 0/empty/null, correctness of lifecycle and DOM effects, critical errors; overlap by source/template, real unique families, TRAIN size and preparation effort; the mechanical observable is the state/vector/gradient chosen above and the recipient's own output. Control/edge: null/undefined, late emission after destroy, identical identifier names in different scopes; the types and the framework version are fixed.

<a id="d11a"></a>
## D11a — check profile: HE→EN, conditional

**Topic of the training (domain):** Translation.

**Task / language / direction:** HE→EN, a conditional profile.

**Input/gold:** The Hebrew variants of one role/negation template are grouped.

**Applicable subcases:** P112.1; P112.2; P112.3.

**This mechanism:** The material of this profile gets a source/family ID checkable in advance. A change of the split does not change the owner/learning algorithm; if the actual corpus/owner is missing, the training comparison is CONDITIONAL, and the grouping schema remains a project.

**M(D11a):** polarity, subject, action, tense, losses of Hebrew Unicode and wrong-target-language; overlap by source/template, real unique families, TRAIN size and preparation effort; the mechanical observable is the state/vector/gradient chosen above and the recipient's own output. Control/edge: an unknown name, RTL punctuation, diacritics variants; gold is checked by a native speaker/a reliable source before the comparison.

<a id="d11b"></a>
## D11b — check profile: EN→HE, conditional

**Topic of the training (domain):** Translation.

**Task / language / direction:** EN→HE, a conditional profile.

**Input/gold:** The English source templates for the HE target are grouped; the directions are not mixed into one score.

**Applicable subcases:** P112.1; P112.2; P112.3.

**This mechanism:** The material of this profile gets a source/family ID checkable in advance. A change of the split does not change the owner/learning algorithm; if the actual corpus/owner is missing, the training comparison is CONDITIONAL, and the grouping schema remains a project.

**M(D11b):** polarity, agreement by the given context, actual Hebrew target and Unicode integrity; overlap by source/template, real unique families, TRAIN size and preparation effort; the mechanical observable is the state/vector/gradient chosen above and the recipient's own output. Control/edge: the gender/referent is given by the context; the absence of Cyrillic does not prove Hebrew. A Spanish answer is a negative control of the target language.

<a id="d12a"></a>
## D12a — check profile: ES→EN, conditional

**Topic of the training (domain):** Translation.

**Task / language / direction:** ES→EN, a conditional profile.

**Input/gold:** The Spanish source variants of one negation template are grouped.

**Applicable subcases:** P112.1; P112.2; P112.3.

**This mechanism:** The material of this profile gets a source/family ID checkable in advance. A change of the split does not change the owner/learning algorithm; if the actual corpus/owner is missing, the training comparison is CONDITIONAL, and the grouping schema remains a project.

**M(D12a):** polarity, past tense, subject and the meaning of the diacritics; overlap by source/template, real unique families, TRAIN size and preparation effort; the mechanical observable is the state/vector/gradient chosen above and the recipient's own output. Control/edge: diacritics, an admissible null subject with a known referent, an unfamiliar name; a Russian input is not ES→EN.

<a id="d12b"></a>
## D12b — check profile: EN→ES, conditional

**Topic of the training (domain):** Translation.

**Task / language / direction:** EN→ES, a conditional profile.

**Input/gold:** The English source variants for the Spanish target are grouped.

**Applicable subcases:** P112.1; P112.2; P112.3.

**This mechanism:** The material of this profile gets a source/family ID checkable in advance. A change of the split does not change the owner/learning algorithm; if the actual corpus/owner is missing, the training comparison is CONDITIONAL, and the grouping schema remains a project.

**M(D12b):** polarity, tense, subject, target language, admissible grammatical variants; overlap by source/template, real unique families, TRAIN size and preparation effort; the mechanical observable is the state/vector/gradient chosen above and the recipient's own output. Control/edge: a Spanish against a Hebrew target with a common source signature; exact-match does not penalize the variants allowed in advance.

<a id="d13"></a>
## D13 — check profile: Figma→HTML/CSS, conditional

**Topic of the training (domain):** Interface development: structure and layout of elements.

**Task / language / direction:** Figma→HTML/CSS: structure and layout of elements, a conditional profile.

**Input/gold:** One layout template with replaced colours/text is a family; a new structure separately.

**Applicable subcases:** P112.1; P112.2; P112.3.

**This mechanism:** The material of this profile gets a source/family ID checkable in advance. A change of the split does not change the owner/learning algorithm; if the actual corpus/owner is missing, the training comparison is CONDITIONAL, and the grouping schema remains a project.

**M(D13):** DOM order, constraint/layout errors in px, accessibility of the label, overflows per viewport, visual divergences; overlap by source/template, real unique families, TRAIN size and preparation effort; the mechanical observable is the state/vector/gradient chosen above and the recipient's own output. Control/edge: a long localized caption, a narrow viewport, identical colours with a different hierarchy; a text judge does not prove the rendered geometry.

## Branches not included

D14: The applicability of exactly this mechanism to these profiles is not established yet; the absence of a recipe is not a measured negative result. The same owner/schema is needed, not another component with a similar name.

<a id="промпт-текущего-этапа-и-сохранённые-свидетельства"></a>
## Historical text of the task and the evidence

The current text to hand over is at [the beginning of the card](#current-executor-task). The lower text is kept as history; its imperatives do not assign a new launch or a continuation of an already closed stage.

> **The mandatory part of the current prompt.** POST117: read contract 44 (C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/experimets/codex-44-post117-saved-evidence-and-finalizer-contract-2026-11-03.md) and the top addressed block of this card. At the former claimed hash/N replace a consumed row; separately put the TEST family only into the tokenizer fit. Both cases must refuse; an honest family split passes. An unconfirmed legacy lineage = NOT_EVALUATED of this axis, not an arbitrary blanket prohibition of Train. Count all physical attempts; missing/unknown of a mandatory check changes the result. Do not repeat the recorded PRIMARY/alias; do not extend gold and cap.

> POST117: contract 44 and the top addressed block of this card are mandatory. At the former claimed hash/N replace a consumed row; separately put the TEST family only into the tokenizer fit. Both cases must refuse; an honest family split passes. An unconfirmed legacy lineage = NOT_EVALUATED of this axis, not an arbitrary blanket prohibition of Train. Missing/unknown of a mandatory check changes the general verdict; all attempts are counted. Read in full C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/experimets/cards/P112-family-disjoint-evaluation.md; a fresh full reading of local/canonical AGENTS, CLAUDE and the 12 main skills: C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/120-executor-context-and-test-repair-contract-2026-11-02.md (§1), roles: C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/experimets/40-effective-executor-context-2026-11-02.md (§2), applicability and repair of failures: C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/experimets/codex-42-postmerge-executor-checks-2026-11-02.md. P112-PRIMARY-01: RESULT_RECORDED, do not repeat. Apply the c257523 delta of the top block: do not add the actual text carrier again; check the leaf mutation and the newline digest, the remainder KNN/positive coverage/durable receipt. The current R04 is the experimental checker of the actual Content, and T112 is the separate product owner 132. An honest immutable material passes; a TEST text at the old hashes and a TEST text with recomputed hashes must be rejected. The presence of the product guard does not close R04 and does not prove that the checked rows were passed to the learner. There are no new Train/Execute; the pure guards are separate from the future integration caller control. Owners of the repair: C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/codex-135-post113-addressed-repair-plan-2026-11-02.md; read the named plans 130–133/127 by the links of the full card. Only the stage directly assigned by the user; with a documentary order runtime is forbidden. The model of the session by default, without override. The old H/R, data, factor and training dose are historical evidence, not a command of the repair. Unknown entry/mode/output/budget are returned to the author as an exact HOLD; PRIMARY does not replace them. With a separately permitted launch find launch/wait by C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/experimets/31-tool-discovery-and-wait.md and wait for the terminal of the original handle without relaunch/polling; yield is not equal to exit. At STOP stop; at NEXT immediately go to the stage named by the user without continuing the previous one; there is no automatic next ID. Keep the original raw, on a failure input/expected/actual/reason and the source identity; distinguish an error of the fixture, an outdated expectation, a regression and infrastructure; do not change gold/threshold/Skip for the sake of PASS. Any measured improvement of a useful indicator is a success of exactly the indicator/domain; a growth of accuracy is not obligatory; the deteriorations next to it. A pure repair PASS is not a new improvement of training. The report is in Russian by the assigned path; do not replace native UNRUN/NOT_OBSERVED by a pure PASS. This card does not permit product/tests/Git/push.

The historical PRIMARY, own data, factor, budgets and commands above are kept. The former common prompt «choose a D section and perform A/B» is removed from the valid entry: it contradicted the recorded result. The formula and the synthetic fixture prove only their own arithmetic contract; their time is not a native cost. The saved report does not make up for the missing raw/state/consumer observations.
