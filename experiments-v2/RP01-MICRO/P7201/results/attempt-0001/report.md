# P72-PRIMARY-01: the memory of transitions, divided by project, stopped confusing two laws on one and the same action

Domain (the subject topic of the training): orchestration: the order of the actions of the Unit/Flow flow (the profile of the check D08).
Subcase: P72.1: the condition of the project in the memory of transitions, training only on the training files. The data set: SEQ-CODE.
Executor: Claude Opus 5 (`claude-opus-5`), the default mode of the session, without an override of the model.
Checker: the check was not performed: an independent check by a separate worker was not launched.

execution_status: **COMPLETED**.
learning_validity: **VALID_FOR_NAMED_UNIT**. The trainable unit is the memory of transitions "current action → next action", copied verbatim from the mechanism `E28ProjectAdaptor` (the building of the memory `BuildBigram`, the answer `Predict`). The raw before/after: arm A keys 0 → 6, the sum of the counters 0 → 12; arm B keys 0 → 8, the sum of the counters 0 → 12.
hypothesis_status: **SUPPORTED_FOR_NAMED_METRIC**: in terms of the accuracy of the next action on the exam and on the control of the lessons in the set SEQ-CODE.

Sources: the passport `docs/plans/replanning-possible-diffs/experimets/cards/P72-project-conditioning.md`, the fingerprint `c9aa831022543e5120820a3698855edff65a07e46882516b3ffb2bf84a88ed53`; the original mechanism `35.ExperimentsV2/Experiments/E28ProjectAdaptor.cs`, the fingerprint `23ec83b07e1b16a3153289eebe2a5aa2fdafc616f4aa7f9581a9b5cdec2ae93f`; the source of the host `experiments-v2/RP01-MICRO/P7201/Program.cs`, the fingerprint `4dc08c22fc8068194f45b6a8e3f7ec7ddb5036cfd2e8569654e8f3ee02ee1959`. The raw readings are `before.json`, `arms.json`, `after.json`, `metrics.json`, `status.json`, `journal.json`, `build.log`, `run.log` in this same directory. The passport did not change during the run (the fingerprint before and after matched). No Git commands were executed.

## What was changed

Exactly one thing was changed: **what the key of the memory of transitions consists of**.

- **Arm A** (as in the original code): the key is only the current action. One common table for all the projects.
- **Arm B**: the key is the identifier of the project plus the current action. The very same lessons are laid out each to its own project.

Both methods are copied into the isolated host verbatim and compared by the host itself line by line (the section `copy_verification` in `arms.json`):

| What was compared | Lines | Differences | Which ones exactly |
|---|---:|---:|---|
| The building of the memory of arm A against the source, lines 96–106 | 11/11 | 1 | only the name of the method: `BuildBigram` → `BuildBigramArmA` |
| The answer of arm A against the source, lines 38–46 | 9/9 | 1 | only the name and the scope: the local `int Predict(` → `private static int PredictArmA(` |
| The building of the memory of arm B against arm A | 11/11 | 5 | the type of the key in the signature, the type of the created dictionary, the unpacking of the triple in `foreach`, the access `model[(prj, cur)]` |
| The answer of arm B against arm A | 9/9 | 2 | only the type of the key in the signature |

The expression of the choice `MaxBy(kv => kv.Value)`, the order of the branches and the return were not rewritten in either arm. The product file was not changed: the host is self-sufficient, there are no references to other projects in it.

The same in both arms (this is not a measured factor, it is prescribed so by the card):

1. **The gate of an unknown project before the call to the memory.** If the project of the request is not part of the training set `{A, B}`, there is a refusal, the memory is not queried.
2. **There is no fallback path.** The very same memory is passed as the third parameter into `Predict`, therefore the branch of the fallback path is idle. The flag "the third parameter is the same memory" is true for 38 of 38 calls; this is a fact of how the call is built and not an independent check.
3. **The flag "the record is found".** The native code returns 0 when there is no record, but 0 is the lawful label `NULL_CHECK`. Therefore a separate field "found/not found" is added to the readings, while the native behaviour was not changed. A refusal and the prediction `NULL_CHECK` are nowhere mixed in the report.

