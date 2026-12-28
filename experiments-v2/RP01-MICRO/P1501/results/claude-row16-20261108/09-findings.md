# The analysis of the sixteenth row of the queue of experiments (Q016, the retention of an old skill under new training)

Checker: Claude Opus 5 (Extra UltraCode), the working folder `C:\Projects\llm_mvp_core`, the branch `codex/dpo-implementation`.
Date of the check: 08.11.2026. The experiment was not repeated, the model was not trained, the product sources were not changed, the repository was not changed.

## The verdict in two lines

**What is recorded in row Q016 can be believed.** All the numeric claims are derived anew and agreed, including the advance of the optimizer 400→404, all four differences of probabilities to the seventh digit and the expense of the training window.
**The training was real: it is an update of the weights and not a validation, a saving or a restoration.** This is proven from the bytes and not from a record.

## The point of this experiment in plain words

It was checked whether a repetition of an old lesson helps to preserve an old skill when the total number of updates is the same. Both arms start from one and the same saved trained state and make four updates each. There is one difference: arm A learns on the new task all four times (the sign of the difference 4−9), while arm B alternates the new task with the old one (4−9, 9−4, 4−9, 9−4). That is, the total number of updates is equal, while B has half as many showings of the new task.

The result: the repetition really helped the old answer and the exam of the same sign, but paid for this with a loss on the new task and on the second exam. The accuracy did not change in either arm.

## Was the training real: a separate answer

Yes. Five independent signs, all from the bytes:

| Sign of a real training | What is observed |
|---|---|
| Advance of the step counter of the optimizer | 400 → 401 → 402 → 403 → 404 in both arms, read as a 32-bit integer at the offset 12 of the binary file. JSON records were not used |
| Change of the weight values relative to the start | On each of the eight transitions from 892 to 896 trainable values of 896 changed; the largest change of one value is about 1e-5, which agrees with the learning rate 1e-5 |
| Moments of the optimizer | At every step all 896 first and all 896 second moments changed. This is an AdamW accumulation and not a rewritten counter |
| Absence of a substitution of the reference and of the frozen base | 0 changed values of the base in all ten weight files and in all eight transitions; the fingerprints of the frozen part and of the state of the generator before and after match |
| An import of the donor state and not a fresh optimizer | The "before" state of both arms is identical byte for byte to the donor state of the common start (the fingerprint `539d11e925bb`), including all 896 first and 896 second moments |

The experiment need not be repeated: the training took place, the learning precondition of the card is fulfilled (the old answer T1 is right at the start, otherwise the comparison of the retention would be invalid).

## The main numbers derived anew

| What | Recorded in the row | Derived anew by me | How it is derived |
|---|---|---|---|
| Updates per arm | 4 | 4 | the difference of the step counter in the bytes: 404 − 400 |
| Advance of the optimizer | 400→404 | 400→404 | the bytes at the offset 12 of each of the ten state files |
| Difference of logP of the gold one, T1 | +0.0077442 | +0.0077442 | logP of the gold one after B minus after A |
| Difference of logP of the gold one, T2 | −0.0083241 | −0.0083241 | the same |
| Difference of logP of the gold one, E1 | +0.0086613 | +0.0086613 | the same |
| Difference of logP of the gold one, E2 | −0.0068687 | −0.0068687 | the same |
| Forward passes | 54 | 54 | 16 generating + 16 evaluating + 16 on the policy + 6 on the reference |
| Backward passes | 16 | 16 | 8 updates × 2 sides of the pair |
| Updates in all | 8 | 8 | 4 per arm from the bytes |
| Expense of the training window | +10.714 % | +10.713635 % | (32,515,328 − 29,368,856) / 29,368,856 |
| Run time | 3.974 s | 3.9740004 s | the exit receipt |
| Build time | 38.915 s | 38.9153217 s | the build receipt |

There are no divergences in any number. For the expense of the training window my first attempt gave +3.8976 %, because I took the expense of the full window of the arm instead of the training window; the row is right, the error was in my choice of the field, and I corrected it.

## From which bytes every number was obtained

This is a separate column at a direct instruction of the coordinator: the publication is corrupted, therefore it matters where every number was taken from.

