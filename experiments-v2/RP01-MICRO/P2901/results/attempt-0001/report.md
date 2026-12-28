# The formula memory learned exactly what it was taught: 8 of 8 right answers with the ceiling of a constant answer 2, and the arm with shifted right-hand sides did not repeat the other arm's answer even once in 8

Domain (the subject topic of the training): the symbolic notation of formulas, a trainable link between the left-hand and the right-hand side of an expression (the check profile "Formulas and symbolic expressions", number D14 in the card). A wider command of mathematics is not claimed.
Executor: Claude Opus 5 (`claude-opus-5`), the default session model, without switching.
Checker: the check was not performed. A separate independent checker was not assigned; a self-check is not an independent check.
execution_status: **COMPLETED**. All three arms went through the assigned chain to the end, exit code 0, refused rows of the panel 0, repeats of the run 0.
learning_validity: **VALID_FOR_NAMED_UNIT**. The unit is the product memory for completing expressions (`21.AgentInfrastructure/Logical/ExpressionCompletionUnit.cs` on top of the store `23.SemanticCompilerAdapter/ExpressionCompletionCore.cs`), executed directly, without copies. The raw data before and after: [cold state](before.json), [two trainings](arms.json), [the panels after the training](after.json). Before the training a trained instance does not exist (`NO_TRAINED_UNIT`, 0 correspondences, right ones 0 of 10); after the training every arm being trained has 4 correspondences, and the ordinary consumer reads exactly them. The behaviour is acquired and not retained.
hypothesis_status: **SUPPORTED_FOR_NAMED_METRIC** according to the indicator "a right return of the learned right-hand side": 8 of 8 answerable rows with the ceiling of a constant answer 2 of 8 and 4 distinct answers. **For a generalization to an unknown formula the hypothesis stays not proven:** both unknown left-hand sides are rejected, productive completions are 0 of 2.
Sources: the passport is the block "The current experiment P29-PRIMARY-01" at the start of the card "A useful domain memory of formulas" (`docs/plans/replanning-possible-diffs/experimets/cards/P29-formula-memory.md`), the subcase P29.1; the execution contract (`.../34-P-experiment-execution-contract.md`); the set FORMULAS (`.../35-P-fixture-packs.md`); the launch and waiting tools (`.../31-tool-discovery-and-wait.md`); the command is `pwsh -NoProfile -File .../P2901/Run-Experiment.ps1`. Nearby: [the comparison of the arms](comparison.json), [counters and expenses](metrics.json), [limits of the conclusion](interpretation.json), [fingerprints of the inputs](source-hashes.json), [the comparison with the design snapshot](source-snapshot-compare.json), [the reference lines of the product code](product-source-pins.json), [the state of arm A](states/A_state.json), [the state of arm B](states/B_state.json), [the state of arm C](states/C_state.json), [time](timing.json), [the run log](run.log). The fingerprint of the repository at the moment of the run is `cf8f286e5a`.

## The hypothesis

The trainable memory of formulas answers the question "what does this left-hand side equal". A lesson looks like a whole formula `Revenue - Cost = Profit`; the teacher cuts it at the equals sign, on the left it receives a key, on the right an answer. A request looks like `Revenue - Cost =`, and only the right-hand side is expected.

Exactly one statement was checked: **the answer comes from a really learned correspondence and not from something else**, not from a constant answer, not from a parsing of the notation and not from the text of the request itself. Therefore there are three arms in the experiment and not two.

## What was changed

The only factor is **the content of the lessons: which right-hand sides are written into the memory**. The code, the normalization of the notation, the order of the lessons, the panel of requests and the way of reading the answer are literally the same in arms B and C.

**Arm A is a training on an empty set of lessons.** No trained unit is created at all: this is the state "there is no trained unit" (`NO_TRAINED_UNIT`). An invented instance was not created, the ten logical accesses to arm A are recorded **without** calling an answer: there is nothing to ask.

