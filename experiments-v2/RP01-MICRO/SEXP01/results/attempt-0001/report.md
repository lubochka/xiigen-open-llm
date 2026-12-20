# SFT-EXP-REUSE-01: the exponential is counted once instead of twice: the training matched bit for bit, the time fell in all four updates

The subject is a training of the model to write C# code by an ordinary training pass "predict the next
character". The trainable mechanism is the real native Transformer with low-rank adapters on
`q_proj`/`v_proj`, a training with a teacher and the optimiser AdamW. The common trained start is taken
ready: zero new common lessons. The executor: Claude Opus 5 in Claude Code, the default model
of the session. The checker: no independent check was performed.

execution_status: `COMPLETED`.
learning_validity: `VALID_FOR_NAMED_UNIT`: the unit is the closed method of the count of the error
of the backward pass inside a real training (`Trainer.TrainSupervisedNextTokenStep` →
four changed arrays of the adapters → a reading of the next character). The start is qualified:
a thousand real updates adopted as a parent.
hypothesis_status: **`SUPPORTED_WITH_LIMITS`**: the equivalence is proved bit for bit, the time
is lower in all four updates, but this is one run with the rigid order of the arms. The numbers and
the limits are below.

The raw data: [`result.json`](result.json), [`study.json`](study.json),
[`A/arm-result.json`](A/arm-result.json), [`B/arm-result.json`](B/arm-result.json),
the snapshots of the states `A/before.*`, `A/after.*`, `B/before.*`, `B/after.*`,
the manifest of the sources is [`../../source-manifest.json`](../../source-manifest.json),
the only difference is [`../../one-factor.diff`](../../one-factor.diff),
the journals are [`../../logs`](../../logs).

## What was changed

In the closed method of the count of the error of the training loop the exponential for each character
of the vocabulary is computed **twice**: the first time when the denominator is added up, the second when
the gradient itself is counted. The arm with the edit sets up one array with the length of the vocabulary, in the first loop
it remembers each exponential, in the second it takes the ready one. Everything else is preserved literally:
the search for the maximum, the order of the addition and of the division, the unit label, the multiplication by the weight, the backward
call by the gradient, the cross entropy, the clipping of the norm, the schedule of the rate and the optimiser.

The arithmetic of the author of the card: for N shifted rows and a vocabulary V the original backward pass
makes 2NV computations of the exponential, the changed one NV. The assigned model has N = 35, V = 256, and
over four updates this is **71 680 against 35 840**; the cross entropy adds the same
35 840 to both. The operations of the losses named together go from 107 520 to 71 680. This is an analytical
count of the calls and not a measurement. In return one array of 256 numbers appears for each call,
1024 bytes of the payload plus a header, about 4 192 bytes over four updates.

## The precondition had to be produced by myself

The card names exactly one precondition: an adopted trained parent from the experiment
PARENT-ADOPTION-01, and the common module of the reading is obliged to be **a byte-for-byte copy of the actually
executed** experiment-producer. This experiment did not exist on the disk: neither the node, nor
the private storages, nor the receipts. The past turn recorded the experiment as "not begun", and this was
wrong: to prepare and install everything that the card needs is the work of the executor.

Therefore the experiment-precondition was built and **really performed**: the node
`PA01` is created with a copy of the library of continuous training (81 files) and a new module of the adopted
parent; in two private storages similar to a repository the untrained
base is published as set number one; the assigned historical trained donor is imported into both as
a checked candidate; in arm A the candidate remained waiting, in arm B it was adopted as set
number two. The same search of the last compatible set chose **different parents**: in A
the untrained base (the step of the optimiser 0, NLL 6.689562), in B the trained parent (step 1000,
NLL 4.766696). This is exactly the only factor of the experiment-precondition, and it worked.

The limits of this preparation are named honestly: the experiment-precondition is performed **as a preparation** for
experiment 45, no separate documentary report by its card was written, and its number in the queue
is not closed. One departure from its text: the common panel before the adoption is taken from
the untrained base (this is what the search returns before the adoption), and the own panel of the candidate
matches the panel "before" of arm B.

## The trained start of both arms

| What is checked | Value |
|---|---|
| Set chosen | number 2, the role "an adopted checked snapshot of a training with a teacher" |
| Step of the optimiser at the start | 1000 |
| Hash of the state of the model | `db44f1a437653299b345dc83c85523aad1ba1c55d3285865fe92501e5e78e386`: matched the expected one |
| Manifest of the parent | one and the same for both arms |
| Panel before the training | the same in A and B byte for byte |
| Average surprise on the training answers | **4.766696420187372**: exactly the number expected by the card |
| Right characters of the answer | **3 of 40** |
| Full right answers | **0 of 2** |

This is a partially trained state and neither a full acquisition nor a superiority over a constant
label. The historical thousand updates was not repeated: it came inside the adopted snapshot.

## What is measured

