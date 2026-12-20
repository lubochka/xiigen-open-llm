# N63-INGRESS-LENGTH-LEARNED-01: the screening out of a row that is too long before the trainer: two hundred real updates instead of a pure refusal

The topic of the training is the documentation of C# code. The trained unit is a real Transformer of the project
with low-rank adapters on the projections of the query and of the value; the further training is conducted by the native
`IncrementalTrainer`, which inside calls the native training step and the native AdamW.
The executor: Claude Opus 5 in Claude Code, the default model of the session.
The checker: an independent check was not performed.

execution_status: `COMPLETED`.
learning_validity: `VALID_FOR_NAMED_UNIT`: both arms started from one and the same accepted
trained parent (the step of the optimizer is 1000), and before the intervention a skill is shown: 3 right characters
of the answer of 42 on the training rows.
hypothesis_status: `LEARNING_IMPROVED_PARTIAL`: a partial token shift, **not** a mastering of
the task: there were 0 of 2 complete right answers, and so it remained.

The raw data: [`verdict.json`](verdict.json), [`per-row.json`](per-row.json),
[`counters.json`](counters.json), [`parent-selection.json`](parent-selection.json),
[`arms.json`](arms.json), [`study.json`](study.json),
[`A/arm-result.json`](A/arm-result.json), [`B/arm-result.json`](B/arm-result.json),
the first measurement is [`../results/verdict.json`](../results/verdict.json).

## What was broken

The previous design created a new untrained base, put new adapters and a new
optimizer: there was no choice of a trained parent at all. Two updates from such a start gave
zero right characters of the answer both before and after: there was nothing to compare. This experiment depends on the repair
of the choice of the parent (experiment 10) and checks its own thing: **what the further training does when the list of the lessons
has a row that does not fit into the window of the model.**

## The single factor

Both arms get one and the same logical list: one hundred repetitions of the three
[`One.cs`, `Two.cs`, `Long.cs`], three hundred presentations, three unique texts. The length in characters:
`One.cs` 36, `Two.cs` 36, `Long.cs` **221** with a window of the model of 65.

- **Arm A (as it is now):** the whole list is fed to the trainer entirely.
- **Arm B (the edit):** before the call of the trainer an admission `2 ≤ длина ≤ 65` (2 ≤ length ≤ 65) is applied; 200 presentations
  [`One`, `Two`] pass, one hundred presentations of `Long.cs` are honestly recorded as postponed.

Everything else matches: the trainer, the optimizer, the vocabulary from the accepted set, the settings
of the training, the order, the seed. The start of both arms is the accepted set number 2, the step of the optimizer 1000,
one and the same fingerprint of the manifest and of the state of the model.

## The first measurement: the recipe of the card does not reach its own factor

With a word-for-word execution of the recipe **both arms refused identically** and before the check of the length:

```text
TRAINING_SOURCE_ID_DUPLICATE — Training source ids must be unique.
```

The native passport of the training demands that the identifier of the source be unique within
one call, while the recipe prescribed building it from the name of the file and the content, so for a hundred
repetitions of one lesson it matched. There are 0 updates in both arms, the weights did not change, the factor
of the experiment remained unchecked. This is kept entirely in [`../results`](../results) and is
the first honest measurement.

## The correction

The number of the presentation is added to the **origin** of the identifier: `fixture/One.cs#7` instead of
`fixture/One.cs`. The content of the lesson did not change: only the number of the presentation differs, which
is the truth about the seventh showing of the same text. The logical list, the order, the data and the only
factor are kept. There are now exactly as many unique identifiers as presentations.

## The second measurement

| What | Arm A (as it is now) | Arm B (the edit) |
|---|---|---|
| Fed to the trainer | 300 | 200 |
| Honestly postponed | 0 | **100** (`Long.cs`) |
| Result of the call | refusal `TRAINING_EXAMPLE_CONTEXT_EXCEEDED` | success |
| Updates of the optimizer | **0** (1000 → 1000) | **200** (1000 → 1200) |
| The weights changed | no | yes |

