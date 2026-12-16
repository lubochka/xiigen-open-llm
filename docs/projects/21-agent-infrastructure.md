# 21.AgentInfrastructure — implementation documentation

## 0. A short map for Luba

`21.AgentInfrastructure` is the common frame of an agent: it stores messages and tasks, assembles the context, reads the configuration, indexes code, applies edits through safe contracts, checks permissions for tools and holds the logical infrastructure `ILogicalOrchestrator` / `ILogicalFlow` / `ILogicalUnit`. What passes through it is not "ready answers of a model" but technical DTOs: `AgentState`, `ConversationMessage`, `ToolDefinition`, `LogicalOrchestratorRequest`, `LogicalFlowRequest`, topology commands and registry descriptors. The project has a lot of really working deterministic infrastructure: the SQLite session store, context ranking, Roslyn indexing, the permission gate, topology registries, logical flow/unit registries, the universal nine-node bootstrap flow. There are trainable-adjacent places: `KnnLogicalUnit`, `ExpressionCompletionUnit`, `CompiledDomainClassifierUnit`, `LogicalCapabilityTrainingContracts`, `AdaptiveLogicalOrchestrator.RunWithCapabilityGenerationAsync`; but project D21 itself is not a finished `ILearningMachine` asset with checkpoint/export/import/fresh-load/continue evidence. `InternalLlmGateway` and tool permission checks are routing/permission infrastructure and not a permission to use an external AI without Luba's direct decision.

### Shared transport for published remote units

`21.AgentInfrastructure` also holds the common transport layer used by `25.ModelServer` and downstream clients without a direct reference to the server executable. This does not move the right to publish weights into project 21: the authority to publish checkpoints stays in `25.ModelServer`, while only the DTOs, the locator contract and the in-memory/proxy bootstrap for reading a published passport lie here.

| Transport file | Why it is needed | Boundary of honesty |
|---|---|---|
| `21.AgentInfrastructure/ModelServer/Contracts/IRemoteUnitLocator.cs` | The common contract `LocateAsync` / `RegisterAsync` for finding a published `RemoteUnitManifest`. | This is a lookup contract, not a permission to publish a checkpoint. |
| `21.AgentInfrastructure/ModelServer/Remote/RemoteUnitManifest.cs` | The passport of a remote unit: the endpoint, provenance, model config, LoRA config and tokenizer path. | This is a transport record; the quality of the model and fresh-load are proven separately. |
| `21.AgentInfrastructure/ModelServer/Remote/InMemoryRemoteUnitLocator.cs` | An in-process registry for tests and bootstrap scenarios. | The data live only in the memory of the process; this is not production discovery. |
| `21.AgentInfrastructure/ModelServer/Remote/RemoteLogicalUnitProxy.cs` | An adapter `ILogicalUnit<string,string>` that reads the manifest through the locator and returns evidence. | The proxy does not perform remote inference: it does not call the model and does not change the weights. |

The namespace of these types stays `ModelServer.*` for the compatibility of existing code, but the live physical path begins with `21.AgentInfrastructure/ModelServer/...`.

## 1. A simple UML for draw.io

```plantuml
@startuml
title D21-A - 21.AgentInfrastructure

class "AgentLoop" as AgentLoop
class "AgentState" as AgentState
class "InternalLlmGateway" as Gateway
class "ToolRegistry" as ToolRegistry
class "PermissionGate" as PermissionGate
class "SessionStateStore" as SessionStore
class "ContextAssembler" as ContextAssembler
class "CodebaseIndexer" as Indexer
class "FileChangeApplier" as Patcher
class "AdaptiveLogicalOrchestrator" as Orchestrator
class "InMemoryLogicalFlowRegistry" as FlowRegistry
class "InMemoryLogicalUnitRegistry" as UnitRegistry
class "LogicalTopologyRegistry" as Topology
class "TopologyMutationFlow" as MutationFlow
class "UniversalNineNodeDevelopmentFlow" as NineFlow
class "KnnLogicalUnit" as KnnUnit
class "LearningEventScheduler" as Scheduler

AgentLoop --> AgentState : ConversationMessage[] + todo state
AgentLoop --> Gateway : message history -> LlmResponse
AgentLoop --> ToolRegistry : tool call -> OperationResult<string>
ToolRegistry --> PermissionGate : tool + arguments -> decision
AgentLoop --> SessionStore : AgentState save/load
ContextAssembler --> Indexer : ranked code chunks / symbol graph source
Patcher --> "ICodeReader/ICodeWriter" : file text -> patched text
Orchestrator --> FlowRegistry : scenario/subphase -> ILogicalFlow
Orchestrator --> UnitRegistry : logical unit lookup
Orchestrator --> Topology : domain/phase/subphase/transition graph
MutationFlow --> Topology : Add*Command -> registry entry
NineFlow --> "ILogicalUnit chain" : UniversalNodeState -> LogicalFlowResult
KnnUnit ..> "training examples" : deterministic KNN lookup
Scheduler --> "idle trainer boundary" : queued LearningEvent[]

note right of AgentLoop
Status: an implemented bounded loop.
Does not prove the quality of the LLM and does not replace the approval protocol.
end note

note right of Orchestrator
Status: logical orchestration infrastructure.
Can call the trainer but is not an ILearningMachine itself.
end note

note right of KnnUnit
Status: trainable-adjacent KNN helper.
There is no full model asset lifecycle.
end note
@enduml
```

| Node | What it does | Status | Where it lives |
|---|---|---|---|
| `AgentLoop` | Leads the iterations: the history of messages -> LLM -> tool call or `TASK_COMPLETE`. | Implemented loop | `21.AgentInfrastructure/Loop/AgentLoop.cs` |
| `ToolRegistry` / `PermissionGate` | Registers tools and checks read/write/unknown behavior. | Implemented deterministic permission infrastructure | `21.AgentInfrastructure/Tools/*.cs` |
| `SessionStateStore` | Saves/loads `AgentState` in SQLite. | Implemented persistence layer | `21.AgentInfrastructure/State/SessionStateStore.cs` |
| `CodebaseIndexer` / `StackDetector` | Reads `.cs`, builds the symbol graph, computes PageRank, determines stack markers. | Implemented code infrastructure | `21.AgentInfrastructure/Indexing/*.cs` |
| `AdaptiveLogicalOrchestrator` | Compiles the prompt, classifies the domain, chooses flow/units and can address the trainer. | Partial trainable-adjacent orchestration | `21.AgentInfrastructure/Logical/AdaptiveLogicalOrchestrator.cs` |
| `TopologyMutationFlow` | Accepts topology commands and calls mutation units. | Implemented deterministic registry mutation flow | `21.AgentInfrastructure/Logical/TopologyMutationFlow.cs` |
| `UniversalNineNodeDevelopmentFlow` | Launches nine bootstrap nodes A -> B + X. | Bootstrap flow | `21.AgentInfrastructure/Logical/UniversalNineNodeDevelopmentFlow.cs` |
| `KnnLogicalUnit` | Chooses the nearest training example by features. | KNN infrastructure, not a semantic authority | `21.AgentInfrastructure/Logical/KnnLogicalUnit.cs` |

### Simulations of the important links

| Link | Example input | What happens | Expected result | What must not be considered proven |
|---|---|---|---|---|
| `AgentLoop -> Gateway` | `AgentState.MessageHistory=[user:"fix tests"]` | The loop sends the history and the tools into `ILlmClient`. | `LlmResponse` with text or a tool call. | Not a proof of an external AI approval or of the quality of the answer. |
| `ToolRegistry -> PermissionGate` | tool=`write_file`, path outside the project root | The gate normalizes the path and denies outside the root. | `PERMISSION_DENIED`. | A permission check is not equal to Luba's permission for a dangerous action. |
| `AgentLoop -> SessionStateStore` | session id + messages/todos | The store upserts the session and rewrites messages/todos. | A loadable `AgentState`. | Persistence does not prove a trained memory. |
| `ContextAssembler -> TokenCounter` | chunks scores 0.9/0.3, token budget 1000 | Sorts by relevance, adds while the budget allows. | A list of the most relevant chunks. | Not a semantic retrieval authority. |
| `CodebaseIndexer -> StackDetector` | source with `namespace`/`using` | The detector counts markers before symbol extraction. | `StackLanguage.CSharp`, graph nodes. | A stack marker does not prove build/runtime correctness. |
| `Patcher -> ICodeReader/ICodeWriter` | one exact search text | Reads the file, checks 0/1/>1 occurrences, writes the replacement. | Success only for an unambiguous patch. | Does not permit an edit without work-order authority. |
| `Orchestrator -> FlowRegistry` | scenario id `development.lifecycle` | Resolve flow binding and execute. | `LogicalOrchestratorResult`. | Not Level 5 model training. |
| `MutationFlow -> Topology` | `AddPhaseCommand(reason, phase)` | The flow dispatches the command into a unit, registry adds/updates entry. | `LogicalFlowResult` with an evidence id. | A registry mutation is not trained topology reasoning. |
| `NineFlow -> ILogicalUnit chain` | prompt `"design auth then implement"` | Nine deterministic node transforms go in order. | Final human result + metrics/evidence. | The bootstrap chain is not trained orchestration. |
| `Scheduler -> idle trainer boundary` | pending=20, idle=false | Event queued, drain blocked while not idle. | `LearningDrainResult(false, ...)`. | A queued event is not training run evidence. |

