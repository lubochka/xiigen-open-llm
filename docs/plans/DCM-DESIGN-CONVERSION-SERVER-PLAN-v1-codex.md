# DCM. Plan: server-side conversion of a design → HTML+CSS with a trainable ILearningMachine
## (v1, PLAN-ONLY: the implementation has not been started)

**Version:** 1.0
**Status:** PLAN-ONLY. The implementation is forbidden until Luba's explicit approval in the current dialogue.
**The current branch of the plan-only file:** `codex/chat-gpt-5.5`
**Branch authority / the working branch of the execution:** in all participating repositories (`llm_mvp_core`, `xiigen-platform-dot-net-angular`, `xiigen-flows-dot-net-angular`, `FigmaToCode-design-gen`, `CanvaToCode` and any new repository added to the scope) the authority/base branch is chosen as the most recently updated branch of that repository at the moment of the pre-execution discovery. The executor must record `authority_branch`, `authority_commit`, `updated_at/source_of_update_evidence` for every repository and only after Luba's explicit approval create the working branch `DesignToCode` from this authority branch. Before the approval this rule is plan-only; a real checkout/branch creation is forbidden.
**Related guides (do not duplicate, only refer to them):**
- `docs/skills/dcm-dpo-construction-GUIDE.md`: building of DPO pairs
- `docs/skills/dcm-training-GUIDE.md`: training of the model
- `docs/skills/dcm-measurement-GUIDE.md`: measurement of the quality

---

## Human summary (originally in RU)

We are building a server-side pipeline that turns a design from Figma or Canva into working HTML+CSS. The point is not only the deterministic conversion, which existed before, but that the server learns to do it **better** with every new design. A thin client (the Figma plugin or the Canva application) sends the result of the conversion to the xiigen host. The host passes it to the core, the server EXE from llm_mvp_core, which in the runtime domain deterministically renders HTML/CSS, builds a visual diff and `ComparisonEvidence`, writes the results into the SQL database, while the trainable Critic/Improver propose an improved variant of HTML+CSS. The teacher and the external visual AI remain a eval/data-labeling/local-training/QA evidence provider and not a hidden runtime owner of the gates.

Two completely different users work with the system. **The tenant** is the end user of the xiigen platform. They generate conversions through the clients, have their own keys to the external AI and know nothing about the weights of the model. **The architect of the model** is a specialist who has access to the local training project. They open the DPO pairs (with the usefulness score R-09), decide whether to accept them, start the continued training and upload the new weights back to the server through 25.ModelServer.

The data flow looks like this: client (FigmaToCode / CanvaToCode) → the public boundary of xiigen-platform `POST /conversion/submit` → delegation to xiigen-flows FLOW-47 → the EXE core llm_mvp_core (render actual HTML/CSS screenshots → diff with the expected exports → `ComparisonEvidence`) → the trainable Critic/Improver → SQL database → the local training project (Teacher/eval labeling → DPO-build → showing to the architect with the usefulness → train → measure → promotion gate → upload the weights to ModelServer). The result of an active request is read only through the public xiigen-platform job API `GET /conversion/jobs/{jobId}`, which gets the state from the FLOW-47 job/status store; the callback model is not active. The weights of the path return into the EXE at the next start through IModelRepository.DownloadAsync.

This is a **real** trainable model and not a deterministic converter: the model has a saved checkpoint, export/import through a manifest, a fresh-load from ModelServer, a continue-training from an existing checkpoint and an ablation test proving that the quality falls without the trained weights. The teacher is only an instrument for labeling data, it is **not** a runtime authority; the final decision about the improvement of HTML+CSS is taken by ImproverUnit through the trained weights.

---

## Register of requirements (Authority Requirements Ledger)

| ID | Requirement | Layer / subtask | How it is checked |
|----|-----------|-----------------|----------------|
| R-01 | Reception of the conversion result (html+css+tree+screenshots) at the public product host | xiigen-platform public API `POST /conversion/submit` / `GET /conversion/jobs/{jobId}`, delegated to FLOW-47 in xiigen-flows | Integration test: POST with a correct body → xiigen-platform auth/tenant/tier/idempotency → FLOW-47 job → 202 Accepted + `{ jobId, statusUrl }` |
| R-02 | FLOW-47 passes the data to the core through the internal API boundary of ILearningMachine | The infrastructure layer of xiigen-flows → internal HTTP/ASP.NET API DesignConversionEXE in llm_mvp_core | Call test: FLOW-47 calls the internal API, the EXE accepts the request and returns a QualityVerdict |
| R-03 | QA render by `viewportMetadata[]` from the caller/job config, with a safe HTML+CSS composition and a render sandbox | Runtime evidence service inside the EXE (Playwright .NET) | Artifact test: screenshot/DOM/layout/computed-style/asset artifacts are created for every configured viewport; the hardcoded 360/768/1280/1920 is not the only source |
| R-04 | Visual comparison and eval labeling (accuracy%/defects) | Runtime diff → `ComparisonEvidence`; LocalTeacher/QA → `IVisualAiJudgeProvider`/Claude/OpenAI/Gemini only for evidence/labeling | Test: `ComparisonEvidence` contains a numeric accuracy/defects; `LabelingEvidence/JudgeResponse` contains `score`/`accuracy`, a typed `defects[]`, confidence/label/rawProviderResponseRef/providerMetadata/costTrace; the external judge is not a runtime gate |
| R-05 | An improvement loop until the quality threshold is reached | ImproverUnit + CriticUnit in ILogicalFlow | E2E test: a design with deliberately bad HTML improves to accuracy ≥ 0.8 |
| R-06 | SQL database of results (`ComparisonEvidence`, candidate/result, chosen/rejected, lineage) | Infrastructure: SQL store with stored procedures | Test: after the processing a record appears in the database with all lineage fields and labels |
| R-07 | DPO pairs [unit+source+result] with negative candidates | Local training project, DPO-builder | Gate: every pair has chosen, rejected, reason, source-ref |
| R-08 | The guides/skills for building DPO pairs are written and up to date | `dcm-dpo-construction-GUIDE.md` | The file exists, is documented, the links are correct |
| R-09 | Showing the DPO with a usefulness score to the architect before training | Local UI of the training project (Desktop/Local) | Manual check: the architect sees the pairs with the usefulness-score |
| R-10 | The architect continues the training and uploads the weights through ModelServer | TrainBatchAsync + PromotionGate + IModelRepository.UploadAsync | Runner report: architect approval + held-out + fresh-load + continue-training + privacy/schema/quarantine + promotion/rollback gates passed before UploadAsync and locator update |
| R-11 | Implementation through sub-agents (Sonnet); the core is llm_mvp_core | All work orders | Every PR contains only permitted files; the core is in llm_mvp_core |
| R-12 | The guides on DPO/training/measurement are written as docs/skills/dcm-*.md | `dcm-training-GUIDE.md`, `dcm-measurement-GUIDE.md` | The files exist and are not empty |
| R-13 | Decomposition into subtasks ST-1..ST-11 with full blocks | Sections ST-1..ST-11 of this document; the coverage is confirmed by the matrices and the duplicate-heading gate | Every ST has UML + algorithm + code references + gate; the duplicate ST heading scan confirms one canonical set of headings |
| R-14 | Every subtask is one full block (RU language → UML → algo → code) | Part A §0..§5 for every ST | Reviewed gate: Part A is complete before the executor is started |
| R-15 | No hidden determinism in the position of the runtime authority | CriticUnit / ImproverUnit only through trained weights | Code review: no BM25/regex/dictionary as the final decider |
| R-16 | The common model is stored in llm_mvp_core (R5) | DesignConversionDomain, DesignConversionGlobal | The checkpoint path is inside the repo; UploadAsync = ModelServer in llm_mvp_core |
| R-17 | Thin clients and host (R6): logic only in the core | FigmaToCode, CanvaToCode, xiigen-platform, xiigen-flows | Code review: the client contains no ML logic; xiigen-platform owns the public API contract and delegates; FLOW-47 orchestrates intake/job-status; ML logic only in llm_mvp_core |
| R-18 | The external AI judge is permitted by Luba (R7) only as a eval/data-labeling/QA evidence provider | LocalTeacher/QA, `VisualAiJudgeProviderRegistry`, the call of Claude/OpenAI/Gemini/available providers | Luba's explicit permission is recorded in this plan; the provider selection/fallback/rate-limit/malformed-output/cost trace can be checked; the runtime deterministic gates are not replaced by it and runtime `externalAiCalls = 0` |
| R-19 | Real trainability: checkpoint/export/import/locator/fresh-load/continue-training/ablation (R4) | DesignConversionGlobal + DesignConversionPersonal lifecycle | Runner report: each of the 7 items has a test/artifact |
| R-20 | Check 19 production controls: internal API security, artifact access, license/data-use, provider secret/redaction, cost ledger, observability | ST-2/ST-3/ST-5/ST-6/ST-7/ST-8/ST-10 cross-cutting controls | Gate B: `ProductionControlsGateTests` + named contract tests prove auth/tenant/idempotency/rate-limit, artifact authorization, license quarantine, provider redaction, cost overrun denial, and telemetry redaction before implementation can be accepted |

---

## Part A §0: class diagram

```mermaid
classDiagram
    class FigmaToCodePlugin {
        +html: string
        +css: string
        +designImagePng: bytes
        +previousResult: string
        +apiEndpoint: string (configurable)
        +sendResult()
    }
    note for FigmaToCodePlugin "Thin Figma plugin: a deterministic converter of a design → HTML+CSS. Sends the result to the host. STATUS: exists, the sending must be added."

    class CanvaToCodeApp {
        +html: string
        +css: string
        +designImagePng: bytes
        +sendResult()
    }
    note for CanvaToCodeApp "Thin Canva application: an analogue of FigmaToCode. STATUS: exists, the sending of the result must be added."

    class XiigenPlatformPublicApi {
        +POST_conversion_submit()
        +GET_conversion_jobs_jobId()
        +ValidateAuthTenantTier()
        +DelegateToFlow47()
    }
    note for XiigenPlatformPublicApi "The public product/API boundary in C:\\Projects\\xiigen-platform-dot-net-angular. Owns the external contract POST /conversion/submit and GET /conversion/jobs/{jobId}: DTO, headers, auth, tenant/tier, status codes, idempotency and the error envelope. Does not call the internal model API directly. STATUS: a new/integration surface."

    class XiigenHostFlow47 {
        +ReceivePlatformSubmission()
        +ReadJobStatusForPlatform()
        +RequireRole(platform_admin)
        +X_Tenant_Id: string
        +X_Idempotency_Key: string
        +callCoreEXE()
    }
    note for XiigenHostFlow47 "FLOW-47 design-conversion intake/orchestration in C:\\Projects\\xiigen-flows-dot-net-angular\\47.DesignConversionIntake (.NET 10). Invoked by xiigen-platform, owns job/status storage and status mapping, and calls core only through DesignConversionCoreApiClient → internal HTTP POST /internal/design-conversion/evaluate. The old /conversion/request, /conversion/result and /api/v1/design-conversion are legacy/non-canonical. STATUS: new, not created."

    class DesignConversionEXE {
        +start()
        +exposeConversionAPI()
        +exposeTrainingAPI()
    }
    note for DesignConversionEXE "The EXE is an out-of-process host around 25.ModelServer and 15.OrchestratorModel. .NET 9. Accepts requests from FLOW-47, builds the runtime ComparisonEvidence through the deterministic render/diff, calls ILearningMachinePair/Critic/Improver. STATUS: new, not created."

    class RuntimeRenderEvidenceService {
        +RenderAsync(html, css, viewportMetadata, sandboxPolicy) RenderResult
        +writeRenderArtifacts()
    }
    note for RuntimeRenderEvidenceService "Runtime deterministic render service INSIDE the EXE. Playwright .NET builds a safe HTML document from html+css, applies css through a controlled style block, renders the configured viewportMetadata[] and writes screenshot/dom/layout/computed-style/asset-report artifacts. Does not build a diff and does not call an external AI. STATUS: new, not created."

    class RuntimeVisualDiffService {
        +BuildEvidenceAsync(render, expected) ComparisonEvidence
        +computeVisualDiff()
        +writeToSqlDB()
    }
    note for RuntimeVisualDiffService "Runtime deterministic visual diff service INSIDE the EXE. Compares the actual screenshots with expectedDesignExports and builds ComparisonEvidence(actualScreenshots, expectedExports, diffImages, dom/layout/computed-style/asset artifacts, defects). Does not call an external AI. STATUS: new, not created."

    class LocalTeacherEvidenceProvider {
        +loadComparisonEvidence()
        +labelWithVisualAiJudgeRegistry()
        +labelChosenRejected()
        +writeDpoLabels()
    }
    note for LocalTeacherEvidenceProvider "Eval/data-labeling/local-training/QA provider. Uses ComparisonEvidence and, if necessary, VisualAiJudgeProviderRegistry for the evidence-only labels chosen/rejected/quarantine. Is not a hidden runtime owner of the deterministic gates. STATUS: new, not created."

    class IVisualAiJudgeProvider {
        +Name: string
        +EstimateCostAsync(request) CostEstimate
        +JudgeAsync(request) JudgeResponse
    }
    note for IVisualAiJudgeProvider "Provider abstraction for Claude/OpenAI/Gemini/available visual judge providers. Used only by the LocalTeacher/QA/local-training path, with a fallback/rate-limit/malformed-output/cost trace. Runtime core externalAiCalls=0."

    class VisualAiJudgeProviderRegistry {
        +SelectProvider(policy, budget, approvalRef)
        +FallbackOrder: Claude, OpenAI, Gemini, available
        +RecordProviderTrace()
    }
    note for VisualAiJudgeProviderRegistry "Choice of the provider, fallback order, rate-limit/backoff, malformed output handling, per-call token/cost accounting, budget/policy trace. Cannot be a runtime gate authority."

    class JudgeResponse {
        +score: double
        +accuracy: double
        +defects: JudgeDefect[]
        +confidence: double
        +label: accepted|rejected|quarantine
        +rawProviderResponseRef: ArtifactRef
        +providerMetadata: ProviderMetadata
        +costTrace: ExternalJudgeCostTrace
    }
    note for JudgeResponse "Normalised output contract of the external judge. defects[] contains message, severity, viewport, sourcePlatform/platform, evidenceRefs."

    class SqlResultsDB {
        +writeConversionResult()
        +readDPOCandidates()
        +storedProcedures: SP[]
    }
    note for SqlResultsDB "External SQL database (.NET+SQL+stored procedures). Stores source lineage, candidates, ComparisonEvidence, stable render/diff artifact refs/hashes, verdicts, chosen/rejected/quarantine and metadata. Read by the local training project for DPO. STATUS: a new table, not created."

    class DesignConversionPair {
        +personal: DesignConversionPersonal
        +global: DesignConversionGlobal
        +syncAnonymizedSignals()
        +TrainBatchAsync()
        +EvaluateAsync()
        +ExportAsync()
        +ImportAsync()
        +GetOrchestratorAsync()
    }
    note for DesignConversionPair "ILearningMachinePair<DesignConversionPersonal,DesignConversionGlobal>. Both legs are ILearningMachine<DesignConversionDomain>. The pair owns the training orchestration: the runner calls the pair, and the pair dispatches the accepted DPO batches to the Personal/Global leg(s) by the policy. Only anonymous signals are synchronised (A-LM-08). Level 1 of the hierarchy. STATUS: scaffold, not created."

    class DesignConversionGlobal {
        +TrainBatchAsync(batch: DPOBatch)
        +EvaluateAsync(input)
        +ExportAsync() manifest
        +ImportAsync(manifest)
        +GetOrchestratorAsync() ILogicalOrchestrator
        +SaveCheckpointAsync()
        +LoadCheckpointAsync()
    }
    note for DesignConversionGlobal "ILearningMachine<DesignConversionDomain>. The common leg: stored in llm_mvp_core, published through 25.ModelServer. All tenants use the common Global. STATUS: scaffold, not created."

    class DesignConversionPersonal {
        +TrainBatchAsync(batch: DPOBatch)
        +EvaluateAsync(input)
        +ExportAsync() manifest
        +ImportAsync(manifest)
        +GetOrchestratorAsync() ILogicalOrchestrator
    }
    note for DesignConversionPersonal "ILearningMachine<DesignConversionDomain>. The adaptive leg: adapts to a concrete tenant. Stored on the side of the user. STATUS: scaffold, not created."

    class DesignConversionOrchestrator {
        +RunAsync(request: LogicalOrchestratorRequest) LogicalOrchestratorResult
    }
    note for DesignConversionOrchestrator "ILogicalOrchestrator. Level 4. Manages the loop CriticUnit → ImproverUnit until the quality threshold is reached. STATUS: scaffold, not created."

    class ImprovementLoopFlow {
        +ExecuteAsync(request: LogicalFlowRequest) LogicalFlowResult
    }
    note for ImprovementLoopFlow "ILogicalFlow<DesignConversionInput>. Level 3. An iterative runtime loop render → diff → Critic → if rejected → Improver → again render/diff. STATUS: scaffold, not created."

    class CriticUnit {
        +ExecuteAsync(input: (tree,html,renderImages,diff)) QualityVerdict
        +score: float
        +defects: Defect[]
    }
    note for CriticUnit "ILogicalUnit<(tree,html,renderImages,diff), QualityVerdict>. Level 2. Evaluates the quality of HTML+CSS relative to the design. STATUS: scaffold, there is a contract, there is NO trained state."

    class ImproverUnit {
        +ExecuteAsync(input: ImproverInput) ImproverOutput
    }
    note for ImproverUnit "ILogicalUnit<ImproverInput, ImproverOutput>. Level 2. Proposes a candidate of an improved HTML+CSS by the current evidence/defects; the deterministic validators/gates accept or reject the candidate. STATUS: scaffold, not created."

    class ModelServer25 {
        +UploadAsync(manifest, checkpoint)
        +DownloadAsync(locatorKey) checkpoint
        +IModelRepository
    }
    note for ModelServer25 "25.ModelServer in llm_mvp_core. Stores and serves the weights through IModelRepository. DesignConversionGlobal publishes its weights here. STATUS: exists (by the reference A-LM-07)."

    class LocalTrainingProject {
        +readFromSqlDB()
        +buildDPOPairs()
        +showDPOWithUsefulness()
        +trainBatch()
        +measureAccuracy()
        +uploadWeights()
    }
    note for LocalTrainingProject "The local training project (the architect). In llm_mvp_core, by the pattern of the TranslationDomain runner + Desktop/Local UI. The keys of the main tenant. STATUS: new, not created."

    FigmaToCodePlugin --> XiigenPlatformPublicApi : public POST html+css+png
    CanvaToCodeApp --> XiigenPlatformPublicApi : public POST html+css+png
    XiigenPlatformPublicApi --> XiigenHostFlow47 : delegate validated intake/job reads
    XiigenHostFlow47 --> DesignConversionEXE : internal HTTP/ASP.NET API
    DesignConversionEXE --> DesignConversionPair : call of ILearningMachine
    DesignConversionEXE --> RuntimeRenderEvidenceService : render actual screenshots
    RuntimeRenderEvidenceService --> RuntimeVisualDiffService : actual screenshots
    RuntimeVisualDiffService --> SqlResultsDB : writing of ComparisonEvidence
    DesignConversionPair --> DesignConversionGlobal : global leg
    DesignConversionPair --> DesignConversionPersonal : personal leg
    DesignConversionGlobal --> DesignConversionOrchestrator : GetOrchestratorAsync
    DesignConversionPersonal --> DesignConversionOrchestrator : GetOrchestratorAsync
    DesignConversionOrchestrator --> ImprovementLoopFlow : ILogicalFlow
    ImprovementLoopFlow --> CriticUnit : evaluation of the quality
    ImprovementLoopFlow --> ImproverUnit : improvement of HTML+CSS
    DesignConversionGlobal --> ModelServer25 : UploadAsync / DownloadAsync
    LocalTrainingProject --> SqlResultsDB : reads DPO candidates
    LocalTrainingProject --> LocalTeacherEvidenceProvider : eval/labeling/QA
    LocalTeacherEvidenceProvider --> VisualAiJudgeProviderRegistry : evidence-only judging
    VisualAiJudgeProviderRegistry --> IVisualAiJudgeProvider : Claude/OpenAI/Gemini fallback
    LocalTrainingProject --> DesignConversionPair : pair TrainBatchAsync + gated promotion
```

### Check 18: named Mermaid/UML diagrams for the ST-coverage

The existing class diagram above is the canonical reference `DCM-UML-00 — Class ownership map` for ST-1..ST-11. The additional Mermaid diagrams below are named references for the solved-block rows `UML/diagram`; they do not change the architectural decisions but only make the coverage flow/boundary explicit.

| Diagram ref | Type | Covers ST | Purpose |
|-------------|-----|--------------|------------|
| `DCM-MMD-01` | sequenceDiagram | ST-1, ST-2, ST-3 | API/client/platform/FLOW/core boundary and the ban on a direct caller/platform→internal API |
| `DCM-MMD-02` | flowchart | ST-1, ST-2 | The thin client boundary: Figma/Canva only package/send/poll/render public result |
| `DCM-MMD-03` | flowchart | ST-3, ST-4, ST-5, ST-6 | Internal EXE render/diff/Critic/Improver loop and the eval-only visual judge side path |
| `DCM-MMD-04` | flowchart | ST-7, ST-8, ST-9, ST-10, ST-11 | SQL lineage → DPO export → architect review → train/promote/upload/rollback |

#### DCM-MMD-01 — API/client/platform boundary (ST-1/ST-2/ST-3)

```mermaid
sequenceDiagram
    autonumber
    participant Client as "Figma/Canva thin client"
    participant Platform as "xiigen-platform public API"
    participant Flow47 as "xiigen-flows FLOW-47"
    participant Core as "DesignConversionEXE internal API"

    Client->>Platform: POST /conversion/submit<br/>payload + public headers
    Platform->>Platform: auth/tenant/tier/idempotency validation
    Note over Platform: Exact endpoint/routing/auth/docs/tests paths<br/>must be recorded in docs/discovery/dcm-platform-endpoint-location.md
    Platform->>Flow47: delegated validated envelope<br/>{ jobId, tenantId, tier, payload }
    Flow47->>Core: POST /internal/design-conversion/evaluate
    Core-->>Flow47: QualityVerdict + ComparisonEvidence
    Flow47-->>Platform: job/status/result mapping
    Client->>Platform: GET /conversion/jobs/{jobId}
    Platform-->>Client: public job result or public error envelope
    Note over Client,Core: Forbidden: Client or xiigen-platform directly calls internal model API
```

#### DCM-MMD-02 — Client/platform thin boundary (ST-1/ST-2)

```mermaid
flowchart LR
    Figma["FigmaToCode-design-gen<br/>package payload only"] --> PublicSubmit["xiigen-platform<br/>POST /conversion/submit"]
    Canva["CanvaToCode<br/>package payload only"] --> PublicSubmit
    PublicSubmit --> PublicJob["xiigen-platform<br/>GET /conversion/jobs/{jobId}"]
    PublicJob --> ClientRender["Caller renders public result:<br/>improvedHtml/improvedCss/evidence/errors"]
    PublicSubmit --> Flow47["FLOW-47 delegated orchestration"]
    Flow47 --> CoreApi["DesignConversionEXE<br/>internal API"]
    Figma -. forbidden .-> CoreApi
    Canva -. forbidden .-> CoreApi
    PublicSubmit -. forbidden .-> CoreApi
```

#### DCM-MMD-03 — Render/judge/improvement loop (ST-3/ST-4/ST-5/ST-6)

```mermaid
flowchart TD
    CoreApi["DesignConversionEXE<br/>POST /internal/design-conversion/evaluate"] --> Orchestrator["DesignConversionOrchestrator"]
    Orchestrator --> Loop["ImprovementLoopFlow"]
    Loop --> Render["RuntimeRenderEvidenceService<br/>safe document + viewportMetadata[]"]
    Render --> RenderArtifacts["actual screenshots<br/>DOM/layout/computed-style/asset report"]
    RenderArtifacts --> Diff["RuntimeVisualDiffService<br/>ComparisonEvidence"]
    Diff --> Critic["CriticUnit<br/>learned quality signal"]
    Critic --> Stop{"typed stop reason<br/>or improve?"}
    Stop -->|improve| Improver["ImproverUnit<br/>typed proposal"]
    Improver --> Validators["deterministic validators/gates"]
    Validators --> Loop
    Stop -->|done/not_ready/quarantine| Result["QualityVerdict / ImprovementLoopResult"]
    Diff --> Sql["ST-7 SQL lineage"]
    Diff -. eval-only .-> Teacher["LocalTeacherEvidenceProvider"]
    Teacher -. approvalRef/budget only .-> JudgeRegistry["VisualAiJudgeProviderRegistry"]
    JudgeRegistry -. evidence-only labels .-> Sql
```

#### DCM-MMD-04 — DPO/training/promotion lifecycle (ST-7/ST-8/ST-9/ST-10/ST-11)

```mermaid
flowchart TD
    Sql["ST-7 SQL lineage<br/>ConversionResults + ArtifactRefs + ReviewDecisionRows"] --> Dpo["ST-8 DpoDatasetBuilder"]
    Dpo --> Jsonl["dpo_train.jsonl<br/>dpo_held_out.jsonl<br/>dpo_export_manifest.json"]
    Jsonl --> ReviewUi["ST-9 UsefulnessReviewPanel<br/>Accept/Reject/Quarantine"]
    ReviewUi --> Filter["DpoDatasetFilter<br/>accepted + healthy evidence only"]
    Filter --> Authority["TrainingApprovalAuthorityGate<br/>current-session refs only"]
    Authority --> Train["ST-10 TrainingRunner<br/>DesignConversionPair.TrainBatchAsync"]
    Train --> Metrics["RunnerReport<br/>held-out + speed + per-unit metrics"]
    Metrics --> Promotion{"PromotionGate + TrainingDecisionGate"}
    Promotion -->|pass| Upload["IModelRepository.UploadAsync<br/>25.ModelServer"]
    Upload --> Locator["locator update last"]
    Locator --> FreshLoad["Next EXE startup<br/>DownloadAsync checkpoint"]
    Promotion -->|fail| Rollback["rollback/quarantine report<br/>no upload, locator unchanged"]
    Authority -->|invalid old/quoted/stale ref| Rollback
```

### Legend of the symbols and stereotypes

| Symbol / stereotype | Meaning |
|-------------------|---------|
| `-->` | A call / sending of data (synchronous or async HTTP) |
| `ILearningMachinePair` | A pair of Personal+Global legs; only anonymous signals are synchronised |
| `ILearningMachine` | The full lifecycle: Train/Evaluate/Export/Import/Checkpoint |
| `ILogicalOrchestrator` | Manages the loop of units until the condition is reached |
| `ILogicalFlow` | A sequence of units with branching |
| `ILogicalUnit` | An atomic step: one input → one output |
| `RuntimeRenderEvidenceService` | Runtime render actual screenshots; deterministic input, without an external AI |
| `RuntimeVisualDiffService` | Runtime visual diff + `ComparisonEvidence`; deterministic gate input, without an external AI |
| `LocalTeacherEvidenceProvider (eval-only)` | A labeler of data; does not take runtime decisions |
| `STATUS: scaffold` | The contract is defined, there is no implementation |
| `STATUS: exists` | The component is already in the repo |
| `STATUS: new` | Must be created from scratch |

### Simulation of the key connections

| Connection | Example input | Expected result |
|-------|-------------|-------------------|
| FigmaToCodePlugin/CanvaToCodeApp → XiigenPlatformPublicApi | `{sourcePlatform:"figma|canva", designTree/sourceTree, generatedHtml, generatedCss, generatedResult?, designScreenshots[], expectedDesignExports[], viewportMetadata[], tenantContext:{tenantId,userId,tier}, idempotencyKey, callerCorrelationId}` + public headers | HTTP 202 Accepted; `X-Idempotency-Key` and the caller correlation/request id are recorded; `{ jobId, statusUrl }` are returned by the public endpoint |
| XiigenPlatformPublicApi → XiigenHostFlow47 | validated public DTO + `{ tenantId, designTier, idempotencyKey, loopBudget, caller }` | FLOW-47 created/reused the job, saved the status mapping, returned a platform-safe status |
| XiigenHostFlow47 → DesignConversionEXE | internal HTTP `POST /internal/design-conversion/evaluate` with `ConversionRequest{tenantId, html, css, tree, expectedExports, jobId}` | `ConversionResponse{jobId:"xyz", status:"completed", result:{...}}` |
| RuntimeRenderEvidenceService → RuntimeVisualDiffService | `RenderResult{artifactId, actualScreenshots, domSnapshots, layoutBounds, computedStyles, assetReport, artifactRefs, viewportResults}` + `expectedDesignExports[]` | `ComparisonEvidence{actualScreenshots, expectedExports, diffImages, dom.json, layout-bounds.json, computed-styles.json, asset-report.json, defects}` |
| RuntimeVisualDiffService → SqlResultsDB | `ComparisonEvidence{artifactId, actualScreenshots, expectedExports, diffImages, domSnapshots, layoutBounds, computedStyles, assetReport, defects}` | A row in the table `conversion_results`; the stored procedure writes evidence + lineage + stable artifact refs/hashes |
| LocalTeacherEvidenceProvider → VisualAiJudgeProviderRegistry / `IVisualAiJudgeProvider` | `JudgeRequest{comparisonEvidenceRef, actualScreenshots[], expectedExports[], diffImages[], domSnapshots[], layoutBounds[], computedStyles[], assetReport, html, css, sourcePlatform/platform, viewportMetadata[], approvalRef, tierBudget, privacyRedactionTrace}` | `LabelingEvidence/JudgeResponse{score, accuracy, defects:[{message,severity,viewport,sourcePlatform/platform,evidenceRefs}], confidence, label, rawProviderResponseRef, providerMetadata, costTrace}`; provider trace records selection policy, fallback order, rate-limit/backoff, malformed-output handling and budget/policy decision |
| LocalTrainingProject → SqlResultsDB | a request for the DPO candidates of a period | A list of pairs `{chosen: result_A, rejected: result_B, reason: "accuracy delta > 0.2"}` |
| DesignConversionGlobal → ModelServer25 | `UploadAsync(manifest{version:"v2", accuracy:0.81}, checkpoint[bytes])` | The manifest is published; the next `DownloadAsync("dcm-global-v2")` returns the same weights |

---

## Part A §1.1: Project Ownership / API Boundary Matrix (Check 07 repair)

The canonical division of responsibility: xiigen-platform is the public product/API host boundary; xiigen-flows FLOW-47 is the orchestration/intake flow implementation, invoked by platform; llm_mvp_core is DesignConversionDomain, EXE host and internal model API. Caller repos remain thin callers only.

| Project / repo root | Owns | Does not own | Canonical code location(s) | Reference/documentation row |
|---------------------|------|--------------|----------------------------|-----------------------------|
| `C:\Projects\xiigen-platform-dot-net-angular` | Public `POST /conversion/submit` and `GET /conversion/jobs/{jobId}` endpoint ownership; public DTO schema; auth; tenant resolution; tier header validation; idempotency key acceptance; public HTTP status codes; public error envelope; delegation to FLOW-47 | Job/status storage implementation; learned model logic; internal model API calls | Exact platform code locations are intentionally UNKNOWN until the Check 17 pre-execution discovery gate below passes; no executor may invent controller/endpoint filenames | Platform public API doc/OpenAPI row for `/conversion/submit` and `/conversion/jobs/{jobId}`; must name headers `X-Tenant-Id`, `X-Idempotency-Key`, `If-Match`, `X-Design-Tier`, `X-Loop-Budget`; blocked until `docs/discovery/dcm-platform-endpoint-location.md` records exact paths |
| `C:\Projects\xiigen-flows-dot-net-angular` | FLOW-47 intake/orchestration implementation; canonical root `C:\Projects\xiigen-flows-dot-net-angular\47.DesignConversionIntake`; job/status storage; internal status mapping `pending|running|completed|failed|quarantined|not_ready` and platform handoff mapping to caller-visible `queued|running|succeeded|failed|not_ready`; retry/timeout around core API; `DesignConversionCoreApiClient` | Public product/API contract ownership; caller UI; DesignConversionDomain/model weights | `C:\Projects\xiigen-flows-dot-net-angular\47.DesignConversionIntake\FlowHost.cs`; `...\Application\ConversionService.cs`; `...\Infrastructure\DesignConversionCoreApiClient.cs`; `...\Infrastructure\JobStatusStore.cs` | FLOW-47 implementation doc/runbook row: platform input → flow job → internal core request → platform-safe status |
| `C:\Projects\llm_mvp_core` | `DesignConversionDomain`; `DesignConversionEXE`; internal model API `POST /internal/design-conversion/evaluate`; `OperationResult<T>` to internal HTTP DTO/error mapping; render/diff evidence; Critic/Improver; model checkpoint/manifest lifecycle | Public platform endpoint ownership; public auth/tenant UI; FLOW-47 job store | `NN.DesignConversionDomain/*`; `NN.DesignConversionDomain.Host/Program.cs`; `DesignConversionEXE/InternalDesignConversionApi.cs`; `00.Core/DesignConversionContracts.cs` | Core internal API contract row: `DesignConversionInput`, `QualityVerdict`, internal error mapping, no public caller access |
| `C:\Projects\FigmaToCode-design-gen` | Thin caller integration: build Figma public payload with `sourcePlatform=figma`, original design/source tree, generated HTML+CSS/result, original design screenshots/exports, viewport metadata, tenant/user/tier context, `idempotencyKey`, and caller-sent `correlationId/requestId`; send only to xiigen-platform public endpoint; poll public job URL; consume public result contract and render improved HTML/CSS, comparison images/diff refs, quality metrics/defects, statuses, and platform error envelope | Server ownership; FLOW-47 job store; internal model API calls; learned/model logic | `C:\Projects\FigmaToCode-design-gen\src\ui\components\ai-enhance\AIService.ts`; `...\src\plugin\core\controller.ts` | Caller integration doc row: exact Figma payload fields, public endpoint URL config, polling, `not_ready` handling, result rendering, error envelope handling, and mock public API tests |
| `C:\Projects\CanvaToCode` | Thin caller integration: build Canva public payload with `sourcePlatform=canva`, original design/source tree, generated HTML+CSS/result, original design screenshots/exports, viewport metadata, tenant/user/tier context, `idempotencyKey`, and caller-sent `correlationId/requestId`; send only to xiigen-platform public endpoint; poll public job URL; consume public result contract and render improved HTML/CSS, comparison images/diff refs, quality metrics/defects, statuses, and platform error envelope | Server ownership; FLOW-47 job store; internal model API calls; learned/model logic | `C:\Projects\CanvaToCode\src\canva-adapter.ts`; `C:\Projects\CanvaToCode\src\app.tsx` | Caller integration doc row: exact Canva payload fields, public endpoint URL config, polling, `not_ready` handling, result rendering, error envelope handling, and mock public API tests |

