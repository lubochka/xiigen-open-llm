# 18.CapabilityTraining - implementation documentation

Status WL-01B: the generated transformer-KNN boundary is corrected as retrieval and not learned inference; the Debug/Release builds passed, the targeted set of the three affected test classes passed 53/53 in both configurations.

## 1. A short map for Luba

RP01.01B/A clarifies the numeric part of the exact profile: `DpoTrainer` computes a stable softplus and its derivative, while `StepVector` multiplies the loss and the gradient by the same normalized weight and the existing VectorSignal. The version `response-sum-softplus-signal-weighted-v3` enters the material digest and is saved in `DpoMetrics` for a homogeneous exact set. The legacy average, the JSON with a null version, beta/LR/rank and the production forward/dropout do not change. A mixed set does not receive a false homogeneous v3 identity. B/C below adds the actual recipient and the source-bound state; the identity of the metric by itself does not prove them. The full crash/consumed/reopen experiment stays outside this engineering check.

`18.CapabilityTraining` is the layer that takes a "knowledge edge" from the logical orchestrator, makes a training row out of it, builds chosen/rejected pairs for Direct Preference Optimization (DPO), launches a small LoRA+DPO teaching pass, saves tokenizer/checkpoint/manifest and registers a new transformer-embedding retrieval unit plus a generated flow for a retry. This is not just JSON: the code really calls `DpoTrainer`, `LoraApplicator`, `LlmModel.SaveCheckpoint`, `BpeTokenizer.Save`, registry registration and snapshot/load. But this is still not a proof of product quality: DPO metrics, a manifest and a descriptor prove the wiring and the artifacts and not held-out quality, e2e host quality or a user semantic authority.

An honest boundary: the generated capability is executed here as `ILogicalUnit<string,string>` through transformer embeddings + HNSW + BM25-like/pattern fusion and returns the `Output` of the chosen saved example without generating a new answer. Therefore the registry and the snapshot mark this unit as `IsLearned=false`; DPO really changes the checkpoint, but the runtime KNN wrapper stays retrieval infrastructure for the retry path and not learned inference and not a full `ILearningMachine` with a export/import/continue-training API at Level 5. The code has a generic rejected text of the kind `Do not generate a capability for sub-phase ...`; this is a useful negative for the branch, but it must not be passed off as a high-quality DPO near-miss without a separate evaluation.

### RP01.01B/B-C: the admission of the actual LoRA recipient and the continuation

The exact CodeDocumentation request carries a closed `DpoContinuationProof` through the existing `StableDpoTrainingExecutor` into `LogicalDpoTrainingUnit`. The material capture, the tokenizer/context validation and the check of the external state/proof are performed before the first preparation permit; the checks are repeated after the callback permit. Already installed adapters must have the exact active composition. After the existing preparation and the frozen-reference capture the logical unit passes the actual adapters into the constrained factory of the existing `DpoTrainer`, where the optimizer receives immutable canonical bindings of the real A/B objects.

The preparation rollback keeps the former model/optimizer/RNG snapshots: the local optimizer snapshot is restored by an internal entrance without the requirement of an external manifest proof, with a check of the allowed moment keys. This does not permit a raw continuation. The exact initial route with an explicit suitable RNG cold grant can use the topology already installed by START, only without optimizer/proof/parent provenance/path; the warm route requires the saved pair optimizer/RNG. The legacy condition does not change.

The profile is returned in the existing publication bundle and the execution artifact. The v5 manifest and the real continuation loaders are described in `14-continuous-learning.md` and `26-trainable-router.md`. Narrow synthetic checks verify the wiring and the preservation; the full crash/reopen experiment, the ordinary RP01.01C and scientific training are not claimed (`NOT_MEASURED`).

## Capability DPO pair admission

The capability bridge now closes the fifth product bridge of Prompt 10. `LogicalDpoPreferenceExample` stores the typed author kind for the chosen and the rejected side next to the raw `Prompt`/`Chosen`/`Rejected`. `LogicalDpoTrainingUnit.PrepareExecution` requires both sides and a valid enum before tokenization/optimizer; an absent, one-sided or undefined authorship returns `DPO_PREFERENCE_BOUNDS_INVALID`, creates no checkpoint and does not call the mutation sink.

The fingerprint and the issuer are issued inside `BuildBatch` through `DpoTrainerPairCustoms.CreateAdmitted` over the raw strings before the tokenization. The issuer of this bridge is exactly `LogicalDpoTrainingUnit`. The default profile `legacy-full-sequence-mean-v1` keeps the former `Compact(...)`; the CodeDocumentation profile `segmented-byte-BPE-v2` chosen by the server passes the exact non-empty `Prompt`/`Chosen`/`Rejected` without normalization of spaces and truncation.

In the exact profile `PrepareExecution(preferences, tokenizer, materialVersion)` separately encodes the prompt and both answers, keeps a detached carrier with the digest, the lengths, the real-token masks and the response-target masks. `LogicalDpoTrainingRequest.MaterialVersion` must match the prepared execution. Before the first permission to prepare LoRA the logical unit separates the IDs, the masks and the teaching vector from the prepared caller, compares the state of the tokenizer and the vocabulary/context limits of both models. A mutation by the caller inside the subsequent permission callbacks does not change the consumed pair. An unknown profile, a downgrade, a mismatch of the tokenizer/material or an excess of the context stop the execution before the preparation, the forward and the weight files.

`DpoTrainer.StepVector` really reads the answer masks of this profile and computes SUM with a consistent backward: the target `j` begins with `promptLength`, its prediction is taken from `logits[j−1]`. The prompt serves as the context; padding does not enter the loss. The other producers keep the old profile. Isolated `DpoExactPairMaterialTests` check this wiring and the refusals; an improvement of the Student was not measured (`NOT_MEASURED`), the full RP01.01B/RP01.01C is not closed by this change.

`DefaultLogicalCapabilityTrainer` puts the current branch rows as `DeterministicGenerator`/`DeterministicGenerator` after the already performed `ValidateTrainingBranchProvenance`. Sealed replay rows receive the same deterministic author kinds from the replay attestation/projector. The raw compatibility overload in `AutonomousLearningReplayMixer.BuildPreferences(string, ...)` intentionally stays authorless: such rows are readable as legacy helper output but do not pass the training admission.

There are exactly five product places in the code where `LogicalDpoPreferenceExample` is created. The current rows of `DefaultLogicalCapabilityTrainer` receive the authors `DeterministicGenerator`/`DeterministicGenerator` after a check of the origin. The repeated rows of `AutonomousLearningReplayMixer` receive the same authors from the checked replay passport. `StableDpoTrainingExecutor` of the continuous learning project and `DesignConversionDpoTrainingHandoff` of the model server copy the already chosen authors of both sides from the rich pair without guessing them anew. The fifth place is the old string overload `AutonomousLearningReplayMixer.BuildPreferences(string, ...)`: it intentionally leaves the authors empty for compatibility, therefore `LogicalDpoTrainingUnit.PrepareExecution` rejects its result before the tokenization and the optimizer.

All admitted rows pass through the only common factory `DpoTrainerPairCustoms.CreateAdmitted` inside `LogicalDpoTrainingUnit.BuildBatch`. The passport is computed over the original `Prompt`/`Chosen`/`Rejected` before `Compact(...)` and before the tokenization; there is no parallel public admission factory. The honest current boundary: all five product places of creating a pair are accounted for, and the three changing entrances of the trainer (`Step`, `StepMany`, `StepVector`) require an admission and forbid a paid external model on either side. The point package of this chain at the tip `c325d52a37c8faeb8923fb1d7d44f5f4215ef05c` passed 18 of 18 checks; the full set of tests was not launched and is not declared green.

## 2. UML for draw.io

```mermaid
classDiagram
    class DefaultLogicalCapabilityTrainer {
      +TrainAndRegisterAsync(LogicalCapabilityTrainingRequest, CancellationToken) Task~OperationResult~LogicalCapabilityTrainingResult~~
      +ClearCache() void
    }
    class LogicalDpoTrainingUnit {
      +ExecuteAsync(LogicalUnitRequest~LogicalDpoTrainingRequest~, CancellationToken) Task~OperationResult~LogicalUnitResult~LogicalDpoTrainingResult~~~
    }
    class TransformerEmbeddingKnnLogicalUnit {
      +Train(unitId, unitRole, domainTag, LlmModel, BpeTokenizer, examples) OperationResult
      +ExecuteAsync(LogicalUnitRequest~string~, CancellationToken) Task~OperationResult~LogicalUnitResult~~
    }
    class GeneratedCapabilityFlowFactory {
      +Create(LogicalFlowFactoryRequest) OperationResult~ILogicalFlow~string~~
    }
    class GeneratedCapabilityFlow {
      +ExecuteAsync(LogicalFlowRequest~string~, CancellationToken) Task~OperationResult~LogicalFlowResult~~
    }
    class TeachingRegistryPersistence {
      +Capture(bundleId, rowIndex, units, flows, checkpointRoot) OperationResult~TeachingRegistrySnapshot~
      +LoadIntoRegistries(snapshot, topology, units, flows) OperationResult~int~
      +SaveGeneratedCapabilityManifest(manifest, manifestPath) OperationResult~string~
    }
    class ReplayFusionRanker {
      +Rank(manifests, compiledText, topK) IReadOnlyList~GeneratedCapabilityCheckpointManifest~
    }
    class CapabilityResultTranslator {
      +Translate(knnOutput, subPhase, originalPrompt) string
      +TranslateFromKnnOutput(knnOutput, originalPrompt) string
    }
    class LogicalTeachingTextCompressor
    class AutonomousLearningReplayMixer

    DefaultLogicalCapabilityTrainer --> LogicalDpoTrainingUnit : builds DPO request
    DefaultLogicalCapabilityTrainer --> TransformerEmbeddingKnnLogicalUnit : wraps retrieval unit
    DefaultLogicalCapabilityTrainer --> GeneratedCapabilityFlowFactory : registers retry flow
    DefaultLogicalCapabilityTrainer --> TeachingRegistryPersistence : saves manifest
    DefaultLogicalCapabilityTrainer --> ReplayFusionRanker : optional replay ranking
    DefaultLogicalCapabilityTrainer --> AutonomousLearningReplayMixer : current + replay preferences
    GeneratedCapabilityFlowFactory --> GeneratedCapabilityFlow : creates retrieval retry path
    GeneratedCapabilityFlow --> TransformerEmbeddingKnnLogicalUnit : executes retrieval unit
    GeneratedCapabilityFlow --> CapabilityResultTranslator : human-readable result
    TeachingRegistryPersistence --> TransformerEmbeddingKnnLogicalUnit : fresh-load rebuild
    LogicalDpoTrainingUnit --> LogicalTeachingTextCompressor : compact teaching text

    note for DefaultLogicalCapabilityTrainer "PARTIAL TRAINING INFRASTRUCTURE\nWrites checkpoint/manifest, registers a retrieval unit/flow.\nDoes not prove product quality without held-out/runtime evidence."
    note for LogicalDpoTrainingUnit "FULL teaching unit\nLoRA adapters + DPO StepVector + metric files through ILogicalUnit."
    note for TransformerEmbeddingKnnLogicalUnit "RETRIEVAL UNIT\nTransformer embeddings + HNSW + BM25-like fusion choose the saved output; not learned inference."
    note for GeneratedCapabilityFlowFactory "FULL factory\nIf the retrieval unit is available and the compatibility flag permits, creates a generated flow; otherwise a fallback."
    note for GeneratedCapabilityFlow "FULL retry flow\nCompiles the runtime prompt and calls the retrieval unit."
    note for TeachingRegistryPersistence "FULL persistence utility\nSnapshot/save/load registries and a fail-closed rebuild of retrieval units from checkpoint/tokenizer."
    note for ReplayFusionRanker "FULL deterministic ranking\nBM25-like + predicate overlap for replay manifests."
    note for CapabilityResultTranslator "FULL translator\nHides the machine label behind the sub-phase metadata if there is a topology."
```

### Legend

