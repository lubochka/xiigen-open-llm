# FIX-NKU — N-KU-01: take do-while into account when labelling C# lessons

<a id="implemented-20261209"></a>
## 9 December 2026: marked as implemented at the owner's instruction

Note of 09.12.2026 (the executor, at the owner's instruction). A loop with a postcondition is already recognized: in `12.SemanticCompiler/Prediction/FileActionKnn.cs` the loop presence flag also lists the loop with a postcondition `do { ... } while (...)` inside its enumeration of loop kinds, therefore a body with such a loop no longer gets the label "add a loop". Published by the commit `2d66e13ce8b6`. Why the architect did not take this card into work in the session of 9 December 2026 and went to look for another one: the mechanism already stands in the live code, therefore there is nothing to transfer; a new slice on this row would have given zero executable product lines, and the owner directly forbade passing off such a slice as a transfer. The former sections of the card are kept without edits and remain the history of their slices.

<!-- TRANSFER-AUDIT-2D66E13-20261123:START -->
## Up to date at 2d66e13 — ForEachVariableStatement is already taken into account; do not assign a new facade campaign

**2d66e13 closed the concrete omission of ForEachVariableStatement** in FileActionKnn.cs:231–243. Together with the earlier added DoStatement both known omissions of the teacher are repaired. The old order at the top to add this kind of node is no longer in force.

One new check DeconstructingForEachLoop_CountsAsAnExistingLoop_SoTheAddLoopLessonIsNotTaught calls the public labeller, expects ADD_METHOD and separately forbids ADD_LOOP. The expected value is written down from the source, not calculated by the labeller. The thirty coordinates, the priorities of the labels, receiver fact, k and distance did not change. The author's 7/7 and 1/1 are saved evidence, not a new run by the audit.

**The acceptance boundary:** a correct deterministic label, the writing of the label into the memory and the outcome of the vote are three separate statements. The new check proves the first; the existing link with the training facade is read from the code, a separate new facade fit was not performed. Do not bring back a mandatory min4 fit for the sake of closing this row: the current minimal acceptance is accepted in its area. At the next change of the facade itself use its existing small set, without a repetition of N-KU.

**Strengthening of the neighbouring 24:** check the concrete Roslyn SyntaxKind of the variants of an operator in the same teacher; a common parse does not check the semantics of the label. Do not hide the historical loss of the needed advice 1/1→0/1 behind the aggregate 1/4→3/4 and do not rewrite it without a new observation.

[The detailed audit and the continuation queue](https://github.com/lubochka/xiigen-planning/blob/llm_plan3/llm%20mvp/design%20to%20code%20session/replanning/possibleDifs/2026-11-23-transfer-audit-379247a/07-series-continuation-label-audit.ru.md).
<!-- TRANSFER-AUDIT-2D66E13-20261123:END -->


<!-- AUDIT-379247A-20261123:START -->
## The current remainder at 379247a — the deconstructing foreach

Checked on 23 November 2026 at `379247ae373068942008c797998dbac88211fc70`. The addition of `DoStatement` is done in `3260982` and is present in the current code. The statement below about the absence of this branch relates to the old slice; do not repeat the completed repair. Its closing does not mean a general improvement of the KNN accuracy.

**A new static finding; a native run was not performed.** In `12.SemanticCompiler/Prediction/FileActionKnn.cs:222–229` ForEachStatement, ForStatement, WhileStatement, DoStatement are listed, but `SyntaxKind.ForEachVariableStatement` is absent. This node represents a foreach with deconstruction. Example: `class C { void F((int,int)[] xs) { foreach (var (a,b) in xs) { } } }`. The array gives hasCollection=true; there is no earlier member-access null-check; the loop is not recognized, and branch 232 gives out ADD_LOOP. This is a neighbouring omission of the teacher of labels, and not a regression of the added do.

The label really reaches the training: `12.SemanticCompiler/SemanticCompilerFacade.cs:247–287` passes DescribeLesson(root).Label into TrainWithReceiverFacts. The minimal repair is to add one SyntaxKind to the former condition. Preserve the dimension of the feature vector, the priority of the labels, receiver fact, k and distance.

**Sufficient acceptance:** one new deconstructing source in the existing minimal set, that is three former lessons plus the new one, because the ordinary facade does not train on a number smaller than 4. Check the correct label and its passing through this same training entry. Do not repeat the common N-KU experiment, do not build a new training panel, do not promise an improvement of the recognition of all cases on the strength of one correction of a label.

The neighbouring card 24 reuses one tree; this saves the parse, but does not guarantee the completeness of the kinds of nodes. For the next edit of this kind list exactly the Roslyn SyntaxKind, including the variants of one language operator; use one distinguishing example jointly, without a second parsing and a repeated training.
<!-- AUDIT-379247A-20261123:END -->


**Q62 · The common switch-on is held.** In the working feature hasLoop, for, foreach and while are listed. The branch that determines the label for do is not connected in the common mode by this transfer. This is a separate work from Q19 in the same file.

In the historical plan `FileActionDoWhileLearningTests.cs` are proposed. At the slice `269916f26d1` these files are not in Git. The neighbouring current check is in [ExperimentsV2Tests.cs](<../../../../Tests/ExperimentsV2Tests.cs>). Until the limitation of the card is lifted, new tests under this proposal are not assigned.

**A good example for the acceptance.** Name separately the correctness of the training label and the lost target case, reconcile the concrete Roslyn SyntaxKind. **A bad example.** To state only the growth 1/4 → 3/4 or to consider that the commit on Q19 in the same source changed all labels. [The analysis of the source experiment and of the history](<audits/2026-11-15/additional-16-transfer-audit.md#follow-q62>).

<!-- transfer-entry-reload -->
**Entry point for the executor.** [Q62](01-registry.md#work-fix-nku). For the common switch-on the measured limitation of this row is in force. The return to the work follows the condition recorded for its domain. Before every transfer and after a restoration of the context, read the agent files, the assigned skills, Luba's corrected list, the current index and the card again in full. [How to apply what was read to this work](03-test-and-execution-contract.md#read-and-apply) · [What to take now](01-registry.md#executor-next).

## Clarification of the admission by the indicators — 3 November 2026

**FIX-NKU: Do not admit the common transfer.** It entered by the overall accuracy; the gain was reached by losing the only positive loop control.

- Accuracy: After the training 1/4 → 3/4 (+50 p.p.).
- Useful result: False advice to add a loop 3 → 0.
- Price and limitations: The really needed loop is recognized 1/1 → 0/1 (−100 p.p.).
- [The full comparison and the status of the code](C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/01-registry.md#benefit-fix-nku).

This conclusion relates to the named IDs, and not to all mechanisms of the document. The old text of the plan and of the experiment is kept as evidence, but its general status "for transfer / permitted" does not override this clarification. The nearest action is an analysis of the already saved data and of the concrete regression; new training, a repetition of PRIMARY and a switch of the product default are not assigned by this addition. For a separate logical repair name the violated contract and preserve the negative controls, and do not transfer the whole experiment under the word "bugfix".


<!-- EXECUTOR-CONTEXT-120:START -->
## The mandatory entry into the chosen transfer or owner section

[Contract 120](120-executor-context-and-test-repair-contract-2026-11-02.md) is mandatory: before a new audit/assignment read freshly and in full local/canonical AGENTS, CLAUDE, the 12 main skills and the additional experiment-design/test-integrity by role; restore truncations. The model is the default one without an override. This entry does not permit a run and does not change the data, budget, commands or the queue.

**Area:** this entry relates to each FIX/TEST/R/RF/C chosen below and to its own acceptance, and does not turn the whole file into one order. Do not reopen the already accepted parts; first reconcile the current source and the saved receipts of exactly the chosen owner.

**Applicable risks COMPILER/LEARN:** Reconcile the assigned level of the compiler: the input features, the target packing and the ordinary consumer are not interchangeable. A negative/positive witness is taken from this card's own corpus; do not promise the copied distances/accuracy for the native path without parity. If Compile is called, take into account its real nested Grammar/Ngram Train. Keep the assigned lesson/RowId and before→factor→after against the independent gold; margin/hash/update do not replace the correct answer. The positive control holds the earlier correct answer, the negative one shows a lost/unacquired row; gained/lost TRAIN and EXAM separately.

**What is expected from the test.** Use the data of this ID and the ordinary path named in its current row. The initial evidence is preserved. Open the additional diagnostics from the former plan at a concrete divergence. For a training result write down what was before the lesson and what came after. Call a technical check of a format or of a route exactly that.

**The check by the executor.** Build the affected project and perform the assigned small scenario on your own build. State the called method, the input and the actual result. For trained behaviour compare the meaning of the answer and of the chosen receiver. For a resource measure the named value over the same call. If the check fails, save the input, the expectation and the error. The executor can repair a defect of the test by an independent criterion and repeat this check. A fingerprint is needed when the provenance of a file or of a build is analysed. Wait for the started check to finish. Then move on by the current queue. The right to perform the transfer is determined by the assignment in force.
<!-- EXECUTOR-CONTEXT-120:END -->


<!-- BEGIN audit-91-applicability -->
## Addition of 28.10: the actual output and the provenance of the readings

Check the reading of exactly the memory changed by the assigned Train, with real keys and payload up to the consumer and after the restore. The lawful kNN retrieval is preserved; it is forbidden to substitute the gold/the archive oracle for the current search in the trained memory. A separate PASS of the structure or a constant counter does not prove this consumer or new updates.

For FIX-NKU the initial data, the doses, the model, the domain area and the oracle of the owner are preserved. This is an addressed condition of a future acceptance, not evidence of an already passed check and not a new run. The source of the error and the exact repairs are in [91/92](92-positive-transfer-followup-plan-2026-10-28.md).
<!-- END audit-91-applicability -->


<!-- BEGIN audit-84-applicability -->
## Clarification of the execution by the audit P02/P08/P09

Save the row-by-row outcomes and the independent gold of the chosen domain together with the final share. The same overall accuracy can hide the loss of a former lesson and an accidental gain of another row; a change of scorer/support does not by itself prove training. For this card confirm the assigned Train and the reading of its result by a real consumer; strengthen the existing check with the saved learned state instead of duplicating an artificial test.

Applicability: FIX-NKU. The ground and the addressed checks are in [plan 85](85-reporting-sampling-cache-repair-plan-2026-10-27.md) and [the common contract 03](03-test-and-execution-contract.md). This is a strengthening of the setup, not a statement about the presence of a defect in every given source and not a new run. The initial experiment/budget/admission status are preserved; a continuation of a missed stage uses the same trained state; a new independent program must contain the assigned real training. On STOP/NEXT, follow the direct instruction of the user; do not continue the former task.
<!-- END audit-84-applicability -->


<!-- BEGIN audit-87-applicability -->
## Acceptance and the state of training: the audit of 28 October

The panel must preserve the exact set of unique RowId, Kind and gold. The counterexample of P05: [T1,T2]→[T1,T1] has the same size, but hides a lost lesson. The counterexample of P11: 2/4→2/4 hides an E1 gain and an E2 loss; count the constant-answer baseline separately. 1→0 after real training remains a valid regression. A shift of the weights does not by itself qualify the result, PARTIAL and a zero assigned Train do not close the training goal.

Applicability: FIX-NKU. The control of the report: the exact panel, a real training stage, a terminal completion and the performed mandatory checks are separate fields; the success of one axis does not equal the overall admission. The requirements of [plan 88](88-gradient-warmup-transfer-repair-plan-2026-10-28.md) are added to the original recipe, do not change the historical results and do not assign a repetition of the training. The checks of a saved receipt use the raw of the already performed training; a new independent program must contain the assigned Train. If a new call of the model is needed, first assign the full budget explicitly, and do not hide it in the diagnostics. This is a preventive applicability, not an established defect of every given source. STOP/NEXT and the waiting for the original process handle from the card are preserved.
<!-- END audit-87-applicability -->

**The check of the saved useful answer, 27 October 2026.** The decrease of wrong advice about a loop, 3→0, is evaluated together with the loss of the really needed advice about a loop, 1→0; the success 3/4 does not permit a common default labeler without this limitation. The correction of a training label does not automatically fall under the exception for diagnostic errors. In the assigned panel of four rows check one by one do-while and the case that needs a loop: a constant "a loop is not needed" does not pass the oracle, although it corrects three rows. The readout goes from the actual PredictedFileAction through Compile; the output of ActionLabelGenerator itself is not separately counted as acquisition. An additional fit or an invented Save/Load for this memory are not assigned.

21 October 2026. **A plan of the candidate, without a permission for implementation or launch.** The ground is the completed N-KU-01; the new contribution of this document is a transfer through the current consumer and tests with training examples. The candidate itself is already recorded in [required-changes](../required-changes.md#n-ku-01). The current order and the decision about the launch are in [the registry](01-registry.md); the rules of the check are in [the common contract](03-test-and-execution-contract.md).

## What has to change for the user

When a file already walks through an array with a do-while loop, the labeller must not teach the memory the advice "add a loop". We repair the recognition of an already existing loop in the teacher of labels. The memory will go on learning on labelled files and choosing the advice by the vote of the neighbours.

This is a limited success in C# programming. After four lessons the false advice to add a loop on three tasks disappeared: **3/3 → 0/3**; the total of right ones became **1/4 → 3/4**. At the same time on the fourth task, where a loop is really needed, the right advice is lost: **1/1 → 0/1**. The candidate is useful by the first axis, but the result does not prove a general recognition of the needed edits. After the training both arms gave out one label on all four tasks; the influence of the majority of the labels is not hidden.

The evidence: [raw A](https://github.com/lubochka/llm_mvp_core/blob/4f35cb71b3db482bfe7ebe611c652c78d89d5db1/docs/plans/replanning-possible-diffs/experimets/results/2026-10-20/N-KU-01/arm-A.json), [raw B](https://github.com/lubochka/llm_mvp_core/blob/4f35cb71b3db482bfe7ebe611c652c78d89d5db1/docs/plans/replanning-possible-diffs/experimets/results/2026-10-20/N-KU-01/arm-B.json), [the gold set in advance](../experimets/results/2026-10-20/N-KU-01/gold.json), [the report](../experimets/results/2026-10-20/N-KU-01/report.md). `comparison.json` at the checked commit is an LFS pointer; the numbers here are reconciled with the full arm JSON and the gold, not with the text of the pointer.

## The exact place of the transfer and the limit of the mechanism

The slice of the sources: `4f35cb71b3db482bfe7ebe611c652c78d89d5db1`.

In [ActionLabelGenerator.Label](https://github.com/lubochka/llm_mvp_core/blob/4f35cb71b3db482bfe7ebe611c652c78d89d5db1/12.SemanticCompiler/Prediction/FileActionKnn.cs#L41-L55) the check `hasLoop` ends with the condition `node.Kind() == SyntaxKind.WhileStatement`. Add `SyntaxKind.DoStatement` to this same disjunction. Leave the rest of the priority of the labels: the absence of a null-check has the former priority, then the absence of a loop, then the extraction of a method and the general advice. The control Git blob of the file: `ef7a88a3c4c2540569b9ce6f204d8e4750875501`.

Why this influences the training: [SemanticCompilerFacade.TrainFileActionKnn](https://github.com/lubochka/llm_mvp_core/blob/4f35cb71b3db482bfe7ebe611c652c78d89d5db1/12.SemanticCompiler/SemanticCompilerFacade.cs#L193-L203) really calculates the label for every lesson and calls `FileActionKnnPredictor.Train`. Its trainable state is the list `(float[] Features, int Label)`; `Train` replaces the whole list, and [Predict](https://github.com/lubochka/llm_mvp_core/blob/4f35cb71b3db482bfe7ebe611c652c78d89d5db1/12.SemanticCompiler/Prediction/FileActionKnn.cs#L121-L141) votes by three neighbours. [Compile](https://github.com/lubochka/llm_mvp_core/blob/4f35cb71b3db482bfe7ebe611c652c78d89d5db1/12.SemanticCompiler/SemanticCompilerFacade.cs#L153-L172) puts this answer into `CompilationResult.PredictedFileAction`; [guard](https://github.com/lubochka/llm_mvp_core/blob/4f35cb71b3db482bfe7ebe611c652c78d89d5db1/12.SemanticCompiler/SemanticCompilerFacade.cs#L326-L333) admits it only with `UseFileActionKnn`, C# and four saved rows.

```mermaid
classDiagram
  class CSharpLessons
  class ActionLabelGenerator
  class FileActionKnnPredictor
  class SemanticCompilerFacade
  CSharpLessons --> ActionLabelGenerator : features and label
  ActionLabelGenerator --> FileActionKnnPredictor : training of the memory
  SemanticCompilerFacade --> FileActionKnnPredictor : advice for a new file
```

The labelling and the extraction of the AST features are deterministic; the table of examples is trainable. This is not a neural LoRA, not a DPO optimizer and not a proof of a trained routing of domains. Moreover, `SemanticCompilerFacade.ClassifyDomain` now uses a keyword fast-path; this path must not be presented as a trained e2e router. The common routing is covered by a separate plan of the package.

**This edit does not include** a change of `TargetKinds`, of the dimension 30, of the distance, of k=3, of the rules of an empty memory, of the enabling flag, of persistence and of the priorities of the other labels. Adding do-while to the feature vector could have repaired the loss of KQ4, but this experiment did not measure such a result. It must not be included along the way.

## The training data and the check before/after

The only initial set is [inputs.json](../experimets/results/2026-10-20/N-KU-01/inputs.json): K1–K4, four C# files for TRAIN; KQ1–KQ4, four other functions for EXAM. [gold.json](../experimets/results/2026-10-20/N-KU-01/gold.json) contains an independent rule: for KQ1–KQ3 an existing advice different from `ADD_LOOP` is needed, for KQ4 it is `ADD_LOOP`; null is never the right answer. Do not calculate the gold by a call of the corrected `Label`.

In the future implementation of the test copy these two files without changing the examples into `Tests/Fixtures/ExperimentFixes/v1/NKU01/inputs.json` and `gold.json`, include them in the output of the test project as data. Preserve the original IDs and the control Git blobs `1adacaa762add5943a13458ae9860844aeaf09bf` and `e6ec509c68054df3c6a65cb6302f24f18b5ea136` in a comment of the test fixture. The copying and the check of the content are needed for a causal comparison of the training set, they are not a separate experiment.

The memory of N-KU-01 has no measured file checkpoint API. Therefore for this minimal test one preparation with four lessons in a separate instance is admissible. Do not invent a saved almost trained model and do not add persistence as a part of the edit. For a repeated reading use the same prepared instance; the common contract of fixtures is [02](02-learning-state-and-fixtures.md).

## The test plan and the work with possible failures

At this stage the tests **were not started**. Listed below are the existing checks and the expected way of adapting them, and not claimed results of a run.

| Check | What to do |
|---|---|
| `Tests/ExperimentsV2Tests.cs`: `ActionLabelGenerator_CollectionParamNoLoop_ReturnsAddLoop`, `ActionLabelGenerator_MemberAccessNoNullCheck_ReturnsAddNullCheck`, `ActionLabelGenerator_FeatureVector_HasCorrectLength` | Preserve the expected values: the absence of a loop still gives `ADD_LOOP`, the null-check priority does not change, the dimension remains 30. A failure here is a regression of the implementation, not a reason to change the expectation. |
| `FileActionKnnPredictor_PredictsMajorityOnHomogeneousTraining` in the same file | Preserve as a check of the vote. It does not prove the distinguishing of C# tasks. |
| `Tests/E13E14FeatureFlagTests.cs`: `UseFileActionKnnFalseAlwaysLeavesPredictedFileActionNull`, `UseFileActionKnnTrueWithUntrainedPredictorSkipsSilently` | Preserve the guard. Before the training the fallback `ADD_METHOD` must not be counted as an acquired skill. |
| `UseFileActionKnnTrueWithTrainedPredictorProducesKnownLabel` in the same file | Preserve the smoke check; supplement it with the new experimental test below. `Assert.Contains(label, Labels)` is too weak to check the repair. |

The existing tests can be read in [ExperimentsV2Tests](https://github.com/lubochka/llm_mvp_core/blob/4f35cb71b3db482bfe7ebe611c652c78d89d5db1/Tests/ExperimentsV2Tests.cs#L776-L897) and [E13E14FeatureFlagTests](https://github.com/lubochka/llm_mvp_core/blob/4f35cb71b3db482bfe7ebe611c652c78d89d5db1/Tests/E13E14FeatureFlagTests.cs#L88-L147).

The new file is `Tests/FileActionDoWhileLearningTests.cs`:

1. `Label_ExistingDoWhile_IsNotMissingLoop`: K1/K2 get `ADD_METHOD`; K4 stays `ADD_LOOP`. This is a low-level test of the writer of lessons, not a replacement of training.
2. `Learning_FourLessons_RemoveFalseLoopAdvice_WithRecordedCounterexample`: an empty `SemanticCompilerFacade` with `UseFileActionKnn=true`, `UseRegexPreprocessor=false`; four `Compile` before the training, one `TrainFileActionKnn` on K1–K4, four `Compile` after. Check the absence of an advice before the training and the writing of the four training labels. After the training write down the four actual `PredictedFileAction` and compare each with the initial labelling. For KQ4 the right one remains `ADD_LOOP`. If the new snapshot gave this advice, count it as right.
3. `Facade_DisabledOrUntrained_DoesNotPretendToLearn`: the checks of the existing guard cover the negative control. An additional large set is not needed here.

The second test checks the transfer of the experimental effect into the current facade, and does not call only `Label` for the exam. The full `Compile` was not started in the source experiment: its result here is a future check, not a historical fact. If the effect does not reproduce through this path, do not get around it with a test substitution of the answer; write down the difference caller/preprocessing and leave the transfer unconfirmed.

The order of the future actions: fix the fixture → add the new training test and see its semantic failure on the old `hasLoop` → enter one `DoStatement` → perform the same test → check the named old tests. Changing an expected value is admissible only where it directly asserted the absence of do-while; the correction of the other failures must preserve the former contract. First the source of the failure, then the minimal edit, not a mechanical rewrite of the snapshot.

The assigned command from the root `C:/Projects/llm_mvp_core` after a separate permission for the implementation:

```powershell
dotnet test Tests/LlmFromScratch.Tests.csproj -c Release --filter "FullyQualifiedName~FileActionDoWhileLearningTests|FullyQualifiedName~E13E14FeatureFlagTests|FullyQualifiedName~ActionLabelGenerator|FullyQualifiedName~FileActionKnnPredictor_PredictsMajorityOnHomogeneousTraining" --logger "trx;LogFileName=FIX-NKU.trx" --results-directory artifacts/fbe/FIX-NKU/attempt-0001/tests
```

Expectation: the new check of the effect and the existing guards pass; for KQ4 the expected advice and the observed answer are given separately. This is not a permission to switch on the mechanism for all domains or to change the KQ4 gold. The decision about the rollout of the candidate takes the loss of KQ4 into account separately from the successful metric.

## The instruction for the executor and the report

The executor uses the model of the current session by default and writes down its actual name. The mandatory skills: `docs/skills/architect-behavior-classifier-SKILL.md`, `phase-planning-SKILL.md`, `plan-review-SKILL.md`, `generated-code-review-SKILL.md`, `prompt-patch-authoring-SKILL.md`, `human-readable-architecture-audit-SKILL.md`, `human-communication-GLOSSARY.md`; the exact paths of the others are relative to `docs/skills/`. New DPO are not needed here. At a separate order of generation an external open Chinese model creates the DPO; the choice and the evaluation of the quality are performed by CODEX with `astra 6 ultracode`, with an actual receipt, without an invented attestation.

The report in Russian: what was changed; 4 TRAIN/4 EXAM; the real rows before/after, the number of false pieces of advice and the actual answer to KQ4 (in the source experiment false-loop 3→0, KQ4 1→0); the number of lessons and of the memory; what is checked in the facade; which tests were really started. Do not delete and do not overwrite the old results and experiments. Any measured improvement of a useful indicator is a success of exactly this indicator and domain; a growth of the total accuracy is not obligatory, deteriorations are shown next to it. A check without the participation of training does not replace this report; 0→0 and an unprepared memory do not close the training goal.

**STOP/NEXT:** a direct "stop" or the assignment of the next ID immediately ends the actions of the former card. One must not first finish its report, an edit of a test, a commit or a cleanup; it is admissible to state briefly the already confirmed state. It is forbidden to continue the old experiment instead of moving on, to go on writing the former files after NEXT, to repeat a consumed entry or to delete results for the sake of a repetition. The next ID is taken only from [the registry](01-registry.md), a single order ends with END. Wait for a live process with the regular wait/resume of the same handle under [the contract](03-test-and-execution-contract.md); do not end the turn with the words "I am waiting", do not replace the waiting with fast polling and a repeated launch.

> Note of 22 November 2026 (the executor): **what is changed**: into the list of the kinds
> of a loop inside the decision about the label of a lesson
> (`12.SemanticCompiler/Prediction/FileActionKnn.cs`, lines 222–229) a
> fourth kind is added, the loop with a postcondition (the Roslyn node kind `SyntaxKind.DoStatement`);
> nothing else is changed in the product. **How the feature takes part in the training**:
> only through the training LABEL: the feature "there is a loop in the method" is read in one
> condition "takes a collection and there is no loop" (line 230) and gives out the label
> "add a loop" (line 232); it is not part of the feature vector, because
> the loop with a postcondition is not in the frozen list of thirty kinds of syntax
> (lines 342–359), and the key for narrowing the candidates, "the information about the receiver" (lines
> 189–191), does not read it. Therefore neither the composition of the feature vector nor the key
> was changed by the edit. **What about the former records**: saved learned records do not
> exist: the memory is two lists in main memory, which both entries
> of the training replace entirely (lines 388 and 415), it has no file snapshot, as
> is also recorded above in this card; the only labels written to disk are the six
> historical lessons of the single-parse set (`Khc01`), and in none of them is there a loop
> with a postcondition, therefore not one recorded label flipped.
> **The boundary "a loop in the method"** stayed the former one: it is the whole subtree of the body of the method
> (line 222), and a local function is not considered a separate method (line 114);
> the nested cases are checked: a loop with a postcondition inside a branching, inside
> a local function and inside an anonymous function is considered a loop of this method.
> **Which existing checks were run**: 26 of 26 are green, by addressed
> method filters, without a class filter and without a run of the whole project:
> the checks of the labeller and of the predictor in the set of the second-generation experiments (7),
> the guards of the flag and of the facade in the set of the file label flag (6), the separate channel
> of the static field (2), the narrowing of the null reference label (10) and the single parse with
> the preservation of the pair "features and label" over six historical lessons (1). The new
> checks are six, in `Tests/FileActionDoWhileLearningTests.cs`; added to them are four
> breakages within the bounds of the changed place, each turned red exactly where it should.
> **The recorded number** "the really needed loop is recognized 1/1 → 0/1" is accepted
> by the owner on 22 November 2026 as a fact and a defect to be closed; it was not
> measured again by this work. Evidence: `artifacts/fbe/FIX-NKU/q62-do-while-label/`.

> Note of 23.11.2026 (the executor): **what is changed**: into the list of the kinds
> of a loop inside the decision about the label of a lesson
> (`12.SemanticCompiler/Prediction/FileActionKnn.cs`, lines 231–243 after
> the edit) a fifth kind is added: the second spelling of the loop over a collection, where the element
> is taken apart right in the header of the loop: `foreach (var (a, b) in items)`,
> the node kind `SyntaxKind.ForEachVariableStatement`. Nothing else is changed in the
> product. **This is the only place of the live code where the presence of a loop is determined**:
> every file that names the kinds of a loop of the language was checked, and the other places solve
> another task: the compressing dictionary translates the node into the common sign "traversal"
> (`12.SemanticCompiler/Compression/SemanticTokenizerPipeline.cs`, lines
> 243–245), the shortener of the names of node kinds gives a short name for the bag of features
> of a method (`12.SemanticCompiler/Prediction/MethodKnn.cs`, lines 221–223),
> the determiners of the role of a node in the tree give out the number of the role
> (`12.SemanticCompiler/Prediction/StructuralKnn.cs`, lines 274–279;
> `22.AgentAlgorithms/Context/AstRelevanceRanker.cs`, lines 274–281;
> `22.AgentAlgorithms/Context/AstPackedContextBuilder.cs`, lines 90–92), and
> the loop optimizer looks for loops in order to rewrite them
> (`13.CodeOptimizer/Passes/LoopOptimizer.cs`, lines 30–110). Not one of them
> answers the question "is there a loop in this method", and they are not a part of giving out
> the training label, therefore the edit was not carried over into them.
> **Why this was a hole**: the second spelling has its own separate node kind, and
> the former check "a loop over a collection" did not recognize it: a method that already walks
> through a collection was read as "there is no loop" and got into the memory the knowingly false label
> "add a loop". The static finding of the upper block of this card is confirmed
> by a run, and not only by reading.
> **How it is proved**: one new check in the current file of the checks of the kinds
> of a loop (`Tests/FileActionDoWhileLearningTests.cs`, proof 7,
> `DeconstructingForEachLoop_CountsAsAnExistingLoop_SoTheAddLoopLessonIsNotTaught`).
> The run of the set before the edit: 6 discovered, 6 passed, 0 failed. After the edit:
> 7 discovered, 7 passed, 0 failed: exactly one new one. A separate run by
> the exact name found exactly 1 check, and it passed. **The sensitivity by removing
> the edit**: with the completely rebuilt solution without the added node kind this
> check turned red with "expected 3 (ADD_METHOD), actual 1 (ADD_LOOP)" and
> printed the observation "label 1 (ADD_LOOP)", that is, it reproduced exactly
> the false lesson. The bytes are returned bit for bit, the fingerprint by the SHA-256 algorithm matched
> (`8BF63CEA9F6558A13A7FB0E72A5149B508B5CC3B72E71753CE3443BCC69E8AA9`), the time of
> modification is updated, the solution is rebuilt anew without reusing
> the former build.
> **What is NOT affected**: the frozen list of thirty kinds of syntax in
> the feature vector (lines 356–373 after the edit) does not contain the second spelling of the loop
> either before or after the edit, therefore not one coordinate of the vector
> shifted; the priority of the labels, the information about the receiver, the number of neighbours and the distance
> are left as they were. The reuse of one parse tree from the neighbouring
> single-parse card did not change: the edit stands inside the common decision about
> the label, therefore both entries of the labeller get it without a second parse.
> **Limits**: the build of the solution gave 0 errors; 268 warnings against 267 without
> the edit: the added line gives exactly one warning of the former class
> "better to use `IsKind` instead of comparing the node kind", because the card
> prescribes adding to the same disjunction in its former style. This work did not
> measure any experiment again, did not train the memory, did not touch the training sets and does not
> promise an improvement of the recognition of the other cases. The number recorded by the owner,
> "the really needed loop is recognized 1/1 → 0/1", was not measured again by this work.
> Evidence: `artifacts/fbe/FIX-NKU/q10-foreach-variable/`.
