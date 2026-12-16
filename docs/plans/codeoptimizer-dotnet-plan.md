# Project 13 — Code Optimizer
## Solution: LlmFromScratch.sln — A separate subproject plan v1.0

**Project:** llm-mvp-core — subproject 13\
**Language:** C# / .NET 8\
**Constraint:** No external NuGet packages, only Microsoft.CodeAnalysis.CSharp (Roslyn) for parsing C# syntax\
**Purpose of the document:** A step-by-step plan for implementing a set of C# source code optimization algorithms

**This document concerns only the llm-mvp-core project and does not touch XIIGen.**

---

## Principles of writing code in this project

### Principle 1 — Fabric-first (the interface comes first)

Every component that does something with the outside world (reads files, calls analyzers, writes results) must be hidden behind an interface. The code that uses this component knows only about the interface and not about a concrete implementation.

Why: if tomorrow we want to replace the way of reading files or add caching, we change only the implementation behind the interface, while everything that uses the interface goes on working without changes.

```
Right:  ICodeReader → FileSystemCodeReader (a concrete implementation)
Wrong: the Service opens a file directly through File.ReadAllText()
```

### Principle 2 — OperationResult<T> instead of exceptions

Every method that can end with an error returns `OperationResult<T>`, a container that holds either a successful result or a description of the error. Exceptions are used only for situations like "out of memory" and not for business logic.

Why: the calling code always knows that the result has to be checked. Errors are not lost silently.

```csharp
// Right:
public OperationResult<OptimizedCode> Optimize(string sourceCode) { ... }

// Wrong:
public string Optimize(string sourceCode) { throw new Exception("..."); }
```

### Principle 3 — Only dictionaries and records as output data

All data passed between components are simple records or dictionaries. No complex class hierarchies with inheritance.

Why: simple to read, simple to serialize, simple to test.

### Principle 4 — Every line of code is documented in human language

Every field, every method, every parameter has a comment that explains why it is needed and what it does. No abbreviations without an expansion.

### Principle 5 — Idempotency (a repeated launch gives the same result)

Launching the optimizer twice on one file must give the same result as launching it once. No side effects that depend on the order of execution.

---

## Dependencies on other subprojects

```
01 Tokenizer     — no direct dependency, but the tokenizer is used for
                   counting tokens when complexity is estimated
12 Search Engine — no direct dependency, but the search engine can be used
                   to look for similar optimization patterns in the knowledge base

13 Code Optimizer — completely independent, can be started at once
```

---

## Structure of the subproject

```
13.CodeOptimizer/
├── Fabric/
│   ├── ICodeReader.cs              — the interface for reading source code
│   ├── ICodeWriter.cs              — the interface for writing optimized code
│   ├── IOptimizationReporter.cs    — the interface for reporting the improvements found
│   └── FileSystemCodeAccess.cs     — a concrete implementation of reading/writing files
├── Core/
│   ├── OperationResult.cs          — the container of a result (success or error)
│   ├── OptimizationFinding.cs      — a record about one improvement found
│   ├── OptimizationReport.cs       — the full report for a file or a project
│   └── OptimizationContext.cs      — the context of a launch (which checks are switched on)
├── Analysis/
│   ├── DataFlowAnalyzer.cs         — data flow analysis (which variables are live)
│   └── ControlFlowAnalyzer.cs      — control flow analysis (which code is reachable)
├── Passes/
│   ├── IOptimizationPass.cs        — the interface of one optimization pass
│   ├── DeadCodeEliminator.cs       — removal of dead code (code that is never executed)
│   ├── ConstantFolder.cs           — constant folding (computing 2+2 at compile time)
│   ├── StrengthReducer.cs          — replacement of expensive operations by cheap ones (x*2 → x<<1)
│   ├── CommonSubexpressionEliminator.cs — elimination of repeated computations
│   └── LoopOptimizer.cs            — optimizations inside loops
├── Pipeline/
│   └── OptimizationPipeline.cs     — the pipeline that launches several passes in order
└── Tests/
    ├── DeadCodeEliminatorTests.cs
    ├── ConstantFolderTests.cs
    ├── StrengthReducerTests.cs
    ├── CommonSubexpressionEliminatorTests.cs
    └── LoopOptimizerTests.cs
```

---

## Sources of the algorithms to study

```
LLVM — Apache 2.0 — C++ — all the code is open
https://github.com/llvm/llvm-project

Concrete files to read before every phase:
Phase 2 (dead code):      llvm/lib/Transforms/Scalar/DCE.cpp
Phase 3 (constants):      llvm/lib/Analysis/ConstantFolding.cpp
Phase 4 (replacement):    llvm/lib/Transforms/Scalar/StrengthReductionPass.cpp
Phase 5 (repetitions):    llvm/lib/Transforms/Scalar/GVN.cpp
Phase 6 (loops):          llvm/lib/Transforms/Scalar/LICM.cpp

Roslyn (for parsing C#) — Apache 2.0 — C#
https://github.com/dotnet/roslyn

Roslynator (500+ ready C# analyzers) — Apache 2.0 — C#
https://github.com/dotnet/roslynator
src/Analyzers/CSharp/Analysis/ — every analyzer is a separate class, read them as examples
```

---

## Phase 0 — The interface layer (fabric-first) (1 day)

Before writing any logic we define all interfaces. This is the fabric-first principle: first the contract, then the implementation.

