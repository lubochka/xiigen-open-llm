# The experiment "does a selected threshold reach the decision about a division" (P41-PRIMARY-01): the selected threshold reaches the decision only in the proposed arm B, the previous working count does not see it at all and answers the same before and after the selection, but the assigned panel distinguishes only two values of the grid of three: it distinguishes the selected 0.5 and the neighbouring 0.7 by nothing

The domain: orchestration, the order of actions and the parsing of the result of a flow (the profile of the check "The sequence of actions Unit/Flow", D08).
The executor: Claude Opus 5 (the identifier of the model `claude-opus-5`), the mode of the reasoning effort requested by the owner is "xhigh"; the actual effort is not disclosed by the platform.
The checker: an independent check was not performed.
execution_status: COMPLETED.
learning_validity: VALID_FOR_NAMED_UNIT; the unit is `P4101Experiment.BoundaryThresholdUnit`, one scalar of the threshold of a boundary. The writer is `Fit(IReadOnlyList<BoundaryDevRow>, IReadOnlyList<double>)`, the state is the file [states/threshold-fit.json](states/threshold-fit.json), the ordinary consumer is `Decide(BoundaryScore)` in a **fresh instance loaded from the disk**. The raw before/after: there is no trained state at all, 0 available answers of 4 with the code `NO_TRAINED_UNIT` ([before.json](before.json)) → the threshold 0.5, 4 right of 4 with a limit of a constant answer of 2 of 4 ([after.json](after.json)). This is not an outcome "0 → 0".
hypothesis_status: SUPPORTED_FOR_NAMED_METRIC on the indicator "how many pairs of values of the assigned grid the check panel distinguishes by the answer of arm B": it distinguishes **2 pairs of 3**. By the narrower indicator "does the panel distinguish the selected value 0.5 from the neighbouring 0.7" the answer is negative: the answers match row by row 4 of 4, and this is recorded next to it and not hidden.
The sources: the passport `docs/plans/replanning-possible-diffs/experimets/cards/P41-stop-and-split.md` (the acting block, lines 1–22; the assigned comparison is line 14; the budget is line 16; the profile D08 is lines 240–252); the source code and the consumer `35.ExperimentsV2/Experiments/E21PromptSplitter.cs`; the product splitter `29.SemanticCompiler/Planning/Decomposer.cs`; the contract of execution `34-P-experiment-execution-contract.md`; the rules of validity `30-failure-recovery-and-learning-validity.md`; the composition of the data `32-training-set-and-inference-contract.md`; the means of starting and waiting `31-tool-discovery-and-wait.md`. The raw evidence is [before.json](before.json), [arms.json](arms.json), [after.json](after.json), [metrics.json](metrics.json), [status.json](status.json), [states/threshold-fit.json](states/threshold-fit.json), [product-source-reconciliation.json](product-source-reconciliation.json), [product-source-reconciliation-runtime.json](product-source-reconciliation-runtime.json), [product-source-pins.json](product-source-pins.json), [source-hashes.json](source-hashes.json), [build.log](build.log), [run-stdout.log](run-stdout.log), [run-stderr.log](run-stderr.log), [run-exitcode.txt](run-exitcode.txt), [head.txt](head.txt), [timing.json](timing.json), [claim-released-before-any-training.json](claim-released-before-any-training.json). The command: `pwsh -NoProfile -File "C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P4101/Run-Experiment.ps1"`. Exit code 0.

## The check profile is assigned by the architect

The acting block of the passport lists the only applicable profile of the check and does not assign it in the block itself. The profile "The sequence of actions Unit/Flow" (D08) was assigned by **the architect of the parent session**: the subject of the experiment is the division of a request into substages and the order of actions, and section D08 directly names the mechanism of this subcase ("For .1 a controlled boundary score is given to a real solver: the thresholds must distinguish the decision only in B"). This is a decision of the architect and not a record of the card itself.

## What was checked, in one question

The mechanism decides about a request: to divide it into two substages or to leave one. The decision is taken by a numerical score of a boundary, and the threshold of this score can be selected on training data. The question of the experiment: **does the selected threshold reach the decision itself, or is the decision taken past it.**