The refusal of arm A is **clean**: not one update, the weights, the moments and the step number are untouched, the panel
before and after matched character for character. This is not a breakage but a standard protection; but there is no training in it either.

The reading of one and the same panel of five measurable rows (the sixth, `Long.cs`, is not assessed:
it does not fit into the window; this is not a zero loss):

| Row | Role | A before → after | B before → after |
|---|---|---|---|
| `One.cs` | training | 2 of 21 → 2 of 21 | **2 of 21 → 3 of 21** |
| `Two.cs` | training | 1 of 21 → 1 of 21 | 1 of 21 → 1 of 21 |
| `Three.cs` | examination | 0 of 23 → 0 of 23 | 0 of 23 → 0 of 23 |
| `Four.cs` | examination | 0 of 22 → 0 of 22 | 0 of 22 → 0 of 22 |
| `Pos.cs` | control | 0 of 29 → 0 of 29 | 0 of 29 → 0 of 29 |

In summary over the training rows: right characters of the answer **3 of 42 → 3 of 42** in arm A and
**3 of 42 → 4 of 42** in arm B. The average surprise of the training answers: 4.800814 without a change
in A and **4.800814 → 4.727502** in B. There are 0 of 2 complete right answers in both arms and in both phases.

## Improvements and deteriorations side by side

**The improvement:** one new right character of the answer on `One.cs` and a decrease of the surprise on both
training rows; the average rank of the right character on `One.cs` fell from 49.10 to 44.10.

**A deterioration that must not be hidden:** the control row of another construction, `Pos.cs`, became
**worse**: the surprise 5.8156 → 5.8640, the average rank of the right character 96.52 → 100.97. Two hundred
lessons on two short rows shifted the model in their direction at the expense of a construction that it was
not taught. The examination rows at that improved slightly in the surprise (5.5749 → 5.5496
and 5.8446 → 5.7653), but they never gave a single right character of the answer.

**The price of the arms is incomparable and is not a speed-up:** arm A spent 193.3 ms and 655 144 bytes on
one refusal without updates, arm B 856.3 ms and 313 372 816 bytes on two hundred real
updates. This is different work and not a different speed of one and the same work.

## The limits of the conclusion

1. **There is no complete answer**: 0 of 2 both before and after, in both arms. The training goal of a complete answer
   remains **open**; what is measured is a partial token shift.
2. **The denominator of the panel is 42 and not 40.** In this card the prompt is given as `// file: <имя>` (<имя> is the name)
   without a line feed, therefore the line feed gets into the answer and there are two more targets than in
   the donor panel. The number of right characters before the training (3) and of complete answers (0 of 2) matched
   the donor panel; only the denominator diverges, and this is a difference of the agreement about the mask and not
   of another state.
3. **Two hundred lessons are two short texts a hundred times each.** There is nowhere for a growth of generalisation to come from,
   and it is not observed: the examination gave 0 right characters.
4. **The deterioration of the control is real** and is shown above.
5. **One hundred presentations of `Long.cs` remained untrained** in both arms. The edit does not teach the long row,
   it only lets the other lessons take place.
6. **There was no independent check.**
7. **A departure from the text of the card:** the number of the presentation is put into the origin of the identifier.
   Without this the recipe does not reach its own factor, which is what the first measurement showed. The content
   of the lessons, the list, the order and the factor are not changed.

The actual expense matched the ceiling of the card: 2 calls of the further training, 200 updates
of the optimizer, 20 diagnostic forward passes; generations, preference pairs, calls of
a teacher and trainings of the vocabulary: zero.

The environment: `python` 3.14.7, the development kit `dotnet` 10.0.302, the working environment `net9.0`. The build gave
0 errors. The pinned source `fb9175cc752d41e1cb525e0609b7c96140940217`: 81 copies of the library
of continuous learning, each compared by its fingerprint, and 29 ready assemblies of the boundary; the original
library of continuous learning does not enter the boundary. The module of the accepted parent is a byte-for-byte
copy of the executed experiment 10, the fingerprint `5f457541ea…`.
