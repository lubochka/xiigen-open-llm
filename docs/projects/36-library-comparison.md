# 36.LibraryComparison

Documentation status: D36 documented - parent review passed.

## 1. A short map for Luba

`36.LibraryComparison` is a small console runner for comparing already existing helper components on several external .NET projects. It does not train a model and does not connect to the product runtime system: it takes hardcoded paths `C:\Projects\...`, reads `.cs` files, calls `StackDetector.Detect(string)`, `RouteClassifier.Classify(string)` and `RoleBasedTaskDecomposer.Decompose(string)`, and then prints a comparison and benchmark-like lines to the console.

The main use of the project is historical evidence tooling: to look quickly at how deterministic helpers behave on real libraries. The main boundary is that the console output here is not a readiness gate, is not a checkpoint, is not a `ILearningMachine` lifecycle and does not prove the quality of a trained semantic reasoning model.

## 2. UML / the data flow

```mermaid
classDiagram
    class Program {
        hard-coded project roots
        foreach project
        print comparison evidence
    }
    class ExternalProjectRoots {
        GenieDynamicServer
        genietasks
        bizguid-server
    }
    class FileEnumerator {
        Directory.GetFiles
        exclude obj/bin
    }
    class StackDetector {
        Detect(sourceText)
    }
    class RouteClassifier {
        Classify(query)
    }
    class RoleBasedTaskDecomposer {
        Decompose(query)
    }
    class ConsoleEvidence {
        file counts
        ratios
        labels
        sub-task list
    }

    Program --> ExternalProjectRoots : fixed roots + sample queries
    Program --> FileEnumerator : root path
    FileEnumerator --> StackDetector : raw C# source text
    Program --> StackDetector : lower-case baseline text
    Program --> RouteClassifier : representative query
    Program --> RoleBasedTaskDecomposer : representative query
    StackDetector --> ConsoleEvidence : language counts + ratio
    RouteClassifier --> ConsoleEvidence : label + confidence
    RoleBasedTaskDecomposer --> ConsoleEvidence : sub-task count + roles

    note for Program "FULL BUT HISTORICAL\nOne top-level console script.\nNo CLI parameters and no runtime host."
    note for ExternalProjectRoots "HARDCODED\nThree external paths and three queries.\nIf there is no folder, the runner simply sees 0 files."
    note for FileEnumerator "FULL\nReads .cs recursively,\nexcludes obj/bin by the path string."
    note for StackDetector "DETERMINISTIC HELPER\nCounts markers in raw source.\nNot a trainable detector."
    note for RouteClassifier "DETERMINISTIC HELPER\nDelegates to the keyword classifier.\nNot a semantic trained router."
    note for RoleBasedTaskDecomposer "DETERMINISTIC HELPER\nCuts a task by the roles of words.\nNot a trained planner."
    note for ConsoleEvidence "EVIDENCE ONLY\nPrinting to the console is not\nproduct/model readiness."
```

| Node | What it does | Status | Where it lives |
|---|---|---|---|
| `Program` | Top-level console script: sets the projects, creates helpers, launches the comparison loop. | Full historical runner utility | `36.LibraryComparison/Program.cs` |
| `ExternalProjectRoots` | Hardcoded external paths and query strings for the comparison. | Hardcoded evidence input | `36.LibraryComparison/Program.cs` |
| `FileEnumerator` | Reads `.cs` files from an external folder and skips `obj`/`bin`. | Full local branch | `36.LibraryComparison/Program.cs` |
| `StackDetector` | Determines the language by marker counts in the source text. | Deterministic helper | `21.AgentInfrastructure/Indexing/StackDetector.cs` |
| `RouteClassifier` | Classifies a query through the keyword classifier of the semantic compiler. | Deterministic helper | `22.AgentAlgorithms/Routing/RouteClassifier.cs` |
| `RoleBasedTaskDecomposer` | Splits a query into subtasks by simple word roles and boundaries. | Deterministic helper | `22.AgentAlgorithms/Tasks/RoleBasedTaskDecomposer.cs` |
| `ConsoleEvidence` | Prints the file count, ratio, label, confidence, sub-task summary. | Evidence only | `36.LibraryComparison/Program.cs` |

### 2.1 Simulations over the UML links

