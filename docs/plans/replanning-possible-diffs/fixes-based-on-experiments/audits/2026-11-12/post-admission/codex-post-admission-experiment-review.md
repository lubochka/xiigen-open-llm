# Experiments after the acceptance of the phrase path: the price of the selector and the origin of the result

Date: 12 November 2026. Checked core: `f089a7d55d359ff103d0cdd9ddfb26eee346a16b`; planning: `60a43da35df6452299134e1827014d6dc06e97e0`. Author of the check: `/root/experiment_audit`; the model is inherited from the parent session; a separate model or an independent native runner is not claimed.

**New result:** the only correct answer of P58 after the correction belongs to the already presented corrective row; the full chosen test class pays for substantially more training than the main Fact. Correcting these limits keeps the narrow positive results and does not turn them into proof of generalization. The new numeric conclusions were obtained by recomputing the pinned data and reading the current source, without running the student.

## 1. The fresh check and its limits

In this check, **32 input files** were materialized and checked by Git blob SHA: 25 saved JSON P48/P49/P50/P52/P58 and seven current C# files, including three helpers that determine the number of lessons in a batch. Some of the inputs serve as a control anchor of history, not as a separate re-examined experiment. A new [Python recomputation](codex-post-admission-experiments.py) was performed; the [manifest](codex-post-admission-inputs.json) contains the exact source bytes/hashes, the [result v2](codex-post-admission-recomputed-v2.json) the row-by-row conclusions, the derivation of the multipliers from the pinned helpers and the conditional price of each Fact. The script refuses another source blob and the overwriting of an already existing output.

**Clarification after peer review, 12 November 2026.** In the intermediately published v1, 29 files were pinned, but the hashes of three builder helpers, on which the multipliers 24/27/6 depend, were missing. Their sources have now been added; the script derives the number of source pairs and three lessons per successful pair from the pinned chain. The numbers 261/104 and 36/28 did not change. The [result v1](codex-post-admission-recomputed.json) is kept without overwriting as the record of the first recomputation; for the current reproduction, v2 is used. The name of the P58 split was also narrowed: it checks the literal equality of `Source` to the corrected row, not the absence of all aliases, matching model keys or common source families in the whole training.

The v2 check completed successfully: 32 hashes matched, all numeric results of v1 were reproduced, the bytes of v1 did not change. In a separate temporary copy, a change of the builder gave the refusal `Wrong source bytes` before the output was created; a repeated run with an occupied output name also refused. These are checks of the reproducibility of the computation, without calls of the student.

Freshly recomputed: the paired outcomes of P48, the exposure and the address of the only gain of P49, cold/constant/answer/address of P52, the literal-source corrected-item/other-source partition of P58. For P52/P58 the full price of the chosen class was computed by methods and helper calls, excluding comments and string literals from the count. This is limited arithmetic of the reviewed successful branches and of explicit `Unit.TrainOnExample` call sites, not a general analysis of all transitive runtime calls. **C# build, discovery, native tests, training, fresh state load and physical counters were not run here.** The numbers 16 and 2 below are source `[Fact]` declarations, not the number of discovered or passed cases. P50 raw are only pinned; a new separate P50 verdict is not declared. WC01 and the inconsistency loss/gradient are kept as results of the former audit, without a claim of a new reproduction.

After the initial reading, a local error in the materialization of large base64 files was found: splitting by characters before removing line breaks could give an incomplete block. Before the computations, all 29 files were materialized again with normalized base64 and reconciled with the exact Git blob hashes. This is a correction of the local reading, not a defect of the repository; the historical raw did not change.

## 2. P58: after the corrective lesson the EXAM changes its composition

The saved attempt `P5801/results/attempt-0002` gives the following chain:

