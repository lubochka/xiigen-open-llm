# 13.CodeOptimizer — implementation documentation

Status D4A: parent review passed. Tests, the build and a runtime smoke were not launched in this documentation subphase.

## 1. What this is in human language

`13.CodeOptimizer` is now a static analyzer of C# code on the basis of Roslyn. It reads the source text, builds `SyntaxTree` and `SemanticModel`, launches a set of deterministic passes and returns a list of suggestions: fold a constant, replace a multiplication by a power of two with a shift, mark unreachable code, hint at a common subexpression or a loop optimization.

Important: this is not a trained model, not `ILearningMachine`, not a semantic intelligence on code and not an automatic rewriter of a project. The current `OptimizationPipeline` analyses and reports suggestions. There is a separate writing path in `FileSystemCodeAccess.WriteOptimized`, but the pipeline itself does not call it, therefore the presence of a suggestion does not prove that the optimization was applied to the file.

The work order mentions the DTO `CodeIssue`, `OptimizationSuggestion` and the fields severity/category/status. There are no such types and separate fields in the current code: the actual data model is called `OptimizationFinding`, `OptimizationReport`, `OptimizationContext`. Therefore what is documented below is exactly the implemented contract and not the planned name.

## 2. UML for draw.io

```mermaid
flowchart LR
    caller["Consumer / test"] --> pipeline["OptimizationPipeline"]
    pipeline --> reader["ICodeReader / FileSystemCodeAccess"]
    pipeline --> roslyn["Roslyn SyntaxTree + SemanticModel"]
    pipeline --> passes["IOptimizationPass.Execute(...)"]
    passes --> cf["ConstantFolder"]
    passes --> sr["StrengthReducer"]
    passes --> dc["DeadCodeEliminator"]
    passes --> cse["CommonSubexpressionEliminator"]
    passes --> lo["LoopOptimizer"]
    passes --> finding["OptimizationFinding[]"]
    finding --> report["OptimizationReport"]
    report --> reporter["IOptimizationReporter"]
    writer["ICodeWriter.WriteOptimized"] -. "a separate contract; the pipeline does not call it" .-> disk["File on disk"]
```

## 3. Simulations of the connections

| Connection | Example input | What happens | Expected result | What must not be claimed |
|---|---|---|---|---|
| `OptimizationPipeline` -> `ICodeReader` | `AnalyzeFile("a.cs", context)` | The pipeline calls `ReadSource`; on a read error returns `MapError<OptimizationReport>()`. | For an absent file the result is unsuccessful with an error message. | This is not a check of the quality of optimizations and not a runtime run of the project. |
| `OptimizationPipeline` -> Roslyn | `class C { void M(){ int x = 2 + 2; } }` | The pipeline parses the text, creates a compilation and a semantic model. | The passes receive a single `SyntaxTree` and `SemanticModel`. | A successful parse does not prove that the code compiles in the whole project context. |
| `IOptimizationPass.Execute` -> `OptimizationFinding` | `int x = 2 + 2;` | `ConstantFolder` checks a literal binary expression and receives the constant value. | A finding with the replacement `4` and the confidence `0.95`. | This is a suggestion and not a changed source file. |
| `LoopOptimizer` -> `OptimizationReport` | `for (... i < items.Count; ...)` | The pass adds a finding about caching `Count`. | The report has a line with `Loop Invariant`. | This is not a proof of a speed-up without benchmark/runtime evidence. |
| `OptimizationReport` -> `IOptimizationReporter` | the gathered findings | The pipeline calls `ReportFileSummary(report)`. | The reporter receives the file, the findings, the parse status and the duration. | A report is not equal to an applied optimization and does not replace QA. |
| `ICodeWriter` -> disk | `WriteOptimized(path, code, overwrite:false)` | The contract can write the text if the file does not exist or an overwrite is permitted. | The file can be written by a separate call. | The pipeline `AnalyzeSource/AnalyzeFile/AnalyzeDirectory` does not call the writer itself. |

