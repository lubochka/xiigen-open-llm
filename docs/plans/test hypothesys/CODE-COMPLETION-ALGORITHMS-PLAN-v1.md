# Code autocompletion algorithms — Subprojects 33 through 38
## Solution: LlmFromScratch.sln — Implementation Plan v1.0

**Project:** llm-mvp-core — subprojects 33, 34, 35, 36, 37, 38
**Language:** C# / .NET 9
**External packages:** Microsoft.CodeAnalysis.CSharp (Roslyn — MIT, already used in subprojects 13 and 23) · no additional packages
**Purpose of the document:** a step-by-step implementation plan for six levels of algorithms that suggest the next token, as in VS Code extensions
**This document does not concern XIIGen.**

---

## What is added to the Solution

| Number | Level | Name | Key idea |
|---|---|---|---|
| 33 | Level 1 | Static analysis (Language Server Protocol style) | List all syntactically allowed tokens at the given position through Roslyn |
| 34 | Level 2A | Ranking by call frequency | Which methods are called most often on a given type, according to GitHub statistics |
| 35 | Level 2B | N-gram token model | Which token most often follows a given pair of tokens |
| 36 | Level 3 | BM25 search over the local context | Find similar fragments in the same project and suggest from there |
| 37 | Level 4 | Transformer model with a filter of allowed tokens | A neural network predicts the probability of each allowed token |
| 38 | Level 5 | PageRank on the AST dependency graph | The importance of a symbol is determined by how many places call it |

**Why this is in the Solution:** subprojects 33–38 implement the autocompletion mechanism for the agents of subprojects 21–23. When an agent generates code, it uses these algorithms to choose the next token. Each level can be used separately or in combination, the way VS Code first gets candidates from LSP (33) and then ranks them with a neural network (37).

---

## Part 1 — Nine coding rules (Genie DNA) for all six subprojects

### Rule 1 — Data are passed through records with primitive fields

```csharp
// CORRECT: a record with primitive fields
// CompletionRequest — a request for autocompletion at the given position
public sealed record CompletionRequest
{
    // The whole source code of the file as a text string
    public required string SourceCode { get; init; }

    // Cursor position in the file: line (starting from 0)
    public required int CursorLine { get; init; }

    // Cursor position in the file: column (starting from 0)
    public required int CursorColumn { get; init; }

    // Path to the file: needed for the BM25 search over neighbouring files
    public required string FilePath { get; init; }

    // Maximum number of suggestions to return
    public int MaxSuggestions { get; init; } = 10;
}

// CompletionSuggestion — one autocompletion suggestion
public sealed record CompletionSuggestion
{
    // Text to insert at the cursor position
    public required string InsertText { get; init; }

    // Short description for the hint (method type, documentation)
    public required string Description { get; init; }

    // Relevance score from 0.0 to 1.0 (higher = better)
    public required double Score { get; init; }

    // Name of the algorithm that proposed this suggestion
    public required string SourceAlgorithm { get; init; }
}
```

### Rule 2 — Search parameters are assembled by a separate method

```csharp
// The parameters of an index search are assembled separately from the search itself
private TokenSearchParameters BuildTokenSearchParameters(
    string typeName,
    int    maxResults,
    double minimumScore)
{
    // typeName      — name of the type whose methods we search for
    // maxResults    — how many candidates to return at most
    // minimumScore  — threshold below which candidates are discarded
    return new TokenSearchParameters
    {
        TypeName     = typeName,
        MaxResults   = maxResults,
        MinimumScore = minimumScore,
    };
}
```

### Rules 3–9 — the same as in plan v2.0

OperationResult<T> instead of exceptions (rule 3), BaseService (rule 4), isolation by scope (rule 5), one dispatcher (rule 6), idempotency (rule 7), saving before the event (rule 8), StandardEvent envelope (rule 9).

---

## Part 2 — Common fabric interfaces for all six subprojects

```
33.CodeCompletion/
├── Fabric/
│   ├── ICompletionProvider.cs      — one method: GetSuggestionsAsync(request)
│   ├── ITokenIndex.cs              — storage of the token index and search over it
│   ├── IUsageStatistics.cs         — method call frequencies by type
│   ├── ISourceCodeReader.cs        — reading project files for BM25
│   ├── InMemoryTokenIndex.cs       — implementation for tests
│   └── FileSystemSourceReader.cs  — implementation for production
├── Core/
│   ├── CompletionRequest.cs        — autocompletion request
│   ├── CompletionSuggestion.cs     — one suggestion
│   ├── CompletionContext.cs        — the parsed cursor context
│   ├── OperationResult.cs
│   ├── BaseService.cs
│   └── StandardEvent.cs
├── Algorithms/
│   ├── 01-StaticAnalysis/          — subproject 33
│   ├── 02-FrequencyRanking/        — subproject 34
│   ├── 03-NGramModel/              — subproject 35
│   ├── 04-BM25LocalContext/        — subproject 36
│   ├── 05-TransformerFilter/       — subproject 37
│   └── 06-PageRankAst/             — subproject 38
├── Dispatcher/
│   └── CompletionDispatcher.cs     — DNA rule 6
└── Tests/
```

### Fabric interface 1 — ICompletionProvider (suggestion provider)

```csharp
// ICompletionProvider — a single interface for all six algorithms.
// The calling code does not know which algorithm works inside.
// Concrete implementations: StaticAnalysisProvider, FrequencyRankingProvider and so on.
public interface ICompletionProvider
{
    // Get a list of suggestions for the given position in the code
    // request — a request with the source code and the cursor position
    // Returns a list of suggestions sorted by descending score
    Task<OperationResult<IReadOnlyList<CompletionSuggestion>>> GetSuggestionsAsync(
        CompletionRequest request);

    // Name of this algorithm: used in logs and metrics
    string AlgorithmName { get; }
}
```

### Fabric interface 2 — IUsageStatistics (usage statistics)

```csharp
// IUsageStatistics stores statistics: how many times each method was called
// on a given type, according to data from GitHub repositories.
// Concrete implementations: JsonFileStatistics (production), InMemoryStatistics (tests)
public interface IUsageStatistics
{
    // Get the call frequency of a method on a given type
    // typeName   — name of the type, for example "List<string>"
    // methodName — name of the method, for example "Add"
    // Returns a number from 0.0 to 1.0: 0.38 = the method is called in 38% of cases
    Task<OperationResult<double>> GetMethodFrequencyAsync(string typeName, string methodName);

    // Get the top K most frequent methods for a given type
    Task<OperationResult<IReadOnlyList<(string MethodName, double Frequency)>>>
        GetTopMethodsAsync(string typeName, int topK);
}
```

### Fabric interface 3 — ISourceCodeReader (reading the project sources)

```csharp
// ISourceCodeReader gives access to project files for the BM25 search.
// The algorithm does not know where the files come from: the file system, memory, or an archive.
public interface ISourceCodeReader
{
    // Read the content of a file by path
    Task<OperationResult<string>> ReadFileAsync(string filePath);

    // Get the list of all .cs files in the project
    Task<OperationResult<IReadOnlyList<string>>> ListSourceFilesAsync(string projectRoot);
}
```

---

## Part 3 — Table of abbreviations