The question is not an idle one. In this same queue such a fault was found twice: in the thirtieth experiment the selected coefficient of the mixture changed from 0.5 to 0.1 and did not change **a single** answer, and in the thirty-second the score of the usefulness of a skill did not reach the choice at all. Therefore the influence of the threshold was **measured** here and not assumed.

## What exactly was executed from the product and what had to be copied

| Link | Where it lives | How it takes part |
|---|---|---|
| The splitter of a request into subtasks | `29.SemanticCompiler/Planning/Decomposer.cs`, the public method `Decompose(string)` (line 58) | **is executed from the product by a reference to the project**, there is no copy; this is the whole meaningful calculation of arm A |
| The envelope of the result, the contracts of storage and of the journal | `29.SemanticCompiler/Core/Core.cs` (line 11 and further) | **is executed from the product**, there is no copy |
| The wrapper "the count of the number of stages in the working mode" | `35.ExperimentsV2/Experiments/E21PromptSplitter.cs`, lines 226–232, plus its two stubs, lines 234–239 and 241–244 | **a narrow copy, 17 lines**, the full header of the copying is in `src/P4101ProductionSplitCountCopy.cs` |
| The selection of the threshold over the grid [0.3; 0.5; 0.7] | a new object of the experiment `BoundaryThresholdUnit` | assigned by the passport as a new link of the host of the experiment; the product `TuneThreshold` was **not copied** |

**Why a copy was needed, I say directly, like the fortieth experiment.** The assigned arm A is the method `ProductionSplitCount`, declared `private static` inside the class `E21PromptSplitter` (line 226), and both its stubs are `private sealed class` inside the same class. None of the three members is accessible from outside. The only public entrance of the class, `Run(int tier)`, starts quite different work: it produces a synthetic set itself, divides it itself and counts the accuracy itself; it is not the assigned arm A. Therefore the wrapper is transferred line by line with three changes, not one of which concerns the calculation: the access level of the method, the access level and the place of declaration of the two stubs, the namespace. **The whole meaningful calculation is executed from the product.** This experiment did not change the accessibility of the product members.

The original `TuneThreshold` was **neither copied nor executed**: the passport assigns a different selection (the grid [0.3; 0.5; 0.7] on four training scores of a boundary instead of a step of 0.05 on a synthetic set). It is read in full, and what was read is put into a separate section below, as **a reading of the code and not a measurement**.

## Where the skill lies and who reads it

- **The writer** is `BoundaryThresholdUnit.Fit`. This is the only place that sees the training scores, and the only one that records the state.
- **The state** is one number, exported into [states/threshold-fit.json](states/threshold-fit.json): `{"trained": true, "threshold": 0.5}`.
- **The ordinary consumer** is `BoundaryThresholdUnit.Decide(BoundaryScore)`. It cannot select; it only reads the already recorded threshold. The check panel was served by a **fresh instance created by loading the file of the state from the disk** and not by the one that kept the threshold in memory from the writer. The value read by the consumer is 0.5 ([arms.json](arms.json), the section `состояние_на_диске` (the state on the disk)).
- Before the record of the state the consumer does not answer at all and returns `NO_TRAINED_UNIT`. This is **measured**: the call was really performed four times and rejected four times.

## What it was checked on

The rows are taken literally from the passport (line 9) and were not chosen by the executor. "Do not divide" = one substage, "divide" = two.

| Purpose | Score of the boundary | Reference |
|---|---:|---|
| training | 0.2 | do not divide (1) |
| training | 0.4 | do not divide (1) |
| training | 0.6 | divide (2) |
| training | 0.8 | divide (2) |
| check | 0.3 | do not divide (1) |
| check | 0.7 | divide (2) |
| extreme, a negative control | 0.0 | do not divide (1) |
| extreme, a negative control | 1.0 | divide (2) |

The check panel is the last four rows. The request that arm A sees is `review then implement`, also literally from the passport (line 14).

**The scores of the boundary are a controlled input and not a result of a new parsing of the text.** This is a direct reservation of the passport, and it limits the conclusion: the experiment is about a parametric training of a decision on an already ready score and **not** about extracting a meaning from an arbitrary request.

The limit of a constant answer is counted by trying both possible constant answers of the task on the actual composition of the panel: the reference of the panel is 1, 2, 1, 2, therefore "always one substage" gives 2 of 4 and "always two substages" gives 2 of 4 too. **The limit = 2 of 4 (50 %).** On the training scores (the reference 1, 1, 2, 2) the limit is the same, 2 of 4.

