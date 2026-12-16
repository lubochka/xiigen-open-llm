# 27.TranslationDomain - implementation documentation

## 1. A map for Luba

`27.TranslationDomain` is the domain layer of translation: contracts for directions and requests, `TranslationMachine` as a learning machine, a routing flow for inference, direction adapters, internal trained units, checkpoint/cache/manifest contracts and runners for a batch/held-out check.

The main honest boundary: `TranslationMachine` really implements `ILearningMachine<TranslationDomain>` and has a checkpoint save/load for the trained state. But `ExportAsync`/`ImportAsync` separately are a metadata-only path. A manifest, a JSON report, a checkpoint path or an accuracy number do not prove product readiness without load/use evidence, held-out/product runner evidence and a check that train/held-out do not overlap.

## 2. UML for draw.io

```mermaid
flowchart TD
    Request["TranslationRoutingRequest<br/>source/target/topic/input"]
    Flow["TranslationRoutingFlow<br/>ILogicalFlow boundary"]
    Bootstrap["BootstrapTranslationAdapter<br/>deterministic fallback"]
    Trained["TrainedTranslationAdapter<br/>tokenizer -> executor -> verifier"]
    Machine["TranslationMachine<br/>ILearningMachine<TranslationDomain>"]
    Batch["TranslationLearningBatch<br/>train/held-out examples"]
    Tokenizer["SemanticTokenizerUnit<br/>patterns/signatures"]
    Executor["ExecutorUnit<br/>word/phrase/KNN maps"]
    Verifier["QualityVerifierUnit<br/>concept/term rules"]
    Checkpoint["TranslationMachineCheckpoint<br/>unit state + history + loop cursor"]
    Manifest["TranslationModelManifestContract<br/>safe asset refs"]
    DataManifest["TranslationTrainingDataContract<br/>corpus checksum/ref"]
    HeldOut["TranslationProductHeldOutRunner<br/>product held-out report"]
    BatchRunner["TranslationBatch029Runner<br/>contamination gate"]
    Tatoeba["TatoebaPilotLoopRunner<br/>resume/promotion loop"]

    Request --> Flow
    Flow --> Bootstrap
    Flow --> Trained
    Trained --> Tokenizer
    Trained --> Executor
    Trained --> Verifier
    Batch --> Machine
    Machine --> Tokenizer
    Machine --> Executor
    Machine --> Verifier
    Machine --> Checkpoint
    Checkpoint --> Manifest
    DataManifest --> HeldOut
    HeldOut --> Machine
    BatchRunner --> Machine
    Tatoeba --> Machine
```

### Simulations of the links

| Link | Example input | What happens | Expected result | What must not be claimed |
|---|---|---|---|---|
| `Request` -> `Flow` | `ru -> en`, topic `general`, text `привет` ("hello") | The flow checks `FlowId`, input, direction and adapter | `LogicalFlowResult` or an error code | A route does not prove a trained model |
| `Flow` -> `Bootstrap` | The adapter is not trained or the verifier did not accept the candidate | The bootstrap returns a fallback string | Low confidence / bootstrap result | This is not a trained translation |
| `Flow` -> `Trained` | There are trained runtime units | Tokenizer -> executor -> verifier | The translation is accepted or a fallback | One accepted candidate does not prove generalization |
| `Batch` -> `Machine` | A structured batch with train and held-out rows | Non-held-out rows train the units; held-out measures accuracy | `LearningBatchResult` | A batch without an independent check does not prove a product |
| `Machine` -> `Checkpoint` | `SaveCheckpointAsync(path)` | Exports the unit state and writes JSON atomically | A checkpoint for `LoadCheckpointAsync` | Path/JSON without fresh load is not equal to a ready model |
| `Manifest` -> asset | Safe refs and accuracy | Checks the schema, filenames, relative refs | Valid manifest contract | A manifest does not replace runtime evidence |
| `BatchRunner` -> `Machine` | Train/held-out split | Checks overlap before claiming accuracy | An error on contamination | An overlapping split must not be considered held-out |
| `Tatoeba` -> `Machine` | Loop corpus + checkpoint | Trains batches, saves cursor/history | Resume/continue path | A loop report without a launch does not prove quality |

## 3. Algorithms without code

### Algorithm A: `TranslationMachine.TrainStructuredBatchAsync`

- Signature: `TrainStructuredBatchAsync(TranslationLearningBatch batch, CancellationToken ct = default)`.
- Input: `TranslationLearningBatch` with `Examples`, `UnitId`, train/held-out flags and JSON outputs.
- Output: `OperationResult<LearningBatchResult>`.
- Behaviour: `CANCELLED`, `BATCH_REQUIRED`, `BATCH_EMPTY`; then non-held-out examples are passed into `_unitTrainers` by `UnitId`; identities are saved for the checkpoint; held-out rows give `MeasureHeldOutAccuracy`, otherwise unit coverage is computed.
- Does not prove: quality outside the held-out/product runner if there is no fresh run/load/use evidence.

### Algorithm B: legacy `TranslationMachine.TrainBatchAsync`

- Signature: `TrainBatchAsync(LearningBatch<TranslationDomain> batch, CancellationToken ct = default)`.
- Input/output: generic learning batch -> `OperationResult<LearningBatchResult>`.
- Behaviour: a bootstrap/legacy path with guards and a scalar accuracy bump of about `0.01`.
- Does not prove: a real training of tokenizer/executor/verifier units.

### Algorithm B2: the evaluation `TranslationMachine.EvaluateAsync`

- Signature: `EvaluateAsync(LearningEvaluationSet<TranslationDomain> evalSet, CancellationToken ct = default)`.
- Input/output: evaluation set -> `OperationResult<LearningEvaluationResult>`.
- Behaviour: if there is already structured training, the machine performs a translation and compares the expected output; in the bootstrap/legacy state the evaluation stays limited by scalar logic.
- Does not prove: quality on new user data without up-to-date held-out/product runner evidence.

### Algorithm C: `TranslationRoutingFlow.ExecuteAsync`

- Signature: `ExecuteAsync(LogicalFlowRequest<TranslationRoutingRequest> request, CancellationToken cancellationToken = default)`.
- Input: a logical request with `FlowId`, `RunId`, `TranslationRoutingRequest`.
- Output: `OperationResult<LogicalFlowResult>`.
- Behaviour: guards for cancel/null/wrong flow/null input; direction resolve; adapter lookup; adapter call; metrics/evidence/result packaging.
- Does not prove: that the adapter is trained or that the output is of quality.

### Algorithm D: `TrainedTranslationAdapter.TranslateAsync`

- Signature: `TranslateAsync(TranslationRoutingRequest request, CancellationToken cancellationToken = default)`.
- Input/output: routing request -> `OperationResult<TranslationRoutingResult>`.
- Behaviour: `TranslationSemanticTokenizer` tokenizes; `ExecutorUnit` builds the candidate; `QualityVerifierUnit` verifies; the accepted branch requires confidence/verification, otherwise a fallback.
- Does not prove: a fallback or an exact-map hit are not generalization.

### Algorithm E: trained units

- `SemanticTokenizerUnit.Tokenize(string text, string language)` -> `SemanticTokenSequence`; `TrainOnExample(TranslationLearningExample example)` teaches signatures/patterns.
- `ExecutorUnit.Execute(SemanticTokenSequence tokens, string topicDomain)` -> candidate; `TrainOnExample(...)` fills the exact source map, word map, phrase map and KNN store.
- `QualityVerifierUnit.Verify(string candidate, SemanticTokenSequence tokens)` -> pass/score; `TrainOnExample(...)` teaches concept rules and required terms.
- Does not prove: a separate unit without machine checkpoint/manifest/load is not a finished product asset.

### Algorithm E2: the common KNN store `TranslationKnnStore`

- Where the logic lives: `27.TranslationDomain/TranslationUnitContracts.cs`, the class `TranslationKnnStore`.
- Signatures: `AddPair(string signature, string sourceText, string targetText)`, `FindNearest(string signature, int k = 3)`, `FindNearestCascade(string fullSignature, string prefixSignature, string structureSignature, int k = 3, string? querySourceText = null, bool enableEnglishPolarityField = false, Func<string, string, bool>? candidatePredicate = null)`, `Count`, `ExportCheckpoint()`, `ImportCheckpoint(TranslationKnnStoreCheckpoint checkpoint)`.
- Two closing optional arguments of the cascade, both with a default value that keeps the former behaviour for all present callers:
  - `enableEnglishPolarityField`, `false` by default: switches on a comparison of the sign of an English utterance before the former rule of copular sentences (the transfer "the sign of an English utterance", section 11 of this document);
  - `candidatePredicate`, `null` by default: the caller's question about one already selected candidate: can this record be given at all. It is applied AFTER the selection and the trimming of each level, and a level emptied because of it does not end the search but falls through to the next, wider one (the transfer "a check of the fitness of the target between levels", address P64).
- Input: structural signatures from the tokenizer/unit training, the source text and the target translation.
- Output: a list `(Source, Target)` of the nearest trained pairs, the counter of stored pairs or `TranslationKnnStoreCheckpoint`.
- Behaviour: `AddPair` puts a learned `(signature -> source/target)` into a bucket; `FindNearest` first looks for the exact signature, then for a partial component overlap; `FindNearestCascade` goes from the full signature to the prefix and structure signature with a source-aware guard, while the threshold of the most exact level is now exactly the same as that of the wider levels: the constant `SourceAwareBroadSignatureSimilarity` and not a zero and not a choice between two thresholds by the kind of signature (the transfer "a constant threshold of the source at the most exact level", address P62); `ExportCheckpoint` saves all pairs in a deterministic flat list, and `ImportCheckpoint` clears the store and restores the pairs through `AddPair`.
- How `ExecutorUnit` uses it: the executors write pairs into the common `TranslationKnnStore` during training and read it during inference as a bridge between training and translation.
- Does not prove: a KNN hit or an exact-memory retrieval is a trained state but by itself proves neither held-out generalization nor the quality of the product.

### Algorithm F: batch/contracts/runners

- `TranslationStructuredBatchBuilder.BuildRuEnGeneralBatch(...)` and `BuildGeneralBatch(...)`: build tokenizer/executor/verifier examples from train-ready pairs.
- `TranslationMachine.ExportCheckpoint`, `ImportCheckpoint`, `SaveCheckpointAsync`, `LoadCheckpointAsync` and `TranslationCheckpointCache`: save, load and cache the full trained state by path/write timestamp/length.
- `TranslationModelManifestContract.Create/IsValidSharedAssetManifest`: fix safe relative asset refs.
- `TranslationTrainingDataContract.CreateManifest/IsValidSharedTrainingDataManifest`: fix the corpus filename, sha256 and pair count.
- `TranslationProductHeldOutRunner`, `TranslationBatch029Runner`, `TatoebaPilotLoopRunner`: give runtime paths for held-out reports, contamination checks, checkpoint resume/continue and promotion decisions.
- `TranslationBatch029Runner.RunAsync(..., postTrainingReads, postTrainingCheckpointPath)`: at the request of the caller it reads the named sources AFTER training from the same trained instance, by the same path of the orchestrator and with the same three marks of the request (the source language, the translation language, the topic), and returns for every reading the actual text, the exact match with the named expectation, the sign of a stub and the product's own readings: the memory level, the topic and the pair of languages. The second parameter saves EXACTLY this trained instance by the standard `SaveCheckpointAsync`, and the `PostTrainingCheckpointRef` of the report is a real file, unlike `CheckpointRef`, which comes from `ExportAsync` and is a mark of the version. Without a request not a single reading is performed and not a single former field of the report changes. A marker check does not serve as a verdict here: "This important file is already available" and its negation have one and the same marker.

### Algorithm G: DPO tokens see the translation and not the service hints

- Where the logic lives: `27.TranslationDomain/TranslationDpoTrainerBridge.cs`, the class `TranslationDpoTextFeaturizer`.
- Signatures: `BuildTrainDpoBatches(...)`, `BuildHeldOutEvaluationDpoBatches(...)`; inside both boundaries go through `BuildRecord` and a cleaning of the model-visible text.
- Input: raw `DpoPair` with chosen/rejected and the audit-only blocks `[WRONG: ...]`, `[PHRASE: source => target]`, `[AGREEMENT: source => target]`.
- Output: `TranslationDpoBatchRecord` with the raw `SourcePair` for the audit and cleaned token ids / fingerprints for the model.
- Behaviour: before tokenization the bridge removes only closed square blocks `WRONG:` and valid `PHRASE:` / `AGREEMENT:` with `=>`; ordinary brackets, the same prefixes without an arrow and unclosed brackets stay text of the translation.
- Protection: if chosen or rejected is empty after the cleaning, the row is rejected before tensors are created; the format of the admitted tensor context is now `translation-dpo-final-token-tensors-v2`.
- Does not prove: the cleaning by itself proves neither the quality of the translation nor held-out generalization; it only closes a leak of service hints into the model input.

