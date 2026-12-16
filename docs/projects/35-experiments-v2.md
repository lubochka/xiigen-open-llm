# 35.ExperimentsV2

Documentation status: D35 documented - parent review passed.

## 1. A short map for Luba

`35.ExperimentsV2` is a large laboratory of experiments and an evidence runner. It reads the code folders of the repository by tiers, launches an experiment `E01`-`E52` or the separate proof scenarios `T34`/`T35`/`P3`, writes JSON/Markdown results and shows whether it is worth trying the next tier.

The project matters as infrastructure for checking ideas: AST tokenization, N-gram, BM25, PageRank, K-NN, regex/Roslyn, semantic compiler helpers, continuous-learning demos, domain graph proofs and logical-flow proofs. It is not a product runtime, not a finished trainable `ILearningMachine`, and the results in `35.ExperimentsV2/results/**` are evidence artifacts and not a checkpoint, manifest, locator or fresh-load proof.

## 2. UML / the data flow

```mermaid
classDiagram
    class DatasetLoader {
        +Load(tier, projectRoot)
    }
    class ExperimentRunner {
        +Run(id, tier)
        +RunTierLadder(id, startTier)
        +RunAll()
    }
    class ExperimentsV2Dispatcher {
        +RunE01..RunE52()
    }
    class ExperimentFamilies {
        E01-E52 / T34 / T35 / P3
    }
    class ExperimentV2Result {
        ImprovementPct
        Passed
        ShouldScaleUp
        NextAction
    }
    class ResultWriter {
        +Write(result, outputRoot)
    }
    class LogicalFlowAdapters {
        T34LogicalFlowAdapter
        SecurityVerification34FlowAdapter
    }
    class ResultsArtifacts {
        JSON
        Markdown
        progress
    }

    DatasetLoader --> ExperimentRunner : DatasetContents
    ExperimentRunner --> ExperimentsV2Dispatcher : id + typed input
    ExperimentsV2Dispatcher --> ExperimentFamilies : Run(...)
    ExperimentFamilies --> ExperimentV2Result : metrics + status
    ExperimentRunner --> ResultWriter : ExperimentV2Result
    ResultWriter --> ResultsArtifacts : files
    LogicalFlowAdapters --> ExperimentFamilies : proof evidence
    LogicalFlowAdapters --> ExperimentV2Result : normalized summary

    note for DatasetLoader "FULLY IMPLEMENTED\nReads .cs files by tiers,\nexcludes bin/obj."
    note for ExperimentRunner "FULLY IMPLEMENTED\nLoads the dataset, launches dispatch,\nwrites reports."
    note for ExperimentsV2Dispatcher "FULLY IMPLEMENTED\nLinks an E-id with a concrete experiment class."
    note for ExperimentFamilies "PARTIAL/LABORATORY\nMany deterministic/math/heuristic/proof demos;\nthis is not a product model."
    note for ExperimentV2Result "FULLY IMPLEMENTED\nStores the baseline/enhanced metric and the local next action."
    note for ResultWriter "FULLY IMPLEMENTED\nWrites JSON/MD/progress evidence."
    note for LogicalFlowAdapters "PARTIAL\nWraps proof flows into ILogicalFlow;\nsome nodes are deterministic, some permit a learned replacement."
    note for ResultsArtifacts "EVIDENCE ONLY\nReport files are not a model, a checkpoint or product readiness."
```

| Node | What it does | Status | Where it lives |
|---|---|---|---|
| `DatasetLoader` | Assembles the `.cs` files for tier 1/2/3+ and returns `DatasetContents`. | Full runner infra | `35.ExperimentsV2/Infrastructure/DatasetLoader.cs` |
| `ExperimentRunner` | Loads the dataset, calls dispatch, applies the ladder logic and writes the result. | Full runner infra | `35.ExperimentsV2/ExperimentRunner.cs` |
| `ExperimentsV2Dispatcher` | Binds the `E01`-`E52` ids to concrete experiment classes. | Full dispatcher infra | `35.ExperimentsV2/ExperimentsV2Dispatcher.cs` |
| `Experiment families` | Real experiment classes: code NLP, routing, orchestration proofs, continuous-learning demos. | Laboratory/partial area | `35.ExperimentsV2/Experiments/*.cs` |
| `ExperimentV2Result` | The common DTO: metric, delta, `Passed`, `ShouldScaleUp`, `NextAction`. | Full DTO infra | `35.ExperimentsV2/Core/ResultTypes.cs` |
| `ResultWriter` | Writes `run-*.json`, `run-*.md`, `progress.json`, `progress.md`. | Full report infra | `35.ExperimentsV2/Infrastructure/ResultWriter.cs` |
| `LogicalFlowAdapters` | Connects T34/security proof paths to `ILogicalFlow`/`ILogicalUnit`. | Partial logical-flow evidence infra | `35.ExperimentsV2/LogicalFlow/*.cs` |