## The receipts of the selection: for each of the three values of the grid

The rule of the passport: the minimum of errors on the training scores, at an equality the lesser value. The grid is passed in ascending order, the comparison is a strict one, therefore at an equality the lesser value would remain. There was no tie.

| Threshold | 0.2 → reference 1 | 0.4 → reference 1 | 0.6 → reference 2 | 0.8 → reference 2 | Errors | Right |
|---:|---|---|---|---|---:|---:|
| 0.3 | 1 right | **2 ERROR** (a superfluous division) | 2 right | 2 right | **1** | 3 |
| **0.5** | 1 right | 1 right | 2 right | 2 right | **0** | **4** |
| 0.7 | 1 right | 1 right | **1 ERROR** (a missed division) | 2 right | **1** | 3 |

**The threshold 0.5 is chosen**, 0 errors, the only minimum, the rule of a tie was not applied. The full receipts row by row are in [arms.json](arms.json), the section `подбор_порога.расписки_по_каждому_значению_сетки` (the selection of the threshold: the receipts for each value of the grid). Exactly 12 training scores were performed (3 values × 4 rows).

## The proof that the reference of the check rows did not take part in the selection

This is not an assertion but three independent records.

1. **By the structure of the code:** the writer `Fit` has exactly two parameters, the list of training rows and the grid. There is no other source of answers in the signature, it physically cannot get the check rows.
2. **By the recorded input:** the writer reported by name what it saw, `dev-0.2, dev-0.4, dev-0.6, dev-0.8`, and the fingerprint of its input `f7a99f8c7da164514b021e5c549139ab8acdafa49cb1c60412120747ab09cc08`.
3. **By the intersection of the sets:** the host of the experiment intersected the list of rows visible to the writer with the identifiers of the check panel. The result is **0 rows of the panel of 4** ([metrics.json](metrics.json), the field `эталон_проверочных_строк_в_подборе_участвовал` (the reference of the check rows took part in the selection) = `false`).

The reference was not passed to the mechanisms themselves either: arm A gets only the text of the request, arm B only the number of the score. The field `эталон_передан_механизму` (the reference was passed to the mechanism) = `false` in each of the 8 records of the panel and in each of the 4 cold records.
## What came out: a table for each row of the panel

The reference of the panel is 1, 2, 1, 2. The actually called member is written with its full name in each record: for arm A `SemanticCompiler29.Decomposer.Decompose(String) -> OperationResult<String[]>`, for arm B `P4101Experiment.BoundaryThresholdUnit.Decide(BoundaryScore) -> BoundaryDecision`.

| Row of the panel | Score of the boundary | Reference | Cold, arm A | Cold, arm B | Arm A after the selection | Arm B at the threshold 0.5 |
|---|---:|---:|---:|---|---:|---:|
| check | 0.3 | 1 | **2** | **NOT AVAILABLE** (`NO_TRAINED_UNIT`) | **2**: an error, a superfluous division | **1**: right |
| check | 0.7 | 2 | **2** | **NOT AVAILABLE** | **2**: right | **2**: right |
| extreme | 0.0 | 1 | **2** | **NOT AVAILABLE** | **2**: an error, a superfluous division | **1**: right |
| extreme | 1.0 | 2 | **2** | **NOT AVAILABLE** | **2**: right | **2**: right |
| **Right of 4** | | | — | **0 available answers** | **2** | **4** |

The actual number of substages of arm A is the same in all four rows: the product splitter returned two subtasks, `review` and `implement`. These are real returned parts and not a counter: they are recorded row by row in [arms.json](arms.json), the field `плечо_A_подзадачи` (arm A, subtasks).

**Arm A did not exceed the limit of a constant answer:** 2 of 4 with a limit of 2 of 4, there is exactly **one** different answer on the panel. That is, by this control arm A cannot be distinguished from the constant answer "always two substages". **Arm B exceeded the limit by 2 rows:** 4 of 4 with a limit of 2 of 4.

## A proof by a measurement: arm A answers the same before and after the selection

