# AgentAlgorithms Enhancement Plan v5.0
## ContextWindowManager + AgentOrchestrator
## Detailed plan for Claude Code v1.0

**Project:** `22.AgentAlgorithms`
**Ground:** E38v2 SkillRetriever (+100%, 86% load_reduction) + E35 DependencyDetector (+30%)
**Status of 21-23:** FileChangeApplier fuzzy+multi-patch ✅ db80dc5 · ComplexTaskDecomposer false-CONJ ✅ db80dc5
**This document does not concern XIIGen.**

---

## Two components

| Component | File | What we add | Experiment |
|---|---|---|---|
| ContextWindowManager | `Context/ContextWindowManager.cs` | SkillRetriever: 6 skills instead of 46 + AstTokenBudget | E38v2 +100%, 86% load_reduction |
| AgentOrchestrator | `MultiAgent/AgentOrchestrator.cs` | DependencyDetector: order + parallelism | E35 +30% |

---

---

# Placement 1 — ContextWindowManager: SkillRetriever + AstTokenBudget

## What is not right at present

```csharp
// Now: the same calculation for all content
private static int CountTokens(string text) => (int)Math.Ceiling(text.Length / 4.0);
```

Two defects:

**Defect A — an inaccurate token budget.**
`text.Length / 4` estimates C# code and documentation the same way.
E11 showed that an AST token describes a method 5.2x more efficiently than BPE:
`"fn bool ValidateToken(string) [If NullCheck ReturnFalse]"` = 1 AST token = 20+ BPE tokens.
Result: with a budget of 8 000, ~10 files fit instead of 48 (measured in v3.0).

**Defect B — no skill filtering.**
ContextWindowManager puts everything it receives into the context.
If the candidates include 46 skills, all 46 get into the window,
pushing out the user's code.
E38v2 showed: KNN on the task predicates selects the right 6 skills with 95% accuracy.
fallback at confidence < 0.40 → load all (22% of cases).

## What we add

### 1a — AstTokenBudget (from Enhancement Plan v3.0, Placement 0a)

```csharp
// ITokenBudgetCalculator — factory interface (Fabric First).
// Different content types have different information density.
public interface ITokenBudgetCalculator
{
    // Estimate the tokens for content of a given type.
    int Estimate(string content, ContentType type);
}

public enum ContentType
{
    CSharpCode,       // AST tokens: 1 node ≈ 5.2 BPE (E11)
    Documentation,    // text.Length / 5  (the prose BPE vocab covers it better)
    NaturalLanguage,  // text.Length / 4  (standard)
    SkillDocument,    // text.Length / 4  (markdown prose)
}

// AstTokenBudgetCalculator — implementation through E11.
// Path: 22.AgentAlgorithms/Context/AstTokenBudgetCalculator.cs
public sealed class AstTokenBudgetCalculator : ITokenBudgetCalculator
{
    // C# file: we count AST nodes with a heuristic (every ~20 characters = 1 node).
    // An exact Roslyn count is too expensive for runtime — the heuristic is sufficient.
    private const double CSharpBytesPerAstNode = 20.0;

    public int Estimate(string content, ContentType type) => type switch
    {
        ContentType.CSharpCode      => (int)Math.Ceiling(content.Length / CSharpBytesPerAstNode),
        ContentType.Documentation   => (int)Math.Ceiling(content.Length / 5.0),
        ContentType.NaturalLanguage => (int)Math.Ceiling(content.Length / 4.0),
        ContentType.SkillDocument   => (int)Math.Ceiling(content.Length / 4.0),
        _                           => (int)Math.Ceiling(content.Length / 4.0),
    };
}
```

### 1b — SkillFilter inside AssembleAsync

```csharp
// ISkillFilter — factory interface.
// Filters the skill candidates by the predicate profile of the task.
public interface ISkillFilter
{
    // Return the top-K skills for this task.
    // If confidence < threshold → return all (fallback).
    OperationResult<IReadOnlyList<TextChunk>> Filter(
        IReadOnlyList<TextChunk> skillCandidates,
        string                  taskDescription,
        int                     topK = 5,
        double                  confidenceThreshold = 0.40);
}

// KnnSkillFilter — implementation based on E38v2.
// Path: 22.AgentAlgorithms/Context/KnnSkillFilter.cs
public sealed class KnnSkillFilter : ISkillFilter
{
    private readonly ICodeIndex _index; // BM25 index of the skills (from E04/E09)

    public KnnSkillFilter(ICodeIndex index) => _index = index;

    public OperationResult<IReadOnlyList<TextChunk>> Filter(
        IReadOnlyList<TextChunk> skillCandidates,
        string                  taskDescription,
        int                     topK = 5,
        double                  confidenceThreshold = 0.40)
    {
        if (!skillCandidates.Any())
            return OperationResult<IReadOnlyList<TextChunk>>.Ok(skillCandidates);

        // Search by the predicate profile of the task
        var query  = new CodeQuery(taskDescription);
        var ranked = _index.Search(query, topK: topK);

        if (!ranked.IsSuccess || !ranked.Value!.Any())
            return OperationResult<IReadOnlyList<TextChunk>>.Ok(skillCandidates); // fallback

        // Confidence = score of the top-1 / total score of the top-K
        double topScore   = ranked.Value!.First().Score;
        double totalScore = ranked.Value!.Sum(r => r.Score) + 1e-9;
        double confidence = topScore / totalScore;

        if (confidence < confidenceThreshold)
            return OperationResult<IReadOnlyList<TextChunk>>.Ok(skillCandidates); // fallback: all

        // Take only the top-K skills
        var topIds     = ranked.Value!.Select(r => r.FileId).ToHashSet();
        var filtered   = skillCandidates
            .Where(c => topIds.Contains(c.Id))
            .ToList();

        return OperationResult<IReadOnlyList<TextChunk>>.Ok(filtered);
    }
}
```

