# The analysis of the fifteenth row of the queue of experiments (Q015, the origin of each side of the pair)

Checker: Claude Opus 5, the working folder `C:\Projects\llm_mvp_core`, the branch `codex/dpo-implementation`.
Date of the check: 08.11.2026. The experiment was not repeated, the model was not trained, the product sources were not changed.

## Verdict

What is recorded in row Q015 **can be believed**. All the numeric claims of the row are derived anew from the saved bytes and the code of that time and agreed, including the main number 896 and both times.
Separately **damage to the published binary evidence** was found, which arose already AFTER the experiment and does not affect its scientific conclusion. A repair was not assigned and not performed.

## What I checked and how it is proven

| What was checked | How | Result |
|---|---|---|
| Integrity of what is saved against the published tip | byte for byte, 100 tracked files; for files under a large-file pointer the size and the fingerprint FROM THE POINTER were compared and not the contents with the pointer | 88 matched byte for byte, 12 pointers matched by size and fingerprint, divergences 0 |
| Fingerprints of the product sources | the recorded ones against `git rev-parse <tip of the run>:<path>` | 16 of 21 matched exactly at the tip of the run; 5 are the experiment host's own files, which were not yet there at that tip (created in the course of the run), they are derived from a later publication |
| The main numeric claim (896 changed q/v values) | a parse of the checkpoints according to the product's format and an element-by-element comparison with the common start S0, from the untouched original objects | 896 changed values of q/v and 0 changed values of the frozen base in all six files of both arms |
| The fact of a real training | the state of the optimizer, the call counters, the bytes of the weights, the product guard | the training is real: a fresh optimizer 0 -> 1, the backward pass and the application of the optimizer were performed, only the q/v adapters changed, the product check was not switched off |
| The negative controls of my own check | 5 substitutions on copies in a separate temporary folder + a positive control | the positive one passed with code 0; all 5 are rejected with code 3 on the controls named in advance |
| The absence of new accesses to the model and of training | a repeated byte check of the saved state before and after my work | 100 of 100 files did not change; S0 still matches the fingerprint declared by the card |

## The main number is derived anew and not just compared

The format of the checkpoint is taken from the product code: `03.TransformerModel/LlmModel.cs`, the method `WriteKeyedCheckpoint`, lines 1449–1473: the label, the version, the kind of the artifact, the fingerprint of the settings, then 16 named records, each with a name, a rank, sizes and values.

The common trained start S0 contains 79936 values, of which the trainable ones are exactly the four records of the query and value adapters:

| Adapter record | Sizes | Values |
|---|---|---:|
| `lora.block_0000.q_proj.lora_a` | 4×64 | 256 |
| `lora.block_0000.q_proj.lora_b` | 64×4 | 256 |
| `lora.block_0000.v_proj.lora_a` | 4×64 | 256 |
| `lora.block_0000.v_proj.lora_b` | 32×4 | 128 |
| **In all** | | **896** |

That is, 896 is not an arbitrary number but the full number of trainable values of the model. The recorded "896 changed q/v values" means that all the trainable values without exception changed, and my independent parse confirmed this: 896 of 896 are changed, 0 of 79040 values of the frozen base are touched. This same number is independently confirmed both by the recorded `model.json` (`trainable_parameters: 896`) and by the recorded `A/update.json` (`adapter_delta`: 256 + 256 + 256 + 128).

## The shift of the probabilities: why the accuracy did not grow

The change of the logarithm of the probability of the right answer after one step (nats), which I derived from the saved readings, matched the report of the experiment to the sixth digit:

| Task | Gold answer | Change of logP of the gold one | Meaning |
|---|---|---:|---|
| T1 (9-4) | + | −0.0034087 | deterioration |
| T2 (4-9) | − | +0.0039582 | improvement, but the sign of the margin is not reversed |
| E1 (8-3) | + | −0.0091128 | deterioration |
| E2 (3-8) | − | +0.0021922 | improvement |

One preference step in favour of the "minus" shifted the mass towards the "minus" equally on all four requests: both tasks with a gold "minus" improved, both with a gold "plus" got worse. The conditional rule of the sign is not learned. The accuracy 2 of 4 matches the control of the constant answer "plus" (also 2 of 4), therefore the accuracy by itself does not prove training, and the experiment honestly does not claim this.