### 2.1 Simulations over the UML links

| Connection | Example input | Simulation of the branch | Expected result | What must not be taken for the result |
|---|---|---|---|---|
| `DatasetLoader -> ExperimentRunner` | `tier=2`, repo root | The loader chooses `01.Tokenizer`, `02.DatasetPipeline`, `05.Embeddings`, `07.GraphEngine`, `09.Inference`, `10.LoRA`, reads `.cs`, skips `bin/obj`. | `DatasetContents` with `Files`, `CombinedText`, `FileCount`. | This is not a curated training corpus and not the privacy/quality of a dataset. |
| `ExperimentRunner -> ExperimentsV2Dispatcher` | `id="E09"`, `DatasetContents` | The runner calls `DispatchE09`, turns the dataset into arguments for `RunE09`. | `OperationResult<ExperimentV2Result>` or a fail with the reason. | Dispatch does not prove that E09 is a production feature. |
| `ExperimentsV2Dispatcher -> ExperimentFamilies` | `RunE24(files,tier)` | The dispatcher creates `E24AttributedRouter` and calls `Run`. | The concrete experiment computes the metric. | There is no automatic training of the product or promotion into the runtime. |
| `ExperimentFamilies -> ExperimentV2Result` | E03 on repeating token ids | The experiment compares baseline/enhanced and fills `BaselinePrimary`, `EnhancedPrimary`, `LowerIsBetter`. | `Passed` is computed from `ImprovementPct >= 5`. | `PROMOTE_TO_NEXT_TIER` is not a release approval. |
| `ExperimentRunner -> ResultWriter` | A successful `E25 tier=1` | The runner passes the result to the writer. | JSON/MD in the folder of the experiment and a progress summary. | JSON/report is not a checkpoint, manifest, load/use proof. |
| `LogicalFlowAdapters -> ExperimentFamilies` | `LogicalFlowRequest<string>` for `T34` | The adapter checks `FlowId`/`ScenarioId`, builds the T34 evidence and normalizes the summary. | `LogicalFlowResult` with metrics/evidence ids. | This is not a Level 5 `ILearningMachine`; the adapter does not train a model. |
| `LogicalFlowAdapters -> ExperimentV2Result` | CB4 security flow | The security adapter drives the input through deterministic logical units, and the factory can choose a learned arbiter only if registry/flags permit. | Flow summary and metrics for evidence. | The presence of a factory does not prove that a learned unit exists or passed a product gate. |

## 3. Algorithms without code

### 3.1 Launching one experiment

Analogy: this is a laboratory dispatcher. It takes a test tube with data, sends it to the needed instrument, records the protocol and returns the result.

| Field | Value |
|---|---|
| Class | `ExperimentRunner` |
| Method | `Run(string id, int tier)` |
| Input | `id="E03"`, `tier=1`, the internal `_projectRoot`, `_outputRoot` |
| Output | `OperationResult<ExperimentV2Result>` |
| Status | Full runner infra |

Steps:
1. Prints a diagnostic line and calls `DatasetLoader.Load(tier, _projectRoot)`.
2. If the loader fails, returns `OperationResult.Fail`.
3. Passes the dataset into `Dispatch(id, ds, tier)`.
4. If the experiment fails, returns a fail without recording the result.
5. If the experiment succeeds, writes JSON/Markdown/progress through `ResultWriter.Write`.
6. Returns `Ok(result)`.

Branches:

