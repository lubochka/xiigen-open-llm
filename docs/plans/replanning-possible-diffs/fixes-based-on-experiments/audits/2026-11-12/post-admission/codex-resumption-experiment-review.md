# Independent reconciliation of the experimental package after the connection was restored

Date: 12 November 2026. Checker: `/root/experiment_package_review`.
Scope: the published core package `9dc7f71c775506ec7eb0d5186afec82ddada0444`, directory `docs/plans/replanning-possible-diffs/fixes-based-on-experiments/audits/2026-11-12/post-admission`.
This is a check of the accuracy of the final answer against the already published audit. The changes of the later F03 commits are examined by another checker.

**Three steps are completed:** the package was read; six source JSON files were independently recounted; the boundaries of the final claims were checked. There were no new C# runs, no training, no Save/Load of the model and no changes to the product code. The result of the current independent recount is saved in [experiment-recount.json](codex-resumption-experiment-recount.json).

## The conclusion

The substantive experimental conclusions of the published package agree with the checked source rows. In the final answer it is especially important to keep two caveats:

1. The seven remaining P58 rows have other **literal Sources**. Their independence by aliases, model-visible key and source-family is not proven; they must not be called «unseen» or «untouched» without a caveat.
2. The numbers 261/104 and 36/28 are the conditional price of the original selected class with one full successful execution of each Fact. This is not an observed historical expense, not native discovery and not the number of unique training pairs.

## What was done anew

Six raw files at the pinned `f089a7d55d359ff103d0cdd9ddfb26eee346a16b` were read through GitHub:

- P4801 attempt-0003 `arms.json`.
- P4901 attempt-0003 `arms.json`.
- P5201 attempt-0002 `before.json` and `arms.json`.
- P5801 attempt-0002 `before.json` and `arms.json`.

For each, the Git blob SHA-1, SHA-256 and the number of UTF-8 bytes were computed independently; all match the manifest. Then an independent JS recount of the rows was performed. The saved Python script was not run again. In addition, the double-precision counterexample loss/gradient was recounted independently.

In the first local draft computation of the P49 aggregate the checker made an error: Gold was looked for in observation, although it is in the definition panel. Before the result was saved, the computation was corrected by a join on RowId, according to the actual structure of raw. The wrong zero values were not published as a result of the audit.

## Checked results

| Area | What came out | Correct meaning |
|---|---|---|
| P48 | 12/16 for both arms; 6 changes; 3 gains and 3 losses | Equality of the aggregate does not mean the absence of changes in behaviour |
| P49, EXAM cold | 2 exact-pair seen, 1 input-seen/target-new, 1 input-unseen | A new target on a familiar input does not make the input unseen |
| P49, EXAM warm+new | All 4 exact-pair seen | A common panel must not be passed off as an independent transfer |
| P49, project B | 6/8 → 7/8; the only gain c-f3-p2, input 3 → target 0, was already in new TRAIN | The useful measured gain is kept; unseen-transfer is not proven by it |
| P52 | Cold 0/4, independent constant ceiling 2/4; both trained arms answer 4/4; tense 1/4 → 3/4 | Cold, the constant baseline and the tense address are different indicators |
| P58 | In each of the three arms corrected Source 1/1, other literal Sources 0/7 | Local learning of the presented correction, without a proven transfer |

P48 gains: `exam-t1`, `train-f1-00`, `train-f1-02`.
P48 losses: `exam-t3`, `train-f3-06`, `train-f3-08`.

In P58 the corrected row is `e1: Anna opened the window`; before the correction the answer is «Анна открыла дверь» (Anna opened the door), gold «Анна открыла окно» (Anna opened the window). After the correction the only right answer in all three arms has the adapter `executor-en_ru-exact-source`. The other literal Sources have zero right out of seven. The overall 1/8 stays correct arithmetic; what changes is the admissible interpretation.

A separate P58 result on the suitability of the actually issued wrong answer, 0→1, is documented in the published package. In this short independent reconciliation it was not recounted, so it belongs to the checked content of the package, not to a new execution.

## The price of test selection: the setup and the saved computation are confirmed

| Selection | Unit TrainOnExample | Direct Tokenize→Execute reads |
|---|---:|---:|
| P58 main Fact | 105 | 56 |
| P58 whole class, 16 Fact declarations | 261 | 104 |
| P52 main Fact | 12 | 12 |
| P52 whole class, 2 Fact declarations | 36 | 28 |

