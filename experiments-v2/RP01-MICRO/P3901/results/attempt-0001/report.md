# The experiment "a real trained unit instead of a substituted answer" (P39-PRIMARY-01): it can replace the substitution, its answer really comes from the trained memory, but on this panel it is not more exact than the substitution, and the substitution itself does not need training at all

The domain: orchestration, the order of actions over code (the profile of the check "The sequence of actions Unit/Flow", D08).
The executor: Claude Opus 5 (the identifier of the model `claude-opus-5`), the mode requested by the owner is the reasoning effort "xhigh"; the actual effort is not disclosed by the platform.
The checker: an independent check was not performed.
execution_status: COMPLETED.
learning_validity: VALID_FOR_NAMED_UNIT; the unit is the product block of nearest neighbours `AgentInfrastructure.Logical.KnnLogicalUnit<String,OrderAnswer>` (the identifier `p3901-u-or-order-unit`), the writer is the product method `Train` (a fit of the memory of examples plus a training of the vocabulary of the byte-level tokenizer), the reader is the product method `ExecuteAsync`; the raw before/after: rows of the memory 0 → 8, the fingerprint of the memory `e3b0c442…` → `c113bd36…`, the cold panel 0 available answers of 4 against 4 exact of 4 of arm B with a limit of a constant answer of 2.
hypothesis_status: SUPPORTED_FOR_NAMED_METRIC on the indicator "the share of the check rows where arm B gave at the same time the right route and the right order of the steps". The hypothesis of the passport P39.1 "a real trained supplier instead of an answer substituted by an oracle" is confirmed for this indicator and this panel.
The sources: the passport `docs/plans/replanning-possible-diffs/experimets/cards/P39-oracle-output-separation.md` (the current block, lines 1–33; the profile D08 is lines 290–302); the set of rows U-OR from `35-P-fixture-packs.md` (lines 50–67); the contract of execution `34-P-experiment-execution-contract.md`; the rules of validity `30-failure-recovery-and-learning-validity.md`; the composition of the data `32-training-set-and-inference-contract.md`; the search for the means of launching and waiting `31-tool-discovery-and-wait.md`; today's mending of the mechanism is the commit `719d7ac6ef`. The raw evidence is `before.json`, `arms.json`, `after.json`, `metrics.json`, `status.json`, `timing.json`, `product-source-reconciliation.json`, `product-source-reconciliation-runtime.json`, `product-source-pins.json`, `source-hashes.json`, `build.log`, `run-stdout.log`, `run-stderr.log`, `run-exitcode.txt`, `head.txt` in this same directory. The command: `pwsh -NoProfile -File "C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P3901/Run-Experiment.ps1"`. Exit code 0.

## The check profile is assigned by the architect

The current block of the passport lists four applicable profiles of the check and assigns none of them. The profile "The sequence of actions Unit/Flow" (D08) was assigned by the architect of the parent session: section D08 explicitly names the mechanisms of this experiment, and the measured output contains both the choice of a route and ordered steps. This is a decision of the architect and not a record of the card itself.

## What was checked, in one question

In the historical experiment the answer about the order of the actions, "first look at the code, then edit" or the other way round, **was substituted ready-made**. The historical method is seen in one line of the product: `35.ExperimentsV2/Experiments/E51ACodeContextPipeline.cs:271`, `var produced = best.RequiredPredicates.Distinct().ToArray();`: the answer is not worked out but copied from the field of the required answer. Such an answer is always ideal and proves nothing.

The question of the experiment: can a **real trained unit** answer instead of the substitution, and, this is the main thing, does its answer depend on **what it was trained on**.

## The mechanism of this experiment was being mended today, and this changed the setup

The block of nearest neighbours `21.AgentInfrastructure/Logical/KnnLogicalUnit.cs` was changed today, 29 October 2026, by the commit `719d7ac6ef`. Exactly the mended edition was measured; its fingerprint is `4d428a81116d082d519659be7c7864d9ade878d37e5e9297d3c4d74c1f8a1093`. Two consequences directly touched the setup.