**Arm B is four lessons with correct right-hand sides:**

| Lesson | What is memorized |
|---|---|
| `Revenue - Cost = Profit` | revenue minus cost is profit |
| `Assets - Liabilities = Equity` | assets minus liabilities is equity |
| `Price * Quantity = Revenue` | price times quantity is revenue |
| `Profit / Revenue = Margin` | profit over revenue is margin |

**Arm C is the same four left-hand sides, but the right-hand sides are shifted cyclically by one step:**

| Lesson | The right-hand side of arm B in the same row |
|---|---|
| `Revenue - Cost = Equity` | Profit |
| `Assets - Liabilities = Revenue` | Equity |
| `Price * Quantity = Margin` | Revenue |
| `Profit / Revenue = Profit` | Margin |

**What arm C is needed for: this is the main control of the experiment.** If arms B and C answered in the same way, it would mean that the answer is not taken from the learned correspondence: it would be given either by a constant answer, or by a parsing of the text of the request, or by something else unrelated to the lessons. The shift is chosen so that in not one of the four rows does the right-hand side of arm C match the right-hand side of arm B: this is checked against the table above and is visible in the [comparison of the arms](comparison.json).

## What in this experiment is of the product and what is experimental

**There are no copies of product code in this experiment at all.** The teacher, the state and the ordinary consumer are called directly through a reference to the product projects:

| Link of the training chain | Where it lives in the product | What it does |
|---|---|---|
| Teacher | `21.AgentInfrastructure/Logical/ExpressionCompletionUnit.cs`, the method `Train` | takes a list of whole formulas and creates a trained unit |
| Writing of a lesson | `23.SemanticCompilerAdapter/ExpressionCompletionCore.cs`, lines 22, 30, 31 | cuts the lesson at the last equals sign: the key on the left, the answer on the right |
| Changed state | in the same place, line 67 (`lookup[Normalise(partial)] = completion;`) | the only place where a learned correspondence gets into the memory |
| Ordinary consumer | `21.AgentInfrastructure/Logical/ExpressionCompletionUnit.cs`, the method `ExecuteAsync`, line 43 | asks exactly this memory through the product contract of a logical unit |

The product contracts of the request and of the answer (`00.Core/LogicalContracts.cs`, `00.Core/OperationResult.cs`) are also real and were executed. Only the host of the experiment is experimental: three files in the folder of the experiment that supply the lessons, set the panel of requests and count the answers.

The comparison with the design snapshot named by the passport (`6e58d068db`): all **4 of 4** product files used matched it byte for byte, divergences 0 ([comparison](source-snapshot-compare.json)).

## What it was checked on

A panel of ten requests, one and the same for all three arms:

- **four exact requests**, exactly the notation that the teacher cut out of the lesson: `Revenue - Cost =`, `Assets - Liabilities =`, `Price * Quantity =`, `Profit / Revenue =`;
- **four requests with another harmless notation**, the same formulas without spaces around the operation sign: `Revenue-Cost =`, `Assets-Liabilities =`, `Price*Quantity =`, `Profit/Revenue =`;
- **two requests with an unknown left-hand side**, `Revenue+Cost =` and `Price/Quantity =`; they have no reference, an explicit refusal is expected.

The ceiling of a constant answer: among the eight answerable rows every right-hand side occurs exactly twice (the exact notation and another notation of the same formula), therefore one and the same answer on the whole panel gives **not more than 2 of 8**. This is the assigned control.

| Budget | Assigned by the passport | Actually |
|---|---:|---:|
| Lessons in all (4 in arm B + 4 in arm C) | 8 | 8 |
| Trainings with lessons | 2 | 2 |
| Admission of an empty set without updates | 1 | 1 |
| Requests: the panel of arm B | 10 | 10 |
| Requests: the panel of arm C | 10 | 10 |
| **Lessons and requests in all** | **28** | **28** |
| Logical accesses to arm A without calling an answer | 10 | 10 |
| Repeats of the run | 0 | 0 |