### Check 17 — Reference Coverage / Docs Coverage Repair

Every executor work order for ST-1..ST-11 must read the applicable reference path(s) below before implementation and must record extracted facts in the named ST artifact, doc, runbook, test, or discovery output. These references are coverage inputs; they do not replace the DCM ownership boundary in this plan.

| Required reference path | Concrete ST / deliverable mapping | Executor must extract / record |
|-------------------------|-----------------------------------|--------------------------------|
| `C:\Users\usr01\Documents\xiigen\llm mvp\Small model racional` | ST-10 training, ST-11 measurement/promotion, DOC-03 training/export/import and promotion runbooks | Small-model rationale for checkpoint lifecycle, fresh-load/continue-training expectations, measured improvement criteria, and failure modes that must appear in `PromotionGate`/`TrainingDecisionGate` docs and tests |
| `C:\Users\usr01\Documents\xiigen\llm mvp\language translate learning` | ST-8 DPO construction, ST-10 training, DOC-01 DPO/training guides | Transferable ILearningMachine training pattern, DPO pair shape, train/held-out split logic, export/import proof, and exact guide/test names that should align with `DpoDatasetBuilderTests`, reproducibility tests, and training gates |
| `C:\Users\usr01\Documents\xiigen\llm mvp\local wiki learning` | ST-7 storage, ST-8 DPO source lineage, ST-10 measurement, DOC-04 schema/data contracts | Local corpus/wiki-style source lineage, artifact reference rules, snapshot/version handling, and evidence retention patterns needed by DB rows, DPO export manifests, migration compatibility, and measurement docs |
| `C:\Users\usr01\Documents\xiigen\llm mvp\extensions` | ST-1 thin callers, ST-2 public platform intake, ST-6 result contract, DOC-02 caller integration docs | Extension/caller packaging constraints, payload fields, public endpoint configuration, polling/result UX, and proof that caller repos remain thin clients with no learned-model logic |
| `C:\Users\usr01\Documents\xiigen\llm mvp\documentation learning` | Documentation deliverables DOC-01..DOC-06, docs coverage gates, runbooks | Required doc structure, user-visible wording depth, cross-doc consistency checks, and Markdown/readability rules for `DocumentationCoverageTests` and `DocumentationContractNameTests` |
| `C:\Users\usr01\Documents\xiigen\Planning sessions\session-start-extracted` | Governance, Authority Requirements Ledger, sub-agent work orders, Gate B evidence | Current-authority extraction rules, quoted-context quarantine, bounded sub-agent fields, acceptance/evidence format, and completion-matrix requirements that every executor/reviewer packet must preserve |
| `C:\Projects\xiigen-platform-dot-net-angular` | ST-1/ST-2 platform public API boundary, DOC-02 API docs, DOC-06 platform discovery | Exact endpoint/controller/minimal-API file path, routing/module registration path, auth/tenant/tier middleware path, OpenAPI/API docs path, and tests path; these are discovered only through the pre-execution gate below |
| `C:\Projects\xiigen-flows-dot-net-angular` | ST-2 FLOW-47 orchestration, ST-3 internal core handoff, DOC-03 flow/runbook coverage | Existing flow conventions, FLOW-47 root/location, job/status store pattern, platform handoff contract, internal core client pattern, timeout/retry/error mapping, and flow tests/runbook names |
| `C:\Projects\FigmaToCode-design-gen` | ST-1 Figma thin caller, DOC-02 Figma integration, caller contract tests | Existing service/controller integration points, payload construction, screenshot/export metadata, endpoint config, polling/error handling, and mock public API test locations |
| `C:\Projects\CanvaToCode` | ST-1 Canva thin caller, DOC-02 Canva integration, caller contract tests | Existing adapter/app integration points, Canva source/export payload shape, endpoint config, polling/result rendering, error envelope handling, and mock public API test locations |

### Check 17 — Pre-Execution Discovery Gate for xiigen-platform

Before any ST-1/ST-2 platform implementation starts in `C:\Projects\xiigen-platform-dot-net-angular`, the executor must create or update the discovery artifact `docs/discovery/dcm-platform-endpoint-location.md` in the implementation change set, then cite it in the ST-1/ST-2 review packet. Platform implementation is BLOCKED while any exact path remains `UNKNOWN`, guessed, or represented by placeholder examples such as `server/...`.

Required fields in `docs/discovery/dcm-platform-endpoint-location.md`:
- `endpoint_file_path`: exact file that will own `POST /conversion/submit` and `GET /conversion/jobs/{jobId}`.
- `routing_or_module_registration_path`: exact route/module/startup registration path.
- `auth_tenant_tier_middleware_path`: exact auth, tenant resolution, tier validation, idempotency, and rate/budget policy path(s).
- `api_docs_or_openapi_path`: exact OpenAPI/API docs source path for the public contract.
- `tests_path`: exact unit/integration/contract test path(s) that will cover public endpoint, delegation to FLOW-47, errors, headers, and no internal model API call.

Gate B: `PlatformEndpointDiscoveryGateTests` or reviewer read-back must fail the platform slice if the discovery artifact is absent, any required field is blank/UNKNOWN, or implementation touches platform endpoint code before the exact file paths are recorded.

### Public vs Internal API Boundary

**Public contract owned by xiigen-platform.** `POST /conversion/submit` accepts a platform DTO with `sourcePlatform = figma|canva|other`, original `designTree/sourceTree`, generated `html/css` plus `generatedResult?`, `designScreenshots[]`, `expectedDesignExports[]`, `viewportMetadata[]` (`label`, `width`, `height`, `deviceScaleFactor`, `orientation`), `tenantContext { tenantId, userId, tier }`, `previousResult?`, `tierContext`, caller-provided `idempotencyKey`, and caller-provided `correlationId/requestId`. Required headers: `Content-Type: application/json`, `Authorization` / platform session, `X-Tenant-Id`, `X-User-Id`, `X-Idempotency-Key`, `X-Correlation-Id` or `X-Request-Id`, `If-Match`, `X-Design-Tier`, `X-Loop-Budget`. Public status codes: `202` accepted with `{ jobId, statusUrl, correlationId }`, `200` for `GET /conversion/jobs/{jobId}` with `{ jobId, status, result?, error?, correlationId }`, `400` validation, `401/403` auth/role, `404` unknown job, `409` idempotency/If-Match conflict, `422` unsupported payload/tier, `429` tenant/tier budget, `503` flow/core unavailable. Caller-visible status set is `queued|running|succeeded|failed|not_ready`; xiigen-platform maps any FLOW-47/internal state into that public set. `result` contains `improvedHtml`, `improvedCss`, `comparisonImages[]`, `diffRefs[]`, `qualityMetrics`, `defects[]`, and `artifactRefs`. Public errors use the platform error envelope `{ code, message, correlationId, details? }` and never leak `OperationResult<T>` internals.

**FLOW-47 boundary owned by xiigen-flows.** FLOW-47 receives only a platform-validated submission envelope `{ jobId, tenantId, idempotencyKey, designTier, loopBudget, caller, payload }`; persists job/status state; maps core/internal states `pending|running|completed|failed|quarantined|not_ready` into platform-safe caller statuses `queued|running|succeeded|failed|not_ready`; forwards only the internal core DTO needed by llm_mvp_core. FLOW-47 may return flow errors to xiigen-platform, but xiigen-platform remains the public envelope owner.

**Internal model API owned by llm_mvp_core.** `POST /internal/design-conversion/evaluate` accepts `DesignConversionInput { jobId, tenantId, html, css, designTree/sourceTree, designScreenshots[], expectedDesignExports[], viewportMetadata[], sourcePlatform, tierPolicy, renderSandboxPolicyRef? }` and returns `QualityVerdict { status, improvedHtml?, improvedCss?, accuracy?, defects[], comparisonEvidence?, renderQaReport?, error? }`. `OperationResult<T>` is mapped at the EXE boundary to internal HTTP statuses/DTOs, then FLOW-47 maps those to job status, and xiigen-platform maps that to the public error envelope.

**Forbidden ownership.** `C:\Projects\FigmaToCode-design-gen` and `C:\Projects\CanvaToCode` do not become servers, do not own `/conversion/*`, do not persist job/status state, and do not call `POST /internal/design-conversion/evaluate`. `C:\Projects\xiigen-platform-dot-net-angular` does not bypass FLOW-47 and does not call the internal model API directly. `C:\Projects\xiigen-flows-dot-net-angular` does not own the public product contract. `C:\Projects\llm_mvp_core` does not expose public tenant-facing endpoints.

### Check 19 — Production Controls / Security Boundary

This section is a PLAN-ONLY production-controls contract for the same DCM server pipeline. It does not authorize implementation; it defines mandatory gates/tests that every implementation slice must satisfy before review acceptance.

#### 1. Internal API security for `POST /internal/design-conversion/evaluate`

`DesignConversionEXE/InternalDesignConversionApi.cs` must front the endpoint with `InternalDesignConversionAuthGate` before deserializing or executing domain logic:
- Service authentication is mandatory: either mTLS between FLOW-47 and DesignConversionEXE or a signed internal service token with `iss`, `aud`, `exp`, `kid`, service identity, and rotation-ready key material. Anonymous, browser, public platform session, or tenant-user tokens are rejected.
- Tenant/job ownership is mandatory: request `tenantId`, `jobId`, caller service identity, and FLOW-47 job-store ownership must match before any render/diff/model work starts. Cross-tenant `jobId` reuse returns a typed 403/409 internal error and writes an audit event without payload/body leakage.
- Idempotency replay policy is mandatory: repeated `(tenantId, jobId, idempotencyKey, payloadHash)` returns the stored verdict/result ref without re-running render/model/provider work; same key with different payload hash returns conflict; missing key returns validation failure.
- Rate-limit/abuse gate is mandatory: per service identity, tenant, tier, and job burst limits apply before expensive render/model/provider work. Over-limit returns typed 429 with correlationId and no raw payload echo.
- Direct caller/platform bypass is forbidden: Figma/Canva clients, xiigen-platform public API, browser users, and any caller other than FLOW-47 service identity cannot call this endpoint even with tenant headers.

Tests required:
- `InternalDesignConversionServiceAuthTests`: rejects missing/invalid mTLS or signed token and accepts configured FLOW-47 service identity.
- `InternalDesignConversionTenantIsolationTests`: cross-tenant `tenantId/jobId` and mismatched service ownership are denied before orchestration.
- `InternalDesignConversionIdempotencyReplayTests`: same key+same payload hash replays stored result without a second core execution; same key+different hash conflicts.
- `InternalDesignConversionRateLimitTests`: per tenant/tier/service over-limit returns 429 and records policy trace.
- `InternalDesignConversionDirectCallerForbiddenTests`: xiigen-platform/public/browser/client tokens cannot call `/internal/design-conversion/evaluate` directly.

#### 2. Artifact access controls

Add `ArtifactAccessPolicy` as the only gate that translates persisted artifact refs into read access. DB rows may contain internal storage refs for server use, but user-visible/public/API/UI responses never expose raw filesystem paths or storage bucket keys.
- Authorization is tenant-scoped: every artifact read checks `tenantId`, `jobId`, `artifactRefId`, artifact status, retention state, and caller role before any bytes or signed URL are returned.
- Artifact URLs are signed and expiring, or replaced by an equivalent brokered download token. The URL/token scope includes tenant, artifactRefId, purpose, expiration, content hash, and allowed role.
- Path traversal denial is mandatory: `..`, absolute paths, drive letters, UNC paths, encoded traversal, symlink escape, and non-allowlisted storage roots are rejected before file/storage open.
- Role checks are explicit: public tenant user can read only result-safe artifacts for their tenant/job; architect/admin/local-training roles can read training/evidence artifacts only through audited policy; raw provider payload artifacts remain redacted/ref-only unless a separate approved diagnostic policy allows them.
- Artifact read audit is mandatory: each successful or denied read records `correlationId`, `tenantId`, `jobId`, `artifactRefId`, role, decision, reason, expiration, and redacted storageRef hash. Audit never stores raw local path, full signed URL, screenshot bytes, or secrets.

Tests required:
- `ArtifactAccessPolicyAuthorizedReadTests`: authorized same-tenant/job role receives signed/expiring access or brokered bytes.
- `ArtifactAccessPolicyCrossTenantDeniedTests`: cross-tenant or wrong-job refs are denied.
- `ArtifactSignedUrlExpiryTests`: expired URL/token cannot read artifact and logs a safe denial.
- `ArtifactPathTraversalDeniedTests`: traversal, absolute/UNC/encoded paths and symlink escape are rejected.
- `ArtifactNoRawPathExposureTests`: public DTOs, logs, audit, UI-visible data, and errors do not expose raw local paths or bucket keys.

#### 3. Licensing and allowed-data gate

Add `LicenseAndDataUseGate` before LocalTeacher labels, DPO export, training, provider calls, and promotion:
- Each source row/artifact must carry license provenance fields: `licenseSource`, `licenseType`, `licenseUrlOrRef`, `licenseCapturedAt`, `sourceOwner`, `datasetOrigin`, `usageScope`, `tenantConsentRef`, `dataUsePolicyVersion`, and `licenseReviewStatus`.
- Behavior is explicit: `allow` continues, `deny` blocks use with a typed reason, `quarantine` preserves evidence for review but excludes the row from normal DPO/training/provider calls.
- External corpus access is allowlist-only. Unknown external datasets, scraped examples, ambiguous exports, missing consent, and unknown/unlicensed source refs are rejected or quarantined before they can enter DPO JSONL, training batches, visual judge prompts, provider payloads, or uploaded model artifacts.
- License policy trace persists with each decision and links to artifact refs/DPO rows/training report without embedding raw copyrighted source payloads beyond approved evidence refs.

Tests required:
- `LicenseAndDataUseGateUnlicensedRejectionTests`: missing/unknown license provenance rejects rows before DPO/training/provider calls.
- `LicenseAndDataUseGateQuarantineTests`: ambiguous license or missing consent routes rows/artifacts to quarantine and excludes them from normal export/training.
- `ExternalCorpusAllowlistTests`: only allowlisted corpus IDs and usage scopes pass; unknown corpus IDs fail closed.

#### 4. Provider security

Add `ProviderSecurityGate` around `IVisualAiJudgeProvider` implementations and any future provider call:
- Secrets come only from the approved secret manager or equivalent platform secret provider. No provider API key, bearer token, signed credential, or secret-derived value may be stored in SQL, artifact files, logs, policy traces, manifests, screenshots, or test snapshots.
- Rotation boundary is explicit: providers use a secret version/key id (`kid` or secret version ref), honor rotation without code changes, and never persist the raw secret outside the secret manager.
- Outbound request redaction allowlist is mandatory: provider payloads include only approved fields and redacted artifact refs; HTML/CSS/sourceTree/screenshots are sent only when policy/approval/license/budget gates allow them. Raw local paths, secrets, tenant PII, unlicensed data, and full provider credentials are forbidden.
- Provider payload persistence is hash/ref only: DB/logs store `providerPayloadHash`, `redactionTraceRef`, `rawProviderResponseRef` to a redacted artifact, provider name/model, cost metadata, and policy decision; they do not store raw request/response bodies unless the redacted diagnostic artifact policy explicitly allows it.

Tests required:
- `ProviderSecurityGateSecretManagerOnlyTests`: provider clients fail if configured with raw inline secrets and pass with secret-manager refs.
- `ProviderSecurityGateSecretLogLeakageTests`: logs, SQL rows, artifacts, manifests, and exception text contain no API keys/tokens/credential-shaped values.
- `ProviderSecurityGateOutboundPayloadRedactionTests`: outbound payload contains only allowlisted fields and redacted refs; raw paths, secrets, PII, and unlicensed data are absent.
- `ProviderSecurityGatePayloadHashRefOnlyTests`: persistence stores hash/ref/policy metadata, not raw request body.

#### 5. Cost budget ledger

Add `CostBudgetLedger` as the source of truth for runtime loop, LocalTeacher/provider, DPO/training, fallback, and promotion cost accounting:
- Schema/contract fields: `costLedgerId`, `correlationId`, `requestId`, `jobId`, `tenantId`, `userId`, `tier`, `providerName`, `providerModel`, `loopName`, `loopIteration`, `operationKind` (`render|diff|judge|dpo_export|training|promotion`), `budgetBefore`, `estimatedCost`, `actualCost`, `budgetAfter`, `currency`, `providerCallId`, `fallbackFromProviderCallId`, `fallbackToProviderCallId`, `idempotencyKey`, `payloadHash`, `policyTraceRef`, `decision` (`allow|deny|fallback|quarantine|replay`), `decisionReason`, `createdAt`.
- Overrun denial is mandatory: if estimated or actual cost would exceed per-user/per-tier/per-provider/per-loop budget, the next expensive operation is denied before execution and the ledger records `decision=deny`.
- Fallback accounting is mandatory: fallback provider attempts debit the same budget family, link primary/fallback call IDs, and cannot hide spend by switching providers.
- Idempotency replay accounting is mandatory: replayed requests link to the original ledger row and do not double-charge.
- Policy trace persistence is mandatory: every allow/deny/fallback/quarantine/replay decision has a durable `policyTraceRef` reachable from job/result/provider/training reports.

Tests required:
- `CostBudgetLedgerOverrunDenialTests`: over-budget render/judge/training/provider operation is denied before execution and persists denial reason.
- `CostBudgetLedgerFallbackAccountingTests`: primary failure plus fallback provider charges/links correctly and respects the same remaining budget.
- `CostBudgetLedgerPersistenceTests`: budgetBefore/budgetAfter, provider call ids, fallback ids, operation kind, and policyTraceRef round-trip through storage.
- `CostBudgetLedgerIdempotencyReplayTests`: idempotency replay does not duplicate provider/model/training charges.

#### 6. Structured observability and sensitive-data boundaries

Add a structured observability plan for ST-2/ST-3/ST-5/ST-6/ST-7/ST-8/ST-10/ST-11:
- Correlation IDs: every public request, FLOW-47 job, internal API call, render, diff, judge/provider call, loop iteration, DPO export, training run, promotion/upload, artifact read, and denial event carries `correlationId`, `requestId`, `jobId`, `tenantId`, and where applicable `userId`, `artifactRefId`, `providerCallId`, `costLedgerId`, `policyTraceRef`.
- OpenTelemetry/structured logs: traces/spans use stable names `dcm.public.submit`, `dcm.flow47.job`, `dcm.internal.evaluate`, `dcm.render.viewport`, `dcm.diff.compare`, `dcm.judge.provider`, `dcm.loop.iteration`, `dcm.dpo.export`, `dcm.training.run`, `dcm.promotion.gate`, `dcm.artifact.read`. Log fields are typed and redacted.
- Metrics names: `dcm_request_total`, `dcm_request_duration_ms`, `dcm_job_status_total`, `dcm_render_duration_ms`, `dcm_render_failure_total`, `dcm_judge_provider_calls_total`, `dcm_judge_provider_cost_total`, `dcm_loop_iterations_total`, `dcm_loop_stop_reason_total`, `dcm_dpo_rows_exported_total`, `dcm_training_duration_ms`, `dcm_training_pairs_per_second`, `dcm_promotion_decision_total`, `dcm_artifact_access_denied_total`, `dcm_cost_budget_denied_total`.
- Redaction policy: logs/traces/metrics/audit/errors must not contain raw PII, secrets, bearer tokens, provider credentials, raw local paths, signed URLs, screenshot bytes, DOM snapshots, raw provider payloads, full HTML/CSS, or unlicensed source data. Use IDs, hashes, refs, counts, enums, and short typed reasons instead.

Tests required:
- `DcmTelemetryRequiredFieldsTests`: required spans/log fields exist for request/job/render/judge/loop/training/promotion/artifact reads and carry correlation IDs.
- `DcmTelemetryMetricNamesTests`: required metric names are emitted with bounded labels and no high-cardinality raw paths/payloads.
- `DcmObservabilityRedactionTests`: logs/traces/metrics/audit/errors contain no PII, secrets, raw paths, signed URLs, screenshots, DOM snapshots, raw provider payloads, or full HTML/CSS.
- `ProductionControlsGateTests`: fails the implementation slice if any Check 19 control, gate, named test family, or sensitive-data boundary above is missing.

---

## Part A §5: the ILogical* hierarchy

All levels of the hierarchy with the types Input/Output and labeled execution chains.

```
Level 1: ILearningMachinePair<DesignConversionPersonal, DesignConversionGlobal>
  Class: DesignConversionPair
  Train*: TrainBatchAsync(DPOBatch) — only at this level (A-LM-02)
  Sync: syncAnonymizedSignals() — only anonymous signals (A-LM-08)
  │
  ├── Level 1a: ILearningMachine<DesignConversionDomain> [Global leg]
  │     Class: DesignConversionGlobal
  │     Input: DPOBatch (at Train), ConversionEvalInput (at Evaluate)
  │     Output: TrainResult, QualityVerdict
  │     Lifecycle: LoadCheckpointAsync → GetOrchestratorAsync → ...Execute... →
  │                TrainBatchAsync → SaveCheckpointAsync → UploadAsync(ModelServer25)
  │     ExportAsync / ImportAsync through manifest + IModelRepository
  │
  └── Level 1b: ILearningMachine<DesignConversionDomain> [Personal leg]
        Class: DesignConversionPersonal
        Input: DPOBatch (at Train), ConversionEvalInput (at Evaluate)
        Output: TrainResult, QualityVerdict
        Lifecycle: LoadCheckpointAsync (of the user) → GetOrchestratorAsync →
                   TrainBatchAsync → SaveCheckpointAsync → ExportAsync/ImportAsync

Level 4: ILogicalOrchestrator
  Class: DesignConversionOrchestrator
  Input:  LogicalOrchestratorRequest { html, css, designTree/sourceTree, sourceMetadata, expectedDesignExports, viewportMetadata, tierPolicy, previousResult?, loopBudget? }
  Output: LogicalOrchestratorResult { finalHtml, finalCss, chosenCandidateId, finalScore, stopReason, lineage, rollbackApplied }
  Role: manages the loop CriticUnit → ImproverUnit until qualityThreshold or maxIter is reached

Level 3: ILogicalFlow<DesignConversionInput>
  Class: ImprovementLoopFlow
  Input:  LogicalFlowRequest<DesignConversionInput> { currentHtml, currentCss, sourceTree/sourceMetadata, comparisonEvidence, defects, tierPolicy, previousAttempts, candidateId, parentCandidateId?, previousBestCandidateId?, iterationIndex }
  Output: LogicalFlowResult { improvedHtml, improvedCss, chosenCandidateId, screenshotRefs, diffRefs, qualityMetrics, defects, lineage, stopReason, rollbackApplied }
  Branching: Critic evaluates → if score < threshold → Improver improves → repeat

Level 2a: ILogicalUnit<(DesignTree, Html, RenderImages, DiffImage), QualityVerdict>
  Class: CriticUnit
  Input:  (designTree: DesignTree, html: string, renderImages: RenderSet, diff: DiffImage)
  Output: QualityVerdict { score: float, defects: Defect[], label: ChosenRejected }
  Role: evaluates the correspondence of HTML+CSS to the design by the trained weights

Level 2b: ILogicalUnit<ImproverInput, ImproverOutput>
  Class: ImproverUnit
  Input:  ImproverInput { designTree/sourceTree, currentHtml, currentCss, comparisonEvidence, defects, tierPolicy, candidateTrace }
  Output: ImproverOutput { improvedHtml, improvedCss, rationale, patchMetadata, changedRegions, candidateTrace, evidenceRefs }
  Role: proposes a corrected HTML+CSS; the typed validation and the deterministic gates decide whether to accept the candidate into the loop
```

### Execution chains

**Scenario 1, inference: improvement of the conversion**

```
XiigenHostFlow47
  → DesignConversionEXE.ConversionAPI
    → DesignConversionPair.EvaluateAsync(input)
      → DesignConversionPair.GetOrchestratorAsync(tenantContext, policy)
        → Personal leg for tenant adaptation + Global leg as the common baseline/weights source
        → DesignConversionOrchestrator.RunAsync(request)
          → ImprovementLoopFlow.ExecuteAsync(flowRequest)
            ┌─→ CriticUnit.ExecuteAsync(tree, html, renders, diff)
            │     └─ returns QualityVerdict{score, defects}
            │   if score < threshold:
            ├─→ ImproverUnit.ExecuteAsync(ImproverInput)
            │     └─ returns an ImproverOutput proposal
            │   typed validation/gates → render/diff child candidate
            └─ if score ≥ threshold or stopReason: return of finalHtml, finalCss, chosenCandidateId, lineage
```

**Scenario 2, training of a batch**

```
LocalTrainingProject
  → SqlResultsDB.readDPOCandidates()          # reads chosen/rejected from the database
  → buildDPOPairs()                            # builds the pairs by dcm-dpo-construction-GUIDE
  → showDPOWithUsefulness(pairs)               # the architect checks and approves (R-09)
  → DesignConversionPair.TrainBatchAsync(approvedBatch, TrainingDispatchPolicy)  # the runner calls the pair, not Global-only
      └─ the pair dispatches the accepted DPO batches to the DesignConversionPersonal and/or DesignConversionGlobal leg(s) by the policy
      └─ Personal adapts by the tenant; the anonymous accepted signals pass the gates before sync/promote into Global
  → DesignConversionPair.SaveCheckpointAsync()
  → PromotionGate → ModelServer25.IModelRepository.UploadAsync(global manifest, global checkpoint)  # (R-10)
  → the next start of the EXE: DesignConversionPair.LoadCheckpointAsync() → Global DownloadAsync + tenant Personal state
```

---

*(The related sections are completed below: §1 algorithms, §2/§3 code, §4 status, the decomposition ST-1..ST-11, the test strategy, the governance block and the matrices of the coverage/of the target outcome.)*

## Part A §1: algorithms (in human language)

All trainable units follow the reference pattern of 27.TranslationDomain: (1) extraction of features from the input, (2) trainable weights + a KNN (K-nearest neighbours) memory "feature vector → labeled outcome", (3) a common mutable state as a bridge between TrainBatchAsync and the inference, (4) an update from DPO (Direct Preference Optimization) pairs. The Train* methods exist **only** at the level of ILearningMachine (decision A-LM-02). TensorCore is used for vector operations when necessary.

---

### 1. CriticUnit.ExecuteAsync: evaluation of the conversion quality

**Class and method:** `CriticUnit.ExecuteAsync(LogicalUnitRequest<CriticInput>)`

**Input parameters:**
- `tree`: the design tree (a structural description of the components of Figma/of the design)
- `html` + `css`: the generated markup and styles
- `renderEvidence.viewportResults[]`: configured viewport renders from `viewportMetadata[]`, including the screenshot, DOM/layout/computed-style/asset artifacts
- `visual-diff`: a pixel/structural comparison of the render with the reference of the design

**Step-by-step algorithm:**

1. From the design tree (`tree`) extract the structural features: tokens (spacings, sizes, colors, typography), the hierarchy of components, geometric relations.
2. From `renderImages[4]` and `visual-diff` extract the pixel and structural features: zones of mismatch, violations of alignment, deviations of colors.
3. Form a single feature vector from steps 1 and 2.
4. By the feature vector perform a KNN search for the nearest labeled cases in the trained memory of the unit (the memory stores: feature vector → the label quality_verdict with the fields accuracy and defects[]).
5. On the basis of the found neighbours and the trained weights of the features compute the final score accuracy (0..1) and compile the list of the detected defects (defects[]) with a description of each.
6. Return `QualityVerdict { accuracy, defects[] }`.

**What it does NOT do:** does not correct html/css: this is the responsibility of ImproverUnit. Does not take decisions about continuing or stopping the loop: this is the responsibility of Flow/Orchestrator.

**Trainable state:** the importance weights of the features (structural and pixel ones) + the KNN memory (feature vector → {accuracy, defects[]}), updated at TrainBatchAsync from DPO pairs.

**Guides:** `dcm-dpo-construction §2`, `dcm-measurement §2` (CriticUnit = precision/recall of the critique).

---

### 2. ImproverUnit.ExecuteAsync: correction of the detected defects

**Class and method:** `ImproverUnit.ExecuteAsync(LogicalUnitRequest<ImproverInput>)`

**Input parameters:**
- `designTree/sourceTree` + `sourceMetadata`: the design tree and the provenance of the source
- `currentHtml` + `currentCss`: the current version of the markup and the styles
- `ComparisonEvidence`/comparison image refs — actual screenshots, expected exports, diff images, DOM/layout/computed-style/asset evidence
- `defects[]`: the list of defects returned by CriticUnit
- `tierPolicy`, previous attempts and `CandidateTrace { candidateId, parentCandidateId, previousBestCandidateId, iterationIndex }`

**Step-by-step algorithm:**

1. For every defect from `defects[]` extract a context feature vector: the type of the defect, the affected component, the surrounding elements in the html tree, the corresponding fragment of the design tree.
2. For every context vector perform a KNN search in the trained memory of the unit (the memory stores: context of a defect → a successful correction: a concrete edit of html/css).
3. From the nearest corrections found select the most suitable ones by the trained weights.
4. Apply/compose the selected edits to the original html+css one after another, resolving the conflicts between the corrections of different defects.
5. Return a typed proposal `ImproverOutput { improvedHtml, improvedCss, rationale, patchMetadata, changedRegions, candidateTrace, evidenceRefs }`; Flow/Orchestrator will perform the typed validation before the re-render, and the deterministic gates will decide accepted/rejected/quarantined.

**What it does NOT do:** does not evaluate the quality of the result: this is the responsibility of CriticUnit. Does not decide whether to repeat the loop, to choose the best candidate, to make a rollback or to accept the proposal: this is the responsibility of Flow/Orchestrator and of the deterministic validators/gates.

**Trainable state:** the KNN memory (context of a defect → a successful fix-edit) + the weights of the choice of corrections, updated at TrainBatchAsync from DPO pairs.

**Guide:** `dcm-dpo-construction §2`.

---

### 3. Teacher / LocalTeacherEvidenceProvider (labeler of data, eval-only, inside the LocalTrainingProject EXE)

**Role:** an instrument for forming the training labels. It is NOT a trainable unit and NOT a runtime authority. It works only in the context of the data preparation (LocalTrainingProject).

**Step-by-step algorithm:**

1. Accept as input `ComparisonEvidence` from the runtime render/diff loop: actual screenshots, expected exports, diff images, DOM/layout/computed-style/asset artifacts, defects, rawAccuracy, source metadata.
2. Check that the evidence contains real render artifacts and expected exports; if the data are absent, send the row to quarantine, do not complete the evidence by hand.
3. For simple cases with an obvious diff, form an eval-only label (chosen/rejected/quarantine + the reason).
4. For complex or ambiguous cases, direct `ComparisonEvidence` to `VisualAiJudgeProviderRegistry`, choose `IVisualAiJudgeProvider` (Claude/OpenAI/Gemini/available) by policy/fallback/budget and get a normalised `LabelingEvidence/JudgeResponse`.
5. Write the final evidence label (chosen/rejected/quarantine, the reason, the source, provider metadata, cost/policy trace) into the SQL database for the subsequent DPO-build.
6. Do not output the final HTML/CSS: the runtime improvement remains the duty of the trained Critic/Improver units.

**Limitations:** the runtime tier does not call the external judge; the budgets of the calls of the external visual AI refer only to the LocalTeacher/QA labeling/training evidence pipeline and are not a part of the runtime `ImprovementLoopFlow`.

**Guide:** `dcm-dpo-construction §1` (collection of labeled data).

---

### 4. DPO-build (LocalTrainingProject): building of the training pairs

**Class and method:** `DpoDatasetBuilder.BuildAsync` (in LocalTrainingProject)

**Step-by-step algorithm:**