| Node | What it does | Status |
|---|---|---|
| `DefaultLogicalCapabilityTrainer` | The main trainer: branch -> DPO -> checkpoint/manifest -> registry -> retry flow | Partial trainable infrastructure |
| `LogicalDpoTrainingUnit` | Wraps LoRA+DPO into `ILogicalUnit` | Full teaching unit |
| `TransformerEmbeddingKnnLogicalUnit` | Chooses and returns a saved example output through transformer embeddings, HNSW and fusion scoring | Retrieval unit, not learned inference |
| `GeneratedCapabilityFlowFactory` | Chooses a generated flow or the fallback `UniversalNineNodeDevelopmentFlow` | Full factory |
| `GeneratedCapabilityFlow` | Executes the retrieval unit on the retry path and translates the result | Full flow |
| `TeachingRegistryPersistence` | Saves/reads the snapshot and does a fail-closed rebuild of the retrieval unit/flow | Full persistence |
| `ReplayFusionRanker` | Ranks replay manifests by a deterministic fusion | Full deterministic utility |
| `CapabilityResultTranslator` | Makes a readable result from the topology/sub-phase metadata | Full utility |

### Simulations of the links

| Link | Example input | What happens | Expected result | What must not be accepted as a proof |
|---|---|---|---|---|
| `DefaultLogicalCapabilityTrainer -> LogicalDpoTrainingUnit` | a branch with `missing_sub_phase=4.4`, domain `BUG` | the trainer assembles `LogicalDpoPreferenceExample` and calls batched DPO | a metric file path and `DpoStepCount >= 1` | A DPO metric file does not prove product quality |
| `DefaultLogicalCapabilityTrainer -> TransformerEmbeddingKnnLogicalUnit` | the saved `policy.bin`, the tokenizer, branch plans | embeddings/index are built over the replay + the current examples | the retrieval unit `IsLearned=false`, trust state probationary/trusted | KNN/fusion output is not equal to learned inference or universal reasoning |
| `DefaultLogicalCapabilityTrainer -> GeneratedCapabilityFlowFactory` | subphase `4.4`, retrieval unit registered | the factory `generated-capability-flow-4-4` is registered | a retry can choose the generated flow | a descriptor without a runtime execute does not prove the use path |
| `GeneratedCapabilityFlowFactory -> GeneratedCapabilityFlow` | compatibility flag `UseLearnedUnitWhenAvailable=true`, the unit is found | the factory returns the generated flow | the flow calls the retrieval unit | if the flag is false or the unit is missing, a fallback goes |
| `GeneratedCapabilityFlow -> CapabilityResultTranslator` | unit output `Generated capability...`, the topology contains `4.1` | the translator builds a text from the sub-phase metadata | a human result without a machine label | a beautiful text does not prove accuracy |
| `TeachingRegistryPersistence -> TransformerEmbeddingKnnLogicalUnit` | a snapshot + a manifest with the checkpoint/tokenizer paths | the loader checks the files, loads tokenizer/model/checkpoint, rebuilds the unit | the registry receives unit/flow without retraining | a snapshot JSON without the files checkpoint/tokenizer is not sufficient |
| `ReplayFusionRanker -> trainer replay` | 5 manifests, compiled text `auth guard controller` | score = vector 0.45 + lexical 0.35 + pattern 0.20 | the relevant auth manifest enters the topK | deterministic ranking is not a trained semantic authority |

## 3. Algorithms without code

### Algorithm A: training and registering a capability

| Field | Value |
|---|---|
| Class | `DefaultLogicalCapabilityTrainer` |
| Method | `TrainAndRegisterAsync(LogicalCapabilityTrainingRequest request, CancellationToken cancellationToken = default)` |
| File | `18.CapabilityTraining/DefaultLogicalCapabilityTrainer.cs:93` |
| Input | `LogicalCapabilityTrainingRequest`: run id, original request, `KnowledgeEdgeBranches`, topology, flow registry, unit registry, domain, optional compiled prompt/text |
| Output | `OperationResult<LogicalCapabilityTrainingResult>` |
| Status | Partial trainable infrastructure |

Steps: first the method validates the request, the branches and the registries. If idle scheduling is switched on, it asks `ILogicalTeachingIdleGate`; a busy state returns a successful deferred result without training. Then for every knowledge-edge branch it extracts the sub-phase id, checks it in the topology, builds the training text and a generic rejected text. After this it gathers the replay manifests, computes the repeat count, builds the teaching stack, launches batched DPO through `ExecuteDpoTeachingAsync`, saves the tokenizer/policy checkpoint, builds `GeneratedCapabilityCheckpointManifest`, saves the manifest, trains `TransformerEmbeddingKnnLogicalUnit`, registers the unit and the generated flow factory.

Branches: cancellation -> `CANCELLED`; empty branches -> `KNOWLEDGE_EDGE_BRANCH_REQUIRED`; a busy idle gate -> deferred; a branch without a subphase -> skipped note; DPO failure -> a note without a registration; manifest/unit/flow failure -> a note and a skip of the current subphase. Does not do: it does not prove held-out quality, host e2e quality or a marketplace lifecycle.

### Algorithm B: the LoRA+DPO teaching unit

| Field | Value |
|---|---|
| Class | `LogicalDpoTrainingUnit` |
| Method | `ExecuteAsync(LogicalUnitRequest<LogicalDpoTrainingRequest> request, CancellationToken cancellationToken = default)` |
| File | `18.CapabilityTraining/LlmIngredientLogicalUnits.cs:319` |
| Input | `LogicalDpoTrainingRequest`: policy model, reference model, tokenizer, checkpoint directory, preference examples, LoRA config, optional parent checkpoint |
| Output | `OperationResult<LogicalUnitResult<LogicalDpoTrainingResult>>` |
| Status | Full teaching unit |

Steps: validates models/tokenizer/preferences, applies the LoRA adapters, with a parent checkpoint tries to load it into the policy model, builds `DpoVectorBatch` for every preference, calls `DpoTrainer.StepVector` up to `MaxStepCount` or the convergence stop, gathers `dpo_step_*.json`, returns the counts, the loss, the accuracy, the metric paths and the ingredient ids. Does not do: a metric JSON does not prove that the capability improves a real product scenario.

### Algorithm C: the generated retrieval unit lookup

| Field | Value |
|---|---|
| Class | `TransformerEmbeddingKnnLogicalUnit<TOutput>` |
| Methods | `Train(...)`, `ExecuteAsync(LogicalUnitRequest<string> request, CancellationToken cancellationToken = default)` |
| File | `18.CapabilityTraining/LlmIngredientLogicalUnits.cs:61`, `18.CapabilityTraining/LlmIngredientLogicalUnits.cs:129` |
| Input | tokenizer, tiny `LlmModel`, examples; a runtime input string |
| Output | `LogicalUnitResult<TOutput>` with output, confidence, predicate ids, evidence ids |
| Status | Retrieval unit; learned inference is not claimed |

Steps: `Train` creates `EmbeddingModel`, builds `HnswIndex`, the embedding of every example, saves the ingredient manifest. `ExecuteAsync` compiles the query vector, looks for candidates, computes the fusion score from the vector score (0.45), the BM25-like lexical score (0.35) and the pattern score (0.20), chooses the best example and returns its saved `Output` verbatim. Does not do: it does not generate a new output, is not learned inference and is not a Level 5 `ILearningMachine`.

### Algorithm D: the generated retry flow and the translation of the result

| Field | Value |
|---|---|
| Classes | `GeneratedCapabilityFlowFactory`, `GeneratedCapabilityFlow`, `CapabilityResultTranslator` |
| Methods | `Create(LogicalFlowFactoryRequest request)`, `ExecuteAsync(LogicalFlowRequest<string> request, CancellationToken cancellationToken = default)`, `Translate(...)` |
| Files | `18.CapabilityTraining/DefaultLogicalCapabilityTrainer.cs:721`, `18.CapabilityTraining/DefaultLogicalCapabilityTrainer.cs:776`, `18.CapabilityTraining/CapabilityResultTranslator.cs:6` |
| Input | flow factory request, runtime prompt, topology optional |
| Output | `LogicalFlowResult` with final human result |
| Status | Full retry path if the retrieval unit is registered |

Steps: the factory keeps the compatible public name of the flag `UseLearnedUnitWhenAvailable`; if the flag is off or the retrieval unit is missing, it returns the fallback universal flow. If the unit is found, it builds `GeneratedCapabilityFlow`. The flow compiles the runtime prompt through `SemanticTeachingPromptCompiler`, calls the retrieval unit and translates the output through a topology-aware translator; the metrics publish `retrieval_unit_selected=True`, the actual `retrieval_unit_id`/`retrieval_unit_confidence` and the compatibility signal `learned_unit_selected=False`, without `learned_unit_id`/`learned_unit_confidence`. Does not do: the fallback translation does not prove the quality of the topology.

### Algorithm E: replay fusion and preference mixing

| Field | Value |
|---|---|
| Classes | `ReplayFusionRanker`, `AutonomousLearningReplayMixer`, `LogicalTeachingDatasetWeighter` |
| Methods | `Rank(manifests, compiledText, topK)`, `BuildPreferences(...)`, `ComputeCurrentRepeatCount(...)` |
| Files | `18.CapabilityTraining/ReplayFusionRanker.cs:5`, `18.CapabilityTraining/LogicalExperimentOptimizations.cs:120`, `18.CapabilityTraining/LogicalExperimentOptimizations.cs:145` |
| Input | prior manifests, current preferences, compiled prompt text, repeat count |
| Output | ranked manifests and DPO preference array |
| Status | Full deterministic helper |

Steps: the ranker either returns the first `topK` or computes the lexical/predicate-overlap fusion. The mixer repeats the current rows, adds replay rows with a generic rejected text, builds the teaching vectors and shuffles by a deterministic RNG with seed 42. Does not do: the replay selection does not prove semantic diversity or DPO quality.

### Algorithm F: the registry snapshot/save/load

| Field | Value |
|---|---|
| Classes | `TeachingRegistryPersistence`, `TeachingRegistrySnapshot`, `GeneratedCapabilityCheckpointManifest` |
| Methods | `Capture(...)`, `SaveGeneratedCapabilityManifest(...)`, `Save(...)`, `Load(...)`, `LoadIntoRegistries(...)` |
| Files | `18.CapabilityTraining/TeachingRegistryPersistence.cs:17`, `18.CapabilityTraining/TeachingRegistrySnapshot.cs:4` |
| Input | unit/flow registries, checkpoint root, snapshot path |
| Output | snapshot object, saved JSON path, number of loaded entries |
| Status | Full persistence utility |

Steps: capture takes the registry descriptors, reads the generated manifests under the checkpoint root and gathers the checkpoint paths. Save writes JSON. Load returns null for a missing snapshot. LoadIntoRegistries rebuilds generated units from manifest/checkpoint/tokenizer and generated flow factories into the registries. Does not do: a snapshot JSON alone does not replace the real checkpoint/tokenizer files.

## 4. Where the logic sits in the code

| Logic | File | What it proves | What it does not prove |
|---|---|---|---|
| The main training pipeline | `18.CapabilityTraining/DefaultLogicalCapabilityTrainer.cs` | The real wiring from a branch to DPO, the checkpoint, the manifest, the registry | Does not prove held-out product accuracy |
| LoRA+DPO logical unit | `18.CapabilityTraining/LlmIngredientLogicalUnits.cs` | `LoraApplicator` + `DpoTrainer.StepVector` through `ILogicalUnit` | A metric file is not equal to user quality |
| Generated retrieval unit | `18.CapabilityTraining/LlmIngredientLogicalUnits.cs` | Transformer embedding + HNSW + fusion choose a saved output | Not learned inference and not a pure neural reasoning model |
| Registry persistence | `18.CapabilityTraining/TeachingRegistryPersistence.cs` | Save/load/rebuild path | JSON without files is not sufficient |
| Result translation | `18.CapabilityTraining/CapabilityResultTranslator.cs` | Human text from the topology metadata | Does not prove the correctness of the chosen capability |
| Replay/ranking optimization | `18.CapabilityTraining/ReplayFusionRanker.cs`, `LogicalExperimentOptimizations.cs` | deterministic replay selection/mixing | Not a trainable semantic authority |

## 5. Short important code quotes

