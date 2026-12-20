# PARENT-ADOPTION-01: an adopted trained parent: the same search chose a trained state instead of an untrained base

The subject of the training is the documentation of code in C#, the narrow task is to continue a training with a teacher from an already
trained state and not from zero. The trainable unit is the real Transformer of the project with
low-rank adapters on the projections of the request and the value, the training is led by the native
`Trainer.TrainSupervisedNextTokenStep`, the native AdamW updates it.
The executor: Claude Opus 5 in Claude Code, the default model of the session.
The checker: an independent check was not performed.

execution_status: `COMPLETED`.
learning_validity: `VALID_FOR_NAMED_UNIT`: it is proved by a direct comparison of the arms: in the arm with the adopted
parent the trained state was really restored and gave answers that the untrained
base does not give at all.
hypothesis_status: `SUPPORTED_FOR_NAMED_METRIC`: the axis "which parent the search chooses and with which
state the next training starts". The numbers are below.

The raw data: [`status.json`](status.json), [`study.json`](study.json),
[`A/arm-result.json`](A/arm-result.json), [`B/arm-result.json`](B/arm-result.json),
[`common/baseline-and-candidate.json`](common/baseline-and-candidate.json),
[`common/pre-acceptance-discovery-panel.json`](common/pre-acceptance-discovery-panel.json),
the receipt of the passing [`accepted-parent-handoff.json`](accepted-parent-handoff.json),
the contract of the sources [`../source-manifest.json`](../source-manifest.json).

## Which breakage was mended

In the canonical tree of trained artefacts each checkpoint has a training step equal to one, and
the parent is empty: the real trained state lives only as private candidates inside the folders
of the experiments and is never adopted as a parent. Because of this each new run starts again from
an untrained base, and the quality rests against zero both before and after.

The chain being mended, whole: **a checked candidate → an adopted full set → the discovery
of the last compatible one → the restoration of the weights and the named moments of the optimiser with the number
of the step → the next real update of a training with a teacher.**

## The single factor

Both arms get **one and the same** checked candidate into their private storage. The difference
is exactly one:

- **Arm A (the control):** the candidate remains waiting. It lies in a separate directory of candidates,
  which the enumerator of adopted sets does not look through.
- **Arm B (the change):** the owner publishes the same candidate as the adopted set number two.

Further both arms call **one and the same** discovery of the last compatible set. Nobody
passes it a number: it chooses itself.

Different weights and moments at the start are **a consequence** of the adoption and not a second independent factor:
the executable code, the scheme, the profile of the model, the vocabulary, the data, the scorer and the number of updates match.

## What the search chose

| What | Arm A | Arm B |
|---|---|---|
| The candidate is published as adopted | no | yes, set 2 |
| Set chosen | **1** (the untrained base) | **2** (the adopted trained snapshot) |
| Step of the optimiser at the start | **0** | **1000** |
| Hash of the state of the model | `adfc1b3c05875…` | `db44f1a4376532…` |
| Step after two updates | 2 | 1002 |

The base is published into both storages the same bit for bit (one hash of the state), and the candidate
is imported into both the same bit for bit too; this is checked separately and recorded in a common file.
So the divergence at the start is created **only** by the adoption.

## What the chosen parent can do and what the base cannot

A reading of one and the same panel of five rows: two training ones, two examination ones, one control
of another construction. Only the characters of the answer are counted, the prompt is not credited.

| Row | Role | Arm A (the base) | Arm B (the adopted parent) |
|---|---|---|---|
| `One.cs` | training | 0 right of 20, the surprise 6.72 | **2 right of 20**, 4.71 |
| `Two.cs` | training | 0 of 20, 6.66 | **1 of 20**, 4.82 |
| `Three.cs` | examination | 0 of 22, 6.08 | 0 of 22, 5.53 |
| `Four.cs` | examination | 0 of 21, 6.79 | 0 of 21, 5.77 |
| `Pos.cs` | control | 0 of 28, 6.41 | 0 of 28, 5.81 |

In summary over the training rows: the average surprise **6.689562 against 4.766696**, the average rank
of the right character **139.300 against 51.825**, rows with at least one right character of the answer **0 against 2**
(right characters in all 0 of 40 against **3 of 40**).

This is the whole sense of the mending: before it the next run began from a state that does not answer
rightly by a single character; after it, from a state that can already do something.

## Two updates in each arm

| What | Arm A | Arm B |
|---|---|---|
| Losses of the two updates | 6.647734 · 6.438890 | 4.893434 · 4.972499 |
| Surprise of the training ones before → after | 6.689562 → 6.685000 | 4.766696 → 4.766174 |
| Average rank before → after | 139.300 → 138.925 | 51.825 → 51.850 |
| Right characters of the answer before → after | 0 of 40 → 0 of 40 | 3 of 40 → 3 of 40 |
| Full right answers | 0 of 2 → 0 of 2 | 0 of 2 → 0 of 2 |

Two updates move almost nothing, and this is expected: the experiment checks **not a growth from two
lessons** but from which state this growth begins. The historical thousand updates was not
repeated: it came inside the adopted snapshot.

## The receipt for the next experiment

Before the continuation of the training of arm B an unchangeable receipt of the passing is recorded: the adopted set
number 2, the fingerprint of the manifest `e5d93e0c36…`, the fingerprint of the weights `ba8ec8c202…`, the state of the model
`db44f1a437…`, step 1000, local updates 0, the state of the snapshot is frozen before the continuation
of the parent, the consumer is named. Set 3 was not published, set 2 did not change after the training:
the states after the training lie separately in the files of the arms.

## The limits, honestly

1. **There is no full answer in either arm**: 0 of 2 both before and after. The training goal of a full answer
   remains **open**; the adopted parent can do three characters of forty, and this is neither a superiority over
   a constant label nor a proof of a general rule.
2. **The examination rows and the control did not improve by the right characters**: zero in both arms.
   The adoption of a parent transfers what was learned but does not create a generalisation.
3. **Two updates are not a proof of a continuation of the training in the large**; it is proved that
   the next step starts from a trained state and that the number of the step of the optimiser is preserved.
4. **There was no independent check.**
5. **A departure from the text of the card:** the common panel before the adoption is taken from the untrained base: this is what
   the discovery returns while the candidate is waiting. The own panel of the candidate matches
   the panel "before" of arm B and was not recounted separately, so as not to spend superfluous readings.
6. **This experiment is performed as a preparation for experiment 45** in the same turn: its result was needed as
   an assigned precondition. This does not change its own numbers but means that it was not
   planned as a separate turn of the queue.
7. **No transfer into the product is performed or proposed**: the module of the adopted parent lives only
   inside the node of the experiment, the product code is not changed.

The actual expense matched the ceiling of the card: 4 updates of the optimiser, 4 forward training
passes, 4 backward ones, 25 diagnostic forward ones, in all 29 forward passes; generations, accesses
to a teacher, trainings of a vocabulary and preference steps: zero.

The environment: the development package `dotnet` 10.0.302, the runtime `net9.0`. The build gave 0 errors.
The pinned source of the copies `fb9175cc752d41e1cb525e0609b7c96140940217`: 81 files of the library
of continuous training, 29 dependencies. The module of the adopted parent is `5f457541ea…`, its fingerprint
is recorded both in the contract of the sources and in the receipt of the passing.
