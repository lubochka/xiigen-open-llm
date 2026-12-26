# 37. Pin the learning of the next node from the structural context of C#

### Q46. The correction of the panel test is accepted on 15 November

In commit 58d55397459 the mandatory predictions of the 16 nodes of AST01 and the shares 12/16, 7/16 were removed. On a small tree the test compares the written label with the ID of the next node. A substitution of the right answer passed 5/5, a deliberate corruption of the writing of the label gave 4/5, the clean version gave 5/5. [The archived run of the corruption](../../../../artifacts/fbe/Q46-AST-PANEL-UNPIN/attempt-0001/tests/run-03-mutation-pair-label.trx).

**A bad example.** The narrow profile of AST01 gave 192 on the first node with gold 16. A correction of the answer to 16 must be admissible. Keep 192, 12/16 and 7/16 in the original sheets of the experiment; in the product test they now serve as observations. [The test of the answers](../../../../Tests/ExperimentFixes/StructuralAstAnswerPanelTests.cs) · [The existing test of the cache](../../../../Tests/StructuralSiblingCacheTests.cs) · [The original sheet of the narrow profile](../../../../experiments-v2/RP01-MICRO/AST01/results/attempt-0001/nB/predictions.json).


### What the answer of the trained unit is checked for · 15 November

**A good example.** For the assigned pair feed the contexts from `probe + 7` and `7 + probe` into `PredictFromNode` after `TrainFromSource`. The expected kinds of the next node are `NumericLiteralExpression` and `ReturnStatement`. They are set by the labelling of the exam. The input of the model ends at the checked node. Write down both of its predictions.

**A bad example.** To extract the right next node from the tree and return it instead of calling the unit, or to compare only the two saved sheets A/B. The first way will check the traversal of the syntax tree, the second the consistency of the files. Both will stay green without a new prediction.

**What was already observed in AST01.** On the same 16 nodes the narrow profile improved from 0 to 12 right ones, the wide one from 0 to 7. After the training the wide profile predicted IdentifierName in 10/16 cases, although the reference requires it only in 3/16. Even on this small panel both the learning and the skew by class are visible. [The narrow profile](../../../../experiments-v2/RP01-MICRO/AST01/results/attempt-0001/nB/predictions.json) · [The wide profile](../../../../experiments-v2/RP01-MICRO/AST01/results/attempt-0001/wB/predictions.json).