## 2. Algorithms without code in plain language

### Algorithm A: the agent loop `AgentLoop.RunAsync`

- Class: `AgentLoop`.
- Method: `RunAsync(AgentState initialState, CancellationToken cancellationToken = default)`.
- Input: `AgentState` with `MessageHistory`, `TodoList`, `IterationCount`.
- Output: `OperationResult<AgentLoopResult>` with the completion flag, the final text and the updated state.
- Steps: take the tools from the registry; while the iteration count is less than the limit, check cancellation; when the token threshold overflows, compact the history; send the history to the LLM client; if the answer begins with `TASK_COMPLETE:`, return the completion; if there is a tool call, execute the tool through the registry and add the result to the history; otherwise add the text answer and go on.
- Branches: cancellation -> `CANCELLED`; LLM failure -> fail; tool failure -> tool result message; max iterations -> non-complete result.
- Does not do: it does not prove the quality of the LLM, is not an approval engine, does not train a model.

`21.AgentInfrastructure/Loop/AgentLoop.cs:45-83`

```csharp
public async Task<OperationResult<AgentLoopResult>> RunAsync(
    AgentState         initialState,
    CancellationToken  cancellationToken = default)
{
    var state      = initialState;
    var toolDefs   = _tools.AllToolDefinitions();

    while (state.IterationCount < _maxIterations)
    {
        if (cancellationToken.IsCancellationRequested)
            return OperationResult<AgentLoopResult>.Fail("Cancelled", "CANCELLED");

        // Compact history if it is growing too large.
        if (TokenCounter.EstimateHistory(state.MessageHistory) > _compactionThreshold)
        {
            state = _summaryGenerator is not null
                ? await CompactWithSummaryAsync(state)
                : CompactHistory(state);
        }

        var llmResult = await _llm.SendAsync(state.MessageHistory, toolDefs, cancellationToken);
```

Why it matters: the quote shows the real loop and the compaction branch. It does not prove that the LLM is permitted for use without an external policy or Luba's direct command.

### Algorithm B: the tool permission path `ToolRegistry.ExecuteAsync` + `PermissionGate.Check`

- Classes: `ToolRegistry`, `PermissionGate`.
- Methods: `ExecuteAsync(string toolName, Dictionary<string, object> arguments)`, `Check(string toolName, Dictionary<string, object> toolArguments)`.
- Input: a tool name and arguments, often with `path`.
- Output: `OperationResult<string>` or `OperationResult<PermissionDecision>`.
- Steps: the registry looks for the handler; the gate checks that the path is inside the project root; read-only tools are permitted; write tools return `RequiresApproval`; unknown is denied; the registry blocks denied ones and calls the handler only in the allowed/approval state.
- Does not do: `RequiresApproval` in a library path is not Luba's consent; the UI/parent protocol must receive a real permission if one is required.

`21.AgentInfrastructure/Tools/PermissionGate.cs:30-52`

```csharp
public OperationResult<PermissionDecision> Check(
    string toolName,
    Dictionary<string, object> toolArguments)
{
    if (string.IsNullOrWhiteSpace(toolName))
        return OperationResult<PermissionDecision>.Fail("Tool name cannot be empty.", "INVALID_TOOL");

    // For file-targeting tools, verify the target path is inside the project root.
    if (toolArguments.TryGetValue("path", out var pathObj) && pathObj is string filePath)
    {
        string fullPath = Path.GetFullPath(filePath);
        if (!fullPath.StartsWith(_projectRootPath, StringComparison.OrdinalIgnoreCase))
            return OperationResult<PermissionDecision>.Ok(PermissionDecision.Denied);
    }
```

`21.AgentInfrastructure/Tools/ToolRegistry.cs:30-45`

```csharp
public async Task<OperationResult<string>> ExecuteAsync(
    string toolName,
    Dictionary<string, object> arguments)
{
    if (!_tools.TryGetValue(toolName, out var entry))
        return OperationResult<string>.Fail($"Tool '{toolName}' is not registered.", "UNKNOWN_TOOL");

    var permission = _gate.Check(toolName, arguments);
    if (!permission.IsSuccess)
        return OperationResult<string>.Fail(permission.ErrorMessage, permission.ErrorCode);

    if (permission.Value == PermissionDecision.Denied)
        return OperationResult<string>.Fail($"Tool '{toolName}' is denied.", "PERMISSION_DENIED");

    // RequiresApproval is granted automatically in the library (the UI layer handles the dialog).
    return await entry.Handler(arguments);
```

Why it matters: the line about the automatic grant is a risk boundary. The document fixes: this is a library contract and not a product-owner approval.

### Algorithm C: the state and session persistence

- Classes: `AgentState`, `SessionStateStore`.
- Methods: `AgentState.WithMessage`, `WithTodoCompleted`, `SaveAsync`, `LoadAsync`, `ListSessionsAsync`.
- Input: session id, an immutable state with messages/todos.
- Output: a saved or loaded `AgentState`.
- Steps: the state methods return a copy through the record `with`; the store opens SQLite, upserts the session, clears the old messages/todos, writes new ones; load reads the session row, the messages and the todos by order.
- Does not do: it is not a long-term learning memory and does not prove a model improvement.

`21.AgentInfrastructure/Loop/AgentState.cs:11-35`

```csharp
public sealed record AgentState
{
    public string SessionId       { get; init; } = Guid.NewGuid().ToString();
    public string CurrentTask     { get; init; } = string.Empty;
    public int    IterationCount  { get; init; }

    public IReadOnlyList<ConversationMessage> MessageHistory { get; init; }
        = [];

    public IReadOnlyList<TodoItem> TodoList { get; init; }
        = [];
```

`21.AgentInfrastructure/State/SessionStateStore.cs:53-82`

```csharp
public async Task<OperationResult<bool>> SaveAsync(string sessionId, AgentState state)
{
    await using var conn = new SqliteConnection(_connectionString);
    conn.Open();
    await using var tx = conn.BeginTransaction();

    try
    {
        // Upsert the session row.
        await using (var cmd = conn.CreateCommand())
        {
            cmd.Transaction = tx;
            cmd.CommandText = """
                INSERT INTO sessions (id, task, created_at)
                VALUES (@id, @task, @ts)
                ON CONFLICT(id) DO UPDATE SET task = @task;
```

### Algorithm D: the configuration, the context and the token budget

- Classes: `ConfigurationLoader`, `ContextAssembler`, `TokenCounter`.
- Methods: `LoadAsync(string projectRootPath)`, `Assemble(IReadOnlyList<ContextChunk> chunks)`, `Estimate(string text)`.
- Input: the project root, ranked chunks, text/history.
- Output: a merged config dictionary, selected chunks, an estimated token count.
- Steps: the loader merges the global config, the project config and env overrides; the assembler sorts the chunks by relevance and adds them up to the token budget; the token counter estimates tokens through words / 0.75.
- Does not do: it is not semantic compression or trained retrieval.

`21.AgentInfrastructure/Config/ConfigurationLoader.cs:15-31`

```csharp
public async Task<OperationResult<Dictionary<string, object>>> LoadAsync(string projectRootPath)
{
    var merged = new Dictionary<string, object>(StringComparer.Ordinal);

    // Layer 1 — global user configuration (lowest priority).
    var globalPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
        ".config", "agent", "agent.json");
```

`21.AgentInfrastructure/Context/ContextAssembler.cs:23-43`

```csharp
public OperationResult<IReadOnlyList<ContextChunk>> Assemble(IReadOnlyList<ContextChunk> chunks)
{
    if (chunks.Count == 0)
        return OperationResult<IReadOnlyList<ContextChunk>>.Ok([]);

    // Sort by relevance score descending so the most relevant chunk comes first.
    var ranked = chunks.OrderByDescending(c => c.RelevanceScore).ToList();
```

`21.AgentInfrastructure/Context/TokenCounter.cs:8-16`

```csharp
public static int Estimate(string text)
{
    if (string.IsNullOrWhiteSpace(text)) return 0;
    int wordCount = text.Split((char[])[], StringSplitOptions.RemoveEmptyEntries).Length;
    return (int)Math.Ceiling(wordCount / 0.75);
}
```

### Algorithm E: code indexing and patching

- Classes: `CodebaseIndexer`, `StackDetector`, `FrequencyFileSelector`, `FileChangeApplier`.
- Methods: `IndexDirectoryAsync`, `Detect`, `SelectCoreFiles`, `ApplyPatchAsync`, `ApplyManyPatchesAsync`.
- Input: a directory path, source text, all files, search/replacement pairs.
- Output: `SymbolGraph`, `StackInfo`, selected files, a patch result.
- Steps: the indexer lists `*.cs`, reads each file, detects stack markers, extracts symbols into a graph; the selector ranks files by graph indegree; the applier rejects empty/ambiguous search and can apply many patches sequentially.
- Does not do: it does not prove compilation, safe edit authority, or semantic refactoring quality.