The cold answers of arm A: **2, 2, 2, 2**. The answers of arm A after the selection of the threshold: **2, 2, 2, 2**. The match is row by row, 4 of 4, the field `ответ_не_изменился_после_подбора` (the answer did not change after the selection) = `true` ([after.json](after.json)).

This is the direct answer to the question of the experiment for arm A: **the selected threshold does not reach the previous working count.** It is proved by a measurement and not by a reading of the code, although the code says the same: the method `ProductionSplitCount` (line 226) has exactly one parameter, the text of the request, and there is no threshold in the signature at all.

Separately and honestly: on this panel arm A **by construction** could not answer otherwise. It does not see the score of the boundary, and the text of the request is one and the same in all four rows, therefore its constant answer is predetermined. The measurement proves the fact that the threshold is not reachable, but it is not an independent check of the quality of arm A.

## An added control of the distinguishability of the threshold: the panel at each of the three values of the grid

The card requires a proof that the threshold "really influences" but gives no way. The way was assigned by the architect of the parent session: to run the check panel at **each** value of the grid and not only at the selected one.

| Threshold | 0.3 → reference 1 | 0.7 → reference 2 | 0.0 → reference 1 | 1.0 → reference 2 | Right of 4 | Superfluous division | Missed division |
|---:|---:|---:|---:|---:|---:|---:|---:|
| 0,3 | **2** | 2 | 1 | 2 | 3 | **1** | 0 |
| **0.5** (selected) | **1** | 2 | 1 | 2 | **4** | 0 | 0 |
| 0,7 | **1** | 2 | 1 | 2 | **4** | 0 | 0 |

The direct conclusion, as the work order requires:

- **The panel distinguishes:** the pair 0.3 against 0.5 and the pair 0.3 against 0.7. In both cases exactly **one** row differs, the check row with the score 0.3. These are 2 distinguishable pairs of 3.
- **The panel does not distinguish:** the pair **0.5 against 0.7**. The answers match row by row **4 of 4**, and both give the same 4 right of 4. The selected value cannot be distinguished from the neighbouring one by this panel **by anything**.

That is, the threshold on this panel is an acting factor, but its resolution is exactly one row of four. If the training data had chosen 0.7 instead of 0.5, not one answer of the panel would have changed, and the experiment would not have noticed this. The difference from the thirtieth experiment is an essential one: there the trained parameter did not change the answer at **any** value, and this was proved by exact arithmetic; here it does change the answer, but only on a part of the grid.

## Two types of errors, counted separately

| Arm / threshold | Superfluous division (split what had to be left whole) | Missed division (left whole what had to be split) |
|---|---:|---:|
| Arm A, panel | **2** | 0 |
| Arm B at 0.5, panel | 0 | 0 |
| Arm B at 0.3, panel | **1** | 0 |
| Arm B at 0.7, panel | 0 | 0 |
| Selection, threshold 0.3, training scores | **1** | 0 |
| Selection, threshold 0.5, training scores | 0 | 0 |
| Selection, threshold 0.7, training scores | 0 | **1** |

**Which error is dearer: no direct price is seen from the code, and I do not invent it.** In the original experiment both errors are counted by separate counters `FP=…(extra splits)` and `FN=…(missed splits)` (lines 41–48 and 68 of the file `E21PromptSplitter.cs`), but they enter the accuracy itself in exactly the same way: only an exact match of the number of stages is counted as accuracy (line 43).

There is an indirect sign in the code, and I call it exactly a sign of the structure and not a measured price: **the whole protection of the product splitter is directed against a superfluous division.** The check "is this a real boundary of a task" (`IsTaskBoundary`, line 131), the list of dependent pronouns that forbids dividing "find the empty references AND record them" (line 53), the demand of a full form of a task on both sides: all this exists in order **not to split anything superfluous**. There is not one protection from a missed division in the code. From this it is seen which error the authors considered dangerous; neither of the two has a measured cost in this experiment.

## A comparison by the permitted levels of the training hierarchy

A comparison by the five permitted levels (`ILearningMachine<TDomain>`, `ILogicalOrchestrator`, `ILogicalFlow<TInput>`, `ILogicalUnit<TInput,TOutput>`, `ILearningMachinePair<TPersonal,TGlobal>`):