`18.CapabilityTraining/DefaultLogicalCapabilityTrainer.cs:93-108`
```csharp
// Train from the observed knowledge-edge branches and register the generated capability.
public async Task<OperationResult<LogicalCapabilityTrainingResult>> TrainAndRegisterAsync(
    LogicalCapabilityTrainingRequest request,
    CancellationToken cancellationToken = default)
{
    // Return cancellation through the shared envelope.
    if (cancellationToken.IsCancellationRequested)
        return OperationResult<LogicalCapabilityTrainingResult>.Fail("Cancelled.", "CANCELLED");

    // Validate the request shape.
    if (request is null)
        return OperationResult<LogicalCapabilityTrainingResult>.Fail("Capability training request is required.", "CAPABILITY_TRAINING_REQUEST_REQUIRED");
    if (request.KnowledgeEdgeBranches is null || request.KnowledgeEdgeBranches.Length == 0)
        return OperationResult<LogicalCapabilityTrainingResult>.Fail("At least one knowledge-edge branch is required.", "KNOWLEDGE_EDGE_BRANCH_REQUIRED");
    if (request.Topology is null || request.Flows is null || request.Units is null)
        return OperationResult<LogicalCapabilityTrainingResult>.Fail("Topology, flow, and unit registries are required.", "CAPABILITY_REGISTRIES_REQUIRED");
```
Why it matters: the trainer does not start training without a typed request, a branch and the registries. This proves the guard layer but does not prove successful training.

`18.CapabilityTraining/DefaultLogicalCapabilityTrainer.cs:167-175`
```csharp
var trainingText = BuildTrainingTextCore(compiledPrompt, compiledText, request.OriginalRequest.UserRequest, branch, subPhase.Value!.SubPhase);
branchPlans.Add(new TrainingBranchPlan(
    branch,
    subPhaseId,
    subPhase.Value.SubPhase,
    trainingText.Text,
    BuildChosenCapabilityText(subPhase.Value.SubPhase),
    $"Do not generate a capability for sub-phase {subPhase.Value.SubPhase.SubPhaseId}.",
    trainingText.TeachingVector));
```
Why it matters: the chosen text and the generic rejected text are visible here. This is a real DPO pair, but the rejected side is too general; it must not be considered a high-quality near-miss without a separate evaluation.

`18.CapabilityTraining/DefaultLogicalCapabilityTrainer.cs:272-290`
```csharp
// Persist the taught model and tokenizer so later teaching rows can load the capability directly.
var saveArtifactsStopwatch = Stopwatch.StartNew();
Directory.CreateDirectory(checkpointDirectory);
tokenizer.Save(tokenizerPath);
policyModel.SaveCheckpoint(policyCheckpointPath);
saveArtifactsStopwatch.Stop();
saveArtifactsMs = saveArtifactsStopwatch.Elapsed.TotalMilliseconds;
evidenceIds.Add(tokenizerPath);
evidenceIds.Add(policyCheckpointPath);

// Wrap the taught model as an executable transformer-embedding retrieval unit.
var wrapUnitStopwatch = Stopwatch.StartNew();
var retrievalUnit = TransformerEmbeddingKnnLogicalUnit<string>.Train(
    unitId,
    GeneratedCapabilityUnitRole,
    domainAdapterTag,
    policyModel,
    tokenizer,
    BuildKnnTrainingExamples(replayManifests, branchPlans));
```
Why it matters: this is not a JSON-only path: the tokenizer and the model checkpoint are saved, then used to build the retrieval unit. At that the runtime output stays the chosen saved example output and not a new neural generation. Fresh-load is covered separately by persistence tests.

`18.CapabilityTraining/DefaultLogicalCapabilityTrainer.cs:313-336`
```csharp
var saveManifestStopwatch = Stopwatch.StartNew();
var manifestSave = TeachingRegistryPersistence.SaveGeneratedCapabilityManifest(manifest, manifestPath);
saveManifestStopwatch.Stop();
saveManifestMs = saveManifestStopwatch.Elapsed.TotalMilliseconds;
if (!manifestSave.IsSuccess)
{
    notes.Add($"Capability manifest save failed for '{subPhaseId}': {manifestSave.ErrorMessage}");
    continue;
}

evidenceIds.Add(manifestSave.Value!);
_manifestCacheByUnitId[manifest.UnitId] = manifest;
_teachingCache[manifest.UnitFamilyId] = new CachedTeachingStack(policyModel, tokenizer, manifest);

// Register the retrieval unit at probationary trust so retry execution can evaluate it immediately.
var registerUnitStopwatch = Stopwatch.StartNew();
var unitRegistration = request.Units.Register<string, string>(
    unitId,
    GeneratedCapabilityUnitRole,
    domainAdapterTag,
    teachingStack.Value.Version,
    trustState,
    isLearned: false,
    retrievalUnit.Value!);
```
Why it matters: the manifest save and the registry registration are separated; a manifest path alone does not mean that the unit is registered.

`18.CapabilityTraining/LlmIngredientLogicalUnits.cs:352-381`

> A note of 15.11.2026 (the executor of transfers): the quote below is **historical**, it
> describes the former release of the loop. Today the monitor is not created at all
> with a zero threshold, the unscaled loss is compared, and before the first step
> exactly one human-readable trace is given. The current form is described in record 10 at the
> end of this file; the quote itself is intentionally not rewritten.

```csharp
// Execute one batched DPO optimizer update. Each preference stays short, while
// gradients are averaged and applied once for the whole same-domain row.
var started = DateTimeOffset.UtcNow;
var trainer = new DpoTrainer(request.Input.PolicyModel, request.Input.ReferenceModel, request.Input.CheckpointDirectory);
var batches = request.Input.Preferences
    .Select(preference => new DpoVectorBatch(
        BuildBatch(request.Input.Tokenizer, preference),
        preference.TeachingVector ?? TrainingVectorBuilder.Build(preference.Prompt),
        1f))
    .ToArray();
DPO.Models.DpoMetrics? lastMetrics = null;
var maxStepCount = Math.Max(1, request.Input.MaxStepCount);
var windowSteps = Math.Max(1, request.Input.ConvergenceWindowSteps);
var monitor = new DefaultLogicalCapabilityTrainer.ConvergenceMonitor(request.Input.ConvergenceThreshold, windowSteps);
var stepsTaken = 0;
for (var step = 1; step <= maxStepCount; step++)
{
    if (cancellationToken.IsCancellationRequested)
        return Task.FromResult(OperationResult<LogicalUnitResult<LogicalDpoTrainingResult>>.Fail("Cancelled.", "CANCELLED"));

    lastMetrics = trainer.StepVector(batches, step);
    stepsTaken = step;
    if (step % windowSteps == 0 && monitor.ShouldStop(lastMetrics.Loss))
        break;
}

// Collect generated metric files.
var metricFiles = Directory.Exists(request.Input.CheckpointDirectory)
    ? Directory.GetFiles(request.Input.CheckpointDirectory, "dpo_step_*.json").OrderBy(path => path, StringComparer.Ordinal).ToArray()
    : [];
```
Why it matters: the DPO update is really called through `StepVector`, and the metric files are gathered after it. But a metric JSON stays evidence of a training step, not full product quality.

`18.CapabilityTraining/LlmIngredientLogicalUnits.cs:141-170`
```csharp
// Embed the input with the transformer-backed embedding model.
var queryVector = _embeddingModel.Embed(request.Input);

// Retrieve a candidate set, then apply the locked E34V2 BM25+KNN fusion decision.
var candidates = _index.Search(queryVector, topK: Math.Max(1, _examples.Count))
    .Where(candidate => !string.IsNullOrWhiteSpace(candidate.id) && _examples.ContainsKey(candidate.id))
    .ToArray();
if (candidates.Length == 0)
    return Task.FromResult(OperationResult<LogicalUnitResult<TOutput>>.Fail("No nearest example was found.", "NO_NEAREST_EXAMPLE"));

var scored = ScoreCandidates(request.Input, candidates);
var selected = scored[0];
var example = _examples[selected.ExampleId];

// Convert the fused score into the logical confidence range.
var confidence = Math.Round(Math.Clamp(0.50 + (selected.FusedScore * 0.49), 0.0, 0.99), 2);

// Return the selected stored example output verbatim.
var result = new LogicalUnitResult<TOutput>(
    _unitId,
    _unitRole,
    _domainTag,
    example.Output,
    confidence,
    example.PredicateIds,
    example.DomainTags,
    [example.ExampleId, "E34V2:BM25_KNN_FUSION"],
    []);

return Task.FromResult(OperationResult<LogicalUnitResult<TOutput>>.Ok(result));
```
Why it matters: the runtime retrieval path is executable, but the deterministic BM25-like/pattern fusion chooses one saved output and must not be hidden as learned inference.

`18.CapabilityTraining/TeachingRegistryPersistence.cs:64-86`
```csharp
// Save one generated capability manifest beside the checkpoint files that rebuild it.
public static OperationResult<string> SaveGeneratedCapabilityManifest(
    GeneratedCapabilityCheckpointManifest manifest,
    string manifestPath)
{
    if (manifest is null)
        return OperationResult<string>.Fail("Generated capability manifest is required.", "MANIFEST_REQUIRED");
    if (string.IsNullOrWhiteSpace(manifestPath))
        return OperationResult<string>.Fail("Manifest path is required.", "MANIFEST_PATH_REQUIRED");

    try
    {
        var directory = Path.GetDirectoryName(manifestPath);
        if (!string.IsNullOrWhiteSpace(directory))
            Directory.CreateDirectory(directory);

        File.WriteAllText(manifestPath, JsonSerializer.Serialize(manifest, JsonOptions));
        return OperationResult<string>.Ok(manifestPath);
    }
    catch (Exception ex)
    {
        return OperationResult<string>.Fail(ex.Message, "MANIFEST_WRITE_FAILED");
    }
}
```
Why it matters: the manifest write is real file IO, not a report-only placeholder. But a manifest without checkpoint/tokenizer and a load/use path does not close a trained feature.

`18.CapabilityTraining/TeachingRegistryPersistence.cs:152-178`
```csharp
foreach (var manifest in snapshot.GeneratedCapabilities
    .Where(manifest => unitEntries.ContainsKey(manifest.UnitId))
    .OrderBy(manifest => manifest.CreatedAtUtc))
{
    var unitEntry = unitEntries.TryGetValue(manifest.UnitId, out var matchedUnit)
        ? matchedUnit
        : null;

    var unit = LoadGeneratedCapabilityUnit(manifest, snapshot.GeneratedCapabilities);
    if (!unit.IsSuccess)
        return OperationResult<int>.Fail(unit.ErrorMessage, unit.ErrorCode);

    var trustState = ParseTrustState(unitEntry?.TrustState ?? manifest.TrustState);
    var version = string.IsNullOrWhiteSpace(unitEntry?.Version) ? manifest.Version : unitEntry!.Version;
    var registrationOrder = unitEntry?.RegistrationOrder ?? 0;
    loadedUnits.Add(new LogicalUnitRegistryLoadedEntry(
        new LogicalUnitDescriptor(
        manifest.UnitId,
        manifest.UnitRole,
        manifest.DomainTag,
        version,
        trustState,
            false,
        typeof(string),
        typeof(string),
        registrationOrder),
        unit.Value!));
}
```
Why it matters: the fresh registry load checks the kind/id/role/domain/version/trust/string types and the exact manifest binding fail-closed, rebuilds a concrete `TransformerEmbeddingKnnLogicalUnit<string>` and normalizes the legacy `IsLearned=true` into `false`. If checkpoint files are missing, `LoadGeneratedCapabilityUnit` fails before the registry mutation.