```csharp
// Fabric/ICodeReader.cs
// The interface for reading source code: it hides from the optimization logic
// the way the code is obtained (file system, database, memory, network)
public interface ICodeReader
{
    // Read source code by the given path
    // Returns an OperationResult: either the text of the code or a description of the error
    // Never throws an exception: errors go through OperationResult
    OperationResult<string> ReadSource(string path);

    // Get the list of all C# files in the given folder and its subfolders
    // Returns the paths of the files filtered by the .cs extension
    OperationResult<IReadOnlyList<string>> ListSourceFiles(string directoryPath);
}

// Fabric/ICodeWriter.cs
// The interface for writing an optimization result: it hides the way of saving
public interface ICodeWriter
{
    // Write optimized code to the given path
    // overwrite: whether overwriting an existing file is permitted
    OperationResult<bool> WriteOptimized(string path, string optimizedCode, bool overwrite);
}

// Fabric/IOptimizationReporter.cs
// The reporting interface: it hides where the reports go (console, file, database)
public interface IOptimizationReporter
{
    // Write one improvement found
    void ReportFinding(OptimizationFinding finding);

    // Write the final report for a file
    void ReportFileSummary(OptimizationReport report);
}

// Fabric/FileSystemCodeAccess.cs
// A concrete implementation of ICodeReader and ICodeWriter through the file system
// This is the only place in the subproject where File.ReadAllText and the like are used
public class FileSystemCodeAccess : ICodeReader, ICodeWriter
{
    public OperationResult<string> ReadSource(string path)
    {
        // We check that the path is not empty: an empty path is a configuration error
        if (string.IsNullOrWhiteSpace(path))
            return OperationResult<string>.Failure("The path to the file is not given");

        // We check that the file exists: a missing file must not be an exception
        if (!File.Exists(path))
            return OperationResult<string>.Failure($"File not found: {path}");

        // We read the content of the file in the UTF-8 encoding
        // We wrap it in try/catch only for system errors (no rights, the disk is busy)
        try
        {
            var content = File.ReadAllText(path, Encoding.UTF8);
            return OperationResult<string>.Success(content);
        }
        catch (Exception ex)
        {
            return OperationResult<string>.Failure($"Error reading the file {path}: {ex.Message}");
        }
    }

    public OperationResult<IReadOnlyList<string>> ListSourceFiles(string directoryPath)
    {
        if (!Directory.Exists(directoryPath))
            return OperationResult<IReadOnlyList<string>>.Failure($"Folder not found: {directoryPath}");

        // We search for all .cs files recursively and exclude the bin and obj folders,
        // which contain compiled artifacts and not source code
        var files = Directory.GetFiles(directoryPath, "*.cs", SearchOption.AllDirectories)
            .Where(f => !f.Contains(Path.DirectorySeparatorChar + "bin" + Path.DirectorySeparatorChar))
            .Where(f => !f.Contains(Path.DirectorySeparatorChar + "obj" + Path.DirectorySeparatorChar))
            .ToList();

        return OperationResult<IReadOnlyList<string>>.Success(files);
    }

    public OperationResult<bool> WriteOptimized(string path, string optimizedCode, bool overwrite)
    {
        if (!overwrite && File.Exists(path))
            return OperationResult<bool>.Failure($"The file already exists and overwriting is forbidden: {path}");

        try
        {
            File.WriteAllText(path, optimizedCode, Encoding.UTF8);
            return OperationResult<bool>.Success(true);
        }
        catch (Exception ex)
        {
            return OperationResult<bool>.Failure($"Error writing the file {path}: {ex.Message}");
        }
    }
}
```

### Phase 0 — what to write for the tests

- Create a mock ICodeReader that returns code given in advance from a dictionary
- Make sure that FileSystemCodeAccess returns the right error for a non-existent file
- Make sure that the list of files does not include paths from the bin and obj folders

**Exit from the phase:** all tests are green, `dotnet build` without warnings.

---

## Phase 1 — Basic data types (1 day)

```csharp
// Core/OperationResult.cs
// The container of an operation result: it replaces exceptions for business errors
// T is the type of a successful result (for example string, int, OptimizationReport)
public sealed class OperationResult<T>
{
    // The value on success: null if the operation ended with an error
    public T? Value { get; }

    // The error message: null if the operation went successfully
    public string? ErrorMessage { get; }

    // The success flag: true means that Value holds data, false means that ErrorMessage holds the reason
    public bool IsSuccess { get; }

    // A private constructor: creation only through the factory methods Success and Failure
    private OperationResult(T? value, string? errorMessage, bool isSuccess)
    {
        Value        = value;
        ErrorMessage = errorMessage;
        IsSuccess    = isSuccess;
    }

    // The factory method for a successful result
    // Use it when the operation went as it should
    public static OperationResult<T> Success(T value) =>
        new(value, null, true);

    // The factory method for an unsuccessful result
    // Use it when something went wrong, instead of throw
    public static OperationResult<T> Failure(string errorMessage) =>
        new(default, errorMessage, false);

    // Convert a result of one type into a result of another type
    // It is needed to pass an error up the chain of calls without losing the message
    public OperationResult<TNew> MapError<TNew>() =>
        OperationResult<TNew>.Failure(ErrorMessage ?? "Unknown error");
}

// Core/OptimizationFinding.cs
// A record about one concrete improvement found in the code
public sealed record OptimizationFinding
{
    // The kind of improvement: what exactly was found (for example "Dead code", "Constant folding")
    public required string OptimizationType { get; init; }

    // The path to the file where the improvement was found
    public required string FilePath { get; init; }

    // The line number in the file (starting from 1) where the problem begins
    public required int LineNumber { get; init; }

    // The original fragment of code that can be improved
    public required string OriginalCode { get; init; }

    // The proposed improved variant, or null if we simply point at a problem
    public string? SuggestedReplacement { get; init; }

    // An explanation in human language of why this improvement is useful
    public required string HumanReadableExplanation { get; init; }

    // How confident we are in the proposal (0.0: not confident, 1.0: very confident)
    public required double ConfidenceScore { get; init; }
}

// Core/OptimizationReport.cs
// The full report about optimizing one file
public sealed record OptimizationReport
{
    // The path to the analyzed file
    public required string FilePath { get; init; }

    // All improvements found in this file
    public required IReadOnlyList<OptimizationFinding> Findings { get; init; }

    // How much time in milliseconds the check took
    public required long AnalysisDurationMilliseconds { get; init; }

    // Whether the file was parsed without syntax errors
    // false if the file does not compile: then Findings may be incomplete
    public required bool ParsedSuccessfully { get; init; }

    // Parsing errors if the file contains syntax errors
    public IReadOnlyList<string> ParseErrors { get; init; } = Array.Empty<string>();
}

// Core/OptimizationContext.cs
// The context of one launch of the optimizer: the settings of what to look for
public sealed record OptimizationContext
{
    // Whether to switch on the search for dead code (code that is never executed)
    public bool EnableDeadCodeDetection { get; init; } = true;

    // Whether to switch on constant folding (computing expressions made of constants during the analysis)
    public bool EnableConstantFolding { get; init; } = true;

    // Whether to switch on replacing expensive operations by cheap ones (multiplication by 2 → a shift)
    public bool EnableStrengthReduction { get; init; } = true;

    // Whether to switch on eliminating identical subexpressions (compute x+y once)
    public bool EnableCommonSubexpressionElimination { get; init; } = true;

    // Whether to switch on loop optimization (hoisting invariants, unrolling)
    public bool EnableLoopOptimization { get; init; } = true;

    // The minimum confidence (from 0.0 to 1.0) for including an improvement in the report
    // Improvements with a confidence below the threshold will not get into the report
    public double MinimumConfidenceThreshold { get; init; } = 0.7;
}
```

