# The experiment "a trained classifier assigns the topic of a piece of text" (P38-PRIMARY-01): it can assign a topic, and the answer really comes from the trained memory, but on this panel it is not more exact than the original path of the labelling

The domain: orchestration, the choice of a handler of a request (the profile of the check "The choice of an intention and a route", D07).
The executor: Claude Opus 5 (the identifier of the model `claude-opus-5`), the mode requested by the owner is the reasoning effort "xhigh"; the actual effort is not disclosed by the platform.
The checker: an independent check was not performed.
execution_status: COMPLETED.
learning_validity: VALID_FOR_NAMED_UNIT; the unit is the trainable memory of the route classifier of project 29 (the closed field `_train`), the writer is the product method `Train`, the reader is the product overload `Classify(int[])`; the raw before/after: rows of the memory 0 → 6, the fingerprint of the memory `e3b0c442…` → `9198d911…`, the cold panel 0 right of 2 against 2 of 2 of arm B with a limit of a constant answer of 1.
hypothesis_status: SUPPORTED_FOR_NAMED_METRIC on the indicator "the share of the pieces of the panel whose topic matched the reference, after one fit of the memory". The hypothesis of the passport P38.1 "a trained classifier sets the topic of a segment" is confirmed for this indicator and this panel.
The sources: the passport `docs/plans/replanning-possible-diffs/experimets/cards/P38-learned-segmentation.md` (the acting block, lines 1–33; the profile D07 is lines 268–281); the set of rows R-NATIVE from `35-P-fixture-packs.md` (lines 22–33); the contract of execution `34-P-experiment-execution-contract.md`; the rules of validity `30-failure-recovery-and-learning-validity.md`; the composition of the data `32-training-set-and-inference-contract.md`; the search for the means of starting and waiting `31-tool-discovery-and-wait.md`. The raw evidence is `before.json`, `arms.json`, `after.json`, `metrics.json`, `status.json`, `timing.json`, `product-source-reconciliation.json`, `product-source-reconciliation-runtime.json`, `product-source-pins.json`, `source-hashes.json`, `build.log`, `run-stdout.log`, `run-stderr.log`, `run-exitcode.txt`, `head.txt` in this same directory. The command: `pwsh -NoProfile -File "C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P3801/Run-Experiment.ps1"`. Exit code 0.

## The check profile is assigned by the architect

The acting block of the passport lists seven applicable profiles of the check and assigns none of them. The profile "The choice of an intention and a route" (D07) was assigned by the architect of the parent session: the measured output here is the topic of a piece, that is, the choice of a handler, and the features are supplied by the adapter as numbers, therefore the parse of C# is not measured in this contrast. This is a decision of the architect and not a record of the card itself.

## What was checked, in one question

A text is cut into pieces, and a topic must be assigned to each piece. Now the topic is assigned by the original path of the labelling. The question of the experiment: can a **trained** route classifier assign it, and, this is the main thing, does its answer come from the **trained memory** and not from the number of the piece.

The warning of the thirty-third experiment is taken into account in the construction and not in words. That experiment proved: the route classifier of project 29 has **two overloads of the same name, and the ordinary one of them does not read the trained memory at all**. Therefore the overload by string keywords was **not called even once** here, and each of the 16 records of an answer contains the full name of the actually called member of the class with the types of the parameters and the return type (the field `called_method` in `arms.json`). Each access is executed through the found description of the method, therefore the actually called member is saved in the raw data and not an assumption about it.

## What exactly was executed from the product

All five product files are executed **by a reference to the project**; not one line of the product algorithm is copied into the directory of the experiment, and the product code was not changed.

| Product file | Role in the experiment |
|---|---|
| `29.SemanticCompiler/Routing/RouteClassifier.cs` | the trainable route classifier: the unit being checked, arm B |
| `23.SemanticCompilerAdapter/AttributedSegmentRouter.cs` | the labelling router: the reader of arm A |
| `23.SemanticCompilerAdapter/DomainClassifierUnit.cs` | the own classifier of arm A |
| `29.SemanticCompiler/Development/DevelopmentPromptCompiler.cs` | the compiler of prompts: the preparation of the inputs of arm A |
| `12.SemanticCompiler/Routing/RouteClassifier.cs` | another classifier of the same name, which arm A actually accesses |

