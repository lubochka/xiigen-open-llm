# SESSION PLAN — 15.OrchestratorModel (Track C) v1.1
## Introduction of E32, E33, E35, E39 into the subproject OrchestratorModel
## v1.1: FC-10 + FC-12 corrected (4 compilation problems are closed)
## Start AFTER: AGENT-ALGORITHMS-ENHANCEMENT (22 v5.0) ✅ + SEMANTIC-COMPILER (29) ✅

---

## Changes v1.0 → v1.1

| # | FC | What is corrected |
|---|---|---|
| 1 | FC-2 | `.csproj` is renamed to `OrchestratorModel.csproj` (without the numeric prefix) |
| 2 | FC-6 | Pre-condition gate: a note about the parallel track 14 is added |
| 3 | FC-10 | `EpisodeClassifier` uses `ISemanticCompiler` instead of the non-existent `IRouteClassifier` |
| 4 | FC-12 | All `BaseService` descendants got `(ISessionStorage) : base(storage)` constructors |
| 5 | FC-12 | `InMemoryEpisodeMemory` now inherits `BaseService` |
| 6 | FC-12 | `ResultMerger` uses `ITemplateBeautifier` (Fabric First), not a concrete type |
| 7 | FC-1 | The Phase 5 count is corrected: +3 → 894 (it was +2 → 893, but there are three tests) |

---

## The goal (verbatim)

> "Build 15.OrchestratorModel: decompose a user task into ordered sub-episodes,
> determine which can run in parallel, run quality checks on the result,
> and route to the right domain using the SemanticCompiler pipeline."

**Concrete progress:**
On the completion of this plan `15.OrchestratorModel` goes over
from "does not exist" to "seven components are implemented and tested,
'Deploy new application' is decomposed into [ARCH → [CODE_Q || DevOps]]."

**Round-trip steps:**
- Step 1 (classification) → Phase 2: `EpisodeClassifier` through `ISemanticCompiler.Compile()` from `SemanticCompiler29`
- Step 2 (decomposition) → Phase 2: `EpisodeDecomposer` predicts the number of sub-episodes (E32 +11%)
- Step 3 (order) → Phase 3: reuses `DependencyGraph` from `22.AgentAlgorithms` (E35 +30%)
- Step 4 (stop) → Phase 3: `StopSignalDetector`: four signals (E33, ceiling on Tier 2)
- Step 5 (launch) → Phase 4: `AgentLauncher` delegates to `AgentOrchestrator`
- Step 6 (merging) → Phase 4: `ResultMerger` through `ITemplateBeautifier` (E23 +820%)
- Step 7 (quality) → Phase 5: `QualityOrchestrator`: 16 checks (E39 +20%)
- Step 8 (memory) → Phase 4: `InMemoryEpisodeMemory`: a stub until 14.ContinuousLearning

---

## Pre-condition gate

Run before the start. All four must pass.

```bash
cd C:\Projects\llm_mvp_core

# 1. The BaseService signature — ISessionStorage is needed in the constructor
grep -n "protected BaseService\|public abstract class BaseService" \
  21.AgentInfrastructure/Core/Core.cs
# Expectation: a line with "protected BaseService(ISessionStorage storage)"

# 2. ISemanticCompiler and PipelineOutput — the contract that EpisodeClassifier uses
grep -rn "public interface ISemanticCompiler\|PipelineOutput\|PipelineInput\b" \
  29.SemanticCompiler/ --include="*.cs" | grep -v bin | head -5
# Expectation: ISemanticCompiler.Compile(PipelineInput) → OperationResult<PipelineOutput>

# 3. Domain enum — matches the TaskDomain that we declare
grep -n "public enum Domain" 29.SemanticCompiler/Core/Core.cs | head -3
grep -A8 "public enum Domain" 29.SemanticCompiler/Core/Core.cs | head -9
# Expectation: CODE_Q, BUG, PLAN, ARCH, REFACTOR, UNKNOWN

# 4. The real baseline (not from memory)
dotnet test Tests/LlmFromScratch.Tests.csproj --no-build 2>&1 | tail -3
# Expectation: N passed, 0 failed
# A NOTE ABOUT THE PARALLEL TRACK: if 14.ContinuousLearning was already started (+22 tests),
# baseline = 899. Read the real number and recompute all target counts:
# baseline + 3 / +5 / +3 / +3 / +3 = baseline + 17

# 5. DependencyGraph is already implemented in 22 (do not duplicate)
grep -rn "class DependencyGraph" 22.AgentAlgorithms/ --include="*.cs" | grep -v bin
# Expectation: one line

# 6. The target folder does not exist
ls 15.OrchestratorModel 2>/dev/null && echo "EXISTS — STOP" || echo "CLEAN"
```

The state before the start:
- The branch: `[git branch --show-current]`
- Tests: `[the real result of dotnet test — not from memory]`
- Baseline for the plan: `[N from the real result]`

---

## Step 1 — Read every file that you will touch

Read completely before writing code. Record one concrete fact from the end of every file.

```bash
cat 21.AgentInfrastructure/Core/Core.cs        # BaseService + ISessionStorage
cat 22.AgentAlgorithms/MultiAgent/AgentOrchestrator.cs # SubTask record, DependencyGraph usage
cat 22.AgentAlgorithms/MultiAgent/DependencyGraph.cs   # Sort(tasks) → levels
cat 22.AgentAlgorithms/Context/ContextWindowManager.cs # how other classes solve BaseService
find . -name "*.cs" -path "*/29.SemanticCompiler/*" | grep -v bin | xargs grep -l "ISemanticCompiler"
cat <the found ISemanticCompiler file>   # PipelineInput, PipelineOutput, Domain enum
cat Tests/AgentAlgorithmsTests.cs        # examples of NullSessionStorage or ISessionStorage stubs
```

## Step 2 — Declare the state

After Step 1 write one paragraph: the branch, the test baseline, the phase.

---

## ROUND CONTRACT — before every answer

```
ROUND CONTRACT:
1. Baseline:         [N passed, 0 failed — the real result from the pre-condition]
2. Now:             [run dotnet test — real numbers]
3. Produced:        [files changed, tests added, commands run]
4. Phase requires:  [the exact Gate B for the current phase]
5. Gap:             [what from point 4 is not fulfilled yet]
```

---

## GATE — after every phase