1. Read from the SQL database all labeled conversion results with the labels from `ComparisonEvidence`, LocalTeacherEvidenceProvider and `NegativeQualityValidator` (chosen/rejected/quarantine, reason, source).
2. For every unit (CriticUnit, ImproverUnit) form the training pairs: [the internal state of the unit + a snapshot of the original design + the candidate result] → chosen vs rejected.
3. For the negative examples (rejected) prioritise "near-miss": the cases when the result was close to the right one but had a concrete shortcoming. Such examples give the strongest training signal.
4. Split the set: the training sample (train) and the held-out sample (at least 50+50 pairs), with train and held-out **disjoint** (not intersecting) by the original designs (source).
5. For every pair compute `usefulness_score` according to `dcm-dpo-construction §12` (it takes into account: the uniqueness of the pattern, the clarity of the signal, the ambiguity) only for the user-visible review priority; it does not choose chosen/rejected.
6. Write the ready pairs in the structured format for TrainBatchAsync.

**Guide:** the whole of `dcm-dpo-construction`.

---

### 5. TrainBatchAsync (ILearningMachinePair): continued training of both "legs" of the model

**Class and method:** `DesignConversionLearningMachinePair.TrainBatchAsync(TrainingBatch, TrainingDispatchPolicy)` (implements ILearningMachinePair<DesignConversionPersonal, DesignConversionGlobal>)

**Input parameters:** the package of DPO pairs for the current training batch.

**Step-by-step algorithm:**

1. Before the continued training starts, load the existing checkpoint of the units (CriticUnit, ImproverUnit) from the storage: **continue-training** from the current state, not a training from scratch.
2. The pair dispatches the DPO pairs by `TrainingDispatchPolicy`: tenant-scoped pairs go to the Personal leg; anonymised accepted signals after the privacy/schema/quarantine gates may go to the Global leg; some pairs the policy may direct to both legs.
3. For every DPO pair inside the chosen leg:
   a. Pass the chosen variant and the rejected variant through the current state of the unit (features + KNN memory).
   b. Compute the difference between the scores of chosen and rejected (reward margin).
   c. Update the feature weights and the KNN memory of the unit in the direction that increases the lead of chosen over rejected.
4. Check that the train and held-out samples remain **strictly separate**: the held-out data do not take part in the update of the weights.
5. When the batch is completed, save the updated pair/global/personal checkpoint metadata to the storage.
6. Return the metrics of the batch: reward margin, the change of accuracy on held-out, the number of processed pairs and the dispatch report.

**Guides:** `dcm-training §3–§6`.

---

### 6. Improvement loop: the loop of improvement in ImprovementLoopFlow/DesignConversionOrchestrator

**Class and method:** `ImprovementLoopFlow.ExecuteAsync` / `DesignConversionOrchestrator.RunAsync`

**Input parameters:** the original design (`designTree/sourceTree`), source metadata, expected design exports, the current html+css, `ComparisonEvidence`/comparison image refs of the current candidate, defects, tenant/tier context with `DesignTierPolicy { accuracyTarget, maxVisualLoops, maxCostPerUser, externalAiCalls = 0 }`, previous attempts, `candidateId`, `parentCandidateId`, `previousBestCandidateId`, `iterationIndex` and previous-best comparison.

**Step-by-step algorithm:**

1. `RuntimeRenderEvidenceService` creates the actual screenshots and DOM/layout/computed-style/asset artifacts of the current HTML/CSS by `viewportMetadata[]`.
2. `RuntimeVisualDiffService` compares the actual screenshots with the expected exports and builds `ComparisonEvidence { actualScreenshots, expectedExports, diffImages, domSnapshots, layoutBounds, computedStyles, assetReport, defects, rawAccuracy }`.
3. Call CriticUnit with the current html+css and `ComparisonEvidence` → get `QualityVerdict { accuracy, defects[] }`.
4. If `accuracy >= accuracyTarget` → stop with `stopReason = quality_threshold_met`; if the budget/cost/loop policy is exhausted → stop with a typed stop reason from `PolicyTrace`.
5. If `accuracy < accuracyTarget` AND the tier limits are not exhausted → call ImproverUnit with the current html+css, `ComparisonEvidence.defects[]`, candidate lineage and previous-best comparison → get a typed `ImproverOutput { improvedHtml, improvedCss, rationale, patchMetadata, changedRegions, candidateTrace, evidenceRefs }`.
6. Before the re-render perform the typed validation `ImproverOutput`: schema/html/css safety, changedRegions/evidenceRefs consistency, candidateTrace lineage, tier policy and render-sandbox compatibility. The learned Improver only proposes a candidate; the deterministic validators/gates accept, reject, quarantine or send a rollback.
7. Write `PolicyTrace` with the stop/continue decision, candidate lineage, cost/tier state and artifact refs; repeat from step 1 only for the accepted candidate.

**Fundamentally important:** Flow/Orchestrator owns the order of the calls, the number of iterations, the deterministic best-candidate selection and the stop conditions. The units (CriticUnit, ImproverUnit) do not know about the sequencing and do not take decisions about continuing, stopping, a rollback or the choice of the final candidate.

**Guide:** `dcm-training §2` (description of the flow level).

---

### 7. Sync Personal→Global (A-LM-08): anonymous synchronisation of generalised patterns

**Class and method:** `DesignConversionLearningMachinePair.SyncPersonalToGlobalAsync` / `PullGlobalToPersonalAsync`

**Step-by-step algorithm (Personal→Global):**

1. From the tenant's Personal model extract only **anonymised generalised signals**: patterns defect→successful-correction, averaged feature weights, aggregated statistics, without private designs, exact prompts, file paths, identifiers of the tenant.
2. Pass the anonymous signals to the Global aggregator.
3. Global joins the signals from all tenants, updates the common weights and the KNN memory of the global model.

**Step-by-step algorithm (Global→Personal, PullGlobalToPersonalAsync):**

1. Load the current Global checkpoint.
2. Introduce the generalised improvements from Global into the tenant's Personal model (continued training or merging of the weights).
3. Save the updated Personal checkpoint.

**What is synchronised:** generalised patterns defect→fix, aggregated feature weights, anonymous quality statistics.

**What is NOT synchronised:** private designs of the tenant, exact prompts, paths to the project files, any personal identifiers.

**Guide:** `dcm-training §7` (Personal/Global lifecycle, A-LM-08).

---

(For the §2/§3 code, the §4 status, the decomposition ST-1..ST-11, the tests, the governance and the matrices see the following completed sections of this plan.)


---

## Part A §2: where the logic sits (files and classes that will be created)

> The system is not implemented yet. The table below describes **new files** that are to be created. The paths are given relative to the root `llm_mvp_core/` unless stated otherwise; for cross-repo elements the ownership matrix §1.1 with the exact repo roots applies.

### Block 1: the core DesignConversionDomain (new subproject `NN.DesignConversionDomain/`)

| Component | New file (path) | Class | Key method | What it does |
|---|---|---|---|---|
| Checkpoint contract | `NN.DesignConversionDomain/Contracts/DesignConversionCheckpoint.cs` | `DesignConversionCheckpoint` | — (record) | The typed state of the model: KNN memory, feature weights, statistics; serialised into a checkpoint file |
| Manifest | `NN.DesignConversionDomain/Contracts/DesignConversionManifest.cs` | `DesignConversionManifest` | — (record) | Metadata of the checkpoint: version, accuracy, path to the file, hash; published through ModelServer |
| Critic unit | `NN.DesignConversionDomain/Units/CriticUnit.cs` | `CriticUnit : ILogicalUnit<CriticInput, QualityVerdict>` | `ExecuteAsync(LogicalUnitRequest<CriticInput>)` | Level 2: accepts html+css + render diff, returns `QualityVerdict { accuracy, defects[] }` |
| Improver unit | `NN.DesignConversionDomain/Units/ImproverUnit.cs` | `ImproverUnit : ILogicalUnit<ImproverInput, ImproverOutput>` | `ExecuteAsync(LogicalUnitRequest<ImproverInput>)` | Level 2: accepts html+css + evidence/defects/lineage, returns a typed proposal `ImproverOutput`; validation/gates accept or reject it |
| Common state | `NN.DesignConversionDomain/Training/DesignConversionSharedStore.cs` | `DesignConversionSharedStore` | `UpdateAsync`, `QueryKnnAsync` | The KNN bridge train↔inference: common for CriticUnit and ImproverUnit, updated at training |
| DPO dataset builder | `LocalTraining/DpoDatasetBuilder.cs` | `DpoDatasetBuilder` | `BuildAsync(source, outputPath)` | Forms the DPO pairs (chosen, rejected, quarantine) from `ComparisonEvidence`, LocalTeacher labels and `NegativeQualityValidator`; the sample is TranslationStructuredBatchBuilder |
| Teacher/eval provider | `LocalTrainingProject/Teacher/LocalTeacherEvidenceProvider.cs` | `LocalTeacherEvidenceProvider` | `LabelAsync(ComparisonEvidence)` | Local-training/eval-only provider: uses the deterministic render/diff evidence and `VisualAiJudgeProviderRegistry` only for labels/evidence; it is not runtime core model logic |
| Visual judge provider abstraction | `LocalTrainingProject/Teacher/IVisualAiJudgeProvider.cs`, `VisualAiJudgeProviderRegistry.cs`, `JudgeResponse.cs` | `IVisualAiJudgeProvider`, `VisualAiJudgeProviderRegistry`, `JudgeResponse` | `SelectProvider(...)`, `JudgeAsync(...)` | Provider selection/fallback/rate-limit/backoff/malformed-output handling, normalized `LabelingEvidence/JudgeResponse`, token/cost/budget/policy trace; runtime core `externalAiCalls=0` |
| Flow level 3 | `NN.DesignConversionDomain/Flows/ImprovementLoopFlow.cs` | `ImprovementLoopFlow : ILogicalFlow<DesignConversionInput>` | `ExecuteAsync(LogicalFlowRequest<DesignConversionInput>)` | Level 3: the iterative loop render/diff→CriticUnit→ImproverUnit; does not know the number of iterations from the external contract |
| Orchestrator level 4 | `NN.DesignConversionDomain/Orchestration/DesignConversionOrchestrator.cs` | `DesignConversionOrchestrator : ILogicalOrchestrator` | `RunAsync(LogicalOrchestratorRequest)` | Level 4: accepts the conversion task, manages the flow, the number of iterations, the stop conditions |
| Learning machine level 5 | `NN.DesignConversionDomain/DesignConversionLearningMachine.cs` | `DesignConversionLearningMachine : ILearningMachine<DesignConversionDomain>` | `TrainBatchAsync`, `EvaluateAsync`, `ExportAsync`, `ImportAsync`, `GetOrchestratorAsync`, `SaveCheckpointAsync`, `LoadCheckpointAsync` | Level 5: the full training lifecycle: batch, evaluation, checkpoint, export/import, return of the orchestrator |
| Pair Personal+Global | `NN.DesignConversionDomain/DesignConversionLearningMachinePair.cs` | `DesignConversionLearningMachinePair : ILearningMachinePair<DesignConversionPersonal, DesignConversionGlobal>` | `TrainBatchAsync`, `SyncPersonalToGlobalAsync`, `PullGlobalToPersonalAsync` | Level 1 pair: owns the training orchestration, dispatches the accepted DPO batches to the Personal/Global leg(s) by the policy; anonymous sync of the generalised patterns Personal→Global, the reverse download Global→Personal |

### Block 2: the EXE host (out-of-process server)

| Component | New file (path) | Class | Key method | What it does |
|---|---|---|---|---|
| EXE entry point | `NN.DesignConversionDomain.Host/Program.cs` | — (top-level) | `Main` | Starts the ASP.NET Minimal API; registers `ILearningMachine`, `ILogicalOrchestrator`, `IModelRepository`; wraps 25.ModelServer + 15.OrchestratorModel |

### Block 3: xiigen-flows FLOW-47 (repository `C:\Projects\xiigen-flows-dot-net-angular`)

| Component | New file (canonical path) | Class | Key method | What it does |
|---|---|---|---|---|
| Flow entrypoint | `C:\Projects\xiigen-flows-dot-net-angular\47.DesignConversionIntake\FlowHost.cs` | — (top-level) | `Main` | Flow host invoked by xiigen-platform: accepts a platform-validated envelope, passes it to the Application layer |
| Application layer | `C:\Projects\xiigen-flows-dot-net-angular\47.DesignConversionIntake\Application\ConversionService.cs` | `ConversionService` | `ConvertAsync` | Creates/reads the job, calls the EXE host through HTTP, returns a platform-safe status/result |
| Infrastructure layer | `C:\Projects\xiigen-flows-dot-net-angular\47.DesignConversionIntake\Infrastructure\DesignConversionCoreApiClient.cs` | `DesignConversionCoreApiClient` | `SendAsync` | HTTP client to the internal ASP.NET API of the EXE host (retry, timeout, X-Idempotency-Key, tenant/tier context) |
| Job/status storage | `C:\Projects\xiigen-flows-dot-net-angular\47.DesignConversionIntake\Infrastructure\JobStatusStore.cs` | `JobStatusStore` | `SaveAsync`, `GetAsync` | Owns the internal storage/status mapping `pending|running|completed|failed|quarantined|not_ready`; xiigen-platform publishes the public GET only as `queued|running|succeeded|failed|not_ready` |

### Block 4: LocalTrainingProject (runner and Desktop/Local UI)

| Component | New file (path) | Class | Key method | What it does |
|---|---|---|---|---|
| Runner | `NN.DesignConversionDomain.Runner/Program.cs` | — (top-level) | `Main` | Starts the batch training: loads the DPO dataset, calls `TrainBatchAsync`, writes a report (accuracy, loss, rows, promotionDecision) |
| Desktop/Local UI | `NN.DesignConversionDomain.Runner/TrainingDashboard.cs` | `TrainingDashboard` | `ShowAsync` | Shows the progress of the training: accuracy%, new patterns, number of rows, decision (by the pattern of TatoebaPilotLoopRunner) |

### Block 5: client integration (edits of existing files)

| Component | File (existing; an edit) | What changes |
|---|---|---|
| Figma plugin | `C:\Projects\FigmaToCode-design-gen\src\ui\components\ai-enhance\AIService.ts` | Add a `apiEndpoint` config for sending to the xiigen-platform public API; if `designImage` is present, send it together with html+css |
| Canva adapter | `C:\Projects\CanvaToCode\src\canva-adapter.ts` + `C:\Projects\CanvaToCode\src\app.tsx` | In `handleGenerateCSS`: add the sending of html+css+designImage to the xiigen-platform public API |

---

## Part A §3: quotes of the sample code (existing code; file:line; WHY/HOW)

> The system is not implemented yet. All quotes below are from **existing** domains and projects of the repository. The new code mirrors these patterns. Every entry is marked: **[SAMPLE from existing code]**.

---

### Block A: contracts of the levels ILogicalUnit / ILogicalFlow / ILogicalOrchestrator / ILearningMachine / ILearningMachinePair

**[SAMPLE from existing code]**
`00.Core/LogicalContracts.cs:97` — `interface ILogicalUnit<TInput, TOutput>`

- **WHY:** The contract of level 2 is an atomic trainable unit. It accepts `LogicalUnitRequest<TInput>`, returns `OperationResult<LogicalUnitResult<TOutput>>`. Exactly this contract must be implemented by CriticUnit and ImproverUnit: they are the smallest autonomous unit that learns and makes inferences.
- **HOW:** `CriticUnit : ILogicalUnit<CriticInput, QualityVerdict>` and `ImproverUnit : ILogicalUnit<ImproverInput, ImproverOutput>` implement `ExecuteAsync` of the same interface. The signature of the method, the type of the request and the type of the answer are identical.

---

**[SAMPLE from existing code]**
`00.Core/LogicalContracts.cs:166` — `interface ILogicalFlow<TInput>`

- **WHY:** The contract of level 3. A flow coordinates several units into a sequence; it is not trained itself, it only calls the units. The iterative loop Critic→Improver lives exactly here.
- **HOW:** `ImprovementLoopFlow : ILogicalFlow<DesignConversionInput>` implements `ExecuteAsync(LogicalFlowRequest<TInput>)` by the same contract. The number of iterations and the stop threshold are parameters of the request, not hardcoded in the units.

---

**[SAMPLE from existing code]**
`00.Core/LogicalContracts.cs:202` — `interface ILogicalOrchestrator`

- **WHY:** The contract of level 4. The orchestrator gets a high-level task and manages the flow. It is returned through `DesignConversionPair.GetOrchestratorAsync(tenantContext, policy)`: this is the entry point for the runtime.
- **HOW:** `DesignConversionOrchestrator : ILogicalOrchestrator` implements `RunAsync(LogicalOrchestratorRequest)`. The pair chooses the Personal/Global leg by the tenant policy and returns the corresponding orchestrator.

---

**[SAMPLE from existing code]**
`00.Core/LearningMachineContracts.cs:208` — `interface ILearningMachine<TDomain>`

- **WHY:** The contract of level 5 is the main trainable machine. It declares `TrainBatchAsync`, `EvaluateAsync`, `ExportAsync`, `ImportAsync`, `GetOrchestratorAsync`. The Train* methods exist only at this level (A-LM-02).
- **HOW:** `DesignConversionPersonal` and `DesignConversionGlobal` implement `ILearningMachine<DesignConversionDomain>`; `DesignConversionLearningMachinePair` owns the orchestration and the dispatch policy. No Train* leaks into a Flow or a Unit.

---

**[SAMPLE from existing code]**
`00.Core/LearningMachineContracts.cs:245` — `interface ILearningMachinePair<TPersonal, TGlobal>`

- **WHY:** The contract of the pair Personal+Global with an anonymous sync. It is necessary so that the common signal improves the global model without disclosing the private designs of the tenant.
- **HOW:** `DesignConversionLearningMachinePair` implements `TrainBatchAsync`, `SyncPersonalToGlobalAsync` and `PullGlobalToPersonalAsync` by this contract. The runner calls the pair; private designs do not get into the Global sync.

---

### Block B: the training lifecycle (reference: 27.TranslationDomain)

**[SAMPLE from existing code]**
`27.TranslationDomain/TranslationMachine.cs:45`, the method `TrainBatchAsync`

- **WHY:** The reference sample of an implementation of `TrainBatchAsync` for ILearningMachine. It accepts a batch of DPO (Direct Preference Optimization) pairs, iterates over the rows, calls the unit trainer, saves an intermediate checkpoint, returns the metrics (accuracy, rows, loss).
- **HOW:** `DesignConversionLearningMachinePair.TrainBatchAsync` repeats this structure at the level of the pair orchestration: iteration over the DPO pairs from `DpoDatasetBuilder`, dispatch to the Personal/Global leg(s) by `TrainingDispatchPolicy`, a call of `SharedStore.UpdateAsync` inside the chosen leg to update the KNN (K-Nearest Neighbours) memory, return of the metrics and the dispatch report in the same format.

---

**[SAMPLE from existing code]**
`27.TranslationDomain/TranslationMachine.cs:106`, the call `trainer.TrainOnExample`

- **WHY:** It shows how the batch trainer delegates the per-sample update of the state to the unit trainer. Every row of the batch is a separate call with chosen/rejected; the trainer updates the internal state.
- **HOW:** `DesignConversionLearningMachinePair` calls the leg-level training, and the chosen Personal/Global leg calls `SharedStore.UpdateAsync(chosen, rejected)` for every DPO pair without accumulating state in Flow/Unit.

---

**[SAMPLE from existing code]**
`27.TranslationDomain/TranslationTrainedUnits.cs:253`, the common KNN store (`_sharedStore`)

- **WHY:** "The bridge train↔inference": one object is shared between all units of the domain. It is updated at training, read at inference. This guarantees that Critic and Improver see the same current state.
- **HOW:** `DesignConversionSharedStore` is an analogous singleton. It is injected into `CriticUnit` and `ImproverUnit` through the constructor (Fabric First, Rule 2). It is updated in `TrainBatchAsync`; read in `ExecuteAsync` of both units.

---

**[SAMPLE from existing code]**
`27.TranslationDomain/TranslationUnitContracts.cs:166-177`, `TrainOnExample` + the comment about the shared state

- **WHY:** An explicit contract for the per-sample update of a unit. The comment explains that the update goes through the shared state and not through the fields of the unit: this preserves the thread-safety and the isolation.
- **HOW:** `CriticUnit` and `ImproverUnit` do not keep the trained state in the fields of the class. All the state is in `DesignConversionSharedStore`, passed at the creation.

---

**[SAMPLE from existing code]**
`27.TranslationDomain/TranslationStructuredBatchBuilder.cs`, the class `TranslationTrainReadyPair`

- **WHY:** A sample of the structure of a DPO pair for the batch builder: the fields `chosen`, `rejected`, `quarantine`, the metadata (source, reason, phrasing). Exactly this format is consumed by `TrainBatchAsync`.
- **HOW:** `DpoDatasetBuilder.BuildAsync` forms analogous records: `(chosen_html_css, rejected_html_css, quarantine_flag, defects[], teacher_verdict)`. The JSONL format is the same.

---

**[SAMPLE from existing code]**
`27.TranslationDomain/TranslationMachine.cs:384` — `SaveCheckpointAsync`
`27.TranslationDomain/TranslationMachine.cs:447` — `LoadCheckpointAsync`
`27.TranslationDomain/TranslationMachine.cs:197-212` — `ExportAsync`

- **WHY:** Three lifecycle methods: save the state to a file, load it from a file, export a manifest with metrics for ModelServer. Without them the model cannot be stopped and continued and cannot be shared with another tenant.
- **HOW:** `DesignConversionLearningMachine.SaveCheckpointAsync` serialises `DesignConversionCheckpoint` (KNN memory + weights) into the same format. `LoadCheckpointAsync` deserialises it and injects it into `SharedStore`. `ExportAsync` publishes `DesignConversionManifest` through `IModelRepository`.

---

**[SAMPLE from existing code]**
`27.TranslationDomain/TatoebaPilotLoopRunner.cs:189`, `LoadCheckpointAsync` in the runner
`27.TranslationDomain/TatoebaPilotLoopRunner.cs:658`, `SaveCheckpointAsync` in the runner

- **WHY:** The runner itself manages the checkpoint lifecycle: load before the first batch, save after every chunk, report the metrics (accuracy%, newPattern, seenTokens, promotionDecision). This is the template of LocalTrainingProject.
- **HOW:** `NN.DesignConversionDomain.Runner/Program.cs` repeats this structure: load → loop(train+save+report) → final_metrics. `TrainingDashboard.ShowAsync` displays the same fields.

---

### Block C: promotion of the weights through ModelServer

**[SAMPLE from existing code]**
`25.ModelServer/Contracts/IModelRepository.cs`, the methods `UploadAsync` / `LoadWeightsAsync`

- **WHY:** The publication of the weights through `IModelRepository` is the only approved path for the Global model (decision A-LM-07). Without it the weights are not discoverable for other tenants and do not pass the locator gate.
- **HOW:** `DesignConversionLearningMachine.ExportAsync` calls `IModelRepository.UploadAsync` with `DesignConversionManifest`. `LoadCheckpointAsync` calls `LoadWeightsAsync` at a start from the Global checkpoint.

---

**[SAMPLE from existing code]**
`25.ModelServer/Local/LocalModelRepository.cs`
`25.ModelServer/Remote/RemoteLogicalUnitProxy.cs`
`25.ModelServer/Remote/InMemoryRemoteUnitLocator.cs`

- **WHY:** Three components of the infrastructure: a local storage of the weights, a proxy for a remote unit, an in-memory locator. Together they implement `IRemoteUnitLocator`: a discovery mechanism without hardcoded addresses.
- **HOW:** The EXE host and ModelServer may use `InMemoryRemoteUnitLocator` / `IRemoteUnitLocator.LocateAsync` only for the discovery of remote units, for a fresh-load and for loading the weights inside core/ModelServer. The FLOW-47 intake from ST-2 calls the core only through `DesignConversionCoreApiClient.SendAsync` at the internal HTTP endpoint `POST /internal/design-conversion/evaluate`; xiigen-platform does not call the internal API directly.

---

**[SAMPLE from existing code]**
`42.ProjectWikiDomain/*ManifestPublisher.cs`, the pattern of publishing a manifest

- **WHY:** A sample of how a domain publishes a manifest with a checkpoint reference through ModelServer. The manifest contains the version, the accuracy, the path, the hash: enough for reproducibility and rollback.
- **HOW:** `DesignConversionLearningMachine.ExportAsync` follows the same structure: creates `DesignConversionManifest`, fills all fields, publishes through `IModelRepository.UploadAsync`.

---

### Block D: the host: the pattern of FLOW-38 (learning-loop receiver)

**[SAMPLE from existing code]**
`flows/FLOW-38-rag-quality-feedback/server/Xiigen.Flow.RagQualityFeedback.Api/Program.cs`

- **WHY:** "Learning-loop receiver" is the pattern of an API host for receiving feedback with the quality and starting the training. It uses `X-Idempotency-Key` and `If-Match` for deduplicate and conditional update. Exactly this pattern is needed by FLOW-47: accept html+css+designImage, pass it to the EXE, return the result.
- **HOW:** `C:\Projects\xiigen-flows-dot-net-angular\47.DesignConversionIntake\FlowHost.cs` copies the structure of FLOW-38: the same middleware, the same idempotency headers, the same Application/Infrastructure split. Only the business logic changes (conversion instead of RAG feedback), and the public product/API contract stays in xiigen-platform.

---

**[SAMPLE from existing code]**
`flows/FLOW-00-bundle-activation/server/Xiigen.Flow.BundleActivation.Api/Program.cs`

- **WHY:** A minimal Minimal API template for a new FLOW. It shows the mandatory registrations: `builder.Services`, `app.MapGet/MapPost`, `app.Run`.
- **HOW:** FLOW-47 starts from this template and adds the Application/Infrastructure layers on top.

---

**[SAMPLE from existing code]**
`flows/FLOW-31-design-intelligence-engine/...`: analysis of a Figma design
`flows/FLOW-41-canva-text-adapter/...`: Canva, including `ICanvaWriter`

- **WHY:** The neighbouring specialised flows: FLOW-31 works with design trees from Figma, FLOW-41 with Canva. Both show how domain-specific data (tree, image) are passed to the Application layer.
- **HOW:** FLOW-47 uses the same types of input data (designImage, designTree) and the same Application/Infrastructure structure that is seen in FLOW-31 and FLOW-41.

---

### Block E: client integration

**[SAMPLE from existing code]**
`FigmaToCode-design-gen/src/ui/components/ai-enhance/AIService.ts:228`: `fetch` with a configurable `apiEndpoint`

- **WHY:** The point of integration of the Figma plugin with the AI backend. It sends the conversion result to a configurable `apiEndpoint`. Exactly here the client must move to the public boundary of xiigen-platform and not address FLOW-47 directly: `POST {apiEndpoint}/conversion/submit`, then polling of the public `GET {apiEndpoint}/conversion/jobs/{jobId}`.
- **HOW:** Add/use `apiEndpoint` for the xiigen-platform public API. When the design-conversion mode is present, the Figma client forms the public payload `sourcePlatform=figma` with html/css, design/source tree, screenshots/exports, viewport metadata, tenant/user/tier, idempotency key and correlation/request id; sends `POST {apiEndpoint}/conversion/submit`, gets `{ jobId, statusUrl }` and reads the result/error only through `GET {apiEndpoint}/conversion/jobs/{jobId}`. FLOW-47 remains an internal orchestration/intake behind xiigen-platform.

---

**[SAMPLE from existing code]**
`FigmaToCode-design-gen/src/plugin/core/controller.ts`, the function `scanElements`

- **WHY:** A deterministic converter of the Figma tree into html+css. Exactly its output gets into AIService and further into our system. The context for understanding the public submit payload that xiigen-platform validates before the internal handover to FLOW-47.
- **HOW:** It does not change. Understanding the output of `scanElements` is needed for forming the public API request to xiigen-platform correctly (to know the structure of designTree, html, css).

---

**[SAMPLE from existing code]**
`CanvaToCode/src/canva-adapter.ts` and `src/app.tsx`, the function `handleGenerateCSS`

- **WHY:** The point of the CSS generation from a Canva design. The current implementation does something locally or through another API. Here the sending to the xiigen-platform public API must be added, not a direct call of FLOW-47.
- **HOW:** In `handleGenerateCSS` add a public API client for `POST {apiEndpoint}/conversion/submit` with the full payload: `sourcePlatform=canva`, source tree/export model, generated HTML+CSS/result, screenshots/exports, viewport metadata, tenant/user/tier, idempotency key and correlation/request id. The client gets `{ jobId, statusUrl }`, then polls `GET {apiEndpoint}/conversion/jobs/{jobId}` and uses the public result/error contract; FLOW-47 remains an internal intake/orchestration called only by xiigen-platform.

---

### Block F: the boundary of the types OperationResult<T>

> **Important for the joint EXE host - flows host:**
> The core (`NN.DesignConversionDomain`) uses `AgentInfrastructure.OperationResult<T>` (Rule 1, §OperationResult namespaces CLAUDE.md).
> FLOW-47 is a separate .NET project with its own answer types.
> At the joint EXE — FLOW-47 an explicit mapping is mandatory: `OperationResult<T>` → HTTP status + DTO.
> No `AgentInfrastructure.OperationResult<T>` must leak into the flows project.

---

(For the §4 status, the decomposition ST-1..ST-11, the tests, the governance and the matrices see the following completed sections of this plan.)
## Part A §4: status of the components

| Component | Symbol | What works today | What is a stub / absent |
|---|---|---|---|
| FigmaToCodePlugin | ⚠️ | The HTML/CSS converter works; local export | 🆕 Sending to the DCM server |
| CanvaToCodeApp | ⚠️ | The HTML/CSS converter works | 🆕 Sending to the DCM server |
| XiigenHostFlow47 | 🆕 | — | The new flow is not created |
| DesignConversionEXE | 🆕 | — | The out-of-process wrapper is not created |
| RuntimeRenderEvidenceService | 🆕 | — | The Playwright render of actual screenshots is not created |
| RuntimeVisualDiffService | 🆕 | — | Visual diff and `ComparisonEvidence` are not created |
| LocalTeacherEvidenceProvider | 🆕 | — | Eval/data-labeling/QA labeling, provider registry and external judge adapters are not created |
| IVisualAiJudgeProvider / VisualAiJudgeProviderRegistry | 🆕 | External Claude/OpenAI/Gemini APIs are available as potential providers | Abstraction/registry/fallback/rate-limit/malformed-output/cost trace are not created; the runtime core remains `externalAiCalls = 0` |
| SqlResultsDB | 🆕 | — | The schema and the migrations are not created |
| DesignConversionPair / Global / Personal | 🔶 | The contract is defined (after the sample of TranslationDomain) | There is no training, there are no weights |
| ILogicalOrchestrator / ILogicalFlow (DCM) | 🔶 | The interface exists (15.OrchestratorModel) | The DCM-specific implementation is a scaffold |
| CriticUnit / ImproverUnit | 🔶 | The ILogicalUnit contract is there | There are no weights; the inference logic is a stub |
| ModelServer25 | ✅ | The reference implementation A-LM-07 works | Requires the registration of the DCM units |
| LocalTrainingProject | 🆕 | — | The training project is not created |
| Reference 27.TranslationDomain | ✅ | A sample of the lifecycle: train/export/import/continue | Used as a sample, not touched |
| Reference 42.ProjectWikiDomain | ✅ | A sample of the Bootstrap ILogicalUnit (TD1) | Used as a sample, not touched |

---

## Stage 2/3: solution blocks ST-1..ST-6

### ST-1: integration of the clients (R-01, R-17; layer: clients)

- **What we do.** We add to FigmaToCodePlugin and CanvaToCodeApp the sending of the conversion result to the public xiigen-platform DCM endpoint. Every client remains thin: it generates HTML+CSS/result + original design/source tree + screenshots/exports + viewport metadata + tenant/user/tier metadata, adds idempotency/correlation, sends a POST to the apiEndpoint from the configuration and polls the public job API. There is no algorithmic or learned/model logic in the client: only packing, an HTTP call and the display of the public result; caller repos do not call the internal model API.

- **What happens.** The user presses "Improve in DCM" → the client collects the full payload `{ sourcePlatform, designTree/sourceTree, generatedHtml/html, generatedCss/css, generatedResult?, designScreenshots[], expectedDesignExports[], viewportMetadata[], tenantContext:{tenantId,userId,tier}, previousResult?, tierContext, idempotencyKey, correlationId/requestId }`, where `sourcePlatform = figma|canva|other`, `viewportMetadata[]` covers the sent screenshots/exports, and `tierContext` sets `designTier`, `maxVisualLoops`, `maxCostPerUser`, `accuracyTarget` and the runtime `externalAiCalls = 0` from `DesignTierPolicy` → `POST {apiEndpoint}/conversion/submit` to xiigen-platform → platform delegates to FLOW-47 → waits for `202 Accepted + { jobId, statusUrl, correlationId }` → polling `GET {apiEndpoint}/conversion/jobs/{jobId}` at xiigen-platform → shows the public job result contract `{ jobId, status, result?, error?, correlationId }`.

- **Figma caller obligation.** `C:\Projects\FigmaToCode-design-gen` must take `sourcePlatform=figma`, the Figma node/source tree from the plugin/controller scan, the generated HTML+CSS/result from the current converter output, the original Figma screenshots/exports, viewport metadata for every export, tenant/user/tier from the platform/session config, `idempotencyKey`, caller `correlationId/requestId`; send only to the xiigen-platform public API; poll only `statusUrl`; at `succeeded` render `improvedHtml` and `improvedCss`, comparison images/diff refs, quality metrics and defects; at `queued|running` show the progress; at `not_ready` show the honest untrained-state; at `failed` and HTTP errors show the platform error envelope `{ code, message, correlationId, details? }`.