The only narrow copy is `src/P3801E24SegmentInputBridge.cs`: four lines of matching the fields from the closed method `BuildSegmentInputs` (`35.ExperimentsV2/Experiments/E24AttributedRouter.cs`, lines 192–203). Its header names the source, the date of taking, the fingerprint of the source, a line-by-line list of what is copied and a line-by-line list of what is not transferred, with a reason. The copy was needed because the public method `Run` of the same class is not applicable to the text of this experiment: it requires no fewer than four files (line 25) and works on its own hard-wired examples. Arm A therefore repeats **the same sequence of calls** that the original experiment E24 uses (line 80): the compiler of prompts, then the labelling router.

In the directory of the experiment there are also two isolated implementations of already existing contracts of a store and of an event journal: without them the product classifier cannot be built. Over the whole run the classifier did not access them even once: 0 saves, 0 loads, 0 events (`after.json`).

Where the skill lies and who reads it:

- a lesson is written by the method `Train` (line 70) into the closed list of labelled sets of features (line 14); the list is cleared entirely (line 72), therefore six lessons are **one fit of the memory of six lessons** and not six additions;
- the trained memory is read by the overload by numeric features `Classify(int[])` (line 77): with an empty memory it answers with a real refusal `NOT_TRAINED` (line 79), otherwise it looks for the nearest neighbours by the Jaccard measure (line 83);
- the number of neighbours is assigned by the passport as 1 and passed explicitly: the default value of the product constructor is 5 (line 18).

## What it was checked on

The text of the experiment: `// explain method\nreturn value;\n// fix null error\nif(x==null) throw new Exception();`

The panel is two pieces assigned by the passport. The reference was kept separately from the input and **was not passed to any mechanism**; it was not written into the output object either.

| Piece | Lines | Text | Assigned features | Reference |
|---|---|---|---|---|
| S1 | 1–2 | `// explain method` / `return value;` | `[10,11]` | CODE_Q ("a question about code") |
| S2 | 3–4 | `// fix null error` / `if(x==null) throw new Exception();` | `[30,31]` | BUG ("a bug") |

The lessons are six rows of the set R-NATIVE: `[10,11]→CODE_Q`, `[10,12]→CODE_Q`, `[20,21]→PLAN`, `[20,22]→PLAN`, `[30,31]→BUG`, `[30,32]→BUG`. The features of the pieces are assigned by the passport and are **the same before and after the training**.

Two arms:

- **A** is the original path of the labelling: the product compiler of prompts, then the product labelling router `Route`.
- **B** is the same output object `AttributedSegmentDocument`, but the topic is taken from the trained classifier of project 29 by the numeric features of the piece.

## What came out: a row-by-row table with the overload called

| Piece | Reference | Cold (before the training) | Arm A | Arm B | Permuted features |
|---|---|---|---|---|---|
| S1 `[10,11]` | CODE_Q | **REFUSAL `NOT_TRAINED`** | CODE_Q | **CODE_Q** | **BUG** (`[30,31]` were given) |
| S2 `[30,31]` | BUG | **REFUSAL `NOT_TRAINED`** | BUG | **BUG** | **CODE_Q** (`[10,11]` were given) |
| Right of 2 | — | **0** | **2** | **2** | 2 (the reference here is the topic of the other piece) |
| Overload actually called | — | `SemanticCompiler29.RouteClassifier.Classify(Int32[]) -> OperationResult<Domain>` | `SemanticCompilerAdapter.AttributedSegmentRouter.Route(IReadOnlyList<AttributedSegmentInput>, IReadOnlyDictionary<String,Object>) -> AttributedSegmentDocument[]` | `SemanticCompiler29.RouteClassifier.Classify(Int32[]) -> OperationResult<Domain>` | the same as in arm B |

The overload by string keywords `SemanticCompiler29.RouteClassifier.Classify(String[]) -> Domain` (line 52) was **not called even once** in this experiment; its name is saved in `arms.json` as a separate field exactly as "was not called".

A check for the right overload: **arm B matched the cold panel row by row 0 of 2**. If the match were full, it would mean a call of the overload that is not trainable; there is no such sign.

## The obligatory controls, all closed by a number