There is no gain specific to arm B, for a stronger reason than a similarity of numbers: **the final weights of arms A and B are identical byte for byte** (the same fingerprint, 0 differing values). The chosen factor influences the preservation of the origin and not the calculation of the training.

## The fact of the training

The training was real and went through the regular product chain:

- a fresh optimizer: `optimizer-before.json` has step 0, the moments are empty; `optimizer-after.json` has step 1, the moments only for the four adapter records; the donor moments of the supervised training were not brought in (`sft_moments_imported: false`), the donor step 400 is checked by a requirement in `Program.cs` line 159;
- real passes: the backward pass was performed 2 times, the application of the optimizer 1 time, the reference forward pass and the forward pass of the model being trained 2 times each, the result `RETURNED`;
- the reference and the frozen base are not touched: `reference_unchanged: true`, `frozen_unchanged: true`, the fingerprint of the frozen part before and after is the same; the same is confirmed by my independent comparison of bytes (0 changed values of the base);
- the restoration from the assigned start: `Program.cs` lines 181–182 load the checkpoint S0 and restore the state of the random number generator; the fingerprint of S0 declared by the card is checked by a requirement in line 157;
- the native participants are recorded in `native-members.json`, including `ContinuousLearning.FileDpoPairStore.Add/1`, `GetAll/0` and `DPO.DpoTrainer.CreateForProjectLora/11`.

**The product checks were not switched off.** The first attempt ended with a refusal of the product, and the mending consisted in satisfying the guard and not in bypassing it: the field of the passport of origin (`TrainingTeacherProvenance`), which was not there at all before, was added to the experimental carrier. The guard stayed in place: `14.ContinuousLearning/Feedback/FileDpoPairStore.cs` lines 2499–2504 reject a pair with an unfit authorship of the sides, and lines 2792–2805 declare the authorship fit only with a nonempty passport of the pair with a canonical fingerprint of the training contents.

## The negative controls of my check

All the substitutions were performed on copies in a separate temporary folder; not one file of the experiment was opened for writing. The sandbox was cleaned after the work.

| Control | Substitution | The control named in advance | Prediction | Fact | Exit code |
|---|---|---|---|---|---:|
| Positive | none, untouched copies | all five | everything passes | passed | 0 |
| The strongest: one input number | one adapter value is returned to the value of S0 | `C1_changed_qv_count_equals_896` | will become 895 instead of 896 | became 895, refusal | 3 |
| Corruption of the frozen base | one value of the base is changed by +1.0 | `C2_frozen_base_unchanged` | will become 1 instead of 0 | became 1, refusal | 3 |
| An unproven class of difference | 2 bytes that do not belong to the proven class are deleted | `C3_difference_class_proven_cr_before_lf` | the safety catch will stop the parse | stopped it, refusal | 3 |
| Corruption of the declared start | one byte is flipped in a copy of S0 | `C4_s0_declared_hash_matches_card` | the fingerprint will diverge from the card | diverged, refusal | 3 |
| Swap of the sides | the kinds of the authors of the sides are swapped | `C5_per_side_authorship_matches_gold` | 2/2 will become 0/2 | became 0/2, refusal | 3 |

The last control is exactly the negative acceptance that the card itself requires ("Swap provenance or a loss of one side is detected"): the swap of the sides is detected by the independent gold.

## A finding: the published binary evidence was substituted after the experiment

This is **not** a defect of the experiment and **not** a defect of the product saving of the weights. This is a corruption of already published evidence by a late mass commit.

| What | Value |
|---|---|
| The commit of the experiment itself | `8db2eeefd6f`, 28.10.2026, "P14: preserve 2/2 side authors; complete two DPO updates with accuracy 2/4" |
| What it published | the object `0e69ae4286…`, size **320620** bytes, structurally complete |
| The commit that substituted it | `187b54b8844`, 02.11.2026, "local bin files", 6240 files |
| What lies there now | the object `55ba1acc8a…`, size **320618** bytes, 2 bytes shorter |
| Scope | exactly 6 of the 12 binary files of the experiment (the weights and the checkpoints of both arms); the 6 optimizer files are not affected |
| The proven class of the difference | exactly two deletions of the byte `0x0D` that stood before `0x0A`, at the offsets 36124 and 56972, the same in all six files |

Why 320620 is the right size and not "lawful too": it is not guessed from a coincidence but derived from the table of records of the format. Substituting the 16 records of S0 into the formula of the format gives exactly 320620; S0 on disk has exactly 320620 bytes, is parsed completely and leaves 0 extra bytes. A file of 320618 bytes is not a whole number of values with any header and breaks the parse inside the table of records.