- **Canva caller obligation.** `C:\Projects\CanvaToCode` must take `sourcePlatform=canva`, the Canva source tree/export model from the adapter/app state, the generated HTML+CSS/result from the Canva conversion output, the original Canva screenshots/exports, viewport metadata for every export, tenant/user/tier from the platform/session config, `idempotencyKey`, caller `correlationId/requestId`; send only to the xiigen-platform public API; poll only `statusUrl`; at `succeeded` render `improvedHtml` and `improvedCss`, comparison images/diff refs, quality metrics and defects; at `queued|running` show the progress; at `not_ready` show the honest untrained-state; at `failed` and HTTP errors show the platform error envelope `{ code, message, correlationId, details? }`.

- **Files (create / change):**
  - `C:\Projects\FigmaToCode-design-gen\src\ui\components\ai-enhance\AIService.ts`: add the method sendToDCM(payload), read apiEndpoint from plugin.config.json
  - `C:\Projects\CanvaToCode\src\api\dcmClient.ts`: a new file analogous to AIService; connect it to the export button
  - `C:\Projects\FigmaToCode-design-gen\plugin.config.json`: add the field dcmApiEndpoint

- **Algorithm (→ §1, steps):**
  1. The class DCMClient (TypeScript, both clients), the method `submitConversion({ sourcePlatform, designTree/sourceTree, generatedHtml/html, generatedCss/css, generatedResult?, designScreenshots[], expectedDesignExports[], viewportMetadata[], tenantContext, previousResult?, tierContext, idempotencyKey?, correlationId? })`.
  2. Collect the request body: `{ sourcePlatform = figma|canva|other, designTree/sourceTree, generatedHtml/html, generatedCss/css, generatedResult?, designScreenshots[], expectedDesignExports[], viewportMetadata[], tenantContext:{tenantId,userId,tier}, previousResult?, tierContext, idempotencyKey: existingOrUuid(), correlationId/requestId: existingOrUuid() }`.
  3. POST to `{apiEndpoint}/conversion/submit` with the headers `Content-Type: application/json`, `Authorization` / platform session, `X-Tenant-Id`, `X-User-Id`, `X-Idempotency-Key`, `X-Correlation-Id` or `X-Request-Id`, `If-Match`, `X-Design-Tier`, `X-Loop-Budget`.
  4. At `202` → save `jobId/statusUrl/correlationId`, start polling `GET {apiEndpoint}/conversion/jobs/{jobId}` every 3 sec until `status = queued | running | succeeded | failed | not_ready` or a timeout of 5 min; the caller does not call `POST /internal/design-conversion/evaluate` and does not know the FLOW-47/internal DTO.
  5. At `succeeded` → return the public result `{ improvedHtml, improvedCss, comparisonImages[], diffRefs[], qualityMetrics, defects[], artifactRefs? }` to the UI; apply the HTML+CSS preview/update, show side-by-side comparison/diff refs and the quality/defect summary.
  6. At `queued|running` → show progress/status; at `not_ready` → show "The model is still being trained" without a fictitious HTML; at `failed` or an HTTP error → show the platform error envelope `{ code, message, correlationId, details? }` and do not disclose the internal `OperationResult<T>`.

- **Sample code (→ §3):** The sample of the HTTP client is `FigmaToCode-design-gen/src/ui/components/ai-enhance/AIService.ts:228` (the existing `fetch` with a configurable `apiEndpoint`). Add the new DCM method next to the existing callAI* methods, but only for the public xiigen-platform endpoint.

- **UML/diagram (Check 18):** `DCM-UML-00 — Class ownership map`, `DCM-MMD-01 — API/client/platform boundary`, `DCM-MMD-02 — Client/platform thin boundary`.

- **Documentation/docs (Check 18):** DOC-02 rows `docs/api/dcm-conversion-submit.md`, `docs/integrations/FigmaToCode-design-gen-DCM.md`, `docs/integrations/CanvaToCode-DCM.md`; DOC-06 row `docs/discovery/dcm-platform-endpoint-location.md` for exact platform public endpoint/docs/test path discovery.

- **Code refs / discovery gate (Check 18):** Known exact refs from §3 Block E: `FigmaToCode-design-gen/src/ui/components/ai-enhance/AIService.ts:228`, `FigmaToCode-design-gen/src/plugin/core/controller.ts`, `CanvaToCode/src/canva-adapter.ts`, `CanvaToCode/src/app.tsx`. Exact xiigen-platform controller/minimal-API/routing/auth/OpenAPI/tests file paths are intentionally UNKNOWN until Check 17 discovery; ST-1 platform-facing implementation is blocked unless `docs/discovery/dcm-platform-endpoint-location.md` records `endpoint_file_path`, `routing_or_module_registration_path`, `auth_tenant_tier_middleware_path`, `api_docs_or_openapi_path`, and `tests_path`.

- **Gate B:** Two independent caller smoke sets, `FigmaToCodeDcmClientContractTests` and `CanvaToCodeDcmClientContractTests`, POST a correct body to the mock/stub xiigen-platform public API `POST /conversion/submit` → get `202 + { jobId, statusUrl, correlationId }`; polling `GET /conversion/jobs/{jobId}` returns `{ jobId, status, result?, error?, correlationId }`. Every set checks the mandatory fields `sourcePlatform`, `designTree/sourceTree`, generated `html/css/result`, `designScreenshots[]`, `expectedDesignExports[]`, `viewportMetadata[]`, `tenantContext { tenantId, userId, tier }`, `previousResult?`, `tierContext`, `idempotencyKey`, `correlationId/requestId`, auth/tier/idempotency/correlation headers. Every set checks consumption of `improvedHtml`, `improvedCss`, `comparisonImages[]`, `diffRefs[]`, `qualityMetrics`, `defects[]`, statuses `queued|running|succeeded|failed|not_ready`, platform error envelope, and proves the caller never calls internal model API.

- **Tests:**
  - Unit: Figma `DCMClient.submitConversion` with mock-fetch → check `sourcePlatform=figma`, Figma source tree, generated HTML+CSS/result, screenshots/exports, viewport metadata, tenant/user/tier, headers, `idempotencyKey`, `correlationId/requestId`.
  - Unit: Canva `DCMClient.submitConversion` with mock-fetch → check `sourcePlatform=canva`, Canva source tree/export model, generated HTML+CSS/result, screenshots/exports, viewport metadata, tenant/user/tier, headers, `idempotencyKey`, `correlationId/requestId`.
  - Integration smoke: FigmaToCode plugin + public API mock/stub → `202 + polling queued/running/succeeded` → UI renders `improvedHtml`, `improvedCss`, comparison images/diff refs, quality metrics and defects.
  - Integration smoke: CanvaToCode app + public API mock/stub → `202 + polling queued/running/succeeded` → UI renders `improvedHtml`, `improvedCss`, comparison images/diff refs, quality metrics and defects.
  - Error envelope: both clients show `{ code, message, correlationId, details? }` for `failed`/HTTP errors and do not surface internal `OperationResult<T>`.
  - Negative: apiEndpoint is empty → an understandable error in the UI, not a crash.
  - Honest-untrained: the public API returned `not_ready` → both clients show "The model is still being trained", not an empty screen and not a fictitious HTML.

---

### ST-2: FLOW-47 orchestration/intake (R-01, R-17; layer: xiigen-flows, .NET 10)

- **What we do.** We create a new FLOW-47 in the repository `C:\Projects\xiigen-flows-dot-net-angular` after the sample of FLOW-38. Public product/API surface for design-conversion intake belongs to `C:\Projects\xiigen-platform-dot-net-angular`; FLOW-47 is the invoked orchestration/intake implementation behind that boundary. The flow gets from xiigen-platform an already validated envelope, applies the tenant/tier policy, calls DesignConversionEXE through the internal HTTP/ASP.NET API, saves the state job/status and gives a platform-safe status mapping for the public `GET /conversion/jobs/{jobId}`. The callback model, `/conversion/request`, `/conversion/result` and `/api/v1/design-conversion` are legacy/non-canonical and are not used as the active path.

- **What happens.** XiigenPlatformPublicApi accepts the public `POST /conversion/submit` with `{ html, css, designTree/sourceTree, designScreenshots[], expectedDesignExports[], sourcePlatform = figma|canva|other, previousResult?, tierContext }` and the headers `X-Tenant-Id`, `X-Idempotency-Key`, `If-Match`, `X-Design-Tier`, `X-Loop-Budget`; authorises through the platform auth/tenant policy; delegates to XiigenHostFlow47 the normalized envelope `{ jobId, tenantId, idempotencyKey, designTier, loopBudget, caller, payload }`. XiigenHostFlow47 creates/reuses `jobId`; normalises `DesignTierPolicy { maxVisualLoops, maxCostPerUser, accuracyTarget, externalAiCalls = 0 }`; calls the internal HTTP/ASP.NET API DesignConversionEXE; saves `{ jobId, status, result?, comparisonEvidence?, error?, appliedTierPolicy }`; returns the current state to the platform layer for the public `GET /conversion/jobs/{jobId}`.

- **Files (create / change):**
  - `C:\Projects\xiigen-flows-dot-net-angular\47.DesignConversionIntake\DesignConversionIntake.csproj`: a new project
  - `C:\Projects\xiigen-flows-dot-net-angular\47.DesignConversionIntake\FlowHost.cs` — flow entrypoint invoked by platform
  - `C:\Projects\xiigen-flows-dot-net-angular\47.DesignConversionIntake\Application\ConversionService.cs` — orchestration + job lifecycle
  - `C:\Projects\xiigen-flows-dot-net-angular\47.DesignConversionIntake\Infrastructure\DesignConversionCoreApiClient.cs`: HTTP client to the internal ASP.NET API DesignConversionEXE
  - `C:\Projects\xiigen-flows-dot-net-angular\47.DesignConversionIntake\Infrastructure\JobStatusStore.cs` — storage/status mapping owner
  - `C:\Projects\xiigen-flows-dot-net-angular\47.DesignConversionIntake\DesignTierPolicy.cs` — Free/Paid/Pro runtime policy: max loops/cost/accuracy threshold, `externalAiCalls = 0`
  - `C:\Projects\xiigen-flows-dot-net-angular\47.DesignConversionIntake\appsettings.json` — CoreApiBaseUrl, DynamicEndpoint, tier policy defaults

- **Algorithm (→ §1, steps):**
  1. xiigen-platform registers the public route `POST /conversion/submit` and the public route `GET /conversion/jobs/{jobId}`; FlowHost accepts only a delegated platform envelope.
  2. xiigen-platform checks `X-Tenant-Id` (not empty), `X-Idempotency-Key` (UUID format), `If-Match` (conditional update), `X-Design-Tier`, `X-Loop-Budget`; FLOW-47 normalises `DesignTierPolicy` again and enforces max loops/cost/accuracy threshold by the tenant context, fixing the runtime `externalAiCalls = 0`.
  3. Create/reuse the job by the idempotency-key; return `202 Accepted + { jobId, statusUrl: "/conversion/jobs/{jobId}" }`.
  4. `DesignConversionCoreApiClient.SendAsync(request)`: internal HTTP `POST /internal/design-conversion/evaluate` to DesignConversionEXE with a timeout of 10 min and tenant/tier context.
  5. The result of the EXE is saved in the FLOW-47 job-store/SQL as `{ status, result, comparisonEvidence }`; the xiigen-platform public `GET /conversion/jobs/{jobId}` returns the caller-visible mapped `queued|running|succeeded|failed|not_ready`.

- **Sample code (→ §3):** The sample is xiigen-flows/38.*/FlowHost.cs (FLOW-38, an analogous MinimalAPI structure). `DesignConversionCoreApiClient.SendAsync` uses an ordinary typed HttpClient to the internal ASP.NET API.

- **UML/diagram (Check 18):** `DCM-UML-00 — Class ownership map`, `DCM-MMD-01 — API/client/platform boundary`, `DCM-MMD-02 — Client/platform thin boundary`.

- **Documentation/docs (Check 18):** DOC-02 row `docs/api/dcm-conversion-submit.md` for public submit/job schema and headers; DOC-06 row `docs/discovery/dcm-platform-endpoint-location.md`; Check 17 reference row for `C:\Projects\xiigen-flows-dot-net-angular` must be cited in the FLOW-47 executor packet.

- **Code refs / discovery gate (Check 18):** Known refs from §3 Block D: `flows/FLOW-38-rag-quality-feedback/server/Xiigen.Flow.RagQualityFeedback.Api/Program.cs`, `flows/FLOW-00-bundle-activation/server/Xiigen.Flow.BundleActivation.Api/Program.cs`, `flows/FLOW-31-design-intelligence-engine/...`, `flows/FLOW-41-canva-text-adapter/...`. Exact xiigen-platform public endpoint/controller/routing/auth/docs/tests paths remain blocked by `docs/discovery/dcm-platform-endpoint-location.md`; executor may not replace them with guessed `server/...` or broad “existing platform patterns”.

- **Gate B:** Integration test: xiigen-platform `POST /conversion/submit` → delegated FLOW-47 → the flow calls a mock of the internal API DesignConversionEXE → the EXE returns `QualityVerdict + ComparisonEvidence` JSON → xiigen-platform `GET /conversion/jobs/{jobId}` returns the caller-visible `{ jobId, status: "succeeded", result, comparisonEvidence, appliedTierPolicy, correlationId }`. A repeated POST with the same `X-Idempotency-Key` returns the same `jobId` without a repeated call of the core API; platform does not call internal model API directly.

- **Tests:**
  - Unit: `DesignConversionCoreApiClientTests` with a mock HttpMessageHandler → a correct JSON, timeout/retry, tenant/tier context.
  - Unit: `DesignTierPolicyTests` → Free/Paid/Pro max loops/cost/accuracy threshold are applied and not exceeded; runtime `externalAiCalls = 0` for all tiers.
  - Integration: the full route xiigen-platform `POST /conversion/submit` → delegated FLOW-47 → internal API EXE (mock) → xiigen-platform `GET /conversion/jobs/{jobId}`.
  - Negative: the internal API is unavailable → 503 with an understandable message; a timeout of the core API → 503.
  - Auth: without platform_admin → 403; without X-Tenant-Id → 400.

---

### ST-3: EXE + API of the domain (R-02, R-16; layer: the core llm_mvp_core)

- **What we do.** We create DesignConversionEXE: an out-of-process ASP.NET Minimal API host around 25.ModelServer and 15.OrchestratorModel. The EXE accepts the conversion task only from FLOW-47 through the internal HTTP/ASP.NET endpoint `POST /internal/design-conversion/evaluate`, runs it through Orchestrator → Flow → Trainable Units, returns the QualityVerdict as internal HTTP JSON. At the start, while there are no trained weights, it honestly returns not_ready. Public callers and xiigen-platform never call this endpoint directly.

- **What happens.** The EXE gets the HTTP JSON `DesignConversionInput` from FLOW-47 → DesignConversionOrchestrator.RunAsync(request) → ILogicalFlow<DesignConversionInput> → the runtime render/diff evidence service creates `ComparisonEvidence` → the trainable CriticUnit/ImproverUnit consume the current HTML/CSS + evidence → QualityVerdict { improvedHtml, accuracy, defects, status, comparisonEvidence }. If ModelServer says weights_missing → the status not_ready, no deterministic answer.

- **Files (create / change):**
  - 00.Core/DesignConversionContracts.cs — DesignConversionInput, QualityVerdict, DesignConversionStatus
  - 15.OrchestratorModel/Logical/DesignConversionOrchestrator.cs — facade/orchestrator exposed by core API
  - 15.OrchestratorModel/Logical/ImprovementLoopFlow.cs — runtime iterative loop invoked by orchestrator
  - DesignConversionEXE/Program.cs: ASP.NET Minimal API, DI, start
  - DesignConversionEXE/InternalDesignConversionApi.cs — endpoint `POST /internal/design-conversion/evaluate`
  - DesignConversionEXE/DesignConversionEXE.csproj

- **Algorithm (→ §1, steps):**
  1. Program.cs registers the internal endpoint `POST /internal/design-conversion/evaluate` and deserialises the body into `DesignConversionInput`.
  2. DI: IModelRepository (25.ModelServer), IRemoteUnitLocator, DesignConversionOrchestrator, ImprovementLoopFlow, DesignTierPolicy/LoopConfiguration.
  3. DesignConversionOrchestrator.RunAsync(input) calls `ImprovementLoopFlow.ExecuteAsync`:
     a. Load the weights of CriticUnit and ImproverUnit through IModelRepository.
     b. If weights_missing → return QualityVerdict { status = not_ready }, stop.
     c. RuntimeRenderEvidenceService.RenderAsync(input.html, input.css, input.viewportMetadata, input.expectedDesignExports, input.sourcePlatform, sandboxPolicy) → `RenderResult { actualScreenshots, domSnapshots, layoutBounds, computedStyles, assetReport, artifactRefs, status }`.
     d. RuntimeVisualDiffService.BuildEvidenceAsync(renderResult, input.expectedDesignExports, input.html, input.css, source metadata) → `ComparisonEvidence { actualScreenshots, expectedExports, diffImages, domSnapshots, layoutBounds, computedStyles, assetReport, defects }`.
     e. CriticUnit.ExecuteAsync(input + ComparisonEvidence) → CriticResult { accuracy, defects }.
     f. If accuracy >= threshold → return the current HTML.
     g. ImproverUnit.ExecuteAsync(input + ComparisonEvidence + critiqueResult) → ImprovedHtml.
     h. Return QualityVerdict { improvedHtml, accuracy, defects, status = completed, comparisonEvidence }.
  4. Return `QualityVerdict` as HTTP JSON with the code 200/4xx/5xx by `OperationResult`.

- **Sample code (→ §3):** Known exact core refs: `00.Core/LogicalContracts.cs:202` (`ILogicalOrchestrator`), `00.Core/LogicalContracts.cs:166` (`ILogicalFlow<TInput>`), `00.Core/LearningMachineContracts.cs:245` (`ILearningMachinePair<TPersonal,TGlobal>`), and §3 Block F `OperationResult<T>` boundary. `DesignConversionEXE/Program.cs` and `DesignConversionEXE/InternalDesignConversionApi.cs` are new target artifacts; any claim that an existing llm_mvp_core ASP.NET Minimal API host pattern is reused must cite exact existing file:line in the executor review packet before implementation relies on it.

- **UML/diagram (Check 18):** `DCM-UML-00 — Class ownership map`, `DCM-MMD-01 — API/client/platform boundary`, `DCM-MMD-03 — Render/judge/improvement loop`.

- **Documentation/docs (Check 18):** DOC-03 runbook row must cover internal HTTP API, fresh-load/not_ready behavior, and EXE startup path; DOC-04 contract rows must cover `OperationResult<T>` mapping, internal DTO schema, and `QualityVerdict`/`ComparisonEvidence` refs.

- **Code refs / discovery gate (Check 18):** Known exact refs are the §3 Block A core interface lines named above plus §3 Block F. Unknown/blocked: existing llm_mvp_core host/bootstrap file:line for Minimal API; if executor wants to reuse one, it must record exact file:line and extracted pattern in its ST-3 packet. Broad “existing .NET host patterns” is not sufficient evidence.

- **Gate B:** The internal API `POST /internal/design-conversion/evaluate` accepts DesignConversionInput → returns the QualityVerdict contract (the JSON is valid by the schema); ablation: without weights → status = not_ready (not a deterministic answer with a fictitious HTML).

- **Tests:**
  - Unit: DesignConversionOrchestrator + ImprovementLoopFlow with a mock repository without weights → not_ready.
  - Integration: EXE internal HTTP API with real DI dependencies (mock units) → a valid JSON.
  - Honest-untrained: without a checkpoint → the status not_ready, the field improvedHtml is empty; no regex/BM25/deterministic HTML.
  - Negative: an invalid HTTP JSON body → `OperationResult.Fail` + 400, without a crash of the process.

---

### ST-4: Runtime render-QA evidence (R-03; layer: runtime/eval evidence)

- **What we do.** We create `RuntimeRenderEvidenceService`: a Playwright .NET component inside the runtime domain of the EXE that takes an HTML/CSS candidate, builds a safe render document from them and renders it by `viewportMetadata[]` from the caller/job config and not by a hardcoded list. The result is a stable `RenderQaReport` / `RenderResult` with `actualScreenshots[]`, DOM/layout/computed-style/asset artifacts and the statuses of the render evidence for `ComparisonEvidence`. LocalTeacher may reuse these artifacts for eval/data-labeling but does not own the runtime gate.

- **What happens.** `RuntimeRenderEvidenceService.RenderAsync(html, css, viewportMetadata, expectedDesignExports, sourcePlatform, RenderSandboxPolicy)`:
  1. Validates `viewportMetadata[]`: every element contains `label` (`mobile|tablet|desktop|custom`), `width`, `height`, `deviceScaleFactor`/DPR and `orientation`; 360/768/1280/1920 may be the default profile, but only when the caller/job config has not explicitly passed a matrix.
  2. For every pair `sourcePlatform + viewport` chooses the matching `expectedDesignExport` through `ExpectedDesignExportResolver`; if the export is absent, the viewport gets the status `asset_resolution_failed`/`reference_missing` and is not substituted by another size.
  3. Builds a safe document: normalises the body fragment `html`, escapes/discards the forbidden outer tags (`script`, `iframe`, unsafe `base`, inline event handlers), creates `<html><head><meta charset="utf-8"><meta http-equiv="Content-Security-Policy" ...><style data-dcm-render-css>...</style></head><body>...</body></html>`.
  4. The CSS from the input `css` is applied only through a controlled `<style data-dcm-render-css>` or an equivalent Playwright `AddStyleTagAsync` after the sanitizer; the CSS is not concatenated as raw HTML before `SetContentAsync`.
  5. Applies `RenderSandboxPolicy`: network/file access blocked by default; only `data:` and allowlisted resolver refs are permitted; CSP/base URL, JS policy (`disabled` by default, `allowlisted` only by explicit job policy), font/image handling, max render timeout and deterministic locale/timezone are set.
  6. `AssetResolver` rewrites/resolves images, fonts and CSS `url(...)` only from the allowlist; writes `asset-report.json` with `{ allowed[], blocked[], missing[], rewritten[], policyVersion }`.
  7. Playwright starts an isolated browser context, sets the viewport `width/height/deviceScaleFactor/isMobile/orientation`, performs `SetContentAsync(safeDocument)` and waits for the deterministic `LoadState.DOMContentLoaded` + network idle policy without an external network.
  8. For every viewport saves `screenshot.png`, `dom.json`, `layout-bounds.json`, `computed-styles.json`, `asset-report.json`; every artifact gets `artifactId`, `path`, `hash`, `viewport`.
  9. Performs render diagnostics: nonblank pixel check, exact PNG dimensions (`width*DPR`, `height*DPR` or an agreed full-page policy), visible body bounds, CSS-effect sentinel check for the test CSS.
  10. Returns `RenderResult` / `RenderQaReport` with the status `succeeded | render_timeout | blank_render | asset_resolution_failed | render_failed`; failure statuses keep the diagnostic artifacts and route to quarantine and do not lose the evidence.

- **Files (create / change):**
  - DesignConversionDomain/Evidence/RuntimeRenderEvidenceService.cs — Playwright .NET, configured viewport matrix, safe document composition
  - DesignConversionDomain/Evidence/RenderResult.cs: the contract of the result
  - DesignConversionDomain/Evidence/RenderQaReport.cs: a stable render QA report
  - DesignConversionDomain/Evidence/RenderSandboxPolicy.cs: the ban on network/file by default, CSP/base URL, JS/font/image policy
  - DesignConversionDomain/Evidence/AssetResolver.cs — allowlisted asset resolver + `asset-report.json`
  - DesignConversionDomain/Evidence/ViewportMetadata.cs — `label`, `width`, `height`, `deviceScaleFactor`, `orientation`
  - DesignConversionDomain/Evidence/ExpectedDesignExportResolver.cs — mapping `sourcePlatform + viewport -> expectedDesignExport`
  - DesignConversionDomain/DesignConversionDomain.csproj: the dependency Microsoft.Playwright

- **Algorithm (→ §1, steps):**
  1. `RuntimeRenderEvidenceService.RenderAsync(RenderRequest request)` accepts `html`, `css`, `viewportMetadata[]`, `expectedDesignExports[]`, `sourcePlatform`, `candidateId`, `requestId`, `RenderSandboxPolicy`.
  2. `ViewportMatrixResolver.Resolve(request.viewportMetadata, tenantDefaults)` returns the matrix of viewports; the hardcoded `[360,768,1280,1920] height=900` is forbidden as the only source. The default profile must have labels/heights/DPR/orientation and be recorded in the job config.
  3. For every viewport call `ExpectedDesignExportResolver.Resolve(sourcePlatform, viewport, expectedDesignExports)`; the result is saved in `RenderViewportResult.expectedExportRef`.
  4. `SafeRenderDocumentBuilder.Build(html, css, sandboxPolicy)` creates the safe document: body fragment + controlled `<style data-dcm-render-css>` + CSP/meta/base URL; the forbidden script/file/network hooks are removed or blocked by the policy.
  5. `AssetResolver.ResolveAll(safeDocument, sandboxPolicy.AssetAllowlist)` rewrites the permitted asset refs, blocks external/file refs, records the missing refs and saves `asset-report.json`.
  6. Create a Playwright browser context with blocked routes for `http://`, `https://`, `file://`, `ftp://` by default; the allowlist opens only the explicitly permitted asset refs. JS is switched off by default or limited by an allowlisted policy.
  7. For every viewport: `SetViewportSizeAsync(width, height)` + DPR/device emulation → `SetContentAsync(safeDocument)` → screenshot → DOM snapshot → layout bounds → computed styles.
  8. Save the artifacts at stable paths: `artifacts/design-conversion/{requestId}/render/{candidateId}/{viewport.label}-{width}x{height}@{dpr}/screenshot.png`, `dom.json`, `layout-bounds.json`, `computed-styles.json`, `asset-report.json`; compute the SHA-256 hash of every file.
  9. Assemble `RenderQaReport { artifactId, status, viewportResults[], actualScreenshots[], expectedExports[], domSnapshots[], layoutBounds[], computedStyles[], assetReport, diagnostics, quarantineReason? }`.
  10. If timeout/blank/missing required asset/blocked required asset → the status `render_timeout | blank_render | asset_resolution_failed`, the diagnostic artifacts are kept, `QuarantineRouter` gets a record; downstream ST-5/ST-7/ST-8 see the quarantine reason and the artifact refs.

- **Evidence contracts.**
  - `RenderArtifactRef { artifactId, path, hash, viewport, kind }`.
  - `RenderViewportMetadata { label, width, height, deviceScaleFactor, orientation }`.
  - `RenderViewportResult { viewport, status, actualScreenshot, expectedDesignExport, diffInputReady, domJson, layoutBoundsJson, computedStylesJson, assetReportJson, diagnostics }`.
  - `RenderResult` and `RenderQaReport` include `artifactId`, `path`, `hash`, `viewport`, `actualScreenshots`, `expectedExports`, `diffImages?`, `dom.json`, `layout-bounds.json`, `computed-styles.json`, `asset-report.json`.
  - `ComparisonEvidence` accepts these references further as stable evidence, so that the visual judge, SQL and DPO do not reconstruct the render facts from the file system.

- **Sample code (→ §3):** External API reference: Microsoft.Playwright .NET `SetContentAsync`, `ScreenshotAsync`, `AddStyleTagAsync`, and route interception. No exact existing repo file:line for a Playwright wrapper is known in this plan; if executor discovers an analogous service such as `43.LearningLocalWikiData`, it must cite exact file:line before using it as an implementation pattern.

- **UML/diagram (Check 18):** `DCM-UML-00 — Class ownership map`, `DCM-MMD-03 — Render/judge/improvement loop`.

- **Documentation/docs (Check 18):** DOC-03 row `docs/runbooks/dcm-render-qa-RUNBOOK.md`; DOC-04 rows `docs/contracts/dcm-artifact-references.md` and `docs/contracts/dcm-storage-lifecycle.md` for artifact path/hash/status/lifecycle.

- **Code refs / discovery gate (Check 18):** Exact existing file:line refs are not known for Playwright render infrastructure. ST-4 implementation must use the new target artifacts listed above or record a discovery note with exact existing wrapper file:line; implementation is blocked from citing “analogous service exists” without that exact ref.

- **Gate B:** `RuntimeRenderEvidenceService.RenderAsync(RenderRequest)` creates artifacts for every `viewportMetadata[]`; `ComparisonEvidence.actualScreenshots`, `expectedExports`, `domSnapshots`, `layoutBounds`, `computedStyles`, `assetReport` contain `artifactId/path/hash/viewport`; the CSS visual sentinel proves that a change of the CSS changes the screenshot/computed style; network/file assets are blocked by the default sandbox policy; blank/timeout/asset failures keep the diagnostics and go to quarantine.

- **Tests:**
  - Unit: mock Playwright (through the IPage abstraction) → `RenderResult.ViewportResults.Count == viewportMetadata.Length`; labels/heights/DPR/orientation are saved.
  - Unit: `SafeRenderDocumentBuilderTests` → the input `html` and `css` are assembled into a safe document; the CSS is in a controlled `<style data-dcm-render-css>`; raw `</style><script>`/inline handlers/file URLs are not executed.
  - Unit: `ExpectedDesignExportResolverTests` → `sourcePlatform + viewport` chooses the right expected export; a missing export gives `reference_missing`/`asset_resolution_failed`.
  - Integration: a real Chromium headless + a simple HTML/CSS → PNG for mobile/tablet/desktop, exact dimensions, nonblank pixels, DOM/layout/computed-style artifacts and SHA-256 hashes.
  - CSS verification: one and the same HTML with two CSS variants changes the computed style and the screenshot hash.
  - Negative sandbox: external `https://...`, `file://...`, CSS `url(file://...)` and a non-allowlisted font/image are blocked; `asset-report.json` contains blocked/missing entries.
  - Negative failure routing: blank body → `blank_render`; an artificial timeout → `render_timeout`; missing required asset → `asset_resolution_failed`; all three cases write diagnostics and a quarantine record.
  - Regression: the diff input artifacts (`actualScreenshots`, `expectedExports`, `dom.json`, `layout-bounds.json`, `computed-styles.json`, `asset-report.json`) are available to the downstream ST-5/ST-7/ST-8 without a local re-scanning of the folder.
  - Performance: the configured viewport matrix is rendered within `RenderSandboxPolicy.MaxRenderTimeout`; a timeout keeps the partial artifacts.

---

### ST-5: Runtime visual diff + LocalTeacher eval labeling (R-04, R-18; layer: runtime/eval)

- **What we do.** We create `RuntimeVisualDiffService`, which deterministically compares the actual screenshots from ST-4 with `expectedDesignExports[]` and builds `ComparisonEvidence { actualScreenshots, expectedExports, diffImages, domSnapshots, layoutBounds, computedStyles, assetReport, defects }`. A separate `LocalTeacherEvidenceProvider` may, in local-training/QA, call an external visual AI judge through `VisualAiJudgeProviderRegistry` and `IVisualAiJudgeProvider` for evidence/labeling, but this call is not a runtime gate, does not replace the deterministic diff and does not change the runtime invariant `externalAiCalls = 0`.

- **What happens.** `RuntimeVisualDiffService.BuildEvidenceAsync(RenderResult actual, ExpectedDesignExports expected, html, css, sourceTreeMetadata)` gets `actualScreenshots[]`, `expectedDesignExports[]`, `dom.json`, `layout-bounds.json`, `computed-styles.json`, `asset-report.json`, HTML/CSS and source metadata (`designTree/sourceTree`, `sourcePlatform`):
  1. Pixel-diff for every configured viewport → `diffImages[]`, `rawAccuracy`, preliminary `defects[]`.
  2. Assemble `ComparisonEvidence { artifactId, actualScreenshots, expectedExports, diffImages, domSnapshots, layoutBounds, computedStyles, assetReport, defects, rawAccuracy, sourcePlatform, sourceStructureTreeJson }`.
  3. Pass `ComparisonEvidence` to CriticUnit/ImproverUnit and save it in SQL; the DB persistence keeps the stable artifact refs/hashes and not only the PNG paths.
  4. In the local-training/QA `LocalTeacherEvidenceProvider.LabelAsync(ComparisonEvidence)`, if budget/approvalRef is present, it calls `VisualAiJudgeProviderRegistry`, which chooses an available provider (`Claude`, `OpenAI`, `Gemini`, `available`) by the policy, the budget and the tenant/tier constraints, then adds only the evidence-only labels `chosen/rejected/quarantine`.
  5. Normalise the provider output into `LabelingEvidence/JudgeResponse { score, accuracy, defects:[{message,severity,viewport,sourcePlatform/platform,evidenceRefs}], confidence, label, rawProviderResponseRef, providerMetadata, costTrace }`, where `rawProviderResponseRef` points to a redacted artifact, and `providerMetadata/costTrace` contain the provider name/model, tokens/images, latency, retry count, estimated/actual cost, budgetBefore/budgetAfter and policy decision.
  6. If the provider returned a malformed JSON/schema mismatch, a low confidence, rate-limit/429, timeout or cost-over-budget, the registry writes `PolicyTraceWriter.Record(...)` with the stop/fallback reason, applies the bounded backoff/fallback order and, when the fallback is exhausted, returns quarantine/diagnostic labeling evidence without a runtime error.