| Connection | Example input | Simulation of the branch | Expected result | What must not be taken for the result |
|---|---|---|---|---|
| `Program -> ExternalProjectRoots` | Launch of the exe without arguments | `Program.cs` takes three tuples: root, name, query. | The loop receives `GenieDynamicServer`, `genietasks`, `bizguid-server`. | This is not a configurable benchmark harness and not a coverage of all of Luba's projects. |
| `Program -> FileEnumerator` | `root="C:\Projects\GenieDynamicServer"` | If the folder exists, `Directory.GetFiles(..., "*.cs", AllDirectories)` reads the list; otherwise it returns an empty array. | `csFiles.Length` is printed to the console. | Zero files do not prove that the project is empty; possibly the path is absent on the machine. |
| `FileEnumerator -> StackDetector` | One `.cs` file with `Task<`, `namespace`, `using` | The runner reads the raw text and calls `Detect(src)`. | The `CSharp` counter grows if the detector is successful. | This is not accuracy on a labelled dataset; this is marker voting on the files found. |
| `Program -> StackDetector` | The same file after `ToLowerInvariant()` | The runner specially spoils the case and calls the detector again for a baseline. | `baselineCs` shows how much CSharp stayed after lower-case normalization. | This is not a new model and not a proof of a universal normalization; this is a local demonstration of the sensitivity of the markers. |
| `Program -> RouteClassifier` | `query="fix exception in Excel converter service"` | The query is passed into `Classify(string)`, the classifier normalizes the tokens and calls the keyword route. | The label and confidence are printed to the console. | Confidence 0.95 is not a trained semantic confidence; this is a deterministic wrapper score. |
| `Program -> RoleBasedTaskDecomposer` | `query="design the task lifecycle flow with authentication"` | The query is passed into `Decompose(string)`, where words receive roles and possible split indices. | The number of subtasks and the roles are printed to the console. | The subtasks are not an agent plan of a production orchestrator. |
| `Helpers -> ConsoleEvidence` | Any successful helper result | The runner forms the lines `StackDetector`, `RouteClassifier`, `TaskDecomposer`. | A person sees comparison/evidence in the console. | A console output/log is not product readiness, model readiness or a phase done. |

## 3. Algorithms without code

### 3.1 Choosing the external projects for the comparison

Analogy: this is a notebook with three addresses written down in advance. The runner does not ask the user where to go; it goes only by these addresses.

| Field | Value |
|---|---|
| Class/module | top-level `Program` |
| Method/function | top-level statements in `Program.cs` |
| Parameters | There are no CLI parameters; the array `projects` contains `(root, name, query)` |
| Input | Launch of the console project |
| Output | Three iterations of the comparison loop or empty file counts if there are no external folders |
| Status | Full, hardcoded, historical |

Steps:
1. The array `projects` is created.
2. For every element the `root`, the human-readable `name` and the representative `query` are taken.
3. All following helpers use these values.

Branches:

| Branch | Example input | Why it is chosen | Expected result | QA |
|---|---|---|---|---|
| There is an external folder | `C:\Projects\bizguid-server` exists | `Directory.Exists(root)` true | The runner reads `.cs` files. | Documented by source; the runtime was not launched. |
| There is no external folder | the path is absent on the machine | `Directory.Exists(root)` false | `csFiles=[]`, the ratios will be 0. | An honest runtime gap: the doc phase does not check local external folders. |

What it does NOT do: it does not accept a path from the user, does not build a reproducible benchmark dataset, does not save a report.

### 3.2 Enumerating the `.cs` files

Analogy: this is a cleaner who looks only at the working rooms and skips the rubbish folders `obj` and `bin`.

| Field | Value |
|---|---|
| Class/module | top-level `Program` |
| Method/function | ternary branch around `Directory.GetFiles(root, "*.cs", SearchOption.AllDirectories)` |
| Parameters | `root:string`, search pattern `"*.cs"`, `SearchOption.AllDirectories` |
| Input | The path to an external .NET project |
| Output | `string[] csFiles` |
| Status | Full local branch |

Steps:
1. Checks that `root` exists.
2. If there is a path, receives all `.cs` files recursively.
3. Filters out paths that contain `obj` or `bin`.
4. If the path is absent, returns an empty array.

What it does NOT do: it does not read `.csproj`, does not check the solution graph, does not exclude generated files by complex rules.

### 3.3 Checking `StackDetector` on the raw source and a lower-case baseline

Analogy: the detector resembles a person who recognizes a language by characteristic words. If all letters are made small in advance, some C# signs are lost.

| Field | Value |
|---|---|
| Class | `StackDetector` |
| Method | `Detect(string sourceText)` |
| Parameters | `sourceText`: the full text of one file |
| Input | Raw `.cs` text, then a lower-case copy |
| Output | `OperationResult<StackInfo>` with `Language` |
| Status | Deterministic helper |