- **The permitted level: none of the five is involved, and this must be said directly.** The mechanism under study lives outside the training hierarchy: `E21PromptSplitter` is an ordinary class of the project of experiments 35 (line 18 declares `public sealed class E21PromptSplitter` without an interface), the product `Decomposer` is an ordinary service `public sealed class Decomposer : BaseService` (line 13 of the file `Decomposer.cs`). Neither of them is declared as any of the five permitted levels.
- **What is not a level:** one scalar of the threshold and the rule of comparison "the score is greater than or equal to the threshold"; the dictionary of separator words, the list of imperative verbs, the list of nouns and the list of dependent pronouns inside the product splitter. These are **internal details**, and the experiment calls them exactly that. Not one of them is an architectural level, and not one is passed off here as a trained unit.
- **Authority during the work:** arm B has it. The answer of the panel is formed exactly by the threshold read from the disk by a fresh consumer. In arm A the threshold has no authority at all: this is the measured result of the experiment.
- **The strength of the claim: a basic one (baseline), and it is narrow.** It is proved that the selected number really reaches the decision in the proposed edit and that in the previous working count it does not reach the decision. **It is not proved** that the proposed edit is useful to the product: the mechanism has no source of a real score of a boundary, and the passport directly admits this ("the source does not provide such a callable score contract").
- **There is no hidden deterministic shortcut passed off as a training here:** the reference was not passed to the mechanisms even once, the selection saw only the training rows, and the consumer reads the state from the disk and does not hold it from the writer.
- **One reservation against self-deception.** The rule "divide when the score is greater than or equal to the threshold" is not a trained semantics but one comparison of a number with a number. Exactly one number in it is trainable. Such an arm must not be called "a trained unit" in the product sense, and I do not do this: in the report it is called "a trainable unit of one number".

## A separate reading of the code: the original selection of the threshold does not read its own loop variable

This is **a reading of the source code and not a measurement.** The original `TuneThreshold` was not executed by a run and did not enter the budget.

The method `TuneThreshold` (`35.ExperimentsV2/Experiments/E21PromptSplitter.cs`, lines 215–224) is arranged as follows:

```
215  private static double TuneThreshold(List<(string Prompt, int Expected)> train)
217      double best = 0.4; int bestScore = -1;
218      for (double t = 0.20; t <= 0.90; t += 0.05)
220          int score = train.Count(ex => ProductionSplitCount(ex.Prompt) == ex.Expected);
221          if (score > bestScore) { bestScore = score; best = t; }
```

In the expression of the score on line 220 **there is no loop variable `t` at all**. The score is the same at all fifteen values of the grid. The comparison on line 221 is a strict one, therefore the very first iteration overrides the initial `-1`, and not one following score will be strictly greater. Three things follow from this, visible directly in the text:

1. **always the first value of the grid, 0.20,** is returned, with any training data;
2. the documented initial value **0.4 (line 217) is not reachable**: it can be returned only by a situation in which the loop was not performed even once, and it is always performed;
3. this number goes outside as `ScalingSignal` with the signature `tuned_threshold (stable threshold → better generalisation)` (lines 60–61) and **does not influence a single decision**: the only consumer of the number of stages, `ProductionSplitCount` (line 226), does not accept a threshold.

The experiment measured the consequence of this structure on its own panel (arm A is unchangeable). The given reasoning about line 220 itself is a reading of the code; it was not checked by a separate run of the fifteen values of the original grid, because the passport did not assign such a run and gave no budget for it.
## The budget: the assigned one against the actual one

| Counter | Assigned by the passport | Actually |
|---|---:|---:|
| Training scores (3 values of the grid × 4 training rows) | 12 | **12** |
| Readings of the panel (4 rows × 2 arms at the selected threshold) | 8 | **8** |
| **In all within the budget** | **20** | **20** |

The assigned budget was kept exactly, not a single operation more.

**Obligatory operations beyond the budget: three groups, each with a reason.**

| Group | Operations | Why this is obligatory and why outside the budget |
|---|---:|---|
| The cold readings of arm A before the selection | 4 | Controls 5 and 7 of the work order: the unchangeability of arm A must be proved by **a measurement** and not by a reading of the code. The budget line of the passport does not provide for cold observations |
| The cold accesses to arm B before the selection | 4 | The absence of a trained state is proved by an actual refusal of the mechanism and not by an assertion about it. There is no budget line |
| The control of the distinguishability of the threshold: the panel at 0.3 and at 0.7 | 8 | Assigned by the architect of the parent session. The card requires a proof that the threshold "really influences" but gives neither a way nor a budget line. The run at 0.5 was not duplicated: it is taken from the budget one |

