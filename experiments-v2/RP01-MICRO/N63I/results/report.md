# N63-INGRESS-LENGTH: a long source no longer cancels the short lessons

The domain: programming in C#, the key of the adapter is `CODE_Q`. The executor: Kiro, the Autopilot mode (the name of the base model is not presented in the session).
Checker: the check was not performed.
The status: the mechanical part is completed; **the training verdict is invalid**. The sources: [the passport card](../../../../docs/plans/replanning-possible-diffs/experimets/cards/N63-ingress-length.md), [the passport of the run](../study.json), [the admission plan](admission-plan.json), [the arms](arms.json), [the panel by rows](per-row.json), [the status](status.json), [the manifest of the sources](../../../../35.ExperimentsV2/Experiments/Rp01Micro/N63I/source-manifest.json).

> **The rule of reliability (an instruction of Luba of 20.10.2026).** If there was no successful training either before or after, the test cannot be considered valid. Here there are no right tokens in any of the four states: the accuracy is 0, there is no exact match of the answer. Therefore **the training part of this experiment is invalid**, and the shifts of the loss in thousandths below are not declared a gain of the training. Only the mechanical part remains valid: the blocking of the update is reproduced and removed.

## What was changed

One factor, and it lies **in the wrapper** and not in the library. The copy `14.ContinuousLearning` (81 files) is copied without changes: the algorithms, the namespace and the check of the length inside `IncrementalTrainer` are the same.

The original chain: `ProjectIndexer` makes out of a file the lesson "prompt = the name of the file, answer = the whole file", `IncrementalTrainer` checks the length of each example and at the very first one that is too long returns `TRAINING_EXAMPLE_CONTEXT_EXCEEDED` **from the whole attempt**, before the training loop. One long file cancels the whole lesson of the domain.

Arm A feeds all three rows into `TrainAsync`. Arm B feeds the same proposed data, but before the call it builds an explicit admission plan: a row passes with `2 ≤ Encode(подсказка + LF + исходник).Count ≤ ContextLen + 1` (prompt + LF + source), the others are kept as postponed. The order of the rows is kept, nothing is cut, the tokenizer was not retrained, the LoRA and the loss mask did not change.

## What it was checked on

The fixture of the card without changes (`640eee3d…`): two short training files, one that is long for certain, two examination ones and one control of another construction. One common research base (1 layer, hidden 16, 2 heads, 1 KV head, FFN 32, context 64, vocabulary 256) is saved in `initial/base.bin` (`e92332c3…`); both arms load the same bytes, then `ApplySeeded(seed 20261020)`, LoRA of rank 2 on q/v. A byte BPE without merges is trained once (`3bba3bc0…`). The initial state of the arms matched: `f337cb51…`.

The admission plan: 3 rows / 293 tokens in all; 2 rows / 72 tokens are admitted; 1 row / **221 tokens** is postponed with a limit of 65.

The budget by the plan: 2 attempts `TrainAsync`, not more than 2 updates, 20 scoring forward passes, 0 DPO/generations/teacher/warm-up/repetitions. Actually there are as many: 5 rows that fit × 4 states = 20 passes, the long row did not get a forward pass. The diagnostic panel added **0** forward passes: the new fields are taken from the same logits. Beyond the budget, separately: the scripts of the preparation and of the run, the claim `execution.claim`.

## What came out

The main thing: the admission plan removed the blocking of the training, from 0 updates to 2 real ones.

