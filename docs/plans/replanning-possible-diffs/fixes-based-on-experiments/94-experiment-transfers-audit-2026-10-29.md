# 94. Audit of the execution of the transfers and experiments — 29 October 2026

## The decision

**The latest results must not be combined into the statement "the transfer of the experiments is completed".** In the main code three concrete residual defects/violations of a contract are confirmed: the choice of an excluded token in the upper tail of the distribution; an omitted clearing of the cache on a successful restore of the same DPO trainer; the handing out of mutable arrays of a trained KNN example. In addition, the recipe for the protection of HNSW from pruning assigned data on which the needed branch is unreachable.

At the same time the fresh reports are substantially more careful than the early ones. They usually already separate the fact of execution, the training, the preservation and the admission of a transfer. A recalculation of the available answers of P16–P22 confirmed the recorded numbers. Therefore the repair consists of addressed code changes, of missing checks and of an update of the cards; repeated training of all the experiments is not required.

The detailed order of the repair is in [95](repair-plan-experiment-transfers-2026-10-29.md). The applicability of the new requirements to all 62 active IDs / 56 owners is in [96](card-hardening-coverage-2026-10-29.md). That matrix is a check of applicability and not a statement about 62 independent runs.

## The versions checked and the way of checking

| Source | Pinned version | Depth of this check |
|---|---|---|
| llm_mvp_core, codex/dpo-implementation | `0c0228cdf5b1d0348b173c87f9e999b0af13253c` | The main sampler, DPO cache/restore, TransformerEmbedding KNN ownership, the corresponding tests; the present consumer gaps and the warmup; the cards and the latest results P01–P22 |
| xiigen-planning, llm_plan3 | `3b7537c267e45002ebab4f44845fe4ce92f204f9` | The possibleDifs catalogue, the README and five current bridges of 27–28 October; the link with the canonical core program |
| Results P14–P22 | The same core SHA | The runner, the applicable experimental copies/adapters, the raw metrics and the reports |
| Results P01–P13 | The same core SHA | The reports, the latest recovery of P01/P02, the separate qualification of P05; this is not a full new review of every early runner |

**Freshly performed here:** the reading of the pinned sources; a comparison of the requirements, the product code and the checks; a recalculation of 254 rows actual/gold and of 45 summary fields of P16–P22; an independent numeric FP32 counterexample of the sampler; a check of whether the plans are current. All 299 comparisons of the recorded fields agreed. They are not 299 tests of the product.

**Limit:** .NET and PowerShell are absent in this environment. A new build, native tests, model generation and training were not performed here. The binary trained states were not materialized; part of the GitHub files is served as a Git LFS pointer. Therefore "the native regression passed", "all the snapshots are restored" and "all 558 possibleDifs documents were rechecked" are not claimed. For P22 the comparison stream/graph was recalculated from the available metrics.json; the LFS pointer of comparison.json was not taken for its contents.

The project skills of architecture, planning, plan and code review, experiment-design, test-integrity, claim-verification, prompt-patch-authoring, human-readable-architecture-audit and output-readability-gate were applied. Of the very large skills the applicable sections were read. Old requirements of separate tasks of others were not turned into new tasks for this audit. The main code, the historical results and the remote branches were not changed by this work; new and clarified documents were prepared for application.

## 1. The token sampler can return an excluded token

**A new finding; the priority is high because of the violated contract; the probability of hitting the numeric tail is small.** The correction of the lower boundary `r=0` is already done correctly. But after the loop that sums the probabilities, the fallback path still returns the last number of the vocabulary. If the FP32 probabilities give a sum slightly less than one, an admissible `r<1` may turn out to be above the sum. The last number may have a zero probability after top-k/top-p.

A numeric counterexample on the saved logits of row T1 of the eighth experiment with temperature=1, topK=2, topP=1:

| Quantity | Independent FP32 recalculation |
|---|---:|
| Permitted token numbers | 43 and 45 |
| Sum of the probabilities after the FP32 rounding | 0.9999999552965164 |
| Admissible random value | 0.9999999999999999 |
| Number returned by the fallback path | 255 |
| Its probability | 0 |

