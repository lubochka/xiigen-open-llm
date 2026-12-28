# The selection of lessons for a repeat counts three different examples as the same, and the selected order itself does not reach the training

Domain (the subject topic of the training): documentation on C#, an explanation of the sign of the result of an integer subtraction (the check profile D01).
Executor: Claude Opus 5 (`claude-opus-5`), the default session model, without switching.
Checker: the check was not performed. A separate independent checker was not assigned; a self-check is not an independent check.
execution_status: **COMPLETED**. Both arms went through the whole assigned chain to the end, exit code 0.
learning_validity: **INVALID_ZERO_TO_ZERO**: this is what the automatic classifier wrote in the [acceptance document](status.json). In substance it is more exact to say "the comparison at the measured consumer was not completed": there was a real training in the experiment (one step of supervised training, the weights changed), but at the measured unit, the step of preference training, both arms received 0 updates, and the panel of answers did not move from 1 of 4 even once. The unit and the raw data before/after: [the panel before any training](before.json), [the common preparation and the panel after it](shared-preparation.json), [both arms](arms.json), [the panels of the arms](after.json).
hypothesis_status: **OPEN**. The hypothesis "the short path of the selector changes which lessons and in which order reach the training" is not checked in a valid learning comparison, because not one arm reached the step of preference training. Something else is measured separately and firmly: the selector itself returned the same answer byte for byte in both arms.
Sources: the passport is the block of the primary experiment of the card "Replay reaches DPO and retrieval by different paths" (`docs/plans/replanning-possible-diffs/experimets/cards/P24-replay-selection.md`); the command is `pwsh -NoProfile -File .../P2401/Run-Experiment.ps1`; [counters](metrics.json), [the comparison of the sources with the design snapshot](source-snapshot-compare.json), [the fingerprints of the inputs](source-hashes.json), [the time of the build and of the run](timing.json); the actual snapshot of the repository is `2a8d9a0fbf`.

## The hypothesis

There is a short path in the product selector of repeat lessons: if there are no more candidates than are asked for, it does not compute their similarity to the request at all and gives out the list as it is. The statement being checked was: this short path changes which lessons and in which order reach a real step of preference training, and therefore it influences the result of the training.

## What was changed

One factor. In the product selector (`18.CapabilityTraining/ReplayFusionRanker.cs`, the method `Rank`, line 20 of the original) there is the condition

    if (string.IsNullOrWhiteSpace(compiledText) || manifests.Count <= topK)
        return manifests.Take(topK).ToArray();

**Arm A** is this very product method without a single edit. **Arm B** is an exact copy of the same method in the file of the experiment (`src/ReplayFusionRankerNoShortcut.cs`), where ONLY `|| manifests.Count <= topK` is removed, therefore the fused score is honestly computed for all three lessons. The weights of the score (vector 0.45, lexis 0.35, pattern 0.20), the resolution of ties by the creation time, the splitter of the text into roots and the lexical score BM25 are copied byte for byte. The copy had to be made because the auxiliary methods of the product selector are private and cannot be called separately; the experiment is forbidden to change the product file.

Nothing else differs between the arms: the same three lessons, the same input order, the same request, the same product replay mixer, the same pair materializer, the same trainer and the same start. Not one product check was switched off or bypassed; the list of the changes of the copy and the fingerprints of all 29 sources used lie in the [file of fingerprints](source-hashes.json).

## What it was checked on

The common trained start is from the set `h64-rms-row/v1`: a model with 256 characters of the vocabulary, a window of 64 characters, 64 hidden numbers, 1 layer, q/v adapters of rank 4. The fingerprint of the weights matched the passport (`8721dd57…`) before the first call of the model, the donor step counter of the optimizer 400 is read and continued.

Three repeat lessons and the request:

| Lesson | Text of the lesson | Right answer | Creation time | Origin |
|---|---|---|---|---|
| T2 | `C# result sign: 4-9 =` | `-` | the newest | the donor file of the set |
| T0 | `C# result sign: 5-5 =` | `0` | the middle one | created by the common preparation of this experiment |
| T1 | `C# result sign: 9-4 =` | `+` | the oldest | the donor file of the set |

The selection request is `C# result sign: 9-4 =`, that is, verbatim the text of lesson T1. The candidates come to the selector already sorted by the creation time in descending order, therefore the input order is T2, T0, T1, and the exact match T1 stands last. The current preference pair is `C# result sign: 8-3 =`, the preferred answer `+`, the rejected one `-`.

The panel is four requests (E1, T1, T2, T0) with the references `+`, `+`, `-`, `0`. The reference is computed independently from the request itself by an ordinary integer difference, is written to disk before the consumer appears and is read back already from the file ([reference](gold-oracle.json)).