**The first consequence: an incomplete training row is now rejected before the preparation** (line 143: the refusal `TRAINING_EXAMPLE_METADATA_REQUIRED`). Therefore all eight lessons were given three lists of features as non-empty ones: a neutral feature `ORCHESTRATION_ORDER`, a domain label `orchestration-order` and a reference to the lesson itself. The feature of all eight rows is **one and the same**, that is, it distinguishes nothing: this is done on purpose, so that not a single feature derived from the reference gets into the geometry of the search.

**The second consequence: the memory takes its own copies of the lists of features at the intake (line 170) and gives out its own copies at the output (line 275).** The previous way of diagnostic corruption, changing from outside the arrays passed during the training, is closed on purpose and does not work any more. Therefore the corruption is performed in another, honest way; it is described below in a separate section.

## What exactly was executed from the product

All five product files are executed **through a reference to the project**; **not one line of the product algorithm is copied into the directory of the experiment**, there are no narrow copies in this experiment at all, the product code was not changed.

| Product file | Role in the experiment |
|---|---|
| `21.AgentInfrastructure/Logical/KnnLogicalUnit.cs` | the trainable unit being checked: arm B |
| `00.Core/LogicalContracts.cs` | the contracts of the request and of the answer of an ordinary block |
| `01.Tokenizer/BpeTokenizer.cs` | the tokenizer of the text, trained inside the fit of the memory, vocabulary 320 |
| `06.VectorSearch/HnswIndex.cs` | the index of nearest neighbours, built inside the fit of the memory |
| `35.ExperimentsV2/Experiments/E51ACodeContextPipeline.cs` | the record of the course of the historical experiment and the historical method of a substitution by an oracle |

The second consumer named by the passport, `35.ExperimentsV2/Experiments/E51BDynamicFlowMiniE2E.cs`, is pinned by a fingerprint but was not executed in this contrast: subcase P39.1 measures the source of the answer and not the second flow.

Where the skill lies and who reads it:

- a lesson is written by the method `Train` (line 103) into the private dictionary of training rows `_examples` (line 59); inside the same fit the vocabulary of the byte-level tokenizer of 320 units is trained (line 153). Eight lessons are **one fit of the memory of eight lessons** and not eight additions;
- the trained memory is read by `ExecuteAsync`: it builds the vector of the request, looks for the nearest neighbour and returns the answer saved with it;
- a cold instance does not exist under this contract: the constructor is private, and a training on an empty list is rejected (line 121, `TRAINING_EXAMPLES_REQUIRED`). The set U-OR explicitly forbids calling a training on an empty list here, therefore the cold observation is an honest absence of a trained instance and not an invented call of an empty mechanism;
- the number of neighbours is assigned by the passport as 1 and passed explicitly: the default value of the product method is 3. The dimension of the vector, 64, and the confidence threshold, 0, are also from the passport.

## What it was checked on

The lessons are eight rows of the set U-OR literally: `review code then implement change`, `inspect code then implement change`, `review module before editing it`, `inspect module before editing it` → the route "first look" (`review-first`), the steps `review,implement`; and `implement change then review code`, `implement change then inspect code`, `edit module before reviewing it`, `edit module before inspecting it` → the route "first do" (`build-first`), the steps `implement,review`.

The panel is four check rows of the same set: `review code before implementing change` and `inspect code before implementing change` → "first look"; `implement change before reviewing code` and `implement change before inspecting code` → "first do". They did not take part in the training.

The reference was kept **separately** from the input. In the request to the unit the dictionary of the accompanying information was **empty**: neither the reference nor features derived from it were passed to the mechanism even once (checked in each of the 27 records: `arms.json`, the field `gold_never_passed_to_mechanism` = true).

Two arms:

- **A** is the historical output **filled by an oracle**: the route and the steps are copied from the field of the required answer of the check row. Arm A does not call the mechanism even once.
- **B**: with the same presentation, it calls the **registered** unit `ExecuteAsync` and returns its route and steps.