| Indicator | A: S0→S1 | B: S0→S1 | Difference and limitation |
|---|---|---|---|
| Outcome of the attempt | `TRAINING_EXAMPLE_CONTEXT_EXCEEDED`, 0 updates | success, **2** updates, 70 targets | A refused before the lesson; this is not a zero effect of the training |
| Hash of the state | `f337cb51…` → `f337cb51…` without changes | `f337cb51…` → `14a4cbb9…` | in A the parameters did not change at all |
| TRAIN `One.cs`, loss of the answer | 6.554351 → 6.554351 (0) | 6.554351 → 6.550180 (**−0.004170**) | a mastering of TRAIN, not a generalisation |
| TRAIN `Two.cs`, loss of the answer | 6.636790 → 6.636790 (0) | 6.636790 → 6.634060 (**−0.002731**) | the same |
| EXAM `Three.cs`, loss of the answer | 6.699462 → 6.699462 (0) | 6.699462 → 6.697846 (**−0.001616**) | a separate local success |
| EXAM `Four.cs`, loss of the answer | 6.528148 → 6.528148 (0) | 6.528148 → 6.527560 (**−0.000588**) | a separate local success |
| Control `Pos.cs`, loss of the answer | 6.566936 → 6.566936 (0) | 6.566936 → 6.565852 (−0.001083) | there is no regression of the control |
| Place of the right token, TRAIN 1 / EXAM 1 | 113.714 / 117.897 without changes | 113.543 / 117.692 | a shift in the needed direction |
| Exact tokens, all rows | 0 of all | 0 of all | no right tokens appeared |
| Exact match of the answer | no | no | not in a single state |
| The long row `Long.cs` | `NOT_SCORED_OVER_CONTEXT` | `NOT_SCORED_OVER_CONTEXT`, postponed | 221 tokens against a limit of 65; this is **not** a zero loss |
| Time / CPU / bytes allocated | 279.91 ms / 62.5 ms / 81 992 | 111.38 ms / 93.75 ms / 3 330 408 | the assessment and the saving are outside the interval |
| Managed heap / peak of the process | 1 530 392 / 49 000 448 | 2 523 152 / 51 023 872 | the peak is one common one, not the memory of an arm |
| Layers, adapter, Unit/Flow | 1 layer, q/v LoRA of rank 2 | the same | Flow = not applicable; the bytes of the state are not measured separately |

The price of useful work in B: **55.69 ms and 1 665 204 bytes per update**, **1.59 ms and 47 577 bytes per target**. The price of the panel is taken out separately: A 145.73 ms / 8 111 616 bytes, B 64.10 ms / 8 104 128 bytes.

## What is valid and what is not

**Valid: the blocking is reproduced and removed.** Two short lessons reached a real update of the optimizer and changed the state, while in A not one row was trained. This is a statement about the availability of the update and not about the quality, and it rests on firm facts: the error code, the number of steps of the optimizer and the hash of the state.

**Invalid: the training verdict.** Right tokens did not appear in any of the four states: the accuracy is 0, an exact match of the answer is absent both before and after, in both arms. By the rule of reliability such a test cannot be considered a valid test of training. I record the shifts of the loss (from −0.000588 to −0.004170) and of the place of the right token as observations of one gradient step, **not** as a mastering of the lesson and not as a generalisation. The control of another construction did not get worse, but on an invalid panel this is not a conclusion either.

The cause is directly in the budget, and it is now measured. A separate [probe of learnability](../../N63I-LEARNABILITY-PROBE/report.md) ran the same native teacher on the same configuration along the curve of 0/2/10/50/200/1000 updates: there are no right answer tokens at 2, 10, 50 and 200, and they appear only at **1000**. The loss of the answer on the training rows falls monotonically at that from 6.690 to 4.767, the place of the right token from 139.3 to 51.8. So the teacher works, and the zeros of this experiment are a consequence of the budget of two updates, that is, 1/500 of what is needed. The card forbids increasing the number of steps, therefore a valid training verdict is unreachable inside its budget.

**Losses and limits.** The coverage is 2 of 3: the long file is not trained, and its loss is not measured at all, it is not recorded as a zero. About the time: A has a smaller elapsed time with 0 updates: this is **not** "trains faster", A simply did nothing. 0 and 2 updates must not be compared as a speed-up, therefore the price per update and the price per target are given separately for B.

## The limit of the conclusion and the candidate of a change

The measurement proves: the common return by the length really did cancel the whole lesson of the domain, and an explicit admission plan before the call gives back **the possibility of an update** on the short part without a change of the trainer and without cutting the text.

The measurement does **not** prove anything about the quality of the training. There were no right answers either before or after, therefore the training panel is invalid: a mastering of the lesson, a generalisation and the preservation of a skill are not measured here. What is also not proved is a command of the task, free generation of C#, a coverage of the whole original domain and a causal gain in the time, the processor time and the peak memory (one process, a fixed order, a common peak per process). Two updated short files of three are not equal to the domain.

For the training part to become valid a separate budget is needed with which a right token is reachable at all on this fixture. This is another factor with its own recipe and not a decision of the executor: the current card forbids increasing the steps.

The candidate of the transfer is in [candidate.md](candidate.md). The main code is not changed by this experiment, the decision about the transfer is up to Luba.