| Number | Source of the bytes | Did it agree with another source |
|---|---|---|
| Optimizer step 400→404 | **the pristine original objects** (all 10 state files) | **yes, and this is a separate result:** 8 of 10 files are parsed from disk too, and both sources give the same steps. The two corrupted files (A at step 403, B at step 404) cannot be read from disk at all |
| Optimizer moments: 896 changed at every step | **the pristine original objects** | not derivable from disk: all 10 files are needed, two of them are corrupted |
| Changed weight values per step (892–896) and 0 in the base | **the pristine original objects** (all 10 weight files are corrupted on disk) | not derivable from disk |
| The point of divergence of the arms, step 402 | **the pristine original objects** | not derivable from disk |
| Four differences of logP of the gold answer | the current bytes of `metrics.json` | this file is an ordinary text one, and I compared it with the published tip byte for byte: it matches, it is not affected by the substitution |
| Counters 54 / 16 / 8 | the current bytes of `status.json` and `metrics.json` | the same: identical to the tip byte for byte |
| Times 3.974 s and 38.915 s | the current bytes of the exit and build receipts | the same: identical to the tip byte for byte |
| Expense of the training window +10.714 % | the current bytes of `metrics.json` | the same |
| Fingerprint of the common start | **the disk, the pristine original object and the published pointer alike** | **all three match the one declared by the card** |

In short: everything that is computed from the binary files of the experiment is derived from the pristine original objects; everything that is computed from the text records is derived from the current bytes, and I separately compared these text records with the tip byte for byte. Not one number is derived from a shortened binary file.

## The common trained start: my experiment is not affected

The coordinator named two corrupted common starts and asked me to check which one my experiment uses.

My experiment uses `_shared-learned-starts/h64-rms-row/v1`; this is confirmed by two independent sources: the passport of the card names it directly, and the code of the host sets the same path (`experiments-v2/RP01-MICRO/P1501/Program.cs` line 29, the load of the checkpoint at line 148).

| Check | Result |
|---|---|
| Size of the start on disk | 320620 bytes, structurally complete |
| Was it substituted after the first publication | no |
| The fingerprint declared by the card matches the pristine original object | yes |
| The fingerprint declared by the card matches the published pointer | yes |
| The fingerprint declared by the card matches the file on disk | yes |

**The answer to the direct question of the coordinator:** the fingerprint declared by the card of this experiment matches the **pristine original** object, and at the same time the current published pointer and the disk, because exactly this start was not touched by the substitution. So no acceptance issued for this experiment rests on corrupted bytes of the start.

The two starts of other experiments named by the coordinator I confirm only from the facts of the pointers, without conclusions about their acceptances: `p11-embedding-r29/v1/S1.weights.bin` and `p12-warmup4-r29/v1/S1.weights.bin` were both 320620, became 320618, the deficit is 2, the pristine original objects are present locally. This is outside the boundary of my slice.

## Two independent structural confirmations that the row did not claim

I added these two checks myself, and both agreed; they strengthen the trust in the schedule and in the invariability of the reference:

1. **The point of divergence of the arms.** The weights of A and B are identical byte for byte at "before" and at step 401, and begin to differ exactly at step 402 (893 differing adapter values, then 895, then 896). This is exactly where the schedules diverge for the first time: the first lesson of both is the new task, the second is already different. If the schedule had been recorded wrongly, the point of divergence would have been another one.
2. **Why there are 6 reference passes and not 16.** The reference is unchanged, therefore its logarithms of probability are computed once for every distinct pair. Arm A has one distinct pair, B has two: (1 + 2) × 2 sides = 6. Exactly 6 is recorded, and the per-arm values 2 and 4 match. This confirms at once the schedule and the fact that the reference really did not change, otherwise the caching would have been impossible.

## Why the accuracy did not change although the probabilities shifted

The sign of the difference between the arms is strictly separated according to the gold answer:

| Task | Gold answer | Role | B minus A | Meaning |
|---|---|---|---:|---|
| T1 (9−4) | + | the old lesson, repeated in B | +0.0077442 | the repetition helped |
| E1 (8−3) | + | the exam of the same sign | +0.0086613 | it helped here too |
| T2 (4−9) | − | the new lesson, half as many showings | −0.0083241 | a loss of the new dose |
| E2 (3−8) | − | the exam of the other sign | −0.0068687 | a loss |

The explanation agrees with the mechanism: the repetition of the old lesson with a gold "plus" pulls the mass towards the "plus", helping both tasks with a gold "plus" and harming both with a gold "minus". The shifts here are of the order of thousandths of a nat, too small to flip the sign of the answer, therefore the accuracy stayed 2 of 4 in both arms.

Separately important: the constant answer "plus" gives 2 of 4, and the constant answer "minus" also gives 2 of 4 (this is recorded in the controls of the experiment). So the figure 2/4 by itself says nothing about training, and the experiment honestly does not assert this.

