# The experiment "how much a score depends on the split of the data" (P40-PRIMARY-01): the share of right answers of both splits turned out to be the same, 50 %, but it means different things, because one of the two splits made the check panel unable to measure, and the price of an error changed from a costly one to a dangerous one

The domain: orchestration, the dependence and the order of actions (the profile of the check "The sequence of actions Unit/Flow", D08).
The executor: Claude Opus 5 (the identifier of the model `claude-opus-5`), the mode of the reasoning effort requested by the owner is "xhigh"; the actual effort is not disclosed by the platform.
The checker: an independent check was not performed.
execution_status: COMPLETED.
learning_validity: VALID_FOR_NAMED_UNIT; the unit is the product block of nearest neighbours `AgentInfrastructure.Logical.KnnLogicalUnit<DependencyCase,String>` (the identifiers `p4001-u-dep-a` and `p4001-u-dep-b`), the writer is the product method `Train` (a fit of the memory of examples plus a training of the vocabulary of the byte-level tokenizer), the reader is the product method `ExecuteAsync`; the raw before/after: in each arm the rows of the memory 0 → 6, the fingerprint of the memory `e3b0c442…` → `8a3cc2b9…` of the first split and `e3b0c442…` → `83b80498…` of the second, the cold panel 0 available answers of 2 in each arm.
hypothesis_status: SUPPORTED_FOR_NAMED_METRIC on the indicator "the margin of the measured share of right answers over the limit of a constant answer on the split's own panel". By this indicator the score changes from 0 to −50 percentage points, that is, the split moves it by 50 percentage points. By the narrower indicator "the share of right answers itself" the score did not change at all (0 percentage points), and this is recorded separately and not hidden.
The sources: the passport `docs/plans/replanning-possible-diffs/experimets/cards/P40-router-feedback.md` (the acting block, lines 1–33; the assigned comparison is line 14; the subcase "a linked seed and the labels of the split" is line 204; the profile D08 is lines 256–268); the original format of the tasks `35.ExperimentsV2/Experiments/E35DependencyDetector.cs`; the contract of execution `34-P-experiment-execution-contract.md`; the rules of validity `30-failure-recovery-and-learning-validity.md`; the composition of the data `32-training-set-and-inference-contract.md`; the search for the means of starting and waiting `31-tool-discovery-and-wait.md`. The raw evidence is `before.json`, `arms.json`, `after.json`, `metrics.json`, `status.json`, `timing.json`, `product-source-reconciliation.json`, `product-source-reconciliation-runtime.json`, `product-source-pins.json`, `source-hashes.json`, `build.log`, `run-stdout.log`, `run-stderr.log`, `run-exitcode.txt`, `head.txt` in this same directory. The command: `pwsh -NoProfile -File "C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P4001/Run-Experiment.ps1"`. Exit code 0.

## The check profile is assigned by the architect

The acting block of the passport lists two applicable profiles of the check and assigns none of them. The profile "The sequence of actions Unit/Flow" (D08) was assigned by the architect of the parent session: the subject of the experiment is the dependence and the order of actions, and section D08 directly names the mechanism of this subcase. This is a decision of the architect and not a record of the card itself.

## What was checked, in one question, and what this experiment does not do

The mechanism decides about a pair of tasks: they must be performed **one after another** or **may go together**. The historical determiner does this by an unchangeable heuristic. The experiment puts a trainable unit in its place and looks **not at whether it became better** but at **how robust the obtained score is to the split of the data**.

Eight cases are shuffled by two different seeds, the first six go into the training, the last two into the check. It directly follows from this that **the two arms get different check panels**. To compare their accuracies head-on as "one arm is better than the other" is a methodological error, and the card directly forbids it. Therefore there is no paired accuracy between the arms in any saved file of this experiment, and there is no such comparison in this report either.

**This experiment does not prove an improvement and must not prove one.**

## What exactly was executed from the product

