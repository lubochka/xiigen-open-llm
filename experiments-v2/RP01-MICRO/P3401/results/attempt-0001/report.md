# P34-PRIMARY-01: the label "bug or fix" by the real tree of the code instead of a search for a substring

The domain (the subject topic of the training): orchestration, the choice of a handler for an input; the content of the input being checked is the recognition of the structure of C# code.
The profile of the check: **D02 "C# structure and classification"**. The profile was assigned by the architect of the parent session and not by the card: the acting block of the passport does not name a D section, and the content of the experiment is to distinguish a real node of the code from the same text in quotes and in a comment.
The executor: Claude Opus 5 (`claude-opus-5`); the reasoning mode is not disclosed by the platform.
Checker: the check was not performed.
execution_status: **COMPLETED**. Both arms are executed, the exit code of the run is 0, the budget is spent exactly.
learning_validity: **INVALID_ZERO_TO_ZERO**. The unit is the trainable memory of the router `AgentAlgorithms.PredicateDatasetRouter` (the writer `Train`, the reader `Predict`). The raw "before": the cold panel `before.json` → true, true, true, true (2 of 4). The raw "after": `arms.json`, arm A → true, true, true, true (2 of 4), arm B → true, true, true, true (2 of 4). The memory really changed (0 rows → 4 rows in each arm, the fingerprints `81c6c939…` and `80649cd7…` are different), but in the independent examination neither arm acquired a distinction: the answer is identical on all four rows and equals the answer of an untrained router.
hypothesis_status: **OPEN**. An invalid training comparison always leaves the hypothesis open. The measured improvement of the producer of the label itself (1 of 4 → 4 of 4) is recorded as a mechanical result of the factor and not as a proof of a benefit for the training.
The sources: the passport `docs/plans/replanning-possible-diffs/experimets/cards/P34-router-labels.md` (the current block, lines 1–33; the profile D02, lines 232–246); the set `35-P-fixture-packs.md`, section E22-CODE, lines 35–47; the contract of execution `34-P-experiment-execution-contract.md`; the rules of reliability `30-failure-recovery-and-learning-validity.md` and `32-training-set-and-inference-contract.md`. The raw data are `before.json`, `arms.json`, `after.json`, `metrics.json`, `status.json`, `source-snapshot-compare.json`, `product-source-pins.json`, `source-hashes.json`, `timing.json`, `build.log`, `console-transcript.log` in this directory. The command: `pwsh -NoProfile -File "C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P3401/Run-Experiment.ps1"`.

## What was changed

One factor: how the fourth of the six bits of the labelling is set, the sign "this file is about a bug or about its fix".

The source code and the methods: `22.AgentAlgorithms/Context/PredicateDatasetRouter.cs` is the producer of the labels `AutoLabel` (line 51, the bit itself is lines 62–64), the writer of the memory `Train` (line 25), the reader of the memory `Predict` (line 31). The sample consumer `35.ExperimentsV2/Experiments/E22DatasetRouter.cs` was read but not executed in the run.

- **Arm A** is as in the product today: the bit is true if the substring `throw ` or the substring `catch (` occurred in the text, or the sign of a missing check for `null` fired.
- **Arm B**: exactly this bit is replaced: it is true if in the real Roslyn syntax tree there is a node `ThrowStatementSyntax` or a node `CatchClauseSyntax`. The text of a string literal and the text of a comment are not such nodes.

The other five bits, the extractor of features `SemanticCompiler.LogicExtractor` and the number of neighbours (one) are the same in the arms.

**Not one** line of the product algorithm is copied into the directory of the experiment. Arm B calls the same product `AutoLabel` and replaces one bit in the obtained vector with the result of its own function `P3401AstBugFixCriterion.Decide`. A comparison of three executed product files and one read file with the snapshot of the design `6e58d068db…`: 4 of 4 matched.

Where the lesson writes the skill and who reads it: `Train` clears the closed list of pairs "features → labels" and puts four rows there (line 27: therefore four rows are **one** fit and not four additions); `Predict` takes the nearest neighbour by the Jaccard measure and with one neighbour returns its labels.

## What it was checked on

The set E22-CODE. The training rows are taken literally from the common description of the set:

| row | text | reference of the sign |
|---|---|---|
| f1 | `class A { void M(){ throw new Exception(); } }` | true |
| f2 | `class B { void M(){ var s = "throw new Exception();"; } }` | false |
| f3 | `class C { void M(){ try { F(); } catch(Exception) {} } }` | true |
| f4 | `class D { /* catch (Exception) */ void M(){} }` | false |

The examination is materialised by the rule of the same section: the same four structural families, the classes Q1–Q4, the method `Check`, other line feeds, indents and comments; the reference is true, false, true, false. So that the examination does not play into the hands of either arm, the spelling of the significant lexemes is kept as in the training rows (in Q3 `catch(Exception)` without a space, in Q4 the comment `/* catch (Exception) */` literally), and the added neutral comments contain neither the word `throw`, nor the combination `catch (`, nor a dot. The full texts of all eight rows and their fingerprints are in `before.json`.

The initial state: the memory is empty, 0 rows (read from the closed field before the first lesson).

The assigned and the actual budget matched: **8 lessons** (two fits of the memory of four rows each) and **20 predictions** (4 cold + 4 of the examination of A + 4 of the examination of B + 4 control ones on the training rows of A + 4 control ones on the training rows of B). Operations beyond the budget: **zero**. Separately, being neither lessons nor predictions: 8 calls of the extractor of features, 16 calls of the product `AutoLabel` (8 per arm; arm B calls it and then replaces one bit), 8 calls of the experimental sign by the tree, 6 readings of the closed field of the memory.

## What came out

**The main thing.** The label became more exact, and this is measured. But the improvement **did not reach** the answer of the trained router.

Layer 1 is the producer of the label itself against an independent reference:

| Indicator, unit and scope | A before | A after | B before | B after | Change and meaning |
|---|---:|---:|---:|---:|---|
| Right "bug/fix" labels, training rows, of 4 | 1 | 1 | 4 | 4 | +3. The producer is not trained, "before" and "after" match by definition |
| Right "bug/fix" labels, examination, of 4 | 1 | 1 | 4 | 4 | +3. The substring rule is wrong on three of four families |

Layer 2 is the answer of the trained router against the same reference:

| Indicator, unit and scope | A before | A after | B before | B after | Change and meaning |
|---|---:|---:|---:|---:|---|
| Right answers in the examination, of 4 | 2 | 2 | 2 | 2 | 0. "Before" is the common cold panel of an untrained router |
| Different answers in the examination (of 4 rows) | 1 | 1 | 1 | 1 | 0. One and the same answer on all the rows: there is no distinction |
| Right answers on the control training rows, of 4 | not measured | 2 | not measured | 2 | A cold answer on the training rows is not provided for by the budget |
| Matches with the own label on the control rows, of 4 | not measured | 3 | not measured | 2 | There is not even an exact return of what was learned: see the analysis below |
| Rows in the memory | 0 | 4 | 0 | 4 | The training took place, the fingerprints of the memory are different |
| Neural updates | 0 | 0 | 0 | 0 | There is no neural model; layers of a model do not exist |

Each actual answer and the reference, row by row:

| Examination | Reference | Cold arm | Answer of A | Answer of B | Label of A | Label of B |
|---|---|---|---|---|---|---|
| Q1 (a real `throw`) | true | true | true | true | true: right | true: right |
| Q2 (`throw` inside quotes) | false | true | true | true | true: an error | false: right |
| Q3 (a real `catch`) | true | true | true | true | false: an error | true: right |
| Q4 (`catch` in a comment) | false | true | true | true | true: an error | false: right |
| **Right of 4** | — | **2** | **2** | **2** | **1** | **4** |

The control answers by the training rows (this is an exact return of what was learned and not a generalisation):

| Training row | Reference | Own label of A | Answer of A | Own label of B | Answer of B | Nearest neighbour |
|---|---|---|---|---|---|---|
| f1 | true | true | true | true | true | f1 |
| f2 | false | true | true | false | **true** | f1 (f1 and f2 are not distinguishable) |
| f3 | true | false | false | true | true | f3 |
| f4 | false | true | **false** | false | **true** | f3 (f3 and f4 are not distinguishable) |
| **Matched its own label** | — | — | **3 of 4** | — | **2 of 4** | — |