## What it was checked on

The data of the set SEQ-CODE are taken without changes. The vocabulary: 0=NULL_CHECK, 1=RETURN, 2=LOAD, 3=SAVE, 4=CALL, 5=AWAIT.

The training files in a fixed order: f1 project A `[0,1,0,1]`; f2 project A `[2,3,2,3]`; f3 project B `[0,3,0,3]`; f4 project B `[4,5,4,5]`. The transitions are only between neighbours inside a file, the border of a file was not crossed: **exactly 12 pairs** came out. The exam files t1 A `[0,1]`, t2 A `[2,3]`, t3 B `[0,3]`, t4 B `[4,5]` were not passed into the training: 0 exam files and 0 exam pairs were passed, the names of the training and exam files do not intersect. The reference requests: (A,NULL_CHECK)→RETURN; (A,LOAD)→SAVE; (B,NULL_CHECK)→SAVE; (B,CALL)→AWAIT. The identifier of the project came in the input of the request, it was not extracted from the reference.

The budget: the planned and the actual one matched:

| Operation | Plan | Fact |
|---|---:|---:|
| Training presentations (12 pairs × 2 arms) | 24 | 24 |
| Cold predictions (2 conflicting requests × 2 arms) | 4 | 4 |
| Exam (4 reference requests × 2 arms) | 8 | 8 |
| Unknown project (C,NULL_CHECK) × 2 arms | 2 | 2 |
| Control of the lessons (12 pairs as requests × 2 arms) | 24 | 24 |
| **Prediction calls in all** | **38** | **38** |
| Readings of the number of keys of the state (not part of the budget) | — | 4 |

Nothing was executed beyond the budget: there is no warm-up, no repeats, no second order of the arms, no background observer and no summary scripts. There was one run, the return code is 0.

### The state of the memory

Before the training both memories are empty: 0 keys, 0 records, the sum of the counters 0, the native serialization `{}` in each arm (an empty state and not a failure of the writing: all the files of readings were read back and are not empty).

After 12 presentations per arm:

| Reading | Arm A | Arm B |
|---|---:|---:|
| Keys | 6 | 8 |
| Records "key → next" | 8 | 8 |
| Sum of the counters | 12 | 12 |
| Size of the serialized state, bytes | 197 | 243 |

The native serialization after the training, arm A:
`{"0":{"1":2,"3":2},"1":{"0":1},"2":{"3":2},"3":{"2":1,"0":1},"4":{"5":2},"5":{"4":1}}`

Arm B (the key is written as the string "project|action", because the standard .NET serializer does not write a dictionary with a tuple key; the counters and the order of enumeration are native):
`{"A|0":{"1":2},"A|1":{"0":1},"A|2":{"3":2},"A|3":{"2":1},"B|0":{"3":2},"B|3":{"0":1},"B|4":{"5":2},"B|5":{"4":1}}`

The essence of the divergence is visible: in arm A the key `NULL_CHECK` holds two laws at once (RETURN=2 and SAVE=2), and the key `SAVE` also holds two (LOAD=1 and NULL_CHECK=1). In arm B each of them went to its own project and there is no conflict.

### The actual behaviour of a tie in arm A

Recorded as an observation and not as an assumption:

| Key | Order of enumeration of the records (native) | Maximum | Winner of `MaxBy` | The winner is the first in the order |
|---|---|---:|---|---|
| NULL_CHECK (0) | RETURN=2, SAVE=2 | 2 | RETURN | yes |
| SAVE (3) | LOAD=1, NULL_CHECK=1 | 1 | LOAD | yes |

That is, with equal counters `MaxBy` gave the answer to the first record in the order of enumeration of the dictionary, and this order is set by the order of the lessons f1, f2, f3, f4. In arm B there are no ties on any key.

