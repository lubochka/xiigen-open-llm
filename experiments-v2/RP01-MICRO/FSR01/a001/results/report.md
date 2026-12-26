# FILE-STATIC-RECEIVER-01: a static field no longer demands a check for null, and the model learned this

The topic is programming in C#: the choice of the next action for a file. The trained mechanism is the standard
native `FileActionKnnPredictor(k=3)`: a real memory of examples that `Train` replaces and
`Predict` reads. There is no neural network, no low-rank adapters and no external teacher here.
The executor: Claude Opus 5 in Claude Code, the default model of the session.
The checker: an independent check was not performed.

execution_status: `COMPLETED`.
learning_validity: `VALID_FOR_NAMED_UNIT`: the unit is the labeller of the lessons
(`ActionLabelGenerator.Label` → the changed labels of six and of nine pairs of the memory → the consumer
`FileActionKnnPredictor.Predict`). The qualification of the common start is proved: the memory 0 → 6, both trained
families are told apart, 3 of 3 and 3 of 3.
hypothesis_status: `SUPPORTED_FOR_NAMED_METRIC`: the indicator is the number of false labels "add a check
for null" on the trained panel; the limit of the conclusion is named below.

The raw data: [`result.json`](result.json), [`execution.json`](execution.json),
[`common/memory.json`](common/memory.json), [`common/preparation.json`](common/preparation.json),
[`A/state-before.json`](A/state-before.json), [`A/state-after.json`](A/state-after.json),
[`A/readouts.json`](A/readouts.json), [`B/state-before.json`](B/state-before.json),
[`B/state-after.json`](B/state-after.json), [`B/readouts.json`](B/readouts.json),
the manifest of the copies and the only difference are [`../../source-copy-manifest.json`](../../source-copy-manifest.json)
and [`../../one-factor.diff`](../../one-factor.diff), the logs are [`../logs`](../logs).

## The conclusion

The present labeller considers any access "through a dot" a sign that the receiver has to
be checked for null. For `StaticBox1.V` the receiver is a type and not an object; it makes no sense to check a type
for null. Because of this three new lessons got into the memory with a wrong label.

The only edit of arm B: the receiver is resolved by Roslyn, and an access to a **static field**
stops being considered such a sign. The binding is proved: each of the three new lessons has exactly one
access, and it is resolved exactly to a static field; there are zero compilation errors over all eleven
rows.

The result: the labels changed **on exactly three** assigned rows, the six common lessons matched
byte for byte. After the lessons the arm "control" answers 7 of 11 right, the arm "edit" 10 of 11. There were
4 false labels "check for null", there is now 1. The only remaining one is the deliberate control of the collision,
which cannot be closed by this edit.

## The common trained start and its qualification

| What is checked | Value |
|---|---|
| Memory before the common training | 0 lessons |
| Memory after the common training | 6 lessons |
| Simple methods (C-M1..3) | **3 of 3** |
| Ordinary access to a field (C-N1..3) | **3 of 3** |
| Fingerprint of the memory S0 | `7d23ed27d1c406ac817b101b7a9a9982e84f0450e5612cfd96b70e1a0f313a22` |
| Verdict | qualified |

An empty reading was not performed: according to the source, an empty reader always answers `ADD_METHOD` and would match
the three simple rows, therefore this is not passed off as a measurement. What is checked is the size of the memory and not the answer.

The restoration of an identical start in two independent instances is exact: the fingerprints of the memories A0, B0 and
S0 matched completely, all eleven answers matched. There is no divergence.

## The labels of the lessons: what the only factor changed

| Lesson | Family | Reference | Label in the arm "control" | Label in the arm "edit" |
|---|---|---|---|---|
| C-M1..C-M3 | simple | `ADD_METHOD` | `ADD_METHOD` | `ADD_METHOD` |
| C-N1..C-N3 | ordinary access | `ADD_NULL_CHECK` | `ADD_NULL_CHECK` | `ADD_NULL_CHECK` |
| **S1..S3** | static field | `ADD_METHOD` | **`ADD_NULL_CHECK` wrong** | **`ADD_METHOD` right** |

There are no unexpected changes of the common labels. The feature vectors of both copies matched bit for bit: the reader
and the representation did not change, only the labels of the lessons did.

## The panel of eleven readings

| Row | Family | Reference | A0 | A1 | B0 | B1 |
|---|---|---|---|---|---|---|
| C-M1 | simple | `ADD_METHOD` | right | right | right | right |
| C-M2 | simple | `ADD_METHOD` | right | right | right | right |
| C-M3 | simple | `ADD_METHOD` | right | right | right | right |
| C-N1 | ordinary access | `ADD_NULL_CHECK` | right | right | right | right |
| C-N2 | ordinary access | `ADD_NULL_CHECK` | right | right | right | right |
| C-N3 | ordinary access | `ADD_NULL_CHECK` | right | right | right | right |
| S1 | static field | `ADD_METHOD` | wrong | **wrong** | wrong | **right** |
| S2 | static field | `ADD_METHOD` | wrong | **wrong** | wrong | **right** |
| S3 | static field | `ADD_METHOD` | wrong | **wrong** | wrong | **right** |
| Q-CS | collision, static | `ADD_METHOD` | wrong | wrong | wrong | wrong |
| Q-CI | collision, ordinary | `ADD_NULL_CHECK` | right | right | right | right |