The steps of the current runner:
1. For every file reads the raw source through `File.ReadAllText(f)`.
2. Calls `stackDetector.Detect(src)`.
3. If the result is successful, increases the counter of the language.
4. Separately reads the same file as `ToLowerInvariant()`.
5. Calls `Detect` again to show the baseline after the normalization.
6. Prints `csRatio`, `baseRatio` and the difference.

Branches:

| Branch | Example input | Why it is chosen | Expected result | QA |
|---|---|---|---|---|
| Raw C# markers | `namespace X { Task<int> Run(); }` | `Task<`, `namespace`, `using` give a CSharp score | `StackLanguage.CSharp` | `AgentInfrastructureTests` contains the tests `StackDetector_*`. |
| Lower-case baseline | `task<int>` instead of `Task<int>` | Some markers are case-sensitive | The CSharp score can fall | `AutonomousLearningTests` and `AgentInfrastructureTests` cover the rule "before the normalization". |
| Empty/no markers | an empty text or an irrelevant text | All scores equal 0 | `StackLanguage.Unknown` | `StackDetector_Unknown_EmptySource`. |

What it does NOT do: this is not a trained language detector, not an accuracy benchmark on a labelled sample and not a proof of quality on all languages.

### 3.4 Classifying the representative query

Analogy: this is a sorter of incoming notes by keywords. It does not understand a task like a person; it calls the keyword classifier and puts a conditional confidence.

| Field | Value |
|---|---|
| Class | `RouteClassifier` |
| Method | `Classify(string semanticTokens)` |
| Parameters | `semanticTokens`: for example `"fix exception in Excel converter service"` |
| Input | The representative query from the hardcoded project tuple |
| Output | `OperationResult<DomainClassification>`: `Label`, `Confidence`, `Evidence` |
| Status | Deterministic helper |

Steps:
1. An empty input returns the fail `EMPTY`.
2. A non-empty input is split into tokens, the tokens are converted to lowercase and cleaned of punctuation.
3. The label is taken from `SemanticCompiler29.RouteClassifier.ClassifyByKeywords`.
4. The confidence equals `0.95` if the label is not `UNKNOWN`, otherwise `0.2`.
5. The runner prints the query, label and confidence.

What it does NOT do: it does not use a trained semantic router model, does not save the routing decision, does not prove the quality on a real corpus.

### 3.5 Decomposing the query into subtasks

Analogy: this is an editor who looks for the place in a sentence where one job ended and another began. They look at verbs, nouns and conjunctions and not at a trained model.

| Field | Value |
|---|---|
| Class | `RoleBasedTaskDecomposer` |
| Method | `Decompose(string taskDescription)` |
| Parameters | `taskDescription`: for example `"design the task lifecycle flow with authentication"` |
| Input | Representative query |
| Output | `OperationResult<IReadOnlyList<SubTask>>` |
| Status | Deterministic helper |

Steps:
1. An empty string returns the fail `EMPTY_TASK`.
2. A non-empty string is split into words.
3. Every word receives a role through `TagWord`.
4. The hard-split words `then`, `also`, `additionally` always give a boundary.
5. The conjunction `and/or/but/nor` gives a boundary only if both sides resemble full tasks and the leading verbs differ.
6. If there are no split indices, one subtask with the role `InferRole` is returned.
7. If there are split indices, the runner prints the number of subtasks and shortened descriptions.

What it does NOT do: it does not create an agent plan, does not call `AgentOrchestrator`, is not a trainable planner.

## 4. Where the logic sits in the code

| Logic | File | Why this place matters | What it proves | What it does not prove |
|---|---|---|---|---|
| Hardcoded project inputs | `36.LibraryComparison/Program.cs:7-12` | Shows that the runner accepts no CLI args. | Three fixed root/query. | Not a benchmark suite. |
| Helper construction | `36.LibraryComparison/Program.cs:14-16` | Shows a direct creation of concrete helpers. | No dependency injection or host runtime. | Not product orchestration. |
| File enumeration | `36.LibraryComparison/Program.cs:26-30` | Shows the `.cs` scan and the `obj/bin` filter. | What exactly gets into the comparison. | Not a clean corpus. |
| Stack detection call | `36.LibraryComparison/Program.cs:38-45` | Shows raw file text to the detector. | Detect is called before the baseline normalization. | Not trained detection. |
| Route classification | `22.AgentAlgorithms/Routing/RouteClassifier.cs:16-29` | Explains label/confidence. | Keyword classifier wrapper. | Not semantic model confidence. |
| Task decomposition | `22.AgentAlgorithms/Tasks/RoleBasedTaskDecomposer.cs:49-65` | Shows the empty branch and the hard split. | Rule-based split path. | Not a learned planner. |
| Project references | `36.LibraryComparison/LibraryComparison.csproj:10-13` | Shows the dependency boundary. | Uses projects 21 and 22. | Not a separate production library. |

