# experiments-v2 runner group

Documentation status: DExpRunners documented - parent review passed.

## A short map for Luba

The `experiments-v2/*/runner/*` group is a set of console runners around experiments, training, held-out checks and comparison reports. They read JSONL, command-line arguments or hard-coded local paths, call the libraries of the project and write summary JSON, JSONL, Markdown, checkpoint folders or stdout.

This is not a single product runtime, not a UI and not an independent `ILearningMachine`. Even a runner that makes DPO steps or loads a checkpoint gives only evidence of a concrete launch. A JSON, a report, a progress file, DPO pairs, a checkpoint or a batch-size recommendation by themselves do not prove a ready trained semantic model, a fresh load in the product or quality on a real user scenario.

## UML and the data flow

```mermaid
flowchart TD
    A["CLI args / hard-coded source paths"] --> B["Runner Program.cs"]
    B --> C["Project library call"]
    C --> D["Metrics / decisions / training result"]
    D --> E["JSON / JSONL / Markdown reports"]
    D --> F["Checkpoint folders when runner trains or loads policy"]
    E --> G["Parent review evidence"]
    F --> G
    G --> H["Narrow claim: runner evidence only"]
```

Legend: a runner is a console wrapper; a library call is the real logic in `26.TrainableRouter`, `35.ExperimentsV2`, `18.CapabilityTraining`, `21.AgentInfrastructure`, `11.DPO`, `03.TransformerModel`; a report is an evidence artifact; a checkpoint is a model file only where the source explicitly saves or loads it.

## Simulations of the links

| Link | Example input | What happens | Expected result | What must not be claimed |
|---|---|---|---|---|
| CLI args -> Program.cs | `--train train.jsonl --heldout eval.jsonl` | `CodeDocBatchRunner` reads the parameters and passes the paths into `CodeDocumentationBatchFileRunner.RunAsync`. | A PASS/FAIL summary and DPO-ready pairs for routing documentation appear. | This is not a LoRA/DPO checkpoint of the product without a separate model runner. |
| Program.cs -> the KNN library | E13B corpus rows of the type `Y + Z = X` | The runner builds `LogicalKnnTrainingExample` and calls `KnnLogicalUnit<string,string>.Train`. | The JSON/MD show the baseline and enhanced accuracy on a synthetic corpus. | This is not a proof of general algebraic logic or of a product runtime. |
| Program.cs -> DpoTrainer | JSONL with prompt/chosen/rejected | The runner normalizes the pairs, makes batches, calls `trainer.StepMany`, periodically writes a policy checkpoint. | There are progress, batch-summary, a DPO summary and checkpoint files. | A DPO metric and a checkpoint are not equal to product readiness without manifest/locator/fresh-load/use/continue gates. |
| Held-out evaluator -> policy checkpoint | `--heldout rows.jsonl --checkpoint policy.bin` | The runner checks that the files exist, loads the policy checkpoint and compares the expected/rejected log-probs. | The summary receives accuracy, hallucination rate, citation/contract checks. | This does not guarantee the real quality of the Project Wiki without a match of the data, the model version and the runtime load. |
| Teaching runner -> registries | Xiigen session JSONL row | The runner creates topology/flow/unit registries, routes, branches and calls `DefaultLogicalCapabilityTrainer`. | flow/unit descriptors and a teaching summary by rows or batches appear. | A registry binding does not prove general semantics or a finished lifecycle of a trained unit. |
| Comparison runner -> reports | `--rows 200 --sizes 20,50,100,200` | The runner fixes the corpus, drives different batch sizes, writes stage, subphase, resource and cross-run comparison reports. | The parent receives evidence about the cost, the coverage and the resources. | A batch-size recommendation is not a release approval and does not prove a trained runtime. |

## Algorithms without code

### CodeDocBatchRunner Program.cs

File: `experiments-v2/CODE-DOC-BATCH-RUNNER/runner/CodeDocBatchRunner/Program.cs`.

The main CLI logic is in `experiments-v2/CODE-DOC-BATCH-RUNNER/runner/CodeDocBatchRunner/CodeDocumentationBatchRunnerCli.cs`; `Program.cs` only passes `args` into this helper.