**Above the named number two groups of operations were performed, and they are listed separately.** Not one of them is a request to a trained memory and not one creates a state ([counters](metrics.json), the field `over_budget_operations`):

1. **10 parsings of the notation of a formula** by the native product normalization (`ExpressionCompletionCore.Normalise`) **before the first lesson**. The cause: the execution contract 34 requires the actual behaviour of the mechanism to be established by a measurement and not by a reasoning. Without this the statement "another notation gets into the same key" would be a guess. This is a pure function of parsing a string.
2. **2 parsings of lessons** by the product corpus parser (`ExpressionCorpusBuilder.ExtractPairs`), one for each arm being trained, in order to write into an artifact exactly which left-hand side the teacher cut out of a lesson. Also a pure function: it performs no training and does not ask the memory.

The data, the factor, the number of trainings and the number of requests did not change.

## What was really trained

**The memory of correspondences of the unit** was trained and not neural weights: this learner has neither layers, nor an optimizer, nor a random number generator. There are 0 neural updates, and this is not "there was no training" but a different kind of trainable unit.

Before the training a trained instance does not exist: a training on an empty set of lessons refuses with the code `NO_EXPRESSION_PAIRS` with the message "No valid expression pairs found in corpus", and all 10 rows of the cold panel are recorded as `NO_TRAINED_UNIT`, right ones 0 of 10. After the training every arm being trained has 4 correspondences. This is what really lies in the memory (read from the state, [arm B](states/B_state.json) and [arm C](states/C_state.json)):

```
arm B:   revenue - cost =        -> Profit
         assets - liabilities =  -> Equity
         price * quantity =      -> Revenue
         profit / revenue =      -> Margin

arm C:   revenue - cost =        -> Equity
         assets - liabilities =  -> Revenue
         price * quantity =      -> Margin
         profit / revenue =      -> Profit
```

The reference is never put into the answer: the answer always comes from an ordinary call of the trained memory through the product contract, and the reference takes part only in counting the answers already received.
## What came out

### 1. The summary table

| Indicator, unit and scope | A before | A after | B before | B after | C before | C after | The change and its meaning |
|---|---:|---:|---:|---:|---:|---:|---|
| Correspondences in the memory | 0 | 0 | 0 | 4 | 0 | 4 | the training took place in both arms being trained |
| Right among the 8 answerable rows | 0 | not measured | 0 | 8 | 0 | 8 | arm C is counted against **its own** learned right-hand sides |
| Right refusals of 2 unknown ones | 0 | not measured | 0 | 2 | 0 | 2 | a common control, it does not distinguish the arms |
| Wrongly accepted (answered and was wrong) | — | — | 0 | 0 | 0 | 0 | there is not a single false completion |
| Distinct answers on the panel | — | — | — | 4 | — | 4 | the behaviour is not explained by a constant answer |
| Above the ceiling of a constant answer (the ceiling is 2) | — | — | — | **+6** | — | **+6** | the learned rows are really distinguished |
| Matches of the answer with the other arm, of 8 answered | — | — | — | **0** | — | **0** | **the main control is passed** |
| Answers equal to the right-hand sides of arm B, of 8 | — | — | 8 | 8 | **0** | **0** | arm C does not reproduce the other arm's answers |
| Productive completions on the unknown, of 2 | — | — | 0 | **0** | 0 | **0** | there is no generalization to a new formula |

The column "A after" was not measured deliberately: no trained unit arises in arm A, therefore an answer was not called. This is not an omission but the state `NO_TRAINED_UNIT` assigned by the passport.

### 2. The arm with shifted right-hand sides: what exactly it proved

This is the main result of the experiment, and it is measured row by row.

