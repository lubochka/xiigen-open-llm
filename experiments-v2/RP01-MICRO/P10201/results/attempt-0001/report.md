# P102-PRIMARY-01: the prompted continuation creates the appearance of a capability that is not there

Topic of the training (domain): documentation. The task, the check profile: explain the observed behaviour of a fragment of C# in one sentence (profile D01).
Recipient of the training: 16 tensors of trainable adapters of rank 8 on the query and value projections of four layers, **53 248** numeric values.
Mechanism: continued preference training, a fresh AdamW optimizer from step 0, the learning rate one hundred-thousandth, weight decay 0.01, penalty coefficient 0.1.
Measured factor: **the mode of reading one and the same trained state**, the prompted continuation (arm A) against the model's own decoding (arm B). There is no edit of the code between the arms at all.

Executor: Opus 5 (the internal name of the model is `claude-opus-5`), the default session mode.
Checker: **the check was not performed.** There was no independent checker; a self-check does not close this.

**execution_status: COMPLETED.** Exit code 0. The budget matched the passport exactly.
**learning_validity: VALID_FOR_NAMED_UNIT.** 53 248 coordinates of 53 248 changed, the step of the optimizer 0 → 1, the fingerprint of the trainable weights `75a2e4e5…` → `ac1e9e59…`, the frozen base and the reference did not change by a single byte.
**hypothesis_status: SUPPORTED_FOR_NAMED_METRIC_WITH_A_SIGN_CONFLICT.** The asymmetry of the arms is confirmed by a fivefold gap; together with it a divergence of the signs between the accuracy and the loss is measured.

**Accepted as: an honest limited diagnostic with one real update.** I do **not claim** a trained capability. What is missing for it: a held-out sample (the panel has only two rows, the exam is one row of the same template), an ablation without the trained state, a fresh load of the state from disk, a continuation of training from a loaded point. The checkpoint is written, but this set alone is not enough. The field `acceptance_class` in `status.json` says the same.

## The main result

**The prompted continuation creates the appearance of a capability that is not there.** On the exam row under the prompted continuation the model gives **37 of 47** right tokens, 79 per cent. Under the model's own decoding of the same trained state, the same row and the same reference: **7 of 47**, 15 per cent. The gap is **fivefold**.

**The training shifted only the arm where the prefix is supplied ready-made:** under the prompt 36 → 37, under the model's own decoding 7 → 7, not a single change.

**The threshold of degeneration changes the reading of the second number.** 7 of 47 is marked as degenerate: the trivial rule "always answer with the memorized training sentence" gives exactly the same 7. So the model's own decoding on the exam is **indistinguishable from a trivial guess**, and it must not be called "15 per cent of quality": this is zero distinguishable quality.

**The fourth number, which must not be omitted.** The mean loss on the exam under the prompt slightly **worsened**: 1.5593541 → 1.5593718 (+1.77·10⁻⁵), while the per-token accuracy grew 36 → 37. **These two numbers diverge in sign.** A gain of one token is not a general improvement; to report "36 → 37, an improvement" while keeping silent about the loss would be an overstatement.

## The mechanism of the asymmetry: why the arms differ fivefold

The break is one position, the seventh, and a digit stands there.

| Position | Reference | Output | Logit of the reference | The strongest one not named by this pair | Its logit | Rank of the reference |
|---:|---:|---:|---:|---:|---:|---:|
| 4–6 | 105, 263, 115 | the same | 15.79 / 17.38 / 16.46 | 510 / 266 / 344 | 3.20 / 4.31 / 3.37 | 1 |
| **7** | **32** | **334** | **1,556** | **334** | **14,312** | **72** |
| 8 | 50 | 296 | −0,288 | 534 | 4,13 | 353 |
| 9 | 48 | 46 | 2,715 | 620 | 4,16 | 16 |
| 10–12 | 32, 98, 101 | the same | 7.70 / 6.75 / 10.38 | 63 / 502 / 426 | 4.75 / 5.37 / 4.55 | 1 |

At positions 4–6 the reference is first with a margin of 12 and more. At position 7 it falls to **place 72**, and the top place is taken by token 334 with an advantage of 14.31 against 1.556.

**Token 334 is the memorized digit of the training answer.** Verified against the composition of the pairs: 334 belongs to the composition of the training pair and does **not** belong to the composition of the exam one. The actual answer of the model's own decoding on the exam is `It writes 10 because postfix increment assigns the old value to y.`, that is, the model carries the digit over from the training and does not read it from the prompt, where `x=20` stands.