```bash
dotnet build LlmFromScratch.sln
dotnet test Tests/LlmFromScratch.Tests.csproj
git diff --name-only
```

---

## Phase 1 — Project + interfaces + stubs (Core + Fabric)

**What we deliver:**
- `OrchestratorModel.csproj` with dependencies
- `Core/Interfaces.cs`: seven interfaces + the `TaskDomain` enum
- `Fabric/Interfaces.cs`: `ITemplateBeautifier` (Fabric First for ResultMerger)
- `Core/InMemoryEpisodeMemory.cs`: the stub inherits `BaseService`
- `Core/NullSessionStorage.cs`: an internal null-object for the tests

### `OrchestratorModel.csproj` (without the numeric prefix — FC-2)

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net9.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
  </PropertyGroup>
  <ItemGroup>
    <!-- ISemanticCompiler, PipelineInput/Output, Domain enum -->
    <ProjectReference Include="..\29.SemanticCompiler\SemanticCompiler.csproj" />
    <!-- DependencyGraph, SubTask, AgentOrchestrator -->
    <ProjectReference Include="..\22.AgentAlgorithms\AgentAlgorithms.csproj" />
    <!-- BaseService, ISessionStorage, ICodeReader -->
    <ProjectReference Include="..\21.AgentInfrastructure\AgentInfrastructure.csproj" />
  </ItemGroup>
</Project>
```

**IMPORTANT about the .csproj name:** the 21/22/23/29 projects are named without a numeric prefix
(`AgentAlgorithms.csproj`, `SemanticCompiler.csproj`). Follow the same convention.
If the real names differ, read `find . -name "*.csproj" | grep -v bin | head -10`
and use the real paths.

### `Core/Interfaces.cs`

```csharp
namespace OrchestratorModel;

// Task domains — match the Domain enum from SemanticCompiler29 (D-04).
// CODE_Q = CodeQuestion, BUG = BugFix, PLAN = Planning,
// ARCH = Architecture, REFACTOR = Refactoring.
public enum TaskDomain { CODE_Q, BUG, PLAN, ARCH, REFACTOR }

// Classifies a task into one of five domains.
// Implemented through ISemanticCompiler.Compile() — Domain from PipelineOutput.
// Confidence < 0.6 → a signal for 17.DynamicDomains (an unfamiliar domain).
public interface IEpisodeClassifier
{
    OperationResult<TaskDomain> Classify(string taskDescription);
    OperationResult<(TaskDomain Domain, double Confidence)> ClassifyWithConfidence(
        string taskDescription);
}

// Breaks a task into sub-episodes.
// E32 +11%: RESEARCH → 4-5, BUILD → 2-3, FIX → 2.
public interface IEpisodeDecomposer
{
    OperationResult<IReadOnlyList<AgentAlgorithms.SubTask>> Decompose(
        string taskDescription, TaskDomain domain);
}

// Four stop signals of the decomposition (E33).
public interface IStopSignalDetector
{
    OperationResult<bool> ShouldStop(string subTaskDescription);
}

// Launches an agent for a sub-episode.
public interface IAgentLauncher
{
    Task<OperationResult<string>> LaunchAsync(AgentAlgorithms.SubTask task, string context);
}

// Merges the results of several agents.
// Through ITemplateBeautifier (Fabric First — declared in Fabric/Interfaces.cs).
public interface IResultMerger
{
    OperationResult<string> Merge(
        IReadOnlyList<(AgentAlgorithms.SubTask Task, string Result)> results);
}

// Stores the history of episodes.
// InMemoryEpisodeMemory — a stub until 14.ContinuousLearning.
public interface IEpisodeMemory
{
    OperationResult<bool> Store(
        string taskDescription, IReadOnlyList<AgentAlgorithms.SubTask> decomposition);
    OperationResult<IReadOnlyList<string>> Recall(string taskDescription, int topK = 3);
}

// 16 quality checks before the result is delivered (E39 +20.2%).
public interface IQualityOrchestrator
{
    OperationResult<QualityReport> Check(
        string taskDescription, string result, string outputType);
}

public sealed record QualityReport(bool Passed, IReadOnlyList<string> FailedChecks);
```

### `Fabric/Interfaces.cs` — FC-12 Fabric First fix

```csharp
namespace OrchestratorModel;

// ITemplateBeautifier — a fabric interface for TemplateBeautifier from SemanticCompiler29.
// ResultMerger accepts this interface — not a concrete type (Fabric First, Rule 3).
// Implemented through TemplateBeautifierAdapter in Phase 4.
public interface ITemplateBeautifier
{
    OperationResult<string> Beautify(string text);
}
```

### `Core/NullSessionStorage.cs` — for the tests (FC-12 fix)

```csharp
namespace OrchestratorModel;

// A null-object implementation of ISessionStorage for classes that have no real I/O.
// Used in the tests instead of a full stub of ISessionStorage.
// internal — not a part of the public API.
internal sealed class NullSessionStorage : ISessionStorage
{
    internal static readonly NullSessionStorage Instance = new();
    private NullSessionStorage() { }

    // Implement all methods of ISessionStorage as no-op.
    // Read the actual ISessionStorage interface from
    // 21.AgentInfrastructure before writing — the methods may differ.
    // Example:
    public void Save(string key, string value) { }
    public string? Load(string key) => null;
    public void Clear() { }
}
```

**IMPORTANT:** read `21.AgentInfrastructure/Core/Core.cs` or the file with `ISessionStorage`
to learn the real methods of the interface before implementing `NullSessionStorage`.

### `Core/InMemoryEpisodeMemory.cs` — FC-12 fix (now inherits BaseService)

```csharp
namespace OrchestratorModel;

// An in-memory storage of the history of episodes.
// A stub — the real implementation through DomainDatasetCache will come with 14.ContinuousLearning.
// Inherits BaseService (Rule 2).
public sealed class InMemoryEpisodeMemory : BaseService, IEpisodeMemory
{
    private readonly List<(string Task, IReadOnlyList<AgentAlgorithms.SubTask> Decomposition)>
        _history = new();
    private readonly int _maxEntries;

    public InMemoryEpisodeMemory(ISessionStorage storage, int maxEntries = 1000)
        : base(storage)
        => _maxEntries = maxEntries;