A simple separate example of logits `[2,0,-5]`, topK=2 gives the sum 0.9999999478459358 and the same class of error: the excluded third token is chosen. On the saved row E1 a departure from the admissible set was reproduced as well. This is an independent repetition of the arithmetic from the source and not a launch of C#; the differences of MathF between platforms remain for a native regression.

Why the tests missed it: they protect the lower zero, the inner boundaries and a grid of the middles of the intervals. The upper remainder after the last positive mass is not checked. For 4096 points the last middle is far from a tail of the order of 10⁻⁸; the absence of a forbidden token on the grid does not prove that such a token is impossible.

The repair: choose by the actual positive finite sum of the probabilities, keeping the strict comparison of half-open intervals; the safety return is only the last positive candidate. A zero, negative or non-numeric mass must give a definite refusal. Mandatory checks: a near-one draw, a masked last vocabulary ID, sums slightly less/more than one, the former r=0 and the exact inner boundaries. The policy of the change of RNG draws and resources is recorded separately. No new training is needed for the reproduction.

Sources: [the choice of the token](https://github.com/lubochka/llm_mvp_core/blob/0c0228cdf5b1d0348b173c87f9e999b0af13253c/09.Inference/Sampler.cs#L113); [FP32 softmax](https://github.com/lubochka/llm_mvp_core/blob/0c0228cdf5b1d0348b173c87f9e999b0af13253c/00.TensorCore/Core/TensorOps.cs#L941); [the CDF boundaries in the tests](https://github.com/lubochka/llm_mvp_core/blob/0c0228cdf5b1d0348b173c87f9e999b0af13253c/Tests/SamplerTests.cs#L141); [the check of the composition](https://github.com/lubochka/llm_mvp_core/blob/0c0228cdf5b1d0348b173c87f9e999b0af13253c/Tests/ExperimentFixes/P08SamplerCompositionTests.cs#L239). The local evidence in the package: `evidence/sampler-tail-result.json` and an independent checking script.

## 2. A successful restore bypasses the clearing of the warmed DPO cache

**A new finding, medium priority, a violation of the assigned lifecycle.** The card on the reuse of the scores of the frozen reference requires clearing the cache when a continuation is restored and then turning to the reference again. In `TryRestoreContinuationState` a successful import of RNG/AdamW immediately returns true. The clearing exists in the rollback helper and on a publication error, but is absent on the successful branch.

This is not a proof of spoiled reference scores: with the same frozen reference the cached numbers may remain correct. Something else is proven: the promised cold start of the derived cache after a restore is not honoured, and the counters/the resource comparison may depend on the history of the same object.

The correct check uses one trainer: the first step fills the cache; the second confirms a hit; the same object accepts a permitted proof-bearing snapshot; the third step of the same pairs must again make a reference Forward. Creating a new trainer after the restore is not sufficient: its cache is empty anyway. The ordinary admission and proof must be kept, and not switched off for the test.

The addressed repair is the successful restore branch and a regression of the existing owner. A refusal of the proof before any mutation preserves the former state; a rollback after a started mutation is considered separately. "Always clear" must not be spread blindly to all the immutable caches of the project.

Sources: [the contract of the cache restore](https://github.com/lubochka/llm_mvp_core/blob/0c0228cdf5b1d0348b173c87f9e999b0af13253c/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/13-dpo-reference-cache.md#L85); [the successful restore and the rollback](https://github.com/lubochka/llm_mvp_core/blob/0c0228cdf5b1d0348b173c87f9e999b0af13253c/11.DPO/DpoTrainer.cs#L605); [the present checks of the cache](https://github.com/lubochka/llm_mvp_core/blob/0c0228cdf5b1d0348b173c87f9e999b0af13253c/Tests/DpoReferenceScoreCacheTests.cs).

## 3. The protection of one KNN does not protect the arrays of a neighbouring KNN recipient

**A new finding, high priority for the in-process boundary of ownership.** `TransformerEmbeddingKnnLogicalUnit<TOutput>` saves the original training example, and in an answer returns the same `PredicateIds` and `DomainTags`. `LogicalUnitResult` is a record with arrays; the constructor does not copy them. A caller can change an array of the first answer, after which the next answer of the same learned example changes without a Train. At the input the same mutation of the original array after the training is possible.

`WithCandidatePrinciples` shares this memory between the ordinary and the ranking representations. Therefore the freezing of catalogue/descriptor does not close the boundary of the result. In the real consumers checked, Output has the type string: its change is not claimed here. For a generic mutable Output a separate policy for the concrete types that are really supported is required, and not a promise of a universal JSON deep clone.

This is a different class than the participant of the experiment with Output snapshots (P19). Its PRIMARY honestly checked only the input DTO/List; the other sub-items of P19 already exist. The error of the transfer is an incomplete map of the recipients, not the absence of any card about egress at all.

The repair for the current string path: owned copies of the metadata arrays on acceptance and independent copies on handing out; an explicit handling of malformed/null fields before the memory is published. Check an input mutation and a returned-result mutation on the same object, then the native and the ranked view without a repair-Train. The expected tags/predicates and the chosen example ID are taken from an independent saved reference.

Sources: [the acceptance and the handing out of a KNN example](https://github.com/lubochka/llm_mvp_core/blob/0c0228cdf5b1d0348b173c87f9e999b0af13253c/18.CapabilityTraining/LlmIngredientLogicalUnits.cs#L139); [the type of the returned result](https://github.com/lubochka/llm_mvp_core/blob/0c0228cdf5b1d0348b173c87f9e999b0af13253c/00.Core/LogicalContracts.cs#L80); [the owner of the domain KNN transfer](https://github.com/lubochka/llm_mvp_core/blob/0c0228cdf5b1d0348b173c87f9e999b0af13253c/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/74-knn-domain-constructor-transfer.md).

## 4. The experiment on the protection of edges could not activate its own factor

**A new proven error of the recipe; the report already honestly leaves the hypothesis open.** Eight different nodes have at most seven neighbours. With m=8 the pruning of level 0 is called only when the number of neighbours is greater than 16. Thus the combination N=8/m=8 excludes the pruning under study. The wording "a gain is not guaranteed" in the old passport is too weak: the branch is unreachable.

The necessary condition:

`N − 1 > 2m`, that is `N ≥ 2m + 2`.

It is not sufficient: the geometry and the order of adding must really lead to the removal of the needed edge. The raw records: degree7, reverse-prune0, prevented-removal0. The registration of seven protected edges does not equal seven prevented removals. The result 12/12 in both arms confirms the training on this set but does not check the benefit or the uselessness of the protection.

The correct next work is a cheap check of reachability on the former trained vectors, separately from new training. The assigned contrast m=2/N=8/seed42/the same order makes the pruning possible; real counters of pruning and of prevented removal are needed. If they are zero, the question remains unchecked; seeds must not be tried until a beautiful answer comes. Such a zero-Train control is a preparation/a regression, not an independent new experiment of training.

The original result and its interpretation are preserved. The raw `NOT_SUPPORTED` must not become the active conclusion again when the correction `OPEN_TRIGGER_ABSENT` is present; the reader links both files.

Sources: [the passport of the graph protection](https://github.com/lubochka/llm_mvp_core/blob/0c0228cdf5b1d0348b173c87f9e999b0af13253c/docs/plans/replanning-possible-diffs/experimets/cards/P20-hnsw-reachability.md); [the condition of reverse pruning](https://github.com/lubochka/llm_mvp_core/blob/0c0228cdf5b1d0348b173c87f9e999b0af13253c/06.VectorSearch/HnswIndex.cs#L77); [the raw observations of P20](https://github.com/lubochka/llm_mvp_core/blob/0c0228cdf5b1d0348b173c87f9e999b0af13253c/experiments-v2/RP01-MICRO/P2001/results/attempt-0001/metrics.json); [the current interpretation of P20](https://github.com/lubochka/llm_mvp_core/blob/0c0228cdf5b1d0348b173c87f9e999b0af13253c/experiments-v2/RP01-MICRO/P2001/results/attempt-0001/interpretation.json).

## 5. The admission of correct data must go through the protection when it is switched on

In the shape preflight experiment (P21) the eight correct Add were executed before the new guard was switched on. Guard B was switched on before the malformed63d Add; after the refusal the old memory kept 12/12. This is a useful result, but reject-all would give the same observations: forbidding any new Add also preserves the old memory.

The report itself acknowledges the absence of a valid Add with the guard ON. Before the transfer a positive control through the same switched-on branch is needed: a valid 64d Add with a unique ID pinned in advance and a corresponding output mapping, then an ordinary answer of the Unit and an independent check of the new mapping. The invalid and the valid control use independent copies of one S0. The number of nodes, the IDs, the graph/RNG delta and the actual output are compared separately. For an index-only test the valid Add must be present in the Search result set; for the Unit the contract of the output mapping is observed at the same time. With a duplicate vector a correct answer from the old ID does not prove the reading of the new ID; the exact boundary and Search(topK:9) are assigned in plan 95.

A in the original experiment successfully added the damaged ninth record, and only the further requests gave 12 API failures. So a mid-Add exception/rollback was not tested. The finite check in the B source likewise does not turn into a proven NaN/Inf protection without a corresponding scenario.

Source: [the positive result and the limitations of P21](https://github.com/lubochka/llm_mvp_core/blob/0c0228cdf5b1d0348b173c87f9e999b0af13253c/experiments-v2/RP01-MICRO/P2101/results/attempt-0001/report.md); [the experimental preflight](https://github.com/lubochka/llm_mvp_core/blob/0c0228cdf5b1d0348b173c87f9e999b0af13253c/experiments-v2/RP01-MICRO/P2101/src/HnswIndex.cs). This is a limitation known to the report, turned into a concrete acceptance, and not an accusation of wrong numbers.

## 6. The RNG adapter, the current product and the build that was executed are different identities

The passport of the experiment on the continuation of the RNG (P22) calls C the native legacy Save/Load. The actual experiment uses a common SplitMix64 seed42: A is continuous, B restores the cursor, C resets it. The report discloses this. A/B really reproduced the stream and the graph; A/C differ. The vectors are identical for all, and the correct answers after the addition of new lessons are 12/12 for all.

Consequently, a local mechanism of reproducibility of the common adapter is confirmed. The behaviour of the shared System.Random of the original product, the interaction of two indexes and the migration of a saved native RNG are not proven by this. The card is corrected so that "native" does not return into the next assignment through the old passport.

There is a separate gap in the reproducibility of the evidence. Entry saves the parent HEAD before the appearance of the new runner, the time/PID/exit and the name of the DLL, but not the pre-launch hashes of the new Program/src/csproj and of the DLL actually launched. This does not prove that the results are false. It means a weaker link source→build→run. For future cards the source-snapshot/build-binding approach, already found in the project, is applied; for the old experiment a proof of which bytes were executed cannot be created retroactively. Repeated training for the sake of a signature is not required.

Sources: [the old RNG passport](https://github.com/lubochka/llm_mvp_core/blob/0c0228cdf5b1d0348b173c87f9e999b0af13253c/docs/plans/replanning-possible-diffs/experimets/cards/P22-hnsw-rng-continuation.md); [the actual RNG contrast](https://github.com/lubochka/llm_mvp_core/blob/0c0228cdf5b1d0348b173c87f9e999b0af13253c/experiments-v2/RP01-MICRO/P2201/results/attempt-0001/report.md); [entry and build/run receipts](https://github.com/lubochka/llm_mvp_core/blob/0c0228cdf5b1d0348b173c87f9e999b0af13253c/experiments-v2/RP01-MICRO/P2201/Run-Experiment.ps1). The positive technical benefit of saving the RNG is not cancelled by the absence of an accuracy gain.

## 7. What is already corrected and what remains open

| Topic | The current conclusion from the pinned source |
|---|---|
| A zero random value chose a zero mass | The lower CDF boundary is corrected; do not reopen it in place of the new upper tail |
| TopK used to exclude TopP | The sequential composition is already in the native Sampler. The general transfer of P08 is still limited by the allocations; the check of the present native sampler with the actual logits of the restored S1 remains a separate one |
| P08 test uses carrier logits | The test passes saved logits to the sampler instead of those obtained from the carrier. This is the already described remainder R30-S1, not a new discovery; the present single learned-model→native-sampler chain is not yet closed |
| P09 empty-cache | The learned empty-prefill is checked by published materials; the learned nonempty/chunked path remains the assigned check R30-C1 |
| P05 qualification writer | The current builder has duplicate-ID, Kind/gold/set checks, terminal and required-update checks. Do not assign the old R29-Q1/Q2 again as absent code. The training goal of a full answer under P05Q01 remains open: 400 SFT, 0/6 |
| KDP descriptor mutation | The protection of the accepted catalogue/descriptor is already entered. The new finding concerns the example/result arrays of another layer |
| KDP configured restore | An explicit refusal of the capture with an unsupported catalogue is a useful protection; the full configured restore, the historical exact-answer oracle and the ProductHost chain remain open |
| DPO cache RNG equality | The comparison of snapshots through ToString remains the former known gap. The new finding on the successful restore does not replace it |
| The first SFT step of the warmup | In the present Trainer LR(0) is still computed after Forward/Backward and is rejected as 0. The repair from 88 remains current; all the scheduler steps must not be shifted and AdamW400 must not be changed to fresh0 |

Sources: [the previous clarified audit](https://github.com/lubochka/llm_mvp_core/blob/0c0228cdf5b1d0348b173c87f9e999b0af13253c/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/91-positive-transfer-followup-audit-2026-10-28.md); [the consumer checks already assigned](https://github.com/lubochka/llm_mvp_core/blob/0c0228cdf5b1d0348b173c87f9e999b0af13253c/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/92-positive-transfer-followup-plan-2026-10-28.md); [the current qualifier](https://github.com/lubochka/llm_mvp_core/blob/0c0228cdf5b1d0348b173c87f9e999b0af13253c/experiments-v2/RP01-MICRO/P0501/src/P0501LearningQualificationReport.cs#L306); [its negative controls](https://github.com/lubochka/llm_mvp_core/blob/0c0228cdf5b1d0348b173c87f9e999b0af13253c/Tests/P0501LearningQualificationReportTests.cs); [the first warmup step that was not transferred](https://github.com/lubochka/llm_mvp_core/blob/0c0228cdf5b1d0348b173c87f9e999b0af13253c/04.TrainingLoop/Trainer.cs#L118). Here "is in the source" is not renamed into a fresh native PASS.

## 8. Exact conclusions about the fresh results

The benefit of preserving answers and of reproducibility is recognized separately from a new improvement of the training algorithm. The retention of what was learned after an error of the caller is an independent useful result. The resource deteriorations and the unchecked boundaries remain beside it.

| Experiment | Confirmed observation | What follows from it |
|---|---|---|
| Replay of an old lesson (P15) | T1 logP is better by 0.0077442 nat; T2/E2 are worse; both arms 2/4; training allocations+10.714% | A local tradeoff; B gets fewer new T2, therefore the doses on the new material are not equal |
| Order/roles (P16) | Both arms 12/12, the opposite rows already differed in A | On this set an additional benefit of the new feature is not shown; the training of both arms is real |
| Full recoding (P17) | Old TRAIN6/8→8/8; EXAM4/4 and the new lesson 1/1 in both | An invariant is protected that the present native Train already implements; A is a deliberately stale counterfactual |
| Incompatible query (P18) | B explicitly rejects 63d; the valid panel is 12/12 in both | A correct refusal; no gain of accuracy and no full schema identity is proven |
| Input snapshot of Output (P19) | After a caller mutation A9/12, B12/12 | A positive protection of the input DTO/List. The outgoing mutation and the neighbouring KNN are still separate |
| Graph protection (P20) |12/12 in both; pruning0/prevented0| There is a training result, the protection factor was not tested |
| Shape preflight Add (P21) |A12 API errors, B12/12| Protection of the memory from a malformed ingress; valid-acceptance/rollback are not yet closed |
| RNG continuation (P22) |Stream/graph A=B, A≠C; all 12/12| The reproducibility of the adapter is positive; the quality of B against C did not grow |

In P17 "+145%" is **the allocated bytes of the rebuild stage**, 26 944→66 128 (+145.427553%). The rebuild time grew 0.9291→1.114 ms (+19.900979%). The full TrainingResources window shows allocations651 392→572 504 (−12.110680%) and wall89.9546→57.5792 ms. These are different measurements; the fixed A→B/JIT does not allow a causal speedup to be declared on any one beautiful percentage. Source: [the resource windows of P17](https://github.com/lubochka/llm_mvp_core/blob/0c0228cdf5b1d0348b173c87f9e999b0af13253c/experiments-v2/RP01-MICRO/P1701/results/attempt-0001/metrics.json).

## 9. Why the errors repeat and what is changed in the cards

The common weak point: **a broad promise is closed by a narrow observation**. The protection of one boundary is called the preservation of the whole object; a positive training result of both arms is ascribed to the factor; sizes/counters replace the actual response; a match of two separate halves of a path replaces one end-to-end chain.

```mermaid
flowchart TD
    A["Saved trained state"] --> B["The same real recipient"]
    B --> C["The assigned intervention"]
    C --> D{"Did the branch being changed fire?"}
    D -->|"No"| E["The hypothesis is not yet checked"]
    D -->|"Yes"| F["The ordinary answer and the state after"]
    F --> G["Comparison with an independent reference"]
    G --> H["Benefit, losses and resources separately"]
```

The example of the graph protection: the nodes are trained but the pruning condition is false — a transition to "the hypothesis is not yet checked", even if 12/12 is right. The example of metadata: the array handed out to the caller changes, the ordinary repeated answer of the same owner must stay as before; a repeated Train between the intervention and the reading is forbidden.

The strengthenings are in the live common contracts 02/03/04/90, in the addressed owner cards, in the updated P01–P22 and in the future P23–P25. They contain concrete good/bad examples, the sources of the state, true/false controls and the limit of the result. The full map of applicability is 96. The queue of the new experiments remains Q024/P23 on the slice checked; the queue of the repair in 95 does not turn old recorded attempts into repeated tasks.

A discrepancy of the documents is corrected separately: in 18 of the 22 main PRIMARY passports the old status DESIGNED/SHALL_IMPLEMENT was kept despite a recorded result. Some of these cards already had current result notes: a conflict of statuses was found, and not a complete absence of results in 18 cards. For the early P01/P02 the late continuation repairs are taken into account, for P05 — the unsuccessful qualification P05Q01. possibleDifs preserves the origin of the hypotheses and leads to one current core index and does not produce a second queue.

## 10. Suspicions checked that did not become findings

The unusual path `fixes-based-on-experimentsperiments` really exists and contains the corresponding 41/51/53/55 files. The nine links of the registry to it are not typos. A renaming by outward appearance would be an error. Also, the absence of a binary payload with a Git LFS pointer does not prove the loss of the file; it limits the way of checking in this environment.

## Appendix. Coverage of P01–P22

The column "limit" relates to the evidence and not to a ban on recognizing a local benefit.

| ID | What could be confirmed / is recorded by the latest result | Limit and admission |
|---|---|---|
| P01 | The initial SFT: rank8 retained both TRAIN against one in rank4; after the recovery 8 native DPO were executed, both 2/4 | 800 repeated SFT were needed because of absent moments; now the state is saved. Rank8 is better on T2, worse on E2; there is no broad superiority. The reports/recovery metrics were checked, not the whole runner |
| P02 | The full keyed AdamW/RNG handoff is corrected; A400→404, B400→404 SFT→408 DPO; a readback of 4 states without new updates | The answers 2/4 are unchanged; an identity-only recovery is not new training/not a new accuracy. The latest report/identity status was checked |
| P03 | The ablation: Backward0/896 changed values against 896/896 native, the loss path is real | A mechanistic check that backward is mandatory, not a speedup. The report was checked |
| P04 | A near rejected against an unrelated one: a valid negative comparison | A gain of a useful skill is not proven; do not integrate only because the DPO was executed. The report was checked |
| P05 | The old sum/mean effect is below the resolution; P05Q01 is really 400 SFT, the full output0/6 at all 20 control points | S1 is not qualified, A/B NOT_RUN/NOT_TESTED, the goal is OPEN. The hypothesis must not be called negative, nor LR/masking the cause, without a check |
| P06 | The permutation[-1,+1]/[+1,−1] does not change the weights/moments/answers with the same density | An insensitivity of the signed teaching signal is proven, not a quality of a correction of the signed mechanism. The report was checked |
| P07 | One real BPE merge destroys the scored answer position in a joint encoding; the native separate encoding preserves it | The correctness of the existing representation, not a new speedup/a new neural skill. The report was checked |
| P08 | The composed topK→topP changes the candidates; the late audit repair moved the reading to GenerateDetailed and measured the cost | The sign given out did not change, the sequential cost is higher. Do not repeat the old helper-only finding after the repair; root checks the transfer |
| P09 | On the learned state the empty-cache prefill matched the full Forward | Not a chunked/nonempty continuation proof; the cost of the cache is not a constant of RAM. The last repair is considered separately by root |
| P10 | The native DPO gradient on two coordinates matched the central finite differences | Two coordinates and a restore from fresh optimizer moments; not the full mathematical correctness of all the layers. The report was checked |
| P11 | The embedding backward reaches the named rows; the repeated-token scatter accumulation matched the oracle | The scope is one learned H64/one set of rows; not a global speedup. The report was checked |
| P12 | LR(0)=0 does not apply the first lesson; the corrected first learning rate carries out the updates | A concrete scheduler/Trainer contract; do not change all the scheduler formulas without a consumer map. The report was checked |
| P13 | The external materializer does not let NaN/Inf through to a mutation; the valid control learns | The inner VectorSignal seam did not get a full separate boundary proof; the outer guard does not prove an inner defense. The report was checked |
| P14 | Store/Prepare keep 2/2 side authors vs intentionally lossy A1/2; 2 native DPO updates | The native product already stores separate authors; accuracy2/4 without a gain, this is a confirmation of the current contract |
| P15 | Replay retained the T1 logP, 8 DPO updates in all | T2/E2 and the allocations are worse; the doses of new examples are different, the general transfer is HOLD |
| P16 | BPE/memory were trained, both 12/12; the geometry changed | The opposite pairs are already distinguishable in A(cosine≈.676), the bag collision was not reproduced; a benefit of B is not established |
| P17 | Reencode kept 8/8 old TRAIN against 6/8 | The native Train already does this; A is a counterfactual. The resource windows are separate |
| P18 | Explicit dimension rejection, the ordinary 12/12 are preserved | A contract of refusal, not an accuracy gain; not the whole identity/schema contract |
| P19 | Admission output snapshot12/12 against 9/12 after a caller mutation | Only P19.1; the other mutation channels are already described separately |
| P20 | Two real fits, 12/12 in both | The trigger is impossible with the assigned N8/m8; broad hypothesis OPEN, no product transfer |
| P21 | Shape preflight kept 12 answers instead of 12 API failures | There is no valid Add guard-ON control and no mid-Add rollback; the technical candidate is narrow |
| P22 | The RNG cursor preserves stream+graph A/B; after the new lessons 12/12 | A common SplitMix adapter; B/C quality delta0; the exact executed binary binding is not recorded |

The canonical receipts and the links for every row: [the current queue on the slice checked](https://github.com/lubochka/llm_mvp_core/blob/0c0228cdf5b1d0348b173c87f9e999b0af13253c/docs/plans/replanning-possible-diffs/experimets/cards/00-execution-index.md). The details of the depth of reading and the source URLs are saved in the attached `reviews/experiment-findings.md`.

The status of this package: the audit and the documentary repair are prepared; the changes of product code and the future native checks are still to be executed according to 95. The package does not raise historical HOLD and does not present a confirmation of one axis as the readiness of the whole product.