## 4. Algorithms without code in plain language

### Algorithm A: the result model and the DTO

- Where the logic is: `13.CodeOptimizer/Core/Types.cs`.
- Classes and parameters: `OperationResult<T>` stores `IsSuccess`, `Value`, `ErrorMessage`; `OptimizationFinding` stores the type of the suggestion, the path, the line, the source code, the replacement, the explanation and the confidence; `OptimizationReport` stores the file path, the list of findings, the analysis time, the parse status and the parse errors; `OptimizationContext` switches the passes on/off and sets `MinimumConfidenceThreshold`.
- Input: the result of an operation, a finding from a pass or the analysis context.
- Output: a typed envelope or a report DTO.
- Current behaviour: errors are passed through `OperationResult.Failure` and `MapError`; findings are filtered by the passes by confidence; the report sorts the findings by line in the pipeline.
- What it does not do: there is no `CodeIssue`, no `OptimizationSuggestion`, no separate `severity`, `category`, `status` fields.

`13.CodeOptimizer/Core/Types.cs:23-32`

```csharp
public sealed record OptimizationFinding
{
    public required string OptimizationType          { get; init; }
    public required string FilePath                  { get; init; }
    public required int    LineNumber                { get; init; }
    public required string OriginalCode              { get; init; }
    public          string? SuggestedReplacement     { get; init; }
    public required string HumanReadableExplanation  { get; init; }
    public required double ConfidenceScore           { get; init; }
}
```

Why it matters: this is the actual DTO of an optimization suggestion. It explains that there are a confidence and a replacement but no severity/category/status.

### Algorithm B: the Fabric contracts of reading, writing and reporting

- Where the logic is: `13.CodeOptimizer/Fabric/Interfaces.cs` and `13.CodeOptimizer/Fabric/FileSystemCodeAccess.cs`.
- Methods and parameters: `ICodeReader.ReadSource(string path)`, `ICodeReader.ListSourceFiles(string directoryPath)`, `ICodeWriter.WriteOptimized(string path, string optimizedCode, bool overwrite)`, `IOptimizationReporter.ReportFinding(OptimizationFinding finding)`, `ReportFileSummary(OptimizationReport report)`.
- Input: a file/folder path, the optimized text, finding/report.
- Output: `OperationResult<string>`, `OperationResult<IReadOnlyList<string>>`, `OperationResult<bool>` or a side effect in the reporter.
- Current behaviour: the file implementation reads UTF-8, recursively looks for `*.cs`, excludes `bin/obj`, can write a file with a guard on overwrite.
- What it does not do: the reporter interface itself saves nothing; the writer is not called by the pipeline automatically.

`13.CodeOptimizer/Fabric/Interfaces.cs:3-18`

```csharp
public interface ICodeReader
{
    OperationResult<string>                  ReadSource(string path);
    OperationResult<IReadOnlyList<string>>   ListSourceFiles(string directoryPath);
}

public interface ICodeWriter
{
    OperationResult<bool> WriteOptimized(string path, string optimizedCode, bool overwrite);
}

public interface IOptimizationReporter
{
    void ReportFinding(OptimizationFinding finding);
    void ReportFileSummary(OptimizationReport report);
}
```

Why it matters: this is the input/output boundary. It shows that analysis and writing are separated.

### Algorithm C: the contract of an optimization pass

- Where the logic is: `13.CodeOptimizer/Passes/IOptimizationPass.cs`.
- The actual method: `Execute(SyntaxTree syntaxTree, SemanticModel semanticModel, string filePath, OptimizationContext context)`.
- Input: Roslyn tree/model, the file path and the context of flags.
- Output: `OperationResult<IReadOnlyList<OptimizationFinding>>`.
- Current behaviour: every pass itself decides whether it is switched on by the context flag, gathers findings and filters by `MinimumConfidenceThreshold`.
- What it does not do: there is no `Analyze(string sourceCode, OptimizationContext context)` on `IOptimizationPass` in the current code; the source text turns into Roslyn objects in `OptimizationPipeline`.