**The limit of a constant answer: 2 of 4.** The reference of the examination is two trues and two falses, therefore the answer "always true" or "always false" gives exactly 2. The cold arm gave 2, arm A gave 2, arm B gave 2. All three are exactly at the limit, that is, no arm showed a distinction. The producer of the label of B gave 4 of 4, that is, above the limit; the producer of the label of A gave 1 of 4, that is, below the limit.

**A match of the other five bits (parity): yes, complete.** 12 rows of the comparison are checked (4 labels of the training rows + 4 labels of the examination rows + 4 answers in the examination), 12 of 12 matched. There are no divergences in any of the five bits `Generic`, `CSharp`, `TypeScript`, `Orchestration`, `Tests`. The factor really changed exactly one bit.

**Why the improvement did not reach the answer.** The cause is measured and recorded in `metrics.json`, section `predicate_representation`:

| row | features | set |
|---|---|---|
| f1 | `[1]` | {1} |
| f2 | `[1]` | {1} |
| f3 | no features extracted | empty |
| f4 | no features extracted | empty |
| Q1 | `[13, 13, 1]` | {1, 13} |
| Q2 | `[13, 13, 1]` | {1, 13} |
| Q3 | `[13, 13]` | {13} |
| Q4 | `[13, 13]` | {13} |

The four training rows gave only **two** different sets of features, and two of the four are empty. The extractor falls back from the significant predicates of the tree to the word tokens of the second level when there are fewer than four predicates of the tree (`SemanticTokenizerPipeline.cs`, line 56), and these short rows have 2, 1, 3 and 0 of them. Sign number 1 (`FAIL`) in f1 and f2 is added by the **text** rule of the extractor itself: the substring `throw new` (`LogicExtractor.cs`, lines 74–75), that is, inside the extractor sits exactly the same defect "text instead of a tree" that we repaired in the label. In the examination rows sign number 13 (`VALIDATE_OP`) appeared only because the method is called `Check`: this is the name of the method and not the structure of the code.

As a result, with one neighbour all four examination rows got to one and the same neighbour f1 (the distances are 0.5 / 0.5 / 1.0 / 1.0, with a full equality of the distances the first row is taken), and both arms returned the label of f1: true. The correction of the label physically could not influence the answer: there was nothing to distinguish with.

