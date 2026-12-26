# 76. Audit of the new transfers and of the training evidence — 27 October 2026

**Subsequent check of the corrections:** the conclusions of this document are tied to the original slice before f447e421540/10c8f4063ba. [Audit 79](79-followup-transfers-and-learning-audit-2026-10-27.md) confirmed the correction of K1 and the first fail-closed stage of K2; the full restore and K3 remain open. The historical evidence below is preserved, but does not mean that the removed bypasses are still present.

Current work: **READ_ONLY_RESEARCH + requested documents**. The sources, the tests and the saved results are read; the product, the runners, the data and the weights are not changed. Builds, tests, inference and training were not performed in this session. What is checked is the execution of the commits listed below, and not only the completeness of the plans from 75. The repair plan is [77](77-new-transfer-repair-plan-2026-10-27.md); the application of the conclusions to the whole registry is [78](78-new-audit-contract-propagation-2026-10-27.md).

## Slice and limits

The main slice of the sources is `e1aeda2d4a5965abc3ca1c25a09a864e31b991b7`. The shared working directory holds documentary changes of other tasks; they are not a new result of a run. A commit may contain documents of other owners, therefore its title does not determine to whom all the files belong.

| Commit | What was really introduced | What is checked here |
|---|---|---|
| `45995820648` | Product KNN, tests and test runner | The public path, the composition of the functions, the immutability of the admission, the data and the restore |
| `2f5fa47c0cf` | P02: host, bridge, results; many accompanying documents | The fact of the updates, the meaning of the metrics, the stage of the measurement, the source of the report |
| `75107af930a` | Correction of the explanation of the P01 refusal | Whether only the text is corrected or also the contradicting machine result |
| `25fa8a1aca5` | P01: 800 SFT, DPO not performed | Preservation of the partial result and of the axes that are not closed |
| `846144464a8` | TTQ02: 60 SFT and diagnostics | The accounting of the calls and the exact boundary of the reproduction |
| `e1aeda2d4a5` | Row Q003 is marked as recorded | The consistency of the row and of the continuation pointers |

Skills were applied by their relevant sections: architect-behavior-classifier, planning-session-startup, plan-review, generated-code-review, human-readable-architecture-audit, output-readability-gate, prompt-patch-authoring; the dictionary human-communication-GLOSSARY was read completely. The large AGENTS/CLAUDE and skills are not claimed to have been read in full. One researcher `/root/repair_numerical_audit` separately checked the product KDP and returned a source review; the parent checked P01/P02/TTQ02 and brought the conclusions together. No table is counted as a number of independent check cycles.

## A27-M1 — P02: the metric of the last call refers to the state before the last update

**A confirmed error of interpretation, P1 for the reliability of the diagnostics.** [DpoTrainer:971–993](../../../../11.DPO/DpoTrainer.cs:971) computes RewardMargin from the current policy, then [1000–1021](../../../../11.DPO/DpoTrainer.cs:1000) performs ApplyOptimizer and publishes these former metrics next to the new weights. [P0201 Program:444–449](../../../../experiments-v2/RP01-MICRO/P0201/Program.cs:444) takes the last element of StepMetrics. Therefore the published row step 4 describes **pre-update 4 / post-update 3**, and not the quality of the weights after the fourth update.

[Report P02:55–64/101](../../../../experiments-v2/RP01-MICRO/P0201/results/attempt-0001/report.md:55) puts these values into the columns "after" and treats the ratio ×3.22 as a strengthening of the training signal. Yet B already has a margin from four SFT before the first DPO, while A starts from zero. For the same fixed reference:

| Value from the saved StepMetrics | A | B |
|---|---:|---:|
| Before the first DPO | 0 | 0.0027732193 |
| Before the fourth DPO | 0.0012550415 | 0.0040471377 |
| Increase between these two observations — three DPO intervals | 0.0012550415 | 0.0012739184 |

The ratio of the final **pre-update** margins = 3.224704; the ratio of the increases over the three observed DPO intervals = 1.015041, that is about **+1.504%**. This is arithmetic on the saved JSON, not a new run. The contribution of SFT must not be presented as an acceleration of the acquisition at the DPO stage itself. The measured useful shift is preserved; a growth of accuracy is not required to recognise such a local success.

The [saved final panel](../../../../experiments-v2/RP01-MICRO/P0201/results/attempt-0001/metrics.json) holds logP of both sides for T1/T2. With β=0.1, equal weights of the pairs and a fixed S0 the analytical reading of these **post-update 4** values gives the mean reward margin A ≈ 0.00167328, B ≈ 0.00447165, the ratio ≈ 2.672386. The compatibility of the reading rests on [Program:230–247](../../../../experiments-v2/RP01-MICRO/P0201/Program.cs:230), [the pairs:283–291](../../../../experiments-v2/RP01-MICRO/P0201/Program.cs:283), the byte identity of the tokenizer and single-byte answers. This is a separate derived reading with the rounding of the original float, not a replacement of the historical StepMetrics and not a call of the model.