### Algorithm G2: the admission of a translation pair rests on the raw text

- Where the issuing of the admission lives: `TranslationDpoTrainingHandoffBuilder.BuildSeedCorpusTrainHandoff`.
- The issuer of the admission: exactly `TranslationDpoTrainingHandoffBuilder`.
- The authorship of the sides: chosen and rejected receive `DpoPairSideAuthorKind.User` only after a check of the passport of the row: `synthetic_self_authored`, the licence `project_internal_self_authored`, provider/model `none`, no external API, no closed teacher, the author is non-empty.
- Raw binding: the admission fingerprint is computed over the actual `TrainerPair.Prompt`, `TrainerPair.Chosen`, `TrainerPair.Rejected`; this includes a permitted train-ready replacement pair if it came as an already validated artifact.
- Bridge protection: before tokenization `TranslationDpoTrainerBridge` links the admission with the raw pair anew. A `with` mutation of Prompt/Chosen/Rejected after the passport is issued fails with `DPO_PAIR_ADMISSION_CONTENT_MISMATCH`; diagnostic stripping cannot become a new admitted content.
- The held-out boundary: held-out evaluation rows have no training admission, and the evaluation `DpoBatch` leaves `Admission = null`.
- Scope: this is only the translation substage 2/5 of Prompt 10. Translation handoff and translation tokenization bridge are filled; CapabilityTraining, Wiki, DesignConversion, an external experimental runner and enforcement in `DpoTrainer` are not part of this slice. Therefore a full green status of the door is not claimed: protected trainer inputs stay 0/3, product bridges with admission are 2/5 now.

> Current note of 29.08.2026: the line above is kept as the historical status of the
> translation slice and does not describe the present state of the whole contour. Now
> all five product places of creating a pair are accounted for, and the three changing entrances
> of the trainer require an admission and reject a paid external model on any side.
> The point package that checks the current link at the tip
> `c325d52a37c8faeb8923fb1d7d44f5f4215ef05c` passed 18 of 18 checks; the full
> set of tests was not launched and is not declared green.

### Algorithm H: the launch of Translation DPO does not lose the server context of reproducibility

- Where the common contract lives: `11.DPO/DpoTrainingReproducibilityContext.cs`.
- Where the adapter of the server authority lives: `27.TranslationDomain.Tools/TranslationDpoModelServerCoordinator.cs`.
- Where the fail-closed launch lives: `27.TranslationDomain/TranslationDpoTrainEvaluateRunner.cs`.
- Input: ModelServer creates `DesignConversionDpoPolicyRandomContext` with a root seed, the fingerprint of the training configuration and three different domains of random streams: policy, reference and fresh-load.
- Adaptation: the coordinator, which alone sees both ModelServer and Translation DPO, translates this server context into the common DPO contract. `27.TranslationDomain` itself does not depend on `44.DesignConversionDomain`.
- Protection of an initial run: the runner first checks the context and builds evidence; only after this are reading the corpus, creating output/checkpoint paths, model factories, the mutation-admission lease and the JSON report permitted.
- Protection of a continuation: the source report has to contain a valid `DpoTrainingReproducibilityEvidence`, and its canonical context hash must match the current context. Old reports are read as JSON but cannot be continued without evidence.
- What the report writes: the typed context, the canonical SHA-256 context hash and refs to the root seed, the training config fingerprint, the random derivation scheme and the context hash.
- Does not prove: this slice saves and checks the server context before side effects but does not yet promise a bit-identical checkpoint and does not prove that every stochastic adapter/topology step already uses this context. This is the next slice of reproducibility.

### Algorithm I: Translation DPO training pairs live in a repository-owned store

- Where the typed context lives: `27.TranslationDomain/TranslationRepositoryOwnedDpoDatasetContext.cs`.
- Where the fail-closed disk-first route lives: `27.TranslationDomain/TranslationDpoTrainEvaluateRunner.cs`.
- Where the conversion of sealed common rows back into the translation handoff lives: `27.TranslationDomain/TranslationDpoTrainingHandoff.cs`.
- Disabled value: `TranslationRepositoryOwnedDpoDatasetContext.Disabled` leaves the old seed corpus plus the translation-artifact path.
- Enabled input: the context contains a validated `RepositoryOwnedDpoDatasetAddress` and `RepositoryOwnedDpoDatasetRequestIdentity`; an incorrect address or identity stops the runner before the training artifact is read, before a trainer mutation, an output report and a checkpoint.
- Exact sealed hit: the runner first opens `training-data/dpo/<domain>/<pattern>/<version>/manifest.json` through `RepositoryOwnedDpoDatasetResolver`; if the manifest and the ordered pair files matched the request identity, the training handoff is built from the reopened common `DpoPair` rows. The legacy `TranslationTrainingDataArtifactStore` is not loaded for training rows.
- The Authorship/provenance passport: reopened common `DpoPair` rows are not compressed back into a poor `User/User` admission. `TranslationDpoTrainingHandoffRecord` carries `TranslationRepositoryOwnedDpoPairPassport`: the open teacher, the governance decision and the authorship of the sides. For the current translation projection the trainer admission has to be `OpenTeacher` on the chosen side and `LocalModel` on the rejected side; legacy seed rows stay an explicit `User/User` path without a repository passport.
- Clean miss: only a provably empty repository-owned dataset permits performing the existing validated seed/artifact-to-handoff path once. Train-ready rows are projected into common rich `DpoPair` records with the full provenance/authorship/governance identity kept, are sealed by the resolver, reopened from disk and only then go into the training handoff.
- Fail-closed states: a request mismatch, a corrupt manifest, a hash mismatch, a partial dataset, a foreign/legacy shape, a projection failure, a missing repository passport, a mutated teacher provenance, a mutated governance decision or a side-authorship/admission mismatch stop the runner before a checkpoint write and before a trainer mutation.
- The held-out boundary: the common `DpoPair` does not store everything needed for an honest held-out translation: the expected target text, the held-out row identity and the translation direction/source metadata. Therefore this slice reuses the repository-owned store only for training pairs; the held-out evaluation still requires an explicit seed corpus source and is not replaced by a teacher output.
- The boundary of the model: `RepositoryOwnedDpoDatasetContext` answers only for DPO rows. The continuation and the publication of weights are switched on by a separate `TranslationRepositoryOwnedModelCheckpointContext`; the legacy `CheckpointDirectory` stays a compatible local artifact path only for the disabled route. In the enabled route it receives no model bytes, metrics, lock files or report artifacts.

### Algorithm J: Translation DPO continues a repository-owned policy checkpoint

- Where the typed context lives: `27.TranslationDomain/TranslationRepositoryOwnedModelCheckpointContext.cs`.
- Where the common storage contract lives: `14.ContinuousLearning/Training/RepositoryOwnedTrainingArtifactLayout.cs`, `RepositoryOwnedModelCheckpointLoader.cs`, `RepositoryOwnedModelCheckpointManifest.cs`.
- Where the wired route is: `27.TranslationDomain/TranslationDpoTrainEvaluateRunner.cs` and `27.TranslationDomain.Tools/TranslationDpoModelServerCoordinator.cs`.
- Disabled value: `TranslationRepositoryOwnedModelCheckpointContext.Disabled` keeps the former behaviour of the runner and its `CheckpointDirectory`.
- Enabled input: the context sets an exact model identity under `training-artifacts/models/<domain>/<design-pattern>/<model>/<version>`, exact runtime compatibility fingerprints, provenance refs and an explicit cold-start policy. An arbitrary external output/checkpoint directory is not accepted as model authority and is not used as a trainer artifact directory.
- The order of loading: the runner first validates the DPO context and the model context. Then policy/reference/fresh-load receive the obligatory seeded LoRA form. Only after this, but before the trainer lease, before `DpoTrainer` is created and before the first mutation, `RepositoryOwnedModelCheckpointLoader.LoadLatestCompatible` looks for a sealed compatible parent and gives a fresh verified stream; exactly this stream is loaded into the policy model.
- Cold start: permitted only for exact missing states (`no tree` or `no sealed candidate`) and only if the context contains a non-empty human reason. A corrupt, ambiguous, unavailable or incompatible-only candidate stops the run; a silent fallback to a fresh model is forbidden.
- Publication: after loader/start evidence the runner computes exactly one next-step root: a cold start publishes step 1, a continuation publishes the checked `parent.Step + 1`. `DpoTrainer` writes `dpo_policy_step_*.bin`, metrics and lock files into the same repository step root; then `RepositoryOwnedModelCheckpointManifestSealer.PersistAndSeal` copies the actual trainer policy file into `weights.bin` and at once calls `OpenSealed`. The manifest links the weights with the exact sealed DPO dataset manifest, the runtime compatibility, the parent identity or the cold-start reason and the provenance refs.
- Failure boundary: if the publication or reopen/verify fails, the runner returns a failure and writes no success report. The caller-supplied legacy checkpoint directory stays absent; a partial attempt, if there is one, stays only inside the canonical repo-shaped `training-artifacts/models/.../checkpoints/<step>` tree and loader fails closed until a sealed manifest/weights pair exists.
- Proven by focused tests: the first cold start publishes step 1 with `parent=null` and the reason; two consecutive enabled runs with one and the same external decoy/options continue from step 1 to step 2 without the external directory; a continuation chooses the latest compatible parent and publishes `parent+1`; corrupt/incompatible/ambiguous/invalid bytes fail before a trainer mutation; the DPO manifest binding is checked through the common sealer; the SHA-256 of the sealed `weights.bin` matches the actual trainer policy checkpoint; `training-artifacts` stays a non-ignored Git path.
- Does not prove: a real Chinese-model training, the quality of translation, a production corpus/teacher run, a fresh clone LFS materialization. The tests use tiny deterministic temp fixtures outside the canonical live tree and create no real DPO/weights in the working tree.

## 4. Exact quotes from the code

### Structured training works by unit trainers

`27.TranslationDomain/TranslationMachine.cs:83-132`

```csharp
    public Task<OperationResult<LearningBatchResult>> TrainStructuredBatchAsync(
        TranslationLearningBatch batch,
        CancellationToken ct = default)
    {
        if (ct.IsCancellationRequested)
            return Task.FromResult(OperationResult<LearningBatchResult>.Fail("Structured training cancelled.", "CANCELLED"));

        if (batch is null)
            return Task.FromResult(OperationResult<LearningBatchResult>.Fail("Structured training batch is required.", "BATCH_REQUIRED"));

        if (batch.Examples.Count == 0)
            return Task.FromResult(OperationResult<LearningBatchResult>.Fail(
                "Structured training batch must contain at least one example.", "BATCH_EMPTY"));

        var startMs = Environment.TickCount64;
        var accuracyBefore = _accuracyAfterLastBatch;
        var trainedUnits = new HashSet<string>(StringComparer.Ordinal);

        foreach (var example in batch.Examples.Where(example => !example.HeldOut))
        {
            if (!_unitTrainers.TryGetValue(example.UnitId, out var trainer))
                continue;

            trainer.TrainOnExample(example);
            trainedUnits.Add(example.UnitId);
            if (!_structuredTrainingIdentities.Any(identity =>
                    string.Equals(identity.ExampleId, example.ExampleId, StringComparison.Ordinal) &&
                    string.Equals(identity.UnitId, example.UnitId, StringComparison.Ordinal)))
                _structuredTrainingIdentities.Add(new TranslationStructuredTrainingIdentityCheckpoint(
                    example.ExampleId,
                    example.SourceId,
                    example.UnitId,
                    batch.BatchId));
        }

        var heldOut = batch.Examples.Where(example => example.HeldOut).ToArray();
        var accuracyAfter = heldOut.Length > 0
            ? MeasureHeldOutAccuracy(heldOut)
            : MeasureUnitCoverage(trainedUnits);

        var rewardMargin = batch.Examples.All(example =>
            example.RejectedOutputJson.Contains("[WRONG:", StringComparison.Ordinal))
                ? 0.03
                : 0.0;

        _hasStructuredTraining = trainedUnits.Count > 0;
        _accuracyAfterLastBatch = accuracyAfter;
        IncrementPatchVersion();

        var result = new LearningBatchResult(
```

Why it matters: this is the actual algorithm and not only a class name: guards, unit trainer dispatch, a held-out branch and a reward margin.

### The metadata export is not a full restore

`27.TranslationDomain/TranslationMachine.cs:199-221`