**Exit from the phase:** all types compile, the basic unit tests for OperationResult pass.

---

## Phase 2 — Analysis of the data and control flows (3–4 days)

Before optimizing code, two things have to be understood: where which variables are "live" (data flow analysis) and which code is reachable at all (control flow analysis). All the following optimizations rely on these two analyzers.

**Source to read before writing:**
```
LLVM: llvm/lib/Analysis/LiveVariables.cpp  — live variable analysis
LLVM: llvm/lib/Analysis/CFG.cpp            — the control flow graph
```

```csharp
// Analysis/ControlFlowAnalyzer.cs
// The control flow analyzer: it builds a graph of code blocks and determines
// which code can be executed and which is never reached
public class ControlFlowAnalyzer
{
    // Parse a method and return the set of lines that are reachable
    // A "reachable line" is a line that can be executed for some input value
    // An "unreachable line" is a line after return, or in an if (false) branch, and so on
    //
    // syntaxTree: the syntax tree of C# code parsed by Roslyn
    // semanticModel: the semantic model of Roslyn that knows the types of all expressions
    public OperationResult<IReadOnlySet<int>> GetReachableLines(
        SyntaxTree syntaxTree,          // the syntax tree (the structure of the code)
        SemanticModel semanticModel)    // the semantics (types, values, symbols)
    {
        var reachableLines = new HashSet<int>();
        var root = syntaxTree.GetRoot();

        // We walk over all methods in the file and build a control flow graph for each
        foreach (var method in root.DescendantNodes().OfType<MethodDeclarationSyntax>())
        {
            AnalyzeMethodReachability(method, semanticModel, reachableLines);
        }

        return OperationResult<IReadOnlySet<int>>.Success(reachableLines);
    }

    // Reachability analysis of one method
    // Algorithm: a breadth-first search (BFS) over the basic blocks starting from the first block of the method
    // A basic block is a sequence of instructions without branches
    private void AnalyzeMethodReachability(
        MethodDeclarationSyntax method,         // the syntax tree node: a method
        SemanticModel semanticModel,             // the semantic model for computing constants
        HashSet<int> reachableLines)             // the set to which we add reachable lines
    {
        // We get the control flow graph through Roslyn flow analysis
        // Roslyn itself builds the graph for us, we only have to walk it
        var controlFlow = semanticModel.AnalyzeControlFlow(
            method.Body?.Statements.First(),    // from the first statement of the method
            method.Body?.Statements.Last()      // to the last statement of the method
        );

        if (controlFlow == null) return;

        // We add all statements that Roslyn considers reachable to the result
        // We use the line number as the identifier
        foreach (var statement in controlFlow.EntryPointIsReachable
            ? method.Body?.Statements ?? []
            : [])
        {
            var lineSpan = statement.GetLocation().GetLineSpan();
            for (int line = lineSpan.StartLinePosition.Line + 1;
                      line <= lineSpan.EndLinePosition.Line + 1;
                      line++)
            {
                reachableLines.Add(line);
            }
        }
    }
}

// Analysis/DataFlowAnalyzer.cs
// The data flow analyzer: it determines at every point of the program
// which variables hold "live" values (values that will still be used)
//
// A "live variable" at point P is a variable whose value will be read
// on some execution path starting from point P
// A "dead variable" is a variable whose value will never be read
// (it need not be stored or computed)
public class DataFlowAnalyzer
{
    // Find all assignments to variables whose values are never used
    // The backward liveness analysis algorithm: we go from the end of the method to the beginning,
    // mark variables as live when they are read,
    // and remove them from the live ones when they are written without a later read
    //
    // Source: LLVM/lib/Transforms/Scalar/DCE.cpp, the dead store elimination algorithm
    public OperationResult<IReadOnlyList<OptimizationFinding>> FindDeadAssignments(
        SyntaxTree syntaxTree,          // the syntax tree of the parsed C# file
        SemanticModel semanticModel,    // the semantics: needed to resolve symbols
        string filePath)                // the path to the file: needed for reporting
    {
        var findings = new List<OptimizationFinding>();
        var root = syntaxTree.GetRoot();

        foreach (var method in root.DescendantNodes().OfType<MethodDeclarationSyntax>())
        {
            // Roslyn provides a ready data flow analysis for a method
            // We use it instead of implementing the algorithm from scratch
            var dataFlow = semanticModel.AnalyzeDataFlow(
                method.Body ?? (SyntaxNode)method.ExpressionBody!.Expression
            );

            if (dataFlow == null) continue;

            // AlwaysAssigned: the variables that are always assigned a value
            // ReadInside: the variables that are read inside the analyzed block
            // The difference between them: the variables that are assigned but never read
            var assignedButNeverRead = dataFlow.AlwaysAssigned
                .Except(dataFlow.ReadInside)
                .Except(dataFlow.ReadOutside);  // we exclude the variables that are read outside

            foreach (var symbol in assignedButNeverRead)
            {
                // We find the line where this assignment happens
                var assignmentLine = FindAssignmentLine(method, symbol, semanticModel);

                findings.Add(new OptimizationFinding
                {
                    OptimizationType = "Dead assignment (a variable is assigned a value that is never read)",
                    FilePath         = filePath,
                    LineNumber       = assignmentLine,
                    OriginalCode     = symbol.Name,
                    SuggestedReplacement = null,  // it must not be removed automatically: a check is needed
                    HumanReadableExplanation =
                        $"The variable '{symbol.Name}' gets a value, but this value " +
                        $"is never used. Consider removing the assignment " +
                        $"or the whole variable if it is not needed anywhere else.",
                    ConfidenceScore = 0.85  // high confidence but not 1.0: there may be edge cases
                });
            }
        }

        return OperationResult<IReadOnlyList<OptimizationFinding>>.Success(findings);
    }

    // Find the number of the line where a symbol is assigned in a method
    // We walk over all AssignmentExpression nodes in the method and look for the one that concerns the symbol
    private int FindAssignmentLine(
        MethodDeclarationSyntax method,     // the method in which we search
        ISymbol targetSymbol,               // the symbol (variable) we are looking for
        SemanticModel model)                // the semantics for resolving symbols
    {
        foreach (var assignment in method.DescendantNodes().OfType<AssignmentExpressionSyntax>())
        {
            var leftSymbol = model.GetSymbolInfo(assignment.Left).Symbol;
            if (SymbolEqualityComparer.Default.Equals(leftSymbol, targetSymbol))
                return assignment.GetLocation().GetLineSpan().StartLinePosition.Line + 1;
        }
        return 0;  // 0 means "the line was not found": this must not happen
    }
}
```