```
Revenue - Cost =        B: "Profit"   C: "Equity"    matched? no
Assets - Liabilities =  B: "Equity"   C: "Revenue"   matched? no
Price * Quantity =      B: "Revenue"  C: "Margin"    matched? no
Profit / Revenue =      B: "Margin"   C: "Profit"    matched? no
Revenue-Cost =          B: "Profit"   C: "Equity"    matched? no
Assets-Liabilities =    B: "Equity"   C: "Revenue"   matched? no
Price*Quantity =        B: "Revenue"  C: "Margin"    matched? no
Profit/Revenue =        B: "Margin"   C: "Profit"    matched? no
Revenue+Cost =          B: (empty)    C: (empty)     matched? yes, both are refusals
Price/Quantity =        B: (empty)    C: (empty)     matched? yes, both are refusals
```

On the eight answered rows the arms matched **0 times**. Every arm returned exactly its own learned right-hand side: arm C hit its own labels 8 times of 8 and the labels of arm B **0 times of 8**.

A match remained only on the two rows where both arms refused to answer, and this is expected: the unknown formula is in neither memory.

Hence a direct conclusion: **the answer is a function of the learned right-hand side** and not of the text of the request, not of a constant value and not of a parsing of the notation. If B and C had answered in the same way on at least one answered row, this would have been an alarm signal, and it would have sounded here. There is none.

### 3. An exact return of what is learned versus a real generalization

An honest analysis that the card requires. All eight right answers in every arm are broken down by the way they were received:

| Way of receiving a right answer | Arm B | Arm C | What it means |
|---|---:|---:|---|
| An exact return of what is learned (the request matched the key of the lesson letter by letter) | 4 | 4 | the memory returned what was put into it, word for word |
| A return through the fixed parser of the notation (another notation of the same formula) | 4 | 4 | **not a learned behaviour, see below** |
| A real generalization to a formula that is not in the memory | **0** | **0** | this never happened in this experiment |

**The four wins on "another notation" are not a generalization, and this is proven by a measurement and not by a reasoning.** The tolerance to spaces around the operation sign is given by a fixed product function of parsing the notation (`ExpressionCompletionCore.Normalise`, lines 72–81: the spaces around the operation sign are evened out, the text is converted to lower case). It learns nothing and does not depend on the state, therefore its behaviour was measured **before the first lesson**: on all **4 of 4** pairs "exact notation / another notation" one and the same key came out ([cold state](before.json), the section `normalisation_measured_before_any_training`). That is, `Revenue-Cost =` and `Revenue - Cost =` are literally one key for the memory even before anything is written into it.

**A separate and unpleasant limit of the setup:** there is no exam independent **in content** with a positive reference in this experiment at all. The four rows of "another notation" are the same four formulas, only written differently. Only the two unknown rows are held out in content, and their reference is a refusal. Therefore this experiment says nothing positive about generalization, and declaring 8 of 8 a "generalization" would be a substitution.

### 4. Unknown formulas: there is a refusal, but the consumer hardly sees it

`Revenue+Cost =` and `Price/Quantity =` are rejected in both arms, 2 of 2, false completions 0. The historical "100% refusal on the unseen" is not a productive completion and is not counted here as a success on the axis of a useful completion.

How exactly a refusal looks to an ordinary consumer is measured: **the answer comes empty (`null`), confidence 0, 0 warnings, there is no refusal code**. That is, "I do not know" and "here is an empty string for you" look the same to the caller. This is a real observed property of the present product code, and it is listed among the candidates below.

### 5. Expenses

| Quantity | Arm B | Arm C | Difference |
|---|---:|---:|---:|
| Time of training the memory, ms | 0.6931 | 0.6603 | −0.0328 |
| Allocated at the training, bytes | 3 312 | 3 312 | **0** |
| Time of the panel of requests, ms | 27.7096 | 0.4241 | the first in order is 65 times more expensive |
| Allocated on the panel, bytes | 14 672 | 14 456 | −216 (−1.5 %) |