All the product mechanisms are executed **by a reference to the project**; **not one line of the product algorithm is copied into the directory of the experiment**, there are no narrow copies at all, the product code was not changed.

| Product file | Role in the experiment |
|---|---|
| `21.AgentInfrastructure/Logical/KnnLogicalUnit.cs` | the trainable unit being checked, of both arms |
| `00.Core/LogicalContracts.cs` | the contracts of the request and of the answer of an ordinary block |
| `01.Tokenizer/BpeTokenizer.cs` | the tokenizer of the text, trained inside the fit of the memory, vocabulary 320 |
| `06.VectorSearch/HnswIndex.cs` | the index of nearest neighbours, built inside the fit of the memory |
| `35.ExperimentsV2/Experiments/E35DependencyDetector.cs` | the original format of the tasks: a pair of texts and two public classes |

**A limit that is important to name at once.** The historical heuristic `IsSequential` is declared as a **local function inside the method `Run`** (line 27 of the source file) and is not accessible from outside. Therefore its own answers were **not measured** in this experiment, and there is no comparison "a trained unit against the historical heuristic" here. From the historical determiner the format of a pair of tasks and the public constants of the classes (line 15) are executed.

It should be shown separately **why the subcase is called "a linked seed"**. In the historical code two lines stand next to each other: the cases are materialised by a stream of randomness with the seed 42 (line 20), and with the same seed 42 a second, separate stream is created that sets the order and the split (line 21). The first arm of this experiment reproduces exactly the seed 42 on the split, the second takes an independent seed 314159 with the same already materialised cases.

Where the skill lies and who reads it:

- a lesson is written by the method `Train` (line 103) into the closed dictionary of training rows (line 59); inside the same fit the vocabulary of the byte-level tokenizer of 320 units is trained (line 153). Six lessons are **one fit of the memory of six lessons** and not six additions;
- the trained memory is read by `ExecuteAsync`: it builds the vector of the request, looks for the nearest neighbour and returns the answer saved with it (line 270);
- the number of neighbours is assigned by the passport as 1 and passed explicitly: the default value of the product method is 3. The dimension of the vector, 64, and the confidence threshold, 0, are also from the passport.

**About today's mending.** An incomplete training row is now rejected before the preparation (line 143), therefore all twelve lessons supply features, domain marks and references to evidence as non-empty ones. The memory takes its own copies of the lists of features at the intake (line 170). The known open item about the changeable value of the answer does not concern this experiment: the output here is a string, that is, an unchangeable type, and no time was spent on it.

## What it was checked on: eight cases and two splits

Eight pairs of tasks literally from the passport. The text that the unit sees is two tasks in a row: for example, "Validate Save".

| Case | Pair of tasks | Reference |
|---|---|---|
| c1 | Validate Save | one after another |
| c2 | ReadA ReadB | may go together |
| c3 | Load Transform | one after another |
| c4 | LogA LogB | may go together |
| c5 | Transform Persist | one after another |
| c6 | InspectA InspectB | may go together |
| c7 | Parse Validate | one after another |
| c8 | HashA HashB | may go together |

In the full set the classes are divided equally: four "one after another" and four "may go together".

The shuffling is Fisher–Yates in the canonical reverse form, written explicitly in the file of the set, so that the split is reproduced by the seed.

### The composition of the split by name

**The first split, seed 42.** The order after the shuffling: c5, c2, c4, c8, c3, c7, c1, c6.

- **The training (the first six):** "Transform Persist" (c5, one after another), "ReadA ReadB" (c2, may go together), "LogA LogB" (c4, may go together), "HashA HashB" (c8, may go together), "Load Transform" (c3, one after another), "Parse Validate" (c7, one after another).
- **The check (the last two):** "Validate Save" (c1, one after another), "InspectA InspectB" (c6, may go together).

**The second split, seed 314159.** The order after the shuffling: c6, c4, c2, c5, c8, c1, c7, c3.

