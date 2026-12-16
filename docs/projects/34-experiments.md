# 34.Experiments

Documentation status: D34 documented - parent review passed.

## 1. A short map for Luba

`34.Experiments` is a historical set of micro-experiments and runner infrastructure. The project takes the text of code or a set of tokens, launches a "baseline against enhanced" comparison and writes the result into `ExperimentResult`, JSON and Markdown reports.

The main role of the project is to check ideas: Markov bigram/trigram, K-Means token families, Shannon entropy, PMI/PPMI, Roslyn AST, KNN over structural vectors, SVD embedding and a regex-vs-Roslyn benchmark. This is not an active product model and not a trainable unit with an asset lifecycle. Even when a result writes `PROMOTE_TO_NEXT_SCALE`, it means only "the experimental metric improved by 5 percentage points" and not product readiness, trained-model readiness, checkpoint readiness or runtime feature readiness.

## 2. UML / the data flow

```plantuml
@startuml
title D34 - 34.Experiments historical experiment runner

class "DatasetLoader" as DatasetLoader {
  Load(scale, projectRoot)
}
class "AliceTextLoader" as AliceTextLoader {
  Load(scale, projectRoot)
}
class "ExperimentRunner" as ExperimentRunner {
  Run(experimentId, scale)
  RunScaleLadder(experimentId, maxScale)
}
class "ExperimentsDispatcher" as Dispatcher {
  RunE01..RunE11
}
class "Experiment families E01-E11" as Families {
  Markov / KMeans / PMI / Roslyn / KNN / SVD / regex
}
class "ExperimentResult" as Result {
  Baseline
  Enhanced
  Passed
  NextAction
}
class "ResultWriter" as Writer {
  RESULT-*.json
  RESULT-*.md
  progress.*
}

DatasetLoader --> ExperimentRunner : DatasetContents for code experiments
AliceTextLoader --> ExperimentRunner : AliceDataset for E07/E08
ExperimentRunner --> Dispatcher : experimentId + typed inputs
Dispatcher --> Families : Run(...) per experiment
Families --> Result : baseline/enhanced metrics
ExperimentRunner --> Writer : result + dataset
Writer --> Result : persisted report files

note right of DatasetLoader
STATUS: implemented experiment infrastructure.
Reads .cs files by scale tiers, excluding bin/obj/generated.
end note

note right of ExperimentRunner
STATUS: a historical runner.
Loads data, applies the scale guards, launches E01-E11 and writes reports.
end note

note right of Families
STATUS: deterministic/heuristic/math demos.
This is not an ILearningMachine and not a trainable product model.
end note

note right of Writer
STATUS: report writer.
JSON/MD/progress is evidence of a launch but not runtime/product readiness.
end note
@enduml
```

| Node | What it does | Status | Where it lives |
|---|---|---|---|
| `DatasetLoader` | Reads C# files by scale 0-5 and assembles `DatasetContents`. | Full historical infra | `34.Experiments/Infrastructure/DatasetLoader.cs` |
| `AliceTextLoader` | Loads/caches Alice in Wonderland for E07/E08. | Full historical infra, with a network download when the file is absent | `34.Experiments/Infrastructure/AliceTextLoader.cs` |
| `ExperimentRunner` | Orchestrates dataset -> experiment -> result writer. | Full runner infra | `34.Experiments/Infrastructure/ExperimentRunner.cs` |
| `ExperimentsDispatcher` | A single call point of E01-E11. | Full dispatcher infra | `34.Experiments/ExperimentsDispatcher.cs` |
| `Experiment families E01-E11` | A set of experimental algorithms baseline/enhanced. | Historical/deterministic demos | `34.Experiments/Experiments/*.cs` |
| `ExperimentResult` | The common DTO of metrics and of the 5% verdict. | Full DTO | `34.Experiments/Core/ExperimentTypes.cs` |
| `ResultWriter` | Writes JSON/Markdown/progress. | Full report infra | `34.Experiments/Infrastructure/ResultWriter.cs` |

## 3. Simulations over the UML links