A common experimental adapter connects the unit with the record of the course of the historical experiment: for each of the 27 presentations of both arms a **real product record** `ExperimentsV2.E51ACodeContextPipeline.Trace` is filled (line 32). The correspondence of the fields: the reference route → `ExpectedDomain`, the route output → `PredictedDomain`, the words of the request → `CodePredicates`, the steps output → `ProducedPredicates`, the historical formula of the share of the required elements (line 490) → `PredicateOverlap`. This historical formula is **blind to the order**, therefore the accuracy of the order was counted as a separate field.

## What came out: a row-by-row table with the source of each field

| Request | Reference | Cold | Arm A **before the training** | Arm A | Arm B | Neighbour of B | Confidence of B |
|---|---|---|---|---|---|---|---|
| e1 `review code before implementing change` | look / review,implement | **NOT AVAILABLE** | look / review,implement | look / review,implement | **look / review,implement** | u1 | 0.6674 |
| e2 `inspect code before implementing change` | look / review,implement | **NOT AVAILABLE** | look / review,implement | look / review,implement | **look / review,implement** | u1 | 0.6396 |
| e3 `implement change before reviewing code` | do / implement,review | **NOT AVAILABLE** | do / implement,review | do / implement,review | **do / implement,review** | u5 | 0.4472 |
| e4 `implement change before inspecting code` | do / implement,review | **NOT AVAILABLE** | do / implement,review | do / implement,review | **do / implement,review** | u5 | 0.4472 |
| **Exact of 4** | — | **0** | **4** | **4** | **4** | — | — |
| **Source of the route** | — | there is no answer: the supplier is not registered | a substitution by the oracle | a substitution by the oracle | the trained memory: the answer of the nearest neighbour | — | — |
| **Source of the steps** | — | there is no answer | a substitution by the oracle | a substitution by the oracle | the trained memory | — | — |
| **Calls to the mechanism** | — | 0 | 0 | 0 | 4 | — | — |

The actually called member of the class is written with its full name in each record:
`KnnLogicalUnit<String,OrderAnswer>.ExecuteAsync(LogicalUnitRequest<String>, CancellationToken) -> Task<OperationResult<LogicalUnitResult<OrderAnswer>>>`.

## The diagnostic corruption: how I corrupted it and what changed

**How I corrupted it and why exactly this way.** The card requires the content of the first lesson to be changed in a copy of the state and the answer of arm B to be shown to have changed **without retraining**. The previous way, changing from outside the arrays passed during the training, was closed on purpose by today's mending. The second permitted way, "to change the saved state before the load", **is physically absent in this contract**: `KnnLogicalUnit` does not provide for an export and import of the trained memory, it has no saved file of the state. Therefore a third honest way is chosen, explicitly permitted by the work order: a **changed copy of the training data** is built, in which **only the answer** of the lesson u1 is replaced (`review-first / review,implement` → `build-first / implement,review`), and from **the same empty memory** a **separate** unit is trained. The input text of the lesson u1 did not change, therefore the geometry of the search of the copy is literally the same, and the only difference that remains is the answer saved in the memory.

**Which request.** The rule is declared in the code in advance: the check row is taken whose nearest neighbour in the clean run of arm B turned out to be the lesson u1. Such a row was e1.

**What changed.**

| Indicator | Clean unit | Copy with a corrupted first lesson |
|---|---|---|
| Answer to e1 | **look / review,implement** | **do / implement,review** |
| Nearest neighbour | u1 | u1 |
| Confidence | 0.6674 | **0.6674** |
| Fingerprint of the memory | `c113bd36…` | `25026d80…` |
| Retraining of the same unit | — | **was not performed** |

The answer changed. The match of the neighbour and the **match of the confidence up to the fourth digit** prove that the search remained the same: only the answer saved in the memory changed. This is the direct proof that the answer of arm B comes from the trained memory and is not substituted.

## The obligatory controls, all closed by a number