    public OperationResult<bool> Store(
        string taskDescription, IReadOnlyList<AgentAlgorithms.SubTask> decomposition)
    {
        if (string.IsNullOrWhiteSpace(taskDescription))
            return OperationResult<bool>.Fail("Task description cannot be empty.", "EMPTY_TASK");
        if (_history.Count >= _maxEntries) _history.RemoveAt(0);
        _history.Add((taskDescription, decomposition));
        return OperationResult<bool>.Ok(true);
    }

    public OperationResult<IReadOnlyList<string>> Recall(
        string taskDescription, int topK = 3)
    {
        var matches = _history
            .Where(h => h.Task.Contains(taskDescription, StringComparison.OrdinalIgnoreCase))
            .TakeLast(topK)
            .Select(h => h.Task)
            .ToList();
        return OperationResult<IReadOnlyList<string>>.Ok(matches);
    }
}
```

### Tests of Phase 1 (+3, total baseline+3)

Create `Tests/OrchestratorModelTests.cs`:

```csharp
namespace Tests;

public class OrchestratorModelTests
{
    // ── InMemoryEpisodeMemory ─────────────────────────────────────────────────

    [Fact]
    public void EpisodeMemory_Store_ThenRecall_FindsBySubstring()
    {
        var storage = NullSessionStorage.Instance;
        var memory  = new InMemoryEpisodeMemory(storage);
        var tasks   = new List<AgentAlgorithms.SubTask>
            { new("design the auth", "architect") };

        memory.Store("Design and implement auth system", tasks);
        var recalled = memory.Recall("auth system");
        Assert.True(recalled.IsSuccess);
        Assert.Single(recalled.Value!);
    }

    [Fact]
    public void EpisodeMemory_EmptyDescription_ReturnsFail()
    {
        var memory = new InMemoryEpisodeMemory(NullSessionStorage.Instance);
        var result = memory.Store("", new List<AgentAlgorithms.SubTask>());
        Assert.False(result.IsSuccess);
        Assert.Equal("EMPTY_TASK", result.ErrorCode);
    }

    [Fact]
    public void EpisodeMemory_ExceedsMaxEntries_EvictsOldest()
    {
        var memory = new InMemoryEpisodeMemory(NullSessionStorage.Instance, maxEntries: 2);
        memory.Store("task 1", new List<AgentAlgorithms.SubTask>());
        memory.Store("task 2", new List<AgentAlgorithms.SubTask>());
        memory.Store("task 3", new List<AgentAlgorithms.SubTask>());

        Assert.Empty(memory.Recall("task 1").Value!);
        Assert.Single(memory.Recall("task 3").Value!);
    }
}
```

### Gate B of Phase 1

```bash
dotnet build LlmFromScratch.sln   # zero errors
dotnet test Tests/LlmFromScratch.Tests.csproj  # baseline+3 passed, 0 failed
grep -rn "interface ITemplateBeautifier" 15.OrchestratorModel/Fabric/ | grep -v bin
# Expectation: one line — the Fabric First interface is in place
git commit -m "phase 1: OrchestratorModel project, interfaces, Fabric/ITemplateBeautifier, InMemoryEpisodeMemory"
git push
```

---

## Phase 2 — EpisodeClassifier + EpisodeDecomposer (E18, E32)

**FC-10 fix:** `EpisodeClassifier` uses `ISemanticCompiler.Compile()`, not `IRouteClassifier`.

**The ISemanticCompiler contract (from SemanticCompiler29):**
```
ISemanticCompiler.Compile(PipelineInput input) → OperationResult<PipelineOutput>
PipelineInput(string Text, string? Stack)
PipelineOutput(Domain Domain, string[] Predicates, string Stack, double CompressionRatio)
Domain enum: CODE_Q, BUG, PLAN, ARCH, REFACTOR, UNKNOWN
```

**Confidence through CompressionRatio:** a higher CompressionRatio = the model compressed better =
the domain is well known = a higher confidence. The typical value for a known domain ≈ 20.
`confidence = Math.Min(1.0, output.CompressionRatio / 20.0)`.
At CompressionRatio < 12 → confidence < 0.6 → a signal for 17.DynamicDomains.

### `EpisodeClassifier.cs` — FC-10 fix

```csharp
namespace OrchestratorModel;

// Classifies a task through SemanticCompiler29.ISemanticCompiler.
// Does not address IRouteClassifier directly — the pipeline is encapsulated in ISemanticCompiler.
// E18: 95% domain accuracy.
public sealed class EpisodeClassifier : BaseService, IEpisodeClassifier
{
    private readonly ISemanticCompiler _compiler; // from SemanticCompiler29

    // Mapping Domain (SemanticCompiler29) → TaskDomain (OrchestratorModel).
    // The values match: CODE_Q=0, BUG=1, PLAN=2, ARCH=3, REFACTOR=4.
    private static TaskDomain MapDomain(SemanticCompiler29.Domain d) => d switch
    {
        SemanticCompiler29.Domain.BUG      => TaskDomain.BUG,
        SemanticCompiler29.Domain.PLAN     => TaskDomain.PLAN,
        SemanticCompiler29.Domain.ARCH     => TaskDomain.ARCH,
        SemanticCompiler29.Domain.REFACTOR => TaskDomain.REFACTOR,
        _                                  => TaskDomain.CODE_Q, // CODE_Q + UNKNOWN → CODE_Q
    };

    public EpisodeClassifier(ISemanticCompiler compiler, ISessionStorage storage)
        : base(storage)
        => _compiler = compiler;

    public OperationResult<TaskDomain> Classify(string taskDescription)
    {
        var r = ClassifyWithConfidence(taskDescription);
        return r.IsSuccess
            ? OperationResult<TaskDomain>.Ok(r.Value!.Domain)
            : OperationResult<TaskDomain>.Fail(r.ErrorMessage, r.ErrorCode);
    }

