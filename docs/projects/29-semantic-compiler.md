# 29.SemanticCompiler - implementation documentation

## A short map for Luba

`29.SemanticCompiler` is a deterministic set of helpers that turns the text of a development request or a piece of code into more compact features: the domain of the task, the language/stack, logical predicates, segments and the order of execution. It is useful as infrastructure for orchestration, routing and the preparation of prompt/evidence but by itself is not a trained `ILearningMachine`, does not store a checkpoint/manifest of a trained model and does not prove the quality of the answer to the user.

The main honesty boundary: there are rules, dictionaries, heuristics, templates and one in-memory trainable KNN path in `RouteClassifier.Train(...)` here, but there is no export/import life cycle of a trained asset, no fresh-load check and no runtime proof of the product. A JSON, a static report, a smoke or the very fact that classes exist must not be considered a proof of a trained semantic compiler.

## 0. UML for draw.io

```mermaid
classDiagram
    class PipelineInput
    note for PipelineInput "FULLY IMPLEMENTED\nContains the source text and an optional file path"
    class PipelineOutput
    note for PipelineOutput "FULLY IMPLEMENTED\nReturns the domain, predicates, stack and compression ratio"
    class SemanticCompilerPipeline
    note for SemanticCompilerPipeline "FULLY IMPLEMENTED\nLaunches a fixed order of stages: tokenize -> stack -> route -> normalize -> collapse -> predicates"
    class AstTokenizer
    note for AstTokenizer "FULLY IMPLEMENTED\nSplits code into tokens and keeps the case for StackDetector"
    class StackDetector
    note for StackDetector "FULLY IMPLEMENTED\nDetermines csharp/typescript/python by raw markers"
    class RouteClassifier
    note for RouteClassifier "PARTIAL\nThere is a deterministic keyword/predicate route and an in-memory KNN after Train; no persisted model lifecycle"
    class SemanticNormalizer
    note for SemanticNormalizer "FULLY IMPLEMENTED\nLowercase, stop words, a simple suffix stemmer"
    class FamilyCollapser
    note for FamilyCollapser "FULLY IMPLEMENTED\nReduces word families to *_OP"
    class LogicExtractor
    note for LogicExtractor "FULLY IMPLEMENTED\nExtracts 22 types of logical predicates"
    class DevelopmentPromptCompiler
    note for DevelopmentPromptCompiler "FULLY IMPLEMENTED\nCompiles a dev prompt into a domain, predicates, development predicates and segments"
    class Decomposer
    note for Decomposer "FULLY IMPLEMENTED\nSplits a prompt into tasks and protects against false-conjunction"
    class DependencyGraph
    note for DependencyGraph "FULLY IMPLEMENTED\nSorts domains by dependencies with Kahn BFS"
    class StopSignalDetector
    note for StopSignalDetector "FULLY IMPLEMENTED\nStops further splitting by explicit markers"
    class ContextualDictionary
    note for ContextualDictionary "FULLY IMPLEMENTED\nChooses the meaning of a word by a short context window"
    class PatternClassifier
    note for PatternClassifier "FULLY IMPLEMENTED\nClassifies the word order SVO/SOV/VSO/IMPERATIVE"
    class PatternReorderer
    note for PatternReorderer "FULLY IMPLEMENTED\nReorders SOV/VSO into SVO"
    class TemplateBeautifier
    note for TemplateBeautifier "FULLY IMPLEMENTED\nMaps a sequence of predicates to a short code template"

    SemanticCompilerPipeline --> PipelineInput
    SemanticCompilerPipeline --> PipelineOutput
    SemanticCompilerPipeline --> AstTokenizer
    SemanticCompilerPipeline --> StackDetector
    SemanticCompilerPipeline --> RouteClassifier
    SemanticCompilerPipeline --> SemanticNormalizer
    SemanticCompilerPipeline --> FamilyCollapser
    SemanticCompilerPipeline --> LogicExtractor
    DevelopmentPromptCompiler --> SemanticCompilerPipeline
    DevelopmentPromptCompiler --> Decomposer
    DevelopmentPromptCompiler --> SemanticNormalizer
    DevelopmentPromptCompiler --> FamilyCollapser
    PatternClassifier --> PatternReorderer
    DependencyGraph ..> Domain
    StopSignalDetector ..> Decomposer
    TemplateBeautifier ..> LogicExtractor
```

| Class | What it does | Status |
|---|---|---|
| `SemanticCompilerPipeline` | The main deterministic pipeline `PipelineInput` -> `PipelineOutput`. | ✅ Full |
| `AstTokenizer`, `StackDetector`, `SemanticNormalizer`, `FamilyCollapser`, `LogicExtractor` | The stages of compressing/extracting features. | ✅ Full |
| `RouteClassifier` | Predicate/keyword routing and an in-memory KNN after an explicit `Train`. | ⚠️ Partial: the trained state is not saved |
| `DevelopmentPromptCompiler` | A layer on top for a developer prompt: segments and development predicates. | ✅ Full |
| `Decomposer`, `DependencyGraph`, `StopSignalDetector` | Planning and control of the splitting depth. | ✅ Full |
| `ContextualDictionary`, `PatternClassifier`, `PatternReorderer`, `TemplateBeautifier` | Translation/beautification helpers. | ✅ Full |

### Simulations of the connections