**Tests for phase 2:**
- Code with `return` in the middle of a method: the lines after return must be unreachable
- Code with `if (true) { ... } else { ... }`: the else branch must be unreachable
- A method where the variable `x` gets a value but is never used: it must be found among the dead assignments

**Exit from the phase:** the tests pass, the analyzers work correctly on 5 test examples.

---

## Phase 3 — Dead code elimination (2 days)

Dead code is code that is never executed. The source of the algorithm: `llvm/lib/Transforms/Scalar/DCE.cpp`

```csharp
// Passes/IOptimizationPass.cs
// The interface of one optimization pass: fabric-first for all passes
// Every concrete optimization algorithm implements this interface
public interface IOptimizationPass
{
    // The human-readable name of this optimization pass
    // It is used in reports and logs
    string PassName { get; }

    // Perform the optimization pass on a parsed syntax tree
    // syntaxTree: the syntax tree of a C# file parsed by Roslyn
    // semanticModel: the semantic information (types of variables, values of constants)
    // filePath: the path to the file, to be named in the report
    // context: the launch settings (whether separate kinds of optimizations are switched on)
    // Returns the list of improvements found
    OperationResult<IReadOnlyList<OptimizationFinding>> Execute(
        SyntaxTree syntaxTree,
        SemanticModel semanticModel,
        string filePath,
        OptimizationContext context);
}

// Passes/DeadCodeEliminator.cs
// The dead code elimination pass
// Dead code is of three kinds:
// 1. Code after an unconditional return/throw: it will never be executed
// 2. Code in an if branch with a condition known to be false, if (false): it will never be executed
// 3. Assignments to variables whose values are never read
//
// The algorithm is based on: LLVM DCE.cpp + Roslyn ControlFlow/DataFlow analysis
public class DeadCodeEliminator : IOptimizationPass
{
    // The name of the pass for the reports
    public string PassName => "Dead Code Elimination (a search for code that is never executed)";

    private readonly ControlFlowAnalyzer controlFlow;  // the analyzer of line reachability
    private readonly DataFlowAnalyzer dataFlow;          // the analyzer of variable liveness

    // The constructor accepts the analyzers as parameters: the fabric-first principle
    // We do not create the analyzers ourselves, we get them from outside so that they can be replaced in tests
    public DeadCodeEliminator(ControlFlowAnalyzer controlFlow, DataFlowAnalyzer dataFlow)
    {
        this.controlFlow = controlFlow;
        this.dataFlow    = dataFlow;
    }

    public OperationResult<IReadOnlyList<OptimizationFinding>> Execute(
        SyntaxTree syntaxTree,
        SemanticModel semanticModel,
        string filePath,
        OptimizationContext context)
    {
        // If the search for dead code is switched off in the settings, we return an empty list
        if (!context.EnableDeadCodeDetection)
            return OperationResult<IReadOnlyList<OptimizationFinding>>.Success([]);

        var findings = new List<OptimizationFinding>();

        // Step 1: find unreachable lines through control flow analysis
        var reachableResult = controlFlow.GetReachableLines(syntaxTree, semanticModel);
        if (!reachableResult.IsSuccess)
            return reachableResult.MapError<IReadOnlyList<OptimizationFinding>>();

        var reachableLines = reachableResult.Value!;

        // Step 2: all lines with code that are not in the set of reachable ones are dead
        var root = syntaxTree.GetRoot();
        foreach (var statement in root.DescendantNodes().OfType<StatementSyntax>())
        {
            var lineNumber = statement.GetLocation().GetLineSpan().StartLinePosition.Line + 1;

            // We skip the lines that are reachable: they are live
            if (reachableLines.Contains(lineNumber)) continue;

            // We skip empty statements and curly braces: they carry no logic
            if (statement is BlockSyntax || statement is EmptyStatementSyntax) continue;

            var originalCode = statement.ToString().Trim();

            // We check that the confidence is above the threshold from the settings
            const double deadCodeConfidence = 0.9;  // high confidence for code that is clearly unreachable
            if (deadCodeConfidence < context.MinimumConfidenceThreshold) continue;

            findings.Add(new OptimizationFinding
            {
                OptimizationType = "Dead code (code that is never executed)",
                FilePath         = filePath,
                LineNumber       = lineNumber,
                OriginalCode     = originalCode.Length > 100
                    ? originalCode[..100] + "..."  // we cut long lines for readability
                    : originalCode,
                SuggestedReplacement     = null,   // remove, but only after a human check
                HumanReadableExplanation =
                    $"Line {lineNumber} will never be executed. " +
                    $"Most likely it stands after return, break, throw, " +
                    $"or is in a branch whose condition is known to be false.",
                ConfidenceScore = deadCodeConfidence
            });
        }

        // Step 3: find dead assignments through data flow analysis
        var deadAssignmentsResult = dataFlow.FindDeadAssignments(syntaxTree, semanticModel, filePath);
        if (!deadAssignmentsResult.IsSuccess)
            return deadAssignmentsResult;

        findings.AddRange(deadAssignmentsResult.Value!
            .Where(f => f.ConfidenceScore >= context.MinimumConfidenceThreshold));

        return OperationResult<IReadOnlyList<OptimizationFinding>>.Success(findings);
    }
}
```

**Tests for phase 3:**
```csharp
// Test 1: code after an unconditional return must be found as dead
const string testCode1 = @"
    public void Method() {
        return;
        Console.WriteLine(""Will never be executed"");  // must be found
    }";

// Test 2: code in else after if (true) must be found as dead
const string testCode2 = @"
    public void Method() {
        if (true) { Console.WriteLine(""Always""); }
        else { Console.WriteLine(""Never""); }  // must be found
    }";

// Test 3: a variable that is assigned but never read
const string testCode3 = @"
    public void Method() {
        int x = 42;  // must be found: x is never used
        Console.WriteLine(""hello"");
    }";
```

**Exit from the phase:** all three tests pass, Gate A is fulfilled.

---

## Phase 4 — Constant folding (2 days)