| Reading | A (control) | B (edit) | Δ = B − A |
|---|---:|---:|---:|
| Time of the four updates, ms | 39.647 | 27.281 | **−12.366** |
| Processor time, ms | 46.875 | 31.250 | −15.625 (one tick of the clock) |
| Allocations of managed memory, bytes | 6 230 688 | 6 238 192 | **+7 504** |
| Garbage collections 0/1/2 | 0 / 0 / 0 | 0 / 0 / 0 | 0 / 0 / 0 |
| Step of the optimiser | 1000 → 1004 | 1000 → 1004 | — |

Update by update:

| Update | Lesson | A, ms | B, ms | Δ, ms |
|---|---|---:|---:|---:|
| 1 | One.cs | 20,817 | 13,536 | −7,281 |
| 2 | Two.cs | 9,773 | 6,180 | −3,593 |
| 3 | One.cs | 3,943 | 3,716 | −0,227 |
| 4 | Two.cs | 4,512 | 3,494 | −1,018 |

## The equivalence: proved bit for bit

**All** the axes matched: four values of the losses by bits (4.8934336 · 4.9724990 · 4.8923490 ·
4.9716597), the final hash of the state of the model, the state of the optimiser by each bit of both
moments and step 1004, the panels before and after the training entirely. With this the builds of the training loop of
the arms are **different**: different identifiers of the modules, each is taken only from the output of its own arm,
the original library of the training loop is excluded from the dependencies (28 instead of 29). That is,
the edit is really applied and with this it changed nothing in the result of the training.

## The improvements and deteriorations, honestly

**The time: an improvement observed in all four updates.** The arm with the edit is faster on
each of the four, and the processor counter differs in the same direction. But **the overall difference of
−12.366 ms is strongly overstated by the order of the arms**: arm A always goes first, and its process pays
for the cold start. This is directly visible in the numbers: the loading of the parent took 289.0 ms in A against
133.9 ms in B, and the first update costs 20.8 ms in A against 13.5 ms in B. Only
the warmed-up part is worth defending, the third and the fourth updates: **−1.245 ms over two updates**,
about −15 %. This is the same order that the analysis gives: 8 960 removed computations of the exponential per
update.

**The memory: a deterioration, real by construction but not resolved by the measurement.** The card directly
warns: an array of 256 numbers per call appears, about 4 192 bytes over four
updates. +7 504 bytes were observed against a background of 6.23 MB, that is, +0.12 %. But the spread of the allocations
between separate updates reaches 8 200 bytes and changes its sign (by updates: +7 856,
−8 200, +7 848, 0). So the measurement is not able to single out the added 1 048 bytes per call.
An honest wording: the added memory is real and counted but is not measured separately.

**The quality of the training did not suffer and improved a little.** The average surprise on the training
answers fell from 4.766696420 to 4.765654100, the same in both arms. The average rank of the right
character did not change (51.825), the right characters of the answer remained 3 of 40, the full right answers
0 of 2. The edit is a resource one, the card does not require a growth of the accuracy either; a zero growth of the full
answer does not close the goal, it remains open.

## Boundaries and the candidate

1. **There is a candidate**: [`candidate.md`](candidate.md), a record is added to the common list
   of possible edits. The ground: the equivalence is proved bit for bit, the removed work is counted
   exactly, the time is lower in all four updates and the processor counter agrees.
2. **One run with the rigid order A→B.** A stable speed-up is not proved by this, and
   a neighbouring experiment of the same series showed that the sign of the difference in time on this model may not
   match the volume of the removed work. Therefore what is declared is "confirmed with limitations" and
   not "a speed-up is proved".
3. **The added memory is not measured separately**, only counted. If the edit is going to be
   transferred, the allocations should be measured on a longer sequence of updates.
4. **The start acquired 3 characters of the answer of 40 and 0 full answers of 2.** This does not exceed
   a constant label and does not prove a general rule; the examination rows repeat the training
   scheme.
5. **The experiment-precondition is performed by me as a preparation**, it is not confirmed by an independent
   checker; its own number in the queue is not closed.
6. **The snapshot of the randomness is taken by the shell of the experiment itself** and not by the helper of the module: the helper
   is closed, and the module must not be changed: it is obliged to remain a byte-for-byte copy of the executed
   precondition. The computations are the very same ones, native.
7. **Two attempts of the entry stopped before a single access to the model**: the first on an error
   of the build, the second on a normalisation of a path. Not a single claim for a training was created with this
   (it is checked by a reading: zero files of claims), there was no training, therefore the traces of the attempt were
   taken off and the entry was issued anew. The third attempt is performed entirely.

The actual expense matched the assigned one: 8 updates of the optimiser, 8 forward training
passes, 8 backward ones, 20 diagnostic forward ones, in all 28 forward passes; generations,
accesses to a teacher, trainings of a vocabulary and preference steps: zero.

The environment: the development package `dotnet` 10.0.302, the runtime `net9.0`. Both builds gave 0 errors.
The pinned source `fb9175cc752d41e1cb525e0609b7c96140940217`: 81 copies of the library
of continuous training, 5 common files of the training loop, 28 dependencies, the original build
of the training loop is excluded from them. The training loop of arm A is equal byte for byte to the pinned
original (`3d82a7ed…`), arm B differs only by the only factor (`579a3f6b…`).
The common module of the adopted parent is `5f457541…`, it is equal byte for byte to the module of the actually executed
precondition and to its receipt.
