# 79. Audit of the later KNN corrections and of experiments P03–P05 — 27 October 2026

The phase: **READ_ONLY_RESEARCH + Markdown**. This audit has no launches of tests, of a build, of inference and of training, and no changes of product/runner/data/weights. The saved results of other people's runs are read as evidence. The previous remarks are in [76](76-new-transfers-and-experiment-evidence-audit-2026-10-27.md), the new plan is [80](80-followup-repair-plan-2026-10-27.md), the propagation of the requirements is [81](81-followup-contract-coverage-2026-10-27.md).

## The changes under check and the boundary

| Commit | Content | Decision of the audit |
|---|---|---|
| a27d3507373 | P03: backward off/on | The real training stretch and the control are confirmed; a general transfer of the change is not proposed because of a regression |
| c2a3f0f77cb | Census of the places where preference examples are created | Checked separately from the source and the saved logs in an independent package |
| 103c8c50ce1 | Correction of P02 | The commit changes only the index; by itself it does not close writer/metadata |
| f447e421540 | Capture of the KNN passport | The bypasses of the admission described in 76 are corrected in the source; this is not a full qualification of KDP |
| 1fe55ce63c6 | P04: rejected x / the opposite sign | Real native DPO, answers 2/4 in both arms; there is no assignment of a new algorithmic transfer |
| 236b2d27bf0 | Q005 is recorded | A result row does not equal an update of all the continuation pointers |
| 10c8f4063ba | Refusal to capture a configured KNN | The temporary protection against a loss of the mode is implemented; the full restore of the catalogue is not implemented yet |
| 2f31dc31611 | P05: response sum/mean | The updates are performed, but the training qualification and the reader require a correction |
| 11447281c01 | Q006 is recorded | The training remainder of P05 cannot be closed by the status RESULT_RECORDED |

At the first current reading HEAD is already `3c4c3c771e5`: P06 and the row Q007 have appeared. For navigation its terminal receipt was read, but the semantics of P06 **are not part of this audit**. The checkout also contains an unfinished repair of P02 by someone else (`DpoMetrics.cs`, `PreferenceSeparationReport.cs`, tests and Program). It is preserved and separated from the published 103c8c50ce1.

The identity of the working source that was read additionally (SHA256): P0501/Program.cs — `2f4bf9ea12716ec5a3165f858074618c8e2d5a6eb92faa09c92cebf437c567f6`; P0201/Program.cs — `6cb230b1f18218e42c4c538c20761c757916e0128e8e5516f31da0dedb0da63a`; 11.DPO/DpoTrainer.cs — `1b26a3e509941011baa940f9be94670925244b5acc7e63dd72a823841f35af9f`. This records also the working P02, which cannot be attributed to one published commit yet.

The relevant sections of AGENTS/CLAUDE and of the skills architecture/planning/plan-review/generated-code-review/readability/human-readable-architecture/prompt-patch-authoring were applied; the human-communication dictionary was read. A full load of the large files is not claimed. The independent researcher is `/root/knn_repair_followup`; its package is [KNN source review](reviews/2026-10-27-knn-repairs-followup-source-review.md).

## A28-L1, P1 — P05 accepts a change of the weights as a sufficient training qualification

In [Program:959–963](../../../../experiments-v2/RP01-MICRO/P0501/Program.cs:959) validity is obtained only from `Delta.MaxAbsolute>0` of both arms. The [saved status](../../../../experiments-v2/RP01-MICRO/P0501/results/attempt-0001/status.json) therefore contains VALID_FOR_NAMED_UNIT, although [metrics](../../../../experiments-v2/RP01-MICRO/P0501/results/attempt-0001/metrics.json) contains 0/8 before/after for both arms, 0/2 EXAM and 0/2 retention. This contradicts Luba's rule and the card itself: 0→0 does not qualify a training comparison.

The fact of eight optimizer updates, 32 presentations of pairs, 128 training Forward and 64 Backward is preserved; this is not INVALID_NO_TRAINING. The right separation: execution TERMINAL_OK, real_training_performed=true, **learning_validity=INVALID_UNQUALIFIED_BEFORE / INVALID_ZERO_TO_ZERO for the declared consumer**, the training goal is OPEN. After the right reader is restored, a targeted revision of exactly the corresponding group is admissible; hash/shift must not be presented retroactively as learned behaviour.

