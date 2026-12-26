# COMPONENT-INTERFACES.md — Cross-Project Interface Reference

Last updated: 2026-05-28

RAG (Retrieval-Augmented Generation) scanning reference: all public interfaces that cross subproject boundaries.
Each entry lists the declaring assembly, implementing class, and consuming projects.

---

## 00.Core — `AgentInfrastructure.Logical` namespace (declared in 00.Core)

### ILearningMachine\<TDomain\>
```csharp
Task<OperationResult<LearningBatchResult>>     TrainBatchAsync(LearningBatch<TDomain> batch, CancellationToken ct = default)
Task<OperationResult<LearningEvaluationResult>> EvaluateAsync(LearningEvaluationSet<TDomain> evalSet, CancellationToken ct = default)
Task<OperationResult<LearningMachineExport>>   ExportAsync(CancellationToken ct = default)
Task<OperationResult<bool>>                    ImportAsync(LearningMachineExport export, CancellationToken ct = default)
Task<OperationResult<ILogicalOrchestrator>>    GetOrchestratorAsync(CancellationToken ct = default)
```
Implemented by: domain machine classes (one per domain project — 27.TranslationDomain, OrchestrationPlanMachine (42.ProjectWikiDomain, Phase 37), SkillSelectionMachine (43.SmartSkillsDomain, Phase 39), etc.)
Decision A-LM-02: `Train*` methods live **only** here — never on `ILogicalUnit` or `ILogicalFlow`.

### IMachineTraining\<TDomain\> (00.Core — LearningMachineContracts.cs, Phase 39)
Product-facing training adapter that extends `ILearningMachine<TDomain>`. Implemented by `SkillSelectionMachine` (43.SmartSkillsDomain).
```csharp
public interface IMachineTraining<TDomain> : ILearningMachine<TDomain>
{
    Task<OperationResult<SkillSelectionTrainingResult>> TrainMachineBatchAsync(
        IReadOnlyList<SkillSelectionMachinePair> pairs,
        CancellationToken ct = default);
}
```

### ILearningMachinePair\<TPersonal, TGlobal\>
```csharp
ILearningMachine<TPersonal> Personal { get; }
ILearningMachine<TGlobal>   Global   { get; }
Task<OperationResult<bool>>  SyncPersonalToGlobalAsync(CancellationToken ct = default)
Task<OperationResult<bool>>  PullGlobalToPersonalAsync(CancellationToken ct = default)
```
`SyncPersonalToGlobalAsync` sends only anonymised signals — decision A-LM-08.

### ILogicalOrchestrator
```csharp
Task<OperationResult<LogicalOrchestratorResult>> RunAsync(LogicalOrchestratorRequest request, CancellationToken ct = default)
```
Implemented by: `AdaptiveLogicalOrchestrator` (15)
Consumed by: `ILearningMachine.GetOrchestratorAsync`, `ProjectWikiPluginOrchestrationAdapter` (42)

### ILogicalFlow\<TInput\>
```csharp
Task<OperationResult<LogicalFlowResult>> ExecuteAsync(LogicalFlowRequest<TInput> request, CancellationToken ct = default)
```
Implemented by: `ProjectDocumentationPipelineFlowAdapter` (42), `ProjectWikiOrchestrationFlow` (15)

### ILogicalUnit\<TInput, TOutput\>
```csharp
Task<OperationResult<LogicalUnitResult<TOutput>>> ExecuteAsync(LogicalUnitRequest<TInput> request, CancellationToken ct = default)
```
Implemented by: 6 Bootstrap classes in `42.ProjectWikiDomain/BootstrapOrchestrationUnits.cs`
Note: `ILogicalUnit` has **no** Train method — decision A-LM-02.

### Supporting records (LearningMachine family)
```csharp
record LearningBatch<TDomain>(string BatchId, string DomainTag, IReadOnlyList<LearningTrainingItem> TrainingItems, IReadOnlyList<string> SourceIds)
record LearningBatchResult(string BatchId, int RowsTrained, double AccuracyBefore, double AccuracyAfter, double RewardMargin, long CpuMs, long PeakRamMb, long ElapsedMs, IReadOnlyList<string> PromotedUnitIds)
record LearningEvaluationSet<TDomain>(string EvaluationId, string DomainTag, IReadOnlyList<LearningEvaluationItem> EvaluationItems)
record LearningEvaluationResult(string EvaluationId, int RowsEvaluated, double Accuracy, double RewardMargin, bool PassesGate, string GateNote)
record LearningMachineExport(string MachineId, string DomainTag, string Version, string CheckpointRef, string ManifestRef, double AccuracyAtExport, DateTimeOffset ExportedAtUtc)
```

### ILearnedDomainRecipient (00.Core — Logical/LearnedPromptDomainContracts.cs, 2026-11-16)

The contract of an admitted recipient of the learned topic choice. The contract has one method, because the
consumer of the connection needs exactly one thing from the recipient: to take its own orchestrator and
to call the real recipient through it.

```csharp
Task<OperationResult<ILogicalOrchestrator>> GetOrchestratorAsync(CancellationToken ct = default)
```

It is implemented by two adapters in 15.OrchestratorModel: `LearnedDomainMachineRecipient<TDomain>`
(from a real trainable machine) and `LearnedDomainOrchestratorRecipient` (from a real conductor of the
product that has no trainable machine of its own).
Consumed by: `LearnedPromptDomainDispatchFlow` (15).
The contract deliberately has no parameter for the subject domain: with one, recipients of different
subject domains could not be put into one composition. There is deliberately no delegate and no lambda in the contract
either: a seam on a delegate would let a fake answer in with one line.

### Supporting records (the learned topic choice — 00.Core, 2026-11-16)

```csharp
record LearnedPromptDomainRequest(string UserPrompt, string TaskInput, IReadOnlyDictionary<string, string> TaskMetadata)
enum LearnedDomainDecisionKind { NotLearned = 0, LearnedRouteSelected = 1 }
record LearnedDomainDecisionStatus(LearnedDomainDecisionKind Kind, string GroundingFlowRef, string PairFlowRef, string ChosenFlowRef)
record LearnedDomainHandoff(string RunId, string SourceCheckpointId, string PairId, string FlowRef, string TargetDomainTag, string TargetBindingId, LearnedDomainDecisionStatus Decision)
```
`LearnedPromptDomainRequest`: the user's wording chooses the topic, the content of the task goes
to the chosen handler. The record deliberately has no reference topic, no desired binding and no checkpoint
chosen by the caller.
`LearnedDomainHandoff.UnresolvedServerOwnedTarget` = `"unresolved-server-owned-target"` is the value
that the producer of the transition must put into both fields of the target: only the
server-side catalogue is entitled to choose the handler.
`LearnedDomainDecisionKind.NotLearned` is the zero value on purpose: a record that was not filled in
must not look like a permission to call the recipient.

---

## 21.AgentInfrastructure — `AgentInfrastructure.dll`

### ISessionStorage
```csharp
Task<OperationResult<bool>>               SaveAsync(string sessionId, AgentState state)
Task<OperationResult<AgentState>>         LoadAsync(string sessionId)
Task<OperationResult<IReadOnlyList<string>>> ListSessionsAsync()
```
Implemented by: `SessionStateStore` (21)
Consumed by: 22 (AgentOrchestrator), 14 (all services via BaseService), 15 (OrchestratorFacade)

### ICodeReader
```csharp
Task<OperationResult<string>>                    ReadFileAsync(string path)
Task<OperationResult<IReadOnlyList<string>>>     ListFilesAsync(string directory, string searchPattern)
```
Implemented by: `CodebaseIndexer` (21)
Consumed by: 14 (ProjectIndexer), 22 (RepoMapBuilder)

### ICodeWriter
```csharp
Task<OperationResult<bool>> WriteFileAsync(string path, string content)
```
Implemented by: `FileChangeApplier` (21)
Consumed by: 14 (DomainDatasetCache.FlushAsync, DomainModelRegistry)

### ILlmClient
```csharp
Task<OperationResult<LlmResponse>> SendAsync(
    IReadOnlyList<ConversationMessage> messageHistory,
    IReadOnlyList<ToolDefinition>? availableTools,
    CancellationToken cancellationToken)
```
Implemented by: (external adapter)
Consumed by: 21 (AgentLoop), 22 (ReactAgentLoop)

### IConfigurationProvider
```csharp
Task<OperationResult<Dictionary<string, object>>> ReadJsonAsync(string path)
Task<OperationResult<string>>                     ReadTextAsync(string path)
```
Implemented by: `ConfigurationLoader` (21)
Consumed by: 22 (RulesFileParser)

### SubPhaseRouterUnit / MultiSubPhaseRouterUnit
```csharp
// Implements ILogicalUnit<SubPhaseRouterSourceDocument, SubPhaseRoutingDecision>
// Implements ILogicalUnit<SubPhaseRouterSourceDocument, SubPhaseRoutingDecision[]>
```
Input: `SubPhaseRouterSourceDocument` with `DocumentTitle`, `DocumentType`, `CompiledText`, `CompiledPredicateIds`, and `SourcePath`.
Scoring contract: routing scores use only `DocumentTitle`, `DocumentType`, `CompiledText`, and `CompiledPredicateIds`; `SourcePath` is never part of token scoring, exact sub-phase mention scoring, or hybrid rank input.
Provenance contract: `SourcePath` is preserved only in `LogicalUnitResult.EvidenceIds` as `source_path_provenance:<path>` and warning evidence includes `source_path_used_for_scoring=false`.
Leakage warning: when path-only vocabulary points to a different sub-phase than path-free semantic evidence, warnings include `source_path_semantic_conflict:<path_sub_phase_id>-><semantic_sub_phase_id>`. This warning must not raise confidence or change the selected route.
Fallback consistency contract: when `MultiSubPhaseRouterUnit` delegates to a single router and that router returns a `PredictedSubPhaseId` absent from the active topology, the multi-router fails with error code `FALLBACK_SUBPHASE_ID_NOT_REGISTERED`. The error message includes the safe single-line missing id and says the single-router fallback id is not registered in the active topology. Unknown fallback ids must never be converted to the first registered sub-phase or to an empty successful route result.

### The reader of an interpretation correction bound to its source (2026-11-03)

(The row `S07` of the remainder queue: a correction of a claim must be read together with the historical
result.)

**What there was.** Interpretation corrections exist as a saved audit package
(`experiments-v2/_audits/2026-11-02-post107-audit/codex-claim-corrections.json`, the schema
`post107-claim-corrections-v1`, six corrections) and already carry the identification of their source:
the repository, the snapshot, the path, the fingerprint of the exact bytes and a pointer inside the document. But there was no READER
at all: in the whole tree this notion occurs only in data files, not one code file
has it, and the package itself says this about itself: every correction carries
`runtime_reader_implemented: false`, and the reading rule is written in words: compare the fingerprint and the
path of the source and the pointer inside the document, leave the raw value visible, the implementation of the
reader stays planned.

**What there is now.** The reader lives in `21.AgentInfrastructure/Core/ClaimCorrectionReader.cs`.

```csharp
public sealed record ClaimCorrectionSource(            // the identification of the source
    string Repository, string SourceCommit, string SourcePath,
    string SourceSha256, string JsonPointer);

public sealed class ClaimCorrection                    // the correction together with its source
{
    public static OperationResult<ClaimCorrection> Create(...);   // the only way to create it
    public ClaimCorrectionSource Source { get; }                  // the identification inside the correction
}

public sealed record ActualClaimSource(                // the actual source, without a claimed fingerprint
    string Repository, string SourceCommit, string SourcePath, string Content);

public static OperationResult<ClaimCorrectionReading> ClaimCorrectionReader.Read(
    ClaimCorrection correction, ActualClaimSource actualSource);

public static OperationResult<IReadOnlyList<ClaimCorrection>> ClaimCorrectionLoader.Load(
    string packageJson);
```

**The link is inseparable by construction and not by a check after the fact.** The identification of the source lies INSIDE the
correction; `Create` rejects an incomplete identification, therefore a correction without a source does not
arise at all; the reader has no argument that would accept the interpretation separately from the source, so there is
nothing with which to bring the correction and the source out of agreement. The loader of the package goes through the same single
check, therefore the hole does not come back from the other side.

**What exactly the reader checks.** The repository, then the path, then the snapshot: a mismatch of the snapshot
is called a VERSION CONFLICT (`CLAIM_CORRECTION_SOURCE_VERSION_CONFLICT`) and not a reason to quietly
apply the correction to another attempt. The fingerprint of the source is computed ANEW from the actual bytes;
the claimed fingerprint is not trusted. Then the pointer inside the document must be found. The refusal codes:
`CLAIM_CORRECTION_SOURCE_IDENTITY_REQUIRED`, `CLAIM_CORRECTION_REPOSITORY_MISMATCH`,
`CLAIM_CORRECTION_PATH_MISMATCH`, `CLAIM_CORRECTION_SOURCE_VERSION_CONFLICT`,
`CLAIM_CORRECTION_SOURCE_CONTENT_MISMATCH`, `CLAIM_CORRECTION_POINTER_NOT_FOUND`,
`CLAIM_CORRECTION_SOURCE_NOT_PARSABLE`, `CLAIM_CORRECTION_PACKAGE_NOT_PARSABLE`.

**The raw value and the interpretation lie separately.** `ClaimCorrectionReading` carries both the raw value
from the document itself at the pointer, and the authoritative interpretation of the audit, and the state of the interpretation.
One cannot be substituted for the other: these are different fields of one answer.

**What this does NOT do.** It does not connect the correction to a report builder: there is no such builder in the
tree, and the queue row itself calls it future work, therefore the correction does not yet reach the
human output by itself. It does not change the historical raw data and does not start training. It does not
check the provenance of the audit package itself: the fingerprint is computed for the source of the correction and not for the
package. The pointer is supported in the accepted form (parts separated by a slash, service characters as `~1` and
`~0`); choosing a line by its number is not supported, and this is stated directly.

Checks: `Tests/ExperimentFixes/ClaimCorrectionSourceBindingTests.cs`: another path, another snapshot,
changed content, a correction without a fingerprint and without a pointer, a package row without an identification,
an absent pointer, a lawful path with a visible raw value, and the agreement of the loader with the
reader.

---

## 22.AgentAlgorithms — `AgentAlgorithms.dll`

### ITaskDecomposer
```csharp
OperationResult<IReadOnlyList<SubTask>> Decompose(string taskDescription)
```
Implemented by: `ComplexTaskDecomposer`, `NgramTaskDecomposer`, `RoleBasedTaskDecomposer` (22)
Consumed by: 15 (EpisodeDecomposer)

### IAgentMessageBus
```csharp
Task<OperationResult<string>> AssignTaskAsync(string subAgentName, string task)
```
Implemented by: `AgentOrchestrator` (22)
Consumed by: 15 (AgentLauncher)

### ITokenBudgetCalculator
```csharp
int Estimate(string content, ContentType type)
```
Implemented by: `AstTokenBudgetCalculator` (22)
Consumed by: 22 (ContextWindowManager), 21 (TokenCounter)

### ICodeIndex
```csharp
void IndexFile(string fileId, string csharpSource)
IReadOnlyList<(string FileId, double Score)> Search(CodeQuery query, int topK)
```
Implemented by: `AstPackedContextBuilder` (22)
Consumed by: 22 (AstRelevanceRanker, ContextWindowManager)

### ISkillFilter
```csharp
Task<OperationResult<IReadOnlyList<TextChunk>>> FilterAsync(
    IReadOnlyList<TextChunk> skillCandidates,
    string taskDescription,
    int topK = 5,
    double confidenceThreshold = 0.40)
```
Implemented by: `KnnSkillFilter` (22)
Consumed by: 22 (AgentPipeline), 21 (AgentLoop skill selection)

### ILlmGateway
```csharp
Task<OperationResult<string>> SendAsync(
    IReadOnlyList<ConversationMessage> history,
    CancellationToken cancellationToken = default)
```
Implemented by: adapter wrapping ILlmClient
Consumed by: 22 (ReactAgentLoop, LlmJudge)

### ISymbolGraphProvider
```csharp
Task<OperationResult<List<Dictionary<string, object>>>> GetAllSymbolsAsync()
Task<OperationResult<List<Dictionary<string, object>>>> GetReferencedByAsync(string symbolId)
```
Implemented by: `RepoMapBuilder` (22) via 07.GraphEngine
Consumed by: 22 (AstRelevanceRanker)

### ISemanticSearchProvider
```csharp
Task<OperationResult<List<(string ChunkId, double Score)>>> SearchAsync(string query, int topK)
```
Implemented by: adapter over 06.VectorSearch / 08.GraphRag
Consumed by: 22 (SemanticRanker, ContextCompactor)

### DependencyGraph (class, not interface — reused directly)
```csharp
// Declared in 22.AgentAlgorithms/MultiAgent/DependencyGraph.cs
void AddTask(SubTask task)
IReadOnlyList<IReadOnlyList<SubTask>> GetSortedLevels()
```
Reused by: 15 (OrchestratorFacade), 29 (Planning/DependencyGraph.cs — local copy from E35)

### SkillRetriever + the learned signal of the skill route (classes, not interfaces)
```csharp
// Declared in 22.AgentAlgorithms/Skills/SkillRetriever.cs
(IReadOnlyList<SkillTriggerLibrary.SkillTrigger> Skills, bool IsFallback) Retrieve(
    string taskDescription,
    int? expectedCategory = null,
    LearnedSkillRouteSignal? learnedSignal = null,
    SkillRouteConfiguration? routeConfiguration = null)
double ScoreForKnn(string taskDescription, string skillCondition)

// Declared in 22.AgentAlgorithms/Skills/LearnedSkillRouteSignal.cs
sealed record LearnedSkillRouteSignal(string SkillId, double Score, string ModelId, string DomainId)
sealed record SkillRouteConfiguration(string ModelId, string DomainId)
OperationResult<LearnedSkillRouteSignal?> LearnedSkillRouteSignalBinder.Bind(
    LearnedSkillRouteSignal? signal,
    SkillRouteConfiguration? configuration)

// Declared in 22.AgentAlgorithms/Skills/LearnedSkillRouteConsumer.cs
LearnedSkillRouteSelection LearnedSkillRouteConsumer.Select(
    SkillRetriever retriever,
    string taskDescription,
    IReadOnlyDictionary<string, object>? metadata,
    int? expectedCategory = null)
sealed record LearnedSkillRouteSelection(
    IReadOnlyList<SkillTriggerLibrary.SkillTrigger> Skills,
    bool IsFallback,
    bool LearnedSignalApplied,
    string RefusalCode)
```
What this is in human terms. The choice of a skill rests on a deterministic basic
ground: the Jaccard measure of word features and the threshold 0.40. The learned authority over the
route is carried by a separate trained unit of a permitted level,
`ILogicalUnit<TInput,TOutput>` (a trained memory of nearest neighbours
`KnnLogicalUnit`). Its answer comes into the choice as a typed signal and
becomes an ADDEND to the basic measure: the ranking key of the named skill equals
`the basic Jaccard measure + the learned score`, and it is this key that goes through the sorting and the
threshold. The threshold 0.40, the mandatory skills and the cut to five items have not been changed.

The boundaries of the contract. The signal is lawful only for an existing skill of the catalogue and
only for the chosen model with the subject topic; the score must be a finite
number in the segment [0,1]. An absent or zero signal keeps the former
behaviour completely. The binding to the chosen configuration is performed BEFORE the list
of skills is returned: an ordinary consumer receives a typed refusal and FORMATS
it (`RefusalCode`), while a direct call of `Retrieve` with an incorrect signal receives
`ArgumentException`, and for an unfit score `ArgumentOutOfRangeException`.

What is NOT proven. The full catalogue of 48 skills and the rollback compatibility for this
bridge have not been accepted yet, therefore switching the bridge on in the default node of the product
is forbidden: by default there is no learned signal in the request data and the path does not
change. There is so far no saving and no cold restoration of the trained state for this
route in the product.

Consumed by: 21 (`AdaptiveLogicalOrchestrator.ExecuteBindingAsync` under the flag
`UseSkillRetriever`), 35 (`E38SkillRetriever`)

---

## 29.SemanticCompiler — `SemanticCompiler.dll`

### ISemanticCompiler29
```csharp
OperationResult<PipelineOutput> Compile(PipelineInput input)
```
Implemented by: `SemanticCompilerPipeline` (29)
Consumed by: 14 (ProjectIndexer), 15 (EpisodeClassifier)
Alias required: `using SC29 = SemanticCompiler29;` to avoid OperationResult ambiguity

### IStackDetector29
```csharp
string Detect(string rawText)   // returns "csharp" | "typescript" | "python" | "unknown"
```
Implemented by: `StackDetector` (29/Routing)
Note: must run BEFORE normalization — E20 Critical Rule A

### IRouteClassifier29
```csharp
Domain Classify(string[] tokens)
```
Implemented by: `RouteClassifier` (29/Routing)
Domain enum values: `BUG, PLAN, ARCH, REFACTOR, CODE_Q`

### ISemanticNormalizer29
```csharp
string[] Normalize(string text)
```
Implemented by: `SemanticNormalizer` (29/Compression)
E15: +9.7% accuracy improvement

### IFamilyCollapser29
```csharp
string[] Collapse(string[] tokens)
```
Implemented by: `FamilyCollapser` (29/Compression)
E16: +8.4% accuracy improvement

### ILogicExtractor29
```csharp
string[] Extract(string[] tokens)
```
Implemented by: `LogicExtractor` (29/Compression)
E17: +97% predicate density improvement

---

## 15.OrchestratorModel — `OrchestratorModel.dll`

### ITemplateBeautifier
```csharp
OperationResult<string> Beautify(string text)
```
Implemented by: `TemplateBeautifierAdapter` (15/Adapters) — wraps `SC29.TemplateBeautifier`
Consumed by: `ResultMerger` (15)
Error code on miss: `TEMPLATE_NOT_FOUND` — caller falls back to raw text

### ProjectWikiOrchestrationFlow
```csharp
// Implements ILogicalFlow<string>; FlowId = ScenarioId = "project-wiki-orchestration-flow"
// Registered in LogicalOrchestratorAssistant.CreateDefault()
Task<OperationResult<LogicalFlowResult>> ExecuteAsync(LogicalFlowRequest<string> request, CancellationToken ct = default)
```
Input: user prompt string; metadata keys: `active_repo_path`, `linked_repo_paths` (CSV), `user_facing_entrypoint`
Output: `LogicalFlowResult` with `FinalHumanResult` = verified wiki answer; `OverallVerdict` = `"ORCHESTRATED"` or `"NEEDS_MORE_EVIDENCE"`
Returns `BLOCKED_MISSING_PROJECT_ROOT` verdict when `active_repo_path` is absent from metadata.

### Connecting the learned topic choice to the real recipients (15.OrchestratorModel, 2026-11-16)

Three connections of one and the same learned topic choice: the orchestration recipient, the translation
recipient and the Wiki recipient. The topic is chosen only by the restored learned memory of the
selector and only from the user's wording; the catalogue answers which handler is admitted for the
route reference already learned.

#### LearnedDomainMachineRecipient\<TDomain\>
```csharp
// Implements ILearnedDomainRecipient. The constructor is private: only the named assembly.
static OperationResult<ILearnedDomainRecipient> Create(ILearningMachine<TDomain> machine)
Task<OperationResult<ILogicalOrchestrator>> GetOrchestratorAsync(CancellationToken ct = default)
const string MachineRequiredErrorCode = "LEARNED_DOMAIN_RECIPIENT_MACHINE_REQUIRED"
```
Input: a real trainable machine of any subject domain. Output: its own orchestrator, without
changes. It is used by the orchestration recipient (`OrchestrationPlanMachine`, 42) and the translation recipient
(`TranslationMachine`, 27). It holds no answer of its own and does not read the request.

#### LearnedDomainOrchestratorRecipient
```csharp
// Implements ILearnedDomainRecipient. The constructor is private: only the named assembly.
static OperationResult<ILearnedDomainRecipient> Create(ILogicalOrchestrator orchestrator)
Task<OperationResult<ILogicalOrchestrator>> GetOrchestratorAsync(CancellationToken ct = default)
const string OrchestratorRequiredErrorCode = "LEARNED_DOMAIN_RECIPIENT_ORCHESTRATOR_REQUIRED"
```
Input: an already created real conductor of the product. It is needed for a recipient that has no trainable
machine of its own: the only trainable machine on the Wiki side is the machine of the orchestration plan, that is,
the recipient of the first connection. It is used by the Wiki recipient
(`ProjectLocalWikiOrchestrator`, 42). It holds no answer of its own, does not read the request and decides nothing.

#### LearnedDomainTargetCatalog
```csharp
record LearnedDomainTarget(string DomainTag, string BindingId)

// Three named factories; the former ones do not change when a new topic is added.
static LearnedDomainTargetCatalog CreateFirstConnection()                              // 1 row
static LearnedDomainTargetCatalog CreateOrchestrationAndTranslationConnection()        // 2 rows
static LearnedDomainTargetCatalog CreateOrchestrationTranslationAndWikiConnection()    // 3 rows
int Count { get; }
OperationResult<LearnedDomainTarget> Resolve(string flowRef)
const string FlowRefNotBoundErrorCode = "LEARNED_DOMAIN_FLOW_REF_NOT_IN_CATALOG"
const string FlowRefRequiredErrorCode = "LEARNED_DOMAIN_FLOW_REF_REQUIRED"
```
The bindings of the catalogue (the values are verbatim from the table of section 3 of the transfer card):

| Learned route reference | Topic | Binding |
|---|---|---|
| `TOPIC-ORCHESTRATION` | `orchestration` | `fbe-orchestration-ret-v1` |
| `TOPIC-TRANSLATION` | `translation` | `fbe-translation-v1` |
| `TOPIC-WIKI` | `project-wiki` | `fbe-wiki-wt-v1` |

`Resolve` searches strictly by the route reference already learned and strictly by a full string match.
The catalogue reads the user's wording and the content of the task nowhere: otherwise the topic would be chosen by the
catalogue and not by the memory.

#### LearnedPromptDomainDispatchFlow
```csharp
// Implements ILogicalFlow<LogicalOrchestratorRequest>; FlowId = "learned-prompt-domain-dispatch-flow";
// ScenarioId = "learned-prompt-domain-dispatch": this is the container scenario and NOT the target topic.
record LearnedDomainRecipientRegistration(string BindingId, string DomainTag, LearnedDomainPayloadContract AcceptedPayloadContract, ILearnedDomainRecipient Recipient)
enum LearnedDomainPayloadContract { PlainTaskText = 1 }

static OperationResult<LearnedPromptDomainDispatchFlow> Create(OrchestrationPlanMachine selector, LearnedDomainTargetCatalog catalog, IReadOnlyList<LearnedDomainRecipientRegistration> recipients)
Task<OperationResult<LogicalFlowResult>> ExecuteAsync(LogicalFlowRequest<LogicalOrchestratorRequest> request, CancellationToken ct = default)
Task<OperationResult<LogicalFlowResult>> DispatchHandoffAsync(LearnedDomainHandoff handoff, LearnedPromptDomainRequest payload, string runId, CancellationToken ct = default)
```
The key of the typed payload in the additional data of the request:
`PayloadMetadataKey` = `"learned_domain_payload"`. The trace mark about how the scenario was chosen:
`ScenarioSelectionModeMetadataKey` = `"scenario_selection_mode"`, the mandatory value
`ScenarioSelectionModeValue` = `"learned-topic"`.
The trace numbers of the answer: `learned_domain_flow_ref`, `learned_domain_domain_tag`,
`learned_domain_binding_id`, `learned_domain_pair_id`, `learned_domain_source_checkpoint_id`,
`learned_domain_delivered_task_input`, `learned_domain_recipient_verdict`,
`learned_domain_recipient_flow_id`. The verdict of success: `LEARNED_DOMAIN_RECIPIENT_ANSWERED`.

Nine comparisons stand BEFORE the only call of the recipient; if any comparison does not match, the recipient
is not called even once, and the refusal comes with a named code:

| Comparison | Refusal code |
|---|---|
| the decision is learned and chosen | `LEARNED_DOMAIN_ROUTE_NOT_LEARNED` |
| the three route references match each other | `LEARNED_DOMAIN_ROUTE_REFERENCE_DISAGREEMENT` |
| the topic and the binding of the target came undecided | `LEARNED_DOMAIN_TARGET_MUST_ARRIVE_UNRESOLVED` |
| the checkpoint matches the one accepted into the composition | `LEARNED_DOMAIN_SOURCE_CHECKPOINT_MISMATCH` |
| the catalogue binds the learned route reference | `LEARNED_DOMAIN_FLOW_REF_NOT_IN_CATALOG` |
| there is an admitted recipient for the binding from the catalogue | `LEARNED_DOMAIN_RECIPIENT_NOT_BOUND` |
| the topic of the recipient matches the topic of the catalogue | `LEARNED_DOMAIN_RECIPIENT_DOMAIN_TAG_MISMATCH` |
| the content of the task fits the contract of the handler | `LEARNED_DOMAIN_PAYLOAD_CONTRACT_MISMATCH` |
| the caller did not set a server trace key | `LEARNED_DOMAIN_SERVER_OWNED_METADATA_FROM_CALLER` |

Ownership of the server trace data. Five data keys that the recipient sees next to the
content of the task are filled only by the server: `learned_domain_flow_ref` and `learned_domain_pair_id`
are brought by the learned decision of the memory, `learned_domain_binding_id` and `learned_domain_domain_tag`
are chosen by the catalogue, `learned_domain_source_checkpoint_id` is captured by the composition when it is assembled. The same list
is open in the product for reading as `LearnedPromptDomainDispatchFlow.ServerOwnedMetadataKeys`, so that
consumers and checks read the boundary of ownership from the product and do not retype it as literals.

The boundary is held by two layers. The first layer: if the additional data of the caller's task
contain any of these five keys verbatim, the ninth comparison refuses with a named code BEFORE the
only call of the recipient, and the refusal message names the key itself. The comparison is narrow: it catches
only a verbatim match, therefore harmless task data (`source_language`,
`target_language`, `topic_domain` and even a similar name like `learned_domain_binding_id_note`)
pass without changes. The second layer: when the dictionary of the recipient's data is assembled, the caller's data
are copied first, and the server keys are written last, on top of them. The second layer holds the
boundary also in the case that the first comparison is ever weakened or moved.

The answer of the container carries the recipient's own data. The answer of the consumer is assembled in the same order of two layers.
The first layer: the native trace numbers of the recipient (`LogicalOrchestratorResult`
→ `FlowResult.Metrics`) are carried into `Metrics` of the container's answer as they are, without interpretation and without
renaming; `EvidenceIds` of the answer is the recipient's own evidence pointer
(`FlowResult.EvidenceIds`), and an empty array stays only when the recipient itself has no
evidence. The second layer: the eight container trace keys (five server route keys plus
`learned_domain_delivered_task_input`, `learned_domain_recipient_verdict`,
`learned_domain_recipient_flow_id`) are written last, on top of the recipient's layer, therefore when
names coincide the answer holds the server/container value, and the recipient's key of the same name does not
replace it. Thanks to this the caller receives the evidence pointer of the Wiki recipient and the
translation `direction`, `topic_domain`, `state_version`, which the existing correction receipt
reads; before this the wrapper assembled the trace numbers from zero and passed an empty list of evidence, and this
native information was lost at the boundary, although the text of the recipient's answer was kept.

The other refusal codes of this consumer: `LEARNED_DOMAIN_SELECTOR_REQUIRED`,
`LEARNED_DOMAIN_CATALOG_REQUIRED`, `LEARNED_DOMAIN_RECIPIENTS_REQUIRED`,
`LEARNED_DOMAIN_REQUEST_REQUIRED`, `LEARNED_DOMAIN_PAYLOAD_MISSING`,
`LEARNED_DOMAIN_PAYLOAD_PROMPT_TRANSPORT_MISMATCH`,
`LEARNED_DOMAIN_SCENARIO_SELECTION_MODE_MISMATCH`, `LEARNED_DOMAIN_HANDOFF_MISSING`,
`LEARNED_DOMAIN_RECIPIENT_RESULT_REQUIRED`, `CANCELLED`.

#### The assistant's entry point for these connections (LogicalOrchestratorAssistant)
```csharp
static OperationResult<LogicalOrchestratorAssistant> CreateWithLearnedDomainDispatch(ISessionStorage storage, OrchestrationPlanMachine acceptedSelector, LearnedDomainTargetCatalog catalog, IReadOnlyList<LearnedDomainRecipientRegistration> recipients)
Task<OperationResult<LogicalAssistantRunResult>> RunAsync(LearnedPromptDomainRequest request, CancellationToken ct = default)
```
A new named factory of the composition and a new entry point; the former default composition, the historical
constructor and the former entry point do not change their behaviour. The caller sets neither a scenario nor a topic.

The rest of the public surface of the same type for the receipt of a shown answer (added together with the
confirmation of a corrected answer):
```csharp
string? SharedDispatcherConfirmationDeliveryId { get; }
TranslationOrdinaryConfirmationApplication SharedDispatcherConfirmation { get; }
Task<OperationResult<TranslationOrdinaryFlowDeliveryOutcome>> ConfirmShownTranslationAnswerAsync(TranslationMachine machine, string deliveryId, TranslationOrdinaryConfirmation confirmation, string lessonId, CancellationToken ct = default)
```
What this gives a human. An ordinary run of the entry point, after one translation has been shown, itself gives the receipt
of this answer to the existing owner of confirmation, and the owner's property gives the same
handler outside: a second owner is not created. The confirmation method is exactly the product
caller: before it, the confirmation of a corrected answer was called ONLY by test files, therefore
a human's corrected answer did not become a lesson on any ordinary request.

The calling side names the output: by an opaque identifier that it received when the answer was
shown. The property of the identifier stores the LAST output and is overwritten on every showing, therefore
it does not serve as a source of addressing: one entry point can show several translations, and it is not
necessarily the last one that is confirmed. A sent identifier does not allow forgery: the owner looks for the receipt in ITS OWN
catalogue of outputs, then compares the presented machine by instance identity and only after that assembles the
training pair, and it takes the request and the rejected answer from the fields of the receipt found and not from the
text that was sent.

The refusal codes that the calling side sees on this path belong to the owner of confirmation:
`ORDINARY_CONFIRMATION_MACHINE_REQUIRED`, `ORDINARY_CONFIRMATION_DELIVERY_ID_REQUIRED`,
`ORDINARY_CONFIRMATION_DELIVERY_ID_IS_UNKNOWN`,
`ORDINARY_CONFIRMATION_RECEIVER_IS_NOT_THE_ISSUING_MACHINE`, `ORDINARY_CONFIRMATION_REQUIRED`,
`ORDINARY_CONFIRMATION_ANSWER_REQUIRED`, `ORDINARY_CONFIRMATION_REQUIRED_MARKERS_REQUIRED`,
`ORDINARY_CONFIRMATION_PAIR_PRODUCER_REFUSED`. This method adds no refusal code of its own: the decision
belongs to the owner, because only the owner has the catalogue of outputs.
A clarification of the previous sentence: this method really sets no refusal code of its own, but it returns the result of the delivery
layer (`15.OrchestratorModel/Logical/TranslationCorrectionDeliveryFromOrdinaryFlow.cs`)
WITHOUT rewriting it, therefore this layer's own codes reach the calling side
on a par with the eight codes above. In fact two of them reach it: `ORDINARY_FLOW_SHOWN_ANSWER_NEEDS_NO_CORRECTION`
means that the product checker did not find a single missing feature in the shown answer, that is,
there is nothing to correct and no record was made; `ORDINARY_FLOW_EXAMINER_REFUSED` means that the checker did not give
a decision at all (an empty request or an empty shown answer of the receipt), and its own refusal code
is carried as text into the reason. The other three, `ORDINARY_FLOW_ISSUED_RECEIPT_REQUIRED`,
`ORDINARY_FLOW_REQUIRED_MARKERS_REQUIRED`, `ORDINARY_FLOW_RECORD_REQUIRED`, are unreachable on THIS path:
the owner cuts off the same cases earlier with its own codes, and only someone who calls the
delivery layer directly sees them. Where to look for the description: the prefix `ORDINARY_CONFIRMATION_` is the owner of
confirmation, the prefix `ORDINARY_FLOW_` is the delivery layer; the codes of the place of intake
(`27.TranslationDomain/TranslationOrdinaryFlowCorrectionIntake.cs`) pass without rewriting too.

---

### The boundary of an answer does not split a character (2026-11-03)

Owners: `09.Inference/TextGenerator.cs` (the owner of the byte state of the answer) and
`01.Tokenizer/BpeTokenizer.cs` (access to the bytes before they are turned into a string).

The defect proven from the code. The output stopped based on the NUMBER OF TOKENS, the condition
`if (nextToken == eosToken || generated.Count == maxNewTokens) break;`. The vocabulary of the
tokenizer is a byte one (256 single-byte entries), therefore one Russian letter
takes two tokens and a composite character four, and the length limit could fall on the
middle of a character. Then the bytes were turned into a string in one call, and the
unfinished character became a replacement character: the answer was torn in the middle of a character
quietly, without a refusal.

```csharp
byte[] BpeTokenizer.DecodeToBytes(List<int> tokens)   // the bytes before they are turned into a string
record TextGenerationReceipt(..., int HeldBackByteCount = 0)
```

The repair is structural: only the initial piece of bytes that consists wholly of
finished characters goes into the text. The first byte of a character says how many bytes the
character takes; if fewer are actually left, the boundary is put before this
character. This is neither catching exceptions nor putting a replacement character: catching
masks, and a replacement character is exactly the former trouble.

The shortening is not quiet: the number of dropped bytes is named in `HeldBackByteCount`.
The field stands last and has a default value, therefore the former callers and the
former assemblies of the record work without edits.

**What this does NOT cure.** The boundary holds ONE character of the encoding. A composite sign of
several characters (a letter with a separate accent mark, a flag of two country
indicators, a chain with a zero-width joiner, a variation mark) can still
be split, because every character of it is lawful and finished by itself. This is a separate
class of cases and separate work: it needs rules for splitting into visible signs and not a
check of bytes. Surrogate pairs do not arise here: they are a way of writing UTF-16, while
at the boundary of the answer the work goes with UTF-8 bytes.

Acceptance: `Tests/ExperimentFixes/TextGeneratorUtf8BoundaryTests.cs`: the boundary
inside a character (the answer is whole, the tail is named by a number); an answer made wholly of finished
characters (a positive control, green before and after); a limit smaller than one
character (an empty text, a named tail, the former stop reason, without an
exception). The checks go along the real reading path: only the source of
numbers is substituted.

---

### Admission of a whole character BEFORE the token is chosen (2026-11-09)

Owner: `09.Inference/Utf8AnswerAdmission.cs` (the snapshot "number → bytes", the state of the
bytes of the answer, the count of the price) and `09.Inference/TextGenerator.cs::GenerateCore` (the selection
of candidates, the repeated check of the chosen number).

How this differs from the boundary of the answer above. The boundary acts AFTER generation:
it throws away the unfinished tail of an already ready string of bytes. Admission acts
BEFORE the choice: unfit continuations get minus infinity in the copy of the logits that belongs to the
generator, therefore a torn character cannot be chosen at all.
The cutting of the tail is kept as a second, independent protection.