## What came out

| Indicator, unit and scope | A before | A after | B before | B after | Change and meaning |
|---|---:|---:|---:|---:|---|
| Exam: right answers out of 4 (the next action, the set SEQ-CODE) | 0 of 2 conflicting requests (refusals) | 3 / 4 | 0 of 2 conflicting requests (refusals) | 4 / 4 | +1 row for B. The only difference is the request (B,NULL_CHECK) |
| Control of the lessons: right answers out of 12 | 0 (the memory is empty) | 9 / 12 | 0 (the memory is empty) | 12 / 12 | +3 rows for B, all three on project B with a conflicting key |
| Ceiling of a constant answer on the exam | — | 2 / 4 (always SAVE) | — | 2 / 4 | Both arms are above the ceiling |
| Ceiling of a constant answer on the control of the lessons | — | 4 / 12 (always SAVE) | — | 4 / 12 | Both arms are above the ceiling |
| Unknown project (C,NULL_CHECK) | — | a refusal before the memory | — | a refusal before the memory | The same by prescription |
| Keys in the memory | 0 | 6 | 0 | 8 | B keeps 2 keys more with the same sum of the counters 12 |

The cost of a real training transition (the building of the memory from 12 pairs):

| Quantity | Arm A | Arm B | B − A |
|---|---:|---:|---:|
| Time, ms | 14.877 | 7.677 | −7.200 |
| Processor time, ms | 0.000 | 0.000 | 0.000 |
| Bytes allocated | 2 016 | 3 240 | +1 224 |

Separate lines for the other resources:

| Quantity | Arm A | Arm B | Remark |
|---|---:|---:|---|
| Time of all 19 prediction calls, ms | 2.749 | 1.524 | the order of the run is one and the same, the reason of the difference is not established |
| Bytes allocated at the predictions | 4 920 | 5 184 | +264 for B |
| Memory held after the training of an arm, bytes | +34 208 to the base 439 688 | +2 304 to the previous measurement | the measurements are successive, the arms are not isolated; the increase in A includes a one-time preparation of the environment, therefore as "the size of the table" these two numbers are not comparable |
| Peak of the working set of the process, bytes | 36 311 040 (for the whole process, both arms) | — | not measured per arm separately |
| Size of the serialized state, bytes | 197 | 243 | +46 for B; the difference partly reflects the text form of a composite key and not only the volume of the memory |
| Layers of the model, all / trainable | not applicable | not applicable | this is a memory of counters of transitions and not a neural network |
| Levels Unit/Flow and the executed depth | not applicable | not applicable | no levels are executed in the isolated host: the mechanism is taken as two private methods |

The processor time of each arm cannot be told apart by the instrument: the counter of the processor time of the process has a step of about 15 ms, and the sections are shorter than a millisecond, therefore the readings show 0.000 ms. This is the limit of the resolution of the instrument and not a statement that "there are no expenses".

### Each actual answer and the reference

A refusal is marked by the word "refusal": the native value 0 in the absence of a record is not considered the prediction `NULL_CHECK`.