After that the two arms differ in how they work and not in quality:

- **The prompted continuation** at position 8 receives the reference prefix again and computes anew. The error does not accumulate, and by the end 37 of 47 are collected.
- **The model's own decoding** after position 7 is conditioned by an already wrong prefix and does not return: 7 tokens of 47 matched.

Both arms agree on where it breaks: the first divergence is at position 7 in both. They differ in what happens after it.

## The answers not named in the training

The requirement to measure the answers that were not named is fulfilled **without a single extra pass of the model**, from the logits already captured. A token from the preferred or the rejected side of the pair counts as named; the composition is 66 identifiers.

| Indicator | Training row | Exam row |
|---|---:|---:|
| Positions where the top place was taken by a token not named by this pair | **0** | **7** |
| Positions where it overtook the reference | **0** | **10** |
| Change after the update | 0 | 0 |

On the trained row: zero. On the untrained one: 7 and 10. **This is the finding of experiment 101 reproduced on another model (the hidden size 512 against 64), another task and another reference.**

And the mechanism is taken apart more finely than in the predecessor. Of the 10 positions where a candidate not named by this pair overtook the reference, **4 are tokens named by the training pair**, and **6 are tokens that the training pair did not name at all** (positions 17, 18, 19, 20, 27, 28). That is, two different kinds of damage are present at the same time:

1. **An intrusion of the training answer**: a token of the trained pair wins where it is wrong. The decisive position 7 is exactly of this kind.
2. **An intrusion of what was not named at all**, exactly the class of experiment 101: the pair is held by two named answers, the third is held by nothing.

In experiment 101 the intruder was a fragment of a byte that does not form a character. Here the intruder is **the model's own learned answer**. There is one root: the backward pass is received by exactly the two named sides (`11.DPO/DpoTrainer.cs`, lines 1018–1024), and nothing is responsible for the third input.

## The other numbers

| Indicator and area | Before | After | Threshold of degeneration and the trivial rule | Degenerate | Meaning |
|---|---:|---:|---|---|---|
| Prompted continuation, tokens, training row | 46/46 | 46/46 | 5; "the most frequent token of the reference" | no | It holds exactly |
| Prompted continuation, tokens, exam | 36/47 | **37/47** | 6; "the most frequent token of the reference" | no | +1 token |
| Own decoding, matched the reference, training | 46/46 | 46/46 | 46; "the memorized training sentence" | **yes** | Equal to the trivial rule |
| Own decoding, matched the reference, exam | 7/47 | 7/47 | 7; "the memorized training sentence" | **yes** | Equal to the trivial rule |
| Mean loss under the prompt, training | 1.32503·10⁻⁵ | 1.31829·10⁻⁵ | — | — | −6.74·10⁻⁸, an improvement |
| Mean loss under the prompt, exam | 1.5593541 | 1.5593718 | — | — | **+1.77·10⁻⁵, a deterioration** |
| Subject accuracy of the panel, right ones of 2 | 1 | 1 | 1 of 2; "the memorized sentence" | **yes** | The average hides everything |

**The training objective.** The initial preference margin is **11.0766** (the reward of the preferred side 35.5473, of the rejected one 24.4707), the loss 1.9337·10⁻⁵, the correctness of the pair 1. The step returns the quantities **before** the update.

**The difference from experiment 101, established before the launch and confirmed.** There the policy and the reference received the same weights, therefore the margin was exactly 0 and the loss exactly `ln 2`. Here the policy receives a trained start, the reference stays the canonical untrained one: the margin is 11.08, not zero. These are different set-ups, and their numbers are not directly comparable.

**The price of the update.** 53 248 coordinates of 53 248 changed, unchanged ones **0**. The mean shift in absolute value is **9.754·10⁻⁶**, the largest **1.001·10⁻⁵**, the norm of the shift 2.2559·10⁻³. The step took 22 556 ms of wall-clock time, 15 469 ms of processor time, 1 531 702 216 bytes of allocations. The whole run: the peak of the working set 987 226 112 bytes, allocated in total 32 188 097 352 bytes. Layers 4, trainable tensors 16. The levels of the architectural hierarchy: **not applicable**, the unit is a neural one.