Method/entry point: top-level `Program`, the CLI parameters `--train`, `--heldout`, `--result-root`, `--run-id`. The repository-owned DPO mode adds exactly three obligatory flags: `--repository-root`, `--documentation-domain`, `--dataset-version`.

Input: the path to the train JSONL, the path to the held-out JSONL, the results folder, and for the repository-owned mode the canonical repository root, an allow-listed documentation domain and the dataset version. Output: `code-doc-batch-run-summary.json`, `code-doc-routing-dpo-pairs.jsonl`, `code-doc-heldout-cases.jsonl`, `LOOK-LIKE-RUN-REPORT.md`, stdout/stderr and an exit code.

An example of a repository-owned launch:

```powershell
dotnet run --project .\experiments-v2\CODE-DOC-BATCH-RUNNER\runner\CodeDocBatchRunner\CodeDocBatchRunner.csproj -- `
  --train .\training-data\code-doc\train.jsonl `
  --heldout .\training-data\code-doc\heldout.jsonl `
  --repository-root C:\Projects\llm_mvp_core `
  --documentation-domain C#/.NET `
  --dataset-version v1 `
  --result-root .\experiments-v2\CODE-DOC-BATCH-RUNNER\results `
  --run-id code-doc-dpo-v1
```

Steps: check the obligatory JSONL paths; check the repository root, domain and version before result files are written; resolve the domain only through the allow-list `ResolveSupportedDomainProfile`; create a production authoring context with a lazy factory for the local teacher client; pass `CodeDocumentationRepositoryOwnedDpoRunOptions` into `CodeDocumentationBatchFileRunner.RunAsync`; on FAIL write the failure summary, markdown and exit code 1; on PASS write the accuracy metrics, CPU/RAM/elapsed, held-out cases, legacy evaluation-only pairs and the repository-owned receipt.

The repository root is never guessed from the cwd or neighbouring folders. The supported human input domains: `C#/.NET`, `Angular`, `SQL`; inside they are normalized to the canonical slugs `csharp-code-documentation`, `angular-code-documentation`, `sql-code-documentation`. Wrong root/domain/version fail before the teacher client and before result files.

The production authoring context keeps `CreateClient` inside a `Func`: a sealed manifest hit under `training-data/dpo/<domain>/ilearning-unit/<version>/` reuses the disk and does not create the Qwen/Ollama client. Only a clean miss in the repository-owned resolver calls the factory and can go into authoring. A successful summary serializes the receipt: `source`, `manifest_sha256`, `repository_relative_manifest_path`, `pair_count`, `request_identity_sha256`, ordered pair hashes and pair file paths.

Important for the terms: `RepositoryOwnedDpoPairs` are rich repository training pairs and the training source for DPO. The legacy `DpoPairs`/`code-doc-routing-dpo-pairs.jsonl` are an evaluation-only routing artifact from the batch/held-out decisions; this is not a repository-owned training dataset.

It does not: train a LoRA model, check the product runtime, prove the quality of the documentation router outside the passed files.

`experiments-v2/CODE-DOC-BATCH-RUNNER/runner/CodeDocBatchRunner/Program.cs`

```csharp
using CodeDocBatchRunner;

Environment.ExitCode = await CodeDocumentationBatchRunnerCli.RunAsync(args);
```

Why it matters: the quote shows that the production entrypoint no longer bypasses the helper seam. In the helper the production dependency calls `new CodeDocumentationBatchFileRunner().RunAsync(trainPath, heldOutPath, cancellationToken, repositoryOwnedDpo)`, therefore the repository-owned options reach the batch runner.

### E13BExpressionPrefixCompletionRunner Program.cs

File: `experiments-v2/E13B-EXPRESSION-PREFIX-COMPLETION/runner/E13BExpressionPrefixCompletionRunner/Program.cs`.

Entry point: top-level `Program`, without obligatory CLI parameters; the runId and resultRoot are formed inside.

Input: the built-in corpus from `BuildCorpus()`. Output: JSON and Markdown in the results folder, stdout with accuracy and cosine metrics.

Steps: build `LogicalKnnTrainingExample<string,string>` from partial/completion; train `KnnLogicalUnit<string,string>` with `vectorDimensions=64`, `k=3`, `confidenceFloor=0.65`; compare the majority baseline and the enhanced prediction; compute the success by lift/gap/coverage/knowledge-edge.