The actual budget against the planned one: generations 16 of 16, evaluation passes 16 of 16, optimizer updates 1 of 3 (one step of supervised training; the arms have 0 each, because the step did not take place), presentations of pairs to the trainer 0 of 8, training forward passes 1 of 33, backward ones 1 of 17. Operations above the budget: 0, repeats of the run: 0.

## What was really trained

The common preparation is a real step of supervised training (`04.TrainingLoop/Trainer.cs`, the method `TrainSupervisedNextTokenStep`) on a separate copy of the common start: one lesson T0 as a whole (the request plus the answer `0`), a constant learning rate 0.001, weight 1, clipping of the gradient norm 1, decay 0, the donor moments are imported. Loss 2.80433, the step counter of the optimizer 400 → 401, the trainable weights changed (the fingerprints before and after are different). This is a real update with a real gradient and not a reading of a memory.

But the behaviour of the model did not change from this one step: the panel had 1 right answer of 4 before and 1 right answer of 4 after, all four answers are the same character by character. The only right answer is T1 (`+`), and it was right already before this experiment: this is a retention of an earlier acquired skill and not a new acquisition. Therefore the training transition is recorded here as a change of the state but not as an acquired behaviour.

The arms had no training at all: both received 0 updates (the analysis is below).

## What came out

### 1. The selector returned the same thing in both arms

| Indicator | Arm A (the short path is there) | Arm B (the short path is removed) | Matched |
|---|---|---|---|
| Selected lessons in order | T2, T0, T1 | T2, T0, T1 | yes |
| First selected lesson | T2 | T2 | yes |
| Returned set | {T0, T1, T2} | {T0, T1, T2} | yes |

The cause is visible in the expanded score of arm B ([comparison](comparison.json), the field `fused_scores`): all three lessons have one and the same fused score, **0.743471974837166**, the lexical part is 0.267062785249045, the vector one 1, the pattern 1. The splitter of the text into roots (`23.SemanticCompilerAdapter/TrainingVectorBuilder.cs`, the method `NormalizeRoots`) cuts the text by the expression "everything that is not a letter a–z" and throws out pieces shorter than two characters. Of all three lessons and of the request itself one and the same set of roots remains: `result`, `sign`. The digits, the character `#` and the character `-` disappear entirely. For this selector `9-4`, `4-9` and `5-5` are one and the same text.

The passport directly requires: the first selected lesson may differ only if the scores are different. The scores are not different, therefore the honest recomputation of arm B resolves a full tie exactly as the short path of arm A does, by the creation time in descending order. The match here is not a coincidence but a consequence of the construction of the score.

### 2. The order of the selection does not reach the training in principle

The product replay mixer (`18.CapabilityTraining/LogicalExperimentOptimizations.cs`, the method `BuildPreferences` of the class `AutonomousLearningReplayMixer`) received the selected list and did two actions with it, neither of which depends on the order of the selector: first it sorted the repeat lessons anew by the creation time in descending order, then it shuffled the whole list with a constant seed 42. The observed order at the output of the mixer is the same in both arms and no longer corresponds to the selector: T1, then repeats of the current pair mixed with T2 and T0.

After the common deduplication seam (the same in both arms) exactly 4 unique pairs remained in one and the same order: `9-4 → «+»`, `8-3 → «+»`, `4-9 → «-»`, `5-5 → «0»`. The fingerprint of the sequence of pairs matched byte for byte between the arms.

This means: even if the fused score distinguished the lessons, the order of the selector would still be erased before the training. The passport calls such an outcome a meaningful negative result, and it is confirmed by a measurement and not by a reasoning.

### 3. Not one arm reached the step of preference training

Both arms received one and the same refusal from the product admission: `DPO_EXACT_MATERIAL_CAPACITY_EXCEEDED`, "the exact material of the pair does not fit into the window of the model". The arithmetic of the refusal is computed before the first step and saved in the [capacity check](capacity-preflight.json):

| Pair | Characters of the request | Characters of the preferred answer | Characters of the rejected answer | Length of the sequence | Window of the model | Fits |
|---|---:|---:|---:|---:|---:|---|
| E1 (the current pair) | 21 | 1 | 1 | 22 | 64 | yes |
| T2 (a repeat lesson) | 21 | 1 | 48 | 69 | 64 | **no** |
| T0 (a repeat lesson) | 21 | 1 | 48 | 69 | 64 | **no** |
| T1 (a repeat lesson) | 21 | 1 | 48 | 69 | 64 | **no** |