| Branch | Example input | Why it is chosen | Expected result | QA |
|---|---|---|---|---|
| Loader fail | missing repo root | `Directory.Exists` false | Fail with the text of the error | `ExperimentsV2InfraTests.DatasetLoader_MissingRoot_ReturnsFail` |
| Experiment fail | `id="E04"` on a small dataset | adapter/experiment requires more data | Fail or ladder skip | `InputAdapters_ForE04_Tier1_FailsWithNotEnoughFiles` |
| Success | `E01`, valid C# source | loader + dispatch are successful | result written | `ExperimentsV2InfraTests` writer/runner coverage |

What it does NOT do: it does not train a product model, does not create manifest/checkpoint, does not perform a fresh-load, does not prove product readiness.

### 3.2 Tier ladder

Analogy: this is climbing a ladder of data sizes. If there is little data on a small tier, the runner does not blame the algorithm but tries the next tier.

| Field | Value |
|---|---|
| Class | `ExperimentRunner` |
| Method | `RunTierLadder(string id, int startTier = 1)` |
| Input | `id="E09"`, `startTier=2` |
| Output | The last `OperationResult<ExperimentV2Result>` |
| Status | Full runner infra |

Steps: iterates over tiers 1-3; launches `Run`; skips errors with `Tier 2`/`Tier 2+` as a data-size issue; `ShouldScaleUp=true` leads to the next tier; `Passed=true` ends with a success; otherwise stops as failed.

What it does NOT do: it does not tune hyperparameters and does not accept a product release.

### 3.3 Dispatch E01-E52

Analogy: this is a telephone exchange: the short number `E24` connects with the needed experiment.

| Field | Value |
|---|---|
| Class | `ExperimentsV2Dispatcher` |
| Methods | `RunE01(...)` ... `RunE52(...)` |
| Input | typed values: `string source`, `files`, `tokens`, `tier`, `k` |
| Output | `OperationResult<ExperimentV2Result>` or an E03 tuple summary/per-N rows |
| Status | Full dispatcher infra |

Families:
- `E01-E12`: AST/tokenization, frequency, N-gram, BM25, syntax filter, PageRank, structural context, non-code syntax, K-NN, regex, timer, SIMD/matrix.
- `E13-E24`: method/context K-NN, semantic tokenizer, synonym collapse, logical predicates, domain/complexity/stack classifier, prompt splitter, dataset router, beautifier, attributed router.
- `E25-E31`: shallow transfer helpers, contextual dictionary, pattern reorderer, project adaptor, DPO pair value, predicate cache, continuous loop demos.
- `E32-E45`: episode decomposition/query, dependency, feedback, merger, skill retrieval, quality orchestration, trust, idle/disk/replay/dataset weighting/curriculum.
- `E46-E52`: confidence/model hub/domain bootstrap/orchestrator/domain graph/code context/dynamic flow/project comparison evidence.
- `T34/T35/P3/E53`: proof artifacts around transition, logical-unit replacement, learning from failure, high-level orchestration.

What it does NOT do: the dispatcher does not choose the "best" experiment for the product and does not publish a trained unit.

### 3.4 The result DTO and the local next action

Analogy: this is a card of a laboratory experiment: two figures, the direction "higher/lower is better", and a local recommendation.

| Field | Value |
|---|---|
| Class | `ExperimentV2Result` |
| Properties/methods | `ImprovementPct`, `Passed`, `ShouldScaleUp`, `NextAction` |
| Input | `BaselinePrimary`, `EnhancedPrimary`, `LowerIsBetter`, `ShouldScaleUp` |
| Output | computed percentage and action string |
| Status | Full DTO infra |

Branches: lower-is-better computes `(baseline - enhanced) / baseline`; higher-is-better computes `(enhanced - baseline) / abs(baseline)`; `Passed` is true at 5%; `ShouldScaleUp` can give `SCALE_UP_DATA_TOO_SMALL`.

What it does NOT do: `NextAction` is not a release, model readiness or a D35 phase done.

### 3.5 Sparse N-gram helper

Analogy: this is a notebook "after this token that one comes most often". An empty context returns a safe `0`.

| Field | Value |
|---|---|
| Class | `SparseNgramTable` |
| Methods | `Add(int prev, int next)`, `ArgmaxRow(int prev)` |
| Input | `prev=12`, `next=44` |
| Output | next-token id or `0` |
| Status | Full deterministic helper |

What it does NOT do: it is not a language model with a checkpoint; this is an in-memory count table.

### 3.6 Probe neural network

Analogy: a small training simulator for measuring the speed of a manual forward/backward and not for building a product LLM.