- **Files (create / change):**
  - DesignConversionDomain/Evidence/RuntimeVisualDiffService.cs
  - DesignConversionDomain/Evidence/ComparisonEvidence.cs
  - LocalTrainingProject/Teacher/LocalTeacherEvidenceProvider.cs
  - LocalTrainingProject/Teacher/IVisualAiJudgeProvider.cs: provider abstraction for Claude/OpenAI/Gemini/available providers
  - LocalTrainingProject/Teacher/VisualAiJudgeProviderRegistry.cs: the choice of the provider, fallback order, rate-limit/backoff, malformed-output handling, cost/budget/policy trace
  - LocalTrainingProject/Teacher/VisualAiJudgeHttpProviderClient.cs: HTTP client to the external AI, only local/eval, implements `IVisualAiJudgeProvider`
  - LocalTrainingProject/Teacher/JudgeResponse.cs: normalised output contract (`score`/`accuracy`, typed defects, confidence, label, raw provider ref, provider metadata/cost trace)
  - LocalTrainingProject/appsettings.json — ConfidenceThreshold, ExternalJudgeBudget, approvalRef policy

- **Algorithm (→ §1, steps):**
  1. PixelDiffCalculator.Compare(actualPng, expectedPng) → pixelScore + diffImage.
  2. Average over the configured viewport matrix → rawAccuracy; collect the defects from the diff clusters.
  3. Return `ComparisonEvidence` independently of the external AI.
  4. LocalTeacherEvidenceProvider checks `approvalRef`, LocalTeacher/QA context, privacy redaction and the external-judge budget; when `approvalRef` is absent or budget=0 it returns `externalAiCalls=0`, `judgeSkippedReason`, and does not call the providers.
  5. VisualAiJudgeProviderRegistry.SelectProvider(policy, budget, approvalRef) chooses the primary provider and the fallback order: Claude → OpenAI → Gemini → available providers, if the policy does not override the order for tenant/tier.
  6. The provider gets `JudgeRequest{comparisonEvidenceRef, actualScreenshots[], expectedExports[], diffImages[], domSnapshots[], layoutBounds[], computedStyles[], assetReport, html, css, sourcePlatform/platform, viewportMetadata[], approvalRef, tierBudget, privacyRedactionTrace}`.
  7. The provider returns a raw response; the registry validates JSON/schema and normalises it into `JudgeResponse { score, accuracy, defects:[{message,severity,viewport,sourcePlatform/platform,evidenceRefs}], confidence, label, rawProviderResponseRef, providerMetadata, costTrace }`.
  8. Rate-limit/429/timeout uses a bounded exponential backoff; after the retries are exhausted the registry goes over to the next provider and writes the fallback reason into `PolicyTraceWriter`.
  9. Malformed output, an unknown severity/label, empty evidenceRefs or a confidence below the threshold turn the provider result into the quarantine/diagnostic label; the downstream DPO may use this only as diagnostic evidence, not as a chosen/rejected authority.
  10. Add the judge response as evidence-only labeling metadata; the runtime gate remains the deterministic render/diff + the trained Critic/Improver, and the runtime core loop fixes `externalAiCalls=0`.

- **Sample code (→ §3):** `IVisualAiJudgeProvider` + provider implementations after the sample of the existing HTTP client to the external AI (if there is one in the project); otherwise HttpClient + JsonSerializer. The registry owns the selection/fallback/cost trace; the provider implementation does not take runtime decisions.

- **UML/diagram (Check 18):** `DCM-UML-00 — Class ownership map`, `DCM-MMD-03 — Render/judge/improvement loop`.

- **Documentation/docs (Check 18):** DOC-03 row `docs/runbooks/dcm-visual-ai-judge-RUNBOOK.md`; DOC-04 row `docs/contracts/dcm-artifact-references.md`; DOC-02/API docs must mention that runtime public result uses `comparisonImages[]`, `diffRefs[]`, `qualityMetrics`, and `defects[]` from deterministic evidence.

- **Code refs / discovery gate (Check 18):** Exact existing HTTP-AI-client file:line is not known in this plan. Executor may implement the listed new `LocalTrainingProject/Teacher/*` artifacts directly; if it reuses an existing HTTP client, the ST-5 packet must cite exact file:line and prove provider code stays LocalTeacher/QA evidence-only, not runtime gate authority.

- **Gate B:** `ComparisonEvidence` contains `artifactId`, `actualScreenshots`, `expectedExports`, `diffImages`, `domSnapshots`, `layoutBounds`, `computedStyles`, `assetReport`, `defects`, numeric `rawAccuracy` and source metadata; every artifact has `path/hash/viewport`. Critic/Improver get exactly this evidence. The visual AI gets the same fields only in the LocalTeacher/QA path; at budget = 0 or without approvalRef → 0 external calls and the runtime works by the deterministic evidence anyway. `LabelingEvidence/JudgeResponse` must contain `score`/`accuracy`, `defects[] { message, severity, viewport, sourcePlatform/platform, evidenceRefs }`, `confidence`, `label`, `rawProviderResponseRef`, `providerMetadata`, `costTrace`; `PolicyTraceWriter` must fix the provider selection, fallback/backoff, malformed-output/quarantine, cost-budget decision, stop reason and the runtime `externalAiCalls=0`.

- **Tests:**
  - Unit: mock PixelDiff + mock `IVisualAiJudgeProvider`/registry → the correct branching logic by the threshold, the approvalRef and the budget.
  - Integration: a real pixel-diff on two identical PNG → accuracy approximately 1.0.
  - Negative: the reference screenshot is unavailable → ComparisonResult { status = reference_missing }.
  - Artifact contract: `ComparisonEvidenceArtifactTests` checks the presence of `dom.json`, `layout-bounds.json`, `computed-styles.json`, `asset-report.json`, `path/hash/viewport` and the correspondence of the viewport to the expected export.
  - Budget gate: budget = 0 + rawAccuracy < threshold → only pixel-diff, 0 external calls.
  - Provider contract: `VisualAiJudgeProviderContractTests` checks `IVisualAiJudgeProvider` and the normalisation of `JudgeResponse/LabelingEvidence`: `score`/`accuracy`, typed `defects[]`, `confidence`, `label`, `rawProviderResponseRef`, `providerMetadata`, `costTrace`.
  - Fallback/rate-limit: `VisualAiJudgeFallbackRateLimitTests` imitates 429/timeout at the primary provider, checks the bounded backoff, the fallback order Claude/OpenAI/Gemini/available and the `PolicyTraceWriter` reason.
  - Malformed output: `VisualAiJudgeMalformedOutputTests` submits an invalid JSON/schema mismatch/unknown severity/empty evidenceRefs and expects the quarantine/diagnostic label without a runtime gate failure.
  - Cost trace: `ExternalJudgeCostBudgetTraceTests` checks token/image/latency/retry/cost accounting, budgetBefore/budgetAfter, provider policy decision and the refusal of the provider call at budget=0/approvalRef missing.
  - Stop reason: `PolicyTraceWriterStopReasonTests` checks the stop reasons `budget_exhausted`, `approval_missing`, `rate_limited_fallback_exhausted`, `malformed_output_quarantined`, `confidence_below_threshold`, `runtime_external_ai_forbidden`.

---

### ST-6: the improvement loop (R-05; layer: Flow)

- **What we do.** We create ImprovementLoopFlow: an ILogicalFlow<DesignConversionInput> that implements the full candidate loop: render/diff evidence → Critic → typed ImproverOutput proposal → deterministic validation/gates → render/diff of the next candidate → best-candidate selection. `DesignTierPolicy` from ST-1/ST-2 sets `accuracyTarget`, `maxVisualLoops`, `maxCostPerUser`, stop conditions and fixes `externalAiCalls = 0` for the runtime. The loop stops only by a typed stop reason recorded in `PolicyTrace` together with the candidate lineage. Before the training the units honestly return not_ready: the loop makes no deterministic substitutions and does not call the external visual AI.

- **What happens.** ImprovementLoopFlow.ExecuteAsync(request): load `LoopConfiguration` from `DesignTierPolicy`, create the initial candidate `candidateId = C0`, `parentCandidateId = null`, `previousBestCandidateId = null`, `iterationIndex = 0`, and perform the iterations 0..maxVisualLoops:
  1. The loop input/state at every iteration contains `currentHtml`, `currentCss`, `designTree/sourceTree`, `sourceMetadata`, `expectedDesignExports[]`, `viewportMetadata[]`, current `ComparisonEvidence`/comparison image refs, defects, tier policy, previous attempts, `candidateId`, `parentCandidateId`, `previousBestCandidateId`, `iterationIndex` and previous-best comparison.
  2. `RuntimeRenderEvidenceService.RenderAsync(currentHtml, currentCss, request.Input.ViewportMetadata, expectedDesignExports, sourcePlatform, sandboxPolicy)` → `RenderResult` with screenshots + DOM/layout/computed-style/asset artifacts. A render failure (`render_timeout|blank_render|asset_resolution_failed|render_failed`) creates a persisted attempt and stop/route `render_failed` or `quarantined`.
  3. `RuntimeVisualDiffService.BuildEvidenceAsync(renderResult, expectedDesignExports, currentHtml, currentCss, sourceMetadata)` → `ComparisonEvidence { actualScreenshots, expectedExports, diffImages, domSnapshots, layoutBounds, computedStyles, assetReport, defects, rawAccuracy, sourceMetadata }`.
  4. `CriticUnit.ExecuteAsync(currentHtml, currentCss, ComparisonEvidence)` → `CriticResult { accuracy, defects, status, evidenceRefs }`. If `status = not_ready`, return an honest `not_ready` without a deterministic HTML fallback.
  5. Save the attempt in `ConversionResults`: HTML/CSS, render/diff refs, defects, quality metrics, candidate lineage, tier/cost state, verdict marker `candidate|chosen|rejected|regressed|quarantined`, stop/continue decision and `PolicyTrace` row.
  6. If `accuracy >= accuracyTarget` and the regression gates are clean → choose the current candidate, `stopReason = quality_threshold_met`, return the result contract.
  7. If the loop/cost budget is exhausted → choose the deterministic previous best, `stopReason = max_loops_reached` or `max_cost_reached`, return the result contract.
  8. If there is no improvement relative to `previousBestCandidateId` after the configured patience/min-delta → `stopReason = no_improvement`, choose the previous best.
  9. If it is necessary to continue, call `ImproverUnit.ExecuteAsync(ImproverInput)` with current HTML/CSS, source tree/source metadata, `ComparisonEvidence`, defects, tier policy, previous attempts, current/parent/previous-best ids, iteration index and previous-best comparison.
  10. `ImproverUnit` returns a typed `ImproverOutput { improvedHtml, improvedCss, rationale, patchMetadata, changedRegions, candidateTrace, evidenceRefs }`. The learned Improver only proposes a candidate; the deterministic validators/gates check the schema, HTML/CSS safety, render sandbox compatibility, changedRegions/evidenceRefs consistency, candidateTrace lineage and tier policy before the re-render.
  11. If the typed validation fails → rejected/quarantined persisted attempt, `stopReason = quarantined` for unsafe/malformed cases or a continuation with another candidate only if the policy permits it.
  12. For a valid proposal create a child candidate: a new `candidateId`, `parentCandidateId = current candidateId`, `previousBestCandidateId = best candidate id`, `iterationIndex + 1`; then the next loop starts again with the render of the actual screenshots and the diff.
  13. After the re-render the deterministic best-candidate selector compares the candidate with the previous best. The candidate is accepted as the best only if the accuracy is above the configured min-delta, the weighted defects are lower, there are no severity/regression gate failures and the render artifacts are valid. In case of equality the order is stable: higher accuracy → lower weighted defect score → fewer regressions → lower cost → earlier candidate id.
  14. If the new candidate regresses, save it as `regressed/rejected`, set `stopReason = regression_detected`, perform a rollback to the previous best (`stopReason = rollback_to_previous_best`, `rollbackApplied = true`) or quarantine if the previous best is invalid.

- **Files (create / change):**
  - 15.OrchestratorModel/Logical/ImprovementLoopFlow.cs: implements ILogicalFlow<DesignConversionInput>
  - 15.OrchestratorModel/Logical/LoopConfiguration.cs: MaxVisualLoops, AccuracyTarget, MaxCostPerUser, Budget; the runtime core fixes `externalAiCalls = 0`, and the budget of the external AI calls refers only to the LocalTeacher/QA evidence-labeling path, not to the runtime core authority
  - 15.OrchestratorModel/Logical/DesignTierPolicy.cs — Free/Paid/Pro policy resolved from tenant context
  - 00.Core/DesignConversionContracts.cs: add `ImprovementLoopResult`, `ImproverInput`, `ImproverOutput`, `ImprovementStopReason`, `CandidateTrace`, `BestCandidateDecision`

- **Contracts of ST-6:**
  - `ImproverOutput { improvedHtml, improvedCss, rationale, patchMetadata, changedRegions, candidateTrace, evidenceRefs }`.
  - `ImprovementStopReason = quality_threshold_met | max_loops_reached | max_cost_reached | no_improvement | regression_detected | rollback_to_previous_best | quarantined | render_failed | manual_or_architect_approval_required`.
  - `PolicyTrace` must keep for every stop/continue/rollback/quarantine decision: `stopReason`, `candidateId`, `parentCandidateId`, `previousBestCandidateId`, `iterationIndex`, accuracy/defect deltas, regression gate result, tier/cost state and artifact/evidence refs.
  - `ImprovementLoopResult { finalHtml, finalCss, chosenCandidateId, screenshotRefs, diffRefs, qualityMetrics, defects, lineage, stopReason, rollbackApplied, comparisonEvidenceRef, policyTraceRef }`.
  - The best candidate is chosen only by the deterministic selector by the accuracy/defect/regression gates; Improver/Critic do not choose the final result and do not take rollback decisions.

- **Algorithm (→ §1, steps):**
  1. ImprovementLoopFlow : ILogicalFlow<DesignConversionInput>, the method ExecuteAsync(LogicalFlowRequest<DesignConversionInput>).
  2. Load LoopConfiguration from `DesignTierPolicy` in DI: MaxVisualLoops, AccuracyTarget, MaxCostPerUser; the runtime core fixes `externalAiCalls = 0`, and the budget of the external AI calls refers only to the LocalTeacher/QA evidence-labeling path, not to the runtime core authority.
  3. Create the initial candidate and `CandidateTrace` from the request input; currentHtml/currentCss = initial HTML/CSS.
  4. For every iteration build the render/diff evidence, call Critic, save the attempt, update the previous-best comparison and `PolicyTrace`.
  5. If a stop condition was triggered, set one of the typed stop reasons and choose the final candidate through the deterministic best-candidate selector.
  6. If an improvement is needed, call ImproverUnit with the full `ImproverInput`; check the typed `ImproverOutput` before the re-render; an invalid output does not get into the render as an accepted candidate.
  7. An accepted proposal becomes a child candidate; a rejected/regressed/quarantined proposal is also saved for DB/DPO as negative evidence.
  8. Return `ImprovementLoopResult` with the final HTML+CSS, chosen candidate id, screenshot/diff refs, quality metrics, defects, full lineage, stopReason and `rollbackApplied`.

- **Sample code (→ §3):** Known exact refs: `00.Core/LogicalContracts.cs:166` (`ILogicalFlow<TInput>`), `00.Core/LogicalContracts.cs:97` (`ILogicalUnit<TInput,TOutput>`), `00.Core/LogicalContracts.cs:202` (`ILogicalOrchestrator`). `42.ProjectWikiDomain/ProjectWikiOrchestrationFlow.cs` and any 15.OrchestratorModel retry-flow are pattern candidates only after executor records exact file:line in the ST-6 packet.

- **UML/diagram (Check 18):** `DCM-UML-00 — Class ownership map`, `DCM-MMD-03 — Render/judge/improvement loop`.

- **Documentation/docs (Check 18):** DOC-02 row `docs/api/dcm-conversion-submit.md` for public result/status mapping; DOC-03 render/visual-evidence runbooks for loop evidence; DOC-04 `docs/contracts/dcm-db-rows.md` and `docs/contracts/dcm-artifact-references.md` for persisted attempts and evidence refs.

- **Code refs / discovery gate (Check 18):** Exact known refs are the core contracts above. Unknown/blocked: concrete existing retry-flow/orchestration example lines; implementation cannot rely on “analog in 15.OrchestratorModel” unless exact file:line and extracted behavior are recorded first.

- **Gate B:**
  - E2E: a bad HTML + trained weights → after the loop accuracy >= 0.8 and the result contract contains the final HTML+CSS, chosen candidate id, screenshot/diff refs, quality metrics, defects, lineage, stopReason and the rollback flag.
  - Honest-untrained: without weights → status = not_ready already at the first iteration; no deterministic HTML output (ablation: the output HTML is not equal to the input one and is not a hardcoded sample).
  - Tier policy: Free/Paid/Pro requests get different LoopConfigurations; the test proves that `maxVisualLoops`, `maxCostPerUser`, `accuracyTarget` are not exceeded, runtime `externalAiCalls = 0`, and everything is recorded in PolicyTrace.
  - Persistence: all attempts, including rejected/regressed/quarantined candidates, are saved with the candidate lineage and are read by the ST-8/DPO builder without external guesses.
  - Stop/rollback: every stop reason from `ImprovementStopReason` is recorded in `PolicyTrace` together with the candidate lineage; a regression rollback returns the previous best and not the last candidate.

- **Tests:**
  - Unit: `ImprovementLoopOnePassSuccessTests` → mock CriticUnit(accuracy >= target) gives a one-pass success, `stopReason = quality_threshold_met`, C0 is chosen.
  - Unit: `ImprovementLoopMultiPassImprovementTests` → mock CriticUnit + mock ImproverUnit give several child candidates, the final chosen candidate has the best accuracy/defect score and the lineage C0→C1→C2.
  - Unit: `ImproverOutputContractValidationTests` → invalid/malformed `ImproverOutput`, missing `changedRegions`, broken `candidateTrace` or evidenceRefs are rejected before the re-render.
  - Unit: `BestCandidateSelectionTests` → the selector chooses higher accuracy/lower weighted defects/no regression; the tie-break is stable.
  - Unit: `ImprovementLoopBudgetStopTests` → the loop makes N iterations, stops with `max_cost_reached` or `max_loops_reached` and returns the previous best.
  - Unit: `ImprovementLoopNoImprovementStopTests` → the absence of a min-delta improvement after the patience gives `stopReason = no_improvement`.
  - Unit: `ImprovementLoopRegressionRollbackTests` → regressed candidate persisted as rejected/regressed, the final result rolls back to `previousBestCandidateId`, `rollbackApplied = true`, `stopReason = rollback_to_previous_best`.
  - Unit: `ImprovementLoopQuarantineFailureRoutingTests` → render_failed/unsafe/malformed candidate routed to `render_failed` or `quarantined`, artifacts/diagnostics are saved.
  - Unit: `PolicyTraceStopReasonLineageTests` → `PolicyTrace` contains the stop reason, candidateId, parentCandidateId, previousBestCandidateId, iterationIndex, tier/cost state and evidence refs.
  - Integration: `ConversionResultPersistenceAttemptsTests` → the SQL round-trip saves the accepted/chosen/rejected/regressed/quarantined attempts for DB/DPO.
  - Unit: `DesignTierPolicyTests` → the Free/Paid/Pro limits are mapped into LoopConfiguration and control the stop conditions.
  - Honest-untrained: CriticUnit without weights → not_ready at iteration 1; ImprovementLoopResult.Status = not_ready.
  - E2E (after the training): real units + a test HTML → FinalAccuracy >= 0.8.
  - Negative: MaxVisualLoops = 0 → an immediate return without calling the units.

---

*(ST-7..ST-11, the test strategy, the governance block and the coverage matrix are given in the following completed sections.)*

## Stage 2/3: solution blocks ST-7..ST-11

---

### ST-7: the SQL database of the results (R-06; layer: Infrastructure / data)

- **What we do**
  We create an SQL storage for the labeled conversion results: every fact of processing (the tree of components, HTML, renders, diff, verdict, the chosen and the rejected variants, the tenant) is saved to a relational database through stored procedures. This is the only source of truth for the subsequent training. The format and the semantics of the fields must correspond to the requirements of DPO (Direct Preference Optimization).

- **What happens (data flow)**
  The conversion service has finished the processing → calls the SP (Stored Procedure) `usp_SaveConversionResult` → a row appears in the table `ConversionResults`. This row must completely feed ST-8/ST-9/ST-10 without external guesses: `source_design_id`, `sourcePlatform`, `sourceStructureTreeJson/tree_json`, `sourceScreenshotRefs`, `expectedDesignExports`, `candidateHtml`, `candidateCss`, `candidateResult`, `candidate_index`, `chosen_path`, `rejected_path`, `renderRefs/actualScreenshots`, `diffRefs/diffImages`, `domSnapshotRefs/dom.json`, `layoutBoundsRefs/layout-bounds.json`, `computedStyleRefs/computed-styles.json`, `assetReportRefs/asset-report.json`, artifact `path/hash/viewport`, `ComparisonEvidence.defects`, `render_status` (`succeeded|render_timeout|blank_render|asset_resolution_failed|render_failed`), `quarantineReason`, `verdict` (accepted/rejected/quarantine/not_ready), `chosen`, `rejected`, `negativeQualityReason`, `negativeReasonTaxonomy`, `usefulness_score`, `tenant_id`, `session_id`, `timestamp`, `cost`, `tier`, `iteration`, `jobId`, `requestId`. The local training project reads this table through `IConversionResultRepository`.

  For ST-6 every iterative attempt is saved as a separate row/record set: accepted/chosen, rejected, regressed, rollback target and quarantined candidates. The mandatory lineage fields: `candidateId`, `parentCandidateId`, `previousBestCandidateId`, `iterationIndex`, `stopReason`, `rollbackApplied`, `policyTraceRef`, previous-best comparison, accuracy/defect deltas and evidence refs. The ST-8/DPO builder must see not only the final chosen candidate but also the rejected/regressed/quarantined near-miss candidates for the negative examples and the quarantine dataset.

- **DB/storage lifecycle and traceability contract (Check 14 repair).**
  In ST-7 an explicit schema of storing the artifacts and the decisions is added, so that an independent reviewer can walk the chain `requestId/jobId` → render/diff artifacts → `ComparisonEvidence` → `LabelingEvidence/JudgeResponse` → architect review decision → DPO export → training/promotion report without reading folders "by eye".
  - `ArtifactRef` is a separate DB entity and not a string path: `artifactRefId`, `requestId`, `jobId`, `candidateId`, `comparisonEvidenceId`, `kind` (`actual_screenshot|expected_export|diff_image|dom_snapshot|layout_bounds|computed_style|asset_report|raw_provider_response|policy_trace|dpo_jsonl|dpo_manifest|training_report`), `path`, `sha256Hash`, `byteLength`, `mimeType`, `viewport`, `schemaVersion`, `status` (`active|missing|hash_mismatch|quarantined|expired|purged|tombstone`), `retentionClass` (`runtime_evidence|training_eligible|raw_provider|diagnostic|audit_tombstone`), `trainingEligible`, `createdAt`, `expiresAt`, `purgeAfter`, `quarantineReason`, `lastVerifiedAt`.
  - The tables/records of ST-7: `ConversionRequests`, `ConversionCandidates`, `ConversionArtifactRefs`, `ComparisonEvidenceRows`, `LabelingEvidenceRows`, `JudgeResponseRows`, `ReviewDecisionRows`, `DpoExportRuns`, `DpoExportRows`, `ArtifactRetentionLedger`, `SchemaMigrationHistory`, `SchemaCompatibilityMatrix`. `ReviewDecisionRows` must store `approvalRef`, `reviewer`, `decision` (`accept|reject|quarantine|needs_more_evidence`), `timestamp`, `reason`, `sourceArtifactRefs[]`, `labelingEvidenceRef`, `dpoPairRef?`.
  - `LabelingEvidenceRows` and `JudgeResponseRows` store the full refs/metadata: `labelingEvidenceId`, `judgeResponseId`, `comparisonEvidenceRef`, `rawProviderResponseRef`, `providerName`, `providerModel`, `providerMetadataJson`, `score`, `accuracy`, typed `defects[]`, `confidence`, `label`, `costTraceJson`, `policyTraceRef`, `approvalRef`, `privacyRedactionTraceRef`, `createdAt`, `schemaVersion`. The raw provider response is stored only as a redacted artifact ref; a non-Russified/raw payload without redaction is not training-eligible.
  - Retention/expiry/quarantine/purge: screenshots, expected exports, diff images, DOM/layout/computed-style/asset reports and raw provider refs get their lifetime from `ArtifactRetentionPolicy`. Until the DPO export and the training gate they remain `active`; a missing file, SHA-256 mismatch, unknown schemaVersion, privacy redaction failure or broken expected-export mapping move the artifact and the connected candidate/DPO rows to `quarantined`. After the term expires, `raw_provider_response` is purged first; heavy screenshots/diff/DOM artifacts may be `purged` only when `trainingEligible=false` or all `DpoExportRuns`/training reports that referred to them have an immutable manifest/hash. The DB keeps the tombstone `{ artifactRefId, kind, sha256Hash, status=purged, purgeTimestamp, purgeReason }` so that the audit trace does not break.
  - Training eligibility: `ConversionArtifactRefs.trainingEligible=true` is permitted only if artifact `status=active`, hash verified, privacy redaction passed, schema compatible, retention not expired, and row is not quarantined. The DPO builder must read the artifact refs through the DB, check `sha256Hash/path/status`, and cannot "restore" the eligibility from the file system.
  - Migrations/versioning: every row `ConversionResults`, `ConversionArtifactRefs`, `LabelingEvidenceRows`, `JudgeResponseRows`, `ReviewDecisionRows`, `DpoExportRows` contains `schemaVersion`. `SchemaMigrationHistory { migrationId, appliedAt, fromVersion, toVersion, checksum, operatorRef }` is the single source of truth. `SchemaCompatibilityMatrix` sets the compatibility `dbSchemaVersion` ↔ `dpoJsonlSchemaVersion` ↔ `trainingBatchSchemaVersion` ↔ `manifestSchemaVersion`; incompatible rows are quarantined or backfilled before the reading by ST-8/ST-10.
  - Backfill strategy: old rows without typed artifact refs get a deterministic backfill job: compute SHA-256, fill `kind/path/hash/viewport/status`, link to `comparisonEvidenceId`, mark `trainingEligible=false` until the repeated hash/privacy/schema verification; absent files get `status=missing` + quarantine and are not silently skipped. The backfill writes `ArtifactRetentionLedger` and `SchemaMigrationHistory`.

- **Files (create/change)**
  - `Infrastructure/Sql/ConversionResultsSchema.sql`: the DDL (Data Definition Language) of the table
  - `Infrastructure/Sql/usp_SaveConversionResult.sql`: the SP of writing
  - `Infrastructure/Sql/usp_GetDpoRows.sql`: the SP of reading the rows for DPO
  - `Infrastructure/Sql/ArtifactRefsSchema.sql`: the DDL for `ConversionArtifactRefs`, `ArtifactRetentionLedger`, artifact status/retention enums
  - `Infrastructure/Sql/ReviewDecisionSchema.sql`: the DDL for approval/reviewer decisions and the links to the DPO rows
  - `Infrastructure/Sql/JudgeEvidenceSchema.sql`: the DDL for `LabelingEvidenceRows` / `JudgeResponseRows` / provider cost/policy trace refs
  - `Infrastructure/Sql/SchemaMigrationHistory.sql` — migration version table + compatibility matrix
  - `Infrastructure/Sql/BackfillArtifactRefs.sql`: a deterministic backfill of the old rows/path-only refs
  - `Infrastructure/Repositories/ConversionResultRepository.cs`: the implementation of `IConversionResultRepository`
  - `Infrastructure/Contracts/IConversionResultRepository.cs`: the contract
  - `Infrastructure/Repositories/ArtifactRetentionRepository.cs` — verification/quarantine/purge ledger

- **Algorithm (→ §1)**
  The class `ConversionResultRepository`, the method `SaveAsync(ConversionResultRecord record)`:
  1. Open a connection through `IDbConnectionFactory`.
  2. Call `usp_SaveConversionResult` with the parameters from `record`.
  3. Get `inserted_id`: the primary key of the new row.
  4. Return `OperationResult<long>.Ok(inserted_id)`.
  The method `GetDpoRowsAsync(DpoQueryParams params)`:
  1. Call `usp_GetDpoRows` with the filters tenant, date, verdict.
  2. Materialise the list `ConversionResultRecord`.
  3. Return `OperationResult<IReadOnlyList<ConversionResultRecord>>.Ok(list)`.

  The mandatory schema-lineage check: every row that `GetDpoRowsAsync` gives to ST-8 contains source fields, candidate fields, render/diff evidence, DOM/layout/computed-style/asset evidence, chosen/rejected labeling fields (`chosen_path` and `rejected_path`), a human-readable `negativeQualityReason`, a normalised `negativeReasonTaxonomy` and tenant/session/timestamp/cost/tier/iteration metadata. If at least one mandatory field is absent or `render_status` equals `render_timeout|blank_render|asset_resolution_failed`, the row goes to the quarantine/diagnostic dataset and does not get into the ordinary DPO pairs.
  Before returning the DPO rows the repository must perform the artifact verification: every `ArtifactRef` exists, `sha256Hash` matches, `status=active`, `schemaVersion` is compatible with the current DPO/training schema, `trainingEligible=true`, the retention has not expired. `hash_mismatch`, `missing`, `expired`, `purged`, an incompatible schema or an absent `approvalRef`/review decision for manual labels move the row to the quarantine dataset with the reason. Migration/backfill is started before the normal read; if the backfill is impossible, the row is not training-eligible.

- **Sample code (→ §3)**
  `Infrastructure/Repositories/ConversionResultRepository.cs:38`, the call of `usp_SaveConversionResult` with parameters
  `Infrastructure/Repositories/ConversionResultRepository.cs:72`, the materialisation of the list from `usp_GetDpoRows`

- **UML/diagram (Check 18):** `DCM-UML-00 — Class ownership map`, `DCM-MMD-03 — Render/judge/improvement loop`, `DCM-MMD-04 — DPO/training/promotion lifecycle`.

- **Documentation/docs (Check 18):** DOC-04 rows `docs/contracts/dcm-db-rows.md`, `docs/contracts/dcm-artifact-references.md`, `docs/contracts/dcm-storage-lifecycle.md`, `docs/contracts/dcm-dpo-jsonl-vector-schema.md`; DOC-03 render/visual-evidence runbooks for artifact production and quarantine visibility.

- **Code refs / discovery gate (Check 18):** The `Infrastructure/Sql/*` and `Infrastructure/Repositories/*` refs above are target artifacts/line anchors for the implementation slice, not pre-existing code. No exact existing SQL lineage repository file:line is known in this plan; executor must either implement the listed artifacts or cite exact existing file:line before claiming reuse. DPO eligibility is blocked if artifact refs lack `path/hash/status/schemaVersion/trainingEligible`.

- **Gate B**
  After one test design is processed, a row appears in `ConversionResults` with all lineage fields: source design id/platform/tree/json/screenshot refs/expected exports; candidate HTML/CSS/result; render refs, diff refs, DOM/layout/computed-style/asset-report refs with `artifactRefId/path/hash/viewport/status/trainingEligible/schemaVersion`; render status/quarantine reason; verdict/defects; chosen/rejected, negativeQualityReason, `negativeReasonTaxonomy`, usefulness_score, candidate_index/chosen_path/rejected_path; `approvalRef/reviewer/decision/timestamp/reason` for architect/user review; the full `LabelingEvidence/JudgeResponse` refs/metadata/cost/policy trace; tenant/session/timestamp/cost/tier/iteration metadata. The SQL round-trip checks not only `COUNT(*)` but the absence of `NULL` in the mandatory lineage/evidence columns, the hash/path/status verification, the preservation of the diagnostic artifacts for failed/blank renders, the quarantine at a missing/hash mismatch/expired artifact, and the refusal at an unknown value of `negativeReasonTaxonomy` or an incompatible schema.

- **Tests**
  - Unit: `ConversionResultRepositoryTests`: a mock of `IDbConnectionFactory`, a check of the SP parameters
  - Integration: a real test database, insert + select, a check of the round-trip of all fields, including DOM/layout/computed-style/asset-report refs and artifact hashes
  - Negative: a record without `tenant_id` → `OperationResult.Fail`; an SP with a wrong `verdict` → the exception is caught and logged; `blank_render`/`render_timeout`/`asset_resolution_failed` keep the diagnostic artifacts and are routed to quarantine
  - Unit: `DbArtifactReferenceRoundTripTests`: insert/select checks `artifactRefId/path/sha256Hash/status/retentionClass/trainingEligible/schemaVersion` for screenshots, expected exports, diff images, DOM/layout/computed-style/asset reports, raw provider refs
  - Unit: `ArtifactHashMismatchQuarantineTests`: a missing file or a SHA-256 mismatch moves the artifact, the candidate and the DPO row to quarantine and not to the ordinary export
  - Unit: `ArtifactRetentionLifecycleTests`: active → expired → quarantined/purged/tombstone transitions, the purge order for raw provider refs and heavy artifacts, the preservation of the audit tombstone
  - Unit: `LabelingEvidenceJudgeResponsePersistenceTests`: the round-trip of `LabelingEvidence/JudgeResponse` refs, provider metadata, costTrace, policyTrace, approvalRef and privacyRedactionTrace
  - Unit: `ApprovalReviewDecisionPersistenceTests`: saves `approvalRef`, reviewer, decision, timestamp, reason and the link to artifact/evidence/DPO refs
  - Unit: `PrivacyRedactionArtifactEligibilityTests`: raw provider refs without redaction or with PII get `trainingEligible=false` + quarantine
  - Unit: `MigrationCompatibilityTests`: `SchemaMigrationHistory`, compatibility matrix, schemaVersion on rows/export manifests and quarantine/backfill of the old rows
  - Honest-untrained scaffold: before the first real start `GetDpoRowsAsync` returns an empty list + the status `TRAINING_DATA_NOT_YET_COLLECTED`, does not throw exceptions