| Connection | Example input | Simulation of the branch | Expected result | What must not be taken for the result |
|---|---|---|---|---|
| `DatasetLoader -> ExperimentRunner` | `scale=1`, `projectRoot=C:\Projects\llm_mvp_core` | The loader reads `01.Tokenizer`, excludes `bin/obj/.g.cs`, joins the texts. | `DatasetContents` with `Files`, `FileTexts`, `CombinedText`, `ApproxTokens`. | Do not consider this a training dataset of a product model; this is a temporary input of an experiment. |
| `AliceTextLoader -> ExperimentRunner` | `experimentId="E07"`, `scale=0` | The runner does not call `DatasetLoader`; it loads Alice words/tokens. | `AliceDataset` for word bigram/unigram experiments. | Do not consider the Project Gutenberg download a stable product dependency without a separate gate. |
| `ExperimentRunner -> Dispatcher` | `experimentId="E10"`, `scale=0`, `ApproxTokens=2000` | The E10 guard checks a minimum of 10k tokens and writes a skipped sentinel. | `OperationResult.Fail`, `RESULT-E10-scale0.json/.md` with the status skipped. | A skipped report does not prove a launch of E10 and does not prove model readiness. |
| `Dispatcher -> E01-E11` | `RunE03(charTokens)` | The dispatcher calls the concrete `Run(...)`; the algorithm splits train/val and computes baseline/enhanced. | `ExperimentResult` with metrics. | This is not an automatic choice of the best architecture for the product. |
| `Families -> ExperimentResult` | E03 bigram vs trigram | Baseline and enhanced receive accuracy/time/memory; `Passed` is computed through the delta. | `NextAction` equals `PROMOTE_TO_NEXT_SCALE` when `AccuracyDeltaPct >= 5`. | `PROMOTE_TO_NEXT_SCALE` is not a production approval. |
| `ExperimentRunner -> ResultWriter` | A successful `E03 scale=0` | The runner patches `Scale`, calls the writer, updates the progress. | `RESULT-E03-scale0.json`, `.md`, `progress.json`, `progress.md`. | JSON/MD reports do not replace runtime, checkpoint, manifest or fresh-load evidence. |

## 4. Algorithms without code

### 4.1 `ExperimentRunner.Run(string experimentId, int scale)`

Analogy: this is a laboratory technician. They take a sample of data, check whether it can be launched on the chosen instrument, send it to the needed experiment and put the protocol into a folder.

| Field | Value |
|---|---|
| Class | `ExperimentRunner` |
| Method | `Run(string experimentId, int scale)` |
| Input | `experimentId`, for example `"E03"`; `scale`, for example `0`; the internal `projectRoot` |
| Output | `OperationResult<ExperimentResult>` |
| Status | Full historical runner infra |

Steps:
1. If `experimentId` equals `E07` or `E08`, switches to `RunNaturalLanguage` and the Alice dataset.
2. Otherwise calls `DatasetLoader.Load(scale, projectRoot)`.
3. Applies the guards: `E04` requires about 50k tokens, `E09` requires scale >= 1, `E10` requires about 10k tokens.
4. Chooses the concrete dispatcher method through a `switch`.
5. Patches `Scale` in the result, because the experiments themselves usually hard-code `Scale=0`.
6. Writes result/progress through `ResultWriter`.

It does not: train a product model, save a checkpoint, publish a manifest, prove fresh-load/continue-training.

### 4.2 `DatasetLoader.Load(int scale, string projectRoot)`

Analogy: this is an assembler of folders for a laboratory table. It knows which directories to take for every scale and assembles the `.cs` texts into one input.

Input: `scale` 0-5 and the root of the repository. Output: `OperationResult<DatasetContents>`.

Branches:
- scale outside 0-5 -> `Fail`.
- `projectRoot` does not exist -> `Fail`.
- the pattern is a file -> reads the file.
- the pattern is a directory -> reads `.cs` recursively, skipping generated/bin/obj.
- no files -> `Fail`.

It does not: normalize code as a production dataset, check privacy, create a train/test split for a product model.

### 4.3 `ExperimentsDispatcher.RunE01..RunE11`

Analogy: this is a panel with the buttons "launch E01", "launch E02" and so on. It does not analyze which button is better; it simply calls the chosen one.

The inputs depend on the experiment: BPE tokens, char tokens, C# source, the Alice dataset or `fileTexts`. The output is one for all: `OperationResult<ExperimentResult>`.

It does not: choose the winning experiment automatically or promote the result into the product branch.

### 4.4 Experiment family map E01-E11