| Field | Value |
|---|---|
| Class | `ProbeNeuralNetwork` |
| Methods | `TrainStep(int currentToken, int nextToken)`, `Evaluate(IReadOnlyList<int> tokens)` |
| Input | token pair `(currentToken,nextToken)` or a validation token list |
| Output | loss or accuracy |
| Status | Partial probe helper |

Steps: takes the embedding row, computes the hidden layer, ReLU, logits, softmax loss, manually updates `_w2`, `_b2`, `_w1`, `_b1`, `_embed`. There is no export/import/manifest/fresh-load.

**The order of the backward pass (the behaviour was changed on 30 October 2026).** First ALL derivatives are computed, relative to one state of the weights, the one that was before the step, and only then are the updates applied. The strict sequence: the derivative by the output, then the derivative by the hidden state, then the derivative before the cut of negative values, then the derivative by the embedding; after this the second layer, the first layer and the embedding are updated.

Why the order matters, in human language. A training step is an answer to the question "where and by how much to shift every weight so that the loss on this example becomes less". The answer is taken from derivatives, and a derivative has meaning only at one point, the one where the network stands now. If the second layer is updated and right after this the derivative by the hidden state is computed by the already shifted weights, the question is imperceptibly replaced: the network answers "where to shift from a point at which it has not been measured yet". A foreign term from the update just made is mixed into the derivative, and the step goes not where the loss function points.

Before 30 October 2026 the order was violated in two places at once: the update of the second layer was applied inside the same loop that accumulated the derivative by the hidden state, and the update of the first layer, inside the loop that accumulated the derivative by the embedding. The measured divergence of the analytic step from a direct recomputation by finite differences on a fixed network of three tokens and two hidden neurons: embeddings 0.0203, weights of the first layer 0.0113, shifts of the first layer 0.0283, with a right second layer of 1.6e-7. For three weights of the first layer the analytic derivative was even opposite to the true one in sign. After the edit all families fell to the order of floating-point precision: embeddings 3.9e-8, weights of the first layer 2.8e-7, shifts of the first layer 5.8e-8; the second layer stayed exactly 1.566e-7, that is, the edit did not touch it. The value of the loss on the same example before and after the edit is one and the same: the targets, the way of averaging the loss and the identity of the inputs did not change; this repair intentionally did not touch the optimizer and the learning rate.

**The consequence for former measurements.** All measurements taken with this network before 30 October 2026 were received on a wrong backward pass and are not directly comparable with results after the edit. This concerns the experiments that use `ProbeNeuralNetwork` (`E11StepTimer`, `E28ProjectAdaptorV2`, `E29DpoPairValueV2`, `E31ContinuousLoopV2`, `E44DatasetWeighterV2`, `E45CurriculumOrganizerV2`, `E48DomainBootstrapper`) and its copies in `experiments-v2`. A repeated scientific run is a separate work and is not part of this repair.

The permanent check of the order contract: `Tests/ExperimentFixes/ProbeNeuralNetworkGradientTests.cs`: finite differences over each of the twenty-one parameters against the applied update divided by the learning rate, plus a separate check of non-numeric values with the number of the first bad step.

### 3.7 LogicalFlow proof adapters

Analogy: this is an adapter that gives an experimental proof a standard socket `ILogicalFlow`, so that the orchestration registry can call it in the same way as other flows.

| Field | Value |
|---|---|
| Classes | `T34LogicalFlowAdapter`, `SecurityVerification34FlowAdapter`, `SecurityVerification34FlowFactory` |
| Methods | `ExecuteAsync(LogicalFlowRequest<string> request, CancellationToken)`, `Create(LogicalFlowFactoryRequest request)` |
| Input | `FlowId`, `ScenarioId`, `Input`, flags, metadata |
| Output | `OperationResult<LogicalFlowResult>` or a flow object |
| Status | Partial logical-flow evidence infra |

Branches: wrong flow/scenario -> fail; cancellation -> fail; valid T34 -> build deterministic evidence; security flow -> node-01, node-07, node-02, node-03, node-04, node-08, node-05, node-06, node-09; the factory can choose a learned arbiter only when flags, descriptor and trust state permit.

What it does NOT do: it does not prove the presence of a trained learned unit; the deterministic fallback remains the product-safe default.

## 4. Where the logic sits in the code