`21.AgentInfrastructure/Indexing/CodebaseIndexer.cs:83-105`

```csharp
public async Task<OperationResult<SymbolGraph>> IndexDirectoryAsync(
    string directoryPath,
    IProgress<int>? progressReporter = null)
{
    var listResult = await _codeReader.ListFilesAsync(directoryPath, "*.cs");
    if (!listResult.IsSuccess)
        return OperationResult<SymbolGraph>.Fail(listResult.ErrorMessage, listResult.ErrorCode);
```

`21.AgentInfrastructure/Indexing/StackDetector.cs:26-39`

```csharp
public OperationResult<StackInfo> Detect(string sourceText)
{
    int csScore = CSharpMarkers.Count(m => sourceText.Contains(m));
    int tsScore = TypeScriptMarkers.Count(m => sourceText.Contains(m));
    int pyScore = PythonMarkers.Count(m => sourceText.Contains(m));
```

`21.AgentInfrastructure/Editing/FileChangeApplier.cs:16-37`

```csharp
public async Task<OperationResult<bool>> ApplyPatchAsync(
    string filePath,
    string searchText,
    string replacementText)
{
    if (string.IsNullOrEmpty(searchText))
        return OperationResult<bool>.Fail("Search text cannot be empty.", "EMPTY_SEARCH");
```

### Algorithm F: logical orchestration and registries

- Classes: `AdaptiveLogicalOrchestrator`, `InMemoryLogicalFlowRegistry`, `InMemoryLogicalUnitRegistry`, `LogicalTopologyRegistry`.
- Methods: `RunAsync(LogicalOrchestratorRequest request, ...)`, `Register/Resolve`, `AddOrUpdateDomain`, `ResolveDomain`.
- Input: an orchestrator request, flow/unit descriptors, topology entries.
- Output: `LogicalOrchestratorResult`, `LogicalFlowDescriptor`, `LogicalUnitDescriptor`, a topology entry.
- Steps: the orchestrator validates the request, compiles the prompt, classifies the domain, routes to a flow; the registries validate ids/types and return typed flow/unit; the topology registry stores domains/phases/subphases/transitions in memory.
- Does not do: it is not a Level 5 training boundary; registry entries are not trained model assets.

`21.AgentInfrastructure/Logical/AdaptiveLogicalOrchestrator.cs:85-116`

```csharp
public async Task<OperationResult<LogicalOrchestratorResult>> RunAsync(LogicalOrchestratorRequest request, CancellationToken cancellationToken = default)
{
    // Return cancellation through the shared operation envelope.
    if (cancellationToken.IsCancellationRequested)
        return OperationResult<LogicalOrchestratorResult>.Fail("Cancelled.", "CANCELLED");

    // Reject missing requests before reading request properties.
    if (request is null)
        return OperationResult<LogicalOrchestratorResult>.Fail("Logical orchestrator request is required.", "REQUEST_REQUIRED");
```

`21.AgentInfrastructure/Logical/InMemoryLogicalFlowRegistry.cs:30-72`

```csharp
public OperationResult<LogicalFlowDescriptor> Register<TInput>(string flowId, string scenarioId, string version, ILogicalFlow<TInput> flow)
{
    return Register(flowId, scenarioId, version, flow, FlowFactory: null, FactoryInputType: null, BoundSubPhaseIds: []);
}
```

`21.AgentInfrastructure/Logical/InMemoryLogicalUnitRegistry.cs:39-64`

```csharp
public OperationResult<LogicalUnitDescriptor> Register<TInput, TOutput>(
    string unitId,
    string unitRole,
    string domainTag,
    string version,
    LogicalUnitTrustState trustState,
    bool isLearned,
    ILogicalUnit<TInput, TOutput> unit)
```

### Algorithm G: topology mutation units and the flow

- Classes: `TopologyMutationFlow`, `AddDomainTopologyMutationUnit`, `AddPhaseTopologyMutationUnit`, `AddSubPhaseTopologyMutationUnit`, `AddTransitionTopologyMutationUnit`.
- Methods: `ExecuteAsync(LogicalFlowRequest<LogicalTopologyCommand> request, ...)`, `ExecuteAsync(LogicalUnitRequest<Add*Command> request, ...)`.
- Input: one of `AddDomainCommand`, `AddPhaseCommand`, `AddSubPhaseCommand`, `AddTransitionCommand`.
- Output: `LogicalFlowResult` or `LogicalUnitResult<Logical*Entry>`.
- Steps: the flow validates cancellation/request/flow/scenario; dispatches by command type; each unit validates registry/input/reason and writes to the topology registry.
- Does not do: no trained topology authoring; commands must be explicit.

`21.AgentInfrastructure/Logical/TopologyMutationFlow.cs:48-85`

```csharp
public async Task<OperationResult<LogicalFlowResult>> ExecuteAsync(
    LogicalFlowRequest<LogicalTopologyCommand> request,
    CancellationToken cancellationToken = default)
{
    // Return cancellation through the shared operation envelope.
    if (cancellationToken.IsCancellationRequested)
        return OperationResult<LogicalFlowResult>.Fail("Cancelled.", "CANCELLED");
```

`21.AgentInfrastructure/Logical/AddDomainTopologyMutationUnit.cs:31-47`

```csharp
public Task<OperationResult<LogicalUnitResult<LogicalDomainEntry>>> ExecuteAsync(
    LogicalUnitRequest<AddDomainCommand> request,
    CancellationToken cancellationToken = default)
{
    // Return cancellation through the shared operation envelope.
    if (cancellationToken.IsCancellationRequested)
        return Task.FromResult(OperationResult<LogicalUnitResult<LogicalDomainEntry>>.Fail("Cancelled.", "CANCELLED"));
```

### Algorithm H: prompt/domain routing helpers

- Classes: `PromptRoutingInputCompilerUnit`, `PromptDomainClassifier`, `PromptDomainClassifierUnit`, `SubPhaseRouterUnit`, `MultiSubPhaseRouterUnit`, `AttributedSegmentRouterUnit`, `CompiledDomainClassifierUnit`.
- Methods: `ExecuteAsync(...)`, `Classify`, `AddCompiledPromptToMetadata`, `Train`.
- Input: a prompt/orchestrator request, a compiled prompt, topology registry candidates.
- Output: `SubPhaseRouterSourceDocument`, `PromptDomainClassification`, one or many `SubPhaseRoutingDecision`.
- Steps: the compiler turns the prompt into a structured source doc; the classifier uses deterministic evidence/compiled prompt metadata; subphase routers score candidate subphases; wrappers delegate to inner units.
- Does not do: keyword/compiled/KNN routing must not be called a completed semantic authority without an asset lifecycle and evaluation.

`21.AgentInfrastructure/Logical/PromptRoutingInputCompilerUnit.cs:36-68`

```csharp
public async Task<OperationResult<LogicalUnitResult<SubPhaseRouterSourceDocument>>> ExecuteAsync(
    LogicalUnitRequest<LogicalOrchestratorRequest> request,
    CancellationToken cancellationToken = default)
{
    // Return cancellation through the shared operation envelope.
    if (cancellationToken.IsCancellationRequested)
        return OperationResult<LogicalUnitResult<SubPhaseRouterSourceDocument>>.Fail("Cancelled.", "CANCELLED");
```

`21.AgentInfrastructure/Logical/PromptDomainClassifier.cs:20-38`

```csharp
public static PromptDomainClassification Classify(
    string userRequest,
    IReadOnlyDictionary<string, object>? metadata = null)
{
    var compiled = TryReadCompiledPrompt(metadata);
    if (compiled is not null)
        return ClassifyCompiled(compiled);
```

`21.AgentInfrastructure/Logical/SubPhaseRouterUnit.cs:86-118`

```csharp
public Task<OperationResult<LogicalUnitResult<SubPhaseRoutingDecision>>> ExecuteAsync(
    LogicalUnitRequest<SubPhaseRouterSourceDocument> request,
    CancellationToken cancellationToken = default)
{
    // Return cancellation through the shared operation envelope.
    if (cancellationToken.IsCancellationRequested)
        return Task.FromResult(OperationResult<LogicalUnitResult<SubPhaseRoutingDecision>>.Fail("Cancelled.", "CANCELLED"));
```

### Algorithm I: KNN and expression completion helpers

- Classes: `KnnLogicalUnit<TInput,TOutput>`, `IKnnAnswerSnapshot<TOutput>`, `ExpressionCompletionUnit`, `CompiledDomainClassifierUnit`.
- Methods: `Train(...)` (two overloads: without a policy of owning the answer and with it), `ExecuteAsync(...)`, `Classify(...)`, `ForStorage(...)`/`ForRead(...)`.
- Input: training examples/features, an input payload, the policy of owning the answer, an optional exact output map.
- Output: the nearest output or a completed expression result in `LogicalUnitResult<T>`.
- Steps: KNN validates the examples, stores manifest/model data, computes features and nearest neighbors; expression completion uses trained map/exact entry behavior; the compiled classifier delegates to the inner classifier and exposes `Train`.
- Does not do: KNN/exact maps are not a completed trained semantic model; no full checkpoint/export/import/fresh-load evidence is claimed here.