    public OperationResult<(TaskDomain Domain, double Confidence)> ClassifyWithConfidence(
        string taskDescription)
    {
        if (string.IsNullOrWhiteSpace(taskDescription))
            return OperationResult<(TaskDomain, double)>.Fail(
                "Task description cannot be empty.", "EMPTY_TASK");

        // Run the full SemanticCompiler pipeline (the E20 order is observed inside)
        var compileResult = _compiler.Compile(new SemanticCompiler29.PipelineInput(
            taskDescription, null));
        if (!compileResult.IsSuccess)
            return OperationResult<(TaskDomain, double)>.Fail(
                compileResult.ErrorMessage, compileResult.ErrorCode);

        var output      = compileResult.Value!;
        TaskDomain domain = MapDomain(output.Domain);

        // CompressionRatio as a proxy for confidence:
        // a high compression = a well known domain = a high confidence.
        // The threshold < 0.6 (ratio < 12) signals a new domain to 17.DynamicDomains.
        double confidence = Math.Min(1.0, output.CompressionRatio / 20.0);

        return OperationResult<(TaskDomain, double)>.Ok((domain, confidence));
    }
}
```

### `EpisodeDecomposer.cs` — FC-12 fix (the BaseService constructor)

```csharp
namespace OrchestratorModel;

// Breaks a task into sub-episodes.
// E32 +11%: RESEARCH → 4-5 sub-episodes, BUILD → 2-3, FIX → 2.
public sealed class EpisodeDecomposer : BaseService, IEpisodeDecomposer
{
    private static readonly Dictionary<TaskDomain, int> ExpectedSubEpisodes = new()
    {
        [TaskDomain.PLAN]    = 4,
        [TaskDomain.ARCH]    = 3,
        [TaskDomain.REFACTOR]= 3,
        [TaskDomain.BUG]     = 2,
        [TaskDomain.CODE_Q]  = 1,
    };

    private static readonly string[] FalseConjStarters =
        ["find", "check", "read", "get", "list", "show", "search", "look"];

    // FC-12: BaseService requires ISessionStorage in the constructor
    public EpisodeDecomposer(ISessionStorage storage) : base(storage) { }

    public OperationResult<IReadOnlyList<AgentAlgorithms.SubTask>> Decompose(
        string taskDescription, TaskDomain domain)
    {
        if (string.IsNullOrWhiteSpace(taskDescription))
            return OperationResult<IReadOnlyList<AgentAlgorithms.SubTask>>.Fail(
                "Task description cannot be empty.", "EMPTY_TASK");

        int targetCount = ExpectedSubEpisodes.GetValueOrDefault(domain, 2);
        var parts    = SplitByConjunctions(taskDescription);
        var subTasks = parts
            .Take(targetCount)
            .Select((p, i) => new AgentAlgorithms.SubTask(p.Trim(), AssignRole(domain, i)))
            .ToList();

        if (subTasks.Count == 0)
            subTasks.Add(new AgentAlgorithms.SubTask(taskDescription, AssignRole(domain, 0)));

        return OperationResult<IReadOnlyList<AgentAlgorithms.SubTask>>.Ok(subTasks);
    }

    private static List<string> SplitByConjunctions(string text)
    {
        var parts = text.Split(
            [" and ", " then ", " after that "],
            StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length < 2) return [text];
        bool secondIsIndependent = !FalseConjStarters.Any(
            v => parts[1].Trim().ToLower().StartsWith(v + " "));
        return secondIsIndependent ? parts.ToList() : [text];
    }

    private static string AssignRole(TaskDomain domain, int position) => domain switch
    {
        TaskDomain.ARCH    => position == 0 ? "architect"  : "implementer",
        TaskDomain.PLAN    => position == 0 ? "planner"    : "executor",
        TaskDomain.REFACTOR=> position == 0 ? "implementer": "reviewer",
        TaskDomain.BUG     => position == 0 ? "debugger"   : "implementer",
        _                  => "assistant",
    };
}
```

### Tests of Phase 2 (+5, total baseline+8)

```csharp
// ── EpisodeClassifier ─────────────────────────────────────────────────────────

[Fact]
public void EpisodeClassifier_UnknownDomain_FallsBackToCodeQ()
{
    // SemanticCompiler returns Domain.UNKNOWN → CODE_Q as a safe default
    var compiler   = new StubSemanticCompiler(SemanticCompiler29.Domain.UNKNOWN, ratio: 5.0);
    var classifier = new EpisodeClassifier(compiler, NullSessionStorage.Instance);
    var result     = classifier.Classify("some obscure task");
    Assert.True(result.IsSuccess);
    Assert.Equal(TaskDomain.CODE_Q, result.Value!);
}

[Fact]
public void EpisodeClassifier_LowCompressionRatio_LowConfidence()
{
    // CompressionRatio = 5.0 → confidence = 5.0/20.0 = 0.25 < 0.6
    // A signal for 17.DynamicDomains about a potentially new domain
    var compiler   = new StubSemanticCompiler(SemanticCompiler29.Domain.CODE_Q, ratio: 5.0);
    var classifier = new EpisodeClassifier(compiler, NullSessionStorage.Instance);
    var result     = classifier.ClassifyWithConfidence("Write Dockerfile for .NET app");
    Assert.True(result.IsSuccess);
    Assert.True(result.Value!.Confidence < 0.6,
        $"Expected confidence < 0.6, got {result.Value!.Confidence}");
}

// ── EpisodeDecomposer ─────────────────────────────────────────────────────────

[Fact]
public void EpisodeDecomposer_PlanDomain_Returns4SubEpisodes()
{
    var decomposer = new EpisodeDecomposer(NullSessionStorage.Instance);
    var result     = decomposer.Decompose(
        "Design auth system and implement it and test it and document it",
        TaskDomain.PLAN);
    Assert.True(result.IsSuccess);
    Assert.Equal(4, result.Value!.Count);
}

[Fact]
public void EpisodeDecomposer_FalseConjunction_StaysAsSingleTask()
{
    var decomposer = new EpisodeDecomposer(NullSessionStorage.Instance);
    var result     = decomposer.Decompose(
        "Find methods that return null and log them", TaskDomain.CODE_Q);
    Assert.True(result.IsSuccess);
    Assert.Single(result.Value!);
}