```csharp
    public Task<OperationResult<LearningMachineExport>> ExportAsync(CancellationToken ct = default)
    {
        // Return early if cancellation was requested before doing any work.
        if (ct.IsCancellationRequested)
            return Task.FromResult(OperationResult<LearningMachineExport>.Fail("Export cancelled.", "CANCELLED"));

        // Build a metadata record. CheckpointRef here is not a file path — it is a placeholder.
        // For a real checkpoint that restores trained state, call SaveCheckpointAsync instead.
        var export = new LearningMachineExport(
            MachineId: MachineId,
            DomainTag: DomainTag,
            Version: _currentVersion,
            CheckpointRef: $"{MachineId}/{_currentVersion}/checkpoint",
            ManifestRef: $"{MachineId}/{_currentVersion}/manifest.json",
            AccuracyAtExport: _accuracyAfterLastBatch,
            ExportedAtUtc: DateTimeOffset.UtcNow);

        return Task.FromResult(OperationResult<LearningMachineExport>.Ok(export));
    }

    // ImportAsync restores only scalar metadata (version, accuracy) from an export record.
    // It does NOT restore trained unit state. For full restore from disk use LoadCheckpointAsync.
    // This method is the metadata counterpart to ExportAsync — not a trained-model load path.
```

Why it matters: the source itself forbids replacing a full checkpoint restore by a metadata-only export/import.

### The checkpoint contains the unit state

`27.TranslationDomain/TranslationMachine.cs:254-295`

```csharp
    public OperationResult<TranslationMachineCheckpoint> ExportCheckpoint()
    {
        // Verify that the machine has typed unit references required for checkpoint export.
        if (_runtime is null)
            return OperationResult<TranslationMachineCheckpoint>.Fail(
                "Runtime state is not available for this machine.", "RUNTIME_STATE_UNAVAILABLE");

        // Map the in-memory training history to checkpoint records.
        var historyEntries = _trainingHistory
            .Select(h => new TranslationTrainingHistoryEntryCheckpoint(
                BatchId: h.BatchId,
                RowsTrained: h.RowsTrained,
                AccuracyBefore: h.AccuracyBefore,
                AccuracyAfter: h.AccuracyAfter,
                RewardMargin: h.RewardMargin,
                CpuMs: h.CpuMs,
                PeakRamMb: h.PeakRamMb,
                ElapsedMs: h.ElapsedMs,
                PromotedUnitIds: h.PromotedUnitIds))
            .ToList();

        // Build the top-level checkpoint record from machine fields and all unit exports.
        var checkpoint = new TranslationMachineCheckpoint(
            SchemaVersion: 1,
            MachineId: MachineId,
            DomainTag: DomainTag,
            Version: _currentVersion,
            AccuracyAfterLastBatch: _accuracyAfterLastBatch,
            HasStructuredTraining: _hasStructuredTraining,
            ExportedAtUtc: DateTimeOffset.UtcNow,
            KnnStore: _runtime.KnnStore.ExportCheckpoint(),
            SemanticTokenizer: _runtime.SemanticTokenizer.ExportCheckpoint(),
            Executors: _runtime.Executors.Values.Select(e => e.ExportCheckpoint()).ToList(),
            QualityVerifier: _runtime.Verifier.ExportCheckpoint(),
            TrainingHistory: historyEntries,
            StructuredTrainingIdentities: _structuredTrainingIdentities
                .OrderBy(identity => identity.ExampleId, StringComparer.Ordinal)
                .ThenBy(identity => identity.UnitId, StringComparer.Ordinal)
                .ToList(),
            TatoebaLoop: null);  // Runner sets TatoebaLoop when it calls SaveCheckpointAsync.

        return OperationResult<TranslationMachineCheckpoint>.Ok(checkpoint);
```

Why it matters: it is visible here which trained artifacts really get into the checkpoint.

### Fresh load restores a new machine from a checkpoint

`27.TranslationDomain/TranslationMachine.cs:447-486`

```csharp
    public static async Task<OperationResult<TranslationMachineLoadResult>> LoadCheckpointAsync(
        string checkpointPath,
        CancellationToken ct = default)
    {
        // Validate the checkpoint path and check file existence before reading.
        if (ct.IsCancellationRequested)
            return OperationResult<TranslationMachineLoadResult>.Fail("Load cancelled.", "CANCELLED");
        if (string.IsNullOrWhiteSpace(checkpointPath))
            return OperationResult<TranslationMachineLoadResult>.Fail(
                "Checkpoint path is required.", "CHECKPOINT_PATH_REQUIRED");
        if (!File.Exists(checkpointPath))
            return OperationResult<TranslationMachineLoadResult>.Fail(
                $"Checkpoint file not found: {checkpointPath}", "CHECKPOINT_NOT_FOUND");

        // Read and deserialise the checkpoint JSON.
        TranslationMachineCheckpoint checkpoint;
        try
        {
            var json = await File.ReadAllTextAsync(checkpointPath, System.Text.Encoding.UTF8, ct);
            var parsed = JsonSerializer.Deserialize<TranslationMachineCheckpoint>(
                json, TranslationCheckpointJsonOptions.Standard);
            if (parsed is null)
                return OperationResult<TranslationMachineLoadResult>.Fail(
                    "Checkpoint deserialisation returned null.", "CHECKPOINT_DESERIALIZE_FAILED");
            checkpoint = parsed;
        }
        catch (Exception ex)
        {
            return OperationResult<TranslationMachineLoadResult>.Fail(ex.Message, "CHECKPOINT_READ_FAILED");
        }

        // Create a fresh machine and restore all trained state from the checkpoint.
        var machine = new TranslationMachine();
        var importResult = machine.ImportCheckpoint(checkpoint);
        if (!importResult.IsSuccess)
            return OperationResult<TranslationMachineLoadResult>.Fail(importResult.ErrorMessage, importResult.ErrorCode);

        // Return the fully restored machine with the runner loop cursor — ready for inference without replay.
        return OperationResult<TranslationMachineLoadResult>.Ok(
            new TranslationMachineLoadResult(machine, checkpoint.TatoebaLoop));
```

Why it matters: this is a source-backed fresh-load path. It proves the load mechanics but does not replace held-out/product quality.

### The routing flow chooses the adapter

`27.TranslationDomain/TranslationRoutingFlow.cs:39-119`

```csharp
    public async Task<OperationResult<LogicalFlowResult>> ExecuteAsync(
        LogicalFlowRequest<TranslationRoutingRequest> request,
        CancellationToken cancellationToken = default)
    {
        // Return cancellation immediately when the token was already cancelled.
        if (cancellationToken.IsCancellationRequested)
            return OperationResult<LogicalFlowResult>.Fail("Translation routing flow cancelled.", "CANCELLED");

        // Require a non-null request at the flow boundary.
        if (request is null)
            return OperationResult<LogicalFlowResult>.Fail("Logical flow request is required.", "REQUEST_REQUIRED");

        // Reject requests for a different flow id to prevent misrouting.
        if (!string.Equals(request.FlowId, FlowId, StringComparison.Ordinal))
            return OperationResult<LogicalFlowResult>.Fail(
                $"Unsupported flow id '{request.FlowId}'. Expected '{FlowId}'.", "UNSUPPORTED_FLOW_ID");

        // Reject null input — the routing request is always required.
        if (request.Input is null)
            return OperationResult<LogicalFlowResult>.Fail("TranslationRoutingRequest input is required.", "INPUT_REQUIRED");

        // Resolve which direction adapter should handle this source→target pair.
        var directionResult = ResolveDirection(request.Input.SourceLanguage, request.Input.TargetLanguage);
        if (!directionResult.IsSuccess)
            return OperationResult<LogicalFlowResult>.Fail(directionResult.ErrorMessage, directionResult.ErrorCode);

        var direction = directionResult.Value!;

        // Look up the adapter for the resolved direction.
        if (!_adapters.TryGetValue(direction, out var adapter))
            return OperationResult<LogicalFlowResult>.Fail(
                $"No adapter registered for direction '{direction}'.", "ADAPTER_NOT_FOUND");

        // Delegate the actual translation to the direction adapter.
        var adapterResult = await adapter.TranslateAsync(request.Input, cancellationToken);
        if (!adapterResult.IsSuccess)
            return adapterResult.MapError<LogicalFlowResult>();

        var translationResult = adapterResult.Value!;

        // Build a minimal LogicalFlowSummary from the translation outcome.
        var passed = translationResult.Confidence > 0.0;
        var summary = new LogicalFlowSummary(
            SummaryId: $"{FlowId}-{request.RunId}",
            Tier: 1,
            BaselinePrimary: 0,
            EnhancedPrimary: translationResult.Confidence,
            PrimaryMetricName: "translation_confidence",
            LowerIsBetter: false,
            Passed: passed,
            ShouldScaleUp: false,
            NextAction: passed ? "return_translation" : "request_more_context",
            ScalingSignal: 0,
            ScalingSignalNote: "",
            Notes: $"direction={direction}; adapter_id={translationResult.AdapterId}; topic={request.Input.TopicDomain}",
            BaselineTimeMs: 0,
            EnhancedTimeMs: 0);

        // Build the metrics dictionary for traceability and monitoring.
        var metrics = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["direction"]            = direction.ToString(),
            ["adapter_id"]           = translationResult.AdapterId,
            ["source_language"]      = request.Input.SourceLanguage,
            ["target_language"]      = request.Input.TargetLanguage,
            ["topic_domain"]         = request.Input.TopicDomain,
            ["confidence"]           = translationResult.Confidence.ToString("F4", CultureInfo.InvariantCulture),
            ["input_length"]         = request.Input.InputText.Length.ToString(CultureInfo.InvariantCulture),
            ["translated_length"]    = translationResult.TranslatedText.Length.ToString(CultureInfo.InvariantCulture)
        };

        // Build and return the LogicalFlowResult carrying the translated text.
        var flowResult = new LogicalFlowResult(
            FlowId: FlowId,
            ScenarioId: ScenarioId,
            OverallVerdict: passed ? "TRANSLATED" : "TRANSLATION_LOW_CONFIDENCE",
            FinalHumanResult: translationResult.TranslatedText,
            Summary: summary,
            Metrics: metrics,
            EvidenceIds: [$"translation-adapter:{translationResult.AdapterId}"],
            Warnings: passed ? [] : ["Low confidence — Bootstrap adapter has no trained weights yet."]);
```

Why it matters: this is the `ILogicalFlow` boundary; it chooses the adapter and returns a traceable result but is not `ILearningMachine`.

### A trained adapter can go into a fallback

`27.TranslationDomain/TranslationDirectionAdapters.cs:112-136`

```csharp
    public Task<OperationResult<TranslationRoutingResult>> TranslateAsync(
        TranslationRoutingRequest request,
        CancellationToken cancellationToken = default)
    {
        if (cancellationToken.IsCancellationRequested)
            return Task.FromResult(OperationResult<TranslationRoutingResult>.Fail("Translation cancelled.", "CANCELLED"));

        var tokens = _semanticTokenizer.Tokenize(request.InputText, request.SourceLanguage);
        var candidate = _executor.Execute(tokens, request.TopicDomain);
        var verification = _verifier.Verify(candidate.Text, tokens);

        var phraseMapCandidate = candidate.AdapterId.EndsWith("-phrase-map", StringComparison.Ordinal);
        if (candidate.Confidence >= 0.5 && (verification.Pass || (phraseMapCandidate && candidate.Confidence >= 0.85)))
        {
            var result = new TranslationRoutingResult(
                Direction,
                candidate.Text,
                Math.Min(0.99, Math.Max(candidate.Confidence, verification.Score)),
                candidate.AdapterId);
            return Task.FromResult(OperationResult<TranslationRoutingResult>.Ok(result));
        }

        return _fallback.TranslateAsync(request, cancellationToken);
    }
}
```

Why it matters: even a trained adapter does not always return a trained result; the fallback branch must not be passed off as trained quality.

### `TranslationKnnStore` stores pairs source/target under a structural signature

`27.TranslationDomain/TranslationUnitContracts.cs:196-234`

```csharp

    // _store maps structural signature to the list of (source, target) translation pairs.
    private readonly Dictionary<string, List<(string Source, string Target)>> _store
        = new(StringComparer.Ordinal);

    // AddPair stores one learned translation pair under its structural signature.
    public void AddPair(string signature, string sourceText, string targetText)
    {
        // Ensure the bucket for this signature exists.
        if (!_store.TryGetValue(signature, out var bucket))
        {
            bucket = new List<(string, string)>();
            _store[signature] = bucket;
        }
        // Append the new pair to the bucket — later pairs have higher DPO preference signal.
        bucket.Add((sourceText, targetText));
    }

    // FindNearest returns up to k translation pairs with signatures closest to the query.
    // Exact match is tried first; partial component overlap is the fallback.
    public IReadOnlyList<(string Source, string Target)> FindNearest(string signature, int k = 3)
    {
        // Exact match: return the bucket directly when the signature is known.
        if (_store.TryGetValue(signature, out var exact))
            return exact.Take(k).ToList();

        // Partial match: score each stored signature by component overlap with the query.
        var queryComponents = new HashSet<string>(signature.Split('|'), StringComparer.Ordinal);
        return _store
            .Select(kv => (
                Score: kv.Key.Split('|').Count(c => queryComponents.Contains(c)),
                Pairs: kv.Value))
            .Where(x => x.Score > 0)
            .OrderByDescending(x => x.Score)
            .Take(k)
            .SelectMany(x => x.Pairs)
            .Take(k)
            .ToList();
    }
```