---

### ST-8: building of the DPO (R-07, R-08; layer: the local training project)

- **What we do**
  The class `DpoDatasetBuilder` reads rows from the SQL database and builds training pairs: for every conversion unit a pair [the internal state of the unit + the original design + the candidate result] "chosen vs rejected". Near-miss (close but wrong) negatives are added. The held-out sample is formed from sources that do not intersect with the training sample (source-disjoint). The metric `usefulness_score` is computed by §12 of the guide `dcm-dpo-construction`.

- **What happens (data flow)**
  `DpoDatasetBuilder.BuildAsync(DpoBuildRequest req)` → reads `IConversionResultRepository.GetDpoRowsAsync` → validates the ST-7 schema-lineage → groups by `source_design_id` → takes `chosen/rejected` only from the visual quality/label evidence (`ComparisonEvidence`, LocalTeacher labels) and `NegativeQualityValidator` and not from the max/min `usefulness_score` → `DominantErrorClassifier` maps visual/diff defects into `negativeReasonTaxonomy` → computes/reads `usefulness_score` only as a user-visible priority/review ranking → forms `DpoPair { chosen, rejected, reason, source_ref, negativeQualityReason, negativeReasonTaxonomy, usefulness_score }` with the mandatory source/candidate/render/diff/evidence fields → splits into the train and held-out (verification) sets with a source-disjoint control → saves JSONL (JSON Lines: a file format with one object per line).

- **Taxonomy of rejected/negative DPO**
  `negativeReasonTaxonomy` is a mandatory normalised JSONL/SQL field next to the human-readable `negativeQualityReason`. The permitted values: `spacing`, `color`, `typography`, `overflow_responsive`, `missing_element`, `z_order_layering`, `asset_image_mismatch`, `semantic_layout_hierarchy`, `accessibility_contrast`, `platform_normalization_mismatch`, `trivial_broken`, `multi_error`, `leakage_shortcut`. `negativeQualityReason` explains the concrete case in the language of the evidence; `negativeReasonTaxonomy` gives a stable category for the filters, the held-out analysis and the training.

  The rule of mapping: `DominantErrorClassifier` reads `ComparisonEvidence.defects`, render/diff refs, LocalTeacher labels and the candidate trace, chooses one dominating defect and writes the corresponding category. If the evidence contains several independent strong defects, the row gets `multi_error` and by default goes to quarantine and not to a rejected pair. If the defect is label/source leakage, a shortcut by candidate id, a coincidence of train/held-out source or a hint disclosing the right answer, the row gets `leakage_shortcut` and always goes to quarantine. If the result is not a useful near-miss (empty HTML, non-renderable CSS, a completely broken layout), `NegativeQualityValidator` permits only the explicit category `trivial_broken` and sends it to quarantine, except for separately permitted diagnostic sets. A valid rejected for training must be a realistic near-miss with an evidence-backed `chosen/rejected`, one dominating category and without the use of `usefulness_score` for the choice of the side of the pair.

- **Reproducible DPO export contract (Check 14 repair)**
  `DpoDatasetBuilder` must build not simply two JSONL files but an immutable export run: `DpoExportRun { exportId, dbSnapshotId, dbSchemaVersion, dpoJsonlSchemaVersion, trainingBatchSchemaVersion, deterministicSeed, splitPolicy, sourceQueryHash, sourceRowCount, trainRowCount, heldOutRowCount, jsonlHash, manifestHash, createdAt }`.
  - Stable ordering: the input rows are sorted only deterministically: `source_design_id`, `requestId`, `candidateId`, `iterationIndex`, `artifactRefId`, then the stable tie-breaker `sha256Hash`; the order does not depend on the SQL default order, the locale, the time, the file system order or the parallelism.
  - Deterministic split/seed: the train/held-out split is built from `sourceDisjointGroup` + `deterministicSeed`; one and the same DB snapshot/version/seed gives the same train/held-out set and the same order of rows.
  - Export manifest/hash: next to `dpo_train.jsonl` and `dpo_held_out.jsonl` there is written `dpo_export_manifest.json` with `jsonlSha256`, `heldOutSha256`, `manifestSha256`, `sourceDbSnapshotId`, `sourceDbSnapshotVersion`, `schemaVersion`, compatibility matrix refs, artifact ref hashes and counts. The manifest hash is computed after the canonical JSON serialization with a stable property order.
  - Source DB snapshot/version: the builder fixes `dbSnapshotId`/`snapshotWatermark`/`migrationVersion` before reading the rows. If during the export the migration version, the artifact status or the source row count changes, the build fails as `SOURCE_SNAPSHOT_CHANGED`.
  - Repeated build invariant: a repeated `BuildAsync` on the same snapshot/version/seed must generate a byte-identical JSONL and a byte-identical manifest; a difference is considered a gate failure and blocks the training.
  - Export eligibility: every JSONL row refers to the ST-7 artifact refs with `artifactRefId/path/sha256Hash/status/schemaVersion/trainingEligible`, `LabelingEvidence/JudgeResponse` refs, `approvalRef`/review decision refs and `comparisonEvidenceRef`. The JSONL does not contain the raw provider payload; only redacted refs and policy/cost metadata.

- **Files (create/change)**
  - `LocalTraining/DpoDatasetBuilder.cs`: the main class
  - `LocalTraining/Contracts/IDpoDatasetBuilder.cs`: the contract
  - `LocalTraining/Models/DpoPair.cs`: the model of the pair
  - `LocalTraining/Models/DpoBuildRequest.cs`: the parameters
  - `LocalTraining/Models/DpoExportManifest.cs` — manifest/hash/source DB snapshot/schema compatibility contract
  - `LocalTraining/Models/DpoExportRun.cs` — immutable export run metadata and reproducibility proof
  - `LocalTraining/Output/dpo_train.jsonl`: the result (training)
  - `LocalTraining/Output/dpo_held_out.jsonl`: the result (verification)
  - `LocalTraining/Output/dpo_export_manifest.json`: the manifest with hashes, schema versions, source DB snapshot/version and artifact refs

- **Algorithm (→ §1)**
  The class `DpoDatasetBuilder`, the method `BuildAsync(DpoBuildRequest req)`:
  1. Fix an immutable source snapshot: `CreateDpoSnapshot(req.QueryParams)` returns `dbSnapshotId`, `snapshotWatermark`, `dbSchemaVersion`, `migrationVersion`, `sourceQueryHash`.
  2. Request the rows through the repository: `GetDpoRowsAsync(req.QueryParams, dbSnapshotId)`.
  3. Sort the rows by a stable ordering: `source_design_id`, `requestId`, `candidateId`, `iterationIndex`, `artifactRefId`, `sha256Hash`; forbid a dependence on the SQL default order.
  4. Discard/quarantine the rows without the mandatory ST-7 fields: source design/platform/tree/json/screenshot refs/expected exports; candidate HTML/CSS/result; render/diff refs; DOM/layout/computed-style/asset-report refs; artifact `artifactRefId/path/hash/viewport/status/schemaVersion/trainingEligible`; render status; verdict/defects; chosen/rejected; `approvalRef`/review decision; `LabelingEvidence/JudgeResponse` refs; negativeQualityReason; `negativeReasonTaxonomy`; usefulness_score; candidate_index/chosen_path/rejected_path; tenant/session/timestamp/cost/tier/iteration metadata.
  5. Group by `source_design_id`.
  6. For every group with `count >= 2`:
     a. Find the candidate marked by the visual/eval evidence as accepted/chosen.
     b. Find the near-miss candidate marked by the visual/eval evidence as rejected and having passed `NegativeQualityValidator`.
     c. Start `DominantErrorClassifier` and get exactly one `negativeReasonTaxonomy` from the permitted list; `multi_error`, `trivial_broken` and `leakage_shortcut` go to quarantine if the current diagnostic scenario does not explicitly permit them as a separate negative class.
     d. Compute `reason` from the defects/negativeQualityReason/evidence labels; `usefulness_score` only ranks the usefulness of the pair for showing/for the priority of the review.
     e. Check: `chosen_path != rejected_path`, no coincidence by `candidate_index`; if there are no paths or the labels conflict → quarantine.
  7. Split the groups into train/held-out through the deterministic `sourceDisjointGroup` + `req.DeterministicSeed`; the held-out sources do not get into train.
  8. Serialise the canonical JSONL. Every row has the explicit form `{ schemaVersion, exportId, sourceDbSnapshotId, unitId/internalMachinePart, sourcePlatform, sourceStructureTreeJson, sourceScreenshotRefs, expectedDesignExports, candidateHtmlCss/result, renderRefs, diffRefs, domSnapshotRefs, layoutBoundsRefs, computedStyleRefs, assetReportRefs, comparisonEvidence, labelingEvidenceRef, judgeResponseRef, approvalRef, reviewDecisionRef, chosen/rejected, negativeQualityReason, negativeReasonTaxonomy, usefulness_score, candidate_index, chosen_path, rejected_path, tenant/session/timestamp/cost/tier/iteration metadata }`; the old `reason`, `source_ref`, `usefulness_score` remain human-readable aliases/metadata but do not replace the mandatory form.
  9. Compute SHA-256 for the train JSONL, the held-out JSONL and the canonical `dpo_export_manifest.json`; write `DpoExportRun/DpoExportRows` to the DB.
  10. Read the snapshot metadata again. If `dbSnapshotId`, migrationVersion, source row count, artifact statuses or manifest hashes differ from the fixed ones, return `OperationResult.Fail("SOURCE_SNAPSHOT_CHANGED")`.
  11. Return `OperationResult<DpoBuildResult>.Ok(result)` with the metrics and `DpoExportManifest`.

- **Sample code (→ §3)**
  `LocalTraining/DpoDatasetBuilder.cs:55`, the grouping and the choice of chosen/rejected
  `LocalTraining/DpoDatasetBuilder.cs:101`, the source-disjoint splitting train/held-out

- **UML/diagram (Check 18):** `DCM-UML-00 — Class ownership map`, `DCM-MMD-04 — DPO/training/promotion lifecycle`.

- **Documentation/docs (Check 18):** DOC-01 `docs/skills/dcm-dpo-construction-GUIDE.md`; DOC-04 rows `docs/contracts/dcm-dpo-jsonl-vector-schema.md`, `docs/contracts/dcm-db-rows.md`, `docs/contracts/dcm-artifact-references.md`, `docs/contracts/dcm-manifest-schema.md`.

- **Code refs / discovery gate (Check 18):** Existing pattern refs from §3 Block B include `27.TranslationDomain/TranslationStructuredBatchBuilder.cs` for train-ready pair shape, but this plan does not know an exact file:line for that class; executor must record exact file:line before treating it as a copied pattern. The `LocalTraining/DpoDatasetBuilder.cs:55` and `:101` refs are target anchors after implementation. Build is blocked if DB snapshot/version, artifact eligibility, or deterministic seed/split fields are absent.

- **Gate B**
  Every pair in the JSONL has non-empty `schemaVersion`, `exportId`, `sourceDbSnapshotId`, `unitId/internalMachinePart`, `sourcePlatform`, `sourceStructureTreeJson`, `sourceScreenshotRefs`, `expectedDesignExports`, `candidateHtmlCss/result`, `renderRefs`, `diffRefs`, `domSnapshotRefs`, `layoutBoundsRefs`, `computedStyleRefs`, `assetReportRefs`, `comparisonEvidence`, `labelingEvidenceRef`, `judgeResponseRef`, `approvalRef`, `reviewDecisionRef`, `chosen/rejected`, `negativeQualityReason`, `negativeReasonTaxonomy`, `usefulness_score`, `candidate_index`, `chosen_path`, `rejected_path`, tenant/session/timestamp/cost/tier/iteration metadata; the human-readable `reason`, `source_ref`, `usefulness_score` are kept as metadata. A check with `jq` (a command-line JSON processor): no pair has coinciding `candidate_index` or identical paths in chosen and rejected; `negativeReasonTaxonomy` belongs only to the permitted enum; regular rejected rows have one near-miss category, and `multi_error`, `trivial_broken`, `blank_render`, `render_timeout`, `asset_resolution_failed` and `leakage_shortcut` are quarantined or explicitly marked as diagnostic-only; the chosen/rejected labels are taken from evidence/NegativeQualityValidator, not from the max/min usefulness_score. The held-out `source_design_id` do not intersect with train. At least 50 pairs in train and 50 in held-out. A repeated build with the same `dbSnapshotId/dbSchemaVersion/deterministicSeed` gives byte-identical `dpo_train.jsonl`, `dpo_held_out.jsonl` and `dpo_export_manifest.json`; the manifest contains the source DB snapshot/version, compatibility matrix refs, JSONL/manifest hashes and counts.

- **Tests**
  - Unit: `DpoDatasetBuilderTests`: a mock of the repository, a check of the group logic, source-disjoint
  - Unit: `DpoJsonlSchemaTests`: the JSONL rejects an unknown `negativeReasonTaxonomy` and rows without `negativeQualityReason`
  - Unit: `DominantErrorClassifierTests`: spacing/color/typography/overflow/missing-element/z-order/asset/semantic/accessibility/platform-normalization defects are mapped into the permitted categories
  - Unit: `NegativeQualityValidatorTests`: a near-miss passes; `trivial_broken`, `multi_error`, `leakage_shortcut`, identical chosen/rejected and source leakage go to quarantine
  - Unit: `DpoExportReproducibilityTests`: two builds on one DB snapshot/version/seed give identical JSONL bytes, an identical manifest, identical hashes and a stable row order
  - Unit: `DpoExportManifestHashTests`: the manifest contains the source DB snapshot/version, schema versions, compatibility matrix refs, JSONL hashes, manifest hash, source row counts and artifact hash rollup
  - Unit: `DpoDeterministicSplitSeedTests`: the split is source-disjoint and repeatable for one seed; another seed changes the split only by the documented policy
  - Unit: `DpoSourceSnapshotChangedTests`: migration/version/source-row/artifact-status drift during the build returns `SOURCE_SNAPSHOT_CHANGED`
  - Unit: `DpoExportArtifactEligibilityTests`: missing/hash_mismatch/expired/quarantined/purged artifact refs are excluded from the normal export and get into the quarantine dataset
  - Integration: a real test database, the full cycle build → JSONL, a check of the files
  - Negative: a group with one row → is skipped without an error; `candidate_index` leakage → the pair is marked `quarantine`; unknown taxonomy value → schema fail
  - Honest-untrained scaffold: with an empty database it returns `DATASET_EMPTY`, does not save the JSONL
  - Trained-acceptance: after ≥100 rows are accumulated in the database the JSONL is formed, the metrics `pair_count >= 50`, `held_out_count >= 50`, `leakage_count = 0`

---

### ST-9: the DPO usefulness panel for the architect (R-09; layer: a local UI, NOT the xiigen tenant)

- **What we do**
  The local training project shows the architect the DPO pairs with the metric `usefulness_score` before the training starts. The architect looks through every pair, sees the chosen/rejected variant, the reason, the taxonomy badge by `negativeReasonTaxonomy`, the visual health/status evidence and the artifact status, then marks: accept, reject, quarantine or request more evidence (needs_more_evidence). The panel supports filters and a prioritisation by `decision`, `negativeReasonTaxonomy`, the range of `usefulness_score`, evidence health and artifact status; only the accepted pairs get into the final training set. The interface is implemented by the pattern of the Desktop/Local UI of the repository, without external dependencies.

- **What happens (data flow)**
  The architect starts the local UI → `DpoPairReviewViewModel` loads the pairs from `dpo_train.jsonl` + `dpo_export_manifest.json` → displays: the original design, the chosen HTML, the rejected HTML, `usefulness_score`, `reason`, the taxonomy badge `negativeReasonTaxonomy`, the artifact/evidence health status without internal paths → `DpoReviewPrioritySorter` sorts the queue by the usefulness, the evidence health and the status of the artifacts → the architect filters by decision/taxonomy/usefulness/evidence health/artifact status → presses Accept/Reject/Quarantine/NeedsMoreEvidence → the decision is saved in `DpoPairReviewResult { approvalRef, reviewer, decision, timestamp, reason, pair_id, exportId, sourceDbSnapshotId, evidenceRefs, negativeReasonTaxonomy, evidenceHealth, artifactStatus }` → `DpoDatasetFilter` excludes rejected/quarantine/needs_more_evidence and the pairs with an unhealthy evidence/artifact status from the final set before the training and writes the review decision refs back to the ST-7 DB.

- **Files (create/change)**
  - `LocalTraining/UI/DpoPairReviewViewModel.cs`: the View Model
  - `LocalTraining/UI/DpoPairReviewView.cs`: the View
  - `LocalTraining/UI/DpoPairReviewResult.cs`: the result of the architect's decision
  - `LocalTraining/UI/DpoReviewPrioritySorter.cs`: the sorting/priority by `usefulness_score`, taxonomy, decision and health/status
  - `LocalTraining/UI/EvidenceHealthBadge.cs`: a user-visible badge of the state of evidence/artifact without internal storage refs
  - `LocalTraining/Filters/DpoDatasetFilter.cs`: the filter of the final set
  - `LocalTraining/Review/ReviewDecisionWriter.cs`: the writing of `approvalRef/reviewer/decision/timestamp/reason` to the ST-7 `ReviewDecisionRows`

- **Algorithm (→ §1)**
  The class `DpoPairReviewViewModel`, the method `LoadAsync()`:
  1. Read `dpo_train.jsonl`, deserialise the list `DpoPair`.
  2. For every pair compute the user-visible `EvidenceHealthBadge` from the render/diff refs: healthy / missing_image / broken_image / stale_hash / quarantined_artifact / not_training_eligible.
  3. Draw the taxonomy badge from `negativeReasonTaxonomy` next to the reason of the rejected candidate; do not hide an unknown value but move the row to quarantine/not_training_eligible.
  4. Sort through `DpoReviewPrioritySorter`: first accepted/needs-review with healthy evidence, then the higher `usefulness_score`, then the rare/important `negativeReasonTaxonomy`, then the artifact status.
  5. Set `CurrentIndex = 0`, `TotalCount = list.Count`.
  The method `ReviewCurrentPair(ReviewDecision decision)`:
  1. Form a stable `approvalRef = review:{exportId}:{pair_id}:{reviewer}:{timestampUtc}`.
  2. Write `DpoPairReviewResult { pair_id, exportId, sourceDbSnapshotId, approvalRef, reviewer, decision, timestamp, reason, evidenceRefs, negativeReasonTaxonomy, evidenceHealth, artifactStatus }` to `review_results.jsonl`.
  3. Through `ReviewDecisionWriter` save the same record in the ST-7 `ReviewDecisionRows`, so that the DB/DPO/training trace does not depend only on the local file.
  4. Go over to the next pair.
  The class `DpoDatasetFilter`, the method `FilterAsync()`:
  1. Read `dpo_train.jsonl` and `review_results.jsonl`.
  2. Apply the filters `decision`, `negativeReasonTaxonomy`, min/max `usefulness_score`, `evidenceHealth` and `artifactStatus`.
  3. Exclude the pairs with `decision = reject | quarantine | needs_more_evidence` or with `evidenceHealth != healthy` / artifact status not training eligible.
  4. Check that an accepted pair has `approvalRef`, reviewer, timestamp, non-empty reason/evidence refs, an allowed `negativeReasonTaxonomy`, healthy evidence, a training-eligible artifact status and a matching `exportId/sourceDbSnapshotId`.
  5. Return `OperationResult<IReadOnlyList<DpoPair>>.Ok(accepted)`.

- **Sample code (→ §3)**
  `LocalTraining/UI/DpoPairReviewViewModel.cs:28`, the loading and sorting of the pairs
  `LocalTraining/Filters/DpoDatasetFilter.cs:44`, the filtering by the architect's decision

- **UML/diagram (Check 18):** `DCM-UML-00 — Class ownership map`, `DCM-MMD-04 — DPO/training/promotion lifecycle`.

- **Documentation/docs (Check 18):** DOC-05 row `docs/ui/dcm-usefulness-review-ui.md`; DOC-04 row `docs/contracts/dcm-dpo-jsonl-vector-schema.md` for fields displayed/filtered; DOC-03/DOC-05 review workflow docs for approval refs and quarantine visibility.

- **Code refs / discovery gate (Check 18):** The `LocalTraining/UI/*` and `LocalTraining/Filters/*` refs above are target anchors after implementation. No exact existing Desktop/Local UI pattern file:line is known in this plan; if reused, executor must cite exact file:line and prove primary UI hides internal storage refs while showing evidence health and comparison images.

- **Gate B**
  The architect sees all pairs with the fields `usefulness_score`, `reason`, the taxonomy badge `negativeReasonTaxonomy`, the chosen/rejected HTML, the user-visible evidence health badge and the comparison images for every DPO pair: original/expected design export image, actual render screenshot, diff image. The panel gives filters and priorities by `decision`, taxonomy, `usefulness_score`, evidence health and artifact status. For an empty or broken picture the UI shows the empty/broken image fallback and the health/status badge without a crash. On the main screen the internal file paths, `pair_id` and the technical storage refs are not visible. After the labeling `review_results.jsonl` and the ST-7 `ReviewDecisionRows` contain `approvalRef`, reviewer, decision, timestamp, reason, exportId/sourceDbSnapshotId, `negativeReasonTaxonomy`, the evidence health/artifact status and the evidence refs for every pair. `DpoDatasetFilter` returns only the pairs with `decision = accept`, a matching export snapshot, a valid approvalRef, an allowed taxonomy and the healthy/training-eligible evidence/artifact status.

- **Tests**
  - Unit: `DpoPairReviewViewModelTests`: loading, sorting, going over between the pairs
  - Unit: `DpoReviewPrioritySorterTests`: sorting/priority by decision, `negativeReasonTaxonomy`, `usefulness_score`, evidence health and artifact status
  - Unit: `DpoDatasetFilterTests`: the correct exclusion of reject/quarantine/needs_more_evidence, unhealthy evidence and a not-training-eligible artifact status
  - Unit: `DpoTaxonomyBadgeTests`: an allowed `negativeReasonTaxonomy` is displayed as a taxonomy badge; an unknown taxonomy goes to quarantine/not_training_eligible
  - Unit: `ReviewDecisionPersistenceTests`: `approvalRef/reviewer/decision/timestamp/reason` match between `review_results.jsonl`, the ST-7 `ReviewDecisionRows` and the DPO export refs
  - Unit: `ReviewDecisionSnapshotConsistencyTests`: an accepted review is rejected if `exportId/sourceDbSnapshotId` does not match the current manifest
  - Unit: `DpoEvidenceHealthDisplayTests`: the visual evidence health display shows the healthy/missing/broken/stale/quarantine statuses without internal storage refs
  - Integration: the full cycle load → review → filter → the final JSONL
  - Negative: an empty JSONL → the UI shows "no pairs", does not crash
  - UX-automation: `DpoPairReviewVisualEvidenceTests` checks that for every DPO pair the original/expected design export image, the actual render screenshot and the diff image are visible; with an absent or broken image-ref the empty/broken image fallback is visible; the internal file paths, `pair_id` and storage refs are not displayed to the user on the main screen
  - UX-automation: `TrainingDashboardResponsiveAccessibilityTests` runs ST-9 / `TrainingDashboard` at mobile/tablet/desktop widths; checks no overlap through bounds/regression screenshot checks, accessible names for the interactive elements and the keyboard focus order for Accept/Reject/Quarantine and for the navigation between the pairs
  - UX-automation: all labels of the buttons (Accept/Reject/Quarantine) are human-readable in Russian and English; the field `usefulness_score` has a tooltip with an explanation; the help text explains the criteria accept/reject without technical jargon
  - Honest-untrained scaffold (before the first accumulation of data): the UI shows "The data for labeling have not been collected yet", does not show empty rows

---

### ST-10: training + lifecycle (R-10, R-19; layer: the core)

- **What we do**
  We implement the full training cycle of `ILearningMachinePair<DesignConversionPersonal, DesignConversionGlobal>`: `TrainingRunner` calls the pair training orchestration, and the pair dispatches the accepted DPO batches to the Personal and/or Global leg(s) by the policy. Personal adapts to the tenant; anonymised accepted signals may sync/promote into Global through the gates. The cycle includes saving/loading of the checkpoint, export/import, `TrainingApprovalAuthorityGate`, an architect-approved promotion gate, the promotion of the Global weights through `IModelRepository.UploadAsync` to `25.ModelServer` (decision A-LM-07), continue-training from the loaded checkpoint. The measurement is by `dcm-measurement`: `accuracy_delta`, `exact_percent`, `held_out_score`, the mandatory speed/throughput metrics `training_duration_ms` and `pairs_per_second`, and also the per-unit metrics of CriticUnit (`precision`, `recall`, `defect_label_accuracy`, `accuracy_delta`, held-out defect-quality) and of ImproverUnit (`acceptance_rate`, `improvement_delta`, `reward_margin_by_unit`, held-out improvement). These values cannot be `UNKNOWN`/null and are a part of the `TrainingDecisionGate`/promotion decision. No train/promote/upload starts from quoted old text, a stale approvalRef, an old plan or an approval from another session; the gate accepts only current-session user/architect approval/work-order refs.

- **What happens (data flow)**
  `TrainingRunner.RunAsync(TrainRequest req)` → `TrainingApprovalAuthorityGate.ValidateTrainStart(req.authorityRefs)` accepts only a current-session user instruction ref + a bounded train work order ref → `DpoDatasetFilter.FilterAsync()` → loading and checking of `DpoExportManifest` (source DB snapshot/version, JSONL hashes, deterministic seed, schema compatibility matrix, approval refs, exportId/hash) → `DesignConversionPair.TrainBatchAsync(batch, TrainingDispatchPolicy)` → the pair updates the Personal/Global leg(s) according to the policy → the runner measures `training_duration_ms`, `pairs_per_second` and the cost for the whole batch → saves the per-unit CriticUnit metrics (`precision`, `recall`, `defect_label_accuracy`, `accuracy_delta`, held-out defect-quality) and the per-unit ImproverUnit metrics (`acceptance_rate`, `improvement_delta`, `reward_margin_by_unit`, held-out improvement) → saving of `checkpoint.bin` + model version/checksum → measurement on held-out → the metrics review screen shows the audit trail and the rollback/quarantine visibility → `TrainingApprovalAuthorityGate.ValidatePromotionApproval(currentSessionPromotionApprovalRef)` → `TrainingDecisionGate` validates that the speed/throughput and per-unit metrics are non-UNKNOWN/non-null and suitable for the promotion decision → `PromotionGate.PromoteOrRollback` checks the reviewer/user approval refs, held-out pass, fresh-load probe, continue-training probe, privacy/schema/quarantine gates, reproducible DPO export gate, upload target and rollback plan → only if all gates have passed, `IModelRepository.UploadAsync(global manifest, global checkpoint)` to `25.ModelServer` → locator update → `RunnerReport` with a full audit trail.

- **Files (create/change)**
  - `00.Core/LearningMachineContracts.cs`: make sure that `TrainBatchAsync` exists only on `ILearningMachine` (A-LM-02)
  - `NN.DesignConversionDomain/DesignConversionLearningMachinePair.cs`: pair training orchestration and the dispatch policy
  - `LocalTraining/TrainingRunner.cs`: the orchestrator of the training
  - `LocalTraining/Checkpoints/CheckpointManager.cs`: save/load/export/import of the checkpoint
  - `LocalTraining/Manifests/DcmModelManifest.cs`: the manifest of the model
  - `LocalTraining/Manifests/DpoTrainingCompatibilityMatrix.cs`: the compatibility `dbSchemaVersion` / `dpoJsonlSchemaVersion` / `trainingBatchSchemaVersion` / `manifestSchemaVersion`
  - `LocalTraining/Validation/DpoExportReproducibilityGate.cs`: the check of the manifest/hash/source snapshot before the training
  - `LocalTraining/Validation/TrainingApprovalAuthorityGate.cs`: the check of the current-session user/architect approval/work-order refs for train/promote/upload
  - `LocalTraining/Reports/TrainingMetrics.cs`: the mandatory `training_duration_ms`, `pairs_per_second`, per-unit CriticUnit/ImproverUnit metrics and the validation status for `TrainingDecisionGate`
  - `15.OrchestratorModel/ModelRepository/`: the `UploadAsync` implementation (if it is not ready)
  - `LocalTraining/Reports/RunnerReport.cs`: the report with the metrics and the audit trail
  - `LocalTraining/Reports/TrainingAuditTrail.cs` — reviewer/user approval refs, dataset export, model checksum, cost, stop reason, upload target, rollback locator/plan

- **Algorithm (→ §1)**
  The class `TrainingRunner`, the method `RunAsync(TrainRequest req)`:
  1. Perform `TrainingApprovalAuthorityGate.ValidateTrainStart(req.authorityRefs)`: only the current-session user instruction ref, the architect bounded train work order ref and the current DPO export selection ref are permitted; a quoted transcript, an old plan, a stale approvalRef or an approval from another session → `OperationResult.Fail("TRAINING_AUTHORITY_REF_INVALID")`, training/upload does not start.
  2. Load the checkpoint: `CheckpointManager.LoadAsync(req.CheckpointPath)` → if there is none → cold-start (training from scratch, marked `is_cold_start=true`).
  3. Load `dpo_export_manifest.json`; check `exportId`, `manifestHash/jsonlSha256/heldOutSha256`, `sourceDbSnapshotId`, `dbSchemaVersion`, `dpoJsonlSchemaVersion`, `trainingBatchSchemaVersion`, `deterministicSeed` and the compatibility matrix. If the manifest is absent, the hash does not match, a snapshot drift is detected or the schema is incompatible → `OperationResult.Fail("DPO_EXPORT_NOT_REPRODUCIBLE_OR_INCOMPATIBLE")`, the training does not start.
  4. Get the accepted pairs: `DpoDatasetFilter.FilterAsync()`; every accepted pair must have a valid `approvalRef`, `reviewDecisionRef`, artifact refs with `trainingEligible=true`, and a schemaVersion compatible with the training batch.
  5. Call `DesignConversionPair.TrainBatchAsync(batch, req.TrainingDispatchPolicy, cancellationToken)`; the runner does not call `DesignConversionGlobal` directly.
      a. The Personal leg gets the tenant-scoped accepted pairs.
      b. The Global leg gets only the anonymized accepted signals that have passed the privacy/schema/quarantine gates.
      c. The pair writes a dispatch report: which rows went to Personal, Global, both, quarantine.
  6. Save the pair/global/personal checkpoint metadata: `CheckpointManager.SaveAsync(path, weights)` and compute `modelVersion/modelChecksum`.
  7. Measure on held-out: `Evaluator.EvaluateAsync(held_out, weights)` → `accuracy_delta`, `exact_percent`, `held_out_score`; in parallel record `training_duration_ms`, `pairs_per_second`, the CriticUnit per-unit metrics (`precision`, `recall`, `defect_label_accuracy`, `accuracy_delta`, held-out defect-quality), the ImproverUnit per-unit metrics (`acceptance_rate`, `improvement_delta`, `reward_margin_by_unit`, held-out improvement), the cost and the typed `stopReason`.
  8. Show the metrics review screen to the architect: dataset `exportId/hash`, reviewer/user approval refs, who approved, metrics, cost, model version/checksum, upload target, rollback locator/plan and quarantine visibility.
  9. Perform `TrainingApprovalAuthorityGate.ValidatePromotionApproval(req.promotionApprovalRef)`; without an explicit current-session approval after the review screen promote/upload is forbidden.
  10. Perform one upload/promotion gate: architect approval required, held-out pass, fresh-load probe, continue-training probe, privacy/schema/quarantine gates, reproducible DPO export gate, migration/schema compatibility gate, promotion/rollback gate. `TrainingDecisionGate` must reject the promote if `training_duration_ms`, `pairs_per_second` or any mandatory per-unit CriticUnit/ImproverUnit metric is absent, null, `UNKNOWN`, NaN/Infinity or is outside the permitted range.
  11. If gate pass: `IModelRepository.UploadAsync(manifest, checkpoint)` to `uploadTarget`, then locator update. If gate fail: rollback/quarantine, upload=false, the locator does not change.
  12. Write `RunnerReport { accuracy_delta, exact_percent, held_out_score, training_duration_ms, pairs_per_second, critic_unit_metrics[], improver_unit_metrics[], checkpoint_path, promotion_gate, training_decision_gate, upload_ok, locator_updated, is_cold_start, dpo_export_manifest_hash, dpo_export_id, dataset_export_hash, sourceDbSnapshotId, schemaCompatibilityResult, reviewerApprovalRefs[], userApprovalRefs[], architectWorkOrderRef, approvedBy, approvalSourceKind, modelVersion, modelChecksum, cost, stopReason, uploadTarget, rollbackLocator, rollbackPlanRef, quarantineVisibilityRef }`.
  13. Return `OperationResult<RunnerReport>.Ok(report)`.