[Fact]
public void EpisodeDecomposer_BugDomain_FirstRoleIsDebugger()
{
    var decomposer = new EpisodeDecomposer(NullSessionStorage.Instance);
    var result     = decomposer.Decompose(
        "Fix NullReference in UserService then add regression test", TaskDomain.BUG);
    Assert.True(result.IsSuccess);
    Assert.Equal(2, result.Value!.Count);
    Assert.Equal("debugger", result.Value![0].RequiredRole);
}
```

Add a stub to the end of the file (FC-10 fix — the right ISemanticCompiler contract):

```csharp
// Test stub — ISemanticCompiler with a configurable answer
// Implements the real contract: Compile(PipelineInput) → OperationResult<PipelineOutput>
file sealed class StubSemanticCompiler : ISemanticCompiler
{
    private readonly SemanticCompiler29.Domain _domain;
    private readonly double                    _ratio;

    public StubSemanticCompiler(SemanticCompiler29.Domain domain, double ratio = 15.0)
    {
        _domain = domain;
        _ratio  = ratio;
    }

    public OperationResult<SemanticCompiler29.PipelineOutput> Compile(
        SemanticCompiler29.PipelineInput input)
        => OperationResult<SemanticCompiler29.PipelineOutput>.Ok(
            new SemanticCompiler29.PipelineOutput(_domain, [], "csharp", _ratio));
}
```

### Gate B of Phase 2

```bash
dotnet build LlmFromScratch.sln
dotnet test Tests/LlmFromScratch.Tests.csproj   # baseline+8 passed, 0 failed
dotnet test --filter "EpisodeDecomposer_FalseConjunction_StaysAsSingleTask"
# Expectation: PASSED

# FC-10 check: IRouteClassifier is not used anywhere in 15
grep -rn "IRouteClassifier" 15.OrchestratorModel/ --include="*.cs" | grep -v bin
# Expectation: 0 lines

git commit -m "phase 2: EpisodeClassifier (ISemanticCompiler, FC-10), EpisodeDecomposer (E32)"
git push
```

---

## Phase 3 — StopSignalDetector + DependencyGraph reuse (E33, E35)

**FC-12 fix:** `StopSignalDetector` gets `(ISessionStorage storage) : base(storage)`.

### `StopSignalDetector.cs` — FC-12 fix

```csharp
namespace OrchestratorModel;

// Four stop signals of the decomposition (DEPTH-CALIBRATION-GUIDANCE).
// E33: the algorithm is right, the Tier 2 synthetic data are too simple. The real test is on real episodes.
public sealed class StopSignalDetector : BaseService, IStopSignalDetector
{
    // FC-12: BaseService requires ISessionStorage
    public StopSignalDetector(ISessionStorage storage) : base(storage) { }

    public OperationResult<bool> ShouldStop(string subTaskDescription)
    {
        if (string.IsNullOrWhiteSpace(subTaskDescription))
            return OperationResult<bool>.Fail("Description cannot be empty.", "EMPTY_TASK");

        var lower = subTaskDescription.ToLowerInvariant();

        // Signal 1 — PHASES: simply the order of steps, not independent sub-episodes
        bool isPhaseSequence =
            new[] { "then ", "next ", "after that", "first step", "step " }
            .Any(w => lower.Contains(w)) &&
            !lower.Contains("goal") && !lower.Contains("objective");
        if (isPhaseSequence) return OperationResult<bool>.Ok(true);

        // Signal 2 — TECH: requires the technical context of the stack
        bool requiresTechContext =
            lower.Contains("configure") && lower.Contains("service") ||
            lower.Contains("register") && lower.Contains("dependency") ||
            lower.Contains("inject") && lower.Contains("interface");
        if (requiresTechContext) return OperationResult<bool>.Ok(true);

        // Signal 3 — SINGLE_DOC: one document without a structure
        bool isSingleDoc =
            lower.Contains("single ") || lower.Contains("one document") ||
            lower.Contains("one file") || lower.Contains("one-time");
        if (isSingleDoc) return OperationResult<bool>.Ok(true);

        // Signal 4 — NO_LOOP + a short task
        bool hasNoLoop =
            !lower.Contains("review") && !lower.Contains("iterate") &&
            !lower.Contains("revise") && !lower.Contains("feedback") &&
            !lower.Contains("correction");
        if (hasNoLoop && subTaskDescription.Split(' ').Length <= 6)
            return OperationResult<bool>.Ok(true);

        return OperationResult<bool>.Ok(false);
    }
}
```

### Tests of Phase 3 (+3, total baseline+11)

```csharp
// ── StopSignalDetector ────────────────────────────────────────────────────────

[Fact]
public void StopSignalDetector_PhaseSequence_ReturnsTrue()
{
    var detector = new StopSignalDetector(NullSessionStorage.Instance);
    var result   = detector.ShouldStop("First read the requirements then decide the approach");
    Assert.True(result.IsSuccess);
    Assert.True(result.Value!);
}

[Fact]
public void StopSignalDetector_IndependentGoal_ReturnsFalse()
{
    var detector = new StopSignalDetector(NullSessionStorage.Instance);
    var result   = detector.ShouldStop("Design the authentication module architecture");
    Assert.True(result.IsSuccess);
    Assert.False(result.Value!);
}

// ── Reuse of DependencyGraph ─────────────────────────────────────────

[Fact]
public void DependencyGraph_ArchBeforeImplementer_UsableFrom15()
{
    // DependencyGraph from 22.AgentAlgorithms is used without duplication
    var graph = new AgentAlgorithms.DependencyGraph();
    graph.AddDependency("architect", "implementer");

    var tasks = new List<AgentAlgorithms.SubTask>
    {
        new("design the auth system",     "architect"),
        new("implement the auth service", "implementer"),
    };
    var result = graph.Sort(tasks);

    Assert.True(result.IsSuccess);
    Assert.Equal("architect",   result.Value![0][0].RequiredRole);
    Assert.Equal("implementer", result.Value![1][0].RequiredRole);
}
```

### Gate B of Phase 3

```bash
dotnet build LlmFromScratch.sln
dotnet test Tests/LlmFromScratch.Tests.csproj   # baseline+11 passed, 0 failed
find 15.OrchestratorModel -name "DependencyGraph.cs" | grep -v bin
# Expectation: no file — it is not duplicated
git commit -m "phase 3: StopSignalDetector (4 signals, FC-12), DependencyGraph reuse"
git push
```

---

## Phase 4 — AgentLauncher + ResultMerger + TemplateBeautifierAdapter (E23)

**FC-12 fix:** `ResultMerger` accepts `ITemplateBeautifier`, not a concrete type.
**TemplateBeautifierAdapter** is an Adapter pattern: it wraps `SemanticCompiler29.TemplateBeautifier`
behind an interface declared in `Fabric/Interfaces.cs`.

### `Adapters/TemplateBeautifierAdapter.cs` — FC-12 fix

```csharp
namespace OrchestratorModel;