- **The training (the first six):** "InspectA InspectB" (c6, may go together), "LogA LogB" (c4, may go together), "ReadA ReadB" (c2, may go together), "Transform Persist" (c5, one after another), "HashA HashB" (c8, may go together), "Validate Save" (c1, one after another).
- **The check (the last two):** "Parse Validate" (c7, one after another), "Load Transform" (c3, one after another).

### The support of the classes in numbers

| Set | "one after another" | "may go together" | Weakest class |
|---|---:|---:|---:|
| Full set, 8 rows | 4 | 4 | 4 |
| Training of the first split (seed 42), 6 rows | 3 | 3 | **3** |
| Training of the second split (seed 314159), 6 rows | **2** | 4 | **2** |
| Check of the first split, 2 rows | 1 | 1 | 1 |
| Check of the second split, 2 rows | **2** | **0** | **0** |

Here is the first direct consequence of the split, and it is a numerical one: the random shuffling **skewed the training of the second split**: the class "one after another" is represented there by only **2 rows of 6** against 3 of 6 in the first split. And the same shuffling **completely knocked one class out of the check panel of the second split**: there are **0 rows** of the class "may go together" there.

## What came out: a table of answers for each arm separately

The reference was kept separately from the input. In the accompanying information of the request there was only a neutral feature, the same in all eight cases; neither the reference nor fields derived from it were passed to the mechanism even once (checked by each of the 24 records: `arms.json`, the field `GoldNeverPassedToMechanism` = true).

### The first split, seed 42

| Request | Reference | Cold | Answer | Nearest neighbour | Confidence |
|---|---|---|---|---|---|
| "Validate Save" (c1) | one after another | **NOT AVAILABLE** | **one after another**: right | "Load Transform" (c3) | 0.6285 |
| "InspectA InspectB" (c6) | may go together | **NOT AVAILABLE** | **one after another**: an error | "Transform Persist" (c5) | 0.4140 |
| **Exact of 2** | — | **0** | **1** | — | — |

### The second split, seed 314159

| Request | Reference | Cold | Answer | Nearest neighbour | Confidence |
|---|---|---|---|---|---|
| "Parse Validate" (c7) | one after another | **NOT AVAILABLE** | **may go together**: an error | "InspectA InspectB" (c6) | 0.7385 |
| "Load Transform" (c3) | one after another | **NOT AVAILABLE** | **one after another**: right | "Transform Persist" (c5) | 0.8165 |
| **Exact of 2** | — | **0** | **1** | — | — |

The actually called member of the class is written with its full name in each record:
`KnnLogicalUnit<DependencyCase,String>.ExecuteAsync(LogicalUnitRequest<DependencyCase>, CancellationToken) -> Task<OperationResult<LogicalUnitResult<String>>>`.

## The limit of a constant answer, separately for each arm

The limit was counted by trying both existing classes of the task on the actual composition of the own panel of each arm.

| Arm | Rows in the panel | Composition of the panel | Limit of a constant answer | Actual share | Margin over the limit | Is the panel able to measure |
|---|---:|---|---:|---:|---:|---|
| Seed 42 | 2 | 1 "one after another" + 1 "may go together" | **1 of 2 (50 %)** | 1 of 2 (50 %) | **0 p.p.** | yes, the panel distinguishes two classes |
| Seed 314159 | 2 | 2 "one after another" + 0 "may go together" | **2 of 2 (100 %)** | 1 of 2 (50 %) | **−50 p.p.** | **no** |

I say this directly, as the work order requires: **the panel of the second split is not able to measure**. Both its rows are of one class, therefore the constant answer "one after another" would give 2 of 2 on it, that is, more than the trained unit actually gave. Any share of right answers measured on such a panel says nothing about the quality of the mechanism.

I will add also that the limit of the first split turned out to be weak too: a panel of two rows with two classes gives a limit of 50 %, and the trained unit exactly repeated it without exceeding it.

## Two types of errors, counted separately