It does not: teach a language model or prove generalization beyond a small synthetic corpus.

`experiments-v2/E13B-EXPRESSION-PREFIX-COMPLETION/runner/E13BExpressionPrefixCompletionRunner/Program.cs:26-31`

```csharp
var stopwatch = Stopwatch.StartNew();
var trained = KnnLogicalUnit<string, string>.Train(
    "unit-e13b-expression-prefix-completion",
    "expression_completion",
    "expression_completion",
    examples,
```

Why it matters: the quote shows exactly the KNN training call and not transformer/model training.

### E13BHeldOutValidationRunner Program.cs

File: `experiments-v2/E13B-EXPRESSION-PREFIX-COMPLETION/runner/E13BHeldOutValidationRunner/Program.cs`.

Entry point: top-level `Program`, there are no input CLI parameters. Output: `e13b-heldout-validation.json`, `e13b-heldout-validation.md`, stdout with held-out metrics.

Steps: call `new E13BHeldOutValidation().RunAsync()`; on FAIL throw an exception; on PASS write JSON/Markdown and print the rates.

It does not: launch dotnet test, and it is not a runtime gate for the product.

`experiments-v2/E13B-EXPRESSION-PREFIX-COMPLETION/runner/E13BHeldOutValidationRunner/Program.cs:11-24`

```csharp
var validation = await new E13BHeldOutValidation().RunAsync();
if (!validation.IsSuccess)
    throw new InvalidOperationException(validation.ErrorMessage);

var result = validation.Value!;
var jsonPath = Path.Combine(resultRoot, "e13b-heldout-validation.json");
var markdownPath = Path.Combine(resultRoot, "e13b-heldout-validation.md");

await File.WriteAllTextAsync(
    jsonPath,
    JsonSerializer.Serialize(result, new JsonSerializerOptions { WriteIndented = true }),
    Encoding.UTF8);

await File.WriteAllTextAsync(markdownPath, RenderMarkdown(result), Encoding.UTF8);
```

### InternalTrainReadyDpoRunner Program.cs

File: `experiments-v2/INTERNAL-TRAIN-READY-V191/runner/InternalTrainReadyDpoRunner/Program.cs`.

Entry point: top-level `Program`, the parameters `--source`, `--result-root`, `--run-id`, `--batch-size`, `--context`, `--max-rows`, `--save-every`.

Input: JSONL with DPO pairs. Output: normalized DPO JSONL, `progress.jsonl`, `batch-summary.jsonl`, `internal-train-ready-dpo-summary.json/md`, checkpoint files under `checkpoints`.

Steps: compute the SHA of the source; load the pairs; skip empty/incomplete rows; construct a small `LlmModel` policy/reference; turn the pairs into `DpoBatch`; call `trainer.StepMany`; periodically save a checkpoint; write the loss/reward/accuracy/resource metrics.

It does not: publish the model into the locator, check fresh-load/use/continue in the product, guarantee the quality of the rejected data.

`experiments-v2/INTERNAL-TRAIN-READY-V191/runner/InternalTrainReadyDpoRunner/Program.cs:28-44`

```csharp
var sourceSha = Sha256File(sourcePath);
var pairs = LoadPairs(sourcePath, maxRows).ToArray();
if (pairs.Length == 0)
    throw new InvalidOperationException($"No trainable pairs loaded from {sourcePath}");

var transformedPath = Path.Combine(runRoot, "dpo-pairs-normalized.jsonl");
await File.WriteAllLinesAsync(
    transformedPath,
    pairs.Select(pair => JsonSerializer.Serialize(new DpoPair
    {
        Prompt = pair.Prompt,
        Chosen = pair.Chosen,
        Rejected = pair.Rejected
    })),
    Encoding.UTF8);

var cfg = new ModelConfig
```

`experiments-v2/INTERNAL-TRAIN-READY-V191/runner/InternalTrainReadyDpoRunner/Program.cs:83-97`