WRONG: both sets of weights changed ⇒ the training goal is fulfilled. CORRECT: a real writer + the assigned consumer + a non-zero qualification before retention/restore, or a real acquisition after a cold start.

## A28-L2, P1 — the donor skill is checked by another stopping rule

[Program:264–270](../../../../experiments-v2/RP01-MICRO/P0501/Program.cs:264) adds donor rows with a one-character gold. But [391–401](../../../../experiments-v2/RP01-MICRO/P0501/Program.cs:391) generates 8 tokens for all rows without EOS and compares the whole answer after removing only the trailing spaces. The original donor and [P03:302](../../../../experiments-v2/RP01-MICRO/P0301/Program.cs:302) check this skill with 1 token.

In [before.json](../../../../experiments-v2/RP01-MICRO/P0501/results/attempt-0001/before.json), `arm_a[R-T1]` and `arm_b[R-T1]`, raw begins with `+xEN-`, then contains replacement characters; gold=`+`, GeneratedTokenCount=8, StopReason=LENGTH_LIMIT, Correct=false. The first right character was preserved, but the contract of the check was replaced. This is a proven cause of the false zero **retention T1**, and not proof that all the other zeros have the same cause: the new prompts and the word answers are not qualified either.

WRONG: to replace the one-character donor consumer with an eight-character one and call the result a loss of the former skill. CORRECT: to keep donor prompt/tokenizer/decoder/stop/maxTokens; for the new variable length to train and check the completion of the answer separately. A new answer must not be cut to the length of the gold, and a right prefix must not be considered a full answer.

## A28-C1, P2 — wrong parameters of native DPO found in 22 cards

[P04 report:111](../../../../experiments-v2/RP01-MICRO/P0401/results/attempt-0001/report.md:111) and [P05 report:270–285](../../../../experiments-v2/RP01-MICRO/P0501/results/attempt-0001/report.md:270) honestly note the divergence. The source: [DpoTrainer:381–387](../../../../11.DPO/DpoTrainer.cs:381), the constructors 428/505 and ApplyOptimizer1299: weight decay=.01, clipping is not performed on this path. In 21 filled PRIMARY passports the common text promised decay0/clip1. This is an error of the author of the passports, not a reason to change the product silently to fit the template.

The exact common fragment is corrected in all 21 cards that were found; an additional form was found and corrected in P122, in total 22. P01 separately clarifies the boundary of the SFT/DPO configuration. The list is in 81. Separate SFT settings and diagnostic ablations are not changed: for example, P03 explicitly requires a fresh AdamW with decay0 and clip1, which [Program:242/367](../../../../experiments-v2/RP01-MICRO/P0301/Program.cs:242) really sets. A check of the single word "optimizer" does not replace a passport that keeps SFT/DPO separate.

## A28-N1, P2 — the result is in the queue row, but the entry points to an experiment that is performed already

At the HEAD that was read the rows Q004–Q007 are already RESULT_RECORDED, however the first instruction of the index still named Q004 as the next one at the old e1aeda; the same was in 00-README and in the continuation prompt. This is a repeated defect of navigation. The current first unexecuted PRIMARY is Q008/P07; the open training repair of P05 is kept separately and does not give a permission to perform the old attempt-0001 anew. The navigation entries are reconciled; the recording of a new result must update them together.

## P03/P04: what is really confirmed

P03: the source [of the ablation:106–133](../../../../experiments-v2/RP01-MICRO/P0301/src/A/NoBackwardAblationStep.cs:106) removes backward, clears the gradients and leaves the optimizer call; B [Program:391](../../../../experiments-v2/RP01-MICRO/P0301/Program.cs:391) calls native SFT. Fresh optimizer/decay0 remove the movement from the old momentum. In [report](../../../../experiments-v2/RP01-MICRO/P0301/results/attempt-0001/report.md) A changes 0/896 weights, B 896/896; the loss of the answer T1 improves 1.347864→1.117266, but the answers go 2/4→1/4. This is a local training result with a substantial regression, not a ground to transfer such a dose/mode as a common default. The correctness of all derivatives is not proven by the experiment.