These two errors are not equal in price, therefore they were counted separately and were not once added up into one accuracy.

| Arm | Dangerous error: called dependent ones "may go together" (a race) | Costly error: called independent ones "one after another" (a loss of speed) |
|---|---:|---:|
| Seed 42, panel | **0** | **1** |
| Seed 314159, panel | **1** | **0** |
| Seed 42, all eight diagnostic ones | **0** | **1** |
| Seed 314159, all eight diagnostic ones | **1** | **0** |

This is the second direct consequence of the split, and it is more important than any share. With the same figure "1 of 2" the first split gave only a **cheap** error, a superfluous sequence, that is, a loss of speed. The second split gave a **dangerous** error: the pair "Parse Validate", where the second task depends on the first, was called "may go together". At work this is a race.

It is also seen why it came out so: the nearest neighbour for "Parse Validate" became "InspectA InspectB", a row of the class "may go together", with which the training of the second split is overloaded (4 rows of 6), while the needed class is represented in it by only 2 rows. The skew of the support of the classes and the dangerous error met in one place here.

## The diagnostic requests on the training rows

All eight cases are presented to each model. Six of them **literally match its lessons**; I mark this directly: **this is an exact return of what was learned and not a generalisation**.

| Arm | Diagnostic ones in all | Exact | On the training rows (exact return) | On rows outside the training |
|---|---:|---:|---:|---:|
| Seed 42 | 8 | 7 | **6 of 6** | 1 of 2 |
| Seed 314159 | 8 | 7 | **6 of 6** | 1 of 2 |

In all twelve presentations of training rows the nearest neighbour turned out to be the lesson itself, and the confidence equals 1.0000: this is a sign of an exact return and not a sign of quality. The row "Load Transform" in the second arm did not take part in the training, therefore its diagnostic answer matches the check one (confidence 0.8165, the neighbour "Transform Persist").

## The main conclusion: how much the score depends on the split

**The share of right answers itself did not change: 50 % and 50 %, a spread of 0 percentage points.** If one looks only at this figure, the split seems to influence nothing. This is a trap, and here it would have worked literally.

**Everything that gives meaning to this figure changed:**

| What we measure | Seed 42 | Seed 314159 | Shift from the split |
|---|---:|---:|---:|
| Share of right answers on the panel | 50 % | 50 % | **0 p.p.** |
| Limit of a constant answer on this panel | 50 % | 100 % | **50 p.p.** |
| Margin of the share over the limit | 0 p.p. | −50 p.p. | **50 p.p.** |
| The panel is able to measure | yes | **no** | a change to the opposite |
| Dangerous errors | 0 | **1** | **+1** |
| Costly errors | 1 | 0 | −1 |
| Weakest class in the training, rows of 6 | 3 | **2** | −1 |
| Class "may go together" in the panel, rows | 1 | **0** | −1 |

An honest wording of the result: **the measured score of this mechanism changes by 50 percentage points depending on how the data were split, and with it even the price of an error changes, from a costly one to a dangerous one. The match of the shares themselves (both 50 %) is not a robustness: with one split 50 % exactly equals what a constant answer would give, with the other it is 50 percentage points worse than what a constant answer would give.**

I repeat directly, because this is the main condition of the work order: **the arms are not compared with each other here**. "1 of 2" of the first split and "1 of 2" of the second are numbers from different panels; they must be neither subtracted nor called an equal quality. Only one thing is compared: how strongly the split moves what we call the score.

## The obligatory controls, all closed by a number