```csharp
for (var batchIndex = 0; batchIndex < batches.Length; batchIndex++)
{
    process.Refresh();
    var batch = batches[batchIndex];
    var cpuBefore = process.TotalProcessorTime;
    var memoryBefore = process.WorkingSet64;
    var diskBefore = DirectorySize(checkpointRoot);
    var batchStopwatch = Stopwatch.StartNew();
    var dpoBatches = batch.Select(pair => ToBatch(pair, cfg.VocabSize, contextLen)).ToArray();
    var metrics = trainer.StepMany(dpoBatches, batchIndex + 1);
    batchStopwatch.Stop();
    process.Refresh();

    if ((batchIndex + 1) % saveEvery == 0 || batchIndex == batches.Length - 1)
        policy.SaveCheckpoint(Path.Combine(checkpointRoot, $"policy_step_{batchIndex + 1:D6}.bin"));
```

### ProjectWikiBaseHeldoutEvaluator Program.cs

File: `experiments-v2/PROJECT-WIKI-BASE-HELDOUT-EVAL/runner/ProjectWikiBaseHeldoutEvaluator/Program.cs`.

Entry point: top-level `Program`, the parameters `--heldout`, `--checkpoint`, `--result-root`, `--run-id`, `--context`.

Input: held-out candidate JSONL and the policy checkpoint path. Output: summary JSON/MD, results JSONL, stdout. Branches: if the heldout or the checkpoint are absent, the runner throws an exception; if the rows are empty, also FAIL; otherwise it loads the policy checkpoint and compares the expected/rejected answer scores.

It does not: prove the runtime Project Wiki answerer, because a local evaluator with a concrete checkpoint and contract rows is performed here.

`experiments-v2/PROJECT-WIKI-BASE-HELDOUT-EVAL/runner/ProjectWikiBaseHeldoutEvaluator/Program.cs:13-20`

```csharp
var runId = ReadArg(args, "--run-id", $"run-{DateTime.Now:yyyy-MM-dd-HHmmss}");
var contextLen = ReadIntArg(args, "--context", 96);

if (string.IsNullOrWhiteSpace(heldoutPath) || !File.Exists(heldoutPath))
    throw new InvalidOperationException($"Held-out candidate file not found: {heldoutPath}");

if (string.IsNullOrWhiteSpace(checkpointPath) || !File.Exists(checkpointPath))
    throw new InvalidOperationException($"Policy checkpoint not found: {checkpointPath}");
```

`experiments-v2/PROJECT-WIKI-BASE-HELDOUT-EVAL/runner/ProjectWikiBaseHeldoutEvaluator/Program.cs:88-98`

```csharp
summary = summary with
{
    Passed = summary.GenericDocumentationQaAccuracy >= 0.90 &&
             summary.CitationFormatAccuracy >= 0.98 &&
             summary.MissingEvidenceAbstentionAccuracy >= 0.95 &&
             summary.HallucinationRate == 0.0 &&
             summary.AnswerContractAccuracy >= 0.98
};

var jsonOptions = new JsonSerializerOptions { WriteIndented = true };
await File.WriteAllTextAsync(Path.Combine(runRoot, "base-wiki-heldout-evaluation-summary.json"), JsonSerializer.Serialize(summary, jsonOptions), Encoding.UTF8);
```

### Teaching20RowsCurrentRunner Program.cs

File: `experiments-v2/TEACHING-20-ROWS-CURRENT/runner/Teaching20RowsCurrentRunner/Program.cs`.

Entry point: top-level `Program`, the first positional arg sets the rowLimit, otherwise 20. Input: hard-coded Xiigen session rows JSONL. Output: a checkpoint folder, `progress.txt`, `teaching-...-summary.json/md`.

Steps: read the first `rowLimit` rows; seed topology/flows; for every row classify the domain, route through compiler/router, build the knowledge-edge branches, call `DefaultLogicalCapabilityTrainer.TrainAndRegisterAsync`, check the flow bindings, write the row summary.

It does not: the hard-coded source path and the current in-memory registry are not a universal host/runtime proof.

`experiments-v2/TEACHING-20-ROWS-CURRENT/runner/Teaching20RowsCurrentRunner/Program.cs:60-68`

```csharp
    var process = Process.GetCurrentProcess();
    process.Refresh();
    var cpuBefore = process.TotalProcessorTime;
    var memoryBefore = process.WorkingSet64;
    var allocationBefore = GC.GetTotalAllocatedBytes(precise: true);
    var diskBefore = DirectorySize(checkpointRoot);
    var stopwatch = Stopwatch.StartNew();

    var route = await RouteRowAsync(request, compiler, multiRouter, flags);
```