| Logic | File | Why it matters | What it proves | What it does not prove |
|---|---|---|---|---|
| Loading the dataset | `35.ExperimentsV2/Infrastructure/DatasetLoader.cs` | Determines the tier input. | `.cs` files are read and `bin/obj` are excluded. | Does not prove curated training data. |
| Runner path | `35.ExperimentsV2/ExperimentRunner.cs` | The end-to-end path load -> dispatch -> write. | Experiment evidence really can be written. | Does not prove product/runtime readiness. |
| Dispatch map | `35.ExperimentsV2/ExperimentsV2Dispatcher.cs` | Shows the coverage of E01-E52. | An id calls a concrete class. | Does no auto-promotion. |
| Result semantics | `35.ExperimentsV2/Core/ResultTypes.cs` | Determines `Passed`, `ShouldScaleUp`, `NextAction`. | The 5% rule is local. | Not a release gate. |
| Core helpers | `SparseNgramTable`, `SimdMatMul`, `ProbeNeuralNetwork` | Low-level helpers for experiments. | Deterministic/probe algorithms. | Not a model lifecycle. |
| LogicalFlow adapters | `35.ExperimentsV2/LogicalFlow/*.cs` | The link of proof experiments with AgentInfrastructure logical contracts. | There is a flow interface path. | Not Level 5 training. |
| Results artifacts | `35.ExperimentsV2/results/**` | Save historical run evidence. | There are reports of past launches. | Not checkpoint/manifest/locator/fresh-load. |

## 5. Short code quotes

`35.ExperimentsV2/ExperimentRunner.cs:18-24`

```csharp
        var loadOp = DatasetLoader.Load(tier, _projectRoot);
        if (!loadOp.IsSuccess)
        {
            Console.WriteLine($"ERROR: {loadOp.ErrorMessage}");
            return OperationResult<ExperimentV2Result>.Fail(loadOp.ErrorMessage);
        }
        var ds = loadOp.Value!;
```

Why it matters: this is the first branch of the runner path: loading the dataset and an early fail if the data could not be assembled. The continuation of the method calls dispatch and the writer, but this quote is intentionally shorter, so as not to include source lines with a damaged encoding in console messages.

`35.ExperimentsV2/Core/ResultTypes.cs:48-51`

```csharp
    public double ImprovementPct =>
        LowerIsBetter
            ? (BaselinePrimary - EnhancedPrimary) / (BaselinePrimary == 0 ? 1 : BaselinePrimary) * 100.0
            : (EnhancedPrimary - BaselinePrimary) / (Math.Abs(BaselinePrimary) < 1e-12 ? 1 : Math.Abs(BaselinePrimary)) * 100.0;
```

Why it matters: this is the formula of the local percentage of improvement. `PROMOTE_TO_NEXT_TIER`, `SCALE_UP_DATA_TOO_SMALL` and other actions are described in the same DTO but stay laboratory recommendations and not a product approval.

`35.ExperimentsV2/Infrastructure/DatasetLoader.cs:25-35`

```csharp
        var files = new List<(string Path, string Text)>();
        foreach (var folder in folders)
        {
            if (!Directory.Exists(folder)) continue;
            foreach (var f in Directory.GetFiles(folder, "*.cs", SearchOption.AllDirectories))
            {
                if (f.Contains(Path.DirectorySeparatorChar + "obj" + Path.DirectorySeparatorChar)) continue;
                if (f.Contains(Path.DirectorySeparatorChar + "bin" + Path.DirectorySeparatorChar)) continue;
                files.Add((f, File.ReadAllText(f, Encoding.UTF8)));
            }
        }
```

Why it matters: this is a clean part of `DatasetLoader.Load`: it shows the recursive assembly of `.cs` files and the explicit exclusion of `bin/obj`. The error messages of the loader are described in the algorithm above but are not quoted, because in the current source these lines contain a damaged encoding.

`35.ExperimentsV2/Core/SparseNgramTable.cs:12-17`

```csharp
    public void Add(int prev, int next)
    {
        if (!_counts.TryGetValue(prev, out var row))
            _counts[prev] = row = new Dictionary<int, int>();
        row[next] = row.GetValueOrDefault(next, 0) + 1;
    }
```