`18.CapabilityTraining/CapabilityResultTranslator.cs:6-20`
```csharp
public static string Translate(string knnOutput, LogicalSubPhase subPhase, string originalPrompt)
{
    var promptLine = string.IsNullOrWhiteSpace(originalPrompt)
        ? string.Empty
        : $"For your request: \"{originalPrompt.Trim()}\"";
    var subPhaseLine = $"Sub-phase {subPhase.SubPhaseId} ({subPhase.Name})";
    var scopeLine = string.IsNullOrWhiteSpace(subPhase.Purpose)
        ? string.Empty
        : $"Scope: {subPhase.Purpose}";
    var focusLine = subPhase.PredicateIds.Length == 0
        ? string.Empty
        : $"Focus areas: {string.Join(", ", subPhase.PredicateIds)}";

    return string.Join(Environment.NewLine, new[] { promptLine, subPhaseLine, scopeLine, focusLine }
        .Where(line => !string.IsNullOrWhiteSpace(line)));
}
```
Why it matters: topology metadata replaces the raw machine phrase for a Luba-readable output. It proves presentation cleanup, not decision correctness.

## 6. Test/e2e/QA mapping

The three affected test classes passed 53/53 in Debug and 53/53 in Release together with successful builds of `18.CapabilityTraining` and the common Tests project.

| Test file | What it covers | Honest limit |
|---|---|---|
| `Tests/DefaultLogicalCapabilityTrainerTests.cs` | registration of retrieval unit/flow, honest retrieval metrics, retry uses generated flow, DPO metric file exists, continuation from checkpoint/warm cache, same-domain batching, idle gate defer | Uses temp checkpoints and in-memory registries; not host e2e product quality |
| `Tests/DefaultLogicalCapabilityTrainerClearCacheTests.cs` | cache clear forces disk checkpoint path, fresh registry continues from persisted manifest | Proves continuation behavior in tests, not production asset governance |
| `Tests/LlmIngredientLogicalUnitTests.cs` | transformer embedding + HNSW path, BM25+KNN fusion, LoRA+DPO logical unit, batched preferences | Small local model; not held-out semantic benchmark |
| `Tests/TeachingRegistryPersistenceTests.cs` | manifest-bound capture discriminator, deterministic lookalike boundary, legacy-flag normalization, exact fail-closed restore, snapshot load and generated flow execution | Good registry-boundary evidence; still not marketplace/host runtime |
| `Tests/CapabilityResultTranslatorAndDeeperModelTests.cs` | translator topology behavior, model config, DPO step, LoRA adapter count, full roundtrip back-translation | Back-translation path in test, not broad user-facing evaluation |
| `Tests/CompiledPromptTrainingTests.cs` | compiled prompt/text feed training text and tokenizer | Proves semantic compiler integration, not final model quality |
| `Tests/DevelopmentPromptCompilerTeachingIntegrationTests.cs` | canonical prompt, teaching vector, runtime prompt compiled before lookup, manifest training text | Does not prove user-visible IDE plugin path |
| `Tests/AutonomousLearningReplayMixerTests.cs` | current + replay preference mixing and teaching vectors | Mixer does not instantiate project 16 ReplayBuffer; deterministic shuffle |
| `Tests/E35E38V2E40V2E34V2IntegrationTests.cs` | replay ranker, trust scorer promotion, optimization flags | Ranking/trust tests are deterministic/integration evidence, not trained quality |
| `Tests/DpcDomainClassifierLogicalUnitTests.cs` | trained predicate domain classifier registration/persistence context | Neighbor domain classifier, not the generated capability flow itself |

## 7. Hierarchy and data flow

`18.CapabilityTraining` touches Level 2 and Level 3 of the logical hierarchy, but does not implement Level 5 `ILearningMachine`.

```text
Level 5: ILearningMachine<TDomain>
  Not implemented in this project.
  The training API of the machine level, ExportAsync/ImportAsync and the model asset lifecycle do not enter here.

Level 4: ILogicalOrchestrator
  The neighbouring `AdaptiveLogicalOrchestrator` calls the trainer on a knowledge edge.
  18.CapabilityTraining is not an orchestrator but returns a registered flow/unit for retry.

Level 3: ILogicalFlow<string>
  `GeneratedCapabilityFlow`
  Input: LogicalFlowRequest<string>(runtime prompt, flags, metadata)
  Output: LogicalFlowResult(PASS, translated result, metrics, evidence)

Level 2: ILogicalUnit<TInput,TOutput>
  `LogicalDpoTrainingUnit`: LogicalDpoTrainingRequest -> LogicalDpoTrainingResult
  `TransformerEmbeddingKnnLogicalUnit<string>`: string -> string selected output

Level 1: ILearningMachinePair<TPersonal,TGlobal>
  Not implemented in this project.
```

Execution chain:

```text
Knowledge edge branch
  -> DefaultLogicalCapabilityTrainer.TrainAndRegisterAsync
  -> LogicalDpoTrainingUnit.ExecuteAsync
  -> DpoTrainer.StepVector + metric files
  -> Save tokenizer/policy checkpoint + generated_capability_manifest.json
  -> TransformerEmbeddingKnnLogicalUnit.Train
  -> InMemoryLogicalUnitRegistry.Register(isLearned=false)
  -> InMemoryLogicalFlowRegistry.RegisterFactory
  -> GeneratedCapabilityFlow.ExecuteAsync on retry
```

## 8. Status and anti-false-done

| Component | File | Status | What really works now |
|---|---|---|---|
| `DefaultLogicalCapabilityTrainer` | `18.CapabilityTraining/DefaultLogicalCapabilityTrainer.cs` | Partial trainable infrastructure | request guards, idle gate, DPO teaching, checkpoint/tokenizer save, manifest save, retrieval unit/flow registration, notes/timings |
| `LogicalDpoTrainingUnit` | `18.CapabilityTraining/LlmIngredientLogicalUnits.cs` | Full teaching unit | LoRA apply, optional parent checkpoint load, DPO `StepVector`, metric files |
| `TransformerEmbeddingKnnLogicalUnit<TOutput>` | `18.CapabilityTraining/LlmIngredientLogicalUnits.cs` | Retrieval unit, not learned inference | transformer embeddings, HNSW, BM25-like/pattern fusion, selected stored output, confidence/evidence result |
| `GeneratedCapabilityFlowFactory` | `18.CapabilityTraining/DefaultLogicalCapabilityTrainer.cs` | Full factory | retrieval flow when compatibility flag/unit available; fallback universal flow otherwise |
| `GeneratedCapabilityFlow` | `18.CapabilityTraining/DefaultLogicalCapabilityTrainer.cs` | Full retry flow | compiles runtime prompt, calls unit, returns translated `LogicalFlowResult` |
| `TeachingRegistryPersistence` | `18.CapabilityTraining/TeachingRegistryPersistence.cs` | Full persistence utility | save/load snapshot, manifest save, load into registries, rebuild unit from checkpoint/tokenizer |
| `ReplayFusionRanker` | `18.CapabilityTraining/ReplayFusionRanker.cs` | Full deterministic utility | topK, lexical/predicate fusion, time tie-break |
| `AutonomousLearningReplayMixer` | `18.CapabilityTraining/LogicalExperimentOptimizations.cs` | Full deterministic utility | current repeats, replay rows, teaching vectors, deterministic shuffle |
| `CapabilityResultTranslator` | `18.CapabilityTraining/CapabilityResultTranslator.cs` | Full utility | topology-aware human result and fallback output |

Anti-false-done:

- `generated_capability_manifest.json` is evidence, not proof of trained product quality.
- `dpo_step_*.json` proves a DPO step was written, not that user-facing behavior improved.
- `GeneratedCapabilityManifestPath`, a descriptor or a registry snapshot are insufficient unless an exact manifest/descriptor/executable binding and a load/use path are shown.
- Generic rejected text `Do not generate a capability for sub-phase ...` must be treated as a simple negative, not a rich DPO near-miss.
- `ReplayFusionRanker`, BM25-like lexical score, pattern score and registry lookup are deterministic infrastructure; they must not be hidden as trainable semantic authority.
- Fresh-load evidence exists in tests for registry/checkpoint path, but not as full model server marketplace lifecycle or IDE host e2e path.

Documentation status: WL-01B source and focused Debug/Release verification updated 2026-07-28. Known gap: no held-out/product-quality benchmark was produced; retrieval-boundary correctness must not be read as model-quality evidence.

## 9. A record of 2026-11-02 — the training report does not pass off an unmeasured quantity as zero

**What changed for the product.** The report of one training run
(`LogicalDpoTrainingResult` in `18.CapabilityTraining/LlmIngredientLogicalUnits.cs`)
no longer turns an unmeasured quantity into zero. The loss and the accuracy of the last
step became optional: an absence in these fields now means "the quantity was not
measured" and not "the quantity equals zero".

**What was wrong.** The fields were declared obligatory numbers (`float`), while the place of
building the report reduced the absence of a step receipt to zero:
`lastMetrics?.Loss ?? 0f` and `lastMetrics?.Accuracy ?? 0f`. Zero in the field of a measured
quantity is read as a measured fact. For the loss it lies in the **flattering** direction:
a zero loss is the best possible outcome of training. For the accuracy it lies in the
**reverse** one: a zero accuracy is read as a full failure. Both quantities are
false when absent, therefore they are separated together, by one decision; this is one work and
not two.

**Why an obligatory number forced a substitution of zero, and this was measured.**
In the former contract there was nothing to express an absence with. A semantic parse of an
excerpt of fifteen lines gives, with an obligatory `float` and a conditional
read passed, exactly one error: `CS1503: Argument 2: cannot convert from 'float?' to
'float'`. That is, the author of the former code was not lazy: there was no state
"not measured", and the substitution of zero was the only way to assemble the report.
An optional field returns this state.

**The smallest safe way was chosen; the declined ones are named.**

- **Accepted: the fields become optional.** An optional field **itself**
  serves as a sign of presence.
- **Declined: to leave an obligatory number and add a separate sign of
  presence.** This would express the same thing by two fields instead of one and
  leave an obligatory number that still has to be filled with something, that
  is, it would not remove the defect but move it. The neighbouring assembler of the training
  artifact (`14.ContinuousLearning/Training/DpoTrainingExecution.cs`, line 346) needs
  a separate sign of presence **for another reason**: there the field is a path to a
  file, and a string has no value "not measured" distinguishable from an empty string. A
  number has such a value, and it is already applied in this same code by the field of the
  unscaled loss of a step receipt, which is not written at all when
  absent.
- **Postponed as a product question: whether to report both quantities**,
  the scaled and the unscaled one. This is a question of what the report must
  carry and not of how to express an absence; it does not affect correctness and
  is recorded as a card proposal in the registry of remaining work.

**The reachability of the absence was measured and is named directly: today there is none.** The count of
steps is checked by the range from one to five
(`LogicalDpoTrainingUnit.ValidateMaxStepCount`) before the loop is entered; the only
place of the call passes exactly the checked value; the loop goes from the first step to the
count inclusive and therefore makes at least one step; the body of a step either assigns the
receipt or returns a refusal and does not get to building the report. So
**not a single number reported today has changed**, and this edit gives no gain in the observed
behaviour. Its meaning is another one: the circle of readers of these two fields
was measured and equals zero in all production code, the report is not serialized anywhere, therefore
the harm is not that the report lies to a human today but that **the first future
reader would inherit the lie**, for example the one who permits a zero step budget
or assembles a report from partially read receipts. The contract must be honest
before such a reader appears and not after.

**The acceptance consists of two assertions, and neither covers the other.** This is not
an excess of caution but a measured necessity.

- **The contract one**: both fields are declared optional, and an absence reaches the
  reader as an absence, while a report without a measurement is distinguishable from a report with a
  real zero. On the former contract this assertion fails, because an
  obligatory number can never be empty.
- **The structural one**: the place of construction reads the receipt by a conditional read and
  **does not merge** the result with a number. This assertion is needed because the
  following was measured: the expression `lastMetrics?.Loss ?? 0f` with the field `float?`
  compiles **without a single error**. That is, an optional contract by itself does
  not forbid a repeated introduction of the reduction, and a contract assertion is not enough for the
  acceptance.
- The separation is checked by a corruption in both directions: return the reduction and leave the
  optional contract, and only the structural one fails; return the obligatory
  contract and leave the read without a merge, and only the contract one fails.

A behavioural acceptance through a training run without steps is **impossible** for the
reason measured above: the production path gives no such run, and the check
would verify an unreachable state.

