# A recount of all the numbers by my own arithmetic

The way: each number of the report and of the summary is recounted from the row-by-row answers in
`arms.json` and `before.json`/`after.json` and not taken from the words of the report.
Nothing was started: this is an analysis of saved evidence.

## The accuracy and the count of the answers

| Assertion (where) | My check | Total |
| --- | --- | --- |
| The cold state 1 of 4, a share of 0.25 (the summary, the report line 76) | `before.json`: E1/E2/E3 a miss, E4 a right refusal; 1/4 = 0.25 | matched |
| The limit of a constant answer 1 of 4, the best is "always refuse" (the summary, the report line 69) | I recounted all the constant strategies: "refusal" 1, «банк» (a bank) 1, «берег» (a shore) 1, «файл» (a file) 1; the maximum 1/4 = 0.25 | matched |
| The limit of a constant answer on the three training rows 1 of 3 (the summary) | «банк» (a bank) 1, «берег» (a shore) 1, «файл» (a file) 1; the maximum 1/3 | matched |
| Arm A: examination 2 of 4, a share of 0.5 (the report lines 76–77) | `arms.json` arm A: E1 wrong, E2 right, E3 right, E4 a false acceptance; 2/4 = 0.5 | matched |
| Arm A: wrong ones 1, false acceptances 1, misses 0 (the summary) | exactly so row by row | matched |
| Arm B: examination 4 of 4, a share of 1.00 (the report lines 76–77) | E1 right, E2 right, E3 right, E4 a right refusal by a blank; 4/4 = 1.00 | matched |
| Arm B: refusals-blanks 1 (the summary) | E4 answers `bootstrap-en_ru` with the confidence 0.5 | matched |
| Arm A on the training rows 2 of 3 (the report line 80) | the controls: t01 wrong, t02 right, t03 right; 2/3 = 0.6667 | matched |
| Arm B on the training rows 3 of 3 (the report line 80) | all three controls are right | matched |
| The reading of the component: A 2 of 4, hits 4, "there is no match by the topic" 0 (the report lines 81, 98–101) | E1 a hit «берег» (a shore) with the reference «банк» (a bank): wrong; E2 right; E3 right; E4 a hit «берег» (a shore) with a refusal required: wrong; 2 right, 4 hits | matched |
| The reading of the component: B 4 of 4, hits 3, "there is no match by the topic" 1 | E1 «банк» (a bank), E2 «берег» (a shore), E3 «файл» (a file) are right; E4 "there is no match by the topic", which is the right behaviour | matched |
| The mutation: B fell from 4 to 2 by the answers (the report line 120) | the swapped lessons: E1 wrong, E2 wrong, E3 right, E4 a right refusal; 2/4 | matched |
| The mutation: B fell from 4 to 2 by the component | E1 «берег» (a shore) wrong, E2 «банк» (a bank) wrong, E3 right, E4 the refusal is right; 2/4 | matched |
| The mutation: A remained 2 of 4 (the report line 123) | E1 right, E2 wrong, E3 right, E4 a false acceptance; 2/4 | matched in the sum, see remark 1 below |
| The control of the fidelity of the copy «ИДЕНТИЧНО» (identical), discrepancies 0 (the report line 36) | all 4 answers, all 4 names of the path, the map of 2 records and all 4 readings of the component matched arm A literally | matched |

## The training and the state

| Assertion | My check | Total |
| --- | --- | --- |
| 3 records assigned, 3 performed, in both arms (the report line 83) | arm A: rows trained 3; arm B: calls of the teacher 3, records 3 | matched |
| Arm A: 2 different keys, 1 overwritten (the report lines 82, 103–104) | `after.json`: the map of the product arm = {bank → «берег» (a shore), file → «файл» (a file)}; three lessons, two keys, the lesson (bank, finance) is overwritten | matched |
| Arm B: 3 different keys, 0 overwritten | the map = {finance␁bank → «банк» (a bank), general␁file → «файл» (a file), river␁bank → «берег» (a shore)} | matched |
| Before the training there is no trained unit, after it there is; the fingerprint of the copy changed | `before.json` "NO_TRAINED_UNIT", both copies are empty in all four dictionaries; `after.json` the fingerprint a3f6b178… → 92fa4b3f… | matched |
| 9 pairs in the memory of neighbours for three lessons, "three keys per lesson" (the report line 139) | `after.json` 9; by the code of the host of the experiment three calls of the addition of a pair for each lesson (the signature, the prefix signature, the structural signature): 3 × 3 = 9 | matched |
| "they are the same in both arms" about the memory of neighbours (the report line 140) | only two numbers are recorded in the code of the host: `KnnStore.Count` of arm B and of the cold copy (0). **The number of arm A does not exist anywhere in the evidence** | **did NOT match: not measured** |

## The budget