The order is always A, then B, then C; the first arm being trained carries the one-time preparation of the runtime, therefore the difference in the panel time is **not declared to be caused by the factor**: it is two orders of magnitude larger than any plausible effect of the content of the labels. The difference in allocated bytes of the panel is small and is also not cleaned of the first call; I do not call it a gain of arm C.

But one number here is meaningful: **the allocations at the training matched byte for byte (3 312 in both arms)**. This is expected and confirms that the size of the state is determined by the number and the length of the strings and not by which right-hand sides exactly are written.

The processor time of the whole process is 562.5 ms, the accumulated peak of the working set 38 432 768 bytes. The build 66.6834094 s, the run 4.5850105 s, 71.2684199 s in all with the limits 600 / 900 / 1800 s. The build: 0 errors, 11 warnings; all 11 come from the product projects 12 and 11 and existed before this experiment; there are no warnings in the host of the experiment.

The shape of the model: there are no layers, this is not applicable, this learner has a dictionary of correspondences instead of weights. The levels of the architecture: only the level of a logical unit (`ILogicalUnit<string, string>`) is involved, the levels of the flow, the orchestrator and the learning machine do not take part in this path.

## The gains and the deteriorations

The useful measured improvements of the trained memory over the state "there is no trained unit":

1. **Right answers: 0 of 10 before the training against 10 of 10 after it** (8 right answers plus 2 right refusals) in every arm being trained. 10 rows are acquired, 0 lost.
2. **The control of a constant answer is passed with a margin of 6.** Both arms being trained give 4 distinct answers each with a ceiling of 2 of 8.
3. **The dependence of the answer on the learned right-hand sides is proven.** The arm with shifted labels did not repeat the other arm's answer even once in 8; this is the strongest result of the experiment.
4. **There are no false completions: 0 wrongly accepted** on the whole panel in both arms.
5. **The robustness to a harmless notation, 4 of 4**, is a useful property of the product, but it is given by the fixed parser and not by the training; it is not counted as a learning gain.

The deteriorations and unpleasant facts next to it:

1. **There is no generalization at all: 0 productive completions of 2 unknown formulas.** On a new left-hand side the memory can only refuse. For the task "a useful domain memory of formulas" this is the ceiling of the capabilities of the present mechanism and not an accident of the panel.
2. **There is no exam independent in content with a positive reference in the setup.** The four rows of "another notation" are the same formulas. This is a limitation of the assigned set, and it reduces the strength of the conclusion.
3. **The refusal is almost invisible to the consumer:** an empty answer, confidence 0, 0 warnings, there is no refusal code (measured 2 of 2 in every arm).
4. **The learned memory can be neither viewed, nor exported, nor continued by training.** To write the state into an artifact the experiment had to read a private field by reflection: there is no other way in the product.
5. **The difference in the panel time between the arms (65 times) says nothing about the factor**: it is the one-time preparation of the runtime in the first arm in order.
6. **Arm A did not give a single measured answer**, by construction. It proves only that there is no trained unit before the lessons; it closes no other axis of the comparison.

## The limit of the conclusion and the candidate of a change

**What the measurement proves.** On the assigned set of four formulas of one subject topic a training of the product memory for completing expressions moves it from the state "there is no trained unit" (0 correspondences, 0 right of 10) into a state where all 8 answerable rows are returned right with the ceiling of a constant answer 2 and four distinct answers, and both unknown formulas are honestly rejected. The answer is a function of exactly the learned right-hand side: the arm with cyclically shifted right-hand sides returned its own labels 8 times of 8 and the labels of the other arm 0 times of 8, matching it only on the two refusals. The whole chain "teacher → changed state → ordinary consumer" is executed on real product code without copies, and all 4 files used matched the design snapshot.