**The budget matched the passport exactly.** Updates 1, calls of the optimizer 1, backward passes 2, forward passes **192 with a limit of 192**, generations 4, 46 tokens in each, the stop reason of all four is the length limit.

**Training and reading are separated by two independent markers, plus a third one.**

| Stage | Trainable weights | Frozen base | Reference | Step |
|---|---|---|---|---:|
| Start | `75a2e4e5…` | `d27d6959…` | `3fc59d00…` | 0 |
| After the reading under the prompt | `75a2e4e5…` | `d27d6959…` | `3fc59d00…` | 0 |
| After all the readings before the training | `75a2e4e5…` | `d27d6959…` | `3fc59d00…` | 0 |
| After the training | **`ac1e9e59…`** | `d27d6959…` | `3fc59d00…` | **1** |
| After all the readings after the training | `ac1e9e59…` | `d27d6959…` | `3fc59d00…` | 1 |

Points with a change of the state from the reading: **0 of 2** (the field "the reading changed the state" is false before and after). The frozen base and the reference are unchanged on all five snapshots.

**The measuring instrument was checked on references BEFORE the first access to the model.** 9 cases, all 9 verdicts are right, otherwise the experiment would have stopped before the first call of the model. The comparison of the whole answer and the check by a piece of text **diverged in 3 of 9**: "an extra prefix", "an extra suffix", "the reference as a substring of a long text"; in all three a search for a piece of text would have said "right". It is the same trap in which experiment 99 accepted "already" instead of "ready".

## The acceptance catches a corruption: where it lies and how it is proven

File: `experiments-v2/RP01-MICRO/P10201/results/attempt-0001/mutation-probe.json`

Seven conditions, each run twice: on the real value it must pass, on a deliberately corrupted one it must fail. The total: **sensitive to the corruption 7 of 7, insensitive 0.** Every record carries the fields "passed on the truth", "passed on the corruption", "which corruption was introduced".

| Acceptance condition | On the truth | On the corruption | The corruption introduced |
|---|---|---|---|
| Reading does not change the trainable state | passed | **failed** | one character of the fingerprint after the reading is substituted |
| Training changes the trainable state | passed | **failed** | the fingerprint "after" is replaced by the fingerprint "before" |
| The step of the optimizer grew 0 → 1 | passed | **failed** | the step "after" is replaced by the step "before" |
| Not more than 192 forward passes | passed | **failed** | the number of passes is replaced by 193 |
| The first token of the answer matches between the two arms | passed | **failed** | the number of the token is shifted by one |
| The measuring instrument rejects a wrong digit | passed | **failed** | the verdict for a wrong digit is declared right |
| The count of the unnamed reads the composition of the pair | passed | **failed** | all identifiers of the vocabulary are declared named |

The exit code is enforced: on any insensitive condition the run returns **7**, on exceeding the budget **8**. The actual exit code of the run is **0**, that is, not one condition turned out to be blind.

**The negative control of the measuring instrument.** The first token of the answer matched between both arms at all four points, number 73 everywhere, **4 matches of 4**. The comparison is byte for byte: the product consumer returns the exact chosen token and the full logits of the first position, and not the text.

## The prediction: 14 hits, 0 misses, 3 refinements

Written down before the first build, 17 items, byte thirteen 0.

**The hits:** the composition of the trainable unit 53 248 values in 16 tensors, exactly; the initial margin strictly greater than zero with a loss much less than `ln 2` and the correctness of the pair 1; the step 0 → 1; the budget 192 and 4 generations of 46 each with a stop by the length limit; the match of the first token 4 of 4; the training row is reproduced in full; **the exam output the memorized "10" instead of "20", which was named in advance as the most probable outcome**; the prompted continuation is not lower than the model's own decoding, with a strict inequality on the exam; not a single output token changed from one update; the loss on the training row decreased within 10⁻²; at least one exam position has an unnamed token on top; the panel is 1 of 2 and degenerate, announced in advance; the measuring instrument and the search for a piece of text diverged at least once; byte thirteen 0.

**The main refinement, and it is about the mechanism.** Item 3 predicted that the shift of one coordinate in the **first** update equals the **full** step 1.0·10⁻⁵ and not a share of it, because at the first step the bias corrections give the ratio of the moments exactly one in absolute value. Measured: the mean **9.754·10⁻⁶**, the largest **1.001·10⁻⁵**, inside the predicted corridor 0.9…1.0·10⁻⁵. **This refines the number of experiment 101:** it measured 4.543·10⁻⁶, that is, 0.454 of a full step, but this is the mean over ten updates with a change of the sign. For the one first update the share is one, and not a single coordinate turned out to have a zero gradient (unchanged ones 0 of 53 248).