### Update ContextWindowManager

```csharp
// ContextWindowManager — updated version.
// Path: 22.AgentAlgorithms/Context/ContextWindowManager.cs
public sealed class ContextWindowManager
{
    private readonly SemanticRanker         _ranker;
    private readonly ContextCompactor       _compactor;
    private readonly ITokenBudgetCalculator _budget;    // NEW: AstTokenBudget
    private readonly ISkillFilter           _skills;    // NEW: KnnSkillFilter
    private readonly int                    _tokenBudget;

    public ContextWindowManager(
        SemanticRanker         ranker,
        ContextCompactor       compactor,
        ITokenBudgetCalculator budget,
        ISkillFilter           skills,
        int                    tokenBudget = 8000)
    {
        _ranker      = ranker;
        _compactor   = compactor;
        _budget      = budget;
        _skills      = skills;
        _tokenBudget = tokenBudget;
    }

    public async Task<OperationResult<IReadOnlyList<TextChunk>>> AssembleAsync(
        IReadOnlyList<TextChunk> candidates,
        string                   query)
    {
        // Split the candidates into skills and code
        var skillChunks = candidates.Where(c => c.Type == ContentType.SkillDocument).ToList();
        var codeChunks  = candidates.Where(c => c.Type != ContentType.SkillDocument).ToList();

        // Filter the skills through KNN (E38v2: 6 instead of 46)
        var filteredSkills = _skills.Filter(skillChunks, query);
        if (!filteredSkills.IsSuccess)
            return OperationResult<IReadOnlyList<TextChunk>>.Fail(
                filteredSkills.ErrorMessage, "SKILL_FILTER_FAILED");

        // Combine: code + filtered skills
        var allCandidates = codeChunks.Concat(filteredSkills.Value!).ToList();

        // Rank by relevance
        var rankResult = await _ranker.RankAsync(allCandidates, query);
        if (!rankResult.IsSuccess)
            return OperationResult<IReadOnlyList<TextChunk>>.Fail(
                rankResult.ErrorMessage, rankResult.ErrorCode);

        // Fill the window with an exact budget per content type (E11)
        var selected   = new List<TextChunk>();
        int usedTokens = 0;

        foreach (var chunk in rankResult.Value!)
        {
            int tokens = _budget.Estimate(chunk.Content, chunk.Type);
            if (usedTokens + tokens > _tokenBudget) break;
            selected.Add(chunk);
            usedTokens += tokens;
        }

        return OperationResult<IReadOnlyList<TextChunk>>.Ok(selected);
    }

    public async Task<OperationResult<List<ConversationMessage>>> CompactHistoryAsync(
        List<ConversationMessage> history,
        Func<List<ConversationMessage>, Task<string>> summaryGenerator)
        => await _compactor.CompactAsync(history, summaryGenerator);
}
```

## TextChunk: add the field Type

```csharp
// Add to the existing TextChunk:
public sealed record TextChunk(string Id, string Content, double Score = 0.0,
    ContentType Type = ContentType.NaturalLanguage); // NEW field
```

## Before / After

| Metric | Before | After |
|---|---|---|
| Skills in the context | 46 (all) | ~6 (95% accuracy) |
| Budget for code | ~10 files at 8K | ~48 files at the same 8K |
| fallback_rate | — | ~22% (confidence < 0.40) |
| Ground | — | E38v2 +100%, E11 AST 5.2x |

## Gate B

- `ContextWindowManager_SkillFilter_ReducesCount`: `filtered.Count <= 10 < 46`
- `ContextWindowManager_AstBudget_CodeCostsLess`: `Estimate(csharpCode, CSharpCode) < Estimate(csharpCode, NaturalLanguage)`
- `ContextWindowManager_Fallback_WhenLowConfidence`: with an empty index → return all skills

