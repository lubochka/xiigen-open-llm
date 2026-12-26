# Two mathematically justified repairs of the trained models E05/E10

### R05. What a match in SVD01 means

In `d75f9aa43d0` the row dir-20 matched the reference before training, although all candidates had zero scores. After training the symmetric A gave 0/3, the directed B gave 3/3. Two more control rows are right in both. The direct bigram solved the same panel 5/5. A directed reader appeared in `3852e774fa9`, `f9694321424` connected the common calculation of factors in E10.Run. [Decisions and values](../../../../experiments-v2/RP01-MICRO/SVD01/results/attempt-0001/verdict.json) · [The actual reader](../../../../34.Experiments/Experiments/E10SvdPmiEmbedding.cs).

**A good example.** With given factors check that the source is taken from the left and the candidate from the right. In the native test both the bigram and the directed reader fully reproduce the fixed cycle. **A bad example.** Taking an equality at zero scores for a learned link, or 5/5 for an advantage of SVD over the bigram. The common mode is still held because of the price of the state. [Native reading from E10.Run](../../../../Tests/SvdDirectedTargetReadingTests.cs).

<!-- transfer-entry-reload -->
**Entry point for the executor.** [R05](../fixes-based-on-experiments/01-registry.md#work-fix-svd). For the common switch-on the measured limitation of this row is in force. The return to the work follows the condition recorded for its domain. Before every transfer and after a restoration of the context, read the agent files, the assigned skills, Luba's corrected list, the current index and the card again in full. [How to apply what was read to this work](../fixes-based-on-experiments/03-test-and-execution-contract.md#read-and-apply) · [What to take now](../fixes-based-on-experiments/01-registry.md#executor-next).

## Clarification of the admission of FIX-SVD — 3 November 2026

**Suspend the common transfer.** It entered the list because of the accuracy of directed links and the mathematical justification: the symmetric LLᵀ does not represent an arbitrary directed matrix. However, doubling the state exceeds the resource limit. The mathematics explains the success, but does not replace the admission.

- Accuracy: 2/5 → 5/5 (+60 p.p.); directed cases 0/3 → 3/3.
- Useful result: All three directed links are distinguished.
- Price: The retained state 120 000 → 240 000 B (+100%); training allocations 7 577 464 → 7 697 488 B (+1.58%). The time is not qualified because of the warm-up.

[The full comparison and the status of the code](C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/01-registry.md#benefit-fix-svd). The old general permission below does not override this conclusion. This is a clarification of FIX-SVD only; the other mechanisms of the document have their own conclusions. First deal with the measured regression on the saved data. No new launch, change of the product or bypass of the check is assigned by this addition.


<!-- EXECUTOR-CONTEXT-120:START -->
## The mandatory entry into the chosen transfer or owner section

[Contract 120](../fixes-based-on-experiments/120-executor-context-and-test-repair-contract-2026-11-02.md) is mandatory: before a new audit/assignment read freshly and in full local/canonical AGENTS, CLAUDE, the 12 main skills and the additional experiment-design/test-integrity by role; restore truncations. The model is the default one without an override. This entry does not permit a run and does not change the data, budget, commands or the queue.

**Area:** this entry relates to each FIX/TEST/R/RF/C chosen below and to its own acceptance, and does not turn the whole file into one order. Do not reopen the already accepted parts; first reconcile the current source and the saved receipts of exactly the chosen owner.

**Applicable risks LEARN/STATE:** Keep the assigned lesson/RowId and before→factor→after against the independent gold; margin/hash/update do not replace the correct answer. The positive control holds the earlier correct answer, the negative one shows a lost/unacquired row; gained/lost TRAIN and EXAM separately. Check the full typed learned payload and the applicable RNG/tokenizer/index/maps, the state directly after the intervention and a separate fresh-load only through the assigned API. The positive old answer is kept; an external mutation/a foreign identity must be detected. Count/hash by themselves do not prove a restoration.

**What is expected from the test.** Use the data of this ID and the ordinary path named in its current row. The initial evidence is preserved. Open the additional diagnostics from the former plan at a concrete divergence. For a training result write down what was before the lesson and what came after. Call a technical check of a format or of a route exactly that.

**The check by the executor.** Build the affected project and perform the assigned small scenario on your own build. State the called method, the input and the actual result. For trained behaviour compare the meaning of the answer and of the chosen receiver. For a resource measure the named value over the same call. If the check fails, save the input, the expectation and the error. The executor can repair a defect of the test by an independent criterion and repeat this check. A fingerprint is needed when the provenance of a file or of a build is analysed. Wait for the started check to finish. Then move on by the current queue. The right to perform the transfer is determined by the assignment in force.
<!-- EXECUTOR-CONTEXT-120:END -->


<!-- BEGIN audit-91-applicability -->
## Addition of 28.10: the actual output and the provenance of the readings

Check the reading of exactly the memory changed by the assigned Train, with real keys and payload up to the consumer and after the restore. The lawful kNN retrieval is preserved; it is forbidden to substitute the gold/the archive oracle for the current search in the trained memory. A separate PASS of the structure or a constant counter does not prove this consumer or new updates.

For FIX-SVD the original data, doses, model, domain area and the owner's oracle are kept. This is an addressed condition of a future acceptance, not evidence of an already passed check and not a new run. The source of the error and the exact repairs are in [91/92](../fixes-based-on-experiments/92-positive-transfer-followup-plan-2026-10-28.md).
<!-- END audit-91-applicability -->


<!-- BEGIN audit-84-applicability -->
## Clarification of the execution by the audit P02/P08/P09

Save the row-by-row outcomes and the independent gold of the chosen domain together with the final share. The same overall accuracy can hide the loss of a former lesson and an accidental gain of another row; a change of scorer/support does not by itself prove training. For this card confirm the assigned Train and the reading of its result by a real consumer; strengthen the existing check with the saved learned state instead of duplicating an artificial test.

Applicability: FIX-SVD. The ground and the addressed checks: [plan 85](../fixes-based-on-experiments/85-reporting-sampling-cache-repair-plan-2026-10-27.md), [common contract 03](../fixes-based-on-experiments/03-test-and-execution-contract.md). This is a strengthening of the setup, not a claim that a defect exists in every given source, and not a new launch. The original experiment/budget/admission status are kept; continuing a skipped stage uses the same trained state, a new standalone program must contain the assigned real training. On STOP/NEXT follow the user's direct instruction, do not continue the former task.
<!-- END audit-84-applicability -->


<!-- BEGIN audit-87-applicability -->
## Acceptance and the state of training: the audit of 28 October

The panel must preserve the exact set of unique RowId, Kind and gold. The counterexample of P05: [T1,T2]→[T1,T1] has the same size, but hides a lost lesson. The counterexample of P11: 2/4→2/4 hides an E1 gain and an E2 loss; count the constant-answer baseline separately. 1→0 after real training remains a valid regression. A shift of the weights does not by itself qualify the result, PARTIAL and a zero assigned Train do not close the training goal.

Applicability: FIX-SVD. Report control: the exact panel, a real training stage, a terminal completion and the performed mandatory checks are separate fields; the success of one axis does not equal the overall admission. The requirements of [plan 88](../fixes-based-on-experiments/88-gradient-warmup-transfer-repair-plan-2026-10-28.md) are added to the original recipe, do not change the historical results and do not assign a repetition of the training. The checks of a saved receipt use the raw of the already performed training; a new standalone program must contain the assigned Train. If a new call of the model is needed, first assign the full budget explicitly, and do not hide it in the diagnostics. This is a preventive applicability, not an established defect of every given source. STOP/NEXT and the waiting for the original process handle from the card are preserved.
<!-- END audit-87-applicability -->

**Reconciliation with the current native repair, 27 October 2026.** FIX-SVD already uses the common [FitFixedTraining](C:/Projects/llm_mvp_core/34.Experiments/Experiments/E10SvdPmiEmbedding.cs:33): Run calls it on line 109 and ArgmaxDirected on 117; the directed reader binds SourceFactors and TargetFactors on 220–221. Therefore the section "Native tests and compatibility" below describes the original assignment and the remaining criteria, not a repeated extraction of core or a repeated implementation of R3. The source defect itself is closed in a narrow area; new tests were not run here.

The oracle of directed reading must reject the replacement of R by L on the same already trained asymmetric PPMI and keep the wait controls; repeating the factorization for an assertion is not needed. Source-source similarity is a separate former contract. 4 factor fits/2 reference fits/30 queries of the original assignment are not extended. This is training of counters and factorization with its own seed, without AdamW; the saved factors/PPMI must not be declared a native checkpoint restore. The additional 120 024 allocated bytes and the doubling of the retained factors stay a regression: the correct formula by itself does not give the exception P1-L and does not qualify the general resource transfer. FIX-HCL in this file is a historical addition to the current [owner53](../fixes-based-on-experiments/53-hierarchical-local-history.md).

Date: 23.10.2026. New candidates FIX-HCL and FIX-SVD. The [common contract 02](02-native-transfer-and-test-repair.md) is mandatory. The priority is high because of the strength of the explanation and the measurement of quality, but the recipients are in the existing project `34.Experiments`. This is **not proof** that precisely these classes now execute RP01 or choose the subject domain. Their transfer into another production learner without a traced consumer is not assigned.

## FIX-HCL — a local number is meaningful only in its own cluster

<!-- OWNER-CONTEXT-120 --> **Self-check of the chosen section:** LEARN/STATE by contract 120 in the entry of the file; this row's own source/caller/data/dose and negative+positive are obligatory. Do not reopen an old completed result; on a failure keep input/expected/actual/stack+SHA, do not change the oracle for the sake of green. Examples of another owner do not add checks or Train to this section.

Ground [HIERARCHICAL-LOCAL-HISTORY-01](../../../../experiments-v2/RP01-MICRO/HCL01/results/attempt-0001/report.md), [metrics](../../../../experiments-v2/RP01-MICRO/HCL01/results/attempt-0001/metrics.json), [predictions](../../../../experiments-v2/RP01-MICRO/HCL01/results/attempt-0001/predictions.jsonl). Topic: orchestration, transitions of synthetic check/save events; recipients: cluster and within-cluster BigramMarkov. Native counts are trained; not neural DPO.

On 16 queries A6→10, B6→16; cross-cluster after6/12→12/12; 4same-cluster controls are kept. A permutation of local IDs changes 12 of 16 answers of A, none of B. The trained table hashes A/B are equal for each order. The absence of history of the target cluster was not checked in the historical panel: 0 triggers out of 128. The fit allocation matched; the additional small history-map and the time are not proven as improvements.

In [E05HierarchicalPrediction.cs:108–147](../../../../34.Experiments/Experiments/E05HierarchicalPrediction.cs) the within learner is trained on the filtered subsequence of **its own** cluster, while reader139–140 feeds the local ID of the current token from another cluster. Correction: before reading the next target update `lastObservedLocal[curCluster]` from the current observed token; the query to within[predCluster] gets the last observation of **predCluster**. On an independent sequence clear the history; do not carry over the history from another EXAM row or from the next gold token. If there is no history of the target, keep the former explicit fallback local0; record the no-history count. Do not substitute another cluster's curLocal. The cluster choice, counters and tie order stay as before.

Evidence basis: the local vocabulary defines the pair (cluster,localId), not a global localId. Renumbering one cluster must consistently permute its table and the query, keeping the semantic answer. Passing a number from another space does not have this invariance. HCL checked this on canonical/permuted variants and showed that the sum 10/16 hid different wrong queries. The invariance does not prove the correctness of kMeans or generalization to new topics.

### Native test without a copied learner

File `Tests/ExperimentFixes/HierarchicalLocalHistoryTransferTests.cs`; fixture HierarchicalLocalHistory01 gets [train.json](../../../../experiments-v2/RP01-MICRO/HCL01/train.json) and [exam.json](../../../../experiments-v2/RP01-MICRO/HCL01/exam.json) byte by byte. A vocabulary of 7 events, a fixed cluster-members correspondence, 152after tokens, 16query histories. Canonical and permuted use the same semantic labels; gold is separate. Do not launch kMeans/BPE for this micro-test.

Concrete access to the native computation is needed: in the same E05 file extract the existing blocks 108–123 and 125–149 into the reusable `FitWithinClusterState` and `EvaluateFixedPanel`; the main Run must call them. These are **planned methods**, not an existing API. The seam signature accepts train tokens, tokenToCluster, ordered clusterMembers and observed histories; gold goes only to the scorer. Cluster counts, local counts and predictions are returned as a read-only result. In the common baseline preparation only this mechanical extraction is admissible, without a change of formulas/curLocal/fallback. Record it as a separate refactor diff and compare its statements/callers with the current code; A is captured **after the same seam**, before the change of the history reader. The test does not contain an alternative implementation of Bigram/reader; B changes only the reader inside the native E05. This is an explicit exception to the tests-only common harness02, not a permission "to repair along the way" the algorithm before A.

Matrix of the original experiment: arm×2member orders×2stages=8 conditions; before fit2native Train, after fit4native Train per condition/order. In total 24native Train, 128exam queries, 128cluster Predict+80within Predict=208. The old A/B model fits are not repeated for each assertion. State snapshots/count tables are kept in the output; with no native restore, repeated assertions read receipts and do not launch a fit. Compare 4/4controls, directions 6/6, after10→16, semantic permutation equality4/16→16/16; do not count a non-numeric success of Run as proof of training.

For a future analysis of failures the address is [Tests/ExperimentsTests.cs:353–390](../../../../Tests/ExperimentsTests.cs): `E05_Run_WithSufficientTokens_Succeeds`, `E05_Run_BaselineAndEnhancedAccuracy_AreInValidRange`, `E05_Run_NotesContainKValue`, `E05_Run_TooFewTokens_Fails`, `E05_Run_SmallVocab_FailsVocabSizeGuard`. Do not change their guard/range expected values and do not launch large Runs for a micro factor; the first 3 are a separate integration smoke with an explicitly chosen full E05 scope, not part of the 24fits. After B two failure guards are assigned. TooFewTokens refuses before training. SmallVocab gets RepeatingPattern(5,300), and the native Run first makes a flat Bigram Train on 240 tokens and 59 Predict and only then refuses at seenCount<50 (E05:35–52). This guard adds 1 Train/59 Predict outside A/B; together with the main capture 25 Train/267 Predict. Do not call it a check with zero expense and do not move the guard within the history factor.

## FIX-SVD — a directed transition requires the right side of the decomposition

<!-- OWNER-CONTEXT-120 --> **Self-check of the chosen section:** LEARN/STATE by contract 120 in the entry of the file; this row's own source/caller/data/dose and negative+positive are obligatory. Do not reopen an old completed result; on a failure keep input/expected/actual/stack+SHA, do not change the oracle for the sake of green. Examples of another owner do not add checks or Train to this section.

Ground [SVD-DIRECTED-TARGET-01](../../../../experiments-v2/RP01-MICRO/SVD01/results/attempt-0001/report.md), [metrics](../../../../experiments-v2/RP01-MICRO/SVD01/results/attempt-0001/metrics.json), [native-copy.diff](../../../../experiments-v2/RP01-MICRO/SVD01/results/attempt-0001/native-copy.diff). Topic: orchestration, directed events receive→validate→persist; learner: counts→PPMI→power iteration factorization. A3/5→2/5, B3/5→5/5; directed after0/3→3/3, wait controls2/2. A random tie on a zero row before training is not counted as a learned transition. The native count reference after training is 5/5.

The historical baseline [E10SvdPmiEmbedding.cs](../../../../34.Experiments/Experiments/E10SvdPmiEmbedding.cs) computed u and v, but kept only L=u√σ and read dot(L[source],L[candidate]). After R3 SourceFactors=L and TargetFactors=R=v√σ are already kept. The directed consumer uses L[source]·R[candidate], and the separately named ArgmaxSourceSimilarity keeps the former meaning of similarity. The current Run on line 117 explicitly chooses the directed score; a repeated implementation of this change is not assigned.

Mathematics: M≈UΣVᵀ=(U√Σ)(V√Σ)ᵀ=LRᵀ. LLᵀ is symmetric, so in general it cannot represent an asymmetric transition matrix M. For any symmetric S: ||M−S||F≥||M−Mᵀ||F/2, since the antisymmetric part is orthogonal to the symmetric one. In raw after max asymmetry2.58436, Frobenius asymmetry6.32742; the actual error source-source6.327445, source-target2.0012·10⁻¹⁵. This is a mathematical support of the **directed** reader, not proof of the quality of embeddings for similarity kNN. The parameters vocab500/rank30/iterations10/seed42, PPMI, deflation and the strict tie `>` remain.

Price: an additional double[500×30] = 120,000payload bytes; allocation+120,024, retained120,000→240,000. The time of one pair is not a causal conclusion. This is a conscious trade of memory for the correctness of direction.

### Native tests and compatibility

File `SvdDirectedTargetTransferTests.cs`, fixture SvdDirectedTarget01 from [train.json](../../../../experiments-v2/RP01-MICRO/SVD01/train.json)/[exam.json](../../../../experiments-v2/RP01-MICRO/SVD01/exam.json); 600before/2400after tokens, 5queries. Do not apply an additional 80/20 split, clamp or BPE on top of the fixture. The common native `FitFixedTraining` and `EvaluateFixedPanel` are already introduced; Run uses the same core and keeps the former split of the full input. When finishing the remaining tests use these native methods and the separately named source-source/directed readers, without a second copy of counts→PPMI→TruncatedSvd and without a repeated product patch. The historical baseline was source-source, the candidate is directed; A/B gold is not taken from the current reader. Both modes are named explicitly and are not chosen by gold.

Per pair 4factor fits (before/after of each arm), 2reference Bigram fits only in A and reutilized reference receipts in B; 20factor queries+10reference queries. Keep factors, PPMI, count tables, predictions and costs. Compare on the ready arrays: source factorsA=B, 2wait correct, directed0→3/3, after5/5; Frobenius errors and a tolerance relative to ||M||F/machine precision, not a string match of a rounded number. Do not train the matrices for an additional arbitrary task.

A search in the existing Tests did not find a separate E10 test that checks the direction: this is a coverage gap, not a confirmed red test. The new assertions do not replace the old range checks of ExperimentsTests. If the return shape of the private TruncatedSvd changes, update only the native Run/caller and the new fixed-panel seam; do not make a blanket replace of dot in the whole repository. Symmetric similarity is kept as a compatibility contract on the already computed SourceFactors.

## The E2E boundary and the order

Both corrections have priority because of an explainable lost training signal. But their semantic model of events does not equal the subject selector of the [old 20](../fixes-based-on-experiments/20-prompt-domain-e2e.md). Do not create a mapping "cluster0=translation" or "SVD component=documentation". As long as there is no confirmed product consumer, these IDs repair existing34 and its test coverage. They may separately check the downstream plan of actions **after** the chosen domain; this package does not propose joining them with the outer dispatch as a new algorithm.