Why it matters: this is the update path of the count-table helper. `ArgmaxRow(int prev)` separately returns the most frequent next token or `0` if there is no row; the comments around it are not quoted, because they are damaged in the source. The helper itself is not a trainable semantic authority.

`35.ExperimentsV2/Infrastructure/ResultWriter.cs:16-33`

```csharp
    public static OperationResult<string> Write(ExperimentV2Result r, string outputRoot)
    {
        try
        {
            string dir  = Path.Combine(outputRoot, FolderName(r.ExperimentId), "results");
            Directory.CreateDirectory(dir);

            string date     = DateTime.UtcNow.ToString("yyyy-MM-dd");
            int    seq      = NextSeq(dir, date);
            string baseName = $"run-{date}-{seq:D3}";
            string jsonPath = Path.Combine(dir, baseName + ".json");
            string mdPath   = Path.Combine(dir, baseName + ".md");

            File.WriteAllText(jsonPath, ToJson(r),              Encoding.UTF8);
            File.WriteAllText(mdPath,  ToMarkdown(r, baseName), Encoding.UTF8);
            WriteProgress(r, outputRoot);

            return OperationResult<string>.Ok(jsonPath);
```

Why it matters: the writer creates evidence files. The fact of writing JSON/MD is not equal to a performed runtime gate.

`35.ExperimentsV2/LogicalFlow/T34LogicalFlowAdapter.cs:18-34`

```csharp
        if (cancellationToken.IsCancellationRequested)
            return Task.FromResult(AgentInfrastructure.OperationResult<LogicalFlowResult>.Fail("Cancelled"));

        // Refuse requests for a different flow id so the adapter cannot be misbound.
        if (!string.Equals(request.FlowId, FlowId, StringComparison.Ordinal))
            return Task.FromResult(AgentInfrastructure.OperationResult<LogicalFlowResult>.Fail($"Unsupported flow id '{request.FlowId}'."));

        // Refuse requests for a different scenario id so the adapter stays scoped to the accepted T34 oracle.
        if (!string.Equals(request.ScenarioId, ScenarioId, StringComparison.Ordinal))
            return Task.FromResult(AgentInfrastructure.OperationResult<LogicalFlowResult>.Fail($"Unsupported scenario id '{request.ScenarioId}'."));

        // Build the deterministic T34 evidence through the unchanged experiment.
        var evidence = new T34PhaseTransitionProof().BuildEvidence();

        // Return T34 failures through the logical-flow envelope.
        if (!evidence.IsSuccess)
            return Task.FromResult(AgentInfrastructure.OperationResult<LogicalFlowResult>.Fail(evidence.ErrorMessage));
```

Why it matters: the adapter is strictly scoped to T34 evidence. This is not training; this is a deterministic proof exposure through the flow interface.

`35.ExperimentsV2/LogicalFlow/SecurityVerification34FlowFactory.cs:25-50`

```csharp
        // Deterministic fallback remains the product-safe default when learned replacement is disabled.
        if (!request.Flags.UseLearnedUnitWhenAvailable)
            return new SecurityArbiterUnit();

        // Find the newest trusted-enough learned arbiter for the security slot.
        var learnedDescriptor = request.Units.ListDescriptors()
            .Where(descriptor =>
                descriptor.IsLearned &&
                descriptor.UnitRole == SecurityArbiterUnit.Role &&
                descriptor.DomainTag == SecurityArbiterUnit.DomainTag &&
                descriptor.InputType == typeof(SecurityArbiterInput) &&
                descriptor.OutputType == typeof(SecurityArbiterVerdict) &&
                descriptor.TrustState >= request.MinimumTrustState &&
                descriptor.TrustState != LogicalUnitTrustState.Rejected)
            .OrderByDescending(descriptor => descriptor.RegistrationOrder)
            .FirstOrDefault();

        // Fall back when no learned arbiter is trusted enough.
        if (learnedDescriptor is null)
            return new SecurityArbiterUnit();

        // Resolve the selected learned unit by exact id.
        var learnedUnit = request.Units.Resolve<SecurityArbiterInput, SecurityArbiterVerdict>(
            learnedDescriptor.UnitId,
            learnedDescriptor.UnitRole,
            learnedDescriptor.DomainTag);
```

Why it matters: the code permits a learned replacement only through flags, a descriptor, a trust state and a registry resolve. If this is absent, the deterministic fallback works.