---

---

# Placement 2 — AgentOrchestrator: DependencyDetector + parallel execution

## What is not right at present

```csharp
// Now: just a foreach — tasks go in the order in which they arrived
foreach (var subTask in decomposed.Value!)
{
    var subResult = await _bus.AssignTaskAsync(agent.Name, subTask.Description);
    ...
}
```

Three defects:

**Defect A — no order.** ARCH must go before CODE_Q: implementation must not start
before the architecture is defined. Now this is not guaranteed.

**Defect B — no parallelism.** CODE_Q and REFACTOR can go in parallel
if both depend only on ARCH (already executed). Now it is always sequential.

**Defect C — no mechanism to pass the result on.** When ARCH is finished,
CODE_Q must receive its result as context. Now the results are just piled up.

## What we add

### 2a — DependencyGraph

```csharp
// DependencyGraph — graph of the dependencies between subtasks.
// Path: 22.AgentAlgorithms/MultiAgent/DependencyGraph.cs
public sealed class DependencyGraph
{
    // Edges: (from, to) = "to" depends on "from"
    private readonly Dictionary<string, List<string>> _edges = new();

    // Register a dependency: taskB is executed AFTER taskA.
    public void AddDependency(string taskARole, string taskBRole)
    {
        if (!_edges.ContainsKey(taskARole))
            _edges[taskARole] = new List<string>();
        _edges[taskARole].Add(taskBRole);
    }

    // Topological sort by levels (BFS).
    // Each level is a group of tasks that can be executed in parallel.
    public OperationResult<IReadOnlyList<IReadOnlyList<SubTask>>> Sort(
        IReadOnlyList<SubTask> tasks)
    {
        // We count the in-degree for each task
        var inDegree = tasks.ToDictionary(t => t.RequiredRole, _ => 0);

        foreach (var (from, toList) in _edges)
            foreach (var to in toList)
                if (inDegree.ContainsKey(to))
                    inDegree[to]++;

        // BFS by levels
        var levels   = new List<IReadOnlyList<SubTask>>();
        var queue    = new Queue<SubTask>(tasks.Where(t => inDegree[t.RequiredRole] == 0));

        while (queue.Any())
        {
            var level = new List<SubTask>();
            int count = queue.Count;

            for (int i = 0; i < count; i++)
            {
                var task = queue.Dequeue();
                level.Add(task);

                if (_edges.TryGetValue(task.RequiredRole, out var dependents))
                    foreach (var dep in dependents)
                    {
                        inDegree[dep]--;
                        if (inDegree[dep] == 0)
                            queue.Enqueue(tasks.First(t => t.RequiredRole == dep));
                    }
            }

            if (level.Any()) levels.Add(level);
        }

        // Check that all tasks got in (no cycles)
        if (levels.Sum(l => l.Count) != tasks.Count)
            return OperationResult<IReadOnlyList<IReadOnlyList<SubTask>>>.Fail(
                "Cycle detected in task dependencies.", "DEPENDENCY_CYCLE");

        return OperationResult<IReadOnlyList<IReadOnlyList<SubTask>>>.Ok(levels);
    }
}
```

### 2b — Update AgentOrchestrator