Constant folding (computing expressions made of constant values during the analysis and not at run time): if the code says `2 + 2` or `"hello" + " " + "world"`, it can be replaced by `4` and `"hello world"` right at compile time.

**Source to read:** `llvm/lib/Analysis/ConstantFolding.cpp`

```csharp
// Passes/ConstantFolder.cs
// The constant folding pass
// It looks for arithmetic and string expressions that consist only of constant values
// and proposes to replace them by the result of the computation
public class ConstantFolder : IOptimizationPass
{
    public string PassName =>
        "Constant Folding (replacing computations on constants by the ready result)";

    public OperationResult<IReadOnlyList<OptimizationFinding>> Execute(
        SyntaxTree syntaxTree,
        SemanticModel semanticModel,
        string filePath,
        OptimizationContext context)
    {
        if (!context.EnableConstantFolding)
            return OperationResult<IReadOnlyList<OptimizationFinding>>.Success([]);

        var findings = new List<OptimizationFinding>();
        var root = syntaxTree.GetRoot();

        // We walk over all binary expressions (a OP b) in the code
        foreach (var binaryExpr in root.DescendantNodes().OfType<BinaryExpressionSyntax>())
        {
            // We ask Roslyn: is this whole expression constant?
            // Roslyn can compute constant expressions itself
            var constantValue = semanticModel.GetConstantValue(binaryExpr);

            // If the expression is not constant, we skip it
            if (!constantValue.HasValue) continue;

            var lineNumber  = binaryExpr.GetLocation().GetLineSpan().StartLinePosition.Line + 1;
            var originalCode = binaryExpr.ToString().Trim();
            var resultValue  = constantValue.Value?.ToString() ?? "null";

            // We add quotes for string results so that the replacement is syntactically correct
            var suggestion = constantValue.Value is string
                ? $"\"{resultValue}\""
                : resultValue;

            // We do not report literals that are already simple, only expressions that are computed
            // "hello" is already folded, "hello" + " " is not
            if (binaryExpr.Left is LiteralExpressionSyntax && binaryExpr.Right is LiteralExpressionSyntax)
            {
                findings.Add(new OptimizationFinding
                {
                    OptimizationType = "Constant folding (computing a constant expression)",
                    FilePath         = filePath,
                    LineNumber       = lineNumber,
                    OriginalCode     = originalCode,
                    SuggestedReplacement     = suggestion,
                    HumanReadableExplanation =
                        $"The expression '{originalCode}' always equals {suggestion}. " +
                        $"It can be replaced by a constant: this removes an extra computation on every call.",
                    ConfidenceScore = 0.95  // very high: Roslyn computed this exactly
                });
            }
        }

        return OperationResult<IReadOnlyList<OptimizationFinding>>.Success(findings);
    }
}
```

**Tests for phase 4:**
- `2 + 2` → must be found, and a replacement by `4` is proposed
- `"hello" + " " + "world"` → must be found, a replacement by `"hello world"` is proposed
- `Math.PI * 2` → must not be found (Math.PI is not a literal)
- `x + 2` where x is a variable → must not be found

**Exit from the phase:** the tests pass, Gate A is fulfilled.

---

## Phase 5 — Replacing expensive operations by cheap ones (2 days)

Replacing expensive operations by cheap ones (Strength Reduction, lowering the "weight" of computations): a multiplication by a power of two is replaced by a bit shift, a division by a constant is replaced by a multiplication by the reciprocal value.

**Source to read:** `llvm/lib/Transforms/Scalar/StrengthReductionPass.cpp`

```csharp
// Passes/StrengthReducer.cs
// The pass that replaces expensive operations by cheap ones
// Multiplication is an expensive operation (several processor cycles)
// A bit shift is a cheap operation (one cycle)
// x * 2 == x << 1 (a shift left by 1 bit == a multiplication by 2)
// x * 4 == x << 2, x * 8 == x << 3, and so on
public class StrengthReducer : IOptimizationPass
{
    public string PassName =>
        "Strength Reduction (replacing a multiplication by a bit shift where it is applicable)";

    // The table of replacements: multiplier → the number of bits to shift by
    // A multiplication by 2^n is replaced by a shift left by n positions
    private static readonly Dictionary<long, int> PowerOfTwoShifts = new()
    {
        { 2,   1 },   // x * 2   == x << 1
        { 4,   2 },   // x * 4   == x << 2
        { 8,   3 },   // x * 8   == x << 3
        { 16,  4 },   // x * 16  == x << 4
        { 32,  5 },   // x * 32  == x << 5
        { 64,  6 },   // x * 64  == x << 6
        { 128, 7 },   // x * 128 == x << 7
        { 256, 8 },   // x * 256 == x << 8
    };

    public OperationResult<IReadOnlyList<OptimizationFinding>> Execute(
        SyntaxTree syntaxTree,
        SemanticModel semanticModel,
        string filePath,
        OptimizationContext context)
    {
        if (!context.EnableStrengthReduction)
            return OperationResult<IReadOnlyList<OptimizationFinding>>.Success([]);

        var findings = new List<OptimizationFinding>();
        var root = syntaxTree.GetRoot();

        // We look for all multiplication operations (*)
        foreach (var multiplication in root.DescendantNodes()
            .OfType<BinaryExpressionSyntax>()
            .Where(e => e.IsKind(SyntaxKind.MultiplyExpression)))
        {
            var lineNumber = multiplication.GetLocation().GetLineSpan().StartLinePosition.Line + 1;

            // We check the right part: is the multiplier a power of two?
            var rightConstant = semanticModel.GetConstantValue(multiplication.Right);
            if (!rightConstant.HasValue) continue;

            // We convert the value to long for a uniform check
            if (rightConstant.Value is not (int or long or short)) continue;
            var multiplierValue = Convert.ToInt64(rightConstant.Value);

            if (!PowerOfTwoShifts.TryGetValue(multiplierValue, out int shiftAmount)) continue;

            var leftOperand  = multiplication.Left.ToString().Trim();
            var originalCode = multiplication.ToString().Trim();
            var suggestion   = $"({leftOperand} << {shiftAmount})";

            findings.Add(new OptimizationFinding
            {
                OptimizationType = "Replacing a multiplication by a bit shift (Strength Reduction)",
                FilePath         = filePath,
                LineNumber       = lineNumber,
                OriginalCode     = originalCode,
                SuggestedReplacement     = suggestion,
                HumanReadableExplanation =
                    $"'{originalCode}' can be replaced by '{suggestion}'. " +
                    $"A bit shift left by {shiftAmount} positions does the same " +
                    $"as a multiplication by {multiplierValue} but is executed faster. " +
                    $"Note: it is applicable only to integers, check that " +
                    $"'{leftOperand}' cannot be negative if this matters.",
                ConfidenceScore = 0.80  // good confidence, but the sign has to be checked
            });
        }

        return OperationResult<IReadOnlyList<OptimizationFinding>>.Success(findings);
    }
}
```