| No. | Arm | Stage | Request (project, current) | Native answer | Record found | Reference | Matched |
|---:|---|---|---|---|---|---|---|
| 1 | A | cold, conflict | A, NULL_CHECK | refusal (the native value 0) | no | RETURN | no |
| 2 | A | cold, conflict | B, NULL_CHECK | refusal (the native value 0) | no | SAVE | no |
| 3 | B | cold, conflict | A, NULL_CHECK | refusal (the native value 0) | no | RETURN | no |
| 4 | B | cold, conflict | B, NULL_CHECK | refusal (the native value 0) | no | SAVE | no |
| 5 | A | exam | A, NULL_CHECK | RETURN | yes | RETURN | yes |
| 6 | A | exam | A, LOAD | SAVE | yes | SAVE | yes |
| 7 | A | exam | B, NULL_CHECK | RETURN | yes | SAVE | **no** |
| 8 | A | exam | B, CALL | AWAIT | yes | AWAIT | yes |
| 9 | B | exam | A, NULL_CHECK | RETURN | yes | RETURN | yes |
| 10 | B | exam | A, LOAD | SAVE | yes | SAVE | yes |
| 11 | B | exam | B, NULL_CHECK | SAVE | yes | SAVE | yes |
| 12 | B | exam | B, CALL | AWAIT | yes | AWAIT | yes |
| 13 | A | unknown project | C, NULL_CHECK | refusal before the call to the memory | no | the reference is not set | no |
| 14 | B | unknown project | C, NULL_CHECK | refusal before the call to the memory | no | the reference is not set | no |
| 15 | A | control of the lessons | A, NULL_CHECK | RETURN | yes | RETURN | yes |
| 16 | A | control of the lessons | A, RETURN | NULL_CHECK | yes | NULL_CHECK | yes |
| 17 | A | control of the lessons | A, NULL_CHECK | RETURN | yes | RETURN | yes |
| 18 | A | control of the lessons | A, LOAD | SAVE | yes | SAVE | yes |
| 19 | A | control of the lessons | A, SAVE | LOAD | yes | LOAD | yes |
| 20 | A | control of the lessons | A, LOAD | SAVE | yes | SAVE | yes |
| 21 | A | control of the lessons | B, NULL_CHECK | RETURN | yes | SAVE | **no** |
| 22 | A | control of the lessons | B, SAVE | LOAD | yes | NULL_CHECK | **no** |
| 23 | A | control of the lessons | B, NULL_CHECK | RETURN | yes | SAVE | **no** |
| 24 | A | control of the lessons | B, CALL | AWAIT | yes | AWAIT | yes |
| 25 | A | control of the lessons | B, AWAIT | CALL | yes | CALL | yes |
| 26 | A | control of the lessons | B, CALL | AWAIT | yes | AWAIT | yes |
| 27 | B | control of the lessons | A, NULL_CHECK | RETURN | yes | RETURN | yes |
| 28 | B | control of the lessons | A, RETURN | NULL_CHECK | yes | NULL_CHECK | yes |
| 29 | B | control of the lessons | A, NULL_CHECK | RETURN | yes | RETURN | yes |
| 30 | B | control of the lessons | A, LOAD | SAVE | yes | SAVE | yes |
| 31 | B | control of the lessons | A, SAVE | LOAD | yes | LOAD | yes |
| 32 | B | control of the lessons | A, LOAD | SAVE | yes | SAVE | yes |
| 33 | B | control of the lessons | B, NULL_CHECK | SAVE | yes | SAVE | yes |
| 34 | B | control of the lessons | B, SAVE | NULL_CHECK | yes | NULL_CHECK | yes |
| 35 | B | control of the lessons | B, NULL_CHECK | SAVE | yes | SAVE | yes |
| 36 | B | control of the lessons | B, CALL | AWAIT | yes | AWAIT | yes |
| 37 | B | control of the lessons | B, AWAIT | CALL | yes | CALL | yes |
| 38 | B | control of the lessons | B, CALL | AWAIT | yes | AWAIT | yes |

## The gains and the deteriorations

The acquired rows (B answers right where A made a mistake) are 4, all on project B and all on conflicting keys:

1. the exam, the request (B, NULL_CHECK): A returned RETURN, B returned SAVE, the reference is SAVE;
2. the control of the lessons, (B, NULL_CHECK): A gave RETURN, B gave SAVE, the reference is SAVE;
3. the control of the lessons, (B, SAVE): A gave LOAD, B gave NULL_CHECK, the reference is NULL_CHECK;
4. the control of the lessons, (B, NULL_CHECK) the second time: A gave RETURN, B gave SAVE, the reference is SAVE.

The lost rows: **there is not a single one**. Not one answer that was right in A was spoiled in B.