| Connection | Example input | What happens | Expected result | What must not be claimed |
|---|---|---|---|---|
| `SemanticCompilerPipeline -> AstTokenizer` | `Text="if (user == null) return ..."` | The text is cut by spaces, brackets and operators. | An array of tokens where the operators are not lost. | This is not a Roslyn AST and not an understanding of the program. |
| `SemanticCompilerPipeline -> StackDetector` | `Promise<string>` | The raw markers are checked before lowercase. | `StackLanguage="typescript"`. | This is not runtime TypeScript host proof. |
| `SemanticCompilerPipeline -> RouteClassifier` | `["VALIDATE_OP","NULL_CHECK"]` | The votes of predicates or a keyword fallback choose the domain. | For example `CODE_Q`/`BUG` by the current rules. | This is not a trained semantic authority. |
| `SemanticCompilerPipeline -> SemanticNormalizer -> FamilyCollapser -> LogicExtractor` | `"validate the request"` | Stop words are removed, stem, collapse, then the trigger map. | Predicates such as `VALIDATE_OP`. | This is not a proof of the quality of the answer. |
| `DevelopmentPromptCompiler -> Decomposer` | `"Fix null error and then write regression tests"` | Splitting by the task boundary and fallback markers. | Two segments. | The presence of segments does not mean performed tests. |
| `DevelopmentPromptCompiler -> SemanticCompilerPipeline` | `"Create CI pipeline..."` | Every segment is compiled into a domain/stack/predicates. | `DevelopmentPromptCompilation` with `AUTOMATION`, `TEST` etc. | This is not a training of a capability. |
| `DependencyGraph -> Domain` | `[PLAN, ARCH, CODE_Q]` | Kahn BFS takes the default edges into account. | Levels: `PLAN`, then `ARCH`, then `CODE_Q`. | This is not an orchestrator of the execution by itself. |
| `PatternClassifier -> PatternReorderer` | `["user","record","update"], "SOV"` | The verb is moved after the subject. | A `["user","update","record"]`-like order. | This is not a translator of natural language. |
| `TemplateBeautifier -> LogicExtractor` | `["VALIDATE_OP(X) -> SUCCESS"]` | The template is looked for exact/prefix/substring. | `"return Validate({X});"`. | This is not an applied change of code. |

## 1. The human flow

```mermaid
flowchart TD
    A["A prompt or code comes in"] --> B{"Is the text empty?"}
    B -->|"YES"| E["The error EMPTY_INPUT/EMPTY_PROMPT is returned"]
    B -->|"NO"| C["First tokens and raw stack detection"]
    C --> D["Domain: predicate vote or keyword fallback"]
    D --> F["Normalize -> family collapse -> logical predicates"]
    F --> G["PipelineOutput: Domain, Predicates, StackLanguage, CompressionRatio"]
    G --> H{"Is this the developer prompt compiler?"}
    H -->|"YES"| I["Decomposer + development predicate lexicon + segments"]
    H -->|"NO"| J["The ordinary output is ready for neighbouring systems"]
```

| Branch | Simulation | Expected result |
|---|---|---|
| Empty text | `PipelineInput("", null)` | `Fail("EMPTY_INPUT")`; no inference is launched. |
| TypeScript marker | `"export async function fetch(): Promise<string>"` | The stack is determined before the normalization as `typescript`. |
| Developer prompt | `"Fix null error and then write regression tests"` | Compilation of the root + segments; the predicates include `IMPLEMENT`/`TEST`. |

## 2. Algorithms without code

### Algorithm A: the main pipeline

Imagine a sorting line: first it carefully cuts the phrase, then looks at the packaging before it is repainted, then sticks labels of the domain and of short operations.

**Where the logic lives:** `29.SemanticCompiler/Pipeline/SemanticCompilerPipeline.cs`.

**The signatures and the data types:**

```csharp
OperationResult<PipelineOutput> Compile(PipelineInput input)
PipelineInput(Text: "if (user == null) return ...", FilePath: "UserService.cs")
PipelineOutput(Domain: Domain.CODE_Q, Predicates: ["NULL_CHECK", "RETURN_OP"], StackLanguage: "csharp", CompressionRatio: 4.0)
```

The current algorithm:
1. If `input.Text` is empty, returns `EMPTY_INPUT`.
2. `AstTokenizer.Tokenize(string code)` cuts the text and keeps the case.
3. `StackDetector.Detect(string rawText)` works on the raw text, before lowercase.
4. `RouteClassifier.Classify(string[] tokens)` chooses `Domain`.
5. `SemanticNormalizer.Normalize(string text)` removes noise.
6. `FamilyCollapser.Collapse(string[] tokens)` reduces words to `*_OP`.
7. `LogicExtractor.Extract(string[] tokens)` gives the predicates and the fallback.
8. Computes `CompressionRatio`.

What it does NOT do: it does not build a Roslyn AST, does not launch a model, does not save a trained checkpoint and does not prove the quality of routing on new data.

### Algorithm B: tokenization and stack detection

`AstTokenizer.Tokenize(string code)` accepts a string, returns `OperationResult<string[]>`; an empty input gives `EMPTY_INPUT`. `StackDetector.Detect(string rawText)` accepts the raw text and returns the string `"csharp"`, `"typescript"`, `"python"` or `"unknown"`.

An important branch: TypeScript is checked before the normalization, because `Promise<` and `Injectable` are case-sensitive. C# needs a minimum of two markers; lean EF classes are covered by structural markers such as `{ get; set; }`.

What it does NOT do: it does not compile the project and does not check that the file is really valid in the language.

### Algorithm C: normalization, family collapse, predicate extraction