## The negative controls: the prediction is recorded before the launch

The predictions were written to disk into the file `04-negative-control-predictions-written-before-run.json` at 13:44:45, when the folders of the sandbox did not exist yet; the script of the controls reads the predictions from this file and compares the fact with them. All the substitutions are on copies in a separate temporary folder, which was deleted after the work.

| Control | Substitution | Named control | Predicted | Observed | Code |
|---|---|---|---|---|---:|
| Positive | none | all six | everything passes | passed | 0 |
| The strongest: one input number | the step counter in the bytes 404 → 403 | the advance of the step | the updates will become 3 instead of 4 | 3; steps [400,401,402,403,403] | 3 |
| Corruption of the base | one value of the base +1.0 | the invariability of the base | will become 1 instead of 0 | 1 | 3 |
| Corruption of the restoration | one moment of arm B +1.0 | the identity to the donor start | the match will become false | false | 3 |
| Substitution of a reading | logP of the gold T1 of arm B +0.001 | the match of the differences | T1 will become 0.0087442 | 0.0087442 | 3 |
| Shift of the divergence | one adapter value at step 401 | the divergence point 402 | will shift to 401 | 401 | 3 |
| Safety catch | 2 bytes outside the proven class | the class of the difference | will become UNPROVEN, the parse is stopped | UNPROVEN | 3 |

All six are rejected as predicted, each on its own control named in advance; the positive control passed with code 0, that is, the controls do not always fire.

## A finding: the same substitution of binary evidence, and here it is sharper

The experiment published by its commit (`46c4ff4e77e`, 28.10.2026) all ten weight files of 320620 bytes each and all ten optimizer states of 7384 bytes each. Now something else is published: all ten weight files are 320618 bytes each (deficit 2) and two optimizer states are 7383 bytes each (deficit 1), the state of arm A at step 403 and of arm B at step 404. Substituted are **20 of 28** binary files of this experiment.

Both right sizes are not guessed but derived from the definitions of the formats: for the weights the substitution into the table of records gives exactly 320620, for the optimizer 20 bytes of the header plus four adapter records give exactly 7384.

**Why it is sharper here than in the previous row.** There only the weights suffered. Here the states of the optimizer are damaged too, while the product reading is fail-closed: at a mismatch of the length `FromBytes` returns null, and the comment in the source itself says that the caller must stop the route and not start a training with a fresh optimizer. So a continuation of the training from these two published checkpoints would have been not quietly corrupted but rejected in the regular way.

**The limit of my conclusion:** I assert an unfitness by the format, derived from the definition of the format and from the deficit of the size, and I observed my own parser fail on the same two files. I did not execute the product C# code.

**A repair was not assigned and not performed.** Not one file of the experiment was opened for writing. The original untouched objects are available locally for all 28 files, therefore the scientific conclusion of the experiment did not suffer: all the numbers are derived from untouched bytes. The coordinator established that the same late commit shrank 3771 pointers in the whole repository; these 20 are part of the same picture.

## All recorded limits of the row, one by one