`13.CodeOptimizer/Passes/IOptimizationPass.cs:5-14`

```csharp
public interface IOptimizationPass
{
    string PassName { get; }

    OperationResult<IReadOnlyList<OptimizationFinding>> Execute(
        SyntaxTree         syntaxTree,
        SemanticModel      semanticModel,
        string             filePath,
        OptimizationContext context);
}
```

Why it matters: this is the exact signature by which all passes are connected to the pipeline.

### Algorithm D: `ConstantFolder.Execute`

- Where the logic is: `13.CodeOptimizer/Passes/ConstantFolder.cs`.
- Method: `Execute(SyntaxTree syntaxTree, SemanticModel semanticModel, string filePath, OptimizationContext context)`.
- Input: C# syntax tree/model, file path, context.
- Output: a list of `OptimizationFinding`.
- Steps: if `EnableConstantFolding=false`, return an empty list; go over `BinaryExpressionSyntax`; accept only expressions where both sides are literals; ask Roslyn `GetConstantValue`; if the replacement differs from the source, add a finding with the confidence `0.95`; at the end filter by the threshold.
- What it does not do: it does not compute expressions with variables, does not rewrite the file.

`13.CodeOptimizer/Passes/ConstantFolder.cs:24-40`

```csharp
foreach (var binary in root.DescendantNodes().OfType<BinaryExpressionSyntax>())
{
    // Only flag expressions where both sides are literals (not variables)
    if (binary.Left  is not LiteralExpressionSyntax) continue;
    if (binary.Right is not LiteralExpressionSyntax) continue;

    var cv = semanticModel.GetConstantValue(binary);
    if (!cv.HasValue) continue;

    int    line        = binary.GetLocation().GetLineSpan().StartLinePosition.Line + 1;
    string original    = binary.ToString().Trim();
    string resultStr   = cv.Value?.ToString() ?? "null";
    string suggestion  = cv.Value is string ? $"\"{resultStr}\"" : resultStr;

    if (suggestion == original) continue;
```

Why it matters: the quote shows the actual boundary of the algorithm: only literals and the Roslyn constant value.

### Algorithm E: `StrengthReducer.Execute`

- Where the logic is: `13.CodeOptimizer/Passes/StrengthReducer.cs`.
- Method: `Execute(SyntaxTree syntaxTree, SemanticModel semanticModel, string filePath, OptimizationContext context)`.
- Input/output: the same contract `IOptimizationPass`.
- Steps: if the pass is switched off, return empty; find multiplications; take the constant value of the right part; accept only `int/long` from the dictionary of powers of two `2..1024`; suggest `(left << shift)` with the confidence `0.80`; filter by the threshold.
- What it does not do: it does not check overflow, signed/unsigned nuances and does not prove a speed-up on a concrete runtime.

`13.CodeOptimizer/Passes/StrengthReducer.cs:33-48`

```csharp
var rcv = semanticModel.GetConstantValue(mult.Right);
if (!rcv.HasValue) continue;

long? multiplier = rcv.Value switch
{
    int  i => i,
    long l => l,
    _      => null
};
if (multiplier is null || !PowTwoShift.TryGetValue(multiplier.Value, out int shift))
    continue;

int    line       = mult.GetLocation().GetLineSpan().StartLinePosition.Line + 1;
string left       = mult.Left.ToString().Trim();
string original   = mult.ToString().Trim();
string suggestion = $"({left} << {shift})";
```

Why it matters: this proves a deterministic math pattern and not a trained optimization.

### Algorithm F: `DeadCodeEliminator.Execute`