The current setting of the repository is not to blame: `git check-attr` for these paths gives `text: unset` (the rule `*.bin filter=lfs diff=lfs merge=lfs -text` is in force), and the common start S0 is stored with the right size 320620. The damage came together with the late commit.

**A restriction of the conclusion:** I assert an unfitness by the format, derived from the product definition of the format and from the deficit of the size. I did not launch the product `LoadCheckpoint` over these files, therefore I do not claim an observed load failure.

**A repair is not assigned and was not performed.** Not one file of the experiment was opened for writing. The original right objects of all 12 files are available locally in `.git/lfs/objects`, and their fingerprints match the pointers of the commit of the experiment, therefore the scientific conclusion of the experiment did not suffer: the main number 896 is derived exactly from the untouched original bytes.

## All recorded limits of the row, one by one

| No. | The recorded limit | Verdict | What it is proven by |
|---:|---|---|---|
| 1 | RESULT_RECORDED 28.10.2026, the report in attempt-0001/report.md | CONFIRMED | report.md exists and is readable; the heading "P14: the origin of the sides of the pair is preserved; the accuracy did not grow", the date 28.10.2026, Q015 / P14-PRIMARY-01 |
| 2 | A/B authorship 1/2 -> 2/2 | CONFIRMED | A/carrier.json RejectedKind=DeterministicGenerator (reduced to the kind of the chosen side); B/carrier.json RejectedKind=LocalModel; gold.json chosen_author=DeterministicGenerator, rejected_author=LocalModel; the match with the gold: A 1 of 2, B 2 of 2; A/materialization-admission.json and B/materialization-admission.json confirm that this reached the materializer and not only the store |
| 3 | Exact texts 3/3 in both | CONFIRMED | metrics.json arms[].exact_texts = 3 and texts_preserved = true in both arms; carrier.json of both arms carry the same Prompt/Chosen/Rejected |
| 4 | One real DPO update per arm | CONFIRMED | A/update.json and B/step-return.json: ApplyOptimizer CompletedCalls=1, Backward CompletedCalls=2, ReferenceForward=2, PolicyForward=2, Outcome=RETURNED; metrics.json arms[].updates=1; the trained bytes differ from S0 exactly in the q/v adapters |
| 5 | Fresh AdamW, step 0 -> 1 | CONFIRMED | A/optimizer-before.json Step=0 and entries=[] (the moments are empty, the donor SFT moments are not brought in); A/optimizer-after.json Step=1 with four records exactly for the q/v adapters; inputs.json records donor_sft_step=400 and sft_moments_imported=false; Program.cs line 159 requires donor.Step==400 |
| 6 | 896 changed q/v values | CONFIRMED, DERIVED ANEW FROM THE UNTOUCHED BYTES | The format is taken from 03.TransformerModel/LlmModel.cs, WriteKeyedCheckpoint (lines 1449-1473). S0 contains 16 records, 79936 values in all, of them the q/v adapters: lora.block_0000.q_proj.lora_a 256 + q_proj.lora_b 256 + v_proj.lora_a 256 + v_proj.lora_b 128 = 896. In all six saved weight files of both arms exactly 896 values of q/v are changed and exactly 0 values of the frozen base (of 79040). The conclusion is obtained from the original untouched objects published by the experiment itself |
| 7 | Accuracy 2/4 -> 2/4 | CONFIRMED | before.json: T1 right, T2 wrong, E1 wrong, E2 right = 2 of 4; after.json of both arms: the same answers "+, +, -, -" = 2 of 4; metrics.json correct_before=2, correct_after=2 |
| 8 | T1 retained | CONFIRMED | T1 (the request "C# result sign: 9-4 =", the gold answer "+") is right both before and after in both arms; metrics.json retained_T1=true |
| 9 | T2 not acquired | CONFIRMED | T2 (the gold answer "-") is wrong both before and after. The margin in favour of the gold answer stayed negative: before -0.1984263, after -0.1854410 nat. There is a shift in the needed direction, but the sign is not reversed; metrics.json T2_acquired=false |
| 10 | A common shift of logP of both arms, not a gain of B | CONFIRMED, DERIVED ANEW | The change of logP of the gold answer: T1 -0.0034087, T2 +0.0039582, E1 -0.0091128, E2 +0.0021922 nat; it matched the report of the experiment to the sixth digit. One step shifted the mass towards the "minus" equally on all four requests. There is no gain specific to B, for a stronger reason: the final weights of arms A and B are identical byte for byte (the same sha256, 0 differing values), that is, the chosen factor influences the preservation of the origin and not the calculation of the training |
| 11 | T1 and E1 got worse | CONFIRMED, DERIVED ANEW | T1 margin 1.8612363 -> 1.8519468 (worse by 0.0092895); E1 margin -0.4788566 -> -0.4897926 (worse by 0.0109360). These are exactly the two tasks with a gold "plus"; the two tasks with a gold "minus" (T2, E2) improved. The behaviour agrees with one preference step in favour of the "minus" |
| 12 | The current per-side mechanism is confirmed, and no new product defect is found | CONFIRMED | B carried both different kinds of authors through FileDpoPairStore.Add/GetAll and the materialization without a loss. The loss in A is created deliberately by the experimental carrier itself (source-manifest.json patch: "A rejected kind := chosen kind") and not by the product. The product check is active all the while: FileDpoPairStore.cs lines 2499-2504 reject a pair if the authorship of the sides is unfit |
| 13 | The first exit with code 1: a missed bound passport of the local carrier, 4 Forward / 0 updates | CONFIRMED IN SUBSTANCE, THE WORDING IS INEXACT | failure.json: counts forward=4, backward=0, updates=0, store_add=1, so the numbers of the row are right. The verbatim refusal: "P1401_NATIVE_REFUSED: Store.Add: INVALID_DPO_PAIR: DPO pair side authorship is invalid", that is, the text is about the authorship of the sides and not about the passport. The cause is nevertheless exactly the passport: FileDpoPairStore.cs lines 2792-2805 declare the authorship of the sides fit only with a nonempty TrainingTeacherProvenance of the pair with a canonical TrainingContentSha256. Before the mending the carrier PairCarrier had no field Provenance at all (visible from source-initial/PairCarrier.cs), therefore the passport was lost at the round trip. The conclusion: the meaning of the row is right, but the verbatim refusal code is different |
| 14 | The continuation with code 0 reused the acquisition and the "before" readings | CONFIRMED | Program.cs in the continuation mode reads before.json, acquisition.json and S0-state.json instead of a repeated generation, compares the former counters (the requirement CONTINUATION_PRIOR_STATE_MISMATCH: forward==4, updates==0, store_add==1, get_all==0), compares the identity of S0 (CONTINUATION_S0_DIFFERS) and the fingerprint of the rejected text (CONTINUATION_ACQUISITION_MISMATCH); continuation-link.json records "reuse ... no repeated Generate" |
| 15 | In all 20 Forward / 4 Backward / 2 updates | CONFIRMED, DERIVED ANEW | status.json and metrics.json: forward=20, backward=4, updates=2. The decomposition: 4 Forward from the failed first attempt are carried over into the continuation, plus 8 per arm (4 training ones + 4 readings) = 20; backward 2+2=4; updates 1+1=2; operations above the budget 0 (extra_scoring_forwards=0, bootstrap_updates=0) |
| 16 | Add 3 = 1 failed prerequisite + 2 successful ones | CONFIRMED | status.json: store_add=3, failed_prerequisite_add=1, planned_arm_add=2 |
| 17 | GetAll and Prepare 2 each | CONFIRMED | status.json: store_get_all=2, materializations=2 |
| 18 | Run time 6.1218 s | CONFIRMED, DERIVED ANEW | attempt-0001/exit.json runtime_seconds=4.1475725 plus continuation-01/exit.json runtime_seconds=1.9741973 = 6.1217698 s, which is rounded to 6.1218 |
| 19 | Build time 67.1799 s | CONFIRMED, DERIVED ANEW | attempt-0001/build-1.receipt.json elapsed_seconds=58.7335689 plus continuation-01/build-1.receipt.json elapsed_seconds=8.4463591 = 67.179928 s, which is rounded to 67.1799 |
| 20 | There were no external accesses to a teacher | CONFIRMED WITHIN THE LIMITS OF WHAT IS RECORDED | status.json external_teacher_calls=0; carrier.json Provenance SourceKind=DeterministicNoExternalTeacher, InvocationCount=0, TeacherOutputUsedForTraining=false. The limit: this is the experiment's own counter and not an independent observation of the network |
| 21 | An independent check by another worker | NOT PERFORMED (and the row does not assert it) | In the report of the experiment the check is not named as performed; row Q015 does not claim an independent check. An honest state and not a defect |
| 22 | The card requires "native clipping" in the DPO settings | REFUTED RELATIVE TO THE CARD (a finding and not an error of the executor) | The passport P14-PRIMARY-01 lists "AdamW .9/.95/1e-8, decay .01, native clipping". The recorded model.json: "native StepVector performs no clipping; no experimental clipping added". That is, the setting named by the card is absent in the native path. The executor acted rightly: added no clipping of his own and honestly recorded this. This is a defect in how the card sets the task, subject to a decision of the card's author |
| 23 | The upper budget 2 updates / 4 Backward / 20 Forward is not exceeded | CONFIRMED, BUT THE CEILING IS COMPLETELY EXHAUSTED | The actual 20 / 4 / 2 are equal to the upper bound and not below it. There is no excess (0 extra operations), but there is no margin either: 4 Forward went to the failed first attempt. A remark for planning, not a violation |
| 24 | A control of a constant answer is present | CONFIRMED | gold.json constant_plus_control_correct=2 and metrics.json the same: the constant answer "plus" gives 2 of 4. The actual accuracy 2 of 4 equals this control, that is, the accuracy by itself does not prove training. The experiment does not claim this either: accuracy_gain_claimed=false, learned_rule_claimed=false |
| 25 | A negative control of the same carrier | CONFIRMED | negative-control.json: "pure serialization; no Store/model/training", both arms with two identical kinds of authors give identical carry-overs, equal=true. This is the control required by the card: with matching kinds the losing carrier is indistinguishable from the preserving one, that is, the factor shows itself only where the kinds really differ |