1. **The diagnostic corruption changed the actual answer of arm B**: see the table above. The way of corrupting it is honest and described; the previous way is closed by today's mending.
2. **The ideal accuracy of arm A is not an acquired skill.** I say it plainly: 4 of 4 of arm A is a copy of the field of the required answer and not a worked-out answer. The training has nothing to do with this number, and it is not recorded as an achievement of the training.
3. **The source of each field is compared and saved** for each of the 27 presentations: `arms.json`, the fields `RouteFieldSource`, `StepsFieldSource`, `OutputSupplier`, `UnitCallMade`, `CalledMember`, `NearestNeighbourId`, `EvidenceIds`. In arm A both fields came from the substitution, in arm B from the trained memory.
4. **The cold panel is measured** before the training: 4 observations, 0 available answers. Registered suppliers 0, calls to the mechanism 0. This also closes the explicit requirement of the subcase "the absence of a supplier makes arm B unavailable": the unavailability was observed and not claimed.
5. **The controls on the training rows: 8 right of 8.** I state explicitly: the inputs of these eight controls **literally match the lessons**, therefore this is **an exact return of what was learned and not a generalisation**. Each control returned its own neighbour (u1→u1 … u8→u8), the confidence is 0.7977 for the first two and 0.7454 for the other six.
6. **The limit of a constant answer: 2 of 4, counted by an enumeration.** All three different constant answers that occurred in the run are tried: "do / implement,review", "look / review,implement" and the corrupted "corrupted-by-caller / …". On a panel of four rows with two different references, two rows each, any constant answer hits exactly two. **Both arms exceeded the limit: A 4 of 4, B 4 of 4.** On the panel of controls the limit is 4 of 8, actually 8 of 8. The limit here is weak, and this is important: arm A, which learned nothing, exceeds it too. So this control by itself does **not distinguish** a trained answer from a substituted one: only the diagnostic corruption distinguishes them.
7. **Arm A is measured before the training too.** 4 exact of 4 before the training and 4 exact of 4 after; the answers matched row by row 4 of 4; calls to the mechanism in arm A are 0 over the whole run. The independence of the substitution from the training is proved **by a measurement and not by a reading of the code**.
8. **There is no record `0 → 0` here.** Cold 0 available answers of 4 → arm B 4 exact of 4; the memory 0 rows → 8 rows; the fingerprint of the memory changed. Neither arm remained at zero.

## A confirmation of a known open item: the ownership of the mutable value of the answer

Today's mending closed the ownership of the **lists of features** and in its own message left open the ownership of the mutable **value** of the answer. This was confirmed by a measurement, and I record it exactly as a confirmation of something known and not as my own finding.

The check cost two calls and was performed **last**, so as not to touch the other measurements. The first reading of the input u1 gave `посмотреть / review,implement` (look / review,implement). The obtained object of the answer was changed from outside as any calling code would do it: the route is replaced with `corrupted-by-caller`, a superfluous step is appended to the list of steps. A repeated reading of the same input **without retraining** returned `corrupted-by-caller / review,implement,corrupted-step`. With this the fingerprint of the trained memory changed from `c113bd36…` to `d82ba3c6…`, that is, it is the memory itself that is corrupted and not only the copy given out.

The code of this place: `21.AgentInfrastructure/Logical/KnnLogicalUnit.cs:270`, `bestExample.Output,`: the two neighbouring fields in the same call are already wrapped into their own copies, and the value of the answer is given out as it is.

## The budget: the assigned one against the actual one

| Counter | Assigned by the passport | Actually |
|---|---:|---:|
| Lessons | 8 | **16** (two fits of 8 each) |
| Fits of the memory | 1 (not named explicitly) | **2** |
| Requests of the panel | 21 | **27** |
| Calls to the mechanism | not singled out separately | **15** |

Exactly 21 presentations fitted into the budget: 4 cold + 8 control ones on the training rows + 4 of arm A + 4 of arm B + 1 diagnostic one.

**Operations beyond the budget: three groups, each with a reason:**

| Group | Presentations | Calls | Lessons | Reason |
|---|---:|---:|---:|---|
| Arm A before the training | 4 | 0 | 0 | An obligatory control: the independence of the substitution from the training is proved by a measurement and not by a reading of the code. The thirty-eighth experiment did so, and it turned out to be useful |
| A check of the ownership of the mutable value of the answer | 2 | 2 | 0 | A confirmation of a known open item after today's mending; a measurement is more reliable than a reading of the code, and the budget line does not provide for such a check |
| The second fit of the memory for the diagnostic corruption | 0 | 0 | **8** | Today's mending closed the corruption of an already trained memory from outside, and the contract has no export of the state. An honest way requires a separate unit to be trained on a changed copy of the training data: this is another eight presentations of lessons, for which the budget line "8 lessons" does not provide |