```csharp
// AgentOrchestrator — updated version.
// Path: 22.AgentAlgorithms/MultiAgent/AgentOrchestrator.cs
public sealed class AgentOrchestrator
{
    private readonly Dictionary<string, SubAgentDefinition> _agents
        = new(StringComparer.OrdinalIgnoreCase);
    private readonly IAgentMessageBus       _bus;
    private readonly ComplexTaskDecomposer  _decomposer;
    private readonly DependencyGraph        _deps;        // NEW

    public AgentOrchestrator(
        IAgentMessageBus      bus,
        ComplexTaskDecomposer decomposer,
        DependencyGraph?      deps = null)
    {
        _bus        = bus;
        _decomposer = decomposer;
        _deps       = deps ?? BuildDefaultDependencies(); // NEW
    }

    public void Register(SubAgentDefinition agent)
        => _agents[agent.Role] = agent;

    public async Task<OperationResult<string>> RunAsync(string task)
    {
        var decomposed = _decomposer.Decompose(task);
        if (!decomposed.IsSuccess)
            return OperationResult<string>.Fail(decomposed.ErrorMessage, "DECOMPOSITION_FAILED");

        // Topological sort → levels of parallel execution (NEW)
        var sorted = _deps.Sort(decomposed.Value!);
        if (!sorted.IsSuccess)
            return OperationResult<string>.Fail(sorted.ErrorMessage, sorted.ErrorCode);

        var results        = new List<string>();
        var contextBuilder = new StringBuilder(); // accumulate the results to pass them forward

        foreach (var level in sorted.Value!)
        {
            // All tasks of one level — we launch them in parallel
            var levelTasks = level.Select(async subTask =>
            {
                if (!_agents.TryGetValue(subTask.RequiredRole, out var agent))
                    return OperationResult<string>.Fail(
                        $"No sub-agent for role '{subTask.RequiredRole}'.", "MISSING_SUBAGENT");

                // Pass the results of the previous levels as context (NEW)
                string taskWithContext = contextBuilder.Length > 0
                    ? $"{subTask.Description}\n\n[Previous results]\n{contextBuilder}"
                    : subTask.Description;

                return await _bus.AssignTaskAsync(agent.Name, taskWithContext);
            }).ToList();

            var levelResults = await Task.WhenAll(levelTasks);

            foreach (var result in levelResults)
            {
                if (!result.IsSuccess)
                    return OperationResult<string>.Fail(
                        $"Sub-agent failed: {result.ErrorMessage}", "SUBAGENT_FAILED");
                results.Add(result.Value!);
                contextBuilder.AppendLine(result.Value!);
            }
        }

        return OperationResult<string>.Ok(string.Join("\n\n", results));
    }

    // Default values by default from E35 DependencyDetector.
    // ARCH → CODE_Q, ARCH → REFACTOR, PLAN → CODE_Q, PLAN → ARCH
    private static DependencyGraph BuildDefaultDependencies()
    {
        var graph = new DependencyGraph();
        graph.AddDependency("ARCH",    "CODE_Q");     // architecture before implementation
        graph.AddDependency("ARCH",    "REFACTOR");   // architecture before refactoring
        graph.AddDependency("PLAN",    "ARCH");       // plan before architecture
        graph.AddDependency("PLAN",    "CODE_Q");     // plan before implementation
        graph.AddDependency("CODE_Q",  "BUG");        // code before debugging
        return graph;
    }
}
```

## Before / After

| Scenario | Before | After |
|---|---|---|
| "Design auth AND implement service" | ARCH and CODE_Q in random order | ARCH → CODE_Q (guaranteed) |
| "Refactor AND add tests" | sequentially | in parallel (no dependency) |
| Passing the context | no | CODE_Q receives the result of ARCH |
| Ground | — | E35 +30%, E49 +44% |

## Gate B

- `DependencyGraph_ArchBeforeCodeQ`: `levels[0]` contains ARCH, `levels[1]` — CODE_Q
- `DependencyGraph_IndependentTasksParallel`: CODE_Q and REFACTOR in one level if both depend on ARCH
- `DependencyGraph_CycleDetected`: tasks with a cyclic dependency → `DEPENDENCY_CYCLE`
- `AgentOrchestrator_ContextPropagated`: the description of CODE_Q contains the result of ARCH

---

## Order of implementation

| Step | What | File | Days | Gate B |
|---|---|---|---|---|
| 1 | `AstTokenBudgetCalculator` + `ITokenBudgetCalculator` | `Context/AstTokenBudgetCalculator.cs` | 0.5 | `CSharpCode < NaturalLanguage` for the same text |
| 2 | `KnnSkillFilter` + `ISkillFilter` + update `TextChunk` | `Context/KnnSkillFilter.cs` | 1 | filtered ≤ 10, fallback at confidence < 0.40 |
| 3 | Update `ContextWindowManager` | `Context/ContextWindowManager.cs` | 0.5 | all 3 Gate B |
| 4 | `DependencyGraph` | `MultiAgent/DependencyGraph.cs` | 1 | cycle → error, ARCH before CODE_Q |
| 5 | Update `AgentOrchestrator` | `MultiAgent/AgentOrchestrator.cs` | 0.5 | all 4 Gate B |
| 6 | Tests + ComparisonHarness v5.0 | `AgentComparisonHarness.cs` | 1 | all metrics enhanced ≥ original |
| | **Total** | | **4.5 days** | |

## Tests

| Test | Expectation | What it checks |
|---|---|---|
| `AstBudget_CSharpCostsLessThanProse` | `csharpTokens < proseTokens` for the same length | E11 AST efficiency |
| `SkillFilter_TopKReturned` | `filtered.Count == 5` at high confidence | E38v2 load reduction |
| `SkillFilter_FallbackOnLowConfidence` | `filtered.Count == allSkills.Count` at confidence < 0.40 | E38v2 fallback 22% |
| `DependencyGraph_LevelOrder_ArchFirst` | `levels[0][0].RequiredRole == "ARCH"` | E35 ordering |
| `DependencyGraph_ParallelLevel_CodeQAndRefactor` | both in `levels[1]` | E35 parallelism |
| `AgentOrchestrator_PropagatesContext` | the description contains `[Previous results]` | context between levels |
| `ComparisonHarness_SkillsReduced` | `enhanced.skill_count <= original.skill_count / 4` | E38v2 86% reduction |