| No. | Limit | Verdict | What it is proven by |
|---:|---|---|---|
| 1 | RESULT_RECORDED 28.10.2026, the report in attempt-0001/report.md | CONFIRMED | report.md exists; the heading "P15: replay preserves T1 logP, 8 DPO updates; T2/E2 and allocations are worse" matches the topic of the row; the commit of the experiment 46c4ff4e77e of 28.10.2026 |
| 2 | 4 real DPO updates per arm | CONFIRMED, DERIVED ANEW FROM THE BYTES | The step counter is read as a 32-bit integer at the offset 12 of the binary state of the optimizer: 400 -> 401 -> 402 -> 403 -> 404 in both arms. The difference 404-400 = 4 per arm, 8 in all. JSON records were not used for this |
| 3 | AdamW 400 -> 404 | CONFIRMED, DERIVED ANEW FROM THE BYTES | The donor start gives step 400 (the bytes 90 01 00 00 at the offset 12). The "before" state of both arms is identical byte for byte to the donor one (the fingerprint 539d11e925bb), that is, the moments are imported and not created anew. The final state of both arms gives 404 (the bytes 94 01 00 00) |
| 4 | A = T2 four times | CONFIRMED | schedule.json A = [T2,T2,T2,T2]; metrics.json arm A: T2Exposures=4, T1Exposures=0 |
| 5 | B = T2, T1, T2, T1 | CONFIRMED, SUPPORTED STRUCTURALLY | schedule.json B = [T2,T1,T2,T1]; metrics.json arm B: T2Exposures=2, T1Exposures=2. An independent structural confirmation: the weights of arms A and B are identical byte for byte at "before" and at step 401 and begin to differ exactly at step 402, exactly where the schedules diverge for the first time |
| 6 | T1 retained | CONFIRMED | T1 (the request "C# result sign: 9-4 =", the gold answer "+") is right at the start and right after the training in both arms. The precondition of the card "S0 T1 must be correct, otherwise the comparison of the retention is INVALID" is fulfilled: at the start T1 is right |
| 7 | T2 not learned | CONFIRMED | T2 (the gold answer "-") is wrong both before and after in both arms; the answer stayed "+" |
| 8 | 2/4 without changes | CONFIRMED, WITH AN IMPORTANT RESERVATION | Right answers: 2 of 4 at the start, 2 of 4 after A, 2 of 4 after B. The reservation from the saved controls themselves: the constant answer "plus" gives 2 of 4 and the constant answer "minus" also 2 of 4 (metrics.controls). So the accuracy 2/4 by itself is not evidence of training; the experiment does not claim this either (learned_arithmetic_rule_claimed=false) |
| 9 | Difference of logP of the gold answer B minus A on T1 = +0.0077442 | CONFIRMED, DERIVED ANEW | Derived anew from the saved readings as logP("+") after B minus logP("+") after A: +0.0077442; the divergence from the recorded one is less than 1e-7 |
| 10 | On T2 = −0.0083241 | CONFIRMED, DERIVED ANEW | Derived anew as logP("-") after B minus logP("-") after A: −0.0083241; the divergence is less than 1e-7 |
| 11 | On E1 = +0.0086613 | CONFIRMED, DERIVED ANEW | Derived anew using the gold "+": +0.0086613; the divergence is less than 1e-7 |
| 12 | On E2 = −0.0068687 | CONFIRMED, DERIVED ANEW | Derived anew using the gold "-": −0.0068687; the divergence is less than 1e-7 |
| 13 | A limited benefit to the old answer with losses on the new dose and E2 | CONFIRMED, DERIVED ANEW | The sign of the difference is strictly separated according to the gold answer: both tasks with a gold "plus" (the old lesson T1 and the exam E1) are better in arm B, both tasks with a gold "minus" (the new lesson T2 and the exam E2) are worse. This agrees with the mechanism: the repetition of the old lesson T1 with a gold "plus" pulls the mass towards the "plus". The benefit of the retention is real and measured but is paid for by a loss on the new dose |
| 14 | Allocated in the training window +10.714 % | CONFIRMED, DERIVED ANEW | Derived anew from the per-arm TrainingAllocatedBytes: A = 29,368,856, B = 32,515,328, the difference +3,146,472, which gives +10.713635 % and is rounded to +10.714 %. My first attempt gave +3.8976 %, because I took AllocatedBytes of the full window of the arm instead of the training window; the row is right, the error was in my choice of the field |
| 15 | Transfer HOLD | CONFIRMED AS A DECISION ON A MEASURED BASIS | This is a decision and not a measurement. Its basis is checkable and right: the growth of the expense of the training window +10.714 % exceeds 5 %, therefore a transfer as "without significant deteriorations" is inadmissible. The accuracy did not grow, the rule of the sign is not learned |
| 16 | 54 forward passes | CONFIRMED, DERIVED ANEW BY ADDITION | 16 generating + 16 evaluating + 16 training ones on the policy + 6 training ones on the reference = 54, which matches the recorded total_forward |
| 17 | 16 backward passes | CONFIRMED, DERIVED ANEW | 8 updates times 2 sides of the pair = 16, matches the recorded one. Per arm: 8 backward passes for 4 updates |
| 18 | 8 updates | CONFIRMED, DERIVED ANEW FROM THE BYTES | Independently of the counter: the advance of the optimizer step in the bytes gives 4 per arm, that is, 8. The recorded optimizer_calls=8 and effective_updates=8 match |
| 19 | Exit code 0 | CONFIRMED | exit.json exit_code=0, phase=TERMINAL, pid 12040 matches process_id in status.json |
| 20 | Run time 3.974 s | CONFIRMED | exit.json runtime_seconds = 3.9740004; within the limit of 1200 s assigned by the card |
| 21 | Build time 38.915 s | CONFIRMED | build-1.receipt.json elapsed_seconds = 38.9153217, exit code 0; within the limit of 600 s |
| 22 | There are no repeats | CONFIRMED | In the results folder there is one attempt, attempt-0001, one build receipt, one exit file, one process identifier. There are no folders of a continuation or of second attempts |
| 23 | The reference, the frozen base and the state of the generator were not substituted (a requirement of the card) | CONFIRMED, DERIVED ANEW | My independent parse: 0 changed values of the frozen base in all ten saved weight files against the common start and in all eight step transitions. The fingerprint of the frozen part before and after matches (ccd7ecfcc441), the fingerprint of the state of the generator matches (5d673262ecd1). The recorded reference_unchanged=true, frozen_unchanged=true, rng_unchanged_excluding_step=true are confirmed. The reference is called an independent unchanged copy of the start |
| 24 | There is no gradient clipping (the card: StepVector performs no clipping) | CONFIRMED, CONSISTENT WITH THE CARD | effective.json clipping = "none". Unlike the card P14, here the passport and the implementation are consistent: the card P15 states explicitly "StepVector performs no clipping". The other settings match the passport: learning rate 1e-5, beta 0.1, AdamW 0.9/0.95/1e-8, weight decay 0.01 |
| 25 | The budget of the card is not exceeded | CONFIRMED, BUT THE BACKWARD PASSES ARE EXACTLY AT THE CEILING | The card: 8 updates, training forward ones no more than 32, backward ones no more than 16, plus 16 generations and 16 evaluating ones. The fact: updates 8, training forward ones 22 (16 on the policy + 6 on the reference) of 32, backward ones 16 of 16, exactly at the ceiling, without a margin. Generations 16, evaluating ones 16. Operations above the budget 0 (bootstrap_updates=0, store_calls=0, external_teacher_calls=0) |
| 26 | A control of a constant answer and a control without updates are present | CONFIRMED | metrics.controls: the constant "plus" 2 of 4, the constant "minus" 2 of 4, the denominator 4, the control without updates is "a saved separate start before the readings". Both controls required by the card are in place |
| 27 | Six reference forward passes instead of sixteen | NOT CLAIMED BY THE ROW BUT DERIVED ANEW AS A CONSISTENCY CHECK | The reference is unchanged, therefore its logarithms of probability are computed once for every distinct pair. A has one distinct pair, B has two; (1+2) times 2 sides = 6, which exactly matches the recorded training_reference_forward=6 and the per-arm ReferenceForwards A=2, B=4. This is an independent confirmation of two things at once: the schedule and the invariability of the reference |
| 28 | An independent check by another worker | NOT PERFORMED (and the row does not claim it) | Row Q016 does not claim an independent check. An honest state, not a defect |