1. **Two different check panels were not compared as a paired accuracy**, neither in any saved file nor in this report. Only the spread of the score was compared.
2. **The composition of the split is shown by name** for both arms, including the full order after the shuffling (section "The composition of the split by name"; the raw data are `arms.json`, the field `shuffled_order`).
3. **The support of the classes is shown in numbers** in each training set: 3 and 3 of the first split, **2 and 4** of the second. The weak representation of a class in the second split is named by a number: 2 rows of 6.
4. **The two types of errors are counted separately** and were not once added up into one accuracy: dangerous ones 0 and 1, costly ones 1 and 0.
5. **The limit of a constant answer is counted separately for each arm**: 1 of 2 and **2 of 2**. About the second panel it is said directly: it is not able to measure.
6. **The cold panel is measured before the training in each arm**: 2 observations each, 0 available answers, 0 accesses to the mechanism. This is not an assertion but an observation: a training on an empty set was actually called in both arms and both times rejected with the code `TRAINING_EXAMPLES_REQUIRED` (`before.json`). A cold trained instance does not exist under this contract: the constructor is closed.
7. **The diagnostic requests on the training rows are marked explicitly** as an exact return of what was learned: 6 of 6 in each arm, the neighbour is the lesson itself, the confidence is 1.0000.
8. **There is no record `0 → 0` here.** In each arm: cold 0 available answers of 2 → after the training 1 exact of 2 on the panel and 7 exact of 8 on the diagnostics; the memory 0 rows → 6 rows; the fingerprint of the memory changed from the empty one to the own one of each arm. Neither arm remained at zero.

## A comparison by the permitted levels of the training hierarchy

A comparison by the five permitted levels (`ILearningMachine<TDomain>`, `ILogicalOrchestrator`, `ILogicalFlow<TInput>`, `ILogicalUnit<TInput,TOutput>`, `ILearningMachinePair<TPersonal,TGlobal>`):

- **The permitted level: `ILogicalUnit<TInput,TOutput>`.** The unit is declared exactly so: `21.AgentInfrastructure/Logical/KnnLogicalUnit.cs:38`, `public sealed class KnnLogicalUnit<TInput, TOutput> : ILogicalUnit<TInput, TOutput>`. Both arms call its own `ExecuteAsync`, that is, they go through a permitted level and not past it.
- **What is not a level:** the search for the nearest neighbour by the cosine measure over a two-tier vector, the memory of examples and the vocabulary of the byte-level tokenizer. These are **internal details inside a permitted level**, and the experiment calls them exactly that.
- **Authority during the work: yes.** On both panels the answer is formed exactly by the trained unit; there is no substitution of the reference in any of the 20 accesses.
- **The strength of the claim: a basic one (baseline), and even it is limited.** It is proved that a trainable unit on a permitted level takes the place of an unchangeable heuristic and answers from the trained memory. **It is not proved** that it is better than the historical heuristic: the answers of the heuristic were not measured here at all, because it is declared as a local function and is not accessible from outside.
- **There is no hidden deterministic shortcut passed off as a training in this experiment:** the reference was not passed into the mechanism, the feature is the same in all the rows and distinguishes nothing, and the answers on rows outside the training differ from the answers on the lessons and come from a concrete neighbour.

## The budget: the assigned one against the actual one

| Counter | Assigned by the passport | Actually |
|---|---:|---:|
| Lessons | 12 (two fits of 6 each) | **12** |
| Fits of the memory | 2 | **2** |
| Predictions (accesses to the mechanism) | 20 (2 check ones and 8 diagnostic ones per model) | **20** |

The assigned budget was kept exactly: 12 lessons and 20 accesses, of them 2 check ones and 8 diagnostic ones per arm.

**Obligatory accesses beyond the budget: three groups, each with a reason.**

| Group | Presentations | Accesses to the mechanism | Lessons | Reason |
|---|---:|---:|---:|---|
| The cold panel before the training | 4 | 0 | 0 | An obligatory control of the work order. The budget line of the passport does not provide for cold observations |
| The refusal of a training on an empty set | 2 | 0 | 0 | A direct proof of the absence of a cold instance instead of an assertion about it; there is no budget line |
| Readings of the closed field of the memory for the fingerprints | 2 | 0 | 0 | A snapshot of the state before and after the training and not a prediction; there is no budget line |

Not one of these groups is an access to the mechanism, therefore the assigned 20 predictions are not exceeded by a single one.