**A defect of the setting: for the author of the card.** The budget line of the passport (line 16) counts only the training scores and the readings of the panel and does not provide for a single operation for the card's own obligatory controls and those of the contracts 30 and 32. This is **the seventh card in a row** with the same defect: it was noted by the thirty-sixth experiment and repeated itself in the thirty-seventh, the thirty-eighth, the thirty-ninth, the fortieth and here. I ask to allot the control operations as a separate line of the budget.

**The second defect of the setting.** The card requires a proof that the threshold "really influences the division" but does not name a way. Without the control added by the architect the experiment would have ended with the record "the threshold 0.5 gave 4 of 4" and would not have noticed that 0.7 gives exactly the same. I ask to write the control of the distinguishability into the passport itself.

## The cost and the resources

| Quantity | Value |
|---|---:|
| Cold panel (4 accesses to the product splitter + 4 refusals of arm B), ms | 514.6407 |
| Cold panel, bytes allocated | 16 568 |
| Selection of the threshold (12 training scores), ms | 62.6177 |
| Selection of the threshold, bytes allocated | 4 040 |
| Check panel of both arms at the selected threshold, ms | 0.4839 |
| Check panel of both arms, bytes allocated | 12 008 |
| Processor time of the whole process, ms | 625 |
| Peak of the working set of the process, bytes | 38 445 056 |
| The working part of the run as a whole, ms | 1 355.3944 |

**The difference in time must not be attributed to the factor, and I do not do this.** The cold panel goes first and carries the one-time costs of the first execution: the load of the product assembly, the warm-up of the execution of the code and the first creation of the splitter. That is exactly why four cold accesses cost 514.6 ms, and the same four accesses plus four decisions of arm B after the warm-up cost 0.48 ms. There is no control in this experiment that would separate the warm-up from a meaningful difference, and I will not declare a reason.

The cost of the training transition: arm A is **zero**, it is not trained at all; arm B is 62.6177 ms and 4 040 bytes for the selection of one number. The difference B − A = +62.6177 ms and +4 040 bytes for the transition from "there is no answer at all" to 4 right of 4.

Neural updates of weights **0**. The trainable state has no layers and no optimiser: what is trainable is one number. This is not "there was no training" but another kind of the trainable.

## What is not confused with training here

- **A check, a saving and a repeated opening of data:** performed and named separately. The state is exported into a file and **loaded back into a fresh instance**, by which the panel was served. This proves that the path "wrote → read" works, but by itself it is not a training.
- **A change of the trained state:** performed once: there was no threshold, it became 0.5.
- **A real start of a training with measurements:** performed in the assigned volume: 12 training scores, after them the panel and the control of the distinguishability are measured.
- **What remained before claims about a fitness for the product:** a source of a real score of a boundary (the mechanism does not have it at all); a panel able to distinguish neighbouring values of the grid; a check on requests where the division is not determined by one separator word. Not one of the three is begun by this experiment.

## The gains and the deteriorations

The useful measured improvements:

1. **The acquired behaviour of arm B: 0 available answers of 4 before the selection → 4 right of 4 after.** The refusal in the cold state is measured and not declared.
2. **Arm B exceeded the limit of a constant answer by 2 rows** (4 of 4 with a limit of 2 of 4).
3. **The training chain is closed through the disk:** the panel was served by a fresh instance that had read the state from the file and not kept it in memory from the writer.
4. **That the threshold is not reachable in the previous working count is proved by a measurement:** 2, 2, 2, 2 before the selection and 2, 2, 2, 2 after, a match of 4 of 4.
5. **The control of the distinguishability is performed and gave a meaningful result:** 2 distinguishable pairs of values of 3.

The deteriorations and unpleasant facts next to it:

1. **The panel does not distinguish the selected value 0.5 and the neighbouring 0.7 at all**: the answers match row by row 4 of 4. The resolution of the panel by the threshold is one row of four.
2. **Arm A did not exceed the limit of a constant answer:** 2 of 4 with a limit of 2 of 4, one single different answer. By this control it cannot be distinguished from the answer "always two substages".
3. **The constancy of arm A is partly predetermined by the panel:** it does not see the score of the boundary, and the text of the request is one in all the rows.
4. **The influence of the threshold in arm B is laid down by the construction of the proposed edit** and not discovered. The rule "divide when the score ≥ the threshold" cannot fail to read the threshold. The experiment measured not "is there an influence at all" but "what part of the grid the panel is able to resolve" and "does the threshold reach the previous arm".
5. **The training of the threshold cost 62.6177 ms and 4 040 bytes.** Against the zero cost of arm A this is a pure expense on the axis of costs.
6. **A panel of four rows is very small.** One answer costs 25 percentage points, there are no confidence bounds at such a size.
7. **The division of the request `review then implement` in arm A is decided by one word.** The word `then` is in the list of unconditional separators of the product splitter (line 21 of the file `Decomposer.cs`) and always divides. That is, the answer "two substages" is obtained not by a parsing of the meaning but by a word being found in the list.

## The limit of the conclusion: what the measurement proves and what it does not prove

**Proved.** On the assigned panel of four rows the threshold 0.5, selected by twelve training scores, really reaches the decision in the proposed arm B: a mechanism that had no answer at all answers 4 right of 4 after the selection with a limit of a constant answer of 2 of 4, and the state passes the full path writer → file → fresh consumer. The previous working count of the number of stages does not see the threshold: its answer is the same before and after the selection row by row, 4 of 4. The reference of the check rows did not take part in the selection: it is proved by the structure of the signature, by the recorded input of the writer and by the zero intersection of the sets.

**Not proved and not measured.**

- **The scores of the boundary are a controlled input.** This experiment **neither claims nor checked** an extraction of a meaning from an arbitrary request. This is a direct reservation of the passport, and I do not soften it.
- **The usefulness of the proposed edit to the product is not proved.** The mechanism has no source of a real score of a boundary; the passport directly records the absence of such a contract. Without it arm B remains a model of the proposed function on a controlled input.
- **The resolution of the panel by the threshold is not checked anywhere except the three assigned values.** Between 0.5 and 0.7 the panel is blind; what would be between 0.3 and 0.5 was not measured, because the grid is assigned by the passport.
- **The original `TuneThreshold` was not executed by a run.** Everything said about it is a reading of the source code.
- **The other arm of the original experiment** (a division by a regular expression, `ConjSplit`, lines 208–213) was not executed: the assigned comparison P41.1 does not provide for it.
- **A generalisation was not measured.** There are four numbers and one text of a request in the panel; there are no other wordings, other requests and other scores in it.
- **The other subcases of the card P41** (a median against nearest neighbours, stopping rules against nearest neighbours, the passing of a number into a real division, a split by families) **were not touched**.

## The candidate of a change for a decision of Luba

The main code does not change automatically. What was measured and read gives two candidates on the product code and two questions to the author of the card.

**Candidate 1: a selection of the threshold that does not read its own variable.** The exact place: `35.ExperimentsV2/Experiments/E21PromptSplitter.cs`, the method `TuneThreshold`, lines 215–224, first of all line 220. What is now: the expression of the score does not contain the loop variable, therefore the score is the same at all fifteen values, the strict comparison on line 221 leaves the first one, and 0.20 always goes outside. What is proposed: either to pass the threshold into the decision and to count the score at this threshold, or to remove the selection entirely and to stop publishing the result as `tuned_threshold` (lines 60–61), because now the signature promises a selected value and gives a constant. What this will **not** give: not one per cent of accuracy; this is an honesty of a number and not a quality of the answer. The measured price of the error in this experiment: arm A, working by the present scheme, gave 2 right of 4 with a limit of a constant answer of 2 of 4, that is, exactly as many as a constant answer would give.

**Candidate 2: the consumer has no input for a threshold.** The exact place: `ProductionSplitCount`, line 226 of the same file: `private static int ProductionSplitCount(string prompt)`. There is no threshold in the signature, therefore the whole path of the selection is dead regardless of candidate 1. What is proposed: a parameter of the threshold and a source of a real score of a boundary. **An important reservation:** the second is senseless without the first, and the mechanism now has no source of the score at all; this is a separate work and not an edit of one line. Therefore candidate 2 is submitted as a direction and not as a ready diff.