**Owning the answer (work R2 of repair plan 102, 29.10.2026).** The block already copied the descriptions of a lesson
(conditions, subject labels, references to evidence) for itself
before, but it stored and gave out the ANSWER itself by the same reference that came from the calling
side. For a changeable answer, for example a route answer with a list of steps,
this meant a silent corruption of the trained memory: the recipient of the answer changed the object on
its own side, and the next identical question returned an already corrupted answer without any
training. Now the ownership of the answer's value is described by the contract
`IKnnAnswerSnapshot<TOutput>` with two actions, `ForStorage` (accepting a lesson into
memory) and `ForRead` (giving the answer outside). One instance of the policy is fixed
in the owner of the model and is applied on both paths.

The choice of the policy: for knowingly unchangeable types (a string, an enumeration, simple
numeric types, several known value types) the identity policy
without copies acts; a changeable answer type needs an explicit typed implementation
that creates a new top-level object AND copies the nested collections. An arbitrary
reference type is not silently considered unchangeable: the built-in policy
`KnownImmutableKnnAnswerSnapshot<TOutput>` on such a type refuses with the code
`KNN_ANSWER_SNAPSHOT_POLICY_REQUIRED` even before the tokenizer and the index of
neighbours are prepared. A universal cloning through JSON as an implicit default is forbidden.
The state of ownership is visible in the inventory of the trained model by a separate line
`knn-answer-snapshot:known-immutable` | `:custom` | `:declared-shared`, therefore the
block never passes a shared changeable answer off as its own property. The mark
`:declared-shared` is an honestly named boundary and not a proven ownership.

**The default resolver (work C02 of repair plan 105, 30.10.2026).** Before this
work the second door stayed open: the former `Train` overload without a policy
silently chose shared access on any unfamiliar answer type and trained. From outside
such a block is indistinguishable from a block that owns the answer, and the recipient of the answer could
rewrite the trained memory without training it in anything. Now
`KnnAnswerSnapshot.ResolveDefault<TOutput>()` returns not a ready policy but the
common envelope `OperationResult<IKnnAnswerSnapshot<TOutput>>`: for an explicitly
supported unchangeable type the identity policy, for any other type the
named refusal `KNN_ANSWER_SNAPSHOT_DEFAULT_POLICY_REQUIRED`. The former
overload returns this refusal at once, **before** the set of lessons is checked, **before** the
vocabulary of word pieces and the index of neighbours and **before** the trained block is given
outside; the memory trained before is not touched at that. The message of the refusal names
the answer type and both lawful doors: `KnnAnswerSnapshot.FromCopy` for a
typed owner of a copy and `KnnAnswerSnapshot.DeclaredShared` for an explicitly
named shared access. Shared access stays possible, but the caller itself names
it: it is never chosen silently and is not considered a successful ownership.
The former overload stays convenient for unchangeable outputs and makes no extra copies for
them. Three refusals differ by code and are checked separately:
`KNN_ANSWER_SNAPSHOT_DEFAULT_POLICY_REQUIRED` (there is no default policy for
this type), `KNN_ANSWER_SNAPSHOT_POLICY_REQUIRED` (the caller applied the
built-in policy for unchangeable answers to an unsuitable type) and
`ANSWER_SNAPSHOT_REQUIRED` (an empty policy).

**The carrier of request features (the transfer "Do not lose features when reading a trained
KNN memory", card number 126 in the folder docs/plans/replanning-possible-diffs/
fixes-based-on-experiments; work row number 143 of the registry of the same directory;
9 November 2026).** The request features come in the metadata under the key
`predicate_ids` and take the second half of the request vector, that is, they directly affect
the choice of the nearest lesson. Before this edit the reading accepted exactly one carrier,
an array of strings, while any other lawful carrier SILENTLY became an empty
set: the answer was given as successful, the features were lost at that, and neither the calling
side nor the journal learned about it. The diagnostics of an
unfit input were lost separately: an empty element inside an array brought the reading down by a nameless
`KNN_LOGICAL_UNIT_INFERENCE_FAILED`, while the same empty element inside a list
disappeared together with all features and gave a successful answer.

The supported carriers are now any sequence of strings
`IEnumerable<string>`: an array `string[]`, a list `List<string>`, a read-only
collection `ReadOnlyCollection<string>` and other sequences of strings.
The same values in any of them give the same request vector and therefore the
same answer. The sequence is enumerated EXACTLY ONCE into an array belonging to the
call, therefore a one-time source stays usable, and a later edit of the
collection by the calling side no longer changes this request. An exception that arose during the
enumeration stays a refusal of the former envelope
`KNN_LOGICAL_UNIT_INFERENCE_FAILED` and does not become a partial successful answer.

A lawful absence of features keeps the former behaviour: an absent key,
an empty value, an empty collection and a collection of only whitespace strings give an
empty set of features and a successful answer. The normalization did not change either in the writer
of a lesson or in the request: trimming, upper case, dropping empty strings,
the set and the stable hash are the former ones.

Two new named refusals stop the call BEFORE the vector is built and the neighbours are
searched, that is, the trained memory does not even see them:
`PREDICATE_IDS_CARRIER_UNSUPPORTED`: the carrier is not a sequence of
strings, and its actual type is named in the message (a whole string, an array of numbers,
`object[]` become features neither through `OfType` nor by a conversion to text);
`PREDICATE_IDS_NULL_ELEMENT`: there is an empty element inside the sequence, and the
message names the carrier and the exact place of the element. The former early refusals
stay first: a cancelled cancellation token still answers `CANCELLED`, and an
absent input answers `INPUT_REQUIRED`, even if the carrier of features is knowingly
unfit.

The limit of this edit is named directly. This is a repair of reading the acquired knowledge and of the
clarity of a refusal and NOT a new training and NOT a growth of accuracy: the route and the steps are right both
before the edit and after it, what is corrected is the preservation of the features and the confidence scale.
The confidence here is a scale of the neighbour's closeness and not a probability that the answer is right;
this result does not permit changing the admission threshold. The edit lives at the level of the
separate block `ILogicalUnit`: the ordinary `KnnLogicalUnit` has no cold restoration of the memory from a saved
state, and it is not claimed here, while the full
path of the application from the prompt to the answer stays open with the owner of the end-to-end
input and is not closed by a test object. Different consumers name the key
differently: in the ordinary block it is `predicate_ids`, in the prompt parser it is
`prompt.compiled.predicate_ids`; a similarity of names alone does not prove a link between
them, and the adapter must pass the actual values explicitly.

The place in the code: `21.AgentInfrastructure/Logical/KnnLogicalUnit.cs:365-397`
(accepting the carrier and the two refusals inside `ExecuteAsync`), the normalization without changes
in the same place, lines 523-531. The permanent coverage: eight checks of the class
`LlmFromScratch.Tests.ExperimentFixes.KnnPredicateCarrierLearningTests`.

The rule for a model checkpoint is recorded in advance: the data and the
schema are serialized, while the policy of ownership is chosen by the owner of the type at loading. A policy on top of
a copy function stores an executable function, is not a portable state
and is called `:custom` in the inventory exactly so that it cannot be
taken for a saved state. The ordinary nearest neighbours block has no
checkpoint as of 30.10.2026.

The coverage: `Tests/ExperimentFixes/KnnDefaultAnswerOwnershipTests.cs` (the default
resolver, including a behavioural negative control of the copy
callback that returns the original reference) and
`Tests/ExperimentFixes/KnnAnswerOwnershipTests.cs` (owning the answer).

**An explicit "I do not know" of the formula memory (the transfer queue row "native memory of
formulas and an explicit 'I do not know'", number R32-EX in the plan of additions to the transfer of
29.10.2026; the transfer was done on 31.10.2026).** This is about `ExpressionCompletionUnit`
and not about the nearest neighbours block. The formula memory itself
(`ExpressionCompletionCore.Lookup`) answers honestly and always answered honestly:
to an unfamiliar left part it returns "there is no match, there is no value". But
the wrapping executor threw this sign of a match away and still returned
a **successful** envelope outside, inside which lay an empty value of the answer;
at that the answer field in the contract `LogicalUnitResult<TOutput>` is declared
non-empty, and the compiler's warning about it was suppressed by an exclamation
mark. From outside "I do not know such a formula" and "I learned such a formula" were
indistinguishable by the envelope, and every consumer had to invent anew the
sign "was I answered". This is worse than an honest refusal: instead of an absence of an answer
the calling side received the appearance of a successful answer.