Limits analysed in all: 25. Confirmed: 23. Refuted relative to the card: 1. Not performed (and not claimed by the row): 1.

## Two refuted or clarified limits: these are findings and not errors

1. **The card requires "native clipping", which is absent in the native path.** The passport lists "AdamW .9/.95/1e-8, decay .01, native clipping", while the recorded state says: "native StepVector performs no clipping; no experimental clipping added". The executor acted rightly: added no clipping of his own and honestly recorded the divergence. This is a defect in how the card sets the task, for a decision of its author and not a defect of the execution.
2. **The wording of the row about the first refusal is inexact in its letter but right in essence.** The row says "a missed bound passport of the local adapter"; the verbatim refusal of the product is "DPO pair side authorship is invalid". The cause is nevertheless the passport: the authorship of the sides is recognized as fit only with a nonempty passport of the pair. The numbers of the row (4 Forward / 0 updates) are right.

## What this check does not prove

- I did not repeat the experiment and did not train the model; all the numbers are derived from the saved bytes and the code of that time.
- I did not launch the build, the tests and the product load of the checkpoints.
- The absence of external accesses to a teacher is confirmed by the experiment's own counters and by the passport of origin and not by an independent observation of the network.
- 1400 lines of 8711 in `AGENTS.md` were read; I do not pass off a sample as a full reading.
- An independent check of this work of mine by another worker was not performed.

