# 27. Pin the training of the dataset choice on native E17 features

## Current clarification of the audit of 24.11.2026 — the acquisition of masks and the delivery of a lesson

`7cc235f` is already published. The permanent `PredicateDatasetRouterLearningTests` uses the real LogicExtractor and Train/Predict, one training of 6 rows and 4 exam inputs. This is sufficient preserved evidence of a narrow acquisition of two patterns; repeating the training only for the sake of the absent files learning/ is not required in the currently permitted transfer. The report forms reuse the existing results with an honest indication of the source and the limits.

The next useful piece of work when closing the product delivery: trace the existing caller from the received bool[6] to the concretely chosen training row and the actual learner. One small example of an ordinary consumer; a correct mask by itself does not prove the delivery. Do not reopen the already confirmed training of the masks. TypeScript/Tests without positive examples and the absence of serialization in the router remain limits, not proven failures and not a reason to repeat 450 rows. [The audit](https://github.com/lubochka/xiigen-planning/tree/llm_plan3/llm%20mvp/design%20to%20code%20session/replanning/possibleDifs/2026-11-24-transfer-recovery-audit-4913b4d).


<!-- TRANSFER-AUDIT-20261116-M3:START -->
<a id="audit-20261116-next"></a>
### A small transfer: the chosen dataset and the delivered lesson · 16 November 2026

Keep the already working parts of `PredicateDatasetRouter`: `Train` publishes its own copies of the rows, `Predict` reads this memory, an empty query distinguishes the trained and the empty states, the majority is counted over the actual neighbours. The historical description below of storing arrays that belong to others refers to the former slice.

The real entry of E22 is `E22DatasetRouter.Run → LogicExtractor.Extract → Train/Predict`; the result here is a mask of datasets. For the product delivery name the existing caller that reads the mask, the concrete row that is passed and the learner that received it. A correct name of a dataset without an accepted lesson does not close this wiring; the card does not create a new universal dispatcher.

Name the action on the memory explicitly: the existing `Train` replaces the full set. When accumulation is assigned, the caller keeps the former rows and passes the united set; a repeated `Train` with one new row is not an append. An erroneous old answer does not become an obligatory reference of retention.

For the assigned check of E22 keep its six lessons and four author's inputs. For a change of the delivery only, reuse suitable memory: read a familiar mask, the fact that the chosen row was accepted and one former correct answer. A repetition of the macro-F1 of the experiment and new training for the sake of checking the name of the route are not needed.

[The general addressed plan](audits/2026-11-16/four-week-transfer-review/03-repair-plan.md#card-hardening).
<!-- TRANSFER-AUDIT-20261116-M3:END -->

### What result the calling code receives

The result of `PredicateDatasetRouter.Predict` is an array of flags of the dataset choice. In the already existing test three recorded masks are reproduced with two orders of the lessons. An empty query with a trained memory gives an empty mask, with an empty memory it switches on all datasets. These exact expectations follow from two branches of the code. The original E22 separately measured macro-F1 0.4709 → 0.5646 on 90 held-out examples with 360 training ones. Tier 3 is stated inside the file. TypeScript and Tests had an F1 of 0. The value of the common F1 is not suitable as an obligatory result of the three given masks. [The test of the two states of the memory](../../../../Tests/ExperimentFixes/DatasetRouterLearningStateTests.cs) · [The primary numbers of E22](../../../../35.ExperimentsV2/results/e01-e53-tier4-20260507-190227/E22-DATASET-ROUTER/results/run-2026-05-07-002.json).


### What the answer of the trained unit is checked for · 15 November

**A good example.** Submit the sources of the guard `ev-b01` and of the pipeline `ev-o01` through the ordinary feature extraction and read two masks of the trained router. Compare them with the labels assigned by the author. The labels are set separately from the extraction of the features of the exam.

**A bad example.** Train the router on the manually set numbers 10, 20, 30 and check an empty query. This is a useful check of the behaviour on an empty input. It will pass even if the regular extractor turns both real sources into one set of features.

<!-- transfer-entry-reload -->
**Entry point for the executor.** [Q50](01-registry.md#work-test-e22). This is a separate task to check the training. The product executor takes it only by an assignment to this row. To check the router take six given lessons of one topic and four independent inputs. Compare the output mask with the author's labelling from section 4. For ev-b01 the three nearest lessons with a check of a condition give three chosen datasets: Generic, CSharp and BugFix. Before every transfer and after a restoration of the context, read again completely the agent files, the assigned skills, the corrected list of Luba, the current index and the card. [How to apply what was read to this work](03-test-and-execution-contract.md#read-and-apply) · [What to take now](01-registry.md#executor-next).

<!-- EXECUTOR-CONTEXT-120:START -->
## The mandatory entry into the chosen transfer or owner section

[Contract 120](120-executor-context-and-test-repair-contract-2026-11-02.md) is mandatory: before a new audit/assignment read freshly and in full local/canonical AGENTS, CLAUDE, the 12 main skills and the additional experiment-design/test-integrity by role; restore truncations. The model is the default one without an override. This entry does not permit a run and does not change the data, budget, commands or the queue.

**Area:** this entry relates to each FIX/TEST/R/RF/C chosen below and to its own acceptance, and does not turn the whole file into one order. Do not reopen the already accepted parts; first reconcile the current source and the saved receipts of exactly the chosen owner.

**Applicable risks ROUTE:** On the named router/catalogue check writer→trained memory→ordinary route/payload and the card's own positive/negative rows; a label without the chosen payload does not close the route. Exact recall, a simple baseline and the subject topic separately. An additional dynamic same-functions factor is admissible only if assigned by the passport and if it checks the speed of the native Train.

**What is expected from the test.** Use the data of this ID and the ordinary path named in its current row. The initial evidence is preserved. Open the additional diagnostics from the former plan at a concrete divergence. For a training result write down what was before the lesson and what came after. Call a technical check of a format or of a route exactly that.

**The check by the executor.** Build the affected project and perform the assigned small scenario on your own build. State the called method, the input and the actual result. For trained behaviour compare the meaning of the answer and of the chosen receiver. For a resource measure the named value over the same call. If the check fails, save the input, the expectation and the error. The executor can repair a defect of the test by an independent criterion and repeat this check. A fingerprint is needed when the provenance of a file or of a build is analysed. Wait for the started check to finish. Then move on by the current queue. The right to perform the transfer is determined by the assignment in force.
<!-- EXECUTOR-CONTEXT-120:END -->


**Addressed strengthening of 29.10.2026:** [99, R32-DR/R32-DQ](99-new-learning-consumer-transfer-addenda-2026-10-29.md) adds, on the basis of P36/P37, checks of the preservation of two old lessons at an explicit append and of the refusal on empty features with two orders of a really trained memory. The existing full `Train` keeps the meaning of replace; the votes are to be counted over the actual neighbours, as in the owner document [100/P35](100-neighbor-vote-divisor-transfer-2026-10-29.md). [P34](../../../../experiments-v2/RP01-MICRO/P3401/results/attempt-0001/report.md), with a more exact labelling but a constant answer of the router, does not widen the admission of this plan. The new checks have not been executed so far.

<!-- POST107-ROOT-AUDIT-2026-11-02:START -->
## Refinement after P107: 2 November 2026

**The recipient of a lesson is determined before the transformation that destroys the feature.** After lowercase P103 kept only 1 marker of 6: 3 lessons did not reach a single recipient. Preserve the raw marker, the normalized key, the detected topic/language, the assigned owner and the fact that the concrete row was accepted; a conclusion from the name of the route without a delivered lesson is insufficient.

For each supported marker, a positive example and a variant of the letter case; for an unknown one, an honest refusal. The deliberate corruption of the order of normalization must really deprive the needed consumer of the lesson and break the same evaluator. TRAIN controls are separate from the unseen EXAM: 3 exact training queries of P103 do not prove generalization.

If this path reads a saved confirmation of the quality of the router, validate observations and thresholds separately; good route scores do not protect from +Infinity in the gate evidence. Take the ordinary consumer and save the delivered payload. The resource ledger takes into account the additional fits outside the main panel; a comparison of two new factories is not called forgetting.

Ground: [audit 123](codex-123-post107-transfer-and-experiment-audit-2026-11-02.md), [plan 124](codex-124-post107-addressed-repair-plan-2026-11-02.md), [context 41](../experimets/codex-41-post107-executor-checks-2026-11-02.md). This is a refinement of the acceptance of a future transfer; the former results and the assigned dose are kept.
<!-- POST107-ROOT-AUDIT-2026-11-02:END -->


<!-- BEGIN audit-91-applicability -->
## Addition of 28.10: the actual output and the provenance of the readings

Check one path that is actually executed: prompt → trained choice → the selected model/profile → the actual result of the recipient → the address of the record of the new lesson → the reading after restore. A substitution of saved logits/of a saved answer for the result of the selected model does not prove this path: exactly in this way the new P08 product test is limited. The historical oracle is read only for comparison, and is not fed as an answer to the next link.

For TEST-E22 the source data, the doses, the model, the domain area and the oracle of the owner are preserved. This is an addressed condition of a future acceptance, not evidence of an already passed check and not a new run. The source of the error and the exact repairs are in [91/92](92-positive-transfer-followup-plan-2026-10-28.md).
<!-- END audit-91-applicability -->


<!-- BEGIN audit-84-applicability -->
## Clarification of the execution by the audit P02/P08/P09

Prove the call of the real recipient after the choice, and not the presence of a created constructor/bridge. The counterexample P08: the A/B TextGenerator is created, but the sampled answers are obtained outside it. For this card record the selected model/profile, the consumer method that was really called, the data of the answer and the recipient of the new lesson; an alternative route and restore are checked separately. A substitution of the nearest row/a gold table for the answer does not pass E2E even with a correct choice of the domain.

Applicability: TEST-E22. The ground and the addressed checks are in [plan 85](85-reporting-sampling-cache-repair-plan-2026-10-27.md) and [the common contract 03](03-test-and-execution-contract.md). This is a strengthening of the setup, not a statement about the presence of a defect in every given source and not a new run. The initial experiment/budget/admission status are preserved; a continuation of a missed stage uses the same trained state; a new independent program must contain the assigned real training. On STOP/NEXT, follow the direct instruction of the user; do not continue the former task.
<!-- END audit-84-applicability -->


<!-- BEGIN audit-87-applicability -->
## Acceptance and the state of training: the audit of 28 October

Check the actual configuration of the model after the routing: domain, checkpoint, tokenizer, the KNN functions, the trainable recipient and the parameters of training. The counterexample P12: the direct Trainer Warmup4 refuses, but the factory IncrementalTrainingSession already sets Warmup0; a defect of one call does not prove a failure of the whole route. After a lesson check the preservation of the selected model and the immutability of foreign models; a hash without a full snapshot is not a restore.

Applicability: TEST-E22. The control of the report: the exact panel, a real training stage, a terminal completion and the performed mandatory checks are separate fields; the success of one axis does not equal the overall admission. The requirements of [plan 88](88-gradient-warmup-transfer-repair-plan-2026-10-28.md) are added to the original recipe, do not change the historical results and do not assign a repetition of the training. The checks of a saved receipt use the raw of the already performed training; a new independent program must contain the assigned Train. If a new call of the model is needed, first assign the full budget explicitly, and do not hide it in the diagnostics. This is a preventive applicability, not an established defect of every given source. STOP/NEXT and the waiting for the original process handle from the card are preserved.
<!-- END audit-87-applicability -->

ID: **TEST-E22**. Status: **a plan of the missing training coverage of the existing native learner**, not a new correction of the product and not a performed experiment. The ground is the useful measured growth of macro-F1 in E22-DATASET-ROUTER. The current work changes only plans. The priority and the next ID are set by [the registry](01-registry.md), the states by [contract 02](02-learning-state-and-fixtures.md), the execution by [contract 03](03-test-and-execution-contract.md).

The checked source snapshot: `7eab1172bb3787eed9c1d966931a856df95f4976`. All GitHub links below are pinned to it. **The goal of the future test:** one native `Train` really changes the choice of datasets on four separate control texts that are absent from TRAIN; the answers are assessed by a separate gold recorded in advance. The topic of the training is **orchestration**; the task inside it is **the choice of datasets for a C# source**, the profile of the check is D07. The names `CSharp`, `TypeScript`, `BugFix`, `Orchestration`, `Tests` are classes of this task, not a training on five subject topics.

## 1. What is already measured and what is added

| Primary source | Measured useful result | Deteriorations and the limit of the conclusion |
|---|---|---|
| [Late E22 raw](https://github.com/lubochka/llm_mvp_core/blob/7eab1172bb3787eed9c1d966931a856df95f4976/35.ExperimentsV2/results/e01-e53-tier4-20260507-190227/E22-DATASET-ROUTER/results/run-2026-05-07-002.json) | Macro-F1 `0.4709 → 0.5646`, +19.89%; 450 examples, TRAIN 360 / VAL 90; baseline `top3freq` | The time of the recorded baseline/enhanced section is `0.1 → 100.5 ms`. Per-bucket F1: Generic 1.00, CSharp 0.99, TypeScript 0, BugFix 0.82, Orchestration 0.57, Tests 0. The metric does not show a successful acquisition of TypeScript/Tests |
| [Early E22 raw](https://github.com/lubochka/llm_mvp_core/blob/7eab1172bb3787eed9c1d966931a856df95f4976/35.ExperimentsV2/results/E22-DATASET-ROUTER/results/run-2026-05-01-002.json) | Macro-F1 `0.4892 → 0.4944`, +1.07%; 325 examples, TRAIN 260 / VAL 65 | The old `passed=false` does not cancel the useful growth. The time is `0.5 → 196.9 ms`; another corpus, not a repetition of the same comparison |

Any measured improvement of a useful indicator counts as a success on this indicator and profile; there is no obligatory growth of accuracy or old threshold of 5%. The report shows the other indicators at the same time, including the deteriorations. `0 → 0` correct answers without an acquired useful result are not training evidence.

[Study 65](../65-e22-positive-late-run-and-label-transfer.md) and [lineage66](../66-e22-corpus-lineage-and-positive-run-boundary.md) already describe these raw results, the transfer of labels and the absence of the exact corpus450. They already propose a future small control with a fixed snapshot, k=3/top3freq and a family-disjoint split, but **do not assign** the permanent native acquisition test described here, the exact ten source strings, the independent heldout gold and the budget of one fit. This small near-neighbor regression test does not execute the family-generalization protocol 66 and does not replace it; a separate experiment on a change of AutoLabel/corpus is not assigned here. In the checked 23 files of this package, before 27 was added, such a TEST-E22 is not assigned. The existing plans FIX-NKU/FIX-KHC check other kNN learners; their execution does not cover this class.

In [Tests/ExperimentsV2Tests.cs](https://github.com/lubochka/llm_mvp_core/blob/7eab1172bb3787eed9c1d966931a856df95f4976/Tests/ExperimentsV2Tests.cs) `DatasetRouter_Predict_AfterTraining_ReturnsBoolVector` trains k=1 on five identical pairs and checks only the length 6. `E22_Run_SufficientFiles_ProducesResult` uses ten variations of one `NullGuardSource` and checks the ID/range of the metric. These are useful smoke contracts, but they do not assert that the choice of datasets is correct before/after the training.

The limit of the novelty check: the recursive Tests tree, the listed checks of `ExperimentsV2Tests` and a search for `PredicateDatasetRouter`/`E22` in `TrainableRouterOrchestrationTests.cs`, `MultiSubPhaseRouterLearnedAuthorityTests.cs`, `PromptRoutingInputCompilerUnitTests.cs`, `CodeDocumentationRoutingFlowTests.cs` were checked. The latter check other learners/boundaries; E22 is not found in them. This is a limited check of the relevant coverage, not a statement that every test of the repository has been read.

## 2. Which code writes and reads the learned state

The native path of the original experiment:

`C# source → SemanticCompiler.LogicExtractor.Extract → int[] active predicate IDs → PredicateDatasetRouter.AutoLabel(TRAIN source) → PredicateDatasetRouter.Train → PredicateDatasetRouter.Predict(EXAM predicate IDs) → bool[6]`.

The exact sources:

- [GlobalUsings.cs](https://github.com/lubochka/llm_mvp_core/blob/7eab1172bb3787eed9c1d966931a856df95f4976/35.ExperimentsV2/GlobalUsings.cs): E22 uses the alias `SemanticCompiler.LogicExtractor` from project12. `SemanticCompiler29.LogicExtractor` is another extractor, a substitution is forbidden.
- [LogicExtractor.cs](https://github.com/lubochka/llm_mvp_core/blob/7eab1172bb3787eed9c1d966931a856df95f4976/12.SemanticCompiler/Compression/LogicExtractor.cs): unites Level3 AST predicates and Level2 semantic ops; adds the textual FAIL/NULL_GUARD. This is a sequence of active ID0–21, not a coordinate vector of ±1.
- [SemanticTokenizerPipeline.cs](https://github.com/lubochka/llm_mvp_core/blob/7eab1172bb3787eed9c1d966931a856df95f4976/12.SemanticCompiler/Compression/SemanticTokenizerPipeline.cs): with fewer than four AST predicates Level3 is replaced by Level2. All texts below have at least four AST predicates. The executor does not simplify them to expression snippets.
- [PredicateDatasetRouter.cs](https://github.com/lubochka/llm_mvp_core/blob/7eab1172bb3787eed9c1d966931a856df95f4976/22.AgentAlgorithms/Context/PredicateDatasetRouter.cs): `Train` clears the table and `AddRange` keeps references to the passed arrays; `Predict` really reads the table. An empty table returns all six true; k=3 takes the three nearest Jaccard sets and sets a bit at `votes > 3 / 2`, that is, at least 2 votes.
- [E22DatasetRouter.cs](https://github.com/lubochka/llm_mvp_core/blob/7eab1172bb3787eed9c1d966931a856df95f4976/35.ExperimentsV2/Experiments/E22DatasetRouter.cs): the actual baseline is top3freq, despite the old description all-datasets in the header. The timing does not include acquisition/extraction; these are sections of readout/scoring, not the time of the whole training.

`Train` is a replacement of the full snapshot of the training table, not an append and not an update of numeric weights. Here there is one fit of all six rows on a new instance. The arrays do not change after they are passed; the derived labels/predicates and their digest are recorded in the receipt. A second `Train` for the sake of each assertion is forbidden.

Jaccard turns the sequence into `HashSet<int>`: the order and the repetitions are lost. This test does not prove support of the order of a sentence/AST. Deterministic source labels and feature extraction are kept as the current boundary of the experiment; this plan does not recognize them as a universal routing architecture and does not carry the rules of `Contains` into a new runtime selector.

[The established boundary of the corpus](../66-e22-corpus-lineage-and-positive-run-boundary.md): the exact450 texts/order/hashes, the per-file labels and the trained table are not restored. The native router has no save/load API. Therefore **a restore is impossible with the available artifacts/API**; exactly one minimal fit of a new fixed fixture and a reuse of the same in-memory instance are assigned. Serialization of `_train`, reflection injection, an "old checkpoint" and a promise to reproduce 0.5646 are forbidden. This test chooses no new model, LoRA, DPO or external LLM.

## 3. The exact future files

| File | Content/role |
|---|---|
| `Tests/Fixtures/ExperimentFixes/v1/PredicateDatasetRouter/train.json` | Six ID/source/author-label rows from section 4; the native AutoLabel of each row is checked for equality with the author label |
| `Tests/Fixtures/ExperimentFixes/v1/PredicateDatasetRouter/eval-inputs.json` | Four ID/source from section 4; without labels, expected neighbors, route hints |
| `Tests/Fixtures/ExperimentFixes/v1/PredicateDatasetRouter/panel-gold.json` | Four ID/author-gold from section 4; read only by the scorer after all before/after outputs are saved |
| `Tests/Fixtures/ExperimentFixes/v1/PredicateDatasetRouter/provenance.json` | `fixture_id=predicate-dataset-router-native-v1`, author-source=this card, learner/producer identities, TRAIN/EXAM IDs, the real SHA256 of the files, source snapshot, state_kind=`single-fit-in-memory-table`, historical 450=`not_reconstructed` |
| `Tests/ExperimentFixes/PredicateDatasetRouterLearningTests.cs` | One class, one `[Fact] NativeFitChangesIndependentHeldoutDatasetMasks`; a call of the real learner through the existing project reference to 22, not a copy of the class |
| `Tests/ExperimentFixes/PredicateDatasetRouterPanelScorer.cs` | Eval-only exact-row/bit, TP/FP/FN/support/F1 for each bucket, macro6 and a baseline comparator; learner/scorer are separate |

Use the common [fixture loader 02](02-learning-state-and-fixtures.md) if it is created by the moment of the implementation; otherwise create exactly the `Tests/ExperimentFixes/ExperimentFixtureLoader.cs` assigned there. The fixture reads the sources as data, it does not compile them into a new runtime host. The encoding of all new JSON is UTF-8, the source lines are LF, without normalization of identifiers and hidden data augmentation. SHA256 is taken from the really written bytes; a hash invented in advance is not needed. The full texts below are the author's future regression fixture, **not extracted rows of the historical 450**.

The passport satisfies all fields of 02 §1 precisely for `state_kind=single-fit-in-memory-table`:

| Fields of the manifest | Exact value/rule |
|---|---|
| `source_commit`, `source_paths` | Native/historical snapshot `7eab1172bb3787eed9c1d966931a856df95f4976`; the exact source paths of section 2 and the two raw paths of section 1. The new panel is not attributed to this old commit |
| `fixture_authority_card`, `fixture_authority_commit` | The path of this card 27 and the actual commit of its published version, recorded at the future transfer; not `latest`. This is a separate provenance of the author's data |
| `topic`, `profile`, `learner` | `оркестрация` (orchestration), `D07/dataset-selection-csharp`, `AgentAlgorithms.PredicateDatasetRouter.Train/Predict` |
| `train_ids`, `exam_ids`, `sha256` | Exactly the IDs of section 4 in the stated order; hashes of the real bytes of `train.json`, `eval-inputs.json`, `panel-gold.json`, without self-hashing of the manifest |
| `model_facing_material_digest` | SHA256 of the source bytes of `train.json`: the ordered source/label material consumed by the native producer. A separate `derived_training_material_digest` of the real received int[]/bool[] is saved in the runtime receipt before Train; these two digests are not passed off as one and the same |
| `state_kind`, `donor_path` | `single-fit-in-memory-table`; `not_applicable:no_native_save_load_or_historical_table` |
| `model_identity` | `AgentAlgorithms.PredicateDatasetRouter`, assembly `AgentAlgorithms`, pinned source snapshot, `k=3`, `datasetCount=6`, exact DatasetNames |
| `tokenizer_identity` | `SemanticCompiler.LogicExtractor` from `12.SemanticCompiler`, the same pinned snapshot; this is a source feature producer, not a BPE/neural tokenizer |
| `optimizer_policy`, `rng_policy` | `not_applicable:no_numeric_optimizer`; `not_applicable:deterministic_no_rng` |
| `qualified_metric`, `historical_limitations` | The historical E22 macro-F1 with both raw results; the new panel is `not_measured`. The Historical450 table/texts/order/hashes are not restored, positive TypeScript/Tests are not proven, the feature order is lost |

The common loader chooses **precisely this** native state-kind branch: it checks the fixture bytes/schema, returns immutable source/labels, then one native cold fit of section 6. It does not call the neural donor resolver, does not require an H512 trained-before, optimizer/RNG or pretrained weights and does not train a hidden bootstrap. The native before is a concrete observation of the empty table; a nonzero training result is obligatory after the fit. An unknown state kind is a failure, not a default neural/acquisition fallback.


## 4. The frozen set of one topic

The order of the buckets is unchanged: `[Generic, CSharp, TypeScript, BugFix, Orchestration, Tests]`. The rule of the author gold: a full C# file is available to Generic/CSharp; an explicit guard with an exception gets BugFix, a pipeline that processes a collection gets Orchestration. These assignments are a contract of the synthetic panel set here, not an independent human assessment of the historical corpus. The panel has no positive TypeScript/Tests; it is forbidden to claim their recall or a multi-language transfer.

| ID | Split | The bool vector set in advance |
|---|---|---|
| tr-b01 | TRAIN | `[true,true,false,true,false,false]` |
| tr-b02 | TRAIN | `[true,true,false,true,false,false]` |
| tr-b03 | TRAIN | `[true,true,false,true,false,false]` |
| tr-o01 | TRAIN | `[true,true,false,false,true,false]` |
| tr-o02 | TRAIN | `[true,true,false,false,true,false]` |
| tr-o03 | TRAIN | `[true,true,false,false,true,false]` |
| ev-b01 | EXAM gold | `[true,true,false,true,false,false]` |
| ev-b02 | EXAM gold | `[true,true,false,true,false,false]` |
| ev-o01 | EXAM gold | `[true,true,false,false,true,false]` |
| ev-o02 | EXAM gold | `[true,true,false,false,true,false]` |

The exact source strings, including the namespace `Corpus` (do not rename it to `Fixture`, which the semantic prefix `fix` would turn into PROCESS_OP):

**tr-b01**

```csharp
using System;
namespace Corpus;
public static class GuardAlpha
{
    public static object Keep(object value)
    {
        if (value is null) throw new ArgumentNullException(nameof(value));
        return value;
    }
}
```

**tr-b02**

```csharp
using System;
namespace Corpus;
public static class GuardBeta
{
    public static object Keep(object value)
    {
        if (value == null) throw new ArgumentNullException(nameof(value));
        return value;
    }
}
```

**tr-b03**

```csharp
using System;
namespace Corpus;
public static class GuardGamma
{
    public static object Keep(object value)
    {
        if (null == value) throw new ArgumentNullException(nameof(value));
        return value;
    }
}
```

**tr-o01**

```csharp
using System;
namespace Corpus;
public static class PipelineAlpha
{
    public static int Process(int[] values)
    {
        if (values is null) return 0;
        var total = 0;
        foreach (var value in values) total += value;
        return total;
    }
}
```

**tr-o02**

```csharp
using System;
namespace Corpus;
public static class PipelineBeta
{
    public static int Handle(int[] values)
    {
        if (values == null) return 0;
        var total = 0;
        foreach (var value in values) total += value;
        return total;
    }
}
```

**tr-o03**

```csharp
using System;
namespace Corpus;
public static class PipelineGamma
{
    public static int Execute(int[] values)
    {
        if (null == values) return 0;
        var total = 0;
        foreach (var value in values) total += value;
        return total;
    }
}
```

**ev-b01** — a new local declaration that the TRAIN guard does not have.

```csharp
using System;
namespace Corpus;
public static class GuardDelta
{
    public static object Keep(object value)
    {
        var present = value;
        if (present is null) throw new ArgumentNullException(nameof(value));
        return present;
    }
}
```

**ev-b02** — a new ordinary branch that the TRAIN guard does not have.

```csharp
using System;
namespace Corpus;
public static class GuardEpsilon
{
    public static object Keep(object value, object alternative, bool left)
    {
        if (value is null) throw new ArgumentNullException(nameof(value));
        if (left) return value;
        return alternative;
    }
}
```

**ev-o01** — a condition inside the loop that the TRAIN pipeline does not have.

```csharp
using System;
namespace Corpus;
public static class PipelineDelta
{
    public static int Process(int[] values)
    {
        if (values is null) return 0;
        var total = 0;
        foreach (var value in values)
        {
            if (value > 0) total += value;
        }
        return total;
    }
}
```

**ev-o02** — a call inside the loop that the TRAIN pipeline does not have.

```csharp
using System;
namespace Corpus;
public static class PipelineEpsilon
{
    public static int Perform(int[] values)
    {
        if (values is null) return 0;
        var total = 0;
        foreach (var value in values) total += Math.Abs(value);
        return total;
    }
}
```

`ev-o02` contains a dot in `Math.Abs` but also `is null`, therefore the current `NeedsNullCheck` does not add BugFix. This is not used to compute the EXAM gold: its vector is already set by the table. The native AutoLabel is called only on the six TRAIN rows. If the TRAIN auto-label and the frozen author label do not match, the test fails with both versions; it is forbidden to silently replace the label and train again.

## 5. The verifiable geometry of the features, not a result of a launch

Below is a **manual static analysis of the current extractor**, so that a reviewer can check that the fixture is executable. During the future test the learner receives only the real full arrays `LogicExtractor.Extract(source).Value.ToArray()`, including the repetitions and the order. The lists below are separate diagnostic assertions on `Distinct().Order()`, they are not submitted instead of the result of the native producer.

| Rows | The expected set of active IDs after the native extraction |
|---|---|
| tr-b01–03 | `{0,1,5,8,9,11}` |
| tr-o01–03 | `{0,1,2,6,7,11,17}` |
| ev-b01 | `{0,1,5,6,8,9,11}` |
| ev-b02 | `{0,1,5,8,9,10,11}` |
| ev-o01 | `{0,1,2,6,7,10,11,17}` |
| ev-o02 | `{0,1,2,6,7,9,11,17}` |

Here 0=NULL_GUARD, 1=FAIL, 2=ITERATE, 5=THROW, 6=DECLARE, 7=ASSIGN, 8=CREATE, 9=CALL, 10=BRANCH, 11=RETURN, 17=PROCESS_OP. In a guard FAIL 1 is also added by the textual `throw new`; `nameof` is InvocationSyntax/CALL 9. The pipeline `Process`/`Handle`/`Execute`/`Perform` give the semantic PROCESS_OP 17. The three TRAIN inside each family have one set, but every EXAM differs from all TRAIN both in the source bytes and in the set of features. This is a small near-neighbor test of the acquisition of two patterns, not a promise of generalization to new classes of programs.

The example ev-b01: to each guard the distance is `1 − 6/7 = 1/7`; to each pipeline it is `1 − 4/10 = 3/5`. The three nearest are guards, three identical votes give the mask G/C/BugFix. The example ev-o01: to each pipeline it is `1 − 7/8 = 1/8`; to each guard it is `1 − 3/11 = 8/11`. The three nearest are pipelines. At the boundary k=3 there is no equality of distances between different label groups; the order of identical neighbors inside a group does not affect the answer. The other two EXAM keep the same gap. These fractions are an arithmetic consequence of the given sets, **not measured results of a native launch**.

Before Train check the syntax of each of the 10 texts through `Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree.ParseText(source).GetDiagnostics()` and reject any `DiagnosticSeverity.Error`; this is an ingress guard of the test, the native extractor itself does not provide a separate parse-error receipt. Then assert: all 10 extraction successes/nonempty, the exact sets above, the TRAIN/EXAM source hashes are separate, not one EXAM feature set equals a TRAIN one, all 6 masks have exactly the length 6, the bucket names match. A Parse/extraction/schema mismatch is `fixture_contract_mismatch`, an end with a concrete assertion and the raw result; without a silent skip, a fallback, an enlargement of the set, a label rewrite or a new fit. The existing E22.Run with its skipping of unsuitable rows is intentionally not called here: the split and the admission are fixed by the card.

## 6. The sequence of one acquisition and reuse

1. Read source/manifest without the EXAM gold; verify the real production type `AgentAlgorithms.PredicateDatasetRouter`, the assembly `AgentAlgorithms`, the project reference 22. The producer is `SemanticCompiler.LogicExtractor`, not a source-linked copy and not project 29. Perform 10 syntax prechecks, 10 native extractions once and 6 native TRAIN AutoLabel, compare them with section 5 and with the author labels.
2. Create one `new PredicateDatasetRouter(k:3, datasetCount:6)`. Pass the four EXAM query arrays to `Predict`, save the four before masks. The empty table is really used; do not put in the all-true output by hand.
3. Compute the eval-only baseline top3freq from the six TRAIN labels: the frequencies are `[6,6,0,3,3,0]`. On a tie of 3 choose the smaller dataset index, like the stable `OrderByDescending` in the original E22; the mask is `[true,true,false,true,false,false]`. This is a comparator, not a runtime override or the training of a second learner.
4. Call the native `Train` once with the full six pairs. Do not give the learner the ID, the source path, the family tag, the EXAM gold or the expected neighbor. Do not mutate the passed arrays after that.
5. On the same trained instance receive the four after masks once on the same EXAM arrays. Save all raw outputs, then let the scorer read `panel-gold.json`. All assertions and metrics read one receipt; they do not make new `Train`/`Predict`.
6. Check by the saved digests that the passed TRAIN arrays and the EXAM arrays are unchanged; save the actual number of Train/examples/Predict and the timings. The in-memory trained instance is held until the end of the one test/receipt. To another test that needs this same panel in this process pass the ready receipt, do not create a new fit. Do not add any checkpoint writer/API.

**The training budget:** 1 native Train, 6 presented pairs, 10 syntax prechecks, 10 source extractions, 6 TRAIN AutoLabel, 4 before + 4 after = 8 native Predict; 0 neural updates, 0 external model calls, 0 retries, 0 additional training hosts; only two assigned processes `dotnet test`: the baseline and the after. There is exactly one new test method. After the implementation the compatible smoke tests add 0 Train, 2 AutoLabel and 1 cold Predict; the total of the after-filter is 1 Train / 6 pairs, 10 syntax prechecks, 10 Extract, 8 AutoLabel, 9 Predict. The obligatory baseline before the new files launches the same three old smoke tests and adds 0 Train, 2 AutoLabel, 1 cold Predict. **In total for the full assigned baseline+after lifecycle: 1 Train / 6 pairs, 10 syntax prechecks, 10 Extract, 10 AutoLabel, 10 Predict; 3 baseline + 4 after = 7 test executions, of them one new test.** The common runtime deadline of both filters is 120 seconds, the build is separate; an increase of the budget does not replace diagnostics. The numbers are limits of the future launch, no training is performed now.

## 7. The metrics and the criteria of the future coverage

Distinguish the exact-row accuracy (all 6 bits are correct) and the bit accuracy (correct bits of 24). For each of the 6 buckets record support/TP/FP/FN/precision/recall/F1. With a zero denominator precision/recall=0; F1=0 with a zero sum precision+recall. Macro-F1 is the average **over all 6**, including TypeScript/Tests with support 0. These two classes must not be removed from the denominator for the sake of a prettier result. Also output the false positives, the false negatives, the extra selected datasets, the errors of extraction/admission and the rows where any value deteriorated. Separately take `Stopwatch.GetTimestamp` and `GC.GetAllocatedBytesForCurrentThread` around the extraction, the only Train and each readout section on one synchronous thread; without repetitions for the sake of the timing. Small wall/allocated deltas are observed costs of this run, not a stable benchmark.

The next table holds **the set expected gates**, derived analytically from the frozen corpus and the native contracts; not one value is presented as a new measurement:

| State/comparator | Exact rows | Correct bits | Macro-F1 six buckets | FP / FN |
|---|---:|---:|---:|---:|
| Native empty before / all-true | 0/4 | 12/24 | 5/9 | 12 / 0 |
| Eval-only top3freq | 2/4 | 20/24 | 4/9 | 2 / 2 |
| Native after one fit | 4/4 | 24/24 | 2/3 | 0 / 0 |

The training must give a nonzero correct result and a substantive growth against its own before **and** against the independent top3freq. A constant all-true, a constant majority mask or answers of length 6 cannot pass this gate. All-true here is not an OOD rejection. The expected per-bucket F1 after the fit is `[1,1,0,1,1,0]`, the support is `[4,4,0,2,2,0]`: new positive TypeScript/Tests are not checked. The timing for six small rows does not become proof of performance on the historical 450.

If the actual launch gives a partial useful gain and a failed assertion, report separately both the gain on the concrete metric and the gate that was not met; do not hide the improvement behind the word FAIL, do not rewrite the oracle for PASS. If after has 0 correct rows and there is no substantive useful acquisition, this is not a successful training coverage; do not add a margin/proxy story. A new diagnostic of the corpus/producer or a new hypothesis is not launched automatically in this card.

## 8. What to do with the existing/failing tests

Keep `DatasetRouter_AutoLabel_CSharpSource_HasCSharpFlag`, `DatasetRouter_AutoLabel_TestSource_HasTestFlag`, `DatasetRouter_Predict_EmptyTraining_ReturnsAllTrue`, the existing length smoke and the two `E22_Run_*`. The new test **adds** a semantic acquisition gate, it does not replace the old asserts by a common metric and does not delete the archive of the experiment.

No fresh failing runs were launched in this documentary work, and none are claimed. For the future transfer the classification is exact:

- If the build fails on archived duplicate types, first apply the already assigned [02§10](02-learning-state-and-fixtures.md) scoped compile-boundary repair after a check of the actual Compile items. Do not include the archived RP01-MICRO source in the test project, do not correct the whole solution along the way.
- If the fixture/producer schema assertion fails, save the concrete diff IDs/labels; manual predicate IDs, a replacement of the EXAM oracle by the native AutoLabel or an exclusion of an inconvenient row are forbidden. Discuss an evidence-bound delta of this card before a new acquisition.
- If Train/Predict returned a wrong mask with valid data, leave the test red and name the native `Train`/`Predict`/`JaccardDistance` as the exact consumer/writer for a separate candidate of a correction. This plan does not permit changing the algorithm, the majority threshold, k or the dataset labels to get PASS.
- If an old smoke test failed, restore its former independent contract; no `Skip`, no softening of the assertion, no private-field injection and no copy of the learner. A new code fix requires a measured ground and a separate decision of the owner.

## 9. The future command, the result and the waiting

From `C:/Projects/llm_mvp_core`, in the obligatory order of 03: first, after the check of the build prerequisite, perform the baseline **before the new test/fixture files are created**:

```powershell
dotnet test Tests/LlmFromScratch.Tests.csproj -c Release --filter "FullyQualifiedName~E21E22E23E24Tests.DatasetRouter_AutoLabel_CSharpSource_HasCSharpFlag|FullyQualifiedName~E21E22E23E24Tests.DatasetRouter_AutoLabel_TestSource_HasTestFlag|FullyQualifiedName~E21E22E23E24Tests.DatasetRouter_Predict_EmptyTraining_ReturnsAllTrue" --logger "trx;LogFileName=TEST-E22-baseline.trx" --results-directory artifacts/fbe/TEST-E22/attempt-0001/baseline
```

After the implementation of the exactly assigned new files perform the after-filter:

```powershell
dotnet test Tests/LlmFromScratch.Tests.csproj -c Release --filter "FullyQualifiedName~PredicateDatasetRouterLearningTests|FullyQualifiedName~E21E22E23E24Tests.DatasetRouter_AutoLabel_CSharpSource_HasCSharpFlag|FullyQualifiedName~E21E22E23E24Tests.DatasetRouter_AutoLabel_TestSource_HasTestFlag|FullyQualifiedName~E21E22E23E24Tests.DatasetRouter_Predict_EmptyTraining_ReturnsAllTrue" --logger "trx;LogFileName=TEST-E22.trx" --results-directory artifacts/fbe/TEST-E22/attempt-0001/tests
```

The fixed result root: `artifacts/fbe/TEST-E22/attempt-0001/`. The baseline TRX is in `baseline/`, the after TRX is in `tests/`; the existence of these directories or of `build/` **does not mean that the acquisition was already performed**. All new training artifacts are separate, in `learning/`: `ownership.json`, `fixture-receipt.json` (source/derived arrays/digests/budget), `outputs.json` (ID/before/after/top3freq), `metrics.json` (all axes and supports), `status.json`, the Russian `report.md`.

Before each command the executor checks the handle/terminal status of the previous tool and makes sure that no other run of this card is alive. Before the after-command a read-only preflight checks `learning/`: if `ownership.json`, `status.json` or any former training outputs already exist, a new acquisition is not launched; the former receipt/terminal state is read. The absence of these files does not permit repeating the command when the status of the former handle is unknown. The existing `build/`, `baseline/`, `tests/` are preserved. Unexpected files outside the assigned containers give a concrete conflict, not a cleanup.

The first action of the new fixture, before the source extraction and before Train: create `learning/` and **atomically open `learning/ownership.json` through `FileMode.CreateNew`, `FileAccess.Write`, `FileShare.None`**, write the new run ID, the PID and the start UTC. An existing ownership or training outputs mean a refusal without Train; do not overwrite them. This marker protects from a parallel/repeated fit. The parent `attempt-0001`, created earlier by logger/build/baseline, does not block the creation of the first ownership. The status after the ownership is taken is running; the terminal success/failure with the stage and the exception is saved in `finally`. An emergency exit without finally is established by the tool handle/exit, not by an absent file. A new `attempt-0002` is not chosen automatically.

The Fixture paths/result root are formed from the checkout: going up from `AppContext.BaseDirectory` to the first ancestor with `Tests/LlmFromScratch.Tests.csproj` and `22.AgentAlgorithms/AgentAlgorithms.csproj`; the absence of such a root is a concrete failure, without a search over the whole disk or a substitution of a Windows path. The scorer does not know the TRAIN path; it compares the saved outputs with the separate gold. The historical results are not opened for writing. The baseline TRX must contain exactly 3 old tests, the after TRX exactly 4, of them 1 new; zero discovered tests is an error, not PASS.

The executor reads the real schema of the tools in advance. A return of `session_id` from exec means to wait for the same process through the regular `write_stdin`; a running cell, through the regular `wait`. One bounded wait is not longer than 60 seconds, in the same turn until the terminal exit/deadline, with short meaningful updates. Do not use a repeated reading of one file as a polling replacement for waiting, `Start-Sleep` without verified semantics, a relaunch or a final «жду» (waiting) while a permitted process is alive.

The report is in Russian, according to 03: what exactly was learned/not learned → the original positive E22 and the limitations of 450 → the fixed topic and schema → the real before/after for each row and the two baselines → all 6 bucket supports/metrics/deteriorations → the costs and the budget → the absence of a restore API and the actual reuse → the exact tests/command/terminal status → the candidate or blocker and the next ID from the current registry. The historical raw, the analytical expected gates and the new measured run have different explicit captions.

## 10. The boundary with the prompt→domain E2E

TEST-E22 accepts a **C# source** and returns a **mask of datasets**. The input here is not a user prompt; the output is not the ID of a domain and not the result of a domain receiver. [FIX-E2E](20-prompt-domain-e2e.md) still holds the separate plan of an external learned prompt selector, of passing the payload to the correct domain and of checking its result. A positive TEST-E22 does not count as an execution of FIX-E2E.

On the checked path the consumer of E22 is `E22DatasetRouter.Run` itself; in the new regression test it is the native `Predict`. An ordinary product prompt-routing consumer is not established by this study and is not introduced. [E24AttributedRouter](https://github.com/lubochka/llm_mvp_core/blob/7eab1172bb3787eed9c1d966931a856df95f4976/35.ExperimentsV2/Experiments/E24AttributedRouter.cs) really makes a Train at PredicateDatasetRouter, but the enhanced readout uses another `AttributedSegmentRouter`. Therefore E24 does not serve as evidence that precisely this learned state is used. Wiring/adapter/a new architectural role are not added under the guise of test coverage.

## 11. The skills and the exact prompt for the future executor

The model of the executor is the same current default, without an override. The trainable object is the native memory-based PredicateDatasetRouter, not an external LLM. Before changes read the current `AGENTS.md`, `CLAUDE.md`, this card and 02/03, then the skills from `docs/skills`: `architect-behavior-classifier-SKILL.md`, `trainable-architecture-decision-SKILL.md`, `intent-to-plan-SKILL.md`, `phase-planning-SKILL.md`, `plan-review-SKILL.md`, `code-examination-SKILL.md`, `generated-code-review-SKILL.md`, `test-integrity-SKILL.md`, `claim-verification-SKILL.md`, `prompt-patch-authoring-SKILL.md`, `human-communication-GLOSSARY.md`, `human-readable-architecture-audit-SKILL.md`. Write down the actual skill_load_status; do not present a skill that another agent read as your own reading. The plan and the code are checked at the corresponding stages; now the stage is only the documentary one.

The ready Russian work order:

> The current entry of this task to hand over (02.11.2026): read in full the card C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/27-predicate-dataset-router-learning-coverage.md. A fresh full reading of AGENTS/CLAUDE and of the main skill stack: C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/120-executor-context-and-test-repair-contract-2026-11-02.md, §1; additional roles and the result of their application: C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/experimets/40-effective-executor-context-2026-11-02.md, §2; the check of applicability and the analysis of failures: C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/experimets/codex-42-postmerge-executor-checks-2026-11-02.md. The short lists of skills below only supplement this entry. Only the ID/stage directly assigned by the user is executed; the old imperative "implement/launch" does not permit execution under a documentary order. The data, one factor, the model, the commands, the budget and the good/bad examples are taken from this full card; an unresolved contradiction is not resolved by fitting gold, by new training or by a mechanism of another owner.
>
> Perform only TEST-E22 after the owner assigns the stage of the test implementation. Create exactly the files of section 3 and the source/gold of the panel of section 4; use the native SemanticCompiler.LogicExtractor and AgentAlgorithms.PredicateDatasetRouter through ordinary references. Do not change production, k=3, the labels schema, the existing experiments and the old smoke tests. WRONG: submit a hand-coded int[], compute the EXAM gold by AutoLabel, call Train at each assert, repeat the fit because the results are delayed, call the new panel replay450 or a prompt→domain E2E. CORRECT: 10 syntax prechecks, 10 native extractions, 6 TRAIN AutoLabel with independent frozen labels, 1 native Train / 6 pairs, 4 before + 4 after on the same instance, a separate frozen EXAM scorer and both baselines, a saved raw/receipt and all deteriorations. All assumed values of section 7 are at first gates, a numeric result appears only after a terminal native run. For the fit there is no saved donor/API restore; do not invent it and do not add serialization. Do not widen the set or the budget. First perform exactly three old baseline smoke tests according to section 9; the after-filter contains them and one new test. For the acquisition atomically create a new learning/ownership.json; the parent directory from logger/baseline alone is not a conflict, existing acquisition marker/outputs forbid a new fit. After the actual execution present a Russian report according to 03; recognize a useful improvement of any axis on this axis/profile and at the same time show the gates that were not met. With a tool handle wait by the regular bounded wait in the same turn, do not finish the turn before terminal/deadline and do not launch a duplicate. On a conflict of files/schema save the facts, do not correct production in bypass of the card. Take the next ID only from the current registry.

## 12. The obligatory STOP/NEXT

**On a direct STOP/NEXT or an assignment of the next ID immediately cease the former card. It is forbidden to continue its report, to correct its code/tests, to commit, to repeat the run or to perform a cleanup under the pretext of completion.** Report only the already confirmed state; at STOP do not take new actions, at NEXT go to the exact ID of the registry. Do not delete old experiments and results. The waiting for a live permitted process without such an instruction is performed by the regular wait until terminal/deadline in the same turn; the waiting is not replaced by a final answer, bad requests or an endless polling of one tool.

<!-- TRANSFER-Q50-PANEL-2026-11-24:START -->
## Note of 24 November 2026 (executor): the frozen panel is transferred into permanent checks

Everything written above this note is preserved as it is; this is an appended observation, not an edit of the former text.

**What was done.** The panel assigned by the setup sections of this card (the exact future files, the frozen set of one topic, the verifiable geometry of the features, the sequence of one training and the metrics of the coverage; numbers 3, 4, 5, 6 and 7 in the card) has become a permanent check in the repository. One check file with one method was added, `Tests/ExperimentFixes/PredicateDatasetRouterLearningTests.cs`, the method `NativeFitChangesIndependentHeldoutDatasetMasks` (563 lines, 40538 bytes), and four fixtures in `Tests/Fixtures/ExperimentFixes/v1/PredicateDatasetRouter/`: six training rows with the author's labelling (`train.json`, 2951 bytes, fingerprint `4f2f01b3c6c59e5e8cdd1360916405768f6e919ebbbd1a9d6f626af0f5a71332`), four exam sources without labelling (`eval-inputs.json`, 1871 bytes, `105d8f027df337d6d55bc60e640c78b0d4b7dab2c8f85ca3f6679bb6e7bfaec6`), the reference of the panel (`panel-gold.json`, 1450 bytes, `0b6f0bf238fa98671fa438b517a8a0f002a36e7d684b51a35934809d7f15dada`) and the passport of provenance (`provenance.json`, 5061 bytes, `26b8b875a4ec84a9ac84e895ac2e7ebaa34b87ccc675a5f1645dd6b395c1c388`). The product code of the router and of the semantic compiler was not changed.

**The whole chain is run through** in one method: a source in the language C# → the logic extractor from the semantic compiler project number 12 (`SemanticCompiler.LogicExtractor`, assembly `SemanticCompiler`) → the native labelling of the router (`AutoLabel`) → ONE training with six pairs → four predictions on the same instance → a mask of six values. The real type is checked by the name of the assembly inside the check itself: the router from the assembly `AgentAlgorithms`, the extractor from the assembly `SemanticCompiler`, and not from the assembly of the semantic compiler project number 29 (`SemanticCompiler29`).

**The actual numbers of one run.** Earlier these were the set thresholds of the section of the metrics and the criteria of the coverage (number 7 in the card), now they are a measured result:

| State | Exact rows | Correct values | Measure of agreement over six buckets | False inclusions and omissions |
|---|---:|---:|---:|---:|
| Before the training, empty memory | 0 of 4 | 12 of 24 | 0.555556 | 12 and 0 |
| Comparator by the three most frequent buckets | 2 of 4 | 20 of 24 | 0.444444 | 2 and 2 |
| After one training of six pairs | 4 of 4 | 24 of 24 | 0.666667 | 0 and 0 |

The support of the buckets after the training is 4, 4, 0, 2, 2, 0; the measure of agreement by buckets is 1, 1, 0, 1, 1, 0. All six native labellings matched the frozen author's labelling. The manual static analysis of the features from the section of the verifiable geometry of the features (number 5 in the card) is confirmed by the live extractor for all ten rows: not one of the ten expected sets diverged from the actual one, and not one exam set of features matched a training one.

**How to read these numbers so as not to take them for a general rule.** Of the twenty-four values of the panel sixteen are constant in all four exam rows: the buckets general and C# are true everywhere, the first one simply because the length of the source is over a hundred characters, the second one because the text has the word `namespace`; the buckets TypeScript and "tests" are false everywhere. Therefore the real learned distinction is a guard that throws an exception against a processor of a collection, that is, eight values on four rows. The move from zero exact rows to four of four is real, and it beats the independent comparator by the three most frequent buckets, but this is the acquisition of two patterns on near neighbours, not a general rule of choosing datasets.

**The sensitivity control reddened by a difference of values and not by a refusal.** The mapping of the exam sets was shifted by one position modulo; the check failed by a comparison of values: expected `после обучения=110100` (after the training=110100), actually `110010` on the second exam row with a guard (ev-b02). There is no exception, no refusal and no crash in this reddening. The source was returned bytewise: the fingerprint before the breakage and after the return matched (`ec5c509c083b9937d60316bffa98781eb2cc003cc19a25b5629753ebb94b5016`), 0 remnants of the breakage, after a forced rebuild the run is green again.

**The runs** in release mode, each preceded by a forced rebuild without increment of the product project and the project of checks: the original three old checks before the new files appeared, 3 of 3; after the implementation the new one plus the three old ones, 4 of 4 in 11.4 seconds; the breakage, 1 failed of 1; the return, 4 of 4 in 5.7 seconds. The discovery of the checks by names was taken before each run, the exit codes were taken by separate commands, all are zero except the intentionally red step.

**The common build prerequisite was performed separately** according to the section of the common build prerequisite of the states and fixtures contract (number 10 in the contract file `02-learning-state-and-fixtures.md`): four evaluation calls without a build, all four exit codes are zero. The project of checks really references the project of the second-generation experiments: one reference of forty-nine, and precisely it makes the prerequisite applicable. The compilation of the experiments project contains 119 files, exactly three archived paths, and all three are the intentionally included set `NKu01`; there are no superfluous archived copies that would give a conflict of types with the same name. The names of the assemblies: the checks are `LlmFromScratch.Tests`, the experiments are `ExperimentsV2`, the router is `AgentAlgorithms`, the semantic compiler number 12 is `SemanticCompiler`. The project files were not changed by this work, there is no discrepancy of the composition with what the runs had.

**The honest limit of this coverage.** Restoring the state is impossible here: the native router has no entry for saving and loading, therefore the kind of the state stays `single-fit-in-memory-table`, and neither a serialization of the table nor an injection through reflection was added. The historical set of 450 rows, its order and the trained table are not restored; this panel does not reproduce and does not promise the number 0.5646. The panel has no positive examples of the buckets TypeScript and "tests" at all. The Jaccard distance turns the sequence of features into a set, therefore the support of the order is not checked here. The expense of the processor and of the memory was not measured; a separate process of the operating system was not launched; a full run of all checks of the project was not made.

**What remains, in order.**

1. **The permanent automatic test does not close the training run of the section of the acceptance of the training run (number 9 in the card).** The receipts of this section (the ownership file, the receipt of the fixtures, the file of the answers, the file of the indicators, the status file and the Russian report in the directory `learning/`) do not exist, and the check deliberately does not write them: the ownership marker from that section would forbid a second run, while a permanent check must be launched repeatedly. This is a separate one-time task with an ownership marker, not a remainder of this work.
2. **There is no common loader of fixtures.** The reading of the paths, the reconciliation of the fingerprints and the return of the immutable training and exam data live inside the check itself. The next card of this family either builds the common loader assigned by the section of the places of test inputs of the states and fixtures contract (number 1 in the contract file `02-learning-state-and-fixtures.md`) or inherits this decision. This is a decision of the owner, not an omission of the executor.
3. **The recall of the answer for the buckets TypeScript and "tests" is not checked** and cannot be checked: the panel has not a single positive example of these two buckets.

**What is published and what lies locally.** The published head of the branch at the moment of the transfer is `744c8b0d9d`; the passport of provenance refers to it. This work itself (the check file, four fixtures, the evidence and both dated notes) lies locally at the moment of writing the note and is not published; the publication is made by the parent session after a personal check.

The evidence is `artifacts/fbe/TEST-E22/attempt-0001/`: the original run, made before the new files appeared, is in `baseline/`, the run after the implementation, the breakage, the return and the full output are in `tests/`, the receipt of the build prerequisite is in `build/`.
<!-- TRANSFER-Q50-PANEL-2026-11-24:END -->