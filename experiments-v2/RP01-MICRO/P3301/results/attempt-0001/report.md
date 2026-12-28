# The experiment "trained domain routing and its real overload" (P33-PRIMARY-01): the ordinary overload of the route classifier does not read the trained memory at all

The domain: orchestration, the choice of a handler of a request (the profile of the check "The choice of an intention and a route", D07).
Executor: Claude Opus 5 (the model identifier `claude-opus-5`), the default session mode; the actual reasoning effort is not disclosed by the platform.
Checker: the check was not performed.
execution_status: COMPLETED.
learning_validity: VALID_FOR_NAMED_UNIT; the unit is the trainable memory of labelled sets of features of the route classifier (the private field `_train`), the writer is the method `Train`, the reader is the overload `Classify(int[])`; the raw before/after: rows in the memory 0 → 6, the fingerprint of the memory `e3b0c442…` → `97463ccf…`, a shift of the labels changed 6 answers of 6.
hypothesis_status: NOT_SUPPORTED_IN_VALID_COMPARISON. The hypothesis of the passport "the ordinary overload reads the trained state" is measured in a valid learning comparison and was not confirmed.
Sources: the passport `docs/plans/replanning-possible-diffs/experimets/cards/P33-domain-classifier.md` (the current block, lines 1–33); the set of rows R-NATIVE from `35-P-fixture-packs.md`; the execution contract `34-P-experiment-execution-contract.md`; the raw evidence is `before.json`, `arms.json`, `after.json`, `metrics.json`, `status.json`, `timing.json`, `source-snapshot-compare.json`, `product-source-pins.json`, `source-hashes.json`, `build.log`, `console-transcript.log` in this same folder. The command: `pwsh -NoProfile -File "C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P3301/Run-Experiment.ps1"`. Exit code 0.

## The check profile is assigned by the architect

The current block of the passport did not name a D section. The profile "The choice of an intention and a route" (D07) was assigned by the architect of the parent session: the exam rows of the set R-NATIVE ("explain method", "plan implementation", "fix null error") are a choice of the handler of a request and not one subject topic. This is a decision of the architect and not a record of the card itself.

## What was changed

One factor: which of the two overloads of one and the same product class answers one and the same row of the panel.

The mechanism under study is the real product route classifier `SemanticCompiler29.RouteClassifier`, the file `29.SemanticCompiler/Routing/RouteClassifier.cs`. It is executed from the product through a reference to the project; not one line of the product algorithm is copied into the folder of the experiment, and the product code was not changed. The folder of the experiment contains only the assigned rows of the set and two isolated implementations of the contracts of the store and of the log, without which the product object cannot be built (over the whole run the classifier never turned to them: 0 saves, 0 loads, 0 events).

Where the skill lies and who reads it:

- a lesson is written by the method `Train` (line 70) into the private list of labelled sets of features (line 14); the list is cleared as a whole (line 72), therefore six rows are **one fit of the memory on six lessons** and not six additions;
- the trained memory is read by the overload by features `Classify(int[])` (line 77): with an empty memory it answers with the refusal `NOT_TRAINED` (line 79), otherwise it searches for the nearest neighbours by the Jaccard measure (line 83);
- the ordinary overload by text `Classify(string[])` (line 52) does not turn to this memory: first it votes by the static map of predicates (line 57), then it falls back to the static keyword rule (lines 66 and 93).

The number of neighbours is assigned by the passport as 1 and is passed explicitly: the default value of the product constructor is 5 (line 18).

## What it was checked on

The panel is six rows of the set R-NATIVE. Every row has two inputs of one and the same example: a set of features for the trained overload and a text for the ordinary one. The reference is taken from the set and is not invented.

The lessons (six rows): `[10,11]→CODE_Q`, `[10,12]→CODE_Q`, `[20,21]→PLAN`, `[20,22]→PLAN`, `[30,31]→BUG`, `[30,32]→BUG`.

Four arms on this same panel:

1. **COLD** is the ordinary overload by text before any training (the memory is empty, 0 rows).
2. **A** is the same ordinary overload on a trained instance.
3. **B** is the trained overload by features on the same instance.
4. **C** is the trained overload on a **separate** instance, trained with the same features with shifted labels (CODE_Q→PLAN, PLAN→BUG, BUG→CODE_Q).

Why the cold arm is taken exactly for the ordinary overload: the hypothesis concerns it, therefore "before" and "after" must differ exactly by the training and not by the overload. The cold behaviour of the trained overload was **not measured** by this experiment: the budget of 24 accesses is taken by the four arms; its refusal on an empty memory is established only by reading the source code.