The computation algorithm in `codex-post-admission-experiments.py` was read. It checks hashes, excludes strings/comments from the count of call sites, derives the multiplier of three Unit examples per pair from the pinned builder and separately counts the repeated control Facts.

The manifest has 32 unique inputs: 25 JSON + 7 C#, including three producer helpers added after the peer review. v1 with 29 inputs is kept separately. In the current reconciliation the raw bytes of **six** inputs were independently checked in full; the other 26 are not passed off as re-materialised and executed. The full 32-file replay belongs to the saved check of the original audit.

## P50 and loss: the exact status of the evidence

The P50 source counterexample in `codex-cross-check.py/json` uses an explicitly artificial input: 9 main lessons when 8 were assigned, and positive metrics. The branches translated into Python simultaneously return:

- `COMPLETED_WITH_GUARD_PROBLEMS`;
- `VALID_FOR_NAMED_UNIT`;
- `SUPPORTED_FOR_NAMED_METRIC`;
- return 0.

The script and its JSON were read. This is a proof that the decision is independent of the guard in the pinned branch; it **does not mean** that the historical P50 actually performed the ninth lesson. The P50 raw files are part of the manifest as saved data; no new numerical verdict on P50 based on them is claimed.

Loss was recomputed here independently in JS double:

| For logits [0,-20], target=1 | Value |
|---|---:|
| Clipped reported loss | 16.11809565095832 |
| Stable cross-entropy | 20.000000002061153 |
| Finite difference of the clipped loss | 0 |
| Finite difference of the stable CE | -0.9999999979370955 |
| Gradient p−y | -0.9999999979388464 |

This is a check of the mathematical formulas; the native float network and all its parameter blocks were not executed. Plan R09 correctly keeps p−y and requires a stable CE from logits. It also has an important control of large equal logits [1e8,1e8] → ln2: the order `(max-target)+log(sum(exp(logits-max)))` avoids losing the small addend in float. Neither this plan nor the agreement of the double formulas closes the native finite-difference acceptance.

## What «six programs» and «12 negative checks» mean

`codex-final-verification.json` contains:

- 6 saved positive replay receipts: product, experiments-v2, attempt, cross, late-counterexamples, late-evidence.
- 12 negative controls: an existing output and a changed pinned input for each program.
- 9 records of the check that the former document bytes were preserved.
- Native tests = 0, Train calls = 0, production changes = 0.

In the existing receipt all six occupied-output checks keep the old bytes. Changed pinned inputs give a refusal and `no_result_accepted=true`. Two programs leave an empty file (0 bytes) on such a refusal; therefore the wording «all always refuse before creating any output» would be wrong. The correct wording: no corrupted input is accepted as a result, and the old data is not overwritten.

In this reconciliation the receipts were read and their structure was checked, but all six programs and all 12 controls were **not executed again**. They must not be added to today's native tests.

## Materials for the final answer

- [Consolidated audit](https://github.com/lubochka/llm_mvp_core/blob/9dc7f71c775506ec7eb0d5186afec82ddada0444/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/audits/2026-11-12/post-admission/codex-audit.md).
- [Experimental check](https://github.com/lubochka/llm_mvp_core/blob/9dc7f71c775506ec7eb0d5186afec82ddada0444/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/audits/2026-11-12/post-admission/codex-post-admission-experiment-review.md).
- [Recount v2](https://github.com/lubochka/llm_mvp_core/blob/9dc7f71c775506ec7eb0d5186afec82ddada0444/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/audits/2026-11-12/post-admission/codex-post-admission-recomputed-v2.json).
- [Final check of the package](https://github.com/lubochka/llm_mvp_core/blob/9dc7f71c775506ec7eb0d5186afec82ddada0444/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/audits/2026-11-12/post-admission/codex-final-verification.json).
- [Addressed plan](https://github.com/lubochka/llm_mvp_core/blob/9dc7f71c775506ec7eb0d5186afec82ddada0444/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/audits/2026-11-12/post-admission/codex-repair-plan.md).

The experiment-design, test-integrity and score-interpretation skills from docs/skills were read at the pinned commit. Applied: separate TRAIN recall and transfer, preservation of small useful gains and regressions, a ban on turning a numerical pass/helper into proof of the native path, explicit origin and boundaries of the indicators. The experimental scope does not require the host UI checks from the general sections of these skills.