| Assertion | My check | Total |
| --- | --- | --- |
| Planned 6 lessons / 18 accesses / 8 readings (the report lines 55–57) | the arithmetic of the card: 2 trainings × 3 = 6; 4 + 4 + 4 + 3 × 2 = 18; 4 × 2 = 8 | matched |
| Actually exactly as many: 6 / 18 / 8 | confirmed both by the summary and by the journal of the output of the run | matched |
| Beyond the budget 9 lessons / 16 accesses / 12 readings (the report lines 62–65) | my independent recount by `arms.json`: the control of the fidelity of the copy 3 lessons, 4 cold + 4 examination = 8 accesses, 4 readings; the check of the mutation 3 + 3 = 6 lessons, 4 + 4 = 8 accesses, 4 + 4 = 8 readings. In all 9 / 16 / 12 | matched to one |
| `actual_total` = 32 with `planned_total` = 26 | 6 + 18 + 8 = 32, and the "26" of the passport adds up only 18 + 8. These are **different units in one pair of fields**. The report (lines 58–60) itself explains this; `metrics.json` itself contains no explanation | a discrepancy of units, disclosed in the report, not in the JSON |
| The full actual expense is not brought together anywhere | my calculation: 6 + 9 = 15 lessons, 18 + 16 = 34 accesses, 8 + 12 = 20 readings, in all **69 operations** against 32 in the field `actual_total` | a gap of the exposition, the numbers agree |

## Acquired and lost

| Assertion | My check | Total |
| --- | --- | --- |
| Arm A acquired 2 (E2, E3), lost 1 (E4) (the report lines 144–147) | cold: all three meaningful rows are a miss, E4 a right refusal. After: E2 and E3 became right (2 acquired), E4 from a right refusal became a false acceptance (1 lost) | matched |
| Arm B acquired 3 (E1, E2, E3), lost 0 | E1–E3 from a blank to a right translation, E4 remained a right refusal | matched |
| — | **the row E1 of arm A went from "a miss" to "confidently wrong" (confidence 0.99) and got neither into "acquired" nor into "lost"** | a gap of the accounting, see remark 2 |

## The time and the memory

| Assertion | My check | Total |
| --- | --- | --- |
| Arm A: 60.7 ms for three lessons (the report line 129) | `metrics.json` 60.7491 ms. But in `arms.json` for the same arm `elapsed_ms` = **63** is recorded | **two different numbers for one and the same: a discrepancy of 2.25 ms (3.6 %)** |
| Arm B: 12.7 ms | `metrics.json` 12.7096 ms; there is no second number for B in the evidence | matched |
| B − A = −48.0 ms (the report line 130) | 12.7096 − 60.7491 = −48.0395 | the arithmetic is right |
| Allocated A 290 856, B 275 208, the difference −15 648 bytes | 275 208 − 290 856 = −15 648; this is −5.38 % | the arithmetic is right |
| "The numbers are not comparable as a speed-up" (the report lines 130–133) | I confirm by the code: arm A goes through the product machine with a parsing of a batch and a measurement of the accuracy, arm B through a distribution of lessons without the machine; A is executed first, the warm-up was not controlled | the reservation of the report is right and obligatory |
| Held by the heap after A 670 472, after B 833 168 (the report line 133) | the numbers are cumulative: "after B" includes what is held from A. They must not be read as a difference of the arms (+162 696 bytes, +24.3 %); the report does not call them a difference, but it does not directly warn about the cumulativeness either | the numbers are right, the interpretation requires a reservation |
| The peak of the process 45 723 648 bytes, common for the run; the processor time is not measured; the layers of a model are not applicable | all three are recorded honestly exactly so | matched |
| The total time of the run 2 382.9 ms | 2382.9334 ms | matched |

## An independent confirmation by a second artifact

`run-stdout.log` of the run, written at the moment of the work, repeats the same totals:
6 (+9), 18 (+16), 8 (+12), the limit 1 of 4, cold 1 of 4, A 2 of 4, B 4 of 4,
the component A 2 of 4, the component B 4 of 4, "the sensitivity to a mutation: the metric
fell", exit code 0. There is not a single discrepancy with the summary. This is a second
independent carrier of the main numbers.

## Remarks

**Remark 1, about the mutation of arm A.** The sum 2 of 4 really did not
change, but inside it everything changed: the map of arm A became {bank → «банк» (a bank)}
instead of {bank → «берег» (a shore)}, the answer E1 became right, E2 wrong. The wording of the field
`note` in `metrics.json` ("the permutation of the topics is not observable for it") is **wrong** for
the state and the row-by-row answers: the permutation is observable there,
it is not observable only in the sum. The report (lines 124–126) conveys this same thought
more exactly and itself adds a reservation about the rows that changed. That is, the text of the report
is stricter here than the machine field.

**Remark 2, about the accounting of the losses.** The classes "acquired" and "lost"
are defined through "was right / became right". The transition "honestly kept silent →
confidently lied" (E1 of arm A, confidence 0.99) does not get into either class and
therefore disappears from both figures. The report describes a similar deterioration of the honesty
in words for E4, but not for E1. This is a gap of the measuring instrument and not an error of the count.

**Remark 3, there is nothing to check with.** The processor time by arms, the share
of the own expense of memory of each arm in the peak of the process, the number of pairs of neighbours in
arm A: there is no source in the evidence. This is recorded as "not measured", and so it
must remain; a zero must not be put in.

## The total of the recount

Of 31 checked assertions: **27 matched to the last digit**,
1 is not measured but claimed as measured (the memory of neighbours is "the same in both
arms"), 1 is two different numbers for one quantity (the time of the training of arm A:
60.7 against 63), 1 is a mismatch of units in a pair of fields of the budget (disclosed in
the text of the report, not disclosed in the JSON itself), 1 is an inexact wording
of a machine field about the observability of the mutation in arm A.
No juggling of the numbers in favour of a success was found in any place.