### XiigenSessionBatchedTeachingRunner Program.cs

File: `experiments-v2/TEACHING-XIIGEN-SESSIONS-BATCHED/runner/XiigenSessionBatchedTeachingRunner/Program.cs`.

Entry point: top-level `Program`, without explicit CLI parameters. Input: hard-coded Xiigen rows JSONL. Output: batch summary JSONL, progress, final summary JSON/MD, checkpoints.

Steps: read all rows; seed topology/flow/unit registries; build domain-sized batches; build branches from target subphases; train/register via `DefaultLogicalCapabilityTrainer`; verify flow bindings per subphase; summarize resource and registry counts.

It does not: replace the acceptance gate of the full product; the batch summary is evidence on a concrete corpus and registry instance.

`experiments-v2/TEACHING-XIIGEN-SESSIONS-BATCHED/runner/XiigenSessionBatchedTeachingRunner/Program.cs:24-34`

```csharp
var topology = new InMemoryLogicalTopologyRegistry();
var flows = new InMemoryLogicalFlowRegistry();
var units = new InMemoryLogicalUnitRegistry();
var seed = DevelopmentLifecycleTopologySeeder.Seed(topology, flows);
if (!seed.IsSuccess)
    throw new InvalidOperationException(seed.ErrorMessage);

var trainer = new DefaultLogicalCapabilityTrainer(checkpointRoot);
var batches = BuildBatches(allRows).ToArray();
var batchSummaries = new List<BatchSummary>();
var batchJsonl = Path.Combine(resultRoot, "batch-summary.jsonl");
```

`experiments-v2/TEACHING-XIIGEN-SESSIONS-BATCHED/runner/XiigenSessionBatchedTeachingRunner/Program.cs:249-256`

```csharp
static VerificationSummary VerifyBatchFlows(
    InMemoryLogicalFlowRegistry flows,
    InMemoryLogicalUnitRegistry units,
    IReadOnlyList<SessionLearningRow> rows,
    string batchId)
{
    var failures = new List<string>();
    var count = 0;
```

### XiigenDocsBatchComparisonRunner Program.cs

File: `experiments-v2/XIIGEN-DOCS-BATCH-COMPARISON/runner/XiigenDocsBatchComparisonRunner/Program.cs`.

Entry point: top-level `Program`, the parameters `--source`, `--rows`, `--sizes`, `--trust-row-domain`. Input: session rows JSONL. Output: fixed corpus files, rejected rows, per-batch reports, stage summaries, cross-run comparison JSON/MD.

Steps: load a fixed corpus; write accepted/rejected row files; for every batch size perform batch teaching, stage timing, DPO/registry/verification summaries, a regression window; then write a cross-run comparison and a recommendation.

It does not: the batch-size recommendation and the stage cost table are not a production approval. This is comparative evidence tooling.

`experiments-v2/XIIGEN-DOCS-BATCH-COMPARISON/runner/XiigenDocsBatchComparisonRunner/Program.cs:16-34`

```csharp
var requestedRows = ReadIntArg(args, "--rows", 200);
var batchSizes = ReadSizesArg(args, "--sizes", [20, 200, 50, 100]);
var trustRowDomain = ReadBoolArg(args, "--trust-row-domain");
Directory.CreateDirectory(comparisonRoot);

var jsonOptions = new JsonSerializerOptions { WriteIndented = true, PropertyNameCaseInsensitive = true };
var jsonLineOptions = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };

var corpusStopwatch = Stopwatch.StartNew();
var corpus = LoadFixedCorpus(sourceRowsPath, requestedRows);
corpusStopwatch.Stop();
if (corpus.AcceptedRows.Count < requestedRows)
    throw new InvalidOperationException($"Fixed corpus requires {requestedRows} accepted rows, but only {corpus.AcceptedRows.Count} were available.");

var fixedRowsPath = Path.Combine(comparisonRoot, "rows-200-fixed.jsonl");
var rejectedRowsPath = Path.Combine(comparisonRoot, "rejected-rows.jsonl");
await File.WriteAllLinesAsync(fixedRowsPath, corpus.AcceptedRows.Select(row => row.RawJson), Encoding.UTF8);
await File.WriteAllLinesAsync(rejectedRowsPath, corpus.RejectedRows.Select(row => JsonSerializer.Serialize(row, jsonLineOptions)), Encoding.UTF8);
WriteSetPreparationReport(Path.Combine(comparisonRoot, "set-preparation-report.md"), sourceRowsPath, fixedRowsPath, corpus, corpusStopwatch.Elapsed);
```