1. **The boundaries of the pieces, the input of the classifier and the topic actually obtained are saved** for each of the 16 accesses: `arms.json`, the fields `span_first_line`, `span_last_line`, `span_text`, `input_features`, `input_segment_id`, `input_predicate_ids`, `input_existing_domain`, `answer`, `called_method`.
2. **The reference was not written into the output object and not passed to the mechanisms.** In arm A the topic came from the product chain, in arm B from the answer of the trained classifier. The reference is used only at the counting of the right answers after the run.
3. **The topic follows the features and not the number of the piece.** The way is not set by the passport; it was assigned by the architect of the parent session: a permutation of the features. The first piece was given `[30,31]`, the second `[10,11]`. **The answers changed places following the features: 2 answers of 2 changed.** If the topic came from the number of the piece, the answers would have remained `CODE_Q` and `BUG` in their places. These are two accesses beyond the budget, taken out as a separate group.
4. **The cold panel is measured** before the training: 2 accesses, both returned the real product refusal `NOT_TRAINED`, 0 right of 2. This is not an invented call of an empty trainable object: the product API admits such an instance, and exactly its real answer is recorded.
5. **The controls on the training rows: 6 right of 6.** I mark directly: the sets of features of these six rows literally match the lessons, therefore **this is an exact return of what was learned and not a generalisation**. The same refers to the two rows of the panel: `[10,11]` and `[30,31]` are the first and the fifth lessons.
6. **The limit of a constant answer: 1 of 2.** It is counted by an enumeration of all six possible constant topics (`CODE_Q` 1, `BUG` 1, `PLAN` 0, `ARCH` 0, `REFACTOR` 0, `UNKNOWN` 0); on a panel of two rows with two different references any constant answer hits no more than one. **Both arms exceeded the limit: A 2 of 2, B 2 of 2**, each with two different answers. The cold arm gave one single answer (a refusal) and did not exceed the limit.
7. **The record `0 → 0`, honestly: it is not here.** The cold panel 0 right of 2 → arm B 2 of 2, the memory 0 rows → 6 rows, the fingerprint of the memory changed. Neither arm remained at zero.

## The budget: the assigned one against the actual one

| Counter | Assigned by the passport | Actually |
|---|---:|---:|
| Fits of the memory | 1 | **1** |
| Lessons | 6 | **6** |
| Accesses to the mechanism | 12 | **12** (2 cold + 2 of arm A + 2 of arm B + 6 control ones) |

**Operations beyond the budget: 4, in two separate groups, each with a reason:**

| Group | Accesses | Reason |
|---|---:|---|
| Group 1: a permutation of the features | 2 | The obligatory control "the topic is obliged to come from the trained memory and not from the number of the piece". The passport requires this control but gives no way and allots no accesses for it; the way was assigned by the architect of the parent session |
| Group 2: arm A before the training | 2 | A check symmetrical to the warning of the thirty-third experiment: to show **by a measurement and not by a reading of the code** that the original path of the labelling does not depend on the training of the classifier of project 29. The result: the answers of arm A before and after the training matched row by row **2 of 2** |

Separately, not being accesses of the compared arms, the following were performed: **5 preparatory accesses** to the product compiler of prompts (one diagnostic one for the full text and one for each assigned piece in each of the two runs of arm A) and **3 readings of closed fields** of the object for the snapshots of the memory and the number of neighbours. Each is listed in `metrics.json`, section `operations_outside_the_call_counter`.

**A defect of the setting: for the author of the card.** The budget line of the passport counts only the lessons and predictions of the arms and does not provide for accesses for the obligatory controls of the contracts 30 and 32. This is **the fourth card in a row** with the same defect: it was noted by the thirty-sixth experiment, repeated itself in the thirty-seventh and repeated itself here. The second defect of the same nature: the card requires a proof that the topic comes from the trained memory but does not name the way of the proof: the way had to be assigned by the architect.

## The gains and the deteriorations

**What is acquired measurably.** The trained classifier is really able to assign the topic of a piece, and its answer is really read from the trained memory: from a full refusal `NOT_TRAINED` to 2 right of 2 after one fit of six lessons, with a limit of a constant answer of 1, and with a proved dependence of the answer on the features (the permutation turned over both answers). The price of the training is tiny: 3.1225 ms and 640 bytes for six lessons.

**The main deterioration: there is no growth of the accuracy over the existing path.** Arm A gave the same 2 right of 2. On this panel the trained classifier is **not better** than the original path of the labelling; it only shows that it is able to take its place. This must not be called an improvement of the quality.

**The second deterioration: the output object of arm B is poorer.** The trained overload returns only the topic and produces neither a confidence nor a list of evidence. In arm A these fields are filled by the product (piece 1: confidence 0.90, evidence `explain`, `return`; piece 2: confidence 0.95, evidence `error`, `exception`, `fix`, `null`, `compiled_predicate_profile`), in arm B the confidence is written as a zero, as a sign of absence and not as a measured value. **The confidence is not measured by arm B.**

**The third deterioration: the trained path requires numeric features from outside.** Here the passport assigned them, constant and identical before and after the training. The original path of the labelling extracts the features from the text itself.