## 5. Short code quotes

`36.LibraryComparison/Program.cs:7-12`

```csharp
var projects = new[]
{
    (@"C:\Projects\GenieDynamicServer", "GenieDynamicServer", "fix exception in Excel converter service"),
    (@"C:\Projects\genietasks\A1ProjectManagement", "genietasks", "design the task lifecycle flow with authentication"),
    (@"C:\Projects\bizguid-server", "bizguid-server", "how does the Excel converter work"),
};
```

Why it matters: this proves a hardcoded input. The runner does not receive paths from the CLI and does not build a portable benchmark set.

`36.LibraryComparison/Program.cs:14-16`

```csharp
var stackDetector   = new StackDetector();
var routeClassifier = new RouteClassifier();
var taskDecomposer  = new RoleBasedTaskDecomposer();
```

Why it matters: concrete helpers from neighbouring projects are created. This is an ordinary console comparison path and not a host-managed runtime composition.

`36.LibraryComparison/Program.cs:26-30`

```csharp
    var csFiles = Directory.Exists(root)
        ? Directory.GetFiles(root, "*.cs", SearchOption.AllDirectories)
                   .Where(f => !f.Contains("obj") && !f.Contains("bin"))
                   .ToArray()
        : [];
```

Why it matters: it is visible here which files get into the check. If an external path is absent, the runner honestly works with an empty array; it does not fail and does not prove the state of the external project.

`36.LibraryComparison/Program.cs:38-45`

```csharp
    foreach (var f in csFiles)
    {
        try
        {
            string src = File.ReadAllText(f);
            var r = stackDetector.Detect(src);
            if (r.IsSuccess)
                stackCounts[r.Value!.Language.ToString()]++;
```

Why it matters: this is the raw-source branch `StackDetector`. The input is the text of one file; the output is an increase of the counter of the language. This is not a trained detector and not a held-out metric.

`21.AgentInfrastructure/Indexing/StackDetector.cs:26-39`

```csharp
    public OperationResult<StackInfo> Detect(string sourceText)
    {
        int csScore = CSharpMarkers.Count(m => sourceText.Contains(m));
        int tsScore = TypeScriptMarkers.Count(m => sourceText.Contains(m));
        int pyScore = PythonMarkers.Count(m => sourceText.Contains(m));

        if (csScore == 0 && tsScore == 0 && pyScore == 0)
            return OperationResult<StackInfo>.Ok(new StackInfo(StackLanguage.Unknown, []));

        var language = (csScore >= tsScore && csScore >= pyScore) ? StackLanguage.CSharp
                     : (tsScore >= pyScore)                       ? StackLanguage.TypeScript
                     :                                              StackLanguage.Python;

        return OperationResult<StackInfo>.Ok(new StackInfo(language, []));
```

Why it matters: the detector is a marker-count algorithm. It chooses the maximum score and is neither a trained model nor a semantic parser.

`22.AgentAlgorithms/Routing/RouteClassifier.cs:16-29`

```csharp
    public OperationResult<DomainClassification> Classify(string semanticTokens)
    {
        if (string.IsNullOrWhiteSpace(semanticTokens))
            return OperationResult<DomainClassification>.Fail("Empty input.", "EMPTY");

        var tokens = semanticTokens.Split(' ', StringSplitOptions.RemoveEmptyEntries)
                                   .Select(t => t.ToLowerInvariant().Trim('.', ',', '?', '!'))
                                   .ToArray();

        var label = SemanticCompiler29.RouteClassifier.ClassifyByKeywords(semanticTokens);
        var confidence = tokens.Length > 0 && label != SemanticCompiler29.Domain.UNKNOWN ? 0.95 : 0.2;

        return OperationResult<DomainClassification>.Ok(
            new DomainClassification(label, confidence, tokens));
```

Why it matters: the confidence here is conditional and deterministic. It is not a trained semantic quality score.

`22.AgentAlgorithms/Tasks/RoleBasedTaskDecomposer.cs:49-65`