```csharp
// The entry point on request. The former signatures did not change; the path without admission is byte for byte the former one.
string TextGenerator.GenerateWithWholeCharacterAdmission(
    string prompt, int maxNewTokens, float temperature, int topK, float topP,
    int seed, CancellationToken cancellationToken)

TextGenerationReceipt TextGenerator.GenerateDetailedWithWholeCharacterAdmission(
    string prompt, int maxNewTokens, float temperature, int topK, float topP,
    int seed, int? verifiedEosToken, CancellationToken cancellationToken)
```

The rule of admission goes by the ACTUAL bytes of the encoding, one for all candidates:

1. **An unknown number** is unfit by the criterion of the range of known numbers and
   NOT by the number of bytes. This difference is essential: `DecodeToBytes` gives
   zero bytes for an unknown number silently, therefore by the number of bytes it would look
   like "adds nothing", that is, safe, and the answer would be lost without a trace.
2. **The chain of bytes** must be a lawful UTF-8 record. The narrowings of the
   ranges are checked too: overlong records (`0xC0`, `0xC1`, the second byte after `0xE0`,
   `0xF0`), the area of surrogates (after `0xED`) and the upper limit of Unicode
   (after `0xF4`).
3. **The remainder of the budget.** An unfinished prefix is admissible only while there is still a
   possibility to finish the character: no more missing bytes than the steps that are
   left. This rule GENERALIZES the rule of the last step (on it the remainder equals
   zero, so a finished form is required). The rule of the last step alone is not
   enough, and this was measured: without the rule of the remainder a generation
   twelve tokens long failed with the code of absent candidates, because a
   three-byte sign was begun when one step was left before the end of the answer.
4. **The end-of-answer mark** is set by the CALLER (`verifiedEosToken`); the vocabulary does not have one
   at all (`BpeTokenizer.EosToken => null`). On it a finished form is required,
   however many steps are left in reserve, because right after it the output
   stops. It becomes inadmissible not because it is an end mark but
   because on it the answer would stay unfinished.

The refusals are typed and distinguishable by reason; the form of a refusal is a throw with a code, as for
the other impossible states of this file (there is no operation result envelope in the
assembly `09.Inference`, and introducing one for the sake of this repair is separate work):

```text
TEXT_GENERATOR_UTF8_ADMISSION_IDENTIFIER_UNKNOWN   // a number outside the vocabulary was chosen
TEXT_GENERATOR_UTF8_ADMISSION_SEQUENCE_INVALID     // the chosen number tears a character
TEXT_GENERATOR_UTF8_ADMISSION_NO_CANDIDATE         // there are no fit candidates (before the draw)
TEXT_GENERATOR_UTF8_ADMISSION_VOCABULARY_EMPTY     // the vocabulary is empty
```

Keeping the behaviour and the price. There are no extra passes of the model; the walk over the vocabulary does not
call the random number generator; the sampler is called once per
step, as before, therefore the number of draws did not change. The snapshot of the vocabulary
is built ONCE per generation. If the mask excluded nothing, the sampler
receives the very same vector object and not a copy. The diagnostics of the first step
keep the ORIGINAL numbers from before masking; the check that the numbers are finite stays before
minus infinity appears.

**Switching it on by default has NOT been done**: the entry point is only on request. The reason is named by a
number: the neighbouring green contract `TextGeneratorUtf8BoundaryTests` requires that
a length limit that falls inside a character should honestly give a shorter text and
`HeldBackByteCount = 1`; with admission a leading byte cannot be chosen on the last step,
and this contract would become unreachable. At the same time its expectation is RIGHT: it
checks the second protection, the boundary of the answer, and reaches it by a test
sampler that deliberately does not respect the mask. Therefore a wide switch-on is a
separate decision of the owner of the project and not a consequence of this repair.

Acceptance: `Tests/ExperimentFixes/GeneratorAdmitsWholeCharactersBeforeTheSamplerTests.cs`:
one deciding check for each of the four rules and for each of the four
checks of behaviour (ordinary generation, unknown numbers, finiteness, price),
plus pinning the byte-for-byte invariability of the path without admission. The former acceptance
`AnswerReadingRejectsIncompleteCharacterIdentifiersTests` has been moved to the entry point with
admission; its two formerly red cases became green.

## 18.CapabilityTraining — `CapabilityTraining.dll` (opt-in KNN candidate ranking)

Transfer of experiment KNN-DOMAIN-PRINCIPLES-01 (KDP01). Declared in
`18.CapabilityTraining/KnnCandidatePrinciples.cs`. The ranking reorders candidates that
`TransformerEmbeddingKnnLogicalUnit<TOutput>` already retrieved from its learned memory. It never
adds a candidate and never writes an answer: the answer stays the stored Output of the selected
training example. The whole feature is opt-in — without a catalogue the unit behaves exactly as
before the transfer.

### IKnnCandidatePrinciple
```csharp
KnnCandidatePrincipleDescriptor Descriptor { get; }   // Id, Version, Profile, Scope, Weight
KnnPrincipleScore Evaluate(KnnPrincipleQuery query, KnnPrincipleCandidate candidate);
// Query:     (Profile, Text)                 — the caller text only
// Candidate: (ExampleId, Text)               — the stored input text; the stored answer is NOT passed
// Score:     (Applicable, Value, Reason)     — Value is clamped to [-1, +1]; "not applicable" is 0, not a pass
```

### The check of the independence of training material BEFORE training

(2026-11-02, a transfer of honesty in checking the material from the hundred and twelfth experiment.)

Why this is needed. To say honestly "the model can generalize", the exam
rows must not occur in training, neither with the same bytes nor under a new
name. Only someone who sees the ACTUAL material and a
separate frozen source can check this.

Owners: `18.CapabilityTraining/CapabilityEvaluationMaterial.cs` (the contract),
`18.CapabilityTraining/CapabilityMaterialLineageGuard.cs` (the guard), the edit of
`DefaultLogicalCapabilityTrainer`.

```csharp
OperationResult<CapabilityMaterialAdmissionReceipt> ValidateBeforeLearning(
    CapabilityEvaluationMaterial material,
    IReadOnlyList<CapabilityActualMaterialRow> actualOwnedRows);

OperationResult<IReadOnlyList<CapabilityActualMaterialRow>> SelectTrainingRows(
    CapabilityEvaluationMaterial material,
    IReadOnlyList<CapabilityActualMaterialRow> actualOwnedRows);
```

**Where the check stands.** In `DefaultLogicalCapabilityTrainer.TrainAndRegisterCoreAsync`,
before the training stack is assembled and before preference training is performed. Putting it at the
building of the corpus of nearest neighbours would be too late: by that moment the promise "an error of the material
is rejected BEFORE training" would no longer be true.

**Where the material comes from.** Only from the trusted preparer
`ICapabilityEvaluationMaterialProvider`, set by a separate optional
parameter of the trainer's constructor. Not from the fields of the user's request and not from
domain labels: otherwise the check could be passed simply by declaring the needed
values. Hiding the family of origin in domain labels is forbidden. The uniqueness of the
name of an example does NOT prove the independence of families.

**Two defects of the experiment's checker that were NOT transferred.** The experiment's
checker (`experiments-v2/RP01-MICRO/P11201/src/MaterialLedgerVerifier.cs`)
looked for a match on the PRESENTED fields of the fingerprint (lines 61 and 64) without
recomputing them from the content, and in an ambiguous case took the first record (lines
37 and 42). Here the fingerprint is always computed from the actual bytes and compared with the
presented one, and an ambiguous origin gives a typed refusal.

Refusal codes: `CAPABILITY_MATERIAL_PRESENTED_DIGEST_MISMATCH`,
`CAPABILITY_MATERIAL_AMBIGUOUS_CONTENT_LINEAGE`,
`CAPABILITY_MATERIAL_CONTENT_NOT_IN_SOURCE`,
`CAPABILITY_MATERIAL_LINEAGE_CONTRADICTS_CONTENT`,
`CAPABILITY_MATERIAL_FORBIDDEN_CONTENT_OVERLAP`,
`CAPABILITY_MATERIAL_FORBIDDEN_FAMILY_OVERLAP`,
`CAPABILITY_MATERIAL_DUPLICATE_SOURCE_ROW`, plus the codes of an absent input.

### The trainer receives exactly the checked material (2026-11-03)

(The second half of the same audit finding: a check without a link to consumption stays a
formality.)

**What was wrong.** The check looked at the rows of the preparer, while training
consumed its own sets. Nothing linked them: the admission receipt was read nowhere, and the
selection of admitted training rows (`SelectTrainingRows`) had not a single
product call. One copy could be checked while another was used for training.

**What there is now.** The material comes into training in a single carrier,
`CapabilityMaterialLineageGuard.AdmittedTrainingMaterial`. The constructor is private,
there is one factory, and it itself decides whether to ask the preparer, therefore there is nothing in the assembly with which to build a carrier
past the check.

```csharp
public static OperationResult<AdmittedTrainingMaterial> Admit(
    ICapabilityEvaluationMaterialProvider? provider, string runId, string domainTag,
    IReadOnlyList<LogicalDpoPreferenceExample> preferences, string combinedTrainingText,
    IReadOnlyList<GeneratedCapabilityKnnExample>? retrievalCorpusExamples = null)

public CapabilityMaterialAdmissionReceipt? Receipt { get; }   // null = there was no evaluation
public string EvaluationNote { get; }                         // ADMITTED_WITH_LINEAGE | NOT_EVALUATED_NO_LINEAGE
public string CombinedTrainingText { get; }                   // a diagnostic read without comparison
public int PreferenceRowCount { get; }
public int RetrievalCorpusRowCount { get; }

// Comparing reads: before returning they recompute the identity fingerprint of what the
// carrier owns and compare it with the fingerprint recorded at admission.
public OperationResult<LogicalDpoPreferenceExample[]> ReadPreferencesForLearner()
public OperationResult<string> ReadCombinedTrainingTextForLearner()
public OperationResult<IReadOnlyList<GeneratedCapabilityKnnExample>> ReadRetrievalCorpusForLearner()
```

**Ownership of mutable vectors.** The training vector of a pair lies in the record as an ordinary
mutable array, therefore a copy of the array of RECORDS gave out the very same vector
object: the caller changed a number in the vector after admission, and training received other
numbers. Now the vector is copied both at admission and at every return, and the former
`CopyPreferencesForOptimizer` has been replaced by the comparing `ReadPreferencesForLearner`.

**Taking the possibility away and not checking after the fact.** `BuildTeachingStack` and
`ExecuteDpoTeachingAsync` now accept ONLY this carrier: they no longer have an argument with a raw
string of training text or an argument with a raw set of pairs. Admission stands
before any `AcquireMutationPermit`, therefore a refusal of the material rolls nothing back.

**Three sets that training consumes, and the decision on each.**

| Set | Where it goes | Decision |
|---|---|---|
| preference pairs | preference training | goes through admission in the carrier |
| the common training text | assembling the training stack and the vocabulary | goes through admission in the carrier |
| the corpus of nearest neighbours | `BuildKnnTrainingCorpus` | goes through admission in the carrier |

**The search corpus has entered admission.** Before, it was assembled much later, already after preference
training, directly from replay snapshots and branch plans that
admission did not see at all: an exam row in the corpus was caught by nothing. Now the
ordered rows of the corpus are assembled BEFORE the first permission to change anything
(`BuildOrderedRetrievalCorpusExamples`), enter admission and are read by the search trainer
only from the carrier: `BuildKnnTrainingCorpus` accepts the carrier and nothing else.
The bytes of the corpus did not change in the process: the rows stayed a pure function of the same two
inputs in the same order, therefore the manifest and the fingerprint `corpus-v1` are the former ones, and the semantics
of the projector itself did not change.

**What is proven about the link and what is not.** BOTH halves are proven. The negative one: what
is trained on has no content of the held-out rows of the frozen source, neither by exact
bytes nor by normalized text when the policy orders a comparison that way too. The needles are taken
from the FROZEN source and not from the rows presented by the preparer: otherwise
the preparer could simply not present an exam row and thereby
permit its leak. The positive one: the content of EVERY admitted training row is present in what
is trained on; before, the preparer could honestly present three permitted
training rows while two reached the trainer, and the receipt did not notice this. The receipt
names this in the field `ConsumedMaterialBinding`: `CONSUMED_MATERIAL_NOT_BOUND` for a pure
check of origin and `TRAIN_COMPLETE_AND_HELD_OUT_ABSENT_IN_CONSUMED_MATERIAL` for
admission. What is still NOT proven is that every consumed byte comes from an
admitted training row: the consumed material lawfully has its own formatting and
repetitions set by an explicit projection.

**Two fingerprints of the receipt and why there are two.** `ConsumedMaterialSha256` stayed a TEXT one
and unchanged byte for byte: it is a published member of the receipt. Next to it
`ConsumedIdentitySha256` was added, the fingerprint of IDENTITY: the common text, the question, both sides and the
training VECTOR of every pair with the exact bits of every number, plus the ordered corpus with
its features and labels. The text fingerprint could not even represent a change of a number in the vector;
identity distinguishes it, and it is identity that is compared on every return.
`ConsumedRetrievalCorpusRowCount` was added too. Both fields are declared with a default
value, therefore the former callers of the receipt's constructor work without edits.

**Who reads the receipt, when, and where it is saved.**
`DefaultLogicalCapabilityTrainer.TraceMaterialAdmission`: right after admission, before the
first permission to change anything: in one human line the note about the evaluation, the
profile, the proven link, the number of linked pairs and the fingerprint of the consumed bytes. Right
after it `PersistMaterialAdmissionReceipt` saves the receipt to disk through
`CapabilityMaterialAdmissionReceiptStore` (`18.CapabilityTraining/CapabilityMaterialAdmissionReceiptStore.cs`),
into the folder `<root of the checkpoints>/.capability-material-receipts`. Before, the receipt
lived exactly until the exit from the training method, that is, it was not a link between the material and the training:
evidence must survive a restart. The writer itself reads what was written
back and compares all fields; a separate read compares the fingerprint of the fields, therefore a
file changed on disk is rejected and not read silently. The remainder is named as before:
this is durable evidence and not a publication of the receipt in the outer contract of the training result
and not a write of it into the state snapshot; those belong to the owners of their contracts.

```csharp
internal static OperationResult<string> Save(string receiptRoot, string runId,
    CapabilityMaterialAdmissionReceipt receipt)      // writes, reads back, compares all fields
internal static OperationResult<CapabilityMaterialAdmissionReceipt> Load(string path)
```

New refusal codes: `CAPABILITY_MATERIAL_CONSUMED_REQUIRED` (there is nothing to train on),
`CAPABILITY_MATERIAL_CONSUMED_HELD_OUT_CONTENT` (content of a held-out row was found in what is trained
on), `CAPABILITY_MATERIAL_CONSUMED_TRAIN_INCOMPLETE`
(a permitted training row did not reach the trainer),
`CAPABILITY_MATERIAL_CONSUMED_CHANGED_AFTER_ADMISSION` (the content of the carrier changed after
admission), plus the codes of the receipt storage
`CAPABILITY_MATERIAL_RECEIPT_WRITE_FAILED`, `..._READ_FAILED`, `..._NOT_FOUND`,
`..._MALFORMED`, `..._DIGEST_MISMATCH`. Checks:
`Tests/ExperimentFixes/AdmittedTrainingMaterialConsumptionTests.cs` and
`Tests/ExperimentFixes/CapabilityMaterialConsumedIdentityTests.cs`.

**A claim on a source row is compared with all rows of its fingerprint.** Before, the comparison
required a match with exactly the first row of the list of this fingerprint. One and the same
content lawfully occurs in the source twice (exactly this is how a forbidden
overlap looks, when an exam row is also present as a training one), and then the
second actual row could never confirm its claim: the material was
rejected by the early `CAPABILITY_MATERIAL_LINEAGE_CONTRADICTS_CONTENT`, while the check of the
overlap of content did not get to its refusal at all. Now a claim is right if the
named row is among the rows of this fingerprint; they have one family (otherwise there would already
have been a refusal above about ambiguity), while the roles can differ, and it is exactly the difference of roles that
gives the forbidden overlap.

**The policy of overlaps is set explicitly**, by the value `CapabilityMaterialIntersectionPolicy`,
and is not derived from an example: separately a ban on content of training matching the
held-out material, separately a ban on overlapping families, separately whether to compare
by normalized text too.

**The boundary of text normalization is named directly.** Lower case and removal of punctuation
marks are the normalization of the short English test corpus of the experiment. This is NOT
a proof of semantic equivalence and does not suit C#, SQL and translation,
where case and marks change the meaning. The default policy for an unknown
corpus is exact bytes only.

**The former training is not forbidden.** Without a preparer of material the training path
stays the former one, but no independent evaluation is issued for it: the state is called
`NOT_EVALUATED_NO_LINEAGE` and not a silent "passed".

**What this does not prove.** Growth of quality: on the external exam of the experiment both arms
gave 2 of 4, exactly the constant answer, and one class of rows fell from 2/2 to 0/2.
Independence AFTER the text is turned into numbers for the model: non-overlapping by source
does not mean non-overlapping after encoding, and in the receipt this field stands as
`NOT_MEASURED`.

Acceptance: `Tests/ExperimentFixes/CapabilityMaterialLineageTests.cs`: an honest
base, a forged fingerprint, an ambiguous family, an overlap of content,
an overlap of families and the selection of training rows only. The connection of the guard to the trainer
is closed by a code review and a build but not by a run.

### KnnCandidatePrincipleCatalog
```csharp
static OperationResult<KnnCandidatePrincipleCatalog> Create(string profile, IReadOnlyList<IKnnCandidatePrinciple> principles);
static OperationResult<KnnCandidatePrincipleCatalog> CreateEmpty(string profile);
```
Admission is refused before any answer for: `PRINCIPLE_PROFILE_REQUIRED`, `PRINCIPLES_REQUIRED`,
`INVALID_PRINCIPLE`, `INVALID_PRINCIPLE_ID`, `DUPLICATE_PRINCIPLE_ID`, `UNKNOWN_PRINCIPLE_VERSION`
(only `v1`), `UNKNOWN_PRINCIPLE_SCOPE` (only `candidate-ranking`), `FOREIGN_PRINCIPLE_PROFILE`,
`INVALID_PRINCIPLE_WEIGHT` (finite and within `[0, 1]`), `PRINCIPLE_DESCRIPTOR_READ_FAILED` (reading
the live `Descriptor` property of an external rule threw; `Create` returns the envelope and never
lets the exception escape). Admitted principles are stored in canonical descriptor-id order so the
floating-point summation is reproducible.

Each admitted entry (`KnnAdmittedPrinciple`) exposes two things: `Descriptor`, the passport copy
frozen at admission, and `Principle`, the callback itself. Every decision — ordering, weighting,
profile, version, scope, auditing — must read the frozen `Descriptor` of the entry. Reaching the
live passport through `entry.Principle.Descriptor` reintroduces the rewritable-passport defect and
is not used anywhere in the product.

### KnnCandidatePrincipleRanker
```csharp
static OperationResult<IReadOnlyList<KnnRankedCandidate>> Rank(
    KnnCandidatePrincipleCatalog catalog, KnnPrincipleQuery query, IReadOnlyList<KnnNativeCandidate> candidates);
// final_i = native_i + 0.20 * (1/m) * SUM_j ( weight_j * clip(score_ij, -1, +1) )
// a non-applicable or non-finite judgement contributes 0 and the other weights are NOT renormalised
```
Consequence of the fixed budget: one candidate pair whose native gap exceeds `0.40` can never be
reversed by the principles. Ties keep the stable `ExampleId` ordinal order of project 18.

### TransformerEmbeddingKnnLogicalUnit\<TOutput\> — opt-in entry points
```csharp
static OperationResult<...> Train(unitId, unitRole, domainTag, model, tokenizer, examples,
                                  KnnCandidatePrincipleCatalog? candidatePrinciples = null);
static OperationResult<...> Train(unitId, unitRole, domainTag, model, tokenizer, examples,
                                  IKnnAnswerSnapshot<TOutput> answerSnapshot,
                                  KnnCandidatePrincipleCatalog? candidatePrinciples = null);
OperationResult<...> WithCandidatePrinciples(KnnCandidatePrincipleCatalog candidatePrinciples);
```

#### The contract of owning the answer is in force here too (2026-11-08)

(A transfer of the measured result of the experiment of the twentieth row of experiments: when a unit of nearest
neighbours gives out the very same answer object that lies in its memory, an outside change
of this object spoils the learned lesson: the arm without protection gave 9 right of 12, the arm with a copy
12 of 12.)

The contract `IKnnAnswerSnapshot<TOutput>` and the assembly of policies `KnnAnswerSnapshot`
(`21.AgentInfrastructure/Logical/IKnnAnswerSnapshot.cs`) are reused by this unit as
they are: the reference of project 18 to project 21 already exists, there is no second contract. The policy
is applied twice: when a lesson is received into the memory (`ForStorage`, before the embedding and before the write into the
index of close vectors) and on every return of the answer outside (`ForRead`). The memory also
takes its own copy of the dictionary of lessons, therefore the outside dictionary does not affect the answers after the unit is
created.

The former overload without the contract stayed in place and itself resolves the policy by the answer type:
an answer known to be immutable (a string, a number, an enumeration) is taken without a copy, while any other
type gets the refusal `KNN_ANSWER_SNAPSHOT_DEFAULT_POLICY_REQUIRED` BEFORE the memory is built, instead of the
former silent shared access. An empty contract in the explicit overload is rejected with the code
`ANSWER_SNAPSHOT_REQUIRED`. The state of ownership is named in the manifest of the trained model in the line
`knn-answer-snapshot:known-immutable | custom | declared-shared`.

The boundaries: the snapshot of the trained memory (`GeneratedCapabilityCheckpointManifest`) does not carry the policy
field, therefore a restored unit always gets the default policy; for today's
product paths this is the same `known-immutable`, because their answer is a string. Coverage:
`Tests/ExperimentFixes/TransformerKnnAnswerOwnershipTests.cs`.
`WithCandidatePrinciples` reuses the same model, tokenizer, embedding model, HNSW index and memory —
nothing is re-embedded and nothing is retrained. The catalogue profile must equal the unit
`domainTag`, otherwise `FOREIGN_PRINCIPLE_PROFILE` is returned. When a non-empty catalogue is
configured, the manifest and the result evidence carry `KDP01:CANDIDATE_PRINCIPLE_RANKING`.

### Snapshot persistence of a configured catalogue — NOT SUPPORTED YET

`GeneratedCapabilityCheckpointManifest` stores the model, the tokenizer and the learned examples; it
carries no field for the ranking catalogue, so restore always rebuilds the unit on the plain native
path. `TeachingRegistryPersistence.Capture` therefore refuses, before any snapshot is declared
restorable, a generated retrieval unit whose catalogue is non-empty:
`UNSUPPORTED_PRINCIPLE_CATALOGUE_MODE` — "Generated capability candidate principle catalogue cannot
be captured durably yet." No partial snapshot is produced. A null or empty catalogue is unaffected
and captures exactly as before; snapshots written before this guard keep meaning the empty mode.
This is the bounded first repair of A27-K2 / R27-K2: it closes the silent mode loss, it does **not**
implement durable restore of the catalogue (versioned catalogue in the manifest, a registry of
supported rule versions, digest coverage), which remains open.

### Measured profiles shipped with the transfer
`KnnDomainCandidatePrincipleProfiles.RussianTimeFrame()` and
`KnnDomainCandidatePrincipleProfiles.OrchestrationPredecessorStage()` — the two KDP01 rules whose
measured gain exceeded five per cent (RU 5/8 → 8/8, OR 5/8 → 8/8, no new wrong row in those panels).
The neutral CS/EN rules, prefix-frequency and parent-goal are deliberately NOT shipped. Hebrew uses
the same `KnnTimeFrameCandidatePrinciple` mechanics but is a separate, not yet qualified profile and
has no ready-made factory. Comparative resources (latency, allocations, peak memory, state bytes)
remain NOT_MEASURED for this transfer.

### Addressed delivery of a correcting lesson to the chosen owner (2026-11-09)