`35.ExperimentsV2/Core/ProbeNeuralNetwork.cs:116-167`

```csharp
        // The derivative of the loss by the hidden state: an accumulator for every neuron.
        var dH = new float[_hiddenSize];
        // Every output token of the vocabulary contributes.
        for (int i = 0; i < _vocabSize; i++)
            // Inside: every coordinate of the hidden state.
            for (int j = 0; j < _hiddenSize; j++)
                // The weight of the second layer BEFORE the step is taken: its update is applied below.
                dH[j] += _w2[i, j] * dLogits[i];
        // ... the derivative before the cut of negative values ...
        // The derivative of the loss by the embedding of the input token: an accumulator per coordinate.
        var dEmb = new float[_hiddenSize];
        // Every neuron of the hidden layer contributes.
        for (int i = 0; i < _hiddenSize; i++)
            // Inside: every coordinate of the embedding.
            for (int j = 0; j < _hiddenSize; j++)
                // The weight of the first layer BEFORE the step is taken: its update is also applied below.
                dEmb[j] += _w1[i, j] * dHPre[i];

        // All derivatives are computed on one state "before the step"; now the updates.
```

Why it matters: this is exactly the boundary that was broken before 30 October 2026 and was corrected in the work "correct the whole backward pass of the probe network". The quote shows both former places of the order violation already in the repaired form: the accumulation of the derivative by the hidden state reads `_w2` BEFORE the update, the accumulation of the derivative by the embedding reads `_w1` BEFORE the update, and both update loops stand below the last derivative. The middle line with an ellipsis is not code but a skip of two intermediate loops, so that the quote stays short; the full order is described in section 3.6. If somebody puts an update of the weights inside these loops again, the checks `EmbeddingUpdate_MatchesTheDerivativeTakenBeforeTheStep` and `FirstLayerUpdate_MatchesTheDerivativeTakenBeforeTheStep` will fail.

## 6. Hierarchy / logical boundaries

`35.ExperimentsV2` itself does not implement a Level 5 `ILearningMachine<TDomain>`. It uses the AgentInfrastructure levels like this:

```text
Level 4: ILogicalOrchestrator
  Class: InMemoryLogicalOrchestrator
  Accepts: LogicalOrchestratorRequest(runId, scenarioId, userRequest, flags, metadata)
  Returns: LogicalOrchestratorResult(selectedFlowId, final result, flags, flow result)
  Role: choose a flow by the scenario id and perform it.

Level 3: ILogicalFlow<string>
  Classes: T34LogicalFlowAdapter, SecurityVerification34FlowAdapter
  Accepts: LogicalFlowRequest<string>(flowId, scenarioId, input, flags)
  Returns: LogicalFlowResult(summary, metrics, evidenceIds)
  Role: wrap experiment/proof into a standard flow.

Level 2: ILogicalUnit<TInput,TOutput>
  Classes: SecuritySplitterUnit, SecurityArbiterSelectorUnit, SecurityArbiterUnit, T34TransitionDomainSplitterUnit and other security units.
  Accepts: LogicalUnitRequest<TInput>
  Returns: LogicalUnitResult<TOutput>
  Role: one deterministic/proof station; some nodes permit a replacement through the registry.
```

An honest boundary: the presence of `ILogicalFlow`/`ILogicalUnit` does not mean that D35 is a trained system. A trained claim needs a checkpoint, manifest, locator, fresh-load, continue-training and held-out metrics; this is not claimed here.

## 7. Test/e2e/QA mapping

The tests were read and mapped but not launched in this documentation subphase.

| Behaviour | Current evidence | What it covers | What it does not prove |
|---|---|---|---|
| E01-E06 and the dispatcher | `Tests/ExperimentsV2Tests.cs` | Synthetic tests for AST tokenizer, frequency ranking, N-gram, BM25, syntax filter, PageRank, dispatcher routing. | Not runtime/product readiness. |
| Infrastructure + E07 | `Tests/ExperimentsV2InfraTests.cs` | DatasetLoader, InputAdapters, ResultWriter, tier propagation, progress files, E07 structural context. | Not a broad `RunAll` execution in this doc phase. |
| T34 proof artifacts | `Tests/DynamicFlowT34Tests.cs` | JSON/MD/Mermaid write path, transition gates, packet identity, no block profile. | Not trained logical unit quality. |
| Logical flow adapter | `Tests/LogicalFlowAdapterTests.cs` | T34 adapter matches direct evidence, rejects unknown flow/scenario, cancellation. | Not a Level 5 `ILearningMachine`. |
| Logical flow registry/orchestrator | `Tests/LogicalFlowRegistryTests.cs`, `Tests/LogicalOrchestratorTests.cs` | Registration/selection of T34/security flows. | Not a product host runtime. |
| Dynamic proofs | `Tests/DynamicFlowE51Tests.cs`, `DynamicFlowT35Tests.cs`, `DynamicFlowP3Tests.cs`, `DynamicFlowE53Tests.cs` | Proof-family behavior for later orchestration experiments. | Not a product model lifecycle. |