The assigned and the actual budget matched exactly: lessons 12 of 12 (two fits of six each), accesses 24 of 24 (6+6+6+6). Operations above the budget: **zero**: no warm-up, no repeat, no order B→A, no re-check. Separately, without being accesses to the mechanism, the following were performed: 4 readings of the private field of the memory for the snapshots of the state, 2 readings of the private field of the number of neighbours and 2 static analyses of a method body.

Every access is executed through the found description of the method, therefore `arms.json` holds the actually called member of the class and not an assumption about it.

## What came out

Row by row over the panel (one reference, the answers of four arms):

| Row of the panel | Features | Text | Reference | COLD | A | B | C |
|---|---|---|---|---|---|---|---|
| E1 | `[10,11]` | explain method | CODE_Q | CODE_Q | CODE_Q | CODE_Q | PLAN |
| E2 | `[10,12]` | describe return | CODE_Q | CODE_Q | CODE_Q | CODE_Q | PLAN |
| E3 | `[20,21]` | plan implementation | PLAN | PLAN | PLAN | PLAN | BUG |
| E4 | `[20,22]` | build workflow | PLAN | PLAN | PLAN | PLAN | BUG |
| E5 | `[30,31]` | fix null error | BUG | BUG | BUG | BUG | CODE_Q |
| E6 | `[30,32]` | debug exception | BUG | BUG | BUG | BUG | CODE_Q |

| Indicator, unit and scope | COLD | A | B | C | Meaning |
|---|---:|---:|---:|---:|---|
| Right routes of 6 | 6 | 6 | 6 | 0 | in arm C the reference of the panel is deliberately not reached: its memory was trained on other labels |
| Distinct answers | 3 | 3 | 3 | 3 | not one arm was reduced to a constant answer |
| Ceiling of a constant answer | 2 | 2 | 2 | 2 | three labels with two rows each: the best constant answer covers 2 of 6 |
| Match with COLD row by row | — | 6 of 6 | — | — | **the main result**: the training did not change a single answer of the ordinary overload |
| Match with B row by row | — | — | — | 0 of 6 | the shift of the labels changed all 6 answers of the trained overload |
| Actually called method | `Classify(String[]) -> Domain` | the same | `Classify(Int32[]) -> OperationResult<Domain>` | the same | the trace is saved for every one of the 24 accesses |

The mandatory controls, all closed by a number:

1. **The limit of a constant answer.** Three labels, six rows: the best constant answer gives **2 of 6**. The best arm gave 6 of 6, that is, above the limit; but this by itself is not a learning result (see item 3).
2. **A shift of the labels must change the trained path.** **6 answers of 6** are changed. The trained overload by features really reads the trained state.
3. **A success of the keyword rule without training is not counted as training.** Arm A matched arm COLD **row by row 6 of 6**. Before the training the memory contained 0 rows, after it 6, and the answers of the ordinary overload did not move on a single row. Its 6 of 6 is a static keyword rule and not a learned behaviour: "fix/null/error" and "debug/exception" get into the list of errors, "plan/build/workflow" into the planning list, the other two rows fall into the default answer CODE_Q.
4. **The trace of the actually called method.** It is saved for every access. As auxiliary evidence: a static analysis of the method bodies showed that the body of the ordinary overload does **not turn** to the field of the trained memory, and the body of the trained one does. This is additional evidence; the main one is the match of the arms A and COLD.
5. **The values of the routes were compared and not only the number of accesses**: the row-by-row table above and the field `calls` in `arms.json`.
6. **The record 0→0.** There is none here: the ordinary overload has the transition 6 → 6, the trained memory 0 rows → 6 rows with a proven dependence of the answer on the labels. Not one arm stayed at zero.

The cost. The fit of the memory of instance 1: 3.3058 ms / 392 bytes; of instance 2: 0.1408 ms / 392 bytes. The panels: COLD 26.2223 ms / 23 424 bytes, A 0.2304 ms / 26 224 bytes, B 15.4354 ms / 37 872 bytes, C 0.1490 ms / 35 056 bytes. The order of the arms is fixed (COLD → A → B → C), therefore the difference in time **must not** be ascribed to the overload: the first accesses of every overload carry the one-time expenses of the first execution. The peak of the working set of the process, 36 319 232 bytes, is common and is not ascribed to the arms. The layers of the model: there is no neural model, the weight updates are 0; what is trained is a memory of labelled examples, it has no layers. The levels Unit/Flow: the class under study inherits the base service of project 29 and implements that project's own contract; it is not a permitted level of the training hierarchy.