(A narrow slice of the twelfth transfer row of the registry of edits based on the results of the experiments, identifier `FIX-KDP`;
the child owner of the requirement is the card "a correction teaches the chosen owner, a foreign memory
stays as it was". This is NOT a common admission of domain ranking functions.)

**What it solves.** When the user has corrected an answer, the correcting lesson must reach exactly the
trained unit that gave this answer. Before, there was no such link anywhere in the product: with two
owners and an identical text of the request the right addressee was guessed by the order of registration. In the
experiment this gave the right address in 1 case of 2 and one change of a FOREIGN memory; the assigned target of the
repair is 2 of 2 and 0 foreign changes.

**The level of the device is named directly: this is a DETERMINISTIC BINDING and not a trainable link.** The binding
learns nothing, neither weights nor a preference counter, and does NOT choose the recipient: it
CHECKS it against the identification of the actual answer. Training is still performed by the native training block behind the
boundary `IAddressedCorrectionWriter<TOutput>`. The route that chose the recipient can be
a learned one, but it belongs to another owner of a transfer and is absent in this slice.

Owner: `18.CapabilityTraining/KnnAddressedCorrectionCoordinator.cs`. Not one line of
`LlmIngredientLogicalUnits.cs` and `KnnCandidatePrinciples.cs` was changed by this edit, therefore the path
without addressed delivery stayed byte for byte the former one.

```csharp
// The identification of the chosen owner: the binding of the domain, the model and its version.
public sealed record AddressedCorrectionOwnerIdentity(
    string DomainTag, string Profile, string UnitId, string UnitRole,
    string Version, long RegistrationOrder, string TrainedStateIdentity);

// The identification of the actual answer: this is the address of the lesson.
public sealed record AddressedCorrectionResponseEvidence(
    string RunId, string AnsweredUnitId, string AnsweredDomainTag,
    string AnsweredVersion, long AnsweredRegistrationOrder, string AnsweredStateIdentity);

public sealed record AddressedCorrection<TOutput>(
    string RunId, string FeedbackId, AddressedCorrectionOwnerIdentity Owner,
    AddressedCorrectionResponseEvidence ResponseEvidence,
    string CorrectedExampleId, TOutput CorrectedAnswer);

// Rule 2 of the project: training and the directory come through interfaces.
public interface IAddressedCorrectionWriter<TOutput>
{
    OperationResult<AddressedCorrectionCandidate<TOutput>> TrainCorrectedOwner(
        ILogicalUnit<string, TOutput> selectedUnit, AddressedCorrectionOwnerIdentity owner,
        string correctedExampleId, TOutput correctedAnswer, CancellationToken cancellationToken);
    OperationResult<AddressedCorrectionOwnerIdentity> PublishCorrectedOwner(
        AddressedCorrectionCandidate<TOutput> candidate, CancellationToken cancellationToken);
}
public interface IAddressedCorrectionOwnerDirectory<TOutput>
{
    OperationResult<ResolvedLogicalUnitRegistryEntry<string, TOutput>> ResolveLatestOwnerById(string unitId);
}
// The adapter to the product registry of units is the only place where a concrete registry is named.
public sealed class LogicalUnitRegistryAddressedCorrectionDirectory<TOutput>
    : IAddressedCorrectionOwnerDirectory<TOutput>;

public sealed class KnnAddressedCorrectionCoordinator<TOutput>
{
    public Task<OperationResult<AddressedCorrectionReceipt>> ApplyAsync(
        AddressedCorrection<TOutput> request, CancellationToken cancellationToken = default);
}
```

**The order of the checks is a part of the contract.** The composition of the request; the identification of the answer must name the same
launch and the same owner (the model, the domain, the version, the ordinal number of registration, the identification of the
state), otherwise `..._ANSWER_FROM_ANOTHER_RUN` / `..._FOREIGN_RESPONSE_EVIDENCE`; the live identification of the
owner from the directory, otherwise `..._UNKNOWN_SELECTED_OWNER`; the domain, the profile and the role, otherwise
`..._FOREIGN_OWNER_DOMAIN` / `..._FOREIGN_OWNER_PROFILE` / `..._FOREIGN_OWNER_ROLE`; **the durable
mark of application is read here, BEFORE the judgement about an outdated version**, because a successful delivery
itself makes the former version old, and a repeat of the same call must get the former receipt and
not a refusal; an outdated version, otherwise `..._STALE_SELECTED_VERSION`; training of the candidate, to which the
ACTUAL object of the chosen unit from the same record of the directory is passed; a recheck of the owner
before publication, otherwise `..._OWNER_MOVED_BEFORE_PUBLICATION` with the paid candidate kept and
without repeated training; publication of the chosen owner only, with the check
`..._PUBLISHED_OTHER_OWNER`; and **only after the publication has taken place** the mark of application on
disk.

**Stable deduplication AFTER a successful application.** The durable journal
`AddressedCorrectionDeliveryJournal` (the kind of record is `knn-addressed-correction-delivery-v1`) puts the
mark of application into a file and not into the memory of the process, writes the fingerprint of the fields next to it and reads it back
on every write. The composite delivery key is assembled by an UNAMBIGUOUS encoding
(`UnambiguousFieldEncoding`, the length of a field before its bytes) and not by gluing through a separator: otherwise the
same vertical bar inside the identification of the launch would shift the boundaries of the fields, and two DIFFERENT deliveries
would get one key. The version and the ordinal number are intentionally not a part of the key. On an UNSUCCESSFUL
application (a refusal of training, a refusal of publication or a change of the owner) the mark does NOT appear at all,
therefore the lesson stays applicable. The experiment's prototype filled the set of deliveries already at the decision, BEFORE
training, and therefore lost the lesson silently; this prototype was intentionally not transferred here.

**The boundaries are named directly.** The binding only CARRIES and COMPARES the identification of the state: there is no new
public fingerprint of the state here, and the byte-for-byte integrity of the state is NOT
proven by this; the full carrier of the state stays an open part of its owner. The atomicity of
"publication + mark" is not provided: the window "the publication passed, the mark was not written" is returned
as a refused journal write, while restoring only the receipt without a repeated publication belongs to the
owner of the life cycle and is not implemented in this slice. An admitted product writer and a
product learned router of the profile are not created in this slice. Comparative resources for
this binding were not measured.

Coverage: `Tests/ExperimentFixes/KnnAddressedCorrectionTests.cs`: 11 deciding checks, two of them
on real native training of the nearest-neighbour block (4 native trainings in total: 2 preparations and 2
corrected candidates) and nine pure ones (0 native trainings).

### The statistics of the trained corpus are computed once per version of the corpus (2026-11-03)

(A transfer of the measured result of experiment one hundred and fifteen.)

**How it was.** The word part of the candidate score was called inside the loop over candidates, and
inside it the whole corpus was reduced to stems TWICE: for the average document length and for
the document frequency of every query word. On four documents and four queries this
gave 156 reductions of text to stems, 1988 characters looked through, 159 344 allocated bytes
and 14.2 milliseconds.

**What it became.** The word statistics of the corpus (the average length, the lengths of the documents, the words reduced to
stems and the document frequency by word) are gathered ONCE at training and then only
read: 4 reductions, 88 characters, 28 336 bytes, 1.0 milliseconds, with the scores and the
order of the candidates matching bit for bit (the largest difference is zero in 16 comparisons). The one-time price of the
preparation is named as a separate value and is measured by the counters of the snapshot: one reduction per
document plus three probes of the rule.

Owners: `18.CapabilityTraining/CorpusStatisticsSnapshot.cs` (the snapshot, the rule of reducing
text to stems and the check of provenance), the edit of `TransformerEmbeddingKnnLogicalUnit<TOutput>`
in `18.CapabilityTraining/LlmIngredientLogicalUnits.cs`.

```csharp
internal static OperationResult<LexicalCorpusStatistics> Build(
    IReadOnlyList<LexicalCorpusDocument> documents);

internal OperationResult<LexicalCorpusStatistics> RequireBelongsTo(
    IReadOnlyList<LexicalCorpusDocument> documents);

internal static Dictionary<string, int> Tokenize(string text);
```

**The identification of the corpus version.** The snapshot is identified by the fingerprint of the actual CONTENT of the
corpus (the identification, the text and the text form of the answer of every document), by the name of the rule of
reducing text and by a probe of this rule. The number of documents is not the judge: in a
corrected corpus it stays the same, and in the experiment it was the fingerprint of the content that distinguished a
substitution when both had four documents. There is intentionally no counter of revisions in the snapshot: the identification is
by content, and the statistics are built in exactly one place, therefore a counter would be a constant
number passing itself off as a counter.

**The reset at training.** Training always builds the statistics anew from the memory that it has
just indexed, therefore a new lesson gets its own snapshot. Restoration from a
saved snapshot goes through the same training: `TeachingRegistryPersistence` calls `Train` with the
saved examples, therefore the snapshot is rebuilt from live material and need not be
serialized.

**The structural side.** The word score gets the IDENTIFICATION of the document and not its text:
it has nothing left with which to read the corpus, therefore it cannot recompute it for every candidate even
by accident. The check of provenance gets only documents, therefore a snapshot of another corpus or an outdated
snapshot is rejected without a single access to the model.

**What this does NOT do.** It does not promise a gain on a corpus of one document and one
candidate: there the one-time price equals the saving. It does not change the accuracy of the answer: both orders choose
one and the same winner. It does not check the rule of reducing text as a whole: a probe
proves the agreement of the rules only on the probes themselves. For an answer without its own text form the
fingerprint sees only the type name; today both product paths of this unit answer with a string.

**Checks.** `Tests/ExperimentFixes/LexicalCorpusStatisticsTests.cs`: the statistics match the
former expressions, a new lesson rebuilds the snapshot, a refusal on the fingerprint of the content with an
equal number of documents, a lawful change of the answer of an ordinary reader, and the edge case of one
document. There was no run: direct commands to build and run tests are forbidden by the permission
policy of the project, therefore the written checks are not called passed.

### An unambiguous encoding of the fields before hashing (3 November 2026, the fourth section of the repair)

**What was wrong.** Both fingerprints of this area were assembled into one string through constant
separators, and the separator was NOT escaped. For the word statistics the separators were the
control characters U+001F between fields and U+001E between documents, for the guard of the provenance of
training material (`18.CapabilityTraining/CapabilityMaterialLineageGuard.cs`) a line break.
Therefore the same character inside a value shifted the boundaries of the fields, and two DIFFERENT materials gave one
stream of bytes and one fingerprint: a text with a line break inside a question is ordinary content and
not a forgery. The second half of the same defect: an absent value was reduced to an empty
string, that is, "there is no field" and "the field is empty" became one material. The number of documents and the
number of pairs were not part of the stream at all.

**What it became.** A single owner of the encoding rule appeared,
`18.CapabilityTraining/UnambiguousFieldEncoding.cs`. The length of every field is declared in BYTES before
its bytes, therefore not a single sequence inside a value can be taken for a
boundary; an absent value carries its own separate mark; the number of records is part of the stream; the
version of the encoding rule is part of the identification of the result, so that a change of the rule does not look like a
change of the content. The named primitive of the fingerprint is SHA-256 in lower-case hexadecimal
notation; the platform's own hash is not used, because its value need not
match between processes. The order of the fields and the order of the documents are set explicitly: the documents go in the
order of comparing the identifications, and two documents with one identification are still rejected with their own
named refusal code.

**The boundary of the fingerprint of the consumed material, named directly.** It is a TEXT one: it includes the
common training text, the question and both sides of every pair. The training vector, the provenance of the row and
other fields that affect the weight updater are not part of it, therefore it is not the full identity of ALL
inputs of training. The name of the receipt field `ConsumedMaterialSha256` is left as it was
intentionally: this is a published member of the receipt's contract, and a renaming would break its
readers.

**What this does NOT change.** The values of the statistics themselves, the order of the candidates and the accuracy of the answer did not
change. The values of the fingerprints and of the corpus version key changed by construction: this is exactly the
correction; this unit has no snapshots saved on disk, therefore there is no migration either:
the statistics are built anew at every training.

**Checks.** `Tests/ExperimentFixes/LexicalCorpusStatisticsTests.cs`: a field separator character
inside a text, a document separator character inside an answer (the former rule merged two documents
into one), an absent value against an empty one, a change of text outside the basic Latin block, a copy with
the same bytes, another answer with the same identification, independence from the order of the input and a refusal for
two documents with one identification. `Tests/ExperimentFixes/AdmittedTrainingMaterialConsumptionTests.cs`:
a line break inside the question against a line break inside the preferred side, and an honest
repeat of the same material. In both files the former rule is reproduced by a separate function OF THE
INPUT, and the assertion is double: the former rule answers the same input wrongly, the current one answers it
rightly. There was no run: direct commands to build and run tests are forbidden by the permission policy
of the project, they are not called green. The choice of length in bytes and not in characters is not distinguished by any
check: for computing the fingerprint both counts are unambiguous; the byte length was chosen for the sake of a future
reader of the stream and was checked by reading the encoder itself.

### Separate accounting of the cost of the word analysis and the structural analysis (3 November 2026, the second half of the fourth section of the repair)

What this gives the product. The score of a candidate is made of three parts, and two of them cost
differently: the word part reads an immutable snapshot of the corpus statistics, while the structural one parses the
pattern of the text. While both prices were added into one number, the difference was not visible, and an improvement
of one half could hide a deterioration of the other.

How this works, without code. An ordinary call of scoring candidates counts what actually happened and does not derive from
the size of the input: how many times a text was reduced to stems in the word part and how many characters passed through
it; how many times the DOCUMENTS OF THE CORPUS were reduced to stems inside the scoring; how many times
a pattern was parsed and how many characters passed through the structural analysis; how many candidates
were scored. These numbers are published as one immutable value
`TransformerEmbeddingKnnLogicalUnit<TOutput>.LastCandidateScoringCost`
(`18.CapabilityTraining/LlmIngredientLogicalUnits.cs`).

What is visible from these numbers. The word price is FLAT: one reduction to stems per whole call,
the query itself, and ZERO reductions of corpus documents inside the scoring. This zero is exactly the sign
that the former recomputation of the corpus for every candidate no longer happens. The structural price
GROWS: the pattern of the query is parsed once, plus the pattern of every candidate.

What this is NOT, named directly. This is a meter and not an improvement: the structural price was NOT lowered by this
edit, it was only named by a separate number. Time is not measured at all: the numbers are
counts and reproducible, while time depends on the machine. The field "corpus reductions inside the scoring"
does not prove that the corpus was not reduced to stems AT ALL: once per corpus version it is
reduced when the snapshot is assembled, and this is its named one-time price.

Checks: `Tests/ExperimentFixes/LexicalCorpusStatisticsTests.cs`: two cases on a corpus of
four lessons, through the ORDINARY request envelope (not through a helper assembly of the snapshot),
therefore the scoring goes over all candidates. The former rule of the word part is reproduced
by a function OF THE INPUT, and it is shown that its answer changes both with the number of documents and with the number of
candidates. There was no run: direct commands to build and run tests are forbidden by the permission
policy of the project, they are not called green.

### The learned choice of a profile and the continuation of the chosen owner (2026-12-08)

The contract of one work item of card 74: the trained memory decides WHICH saved owner
answers the request, and the same owner receives the next lesson and is read after the regular loading.
Declared in `18.CapabilityTraining/KnnProfileRouter.cs`,
`18.CapabilityTraining/KnnDomainProfileBinding.cs` and
`18.CapabilityTraining/KnnProfileRoutedOwnerContinuation.cs`.

| Name | What it is | Who calls it | What it returns | Boundary |
|---|---|---|---|---|
| `KnnProfileRouter` | Reading the router's trained memory: it takes the raw scores of one common scorer and chooses the top profile, the second profile and the margin | the serving host and the continuation binding below | `KnnProfileRouteDecision`: the profile, the score, the second profile, the margin, the flag "a choice is possible", the payload of the request | the profile label gives no permission: the scenario is authorized by its own caller; the score threshold 0.35 and the margin threshold 0.05 belong to this class and are not recomputed here |
| `KnnDomainProfileBinding` | An immutable link of a profile with a CHECKED restored owner; it is created only by the checked factory `KnnDomainModelFactory` | the factory of bindings | the profile, the scenario, the identification and the role of the unit, the content identification, and also `OrdinaryDeliveryUnit`, the same owner object for ordinary output | the factory compares the signed manifest, the kind of the model, the representation of the input, the content identification of the model and the vocabulary, and the actual graph, catalogue and corpus of the live owner; access to the owner does not weaken these comparisons |
| `KnnProfileRouteTarget` / `KnnProfileRouteRequest` | A request to assemble the routing of ONE session: the scenario of the router and the assignments "profile → scenario, kind of model, representation of the input" | whoever opens an ordinary session | the input of the assembler below | the identifications are checked strictly (not empty, length not more than 256, no zero byte, no control characters, no spaces inside), the number of assignments is not more than 256; the request is formed by the product supplier below, acceptance does not assemble it by hand |
| `KnnProfileRoutedOwnerContinuation` | A narrow binding: `Build` assembles the routing on top of the owners restored by EXACTLY this session, and `SelectOwnerForContinuation` names the address of the ordinary output | the assembly of a training session | `KnnProfileRoutedOwner`: the decision, the binding, the same owner object, the identification and the role of the unit, the domain and the payload of the request | no training, no manifest write, no second router, no second loader; the refusals are named by codes BEFORE native training; HERE also lives the unambiguity of the domain label (`ProfileDomainAmbiguousErrorCode`): the profile label must be carried by exactly one signed capability of the snapshot, and the rule holds for ALL callers of this entry point and not only for the product supplier |
| `TeachingSessionBuilder.OpenWithProfileRouting` | The product entry point: it opens an ordinary session and AFTER the registries are restored connects the address source once to the only application point of the session | the product caller of an ordinary session | `TeachingSession` with a connected address source | the bindings must stand on top of the owners of this session, because the output ledger compares the owner by the REFERENCE to the object; the former overloads of opening are not changed, without a routing request the behaviour is the former one |
| `AnsweredDeliveryCorrectionApplication<TOutput>.SelectProfileRoutedOwner` | The product address: it names the owner chosen by the trained router for THE SAME object that owns the only output ledger | the ordinary path of output and confirmation | `KnnProfileRoutedOwner` or a named refusal | `AttachProfileRoutedContinuation` connects it exactly once; the output ledger is not rebuilt in the process, a second ledger does not appear |
| `CapabilityServingCompositionRoot.OpenOrdinaryContinuationSession` | The product SUPPLIER of the request: it reads the already existing consent setting `--capability-profile-routes-json` with that setting's own parser, compares the route with the admission of the signed capabilities of the snapshot and opens an ordinary session with routing at once | the product caller (the capability host) | `TeachingSession`: either with a connected address source or opened by the former line | there is no second format of the setting and no second parser; without the setting the former line opens without a refusal; an ordinary session has exactly ONE route, because there is one address source; there is no training and no manifest write here, not a single threshold is computed; the signatures, the actual state and the content identification are compared by the same checked factory inside the session |
| `CapabilityServingCompositionRoot.SingleRouteRequiredErrorCode` / `RouteConfigurationInvalidErrorCode` / `ContinuationPreconditionRequiredErrorCode` | The refusal codes of the supplier: more than one route; the route did not match the permitted capabilities of the snapshot; a mandatory prerequisite of opening is absent (including "the snapshot has not been saved yet": a successful loading with the value null carries an EMPTY code, and it must not be carried over as a refusal) | the same product caller | a named refusal BEFORE the session is opened and BEFORE any native training | the profile label gives no permission: the scenario must be permitted by the snapshot, the service names `ROUTER` and `CLARIFY` cannot become a profile, a repeat of a profile in one route is forbidden; the scenario named by the setting must be exactly that permitted capability whose domain label is this profile (the agreement of the setting with the SIGNED manifest; the unambiguity of the label itself is checked by the routing assembly) |

Why the connection goes as a separate step and not as a parameter of the assembly: the application point is created BEFORE
the registries are restored, because the restored flow factory must receive the same
only output ledger. The bindings of the profiles exist only AFTER the restoration. Therefore the
address source is connected after the loading and once.

Why the supplier's admission is taken as a separate part and not as a whole check of the serving snapshot:
an ordinary training session keeps in ITS OWN snapshot the basic flows, whose fields of the phase, the sub-step and the kind of
task are empty by design, and a strict check of the serving FLOWS would lawfully reject the snapshot
right after its regular saving. Therefore the supplier calls the same part of the admission of the signed
capabilities `AdmitSignedCapabilities` that serving uses too: the rules of admission of the capabilities
themselves are the same and are not weakened in any comparison, and the behaviour of serving did not change.

The boundaries named directly: the saving of the continuation is proven for an owner with an EMPTY catalogue
of functions, the former refusal to save a non-empty catalogue has not been lifted; the live HTTP host is not executed along this
path: its boundary is reading only; the supplier names the route but does NOT choose the owner:
the choice stays with the trained memory of the router.

What the checked factory makes impossible and what it does NOT. The factory requires the profile to match
both the domain label of the manifest and the domain of the live owner
(`18.CapabilityTraining/KnnDomainProfileBinding.cs`). Therefore a CROSS-DOMAIN pair
"profile → an owner of ANOTHER domain" becomes a named refusal and not a wrong answer. But all
three comparisons of the factory rest on ONE AND THE SAME profile string, therefore the factory does not distinguish a case INSIDE ONE
DOMAIN: two permitted capabilities with one domain label and a different scenario, unit and
flow would both pass it, and the learned label would choose the owner ambiguously. This case is closed
SEPARATELY and at the very seam that addresses the owner, in the assembly of the routing
`KnnProfileRoutedOwnerContinuation.Build`: the domain label of a profile must be carried by exactly one
signed capability of the snapshot, otherwise the refusal `ProfileDomainAmbiguousErrorCode`. The seam was chosen because
this entry point has TWO product callers, the supplier of the request from the setting and the direct entry point of the
previous slice, and the rule must hold for both. The supplier kept its
own, narrower comparison: the scenario named by the setting must be the capability whose
domain label is this profile. The label is taken from the signed manifest and not from the setting,
therefore the rule cannot be bypassed by the setting.

Why the unambiguity of the label is required on the path of learned routing and not in the common admission of the
snapshot: serving addresses a capability by the SCENARIO, and two capabilities of one domain are for it
a lawful form of the snapshot; this is pinned by the accepted check of the artifact budget in
`Tests/ProductHostCapabilityServingTests.cs`, which intentionally clones a capability inside
one domain and expects a budget refusal later. The learned router, on the contrary, states the address
by the domain LABEL, therefore an ambiguous label is dangerous exactly here. The rule put into the common
admission would change the accepted semantics of serving; put into the supplier, it closes exactly
the reachable hole.

Checks: `Tests/ProductHostProfileRouteProviderTests.cs` (the product supplier of the request from
the setting and three of its named refusals: there is no snapshot yet, a snapshot without signed capabilities,
an ambiguous domain label), `Tests/ProductHostProfileRoutedProductSeamTests.cs` (the product entry point and the address),
`Tests/ProductHostProfileRoutedContinuationTests.cs` (the same line on one owner),
`Tests/ProductHostProfileRoutingTests.cs` (the numeric router and the live serving host).

## 42.ProjectWikiDomain — `ProjectWikiDomain.dll` (orchestration unit interfaces, TD1)

Six `ILogicalUnit` specialisations wrapping the six static orchestration steps.
All declared in `42.ProjectWikiDomain/OrchestrationUnitContracts.cs`.
Bootstrap implementations are in `42.ProjectWikiDomain/BootstrapOrchestrationUnits.cs`.

### IIntentBuilderUnit
```csharp
// Extends ILogicalUnit<string, TaskOrchestrationIntent>
// Input: user prompt string
// Output: TaskOrchestrationIntent (Goal, RequestedWorkItems[], Intent)
```
Implemented by: `BootstrapIntentBuilderUnit` — regex-based intent extraction from static logic

### IProjectScannerUnit
```csharp
// Extends ILogicalUnit<SubmitUserTaskRequest, ProjectUnderstanding>
// Input: SubmitUserTaskRequest (prompt, active root, linked roots, entrypoint)
// Output: ProjectUnderstanding (ProjectRoots[], StackFacts[], ScanSummary)
```
Implemented by: `BootstrapProjectScannerUnit` — delegates to `ProjectUnderstandingUnit.UnderstandAsync`

### IEvidencePlannerUnit
```csharp
// Extends ILogicalUnit<EvidencePlannerInput, TaskEvidencePlan>
// Input: EvidencePlannerInput(Intent, Project)
// Output: TaskEvidencePlan (EvidenceQuestions[], EvidenceGaps[])
```
Implemented by: `BootstrapEvidencePlannerUnit` — delegates to `EvidencePlanner.PlanAsync`

### IUnitSelectorUnit
```csharp
// Extends ILogicalUnit<UnitSelectorInput, TaskUnitSelection>
// Input: UnitSelectorInput(Intent, Project, EvidencePlan)
// Output: TaskUnitSelection (Units[])
```
Implemented by: `BootstrapUnitSelectorUnit` — delegates to `UnitSelector.SelectAsync`

### IRouteComposerUnit
```csharp
// Extends ILogicalUnit<RouteComposerInput, HumanTaskRoute>
// Input: RouteComposerInput(Request, Intent, Project, EvidencePlan, Units)
// Output: HumanTaskRoute (UserAnswer, HasEnoughStructure, Warnings[])
```
Implemented by: `BootstrapRouteComposerUnit` — delegates to `HumanRouteComposer.ComposeAsync`

### IOrchestrationVerifierUnit
```csharp
// Extends ILogicalUnit<VerifierInput, VerifierResult>
// Input: VerifierInput(Route, Intent, Project, EvidencePlan)
// Output: VerifierResult (Passes, Verdict)
```
Implemented by: `BootstrapOrchestrationVerifierUnit` — delegates to `OrchestrationVerifier.VerifyAsync`

### Aggregate input types
```csharp
record EvidencePlannerInput(TaskOrchestrationIntent Intent, ProjectUnderstanding Project)
record UnitSelectorInput(TaskOrchestrationIntent Intent, ProjectUnderstanding Project, TaskEvidencePlan EvidencePlan)
record RouteComposerInput(SubmitUserTaskRequest Request, TaskOrchestrationIntent Intent, ProjectUnderstanding Project, TaskEvidencePlan EvidencePlan, TaskUnitSelection Units)
record VerifierInput(HumanTaskRoute Route, TaskOrchestrationIntent Intent, ProjectUnderstanding Project, TaskEvidencePlan EvidencePlan)
record VerifierResult(bool Passes, string Verdict)
```

### OrchestrationPlanMachine (42.ProjectWikiDomain — Phase 37)

The memory of choosing an orchestration route: the machine stores nearest examples, the weights of
choosing a concrete route, the identifiers of accepted pairs and the state of the checkpoint
for generating a plan. It implements
`ILearningMachine<OrchestrationPlanDomain>`, but the current path of continuation through
it is not a neural DPO trainer.

```csharp
public sealed class OrchestrationPlanMachine : ILearningMachine<OrchestrationPlanDomain>
{
    public const string MachineId = "orchestration-plan-machine";
    public const string DomainTag = "ProjectWikiDomain.OrchestrationPlan";
    // A named subcomponent: PromptFlowGroundingModel (_promptFlowGroundingModel)
    // Three modes of generation: LearnedFlowGrounding, Mode2Generalization, Mode3HumanExplanation
    Task<OperationResult<OrchestrationGenerationResult>> GeneratePlanAsync(string prompt, CancellationToken ct = default)
    Task<OperationResult<OrchestrationTrainingBatchResult>> TrainOrchestrationBatchAsync(OrchestrationTrainingBatch batch, CancellationToken ct = default)
    OperationResult<bool> ImportCheckpoint(OrchestrationPlanMachineCheckpoint checkpoint)  // The current checkpoint schema is 3; the import accepts schema 2 or 3
    OrchestrationPlanMachineCheckpoint ExportCheckpoint(OrchestrationLoopCheckpoint? loop = null)
    Task<OperationResult<LearningMachineExport>> SaveCheckpointAsync(string checkpointPath, OrchestrationLoopCheckpoint? loop = null, CancellationToken ct = default)
    static Task<OperationResult<OrchestrationPlanMachineLoadResult>> LoadCheckpointAsync(string checkpointPath, CancellationToken ct = default)
}
```
The current schema `OrchestrationPlanMachineCheckpoint` is 3. Schema 3 adds
`TrainingProgressScore` and `LastEvaluationGate`; the import stays compatible with
checkpoints of schema 2. `LearningMachineExport.AccuracyAtExport` must
come from a performed `LastEvaluationGate`; the progress of training is not the
accuracy at export.

For `continue-orchestration-training` the input of training is now assembled from the
DPO set saved in the repository before the call of
`TrainOrchestrationBatchAsync`. The command opens the set through
`RepositoryOwnedDpoDatasetManifestSealer.OpenSealed`, checks its "passport"
and the link to the source task: the domain, the pattern, the version, the teacher, the creation settings,
the hashes of the paid answers, the row number, the request identifier and the address of the set. After
this every DPO pair is bound to its source row through check
references. The sides `chosen` and `rejected` saved on disk get into the text that is trained
on; from the source corpus of paid references only the
checked route labels (`FlowRef`, `Title`, `SourceBundleId`), the type of
the route and the intention of the task are carried over, which `PromptFlowGroundingModel` and
the Mode2 map need. Exam rows and DPO pairs already
used are skipped. Damaged, mixed up,
missing, duplicated or unbound data are rejected before the
checkpoint of the model is changed. This updates the existing mechanism of nearest
examples and of the route choice; this is not gradient DPO training. The publication of the
passport of the model checkpoint stays separate future work.

After writing the checkpoint `continue-orchestration-training` reads
the same file anew through `OrchestrationPlanMachine.LoadCheckpointAsync` and compares the
state with what the command was going to save: the sets of nearest examples,
the weights of choosing a concrete route, the pattern maps, the lists of used pairs, the lists of
accepted rows by mode, the saved cycle, the progress and the last evaluation.
The comparison leaves out only the export time, because it changes at
every `ExportCheckpoint`. If the file was not written, is not read back or
after the reading differs from the expected state, the command ends with an error
before the report about the continuation.

The target independent quality loop for orchestration stays future work:
before a new pair the original evaluation and a full snapshot from before the pair have to be saved; after
one pair is applied, the full trial version after the pair has to be written, opened
back and given to a separate checker. When an unfinished
attempt is restored, a pair already applied is not applied a second time: the trial
version after the pair is evaluated, while the snapshot from before the pair stays the rollback point.

### PromptFlowGroundingModel (42.ProjectWikiDomain — Phase 37)
Named subcomponent of `OrchestrationPlanMachine`. Owns `_flowGroundingKnn` (via `OrchestrationKnnStore`) and `_flowGroundingWeights` (Dictionary keyed by flowRef).
Three generation modes: `Mode1LearnedFlowGrounding`, `Mode2Generalization`, `Mode3HumanExplanation`.
Runtime confidence uses only input-side evidence: prompt tokens plus allowed-scope tokens. `LabelDescriptorFeatures` and `EvidenceOnlyTargetFeatures` are retained for evidence/checkpoint inspection only; they must not increase confidence and are not included in learned-pair K-NN query text. `BuildLearnedPairQueryTextWithoutPredictedFlow` must not add the predicted `FlowRef` as a nearest-neighbour feature.
CONSTRAINT: `exactPromptLeakageRate` must be `0.0` — any eval prompt exactly matching a training prompt causes `PassesGate=false`.
RETENTION (FIX-RET, 2026-11): `Train` no longer overwrites a route's `InputFeatureWeights` with every new lesson. When the new lesson is a compatible paraphrase of the lessons already stored for that same route, the input-feature dictionary is merged per key, case-insensitively, as `max(old, new)`; a key absent from the fresh weights means absence, never subtraction, so a previously learned paraphrase keeps answering. All seven other `OrchestrationFlowGroundingWeights` fields are always taken from the fresh `BuildWeights`. Compatibility is decided by `CanAccumulateCompatibleInputFeatures` from the positive targets only — same `Mode1LearnedFlowGrounding`, same non-empty `FlowRef`, same `Chosen.FlowRef`, same `ExpectedRouteMode` and the same `Chosen.PlanText` after whitespace-only normalization — never by similarity of the prompt wording, and the comparison runs at training time only, so no gold reaches inference. A lesson whose positive plan body differs keeps the previous full replacement; stored K-NN pairs are never removed. Correct resolution of *contradicting* lessons is NOT claimed by this rule and remains a separate open task.
FORBIDDEN: `PromptFlowGroundingModel` must not use deterministic lookup as flow grounding. `FlowReferenceDetector` is build-time corpus/audit only.

### FlowGroundingResult (42.ProjectWikiDomain — OrchestrationPlanContracts.cs, Phase 37)
```csharp
public sealed record FlowGroundingResult(
    string FlowRef,
    double Confidence,
    IReadOnlyList<string> EvidenceFeatures,
    IReadOnlyList<string> PredictedPhaseSequence,
    IReadOnlyList<string> PredictedArtifactNames,
    IReadOnlyList<string> PredictedGateSequence);
```

### OrchestrationFlowGroundingWeights (42.ProjectWikiDomain — OrchestrationPlanContracts.cs, Phase 37)
```csharp
public sealed record OrchestrationFlowGroundingWeights(
    IReadOnlyDictionary<string, float> InputFeatureWeights,
    IReadOnlyDictionary<string, float> AllowedScopeFeatures,
    IReadOnlyDictionary<string, float> LabelDescriptorFeatures,
    IReadOnlyDictionary<string, float> EvidenceOnlyTargetFeatures,
    IReadOnlyDictionary<string, float> PhaseWeights,
    IReadOnlyDictionary<string, float> ArtifactWeights,
    IReadOnlyDictionary<string, float> GateWeights,
    IReadOnlyDictionary<string, float> StackWeights);
```

### OrchestrationGenerationResult (42.ProjectWikiDomain — OrchestrationPlanContracts.cs, Phase 37)
```csharp
public sealed record OrchestrationGenerationResult(
    string PlanText,
    GenerationRouteMode RouteMode,
    BoundarySource BoundarySource,
    bool MlGenerated,
    IntentKind IntentKind,
    FlowGroundingResult? FlowGrounding,
    IReadOnlyList<string> Warnings)
// Computed: bool ExpectedMlGeneratedByRoute => RouteMode.RequiresMlGenerated()
// Computed: bool SatisfiesMlGeneratedContract => !ExpectedMlGeneratedByRoute || MlGenerated
```
`GenerationRouteMode` values: `LearnedFlowGrounding`, `Mode2Generalization`, `Mode3HumanExplanation`, `Passthrough`

### ProjectWikiMeasuredNumberRule (42.ProjectWikiDomain — ProjectWikiMeasuredNumberRule.cs)

The rule "the number has been measured" is the only definition of whether a number that came
can be believed, for the whole domain of knowledge pages about the project. Only a real
finite number counts as a measurement: "not a number" and both infinities
are not a measurement. The doors ask this definition and do not repeat it in
their own code: copies of the condition have already diverged once; that is how three separate records
of the publication threshold diverged.

Who asks it. The doors of acceptance of preference training (DPO, Direct
Preference Optimization): the door of publication
based on the training metrics (`ProjectWikiDpoPublicationMetricGate`) and fourteen
doors of the training pipelines that address the rule through its former names.
And the doors of choice based on a learned score: the model that grounds a flow from a prompt
(`PromptFlowGroundingModel`), the orchestration plan machine
(`OrchestrationPlanMachine`, the accuracy from a foreign transfer record at import)
and the trainable model of request routing
(`ProjectWikiRequestRoutingTrainableModel`, the choice of the best route, the margin between
the two best ones and the confidence).

Why the rule lives separately from the publication door. It was born there, but "can
this number be believed" and "can this model be published" are different questions.
The grounding model and the plan machine must not depend on the publication door:
a dependency of the choice on the publication door points the wrong way. Therefore the definition
moved to a place that has no opinion of its own about publication, while the publication door
kept its public names and became one more asker: one notion,
two calls to it, not a single copy of the condition.

```csharp
public static class ProjectWikiMeasuredNumberRule
{
    // The common human name of the refusal reason "the number was not measured"
    public const string NotMeasuredReasonSuffix = "not_measured";
    // The only definition of being measured for the whole domain
    public static bool IsMeasured(double value)
    // The short form for doors that read several numbers; an empty reference is
    // a refusal, because "could not confirm" is not equal to "confirmed"
    public static bool AnyNotMeasured(params double[]? values)
}
```

THE ORDER: the refusal for the reason "the number was not measured" stands BEFORE the comparison with the threshold.
The comparison alone is not enough: any comparison with "not a number" is false, therefore
the door "refuse if the figure is below the threshold" with an unmeasured number silently
answers "the threshold is passed", while plus infinity is greater than any threshold, and the
positive form of the check declares it a success. Taking the minimum and
clamping to a segment are not a protection: the minimum of one and "not a number" is again
"not a number". The refusal reason "the number was not measured" is distinguishable from "the figure is below the
threshold": the first is cured by repairing the measurement or the trained state, the second
by improving the model.

THE BOUNDARY: the rule closes exactly "not a number" and both infinities. A finite
meaningless value, for example an accuracy on the held-out sample of the order of
1e308, stays measured by this rule and passes the threshold. This is an open
finding for the owner's decision: a ban on a meaningless range changes the sense of
acceptance, therefore it is not introduced here.

### ProjectWikiTrainingOrchestrator.RunRoutedAsync (42.ProjectWikiDomain — ProjectWikiTrainingOrchestrator.cs)

A narrow entry point into the training composition of the knowledge pages about the project for an **already made**
decision about the route. The former entry point `RunAsync` keeps its behaviour completely:
the new entry point is added next to it and not instead of it.

What it does. It takes the ready decision `ProjectWikiRequestRoutingDecision` as
given and chooses nothing anew: neither by the request string, nor by a substring of the
unit name, nor by the expected label of a test. The static choice by words
(`ProjectWikiRequestRouterUnit.Route`) is not called from this entry point at all:
there is no second choice of a topic by a string here any more. The request string is used only
as the content of the task and as the former check for a non-empty input.

```csharp
public async Task<OperationResult<ProjectWikiTrainingOrchestratorResult>> RunRoutedAsync(
    ProjectWikiRequestRoutingDecision decision,
    string prompt,
    string artifactRoot,
    string batchId = "",
    string serverBaseUrl = "https://models.local",
    string learningDataRoot = "",
    CancellationToken ct = default)
```

Which checks are kept. Cancellation, the mandatory root of artifacts, loading the registry
of training assets, the right to continue training and the absence of rejected continuation
candidates. Both entry points ask for them from one common method of preconditions, therefore the
new entry point physically cannot check less than the former one. The dispatch of training branches is also one and the same for
both entry points, with the same actual arguments
(`artifactRoot`, the batch number, the address of the model server).

Where admission ends. The product admission to training belongs to the admitting
unit itself (`ProjectWikiRequestRoutingUnit` and its barrier of the held-out check). A
decision about the route alone does not create an admission. A decision that is not admitted (a deferred one, one with a second
pass or without a route) stops **before** the only place where
training branches are called, and gets a separate readable verdict
`ROUTED_REQUEST_ROUTING_DECISION_NOT_ADMITTED_FOR_TRAINING` with zero training
rows. The trainer is called zero times in this case. A positive training by substituting the
admission (`GatePassed=true` by hand) does not work: the barrier lives in the admitting
unit and not in this entry point.

The second barrier of the same entry point: the STATE "selected" is not an admission. Before, only the check of the state of the decision stood before
the training dispatch
(`CanStartTargetRunner` is exactly "the state equals Selected"), therefore a decision with the
status "selected" and **without** a certificate of the quality barrier reached the dispatch.
Now before the dispatch the very check of admission of the admitting unit is consulted
(`ProjectWikiRequestRoutingTrainableModel.DescribeEvaluationGateRefusal`; it is visible
inside the assembly of the domain and also to the assembly of the checks through an already existing record of a
friend assembly in the project file `42.ProjectWikiDomain.csproj`, which was not created by this
edit; this does not widen the public contract of the domain, and not a single
check uses this path): the same four steps, the same trusted thresholds
0.95 / 1.0 / 0.85, the same
texts and reason codes; it accepts the certificate of the barrier and not the request string,
therefore a second choice of the topic does not arise. The absence of a certificate is named by this same check
as its first reason, therefore an empty certificate and a failed
check are closed by one call. The refusal stops the path **before** the only
place where training branches are called and gets its own verdict
`ROUTED_REQUEST_ROUTING_DECISION_EVALUATION_GATE_NOT_ADMITTED`, different from the
verdict of a state that is not admitted, so that the reason is distinguishable in the metrics and in the
journal. In the warnings, next to the common marker
`routed_training_decision_evaluation_gate_not_admitted` stands the exact field of the barrier
named by the check itself (for example `request_routing_snapshot_missing_eval_gate`), and the
human sentence of the reason gets into the next action of the result.

The identification data of every call. The decision is kept in the result as a whole,
and added to the warnings are the source of the route
(`routed_decision_source=retained_request_routing_decision`), the state of the decision,
the certificate of the barrier (`routed_decision_gate_evaluation_id`), the target
(`routed_decision_target_unit_id`) and the flag
`routed_decision_static_router_not_consulted`.

Who passes the decision, and three explicit outcomes of the reading. `ProjectWikiTrainingFlowAdapter`
reads **one** saved decision from the request metadata by the key
`project_wiki_retained_routing_decision`. Before, there were two outcomes, told apart by the form of the answer, and an
empty answer glued two different cases together. Now there are exactly three outcomes, and they are distinguishable:

| Outcome | What was passed | What the adapter does |
|---|---|---|
| There is no key | the caller did not save a decision | the former entry point `RunAsync` with the static choice of the topic by the request string: the former behaviour as a whole |
| There is a key, the value is a real decision | a typed `ProjectWikiRequestRoutingDecision` | the ordinary training entry point `RunAsync(decision, …)`: after the same checks of the root, the registry and the continuation the decision goes to the dispatch; the static router does not replace it. If there is no accepted decision, the refusal `ACCEPTED_LEARNED_ROUTING_DECISION_REQUIRED` stands before the dispatch. The narrow `RunRoutedAsync` stays for a direct call and shares the same dispatch with this entry point |
| There is a key, the value is empty or of a wrong type | an empty reference, a string, a number, another type | a named refusal **before** the static router and **before** any training branch |

The third outcome is an error of passing data by the caller, and it must not be passed over in silence: before,
it was indistinguishable from "there is no key", therefore the flow quietly went into the static choice of the
topic by the request string, that is, an error of passing silently changed the source of the decision.
The refusal is returned as a regular successful answer of the flow of the same form as the already
existing refusal for an absent root of artifacts: the verdict
`RETAINED_REQUEST_ROUTING_DECISION_INVALID`, a human sentence about the reason, zero
training rows, `training_status=not_started` and the warnings
`retained_request_routing_decision_invalid` plus
`retained_request_routing_decision_static_router_not_consulted`. The common contract
of passing data of the former entry point did not change in this: when the key is absent, the answer and the
behaviour are the same as before.

The source of the route, the state of the decision and the certificate of the barrier are visible in the metrics
of the flow result: `route_decision_source`, `route_decision_status`,
`route_decision_gate_evaluation_id`. The flag of the source now has three values,
`static_project_wiki_request_router`, `retained_request_routing_decision` and
`retained_request_routing_decision_invalid`; from it the reader and the check see that
with an unfit value there was no fallback to choosing the topic by the request string.

THE BOUNDARY. This entry point proves only the negative cases, one observation for
each: a deferred decision through a real barrier; a decision with the status
"selected" without a certificate of the barrier; an unfit value under a present key. In
each of them zero calls of the trainer is confirmed by an observable sign: zero records in the root of
artifacts for the branch that writes there before the trainer is called, plus its own verdict and
its own flag of the source of the decision. A positive training call through the narrow entry point has still not been
measured here.

### ProjectWikiOrdinaryTrainingCaller (42.ProjectWikiDomain — ProjectWikiOrdinaryTrainingCaller.cs)

The ordinary training caller of the domain of knowledge pages about the project: the only place of the product
that asks the real admitting unit for a decision about the route and passes THIS SAME
decision into the already existing narrow entry point of the training flow.

Why it appeared. The narrow entry point of the adapter and the key of the saved decision existed before too,
but NOBODY in the product wrote this key: both former cases called the narrow entry point directly from
checks. Therefore an ordinary training request in the product always went into the former branch of the adapter,
that is, the topic was chosen by the static router from the words of the request string, even when the trained
state of the admitting unit was loaded.

**Its place in the hierarchy, named directly.** It is itself NOT a trainable unit and does not become a new
level of the hierarchy. It is product wiring between two levels already permitted:
the admitting unit of the level `ILogicalUnit<TInput, TOutput>` and the training flow of the level
`ILogicalFlow<TInput>`. A future reader must not take it for a trainable unit.

Two dependencies, both come through their level contracts and not as concrete types, and both have a
default value:

| Dependency | Contract | Default value |
|---|---|---|
| the admitting unit of the route choice | `ILogicalUnit<ProjectWikiRequestRoutingInput, ProjectWikiRequestRoutingDecision>` | `new ProjectWikiRequestRoutingUnit()`: without a loaded snapshot it honestly answers that there is no trained snapshot and does not invent a route |
| the training flow | `ILogicalFlow<string>` | `new ProjectWikiTrainingFlowAdapter()` |

There are intentionally no concrete types in the arguments of the constructor: the real
loaded unit and the real adapter of the product are substituted there.

```csharp
public const string CallerId = "project-wiki-ordinary-training-caller";

public async Task<OperationResult<LogicalFlowResult>> ExecuteAsync(
    string runId,
    string prompt,
    string artifactRoot,
    ProjectWikiRequestRoutingModelSnapshot? loadedRoutingModelSnapshot = null,
    string batchId = "",
    string serverBaseUrl = "https://models.local",
    string learningDataRoot = "",
    CancellationToken cancellationToken = default)
```

The only public method and what each of its arguments means:

| Argument | What it is in human terms |
|---|---|
| `runId` | the number of the run; it links the decision of the admitting unit and the answer of the flow by one trace |
| `prompt` | the programmer's request string; it goes into the flow as the CONTENT of the task and not as the source of the route choice |
| `artifactRoot` | the root of artifacts; it is put into the metadata under the key `artifact_root`, while the adapter itself requires and checks it |
| `loadedRoutingModelSnapshot` | the snapshot of the trained state; it is exactly what makes the admitting unit loaded |
| `batchId` | the number of the training batch; the adapter itself replaces an empty value by its own mark |
| `serverBaseUrl` | the address of the model server; the same default value as the adapter has |
| `learningDataRoot` | the root of the training data; only the branches that read the training registry need it |
| `cancellationToken` | the cancellation flag; it is passed both to the admitting unit and to the flow |

The type of the answer is the common result envelope of the project `OperationResult<T>` (`00.Core/OperationResult.cs`) with
the result of the logic flow `LogicalFlowResult` inside.

What it does step by step, without code.

1. It checks cancellation as the first action: a cancelled request returns the former reason code
   `CANCELLED`, asks nothing and calls nobody.
2. It asks the admitting unit for a decision by an ordinary request of the level of a logical unit.
   The identification names are taken from the unit itself (`ProjectWikiRequestRoutingUnit.UnitId`,
   `.UnitRole`, `.DomainTag`), the input holds the request string and the snapshot of the trained state,
   the execution flags are the default ones, no metadata of its own is passed to the unit.
3. A refusal of the admitting unit itself is carried AS IT IS, with the same reason code and the same text
   (`MapError<LogicalFlowResult>()`), without substituting a static choice of the topic for the refusal.
4. It puts the accepted decision under the ALREADY EXISTING key
   `ProjectWikiTrainingFlowAdapter.RetainedRoutingDecisionMetadataKey`
   (`project_wiki_retained_routing_decision`) into the metadata of an ordinary request to the flow, next to
   `artifact_root`, `batch_id`, `server_base_url` and `learning_data_root`. The decision is taken from the
   unit as a whole: neither the state, nor the certificate of the barrier, nor the kind of the route, nor the target is
   read or overwritten here.
5. It calls the adapter through the ordinary entry point `ILogicalFlow<string>.ExecuteAsync` with the adapter's own
   `FlowId` and `ScenarioId` and returns its answer without changes, together with its metrics and
   warnings.

What follows from this for the adapter. The key is present and carries a real typed
decision, therefore the reading of the key falls into the second of its three outcomes (the table of outcomes is in
the section `ProjectWikiTrainingOrchestrator.RunRoutedAsync` above), and the adapter goes through the narrow entry point
`RunRoutedAsync`. The former branch `RunAsync` with the static choice of the topic by the words of the request string
is not called in this case, and in the metrics of the answer `route_decision_source` there is
`retained_request_routing_decision`.

**What it intentionally does NOT do.** It does not declare a metadata key of its own and does not introduce a decision type
of its own: both the key and the type belong to the neighbours. It contains no second router and does not choose the topic by the words of the request
string in any branch. It does not check for an empty request string itself: the admitting
unit does this with its own reason code `PROMPT_REQUIRED`, and a second check like that would make
that unit's own branch unreachable through this path and would replace that unit's reason code with its own.
It does not check the root of artifacts itself: the adapter does this with its own verdict
`ARTIFACT_ROOT_REQUIRED`. The decision field is not read, compared or overwritten,
therefore it is impossible to substitute "the barrier is passed" or any other expected value through this
path.

THE BOUNDARY of what was checked. Exactly two statements are proven: the decision reaches the narrow entry point of the
adapter, and a refusal of the admitting unit is carried with the same reason code and the same text.
It is NOT proven that the adapter receives exactly the OBJECT that the unit returned: a caller
that reassembled an equivalent decision would pass the existing checks. And the caller itself is so far NOT
connected to any product entry point: it is entered only from the checks.

#### The ordinary entry point of the conductor's assistant also passes the decision of the real unit

The ordinary asynchronous entry point of the assistant (`LogicalOrchestratorAssistant.RunAsync(string userRequest,
...)`) after a successful preparation of the request reports the decision of the admitting unit under the same already
existing key `ProjectWikiTrainingFlowAdapter.RetainedRoutingDecisionMetadataKey`. The report
happens when ALL three conditions hold at the same time: an admitting unit is injected into the composition
(an optional injection place of the type `ILogicalUnit<ProjectWikiRequestRoutingInput,
ProjectWikiRequestRoutingDecision>`); the preparation chose exactly the Wiki training scenario; the caller has not yet put a
decision under this key. The unit is asked for the decision on the same text of the
request and is put as a typed object AS IT IS, the copy of the request is made through `with` on
one metadata field. The choice of the scenario does not change in the process, the static pre-route
diagnostics of the preparation stay in place, the evidence of the barrier is not reassembled, and a refusal of
the unit is carried with its own reason code and text.

THE BOUNDARY of what was checked. When the injection place is NOT filled, the behaviour of this entry point stays
the former one as a whole: there is no key, the adapter goes by the former wide branch, and the metrics hold
`static_project_wiki_request_router`. This is exactly how all product callers work today,
because there is no product loader of the snapshot of the trained state yet, and nobody in the product fills the injection
place; the public default factory (`CreateDefault`) does not accept it,
because its signature is locked by an accepted reflection test of the surface. By which public road the product
will fill this place is a question of the slice of the snapshot loader, it is not solved here. In this slice the
place is filled only by a check, through the assembly link `CreateDefaultCore`.

> Note of 17.11.2026 (executor): the paragraph above is kept as historical. The slice of the snapshot
> loader is done: there is now a product loader
> (`42.ProjectWikiDomain/ProjectWikiRequestRoutingSnapshotLoader.cs`), and the injection place
> is filled by the product composition from a setting and not by a check by hand. The details are in the section
> "The product loader of the routing snapshot and its composition entry point" below. The other boundaries
> of this paragraph are in force: the identity of the object is still not proven, the bypass of the ordinary entry point
> by the conductor of the candidate call remains, and the public factory `CreateDefault` of the assistant
> still does not accept the injection place.

The boundaries of what is proven are named completely: the identity of the object is NOT proven (a caller that reassembled an
equivalent decision with the same certificate of the barrier would pass the same checks by value);
only the branch of the report is pinned by a run, while the branches "the scenario is not the Wiki training one", "the key has already been put
by the caller", "carrying a refusal of the unit" and "an empty decision on success" were checked only by reading the code;
and the ordinary entry point is not the only road to the training scenario: the conductor of the candidate call
(`DynamicGraphCandidateInvocationOrchestrator`, lines 225–229) goes to it bypassing the ordinary entry point
and will not ask the admission unit even when the seam is filled.

The call of the unit is protected from exceptions by the same pattern as the call of the conductor: a cancellation that came
as an exception returns the existing cancellation refusal, while any other non-fatal exception turns into an
envelope of refusal with the reason code `REQUEST_ROUTING_UNIT_FAILED` and the human text
`Project wiki request routing unit execution failed.`. This code is returned ONLY when the
injected implementation of the logical unit contract threw a non-fatal exception, and it is distinguishable
from a refusal of the conductor (`ORCHESTRATOR_FAILED`) and from refusals of the request preparation (`EMPTY_REQUEST`,
`ORCHESTRATOR_NOT_CONFIGURED`), therefore the reason is read from the code without parsing the text. Fatal
exceptions are not caught.

Two more boundaries of this protection. The new reason code itself and both of its branches were checked only by reading the code;
they are not pinned by a run. And an implementation of the unit that returned nothing instead of a result envelope
would come out as an exception OUTSIDE this protection; in the product this is unreachable, because nobody fills the
seam, and the real unit does not return nothing, therefore adding such a protection
was rejected in this slice as a change beyond the minimal one.

#### The product loader of the routing snapshot and its composition entry point (17.11.2026)

`ProjectWikiRequestRoutingSnapshotLoader` (42.ProjectWikiDomain —
`ProjectWikiRequestRoutingSnapshotLoader.cs`) is the named product owner of the saved
snapshot of the trained state of the Wiki request router. Before it the injection place of the admitting
unit existed, but there was nothing to fill it with in the product: only a check substituted
the unit.

What it does in human terms. It asks the composition for one setting, the name of the file with the snapshot;
reads the named file; restores the model through the REAL reading entry point of the domain
(`ProjectWikiRequestRoutingTrainableModel.FromSnapshot`); builds the real
`ProjectWikiRequestRoutingUnit` and gives it to the composition under the contract of the level of a logical unit.

| Public member | What it does | Outcome |
|---|---|---|
| `SnapshotPathSettingName` | the name of the composition setting that names the snapshot file (`PROJECT_WIKI_REQUEST_ROUTING_SNAPSHOT_PATH`) | a constant |
| `LoadModel(string snapshotPath)` | reads the named file and restores the trained model | `OperationResult<ProjectWikiRequestRoutingTrainableModel>` |
| `LoadUnit(string snapshotPath)` | the same plus building the real unit | `OperationResult<ILogicalUnit<ProjectWikiRequestRoutingInput, ProjectWikiRequestRoutingDecision>>` |
| `ResolveConfiguredUnit(Func<string, string?> readCompositionSetting)` | answers the composition whether a snapshot is configured | an empty value = "not configured"; otherwise a ready unit or a named refusal |

The codes of the refusal reasons, each distinguishable by its own code: there is no way to read settings
(`PROJECT_WIKI_REQUEST_ROUTING_SETTING_READER_REQUIRED`), an empty path in a direct call
(`..._SNAPSHOT_PATH_REQUIRED`), the setting names an absent file
(`..._SNAPSHOT_FILE_MISSING`), the file cannot be read (`..._SNAPSHOT_READ_FAILED`), the content is not
a fit snapshot (`..._SNAPSHOT_INVALID`).

Where the product calls it. The only assembly link of the composition
`DynamicGraphLogicalOrchestratorRuntime` (15.OrchestratorModel —
`DynamicGraphLogicalOrchestratorRuntime.cs`, closed `CreateDefaultImplementation`) asks the
loader this one question and carries the answer into the already existing injection place of the link
`LogicalOrchestratorAssistant.CreateDefaultCore`. The public product entry points of this composition
(`CreateDefault`, `CreateDefaultWithEdgeAuthorityPreload`) read the setting from the environment in the same
way in which the product host reads settings; their signatures did not change, and the accepted reflection
test of the public surface of the composition stays in force.

The truth about the new named entry point of the composition, in one sentence: `CreateDefaultWithCompositionSettings`
is an **internal** entry point, it serves the seam of a check (which needs to prove BOTH a filled AND an empty seam without
editing the state of the whole process), the public surface of the composition is locked by an accepted reflection
test, and the ordinary product path is closed NOT by it but by the common implementation of the assembly
`CreateDefaultImplementation`, into which the public default entry point gives the reading of the environment. Such a
technique has already been accepted in this assembly: the same internal seam of a check with a locked public
surface is described in `DynamicGraphMachineCompositionFactory.cs:60`.

What follows for the ordinary entry point. When the setting is named and the snapshot has been read, the ordinary entry point of
the assistant (`LogicalOrchestratorAssistant.RunAsync(string userRequest, ...)`) reports the
decision of the real loaded unit under the existing key
`ProjectWikiTrainingFlowAdapter.RetainedRoutingDecisionMetadataKey`, the adapter goes through the narrow
entry point `RunRoutedAsync`, and the metrics hold `route_decision_source =
retained_request_routing_decision` together with the certificate of the barrier of the state by which the
decision was made. When the setting is not named, the seam stays empty and all the behaviour is the former one:
`static_project_wiki_request_router` and `route_decision_gate_evaluation_id = none`.

**WHAT IS NOT PROVEN BY THIS, named completely.**

- There is NO snapshot of the trained state published through the publisher. The check writes the file from a
  fixture of a deferred decision; there are zero lessons in this slice.
- The quality of training is NOT proven and the admission of the decision is NOT obtained: the barrier of the held-out check is closed,
  the decision is honestly deferred, there are zero training rows, the verdict is
  `ROUTED_REQUEST_ROUTING_DECISION_NOT_ADMITTED_FOR_TRAINING`. The deferred case proves the
  admission/refusal BEFORE training and not a positive result of training Wiki.
- The path from a real `Program` of the product host is NOT proven. It is important to name the reason exactly:
  the setting need NOT be passed to anybody: the composition itself reads the environment of the process, therefore the
  callers above the facade (`DynamicGraphLogicalOrchestratorComposition`,
  `DynamicGraphLogicalOrchestratorProfileCatalog`, `DynamicGraphMachineCompositionFactory`)
  get a filled seam automatically as soon as the environment variable is set.
  The unchecked boundary is another one: not a single run goes through the public entry point with the environment
  variable set; this wiring is pinned only by reading the code. Raising the composition from a
  real `Program` stays separate work.
- The widening of the working set of labels from 15 to 17, `LabelIndex`, the decoder and the migration of the snapshot were NOT done
  in this slice: the publication of this part is held back by a separate decision.
- The identity of the object is NOT proven: the checks compare values, therefore a composition that assembled an
  equivalent decision with the same certificate of the barrier would pass the same checks.
- The refusal branch "a configured snapshot with an assembly link that does not accept the unit"
  (`PROJECT_WIKI_REQUEST_ROUTING_UNIT_UNSUPPORTED_COMPOSITION`) was checked only by reading the code.
  Its reachability is narrowed to what is proven: through the INTERNAL entry point of the settings it is unreachable (it
  leads exactly into the assembly link that has an injection place), while through the PUBLIC entry points it is
  REACHABLE: all four give the reading of the environment into the same single implementation of the assembly.
- A consequence of the setting named directly: switching on the environment variable turns the public
  entry point with the source of graph outputs (`CreateDefault` with the argument `dynamicGraphNodeOutputSource`) and the
  public entry point with barriers loaded in advance (`CreateDefaultWithEdgeAuthorityPreload`) into an
  unconditional refusal in the same process. Today these two entry points are not called in the product, only
  checks call them, therefore this is a trap laid in the contract and not an active breakage.

### REMOVED contracts (Phase 37 — must not be re-added)
- `PromptFlowIndex` — removed; replaced by `PromptFlowGroundingModel`
- `GenerationRouteMode.KnownFlowRetrieval` — removed
- `RetrievalSource` — removed
- `_flowIndex` field — removed

`FlowReferenceDetector` is NOT a runtime component — build-time corpus/audit tool only.

---

### The routing barrier: the trusted threshold and both roads of loading (2026-11-03)

(The row of the priority 4 queue about the ordinary routing path; it does not require the owner's decision.)

**What was wrong.** The barrier of the held-out check of the trainable routing model
compared three observations with thresholds that had arrived **together with the snapshot**
(`gateEvidence.Minimum...`), while the trusted thresholds of the file, 0.95, 1.0 and 0.85, did not
take part in the comparison at all: only an empty barrier was filled with them. A snapshot with its own zero
thresholds and the flag "passed" opened the route with any observations. Whether the numbers are
finite was not checked for the observations or for the thresholds, therefore plus infinity was
"greater than any threshold" and passed the barrier, while "not a number" gave a refusal without naming the field.

**What it became.** The decision is made by the check itself, in four steps: the observations must be
measured numbers; the saved thresholds must match the current policy
(being finite does not by itself make a threshold permitted); the saved "passed"
flag can only **forbid**; the comparison goes with the trusted thresholds of the file.
The refusal reason names the exact field, and the common former marker is kept first, so that the
former readers of warnings keep seeing it.

The markers of a refusal of the barrier: `request_routing_gate_route_accuracy_not_measured`,
`..._wrong_annotation_rate_not_measured`, `..._average_confidence_not_measured`,
`request_routing_gate_route_accuracy_threshold_untrusted` (and two more of the same kind for the two
other thresholds), `request_routing_gate_not_passed_in_snapshot`,
`request_routing_gate_route_accuracy_below_gate` (and two more of the same kind).

**Both roads of loading the plan machine are named and are checked before the state is changed.**

| Road | Entry point | The right to assign "passed" |
|---|---|---|
| the transfer record | `ImportAsync` → `CreateImportedEvaluationGate` | assigns from the numbers: the provenance of the number has already been checked by the creator |
| the checkpoint | `LoadCheckpointAsync` → `ImportCheckpoint` | does not assign: the saved flag can only forbid, and a claimed one must be confirmed |

The common validator of the evidence is one for both roads: the accuracy must be a measured
number, lie in the segment from zero to one and be not below the current threshold 0.75,
the same one as the local evaluation has. A claimed "passed" that its own numbers do not
confirm is rejected with the code
`IMPORTED_EVALUATION_GATE_CONTRADICTS_EVIDENCE` **before** any change of the live
state, therefore the former state and answers remain, and new references to the evaluation do not
appear. An honest low result does not forbid the loading: it simply does not become a
passed barrier.

**Why this matters exactly here.** Lower in the code `GetLastPassedEvaluationGate` and
`GetExportAccuracyFromGate` read **only** the "passed" flag: on its basis the
reference to the checkpoint and the reference to the passport of the model are signed as checked by the evaluation, and the
accuracy of the export is given. That is why the saved flag was the authority, and that is why its confirmation
by numbers stands before the change of the state.

**What had already been closed before and was not rewritten.** The road of the transfer record had
its own validator of provenance: an unmeasured accuracy, a non-positive accuracy, references from an
unchecked base and an absent identification of the evaluation were rejected before this edit too. What was open
there was the order of changing the state and the value of the threshold: any positive accuracy was
declared passed.

Checks: `Tests/ExperimentFixes/RoutingGateTrustedThresholdTests.cs`: the ordinary path through
`ProjectWikiRequestRoutingUnit.ExecuteAsync` with an input snapshot and the ordinary members of the plan
machine. The neighbouring check of finiteness from another publication does not close this item: it has
its own entry point and its own proof.

### The generalized mode: the learned text of the plan reaches the answer on an exact match of the request (2026-11-03)

(A transfer from experiment one hundred and eighteen; it does not require the owner's decision but leaves one finding for the owner,
see the end of the section.)

**What was wrong.** The assembly of the answer of the generalized mode (`TrainedRouteComposerUnit.RenderMode2Plan`)
ended with a line with the name of the mode and returned the text. Of the chosen lesson only its
**number** got into the answer, the line `style_source=<number of the pair>`. Not a single word of the learned plan ever
stayed in the body, with any training and any match of the request. The neighbouring learned mode
(`RenderLearnedFlowPlan`) puts the body of the plan verbatim through `SerializeChosen`, that is, the product already had
the way of writing; it simply was not applied on the generalized road.

**What the experiment measured.** Two arms, one factor replaced, the text of the plan of one pair. In the learned mode
the replacement changed the body of the answer: 0 answers of 2 with the text of the lesson became 2 of 2, while for the control request
the bodies of the arms matched byte for byte. In the generalized mode the bodies of both arms matched for **both** requests, and the
learned text did not reach them even once, 0 of 2; only the reference to the number of the lesson stayed in the body. An edit of a
copy of one method brought the text to the body on an exact match of the request and showed no deterioration on the other
requests.

**What it became.** On an exact match of the request with the request of the chosen lesson, the saved
text of the plan of this lesson is added to the body in the same product way of writing as in the learned mode.
The former lines stay in their places and higher in the text: the edit **adds and does not replace**.

| Where | What it does | The right to the body of the plan |
|---|---|---|
| `RenderLearnedFlowPlan` | the learned mode | always puts the body; not touched by this edit |
| `RenderMode2Plan` | the generalized mode | puts the body **only** on an exact match of the request |
| `RenderHumanExplanation` | the mode of human explanation | does not put the body; it was not measured by the experiment and not touched by the edit |

**The triggering condition, named as it actually is.** In the experiment this is "an exact match of the request". In the product
there was no such notion at all before the edit: the only measure of closeness of a request to a lesson is the share of common words
in the search for the nearest example (`OrchestrationKnnStore.Jaccard`). Therefore the condition was introduced as a separate
method:

| Member | What it compares | What it is **not** |
|---|---|---|
| `TrainedRouteComposerUnit.IsExactPromptMatch(prompt, lessonPrompt)` | the texts of the requests after collapsing spaces to one and converting to lower case | not a measure of similarity and not a new threshold: a match is either exact or there is none |

The condition is **intentionally stricter** than the existing measure of closeness. For a request with the same words in another order
the share of common words equals one, and the search chooses the same lesson, but there is no exact match, and such a
request does not receive the body of the plan. An absent text does not break the comparison: the reduction to one line turns
the absence into an empty string.

**Which mode is limited by what.** That a lesson belongs to a mode is ensured by the **caller** and not by the assembler:
`OrchestrationPlanMachine.GeneratePlanAsync` looks for the nearest example as
`FindNearest(prompt, PairMode.Mode2Generalization)` in the storage of the generalized mode. The storage itself does not filter by
mode, the filter comes as a parameter. Therefore "the same mode" here is a property of the place of the
call, and when a second caller appears this condition has to be named anew.

**What the edit does not cure.** A request without an exact match still receives only the number of the lesson:
there is no generalization here to requests that are similar and do not match. Subject accuracy of the answer is not
promised by the edit: if a lesson teaches a wrong plan, this will now become visible in the body and will not hide behind a number.
The mode of human explanation names the number of the lesson instead of the content in the same way as the
generalized one did, and it stays open.

**A consequence for the local evaluation, from the code and not measured by a run.** `OrchestrationPlanMachine.EvaluateAsync`
counts a row if the body of the answer contains the expected answer. Before the edit an evaluation row that expected the
content of the plan could not be counted on the generalized road with any training: the body of the plan was not there
at all. Now it is counted on an exact match of the request. This is a conclusion from reading the code; there was no run
of the evaluation, the shares were not measured.

**A finding for the owner's decision, not closed by the edit.** On an exact match of the request the generalized mode
still calls itself `generalized_non_lookup`, "generalized, not a search by match". Exactly in the
case that the edit adds, this name becomes inaccurate. The renaming is a product decision of the
owner.

Checks: `Tests/ExperimentFixes/GeneralizedModePlanBodyTests.cs`: along the ordinary path through
`OrchestrationPlanMachine.GeneratePlanAsync` with one learned lesson of the generalized mode, plus a direct
comparison of the strictness of the condition with the share of common words in `OrchestrationKnnStore.FindNearestWithScore`.

## 26.TrainableRouter — `TrainableRouter.dll`

### TrainableRoutingFlow
```csharp
// Implements ILogicalFlow<RoutingRequest>; FlowId = "trainable-routing-flow"
Task<OperationResult<UnitScoringResult[]>> ScoreAsync(RoutingRequest request, CancellationToken ct = default)
Task<OperationResult<RoutingDecision>> RouteAsync(RoutingRequest request, CancellationToken ct = default)
Task<OperationResult<LogicalFlowResult>> ExecuteAsync(LogicalFlowRequest<RoutingRequest> request, CancellationToken ct = default)
```
Input: `RoutingRequest` with prompt, task slice, optional direction/domain hint, candidate unit IDs, and context.
Route gate: `RoutingFlowThresholds.MinimumRoutingConfidence` and `MinimumScoreGap` must both pass before a scored unit becomes `ChosenUnitId`.
Knowledge edge: low confidence or ambiguous top-two score gap returns `RoutingDecision.KnowledgeEdge=true`, `ChosenUnitId=null`, preserved `RankedCandidates`, `RoutingScoreGapEvidence`, and `RoutingKnowledgeEdge` reason evidence. `ExecuteAsync` surfaces `OverallVerdict="ROUTING_KNOWLEDGE_EDGE"` and does not claim target-unit success.
Locator boundary: `DistributedRoutingBootstrap.RouteAndLocateAsync` returns `OperationResult.Fail(..., "ROUTING_KNOWLEDGE_EDGE")` before calling `IRemoteUnitLocator.LocateAsync` when the routing decision is a knowledge edge.
Training runner behavior: `RoutingTrainingRunner` records knowledge-edge cases and decision evidence, but does not count them as accepted/correct routes and does not turn them into accepted DPO pairs.
Profile metadata boundary: `RoutingProfileTrainer` learns keywords from `RoutingTrainingExample` rows, but role, domain, baseline prior, allowed inputs, confidence floor, and provenance must come from `RoutingUnitMetadataRegistry`. Unknown unit IDs fail with `ROUTING_UNIT_METADATA_REQUIRED` unless explicit general metadata is registered. The default orchestration curriculum supplies explicit registry entries for orchestration, translation, and documentation units.

### Routing profile metadata records
```csharp
record UnitRoutingMetadata(string UnitId, string Role, string Domain, string[] AllowedInputs, double ConfidenceFloor, string MetadataSourceRef, double BaselinePrior = 0.0)
record UnitScoringProfile(string UnitId, string UnitRole, string DomainTag, string[] Keywords, string[] AllowedInputs, double ConfidenceFloor, string MetadataSourceRef, double BaseScore = 0.0)
```
`UnitScoringProfile` carries metadata provenance so a published profile snapshot does not hide why a role/domain/floor was assigned. Unit-id substring inference is not a runtime metadata source.

### Routing decision evidence records
```csharp
record RoutingFlowThresholds(double MinimumRoutingConfidence, double MinimumScoreGap, string ThresholdsRef)
record RoutingScoreGapEvidence(string TopUnitId, string? SecondUnitId, double TopScore, double? SecondScore, double ScoreGap, bool MeetsMinimumScoreGap)
record RoutingKnowledgeEdge(bool KnowledgeEdge, string ReasonCode, string Explanation)
record RoutingDecision(string RequestId, string? ChosenUnitId, UnitScoringResult[] RankedCandidates, double Confidence, string Reason)
record RoutingDecisionRecord(string RunId, string RequestId, string Prompt, string TaskSlice, string ChosenUnitId, double ChosenScore, UnitScoringResult[] RejectedCandidates, string CorrectReason, string WrongRouteConsequence, DateTimeOffset DecidedAtUtc)
```
`RoutingDecision` and `RoutingDecisionRecord` carry `KnowledgeEdge`, `ScoreGap`, and `ThresholdsRef` properties so later DPO repair can tell why a route was not accepted.

---

## 27.TranslationDomain — `TranslationDomain.dll`

Active training domain for RU↔EN and HE↔EN translation. Declared in `27.TranslationDomain/`.
Implements `ILearningMachine<TranslationDomain>` (from `00.Core/LearningMachineContracts.cs`, namespace `AgentInfrastructure.Logical`).

### TranslationMachine
```csharp
// Implements ILearningMachine<TranslationDomain>
// Three trainable units: SemanticTokenizerUnit, ExecutorUnit, QualityVerifierUnit
Task<OperationResult<LearningBatchResult>>      TrainBatchAsync(LearningBatch<TranslationDomain> batch, CancellationToken ct = default)
Task<OperationResult<LearningBatchResult>>      TrainStructuredBatchAsync(TranslationLearningBatch batch, CancellationToken ct = default)
Task<OperationResult<LearningEvaluationResult>> EvaluateAsync(LearningEvaluationSet<TranslationDomain> evalSet, CancellationToken ct = default)
Task<OperationResult<LearningMachineExport>>    ExportAsync(CancellationToken ct = default)
Task<OperationResult<bool>>                     ImportAsync(LearningMachineExport export, CancellationToken ct = default)
Task<OperationResult<ILogicalOrchestrator>>     GetOrchestratorAsync(CancellationToken ct = default)
bool                                            HasStructuredTrainerFor(string unitId)
const string                                    StateVersionMetricKey = "state_version"
```
Implemented by: `TranslationMachine` (`27.TranslationDomain/TranslationMachine.cs`)
Test status: 44 tests passing as of phase 24 (2026-05-29, commit `a5e74154`)

**Delivery of a confirmed correction to a trainable unit** (2026-11-09, section
R34-FB of the card of the correcting lesson and of the address of the transition).

What was broken. The pair "fit answer / rejected answer" checked by the arbiters was
assembled by the product and RETURNED to the caller as data
(`22.AgentAlgorithms/Pipeline/InternalFirstAiSupport.cs`). The assigned
translation unit did not receive it, that is, the correcting answer did not
become a lesson: the model did not change its answer.

`27.TranslationDomain/TranslationCorrectionLearningAdapter.cs` closes exactly
this gap. `BuildLesson` converts one confirmed correction
(`TranslationVerifiedCorrection`) into one lesson of the form that the
existing recipient of training reads, and writes NOTHING; the whole admission stands
here. `DeliverAsync` gives this lesson into the existing
`TrainStructuredBatchAsync` of the assigned unit. There is no new memory of translations.

The admission before the write names the refusals one by one:
`CORRECTION_WITHOUT_VERIFIED_ANSWER` (a refusal of the check without a checked
right text does not create a lesson), `REJECTED_EQUALS_VERIFIED_ANSWER`,
`REJECTED_ANSWER_SUBSTITUTED_BY_SOURCE` (an untranslated source stands in the place of the given
answer), `VERIFICATION_PROVENANCE_REQUIRED`,
`UNKNOWN_LEARNING_RECEIVER` and `CORRECTION_LESSON_NOT_APPLIED`.

`HasStructuredTrainerFor` exists for the sake of the last two. The receiver of batches
SILENTLY skips a row with an unknown recipient: the batch is declared successful,
the row counts as learned, while the number of promoted units is zero, so the lesson reached
nobody. The reading request makes it possible to ask about the recipient BEFORE the write; it does not
change the behaviour of the receiver itself.

Boundaries. This is NOT a common feedback mechanism and NOT a ready common feedback
adapter: a pair is delivered to one named unit. There is no global
router and no automatic teacher here: the decision "to deliver" is
made by the calling side, and an automatic link between the producer of a pair and the
domain recipient has not been created. A repeated delivery of one lesson identifier
stays an explicitly open prerequisite: the recipient's contract for this has not been named yet, and
a silent merge by text instead of the identifier is forbidden.

Coverage: `Tests/TranslationCorrectiveLearningTests.cs`: five supports of non-emptiness and
six deciding checks, including the panel "the answer before the delivery / the answer after" through
the real product reader and a proof that the memory of the neighbouring
units did not change.

**An atomic batch and an agreed publication of the version of the state** (2026-11-02,
the fourth item of the addressed repair plan after the merge). The machine keeps one
mutable reference to an immutable published version of the state: the inference flow,
the trainers of the units, the typed units, the version number, the accuracy, the history of
training and the identifications of the training rows lie in it together.

`TrainStructuredBatchAsync` trains a batch on a private copy of all mutable
parts, performs the assigned measurement on the held-out rows on this same copy
and publishes a new version by one replacement of the reference. Therefore a batch is applied
as a whole or not at all: a failure of a row inside training leaves no accepted half,
and the state need not be restored from outside.

**Publication is conditional on the version that was read** (2026-11-02, an audit finding about the loss of
the edit of one of two writers).

An atomic replacement of the reference does NOT by itself protect against the loss of an update.
The consistency of every separate publication was kept before too (a reader
never saw a half-ready graph), but two writers that had read version seven
each prepared their own version eight and each published it, and the work of the first
disappeared without a trace and without a refusal.

Now the publication is performed by a comparison with the expected base: if the version has moved
forward, no write happens, the live state stays the former one, the trained
candidate is kept, and repeated training is NOT launched automatically: a repeated
attempt is a separate decision of the caller.

```csharp
int CurrentStateVersion { get; }        // the number of the published version, visible from outside
Task<OperationResult<LearningBatchResult>> TrainStructuredBatchAsync(
    TranslationLearningBatch batch, CancellationToken ct = default,
    int? expectedStateVersion = null)   // optional optimistic locking
Task<OperationResult<LearningEvaluationResult>> EvaluateAsync(
    LearningEvaluationSet<TranslationDomain> evalSet,
    CancellationToken ct = default)     // a MEMBER of the contract: exactly two arguments
Task<OperationResult<LearningEvaluationResult>> EvaluateAtVersionAsync(
    LearningEvaluationSet<TranslationDomain> evalSet,
    int? expectedStateVersion,          // the version named by the caller for the measurement
    CancellationToken ct = default)
```

**Why the measurement has two entry points and not one argument** (2026-11-03, the repair of a broken
implementation of the contract). Training of a batch (`TrainStructuredBatchAsync`) is a method
of the translation domain itself, therefore the optional version argument stands last in it
and breaks nobody. The measurement of quality is a MEMBER of the contract of the trainable
machine, and its signature must match the declared one verbatim. In C# a method with an
extra argument, even an optional one, does NOT implement an interface member: the signature
must match and not only the name. The former edit added a third
argument to the measurement, and the translation machine stopped satisfying the contract: the domain stopped
building. The experiments do not check the build of the translation domain, therefore the breakage
reached the branch unnoticed.

Therefore the version check at the measurement lives in a separately NAMED method and not in an
overload by the number of arguments: optional arguments together with overloads give an
ambiguous call. The member of the contract delegates to it with an empty expected
version, therefore the former callers work without edits. When the argument is named,
training or measurement will not begin on another version, and the refusal names both
values.

A trap for this class of breakage:
`Tests/ExperimentFixes/TranslationMachineContractSignatureTests.cs` assigns the
machine to a variable of the type `ILearningMachine<TranslationDomain>` and calls through it
all five members. Such an assignment does not compile when the signature diverges, and the
divergence fails at the build of the checks and does not travel into another project.

**The measurement is bound to the version that was measured.** Before, the measured accuracy
was written on top of the freshest version. The argument was reasonable (not to throw
back a publication that passed during the measurement), but the consequence is worse than the disease:
a number taken from the old state was attributed to the new version, that is, quality
was declared about something that nobody had measured. Now the write is conditional on the measured
version, and on a divergence a refusal with both identities is returned.

The refusal codes of the state version:

- `STATE_VERSION_CHANGED_DURING_TRAINING`: the version has moved forward since the moment
  when the writer read its base; the publication is cancelled;
- `MEASURED_STATE_VERSION_CHANGED`: one version was measured, while someone tries to write the number
  to another one; there was no write.

Acceptance: `Tests/ExperimentFixes/TranslationStateVersionLostUpdateTests.cs`:
four checks: two writers from one version (the second is rejected, the work of the first is
whole and is read by an ordinary reader); a measurement taken for one version is not
written to another; on a refusal of publication the live state is not touched, the history
of training did not grow and there was no repeated training; a lawful single publication
still passes, including by the former call without a version condition.
The negative checks go through the real mechanism of publication: the version number is read
by a public property, and the version condition is an ordinary product argument available to
any caller and not a substituted seam for a check.

The refusal codes of a batch:
- `BATCH_ROW_UNREADABLE`: the text of the row is not parsed as a JSON document
  (JavaScript Object Notation, a text format for recording data); the check goes
  before training;
- `BATCH_ROW_TRAINING_FAILED`: the row is unfit under the type contract of its
  recipient of training (for example, a value outside the enumeration of concepts); the refusal carries the
  identification of the guilty row, its recipient, the batch and the real reason of the failure;
- `BATCH_STAGING_FAILED`: the private copy of the state could not be assembled;
- `BATCH_ROW_CHOSEN_OUTPUT_NOT_OBJECT`: the text of the right answer of the row is correct
  as a document, but its root is not an object: an empty array, a number, a string or true.
  The sentence pattern cannot be read from such a value. The refusal is controlled and
  happens before the private copy is assembled, therefore the state of the translator does not change.
  An empty value (`null`) is NOT rejected with this code: this is the former permitted
  silent skip of the trainer with the ordinary accounting of an accepted batch.

**The check of the kind of a value before a property is read** (2026-11-02, an audit finding on
my own edit). The kind of the value of the root of the parsed document is checked BEFORE any
property is read. Before, the pass read a property of the root at once: for a correct
value that is not an object the parsing library throws the exception of an invalid
operation, while only the exception of parsing the text was caught; therefore on such an
input the whole pass fell, and it never got to its own refusal on a collision of
keys. The check of the kind was preferred to a wider catch: a catch masks, while the
check of the kind makes it possible to name the actual kind in the refusal reason.

The same class of protection was added in two more places of the translation layer found by a sweep:
the loader of the seed corpus (`SeedCorpus/TranslationSeedCorpusLoader.cs`, a line
of the file can be a correct document and not an object) and the reading of the passport of the training
data (`TranslationTrainingDataArtifactStore.cs`). In the canonical calculator of the
key, the constructor of batches and the trainable units there are no property reads at all,
so there is nothing to protect there. The other reads in the layer had already been protected by a check of the kind
higher up the flow.

Acceptance: `Tests/ExperimentFixes/TranslationBatchChosenOutputValueKindTests.cs`:
three inputs: an empty array (a refusal with the named kind and without a publication), an empty
value (the former skip of the trainer and the ordinary accounting of the batch), an ordinary object
(a collision of keys is still detected).

`GetOrchestratorAsync` gives out a conductor with a resolver of the current version: a conductor
given out BEFORE a publication works with the new version after it. The version is resolved
exactly once for every `RunAsync`, and its number is returned in the readings of the
flow result under the key `StateVersionMetricKey`, therefore the answer shows
which version of the state served it.

Acceptance: `Tests/TranslationBatchAtomicVersionPublicationTests.cs`; the launcher
of the run and the saved outputs are in `Tests/BatchAtomicPublicationGate/`.

**A single working key of a lesson and a separate provenance** (2026-11-02, the fifth item of the
addressed repair plan after the merge, sub-steps (a) and (b)).

The working key of a lesson is the string of the structural address under which the lesson is put into the memory
at training and by which it is searched for in ordinary reading. The key depends only on the
meaning and the structure of the text. The provenance of the lesson, the number of the training pair, lives
in a separate field of the training row and is not present in the key.

```csharp
// 27.TranslationDomain/TranslationSemanticKey.cs
static class TranslationSemanticKey
{
    const int    SchemaVersion       = 2        // the key is canonical, the provenance is separate
    const int    LegacySchemaVersion = 1        // the key could carry a segment of provenance
    const string ProvenanceSegmentPrefix = "PAIR:"

    string               Compose(string? structuralAddress)   // assemble the canonical key
    string               Canonicalize(string? semanticKey)    // remove the segments of provenance
    bool                 CarriesProvenance(string? semanticKey)
    IReadOnlyList<string> ExtractProvenance(string? semanticKey)
}

// 27.TranslationDomain/TranslationUnitContracts.cs: two fields of a training row
record TranslationLearningExample(
    ...,
    string? PairId = null,                                   // the provenance of the lesson
    int? KeySchemaVersion = null)                            // the form is derived if it is not named
```

The canonical key is computed in ONE way by all readers of a lesson:

| Reader (human name) | Where it computes the key |
|---|---|
| The constructor of training batches (the writer) | `TranslationStructuredBatchBuilder.BuildGeneralBatch`: `Compose` |
| The memory of nearest neighbours | `ExecutorUnit.TrainOnExample` at writing, `TranslationKnnStore.ImportCheckpoint` at loading |
| The parser of meaning | `SemanticTokenizerUnit.TrainOnExample`, `Tokenize`, `ImportCheckpoint` |
| The executor | `ExecutorUnit.TrySelectKnnCandidate`: `Canonicalize` of the full, the prefix and the structural keys before the cascade; `Execute` chooses the branch without taking the provenance into account |
| The quality checker | `QualityVerifierUnit.TrainOnExample`, `Verify`, `ImportCheckpoint` |

`Canonicalize` removes only the segments of provenance, whatever their place.
The current constructor stores `PairId` separately and adds a checked
`RULE:TENSE=PAST`. In a presented old key `RULE:TENSE_PAST` is kept
verbatim, also after `PAIR`: cutting off the whole tail would destroy the rule.

Loading a checkpoint of the former form brings the keys to the canonical form in
memory; the checkpoint file itself is only read and stays reproducible.

The new refusal code:

- `TRANSLATION_SEMANTIC_KEY_COLLISION`: two different rows took one working
  key with incompatible content. It arises in two places, and both times BEFORE a single
  write into the live state: at training a batch (`TranslationMachine.
  ValidateStructuredBatchKeysDoNotCollide`, before the private copy is assembled) and at
  loading a saved memory (`ValidateCheckpointStructure`, before the values are
  carried over). The refusal reason names the key itself, both row numbers, both
  provenances and both incompatible sentence patterns.

The confidence threshold `0.60` (`ExecutorUnit.EnRuOrdinaryKnnMinimumSourceSimilarity`)
is tied to the DIRECTION English→Russian and to the absence of known semantic
concepts in the parse and not to the provenance of the key. Where there are semantic concepts,
the already permitted floor `0.0` is kept; the threshold does not become a common ban.
Before, the presence of a stray segment of provenance in the key by itself led an ordinary row
into the branch without a threshold; this hole no longer exists.

The Q02 correction of 4 November: the cascade reads the same canonical addresses under which
the memory writes and restores lessons. The internal observation `BeforeKnnSourceFloor`
passes a copy of the candidates really found, only for reading, before the separate
threshold of the executor. The thresholds of the cascade itself `0.35/0.25/0.35` are kept; the semantic
branch with the floor `0.0` does not cancel these admission thresholds. The checks distinguish an empty
search, a found candidate and a refusal of the ordinary direction at a share of common words of `0.40`.

The acceptance of the old form of semantic keys uses an explicitly artificial record with `PAIR`
and keeps the current topic memory of version 2. This is not a promise to restore the topic
from an old source-only map. The sensitivity check changes only the value of the
`TopicSourceMap` used and repeats the ordinary answer of the same loaded machine;
there is no training of the target machine, the source text and the gold stay as they were.

A named remainder that is NOT a part of this repair: besides the provenance, the key of a lesson
carries checked grammatical marks (`RULE:...`), which the raw parser does not put into the
signature: it keeps its marks in a separate field of the parse. This is a second
carrier of the same class of divergence, and it requires its own work order with a
measurement: the marks of the writer come from the markup of the pair checked by a human, while the
marks of the parse come from rules, and nothing ensures that these two sources
match.

**The declared form of the key is compared with the data** (2026-11-02, an audit finding on
the same edit). The field `KeySchemaVersion` became optional: an empty value
means "not named", and then the form is DERIVED from the content of the key by the method
`TranslationSemanticKey.DeriveSchemaVersion`: if there is a segment of provenance, the
form is the former one. If the row NAMED the form and it contradicts the key, the batch
is rejected with the code `BATCH_ROW_KEY_SCHEMA_VERSION_MISMATCH`, and the reason names both
values: the declared one and the derived one. Before, the field had the default value
"canonical", and a row with an old key was silently marked as migrated: this
was a lie about the data. The former contract of the writers is not broken: a row without a named
form passes as before. Neither the helper calculator nor the field of the record itself
is a migration.

Acceptance: `Tests/ExperimentFixes/TranslationPairTailSignatureLearningTests.cs`.
The state "before" is reproducible at the head `36866e5bcf0`.

Two corrections in the acceptance itself based on audit findings:

- **the existence of a candidate is proven before the comparison with the threshold.** The former
  check of the threshold stated at once "there is no answer from the memory", and such a statement
  would pass also with an empty set of candidates, with nothing to compare. Now the
  check first proves that a candidate exists and is reachable by ordinary
  reading at a share of common words of one, and only then shows that at a share of
  0.40 it is the threshold of the direction that rejects it: 0.40 is above the admission threshold of the cascade
  0.35 and below the threshold of the direction 0.60;
- **the schema and the behaviour of the loaded object are checked separately.** The statement about
  the form of the saved signature is moved into its own check. Before, it stood
  inside the behavioural check and would have stopped it before the access to the
  restored reader, that is, the behaviour of the loaded object would actually
  have stayed unchecked. A failure of one check no longer hides the other.

### TranslationRoutingFlow
```csharp
// Implements ILogicalFlow<TranslationRoutingRequest>
// FlowId: "translation-routing-flow"
// Registered in LogicalOrchestratorAssistant.CreateDefault()
Task<OperationResult<LogicalFlowResult>> ExecuteAsync(LogicalFlowRequest<TranslationRoutingRequest> request, CancellationToken ct = default)
```
Input: `TranslationRoutingRequest(SourceLanguage, TargetLanguage, TopicDomain, InputText)`
Adapters: RU_EN, EN_RU, HE_EN, EN_HE (in `TranslationDirectionAdapters.cs`)

### Translation DPO reproducibility context

`11.DPO/DpoTrainingReproducibilityContext` is the neutral contract that carries
the ModelServer-owned training context into Translation DPO without making
`27.TranslationDomain` depend on `44.DesignConversionDomain`.

```csharp
record DpoTrainingReproducibilityContext(
    int SchemaVersion,
    ulong RootInitializationSeed,
    string TrainingConfigurationFingerprint,
    string RandomDerivationScheme,
    string InitializationDomain,
    string DropoutDomain,
    string PolicyStreamDomain,
    string ReferenceStreamDomain,
    string FreshLoadStreamDomain,
    string ReproducibilityScope)

record DpoTrainingReproducibilityEvidence(
    DpoTrainingReproducibilityContext Context,
    string ContextSha256,
    IReadOnlyList<string> EvidenceRefs)
```

The coordinator adapts the server random context to this DPO contract and passes
it into `TranslationDpoTrainEvaluateRunnerOptions` and
`TranslationDpoCheckpointLifecycleRunnerOptions`. The runner rejects missing,
invalid, or mismatched context before corpus access, output/checkpoint path
creation, model factories, mutation-admission lease requests, and report writes.

New reports write nullable `ReproducibilityEvidence`. Nullable keeps old JSON
readable, but continuation treats missing evidence as not continuable because it
cannot prove which server seed/config created the initial checkpoint. This
contract currently protects authority and reporting; bit-identical checkpoint
proof and seeded adapter preparation remain the next reproducibility slice.

### TranslationKnnStore — FindNearestCascade
```csharp
// KNN (K-Nearest Neighbours) lookup cascade for translation unit inference
// Full → Prefix → Structure → BootstrapFallback
OperationResult<TranslationKnnMatch> FindNearestCascade(string structuralSignature, string directionTag)
```
Error codes on similarity guard violation: `TRAIN_HELDOUT_OVERLAP`, `TRAIN_HELDOUT_SIMILARITY_OVERLAP` (≥70% Jaccard token overlap)
Declared in: `TranslationTrainedUnits.cs`

Source-overlap floor applied on every tier before the neighbour cap: the
full-signature tier uses the broad floor `SourceAwareBroadSignatureSimilarity`
(0.35), the prefix tier uses `SourceAwarePrefixSimilarity` (0.25), and the
structure tier uses the broad floor again. Overlap is the share of the query's
informative words that appear in the stored source. The full tier previously had
a floor of zero whenever the signature looked detailed, so it returned the first
stored pair of that shape regardless of its words; a structural signature proves
only that two sentences are built alike, never that they are about the same
thing. A tier that admits nothing falls through to the next tier rather than
ending the search, and training stores every learned pair under all three
addresses, so a paraphrase refused by the full tier at 0.35 is still answered by
the prefix tier at 0.25: raising the full floor loses no correct answer. A query
that retains no informative word after the low-information filter is refused by
every floored tier, and so is a call that supplies no query source text.

An optional trailing `candidatePredicate` lets the caller say which stored pairs
it can actually use. It is applied inside each tier BEFORE the neighbour cap, so
the cap keeps the first k of the pairs that already passed admission, and a tier
left empty by admission falls through to the next tier instead of ending the
search; passing nothing keeps the previous behaviour. `ExecutorUnit` supplies its
FULL admission, so a tier holding nothing but unusable pairs no longer reports
"nothing learned" while a usable answer sits one tier down, and a usable entry
standing behind unusable ones in the same tier is now reachable. The tier-stop
decision is taken on the admitted result, not on the capped one. Admission covers
both halves of the caller's judgement: the target must be non-empty and usable for
the direction, and the stored source must meet the caller's source-overlap floor.
No candidate is reordered and no threshold value changed — the executor's ordinary
English→Russian floor is still 0.60 and the lawful semantic branch still has a
floor of zero; only the place where the floor is asked moved.

Historical wording (first transfer, until 9 November 2026, kept on purpose):
"It is applied to each tier's already-ranked and already-capped result ... Because
the filter runs after the neighbour cap, a usable entry that the cap already
dropped is still unreachable, and no candidate is reordered or re-admitted." That
was the real, honestly stated boundary of the first transfer; the assigned
remainder closed it. Pointer: the work row "the cascade looks for the next usable
answer" (row 146 of the work registry
`docs/plans/replanning-possible-diffs/fixes-based-on-experiments/01-registry.md`),
with its child remainder 124-S10 about the executor's own output. Note,
separate from this floor change: the signature block above is
stale against the live declaration in `TranslationUnitContracts.cs` and is
tracked as documentation debt.

### TranslationSemanticTokenizer — language rule tags
```
RU:SUBJECT:FEM, RU:SUBJECT:MASC
RU:TENSE:PAST
RU:VERB_GENDER:FEM, RU:VERB_GENDER:MASC, RU:VERB_GENDER:PLUR
RU:AGREEMENT:SUBJECT_FEM_PAST_FEM
RU:CASE:DATIVE
```
Emitted by `TranslationSemanticTokenizer` (`TranslationSemanticTokenizer.cs`).
UTF-8 Cyrillic methods called first; mojibake fallback (phase 25 repair pending).

### Keeping the losing trained candidate (2026-11-03, repair section R117-03)

**Clarification Q01, 4 November 2026.** CAS returns the version observed by exactly this atomic operation; all five callers use it in the refusal, the structural Train also in the artifact. If after A loses to version B, C is published, the field `WinningStateVersionNumber` stays B. A late cancellation `EvaluateAtVersionAsync` after the measurement barrier returns `CANCELLED` without publishing the version/accuracy/history; an ordinary wrong answer still gives a lawfully measured accuracy of 0.

`TatoebaPilotLoopRunOptions.LostCandidateDirectory` sets an explicit catalogue of candidates. Without it the default is `lost-candidates` next to the assigned `CheckpointPath`; without both an honest no-store mode works. The path of the input corpus is not used as output. The store is connected before training for fresh, disk-load and cache-hit, including a source rollover. The CLI commands `regenerate-translation-model-from-training-data` and `continue-translation-training` assign `output/lost-candidates` before Train; global constructors do not do this.

A separate technical reader `Tests.Tools/TranslationLostCandidateReader` is built as a dependency of the test project, loads the checkpoint of the candidate and calls an ordinary orchestrator without Train. The source wiring of the CLI and the execution of the public Tatoeba API are different levels of proof; an installed CLI runtime and a new semantic gain are not claimed by this slice. The fresh acceptance of Q01 is recorded in [the report](../qa-results/q01-concurrency-2026-11-04-20261104091631764/codex-report.md); the mentions below of an absent run concern the historical state of 3 November.

What the user receives now. When two writers prepare training from one
version of the state, the loser no longer loses its already paid work. An example:
the winner publishes the lesson «Он проверил файл» → «He checked the file»; the loser,
who was preparing «Он удалил файл» → «He deleted the file», receives a refusal of publication and
together with the refusal a path to the record of its trained state, which another machine
can read and answer with its lesson.

How this works without code. The candidate is named by a separate value BEFORE the attempt to
publish. If the conditional publication lost, the actual state of the candidate
is assembled from ITS holder of the version and ITS private copy of execution by the same pure
assembly as an ordinary export, and is written into a separate record. The ordinary path of
saving does not fit here: it reads the current published version, while after
a loss the winner is the current one, and another writer's state would be written under the name of the
candidate.

Where this lies:

- `27.TranslationDomain/TranslationLostCandidateArtifact.cs`: the record of the candidate
  (`TranslationLostCandidateArtifact`), a checkable pointer
  (`TranslationLostCandidateArtifactRef`), the contract of the storage
  (`ITranslationLostCandidateStore`), the file storage
  (`TranslationFileLostCandidateStore`) and the common indivisible text writer
  (`TranslationAtomicJsonWriter`).
- `27.TranslationDomain/TranslationMachine.cs`: the assignment of the storage
  (`UseLostCandidateStore`, a separate entry point: the signature of the interface member is not
  widened), the assembly and the record of the candidate (`PersistLostCandidate`), the conditional
  publication of a structural batch.

The boundaries that are named here directly:

- `UseLostCandidateStore` is not a member of the training interface. An extra argument of an interface
  member, even an optional one, breaks the implementation of the member, therefore the assignment of the
  storage lives in its own entry point.
- The word "saved" sounds ONLY after the write is confirmed: the file is reread from
  disk, and the digest of the reread bytes is compared with the digest of the written text.
- The field of the winning version in the record can be EMPTY, and this is a separate meaning: there was no
  winner at all, the publication did not take place because of a cancellation and did not lose to another writer's work.
  Before, this field was filled with the number of the base on any path of refusal, and the record read
  as if the base had "won" over the candidate. The base is always named by its own field.
- An error of storing is a separate named refusal `CANDIDATE_PERSISTENCE_FAILED`; the live
  state stays whole in this case, and there is no promise of safekeeping.
- While the storage is not assigned, the refusal of publication says directly that the candidate is NOT
  saved. Before, the same phrase claimed safekeeping on any path without
  recording anything.
- The flat training path (`TrainBatchAsync`) does not change the memory of the units, therefore there is no record
  of a candidate there in essence: to write a "checkpoint of the candidate" from the live
  execution would mean saving the state of the winner under someone else's name.
- The digest of the written bytes confirms the saved bytes; the comparison of the restored
  state is based on the canonical composition WITHOUT the export time, therefore a new export
  time does not create a false divergence.
- `BeforeConditionalPublishBarrier` and `BeforeMeasuredAccuracyPublishBarrier` are
  internal observation points before the conditional publication of a batch and before the conditional
  write of a measured number, open only to the assembly of the checks. In the product they are empty and
  do not change the behaviour of the product.

### A late cancellation publishes nothing (2026-11-03, the same repair section)

What was wrong. Cancellation was checked only at the entry to the method of training a batch.
A cancellation that came AFTER the private copy was trained and BEFORE the publication no longer
stopped the publication: the cancelled work still got into the live state.

What it became. Cancellation is checked as the last action before the compare-and-swap
(`27.TranslationDomain/TranslationMachine.cs`, the path of a structural batch). With
cancelled work there is no publication at all, the live state stays the former one as a whole,
no partial state arises, and the already paid trained candidate is saved
by the same record with the refusal reason "cancellation" and not "version conflict". A cancellation is not a
reason to lose paid work silently.

### A measurement holds one version (the check is written, there was no run)

A finished measurement taken on one version does not change the number and the identity of a version
published during the measurement: the write of the number is conditional on the measured version
(`EvaluateAtVersionAsync`). A single measurement without a competitor publishes its evaluation
lawfully.

The checks of these cases: `Tests/ExperimentFixes/TranslationWriterConflictAcceptanceTests.cs`
(a lesson is applied exactly once, a measurement of one version, a single measurement,
an early refusal because of an outdated named version without training and without a record of the candidate,
a late cancellation) and `Tests/ExperimentFixes/TranslationLostCandidateArtifactTests.cs`
(the record of the candidate itself and its reading by a new machine).

What this section does NOT close yet: an ordinary product consumer of its own
competitive acceptance, the application of a saved record to another base as a separate
operation with a new version admission; "exactly once" is proven from the observable
consequence (the composition of the trained memory and the history of training) and not by intercepting the calls
of the trainer; the comparison of the restored state based on the canonical composition stays a
HYPOTHESIS with a condition of refutation (if loading a checkpoint is not the
exact inverse of its assembly in the order of the executors, it is the comparison that fails and not the
proof that the record is safe); there was no run of the checks: building and tests in the
executor's environment are forbidden by policy, they are not called green.

---

## 14.ContinuousLearning — `ContinuousLearning.dll`

### Ordered SFT admission and transaction accounting (card 55)

The selector-only HTTP route in `25.ModelServer` accepts a server-owned grant v2
with `admissionProfile=OrderedBatchDeferOverContext` and ordered per-row weight/LR
constraints. Legacy grant v1 `nextLesson` and reservation v2 remain single-row.
`RepositoryOwnedSupervisedTrainingAdmission` validates the entire presented input
before partitioning; original dataset identity and admitted execution digest are
separate. `RepositoryOwnedSupervisedBatchIdentity` persists all input identities
and admission decisions in reservation v3 and verifies them before training.

`FileSupervisedTrainingTransactionStore.ReadExisting` performs the same strict
reopen checks without creating a reservation. New reservations follow nonempty
admission, so `DEFERRED_ONLY` leaves no new child slot, adapter or checkpoint.
Accepted replay uses persisted decisions and performs no new admission or update.
Successful batch cursor advancement counts presented rows; completed updates come
from successful native steps, not from admission. Failure keeps the starting
cursor and publishes no candidate. `SupervisedTrainingExecutionProgress` receives
the native series completion observer before post-step cancellation, retaining
completed/not-reached rows. The native series still owns one frozen-base scope.

The assigned structural QA uses a series spy before model execution; it does not
claim a trained 200-update batch or new learning-quality evidence. Current evidence
and remaining acceptance are recorded in card 55, which remains in progress.

### IProjectIndexer
```csharp
OperationResult<IReadOnlyList<TrainingExample>> Index(string rootPath)
```
Implemented by: `ProjectIndexer` (14/Indexer)
Injection: requires `ISemanticCompiler29` — never reimplements StackDetector (Principle 4)

### IDomainDatasetCache
```csharp
OperationResult<bool>                       Add(TrainingExample example)
OperationResult<IReadOnlyList<TrainingExample>> GetByDomain(string domain)
OperationResult<int>                        TotalCount()
Task<OperationResult<bool>>                 FlushAsync()
```
Implemented by: `DomainDatasetCache` (14/Cache)

### IFeedbackRouter
```csharp
OperationResult<bool>                     Route(FeedbackEvent feedback)
OperationResult<IReadOnlyList<DpoPair>>   GetDpoPairs()
```
Implemented by: `FeedbackRouter` (14/Feedback)
Weight formula: `D-09: maxWeight = total / (domains × rareExamples)`

### SupervisedTextSequence (internal, 14/Training)
```csharp
const string ProfileVersion = "sft-joint-lf-v1"
const string Separator = "\n"
const string BoundaryUnresolvedErrorCode = "response_boundary_unresolved"
string                                  ComposeJointText(string prompt, string response)
IReadOnlyList<int>                      EncodeJointLf(BpeTokenizer tokenizer, string prompt, string response)
OperationResult<SupervisedResponseSpan> ResolveResponseSpan(BpeTokenizer tokenizer, string prompt, string response)
string                                  ComputeSequenceDigest(string profileVersion, IReadOnlyList<int> fullSequence, int promptLength)
```
Declared in: `14.ContinuousLearning/Training/SupervisedTextSequence.cs`
Consumers: `IncrementalTrainer` (the writer of training),
`Tests/ExperimentFixes/SupervisedResponseReadout.cs` (the reader of an answer from the
saved state and the diagnostics of the stop `SftAcquisitionStop`).

The meaning: this is the only owner of the format of the training sequence for training with a
teacher (SFT, supervised fine-tuning, continued training on ready pairs "request →
answer"). The request and the answer are glued by one line break and encoded by one
call of the vocabulary; the same format is read by the check of the learned answer and by the predicate
of the stop, therefore training and reading can no longer diverge in the separator.
Before, the gluing lived right inside the trainer, while the panel read the answer without the separator
and declared a correctly learned first token of the answer an error.

`ResolveResponseSpan` separately finds the boundary of the answer: the tokens of the request together with the
separator must verbatim stay the beginning of the training row, otherwise the reading
is refused with the words `response_boundary_unresolved`. This refusal closes only
the reading of the answer and the right to stop; ordinary training on such a row stays
permitted, and `EncodeJointLf` still gives the full tokens. The numbers of the answer
targets are counted on the shifted targets of the native trainer and begin from "the boundary minus
one", otherwise the first token of the answer would be lost again.

Boundaries: this is a deterministic representation of data, not a trainable chooser and
not a stopping policy switched on in the product. The format of direct preference
optimization (DPO) stays the former one and
does not receive the separator: `DpoExactPairMaterial` keeps the versions
`segmented-byte-BPE-v2` and `prompt-response-segments-no-separator-v2` and the separate
encoding of the request, the chosen and the rejected answers.

### DpoSupervisedCorrectionProjection (internal, 14/Training)
```csharp
const string Version = "dpo-sft-correction-v1"
const string PairBatchDigestVersion = "xiigen.dpo-supervised-correction-pair-batch.v1"
const string AmbiguousErrorCode = "DPO_SUPERVISED_CORRECTION_AMBIGUOUS"
const string PairIdentityRequiredErrorCode = "DPO_SUPERVISED_CORRECTION_PAIR_IDENTITY_REQUIRED"
const string InvalidRequestErrorCode = "DPO_SUPERVISED_CORRECTION_REQUEST_INVALID"
bool                                       HasCorrectionCandidate(string domain, IReadOnlyList<TrainingExample>? examples, IReadOnlyList<DpoPair>? admittedPairs)
OperationResult<ProjectedSupervisedBatch>  Project(string domain, IReadOnlyList<TrainingExample>? examples, IReadOnlyList<DpoSupervisedCorrectionCandidatePair>? admittedPairs, string originalBatchSha256)
string                                     ComputeAdmittedPairBatchSha256(IReadOnlyList<DpoSupervisedCorrectionCandidatePair> admittedPairs)
```
Declared in: `14.ContinuousLearning/Training/DpoSupervisedCorrectionProjection.cs`
Consumer: `IncrementalTrainer.TrainCoreAsync`, right after the admission of the pairs and before the
provenance, the tokens of the training row and the fingerprint of the candidate are built.

The meaning: the user corrected the answer of the model, therefore the bad text became the rejected one
and the good one the chosen one. The order of training is this: one step of direct preference
optimization (DPO) leads the model away from the rejected
text, then the lessons of training with a teacher (SFT, supervised fine-tuning) consolidate the
answers. If the answer of a lesson is still that very rejected text, the last
step trains the model on exactly that text and cancels the correction just obtained. The projection
replaces exactly such an answer in the training set by the chosen text of the same pair.

The rule of selection: the domain, the request and the answer are compared strictly verbatim
(`StringComparer.Ordinal`), without trimming spaces, without case conversion and without
parsing the syntax. Only an admitted pair of its own domain with a
non-empty chosen text that differs verbatim from the rejected one counts as a correcting one. Exactly one
match gives a replacement; two or more give the refusal `DPO_SUPERVISED_CORRECTION_AMBIGUOUS`
before any mutation of the model and before the beginning of the mutation of the transaction. If there is no match, the lesson
passes on as the same object.

What is kept at the replacement: the request, the domain, the weight, the time of capture, the position of the lesson and the
number of lessons. Only the answer and the identity of the source change. The derived identity
is built by the regular `TrainingSourceProvenance.CreateSourceId`: the provenance is
`dpo-sft-correction-v1:{former source}:{number of the pair}:{fingerprint of the set of pairs}`,
the content is the exact bytes of the chosen answer in the UTF-8 encoding. The number of the pair is taken
from the record of the durable transaction (`TransactionPairSnapshot.PairId`) compared with
the admitted set in the original order; the pair itself does not store its number.

Provenance and fingerprint: first the regular `BuildManifest` checks the uniqueness of the
former identities of the source, then the former and the derived identities are joined into a
lineage: both identities are visible in the provenance, no new training rows
appear. The fingerprint of a training set without a correction stays the former
`xiigen.dpo-supervised-example-batch.v1`; for a corrected set
`IncrementalTrainer.BuildCorrectedTrainingExampleBatchSha256` computes
`xiigen.dpo-supervised-example-batch.v2`, which binds the same fields of the lessons,
the fingerprint of the set before the replacement and the ordered records of the replacements. A repeated computation on the
same data gives the same value, therefore recovery gets to the same
recorded candidate and not into a second pass of training.

Boundaries: this is a deterministic repair of the source of a lesson inside the already existing
training path, not a trainable chooser, not a semantic search for collisions and not a new
level of the architecture. While the pair is not admitted, it has no authority to change a training lesson.
The existing `DpoPairTrainingContentAuthority.Project` checks the preference pair
itself and does not rewrite a training lesson: these two roles are not mixed.
The format of the exact comparison of preferences and the format of the training row
(`SupervisedTextSequence`) do not change.

Durable identification of a corrected batch (done by this slice): the record of the
candidate (`FileDpoPairStore.CandidateProvenanceSeed`) received an optional
typed field `SupervisedProjection`,
`SupervisedProjectionIdentity(Version, OriginalBatchSha256, Bindings)`, where the
bindings of the replacements are the same `DpoSupervisedCorrectionBinding` of the projection in their exact
order. The field is written into the file of the transaction only when it exists, therefore a record without
it gives the former bytes and the former fingerprint of the record: records without the field keep the
semantics of the first version. The check of canonicality requires a non-empty version, a
canonical fingerprint of the batch before the replacements and the replacements strictly in ascending order of the
lesson number without repeats; the equality of seeds compares this record as a whole together with the
order of the replacements. Therefore a divergence of the original fingerprint, of the composition or of the order of
the replacements rejects the recovery: an unfit order gives
`DPO_TRANSACTION_CANDIDATE_INVALID`, another input gives `DPO_TRANSACTION_INPUT_CHANGED`,
and an already recorded candidate of the first version does not turn into a corrected one
retroactively. The snapshot of the domain (`TransactionDomainSnapshot.CandidateSeed`) gives the
saved seed outside through `ReadTransactionSnapshotCore` and
`TransactionHandle.Read()`.

Not implemented by this slice: the trainer's side does not fill this record yet,
`IncrementalTrainer` still ensures a match at recovery
by a repeated deterministic computation of the fingerprint of the second version. Writing the
identification from the projection into the seed of the candidate is a separate next slice.

### IIncrementalTrainer
```csharp
Task<OperationResult<TrainedAdapterArtifact>> TrainAsync(
    string domain,
    IReadOnlyList<TrainingExample> examples,
    IReadOnlyList<DpoPair> dpoPairs,
    CancellationToken cancellationToken = default)
```
Implementation: `IncrementalTrainer` (14/Training)
Delegates to: `LoraApplicator.Apply` (10.LoRA), `StableDpoTrainingExecutor` →
`LogicalDpoTrainingUnit` → `DpoTrainer` (11.DPO)
Error code: `EMPTY_EXAMPLES`, when `examples.Count == 0`

The meaning of the interface: this is the common path of changing LoRA/DPO weights after the training
data have been admitted. It returns not a path string but a saved artifact with its
provenance. In the DPO branch the pairs first go through the legal admission and a stable
transaction; the executor builds `LogicalDpoPreferenceExample`, calls the
stable `11.DPO:DpoTrainer`, checks the published files of the
checkpoint and the metrics and only after the accepted transaction can publish a
repository child checkpoint. This is a real change of the weights of the common trainer,
but it does not prove that `continue-orchestration-training` already uses this
path.

The contract of a repository start: before a new version is published, training receives
not simply an output folder but a prepared start request. It names from which
previous checkpoint the model continues, or why the first
cold start is permitted. After the accepted stable DPO transaction a new
version of the full model is published: for a continuation this is the next step after the parent, for the
first launch the initial step with a recorded reason. Before the weights and the
manifest are written, the code checks that the start request is bound to the same saved DPO set
and the same passport of the set that passed admission for the accepted rows. If the link
is absent or points at other files, the publication stops before a new
checkpoint is written. This first published step is needed by the next
process: without it the continuation would again start from zero.

Technical reference: the request is represented by
`RepositoryOwnedIncrementalTrainingSessionStartRequest`; a continuation publishes
`parent.Step + 1`; a cold start publishes the step `000001` with
`ParentCheckpoint = null`; the link with the DPO set is checked against the path of the manifest and
its SHA-256 before `weights.bin`, `manifest.json` and the intermediate files of the
publishing code are written.

Which targets the training step penalizes: the start request carries the mode of the target. A training row
consists of a task and the answer that stands after it. By default the step penalizes all
shifted targets, both the task and the answer; this is the former behaviour, and it did not change.
The request can name the second mode, in which only the answer is penalized, while the positions of the
task stay a causal context and cost the step nothing. The ordinary training
loop reads the mode from the request of its session, asks the executor of the step whether it
supports the mode BEFORE the mutation begins, the adapters are attached and the first step is made, and
if there is no support it refuses with zero updates instead of silently
training on all targets. The boundary of the answer is found by the only owner of the format
of the training row; a boundary that was not found in this mode is also a refusal of training and not
a fallback to the former target. The mode is part of the fingerprint of the set of lessons, therefore one and the
same set in two modes receives two different identities, and a repeat will not be accepted as
already accepted without training.

Technical reference: the mode is represented by `SupervisedTargetMode` with the values
`AllTargets` (the zero value and the default value) and `ResponseTargets`;
the optional property `SupervisedTargetMode` of the record
`RepositoryOwnedIncrementalTrainingSessionStartRequest` does not change its form of seven
values; the support is checked through `ISupervisedTrainingStepExecutor.SupportsTargetMode`,
where the default implementation permits only `AllTargets` and the product one permits
both modes; a masked step is called through `ExecuteMasked`, the mask is as long as
the number of shifted targets `T−1`, the divisor of the loss stays `T−1`. The mode
`ResponseTargets` is chosen by the server parsing of the continuous training configuration from
the environment setting `XIIGEN_CONTINUOUS_LEARNING_SUPERVISED_TARGET_MODE`, for which
exactly two spellings are permitted, `AllTargets` and `ResponseTargets`; the absence of the key
keeps the former training target "all targets", while an incorrect given value
is closed by the existing refusal code of the configuration
`CONTINUOUS_LEARNING_CONFIGURATION_INVALID` before the plan of the composition is created; the chosen
mode travels to the property `SupervisedTargetMode` of the session request, from where the
ordinary training loop reads it.

**A pair weight of exactly zero excludes its contribution** (2026-11-02, a transfer of the result of the experiment
one hundred and fourteen into the product).

The owner of the change: `11.DPO/DpoTrainer.cs`, the method `DpoTrainer.StepVectorCore`
(the vector path of the step).

What was wrong. The weight of every pair went through the lower threshold of one
hundredth twice, in the denominator of the averaging and in the weight of the pair itself. Therefore a pair with a weight of
EXACTLY zero contributed in two ways: it computed its own gradient and inflated the
denominator, taking influence away from the needed pair. The set paid for such a pair the full
price of an ordinary pair.

What was measured. The experiment `experiments-v2/RP01-MICRO/P11401` measured this on two pairs from
one restored trained start:

| Reading | Former code | Excluding zero | Control without the extra pair |
|---|---:|---:|---:|
| The denominator of the averaging | 1.01 | 1.0 | 1.0 |
| The relative weight of the needed pair | 0.990099 | 1.0 | 1.0 |
| The zero pair's own gradient | −0.0053630364 | not computed | there is no pair |
| Forward/backward passes for the zero pair | 4 / 2 | 0 / 0 | there is no pair |
| The fingerprint of the trainable weights after the step | differs | matched the control | — |
| The largest divergence of a weight value from the control | 3.2 · 10⁻⁷ | 0 | — |

What it became. Active pairs are selected by the condition "the raw weight is not equal to zero",
after admission and before the live server permission to change weights. The denominator
and the normalized weights are computed only over active pairs; the loop goes only over
them, therefore an excluded pair does not cost a single pass of the model. Positive
weights are normalized as before, the lower threshold of one hundredth is kept for them.

Admission is not replaced by the weight: a zero weight excludes the CONTRIBUTION of a pair and not its admission to
training. The admission check goes over all pairs of the set, including the excluded ones.

The case without an update. A set in which no active pairs are left returns
readings with the new field `DpoMetrics.UpdateApplied = false` and does not make a step:
the server permission is not taken, the name of the checkpoint is not reserved,
the updater of the weights is not called, the files of the checkpoint and of the readings are not
published. The field is optional: empty means "not said"; this is how all the
other paths of the step and all receipts written before it appeared look, therefore
receipts already written are read and written back with the same bytes.

**A named difference in behaviour.** A set where ALL weights equal zero used to train
at full strength: the lower threshold raised every weight to one hundredth, and the pairs shared the
influence equally (the denominator 0.02, normalized weights of one half). Now such a
set teaches nothing. This is a correction of an error and not a deterioration: a weight of zero
means "this pair does not teach", and a set of only such pairs cannot teach more strongly
than a set of ones.

**What this edit does NOT cure.** Any POSITIVE weight below one hundredth is still raised by the lower
threshold to one hundredth, therefore a weight of one millionth and a weight of
one hundredth stay indistinguishable: the denominator is 1.01 and the normalized weights are
0.990099 / 0.00990099 in both cases. This is the second half of the same problem, it
requires its own work order. About negative weights, not-a-numbers and infinities this
edit says nothing: the sub-case was not launched.

What the measurement does NOT prove: an improvement of the quality of answers. In the experiment with one
update not a single answer of the panel moved, and the share of right answers stayed
equal to the threshold of degeneration.

The consumers of the mechanism in the product: the trainable logical unit of preparing
capabilities (`18.CapabilityTraining/LlmIngredientLogicalUnits.cs`) and
continuous training on code documentation
(`14.ContinuousLearning/Training/CodeDocumentationSimulationDpoExperiment.cs`).

Acceptance: `Tests/ExperimentFixes/DpoZeroWeightPairExclusionTests.cs`: three
checks: a zero pair does not change the trained state in comparison with training
without it; the needed pair is not diluted and an excluded pair does not cost a single
pass of the model; a set of only zeros gives the case without an update and not a step.

The target contract of the independent quality loop of orchestration at the boundary of the interface
is still absent: the calling code must open the last accepted state,
launch a separate orchestration checker before the request to the teacher, save
one new DPO pair before applying it, save the full snapshot from before the pair, apply
only this pair, save and open the full trial version after the pair, evaluate
it again, then accept only an improvement above `MeasurementNoise` or return the
snapshot from before the pair. Held-out exam rows must not get into the request
to the teacher; old saved training pairs can enter only as examples and not
as an automatic repeat of past changes of the weights.

### IDomainModelRegistry
```csharp
OperationResult<bool>          Register(ModelAdapter adapter)
OperationResult<ModelAdapter?> GetAdapter(string domain)   // Value null = not found, still IsSuccess
OperationResult<IReadOnlyList<ModelAdapter>> ListAll()
```
Implemented by: `DomainModelRegistry` (14/Registry)

### Frozen reference corpus foundation
```csharp
enum FrozenReferencePartition { Train, HeldOut }
record PaidReferenceProvenance
record FrozenReferenceEntry
record FrozenReferenceCorpusSplitProof
record FrozenReferenceCorpus
record ReferenceMatchingRuleIdentity
record ReferenceMatchingCalibrationPair
record ReferenceMatchingCalibrationInput
delegate bool ReferenceMatchingRulePredicate(string candidateAnswer, string referenceAnswer)
record ReferenceMatchingRuleCalibrationResult
static class ReferenceMatchingRuleCalibrationEvaluator
record RepositoryOwnedReferenceMatchingCalibrationManifest
record RepositoryOwnedReferenceMatchingCalibrationOpenResult
static class RepositoryOwnedReferenceMatchingCalibrationManifestSealer
record DpoPairReferencePreferenceMatchingResult
static class DpoPairReferencePreferenceMatchingRule
record OrchestrationReferenceStep
record OrchestrationReferenceDependencyEdge
record OrchestrationReferenceDecompositionPayload
record OrchestrationReferenceMatchResult
static class OrchestrationReferenceMatchingRule
record ProjectWikiReferenceEvidencePayload
static class ProjectWikiCodeDocumentationReferenceMatchingRule
static class ProjectWikiAngularCodeDocumentationReferenceMatchingRule
static class ProjectWikiSqlCodeDocumentationReferenceMatchingRule
```
Declared in: `14.ContinuousLearning/Core/FrozenReferenceCorpus.cs`
ProjectWiki adapter declared in:
`42.ProjectWikiDomain/ProjectWikiReferenceEvidencePayload.cs` and
`42.ProjectWikiDomain/ProjectWikiCodeDocumentationReferenceMatchingRule.cs`
and
`42.ProjectWikiDomain/ProjectWikiAngularCodeDocumentationReferenceMatchingRule.cs`
and
`42.ProjectWikiDomain/ProjectWikiSqlCodeDocumentationReferenceMatchingRule.cs`

The guarantees of this layer: a frozen corpus is built only from one `DomainTag` and
one `SubjectId`; `CorpusVersion` and the caller-supplied UTC `FrozenAtUtc` are part of the
canonical SHA-256; train/held-out cannot share one
`SourceEntityFingerprint`; a calibration pair must refer to a concrete
`ReferenceEntryId`, and the hash of its reference text must match the paid-reference
hash of this entry. `PaidReferenceProvenance` is intentionally closed as a paid reference:
its output is not trainable and cannot become the chosen/rejected side of DPO.

Generic DPO preference measurement consumer —
`14.ContinuousLearning/Core/DpoPairReferencePreferenceMatchingRule.cs` — accepts
an existing rich `ContinuousLearning.DpoPair`, the matching
`DpoTrainerPairAdmission`, a concrete `FrozenReferenceEntry`, a subject id, the
already-selected subject `ReferenceMatchingRuleIdentity`, and the already
existing `ReferenceMatchingRulePredicate`. It verifies domain/subject/owner
input binding before matching: pair domain, rule identity domain and reference
entry domain must agree; caller subject id must equal the entry subject; the
normalized pair prompt must equal `FrozenReferenceEntry.OwnerInput`.

It also checks legal side provenance without minting a new trainer authority:
the admission fingerprint must bind to the exact Prompt/Chosen/Rejected bytes,
the rich pair side authorship must be present and agree with admission author
kinds, and `PaidExternalModel` is forbidden on either side. The paid reference
answer is used only as the subject predicate's reference argument and is not
stored in chosen/rejected/result content; if its normalized hash equals either
DPO side, evaluation returns copied-paid-reference status before predicate
execution. Accepted means exactly chosen matches reference and rejected does
not. Both-match tie, neither-match and rejected-only are distinct fail-closed
statuses. Nonfatal predicate exceptions return
`DPO_PAIR_REFERENCE_PREFERENCE_PREDICATE_FAILED`; cancellation propagates under
the same snapshot exception policy as the generic calibration evaluator. There
is no score, distance, threshold or self-score surface. The result carries the
exact `DpoTrainerPairAdmission.ContentFingerprintSha256` and binds it into the
canonical result hash under `admission_content_fingerprint_sha256`; this gives
the measurement an audit handle for the exact admitted pair without storing raw
Prompt/Chosen/Rejected bytes or the paid answer.

A generic sealer/opener for repository-owned frozen snapshots already exists
on top of this foundation layer. The first subject consumer is
`27.TranslationDomain/LanguageTranslateReferenceMatchingRule.cs`: it builds a
translation-only `ReferenceMatchingRuleIdentity`, gives out
`ReferenceMatchingRulePredicate(string candidateAnswer, string referenceAnswer)`
and launches the common `ReferenceMatchingRuleCalibrationEvaluator` without copying the
generic evaluator. The predicate uses
`LanguageTranslateHeldOutScorer.ScoreOne(referenceAnswer, candidateAnswer)` and
returns `false`, failing closed, on invalid/oversized/invalid-Unicode scoring
input.

DesignConversion consumer —
`44.DesignConversionDomain/DesignConversionReferenceMatchingRule.cs` builds a
domain-only identity for `design-conversion`, the subject
`design-tree-to-markup` and the pattern `design-to-code`. The predicate keeps the generic
delegate shape `ReferenceMatchingRulePredicate(string candidateAnswer, string
referenceAnswer)`, parses canonical DesignConversion payloads and checks the raw
JSON as a contract surface and not as a proof of server authentication:
the caller must pass the serialized canonicalized trust-boundary output.
The rule requires the roles `student_candidate` → `paid_reference` and, failing closed,
rejects malformed, wrong-schema, wrong-domain/subject/pattern, swapped-role,
unrecognized visual contract and below-threshold visual/markup scores. The local PNG
contract is recognized only with exact field-bound refs given out by the live
`ServerOwnedLocalPngComparisonProvider`: `local-png-comparison:{ComparisonRequestId}`,
`expected-sha256:{ExpectedImageSha256}`, `rendered-sha256:{ActualImageSha256}`,
`diff-sha256:{DiffImageSha256}`, ProviderKind, Boundary and the canonicalized marker.
Copied marker-only JSON stays rejected, and the external receipt policy is not
switched on here. The key links: the candidate comparison must have the same
`expected_image_id` and `expected_image_sha256` as the frozen paid reference, and the
same `markup_axis.expected_markup_fingerprint`; two independent self-score records
with different expected reference/markup fingerprints are not a match. The calibration
numbers are again computed by the common `ReferenceMatchingRuleCalibrationEvaluator`, without a
copy-paste subject evaluator.

Orchestration consumer —
`26.TrainableRouter/Training/OrchestrationReferenceMatchingRule.cs` builds an
identity for the domain `programming-task-orchestration`, the subject
`orchestration-task-decomposition`, pattern `ilearning-orchestrator`, schema
`xiigen.orchestration-reference-decomposition.v1` and the asymmetric roles
`student_candidate` → `paid_reference`. Its canonical typed payload contains the
non-circular bindings `reference_case_id`, `scenario_id` and
`source_entity_fingerprint`; `FrozenReferenceEntry.EntryId` does not get into the paid
answer, because it hashes the answer itself and would be a circular binding. The steps
have `step_id`, a contiguous `order`, `phase_tag` and an audit-only `description`;
the dependency edges have `from_step_id` → `to_step_id`.

The predicate compares candidate/reference only: exact step-id coverage, the exact
ordered step sequence, the exact DAG dependency edge set, the exact phase-tag set and
the exact step-to-phase assignment. Dependency edges are sorted with set semantics,
phase tags are compared as a set, while the step order stays an ordered sequence. Every
edge must go topologically forward along the canonical step order; the cycle guard
is performed explicitly before the forward-order guard, therefore two-node and long cycles
receive a stable cycle error, and a single backward edge without a cycle a
stable order-invalid error. Unknown fields, unsafe ids, malformed JSON,
duplicate step/order/edge, missing endpoint, self-edge, cycle, backward edge,
a swapped role, a wrong schema/domain/subject/pattern, a wrong binding or an arbitrary
high-score/self-score property are rejected, failing closed. The calibration numbers are again
computed by the generic `ReferenceMatchingRuleCalibrationEvaluator`; before the metrics the
adapter checks the rule identity and `FrozenReferenceCorpus.SubjectId`.
`OrchestrationAcceptanceGateEvaluator` stays a separate acceptance gate and does not
become an authority for this instrument. This interface does not mean the presence of a
production paid corpus, DPO, a model call, a training run, a checkpoint or the quality of an
orchestration model.

The second subject consumer is the family of ProjectWiki code-documentation adapters.
C# consumer
`42.ProjectWikiDomain/ProjectWikiCodeDocumentationReferenceMatchingRule.cs`
uses the subject `code-documentation-csharp`, the Angular consumer
`42.ProjectWikiDomain/ProjectWikiAngularCodeDocumentationReferenceMatchingRule.cs`
uses the subject `code-documentation-angular`, and the SQL consumer
`42.ProjectWikiDomain/ProjectWikiSqlCodeDocumentationReferenceMatchingRule.cs`
uses the subject `code-documentation-sql`. Each of them builds a ProjectWiki-only
identity for the domain `project-local-wiki`, the schema
`xiigen.project-wiki-code-documentation-reference-evidence.v2` and the policy
`policy-exact-set-ordinal`. The predicate parses the typed payload, rejects, failing closed,
malformed/wrong-schema/duplicate/unsafe ids, an unsafe subject and cross-subject
payloads, then compares only the exact ordinal set of evidence ids. `answer`
is stored in the payload for traceability but does not become a text metric.
The SQL adapter does not derive the subject from `.sql`, `procedure:` or prose either.
All three ProjectWiki consumers additionally check
`FrozenReferenceCorpus.SubjectId` before the generic evaluator is called, because the common
calibration input binds only the DomainTag and otherwise could mix
C#/Angular/SQL inside `project-local-wiki`.

Repository-owned calibration persistence lives in
`14.ContinuousLearning/Training/RepositoryOwnedReferenceMatchingCalibrationManifest.cs`.
The public flow is:
`ReferenceMatchingCalibrationInput.Create(...)` → subject adapter
`EvaluateCalibration(...)` → `RepositoryOwnedTrainingArtifactLayout.CreateReferenceMatchingCalibrationAddress(...)`
→ `RepositoryOwnedReferenceMatchingCalibrationManifestSealer.PersistAndSeal(address, input, result)`
→ `OpenSealed(address)`. The sealer opens the linked frozen corpus through
`RepositoryOwnedReferenceCorpusManifestSealer.OpenSealed` before both persist and
open. The manifest stores only IDs, hashes, counts and rates: positive/negative
calibration pair IDs, separate false-miss and false-hit IDs, corpus hash/count,
rule domain/id/version, human-readable identity description, identity SHA,
calibration-set SHA and evaluator `ResultSha256`. It does not store raw paid answers, raw candidate answers, DPO
sides, weights or model output. Open validates the manifest self-hash, linked
corpus manifest/hash, address segments, denominators, finite rates, false-id
membership and result hash before returning the typed manifest. The evaluator
hash is the membership-bound v2 form: ordered known-positive and known-negative
PairId arrays are included in the canonical input, so substituting calibration
membership while preserving counts/false IDs is rejected. Open also reconstructs
the rule identity from the stored domain/id/version/canonical description and
exact-compares the normalized description plus identity SHA.

For production-style domain code the shorter path is
`RepositoryOwnedReferenceMatchingCalibrationManifestSealer.EvaluatePersistAndSeal(repositoryRoot, subjectSlug, input, matchingRule)`.
It builds the address from the input identities, validates that destination by
strictly reopening the linked sealed corpus, then evaluates the predicate and
calls `PersistAndSeal`. The caller still supplies the subject slug explicitly,
because one broad domain can contain several subjects, but a wrong repo, wrong
subject or missing sealed corpus fails before predicate execution or tree
creation, and the caller can no longer forget to bind the result to the rule
identity and calibration-set hash.

The honest boundary: production paid-reference corpora and production calibration
manifests for real paid datasets and remaining persisted ProjectWiki reference
datasets are still absent. The Translation, DesignConversion, Orchestration and
ProjectWiki adapters are instruments of comparison with a frozen reference, not a runtime
teacher, not a training path and not a DPO chosen/rejected authority.

### IContinuousLearningPipeline
```csharp
Task<OperationResult<IReadOnlyList<ModelAdapter>>> RunCycleAsync(string rootPath)
```
Implemented by: `ContinuousLearningPipeline` (14/Pipeline)
For injection by: 16.AutonomousLearning — must use this interface, not the concrete class

---

## Core Data Types (cross-project)

### AgentInfrastructure types
```csharp
record ConversationMessage(string Role, string Content)
record AgentState(string SessionId, IReadOnlyList<ConversationMessage> History, string CurrentTask, IReadOnlyList<string> TodoItems)
record LlmResponse(string Content, ToolCall? ToolCall)
record ToolDefinition(string Name, string Description, object Schema)
```

### SemanticCompiler29 types
```csharp
record PipelineInput(string Text)
record PipelineOutput(Domain Domain, string[] Predicates, string Stack, double CompressionRatio)
enum Domain { BUG, PLAN, ARCH, REFACTOR, CODE_Q }
```

### AgentAlgorithms types
```csharp
record SubTask(string Id, string Description, string Role, IReadOnlyList<string> DependsOn)
record TextChunk(string Id, string Content, double Score = 0)
enum ContentType { CSharpCode, Documentation, NaturalLanguage, Json, SkillDocument }
```

### ContinuousLearning types
```csharp
record TrainingExample(string Prompt, string Response, string Domain, double Weight, DateTimeOffset CapturedAt)
record DpoPair(string Prompt, string Chosen, string Rejected, string Domain, DateTimeOffset CapturedAt)
record FeedbackEvent(string Prompt, string ModelResponse, string? UserCorrection, FeedbackSignal Signal, string Domain)
record ModelAdapter(string Domain, string AdapterPath, int TrainingExamples, DateTimeOffset TrainedAt)
enum FeedbackSignal { Accepted, Edited, Rejected }
```

---

## §43 — 43.SmartSkillsDomain (Smart Skills Domain — Phase 39/40)

Namespace: `SmartSkillsDomain`. All types declared in `43.SmartSkillsDomain/`.

### XiigenExtensionRequest / XiigenExtensionResponse (XiigenExtensionApiContracts.cs — Phase 40)
```csharp
public sealed record XiigenExtensionRequest(
    string HostName,
    string HostType,
    string Method,
    string UserPromptOrTaskText,
    IReadOnlyDictionary<string, string> HostFacts,
    bool DebugEnabled,
    IReadOnlyList<string> RequestedSkills,
    IReadOnlyList<string> AvailableSkills,
    IReadOnlyDictionary<string, string> CheckSetInputs,
    IReadOnlyDictionary<string, string> Provenance,
    string CorrelationId);

public sealed record XiigenExtensionResponse(
    bool Success,
    string Status,
    string ChatDisplayText,
    IReadOnlyList<string> SelectedSkills,
    IReadOnlyDictionary<string, string> CheckSetResults,
    IReadOnlyList<string> StructuredTaskRefs,
    IReadOnlyList<string> ScenarioRefs,
    IReadOnlyList<string> Warnings,
    IReadOnlyList<string> Errors,
    XiigenDebugTrace? DebugTrace);

public sealed record XiigenDebugTrace(
    string Method,
    string InputPayloadText,
    string OutputPayloadText,
    bool ContainsRawPrivateContent = false,
    bool ContainsSecrets = false);

public sealed record XiigenExtensionRequestValidationResult(
    bool IsValid,
    IReadOnlyList<string> Errors);
```

### XiigenExtensionApiContract (XiigenExtensionApiContracts.cs — Phase 40)
Static class providing request validation and display-text helpers.
```csharp
public static class XiigenExtensionApiContract
{
    public static XiigenExtensionRequestValidationResult ValidateRequest(XiigenExtensionRequest request)
    public static string FormatDebugTraceForChat(bool debugEnabled, XiigenDebugTrace? debugTrace)
    public static string BuildChatDisplayText(string chatDisplayText, bool debugEnabled, XiigenDebugTrace? debugTrace)
}
```
`ValidateRequest` requires non-empty: `HostName`, `HostType`, `Method`, `CorrelationId`.
`FormatDebugTraceForChat` returns empty string when `ContainsRawPrivateContent` or `ContainsSecrets` is true.

### Phase40 enums (Phase40ExtensionContracts.cs — Phase 40)
```csharp
public enum Phase40ExtensionHostKind { Unknown = 0, Claude = 1, Codex = 2, Cursor = 3 }

public enum Phase40EvidenceScope
{
    Unknown = 0,
    HostRuntimeUserFacingEntrypoint = 1,
    PackageStaticOrAdapterContractOnly = 2,
    ProductDecisionRequired = 3
}

public enum Phase40CoreDecisionSourceKind
{
    Unknown = 0,
    CoreTrainableSkillSelection = 1,
    CoreCheckSetContract = 2,
    ExactOrStaticEvidenceOnly = 3,
    HostProvidedEvidenceOnly = 4
}
```

### Phase40 contract records (Phase40ExtensionContracts.cs — Phase 40)
Key records for extension API request/response cycle and evidence tracking:
```csharp
record Phase40ExtensionApiRequest(string RequestId, Phase40ExtensionHostKind HostKind, string HostRepositoryRoot,
    string UserFacingEntrypoint, string ConcreteTask, SkillSelectionRequest SkillSelectionRequest,
    Phase40PromptSuiteRequest PromptSuiteRequest, Phase40AssetReferenceSet AssetReferences,
    IReadOnlyList<Phase40TraceLogReference> TraceLogReferences)

record SkillSelectionResponse(string ResponseId, SkillSelectionDecision Decision,
    Phase40CoreDecisionEvidence DecisionEvidence, IReadOnlyList<Phase40CheckSetResult> CheckSetResults,
    Phase40ContractStatus ContractStatus, Phase40ExternalToolUsageEvidence ExternalToolUsageEvidence,
    Phase40AssetReferenceSet AssetReferences, IReadOnlyList<Phase40TraceLogReference> TraceLogReferences)

record Phase40ContractStatus(Phase40EvidenceScope EvidenceScope, bool HostRuntimeUnavailable,
    bool FullPhase40ImplementationProven, bool ContractOnlyDowngradeRequired,
    string DowngradeReason, string NextRequiredAction)

record Phase40CoreDecisionEvidence(Phase40CoreDecisionSourceKind DecisionSourceKind,
    string CoreDecisionReference, string ExactOrStaticEvidenceReference,
    bool DeterministicEvidenceUsedAsLearning, bool HostProvidedSemanticDecision,
    bool MasqueradeProhibited, string ReviewNote)

record Phase40AssetReferenceSet(string CommonModelManifestRef, string CommonTrainingDataManifestRef,
    string CommonModelLocatorRef, string AdaptiveStateRootRef, string ProjectLocalStateRef,
    bool CommonAssetsRepoOwned, bool AdaptiveStateSeparatedFromHostPackage)
```

### SmartSkillsSemanticUnitDefinition / SmartSkillsSemanticUnitCatalog (SmartSkillsSemanticUnitCatalog.cs — Phase 39)
```csharp
public sealed record SmartSkillsSemanticUnitDefinition(
    string DomainId,
    string MachineName,
    string TrainingAdapterName,
    string DpoRowShapeName,
    string CheckpointSectionName,
    string HeldOutFixtureId,
    bool Trainable,
    bool DeterministicFinalAuthority,
    bool RuntimeSemanticQualityClaimed);
```
`SmartSkillsSemanticUnitCatalog.ExpectedDomainIds` (11 units, all `Trainable=true`, `DeterministicFinalAuthority=false`, `RuntimeSemanticQualityClaimed=false`):
- `prompt_understanding` → `PromptUnderstandingMachine`
- `task_understanding` → `TaskUnderstandingMachine`
- `task_type` → `TaskTypeMachine`
- `routing` → `RoutingMachine`
- `skill_candidates` → `SkillCandidateMachine`
- `skill_selection` → `SkillSelectionMachine` (training adapter: `ISkillSelectionTraining;IMachineTraining<SkillSelectionDomain>`)
- `prompt_context` → `PromptContextMachine`
- `result_gap` → `ResultGapMachine`
- `output_validation` → `OutputValidationMachine`
- `task_completion` → `TaskCompletionMachine`
- `intermediate_checks` → `IntermediateCheckMachine`

### SkillSelectionMachine (SkillSelectionContracts.cs + SkillSelectionMachine.cs — Phase 39)
Implements both `ILearningMachine<SkillSelectionDomain>` and `IMachineTraining<SkillSelectionDomain>`.
```csharp
public sealed class SkillSelectionMachine : ILearningMachine<SkillSelectionDomain>, IMachineTraining<SkillSelectionDomain>
{
    IMachineTraining<SkillSelectionDomain> TrainingAdapter { get; }
    Task<OperationResult<SkillSelectionTrainingResult>> TrainMachineBatchAsync(IReadOnlyList<SkillSelectionMachinePair> pairs, CancellationToken ct = default)
    OperationResult<SkillSelectionDecision> DecideFromTrainedState(SkillSelectionRequest request)
    SkillSelectionCheckpoint ExportCheckpoint()
    void LoadCheckpoint(SkillSelectionCheckpoint checkpoint)
    static string NormalizePromptKey(string prompt)
    // + full ILearningMachine<SkillSelectionDomain> implementation
}
```
Key contract records:
```csharp
record SkillSelectionRequest(string Prompt, string ProjectRoot, IReadOnlyList<string> AvailableSkillIds,
    IReadOnlyDictionary<string, string> HostFacts, string UserPromptSourceEntryId)

record SkillSelectionDecision(IReadOnlyList<string> SelectedSkillIds, IReadOnlyList<string> RejectedSkillIds,
    IReadOnlyList<string> EvidenceFeatures, double Confidence, bool RequiresSecondPass, string DecisionText)

record SkillSelectionMachinePair(string PairId, SkillSelectionRequest Request,
    SkillSelectionDecision Chosen, SkillSelectionDecision Rejected, string RejectedType,
    string SourcePromptEntryId, string TargetTrainingAdapter)

record SkillSelectionTrainingResult(string BatchId, int PairCount, bool ContractOnly, string GateNote)

record SkillSelectionCheckpoint(int SchemaVersion, IReadOnlyDictionary<int, int> CandidatePositionWeights,
    IReadOnlyList<string> TrainedPairIds, IReadOnlyList<string> TrainedPromptKeys,
    string RouteMode, DateTimeOffset SavedAtUtc)
```

### ServerSkillLibraryRegistry (SkillSelectionContracts.cs — Phase 39)
```csharp
public sealed class ServerSkillLibraryRegistry
{
    public IReadOnlyList<ServerSkillLibraryEntry> LoadUniversalSkills()
}
```
Returns 3 universal skills: `planning-session-startup`, `plan-review`, `human-language-gate`.
```csharp
record ServerSkillLibraryEntry(string SkillId, string Version, string Summary, double DefaultWeight, string PortabilityLabel = "universal")
record ProjectLocalSkillState(IReadOnlyDictionary<string, string> WikiNotes, IReadOnlyDictionary<string, string> Preferences,
    IReadOnlyList<string> Feedback, IReadOnlyDictionary<string, double> CustomSkillWeights,
    IReadOnlyList<ServerSkillLibraryEntry> ServerLibraryEntries)
```

### SkillLibraryUpgradePlanner (SkillSelectionContracts.cs — Phase 39)
```csharp
public sealed class SkillLibraryUpgradePlanner
{
    public SkillLibraryUpgradeResult PlanUpgrade(SkillLibraryUpgradeRequest request)
}
```
Builds preference-patch proposals when old universal skill IDs are not present in the new library. Sets `SemanticQualityClaimed=false`, `EvidenceMode="schema_upgrade_boundary_not_semantic_authority"`.

### OrchestrationReasoningMachine (OrchestrationReasoningMachine.cs — Phase 40)
Skeleton machine. NOT trained — no orchestration inference implemented.
```csharp
public sealed class OrchestrationReasoningMachine
{
    public const string NotTrainedStatus = "not_trained_no_learned_guide_state";
    public const string LoadedGuideStateReadyStatus = "loaded_guide_state_ready_no_inference_implemented";
    public const string NoInferenceScenarioId = "not-ready-no-orchestration-inference";

    public OrchestrationReasoningMachine()
    public OrchestrationReasoningMachine(IOrchestrationReasoningLearnedGuideStateLoader learnedGuideStateLoader)
    public OperationResult<OrchestrationReasoningResponse> Plan(OrchestrationReasoningRequest request)
}

public interface IOrchestrationReasoningLearnedGuideStateLoader
{
    OperationResult<OrchestrationReasoningLearnedGuideStateDescriptor> Load();
}

public sealed record OrchestrationReasoningLearnedGuideStateDescriptor(
    string StateId, string GuideStateRef, string ManifestId, string ManifestSha256,
    string MachineType, string SchemaVersion, string SourceBaseCommit, string StateSha256);
```
When no learned guide state is loaded: `ContractStatus = NotTrainedStatus`.
When guide state descriptor is loaded but inference not yet implemented: `ContractStatus = LoadedGuideStateReadyStatus`.

`OrchestrationScenarioPlan.HostCheckSets` is a list of local host labels that the
plan wants reviewers to check, not a place to name the teacher model. Good:
`["claude", "cursor", "codex"]` means the same scenario should be checked against
those host surfaces. Bad: `["anthropic/claude-3-5-sonnet"]`, `["gpt-5"]`, a path,
URI, digest, or padded value, because that is a model/source reference disguised
as a host label. Source refs and scenario refs still go through the normal
forbidden-model identity gate.

### ExtensionEvalOnlyQualityRunner (ExtensionEvalOnlyQualityRunner.cs - QUALITY-02)
Eval-only helper runner for QUALITY-01/QUALITY-02 score evidence. It validates
approved local/private eval-only rows, scores only `USER_ADAPTIVE_EVAL_ONLY`
rows through `ExtensionQualityScoring.Score`, excludes `EVIDENCE_ONLY` and
`COMMON_BLOCKED` rows from scoring, and writes JSON, JSONL, and Markdown
reports. This deterministic rubric runner is labelled eval-only/helper/internal
baseline evidence only; it is not semantic, trainable, runtime, token-savings,
learnability, target-promotion, locator-update, common-readiness, or final
readiness authority. Scored rows must declare `prompt_sha256`,
`mode=baseline_vs_adaptive_pair`, and
`evidence_scope=local_private_eval_only` before scoring. Generated reports carry
first-class `synthetic_fixture_only` and `actual_approved_eval_executed`
boundary fields so synthetic fixture evidence cannot be confused with an
approved eval execution.
```csharp
public sealed class ExtensionEvalOnlyQualityRunner
{
    public OperationResult<ExtensionEvalOnlyQualityRunnerReport> Run(ExtensionEvalOnlyQualityRunnerOptions options)
    public OperationResult<IReadOnlyList<ExtensionEvalOnlyQualityRunnerInputRow>> ReadInputRows(string inputJsonlPath)
    public OperationResult<ExtensionEvalOnlyQualityRunnerValidation> ValidateRows(
        IReadOnlyList<ExtensionEvalOnlyQualityRunnerInputRow> rows)
    public OperationResult<IReadOnlyList<string>> WriteReportFiles(
        ExtensionEvalOnlyQualityRunnerOptions options,
        ExtensionEvalOnlyQualityRunnerReport report)
}
```

### PromptToTaskMachine (PromptToTaskMachine.cs — Phase 40)
Skeleton machine. NOT trained — no semantic task inference implemented.
```csharp
public sealed class PromptToTaskMachine
{
    public const string NotTrainedStatus = "not_trained_no_loaded_state";
    public const string LoadedStateReadyStatus = "loaded_state_ready_no_inference_implemented";
    public const string NotReadyTaskType = "not_ready_no_semantic_task";

    public PromptToTaskMachine()
    public PromptToTaskMachine(IPromptToTaskLearnedStateLoader learnedStateLoader)
    public OperationResult<PromptToTaskResponse> Translate(PromptToTaskRequest request)
}

public interface IPromptToTaskLearnedStateLoader
{
    OperationResult<PromptToTaskLearnedStateDescriptor> Load();
}

public sealed record PromptToTaskLearnedStateDescriptor(
    string StateId, string ManifestId, string ManifestSha256, string MachineType,
    string SchemaVersion, string SourceBaseCommit, string StateSha256);
```

---

## Quick Lookup: "Which interface do I need?"

| I want to… | Interface | Assembly |
|---|---|---|
| Train a domain learning machine | `ILearningMachine<TDomain>` | AgentInfrastructure.Logical (00.Core) |
| Pair personal + global machines | `ILearningMachinePair<TP, TG>` | AgentInfrastructure.Logical (00.Core) |
| Run the orchestrator | `ILogicalOrchestrator` | AgentInfrastructure.Logical (00.Core) |
| Implement a logical flow | `ILogicalFlow<TInput>` | AgentInfrastructure.Logical (00.Core) |
| Implement a single executable cell | `ILogicalUnit<TIn, TOut>` | AgentInfrastructure.Logical (00.Core) |
| Save/load agent session | `ISessionStorage` | AgentInfrastructure |
| Read files from disk | `ICodeReader` | AgentInfrastructure |
| Write files to disk | `ICodeWriter` | AgentInfrastructure |
| Call the LLM | `ILlmClient` | AgentInfrastructure |
| Decompose a task | `ITaskDecomposer` | AgentAlgorithms |
| Sort tasks by dependency | `DependencyGraph` (class) | AgentAlgorithms |
| Launch sub-agents | `IAgentMessageBus` | AgentAlgorithms |
| Filter skill list | `ISkillFilter` | AgentAlgorithms |
| Classify text → domain | `ISemanticCompiler29` | SemanticCompiler29 |
| Detect programming language | `IStackDetector29` | SemanticCompiler29 |
| Run full orchestration | `OrchestratorFacade` | OrchestratorModel |
| Run project-wiki plugin prompt | `ProjectWikiOrchestrationFlow` | OrchestratorModel |
| Quality-check output | `QualityOrchestrator` | OrchestratorModel |
| Run project-local documentation/wiki flow | `ProjectDocumentationPipelineFlowAdapter` | ProjectWikiDomain |
| Answer project-local wiki questions | `ProjectLocalWikiOrchestrator` | ProjectWikiDomain |
| Build wiki intent from user prompt | `IIntentBuilderUnit` | ProjectWikiDomain |
| Scan project file system | `IProjectScannerUnit` | ProjectWikiDomain |
| Plan wiki evidence requirements | `IEvidencePlannerUnit` | ProjectWikiDomain |
| Select orchestration units | `IUnitSelectorUnit` | ProjectWikiDomain |
| Compose human answer route | `IRouteComposerUnit` | ProjectWikiDomain |
| Verify orchestration result | `IOrchestrationVerifierUnit` | ProjectWikiDomain |
| Index codebase for training | `IProjectIndexer` | ContinuousLearning |
| Route user feedback | `IFeedbackRouter` | ContinuousLearning |
| Run LoRA adaptation cycle | `IContinuousLearningPipeline` | ContinuousLearning |
| Generate orchestration plan (trained only after passed eval gate) | `OrchestrationPlanMachine` | ProjectWikiDomain |
| Learn flow grounding from DPO pairs | `PromptFlowGroundingModel` | ProjectWikiDomain |
| Run the ordinary project-wiki training request so the admitted routing decision reaches the training flow | `ProjectWikiOrdinaryTrainingCaller` | ProjectWikiDomain |
| Select skills for a prompt (typed baseline/contract; semantic quality unclaimed) | `SkillSelectionMachine` / `IMachineTraining<TDomain>` | SmartSkillsDomain |
| Load universal skill library | `ServerSkillLibraryRegistry` | SmartSkillsDomain |
| Plan skill library upgrade | `SkillLibraryUpgradePlanner` | SmartSkillsDomain |
| Validate xiigen extension request | `XiigenExtensionApiContract.ValidateRequest` | SmartSkillsDomain |
| Run QUALITY-02 eval-only score rows | `ExtensionEvalOnlyQualityRunner` | SmartSkillsDomain |
| Orchestration reasoning (skeleton) | `OrchestrationReasoningMachine` | SmartSkillsDomain |
| Prompt-to-task translation (skeleton) | `PromptToTaskMachine` | SmartSkillsDomain |

## Translation DPO reproducibility interfaces

| I want to… | Interface / type | Assembly |
|---|---|---|
| Carry server-owned DPO seed plus LoRA topology | `DpoTrainingReproducibilityContext` | DPO |
| Describe the authority-bound seeded LoRA shape | `DpoTrainingSeededLoraTopology` | DPO |
| Apply one atomic seeded topology to policy, reference and fresh-load | `DpoTrainingSeededLoraTopologyPreparer.ApplyFreshSeededTriple` | DPO |
| Validate continuation fresh-load/reference provenance before checkpoint load | `DpoTrainingSeededLoraTopologyPreparer.ValidateSeededRole` | DPO |
| Expose DesignConversion’s canonical LoRA shape without leaking constants into translation | `DesignConversionDpoPolicySeededLoraTopologyBridge.CreateCanonicalSeededLoraTopology` | DesignConversionDomain |
| Run initial Translation DPO with all three server-owned model roles | `TranslationDpoTrainEvaluateRunner.Run(... policy, reference, freshLoad, broker, options)` | TranslationDomain |
| Refuse a TRAIN row whose effective sides matched after the preparation | `TranslationDpoTrainerBridge.BuildTrainDpoBatches` (the refusal code `TranslationDpoTrainerBridge.IndistinguishableEffectivePairErrorCode`) | TranslationDomain |
| Choose the version of the preparation representation: the full material or the former halving of the window | `TranslationDpoTokenizationSettings.PreparationMaterialVersion` (`TranslationDpoTextFeaturizer.FullMaterialPreparationVersion` by default, `TranslationDpoTextFeaturizer.HalvedWindowPreparationVersion` is the historical one) | TranslationDomain |
| Refuse a preparation whose full material does not fit into the window of the model | `TranslationDpoTextFeaturizer.BuildRecord` (the refusal code `TranslationDpoTrainerBridge.PreparationFullMaterialOverflowErrorCode`) | TranslationDomain |

The two-model Translation DPO runner entry point is legacy and fails closed. The live initial-training path requires three model factories so the fresh-load model is seeded before any future continuation can load a policy checkpoint into it.

## 27.TranslationDomain — the difference of the sides must survive until the input of training (17 November 2026)

**What was not closed.** Preference training (DPO, Direct Preference Optimization) learns
from the difference between the accepted and the rejected side of a row. But the preparation of a row changes the text
before it becomes an input of training: it removes the teacher's service diagnostics, normalizes
spaces and case, encodes words into a limited vocabulary and cuts the sequence to the length of the
window. After this two sides that differ in content can become ONE AND THE SAME training
material, and the existing checks do not catch this, because they compare the fingerprints of the raw
text, and those stay different. Such a row went into training silently and carried no
preference lesson.

**What it became.** In `27.TranslationDomain/TranslationDpoTrainerBridge.cs` a check appeared,
`ValidateEffectivePairContrast`. It compares exactly what training receives: the length
of the sequences, the token identifiers of the record themselves
(`TranslationDpoBatchRecord.ChosenTokenIds` / `.RejectedTokenIds`), the final tensors of the
identifiers of the batch (`DpoBatch.ChosenIds` / `.RejectedIds`) and the attention masks
(`DpoBatch.ChosenMask` / `.RejectedMask`). A refusal is given only when all
four parts match COMPLETELY; any divergence leaves the row distinguishable, and it passes on as before.

**Where it stands.** Inside `BuildTrainDpoBatches`, right after a successful preparation of the row
(`TranslationDpoTextFeaturizer.BuildRecord`) and BEFORE `records.Add`. That is, before the snapshot of the
mutation is built (`BuildMutationBatchSnapshot`), before the factory of the trainer and before any edit of the state of the model.
The refusal is returned in the ordinary result envelope and contains the identifier of the row (`PairId`);
no exception of its own is thrown. The refusal code is
`TRAIN_EFFECTIVE_PAIR_INDISTINGUISHABLE_AFTER_PREPARATION`.

**The row does not disappear quietly.** This is a named refusal of the whole assembly of the batch and neither a skip of a pair nor a
silent filtering: the original evaluated row is not rewritten, the second side is not
substituted, no new material is gathered, the teacher is not called.

**What this check does NOT prove.**

- Damage to any specific published training has NOT been established. The check
  closes the possibility of losing the signal in future runs and does not prove that past
  runs are spoiled.
- In the 12 rows of the existing corpus that were viewed separately, no pair whose two sides coincide was found.
  This is exactly the whole training section of the seeded corpus
  `27.TranslationDomain/SeedData/language-translate-seed-v1.jsonl` (12 training rows and 4
  held-out ones), and with the check switched on all 12 rows pass it natively: the set
  `TranslationDpoTrainerBridgeTests` is green. Other sets of training data and sets already
  published were NOT examined. Therefore one cannot claim "all corpora are clean", just
  as one cannot claim "the corpus is spoiled".
- The contract of the meter on held-out rows did NOT change: the ban concerns only the
  training path TRAIN. Held-out rows still go into
  `BuildHeldOutEvaluationDpoBatches` without this check.
- The exact path (`DpoExactPairMaterial.CreateBatch`) has its own check of the equality of the sides
  in another producer of the material and is not touched; the tokenization settings, the version of the material
  (`MaterialVersion`), the training target and the checkpoints did not change.
- This edit performs no training run, teacher call or model call and does not
  require any.

## 27.TranslationDomain — a training pair no longer loses the question itself (17 November 2026)

**What was broken.** The preparer of a training pair divided the window of the model in half between the condition and the
answer: with a window of 64 the condition was left with exactly 30 places. A measurement by live code on the seeded
corpus `27.TranslationDomain/SeedData/language-translate-seed-v1.jsonl`: the condition of the row
«Good morning, we start the demo at nine.» takes 45 tokens, the one of the row «The client approved the
small pilot today.» takes 43; the metadata of the condition and the service instruction together eat up 35 tokens,
therefore the source phrase itself begins at position 36 and did not get into the budget of 30 at all.
The full material of these rows needs 57 and 53 places of 64, that is, it fitted, and was still
lost. The model saw a task without the question.

**What it became.** In `TranslationDpoTextFeaturizer` the condition of a row is computed EXACTLY ONCE and
given to both sides of the pair, therefore the identifiers of the condition of the accepted and the rejected side
match byte for byte. Before the batch is assembled the contract of completeness applies: if the
condition + the longer side of the answer + three service tokens (the beginning, the separator, the end)
fit into the window of the model, the full condition and the full answer are passed without cutting; if they do not fit,
the preparation gives a named refusal that names the row, its section (TRAIN or HELDOUT), how many places
are needed and how many are available. The refusal code is
`PREPARATION_FULL_MATERIAL_DOES_NOT_FIT_CONTEXT_WINDOW`.

**A narrow version of the representation.** The field `PreparationMaterialVersion` was added to
`TranslationDpoTokenizationSettings`. By default the profile of the full material applies
(`translation-dpo-preparation-full-material-v2`). The former halving of the window stays
available only by an explicit choice of the historical profile
(`translation-dpo-preparation-legacy-v1`) and keeps today's behaviour of cutting; it is
chosen by the checks whose subject is the former layout of the window itself. An unknown value does not
get the silent behaviour of any of the profiles: this is the refusal
`PREPARATION_MATERIAL_VERSION_UNSUPPORTED`. Both typed overloads of `BuildRecord`
work on one and the same chosen version.

**Where it stands.** Inside the common private `BuildRecord`, after the existing admission checks and
after the teacher's service diagnostics are removed, but BEFORE `DpoBatch` is assembled. That is, the refusal comes
before the mutation snapshot, before the trainer factory and before any edit of the state of the model.

**The limits.** The source of the condition did not change: for TRAIN it is the admitted `TrainerPair.Prompt`,
the source phrase is NOT restored from `record.Input` (this is metadata that did not pass the same
admission); for HELDOUT the former lawful source of its typed overload stays.
The check of the difference of the sides stays only with TRAIN: a held-out row with identical answers
is admitted if the material fits, and at the same time it still does not pass the admission of training.
Raw Prompt/Chosen/Rejected, the authorship, the provenance, the mapping of a word to a number, the service
tokens, the removal of diagnostics, the former training target, the version of the batch material and the size of the window did not
change; the window of the product was not enlarged anywhere.

**What this edit does NOT prove.** It performs no training run, no teacher call and no repeated
spending of a lesson already counted. An improvement of the trained model is not claimed and not
measured: the preparation of the material and the boundary of the refusal were checked and not the quality of training.
The wiring of the run (preparing both sections before the factory), the version fields in the run report and in the snapshot of the
mutation, the reconciliation of the schema and of the compatibility key in composition and the reconciliation of the version of the source report in the
continuation of training are NOT a part of this edit.

## 12.SemanticCompiler — negation at a separate training entry point; compatibility of the former path (3 November, clarified 17 November 2026)

**What was broken.** The words "not" and "no" stand in the common set of stop words, therefore the splitting
of the first level removes them, and a trainable unit that learns from the words of a name physically
cannot tell `IsNotEmpty` from `IsEmpty`: its input holds the same words. The experiment
measured this directly: negations were kept 0 of 2 without the edit and 2 of 2 with the edit.

**Why a separate entry point was kept.** In the experiment the PPL values 3,8458932055013695 and 4,779225984271398
were obtained on different vocabularies 6/8 and streams 9/11. The numbers are kept, but their ratio does not
measure a regression of one unchanged quality and by itself does not apply the 5% threshold.
The chosen opt-in keeps the compatibility of the former consumers: the common Stopwords set applies
in the normalizer, the family collector and the ordinary compression; the separate training entry point keeps not/no.

**What it became.**

```csharp
public static readonly IReadOnlySet<string> PolarityKeepWords;              // exactly {"not","no"}
public static bool IsStopword(string w, IReadOnlySet<string>? keepWords = null);
public static List<string> Level1Tokens(string csharpSource, IReadOnlySet<string>? keepWords = null);
public static List<string> Level2Tokens(string csharpSource, IReadOnlySet<string>? keepWords = null);
public static IReadOnlyList<string> AstTokenizer.TokenizeForPolaritySensitiveTraining(string csharpSource);
```

The common set of stop words was **not touched by a single word**. The exceptions are an optional last
argument with the value "empty", therefore without the argument the sequence of tokens is the former one and all current
callers work without edits. The exceptions are passed **only** by the training entry point that is sensitive to
polarity; the normalizer, the family collector and the compression path that feeds the perplexity estimator
do not pass the argument. Without keepWords the result of the former path is kept.
The check of token equality confirms this compatibility; it does not measure the time/memory of the
new path or the quality of a future learner. The common mode is not switched on by this clarification.

**What this does NOT do.** Not a single unit is called trained, and not a single current
caller is switched to the new entry point: switching the common path would change the already recorded
streams of other experiments. The remaining connection of a specific trainable unit to the training entry point is done under
card 115 on the same four files and three reads, with a ready state or at most one fit.
A new proof of hypothesis P120 is not required for this.

**Checks.** `Tests/ExperimentFixes/StopwordPolarityExceptionTests.cs`: the compatibility of the
former output at both levels and on ordinary source code, the training path keeps negation, the compression path
and the normalizer still remove it, the other stop words behave as before on both
paths, the set of exceptions is named by exactly two words, the edge case of empty source code. The former rule
is reproduced by a function of the input, the dependence on the input is shown by a second input. The historical record of 3 November about the initial launch: there was no run:
direct commands to build and run tests are forbidden by the permission policy, they are not
called green.


**Boundary 115 in this part is closed at 7732ebef.** The public set of negation words is given out frozen: it has no mutable view at all, a cast to a mutable set gives nothing, and a change through the common collection contracts is rejected by the set itself; the declared type of the field is the former one, therefore the current callers did not change. Published by the commit `edaa7584b9e`; the remainder of the same work item is the contract of the actual answer held by the owner of the polarity sequences, and it goes under its own assignment. _The former wording, kept: "The remaining boundary 115 at 77c8495. The public fixed PolarityKeepWords is so far implemented by a mutable HashSet. Keep not/no and OrdinalIgnoreCase in a structurally immutable set; the current audit does not declare this C# edit done."_ With the same small correction, bring the former interpretation of PPL in the comments into line in AstTokenizer/Pipeline/test. The clarification and a sufficient check without Train/Predict are in [card P120](plans/replanning-possible-diffs/experimets/cards/P120-semantic-compression-laws.md).

## 35.ExperimentsV2 — the contract of a base type is recognized by identity and not by a substring (3 November 2026)

**What was broken, on two sides at once.** The discriminator of the contract recognized the base type by a
LITERAL substring: the required name stood as a constant string in the code and was compared by substring with the
text of the contract, and the actual one by substring with the free text fields of the package
(`35.ExperimentsV2/Experiments/P3LearningFromFailureProof.cs`, former lines 259 and 449–458). A
substring has two quiet troubles. A compound name: a class derived from `BaseServiceAdapter` contains the substring
`BaseService`, and the answer "the contract is kept" is given confidently and wrongly. A renaming: if
the contract requires `ProjectService`, the constant `BaseService` will never match, and the answer "not
kept" is given confidently and wrongly too, both times silently, without a loud error.

**What it became.** `35.ExperimentsV2/Experiments/BaseContractIdentityDiscriminator.cs`:

```csharp
public static BaseContractVerdict Decide(
    string? requiredBaseTypeIdentity,
    IReadOnlyList<string>? observedBaseTypeIdentities,
    LearnedCoverageSignal? learnedSignal = null);
```

The required name comes from the run-time contract, the actual one from the list of declared base
types, and IDENTITIES are compared: an exact match of the name. The normalization of an identity is named: leading and trailing
spaces and a qualification by a namespace do not change the identity, a qualification by generic parameters does not either, while
CASE does change it: type names in this language differ by case. The decisions: `BASE_CONTRACT_SATISFIED`,
`BASE_CONTRACT_MISSING`, `BASE_CONTRACT_UNDECIDABLE_BY_IDENTITY` with the reason codes
`BASE_CONTRACT_REQUIREMENT_NOT_DECLARED` and `BASE_CONTRACT_BASE_TYPES_NOT_OBSERVED`.

**The trained memory is a signal and not an authority.** `LearnedCoverageSignal` (the answer of the memory, the coverage,
the confidence) is part of the verdict as an observation and NEVER overrides the comparison of identities; when the
identities cannot be compared, the signal does not become the answer either: the honest "it cannot be
decided" becomes the answer. The reason for the requirement was measured by the experiment: an arm trained on a wrong label reproduced
a wrong answer with the confidence 1.0000, so confidence cannot be a threshold of trust.

**A named boundary of the recorded numbers.** The packages of the historical experiment have no list of declared base
types: the field `DeclaredBaseTypes` was added as an optional last argument (all present
constructions of packages work without edits) and is empty in the saved data. For such packages the answer
stays the former text signal and is marked as "cannot be decided by identities", exactly so
that the measured and recorded numbers of the past run are not rewritten by this edit. Where the
list is declared, identities decide, and a substring cannot override them.

**Checks.** `Tests/ExperimentFixes/BaseContractIdentityDiscriminatorTests.cs`: a compound name of the
base type, a renamed contract, a memory with a wrong answer at the confidence 1.0000 and its
reverse half, an honest refusal when the observation is absent and when the requirement is not named,
the normalization of an identity (namespace and generic parameters yes, case no), a positive
control of an ordinary match. The former rules are reproduced by functions of the input, the dependence on the
input is shown by a second input. There was no run: direct commands to build and run tests are forbidden
by the permission policy, they are not called green.

## 27.TranslationDomain — the version number of the state is read as a long integer (3 November 2026, a repair of the build)

**What was broken.** The counter of publications of the state version is declared as a **long** integer
(`TranslationMachine.cs`, the record of the published version), while three places read it as an ordinary
integer: the public property of the version number, the field of the base in the record of the losing candidate and the field of the
winning version. In C# long is not implicitly converted to int, so **the translation domain did not
build**. The declaration as long came with the commit `a28bc355146` on 2 November; the third error was added by the
piece about the record of the candidate on 3 November.

**Why a widening and not a cast.** A cast to an ordinary integer would silently truncate the number
after the limit of an ordinary integer: two different publications would get one number, and the conditional
publication by the version number would stop distinguishing them. A silent truncation here is worse than a refusal of the
build. The property cannot honestly refuse: a refusal from a property is an exception, and the rule of the project
forbids exceptions for ordinary logic. Therefore the readers were widened to the type of the value itself:
the number of a publication is a monotonic value, and a long integer is its canon, already chosen in the record of the
version.

**What changed by types:** `CurrentStateVersion` → `long`; the optional arguments
`expectedStateVersion` of training a structural batch and of the measurement on a named version →
`long?`; the fields of the record of the candidate `BaseStateVersionNumber` → `long` and `WinningStateVersionNumber` →
`long?`, the same types in the checkable pointer to the record.

**Whom the change of the type touched.** `CurrentStateVersion` has no product callers at all,
only checks; all their uses either infer the type themselves or compare long with long.
Files of candidate records already written are read as before: the only text rule has no
numeric converters, the number is written and read as an ordinary number, and the former small values
are parsed into long without a loss.

**Checks.** `Tests/ExperimentFixes/StateVersionWideningTests.cs`: the types are pinned directly
(a narrowing back will fail at once), a number above the limit of an ordinary integer goes through the real
product path of writing text without a loss, a small value already written is read as the same
number and stays an ordinary number without quotes in the text.

**The honest boundary.** This was **not checked** by a compiler: the build in the executor's environment is refused by
permissions. The proof is an analysis of the types at every place plus the written checks. This is not called a green
build.

## 11.DPO — checking the owner at the boundary of changing live weights (3 November 2026)

**What was broken.** At the boundary of changing weights there was no declared owner at all. Who the
recipient was, was decided by whoever passed the model: by asking to train one project and passing the model of
another, a caller got an update of the weights of the other project without a single objection. Experiment one hundred
and twenty-one measured this directly: the right address of the recipient was 0 of 1 before the edit and 1 of 1 after it;
the fingerprint of the weights is the same in both worlds, the divergence of the product meter is exactly zero:
ONLY the owner differed, and it was caught by a checker of fingerprints and not by the product.

**What it became.** The owner is declared by the side that ISSUES the capability of changing
(`DpoMutationAdmissionCapability.Issue(issuer, declaredOwnerId)`; the argument is optional and
last, therefore all present issuing calls work without edits). The fingerprint of the actually changed
set of weights is computed by the trainer itself from the bindings of the recipient and the identity of the frozen reference
(`11.DPO/DpoTrainer.cs`, `MutatedWeightsIdentity`). The register of pairs "owner ↔ set of weights"
(`11.DPO/DpoMutationOwnerLedger.cs`) belongs to the issuing side and not to the caller. Since 13 November
2026 it is common to all capabilities of one issuer and has received a scope, see the update
below; until 13 November 2026 it was kept inside every issued capability separately, and therefore the
half of the check "the same set of weights under another owner" could not work between two issues of one server.
The refusal is expressed by the same admission exception as before, with new
named codes: `DPO_TRAINER_DECLARED_OWNER_OVER_FOREIGN_WEIGHTS` (the same owner over another
set of weights), `DPO_TRAINER_WEIGHTS_CLAIMED_BY_ANOTHER_OWNER` (the same set of weights under another
owner), `DPO_TRAINER_EMPTY_WEIGHTS_IDENTITY` (an empty fingerprint does not pass silently).

**What the identity rests on and who can forge it.** The identity rests on the sameness of REFERENCES to the
actual objects of the quantities: the bindings of the recipient are selected by references to the parameters of the installed
overlays, the identity of the reference is computed by the recipient once at the capture. The caller cannot
CLAIM a fingerprint about itself: it either passed the same objects or others. What this check does **not**
close: internal access to the training assembly is granted by the NAME of an assembly, therefore under a permitted
name one can issue a capability to oneself and declare any owner. The check catches a contradiction of
declarations over one set of weights; it does not make the name of an assembly a checkable identity, and
that hole is not repaired by a renaming.

**A decision of the owner of the project that is not chosen here.** The outer contour can be closed in two
mutually exclusive ways, and both are product ones: replace granting internal access by the name of an
assembly with a checkable identity (a strong name or a signature), or remove the grant of internal access and
open a narrow public way to obtain a capability for a test bench. The first way breaks the integration
for everyone who builds the project without a signature; the second widens the public surface where today there is
none on purpose. The choice stays with the owner of the project and is described in record 117 of the single
registry of transfers.

**Checks.** `Tests/ExperimentFixes/DpoMutationOwnerIdentityTests.cs`: the current bypass is
reproduced directly (the assembly of the checks, which is not one of the three product parts, issues
a capability to itself and receives the permission only because its name is put on the list);
two owners over one set of weights; one owner over two sets; an honest repeat;
an empty fingerprint; the boundary of the capability refuses with the same admission exception and keeps the former
path without a declared owner. The former rule of the boundary was ITSELF a constant, it accepted
any pair, and this is said directly: no input is invented for it. There was no run: direct commands to
build and run tests are forbidden by the permission policy, they are not called green.

_Note of 24 November 2026._ The words "keeps the former path without a declared owner" in
the paragraph above describe the state BEFORE 24 November 2026. Since this date issuing the right without a
declared owner is closed, and there is no such path in the product any more. The former text is left as
history; the current description is in the update of 24 November 2026 at the end of this section.

### Update of 13 November 2026 — the live identity of weights, a common register with a scope, the ordinary training path

**Which two holes stayed open after 3 November.** The first: the fingerprint of the changed set
of weights was assembled from the CONTENT of the frozen reference and the NAMES of the binding keys. For two recipients
captured from one and the same checkpoint file both of these parts match completely
(the content of the reference is the same, the names of the keys are the same, the bytes of the weights are equal), while the objects of the quantities
in memory are different. The former fingerprint came out THE SAME for them, therefore the holder of a capability
issued for one project substituted the overlay of another, and the boundary silently accepted the substitution.
The second: the ordinary issuer on the training path
(`14.ContinuousLearning/Core/ServerOwnedLegalTrainingTeacherAdmissionAuthority.cs`) issued a
capability WITHOUT a declared owner, and with an empty owner the check exits at once, that is, on
the ordinary training path the whole check was switched off.

_Note of 24 November 2026._ The caveat "with an empty owner the check exits at once" is right only
for the state BEFORE 24 November 2026. Since this date there is no empty owner at all, and an empty
value would mean a refusal and not exiting the check; see the update of 24 November 2026 at the end of
this section.

**What it became.** `11.DPO/DpoLiveParameterHandles.cs` appeared, a server table of identifiers
of live parameter objects on a conditional weak table with a counter: one object has one unchanging
identifier, different objects have different ones. The hash code of the object was intentionally not taken as the identifier: it is
32-bit and collides for different objects. The recipient
(`DpoProjectLoraRecipient.LiveParameterIdentity`) computes the live identity once at the capture, in
the same unchanging order of keys. The fingerprint `MutatedWeightsIdentity` is assembled from three
signed parts, `живые-параметры` (live parameters), `эталон` (reference), `ключи` (keys), so that a refusal shows which
part diverged.

**The common register and its scope.** The issuer keeps ONE register per issuer instance
(`_dpoMutationOwnerLedger`) and passes it into every issued lease, and the lease into every
issued capability (`Issue(issuer, declaredOwnerId, ownerLedger, scopeId)`; all three arguments are
optional and last, therefore the former issuing calls work without edits). The halves of the check are
separated by scope, and this is not cosmetics: the issuer lives long (it lies as a field of the composition of the
model server and as a field of the incremental trainer), the register is never cleaned, and the live identity
is tied to objects in memory, therefore after the same model is reloaded the fingerprint is different. Therefore
the half "owner → set of weights" applies within ONE lease (its key is the scope and the
owner together; the lease takes the scope from its single lifetime object through the same
table of identifiers), while the half "set of weights → owner" stayed common to the whole instance of the
issuer keyed only by the live fingerprint. Without this separation a second honest pass of the same
project with a reloaded model would get a refusal: the boundary would break honest work. A capability
issued without a lease creates the scope itself and behaves as one capability.

**The ordinary training path.** Both ways of issuing the trainer's capability, the separate one
(`IssueDpoTrainerMutationAdmissionCapability`) and the one in the composition of a set (`IssueAdmissionCapabilities`),
take the project assignment FROM THE SERVER ADMISSION (`Admission.PolicyIdentityRef`, a hash reference to
the policy) and not from the caller, and pass it as the declared owner together with the common register and the
scope of the lease. An empty or blank assignment no longer leads to silent unchecked issuing:
the named refusal `LEGAL_TRAINING_UNKNOWN_PROJECT_DESTINATION` with a Russian reason arises. The issuing of the
capability of the logical boundary (`LogicalDpoMutationAdmissionCapability`) did not change: this is another
boundary, and it stays separate work.

**What this still does not close.** The name of an assembly did not become a checkable identity: under a permitted
name one can issue a capability to oneself and declare any owner. A fresh lease plus a substitution
by the very first move is not caught either: nothing has been pinned in the new scope yet. Both cases are closed
only by a trusted list "project → its model", the separate work of record 117 of the single registry of
transfers. The live identity applies inside one process and is not the identity of a project on
disk.

**Checks and the run.** To the former six cases in
`Tests/ExperimentFixes/DpoMutationOwnerIdentityTests.cs` five were added on the real path
"producer of the recipient → trainer", without strings made different in advance: an honest repeat over a real
recipient; a substitution of the overlay of another project from the same checkpoint file, refused before the
weights are changed (the values of the quantities, the step and the moments of the optimizer, the random state are compared before
and after); a second owner on the same weights through the common register; the ordinary issuer carries the assignment from
the admission and refuses an empty one; a second honest pass of the same project after the model is reloaded
passes, while a substitution inside one lease is still refused. Unlike the slice of 3 November,
the run HERE WAS PERFORMED: the build of the affected projects and a run of the class by a filter, all eleven
checks are green by name. The sensitivity was checked by returning the former formula of the fingerprint: exactly the
substitution check failed, and it failed by a comparison of values (`Assert.Equal`: expected
`DPO_TRAINER_DECLARED_OWNER_OVER_FOREIGN_WEIGHTS`, observed "the substitution was accepted") and not by a crash.

### Update of 13 November 2026 (the second edit of the day) — a declared owner without a project recipient

**Which hole stayed open after the first edit of this day.** The check of the owner in the trainer
was performed ONLY when a project recipient was passed (`11.DPO/DpoTrainer.cs`,
`AcquireMutationPermit`). But the public admitted constructor of the trainer does not accept a recipient
at all, and neither does the prepared continuation (`CreateForPreparedContinuation`). At these two entry points
the field of the recipient stayed empty, the whole check was skipped entirely, and the updater took steps on ALL
quantities of the passed model (`ApplyOptimizer`, the branch without a recipient). The holder of a capability
issued for one project passed the model of ANOTHER project into such a constructor and changed its weights
without a single objection.

Why the former cases did not catch this: there both sides of the check are present, another project's
overlay is presented, and the register sees a CONTRADICTION. Here there is no second side at all, there is nothing to compare with, therefore
the former check was silent. This is another hole, and it has its own refusal code.

**What it became.** One refusal was added to the same common door of changing weights: when a capability carries a
declared owner (`DeclaredOwnerId` is not empty) and a project recipient is not passed, the change of
weights is refused with the named code `DPO_TRAINER_DECLARED_OWNER_WITHOUT_PROJECT_RECIPIENT` BEFORE
the first mutation: in the constructor, before the results folder is created and before the first pass of the model.
This door was chosen because all entry points of change call it: the single step, the group one, the vector one and the
constructor itself.

**What intentionally did NOT change.** The former path without a declared owner is kept entirely: with an
empty declaration the condition is false. Constructors with no server permission at all do not get here:
the former refusal about the absence of a permission stops them. The card requires this verbatim:
a missing project binding must not be replaced by a common ban of all old calls.

_Note of 24 November 2026._ This paragraph is the state BEFORE 24 November 2026, and exactly its first
two sentences are false since this date: there is no former path without a declared owner any more, the condition
with an empty declaration is no longer false, and the clarification "the declared owner is not empty" in the paragraph "What
it became" above has lost its meaning, because it is never empty. The former text is left as
history. The requirement "not an indiscriminate ban" from the last sentence stays in force verbatim;
see the update of 24 November 2026 at the end of this section.

**An open product boundary that this edit laid bare, a decision of the owner.** The refusal showed
that both branches of the trainer factory without a recipient
(`18.CapabilityTraining/LlmIngredientLogicalUnits.cs`, the prepared continuation and the ordinary
admitted constructor) hold on the product path a capability WITH a declared owner but do not pass a
recipient. That is, the hole is not a corner case but the main training path for inexact material.
Two product runs of the composition became red exactly for this reason:
`IncrementalTrainerDpoWiringTests.StableDpoExecutor_ProductionRequestAndMutationSinkSharePreparedInputs`
and `IncrementalTrainerDpoWiringTests.ProductionTp1Composition_ConfiguredStepTwoPublishesStepTwoDpoArtifacts`.
This can be closed only by giving these branches a real recipient: the set of overlays and the setting of the
overlays are already available there as arguments of the same factory. This is a separate product piece, and it is not
done here; the expectations of these two checks were NOT adjusted to the refusal and the checks themselves were not switched off.

> **A correction of the same day (a repair following the architect's verdict).** The paragraph "An open product
> boundary" above describes the state BEFORE the repair and is kept as history. The repair is done: the ordinary
> branch of the trainer factory now captures a real recipient in the same way as the branch of
> exact material and passes it to the trainer together with the proof of the continuation; a profile of
> execution is not invented for it: an empty value is passed, that is, exactly what this
> branch passed before too, and the memory of the reference answers stays switched off. Both reddened
> product checks of binding the trainer are green again.
>
> **The branch of the prepared continuation did NOT receive a recipient, and I name the reason as a fact.**
> The capture of a recipient for its models is refused with the named code "the recipient is invalid"
> (`DPO_PROJECT_LORA_RECIPIENT_INVALID`): measured by a run, 24 checks of the family of the
> prepared continuation reddened exactly at this capture. Inventing a recipient for it and
> weakening the trainer's refusal is forbidden, therefore the branch is left exactly as it was. While a capability
> of this branch does not declare an owner, it works as before; with a declared owner it is
> stopped by a named refusal. Two honest outcomes for it (either the trusted issuer does not
> declare an owner for such a path, or the path refuses) are chosen by the architect and not by the
> executor.
>
> **The time of creating the results folder of the ordinary branch is kept as it was.** Moving the branch to the
> internal factory of the project overlay would bring, together with the address, the factory's own time of creating the
> folder too: the public admitted constructor created the folder AT ONCE at construction, while that
> factory puts the creation off until the first publication. Nobody ordered this change of behaviour,
> therefore the factory received an optional last argument of deferred creation with the default value
> "yes": the branch of exact material and all former calls do not change by a single character, while the ordinary
> branch passes "no" and creates the folder at construction, as before. There is an acceptance case for this,
> and its sensitivity was checked by a deliberate corruption within bounds: when the argument is ignored, exactly it
> reddens, by a comparison of the state of the disk.
>
> **An honest fact established by measurement.** The set of quantities that actually move
> does NOT change from this repair: applying the overlays removes the gradient from all base quantities,
> therefore "all quantities with a gradient" and "the bindings of the recipient" are one and the same set; a direct
> comparison gave 4 against 4. What was repaired is not the mobility of the weights but the possibility to check whose
> weights these are. An empty set of overlays stays an honest case without an address: applying the overlays
> returns an empty set with an empty list of target submodules (`10.LoRA/LoraApplicator.cs`), and
> there is no recipient to be had from it.

**Checks and the run.** Four cases were added to `Tests/ExperimentFixes/DpoMutationOwnerIdentityTests.cs`:
one's own recipient passes two real training steps and the weights really change, while the
fingerprints of the weights, of the updater and of the random stream contain real fields; a declared owner
through the admitted constructor without a recipient is refused with the named code, the results folder is not
created, the numbers of the weights and the random state did not move, and the same refusal closes the prepared
continuation; the same constructor WITHOUT a declared owner still passes and really
trains; the ordinary issue without an owner does not reach the change of live weights, because the trainer does not
accept its type at any of its entry points. The run was performed: the class of the owner is 15 of 15 green
by name. The sensitivity was checked by a real deliberate corruption of the boundary and not by reasoning: with the refusal condition
inverted, the refusal check failed BY A COMPARISON OF VALUES (`Assert.Equal`: expected
`DPO_TRAINER_DECLARED_OWNER_WITHOUT_PROJECT_RECIPIENT`, observed "the mutation is permitted") and not
by a crash, and together with it the positive control of the former path failed, that is, the protection from an indiscriminate
refusal is sensitive too.

_Note of 24 November 2026._ Two of the cases listed above describe the former
state since this date: "the same constructor WITHOUT a declared owner still passes" and "the ordinary issuing
without an owner does not reach the change of live weights"; there is no issuing without a declared owner any more.
The positive control of the former path is kept but rewritten under a new name: now it is called
"the admitted constructor without a NAMED assignment trains only its own model but no longer the model of
another project",
(`TheAdmittedConstructorWithoutANamedDestination_StillTrainsItsOwnModel_ButNoLongerAnotherProjectsModel`),
and the former wordings are kept as the executor's notes inside the file of the checks itself. The details are
in the update of 24 November 2026 at the end of this section.

The fifth case was added by the repair: the ordinary branch in its present form holds an exact address, the memory of the
updater is tied exactly to the keys of the named recipient, and this address is checked: a capability of
another owner over the same recipient is refused with the named code of the register. Its sensitivity
was checked by a separate deliberate corruption within bounds: the check of the owner was narrowed to trainers with a profile of execution,
and the case reddened by a comparison of values (expected `DPO_TRAINER_WEIGHTS_CLAIMED_BY_ANOTHER_OWNER`,
observed "the substitution was accepted"), while the other fifteen stayed green. The final run of the target
class and five neighbouring classes: 268 green of 269; the only red one is
`CapabilityResultTranslatorAndDeeperModelTests.DeeperModel_CompletesOneDpoStep`, which was measured
red before this work too for its own reason (`DPO_PAIR_ADMISSION_MISSING`).

> **The second correction of the same day (the fourth outcome, on the architect's decision).** The paragraphs above saying
> that the branch without a recipient stays "without an address" and that a declared owner is refused on it
> indiscriminately describe the state BEFORE this correction and are kept as history. The decision was changed:
> a refusal without a recipient would be a ban on honest work, because the main training path of the
> documentation goes exactly through such a branch.
>
> **What was done.** The fingerprint of the actually changed set of weights is now computed in TWO
> ways, and the choice depends only on whether a project recipient is named
> (`11.DPO/DpoTrainer.cs`, `AcquireMutationPermit`). The fingerprint with a recipient was NOT rewritten: it
> stayed as it was, of three signed parts. Next to it a second branch of the computation was added,
> `MutatedWeightsIdentityOfGradientRequiringPolicyWeights`, which takes the set without a recipient,
> exactly those quantities of the trained model that require a gradient, that is, what the
> updater takes steps on in this branch (`ApplyOptimizer`). The form of the gradient is not read differently because of this and does not
> change by a single character: who learns stayed as it was, only the check of the address was added.
>
> **Of which signed parts the fingerprint without a recipient is assembled.** Two parts, and both are named in
> the string itself: `живые-параметры` (live parameters), the identifiers of the ACTUAL objects of the quantities that the
> updater will receive (`11.DPO/DpoLiveParameterHandles.cs`, the table "object → its identifier" with a weak
> key); `ключи` (keys), their names in the checkpoint. The identity of the frozen reference is intentionally not
> part of this branch: without a recipient it is not computed, and hashing the whole reference at every
> admission is a cost that does not belong to this check. The work of distinguishing is done exactly by the live part: two models loaded from
> one and the same description of a checkpoint have equal bytes and DIFFERENT objects of the quantities.
>
> **What ensures the stability of the order, I answer directly.** The order is set by sorting by the NAME of the
> quantity in the checkpoint, by an ordinal comparison (`StringComparer.Ordinal`), and not by the order of
> traversing the model and not by the identifiers of the objects themselves. One and the same model has the same names
> on every pass, therefore a repeated computation of the same set gives the same string. The identifiers
> of the objects go into the string as values but do not set the order: they are given out by a monotonic
> counter and differ between loadings of the model. This is the same discipline as for the fingerprint with a
> recipient, where the bindings are ordered by key at the capture.
>
> **The run and the sensitivity.** The target class of the owner: 19 checks of 19 are green by name
> (the numbers were read by the names of the checks in the results file and not by the field "total"; the discovery
> matched, 19 rows for 19 declared cases). The sensitivity was checked by two real
> deliberate corruptions within bounds, both reddened BY A COMPARISON OF VALUES and not by a crash. The first: the live part was removed from the fingerprint
> without a recipient, only the names of the keys were left: exactly two
> negative halves reddened (expected `DPO_TRAINER_DECLARED_OWNER_OVER_FOREIGN_WEIGHTS`,
> observed "the mutation is permitted"), that is, it is exactly the live
> part that can tell another project's model from one's own. The second: the computation without a recipient was declared always unknown: exactly two
> positive halves reddened (expected "the mutation is permitted", observed
> `DPO_TRAINER_DECLARED_OWNER_WITHOUT_PROJECT_RECIPIENT`), that is, the address on these branches
> is really reached and not merely implied. The target class and five neighbouring classes: 292
> green of 293; the only red one is `CapabilityResultTranslatorAndDeeperModelTests.DeeperModel_CompletesOneDpoStep`
> (`DPO_PAIR_ADMISSION_MISSING`), measured red before this work too for its own reason.
>
> **The honest boundary of this edit: the product classes of training the documentation stay red, and
> this is not a consequence of this work.** A run without a filter that drops the texts of the refusals: the family of the
> prepared continuation and the product classes of the documentation are 454 green of 661 with 207
> red; a separate run of the remaining classes of training the documentation is 133 of 138 with 5 red.
> The prevailing reason is `DPO_CONTINUATION_PROFILE_MISMATCH`, not a single red one names the codes of
> the owner check. Whether this edit is involved was checked by measurement and not by reasoning: both
> product edits were temporarily neutralized (the check of the owner was returned to the verbatim former
> condition "only with a named recipient", the recipient of the ordinary branch was bypassed), and the sets of
> results matched BY NAME AND BY OUTCOME: 52 rows against 52 for the representatives of the two red
> classes and 16 against 16 for the class of the training executor. The kind of this redness is not determined and stays
> for the owner's decision: the files of its checks lie outside the ones permitted to this transfer.
>
> **The named refusal is kept and became narrower.** The code `DPO_TRAINER_DECLARED_OWNER_WITHOUT_PROJECT_RECIPIENT`
> stayed in place but now means not "there is no recipient" but "the set of actually changed weights
> is empty or is not identified as a whole by the names of the checkpoint": there is nothing to change or nothing to compare
> with. The name became inaccurate because of this, and I say this directly instead of renaming it on my own:
> a name of the kind `DPO_TRAINER_DECLARED_OWNER_OVER_UNIDENTIFIABLE_WEIGHTS` would be more exact.
> The renaming is a separate decision of the owner of the code; the name is already used in the checks and in this
> section, therefore it is kept here and the inaccuracy is recorded.
>
> **What intentionally did not change.** The paths without a declared owner are kept entirely: the whole check
> stands under the condition of a non-empty declaration. The branch of the prepared continuation never
> received a recipient and was not touched: neither the form of the gradient, nor the time of creating the folder, nor the proof of the
> continuation; it now has an address without a recipient. The ordinary branch of the factory still
> passes a real recipient: its fingerprint stayed three-part and stronger.
>
> _Note of 24 November 2026._ The first two sentences of this paragraph are the state BEFORE 24 November
> 2026, and since this date they are false: no paths without a declared owner are left, and the condition of the
> check no longer requires a non-empty declaration: it requires only the presence of the capability itself.
> The former text is left as history. The rest of the paragraph is right now too: the branch of the prepared
> continuation never received a recipient, and the ordinary branch of the factory passes a real
> recipient. The current description is in the update of 24 November 2026 at the end of this section.

### Update of 13 November 2026 (the third edit of the day) — lawful explicit joint ownership of an overlay

**What was broken.** The second half of the check pinned a set of weights to exactly ONE declared
owner forever, for the whole instance of the issuer. As a default ban this is right: it is what
catches a substitution. But one overlay can really be common to two projects, and then an honest lesson of
the second co-owner was refused on a par with a substitution, with the same code
`DPO_TRAINER_WEIGHTS_CLAIMED_BY_ANOTHER_OWNER`. There was no contract of joint ownership in the product
at all.

**What it became.** A set of weights can have several admitted owners, but only with a MUTUAL
explicit declaration of both sides. The declaration comes from the server admission
(`LegalTrainingTeacherAdmission.SharedPolicyIdentityRefs`, an optional field with an empty
default) and not from the caller: both ways of issuing the trainer's capability, the separate one
(`IssueDpoTrainerMutationAdmissionCapability`) and the one in the composition of a set (`IssueAdmissionCapabilities`),
take it from the same place from which they take the project assignment, and pass it as the last optional argument
into `DpoMutationAdmissionCapability.Issue(...)`, and that one into the register of owners. The second half of the register
became a mapping "set of weights → the list of admitted owners", and every admitted one has
its OWN declaration stored, recorded at the moment of pinning.

**What passes and what is refused, in plain words.** What passes: a second project that was named by the
pinned owner and that itself named the pinned one: it reaches the same live object of the
weights and really trains. A second honest pass of an already admitted co-owner also passes, even
if the declaration is not repeated in its later lease: to get into the list of admitted ones, it had
already passed the mutual check at the time when it was put there. What is refused with the former named code:
another project without declarations; one that was named only by the pinned owner; one that named the
pinned owner itself and was not named in return; and one that has mutuality only with a PART of the
admitted owners: mutuality is required with each, otherwise two co-owners would let in a
third that one of them did not name. No new refusal codes were introduced; only the
human reason differs: "joint ownership was not declared by either side" and "the declaration is
one-sided".

**Why the open field of the admission record did not become a lever of bypass.** The admission record is open, and a
caller can technically set this field. The door does not open exactly because of mutuality: for a
newcomer to reach an already pinned set of weights, the declaration of the ALREADY PINNED owner must
name the newcomer, and that declaration is written into the register as a snapshot at the moment of pinning and does not
change retroactively: a repeated pass of the same owner with a wider declaration does not
widen the saved snapshot. The newcomer's own declaration is never enough, otherwise it would let itself in.
The type "read-only list" does not give immutability: an ordinary list lies under it, and it can be changed by a
reverse cast. The real guarantee is in the copies, and all three layers copy: the issuer
builds the snapshot anew at every access, the issued capability takes its own copy when it is issued, the register
builds its own set at pinning.

**What this does NOT close, and I do not pass this off as closed.** Today not a single product
producer of an admission fills the field of declared co-owners: the only place in the product
where the admission record is built leaves it empty. Therefore on the product path the list is empty and the
behaviour of sole ownership does not change by a single character. The honest wording is this: the contract
exists, is reachable through the real method of issuing a capability and is proven on both sides;
for now there is no producer of declarations in the product. Who is entitled to declare two projects co-owners is
policy data and a decision of the owner of the project and not an architectural choice, and it must not be invented
here.

**The issued right is wider than the declared one, and this is the main limit of this edit.** Both halves of mutuality
compare ONLY the names of the projects: the fingerprint of the set of weights is not part of the admission decision at all.
Therefore one mutual declaration "project A and project B are co-owners" opens to each of them
access to ALL sets of weights of the other that it has ever pinned in this register and not to one
common overlay. Step by step: A trains its own overlay, which was never declared common, and
its set of weights is pinned to A; B takes a fresh lease, that is, a new scope, where the first
half of the check is empty, and presents the object of A's model; both halves of mutuality are true by the names:
B is admitted. The threat model here is the same as in records 116 and 119: the caller passed the object of someone else's
model. In other words, what was built is a contract of joint ownership of PROJECTS and not of an OVERLAY, although the
title of record 120 speaks about an overlay. And this is not the executor's laziness: the policy can name
only a pair of projects; the field does not express "which overlay exactly" at all and cannot express it, because
a list of project names lies there and not references to overlays. For a declaration to point at a
concrete overlay, a stable identifier of the overlay and a mapping "the live identity of objects
in memory → a stable name" are needed, that is, exactly the trusted list "project → its model", the named
remainder of record 119 of the registry, and it is not built here.

**The other limits, named directly.** A withdrawal of joint ownership is not introduced by this edit:
an admitted one stays admitted while the instance of the issuer lives; a withdrawal by default through a
declaration that was not repeated would be a new ownership policy, that is, again a decision of the owner of the
project. The memory of the register only grows: neither of the two tables is cleaned, and the second half
now keeps for every set of weights a list of records with sets of names instead of one string;
there was growth before too, this edit increases it, and cleaning or a lifetime of a record stays separate
work. The declaration of co-owners is not part of the certified evidence of the admission today (`EvidenceRefs`),
therefore two admission records that differ only in who is permitted to change the weights give the same
list of evidence: the input into the decision about admission to another owner's weights turns out to be outside the certified evidence.
An edit of the list of evidence is a separate piece with its own acceptance, because it feeds the
lawful attestation. And the former limits stay the former ones: the pass "be the first to pin another project's overlay
in a fresh scope" is caught only by the same trusted list "project → its model", and the name of an assembly
does not become a checkable identity (record 117).

**Checks and the run.** Eight cases were added to `Tests/ExperimentFixes/DpoMutationOwnerIdentityTests.cs`:
a lawful second co-owner makes a real training step, and the numbers of the weights change; another
project without declarations is refused before the weights are changed; only the holder declared: a refusal; only the
newcomer declared: a refusal, that is, it does not let itself in; the ordinary issuing path brings the declaration from the
admission, and without a declaration the list of the capability is empty; an already admitted co-owner passes a second
honest pass from a lease without a declaration; mutuality is required with every admitted owner and not with the first
that matched; a repeated pass with a wider declaration does not widen the saved snapshot, therefore a
third project stays refused. The run was performed on the final source: the class of the owner is 27 of 27
green by name (it was 19).

The honest boundary of two of these cases is named in the cases themselves, and the reasons for the two lines are DIFFERENT. In
the cases "foreign access" and "mutuality with all" the line about the step and the moments of the updater is vacuous by
construction: the trainer of the first owner never steps there, while the refused side builds its
own separate trainer object or does not build one at all, therefore the comparison will be green with any breakage of the
product; the line is left as a guard for the future. The line about the random stream is not called vacuous and is
more modest: the harness is created with a zero dropout probability, therefore the positions of the stream here are constant
zeros, and the comparison proves immobility but not the reproducibility of a rich random trajectory.
The proof "before the weights are changed" in these two cases is carried by the comparison of the numbers of the weights.

The sensitivity was checked by five real deliberate corruptions of the product, one at a time, each with the original
code returned and a repeated green run: the mutual condition was replaced by a one-sided one: three
cases reddened; the check of declarations was removed altogether: seven reddened, including three former ones, because the
same half of the check also holds the protection from a substitution; the early check "already admitted" was removed:
exactly the case of the second honest pass reddened; the decision was based on the first admitted owner that matched
instead of on every one: exactly the case of mutuality with all reddened; the addition of a record was taken out
from under the guard so that a repeated pass overwrites the snapshot: exactly the case of the
invariability of the snapshot reddened. All failures are a divergence of values (`Assert.Equal` of the outcome strings, in one
case `Assert.False`), not a single failure by an exception. The third level of checking, a run of the neighbouring
sets, is performed by the parent at acceptance, at its own instruction.

### Update of 24 November 2026 — issuing a right without a declared owner is closed, the check runs on every admitted mutation

**Which statements of this section are outdated.** The paragraphs above written on 3 and 13 November 2026
promise that the former path without a declared owner is kept entirely and that the whole check of the owner
stands under the condition of a non-empty declaration. Since 24 November 2026 this is wrong, and it is exactly the part
that protected the former path that became false. The former paragraphs are left as a description of the state BEFORE this
date and are marked in place; the current description is here. Published by the accepted commit
`aedc9261789` on the branch `codex/dpo-implementation`; the product code and the checks came there
as a draft from the middle of the work (`3329de4f3fb`) and were accepted at this head.

**What was broken.** The right to change live weights could be obtained without naming an owner. With an
empty declaration the whole check of the owner exited at its very first line, and the holder of such a right changed
the weights of ANY model passed to it without a single objection. That is, the "former path without a declared
owner", which the former paragraphs protected on purpose, was the door of a blanket right.

**What it became.** The owner is now always named by the issuing side, and it is never empty. The field of the
declared owner of an issued capability became non-nullable by type
(`11.DPO/DpoMutationAdmissionCapability.cs`): when the issuer names the project assignment, it
is taken as it is; when it does not, the live identity of the issuer itself becomes the owner, from the same
table of identifiers by which the sets of weights are identified, and the string begins with the word
«выдающий:» (issuer) (the method that derives the owner from the issuer, `IssuerDerivedOwnerId`). The caller does not
choose the owner in either of the two cases and cannot replace it with a string.

Therefore the condition of entering the block of the owner check in the trainer narrowed from "there is a capability AND the
declaration is not empty" to "there is a capability" (`11.DPO/DpoTrainer.cs`, near line 2235): ALL
admitted mutations pass this block, without exceptions. An empty value of the owner no longer means
skipping the check: it means a refusal with the named reason "the capability of changing live weights came
without a declared owner" (the code `DPO_TRAINER_MUTATION_ADMISSION_WITHOUT_DECLARED_OWNER`), although
after the issuing was closed it should not appear any more.

**The consequence that made the former text false, I name directly.** The refusal "a declared
owner without a project recipient" (the code `DPO_TRAINER_DECLARED_OWNER_WITHOUT_PROJECT_RECIPIENT`,
used in `11.DPO/DpoTrainer.cs` near line 2255) fires when the set of actually
changed weights is empty or is not identified as a whole by the names of the checkpoint: there is nothing to change or
nothing to compare with. Before, this refusal fell only to calls with a non-empty declaration, while the others
DID NOT ENTER the block of the check AT ALL. Now, when there is always a declaration, the same refusal falls also to
the calls that used to pass by the block. The meaning of the code did not change; what changed is the circle of those who
reach it.

Exactly for this reason the setup of one trainer check had to be changed. In `Tests/DpoTrainerTests.cs` the
check of the single use of the training graph of the policy
(`DpoTrainer_StepUsesEachPolicyTrainingGraphExactlyOnce`) lost the freezing of all base quantities
of the trained model: with a full freeze there is nothing to change, the set of actually changed weights is empty, and a
capability with a declared owner is refused with the named code. Before, this check passed
exactly because its capability did not declare an owner and the check of the owner exited at once. Both assertions
of the check itself did not change by a single character, its named property, "every training graph of the policy
is used exactly once", is kept verbatim, and the former setup line is kept as an
executor's note next to it and not rewritten. This is not adjusting the expectation to a defect: a refusal with an empty
changed set is an already accepted contract of the product, and it has its own case, "a declared
owner over a model where not a single quantity requires a gradient is refused with the named code"
(`DeclaredOwnerOverAModelWhereNothingRequiresGradient_IsRefusedByTheNamedCode` in
`Tests/ExperimentFixes/DpoMutationOwnerIdentityTests.cs`).

**What intentionally did NOT change.** The requirement "not an indiscriminate ban" stays in force verbatim:
a missing project binding must not be replaced by a common ban of all former calls. The public
admitted constructor of the trainer without a recipient still passes and really trains ITS OWN
model: the address of the lesson on this branch is computed without a recipient, by the live identities of those quantities
of the trained model that require a gradient. What is refused now is SOMEONE ELSE'S model under the same
capability. Constructors with no server permission at all do not get here: they are stopped by the
former refusal about the absence of a permission. The argument of the declared owner in issuing a capability stayed
optional, therefore the former issuing calls compile without edits; the only thing that changed is that an
argument that was not passed no longer means a capability without an owner.

**An open product boundary: now it is reachable, and this record does not repair it.** The paragraph
"An open product boundary" and both corrections of 13 November 2026 above describe the branches of the trainer
factory without a recipient (`18.CapabilityTraining/LlmIngredientLogicalUnits.cs`, the branch of the
prepared continuation and the branch with an empty set of overlays) and say that while the capability
of such a branch does not declare an owner, it works as before. This state no longer exists: according to the live
code the capability on these branches always declares an owner, therefore both of them now ALWAYS go through
the check of the owner. This does not give an indiscriminate refusal (they have an address without a recipient too), but the named
refusal falls to them as soon as the set of actually changed weights turns out to be empty or unidentifiable.
Whether to give these branches a real project recipient is separate work; it is not closed by this
record, and I do not pass it off as closed.

**What this update does NOT claim.** It does not say that the name of an assembly became a checkable identity:
under a permitted name one can still create one's own issuing object and obtain a right over ONE'S OWN
model; what is closed is the right to SOMEONE ELSE'S live weights and not the right to exist. It does not say that the side
"set of weights" is pinned as a whole when the capability is issued: it is still entered by the first admitted move, because
the issuer does not know the live identity of the weight objects in advance. It does not name a single number of a
run: this is a repair of the documentation according to the already accepted code, there were no builds and runs here, and the
measurements and the sensitivity checks of the accepted work are described in its own commit and evidence.
The quality of training was not measured by this work.

## 27.TranslationDomain — comparing the real memory with an independent journal (3 November 2026, the sixth section of the repair)

**What was wrong.** The acceptance of the state of the memory of nearest neighbours was satisfied with the number of
records ("nine") and a digest of the expected journal. Neither says anything about the memory.
The number nine matches for many different states: spoil one translation, swap two
records inside a cell, rename a key, move a record from one cell to another, and the number
will stay nine. And a digest of the expected journal compared with itself is **always** equal to itself:
such a check cannot fail on any state. If the expected journal is built by the same
code as the checked state, their agreement is the agreement of the code with itself.

**What it became.** `27.TranslationDomain/TranslationKnnStateAudit.cs` appeared:

```csharp
public sealed record TranslationKnnExpectedWrite(
    string Signature, string Source, string Target);

public static OperationResult<bool> RequireMemoryMatchesJournal(
    TranslationKnnStoreCheckpoint actual,
    IReadOnlyList<TranslationKnnExpectedWrite> expectedJournal);
```

The expected journal comes as **data** from whoever did the training. The comparison calls neither the storage
of the memory, nor the text tokenizer, nor the key builder, otherwise it would check the code with its own code.
A separate type of the expected record was chosen on purpose: the journal cannot be accidentally assembled from the checked
checkpoint, because the checkpoint has its own record type and the substitution will not compile.
Everything named by the section of the plan is compared: the composition of the cells, the source and the translation of every record,
the multiplicities and the order inside a cell. The order is significant: a record added later carries a stronger
training signal (`27.TranslationDomain/TranslationUnitContracts.cs`, `AddPair`).

**Named refusals.** `KNN_AUDIT_MISSING_SIGNATURE` (a declared cell is absent),
`KNN_AUDIT_UNEXPECTED_SIGNATURE` (there is an undeclared one), `KNN_AUDIT_MULTIPLICITY_MISMATCH`
(a record moved between cells with the same total number), `KNN_AUDIT_SOURCE_MISMATCH`,
`KNN_AUDIT_TARGET_MISMATCH`, `KNN_AUDIT_ORDER_MISMATCH` (the same pair exists but in another place),
`KNN_AUDIT_EMPTY_JOURNAL` (an empty journal is not a proof of a match),
`KNN_AUDIT_ENTRY_COUNT_MISMATCH`; the last one is checked **last** and only as an
additional sign: it was exactly the equality of the number that the former defect rested on.

**Named unobserved boundaries that this comparison does NOT close.** First: the actual
state is observed through the product export and not by reading the live structures in the memory of the process,
therefore the comparison sees the picture of the export; it cannot notice a loss of records by the export itself.
Second: the comparison proves that training **recorded** what was expected and does not prove that reading
uses it; which reader answered is checked separately by its own trace. Third: the rule of
building the key by the tokenizer is not rechecked, the keys come as declared data. Fourth:
the checkpoint of the memory has no namespace for the translation direction: this is a known separate
item of the plan, and it is intentionally not widened here.

**Checks.** `Tests/ExperimentFixes/TranslationKnnStateAuditTests.cs`: one spoiled translation
with the same number of records, the digest of a journal against itself on a memory without a single common record,
a substituted cell key, a swap inside a cell, a record moved between cells, a substituted
source with the same translation, an empty journal and a live case. The former rule is reproduced by two
functions **of the input**; the dependence on the input is shown by a second input. In the live case the lesson
goes through the ordinary product path of training, the state is captured by the product export,
the invariant "the memory holds only the source and the translation of this lesson" is checked independently, and the journal
taken from a clean export is used **only** as a probe of the sensitivity to corruption and is called
so directly: it cannot be a proof of a match, because it was taken from the very checked
state. There was no run: direct commands to build and run tests are forbidden by the permission
policy, they are not called green.

## 35.ExperimentsV2 — the provenance of the ends of a training pair (3 November 2026, the fifth section of the repair)

**What was wrong.** Cutting training pairs in the replay buffer put the predicates of ALL
files into one list and took neighbouring elements (`35.ExperimentsV2/Experiments/E43ReplayBuffer.cs`,
former lines 78–87). At every boundary of files this gave a seam pair: the last predicate of one
file became the "previous" one for the first predicate of the next. There is no such pair in the material
at all: the gluing invented it, while training considered it a lawful transition. The pair had
neither a project, nor a file, nor a position, therefore a match of the number of pairs and a match of the values looked like
a proof of identical material, although the material could be from another file or from another
project.

**What it became.** `35.ExperimentsV2/Experiments/E43PairProvenance.cs` appeared:

```csharp
public sealed record E43TrustedStream(
    string ProjectId, string FilePath, IReadOnlyList<int> TokenIds, string ContentHash);

public sealed record E43TrustedPair(
    string ProjectId, string FilePath, int Position, int Current, int Next);

public static OperationResult<E43TrustedStream> BuildStream(
    string projectId, string filePath, IReadOnlyList<int> tokenIds);

public static OperationResult<IReadOnlyList<E43TrustedStream>> RequireTrustedStreams(
    IReadOnlyList<E43TrustedStream> streams);

public static OperationResult<IReadOnlyList<E43TrustedPair>> ExtractPairsWithinStreams(
    IReadOnlyList<E43TrustedStream> streams);

public static OperationResult<E43TrustedPair> RequirePairBelongsToStream(
    IReadOnlyList<E43TrustedStream> streams, E43TrustedPair pair);
```

A stream is declared together with its key (project and file) and a fingerprint recomputed from the actual
identifications of the predicates. Pairs are taken ONLY inside one stream, therefore a seam at the boundary of files does not
arise by construction. Every pair carries the key, the position and both values, and the check compares all
this with the actual stream, including that the second end is really the next element.

**Named refusals instead of exceptions.** `E43_DUPLICATE_STREAM_KEY` (two streams named one
key), `E43_MALFORMED_STREAM_HASH` (the fingerprint is not hexadecimal), `E43_SHORT_STREAM_HASH`
(a truncated fingerprint), `E43_STREAM_HASH_MISMATCH` (the declared fingerprint did not match the
recomputed one), `E43_EMPTY_STREAM_KEY` (an empty key), `E43_UNKNOWN_STREAM` (an unknown
project/file), `E43_WRONG_POSITION` (a position outside the stream or the second end is not the next one),
`E43_VALUE_MISMATCH` (the value of an end is not the one in the stream). For this the result envelope
of the experiments assembly (`35.ExperimentsV2/Core/ResultTypes.cs`) received a field of the refusal code and an overload of
the refusal with a code; they were added and not changed: the former overload and all callers work as
before.

**The rule of the fingerprint is one for two places, and this is named directly.** The owner of the rule of encoding
fields is declared in `18.CapabilityTraining/UnambiguousFieldEncoding.cs`, but it is internal, and the experiments assembly has no reference
to that assembly, therefore a second implementation of the same rule lives in the experiments.
The agreement of the two implementations is pinned by a check that computes one and the same input in both
ways and requires the fingerprints to be equal and the version of the rule to be equal.

**The entry point of the replay buffer.** `Run(files, tier, projectId)`: the project was added as an optional
last argument with the value `experiments-v2-local`, therefore the former callers work without
edits; the substituted value is visible in the report of the experiment next to the number of removed seams
(`seamsRemoved`).

**What this does NOT do.** The measuring part of the experiment did not change: the formula of retention, the shares
of mixing and the order of training are the same. New training is not assigned by this repair. The experimental
owners of the same section (`P11601/src/BoundaryChecker.cs`, `E43PairExtractionCopy.cs`,
`Program.cs`) lie under the nodes of the experiments and were not touched by this piece: the line of experiments works there.
Therefore the causal contrast "3 seams → 0" on the saved data of the experiment is not remeasured here:
the edit proves the absence of seams by construction and by checks and not by a new run.

**Checks.** `Tests/ExperimentFixes/E43PairProvenanceTests.cs`: a lawful pair inside a file and a
seam invented by the former rule, a refusal of a pair across the boundary of files, the same file label in another
project, a substitution of only the project with the former tokens, a replacement of the content with the same number of
tokens, a double key, a short and a spoiled fingerprint, a fingerprint not of this material, an empty
key, and also a separate case showing that the degenerate checkers "by number only" and "by
values only" do not pass the full set. The former rule is reproduced by a function of the input, and the
dependence on the input is shown by a second input. There was no run: direct commands to build and run
tests are forbidden by the permission policy, they are not called green.

## 44.DesignConversionDomain — the geometry of the scene reaches the visual critic (3 November 2026, a transfer from experiment one hundred and twenty-three)

**What exactly was broken.** The markup critic unit gave a verdict about a scene although its own input contract
had no geometry at all: `BuildVerdictFromInputEvidence` composed the answer from
`verdicts.Min(Score)` and `verdicts.All(Passed)` from the results of the quality check and the comparison
artifacts. The experiment measured the consequence directly: on a substituted input the critic answered one and the same on
all four scenes, exactly the threshold of degeneration, while on the actual relative rectangles
it distinguished them. What was missing is the bridge between the scene and the critic and not the mind of the critic.

**The new record of geometry.** `DesignConversionRelativeGeometry(ElementId, RelativeLeft,
RelativeTop, RelativeWidth, RelativeHeight)` in `44.DesignConversionDomain/DesignConversionUnitContracts.cs`.
Shares and not points: one and the same parse suits different sizes of the canvas, and the comparison does not
break because of the scale.

> Note 17.11.2026 (executor): this list of fields is **abridged, read-only**.
> The full contract of the record today contains **six** fields; the owner of the contract is
> `44.DesignConversionDomain/DesignConversionUnitContracts.cs`. The sixth field
> `DesignConversionSceneElementGeometry? Element = null` was added last and is optional,
> therefore the former calls with five arguments build as before. The current description is in the section
> "the geometry reaches the critic on the machine branch" below.

**The input contract of the critic.** `DesignConversionCriticUnitInput` received the **last optional**
argument `IReadOnlyList<DesignConversionRelativeGeometry>? SceneGeometry = null`. The members of the contract were not
widened in meaning: `ILogicalUnit` and `IDesignConversionCriticUnit` did not change a single
signature, and the only present construction of the input (`DesignConversionRoutingFlow`) uses
named arguments and an object initializer, therefore not a single caller has to be edited.

**The input contract of the flow.** `DesignConversionRuntimeFlowInput` received the same last
optional field, and the flow passes it to the critic **as it is**, without reworking and without guessing.
So the path exists as a whole: from the caller through the flow to the evidence of the critic. The wrapper of learned
weights (`DesignConversionMachine.LearnedWeightCriticUnit`) passes the request into the scaffold without
rebuilding the input, therefore the geometry passes through it without a loss.

**What the geometry consumer does.** It stands **next to** the aggregator and not instead of it, and
decides nothing: it turns the passed rows into evidence references
`scene-geometry:<element>=<left>,<top>,<width>,<height>` (the notation of the shares is the same on any
machine), adds the count `scene-geometry-usable-rows:<fit>/<passed>`, puts the mark
`DESIGN_CONVERSION_CRITIC_SCENE_GEOMETRY_SUPPLIED` and the warning
`SCENE_GEOMETRY_SEEN_BUT_CRITIC_IS_STILL_UNTRAINED_SCAFFOLD`. An unfit row is **named**
by its reason and place, `scene-geometry-unusable:<number>:<missing-row|empty-element-id|non-finite-number|non-positive-size>`,
and is not judged silently. An empty passed list is named separately
(`...SCENE_GEOMETRY_SUPPLIED_WITHOUT_ROWS`) and is not passed off as geometry that was seen.

**What this does NOT do.** The score, the decision "passed or not passed", the list of defects and the confidence of the
unit do not depend on the geometry on any path: they are still given only by the summary of the results of the
quality check. When there is no geometry, the consumer adds neither references nor warnings,
therefore the historical packages answer with the former composition row by row, and access to the geometry does not
become mandatory for them. The critic is not called trained in any form: it is an honest
untrained scaffold that now sees the geometry, and its own warning says
exactly this. The learned memory does not consume the geometry: the set of its features
(`BuildCriticRuntimeFeatures`) did not change by a single field; this is exactly the boundary of the candidate itself,
"before the transfer an experiment on independent families of geometry is needed", which does not exist yet. Separately and directly:
today not a single product caller passes the geometry, therefore the path is open but empty;
a producer of the rectangles of the scene is a separate piece, and it must not be replaced by the rectangles of defects,
these are different things.

> Note 17.11.2026 (executor): two statements of this paragraph have changed since then, and the
> original wording is kept as a record of 3 November. First: "not a single product
> caller passes the geometry, the path is open but empty" is no longer so: both entry points of the service of
> converting designs now fill the geometry from the parse of the actual candidate. Second:
> a producer of the rectangles of the scene is named, it is the reader of the candidate's parse. What did NOT change:
> the set of features of the learned memory (`BuildCriticRuntimeFeatures`) still contains not
> a single field of geometry, and the critic did not become a trained visual model.

**Checks.** `Tests/ExperimentFixes/VisualCriticSeesSceneGeometryTests.cs`: the geometry is visible in the
evidence of the verdict and of the unit where the former rule did not return it; unfit rows
are named by the reason; an empty list is named empty; the scaffold stayed a scaffold with the geometry seen; the
flow carries the geometry to the critic through the real production path: five cases that are red
on the former logic, because the geometry field did not exist there. Plus two guarding ones: without
geometry the composition of the evidence and both former lines of warnings are compared verbatim, and the
geometry moves neither the score, nor the decision, nor the list of defects. The former rule is reproduced
by a function of the input `PriorEvidenceRefsWithoutGeometry`: the dependence on the set of references is proven by a second
input, while for the geometry the former behaviour is directly called **constant**, because that is what it
was. There was no run: building and running checks are forbidden by the environment for the executor and by the rule for the
coordinator, they are not called green; the edit is proven by an analysis of the types at all affected
places.

## 44.DesignConversionDomain — the geometry reaches the critic on the machine branch (17 November 2026)

**What stayed broken after the transfer of 3 November.** The path existed but was empty, and further on it
broke off twice. The first break: neither of the two entry points of the service of converting designs filled the
geometry, neither the ordinary evaluation entry point nor the entry point of a preference policy pair. The second break: the factory of the
machine snapshot of the flow gives back the passed flow as it is ONLY when there are neither critic weights, nor
improver weights, nor a policy scorer; with any learned weights it creates **another** flow, and the
critic with the geometry passed from outside did not get into it at all.

**The owner of the geometry memory.** A new file,
`44.DesignConversionDomain/DesignConversionGeometryCriticMemory.cs`. It contains: the carrier of a row
`DesignConversionSceneElementGeometry(ElementId, Role, PixelLeft, PixelTop, PixelWidth,
PixelHeight, Layer, ViewportId)`: the role button or overlay, the rectangle in **pixels**
of the actual candidate, the depth layer and the identification of the viewport in which the row was measured; ONE
encoder method `BuildFeatureText` used by both the lesson and the request, therefore there is no second copy of the
formula in the product; `Learn` and `Ask` on top of it; and the reader
`DesignConversionCandidateSceneGeometryReader`, which takes the elements of the scene from the parse of the
candidate and chooses the actual viewport.

**Why the memory counts in pixels and not in shares of the canvas.** Shares lose the very shift by
which the lesson differs: a shift of 10 in a canvas 1000 wide turns into 0.01 and gives another
text of the feature. Therefore the shares stayed a notation for the evidence, while the memory counts in pixels.
The text of the feature is the shift of the overlay relative to the button, the ratios of the sides and the difference of the layers; the identification of the
viewport is not part of it, and moving the whole scene over the canvas does not change it.

**The extension of the geometry record.** `DesignConversionRelativeGeometry` received the **last
optional** sixth field `DesignConversionSceneElementGeometry? Element = null`. The former
calls with five arguments build without edits, and a historical package without geometry answers with the
former composition row by row.

**Where the scene comes from and what is not a source.** The rectangles are read from
`SubmittedDesignConversionRequest.DesignTreePayload`, the parse of the candidate itself, while the role and the layer
are named by the candidate itself. The viewport is taken from the resolution of the ACTUAL screenshot of the first result of the quality
check, and when there are no results, from the first requested resolution of the request. NOT sources of the geometry:
the rectangle of a defect `VisualDefect`, the expected label `Expected` and the reference design
`OriginalTreePayload`. The absence of a scene in the parse is not a refusal but an honest "nothing to pass";
only unparsable content is a refusal, and its code gets into the evidence as the mark
`candidate-scene-geometry-not-read:<code>`.

**The wiring to both branches of the snapshot.** The machine keeps the same single memory
(`UseGeometryCriticMemory`), reads it once under the state lock and gives it into both branches
`CreateRuntimeRoutingFlowSnapshot`: on the branch of the passed flow by the method
`DesignConversionRoutingFlow.WithGeometryCriticMemory`, which keeps the caller's units; on the
branch of the new flow by the fourth argument of the wrapper `LearnedWeightCriticUnit` (it creates the inner
critic itself) and by the third argument of building the flow when there is no wrapper and the critic is taken by
default. When the memory is not installed, the passed flow is given back exactly as before. The composition
`CreateBrowserBackedMachineLocalDefault` received a last optional argument and puts the memory on
the machine BEFORE the service is created: the service takes the orchestrator once in the constructor, and the orchestrator
builds the snapshot once, therefore the order is set by the structure of the factory and not by an agreement with the caller.

**What is visible in the answer of the service.** The answer of the memory: `geometry-critic-answer:block|pass|unknown`, the text of
the feature `geometry-critic-feature:<text>`, the number of learned lessons `geometry-critic-lessons:<N>`,
the matched lesson `geometry-critic-matched-lesson:<identification>`, the mark of an answer
`DESIGN_CONVERSION_GEOMETRY_CRITIC_MEMORY_ANSWERED` or an honest
`...ANSWER_UNKNOWN_NO_LEARNED_MATCH`. The pixel row is visible as a SEPARATE reference
`scene-geometry-element:<element>=<role>,<left>,<top>,<width>,<height>,layer<layer>@<viewport>`;
the former line `scene-geometry:<element>=<four shares>` stayed **byte for byte** the former one, because
accepted cases pin it verbatim. The honest boundary
`GEOMETRY_CRITIC_MEMORY_ANSWERED_BUT_IS_NOT_A_TRAINED_VISUAL_MODEL` goes both as a warning of the
unit and as an evidence reference: by the former contract the warnings of the unit are not carried into the result of the flow,
while this boundary must be visible where the answer of the service is read.

**What this does NOT do.** A memory by the nearest neighbour (KNN, K-Nearest Neighbours)
is not an architectural pattern of the project and is not called one: it is an internal detail of the
logical unit of the critic. Neither the geometry nor its answer moves the score, the decision "passed or not passed" or the list of defects
on any path. Restoring the memory from a checkpoint is NOT done and
is NOT claimed: the four lessons live in the memory of the process. Generalization to new families of designs is not
proven. The price of the connection is not measured. The agreement of the measurement units between the lessons and the readings
is ensured by the construction of the check; the identification of the viewport is not part of the text of the feature, therefore
this piece will not catch a mismatch of units between a lesson and a reading.

**Checks.** `Tests/ExperimentFixes/GeometryCriticMachineSnapshotTests.cs`, five cases: one
training of four lessons and two readings through the ordinary entry point of the service on the branch of the new flow with the wrapper
of the weights; the same on weights set by a checkpoint; the same on the composition "only the weights of the
improver", where there is no wrapper and the memory goes as the third argument; a guarding case of the equality of the score, the
decision and the defects with the memory and without it; an unlearned scene receives an honest "I do not know". Every case with
readings measures the actual quantities of the snapshot condition (the number of critic weights, the number of
improver weights and the presence of a policy scorer) and compares the resulting branch, therefore "the branch of the new
flow" here is a fact and not a conviction. Eight accepted cases of
`VisualCriticSeesSceneGeometryTests.cs` stayed green without a single edit of the file.

## 27.TranslationDomain — the bytes of the candidate record are defined once (3 November 2026, acceptance Q01)

**What was broken.** The confirmation of the record of a losing candidate compared the digest of a text without a
byte order mark with the digest of a file written by a text writer that emits this mark.
They could never match: the divergence is exactly the first three bytes. The file on disk was
right, but a truthful "saved" was not returned, and the real reason of the refusal (a change of the state
version or a cancellation) was replaced by the code "the candidate could not be saved".

**The new single definition of the bytes.** `TranslationAtomicJsonWriter.Utf8BytesOf(string?)`:
the encoding is declared explicitly and without a byte order mark. The digest of the text, the write to disk and the comparison
after rereading use EXACTLY this array. Both writers, the synchronous `WriteAtomically` and the
asynchronous `WriteAtomicallyAsync`, write bytes and not text, because the confirmation must not
depend on which of the two paths brought the file to disk.

**What this does NOT change.** The signatures of both writers are the former ones, therefore not a single caller was edited:
they are used by the record of the candidate and the export of the checkpoint of the translation machine. The absence of the mark does not harm text
readers: they removed it themselves anyway, while parsing JSON with a mark at the beginning is altogether
impossible. The expectations of the checks did not change in a single line: the defect was in the product, and the product
was corrected.

**Measured.** The target run in Release before the edit: 29 checks, 26 passed, 3 failed. After the edit and a
full rebuild: 36 checks, 36 passed, 0 failed; the acceptance of an outdated evaluation call
was added to the slice. The fingerprints of the assemblies before and after differ, that is, the run went on the new build.

## 11.DPO — preference training uses the shifted input and the whole useful length of the window (8 November 2026)

**What was broken.** To score an answer, the model reads the request together with the answer and predicts
every next token: from the token number i the token number i + 1 is predicted. The model was given
THE WHOLE row entirely, including the very last token, although there is nothing left to predict from it: nothing
stands after it. Because of this the whole row had to fit into the window of the model, and a lawful lesson longer
than the window by one token was rejected entirely for lack of capacity, before the first pass of the model: zero
weight updates instead of training. The experiment `experiments-v2/RP01-MICRO/SC01` (attempt 0001) measured this
directly: for a row 65 long with a window of 64 the updates became 0 → 200, the right tokens of the first training row
3 of 49 → 4 of 49. Full right answers 0 of 2 → 0 of 2, that is, this is a repair of the capacity of the
input and not the mastering of the task.

**The new version of execution.** `DpoExecutionProfile` received the field `InputVersion` and two
permitted values of it:

```csharp
const string FullSequenceInputVersion   = "full-sequence-input-v1"     // the former full input
const string ShiftedPrefixInputVersion  = "shifted-prefix-input-v2"    // the shifted prefix
string       InputVersion { get; }
static DpoExecutionProfile Capture(DpoBatch validatedBatch, IReadOnlyList<AdamWParameterBinding> bindings,
                                   string inputVersion = FullSequenceInputVersion)
static DpoExecutionProfile FromVerifiedManifest(string material, string framing, string objective,
                                   IEnumerable<DpoAllowedParameterIdentity> parameters,
                                   string inputVersion = FullSequenceInputVersion)
```

Declared in: `11.DPO/DpoTrainer.cs`. The version of the input is a part of the identity of the execution on a par with the versions of the
material, the framing and the target: `Matches` compares it verbatim, therefore a continuation taken on one
input does not suit another. A receipt of the former format did not record the version of the input, therefore the
restored profile describes the full input: this is a refusal in the safe direction.

**How this is assigned to the trainer.** `DpoTrainer.CreateForProjectLora` received the last parameter
`string inputVersion = DpoExecutionProfile.FullSequenceInputVersion`. The version of the input is assigned at
creation and does not change afterwards, therefore one trainer cannot give the model the full input on one step
and the prefix on another. An inconsistent pair is stopped in the constructor by the code
`DPO_CONTINUATION_PROFILE_MISMATCH`: the declared profile must carry the same version of the input, and without a
profile only the former full input is permitted.

**The new rule of capacity.** `DpoExactPairMaterial.CaptureAndValidate` received the last parameter
`bool shiftedInput = false` and passes it into the check of the material. With false it is the former contract: all T tokens
must fit into the window. With true the model receives the prefix without the last token, therefore
T − 1 tokens must fit into the window, that is, T = C + 1 is permitted, while T = C + 2 is still rejected with the same
code `DPO_EXACT_MATERIAL_CAPACITY_EXCEEDED`. The targets are not cut, and the capacity of the input is not replaced
by the number of scored tokens. The smaller of the two windows stays as before: `min(policyC, referenceC)`.

**The common count of the scored rows.** `11.DPO/DpoTrainer.cs`, `TargetRowCount(logits, ids, mask,
shiftedInput)`, is one helper both for the forward and for the backward pass. There are always
T − 1 scored rows; the rows that the model gave are T with the full input and exactly T − 1 with the shifted one. A shape that
matched neither the one nor the other stops the count with the new code
`DPO_TARGET_ROW_COUNT_INVALID`; tokens from which a prefix cannot be taken, with the code
`DPO_SHIFTED_INPUT_SHAPE_INVALID`. The scoring graph stores the FULL tokens and the full mask of the answer, therefore the
last target does not disappear with an input shorter by one token; the former normalization by the sum is kept,
the former material without exact versions keeps the full input.

**The identity of the memory of the reference answers.** The key `DpoReferenceScoreCache.Key` received the last field
`string inputVersion`. An answer taken on the full input is not passed off as an answer on the prefix, even when the
material, the vocabulary and the frozen reference are the same.

**What this does NOT change.** The path without the new profile stays byte for byte the former one: the number of scored rows
is now taken from the length of the tokens, but with the full input this is exactly the former "rows of the model minus one",
the order of the floating-point operations and the operations themselves did not change. The former forms of the call are kept as default
values, therefore not a single caller in `14.ContinuousLearning` was edited. The signatures of the private
helpers `ComputeTargetLogProbs` (four parameters) and of the primary constructor of the scoring graph (five
values) are kept verbatim, because already existing checks call them by position.

**Measured.** The build of the projects of preference training, continuous learning and the test project:
exit code 0, 0 errors. The target run of the new class of checks: 4 of 4 green. The proof of
sensitivity: with the new rule of capacity temporarily switched off, EXACTLY the deciding check failed
(an accepted lesson of length window plus one was expected, the refusal
`DPO_EXACT_MATERIAL_CAPACITY_EXCEEDED` was received), the other three stayed green; after the deliberate corruption was rolled back it is again
4 of 4. The heavy check on the real trained weights of the donor assigned by the card (200 updates,
824 forward and 404 backward passes) was NOT performed in this slice and is not called green.

## 44.DesignConversionDomain — the comparison set of models comes from the supplier, the fingerprint stays with the bridge (9 November 2026)

**The assembly.** `44.DesignConversionDomain.dll`, the file `44.DesignConversionDomain/DesignConversionDpoPolicyBaseProvider.cs`.

**The purpose in one sentence.** The narrow contract of continuation received an entry point by which the bridge of the policy
checkpoints asks the injected supplier for three independent comparison models by role instead
of building a language model inside itself.

**Why this was needed.** Before the transfer the bridge itself created a language model in a private method and thereby
broke rule 2 of the project (external dependencies come through interfaces and not through concrete
types). The invariant "the only source of models for the bridge is the injected supplier" stopped being
true, and a check of the byte code caught this. The idea of the separation had already been written in the bridge itself
as a comment of the former author: the fingerprint belongs to the bridge, while the models are given by the supplier.

### IDesignConversionDpoPolicyContinuationProvider

**The signature of the new member.**

```csharp
public interface IDesignConversionDpoPolicyContinuationProvider
    : IDesignConversionDpoPolicyBaseProvider
{
    // The refusal code is separate from the code about the preparation descriptor, so that a refusal on
    // the path of continuation is identifiable exactly as the absence of the comparison entry point.
    public const string VerificationModelSetUnavailableErrorCode =
        "DESIGN_CONVERSION_DPO_POLICY_BASE_VERIFICATION_MODEL_SET_UNAVAILABLE";

    Task<OperationResult<DesignConversionDpoPolicyBaseModelSet>>
        CreateContinuationVerificationModelSetAsync(
            ModelConfig config,
            DesignConversionDpoPolicyRandomContext randomContext,
            CancellationToken cancellationToken)
        => Task.FromResult(OperationResult<DesignConversionDpoPolicyBaseModelSet>.Fail(
            "The DesignConversion DPO continuation verification model set is unavailable.",
            VerificationModelSetUnavailableErrorCode));
}
```

**By default the path is closed with a refusal.** A supplier that did not override the comparison entry point does not pass the path of
continuation silently: it receives a refusal with the code
`DESIGN_CONVERSION_DPO_POLICY_BASE_VERIFICATION_MODEL_SET_UNAVAILABLE`. The bridge answers with the same code
when the injected supplier is not a continuation contract (the cast failed): a run with a
continuation on a supplier without a continuation is inadmissible by construction.

**The list of implementations is full, all six.** A partial synchronization is worse than an absent one, therefore
both the production and the test ones are listed:

| Implementation | File | How it implements |
|---|---|---|
| `DesignConversionCheckpointBackedDpoPolicyBaseProvider` | `44.DesignConversionDomain/DesignConversionCheckpointBackedDpoPolicyBaseProvider.cs` | builds them itself: a copy of the setting plus the seeding of the canonical topology by role |
| `DesignConversionRetainedDpoPolicyBaseProviderGateway` | `25.ModelServer/DesignConversion/DesignConversionRetainedDpoPolicyBaseComposition.cs` | passes to the bound trusted supplier; without a binding it refuses |
| `DesignConversionDpoPolicyBaseTestProvider` | `Tests/DesignConversionDpoPolicyBaseTestProvider.cs` | builds them itself, a separate counter of comparison requests |
| `CountingContinuationProvider` | `Tests/DesignConversionDpoPolicyContinuationTests.cs` | builds them itself, a separate counter |
| `RecordingContinuationProvider` | `Tests/DesignConversionDpoPromotedParentContinuationTests.cs` | passes to the inner one, a separate counter |
| `RecordingEvaluatedContinuationProvider` | `Tests/DesignConversionDpoStorageTests.cs` | passes to the inner one, a separate counter |

**The list of consumers.** One: `DesignConversionDpoPolicyCheckpointBridge`, the method of building the
proof of the invariability of the continuation
(`CreateBridgeOwnedContinuationMutationProofAsync` in
`44.DesignConversionDomain/DesignConversionDpoPolicyCheckpointBridge.cs`). It casts
`preparation.Provider` to the narrow contract, takes the set, loads the admitted
checkpoint into the three models and computes the fingerprint **on its own side**. The creation of a language model does not occur in the bridge file
even once after the transfer.

**What the comparison set does NOT do.** It is expendable: a checkpoint is loaded into its models, and
it does not touch the trained models. Therefore it comes by a separate entry point and not by a repeated
request for the set of trained models: the existing counter of requests to the supplier is not
increased by this entry point, comparison requests have their own counter.

**An observation for future checks.** The role of a model (policy, reference, fresh load) affects the
seeding of the canonical topology of small corrections but **does not survive the loading of a checkpoint**: after
the loading the state of the three roles is determined by the checkpoint itself. Therefore a comparison of the roles makes sense
only before the loading and only under deterministic seeding.

## The contract of the range of shares at the barrier of request routing — 13 November 2026

The work item "The router snapshot does not give itself a permission" (record R19 in the single registry of
transfers `docs/plans/replanning-possible-diffs/fixes-based-on-experiments/01-registry.md`,
the anchor `work-124-s03`).

**What this place is.** The trainable model of request routing
(`42.ProjectWikiDomain/ProjectWikiRequestRoutingTrainableModel.cs`) before opening a route
checks the evidence of the barrier of the held-out check that arrived together with the snapshot of the model. Three of its
numbers, the accuracy of the route, the share of wrong marks and the average confidence, are **shares**: each of
them in meaning is "how many of all", that is, it lies between "none" and "all".

**What changed in the behaviour.** Before, the barrier required only two things of these three numbers: to be a
real measured number and to be not below the trusted threshold of this file (0.95 for the accuracy of the
route, 1.0 for the share of wrong marks, 0.85 for the average confidence). A finite number above
one passed both requirements: it is real and it is not below the threshold. Now between the check of
being measured and the comparison of the thresholds stands a separate step of the range: each of the three shares must lie
in the segment from zero to one **inclusive**, otherwise the route is not opened, and the refusal names the
exact field.

**An unfit example.** A snapshot brings trusted thresholds, the flag that the barrier is passed, a share of
wrong marks of 1.0, an average confidence of 0.90 and a route accuracy of **1.01**. Before, such a snapshot
opened the route. Now the decision is "a second pass is needed", the target handler must not be launched, and the
markers hold `request_routing_gate_route_accuracy_out_of_range` plus the common marker `request_routing_missing_or_failed_eval_gate` kept for the former
readers. The same goes for a substitution of the
second share (`request_routing_gate_wrong_annotation_rate_out_of_range`) and of the third one
(`request_routing_gate_average_confidence_out_of_range`), and the same for a value below zero,
for example −0.01: this is an unfit number and not a low result, therefore the reason is called the range
and not "below the current threshold".

**An honest example.** The accuracy of the route is 0.99, the share of wrong marks is exactly 1.0, the average confidence is
exactly 1.0, the thresholds are trusted, the flag of being passed is set: the barrier does not refuse. The bounds are
included on purpose: "all marks are right" and "full confidence" are measurable and occur in honest
runs, therefore a strict upper bound would be a false refusal.

**The order of the steps is a part of the contract and not a detail.** An unmeasured number (not-a-number, plus or minus
infinity) is still refused with the former reason "not measured"
(`request_routing_gate_route_accuracy_not_measured` and its sisters) and not with the new reason of the range:
the step of the range stands **after** the check of being measured. And it stands **before** the comparison of the saved thresholds
with the current policy and before the comparisons with them.

**The named limits of this edit.**

1. The common home of the rules is `42.ProjectWikiDomain/ProjectWikiMeasuredNumberRule.cs`. A
   second rule-predicate "a measured share" appeared there (`IsMeasuredFraction`). The rule of being measured
   (`IsMeasured`) did **not change**: the choice doors for route scores call it too, while a score is
   not a share and lawfully can be greater than one.
2. The owner's decision extends **only** to the three shares of this barrier. A common ban of a
   meaningless range for the other numbers of the domain stays an open finding and waits for a separate
   decision of the owner; the former wording of this finding is kept in the same file as historical.
3. A second home of the same condition today lives inside the orchestration plan machine
   (`42.ProjectWikiDomain/OrchestrationPlanMachine.cs`, the validator of the evidence of the barrier
   `AcceptEvaluationGateEvidence`): there the range of the accuracy is checked by its own
   comparison. Joining the two homes is **not** done by this edit, it is separate work. The orchestration
   plan machine did not change.
4. There is one producer of real measured numbers in the product, the handler of training the routing
   (`42.ProjectWikiDomain/ProjectWikiRequestRoutingTrainingRunner.cs`): the accuracy and the share of wrong
   marks are computed as an average of "zero or one" flags, the average confidence as an average of the
   confidence that is itself limited to a segment up to 0.99. An honest product path cannot give a share outside
   the segment. Two lawful exceptions: the empty barrier `MissingEvaluationGate()`
   puts zeros, and `ToGateEvidence()` repeats the fields of the snapshot that was read, and this is exactly the
   untrusted input against which the new step stands.
5. Inside the segment the edit does **not** tell a real measurement from an invented one. A share that nobody
   measured but that lies in the segment, for example a route accuracy of 0.97 entered into the snapshot by
   hand, still opens the route: the step of the range asks only "is this a fit number
   for a share" and not "where did it come from". Therefore the name of the work item "The router snapshot does not
   give itself a permission" sounds wider than what was done: only **leaving the segment** is closed and not the
   self-issue of a permission in general. The provenance of the number (who computed it and on which rows) is
   not checked by this edit and stays separate work.

**Where it is checked.** `Tests/ExperimentFixes/RoutingGateTrustedThresholdTests.cs`, the second group of
checks: three negative cases with one substituted share each, the lower bound −0.01 and a
positive control of the bound "exactly 1.0". The acceptance goes by the ordinary path, through the ordinary unit of
routing with an input snapshot. Five checks of the second round by name: exactly zero is refused by the
threshold and not by the range (`SnapshotWithRouteAccuracyExactlyZero_IsRefusedByTheThresholdNotByTheRange`);
an accuracy of 1.01 with an untrusted saved threshold is refused by the range first
(`SnapshotWithRouteAccuracyAboveOneAndUntrustedThreshold_IsRefusedByTheRangeFirst`); an accuracy of 1.01
with a barrier of the snapshot that is not passed is refused by the range first too
(`SnapshotWithRouteAccuracyAboveOneAndItsOwnFailedGate_IsRefusedByTheRangeFirst`); a direct check
of the rule on unmeasured numbers (`MeasuredFractionRule_RefusesNumbersThatAreNotMeasured`); a direct
check of the rule on the segment and both included bounds
(`MeasuredFractionRule_RefusesOutsideTheRangeAndAcceptsBothEdges`). The sensitivity was checked by four
deliberate corruptions of the product, one at a time with the code returned and a green run after every return; three of the
four were reddened by the named checks, while the fourth (removing the built-in guard of being measured
inside the rule of the share) reddened nothing. This is a finding: "not a number" and both infinities are refused by the
segment itself, therefore removing the guard does not change the behaviour and cannot serve as a meter.

## 50.ProductHost — the ordinary server entry point for serving an already accepted trained state (17 November 2026)

**What this is.** A SECOND, separate entry point was added to the server. It loads an already accepted trained
state from disk and gives an ordinary request to the existing typed entry point of the assistant. The contract
of the former entry point of a generated capability (`/api/v1/capabilities/execute`) was neither renamed nor
widened; its checks stayed as they were.

**Routes.** `POST /api/v1/learned-domains/execute`: a body of exactly two string fields,
`userPrompt` and `taskInput`, not a single extra field. `GET /api/v1/learned-domains/readiness`:
the numbers of the composition and the honest flags of the limits. The caller does NOT pass the scenario, the topic, the binding of the handler, the checkpoint
and a ready admission decision: the topic is chosen only by the loaded memory, and the
handler is assigned only by the catalogue on the server side. An attempt to pass a server trace key
receives a named refusal of the product.

**How it is configured.** The profile is set by FOUR trusted paths, each by a launch argument
or an environment variable: the memory of choosing a topic (`--learned-domain-selector-checkpoint`), the recipient of the orchestration
topic (`--learned-domain-orchestration-recipient-checkpoint`), the translation recipient
(`--learned-domain-translation-recipient-checkpoint`) and the root of the Wiki domain
(`--learned-domain-wiki-root`). The rule of completeness: all four are configured: there is a profile; none is
configured: the behaviour of the server is the former one; a part is configured: a refusal of the configuration. The profile of the learned entry point
is resolved FIRST, before the profile of a generated capability.

**Of what the composition is assembled.** The memory of choosing a topic and the two states of the recipients are loaded
by the real product loading calls (`OrchestrationPlanMachine.LoadCheckpointAsync`,
`TranslationMachine.LoadCheckpointAsync`); the Wiki recipient is reassembled from its five real
parts (`ProjectEvidenceIndex.LoadFromWikiDomain`, `WikiContextRetriever`,
`ProjectWikiQueryPlanningFlow`, `ProjectLocalWikiModelUnit`, `ProjectAnswerVerifier`, then
`ProjectLocalWikiOrchestrator`). The adapters of the recipients are the product ones
(`LearnedDomainMachineRecipient<TDomain>`, `LearnedDomainOrchestratorRecipient`); the server does not write
its own. The catalogue is taken with three rows
(`LearnedDomainTargetCatalog.CreateOrchestrationTranslationAndWikiConnection`), and the composition is assembled
by ONE call of the existing factory `LogicalOrchestratorAssistant.CreateWithLearnedDomainDispatch`.
The identifier of the project for the Wiki recipient is taken from the name of the folder that contains the configured
root of Wiki; the conductor uses it once as the default value of a report field and overrides it
by the data of the request.

**THE HONEST LIMITS of this entry point.** There are six of them, and none is a trifle:

1. **This is the delivery of a SAVED capability and not the readiness of the product.** The flags `productReady`,
   `performsTraining`, `dpoReady` and `teacherReady` are all `false`, both in the body of the answer and in the headers of the
   server. This entry point neither measures nor claims the quality of the model.
2. **There is no training on any branch.** The entry point only loads a state; not a single checkpoint is
   created or overwritten. An error of the native loading does NOT switch the server to another
   profile: with a configured learned profile and an unfit state the server honestly does not come up, with a
   named reason (`LEARNED_DOMAIN_SERVING_SELECTOR_RESTORE_FAILED` and the neighbouring codes), while an
   incomplete profile and an absent file give a refusal of the configuration.
3. **Agent sessions are not saved on this entry point.** The product factory of the composition requires the contract
   of a session storage, but this entry point does not keep sessions and does not offer to keep them: saving and reading
   honestly refuse with the named code `LEARNED_DOMAIN_SERVING_SESSION_PERSISTENCE_UNAVAILABLE`, and the
   list of sessions is empty. This is declared both by the number `sessionPersistenceAvailable: false` in the readiness
   and by the limit line of the entry point. There is never a success without an actual write here.
4. **The behaviour with a generated profile that is fit at the same time has not been checked.** The negative cases
   were taken with the profile of a generated capability NOT configured; the harness of the generated profile is
   declared private inside another check, and duplicating it for the sake of this case would go against a
   minimal transfer.
5. **Only the orchestration topic was checked through the server.** The translation and Wiki recipients are admitted into the
   composition and counted by the number three in the readiness, but they did not answer through a request in any
   case. Their own answers are proven by the former check of the common composition and not by this entrance.
6. **Load, simultaneous requests and cancellation of a request were not checked.** A cancellation code is declared both
   in the composition and in the entry point, but it is not closed by an observation; there are no performance measurements here.

**Where it is checked.** `Tests/ProductHostLearnedDomainServingTests.cs`, three cases on a real
running loopback server. The deciding case
(`RestoredLearnedDomains_AnswerThroughRealHostEntry_WithRecipientVerdictInTheSameResponse`)
starts the server with ONLY the four paths of the learned profile, sends ONE familiar request and
compares BY VALUE: the chosen lesson `E2E-T3`, the binding `fbe-orchestration-ret-v1`, the topic
`orchestration`, the route reference `TOPIC-ORCHESTRATION`, the content of the task delivered verbatim,
the recipient's own verdict `ORCHESTRATION_PLAN_GENERATED`, the verdict of the container
`LEARNED_DOMAIN_RECIPIENT_ANSWERED` and the verbatim body of the learned lesson in the answer. All these values
stand in ONE answer: there is no second request for the sake of the verdict. In the same case the path of the former entry point answers 404:
its contract was not replaced. The negative case
(`BrokenLearnedState_StopsStartupWithNamedReason_InsteadOfSilentlySwitchingProfile`) closes three
unfit configurations. The third case
(`LearnedProfileOnly_StartsDespiteInvalidReplayVerificationSetting_AndKeepsDecisiveValues`)
checks the choice of the profile at the launch entry point: with a configured learned profile and a PRESENT but
unfit setting of the replay check the application is created and a familiar request answers with the former
deciding values, while with no profiles at all the former refusal of the configuration stays.
The sensitivity was checked by one edit within the bounds of the types of the composition: to ignore the
decision of the memory and always call the first registered recipient. The substitution gave the status 200 and a
plausible text of the answer, but six deciding readings became empty: the red came by
value (`ORCHESTRATION_PLAN_GENERATED` was expected, empty was received), and after the edit was rolled back the run is
green on the final source. A caveat about the strength of this corruption: the first registered recipient
happens to be the recipient of the orchestration topic, therefore the corruption proved the detection of a LOSS of
the product routing trace but not the detection of an answer of ANOTHER recipient.
The regression of the former entry point is `Tests/ProductHostCapabilityServingTests.cs` as a whole, without edits in it.