`SemanticNormalizer.Normalize(string text)` returns `string[]`: lowercase, split by non-letters, stop words, suffix stemmer. `FamilyCollapser.Collapse(string[] tokens)` returns `string[]`, replacing known stems by `GET_OP`, `VALIDATE_OP`, `CREATE_OP` etc. `LogicExtractor.Extract(string[] tokens)` returns `string[]` of 22 predicate families and the fallback `ASSIGN_OP`/`CALL_OP`.

What it does NOT do: these stages do not learn on a corpus inside this project; these are dictionaries and substring/prefix heuristics.

### Algorithm D: route classifier

`RouteClassifier.Classify(string[] tokens)` accepts token/predicate strings and returns `Domain`. First it votes by `PredicateDomainMap`, then falls to `ClassifyByKeywords(string text)`. A separate overload `Classify(int[] predicates)` works only after `Train(IReadOnlyList<(int[] Predicates, Domain Domain)> examples)`; without training it returns `NOT_TRAINED`.

A request without features now receives a named refusal and not a foreign topic (the edit of 1 November 2026, the first small edit of the fifth row of the queue of targeted repairs). What was: the trained overload had exactly one check, of being trained, and a request without features went straight into the search of neighbours. The dissimilarity measure `JaccardDist` gives an empty request **exactly one** to every lesson: there are zero common features, the union equals the size of the lesson. All distances came out equal, the sorting is stable, therefore the selection took the first laid rows of memory and the vote returned the topic of the **first laid lesson**, and returned it as a **success**, without a sign that the decision was based on nothing. On the actual seven lessons with which the product seeds the classifier (`21.AgentInfrastructure/Logical/PromptDomainClassifier.cs:79-87`) this is measured: the answer was the topic `BUG` simply because the lesson about an error is laid first. An absent array, instead, threw an exception from building the set, which violates the first rule of the project. What it became: the refusal `NO_EVIDENCE_FOR_DECISION` is issued **before** the search of neighbours, an absent array receives the same refusal instead of an exception, and two sets without features are no longer declared to be at distance zero: they have not a single common feature, therefore the distance is one. The order of the two checks is kept: being trained is checked first, therefore an untrained classifier still answers `NOT_TRAINED` even to an empty request.

The boundaries of this edit, named directly. This is a repair of the recognition at the boundary of a unit and **not** an improvement of the working product: in the whole repository the trained overload is called by exactly one side, the compatibility wrapper `12.SemanticCompiler/Routing/RouteClassifier.cs:35`, and before it the chain goes through the topic classification unit `23.SemanticCompilerAdapter/DomainClassifierUnit.cs:162`, which has its own guard `request.Predicates is { Length: > 0 }` on line 160. So an empty and an absent input did not reach the canon in the product anyway, and the edit changes not a single product answer. The wiring of the trained overload to the public entrance `Compile` is the second half of the same fifth row of the queue and also stays open.

The refusal at zero similarity is the second half of the same edit, and it **does change** the product answer (1 November 2026). A request that has features but none of which occurs in any learned lesson **passes** the guard of a non-empty profile, and the dissimilarity measure gives it one to every lesson. Before, it received the topic of the first laid lesson as a confident success. Now the refusal `NO_EVIDENCE_FOR_DECISION` is issued when the **best**, that is, the smallest distance equals one. One here is not a fitted threshold but a definition: the measure equals one exactly when the intersection of features is empty, and it is never above one; a common threshold of closeness stays a separate unmeasured work. Exactly the smallest distance is compared: with a comparison of the first one the refusal would fire wrongly on a request whose first lesson simply does not intersect; it is measured that there are such requests among the seven product lessons.

The order of the three checks is load-bearing: not being trained, then an empty and an absent input, then zero similarity. Zero similarity stands last also because only it requires computing the distances, that is, the price. The distances are computed once and are used both for the check and for the choice of neighbours; the order of rows is kept, therefore the sorting stays stable and the choice of neighbours does not change by a single lesson.

**The price of the second half is measured and not assumed** (the checked program `Tests/ExperimentFixes/oracle-route-classifier-zero-similarity.ps1`, panel 3, with a verbatim transfer of the deterministic chain of the consumer). On requests without common features the consumer falls through to the declared chain at a refusal, and by cases this looks like this:

| A request without common features | Before | Now | The branch of the consumer that fired |
|---|---|---|---|
| a feature outside the lessons, a neutral text | `BUG`, confidence 0.90 | `BUG`, confidence **0.20** | closeness of predicates |
| the same feature, a text with a direct question | `BUG`, confidence 0.90 | **`CODE_Q`**, confidence 0.90 | a direct question |
| the same feature, a text about a failure | `BUG`, confidence 0.90 | `BUG`, confidence 0.90 | a sign of a failure |
| unknown features, a neutral text | `BUG`, confidence 0.90 | **`CODE_Q`**, confidence **0.20** | keywords |

That is, the topic changes in two cases of four, while the confidence falls from 0.90 to 0.20 also in two of four, and the argument `trained_predicate_knn` is replaced by `predicate_affinity` or disappears. This is a real price, and it is named by a number.

**A control, also by a number:** on nine requests where there is at least one common feature not a single answer changed, neither of the classifier (9 of 9) nor of the consumer (9 of 9). But this control does **not** prove that those answers are meaningful: the same panel measured that with five neighbours and seven lessons the vote is not weighted by distance, therefore seven requests of nine receive one and the same topic `BUG`, including requests verbatim equal to the lessons of the topics `PLAN`, `CODE_Q` and `REFACTOR`. This is a separate family of defects, not touched by the edit and not claimed by it.