**Tests for phase 5:**
- `x * 2` → a replacement by `(x << 1)` is proposed
- `count * 8` → a replacement by `(count << 3)` is proposed
- `x * 3` → must not be found (3 is not a power of two)
- `2 * x` → must not be found (the constant is on the left and not on the right)

**Exit from the phase:** the tests pass, Gate A is fulfilled.

---

## Phase 6 — Elimination of repeated computations (3 days)

Elimination of repeated computations (Common Subexpression Elimination): if one and the same expression is computed several times and nothing has changed between the computations, it is enough to compute it once and remember the result.

**Source to read:** `llvm/lib/Transforms/Scalar/GVN.cpp` (Global Value Numbering, an algorithm based on a unique number for every unique computed value)

```csharp
// Passes/CommonSubexpressionEliminator.cs
// The pass that eliminates repeated computations
// It looks for identical expressions that occur several times in one method
// and proposes to compute them once and save them in a variable
public class CommonSubexpressionEliminator : IOptimizationPass
{
    public string PassName =>
        "Common Subexpression Elimination (compute an identical expression once)";

    public OperationResult<IReadOnlyList<OptimizationFinding>> Execute(
        SyntaxTree syntaxTree,
        SemanticModel semanticModel,
        string filePath,
        OptimizationContext context)
    {
        if (!context.EnableCommonSubexpressionElimination)
            return OperationResult<IReadOnlyList<OptimizationFinding>>.Success([]);

        var findings = new List<OptimizationFinding>();
        var root = syntaxTree.GetRoot();

        // We analyze every method separately and do not go beyond the method
        foreach (var method in root.DescendantNodes().OfType<MethodDeclarationSyntax>())
        {
            // A dictionary: the text of an expression → the list of places where it occurs
            var expressionOccurrences = new Dictionary<string, List<int>>();

            // We gather all method calls and binary expressions
            // They are the most common candidates for eliminating repetitions
            var candidateExpressions = method.DescendantNodes()
                .Where(n => n is InvocationExpressionSyntax   // method calls: Math.Sqrt(x)
                         || n is BinaryExpressionSyntax        // binary ones: a + b, a * b
                         || n is MemberAccessExpressionSyntax) // field accesses: obj.Length
                .OfType<ExpressionSyntax>();

            foreach (var expr in candidateExpressions)
            {
                // We normalize the text of the expression: we remove spaces for the comparison
                var normalizedText = NormalizeExpression(expr.ToString());

                // We skip simple identifiers (x, y, count): they are already "cheap"
                if (IsSimpleIdentifier(expr)) continue;

                // We skip literals (42, "hello"): they are cheap too
                if (expr is LiteralExpressionSyntax) continue;

                var lineNumber = expr.GetLocation().GetLineSpan().StartLinePosition.Line + 1;

                if (!expressionOccurrences.ContainsKey(normalizedText))
                    expressionOccurrences[normalizedText] = new List<int>();

                expressionOccurrences[normalizedText].Add(lineNumber);
            }

            // We report only the expressions that occur more than once
            foreach (var (expressionText, lines) in expressionOccurrences)
            {
                if (lines.Count < 2) continue;  // it occurs only once: not a repetition

                // We generate the name of a variable for caching the result
                var suggestedVariableName = GenerateVariableName(expressionText);
                var linesList = string.Join(", ", lines);

                findings.Add(new OptimizationFinding
                {
                    OptimizationType = "Repeated computation of one expression (Common Subexpression)",
                    FilePath         = filePath,
                    LineNumber       = lines[0],  // we point at the first occurrence
                    OriginalCode     = expressionText,
                    SuggestedReplacement =
                        $"var {suggestedVariableName} = {expressionText}; // compute once",
                    HumanReadableExplanation =
                        $"The expression '{expressionText}' is computed {lines.Count} times " +
                        $"on lines {linesList}. " +
                        $"If the value does not change between these calls, " +
                        $"the result can be saved in a variable and used from there.",
                    ConfidenceScore = 0.65  // medium confidence: it has to be checked that the value did not change
                });
            }
        }

        return OperationResult<IReadOnlyList<OptimizationFinding>>.Success(findings);
    }

    // Normalize the text of an expression for the comparison
    // We remove extra spaces so that "a + b" and "a+b" count as one expression
    private static string NormalizeExpression(string text) =>
        string.Join(" ", text.Split(' ', StringSplitOptions.RemoveEmptyEntries));

    // Check whether a node is a simple identifier (x, count, name)
    private static bool IsSimpleIdentifier(ExpressionSyntax expr) =>
        expr is IdentifierNameSyntax;

    // Generate a readable variable name for the cached result
    // Math.Sqrt(x) → sqrtResult, items.Count → countResult
    private static string GenerateVariableName(string expressionText)
    {
        // We take the last word of the expression and add "Result"
        var lastWord = expressionText
            .Split('.', '(', ')', ' ', '+', '-', '*', '/')
            .LastOrDefault(w => !string.IsNullOrEmpty(w) && char.IsLetter(w[0]))
            ?? "cached";

        return char.ToLower(lastWord[0]) + lastWord[1..] + "Result";
    }
}
```

**Tests for phase 6:**
- A method where `Math.Sqrt(x)` is called twice → must be found
- A method where `items.Count` is used three times → must be found
- A method where `x + 1` occurs only once → must not be found

**Exit from the phase:** the tests pass, Gate A is fulfilled.

---

## Phase 7 — Loop optimizations (3 days)

Loop optimizations are the most important place for performance. We pay special attention to two algorithms: hoisting loop invariants (moving computations that do not change in the loop body out of the loop) and detecting extra operations in the loop termination condition.

**Source to read:** `llvm/lib/Transforms/Scalar/LICM.cpp` (Loop Invariant Code Motion)