Why it matters: this is an explicit in-memory trained state for KNN retrieval. It stores source/target pairs, but a exact/nearest lookup is not a proof of generalization without a held-out check.

### `TranslationKnnStore.FindNearestCascade` limits a broad fallback by a source-aware guard

`27.TranslationDomain/TranslationUnitContracts.cs:253-308`

```csharp
    public IReadOnlyList<(string Source, string Target)> FindNearestCascade(
        string fullSignature,
        string prefixSignature,
        string structureSignature,
        int k = 3,
        string? querySourceText = null,
        bool enableEnglishPolarityField = false,
        Func<string, string, bool>? candidatePredicate = null)
    {
        var fullThreshold = SourceAwareBroadSignatureSimilarity;
        var full = ApplyCandidatePredicate(
            FindExactWithSourceGuard(fullSignature, k, querySourceText, fullThreshold, enableEnglishPolarityField),
            candidatePredicate);
        if (full.Count > 0) return full;

        var prefix = ApplyCandidatePredicate(
            FindExactWithSourceGuard(prefixSignature, k, querySourceText, SourceAwarePrefixSimilarity, enableEnglishPolarityField),
            candidatePredicate);
        if (prefix.Count > 0) return prefix;

        var structure = ApplyCandidatePredicate(
            FindExactWithSourceGuard(structureSignature, k, querySourceText, SourceAwareBroadSignatureSimilarity, enableEnglishPolarityField),
            candidatePredicate);
        if (structure.Count > 0) return structure;

        return [];
    }
```

Why it matters: the cascade does not simply take any similar record. The threshold of the source now stands at ALL three levels, including the most exact one: it has the same constant `SourceAwareBroadSignatureSimilarity` as the wide levels. The former zero at the most exact level meant that a signature of one form gave the first record of its bucket regardless of its words, that is, a question about one object received a learned translation about another; the choice between two thresholds by the kind of signature fell away together with this (the transfer "a constant threshold of the source", address P62). The second argument of the cascade gives the caller the right to reject an already selected candidate, and a level emptied because of this falls through to the next one instead of ending the search with a refusal (the transfer "a check of the fitness of the target between levels", address P64); the filter works AFTER the trimming of the level, therefore a fit record standing at the same level behind five unfit ones is still unreachable. All this lowers the risk of a foreign trained sentence but does not turn retrieval into a proven semantic generalization.

### `TranslationKnnStore` is exported and imported in a checkpoint

`27.TranslationDomain/TranslationUnitContracts.cs:316-343`

```csharp
    public int Count => _store.Values.Sum(b => b.Count);

    // ExportCheckpoint builds a TranslationKnnStoreCheckpoint from all current in-memory pairs.
    // Entries are sorted deterministically: signature ascending, then source ascending.
    // The export does not write to disk — the caller is responsible for persistence.
    internal TranslationKnnStoreCheckpoint ExportCheckpoint()
    {
        // Flatten all buckets into a sorted list of (signature, source, target) triples.
        var entries = _store
            .OrderBy(kv => kv.Key, StringComparer.Ordinal)
            .SelectMany(kv => kv.Value
                .Select(pair => new TranslationKnnStoreEntryCheckpoint(kv.Key, pair.Source, pair.Target)))
            .ToList();
        // Wrap in the checkpoint record and return.
        return new TranslationKnnStoreCheckpoint(entries);
    }

    // ImportCheckpoint clears all current pairs and rebuilds the store from checkpoint entries.
    // After import the store is identical to the state it was in when ExportCheckpoint was called.
    internal void ImportCheckpoint(TranslationKnnStoreCheckpoint checkpoint)
    {
        // Remove all previously learned pairs before restoring from checkpoint.
        _store.Clear();
        // Restore each entry by calling the same AddPair method used during training.
        foreach (var entry in checkpoint.Entries)
            AddPair(entry.Signature, entry.Source, entry.Target);
    }
}
```

Why it matters: the KNN store is part of the full checkpoint lifecycle. But checkpointed memory store still needs fresh-load and held-out/product evidence before product claims.

### The manifest contract checks safe refs

`27.TranslationDomain/TranslationModelManifestContract.cs:28-60`

```csharp
    public static TranslationModelManifest Create(
        double accuracyAtExport,
        string sourceBaseCommit,
        DateTimeOffset createdAtUtc)
        => new(
            ModelId: ModelId,
            Domain: Domain,
            Version: Version,
            CheckpointFilename: CheckpointFilename,
            RunnerReportRef: RunnerReportRef,
            RunnerReportFilename: RunnerReportRef,
            TrainingDataRef: TrainingDataRef,
            AccuracyAtExport: accuracyAtExport,
            LoaderType: LoaderType,
            SourceBaseCommit: sourceBaseCommit,
            SchemaVersion: SchemaVersion,
            CreatedAtUtc: createdAtUtc);

    public static bool IsValidSharedAssetManifest(TranslationModelManifest manifest)
        => string.Equals(manifest.ModelId, ModelId, StringComparison.Ordinal) &&
           string.Equals(manifest.Domain, Domain, StringComparison.Ordinal) &&
           string.Equals(manifest.Version, Version, StringComparison.Ordinal) &&
           string.Equals(manifest.CheckpointFilename, CheckpointFilename, StringComparison.Ordinal) &&
           string.Equals(manifest.RunnerReportRef, RunnerReportRef, StringComparison.Ordinal) &&
           string.Equals(manifest.RunnerReportFilename, RunnerReportRef, StringComparison.Ordinal) &&
           string.Equals(manifest.TrainingDataRef, TrainingDataRef, StringComparison.Ordinal) &&
           manifest.AccuracyAtExport > 0.0 &&
           string.Equals(manifest.LoaderType, LoaderType, StringComparison.Ordinal) &&
           manifest.SchemaVersion == SchemaVersion &&
           IsSafeRelativeRef(manifest.CheckpointFilename) &&
           IsSafeRelativeRef(manifest.RunnerReportRef) &&
           IsSafeRelativeRef(manifest.RunnerReportFilename) &&
           IsSafeRelativeRef(manifest.TrainingDataRef);
```

Why it matters: the manifest checks the form of the asset refs but does not replace checkpoint/load/runtime evidence.

### The batch runner catches contamination

`27.TranslationDomain/TranslationBatch029Runner.cs:333-360`

```csharp
    private static string? BuildTrainHeldOutOverlapError(
        IReadOnlyList<TranslationTrainReadyPair> trainPairs,
        IReadOnlyList<TranslationTrainReadyPair> heldOutPairs)
    {
        var trainByInput = trainPairs
            .Where(IsUsableRuEnPair)
            .Select(row => (Key: NormalizeForOverlap(row.ASide), row.Id))
            .Where(row => !string.IsNullOrWhiteSpace(row.Key))
            .GroupBy(row => row.Key, StringComparer.Ordinal)
            .ToDictionary(
                group => group.Key,
                group => string.Join(",", group.Select(row => row.Id).Distinct(StringComparer.Ordinal).Take(3)),
                StringComparer.Ordinal);

        var overlaps = heldOutPairs
            .Where(IsUsableRuEnPair)
            .Select(row => (
                row.Id,
                TrainIds: trainByInput.GetValueOrDefault(NormalizeForOverlap(row.ASide))))
            .Where(row => !string.IsNullOrWhiteSpace(row.TrainIds))
            .ToArray();

        if (overlaps.Length == 0)
            return null;

        var examples = string.Join("; ",
            overlaps.Take(5).Select(row => $"{row.Id} duplicates train row(s) {row.TrainIds}"));
        return $"Train/held-out contamination detected: {overlaps.Length} held-out input(s) are also present in training. {examples}. Use a non-overlapping 100+100 split before claiming TranslationDomain accuracy.";
```

Why it matters: source explicitly blocks false held-out accuracy claims on overlapping splits.

## 5. Hierarchy and status

| Level | Status in D27 |
|---|---|
| `ILearningMachine<TranslationDomain>` | Present: `TranslationMachine` - Level 5 machine boundary |
| `ILogicalFlow<TranslationRoutingRequest>` | Present: `TranslationRoutingFlow` - runtime routing boundary |
| Internal trainable units | Present: `SemanticTokenizerUnit`, `ExecutorUnit`, `QualityVerifierUnit` inside the machine; `TranslationKnnStore` - a common trained memory bridge for executors |
| Deterministic/helpers | Present: batch builders, manifest contracts, cache, corpus sourcing, runner guards |

Training lives at the boundary of `TranslationMachine` and its structured unit trainers. `TranslationRoutingFlow`, adapters, contracts and runner utilities are not independent proofs of a trained product.

## 6. QA / the test map

The tests were read and mapped but not launched in D5A.

| Test | What it confirms | What it does not confirm |
|---|---|---|
| `Tests/TranslationDomainTests.cs` | routing bootstrap/unsupported direction, structured training changes output, batch builder behavior, KNN guard, checkpoint round trip, continue-training, cache behavior, contamination rejection, held-out runner branches | Does not prove a new external product run on all directions |
| `Tests/TranslationModelAssetTests.cs` | safe manifest refs, checkpoint preserving trained state without private paths, training-data manifest contract | Does not prove actual product accuracy |
| Runner source paths | `TranslationProductHeldOutRunner`, `TranslationBatch029Runner`, `TatoebaPilotLoopRunner` have source-backed runtime paths | These runners were not launched in D5A |

## 7. Anti-false-done

- JSON/report/manifest/checkpoint path are not product readiness.
- `ExportAsync`/`ImportAsync` are metadata-only, not full trained unit restore.
- A checkpoint requires `LoadCheckpointAsync`/use evidence for fresh-load claims.
- Exact memory, a phrase map or a KNN hit must not be passed off as generalization without held-out/product runner evidence.
- `TranslationKnnStore` hit/exact memory is a trained state but not held-out generalization proof by itself.
- A bootstrap adapter output is not a trained translation.
- Held-out accuracy must not be claimed under train/held-out contamination.
- The corpus manifest and sha256 prove the form of data and not training.

## 8. Current status

| Area | Status |
|---|---|
| DTO/contracts | Implemented |
| `TranslationMachine` | Implemented `ILearningMachine<TranslationDomain>` with structured training/evaluate/checkpoint load/save |
| Metadata export/import | Implemented but metadata-only |
| Routing/inference | Implemented `TranslationRoutingFlow` and adapters with a fallback |
| Asset lifecycle | Source-backed checkpoint save/load, `TranslationKnnStore`, `TranslationCheckpointCache` and manifest contracts are present; product readiness requires up-to-date runner/load/use evidence |
| DPO training-pair store | Optional repository-owned route writes/reuses sealed common `DpoPair` rows under `training-data/dpo`; held-out still comes from explicit seed source |
| DPO model checkpoints | Optional repository-owned route loads latest compatible sealed policy checkpoint and publishes next sealed step under `training-artifacts/models` |
| Documentation | D5A plus repository-owned Translation DPO training-pair/model-checkpoint boundaries documented |

## 9. The DPO seeded-LoRA order for translation

The current Translation DPO runner no longer accepts only policy/reference for the first launch. It needs three models: policy, reference and fresh-load. The reason is simple: a continuation later loads the policy checkpoint exactly into the fresh-load model, therefore fresh-load must have the same server-approved LoRA form even before `LoadCheckpoint`.

Initial run:

1. The coordinator receives one model set and one reproducibility context from ModelServer.
2. The coordinator takes the canonical LoRA topology from DesignConversion through a neutral bridge and adds it to the common DPO context.
3. The runner atomically applies the seeded LoRA topology to policy, reference and fresh-load.
4. The runner creates `DpoTrainer` only after this preparation.
5. If the repository-owned model route is enabled, the runner computes a canonical next-step root inside `training-artifacts/models/.../checkpoints` before `DpoTrainer` is created.
6. `DpoTrainer` writes the policy checkpoint and metrics into this root, and the report writes the seeded topology evidence and the SHA-256 of the actual trainer policy checkpoint.

Continuation run:

1. The source report has to contain reproducibility evidence, seeded topology evidence and the SHA-256 of the original policy checkpoint.
2. The runner first checks that fresh-load already has seeded LoRA slots for the fresh-load role.
3. The runner separately checks the reference provenance.
4. Only after these checks does fresh-load call `LoadCheckpoint`.

If fresh-load is unprepared, if the role domains are mixed up, or if the source report is old and contains no topology/checkpoint evidence, the continuation fails before the second training lease and before new checkpoint files.