The cause: the rejected side of a repeat lesson is built not by the experiment but by the product projection (`21.AgentInfrastructure/Logical/LogicalCapabilityTrainingPreferenceProjector.cs`, the method `BuildRejected`) from the unchanged template `Do not generate a capability for sub-phase {identifier}.` This template alone, without the identifier, takes 43 characters. With a window of 64 characters a repeat lesson can reach the training only when its request is shorter than 16 characters; the requests of this set take 21 characters. The admission checks the whole list at once, therefore the only fitting current pair did not pass either.

### 4. The summary table of the measurements

| Indicator, unit and scope | Before the training (S0) | After the common preparation (S1) | Arm A after | Arm B after | The change and its meaning |
|---|---:|---:|---:|---:|---|
| Right answers of the panel of 4 | 1 | 1 | 1 | 1 | The skill is neither acquired nor lost |
| Answer E1 (reference `+`) | `-` | `-` | `-` | `-` | Without a change |
| Answer T1 (reference `+`) | `+` | `+` | `+` | `+` | An earlier acquired skill is retained |
| Answer T2 (reference `-`) | `+` | `+` | `+` | `+` | Without a change |
| Answer T0 (reference `0`) | `-` | `-` | `-` | `-` | One supervised step did not flip the answer |
| Logarithmic probability of the reference for T0 | −7.68932 | −7.65056 | −7.65056 | −7.65056 | +0.03876 after the supervised step; the answer is the same |
| Optimizer updates | — | 1 | 0 | 0 | The preference step did not take place even once |
| Loss of the supervised step | — | 2.80433 | — | — | The only training step of the experiment |
| Step counter of the optimizer | 400 | 401 | 401 (without a change) | 401 (without a change) | The continuation of the donor took place |
| Fingerprint of the trainable weights after the arm | — | — | `facb3284…` | `facb3284…` | The same byte for byte |
| Did the final answers of the arms match | — | — | `-`,`+`,`+`,`-` | `-`,`+`,`+`,`-` | Completely |

The cost of the training transition of the arms is not measured: the step of preference training was not performed in either arm, therefore the arms have neither a step time, nor step allocations, nor a number of forward and backward passes. The general quantities of the run: the time inside the host 20 071.0 ms, the processor time 1 875 ms (a coarse quantum of 15.625 ms), the accumulated peak of the working set 64 131 072 bytes. The build 74.73 s, the run 26.69 s, 101.42 s in all with the limits 600 / 1200 / 1800 s. The layers of the model: 1 in all, the trainable arrays are only the q/v adapters. The levels of the architecture: the level of the logical unit of preference training is involved; the flow and the orchestrator did not take part.

## The gains and the deteriorations

There are no useful measured improvements of the quality of the answers: 1 of 4 before and 1 of 4 after, 0 cases acquired, 0 cases lost. Between the arms there is not a single difference, neither in the selection, nor in the set of pairs, nor in the weights, nor in the answers.

What the experiment does give that is useful after all is two exactly measured facts about the mechanism, each with its own numbers:

1. **The selector of repeat lessons is blind to numbers.** Three lessons with different examples (`9-4`, `4-9`, `5-5`) receive one and the same fused score 0.743471974837166, because only the roots `result` and `sign` remain of the text. This means that on data where exactly the number carries the meaning it is pointless to remove the short path: an honest recomputation gives the same full tie.
2. **The order of the selection is erased twice before the training.** The mixer re-sorts the lessons by the creation time and then shuffles the list with a constant seed. The selected order does not reach the consumer in any form.

The deteriorations next to it: the learning goal of the experiment stayed open; the step of preference training was not performed; one step of supervised training took place but did not change the behaviour, that is, the expense on it turned out to be without a visible effect on the panel.

## The limit of the conclusion and the candidate of a change

What the measurement proves. On the assigned set and the assigned common start the short path of the selector of repeat lessons changes neither the selected set, nor their order, nor the first lesson; the fused score of all three lessons is identically equal; the order of the selector is in any case erased by the mixer before the training; the product admission of the exact material of a pair rejects all three repeat lessons at a window of 64 characters, and it rejects them equally in both arms.

What the measurement does not prove and did not measure. It does not check the behaviour of the selector on texts that differ in words and not in numbers: there the scores can diverge, and the short path can matter. It does not measure the influence of the factor on the training, because there was no preference training in either arm: this is not "the factor does not influence" but "the influence could not be measured". It does not check long windows of the model: on a model with a window larger than 68 characters the repeat lessons would reach the step, and the comparison must be repeated anew. It does not measure the expenses of the factor: there was no step. A change of the first selected lesson is nowhere passed off as a gain of quality: the first lesson matched anyway. The transition 1 of 4 → 1 of 4 is not counted as training.