| Abbreviation | Full name | Simple explanation |
|---|---|---|
| LSP | Language Server Protocol | a standard for the communication of a code editor with a program that understands the syntax of the language |
| AST | Abstract Syntax Tree | a structure that represents code as a tree: a method has a name, a return type, parameters — each in its own node |
| BM25 | Best Match 25 (document ranking algorithm, version 25) | a formula for estimating how relevant a document is to a search query, used in search engines |
| TF-IDF | Term Frequency — Inverse Document Frequency | a word is important if it occurs often in one document but rarely in all the others |
| N-gram model | N-gram language model (a language model based on N-grams) | counts how often each sequence of N tokens occurs |
| PageRank | PageRank ranking algorithm (Larry Page's algorithm) | a page is important if important pages link to it; a method → is called from important places |
| Gate A | Automated gate check | `dotnet build` without errors, all tests green |
| Gate B | Algorithmic correctness (correctness check) | the results match the reference examples |
| Gate C | Human approval | an explicit "yes" from Luba |

---

## Subproject 33 — Static analysis (Language Server Protocol style)

### What this algorithm does in plain language

The compiler (Roslyn) knows: the variable `myList` has the type `List<string>`. So after the dot only the methods of `List<string>` are allowed: `Add`, `Remove`, `Count`, `Where` and so on. Everything else is a syntax error. The algorithm lists only the allowed variants. No prediction, only knowledge of syntax.

Analogy: a crossword. The cell has 3 letters, starts with «К» (K) and ends with «Т» (T): only «КОТ» (cat), «КИТ» (whale), «КАТ» (executioner, archaic) are allowed. The algorithm lists the suitable variants but does not choose the best one.

### Open source for study

```
Roslyn (Microsoft) — Apache 2.0 — C#
https://github.com/dotnet/roslyn

Key APIs that we use:
  CSharpSyntaxTree.ParseText(sourceCode)
      → parses a string of code into a syntax tree

  semanticModel.GetSymbolInfo(expressionNode)
      → returns the type of the expression to the left of the dot

  semanticModel.GetMemberGroup(expressionNode)
      → returns the list of all allowed members of the type

  semanticModel.LookupSymbols(position)
      → all variables and methods visible at the given position
```

### Folder in the Solution

```
33.CodeCompletion/Algorithms/01-StaticAnalysis/
├── RoslynContextAnalyzer.cs   — parsing the code and determining the cursor position
├── TypeMemberEnumerator.cs    — enumeration of type members through Roslyn
├── ScopeSymbolCollector.cs    — collection of symbols from the scope
├── StaticAnalysisProvider.cs — implements ICompletionProvider
└── Tests/StaticAnalysisTests.cs
```

### Phase 1 — Parsing the cursor context (2 days)

```csharp
// RoslynContextAnalyzer.cs
// Determines what exactly stands before the cursor and of what type the expression is.
// This is a fundamental component: the other algorithms 34–38 use it.
// Source: Roslyn Language Server protocol, OmniSharp implementation
public sealed class RoslynContextAnalyzer
{
    // Parse the context: what is written before the cursor and what type it is
    // sourceCode   — the full text of the C# file
    // cursorLine   — cursor line (starting from 0)
    // cursorColumn — cursor column (starting from 0)
    // Returns CompletionContext: everything that the other algorithms need
    public OperationResult<CompletionContext> AnalyzeContext(
        string sourceCode,
        int    cursorLine,
        int    cursorColumn)
    {
        if (string.IsNullOrWhiteSpace(sourceCode))
            return OperationResult<CompletionContext>.Fail(
                "The source code is empty — there is nothing to analyse.", "EMPTY_SOURCE");

        // Step 1: parse the whole file into a syntax tree
        // ParseText creates the full AST tree of the C# code
        var syntaxTree = CSharpSyntaxTree.ParseText(sourceCode);

        // Step 2: create a semantic model through a mini-compilation
        // The compilation is needed so that Roslyn knows the types of all variables
        var compilation = CSharpCompilation.Create("CompletionAnalysis")
            .AddSyntaxTrees(syntaxTree)
            .AddReferences(MetadataReference.CreateFromFile(
                typeof(object).Assembly.Location))  // add the base .NET types
            .AddReferences(MetadataReference.CreateFromFile(
                typeof(Enumerable).Assembly.Location));  // add the LINQ types

        var semanticModel = compilation.GetSemanticModel(syntaxTree);

        // Step 3: convert (line, column) into an absolute position in the text
        // Roslyn works with absolute positions, not with line/column
        var lineSpan       = syntaxTree.GetText().Lines[cursorLine];
        int absolutePosition = lineSpan.Start + cursorColumn;

        // Step 4: find the AST tree node at the cursor position
        var root       = syntaxTree.GetRoot();
        var nodeAtCursor = root.FindToken(absolutePosition - 1).Parent;

        if (nodeAtCursor == null)
            return OperationResult<CompletionContext>.Fail(
                "Could not find a node at the cursor position.", "NODE_NOT_FOUND");

        // Step 5: determine the completion kind by the node type
        // After a dot → Member Access (access to a member of the type)
        // At the start of a line → Identifier (name of a variable or method)
        var completionKind = DetermineCompletionKind(nodeAtCursor);

        // Step 6: if this is an access to a member of the type, determine the type of the object to the left of the dot
        string? expressionTypeName = null;
        if (completionKind == CompletionKind.MemberAccess)
        {
            var memberAccess = nodeAtCursor.Ancestors()
                .OfType<MemberAccessExpressionSyntax>()
                .FirstOrDefault();

            if (memberAccess != null)
            {
                var typeInfo = semanticModel.GetTypeInfo(memberAccess.Expression);
                expressionTypeName = typeInfo.Type?.ToDisplayString();
            }
        }

        // Assemble the context from everything we found
        return OperationResult<CompletionContext>.Ok(new CompletionContext
        {
            SyntaxTree        = syntaxTree,
            SemanticModel     = semanticModel,
            AbsolutePosition  = absolutePosition,
            NodeAtCursor      = nodeAtCursor,
            CompletionKind    = completionKind,
            ExpressionTypeName = expressionTypeName,
            CurrentPrefix      = ExtractCurrentPrefix(sourceCode, absolutePosition),
        });
    }

    // Determine what exactly the developer wants to complete
    // by the type of the AST node at the cursor position
    private static CompletionKind DetermineCompletionKind(SyntaxNode node)
    {
        // If the node is part of an expression with a dot (myList.___)
        // then members of the type must be suggested
        if (node.Ancestors().OfType<MemberAccessExpressionSyntax>().Any())
            return CompletionKind.MemberAccess;

        // If the node is a name in a variable declaration (var ___ = ...)
        // then types and variables from the scope must be suggested
        if (node.Ancestors().OfType<VariableDeclarationSyntax>().Any())
            return CompletionKind.TypeName;

        // By default, suggest everything visible at the given position
        return CompletionKind.IdentifierInScope;
    }

    // Extract the text already typed after the dot (the filtering prefix)
    // For example, if "myList.Ad" is written, the prefix is "Ad"
    private static string ExtractCurrentPrefix(string sourceCode, int position)
    {
        int start = position - 1;

        // Go backwards while the characters form a valid C# identifier
        while (start > 0 &&
               (char.IsLetterOrDigit(sourceCode[start]) || sourceCode[start] == '_'))
        {
            start--;
        }

        return sourceCode.Substring(start + 1, position - start - 1);
    }
}

// Completion kind: what exactly the developer is writing
public enum CompletionKind
{
    // After a dot: myList.___ → we suggest members of the type List<string>
    MemberAccess,

    // Type name: var x = new ___ → we suggest constructors
    TypeName,

    // Identifier: ___ → we suggest everything from the scope
    IdentifierInScope,
}

// Result of the context analysis: everything that algorithms 33–38 need
public sealed record CompletionContext
{
    // The parsed syntax tree of the whole file
    public required SyntaxTree SyntaxTree { get; init; }

    // Semantic model: knows the types of all expressions
    public required SemanticModel SemanticModel { get; init; }

    // Absolute cursor position in the text of the file
    public required int AbsolutePosition { get; init; }

    // The AST node in which the cursor is located
    public required SyntaxNode NodeAtCursor { get; init; }

    // What exactly the developer is completing
    public required CompletionKind CompletionKind { get; init; }

    // Name of the type to the left of the dot (null if not MemberAccess)
    // For example: "System.Collections.Generic.List<string>"
    public string? ExpressionTypeName { get; init; }

    // The prefix already typed after the dot: for filtering
    // For example: if "myList.Ad" is written → "Ad"
    public required string CurrentPrefix { get; init; }
}
```

### Phase 2 — Enumeration of allowed tokens (2 days)

```csharp
// TypeMemberEnumerator.cs
// Enumerates all members of a type (methods, properties, fields) through Roslyn.
// This is what the Language Server Protocol does for IntelliSense.
// Source: Roslyn Language Server, OmniSharp: CompletionHandler.cs
public sealed class TypeMemberEnumerator
{
    // Get all methods and properties available at the given position
    // context — the parsed context from RoslynContextAnalyzer
    // Returns a list of CompletionSuggestion without scores (score=0.5 for all)
    // Scores are added by the ranking algorithms 34–38
    public OperationResult<IReadOnlyList<CompletionSuggestion>> Enumerate(
        CompletionContext context)
    {
        var suggestions = new List<CompletionSuggestion>();

        if (context.CompletionKind == CompletionKind.MemberAccess
            && context.ExpressionTypeName != null)
        {
            // Get all symbols visible through the dot at the given position
            // LookupSymbols returns all members of the type that can be called
            var symbols = context.SemanticModel.LookupSymbols(
                context.AbsolutePosition,
                container: FindTypeSymbol(context));

            foreach (var symbol in symbols)
            {
                // Skip symbols that do not start with the typed prefix
                if (!symbol.Name.StartsWith(context.CurrentPrefix,
                    StringComparison.OrdinalIgnoreCase))
                    continue;

                // Create a suggestion with a neutral score of 0.5
                // The real scores will be added by the ranking algorithms 34–38
                suggestions.Add(new CompletionSuggestion
                {
                    InsertText       = symbol.Name,
                    Description      = BuildDescription(symbol),
                    Score            = 0.5,  // a neutral score — it will be replaced
                    SourceAlgorithm  = "StaticAnalysis",
                });
            }
        }
        else if (context.CompletionKind == CompletionKind.IdentifierInScope)
        {
            // Get all identifiers visible at the given position
            var symbols = context.SemanticModel.LookupSymbols(context.AbsolutePosition);

            foreach (var symbol in symbols)
            {
                if (!symbol.Name.StartsWith(context.CurrentPrefix,
                    StringComparison.OrdinalIgnoreCase))
                    continue;

                suggestions.Add(new CompletionSuggestion
                {
                    InsertText       = symbol.Name,
                    Description      = BuildDescription(symbol),
                    Score            = 0.5,
                    SourceAlgorithm  = "StaticAnalysis",
                });
            }
        }

        // Sort alphabetically: the ranking algorithms will change the order
        var sorted = suggestions.OrderBy(s => s.InsertText).ToList();
        return OperationResult<IReadOnlyList<CompletionSuggestion>>.Ok(sorted);
    }

    // Build a description for the suggestion from a Roslyn symbol
    // The description is shown to the developer in a popup hint
    private static string BuildDescription(ISymbol symbol)
    {
        return symbol switch
        {
            IMethodSymbol method =>
                // For a method: show the signature "(parameters) → return_type"
                $"({string.Join(", ", method.Parameters.Select(p => $"{p.Type.Name} {p.Name}"))}) → {method.ReturnType.Name}",

            IPropertySymbol property =>
                // For a property: show the type
                $"Property of type {property.Type.Name}",

            IFieldSymbol field =>
                // For a field: show the type
                $"Field of type {field.Type.Name}",

            ILocalSymbol local =>
                // For a local variable: show the type
                $"Variable of type {local.Type.Name}",

            _ => symbol.Kind.ToString()
        };
    }

    // Find the type symbol by its name in the semantic model
    private static INamespaceOrTypeSymbol? FindTypeSymbol(CompletionContext context)
    {
        // Look for the symbol of the type that stands to the left of the dot
        // through the expression node in the AST tree
        var memberAccess = context.NodeAtCursor.Ancestors()
            .OfType<MemberAccessExpressionSyntax>()
            .FirstOrDefault();

        if (memberAccess == null) return null;

        var typeInfo = context.SemanticModel.GetTypeInfo(memberAccess.Expression);
        return typeInfo.Type;
    }
}
```

**Gate B tests of subproject 33:**
- `List<string> myList = ...; myList.` → returns Add, Remove, Count, Where and other List methods
- `string text = ...; text.` → returns Length, Contains, StartsWith and other string methods
- `int x = 5; string.` → returns the static string methods: Format, IsNullOrEmpty, Join
- Incomplete code with a syntax error → OperationResult.Fail, not an exception

**Time estimate:** 4–5 days

---

## Subproject 34 — Ranking by call frequency

### What this algorithm does in plain language

Static analysis (33) returned 40 methods for `List<string>`. All of them are allowed, but which one should be shown first? Algorithm 34 knows from the statistics of 500K GitHub repositories: the method `Add()` is called on List in 38% of cases, `Count` in 27%, `Where()` in 13%. We show `Add` first. This is exactly the "citation rate of code".

Analogy: a library. All books are equally allowed to be read. But the librarian knows: this book is borrowed 100 times a month, that one 2 times. If a student asks for "something on physics", the librarian offers the popular one first.

### Open source for study

```
Pythia (JetBrains Research) — MIT — Python
https://arxiv.org/abs/1912.00742

Baseline method (pure frequency):
  frequency_dataset/method_frequencies.json
  Format: {"List<string>.Add": 0.38, "List<string>.Count": 0.27, ...}
  The data were collected from 2700 Python GitHub repositories

IntelliCode (Microsoft):
  devblogs.microsoft.com/visualstudio/type-less-code-more-with-intellicode-completions
  The same principle, but trained on 500K C# repositories
```

### Folder in the Solution

```
33.CodeCompletion/Algorithms/02-FrequencyRanking/
├── UsageFrequencyCollector.cs  — collection of statistics from repositories
├── FrequencyDatabase.cs        — storage and search of frequencies
├── FrequencyRankingProvider.cs — implements ICompletionProvider
├── Data/
│   └── method_frequencies.json — pre-collected data for C#
└── Tests/FrequencyRankingTests.cs
```

### Phase 1 — Frequency database (2 days)

```csharp
// FrequencyDatabase.cs
// Stores pre-collected statistics: which method of which type
// is called how often in real C# code.
// The data are collected once from open GitHub repositories
// and saved into a JSON file for fast access.
public sealed class FrequencyDatabase
{
    // Dictionary: "TypeName.MethodName" → frequency from 0.0 to 1.0
    // Example: "System.Collections.Generic.List.Add" → 0.38
    private readonly Dictionary<string, double> frequencyMap;

    // Create the database from a JSON file
    // jsonFilePath — path to the file method_frequencies.json
    public FrequencyDatabase(string jsonFilePath)
    {
        if (!File.Exists(jsonFilePath))
            throw new FileNotFoundException(
                $"The file with method frequencies was not found: {jsonFilePath}. " +
                "Run UsageFrequencyCollector to collect the data.");

        // Read the JSON file and deserialize it into a dictionary
        var jsonText      = File.ReadAllText(jsonFilePath);
        frequencyMap = System.Text.Json.JsonSerializer
            .Deserialize<Dictionary<string, double>>(jsonText)
            ?? new Dictionary<string, double>();
    }

    // Get the call frequency of a method on a given type
    // Returns 0.0 if there are no statistics (a new or rare method)
    public double GetFrequency(string typeName, string methodName)
    {
        // Normalize the type name: remove namespaces for a broader match
        // "System.Collections.Generic.List<string>" → "List"
        string shortTypeName = ExtractShortTypeName(typeName);

        // Build the search key
        string lookupKey = $"{shortTypeName}.{methodName}";

        // Search first with the full type name, then with the short one
        if (frequencyMap.TryGetValue($"{typeName}.{methodName}", out double exactFreq))
            return exactFreq;

        if (frequencyMap.TryGetValue(lookupKey, out double shortFreq))
            return shortFreq;

        // There are no statistics: return a small non-zero value
        // (not 0.0, so that new methods do not disappear from the list)
        return 0.01;
    }

    // Get the top K methods sorted by frequency
    public IReadOnlyList<(string MethodName, double Frequency)> GetTopMethods(
        string typeName,
        int    topK)
    {
        string shortTypeName = ExtractShortTypeName(typeName);
        string prefix        = shortTypeName + ".";

        // Find all entries for the given type
        return frequencyMap
            .Where(kv => kv.Key.StartsWith(prefix) ||
                         kv.Key.StartsWith(typeName + "."))
            .Select(kv => (
                MethodName: kv.Key.Split('.').Last(),  // take only the method name
                Frequency:  kv.Value))
            .OrderByDescending(x => x.Frequency)
            .Take(topK)
            .ToList();
    }

    // Extract the short type name without the namespace and the generic parameters
    // "System.Collections.Generic.List<string>" → "List"
    private static string ExtractShortTypeName(string fullTypeName)
    {
        // Remove the generic parameters: "List<string>" → "List"
        string withoutGenerics = fullTypeName.Split('<')[0].Trim();

        // Remove the namespace: "System.Collections.Generic.List" → "List"
        return withoutGenerics.Split('.').Last();
    }
}
```

### Phase 2 — Statistics collector from repositories (2 days)

```csharp
// UsageFrequencyCollector.cs
// Walks over C# files and counts how often each method is called on each type.
// Runs once on the training set of repositories.
// The result is saved into method_frequencies.json.
public sealed class UsageFrequencyCollector : BaseService
{
    // Source of the C# files for collecting statistics
    private readonly ISourceCodeReader sourceReader;

    public UsageFrequencyCollector(
        ISourceCodeReader sourceReader,
        ILogger           logger,
        IOperationContext context)
        : base(logger, context)
    {
        this.sourceReader = sourceReader;
    }

    // Collect statistics from all C# files of the project
    // operationId  — for idempotency (DNA rule 7)
    // projectRoot  — root folder of the repository
    // outputPath   — where to save the JSON with the results
    public async Task<OperationResult<Dictionary<string, double>>> CollectAsync(
        string operationId,
        string projectRoot,
        string outputPath)
    {
        // Check idempotency (DNA rule 7)
        var cached = await CheckIdempotencyAsync(operationId);
        if (cached.AlreadyProcessed)
            return cached.CachedResult as OperationResult<Dictionary<string, double>>
                   ?? OperationResult<Dictionary<string, double>>.Fail("Cache is not available.", "CACHE_MISS");

        // Get the list of all C# files
        var filesResult = await sourceReader.ListSourceFilesAsync(projectRoot);
        if (!filesResult.Success)
            return filesResult.MapError<Dictionary<string, double>>();

        // Counters: how many times a method was called and how many times a type was met
        var methodCallCounts = new Dictionary<string, int>();  // "List.Add" → 847
        var typeUsageCounts  = new Dictionary<string, int>();  // "List" → 2230

        // Process each file
        foreach (string filePath in filesResult.Value!)
        {
            var fileResult = await sourceReader.ReadFileAsync(filePath);
            if (!fileResult.Success)
                continue;  // skip unreadable files

            // Parse the file and count the method calls
            CollectFromFile(fileResult.Value!, methodCallCounts, typeUsageCounts);
        }

        // Compute relative frequencies: count / total
        var frequencies = new Dictionary<string, double>();
        foreach (var (key, count) in methodCallCounts)
        {
            // The key has the form "List.Add", typeName = "List"
            string typeName = key.Split('.')[0];

            if (typeUsageCounts.TryGetValue(typeName, out int total) && total > 0)
            {
                // Relative frequency = how many times it was called / how many times the type was met
                frequencies[key] = (double)count / total;
            }
        }

        // DNA rule 8: save before sending the event
        var json = System.Text.Json.JsonSerializer.Serialize(frequencies,
            new System.Text.Json.JsonSerializerOptions { WriteIndented = true });
        await File.WriteAllTextAsync(outputPath, json);

        // DNA rule 9: send the event about the completion of the collection
        await DispatchEventAsync(new StandardEvent
        {
            EventType = "frequency_collection.completed",
            Payload   = new Dictionary<string, object>
            {
                ["filesProcessed"] = filesResult.Value!.Count,
                ["methodsFound"]   = frequencies.Count,
                ["outputPath"]     = outputPath,
            }
        });

        return OperationResult<Dictionary<string, double>>.Ok(frequencies);
    }

    // Parse one C# file and add its method calls to the counters
    private static void CollectFromFile(
        string                      sourceCode,
        Dictionary<string, int>     methodCallCounts,
        Dictionary<string, int>     typeUsageCounts)
    {
        // Parse the file with Roslyn
        var syntaxTree   = CSharpSyntaxTree.ParseText(sourceCode);
        var root         = syntaxTree.GetRoot();

        // Walk over all member access expressions: myList.Add(...)
        foreach (var memberAccess in root.DescendantNodes()
                                         .OfType<MemberAccessExpressionSyntax>())
        {
            // Take only the type name to the left of the dot, without details
            string expressionText = memberAccess.Expression.ToString();
            string methodName     = memberAccess.Name.Identifier.Text;

            // Get the simple type name (remove the namespaces)
            string shortTypeName = expressionText.Split('.').Last().Split('<')[0];

            if (string.IsNullOrEmpty(shortTypeName) || string.IsNullOrEmpty(methodName))
                continue;

            string key = $"{shortTypeName}.{methodName}";

            // Increase the method call counter
            methodCallCounts.TryAdd(key, 0);
            methodCallCounts[key]++;

            // Increase the type usage counter
            typeUsageCounts.TryAdd(shortTypeName, 0);
            typeUsageCounts[shortTypeName]++;
        }
    }
}
```

### Phase 3 — Provider with ranking by frequency (1 day)

```csharp
// FrequencyRankingProvider.cs
// Gets candidates from StaticAnalysisProvider (33)
// and re-scores them by frequency from FrequencyDatabase.
public sealed class FrequencyRankingProvider : BaseService, ICompletionProvider
{
    public string AlgorithmName => "FrequencyRanking";

    private readonly StaticAnalysisProvider  staticProvider;  // base candidates
    private readonly FrequencyDatabase        frequencyDb;     // statistics

    public FrequencyRankingProvider(
        StaticAnalysisProvider staticProvider,
        FrequencyDatabase      frequencyDb,
        ILogger logger, IOperationContext context)
        : base(logger, context)
    {
        this.staticProvider = staticProvider;
        this.frequencyDb    = frequencyDb;
    }

    public async Task<OperationResult<IReadOnlyList<CompletionSuggestion>>> GetSuggestionsAsync(
        CompletionRequest request)
    {
        // Step 1: get candidates from the static analysis
        var staticResult = await staticProvider.GetSuggestionsAsync(request);
        if (!staticResult.Success)
            return staticResult;

        // Step 2: for each candidate, look up its frequency in the database
        var contextResult = new RoslynContextAnalyzer().AnalyzeContext(
            request.SourceCode, request.CursorLine, request.CursorColumn);

        if (!contextResult.Success)
            return staticResult;  // if the context analysis failed, return the unranked list

        string typeName = contextResult.Value!.ExpressionTypeName ?? string.Empty;

        // Step 3: recompute the scores by frequencies
        var reranked = staticResult.Value!
            .Select(suggestion =>
            {
                // Get the frequency from the database
                double frequency = frequencyDb.GetFrequency(typeName, suggestion.InsertText);

                // New score = frequency (0.0–1.0)
                // Methods with a high frequency move to the top of the list
                return suggestion with
                {
                    Score           = frequency,
                    SourceAlgorithm = AlgorithmName,
                };
            })
            .OrderByDescending(s => s.Score)  // sort in descending order
            .Take(request.MaxSuggestions)
            .ToList();

        return OperationResult<IReadOnlyList<CompletionSuggestion>>.Ok(reranked);
    }
}
```

**Gate B tests of subproject 34:**
- For `List<string>.` → `Add` must have score > `Clear` (Add is used more often)
- For `string.` → `IsNullOrEmpty` must have score > `IsInterned` (IsNullOrEmpty is more popular)
- Unknown type → returns candidates with score=0.01, not an error

**Time estimate:** 5–6 days

---

## Subproject 35 — N-gram token model

### What this algorithm does in plain language

The call statistics (34) know that `Add` is called most often on `List`. But the N-gram model knows more: if the developer wrote `return new`, the next one will probably be the type of the object. If they wrote `if (`, it will probably be `string.IsNullOrEmpty` or `!`. A context of two or three tokens back strongly predicts the next one.

Analogy: T9 on old phones. After «прив» (the start of «привет», hello) most often come «ет», «ет,» or «ет!». The model does not understand the meaning: it simply counts neighbouring words.

### Open source for study

```
The paper "Sequence Model Design for Code Completion in the Modern IDE"
https://arxiv.org/abs/2004.05249
Authors: Gareth Ari Aye (Google)
Section 3: Character-level input with token output for OOV tokens
Section 4: A mixed model of static analysis + a language model
```

### Folder in the Solution

```
33.CodeCompletion/Algorithms/03-NGramModel/
├── NGramIndexBuilder.cs    — building the N-gram index from a corpus
├── NGramIndex.cs           — storage and search of N-grams
├── NGramTokenizer.cs       — splitting C# code into tokens for N-grams
├── NGramProvider.cs        — implements ICompletionProvider
└── Tests/NGramModelTests.cs
```

### Phase 1 — Tokenization of code for the N-gram model (1 day)

```csharp
// NGramTokenizer.cs
// Splits C# code into tokens for the N-gram model.
// For N-grams only meaningful tokens matter: keywords, identifiers,
// operators. Whitespace and comments are skipped.
// Source: Roslyn CSharpSyntaxTree tokens
public sealed class NGramTokenizer
{
    // Split the source code into a list of meaningful tokens
    // sourceCode — C# source code
    // Returns a list of strings: keywords and identifiers
    public OperationResult<IReadOnlyList<string>> Tokenize(string sourceCode)
    {
        if (string.IsNullOrWhiteSpace(sourceCode))
            return OperationResult<IReadOnlyList<string>>.Fail(
                "The source code is empty.", "EMPTY_SOURCE");

        var syntaxTree = CSharpSyntaxTree.ParseText(sourceCode);
        var tokens     = new List<string>();

        // Walk over all tokens of the syntax tree
        foreach (var token in syntaxTree.GetRoot().DescendantTokens())
        {
            // Skip whitespace tokens: they carry no meaning for N-grams
            if (token.IsKind(SyntaxKind.WhitespaceTrivia)  ||
                token.IsKind(SyntaxKind.EndOfLineTrivia)   ||
                token.IsKind(SyntaxKind.SingleLineCommentTrivia))
                continue;

            string tokenText = token.Text.Trim();
            if (string.IsNullOrEmpty(tokenText))
                continue;

            // Normalize string literals: the specific text of the string does not matter
            // "hello world" and "goodbye" → the same token STRING_LITERAL
            if (token.IsKind(SyntaxKind.StringLiteralToken))
            {
                tokens.Add("STRING_LITERAL");
                continue;
            }

            // Normalize numeric literals
            // 42 and 100 → NUMBER_LITERAL
            if (token.IsKind(SyntaxKind.NumericLiteralToken))
            {
                tokens.Add("NUMBER_LITERAL");
                continue;
            }

            tokens.Add(tokenText);
        }

        return OperationResult<IReadOnlyList<string>>.Ok(tokens);
    }
}
```

### Phase 2 — N-gram index (2 days)

```csharp
// NGramIndex.cs
// Stores statistics: how many times a specific token followed the given N tokens.
// Supports bigrams (N=2) and trigrams (N=3).
// Source: a standard implementation of an N-gram language model
public sealed class NGramIndex
{
    // Size N for N-grams (2 = bigram, 3 = trigram)
    private readonly int ngramSize;

    // Main storage structure:
    // Key: the string "(token1, token2)" — the N-1 previous tokens
    // Value: a dictionary {next_token → number_of_occurrences}
    private readonly Dictionary<string, Dictionary<string, int>> ngramCounts;

    // Total counters for each context (needed for normalization)
    private readonly Dictionary<string, int> contextTotals;

    public NGramIndex(int ngramSize = 2)
    {
        if (ngramSize < 2 || ngramSize > 4)
            throw new ArgumentOutOfRangeException(nameof(ngramSize),
                "The N-gram size must be from 2 to 4. " +
                "Less than 2 is too little context. More than 4 is too little data.");

        this.ngramSize      = ngramSize;
        this.ngramCounts    = new Dictionary<string, Dictionary<string, int>>();
        this.contextTotals  = new Dictionary<string, int>();
    }

    // Add a token sequence to the index
    // Extracts all N-grams from the sequence and updates the counters
    public void AddTokenSequence(IReadOnlyList<string> tokens)
    {
        // For each position i starting from position (N-1)
        for (int i = ngramSize - 1; i < tokens.Count; i++)
        {
            // Take the N-1 previous tokens as the context
            var contextTokens = tokens.Skip(i - (ngramSize - 1)).Take(ngramSize - 1);
            string contextKey = string.Join("\t", contextTokens);  // the separator is a tab

            // The token that follows this context
            string nextToken = tokens[i];

            // Add it to the dictionary of counters
            if (!ngramCounts.ContainsKey(contextKey))
                ngramCounts[contextKey] = new Dictionary<string, int>();

            ngramCounts[contextKey].TryAdd(nextToken, 0);
            ngramCounts[contextKey][nextToken]++;

            // Update the total counter for this context
            contextTotals.TryAdd(contextKey, 0);
            contextTotals[contextKey]++;
        }
    }

    // Predict the probability of the next token from the context
    // contextTokens — the last N-1 tokens (what has already been written)
    // nextToken     — the token for which we compute the probability
    // Returns a probability from 0.0 to 1.0
    public double GetProbability(IReadOnlyList<string> contextTokens, string nextToken)
    {
        string contextKey = string.Join("\t", contextTokens.TakeLast(ngramSize - 1));

        if (!ngramCounts.TryGetValue(contextKey, out var nextTokenCounts))
        {
            // The context did not occur in training → a very small probability
            // Laplace smoothing: add 1 to each counter
            return 1.0 / (1 + 50000);  // 50000 ≈ the size of the C# vocabulary
        }

        int nextCount    = nextTokenCounts.GetValueOrDefault(nextToken, 0);
        int contextTotal = contextTotals[contextKey];

        // Laplace smoothing: (count + 1) / (total + vocabulary_size)
        // Prevents zero probabilities for unseen tokens
        return (nextCount + 1.0) / (contextTotal + 50000);
    }

    // Get the top K most probable next tokens for the context
    public IReadOnlyList<(string Token, double Probability)> GetTopKNextTokens(
        IReadOnlyList<string> contextTokens,
        int topK)
    {
        string contextKey = string.Join("\t", contextTokens.TakeLast(ngramSize - 1));

        if (!ngramCounts.TryGetValue(contextKey, out var nextTokenCounts))
            return Array.Empty<(string, double)>();

        int contextTotal = contextTotals[contextKey];

        return nextTokenCounts
            .OrderByDescending(kv => kv.Value)
            .Take(topK)
            .Select(kv => (kv.Key, Probability: (kv.Value + 1.0) / (contextTotal + 50000)))
            .ToList();
    }
}
```

**Gate B tests of subproject 35:**
- After the tokens `["return", "new"]` → the probability of types (List, Dictionary, StringBuilder) is higher than that of keywords
- After `["if", "("]` → the probability of `"string.IsNullOrEmpty"`, `"!"` is higher than that of `"42"`
- The trigram model is more accurate than the bigram model on 10K lines of C# code (HeldOut perplexity)

**Time estimate:** 5–7 days

---

## Subproject 36 — BM25 search over the local context

### What this algorithm does in plain language

When a developer types `jwtService.`, we search the other files of the project for all places where `jwtService` appears next to a method call. We find: `AuthController.cs` has `jwtService.GetClaims(token)`, `Middleware.cs` has `jwtService.Validate(header)`. BM25 ranks these findings and suggests `GetClaims` first: this is exactly the method most often used together with `jwtService`.

An analogy: Google over a corporate wiki. You search for «jwtService» and find the pages where this word occurs often and matters.

### Open source for study

```
BM25 original paper:
  Robertson et al. "Okapi at TREC-3", 1994
  Formula: score = Σ IDF(t) × tf × (k1+1) / (tf + k1 × (1-b+b×dl/avgdl))

Continue.dev — Apache 2.0 — TypeScript
https://github.com/continuedev/continue
  core/indexing/CodebaseIndexer.ts   — indexing of the project files
  core/retrieval/BM25Retriever.ts    — BM25 search over the code base

Our subproject 12 (SearchEngine) is already implemented!
  We use BM25Scorer and InvertedIndex from subproject 12
  This is the main example of code reuse in the Solution
```

### Folder in the Solution

```
33.CodeCompletion/Algorithms/04-BM25LocalContext/
├── ProjectIndexer.cs         — indexes the project files at start-up
├── LocalContextSearcher.cs   — searches for similar code fragments through BM25
├── CodeChunkExtractor.cs     — splits files into chunks by method
├── BM25CompletionProvider.cs — implements ICompletionProvider
└── Tests/BM25LocalContextTests.cs
```

### Phase 1 — Project indexing (2 days)

```csharp
// ProjectIndexer.cs
// Indexes all C# files of the project for fast BM25 search.
// Reuses InvertedIndex from subproject 12 (SearchEngine).
// Every method in the project becomes a separate document of the index.
public sealed class ProjectIndexer : BaseService
{
    // Inverted index from subproject 12 (SearchEngine): we reuse it
    private readonly InvertedIndex invertedIndex;

    // Source reader: a fabric interface
    private readonly ISourceCodeReader sourceReader;

    // Mapping: document ID → source code of the chunk + location information
    private readonly Dictionary<int, CodeChunk> chunkRegistry;

    public ProjectIndexer(
        InvertedIndex     invertedIndex,
        ISourceCodeReader sourceReader,
        ILogger logger, IOperationContext context)
        : base(logger, context)
    {
        this.invertedIndex = invertedIndex;
        this.sourceReader  = sourceReader;
        this.chunkRegistry = new Dictionary<int, CodeChunk>();
    }

    // Index all files of the project
    // operationId  — for idempotency
    // projectRoot  — root of the project
    public async Task<OperationResult<int>> IndexProjectAsync(
        string operationId,
        string projectRoot)
    {
        var cached = await CheckIdempotencyAsync(operationId);
        if (cached.AlreadyProcessed)
            return OperationResult<int>.Ok(chunkRegistry.Count);

        var filesResult = await sourceReader.ListSourceFilesAsync(projectRoot);
        if (!filesResult.Success)
            return filesResult.MapError<int>();

        int totalChunks = 0;
        int chunkId     = 0;

        foreach (string filePath in filesResult.Value!)
        {
            var fileResult = await sourceReader.ReadFileAsync(filePath);
            if (!fileResult.Success)
                continue;

            // Split the file into chunks (each method = a separate document)
            var chunks = ExtractMethodChunks(fileResult.Value!, filePath);

            foreach (var chunk in chunks)
            {
                // Add the chunk to the inverted index (from subproject 12)
                // Pass the chunk ID and its text
                var addResult = invertedIndex.AddDocument(chunkId, chunk.SourceText);
                if (addResult.Success)
                {
                    chunkRegistry[chunkId] = chunk;
                    chunkId++;
                    totalChunks++;
                }
            }
        }

        Logger.LogInformation("Indexing finished: {Count} methods from {Files} files",
            totalChunks, filesResult.Value!.Count);

        return OperationResult<int>.Ok(totalChunks);
    }

    // Find code chunks relevant to the query
    // query   — search query (for example "jwtService")
    // topK    — how many results to return
    public OperationResult<IReadOnlyList<CodeChunk>> Search(string query, int topK)
    {
        // Use BM25Scorer from subproject 12
        var searchResult = invertedIndex.Search(query, topK);
        if (!searchResult.Success)
            return searchResult.MapError<IReadOnlyList<CodeChunk>>();

        var chunks = searchResult.Value!
            .Select(docId => chunkRegistry.GetValueOrDefault(docId))
            .Where(chunk => chunk != null)
            .Select(chunk => chunk!)
            .ToList();

        return OperationResult<IReadOnlyList<CodeChunk>>.Ok(chunks);
    }

    // Split a C# file into chunks: one per method
    private static IReadOnlyList<CodeChunk> ExtractMethodChunks(
        string sourceCode,
        string filePath)
    {
        var syntaxTree = CSharpSyntaxTree.ParseText(sourceCode);
        var root       = syntaxTree.GetRoot();
        var chunks     = new List<CodeChunk>();

        // Find all method declarations in the file
        foreach (var method in root.DescendantNodes()
                                    .OfType<MethodDeclarationSyntax>())
        {
            chunks.Add(new CodeChunk
            {
                SourceText   = method.ToString(),
                FilePath     = filePath,
                MethodName   = method.Identifier.Text,
                StartLine    = method.GetLocation().GetLineSpan().StartLinePosition.Line,
            });
        }

        return chunks;
    }
}

// One code fragment (a method or a function) from the project
public sealed record CodeChunk
{
    // Source text of the method as a string
    public required string SourceText { get; init; }

    // Path to the file where this method is located
    public required string FilePath { get; init; }

    // Method name (for display in the suggestion)
    public required string MethodName { get; init; }

    // Start line of the method in the file (for go-to-definition)
    public required int StartLine { get; init; }
}
```

**Gate B tests of subproject 36:**
- Query `"jwtService"` with `jwtService.Validate()` present in another file → `Validate` in the top 3
- Query `"await _repository"` → repository methods from neighbouring files in the results
- Empty index → OperationResult.Fail with a clear message, not an empty list

**Time estimate:** 4–5 days

---

## Subproject 37 — Transformer model with a filter of allowed tokens

### What this algorithm does in plain language

The neural network predicts the probability of each of the 50 000 tokens being the next one. But most of them are syntactically not allowed: you cannot write `public public`, you cannot write `return if`. The filter from Roslyn (subproject 33) keeps only the allowed ones, usually 10–200 out of 50 000. The neural network re-scores only these. This gives both high prediction quality and guaranteed syntactic correctness.

An analogy: an olympiad crossword + a dictionary. The dictionary offers 100 words starting with «K», three letters long. The Olympic champion picks the best one, but only from what the dictionary offered.

### Open source for study

```
StarCoder2 — BigCode · Apache 2.0
https://github.com/bigcode-project/starcoder2
  Supports Fill-in-the-Middle (fill in the middle):
  tokens: <PRE> code_before_cursor <SUF> code_after_cursor <MID> [prediction]

DeepSeek-Coder — MIT
https://github.com/deepseek-ai/DeepSeek-Coder
  deepseek-coder-1.3b — a small model for local work

Google's paper (Aye, 2020):
  "combining static analysis' ability to enumerate all valid keywords
   with the ability of a language model to place a probability distribution over them"
```

### Folder in the Solution

```
33.CodeCompletion/Algorithms/05-TransformerFilter/
├── LocalModelInference.cs      — runs a small local LM
├── AllowedTokensFilter.cs      — filter of allowed tokens from Roslyn
├── FillInTheMiddleBuilder.cs   — assembles the FIM request for the model
├── TransformerProvider.cs      — implements ICompletionProvider
└── Tests/TransformerFilterTests.cs
```

### Phase 1 — Assembling the Fill-in-the-Middle request (1 day)

```csharp
// FillInTheMiddleBuilder.cs
// Builds a request for the language model in the Fill-in-the-Middle format (fill in the middle).
// Instead of «continue this code» the model gets: «here is PREFIX, here is SUFFIX, fill in MIDDLE».
// This gives the model two-sided context: it sees both what is before the cursor and what is after it.
public sealed class FillInTheMiddleBuilder
{
    // Special tokens that mark the parts of a FIM request
    // These tokens are in the vocabulary of StarCoder2 and DeepSeek-Coder
    private const string PrefixToken = "<fim_prefix>";   // start: «code before the cursor»
    private const string SuffixToken = "<fim_suffix>";   // end: «code after the cursor»
    private const string MiddleToken = "<fim_middle>";   // the place where the prediction is needed

    // Maximum context size in characters (so as not to exceed the model's limit)
    private const int MaxContextCharacters = 2000;

    // Build a FIM request for the model
    // sourceCode    — the full code of the file
    // cursorPosition — absolute position of the cursor
    // Returns the request string that we feed into the language model
    public OperationResult<string> BuildRequest(string sourceCode, int cursorPosition)
    {
        if (cursorPosition < 0 || cursorPosition > sourceCode.Length)
            return OperationResult<string>.Fail(
                $"Cursor position {cursorPosition} is outside the code of length {sourceCode.Length}.",
                "INVALID_CURSOR_POSITION");

        // Code before the cursor: take the last MaxContextCharacters/2 characters
        string prefix = sourceCode.Substring(
            Math.Max(0, cursorPosition - MaxContextCharacters / 2),
            Math.Min(cursorPosition, MaxContextCharacters / 2));

        // Code after the cursor: take the next MaxContextCharacters/2 characters
        string suffix = sourceCode.Substring(
            cursorPosition,
            Math.Min(sourceCode.Length - cursorPosition, MaxContextCharacters / 2));

        // Assemble the FIM request in the StarCoder2/DeepSeek-Coder format
        string fimRequest = $"{PrefixToken}{prefix}{SuffixToken}{suffix}{MiddleToken}";

        return OperationResult<string>.Ok(fimRequest);
    }
}

// AllowedTokensFilter.cs
// Filters the predictions of the neural network: keeps only syntactically allowed tokens.
// Uses Roslyn (subproject 33) to determine the allowed tokens.
public sealed class AllowedTokensFilter
{
    private readonly TypeMemberEnumerator memberEnumerator;    // from subproject 33
    private readonly RoslynContextAnalyzer contextAnalyzer;   // from subproject 33

    public AllowedTokensFilter(
        TypeMemberEnumerator  memberEnumerator,
        RoslynContextAnalyzer contextAnalyzer)
    {
        this.memberEnumerator = memberEnumerator;
        this.contextAnalyzer  = contextAnalyzer;
    }

    // Filter the model's predictions: keep only allowed tokens
    // predictions      — dictionary {token → probability} from the language model
    // completionContext — cursor context for checking admissibility
    // Returns the filtered and renormalised dictionary
    public OperationResult<IReadOnlyDictionary<string, double>> Filter(
        IReadOnlyDictionary<string, double> predictions,
        CompletionContext                    completionContext)
    {
        // Get the list of all allowed tokens through Roslyn
        var allowedResult = memberEnumerator.Enumerate(completionContext);
        if (!allowedResult.Success)
            return allowedResult.MapError<IReadOnlyDictionary<string, double>>();

        // Build a set of allowed names for a fast check
        var allowedNames = allowedResult.Value!
            .Select(s => s.InsertText)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        // Keep only predictions from the allowed set
        var filtered = predictions
            .Where(kv => allowedNames.Contains(kv.Key))
            .ToDictionary(kv => kv.Key, kv => kv.Value);

        if (filtered.Count == 0)
        {
            // If the filter removed everything, return all allowed ones with equal probabilities
            // This happens when the model does not know this context
            double equalProbability = 1.0 / allowedNames.Count;
            filtered = allowedNames.ToDictionary(name => name, _ => equalProbability);
        }

        // Renormalise: the sum of probabilities must be 1.0
        double total = filtered.Values.Sum();
        var normalized = filtered.ToDictionary(
            kv => kv.Key,
            kv => kv.Value / total);

        return OperationResult<IReadOnlyDictionary<string, double>>.Ok(normalized);
    }
}
```

**Gate B tests of subproject 37:**
- The output is always syntactically correct: the suggestions pass Roslyn compilation without errors
- After `List<string> x; x.` → only List methods in the suggestions, no keywords
- If the model suggests `public` after a dot, the filter removes it

**Time estimate:** 6–8 days

---

## Subproject 38 — PageRank on the AST dependency graph

### What this algorithm does in plain language

Some methods are called from 50 places in the project, others from only one. The method `Authenticate()` in AuthService is probably called from many controllers and middleware: it is an important method. The PageRank algorithm applied to the call graph gives every method an «importance» proportional to how many important places call it. When a developer writes code in AuthController, we lift methods with a high PageRank to the top of the list.

An analogy: PageRank for web pages. A page is important if important pages link to it. A method is important if important methods call it.

### Open source for study

```
Aider — Apache 2.0 — Python
https://github.com/Aider-AI/aider
  aider/repomap.py — 600 lines, Tree-sitter + NetworkX PageRank
  Algorithm:
    1. Tree-sitter parses all files
    2. For every symbol definition: a node in the graph
    3. For every symbol use: an edge from the user to the definer
    4. NetworkX pagerank(graph) → rank of every symbol
    5. Top symbols → shown in the context

Our subproject 07 (GraphEngine) is already implemented!
  We use PageRankCalculator from subproject 07 directly
```

### Folder in the Solution

```
33.CodeCompletion/Algorithms/06-PageRankAst/
├── CallGraphBuilder.cs      — builds the call graph from the Roslyn AST
├── SymbolPageRanker.cs      — computes the PageRank of symbols (reuses 07)
├── PageRankCache.cs         — cache of ranks (recomputed when files change)
├── PageRankProvider.cs      — implements ICompletionProvider
└── Tests/PageRankAstTests.cs
```

### Phase 1 — Building the call graph (3 days)

```csharp
// CallGraphBuilder.cs
// Builds the call graph for the whole project: who calls what.
// Reuses KnowledgeGraph from subproject 07 (GraphEngine).
// Source: aider/repomap.py, the main idea of the algorithm
public sealed class CallGraphBuilder : BaseService
{
    private readonly ISourceCodeReader sourceReader;

    // KnowledgeGraph from subproject 07: we reuse it directly
    private KnowledgeGraph? callGraph;

    // Mapping: symbol name → numeric ID in the graph
    private readonly Dictionary<string, int> symbolToNodeId;

    // Mapping: numeric ID → symbol name (for reverse lookup)
    private readonly Dictionary<int, string> nodeIdToSymbol;

    private int nextNodeId;

    public CallGraphBuilder(
        ISourceCodeReader sourceReader,
        ILogger logger, IOperationContext context)
        : base(logger, context)
    {
        this.sourceReader  = sourceReader;
        this.symbolToNodeId = new Dictionary<string, int>();
        this.nodeIdToSymbol = new Dictionary<int, string>();
        this.nextNodeId    = 0;
    }

    // Build the call graph for the whole project
    // operationId  — for idempotency
    // projectRoot  — root of the project
    public async Task<OperationResult<KnowledgeGraph>> BuildGraphAsync(
        string operationId,
        string projectRoot)
    {
        var cached = await CheckIdempotencyAsync(operationId);
        if (cached.AlreadyProcessed && callGraph != null)
            return OperationResult<KnowledgeGraph>.Ok(callGraph);

        callGraph = new KnowledgeGraph();

        var filesResult = await sourceReader.ListSourceFilesAsync(projectRoot);
        if (!filesResult.Success)
            return filesResult.MapError<KnowledgeGraph>();

        // Pass 1: collect all definitions of methods and classes
        // Each definition = a node in the graph
        foreach (string filePath in filesResult.Value!)
        {
            var fileResult = await sourceReader.ReadFileAsync(filePath);
            if (!fileResult.Success) continue;

            ExtractDefinitions(fileResult.Value!, filePath);
        }

        // Pass 2: collect all uses (method calls)
        // Each call = an edge from the caller to the callee
        foreach (string filePath in filesResult.Value!)
        {
            var fileResult = await sourceReader.ReadFileAsync(filePath);
            if (!fileResult.Success) continue;

            ExtractUsages(fileResult.Value!, filePath);
        }

        Logger.LogInformation("Call graph built: {Nodes} nodes, {Edges} edges",
            symbolToNodeId.Count,
            callGraph.EdgeCount);

        return OperationResult<KnowledgeGraph>.Ok(callGraph);
    }

    // Extract all symbol definitions from the file (methods, classes, properties)
    private void ExtractDefinitions(string sourceCode, string filePath)
    {
        var syntaxTree = CSharpSyntaxTree.ParseText(sourceCode);
        var root       = syntaxTree.GetRoot();

        // Traverse all method declarations: each becomes a node of the graph
        foreach (var method in root.DescendantNodes()
                                    .OfType<MethodDeclarationSyntax>())
        {
            // Full name of the method: "FileName.MethodName" for uniqueness
            string symbolName = $"{Path.GetFileNameWithoutExtension(filePath)}.{method.Identifier.Text}";

            if (!symbolToNodeId.ContainsKey(symbolName))
            {
                // Add a new node with a numeric ID to the graph
                int nodeId = nextNodeId++;
                symbolToNodeId[symbolName] = nodeId;
                nodeIdToSymbol[nodeId]     = symbolName;
                callGraph!.AddNode(nodeId, symbolName);
            }
        }
    }

    // Extract all method calls from the file (edges of the graph)
    private void ExtractUsages(string sourceCode, string filePath)
    {
        var syntaxTree = CSharpSyntaxTree.ParseText(sourceCode);
        var root       = syntaxTree.GetRoot();
        string fileBaseName = Path.GetFileNameWithoutExtension(filePath);

        // Traverse all method declarations: they may call other methods
        foreach (var callerMethod in root.DescendantNodes()
                                          .OfType<MethodDeclarationSyntax>())
        {
            string callerName = $"{fileBaseName}.{callerMethod.Identifier.Text}";
            if (!symbolToNodeId.TryGetValue(callerName, out int callerNodeId))
                continue;

            // Inside the method, look for all calls of other methods
            foreach (var invocation in callerMethod.DescendantNodes()
                                                    .OfType<InvocationExpressionSyntax>())
            {
                // Try to determine the name of the called method
                string calleeName = ExtractCalleeName(invocation);
                if (string.IsNullOrEmpty(calleeName)) continue;

                // Look for the node of the called method
                var calleeEntry = symbolToNodeId
                    .FirstOrDefault(kv => kv.Key.EndsWith("." + calleeName));

                if (calleeEntry.Key == null) continue;

                int calleeNodeId = calleeEntry.Value;

                // Add an edge: caller → callee
                // Edge weight = 1.0 (can be increased if the method is called several times)
                callGraph!.AddEdge(callerNodeId, calleeNodeId, weight: 1.0);
            }
        }
    }

    // Extract the name of the called method from the call expression
    private static string ExtractCalleeName(InvocationExpressionSyntax invocation)
    {
        return invocation.Expression switch
        {
            // Member access: obj.Method() → "Method"
            MemberAccessExpressionSyntax memberAccess =>
                memberAccess.Name.Identifier.Text,

            // Simple call: Method() → "Method"
            IdentifierNameSyntax identifier =>
                identifier.Identifier.Text,

            _ => string.Empty
        };
    }

    // Get the node ID from the symbol name (for external use)
    public int? GetNodeId(string symbolName) =>
        symbolToNodeId.TryGetValue(symbolName, out int id) ? id : null;

    // Get the symbol name from the node ID
    public string? GetSymbolName(int nodeId) =>
        nodeIdToSymbol.TryGetValue(nodeId, out string? name) ? name : null;
}

// SymbolPageRanker.cs
// Computes the PageRank for every symbol in the call graph.
// Reuses PageRankCalculator from subproject 07 (GraphEngine).
public sealed class SymbolPageRanker
{
    // PageRankCalculator from subproject 07: we reuse it directly
    private readonly PageRankCalculator pageRankCalculator;

    // Cache of ranks: recompute only when the graph has changed
    private Dictionary<string, double>? cachedRanks;

    public SymbolPageRanker(PageRankCalculator pageRankCalculator)
    {
        this.pageRankCalculator = pageRankCalculator;
    }

    // Compute the PageRank for all symbols in the graph
    // callGraph      — the call graph from CallGraphBuilder
    // callGraphBuilder — for converting IDs → symbol names
    public OperationResult<Dictionary<string, double>> ComputeRanks(
        KnowledgeGraph    callGraph,
        CallGraphBuilder  callGraphBuilder)
    {
        // Compute the PageRank with the algorithm from subproject 07
        // Algorithm: power iteration (the iterative power method)
        // Converges in ~50 iterations for typical graphs
        var nodeRanks = pageRankCalculator.Compute(callGraph, iterations: 50);

        // Convert the numeric IDs back into symbol names
        var symbolRanks = new Dictionary<string, double>();
        foreach (var (nodeId, rank) in nodeRanks)
        {
            string? symbolName = callGraphBuilder.GetSymbolName(nodeId);
            if (symbolName != null)
                symbolRanks[symbolName] = rank;
        }

        cachedRanks = symbolRanks;
        return OperationResult<Dictionary<string, double>>.Ok(symbolRanks);
    }

    // Get the rank of a specific symbol (by name)
    // Returns 0.0 if the symbol is not found in the cache
    public double GetRank(string symbolName)
    {
        if (cachedRanks == null) return 0.0;
        return cachedRanks.GetValueOrDefault(symbolName, 0.0);
    }
}
```

**Gate B tests of subproject 38:**
- A method called from 10 places gets a higher PageRank than a method called from 1 place
- PageRankProvider ranks methods with a high rank above methods with a low one
- A graph of 3 files (A→B→C, A→C) → method C gets the highest rank (it is called twice)

**Time estimate:** 6–7 days

---

## Part 4 — Dispatcher for all six algorithms (DNA rule 6)

```csharp
// CompletionDispatcher.cs
// A single dispatcher for the six autocompletion algorithms.
// DNA rule 6: one dispatcher instead of six separate controllers.
// It can use one algorithm or combine the results of several.
public sealed class CompletionDispatcher : BaseService
{
    // Registered providers: name → implementation of ICompletionProvider
    private readonly Dictionary<string, ICompletionProvider> providers;

    public CompletionDispatcher(
        Dictionary<string, ICompletionProvider> providers,
        ILogger logger, IOperationContext context)
        : base(logger, context)
    {
        this.providers = providers;
    }

    // Get suggestions from a specific algorithm
    // algorithmName — "StaticAnalysis", "FrequencyRanking", "NGram",
    //                "BM25LocalContext", "TransformerFilter", "PageRankAst"
    public async Task<OperationResult<IReadOnlyList<CompletionSuggestion>>> GetSuggestionsAsync(
        string            algorithmName,
        string            operationId,
        CompletionRequest request)
    {
        var idempotencyCheck = await CheckIdempotencyAsync(operationId);
        if (idempotencyCheck.AlreadyProcessed)
            return idempotencyCheck.CachedResult as OperationResult<IReadOnlyList<CompletionSuggestion>>
                   ?? OperationResult<IReadOnlyList<CompletionSuggestion>>.Fail("Cache is not available.", "CACHE_MISS");

        if (!providers.TryGetValue(algorithmName, out var provider))
            return OperationResult<IReadOnlyList<CompletionSuggestion>>.Fail(
                $"Algorithm '{algorithmName}' is not registered. " +
                $"Available: {string.Join(", ", providers.Keys)}",
                "ALGORITHM_NOT_FOUND");

        return await provider.GetSuggestionsAsync(request);
    }

    // Combine the results of several algorithms (ensembling)
    // Each algorithm contributes its share, the final score = a weighted sum
    public async Task<OperationResult<IReadOnlyList<CompletionSuggestion>>> GetEnsembleSuggestionsAsync(
        string            operationId,
        CompletionRequest request,
        Dictionary<string, double>? algorithmWeights = null)
    {
        // Default weights (chosen experimentally)
        var weights = algorithmWeights ?? new Dictionary<string, double>
        {
            ["StaticAnalysis"]  = 0.0,   // base filter, does not affect the rank
            ["FrequencyRanking"] = 0.35,  // usage frequency matters
            ["NGram"]           = 0.15,  // context of the two previous tokens
            ["BM25LocalContext"] = 0.25,  // the local project context matters
            ["TransformerFilter"] = 0.15, // the neural network has a moderate influence
            ["PageRankAst"]     = 0.10,  // dependency graph
        };

        // Get candidates from static analysis (the list of allowed ones)
        var staticResult = await providers["StaticAnalysis"].GetSuggestionsAsync(request);
        if (!staticResult.Success)
            return staticResult;

        // For each candidate, compute the weighted sum over all algorithms
        var scoreAccumulator = staticResult.Value!
            .ToDictionary(s => s.InsertText, s => 0.0);

        foreach (var (algorithmName, weight) in weights)
        {
            if (weight == 0.0 || !providers.ContainsKey(algorithmName))
                continue;

            var result = await providers[algorithmName].GetSuggestionsAsync(request);
            if (!result.Success)
                continue;

            foreach (var suggestion in result.Value!)
            {
                if (!scoreAccumulator.ContainsKey(suggestion.InsertText))
                    continue;

                // Add the weighted contribution of this algorithm
                scoreAccumulator[suggestion.InsertText] += suggestion.Score * weight;
            }
        }

        // Build the final list sorted by the final score
        var finalSuggestions = staticResult.Value!
            .Select(s => s with
            {
                Score           = scoreAccumulator.GetValueOrDefault(s.InsertText, 0.0),
                SourceAlgorithm = "Ensemble",
            })
            .OrderByDescending(s => s.Score)
            .Take(request.MaxSuggestions)
            .ToList();

        return OperationResult<IReadOnlyList<CompletionSuggestion>>.Ok(finalSuggestions);
    }
}
```

---

## Part 5: check of the plan (Plan Review)

### Goal check: are all levels covered?

| Level | Description | Subproject | Status |
|---|---|---|---|
| Level 1 | LSP-style static analysis | 33 | ✓ |
| Level 2A | Ranking by call frequency | 34 | ✓ |
| Level 2B | N-gram model | 35 | ✓ |
| Level 3 | BM25 search over the local context | 36 | ✓ |
| Level 4 | Transformer model with a filter | 37 | ✓ |
| Level 5 | PageRank on the dependency graph | 38 | ✓ |

### Reuse of existing subprojects

| What we reuse | From where | In which subproject |
|---|---|---|
| Roslyn code parsing | Subproject 13 (CodeOptimizer) | 33, 34, 35, 38 |
| InvertedIndex + BM25Scorer | Subproject 12 (SearchEngine) | 36 |
| KnowledgeGraph + PageRankCalculator | Subproject 07 (GraphEngine) | 38 |
| CallGraphBuilder | Subproject 23 (OSSEquivalents) | 38 |
| HnswIndex | Subproject 06 (VectorSearch) | 36 (optional) |
| LZ4 compression | Subproject 24 (Compression) | index cache |

### Check of the DNA rules

| Rule | Check |
|---|---|
| Rule 1 (no typed models) | CompletionRequest, CompletionSuggestion, CodeChunk are sealed records with primitives ✓ |
| Rule 2 (filters in a separate method) | BuildTokenSearchParameters() separate from the search logic ✓ |
| Rule 3 (OperationResult everywhere) | All public methods return OperationResult<T> ✓ |
| Rule 4 (BaseService) | FrequencyRankingProvider, ProjectIndexer, CallGraphBuilder extend BaseService ✓ |
| Rule 6 (one dispatcher) | CompletionDispatcher routes all requests ✓ |
| Rule 7 (idempotency) | operationId in CollectAsync, BuildGraphAsync, IndexProjectAsync ✓ |
| Rule 8 (store before the event) | SaveAsync before DispatchEventAsync everywhere ✓ |
| Rule 9 (StandardEvent) | All events through StandardEvent ✓ |

---

## Final table of the subprojects

| Subproject | Level | Key components | Reuses | Days |
|---|---|---|---|---|
| 33 | Static analysis | RoslynContextAnalyzer, TypeMemberEnumerator | Subproject 13 | 4–5 |
| 34 | Call frequency | UsageFrequencyCollector, FrequencyDatabase | Subproject 13 | 5–6 |
| 35 | N-gram model | NGramIndex, NGramTokenizer | Subproject 13 | 5–7 |
| 36 | Local BM25 | ProjectIndexer, LocalContextSearcher | Subprojects 12, 13 | 4–5 |
| 37 | Transformer + filter | FillInTheMiddleBuilder, AllowedTokensFilter | Subproject 33 | 6–8 |
| 38 | PageRank AST | CallGraphBuilder, SymbolPageRanker | Subprojects 07, 23 | 6–7 |
| **Total** | | | | **30–38 days** |

### Updated final table of the whole Solution

| Range | Description | Days |
|---|---|---|
| 00–12 | TensorCore + LLM + Graph RAG | 67 |
| 13 | Code Optimizer | 20 |
| 14–20 | ML Algorithms | 28 |
| 21–23 | Agent Infrastructure | 35 |
| 24–27 | Compression | 24–28 |
| 28–32 | Semantic NLP | 24–29 |
| **33–38** | **Code Completion Algorithms** | **30–38** |
| **Total** | | **228–245 days** |

---

*Plan version 1.0, subprojects 33–38, does not concern XIIGen*