## 10. An early refusal of an unreadable batch: the lesson of the first row no longer stays in memory

The ground is the assignment "the refusal of a batch" of section 3 of the plan
`docs/plans/replanning-possible-diffs/fixes-based-on-experiments/109-p53-p55-transfer-plan-2026-10-30.md`
(the experiment of the refusal of a batch, the sub-case with an unreadable text of the right answer).

### What was wrong

`TranslationMachine.TrainStructuredBatchAsync` went over the rows of a batch in a row and
recorded the lesson of every row into the memory of the units at once. There were no checks of the readability of the
JSON (JavaScript Object Notation, a text format for recording data) texts at all.
Therefore an unreadable text of the second row interrupted the work by the parser already AFTER
the lesson of the first row was recorded: the batch was considered not applied, while the
memory of the translator remembered half of it.

The measured trace on the code before the edit (the candidate arm of the acceptance, a batch of the lawful
row `open file -> открой файл` and the unreadable row `R53-invalid` with the same
input): associative memory pairs 3 -> 6, records of the exact source match
1 -> 2, identifications of training rows 1 -> 2, the fingerprint of the accepted trained
content changed. A panel of three independent requests gave 2 right answers
of 3 instead of 1: `open file` was answered by a learned translation although the batch was
rejected. The version and the history of training did not change at that: the parser interrupted
the work before them.

### What it became

Before the first update of the memory of the units a pure pass of the syntax
check is performed. It goes only over the potentially trainable rows (not deferred
and with a known recipient of training in the map of trainers) and reads the input text and
the text of the right answer by a document parser, without building an object. The pass
ends in full before the first training on a row.

An unreadable text gives a controlled refusal of the batch: a result envelope with the code
`BATCH_ROW_UNREADABLE` and the real identifier of the row in the message. Not a single
record of the state, the version, the history of training or the identifications of training rows
happens at that. The public meaning of a successful training did not change.

The existing skips are kept and did not become a new error: a deferred row and a
row with an unknown recipient of training are still simply skipped, and the
text `null` is syntactically correct and stays the former silent skip of the trainer.

The measured result after the edit on the same batch: the fingerprint of the state matched,
all memory counters are unchanged, the panel gives 1 right answer of 3. A correct
batch on the same state then really teaches opening and closing: 3
right of 3 with the tuning lesson retained; a new object of the translator reads the
standard checkpoint from disk and gives the same 3 of 3 without training.

The price of the pass on a correct batch after the same setup: the allocations by the thread are
164,160 -> 164,520 bytes, that is, +360 bytes (+0.22%). The refusal phase is measured
as a separate stage: 11.53 ms by the wall clock, 14,128 bytes, 0 lessons. The wall-clock
time and the processor time are not resolved by one short pair: the spread
is given by the order of the stages and the first compilation, while the processor time is shorter
than the resolution of the process clock. This is an unestablished speed axis and not a proven
regression and not a proven gain.

### What this edit does NOT close

- It does not promise the atomicity of a batch for any runtime error, for a
  cancellation or for a refusal of the publication. Only the case of an unreadable text is closed.
- A text that is syntactically correct but does not correspond to the type or the meaning
  of the data structure stays an unclosed boundary.
- A repeated delivery of one and the same training row is not considered here:
  the comparison by the list of identifications of training rows is still performed AFTER the
  trainer is called, and this edit adds no deduplication.
- A common mechanism of error envelopes and a transactional framework are not part of this edit.
- The ground of the admission here is a logical correction of the preservation of the state and not a
  numeric gain: the ordinary numeric threshold of a transfer is not declared passed.
- The chosen pass of the syntax check is a proposed mechanism and not an arm measured
  in the experiment: the experiment measured a more expensive intermediate copy of the whole
  state (+11.19% of allocations). The proposed mechanism is measured separately, here.

### Where the checks and the readings are

- The checks: `Tests/ExperimentFixes/TranslationBatchJsonLearningTests.cs`
  (the base arm, the candidate arm and a sensitivity probe of the comparison of states).
- The launcher and the journals of the four runs with separate return codes:
  `experiments-v2/_runners/FIX-P53-BATCH-JSON-attempt-0001/`.
- The readings of the arms before and after the edit: the subdirectories `receipts/01-before-fix` and
  `receipts/03-after-fix` of the same directory of the attempt.

## 11. The sign of an English utterance: a contracted negation no longer receives the opposite translation

The ground is the experiment on the sign of the source (the assignment "a narrow veto of the sign of an English
utterance" of section 5 of the plan of transferring three works
`docs/plans/replanning-possible-diffs/fixes-based-on-experiments/109-p53-p55-transfer-plan-2026-10-30.md`).

### What was wrong

The translator takes the translation of the most similar learned record, and the similarity is computed
by the set of significant words. The contraction `can't` falls apart when split into words into
`can` and a one-character remainder that is thrown away as insignificant. Therefore the
request `I can't open the door` had the same set of significant words as the
learned record `I can open the door`, and to the question "I can NOT open the door"
the translator confidently gave `Я могу открыть дверь` ("I can open the door"): the opposite meaning,
passed off as right. The former narrow rule of copular sentences does not recognize this
case: it describes only sentences of the kind "an object is a feature".

### What it became

Before a record is admitted into memory, the sign of the English utterance
of the request and of the record is compared. The sign is computed by the words of the source side: a typographic
apostrophe is brought to the ordinary one, contractions are expanded into the full form (15
base forms, each in two spellings, with an apostrophe and without it, 30
keys of the contraction dictionary in total), then the words of an always-negation
(`never`, `nothing`, `nobody`, `nowhere`, `none`) and the words of a simple negation are counted separately
(`not`, `cannot`, `no`).

- zero signs: an assertion;
- exactly one sign determines the kind of negation, and an always-negation and
  a simple negation are considered DIFFERENT signs;
- two or more signs: an ambiguity.

A different sign of the request and of the record means a contradiction: the record is not admitted.
An ambiguity (a double negation) gives NO right of veto: the decision is left to the
former rule. Without this branch a double negation would begin to block
lawful candidates.

### The English area and the former fallback

- The sign is computed ONLY by the source English side. It must not be applied to the Russian target
  text: the Russian words «не» ("not") and «никогда» ("never") are absent in the lists,
  therefore any Russian translation would be classified as an assertion and would give a
  false conclusion. The law receives two texts of the source language as its input, the request and
  the source of the memory record; the saved translation is never classified.
- It is switched on only for the direction from English to Russian, in the choice of the
  memory candidate by the answer assembler (`ExecutorUnit.TrySelectKnnCandidate` in
  `27.TranslationDomain/TranslationTrainedUnits.cs`). The other directions and
  all common callers of the pair stores keep the former default admission.
- The former law did not change in behaviour. The call with two arguments
  (`TranslationMemorySourceLaw.Compare(запрос, запись)`, that is, the request and the record) stayed exactly the same and
  stays the default for all present callers. The new sign lives in an overload
  with a closing optional flag `enableEnglishPolarityField`, switched off
  by default; the same flag is added as a closing optional
  argument to the cascade of looking for similar pairs
  (`TranslationKnnStore.FindNearestCascade`).
- The similarity threshold, the order of candidates, the list of uninformative words and the splitting of an
  apostrophe in the splitter did not change in this edit.

### Versions

- `en-simple-copular-polarity-v1` is the former narrow rule of copular
  sentences. It stays distinguishable and goes on working as the default.
- `en-source-polarity-field-v2` is the sign of the English utterance of the source.
  The version describes the mechanism and not a promise of the right meaning of every
  English text.

### What this edit does NOT close

- There is no general theory of negation here. Exactly the case of a different sign of the
  utterance in the request and in the memory record is closed, in the direction from English to
  Russian.
- The presence of a contraction in the dictionary is not equal to its check on a corpus: four phrases
  are checked (`I can open the door`, `I can't open the door`,
  `I never open the door`, `I cannot open the door`), while the contraction dictionary is
  wider.
- The scope of a negation (for example `not only ... but also`), other languages, the
  other variants of contractions and the very address of searching by a set of words stay outside the
  proof.
- A double negation is deliberately NOT decided: it is left to the former rule and is
  not turned into an invented positive or negative meaning.
- The ground of the admission here is a logical correction of restoring right
  answers and not a numeric gain: the ordinary numeric threshold of a transfer is not
  declared passed.
- The independent control of the quality meter
  (`TatoebaProductMetric_DoesNotAcceptExtraNegationJunkAtSimilarityOne`)
  stayed in place and is not replaced by the new source veto.

### Where the checks and the readings are

- The checks: `Tests/ExperimentFixes/TranslationSourcePolarityLearningTests.cs`
  (the base arm with positive controls, the candidate arm with four rows of the
  panel, a fresh load and three sensitivity probes, and twenty pure
  checks of the admission).
- The launcher and the journals of the four runs with separate return codes:
  `experiments-v2/_runners/FIX-P55-SOURCE-POLARITY-attempt-0001/`.
- The readings of the arms before and after the edit: the subdirectories `receipts/01-before-fix` and
  `receipts/03-after-fix` of the same directory of the attempt.

## The address of the exact memory of a translation: the pair "topic and source"

The assignment FIX-P51-TOPIC of section 3 of the plan
`docs/plans/replanning-possible-diffs/fixes-based-on-experiments/105-late-learning-transfer-plan-2026-10-30.md`;
the ground is the experiment on the topic of a word (`P51-PRIMARY-01`, the sub-case `P51.1`).

### What was not right

The exact memory of the executor stores "this source text is translated like this".
The address of a cell was ONLY the source text. Therefore the lesson "`bank` in the topic of
finance is «банк»" and the lesson "`bank` in the topic of a river is «берег»" (a shore) got into one cell:
the second lesson overwrote the first. A request in the topic of finance answered «берег», that is,
passed the opposite known meaning off as right. The topic took no part in reading
at all, although it came in the request and was even passed as a parameter into the
reading method.

### What it became

The address of a cell became the PAIR "topic and source", the typed key
`TranslationExactSourceKey` in the file `27.TranslationDomain/TranslationExactSourceKey.cs`.
The half of the address with the source is normalized by the existing product
normalizer `ExecutorUnit.NormalizeMapKey`; the half with the topic, by trimming
spaces and converting to lower case by the invariant culture, and
an empty topic means `general`. One common builder `Create` is called both
when a lesson is recorded and when a request is read, therefore a lesson cannot lie at an address
that the reader will not reproduce.

The deliberate boundaries of this address:

- user parts are NOT glued through a separator: an unchecked
  separator inside the source text or the name of the topic would give matching
  addresses for different pairs;
- there is no trainable recognizer of the topic here: the topic already comes in the request;
- there are no dictionaries of reference translations in the file of the address.

### The rules of reading old saved states

The form of the saved state of the executor received two closing fields:
`exact_source_key_version` (1 by default for old content) and a
nullable `topic_source_map` of the records
`ExecutorTopicSourceMapEntryCheckpoint(TopicDomain, Source, Target)`. The top
version of the container did not change: the new semantics has its own checkable nested
version.

The exporter of the state writes version 2, an EMPTY old source map and a
sorted topic map. This is one authoritative set and not two
competing memories.

The load checks the exact memory in `TranslationMachine.ValidateCheckpointStructure`
BEFORE any changes of the accepted model:

| What is in the file | Outcome | Refusal code |
|---|---|---|
| The version is neither 1 nor 2 | refusal | `CHECKPOINT_EXACT_SOURCE_SCHEMA_UNSUPPORTED` |
| Version 1, the old map is non-empty | refusal | `CHECKPOINT_EXACT_SOURCE_CONTEXT_REQUIRED` |
| Version 1, but there are topic records | refusal | `CHECKPOINT_EXACT_SOURCE_STATE_INVALID` |
| Version 2, the old map is non-empty | refusal | `CHECKPOINT_EXACT_SOURCE_STATE_INVALID` |
| Version 2, there is no topic map at all | refusal | `CHECKPOINT_EXACT_SOURCE_STATE_INVALID` |
| Version 2, the topic or the source is empty or not in the canonical form | refusal | `CHECKPOINT_EXACT_SOURCE_STATE_INVALID` |
| Version 2, the translation is empty | refusal | `CHECKPOINT_EXACT_SOURCE_STATE_INVALID` |
| Version 2, two records for one address | refusal | `CHECKPOINT_EXACT_SOURCE_KEY_DUPLICATE` |
| Version 1, the old map is empty | accepted as an empty topic memory, zero training | — |
| Version 2, records with canonical unique addresses | accepted | — |

The refusal of version 1 with a non-empty source map is an intentional tightening of
compatibility and not an oversight: a lost topic cannot be restored from the pair
"bank → берег". Ascribing the topic `general`, guessing it by the translation or covertly
retraining is FORBIDDEN: any of these actions would call an invented topic a
checked training fact. Transferring the content of an old snapshot by
additional initial data is a separate assignment and not a part of this work.

