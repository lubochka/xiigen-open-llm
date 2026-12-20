# Corrections by the audit 1–129: what was done on 25 October 2026

The audit ["Which experiments 1–129 need to be executed anew"](2026-10-25-rerun-audit-01-129.md)
assigned to eleven experiments a correction of the reporting **without a new training** and to one experiment —
a re-setup. This document records what of the assigned is done.

**No training was started.** Not one new training step, not one new model call,
not one new checkpoint. All the work is a reading of already saved files and a writing
of corrections next to them. Not one historical report and not one historical readings file is
changed or rewritten.

## Done 11 of 11 reporting corrections

### Nine corrections of the cost accounting

In the passports of these nine experiments it is written "200 training lessons and 2 preference steps". The raw
files say otherwise. The correction lies in the result catalogue of every experiment under the name
`BUDGET-CORRECTION-2026-10-25.md`.

| Experiment | Node | Lessons per arm (actually) | Total lessons with the common preparation | Preference steps (actually) |
|---:|---|---:|---:|---:|
| 70 recalibration | CDR02 | 200 | 260 | **22** |
| 72 prevention | CDP01 | 200 | 260 | **7** |
| 76 growth of the repair budget | CDG02 | **250** | 310 | 2 |
| 80 cut-off source | CDG06 | **170** | 230 | 2 |
| 82 break and late budget | CDG08 | **300** | 360 | 2 |
| 83 late set for the repair | CDG09 (second generation) | **400** | 460 | 2 |
| 94 repair by lessons against preferences | CDG20 (second generation) | **190** | 250 | **3** |
| 95 ten preference steps | CDG21 | **190** | 250 | **12** |
| 96 curve by the number of steps | CDG22 | **180** | 240 | **62** |

### Two corrections of the wording of the conclusion

| Experiment | Node | What is corrected |
|---:|---|---|
| 44 index of training rows | IDX01 | The general negative wording erased the measured positive training axis: the time of the training section 22.2294 → 19.2621 ms and the processor time 31.25 → 15.625 ms. The correction returns both sides: the training section is faster, the memory is worse by 8 200 bytes, the total phase is worse. [Correction](../../../experiments-v2/RP01-MICRO/IDX01/a001/results/REPORT-CORRECTION-2026-10-25.md) |
| 47 reuse of the query norm | HNQ01 | The headline "there is no gain" was wider than the data: on the warm section the training time 100.7398 → 83.0755 ms and the processor time 109.375 → 78.125 ms, whereas on the main section it is worse (3.1809 → 3.9071 ms). The correction separates the two sections. [Correction](../../../experiments-v2/RP01-MICRO/HNQ01/results/REPORT-CORRECTION-2026-10-25.md) |

## How the numbers are checked

The numbers of the audit are **not taken on trust**. Each is checked directly by the files on the disk:

- the number of training lessons of an arm is the length of the dose curve of this arm
  (`<arm>/dose-curve.json`);
- the number of preference steps is the number of receipt files
  (`<arm>/checkpoints/dpo_step_*.json`), one receipt per executed step.

All nine numbers of preference steps matched the audit exactly: 22, 7, 2, 2, 2, 2, 3, 12, 62.
All nine sums of lessons per arm matched: 200, 200, 250, 170, 300, 400, 190, 190, 180.

**A trap found during the check, recorded here so that it is not repeated.** The separate records
of recalibration, prevention and recovery (`recalibration-curve.json`,
`prevention-curve.json`, `recovery-dpo.json`) describe **the very same** steps as the receipts.
If one adds the receipts to these records, one gets a double count: for experiment 70 it gives 42
instead of 22, for experiment 96 — 122 instead of 62. I made exactly this error at the first check and
caught it by a comparison with the number of receipts; the right count is by the receipts.

## What remains from the audit

One item remains — **the re-setup of experiment 43** (shifted context). The audit directly forbids
repeating the former scenario and requires a corrected card first, because the former
setup has three defects: the studied factor is not distinguished on the assigned material,
the qualification of the initial state was not a condition of continuation, and the cost of the preparation
is under-counted threefold. The audit separately says that **it did not establish a suitable compatible donor for this
task**, therefore the new card must first resolve this question, and not
assign a run.

## The limit of this work

This is a correction of the accounting and of the wordings by the saved data. It neither proves nor refutes
any content conclusion of the corrected experiments, does not restore the full consumption of the processor
and memory and is not a new measurement.