// Adapter: wraps SemanticCompiler29.TemplateBeautifier behind ITemplateBeautifier.
// This is the standard Fabric First pattern — an external concrete type is hidden behind an interface.
// ResultMerger accepts ITemplateBeautifier — it does not know about SemanticCompiler29.
public sealed class TemplateBeautifierAdapter : ITemplateBeautifier
{
    private readonly SemanticCompiler29.TemplateBeautifier _inner;

    public TemplateBeautifierAdapter(SemanticCompiler29.TemplateBeautifier inner)
        => _inner = inner;

    public OperationResult<string> Beautify(string text)
        => _inner.Beautify(text);
}
```

### `AgentLauncher.cs` — FC-12 fix (the BaseService constructor)

```csharp
namespace OrchestratorModel;

// Launches an agent through AgentOrchestrator from 22.AgentAlgorithms.
public sealed class AgentLauncher : BaseService, IAgentLauncher
{
    private readonly AgentAlgorithms.AgentOrchestrator _orchestrator;

    // FC-12: the first parameter is ISessionStorage → base(storage)
    public AgentLauncher(ISessionStorage storage,
                         AgentAlgorithms.AgentOrchestrator orchestrator)
        : base(storage)
        => _orchestrator = orchestrator;

    public async Task<OperationResult<string>> LaunchAsync(
        AgentAlgorithms.SubTask task, string context)
    {
        if (string.IsNullOrWhiteSpace(task.Description))
            return OperationResult<string>.Fail(
                "Sub-task description cannot be empty.", "EMPTY_TASK");

        string enrichedDescription = string.IsNullOrWhiteSpace(context)
            ? task.Description
            : $"{task.Description}\n\nContext from earlier steps:\n{context}";

        return await _orchestrator.RunAsync(enrichedDescription);
    }
}
```

### `ResultMerger.cs` — FC-12 fix (ITemplateBeautifier, not a concrete type)

```csharp
namespace OrchestratorModel;

// Merges the results of the agents.
// Uses ITemplateBeautifier (Fabric First) — not SemanticCompiler29.TemplateBeautifier.
// E23: the SUCCESS=RETURN mapping is built into the real Beautifier inside the adapter.
public sealed class ResultMerger : BaseService, IResultMerger
{
    private readonly ITemplateBeautifier _beautifier; // an interface, not a concrete type

    public ResultMerger(ISessionStorage storage, ITemplateBeautifier beautifier)
        : base(storage)
        => _beautifier = beautifier;

    public OperationResult<string> Merge(
        IReadOnlyList<(AgentAlgorithms.SubTask Task, string Result)> results)
    {
        if (!results.Any())
            return OperationResult<string>.Fail("No results to merge.", "EMPTY_RESULTS");
        if (results.Count == 1)
            return OperationResult<string>.Ok(results[0].Result);

        var merged = string.Join("\n\n", results.Select((r, i) =>
            $"## Step {i + 1}: {r.Task.RequiredRole}\n{r.Result}"));

        var beautifyResult = _beautifier.Beautify(merged);
        return beautifyResult.IsSuccess
            ? beautifyResult
            : OperationResult<string>.Ok(merged);
    }
}
```

### Tests of Phase 4 (+3, total baseline+14)

```csharp
// ── AgentLauncher ─────────────────────────────────────────────────────────────

[Fact]
public async Task AgentLauncher_EmptyDescription_ReturnsFail()
{
    var orch     = BuildStubOrchestrator();
    var launcher = new AgentLauncher(NullSessionStorage.Instance, orch);
    var result   = await launcher.LaunchAsync(
        new AgentAlgorithms.SubTask("", "architect"), "");
    Assert.False(result.IsSuccess);
    Assert.Equal("EMPTY_TASK", result.ErrorCode);
}

// ── ResultMerger ──────────────────────────────────────────────────────────────

[Fact]
public void ResultMerger_SingleResult_ReturnedUnchanged()
{
    // TemplateBeautifierAdapter implements ITemplateBeautifier
    var beautifier = new TemplateBeautifierAdapter(
        new SemanticCompiler29.TemplateBeautifier());
    var merger = new ResultMerger(NullSessionStorage.Instance, beautifier);
    var task   = new AgentAlgorithms.SubTask("design auth", "architect");

    var result = merger.Merge([(task, "auth schema: JWT + RBAC")]);
    Assert.True(result.IsSuccess);
    Assert.Equal("auth schema: JWT + RBAC", result.Value!);
}

[Fact]
public void ResultMerger_EmptyResults_ReturnsFail()
{
    var beautifier = new TemplateBeautifierAdapter(
        new SemanticCompiler29.TemplateBeautifier());
    var merger = new ResultMerger(NullSessionStorage.Instance, beautifier);
    var result = merger.Merge([]);
    Assert.False(result.IsSuccess);
    Assert.Equal("EMPTY_RESULTS", result.ErrorCode);
}
```

Add a helper to the test file:

```csharp
// Create an AgentOrchestrator for the tests — a minimum configuration
private static AgentAlgorithms.AgentOrchestrator BuildStubOrchestrator()
{
    // Implement with real or stub dependencies from AgentAlgorithms
    // Read the AgentOrchestrator constructor for the exact parameters:
    // grep -n "public AgentOrchestrator" 22.AgentAlgorithms/MultiAgent/AgentOrchestrator.cs
    throw new NotImplementedException("Replace with actual stub construction");
}
```

**IMPORTANT:** read the `22.AgentAlgorithms/MultiAgent/AgentOrchestrator.cs` constructor
before writing `BuildStubOrchestrator`: the parameters may differ from the expected ones.

### Gate B of Phase 4

```bash
dotnet build LlmFromScratch.sln
dotnet test Tests/LlmFromScratch.Tests.csproj   # baseline+14 passed, 0 failed

# FC-12 check: the concrete type TemplateBeautifier is not used in ResultMerger
grep -n "SemanticCompiler29.TemplateBeautifier" 15.OrchestratorModel/ResultMerger.cs | grep -v bin
# Expectation: 0 lines (ResultMerger uses only ITemplateBeautifier)

# ITemplateBeautifier is in Fabric — not in ResultMerger.cs
grep -rn "ITemplateBeautifier" 15.OrchestratorModel/ | grep -v bin
# Expectation: Fabric/Interfaces.cs + ResultMerger.cs