Now a miss of the memory returns a typed refusal with the code
`EXPRESSION_NOT_IN_MEMORY`, and an empty value never gets into a successful
envelope. A request without a formula (an empty string or only spaces) answers with the same
code, because there is no ground for an answer either. The behaviour on learned
formulas did not change: the learned right part and the confidence of one stayed the
same, there are still zero warnings. An empty string by itself no longer
serves as a sign of a miss: the sign is taken from the memory itself.

The coverage: `Tests/ExperimentFixes/ExpressionMemoryLearningContractTests.cs`
(the four formulas and ten requests of experiment twenty-nine, the second arm with
cyclically shifted right parts as a negative control of training) and
two checks of ignorance brought to the new contract in
`Tests/ExpressionCompletionTests.cs`. The contract of the memory itself,
`ExpressionCompletionCore`, is not touched by this transfer. The evidence of the runs:
`experiments-v2/_runners/TRANSFER-EXPRESSION-MEMORY-REFUSAL-attempt-0001/`.
This block still has no full life cycle of a trainable asset (a checkpoint, export, import,
loading from a clean sheet), and this transfer does not
add one.

`21.AgentInfrastructure/Logical/IKnnAnswerSnapshot.cs:50-60`

```csharp
public interface IKnnAnswerSnapshot<TOutput>
{
    OperationResult<TOutput> ForStorage(TOutput value);

    OperationResult<TOutput> ForRead(TOutput ownedValue);
}
```

`21.AgentInfrastructure/Logical/KnnLogicalUnit.cs:144-158`

```csharp
public static OperationResult<KnnLogicalUnit<TInput, TOutput>> Train(
    string unitId,
    string unitRole,
    string domainTag,
    IReadOnlyList<LogicalKnnTrainingExample<TInput, TOutput>> examples,
    Func<TInput, string> textSelector,
    IKnnAnswerSnapshot<TOutput> answerSnapshot,
    int vectorDimensions = 64,
    int k = 3,
    double confidenceFloor = 0.70)
{
    if (string.IsNullOrWhiteSpace(unitId))
        return OperationResult<KnnLogicalUnit<TInput, TOutput>>.Fail("Unit id is required.", "UNIT_ID_REQUIRED");
```

`21.AgentInfrastructure/Logical/KnnLogicalUnit.cs:335-365`

```csharp
public Task<OperationResult<LogicalUnitResult<TOutput>>> ExecuteAsync(
    LogicalUnitRequest<TInput> request,
    CancellationToken cancellationToken = default)
{
    if (cancellationToken.IsCancellationRequested)
        return Task.FromResult(OperationResult<LogicalUnitResult<TOutput>>.Fail("Cancelled.", "CANCELLED"));
```

`21.AgentInfrastructure/Logical/ExpressionCompletionUnit.cs:20-52`

```csharp
public static OperationResult<ExpressionCompletionUnit> Train(
    string unitId,
    IReadOnlyDictionary<string, string> learnedExpressions)
{
    if (string.IsNullOrWhiteSpace(unitId))
        return OperationResult<ExpressionCompletionUnit>.Fail("Unit id is required.", "EMPTY_UNIT_ID");
```

### Algorithm J: the universal nine-node development flow

- Classes: `UniversalNineNodeDevelopmentFlow`, `UniversalDevelopmentNodeUnit`.
- Methods: `ExecuteAsync(LogicalFlowRequest<string> request, ...)`, `Transform(UniversalNodeState state, string nodeId, string role)`.
- Input: a prompt string.
- Output: `LogicalFlowResult` with final human result, metrics, evidence ids, warnings.
- Steps: creates the initial `UniversalNodeState`; runs nine units in canonical order; each role maps to a deterministic transform; compiler warnings are carried as warnings.
- Does not do: no learned nine-node reasoning unless a trained replacement with evidence is introduced.

`21.AgentInfrastructure/Logical/UniversalNineNodeDevelopmentFlow.cs:162-190`

```csharp
public async Task<OperationResult<LogicalFlowResult>> ExecuteAsync(
    LogicalFlowRequest<string> request,
    CancellationToken cancellationToken = default)
{
    // Return cancellation through the shared operation envelope.
    if (cancellationToken.IsCancellationRequested)
        return OperationResult<LogicalFlowResult>.Fail("Cancelled.", "CANCELLED");
```

`21.AgentInfrastructure/Logical/UniversalNineNodeDevelopmentFlow.cs:276-299`

```csharp
public static UniversalNodeTransform Transform(UniversalNodeState state, string nodeId, string role)
{
    return role switch
    {
        "domain-splitter" => CompileDomainSegments(state, nodeId),
        "domain-translator" => TranslateToAbx(state, nodeId),
```

### Algorithm K: learning event scheduling and capability trainer contracts

- Classes/contracts: `LearningEventScheduler`, `LogicalCapabilityTrainingRequest`, `LogicalCapabilityTrainingResult`, `ILogicalCapabilityTrainer`.
- Methods: `QueueIfReady`, `DrainIfIdle`, `TrainAndRegisterAsync`.
- Input: domain, pending example count, reason; a capability training DTO.
- Output: a queued/drain result or a trainer result.
- Steps: the scheduler queues only when pending examples meet the threshold; drain releases only if idle; the trainer contract describes branch timing, generated flow, descriptor and manifest paths.
- Does not do: a queued event or a contract DTO is not a real training run, checkpoint, manifest, or product-quality evidence.

`21.AgentInfrastructure/Loop/LearningEventScheduler.cs:28-48`

```csharp
public OperationResult<bool> QueueIfReady(string domain, int pendingExampleCount, string reason)
{
    if (string.IsNullOrWhiteSpace(domain))
        return OperationResult<bool>.Fail("Domain is required.", "EMPTY_DOMAIN");
    if (pendingExampleCount < _minimumExamples)
        return OperationResult<bool>.Ok(false);
```

`21.AgentInfrastructure/Logical/LogicalCapabilityTrainingContracts.cs:7-35`

```csharp
public sealed record LogicalCapabilityTrainingRequest(
    string RunId,
    string Domain,
    string ScenarioId,
    string FlowId,
    string UserRequest,
    string CompiledPromptText,
    string[] BranchSummaries,
```

### Algorithm L: the external/internal LLM gateway boundary

- Class: `InternalLlmGateway`.
- Methods: `SendAsync(string prompt, CancellationToken ct = default)`, `InspectRouting(string prompt)`.
- Input: a prompt string.
- Output: `InternalLlmGatewayResponse` or `InternalLlmRoutingInspection`.
- Steps: validate the prompt; classify the internal domain from canonical evidence; fallback to generic below confidence 0.30; resolve the adapter; send system+user messages to the injected `ILlmClient`.
- Does not do: an injected client path is not permission to use external AI; operator/product policy still controls allowed tools.

`21.AgentInfrastructure/Loop/InternalLlmGateway.cs:46-72`

```csharp
public async Task<OperationResult<InternalLlmGatewayResponse>> SendAsync(
    string prompt,
    CancellationToken ct = default)
{
    if (string.IsNullOrWhiteSpace(prompt))
        return OperationResult<InternalLlmGatewayResponse>.Fail("Prompt is required.", "EMPTY_PROMPT");

    var inspection = InspectRouting(prompt);
```

`21.AgentInfrastructure/Loop/InternalLlmGateway.cs:75-94`

```csharp
public OperationResult<InternalLlmRoutingInspection> InspectRouting(string prompt)
{
    if (string.IsNullOrWhiteSpace(prompt))
        return OperationResult<InternalLlmRoutingInspection>.Fail("Prompt is required.", "EMPTY_PROMPT");

    var (domain, confidence) = ClassifyWithCanonicalEvidence(prompt);
    if (confidence < 0.30)
        domain = InternalModelDomain.Generic;
```

## 3. The obligatory source coverage map

Every file from the work order was read. The table below fixes where the contract or the algorithm is in the code; short quotes for the key algorithms are given above.