The ownership of memory and the integrity of accepting a batch: `RouteClassifier.Train` (`29.SemanticCompiler/Routing/RouteClassifier.cs:77-115`) first checks and carries the whole new batch into a private table, putting there its own copy of the feature array of every lesson, and only after a full success replaces the accepted memory by one operation. Two properties follow from this. The first: after training a change of the passed feature arrays on the side of the caller does not change the already accepted memory. The second: an unfit new batch (an absent reference, an empty batch, a lesson without a feature array, a break in reading the batch) is rejected by an exception, while the former accepted memory stays whole and goes on answering as before, instead of the former behaviour when any such refusal left the router untrained. The form of the refusal is the former one (an exception), the signature of the method did not change; training still REPLACES the whole set of lessons and does not append to it. The compatibility wrapper `12.SemanticCompiler/Routing/RouteClassifier.cs:26-33` passes the batch to the canon as it is and intentionally does not quench the refusal.

What it does NOT do: the KNN profile is not saved to disk, is not exported and has no fresh-load evidence, therefore this is not a finished trainable asset. The ownership of arrays and the integrity of accepting a batch are the preservation of the state of the mechanism and not a proof of its generalization and not a gain of accuracy in recognizing the domain.

### Algorithm E: development prompt compiler

`DevelopmentPromptCompiler.Compile(string prompt)` accepts a developer prompt and returns `OperationResult<DevelopmentPromptCompilation>`. It calls the pipeline for the root prompt, splits the prompt through `Decomposer.Decompose`, uses a fallback by `"and then"` if needed, compiles the segments and adds development predicates from the lexicon and the pipeline predicates.

What it does NOT do: it does not execute a work order, does not train LoRA/DPO, does not write files and does not confirm the quality of a future orchestration.

### Algorithm F: decomposition, dependency graph, stop signal

`Decomposer.Decompose(string prompt)` returns `OperationResult<string[]>`: a single task, a hard split or a split by `and` if both sides resemble independent tasks. `DependencyGraph.Sort(Domain[] domains)` returns the `OperationResult<Domain[][]>` of levels for a parallel/sequential order. `StopSignalDetector.ShouldStop(string[] subTaskPredicates, int currentDepth)` returns a `bool`, so as not to split an already atomic task.

What it does NOT do: it does not launch sub-agents and does not guarantee the right product sequence without an external orchestration layer.

### Algorithm G: translation/beautification helpers

`ContextualDictionary.Lookup(string word, string[] context)` chooses a meaning by a small context window. `PatternClassifier.Classify(string[] tokens)` returns `"SVO"`, `"SOV"`, `"VSO"`, `"IMPERATIVE"` or `"UNKNOWN"`. `PatternReorderer.Reorder(string[] tokens, string fromPattern)` reorders SOV/VSO. `TemplateBeautifier.Beautify(string[] predicates)` looks for a code template exact/prefix/substring.

What it does NOT do: it does not translate an arbitrary language, does not apply code changes and does not replace a review.

## 3. Short quotes from the code

`29.SemanticCompiler/Pipeline/SemanticCompilerPipeline.cs:50-82`

```csharp
    public OperationResult<PipelineOutput> Compile(PipelineInput input)
    {
        if (string.IsNullOrWhiteSpace(input.Text))
            return OperationResult<PipelineOutput>.Fail("Input text is empty", "EMPTY_INPUT");

        // Stage 1: tokenize raw text (preserve case for E20).
        var tokenResult = _astTokenizer.Tokenize(input.Text);
        if (!tokenResult.IsSuccess) return tokenResult.MapError<PipelineOutput>();
        var rawTokens = tokenResult.Value!;

        // Stage 2: StackDetector on RAW text (E20 Rule A — must precede normalisation).
        string stack = _stackDetector.Detect(input.Text);

        // Stage 3: route to domain via predicate profile.
        string[] rawTokenStrings = rawTokens;
        var domain = _routeClassifier.Classify(rawTokenStrings);

        // Stage 4: normalize — lowercase, stem, remove stop words.
        string[] normalized = _normalizer.Normalize(input.Text);

        // Stage 5: collapse families to semantic ops.
        string[] collapsed  = _collapser.Collapse(normalized);

        // Stage 6: extract logical predicates.
        string[] predicates = _extractor.Extract(collapsed);

        // Compute compression ratio: original word count / predicate count.
        int originalCount  = input.Text.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length;
        double compression = predicates.Length == 0 ? 1.0
            : (double)originalCount / predicates.Length;

        return OperationResult<PipelineOutput>.Ok(
            new PipelineOutput(domain, predicates, stack, compression));
```

> Why it matters: this block proves the real order of stages. It is especially important that `StackDetector` is called before the normalizer. This proves the pipeline wiring but does not prove a trained quality of routing.

`29.SemanticCompiler/Compression/AstTokenizer.cs:15-31`

```csharp
    public OperationResult<string[]> Tokenize(string code)
    {
        if (string.IsNullOrWhiteSpace(code))
            return OperationResult<string[]>.Fail("Input code is empty", "EMPTY_INPUT");

        // Split on whitespace and common code delimiters, keeping non-empty tokens.
        var raw = code.Split(
            [' ', '\t', '\n', '\r', ';', ',', '(', ')', '{', '}', '[', ']'],
            StringSplitOptions.RemoveEmptyEntries);

        // Further split on operators without removing them from context.
        var tokens = raw
            .SelectMany(t => SplitOnOperators(t))
            .Where(t => t.Length > 0)
            .ToArray();

        return OperationResult<string[]>.Ok(tokens);
```