```csharp
    public OperationResult<IReadOnlyList<SubTask>> Decompose(string taskDescription)
    {
        if (string.IsNullOrWhiteSpace(taskDescription))
            return OperationResult<IReadOnlyList<SubTask>>.Fail("Task description is empty.", "EMPTY_TASK");

        var words = taskDescription.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var roles = words.Select(TagWord).ToArray();

        var splitIndices = new List<int>();
        for (int i = 0; i < words.Length; i++)
        {
            // Hard-split words always mark a boundary
            if (_hardSplits.Contains(Normalize(words[i])))
            {
                splitIndices.Add(i);
                continue;
            }
```

Why it matters: the decomposer begins with rule-based role tagging and hard-split words. This is not a DPO-trained planner and not an agent orchestrator.

`36.LibraryComparison/LibraryComparison.csproj:10-13`

```xml
  <ItemGroup>
    <ProjectReference Include="..\21.AgentInfrastructure\AgentInfrastructure.csproj" />
    <ProjectReference Include="..\22.AgentAlgorithms\AgentAlgorithms.csproj" />
  </ItemGroup>
```

Why it matters: D36 is a thin console over already existing helpers from 21 and 22 and not a separate ML library.

## 6. Test, e2e and QA mapping

The tests were found and mapped over the helpers but were not launched in this documentation subphase. There is no direct test of `36.LibraryComparison` as a console application in the anchors found.

| Behaviour | Level of the check | Current evidence | Status | Next work order if there is a gap |
|---|---|---|---|---|
| `StackDetector.Detect(string)` raw source before the normalization | unit/regression | `Tests/AgentInfrastructureTests.cs` contains `StackDetector_*`; `Tests/AutonomousLearningTests.cs` contains a check of the preprocessing order. | covered by existing tests, not run now | Not needed for the documentation; a runtime run separately if evidence is needed. |
| `RouteClassifier.Classify(string)` | unit/regression | `Tests/AgentAlgorithmsTests.cs` contains `RouteClassifier_*`. | covered by existing tests, not run now | None. |
| `RoleBasedTaskDecomposer.Decompose(string)` | unit/regression | `Tests/AgentAlgorithmsTests.cs` contains decomposition, false conjunction and boundary weight tests. | covered by existing tests, not run now | None. |
| D36 console loop over external roots | manual/runtime gap | Source shows loop; no direct test found for `36.LibraryComparison`. | gap honestly recorded | Add focused console-runner test only if D36 becomes active tooling. |
| Console output as evidence | documentation/static | Source prints comparison lines only. | not product evidence | Do not use as readiness gate. |

## 7. The status of the components

| Component | File | Status | What really works now |
|---|---|---|---|
| `Program` | `36.LibraryComparison/Program.cs` | Legacy/comparison runner | Top-level console loop, hardcoded roots, helper calls, console prints. |
| `LibraryComparison.csproj` | `36.LibraryComparison/LibraryComparison.csproj` | Full project wiring | `Exe` on `net9.0`, references 21 and 22. |
| `StackDetector` | `21.AgentInfrastructure/Indexing/StackDetector.cs` | Deterministic helper | `Detect(string sourceText)` counts markers and returns `StackInfo`. |
| `RouteClassifier` | `22.AgentAlgorithms/Routing/RouteClassifier.cs` | Deterministic helper | `Classify(string semanticTokens)` wraps keyword domain classifier. |
| `RoleBasedTaskDecomposer` | `22.AgentAlgorithms/Tasks/RoleBasedTaskDecomposer.cs` | Deterministic helper | `Decompose(string taskDescription)` uses roles, hard splits, conjunction boundary rules. |
| Console evidence | `36.LibraryComparison/Program.cs` | Evidence only | Prints counts, ratios, labels, confidence and sub-task summaries; no persisted report. |

## 8. Anti-false-done and anti-determinism

- `36.LibraryComparison` - historical/comparison/evidence tooling, not product runtime.
- Console output, logs, copied numbers or comparison prints are not product readiness, not model readiness and not phase completion proof.
- `StackDetector`, `RouteClassifier` and `RoleBasedTaskDecomposer` are deterministic/helper calls unless a separate source-backed trained lifecycle proves otherwise.
- D36 is not an `ILearningMachine`, has no checkpoint, manifest, locator, export/import, fresh-load or continue-training path.
- Hard-coded external roots mean results depend on local machine state; missing folders or changed external repos change the output.
- No `dotnet test`, build, runtime smoke or training was run in this documentation phase.

Documentation status: D36 documented - parent review passed.
Last verified against source: 2026-06-08.
Known gaps: no direct D36 console-runner test found; no runtime execution in this documentation-only subphase.
