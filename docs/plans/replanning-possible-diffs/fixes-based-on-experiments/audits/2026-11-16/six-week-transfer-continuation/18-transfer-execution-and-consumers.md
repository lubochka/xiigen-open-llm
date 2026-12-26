# Execution of transfers: history, real readers and the limits of the saved checks

Date: 16 November 2026, Asia/Jerusalem. Product slice: `c9a5723377d55c1dd49c17738b0a4dd06a61437d`; planning: `01459fc3a13ee2d4b4bade2fb401ab0415b7ab87`. Continuation of [stage 17](17-current-delta-and-transfer-focus.md), not a re-qualification of proven experiments.

## The main conclusion

After the finished previous audit `9d53ead05afe`, three commits and 43 changed files were added: one test source, two fixtures and 40 result files. **The product code was not changed in this delta.** The Wiki confidence check is finished; the former order to do it anew is outdated. The saved common composition of three recipients is accepted in its observed area. The real admission of the retained decision and the connection of the ordinary caller/lifecycle stay separate transfers.

The new reading found a wrong owner address in the current plan: Wiki 15→17 is labelled Q04, although its queue is **Q63 / FIX-WT / card 14**. Q04 is **FIX-MC / card 21**, the SFT continuation. This is an error of the plan, not a new defect of the algorithm.

An additional search through the real writers/readers gave no confirmed new product defect that should be added on top of the already assigned repairs. Below is listed why several plausible suspicions were withdrawn. This is a limited audit of the stated paths; it does not mean the acceptance of all 124 works or the reading of each of the 1 272 diffs.

## 1. Six weeks: what was counted and what was checked

The original full registry at `2227b2c99215` contains 1 251 unique commits for 5 October to 16 November. Git compare up to the present slice adds 21 commits; the overlap of SHAs is zero. In total **1 272** at the pinned slice. The present audit's own publications are not included in this product count.

| Week | Commits in the merged registry |
|---|---:|
| 5–11 October | 82 |
| 12–18 October | 85 |
| 19–25 October | 252 |
| 26 October — 1 November | 285 |
| 2–8 November | 234 |
| 9–15 November | 295 |
| 16 November, before the pinned SHA | 39 |
| Total | 1 272 |

For the 21 new commits the parents were checked, and for all 18 non-merge commits **the real file lists**. The classification by these lists: 12 documentary, 3 product, 3 with tests/results and 3 merges. This is a description of this delta after 1 251, not a statistic of the team's effectiveness over all six weeks.

The three product edits of the delta are already accounted for by the previous audit:

| Commit | Changed product path | Keep |
|---|---|---|
| [f9444f5ccc15](https://github.com/lubochka/llm_mvp_core/commit/f9444f5ccc155245ab21b1cefe513eaa94064c0d) | `LearnedPromptDomainDispatchFlow`: server metadata | The addresses passed by the server are not lost |
| [98c4239e4a0c](https://github.com/lubochka/llm_mvp_core/commit/98c4239e4a0c6f333ad326bfbab478326d0c7202) | The same dispatch: metrics/evidence | The data of the real recipient reach the common answer |
| [64cbf5c29ba8](https://github.com/lubochka/llm_mvp_core/commit/64cbf5c29ba8958978867a72caef6c61ee535297) | Wiki training adapter/orchestrator: retained routed input | The new entry exists; its admission and the ordinary producer still require addressed completion |

[The machine-readable reconciliation](evidence/current-history-and-execution.json) refers to the former full registry and lists all 21 SHAs. The number of commits does not replace the assessment of a trained capability.

## 2. The latest Q11 results were read from XML

New runs were not started. Four **saved** final TRX from `attempt-0013` were checked: the counters agree with the separate `UnitTestResult`, there are no skipped/aborted results.

| Saved file | Actual result | What it shows |
|---|---|---|
| [fin-01-red-confidence-substituted.trx](https://github.com/lubochka/llm_mvp_core/blob/c9a5723377d55c1dd49c17738b0a4dd06a61437d/artifacts/fbe/FIX-E2E/attempt-0013/tests/fin-01-red-confidence-substituted.trx) | 0/1, expected failure | The substitution of confidence 0.82→0.11 was detected |
| [fin-02-red-nonexistent-volatile-key.trx](https://github.com/lubochka/llm_mvp_core/blob/c9a5723377d55c1dd49c17738b0a4dd06a61437d/artifacts/fbe/FIX-E2E/attempt-0013/tests/fin-02-red-nonexistent-volatile-key.trx) | 0/1, expected failure | A nonexistent volatile key was detected |
| [fin-03-green-targeted.trx](https://github.com/lubochka/llm_mvp_core/blob/c9a5723377d55c1dd49c17738b0a4dd06a61437d/artifacts/fbe/FIX-E2E/attempt-0013/tests/fin-03-green-targeted.trx) | 1/1 | The corrected existing shared case finished |
| [fin-04-green-whole-class.trx](https://github.com/lubochka/llm_mvp_core/blob/c9a5723377d55c1dd49c17738b0a4dd06a61437d/artifacts/fbe/FIX-E2E/attempt-0013/tests/fin-04-green-whole-class.trx) | 12/12 | The saved run of the class finished |

The current code compares 16 of Wiki's 19 own readings, including confidence. The three volatile measurements of time/memory have explicit names and a separately checked form. This is a description of an already accepted execution; it **does not assign** 19 new criteria, a repeat of training or a bit-for-bit comparison of the model. A repeat of one shared method in several TRX is not counted as several capabilities. [The current comparison](https://github.com/lubochka/llm_mvp_core/blob/c9a5723377d55c1dd49c17738b0a4dd06a61437d/Tests/ExperimentBasedPromptDomainE2ETests.cs#L2455-L2560) · [Analysis of the XML](evidence/current-saved-result-review.json).

A narrow observation boundary remains: `directWiki` is obtained by a separate call, and the counting wrapper returns `_inner.RunAsync` without keeping its answer. Confidence is already covered by the accepted test; **the exact subject verdict of the same dispatched call** is not established by this. At the next assigned edit of the ordinary consumer it is enough to keep the actual result in the existing wrapper and to reconcile its verdict with `RecipientVerdictMetricKey` on the existing read. **0 new lessons and 0 additional requests.** This is a small part of the same transfer, not a separate admission programme or a blocker of Q60. [Comparison with directWiki](https://github.com/lubochka/llm_mvp_core/blob/c9a5723377d55c1dd49c17738b0a4dd06a61437d/Tests/ExperimentBasedPromptDomainE2ETests.cs#L1880-L1915) · [Counting wrapper](https://github.com/lubochka/llm_mvp_core/blob/c9a5723377d55c1dd49c17738b0a4dd06a61437d/Tests/ExperimentBasedPromptDomainE2ETests.cs#L3648-L3708).

Neither the completion of the ordinary HTTP/assistant lifecycle, nor a positive admission of Wiki to training, nor the quality of generalization follows from these TRX. The former C2/C3 stay in [findings 13](13-consumer-admission-and-state-findings.md#retained-admission); the minimal next step is in [plan 14](14-next-small-transfers.md#q11).

**Binding to the source:** the saved [hash-ledger-final-block.txt](https://github.com/lubochka/llm_mvp_core/blob/c9a5723377d55c1dd49c17738b0a4dd06a61437d/artifacts/fbe/FIX-E2E/attempt-0013/tests/hash-ledger-final-block.txt) names the base of 306 480 bytes / SHA-256 `c681eea8984f7fd94333be72cb8f527adfcfbdf3461052e6e8b83e31ea121fce`; it matches the current check file. The ledger itself honestly limits the proof: the two green runs lie between the framing measurements, there is no separate measurement before each one. For the red controls the temporarily corrupted sources are named, and for the earlier series `acc-*` the ledger is missing. This is the limit of the already saved record, not a reason to repeat the accepted experiment or to introduce a programme of bit-for-bit comparison of models.

## 3. A new error of the plan: the owners Q04 and Q63 are mixed up

In the current [plan 14](https://github.com/lubochka/llm_mvp_core/blob/c9a5723377d55c1dd49c17738b0a4dd06a61437d/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/audits/2026-11-16/six-week-transfer-continuation/14-next-small-transfers.md#L54-L64) the row `Q04 / 14 | Learned Labels 15→17` sends the Wiki repair into the SFT queue. The registry IDs have a different subject, restrictions and admission state:

| Correct link | What it means |
|---|---|
| [Q04 / FIX-MC / card 21](../../../21-sft-optimizer-continuity.md) | The optimizer state and the SFT continuation; the former resource hold is kept |
| [Q63 / FIX-WT / card 14](../../../14-wiki-routing-taxonomy.md) | Labels 15→17, the decoder and the named compatibility of the Wiki snapshot; the former publication hold is kept |

Correct the plan row itself and pin an explicit link queue ID→work ID→card title in these two entries. Do not transfer the restrictions of Q04 to Wiki and do not lift the WT restrictions because the reference was corrected. The static transition to the two Wiki training targets is already corrected; do not assign it again. A new trainable classifier and its admission are not created by this documentary edit.

This is a targeted strengthening of two neighbouring cards, not a new mandatory template for all 124 works.

## 4. What was checked at other real consumers and did not become a new task

| Checked path | Conclusion and practical consequence |
|---|---|
| E22 → PredicateDatasetRouter.Train/Predict | E22 passes the full TRAIN once; the native Train publishes its own table as a whole. The error "one row was passed instead of the accumulated set" was not found here. Card 27 already separates replace-all and accumulation by the owner. [Caller](https://github.com/lubochka/llm_mvp_core/blob/c9a5723377d55c1dd49c17738b0a4dd06a61437d/35.ExperimentsV2/Experiments/E22DatasetRouter.cs#L20-L51) · [Writer/reader](https://github.com/lubochka/llm_mvp_core/blob/c9a5723377d55c1dd49c17738b0a4dd06a61437d/22.AgentAlgorithms/Context/PredicateDatasetRouter.cs#L27-L95) |
| SemanticCompilerFacade → MethodKnn | Both entries check the number of suitable pairs before replacing the table. The accepted KHE stays done. [Two entries](https://github.com/lubochka/llm_mvp_core/blob/c9a5723377d55c1dd49c17738b0a4dd06a61437d/12.SemanticCompiler/SemanticCompilerFacade.cs#L182-L240) |
| SemanticCompilerFacade → FileActionKnn | One parsed syntax tree is used for the features and the label; the int-relational exception NG is already at the common worker. A second parser/new qualification is not needed. [Caller](https://github.com/lubochka/llm_mvp_core/blob/c9a5723377d55c1dd49c17738b0a4dd06a61437d/12.SemanticCompiler/SemanticCompilerFacade.cs#L243-L269) · [Worker](https://github.com/lubochka/llm_mvp_core/blob/c9a5723377d55c1dd49c17738b0a4dd06a61437d/12.SemanticCompiler/Prediction/FileActionKnn.cs#L121-L138) |
| KnnLogicalUnit.Train → TrainCore → HnswIndex | Ordinary training already creates the product index; Add uses paths with a saved norm of the query. Do not assign a repeated factory bridge. The resource gain was not measured anew. [Public Train](https://github.com/lubochka/llm_mvp_core/blob/c9a5723377d55c1dd49c17738b0a4dd06a61437d/21.AgentInfrastructure/Logical/KnnLogicalUnit.cs#L165-L201) · [Native index](https://github.com/lubochka/llm_mvp_core/blob/c9a5723377d55c1dd49c17738b0a4dd06a61437d/06.VectorSearch/HnswIndex.cs#L89-L183) |
| Scoped MethodKnn, expression body | The gap exists, but it is already named P130/ST01 in card 35 with the saved 2/4→4/4 and an untransferred factor. This is not a new finding and not a reason to repeat the experiment. Distinguish the ordinary P83 from the scoped target projection. [Card 35](https://github.com/lubochka/llm_mvp_core/blob/c9a5723377d55c1dd49c17738b0a4dd06a61437d/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/35-method-knn-target-scope.md#L13-L23) |
| SmartSkills, negative feedback → checkpoint → selection | Negative weights are written, exported, restored and used for selection/confidence. A KNN that differs after Load is marked by the reader as `support_evidence_only`; a loss of the decision was not established. Do not attribute the result R32-SR of another owner to this baseline-counter reader. [Writer/restore](https://github.com/lubochka/llm_mvp_core/blob/c9a5723377d55c1dd49c17738b0a4dd06a61437d/43.SmartSkillsDomain/SkillSelectionMachine.cs#L2013-L2065) · [Reader](https://github.com/lubochka/llm_mvp_core/blob/c9a5723377d55c1dd49c17738b0a4dd06a61437d/43.SmartSkillsDomain/SkillSelectionLogicalHierarchy.cs#L1430-L1488) |
| Translation, exact correction → executor checkpoint → ordinary read | The accepted correction is kept in the exact topic/source cell of its direction executor and is read first; the snapshot carries these fields and restores all executors. Do not reopen P42/P125 because of the common fallback. [Writer](https://github.com/lubochka/llm_mvp_core/blob/c9a5723377d55c1dd49c17738b0a4dd06a61437d/27.TranslationDomain/TranslationTrainedUnits.cs#L591-L606) · [Reader](https://github.com/lubochka/llm_mvp_core/blob/c9a5723377d55c1dd49c17738b0a4dd06a61437d/27.TranslationDomain/TranslationTrainedUnits.cs#L391-L400) · [Snapshot](https://github.com/lubochka/llm_mvp_core/blob/c9a5723377d55c1dd49c17738b0a4dd06a61437d/27.TranslationDomain/TranslationCheckpointContracts.cs#L105-L134) |

The common fallback of the translator contains no explicit direction/topic and has other admission conditions. This limits the claim of full isolation of all directions; there is no executed mixed counterexample here, and cards 106/19 already name this risk. Research of new cross-language behaviour is not added to the restoration of the proven exact correction. [Fallback write](https://github.com/lubochka/llm_mvp_core/blob/c9a5723377d55c1dd49c17738b0a4dd06a61437d/27.TranslationDomain/TranslationUnitContracts.cs#L219-L235) · [Admission](https://github.com/lubochka/llm_mvp_core/blob/c9a5723377d55c1dd49c17738b0a4dd06a61437d/27.TranslationDomain/TranslationTrainedUnits.cs#L470-L506).

The earlier accepted early embedding/bias/fractional-DPO fixes are kept separately: the path of updating parameters is restored, and the original answer result 0/24 is not turned into a gain of quality. Q04 and Q26 do not become permitted broad transfers only because the neighbouring mechanisms work.

## 5. What changes in the task for the executor

1. The nearest Q60 stays as before: the ready whole-word matcher inside the existing `Any`; the three former pairs, the two former reads and one distinguishing read `uncalmly`.
2. For the already assigned Q11, keep the finished results and move on to A (the real admission/retained input) and C (the ordinary producer, composition/restore). Do not assign confidence again. Include the remainder, the same-call verdict, into the already existing read of C.
3. Correct the owner of Wiki to Q63/FIX-WT/14 and leave its current hold. Do not extend Q04/FIX-MC/21.
4. The stated negative results of the audit keep the queue short: new experiments and new repeated transfers do not follow from them.

For the documentary edit, a check of the affected requirements, the links, the preservation of the registry and the published content is enough. Native execution in this environment is not claimed. The next product stage uses a build of the affected project and one already assigned small scenario, then moves on through the cards.