P04: [Program:336–424](../../../../experiments-v2/RP01-MICRO/P0401/Program.cs:336) checks the immutability of the chosen side, masks/lengths and the difference of the rejected token. The counters [537](../../../../experiments-v2/RP01-MICRO/P0401/Program.cs:537) are taken from the observer CompletedCalls, not from the budget; 64 Forward are not declared fictitious here. The final metrics are rightly separated from the pre-update StepMetrics. In [report](../../../../experiments-v2/RP01-MICRO/P0401/results/attempt-0001/report.md) both arms really learn, but the right answers 2/4 do not change; A/B use different rejected, therefore their reward margins are not a common measure of the quality of the choice of a pair. The useful observations are preserved, no new algorithmic FIX is added. The clarification of DpoMetrics continues the existing repair 77/M1–M2, and is not duplicated.

## P05: mathematics, a small shift and the limit of the conclusion

The saved difference of the changes of length_bias_index equals 0.0001610815525055; relative to A's own shift this is 3.7327%. The number is not deleted and is not renamed into zero. The absence of repetitions means that the stability is not established; without an estimate of the numerical error it does not prove a concrete limit of resolution. The historical note DIFFERENCE_BELOW_DEFENSIBLE_RESOLUTION remains an interpretation of the author, and not a measured error. The first obstacle to the transfer here is not the small percentage, but L1/L2 and the absence of a qualified effect of the new consumer.

The raw sum over a long answer is usually lower because of the additional negative terms. However, DPO uses `β[(Scπ−Srπ)−(Sc_ref−Sr_ref)]`; with π=ref the whole margin equals 0 regardless of the length. Therefore the original raw "length penalty" 42.97 is not by itself proof of a logical error of DPO. The mean changes the objective and the scaling of the gradient; forward and backward must use one denominator. The transition 2/4→3/4 from the change of the scorer on unchanged weights is a comparison of readers, not an acquisition of the model. The hypothesis is useful, but does not get an automatic product default under the exception for logical errors.

## P02 and the open product requirements

103c8c50ce1 changes only 00-execution-index.md. A separate PreferenceSeparationReport computation and tests have appeared in the working directory: this is an unfinished parallel change, not proof of a closure by this commit. In the source that was read [Program:546](../../../../experiments-v2/RP01-MICRO/P0201/Program.cs:546) still returns SftWallMs=0d, and writer500 writes it: 77/W1 remains open. We preserve the historical benefit of P02 and the correction of its interpretation.

## Confirmed KNN closures and the remaining checks

The independent [source review](reviews/2026-10-27-knn-repairs-followup-source-review.md) confirms: Create reads the Descriptor once and captures all five fields; a ReadOnlyCollection is given to the outside, Rank uses the captured weight, the arrays of the built-in markers are copied. A27-K1 is closed at the level of the checked source for the listed bypasses. This is not proof of the purity of an arbitrary callback.

Capture rejects a non-empty catalogue before the snapshot is declared restorable. The first stage of K2 is closed; the manifest still does not contain the configuration, load builds the Unit without it, therefore the full restore is OPEN. K3 is OPEN too: the checks of Contains(storedOutputs) and of immutability after the attack do not reproduce the exact RU/OR expected-answer gain of the experiment.

The census justifiably takes two additional product sites into account and excludes copies that are not compiled; this is not a simple fitting 5→7. But a literal scan does not prove the semantic coverage of target-typed new/alias/compiled membership. The live exact selector in [TESTING.md:1631](../../../../docs/TESTING.md:1631) was still StaysAtFive; in this documentary audit it is corrected to StaysAtSeven. The actual selection and execution of the test were not launched. For future changes it is required to check that the number of exactly the expected selected tests is not zero.

The surviving logs that were read confirm 231/231, a separate census1/1 and the class 83/83. For the claimed 235/235 and the mutation runs no separate receipt was found: NOT_VERIFIED, and not "did not happen". In the message "30 of 35, exactly four failed" one outcome remains without an analysis; without the raw fail/skip list its status cannot be established. The historical log that gets overwritten does not confirm all the later commits. A full recognition of 74/FIX-KDP/E2E-KDR as ready does not follow from these repairs.

The researcher /root/knn_repair_followup also independently confirmed the counterexample L1/L2 from Program and before/after of P05; this is an addressed check, not a repetition of the training and not proof that the whole numerical reduction is wrong.