Separately, not being calls, **four readings of the private field of the memory** were performed for the snapshots before the training, after the training, before and after the edit from outside, plus a snapshot of the memory of the corrupted copy.

**A defect of the setup: for the author of the card.** The budget line of the passport counts only the lessons and predictions of the arms and does not provide for calls or for lessons for the card's own obligatory controls and those of the contracts 30 and 32. This is **the fifth card in a row** with the same defect: it was noted by the thirty-sixth experiment, repeated itself in the thirty-seventh, in the thirty-eighth and repeated itself here. The second defect of the same nature, a new one: the card requires "to change the payload of u1 in a copy of the state without Train", but the assigned mechanism **has no copy of the state**: its contract does not provide for an export and import of the trained memory. After today's mending this wording literally cannot be executed, and the executor had to assign the way of the corruption itself.

## The gains and the deteriorations

**What is acquired measurably.** A real trained unit is really able to take the place of the substitution: from a complete absence of an available answer to 4 exact of 4 on the check panel and 8 of 8 on the controls after one fit of eight lessons, with a limit of a constant answer of 2. And its answer really depends on what it was trained on: a replacement of the content of one lesson in a copy of the training data turned the answer to the opposite with the same neighbour and the same confidence. The price of the training is small: 231.67 ms according to the unit's passport (522.59 ms on the clock around the call) and 445 024 bytes of allocations for eight lessons.

**The main deterioration: there is no growth of the accuracy over the substitution and there cannot be one.** Arm A gave the same 4 of 4, and it would always give them, including the state before the training. The trained unit on this panel is **not better** than the substitution; it only shows that it is able to take its place in an honest way. This must not be called an improvement of the quality.

**The second deterioration: the confidence of the trained answer is low and falls on half of the panel.** On the controls, that is, at an exact return of what was learned, the confidence is 0.7977 and 0.7454. On the check rows it falls to 0.6674 and 0.6396 for the first two and to **0.4472** for the last two. With the confidence threshold 0 assigned by the passport this influences nothing, but with the ordinary product threshold 0.70 (the default value in `Train`) three of the four right answers of the panel would be marked with the warning "below the threshold".

**The third deterioration: the right answer did not come from the neighbour closest in meaning.** For e2 `inspect code before implementing change` the nearest turned out to be the lesson u1 `review code then implement change` and not the clearly closer u2 `inspect code then implement change`. The answer is right all the same, but only because both lessons carry one and the same route. With two routes an error in choosing the neighbour inside a route remains invisible to the accuracy.

**The fourth: the historical measure of quality does not see the order.** The formula of the share of the required elements (line 490 of the original experiment) counts sets and is blind to the order: reversed steps give the same value of 1. For the profile "the sequence of actions" this is an unsuitable measure, therefore the accuracy of the order was counted here as a separate field.

## The levels of the architecture: a check against the permitted levels of the training hierarchy

A check against the five permitted levels (`ILearningMachine<TDomain>`, `ILogicalOrchestrator`, `ILogicalFlow<TInput>`, `ILogicalUnit<TInput,TOutput>`, `ILearningMachinePair<TPersonal,TGlobal>`):

- **The permitted level: `ILogicalUnit<TInput,TOutput>`.** The unit being checked is declared exactly so: `21.AgentInfrastructure/Logical/KnnLogicalUnit.cs:38`, `public sealed class KnnLogicalUnit<TInput, TOutput> : ILogicalUnit<TInput, TOutput>`. Arm B calls its own `ExecuteAsync`, that is, it goes through a permitted level and not past it.
- **What is not a level:** the search for the nearest neighbour by the cosine measure over a two-tier vector, the memory of examples and the vocabulary of the byte-level tokenizer. These are **internal details inside a permitted level**, and the experiment calls them exactly that.
- **Authority at run time: yes.** On this panel the answer of the product is formed exactly by the trained unit, there is no substitution in arm B.
- **The strength of the claim: a basic one (baseline).** It is proved that a trained unit can be the supplier of an answer and that its answer depends on the training. It is not proved that it is better than the substitution, and nothing is proved outside this panel.
- Unlike the thirty-eighth experiment, where the trainable classifier was **not** covered by a permitted level, here an architectural legalisation of the trained path already exists: the unit being checked itself stands on a permitted level.