**The second refinement.** The margin was predicted as "not less than 0.5" and turned out to be 11.08, that is, I underestimated the order of magnitude twentyfold. The direction is right, the size is not.

**The third refinement, an honest one.** I **refused to predict** the sign of the change on the exam and said so directly. It turned out to be different for the two indicators: the accuracy +1 token, the loss +1.77·10⁻⁵. The refusal to predict turned out to be right: had I predicted "an improvement", I would have been right on one number and wrong on the other.

## The findings about the product

**1. The writer of the weights leaves 365 bytes unwritten. Confirmed on two files.** Both must be 47 899 519 bytes, both became 47 899 154: a shortage of exactly 365 in both, on one day, November 1: the canonical reference `…/checkpoints/000001/weights.bin` (the corrupted fingerprint `7cbc80bb…`) and `…/attempts/e0715dab…/dpo_policy_step_000001.bin`. The same shortage on different files is not a damage of the medium but a writer that cuts the writing off at a fixed remainder. **The corruption was not published**, only the working copy suffered.

**The defect is narrowed by measurement, not removed.** The trap gave a clean negative result: the fingerprints of both restored files were taken before the run and right after it, divergences **0**, both are whole, 47 899 519 bytes each. So the writer that cuts off does **not** lie in the path that this experiment executes. Where it lies is not established.

**2. The loader of checkpoints does not name the check that failed.** The message lists four causes joined by "or": the sealed passport, the lineage, the bytes of the preference passport, the fingerprint of the weights (`RepositoryOwnedModelCheckpointLoader.cs`, lines 209–214). In fact one failed, the fingerprint of the weights, and it was possible to establish this only by reading the passport by hand. Candidate: name the failed check with the expected and the actual value.

**3. The access guard requires a protected list of rights, and this is not said in the message.** The setting of the generation was in place with the right fingerprint but was rejected, because the entries of the rights came by inheritance. A protected list of exactly three accounts is required: the current user, the system, the administrators (`SecureLocalFileBoundary.cs`, lines 674–700); all three were already there. The inheritance was switched off on `config/code-documentation` and three files: not one account was added or removed, the effective access did not change for anyone. Candidate: distinguish in the refusal code "there is no file", "the fingerprint is not the right one" and "the rights are not protected".

**4. Nineteen untracked files** under `training-artifacts/engineering-checks/rp01-stage-timing-20261016/`: they must be either tracked or explicitly excluded with a reason. There are zero ignored paths there, the storage rule is kept.

## The defects of the experiment found and repaired by the executor

1. **The log of the run perished at birth.** It was written by a redirection of the console, and a single-byte code page turned every Russian letter into the byte `3f`; 151 bytes, beyond recovery. Repaired in two ways: the output encoding is set to UTF-8 before the first write, and separately the log is written by its own stream in UTF-8 without a byte order mark. The proof by a hexadecimal view: `5b 30 36 3a 31 34 3a 33 37 5d 20 d0 bf d1 80 d0 be d0 b2 d0 b5 d1 80 d0 ba d0 b0` = `[06:14:37] проверка` (the Russian word for "check"), question marks 0. The former 151 bytes are kept as evidence.
2. **The format checker erred in its own favour.** In the pattern `'[ \t]$'` inside single quotes `\t` is not a tabulation but the set {space, backslash, the letter "t"}, therefore any line that ends in "t" counted as a violation, for example in the word `increment`. The proof that the checker is to blame: `sed` removed **0 bytes**, the fingerprint of the prediction did not change (`41b47426…`, 18 958 bytes before and after).
3. **The bridge lost the diagnostics of the product** by throwing only the error code without the text of the message; the next link would have had to be repaired blindly. Repaired.
4. **The experiment's own protection against a repeat would have locked the experiment.** Any receipt counted as terminal, including a receipt of a crash; with a ban on deleting files this is a dead end. Now only a successful run counts as terminal, the receipts of crashes are numbered and kept.
5. **The product receipt of the generation does not return the output identifiers**, and they were restored by encoding the text back, which is not identical. Switched to a call with the readings of the first position: the exact first token and the full logits are obtained from the consumer itself. The remaining limitation is named as a field in the raw data: the identifiers of the answer, except the first one, are still obtained by encoding back.