> Why it matters: it shows that this is a lightweight token splitter and not a Roslyn AST. The input `a.b(c)` will give several tokens but not a semantic parse of a tree.

`29.SemanticCompiler/Routing/StackDetector.cs:55-76`

```csharp
    // Detect the stack label from raw (un-normalised) source text.
    // Returns "csharp" | "typescript" | "python" | "unknown".
    public string Detect(string rawText)
    {
        if (string.IsNullOrWhiteSpace(rawText)) return "unknown";

        int tsScore = CountMatches(rawText, TypeScriptMarkers);
        int pyScore = CountMatches(rawText, PythonMarkers);
        int csScore = CountMatches(rawText, CSharpKeywordMarkers)
                    + CountMatches(rawText, CSharpStructuralMarkers);

        // TypeScript check before normalisation — its markers are case-sensitive.
        if (tsScore >= MinMarkers && tsScore > csScore && tsScore > pyScore)
            return "typescript";

        if (pyScore >= MinMarkers && pyScore > csScore)
            return "python";

        if (csScore >= MinMarkers)
            return "csharp";

        return "unknown";
```

> Why it matters: the branches honestly show heuristic scoring and `unknown`. This is not a host/runtime proof; this is only a static raw-text classifier.

`29.SemanticCompiler/Routing/RouteClassifier.cs:145-197` is the whole method; the explanation of the edit stands above it on lines 115-144. Three checks of the decision are quoted below: the first two on lines 147-158, the computation of distances on 160-167 and the check of zero similarity on 169-185. The choice of neighbours and the vote on lines 187-196 repeat the former code word for word, only the source of the already computed distance changed.

```csharp
    public OperationResult<Domain> Classify(int[] predicates)
    {
        // Without memory there is nothing to decide by; the former refusal code is kept verbatim.
        if (_train.Count == 0)
            return OperationResult<Domain>.Fail("Classifier not trained", "NOT_TRAINED");

        // A request without features (an absent array or an array of zero length)
        // carries no evidence about the topic, therefore the refusal is issued BEFORE the search
        // of neighbours: before the only place where equal distances turned into the
        // label of the first lesson.
        if (predicates is null || predicates.Length == 0)
            return OperationResult<Domain>.Fail(
                "Профиль признаков пуст: свидетельства для решения о теме нет.",
                "NO_EVIDENCE_FOR_DECISION");

        // ... the distances to all lessons are computed once in `scored` (165-167) ...

        if (scored.Min(row => row.Distance) >= 1.0)
            return OperationResult<Domain>.Fail(
                "Ни один выученный урок не разделяет с запросом ни одного признака: свидетельства для решения о теме нет.",
                "NO_EVIDENCE_FOR_DECISION");
```

> Why it matters: this is the only explicitly trainable-adjacent path, but it is in-memory. Without `Train` `NOT_TRAINED` is returned, and after `Train` there is no export/import/checkpoint. The three checks before the search of neighbours are read in the shown order, and the order is load-bearing: being trained is first, otherwise an untrained classifier would begin to answer by the new code instead of the former one; zero similarity is last, because only it requires computing the distances. The table `_train` read here belongs to the router: `Train` (`29.SemanticCompiler/Routing/RouteClassifier.cs:77-113`) puts its own copies of the feature arrays into it and publishes a new table by one operation after a full check of the batch, therefore neither an external edit of the passed arrays nor a refusal on an unfit batch change or erase the already accepted memory any more. What this quote does not prove: none of the three refusals adds accuracy in recognizing the domain. The refusal on an empty and an absent input is not reached from the ordinary product path: the topic classification unit of project 23 has a guard of a non-empty profile on line 160; while the refusal at zero similarity is reached and **changes** the product answer, and its measured price is described in the section about the algorithm of the route classifier above.

`29.SemanticCompiler/Development/DevelopmentPromptCompiler.cs:41-69`

```csharp
    public OperationResult<DevelopmentPromptCompilation> Compile(string prompt)
    {
        if (string.IsNullOrWhiteSpace(prompt))
            return OperationResult<DevelopmentPromptCompilation>.Fail("Prompt cannot be empty.", "EMPTY_PROMPT");

        var root = CompileOne(prompt.Trim());
        if (!root.IsSuccess)
            return root.MapError<DevelopmentPromptCompilation>();

        var split = _decomposer.Decompose(prompt.Trim());
        if (!split.IsSuccess)
            return split.MapError<DevelopmentPromptCompilation>();

        var segmentTexts = split.Value!.Length <= 1
            ? SplitBoundaryFallback(prompt.Trim())
            : split.Value!;

        var segments = segmentTexts
            .Select(segment => CompileOne(segment.Trim()))
            .Where(compiled => compiled.IsSuccess)
            .Select(compiled => new DevelopmentPromptSegment(
                compiled.Value!.Text,
                compiled.Value.Domain,
                compiled.Value.PipelinePredicates,
                compiled.Value.DevelopmentPredicateIds,
                compiled.Value.CompressionRatio))
            .ToArray();

        return OperationResult<DevelopmentPromptCompilation>.Ok(root.Value! with { Segments = segments });
```

> Why it matters: the root prompt and the segments are compiled separately. Wrong segments are filtered through `Where(compiled => compiled.IsSuccess)`, therefore the presence of an output does not mean that all possible parts of the prompt were successfully understood.

`29.SemanticCompiler/Development/DevelopmentPromptCompiler.cs:112-186`