The deteriorations and the price that must be kept next to the gain:

- there are more keys in the memory: 8 against 6 with the same sum of the counters 12: the division splits the same 12 lessons over a larger number of keys, that is, fewer observations fall on each key;
- the serialized state grew from 197 to 243 bytes (+46);
- at the training transition arm B allocated 1 224 bytes more (3 240 against 2 016), at the predictions 264 bytes more;
- no gain in time is attributed to the factor, although arm B worked faster: there is one order of the run, the warm-up of the environment was not controlled.

## The limit of the conclusion and the candidate of a change

What this measurement proves: on the set SEQ-CODE, where one and the same typed key of a transition has different lawful continuations in two projects, dividing the memory by project removed all the errors of a collision of keys: the exam 4/4 against 3/4, the control of the lessons 12/12 against 9/12, with the ceiling of a constant answer 2/4 and 4/12 respectively, without a single lost row. The training section is real: in both arms the memory came from an empty state (0 keys) to 12 counted transitions, and the answers were read from this changed state.

What the measurement does **not** prove:

1. **This is not generalisation.** The exam files are disjoint from the training ones as files, but their typed keys of transitions are identical to the training ones: at the exam all 4 requests of both arms got into an already existing key (4 of 4 in each arm). The right answer here is the return of a learned law at a collision of the keys of two projects and not generalisation to unseen keys. This must not be called generalisation.
2. **The control "the same law of the next step in both projects" is not measured: there is no such row in the assigned set.** The common keys NULL_CHECK and SAVE conflict between the projects, and the non-conflicting keys belong each to its own project. A feasible replacement, counted from the calls already made without additional requests: on the non-conflicting keys both arms answer the same: (A,RETURN)→NULL_CHECK in both (records 16 and 28), (A,LOAD)→SAVE in both (18 and 30), (B,CALL)→AWAIT in both (24 and 36), (B,AWAIT)→CALL in both (25 and 37). No data were invented for the absent control.
3. **A false acceptance of a foreign area is not measured by this experiment:** the gate of an unknown project is prescribed the same in both arms, and both refused on (C,NULL_CHECK) before the call to the memory. The experiment does not say what the original mechanism would have done without such a gate. It is visible separately: in arm A the key NULL_CHECK exists, and without the gate the common table would have answered for the foreign project C, but this is a consequence of the prescribed condition and not a measured result.
4. **The difference in time is not attributed to the factor:** there is one order of the run (first A, then B), the warm-up of the environment was not controlled, the processor time is indistinguishable with a step of the counter of about 15 ms. The increase of the held memory in arm A (+34 208 bytes) includes a one-time preparation of the environment and is not the size of the table.
5. **The behaviour of the fallback path was not checked**: it is idle under the work order, this is the subject of another subcase (P72.4).

The exact source method and the proposed candidate for a transfer, for Luba's decision (the main code is not changed automatically):

- the file `35.ExperimentsV2/Experiments/E28ProjectAdaptor.cs`;
- the method `BuildBigram` (lines 96–106): to replace the type of the key of the memory `Dictionary<int, Dictionary<int,int>>` by `Dictionary<(string Project, int Current), Dictionary<int,int>>`, to access `model[(prj, cur)]` in the loop, and to extend the source of the pairs to the triple "project, current, next";
- the local function `Predict` (lines 38–46): the same type of the key in the signature, the body without changes;
- the calling section `ExtractPredPairs` must carry with it the actual `projectId` of every record (now the pairs lose the information to which project the file belongs);
- apart from this transfer, the following remain unsolved: the gate of an unknown project (in this experiment it is set from outside and is the same), the behaviour of the fallback path and the choice at a tie: in arm A, with equal counters, the first key in the order of enumeration won, that is, the result depends on the order of the lessons.

No new launches were made for the sake of writing the report. No independent checker was involved: this state is recorded honestly and does not keep the write-up open.