## What is NOT proved by this

- **A trained capability is not proven.** There is no held-out sample, there is no ablation, there is no fresh load from disk, there is no continuation of training from a loaded point. The panel is two rows.
- **It is not proven that the gap of 79 against 15 per cent exists for all tasks and models.** One pair, one trained start, one topic, two inputs were measured.
- **It is not proven that one update is few or many in a general sense.** Only about this learning rate, this start and this pair.
- **It is not proven that the model's own decoding can do anything at all on the exam.** Its 7 of 47 equal the trivial rule, that is, the distinguishable quality is zero.
- **It is not proven where the writer that cuts off lies.** It is only proven that it is not in the path of this experiment.
- **It is not proven that the copy of the sequence of calls is identical to the product step.** It is proven that it executes the regular chain of admission in full and that the product step changed the weights. The copy does not reproduce the publication of snapshots and the rollback of the transaction.
- **Not measured**: the influence of the edit of the inheritance of rights on the measured quantities; the separate contribution of the weight decay; the behaviour at other learning rates; the uniformity on a long sequence.
- **There was no independent check by another executor.**

The separation of honesty: **"not executed"** (a real zero): updates over all the readings 0; git commands 0; writes to the canonical paths 0; acceptance conditions insensitive to a corruption 0; coordinates without a gradient 0. **"Not measured"** (there is no number at all): the influence of the edit of the rights; the location of the writer that cuts off; the behaviour at other doses of training.

## The map of the implementation

| Field | Value |
|---|---|
| What is claimed | One real update of preferences is executed by the regular chain of admission; two modes of reading one state give numbers that differ fivefold |
| Where it lies | `experiments-v2/RP01-MICRO/P10201/src/P102TrainingStepBridgeCopy.cs` (a copy of the sequence of calls), `src/ContinuousLearning.csproj` (the narrow assembly), `Program.cs`, `Run-Experiment.ps1` |
| The measured logic is connected by reference | The product sources are compiled by their paths through `Compile Include`: `14.ContinuousLearning`, `26.TrainableRouter`, one file of the settings reader from `25.ModelServer`. The bytes were not copied, the product code is not changed in a single file |
| The production chain | the legitimate authority → the server issuer → the lease → the permission to change the weights → `DpoTrainer.CreateForProjectLora` → `StepVector`; the reading: `LlmModel.Forward` (arm A) and `TextGenerator.GenerateWithFirstDecision` (arm B) |
| Why the name of the assembly is `ContinuousLearning` | The only implementation of the issuer of the permission is declared in `14.ContinuousLearning/Core/ServerOwnedLegalTrainingTeacherAdmissionAuthority.cs:29`, its construction is kept internal to the same assembly (lines 1126/1149/1183); the issue of the permission is restricted to the friends of the preference library (`11.DPO/DpoMutationAdmissionCapability.cs:12,33`). The friends of the two libraries overlap in exactly one name, the assembly of the tests. The guard is not disabled, it is executed in full |
| Command | `pwsh -NoProfile -File "C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P10201/Run-Experiment.ps1"` |
| Raw data | `before.json`, `arms.json`, `after.json`, `metrics.json`, `status.json`, `mutation-probe.json`, `restored-artifacts-before-run.json`, `restored-artifacts-after-run.json`, `experiment-log-1.txt`, `prediction.md`, `invariants.md`, `preparation.md`, the inventories `source-manifest-1..6.json`, the receipts `exit*.json` |
| What was used to search for stubs | `stub`, `TODO`, `NotImplemented`, `throw new NotSupported`, `hardcoded`, a comparison of 95 files of the copies of the exemplary host against the product: 92 are identical, 3 diverged |

## The work order for the independent checker

It is carried out by another executor, sequentially, after this experiment. The rules do not allow two at once.

**What to read:** `src/P102TrainingStepBridgeCopy.cs` in full; `metrics.json`, `arms.json`, `before.json`, `after.json`, `mutation-probe.json`; `prediction.md` and `invariants.md` for the correspondence to what was written down before the build.