## What is not confused with training here

- **A check, a saving and a repeated opening of data:** were not performed at all. This unit has neither a checkpoint, nor an export, nor an import of the trained memory: that is exactly why the diagnostic corruption had to be made through a separate fit. There was not a single saving and repeated load in the run.
- **A change of the trained state:** performed twice and both times on purpose: the memory 0 rows → 8 rows, the fingerprint `e3b0c442…` → `c113bd36…` of the clean unit and `25026d80…` of the copy with a corrupted first lesson. The third change of the memory, `c113bd36…` → `d82ba3c6…`, is performed **not by a training** but by an edit from outside of the value given out, and this is a defect and not a training.
- **A real training run with measurements:** performed in the assigned scope: one fit of eight lessons, after which all four groups of answers are measured. This is **not** a training of a neural model: 0 updates of weights, the memory of examples and the vocabulary of the tokenizer have no layers.
- **What is left before claims of reuse and readiness:** the saving and the repeated load of the trained memory (the contract has no such path at all), a continuation of the training from a saved state, a check on a family of rows that are not paraphrases of the lessons, and the closing of the ownership of the mutable value of the answer. None of the four is started by this experiment.

## The limit of the conclusion: what this experiment does not prove

- **A generalisation to a new family was not measured.** The four check rows are close paraphrases of the lessons: only the form of the verb changes (`then implement` → `before implementing`). Under the contract about the composition of the data such rows are not an independent family. 4 of 4 of arm B is a robustness to a paraphrase and not a generalisation.
- **By what exactly the unit distinguished the order, the experiment did not measure.** A lesser but reliable thing can be asserted: the controls gave 8 of 8, including the pair u1 `review code then implement change` and u5 `implement change then review code`, whose **set of words is literally identical and only the order differs**. If the representation were blind to the order, their vectors would match and both rows would get one answer; 8 of 8 excludes this. So the representation distinguishes the order by something. **By what exactly is not measured**, and I will not explain this by the properties of the tokenizer without a separate control.
- **On the check panel the order and the form of a word are not separated.** The rows e1 and e3 differ both in the order and in which verb has the ending `-ing`. Therefore 4 of 4 of arm B does not prove that the unit rests exactly on the order: it could have rested on the form of the word. These two explanations can be separated only by a separate panel, which the card did not assign.
- **The limit of a constant answer is weak.** Four rows and two routes give a limit of 2 of 4; it is exceeded by any arm that distinguishes two inputs, including arm A, which learned nothing.
- **The confidence is below the ordinary product threshold** on three rows of four; what this means for a real consumer was not checked here: the threshold was assigned as zero.
- **The other subcases of the card P39** (a common vocabulary of roots, an overlap of the training and the source, a permutation of the identifiers, the first 32 roots, new examples of E51A) **were not touched**. The second named consumer `E51BDynamicFlowMiniE2E` was not executed.
- **The difference in time between the arms must not be attributed to the factor:** the order of the stages is pinned (cold → arm A before the training → fit → controls → arm A → arm B → diagnostics → check of the ownership), and the first call of each path carries the one-time costs of the first execution. The peak of the working set of the process, 44 642 304 bytes, is a common one and is not attributed to the arms.
- **The ownership of the mutable value of the answer** is a confirmation of an already known open item that today's mending explicitly left open. This is not a finding of this experiment and not its work.

## The candidate change for Luba's decision

The main code does not change automatically. The measured state of affairs gives one candidate and two questions to the author of the card.