- Where the logic is: `13.CodeOptimizer/Passes/DeadCodeEliminator.cs`.
- Method: `Execute(SyntaxTree syntaxTree, SemanticModel semanticModel, string filePath, OptimizationContext context)`.
- Input/output: Roslyn tree/model -> findings.
- Steps: if switched off, return empty; in every block mark a statement after `return/throw/break/continue` as unreachable, except a local function; then try Roslyn DataFlow and find assignments that are written inside but not read inside/outside; complex control-flow cases are silently skipped through `catch`.
- What it does not do: it is not a full compiler DCE and does not delete code.

`13.CodeOptimizer/Passes/DeadCodeEliminator.cs:29-52`

```csharp
foreach (var block in root.DescendantNodes().OfType<BlockSyntax>())
{
    bool afterJump = false;
    foreach (var stmt in block.Statements)
    {
        if (afterJump && stmt is not LocalFunctionStatementSyntax)
        {
            int line = stmt.GetLocation().GetLineSpan().StartLinePosition.Line + 1;
            findings.Add(new OptimizationFinding
            {
                OptimizationType         = "Dead Code — unreachable after jump",
                FilePath                 = filePath,
                LineNumber               = line,
                OriginalCode             = Truncate(stmt.ToString().Trim()),
                SuggestedReplacement     = null,
                HumanReadableExplanation = $"Line {line} is unreachable (follows return/throw/break/continue).",
                ConfidenceScore          = 0.92
            });
        }

        afterJump = stmt is ReturnStatementSyntax
                 || stmt is ThrowStatementSyntax
                 || stmt is BreakStatementSyntax
                 || stmt is ContinueStatementSyntax;
```

Why it matters: it is visible here that the first dead-code branch is simple and syntactic.

### Algorithm G: `CommonSubexpressionEliminator.Execute`

- Where the logic is: `13.CodeOptimizer/Passes/CommonSubexpressionEliminator.cs`.
- Method: `Execute(SyntaxTree syntaxTree, SemanticModel semanticModel, string filePath, OptimizationContext context)`.
- Input/output: Roslyn tree/model -> findings.
- Steps: if switched off, return empty; inside every method gather candidate expressions of the types invocation/binary/member access; exclude literals and identifiers; normalize the text; if the same key is met two or more times, suggest a local variable; the confidence is `0.65`.
- An important branch: with the default threshold `0.7` CSE is usually filtered out; the test lowers the threshold to `0.5`.
- What it does not do: it does not perform a real global value numbering with alias/effect analysis.

`13.CodeOptimizer/Passes/CommonSubexpressionEliminator.cs:23-47`

```csharp
foreach (var method in root.DescendantNodes().OfType<MethodDeclarationSyntax>())
{
    var seen = new Dictionary<string, List<int>>();

    var candidates = method.DescendantNodes().OfType<ExpressionSyntax>()
        .Where(e => e is InvocationExpressionSyntax
                  || e is BinaryExpressionSyntax
                  || e is MemberAccessExpressionSyntax)
        .Where(e => e is not LiteralExpressionSyntax)
        .Where(e => e is not IdentifierNameSyntax);

    foreach (var expr in candidates)
    {
        string key  = Normalize(expr.ToString());
        int    line = expr.GetLocation().GetLineSpan().StartLinePosition.Line + 1;
        if (!seen.ContainsKey(key)) seen[key] = [];
        seen[key].Add(line);
    }

    foreach (var (key, lines) in seen)
    {
        if (lines.Count < 2) continue;
        string varName = MakeVarName(key);
        findings.Add(new OptimizationFinding
```

Why it matters: the algorithm is text-normalized and simplified; this must not be hidden.

### Algorithm H: `LoopOptimizer.Execute`

- Where the logic is: `13.CodeOptimizer/Passes/LoopOptimizer.cs`.
- Method: `Execute(SyntaxTree syntaxTree, SemanticModel semanticModel, string filePath, OptimizationContext context)`.
- Input/output: Roslyn tree/model -> findings.
- Steps: if switched off, return empty; for `for` look for `.Count`/`.Length` in the condition; for `for/while/foreach` look for a no-arg invocation in the body that does not use loop vars; add suggestions with the confidence `0.85` or `0.70`.
- What it does not do: it does not prove that a call without arguments is pure; this is a hint for a review, not an automatic LICM.