```csharp
    private static string[] ExtractDevelopmentPredicates(string rawText, string evidenceText, Domain domain, string[] pipelinePredicates)
    {
        var raw = rawText.ToLowerInvariant();
        var normalized = evidenceText.ToLowerInvariant();
        var predicates = DevelopmentPredicateLexicon
            .Where(entry => entry.Terms.Any(term => normalized.Contains(term, StringComparison.Ordinal)))
            .Select(entry => entry.PredicateId)
            .ToHashSet(StringComparer.Ordinal);

        var hasImplementationSignal =
            raw.Contains("implement ", StringComparison.Ordinal) ||
            raw.Contains("implement the", StringComparison.Ordinal) ||
            raw.Contains("build", StringComparison.Ordinal) ||
            raw.Contains("create", StringComparison.Ordinal) ||
            raw.Contains("provider", StringComparison.Ordinal) ||
            raw.Contains("connector", StringComparison.Ordinal) ||
            raw.Contains("integration layer", StringComparison.Ordinal);

        foreach (var predicate in pipelinePredicates)
        {
            if (predicate.Contains("AUTH", StringComparison.OrdinalIgnoreCase))
            {
                predicates.Add("SECURITY");
                predicates.Add("AUTHORIZATION");
            }
            if (predicate.Contains("VALIDATE", StringComparison.OrdinalIgnoreCase) ||
                predicate.Contains("NULL", StringComparison.OrdinalIgnoreCase) ||
                predicate.Contains("THROW", StringComparison.OrdinalIgnoreCase) ||
                predicate.Contains("CATCH", StringComparison.OrdinalIgnoreCase))
            {
                predicates.Add("IMPLEMENT");
                predicates.Add("TEST");
            }
            if (predicate.Contains("CREATE", StringComparison.OrdinalIgnoreCase) ||
                predicate.Contains("UPDATE", StringComparison.OrdinalIgnoreCase) ||
                (predicate.Contains("CALL", StringComparison.OrdinalIgnoreCase) && hasImplementationSignal))
                predicates.Add("IMPLEMENT");
        }

        if (domain == Domain.ARCH)
            predicates.Add("ARCHITECTURE");
        if (domain == Domain.PLAN)
            predicates.Add("LEARNING");
        if (domain == Domain.REFACTOR)
            predicates.Add("IMPLEMENT");
        if (domain == Domain.BUG)
        {
            predicates.Add("IMPLEMENT");
            predicates.Add("TEST");
        }

        var hasSecuritySignal = predicates.Contains("SECURITY") || predicates.Contains("AUTHORIZATION");
        var hasRuntimeFailureSignal =
            raw.Contains("fix", StringComparison.Ordinal) ||
            raw.Contains("bug", StringComparison.Ordinal) ||
            raw.Contains("error", StringComparison.Ordinal) ||
            raw.Contains("failed", StringComparison.Ordinal) ||
            raw.Contains("failure", StringComparison.Ordinal) ||
            raw.Contains("null", StringComparison.Ordinal) ||
            raw.Contains("no data", StringComparison.Ordinal);
        var hasExplicitTestSignal =
            raw.Contains("test", StringComparison.Ordinal) ||
            raw.Contains("tests", StringComparison.Ordinal) ||
            raw.Contains("regression", StringComparison.Ordinal) ||
            raw.Contains("unit test", StringComparison.Ordinal);
        if (hasSecuritySignal && !hasRuntimeFailureSignal && !hasExplicitTestSignal && !hasImplementationSignal)
        {
            predicates.Remove("IMPLEMENT");
            predicates.Remove("TEST");
            predicates.Remove("QA");
            predicates.Remove("LEARNING");
        }

        return predicates.OrderBy(predicate => predicate, StringComparer.Ordinal).ToArray();
    }
```

> Why it matters: it shows that development predicates are the lexicon + rules from pipeline predicates. The security-only branch specially removes the extra implementation/test. This is a strong heuristic but not a trained classifier.

`29.SemanticCompiler/Planning/DependencyGraph.cs:42-84`

```csharp
    public OperationResult<Domain[][]> Sort(Domain[] domains)
    {
        var present = new HashSet<Domain>(domains);
        var inDegree = present.ToDictionary(d => d, _ => 0);

        foreach (var (prereq, deps) in _edges)
        {
            if (!present.Contains(prereq)) continue;
            foreach (var dep in deps)
                if (inDegree.ContainsKey(dep))
                    inDegree[dep]++;
        }

        var queue = new Queue<Domain>(inDegree.Where(kv => kv.Value == 0).Select(kv => kv.Key));
        var levels = new List<Domain[]>();
        int processed = 0;

        while (queue.Count > 0)
        {
            int count = queue.Count;
            var level = new Domain[count];
            for (int i = 0; i < count; i++)
                level[i] = queue.Dequeue();

            levels.Add(level);
            processed += level.Length;

            foreach (var d in level)
            {
                if (!_edges.TryGetValue(d, out var deps)) continue;
                foreach (var dep in deps)
                {
                    if (!inDegree.ContainsKey(dep)) continue;
                    if (--inDegree[dep] == 0) queue.Enqueue(dep);
                }
            }
        }

        if (processed != domains.Length)
            return OperationResult<Domain[][]>.Fail(
                "Circular dependency detected", "DEPENDENCY_CYCLE");

        return OperationResult<Domain[][]>.Ok(levels.ToArray());
```

> Why it matters: this is an ordinary topological sorting with a cycle error. It proves the order of domains but does not execute the phases themselves.

`29.SemanticCompiler/Beautification/TemplateBeautifier.cs:46-69`