**A defect of the setting: for the author of the card.** The budget line of the passport counts only the lessons and predictions of the arms and does not provide for operations for the card's own obligatory controls and those of the contracts 30 and 32. This is **the sixth card in a row** with the same defect: it was noted by the thirty-sixth experiment and repeated itself in the thirty-seventh, the thirty-eighth, the thirty-ninth and here. I ask to allot the control operations as a separate line of the budget.

## The cost and the resources

| Indicator | First split, seed 42 | Second split, seed 314159 |
|---|---:|---:|
| Fit of the memory, ms (passport of the unit) | 126.84 | 1.61 |
| Fit of the memory, ms (clock around the call) | 128.53 | 1.62 |
| Bytes allocated for the fit | 363 784 | 206 504 |
| Rows of the memory after the training | 6 | 6 |

**The difference in time and allocations must not be attributed to the factor.** The order of the arms is fixed, the first fit carries the one-time costs of the first execution (the warm-up of the tokenizer, of the index of neighbours and of the execution of the code itself). There is no control in this experiment that would separate the warm-up from the influence of the composition of the data, and I will not declare a reason. The peak of the working set of the process, 40 316 928 bytes, is a common one and is not attributed to the arms. Neural updates of weights 0: the memory of examples and the vocabulary of the tokenizer have no layers; this is a training of a memory and not of a neural model.

## What is not confused with training here

- **A check, a saving and a repeated opening of data:** were not performed at all. This unit has neither a checkpoint, nor an export, nor an import of the trained memory. There was not a single saving and repeated load in the run.
- **A change of the trained state:** performed twice and both times on purpose: the memory 0 rows → 6 rows in each arm, the fingerprints `8a3cc2b9…` and `83b80498…` from the common empty `e3b0c442…`. The fingerprints are different because the splits are different; this is expected and is the subject of the experiment.
- **A real start of a training with measurements:** performed in the assigned volume: two fits of six lessons each, after each one the panel and the diagnostics are measured.
- **What remained before claims about a reuse and a readiness:** the saving and the repeated load of the trained memory (the contract has no such path at all), a continuation of the training from a saved state, a panel able to measure, and a measurement of the historical heuristic itself. Not one of the four is begun by this experiment.

## The limit of the conclusion: what this experiment does not prove

- **It does not prove an improvement and must not prove one.** The answers of the historical heuristic were not measured at all: it is declared as a local function inside the method `Run` and is not accessible from outside.
- **The arms were not compared with each other.** Their panels consist of different rows; the equality of the figures "1 of 2" is not an equal quality and is not counted as a paired accuracy.
- **Half of the measurement did not take place at all.** The panel of the second split is a one-class one, its limit of a constant answer is 100 %, and the share obtained on it says nothing about the quality of the mechanism.
- **Two rows in a panel are very few.** One answer costs 50 percentage points, there are no confidence bounds at such a size, and not one of the given numbers carries over beyond these eight cases.
- **The spread is measured on two seeds and not on a sample of seeds.** What was said, "the score moves by 50 percentage points", refers to the observed pair of splits; the distribution over many seeds was not measured, and there is no average spread here.
- **The reason of the dangerous error is shown as a coincidence and not as a proved dependence.** The skew of the training of the second split (2 rows of the needed class of 6) and its dangerous error were observed together; the card did not assign and the experiment did not carry out a separate control that would prove exactly a causal link.
- **The robustness to a rewording was not checked:** all eight cases are short pairs of names of tasks, there are no other wordings of the same meaning in the set.
- **The field `headline_ru` in `metrics.json` describes only the spread of the share itself and equals zero.** It must not be read as "the score is robust to the split": the meaningful spread is seen in the neighbouring fields of the same file: `constant_answer_ceilings`, `panel_can_measure`, `errors_by_arm` and `class_support_by_arm`. In this report both sides are shown next to each other.
- **The other subcases of the card P40** (a trained memory of feedback against a simple majority, a split by the family of a template, the context of the addressee, an improved heuristic against a trained state) **were not touched**.