| File | What is covered | Exact reference |
|---|---|---|
| `21.AgentInfrastructure/AgentInfrastructure.csproj` | project references/package boundary | `21.AgentInfrastructure/AgentInfrastructure.csproj:1-26` |
| `21.AgentInfrastructure/Config/ConfigurationLoader.cs` | layered config load | `21.AgentInfrastructure/Config/ConfigurationLoader.cs:15-31` |
| `21.AgentInfrastructure/Context/ContextAssembler.cs` | relevance sorting + token budget | `21.AgentInfrastructure/Context/ContextAssembler.cs:23-43` |
| `21.AgentInfrastructure/Context/TokenCounter.cs` | word-based token estimate | `21.AgentInfrastructure/Context/TokenCounter.cs:8-16` |
| `21.AgentInfrastructure/Core/Core.cs` | shared DTOs | `21.AgentInfrastructure/Core/Core.cs:3-18` |
| `21.AgentInfrastructure/Editing/FileChangeApplier.cs` | exact/fuzzy patching and batch patch result | `21.AgentInfrastructure/Editing/FileChangeApplier.cs:16-37`, `21.AgentInfrastructure/Editing/FileChangeApplier.cs:77-96` |
| `21.AgentInfrastructure/Fabric/Interfaces.cs` | config/code/LLM/session contracts | `21.AgentInfrastructure/Fabric/Interfaces.cs:4-39` |
| `21.AgentInfrastructure/Indexing/CodebaseIndexer.cs` | Roslyn symbol graph indexing | `21.AgentInfrastructure/Indexing/CodebaseIndexer.cs:83-105` |
| `21.AgentInfrastructure/Indexing/FrequencyFileSelector.cs` | indegree-based file ranking | `21.AgentInfrastructure/Indexing/FrequencyFileSelector.cs:18-29` |
| `21.AgentInfrastructure/Indexing/StackDetector.cs` | marker-based stack detection | `21.AgentInfrastructure/Indexing/StackDetector.cs:26-39` |
| `21.AgentInfrastructure/ModelServer/Contracts/IRemoteUnitLocator.cs` | shared remote-unit lookup/register contract | `21.AgentInfrastructure/ModelServer/Contracts/IRemoteUnitLocator.cs:1-31` |
| `21.AgentInfrastructure/ModelServer/Remote/RemoteUnitManifest.cs` | shared remote-unit manifest and model/LoRA config records | `21.AgentInfrastructure/ModelServer/Remote/RemoteUnitManifest.cs:1-43` |
| `21.AgentInfrastructure/ModelServer/Remote/InMemoryRemoteUnitLocator.cs` | in-memory remote-unit locator for tests/bootstrap | `21.AgentInfrastructure/ModelServer/Remote/InMemoryRemoteUnitLocator.cs:1-72` |
| `21.AgentInfrastructure/ModelServer/Remote/RemoteLogicalUnitProxy.cs` | `ILogicalUnit<string,string>` proxy over a located manifest | `21.AgentInfrastructure/ModelServer/Remote/RemoteLogicalUnitProxy.cs:1-52` |
| `21.AgentInfrastructure/Logical/AdaptiveLogicalOrchestrator.cs` | logical orchestrator and trainer handoff | `21.AgentInfrastructure/Logical/AdaptiveLogicalOrchestrator.cs:85-116`, `21.AgentInfrastructure/Logical/AdaptiveLogicalOrchestrator.cs:158-180` |
| `21.AgentInfrastructure/Logical/AddDomainTopologyMutationUnit.cs` | add-domain command unit | `21.AgentInfrastructure/Logical/AddDomainTopologyMutationUnit.cs:31-47` |
| `21.AgentInfrastructure/Logical/AddPhaseTopologyMutationUnit.cs` | add-phase command unit | `21.AgentInfrastructure/Logical/AddPhaseTopologyMutationUnit.cs:31-47` |
| `21.AgentInfrastructure/Logical/AddSubPhaseTopologyMutationUnit.cs` | add-subphase command unit | `21.AgentInfrastructure/Logical/AddSubPhaseTopologyMutationUnit.cs:31-47` |
| `21.AgentInfrastructure/Logical/AddTransitionTopologyMutationUnit.cs` | add-transition command unit | `21.AgentInfrastructure/Logical/AddTransitionTopologyMutationUnit.cs:31-47` |
| `21.AgentInfrastructure/Logical/AttributedSegmentRouterUnit.cs` | wrapper delegation to inner router | `21.AgentInfrastructure/Logical/AttributedSegmentRouterUnit.cs:21-27` |
| `21.AgentInfrastructure/Logical/CompiledDomainClassifierUnit.cs` | wrapper classify/train delegation | `21.AgentInfrastructure/Logical/CompiledDomainClassifierUnit.cs:20-35` |
| `21.AgentInfrastructure/Logical/DevelopmentLifecycleTopologySeeder.cs` | seed lifecycle topology and flows | `21.AgentInfrastructure/Logical/DevelopmentLifecycleTopologySeeder.cs:27-55` |
| `21.AgentInfrastructure/Logical/ExpressionCompletionUnit.cs` | exact learned-expression helper | `21.AgentInfrastructure/Logical/ExpressionCompletionUnit.cs:20-52` |
| `21.AgentInfrastructure/Logical/InMemoryLogicalFlowRegistry.cs` | flow register/resolve | `21.AgentInfrastructure/Logical/InMemoryLogicalFlowRegistry.cs:30-72`, `21.AgentInfrastructure/Logical/InMemoryLogicalFlowRegistry.cs:74-100` |
| `21.AgentInfrastructure/Logical/InMemoryLogicalUnitRegistry.cs` | unit register/resolve | `21.AgentInfrastructure/Logical/InMemoryLogicalUnitRegistry.cs:39-64`, `21.AgentInfrastructure/Logical/InMemoryLogicalUnitRegistry.cs:88-104` |
| `21.AgentInfrastructure/Logical/KnnLogicalUnit.cs` | KNN train and execute | `21.AgentInfrastructure/Logical/KnnLogicalUnit.cs:144-158`, `21.AgentInfrastructure/Logical/KnnLogicalUnit.cs:335-365` |
| `21.AgentInfrastructure/Logical/IKnnAnswerSnapshot.cs` | Owning the value of the answer of the trained memory: accepting a lesson and giving an answer | `21.AgentInfrastructure/Logical/IKnnAnswerSnapshot.cs:50-60` |
| `21.AgentInfrastructure/Logical/LogicalCapabilityTrainingContracts.cs` | trainer request/result contract | `21.AgentInfrastructure/Logical/LogicalCapabilityTrainingContracts.cs:7-35`, `21.AgentInfrastructure/Logical/LogicalCapabilityTrainingContracts.cs:68-74` |
| `21.AgentInfrastructure/Logical/LogicalFlowFactoryContracts.cs` | factory request/contract | `21.AgentInfrastructure/Logical/LogicalFlowFactoryContracts.cs:6-22` |
| `21.AgentInfrastructure/Logical/LogicalTopologyCommands.cs` | topology command DTOs | `21.AgentInfrastructure/Logical/LogicalTopologyCommands.cs:7-28` |
| `21.AgentInfrastructure/Logical/LogicalTopologyRegistry.cs` | topology add/resolve | `21.AgentInfrastructure/Logical/LogicalTopologyRegistry.cs:127-155`, `21.AgentInfrastructure/Logical/LogicalTopologyRegistry.cs:181-207` |
| `21.AgentInfrastructure/Logical/MultiSubPhaseRouterUnit.cs` | multi-route decision path | `21.AgentInfrastructure/Logical/MultiSubPhaseRouterUnit.cs:77-105` |
| `21.AgentInfrastructure/Logical/PromptDomainClassifier.cs` | compiled prompt domain classification | `21.AgentInfrastructure/Logical/PromptDomainClassifier.cs:20-38`, `21.AgentInfrastructure/Logical/PromptDomainClassifier.cs:129-160` |
| `21.AgentInfrastructure/Logical/PromptRoutingInputCompilerUnit.cs` | prompt-to-routing source doc | `21.AgentInfrastructure/Logical/PromptRoutingInputCompilerUnit.cs:36-68` |
| `21.AgentInfrastructure/Logical/SubPhaseRouterUnit.cs` | subphase scoring and routing | `21.AgentInfrastructure/Logical/SubPhaseRouterUnit.cs:86-118` |
| `21.AgentInfrastructure/Logical/TopologyMutationFlow.cs` | command dispatch flow | `21.AgentInfrastructure/Logical/TopologyMutationFlow.cs:48-85` |
| `21.AgentInfrastructure/Logical/UniversalNineNodeDevelopmentFlow.cs` | nine-node flow and transforms | `21.AgentInfrastructure/Logical/UniversalNineNodeDevelopmentFlow.cs:162-190`, `21.AgentInfrastructure/Logical/UniversalNineNodeDevelopmentFlow.cs:276-299` |
| `21.AgentInfrastructure/Loop/AgentLoop.cs` | bounded LLM/tool loop | `21.AgentInfrastructure/Loop/AgentLoop.cs:45-83` |
| `21.AgentInfrastructure/Loop/AgentState.cs` | immutable session state DTO | `21.AgentInfrastructure/Loop/AgentState.cs:11-35` |
| `21.AgentInfrastructure/Loop/InternalLlmGateway.cs` | internal routing and adapter send | `21.AgentInfrastructure/Loop/InternalLlmGateway.cs:46-72`, `21.AgentInfrastructure/Loop/InternalLlmGateway.cs:75-94` |
| `21.AgentInfrastructure/Loop/LearningEventScheduler.cs` | idle-gated learning events | `21.AgentInfrastructure/Loop/LearningEventScheduler.cs:28-48` |
| `21.AgentInfrastructure/State/SessionStateStore.cs` | SQLite save/load | `21.AgentInfrastructure/State/SessionStateStore.cs:53-82`, `21.AgentInfrastructure/State/SessionStateStore.cs:123-150` |
| `21.AgentInfrastructure/Tools/PermissionGate.cs` | path/tool permission decision | `21.AgentInfrastructure/Tools/PermissionGate.cs:30-52` |
| `21.AgentInfrastructure/Tools/ToolRegistry.cs` | registered tool execution | `21.AgentInfrastructure/Tools/ToolRegistry.cs:22-45` |