QA gap: `dotnet test`, `RunAll`, a build, a runtime smoke, training or host probes were not launched in this subphase.

## 8. The status of components

| Component | File | Status | What really works now |
|---|---|---|---|
| `ExperimentRunner` | `35.ExperimentsV2/ExperimentRunner.cs` | Full | `Run`, `RunTierLadder`, `RunAll`, `RunE08Text` orchestration. |
| `DatasetLoader` | `35.ExperimentsV2/Infrastructure/DatasetLoader.cs` | Full | Tier folders, recursive `.cs` load, `bin/obj` exclusion. |
| `ExperimentsV2Dispatcher` | `35.ExperimentsV2/ExperimentsV2Dispatcher.cs` | Full | Dispatch methods for E01-E52 and V2 variants. |
| `ExperimentV2Result` | `35.ExperimentsV2/Core/ResultTypes.cs` | Full | Improvement, passed, scale-up, next action. |
| `SparseNgramTable` | `35.ExperimentsV2/Core/SparseNgramTable.cs` | Full | Add/argmax count table. |
| `SimdMatMul` | `35.ExperimentsV2/Core/SimdMatMul.cs` | Full | SIMD and plain matrix-vector multiply. |
| `ProbeNeuralNetwork` | `35.ExperimentsV2/Core/ProbeNeuralNetwork.cs` | Partial/probe; the behaviour was changed on 30.10.2026 | Manual train/evaluate helper; no asset lifecycle. The backward pass computes all derivatives on the state of the weights before the step and applies the updates only after the last derivative (section 3.6). The permanent check of the order contract: `Tests/ExperimentFixes/ProbeNeuralNetworkGradientTests.cs`. The measurements taken with this network before 30.10.2026 were received on a wrong backward pass and are not directly comparable with later ones. |
| `E01-E52` families | `35.ExperimentsV2/Experiments/*.cs` | Laboratory | Many deterministic/heuristic/proof experiments and metrics. |
| `LogicalFlow` adapters | `35.ExperimentsV2/LogicalFlow/*.cs` | Partial | Flow/unit wrappers and replacement-selection proof path. |
| `ResultWriter` | `35.ExperimentsV2/Infrastructure/ResultWriter.cs` | Full | JSON/MD/progress evidence output. |
| `results/**` | `35.ExperimentsV2/results/**` | Evidence only | Historical reports. Not code, not checkpoint, not model readiness. |

## 9. Anti-false-done checks

- `35.ExperimentsV2` - experiment runner/evidence infrastructure, not product-ready runtime.
- `35.ExperimentsV2` is not a trained `ILearningMachine` lifecycle: no project-level export/import/locator/fresh-load/continue-training claim is made.
- JSON/Markdown reports under `35.ExperimentsV2/results/**` are evidence artifacts only; they are not production code, model checkpoints, manifests or completion proof.
- `PROMOTE_TO_NEXT_TIER`, `PASSED`, `SCALE_UP_DATA_TOO_SMALL` are local experiment signals only.
- Deterministic helpers, K-NN, BM25, PageRank, regex, Roslyn parsing, sparse N-gram, SIMD and probe neural network must not be hidden as trained semantic authority.
- LogicalFlow wrappers show flow integration and replacement boundaries; they do not prove that learned replacements exist or are product-ready.
- Tests were read/mapped, not run. No build/runtime/training/smoke claim is made.

Documentation status: D35 documented - parent review passed.
Last verified against source: 2026-06-08.
Known gaps: no fresh test/build/runtime/training execution in this documentation-only subphase; results artifacts are historical evidence only.