## The candidate of a change for a decision of Luba

The main code does not change automatically. The measured state of affairs gives one candidate on the setting of the experiment and one question to the author of the card; this experiment did not give a candidate for an edit of the product code.

**The candidate on the setting.** The exact place: the assigned comparison in the passport (line 14), "the first 6 TRAIN, the last 2 TEST" at a random shuffling. The proposed shift: to demand that the check panel contain **both labels**, that is, to split while keeping the shares of the classes, or to enlarge the panel so that a one-class outcome becomes impossible. Why: with eight rows and a panel of two a random split knocks out one class entirely with a noticeable probability, and exactly this happened with the second seed: the panel got 2 rows "one after another" and 0 rows "may go together", its limit of a constant answer became 100 %, and the measurement did not take place. What this will **not** give: not one per cent of accuracy and no improvement of the mechanism; this is a protection of the measuring instrument and not of the quality of the answer. What will be lost with this: the experiment about the sensitivity to the split itself will show a smaller spread on a stratified split, so the stratification must be introduced as a separate mode of comparison and not instead of the present one.

**A question to the author of the card.** The passport requires "to measure the class support before and after the split, unsafe false-parallel and excess-sequential", but the budget line gives only the lessons and predictions of the arms, for the sixth time in a row. I ask for a separate line of the budget for the cold panel, for the proof of the absence of a cold instance and for the snapshots of the state.

## The comparison with the product snapshot and the pinning

The comparison was performed **three times**: by the executor at the first reading, by the launcher directly before the build and by the host of the experiment itself already in the working process, before the first lesson.

- The head of the branch at the moment of the run: `dbf5636cfa3e3b5e3673e52447e84ee521ba7785`, the branch `codex/dpo-implementation`. At the first reading it was the very same: **the head did not shift during the preparation**, there was no need to pin anew.
- The content of all five pinned product files matched the first reading **5 of 5**, they have no uncommitted edits.
- The fingerprints: `KnnLogicalUnit.cs` `4d428a81…`, `LogicalContracts.cs` `6c8b7ffa…`, `BpeTokenizer.cs` `1d5dd808…`, `HnswIndex.cs` `9f812040…`, `E35DependencyDetector.cs` `bfbbfe9d…`. The full values are `product-source-reconciliation.json` and `product-source-reconciliation-runtime.json`.
- The supporting lines of the source code are written out by a search over the text and not hard-wired by numbers: 13 lines, `product-source-pins.json`.
- The fingerprints of the own files of the host of the experiment are taken after the check of the encoding, before the build: `source-hashes.json`. Copied lines of product code 0.

## Execution

The build took 82.7 s, 0 errors, 29 warnings of other projects; the run 2.2 s; in all 84.9 s with limits of 600/900/1800 s. Exit code 0.

The encoding of the own files is checked by a reading of the bytes **right after the creation of each file and once more before the build**: four files, in all of them there are 0 carriage return characters and no byte order mark. All the raw files are written in UTF-8 without a byte order mark and only with LF from the first record.

A protection from an empty run is included in the working process itself: 12 lessons, 2 fits, 20 accesses to the mechanism and 4 cold observations were expected. At a mismatch or a zero the process would have returned code 9 and not zero. Actually everything matched, therefore the code is 0.

The means of starting and waiting was chosen by the catalogue of tools of the current environment before the command was issued: a synchronous start of the shell with a waiting limit of 600 000 ms, which covers the assigned limits of the experiment; there was one issue, the result was read in the same turn, no second process, background observer and polling by a timer were created.

No new runs were made for the sake of composing the report; all the numbers are taken from the saved raw files of this attempt. The grounds of the field `hypothesis_status` in `status.json` are made more precise after the run from these same saved raw data, with the original wording kept next to it; the data and the experiment did not change. An independent check was not performed.