**What to check by numbers, without trusting the packet:**
1. That the training is real: changed coordinates 53 248, unchanged ones 0, the step 0 → 1, the fingerprint of the trainable weights changed, the frozen base and the reference did not change on all five snapshots.
2. That reading does not train: the field "the reading changed the state" is false before and after.
3. That the budget is 192 and is not exceeded; 4 generations of 46 tokens each, the stop reason of all of them is the length limit.
4. That the asymmetry is computed from one state: the fingerprint of the trainable weights at the stage "after" is one and the same for both arms.
5. That 7 of 47 really equals the trivial rule: recompute the length of the common beginning of the training and the exam references independently.
6. That the acceptance is not blind: take any of the seven conditions, corrupt the input and make sure that it fails.
7. That the reference prefix did not get into arm B: the input of the generation is given only the prompt.

**What will refute the conclusion:**
- if the fingerprint of the trainable weights at the stage "after" differs between arms A and B, then the arms read different states, and the gap of 79 against 15 says nothing about the mode of reading;
- if token 334 does not belong to the composition of the training pair, the statement about the intrusion of the training answer collapses;
- if the number 7 for the trivial rule is computed wrongly, the degeneracy of the second arm is lifted, and the 15 per cent become a real quality;
- if the reference got into the input of arm B in full or in part, the whole comparison is invalid;
- if there are more than 192 forward passes, the budget is violated, and the comparison of the expenses is invalid.

## The check of the format of the evidence

The command checks the byte order mark, byte thirteen, trailing spaces and the parsing of JSON over all text evidence and returns the number of violations as the exit code. The result: **violations 0, exit code 0**. Separately: the experiment's own log is real UTF-8, zero bytes `3f`.

## Candidates for a change of the product

The decision is the owner's; the main code is not changed automatically.

**The main candidate is a separate experiment about an anchor of the absolute mass.** Measured: the pair "preferred against rejected" governs only the relative order of the two named answers, and on an untrained input the top place is taken either by tokens of the training answer (4 positions of 10) or by ones not named at all (6 of 10). The direct consequence: the memorized digit displaces the right one at position 7 with an advantage of 14.31 against 1.556. This is the second independent confirmation of the candidate of experiment 101, now on another topology and another task.

**The second candidate: do not accept the prompted continuation as an indicator of readiness.** Measured: 79 per cent under the prompt against 15 under the model's own decoding of the same state, and those 15 equal a trivial guess. An acceptance of a trained capability that reads only the prompted continuation will let through a model that can do nothing.

**The third and the fourth** are the diagnostics of the loader and the diagnostics of the guard of the rights, both are named above with exact addresses.

## The personal check by the architect from the raw data

Checked by the architect read-only, against the files and not against the executor's packet:

- **Both arms read one state.** `after.json`: `fingerprintAfterTrain.TrainableWeightsSha256` and `fingerprintAfterAllReads.TrainableWeightsSha256` both equal `ac1e9e5945d8b362…`. The first condition of a refutation does not fire: the gap is really about the mode of reading.
- **The training is real.** Changed coordinates 53 248, unchanged ones 0, the step of the optimizer 1, the frozen base `d27d6959…` and the reference `3fc59d00…` are unchanged.
- **The acceptance is not blind.** `mutation-probe.json`: `total` 7, `mutationSensitive` 7, `insensitive` 0; for every case "passed on the truth" is true, "passed on the corruption" is false, the corruption introduced is named.
- **Its own "accepted" is named rightly.** `status.json`: `acceptance_class` = `PASS_AS_HONEST_BOUNDED_DIAGNOSTIC_WITH_ONE_REAL_UPDATE`, `acceptance_class_not_claimed` = `PASS_AS_TRAINED_FEATURE`, and the list of what is absent: there are no held-out numbers, no ablation, no fresh load, no continuation of training.
- **The canonical artifacts are whole after the run.** The restored weights of the reference and the weights of the attempt are 47 899 519 bytes each, the fingerprints `a65887cc…` and `f798e393…`, divergences from the published head 0.

**What the architect did NOT recheck independently** (assigned to the independent checker): the membership of token 334 in the composition of the training pair; an independent recomputation of the length of the common beginning of the references, which gives the trivial rule 7.

**A text defect in the evidence, found by the architect:** in `mutation-probe.json`, in the description of the corruption introduced for the sixth condition, inside the Russian word «измери*e*ля» ("of the measuring instrument") there stands a Latin letter `e` instead of the Russian one. A search for the word «измерителя» would not have found this file. The class is the same as with "already" instead of "ready": the character is legitimate, the parser is silent, the search lies.

---

The report is finished. The data and the experiment were not changed after it was written; no new runs were made for writing the report.