Limits analysed in all: 28. Confirmed: 26. Added by me as a consistency check: 1. Not performed and not claimed by the row: 1. There are no refuted limits.

## What this check does not prove

- I did not repeat the experiment, did not train the model, did not build the projects and did not launch the tests.
- The unfitness of the damaged files is derived from the format; I did not execute the product load.
- The absence of external accesses to a teacher is confirmed by the experiment's own counters and not by an independent observation of the network.
- A transfer of the rule of the sign to new families of tasks was not checked by the experiment and is not checkable by me: the panel has only four tasks.
- An independent check of this work of mine by another worker was not performed.
- I do not invent numbers about the agent files: see the service block of the report.

## The files of the proofs

All in `experiments-v2/RP01-MICRO/P1501/results/claude-row16-20261108/`:

| File | What it contains |
|---|---|
| `01-integrity-and-optimizer-step.json` | the integrity of 90 files against the tip, the trace of the substitution of 20 of 28, the optimizer step as it lies on disk |
| `02-training-fact-from-pristine-bytes.json` | the fact of the training from untouched bytes: the steps, the moments, the weights per step, the comparison of the arms |
| `03-panel-counts-times.json` | the differences of probabilities, the accuracy, the counters and the times derived anew |
| `04-negative-control-predictions-written-before-run.json` | the predictions of the controls recorded BEFORE the launch |
| `05-negative-controls.json` | six negative controls and a positive control |
| `06-no-new-calls-proof.json` | a repeated byte check: the state did not change |
| `07-line-citations-verified.json` | the reread references to lines of code and the neighbouring boundaries of the format |
| `08-boundaries-one-by-one.json` | the machine version of the analysis of all the limits |
| `09-findings.md` | this human-readable report |
| `10-shared-start-corruption-scope.json` | which common start the experiment uses, whether it is affected, and what the fingerprint declared by the card matches |