`13.CodeOptimizer/Passes/LoopOptimizer.cs:41-63`

```csharp
private static void FindCountInCondition(
    ForStatementSyntax forLoop, string filePath,
    List<OptimizationFinding> findings)
{
    if (forLoop.Condition is null) return;

    foreach (var ma in forLoop.Condition.DescendantNodesAndSelf()
        .OfType<MemberAccessExpressionSyntax>()
        .Where(m => m.Name.Identifier.Text is "Count" or "Length"))
    {
        int    line     = forLoop.GetLocation().GetLineSpan().StartLinePosition.Line + 1;
        string original = ma.ToString().Trim();
        findings.Add(new OptimizationFinding
        {
            OptimizationType         = "Loop Invariant — Count/Length in loop condition",
            FilePath                 = filePath,
            LineNumber               = line,
            OriginalCode             = $"i < {original}",
            SuggestedReplacement     = $"int count = {original};\n// use 'count' in for condition",
            HumanReadableExplanation =
                $"'{original}' is re-evaluated on every iteration. Cache it before the loop.",
            ConfidenceScore          = 0.85
```

Why it matters: the example shows the concrete `.Count/.Length` pattern and that the result is a suggestion.

### Algorithm I: `OptimizationPipeline.AnalyzeSource`, `AnalyzeFile`, `AnalyzeDirectory`

- Where the logic is: `13.CodeOptimizer/Pipeline/OptimizationPipeline.cs`.
- Methods:
  - `AnalyzeSource(string sourceCode, string filePath, OptimizationContext context)` -> `OperationResult<OptimizationReport>`.
  - `AnalyzeFile(string filePath, OptimizationContext context)` -> `OperationResult<OptimizationReport>`.
  - `AnalyzeDirectory(string directoryPath, OptimizationContext context)` -> `OperationResult<IReadOnlyList<OptimizationReport>>`.
- The steps of `AnalyzeSource`: launch a stopwatch; parse the source; create a compilation with basic references; take the semantic model; gather the parse errors; call every pass through `Execute`; add the successful findings; build the report, sorting the findings by line; send the summary to the reporter.
- The error branches: `AnalyzeFile` returns a read error through `MapError`; `AnalyzeDirectory` returns an error of the file list, while errors of separate files are simply not added to the reports; errors of separate passes are not aggregated if `result.IsSuccess=false`.
- What it does not do: it does not launch `dotnet build`, does not apply the writer, does not measure a real speed-up.

`13.CodeOptimizer/Pipeline/OptimizationPipeline.cs:24-62`

```csharp
public OperationResult<OptimizationReport> AnalyzeSource(
    string sourceCode, string filePath, OptimizationContext context)
{
    var sw = Stopwatch.StartNew();

    var syntaxTree  = CSharpSyntaxTree.ParseText(sourceCode);
    var compilation = CSharpCompilation.Create(
        "Analysis",
        [syntaxTree],
        [MetadataReference.CreateFromFile(typeof(object).Assembly.Location),
         MetadataReference.CreateFromFile(typeof(Console).Assembly.Location)]);

    var semanticModel = compilation.GetSemanticModel(syntaxTree);

    var parseErrors = syntaxTree.GetDiagnostics()
        .Where(d => d.Severity == DiagnosticSeverity.Error)
        .Select(d => d.GetMessage())
        .ToList();

    var allFindings = new List<OptimizationFinding>();

    foreach (var pass in _passes)
    {
        var result = pass.Execute(syntaxTree, semanticModel, filePath, context);
        if (result.IsSuccess)
            allFindings.AddRange(result.Value!);
    }

    var report = new OptimizationReport
    {
        FilePath                     = filePath,
        Findings                     = allFindings.OrderBy(f => f.LineNumber).ToList(),
        AnalysisDurationMilliseconds = sw.ElapsedMilliseconds,
        ParsedSuccessfully           = parseErrors.Count == 0,
        ParseErrors                  = parseErrors
    };

    _reporter.ReportFileSummary(report);
    return OperationResult<OptimizationReport>.Success(report);
}
```