<!-- transfer-entry-reload -->
**Entry point for the executor.** [Q46](01-registry.md#work-test-sk). This is a separate task to check the training. The product executor takes it only when assigned to this row. To check the structure of C# compare the answers on `probe + 7` and `7 + probe`. The labelling of these queries contains NumericLiteralExpression and ReturnStatement. Save the actual answers separately from the labelling. For the acceptance of the mechanism check the forming of the training pair from the tree. Use the training trees given below. Before every transfer and after a restoration of the context, read the agent files, the assigned skills, Luba's corrected list, the current index and the card again in full. [How to apply what was read to this work](03-test-and-execution-contract.md#read-and-apply) · [What to take now](01-registry.md#executor-next).

<!-- EXECUTOR-CONTEXT-120:START -->
## The mandatory entry into the chosen transfer or owner section

[Contract 120](120-executor-context-and-test-repair-contract-2026-11-02.md) is mandatory: before a new audit/assignment read freshly and in full local/canonical AGENTS, CLAUDE, the 12 main skills and the additional experiment-design/test-integrity by role; restore truncations. The model is the default one without an override. This entry does not permit a run and does not change the data, budget, commands or the queue.

**Area:** this entry relates to each FIX/TEST/R/RF/C chosen below and to its own acceptance, and does not turn the whole file into one order. Do not reopen the already accepted parts; first reconcile the current source and the saved receipts of exactly the chosen owner.

**Applicable risks COMPILER:** Reconcile the assigned level of the compiler: the input features, the target packing and the ordinary consumer are not interchangeable. A negative/positive witness is taken from this card's own corpus; do not promise the copied distances/accuracy for the native path without parity. If Compile is called, take into account its real nested Grammar/Ngram Train.

**What is expected from the test.** Use the data of this ID and the ordinary path named in its current row. The initial evidence is preserved. Open the additional diagnostics from the former plan at a concrete divergence. For a training result write down what was before the lesson and what came after. Call a technical check of a format or of a route exactly that.

**The check by the executor.** Build the affected project and perform the assigned small scenario on your own build. State the called method, the input and the actual result. For trained behaviour compare the meaning of the answer and of the chosen receiver. For a resource measure the named value over the same call. If the check fails, save the input, the expectation and the error. The executor can repair a defect of the test by an independent criterion and repeat this check. A fingerprint is needed when the provenance of a file or of a build is analysed. Wait for the started check to finish. Then move on by the current queue. The right to perform the transfer is determined by the assignment in force.
<!-- EXECUTOR-CONTEXT-120:END -->


**Addressed strengthening 30.10 based on P47/P50:** [106/R34-CA](106-feedback-and-transition-memory-plan-2026-10-30.md) shows why one portrait of a file is not enough for several different transitions: Current must take part in the address, Next only in the trained answer. The E30 consumer that was found is located in 35.ExperimentsV2; do not attribute its defect to the whole product. In the acceptance of this plan keep the separate training branches, the real IDs of the current node and all retention, and not only the average EXAM accuracy. [Q127](../experimets/cards/KNN-ORDER-PERMUTATION-01.md) separately checks the order of the same words in orchestration; it does not prove the correctness of the AST ancestors of C#. The features of the current predicate, of the AST path and of the position in the sentence have different owners/semantics; do not replace one by another under the common label "structure". The identity of the project and the schema of the saved address must be checked when a real product consumer is connected.

**Addressed strengthening 29.10.2026:** [99, R32-SP/R32-SK](99-new-learning-consumer-transfer-addenda-2026-10-29.md) pins the positive P26/P27 as conditions of a future token-position input and of a future saving of the schema of the node kinds. The present consumer already passes a SyntaxNode, there is no native Save/Load; do not change the current algorithm and do not declare these future paths to be found failures of the product. The training checks use 120 real pairs per arm; an exact hit in the memory is not presented as a generalization. In a future roundtrip the names of the categories and all fields of the schema are compared, not only the integer numbers. These additions do not cancel the fixed parameters of the original experiment below.

<!-- BEGIN audit-91-applicability -->
## Addition of 28.10: the actual output and the provenance of the readings

Check the reading of exactly the memory changed by the assigned Train, with real keys and payload up to the consumer and after the restore. The lawful kNN retrieval is preserved; it is forbidden to substitute the gold/the archive oracle for the current search in the trained memory. A separate PASS of the structure or a constant counter does not prove this consumer or new updates.

For TEST-SK the source data, the doses, the model, the domain area and the oracle of the owner are kept. This is an addressed condition of a future acceptance, not evidence of an already passed check and not a new run. The source of the error and the exact repairs are in [91/92](92-positive-transfer-followup-plan-2026-10-28.md).
<!-- END audit-91-applicability -->


<!-- BEGIN audit-84-applicability -->
## Clarification of the execution by the audit P02/P08/P09

Save the row-by-row outcomes and the independent gold of the chosen domain together with the final share. The same overall accuracy can hide the loss of a former lesson and an accidental gain of another row; a change of scorer/support does not by itself prove training. For this card confirm the assigned Train and the reading of its result by a real consumer; strengthen the existing check with the saved learned state instead of duplicating an artificial test.

Applicability: TEST-SK. The ground and the addressed checks are in [plan 85](85-reporting-sampling-cache-repair-plan-2026-10-27.md) and [the common contract 03](03-test-and-execution-contract.md). This is a strengthening of the setup, not a statement about the presence of a defect in every given source and not a new run. The initial experiment/budget/admission status are preserved; a continuation of a missed stage uses the same trained state; a new independent program must contain the assigned real training. On STOP/NEXT, follow the direct instruction of the user; do not continue the former task.
<!-- END audit-84-applicability -->


<!-- BEGIN audit-87-applicability -->
## Acceptance and the state of training: the audit of 28 October

The panel must preserve the exact set of unique RowId, Kind and gold. The counterexample of P05: [T1,T2]→[T1,T1] has the same size, but hides a lost lesson. The counterexample of P11: 2/4→2/4 hides an E1 gain and an E2 loss; count the constant-answer baseline separately. 1→0 after real training remains a valid regression. A shift of the weights does not by itself qualify the result, PARTIAL and a zero assigned Train do not close the training goal.

Applicability: TEST-SK. Control of the report: the exact panel, a real training stage, a terminal completion and the performed mandatory checks are separate fields; the success of one axis does not equal the overall admission. The requirements of [plan 88](88-gradient-warmup-transfer-repair-plan-2026-10-28.md) are added to the original recipe, do not change the historical results and do not assign a repetition of the training. The checks of a saved receipt use the raw of the already performed training; a new independent program must contain the assigned Train. If a new call of the model is needed, first assign the full budget explicitly, and do not hide it in the diagnostics. This is a preventive applicability, not an established defect of every given source. STOP/NEXT and the waiting for the original process handle from the card are preserved.
<!-- END audit-87-applicability -->

**Clarification of the execution, 27 October 2026.** Record two different right answers with an independent gold, then go through the real TrainStructuralKnn→Compile. The check nearest-distance=0 on the learner's own TRAIN vectors can pass without a useful EXAM and stays only a structural contract. Before EXAM do not continue the training on the query and do not substitute the target node/file ID as input. In the absence of a native Save/Load use the same trained instance according to the card; do not call a repeated fit a restore.

Common examples of a right and an erroneous check are in [contract 03§24](03-test-and-execution-contract.md#transfer-audit-20261027). This is an addition to the plan; new checks were not launched now.

ID: **TEST-SK — training coverage of the structural kNN**. Status: **a documentary plan of a missing test of the existing native learner**. The product algorithm already exists; a new correction of the distance weights, of the tokenization or a switch-on by default is not assigned here. The checked source: `3acae42f7ef474e449737a57f0cf064921c4bbc7`. The next ID and the place among the other works are taken from [registry 01](01-registry.md), the common contract is [states 02](02-learning-state-and-fixtures.md) and [execution 03](03-test-and-execution-contract.md).

The ground is **E09-STRUCTURAL-KNN, the experiment of the structural prediction of the next node**, the early records of level 1 with the same volume of validation. The future test will check the acquisition of two distinguishable answers after one real training, through `SemanticCompilerFacade.TrainStructuralKnn → Compile → PredictedNextTokens`. The new panel below **has not been executed yet**. In this documentary work there was no build, Train, inference or new measurement of the quality.

The training topic is programming; the profile is `csharp-ast-next-kind`. The left/right position of the operand is two context classes of one task. This is not a classifier of subject domains and not a translator of sentences.

## 1. The positive ground and the limits of its use

| Primary measurement | Useful change | Price / limitation |
|---|---|---|
| [E09, 30 April, run 001](https://github.com/lubochka/llm_mvp_core/blob/3acae42f7ef474e449737a57f0cf064921c4bbc7/35.ExperimentsV2/results/E09-STRUCTURAL-KNN/results/run-2026-04-30-001.json) | `top1_accuracy 0.3368 → 0.3472`, in raw `improvement_pct=3.08`; +0.0104 from the rounded shares | Time `0.5 → 54.0 ms`; 968 AST nodes, 773 training pairs, k=5. The memory and the per-item answers were not recorded |
| [E09, 30 April, run 002](https://github.com/lubochka/llm_mvp_core/blob/3acae42f7ef474e449737a57f0cf064921c4bbc7/35.ExperimentsV2/results/E09-STRUCTURAL-KNN/results/run-2026-04-30-002.json) | The same shares, counts and k | Time `0.4 → 54.6 ms`. A repeat of the same small corpus, not an independent corpus |

This is a small measured useful gain. By the rule of the user any measured improvement of a useful reading is considered a success by this reading and profile; for a resource gain a growth of accuracy is not obligatory. Here it is exactly accuracy that grew, at the price of a substantially longer execution. The statistical stability and the usefulness on other corpora are not established.

**The raw baseline is not the state of the model before training.** [Runner E09:31–75](https://github.com/lubochka/llm_mvp_core/blob/3acae42f7ef474e449737a57f0cf064921c4bbc7/35.ExperimentsV2/Experiments/E09StructuralKnn.cs#L31-L75) first trains the bigram counters on TRAIN, then separately calls the real `StructuralKnnPredictor.Train(trainingPairs)` and reads this table through `Predict`. Thus two trained algorithms are compared; an empty BEFORE for the historical E09 was not saved. The new panel assigns such a BEFORE separately, it does not attribute it to the old raw.

### The check of the same denominator

From the current runner and the recorded `tokens=968`: `floor(968*0.8)=774` TRAIN nodes, 773 TRAIN pairs, 194 validation nodes and **193 scored transitions in each arm**. The limitation `val.Take(500)` does not take effect with 194 nodes. The rounded shares are compatible with 65/193 and 67/193; this is an arithmetic reconstruction from aggregates, **not a list of 65/67 answers that was read**. The equality of the historical executed binary to the current source is not proven by this coincidence alone: in raw there are no binary/source hashes and no original list of files. What is kept is the status of a historical measurement, and not of a new native confirmation.

The larger records do not replace this ground. For [E09, 7 May](https://github.com/lubochka/llm_mvp_core/blob/3acae42f7ef474e449737a57f0cf064921c4bbc7/35.ExperimentsV2/results/e01-e53-tier4-20260507-190227/E09-STRUCTURAL-KNN/results/run-2026-05-07-001.json) 5806 nodes and 0.2593→0.3607 are recorded. With the same implementation the baseline scores 1161 transitions, kNN scores 499: headline39.14% is not a comparable paired score. These results are kept as original ones, but are not used to promise a new gain and are not launched anew by this card.

### Do not confuse the old and the native semantics of the labels

[BuildTokenVectors:102–124](https://github.com/lubochka/llm_mvp_core/blob/3acae42f7ef474e449737a57f0cf064921c4bbc7/35.ExperimentsV2/Experiments/E09StructuralKnn.cs#L102-L124) in the old experiment creates a separate ordinal `kindMap` for each file. The name `BpeId` and the comment "BPE" do not mean a training of BPE: here it is the number of a SyntaxKind in a local list. When files are joined, the same ordinal can denote different kinds; the runner also builds the pairs on the joined sequence. Therefore its measurement relates to this historical task, and not to a proven single AST vocabulary.

The current [native TrainStructuralKnn:205–225](https://github.com/lubochka/llm_mvp_core/blob/3acae42f7ef474e449737a57f0cf064921c4bbc7/12.SemanticCompiler/SemanticCompilerFacade.cs#L205-L225) forms the pairs **inside each file** and uses `SyntaxKind % 200`. The new test checks exactly the existing native contract. It does not reproduce the old 773 pairs, does not transfer 0.3472 to the new panel and does not correct the modulo codec without a separate positive experiment.

## 2. What already exists and what is added

In [StructuralKnn.cs:118–182](https://github.com/lubochka/llm_mvp_core/blob/3acae42f7ef474e449737a57f0cf064921c4bbc7/12.SemanticCompiler/Prediction/StructuralKnn.cs#L118-L182) `Train` replaces the table, `Predict` selects the k nearest rows by `DistanceTo` and votes; with an empty table 0 is returned. The facade does not call the reader before there are 10 pairs, nor when the flag is switched off. The path of public consumption: `Compile → PredictStructuralNextTokens → StructuralKnnPredictor.PredictFromNode → CompilationResult.PredictedNextTokens`. All these methods exist. The alias [`GlobalUsings.cs`](https://github.com/lubochka/llm_mvp_core/blob/3acae42f7ef474e449737a57f0cf064921c4bbc7/35.ExperimentsV2/GlobalUsings.cs) leads to `SemanticCompiler.Prediction` of project 12.

[Tests/E09E10FeatureFlagTests.cs](https://github.com/lubochka/llm_mvp_core/blob/3acae42f7ef474e449737a57f0cf064921c4bbc7/Tests/E09E10FeatureFlagTests.cs) already checks the switched-off/untrained path, the presence of pairs, non-empty non-negative predictions after Train and the repeatability of an identical query. This is useful existing coverage; it does not require a right acquired answer or a distinction of two roles of one SyntaxKind. In the 31 previous documents of this package there is no separate plan of such coverage; the mention of the historical E09 in the parent audit does not contain a fixed native fixture and these assertions.

**Add only the tests/fixtures/scorer** from section 5. Do not change `DistanceTo`, k=5, the default flag, admission10, `NodeTypeId`, the roles or `Compile`. Do not build an experimental copy of the learner into Tests. The parent structural audit is not repeated as a new product fix.

## 3. A mathematical explanation of exactly the checked property

[DistanceTo:28–37](https://github.com/lubochka/llm_mvp_core/blob/3acae42f7ef474e449737a57f0cf064921c4bbc7/12.SemanticCompiler/Prediction/StructuralKnn.cs#L28-L37) adds up non-negative penalties for differences of the categorical features and of the depths. The contribution of a difference of the role is 4, of the position in the parent 0.3. FileId and SiblingCount are not part of the distance. This is the established current behaviour, not a proven optimality of the weights.

In the files assigned below the context is the `IdentifierName` of the variable inside `AddExpression` in the initializer of a local variable. The left operand has role 3/position 0, the right one has role 4/position 1. The other features used by the distance are the same: AstNodeType, three types of ancestors, ScopeDepth and DepthInMethod. Therefore the distance between such contexts is 4.3, inside each family it is 0.

In TRAIN there are three files of each family. Any EXAM context has **three zero nearest neighbours with one gold set in advance**; no other training context with distance 0 has a different successor. With k=5 these three votes give the majority regardless of the remaining two neighbours and of their tie. On BEFORE the facade skips the predictor, because the table is empty; after one fit the right answer of both types is expected. This is an analytical ground of the future criterion, not an actual result of a new training.

If only the current `IdentifierName` is stored, the four chosen inputs are indistinguishable. With two opposite gold a constant answer and a classification only by AstNodeType give at most 2/4. The check 4/4 protects the use of the acquired structural context. It **does not isolate the causal contribution of the separate weight 4**: the position also distinguishes the families; it does not prove the optimality of k, HNSW, LoRA or a new tokenizer.

The limits are explicitly restricted. EXAM differs by names/numbers, but the extractor ignores these values, therefore its vectors coincide with the training ones. This is a transfer inside a fixed syntactic template / a use of the learned memory, not a generalization to new AST structures. Project 12 uses truncated categorical IDs `%200`; the mathematical scheme does not prove the absence of collisions over all SyntaxKind. For natural language there are no Roslyn nodes: this mechanism is not assigned to the translation domain in place of POS or the word order.

## 4. A fully specified minimal set of one topic

The source of each row is exactly one line of C# following the template:

```csharp
public sealed class CLASS { public int M(int ARG) { var result = EXPR; return result; } }
```

The substitutions are literal, without a generator of random names or a search for a corpus. `sealed` is needed by the existing [StackDetector.PredictByMarkers](https://github.com/lubochka/llm_mvp_core/blob/3acae42f7ef474e449737a57f0cf064921c4bbc7/12.SemanticCompiler/Routing/StackDetector.cs), so that the input really goes through the CSharp reader. It does not take part in the distinction of the two target classes; it is the same in every file. The TRAIN order is strictly as in the table.

| Training ID / file | CLASS | ARG | EXPR | The next kind after the chosen IdentifierName |
|---|---|---|---|---|
| T1 / `left-1.cs` | TrainLeft1 | x | `x + 1` | NumericLiteralExpression |
| T2 / `left-2.cs` | TrainLeft2 | value | `value + 2` | NumericLiteralExpression |
| T3 / `left-3.cs` | TrainLeft3 | item | `item + 3` | NumericLiteralExpression |
| T4 / `right-1.cs` | TrainRight1 | x | `1 + x` | ReturnStatement |
| T5 / `right-2.cs` | TrainRight2 | value | `2 + value` | ReturnStatement |
| T6 / `right-3.cs` | TrainRight3 | item | `3 + item` | ReturnStatement |

| Exam ID / file | CLASS | ARG | EXPR | Independent gold successor |
|---|---|---|---|---|
| Q1 / `exam-left-1.cs` | ExamLeft1 | probe | `probe + 7` | NumericLiteralExpression |
| Q2 / `exam-left-2.cs` | ExamLeft2 | input | `input + 9` | NumericLiteralExpression |
| Q3 / `exam-right-1.cs` | ExamRight1 | probe | `7 + probe` | ReturnStatement |
| Q4 / `exam-right-2.cs` | ExamRight2 | input | `9 + input` | ReturnStatement |

`T1–T6` are training identifiers, `Q1–Q4` are the identifiers of the four readout. The native Train gets the full six source strings, **not only the six chosen contexts**. Its writer creates 16 transitions for each 17-node file, 96 pairs in total; the other next-kind labels belong to the same task. The chosen contexts serve as a fixed evaluation panel, they do not redefine the writer.

Before any Train the helper parses exactly these 10 sources with Roslyn and checks: zero diagnostics severity Error, one `AddExpression`, its only operand `IdentifierName` with the name ARG, 17 `DescendantNodes`, 16 inner pairs. The node is chosen by the syntactic type and ARG, not through the expected label or the predicted answer. In the left family its ordinal is 13, in the right one 14; `PredictedNextTokens[index]` relates exactly to this node. The setup checks the syntax, the counts and the index, it does not read `panel-gold.json` and does not check the correctness of the predictions. After all outputs are saved the scorer compares the independent next Roslyn kind of the chosen node with the author's gold from the table. Do not use `StructuralVectorExtractor.NodeTypeId` or the actual output to compute the expected: the codec of the evaluator is the fixed `(int)SyntaxKind.NumericLiteralExpression % 200` / `(int)SyntaxKind.ReturnStatement % 200`; the scorer checks the difference of the two nonzero IDs before it counts correctness.

The numbers 17/16/96 and the positions 13/14 are prescribed static criteria of this panel, **not a measured preparation**. If the pinned parser gives another tree, save a setup-failure with 0Train; do not keep changing the fixture/ordinal to reach a green result and do not continue with another volume. EXAM is not passed into `TrainStructuralKnn` anywhere; the author's gold is stored separately and is opened by the scorer only after all outputs are saved. The Roslyn parse/semantic metadata do not become a hint for `Compile`.

## 5. The exact place of the new test code and the saving of the state

| Planned path | What to write |
|---|---|
| `Tests/Fixtures/ExperimentFixes/v1/StructuralKnn/manifest.json` | The passport of the fixture with the fields, the exact order, the paths, the provenance and the hashes that are listed below |
| `Tests/Fixtures/ExperimentFixes/v1/StructuralKnn/train.json` | Six objects id/path/source from T1–T6, verbatim lines of the template |
| `Tests/Fixtures/ExperimentFixes/v1/StructuralKnn/eval-inputs.json` | Four id/path/source/argument from Q1–Q4; without gold, target-label and routing hints |
| `Tests/Fixtures/ExperimentFixes/v1/StructuralKnn/panel-gold.json` | Separate id/expectedNextKind/expectedContextRole and the fixed target ordinal from section 4 |
| `Tests/Fixtures/ExperimentFixes/v1/StructuralKnn/provenance.json` | The pin of the sources, the author of the card, SHA256 of the actually written data bytes and the model-facing digest |
| `Tests/ExperimentFixes/StructuralKnnLearningTests.cs` | The two `[Fact]` below, namespace `LlmFromScratch.Tests.ExperimentFixes`, an ordinary project12 reference |
| `Tests/ExperimentFixes/StructuralKnnLearningFixture.cs` | One xUnit `IClassFixture` for the whole class: setup → the real BEFORE → the only Train → the real AFTER → an unchangeable receipt |
| `Tests/ExperimentFixes/StructuralKnnPanelScorer.cs` | Reads outputs/gold; correctness, missing, class support, per-row answers. It does not train and does not take decisions for the learner |

The native `StructuralKnnPredictor`/facade in the files that were read have no checkpoint save/load API; the historical table was not saved. Therefore **one minimal fit** for the whole class is required, with a subsequent reuse of the same facade. Do not call the JSON of the sources a restored model. Do not add a persistence API, a reflection write of a ready table, another k or a repeated fit for the second assertion.

In the manifest write explicitly: `fixture_id=structural-knn-native-v1`, `state_kind=single-fit-in-memory-table`, `donor_path=not_applicable:no_native_persistence_or_saved_historical_table`, `topic=программирование` (programming), profile=`csharp-ast-next-kind`, learner=`SemanticCompiler.Prediction.StructuralKnnPredictor`, assembly=`SemanticCompiler`, k=5; the source commit/pinned Roslyn package, the exact order T1–T6/Q1–Q4 and the hashes. `tokenizer_identity=SyntaxKind%200/native_structural_v1`, `optimizer_policy=not_applicable`, `rng_policy=deterministic_no_rng`. The flag BEFORE/AFTER, the labels and the hashes are not fed into `Compile`. Use the common `ExperimentFixtureLoader` of document 02 with the branch `single-fit-in-memory-table`; if it does not exist yet, create only this planned common loader, without H512 donors.

The facet options are the same over the whole transition: `UseStructuralKnn=true`, `UseRegexPreprocessor=false`, `UseMethodKnn=false`, `UseFileActionKnn=false`. `Compile` is not replaced by a stub. Its keyword `ClassifyDomain` and the auxiliary E05 are not used as proof of structural learning or of prompt→domain routing.

## 6. The training assertions and the finite budget

`NativeFacadeFitAcquiresBothAstContexts` checks the one saved sequence: four `Compile` BEFORE → `TrainStructuralKnn` with six full sources → four `Compile` AFTER. BEFORE: a successful CSharp Compile, the array of structural predictions is empty, 0correct/4missing. AFTER: CSharp Compile, 17 actual predictions for each source, the right target token according to the separate gold on 4/4; both classes 2/2. A no-op learner, a constant output, an empty memory or a loss of one class must fail the criterion. Write the counts, the actual arrays, the source/build identity and the expenses before the assertions, so that a failure does not lose the evidence.

`SameNodeKindDifferentLearnedContextKeepsDifferentSuccessors` reads **the same** receipts, it does not call Train/Compile again. It checks the same context SyntaxKind IdentifierName and the different real answers for Q1/Q3 and Q2/Q4; the roles 3/4, the difference of the position and the absence of byte-identical TRAIN/EXAM sources. It separately labels the EXAM as feature-equivalent, so that the names of new files are not presented as a new structural generalization.

| Work | Structural Train / written pairs | Compile / structural Predict |
|---|---|---|
| The new common fixture | 1 / 96 | 8 / 68; the BEFORE guard skips the predictor, AFTER4×17 |
| Two assertions on the receipt | 0 / 0 | 0 / 0 |
| Three old guard-tests baseline + final | 0 / 0 | 4 / 0 |
| **The whole assigned bounded launch** | **1 / 96** | **12 / 68** |

The three existing guard-tests are `BaselineOnlyDisablesRegexAndStructuralKnnFlags`, `UseStructuralKnnFalseProducesEmptyPredictedNextTokens`, `UseStructuralKnnTrueWithUntrainedPredictorStillSucceedsAndSkipsPrediction`. In each pass only the last two call Compile.

Each CSharp `Compile` performs `RememberCompiledSource → EnsureGrammarMaskFilter → GrammarMaskFilter.Train → NgramPredictor.Train`: in total 12 side E05 fit in the full baseline+final. Their work is a part of the measured total-process resource, but it is not a training of the structural table; EXAM gets into the separate memory of E05, and not into `_structuralKnn`. Score exclusively `PredictedNextTokens`, not `PredictedNextKinds`. The preservation of this separation is a mandatory invariant. Zero DPO/SFT/LoRA updates, BPE.Train and teacher calls. 0 warm-ups, 0 repeats of the historical E09 and 0 automatic retries are provided for.

Take the wall/CPU/allocated bytes separately on the only Train and on the two groups of readout; the total wall/peak separately. On such a panel a time that is taken once is descriptive: do not require from it a repetition of 54ms or 3.08%. The useful new criterion is the really acquired answers. The expected 0→4/4 remain a mathematical prediction until the execution, and not a new measured success.

## 7. The existing tests and the repair of the actual failures

| Case | Assigned action |
|---|---|
| The old E09 checks for nonempty/count/determinism | Keep the sources/expected; the new learning test supplements them. They are not declared red without a log |
| `StructuralKnnPredictor_TrainFromSourcePopulatesTrainingPairs`, `UseStructuralKnnTrueWithTrainedPredictorPopulatesPredictions`, `StructuralKnnPredictor_PredictIsDeterministicForIdenticalQuery` | Do not include them in the assigned filter: they have additional fit outside the budget. This is the boundary of this launch, not a Skip, a deletion or an exclusion from the project |
| A non-empty BEFORE | Check the reuse of a foreign facade, the order of the fixture and an accidental Train. Do not consider 0missing a mandatory rule of the whole model: this is only the cold instance of this test |
| AFTER is empty / Generic stack | Check the native assembly, the same flags, the literal sealed and the six rows of the writer; do not switch on a keyword shortcut or a bypass of threshold10 |
| AFTER is the same for both families | Check the real source bytes, the public writer, the target ordinal and the gold separation. Do not replace the gold by the actual, do not retrain until success, do not change the distance/model without a new separate assignment |
| The parser/build changed after the pinned source | Record the concrete diff, the setup stage and 0Train or a real unsuccessful receipt. A tightening/weakening of an assertion is not presented as a correction of the learner |
| Tests does not build because of the archived source copies of project 35 | Apply only [the common native build precondition 02§10](02-learning-state-and-fixtures.md#native-build-prerequisite), keeping the current source/tests/experiments; do not repair the whole solution |

In the present documentary stage no new failures of the tests are established. This test-only scope does not allow a change of the native code on the ground of an expected result alone. Any problem that is found remains an exactly described result of the execution with saved artifacts; the historical positive E09 does not automatically mean that the new test has already passed.

## 8. Commands, report and the end of the waiting

All commands below relate to the future implementation of this plan. The working root: `C:/Projects/llm_mvp_core`, Tests Release/net9.0. Before the first call comply with 02§10. The new files are created first, therefore a launch of a filter with an absent class is not assigned now.

The baseline before the creation of the new tests is exactly three guard-tests, 0structuralTrain:

```powershell
Set-Location C:/Projects/llm_mvp_core
dotnet test Tests/LlmFromScratch.Tests.csproj -c Release --filter "FullyQualifiedName~E09E10FeatureFlagTests.BaselineOnlyDisablesRegexAndStructuralKnnFlags|FullyQualifiedName~E09E10FeatureFlagTests.UseStructuralKnnFalseProducesEmptyPredictedNextTokens|FullyQualifiedName~E09E10FeatureFlagTests.UseStructuralKnnTrueWithUntrainedPredictorStillSucceedsAndSkipsPrediction" --logger "trx;LogFileName=TEST-SK-baseline.trx" --results-directory artifacts/fbe/TEST-SK/attempt-0001/baseline
```

After the assigned files are added: five tests, including the two new ones, one common fit:

```powershell
Set-Location C:/Projects/llm_mvp_core
$env:XIIGEN_FBE_SOURCE_ROOT = 'C:/Projects/llm_mvp_core'
$env:XIIGEN_FBE_OUTPUT = 'C:/Projects/llm_mvp_core/artifacts/fbe/TEST-SK/attempt-0001/resources'
dotnet test Tests/LlmFromScratch.Tests.csproj -c Release --filter "FullyQualifiedName~StructuralKnnLearningTests|FullyQualifiedName~E09E10FeatureFlagTests.BaselineOnlyDisablesRegexAndStructuralKnnFlags|FullyQualifiedName~E09E10FeatureFlagTests.UseStructuralKnnFalseProducesEmptyPredictedNextTokens|FullyQualifiedName~E09E10FeatureFlagTests.UseStructuralKnnTrueWithUntrainedPredictorStillSucceedsAndSkipsPrediction" --logger "trx;LogFileName=TEST-SK.trx" --results-directory artifacts/fbe/TEST-SK/attempt-0001/tests
```

Check the full names of the tests that were found, not only the total number. Zero found tests is not considered a PASS. Before the launch of the fixture check both mandatory env and the exact paths; a missing root/fixture or an occupied attempt does not start a training. The output goes exclusively to the named path, without a search over the computer. The first action of the fixture after the setup, before BEFORE/Train, is an atomic `FileMode.CreateNew` for `resources/ownership.json`; write runId/PID/startUTC. Former ownership/acquisition/comparison/status forbid a new fit, they are not deleted and are not replaced by an automatic suffix. If the attempt has already been performed, read its terminal artifacts. The folders baseline/tests, created by the logger, do not by themselves prevent the first acquisition.

Results: `resources/acquisition.json` — native outputs/counts/state identity, `resources/comparison.json` — scorer, `resources/status.json` — running/terminal and the actually completed stages; `report.md` in the root of the attempt — the **Russian** human conclusion and the numbers. The Manifest/data/source hashes are part of the receipt. The terminal status is written in `finally`; a setup-failure before the ownership is reflected in TRX/stdout with 0Train, and not as a fictitious finished receipt. Report template: task/ground → the new actual BEFORE/AFTER → the per-item answers and missing → expenses/regressions → limitations → files/tests → a candidate for a further correction only with a really found improvement; this test is not renamed into a product change.

For a process call set deadline5min for the tests, 15min for an admissible build. For a live process wait for **its own** handle: `write_stdin(session_id)` for exec_command, `functions.wait(cell_id)` only after `Script running with cell ID`, or the documented wait function of the chosen PowerShell tool. The intervals of the waiting are ≤60 seconds; rare meaningful progress updates. Do not make a background polling-loop, do not launch a second waiter/experiment, do not declare a failure because of the absence of a file that is not written yet and do not end the turn with the single phrase «жду» (I am waiting). Timeout/terminal is determined by the original handle and the log, not by an assumption about a background task.

**STOP/NEXT is mandatory in this card.** On a direct STOP immediately cease new actions. On a direct instruction with the next ID pass to it at once: it is forbidden to continue the previous task, "to finish the report first", a hidden rerun, cleanup, commit or further work on the former card. Report only the really known state; do not invent an absence of processes. A completed task is not extended for the sake of one more metric. The next ID is taken by name from the current registry, without the old card numbers.

## 9. The link with the common routing and the prompt to the executor

[Plan 20](20-prompt-domain-e2e.md) already sets learned prompt → topic → FlowRef → registered native handler → actual result → cold restart. E09 predicts the next AST kind **after** the C# source is passed, it does not choose a domain. Its byte-sized vector, the ordinal SyntaxKind or the presence of public sealed cannot become a shortcut for the choice of a handler. The new card does not add a fourth topic and does not present the keyword `SemanticCompilerFacade.ClassifyDomain` as a learned outer selection.

In a joint future integration check on the same existing E2E requests that a foreign translation/orchestration/Wiki receiver does not call `TrainStructuralKnn` and does not replace the state. This is 0 new requests/0Train; it is not a separate success of the experiment. The positive structural acquisition is performed only once here, through the real facade. As long as there is no saved native checkpoint API, a cold restore of this table must not be promised, and the table must not be secretly retrained at a restart. The full new prompt→C# structural handler is not confirmed by E09 and is not planned here as an already successful transfer.

> The current entry of this task to hand over (02.11.2026): read in full the card C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/37-structural-knn-learning-coverage.md. A fresh full reading of AGENTS/CLAUDE and of the main skill stack: C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/120-executor-context-and-test-repair-contract-2026-11-02.md, §1; additional roles and the result of their application: C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/experimets/40-effective-executor-context-2026-11-02.md, §2; the check of applicability and the analysis of failures: C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/experimets/codex-42-postmerge-executor-checks-2026-11-02.md. The short lists of skills below only supplement this entry. Only the ID/stage directly assigned by the user is executed; the old imperative "implement/launch" does not permit execution under a documentary order. The data, one factor, the model, the commands, the budget and the good/bad examples are taken from this full card; an unresolved contradiction is not resolved by fitting gold, by new training or by a mechanism of another owner.
>
> Executor: implement only TEST-SK from this card on the default model of the current session, without a choice of another model. Read AGENTS.md/CLAUDE.md and the exact skills from 03§4: architect-behavior-classifier, trainable-architecture-decision, intent-to-plan, phase-planning, plan-review, generated-code-review, test-integrity, prompt-patch-authoring, human-communication-GLOSSARY and human-readable-architecture-audit. The language of all reports is Russian; code identifiers and source paths are kept. Keep the native product algorithm and the old experiments. Do not transfer the requirements of old skills about a full solution test, other models or a fixed minimal percentage of improvement to this limited task. Create only the assigned tests/fixtures, execute the finite commands and wait for the terminal of the same handle. The additional training is exactly 1fit/96 pairs; do not pass EXAM and gold into the writer. First show the actual acquisition/losses and the expense, and not the number of green tests. Keep any useful measured change together with the deteriorations; do not turn 0→0 and one empty readout into evidence of learning. On an error keep the evidence without a selection of new data/budget. Carry out STOP/NEXT immediately according to the previous section.

**The state of the plan:** the two historical tier1 records were read; the origin of the labels and the unequal tier2 denominators are disclosed; the native writer/reader and the existing guard names are reconciled; the new panel/96 pairs/4 right ones are only planned criteria. An implementation, a fresh test result, a binary restore and a new production gain are absent.

## The link with the late FIX-AST

<!-- OWNER-CONTEXT-120 --> **Self-check of the chosen section:** COMPILER according to contract 120 in the entry block of the file; this row's own source/caller/data/dose and negative+positive are obligatory. Do not reopen an old completed result; on a failure keep input/expected/actual/stack+SHA, do not change the oracle for the sake of green. Examples of another owner do not add checks or Train to this section.

[FIX-AST38](38-structural-knn-sibling-cache.md) was added after this plan on the basis of the new AST01: this is a product optimization of sibling extraction, not a repeated creation of StructuralKNN or a change of the given 6TRAIN/4EXAM set. If by the moment of TEST-SK the transfer 38 is already accepted, test 37 uses the current native extractor and keeps its one 96pair fit/68Predict; if it is not accepted, the former extractor stays. TEST-SK does not launch AST captures and does not require the cache for its mathematical distinction of the contexts. Both plans keep the one final batch Train of the facade, the public query path and the absence of native persistence. Their budgets are not added up without a separate assignment of both IDs.