## 4. The `ILearningMachine` / `ILogical*` hierarchy

```text
Level 5: ILearningMachine<TDomain>
  Not implemented in D21 as a ready asset.
  There is no full export/import/checkpoint/fresh-load/continue evidence.

Level 4: ILogicalOrchestrator
  Accepts: LogicalOrchestratorRequest(RunId, ScenarioId, UserRequest, Flags, Metadata)
  Returns: LogicalOrchestratorResult(ScenarioId, SelectedFlowId, OverallVerdict, BranchResults)
  The D21 implementation: AdaptiveLogicalOrchestrator.

Level 3: ILogicalFlow<TInput>
  Accepts: LogicalFlowRequest<TInput>(FlowId, ScenarioId, Input, Metadata)
  Returns: LogicalFlowResult(FinalHumanResult, Metrics, EvidenceIds)
  The D21 implementations: TopologyMutationFlow, UniversalNineNodeDevelopmentFlow.

Level 2: ILogicalUnit<TInput,TOutput>
  Accepts: LogicalUnitRequest<TInput>(Input, Metadata)
  Returns: LogicalUnitResult<TOutput>(Output, EvidenceIds, Confidence)
  The D21 implementations: topology mutation units, routers, KNN helper, universal node units.

Level 1: ILearningMachinePair<TPersonal,TGlobal>
  Not implemented in D21.
```

Execution chain:

```text
LogicalOrchestratorRequest
  -> AdaptiveLogicalOrchestrator.RunAsync
  -> PromptRoutingInputCompilerUnit / PromptDomainClassifier
  -> InMemoryLogicalFlowRegistry.Resolve...
  -> ILogicalFlow.ExecuteAsync
  -> ILogicalUnit chain or topology mutation units
  -> LogicalOrchestratorResult
```

An honest boundary: `RunWithCapabilityGenerationAsync` can call `ILogicalCapabilityTrainer`, but the fact of a handoff by itself does not prove training. A trained claim needs runner metrics, a checkpoint, a manifest, a locator, export/import, fresh-load and continue-training evidence.

## 5. QA / test mapping

The tests were read and mapped but not launched in this documentation subphase.

| Behaviour | Evidence | What it proves | What it does not prove |
|---|---|---|---|
| Agent loop, tools, state, sessions, config, indexing, patching | `Tests/AgentInfrastructureTests.cs:1-1056` | Unit/integration coverage for infrastructure paths. | Does not prove an external AI approval or trained model quality. |
| Adaptive orchestrator branches | `Tests/AdaptiveLogicalOrchestratorTests.cs:1-1461` | Routing, generation handoff, branch behavior. | Does not prove a completed trainable asset lifecycle. |
| Logical orchestrator contracts | `Tests/LogicalOrchestratorTests.cs:1-151` | Request/result and flow behavior. | Not a product runtime guarantee. |
| Flow registry behavior | `Tests/LogicalFlowRegistryTests.cs:1-214` | Register/resolve scenarios/subphases/factories. | Registry presence is not a trained model. |
| Topology commands | `Tests/LogicalTopologyCommandTests.cs:1-215` | Add domain/phase/subphase/transition commands. | No learned topology reasoning. |
| Lifecycle seeding | `Tests/DevelopmentLifecycleTopologySeederTests.cs:1-210` | Seeded phases/subphases/transitions. | A seeded topology is not training. |
| Dependency graph wiring | `Tests/DependencyGraphWiringTests.cs:1-123` | Adjacent orchestration wiring evidence. | Not D21 model quality. |
| DPC domain classifier unit | `Tests/DpcDomainClassifierLogicalUnitTests.cs:1-313` | Compiled prompt classifier behavior. | Deterministic/compiled evidence only. |
| KNN domain path | `Tests/DomainClassifierKnnPathTests.cs:1-46` | KNN path has test coverage. | The KNN helper is not a semantic authority. |
| Teaching integration / capability trainer | `Tests/DevelopmentPromptCompilerTeachingIntegrationTests.cs:1-233`, `Tests/DefaultLogicalCapabilityTrainerTests.cs:1-465`, `Tests/DefaultLogicalCapabilityTrainerClearCacheTests.cs:1-180` | Adjacent trainer integration/load/cache evidence. | Not full D21 `ILearningMachine` asset readiness. |
| StackDetector related behavior | `Tests/AutonomousLearningTests.cs:1-689` | Related stack/index behavior when referenced by autonomous learning. | Not broad runtime proof. |

## 6. The status of the implementation

| Component | File | Status | What really works now |
|---|---|---|---|
| `AgentLoop` | `21.AgentInfrastructure/Loop/AgentLoop.cs` | Full infrastructure | Iterative loop, compaction, tool call dispatch, task completion marker. |
| `SessionStateStore` | `21.AgentInfrastructure/State/SessionStateStore.cs` | Full infrastructure | SQLite save/load/list for `AgentState`. |
| `ToolRegistry` / `PermissionGate` | `21.AgentInfrastructure/Tools/*.cs` | Full deterministic infrastructure | Tool lookup, permission deny/approval/allowed decisions. |
| `InternalLlmGateway` | `21.AgentInfrastructure/Loop/InternalLlmGateway.cs` | Partial boundary | Routes prompt to adapter via injected `ILlmClient`; not external-AI approval. |
| `ContextAssembler` / `TokenCounter` | `21.AgentInfrastructure/Context/*.cs` | Full utility | Relevance sort and simple token estimate. |
| `CodebaseIndexer` / `StackDetector` | `21.AgentInfrastructure/Indexing/*.cs` | Full infrastructure | Lists `.cs`, extracts symbols, computes markers/graph. |
| `FileChangeApplier` | `21.AgentInfrastructure/Editing/FileChangeApplier.cs` | Full utility | Exact/fuzzy patch mechanics with ambiguity failure. |
| `AdaptiveLogicalOrchestrator` | `21.AgentInfrastructure/Logical/AdaptiveLogicalOrchestrator.cs` | Partial trainable-adjacent | Prompt compile, domain classification, flow routing, optional trainer handoff. |
| `InMemoryLogicalFlowRegistry` / `InMemoryLogicalUnitRegistry` | `21.AgentInfrastructure/Logical/*Registry.cs` | Full registry infrastructure | Register/resolve/list typed flows and units. |
| `LogicalTopologyRegistry` / mutation units | `21.AgentInfrastructure/Logical/*Topology*.cs` | Full deterministic topology infrastructure | Add/update/resolve topology entries and command flow. |
| `UniversalNineNodeDevelopmentFlow` | `21.AgentInfrastructure/Logical/UniversalNineNodeDevelopmentFlow.cs` | Bootstrap | Deterministic nine-node transform chain. |
| `KnnLogicalUnit` / `ExpressionCompletionUnit` | `21.AgentInfrastructure/Logical/KnnLogicalUnit.cs`, `21.AgentInfrastructure/Logical/ExpressionCompletionUnit.cs` | Trainable-adjacent utility | Stores examples/maps and performs KNN/exact lookup; no full asset lifecycle claim. Since 31.10.2026 a miss of the formula memory is the typed refusal `EXPRESSION_NOT_IN_MEMORY` and not a successful envelope with an empty value of the answer. |
| `LearningEventScheduler` | `21.AgentInfrastructure/Loop/LearningEventScheduler.cs` | Partial scheduling | Queues events and releases when idle. No training execution. |

## 7. Authority / external AI boundary

- `InternalLlmGateway` can call an injected `ILlmClient`; this is a technical adapter path, not permission to use an external AI provider.
- `PermissionGate.Check` protects tool/path categories; it is not a substitute for Luba's approval when the human protocol requires approval.
- `ToolRegistry` comment says UI handles approval for `RequiresApproval`; if no UI approval is actually shown in a runtime path, the doc must not claim human approval occurred.
- JSON reports, state files, PowerShell scripts, static validators and passing docs are evidence only. They cannot replace runtime invocation, tool approval, model asset lifecycle or trained-feature evaluation.

## 8. Anti-false-done checks

- `KnnLogicalUnit` is a deterministic K-nearest-neighbour helper over examples; do not call it completed semantic authority without held-out metrics and asset lifecycle.
- `PromptDomainClassifier`, `SubPhaseRouterUnit`, `MultiSubPhaseRouterUnit` are routing infrastructure; deterministic evidence/features are not trained reasoning.
- `DevelopmentLifecycleTopologySeeder` and topology mutation commands create registry structure; registry structure is not learned orchestration.
- `LearningEventScheduler` queues possible learning work; queued events are not training.
- `InternalLlmGateway` and `ILlmClient` plumbing do not override Luba's external-tool approval boundary.

Documentation status: draft pending parent review. Last verified against source: 2026-06-08. Known gaps: tests were mapped but not run; no trained `ILearningMachine` asset claim is made for D21.

## 9. A record of 2026-11-02 — the confidence threshold of the trainable neighbour memory is named honestly: this is an order of a lesson and not a refusal