**The fourth, a structural one.** The trained memory of the classifier of project 29 **cannot be reached by any means** from the labelling router. The router holds its own classifier (line 32), and that one holds **another class of the same name from project 12** (line 34 of the file `DomainClassifierUnit.cs`). The trained classifier of project 29 cannot be passed there by the constructor. That is why arm B is arranged as it is arranged: the topic is substituted in the output object **outside** the router. The own classifier of arm A has its own trainable path, but it leads into project 12; this experiment did not train it and did not measure it.

## The most unpleasant of what is measured: without assigned boundaries of the pieces the original path is wrong

The diagnostic access to the product compiler on the **full** text (the record `#1` in `arms.json`) gave **one piece with the topic BUG** and not two. That is, if the boundaries had not been assigned by the passport, the lines `// explain method` / `return value;` would have got into one piece with the bug and would have got the topic "a bug".

Hence also the honest frame of the result of arm A: its 2 of 2 are obtained **because the passport gave the boundaries of the pieces**. On each separate piece the product compiler assigns the topic right (piece 1 → CODE_Q, piece 2 → BUG), but it did not segment the same text itself.

## The levels of the architecture: the trainable unit is not a permitted level

A comparison by the permitted levels of the training hierarchy of the project (`ILearningMachine<TDomain>`, `ILogicalOrchestrator`, `ILogicalFlow<TInput>`, `ILogicalUnit<TInput,TOutput>`, `ILearningMachinePair<TPersonal,TGlobal>`):

- the trainable unit of this experiment, `SemanticCompiler29.RouteClassifier`, inherits the base service of project 29 and implements its own contract `IRouteClassifier29` (line 12 of the source). **It is not a permitted level of the training hierarchy.** Its mechanism, a search for the nearest neighbour by the Jaccard measure over a memory of labelled examples, is admissible only as an internal detail inside a permitted level, and this experiment honestly calls it exactly that;
- arm A, on the contrary, stands on a permitted level: `SemanticCompilerAdapter.AttributedSegmentRouter` is declared as `ILogicalUnit<DevelopmentPromptCompilation, AttributedSegmentDocument[]>` (line 26), and its internal classifier as `ILogicalUnit<DomainClassifierRequest, DomainClassification>` (line 28 of the file `DomainClassifierUnit.cs`);
- what this means for the conclusion: the experiment proved the trainability of a mechanism that by itself is not covered by a permitted level. The phrase "a trained classifier sets the topic of a piece" is true for the indicator of this panel, but **this experiment does not give an architectural legalisation of the trained path**: the wrapping of the trainable classifier into a permitted level is a separate work that was not performed here.

## What is not confused with training here

- **A check, a saving and a repeated opening of data** were not performed at all. The isolated store and journal got 0 saves, 0 loads, 0 events; this unit had no checkpoint, passport, export or import in the run.
- **A change of the trained state:** performed exactly once: the memory 0 rows → 6 rows, the fingerprint `e3b0c442…` → `9198d911…`.
- **A real start of a training with measurements:** performed in the volume assigned by the passport: one fit of six lessons, after which all four groups of answers are measured. This is **not** a training of a neural model: 0 updates of weights, a memory of examples has no layers.
- **What remained before claims about a reuse and a readiness:** the saving and the repeated load of the trained memory (there was no such path in the run), a generalisation to features outside the training rows and a way of getting numeric features from real code. Not one of the three is begun by this experiment.
## The limit of the conclusion: what this experiment does not prove

- **The extraction of these numeric features from arbitrary code is not claimed by the experiment at all.** The features `[10,11]` and `[30,31]` are assigned by the passport as constant ones; the adapter gives them out identically before and after the training. Where such numbers will come from on real code was not checked here.
- **A generalisation was not measured at all.** Both sets of features of the panel literally match the lessons, therefore 2 of 2 of arm B and 6 of 6 of the controls are an exact return of what was learned and not an ability to answer to new features. This is a limitation of the set R-NATIVE and not a conclusion about the mechanism.
- **The quality of the segmentation was not measured.** The boundaries of the pieces are assigned by the passport. It is measured only that the product compiler returned one piece instead of two on the full text.
- **The metric of the length of a prompt from the title of the card was not measured in this subcase.**
- **The source of the topic inside arm A is not separated by this measurement.** In the output object the topic matched the topic given by the compiler; line 89 of the file `AttributedSegmentRouter.cs` says that a topic of the piece known in advance has priority over the own classifier of the router. But on this panel the own classifier, judging by the saved evidence, would have given the very same topics, therefore **the two sources cannot be distinguished by the answer alone**; the separation rests on a reading of the code and not on a measurement. This experiment did not perform a separate access to the own classifier of arm A.
- **The confidence of arm B is not measured** (the mechanism does not produce it).
- **The other subcases of the card P38 were not touched**, and the trainable path of project 12 inside arm A was not trained and not measured.
- The difference in time between the arms must not be attributed to the factor: the order is fixed (arm A before the training → cold → training → arm A → arm B → controls → permutation), and the first access of each path carries the one-time costs of the first execution.
- There is no neural model; 0 updates of weights. A memory of labelled examples is trained, it has no layers.

