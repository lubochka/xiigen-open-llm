# FIX-KHC — one syntax tree for the preparation of a FileAction kNN lesson

<!-- TRANSFER-AUDIT-2D66E13-20261123:START -->
## Current at 2d66e13 — The common parse and the foreach correction are done within different boundaries

The reuse of one tree had already been transferred; 2d66e13 separately corrected the label for ForEachVariableStatement in the common DescribeLesson. Do not implement anew either the common parse or this node.

**Alignment with card 10:** the new test is one check of the public labeller. It does not add facade training and does not prove a concrete k=3 vote. The former proposal of min4 is not a remaining mandatory task of this pass. At the next assigned change of the facade its minimal existing set can at the same time check the delivery of the label, without a second panel.

**Strengthening:** note separately "one tree was used", "the expected label is right", "this label is written to the recipient", "the actual answer was read". Do not declare the absence of the last check a breakage of the already corrected labeller. Derive the expected label from the concrete source; a helper that is called by the product must not itself be the only oracle.

[The detailed audit and the continuation queue](https://github.com/lubochka/xiigen-planning/blob/llm_plan3/llm%20mvp/design%20to%20code%20session/replanning/possibleDifs/2026-11-23-transfer-audit-379247a/07-series-continuation-label-audit.ru.md).
<!-- TRANSFER-AUDIT-2D66E13-20261123:END -->


<!-- AUDIT-379247A-20261123:START -->
## Clarification of the current transfer at 379247a — one tree and the right label

The audit of 23 November 2026: `SemanticCompilerFacade.TrainFileActionKnn:247–287` already parses one source once and passes one tree into DescribeLesson/FeatureVector. Do not repeat this transfer. The reuse of the tree does not prove the completeness of the semantic labels.

In the current `FileActionKnn.cs:222–229`, `ForEachVariableStatement` is not recognized; the detailed static counterexample and the minimal repair are written in the upper block of [card 10](10-nku-do-while-label.md). The common source for the features and the label does not correct this false ADD_LOOP automatically.

When performing this remainder, preserve the single Parse, the former feature vector and the priority of the labels. Use the same one new source together with the three former ones in the minimal set of card 10: the facade requires at least 4. A separate run of KH-COST-01, a new harness for counting Parse and an additional corpus are not required. Take the status "shared parse is done" and the status "the kind of loop is labelled correctly" into account separately. A new runtime PASS is not claimed in this audit.
<!-- AUDIT-379247A-20261123:END -->


### Q40. Which rows reached the training in the facade

**A good example.** In the working facade the features and the label receive one syntax root. The test calls the training and reads the six saved pairs. Among the six 30-dimensional vectors only two are different. All saved coordinates are finite. In `e3125f109c1` the comparison explicitly rejects NaN and infinity on both sides before the check of the tolerance. The facade discards empty sources and calls `Train` only with four or more remaining rows. One source through this entry point will not change the table. For this card there are already six suitable rows. [The threshold of the training call in the facade](../../../../12.SemanticCompiler/SemanticCompilerFacade.cs) · [The recipient and the features](../../../../12.SemanticCompiler/Prediction/FileActionKnn.cs) · [The comparison of the coordinates](../../../../Tests/FileActionPreparationLearningTests.cs).

**A bad example.** To carry 4/4 over from the experiment to the ordinary compilation path. Two of the four sources stopped before the classifier, and the test of the facade does not call the prediction at all. Before this edit NaN in Math.Max led to a false success. The saved results show a failure on the same substitution after the edit and a success after the restoration of the original values. [Five archived checks](../../../../artifacts/fbe/Q40-COORDINATE-FINITENESS/attempt-0001/runs). [The observation on four sources](../../../../artifacts/fbe/FIX-KHC/attempt-0001/production-chain-and-route-verdict.md).

### Q40. How to tell a transfer from a copy of the executor of the experiment

In `213f0c9b05` the KHC harness in project 35 was changed. In `07dfcbe36af`, `FileActionKnn` and its consumer in the compiler facade were changed. **A good example.** Trace that the features and the target label of one row use the result of one parse of C# in the working path. **A bad example.** To count the transfer into the facade by the publication date of the harness, or to assign a test of classification accuracy as the proof of the reuse of the parse. [The working code](../../../../12.SemanticCompiler/Prediction/FileActionKnn.cs) · [The audit of the transition between the commits](audits/2026-11-15/four-week-transfer-audit.md).

### What the accepted transfer confirms · 15 November

**A good example.** For the accepted part of Q40 parse a real C# file once and trace that the features and the label of the same row reached the lesson through the facade. If a user path is assigned, name the code that calls it and trace one record received from there to the regular consumer. So far it is the facade that is accepted in the registry.

**A bad example.** To feed a ready label directly to the table and to call the green test of the facade a working user ability. For this boundary an additional panel of the quality of the answer model is not needed.

<!-- transfer-entry-reload -->
**Entry point for the executor.** [Q40](01-registry.md#work-fix-khc). For the accepted part the boundary of applicability is kept. Open an extension of it only by a separate assignment. Before every transfer and after a restoration of the context, read again completely the agent files, the assigned skills, the corrected list of Luba, the current index and the card. [How to apply what was read to this work](03-test-and-execution-contract.md#read-and-apply) · [What to take now](01-registry.md#executor-next).

<!-- EXECUTOR-CONTEXT-120:START -->
## The mandatory entry into the chosen transfer or owner section

[Contract 120](120-executor-context-and-test-repair-contract-2026-11-02.md) is mandatory: before a new audit/assignment read freshly and in full local/canonical AGENTS, CLAUDE, the 12 main skills and the additional experiment-design/test-integrity by role; restore truncations. The model is the default one without an override. This entry does not permit a run and does not change the data, budget, commands or the queue.

**Area:** this entry relates to each FIX/TEST/R/RF/C chosen below and to its own acceptance, and does not turn the whole file into one order. Do not reopen the already accepted parts; first reconcile the current source and the saved receipts of exactly the chosen owner.

**Applicable risks COMPILER:** Reconcile the assigned level of the compiler: the input features, the target packing and the ordinary consumer are not interchangeable. A negative/positive witness is taken from this card's own corpus; do not promise the copied distances/accuracy to the native path without parity. If Compile is called, take into account its real nested Grammar/Ngram Train.

**What is expected from the test.** Use the data of this ID and the ordinary path named in its current row. The initial evidence is preserved. Open the additional diagnostics from the former plan at a concrete divergence. For a training result write down what was before the lesson and what came after. Call a technical check of a format or of a route exactly that.

**The check by the executor.** Build the affected project and perform the assigned small scenario on your own build. State the called method, the input and the actual result. For trained behaviour compare the meaning of the answer and of the chosen receiver. For a resource measure the named value over the same call. If the check fails, save the input, the expectation and the error. The executor can repair a defect of the test by an independent criterion and repeat this check. A fingerprint is needed when the provenance of a file or of a build is analysed. Wait for the started check to finish. Then move on by the current queue. The right to perform the transfer is determined by the assignment in force.
<!-- EXECUTOR-CONTEXT-120:END -->


<!-- BEGIN audit-91-applicability -->
## Addition of 28.10: the actual output and the provenance of the readings

For a resource transfer compare the actual native operations on the same trained state and in an equal window. Managed allocations, peak and CPU differ; the warm-up/drift are shown by blocks. P08 demonstrated a useful gold-mass effect at allocations+155.65%: the presence of a quality gain and of the code in the product does not cancel the HOLD on memory. The constant of a counter is not an observation.

For FIX-KHC the original data, the doses, the model, the domain area and the oracle of the owner are kept. This is an addressed condition of a future acceptance, not evidence of an already passed check and not a new run. The source of the error and the exact repairs are in [91/92](92-positive-transfer-followup-plan-2026-10-28.md).
<!-- END audit-91-applicability -->


<!-- BEGIN audit-84-applicability -->
## Clarification of the execution by the audit P02/P08/P09

The cost relates to an exactly named window. The counterexample P09: the difference of the allocations of four arm windows divided by 4 includes the creation of the inputs/cache/receipts and is not the constant cost of one Forward. For this optimization state the size of the work, the warmup, what is inside/outside the counters, and an equal harness of A/B; do not pin down exact bytes by one such average. Check the existing tests and supplement them with a learned fixture, do not declare them absent on the basis of one report.

Applicability: FIX-KHC. The ground and the addressed checks are in [plan85](85-reporting-sampling-cache-repair-plan-2026-10-27.md), [the common contract 03](03-test-and-execution-contract.md). This is a strengthening of the setup, not a statement about the presence of a defect in every given source and not a new run. The initial experiment/budget/admission status are preserved; a continuation of a missed stage uses the same trained state, a new independent program must contain the assigned real training. At STOP/NEXT follow the direct instruction of the user, do not continue the former task.
<!-- END audit-84-applicability -->


<!-- BEGIN audit-87-applicability -->
## Acceptance and the state of training: the audit of 28 October

The full resource budget must include the mandatory diagnostic calls and the failed attempts, with separate units model/layer and optimizer-call/effective-update. The counterexample P11: 40 model Forward of the main part +19 control ones =59; 8 optimizer calls give only 4 changes of the weights. Oracle/FD, declared mandatory, must influence the acceptance of the result and not only be output into the JSON. Confirm the equality to the old algorithm by an independent check, not by a comment in the source.

Applicability: FIX-KHC. The control of the report: the exact panel, a real training stage, a terminal completion and the performed mandatory checks are separate fields; the success of one axis does not equal the overall admission. The requirements from [plan88](88-gradient-warmup-transfer-repair-plan-2026-10-28.md) are added to the initial recipe, do not change the historical results and do not assign a repetition of the training. The checks of a saved receipt use the raw of the already performed training; a new independent program must contain the assigned Train. If a new call of the model is needed, first assign the full budget explicitly, and do not hide it in the diagnostics. This is a preventive applicability, not an established defect of every given source. STOP/NEXT and the waiting for the initial process handle from the card are preserved.
<!-- END audit-87-applicability -->

22 October 2026. **A plan of the transfer of a candidate, without performing the correction and without a new launch of the experiment.** The ground is KH-COST-01. The checked snapshot: [`213f0c9b0568384632ab6bb5a67c57d6f17b3df9`](https://github.com/lubochka/llm_mvp_core/commit/213f0c9b0568384632ab6bb5a67c57d6f17b3df9). The order is [the single registry](01-registry.md); the common rules are [03](03-test-and-execution-contract.md).

Before the baseline A perform [the common native build precondition 02§10](02-learning-state-and-fixtures.md#native-build-prerequisite): exclude the archived Rp01Micro source from 35 only if it has actually got into Compile, keep the same build setup of A/B and check the origin of the types used. This is a plan of a limited repair of the build with 0 training; it was not executed in this session.

## 1. The measured result and the limit of the conclusion

The topic of the training is **programming**, the profile is advice on the next edit in C#. The recipient is `FileActionKnnPredictor`, the trainable state is six pairs "30 AST features, the label of the action". The proposed edit reduces the work in the preparation of this memory. This is not a change of DPO, of LoRA or of the selection of the subject domain.

| Indicator | A: two parses of a training row | B: one common tree | Conclusion |
|---|---:|---:|---|
| Right answers before → after fit | 0/4 → 4/4 | 0/4 → 4/4 | The skill is acquired in both arms; the accuracy did not grow between A/B |
| Two families: with a loop / without a loop | 2/2 and 2/2 after | 2/2 and 2/2 after | A constant label would have given only 2/4 |
| Preparation + Train, bytes allocated | 5 014 352 | 4 975 976 | **−38 376 bytes, about −0.765%** |
| Preparation + Train, wall time | 188.4739 ms | 148.9066 ms | −39.5673 ms; an observation of one launch |
| CPU for the same scope | 140.625 ms | 156.250 ms | **+15.625 ms**, one step of the counter |
| Peak working set of the whole process | 39 653 376 bytes | 39 596 032 bytes | −57 344 bytes; this is not the peak of the training stage itself |
| Prepared rows | 6 labels and 180 float coordinates | the same values | The saved labels and float32 values match |
| Answers after fit | ADD_METHOD, ADD_METHOD, ADD_LOOP, ADD_LOOP | the same | The concrete training result is preserved |

The primary sources: [raw A](https://github.com/lubochka/llm_mvp_core/blob/213f0c9b0568384632ab6bb5a67c57d6f17b3df9/experiments-v2/RP01-MICRO/KHC/results/arm-A.json), [raw B](https://github.com/lubochka/llm_mvp_core/blob/213f0c9b0568384632ab6bb5a67c57d6f17b3df9/experiments-v2/RP01-MICRO/KHC/results/arm-B.json), [the report](../experimets/results/2026-10-20/KH-COST-01/report.md), [the actual runner](https://github.com/lubochka/llm_mvp_core/blob/213f0c9b0568384632ab6bb5a67c57d6f17b3df9/experiments-v2/RP01-MICRO/KHC/Program.cs).

Any measured improvement of a useful indicator counts as a success on this indicator and profile; a growth of accuracy is not obligatory. Therefore the decrease of the allocations with a preserved non-zero training is a ground for the candidate. The CPU regression and the absence of repeats remain next to it. One A/B, the order A then B, without a warm-up: a stable speed-up of the whole training or an independent structural generalization is not proven. KQ1/KQ2 and KQ3/KQ4 are different texts, but the same two structural families; four tasks are not declared four independent structures.

`parseSitesExpectedFromSource=12/6` is a conclusion from the code, **not a measured Roslyn counter**. It must not be put into a report as instrumentally measured 12/6 calls.

## 2. Why this is a new addition

[required-changes](../required-changes.md#kh-cost-01) already contains a brief candidate and the numbers. In the existing plans 10–23 there is no transfer of the common tree into the real `TrainFileActionKnn`, no native learning regression of it and no reconciliation with FIX-NKU. This document adds exactly them.

[FIX-NKU](10-nku-do-while-label.md) changes the training **label** of do-while. FIX-KHC changes only the **repeated parse**. These are different factors. Do not include `DoStatement` in the KHC edit, do not change the list of the features, k, distance, the priority of the labels or the admission threshold. If FIX-NKU is already accepted and introduced separately, keep it in both compared variants and record the actual source SHA; the historical KHC numbers remain historical. The KHC set uses `for`, not `do-while`.

## 3. The exact edit and the real recipient

The checked files of the product:

1. [`12.SemanticCompiler/Prediction/FileActionKnn.cs`](https://github.com/lubochka/llm_mvp_core/blob/213f0c9b0568384632ab6bb5a67c57d6f17b3df9/12.SemanticCompiler/Prediction/FileActionKnn.cs#L11-L104). Add `using Microsoft.CodeAnalysis;` and the public overloads `Label(SyntaxNode root)` and `FeatureVector(SyntaxNode root)`. Move into them the existing bodies after `ParseText(...).GetRoot()` without a change of semantics. The string methods are kept and delegate, each with its former `ParseText(source).GetRoot()`.
2. [`12.SemanticCompiler/SemanticCompilerFacade.cs`](https://github.com/lubochka/llm_mvp_core/blob/213f0c9b0568384632ab6bb5a67c57d6f17b3df9/12.SemanticCompiler/SemanticCompilerFacade.cs#L193-L203). Only in `TrainFileActionKnn`, after the existing filter of empty strings, parse each source once, then pass **one and the same root** to both overloads. Leave the original order Features → Label and the condition `examples.Length >= 4`.

The planned form of the fragment:

```csharp
.Select(source =>
{
    var root = CSharpSyntaxTree.ParseText(source).GetRoot();
    return (Features: ActionLabelGenerator.FeatureVector(root),
            Label: ActionLabelGenerator.Label(root));
})
```

This is an example of a future edit, not code already introduced. The new contract of the root overloads is a passed immutable tree of the same source with the same parser options. The body must not parse the text anew or mutate the tree. Do not introduce a global AST-cache: the tree lives only during the preparation of one row and is not saved in the kNN memory. For the existing string calls, including `Label((string)null!)`, the former route of processing is kept; the new overloads are not a reason to change the old errors or the processing of an empty text.

The connection with the training and with the output of the result is checked directly:

`TrainFileActionKnn → prepared Features/Label → FileActionKnnPredictor.Train → _train → Predict → SemanticCompilerFacade.PredictFileAction → CompilationResult.PredictedFileAction`.

`Train` really replaces the saved table; `Predict` votes by the three nearest examples. The reader is called through [Compile](https://github.com/lubochka/llm_mvp_core/blob/213f0c9b0568384632ab6bb5a67c57d6f17b3df9/12.SemanticCompiler/SemanticCompilerFacade.cs#L153-L172), and [guard](https://github.com/lubochka/llm_mvp_core/blob/213f0c9b0568384632ab6bb5a67c57d6f17b3df9/12.SemanticCompiler/SemanticCompilerFacade.cs#L326-L333) requires C#, `UseFileActionKnn=true` and at least four rows of memory. The replacement of two parses by one is located **before the real training**, and the answer being checked is taken **after it**. The presence of a new overload by itself is not a learning test.

The labelling of the lessons and the extraction of the AST are deterministic; the prediction uses the trained table. These roles are shown separately. `ClassifyDomain` in this facade uses the keyword path, therefore a successful `Compile` is not called a proof of a trained selection of the domain. The other calls of the parser in `Compile`, structural/method KNN and other projects are not covered by this experiment and are not optimized along the way.

## 4. The fixed data, the state and the addresses

The only source is the fields `inputs.train`, `inputs.exam`, `prepared`, `answers` in raw A/B above. Before the transfer check that the inputs of the two arms match. The future files of the test set:

- `Tests/Fixtures/ExperimentFixes/v1/Khc01/train.json` — exactly K1–K6 and their `source` from raw A, the order is preserved;
- `Tests/Fixtures/ExperimentFixes/v1/Khc01/exam.json` — exactly KQ1–KQ4, the source and the independent gold from raw A;
- `Tests/Fixtures/ExperimentFixes/v1/Khc01/historical-prepared.json` — the six original labels/vectors, for the comparison of the state;
- `Tests/Fixtures/ExperimentFixes/v1/Khc01/manifest.json` — the original commit, the paths, the SHA-256 of the real original bytes and the purpose of the fields; the EXAM gold is available only to the scorer.

These are **planned** new files. Do not turn the published results into a mutable working directory. The original runner had a mismatch of the paths of the card/command: the raw lies in `experiments-v2/RP01-MICRO/KHC/results`, the reports in `docs/plans/replanning-possible-diffs/experimets/results/2026-10-20/KH-COST-01`. The future executor uses exactly these addresses and does not look for an alternative.

TRAIN is one topic, two permitted groups of one task: K1–K3 with `for`, K4–K6 without a loop. EXAM is new names/numbers in the same two families. Gold: KQ1/KQ2 = ADD_METHOD, KQ3/KQ4 = ADD_LOOP. It is forbidden to compute the gold through `Label(examSource)`, to hint the expected label to the learner or to add a third topic. The constant baselines of both labels equal 2/4, a refusal equals 0/4.

`FileActionKnnPredictor` and this facade have **no checked checkpoint API**; the neural H512 donor is not applicable to them. Here exactly a minimal cold acquisition is permitted: the preparation of six rows and one Train per instance. A repeated training is needed for the measured transition of the preparation; loading a ready table would have excluded the factor itself from the experiment. All subsequent assertions read one immutable receipt and the already prepared instance of their side, they do not train it anew. The saved `historical-prepared.json` is the expected table and not a pretended native checkpoint. Do not add production persistence for the sake of this edit and do not call a repeated `Train(savedRows)` a cold restoration without training.

## 5. The original plan of the check and the actual acceptance of Q40

The acceptance is published in `07dfcbe36af`. In the current test `SharedParse_PreservesPreparedPairsThroughFacade` the facade receives six sources, and the check reads six vectors and their labels from the trained table. This check distinguishes a change of the lesson material. Below, the original plan is kept for a comparison with the experiment. [The current test](../../../../Tests/FileActionPreparationLearningTests.cs) · [How the table is read](../../../../Tests/ExperimentFixes/FileActionPreparationFixture.cs).

The main test `SharedParse_LearnsBothFamiliesThroughFacade` gets the mode A/B only for the caption of the report, **not for the selection of another algorithm inside the learner**. First perform it once with the native code before the edit; then the same test once with the native code after the edit. Each process creates a new facade with `UseFileActionKnn=true`, `UseRegexPreprocessor=false`, `UseMethodKnn=false`, `UseStructuralKnn=false`. The flags are fixed identically and remove the influence of the optional neighbouring predictors; `Compile` remains real.

**The accompanying Compile path is taken into account explicitly.** It calls `RememberCompiledSource → EnsureGrammarMaskFilter → GrammarMaskFilter.Train → NgramPredictor.Train` even with the method/structural flags switched off. In the main A/B this is 16 updates of the E05 table for 16 Compile, outside the measured interval; a separate E05 result is not evaluated. The EXAM inputs get into E05's own accumulator, but not into `_fileActionKnn._train`: before fit the FileAction TrainingSize must remain 0, and after it 6. According to [GrammarMaskFilter.cs](https://github.com/lubochka/llm_mvp_core/blob/213f0c9b0568384632ab6bb5a67c57d6f17b3df9/12.SemanticCompiler/Prediction/GrammarMaskFilter.cs#L16-L32) and the checked facade these states are separate. The side grammar updates must not be presented as a training of FileAction on EXAM, nor may their output be used as its answer. The new test observes exactly the FileAction table through a test-only fixture; the existing reflection approach to `_fileActionKnn` in E13E14FeatureFlagTests is permissible for checking the size, not for replacing the state.

Per side: four `Compile(KQ)` before fit → one `TrainFileActionKnn(K1…K6)` → the same four `Compile(KQ)` after. The meter covers only the preparation + fit in `TrainFileActionKnn`; the serialization, the readout and the build are outside it. Record wall, CPU, `GC.GetAllocatedBytesForCurrentThread` and the peak of the process with a separate caption. A separate warm-up and retries until a beautiful number are not assigned. The first four native Compile naturally initialize Roslyn/E05, therefore they must not be declared a zero prehistory, and an exact repetition of the historical cold wall time must not be promised; A and B get the same prehistory.

In the original plan 4/4 was expected from the ordinary `Compile`. In the experiment the answers were obtained through its own call of the classifier. In the transfer two sources stopped before it, and for the two that reached it the reference matched. The requirement of 4/4 is removed from the acceptance of the facade. The preservation of the preparation is checked on the presented rows. [How the four requests went](../../../../artifacts/fbe/FIX-KHC/attempt-0001/before-compile-outcomes.md).

The main A/B of FileAction: **2 fit, 12 presentations of training rows, 6 unique TRAIN, 16 Compile (8 before + 8 after)**. Zero neural/DPO/SFT updates, zero external calls. The assertions of the training and of the resources share these two receipts and do not launch two more A/B.

**The order of adding the code of the tests:** before A create only `SharedParse_LearnsBothFamiliesThroughFacade` and the helper that use the already existing APIs. Add and compile the method `RootOverloads_PreserveTrainingLabelsAndFloat32Features` and all references of the helper to the new SyntaxNode overloads only after the product overload patch and the completion of the main B. Otherwise even a filtered baseline A will not build because of the absent API. Then this separate contract test compares the six string results with the root results by bitwise float32 and the original labels. It has **0 Train and 0 Compile**; it is responsible for the material that is passed into the real learner. A few boundary values, an empty text and a syntactically incomplete C#, check the former string contract; they are not counted as additional learning results.

The paths of the new receipts: `artifacts/fbe/FIX-KHC/attempt-0001/A/learning.json`, `B/learning.json`, `comparison.json`; the test logs: `A/tests/`, `B/tests/`, `contracts/tests/`. The test fixture uses `XIIGEN_FBE_KHC_ARM=A|B`, checks the absence of a ready terminal result and writes only its assigned file through CreateNew. An existing folder is a reason to read its status, not to delete it and not to launch a completed side again. The comparison is created once after the two terminal receipts; the source SHA and the build identity of each native arm are recorded separately.

After the transfer **do not require the exact historical time or the percentage of the saving from a unit test**. The functional assertions check the preserved training/material. The new allocations/wall/CPU are reported separately for the same scopes: the absence of a reproduced saving forbids declaring it proven in the new native consumer, but does not permit hiding the historical local success. The new measurement is not repeated automatically.

## 6. The tests and the analysis of the failures in the original plan

Fresh failures were not measured now. The tests named below were found in the code and were not launched in this document session.

| Existing test | Decision after the transfer |
|---|---|
| `Tests/ExperimentsV2Tests.cs`: `ActionLabelGenerator_MemberAccessNoNullCheck_ReturnsAddNullCheck`, `ActionLabelGenerator_CollectionParamNoLoop_ReturnsAddLoop`, `ActionLabelGenerator_SmallClass_ReturnsAddMethod` | Keep the expected. KHC does not change the meaning of the labels; correct a failure in the transfer of overload/body, and do not change the oracle |
| In the same place: `ActionLabelGenerator_FeatureVector_HasCorrectLength`, `ActionLabelGenerator_FeatureVector_IsNormalised`, `ActionLabelGenerator_LabelIsDeterministic` | Keep the dimension 30 and the values. Add the bitwise string/root parity above; do not weaken it to a check of the length alone |
| `Tests/E13E14FeatureFlagTests.cs`: `UseFileActionKnnFalseAlwaysLeavesPredictedFileActionNull`, `UseFileActionKnnTrueWithUntrainedPredictorSkipsSilently` | Keep the disabled/untrained guard, do not change null to a fallback ADD_METHOD |
| In the same place: `TrainFileActionKnnPopulatesTheFacadePredictor`, `UseFileActionKnnTrueWithTrainedPredictorProducesKnownLabel` | Keep smoke/TrainingSize. For the accepted boundary the saved pairs in the trained table are checked in addition |
| `FileActionKnnPredictor_PredictsMajorityOnHomogeneousTraining` | Keep the voting. Do not pass off a one-class example as distinguishing two families |

If a test requires the number of parse calls 2 per row, this is an expectation of internal superfluous work: change only such an expectation to 1 and keep the learning oracle. No such assertion was found in the existing tests that were checked. If the problem is a mismatch of the `SyntaxNode` type/namespace, correct the signature/using, do not connect the experimental copy to the product. A conflict with an already selected FIX-NKU is resolved by moving its active body into the root overload with the separate do-while test preserved; the two edits are not merged into one historical factor.

The addressed compatibility command before and after the change from `C:/Projects/llm_mvp_core`:

```powershell
dotnet test Tests/LlmFromScratch.Tests.csproj -c Release --filter "(FullyQualifiedName~LlmFromScratch.Tests.E13E14FeatureFlagTests&FullyQualifiedName~FileActionKnn)|(FullyQualifiedName~LlmFromScratch.Tests.E13E14FeatureFlagTests&FullyQualifiedName~ActionLabelGenerator)|(FullyQualifiedName~LlmFromScratch.Tests.E13E14Tests.ActionLabelGenerator_)|FullyQualifiedName=LlmFromScratch.Tests.E13E14Tests.FileActionKnnPredictor_PredictsMajorityOnHomogeneousTraining" --logger "trx;LogFileName=compatibility.trx" --results-directory artifacts/fbe/FIX-KHC/attempt-0001/A/tests
```

After the transfer replace only `A/tests` by `B/tests`. On the checked snapshot this filter selects 13 Facts: six in E13E14FeatureFlagTests, six ActionLabelGenerator_ and one homogeneous test in E13E14Tests. It contains three fit: two native facades of five rows each and one homogeneous predictor on six rows, **3 fit / 16 presentations per pass**. Two compatibility passes add 6 fit / 32 presentations separately from the main A/B; the total assigned budget of exactly FileAction is **8 fit / 44 presentations**, without neural training. In compatibility there are 3 more Compile per pass, consequently together with the main A/B there are 22 Compile and 22 side E05 Train/Ngram Train. These expenses are counted separately from FileAction and outside the resource interval `TrainFileActionKnn`; the wording "8 trainings in total" without this reservation is forbidden. If the test discovery has changed since the original snapshot, record the exact IDs and the new expense before the launch; do not hide it in the main A/B and do not extend the selection.

The main new test after its implementation, before the product patch for A and after the patch for B:

```powershell
$env:XIIGEN_FBE_KHC_ARM = 'A'
dotnet test Tests/LlmFromScratch.Tests.csproj -c Release --filter "FullyQualifiedName~FileActionPreparationLearningTests.SharedParse_LearnsBothFamiliesThroughFacade" --logger "trx;LogFileName=learning.trx" --results-directory artifacts/fbe/FIX-KHC/attempt-0001/A/tests
```

For B: the same name of the test, the value `B`, the output `B/tests`. The separate root-overload contract after the edit: the filter `FullyQualifiedName~FileActionPreparationLearningTests.RootOverloads_PreserveTrainingLabelsAndFloat32Features`, the output `contracts/tests`. The filters of the new classes must not be launched before the tests are created, and a zero discovery must not be counted as PASS. Not one of these commands was performed now.

## 7. The connection with the prompt and the domain

The main check of KHC ends with the real `CompilationResult.PredictedFileAction` for a C# source. The common trainable path "prompt → topic → receiver" remains [FIX-E2E](20-prompt-domain-e2e.md). KHC does not create a new domain selector, does not select a route by a C# keyword and does not switch `UseFileActionKnn` on for all users.

With a separately selected joint integration, a check is added to the existing E2E receipts that there is no call of `TrainFileActionKnn` and there are no changes of the file-action memory in the unselected translation/orchestration/Wiki handlers; **0 new Train and 0 new requests**. This is a check of the isolation of an already trained result, not a new successful training of the router. A positive prompt→C#-action endpoint/FlowRef is not proven by this experiment and is not added to the FIX-E2E catalogue automatically. For the selected C# consumer a local positive through Compile is set here; the result of the common routing must not be replaced by this local test.

## 8. The ready assignment to the executor

```text
The current task after the assignment: transfer only FIX-KHC and check its native training path.
The model: the actual model of the current session by default, without an override.
Before A perform 02§10: the native build input/assembly check and only the assigned Compile Remove if necessary.
The build precondition is the same for A/B; do not change the archives and their own hosts.
Read: AGENTS.md, CLAUDE.md; docs/skills/architect-behavior-classifier-SKILL.md,
phase-planning-SKILL.md, plan-review-SKILL.md, code-examination-SKILL.md,
generated-code-review-SKILL.md, test-integrity-SKILL.md, prompt-patch-authoring-SKILL.md,
human-readable-architecture-audit-SKILL.md, human-communication-GLOSSARY.md;
then 01/02/03/24 of this package and the exact raw KHC.
The permitted algorithm diff: only FileActionKnn.cs and TrainFileActionKnn in SemanticCompilerFacade.cs;
in addition only the common build prerequisite02§10 is permitted, if it is still necessary.
Tests/data/outputs: the exact files of sections 4–6; ordinary project references.
WRONG: change the labels, k, the parser settings or call Label on EXAM for the sake of a right answer.
CORRECT: one root for Features and Label, the former semantics, an independent gold, a real Train→Compile.
Conflicts: keep the already accepted FIX-NKU in both arms; do not introduce it as a part of KHC.
Not the task: to repeat the consumed KH-COST-01, to train H512, to build a new router, to mend the whole solution.
The report in Russian: the exact 0/4→4/4, both families, constant2/4, the prepared parity,
allocations/wall/CPU/peak with the deteriorations, the native consumer, the existing failures and the reasons for their correction,
the actual budget, source/build/fixture hashes and the files of the result. The success of each useful axis is kept.
Zero right answers before and after must not be counted as a learning success; stop this check without selecting new lessons.
One process means one handle; wait by the regular wait/resume until the terminal in the same turn per 03.
Do not end the turn with the words "I am waiting", do not poll the same tool endlessly and do not duplicate the launch.
STOP/NEXT immediately stops the actions of the former card: do not finish writing its report, code, tests, commit or cleanup.
Do not delete and do not overwrite old experiments/results. The next ID is only from 01 or from a direct instruction of the user.
```

The current document is a candidate and an exact plan of the tests. The implementation, the new measurements of the native consumer and the decision about switching on follow only after the user has assigned this transfer.

> Note of 23.11.2026 (executor): **what is done on the remainder of the upper block**:
> to the enumeration of the kinds of a loop inside the common decision about the label of a lesson
> (`12.SemanticCompiler/Prediction/FileActionKnn.cs`, lines 231–243 after
> the edit) the second spelling of a loop over a collection was added, where the element is taken apart
> into parts right in the header, `foreach (var (a, b) in items)`, the node kind
> `SyntaxKind.ForEachVariableStatement`. The single parse of the source is preserved:
> the edit stands inside the common decision about the label, which works on an already
> parsed tree, therefore both the string entry of the labeller and the entry by a ready
> tree get it without a second parse. The enumeration of the thirty kinds of syntax
> in the feature vector, the priority of the labels, the information about the receiver, the number of neighbours and
> the distance did not change.
> **The two statuses are taken into account separately, as the upper block requires.** The status "the single
> parse is done" remains the former one: it was accepted earlier, this work did not
> repeat it and did not measure it again. The status "the kind of loop is labelled correctly" is advanced
> by this work, and only for the second spelling of a loop over a collection.
> **How it is proved**: one new check in the current file of the checks of the kinds
> of a loop (`Tests/FileActionDoWhileLearningTests.cs`, proof 7). The set before
> the edit: 6 discovered, 6 passed, 0 failed; after the edit: 7 discovered, 7 passed,
> 0 failed. A separate run by the exact name: exactly 1 check was found, it passed.
> The sensitivity: on the completely rebuilt solution without the added node kind
> the check turned red with "expected 3 (ADD_METHOD), actual 1 (ADD_LOOP)";
> the bytes are returned bit for bit with a match of the SHA-256 fingerprint and a repeated full
> rebuild. The build of the solution: 0 errors.
> **The honest limit of this work.** The upper block proposed to feed the new source
> together with the three former ones in a minimal set of four rows through the facade;
> such a training check through the facade was NOT added here: the live instruction of the owner
> for this transfer directly limited the coverage to one new check and no more.
> Therefore the passing of the corrected label exactly through the facade on the new source
> remains unchecked; the current check of the writer of lessons of the same file
> (proof 5) reads the trained table on five former lessons, and the new
> source is not in it. A separate run of the parse cost, a new harness
> for counting the parses and an additional corpus were not performed and were not required.
> Evidence: `artifacts/fbe/FIX-NKU/q10-foreach-variable/`.