Only the ADDRESS is normalized. The text of the translation is saved verbatim, including the
case. An empty topic collection is permitted for an untrained executor,
but the absence of the collection itself at version 2 is a refusal: this is not the same.

### What this transfer does NOT prove

- It does NOT introduce a general ban on translating an unfamiliar topic. The pair "topic and source"
  removes only the conflict of the exact memory; on a source of several words the turns of speech,
  the words and the nearest neighbours can still give an answer, because they are not
  separated by topic.
- Reading an already known translation is a preservation and a reuse of
  memory and not a generalization to unseen sentences and not a recognition of the topic from
  free text.
- The ground of the admission is a considerable improvement of the correctness of known answers
  plus a correction of an evident logical error of saving and not a proven
  resource gain: this work has no comparable measurement of costs.

### Where the checks and the journals are

- The checks: `Tests/ExperimentFixes/TranslationExactTopicMemoryTests.cs`
  (training/retention/fresh load, a control of a change of topics, four cheap
  version checks without training, a refusal of an old saved state without erasing the accepted
  memory and a transfer of an old empty map).
- The launcher and the journals of the four runs with separate return codes:
  `experiments-v2/_runners/FIX-P51-TOPIC-attempt-0001/`.

> Note 16.11.2026 (executor): the check of the round trip of saving for a familiar learned
> phrase is strengthened. Before, `TranslationMachine_CheckpointRoundTrip_ExecutorExactSource` made sure
> only that there is no fallback mark `[RU_EN:BOOTSTRAP]` in the answer. Such a condition is also passed by a
> completely different text that came by another branch of the executor, therefore it did not distinguish a surviving
> cell of the exact memory from its corruption. Next to the former condition there now stands a character-by-character comparison
> of the actual answer of an ordinary call with the translation recorded at training. The comparison is verbatim and
> case-sensitive; this agrees with the rule above: only the address is normalized, while the text of the
> translation is saved verbatim, including the case. The sensitivity was checked by corrupting one line of the
> saving path: when the saved translation is replaced by the source, the new condition turns red by
> value, while the former one stays green. The journal: `artifacts/fbe/Q49-FAMILIAR-PHRASE-READBACK/
> attempt-0001/`. For UNFAMILIAR phrases a verbatim match with one translation is not required and is not
> introduced.

## Assembling a translation from learned phrases: the split is chosen as a whole and not word by word

Date: 01.11.2026. The source is experiment 54 and section `FIX-P54-PHRASE-COVERAGE` of the plan of
transfers 109. The lane of the build and of the platform tests was closed by the settings in the
session of the transfer, therefore the algorithm is proven by an executable oracle; the compilation
and a run of the platform tests were not performed and are not claimed.

### What was wrong

The assembler went over the words of the source from left to right and at every place took the
longest learned phrase that began there. This choice was no longer
revised, therefore a long phrase could take away a word that another
split would have translated too.

On three learned lessons `close user → закрой пользователя`,
`user session → сеанс пользователя` and `close → закрой` the exam
`close user session` lost the word `session`: the phrase `close user` took the first
two words, there was no learned phrase for the tail `session`, the coverage stayed
two words of three, the threshold 0.85 was not passed, and the phrase branch refused
to answer. After this refusal the associative memory gave the answer:
`закрой пользователя`. The acceptance gate of the direction
([`TranslationDirectionAdapters.cs:129–135`](../../27.TranslationDomain/TranslationDirectionAdapters.cs))
accepted this answer and showed a confidence of 0.99, because the quality
checker had no learned rule about this line and returned a full score.
In total: a confidently wrong translation instead of a refusal, without a sign of a lost word.

### What it became

A separate planner appeared
[`27.TranslationDomain/TranslationPhraseCompositionPlanner.cs`](../../27.TranslationDomain/TranslationPhraseCompositionPlanner.cs):
`TranslationPhraseCompositionPlanner.Plan` (line 79) considers the places between
the words of the source as points, every suitable learned phrase as a transition from
a point to a point, and one transition over one word that covers nothing. Of
all ways to pass from the first point to the last one is chosen: first by the
greatest coverage of the words of the source, at equality by a smaller number of phrases, at
full equality by a fixed written order of the learned addresses. The name of the
choice rule is `phrase-coverage-canonical-v1` (line 68).

The best path is built from the end backwards, and at every point only one
best path is stored. Therefore the records grow together with the number of words of the source and not with the number of
combinations of phrases: on a dense memory of eight words the planner builds 14
intermediate records where an enumeration of all ready variants would hold 676.
This is an answer to the price of the former prototype of this edit: a direct copying of the enumeration
cost +75.18% of allocated memory in the experiment, and the plan did not permit such a price.

The place of the call is
[`ExecutorUnit.TryComposeFromPhraseMappings`, line 875](../../27.TranslationDomain/TranslationTrainedUnits.cs).
The area of the permission is checked by `IsPhraseCoveragePlannerScope` (line 954), exactly
three conditions, and all are obligatory: the direction from English to Russian; not more than
eight normalized words of the source; not a single word of the source has an accepted
learned one-word translation.

Outside this area nothing changes: the former assembler stays in place (line
907 and further), the coverage threshold 0.85 and the condition of a repeated phrase 0.50 stand in the same place
(line 927), the checks of the target language, the priority of the exact memory and the one-word
fallback are not touched. The index shift of the one-word fallback from experiment 54.2 is not
repaired along the way: this is a separate work.

The measured result on the panel: the three training rows are answered by the exact memory, and they
stay right in both arms; the exam row goes from
wrong to right; not a single row went from right to
wrong; the panel 3 of 4 becomes 4 of 4. The edge of eight words stays in the
agreed refusal, although the coverage grew from two words to three: a growth of the coverage is
not considered a right translation. The edge of nine words goes beyond the limit of the area
and repeats the former answer verbatim.

### Note 11.11.2026: the choice of the cut and the admission rule were not consistent

An external audit of 11 November 2026 found that the choice described above and the
admission rule standing right after it answer different questions. The admission rule
(line 927 of the trained translation units) lets an answer through in two cases: the coverage is
not below 0.85 **or** there are not fewer than two phrases with a coverage of not below 0.50. The second
criterion of the choice, "at equality a smaller number of phrases", is directly opposite to the
second case of the admission: the choice reduces the number of phrases exactly when the admission
needs to have two of them. Therefore there is an input on which a fit cut exists, but
another one is presented, and nobody receives an answer.

Two confirmed inputs (the direction from English to Russian, zero word-by-word
correspondences, the length inside the area). On eight words `close user session window
panel list item now` with the learned phrases `close user`, `panel list` and
`user session window panel list item` the choice takes the long phrase: 6 covered words
of 8 is 0.75, the admission rejects; the discarded cut of two short phrases gives
exactly 0.50 and would pass. On six words `close user session window panel list` with the
phrases `close user`, `session window` and `user session window panel` the coverage of the
two cuts is equal (4 of 6), and the rule "fewer phrases" chooses the inadmissible
variant of one phrase. In both cases the product gave not a refusal but a translation of the
inadmissible long phrase from the associative memory, that is, the same illness that
is described in the section "What was wrong", only on another input.

What is added to the planner: the method `TranslationPhraseCompositionPlanner.PlanAdmissible`
holds one best path per point **and per every number of phrases**, therefore an
admissible alternative is not lost inside the search, and the admission rule is
applied to ready whole cuts. The best one among the admissible is returned by
the same order of preference; when there is no admissible cut, an
empty answer is returned, which the admission rule itself rejects by the condition "no phrases, no
parts", and the product goes into its existing reserve path.

What this method does not do: it does **not know** the numbers of the threshold. The rule comes into it
as a predicate argument, and its only owner stays in
`ExecutorUnit.TryComposeFromPhraseMappings`. The threshold 0.85 and the condition 0.50 are not
changed. The former method `Plan` is not changed by a single character: it answers for the answers
accepted earlier, and an equality check under the rule "everything is admissible" proves that
the new method narrowed the choice by the admission rule and did not change the order of preference itself.

**The wiring was put in place on 12 November 2026.** Inside the permitted area the product
calls `PlanAdmissible` and passes it the acting admission rule as a constraint of the
search. At that the admission rule received a single owner, the private
method `IsPhraseCompositionAdmissible` in the same trained translation units:
it is called both by the predicate of the search and by the check of the ready answer, therefore the numbers 0.85 and
0.50 live in one place and two places cannot diverge. The formula itself did not
change by a single character, and the numbers did not get into the planner. Both product cases
above are now answered right; the run after the wiring is 29 checks of 29
green, the four checks that the card requires to keep are 4 of 4.

**Two identifiers of the choice rule and not one.** `AlgorithmIdentity` =
`phrase-coverage-canonical-v1` stayed with the former search of one answer (the method
`Plan`), while the product path carries the new value `AdmissibleAlgorithmIdentity` =
`phrase-coverage-admissible-v2`. Before this there was one value for both paths, and
records of two different semantics were indistinguishable: the reader of a receipt could not say
which rule gave the record. The analysis is
`artifacts/fbe/AUDIT-A07-PHRASE-ADMISSION/attempt-0001/algorithm-identity-change.md`.

**The price in memory and the boundary of this claim.** The measured price of the wiring and the decision to
accept the growth are in `artifacts/fbe/AUDIT-A07-PHRASE-ADMISSION/attempt-0001/allocation-risk-before-wiring.md`.
An important limitation is recorded there too: the conclusion about the share of the expense rests on an
incomparable denominator (it includes the harness of the check, while the numerator is a call
outside the product area), therefore this is an estimate and not a proven non-exceeding of
the threshold; the acting protection stays the absolute limits of 10,400 and 14,300 bytes,
measured on the new path itself.

### What this edit does NOT close

- The greatest coverage of words does not mean an understanding of the role of words: two splits with an
  equal coverage are equally good for this choice, and the written order is
  only a way to always give one answer and not an argument about meaning.
- The quality of translation on live data, the time and the memory of the product are not measured here.
- Directions other than English to Russian, lines longer than eight words and lines with
  learned one-word translations go by the former path: for them nothing is
  proven and nothing is changed.
- The name of the choice rule is stored as a constant of the code; no separate field is added for it in the saved
  state, therefore old and new saved states are read in the
  same way.

### Where the checks and the readings are

- The permanent checks:
  `Tests/ExperimentFixes/TranslationPhraseCoverageLearningTests.cs`: a panel
  after training, three training rows, both edges, pure checks of the algorithm
  (an empty memory, a dense memory, the reverse order of records), the area of the permission
  and two probes of the sensitivity to a change of a learned value.
- The proof of the algorithm:
  `Tests/ExperimentFixes/oracle-phrase-coverage-planner-109-p54.py` and its output
  `...-output.txt`: a verbatim transfer of the product training and of the whole
  product path, with an indication of which branch answered for each row.
- The kept published checks that must stand in place:
  `ExecutorUnit_EnRuPhraseFirstComposition_DoesNotEmitFunctionWordJunk`,
  `ExecutorUnit_EnRuPhraseFirstComposition_ReplacesRepeatedPhraseBeforeUnigrams`,
  `ExecutorUnit_EnRuPhraseMapping_WinsOverOrdinaryKnn`,
  `TranslationMachine_CheckpointRoundTrip_ExecutorPhraseMap`.

> **Note 16.11.2026 (executor): the boundary checks of the area now check the decision of the product about the
> branch and not the text shown to a person.** Before, at the edge of eight words the check required the
> final answer to CONTAIN the mark of a fallback translation and did NOT permit the right Russian word
> «сеанс» ("session") in the answer; at the edge of nine words the same mark was required. This was an adjustment of the expectation to a defect
> of the product: a refusal of the phrase assembly and a fallback text for a person are different events, between them stand four more
> recipients and the gates of the adapter, therefore the former expectations would turn red exactly when
> another recipient learned to translate this sentence right.
>
> What is checked instead of them. The product itself reports which memory branch answered: the routing flow
> puts its address into the reading `adapter_id` (`TranslationRoutingFlow.cs`), the result of the orchestrator
> carries the readings of the flow, and the same reading is already read by the product assembler of reports
> (`TranslationBatch029Runner.cs`). The boundary checks read this address and require that the author of the
> answer is NOT the phrase assembly (`executor-en_ru-phrase-map`); a correct result of any other
> recipient on these inputs is now permitted. The cause and the boundary are fixed next to it, both numbers are taken from the
> product code: on eight words the best possible split of the planner itself covers three
> words of eight by two phrases (neither 0.85 of coverage nor 0.50 with two phrases), on nine words the number of
> words is greater than the declared limit of the area `MaxPlannedSourceTokens`. A new production contract
> was not added for this.
>
> Observed by a targeted run of the affected class on 16.11.2026 on the built final source
> (the release mode, 20 discovered, 20 executed, 20 passed, 0 failures): at both edges
> `bootstrap-en_ru` answered, that is, the phrase branch refused, as the contract requires. The positive
> end-to-end check of assembling «закрой сеанс пользователя» from three lessons is left without changes, not
> a single check is deleted and not a single `Skip` is added. The boundary of this edit: it catches a wrong
> choice of the branch but does not measure the quality of translation and does not prove the behaviour on other inputs. The evidence is
> `artifacts/fbe/R23-PHRASE-COVERAGE-NO-FALLBACK-DEMAND/attempt-0001/`.