**Wrong:** to automatically call the object returned after StepVector an evaluation of the published weights; to compare B/A and call the whole ratio an increase from DPO. **Right:** to save `measurement_phase=pre_update`, `evaluated_optimizer_step`, `published_optimizer_step`; to show separately the total effect of SFT+DPO and the increase of DPO from its own start. The post-update readout is taken from the final panel that was captured already, with an explicit formula.

## A27-M2 — DPO Accuracy does not mean the right order of the answers of the policy

**A confirmed error of the label and of the conclusion, P1 for the diagnostics.** [DpoTrainer:971–993](../../../../11.DPO/DpoTrainer.cs:971) computes

`m = β × [(log π(chosen) − log π(rejected)) − (log ref(chosen) − log ref(rejected))]`,

and Accuracy as the share of `m > 0`. This is an improvement of the relative odds compared with the reference. It is not equivalent to `log π(chosen) > log π(rejected)` and is not the share of right generated answers.

A counterexample is already there in P02, without a new run: for T2 after the training in A `log π(chosen) = −2,433178`, `log π(rejected) = −2,2504454`; the right sign is still lower than the wrong one by 0.1827326. Nevertheless the training Accuracy equals 1. [The report:64](../../../../experiments-v2/RP01-MICRO/P0201/results/attempt-0001/report.md:64) wrongly explains this as "both arms put the preferred side above the rejected one".

Also, the reward margin is not the norm of the gradient. In [ExactObjective:1211–1221](../../../../11.DPO/DpoTrainer.cs:1211) `loss = softplus(−m)`, `d loss/dm = −1/(1+exp(m))`: as m grows, the modulus of this derivative decreases. The norm of the parametric gradient depends also on the derivatives of the model and is not measured here. The formula of the trainer by itself is not declared erroneous by this audit.

**Wrong:** `Accuracy=1 ⇒ all chosen above rejected`, "the reward margin grew threefold ⇒ the gradient is three times stronger". **Right:** three separate quantities: the share of the pairs that improved relative to the reference, the share of the pairs whose own chosen−rejected is positive, and the share of the right answers of the final consumer. For P02 the last one remains 2/4, and the preference of the two training sides is 1/2.

## A27-W1 — the corrected P02 report is not yet reproduced by its own writer

**A confirmed defect of a future repeated report, P2.** The JSON and the human report are honestly corrected: SFT wall time is unknown, the times of A/B are not comparable because of the order/warm-up. However, [Program:303–329](../../../../experiments-v2/RP01-MICRO/P0201/Program.cs:303) does not measure SFT time; [RunArm:507](../../../../experiments-v2/RP01-MICRO/P0201/Program.cs:507) still returns `SftWallMs=0d`, and [writer:457–464](../../../../experiments-v2/RP01-MICRO/P0201/Program.cs:457) serialises this zero again and does not output the comparability note. A new permitted run will reproduce the false zero price in spite of the correction of the old file.

This is not a reason to repeat the 12 updates that are already paid for. The historical time remains `null/NOT_MEASURED`. The plan must correct producer/schema: an unknown time is nullable, a measured zero differs from the absence of a measurement; for a future permitted run a stopwatch of the needed stage only is provided for. A green markdown does not close the writer. The original JSON and a separate correction of its interpretation are preserved.

## Repeated check of the old open errors — not new findings

* **P01 / U8 from 68 remains open.** [Program:392](../../../../experiments-v2/RP01-MICRO/P0101/Program.cs:392) sets `dpoRan=true` before the first admissible update; after the guard [447–452](../../../../experiments-v2/RP01-MICRO/P0101/Program.cs:447) writes the stages DPO4. `after.json` still contains `dpo_ran=true`, whereas metrics/status contain DPO=0. Commit `75107af930a` corrected the reason of the refusal: a capability is missing, it is not a prohibition of the domain. It did not remove the writer/receipt contradiction. The 800 SFT are preserved; this is not a permission to repeat them or to consider DPO measured.
* **TTQ02 / the accounting from 67 remains open in the machine output.** [metrics](../../../../experiments-v2/RP01-MICRO/TTQ02/results/attempt-0001/metrics.json) and [status](../../../../experiments-v2/RP01-MICRO/TTQ02/results/attempt-0001/status.json) still write 24 Forward. This is the number of the diagnostic readings; together with the 60 SFT Forward the total equals 84. The new audit did not run TTQ02. The qualification 1/3 and the row 0/29 do not turn into proof of a transfer of the rule.
* **Navigation Q003:** the terminal result exists in `2f5fa47c0cf`. The correction of the index row by itself does not update all the entry pointers. In the live README/index/continuation prompt Q004 is already reconciled by the previous documentary edit; this is a preserved correction, not a new run of the current audit.