Why it matters: the quote proves the real read/pass/reporter flow and the boundaries: this is analysis, not a rewrite.

## 5. QA / test mapping

The tests were read but not launched in this documentation subphase.

| Behaviour | Test coverage | What it proves | What it does not prove |
|---|---|---|---|
| `OperationResult` success/failure/map error | `Tests/CodeOptimizerTests.cs:31-58` | The envelope works as expected. | Does not prove the quality of an optimization. |
| `ConstantFolder` | `Tests/CodeOptimizerTests.cs:64-95` | `2 + 2` is found, `x + 2` is not found, the context flag switches the pass off. | Does not prove all C# constant expression cases. |
| `StrengthReducer` | `Tests/CodeOptimizerTests.cs:101-142` | `x * 4` and `count * 8` give a shift, `* 3` is ignored, the flag switches the pass off. | Does not prove runtime performance and safety for all numeric types. |
| `DeadCodeEliminator` | `Tests/CodeOptimizerTests.cs:148-187` | Unreachable after return is found, normal flow is not marked, the flag switches the pass off. | Does not prove a full compiler DCE. |
| `CommonSubexpressionEliminator` | `Tests/CodeOptimizerTests.cs:193-220` | A repetition of `items.Length` is found with the threshold `0.5`, a single case is ignored. | Does not prove a real semantic GVN. |
| `LoopOptimizer` | `Tests/CodeOptimizerTests.cs:226-266` | `.Count` in a for condition is found, a pre-cached `n` is ignored, the flag switches the pass off. | Does not prove purity/no-side-effects for hoist candidates. |
| Pipeline integration | `Tests/CodeOptimizerTests.cs:272-316` | Several passes are gathered, parse success for valid code, the findings are sorted by line. | Does not prove build/test of the whole project and does not apply changes. |
| File system failures | `Tests/CodeOptimizerTests.cs:322-337` | A missing file/dir return a failure. | Does not prove writing an optimized file through the pipeline. |

## 6. The status of the implementation and the limits

| Area | Status | Honest limit |
|---|---|---|
| DTO/context | Implemented as `OptimizationFinding`, `OptimizationReport`, `OptimizationContext`. | There are no `CodeIssue`, `OptimizationSuggestion`, severity/category/status. |
| Fabric of reading/writing | The interfaces and `FileSystemCodeAccess` are implemented. | Writing is separated from analysis; the pipeline does not apply changes. |
| Pass contract | `IOptimizationPass.Execute(...)` is implemented. | There is no `Analyze(string sourceCode, OptimizationContext context)` at the pass level. |
| Optimization passes | Five static passes are implemented. | These are heuristic suggestions, not proven optimizations. |
| Pipeline | The analysis of source/file/directory is implemented. | Does not launch build/test, does not measure a speedup, does not do a runtime rewrite. |
| Trainable/model status | Not a trainable unit. | It must not be passed off as a trained model or semantic code intelligence. |

## 7. Anti-false-done checks

- The presence of `OptimizationReport` or `state.json`/report/smoke evidence does not prove the quality of the code or a speed-up.
- The presence of a finding does not mean that the file is rewritten; this needs a separate apply/write path and a check of the result.
- The deterministic passes `ConstantFolder`, `StrengthReducer`, `DeadCodeEliminator`, `CommonSubexpressionEliminator`, `LoopOptimizer` must not be hidden as a trained optimizer.
- Parse success in Roslyn is not equal to `dotnet build`.
- A static suggestion is not equal to a product-quality proof; real QA, benchmark or review gates are needed if an improvement of quality/performance is claimed.
