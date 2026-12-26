# E-DPO-SFT-ORDER: change only the order of two real stages

The domain: the documentation of code. The executor is the default model of the session; a checker was not involved.

**execution_status: COMPLETED.** The producer and the consumer went through with the code 0; the actual budget equals the assigned one; the consumer has zero common updates and common readings.

**learning_validity: VALID_FOR_NAMED_UNIT.** The common start is qualified: all four rows were wrong before the preparation and right after it. The arms start from weights identical bit for bit, the reference and the base tensors did not change in either arm, both optimizers are created before the first edit on the same parameter objects.

**hypothesis_status: NO_MEANINGFUL_DIFFERENCE_IN_VALID_COMPARISON.** The order of the stages gives a measurable but vanishingly small difference: the final states diverge by 0.035% of the total shift, the retention and the examination match.

| Passport | Value |
|---|---|
| Training unit | policy `rp01-csharp-small/v1`, adapters q/v, rank 8 |
| Common start | `h512-order-mixed/v1`, 1000 lessons in 34.7 min, all four rows are mastered, step 1000 |
| Restoration | the weights, the generator and the optimizer of the lessons from step 1000; the optimizer of the preferences is fresh, step 0 |
| Factor | the order: arm A, the preferences, then lessons S1 and S2; arm B, lessons S1 and S2, then the preferences |
| Budget per arm | 1 preference update, 2 lessons, 8 diagnostic readings, 2 states of the assessment, 4 generations per state |
| Raw data | `A/metrics.json`, `B/metrics.json`, `pair-summary.json`, the receipts of the assessment for four states |

## The negative control is passed

| Reconciliation | A | B |
|---|---|---|
| Starting weights | matched bit for bit | matched bit for bit |
| Frozen reference after the stages | did not change | did not change |
| The 39 base tensors | did not change | did not change |
| Steps at the end | preferences 1, lessons 1002 | preferences 1, lessons 1002 |

## What came out

| Arm A: the order | Error | Margin | Shift of the weights, L2 | Maximum per weight | Time |
|---|---:|---:|---:|---:|---:|
| 1. preferences | 0.277489 | 1.483827 | 0.00230736 | 1.007e−05 | 18 584 ms |
| 2. lesson S1 | 0.011223 | — | 0.02081096 | 0.00051636 | 1 393 ms |
| 3. lesson S2 | 0.013142 | — | 0.01752742 | 0.00050472 | 1 385 ms |

| Arm B: the order | Error | Margin | Shift of the weights, L2 | Maximum per weight | Time |
|---|---:|---:|---:|---:|---:|
| 1. lesson S1 | 0.011227 | — | 0.02080958 | 0.00051533 | 1 304 ms |
| 2. lesson S2 | 0.013138 | — | 0.01751535 | 0.00050646 | 1 340 ms |
| 3. preferences | 0.281239 | 1.463837 | 0.00230738 | 1.007e−05 | 18 002 ms |

| Retention, a forced feed | Before (both arms) | A after | B after |
|---|---:|---:|---:|
| D-T1 | 0,000853 | 0,001005 | 0,001004 |
| D-T2 | 0,000912 | 0,001102 | 0,001102 |
| S1 | 0,000830 | 0,000867 | 0,000867 |
| S2 | 0,000764 | 0,000780 | 0,000780 |
| All four entirely right | yes | yes | yes |

| Examination, 4 tasks | Right directions | Sum of the margins |
|---|---:|---:|
| Before the stages, both arms | 2 of 4 | −0.59540 |
| A after | 2 of 4 | −0.54144 |
| B after | 2 of 4 | −0.54062 |

| Total | A | B |
|---|---:|---:|
| Shift of the weights from the start, L2 | 0.03162499 | 0.03161401 |
| Maximum per weight | 0.00102697 | 0.00102887 |
| Bit-for-bit equality of the final weights | no | no |
| Time of the stages, ms | 21 362 | 20 646 |
| Peak of the working set, bytes | 1 132 277 760 | 924 786 688 |

## The gains and the deteriorations

The main thing is the incommensurability of the stages. A lesson goes at a learning rate of 0.001 and moves the weights by 0.0208 and 0.0175 in norm; a preference update at a learning rate of 0.00001 and by 0.0023: nine times less in norm and fifty times less per separate weight. Therefore a rearrangement decides nothing: the final states diverge by 0.000011 with a total shift of 0.0316.

The only trace of the order is visible in the preference stage itself: when it goes after the lessons, its margin is lower: 1.463837 against 1.483827, that is, by 1.3%. The lessons slightly wash out the gap between the good and the bad answer. There is no reverse influence: the errors of the lessons match to the fifth digit.

The deteriorations side by side: the retention sank slightly, identically in both arms (for example 0.000853 → 0.001005), all four rows remained entirely right in the process. The examination shifted in the better direction identically in both arms, the number of right directions did not change. The time and the peak memory are observations of one start per arm without an established causality.

## The limit of the conclusion and the candidate of a change

One A/B, a fresh process per arm, a fixed order, without repetitions. What is proved on this root, these four rows and these learning rates: the order of the stages does not give a practically significant difference, and the measurable trace is limited to the margin of the preference stage itself. What is not proved: comparable learning rates of the stages, a larger number of preference updates, held-out examples, another composition of the lessons. Free generation is not taken into the conclusions.

The candidate is in `candidate.md` next to it. This experiment did not give a useful measured gain that requires a record in the summary list of changes. The product code did not change.