| Exp | Class / method | Input | Baseline | Enhanced | Branches/limits | Status |
|---|---|---|---|---|---|---|
| E01 | `E01SemanticFamilies.Run(IReadOnlyList<int> tokens)` | BPE token ids | raw BPE bigram | K-Means clusters + bigram | `<10` tokens fail; adaptive K fail when too few unique tokens | deterministic/math demo |
| E02 | `E02ShannonCompression.Run(IReadOnlyList<int> tokens)` | token ids | Shannon entropy raw tokens | entropy of K-Means cluster ids | `<10` tokens fail | deterministic compression metric demo |
| E03 | `E03SparseWindow.Run(IReadOnlyList<int> tokens)` | char/token ids | bigram Markov | trigram Markov with fallback | `<10` tokens fail | deterministic Markov demo |
| E04 | `E04PmiInit.Run(IReadOnlyList<int> tokens)` | BPE token ids | count argmax | PPMI argmax | runner requires larger scale for reliable PMI | deterministic PMI demo |
| E05 | `E05HierarchicalPrediction.Run(IReadOnlyList<int> tokens)` | BPE token ids | flat bigram | cluster-level + local bigrams | `<10` fail; `seenCount < 50` fail | deterministic hierarchy demo |
| E06 | `E06AstRoslyn.Run(IReadOnlyList<int> bpeTokens, string csharpSourceCode)` | char tokens + C# source | char bigram cross-entropy | Roslyn AST bigram cross-entropy per char | too few BPE/source/AST nodes fail | Roslyn/math demo |
| E07 | `E07NaturalLanguageNgram.Run(AliceDataset data, int scale)` | Alice words/tokens | most frequent word | word bigram | `<20` word tokens fail | natural-language Markov demo |
| E08 | `E08NaturalLanguageGrammar.Run(AliceDataset data, int scale)` | Alice words/tokens | word bigram | word bigram + regex/POS filter | `<20` word tokens fail; grammar filter can fallback | regex/heuristic demo |
| E09 | `E09ContextVectorKnn.Run(string csharpSource, int scale)` | C# source | AST bigram | HNSW KNN over 5D structural vectors | empty source / too few AST nodes fail; runner requires scale >= 1 | KNN infrastructure demo |
| E10 | `E10SvdPmiEmbedding.Run(IReadOnlyList<int> bpeTokens, int scale)` | BPE token ids | bigram | PPMI + truncated SVD dot-product | `<500` tokens fail; runner requires approx 10k | numerical embedding demo |
| E11 | `E11RegexDataPrep.Run(IReadOnlyDictionary<string,string> fileTexts, int scale)` | file path -> C# text | Roslyn parse structure count | 8 compiled regex patterns | no files fail; pass condition is custom time+coverage in notes | regex benchmark demo |

### 4.5 `ExperimentResult`

`ExperimentResult` stores the baseline metrics, enhanced metrics, delta and `Passed`. Important: `Passed` is the local rule `AccuracyDeltaPct >= 5.0` and not an external QA gate.

It does not: say that an experiment became a production feature; include test-run evidence; contain model artifact references.

## 5. Where the logic sits in the code

| Logic | File | Why it matters | What it proves | What it does not prove |
|---|---|---|---|---|
| Dispatch E01-E11 | `34.Experiments/ExperimentsDispatcher.cs` | A single public point of micro-experiments. | Every experiment can be called by a typed method. | Does not prove automatic promotion into the product. |
| Dataset scale tiers | `34.Experiments/Infrastructure/DatasetLoader.cs` | Determines which real `.cs` files the runner reads. | Scale 0-5 read different parts of the repo. | Does not prove the quality of a training dataset. |
| Runner guard/dispatch/write | `34.Experiments/Infrastructure/ExperimentRunner.cs` | Shows the end-to-end path load -> guard -> run -> write. | The historical runner really writes reports. | A report is not runtime/model readiness. |
| Shared metrics | `34.Experiments/Core/ExperimentTypes.cs` | Determines `Passed` and `NextAction`. | The 5% threshold is local and explicit. | `PROMOTE_TO_NEXT_SCALE` is not a product approval. |
| Markov helpers | `34.Experiments/Core/MarkovChain.cs` | Bigram/trigram deterministic baselines. | Count-table prediction works without training a model. | Not a semantic model. |
| E01/E05 K-Means | `34.Experiments/Experiments/E01SemanticFamilies.cs`, `E05HierarchicalPrediction.cs` | Shows cluster-based experiments. | KMeans is used as a math helper. | Not a trainable semantic authority. |
| E09 KNN | `34.Experiments/Experiments/E09ContextVectorKnn.cs` | Shows an HNSW index for AST vectors. | KNN votes on the next AST kind. | Not a learned model lifecycle. |
| E11 regex benchmark | `34.Experiments/Experiments/E11RegexDataPrep.cs` | Compares regex patterns vs Roslyn parse time. | Regex helper fast benchmark. | Regex coverage is not semantic code intelligence. |