**The cost.** The fit of the memory: A 0.2348 ms and 128 bytes; B 0.0073 ms and 128 bytes. The examination panel: A 15.3355 ms and 11 504 bytes; B 0.0781 ms and 11 296 bytes. The control panel: A 0.0428 ms, B 0.0268 ms. The order of the arms is fixed as A→B, therefore the difference in time must not be attributed to the factor: almost the whole gap on the examination panel is the price of the first just-in-time compilation in the first arm, no separate control was set up for this. The peak of the working set of the process is 38 502 400 bytes. The build took 28.6 s, 0 errors, 10 warnings (all in somebody else's product file, they have nothing to do with the experiment). The run took 3.9 s, exit code 0. The layers of a model do not exist: the trainable memory is a list of examples. The levels Unit/Flow are not applicable: the product class is neither a `ILogicalUnit` nor a `ILogicalFlow`.

## The gains and the deteriorations

**The gain, measured:** the quality of the training label "bug/fix" itself. The parse of the real tree gave 4 right of 4 both on the training and on the examination rows, the substring rule 1 of 4. The gain is +3 rows of 4 on both panels. Concretely the substring rule is wrong in three different ways, and each is seen in the raw data: on f2/Q2 it takes the text `throw new Exception();` inside quotes for code; on f4/Q4 it takes the word `catch (` inside a comment for code; on f3/Q3 it misses a real `catch`, because `catch(Exception)` is written in the source without a space and the rule looks for `catch (` with a space. The third case is not "text against a tree" but simply the fragility of a substring to a space, and it should be named separately.

**A gain in the cost:** not shown. The parse of the tree in arm B is additional work, but it is performed once per file at the preparation of a lesson, and its price in this experiment is not separated from the price of the first just-in-time compilation.

**The deteriorations.** No direct deteriorations are measured: the other five bits matched completely, the answers of the router in both arms are identical, the costs are comparable. But there is a measured payment for the right label in this setting: in arm B the control answer on the training rows matched its own label only in 2 cases of 4 against 3 of 4 in arm A. This is not a property of the criterion but a consequence of the fact that f1 and f2 (as well as f3 and f4) are one and the same point for the router: when the labels of indistinguishable points became different, the memory stopped returning even its own lesson. A right labelling with an unfit representation of the features makes a contradiction in the training set **visible** and does not create it.

**An expectation is not a result.** Separately: 0 neural updates is neither an improvement nor a deterioration, there is no neural model here at all.

## The limit of the conclusion and the candidate of a change

**What the experiment proved.** On the four training and four examination rows of the set E22-CODE the sign by the nodes of the tree `ThrowStatementSyntax`/`CatchClauseSyntax` matched the independent reference in all eight cases, and the current substring rule in two of eight. This is proved by a direct comparison with a reference that was set before the run and is not derived from the answer of either arm.

**What the experiment did not prove and did not measure.**

1. **It did not measure a generalisation at all.** The examination is the same four structural families under other names and with another layout, as is said in the description of the set. There are no new structures in the examination. The four right answers of the label of B are a right application of the rule to four familiar forms and not an answer to an unseen structure.
2. **The criterion covers only `throw` and `catch`.** It is not a detector of errors, it does not catch checks for `null`, return codes, the logging of errors, `OperationResult.Fail` and any other signs of "about a bug". The third condition of the product rule (the sign of a missing check for `null`) arm B did **not** touch and did not assess: on all eight rows it gave false, because there is not a single dot in them.
3. **An influence on the training is not proved.** In the independent examination the answer of the router in both arms is 2 of 4: exactly the limit of a constant answer and exactly the same as an untrained router answers. Therefore the training comparison is marked `INVALID_ZERO_TO_ZERO`, and the hypothesis remains `OPEN`. This experiment does not allow one to assert "AST labels improve routing"; it allows one to assert only "AST labels are more exact as labels".
4. **The other five bits** were compared only for a match between the arms and were not compared with any reference.
5. **The difference in time** between the arms must not be attributed to the factor: the order of the arms is fixed, no control for the first just-in-time compilation was set up.
6. **The cold behaviour on the training rows** is not measured: the budget is occupied by three panels of four predictions each.

**The candidate of a transfer into the main code: the decision is Luba's, nothing changes automatically.**

The exact place: `22.AgentAlgorithms/Context/PredicateDatasetRouter.cs`, the method `AutoLabel`, lines 62–64. Now:

```csharp
label[3] = lower.Contains("throw ", StringComparison.Ordinal) ||
           lower.Contains("catch (", StringComparison.Ordinal) ||
           NeedsNullCheck(source);
```

It is proposed to replace the first two conditions with a parse of the tree (and to leave the third as it is), approximately like this:

```csharp
var root = CSharpSyntaxTree.ParseText(source).GetRoot();
var nodes = root.DescendantNodes();
label[3] = nodes.Any(n => n is ThrowStatementSyntax || n is CatchClauseSyntax) ||
           NeedsNullCheck(source);
```

Project 22 already refers to `Microsoft.CodeAnalysis.CSharp` of version 4.12.0, no new dependencies are required. Rule 10 of the project directly permits Roslyn for the analysis of code.

Before the transfer the following is **not checked**: the price of parsing a tree on real files of the project (here the rows have 46–157 characters), the behaviour on files that are not C# and on syntactically broken files (`ParseText` does not throw an exception but will give a tree with errors: there was no separate control for this), all the callers of `AutoLabel`, the product tests, and the influence on already saved data sets labelled by the old rule.

**A separate defect of the setting: for the author of the card and not for the product.** The set E22-CODE in its present form cannot check the stated hypothesis at the level of the router, and this is established by a measurement and not by an assumption: the four training rows give only two different sets of features, two of them are empty, and the examination sets of features are determined by the name of the method `Check` and not by the structure of the code. For the hypothesis "AST labels improve routing" to become checkable at all, a set is needed that withstands the extractor of features: rows with a length from four predicates of the tree (otherwise the fallback to word tokens fires), with differing sets of features in different families and with method names that are the same in all the families. The corrected recipe is assigned by the author of the card; the executor did not change the set and did not make a selection.

No new launches were performed for the sake of writing this report.