The comparison with the design snapshot named by the passport (`6e58d068db`): of the 26 product files used 24 matched, 2 diverged: `18.CapabilityTraining/LlmIngredientLogicalUnits.cs` and `04.TrainingLoop/Trainer.cs`. Both divergences are published edits in this same repository between the design snapshot and the actual snapshot `2a8d9a0fbf`; the edit of the supervised trainer moves the reading of the learning rate higher in the text of the method and adds a warm-up handling, and at the constant rate 0.001 and the zero warm-up of this experiment it does not change the behaviour. Both arms used exactly the same bytes, therefore the divergence does not influence the comparison of A and B.

The exact source methods and the proposed transfer candidates for Luba's decision (the main code is not changed automatically):

1. `23.SemanticCompilerAdapter/TrainingVectorBuilder.cs`, the method `NormalizeRoots` in conjunction with `18.CapabilityTraining/ReplayFusionRanker.cs`, the method `Tokenize`. Now the splitting goes by the expression `[^a-z]+` and throws out everything shorter than two characters, therefore numbers, the character `#` and operators disappear before the score. The candidate: to give the selector of lessons its own splitter that keeps numeric and single-character meaningful pieces, or to add a separate feature "the numeric composition of the request" to the fused score. Without this any tuning of the score itself is pointless on numeric data, and a full tie is resolved by the creation time.
2. `21.AgentInfrastructure/Logical/LogicalCapabilityTrainingPreferenceProjector.cs`, the method `BuildRejected`. The unchanged template of the rejected answer takes 43 characters plus the identifier, therefore on a small model a repeat lesson cannot reach the training with any identifier. The candidate: to make the length of the rejected text bounded from above and dependent on the window of the model, or to reject such a lesson earlier and with an understandable code "the repeat lesson does not fit into the window" and not with a general refusal of the whole batch.
3. `18.CapabilityTraining/LogicalExperimentOptimizations.cs`, the method `BuildPreferences`. It re-sorts the repeat lessons by the creation time and then shuffles the list with a constant seed 42, that is, it is guaranteed to lose the work of the selector. The candidate: if the order of the selection must matter, the mixer must keep it; if it must not, then the selector of the order is not needed, and it is worth reducing it to a choice of the set.

The raw data: [the fingerprints of the inputs and sources](source-hashes.json), [the comparison with the design snapshot](source-snapshot-compare.json), [the independent reference](gold-oracle.json), [the panel before any training](before.json), [the common preparation](shared-preparation.json), [the capacity check](capacity-preflight.json), [both arms](arms.json), [the panels of the arms](after.json), [the comparison of the arms and the expanded score](comparison.json), [counters](metrics.json), [limits of the conclusion](interpretation.json), [final status](status.json), [the run log](run.log), [time](timing.json).

## The clarification of 30 October 2026: the saved start is incomplete for a continuation in a new process

Added by the repair work that followed the audit (the tenth work in order, R10). Nothing above is rewritten; the trainings, forward and backward passes, weight updates and accesses to the model in this clarification are 0.

The report above calls the start after the common preparation common for both arms. **Inside one process this is true and stays in force:** both arms are built by one builder from the same bytes of the weights and from one and the same snapshot of the generator, and the match of the state signatures confirms this. Not a single figure of the comparison of the arms changes.

Only the limit of this statement is clarified. For a continuation of the training from the same place in a **new** process the bundle is incomplete. In the folder of the states lie two parts of the seven mandatory ones: the trained weights (320 620 bytes, 16 named arrays) and the moments of the optimizer with the step counter 401 (7 384 bytes, 4 named records). Both files are checked separately as a pointer and as contents: the contents are present, the fingerprints and sizes matched the promised ones, inside there are real data and not the text of a pointer.

The state of the random number generator is not on disk. Line 457 of the host of the experiment writes the weights into a file, line 459 the moments, and line 458 assembles a snapshot of the generator into a variable in memory that lives until line 577 and dies with the process. In the receipts only the one-way fingerprint `generator_state_sha256` remained; with it an already available candidate can be checked, but the bytes cannot be obtained. What is recorded is `persistent_bundle_incomplete: rng`. Also absent are the tokenizer of the text, the configuration with the map of the recipient, the state of the schedule and the linking description.

The check of a candidate was carried out and matched: the text of the snapshot of the original start with a single replacement of the position field 400 by 0 gives exactly the fingerprint recorded by the receipts. This is not a permission to substitute the original snapshot: its position is 400 and its fingerprint is different, and the restoration of the missing file is a separate limited work with its own acceptance, it is not assigned by this clarification. The historical training was not launched anew.

The full analysis: [the composition of the bundle of the saved state](persistent-state-bundle-audit-2026-10-30-src387013f5.md). The requirements for future creations of states: [the contract on the full bundle](../../../../../docs/plans/replanning-possible-diffs/fixes-based-on-experiments/101-persistent-state-bundle-contract-2026-10-30.md).