```csharp
    public OperationResult<string> Beautify(string[] predicates)
    {
        if (predicates.Length == 0)
            return OperationResult<string>.Fail("No predicates provided", "EMPTY_PREDICATES");

        string key = string.Join(" → ", predicates);

        // Exact match first.
        if (Templates.TryGetValue(key, out string? template))
            return OperationResult<string>.Ok(template);

        // Prefix match: find the template whose key is a prefix of the query.
        var match = Templates.FirstOrDefault(kv => key.StartsWith(kv.Key, StringComparison.Ordinal));
        if (match.Value is not null)
            return OperationResult<string>.Ok(match.Value);

        // Substring match: find any template whose key appears in the query.
        var substr = Templates.FirstOrDefault(kv => key.Contains(kv.Key, StringComparison.Ordinal));
        if (substr.Value is not null)
            return OperationResult<string>.Ok(substr.Value);

        return OperationResult<string>.Fail(
            $"No template for: {key}", "TEMPLATE_NOT_FOUND");
    }
```

> Why it matters: this is a template lookup with clear failure branches, not a generator and not an applier of code.

`29.SemanticCompiler/Fabric/Interfaces.cs:6-18`

```csharp
public interface ISemanticCompiler29
{
    // Run the full pipeline: StackDetector → RouteClassifier → E15 → E16 → E17.
    // Returns predicates, domain, and compression ratio.
    OperationResult<PipelineOutput> Compile(PipelineInput input);
}

// IStackDetector29 — detects programming language from raw text.
// Must run BEFORE any normalization (E20 Critical Rule A).
public interface IStackDetector29
{
    // Returns "csharp" | "typescript" | "python" | "unknown".
    string Detect(string rawText);
```

> Why it matters: there is a contract layer, but an interface contract is not a runtime proof of quality or of an asset lifecycle.

## 4. QA/test mapping

In this documentation subphase the tests were read/compared but not launched.

| Test file | What it covers | What it does not prove |
|---|---|---|
| `Tests/SemanticCompiler29Tests.cs` | The main SC29 branches: tokenization, role assigner, normalizer, family collapse, vocab size, stack detector, route keyword fallback, decomposer, dependency graph, beautifier, full pipeline. | Does not prove runtime host integration, the quality on a held-out corpus or a persisted trained model. |
| `Tests/PromptRoutingInputCompilerUnitTests.cs` | The use of `DevelopmentPromptCompiler` by a neighbouring logical routing path; multi-phase predicates and segments for real legacy prompts. | Does not prove that D29 itself is `ILogicalUnit` or a trained system. |
| `Tests/DependencyGraphWiringTests.cs` | `SemanticCompiler29.DependencyGraph.BuildDefault` and the use of E35 evidence in adaptive ordering. | Does not prove the execution of phases or the quality of the whole orchestration. |
| `Tests/ContinuousLearningTests.cs` / `Tests/AutonomousLearningTests.cs` | Neighbouring projects expect `ISemanticCompiler29` injection/call. | Does not prove that D29 trains models. |
| `Tests/ExperimentFixes/RouteClassifierMemoryOwnershipAndAtomicityTests.cs` (launched 2026-10-30) | The ownership of memory and the integrity of accepting a batch by `RouteClassifier.Train`: an external edit of the passed feature array does not change the answer; a refusal on an absent, empty, arrayless and broken batch keeps the former answer instead of `NOT_TRAINED`; a valid batch replaces the whole set of lessons; the same invariants through the wrapper `12.SemanticCompiler` and the consumer `23.SemanticCompilerAdapter/DomainClassifierUnit`. | Does not prove the quality of trained routing, generalization to unseen predicates, a persisted/export/import lifecycle or a gain of accuracy of the domain. |
| `Tests/ExperimentFixes/RouteClassifierNoEvidenceRefusalTests.cs` (written 2026-11-01, **not launched**: the build and the run of the platform tests are closed by the rights of the session) | The named refusal `NO_EVIDENCE_FOR_DECISION` on an empty and on an absent feature profile and on a profile **without a single common feature** (three unknown features as separate cases); the former code `NOT_TRAINED` kept on an untrained classifier with the same unfit inputs, that is, the unchanged order of the three checks; the unchanged answer on a profile with an intersection; an answer and not a refusal on a profile that intersects only with a late lesson (this guards the choice of the smallest distance instead of the first); the transfer of the new refusal code through the compatibility wrapper of project 12. | Proves neither a compilation as part of the product, nor a platform run (not launched), nor a gain of accuracy in recognizing the domain. Does not cover the case "two sets without features": after an early refusal it is unreachable from this overload and is proven only by the checked program `oracle-route-classifier-no-evidence.ps1`. Does not measure the price of the second half: what a refusal turns into at the consumer is measured in `oracle-route-classifier-zero-similarity.ps1`, panel 3. The control of the unchanged answer on an intersection does NOT prove the meaningfulness of this answer: the same panel measured that seven of the nine control requests receive one and the same topic `BUG` because of an unweighted vote. |
| `Tests/ExperimentFixes/oracle-route-classifier-zero-similarity.ps1` plus its readings `-output.txt` (run 2026-11-01, 15 comparisons, 0 failed, exit code zero) | A verbatim transfer of three variants of the classifier logic and of the **whole deterministic chain of the consumer** (`23.SemanticCompilerAdapter/DomainClassifierUnit.cs:158-267`): the distances on requests without common features; the answer of the classifier before and after; the measured price at the consumer with the name of the branch that fired, the topic, the confidence and the arguments; a control of invariance on nine requests with an intersection; a control of the order of the three checks; the sensitivity to a replacement of "the smallest distance" by "the first". | Does not compile the product project and does not launch platform tests. The context packages of the consumer (the former topics and the map of former confidence) are not modelled: not a single row of the panels passes them. The quality of routing on a live corpus, time and memory are not measured. |