## The candidate of a change for a decision of Luba

The main code does not change automatically. The measured state of affairs gives one meaningful candidate and one question to the author of the card.

**The candidate.** The exact source method: `23.SemanticCompilerAdapter/AttributedSegmentRouter.cs`, the constructor (line 34) and the field of the own classifier (line 32). The proposed shift: to give the labelling router a possibility to accept the **trained** route classifier of project 29, either directly or through an extension of `DomainClassifierUnit`, which is now rigidly bound to the class of the same name of project 12 (line 34 of the file `DomainClassifierUnit.cs`). Why: today the training of the classifier of project 29 **physically does not reach** the labelling of the pieces, and this experiment was able to show its work only by substituting the topic in the output object outside the router. What this will **not** give: not one per cent of accuracy on this panel, both arms already give 2 of 2. This is a change of the reachability of the training and not of the quality of the answer. Not checked before the transfer are: all the callers of the labelling router, the influence on the product tests, the behaviour with the topic `UNKNOWN` of the compiler and where in the product the numeric features for the trained overload will come from.

**The second, more expensive candidate** (a separate decision, not grounded numerically by this experiment): the priority of a topic of the piece known in advance (line 89) means that on a piece with a non-empty topic of the compiler no training of the classifier of the router can influence the topic. If the training is to have a voice, the order of the priorities must be reconsidered; but this is a product decision and not a conclusion of the measurement.

**A question to the author of the card that the executor did not solve.** A panel of two rows with two different references gives a limit of a constant answer of 1 of 2, and this is a very weak control: any arm that distinguishes two inputs exceeds it. If a distinction is to be checked seriously, the panel must be wider or contain rows that are not in the lessons.

## The comparison with the product snapshot and the pinning

The comparison was performed **three times**: by the executor at the first reading, by the launcher directly before the build and by the host of the experiment itself already in the working process, before the first lesson.

- The head of the branch at the moment of the run: `c936cadfc446804a607b458cbab54a2db4c1aa6b`, the branch `codex/dpo-implementation`. The same as at the first reading; **there was no need to pin anew**.
- All six pinned product files matched both the first reading and the snapshot of the design of the passport `6e58d068db4de36b82afff49fd8a8f98eba8eb9c`: 6 of 6 matched, there are no uncommitted edits.
- The fingerprints: `RouteClassifier.cs` (project 29) `c89562f8…`, `AttributedSegmentRouter.cs` `34e731ff…`, `DomainClassifierUnit.cs` `278c243f…`, `DevelopmentPromptCompiler.cs` `3fd8cfb4…`, `E24AttributedRouter.cs` `b9a2a434…`, `RouteClassifier.cs` (project 12) `efa76e88…`. The full values are `product-source-reconciliation.json` and `product-source-reconciliation-runtime.json`.
- The supporting lines of the source code are written out by a search over the text and not hard-wired by numbers: 14 lines, `product-source-pins.json`.

## Execution

The build took 21.44 s, 0 errors, 0 warnings; the run 3.19 s; in all 24.64 s with limits of 600/900/1800 s. Exit code 0. The peak of the working set of the process, 38 133 760 bytes, is a common one and is not attributed to the arms.

A protection from an empty run is included in the scenario: if the actual number of accesses to the mechanism had not matched the expected one (12 budget ones and 4 beyond the budget) or not one had been performed, the process would have returned code 9 and not zero. Actually it matched, therefore the code is 0.

The means of starting and waiting was chosen by the catalogue of tools of the current environment before the command was issued: a synchronous start of the shell with a waiting limit of 600 000 ms, which covers the assigned limits of the experiment; there was one issue, the result was read in the same turn, no second process and no polling by a timer were created.

No new runs were made for the sake of composing the report; all the numbers are taken from the saved raw files of this attempt. An independent check was not performed.