## 6. Short code quotes

`34.Experiments/Infrastructure/ExperimentRunner.cs:72-104`

```csharp
        // Step 3: run the experiment
        OperationResult<ExperimentResult> runResult = experimentId switch
        {
            "E01" => _dispatcher.RunE01(BpeTokenize(dataset.CombinedText, vocabSize: 500)),
            "E02" => _dispatcher.RunE02(CharLevelTokenize(dataset.CombinedText)),
            "E03" => _dispatcher.RunE03(CharLevelTokenize(dataset.CombinedText)),
            "E04" => _dispatcher.RunE04(BpeTokenize(dataset.CombinedText, vocabSize: 500)),
            "E05" => _dispatcher.RunE05(BpeTokenize(dataset.CombinedText, vocabSize: 500)),
            "E06" => _dispatcher.RunE06(CharLevelTokenize(dataset.CombinedText), dataset.CombinedText),
            "E09" => _dispatcher.RunE09(dataset.CombinedText, scale),
            "E10" => _dispatcher.RunE10(BpeTokenize(dataset.CombinedText, vocabSize: 500), scale),
            "E11" => _dispatcher.RunE11(dataset.FileTexts, scale),
            _     => OperationResult<ExperimentResult>.Fail(
                         $"Unknown experiment: {experimentId}"),
        };

        if (!runResult.IsSuccess) return runResult;

        // Step 4: fix Scale (experiments hard-code Scale=0)
        var result = runResult.Value! with { Scale = scale };

        // Step 5: write results
        var writeResult = _writer.Write(result, dataset);
        if (!writeResult.IsSuccess)
            Console.Error.WriteLine($"[ResultWriter] {writeResult.ErrorMessage}");

        // Step 6: keep progress summary current after every run
        _allResults.RemoveAll(r => r.ExperimentId == result.ExperimentId && r.Scale == result.Scale);
        _allResults.Add(result);
        _writer.UpdateProgress(_allResults);

        return OperationResult<ExperimentResult>.Ok(result);
    }
```

Why it matters: this proves a real runner path for code-based experiments. The input is `experimentId`, `scale`, the dataset; the output is `ExperimentResult` and report files. It does not prove runtime/product readiness.

`34.Experiments/Core/ExperimentTypes.cs:66-69`

```csharp
    public bool Passed => AccuracyDeltaPct >= 5.0;

    // Human-readable verdict string.
    public string NextAction => Passed ? "PROMOTE_TO_NEXT_SCALE" : "ABANDON";
```

Why it matters: `Passed` is a local 5% threshold. It is useful for the ladder of an experiment but is not a release gate.

`34.Experiments/Infrastructure/DatasetLoader.cs:63-90`

```csharp
        if (!Directory.Exists(projectRoot))
            return OperationResult<DatasetContents>.Fail(
                $"Project root not found: {projectRoot}");

        var entries  = new List<(string Path, string Text)>();
        var patterns = TierFolders[scale];

        foreach (string pattern in patterns)
        {
            string fullPath = Path.Combine(projectRoot, pattern);

            if (File.Exists(fullPath))
            {
                string text = File.ReadAllText(fullPath);
                if (!string.IsNullOrWhiteSpace(text))
                    entries.Add((fullPath, text));
            }
            else if (Directory.Exists(fullPath))
            {
                foreach (string csFile in Directory.EnumerateFiles(
                    fullPath, "*.cs", SearchOption.AllDirectories))
                {
                    if (IsGeneratedFile(csFile)) continue;
                    string text = File.ReadAllText(csFile);
                    if (!string.IsNullOrWhiteSpace(text))
                        entries.Add((csFile, text));
                }
            }
```