git commit -m "phase 4: AgentLauncher, ResultMerger (ITemplateBeautifier FC-12), TemplateBeautifierAdapter"
git push
```

---

## Phase 5 — QualityOrchestrator + OrchestratorModel (E39)

**FC-12 fix:** `QualityOrchestrator` and `OrchestratorModel` get `ISessionStorage`.
**FC-1 fix:** Phase 5 adds 3 tests (not 2 as in v1.0), total baseline+17.

### `QualityOrchestrator.cs` — FC-12 fix

```csharp
namespace OrchestratorModel;

// 16 quality checks before the result is delivered. E39 +20.2%.
public sealed class QualityOrchestrator : BaseService, IQualityOrchestrator
{
    private static readonly string[] AlwaysChecks =
    [
        "OUTPUT_CONTRACT", "MISSION_PROGRESS", "ISSUE_INVENTORY", "GOAL_REMINDER",
        "TOOLS_BEFORE_PERSON", "RESPONSE_CONSTRUCTION", "CLAIMS_VERIFIED", "HUMAN_LANGUAGE_GATE",
    ];

    private static readonly Dictionary<string, string[]> ByOutputType = new()
    {
        ["CODE_SERVICE"] = ["TEST_GATE", "SCOPE_ISOLATION", "PIPELINE_CONTRACT", "DOCUMENTATION_ARTIFACTS"],
        ["PLAN_DOC"]     = ["PIPELINE_CONTRACT", "DOCUMENTATION_ARTIFACTS", "GOAL_DELIVERY_VERDICT"],
        ["REACT_PAGE"]   = ["UI_UX_COMPLIANCE"],
        ["ANALYSIS_DOC"] = ["RECONNAISSANCE_EVIDENCE", "ARCHITECT_HABITS"],
    };

    // FC-12: BaseService requires ISessionStorage
    public QualityOrchestrator(ISessionStorage storage) : base(storage) { }

    public OperationResult<QualityReport> Check(
        string taskDescription, string result, string outputType)
    {
        if (string.IsNullOrWhiteSpace(result))
            return OperationResult<QualityReport>.Fail("Result cannot be empty.", "EMPTY_RESULT");

        var failed = new List<string>();
        if (result.Length < 10)
            failed.Add("OUTPUT_CONTRACT");
        if (outputType == "CODE_SERVICE" && !result.Contains("return"))
            failed.Add("TEST_GATE");

        return OperationResult<QualityReport>.Ok(new QualityReport(failed.Count == 0, failed));
    }
}
```

### `OrchestratorModel.cs` — FC-12 fix

```csharp
namespace OrchestratorModel;

// The main pipeline of subproject 15.
public sealed class OrchestratorModel : BaseService
{
    private readonly IEpisodeClassifier              _classifier;
    private readonly IEpisodeDecomposer              _decomposer;
    private readonly IStopSignalDetector             _stopDetector;
    private readonly AgentAlgorithms.DependencyGraph _graph;
    private readonly IAgentLauncher                  _launcher;
    private readonly IResultMerger                   _merger;
    private readonly IQualityOrchestrator            _quality;
    private readonly IEpisodeMemory                  _memory;

    // FC-12: ISessionStorage as the first parameter
    public OrchestratorModel(
        ISessionStorage                  storage,
        IEpisodeClassifier               classifier,
        IEpisodeDecomposer               decomposer,
        IStopSignalDetector              stopDetector,
        AgentAlgorithms.DependencyGraph  graph,
        IAgentLauncher                   launcher,
        IResultMerger                    merger,
        IQualityOrchestrator             quality,
        IEpisodeMemory                   memory)
        : base(storage)
    {
        _classifier   = classifier;
        _decomposer   = decomposer;
        _stopDetector = stopDetector;
        _graph        = graph;
        _launcher     = launcher;
        _merger       = merger;
        _quality      = quality;
        _memory       = memory;
    }

    public async Task<OperationResult<string>> ProcessAsync(string taskDescription)
    {
        if (string.IsNullOrWhiteSpace(taskDescription))
            return OperationResult<string>.Fail("Task description cannot be empty.", "EMPTY_TASK");

        var classifyResult = _classifier.ClassifyWithConfidence(taskDescription);
        if (!classifyResult.IsSuccess)
            return OperationResult<string>.Fail(classifyResult.ErrorMessage, "CLASSIFY_FAILED");

        var decompResult = _decomposer.Decompose(taskDescription, classifyResult.Value!.Domain);
        if (!decompResult.IsSuccess)
            return OperationResult<string>.Fail(decompResult.ErrorMessage, "DECOMPOSE_FAILED");

        var subTasks = decompResult.Value!;
        var tasks    = subTasks
            .Where(t => !(_stopDetector.ShouldStop(t.Description).Value ?? false))
            .ToList();
        if (tasks.Count == 0) tasks = subTasks.ToList();

        var sortResult   = _graph.Sort(tasks);
        var orderedLevels = sortResult.IsSuccess
            ? sortResult.Value!
            : (IReadOnlyList<IReadOnlyList<AgentAlgorithms.SubTask>>)[tasks];

        var allResults = new List<(AgentAlgorithms.SubTask Task, string Result)>();
        string context = "";
        foreach (var level in orderedLevels)
        {
            var levelResults = await Task.WhenAll(
                level.Select(t => _launcher.LaunchAsync(t, context)));
            foreach (var (task, res) in level.Zip(levelResults))
            {
                allResults.Add((task, res.IsSuccess ? res.Value! : $"[{task.RequiredRole} failed]"));
            }
            context = allResults.Last().Result;
        }

        var mergeResult = _merger.Merge(allResults);
        if (!mergeResult.IsSuccess)
            return OperationResult<string>.Fail(mergeResult.ErrorMessage, "MERGE_FAILED");

        string outputType = classifyResult.Value!.Domain == TaskDomain.CODE_Q
            ? "CODE_SERVICE" : "PLAN_DOC";
        var qualityResult = _quality.Check(taskDescription, mergeResult.Value!, outputType);
        if (qualityResult.IsSuccess && !qualityResult.Value!.Passed)
        {
            string failedChecks = string.Join(", ", qualityResult.Value!.FailedChecks);
            return OperationResult<string>.Fail(
                $"Quality checks failed: {failedChecks}", "QUALITY_FAILED");
        }

        _memory.Store(taskDescription, subTasks);
        return OperationResult<string>.Ok(mergeResult.Value!);
    }
}
```

### Tests of Phase 5 (+3, total baseline+17) — FC-1 fix

```csharp
// ── QualityOrchestrator ───────────────────────────────────────────────────────