**What is intentionally not touched and taken out as a separate row of work.** The kindred
reductions of an absence to zero in the neighbouring assembler of the training artifact: two
file sizes and one size of the trial weights (lines 341, 351, 662) and two step numbers
of the randomness state (lines 342, 663). The measured difference from the target of this
transfer: next to those three sizes **stands a separate sign of presence**
(line 346), while the fields of the training report had no sign at all. For step numbers
zero is plausible as a real number, therefore an absence there is indistinguishable from
step zero, and this is a separate analysis. Not of this class and not requiring an edit is
the subtraction of the restored optimizer step (line 624): zero there is a
real "there is nothing to restore", the result enters a decision with a range
check, and there is no substitution of a measurement.

**What this is NOT proven by.** The native acceptance of the platform was **not executed**:
`NOT_EXECUTED` and not `PASS`: the lane of building and running the checks is closed by the rights of the
session. Trainings, passes of the model and runs of the platform are zero. Only the
checkable program was run
(`Tests/ExperimentFixes/oracle-dpo-report-absent-measurement.ps1`, 28 comparisons,
exit 0), which proves that the acceptance fails on the restored former code by
both assertions, that neither of them covers the other, and that the former contract
could not express an absence. Exactly one thing is claimed: **an absence of a measurement is no longer
passed off as a measured zero.** A gain in the observed behaviour is not claimed
at all.

## 10. A record of 2026-11-15 — the stop of training was measured with two ordinary callers and not with a copy of the loop

**What was checked and why.** The remainder of the work on convergence with the second consumer of the
monitor required not arithmetic but an observation on a working path: to read for each of the
two ordinary callers the acting settings, the step reached and the
actual reason of the end. The former published sets of checks
(`Tests/CapabilityTrainingDpoConvergenceReachabilityTests.cs` and
`Tests/DesignConversionDpoConvergenceReachabilityTests.cs`) feed ready numbers
into the detector itself and into a **copy** of the loop; they take the settings from their own
literals, therefore they do not see a change of the caller's settings at all. The new set
`Tests/DpoConvergenceStopAtOrdinaryCallersTests.cs` names no numbers: it
launches the real path on a small example, reads the order that the caller
actually assembled, and counts the iterations that the loop really performed.

**What was measured with the ingredient training** (the caller is
`DefaultLogicalCapabilityTrainer`, a training order without training settings in the
metadata). The acting settings from the order read: a budget of five steps, an
observation interval of one step, a threshold of 0.002. The step reached is the **third**, that
is, the earliest one at which a stop is possible at all: the monitor answers "it is time"
only at the third observation. The reason of the end is a **stop by convergence**:
this loop cannot exit before the budget otherwise, there is no other exit from the body of a step.
Two steps of five were saved. Three runs in a row gave one and the same number.

**Why the monitor said "it is time", and what this does NOT mean.** The receipts of the three steps,
which the product wrote itself, give the track of the unscaled loss
0.6931472 → 0.6931422 → 0.69313693, that is, changes of 5.0e-06 and 5.2e-06 with a
threshold of 0.002. The first number is the natural logarithm of two, the value of the loss with a
zero margin, when the trainable and the reference model almost match. So the
rule of the stop is honestly fulfilled, but the meaning of this stop is this: **the loss
hardly moves at the very beginning of training**, while a threshold of two thousandths is coarser than
the training step of this harness by three orders of magnitude. The convergence of training is **not
proven** by this, and the saving of two steps means that the run ends earlier and not
that the model learned anything. The check fixes exactly this: comparisons below the
threshold, yes; a proven convergence, no.

**What was measured with the design conversion training** (the caller is
`DesignConversionDpoTrainingHandoff`; the step budget in this observation was set by
the check itself, the largest permitted one, because the own default
value of this training handoff equals one step, and it has no product place
of a call today at all: only checks call it. Therefore a change of its
default budget is not caught by the check; what is caught is a change of the observation interval.
The conclusion does not depend on the choice of the budget: an interval of twenty-five is greater than any
permitted budget from one to five).
The acting settings from the order read: a budget of five steps, an observation
interval of **twenty-five** steps (the caller does not pass it at all, therefore
the default value of the request record acts), a threshold of 0.002. The step reached is the
**fifth**, that is, the whole budget; zero steps were saved. The reason of the end is
an **exhaustion of the budget with zero questions asked**: the first moment of observation
lies beyond the budget, therefore even a perfectly flat loss could not
stop it. The product itself said this in the diagnostics journal by one warning with
both numbers. Raising the budget or making this caller pass the
interval is a separate product decision of the owner, it does not enter this
transfer.

**What proves the benefit of the new set.** A test by corruption: exactly two settings of the callers
were temporarily changed in the product, the default value of the interval in the
capability trainer from one to twenty-five and a pass of the interval one in the
design training handoff. Both new assertions turned red with exact
messages ("the interval 25 is greater than the budget 5: the question on convergence is not asked even
once" and "the budget 5 is not less than the interval 1: the moment of observation comes, and the reason of
the exit is another one"), while all fifty former checks of the two published sets
stayed green. The corruption is removed, the product code returned to the original state and
was checked by a comparison with the publication.

**What an independent review of this same slice added.** The reviewer found one
significant defect of stability and eleven small ones; all accepted ones are corrected by the
next commit. The main one: the gathered diagnostics lines were read while the listener common to
the process was still subscribed; a parallel class writing a trace during the
enumeration would have broken it by a change of the collection; now the listener
is removed before the reading, and a snapshot is read. The filter of the message became a full phrase
of exactly this unit with both numbers: the former short piece "step budget 5"
stuck together with a budget of fifty and did not distinguish a neighbouring consumer of the same
monitor. The step reached in the ingredient training is now compared by two
independent counts, the seam at every step and the number of steps in the report of the
trainer itself. An empty training order is named in words and not by a type refusal. And
the reading of the loss track above was added, from which it is visible that the stop
means an almost immovable loss and not a proven convergence.

**By which commands.** Building the checking platform in the Release configuration:
`dotnet build Tests/LlmFromScratch.Tests.csproj -c Release`, exit 0. A run of the
new set by the full name of the class in a fresh results directory: two
discovered and two executed cases, both passed, three times in a row before the edits of the
review and twice after; the test by corruption was repeated after the edits with the same
outcome. Mergeability: `mergeability: clean into codex/dpo-implementation AND
main (git merge-tree, 0 conflicts)`. A run of the
neighbouring families (convergence, the ingredient training unit, the cache of the trainer, the
design training handoff): 211 passed, 3 skipped, 1 red for a reason that
does not relate to this transfer: the check that enumerates the tree of the repository
fails on an unreadable directory of 2 September
`TestResults\executor-pre-fix-temp-4d18...\...\candidate-payload-custody`;
reading the rights, deletion and even reading the list of rights of this directory are refused.

**An outdated quote in section 5 is marked historical.** The fragment of the training
loop in section 5 (the monitor is always created, the field `Loss` is read, there is no
diagnostics) describes the former release of the code. Today the monitor is not created at all
with a zero threshold, the unscaled loss is compared, and before the first
step exactly one human-readable trace is given about a zero threshold or about
unreachability. The fragment itself is intentionally not rewritten: it stays a historical
record of the former state.

**What this is NOT proven by.** The quality of the answers of the trained unit was not measured here
at all and is not claimed: both observations are about the reachability of the stop and the
actual exit of the loop and not about the benefit of training. The full set of the project's
checks was not launched by this transfer. The third caller of the same mechanism
(`14.ContinuousLearning/Training/DpoTrainingExecution.cs`) did not enter this transfer
and stays without an observation on a working path.

## 15 November: the application point of an addressed correction — one journal for the output and the confirmation

This is a record of the transfer "connect the writer of the owner's lesson to the confirmation of a
saved output" (record Q12 in the file of the transfer card of the domain ranking of
nearest neighbours `74-knn-domain-constructor-transfer.md`, the section "The next
edit"). The former text of this file is not rewritten: below is only an addition.

**What the product can do now.** An application point appeared,
(`18.CapabilityTraining/KnnAnsweredDeliveryCorrectionApplication.cs`,
`AnsweredDeliveryCorrectionApplication`). It assembles the reference book of owners, the
writer of the lesson, the chain of the addressed correction and **exactly one** journal of outputs, and it
gives this same journal to both operations: the showing of an answer and its subsequent
confirmation. A second journal would lose the address of the output: the record of the shown answer
would land in one object, while the confirmation would look for it in another, would not find it and would either
refuse or lead the lesson into a foreign memory. Together with the application point the
first **product** writer of a lesson appeared (`RegistryAddressedCorrectionWriter`): before
this edit all three implementations of the training boundary lived inside checks, therefore in the
live product there was nobody to train a confirmed correction and nobody to
publish it. The writer trains by the native training of the nearest neighbours block through the
owner's lesson storage (`KnnAddressedCorrectionLessonStore`) and publishes a
new version by the regular registration in the registry of units.

**One example of the input and the output.** Two recipients of one domain are trained on one
lesson each and answer one and the same familiar request differently: the first
"review", the second "archive". The user receives an answer twice in one
run of one flow: first the first recipient answers, then the second. Then the
user confirms a correction of the **first** answer: "review then sign".
At the output the first recipient answers "review then
sign" to the same familiar request, while the second still answers "archive", not changed by a single character.
The receipt names the first recipient, the chosen version `1.0.0` and the
published `1.0.1`; the native training of the corrected candidate was called once.

**The algorithm without code, by steps.** The point of output, having received an answer, remembers in the
only journal which unit answered, to which reduced question and
which text the person saw, and returns to the caller the identification of **exactly this**
output. When a confirmation comes, the application point passes it to the same
journal; the journal finds the record by the identification of the output, takes from it the chosen
recipient and the original training example and gives all this to the chain of the addressed
correction. The chain compares the identification of the answer with the live owner in the registry, reads the
durable mark of application, rejects an outdated version and only then asks the
writer to train the corrected candidate. The writer takes the acting set of the owner's
lessons from the storage, removes the lesson with the same identification of the example, adds the
corrected lesson assembled **from the material of the output** (the question is the original
question of that output) and retrains the owner by the native training. The trained set
waits for the publication; it becomes the acting one only after a successful registration of the new
version. The writer has not a single field with a spare text of the request of its own: the question
belongs to the output and not to the trainer.

**An honest boundary: what is NOT proven by this edit.** The sealed carrier of a trained
capability is not restored and not resealed: not a single manifest and not a single
signature are created here. The nearest neighbours block still has no native saving and loading,
and the storage of lessons **does not cover** it: this is not a
checkpoint of a trainable block but a place where the acting set of lessons lies
between two trainings. The quality of training was not measured at all: neither accuracy nor
speed nor the share of right answers is computed here or claimed.
The observations speak only of the address of the lesson and of the immutability of the neighbour.

**What was actually checked.** The new set of checks
(`Tests/ExperimentFixes/Q12ApplicationDeliveryWiringTests.cs`) contains not
a single implementation of the training boundary, neither its own coordinator nor its own journal:
the journal and the writer come only from the application point. The output goes by the ordinary
product path, the flow of a trained capability assembled by the product factory.
Checked: the corrected order of actions is read from the owner of the first output, the
former order from the neighbour; the receipt names the same owner, the domain and a
differing published version; the journal of the output and the journal of the confirmation are one
and the same object; a confirmation with an unknown identification of the output and a confirmation to an
owner without registered lessons give named refusals and change not
a single answer. The benefit of the set is proven by a test by corruption: when the neighbour is published
instead of the chosen owner the check turns red with the message "The lessons of the owner 'U2' are not
registered in the storage, therefore there is nothing to fix them with", and when a second instance of the journal is given
to the confirmation, with the refusal "the output was not remembered"
(`ANSWERED_DELIVERY_UNKNOWN_DELIVERY` instead of the expected refusal of the storage). Both
corruptions are removed, and the return of the product file is confirmed by a read-back from disk.
The neighbouring set of the same transfer
stayed green (2 of 2). The full set of the project's checks was not launched by this
transfer.

**The third corruption and its negative result.** By the requirement of the architect's personal
check a third corruption was tried too: the writer stopped adding the
corrected lesson to the set (lines 357–363 of the same product file). The check
turned red but **not** on the assertion about the owner's answer: every recipient has
exactly one lesson, the removal of the lesson with the same identification of the example left the set
empty, and the storage's own protection refused the retraining with the message "The set of
lessons of the owner 'U1' is obligatory and cannot be empty" even before the training and before the
publication. This is a lawful negative result of a probe and not a defect: nothing was
adjusted to the expectation, the corruption is removed, the return is confirmed by a read-back from
disk, and the final runs after the return are green again (the new set 1 of 1, the
neighbouring one 2 of 2).

**A boundary that we name directly.** Every recipient in the set has exactly one
lesson, and after the correction it also stays one: the corrected one replaces the former one
by the same identification of the example. So the owner's answer is determined by this
only lesson regardless of which question the lesson was assembled from, and the
assertion "the corrected lesson is assembled **from the question of the output**" is
**not observed** by this check. It is proven only by the neighbouring set
(`Q12AnsweredDeliveryCorrectionTests`), where the writer of the lesson was the composition of the check
and gave outside the question inside the assembled training example.

**The fourth corruption closed the gap: the assertion about the answer bites.** The third corruption
did not get to the comparison of answers, because it left the set of lessons empty.
The fourth corruption leaves the set non-empty: the former
raw answer of the unit is substituted into the answer field of the lesson instead of the user's corrected answer (the third argument of the
training example, lines 357–363). The native training passed, the version was
published, the receipt succeeded, the neighbour did not change, and the check turned red
**exactly** on the actual answer of the owner of the first output:
`Assert.Equal() Failure: Strings differ, Expected: "review then sign",
Actual: "review"`, the place of the failure is line 236 of the check file. So the main
assertion of this check really bites and does not pass by: whose lesson
was remembered is shown by the answer and not by the identification of the recipient and not by the number of calls of the
writer. The corruption is removed, the return is confirmed by a read-back from disk (578 lines,
the anchors 357/412/546/554, the third argument is again `correctedAnswer`), the final
runs after the return are green (the new set 1 of 1, the neighbouring one 2 of 2).