Why it matters: the dataset here is the files of the repo that were read and not a curated product training corpus.

`34.Experiments/Experiments/E01SemanticFamilies.cs:64-82`

```csharp
        int k = adaptiveK;

        var featureVectors = seenTokens
            .Select(t =>
            {
                double total = tokenCounts[t];
                return cooccur[t].Select(c => c / total).ToArray();
            })
            .ToList();

        var kmeans = new MachineLearning.KMeansAlgorithm();
        var fitResult = kmeans.Fit(featureVectors, k, maxIterations: 50);
        if (!fitResult.IsSuccess)
            return OperationResult<ExperimentResult>.Fail("K-Means: " + fitResult.ErrorMessage);

        int[] assignments = fitResult.Value!;
        var tokenToCluster = new Dictionary<int, int>();
        for (int i = 0; i < seenTokens.Count; i++)
            tokenToCluster[seenTokens[i]] = assignments[i];
```

Why it matters: E01 uses K-Means as a deterministic/math helper on co-occurrence features. This is not a semantic family model with a checkpoint.

`34.Experiments/Experiments/E09ContextVectorKnn.cs:64-78`

```csharp
        {
            string nodeId = i.ToString();
            index.Add(trainVecs[i], nodeId);
            nextTokenAt[nodeId] = trainToks[i + 1];
        }

        int enhCorrect = 0, enhTotal = valToks.Count - 1;
        for (int i = 0; i < enhTotal; i++)
        {
            int predicted = PredictKnn(index, valVecs[i], nextTokenAt, bigram, valToks[i]);
            if (predicted == valToks[i + 1]) enhCorrect++;
        }
        double enhancedAcc   = enhTotal > 0 ? enhCorrect / (double)enhTotal : 0;
        double enhancedMs    = ElapsedMs(t1);
        double enhancedMemMb = (GC.GetAllocatedBytesForCurrentThread() - enhMemStart) / 1_048_576.0;
```

Why it matters: E09 is KNN over structural AST vectors. This is a retrieval/voting helper, not a trained semantic authority.

`34.Experiments/Experiments/E11RegexDataPrep.cs:17-31`

```csharp
    private static readonly Regex MethodStart = new(
        @"\b(public|private|protected|internal)\s+[\w<>\[\],\s]+\s+\w+\s*\(", RegexOptions.Compiled);
    private static readonly Regex IfBlock     = new(@"\bif\s*\(",             RegexOptions.Compiled);
    private static readonly Regex ForLoop     = new(@"\bfor(?:each)?\s*\(",   RegexOptions.Compiled);
    private static readonly Regex WhileLoop   = new(@"\bwhile\s*\(",          RegexOptions.Compiled);
    private static readonly Regex ReturnStmt  = new(@"\breturn\b",            RegexOptions.Compiled);
    private static readonly Regex ClassDecl   = new(@"\bclass\s+\w+",         RegexOptions.Compiled);
    private static readonly Regex CallSite    = new(@"\b\w+\.\w+\s*\(",       RegexOptions.Compiled);
    private static readonly Regex Assignment  = new(@"\b\w+\s*=[^=]",         RegexOptions.Compiled);

    private static readonly Regex[] AllPatterns =
    [
        MethodStart, IfBlock, ForLoop, WhileLoop,
        ReturnStmt, ClassDecl, CallSite, Assignment,
    ];
```

Why it matters: E11 is explicitly regex-based. A fast static scan is not a Roslyn-equivalent semantic understanding.

`34.Experiments/Infrastructure/ResultWriter.cs:23-43`

```csharp
    // Write JSON and MD files for one experiment result.
    // Returns the two file paths on success.
    public OperationResult<(string JsonPath, string MdPath)> Write(
        ExperimentResult result,
        DatasetContents  dataset)
    {
        string baseName = $"RESULT-{result.ExperimentId}-scale{result.Scale}";
        string jsonPath = Path.Combine(_outputDir, baseName + ".json");
        string mdPath   = Path.Combine(_outputDir, baseName + ".md");

        try
        {
            File.WriteAllText(jsonPath, BuildJson(result, dataset));
            File.WriteAllText(mdPath,   BuildMarkdown(result, dataset));
            return OperationResult<(string, string)>.Ok((jsonPath, mdPath));
        }
        catch (Exception ex)
        {
            return OperationResult<(string, string)>.Fail(
                $"Write failed: {ex.Message}");
        }
```