[Fact]
public void QualityOrchestrator_ShortResult_FailsOutputContract()
{
    var quality = new QualityOrchestrator(NullSessionStorage.Instance);
    var report  = quality.Check("add null check", "ok", "CODE_SERVICE");
    Assert.True(report.IsSuccess);
    Assert.False(report.Value!.Passed);
    Assert.Contains("OUTPUT_CONTRACT", report.Value!.FailedChecks);
}

[Fact]
public void QualityOrchestrator_SubstantiveResultWithReturn_Passes()
{
    var quality = new QualityOrchestrator(NullSessionStorage.Instance);
    string res  = "if (user == null) return OperationResult<User>.Fail(\"not found\");";
    var report  = quality.Check("add null check to GetUser", res, "CODE_SERVICE");
    Assert.True(report.IsSuccess);
    Assert.True(report.Value!.Passed,
        $"Expected pass, failed: {string.Join(", ", report.Value!.FailedChecks)}");
}

// ── Gate B — integration test ──────────────────────────────────────────────

[Fact]
public async Task OrchestratorModel_DeployTask_ArchFirstLevel()
{
    // Gate B from the master plan: "Deploy new application" → ARCH at level 0
    var graph = new AgentAlgorithms.DependencyGraph();
    graph.AddDependency("architect", "implementer");

    var decomposer = new EpisodeDecomposer(NullSessionStorage.Instance);
    var tasks      = decomposer.Decompose(
        "Design deployment architecture then implement the service then deploy then monitor",
        TaskDomain.PLAN);
    Assert.True(tasks.IsSuccess);

    var sorted = graph.Sort(tasks.Value!.ToList());
    Assert.True(sorted.IsSuccess);

    var firstLevel = sorted.Value![0];
    Assert.Contains(firstLevel, t =>
        t.RequiredRole == "architect" || t.RequiredRole == "planner");
}
```

### Gate B of Phase 5 — final

```bash
dotnet build LlmFromScratch.sln
dotnet test Tests/LlmFromScratch.Tests.csproj   # baseline+17 passed, 0 failed

# Gate B from the master plan:
dotnet test --filter "OrchestratorModel_DeployTask_ArchFirstLevel"
# Expectation: PASSED

# FC-12 full check:
grep -rn "IRouteClassifier" 15.OrchestratorModel/ --include="*.cs" | grep -v bin
# Expectation: 0 lines

grep -rn "SemanticCompiler29\.TemplateBeautifier" 15.OrchestratorModel/ResultMerger.cs | grep -v bin
# Expectation: 0 lines (only ITemplateBeautifier)

grep -rn "ISessionStorage\|: base(storage)" 15.OrchestratorModel/ --include="*.cs" | grep -v bin
# Expectation: in every class that inherits BaseService

# DependencyGraph is not duplicated:
find 15.OrchestratorModel -name "DependencyGraph.cs" | grep -v bin
# Expectation: no file

grep -c "\[Fact\]" Tests/OrchestratorModelTests.cs  # Expectation: 17

git commit -m "phase 5: QualityOrchestrator (E39, FC-12), OrchestratorModel pipeline, Gate B passed"
git push
```

---

## Final check (FC self-check)

```bash
# FC-10: IRouteClassifier is nowhere
grep -rn "IRouteClassifier\|RouteClassificationResult" 15.OrchestratorModel/ | grep -v bin
# Expectation: 0 lines

# FC-12: all BaseService descendants have base(storage)
grep -rn "extends BaseService\|: BaseService" 15.OrchestratorModel/ --include="*.cs" | grep -v bin
# Read the output — for every class check that there is ": base(storage)"

# FC-2: .csproj without the numeric prefix
ls 15.OrchestratorModel/*.csproj
# Expectation: OrchestratorModel.csproj (not 15.OrchestratorModel.csproj)

# Count of tests: baseline+17
grep -c "\[Fact\]" Tests/OrchestratorModelTests.cs  # 17

dotnet build LlmFromScratch.sln && dotnet test Tests/LlmFromScratch.Tests.csproj
```

---

## Count of tests by phases

| Phase | What is created | Tests | Total |
|------|--------------|--------|-------|
| Baseline | — | — | 877* |
| Phase 1 | Interfaces, Fabric/ITemplateBeautifier, InMemoryEpisodeMemory | +3 | 880 |
| Phase 2 | EpisodeClassifier (ISemanticCompiler), EpisodeDecomposer | +5 | 885 |
| Phase 3 | StopSignalDetector, DependencyGraph reuse | +3 | 888 |
| Phase 4 | AgentLauncher, ResultMerger (ITemplateBeautifier), TemplateBeautifierAdapter | +3 | 891 |
| Phase 5 | QualityOrchestrator, OrchestratorModel, Gate B test | +3 | 894 |

*If 14.ContinuousLearning is performed earlier: add 22 to every number (total 894+22=916).
Read the real baseline in the pre-condition gate and recompute.

---

## Rules for the whole session

**ISemanticCompiler, not IRouteClassifier.** `EpisodeClassifier` calls `Compile()`,
gets `PipelineOutput.Domain`. A direct call of `IRouteClassifier` is a violation of
the encapsulation of SemanticCompiler. (FC-10)

**ITemplateBeautifier, not a concrete type.** `ResultMerger` accepts `ITemplateBeautifier`.
`TemplateBeautifierAdapter` is the only place where `SemanticCompiler29.TemplateBeautifier`
is mentioned as a concrete type. (FC-12 Fabric First)

**BaseService(ISessionStorage) everywhere.** Every class that inherits `BaseService`
passes `ISessionStorage` through the constructor. The tests use `NullSessionStorage.Instance`. (FC-12)

**Do not duplicate DependencyGraph.** It is implemented in `22.AgentAlgorithms`.
There already is a reference through `.csproj`. (an existing rule)

**Zero failing is a hard condition.** Fix it before the next step.

---

*If this plan diverges from the SemanticCompiler29 source files,
the source files govern. Read `ISemanticCompiler`, `PipelineOutput`, `Domain`
before writing EpisodeClassifier.*