```csharp
// Passes/LoopOptimizer.cs
// The loop optimization pass
// Two kinds of optimizations:
// 1. Hoisting invariants: computations that give the same result on every iteration
//    must be moved out of the loop
// 2. Caching the Count/Length property: a frequent mistake is to compute the Count of a collection
//    on every iteration of the loop instead of once before the loop
public class LoopOptimizer : IOptimizationPass
{
    public string PassName =>
        "Loop Optimization (moving constant computations out of the loop)";

    public OperationResult<IReadOnlyList<OptimizationFinding>> Execute(
        SyntaxTree syntaxTree,
        SemanticModel semanticModel,
        string filePath,
        OptimizationContext context)
    {
        if (!context.EnableLoopOptimization)
            return OperationResult<IReadOnlyList<OptimizationFinding>>.Success([]);

        var findings = new List<OptimizationFinding>();
        var root = syntaxTree.GetRoot();

        // We process all kinds of loops: for, while, foreach, do-while
        foreach (var loop in root.DescendantNodes().Where(n =>
            n is ForStatementSyntax      ||  // for (int i = 0; ...)
            n is WhileStatementSyntax    ||  // while (condition)
            n is ForEachStatementSyntax  ||  // foreach (var item in collection)
            n is DoStatementSyntax))         // do { } while (condition)
        {
            // We look for Count/Length in the condition of a for loop: a typical problem
            if (loop is ForStatementSyntax forLoop)
            {
                FindCountInForCondition(forLoop, filePath, findings);
            }

            // We look for method calls in the loop body that do not depend on the iteration variable
            FindLoopInvariantCalls(loop, semanticModel, filePath, findings);
        }

        return OperationResult<IReadOnlyList<OptimizationFinding>>.Success(findings);
    }

    // Find a computation of Count or Length in the condition of a for loop
    // for (int i = 0; i < items.Count; i++): Count is computed on every iteration
    // for (int i = 0; i < count; i++)      : count is computed once before the loop
    private void FindCountInForCondition(
        ForStatementSyntax forLoop,         // the syntax node of the for loop
        string filePath,                    // the path to the file for the report
        List<OptimizationFinding> findings) // the list to which we add findings
    {
        var condition = forLoop.Condition;
        if (condition == null) return;

        // We look for accesses to .Count or .Length in the loop condition
        foreach (var memberAccess in condition.DescendantNodesAndSelf()
            .OfType<MemberAccessExpressionSyntax>()
            .Where(m => m.Name.Identifier.Text is "Count" or "Length"))
        {
            var lineNumber   = forLoop.GetLocation().GetLineSpan().StartLinePosition.Line + 1;
            var originalCode = memberAccess.ToString().Trim();

            findings.Add(new OptimizationFinding
            {
                OptimizationType = "Repeated computation of Count/Length in the loop condition",
                FilePath         = filePath,
                LineNumber       = lineNumber,
                OriginalCode     = $"for (...; i < {originalCode}; ...)",
                SuggestedReplacement =
                    $"int count = {originalCode};\nfor (...; i < count; ...)",
                HumanReadableExplanation =
                    $"'{originalCode}' is computed anew on every iteration of the loop. " +
                    $"Move this value into a variable before the loop: " +
                    $"'int count = {originalCode};', and use 'count' in the condition. " +
                    $"For immutable collections this is safe and speeds the loop up.",
                ConfidenceScore = 0.85
            });
        }
    }

    // Find method calls in the loop body that do not depend on the iteration variable
    // This is a simplified version of LICM: a full implementation requires dependency analysis
    private void FindLoopInvariantCalls(
        SyntaxNode loop,                    // the syntax node of any loop
        SemanticModel semanticModel,         // the semantics for determining whether a method is pure
        string filePath,                    // the path to the file for the report
        List<OptimizationFinding> findings) // the list to which we add findings
    {
        // We get the names of the variables declared in the header of the for loop (usually i, j)
        var loopVariables = GetLoopIterationVariables(loop);

        // We look for method calls in the loop body
        var body = GetLoopBody(loop);
        if (body == null) return;

        foreach (var call in body.DescendantNodes().OfType<InvocationExpressionSyntax>())
        {
            // We check that the call does not use the loop variables
            var usedIdentifiers = call.DescendantNodes()
                .OfType<IdentifierNameSyntax>()
                .Select(id => id.Identifier.Text)
                .ToHashSet();

            bool usesLoopVariables = usedIdentifiers.Any(id => loopVariables.Contains(id));
            if (usesLoopVariables) continue;  // it depends on the iteration: it cannot be hoisted

            var lineNumber   = call.GetLocation().GetLineSpan().StartLinePosition.Line + 1;
            var originalCode = call.ToString().Trim();

            // We add only certain cases: calls without arguments such as Math.GetHashCode()
            // or with only constant arguments
            if (call.ArgumentList.Arguments.Count == 0)
            {
                findings.Add(new OptimizationFinding
                {
                    OptimizationType = "Loop invariant (a computation that does not change in the loop)",
                    FilePath         = filePath,
                    LineNumber       = lineNumber,
                    OriginalCode     = originalCode,
                    SuggestedReplacement = $"// Move '{originalCode}' out of the loop",
                    HumanReadableExplanation =
                        $"The call '{originalCode}' on line {lineNumber} does not depend on " +
                        $"the loop variable. If the result does not change from iteration to iteration, " +
                        $"move the call out of the loop so that it is performed once.",
                    ConfidenceScore = 0.70  // moderate confidence: a manual check is needed
                });
            }
        }
    }

    // Get the names of the variables declared in the header of a for loop (i, j, index)
    private static HashSet<string> GetLoopIterationVariables(SyntaxNode loop)
    {
        if (loop is ForStatementSyntax forLoop)
        {
            return forLoop.Declaration?.Variables
                .Select(v => v.Identifier.Text)
                .ToHashSet() ?? new HashSet<string>();
        }
        if (loop is ForEachStatementSyntax foreachLoop)
            return new HashSet<string> { foreachLoop.Identifier.Text };

        return new HashSet<string>();
    }

    // Get the loop body as a syntax node
    private static SyntaxNode? GetLoopBody(SyntaxNode loop) => loop switch
    {
        ForStatementSyntax f       => f.Statement,
        WhileStatementSyntax w     => w.Statement,
        ForEachStatementSyntax fe  => fe.Statement,
        DoStatementSyntax d        => d.Statement,
        _                          => null
    };
}
```

**Tests for phase 7:**
- `for (int i = 0; i < items.Count; i++)` → must be found, it is proposed to move Count out
- `for (int i = 0; i < n; i++) { Math.PI; }` → move Math.PI out of the loop
- `for (int i = 0; i < n; i++) { DoWork(i); }` → do not touch DoWork(i), it depends on i