**What changed.** The names and not the behaviour. The flag `UseConfidenceFloor` became
`UseLowConfidenceLessonSignal`, the threshold of the trainable neighbour memory became
`LessonRequestConfidenceThreshold`. The former names are left as **obsolete
aliases**. Not a single answer, not a single warning, not a single order of a lesson
changed: the behaviour is **not touched at all** by the transfer.

**What was wrong.** Both former names read as a strict minimum that the
answer must reach. In fact, with the flag switched on and a confidence below the threshold, the
unit still returns the answer of the nearest neighbour and only adds the
warning "edge of knowledge". The field read as a gate without being a gate, and the
reader of the code was deceived. The author's comment at the place of the edit was at that
**honest**: it spoke exactly of warnings; it was the names that lied.

**Three experiments measured this independently, and their numbers were rechecked on live code.**
Ninety-five found by reading the code that the threshold does not affect the answer at all, and directly
named the boundary: not a single run of it went below the threshold. Ninety-three
measured that a threshold of 0.70 raised the warning on **four answers of
twelve** with confidences of 0.6761, 0.6, 0.6, 0.6, while **all twelve
answers were right**, that is, the precision of the signal is zero of four. Ninety-seven
confirmed independently: the threshold makes no rejections, an unlawful graph was
rejected by a strict check of the order of roles and not by a trained weight.

### Why this must NOT be made a gate: two measured grounds, separately

**The first, a number.** In the only four observed cases below the threshold the answer
was **right in all four**. A refusal on this signal would reject four right
answers of four observed. This is a measurement and not a reasoning.

**The second, a break of the feedback of training.** The warning is an **input of the training
cycle**, and four different places of the adaptive orchestrator react to it:
the planner of lessons orders a training example by it; the selection prepares training
branches; the choice of a stable source takes it into account; and two guards of the snapshot
invariant **disqualify** a handoff of a trained target when the mark is present.
Make the threshold a refusal, and there will be no branch with this mark, and the planner
will stop ordering lessons exactly where training is needed most.

There is no third ground, and this was checked: the guards of the invariant are disqualifiers
and not actions. With a refusal the unit would return the refusal earlier, the branch of the result would not
be built at all, and a clean handoff would not arise all the more. The protective outcome
is the same, reached earlier, therefore a refusal gives no weakening of the guards.

### Why the former names are left as aliases and not thrown away

**Twenty frozen hosts of experiments** take the contract of flags **by a reference to
the project** and name the former name; among them are `P9501`, `P9601` and `P9701`, the very
experiments that found and confirmed this defect. A simple renaming would leave
them unbuildable, that is, would deprive the project of the possibility to rebuild and
recheck its own evidence.

The design of the alias is measured by execution: it has **no storage of its own**: it
reads the real flag and forwards into it at creation, therefore it cannot diverge from
it by design and does not take part in the equality of the record. A consumer of the old
name **builds**, receiving a warning of obsolescence instead of an error. The
alias is intentionally not entered into the public list of flag names: it is not a separate
behaviour, and the count of names there stayed the former one, therefore the checks that fix the count
do not fail.

### An asymmetry that looks like unfinished work, and why it is right

The field of the recipe of the measuring tool `Rp01MechanismProbe` **must not be renamed**, and it
has a comment with the reason. This record is bound to the written file
of the recipe **by the names of properties**, ignoring the case. Rename the field, and the key in an already
written file will stop binding **silently**: the property will take the default
value, the run will go with another setting, no error will arise, and the own
comparison of the file by its hash will not catch this, because the file itself did not change.

A separate boundary of the area: **a second, unrelated mechanism bears the same name**
`ConfidenceFloor` in the trainable router, and there it is **serialized by name**
in the routing profiles, while its values are fixed by three checks. A sweep by
name would touch it and silently break the saved profiles. It is not touched.

### The acceptance: an invariant, because there is no behavioural distinction by design

The behaviour is not changed, so there can be no behavioural check. Instead of it
two acceptances hold invariants, and both are **checked on an introduced corruption**:
"the signal is not used as a refusal anywhere in production code" fails on all three
corruptions that turn it into a gate (a refusal, an exception, an early exit), while "the names of the
recipe fields match the keys of the written file" fails on all three corruptions
of separation, including a removal of the prohibition itself in words.

### What this is NOT proven by

How many answers will change **in the working product** was not measured by any of the three
experiments: four cases are four cases on one panel and not a frequency.
The removal of a defect of the contract **is not** an improvement of quality and is not called
so. The native acceptance of the platform was not executed: `NOT_EXECUTED` and not `PASS`.
What is proven about the twenty frozen hosts of experiments is that a consumer of the old name
builds with a warning; that each of the twenty builds was not checked: the
lane of building the project is closed.

## 10. A record of 15 November 2026 — a check can take the very trained index of neighbours, save it and open it anew

**What changed in the code.** The common body of training is taken out into the only closed
method, which receives the point of creating the index of neighbours as a separate argument.
Both public overloads of training changed neither in their signature nor in the default
values nor in the settings of the created index: the number of neighbours per level,
the construction width and the search width stayed the same three numbers `8, 64, 32`.
A second body of training and a second competing entrance did not appear. The new entrance is
internal and open only to the test assembly, in the same way in which the comparison of the carriers of the trained memory is
already open here.

**Why it exists.** So that a check of saving and reopening reads
THE VERY index that the public logic trained and not a rebuild of it.
Otherwise what would be checked is not the memory that answers in the product. Reflection to a
closed field is not needed for this.

**What this closed.** Two checks of the card "Saving a learned answer
of the trained neighbour memory" (the works "the dimension of the request matches the trained
index" and "a full retraining re-encodes all lessons", card number 97 in the
folder `docs/plans/replanning-possible-diffs/fixes-based-on-experiments`):
`Tests/KnnLearnedStateIntegrityTests.cs` and
`Tests/KnnLearnedRefitRetentionTests.cs`.

### What this is NOT proven by

- **The unit itself has no saving and restoring.** Only the index of neighbours is saved and opened
  anew. Therefore the check of a reopened memory in
  this card is led at the level of the index and not at the level of a saved unit,
  and is designated so in its report. A cold restoration of a trained unit from a
  saved state is still absent and is not claimed by this record.
- **The number of search attempts was not measured in this slice.** The counter of attempts lives in the
  observer of training events, and it does not enter the area of this edit. That a
  refusal to a request of a mismatching length happens BEFORE the walk is proven by the
  placement of the length check before the first distance computation and not by a
  counter of attempts.
- **The quality of training is not measured by this record.** Saving, reopening
  and the search for a neighbour are work with the state and not a change of the trained state
  and not a measured growth of accuracy.

> A note of 15 November 2026 (the architect, after an independent review of the published
> slice). The independent review measured a weakening of the coverage introduced by this
> very seam, and the repair was made by the next commit. The original defect: the check
> repeated the three numbers of the index setting by its own constants, therefore a substitution of
> these numbers on the public path of training went past both checks: the
> reviewer put ones instead of `8, 64, 32`, and both checks stayed
> green. The assertion of the paragraph above, "the settings stayed the same three numbers",
> was right about the code but was held by not a single check.
>
> How it was repaired: the three numbers are now named in the product exactly once, in a separate
> internal method of creating the index, and the check takes the index from there as well.
> There are no more duplicated constants in the check, therefore the product and the
> check have nothing to diverge by. This is a repair by design and not by detection: the former probe
> of the reviewer stops measuring anything after it, because a substitution of the numbers
> changes them at once both in the product and in the check. The remainder, named honestly: if
> these three numbers ever become a part of the contract, they will need their own
> assertion; now they are not a contract, and not a single card
> fixed them.
>
> A deviation from the letter of the card not named in the original record: the card for
> the work "a full retraining re-encodes all lessons" twice requires "a real
> **public** training", while both trainings in that check go through the internal
> seam. Without the seam there is nothing to save and reopen, therefore the trade was made
> consciously; after the repair above the equality of the settings with the public path is held
> already by the design and not by a match of numbers.
>
> A dependency that should have been named at once: the levels of nodes in the index of neighbours are
> given by a common uninitialized random number generator, it has one
> state per process. Both assertions about the identity of the chosen neighbour rest on
> a walk of such a graph. No instability was observed: the identity of the neighbour matched in
> all reads in three runs of the executor and in four runs of the reviewer,
> including a run inside a parallel family of one hundred and eighty-two
> checks; with eight or nine records the lower level is linked almost fully, and
> equal closenesses are separated by a comparison of identifiers. The generator was
> intentionally not added to the product and the seed was not fixed.
>
> Where the evidence lies: `Tests/TestResults/r29-r31-reopened-index/`. This path is
> excluded from publication by an ignore rule, therefore there is no evidence in the storage: the
> reviewer reproduces it by a run of the assigned narrow filter. The actual
> dose of calls turned out to be higher than the one assigned by the card (twenty-five calls and
> three direct searches against twenty-four and two in the first check; forty-one
> and six against twenty-five in the second): the excess is created by the steps of the
> card themselves, its budgets are understated and are corrected in the repair plan.