## A27-K1 — the admitted KNN catalogue remains mutable

**A confirmed logical error, P1.** [KnnCandidatePrinciples:170–188](../../../../18.CapabilityTraining/KnnCandidatePrinciples.cs:170) stores an array and returns it as IReadOnlyList. A cast back to an array allows the admitted callback to be replaced. [Rank:289–298](../../../../18.CapabilityTraining/KnnCandidatePrinciples.cs:289) reads the live Descriptor.Weight again without a repeated admission. Therefore after Create the profile or the weight can be substituted, including getting Infinity instead of the limited correction. [TimeFramePrinciple:357–363](../../../../18.CapabilityTraining/KnnCandidatePrinciples.cs:357) additionally holds the marker arrays passed by the calling code without copying them.

This is a static counterexample from the public path, not an executed runtime probe. What is needed: a captured descriptor, a protected collection and copies of the configuration of the built-in functions; an arbitrary callback cannot be declared pure by its interface alone. **WRONG:** to consider a mutable object that was checked once immutable. **CORRECT:** to rank by the record and the configuration that passed the admission; to check a change of external objects after Create.

## A27-K2 — the standard restore loses the ranking functions

**A confirmed logical error of saving, P1.** [CaptureUnitEntries:1157–1175](../../../../18.CapabilityTraining/TeachingRegistryPersistence.cs:1157) accepts a configured Unit by type and descriptor, but does not check that the catalogue is preserved. [GeneratedCapabilityCheckpointManifest:92–148](../../../../18.CapabilityTraining/TeachingRegistrySnapshot.cs:92) does not contain the principles and their configuration. [Restore:1699–1715](../../../../18.CapabilityTraining/TeachingRegistryPersistence.cs:1699) calls the ordinary Train without the catalogue. A model saved as restorable gets another algorithm of choosing the answer after load.

The ordinary path with an empty catalogue is not refuted by this conclusion. **WRONG:** to consider a match of examples/model sufficient to restore opt-in behaviour. **CORRECT:** to save a versioned configuration and restore the same catalogue, or to refuse explicitly to save an unsupported mode. The refusal is a temporary protection, not an implementation of the full restore. The solution and the negative controls are R27-K2 in 77.

## A27-K3 — the product tests do not confirm the transfer of the original gain

**A gap of evidence, P2; not a statement about a drop of quality.** In the [product tests](../../../../Tests/KnnDomainPrincipleLearningTests.cs) the change of the winner is checked with FixedChoice by ExampleId; the RU check admits any answer from the memory through Contains, and OR is checked as a separate function. This proves the connection of the API, but not an exact reproduction of the right answers of the original training experiment through the native Unit and the ordinary consumer. What is needed: the training data assigned in 74, the original EXAM/controls and the exact answers by profile, without a new invented set and without multiplying the budget for every assert.

The saved Run-KnnTransferTests.log contains 27 successful addressed tests and the total result 222/223. The only failure is `LogicalDpoPreferenceExample_ProductCreationSiteCensus_StaysAtFive`: two additional production creation sites were present already in the parent of the commit, while the check expected five. This is a **preceding contradiction of the sources**, not a red test proven by a former run. The plan provides for a check of the permitted call sites, not for a blind increase of the constant and not for switching the check off. One log path that is overwritten does not prove two independent attempts either.

The detailed sources, the lines of the tests/log and the limitations are in the [independent package `/root/repair_numerical_audit`](reviews/2026-10-27-kdp-production-source-review.md). The parent reconciled the primary paths of K1/K2; the worker additionally recalculated M1/M2/W1 independently, without substantial remarks. The later HEAD `7e051ca7246efde2864f2bee3a427157063d3cc6` was noticed at the readback; new commits after the original slice are not declared covered by this audit.

## What does not follow from the audit

**Documentary check of the application:** matrix 78 contains exactly 62 unique ID / 56 owners. The readback confirmed all 37 addressed blocks without discrepancies with the inserted text, and a separate block of 74: in total 38 owner files for 44 ID. For the other 18 ID the clarified general contract 03/W is in force. 1270 local file targets of Markdown links were checked in 49 files of the package and of the affected cards: there are no missing targets; this is a check of the paths, not proof of the semantics of every link or of the working order of future commands. The read-only `git diff --check`, taking CRLF into account, finished with code 0. The product tests and training were not performed; the results of the saved runs were only read here.

The positive results are not deleted: P01 really contains an SFT effect by the composition of the rows; P02 really contains 12 updates and a local shift relative to the reference; TTQ02 really reproduced the training weights. The errors of interpretation and of the writer require a targeted correction. Neither the correctness of the mathematics, nor a new plan, nor the number of structural checks passed proves a general admission of the transfer. The new computations of this audit are only arithmetic on data that were saved already.