## 5. Hierarchy and the trainable boundary

In the sources of `29.SemanticCompiler` there is no implementation of `ILearningMachine`, `ILogicalOrchestrator`, `ILogicalFlow` or `ILogicalUnit`. The project provides ordinary classes and fabric interfaces (`ISemanticCompiler29`, `IStackDetector29`, `IRouteClassifier29`, `ISemanticNormalizer29`, `IFamilyCollapser29`, `ILogicExtractor29`) that can be used by neighbouring projects.

`RouteClassifier.Train(...)` is a trainable-adjacent in-memory method but not a Level 5 trainable asset: there is no checkpoint, manifest, export/import, locator, fresh-load or continue-training evidence. Therefore it is marked as partial in the status of the document.

## 6. Anti-false-done

- `SemanticCompiler.csproj`, static docs, JSON/state or a smoke must not be accepted as a proof of a trained semantic compiler.
- A keyword/predicate/lexicon heuristic must not be hidden under the guise of trained semantic reasoning.
- `TemplateBeautifier` returns a string template but does not apply the change to a file and does not prove correctness.
- `DevelopmentPromptCompilation` and `PipelineOutput` are evidence for routing; they are not a result of executing a work order.
- The tests were not launched in this subphase, therefore the QA mapping is a map of the existing coverage and not a new runtime result.

## 7. The status of the implementation

| Component | File | Status | What really works now |
|---|---|---|---|
| `OperationResult<T>`, `PipelineInput`, `PipelineOutput`, `Domain` | `29.SemanticCompiler/Core/Core.cs` | ✅ Full | DTO/result envelope and five production domains + `UNKNOWN`. |
| `SemanticCompilerPipeline` | `29.SemanticCompiler/Pipeline/SemanticCompilerPipeline.cs` | ✅ Full | `Compile` performs a fixed order of stages and returns `PipelineOutput`. |
| `AstTokenizer` | `29.SemanticCompiler/Compression/AstTokenizer.cs` | ✅ Full | `Tokenize` splits by delimiters/operators, keeps the case, an empty input -> `EMPTY_INPUT`. |
| `RoleAssigner` | `29.SemanticCompiler/Compression/RoleAssigner.cs` | ✅ Full | `AssignRoles` marks `SQL`/`JSON`/`NL`/`CODE` heuristically. |
| `SemanticNormalizer` | `29.SemanticCompiler/Compression/SemanticNormalizer.cs` | ✅ Full | `Normalize` does lowercase, regex split, stopwords, suffix stem. |
| `FamilyCollapser` | `29.SemanticCompiler/Compression/FamilyCollapser.cs` | ✅ Full | `Collapse` replaces known stems by canonical ops. |
| `LogicExtractor` | `29.SemanticCompiler/Compression/LogicExtractor.cs` | ✅ Full | `Extract` looks for trigger substrings and returns a minimum of one predicate. |
| `StackDetector` | `29.SemanticCompiler/Routing/StackDetector.cs` | ✅ Full | `Detect` counts TS/Python/C# markers and returns a stack label/`unknown`. |
| `RouteClassifier` | `29.SemanticCompiler/Routing/RouteClassifier.cs` | ⚠️ Partial | `Classify(string[])` deterministic; `Classify(int[])` works only after an in-memory `Train`, without a persisted lifecycle. Since 1 November 2026 an unfit input receives the named refusal `NO_EVIDENCE_FOR_DECISION` instead of the topic of the first laid lesson: an empty profile and an absent array before the search of neighbours, and a profile without a single common feature by the smallest distance equal to one. The second half **changes** the product answer, its price is measured over the branches of the consumer's chain. |
| `DevelopmentPromptCompiler` | `29.SemanticCompiler/Development/DevelopmentPromptCompiler.cs` | ✅ Full | `Compile` builds the root compilation, segments and development predicate ids. |
| `ContextualDictionary` | `29.SemanticCompiler/Translation/ContextualDictionary.cs` | ✅ Full | `Lookup` chooses the value by the context window or the default. |
| `PatternClassifier` | `29.SemanticCompiler/Translation/PatternClassifier.cs` | ✅ Full | `Classify` determines SVO/SOV/VSO/IMPERATIVE by a POS heuristic. |
| `PatternReorderer` | `29.SemanticCompiler/Translation/PatternReorderer.cs` | ✅ Full | `Reorder` changes SOV/VSO into SVO, unknown/SVO leaves as it is. |
| `TemplateBeautifier` | `29.SemanticCompiler/Beautification/TemplateBeautifier.cs` | ✅ Full | `Beautify` looks for a exact/prefix/substring template or `TEMPLATE_NOT_FOUND`. |
| `DependencyGraph`, `Decomposer`, `StopSignalDetector` | `29.SemanticCompiler/Planning/*.cs` | ✅ Full | The sorting of domains, the splitting of a prompt and the stop rules are implemented as deterministic helpers. |
| Fabric interfaces/project wiring | `29.SemanticCompiler/Fabric/Interfaces.cs`, `29.SemanticCompiler/SemanticCompiler.csproj` | ✅ Full | The contracts and the assembly/root namespace `SemanticCompiler29`; this is wiring, not runtime quality. |