**Exit from the phase:** the tests pass, Gate A is fulfilled.

---

## Phase 8 — The optimization pipeline and integration (2 days)

```csharp
// Pipeline/OptimizationPipeline.cs
// The optimization pipeline: it launches all passes in order on one file
// or on a whole project and gathers a common report
public class OptimizationPipeline
{
    // All registered optimization passes: fabric-first, we get them from outside
    private readonly IReadOnlyList<IOptimizationPass> passes;

    // The interface for reading code: fabric-first, we do not know where the code comes from
    private readonly ICodeReader codeReader;

    // The reporting interface: fabric-first, we do not know where the reports go
    private readonly IOptimizationReporter reporter;

    // The constructor: all dependencies are passed from outside, none is created inside
    public OptimizationPipeline(
        IReadOnlyList<IOptimizationPass> passes,    // the list of passes to be applied
        ICodeReader codeReader,                      // how to read files
        IOptimizationReporter reporter)              // where to send the results
    {
        this.passes     = passes;
        this.codeReader = codeReader;
        this.reporter   = reporter;
    }

    // Launch the analysis of one file
    // Returns the full report with all improvements found
    public OperationResult<OptimizationReport> AnalyzeFile(
        string filePath,            // the path to the C# file to be analyzed
        OptimizationContext context) // the settings: which checks are switched on
    {
        var startTime = Stopwatch.GetTimestamp();

        // Step 1: we read the source code through the interface
        var readResult = codeReader.ReadSource(filePath);
        if (!readResult.IsSuccess)
            return readResult.MapError<OptimizationReport>();

        // Step 2: we parse the C# code through Roslyn into a syntax tree
        // SyntaxTree is the tree of the code structure (blocks, methods, expressions)
        var syntaxTree = CSharpSyntaxTree.ParseText(readResult.Value!);

        // Step 3: we create a compilation to get semantic information
        // Without a compilation Roslyn does not know the types of variables and the values of constants
        var compilation = CSharpCompilation.Create(
            assemblyName: "Analysis",           // the assembly name: only for the analysis
            syntaxTrees: [syntaxTree],           // we analyze only this file
            references:                          // references to the .NET standard library
            [
                MetadataReference.CreateFromFile(typeof(object).Assembly.Location),
                MetadataReference.CreateFromFile(typeof(Console).Assembly.Location),
            ]
        );

        var semanticModel = compilation.GetSemanticModel(syntaxTree);

        // Step 4: we check whether there were syntax errors
        var parseErrors = syntaxTree.GetDiagnostics()
            .Where(d => d.Severity == DiagnosticSeverity.Error)
            .Select(d => d.GetMessage())
            .ToList();

        // Step 5: we launch every pass in turn and gather all findings
        var allFindings = new List<OptimizationFinding>();

        foreach (var pass in passes)
        {
            var passResult = pass.Execute(syntaxTree, semanticModel, filePath, context);

            if (!passResult.IsSuccess)
            {
                // One pass failed: we log it and go on, we do not stop everything
                reporter.ReportFinding(new OptimizationFinding
                {
                    OptimizationType = "Error of an optimization pass",
                    FilePath         = filePath,
                    LineNumber       = 0,
                    OriginalCode     = pass.PassName,
                    HumanReadableExplanation =
                        $"The pass '{pass.PassName}' ended with an error: {passResult.ErrorMessage}",
                    ConfidenceScore = 1.0
                });
                continue;
            }

            allFindings.AddRange(passResult.Value!);
        }

        // Step 6: we sort the findings by the line number for convenient reading
        var sortedFindings = allFindings
            .OrderBy(f => f.LineNumber)
            .ToList();

        var elapsedMs = Stopwatch.GetElapsedTime(startTime).Milliseconds;

        var report = new OptimizationReport
        {
            FilePath                    = filePath,
            Findings                    = sortedFindings,
            AnalysisDurationMilliseconds = elapsedMs,
            ParsedSuccessfully          = parseErrors.Count == 0,
            ParseErrors                 = parseErrors
        };

        reporter.ReportFileSummary(report);
        return OperationResult<OptimizationReport>.Success(report);
    }

    // Launch the analysis of all C# files in a folder
    public OperationResult<IReadOnlyList<OptimizationReport>> AnalyzeDirectory(
        string directoryPath,       // the path to the folder with the project
        OptimizationContext context) // the settings of what to check
    {
        // We get the list of files through the interface
        var filesResult = codeReader.ListSourceFiles(directoryPath);
        if (!filesResult.IsSuccess)
            return filesResult.MapError<IReadOnlyList<OptimizationReport>>();

        var reports = new List<OptimizationReport>();

        foreach (var filePath in filesResult.Value!)
        {
            var fileReport = AnalyzeFile(filePath, context);

            // If one file could not be processed, we go on with the others
            if (fileReport.IsSuccess)
                reports.Add(fileReport.Value!);
        }

        return OperationResult<IReadOnlyList<OptimizationReport>>.Success(reports);
    }
}
```

---

## Acceptance criteria (the conditions under which the subproject counts as finished)

1. **Gate A (automatic):** `dotnet build` ends with code 0, all unit tests are green, there are no compiler warnings
2. **Gate B (algorithmic correctness):** the results of the C# implementation match the ones expected by the LLVM algorithm for each of the 5 kinds of optimizations
3. **Gate C (approval):** an explicit "yes" from Luba before moving to the next subproject

---

## Time estimate

| Phase | Content | Days |
|---|---|---|
| 0 | The interface layer (fabric-first) | 1 |
| 1 | Basic data types | 1 |
| 2 | Analysis of the data and control flows | 3–4 |
| 3 | Dead code elimination | 2 |
| 4 | Constant folding | 2 |
| 5 | Replacing expensive operations by cheap ones | 2 |
| 6 | Elimination of repeated computations | 3 |
| 7 | Loop optimizations | 3 |
| 8 | The pipeline and integration | 2 |
| **Total** | | **19–20 days** |

---

## Place in the common table of subprojects

| Subproject | Name | Dependencies | Days |
|---|---|---|---|
| 01–12 | (existing) | (see the main plan) | 55 |
| **13** | **Code Optimizer** | **independent** | **20** |
| **Total** | | | **75 days** |

---

*Plan version 1.0 — subproject 13, does not concern XIIGen*