**A question to the author of the card 1.** The budget line again does not provide for operations for the card's own obligatory controls and those of the contracts 30 and 32, for the seventh time in a row. I ask for a separate line of the budget for the cold observations, for the proof of the absence of a trained state and for the controls.

**A question to the author of the card 2.** The demand "to prove that the threshold really influences" without an assigned way is closed trivially and falsely: it is enough to run the panel at the selected value and to record 4 of 4. I ask to write into the passport the control of the distinguishability (the panel at each value of the grid) and the demand to name the values that the panel cannot distinguish.

## The comparison with the product snapshot and the pinning

The comparison was performed **three times**: by the executor at the first reading, by the launcher directly before the build and by the host of the experiment itself already in the working process, before the first access to the mechanism.

- The head of the branch at the moment of the run: `f03f88f3ab760983216bd1e974c4ba6a8db984ff`, the branch `codex/dpo-implementation`. At the first reading it was `985e8105e0a8602c24a4407ead1874fa009a038f`: **the head shifted during the preparation**: a second executor works in the repository in parallel and published its work.
- With this there was no need to pin anew: the content of all three product files used matched the first reading **3 of 3**, they have no uncommitted edits. The rule is recorded in the file of the comparison itself: a shift of the head of the branch by itself does not require a new pinning, only a change of the content of the files used requires it.
- The fingerprints: `Decomposer.cs` `5000affb…`, `Core.cs` `98722b1a…`, `E21PromptSplitter.cs` `bde0cbf5…`. The full values are [product-source-reconciliation.json](product-source-reconciliation.json) and [product-source-reconciliation-runtime.json](product-source-reconciliation-runtime.json).
- The supporting lines of the source code are written out by a search over the text and not hard-wired by numbers: 12 lines, all are found, [product-source-pins.json](product-source-pins.json).
- The fingerprints of the own files of the host of the experiment are taken after the check of the encoding, before the build: [source-hashes.json](source-hashes.json). There are **17** copied lines of product code, and each one is listed in the header of the copy.

## Execution

The build took 14.3 s, 0 errors, 0 warnings; the run 2.6 s; in all 16.9 s with limits of 600 / 900 / 1800 s. Exit code 0.

**The first build did not pass, and this is recorded honestly.** In the host of the experiment the names of two local variables collided, the compiler returned one error `CS0136`, the launcher stopped before the run and **released the claim for the execution**, because by this moment not a single access to the mechanism had been performed: not one training score, not one call of the product splitter. The evidence is saved: [claim-released-before-any-training.json](claim-released-before-any-training.json). This is that very unambiguous error of recording before any access to the mechanism that contract 30 permits to correct without a change of the factor, the inputs and the budget. One name of a variable is corrected; the data, the factor, the grid, the panel and the budget did not change. There was **one** measuring run.

The encoding of the own files is checked by a reading of the bytes **right after the creation of each file and once more before the build**: six files, in all of them there are 0 carriage return characters and no byte order mark. All the raw files are written in UTF-8 without a byte order mark and only with LF.

A protection from an empty run is included in the working process itself: 12 training scores, 8 accesses to the product splitter, 12 decisions of arm B after the selection and 4 refusals of arm B in the cold state were expected. At a mismatch of any counter or a zero the process would have returned code 9 and not zero. Actually everything matched, four of four, therefore the code is 0 ([metrics.json](metrics.json), the section `защита_от_пустого_прогона` (the protection from an empty run)).

The title field of the file of indicators (`заголовок_вывода`, the title of the conclusion) is written so as not to mislead by itself: it names both what the panel distinguishes and what it does not distinguish. Next to it stands the field `что_это_поле_не_значит` (what this field does not mean). This is a direct lesson of the fortieth experiment, where the title field was read as "everything is fine" and required a reservation in words.

The means of starting and waiting was chosen by the catalogue of tools of the current environment before the command was issued: a synchronous start of the shell PowerShell 7.6.7 with a limit of 600 000 ms for one call, which covers the assigned limits of the experiment. There was one issue, the result was read in the same turn; no second process, background observer and polling by a timer were created.

No new runs were made for the sake of composing the report; all the numbers are taken from the saved raw files of this attempt. An independent check was not performed.