- **Sample code (→ §3)**
  `LocalTraining/TrainingRunner.cs:34`, loading of the checkpoint or cold-start
  `LocalTraining/TrainingRunner.cs:78`, the call of `DesignConversionPair.TrainBatchAsync` and saving
  `LocalTraining/TrainingRunner.cs:112`, the call of `PromotionGate.PromoteOrRollback` before any `UploadAsync`

- **UML/diagram (Check 18):** `DCM-UML-00 — Class ownership map`, `DCM-MMD-04 — DPO/training/promotion lifecycle`.

- **Documentation/docs (Check 18):** DOC-01 `docs/skills/dcm-training-GUIDE.md` and `docs/skills/dcm-measurement-GUIDE.md`; DOC-03 rows `docs/runbooks/dcm-training-export-import-RUNBOOK.md`, `docs/runbooks/dcm-promotion-RUNBOOK.md`, `docs/runbooks/dcm-rollback-RUNBOOK.md`; DOC-04 rows `docs/contracts/dcm-manifest-schema.md`, `docs/contracts/dcm-model-locator.md`; DOC-05 retraining/upload workflow docs for metrics review and approval refs.

- **Code refs / discovery gate (Check 18):** Known exact refs from §3 Blocks B/C: `27.TranslationDomain/TranslationMachine.cs:45`, `27.TranslationDomain/TranslationMachine.cs:106`, `27.TranslationDomain/TranslationMachine.cs:384`, `27.TranslationDomain/TranslationMachine.cs:447`, `27.TranslationDomain/TranslationMachine.cs:197-212`, `27.TranslationDomain/TatoebaPilotLoopRunner.cs:189`, `27.TranslationDomain/TatoebaPilotLoopRunner.cs:658`, `25.ModelServer/Contracts/IModelRepository.cs`, `25.ModelServer/Local/LocalModelRepository.cs`, `25.ModelServer/Remote/RemoteLogicalUnitProxy.cs`, `25.ModelServer/Remote/InMemoryRemoteUnitLocator.cs`. The `LocalTraining/TrainingRunner.cs:*` refs are target anchors after implementation. Promotion is blocked unless speed/throughput and per-unit metrics are concrete, finite, non-null, and non-`UNKNOWN`.

- **Gate B**
  The report `RunnerReport` contains `accuracy_delta > 0`, `held_out_score >= MinHeldOutScore`, `training_duration_ms > 0`, `pairs_per_second > 0`, the per-unit CriticUnit metrics (`precision`, `recall`, `defect_label_accuracy`, `accuracy_delta`, held-out defect-quality) and the per-unit ImproverUnit metrics (`acceptance_rate`, `improvement_delta`, `reward_margin_by_unit`, held-out improvement); all speed/throughput/per-unit fields are non-null, non-`UNKNOWN`, finite and are a part of the `TrainingDecisionGate`/promotion decision. The report also contains `fresh_load_pass = true`, `continue_training_probe_pass = true`, `privacy_schema_quarantine_pass = true`, `dpo_export_reproducible = true`, `schema_compatibility_pass = true`, a non-empty `architect_approval_id`, `promotion_decision = promote`, `upload_ok = true`, `locator_updated = true`, `dpo_export_id`, `dpo_export_manifest_hash`, `dataset_export_hash`, `sourceDbSnapshotId`, `schemaVersion` for training batch/checkpoint/manifest, reviewer/user approval refs, `approvedBy`, current-session work-order ref, model version/checksum, cost, typed stop reason, upload target, rollback locator/plan and quarantine visibility ref. `TrainingApprovalAuthorityGate` accepts only current-session user/architect approval/work-order refs for train/promote/upload and rejects a quoted transcript, an old plan or a stale approvalRef before the start of the training/upload. The locator update is permitted only after a successful upload and all gates. At any fail, including missing/invalid authority refs, speed or per-unit metrics: `promotion_decision != promote`, `upload_ok = false`, `locator_updated = false`, the rollback/quarantine report is created.

- **Tests**
  - Unit: `TrainingRunnerTests`: a mock of `DesignConversionPair`, `CheckpointManager`, `IModelRepository`; a check of the order of the calls and the ban on a Global-only runner call
  - Unit: `TrainingDispatchPolicyTests`: the accepted batches are dispatched to the Personal/Global leg(s) according to the policy, the anonymized signals pass the gates before the Global sync
  - Unit: `TrainingDpoExportReproducibilityGateTests`: the training does not start at a mismatch of the JSONL/manifest hash, a source DB snapshot drift or a non-byte-identical rebuild
  - Unit: `TrainingSchemaCompatibilityMatrixTests`: incompatible `dbSchemaVersion/dpoJsonlSchemaVersion/trainingBatchSchemaVersion/manifestSchemaVersion` block the training or require a backfill
  - Unit: `TrainingApprovalTraceTests`: every training row has `approvalRef/reviewer/decision/timestamp/reason` and the link request→artifacts→labels→DPO→training
  - Unit: `TrainingApprovalAuthorityGateTests`: current-session user/architect approval/work-order refs are accepted; a quoted transcript, an old plan, a stale approvalRef and a cross-session approval are rejected for train/promote/upload
  - Unit: `TrainingAuditTrailCompletenessTests`: `RunnerReport` contains the reviewer/user approval refs, who approved, dataset exportId/hash, model version/checksum, cost, stop reason, upload target, rollback locator/plan and quarantine visibility
  - Integration: a real cycle train → save → promotion gate → upload → locator update → a check of the manifest
  - Ablation: a start without weights → `not_ready`, there is no deterministic answer
  - Fresh-load: after `UploadAsync` a new instance loads the weights through `DownloadAsync` → answers correctly
  - Continue-training: a second start from the saved checkpoint → `accuracy_delta >= 0`, not a cold-start
  - Held-out numeric metrics: `accuracy_delta`, `exact_percent`, `held_out_score` are numeric, not UNKNOWN
  - Unit: `TrainingSpeedMetricsTests`: `training_duration_ms` and `pairs_per_second` are mandatory, numeric, finite, `> 0`, not `UNKNOWN`/null and are saved in `RunnerReport`
  - Unit: `TrainingPerUnitMetricsTests`: the CriticUnit metrics (`precision`, `recall`, `defect_label_accuracy`, `accuracy_delta`, held-out defect-quality) and the ImproverUnit metrics (`acceptance_rate`, `improvement_delta`, `reward_margin_by_unit`, held-out improvement) are present for every trained unit, non-null/non-UNKNOWN and are a part of `RunnerReport`
  - Negative: `TrainingDecisionGateMissingMetricsTests`: the promotion is rejected at absent, null, `UNKNOWN`, NaN/Infinity or inadmissible `training_duration_ms`, `pairs_per_second`, CriticUnit/ImproverUnit per-unit metrics
  - **PASS_AS_HONEST_UNTRAINED_SCAFFOLD**: before the first TrainBatchAsync the unit returns `TRAINING_RUNNER_MISSING`, does not give a deterministic answer, the test checks the absence of a BM25/regex/dictionary answer
  - **PASS_AS_TRAINED_FEATURE**: after a successful RunAsync with `accuracy_delta > 0` and `upload_ok = true` the unit gives a semantic answer confirmed by the held-out numeric metrics

---

### ST-11: continued training on request + upload (R-10; layer: the core + the process)

- **What we do**
  The tenant may request/view the continued training if the UI permits it, but train/promote/upload is performed only in an architect-approved workflow. `RetrainOnDemandOrchestrator` starts the full cycle from the current architect session: current user instruction → bounded train work order → DPO dataset/export selection → authority gate → `TrainBatchAsync` from the current checkpoint → metrics review screen → explicit promotion approval → one upload/promotion gate from ST-10 → if all gates have passed → `UploadAsync` of the new weights to ModelServer. At the next start the EXE (executable file) pulls the new weights through `DownloadAsync`. If any gate has failed, the new weights are NOT published, the locator does not change, the old checkpoint remains active, and the rollback/quarantine visibility is shown to the architect. Quoted old text, a stale approval or an old plan cannot start training/upload.

- **What happens (data flow)**
  Current architect session user instruction → `RetrainingCommandFlowController.CreateBoundedTrainWorkOrder()` → DPO dataset/export selection (`exportId`, manifest hash, JSONL hash, held-out hash) → `TrainingApprovalAuthorityGate.ValidateTrainStart()` → `RetrainOnDemandOrchestrator.RunAsync(RetrainRequest req)` → `DpoDatasetBuilder.BuildAsync` (only the new rows with `timestamp > last_train_timestamp`) → the mandatory architect review/filter through ST-9 → `TrainingRunner.RunAsync` → `DesignConversionPair.TrainBatchAsync` dispatch to the Personal/Global leg(s) by the policy → the metrics review screen shows `RunnerReport`/`RetrainResult`, cost, stop reason, model version/checksum, upload target, rollback locator/plan and quarantine visibility → explicit promotion approval in the current session → `TrainingApprovalAuthorityGate.ValidatePromotionApproval()` → ST-10 one upload/promotion gate → if architect approval + held-out + fresh-load + continue-training + privacy/schema/quarantine + promotion/rollback pass → `IModelRepository.UploadAsync` to ModelServer → locator update → the EXE at its start calls `IRemoteUnitLocator.ResolveAsync` → `DownloadAsync` of the new checkpoint.

- **Files (create/change)**
  - `LocalTraining/RetrainOnDemandOrchestrator.cs`: the orchestrator of the continued training
  - `LocalTraining/Contracts/IRetrainOnDemandOrchestrator.cs`: the contract
  - `LocalTraining/Models/RetrainRequest.cs`: the parameters of the request
  - `LocalTraining/Models/RetrainResult.cs`: the result with the metrics and the decision about the upload
  - `LocalTraining/Workflow/RetrainingCommandFlowController.cs` — current user instruction → bounded train work order → dataset/export selection → metrics review → promotion approval
  - `LocalTraining/UI/RetrainingMetricsReviewView.cs`: the screen of the review of the metrics, authority refs, rollback/quarantine visibility before the promotion approval
  - EXE entry point: add `DownloadAsync` at the start if `last_checkpoint_version < server_version`

- **Algorithm (→ §1)**
  The class `RetrainOnDemandOrchestrator`, the method `RunAsync(RetrainRequest req)`:
  1. Accept only `RetrainRequest` created from the current user instruction in the architect session and from the bounded train work order; source refs from quoted transcript/old plan/stale approval are forbidden.
  2. Perform `TrainingApprovalAuthorityGate.ValidateTrainStart(req.authorityRefs)` before reading the DPO export and before any train.
  3. Request the new rows: `GetDpoRowsAsync({ since: req.LastTrainTimestamp })`.
  4. If `count < req.MinNewRows` → return `OperationResult.Fail("NOT_ENOUGH_NEW_DATA")`.
  5. Build the pairs: `DpoDatasetBuilder.BuildAsync`.
  6. Choose the DPO dataset/export: `exportId`, manifest hash, JSONL hash, held-out hash, sourceDbSnapshotId; a drift/hash mismatch blocks the training.
  7. Wait for the architect's decision in the UI; `SkipManualReview` is forbidden for the train/promote/upload workflow.
  8. Filter: `DpoDatasetFilter.FilterAsync`.
  9. Start the training: `TrainingRunner.RunAsync` with `continue_from_checkpoint = true`.
  10. Show `RetrainingMetricsReviewView`: `RunnerReport`, `RetrainResult`, reviewer/user approval refs, approvedBy, dataset exportId/hash, model version/checksum, cost, stop reason, upload target, rollback locator/plan and quarantine visibility.
  11. Get the explicit promotion approval of the current session; `TrainingApprovalAuthorityGate` rejects quoted old text, an old plan and a stale approvalRef.
  12. If the ST-10 one upload/promotion gate has passed:
     a. `IModelRepository.UploadAsync(new_manifest, new_checkpoint)`.
     b. Update the locator only after a successful upload.
     c. Return `RetrainResult { uploaded = true, locator_updated = true, accuracy_delta, held_out_score, reviewerApprovalRefs, userApprovalRefs, approvedBy, dpo_export_id, dataset_export_hash, modelVersion, modelChecksum, cost, stopReason, uploadTarget, rollbackLocator, rollbackPlanRef, quarantineVisibilityRef }`.
  13. Otherwise: return `RetrainResult { uploaded = false, locator_updated = false, reason = gate_failure, stopReason, rollbackLocator, rollbackPlanRef, quarantineVisibilityRef }`, do not touch the old checkpoint and the locator.
  The EXE at the start:
  1. `IRemoteUnitLocator.ResolveAsync("dcm-model")` → get `server_version`.
  2. If `server_version > local_version` → `IModelRepository.DownloadAsync(manifest)` → load the new checkpoint.

- **Sample code (→ §3)**
  `LocalTraining/RetrainOnDemandOrchestrator.cs:44`, the check of `MinNewRows` and the conditional start
  `LocalTraining/RetrainOnDemandOrchestrator.cs:89`, the conditional `UploadAsync` and the protection from a publication at a failure of held-out
  EXE entry point: `Program.cs:22`, `DownloadAsync` at `server_version > local_version`

- **UML/diagram (Check 18):** `DCM-UML-00 — Class ownership map`, `DCM-MMD-04 — DPO/training/promotion lifecycle`.

- **Documentation/docs (Check 18):** DOC-03 rows `docs/runbooks/dcm-retraining-upload-workflow.md`, `docs/runbooks/dcm-promotion-RUNBOOK.md`, `docs/runbooks/dcm-rollback-RUNBOOK.md`; DOC-04 row `docs/contracts/dcm-model-locator.md`; DOC-05 row `docs/ui/dcm-retraining-upload-workflow.md`.

- **Code refs / discovery gate (Check 18):** Known exact refs from §3 Block C for upload/download/locator: `25.ModelServer/Contracts/IModelRepository.cs`, `25.ModelServer/Local/LocalModelRepository.cs`, `25.ModelServer/Remote/RemoteLogicalUnitProxy.cs`, `25.ModelServer/Remote/InMemoryRemoteUnitLocator.cs`. `LocalTraining/RetrainOnDemandOrchestrator.cs:*` and `Program.cs:22` are target anchors after implementation; if an existing EXE startup/locator pattern is reused, executor must cite exact existing file:line. Upload/locator update remains blocked without current-session train start refs, metrics review, explicit promotion approval, and ST-10 promotion gate pass.

- **Gate B**
  After a successful continued training: the current-session user instruction ref, the bounded train work order ref, the DPO dataset/export selection ref and the explicit promotion approval are recorded; `TrainingApprovalAuthorityGate` has proven that the approval did not come from quoted old text, an old plan or a stale approvalRef; the held-out/fresh-load/continue-training/privacy/schema/quarantine/promotion gates have passed; the metrics review screen was shown; the new weights are uploaded (`upload_ok = true`) to the named ModelServer upload target; the locator is updated only after the upload; the EXE at the next start gets `server_version > local_version` and loads the new checkpoint; `accuracy_delta > 0` on held-out. `RetrainResult` contains the reviewer/user approval refs, who approved, dataset exportId/hash, model version/checksum, cost, stop reason, upload target, rollback locator/plan and quarantine visibility. At a failure of any gate: `uploaded = false`, `locator_updated = false`, the old checkpoint is active, the new weights are absent on the server, the rollback/quarantine visibility is available to the operator/architect.

- **Tests**
  - Unit: `RetrainOnDemandOrchestratorTests`: a mock of all dependencies, a check of the branching logic at a failure of held-out
  - Unit: `RetrainingCommandFlowAuthorityTests`: current user instruction → bounded train work order → DPO export selection → metrics review → explicit promotion approval passes; a quoted old text/stale approval does not start train/upload
  - Unit: `RetrainResultAuditTrailCompletenessTests`: `RetrainResult` contains approval refs, approvedBy, dataset exportId/hash, model version/checksum, cost, stop reason, upload target, rollback locator/plan and quarantine visibility
  - Integration: a real database → build → filter → train → upload → a check of the version on the server
  - Negative: `held_out_score < MinHeldOutScore` → `uploaded = false`, the old checkpoint is intact
  - Negative: `count < MinNewRows` → an immediate `Fail`, the training is not started
  - E2E: the EXE starts → detects a new version → downloads it → works with the new weights
  - Continue-training: the training goes from the existing checkpoint, not from scratch (except for an explicit cold-start)
  - **PASS_AS_HONEST_UNTRAINED_SCAFFOLD**: at `uploaded = false` (there are no valid weights) the EXE honestly returns `NOT_READY`, there is no deterministic stub answer
  - **PASS_AS_TRAINED_FEATURE**: after a successful `uploaded = true` the EXE gives a semantic answer with held-out numeric metrics

---

(The test strategy by branches, the governance block and the coverage matrix are given below as the final plan sections.)

## Stage 4: test strategy by branches

| ST | unit | integration | e2e/host | qa/ux | negative | untrained-honesty | trained-acceptance | regression |
|----|------|-------------|----------|-------|----------|-------------------|--------------------|------------|
| ST-1 Client integration | ✓ payload builder | ✓ xiigen-platform public API mock/stub | ✓ Figma/Canva clients→xiigen-platform public API job polling | ✓ public result/error consumption | ✓ missing apiEndpoint/header | — | — | ✓ contract sync |
| ST-2 FLOW-47 API | ✓ handler/auth/idempotency | ✓ POST/GET job store | ✓ real FLOW-47 host | ✓ HTTP error text | ✓ 400/403/timeout/idempotency replay | — | — | ✓ endpoint contract |
| ST-3 EXE + domain API | ✓ internal HTTP API contract | ✓ DI + mock units | ✓ FLOW-47→EXE→job result | — | ✓ invalid HTTP JSON/weights missing | ✓ scaffold not_ready | ✓ trained weights produce result | ✓ schema round-trip |
| ST-4 Runtime render-QA evidence | ✓ viewportMetadata + safe document + sandbox policy | ✓ Playwright artifacts + exact dimensions/nonblank pixels | ✓ evidence stored in job/DB | ✓ artifact readability + CSS visual sentinel | ✓ blank/timeout/asset quarantine + blocked network/file assets | — | — | ✓ render artifact paths/hashes + DOM/layout/computed-style/asset refs |
| ST-5 Runtime visual diff + LocalTeacher eval | ✓ diff/evidence builder + `JudgeResponse` schema | ✓ pixel diff + provider registry mock | ✓ evidence→Critic/Improver | ✓ evidence images visible in ST-9 | ✓ missing expected export/budget=0/malformed judge/rate-limit | — | — | ✓ no runtime external-AI gate + provider cost/policy trace |
| ST-6 Improvement loop | ✓ tier stop conditions | ✓ mock Critic/Improver | ✓ trained loop improves HTML/CSS | ✓ result/status visible | ✓ maxVisualLoops=0/quarantine | ✓ not_ready on missing weights | ✓ accuracy threshold on held-out sample | ✓ evidence chain + DesignTierPolicy preserved |
| ST-7 SQL DB lineage | ✓ SP parameter mapping + artifact lifecycle + review decisions | ✓ insert/select all fields + artifact refs + JudgeResponse + migrations | ✓ job result persists to DB | — | ✓ missing tenant/schema/artifact hash mismatch/retention expired | ✓ empty dataset status | — | ✓ schema contract + migration compatibility |
| ST-8 DPO builder | ✓ grouping/negative validator + reproducible export | ✓ DB→JSONL+manifest byte-identical rebuild | — | — | ✓ single-row/leakage/missing lineage/artifact ineligible/snapshot drift quarantine | ✓ DATASET_EMPTY | ✓ pair_count/held_out_count + manifest hash gates | ✓ source-disjoint + stable ordering |
| ST-9 Architect usefulness UI | ✓ view model/filter | ✓ review results | ✓ local UI review flow | ✓ comparison images + responsive accessibility | ✓ broken image/internal path hidden | — | — | ✓ screenshot/bounds |
| ST-10 Training lifecycle + promotion gate | ✓ gate ordering + DPO manifest/schema compatibility | ✓ train/save/probe/gate/upload with source snapshot | ✓ fresh-load/continue-training | ✓ architect approval status + approval trace | ✓ held-out/privacy/schema/quarantine/reproducibility fail | ✓ no upload without valid weights | ✓ upload+locator only after all gates | ✓ rollback + schema compatibility |
| ST-11 Retrain/upload workflow | ✓ orchestration branches | ✓ DB→DPO→review→train→gate | ✓ EXE fresh-load after locator update | ✓ workflow docs/UI | ✓ tenant-only request cannot upload | ✓ uploaded=false leaves old weights | ✓ continue-training improves held-out | ✓ locator rollback |
| Check 19 production controls | ✓ service auth/tenant/idempotency/rate-limit contracts | ✓ artifact/license/provider/cost ledgers round-trip | ✓ FLOW-47→EXE cannot bypass controls | ✓ structured telemetry fields | ✓ direct caller/cross-tenant/path traversal/unlicensed/secret leakage/overrun/redaction denials | — | — | ✓ `ProductionControlsGateTests` + no sensitive-data leakage |

**Rule 1.** The trainable and checkpoint-dependent ST-3, ST-6, ST-10, ST-11 must have BOTH passes: `PASS_AS_HONEST_UNTRAINED_SCAFFOLD` (the scaffold honestly reports `not_ready`, there is no deterministic masquerade, a test proves the absence of a hidden BM25/dict/regex as a runtime authority) AND `PASS_AS_TRAINED_FEATURE` (checkpoint + held-out numeric metrics + ablation + fresh-load probe + continue-training probe + e2e through the real host). ST-8 proves DATASET_EMPTY and trained-acceptance through correct DPO rows and not through the runtime inference.

**Rule 2.** The host ST-2: e2e is mandatory through the real endpoint FLOW-47; a helper call or a PowerShell script without a real HTTP host is a narrow intermediate evidence base, not the final gate.

**Rule 3.** The UI ST-9: ux-automation checks the human-readable labels and error messages, accessible names, keyboard focus, the absence of internal ids/codes and internal file paths on the primary path to the user, user-visible comparison images (original/expected design export image, actual render screenshot, diff image), the empty/broken image fallback and the correctness of layout/bounds at mobile/tablet/desktop widths.

---

## Anti-Hidden-Determinism Boundary

This boundary is needed so that the trainable mechanisms do not hide deterministic solutions behind the words "the model decided". The model may propose candidates, scores, defects and corrections. Everything that influences safety, privacy, routing, storage, budget, the publication of the weights and the rollback remains an explicit code gate with a testable result.

### Deterministic-owned

| Area | Owner | Mandatory gate |
|---------|----------|-------------------|
| render QA | deterministic runtime evidence service | configured viewport render artifacts, sandbox policy, stable paths/hashes, reproducible `RenderQaReport` |
| diff generation | deterministic visual diff code | the diff is created from actual/expected artifacts before the handover to the AI judge |
| parsing/routing | deterministic parser/router | schema parse + route decision return a typed `OperationResult` |
| tier budget accounting | deterministic budget policy | the limits of the tier and the loop budget are computed by code, not by a model |
| DB persistence | deterministic repository / stored procedures | insert/select round-trip, migration/schema validation |
| privacy redaction | deterministic redaction allowlist | `PrivacyRedactionValidator` blocks source paths, secrets, raw screenshots, PII |
| validation/schema validation | deterministic validators | JSONL/API/manifest schemas are validated before DPO, training and upload |
| upload/download | deterministic `IModelRepository` code path | `UploadAsync` and `DownloadAsync` check the manifest, locator, version, checksum |
| file paths | deterministic path builder | artifact/checkpoint paths are built by the allowlist, without model-generated paths |
| quarantine routing | deterministic quarantine router | invalid/multi-error/leakage rows go to quarantine only by the code gate |
| promotion gates | deterministic lifecycle gates | `PromotionGate` and `TrainingDecisionGate` decide promote/continue/rollback/quarantine by typed reports, including non-UNKNOWN/non-null `training_duration_ms`, `pairs_per_second` and per-unit CriticUnit/ImproverUnit metrics |
| auth | deterministic auth middleware/policy | tenant/model-architect rights are checked before API, upload, download and rollback |

### Learned-owned

| Area | Permitted role of the model | Limitation |
|---------|-------------------------|-------------|
| `ILearningMachinePair` | stores and applies the trained Personal/Global weights | does not own auth, storage, paths, routing, promotion |
| `ILogicalFlow` | orchestrates the trainable units in the permitted loop | the loop budget and stop/quarantine are decided by the deterministic gate |
| `CriticUnit` | proposes score/defect evidence about the candidate | the score is a signal, not the final authority |
| `ImproverUnit` | proposes an improved HTML/CSS candidate | the candidate passes the render/diff/schema/privacy gates |
| DPO/training/checkpoints/weights | learn on the chosen pairs and save the weights | train/promote/upload go only after the deterministic lifecycle gates |
| candidate HTML/CSS proposals | the model proposes corrections | accepted only after the deterministic validation/render/promotion gates |
| scores/fixes/defect proposals | the model proposes scores, defects, fixes | used as evidence for a gate, not as an independent decision |

### Forbidden-invariants rule

No learned model, prompt, `CriticUnit`, `ImproverUnit`, `ILearningMachinePair` or `ILogicalFlow` can independently decide loop budget, quarantine, schema validity, auth, privacy, file paths, routing, DB persistence, upload/download, rollback or promotion without deterministic code gates. If the model proposes a decision in these areas, it is only input/evidence; the outcome must be accepted or rejected by a typed deterministic gate.

`PromotionGate`, `TrainingDecisionGate`, `UploadAsync`, `DownloadAsync`, model locator updates and rollback are deterministic code paths, never prompt/model decisions. An update of the locator is permitted only after fresh-load, continue-training, held-out metrics, non-UNKNOWN speed/throughput metrics (`training_duration_ms`, `pairs_per_second`), per-unit CriticUnit/ImproverUnit metrics, schema validation, privacy redaction and promotion/rollback gates.

Gate B for this section:
- privacy redaction test: `PrivacyRedactionValidatorTests` proves that raw screenshots/source paths/secrets/PII do not leave the personal scope;
- schema validation test: API payload, DPO JSONL, manifest and checkpoint metadata are rejected at an invalid schema;
- quarantine routing test: invalid, leakage, multi-error and unsafe rows get into quarantine by the deterministic router;
- promotion/rollback test: `PromotionGateTests` and `TrainingDecisionGateTests` prove that `PromotionGate`/`TrainingDecisionGate` choose promote/continue/rollback/quarantine by typed reports, including `training_duration_ms`, `pairs_per_second`, CriticUnit/ImproverUnit per-unit metrics, and not by the prompt text;
- no-shortcut ablation: without trained weights the quality falls or the EXE honestly returns `NOT_READY`; a deterministic shortcut cannot keep the metric.

---

## Governance block of the plan (orchestration)

**Register of requirements → sections of the plan → gate**

| # | Requirement | Section | Gate |
|---|-----------|--------|------|
| R-01 | Reception of the conversion result at the public xiigen-platform host | ST-1, ST-2 | xiigen-platform `POST /conversion/submit` → delegated FLOW-47 job → `202 + jobId/statusUrl`; xiigen-platform `GET /conversion/jobs/{jobId}` |
| R-02 | The host passes the data to the EXE/core API | ST-2, ST-3 | FLOW-47→DesignConversionEXE contract/e2e |
| R-03 | Runtime render QA by `viewportMetadata[]` | ST-4 | configured viewport artifacts + DOM/layout/computed-style/asset reports + `ComparisonEvidence.actualScreenshots` |
| R-04 | Visual diff + eval labeling | ST-5 | full `ComparisonEvidence` built before Critic/Improver; `LabelingEvidence/JudgeResponse` schema and provider cost/policy trace exist only in LocalTeacher/QA evidence path |
| R-05 | Improvement loop | ST-6 | render/diff→Critic→Improver loop; stop/quarantine gates |
| R-06 | SQL database of results and lineage | ST-7 | insert/select all source/candidate/render/diff/verdict/metadata fields |
| R-07 | DPO pairs chosen/rejected/quarantine | ST-8 | source-disjoint held-out + negativeQualityReason + negativeReasonTaxonomy enum + complete evidence |
| R-08 | DPO/training/measurement guides | Documentation deliverables, ST-8/ST-10 | docs readable and schema/test names match |
| R-09 | Usefulness panel of the architect | ST-9 | UI shows usefulness, comparison images, accept/reject/quarantine |
| R-10 | Architect-approved train/promote/upload | ST-10, ST-11 | one promotion gate: architect approval + held-out + non-UNKNOWN `training_duration_ms`/`pairs_per_second` + per-unit CriticUnit/ImproverUnit metrics + fresh-load + continue-training + privacy/schema/quarantine + rollback |
| R-11 | Implementation through bounded sub-agents / core scope | Governance | work orders constrained; no code outside llm_mvp_core scope |
| R-12 | Architectural guides | Documentation deliverables | docs/skills dcm-* stay synchronized |
| R-13 | Decomposition ST-1..ST-11 | ST-1..ST-11 | one canonical ST heading sequence |
| R-14 | Full ST blocks of the plan | ST-1..ST-11 | each ST has what/flow/files/algorithm/Gate B/tests |
| R-15 | No hidden determinism | Anti-Hidden-Determinism Boundary, ST-5/ST-6/ST-10 | no-shortcut ablation + deterministic-owned/learned-owned gates |
| R-16 | The common model in llm_mvp_core | ST-3, ST-10 | checkpoint/manifest/model repository in core |
| R-17 | Thin clients and host | ST-1, ST-2 | clients/host package/route only; no ML logic |
| R-18 | The external AI is permitted only as evidence | ST-5 | `IVisualAiJudgeProvider`/registry only in LocalTeacher/QA; approvalRef/budget/fallback/rate-limit/malformed-output/cost trace; no runtime gate ownership and runtime `externalAiCalls=0` |
| R-19 | Real trainability | ST-10, ST-11 | checkpoint/export/import/fresh-load/continue-training/ablation + measured speed/throughput/per-unit quality metrics |
| R-20 | Production controls / security boundary | Check 19, ST-2/ST-3/ST-5/ST-6/ST-7/ST-8/ST-10 | service auth + tenant/job ownership + idempotency/rate limits; ArtifactAccessPolicy; LicenseAndDataUseGate; ProviderSecurityGate; CostBudgetLedger; OpenTelemetry/log redaction gates |

**Main goal:** a working server-side pipeline design → HTML+CSS with a real trainable `ILearningMachinePair`, architecturally validated DPO pairs, the upload of the weights through `25.ModelServer`, fresh-load and continue-training through `IRemoteUnitLocator`.

**Branch:** `codex/chat-gpt-5.5`: do not switch, do not checkout, do not reset. The verification is the targeted Gate B (table §3). Broad ritual `dotnet test` are forbidden except for the cases of an explicit Gate B or a direct instruction of Luba.

**Role loop:**
```
ARCHITECT_INTERNAL → EXECUTOR (bounded sub-agent) → REVIEW_INTERNAL → ARCHITECT_REPAIR → EXECUTOR_CONTINUE
```
Soft stops, false completions, soft-stop wording = a serious violation (−1000). Commit/push = a checkpoint, not a stop.

**Skills and guides:**
- Planning: `planning-session-startup-SKILL`, `plan-review-SKILL`, `trainable-architecture-decision-SKILL`, `human-readable-architecture-audit-SKILL`
- Guides: `dcm-dpo-construction`, `dcm-training`, `dcm-measurement`
- Code review: `generated-code-review-SKILL` (Layers 1-5), `test-integrity-SKILL`, `implementation-integrity-SKILL`
- Completion: `phase-completion-packager-SKILL`, `verification-before-completion-SKILL`

**Document-RAG (order of the search):** the active plan DCM-v1 → its sections → the dcm-* guides → the 00.Core contracts (`LearningMachineContracts.cs`) → the references `27.TranslationDomain` / `25.ModelServer` / `42.ProjectWikiDomain`.

**State fields of STATE.json:** `goal_reached`, `stop_allowed`, `next_action`, `completion_matrix`, `score_audit`, `hole_register`.

**Anti-loophole register:**
- FC-30 / R4: Teacher-score/Budgeter/SimilarityCache are not a runtime authority → only eval/diag
- Determinism as a masquerade: the scaffold must honestly return not_ready, a test proves it
- Tier ≠ quality: the R-07 gate
- Held-out leakage: the R-10 gate, row-ids are checked
- Exact-memory: there is no exact replay of the training set in the inference
- False completion: the coverage matrix is mandatory before `ARCHITECT_VERDICT_ALLOW_FINAL`

**Model of the sub-agents:** Claude Sonnet (current session model), max reasoning. Every bounded work order contains: `requested_artifact_type`, `allowed_write_scope`, `exact_current_luba_quote`, `forbidden_broad_verification`, `commit_push_authorized=false` (if it is not a commit-only WO), `may_derive_next_phase=false`.

(The documentation deliverables, the coverage matrix and the matrix of the target outcome are given below as the final part of the plan.)

## Documentation deliverables and Gate B

The documentation is a separate deliverable of this phase and not a side comment to the code. At the implementation every new capability must have a human-readable document with an exact path, a section and a Gate B proof: the file is updated, readable, contains the same names API/schema/test as the code contract.