`experiments-v2/XIIGEN-DOCS-BATCH-COMPARISON/runner/XiigenDocsBatchComparisonRunner/Program.cs:883-887`

```csharp
    writer.WriteLine("| Stage | Batch 20 | Batch 50 | Batch 100 | Batch 200 |");
    writer.WriteLine("|---|---:|---:|---:|---:|");
    var stageNames = reports.SelectMany(report => report.StageSummaries.Select(stage => stage.StageName)).Distinct(StringComparer.Ordinal).OrderBy(name => name, StringComparer.Ordinal).ToArray();
    foreach (var stageName in stageNames)
    {
```

## Runner status table

| Runner | Current status | What it really proves | What it does not prove |
|---|---|---|---|
| CodeDocBatchRunner | Active evidence runner + repository-owned DPO CLI wiring | Checks a train/heldout batch through `CodeDocumentationBatchFileRunner`; with explicit `--repository-root`, `--documentation-domain`, `--dataset-version` passes the repository-owned DPO options, writes a rich training-pair receipt and separately marks legacy routing pairs as evaluation-only. | Does not train a product model and creates no LoRA/DPO checkpoint without a separate model runner. |
| E13BExpressionPrefixCompletionRunner | Experiment/KNN runner | KNN retrieval on a built-in expression corpus. | Does not prove general semantics or a `ILearningMachine` lifecycle. |
| E13BHeldOutValidationRunner | Held-out validation runner | Launches `E13BHeldOutValidation` and writes a held-out report. | Is not a dotnet test gate. |
| InternalTrainReadyDpoRunner | DPO training runner | Makes DPO steps and policy checkpoints for a concrete JSONL. | Does not prove manifest/locator/fresh-load/use/continue. |
| ProjectWikiBaseHeldoutEvaluator | Checkpoint evaluator | Loads a checkpoint and computes preference/contract metrics. | Does not prove the runtime ProjectWikiDomain. |
| Teaching20RowsCurrentRunner | Teaching evidence runner | Drives limited rows through routing/trainer/verification. | A hard-coded corpus and in-memory registries are not equal to a production host. |
| XiigenSessionBatchedTeachingRunner | Batched teaching runner | Groups rows by domain, trains/registers batches, checks flow bindings. | A batch report is not a full acceptance. |
| XiigenDocsBatchComparisonRunner | Comparison/resource runner | Compares batch sizes, writes stage/resource/cross-run reports. | A recommendation is not a release approval. |

## QA and test coverage

For the current CodeDocBatchRunner CLI wiring focused unit tests around the helper seam were added: the success path proves the passing of `CodeDocumentationRepositoryOwnedDpoRunOptions` and the summary fields, invalid root/domain/version prove fail-before-factory/write/run. A separate real Qwen/Ollama launch, an authoring miss and a training/checkpoint run are not claimed by this page.

The check that can honestly be claimed for this page: source/read sanity, exact quote comparison, focused CLI tests, `git diff --check` after the change and a merge-tree check before the publication. All runtime metrics in the runners themselves stay potential outputs of a concrete launch and not a proof of a ready trained semantic model.

## Anti-false-done and anti-determinism

- A runner report, JSON, JSONL, Markdown, stdout, `progress.txt`, a checkpoint folder or a DPO metric are not a proof of a ready trained semantic model.
- KNN, token hashing, log-prob comparison, a route classifier, an in-memory registry and deterministic batch grouping have to be described as helper/evidence logic until there is a source-backed lifecycle: export/import/manifest/locator/fresh-load/use/continue.
- `Passed=true`, `ACCEPT_BATCH`, `ResourceStatus=PASS` or a recommended batch size in the runner output are narrow runner verdicts and not a product-owner approval.
- Hard-coded local paths show the current working binding of the runner but not portability or a host/plugin runtime.
- DExpRunners documents the runner group; it does not replace the documentation of `35.ExperimentsV2`, `18.CapabilityTraining`, `21.AgentInfrastructure`, `26.TrainableRouter` or of the domain projects to which the runners refer.