## The mark of the lesson rule is taken from the checked side and not from "how it is wrong"

Date: 01.11.2026. The assignment `FIX-P52-TAGS` of section 4 of the plan
`docs/plans/replanning-possible-diffs/fixes-based-on-experiments/105-late-learning-transfer-plan-2026-10-30.md`;
the ground is the experiment on marks (`P52-PRIMARY-01`, the sub-case `P52.1`).

### As a heading and not a footnote: what exactly improves and what does NOT improve

What improves is the **preservation of the lesson**: the address under which the lesson lies in the trained
memory, and the mark of the rule in this address. The answer to the user does NOT improve.

The corrected address is reachable by an ordinary request: `SemanticTokenizerUnit.Tokenize`
is called at every translation request through `TrainedTranslationAdapter`, and on an
exact match of the source text it returns exactly the saved signature with the
mark (`27.TranslationDomain/TranslationTrainedUnits.cs:94`). But the text of the
translation does not change because of this: on learned lines the exact memory of the translation answers
first with a confidence of 0.93 (`TranslationTrainedUnits.cs:272-277`),
even before any level that reads the signature. Therefore this work has no measured improvement
of translation, and it is not claimed. There is no separate product entrance in the live tree
that would show the mark to the user: the method
`InspectTokenization` from the plan does not exist in the code yet.

### The measured evidence of the experiment, as it is

Right added marks: zero of two against two of two. Texts and
tenses of the answers: four of four against four of four, all through the exact
memory of the source, that is, a zero difference. And separately: after training the
product parser reports the **opposite** tense; this is the very subject of the
repair on the side of saving.

### What was wrong

The mark of the rule with which the RIGHT lesson of a pair is saved was assembled from the
side "how it is wrong" of the same pair:
`27.TranslationDomain/TranslationStructuredBatchBuilder.cs:98`, the line
`signature = AppendRuleTags(signature, BuildRuleTags(pair.Rejected));`, where
`BuildRuleTags(string rejected)` looked for `[RULE: …]` in the text of the rejected
variant. For a pair about tense this is exactly the opposite of the truth: for the line
`Он проверил файл` ("he checked the file", the past tense) the rejected variant claims
`[RULE: TENSE_PRESENT]`, and the right lesson was saved with a mark of the present
tense; for the line `Он проверяет файл` ("he checks the file", the present tense) the other way round. There were
zero right marks of two.

### What it became

Three layers are now distinguishable and named separately.

1. **The raw parse.** `TranslationSemanticTokenizer.BuildRuleTags` still
   adds `RU:TENSE:PAST` to every word that is recognized as a verb
   (`27.TranslationDomain/TranslationSemanticTokenizer.cs:169`). This is its
   own guess, and it is NOT corrected: for a sentence in the present tense
   it reports the past. This inaccuracy stays a visible limited boundary.
2. **Checked training marks.** A pair received a closing optional
   field `verified_rule_tags` (`TranslationStructuredBatchBuilder.cs:22-27`). It
   comes next to the identifier and the fields of checking the row and is the
   only source of the marks of the lesson rule. The new service type
   `27.TranslationDomain/TranslationVerifiedRuleTags.cs` only brings the format of
   explicit marks to one form and rejects impossible ones: the three spellings
   `TENSE_PAST`, `TENSE:PAST`, `TENSE=PAST` give one canonical form
   `TENSE=PAST`, identical values are folded, a mark of another family
   (for example `CASE=DATIVE`) passes the former normalization without changes.
   What is rejected: an empty mark (`VERIFIED_RULE_TAG_EMPTY`), an unknown value of the
   tense such as `TENSE_FUTURE` and the bare name of the family `TENSE`
   (`VERIFIED_RULE_TAG_UNSUPPORTED_TENSE`), a simultaneous past and present
   (`VERIFIED_RULE_TAG_TENSE_CONFLICT`). The refusal happens BEFORE at least one
   lesson of the batch is recorded.
3. **The learned edit.** A lesson with the right mark is put into memory by the same
   unit of the parser that the product machine uses:
   `TrainOnExample` saves the right output under the normalized source
   text (`TranslationTrainedUnits.cs:140`), and `Tokenize` returns it on an
   exact match (line 94). No own form of the saved state was needed
   for this: the signature already lies whole in
   `SemanticTokenizerSignatureCorrectionCheckpoint`
   (`TranslationCheckpointContracts.cs:75-76`), therefore the right mark
   survives saving and loading by the already existing path.

> A historical record (before 9 November 2026). The phrase "no own form of the saved
> state was needed for this" is right only about the mark of the rule itself
> inside the signature. The consistency of the set of marks, the three keys and the snapshot
> of the state required closing fields of the record; see the section "The consistency of the
> marks after a late correction (9 November 2026)" below.

The path "from the rejected side" is deleted and not left switched off: the private
`BuildRuleTags(string rejected)` and its regular expression `RuleTagRegex`
are removed from the file. The other reading of the rejected side is not touched: the kind of error
(`[WRONG: …]`), the correspondences of the turns of speech (`[PHRASE: …]`) and the correspondences of
agreement (`[AGREEMENT: …]`) are read as before.

### Old saved states and old rows

There is no new version of the format here and it is not needed. The field of the pair is closing and
optional, therefore a row recorded before it appeared is read as
before and simply carries no checked mark: such a lesson receives no
mark of the rule at all. The absence of the field is an honest absence and not a permission
to read the rejected variant again. The form of the saved state did not change,
therefore old and new checkpoints are read in the same way.

> A historical record (before 9 November 2026). The last phrase describes only this
> edit. The transfer of consistency of 9 November 2026 added to the record of the correction of the
> parser the closing fields of the set of marks and of the number of the record form; the rules
> of reading the former saved states are described in the section "The consistency of the marks after a
> late correction (9 November 2026)".

### What this edit does NOT close

- ~~The consistency of the mark with the parser's own guess.~~ **Closed on
  9 November 2026**, see the section "The consistency of the marks after a late
  correction (9 November 2026)". The historical wording of the point: for a line in the
  present tense the saved signature carried both the right
  `RULE:TENSE=PRESENT` and the wrong raw `RU:TENSE:PAST` at the same time.
- A product reading of the mark by the user: a narrow entrance of reading
  (`InspectTokenization`) and an immutable answer object for it are not
  added here.
- There is no general morphological recognizer of tense and none is promised: for an unseen
  line the right tense is not guaranteed.
- Punctuation variants. The key of the exact edit of the parser normalizes only
  spaces (`TranslationTrainedUnits.cs:142-148`), while the key of the exact memory of the translation
  also removes punctuation marks (`ExecutorUnit.NormalizeMapKey`). Therefore
  `Он проверил файл.` receives the right translation from memory, but only the verbatim training text
  returns the checked mark. The correctness of the annotation of
  punctuation variants is not promised by this work.
- The ground of the admission is an evident logical error of saving a lesson and not a numeric
  threshold: there is no measured improvement of translation, the numeric threshold of a transfer is not
  declared passed.

### Where the checks and the readings are

- The permanent checks:
  `Tests/ExperimentFixes/TranslationVerifiedRuleTagTests.cs`: both training
  rows separately and together, the absence of the field, the stability against a change of the
  rejected text, four refusals, the folding of spellings, a mark of another
  family, reading the mark from the trained unit after training and a separate
  check that the guess of the raw parser stayed uncorrected.
- An existing check of the project is redirected:
  `TranslationStructuredBatchBuilder_AppendsRejectedRuleTagsToUnitSignatures`
  renamed to `..._AppendsVerifiedRuleTagsToUnitSignatures`, it received explicit
  marks `[TENSE=PAST, CASE=DATIVE]` and a rejected side with the opposite
  tense; the former expectations `RULE:TENSE=PAST` and `RULE:CASE=DATIVE` are kept.
- The proof of the algorithm:
  `Tests/ExperimentFixes/oracle-verified-rule-tags-105-p52.py` and its output
  `...-output.txt`: a verbatim transfer of the product training and of the product path
  with a printout of the answering branch for every row of the panel and a direct phrase about transitions
  from "right" to "wrong". The lane of the build and of the platform tests is closed in this session
  by the settings, therefore the compilation and a run of the platform tests were not
  performed and are not claimed.

## The consistency of the marks after a late correction (9 November 2026)

### What was wrong

When a late lesson corrected the parse of an exact text, the returned record
changed the sentence pattern and the signature, while the training marks stayed from the
former, wrong form. The corrected answer carried the marks of its past, and
further the search addresses were assembled and the snapshot of the state was written by them:

- the **normalized marks** stayed the marks of the raw parse: for the line
  `Он проверяет файл` there stood `RU:TENSE:PAST`;
- the **full key** carried at once the false `RU:TENSE:PAST` and the checked
  `RULE:TENSE=PRESENT`, that is, contradicted itself;
- the **prefix and structure keys** were assembled by ANOTHER formula, without
  marks at all (`BuildPrefixSignature`/`BuildStructureSignature` in
  `TranslationTrainedUnits.cs`), although the raw parse puts the marks into both of these
  keys. Therefore the address that reading presents did not match the address under
  which training put the translation: for the line `Он проверил файл` reading
  presented the prefix key `SOV`, while the record of the memory of the nearest neighbours
  used `SOV|RU:SUBJECT:MASC|RU:TENSE:PAST|RU:VERB_GENDER:MASC`;
- the **snapshot of the state** did not store the set of marks and the number of the record form at all,
  therefore a fresh load could restore neither the right marks nor the
  agreement of the keys.

### What it became

1. **One calculator of the keys.** `TranslationSemanticTokenizer.ComposeSignatures`
   is the only place that assembles the full, prefix and structure keys
   from the sentence pattern, the lexemes and the set of marks, and gives them as one record
   `TranslationSignatureSet`. The raw parse, the constructor of training batches and a late
   correction receive the keys only here.
2. **A consistent set of marks.**
   `TranslationVerifiedRuleTags.ReconcileTrainedTags` takes the marks of the raw
   parse and the checked tense of the training row and returns one set:
   the checked tense takes the place of the guess, while the marks that have meaning only with the
   past tense (the gender of the past form of a verb `RU:VERB_GENDER:*` and the
   agreement `RU:AGREEMENT:*_PAST_*`) are removed with another tense. The marks of
   other families are carried over without changes, the order of the first appearance
   is kept. If the raw parse said nothing about the tense, a mark of the language
   family is not invented: the checked tense stays a separate checked
   mark of the full key.
3. **The form of the annotation record.** `TokenizerOutput` received the closing fields
   `RuleTags` and `AnnotationVersion`
   (`TranslationTokenizerAnnotationVersions.Legacy = 0`,
   `ConsistentTagSet = 1`). The constructor of batches writes version 1: it assembles the
   working key anew by the common calculator from the consistent set and puts the same
   set into the lesson. The checked marks of the kind `RULE:TENSE=PAST` are still
   added to the full key separately: this is the certificate of the origin of the
   lesson, and it is absent in the prefix and structure keys.
4. **Reading.** For a record of version 1 `SemanticTokenizerUnit.Tokenize` gives a copy of the
   set of marks, the saved full key and the prefix and structure ones
   assembled by the common calculator from the same set. A correction of the sentence PATTERN
   (`_patternCorrections`) now also assembles all three keys by the common
   calculator from the marks of the parse itself instead of replacing the beginning of the string.
5. **The record and the snapshot.** `TrainOnExample` checks the form of the set before the record and
   copies the array; an unfit set is not recorded, the former accepted state
   stays whole. `SemanticTokenizerSignatureCorrectionCheckpoint` received the
   same closing fields `RuleTags`/`AnnotationVersion`; the export and the import
   copy them, therefore a restored unit answers the same as the live one.

### Old saved states and refusals

The fields of the record are closing and optional, therefore a saved state of the
former form is read as version 0: it has no set of marks, there is nothing to make the
keys consistent by, and the behaviour of such a record stays exactly the former one.
Version 0 does not receive the status of a corrected one by itself.

`TranslationMachine.ValidateCheckpointStructure` checks the form of the annotation BEFORE
any record into the live state and refuses:

- an unknown number of the record form:
  `CHECKPOINT_TOKENIZER_ANNOTATION_VERSION_UNSUPPORTED`;
- version 0 with a set of marks, version 1 without a set, an empty mark inside the set
  or two different tenses of one record:
  `CHECKPOINT_TOKENIZER_ANNOTATION_INVALID`.

The same two causes of a refusal inside the set are named separately:
`TRAINED_RULE_TAG_EMPTY` and `TRAINED_RULE_TAG_TENSE_CONFLICT`.

### What this transfer does NOT close

- The basic guess of the raw parser about the parts of speech and the tense is not corrected:
  `TranslationSemanticTokenizer.BuildRuleTags` still adds
  `RU:TENSE:PAST` to every verb. This is a separate row of work, and a separate
  check `RawParserTenseGuess_StaysUnrepairedByThisTransfer` intentionally
  fixes the former behaviour.

  > Note 9 November 2026 (the executor of the transfer "the roles of words are consistent with the
  > corrected meaning"): the wording above is HISTORICAL in the part of the PARTS OF
  > SPEECH. The part about the parts of speech is closed by a separate row of work; see the section
  > "The consistency of the role of a word with the whole parse (9 November 2026)" below.
  > The part about the TENSE stays in force today too: the raw parse still only guesses the tense of
  > an ordinary verb as past, and the check
  > `RawParserTenseGuess_StaysUnrepairedByThisTransfer` still fixes
  > this behaviour, not weakened.
- The address of the record of the memory of the nearest neighbours for a line whose checked tense
  diverges from the guess of the raw parse. `ExecutorUnit.TrainOnExample` assembles the
  prefix and structure addresses by a FRESH raw parser, therefore for such a
  line these two tiers are still addressed by the former guess. Its full key
  is consistent, and reading reaches the lesson by it.
- A narrow product entrance of reading the annotation (`InspectTokenization`) and
  an immutable answer object for it are not added here.
- This transfer claims no improvement of translation: on learned lines the text is right
  both before and after the edit. The ground of the admission is the logical integrity of saving and
  restoring right answers.

### Where the checks and the readings are

- The permanent checks:
  `Tests/ExperimentFixes/TranslationLateCorrectionAnnotationConsistencyTests.cs`
  the marks of a corrected record, the agreement of four things, the match of the address of
  reading with the address of the record, a control of swapped checked marks, the snapshot and
  a fresh load, and six pure checks of the form without training.
- The evidence of the attempt: `artifacts/fbe/FIX-P52-TAGS/attempt-0001/`: the journals of the red,
  green and regression runs, the readings of the panel and the snapshots, a Russian
  `report.md`.

  > Note 9 November 2026 (the executor of the transfer "the roles of words are consistent with the
  > corrected meaning"): after the classification of the role of a word was closed, the evidence file
  > `snapshot-and-fresh-load-receipt.json` of this attempt records the already
  > corrected address of the trained record. The former value
  > `SOV|RU:SUBJECT:MASC|RU:TENSE:PAST|…` was taken from code that considered
  > the noun «файл» ("file") a verb; the new value
  > `SVO|DATA_ENTITY|RU:SUBJECT:MASC|RU:TENSE:PAST|…` is taken from the corrected
  > code. The former reading itself stays a truthful record of THAT state of the code
  > and is not declared wrong retroactively. The checks of this attempt compare the
  > address of the record with the address of reading, therefore they stayed green.

## The consistency of the role of a word with the whole parse (9 November 2026)

### What was wrong

The parser determined the role of a word by its ending. Because of this a noun
could be named an action: the suffix rule referred the word `файл` to
verbs only because it ends in `л`. Further this wrong role
spread over the whole result of the parse, and the trained memory began
to be addressed by a false role of the word:

- the **lexeme** was cut to `фай`, and the concept of the word `файл` declared by the dictionary
  (`DATA_ENTITY`) disappeared from the full and prefix keys altogether;
- the **role in the sentence** became `IMPERATIVE`: a direct object passed itself off as
  the command itself;
- the **sentence pattern** turned over. For `Он проверил файл` it came out as
  `SOV` (the verb at the end), because the direct object at the end was considered a second
  verb. For the passive `файл проверен` it came out as `IMPERATIVE_V`, and for the
  real imperative `проверь файл` — `SVO`: the imperative and passive
  sentences stood exactly the other way round, because `проверь` was not considered an action
  at all;
- the **marks** received `RU:TENSE:PAST`, the gender of the past form of a verb
  `RU:VERB_GENDER:MASC` and the agreement `RU:AGREEMENT:SUBJECT_MASC_PAST_MASC`,
  all this on top of a noun and wholly invented. For `проверь файл` the
  set of marks was exactly such;
- the **three keys of the record** were assembled from these tokens by the common calculator, therefore
  the false role of the word got straight into the address under which the trained memory stores
  the translation.

### What it became

1. **The declared reading of a word.** `TranslationWordReading` is the declared reading
   that the classifier gives together with the part of speech and the lexeme:
   `NoVerbClaim`, `DeclaredEntity`, `VerbWithUnverifiedTenseGuess`,
   `ImperativeOfDeclaredAction`. This is not a part of speech: a part of speech says what the
   word became, while the reading says by which declared ground and about which tense
   or mood this word has the right to make a claim.
2. **An object is not renamed an action.** `ClassifyPos` no longer gives
   a word to the suffix rule of a verb if the concept dictionary declared this word
   an object (`DeclaredEntityConcepts`: `DATA_ENTITY`, `METHOD_REF`,
   `CODE_IDENTIFIER`, `ERROR_EXCEPTION`, `PROCESSING_OF`, `THREAD_REF`,
   `FLOW_REF`, `STREAM_REF`, `NULL_LITERAL`). The reference is taken from the dictionary
   of the project itself by the same search over declared word beginnings that the parse of
   concepts uses, and not from a new list of words. A declared object keeps its word
   as the lexeme, therefore its concept stays resolvable and reaches the keys.
3. **An imperative is recognized.** `TryReadImperativeOfDeclaredAction` recognizes
   the imperative form of a declared ACTION (`DeclaredActionConcepts`:
   `ADD_OP`, `VALIDATE_CHECK`, `LOG_OP`, `WRITE_OP`, `LAUNCH_OP`, `RETURN_OP`,
   `HANDLE_OP`). One supported form is declared, the ending in a soft sign:
   `проверь`, `добавь`. The word either stands in the dictionary directly, or the
   dictionary form of the same action is checked (`провер` + `ит` = `проверит`).
4. **The marks read the reading and not the part of speech.** `BuildRuleTags` received a second
   list: the declared readings of the same words in the same order. `RU:TENSE:PAST`,
   the gender of the verb and the agreement are set only with
   `VerbWithUnverifiedTenseGuess`; an imperative receives `RU:MOOD:IMPERATIVE` and
   receives no tense at all.
5. **The keys follow automatically.** The pattern, the roles, the marks and all three keys
   are assembled from one and the same set of tokens, therefore the agreement is reached
   in one place, in the classification, and comes equally into all three paths:
   training, ordinary reading and loading the state from disk.

The observable difference on the assigned lines:

| Line | Was | Became |
|---|---|---|
| `Он проверил файл` | `SOV`, two verbs in the address, `DATA_ENTITY` is lost, the lexeme `фай` | `SVO`, one verb, `DATA_ENTITY` in the full and prefix key, the lexeme `файл` |
| `проверь файл` | `SVO`; `проверь` is a noun; `файл` is a verb with the role `IMPERATIVE`; the marks `RU:TENSE:PAST`, `RU:VERB_GENDER:MASC`, `RU:AGREEMENT:SUBJECT_MASC_PAST_MASC` | `IMPERATIVE_V`; `проверь` is an action with the role `IMPERATIVE`; `файл` is an object; the mark `RU:MOOD:IMPERATIVE`, there is no invented tense |
| `файл проверен` | `IMPERATIVE_V`, the role of a command at the word `файл` | not an imperative, no word has the role of a command, neither a tense nor a mood is ascribed |

### What this transfer does NOT close

- **The guess about the tense of an ordinary verb is not corrected.** For `Он проверяет файл`
  the raw parse still reports `RU:TENSE:PAST`. The check
  `RawParserTenseGuess_StaysUnrepairedByThisTransfer` is not weakened and
  still fixes this behaviour.
- **The protection covers only the entities DECLARED by the dictionary.** An unfamiliar word
  ending in `л` (for example `журнал`, "journal") stays the former guess of the suffix and is considered
  an action. This is fixed by a separate limit check
  `AnUndeclaredWordOnTheSameLetter_KeepsTheOldSuffixGuess`.
- **There is one supported imperative form.** `проверяй`, `проверьте` and other
  forms are not recognized by the declared parse, and therefore it ascribes nothing to them: an explicit
  silence instead of an invented tense. A corrupted spelling of an imperative
  form is not recognized either; the protection of an object works in a corrupted spelling,
  because the dictionary carries keys for both spellings.
- **The search of the subject did not change.** For an imperative sentence it still
  can point to the direct object (`RU:SUBJECT:MASC` for `проверь файл`). This is a
  separate mechanism of determining the gender and not the basic classification of the role of a word.
- **A short passive participle** (`проверен`) did not become a separate part of speech:
  the declared parse does not support it and reads it as an unparsed
  word, without an invented tense. At that an imperative and a passive are already
  distinguished.
- **A narrow product entrance of reading the annotation** (`InspectTokenization`) and
  an immutable answer object for it are still absent here.
- **This transfer claims no improvement of translation.** On learned lines the text
  is right both before and after the edit; this integrity repair has no independent comparison of
  accuracy. The ground of the admission is the logical integrity of the parse and
  the retention of right answers.

### Where the checks and the readings are

- The permanent checks:
  `Tests/ExperimentFixes/TranslationWordRoleConsistencyTests.cs`: the role of a
  declared object in three sentences, the pattern of three readings, the absence of an
  invented past tense at an imperative and at a passive, the agreement of the
  tokens with the three keys, variants with punctuation marks and swapped
  words, an explicit silence at an unsupported morphology, the named limit on an
  unfamiliar word and three paths separately: ordinary reading, training and loading the
  state from disk by a fresh object without training.
- The evidence of the attempt: `artifacts/fbe/FIX-124-S05/attempt-0001/`: the journals of the red,
  green and regression runs, the readings of the roles, patterns, marks,
  keys and three paths, a Russian `report.md`.

## Note 16 November 2026 (executor): the boundary of the rule of an obligatory word and the coverage of the ordinary path

This note is appended and replaces nothing above. The behaviour of the product did not change: the edit was
only in the acceptance check of the ordinary path
(`Tests/ExperimentFixes/TranslationRequiredWholeTermOrdinaryPathTests.cs`). I record what
became a measured fact, because the former check fixed a stronger promise than the
product gives.

- **The word "already" by itself does not contradict the rule.** The requirement is looked for as a
  sequence of whole words (`27.TranslationDomain/TranslationTrainedUnits.cs`, the function
  `ContainsRequiredTermAsWholeWords`), therefore the answer "ReadyFlag already ready" fulfils the requirement
  "ready": it stands as a separate whole word at the third place. This is measured on the ordinary path of the
  consumer: such an answer is accepted through the exact memory of the executor both after training and after
  loading the state from disk. The former end-to-end ban on the substring "already" over all answers of the run
  is removed as a false invariant.
- **The address of the exact memory of the executor is the pair "topic plus source text".** Measured: for one
  source text «ReadyFlag готов» ("ReadyFlag is ready") three different learned answers live at the same time under the topics
  `general`, `code` and `docs`, and none overwrites the others.
- **Two assertions carry the contract of the refusal branch:** the identification of the answering branch and that the learned
  wrong text is not given. The verbatim formatting of the answer of the reserve base adapter is no longer fixed by the acceptance of this
  rule: this is a contract of another owner.
- **A finding about the coverage, not a defect.** Not a single row of the panel of the ordinary path distinguishes the requirement of the
  adjacency of words. Measured by corruption: with the adjacency removed (every word of the requirement is looked for at any
  place) the check stayed fully green. If the product loses the requirement of adjacency, this
  check will not notice it. To distinguish it, a candidate is needed in which the words of the requirement stand
  whole but not in a row.
- **The sensitivity of a line of several words is measured by a separate work.** The refusal of the line
  "null is already" rests on the equality of a whole word (`already` ≠ `ready`) and not on adjacency.
  Inside the present form of the check it cannot be measured separately: all lines are checked by one
  method in order, and the break happens at an earlier line.
- The evidence: `artifacts/fbe/R24-ORDINARY-PATH-BRANCH-CONTRACT/attempt-0001/`: the journals and files
  of the results of five runs, the observed identifications of branches and the texts of answers for every line and
  every stage, the expectations recorded before the runs, a snapshot of the product with a fingerprint and a Russian report.