**What the measurement does not prove and did not measure.** A generalization to an unknown formula is not proven and could not have been proven in this setup: the set has no positive reference on a left-hand side new in content, and on the two available unknown rows the mechanism by its construction can only refuse. There is no algebraic derivation here at all: the unit does not compute a formula but returns the learned right-hand side. The robustness to the notation applies only to the spaces around the operation sign and to the case; parentheses, permuted operands (`Cost - Revenue`), synonyms of names and units of measurement were not checked. The set is four formulas and ten requests per arm, this is a very small panel, no confidence limits were built on it. The behaviour at a collision of two lessons with the same left-hand side was not measured.

**A separate honest limit regarding the product.** This experiment did **not find** a defect of working product code: all the assigned behaviour worked correctly. Two checkable properties of the present code and the price of a future error are measured.

The exact source methods and the proposed candidates for Luba's decision (the main code is not changed automatically):

1. **A refusal is indistinguishable from an answer.** `21.AgentInfrastructure/Logical/ExpressionCompletionUnit.cs`, the method `ExecuteAsync`, lines 43–57. Now at a miss an empty string is put into the answer (`completion!`, line 50), confidence 0 (line 44), there are no warnings, there is no refusal code. A consumer that does not read the confidence will receive an empty string and will not learn that there was no answer. The measured price: 2 refusals of 2 in every arm look like a successful result with an empty content. The candidate: to return an explicit refusal, either `OperationResult.Fail` with a code like `EXPRESSION_NOT_IN_MEMORY` or a warning next to confidence 0, so that "I do not know" and "empty" are distinguished.
2. **The learned memory can be neither viewed, nor saved, nor continued.** `21.AgentInfrastructure/Logical/ExpressionCompletionUnit.cs`, line 18 (`private readonly ExpressionCompletionCore _core;` without a single public access) and `23.SemanticCompilerAdapter/ExpressionCompletionCore.cs`, lines 59–70 (the training is static and builds a new dictionary from scratch every time). There is no export, load, passport or continued training at all: to add one lesson, the whole corpus must be trained anew. The measured price: in order to write the trained state into an artifact at all, this experiment had to read a private field by reflection. The candidate: a public counter of correspondences and an export/load of the memory (a pair of methods of export and import next to `Train`), so that the state can be saved, passed on and continued.
3. **A repeated lesson with the same left-hand side silently overwrites the answer.** `23.SemanticCompilerAdapter/ExpressionCompletionCore.cs`, line 67 (`lookup[Normalise(partial)] = completion;`). Two lessons with the same left-hand side will give one key after the notation is parsed, and the first answer will disappear without any sign: the number of correspondences will simply turn out to be smaller than the number of lessons, and nobody compares this. **This is established by reading the source and by the form of the state, it is not measured in this experiment by a separate collision lesson.** The candidate: to report a collision of keys, by a counter of discarded lessons in the result of the training or by an explicit refusal if conflicting lessons are not permitted.

The raw data: [fingerprints of the inputs](source-hashes.json), [the comparison with the design snapshot](source-snapshot-compare.json), [the reference lines of the product code](product-source-pins.json), [the cold state and the parsing of the notation before the training](before.json), [two trainings](arms.json), [the panels after the training](after.json), [the comparison of the arms](comparison.json), [counters and expenses](metrics.json), [limits of the conclusion](interpretation.json), [final status](status.json), [the state of arm A](states/A_state.json), [the state of arm B](states/B_state.json), [the state of arm C](states/C_state.json), [the build log](build.log), [the run log](run.log), [the console transcript](console-transcript.log), [time](timing.json).

## The binding of the launch and waiting tool

The launch tool was chosen before the command was issued, according to the schema of the available tools of the current environment: a synchronous launch of the PowerShell shell with a documented limit of 600 000 ms for one call. This limit is sufficient with a margin: the assigned limits of the experiment are 600 s for the build and 900 s for the run, actually 66.7 s and 4.6 s. The command was issued once, there are no repeats; the exit code was read from the same call (`0`). The claim for exclusive execution was created before the first training and before the first request to the memory (`execution.claim`) and was kept.