## The files of the proofs

All in `experiments-v2/RP01-MICRO/P1401/results/claude-row15-20261108/`:

| File | What it contains |
|---|---|
| `01-saved-bytes-integrity.json` | the byte-for-byte integrity of 100 files against the tip `5991c66a09b` |
| `01b-saved-bytes-integrity-new-tip.json` | the same against the tip `00a50d654bd`, which moved during the work |
| `02-source-fingerprints.json` | 21 recorded fingerprints of sources against the tip of the run |
| `03-host-source-fingerprints.json` | five of the host's own files that were absent at the tip of the run |
| `04-rederive-896-qv-values.json` | 896 derived anew from the current (damaged) bytes with a safety catch |
| `05-binary-evidence-substitution.json` | the substitution of six binary files by a late commit |
| `06-rederive-896-pristine.json` | 896 derived anew from the untouched original objects and a comparison of arms A and B |
| `07-negative-controls.json` | five negative controls and a positive control |
| `08-no-new-calls-proof.json` | a repeated byte check: the state did not change |
| `09-boundaries-one-by-one.json` | the machine version of the analysis of all the limits |
| `10-findings.md` | this human-readable report |
| `11-line-citations-verified.json` | the reread references to lines of code and the neighbouring boundaries of the format |
| `12-final-integrity-recheck.json` | the final byte recheck after all the proofs were written |