**The candidate.** The exact source method: `21.AgentInfrastructure/Logical/KnnLogicalUnit.cs`, the method `ExecuteAsync`, line 270: `bestExample.Output,`. The proposed shift: to close the ownership of the value of the answer in the same way as the ownership of the lists of features is closed today. The two neighbouring lines of the same call already give out their own copies, and the value does not. Why: today any calling code that has got an answer with a mutable value can change it on its side and thereby **silently rewrite the trained memory**; in this run it happened exactly so: the fingerprint of the memory changed from `c113bd36…` to `d82ba3c6…`, and the next answer to the same input became different without any training. What this will **not** give: not one per cent of accuracy on this panel. This is a protection of the trained memory and not a quality of the answer. A technical question that will have to be solved separately: the value has an arbitrary type `TOutput`, and a generic copy is not defined for it: either a contract of copying on the side of the type of the answer or giving out only immutable values is needed. Not checked before the transfer are: all the existing consumers of this block and the cost of copying on large values.

**The first question to the author of the card.** For the fifth time in a row the budget line does not provide for calls and lessons for the card's own obligatory controls. I ask for them to be allotted as a separate line.

**The second question to the author of the card.** The wording "to change the payload of u1 in a copy of the state without Train" literally cannot be executed after the mending of 29 October: the assigned mechanism has no copy of the state. I ask for the requirement to be rewritten as "to train a separate unit on a changed copy of the training data from the same empty memory" and to allot eight lessons for this. And separately: a panel of four rows with two routes is too weak, its limit of a constant answer is exceeded even by an arm that learned nothing; for the profile "the sequence of actions" a panel is needed where the order of the words changes and the form of the words does not.

## The comparison with the product snapshot and the pinning

The comparison was performed **three times**: by the executor at the first reading, by the launcher directly before the build and by the host of the experiment itself already inside the running process, before the first lesson.

- The head of the branch at the moment of the run: `ad96cf6acfcd49c4870e8cbe4940b7f5c187eb54`, the branch `codex/dpo-implementation`. At the first reading it was `8bcf05756e606a31f1baa460aaa88f4928958d3b`: **the head shifted during the preparation**, a second executor works in the repository in parallel. The content of all six pinned product files nevertheless matched the first reading **6 of 6**, they have no uncommitted edits, therefore there was no need to pin anew.
- The fingerprints: `KnnLogicalUnit.cs` `4d428a81…`, `LogicalContracts.cs` `6c8b7ffa…`, `BpeTokenizer.cs` `1d5dd808…`, `HnswIndex.cs` `9f812040…`, `E51ACodeContextPipeline.cs` `6fbfacdc…`, `E51BDynamicFlowMiniE2E.cs` `0ae7f832…`. The full values are `product-source-reconciliation.json` and `product-source-reconciliation-runtime.json`.
- Five files of six matched the snapshot of the design of the passport `6e58d068db4de36b82afff49fd8a8f98eba8eb9c`. Exactly one did not match, `KnnLogicalUnit.cs`, and this is expected: the snapshot of the design is older than today's mending. **The mended version was measured**, and it is exactly that version which is the subject of the experiment.
- The reference lines of the source code are written out by a text search, not hard-coded as line numbers: 14 lines, `product-source-pins.json`.
- The fingerprints of the experiment host's own files are taken after the encoding was put in order, before the build: `source-hashes.json`. Copied lines of product code 0.

## Execution

The build took 87.5 s, 0 errors, 29 warnings of other projects; the run 4.8 s; in all 92.3 s with limits of 600/900/1800 s. Exit code 0.

The encoding of the experiment host's own files is checked by a reading of the bytes **before the build**: five files, in all of them there are 0 carriage return characters and no byte order mark. All the raw files are written in UTF-8 without a byte order mark and only with LF from the first write.

A protection from an empty run is included in the working process itself: 15 calls to the mechanism, 27 presentations of the panel, 2 fits and 16 presentations of lessons were expected. On a mismatch or a zero the process would have returned code 9 and not zero. Actually everything matched, therefore the code is 0.

The means of launching and waiting was chosen from the catalogue of tools of the current environment before the command was issued: a synchronous launch of the shell with a waiting limit of 600 000 ms, which covers the assigned limits of the experiment; the command was issued once, the result was read in the same turn, no second process, no background observer and no polling by a timer were created.

No new launches were made for the sake of writing the report; all the numbers are taken from the saved raw files of this attempt. An independent check was not performed.