Why it matters: the writer creates evidence files, but the files themselves are not a phase of product completion.

## 7. Test/e2e/QA mapping

The tests were read and mapped but not launched in this documentation subphase.

| Behaviour | Evidence | What it covers | What it does not prove |
|---|---|---|---|
| Bigram/trigram helpers | `Tests/ExperimentsTests.cs` `BigramMarkov_*`, `TrigramMarkov_*` | Count-table training, prediction, evaluation on synthetic patterns. | Does not prove language model readiness. |
| E01-E06 | `Tests/ExperimentsTests.cs` E01-E06 sections | Success/fail guards, metric ranges, notes fields, dispatcher methods. | Does not prove real dataset performance or an active product path. |
| Result DTO threshold | `ExperimentResult_Passed_*` | `AccuracyDeltaPct >= 5` -> `PROMOTE_TO_NEXT_SCALE`; below -> `ABANDON`. | Is not a product acceptance gate. |
| Infrastructure | `Tests/ExperimentsInfrastructureTests.cs` | `DatasetLoader`, `ResourceMonitor`, `ResultWriter`, `ExperimentRunner` file output. | Does not prove a trained asset lifecycle. |
| E09/E10-adjacent feature flags | `Tests/E09E10FeatureFlagTests.cs` | Related structural/regex behavior in legacy semantic compiler paths. | This is not a direct runtime test of the D34 runner. |
| E02/E03/E05/E11 integration-adjacent | `Tests/E02E03E05E11IntegrationTests.cs` | SemanticCompiler legacy helpers that overlap conceptually with experiment ideas. | This must not be carried over as a proof of D34 product readiness. |

## 8. The status of components

| Component | File | Status | What really works now |
|---|---|---|---|
| `ExperimentsDispatcher` | `34.Experiments/ExperimentsDispatcher.cs` | Full historical infra | The methods `RunE01`-`RunE11` call concrete experiment classes. |
| `ExperimentRunner` | `34.Experiments/Infrastructure/ExperimentRunner.cs` | Full runner infra | Load/guard/dispatch/write/progress for historical experiments. |
| `DatasetLoader` | `34.Experiments/Infrastructure/DatasetLoader.cs` | Full runner infra | Scale 0-5 read `.cs` from the repo, generated files are excluded. |
| `AliceTextLoader` | `34.Experiments/Infrastructure/AliceTextLoader.cs` | Partial external dependency | Can download a Gutenberg text or use the cache; the network was not checked in D34. |
| `ResultWriter` | `34.Experiments/Infrastructure/ResultWriter.cs` | Full report infra | Writes JSON/MD/progress and the skipped sentinel. |
| `BigramMarkov` / `TrigramMarkov` | `34.Experiments/Core/MarkovChain.cs` | Full deterministic helper | Count-table Markov prediction/evaluation. |
| E01-E11 classes | `34.Experiments/Experiments/*.cs` | Historical deterministic/math/parser demos | Real run methods with guards and metrics; not a product model. |
| `Experiments.csproj` | `34.Experiments/Experiments.csproj` | Project wiring | Refers to `Tokenizer`, `MachineLearning`, `VectorSearch`, the Roslyn package. |

## 9. Anti-false-done checks

- `34.Experiments` is historical/experiment/demo/runner code and not an active product path unless a separate source proves the opposite.
- Experiment output/report/static files are not product readiness or trained-model readiness.
- `PROMOTE_TO_NEXT_SCALE` is not a release approval; this is only the local 5% threshold in `ExperimentResult`.
- K-Means, PMI, Markov, HNSW KNN, truncated SVD, regex and Roslyn parser helpers are deterministic/heuristic/math/parser infrastructure.
- D34 has no `ILearningMachine` asset lifecycle: there is no checkpoint, manifest, locator, export/import, fresh-load, continue-training evidence.
- The tests/QA were read-only mapped, not run. No runtime/build/test claim is made in this subphase.

Documentation status: D34 documented - parent review passed.
Last verified against source: 2026-06-08.
Known gaps: no fresh test/build/runtime execution in this documentation-only subphase.