| Document / section | What it must cover | Gate B proof |
|-------------------|--------------------|--------------|
| `docs/skills/dcm-dpo-construction-GUIDE.md` | Building of DPO pairs: chosen/rejected, negative-quality reason, quarantine, held-out split, `sourceDisjointGroup`, the link to `ComparisonEvidence` | The document contains the sections `DPO JSONL`, `negativeQualityReason`, `sourceDisjointGroup`, the names of the tests `DpoDatasetBuilderTests` / `NegativeQualityValidatorTests` match the matrix |
| `docs/skills/dcm-training-GUIDE.md` | Training and lifecycle: train, export, import, fresh-load, continue-training, checkpoint, manifest, upload through `IModelRepository.UploadAsync` | The document contains the sections `Training run`, `Export/Import`, `FreshLoadProbeAsync`, `ContinueTrainingProbeAsync`, `UploadAsync`; the names of the gate tests match ST-10 |
| `docs/skills/dcm-measurement-GUIDE.md` | Measurement of the quality: held-out accuracy_delta, no-shortcut ablation, visual evidence, leakage checks, promotion metrics | The document contains the sections `Held-out measurement`, `Ablation`, `Leakage check`, `Promotion metrics`; the names `AblationRunner.RunNoShortcutEval` and `PromotionGateTests` match the plan |
| `docs/api/dcm-conversion-submit.md` | Server intake API: `POST /conversion/submit`, payload, response, errors, auth headers, tier headers | The document contains the sections `Endpoint`, `Payload`, `Response`, `Errors`, `Auth`, `Tier headers`; the fields `X-Tenant-Id`, `X-Idempotency-Key`, `If-Match`, `X-Design-Tier`, `X-Loop-Budget` match the API tests |
| `docs/integrations/FigmaToCode-design-gen-DCM.md` | Caller integration for `FigmaToCode-design-gen`: exact payload (`sourcePlatform=figma`, Figma design/source tree, generated HTML+CSS/result, original screenshots/exports, viewport metadata, tenant/user/tier, idempotency, correlation/request id), public endpoint only, polling, public result contract (`improvedHtml`, `improvedCss`, comparison images/diff refs, quality metrics/defects), statuses `queued|running|succeeded|failed|not_ready`, platform error envelope | The document contains the path of the client `FigmaToCode-design-gen/src/ui/components/ai-enhance/AIService.ts`, endpoint `/conversion/submit`, the full payload/result/error contract and the names `FigmaToCodeDcmClientContractTests` + Figma public API mock/stub integration smoke |
| `docs/integrations/CanvaToCode-DCM.md` | Caller integration for `CanvaToCode`: exact payload (`sourcePlatform=canva`, Canva source tree/export model, generated HTML+CSS/result, original screenshots/exports, viewport metadata, tenant/user/tier, idempotency, correlation/request id), public endpoint only, polling, public result contract (`improvedHtml`, `improvedCss`, comparison images/diff refs, quality metrics/defects), statuses `queued|running|succeeded|failed|not_ready`, platform error envelope | The document contains the path of the client `CanvaToCode/src/canva-adapter.ts` / `src/app.tsx`, endpoint `/conversion/submit`, the full payload/result/error contract and the names `CanvaToCodeDcmClientContractTests` + Canva public API mock/stub integration smoke |
| `docs/runbooks/dcm-render-qa-RUNBOOK.md` | Runbook render QA: Playwright, configured viewport matrix, render sandbox, artifact paths, diagnostics of empty PNG/timeout/asset failures | The document contains the path example `artifacts/design-conversion/{requestId}/render/{candidateId}/{viewport}/screenshot.png`, `dom.json`, `layout-bounds.json`, `computed-styles.json`, `asset-report.json` and the test `RuntimeRenderEvidenceServiceTests` |
| `docs/runbooks/dcm-visual-ai-judge-RUNBOOK.md` | Runbook visual AI judge: when to call the external AI, budget=0, the evidence-only status, approvalRef, provider fallback/rate-limit/malformed-output/cost trace | The document contains `actualRenderScreenshots[]`, `expectedDesignExports[]`, `diffImages[]`, DOM/layout/computed-style/asset evidence, `approvalRef`, `LabelingEvidence/JudgeResponse` contract, `IVisualAiJudgeProvider`, the tests `RuntimeVisualDiffServiceTests`, `LocalTeacherEvidenceProviderTests`, `VisualAiJudgeProviderContractTests`, `VisualAiJudgeFallbackRateLimitTests`, `VisualAiJudgeMalformedOutputTests`, `ExternalJudgeCostBudgetTraceTests`, `PolicyTraceWriterStopReasonTests` |
| `docs/runbooks/dcm-training-export-import-RUNBOOK.md` | Runbook training/export/import: start of train, export manifest, import, fresh-load, continue-training | The document contains `TrainingRunner`, `FreshLoadProbeAsync`, `ContinueTrainingProbeAsync`, manifest path example |
| `docs/runbooks/dcm-retraining-upload-workflow.md` | Runbook operator/architect workflow: current user instruction in architect session → bounded train work order → DPO dataset/export selection → training → metrics review screen → explicit promotion approval → upload to ModelServer → rollback/quarantine visibility | The document contains authority refs, `TrainingApprovalAuthorityGate`, the ban on a quoted old text/stale approval, dataset `exportId/hash`, approval gates, `RunnerReport`/`RetrainResult` audit fields, upload target, rollback locator/plan, quarantine visibility and the tests `RetrainingCommandFlowAuthorityTests` / `RetrainResultAuditTrailCompletenessTests` |
| `docs/runbooks/dcm-promotion-RUNBOOK.md` | Runbook promotion: held-out gate, privacy/schema gates, locator update, upload order | The document contains `PromotionGate.PromoteOrRollback`, `TrainingDecisionGate`, `IModelRepository.UploadAsync`, the tests `PromotionGateTests` |
| `docs/runbooks/dcm-rollback-RUNBOOK.md` | Runbook rollback: when to roll back locator/checkpoint, how to record the quarantine / rollback report | The document contains `rollback`, `quarantine`, previous locator, rollback report schema and the test `TrainingDecisionGateTests` |
| `docs/contracts/dcm-db-rows.md` | Schema/data contract DB rows: request, candidate, verdict, DPO eligibility, artifact refs, approval/review decisions, `LabelingEvidence/JudgeResponse`, tenant/tier fields, schemaVersion | The document contains the SQL column names from `ConversionResultsSchema.sql`, `ArtifactRefsSchema.sql`, `ReviewDecisionSchema.sql`, `JudgeEvidenceSchema.sql`, stored procedure names, `approvalRef/reviewer/decision/timestamp/reason`, migration/backfill rules and round-trip test names |
| `docs/contracts/dcm-dpo-jsonl-vector-schema.md` | DPO JSONL/vector schema: prompt/chosen/rejected, `schemaVersion`, `exportId`, source DB snapshot/version, deterministic seed/split, `unitId/internalMachinePart`, `sourcePlatform`, `sourceStructureTreeJson`, `sourceScreenshotRefs`, `candidateHtmlCss/result`, `comparisonEvidence`, `LabelingEvidence/JudgeResponse` refs, `approvalRef`, `negativeQualityReason`, `negativeReasonTaxonomy` enum | The document contains a full JSONL example, allowed taxonomy values, reproducible export manifest/hash example and parser/repro test names `DpoJsonlSchemaTests` / `DpoExportReproducibilityTests` |
| `docs/contracts/dcm-artifact-references.md` | Artifact references: render screenshots, DOM, computed styles, asset report, diff images, expected exports, raw provider refs, retention/expiry/quarantine/purge lifecycle, hash/path/status/training eligibility | The document contains path examples for render/diff/export artifacts, `ArtifactRef` schema, retention policy examples, tombstone behavior and validator test names `ArtifactRetentionLifecycleTests` / `ArtifactHashMismatchQuarantineTests` |
| `docs/contracts/dcm-manifest-schema.md` | Manifest schema: checkpoint, model version, checksums, training data refs, metrics, privacy scope, DPO export manifest, source DB snapshot/version, schema compatibility matrix | The document contains manifest JSON example, DPO export manifest JSON example, `dbSchemaVersion/dpoJsonlSchemaVersion/trainingBatchSchemaVersion/manifestSchemaVersion` compatibility matrix and the tests of the manifest validation/export/import/reproducibility |
| `docs/contracts/dcm-storage-lifecycle.md` | DB/storage lifecycle: artifact retention, expiry, quarantine, purge/tombstone, migration version table, backfill strategy for older rows/path-only artifact refs | The document contains `SchemaMigrationHistory`, `SchemaCompatibilityMatrix`, `BackfillArtifactRefs`, retention classes/status enum, purge order, migration compatibility tests |
| `docs/contracts/dcm-model-locator.md` | Model locator: remote/local locator, fresh-load, previous locator for rollback, version/checksum | The document contains `IModelRepository.DownloadAsync`, locator update order, rollback locator example |
| `docs/ui/dcm-usefulness-review-ui.md` | User/admin/architect docs for the DPO usefulness review UI: score, chosen/rejected, evidence, approve/reject/quarantine | The document contains the sections `UsefulnessReviewPanel`, `DpoDatasetFilter`, visible fields without internal-only IDs |
| `docs/ui/dcm-retraining-upload-workflow.md` | User/admin/architect docs for the retraining/upload workflow: select rows, train, measure, approve, upload, rollback | The document contains workflow steps, taxonomy/evidence-aware DPO selection summary, metrics review screen, required current-session approvals, `TrainingApprovalAuthorityGate`, `UploadAsync`, held-out gate, upload target, rollback path and quarantine visibility |
| `docs/discovery/dcm-platform-endpoint-location.md` | Pre-execution discovery for `C:\Projects\xiigen-platform-dot-net-angular`: the exact location of the platform endpoint, routing/module registration, auth/tenant/tier middleware, API docs/OpenAPI source, tests | The document exists before the platform implementation, contains the fields `endpoint_file_path`, `routing_or_module_registration_path`, `auth_tenant_tier_middleware_path`, `api_docs_or_openapi_path`, `tests_path`; no field is `UNKNOWN`; ST-1/ST-2 implementation blocked until this row passes |

Gate B for the documentation:
- `DocumentationCoverageTests` checks the presence of every document from the table, non-empty mandatory sections and a readable Markdown.
- `DocumentationContractNameTests` verifies that the docs give the same endpoint/schema/test names: `/conversion/submit`, `DpoDatasetBuilderTests`, `DpoExportReproducibilityTests`, `RuntimeRenderEvidenceServiceTests`, `RuntimeVisualDiffServiceTests`, `ArtifactRetentionLifecycleTests`, `MigrationCompatibilityTests`, `PromotionGateTests`, `TrainingDecisionGateTests`.
- `DocumentationApiSchemaSyncTests` compares the payload/response/errors/auth/tier headers with the API schema and the integration tests.
- `DocumentationRunbookSmokeTests` checks that the runbooks contain path examples for render artifacts, DPO JSONL, DPO export manifest/hash, artifact retention/quarantine/purge, schema migration/backfill, model locator, promotion, retraining/upload workflow, authority refs, rollback and quarantine visibility.
- `DocumentationReferenceCoverageTests` verifies that the section `Check 17 — Reference Coverage / Docs Coverage Repair` contains every required reference path from Check 17 and that a concrete ST/deliverable mapping plus executor extraction requirement is given for every path.
- `DocumentationPlatformDiscoveryGateTests` verifies that `docs/discovery/dcm-platform-endpoint-location.md` or the discovery section of the same name exists before platform work, contains all required output fields, and Gate B blocks the ST-1/ST-2 platform implementation if the exact platform paths are unknown.

## Coverage matrix (Completion Coverage Matrix)

| R-ID | ST/section | Gate | Proof | Status |
|------|-----------|------|----------------|--------|
| R-01 Reception of HTTP at the public host | ST-1, ST-2 | Gate B: xiigen-platform `POST /conversion/submit` payload contains `sourcePlatform`, `designTree/sourceTree`, generated HTML+CSS/result, `designScreenshots[]`, `expectedDesignExports[]`, `viewportMetadata[]`, tenant/user/tier, idempotency key, caller correlation/request id | xiigen-platform returns `202 + { jobId, statusUrl, correlationId }` after delegated FLOW-47 job creation; Figma/Canva clients poll xiigen-platform `GET /conversion/jobs/{jobId}` and consume public result/error contract only | PLAN-ONLY |
| R-02 Host→core | ST-2, ST-3 | Gate B: FLOW-47 calls DesignConversionEXE internal HTTP API and persists job result | EXE internal HTTP API contract and FLOW-47 job-store round-trip | PLAN-ONLY |
| R-03 Render by `viewportMetadata[]` | ST-4 | Gate B: configured viewport artifacts are created, sandbox blocks network/file by default, CSS visual sentinel passes, blank/timeout/asset failures quarantine with diagnostics, and refs are present in `ComparisonEvidence.actualScreenshots` plus DOM/layout/computed-style/asset fields | RuntimeRenderEvidenceService + RenderSandboxPolicy + artifact refs | PLAN-ONLY |
| R-04 Visual diff + eval labeling | ST-5 | Gate B: `ComparisonEvidence { actualScreenshots, expectedExports, diffImages, domSnapshots, layoutBounds, computedStyles, assetReport, defects }` exists before Critic/Improver; `LabelingEvidence/JudgeResponse` schema exists for LocalTeacher/QA evidence only | RuntimeVisualDiffService; LocalTeacherEvidenceProvider evidence-only labels; `IVisualAiJudgeProvider`/registry contract | PLAN-ONLY |
| R-05 Improvement loop | ST-6 | Gate B: render/diff evidence → Critic → typed ImproverOutput → deterministic validators/gates → best-candidate selector; typed stopReason + rollback/quarantine conditions | ImprovementLoopFlow preserves evidence, candidate lineage, PolicyTrace, result contract and all attempts each iteration | PLAN-ONLY |
| R-06 SQL database storage | ST-7 | Gate B: round-trip insert/select for all source/candidate/render/diff/verdict/metadata fields plus artifact lifecycle, approval decisions, JudgeResponse metadata/cost/policy trace, schemaVersion/migrations | ConversionResults schema + ArtifactRef hash/path/status/trainingEligibility + retention/quarantine/purge ledger + ReviewDecisionRows + JudgeEvidenceRows + MigrationCompatibilityTests | PLAN-ONLY |
| R-07 DPO pairs | ST-8 | Gate B: JSONL parse; schema contains source/candidate/render/diff/evidence/chosen/rejected/approval/JudgeResponse/negativeQualityReason/negativeReasonTaxonomy/usefulness metadata; repeated build from same DB snapshot/version/seed produces identical JSONL and manifest | DpoDatasetBuilder; DpoExportReproducibilityTests; DpoExportManifestHashTests; DominantErrorClassifier maps visual/diff defects to allowed taxonomy; NegativeQualityValidator accepts realistic near-miss and quarantines trivial-broken/multi-error/leakage; source-disjoint held-out; chosen/rejected from evidence/NegativeQualityValidator, not usefulness_score | PLAN-ONLY |
| R-08 DPO/training/measurement guides | Documentation deliverables, ST-8/ST-10 | Gate B: files exist, readable, schema/test names match plan | docs/skills/dcm-* and documentation contract tests | PLAN-ONLY |
| R-09 Usefulness panel | ST-9 | Gate B: architect sees usefulness, taxonomy badges, comparison images, evidence health/artifact status, filters by decision/taxonomy/usefulness/evidence/artifact, accept/reject/quarantine/needs-more-evidence controls and each decision persists `approvalRef/reviewer/decision/timestamp/reason` plus taxonomy/health/status | UsefulnessReviewPanel; DpoDatasetFilter; DpoReviewPrioritySorterTests; DpoEvidenceHealthDisplayTests; ReviewDecisionPersistenceTests; DB review decision refs feed ST-8/ST-10 | PLAN-ONLY |
| R-10 Architect train/promote/upload | ST-10, ST-11 | Gate B: one promotion gate requires current-session authority refs, architect approval, held-out pass, non-UNKNOWN/non-null `training_duration_ms` and `pairs_per_second`, per-unit CriticUnit metrics (`precision`, `recall`, `defect_label_accuracy`, `accuracy_delta`, held-out defect-quality), per-unit ImproverUnit metrics (`acceptance_rate`, `improvement_delta`, `reward_margin_by_unit`, held-out improvement), fresh-load, continue-training, privacy/schema/quarantine, reproducible DPO export, schema compatibility, audit trail and rollback plan | TrainingApprovalAuthorityGate; PromotionGate.PromoteOrRollback; TrainingDecisionGate; TrainingApprovalAuthorityGateTests; TrainingAuditTrailCompletenessTests; RetrainingCommandFlowAuthorityTests; RetrainResultAuditTrailCompletenessTests; UploadAsync only after pass; locator update last | PLAN-ONLY |
| R-11 Sub-agent/core governance | Governance | Gate B: bounded work orders, no product logic outside allowed scope | Governance block; commit/push boundaries | PLAN-ONLY |
| R-12 Architect guides | Documentation deliverables | Gate B: guides correspond to implementation contracts | docs/skills/dcm-* sync tests | PLAN-ONLY |
| R-13 Decomposition ST | ST-1..ST-11 | Gate B: exactly one canonical ST-1..ST-11 heading sequence | duplicate ST heading scan | PLAN-ONLY |
| R-14 Full blocks of the plan | ST-1..ST-11 | Gate B: each ST has what/flow/files/algorithm/Gate B/tests | ST body readback | PLAN-ONLY |
| R-15 No determinism | Anti-Hidden-Determinism Boundary, ST-5/ST-6/ST-10 | Gate B: forbidden-invariants + no-shortcut ablation + privacy/schema/quarantine/promotion tests | Deterministic-owned vs Learned-owned tables; no model decision as final authority | PLAN-ONLY |
| R-16 The common model in the repo | ST-3, ST-10 | Gate B: checkpoint/manifest/model repository in llm_mvp_core | IModelRepository; manifest; export/import | PLAN-ONLY |
| R-17 Thin clients/host | ST-1, ST-2, Check 17 discovery | Gate B: clients and host package/route only, no ML logic; `docs/discovery/dcm-platform-endpoint-location.md` records exact platform endpoint/routing/auth-docs/tests paths before platform implementation | thin client tests + FLOW-47 boundary tests + `PlatformEndpointDiscoveryGateTests`; implementation blocked if any exact platform path is unknown | PLAN-ONLY |
| R-18 The external AI is permitted | ST-5 | Gate B: external AI uses approvalRef/budget, provider fallback/rate-limit/malformed-output/cost trace and is LocalTeacher/QA evidence-only | no runtime external-AI gate; runtime `externalAiCalls=0` | PLAN-ONLY |
| R-19 Real trainability | ST-10, ST-11 | Gate B: fresh-load+continue-training+held-out + non-UNKNOWN speed/throughput/per-unit metrics + promotion/rollback + no-shortcut ablation | `PromotionGate`, `TrainingDecisionGate`, `UploadAsync`, `DownloadAsync`, locator updates and rollback remain deterministic code paths; missing/invalid `training_duration_ms`, `pairs_per_second`, CriticUnit or ImproverUnit metrics reject promotion | PLAN-ONLY |
| R-20 Production controls / security boundary | Check 19, ST-2/ST-3/ST-5/ST-6/ST-7/ST-8/ST-10/ST-11 | Gate B: internal API service auth/tenant ownership/idempotency/rate-limit/direct-caller denial; artifact tenant-scoped access/signed expiry/path traversal/no raw paths; license allowlist/quarantine before DPO/training/provider calls; provider secret-manager/redaction/hash-ref only; cost budget ledger overrun/fallback/idempotency; structured telemetry with redaction | `InternalDesignConversion*Tests`, `ArtifactAccessPolicy*Tests`, `LicenseAndDataUseGate*Tests`, `ProviderSecurityGate*Tests`, `CostBudgetLedger*Tests`, `DcmTelemetry*Tests`, and `ProductionControlsGateTests`; logs/traces/audit/errors contain no PII/secrets/raw paths/screenshots/raw provider payloads/full HTML/CSS | PLAN-ONLY |
| DOC-01 DPO/training/measurement guides | Documentation deliverables | Gate B: `DocumentationCoverageTests` + `DocumentationContractNameTests` confirm that `docs/skills/dcm-dpo-construction-GUIDE.md`, `docs/skills/dcm-training-GUIDE.md`, `docs/skills/dcm-measurement-GUIDE.md` are readable and contain the DPO/training/measurement sections | The names `DpoDatasetBuilderTests`, `AblationRunner.RunNoShortcutEval`, `PromotionGateTests` match between the docs and Gate B | PLAN-ONLY |
| DOC-02 API and caller docs | Documentation deliverables, ST-1/ST-2/ST-6, Check 17 references | Gate B: `DocumentationApiSchemaSyncTests` compares `docs/api/dcm-conversion-submit.md`, `docs/integrations/FigmaToCode-design-gen-DCM.md`, `docs/integrations/CanvaToCode-DCM.md` with the endpoint `/conversion/submit`, payload/response/errors/auth/tier/idempotency/correlation headers, public result contract and caller tests; `DocumentationReferenceCoverageTests` verifies every Check 17 reference path maps to ST/deliverable/extraction | The docs name `X-Tenant-Id`, `X-User-Id`, `X-Idempotency-Key`, `X-Correlation-Id`/`X-Request-Id`, `If-Match`, `X-Design-Tier`, `X-Loop-Budget`, `202 + jobId/statusUrl/correlationId`, statuses `queued|running|succeeded|failed|not_ready`, `improvedHtml`, `improvedCss`, comparison images/diff refs, quality metrics/defects, platform error envelope, `FigmaToCodeDcmClientContractTests`, `CanvaToCodeDcmClientContractTests`, and the Check 17 reference coverage table | PLAN-ONLY |
| DOC-03 Runbooks | Documentation deliverables, ST-3/ST-4/ST-10/ST-11 | Gate B: `DocumentationRunbookSmokeTests` confirms the runbooks for render QA, visual AI judge, training/export/import, retraining/upload workflow, promotion, rollback | The path examples and the flow names match: internal HTTP API, render artifacts, visual evidence, `TrainingRunner`, `FreshLoadProbeAsync`, `ContinueTrainingProbeAsync`, `TrainingApprovalAuthorityGate`, `PromotionGate.PromoteOrRollback`, upload target, rollback locator, quarantine visibility | PLAN-ONLY |
| DOC-04 Schema/data contracts | Documentation deliverables, ST-6/ST-7/ST-8/ST-10/ST-11 | Gate B: the schema docs are readable and match the DB rows, the DPO JSONL/vector schema, artifact refs/lifecycle, reproducible DPO manifests, migration compatibility, model locator | The docs contain `ConversionResultsSchema.sql`, `ArtifactRefsSchema.sql`, `ReviewDecisionSchema.sql`, `JudgeEvidenceSchema.sql`, DPO JSONL fields, artifact path/hash/status examples, retention/quarantine/purge policy, DPO export manifest JSON, schema compatibility matrix, `IModelRepository.DownloadAsync` locator contract | PLAN-ONLY |
| DOC-05 User/admin/architect docs | Documentation deliverables, ST-9/ST-10/ST-11 | Gate B: the UI/workflow docs cover the DPO usefulness review UI and the retraining/upload workflow, including the approval authority gate, audit trail, approval and rollback | The docs contain `UsefulnessReviewPanel`, `DpoDatasetFilter`, taxonomy/evidence filters, `TrainingApprovalAuthorityGate`, metrics review screen, `PromotionGate`, approve/reject/quarantine, train→measure→approve→upload→rollback/quarantine visibility | PLAN-ONLY |
| DOC-06 Check 17 reference/discovery docs | Check 17 reference coverage, ST-1/ST-2 platform discovery | Gate B: `DocumentationReferenceCoverageTests` + `DocumentationPlatformDiscoveryGateTests` confirm that the required reference table and platform discovery artifact/section exist before platform implementation | Every required path is present with concrete ST/deliverable mapping and executor extraction requirement; `docs/discovery/dcm-platform-endpoint-location.md` includes `endpoint_file_path`, `routing_or_module_registration_path`, `auth_tenant_tier_middleware_path`, `api_docs_or_openapi_path`, `tests_path`; any UNKNOWN blocks platform implementation | PLAN-ONLY |

> **Note:** the plan is executed only after Luba's explicit approval in the current dialogue; until then all statuses are PLAN-ONLY, not an execution. The guides R-08/R-12 are the only artifacts already CREATED (`docs/skills/dcm-*`).

---

## Matrix of the target outcome (Target Outcome — FC-33)

| Luba's literal result | Observable final state | Work orders (ST) | Evidence gates | Negative evidence ("not achieved" if…) |
|---------------------------|-------------------------------|----------------------|----------------------|----------------------------------------------------|
| A fully functional pipeline design→HTML+CSS | An HTTP request with `sourcePlatform = figma|canva|other`, `designTree/sourceTree`, generated HTML+CSS/result, `designScreenshots[]`, `expectedDesignExports[]`, `viewportMetadata[]`, tenant/user/tier, idempotency/correlation, tier context passes through ST-1..ST-6; the caller gets `improvedHtml` + `improvedCss` + comparison/diff/quality evidence only through the xiigen-platform public job API `GET /conversion/jobs/{jobId}` | ST-1,ST-2,ST-3,ST-4,ST-5,ST-6 | e2e test: xiigen-platform `POST /conversion/submit` → delegated FLOW-47 → DesignConversionEXE/internal model API → ImprovementLoopFlow → render QA actual screenshots → expected export diff → ComparisonEvidence → Critic/Improver → HTML/CSS → xiigen-platform `GET /conversion/jobs/{jobId}`; Gate B of every ST is passed, Figma/Canva caller tests consume public result/error contract | The request does not reach the improved result; the caller calls the internal model API; the result is returned not through xiigen-platform `GET /conversion/jobs/{jobId}`; the host contains algorithmic logic; the payload loses design/source/viewport/tenant/user/tier/idempotency/correlation evidence; OperationResult.Fail at e2e |
| A real trainable model: backup/export/import/share/continue-training | TrainingRunner saves the checkpoint through DesignConversionPair; UploadAsync uploads the Global checkpoint to IModelRepository after the gates; fresh-load → the inference works; continue-training improves the metric | ST-10,ST-11 | ablation: without the weights the accuracy falls; fresh-load from the checkpoint: the accuracy is restored; continue-training: accuracy_delta>0 on held-out; `training_duration_ms` and `pairs_per_second` non-UNKNOWN; per-unit CriticUnit/ImproverUnit metrics are present and take part in the promotion decision; manifest+locator pass the round-trip | The quality does not fall without the weights (= a deterministic masquerade); fresh-load does not restore the metric; continue-training does not improve held-out; speed/throughput or per-unit metrics are absent/UNKNOWN/null, but the promotion passes |
| The growth of the conversion quality is proven | On the held-out sample (not the training one) accuracy_delta>0 train-vs-control; the DPO pairs are correct and contain sourcePlatform/sourceStructureTreeJson/sourceScreenshotRefs/candidateHtmlCss/comparisonEvidence/negativeQualityReason/negativeReasonTaxonomy | ST-8,ST-10 | held-out accuracy_delta>0; the DPO JSONL is valid; the taxonomy value is permitted; the near-miss rejected is not trivial-broken/multi-error/leakage; there is no leakage (the test rows are not in train); `ComparisonEvidence` is preserved from visual evidence to DPO; chosen/rejected are based on evidence/NegativeQualityValidator; CriticUnit/ImproverUnit per-unit held-out metrics confirm the quality by unit | There is no growth on held-out; leakage is detected (test = train); accuracy_delta≤0; a DPO row does not contain the mandatory visual/source/taxonomy fields; per-unit quality metrics are absent or do not influence the promotion |
| The architect checks the DPO and uploads the weights | UsefulnessReviewPanel shows the usefulness score and chosen/rejected; PromotionGate blocks UploadAsync without architect approval and the full lifecycle gate; the upload only after one promotion gate | ST-9,ST-10,ST-11 | The architect sees the record in the panel; UploadAsync is called only after architect approval, held-out, fresh-load, continue-training, privacy/schema/quarantine and promotion/rollback pass; the locator is updated last | The DPO is not visible to the architect; the upload takes place without the full gate; UploadAsync is called automatically without the architect |

---

END OF PLAN v1 (PLAN-ONLY). Execution only after Luba's explicit approval in the current dialogue.

## Addition: strengthenings from the comparison with the previous plan

The source is the previous plan `DESIGN-CONVERSION-SERVER-ILEARNINGMACHINE-PLAN-v1.md` (another model, host xiigen-platform). ONLY the compatible engineering details are taken; the architecture of DCM (xiigen-flows FLOW-47, EXE core, ILearningMachinePair, Critic/Improver, Teacher eval-only) is NOT changed. What conflicts (old host stack, old "NOT AUTHORIZED" lock) is NOT transferred.

### Strengthening of ST-8 (building of the DPO)
- **DesignDpoRow**: the JSONL schema of the fields: prompt, chosenResponse, rejectedResponse, rowClass, `negativeReasonTaxonomy` + provenance hashes (sourceHash, renderHash, diffHash: SHA-256), sourceDisjointGroup.
- **NegativeQualityValidator**: the rules of rejecting the negatives: pass only an evidence-backed near-miss; reject/quarantine garbage/trivially broken negatives, multi-error, identical chosen/rejected, label-leakage; explicit criteria of a high-quality near-miss.
- **DesignDpoRowRouter**: the routing of a row: accepted / heldOut / quarantine with explicit criteria.
- **DominantErrorClassifier**: exactly one dominating defect per pair and the mapping into the allowed `negativeReasonTaxonomy`; multi-error → quarantine (not reject).
- **sourceDisjointGroup**: a context field: prevents the source-bleed between train and held-out.

### Strengthening of ST-4/ST-5 (Teacher / render-QA / AI judge)
- **RenderQaReport**: fixed paths/hashes of the artifacts for every configured viewport: `artifacts/design-conversion/{requestId}/render/{candidateId}/{viewport}/screenshot.png`, `dom.json`, `layout-bounds.json`, `computed-styles.json`, `asset-report.json`, plus the statuses `render_timeout`, `blank_render`, `asset_resolution_failed` and quarantine diagnostics.
- **ApprovalBoundVisualEvidence**: an external AI proof = evidence-only, requires `approvalRef`; by itself it does NOT pass the visual-QA.
- **CandidateTrace**: the fields of the candidate: checkpointRef, promptTraceHash, modelUnitIds (for the link with the DPO).

### Strengthening of ST-10 (training / lifecycle)
- **AblationRunner.RunNoShortcutEval**: a run on heldOutWithoutSourceIds; proves that the model does not win at the expense of deterministic id shortcuts. The PASS condition: the accuracy must not hold without the trained weights.
- **FreshLoadProbeAsync / ContinueTrainingProbeAsync**: the import of the checkpoint into a NEW instance of the machine BEFORE the promotion; the portability is checked separately from the accuracy.
- **TrainingDecisionGate**: the enum of the outcomes: promote-candidate / continue / rollback / quarantine; a separate type of report for every decision. The gate accepts promote only if `training_duration_ms`, `pairs_per_second`, the CriticUnit metrics (`precision`, `recall`, `defect_label_accuracy`, `accuracy_delta`, held-out defect-quality) and the ImproverUnit metrics (`acceptance_rate`, `improvement_delta`, `reward_margin_by_unit`, held-out improvement) are present, finite, non-null and non-`UNKNOWN`; missing/invalid metrics → rollback/quarantine, without a upload/locator update.
- **PromotionGate.PromoteOrRollback**: update the locator ONLY when all lifecycle gates + fresh-load + continue-training have passed.

### Strengthening of ST-11 (sync / continued training / privacy)
- **PrivacyRedactionValidator**: what does NOT leave the device: source paths, tenant secrets, raw screenshots, personal identifiers.
- **AnonymizedDesignSignal**: the allowlist of the fields for the global-sync (excludes raw screenshots/text/PII).
- **CorrectionNormalizer**: a normalised edit: target node/ref, expected visual change, approval scope, privacy scope.
- **Endpoint** `POST /api/design-conversion/models/{candidateId}/promotion-decisions`: the contract of the promotion decisions.

### Strengthening of ST-6 / the tier policy
- **LoopBudgetTracker.ShouldContinue**: the stop conditions: quality floor / budget exhausted / user approval required / quarantine; **PolicyTraceWriter.Record** at every decision (with artifact refs): verifiability.
- **DesignTierPolicy**: an explicit runtime policy Free/Paid/Pro. For every tier `accuracyTarget`, `maxVisualLoops`, `maxCostPerUser`, `stopConditions` and the invariant `externalAiCalls = 0` are set. Free: a low/basic `accuracyTarget`, `maxVisualLoops = 0..1`, a strict `maxCostPerUser`, stopConditions = budget exhausted / pixel-only verdict / user upgrade required. Paid: a medium `accuracyTarget`, several visual loops, a fixed cost cap, stopConditions = target reached / maxVisualLoops / cost cap. Pro: a high `accuracyTarget`, extended loops, an increased cost cap, stopConditions = target reached / maxVisualLoops / maxCostPerUser / manual approval required. The budgets of the calls of the external visual AI are described only in the LocalTeacher/QA labeling/training evidence pipeline, not in the runtime loop.

### Strengthening of the governance (anti-determinism)
- **Hidden Determinism Guard**: a standing table allowed/forbidden for every deterministic mechanism (render, diff, parser, tier): where it is admissible (labeling/eval) and where it is forbidden (runtime authority of the trainable branch).

(These strengthenings are integrated into the corresponding STs at the implementation; the conflicting part of the old host stack is deliberately excluded.)