| Indicator | A0 | A1 | B0 | **B1** | Constant answer |
|---|---:|---:|---:|---:|---:|
| Right of 11 | 7 | 7 | 7 | **10** | 7 |
| False "check for null" | 4 | 4 | 4 | **1** | 0 |
| Simple | 3/3 | 3/3 | 3/3 | 3/3 | 3/3 |
| Ordinary access | 3/3 | 3/3 | 3/3 | 3/3 | 0/3 |
| Static field | 0/3 | 0/3 | 0/3 | **3/3** | 3/3 |
| Collision | 1/2 | 1/2 | 1/2 | 1/2 | 1/2 |

The false labels by families: in both arms before the lessons and in the "control" after them there are 3 on the static rows plus
1 on the static control of the collision; in the "edit" after them there is only 1, on the control of the collision.

## Concrete improvements

1. **Three false demands of a check for null disappeared.** On the trained static rows
   the arm "edit" gives 3 of 3 instead of 0 of 3; in all the false labels went 4 → 1.
2. **The total accuracy of the panel grew from 7 of 11 to 10 of 11** and for the first time beat the constant answer,
   which also gives 7 of 11 on this panel. The arm "control" does not beat the constant answer.
3. **The edit is strictly targeted.** The answers of the "control" before and after the lessons matched completely; in the "edit"
   exactly three rows changed: S1, S2, S3. Not one common row moved.
4. **The binding is proved and not assumed.** The three new lessons have one access each, and each
   is resolved exactly to a static field; in an ordinary access it is resolved to a field of an instance. Compilation errors: 0.

## Concrete deteriorations and the limits of the conclusion

1. **The whole gain is on trained rows.** Nine readings of the training families measure a fitted
   memory and not an independent generalisation. The two control prompts were never trained, and there
   the "edit" gave nothing: 1 of 2 in both arms.
2. **The control of the collision remained wrong, and this cannot be removed by the edit made here.** The prompts `Q-CS` and
   `Q-CI` differ only by the word `static` of the field. The features count the frequencies of the **nodes** of the parse, and
   a modifier is a lexeme and not a node; there is not a single modifier in the list of the features. Therefore
   the vectors match, and a deterministic reader must give both the same answer, which is what is observed
   in all five panels. Correcting the labels does not cure this; a separate piece of work on the features is needed,
   which the card forbids doing here.
3. **The price of the labelling grew noticeably.** The preparation of the labels: 9.88 ms in the "control" against **916.02 ms** in
   the "edit"; allocations of 85 000 against 3 329 632 bytes; processor time of 15.6 against 781.3 ms. This is
   the price of building the compilation and the model of the values for each row. For comparison: five trainings
   took 0.94 ms in all, fifty five readings took 17.81 ms. That is, the edit moves almost the whole
   expense into the labelling.
4. **The arm "control" did not change at all from the new lessons.** A0 and A1 match row by row: the memory
   grew from 6 to 9, but the behaviour remained the same, because the wrong label matched what
   the reader answered anyway. This is not "stability" but the absence of a useful signal in those lessons.
5. **One pair of runs.** There are no statements about a stable average time; the processor time of
   Windows is quantised with a step of about 15.625 ms. The peak working memory of the process, 259 440 640 bytes, is
   a separate context and not the price of the training.
6. **This is not a proof of the ability to tell static and ordinary access apart in arbitrary C#.**
   The set is synthetic, on one topic, with repeating templates; a renaming of classes does not create
   independent structural examples.

## The actual budget and the environment

| Work | Assigned | Actually |
|---|---:|---:|
| Native trainings | 5 | 5 |
| Native readings | 55 | 55 |
| Pairs of the memory passed | 36 | 36 |
| New unique lessons | 9 in all, 3 new | 9 in all, 3 new |
| Generations / external teacher | 0 / 0 | 0 / 0 |
| Build | ≤180 s | 5.59 s |
| Run | ≤120 s | 2.75 s |
| Common limit | 360 s | 8.35 s |

The fingerprints of the states: A0 and B0 are `7d23ed27d1c406ac…`, A1 is `bd5dbce94833edd7…`, B1 is
`95db6ded211cdcf5…`. The pinned core `43e2337d68dad0e4ab8d7fbb0cea38406b592b61`, the file
`12.SemanticCompiler/Prediction/FileActionKnn.cs`, the fingerprint of the source
`ef7a88a3c4c2540569b9ce6f204d8e4750875501`; copy A differs from it by **one line**,
the namespace. The fingerprint of the set is
`bc4a70298103d95728c0aa69211cbf5d93ac0dcc3babd7d36b163c43a27d1c69`, the bytes did not change.

The environment: the development kit `dotnet` 10.0.302, the working environment `net9.0`, Python 3.14.7, the C# parsing package
of version 4.12.0. The build gave 0 errors and 14 warnings of the analyzer of the kind "better to use
`IsKind`"; all of them come from the pinned copies of the product themselves and were not corrected, because the copies
must remain identical byte for byte. The preflight build of the node was made into a temporary directory outside
the repository, there was no training in it, the directory is deleted, its absence is checked by a reading. The first attempt
to start the wrapper failed on a call to the Windows API before the claim was created: no claim, no trainings and no
results came about, the slot remained free; the call is corrected by stating the types of the arguments, and
the only counted attempt is the current one.

## The candidate

A measured improvement of a useful indicator is obtained, therefore a candidate is created:
[`candidate.md`](candidate.md). The product code did not change. The transfer is a separate decision of Luba.