### What an independent review found and what of it was corrected

**A corrected defect: the waiting set of lessons was not linked with the candidate.** This
was found by an independent review, and it was a real gap and not a quibble. A trained
but not yet published set of lessons lay with the writer under the **identification of the
owner**. If two confirmations of one owner turn out to be in flight
at the same time, both pass the comparison of the live version and both are trained, and the second
training overwrote the waiting set of the first. Then the first publication
registered a memory trained on the **first** set but fixed as the acting one the
**second**: the published memory of the owner and its acting set of lessons
diverged silently, while the lessons of the refused correction went on living. This is exactly the
class of failure against which this whole transfer was made.

Corrected like this: the waiting sets are keyed **by the candidate object itself**, with a
comparison of keys **by reference**. The comparison by reference is obligatory here: a candidate
record is compared by value, therefore two different candidates with matching
fields would merge into one key, and the overwriting would return by the same path, only
less noticeably. Now every publication fixes exactly the set on which its
candidate was trained, therefore a consistent pair survives, "the last
registered memory plus the last fixed set", and the former refusal
"the trained set was not found" honestly means "this candidate is not from us".

**What proves the benefit of this edit.** A second case was added to the same check
file: two corrections of one owner are trained, two different candidate
objects come out, then the first is published and it is checked that both the acting lesson and the
actual answer of the owner correspond to the **first** corrected answer; then the
second is published and the same is checked about the **second**. On the former design
(the key by the identification of the owner) this case turns red right after the first publication:
`Assert.Equal() Failure: Strings differ, Expected: "review then sign",
Actual: "review then archive"`, that is, the set of the second candidate became the acting
one, exactly as described above. On the corrected design both cases of the file are
green.

**An honest boundary: the application point has no product caller yet.** Not
a single product place of assembly passes the journal of outputs: both in the capability
trainer and in the training handoff the parameter of the journal is empty by default. So
in the live path not a single output is **remembered** yet, and a confirmation has nothing
to find there. Only this is proven: the path works when the journal is passed from the application
point. The next piece of work is named directly: pass the journal where the
capability trainer and the training handoff are assembled.

**Three more boundaries, named directly.** The first: the pair "publication of the version and
fixing of the set" is **not atomic**: on a refusal of the fixing the version stays
published, the set unfixed, there is no durable mark of application, and the
next attempt of the same lesson will die on the comparison of the outdated version; a restoration of
atomicity is not done by this edit. The second: the retraining goes by an overload of the native
training with the **default** policy of owning the answer, and such a policy
exists only for a knowingly unchangeable kind of answer, therefore for a changeable
kind of answer the retraining refuses by design; passing one's own policy is not opened by this
storage. The third: the former wording "the journal of the output and the journal of the
confirmation are one object" is replaced by an honest one, **the journal property returns
one and the same object at a repeated read**; the comparison itself proves only the
stability of the property, while the functional proof that the journal is the only one
is the second corruption, where a second instance of the journal led to the refusal "the output was not
remembered".

**The evidence is brought to one attempt and is written by the product mechanism.** The observations of
both cases are written by the evidence sink through the attempt scope, as the
neighbouring check of the same family does; attempts 0001–0003 are not touched, and my
duplicating attempts of this slice are removed, one remained. The number in the identification of an output
is taken from a counter common to the whole process, therefore the concrete numbers depend on the
order of the run: only their difference matters.

**Mergeability.** The merge probe was performed by the architect at the publication boundary:
`mergeability: clean into codex/dpo-implementation AND main (git merge-tree, 0
conflicts)`; the common ancestor with the main branch is the main branch itself `f84c67418de`, the
merge is a fast-forward, 0 conflict markers. The executor itself did not call git: not a single
command, including reading the state.

**A narrow strip of the neighbouring families on the final source.** Four filters,
each into its own new results directory. The family of the addressed correction
(`KnnAddressedCorrection`): 11 of 11 passed. The family of convergence of preference
training (`DpoConvergence`): 59 passed, 1 red. The family of the
durable training registry (`TeachingRegistryPersistence`): 105 passed,
1 red. The design conversion family (`DesignConversion`): 4548
passed, 22 red, 43 skipped, 4613 in total in 12 minutes 36 seconds. The full
set of the project's checks was **not launched** by this transfer.

**The red strips are named exactly, and not one of them was repaired by this slice**
(the work order forbids editing existing product files and neighbouring checks).
The first: the check that enumerates the tree of the repository fails on an unreadable
directory of test results of 2 September, the same historically recorded
red one that is already described above in this file. The second: the check enumerates two
public overloads of loading a training snapshot into the registries and expects each to have
the replay verification capability as the last parameter, while one of them has the journal of outputs as the last
parameter; both overloads are declared in the file of the durable training
registry, which I did not edit by a single line, and both my files mention
neither this type nor this method. Among the 22 red ones of the design conversion family
20 mention neither any new type of mine nor my check file.

**One honest link that must not be passed over in silence.** Two of these 22 red ones are the
guard check of the lists of check sets: it requires every class of
checks to have an explicit family prefix in the list of sets (`tools/test-batches/batches.tsv`)
and not only a hit into the remainder by a wildcard rule. From the message of the
refusal itself it is visible that there are **136** such classes in the list: **135 foreign, former ones**,
among them the neighbouring set of the same transfer `Q12AnsweredDeliveryCorrectionTests`
from the former accepted work, and **one mine**, the new check class. So the guard
check was red **before** this slice, by 135 former classes, and my slice
adds one line to the same list. The correction requires an edit of the list of
sets, which is not among the files permitted by this work order: this is limited
next work. What I did **not prove**: that these red ones existed before the slice
exactly by the history of changes: such a proof needs git, and it is
forbidden to the executor entirely; it is only proven that 135 of 136 lines of the list
refer to classes that I did not touch.

### The check class is registered in the list of check sets

The new check class of this transfer received an explicit address in the list of check
sets (`tools/test-batches/batches.tsv`): it was added to the row of the human
family "Training, translation and DPO chains outside the already taken groups" (the set identification
`teaching-translation-dpo`, ordinal row 15) by exactly one substring
`|FullyQualifiedName~LlmFromScratch.Tests.ExperimentFixes.Q12ApplicationDeliveryWiringTests`.
Nothing else changed in the file: neither the order of rows, nor the identifications of sets, nor
the numbers of the ladder in the header, nor foreign filters; changed lines are 1 of 65, the increase is
exactly 90 bytes, that is, the length of the added substring. The choice of the family is explained by
one phrase: there is no row in the list that would already gather the family of the addressed
correction; the neighbouring check sets of the addressed correction and of the previous
transfer themselves lie in the remainder by a wildcard rule, and the live row nearest by
subject is the common leg of training, whose human description
directly names "common chains". Thematically even closer is the row "A record of
anonymised training pairs and corrections" (the set identification
`result-gap-training-pair-writer`), but it is fixed in the product by an exact list of
classes, and a foreign class would break its own guard check.

After the edit the list of classes without an explicit prefix became equal to **135** instead of 136, and
my class is no longer in it. The guard check of the lists of sets at that
stayed red: its 15 failing checks enumerate exactly the same 135 foreign
former classes and not a single other reason of the refusal. The former debt of the other classes
is not closed by this slice and stays separate work.

### A boundary: the waiting sets of lessons are not released on any path of refusal

Keying the waiting set by the candidate object removed the divergence of two confirmations
but changed the ownership of memory, and this has to be said directly. The record of a candidate is removed
**only** on a fully successful path, after a successful registration of the version and a successful
fixing of the set. On a refusal of the registration, on a refusal of the fixing, on a cancellation before
the publication and in the case when the chain refused between the training and the publication and the
writer was not called at all, the record **stays**, and stays intentionally: the candidate
lives in the caller's hands for a repeated publication, and a removal of the record would take
this possibility away and force a repetition of the already paid native training. The price of the
decision is named directly: there are now not "not more records than owners" but one per
**every** unpublished candidate over the whole life of the process, and each
holds a set of lessons and, through the candidate field, the trained memory of the nearest
neighbours block. Their number is not limited: there is neither a limit nor a term nor an eviction. This is
an **open boundary and not a solved task**; closing it is separate work, and this
record does not change code.

> A note of 08.12.2026 (the executor): the text of this section above is kept as
> HISTORICAL and no longer describes the acting code of the common writer. The acting
> behaviour is described below, in the section "8 December: the other writers: an atomic removal of a
> candidate and an own release". In short: the record of a candidate is now removed BEFORE
> the registration of the version, is returned on a refusal of the registration, is
> not returned on a refusal of the fixing, and the common writer got a release. What stays open is
> only the part of the boundary that nobody limits the number of unreleased records
> still.

**The line number of the probe against the former design is recomputed for the final file.**
I chose a recomputation and not a note about the edition, because the number will be checked by
the file that lies in the tree. The assertion about the acting set of lessons after the
first publication stands in the final check file on line **417**; in the edition of the
file at the moment of the probe itself the same assertion stood on line 413, and this old
number is kept in the evidence nearby as a note about the edition and not deleted.

**The dot at the end of the added prefix of the list of sets.** The term of my class in the
list of check sets now ends with a dot, like the two neighbouring exact terms of the
same cell: without the dot the prefix would capture a future class whose name
begins with the same. This is one character; nothing else changed in the list.

### 15 November, continued: the assembly of a training session gives one journal of outputs both to the restoration and to the trainer

The former text of this file is not rewritten: below is only an addition.

**What the product can do now.** The assembly of a training session
(`15.OrchestratorModel/Logical/TeachingSessionBuilder.cs`) creates exactly one
application point of the addressed correction for the whole session, and creates it only when
capability training is switched on: on read-only serving paths
the product receives not a single new object and not a single new record, its
behaviour there is exactly the former one. The only journal of outputs of this point goes to
both recipients of one and the same session: to the restoration of the registries from a snapshot and to the
capability trainer that serves the ordinary output of an answer. The same application
point is kept on the session object, therefore a later confirmation of a shown
answer goes by the same journal object and not by its copy. The durable marks of
applied corrections lie in a permanent subfolder of the checkpoint root of
this session (the subfolder `answered-delivery-journal`): the root already belongs to the
product as its directory, therefore the marks share its life cycle, and the product receives no new
setting. Declined: the temporary folder of the system, which loses the
marks between launches; a path inside the repository, which would version working
marks; a new constructor parameter, which would add a settings surface that the
card did not ask for and would force an edit of all former callers.