The build 12.5006605 s, 0 errors and 0 warnings; the run 1.6197373 s; exit code 0. The comparison of the three executed product files with the design snapshot `6e58d068db…`: 3 of 3 matched. The fingerprint of the branch at the moment of the run is `cfef8a9650…`.

## The gains and the deteriorations

The measured useful result is not a growth of accuracy but **a closed uncertainty about the route of the training**: it is proven which overload exactly carries the learned behaviour and which one answers independently of it. Before the experiment both gave 6 of 6 on this panel and looked interchangeable; now it is visible that this is a coincidence and not an equivalence.

The second measured gain: the price of the training turned out to be tiny and constant, 392 bytes and fractions of a millisecond for six lessons in both instances.

The deteriorations and unpleasant facts next to it:

- the ordinary overload by text **does not improve from training at all**: however many lessons are written, its answer on this panel will not change;
- arm C gives 0 of 6 against the reference of the panel: this is the expected behaviour of the control, but it also shows that the trained overload trusts the labels blindly: a wrong labelling of six lessons turns all six routes around without a single sign of doubt;
- the trained overload cannot say "I do not know": a refusal is provided in it only for an empty memory, there is no distance threshold;
- on the panel the trained path allocates more memory (37 872 bytes in arm B against 26 224 in arm A), but the fixed order of the arms does not allow this to be called the pure price of the overload.

## The limit of the conclusion and the candidate of a change

What the measurement proves:

- the overload `Classify(string[])` (line 52) does not read the trained memory: 6 matches of 6 with the cold arm while the state of the memory changed, plus a static analysis of the method body;
- the overload `Classify(int[])` (line 77) reads the trained memory: the shift of the labels changed 6 answers of 6;
- six lessons really change the state of the unit: 0 rows → 6 rows, the fingerprints of the memory of the two instances are different.

What the measurement does **not** prove:

- **generalization was not measured at all.** The sets of features of the exam literally match the training ones, therefore the 6 of 6 of arms B and C is an exact return of what is learned and not an ability to answer on new features. This is a limitation of the set R-NATIVE and not a result about the mechanism;
- the 6 of 6 of the arms COLD and A says nothing about the quality of the keyword rule outside these six rows: the six texts are selected by the set and get into the word lists directly;
- the cold behaviour of the trained overload is not measured; it is established only by reading the code;
- the cause of the difference in time between the arms is not established: the order is fixed, there is no separate control of the first execution;
- the experiment says nothing about the other subcases of the card (the refusal threshold, the deduplication of examples, the priority of a segment, a cold load) and about two other consumers, the wrapper of project 12 and the keywords of project 22: they did not take part in the run.

No defect of working product code was found. Both overloads do exactly what is written in their bodies. The price of a structural state of affairs is measured: **in the class with the name "route classifier" two overloads with the same name `Classify` behave in fundamentally different ways: one is trainable, the other is not, and this is indistinguishable by the name of the method.** Any calling code that takes the overload by text will receive a deterministic answer and will never notice that the training passed it by.

The candidate for a change, for the decision of Luba (the main code is not changed automatically):

- the exact source method: `29.SemanticCompiler/Routing/RouteClassifier.cs`, the overload `Classify(string[])`, lines 52–67;
- the proposed shift: to make the independence of this overload from the training **explicit**: to rename it to `ClassifyByStaticRules(string[])` (or, if the renaming is expensive, to keep the name and to add to line 52 a comment and a deprecation flag), keeping the behaviour byte for byte as before;
- why this is useful: the only way to confuse the trainable and the untrainable path, the choice of an overload by the name, disappears;
- what this will **not** give: not one change of the answers, no growth of accuracy, no generalization. This is a change of the honesty of the name and not of the behaviour;
- not checked before the transfer: all the callers of the text overload in projects 12, 22 and 29, the influence of the renaming on the product tests and on the public contract `IRouteClassifier29`.

The second, more expensive candidate (a separate decision, not grounded numerically by this experiment): the trained overload has no distance threshold, therefore it always answers. This is the subcase of the card "refusal on an unfamiliar input", and the author of the card must assign it.

An independent check was not performed. No new launches were made for the sake of writing the report; all the numbers are taken from the saved raw files of this attempt.
