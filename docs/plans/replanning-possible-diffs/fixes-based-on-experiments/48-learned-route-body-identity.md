# 48. Read the learned body only inside the already chosen route

### Check what the chosen route has issued

P118, a transfer with a close mechanism, distinguishes the choice of a lesson from the output of the plan text. When the same words are permuted, the same source of the style is kept, but the exact match of the request is lost and the body of the lesson is not output. **A good example.** On a suitable exact input, reconcile the saved body with the body that the regular reader returned. **A bad example.** To conclude from one coinciding identifier that the text reached the answer, or to demand the output of the body for any paraphrase. [Two modes of output](../../../../Tests/ExperimentFixes/GeneralizedModePlanBodyTests.cs).

The acceptance compares the body of the returned plan. The control substitutes the body of the same route while the FlowRef is preserved. The execution of the steps of the plan was not observed here. [The analysis of R02](audits/2026-11-15/sixteen-pass-transfer-audit.md#case-r02).

The link of the chosen route with its body is mandatory. If the order of independent steps admits several variants, check the dependencies and the delivered body of this route. [The condition in the original](<C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/09.09.26WorkLeft-INTEGRATION-02-test-batching.md:21>) · [The reconciliation with the sent documents](<C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/replanning/possibleDifs/2026-11-15-explicit-108-transfer-review.md#pass-r02>).

**A good example.** To keep the check of the actual body A and the case with an old body under the same FlowRef. **A bad example.** To accept one coinciding FlowRef as the right body or as executed steps.


### What the accepted transfer confirms · 15 November

**A good example.** For R02/FIX-IM, ask the restored Wiki memory about the chosen route and compare the order of the actions and the body of the plan of exactly this route. The neighbouring route has another plan. Their difference shows whose answer the consumer turned to.

**A bad example.** To check only the coincidence of the ID or to replace the reading of the body with a counter of successful tests. In the sent list of 12 November ACCEPT R02 (b0051e0a359) concerns the summarizer. Its input is a journal with SKIPPED_PLATFORM and three allegedly performed checks without a TRX. Three unconfirmed checks and a non-zero return code are expected. In the list of 15 November the acceptance of R02/FIX-IM (61410c7dfa0) concerns the output of the body. In its own experiment IDENTITY-M1-01 both IQ1 answers chose LAB-A. In the control, pair 00-b of route LAB-B was actually issued, in the changed reader pair 10-a of route LAB-A.

<!-- ADDRESSED-TRANSFER-QA-20261112 -->
**The assigned repair R05: what to check and how to continue.** An ordinary call is needed with its own confirming example A, a foreign B, the reverse order and a loading in a new instance. Limiting the body by FlowRef does not close confidence: the global search for a confirmation and the search for the body in the chosen route are different boundaries. The build, the discovery and the launch of the tests and a justified repair of the preparation are part of the assigned QA. If the common build is occupied, [wait for its owner and continue](audits/2026-11-12/executor-context-and-index-repair.md#resource-wait-20261112), without a second executor and without a general ban. The sources and the DLLs are recorded before the comparison; a new target or additional training calls require a separate decision. The future budget of 2 batches / 17 Generate / 2 Save / 5 Load remains a proposal, not a performed experiment. The replacement of the global search with a search in the chosen route must be distinguished by a negative case of the ordinary path; the positive A/B and the former acceptance of the body are kept.

<!-- EXECUTOR-CONTEXT-20261112-BB1 -->
**For the executor, 12 November: [CTX12 and the current R05](audits/2026-11-12/executor-context-and-index-repair.md).** Keep the old acceptance of the body filter. The step being corrected is the origin of the confidence witness: a foreign FLOW-02 does not confirm the chosen FLOW-01. Check the actual candidate/witness/body through GeneratePlanAsync, not only the helper; 29/30 is a formula, not a probability of being right. Record the baseline S-A/S-AB before the expected red assertion; after Load Train=0. Same-flow does not close the active revision. The budget of 2 batches/17 Generate/2 Save/5 Load is a proposal of R05; additional classes are counted separately.

<!-- XIIGEN-POST-ADMISSION-20261112-WITNESS:START -->
## A fresh reconciliation of 12 November: the body is already limited by the route, the evidence is not yet

On core `f089a7d55d359ff103d0cdd9ddfb26eee346a16b` the accepted FIX-IM stays connected: `FindLearnedPair` passes `grounding.FlowRef` into the search for the body. The unfinished B12-CW is another place: `TryGround` still calls the two-argument `FindNearestWithScore` without the chosen FlowRef. The late acceptance of the phrase search A07 does not correct this source and does not close B12-CW.

An independent recalculation on fresh blobs confirms the already known counterexample: `beta FLOW-01` with the lesson A/FLOW-01/alpha has its own similarity 0; adding B/FLOW-02/beta keeps the chosen A, but the foreign neighbour gives Jaccard 1/3 and confidence 29/30. The reverse order of the two lessons does not change the result. Both positive requests for their own routes are preserved. This is an arithmetical confirmation of the path, **native UNRUN**, not a measured accuracy. [The fresh sources and the calculation](audits/2026-11-12/post-admission/codex-product-review.md).

In the implementation keep three separate observations: the chosen FlowRef; the PairId/FlowRef/score of the confirming neighbour; the PairId/FlowRef/full body. A right body A by itself does not prove that the admission of A is lawful. A refusal when the route's own witness is zero must reach the ordinary `GeneratePlanAsync` and the former fallback; it must not be replaced with a check of the filtered store alone. After a fresh load the same three observations concern the loaded state: a static reading of `ExportCheckpoint→ImportCheckpoint→ImportState` points to the preservation of the pairs/weights, but does not count as a performed check of the restore. The earlier assigned 2 batches / 17 Generate / 2 Save / 5 Load are not extended by this record; the diagnostic observations are part of the already assigned stages.

A separate contract of the active revision stays in card 15. Same FlowRef does not prove that the witness/body belongs to the active revision; the current narrow repair must not be closed at the expense of deleting historical pairs or of replacing the requirement with a general confidence. The reverse mutation scoped→global must turn red on the former negative request with the positive controls preserved and the oracle unchanged.
<!-- XIIGEN-POST-ADMISSION-20261112-WITNESS:END -->


<!-- XIIGEN-AUDIT-FOLLOWUP-20261111-BODY48:START -->
## The active revision inside the chosen route — a clarification of 11 November 2026

The former FIX-IM filter by FlowRef exists and is kept. The remainder of F08/B11: one FlowRef may have incompatible revisions of chosen. The current FindLearnedPair does not limit the body to the active revision; the ordinal PairId does not define the order in which the targets were accepted.

The future repair of card 15 introduces a **proposed** active revision. The acceptance checks A→B1→B2: the body is exactly B, B1/B2 are retained, the historical A is kept but does not choose the executed target. Separate cases: the old PairId comes before the new one; a renaming of the IDs without a change of the content; a wrong revision after restore; a missing active body. The control C is unchanged. The expected full body is not obtained through the candidate SerializeChosen.

PairId denotes an immutable canonical payload. An identical repetition has an explicit idempotent outcome; the same ID with another content is rejected **before** the weights/history/revision mutation. The acceptance of a repeated ID A with the body B closes the danger of linking the new weights with the old KNN pair. This is a boundary of the repair being designed; no new native defect of the ordinary caller is declared by this.

Import first checks the whole candidate: the uniqueness of the IDs, the existence of the members, the compatibility of the FlowRef/mode/target of every member with the revision, the weights and the schema version. Only then does it atomically replace the state. A damaged/ambiguous snapshot leaves the former weights/pairs/revisions intact; latest is not guessed from the JSON order/PairId/filemtime.

An empty/zero neighbour is a separate B12, not a reason to weaken confidence or to remove the FlowRef filter. The Mode2 exact-body guard FIX-P118 is kept. [Plan §3.2](audits/2026-11-11/repair-plan.md) sets the future dose; the former 32 Generate + 8 lookups do not automatically cover the new Trains and mutations.
<!-- XIIGEN-AUDIT-FOLLOWUP-20261111-BODY48:END -->


**The future coverage by data, 4 November:** [158](codex-158-learning-sets-transfer-coverage-2026-11-04.md) uses the contrast «объясни C#» (explain C#)/«напиши C#» (write C#) and the atomic M004 only after the preparation of a separate panel. The label of the right route with a foreign body remains a FAIL; the native FindLearnedPair is already limited by FlowRef, do not rewrite it anew. The current remainder of 48 is the full body/header and restore; do not repeat the initial experiment. M004 contains labels, so by itself it does not prove the full body/dispatch; this is checked by the integration of 20.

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

**The identity of the chosen route must coincide with the source of its body.** Observe the logical lesson ID, rank, route ID, ordered steps, payload source and the steps really performed. In P104 E2/E4 the body was taken from trained_corpus_row: this is a useful experimental adapter, but it does not prove the ordinary API of a neighbour that is not the first.

The acceptance requires a second lawful candidate whose body differs from that of the first. A right ID with a substituted rank1 payload must fail; two wrong steps with the former length must fail as well. The dedup by lesson identity and the filtering by schema go before the corresponding cap, each has its own reachable witness. The deliberate corruption changes the data, the evaluator is unchanged.

For first-hit/majority keep the disagreement count. P1070/12 means the absence of a distinguishing case on the panel, not a proven benefit of majority. The synthetic dedup fixture checks one function, not acquisition. After save, prove the restore with a new object and the ordinary flow; a same-live read does not raise the status.

Ground: [audit 123](codex-123-post107-transfer-and-experiment-audit-2026-11-02.md), [plan 124](codex-124-post107-addressed-repair-plan-2026-11-02.md), [context 41](../experimets/codex-41-post107-executor-checks-2026-11-02.md). This is a refinement of the acceptance of a future transfer; the former results and the assigned dose are kept.
<!-- POST107-ROOT-AUDIT-2026-11-02:END -->


<!-- BEGIN audit-91-applicability -->
## Addition of 28.10: the actual output and the provenance of the readings

Check one path that is actually executed: prompt → trained choice → the selected model/profile → the actual result of the recipient → the address of the record of the new lesson → the reading after restore. A substitution of saved logits/of a saved answer for the result of the selected model does not prove this path: exactly in this way the new P08 product test is limited. The historical oracle is read only for comparison, and is not fed as an answer to the next link.

For FIX-IM the initial data, the doses, the model, the domain area and the oracle of the owner are preserved. This is an addressed condition of a future acceptance, not evidence of an already passed check and not a new run. The source of the error and the exact repairs are in [91/92](92-positive-transfer-followup-plan-2026-10-28.md).
<!-- END audit-91-applicability -->


<!-- BEGIN audit-84-applicability -->
## Clarification of the execution by the audit P02/P08/P09

Prove the call of the real recipient after the choice, and not the presence of a created constructor/bridge. The counterexample P08: the A/B TextGenerator is created, but the sampled answers are obtained outside it. For this card record the selected model/profile, the consumer method that was really called, the data of the answer and the recipient of the new lesson; an alternative route and restore are checked separately. A substitution of the nearest row/a gold table for the answer does not pass E2E even with a correct choice of the domain.

Applicability: FIX-IM. The ground and the addressed checks are in [plan 85](85-reporting-sampling-cache-repair-plan-2026-10-27.md), [the common contract 03](03-test-and-execution-contract.md). This is a strengthening of the setup, not a statement about the presence of a defect in every given source and not a new run. The initial experiment/budget/admission status are preserved; a continuation of a missed stage uses the same trained state; a new independent program must contain the assigned real training. On STOP/NEXT, follow the direct instruction of the user; do not continue the former task.
<!-- END audit-84-applicability -->


<!-- BEGIN audit-87-applicability -->
## Acceptance and the state of training: the audit of 28 October

Check the actual configuration of the model after the routing: domain, checkpoint, tokenizer, the KNN functions, the trainable recipient and the parameters of training. The counterexample P12: the direct Trainer Warmup4 refuses, but the factory IncrementalTrainingSession already sets Warmup0; a defect of one call does not prove a failure of the whole route. After a lesson check the preservation of the selected model and the immutability of foreign models; a hash without a full snapshot is not a restore.

Applicability: FIX-IM. The control of the report: the exact panel, a real training stage, a terminal completion and the performed mandatory checks are separate fields; the success of one axis does not equal the overall admission. The requirements from [plan 88](88-gradient-warmup-transfer-repair-plan-2026-10-28.md) are added to the initial recipe, do not change the historical results and do not assign a repetition of the training. The checks of a saved receipt use the raw of the already performed training; a new independent program must contain the assigned Train. If a new call of the model is needed, first assign the full budget explicitly, and do not hide it in the diagnostics. This is a preventive applicability, not an established defect of every given source. STOP/NEXT and the waiting for the original process handle from the card are preserved.
<!-- END audit-87-applicability -->

<!-- BEGIN audit-76-specific-controls -->
## A clarification from the new audit of 27 October: FIX-IM

<!-- OWNER-CONTEXT-120 --> **Self-check of the chosen section:** FLOW/STATE by contract 120 in the entry of the file; this row's own source/caller/data/dose and negative+positive are obligatory. Do not reopen an old completed result; on a failure keep input/expected/actual/stack+SHA, do not change the oracle for the sake of green. Examples of another owner do not add checks or Train to this section.

The ground is [76](76-new-transfers-and-experiment-evidence-audit-2026-10-27.md), the repair is [77](77-new-transfer-repair-plan-2026-10-27.md). This is a protection against a repetition of a verified error of another transfer, **not a statement that a defect was found in the implementation of every ID**. The card keeps its own data, algorithm, criteria and limits; additional Train/Forward are not assigned by this insertion.

**K — ownership of the admitted state and restoration.** Show which object stores the admitted parameters, examples, configuration or cache key; the interface IReadOnlyList by itself does not prove immutability. The control after the creation/admission: a change of the original caller-owned array or of an external representation does not change the captured record unnoticed. A lawful update/change of the model identity causes the provided update or invalidation of the cache, and not a prohibition of training. If the reader is saved/restored, compare the behaviour of the ordinary consumer by the saved data and settings: a reconstruction with the default is not an equivalent restore of the opt-in mode. The error from KDP: the catalogue was checked and then changed through the returned array; the schema did not contain the catalogue. For this card check its own carrier, do not add a foreign KNN mechanism for the sake of the test. If there is no mutable carrier/saving, mark this explicitly in the evidence and do not invent a superfluous runtime.

**W — the report must be reproducible by its own source.** Do not close a correction only by a manual replacement of JSON/Markdown: check the current writer that will create the next report. Attempted, completed updates, diagnostic/model calls and native memory fits are different things. An unmeasured resource is null/NOT_MEASURED, a measured zero is a separate outcome. The control of a refusal goes through the real producer/handler of the result; a ready hand-written JSON proves only the format. After an error of the report do not repeat the training that already took place. A unit check of the producer without Train is not a new experiment; a new experimental program contains an assigned training part.
<!-- END audit-76-specific-controls -->

**A priority correction after R4:** [FU-03/67](67-transfer-repair-followup-audit-2026-10-27.md), [U3/68](68-transfer-repair-followup-plan-2026-10-27.md). The after-restore Fact checks FlowRef/foreign IDs, but not the actual chosen.PlanText. The Composer prints FlowRef independently of the body. Therefore a right ID+an empty body, a right ID+a foreign body and a right ID+an old body of the same route are three mandatory erroneous outputs for the scorer. Check the full literal bodies 10-a/00-b from §4 after Generate/restore/orchestrator; do not obtain expected from the candidate SerializeChosen. Compare the Snapshot/metadata of the real recipient separately, do not erase the provenance during the normalization. The initial budget32Generate+8lookups/0 new Train concerns the transfer of an already saved training and does not permit a new untrained diagnostic experiment. The rule of a mandatory training for a new experimental program is set by its own card; do not retrain this regression donor for the sake of assertions.

**Clarification of the execution, 27 October 2026.** The code was introduced in `e2b844f5068` and is called by OrchestrationPlanMachine. The direct FindLearnedPair checks the filter, but not the whole plan that is output. Complete the assigned restored-state test through GeneratePlanAsync and the wrapper: the chosen FlowRef, the PairId and the full text belong to one pair; an absent route does not return a foreign pair as Mode1. Take the states from the historical payload with hashes, do not create a new memory before every assertion. The external execution of the specialist is still not proven by this.

Common examples of a right and an erroneous check are in [contract 03§24](03-test-and-execution-contract.md#transfer-audit-20261027). This is an addition to the plan; new checks were not launched now.

ID: **FIX-IM**. Experiment: **IDENTITY-M1-01**. Date: 22 October 2026, UTC. Status: **a candidate for the integration of a measured improvement**; the current work is documentary. The next ID is determined only by [registry 01](01-registry.md).

This is a new gap after the choice of the route. [FIX-RET15](15-prompt-flow-retention.md) preserves the features during the next lesson; FIX-IM does not change the training. [FIX-E2E20](20-prompt-domain-e2e.md) checks the typed handoff and the recipients; here the native path's own search for the body before the handoff is corrected. The existing experiments and plans are kept.

## 1. The measured training result

The topic is **orchestration**, the task is to output the content of a learned plan. LAB-A/LAB-B are the identifiers of two training routes, not the A/B arms and not different subject topics. The memory is built by two real TrainOrchestrationBatchAsync calls; there are no neural weights/LoRA/optimizer here.

The primary ground: [the report](https://github.com/lubochka/llm_mvp_core/blob/ebaf7760a36d43172bd88317ff469edfd09a615b/docs/plans/replanning-possible-diffs/experimets/results/2026-10-20/IDENTITY-M1-01/report.md), [A/raw-answers.json](https://github.com/lubochka/llm_mvp_core/blob/ebaf7760a36d43172bd88317ff469edfd09a615b/docs/plans/replanning-possible-diffs/experimets/results/2026-10-20/IDENTITY-M1-01/A/raw-answers.json), [B/raw-answers.json](https://github.com/lubochka/llm_mvp_core/blob/ebaf7760a36d43172bd88317ff469edfd09a615b/docs/plans/replanning-possible-diffs/experimets/results/2026-10-20/IDENTITY-M1-01/B/raw-answers.json). The date of the directory, 20.10, is not the date of the measurement: inside it are states of 22.10UTC, the result was published on 23.10 local time. All links are pinned to the checked core ebaf7760a36d43172bd88317ff469edfd09a615b.

| Reading | Before the lessons of A/B | After A | After B |
|---|---|---|---|
| All answers | 1/3: only the negative control is right | 2/3 | **3/3** |
| Two positive requests | 0/2 | 1/2 | **2/2** |
| IQ1 chosen route / body | No trained block | LAB-A / **LAB-B** | LAB-A / **LAB-A** |
| IQ2 former route | No trained block | LAB-B / LAB-B | LAB-B / LAB-B |
| IQ3 negative request | No leak | No leak | No leak |
| Learned pairs / routes | 0/0 | 2/2 | 2/2 |
| Allocations of two Trains | N/A | 45 624 | 45 624 |
| Allocations of IQ2 after, bytes | N/A | 68 928 | **46 720** |

The same semantic hash after the lessons is 5b3d68a4adb9d5b73308fcc906e80fc5ac0bf32950acac61cea5fa33de9d2a1f; the raw checkpoints differ only in ExportedAtUtc. The state is 3801 bytes in both arms. What was checked is [A/states.json](https://github.com/lubochka/llm_mvp_core/blob/ebaf7760a36d43172bd88317ff469edfd09a615b/docs/plans/replanning-possible-diffs/experimets/results/2026-10-20/IDENTITY-M1-01/A/states.json) with the full raw, not only the counters, and the published training receipts.

Deteriorations: a constant +8 bytes on the calls where the filter does no work; the first training 19.6354→27.8554 ms. The latter shift is not ascribed to the reader: cold processes/JIT, a single order A→B. The saving of 22 208 bytes concerns IQ2 with the same text; IQ1 saves 3120 bytes with different texts, so its cost is not as clean. The experiment did not check restore, the wrapper, the full host and large corpora. IQ2 coincides with TRAIN, IQ1 is a short combination of a long lesson; this is not a broad independent benchmark.

Any measured improvement of a useful axis is useful precisely in this profile. The success must not be erased because of the small panel, and it must not be called a universal readiness.

## 2. The cause, the recipient and the chosen implementation

The real chain: [OrchestrationPlanMachine.GeneratePlanAsync:99–117](https://github.com/lubochka/llm_mvp_core/blob/ebaf7760a36d43172bd88317ff469edfd09a615b/42.ProjectWikiDomain/OrchestrationPlanMachine.cs#L99-L117) → PromptFlowGroundingModel.TryGround → FindLearnedPair → TrainedRouteComposerUnit.RenderLearnedFlowPlan. The last method prints grounding.FlowRef in the header and the body from learned.Chosen; checking the header alone is not enough.

| Exact file/method | Now | Future delta |
|---|---|---|
| [OrchestrationKnnStore.FindNearest / FindNearestWithScore:34–48](https://github.com/lubochka/llm_mvp_core/blob/ebaf7760a36d43172bd88317ff469edfd09a615b/42.ProjectWikiDomain/OrchestrationKnnStore.cs#L34-L48) | Ranks all pairs of the suitable Mode by Jaccard | A FlowRef restriction, optional in meaning, before the tokenization of candidate/ranking |
| [PromptFlowGroundingModel.FindLearnedPair:69–79](https://github.com/lubochka/llm_mvp_core/blob/ebaf7760a36d43172bd88317ff469edfd09a615b/42.ProjectWikiDomain/PromptFlowGroundingModel.cs#L69-L79) | Searches again over all Mode1 pairs | Pass grounding.FlowRef only into the last search |
| TryGround of the same file | Chooses the route by the learned weights, checks the global neighbor and confidence | **Keep the global search without the flow restriction** |
| [TrainedRouteComposerUnit.RenderLearnedFlowPlan](https://github.com/lubochka/llm_mvp_core/blob/ebaf7760a36d43172bd88317ff469edfd09a615b/42.ProjectWikiDomain/TrainedRouteComposerUnit.cs#L11-L38) | Forms the text from the chosen data | Do not rewrite the header to suit a foreign body; the code does not change |
| [OrchestrationPlanOrchestrator.RunAsync](https://github.com/lubochka/llm_mvp_core/blob/ebaf7760a36d43172bd88317ff469edfd09a615b/42.ProjectWikiDomain/OrchestrationPlanOrchestrator.cs#L22-L86) | Calls the machine, passes the full PlanText and predicted_flow_ref | The real consumer for the check below, not a new router |

For source and binary compatibility keep both existing two-argument public signatures with the former optional mode. Add separate three-argument overloads in which mode and flowRef are mandatory in a call:

~~~csharp
FindNearest(string prompt, PairMode? mode = null)
FindNearest(string prompt, PairMode? mode, string? flowRef)
FindNearestWithScore(string prompt, PairMode? mode = null)
FindNearestWithScore(string prompt, PairMode? mode, string? flowRef)
~~~

The old overloads delegate with flowRef:null; the new FindNearest delegates to the new FindNearestWithScore. The only substantive delta of its Where: keep the mode predicate and add
flowRef is null || string.Equals(pair.FlowRef, flowRef, StringComparison.Ordinal).
Do not add the target to the query, do not change Tokenize/Jaccard/ThenBy PairId. null denotes the global legacy; an empty or an unknown non-empty string is an exact restriction, not a permission of an arbitrary fallback. If there is no pair of the needed route, return null; GeneratePlanAsync itself uses the former Mode2 fallback.

Keeping the old overload is a protective detail of the integration, not a measured separate factor. The raw B had an optional3parameter; the methodology of the future native comparison will check the proposed ABI-compatible form and will not call it already executed.

Do not extend the change to the RET/max accumulation, the classifier, the confidence or the dedup of PairId. If RET is already accepted, it is present identically in A/B; the snapshot of this experiment is imported with its original weights.

## 3. The mathematics: a conditional retrieval and the exact counterexample

Let $f(q)$ be the route chosen by the trained weights. The current retrieval $p^*=\arg\max_{p\in M}J(q,p)$ may choose a pair with another route. For the body to correspond to the already accepted decision, it is required that
$p_f^*=\arg\max_{p\in M:\,route(p)=f(q)}J(q,p)$.
If the set is empty, there is no result. This is a condition of consistency **after** the trainable choice, not a manual classification of the topic.

The counterexample was computed from the published two pairs and the current BuildRuntimeEvidenceFeatures, not from a new training. On IQ1 the input scores are LAB-A=4, LAB-B=3. The first eight evidence features of the chosen LAB-A in Ordinal order: a, account, approval, archive, audit, authorization, backup, balance. After the union with the four words of IQ1 the query contains 11 different tokens. With the short pair 00-b the intersection is 3, the union is 12, $J=3/12=0.25$. With the long 10-a the intersection is 10, the union is 46, $J=10/46\approx0.217391$. Therefore the global argmax returns LAB-B, although the learned selector chose LAB-A. The filter leaves 10-a inside the already chosen route; the weights and the confidence do not change.

This is our own source-derived calculation: for the tokenization only the ASCII words of the original snapshot and the same Ordinal order were used. It explains the result of a specific experiment and does not prove that Jaccard is optimal for all domains.

The invariant assumes the consistency of pair.FlowRef and pair.Chosen.FlowRef in the trained data; both source pairs observe it. A damaged checkpoint with fields that do not coincide is not healed by this narrow filter. E2E20 already provides for a refusal to an incompatible typed handoff before the call of the recipient. Do not turn the patch into an arbitrary editing of a foreign chosen or into a bypass of the admission of the checkpoint.

## 4. Reuse the really trained snapshot without a new fit

A/states.json contains the full raw checkpoint for phase=empty and phase=after-lessons. SchemaVersion3, MachineId orchestration-plan-machine; the source-pairs, weights, promoted/trained IDs, version 0.1.2 and progress0.102 are saved. It can be restored by the existing public ImportCheckpoint/LoadCheckpointAsync. This distinguishes it from the old incomplete observations, for which a producer is needed.

The future common fixture:
Tests/Fixtures/ExperimentFixes/v1/IdentityRoute01/{empty.checkpoint.json,learned.checkpoint.json,exam.json,gold.json,manifest.json}.
Extract exactly the raw of the two phases with the pin above; do not complete missing fields from memory, do not rewrite the weights or the time. Record the SHA of the original states.json and the exact JSON-pointer /0/raw, /1/raw, then the SHA of the extracted files. Deserialize OrchestrationPlanMachineCheckpoint through the existing OrchestrationPlanJsonOptions.Standard; keep all identity fields. A new bootstrap is forbidden: the main check has **0Train**.

The two original lessons are provenance, not a new assignment:

| PairId | FlowRef | TRAIN prompt | Chosen.PlanText |
|---|---|---|---|
| 00-b | LAB-B | validate payment ledger release | Validate payment, persist the ledger, then release the receipt. |
| 10-a | LAB-A | The full 45 words from /1/raw/flow_grounding_knn[1]/prompt | Validate approval before writing the ledger; preserve the approval record. |

| EXAM | Prompt | Independent gold |
|---|---|---|
| IQ1 | validate payment approval ledger | LAB-A + the full body 10-a |
| IQ2 | validate payment ledger release | LAB-B + the full body 00-b |
| IQ3 | schedule backups policy cron | Mode2Generalization without a learned block |

Do not shorten the 45 words in the saved fixture: their length is part of the cause. Body/title/FlowRef are never fed into UserRequest as expected values. The scorer compares the whitespace-normalized bodies, RouteMode and both identifiers; the original outputs are saved before the evaluation.

## 5. Native regression, restore and the consumer budget

The future files are Tests/ExperimentFixes/IdentityRouteLearningTests.cs and IdentityRouteContractTests.cs, namespace LlmFromScratch.Tests.ExperimentFixes. The learning Fact **RestoredLearning_DeliversSelectedBodyAndConsumer** reads the native assembly ProjectWikiDomain and the existing DTOs, not a compiled experimental copy.

For each arm A/B, one main process in sequence:

1. Import the empty checkpoint; GeneratePlanAsync over IQ1–IQ3: 3 reads.
2. Import the learned checkpoint into a fresh machine; the same panel: 3 reads.
3. One SaveCheckpointAsync into its own stage output, then the existing LoadCheckpointAsync; the same panel on the restored instance: 3 reads.
4. Obtain GetOrchestratorAsync from this instance; RunAsync over the same 3prompts with ScenarioId=OrchestrationPlanOrchestrator.ScenarioId, without golden metadata. This is another 3Generate inside the consumer.
5. On a separate copy of the original learned DTO replace only FlowGroundingWeights with an empty dictionary, import it; IQ1/IQ2: 2 reads. Without learned weights there must be no LearnedFlowGrounding.

In total 14Generate per arm, **28 for A+B, 0Train**, plus 2Save/2Load. This is a fresh-instance disk restore in the same process, not a cold OS/JIT. The snapshot before and after the readout is compared by a semantic projection that excludes only ExportedAtUtc; the comparison of the provenance last-evaluation is not masked by deleting arbitrary fields. The state does not mutate from reading.

One contract Fact **Restriction_LeavesGlobalQueryAndEmptyFallbackUnchanged** uses the public ImportState/ImportPairs of the same learned snapshot, without Train, and makes exactly 4direct lookups per arm:

- store.FindNearestWithScore(IQ2, Mode1) with the former two-argument overload: 00-b, the same global score;
- model.FindLearnedPair("", HumanIntentContract.Empty, grounding with LAB-A and empty EvidenceFeatures): null;
- model.FindLearnedPair(IQ1, Empty, grounding with LAB-MISSING and empty EvidenceFeatures): A may give a foreign pair, B must give null;
- model.FindLearnedPair(IQ1, Empty, grounding with LAB-A and empty EvidenceFeatures): B must give 10-a.

The constructor FlowGroundingResult in all cases sets confidence0.95 and empty lists of phase/artifact/gate/evidence. These are limited contract fixtures, not a proof of a new choice of LAB-A. No additional call of TryGround and no insertion of the predicted FlowRef into the query is needed.

The common A assertions check the data/the terminal execution, the preservation of the global/empty semantics and the baseline observation; Compare after B checks the corrected constraints. A separate contract finding does not receive a “successful training” of its own.

### The existing tests and the expected changes

In Tests/OrchestrationPlanTests.cs the following are kept:

- OrchestrationPlan_FreshMachine_WorksWithoutCorpusDir;
- FreshUntrainedMachine_DoesNotGroundFlow33.

Both call 1Generate each without Train. Launching exactly these two before A and after B adds **4Generate**. The full expense of the assignment: **32Generate +8direct lookups, 0Train**. No helpers TrainedMachineAsync/Loop are launched by a broad filter.

PromptFlowGroundingModel_DoesNotUsePredictedFlowRefAsKnnQueryFeature, DoesNotGroundFromChosenTitleOnly and ConfidenceUsesInputOnlyFeatures are not rewritten; the new contract and the main readout protect the changed boundary in a targeted way. Their former corpus-based fit is not added covertly to the budget of this assignment.

On the original A the mismatch of IQ1 with the target body is expected from the raw: it is saved as a known mismatch in the terminal receipt and does not interrupt the capture of the other rows. The check of the corrected B is performed by Compare after the ready A/B receipts. If B keeps the mismatch, correct the last retrieval, do not change the expected body to LAB-B and do not align only the printed header. A known mismatch does not turn into a PASS of the semantic criterion or into a Skip of the test. First analyse the old mode/refusal/contract failures by the source trace. This documentary session did not launch tests and does not state that there is a fresh red suite.

## 6. The commands and the ownership of one launch

[03§9](03-test-and-execution-contract.md#native-ab-transfer) applies: the common harness+fixtures commit A, then the only product diff, then B in C:/Projects/llm_mvp_core, codex/dpo-implementation. The permitted product paths are only 42.ProjectWikiDomain/OrchestrationKnnStore.cs and PromptFlowGroundingModel.cs. The API is added after A; the common tests call only existing methods and therefore compile before the factor.

The future PlanId=FIX-IM of Run-NativeAB.ps1:
existing filter: the two full FQNs from §5 with the prefix FullyQualifiedName=LlmFromScratch.Tests.OrchestrationPlanTests.;
contract filter — FullyQualifiedName=LlmFromScratch.Tests.ExperimentFixes.IdentityRouteContractTests.Restriction_LeavesGlobalQueryAndEmptyFallbackUnchanged;
learning filter — FullyQualifiedName=LlmFromScratch.Tests.ExperimentFixes.IdentityRouteLearningTests.RestoredLearning_DeliversSelectedBodyAndConsumer.
The discovery of every stage gives 4tests. Existing→contracts→learning: 3 processes per arm, 6 in all, 2Rebuild/2discovery. The API/runtime/native DLL identities are recorded without a new reading of the model.

~~~powershell
Set-Location C:/Projects/llm_mvp_core
$baselineCommit = (git rev-parse HEAD).Trim()
powershell -NoProfile -ExecutionPolicy Bypass -File C:/Projects/llm_mvp_core/Tests.Support/ExperimentTransfer/Run-NativeAB.ps1 -PlanId FIX-IM -Stage Baseline -SourceRoot C:/Projects/llm_mvp_core -BaselineCommit $baselineCommit
~~~

Only after the terminal baseline-stage, the assignment of the product factor and its review/commit in the same checkout is stage B carried out. Before calling the runner check that A is an ancestor of B; the runner itself additionally reconciles HEAD, the permitted product diff, the unchanged state of harness/fixtures and the identity of terminal A:

~~~powershell
$candidateCommit = (git rev-parse HEAD).Trim()
if ($candidateCommit -eq $baselineCommit) { throw "CANDIDATE_EQUALS_BASELINE" }
git merge-base --is-ancestor $baselineCommit $candidateCommit
if ($LASTEXITCODE -ne 0) { throw "BASELINE_IS_NOT_CANDIDATE_ANCESTOR" }
powershell -NoProfile -ExecutionPolicy Bypass -File C:/Projects/llm_mvp_core/Tests.Support/ExperimentTransfer/Run-NativeAB.ps1 -PlanId FIX-IM -Stage Candidate -SourceRoot C:/Projects/llm_mvp_core -BaselineCommit $baselineCommit -CandidateCommit $candidateCommit
~~~

The variables denote the two really recorded SHAs of the common harness and of the future factor; it is forbidden to pass the candidate to Baseline or to guess it from the name of a folder. Output:
artifacts/fbe/FIX-IM/attempt-0001/{learning/A,learning/B,contracts/A,contracts/B,baseline/A,after/B,comparison.json,report.md,status.json}.
The saved native S+ of each arm is learning/<arm>/learned.checkpoint.json; the generated receipts do not transfer the snapshot automatically into the production registry. Later these exact bytes may be used read-only under a compatible receiver contract of 20; there is no training for the sake of a report.

The deadline of a separate test process is 5 min, of a Rebuild 15 min. Wait with the supported wait of the same handle, ≤60 s per call, in the same turn; a long launch does not mean a failure. The terminal status contains the actual counters and not_reached; do not delete already completed data and do not repeat them for the sake of formatting. An error of the comparer is corrected by reading the same raw. The common build precondition 02§10 is kept identically for A/B.

## 7. Inclusion into the prompt→domain E2E without a substitution of the choice

FIX-IM covers two levels: the learned prompt→route and the delivery of the full body through the real OrchestrationPlanOrchestrator. This is not an external cross-domain selector. In [20](20-prompt-domain-e2e.md) the same principle of FIX-IM is used twice:

- after the outer learned topic, check the coincidence of grounding.FlowRef, the retrieved pair.FlowRef and the typed binding before dispatch;
- after the call of the orchestration receiver, compare the full chosen PlanText, not only the route label or MlGenerated.

Card 20 already defines a refusal to a wrong pair/grounding handoff. The new card 48 corrects the origin of the inconsistency; it does not give a permission to change the classifier to an if/else by keywords, to change the domain tags or to open the Wiki gate. The budget of 20 does not grow from the addition of 48; the receipt of 48 is an input reference for this invariant, not its new hidden producer. The IDENTITY state does not replace the RET receiver automatically: these are different corpora/tasks and manifest IDs.

## 8. The prompt to the executor

~~~text
The current entry of this task to hand over (02.11.2026): read in full the card C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/48-learned-route-body-identity.md. A fresh full reading of AGENTS/CLAUDE and of the main skill stack: C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/120-executor-context-and-test-repair-contract-2026-11-02.md, §1; additional roles and the result of their application: C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/experimets/40-effective-executor-context-2026-11-02.md, §2; the check of applicability and the analysis of failures: C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/experimets/codex-42-postmerge-executor-checks-2026-11-02.md. The short lists of skills below only supplement this entry. Only the ID/stage directly assigned by the user is executed; the old imperative "implement/launch" does not permit execution under a documentary order. The data, one factor, the model, the commands, the budget and the good/bad examples are taken from this full card; an unresolved contradiction is not resolved by fitting gold, by new training or by a mechanism of another owner.

Only FIX-IM is assigned, after the decision on the transfer. Work according to documents 48,01,02,03.
The model is the current default without an override. The language of the report is Russian.
Skills in docs/skills: trainable-architecture-decision-SKILL.md,
phase-planning-SKILL.md, plan-review-SKILL.md, code-examination-SKILL.md,
prompt-patch-authoring-SKILL.md, human-communication-GLOSSARY.md.
First restore the full raw states from the exact source; a new fit is forbidden.
One A/B pair, two native recipients, the exact filters/budgets are set.
Do not declare an untrained fallback to be a trained answer and do not replace the full body with a label.
Any useful measured improvement is a success on its own topic/axis; the deteriorations next to it.
Report: artifacts/fbe/FIX-IM/attempt-0001/report.md, the template is in 03§8.
Do not generate DPO anew. Under a separate task the new chosen/rejected are created by
the external open Chinese model; the role of the human in the choice and the evaluation of the quality
are performed by CODEX with astra 6 ultracode. Record the actual model honestly.
STOP/NEXT immediately stops the old card: do not finish writing the old reports,
tests, commit or cleanup. NEXT goes to the named ID, not to the old number.
Do not delete the old experiments. Wait for the initial live process until the terminal receipt
with the regular wait in the same turn, without blind polling/relaunch or a final «жду» (I am waiting).
Do not add a fullCI, a factor of another card or a new budget in order to get a PASS.
~~~



## Evidence of confidence from the same route — a clarification of 12 November 2026

**The priority of this clarification:** the requirement «to keep the global search» in the TryGround row of the table above was a boundary of the former body-only FIX-IM. The accepted FIX-IM is kept. For the new separate repair B12-CW this restriction is clarified: the global form of the store API stays available, but the confirming neighbour inside TryGround must belong to the already chosen FlowRef.

[The counterexample and the full plan](audits/2026-11-12/codex-flow-confidence-review.md) were checked on source dcb9317 and by an arithmetical recalculation; native UNRUN. Lesson A: FLOW-01/alpha/ALPHA_BODY_ONLY. Lesson B: FLOW-02/beta/BETA_BODY_ONLY. The ordinary request `beta FLOW-01` receives AllowedFlowScope=[FLOW-01] from the real classifier. With A only, its own neighbour has score0 and the result is a fallback. After B is added, the choice stays A (input+scope=2, in case of equality its own scope has the advantage), but the global neighbour B has Jaccard1/3 and raises the confidence of A to 29/30. Then the already right flow-scoped body lookup returns A. This is not a foreign body; it is a foreign confirmation of the admission.

**The invariant of the new repair:** candidate.FlowRef, confidenceWitness.FlowRef and body.FlowRef coincide; a foreign positive neighbour does not turn the candidate's own zero evidence into an admission. The score0.966667 itself is not a probability of being right. The historical B12 already provided for a foreign negative; what is set here is a specific reachable mechanism, no new universal class of errors is declared.

The minimal form in PromptFlowGroundingModel.TryGround is the existing call `FindNearestWithScore(queryText, PairMode.Mode1LearnedFlowGrounding, best.FlowRef)`. Keep the ranking, the query, the finite/positive guards, the thresholds and the filter of the body. In the absence of its own witness, do not fall back to a foreign global one. The direct two-argument store API and its historical contract tests need not be deleted or changed. Do not lower the thresholds, do not add FlowRef/gold-body to the initial query artificially.

The proposed acceptance contains 2 single-element training batches, 17 GeneratePlanAsync, 2 Save and 5 Load, distributed over the stages in the named plan. The training S-A/S-AB are prepared once; the subsequent loads do not train. The positive alpha/FLOW-01 and beta/FLOW-02 keep their full own body; the negative beta/FLOW-01 returns the former fallback. A reverse mutation of only scoped→global must make this negative oracle fail. The current audit has a native expense of 0; 17 is the future addressed budget, the existing regression classes are counted separately.

This does not close B11/the active revision of the target: the same FlowRef may contain several revisions. In the later revision repair the same invariant is extended by an explicit membership of the active revision for the weights, the witness and the body. Do not merge the two repairs by changing the common threshold or by switching off the learned path.