**Why the journal must be one.** Two journals lose the address of an output: the record of the
shown answer would land in one object, while the confirmation would look for it in another,
would not find it and would answer with the refusal "the output was not remembered" (the refusal code
`ANSWERED_DELIVERY_UNKNOWN_DELIVERY`). Therefore the journal is created once together with the
application point and then is only passed and never recreated.

**Why the right of repeated verification stands as the last parameter.** In the public
loading of a snapshot into the registries (`18.CapabilityTraining/TeachingRegistryPersistence.cs`)
the order of parameters is not a formatting matter but a protection: the guard check of the list of
public overloads requires the right of repeated verification of a replay to be the
last parameter of every overload that accepts it, otherwise a fake
verifier can be slipped in by position. An optional journal of outputs appended
after this right removed the protection. The pass of the journal and the protection of the order are kept
together like this: the overload with the right does not accept the journal and leaves the former path without
changes, and for the path "both the journal and the replay verification" a separate
overload was added where the journal goes before the right, and the right is still the last. All
public overloads lead into one and the same internal method with the same order of
arguments, therefore the loading itself does not change by a single step.

The change of the signature broke nobody, and this was measured and not assumed: the whole
solution was built (`dotnet build LlmFromScratch.sln -c Release`): 0 errors, 256
warnings, 62 built project outputs. Not a single build message
mentions the loading of a snapshot, the assembly of a session or the journal of outputs, and there is not
one refusal about mismatching arguments or an ambiguous overload in the log.
All eleven places that call this family of loadings (four in the assembly of the session and seven in
the sets of checks) compile without edits.

**How this is proven.** An ordinary session trained and registered a capability and
saved a snapshot; a second session restored the flow from this snapshot and made two
outputs of an answer to one and the same familiar request. The confirmation of the first output
changed its owner's answer from `review` to `review then sign`; the neighbouring unit's
answer stayed `archive` both before and after; the published version changed from `1.0.0`
to `1.0.1`. The benefit of the check itself is proven by two corruptions of the product within the bounds of
the logic: when the former answer is substituted for the corrected one, exactly the
assertion about the actual answer of the owner turns red (`review then sign` was expected,
`review` was received), and when the one journal is replaced by two own ones for each branch, the
confirmation path turns red with the refusal "the output was not remembered". Both corruptions are removed, the
return is confirmed by a read-back from disk, the final run of the two families
of checks at the acceptance of the slice: 110 passed, 0 failed.

**What is NOT proven by this edit, directly and without softening.**

- Nobody in the product registers the acting set of the owner's lessons
  still: in the check the caller itself does it, there is no live product place
  that would fix the set yet.
- The ordinary path of the conductor's assistant cannot be confirmed from outside: it itself creates the
  identification of the run and does not give it outside, therefore the check cannot refer to
  this identification and compare it with the journal.
- The leg of the capability trainer is proven by reading the code and not by a corruption turning red:
  what is proven by a corruption is the leg of restoring the registries.
- Not proven and not claimed: the durability of the marks between launches of the process, the
  quality of training, the native saving and loading of the nearest neighbours block, the
  sealed carrier of a trained capability and the atomicity of the pair "publication of the
  version and fixing of the set of lessons".

**Where the evidence lies.** The directory of attempt 0005 in the artifacts of this card
(`artifacts/fbe/Q12-ADDRESSED-DELIVERY/attempt-0005/`): two descriptions in Russian, the
observation of two outputs and the probes by corruption, and thirteen files with the results of runs.
The published commit of the slice is `9df7d6da5bd`.


### 18 November: an exact repetition and a temporary refusal of the comparison after training

KnnAddressedCorrectionCoordinator keeps a separate outcome of a finished training when the repeated Resolve temporarily refused before Publish. The publication, the registration and the fixing of lessons are marked not-started; an applied receipt does not appear. An exact repetition with the same material returns a named non-applied outcome without a second Train. After a refusal of an already called Publish its internal stages stay unknown, therefore the result is not called a full rollback.

Confirmed: an exact successful replay after a shift of the live version, a conflict of a changed answer under the same feedback, the immutability of the old v1 without materialBinding with an explicit refusal before Train, a repetition after a refusal of Publish and after its answer about a foreign owner. A fresh Release build and **5 chosen stub tests, 5/5**, native Train=0; the preliminary transient red one kept TrainCalls2 instead of 1. The lazy preparation of the panel excludes a hidden native Train with such a filter. [The methods, the cost and the primary evidence](../../artifacts/fbe/Q12-ADDRESSED-DELIVERY/codex-replay-repair-20261118-01/codex-repair-report.ru.md).

This check of the branching does not replace the historical 11/11 and the other native acceptances above. A real change of the owner, atomicity, the continuation of the original learner, the actual context and the ownership of arrays stay separate boundaries of card 74. The final acceptance/publication of the current delta is with root.


### 8 December: the other writers: an atomic removal of a candidate and an own release

The former text of this file is not rewritten: below is only an addition.

**What was wrong.** With the narrow writer of an ordinary owner the right to a prepared
candidate was removed under the lock even before the packet was sealed, and this was accepted on 7 December. The
COMMON writer of the nearest neighbours block (`RegistryAddressedCorrectionWriter`) did not have the
same: it only READ the waiting set of lessons and removed it after the registration of the version
and the fixing of the set. Therefore two simultaneous confirmations with ONE candidate
object both reached the registry and both fixed one set: two versions of the owner
appeared for one lesson, and the set of lessons was fixed twice. The common writer also had no
release of its own (the contract's default acted, which
removes nothing), while the fork of the two paths
(`AddressedCorrectionOwnerWriter.ReleaseOwnPreparedCandidate`) gave the release
only to the converter and answered "nothing to remove" for all other candidates. Therefore
on the terminal path of the chain's refusal the row of the common writer stayed alive, and its
candidate stayed fit for publication.

**What the code does now.** The publication of the common writer REMOVES the row of the waiting
set by the candidate object still under the lock, before the registration of the version: the right to publish
goes to exactly one call, and the loser receives the former named refusal
`ADDRESSED_CORRECTION_WRITER_PENDING_LESSONS_MISSING`. The boundaries of the refusals are named
separately. On a refusal of the REGISTRATION the removed row is RETURNED: the owner's live version
did not shift, the former lessons stay the acting ones, and a repeated attempt of the same
candidate again reaches the registry and does not lose the already paid native training. On a
refusal of the FIXING the row is NOT returned: the version is already published, and a second
fixing would land on top of a newer set; the former description of this window
(the version is published, the set is not fixed, there is no durable mark of application)
stays right. On a cancellation before the publication and in the case when the chain refused between the
training and the publication and the writer was not called at all, the record still stays
with the caller for a repeated publication. The common writer got its own
`ReleaseOwnPreparedCandidate`: it removes ONLY its own row under the same lock,
answers "nothing to remove" for a foreign, an empty and an already removed candidate and writes neither into the
registry, nor into the storage of lessons, nor into training. The fork of the two paths now passes a
NON-converter candidate to the common writer instead of the former inaction.

**What this is NOT, named directly:**

- this is NOT a common atomicity of files and registries and NOT a resistance to a break of the process:
  both remainders of the transfer card of the domain ranking of nearest neighbours (the file 74-knn-domain-constructor-transfer.md) stay open;
- this is NOT a simultaneous record of DIFFERENT candidates of one owner;
- nobody limits the number of unreleased and unpublished records still:
  neither a limit nor a term nor an eviction; this is the part of the former boundary that
  stayed open;
- no live HTTP host (the network service of the product) was executed on this path;
- the quality of training was not measured and is not claimed.

**What this is proven by.** Two new scenarios in `Tests/TeachingRegistryPersistenceTests.cs`.
The first stops the first publisher inside the fixing of the set (the boundary is the interface of the
storage of lessons) and checks that a second call with the same candidate object receives a
named refusal, the fixing happens exactly once, the version is registered exactly
once, and a release that came after the publication began does not revoke the right of the working publisher;
it also checks that a refusal of the product registration leaves the candidate
fit for a repeated attempt. The second checks the release of a common candidate
THROUGH the fork, the named refusal of a publication after the release, the immutability of the registry
and the answer "nothing to remove" to a repeated release and to an empty candidate.
The sensitivity was checked by three breakages within bounds on a rebuilt build:
a non-removing read of the set turns the first scenario red, a release that always answers
"nothing to remove" and the inaction of the fork turn the second one red. The evidence of the attempt:
`qa-results/q12-other-writers-20261208-a1/`.

### 8 December, continued: the publication of one owner goes one call at a time

The former text of this file is not rewritten: below is only an addition.

**What was wrong.** The record above closed a simultaneous publication of ONE candidate
object and itself named the case that stayed open: a simultaneous record of DIFFERENT
candidates of one owner. This case was exactly the broken one. The publication of a correction consists
of TWO external actions (the owner's new memory is registered in the registry of units, and the
new set of lessons is fixed in the storage as the acting one), and both must describe ONE
correction. The row of the waiting set, whose key is the candidate object, saves
the sets themselves from being overwritten but does not set the order of publications: two different candidates of one
owner each remove their OWN row, therefore both reached the registry and the storage.
The order "registration of the first, registration of the second, fixing of the second, fixing of the
first" left the memory of the second correction in the registry and the lessons of the first one as the acting
set. The product would give out a memory trained on one set while considering another the acting
one. At that the code comment directly promised the opposite, "a consistent pair survives, the
last registered memory plus the last fixed set"; the promise was not
kept, and now the text of the comment is named honestly.

**What the code does now.** The common writer got a right of publication on an OWNER and
not only on a candidate. A call takes it under the same already existing lock right after
it removed its row of the waiting set and before the first external call; the key of the right is
the identification of the owner's unit. Therefore only one call can publish one owner at a
time. The losing simultaneous call RETURNS its removed row under the same
lock (its native training is already paid, and the owner's live version was not shifted by this
call), receives the former named refusal
`ADDRESSED_CORRECTION_WRITER_PENDING_LESSONS_MISSING` with a text that directly names the
reason, and touches neither the registry of units nor the storage of lessons nor the training. The right
is released under the same lock in `finally`: after a success, after any refusal and
after an exception, otherwise the owner would stay busy forever. No new refusal code
appeared, no new public members appeared, the semantics "the last one wins" did not
change; it simply became honest: the pair "memory plus acting set" stopped
crossing over.

**What this is NOT, named directly:**

- this is NOT an atomicity of the pair "registration of the version and fixing of the set": the window between the two
  actions of ONE publisher stays open, and the former description of this window (the version is
  published, the set is not fixed, there is no durable mark of application) stays right;
- this is NOT a blocking wait: the loser does not wait for the release of the right but refuses
  at once. The external calls of the registry and the storage still go OUTSIDE the lock so as not to introduce
  a risk of mutual blocking;
- this is NOT a ban on a sequential publication of an outdated candidate: after the success of the first
  publisher the second candidate is published and registers a second record of the owner with the same
  number of the future version. So it was before; the version number of an outdated candidate is not computed
  anew, and this edit did not change that;
- nobody limits the number of unreleased and unpublished records still:
  neither a limit nor a term nor an eviction;
- no live HTTP host (the network service of the product) was executed on this path;
- the quality of training was not measured and is not claimed.