| Phase | Row and observation |
|---|---|
| After setup, before correction | `e1`: `Anna opened the window`; gold `Анна открыла окно`; actual `Анна открыла дверь`, adapter `executor-en_ru-ordinary-source-knn` (gold: Anna opened the window; actual: Anna opened the door) |
| Choice of feedback | The first wrong row `e1` is passed to `RunArm` as wrongExamSource/wrongExamGold/actualWrongAnswer |
| Training A/B/C | `BuildCorrectiveBatch` gets the same source and gold; the studied rejected-side intervention changes |
| After correction | In all A/B/C only `e1` is correct, adapter `executor-en_ru-exact-source`; `e2…e8` are wrong |

Source data: [before.json](https://github.com/lubochka/llm_mvp_core/blob/f089a7d55d359ff103d0cdd9ddfb26eee346a16b/experiments-v2/RP01-MICRO/P5801/results/attempt-0002/before.json), [arms.json](https://github.com/lubochka/llm_mvp_core/blob/f089a7d55d359ff103d0cdd9ddfb26eee346a16b/experiments-v2/RP01-MICRO/P5801/results/attempt-0002/arms.json). The current choice of the row is [test L670–692](https://github.com/lubochka/llm_mvp_core/blob/f089a7d55d359ff103d0cdd9ddfb26eee346a16b/Tests/ExperimentFixes/P5801CorrectiveLessonCounterExampleArmsTests.cs#L670-L692); the passing of source/gold to the builder and TrainBatch is [L530–550](https://github.com/lubochka/llm_mvp_core/blob/f089a7d55d359ff103d0cdd9ddfb26eee346a16b/Tests/ExperimentFixes/P5801CorrectiveLessonCounterExampleArmsTests.cs#L530-L550).

Consequently, the former **1/8** stays correct arithmetic of the overall panel, but after corrective training it splits into **1/1 corrected-item recall + 0/7 rows with a different literal Source**. All three arms have this split. The seven `Source` are not literally equal to the input of this corrective pair; this recomputation does not establish the absence of their aliases, identical model-visible keys or common source families in previously presented lessons. Therefore they are not declared a provably untouched or independent sample. This is useful local assimilation; it does not prove transfer to new queries. The usability of the rejected counterexample 0→1 is also kept as a separate axis.

**Addressed repair of the measurement:** store on each readout the `RowId`, the actual input/key, phase/arm/checkpoint and the consumed lesson IDs; after feedback, reclassify the trained row and equivalent aliases. Keep the unchanged Answer/Gold and the former overall panel, and additionally output corrected-item, untouched-input and a separately established family-disjoint result. If the untouched denominator is zero, the value is `UNMEASURED`, not 0%.

**Distinguishing acceptance without new Train:** in a synthetic ledger, one correction corresponds to 1 corrected and 7 untouched; a different RowId of the same model-visible input does not create an independent task; replacing only the target does not make the input new; a really new input stays untouched. This is a check of the accounting, not a new training result. The native ordinary consumer and a fresh load for a new training effect remain a separately assigned check.

## 3. P58: the full class and the main Fact have different prices

The current test source contains 16 Facts. With **a single full successful pass of each**, without retries and early exits, the result is:

The multipliers are now pinned by the whole reviewed chain of batch building. `TrainRows()` contains 8 rows; `BuildSetupBatch` maps each into one pair. The [product BuildGeneralBatch](https://github.com/lubochka/llm_mvp_core/blob/f089a7d55d359ff103d0cdd9ddfb26eee346a16b/27.TranslationDomain/TranslationStructuredBatchBuilder.cs) on the successful branch adds three `BuildExample` for each pair: tokenizer, executor, verifier. Therefore setup is 8×3=24. [BuildCorrectiveBatch](https://github.com/lubochka/llm_mvp_core/blob/f089a7d55d359ff103d0cdd9ddfb26eee346a16b/experiments-v2/RP01-MICRO/P5801/src/CorrectiveLessonCounterExampleArms.cs) passes exactly `[pair]`: correction is 1×3=3; `RunArm` trains setup and correction: 27. The script checks this fixed source shape after checking the hashes; this is not C# execution and not proof for an arbitrary future helper.

| Method / group | Unit lesson calls | Direct output reads | Ground |
|---|---:|---:|---|
| `PreparedCorpusLineAndActualWrongOutputAreMeasuredOnBothAxesSeparately` | 105 | 56 | setup-probe 24; three arms of 24+3 each; cold/setup/TRAIN controls/three EXAM |
| `TheSameRejectedSourceAlwaysGivesTheSameLessonAndOnlyTheFactorChangesIt` | 132 | 40 | setup-probe 24; four additional arms of 27 each; probe8 + arms32 |
| `ConstantAnswerCeilingIsAnalyticalAndStableAcrossRepeatedComputation` | 24 | 0 | a separate TrainBatch for checking the independence of the analytical ceiling |
| `ConstantAnswerCeilingIsNotZeroAndIsNotTheObservedColdPanelCount` | 0 | 8 | a separate cold read of the panel |
| The other 12 Facts | 0 | 0 | no learner calls in the reviewed bodies of these Facts |
| **The whole class** | **261** | **104** | sum of the named methods |

Sources: [RunArm L505–550](https://github.com/lubochka/llm_mvp_core/blob/f089a7d55d359ff103d0cdd9ddfb26eee346a16b/Tests/ExperimentFixes/P5801CorrectiveLessonCounterExampleArmsTests.cs#L505-L550), [repeat-control L1175–1205](https://github.com/lubochka/llm_mvp_core/blob/f089a7d55d359ff103d0cdd9ddfb26eee346a16b/Tests/ExperimentFixes/P5801CorrectiveLessonCounterExampleArmsTests.cs#L1175-L1205), [ceiling controls L1343–1378](https://github.com/lubochka/llm_mvp_core/blob/f089a7d55d359ff103d0cdd9ddfb26eee346a16b/Tests/ExperimentFixes/P5801CorrectiveLessonCounterExampleArmsTests.cs#L1343-L1378). The command inside the report [L1154](https://github.com/lubochka/llm_mvp_core/blob/f089a7d55d359ff103d0cdd9ddfb26eee346a16b/Tests/ExperimentFixes/P5801CorrectiveLessonCounterExampleArmsTests.cs#L1154) selects the whole class.

105/56 is not an error as the subtotal of main. The error would arise if this subtotal were presented as the price of the full class selection. **261/104 is not attributed to the historical process:** that needs its selector, discovery, terminal, TRX and physical ledger. An early failure can reduce the executed volume; retries can increase it. One lesson here equals a call of `TrainOnExample` of a concrete Unit; one output is a direct Tokenize→Execute. This is not 261 unique pairs and not 104 full TranslationMachine Flows.

The check `ComputeConstantAnswerCeiling` itself is analytical; the training-bearing Fact that checks its independence still spends 24 lessons. Therefore the name of the method or the word analytical does not give the whole test a zero price.

## 4. The same limit in P52

P52 has two Facts. The main one calls two arms: **12 lessons / 12 outputs**. The repeat control calls four more arms: **24 lessons / 16 outputs**. A single successful whole class: **36 / 28**. The back reads of the tokenizer in the arms are part of the same output chains, so they are not added to 28 once more.

`TrainPairs()` defines two pairs. [RejectedAnnotationAddressArms.BuildArm](https://github.com/lubochka/llm_mvp_core/blob/f089a7d55d359ff103d0cdd9ddfb26eee346a16b/experiments-v2/RP01-MICRO/P5201/src/RejectedAnnotationAddressArms.cs) keeps their number: in the first branch one added pair and `continue`, in the other one added original pair. `BuildRuEnGeneralBatch` passes the same list to the shared builder. Therefore there are 2×3=6 lessons per successful arm. The additional assembly of the labels `armTags` does not call Train and does not double this dose.

See [main L373–409](https://github.com/lubochka/llm_mvp_core/blob/f089a7d55d359ff103d0cdd9ddfb26eee346a16b/Tests/ExperimentFixes/P5201RejectedAnnotationAddressArmsTests.cs#L373-L409), [repeat-control L736–756](https://github.com/lubochka/llm_mvp_core/blob/f089a7d55d359ff103d0cdd9ddfb26eee346a16b/Tests/ExperimentFixes/P5201RejectedAnnotationAddressArmsTests.cs#L736-L756), [RunArm L180–325](https://github.com/lubochka/llm_mvp_core/blob/f089a7d55d359ff103d0cdd9ddfb26eee346a16b/Tests/ExperimentFixes/P5201RejectedAnnotationAddressArmsTests.cs#L180-L325).

The former open writer defect is confirmed again: cold 0/4 is stored in the field constant ceiling; the independent histogram gives 2/4. Both trained arms answer 4/4, tense-address1/4→3/4. This is a confirmation of the former remainder, not a new finding and not a causal improvement of translation quality.

**Acceptance of the general budget repair:** get the exclusive attempt owner before any selected training-bearing Fact; record the FQN selection/discovery; update the counters run/FQN/stage/recipient according to real operations. Extending the selector from P58 main to the whole class adds the computed 156 lessons/48 outputs; the same step in P52 adds 24/16. An artificially added setup call must appear in the actual ledger. On an early failure, the reached sums are recorded, not the planned ones. Pure reporting/ceiling checks must not accidentally capture Train from a shared fixture or a wide filter.

## 5. P48/P49: the clarified address of the effect

- **P48:** the former 12/16 for both are confirmed, but 6 answers differ: gains `exam-t1`, `train-f1-00`, `train-f1-02`; losses `exam-t3`, `train-f3-06`, `train-f3-08`. An equal aggregate does not mean equal behaviour; these are three gains and three losses. The assigned weighted shoulder is not replaced by a mechanism control.
- **P49:** cold EXAM exposure = 2 exact-pair seen + 1 seen-input/new-target + 1 unseen-input; warm+new = 4+0+0. The only gain in the group of the new project B is `c-f3-p2` (input3→target0), **an already presented new-TRAIN pair**. The gain 7/8 versus 6/8 is useful on its own axis; it is not a gain of unseen transfer. Negative control1→5 with TRAIN1→0 stays seen-input/new-target, although the current textual overlap verdict calls such a situation unfamiliar inputs.

The data and the row identities are included in the recomputation JSON. The current P49 helper [L248–268](https://github.com/lubochka/llm_mvp_core/blob/f089a7d55d359ff103d0cdd9ddfb26eee346a16b/experiments-v2/RP01-MICRO/P4901/src/FinitenessGovernedVerdict.cs#L248-L268) and its control [L998–1007](https://github.com/lubochka/llm_mvp_core/blob/f089a7d55d359ff103d0cdd9ddfb26eee346a16b/Tests/ExperimentFixes/P4901FinitenessGovernedWarmStartTests.cs#L998-L1007) keep the known problem of word-level novelty. The new precision of this addition is the concrete RowId of the gain, not a repeated declaration of the old defect.

## 6. Changed setups

With all original bytes kept, dated sections were added to three planning files:

1. `codex-2026-11-12-audit-card-hardening.md` — the applicability of the old «ordinary caller not connected» after b64ba198 was withdrawn; the queue was returned to attempt ownership/terminal/open measuring instruments.
2. `60-01-NEW-CURRICULUM-FEEDBACK-AND-UNIT-MEASUREMENT-SEAMS-2026-10-19.md` — the concrete 261/104 and selector-cost tests, a reachable partial ledger, exposure after correction and aliases.
3. `33-MICRO-RECIPIENT-AND-METRIC-QUALITY-EXPERIMENT-2026-10-16.md` — four separate recall/transfer denominators, paired gains/losses, a ban on hidden training in scorer-only blocks, preservation of small useful results.

This is a repair of the setups. The implementation of runner/writer and new native results are not declared done by this document.