**What this is proven by.** Two new checks in `Tests/TeachingRegistryPersistenceTests.cs`.
The barrier instrument around the storage of lessons is reused as it is: it stops the first
publisher inside the fixing of the set, and exactly into this window the check lets in a second one with ANOTHER
candidate of the same owner. The first check asserts that the second call is refused by a
named code, exactly one fixing has begun, there is exactly one registration of the owner, and
after the success of the first publisher the acting set of lessons AND the last registered
memory belong to ONE AND THE SAME first candidate (the memory is compared by reference to the
object through resolving the owner's last record in the registry). The second check asserts
that the loser's row is returned: the same second candidate is published later without
an overlap, there are exactly two fixings, and now the acting set and the last
registered memory belong to ONE AND THE SAME second candidate.
The sensitivity was checked by three breakages within bounds on a forcibly rebuilt
build: an owner's right not taken and a right released at once instead of `finally` turn the
first check red (their red is indistinguishable from each other), an unreturned row of the loser
turns the second one red. The evidence of the attempt: `qa-results/q12-owner-serialization-20261208-a1/`.

## A note of 08.12.2026 (the executor): the sandbox of the catalogue restoration check and a REFUSAL on comparing the live version

**What was done.** The check that restores a configured catalogue
(`Tests/TeachingRegistryCatalogueRestoreTests.cs`) no longer writes its sandbox inside an already
PUBLISHED evidence directory. Before, the root of the run was made of the repository folder
`qa-results/q12-catalogue-restore-20261207-a1` and the name `native-<random name>`, therefore every
run of this class left one more directory in the published evidence; at the moment of the edit
eight of them had accumulated. Now the root is taken from the environment variable
`XIIGEN_CATALOGUE_RESTORE_EVIDENCE_ROOT`, and without it from the machine's temporary directory, as is already
done by the neighbouring checks of the journal of outputs. The donor bytes are still read from the repository:
only the place of WRITING moved. The unique name for every run is kept.

**What this is proven by.** A run of the owner class on a rebuilt build: 116 checks passed, 0 failed,
0 skipped, and the catalogue restoration check itself is among them. The list of directories before and after
the run matched byte for byte (eight, not a single new one), and the sandbox appeared under the machine's
temporary root.

**AN OPEN REMAINDER that is NOT closed by this note: comparing the owner's live version in the COMMON
writer.** The assignment was to transfer to the common writer the same comparison that the narrow writer
of an ordinary owner has: read the owner's live registration before the registration of a version and refuse
an outdated candidate. The transfer was done verbatim and MEASURED: it turns FOUR already accepted
checks red, therefore it is NOT left in the product, and the source file is returned to its former bytes.

Why it turns them red, named directly, for two different reasons:

- *there is no live registration.* The fixtures of three checks of the common writer
  (`PrepareGenericOwnerCandidate`, `PrepareTwoGenericCandidatesForOneOwner`) register the owner
  ONLY in the storage of lessons and never put it into the registry of units; the registration number in the identification
  of the owner is assigned as 1 by hand. The registry is empty before the publication, and the release
  check itself asserts this directly (`Assert.Empty(units.ListDescriptors())`). Resolving the last record by the
  identification refuses with the code `LOGICAL_UNIT_ID_NOT_FOUND`, therefore the transferred comparison refuses
  even before the fixing of the set, the barrier instrument does not enter the fixing, and three checks fail by the
  expiry of the wait: `OtherWriters_GenericPublishTakesOneCandidateAtomicallyAndKeepsRegistryRefusalRetryable`,
  `OtherWriters_GenericPublishSerializesOneOwnerAndKeepsPublishedPairConsistent`,
  `OtherWriters_GenericPublishReturnsLoserPendingRowAndPublishesItAfterwards`;
- *the live registration number shifted.* On the REAL product path, where the owner is in the registry,
  the transferred comparison refuses the second publication of one owner with its own text "the owner's live
  registration is no longer the one being corrected". What turns red is
  `Две_публикации_одного_владельца_закрепляют_каждая_свой_обученный_набор` ("Two publications of one owner each fix their own trained set";
  `Tests/ExperimentFixes/Q12ApplicationDeliveryWiringTests.cs`, line 638).

**Why this is a decision of the architect and not an edit of the executor.** A sequential publication of an
outdated candidate is recorded in this same document above as a DECLARED OPEN boundary of the accepted
slice: "this is NOT a ban on a sequential publication of an outdated candidate… the version number of an outdated
candidate is not computed anew". Two accepted checks are written exactly for this boundary and
assert that the losing candidate MUST be published later ("the semantics 'the last one wins' is
kept and became honest"), and that there are exactly two fixings. The assignment requires the opposite.
So this is not a transfer of an instrument but a CHANGE of a product invariant: the boundary cannot be closed without
rewriting four accepted checks and without rewriting this declared boundary. Adjusting the expectations of
accepted checks to a new comparison is forbidden to the executor, therefore the remainder is returned to the architect.

**What else is named directly.** A comparison only by the registration number by itself does NOT catch the case
that the assignment calls a defect, in its own fixture: the number in the owner's identification is set by the
caller (there it equals 1), and the first registration in an empty registry also receives the number 1, therefore the
comparison "1 is not equal to 1" does not fire. The narrow writer has no such divergence, because its
owners always come from the registry through the chain. This is a separate argument that the common
writer needs its own sign of being outdated and not a copy of a foreign one.

**What this is NOT.** The atomicity of the pair "registration of the version and fixing of the set", a break of the
process and the number of unreleased records are not touched by this note and stay open.
The quality of training was not measured and is not claimed. No live HTTP host was executed on this path.
The evidence of the attempt: `qa-results/c74-generic-writer-live-version-20261208-exec/`.

## A note of 09.12.2026: a late publication takes the version number from the live registration

**What was repaired, in human words.** In the common writer of the nearest neighbours block
(`RegistryAddressedCorrectionWriter<TOutput>`, the file
`18.CapabilityTraining/KnnAnsweredDeliveryCorrectionApplication.cs`) two confirmations of one
owner are trained on ONE live version, therefore both candidates carry one and the same future
version value. The first publication shifted the live version, while the field of the second candidate stayed
the former one and was not computed anew. As a result the second publication registered THE SAME
version string a SECOND time: two records of the owner under one number appeared in the registry, and the published
memory of the winner turned out to be silently shadowed by a duplicate of the number; the two versions of the owner could not be
told apart by the number.

**What exactly changed in the code.** In the method that publishes an owner (`PublishCorrectedOwner`), inside the
already existing protected section and BEFORE the ordinary registration of the unit, the owner's live registration
is read by the product read of the registry (`ResolveLatestById`), and the number of the published version is
computed FROM IT by the same only helper of the next version by which it was computed at the
preparation of the candidate (the closed helper `NextVersion` of the same class). The read goes outside the lock,
in the same order as the other external calls of this section.

**What this edit is NOT, named directly.** Not a single new refusal and not a single new refusal
code appeared here. A sequential publication of an outdated candidate is still
PERMITTED: this is an accepted behaviour of the product, and the previous attempt to close it by a refusal was
cancelled exactly because four accepted checks turned red. The behaviour of all former branches is
kept byte for byte; when there is NO live registration of the owner at all, exactly the candidate field
that was published before is published, including an unfit form of a version, which the registry rejects itself.
This is also NOT a comparison of the live registration with the one being corrected, NOT an atomicity of the pair "registration of the version and
fixing of the set", NOT a break of the process and NOT a limit on the number of unreleased records: these
boundaries stay open. The quality of training was not measured and is not claimed. No live network
host was executed on this path.

**What this is proven by.** One check was added, appended to the end of the owner's check file,
(`Tests/TeachingRegistryPersistenceTests.cs`):
`OtherWriters_GenericPublishTakesVersionFromLiveOwnerRegistrationNotStaleCandidateField`. It
registers an owner in the product registry with the version "1.0.0", prepares two candidates of it
by the existing fixture `PrepareTwoGenericCandidatesForOneOwner`, publishes the winner, then
publishes the late one and asserts: the winner receives "1.0.1", the late one "1.0.2", the numbers
are different, there is exactly one record per number in the registry, and the surviving pair "last memory +
acting set" still describes the SECOND correction.

The sensitivity of the check is proven by a breakage WITHIN BOUNDS on a fully rebuilt build: if the
recomputation is replaced back by the candidate field, EXACTLY this check turns red with the text
"Expected: "1.0.2", Actual: "1.0.1"", while the other 123 checks of both affected groups stay
green, including all four accepted publication checks. After the bytes were returned and a repeated
full rebuild 140 checks of four groups became green, 0 red, 0 skipped.

The evidence of the attempt: `qa-results/card74-generic-publish-live-version-20261209-r01/`.

## 09.12.2026 — a refusal of fixing the set of lessons cancels the already made registration of the version

**What hurt, in human words.** The publication of a confirmed correction is TWO external
actions: the owner's new memory is registered in the registry of units, and the new set of lessons
is fixed in the storage as the acting one. If the registration passed and the fixing then refused,
the product stayed in a divergence: the owner's version is already PUBLISHED, while the FORMER
set of lessons stayed the acting one. The product would give out a memory trained on one set while considering another the acting one.
The comment at this very place directly admitted that the atomicity of the pair "is not done".

**What exactly changed in the code.** In the method that publishes an owner (`PublishCorrectedOwner` of the class
`RegistryAddressedCorrectionWriter`) the ordinary registration of the unit is replaced by the CANCELLABLE form of the same
product member of the registry: `InMemoryLogicalUnitRegistry.RegisterCompensatable`. Its list of inputs is
byte for byte the same, and the ordinary `Register` calls exactly it inside, therefore not a single new
check of the input and not a single new refusal code appeared. The description of the published version
is taken from the field `Descriptor` of the returned record, and the cancelling mark from its field `Token`. On a
refusal of the fixing `InMemoryLogicalUnitRegistry.Rollback` is called with this mark: it removes
EXACTLY its own record of the registry and no other. If the cancellation succeeded, the removed row of the waiting set
is RETURNED under the same lock and in the same order as on a refusal of the registration, therefore the already
paid native training is not lost and the same candidate is published later. The external calls
still go OUTSIDE the lock, and the right to publish the owner is released in the former `finally`.
The false comment about "atomicity is NOT done" is rewritten: it now names what the code does and
names the remainder that stayed.

**What this edit is NOT, named directly.** This is NOT a common atomicity of files and registries and NOT a
resistance to a break of the process. A named remainder stayed: the cancellation can FAIL: the mark
removes exactly its own record of the registry, and this record may no longer be there, for example somebody
else removed it. In this remainder the version is REALLY published, the set of lessons stayed UNfixed, no
durable mark of application appears, and the row of the waiting set is NOT returned for the former
reason: a repeated publication of THIS SAME candidate would register a second version for one lesson and
fix its set on top of a newer one. The cancellation does not rewind the counter of the registration
order of the registry: a cancelled order number is no longer issued again, and this does not affect the choice of the live
version. This is also NOT a comparison of the live registration with the one being corrected and NOT a limit on the number of
unreleased records: these boundaries stay open. The quality of training was not measured and is not
claimed. No live network host was executed on this path.

**What this is proven by.** One check was added, appended to the end of the owner's check file,
(`Tests/TeachingRegistryPersistenceTests.cs`):
`OtherWriters_GenericPublishRollsBackRegisteredVersionWhenLessonCommitFails`. It reuses the
existing fixture that prepares a candidate (`PrepareGenericOwnerCandidate`) and the existing
instrument around the product storage of lessons (`OtherWritersLessonCommitBarrierStore`), to which
one branch "the fixing refuses" was added, switched off by default; the former checks of this
instrument do not switch it on and see its former behaviour. The check registers an owner in the
product registry with the version "1.0.0", switches on the refusal of the fixing, calls the ordinary product
publication and asserts: exactly the refusal of the fixing goes outside; there is NO new version "1.0.1" in the
registry; exactly one record of the owner stayed, the former one; the live registration is the memory BEFORE the correction
and not the candidate's memory; the acting set of lessons is the former answer; and after the refusal is switched off THE SAME
candidate is published successfully under the number "1.0.1", and the surviving pair "last memory + acting
set" is consistent.

The sensitivity of the check is proven by a breakage WITHIN BOUNDS on a fully rebuilt build
(`dotnet build --no-incremental`): if ONLY the call of the cancellation is removed (everything else left),
exactly this check turns red with the text "Assert.DoesNotContain() Failure: Filter matched in
collection" and a visible record of the version "1.0.1" in the registry, that is, with exactly the former divergence of the pair.
After a bit-for-bit return of the source and a repeated full rebuild 125 checks of the two
affected groups (the owner's class and the consumer's class) became green, 0 red, 0 skipped, including all
four accepted publication checks of the common writer and the accepted consumer check "Two
publications of one owner each fix their own trained set".

The evidence of the attempt: `qa-results/card74-publication-atomicity-rollback-20261209/`.
