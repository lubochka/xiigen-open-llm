# DCM. Plan: server-side conversion of a design → HTML+CSS with a trainable ILearningMachine

<!-- AGENT-MODEL-PREFERENCE-20261126 -->
**Current model policy:** prefer **Astra 6 Extra High / Opus 5 Extra High**, with the already-authorized available-model fallback in [Agent model policy](../AGENT-MODEL-POLICY.md). The `gpt-6-astra` / `xhigh` fields below are the default available example; use the actual supported model ID and effort resolved by that policy. This policy supersedes older fixed-model and downgrade-stop clauses for this assignment. Record a fallback instead of blocking for renewed permission; preserve historical execution identities.
<!-- /AGENT-MODEL-PREFERENCE-20261126 -->
## (v1, PLAN-ONLY + PARTIALLY MERGED IN CODE AS HONEST UNTRAINED SCAFFOLD: trained-feature not proven · PHASED structure of execution Phase 0..12)

- **Version:** 1.0
- **Status:** PARTIALLY MERGED IN CODE AS HONEST UNTRAINED SCAFFOLD; PLAN-ONLY LOCK REMAINS; NOT AUTHORIZED AS TRAINED FEATURE.
- **Branch:** `DesignToCode`
- **Structure of execution:** a strict phase sequence **Phase 0 → Phase 12**. The hierarchy of the numbering is continuous: **Phase N → sub-Phase N.M → sub-step N.M.K**. Every phase is fully completed by its own "Completion Gate of Phase N" before the next one starts. The currently active phase/sub-Phase/sub-step are visible in the section "Progress board / Execution Tracking" (directly below). The existing anchors `ST-1..ST-11` (decomposition of the execution), `§0..§5` (Part A), `R-01..R-20` (register of requirements) and `G-01..G-31` (governance gates) are kept as stable names inside the phases: this is NOT a second numbering system but human-readable labels of phases/sections that the whole document refers to.
**Related guides (do not duplicate, only refer to them):**
- `docs/skills/dcm-dpo-construction-GUIDE.md`: building of DPO pairs
- `docs/skills/dcm-training-GUIDE.md`: training of the model
- `docs/skills/dcm-measurement-GUIDE.md`: measurement of the quality

**Boundary of execution after Luba's approval:** this file stays a plan and
a map of evidence; by itself it is not product evidence and does not
permit direct execution by the parent session. If Luba's current unquoted
command permits the execution, the execution goes only through bounded
sub-agent work orders with an exact scope, without broad verification, without mixing
commit/push groups, and with Gate B evidence on the concrete ST before the claim `done`.

**Governance compatibility for execution through a sub-agent:** this plan
inherits the Parent Architect Subagent-Only Firewall:

```text
Parent Architect Subagent-Only Firewall
parent local sidecar work ban
read-only verification after a sub-agent packet returns
sub-agent waiting is not a stop
no local non-overlapping work escape
```

The parent/architect session does not become the executor by the fact
that the next step is ready, that the architecture gate has passed or that there is
`next_action`. If Luba's current command requires sub-agent-only/architect-only
execution, any product, governance, skill, protocol, plan, report, data and
code changes are performed only by bounded sub-agent work orders; the parent
after the packet does only review/integration and a separate explicitly assigned
commit/push boundary.

The canonical trainable levels in this plan: `ILearningMachine`,
`ILogicalOrchestrator`, `ILogicalFlow`, `ILogicalUnit`,
`ILearningMachinePair`. Generic forms like `ILearningMachine<TDomain>` or
`ILogicalUnit<TInput,TOutput>` below are only C# contract signatures and do not
add new architectural levels. Any replacement of Dictionary/counter/scorer/KNN
or of a private decision method must name the concrete `ILogicalUnit`, typed
trained state, training method, KNN role, DPO pair construction, affected sets,
tests, lifecycle and the source/license gate.

---

## Map of the phases of execution (Phase 0 → Phase 12)

> The canonical sequence of phases. Every phase is completed IN FULL (its "Completion Gate of Phase N" is green) before the next one starts. The column "Anchors/sections" shows which existing blocks of the document (ST/§/Check/matrices) live inside the phase; this is exactly the renumber: the blocks are reorganized under phases, and their former names are kept as stable labels.

| Phase | Name | Sub-Phases | Anchors/sections of the document |
|---|---|---|---|
| **Phase 0** | Architecture documentation (Part A: the reference basis) | 0.1 §0 UML · 0.2 §5 hierarchy · 0.3 §1 algorithms · 0.4 §2 where the logic is · 0.5 §3 code quotes · 0.6 §4 status | Part A §0, §5, §1, §2, §3, §4 |
| **Phase 1** | Foundations: contracts, scaffold of the domain, type barriers, boundary API/ownership | 1.1 §1.1 boundary API/ownership · 1.2 contracts ILearningMachine/ILogical* · 1.3 scaffold `NN.DesignConversionDomain` · 1.4 type barriers (ConversionResponse/QualityVerdict/TeacherLabelVerdict) | §1.1 (Project Ownership/API Boundary), §3 Block A (contracts), §3 Block F (boundary of types), §0.1 Diagram Index |
| **Phase 2** | Intake: clients → public `xiigen-platform` → internal FLOW-47 intake | 2.1 clients FigmaToCode/CanvaToCode (submit + job-polling) · 2.2 internal intake FLOW-47 + JobStatusStore | ST-1, ST-2 |
| **Phase 3** | EXE core + units: EXE host, Orchestrator/Flow, CriticUnit+ImproverUnit | 3.1 EXE + internal API of the domain + Critic/Improver (honest not_ready) | ST-3 |
| **Phase 4** | Teacher render-QA: safe assembly, sandbox, viewport matrix, stable artifacts+SHA | 4.1 Teacher render-QA | ST-4 |
| **Phase 5** | Teacher visual comparison + AI judge: visual diff, JudgeResponse + provider abstraction | 5.1 Teacher comparison + AI judge | ST-5 |
| **Phase 6** | Improvement cycle: Critic→Improver loop, lineage, previous-best, rollback, stop conditions | 6.1 improvement cycle (Flow) | ST-6 |
| **Phase 7** | DB of results: SQL store, ArtifactRef lifecycle, tenant-RLS, migrations | 7.1 SQL DB of results + ArtifactRef lifecycle | ST-7 |
| **Phase 8** | Construction of DPO: DpoDatasetBuilder, per-unit pairs, negative taxonomy, reproducible export | 8.1 construction of DPO + reproducible export | ST-8 |
| **Phase 9** | Architect's panel (DPO review UI): usefulness + comparison, filters, authority gate, audit | 9.1 panel of the usefulness of DPO (local UI) | ST-9 |
| **Phase 10** | Training + lifecycle: TrainBatchAsync, checkpoint/export/import, fresh-load, continue-training, ablation, promotion | 10.1 training + lifecycle | ST-10 |
| **Phase 11** | Continued training on request + upload of the weights: architect-triggered retrain, held-out gate, UploadAsync/LoadWeightsAsync (there is NO method `DownloadAsync` in `IModelRepository`: loading only through `LoadWeightsAsync`) | 11.1 continued training on request + upload | ST-11 |
| **Phase 12** | Production controls + documentation + final acceptance | 12.1 test strategy by phases · 12.2 Checks (discovery/diagram/R-20) · 12.3 Anti-Hidden-Determinism · 12.4 DOC-deliverables · 12.5 governance block · 12.6 coverage matrix · 12.7 target-outcome e2e · 12.8 strengthenings (codex index) | Stage-4 (test strategy), Stage-5 (Check 17/18/19), Anti-Hidden-Determinism, DOC-01..06, Governance block, Completion Coverage Matrix, Target Outcome Matrix, Addendum/Addendum-2 |

---

## Progress board / Execution Tracking

> This section answers the question "what is happening right now": which Phase/sub-Phase/sub-step is active, WHAT concretely is being solved, how many phases are completed and how many are left. It is updated by the executor at every transition of a sub-step/sub-Phase/Phase (and also when the active gate changes). The source of truth on the fact of the completion of a phase is its "Completion Gate of Phase N" (at the end of the block of the phase) and the fields of `STATE.json` (`goal_reached`/`stop_allowed`/`next_action`/`completion_matrix`).

**Format of the status line (one line, always up to date):**

```text
DCM-PROGRESS | active_phase=Phase N | active_sub_phase=N.M | active_sub_step=N.M.K
            | now_deciding="<what concretely is being solved/done now>"
            | phases_total=13 (Phase 0..12) | phases_done=<count> | phases_left=<count>
            | done_phases=[<list of the completed ones: Phase 0, ...>]
            | current_gate="Completion Gate of Phase N" | gate_status=<NOT_STARTED|IN_PROGRESS|PASSED>
            | next_action="<the next bounded sub-step>"
```

**Rule of updating (Execution Tracking Rule):**
1. On entry into a new Phase N: set `active_phase=Phase N`, `active_sub_phase=N.1`, `active_sub_step=N.1.1`, `current_gate="Completion Gate of Phase N"`, `gate_status=NOT_STARTED`, update `now_deciding`.
2. At every sub-step N.M.K: update `active_sub_step` and `now_deciding` (one phrase: which concrete artifact/decision is in work).
3. Phase N counts as `phases_done` ONLY when its "Completion Gate of Phase N" = PASSED (all its checkable exit conditions are green); then `phases_done += 1`, `phases_left -= 1`, the name of the phase is added to `done_phases`, and the transition to Phase N+1 is permitted. Partial progress inside a phase is NOT a completion of the phase (CLAUDE.md "Partial-progress stop firewall").
4. `phases_total = 13` (Phase 0..12 inclusive). The start state: `phases_done=0`, `phases_left=13`, `active_phase=Phase 0`, `done_phases=[]`.
5. The progress board is a human-readable index for Luba; it does NOT replace the per-phase Gate and `STATE.json` but reflects them. A divergence of the board from the actual gate/STATE is a defect of visibility and is repaired before continuing.
6. **Entry-precondition (a hard link board↔gate, provable):** entry into Phase N is permitted ONLY when `gate_status` of the previous phase = `PASSED` for every Phase 1..12 (for Phase 0 the entry-precondition = Luba's approval). That is, every "Completion Gate of Phase N" carries the line `entry precondition = Completion Gate of Phase (N-1) PASSED` (for Phase 0: `entry precondition = Luba's approval`); the board and the set of gates are linked explicitly, not by implication. A violation of the order (entry into Phase N with a Gate N-1 that is not green) is a defect of execution and is repaired before continuing.
7. **Per-phase DCM-PROGRESS literal (observability, Human-Readable Execution Board Gate).** On entry into every phase the board prints EXACTLY one line of this format (an example for the entry into Phase 3 after a green Gate of Phase 2):

```text
DCM-PROGRESS | active_phase=Phase 3 | active_sub_phase=3.1 | active_sub_step=3.1.1
            | now_deciding="EXE core: EXE host + Orchestrator/Flow + CriticUnit/ImproverUnit (honest not_ready)"
            | phases_total=13 (Phase 0..12) | phases_done=3 | phases_left=10
            | done_phases=[Phase 0, Phase 1, Phase 2]
            | current_gate="Completion Gate of Phase 3" | gate_status=IN_PROGRESS
            | entry_precondition="Completion Gate of Phase 2 = PASSED"
            | next_action="bounded work order for sub-step 3.1.1 (ST-3 EXE + API of the domain)"
```

A similar single line is printed on entry into each of the Phases 0..12 (`phases_done`/`done_phases`/`entry_precondition` are recomputed on the fact of PASSED of the previous gate); the board and the gates are tied together: `phases_done` of the board = the number of phases with `gate_status=PASSED`.

**The current state (PLAN-ONLY, execution not started):**

```text
DCM-PROGRESS | active_phase=Phase 0 | active_sub_phase=0.1 | active_sub_step=0.1.1
            | now_deciding="PLAN-ONLY: the plan is written and restructured into phases; execution not started (waits for the explicit approval by Luba)"
            | phases_total=13 (Phase 0..12) | phases_done=0 | phases_left=13
            | done_phases=[]
            | current_gate="Completion Gate of Phase 0" | gate_status=NOT_STARTED
            | next_action="Get the approval by Luba; then a bounded work order for sub-Phase 0.1 (Part A §0 UML as the reference basis)"
```

---

## Human summary (originally in RU)

We are building a server-side pipeline that turns a design from Figma or Canva into working HTML+CSS. The point is not only the deterministic conversion, which existed before, but that the server learns to do it **better** with every new design. A thin client (a Figma plugin or a Canva app) sends the result of the conversion to **the public addressee, `xiigen-platform`** (`POST /conversion/submit`), and then reads the finished result through **the public job-polling `GET /conversion/jobs/{jobId}`**. The public platform is the outer door for clients; behind it the internal intake/orchestration **FLOW-47** (in `xiigen-flows`) accepts an envelope that the platform has already authenticated and calls the core, the server EXE from llm_mvp_core, through the internal seam (`POST /internal/design-conversion/evaluate`). The core runs the rendering and the evaluation through the internal Teacher, writes the results to the SQL database, and when needed proposes an improved variant of HTML+CSS through the trainable model. The boundary has two levels: `xiigen-platform` = the public API addressee of the clients; `FLOW-47` = the internal intake/orchestration behind this boundary (see §1.1 "Project Ownership / API Boundary Matrix").

Two completely different users work with the system. **The tenant** is the end user of the xiigen platform. They generate conversions through the clients, have their own keys to the external AI and know nothing about the weights of the model. **The architect of the model** is a specialist who has access to the local training project. They open the DPO pairs (with the usefulness score R-09), decide whether to accept them, start the continued training and upload the new weights back to the server through 25.ModelServer.

The data flow looks like this: client (FigmaToCode / CanvaToCode) → **public `xiigen-platform` (`POST /conversion/submit` → `GET /conversion/jobs/{jobId}`)** → internal intake **FLOW-47** (`xiigen-flows`) → EXE core through the internal seam (`POST /internal/design-conversion/evaluate`; Teacher: rendering in 4 resolutions → visual diff → external AI judge → labels chosen/rejected) → SQL DB → local training project (DPO-build → display to the architect with usefulness → train → measure → upload the weights to ModelServer). The active path by which the client reads the result is the public job-polling (`GET /conversion/jobs/{jobId}`), not an outbound callback. The weights of the path return to the EXE at the next start through IModelRepository.LoadWeightsAsync(unitId, serverBaseUrl, localFallbackPath).

This is a **real** trainable model and not a deterministic converter: the model has a saved checkpoint, export/import through a manifest, a fresh-load from ModelServer, a continue-training from an existing checkpoint and an ablation test proving that the quality falls without the trained weights. The teacher is only an instrument for labeling data, it is **not** a runtime authority; the final decision about the improvement of HTML+CSS is taken by ImproverUnit through the trained weights.

---

## Register of requirements (Authority Requirements Ledger)

| ID | Requirement | Layer / subtask | How it is checked |
|----|-----------|-----------------|----------------|
| R-01 | Reception of the result of the conversion (html+css+`designTree`+screenshots) from the client + reading of the result | Two-level boundary (see §1.1): the public addressee of the clients = **`xiigen-platform`** (`POST /conversion/submit` → `GET /conversion/jobs/{jobId}`, job-polling); the internal intake = **FLOW-47** in **xiigen-flows** (behind the public boundary, not called by the client directly). The active path of reading the result is the public job-polling, the callback model is NOT active | Integration test: `POST /conversion/submit` with a correct body (html+css+`designTree`+screenshots) → `202` + `jobId`; then `GET /conversion/jobs/{jobId}` gives the caller-visible status `queued|running|succeeded|failed|not_ready` |
| R-02 | The platform passes the data to the core through the internal intake FLOW-47 → API of the EXE ILearningMachine | `xiigen-platform` (public submit) → internal **FLOW-47** (`xiigen-flows`) → **HTTP to the EXE** (internal seam `POST /internal/design-conversion/evaluate`; EXE = an ASP.NET Minimal API service; a single transport host→core, `ConversionEexClient`, see the block "Transport host→core"). The client/platform do NOT call the internal API of the core directly (§1.1 Forbidden ownership) | Call test: the EXE accepts an internal HTTP request from FLOW-47, returns the EXE response ConversionResponse (≠ the unit verdict QualityVerdict) |
| R-03 | Rendering QA in 4 resolutions (360/768/1280/1920) | Teacher in the core `NN.DesignConversionDomain/Teacher/` (Playwright .NET), called from the EXE | Artifact test: 4 screenshots are saved to a folder at every call |
| R-04 | Visual comparison through an external AI judge (accuracy%/defects) | Teacher → external Claude/OpenAI/Gemini | Test: the call returns the labeling-only `TeacherLabelVerdict` with numeric rawAccuracy (NOT the runtime type QualityVerdict) |
| R-05 | An improvement loop until the quality threshold is reached | ImproverUnit + CriticUnit in ILogicalFlow | E2E test: a design with deliberately bad HTML improves to accuracy ≥ 0.8 |
| R-06 | SQL DB of the results (chosen/rejected, labelled by the Teacher) | Infrastructure: SQL store with stored procedures | Test: after the processing a record appears in the DB with correct labels |
| R-07 | DPO pairs [unit+source+result] with negative candidates | Local training project, DPO-builder | Gate: every pair has chosen, rejected, teaching_point, a normalized source_design_snapshot (NOT a source-ref), and a non-empty unit_internal_state_snapshot without leakage (§10) |
| R-08 | The guides/skills of constructing DPO pairs are written and up to date | `dcm-dpo-construction-GUIDE.md` | The file exists, is documented, the links are correct; AND it is registered in `docs/HOW-TO-USE-SKILLS.md` (index row + activation trigger) by the Maintenance Map "New skill added to docs/skills/" (G-20) |
| R-09 | Showing the DPO with a usefulness score to the architect before training | Local UI of the training project (Desktop/Local) | Manual check: the architect sees the pairs with the usefulness-score |
| R-10 | The architect continues the training and uploads the weights through ModelServer | TrainBatchAsync + IModelRepository.UploadAsync | Runner report: accuracy_delta > 0, checkpoint saved, UploadAsync succeeded |
| R-11 | Implementation through bounded sub-agent work orders; the core is llm_mvp_core | All work orders | Every PR contains only permitted files; the core is in llm_mvp_core |
| R-12 | The guides DPO/training/measurement are written as docs/skills/dcm-*.md | `dcm-training-GUIDE.md`, `dcm-measurement-GUIDE.md` | The files exist and are not empty; AND every one is registered in `docs/HOW-TO-USE-SKILLS.md` (index row + activation trigger); the index files of the skills (document-hierarchy/skill-graph, if there are any) are synchronized (G-20) |
| R-13 | Decomposition into subtasks ST-1..ST-11 with full blocks | The sections of the subtasks ST-1..ST-11 are unfolded below | Every ST has UML + algorithm + code references + gate |
| R-14 | Every subtask is one full block (RU language → UML → algo → code) | Part A §0..§5 for every ST | Reviewed gate: Part A is complete before the executor is started |
| R-15 | No hidden determinism in the position of the runtime authority | CriticUnit / ImproverUnit only through trained weights | Code review: no BM25/regex/dictionary as the final decider |
| R-16 | The common model is stored in llm_mvp_core (R5) | DesignConversionDomain, DesignConversionGlobal | The checkpoint path is inside the repo; UploadAsync = ModelServer in llm_mvp_core |
| R-17 | Thin clients and host (R6): logic only in the core | FigmaToCode, CanvaToCode, xiigen-flows | Code review: the client contains no ML logic; the host only proxies |
| R-18 | The external AI judge is permitted by Luba (R7) | Teacher, call Claude/OpenAI/Gemini | Luba's explicit permission is recorded in this plan |
| R-19 | Real trainability: checkpoint/export/import/locator/fresh-load/continue-training/ablation (R4); **both legs (Personal+Global) are trained on DPO** | DesignConversionGlobal + DesignConversionPersonal lifecycle; training through `DesignConversionPair.TrainBatchAsync(batch, TrainingDispatchPolicy)` (§1 algorithm 5b) | Runner report: each of the 7 items has a test/artifact; `TrainingDispatchReport{personalRows>0, globalRows>0}` proves the training of both legs (`TrainingDispatchPolicyTests`), the runner calls the pair, not Global directly |
| R-20 | Production controls / security boundary (internal-API auth, artifact access, license gate, provider security, cost ledger, observability): an improvement from codex | Check 19 (Stage-5); adapted to `ITenantKeyProvider`/LocalTeacher/DPO sources | `ProductionControlsGateTests` + per-subsystem tests; the internal seam is not directly accessible to the client/platform; keys only through a secret manager; the license gate blocks non-MIT/Apache without approval; the cost ledger denies an overrun (runtime `externalAiCalls=0`) |

### Choice of the host: xiigen-platform vs xiigen-flows

Luba named two candidate repositories of the host, `xiigen-platform-dot-net-angular` and `xiigen-flows-dot-net-angular`. The host must be **thin** (R-06/R-17): only acceptance of the task and forwarding to the EXE core, without algorithmic logic. Below are the comparison and the fixed decision.

| Criterion | `xiigen-platform-dot-net-angular` | `xiigen-flows-dot-net-angular` |
|---|---|---|
| Purpose of the repo | The platform layer: authentication/authorization of tenants, gateway/proxy to the tenant, common services of the platform | A catalogue of isolated flow receivers (`flows/FLOW-NN-.../server/Xiigen.Flow.*`), each one a separate Minimal API for a concrete scenario of receiving data |
| A ready sample of a "learning-loop receiver" | There is no direct sample of receiving a result + starting the training | **There is:** FLOW-38 (`Xiigen.Flow.RagQualityFeedback.Api`): reception of feedback with quality, `X-Idempotency-Key`/`If-Match`, Application/Infrastructure split (see §3 Block D) |
| Neighbouring specialised design flows | None | **There are:** FLOW-31 (analysis of a Figma design), FLOW-41 (Canva adapter `ICanvaWriter`): the same input types `designImage`/`designTree`, the same Application/Infrastructure pattern (see §3 Block D) |
| Isolation of the new scenario | The new code would have to be woven into the common platform layer → a risk that business logic leaks into the platform and that the thinness of the host is violated | The new FLOW-47 is a separate isolated project, does not inherit business logic from anywhere, is easy to keep thin |
| Risk of placing it here | The platform layer is not for receiving domain tasks of conversion; mixing the tenant gateway and the conversion violates the boundary of the layers and the thinness (R-06) | — |

**Decision: FLOW-47 is placed in `xiigen-flows-dot-net-angular` because** it is precisely there that receiver flows of the same class already live (the sample learning-loop receiver FLOW-38 and the neighbouring design flows FLOW-31/FLOW-41), and every flow is isolated in its own Minimal API project, which naturally keeps the host thin (R-06/R-17) and gives a direct sample to copy (§3 Block D).

**Clarification of the two-level boundary (see §1.1).** This decision concerns the placement of the **internal intake** FLOW-47. **The public reception from the client** (`POST /conversion/submit`) and **the public reading of the result** (`GET /conversion/jobs/{jobId}`, job-polling) are placed NOT in FLOW-47 but on the **public platform `xiigen-platform`** (improvement 1): precisely it is the outer door of the clients, authenticates the tenant and routes into the internal FLOW-47. That is, `xiigen-platform` does not "accept a domain task into the platform layer" in the sense of algorithmics (the algorithmics stays in the core `llm_mvp_core`) but serves as the public API addressee/gateway; the domain intake and the call of the core are in FLOW-47. The final chain: `client → xiigen-platform (public submit + job-polling) → FLOW-47 (internal intake) → EXE core`.

**Boundary with xiigen-platform (two-level, see §1.1).** The role of `xiigen-platform-dot-net-angular` in this system is **the public API addressee of the clients** and the platform layer of authentication/authorization/gateway: it issues/validates the token of the tenant, accepts the public `POST /conversion/submit`, gives out the `jobId`, returns the result through the public `GET /conversion/jobs/{jobId}` (job-polling) and routes the reception into the internal flow. `FLOW-47` is **the internal intake/orchestration behind this public boundary**: it accepts an envelope that the platform has already authenticated (checks the role/scope of the tenant and the binding of `X-Tenant-Id` to the subject of the token as defence-in-depth, see ST-2 Auth), does not duplicate the product authorization of the platform and calls the core through the internal seam (`POST /internal/design-conversion/evaluate`). The client does NOT address `FLOW-47` directly, and `FLOW-47` does NOT expose a public client endpoint. The algorithmics of conversion and training is entirely in the EXE core `llm_mvp_core`. The final chain: `client → xiigen-platform → FLOW-47 → EXE core`.

### Transport host→core (a single seam FLOW-47 → DesignConversionEXE)

The link `XiigenHostFlow47 → DesignConversionEXE` is implemented by **exactly one transport: HTTP**. The EXE core is an out-of-process **ASP.NET Minimal API service** (`DesignConversionEXE` listens on HTTP), and the host addresses it with the HTTP client `ConversionEexClient` (retry, timeout, `X-Idempotency-Key`); optionally the address of the EXE is resolved through `IRemoteUnitLocator.LocateAsync` instead of a hardcode (see §3 Block C). The variants named-pipe and starting the EXE as a child process with stdin/stdout are **not used** in this architecture: the single transport HTTP is synchronized in all places of the document (R-02, the §0 edge/notes, §2 Blocks 2–3, ST-2, ST-3, Gate B, the matrix R-02). The class that is the source of truth for this seam is `ConversionEexClient` (HTTP), not a process launcher. This seam `FLOW-47 → EXE` stays **internal** (it is behind the public boundary of the platform, see §1.1) and is not exposed to the clients.

---

## §1.1: Project Ownership / API Boundary Matrix (two-level boundary)

> This section fixes the two-level boundary: **the public API addressee of the clients = `xiigen-platform`**, **the internal intake/orchestration = `FLOW-47` in `xiigen-flows`**, **core/logic/training = `llm_mvp_core`**. The clients address only the public platform; the internal API of the core and the seam `FLOW-47 → EXE` are not accessible to them. The exact controller/route/middleware paths inside `xiigen-platform` and `xiigen-flows` are NOT known now (the repositories have not been opened): the Pre-Execution Discovery Gate (Check 17) must record them BEFORE the platform code is written; in the plan they are marked as `endpoint_path: UNKNOWN_UNTIL_DISCOVERY` and not invented.

### Repo roots: what they own / do not own / canonical paths

| Repo root | Owns (is responsible for) | Does NOT own (is not responsible for) | Canonical paths (known / `UNKNOWN_UNTIL_DISCOVERY`) |
|---|---|---|---|
| `xiigen-platform-dot-net-angular` | The public API addressee of the clients: `POST /conversion/submit`, `GET /conversion/jobs/{jobId}` (job-polling); issue/validation of the token of the tenant, product authorization/scopes, rate-limit/quota of the public door; mapping of the internal statuses to the caller-visible `queued|running|succeeded|failed|not_ready` | Algorithmics of conversion/training; rendering/diff/Teacher; weights/checkpoints; the internal seam to the core | `endpoint_path: UNKNOWN_UNTIL_DISCOVERY` (the exact controller/route/middleware is recorded by Check 17 → `docs/discovery/dcm-platform-endpoint-location.md`) |
| `xiigen-flows-dot-net-angular` | The internal intake/orchestration `FLOW-47`: reception of the envelope authenticated by the platform, defence-in-depth check `X-Tenant-Id`↔token, call of the core on `POST /internal/design-conversion/evaluate` through `ConversionEexClient`, keeping of the job/status store (`JobStatusStore`) | The public client door; product authorization (it is on the platform); algorithmics of the core | `flows/FLOW-47-design-conversion/server/Xiigen.Flow.ConversionResultIntake.Api/...` (convention of flows); internal route `POST /internal/design-conversion/evaluate` (`endpoint_path` inside flows: `UNKNOWN_UNTIL_DISCOVERY` until Check 17) |
| `llm_mvp_core` (core) | EXE service (`DesignConversionEXE`), Orchestrator→Flow→Units, Teacher (eval-only), ILearningMachinePair, checkpoint/manifest/locator, common training/weights (R-05/R-16) | Public reception from the client; product authorization of the tenant; host transport of the platform/flows | `NN.DesignConversionDomain/...`, `NN.DesignConversionDomain.Host/Program.cs`; internal reception: `POST /internal/design-conversion/evaluate` |
| `FigmaToCode-design-gen` (client, cross-repo) | Deterministic converter Figma→HTML/CSS; packing of `{html,css,designTree,png}`; call of **only** the public `xiigen-platform` submit + reading of the job API | Any ML/algorithm logic; a direct call of FLOW-47/the core (R-06/R-17) | `C:\Projects\FigmaToCode-design-gen\src\...` (see §3 Block E) |
| `CanvaToCode` (client, cross-repo) | Deterministic converter Canva→HTML/CSS; packing of `{html,css,designTree,png}`; call of **only** the public `xiigen-platform` submit + reading of the job API | Any ML/algorithm logic; a direct call of FLOW-47/the core (R-06/R-17) | `C:\Projects\CanvaToCode\src\...` (see §3 Block E) |

### Public vs Internal API Boundary

| Level | Who addresses it | Endpoint | Purpose |
|---|---|---|---|
| **Public** | Clients (Figma/Canva) | `POST /conversion/submit` (`xiigen-platform`) | Reception of the result of the conversion; returns `jobId`; the platform authenticates and puts the task into the internal intake |
| **Public** | Clients (Figma/Canva) | `GET /conversion/jobs/{jobId}` (`xiigen-platform`) | **The active path of reading the result** (job-polling); gives the caller-visible status `queued|running|succeeded|failed|not_ready` + the result at `succeeded` |
| **Internal** | `xiigen-platform` → `FLOW-47` | internal intake FLOW-47 (behind the public boundary) | The platform passes the authenticated envelope to FLOW-47; not accessible to the client |
| **Internal** | `FLOW-47` → core | `POST /internal/design-conversion/evaluate` (EXE, `ConversionEexClient`) | The only internal seam host→core; not accessible to the client/platform directly as a product API |

### Forbidden ownership (what does NOT own what)

- **The client does NOT own** a direct call of `FLOW-47` or of the internal `/internal/design-conversion/evaluate`: only the public `xiigen-platform`.
- **`xiigen-platform` does NOT own** the algorithmics of conversion/training, the rendering/diff/Teacher, the weights: this is the core `llm_mvp_core`.
- **`FLOW-47` does NOT own** the public client door and the product authorization of the tenant (it is on the platform): FLOW-47 is an internal receiver.
- **The platform/client do NOT bypass** the internal seam: "`client/platform → internal API of the core directly`" is forbidden (DCM-MMD-01/02 draw this ban, see §0.1 Diagram Index).

### Security boundary (Part A pointer to Check 19 / R-20: 6 subsystems)

> The full depth with named test families is in Phase 12.2 "Check 19: Production controls / security boundary". This compact block makes the security boundary visible directly in Part A (and not only through the reference R-20) because it is a part of the architecture of the boundary §1.1 and not a final add-on. Every subsystem is tied to the mechanisms of my plan that are already named in Part A (`ITenantKeyProvider`, tenant-RLS, `PrivacyRedactionValidator`, `CostBudgetLedger`).

| # | Subsystem (Check 19) | What it protects (Part A context) | Tie to my architecture |
|---|---|---|---|
| 1 | `InternalDesignConversionAuthGate` | The internal seam `POST /internal/design-conversion/evaluate` (mTLS/signed token FLOW-47↔core, tenant/job ownership, idempotency, rate-limit); a direct call by the client/platform is forbidden | §1.1 Forbidden ownership (`client/platform → internal API of the core directly` is forbidden) |
| 2 | `ArtifactAccessPolicy` | Access to the artifacts (ST-7 `ArtifactRef`) tenant-scoped, signed/expiring URL, ban on path traversal | tenant-RLS ST-7 (`usp_GetDpoRows` predicate) |
| 3 | `LicenseAndDataUseGate` | Provenance of the license of the source before DPO/training/provider; allow (MIT/Apache) / deny (unknown/GPL) / quarantine (private-user → adaptive-leg) | CLAUDE.md license/source gate; LocalTeacher/DPO sources |
| 4 | `ProviderSecurityGate` | Keys of the providers only through a secret manager (NOT appsettings), outbound redaction, persistence of hash/ref, not raw | my `ITenantKeyProvider`/`TenantSecretResolver` (ST-5), G-22 |
| 5 | `CostBudgetLedger` | Accounting of the cost of the external AI in the LocalTeacher/QA path, denial at an overrun, idempotency replay (runtime `externalAiCalls=0`) | `PolicyTraceWriter`/`DesignTierPolicy` (ST-6); `resolvedKeyId`/`keyScope` stamp (G-22) |
| 6 | Structured observability | Span/metric + redaction-denylist (no raw screenshots/PII/secrets/tenant_id in the logs) | privacy boundary ST-11 (G-21), the same denylist |

> Gate B (the full set of named tests + the umbrella `ProductionControlsGateTests`) is in Phase 12.2; the register row is R-20; the governance gate is G-27.

### Caller-visible status mapping (internal → public)

`JobStatusStore` (in FLOW-47) stores the internal status of the task, and `xiigen-platform` gives the client only the platform-safe status. The fixed mapping:

| Internal (FLOW-47 `JobStatusStore`) | Public (caller-visible, `xiigen-platform`) |
|---|---|
| `pending` | `queued` |
| `running` | `running` |
| `completed` | `succeeded` |
| `failed` | `failed` |
| `quarantined` | `failed` (with a safe reason; the internal cause does not leak) |
| `not_ready` | `not_ready` |

> **A note on "inbound ≠ outbound" (the former callback model).** Earlier the plan distinguished the inbound reception and a separate outbound callback. In the two-level boundary the active path of reading the result is **the public job-polling** (`GET /conversion/jobs/{jobId}`), and the callback model is marked as **NOT active**. The former emphasis "inbound ≠ outbound" moves into this separation **internal status (FLOW-47 `JobStatusStore`) vs public caller-visible status (`xiigen-platform`)**: the internal values `pending|running|completed|failed|quarantined|not_ready` are NOT equal to the public `queued|running|succeeded|failed|not_ready` and go through the explicit mapping above.

### Public status-code matrix + error envelope (owner: `xiigen-platform`)

> This subsection fixes **the full contract of the public door** `xiigen-platform` on top of the table "Public vs Internal API Boundary" above: the set of HTTP codes, the form of a successful answer and the public error envelope. It **supplements** (does not replace) the caller-visible status mapping internal→public and the Discovery Gate (Check 17). The owner of the contract is only `xiigen-platform`; FLOW-47 (the internal intake) and the EXE core do NOT expose this public contract (§1.1 Forbidden ownership). The exact controller/route on the platform stays `endpoint_path: UNKNOWN_UNTIL_DISCOVERY` until Check 17: this subsection fixes the contract of the door and not its internal path.

**HTTP status-code matrix (the public door `xiigen-platform`).** It applies to `POST /conversion/submit` and `GET /conversion/jobs/{jobId}`:

| HTTP code | When | Endpoint | Meaning for the client |
|---|---|---|---|
| `202 Accepted` | The task is accepted by the public platform, authenticated and put into the internal intake | `POST /conversion/submit` | Body `{ jobId, statusUrl, correlationId }`; the client starts job-polling on `statusUrl` |
| `200 OK` | Reading of the status/result of the task | `GET /conversion/jobs/{jobId}` | Body `{ jobId, status, result?, error?, correlationId }`; `status` ∈ caller-visible `queued|running|succeeded|failed|not_ready` |
| `400 Bad Request` | Invalid body (empty/broken JSON/no mandatory fields `html`/`css`) | `POST /conversion/submit` | Error envelope `{ code, message, correlationId, details? }` |
| `401 Unauthorized` | The token of the tenant is missing/expired | both | Error envelope; the internal cause is not disclosed |
| `403 Forbidden` | The token is valid, but there is no role/scope for conversion | both | Error envelope |
| `404 Not Found` | Unknown `jobId` (or one of another tenant, without disclosing the owner) | `GET /conversion/jobs/{jobId}` | Error envelope |
| `409 Conflict` | A repeat of the idempotency key with another body, or a `If-Match`/version conflict | `POST /conversion/submit` | Error envelope; a repeat of the same key with the same body → not 409 but the original `202`+`jobId` (idempotency) |
| `422 Unprocessable Entity` | Semantically unfit payload / unsupported tariff (tier) | `POST /conversion/submit` | Error envelope; `tier` is determined from the token/tenant, NOT from a header of the request |
| `429 Too Many Requests` | The budget of the tenant/tariff is exceeded (rate-limit/quota of the public door) | both | Error envelope; optionally `Retry-After` |
| `503 Service Unavailable` | The internal flow/core is not available (FLOW-47/EXE down) | both | Error envelope; the internal cause (connection refused etc.) does NOT leak outside |

**Form of a successful answer (the public door).**
- `POST /conversion/submit` → `202` with the body `{ jobId, statusUrl, correlationId }`, where `statusUrl` is the public path of job-polling (`GET /conversion/jobs/{jobId}`) and `correlationId` is the end-to-end identifier of the tracing.
- `GET /conversion/jobs/{jobId}` → `200` with the body `{ jobId, status, result?, error?, correlationId }`: `status` is only the caller-visible `queued|running|succeeded|failed|not_ready` (through the mapping above); `result` is present only at `succeeded`; `error` (if there is one) is in the form of the error envelope, without the internal cause.

**Public submit DTO (body of `POST /conversion/submit`).** This is the form of the client body at the public door (the content is built by ST-1; here the contract of the door is fixed):

| Field | Type | Mandatory | Meaning |
|---|---|---|---|
| `sourcePlatform` | `string` (`figma`\|`canva`\|`other`) | yes | Discriminator of the source; BOTH clients send it (figma/canva), the platform forwards it to the internal intake → EXE → SQL/DPO (per-platform lineage). `other` is reserved for future clients |
| `html` | `string` | yes | The generated markup |
| `css` | `string` | yes | The generated styles |
| `designTree` | `object` | yes | The normalized tree of the design (output of `scanElements`/the Canva adapter), put in as it is |
| `designScreenshots` | `bytes[]` (base64) | yes | Screenshot(s) of the design (how the design looks); earlier a single `designImagePng` |
| `expectedDesignExports` | `bytes[]` (base64) | no | The reference export of the designer for the visual diff (separately from `designScreenshots`); if it was not sent, the Teacher reconstructs the reference server-side from `designScreenshots` (see §0 "Decisions on the client payload" / ST-4) |
| `viewportMetadata` | `object[]` (`{label,width,height,deviceScaleFactor,orientation}`) | no | Caller-driven render-viewports; the server ceiling is `DesignTierPolicy.maxRenderViewports`; if it was not sent, default `[360,768,1280,1920]` (see §0 "Decisions on the client payload" / ST-4) |
| `previousResult` | `string` | no | The previous result (for a repeated pass) |
| `idempotencyKey` | `string` (uuid) | yes | Matches the header `X-Idempotency-Key`; a repeat of the same key with the same body → the original `202`+`jobId`, not `409` |

> The discriminator `sourcePlatform` and the optional `expectedDesignExports[]`/`viewportMetadata[]` pass the public door without disclosing the internal semantics; the platform passes them to the internal `ConversionRequest`/`DesignConversionInput` (§1.1 internal seam, ST-3) without computing anything itself (thin host). The decisions "client-provided vs server-side" on the reference and the viewports are fixed in §0 "Decisions on the client payload".

**Public error envelope.** Any non-2xx answer of the public door has exactly the form:

```json
{ "code": "string", "message": "string", "correlationId": "string", "details": { } }
```

**Invariant of no leak.** `OperationResult<T>` internals, the internal reason strings of FLOW-47/EXE, stack traces or internal statuses are **never** exposed outside to the client. `quarantined` (internal `JobStatusStore`) is already mapped to the public `failed` with a safe reason (see the mapping above): the error envelope carries only a safe `code`/`message`, and the correlation (`correlationId`) serves for a later analysis by the logs without disclosing the internal cause to the client. This invariant is the public contract of `xiigen-platform`; the axis is checked by the boundary/negative tests ST-1/ST-2 (form of the envelope, codes 409/422/429/503) and is tied to Anti-Hidden-Determinism (auth is deterministic-owned) and the Discovery Gate (Check 17).

### §0.1 Diagram Index (named reference diagrams for the ST)

> These diagrams are references for the ST (improvement 14). The exact internal paths of the platform endpoints are marked `UNKNOWN_UNTIL_DISCOVERY` until Check 17.

- **DCM-UML-00**: §0 class diagram (the full class diagram below) + the table of simulations for all connections.
- **DCM-MMD-01**: boundary sequence: `client → xiigen-platform (submit) → FLOW-47 (internal intake) → EXE (/internal/design-conversion/evaluate)`; draws the ban on the edge `client/platform → internal API of the core directly`.
- **DCM-MMD-02**: job-polling/status: `client → GET /conversion/jobs/{jobId} → xiigen-platform → JobStatusStore (FLOW-47)`; mapping of internal→public statuses; draws that the callback path is NOT active.
- **DCM-MMD-03**: render/judge loop: `DesignConversionFlow → CriticUnit → (accuracy<threshold) → ImproverUnit → re-render`; deterministic gate before the re-render (ST-6, K3/K4).
- **DCM-MMD-04** — DPO/training lifecycle: `SQL → DpoDatasetBuilder → DpoExportRun(manifest) → ReviewPanel → TrainingRunner → PromotionGate → ModelServer`.

```mermaid
sequenceDiagram
    participant C as Client (Figma/Canva)
    participant P as xiigen-platform (public)
    participant F as FLOW-47 (internal intake)
    participant E as DesignConversionEXE (core)
    Note over C,E: DCM-MMD-01, boundary; client/platform do NOT call /internal directly
    C->>P: POST /conversion/submit {html,css,designTree,png}
    P-->>C: 202 + jobId
    P->>F: internal intake (authenticated envelope)
    F->>E: POST /internal/design-conversion/evaluate (ConversionEexClient)
    E-->>F: ConversionResponse
    F-->>P: job status update (JobStatusStore)
    C->>P: GET /conversion/jobs/{jobId}
    P-->>C: status queued|running|succeeded|failed|not_ready (+result)
```

**DCM-MMD-02: thin client boundary + job-polling (drawn).** Mirrors §1.1 "Public vs Internal API Boundary": the client (Figma/Canva) addresses ONLY the public door `xiigen-platform`; the edges to the internal intake FLOW-47 and to `/internal/...` of the core are marked as `forbidden` (the client does not call them, §1.1 Forbidden ownership). The callback path is marked as NOT active: the reading through job-polling is active.

```mermaid
flowchart LR
    subgraph CLIENT["Thin client boundary (deterministic converter, without ML)"]
        FIG["FigmaToCode (sourcePlatform=figma)"]
        CAN["CanvaToCode (sourcePlatform=canva)"]
    end
    subgraph PUBLIC["xiigen-platform (public door, owns public API)"]
        SUB["POST /conversion/submit -> 202 + jobId"]
        JOB["GET /conversion/jobs/{jobId} (job-polling)"]
        MAP["status map internal->public: queued|running|succeeded|failed|not_ready"]
    end
    subgraph INTERNAL["Behind the public boundary (not accessible to the client)"]
        F47["FLOW-47 internal intake + JobStatusStore"]
        CORE["DesignConversionEXE /internal/design-conversion/evaluate"]
    end
    FIG -->|"{html,css,designTree,designScreenshots}"| SUB
    CAN -->|"{html,css,designTree,designScreenshots}"| SUB
    SUB -->|"authenticated envelope"| F47
    F47 -->|"ConversionEexClient (HTTP)"| CORE
    F47 --> JOB
    JOB --> MAP
    MAP -->|"caller-visible status + result"| FIG
    MAP -->|"caller-visible status + result"| CAN
    FIG -. "forbidden: client -> FLOW-47 directly" .-> F47
    CAN -. "forbidden: client -> /internal of the core directly" .-> CORE
    F47 -. "callback model NOT active (active = job-polling)" .-> FIG
```

**DCM-MMD-03: internal EXE improvement cycle (render -> diff -> Critic -> Stop -> Improver), drawn.** Mirrors §5 Scenario 1 and ST-6 (K3/K4). Render/diff (eval-side Teacher render: `TeacherRenderService`/`SafeRenderDocumentBuilder`/`ViewportMatrixResolver`) feed `renderImages[4]+diff` into the trainable `CriticUnit` (accuracy from the trained weights+KNN, NOT from pixel-diff). The stop node is decided by `LoopBudgetTracker.ShouldContinue`, for every stop decision `PolicyTraceWriter.Record`; the stop outcomes are the real enum `ImprovementStopReason`. The external AI judge is an eval-only side-path (runtime `externalAiCalls=0`). K3: `ImproverProposalValidator` validates the typed `ImproverOutput` BEFORE the re-render (an invalid one -> `quarantined`). K4: `DeterministicBestCandidateSelector` -> at a regression `rollback_to_previous_best`.

```mermaid
flowchart TD
    IN["DesignConversionFlow.ExecuteAsync (LogicalFlowRequest)"] --> RENDER["TeacherRenderService render (4 viewports: 360/768/1280/1920) eval-side"]
    RENDER --> DIFF["RuntimeDiff: renderImages[4] + diff vs reference"]
    DIFF --> CRITIC["CriticUnit.ExecuteAsync -> QualityVerdict{accuracy,defects} (trained weights+KNN)"]
    CRITIC --> STOP{"LoopBudgetTracker.ShouldContinue? (accuracy<threshold AND remainingCycles>0 AND iteration<MaxIterations AND not not_ready)"}
    STOP -->|"no: quality_threshold_met"| OUTQ["stop = quality_threshold_met -> finalHtml/finalCss"]
    STOP -->|"no: max_loops_reached / max_cost_reached"| OUTB["stop = budget_exhausted/max_iterations -> best-candidate so far"]
    STOP -->|"no: not_ready (no weights)"| OUTN["stop = not_ready (honest-untrained scaffold, without numeric accuracy)"]
    STOP -->|"yes (continue)"| IMPROVE["ImproverUnit.ExecuteAsync -> typed ImproverOutput (proposal, not final)"]
    IMPROVE --> K3{"K3: ImproverProposalValidator valid?"}
    K3 -->|"no"| QUAR["stop = quarantined (the attempt is persisted in CandidateAttemptStore)"]
    K3 -->|"yes"| SEL["K4: DeterministicBestCandidateSelector (deterministic tie-break)"]
    SEL -->|"candidate >= previous-best"| RENDER
    SEL -->|"candidate < previous-best: regression_detected"| ROLL["stop = rollback_to_previous_best -> return of previous-best"]
    CRITIC -. "eval-only side-path (NOT runtime-authority, externalAiCalls=0)" .-> JUDGE["Teacher/ExternalAIJudge -> TeacherLabelVerdict (labeling-only, into SQL)"]
    OUTQ --> TRACE["PolicyTraceWriter.Record (stop outcome + iteration + accuracy + budget + artifact ref)"]
    OUTB --> TRACE
    OUTN --> TRACE
    QUAR --> TRACE
    ROLL --> TRACE
```

**DCM-MMD-04: DPO/training lifecycle (SQL -> Dpo -> Jsonl -> Review -> Filter -> Authority -> Train -> Metrics -> Promotion -> Upload/Rollback -> fresh-load), drawn.** Mirrors ST-7..ST-11. The source of truth of the training is the SQL store of the results (`ConversionResults` + `ArtifactRef` lifecycle). `DpoExportRun` writes a reproducible manifest (seed/ordering + byte-identical SHA-256). `TrainingApprovalAuthorityGate` checks the current-session authority; `TrainingRunner` calls `DesignConversionPair.TrainBatchAsync` (both legs). `TrainingDecisionGate`/`PromotionGate`: `UploadAsync`+locator ONLY at `PromoteCandidate`, otherwise `Rollback`/`Quarantine`/`Continue` (the old checkpoint is active). After the promotion, a fresh-load from ModelServer.

```mermaid
flowchart TD
    SQL["SQL: ConversionResults + ArtifactRef (chosen/rejected, labelled by the Teacher)"] --> BUILD["DpoDatasetBuilder -> DpoPair[] (per-unit internal-state snapshot, source-disjoint by sourceHash)"]
    BUILD --> EXPORT["DpoExportRun -> train.jsonl + held-out.jsonl + dpo_export_manifest.json (seed/ordering, SHA-256, byte-identical re-build)"]
    EXPORT --> REVIEW["ReviewPanel (DpoPairReviewViewModel): the architect sees the usefulness-score (R-09)"]
    REVIEW --> FILTER["DpoDatasetFilter (accepted-only, per-unit counts: critic/improver >= 50)"]
    FILTER --> AUTH{"TrainingApprovalAuthorityGate: current-session authority valid?"}
    AUTH -->|"no"| REJ["reject train (UNKNOWN/NaN/invalid authority: no publication)"]
    AUTH -->|"yes"| TRAIN["TrainingRunner -> DesignConversionPair.TrainBatchAsync (Personal+Global, TrainingDispatchPolicy)"]
    TRAIN --> METRICS["TrainingMetrics (held-out accuracy/loss/reward margin, speed/per-unit; UNKNOWN ban)"]
    METRICS --> ABL["AblationRunner.RunNoShortcutEval + LifecycleProbeRunner (fresh-load/continue-training probes)"]
    ABL --> GATE{"TrainingDecisionGate.Decide -> PromoteCandidate | Continue | Rollback | Quarantine"}
    GATE -->|"PromoteCandidate"| PROMO["PromotionGate.PromoteOrRollbackAsync -> IModelRepository.UploadAsync + locator updated"]
    GATE -->|"Rollback/Quarantine/Continue"| KEEP["uploaded=false, locator untouched, old checkpoint active"]
    PROMO --> FRESH["fresh-load: IModelRepository.LoadWeightsAsync(unitId, serverBaseUrl, localFallbackPath) at the next start of the EXE"]
```

---

## Phase 0 · sub-Phase 0.1: Part A §0: class diagram

> **Phase 0 (Architecture documentation)** is the reference basis for all following phases. Sub-Phases 0.1..0.6 = Part A §0/§5/§1/§2/§3/§4. This phase does not write product code; it fixes the UML, the algorithms, the code quotes, the status and the hierarchy that Phases 1..12 refer to. The anchors `§0..§5` are kept as stable names of sections.

```mermaid
classDiagram
    class FigmaToCodePlugin {
        +sourcePlatform: string (figma, fixed)
        +html: string
        +css: string
        +designTree: object
        +designImagePng: bytes
        +designScreenshots: bytes[]
        +expectedDesignExports: bytes[]
        +viewportMetadata: object[]
        +previousResult: string
        +apiEndpoint: string (configurable)
        +sendResult()
    }
    note for FigmaToCodePlugin "Thin Figma plugin: a deterministic converter of a design → HTML+CSS. Sends the result to the PUBLIC platform `xiigen-platform` (`POST /conversion/submit`) and reads the result through the public `GET /conversion/jobs/{jobId}` (job-polling), NOT to FLOW-47 directly (§1.1). `designTree` is the normalized tree of the design, the output of the existing `scanElements` (controller.ts), sent as it is together with html/css/png. `sourcePlatform` is fixed = `figma` (discriminator of the source, end-to-end up to SQL/DPO, see the §1.1 public submit DTO and the table of simulations of §0). `expectedDesignExports[]` (the reference export of the designer for the visual diff) and `viewportMetadata[]` (optional caller-driven render-viewports) are optional fields of the contract (see the §1.1 public DTO; the decision 'client-provided vs server-side' is below in §0 after the diagram). STATUS: exists, the sending (including designTree, sourcePlatform) to the public submit + the reading of the job API must be added."

    class CanvaToCodeApp {
        +sourcePlatform: string (canva, fixed)
        +html: string
        +css: string
        +designTree: object
        +designImagePng: bytes
        +designScreenshots: bytes[]
        +expectedDesignExports: bytes[]
        +viewportMetadata: object[]
        +sendResult()
    }
    note for CanvaToCodeApp "Thin Canva application: an analogue of FigmaToCode. `designTree` is the normalized tree of the design, the output of the Canva adapter, sent as it is together with html/css/png. `sourcePlatform` is fixed = `canva` (the same discriminator of the source end-to-end). `expectedDesignExports[]`/`viewportMetadata[]` are the same optional fields of the contract as those of the Figma plugin. STATUS: exists, the sending of the result (including designTree, sourcePlatform) must be added."

    class XiigenPlatformPublicApi {
        +POST_conversion_submit() jobId
        +GET_conversion_jobs_jobId() PublicJobStatus
        +IssueOrValidateTenantToken()
        +MapInternalStatusToPublic()
    }
    note for XiigenPlatformPublicApi "The PUBLIC addressee of the clients in xiigen-platform-dot-net-angular (§1.1). `POST /conversion/submit` accepts the result of the conversion from the client (Figma/Canva), authenticates the tenant and gives out the `jobId`; `GET /conversion/jobs/{jobId}` is the active path of reading the result (job-polling), gives the caller-visible status queued|running|succeeded|failed|not_ready + the result at succeeded. Maps the internal status of FLOW-47 (JobStatusStore) to the public one. Does NOT own the algorithmics/weights/Teacher (§1.1 Forbidden ownership). The exact controller/route is UNKNOWN_UNTIL_DISCOVERY (Check 17). STATUS: new/not opened, not created."

    class XiigenHostFlow47 {
        +receiveInternalIntakeEnvelope()
        +AssertTenantIdMatchesToken()
        +X_Tenant_Id: string
        +X_Idempotency_Key: string
        +callCoreEXEViaHttp()
        +JobStatusStore: JobStatusStore
    }
    note for XiigenHostFlow47 "FLOW-47-conversion-result-intake in xiigen-flows-dot-net-angular (.NET 10, Minimal API) is the INTERNAL intake/orchestration behind the public boundary of the platform (§1.1). Accepts an envelope that the platform has already authenticated (html+css+designTree+screenshots), as defence-in-depth checks the binding of `X-Tenant-Id` to the subject of the token (does NOT duplicate the product authorization of the platform). Forwards the body (including designTree) to the EXE core through the internal seam `POST /internal/design-conversion/evaluate` without processing, keeps the JobStatusStore. Does NOT expose a public client endpoint and is NOT called by the client directly. STATUS: new, not created."

    class JobStatusStore {
        +Upsert(jobId, internalStatus)
        +Get(jobId) InternalJobStatus
    }
    note for JobStatusStore "The internal job/status store of FLOW-47 (§1.1). Stores the internal status pending|running|completed|failed|quarantined|not_ready; xiigen-platform reads it and maps it to the public queued|running|succeeded|failed|not_ready. The source of truth for reading the result = this store + the public GET job API; the callback model is NOT active. STATUS: new, not created."

    class DesignConversionEXE {
        +start()
        +exposeConversionAPI()
        +exposeTrainingAPI()
    }
    note for DesignConversionEXE "The EXE is an out-of-process host around 25.ModelServer and 15.OrchestratorModel. .NET 9, ASP.NET Minimal API service (listens on HTTP). The internal route `POST /internal/design-conversion/evaluate` accepts HTTP requests from FLOW-47 (behind the public boundary §1.1), calls the Teacher and the ILearningMachinePair. The single transport host→core is HTTP (not named-pipe, not stdin/stdout of a child process). Is not exposed to the client/platform as a product API. STATUS: new, not created."

    class Teacher {
        +renderIn4Resolutions()
        +computeVisualDiff()
        +callExternalAIJudge()
        +labelChosenRejected()
        +writeToSqlDB()
    }
    note for Teacher "An eval-only component INSIDE the EXE. Playwright .NET: rendering 360/768/1280/1920 → visual diff → external AI (Claude/OpenAI/Gemini) → TeacherLabelVerdict(rawAccuracy from pixel-diff, defects, labels chosen/rejected). This is LABELLING of data for the SQL DB, NOT runtime-authority. The type of the Teacher is a separate labeling-only TeacherLabelVerdict, NOT QualityVerdict; it is FORBIDDEN at the input of DesignConversionFlow/Orchestrator/EXE-runtime (pixel-diff is not forwarded into the inference verdict). STATUS: new, not created."

    class ExternalAIJudge {
        +evaluate(html, designImage, diff) TeacherLabelVerdict
    }
    note for ExternalAIJudge "External AI judge (Claude API / OpenAI / Gemini). Permitted by Luba (R-18). Used only by the Teacher for labelling; returns a labeling-only TeacherLabelVerdict (rawAccuracy, defects, labels), NOT a runtime QualityVerdict. STATUS: an external service."

    class SqlResultsDB {
        +writeConversionResult()
        +readDPOCandidates()
        +storedProcedures: SP[]
    }
    note for SqlResultsDB "External SQL database (stack Angular+.NET+SQL+stored procedures). Stores labelled results (chosen/rejected). Read by the local training project for DPO. STATUS: a new table, not created."

    class DesignConversionPair {
        +personal: DesignConversionPersonal
        +global: DesignConversionGlobal
        +syncAnonymizedSignals()
        +TrainBatchAsync(batch, TrainingDispatchPolicy)
        +EvaluateAsync()
        +ExportAsync()
        +ImportAsync()
        +GetOrchestratorAsync()
    }
    note for DesignConversionPair "ILearningMachinePair<Personal,Global>. Both legs are ILearningMachine<DesignConversionDomain>. The owner of the training orchestration: TrainBatchAsync(batch, TrainingDispatchPolicy) dispatches the DPO batch to the legs (tenant-scoped → Personal, anonymized accepted ones after G-21 → Global, Both → both), writes a TrainingDispatchReport: both legs are trained (A-LM-02: Train* at the level of the Pair). Only anonymous signals are synchronised (A-LM-08). Level 1 of the hierarchy. STATUS: scaffold, not created."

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
    note for DesignConversionPersonal "ILearningMachine<DesignConversionDomain>. The adaptive leg: adapts to a concrete tenant, is trained on tenant-scoped DPO pairs through the Pair dispatcher (and is not only pulled up from Global). Stored on the side of the user. STATUS: scaffold, not created."

    class TrainingDispatchPolicy {
        +Route(pair: DesignDpoPair) TrainingLegTarget
        +BuildReport() TrainingDispatchReport
    }
    note for TrainingDispatchPolicy "Deterministic routing of the training (NOT a trainable decider, not runtime-authority). Route: tenant-scoped → Personal; anonymized accepted (after PrivacyRedactionValidator/G-21) → Global; Both → both legs. BuildReport → TrainingDispatchReport{personalRows, globalRows, bothRows, quarantinedRows} (observability of 'both legs are trained', G-01/G-19/R-19). STATUS: scaffold, not created."

    class DesignConversionOrchestrator {
        +RunAsync(request: LogicalOrchestratorRequest) LogicalOrchestratorResult
    }
    note for DesignConversionOrchestrator "ILogicalOrchestrator. Level 4. Manages the loop CriticUnit → ImproverUnit until the quality threshold is reached. STATUS: scaffold, not created."

    class DesignConversionFlow {
        +ExecuteAsync(request: LogicalFlowRequest) LogicalFlowResult
    }
    note for DesignConversionFlow "ILogicalFlow<DesignConversionInput>. Level 3. The sequence: Critic → if rejected → Improver → again Critic. STATUS: scaffold, not created."

    class CriticUnit {
        +ExecuteAsync(req: LogicalUnitRequest~CriticInput~) LogicalUnitResult~QualityVerdict~
        +accuracy: float
        +defects: Defect[]
    }
    note for CriticUnit "ILogicalUnit<(tree,html,renderImages,diff), QualityVerdict>. Level 2. Evaluates the quality of HTML+CSS relative to the design. STATUS: scaffold, there is a contract, there is NO trained state."

    class ImproverUnit {
        +ExecuteAsync(req: LogicalUnitRequest~ImproverInput~) LogicalUnitResult~ImproverOutput~
    }
    note for ImproverUnit "ILogicalUnit<ImproverInput, ImproverOutput>. Level 2. The input is the named contract `ImproverInput { tree/sourceTree, currentHtml, currentCss, comparisonEvidence(THE SAME as that of CriticUnit: actualScreenshots/diffImages/domSnapshots/layoutBounds/computedStyles/defects/rawAccuracy refs), defects, tierPolicy, candidateTrace }`: the Improver is grounded on THE SAME visual evidence (renders/diff/computed-styles) that the Critic saw (symmetry Critic↔Improver), plus the tier policy and the lineage. It PROPOSES an improved HTML+CSS (typed proposal `ImproverOutput`: improvedHtml/improvedCss/rationale/patchMetadata/changedRegions/candidateTrace/evidenceRefs) and does not decide finally. The deterministic `ImproverProposalValidator` + `DeterministicBestCandidateSelector` (in the Flow, ST-6) accept/roll back the proposal BEFORE/after the re-render: learned proposes, deterministic decides (K3/K4). STATUS: scaffold, not created."

    class RuntimeRenderEvidenceService {
        +RenderAsync(html, css, viewports) RuntimeRenderEvidence
    }
    note for RuntimeRenderEvidenceService "A deterministic runtime producer of render evidence for the LIVE improvement cycle (NN.DesignConversionDomain/Runtime/). Renders the current candidate through the same safe assembly (SafeRenderDocumentBuilder/RenderSandboxPolicy/ViewportMatrixResolver, reuse without duplication), but the owner of the call is the EXE runtime cycle and NOT the eval-time Teacher (ST-4 renders during the LABELLING of data). NOT trainable, does NOT compute accuracy. STATUS: new, not created (improvement from codex #1)."

    class RuntimeVisualDiffService {
        +BuildAsync(evidence, designRef) ComparisonEvidence
    }
    note for RuntimeVisualDiffService "A deterministic runtime producer of diff evidence for the LIVE cycle (NN.DesignConversionDomain/Runtime/). Builds ComparisonEvidence (screenshots/diff/dom/layoutBounds/computedStyles + raw geometric defects): PRECISELY THE evidence that CriticUnit and ImproverUnit receive (symmetry). rawDiff/rawAccuracy is a raw feature, is NOT forwarded into QualityVerdict.accuracy (no-passthrough). Separate from the eval-time TeacherComparisonService (ST-5, writes the labeling-only TeacherLabelVerdict into SQL). NOT trainable. STATUS: new, not created (improvement from codex #1)."

    class ModelServer25 {
        +UploadAsync(manifest, checkpoint)
        +LoadWeightsAsync(unitId, serverBaseUrl, localFallbackPath) Stream
        +IModelRepository
    }
    note for ModelServer25 "25.ModelServer in llm_mvp_core. Stores and serves the weights through IModelRepository. DesignConversionGlobal publishes its weights here. API-reality note (verified in §3 Block C, `IModelRepository.cs:8/:14`): upload = `UploadAsync` (:14), loading = `LoadWeightsAsync(unitId, serverBaseUrl, localFallbackPath)` (:8); there is NO method `DownloadAsync` in `IModelRepository`: the phantom `DownloadAsync` (as in codex §0/§5/ST-10/ST-11) is NOT used anywhere in the plan. STATUS: exists (by the reference A-LM-07)."

    class LocalTrainingProject {
        +readFromSqlDB()
        +buildDPOPairs()
        +showDPOWithUsefulness()
        +trainBatch()
        +measureAccuracy()
        +uploadWeights()
    }
    note for LocalTrainingProject "The local training project (the architect). In llm_mvp_core, by the pattern of the TranslationDomain runner + Desktop/Local UI. Uses the master-tenant key (through ITenantKeyProvider) for the training AI judge and the master context for the cross-tenant reading of DPO. STATUS: new, not created."

    class PrivacyRedactionValidator {
        +Redact(signal: PersonalSignalDraft) AnonymizedDesignSignal
        +AssertNoPrivateFields(payload) OperationResult~bool~
    }
    note for PrivacyRedactionValidator "Focus of privacy: what does NOT leave the device. Cuts out source paths, tenant secrets, raw screenshots/text, personal identifiers, tenant_id, exact prompt, raw .fig/.canva filenames BEFORE SyncPersonalToGlobalAsync. Lives in the core NN.DesignConversionDomain/Privacy/. STATUS: new, not created."

    class AnonymizedDesignSignal {
        +featureWeightDeltas: float[]
        +defectToFixPatterns: Pattern[]
        +aggregatedQualityStats: Stats
        +allowlistFields: string[]
    }
    note for AnonymizedDesignSignal "An allowlist signal for the A-LM-08 sync: ONLY generalized anonymous fields (weight deltas, defect→fix patterns, aggregated statistics). Raw screenshots/text, PII, tenant_id, source paths, exact prompt are forbidden. Built by PrivacyRedactionValidator. STATUS: new, not created."

    class ITenantKeyProvider {
        +ResolveExternalAiKey(tenantId: string) OperationResult~string~
        +ResolveMasterTrainingKey() OperationResult~string~
    }
    note for ITenantKeyProvider "The contract of isolating the keys of the external AI. At runtime it gives the key of the tenant by X-Tenant-Id (the key of tenant A is not visible to tenant B); in training it gives a separate master-tenant key. Implementation TenantSecretResolver. STATUS: new, not created."

    class DesignTierPolicy {
        +maxCandidates: int
        +maxRenderViewports: int
        +maxVisualLoops: int
        +allowExternalVisualAi: bool
        +costBudget: decimal
    }
    note for DesignTierPolicy "The input record of the budget of the cycle, derived from the TARIFF of the tenant (free/paid/pro). The fields are INPUTS of the policy, NOT final numbers of quality: the number of candidates, a subset of the 4 viewports, the limit of visual cycles, whether the external AI judge is permitted, the cost ceiling. Resolved by DesignTierPolicyResolver in the EXE by the string tier that FLOW-47 extracted from the token of the tenant and forwarded. Influences ONLY the budget of the cycle (how much work), NEVER the acceptance threshold/the labels chosen-rejected. STATUS: new, not created."

    class DesignTierPolicyResolver {
        +Resolve(tier: string) DesignTierPolicy
    }
    note for DesignTierPolicyResolver "The resolver tariff → DesignTierPolicy. Lives in the core (R-06/R-16), is called in the EXE at the entrance. The input is the string tier (free/paid/pro) that FLOW-47 extracted from the subject of the token/X-Tenant-Id (thin host R-17, without an algorithm). The output is the per-request LoopBudget for the improvement cycle. Does NOT touch AccuracyThreshold/qualityThreshold (the ceilings/defaults live in LoopConfiguration). STATUS: new, not created."

    class LoopBudgetTracker {
        +ShouldContinue(state: LoopState) bool
    }
    note for LoopBudgetTracker "The tracker of the per-request budget of the improvement cycle (ST-6). ShouldContinue decides to continue/to stop by the real set of the stop conditions of ST-6: accuracy < AccuracyThreshold AND RemainingCycles > 0 AND iteration < MaxIterations AND the unit is not not_ready. The budget comes from DesignTierPolicy (tariff). STATUS: new, not created."

    class PolicyTraceWriter {
        +Record(decision: LoopStopDecision, artifactRef: string)
    }
    note for PolicyTraceWriter "Verifiability of the cycle: for EVERY stop decision of ShouldContinue it writes a record (stop outcome + iteration + accuracy + budget + artifact ref). Makes the decisions of the cycle observable for Gate B of ST-6. Not runtime-authority, does not influence the verdict. STATUS: new, not created."

    FigmaToCodePlugin --> XiigenPlatformPublicApi : POST /conversion/submit (html+css+designTree+png)
    CanvaToCodeApp --> XiigenPlatformPublicApi : POST /conversion/submit (html+css+designTree+png)
    FigmaToCodePlugin --> XiigenPlatformPublicApi : GET /conversion/jobs/{jobId} (job-polling)
    XiigenPlatformPublicApi --> XiigenHostFlow47 : internal intake (authenticated envelope)
    XiigenHostFlow47 --> JobStatusStore : upsert internal status
    XiigenPlatformPublicApi --> JobStatusStore : read + map internal→public status
    XiigenHostFlow47 --> DesignConversionEXE : POST /internal/design-conversion/evaluate (ConversionEexClient)
    DesignConversionEXE --> DesignConversionPair : call of ILearningMachine
    DesignConversionEXE --> Teacher : start of eval
    Teacher --> ExternalAIJudge : evaluation of quality
    Teacher --> SqlResultsDB : writing of the label (chosen→verdict=accepted; rejected; quarantine)
    DesignConversionPair --> DesignConversionGlobal : global leg
    DesignConversionPair --> DesignConversionPersonal : personal leg
    DesignConversionGlobal --> DesignConversionOrchestrator : GetOrchestratorAsync
    DesignConversionPersonal --> DesignConversionOrchestrator : GetOrchestratorAsync
    DesignConversionOrchestrator --> DesignConversionFlow : ILogicalFlow
    DesignConversionFlow --> RuntimeRenderEvidenceService : rendering of the candidate (runtime, not the eval-Teacher)
    RuntimeRenderEvidenceService --> RuntimeVisualDiffService : RuntimeRenderEvidence
    RuntimeVisualDiffService --> CriticUnit : ComparisonEvidence (raw feature, no-passthrough)
    RuntimeVisualDiffService --> ImproverUnit : ComparisonEvidence (the same, symmetry)
    DesignConversionFlow --> CriticUnit : evaluation of quality
    DesignConversionFlow --> ImproverUnit : improvement of HTML+CSS
    DesignConversionGlobal --> ModelServer25 : UploadAsync / LoadWeightsAsync
    LocalTrainingProject --> SqlResultsDB : reads the DPO candidates (master-tenant context, cross-tenant)
    LocalTrainingProject --> DesignConversionPair : TrainBatchAsync(batch, TrainingDispatchPolicy), the runner calls the pair, not Global directly
    DesignConversionPair --> TrainingDispatchPolicy : Route(pair) → Personal/Global/Both
    DesignConversionPair --> DesignConversionPersonal : TrainBatchAsync (tenant-scoped pairs)
    DesignConversionPair --> DesignConversionGlobal : TrainBatchAsync (anonymized accepted ones, after G-21) + UploadAsync
    LocalTrainingProject --> ITenantKeyProvider : ResolveMasterTrainingKey (the training AI judge)
    DesignConversionPair --> PrivacyRedactionValidator : Redact before SyncPersonalToGlobalAsync
    PrivacyRedactionValidator --> AnonymizedDesignSignal : builds the allowlist signal
    AnonymizedDesignSignal --> DesignConversionGlobal : anonymous sync (A-LM-08)
    ExternalAIJudge --> ITenantKeyProvider : key of the tenant (runtime) / master (training)
    DesignConversionEXE --> DesignTierPolicyResolver : tier from the token (forwarded by FLOW-47) → Resolve
    DesignTierPolicyResolver --> DesignTierPolicy : per-request budget (free/paid/pro)
    DesignConversionFlow --> LoopBudgetTracker : ShouldContinue (stop conditions of the cycle)
    LoopBudgetTracker --> DesignTierPolicy : reads the budget (maxVisualLoops/costBudget/allowExternalVisualAi)
    LoopBudgetTracker --> PolicyTraceWriter : Record for every stop decision (artifact ref)
```

### Decisions on the client payload (sourcePlatform / expectedDesignExports / viewportMetadata)

> These three fields were added to the client contract as a result of the comparison of round 4 (client-contract). Each one is an explicit decision and not a silent omission.

- **`sourcePlatform` (`figma|canva`) is a MANDATORY discriminator, end-to-end.** Earlier Figma and Canva sent an identical body to one and the same `POST /conversion/submit`, and the only difference was which client had sent the request; the internal `ConversionRequest`/`DesignConversionInput` did not carry a platform tag, therefore Critic/Improver/Teacher and the SQL lineage could not distinguish Figma rows from Canva rows for per-platform DPO bucketing, tagging of defects and metrics. The decision: `sourcePlatform` is carried by BOTH clients (fixed per-client: figma/canva), it gets into the public submit DTO (§1.1), is forwarded to the internal `ConversionRequest`/`DesignConversionInput` (00.Core/DesignConversionContracts.cs) without processing, travels to `CriticInput`/the metadata of the defect (`JudgeResponse.defects[]`, ST-5) and is saved in the SQL row `conversion_results`, so that the per-platform lineage survives in DPO. The host (FLOW-47/EXE) does not compute the field but only forwards it (thin host R-06/R-17).
- **`expectedDesignExports[]` (the reference of the visual diff), decision: CLIENT-PROVIDED, an array separate from `designScreenshots[]`/`designImagePng`.** If the canonical reference is the frames exported by the designer (Figma/Canva export), it must have a channel of transfer from the client; otherwise the Teacher is forced to reconstruct the reference from a single PNG. The decision: the client sends `expectedDesignExports[]` separately from `designScreenshots[]`; the field passes the public submit DTO (§1.1) and the internal `ConversionRequest`/`DesignConversionInput`, and `ExpectedDesignExportResolver` (ST-4, §1) points to the client-sent exports as the source of the reference. The field is optional: if the client did not send `expectedDesignExports[]`, the reference is reconstructed server-side in the Teacher from `designScreenshots[]`/PNG (a recorded fallback and not a hole). This is explicitly fixed in ST-1/ST-4.
- **`viewportMetadata[]` (render-viewports caller-driven), decision: an OPTIONAL client-provided field; the hardcoded `360/768/1280/1920` is only a fallback.** `ViewportMatrixResolver.Resolve(renderConfig)` (ST-4, §1) reads the viewports "from caller/job-config", but without transport from the client "caller/job-config" hung in the air and the contract always fell back to the hardcoded profile. The decision: the client may send the optional `viewportMetadata[]` (label, width, height, deviceScaleFactor, orientation) in the public submit DTO (§1.1) and in the internal DTO; the EXE forwards it to `ViewportMatrixResolver`. The hard ceiling is `DesignTierPolicy.maxRenderViewports` (tariff): the effective set of viewports = the intersection of the caller-sent ones with the limit of the tariff; if the client sent nothing, the default profile `[360, 768, 1280, 1920]`. That is, the viewports are caller-driven with the server ceiling of the tariff, the hardcoded ones are a fallback (R-03).

### Legend of the symbols and stereotypes

| Symbol / stereotype | Meaning |
|-------------------|---------|
| `-->` | A call / sending of data (synchronous or async HTTP) |
| `XiigenPlatformPublicApi` | The public API addressee of the clients (xiigen-platform): submit + job-polling; mapping of internal→public statuses; does NOT own the core (§1.1) |
| `XiigenHostFlow47` / `JobStatusStore` | The internal intake/orchestration behind the public boundary; keeps the job/status store; is not called by the client directly (§1.1) |
| `ILearningMachinePair` | A pair of Personal+Global legs; the owner of the training orchestration (dispatcher of the training to the legs); only anonymous signals are synchronised |
| `TrainingDispatchPolicy` | Deterministic routing of the DPO batch to the legs (Personal/Global/Both) + dispatch report; NOT a trainable decider, not runtime-authority |
| `ILearningMachine` | The full lifecycle: Train/Evaluate/Export/Import/Checkpoint |
| `ILogicalOrchestrator` | Manages the loop of units until the condition is reached |
| `ILogicalFlow` | A sequence of units with branching |
| `ILogicalUnit` | An atomic step: one input → one output |
| `Teacher (eval-only)` | A labeler of data; does not take runtime decisions |
| `DesignTierPolicy` / `DesignTierPolicyResolver` | Tariff of the tenant → per-request budget of the cycle (input of the policy); NOT a quality signal and NOT the acceptance threshold |
| `LoopBudgetTracker` / `PolicyTraceWriter` | Stop conditions of the improvement cycle (ST-6) + a verifiable record for every stop decision; not runtime-authority |
| `RuntimeRenderEvidenceService` / `RuntimeVisualDiffService` | A deterministic runtime producer of `ComparisonEvidence` for the LIVE cycle (inside the EXE); separate from the eval-time Teacher (ST-4/ST-5); no-passthrough (rawDiff↛accuracy); not runtime-authority on quality |
| `STATUS: scaffold` | The contract is defined, there is no implementation |
| `STATUS: exists` | The component is already in the repo |
| `STATUS: new` | Must be created from scratch |
| Contract of the units | The signatures of ILogicalUnit in the classes of the diagram are written in the full form `ExecuteAsync(LogicalUnitRequest<TInput>) → LogicalUnitResult<TOutput>` (the ILearningMachine pattern from CLAUDE.md). In the notes (`note for`) and in the table of simulations the payload type of the input/output is shown for brevity (`CriticInput`→`QualityVerdict`, `ImproverInput`→`ImprovedHtmlCss`), which is wrapped into `LogicalUnitRequest`/`LogicalUnitResult` |

### Simulation by connections

The table covers all connections (arrows) of the §0 diagram AND both branches of the inference cycle from the algorithms of §1 (repeat of the cycle and exit): for each one there is a concrete example input and the expected result. The connections of the two-level boundary §1.1 come first (client → public `xiigen-platform` → internal FLOW-47 → JobStatusStore → EXE). The connections of the training through the Pair dispatcher (LocalTrainingProject → DesignConversionPair → TrainingDispatchPolicy → the Personal/Global legs, both are trained on DPO), of the privacy/isolation of keys (PrivacyRedactionValidator, AnonymizedDesignSignal, ITenantKeyProvider) and the last 5 connections of the tariff policy/budget of the cycle (DesignTierPolicyResolver, DesignTierPolicy, LoopBudgetTracker, PolicyTraceWriter) are at the end of the table.

> **Invariant of completeness of the §0 simulation (self-checkability of the coverage, OP-54/FAIL-33/FC-14).** This table must contain EXACTLY one row for EVERY arrow (`-->`/`..>`) of the class diagram §0 AND EXACTLY one row for EVERY decision branch of the algorithms of §1 (both branches of the improvement cycle: `accuracy < threshold` repeat and `accuracy ≥ threshold or maxIter` exit; both branches of the Pair-routing of inference: personal-checkpoint is there/is not there; both branches of the isolation of keys: runtime tenant-key / training master-key + the branch `TENANT_KEY_MISSING`). Counter of the coverage (self-audit, checked by 0-G1): `arrows_in_classDiagram = 38, simulation_rows_for_arrows = 38 (all are present, including 4 edges of the runtime render/diff: Flow→RuntimeRenderEvidenceService→RuntimeVisualDiffService→CriticUnit/ImproverUnit)`; `loop_branches = 2/2 (repeat+exit are present)`; `pair_routing_branches = 2/2 (personal+global are present)`; `key_isolation_branches = 3/3 (tenant+master+missing are present)`. Any arrow of §0 or branch of §1 without a simulation row is an incomplete §0 (HARD FAIL FC-14) and not a stylistic shortcoming. Anti-example (the codex plan "Simulation by the key connections", ~8 rows of "key" connections): covering only a subset of the arrows and omitting the branches of the cycle/routing/keys is precisely what this invariant forbids; in a future merge of the codex text the table is NOT narrowed to a curated subset.

| Connection | Example input | Expected result |
|-------|-------------|-------------------|
| FigmaToCodePlugin → XiigenPlatformPublicApi (submit) | `POST /conversion/submit {sourcePlatform: "figma", html: "<div…>", css: ".btn{…}", designTree: {root:{…}}, designScreenshots: [bytes], expectedDesignExports: [bytes]?, viewportMetadata: [{label:"mobile",width:360,…}]?, previousResult: null}` (the body carries the discriminator `sourcePlatform` + the normalized tree of the design, the output of `scanElements`; `expectedDesignExports`/`viewportMetadata` optional); the client sends to the PUBLIC platform, NOT to FLOW-47 | HTTP `202` + `{jobId: "job-xyz"}` (the platform has authenticated the tenant); `sourcePlatform="figma"` is recorded for the per-platform lineage; X-Idempotency-Key is recorded |
| CanvaToCodeApp → XiigenPlatformPublicApi (submit) | `POST /conversion/submit {sourcePlatform: "canva", html: "<section…>", css: ".hero{…}", designTree: {root:{…}}, designScreenshots: [bytes], expectedDesignExports: [bytes]?, viewportMetadata: [...]?, previousResult: null}` (the same field designTree from the Canva adapter; `sourcePlatform="canva"`) | HTTP `202` + `{jobId}`; the same public contract of the platform as for the Figma plugin; `sourcePlatform="canva"` is recorded; X-Idempotency-Key is recorded |
| FigmaToCodePlugin → XiigenPlatformPublicApi (job-polling) | `GET /conversion/jobs/job-xyz` (the active path of reading the result; the callback is NOT used) | caller-visible status `queued|running|succeeded|failed|not_ready`; at `succeeded`: `{improvedHtml, accuracy, defects}` |
| XiigenPlatformPublicApi → XiigenHostFlow47 (internal intake) | transfer of the authenticated envelope `{tenantId, sourcePlatform, html, css, designTree, designScreenshots, expectedDesignExports?, viewportMetadata?, jobId}` to the internal intake FLOW-47 (not called by the client) | FLOW-47 accepted the envelope (including `sourcePlatform`), as defence-in-depth checked `X-Tenant-Id`↔token; the status of the task in JobStatusStore = `pending`→`running` |
| XiigenHostFlow47 → JobStatusStore | `Upsert(jobId="job-xyz", internalStatus="running")` (in the course of the processing) | the status row of the task is updated; internal values ∈ {pending,running,completed,failed,quarantined,not_ready} |
| XiigenPlatformPublicApi → JobStatusStore | `Get("job-xyz")` at a public GET job API → `internalStatus="completed"` | the platform maps internal→public: `completed`→`succeeded` (see §1.1 status mapping); the client receives `succeeded` |
| XiigenHostFlow47 → DesignConversionEXE | internal `POST /internal/design-conversion/evaluate` `ConversionRequest{tenantId, sourcePlatform (= "figma"\|"canva", forwarded without processing), html, css, tree (= designTree, forwarded without processing), imageBytes (= designScreenshots), expectedDesignExports?, viewportMetadata?, loopBudget: LoopBudget}` through `ConversionEexClient` (FLOW-47 fills `loopBudget` from `DesignTierPolicyResolver.Resolve(tier)`) | `ConversionResponse{status, improvedHtml, improvedCss, accuracy, defects}` (internal seam; not exposed to the client); `sourcePlatform` travels to the EXE for the per-platform lineage |
| DesignConversionEXE → DesignConversionPair | `ConversionEvalInput{tenantId:"t-42", sourcePlatform:"figma", html, css, tree, renderImages[4], expectedDesignExports?, viewportMetadata?, loopBudget}` → call of `DesignConversionPair.EvaluateAsync` | `QualityVerdict{accuracy:0.81, defects:[]}` + improved finalHtml/finalCss (the Pair routes to the legs, see the rows below); `sourcePlatform` is saved in the lineage of the label/defect |
| DesignConversionEXE → Teacher | `EvalRequest{jobId:"xyz", html, css, renderImages[4], originalPng}` → start of the eval labelling (not a runtime decision) | The Teacher starts the labelling; the result goes to SqlResultsDB as `TeacherLabelVerdict` (labeling-only, does not enter the inference) |
| Teacher → ExternalAIJudge | `{renderedAt1280: [png], original: [png], diff: [png]}` | `TeacherLabelVerdict{rawAccuracy: 0.73, defects: ["overflow on mobile", "font mismatch"], label: "rejected"}`: labeling-only, does NOT enter the runtime |
| Teacher → SqlResultsDB | `TeacherLabelVerdict{id, sourcePlatform: "figma", html, css, rawAccuracy: 0.73, label: "rejected", defects: […]}` | A row in the table `conversion_results` with the column `source_platform`; the stored procedure writes the label (this is the labelling layer, not the inference); `sourcePlatform` is saved for per-platform DPO bucketing/metrics |
| DesignConversionPair → DesignConversionGlobal | `ConversionEvalInput{...}` → inference by default through the global leg `DesignConversionGlobal.GetOrchestratorAsync()` | The orchestrator of the global leg is returned; precisely it gives the runtime verdict on the trained common weights (see §5: inference by default = Global) |
| DesignConversionPair → DesignConversionPersonal | (a) in training: `TrainBatchAsync(personalBatch)` adapts to the tenant; (b) in inference, if the tenant has a personal-checkpoint: `DesignConversionPersonal.GetOrchestratorAsync()` | (a) the updated personal-checkpoint of the tenant; (b) if the personal-checkpoint is absent/empty, the leg is not selected, the inference goes through Global (the rule of selection is in §5) |
| DesignConversionGlobal → DesignConversionOrchestrator | `GetOrchestratorAsync()` (global leg) | An instance of `DesignConversionOrchestrator` configured with the common trained weights |
| DesignConversionPersonal → DesignConversionOrchestrator | `GetOrchestratorAsync()` (personal leg; only when the personal-checkpoint exists) | An instance of `DesignConversionOrchestrator` configured with the personal weights of the tenant; otherwise the branch is not activated |
| DesignConversionOrchestrator → DesignConversionFlow | `LogicalOrchestratorRequest{html, css, designTree, renderImages[4], qualityThreshold:0.8, loopBudget}` → `RunAsync` starts `DesignConversionFlow.ExecuteAsync` | `LogicalOrchestratorResult{finalHtml, finalCss, iterations:2, finalScore:0.83}` (the orchestrator runs the cycle Critic→Improver up to the threshold/maxIter; the number of iterations is limited by `loopBudget`, the threshold `qualityThreshold` does NOT depend on the tariff) |
| DesignConversionFlow → RuntimeRenderEvidenceService | `RenderAsync(currentHtml, currentCss, viewports=min(4, maxRenderViewports))` (the live cycle, NOT the eval-time Teacher) | `RuntimeRenderEvidence{screenshots[n], domSnapshots[n], layoutBounds[n], computedStyles[n]}` for n≤maxRenderViewports; rendering of the candidate in the EXE runtime (`NN.DesignConversionDomain/Runtime/`), the Teacher labelling is not called |
| RuntimeRenderEvidenceService → RuntimeVisualDiffService | `BuildAsync(RuntimeRenderEvidence, designRef)` | `ComparisonEvidence{actualScreenshots, diffImages, domSnapshots, layoutBounds, computedStyles, defects(raw geometric), rawDiffRefs}`: the same evidence for the Critic and the Improver (symmetry) |
| RuntimeVisualDiffService → CriticUnit | `ComparisonEvidence{...rawDiffRefs, layoutBounds, computedStyles...}` as a raw feature of the vector (§1 CriticUnit step 2) | `QualityVerdict{accuracy:0.73, defects:[...]}`: `rawDiff`/`rawAccuracy` is NOT forwarded into `accuracy` (no-passthrough; accuracy from weights+KNN) |
| RuntimeVisualDiffService → ImproverUnit | the same `ComparisonEvidence` is fed into `ImproverInput.comparisonEvidence` | The Improver is grounded on THE SAME visual evidence as the Critic (symmetry Critic↔Improver), for the KNN fix-edit |
| DesignConversionFlow → CriticUnit | `(tree, html, renderImages[4], diff)` → `CriticUnit.ExecuteAsync` (§1 algorithm 1: features → KNN → weights) | `QualityVerdict{accuracy:0.73, defects:["overflow on mobile","font mismatch"]}`: accuracy from the trained weights+KNN, NOT from the pixel-diff of the Teacher |
| Branch of the cycle: accuracy < threshold (repeat) | `QualityVerdict.accuracy = 0.73 < threshold 0.8` | The Flow calls ImproverUnit, then repeats CriticUnit with the new html (see §5 Scenario 1) |
| DesignConversionFlow → ImproverUnit | `(tree, html, defects:["overflow on mobile","font mismatch"])` → `ImproverUnit.ExecuteAsync` (§1 algorithm 2: context of the defect → KNN-fix → composition) | typed proposal `ImproverOutput{improvedHtml:"<div…corrected>", improvedCss:".btn{…media-query}", rationale, patchMetadata, changedRegions, candidateTrace, evidenceRefs}`: this is a PROPOSAL; the deterministic `ImproverProposalValidator`+`DeterministicBestCandidateSelector` accept it/roll it back (K3/K4) |
| Branch of the cycle: accuracy ≥ threshold or maxIter (exit) | `QualityVerdict.accuracy = 0.83 ≥ threshold 0.8` (or maxIter is reached) | The Flow ends the cycle, returns `LogicalFlowResult{improvedHtml, improvedCss, verdict{accuracy:0.83}}` |
| LocalTrainingProject → SqlResultsDB | query of the DPO candidates for a period | A list of pairs by the canonical vector of the guide §4 (the source of truth): `{id:"dcm-critic-spacing-run0042", unit:"CriticUnit", unit_internal_state_snapshot:{…state of the leg/unit without leakage fields…}, source_design_snapshot:{tree,tokens,constraints,diff_refs}, candidate_result:{score,defects}, teacher_labels:{…}, chosen: result_A, rejected: result_B (near-miss), teaching_point:"…", pair_family:"spacing", curriculum_tier:2, validation_outcome:"accepted", sourceHash, renderHash, diffHash, checkpointRef, modelUnitIds}` (rejected is a close near-miss, not the most broken one) |
| LocalTrainingProject → DesignConversionPair | `TrainBatchAsync(approvedBatch{pairs[50]}, TrainingDispatchPolicy)` (the runner calls PRECISELY the pair, not Global directly) | `TrainResult{accuracy:0.81, rows:50}` + `TrainingDispatchReport{personalRows:18, globalRows:30, bothRows:2, quarantinedRows:0}`: both legs are trained (§1 algorithm 5b) |
| DesignConversionPair → DesignConversionPersonal (training) | `TrainingDispatchPolicy.Route(pair)=Personal` for 18 tenant-scoped pairs → `DesignConversionPersonal.TrainBatchAsync(personalSubset{18})` → `SaveCheckpointAsync` (personal) | the personal checkpoint of the tenant is updated (per-`unitTarget` mutation of the SharedStore of the personal leg); it is NOT published to ModelServer (stays on the side of the tenant, R-05) |
| DesignConversionPair → DesignConversionGlobal (training) | for 30 anonymized accepted rows: first `PrivacyRedactionValidator.Redact`/`AssertNoPrivateFields` (G-21), then `DesignConversionGlobal.TrainBatchAsync(globalSubset{30})` → `SaveCheckpointAsync` + `UploadAsync` (R-10) | a row with a residual private field → quarantined (does not enter Global); the common checkpoint is updated and published to ModelServer25 (only the common model in llm_mvp_core, R-05) |
| LocalTrainingProject → ITenantKeyProvider | `ResolveMasterTrainingKey()` (the training AI judge) | the master-tenant key for the external AI in training; keys of concrete tenants are not used in the training path |
| DesignConversionGlobal → ModelServer25 | `UploadAsync(manifest{version:"v2", accuracy:0.81}, checkpoint[bytes])` | The manifest is published; the next `LoadWeightsAsync("dcm-global", serverBaseUrl, localFallbackPath)` returns the same weights |
| DesignConversionPair → PrivacyRedactionValidator | `PersonalSignalDraft{tenantId:"t-42", sourcePaths:["C:/figma/secret.fig"], rawScreenshots:[bytes], featureWeightDeltas:[…], defectToFixPatterns:[…]}` → `Redact(...)` before `SyncPersonalToGlobalAsync` | `AnonymizedDesignSignal{featureWeightDeltas:[…], defectToFixPatterns:[…], aggregatedQualityStats:{…}}`: the private fields (tenantId, sourcePaths, rawScreenshots) are cut out; `AssertNoPrivateFields` → Ok |
| PrivacyRedactionValidator → AnonymizedDesignSignal | `Redact(draft)`: filtering by the allowlist §10 | The signal contains ONLY allowlist fields; an attempt to carry through a raw screenshot / tenant_id / source path → the field is dropped, `AssertNoPrivateFields` signals at a residual private field |
| AnonymizedDesignSignal → DesignConversionGlobal | anonymous sync (A-LM-08): `{featureWeightDeltas, defectToFixPatterns, aggregatedQualityStats}` | Global joins the anonymous signals of all tenants; in the payload there are no raw screenshots / PII / tenant_id / source paths / exact prompt |
| ExternalAIJudge → ITenantKeyProvider | (runtime) `ResolveExternalAiKey("t-42")`; (training) `ResolveMasterTrainingKey()` | (runtime) the key of tenant t-42, the key of tenant B is not returned; (training) the master-tenant key; absence of the key of the tenant → `OperationResult.Fail("TENANT_KEY_MISSING")`, without a fallback to a foreign/master key in runtime |
| DesignConversionEXE → DesignTierPolicyResolver | the string `tier:"free"` (FLOW-47 extracted it from the subject of the token/`X-Tenant-Id` and forwarded it to the EXE) → `Resolve("free")` | `DesignTierPolicy{maxCandidates:1, maxRenderViewports:1, maxVisualLoops:1, allowExternalVisualAi:false, costBudget:0.00}`; the EXE puts the result into `DesignConversionInput.loopBudget` → Orchestrator → Flow (see §5/contracts `LoopBudget`) |
| DesignTierPolicyResolver → DesignTierPolicy | the same resolve for `tier:"pro"` → `Resolve("pro")` | `DesignTierPolicy{maxCandidates:4, maxRenderViewports:4, maxVisualLoops:6, allowExternalVisualAi:true, costBudget:5.00}`; ONLY the amount of work of the cycle changes, `AccuracyThreshold/qualityThreshold=0.8` and the labels chosen/rejected do NOT change (G-07 on ST-6) |
| DesignConversionFlow → LoopBudgetTracker | `LoopState{iteration:1, accuracy:0.73, remainingCycles:1, maxIterations: LoopConfiguration.MaxIterations}` (budget from `DesignTierPolicy` of the tariff) | `ShouldContinue → true` (accuracy 0.73 < 0.8 AND remainingCycles 1 > 0 AND not not_ready); at the next iteration with accuracy 0.83 ≥ 0.8 → `false` (stop = quality floor): the set of stop conditions is identical to ST-6 §1 |
| LoopBudgetTracker → DesignTierPolicy | reading of the budget fields: `maxVisualLoops`(per-tier stop limit), `allowExternalVisualAi`(if false, the judge of ST-5 is not called), `costBudget`(cost ceiling), `maxCandidates`(number of improvement candidates), `maxRenderViewports`(a subset of the 4 viewports for Teacher.RenderAsync) | every field has a consumer; `maxVisualLoops` is aligned with `LoopConfiguration.MaxIterations` (Config = default ceiling, policy = per-tier limit, effective limit = min) |
| LoopBudgetTracker → PolicyTraceWriter | `Record(LoopStopDecision{outcome:"max_iterations_reached", iteration:3, accuracy:0.78, remainingCycles:0}, artifactRef:"artifacts/.../loop-trace/{requestId}.json")` for every stop decision | a record is added to the trace artifact; `outcome` is one of the typed `ImprovementStopReason` (9 values): the tracker writes the 4 budget/threshold ones (`quality_threshold_met`/`max_loops_reached`/`max_cost_reached`/`not_ready`), and selector/validator/render write the remaining 5 (`no_improvement`/`regression_detected`/`rollback_to_previous_best`/`quarantined`/`render_failed`), see §1 algorithm 6; makes the decisions of the cycle observable (Gate B of ST-6) |

---

## Phase 0 · sub-Phase 0.2: Part A §5: the ILogical* hierarchy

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
  Input:  LogicalOrchestratorRequest { html, css, designTree, renderImages, qualityThreshold, loopBudget: LoopBudget }
  Output: LogicalOrchestratorResult { finalHtml, finalCss, iterations, finalScore, chosenCandidateId, stopReason: ImprovementStopReason, lineage (candidateTrace chain), rollbackApplied: bool, policyTraceRef, comparisonEvidenceRef }
  # ↑ the outcome of the cycle is OBSERVABLE in the answer upwards (additively, on top of the core): which candidate won (chosenCandidateId), why it stopped (stopReason is lifted from ImprovementLoopResult.Status), the chain of the lineage, whether there was a rollback (rollbackApplied), refs to trace/evidence. The data are already collected (CandidateAttemptStore/PolicyTraceWriter/DeterministicBestCandidateSelector) and are returned upwards to the caller (EXE/Orchestrator), not only in the DB/artifacts.
  Role: manages the loop CriticUnit → ImproverUnit until qualityThreshold or maxIter is reached
  Budget: loopBudget (from the tariff of the tenant through DesignTierPolicyResolver) sets ONLY the amount of work (the number of iterations/candidates/calls of the judge), NOT the qualityThreshold

Level 3: ILogicalFlow<DesignConversionInput>
  Class: DesignConversionFlow
  Input:  LogicalFlowRequest<DesignConversionInput> { html, css, tree, renderImages, diffs, loopBudget: LoopBudget }
  Output: LogicalFlowResult { improvedHtml, improvedCss, verdict: QualityVerdict, chosenCandidateId, stopReason: ImprovementStopReason, lineage (candidateTrace chain), rollbackApplied: bool, screenshotRefs, diffRefs, qualityMetrics, defects, policyTraceRef, comparisonEvidenceRef }
  # ↑ the same fields of observability of the outcome of the cycle as at Level 4, plus screenshotRefs/diffRefs/qualityMetrics/defects (visual evidence). stopReason is lifted from ImprovementLoopResult.Status; chosenCandidateId/lineage/rollbackApplied from DeterministicBestCandidateSelector/CandidateAttemptStore. Additively, without a change of the core.
  Branching: Critic evaluates → if accuracy < threshold → Improver improves → repeat (stop conditions: LoopBudgetTracker.ShouldContinue, budget from loopBudget)

Level 2a: ILogicalUnit<(DesignTree, Html, RenderImages, DiffImage), QualityVerdict>
  Class: CriticUnit
  Input:  (designTree: DesignTree, html: string, renderImages: RenderSet, diff: DiffImage)
  Output: QualityVerdict { accuracy: float, defects: Defect[] }   # accuracy is computed from the trained weights+KNN, NOT from the pixel-diff of the Teacher
  Role: evaluates the correspondence of HTML+CSS to the design by the trained weights
  Boundary: the label ChosenRejected belongs to the LABELLING layer (TeacherLabelVerdict), NOT to the runtime output of CriticUnit; the inference does not give out labels

Level 2b: ILogicalUnit<ImproverInput, ImproverOutput>
  Class: ImproverUnit
  Input:  ImproverInput { tree/sourceTree: DesignTree, currentHtml: string, currentCss: string, comparisonEvidence: ComparisonEvidence (THE SAME as CriticUnit receives: actualScreenshots/diffImages/domSnapshots/layoutBounds/computedStyles/defects/rawAccuracy refs), defects: Defect[], tierPolicy: DesignTierPolicy, candidateTrace: CandidateTrace }   # a named contract; the Improver is grounded on THE SAME visual evidence as the Critic (symmetry Critic↔Improver)
  Output: ImproverOutput { improvedHtml, improvedCss, rationale, patchMetadata, changedRegions, candidateTrace, evidenceRefs }   # typed PROPOSAL, not the final result
  Role: PROPOSES a corrected HTML+CSS (proposal); the deterministic validator/best-candidate-selector in the Flow (ST-6) decides finally: learned proposes, deterministic decides (K3/K4)
```

### Execution chains

**Scenario 1, inference: improvement of the conversion**

```
XiigenHostFlow47
  → DesignConversionEXE.ConversionAPI
    → DesignConversionPair.EvaluateAsync(input)        # selection of the leg, see the rule below
      → selection of the leg (Pair routing):
          if the tenant has a valid personal-checkpoint → DesignConversionPersonal.GetOrchestratorAsync()
          otherwise (by default)                       → DesignConversionGlobal.GetOrchestratorAsync()
        → DesignConversionOrchestrator.RunAsync(request)
          → DesignConversionFlow.ExecuteAsync(flowRequest)
            ┌─→ CriticUnit.ExecuteAsync(tree, html, renders, diff)
            │     └─ returns QualityVerdict{accuracy, defects}
            │   if accuracy < threshold:
            ├─→ ImproverUnit.ExecuteAsync(tree, html, defects)
            │     └─ returns ImproverOutput (typed proposal)
            │   ImproverProposalValidator + DeterministicBestCandidateSelector (deterministically) accept/roll back → best-candidate
            │   repeat of CriticUnit with the best-candidate html
            └─ if accuracy ≥ threshold or maxIter: return of finalHtml, finalCss
```

**The rule of selecting the leg (Pair routing) and the role of the Personal leg in inference.**
`DesignConversionPair.EvaluateAsync` does NOT combine the legs and does NOT average their outputs: it selects exactly one leg as the source of the orchestrator:
- if the current tenant has a valid personal checkpoint (`DesignConversionPersonal.LoadCheckpointAsync` returned a non-empty state), the inference goes through the personal leg (adaptation to the tenant);
- otherwise the inference goes by default through the global leg (the common trained weights).

Thus both arrows `DesignConversionGlobal → DesignConversionOrchestrator` and `DesignConversionPersonal → DesignConversionOrchestrator` in §0 are two mutually exclusive paths of one and the same selection and not two simultaneous calls. The Personal leg always takes part in the training/adaptation of the tenant (`TrainBatchAsync` at the level of the Pair, A-LM-02), and in inference it is activated only when its checkpoint exists; when there is none, its branch is not executed, and there is no contradiction between §0 and §5.

**Scenario 2, training of a batch**

```
LocalTrainingProject
  → SqlResultsDB.readDPOCandidates()          # reads chosen/rejected from the database
  → buildDPOPairs()                            # builds the pairs by dcm-dpo-construction-GUIDE
  → showDPOWithUsefulness(pairs)               # the architect checks and approves (R-09)
  → DesignConversionPair.TrainBatchAsync(approvedBatch, TrainingDispatchPolicy)  # THE TRAINING GOES THROUGH THE PAIR (Train* at the level Pair/ILearningMachine, A-LM-02); the runner calls the pair, NOT Global directly
      └─ for every accepted pair TrainingDispatchPolicy.Route(pair) selects the leg:
          ├─ tenant-scoped pairs (carry tenant_id/personal-state) → DesignConversionPersonal.TrainBatchAsync(batchSubset)
          │     └─ updates the CriticUnit/ImproverUnit weights of the adaptive leg (per-unitTarget mutation of SharedStore)
          ├─ anonymized accepted signals (after PrivacyRedactionValidator.Redact/AssertNoPrivateFields, G-21) → DesignConversionGlobal.TrainBatchAsync(batchSubset)
          │     └─ updates the CriticUnit/ImproverUnit weights of the common leg
          └─ the policy may send a part of the pairs to BOTH legs (Both)
      └─ the Pair writes a dispatch report: TrainingDispatchReport{personalRows, globalRows, bothRows, quarantinedRows}
  → DesignConversionPersonal.SaveCheckpointAsync()   # personal checkpoint of the tenant (if there were Personal/Both rows in this batch)
  → DesignConversionGlobal.SaveCheckpointAsync()     # common checkpoint (if there were Global/Both rows)
  → ModelServer25.IModelRepository.UploadAsync(manifest, checkpoint)  # ONLY the common (Global) checkpoint is published; the personal one stays on the side of the tenant (R-05), (R-10)
  → the next EXE start: Pair routing (§5 Scenario 1): the Personal leg if there is a personal-checkpoint, otherwise Global; LoadCheckpointAsync() → LoadWeightsAsync(unitId, serverBaseUrl, localFallbackPath)
```

---

## Phase 0 · sub-Phase 0.3: Part A §1: algorithms (in human language)

All trainable units follow the reference pattern of 27.TranslationDomain: (1) extraction of features from the input, (2) trainable weights + a KNN (K-nearest neighbours) memory "feature vector → labeled outcome", (3) a common mutable state as a bridge between TrainBatchAsync and the inference, (4) an update from DPO (Direct Preference Optimization) pairs. The Train* methods exist **only** at the level of ILearningMachine (decision A-LM-02). TensorCore is used for vector operations when necessary.

---

### 1. CriticUnit.ExecuteAsync: evaluation of the conversion quality

**Class and method:** `CriticUnit.ExecuteAsync(LogicalUnitRequest<CriticInput>)`

**Input parameters:**
- `tree`: the design tree (a structural description of the components of Figma/of the design)
- `html` + `css`: the generated markup and styles
- `renderImages[4]`: rendering of the result in four resolutions (360/768/1280/1920 px)
- `visual-diff`: a pixel/structural comparison of the render with the reference of the design
- `sourcePlatform` (`figma|canva`): **only a lineage label, NOT a feature of the model.** Forwarded from the client body (§1.1) for per-platform tagging of the defect and DPO bucketing in SQL; does NOT enter the feature vector of step 3 and does NOT influence KNN/accuracy (ban on leakage: the source platform must not become a signal of quality/routing). Saved in the metadata of the defect/of the labelling row but excluded from the trainable state.

**Step-by-step algorithm:**

1. From the design tree (`tree`) extract the structural features: tokens (spacings, sizes, colors, typography), the hierarchy of components, geometric relations.
2. From `renderImages[4]` and `visual-diff` extract the pixel and structural features: zones of mismatch, violations of alignment, deviations of colors.
3. Form a single feature vector from steps 1 and 2.
4. By the feature vector perform a KNN search for the nearest labeled cases in the trained memory of the unit (the memory stores: feature vector → the label quality_verdict with the fields accuracy and defects[]).
5. On the basis of the found neighbours and the trained weights of the features compute the final score accuracy (0..1) and compile the list of the detected defects (defects[]) with a description of each.
6. Return `QualityVerdict { accuracy, defects[] }`.

**Boundary with the Teacher (no-passthrough):** `accuracy` is computed ONLY from the trained weights of the features and the KNN memory (steps 4–5). The pixel-diff `rawAccuracy` of the Teacher (type `TeacherLabelVerdict`) is NOT forwarded into `QualityVerdict.accuracy`: even if `visual-diff` is present at the input, it is used as a raw feature for the vector (step 2) and not as a ready score. A replaced/zeroed pixel-diff of the Teacher must not change the runtime verdict with the same trained weights (see the ablation test in ST-6). CriticUnit does NOT give out the label ChosenRejected: this is a field of the labelling layer (TeacherLabelVerdict), not of the inference.

**What it does NOT do:** it does not correct html/css: this is the responsibility of ImproverUnit. It does not take decisions on continuing or stopping the cycle: this is the responsibility of Flow/Orchestrator. It does not give the label chosen/rejected (this is the labelling of the Teacher). It does not use the pixel-diff of the Teacher as a ready accuracy.

**Trainable state:** the importance weights of the features (structural and pixel ones) + the KNN memory (feature vector → {accuracy, defects[]}), updated at TrainBatchAsync from DPO pairs.

**Guides:** `dcm-dpo-construction §2`, `dcm-measurement §2` (CriticUnit = precision/recall of the critique).

---

### 2. ImproverUnit.ExecuteAsync: correction of the detected defects

**Class and method:** `ImproverUnit.ExecuteAsync(LogicalUnitRequest<ImproverInput>)`

**Input parameters** (the named contract `ImproverInput`):
- `tree` / `sourceTree`: the tree of the design (context of the source)
- `currentHtml` + `currentCss`: the current version of the markup and the styles
- `comparisonEvidence`: **THE SAME visual evidence that CriticUnit received**: actualScreenshots/diffImages/domSnapshots/layoutBounds/computedStyles/defects/rawAccuracy refs (renders of the result, diff images, DOM/layout/computed-styles). Grounds the fix-edit KNN on the real visual diff and not only on the abstract `defects[]` (symmetry of the input Critic↔Improver)
- `defects[]`: the list of defects returned by CriticUnit
- `tierPolicy`: the tariff policy of the cycle (`DesignTierPolicy`: maxCandidates/maxRenderViewports/maxVisualLoops/allowExternalVisualAi/costBudget)
- `candidateTrace`: the lineage of the candidate (`CandidateTrace`: candidateId/parentCandidateId/previousBestCandidateId/iterationIndex)

**Step-by-step algorithm:**

1. For every defect from `defects[]` extract a context feature vector: the type of the defect, the affected component, the surrounding elements in the html tree, the corresponding fragment of the design tree.
2. For every context vector perform a KNN search in the trained memory of the unit (the memory stores: context of a defect → a successful correction: a concrete edit of html/css).
3. From the nearest corrections found select the most suitable ones by the trained weights.
4. Apply/compose the selected edits to the original html+css one after another, resolving the conflicts between the corrections of different defects.
5. Return the **typed proposal** `ImproverOutput { improvedHtml, improvedCss, rationale, patchMetadata, changedRegions, candidateTrace, evidenceRefs }`. This is a PROPOSAL and not the final result: the deterministic `ImproverProposalValidator` + `DeterministicBestCandidateSelector` in the Flow (ST-6, K3/K4) accept it/roll it back BEFORE/after the re-render.

**What it does NOT do:** it does not evaluate the quality of the result: this is the responsibility of CriticUnit. It does not decide whether the cycle has to be repeated and which candidate to accept/roll back: this is the responsibility of the Flow/the deterministic selector (learned proposes, deterministic decides).

**Trainable state:** the KNN memory (context of a defect → a successful fix-edit) + the weights of the choice of corrections, updated at TrainBatchAsync from DPO pairs.

**Guide:** `dcm-dpo-construction §2`.

---

### 3. Teacher (labeller of data, eval-only, in the core NN.DesignConversionDomain/Training/)

**Role:** an instrument for forming the training labels. It is NOT a trainable unit and NOT a runtime authority. It works only in the context of the data preparation (LocalTrainingProject).

**Class and method:** `Teacher.RenderAsync` / `Teacher.DiffAsync` / `Teacher.JudgeAsync` (`NN.DesignConversionDomain/Training/Teacher.cs`)

**Step-by-step algorithm:**

1. Accept as input the result of the conversion (html+css) and the reference of the design.
2. Perform the rendering of html+css through Playwright .NET in four resolutions: 360/768/1280/1920 px.
3. Perform a pixel and structural comparison (diff) of the rendering with the reference image/tree of the design.
4. For simple cases with an explicit diff, form the label automatically (chosen/rejected + the cause).
5. For complex or ambiguous cases, send the pair for evaluation to the external AI judge (Claude/OpenAI/Gemini), receive a structured answer with a justification.
6. Write the final label (chosen/rejected, cause, source) into the SQL database for the subsequent DPO-build.

**Limitations:** the tariff of the tenant sets the budget of iterations and the number of calls of the external judge: this is a budget limitation and not a limitation of the quality of the labelling algorithm itself.

**Guide:** `dcm-dpo-construction §1` (collection of labeled data).

---

### 4. DPO-build (LocalTrainingProject): building of the training pairs

**Class and method:** `DpoDatasetBuilder.BuildAsync` (in LocalTrainingProject)

**Step-by-step algorithm:**

1. Read from the SQL database all labelled results of the conversion with the labels of the Teacher (chosen/rejected, cause, source).
2. For every unit (CriticUnit, ImproverUnit) form the training pairs separately (different trainable states → the pairs are marked with the field `unitTarget` ∈ {critic, improver}): [the internal state of the unit + a snapshot of the original design + the candidate result] → chosen vs rejected. The Critic pair distinguishes chosen/rejected by the evaluation {accuracy, defects}; the Improver pair by {context of the defect → fix-edit}. **Source of the labels (label authority, invariant):** both `chosen` and `rejected` are taken ONLY from visual/eval-evidence of the Teacher (`ComparisonEvidence`/`teacher_labels`: `chosen` = the variant marked by the evidence as accepted/the best in quality; `rejected` = an evidence-backed near-miss through `DominantErrorClassifier` + `NegativeQualityValidator`). `usefulness_score` does NOT select either side of the pair: it serves only as a ranking of the priority of display at the review (ST-9). This closes the risk of a hidden deterministic shortcut (a meta-ranking score as the authority of the label violates R4/R-15 and the Hidden-Determinism Guard of the plan) and removes the asymmetry chosen↔rejected.
3. For negative examples (rejected) prioritize "near-miss": cases when the result was close to the right one but had one dominating shortcoming. Such examples give the strongest training signal. Trivially broken/garbage/multi-error candidates go to quarantine, not to rejected.
4. Split the set: the training sample (train) and the held-out sample (at least 50+50 pairs), with train and held-out **disjoint** (not intersecting) by the original designs (source).
5. For every pair compute `usefulness_score` according to `dcm-dpo-construction §12` (it takes into account: the uniqueness of the pattern, the clarity of the signal, the ambiguity).
6. Write the finished pairs into a structured format for TrainBatchAsync (every row carries `unitTarget` so that TrainBatchAsync updates the needed KNN memory, that of the critic or of the improver).

**Guide:** the whole of `dcm-dpo-construction`.

---

### 5. TrainBatchAsync (ILearningMachine, per-leg): continued training of a "leg" of the model

**Class and method:** `DesignConversionLearningMachine.TrainBatchAsync(TrainingBatch)`: the implementation of level 5 for the selected leg (Global or Personal). It is called **not directly by the runner but from the Pair dispatcher** (see algorithm 5b): the runner calls `DesignConversionPair.TrainBatchAsync`, and that one calls `ILearningMachine.TrainBatchAsync` of the needed leg for every subset of the batch.

**Input parameters:** the subset of DPO pairs sent by `TrainingDispatchPolicy` to this leg.

**Step-by-step algorithm:**

1. Before the continued training starts, load the existing checkpoint of the units (CriticUnit, ImproverUnit) from the storage: **continue-training** from the current state, not a training from scratch.
2. For every DPO pair of the batch (by the field `unitTarget` select the target unit, critic or improver):
   a. Pass the chosen variant and the rejected variant through the current state of the target unit (features + KNN memory of the corresponding `unitTarget`).
   b. Compute the difference between the scores of chosen and rejected (reward margin).
   c. Update the weights of the features and the KNN memory of the target unit in the direction that increases the lead of chosen over rejected, through a call of `DesignConversionSharedStore.UpdateAsync(chosen, rejected, unitTarget)` (the single point of mutation of the trainable state, see §2 Block 1).
3. Check that the train and held-out samples remain **strictly separate**: the held-out data do not take part in the update of the weights.
4. On completion of the batch save the updated checkpoint into the store.
5. Return the metrics of the batch: reward margin, the change of accuracy on held-out, the number of processed pairs.

**Guides:** `dcm-training §3–§6`.

---

### 5b. Pair training-dispatch (ILearningMachinePair): routing of the batch to the legs (both legs are trained)

**Class and method:** `DesignConversionLearningMachinePair.TrainBatchAsync(TrainingBatch, TrainingDispatchPolicy)` (Train* at the level Pair/ILearningMachine: A-LM-02 is observed). The router is `TrainingDispatchPolicy.Route`; the privacy of the anonymous signals is `PrivacyRedactionValidator.Redact`/`AssertNoPrivateFields` (G-21).

**Input parameters:** the accepted batch of DPO pairs (only `decision = accept`) and `TrainingDispatchPolicy` (the deterministic policy of routing).

**Why this step.** Without it the training would go only to Global, and the adaptive (Personal) leg would never be trained on the tenant-scoped DPO pairs of the tenant: it would only be pulled up from Global through `PullGlobalToPersonalAsync`. This step makes both legs really trainable on DPO and removes the divergence of §0 (where `TrainBatchAsync` is declared on the Pair) from the binding sections.

**Step-by-step algorithm:**

1. Take the batch of accepted pairs. For every pair call `TrainingDispatchPolicy.Route(pair) → TrainingLegTarget ∈ {Personal, Global, Both}`:
   - the pair carries `tenant_id`/personal-state (tenant-scoped) → `Personal`;
   - the pair is anonymized and fit as a common signal → `Global`;
   - the pair is fit both as a personal adaptation and as an anonymous common signal → `Both`.
2. Form the subsets `personalSubset`, `globalSubset` (the `Both` pairs get into both).
3. Before the training of Global: for every row `globalSubset`/`Both` call `PrivacyRedactionValidator.Redact` and `AssertNoPrivateFields`; a row with a residual private field (`tenant_id`, source path, raw screenshot, exact prompt, PII) **does not go to Global**: it is marked quarantined and is not included in the Global subset (G-21).
4. If `personalSubset` is not empty → `DesignConversionPersonal.TrainBatchAsync(personalSubset)` (algorithm 5 for the personal leg: per-`unitTarget` mutation of the SharedStore of the personal leg, continue-training from the personal checkpoint).
5. If `globalSubset` is not empty → `DesignConversionGlobal.TrainBatchAsync(globalSubset)` (algorithm 5 for the global leg).
6. Collect `TrainingDispatchReport{personalRows, globalRows, bothRows, quarantinedRows}` (`BuildReport`): the observable proof that both legs received rows (G-01/G-19, R-19).
7. Return the aggregated metrics of both legs + the dispatch report.

**What it does NOT do:** it does not combine the outputs of the legs in inference (this is the rule of selecting the leg, §5 Scenario 1); it does not publish the weights (the promotion is `PromotionGate`, ST-10); it does not let private fields through to Global (step 3 is the mandatory gate G-21). `TrainingDispatchPolicy` is a deterministic routing, NOT a trainable decider (not runtime-authority on quality).

**Guides:** `dcm-training §3–§7` (per-leg training + Personal/Global lifecycle, A-LM-08).

---

### 6. Improvement loop: the loop of improvement in DesignConversionFlow/Orchestrator

**Class and method:** `DesignConversionFlow.ExecuteAsync` / `DesignConversionOrchestrator.RunAsync`; stop conditions: `LoopBudgetTracker.ShouldContinue`; verifiability: `PolicyTraceWriter.Record`.

**Input parameters:** the original design (tree), the initial html+css (the result of the original conversion), `loopBudget: LoopBudget`: **the per-request budget of the cycle, derived from the tariff of the tenant** (`DesignTierPolicyResolver.Resolve(tier)`), forwarded into `DesignConversionInput`. The static defaults/ceilings (`MaxIterations`, `AccuracyThreshold`) come from `LoopConfiguration` (DI); the actual per-request limit of iterations = `min(LoopConfiguration.MaxIterations, loopBudget.maxVisualLoops)`.

**A single source of the budget (fix of a divergence):** the budget of the cycle comes **only** from the tariff per-request through `loopBudget`. `LoopConfiguration` is NOT a source of the budget: it stores only defaults/ceilings. The tariff changes ONLY the amount of work (the number of iterations/candidates/calls of the judge), NOT `AccuracyThreshold`/`qualityThreshold` and NOT the labels chosen/rejected (G-07).

**Step-by-step algorithm:**

1. Call CriticUnit with the current html+css and the renders → get `QualityVerdict { accuracy, defects[] }`.
2. Ask `LoopBudgetTracker.ShouldContinue(LoopState{iteration, accuracy, remainingCycles, maxIterations})`. **The stop outcomes that the tracker ITSELF decides are a subset (4 of 9) of the typed `ImprovementStopReason`:** `quality_floor`(=`quality_threshold_met`, accuracy ≥ AccuracyThreshold), `budget_exhausted`(=`max_cost_reached`, remainingCycles ≤ 0 / costBudget exhausted), `max_iterations_reached`(=`max_loops_reached`, iteration ≥ the effective limit), `not_ready` (a unit without weights). The remaining 5 values of `ImprovementStopReason` (`no_improvement`, `regression_detected`, `rollback_to_previous_best`, `quarantined`, `render_failed`) are NOT decided by the tracker: `no_improvement`/`regression_detected`/`rollback_to_previous_best` are decided by `DeterministicBestCandidateSelector` (on `minAccuracyDelta`/`patience`); `quarantined` by `ImproverProposalValidator`; `render_failed` by `RuntimeRenderEvidenceService` (the rendering of the candidate failed). That is, 4 "budget/threshold" outcomes + 5 "selector/validator/render" outcomes = the full enum of 9 values; the tracker and the selector do not duplicate the responsibility. At any stop: `PolicyTraceWriter.Record(decision, artifactRef)` and return of the current html+css.
3. If `ShouldContinue == true` → call ImproverUnit with the current html+css and `defects[]` → get the corrected html+css.
4. Decrease `remainingCycles` by one iteration.
5. Repeat from step 1 using the corrected html+css.

**Fundamentally important:** Flow/Orchestrator owns the order of the calls, the number of iterations and the stop conditions (through `LoopBudgetTracker`). The units (CriticUnit, ImproverUnit) do not know about the sequencing and do not take decisions on continuing or stopping the cycle. `loopBudget` sets the amount but not the threshold of quality.

**Guide:** `dcm-training §2` (description of the flow level).

---

### 7. Sync Personal→Global (A-LM-08): anonymous synchronisation of generalised patterns

**Class and method:** `DesignConversionLearningMachinePair.SyncPersonalToGlobalAsync` / `PullGlobalToPersonalAsync`; privacy redactor: `PrivacyRedactionValidator.Redact` (class `NN.DesignConversionDomain/Privacy/PrivacyRedactionValidator.cs`); allowlist signal: `AnonymizedDesignSignal` (`NN.DesignConversionDomain/Privacy/AnonymizedDesignSignal.cs`).

**Step-by-step algorithm (Personal→Global):**

1. Assemble from the Personal model of the tenant a draft of the signal `PersonalSignalDraft` (generalized candidates: patterns defect→successful-correction, averaged weights of the features, aggregated statistics).
2. Call `PrivacyRedactionValidator.Redact(draft)`, **the building of the allowlist signal**: the method leaves ONLY the fields from the allowlist (`featureWeightDeltas`, `defectToFixPatterns`, `aggregatedQualityStats`) and **cuts out** everything that does not leave the device: source paths, tenant secrets, raw screenshots/text, personal identifiers, `tenant_id`, exact prompt, raw `.fig`/`.canva` filenames. The result is the typed `AnonymizedDesignSignal`.
3. Call `PrivacyRedactionValidator.AssertNoPrivateFields(signal)` BEFORE the sending: if even one private field remains in the signal → `OperationResult.Fail` and the signal does not go out (the sync is blocked), and the candidate row goes to quarantine and not to Global.
4. Pass `AnonymizedDesignSignal` (only allowlist fields) to the Global aggregator.
5. Global joins the anonymous signals from all tenants, updates the common weights and the KNN memory of the global model.

**Step-by-step algorithm (Global→Personal, PullGlobalToPersonalAsync):**

1. Load the current Global checkpoint.
2. Introduce the generalised improvements from Global into the tenant's Personal model (continued training or merging of the weights).
3. Save the updated Personal checkpoint.

**What is synchronised:** generalised patterns defect→fix, aggregated feature weights, anonymous quality statistics.

**What is NOT synchronized (guaranteed by `PrivacyRedactionValidator`, verified by a test of ST-11):** private designs of the tenant, raw screenshots/text, exact prompts, paths to the files of the project, raw `.fig`/`.canva` filenames, `tenant_id`, any personal identifiers.

**Guide:** `dcm-training §7` (Personal/Global lifecycle, A-LM-08).

---

### 8. Isolation of the keys of the external AI (per-tenant at runtime, master in training)

**Class and method:** `ITenantKeyProvider.ResolveExternalAiKey(tenantId)` / `ResolveMasterTrainingKey()` (contract `NN.DesignConversionDomain/Privacy/ITenantKeyProvider.cs`, implementation `TenantSecretResolver.cs`). The consumer at runtime is `ExternalAIJudgeClient` (ST-5); the consumer in training is `LocalTrainingProject`/the training AI judge (ST-10/ST-11).

**Step-by-step algorithm (selection of the key at runtime):**

1. At runtime the Teacher/`ExternalAIJudgeClient` gets `tenantId` from the context of the request (`X-Tenant-Id`).
2. Call `ITenantKeyProvider.ResolveExternalAiKey(tenantId)` → the key of the external AI **of precisely this tenant**.
3. If the key of the tenant is absent → return `OperationResult.Fail("TENANT_KEY_MISSING")` (an honest error), **without** a fallback to the key of another tenant and without a fallback to the master key at runtime.
4. The key of tenant A is never used for a request of tenant B (isolation by `tenantId`).

**Step-by-step algorithm (selection of the key in training):**

1. The training path (`LocalTrainingProject`, judge-in-training) does NOT use the key of a concrete tenant.
2. Call `ITenantKeyProvider.ResolveMasterTrainingKey()` → a separate master-tenant key.
3. All external AI calls in training go under the master key; the keys of the tenants are not involved in the training path.

**Fundamentally important:** the key is a secret resolved through `ITenantKeyProvider` and NOT a single key from the common `appsettings.json`. The runtime path and the training path use different sources of the key (tenant key vs master key); mixing them is forbidden.

**Guide:** `dcm-training §7` (isolation of keys and privacy).

---

---

## Phase 0 · sub-Phase 0.4: Part A §2: where the logic sits (files and classes that will be created)

> The system is not implemented yet. The table below describes **new files** that are to be created. The paths are given relative to the root `llm_mvp_core/` unless stated otherwise.

### Block 1: the core DesignConversionDomain (new subproject `NN.DesignConversionDomain/`)

| Component | New file (path) | Class | Key method | What it does |
|---|---|---|---|---|
| Checkpoint contract | `NN.DesignConversionDomain/Contracts/DesignConversionCheckpoint.cs` | `DesignConversionCheckpoint` | — (record) | The typed state of the model: KNN memory, feature weights, statistics; serialised into a checkpoint file |
| Manifest | `NN.DesignConversionDomain/Contracts/DesignConversionManifest.cs` | `DesignConversionManifest` | — (record) | Metadata of the checkpoint: version, accuracy, path to the file, hash; published through ModelServer |
| Critic unit | `NN.DesignConversionDomain/Units/CriticUnit.cs` | `CriticUnit : ILogicalUnit<CriticInput, QualityVerdict>` | `ExecuteAsync(LogicalUnitRequest<CriticInput>)` | Level 2: accepts html+css + render diff, returns `QualityVerdict { accuracy, defects[] }` |
| Improver unit | `NN.DesignConversionDomain/Units/ImproverUnit.cs` | `ImproverUnit : ILogicalUnit<ImproverInput, ImproverOutput>` | `ExecuteAsync(LogicalUnitRequest<ImproverInput>)` | Level 2: accepts the named `ImproverInput { tree/sourceTree, currentHtml, currentCss, comparisonEvidence (THE SAME as that of CriticUnit), defects[], tierPolicy, candidateTrace }`, PROPOSES a typed `ImproverOutput { improvedHtml, improvedCss, rationale, patchMetadata, changedRegions, candidateTrace, evidenceRefs }` (proposal); the final selection/rollback is the deterministic validator+selector in the Flow (ST-6, K3/K4) |
| Validator of the proposal / best-candidate selector | `NN.DesignConversionDomain/Flows/ImproverProposalValidator.cs`, `DeterministicBestCandidateSelector.cs`, `CandidateAttemptStore.cs` | `ImproverProposalValidator`, `DeterministicBestCandidateSelector`, `CandidateAttemptStore` | `Validate`, `SelectBest`, `Persist` | Deterministic: validate the proposal BEFORE the re-render (accept/quarantine), select the best candidate with tie-break + rollback to previous-best (regression → rollback), persist every attempt (accepted/rejected/regressed/quarantined) with the lineage for negative-DPO. NOT trainable: this is "deterministic decides" in the pair with "learned proposes" (K3/K4) |
| **Runtime producer of evidence (rendering for the live cycle)** | `NN.DesignConversionDomain/Runtime/RuntimeRenderEvidenceService.cs` | `RuntimeRenderEvidenceService` | `RenderAsync(html, css, viewports) → RuntimeRenderEvidence` | **A deterministic boundary INSIDE the EXE runtime cycle (improvement from codex #1, ADAPT):** renders the current HTML+CSS candidate for the live improvement-loop and gives `RuntimeRenderEvidence{ screenshots[], domSnapshots[], layoutBounds[], computedStyles[] }`. A first-class class separate from the eval-time `TeacherRenderService` (ST-4, which renders during the LABELLING of data in LocalTraining). Reuses the same safe assembly (`SafeRenderDocumentBuilder`/`RenderSandboxPolicy`/`ViewportMatrixResolver`, without duplication of code), but the owner of the call is the EXE runtime and not the Teacher. NOT trainable, does NOT compute accuracy. STATUS: new, not created |
| **Runtime producer of evidence (diff for the live cycle)** | `NN.DesignConversionDomain/Runtime/RuntimeVisualDiffService.cs` | `RuntimeVisualDiffService` | `BuildAsync(RuntimeRenderEvidence, designRef) → ComparisonEvidence` | **A deterministic boundary INSIDE the EXE runtime cycle (improvement from codex #1, ADAPT):** builds `ComparisonEvidence{ actualScreenshots, diffImages, domSnapshots, layoutBounds, computedStyles, defects(raw geometric), rawDiffRefs }` from the runtime rendering: PRECISELY THE evidence that `CriticUnit`/`ImproverUnit` receives (symmetry Critic↔Improver). This is a "raw feature" for the vector of the Critic (§1 step 2), NOT a ready score: `rawDiff`/`rawAccuracy` is NOT forwarded into `QualityVerdict.accuracy` (no-passthrough is kept: accuracy from the trained weights+KNN). Separate from the eval-time Teacher diff (ST-5 `TeacherComparisonService`, which writes the labeling-only `TeacherLabelVerdict` into SQL). NOT trainable. STATUS: new, not created |
| Common state | `NN.DesignConversionDomain/Training/DesignConversionSharedStore.cs` | `DesignConversionSharedStore` | `UpdateAsync`, `QueryKnnAsync` | The KNN bridge train↔inference: common for CriticUnit and ImproverUnit, updated at training |
| Builder of the DPO dataset | `NN.DesignConversionDomain/Training/DpoDatasetBuilder.cs` | `DpoDatasetBuilder` | `BuildAsync(source, outputPath)` | Forms the DPO pairs by the **canonical vector of the guide `dcm-dpo-construction-GUIDE.md` §4** (the single source of truth of the schema): `unit`(critic/improver) + `unit_internal_state_snapshot` (the internal part of the machine: a snapshot of the state of the leg/unit without leakage fields by §10) + `source_design_snapshot` (normalized tree/tokens/constraints/diff_refs, NOT a bare ref) + `candidate_result` + `teacher_labels`/chosen/rejected/quarantine from the Teacher data + `pair_family`/`curriculum_tier`/`validation_outcome` + provenance hashes/`checkpointRef`/`modelUnitIds`; rejected = near-miss, not the most broken one; the sample of the lifecycle is TranslationStructuredBatchBuilder (the schema is DCM-native, not a translation of `TranslationTrainReadyPair`) |
| Teacher | `NN.DesignConversionDomain/Training/Teacher.cs` | `Teacher` | `RenderAsync`, `DiffAsync`, `JudgeAsync` | Renders html+css, computes the pixel-diff, gives the labeling-only verdict `TeacherLabelVerdict{rawAccuracy, defects, label: chosen/rejected/quarantine}` for a DPO pair. The type is NOT equal to the runtime `QualityVerdict` and does not enter Flow/Orchestrator/EXE |
| Flow level 3 | `NN.DesignConversionDomain/Flows/DesignConversionFlow.cs` | `DesignConversionFlow : ILogicalFlow<DesignConversionFlowInput>` | `ExecuteAsync(LogicalFlowRequest<DesignConversionFlowInput>)` | Level 3: the iteration cycle CriticUnit→ImproverUnit; does not know about the number of iterations from the external contract |
| Orchestrator level 4 | `NN.DesignConversionDomain/Orchestration/DesignConversionOrchestrator.cs` | `DesignConversionOrchestrator : ILogicalOrchestrator` | `RunAsync(LogicalOrchestratorRequest)` | Level 4: accepts the conversion task, manages the flow, the number of iterations, the stop conditions |
| Learning machine level 5 | `NN.DesignConversionDomain/DesignConversionLearningMachine.cs` | `DesignConversionLearningMachine : ILearningMachine<DesignConversionDomain>` | `TrainBatchAsync`, `EvaluateAsync`, `ExportAsync`, `ImportAsync`, `GetOrchestratorAsync`, `SaveCheckpointAsync`, `LoadCheckpointAsync` | Level 5: the full training lifecycle: batch, evaluation, checkpoint, export/import, return of the orchestrator |
| Pair Personal+Global | `NN.DesignConversionDomain/DesignConversionLearningMachinePair.cs` | `DesignConversionLearningMachinePair : ILearningMachinePair<PersonalDomain, GlobalDomain>` | `TrainBatchAsync`, `SyncPersonalToGlobalAsync`, `PullGlobalToPersonalAsync` | The level 1 pair = **the owner of the training orchestration** (Train* stays at the level Pair/ILearningMachine, A-LM-02 is not violated). `TrainBatchAsync(TrainingBatch, TrainingDispatchPolicy)` dispatches the accepted DPO batches to the legs through `TrainingDispatchPolicy` (see below): tenant-scoped pairs → Personal leg, anonymized accepted signals (after `PrivacyRedactionValidator`/G-21) → Global leg, a part of the pairs the policy may send to BOTH legs; inside the selected leg its `ILearningMachine.TrainBatchAsync` is called (per-`unitTarget` mutation of SharedStore). Writes a dispatch report (which rows went to Personal/Global/both/quarantine). Anonymous sync of generalized patterns Personal→Global and the return download Global→Personal; before the sync it calls `PrivacyRedactionValidator.Redact` (see the rows below). **The runner calls PRECISELY the pair, not Global directly (ban on a Global-only runner call).** |
| Policy of dispatching the training | `NN.DesignConversionDomain/Training/TrainingDispatchPolicy.cs` | `TrainingDispatchPolicy` (+ `enum TrainingLegTarget { Personal, Global, Both }`, `record TrainingDispatchReport`) | `Route(DesignDpoPair) → TrainingLegTarget`, `BuildReport()` | Decides into which leg every accepted DPO pair goes: tenant-scoped (carries `tenant_id`/personal-state) → `Personal`; an anonymized accepted row (passed `PrivacyRedactionValidator`/G-21, without `tenant_id`/PII) → `Global`; the policy may return `Both` (the pair is fit both as a personal adaptation and as an anonymous common signal). NOT trainable: a deterministic routing; `BuildReport` gives `TrainingDispatchReport{personalRows, globalRows, bothRows, quarantinedRows}` for the verifiability of "both legs are trained" (G-01/G-19, R-19) |
| Privacy redactor | `NN.DesignConversionDomain/Privacy/PrivacyRedactionValidator.cs` | `PrivacyRedactionValidator` | `Redact(PersonalSignalDraft)`, `AssertNoPrivateFields(payload)` | Focus of privacy: what does NOT leave the device. Before `SyncPersonalToGlobalAsync` it cuts out source paths, tenant secrets, raw screenshots/text, personal identifiers, `tenant_id`, exact prompt, raw `.fig`/`.canva` filenames; builds the allowlist-only `AnonymizedDesignSignal`; `AssertNoPrivateFields` blocks the sync at a residual private field |
| Anonymous sync signal | `NN.DesignConversionDomain/Privacy/AnonymizedDesignSignal.cs` | `AnonymizedDesignSignal` | — (record) | An allowlist signal for the A-LM-08 sync: ONLY `featureWeightDeltas`, `defectToFixPatterns`, `aggregatedQualityStats`, `allowlistFields`. Raw screenshots/text, PII, `tenant_id`, source paths, exact prompt are forbidden |
| Provider of the keys of the tenant | `NN.DesignConversionDomain/Privacy/ITenantKeyProvider.cs` | `ITenantKeyProvider` (contract) | `ResolveExternalAiKey(tenantId)`, `ResolveMasterTrainingKey()` | Isolation of the keys of the external AI: at runtime it gives the key of the tenant by `X-Tenant-Id` (the key of tenant A is not visible to tenant B); in training it gives a separate master-tenant key; absence of the key of the tenant → `Fail("TENANT_KEY_MISSING")` without a fallback |
| Implementation of the provider of keys | `NN.DesignConversionDomain/Privacy/TenantSecretResolver.cs` | `TenantSecretResolver : ITenantKeyProvider` | `ResolveExternalAiKey`, `ResolveMasterTrainingKey` | Resolves the secret per-tenant (secret store/key manager, NOT the common `appsettings.json`); the master key is a separate source for the training path |
| Tariff policy (input of the budget) | `NN.DesignConversionDomain/Policy/DesignTierPolicy.cs` | `DesignTierPolicy` | — (record) | The per-request input of the budget of the cycle, derived from the tariff of the tenant: `maxCandidates`, `maxRenderViewports`, `maxVisualLoops`, `allowExternalVisualAi`, `costBudget`. The fields are INPUTS of the amount of work, NOT numbers of quality. Does NOT influence `AccuracyThreshold`/`qualityThreshold` and the labels chosen/rejected (G-07 on ST-5+ST-6) |
| Resolver of the tariff | `NN.DesignConversionDomain/Policy/DesignTierPolicyResolver.cs` | `DesignTierPolicyResolver` | `Resolve(string tier) → DesignTierPolicy` | Maps the tariff of the tenant (free/paid/pro) to `DesignTierPolicy`/`LoopBudget`. The entry point of the tariff: FLOW-47 extracts `tier` from the subject of the token/`X-Tenant-Id` and passes the string to the EXE (thin host, R-17: without an algorithm); the resolver lives in the core (R-06/R-16) and is called in the EXE at the entrance, the result is put into `DesignConversionInput.loopBudget`. The ceilings/defaults live in `LoopConfiguration` (ST-6), the per-tier limit is here |
| Tracker of the budget of the cycle | `NN.DesignConversionDomain/Flows/LoopBudgetTracker.cs` | `LoopBudgetTracker` | `ShouldContinue(LoopState) → bool` | Stop conditions of the improvement cycle ST-6: `true` while `accuracy < AccuracyThreshold` AND `remainingCycles > 0` AND `iteration < min(MaxIterations, maxVisualLoops)` AND the unit is not not_ready; otherwise stop. Takes the budget from `DesignTierPolicy`/`LoopBudget`. Not runtime-authority on quality: only the sequencing of the cycle (the Flow owns the order, see §1 algorithm 6) |
| Writer of the trace of decisions | `NN.DesignConversionDomain/Flows/PolicyTraceWriter.cs` | `PolicyTraceWriter` | `Record(LoopStopDecision, string artifactRef)` | Verifiability: for EVERY stop decision it writes a record (the stop outcome is one of the typed `ImprovementStopReason` (9 values): the tracker gives the 4 budget/threshold ones `quality_threshold_met`/`max_loops_reached`/`max_cost_reached`/`not_ready`; selector/validator/render give `no_improvement`/`regression_detected`/`rollback_to_previous_best`/`quarantined`/`render_failed`; + iteration, accuracy, budget, artifact ref) into the trace artifact `artifacts/design-conversion/{requestId}/loop-trace/`. Does not influence the verdict; makes the cycle observable for Gate B of ST-6 |

### Block 2: the EXE host (out-of-process server)

| Component | New file (path) | Class | Key method | What it does |
|---|---|---|---|---|
| EXE entry point | `NN.DesignConversionDomain.Host/Program.cs` | — (top-level) | `Main` | Starts the ASP.NET Minimal API (listens on HTTP, the single transport host→core); the internal route `POST /internal/design-conversion/evaluate` accepts `ConversionRequest{tenantId, html, css, tree, imageBytes, loopBudget}` (`loopBudget` is the per-request budget of the cycle from the tariff, filled by FLOW-47); registers `ILearningMachine`, `ILogicalOrchestrator`, `IModelRepository`; wraps 25.ModelServer + 15.OrchestratorModel. The internal seam is behind the public boundary (§1.1), is not exposed to the client/platform as a product API |

### Block 3: xiigen-flows FLOW-47 (internal intake; repository xiigen-flows-dot-net-angular)

> FLOW-47 is **the internal** intake/orchestration behind the public boundary `xiigen-platform` (§1.1). The public submit/job-polling is on the platform (`UNKNOWN_UNTIL_DISCOVERY` until Check 17), not here. The exact controller/route inside flows/the platform are recorded by the Pre-Execution Discovery Gate (Check 17) and are not invented in the plan.

| Component | New file (path in the flows repo) | Class | Key method | What it does |
|---|---|---|---|---|
| API entry point (internal intake) | `flows/FLOW-47-design-conversion/server/Xiigen.Flow.ConversionResultIntake.Api/Program.cs` | — (top-level) | `Main` | Minimal API: accepts from the platform the validated envelope html+css+**designTree**+designImage+previousResult+jobId (internal intake route, the exact path `UNKNOWN_UNTIL_DISCOVERY` until Check 17), as defence-in-depth checks the binding `X-Tenant-Id`↔token (without duplicating the product authorization of the platform), passes it to the Application layer |
| Application layer | `flows/FLOW-47-.../Application/ConversionService.cs` | `ConversionService` | `ConvertAsync` | Calls the EXE core through HTTP (`ConversionEexClient`, internal seam `/internal/design-conversion/evaluate`), forwards designTree without processing + the string `tier` (from the subject of the token/`X-Tenant-Id`) without computing the budget (the budget is resolved by the core, R-17), writes the status into `JobStatusStore` |
| Infrastructure layer (transport to the core) | `flows/FLOW-47-.../Infrastructure/ConversionEexClient.cs` | `ConversionEexClient` | `SendAsync` | **HTTP client to the EXE core** (`POST /internal/design-conversion/evaluate`, retry, timeout, X-Idempotency-Key): the only transport host→core (the source of truth for the seam; process-launcher/stdin-stdout is not used) |
| Infrastructure layer (job/status store) | `flows/FLOW-47-.../Infrastructure/JobStatusStore.cs` | `JobStatusStore` | `Upsert`, `Get` | The internal job/status store (internal status `pending\|running\|completed\|failed\|quarantined\|not_ready`); the public platform reads it for job-polling and maps internal→public (§1.1); the callback model is NOT used |

### Block 4: LocalTrainingProject (runner and Desktop/Local UI)

| Component | New file (path) | Class | Key method | What it does |
|---|---|---|---|---|
| Runner | `NN.DesignConversionDomain.Runner/Program.cs` | — (top-level) | `Main` | Starts the batch training: loads the DPO dataset, calls `TrainBatchAsync`, writes a report (accuracy, loss, rows, promotionDecision) |
| Desktop/Local UI | `NN.DesignConversionDomain.Runner/TrainingDashboard.cs` | `TrainingDashboard` | `ShowAsync` | Shows the progress of the training: accuracy%, new patterns, number of rows, decision (by the pattern of TatoebaPilotLoopRunner) |
| No-shortcut ablation | `LocalTraining/Ablation/AblationRunner.cs` | `AblationRunner` | `RunNoShortcutEval(checkpoint, heldOutWithoutSourceIds)` | A run of the trained model on a set with zeroed source/id fields (`heldOutWithoutSourceIds`); returns `NoShortcutEvalReport`. PASS = accuracy does NOT hold without the trained weights AND does not hold on the set with zeroed source/id (a proof against a deterministic id/source shortcut; separately from "without weights → not_ready") |
| Lifecycle probes | `LocalTraining/Lifecycle/LifecycleProbeRunner.cs` | `LifecycleProbeRunner` | `FreshLoadProbeAsync(checkpoint)`, `ContinueTrainingProbeAsync(checkpoint)` | `FreshLoadProbeAsync` imports the checkpoint into a **new** instance of the machine BEFORE the promotion (portability separately from accuracy); `ContinueTrainingProbeAsync` starts continued training from the loaded checkpoint; they return `LifecycleProbeReport` |
| Gate of the training decision | `LocalTraining/Gates/TrainingDecisionGate.cs` | `TrainingDecisionGate` (+ `enum TrainingDecision`, `record TrainingDecisionReport`) | `Decide(RunnerReport, LifecycleProbeReport, NoShortcutEvalReport)` | Returns `TrainingDecision { PromoteCandidate, Continue, Rollback, Quarantine }` and the per-decision `TrainingDecisionReport`; every outcome has an observable consequence (see Gate B ST-10/ST-11) |
| Promotion gate | `LocalTraining/Gates/PromotionGate.cs` | `PromotionGate` | `PromoteOrRollbackAsync(TrainingDecision, manifest, checkpoint)` | Updates the locator/publishes the weights (`IModelRepository.UploadAsync` on `25.ModelServer`) ONLY at `PromoteCandidate` (i.e. when fresh-load + continue-training + held-out PASS); otherwise rollback: the old checkpoint stays active, the weights are not published |

### Block 5: client integration (edits of existing files; CROSS-REPO: separate client repositories, not llm_mvp_core)

> The paths are absolute, from the root of the projects; these repositories are neighbours of `llm_mvp_core` but are not part of it (R-06). The edits are made in their own repositories.

| Component | File (existing; cross-repo; an edit) | What changes |
|---|---|---|
| Figma plugin | `C:\Projects\FigmaToCode-design-gen\src\ui\components\ai-enhance\AIService.ts` (fetch :228, `apiEndpoint?` :17) | Add the `designConversionEndpoint` config for the redirect to FLOW-47; if there is `designImage`, send it together with html+css |
| Canva adapter | `C:\Projects\CanvaToCode\src\app.tsx` (`handleGenerateCSS` :43) + transport `src\canva-adapter.ts` | In `handleGenerateCSS`: add the sending of html+css+designTree+designImage to FLOW-47 |

---

## Phase 0 · sub-Phase 0.5: Part A §3: quotes of the sample code (existing code; file:line; WHY/HOW)

> The system is not implemented yet. The quotes of blocks A–D are from **existing** domains and projects of `llm_mvp_core`, marked **[SAMPLE from existing code]**. The quotes of block E are from **separate client repositories** (neighbours of `llm_mvp_core`, not part of it), marked **[CROSS-REPO SAMPLE]** with the absolute path. All quoted files exist as code today; the new code mirrors these patterns.

---

### Block A: contracts of the levels ILogicalUnit / ILogicalFlow / ILogicalOrchestrator / ILearningMachine / ILearningMachinePair

**[SAMPLE from existing code]**
`00.Core/LogicalContracts.cs:97` — `interface ILogicalUnit<TInput, TOutput>`

- **WHY:** The contract of level 2 is an atomic trainable unit. It accepts `LogicalUnitRequest<TInput>`, returns `OperationResult<LogicalUnitResult<TOutput>>`. Exactly this contract must be implemented by CriticUnit and ImproverUnit: they are the smallest autonomous unit that learns and makes inferences.
- **HOW:** `CriticUnit : ILogicalUnit<CriticInput, QualityVerdict>` and `ImproverUnit : ILogicalUnit<ImproverInput, ImproverOutput>` (typed proposal, K3/K4) implement `ExecuteAsync` of this same interface. The signature of the method, the type of the request and the type of the answer are identical.

---

**[SAMPLE from existing code]**
`00.Core/LogicalContracts.cs:166` — `interface ILogicalFlow<TInput>`

- **WHY:** The contract of level 3. A flow coordinates several units into a sequence; it is not trained itself, it only calls the units. The iterative loop Critic→Improver lives exactly here.
- **HOW:** `DesignConversionFlow : ILogicalFlow<DesignConversionFlowInput>` implements `ExecuteAsync(LogicalFlowRequest<TInput>)` by the same contract. The number of iterations and the stop threshold are parameters of the request, not hardcoded in the units.

---

**[SAMPLE from existing code]**
`00.Core/LogicalContracts.cs:202` — `interface ILogicalOrchestrator`

- **WHY:** The contract of level 4. The orchestrator gets a high-level task and manages the flow. It is returned from `ILearningMachine.GetOrchestratorAsync`: this is the entry point for the runtime.
- **HOW:** `DesignConversionOrchestrator : ILogicalOrchestrator` implements `RunAsync(LogicalOrchestratorRequest)`. Precisely it is returned by `DesignConversionLearningMachine.GetOrchestratorAsync()`.

---

**[SAMPLE from existing code]**
`00.Core/LearningMachineContracts.cs:208` — `interface ILearningMachine<TDomain>`

- **WHY:** The contract of level 5 is the main trainable machine. It declares `TrainBatchAsync`, `EvaluateAsync`, `ExportAsync`, `ImportAsync`, `GetOrchestratorAsync`. The Train* methods exist only at this level (A-LM-02).
- **HOW:** `DesignConversionLearningMachine : ILearningMachine<DesignConversionDomain>` implements all five methods. No Train* leaks into the Flow or the Unit.

---

**[SAMPLE from existing code]**
`00.Core/LearningMachineContracts.cs:245` — `interface ILearningMachinePair<TPersonal, TGlobal>`

- **WHY:** The contract of the pair Personal+Global with an anonymous sync. It is necessary so that the common signal improves the global model without disclosing the private designs of the tenant.
- **HOW:** `DesignConversionLearningMachinePair` is the owner of the training orchestration: `TrainBatchAsync(TrainingBatch, TrainingDispatchPolicy)` dispatches the accepted batch to the legs (tenant-scoped → Personal leg, anonymized accepted signals after `PrivacyRedactionValidator`/G-21 → Global leg, `Both` to both; writes `TrainingDispatchReport`), plus it implements `SyncPersonalToGlobalAsync` and `PullGlobalToPersonalAsync`. Train* stays at the level Pair/ILearningMachine (A-LM-02). The runner calls the pair, not Global directly. Private designs do not get into sync/Global.

---

### Block B: the training lifecycle (reference: 27.TranslationDomain)

**[SAMPLE from existing code]**
`27.TranslationDomain/TranslationMachine.cs:45`, the method `TrainBatchAsync`

- **WHY:** The reference sample of an implementation of `TrainBatchAsync` for ILearningMachine. It accepts a batch of DPO (Direct Preference Optimization) pairs, iterates over the rows, calls the unit trainer, saves an intermediate checkpoint, returns the metrics (accuracy, rows, loss).
- **HOW:** `DesignConversionLearningMachine.TrainBatchAsync` (per-leg, Global or Personal) repeats this structure: iteration over the DPO triples from `DpoDatasetBuilder`, a call of `SharedStore.UpdateAsync` for updating the KNN (K-Nearest Neighbours) memory, return of the metrics in the same format. It is called from the Pair dispatcher (`DesignConversionLearningMachinePair.TrainBatchAsync` → `TrainingDispatchPolicy.Route` → the needed leg, §1 algorithm 5b) and not directly by the runner, therefore both legs are trained (Personal on tenant-scoped pairs, Global on anonymized ones).

---

**[SAMPLE from existing code]**
`27.TranslationDomain/TranslationMachine.cs:106`, the call `trainer.TrainOnExample`

- **WHY:** It shows how the batch trainer delegates the per-sample update of the state to the unit trainer. Every row of the batch is a separate call with chosen/rejected; the trainer updates the internal state.
- **HOW:** `DesignConversionLearningMachine` similarly calls `SharedStore.UpdateAsync(chosen, rejected)` for every DPO pair without accumulating state in the machine itself.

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
`27.TranslationDomain/TranslationStructuredBatchBuilder.cs:7` — `record TranslationTrainReadyPair`

- **WHY:** A sample of the structure of a DPO pair for the batch builder: the fields `chosen`, `rejected`, `quarantine`, the metadata (source, reason, phrasing). Exactly this format is consumed by `TrainBatchAsync`.
- **HOW:** `DpoDatasetBuilder.BuildAsync` mirrors the lifecycle structure of the sample (chosen/rejected/quarantine + metadata), but **the schema of the row is NOT a translation of `TranslationTrainReadyPair` but the canonical DCM-native vector of the guide `dcm-dpo-construction-GUIDE.md` §4** (the single source of truth, see ST-8 `DpoPair.cs`). The fields of the sample are mapped to the canonical ones like this: `chosen_html_css`/`rejected_html_css` → `chosen`/`rejected`; `defects[]`+`teacher_verdict` → `teacher_labels` (with `reason`/`teaching_point`); `quarantine_flag` → `validation_outcome ∈ {accepted, quarantine, rejected}`; the mandatory fields that are absent in the sample are added: `unit`, `unit_internal_state_snapshot`, `source_design_snapshot`, `candidate_result`, `pair_family`, `curriculum_tier` and the provenance `sourceHash`/`renderHash`/`diffHash`/`checkpointRef`/`modelUnitIds`. The format of the file is JSONL, the same.
  > **Rejected template (anti-leakage grounding, pinned against a merge of codex).** The codex schema of the DPO row keeps the thin `source_ref` (`DpoPair { chosen, rejected, reason, source_ref, ... }`) and in `Addendum DesignDpoRow` still carries `prompt`. Both fields are FORBIDDEN in our canonical schema §4: `source_ref` (a thin pointer) is replaced with the full `source_design_snapshot` (a normalized snapshot of `tree/tokens/constraints/diff_refs`: grounding of the DPO vector on the content of the source and not on a reference), and `prompt`/exact-prompt is not stored at all (§10; instead of it there is the provenance hash `promptTraceHash` in `CandidateTrace`, not the text itself). The anti-leakage jq assert 8-G2 structurally rejects `source_ref` and `prompt`; in a future merge of the codex text these two fields are NOT returned into `DpoPair.cs`.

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
`25.ModelServer/Contracts/IModelRepository.cs:8` — `LoadWeightsAsync`; `:14` — `UploadAsync`

- **WHY:** The publication of the weights through `IModelRepository` is the only approved path for the Global model (decision A-LM-07). Without it the weights are not discoverable for other tenants and do not pass the locator gate.
- **HOW:** `DesignConversionLearningMachine.ExportAsync` calls `IModelRepository.UploadAsync` with `DesignConversionManifest`. `LoadCheckpointAsync` calls `LoadWeightsAsync(unitId, serverBaseUrl, localFallbackPath)` at the start from the Global checkpoint. There is no method `DownloadAsync` in `IModelRepository`: the loading of the weights goes only through `LoadWeightsAsync` (see the contract `25.ModelServer/Contracts/IModelRepository.cs`).

---

**[SAMPLE from existing code]**
`25.ModelServer/Local/LocalModelRepository.cs`
`25.ModelServer/Remote/RemoteLogicalUnitProxy.cs`
`25.ModelServer/Remote/InMemoryRemoteUnitLocator.cs`

- **WHY:** Three components of the infrastructure: a local storage of the weights, a proxy for a remote unit, an in-memory locator. Together they implement `IRemoteUnitLocator`: a discovery mechanism without hardcoded addresses.
- **HOW:** The EXE host registers `DesignConversionLearningMachine` through `InMemoryRemoteUnitLocator`. FLOW-47 gets the proxy through `IRemoteUnitLocator.LocateAsync` instead of a direct HTTP address.

---

**[SAMPLE from existing code]**
`42.ProjectWikiDomain/DocumentationGeneratorManifestPublisher.cs:30`: `PublishAsync` (the pattern of publishing a manifest; one of the *ManifestPublisher.cs in the domain)

- **WHY:** A sample of how a domain publishes a manifest with a checkpoint reference through ModelServer. The manifest contains the version, the accuracy, the path, the hash: enough for reproducibility and rollback.
- **HOW:** `DesignConversionLearningMachine.ExportAsync` follows the same structure: creates `DesignConversionManifest`, fills all fields, publishes through `IModelRepository.UploadAsync`.

---

### Block D: the host: the pattern of FLOW-38 (learning-loop receiver)

**[SAMPLE from existing code]**
`flows/FLOW-38-rag-quality-feedback/server/Xiigen.Flow.RagQualityFeedback.Api/Program.cs`

- **WHY:** "Learning-loop receiver" is the pattern of an API host for receiving feedback with the quality and starting the training. It uses `X-Idempotency-Key` and `If-Match` for deduplicate and conditional update. Exactly this pattern is needed by FLOW-47: accept html+css+designTree+designImage, pass them to the EXE over HTTP, return the result.
- **HOW:** `FLOW-47/server/.../Program.cs` copies the structure of FLOW-38: the same middleware, the same idempotency headers, the same Application/Infrastructure split. Only the business logic changes (conversion instead of RAG-feedback).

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

### Block E: client integration (CROSS-REPO: client repositories, not llm_mvp_core)

> **Important about the area:** the quotes of this block are from **separate client repositories** (neighbours of `llm_mvp_core` at the same level) and NOT from `llm_mvp_core`. The paths are given absolutely from the root of the projects: `C:\Projects\FigmaToCode-design-gen\…` and `C:\Projects\CanvaToCode\…`. These files exist as code of the clients today; the edits of the clients are made in their own repositories. These files are not part of `llm_mvp_core` itself (R-06: the logic of the client is as thin as possible, only the sending of the task to FLOW-47).

**[CROSS-REPO SAMPLE, client repo FigmaToCode]**
`C:\Projects\FigmaToCode-design-gen\src\ui\components\ai-enhance\AIService.ts:228`: `fetch` with a configurable endpoint (`const response = await fetch(endpoint, {`); `apiEndpoint?` itself is declared at :17, the default is selected at :188 (`config.apiEndpoint || DEFAULT_ENDPOINT`)

- **WHY:** The integration point of the Figma plugin with the AI backend. It sends `{ html, css, designImage, previousResult }` to a configurable endpoint. Precisely here the redirect to FLOW-47 has to be added instead of the current AI service.
- **HOW:** Add the field `designConversionEndpoint?: string` to the config. If it is there, a POST to FLOW-47 instead of the current provider. `designTree` is added to the body of the request to FLOW-47, it is the normalized output of `scanElements` (see the quote `controller.ts:19` below); the final inbound body = `{ html, css, designTree, designImage, previousResult }`. The client only packs the tree that is already computed and sends it, without processing (R-06).

---

**[CROSS-REPO SAMPLE, client repo FigmaToCode]**
`C:\Projects\FigmaToCode-design-gen\src\plugin\core\controller.ts:19`: the function `scanElements` (declared at :19; pipeline calls at :40, :439, :502)

- **WHY:** The deterministic converter of the Figma tree into html+css. Precisely its output (the normalized tree of the design) goes into AIService and further into our system as the field `designTree`. Context for understanding what FLOW-47 receives at the input.
- **HOW:** `scanElements` itself does not change. Its output (the tree) is now additionally put into the field `designTree` of the body of the request to FLOW-47: the client takes the tree that is already computed and sends it as it is, without processing (R-06). The EXE core uses this tree as `tree` at the input of CriticUnit/ImproverUnit; the host does not synthesize the tree.

---

**[CROSS-REPO SAMPLE, client repo CanvaToCode]**
`C:\Projects\CanvaToCode\src\app.tsx:43`: the handler `handleGenerateCSS` (`const handleGenerateCSS = useCallback(...)`; trigger button at :130). The transport to Canva is `C:\Projects\CanvaToCode\src\canva-adapter.ts` (an adapter; `handleGenerateCSS` itself is not in it: the handler lives in `app.tsx`)

- **WHY:** The point of the CSS generation from a Canva design. The current implementation does something locally or through another API. Here the sending to FLOW-47 has to be added.
- **HOW:** In `handleGenerateCSS` (`app.tsx:43`) add a POST to FLOW-47 with `{ html, css, designTree, designImage }` (designTree is the normalized output of the Canva adapter, put in as it is, without processing on the client, R-06). Use the result (the corrected html+css) instead of the current output.

---

### Block F: the boundary of the types OperationResult<T>

> **Important for the joint EXE host - flows host:**
> The core (`NN.DesignConversionDomain`) uses `AgentInfrastructure.OperationResult<T>` (Rule 1, §OperationResult namespaces CLAUDE.md).
> FLOW-47 is a separate .NET project with its own answer types.
> At the joint EXE — FLOW-47 an explicit mapping is mandatory: `OperationResult<T>` → HTTP status + DTO.
> No `AgentInfrastructure.OperationResult<T>` must leak into the flows project.

---

## Phase 0 · sub-Phase 0.6: Part A §4: status of the components

| Component | Symbol | What works today | What is a stub / what is missing |
|---|---|---|---|
| FigmaToCodePlugin | ⚠️ | The converter Figma→HTML/CSS exists | The sending to the public xiigen-platform submit + the reading of the job API are not implemented (🆕) |
| CanvaToCodeApp | ⚠️ | The converter Canva→HTML/CSS exists | The sending to the public xiigen-platform submit + designImage + job-polling are not added (🆕) |
| XiigenPlatformPublicApi (public submit + job-polling) | 🆕 | — | The public addressee of the clients (§1.1); the exact controller/route are UNKNOWN_UNTIL_DISCOVERY (Check 17); not created |
| XiigenHostFlow47 (internal intake) | 🆕 | — | The internal intake behind the public boundary (§1.1); not created |
| JobStatusStore (FLOW-47) | 🆕 | — | The internal job/status store; read by the platform for job-polling; not created |
| DesignConversionEXE | 🆕 | — | The out-of-process core (internal `/internal/design-conversion/evaluate`) is not created |
| Teacher (render-QA + visual comparison) | 🆕 | — | The Playwright rendering and the diff module are not created |
| ExternalAIJudge | ✅ | The external service (Claude / OpenAI / Gemini) is available over HTTP | The adapter call from the Teacher is not written |
| SqlResultsDB | 🆕 | — | The table design_conversion_results is not created |
| DesignConversionPair / Global / Personal | 🔶 | Contract/scaffold on the model of TranslationDomain | There is no training, checkpoint/manifest is absent; the Pair = the owner of the training orchestration (`TrainBatchAsync(batch, TrainingDispatchPolicy)` → both legs), the implementation is not written |
| TrainingDispatchPolicy (+ TrainingDispatchReport) | 🆕 | — | The deterministic routing of the batch to the legs (Personal/Global/Both) + dispatch report (observability of "both legs are trained", §1 algorithm 5b) is not implemented |
| PrivacyRedactionValidator | 🆕 | — | The redaction of private fields before the sync (`Redact`/`AssertNoPrivateFields`) is not implemented |
| AnonymizedDesignSignal | 🆕 | — | The allowlist-only sync signal (only generalized fields) is not created |
| ITenantKeyProvider / TenantSecretResolver | 🆕 | — | The per-tenant runtime key + the master key in training are not implemented; ST-5 still uses one key from appsettings |
| DesignTierPolicy / DesignTierPolicyResolver | 🆕 | — | The record of the budget of the cycle + the resolver of the tariff (free/paid/pro → LoopBudget) are not created; for now the budget of the cycle is taken as the static default of LoopConfiguration |
| LoopBudgetTracker | 🆕 | — | The stop conditions of the improvement cycle (`ShouldContinue`) are still inline in the cycle of ST-6; a separate tracker with the budget from the tariff is not singled out |
| PolicyTraceWriter | 🆕 | — | The writing of a trace for every stop decision of the cycle (verifiability) is not implemented; the trace artifact `loop-trace/` is not written |
| DesignConversionOrchestrator | 🔶 | The contract is registered in the registry | A real start of the flow is not verified |
| DesignConversionFlow | 🔶 | The contract is registered in the registry | The cycle Critic→Improver is not implemented |
| CriticUnit | 🔶 | The ILogicalUnit contract exists | There is no training; the scaffold honestly returns not_ready |
| ImproverUnit | 🔶 | The ILogicalUnit contract exists | There is no training; the scaffold honestly returns not_ready |
| ModelServer25 | ✅ | Works by the reference A-LM-07; export/import/manifest | Concrete weights of DesignConversionDomain are not loaded |
| LocalTrainingProject | 🆕 | — | The training project is not created |
| AblationRunner (no-shortcut) | 🆕 | — | `RunNoShortcutEval` on `heldOutWithoutSourceIds` is not implemented |
| LifecycleProbeRunner (fresh-load / continue-training) | 🆕 | — | `FreshLoadProbeAsync`/`ContinueTrainingProbeAsync` before the promotion are not implemented |
| TrainingDecisionGate | 🆕 | — | The gate of the outcomes promote/continue/rollback/quarantine + the per-decision report is not implemented |
| PromotionGate | 🆕 | — | `PromoteOrRollbackAsync` (the locator only after fresh-load+continue-training PASS) is not implemented |
| ArtifactRef lifecycle (ST-7) | 🆕 | — | `ArtifactRef`/retention/quarantine/purge/tombstone + SchemaMigration/CompatibilityMatrix (improvement 4) are not implemented |
| DpoExportRun + dpo_export_manifest.json (ST-8) | 🆕 | — | Reproducible export (seed/ordering/byte-identical manifest/SOURCE_SNAPSHOT_CHANGED, improvement 3) is not implemented |
| SafeRenderDocumentBuilder/RenderSandboxPolicy/ViewportMatrixResolver/AssetResolver (ST-4) | 🆕 | — | Safe-document/sandbox/configurable-viewports/asset-allowlist (improvement 6) are not implemented |
| RuntimeRenderEvidenceService/RuntimeVisualDiffService (ST-6, Runtime/) | 🆕 | — | The runtime producer of `ComparisonEvidence` for the live cycle (a deterministic boundary INSIDE the EXE, separate from the eval-time Teacher; improvement from codex #1) is not implemented; no-passthrough (`rawDiff`↛`accuracy`) is kept |
| IVisualAiJudgeProvider + VisualAiJudgeProviderRegistry + JudgeResponse (ST-5) | 🆕 | — | The provider abstraction/fallback/malformed/cost-trace + the normalized JudgeResponse (improvement 7) are not implemented |
| ImproverProposalValidator/DeterministicBestCandidateSelector/CandidateAttemptStore (ST-6) | 🆕 | — | Typed proposal + deterministic gate + best-candidate/rollback + lineage (improvements 8/K3/K4) are not implemented |
| TrainingMetrics + TrainingApprovalAuthorityGate (ST-10/ST-11) | 🆕 | — | Speed/per-unit metrics + UNKNOWN ban + current-session authority gate (improvement 11) are not implemented |
| Production controls (Check 19, R-20) | 🆕 | — | InternalAuthGate/ArtifactAccessPolicy/LicenseAndDataUseGate/ProviderSecurityGate/CostBudgetLedger/observability (improvement 5) are not implemented |
| Pre-Execution discovery doc (Check 17) | 🆕 | — | `docs/discovery/dcm-platform-endpoint-location.md` (improvement 9) is not created; the platform paths are UNKNOWN_UNTIL_DISCOVERY |
| 27.TranslationDomain (reference) | ✅ | A full trainable domain, the sample of the architecture | Not affected |
| 42.ProjectWikiDomain (reference) | ✅ | Bootstrap ILogicalUnit + orchestration, a sample | Not affected |

---

### Completion Gate of Phase 0 (Architecture documentation)

> Exit conditions of Phase 0. All rows green → `phases_done += 1`, `done_phases += [Phase 0]`, transition to Phase 1.

- **0-G1 (§0 UML completeness + self-checkable counter of the coverage):** sub-Phase 0.1: the class diagram §0 contains `note for` for every class, a legend of the stereotypes and a table of simulations for ALL connections of §0 + both branches of the cycle of §1 (repeat/exit). **Self-audit of the coverage (and not "the table is long"):** the number of simulation rows for arrows = the number of arrows (`-->`/`..>`) classDiagram §0 (`arrows = 38`, all are covered, including 4 edges of the runtime render/diff); all branches of §1 are covered: `loop_branches=2/2` (repeat/exit), `pair_routing_branches=2/2` (personal/global), `key_isolation_branches=3/3` (tenant/master/missing). Any uncovered arrow/branch = HARD FAIL (not "enough rows"). The decisions on the client payload (`sourcePlatform`/`expectedDesignExports`/`viewportMetadata`) are fixed.
- **0-G2 (§5 hierarchy):** sub-Phase 0.2: all levels ILearningMachinePair→ILearningMachine→ILogicalOrchestrator→ILogicalFlow→ILogicalUnit with the types Input/Output and labelled execution chains (Scenario 1 inference, Scenario 2 training) are present; the rule of selecting the leg (Pair routing) is described.
- **0-G3 (§1 algorithms):** sub-Phase 0.3: for each of the 8 algorithms (Critic, Improver, Teacher, DPO-build, TrainBatchAsync, Pair-dispatch 5b, Sync 7, isolation of keys 8) the class+method, the input parameters and the step-by-step algorithm are named; the no-passthrough boundary (Critic↔Teacher) and "what it does NOT do" are stated.
- **0-G4 (§2 where the logic is):** sub-Phase 0.4: the tables of new files/classes by Blocks 1..5 (core/EXE/FLOW-47/LocalTraining/clients) with the path, the class, the key method and "what it does".
- **0-G5 (§3 code quotes):** sub-Phase 0.5: Blocks A–F: every quote is marked `[SAMPLE from existing code]`/`[CROSS-REPO SAMPLE]` (file:line) or `[NEW CODE, there is no sample in the repo]`, with WHY/HOW.
- **0-G6 (§4 status):** sub-Phase 0.6: one row per component with a status symbol (✅/⚠️/🔶/🆕) and an honest "what works / what is a stub".
- **0-G7 (Part A Completeness Contract):** §0–§5 are present at full depth; no forbidden-substitutions (functional-spec instead of an algorithm, class name instead of method+parameters, file:line instead of an explanation, §0 without `note for`). This is the reference basis for Phases 1..12.

---

## Phase 1: Foundations: contracts, scaffold of the domain, type barriers, boundary API/ownership

> **Phase 1** lays the foundation of the execution BEFORE any intake/core/training: it fixes the two-level boundary API/ownership (sub-Phase 1.1), the contracts of the levels ILearningMachine/ILogical* (sub-Phase 1.2), creates the scaffold of the subproject `NN.DesignConversionDomain` (sub-Phase 1.3) and the type barriers `ConversionResponse`/`QualityVerdict`/`TeacherLabelVerdict` (sub-Phase 1.4). This phase rests on the reference blocks of Phase 0 (§1.1, §3 Block A, §3 Block F) and prepares the ground for Phase 2+. The anchors `§1.1`, `§3 Block A`, `§3 Block F` are kept as stable names of sections.

### sub-Phase 1.1: Boundary API/ownership (§1.1)

- **1.1.1**: the two-level boundary is fixed: the public addressee of the clients = `xiigen-platform` (`POST /conversion/submit` + `GET /conversion/jobs/{jobId}`); the internal intake/orchestration = `FLOW-47` (in `xiigen-flows`); core/logic/training = `llm_mvp_core`. The source of truth is section **§1.1 "Project Ownership / API Boundary Matrix"** (above in the document): Repo roots (owns/does-not-own/canonical paths), Public vs Internal API Boundary, Forbidden ownership, caller-visible status mapping, public status-code matrix + error envelope.
- **1.1.2**: the single transport host→core `FLOW-47 → DesignConversionEXE` = HTTP (`ConversionEexClient`), see the section "Transport host→core"; named-pipe/stdin-stdout are not used.
- **1.1.3**: the Diagram Index `DCM-MMD-01..04` (§0.1) fixes the boundaries/bans of the edges (`client/platform → internal API of the core directly` is forbidden).

### sub-Phase 1.2: Contracts of the levels ILearningMachine / ILogical* (§3 Block A)

- **1.2.1**: confirm the sample contracts: `00.Core/LogicalContracts.cs:97` (`ILogicalUnit<TInput,TOutput>`), `:166` (`ILogicalFlow<TInput>`), `:202` (`ILogicalOrchestrator`); `00.Core/LearningMachineContracts.cs:208` (`ILearningMachine<TDomain>`), `:245` (`ILearningMachinePair<TPersonal,TGlobal>`). The source of truth on WHY/HOW is **§3 Block A**.
- **1.2.2**: fix the invariant A-LM-02: `Train*` exist ONLY at the level `ILearningMachine`/`ILearningMachinePair`; `ILogicalUnit`/`ILogicalFlow` are pure inference contracts (no Train* in Flow/Unit).
- **1.2.3**: the DesignConversion implementations of these contracts (`CriticUnit`/`ImproverUnit`/`DesignConversionFlow`/`DesignConversionOrchestrator`/`DesignConversionLearningMachine`/`DesignConversionLearningMachinePair`) are listed in §2 Block 1 as scaffold targets (created in sub-Phase 1.3, filled in Phases 3/6/10).

### sub-Phase 1.3: Scaffold of the subproject `NN.DesignConversionDomain`

- **1.3.1**: create the scaffold of the subproject `NN.DesignConversionDomain/` (csproj + folders `Contracts/`, `Units/`, `Flows/`, `Orchestration/`, `Training/`, `Privacy/`, `Policy/`, `Teacher/`) by the map of files §2 Block 1. The reference of the structure of the domain is `27.TranslationDomain`.
- **1.3.2**: the scaffold is honestly NOT trained: CriticUnit/ImproverUnit return `not_ready` (see §4 status 🔶); no deterministic substitutions (R-15/G-09). The full filling/training is in Phases 3/6/10.
- **1.3.3**: the host scaffold `NN.DesignConversionDomain.Host/` (Program.cs ASP.NET Minimal API) is designated as a target of Phase 3 (sub-Phase 3.1); here there is only the structure of the subproject.

### sub-Phase 1.4: Type barriers (ConversionResponse / QualityVerdict / TeacherLabelVerdict)

- **1.4.1**: `00.Core/DesignConversionContracts.cs`: `QualityVerdict { accuracy, defects[] }` is **the narrow unit verdict** of CriticUnit (accuracy from the trained weights+KNN, NOT from pixel-diff).
- **1.4.2**: `ConversionResponse { improvedHtml, improvedCss, accuracy, defects, status }` is **the wide EXE response**; it is NOT equal to `QualityVerdict` (the EXE packs the final HTML+CSS+status on top of the unit verdict). The boundary is fixed in §3 ST-3 and §1.1.
- **1.4.3**: `TeacherLabelVerdict` (also `ComparisonResult`) is **the labeling-only type** of the Teacher (field `rawAccuracy`, labels chosen/rejected); it is FORBIDDEN at the input of `DesignConversionFlow`/`Orchestrator`/`EXE`-runtime. The source of truth of the boundary of types is **§3 Block F** and the Hidden Determinism Guard (Phase 12).
- **1.4.4**: the namespace boundary `OperationResult<T>`: the core uses `AgentInfrastructure.OperationResult<T>`; at the joint EXE↔FLOW-47 an explicit mapping to HTTP status+DTO is mandatory; `AgentInfrastructure.OperationResult<T>` does not leak into the flows project (§3 Block F).

### Completion Gate of Phase 1 (Foundations)

> Exit conditions of Phase 1. All rows green → `phases_done += 1`, `done_phases += [Phase 1]`, transition to Phase 2.

- **1-G1 (boundary API/ownership):** §1.1 Repo-roots/Public-vs-Internal/Forbidden-ownership/status mapping are fixed; a single transport HTTP; the Diagram Index draws the ban on a direct call of the internal API by the client/platform.
- **1-G2 (contracts):** the sample contracts of §3 Block A are confirmed (file:line); A-LM-02 is pinned (Train* only on Pair/ILearningMachine); the DesignConversion implementations are listed as scaffold targets of §2 Block 1.
- **1-G3 (scaffold):** the scaffold `NN.DesignConversionDomain/` is created by §2 Block 1; it builds; CriticUnit/ImproverUnit are honestly `not_ready` without deterministic substitutions (ablation probe honest-untrained).
- **1-G4 (type barriers):** `QualityVerdict`≠`ConversionResponse`≠`TeacherLabelVerdict` are declared in `00.Core/DesignConversionContracts.cs`; a static/compilation test: the runtime assembly does NOT refer to `TeacherLabelVerdict`/`ComparisonResult`; `AgentInfrastructure.OperationResult<T>` does not leak into flows.
- **1-G5 (docs-sync, G-20):** when the contracts/subproject appear, `docs/COMPONENT-INTERFACES.md` (contracts + A-LM-02), `docs/SUBPROJECT-MAP.md` (new subproject), `docs/ARCHITECTURE.md` (node of the domain) are updated in the same slice.

---

## Phase 2: Intake: clients → public `xiigen-platform` → internal FLOW-47 (sub-Phases 2.1 ST-1, 2.2 ST-2)

> **Phase 2** implements the reception of the result of the conversion: sub-Phase 2.1 (ST-1): the thin clients FigmaToCode/CanvaToCode send to the public `xiigen-platform` (submit) and read the result by job-polling; sub-Phase 2.2 (ST-2): the internal intake FLOW-47 + JobStatusStore behind the public boundary. It rests on Phase 1 (boundary §1.1, type barriers). The anchors `ST-1`/`ST-2` are kept as stable names of the sub-Phases.

### Phase 2 · sub-Phase 2.1 · ST-1: integration of the clients (R-01, R-17; layer: clients)

> The sub-steps of this sub-Phase are numbered 2.1.K (see "Algorithm"/"Tests" below as 2.1.1…). The anchor `ST-1` is kept.

- **What we do.** We add to FigmaToCodePlugin and CanvaToCodeApp the sending of the conversion result to **the public platform `xiigen-platform`** (`POST /conversion/submit`) and the reading of the result through **the public job-polling** (`GET /conversion/jobs/{jobId}`). The client does NOT address FLOW-47 directly (§1.1) and does NOT use an outbound callback. Every client stays thin: it takes the already computed HTML+CSS+designTree (output of `scanElements`/the Canva adapter)+designScreenshots+previousResult, sets the per-client discriminator `sourcePlatform` (figma/canva) and optionally `expectedDesignExports[]`/`viewportMetadata[]`, and sends a POST to the public submit endpoint from the configuration. There is no algorithmic logic in the client: only packing (including the ready tree designTree and the constant `sourcePlatform`) + HTTP submit + polling; the client does not recompute and does not process the tree, does not compute `sourcePlatform` (hard-wired per-client).

- **What happens.** The user presses "Improve in DCM" → the client collects { sourcePlatform: "figma"|"canva", html, css, designTree, designScreenshots: [png_base64], expectedDesignExports?: [png_base64], viewportMetadata?, previousResult? } → `POST {platformBaseUrl}/conversion/submit` → waits for `202` + { jobId } → polling `GET {platformBaseUrl}/conversion/jobs/{jobId}` (caller-visible status `queued|running|succeeded|failed|not_ready`) → at `succeeded` shows the result. `sourcePlatform` is fixed per-client (Figma plugin → `"figma"`, Canva application → `"canva"`). `expectedDesignExports?`/`viewportMetadata?` are optional (see §0 "Decisions on the client payload"; if the client does not send them, the reference/viewports are resolved server-side). A callback receiver on the side of the client is NOT required (job-polling is more robust: see K2/§1.1).

- **Files (create / change):** *(the paths are aligned with §2, block 5, the source of truth; cross-repo, not llm_mvp_core)*
  - `C:\Projects\FigmaToCode-design-gen\src\ui\components\ai-enhance\AIService.ts` (existing; fetch :228, `apiEndpoint?` :17): add the field `conversionPlatformBaseUrl?: string` (public address of `xiigen-platform`) to the config and the method sendToDCM(payload) → submit + poll; the endpoint is configured through `apiEndpoint?` :17 (there is no separate `plugin.config.json` in the repository)
  - `C:\Projects\CanvaToCode\src\app.tsx` (existing; `handleGenerateCSS` :43): in `handleGenerateCSS` add the sending of html+css+designTree+designImage to the public `xiigen-platform` submit + polling of the job API; if needed, a new transport `C:\Projects\CanvaToCode\src\canva-adapter.ts`
  - Reference to §2: "Block 5: client integration" (both files are rows of the table of §2; repo `FigmaToCode-design-gen`, not `FigmaToCode`).

- **Documentation (the same slice: documentation-follows-code; skill `documentation-sync-SKILL`):** ST-1 edits only cross-repo client files (`FigmaToCode-design-gen`, `CanvaToCode`), does not create contracts/subprojects/registry in llm_mvp_core, therefore the canonical docs of llm_mvp_core do NOT change by this ST (explicitly checked by the Maintenance Map: not one applicable row). The documentation of the clients is in the slice of their own repositories. Gate (see G-20): there is no documentation drift in llm_mvp_core (no applicable trigger); this is recorded explicitly and not silently omitted.

- **UML/diagram (Check 18):** `DCM-UML-00` (§0 classes: the client node and the ban on the edge `client/platform → internal API of the core directly`) + `DCM-MMD-01` (boundary sequence `client → xiigen-platform (submit) → FLOW-47 → EXE`) + `DCM-MMD-02` (job-polling `client → GET /conversion/jobs/{jobId} → xiigen-platform → JobStatusStore`). See §0.1 Diagram Index; the governing rule is the centralized Check 18.
- **Code refs / discovery gate (Check 18):** known `file:line` (from §3 Block E, CROSS-REPO, not llm_mvp_core): `C:\Projects\FigmaToCode-design-gen\src\ui\components\ai-enhance\AIService.ts:228` (configurable-endpoint fetch), `:17` (`apiEndpoint?`), `:188` (`config.apiEndpoint || DEFAULT_ENDPOINT`); `C:\Projects\FigmaToCode-design-gen\src\plugin\core\controller.ts:19` (`scanElements` → `designTree`); `C:\Projects\CanvaToCode\src\app.tsx:43` (`handleGenerateCSS`); `C:\Projects\CanvaToCode\src\canva-adapter.ts` (Canva transport). The platform `POST /conversion/submit` / `GET /conversion/jobs/{jobId}` (exact controller/route/auth inside `xiigen-platform`) = `UNKNOWN_UNTIL_DISCOVERY` (`blocked` by Check 17 discovery gate; they are not invented).

- **Algorithm (→ §1, steps):**
  1. Class DCMClient (TypeScript, both clients), the method submitConversion(sourcePlatform, html, css, designTree, designScreenshots, previousResult?, expectedDesignExports?, viewportMetadata?). `sourcePlatform` is hard-wired per-client (figma/canva).
  2. Build the body of the request: { sourcePlatform, html, css, designTree, designScreenshots, expectedDesignExports?, viewportMetadata?, previousResult, idempotencyKey: uuid() } (designTree is the ready output of `scanElements`/the Canva adapter, put in as it is; `sourcePlatform` is the discriminator of the source for the per-platform lineage; `expectedDesignExports?`/`viewportMetadata?` optional, see §0 "Decisions on the client payload").
  3. `POST {platformBaseUrl}/conversion/submit` (the public addressee `xiigen-platform`) with the headers Content-Type: application/json, X-Idempotency-Key; the token of the tenant in Authorization (the platform authenticates).
  4. At `202` → save jobId, start polling `GET {platformBaseUrl}/conversion/jobs/{jobId}` every 3 sec until the status `succeeded` / `failed` / timeout 5 min (status `not_ready` → show "the model is being trained", not an error).
  5. At `succeeded` → return { improvedHtml, accuracy, defects } to the UI (the field `accuracy` from the public job result, a single name of the score in the whole document).

- **Sample code (→ §3):** The sample is `C:\Projects\FigmaToCode-design-gen\src\ui\components\ai-enhance\AIService.ts:228` (the existing fetch with a configurable endpoint; `apiEndpoint?` :17). Add the new method sendToDCM next to the existing callAI* methods; the body of the request of the form { html, css, designTree, designImage, previousResult } is sent to the public `xiigen-platform` submit (designTree is the output of `scanElements`, `controller.ts:19`, put in as it is), the result is read through the public job API. For Canva, an edit of `C:\Projects\CanvaToCode\src\app.tsx:43` (`handleGenerateCSS`). Corresponds to §3 Block E.

- **Gate B:** The client sends `POST /conversion/submit` with a correct body to the mock server of the public platform (msw interceptor) → receives `202` + the body `{ jobId, statusUrl, correlationId }` (form of a successful answer by §1.1); then `GET /conversion/jobs/{jobId}` (mock) → `200` + `{ jobId, status: succeeded, result, correlationId }`. Additionally (the public contract of the door, §1.1 status-code matrix): the mock platform at a repeat of the idempotency with another body → `409`, at an unsupported tier → `422`, at an exceeded budget → `429`, at the unavailability of the flow/core → `503`; in each of these cases the client correctly parses the body as the error envelope `{ code, message, correlationId, details? }` and shows an understandable status and NOT the raw `OperationResult`/internal cause. The test does not know about the algorithm of DCM and does NOT address FLOW-47: only the public platform contract submit + job-polling.

- **Tests:**
  - Unit: DCMClient.submitConversion with a mock fetch → check the form of the body, the headers, idempotencyKey is present; the address = the public `xiigen-platform` submit (not FLOW-47).
  - Unit (sourcePlatform discriminator): the Figma client sends a body with `sourcePlatform="figma"`, the Canva client with `sourcePlatform="canva"` (hard-wired per-client, not computed); the field is always present in the public submit body (checked by the §1.1 public submit DTO).
  - Unit (optional payload fields): when `expectedDesignExports[]`/`viewportMetadata[]` are given, they get into the body as separate fields (expectedDesignExports ≠ designScreenshots); when they are not given, the fields are absent/null, and this is valid for the public door (server-side fallback by §0 "Decisions on the client payload").
  - Unit (form of a successful answer, §1.1): `202` → the client reads `{ jobId, statusUrl, correlationId }` and then polling on `statusUrl`; `GET job` `200` → the client reads `{ jobId, status, result?, error?, correlationId }` (status ∈ the caller-visible set).
  - Integration: FigmaToCode plugin + mock public platform endpoint → `202` + job-polling → `succeeded`.
  - Negative: platformBaseUrl is empty → an understandable error in the UI, not a crash.
  - Negative: designImage/screenshots is absent → the client forms a body with null → the mock platform returns 400 (we check that the client handled the answer correctly).
  - Negative (public codes of the door, §1.1 status-code matrix): the mock platform returns `409` (repeat of idempotency/If-Match with another body), `422` (unsupported tier), `429` (budget/quota), `503` (flow/core not available) → in every case the client shows an understandable status (not a crash) and does NOT forward the raw text of the internal error into the UI.
  - Negative (form of the envelope, invariant of no leak §1.1): an error answer of the public door has the form `{ code, message, correlationId, details? }`; the client relies on `code`/`message`/`correlationId`, and the test checks that there are NO `OperationResult<T>` internals / internal reason / stack trace in the answer.
  - Negative (boundary): there is no attempt to address the internal FLOW-47/`/internal/...` directly in the client code (static check: the client knows only the public platform base URL, §1.1 Forbidden ownership).
  - Honest-untrained: the public job API returned `not_ready` → the client shows "The model is still being trained", not an empty screen (ST-1 by itself is a deterministic client adapter).

---

### Phase 2 · sub-Phase 2.2 · ST-2: internal intake FLOW-47 + job/status store (R-01, R-17; layer: xiigen-flows, .NET 10)

> The sub-steps of this sub-Phase are numbered 2.2.K. The anchor `ST-2` is kept.

> **Boundary (§1.1).** FLOW-47 is **the internal** intake/orchestration BEHIND the public boundary `xiigen-platform`. The public reception from the client (`POST /conversion/submit`) and the public reading of the result (`GET /conversion/jobs/{jobId}`) are on the platform (see §1.1; the exact controller/route of the platform are `UNKNOWN_UNTIL_DISCOVERY`, recorded by Check 17). FLOW-47 receives **an already validated envelope** from the platform and calls the core through the internal seam. FLOW-47 does NOT expose a public client endpoint and does NOT send an outbound callback: the result is given to the client through the public job-polling of the platform, which reads `JobStatusStore`.

- **What we do.** We create the internal FLOW-47 in the repository xiigen-flows after the sample of FLOW-38. The flow accepts from the platform an already authenticated envelope of the design conversion, as defence-in-depth checks the binding `X-Tenant-Id`↔token (without duplicating the product authorization of the platform), forwards the body (including designTree) to DesignConversionEXE through the internal HTTP seam (`POST /internal/design-conversion/evaluate`), keeps `JobStatusStore` (status of the task), the result is published to the client through the public job API of the platform (the callback is NOT used).

- **What happens.** XiigenHostFlow47 (ASP.NET 10 MinimalAPI) is registered as the internal design-conversion intake; accepts from `xiigen-platform` the validated envelope { tenantId, html, css, designTree, screenshots, previousResult?, jobId } (internal intake route behind the public boundary); as defence-in-depth checks that `X-Tenant-Id` corresponds to the subject of the token; calls DesignConversionEXE through the internal seam `POST /internal/design-conversion/evaluate` via `ConversionEexClient`; writes the status of the task into `JobStatusStore` (`pending`→`running`→`completed`/`failed`/`quarantined`/`not_ready`); the public platform reads this store through `GET /conversion/jobs/{jobId}` and maps the internal→public status (§1.1). An outbound callback to the client is NOT sent (job-polling is more robust, K2).

- **Files (create / change):** *(the paths are aligned with §2, block 3, the source of truth; repo xiigen-flows-dot-net-angular, convention `flows/FLOW-NN-.../server/Xiigen.Flow.*`)*
  - `flows/FLOW-47-design-conversion/server/Xiigen.Flow.ConversionResultIntake.Api/Xiigen.Flow.ConversionResultIntake.Api.csproj`: a new project
  - `flows/FLOW-47-design-conversion/server/Xiigen.Flow.ConversionResultIntake.Api/Program.cs`: Minimal API (top-level `Main`), internal intake route (behind the public boundary; the exact path inside flows is `UNKNOWN_UNTIL_DISCOVERY` until Check 17), defence-in-depth auth middleware (`X-Tenant-Id`↔token)
  - `flows/FLOW-47-design-conversion/server/Xiigen.Flow.ConversionResultIntake.Infrastructure/ConversionEexClient.cs`: the HTTP client to DesignConversionEXE (`POST /internal/design-conversion/evaluate`, JSON, retry, timeout, X-Idempotency-Key), the single transport host→core (the source of truth by §2 Block 3), without process-launcher/stdin-stdout
  - `flows/FLOW-47-design-conversion/server/Xiigen.Flow.ConversionResultIntake.Infrastructure/JobStatusStore.cs`: the internal job/status store (`Upsert`/`Get`; internal status `pending|running|completed|failed|quarantined|not_ready`); read by the public platform for job-polling (§1.1)
  - `flows/FLOW-47-design-conversion/server/Xiigen.Flow.ConversionResultIntake.Api/appsettings.json`: ExeBaseUrl (HTTP address of the EXE service, internal seam)
  - Reference to §2: "Block 3: xiigen-flows FLOW-47" (rows of the table of §2; convention `flows/FLOW-47-design-conversion/server/...`, not `xiigen-flows/47.*`).

- **Documentation (the same slice: documentation-follows-code; skill `documentation-sync-SKILL`):** FLOW-47 lives in a separate repository `xiigen-flows-dot-net-angular` (not llm_mvp_core), therefore the canonical docs of llm_mvp_core (SUBPROJECT-MAP/COMPONENT-INTERFACES) do NOT change by this ST. In the same slice only this is updated:
  - `docs/ARCHITECTURE.md`: the node/edge "public `xiigen-platform` → internal FLOW-47 → EXE core" (the host proxies, the logic is in the core, R6), so that the canonical diagram reflects the two-level boundary §1.1.
  If the repository of FLOW-47/the platform has its own documentation of the host, it is updated in its slice. Gate (see G-20): the change of the integration point of the host is reflected in ARCHITECTURE.md; cross-repo docs are in the slice of that repo. The work order of the executor of ST-2 carries the loaded skill `documentation-sync-SKILL`.

- **UML/diagram (Check 18):** `DCM-UML-00` (§0 classes: the nodes FLOW-47/`ConversionEexClient`/`JobStatusStore` and the seam host→core) + `DCM-MMD-01` (boundary sequence: FLOW-47 as the internal intake behind the public boundary `xiigen-platform`) + `DCM-MMD-02` (job-polling/status: the platform reads `JobStatusStore`, the callback is not active). See §0.1 Diagram Index; the governing rule is the centralized Check 18.
- **Code refs / discovery gate (Check 18):** known `file:line` (from §3 Block D, samples of the host in the repo xiigen-flows): `flows/FLOW-38-rag-quality-feedback/server/Xiigen.Flow.RagQualityFeedback.Api/Program.cs` (learning-loop receiver: middleware, `X-Idempotency-Key`/`If-Match`, Application/Infrastructure split), `flows/FLOW-00-bundle-activation/server/Xiigen.Flow.BundleActivation.Api/Program.cs` (a minimal Minimal-API template), `flows/FLOW-31-design-intelligence-engine/...` and `flows/FLOW-41-canva-text-adapter/...` (`designImage`/`designTree` at the input, the same Application/Infrastructure pattern). The internal intake route of FLOW-47 (`Program.cs`) and the exact controller/route/middleware of the platform = `UNKNOWN_UNTIL_DISCOVERY` (`blocked` by Check 17; `docs/discovery/dcm-platform-endpoint-location.md` is filled in before the flows code).

- **Algorithm (→ §1, steps):**
  1. `Program.cs` (top-level Main) registers the **internal** intake route (behind the public boundary of the platform; the exact path inside flows is `UNKNOWN_UNTIL_DISCOVERY` until Check 17).
  2. The defence-in-depth middleware checks: `X-Tenant-Id` is not empty AND matches the subject of the token (tenant A cannot send under the X-Tenant-Id of tenant B); X-Idempotency-Key (UUID format). The product authorization of the tenant has already been done by the platform: FLOW-47 does not duplicate it. The body is the validated envelope { html, css, designTree, screenshots, previousResult?, jobId }.
  3. `JobStatusStore.Upsert(jobId, "running")`.
  4. ConversionEexClient.SendAsync(request): HTTP POST JSON to ExeBaseUrl, internal seam `POST /internal/design-conversion/evaluate` (designTree is forwarded without processing), reading of the HTTP response JSON with a timeout of 10 min, retry/idempotency by X-Idempotency-Key.
  5. The result (ConversionResponse, see ST-3) → `JobStatusStore.Upsert(jobId, "completed")` (or `failed`/`quarantined`/`not_ready`); the public GET job API of the platform then reads this status. An outbound callback is NOT sent.
  6. At an error of the EXE → `JobStatusStore.Upsert(jobId, "failed")` with a safe reason (the internal cause does not leak into the public status).

- **Sample code (→ §3):** The sample is `flows/FLOW-38-rag-quality-feedback/server/Xiigen.Flow.RagQualityFeedback.Api/Program.cs` (FLOW-38, an analogous Minimal API structure: middleware, X-Idempotency-Key, Application/Infrastructure split; corresponds to §3 Block D). The method ConversionEexClient.SendAsync is the HTTP client to the EXE service (`HttpClient` with retry/timeout/X-Idempotency-Key) on the internal seam; process-launcher/stdin-stdout is not used (see the block "Transport host→core").

- **Gate B (final: the real endpoint of FLOW-47):** e2e through the real HTTP host of FLOW-47 brought up in the process (WebApplicationFactory / Kestrel TestServer): a real HTTP POST to the internal intake route of FLOW-47 with the validated envelope { html, css, designTree, screenshots, jobId } and the headers X-Tenant-Id, X-Idempotency-Key (X-Tenant-Id matches the subject of the token) → the answer is accepted, `JobStatusStore` for `jobId` goes `running`→`completed`. A mock is permissible ONLY at the HTTP boundary of the EXE behind the host (the mock EXE as the HTTP endpoint `/internal/design-conversion/evaluate`, `ConversionEexClient` hits it); the HTTP host of FLOW-47 itself is real. The outbound callback is NOT checked (there is none). Additionally (the internal conditions that the public door maps to the codes of the door §1.1): a repeat of the same `X-Idempotency-Key` with the same body → the same `jobId` without a repeated internal HTTP call of the EXE (source of the public idempotency `202`/`409`); the EXE is not available (connection refused/timeout) → `JobStatusStore`=`failed`/`not_ready` with a safe reason (source of the public `503`, the internal cause does not leak across the boundary). The public HTTP codes `409/422/429/503` themselves and the form of the error envelope `{ code, message, correlationId, details? }` are the contract of the public door `xiigen-platform` (checked on the platform contract, see ST-1 Gate B / §1.1), FLOW-47 does NOT expose them to the client; tier/budget (source of `422`/`429`) is determined by the platform from the token, not by a header of the request. The intermediate integration test with the mock EXE (see below) closes a narrow branch but is not the final gate (Rule 2, governance gate G-08).

- **Tests:**
  - Unit: ConversionEexClient with mock HTTP (mock HttpMessageHandler) → a correct JSON-body POST to the internal seam, reading of the HTTP response, retry/idempotency by X-Idempotency-Key.
  - Unit: JobStatusStore: `Upsert`/`Get` round-trip; transitions `pending`→`running`→`completed`/`failed`/`quarantined`/`not_ready`.
  - Integration (intermediate, mock EXE): the full internal route intake → EXE(mock HTTP endpoint `/internal/...`) → `JobStatusStore`=`completed`. Marked as a narrow intermediate evidence base, not the final gate (Rule 2).
  - **e2e/host (final gate, the real endpoint of FLOW-47):** bring up the real FLOW-47 Minimal API through WebApplicationFactory / Kestrel TestServer; perform a real HTTP POST to the internal intake route (a real HTTP client, not an in-proc call of the handler) with a validated envelope that includes designTree → check that `ConversionEexClient` hit the mock EXE on `/internal/design-conversion/evaluate` and that `JobStatusStore` for `jobId` became `completed`. The EXE behind the host is a mock HTTP endpoint (permissible at the HTTP boundary of the core); the HTTP host is real. This row operationalizes Rule 2 / G-08 (the real endpoint of FLOW-47).
  - Negative: the EXE service is not available (HTTP connection refused) → `JobStatusStore`=`failed` with a safe reason; timeout of the HTTP response of the EXE → `failed`/`not_ready`. This is the internal source of the public `503` (§1.1): the safe reason is in the store, the internal cause (connection refused/stack) does NOT go across the boundary.
  - Auth (defence-in-depth): X-Tenant-Id does not match the subject of the token → rejected (403); without X-Tenant-Id → 400; a duplicated X-Idempotency-Key with the same body → the same jobId without a repeated internal HTTP call of the EXE (source of the public idempotency `202`/`409` on the platform, §1.1).
  - Boundary (non-leak, invariant §1.1): the result/error from `JobStatusStore` that the platform reads carries only safe `code`/`message`/`correlationId`-compatible fields; FLOW-47 does NOT expose outside `OperationResult<T>` internals, internal reason strings or the stack of the EXE (the test checks the absence of internal fields in what is accessible to the public door). `quarantined`→public `failed` with a safe reason (mapping §1.1).
  - Boundary (ownership, static): FLOW-47 does not expose a public client endpoint submit/job and does NOT itself form the public error envelope/public codes `409/422/429/503`: this is the contract of `xiigen-platform` (§1.1); the public reception/reading/codes of the door are only on the platform; tier/budget are determined by the platform from the token, not by a header (source of `422`/`429`).
  - Honest-untrained: not applicable (ST-2 is a deterministic host adapter, not a trainable unit).

---

### Completion Gate of Phase 2 (Intake)

> Exit conditions of Phase 2 (sub-Phases 2.1 ST-1 + 2.2 ST-2 are BOTH completed). All rows green → `phases_done += 1`, `done_phases += [Phase 2]`, transition to Phase 3.

- **2-G1 (sub-Phase 2.1: clients, Gate B ST-1):** the client sends `POST /conversion/submit` to the mock of the public platform → `202` + `{ jobId, statusUrl, correlationId }`; `GET /conversion/jobs/{jobId}` → `200` + caller-visible status; `sourcePlatform` (figma/canva) in the body; the optional `expectedDesignExports[]`/`viewportMetadata[]` are correctly passed/omitted; the codes of the door `409/422/429/503` are parsed as the error envelope (not raw internal).
- **2-G2 (sub-Phase 2.2: FLOW-47, Gate B ST-2, Rule 2):** e2e through the REAL endpoint of FLOW-47 (WebApplicationFactory/Kestrel): a real HTTP POST to the internal intake → `ConversionEexClient` hits the mock EXE on `/internal/design-conversion/evaluate`, `JobStatusStore` `running`→`completed`; helper/PowerShell without a real HTTP host is not the final gate.
- **2-G3 (the border of §1.1/G-23, boundary):** statically: the client does NOT address FLOW-47/`/internal/...` directly (knows only the public platform base URL); FLOW-47 does NOT expose a public client endpoint and does not itself form the public codes/error envelope (this is the contract of the platform).
- **2-G4 (job-polling/G-24, defence-in-depth auth):** the active path of reading is the public job-polling; the callback is not active; internal statuses are mapped to public ones; `X-Tenant-Id`↔token check, idempotency-replay → the same jobId without a repeated internal call of the EXE; EXE down → `JobStatusStore=failed` with a safe reason (source of `503`, the internal cause does not leak).
- **2-G5 (docs-sync, G-20):** `docs/ARCHITECTURE.md` reflects the node "public xiigen-platform → internal FLOW-47 → core"; cross-repo docs are in the slice of the repo of FLOW-47/the platform (ST-1 is without a trigger of llm_mvp_core docs).

---

## Phase 3: EXE core + units

> **Phase 3** builds the core of the domain in `llm_mvp_core` (sub-Phase 3.1, ST-3): the out-of-process `DesignConversionEXE` (ASP.NET Minimal API) around 25.ModelServer and 15.OrchestratorModel with the internal seam `POST /internal/design-conversion/evaluate` behind the public boundary §1.1. This is the first trainable ST (double gate `PASS_AS_HONEST_UNTRAINED_SCAFFOLD` + `PASS_AS_TRAINED_FEATURE`): without weights honestly `not_ready`, with weights a semantic `ConversionResponse`. It rests on Phase 1 (contracts/type barriers) and Phase 2 (internal intake FLOW-47). The anchor `ST-3` is kept as a stable name of the sub-Phase.

### Phase 3 · sub-Phase 3.1 · ST-3: EXE + API of the domain (R-02, R-16; layer: the core llm_mvp_core)

> The sub-steps of this sub-Phase are numbered 3.1.K. The anchor `ST-3` is kept. Phase 3 is the first trainable ST (double gate `PASS_AS_HONEST_UNTRAINED_SCAFFOLD` + `PASS_AS_TRAINED_FEATURE`).

- **What we do.** We create DesignConversionEXE: an out-of-process **ASP.NET Minimal API service** (HTTP) around 25.ModelServer and 15.OrchestratorModel. The EXE accepts the conversion task through the internal HTTP route `POST /internal/design-conversion/evaluate` (behind the public boundary §1.1; called only from FLOW-47), runs it through Orchestrator → Flow → Trainable Units, returns the EXE response `ConversionResponse` as an HTTP response (JSON). At the start, while there are no trained weights, it honestly returns not_ready. The transport host→core is HTTP (a single seam, see the block "Transport host→core"); stdin/stdout/named-pipe are not used.

- **What happens.** The EXE accepts an HTTP POST with the JSON `ConversionRequest{tenantId, sourcePlatform, html, css, tree, imageBytes, expectedDesignExports?, viewportMetadata?, loopBudget}` → deserializes it into DesignConversionInput (including `sourcePlatform` (lineage, forwarded without a change) and `loopBudget`, forwarded without a change; `expectedDesignExports?`/`viewportMetadata?` optional) → DesignConversionOrchestrator.RunAsync(request) → ILogicalFlow<DesignConversionInput> → a sequence of ILogicalUnit → the EXE response `ConversionResponse { improvedHtml, improvedCss, accuracy, defects, status }` in the body of the HTTP response. (The type `ConversionResponse` is the wide EXE response; it is NOT equal to the unit verdict `QualityVerdict{accuracy,defects[]}` from §1/§5: CriticUnit gives the narrow `QualityVerdict`, and the EXE packs the final HTML+CSS+status into `ConversionResponse`.) If ModelServer says weights_missing → the status not_ready, no deterministic answer.

- **Files (create / change):**
  - 00.Core/DesignConversionContracts.cs: DesignConversionInput (carries `sourcePlatform: string` (`figma|canva` is the lineage discriminator, forwarded without processing, NOT a feature of the model), `loopBudget: LoopBudget`, optionally `expectedDesignExports: byte[][]?` (the reference of the visual diff, client-provided; null → the Teacher reconstructs it server-side), optionally `viewportMetadata: ViewportMetadata[]?` (caller-driven render-viewports; null → default profile; ceiling `DesignTierPolicy.maxRenderViewports`)), `record LoopBudget { int remainingCycles; int maxVisualLoops; decimal costBudget; bool allowExternalVisualAi; int maxCandidates; int maxRenderViewports }` (the per-request budget of the cycle from the tariff; see §2 Block 1 `DesignTierPolicy`/`DesignTierPolicyResolver`), `record ViewportMetadata { string label; int width; int height; double deviceScaleFactor; string orientation }`, QualityVerdict (unit verdict {accuracy,defects[]}), ConversionResponse (EXE response {improvedHtml,improvedCss,accuracy,defects,status}), DesignConversionStatus. `ConversionRequest` (HTTP body of the internal seam) carries the same `sourcePlatform`/`expectedDesignExports?`/`viewportMetadata?` (forwarded by FLOW-47 without processing)
  - 15.OrchestratorModel/Logical/DesignConversionOrchestratorFlow.cs: registration of design-conversion-flow
  - DesignConversionEXE/Program.cs: ASP.NET Minimal API (internal HTTP route `POST /internal/design-conversion/evaluate`), DI, start (listens on HTTP, not stdin/stdout)
  - DesignConversionEXE/DesignConversionEXE.csproj

- **Documentation (the same slice: documentation-follows-code; skill `documentation-sync-SKILL` File→Canonical Docs Maintenance Map):** this ST adds public contracts, a new flow adapter and a new subproject, therefore these are updated in the same slice:
  - `docs/COMPONENT-INTERFACES.md`: the blocks of the contracts `00.Core/DesignConversionContracts.cs` (`DesignConversionInput`, `QualityVerdict`, `ConversionResponse`, `DesignConversionStatus`) and the record that `TrainBatchAsync` stays only on `ILearningMachine` (`00.Core/LearningMachineContracts.cs`, A-LM-02);
  - `docs/SUBPROJECT-MAP.md`: new rows of the subprojects `NN.DesignConversionDomain`, `NN.DesignConversionDomain.Host` (Host/EXE) with the status;
  - `docs/ARCHITECTURE.md`: the new node `DesignConversionDomain` + its position in the §hierarchy (cf. ARCHITECTURE.md §9) and the edge of registering the flow adapter in `15.OrchestratorModel/Logical/`;
  - `CLAUDE.md` Quick Reference: a reference to the new domain/subproject if it becomes a canonical node.
  Gate (see G-20): when the contracts/registry/subproject change, the listed docs are updated in the same slice; otherwise the phase is not done (CLAUDE.md "Do not claim done while known documentation drift remains"). The work order of the executor of ST-3 must carry the loaded skill `documentation-sync-SKILL`.

- **UML/diagram (Check 18):** `DCM-UML-00` (§0 classes: `DesignConversionEXE`/`DesignConversionOrchestrator`/`DesignConversionFlow`/`CriticUnit`/`ImproverUnit` and their levels of the hierarchy) + `DCM-MMD-01` (the EXE as the addressee of the internal seam `/internal/design-conversion/evaluate`). See §0.1 Diagram Index; the governing rule is the centralized Check 18.
- **Code refs / discovery gate (Check 18):** known `file:line` (from §3 Block A, contracts of the levels, the reference in the repo): `00.Core/LogicalContracts.cs:97` (`ILogicalUnit<TInput,TOutput>`: Critic/Improver), `:166` (`ILogicalFlow<TInput>`: DesignConversionFlow), `:202` (`ILogicalOrchestrator`: DesignConversionOrchestrator); `00.Core/LearningMachineContracts.cs:208` (`ILearningMachine<TDomain>`: `GetOrchestratorAsync`); §3 Block C `25.ModelServer/Contracts/IModelRepository.cs:8` (`LoadWeightsAsync`: loading of the weights Critic/Improver), `:14` (`UploadAsync`). `DesignConversionEXE/Program.cs` itself (ASP.NET Minimal API) is `[NEW CODE, there is no sample in the repo]`, the out-of-process reference: `27.TranslationDomain`, the reference of the flow registration: `42.ProjectWikiDomain/ProjectWikiOrchestrationFlow.cs`. This ST does not touch platform paths (the core llm_mvp_core).

- **Algorithm (→ §1, steps):**
  1. Program.cs (Minimal API) accepts an HTTP POST with the JSON `ConversionRequest` → deserializes it into DesignConversionInput (including `tree`).
  2. DI: IModelRepository (25.ModelServer), IRemoteUnitLocator, DesignConversionOrchestratorFlow.
  3. DesignConversionOrchestratorFlow.RunAsync(input):
     a. Load the weights of CriticUnit and ImproverUnit through IModelRepository.
     b. If weights_missing → return ConversionResponse { status = not_ready }, stop.
     c. CriticUnit.ExecuteAsync(input) → QualityVerdict { accuracy, defects } (unit verdict of §1/§5).
     d. If accuracy >= the threshold → pack the current HTML+CSS into ConversionResponse and return it.
     e. ImproverUnit.ExecuteAsync(input + verdict.defects) → typed proposal `ImproverOutput`; the deterministic `ImproverProposalValidator`+`DeterministicBestCandidateSelector` (ST-6, K3/K4) accept/roll back and give the final improvedHtml/improvedCss.
     f. Return ConversionResponse { improvedHtml, improvedCss, accuracy, defects, status = completed }.
  4. Serialize ConversionResponse → body of the HTTP response (JSON).

- **Sample code (→ §3):** Sample of the EXE → 27.TranslationDomain (an analogous out-of-process pattern); sample of the Flow → 42.ProjectWikiDomain/ProjectWikiOrchestrationFlow.cs.

- **Gate B (two passes: Rule 1; ST-3 is a trainable ST from {3,6,8,10,11}):**
  - `PASS_AS_HONEST_UNTRAINED_SCAFFOLD`: the EXE accepts an HTTP POST with DesignConversionInput → returns the ConversionResponse contract (the JSON is valid by the schema) in the HTTP response; ablation: without weights → status = not_ready (not a deterministic answer with a fictitious HTML, not a mock score of the kind "accuracy=0.5").
  - `PASS_AS_TRAINED_FEATURE`: with the loaded checkpoint Critic/Improver through the EXE path → a semantic ConversionResponse with numeric accuracy from the trained weights+KNN; ablation inside ST-3: the same inputs WITH weights → a semantic answer (accuracy from the weights), WITHOUT weights → not_ready. The full trained-lifecycle (held-out numeric + fresh-load probe + continue-training probe) is proven in ST-10/ST-11 for the same trained Critic/Improver (see the cross-reference in the block "Tests"); ST-3 closes its share of trained-acceptance by its own ablation "with weights a semantic answer vs without weights not_ready" + e2e through the real EXE.

- **Tests:**
  - Unit: DesignConversionOrchestratorFlow with a mock repository without weights → not_ready.
  - Integration: EXE HTTP endpoint (POST→JSON response) with real DI dependencies (mock units) → a valid JSON.
  - Honest-untrained (`PASS_AS_HONEST_UNTRAINED_SCAFFOLD`): without a checkpoint → the status not_ready, the field improvedHtml is empty; no regex/BM25/deterministic HTML and not a deterministic mock score of the kind "accuracy=0.5".
  - Trained-acceptance, ablation of ST-3 (`PASS_AS_TRAINED_FEATURE`): with the loaded checkpoint Critic/Improver through the EXE path (`LoadWeightsAsync` → real weights, not a mock) → one and the same DesignConversionInput WITH weights gives a semantic ConversionResponse with numeric accuracy that comes from the trained weights+KNN (not a mock, not "accuracy=0.5"); the same inputs WITHOUT weights → not_ready. The test proves that the accuracy comes from the trained weights and not from a deterministic mock score.
  - Trained-acceptance, e2e through the real EXE (`PASS_AS_TRAINED_FEATURE`): the real DesignConversionEXE (`Program.cs`, HTTP Minimal API) with the trained weights Critic/Improver: a real HTTP POST with a test HTML with explicit defects → ConversionResponse `status=completed` with a non-empty improvedHtml/improvedCss and numeric accuracy (not not_ready, not an empty HTML).
  - **Cross-reference (the full trained-lifecycle of the same Critic/Improver):** the held-out numeric metrics (accuracy_delta/exact_percent, not UNKNOWN), the fresh-load probe (a new instance through `LoadWeightsAsync`) and the continue-training probe are proven in ST-10 (training) and ST-11 (continued training) for the same trained Critic/Improver: ST-3 does not duplicate them but refers to them; the own trained pass of ST-3 = ablation (with weights a semantic answer vs without weights not_ready) + e2e through the real EXE with trained weights.
  - Negative: an invalid JSON in the body of the HTTP request → HTTP 400 with { status: error, message }.

---

### Completion Gate of Phase 3 (EXE core + units)

> Exit conditions of Phase 3 (sub-Phase 3.1 ST-3). All rows green → `phases_done += 1`, `done_phases += [Phase 3]`, transition to Phase 4.

- **3-G1 (`PASS_AS_HONEST_UNTRAINED_SCAFFOLD`):** the EXE accepts an HTTP POST with `DesignConversionInput` → a valid `ConversionResponse` contract; ablation without weights → `status = not_ready` (not a deterministic fictitious HTML, not a mock score "accuracy=0.5").
- **3-G2 (`PASS_AS_TRAINED_FEATURE`, the share of ST-3):** with the loaded checkpoint Critic/Improver through the EXE path (`LoadWeightsAsync` → real weights) → a semantic `ConversionResponse` with numeric accuracy from the trained weights+KNN; the same inputs without weights → `not_ready` (ablation "with weights semantic vs without weights not_ready").
- **3-G3 (e2e through the real EXE):** the real `DesignConversionEXE` (`Program.cs`, HTTP Minimal API) with trained weights → a real HTTP POST with a defective HTML → `status=completed`, a non-empty improvedHtml/improvedCss, numeric accuracy.
- **3-G4 (type barrier):** the EXE gives `ConversionResponse` (≠ the unit verdict `QualityVerdict`); an invalid JSON → HTTP 400 `{status:error,message}`.
- **3-G5 (cross-reference lifecycle):** the full trained-lifecycle of the same Critic/Improver (held-out numeric + fresh-load + continue-training) is closed in Phases 10/11: ST-3 does not duplicate it but refers to it; the own share of ST-3 = ablation + e2e (3-G2/3-G3).
- **3-G6 (docs-sync, G-20):** `docs/COMPONENT-INTERFACES.md` (contracts `DesignConversionInput`/`QualityVerdict`/`ConversionResponse`/`DesignConversionStatus` + A-LM-02), `docs/SUBPROJECT-MAP.md` (domain+Host), `docs/ARCHITECTURE.md` (node+flow adapter), `CLAUDE.md` QuickRef are updated in the slice.

---

## Phase 4: Teacher render-QA

> **Phase 4** adds the eval instrument `TeacherRenderService` (sub-Phase 4.1, ST-4): Playwright .NET renders the HTML result through the safe assembly of the document (`SafeRenderDocumentBuilder`) under a sandbox policy (`RenderSandboxPolicy`) in a configurable viewport matrix (`ViewportMatrixResolver`), writes five stable artifacts per viewport (screenshot/dom/layout-bounds/computed-styles/asset-report) with SHA-256, failure outcomes go to quarantine. The Teacher stays **eval-only** (NOT runtime-authority): the double trained/untrained gate does not apply to it. It rests on Phase 3 (core/contracts). The anchor `ST-4` is kept as a stable name of the sub-Phase.

### Phase 4 · sub-Phase 4.1 · ST-4: Teacher: render-QA (R-03; layer: eval)

> The sub-steps of this sub-Phase are numbered 4.1.K. The anchor `ST-4` is kept. The Teacher is a deterministic eval instrument (NOT runtime-authority, the double trained/untrained gate does not apply).

- **What we do.** We create TeacherRenderService: a Playwright .NET component that takes the HTML result of the conversion and renders it. Strengthened (improvement from codex): the rendering goes not from a raw concatenation of html but through **the safe assembly of the document** (`SafeRenderDocumentBuilder`) under **a sandbox policy** (`RenderSandboxPolicy`) in **a configurable viewport matrix** (`ViewportMatrixResolver`; 360/768/1280/1920 is only the default fallback profile). The artifacts are stable (screenshot/dom/layout-bounds/computed-style/asset-report: five artifacts per viewport), failure outcomes go to quarantine with diagnostics. The Teacher stays **eval-only** (not runtime-authority).
  - **layout-bounds.json (improvement from codex, round 9, [MEDIUM]).** For every viewport, next to screenshot/dom/computed-styles/asset-report, a fifth stable artifact `layout-bounds.json` is written (bounding-boxes of the key nodes: x/y/width/height per node) on the same fixed path and with the same SHA-256. This closes an internal inconsistency of my plan: the contract `ComparisonEvidence`/`ImproverInput` (lines ~1456, ~1475) already REFERS to `layoutBounds`, but earlier this field was not produced by anything and was not persisted with a hash. Now the downstream `ComparisonEvidence` consumes the really written layout-bounds, and `ArtifactRef.kind` (ST-7) knows `layout_bounds`. Additively: the core (no-passthrough, tenant-RLS, ArtifactRef lifecycle, CSS-in-controlled-`<style>`) does not change.

- **What happens.** TeacherRenderService.RenderAsync(html, renderConfig?) →
  1. `SafeRenderDocumentBuilder.Build(html, css)` escapes/removes `<script>`/`<iframe>`/inline handlers (`onclick` etc.), applies CSP/base URL, puts the styles into the controlled block `<style data-dcm-render-css>` (not raw concat).
  2. `RenderSandboxPolicy`: the network and the file system are blocked by default, JS is switched off, deterministic locale/timezone.
  3. `ViewportMatrixResolver.Resolve(renderConfig)` → the array `viewportMetadata[]` from caller/job-config (= the optional `viewportMetadata[]` that the client sent in the public submit DTO §1.1 and that travelled into `DesignConversionInput`); the server ceiling is `DesignTierPolicy.maxRenderViewports` (the effective set = the intersection of the caller-sent ones with the limit of the tariff); if the client sent nothing, the hardcoded profile `[360, 768, 1280, 1920]` as the default fallback (R-03).
  4. `AssetResolver` (allowlist) resolves the assets, writes `asset-report.json`; `ExpectedDesignExportResolver` matches with the reference: if the client sent `expectedDesignExports[]` (public submit DTO §1.1 → `DesignConversionInput`), precisely the client-sent exports serve as the reference; if the field is empty, the reference is reconstructed server-side from `designScreenshots`/PNG (a recorded fallback, see §0 "Decisions on the client payload").
  5. Playwright Chromium headless renders the safe document for every viewport → stable artifacts (screenshot.png + dom.json + layout-bounds.json + computed-styles.json + asset-report.json on fixed paths + SHA-256).
  6. **CSS-effect sentinel check (improvement from codex, round 9, [MEDIUM]).** In the diagnostics, besides blank/timeout, it is checked that **the controlled CSS is really applied to the rendering**: `SafeRenderDocumentBuilder` adds a test CSS marker to the assembled document (sentinel: for example, a known selector → a known computed-style), and after the rendering TeacherRenderService makes sure that this sentinel gave the expected computed-style. If the sentinel was NOT applied (the sanitizer dropped all CSS) → diagnostic `css_not_applied` (not a silent regression). This is important precisely because my CSS goes through `SafeRenderDocumentBuilder`: without the sentinel the regression "the sanitizer killed legitimate CSS" would pass unnoticed (the security test of line ~1374 proves that the CSS lies in the controlled `<style data-dcm-render-css>` but NOT that it influences the pixels).
  → returns `RenderResult`/`RenderQaReport` with the status `succeeded | render_timeout | blank_render | asset_resolution_failed | render_failed`; at non-`succeeded` the diagnostics are saved in quarantine.

- **Files (create / change):** *(the paths are aligned with §2, block 1, the source of truth; the Teacher lives in the core `NN.DesignConversionDomain/`, not in LocalTrainingProject)*
  - NN.DesignConversionDomain/Teacher/TeacherRenderService.cs: Playwright .NET, configurable viewport matrix
  - NN.DesignConversionDomain/Teacher/SafeRenderDocumentBuilder.cs: safe assembly of the document (escaping of script/iframe/inline handlers, CSP/base URL, controlled `<style data-dcm-render-css>`); adds the CSS-effect sentinel marker for the diagnostics check "the controlled CSS is really applied" (round 9)
  - NN.DesignConversionDomain/Teacher/RenderSandboxPolicy.cs — sandbox (network/file blocked, JS off, deterministic locale/timezone)
  - NN.DesignConversionDomain/Teacher/ViewportMatrixResolver.cs: `Resolve(renderConfig) → viewportMetadata[]` (caller-driven `viewportMetadata[]` from `DesignConversionInput`/§1.1; ceiling `DesignTierPolicy.maxRenderViewports`; default profile 360/768/1280/1920 as the fallback when the caller field is absent)
  - NN.DesignConversionDomain/Teacher/AssetResolver.cs: allowlist resolver of assets + `asset-report.json`
  - NN.DesignConversionDomain/Teacher/ExpectedDesignExportResolver.cs: resolver of the reference of the visual diff: client-sent `expectedDesignExports[]` (from `DesignConversionInput`/§1.1) if they were sent; otherwise a server-side reconstruction from `designScreenshots`/PNG (a recorded fallback)
  - NN.DesignConversionDomain/Teacher/RenderResult.cs: contract of the result + `RenderQaReport` (statuses + fixed paths + SHA-256); `RenderViewportResult` carries `layoutBoundsJson` (the fifth stable artifact layout-bounds.json per viewport, round 9) next to screenshot/dom/computed-styles/asset-report
  - NN.DesignConversionDomain/NN.DesignConversionDomain.csproj: the dependency Microsoft.Playwright
  - Reference to §2: "Block 1: the core DesignConversionDomain" (the Teacher is a row of the table of §2).

- **Documentation (the same slice: documentation-follows-code; skill `documentation-sync-SKILL`):** this ST adds the new Teacher classes (`TeacherRenderService`, `SafeRenderDocumentBuilder`, `RenderSandboxPolicy`, `ViewportMatrixResolver`, `AssetResolver`, `RenderResult`/`RenderQaReport`) and a new NuGet-dependent `.csproj`, therefore these are updated in the same slice:
  - `docs/SUBPROJECT-MAP.md`: the status column of `NN.DesignConversionDomain` (Teacher/render-QA are added: safe-document/sandbox/configurable-viewports/asset-allowlist; five stable artifacts per viewport, including layout-bounds.json + CSS-effect sentinel diagnostic, round 9; the dependency Microsoft.Playwright);
  - `docs/ARCHITECTURE.md`: the node of the Teacher as an eval instrument (not runtime-authority) if it is reflected in the diagram/§hierarchy.
  Gate (see G-20): addition of classes/of a new `.csproj` → the docs (SUBPROJECT-MAP status) are updated in the same slice. The work order of the executor of ST-4 must carry the loaded skill `documentation-sync-SKILL`.

- **UML/diagram (Check 18):** `DCM-UML-00` (§0 classes: `TeacherRenderService`/`SafeRenderDocumentBuilder`/`RenderSandboxPolicy`/`ViewportMatrixResolver`/`RenderQaReport` as eval nodes, not runtime-authority) + `DCM-MMD-03` (render/judge loop: the Teacher renders the variant before the evaluation by the Critic). See §0.1 Diagram Index; the governing rule is the centralized Check 18.
- **Code refs / discovery gate (Check 18):** `[NEW CODE, there is no sample in the repo]` (checked: the package `Microsoft.Playwright` is not connected in any `.csproj` of llm_mvp_core; the mention of Playwright in `E47ModelHubSearcher.cs:30` is a string of test data, not a use). The target contract is the external specification Playwright .NET (`IPlaywright.Chromium.LaunchAsync` → `IBrowser.NewPageAsync` → `IPage.SetViewportSizeAsync` → `IPage.SetContentAsync` → `IPage.ScreenshotAsync`) and not a quote of existing code. This ST does not touch platform/flows paths: there are no `UNKNOWN_UNTIL_DISCOVERY` dependencies (core/eval).

- **Algorithm (→ §1, steps):**
  1. TeacherRenderService.RenderAsync(string html, RenderConfig? renderConfig):
  2. `safeDoc = SafeRenderDocumentBuilder.Build(html, css)`: escape/remove script/iframe/inline-handlers, CSP/base URL, controlled `<style data-dcm-render-css>` (NOT raw concat).
  3. `viewports = ViewportMatrixResolver.Resolve(renderConfig)` from caller/job-config (= the client-sent `viewportMetadata[]`, §1.1 public submit DTO → `DesignConversionInput`), limited by the ceiling of the tariff `DesignTierPolicy.maxRenderViewports`; if the client did not send it, the default profile `[360, 768, 1280, 1920]`.
  4. using var playwright = await Playwright.CreateAsync(); browser = Chromium.LaunchAsync(Headless) under `RenderSandboxPolicy` (network/file blocked, JS off, deterministic locale/timezone).
  5. For every `vp` from `viewports`:
     a. var page = await browser.NewPageAsync() (sandbox-context).
     b. await page.SetViewportSizeAsync(vp.width, vp.height).
     c. `AssetResolver` (allowlist) resolves the assets → `asset-report.json`; an unavailable asset outside the allowlist → `asset_resolution_failed`.
     d. await page.SetContentAsync(safeDoc) (safeDoc already contains the CSS-effect sentinel marker from `SafeRenderDocumentBuilder`).
     e. var png = await page.ScreenshotAsync(FullPage); collect dom.json + layout-bounds.json (bounding-boxes of the key nodes) + computed-styles.json; an empty rendering → `blank_render`; timeout → `render_timeout`.
     e2. **CSS-effect sentinel check (round 9):** read the computed-style of the sentinel node; if it did NOT match the expected one (the controlled CSS was not applied, the sanitizer dropped the CSS) → diagnostic `css_not_applied` in `RenderQaReport`.
     f. Write the stable artifacts on the fixed path `artifacts/design-conversion/{requestId}/render/{candidateId}/{viewport}/` (+ SHA-256) into `RenderQaReport`: `screenshot.png`, `dom.json`, `layout-bounds.json`, `computed-styles.json`, `asset-report.json` (five artifacts per viewport).
  6. If all viewports are ok → status `succeeded`; otherwise a status (`render_timeout`/`blank_render`/`asset_resolution_failed`/`render_failed`) + diagnostics in quarantine.
  7. Return RenderResult/RenderQaReport.

- **Sample code (→ §3):** **[NEW CODE, there is no sample in the repo.]** Checked: the package `Microsoft.Playwright` is not connected in any .csproj of llm_mvp_core, there is no Playwright rendering in the code (the mention of Playwright in `E47ModelHubSearcher.cs:30` is a string of a search query in test data, not a use). External specification Playwright .NET: `IPlaywright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions { Headless = true })` → `IBrowser.NewPageAsync()` → `IPage.SetViewportSizeAsync(width, height)` → `IPage.SetContentAsync(html)` → `IPage.ScreenshotAsync(new PageScreenshotOptions { FullPage = true })`. These signatures are the target contract of the new code.

- **Gate B:** TeacherRenderService.RenderAsync(sampleHtml) → for each of the 4 viewports `RenderQaReport` is filled (see the strengthening ST-4/ST-5, line ~1428): on the fixed path `artifacts/design-conversion/{requestId}/render/{candidateId}/{viewport}/` there are created `screenshot.png` (size > 0, not null), `dom.json`, `layout-bounds.json` (round 9), `computed-styles.json`, `asset-report.json`: all 5 files exist and are valid by the schema (path/hash/viewport for each). The check goes by `RenderQaReport` and not only by `RenderResult.Screenshots.Count == 4`. Additionally (round 9): the sentinel diagnostic confirms that the controlled CSS was applied (there is no `css_not_applied` on a valid CSS).

- **Tests:**
  - Unit: mock Playwright (through the IPage abstraction) → RenderResult.Screenshots.Count == 4.
  - Integration: real Chromium headless + a simple HTML → 4 real PNG.
  - QA-automation (RenderQaReport artifact contract): after RenderAsync for each of the 4 viewports [360, 768, 1280, 1920] check on the fixed path `artifacts/design-conversion/{requestId}/render/{candidateId}/{viewport}/` that there are created `screenshot.png` (size > 0), `dom.json`, `layout-bounds.json` (round 9), `computed-styles.json`, `asset-report.json`; for every artifact path/hash/viewport are checked; every JSON parses and is valid by the schema `RenderQaReport` (the structure of paths `requestId/render/candidateId/viewport` is observed, not one artifact is absent; in particular `layout-bounds.json` is present with path/hash/viewport: it closes the field `layoutBounds` consumed by `ComparisonEvidence`/`ImproverInput` in lines ~1456/~1475). This check closes the render-QA artifact branch of the strengthening (line ~1428), which otherwise does not have a single checking test.
  - QA-automation (CSS verification, round 9, [MEDIUM]): the same HTML + two different CSS variants → the rendering gives **a different** `computed-styles.json` AND **a different** SHA-256 of `screenshot.png`. It proves that the CSS after `SafeRenderDocumentBuilder`/sanitizer/controlled `<style data-dcm-render-css>` really influences the rendering (and is not silently dropped). It complements the security test (line ~1374), which proves only the isolation of the CSS in the controlled block but NOT its influence on the pixels. The regression "the sanitizer killed all CSS" falls here (an equal computed-style/hash with a different CSS = fail), plus the sentinel diagnostic `css_not_applied` is not set on a valid CSS.
  - Negative: an incorrect HTML (empty string) → RenderResult with an error (Warnings non-empty), not a crash; `RenderQaReport` is not created or marks the viewport as failed (not a silently empty artifact).
  - Security (`SafeRenderDocumentBuilder`): input html with `<script>`/`<iframe>`/`onclick` → in the assembled document these nodes are escaped/removed; JS is not executed (the rendering does not run the script); the styles are only in the controlled `<style data-dcm-render-css>`.
  - Sandbox (`RenderSandboxPolicy`): an attempt of a network/file request from the content is blocked by default; the rendering is deterministic (fixed locale/timezone).
  - Viewport matrix (`ViewportMatrixResolver`): the client-sent `viewportMetadata[]` (through `DesignConversionInput`) → the rendering by it, but no more than `DesignTierPolicy.maxRenderViewports` (the ceiling of the tariff); without the caller field → default profile `[360,768,1280,1920]`.
  - Expected-export baseline (`ExpectedDesignExportResolver`): with the client-sent `expectedDesignExports[]` the diff is matched precisely with them; with an empty field the reference is reconstructed server-side from `designScreenshots`/PNG (the fallback is not silent, it is marked in the report): this operationalizes the decision of §0 "client-provided vs server-side".
  - Asset allowlist (`AssetResolver`): an asset outside the allowlist → `asset-report.json` marks it as denied; status `asset_resolution_failed` at a mandatory unavailable asset.
  - Failure statuses → quarantine: imitate timeout/blank/asset-fail → status `render_timeout`/`blank_render`/`asset_resolution_failed`; the diagnostics are saved in quarantine (not a silently empty artifact).
  - Performance: rendering of 4 viewports (default profile) in no more than 30 sec.
  - Honest-untrained: not applicable (ST-4 is a deterministic Playwright rendering, an eval instrument, not a trainable unit).

---

### Completion Gate of Phase 4 (Teacher render-QA)

> Exit conditions of Phase 4 (sub-Phase 4.1 ST-4). All rows green → `phases_done += 1`, `done_phases += [Phase 4]`, transition to Phase 5.

- **4-G1 (artifact contract RenderQaReport):** `TeacherRenderService.RenderAsync` for every viewport fills `RenderQaReport`; on the fixed path `artifacts/design-conversion/{requestId}/render/{candidateId}/{viewport}/` 5 artifacts are created: `screenshot.png` (>0), `dom.json`, `layout-bounds.json`, `computed-styles.json`, `asset-report.json`, all valid by the schema (path/hash/viewport).
- **4-G2 (the CSS really influences):** the same HTML + 2 different CSS → a different `computed-styles.json` AND a different SHA-256 `screenshot.png`; the sentinel diagnostic `css_not_applied` is not set on a valid CSS (the controlled CSS was applied).
- **4-G3 (security/sandbox):** `SafeRenderDocumentBuilder` escapes/removes `<script>`/`<iframe>`/inline-handlers, the CSS is in the controlled `<style data-dcm-render-css>`; `RenderSandboxPolicy` blocks the network/files, JS off, deterministic locale/timezone.
- **4-G4 (viewport matrix + reference):** `ViewportMatrixResolver` renders by the client-sent `viewportMetadata[]` with the ceiling `DesignTierPolicy.maxRenderViewports`; without the caller field → default `[360,768,1280,1920]`; `ExpectedDesignExportResolver`: the client-sent reference if it was sent, otherwise a server-side reconstruction (a recorded fallback).
- **4-G5 (failure→quarantine):** timeout/blank/asset-fail → status `render_timeout`/`blank_render`/`asset_resolution_failed` + diagnostics in quarantine (not a silently empty artifact); the Teacher stays eval-only.
- **4-G6 (docs-sync, G-20):** `docs/SUBPROJECT-MAP.md` (Teacher/Playwright .csproj) + `docs/ARCHITECTURE.md` (Teacher eval-only) are updated in the slice.

---

## Phase 5: Teacher comparison + AI judge

> **Phase 5** adds `TeacherComparisonService` (sub-Phase 5.1, ST-5): it compares the screenshots of the result with the reference ones (first pixel-diff, in a complex case the external AI judge through the provider abstraction `IVisualAiJudgeProvider`/`VisualAiJudgeProviderRegistry` with a fallback order and the normalized `JudgeResponse`). The keys of the providers go through `ITenantKeyProvider` (the key of the tenant at runtime, the master key in training), NOT a single key from `appsettings.json`. This is eval-only labelling (LocalTeacher/QA path); runtime `externalAiCalls = 0`. It rests on Phase 4 (render artifacts/reference). The anchor `ST-5` is kept as a stable name of the sub-Phase.

### Phase 5 · sub-Phase 5.1 · ST-5: Teacher: comparison + AI judge (R-04, R-18; layer: eval)

> The sub-steps of this sub-Phase are numbered 5.1.K. The anchor `ST-5` is kept. The Teacher comparison/judge is eval-only labelling; runtime `externalAiCalls=0`.

- **What we do.** We create TeacherComparisonService: it compares the screenshots of the conversion result with the reference screenshots. First pixel-diff for a quick evaluation; if it is a complex case (accuracy < the confidence threshold), we call the external AI judge. The external AI is called **through the provider abstraction** (improvement from codex): `IVisualAiJudgeProvider` + `VisualAiJudgeProviderRegistry` with the fallback order Claude→OpenAI→Gemini→available, bounded backoff at a rate-limit, and handling of malformed-output (the answer of the provider does not parse → quarantine/diagnostic, the whole pipeline does not crash). All providers give **the normalized `JudgeResponse`**. The call of the external AI is made only if the budget allows it; at budget = 0 → only pixel-diff. **The keys of the providers are resolved through `ITenantKeyProvider` (§1 algorithm 8, my contract) and are NOT taken as a single key from `appsettings.json`:** at runtime, the key of the tenant by `X-Tenant-Id`; in the training path (judge-in-training), the master-tenant key. Selection/fallback/cost/stop-reason records `PolicyTraceWriter`. All this is the path LocalTeacher/QA; runtime `externalAiCalls = 0`.

- **What happens.** ComparisonService.CompareAsync(RenderResult actual, RenderResult reference):
  1. Pixel-diff for each of the 4 viewports → rawAccuracy.
  2. If rawAccuracy < confidenceThreshold AND budget > 0 → call of ExternalAIJudge.EvaluateAsync(actual, reference) → { rawAccuracy, defects, labels }.
  3. Otherwise → the result only by pixel-diff.
  4. Return `TeacherLabelVerdict` (also `ComparisonResult`) { rawAccuracy, defects, labels, judgeUsed }: this is a labeling-only type for writing the DPO labels into SQL, it is NOT equal to the runtime type `QualityVerdict` and is NOT part of DesignConversionFlow/Orchestrator/EXE-runtime.

- **Files (create / change):** *(the paths are aligned with §2, block 1, the source of truth; the Teacher/comparison lives in the core `NN.DesignConversionDomain/`)*
  - NN.DesignConversionDomain/Teacher/TeacherComparisonService.cs
  - NN.DesignConversionDomain/Teacher/IVisualAiJudgeProvider.cs: contract of the provider of the AI judge: **two methods**: `EstimateCostAsync(...) → CostEstimate` (a preliminary estimate of the cost of the call BEFORE the call itself, the source of `estimatedCost` for pre-call overrun-denial, improvement from codex) **and** `EvaluateAsync(...) → JudgeResponse` (the call itself; `actualCost` is taken from `JudgeResponse.costTrace` post-call)
  - NN.DesignConversionDomain/Teacher/CostEstimate.cs: normalized record `{ estimatedCost, currency, providerName, providerModel, estimateBasis (`token` | `image` | `flat`), estimatedAt }`, the result of `EstimateCostAsync`; it is written into the field `estimatedCost` of the ledger `CostBudgetLedger` (§Production controls, line 2019) for pre-call overrun-denial
  - NN.DesignConversionDomain/Teacher/VisualAiJudgeProviderRegistry.cs: `SelectProvider`/fallback (Claude→OpenAI→Gemini→available), bounded backoff at a rate-limit, malformed-output → quarantine/diagnostic
  - NN.DesignConversionDomain/Teacher/Providers/{ClaudeVisualAiJudgeProvider,OpenAiVisualAiJudgeProvider,GeminiVisualAiJudgeProvider}.cs: implementations of `IVisualAiJudgeProvider` (HTTP, the key **through `ITenantKeyProvider`**, Fabric First Rule 2, NOT from appsettings)
  - NN.DesignConversionDomain/Teacher/ExternalAIJudgeClient.cs: the common HTTP transport used by the providers (`HttpClient` retry/timeout; the key is passed by the provider from `ITenantKeyProvider`, NOT from appsettings): this is a transport detail under `IVisualAiJudgeProvider` and not a separate judge
  - NN.DesignConversionDomain/Teacher/JudgeResponse.cs: **normalized** record `{ sourcePlatform (figma|canva: lineage from the input, not a signal of quality), score, accuracy, defects:[{message, severity, viewport, sourcePlatform, evidenceRefs}], confidence, label, rawProviderResponseRef, providerMetadata, costTrace }` (per-defect `sourcePlatform` keeps the source up to the SQL row `conversion_results.source_platform` for per-platform DPO bucketing)
  - NN.DesignConversionDomain/Teacher/TeacherLabelVerdict.cs (also ComparisonResult: a labeling-only record { rawAccuracy, defects, labels, judgeUsed }; lives in the Teacher namespace, the runtime assembly does NOT refer to it)
  - NN.DesignConversionDomain/Privacy/ITenantKeyProvider.cs: contract (§2 Block 1): `ResolveExternalAiKey(tenantId)` / `ResolveMasterTrainingKey()`
  - NN.DesignConversionDomain/Privacy/TenantSecretResolver.cs: the implementation of `ITenantKeyProvider` (per-tenant secret + a separate master key; a secret store, NOT appsettings)
  - NN.DesignConversionDomain.Host/appsettings.json: ConfidenceThreshold, ExternalJudgeBudget **(only the budget/threshold; the keys of the external AI are NOT stored here: they are resolved through `ITenantKeyProvider`/`TenantSecretResolver`)**
  - Reference to §2: "Block 1: the core DesignConversionDomain" (Teacher + ITenantKeyProvider/TenantSecretResolver are rows of the table of §2).

- **Documentation (the same slice: documentation-follows-code; skill `documentation-sync-SKILL`):** this ST adds the new Teacher classes (`TeacherComparisonService`, `IVisualAiJudgeProvider` with two methods `EstimateCostAsync`/`EvaluateAsync`+`VisualAiJudgeProviderRegistry`+providers, the normalized `CostEstimate`, `ExternalAIJudgeClient` as a transport, the normalized `JudgeResponse`, the labeling-only type `TeacherLabelVerdict`/`ComparisonResult`), therefore these are updated in the same slice:
  - `docs/SUBPROJECT-MAP.md`: the status column of `NN.DesignConversionDomain` (Teacher comparison + AI judge: provider abstraction/fallback/normalized JudgeResponse are added);
  - `docs/ARCHITECTURE.md`: the record that `TeacherLabelVerdict`/`ComparisonResult` is a labeling-only type, NOT runtime-authority and is not part of `DesignConversionFlow`/`Orchestrator`/`EXE` (if it is reflected in the §hierarchy/diagram).
  Gate (see G-20): addition of classes + an explicit labeling-only type → the docs (SUBPROJECT-MAP status, boundary of the type) are updated in the same slice. The work order of the executor of ST-5 must carry the loaded skill `documentation-sync-SKILL`.

- **UML/diagram (Check 18):** `DCM-UML-00` (§0 classes: `TeacherComparisonService`/`IVisualAiJudgeProvider`/`VisualAiJudgeProviderRegistry`/`TeacherLabelVerdict` as labeling-only nodes outside the runtime assembly) + `DCM-MMD-03` (render/judge loop: the external AI judge is only the LocalTeacher/QA branch, runtime `externalAiCalls=0`). See §0.1 Diagram Index; the governing rule is the centralized Check 18.
- **Code refs / discovery gate (Check 18):** the known `file:line` (from §3 Block "Sample code" of ST-5, the HttpClient pattern in the repo): `35.ExperimentsV2/Infrastructure/NonCodeDatasetLoader.cs:24` (`using var client = new HttpClient();`), `:25` (`client.Timeout = TimeSpan.FromSeconds(60);`), `:26` (`GetStringAsync(...).GetAwaiter().GetResult();`), wrapped into try/catch with `OperationResult<T>`. The external AI call itself (POST with the screenshots + `JsonSerializer.Deserialize<JudgeResponse>`) is `[NEW CODE, there is no sample in the repo]`; the keys of the providers are taken through `ITenantKeyProvider`/`TenantSecretResolver`, NOT from appsettings. This ST does not touch platform/flows paths: there are no `UNKNOWN_UNTIL_DISCOVERY` dependencies.

- **Algorithm (→ §1, steps):**
  1. PixelDiffCalculator.Compare(actualPng, referencePng) → pixelScore (the share of matching pixels).
  2. Average over the 4 viewports → rawAccuracy.
  3. If rawAccuracy >= confidenceThreshold → return TeacherLabelVerdict { rawAccuracy, judgeUsed = false }.
  4. If budget == 0 → return TeacherLabelVerdict { rawAccuracy, judgeUsed = false }.
  4b. If `loopBudget.allowExternalVisualAi == false` (per-tier ban on the external AI from the tariff) → return TeacherLabelVerdict { rawAccuracy, judgeUsed = false } **regardless of the budget**: the judge is not called. This is a per-tier boolean permission of the external AI (the consumer of the field `allowExternalVisualAi`), separate from the numeric budget `budget`/`ExternalJudgeBudget`.
  5. Resolve the key of the external AI: at runtime `key = ITenantKeyProvider.ResolveExternalAiKey(tenantId)` (tenantId from `X-Tenant-Id`); in the training path `key = ITenantKeyProvider.ResolveMasterTrainingKey()`. If the runtime key of the tenant is absent → return `OperationResult.Fail("TENANT_KEY_MISSING")`, do NOT call the AI under a foreign/master key.
  5b. **Pre-call estimate of the cost (improvement from codex: overrun-denial BEFORE the spending, not after).** `provider = VisualAiJudgeProviderRegistry.SelectProvider(...)`; `estimate = provider.EstimateCostAsync(actualScreenshots, referenceScreenshots) → CostEstimate { estimatedCost, ... }`. Write `estimatedCost = estimate.estimatedCost` into `CostBudgetLedger` (field `estimatedCost`, line 2019). If `budgetBefore - estimatedCost < 0` → `decision = deny` (ledger `decision=deny`, `decisionReason="pre-call estimated overrun"`), return TeacherLabelVerdict { rawAccuracy, judgeUsed = false } **WITHOUT calling** `EvaluateAsync` (the external call is not made, `externalAiCalls` does not grow). Only if `budgetBefore - estimatedCost >= 0` → go to step 6. `PolicyTraceWriter` records estimate/decision.
  6. `provider.EvaluateAsync(actualScreenshots, referenceScreenshots, key)` (the same provider from step 5b; fallback Claude→OpenAI→Gemini→available) → the normalized `JudgeResponse { score, accuracy, defects[{message,severity,viewport,evidenceRefs}], confidence, label, rawProviderResponseRef, providerMetadata, costTrace }`. At a rate-limit: bounded backoff and transition to the next provider; at a malformed-output: quarantine/diagnostic (not a crash of the pipeline). `PolicyTraceWriter` records selection/fallback/cost/stop-reason.
  7. Decrease budget -= judgeCost (the actual cost is `actualCost` from `JudgeResponse.costTrace`; it is written into the `actualCost`/`budgetAfter` ledger; `estimatedCost` from step 5b is compared with the fact).
  8. Return TeacherLabelVerdict { rawAccuracy, defects, labels, judgeUsed = true } (the normalized `JudgeResponse` is mapped to the labeling-only `TeacherLabelVerdict`).
  Note on the boundary of types: `TeacherLabelVerdict` (also `ComparisonResult`) is a labeling-only type. The field is called `rawAccuracy` (not `accuracy`) in order to exclude the reuse of the pixel-diff as the runtime `QualityVerdict.accuracy`. This type is written only into the SQL DB (ST-7) and is read by the local training project (ST-8); it is NOT accepted by DesignConversionFlow/Orchestrator/EXE.

- **Sample code (→ §3):** **[Transport: a sample from the repo; the external AI call: NEW CODE.]** Checked: there is no dedicated HTTP client to an external AI in the code (the matches anthropic/openai/gemini are string literals in test files). The sample of the HttpClient pattern in the repo: `35.ExperimentsV2/Infrastructure/NonCodeDatasetLoader.cs:24-26`, with `using var client = new HttpClient();` :24, `client.Timeout = TimeSpan.FromSeconds(60);` :25, `client.GetStringAsync(url).GetAwaiter().GetResult();` :26, wrapped into try/catch with the return of `OperationResult<T>`. `ExternalAIJudgeClient` takes this pattern HttpClient+timeout+OperationResult, adding **[NEW CODE]** a POST with a body (screenshots) and `JsonSerializer.Deserialize<JudgeResponse>` (there is no sample of the POST/JSON parsing in the repo).

- **Gate B:** `TeacherLabelVerdict.rawAccuracy` is a numeric value 0.0–1.0 (labeling-only, written into SQL); at budget = 0 → judgeUsed = false, external calls: 0. **Pre-call overrun-denial:** `provider.EstimateCostAsync` gives `estimatedCost` BEFORE the call; at `budgetBefore - estimatedCost < 0` → `decision=deny`, judgeUsed=false, `EvaluateAsync` is NOT called, external calls: 0 (the overrun-denial happens before the spending and not after). Boundary: the type `TeacherLabelVerdict`/`ComparisonResult` does NOT refer to the runtime type `QualityVerdict` and is not imported into `DesignConversionFlow`/`Orchestrator`/`EXE` (static test: a compilation/architecture check of the absence of a dependency of the runtime assembly on the labeling type). **Isolation of keys:** `ExternalAIJudgeClient` is called with the key from `ITenantKeyProvider`; at runtime under `tenantId="A"` key A is used (NOT key B and NOT the master); in the training path the master key is used; when the key of the tenant is absent, the runtime call returns `TENANT_KEY_MISSING` and external calls: 0 (no fallback to a foreign/master key).

- **Tests:**
  - Unit: mock PixelDiff + mock JudgeClient → correct branching logic by the threshold and the budget.
  - Integration: a real pixel-diff on two identical PNG → rawAccuracy approximately 1.0.
  - Negative: the reference screenshot is unavailable → TeacherLabelVerdict { status = reference_missing }.
  - Budget gate: budget = 0 + rawAccuracy < threshold → only pixel-diff, 0 external calls.
  - Type-boundary: an architecture/compilation test: the runtime assembly (DesignConversionFlow/Orchestrator/EXE) has NO reference to `TeacherLabelVerdict`/`ComparisonResult`; the pixel-diff `rawAccuracy` is not reachable from the inference path.
  - Tenant-key isolation (negative): a mock `ITenantKeyProvider` with the keys of tenants A and B; a call under `tenantId="A"` uses key A and does NOT use key B (the key of a tenant does not leak between tenants).
  - Master-key on training (positive): the training path (judge-in-training) uses `ResolveMasterTrainingKey()` and not the key of a concrete tenant.
  - Tenant-key missing (negative): a runtime call without the key of the tenant → `TENANT_KEY_MISSING`, external calls: 0, no fallback to a foreign/master key.
  - `VisualAiJudgeProviderContractTests`: every provider (Claude/OpenAI/Gemini) returns the normalized `JudgeResponse` with the mandatory fields (`score`/`accuracy`/`defects`/`confidence`/`label`/`costTrace`).
  - `VisualAiJudgeFallbackRateLimitTests`: the first provider gives a rate-limit → bounded backoff → the registry goes to the next one (Claude→OpenAI→Gemini→available); `PolicyTraceWriter` recorded selection/fallback.
  - `VisualAiJudgeMalformedOutputTests`: the provider returned an unparsable answer → quarantine/diagnostic (`rawProviderResponseRef` is saved), the pipeline does not crash, transition to the fallback.
  - `ExternalJudgeCostBudgetTraceTests`: `JudgeResponse.costTrace` records the cost; `PolicyTraceWriter` writes cost/stop-reason; at an exceeded budget the judge is not called (judgeUsed=false).
  - `VisualAiJudgePreCallCostEstimateTests`: `provider.EstimateCostAsync` returns `CostEstimate { estimatedCost, ... }`; `estimatedCost` is written into `CostBudgetLedger` BEFORE the call; at `budgetBefore - estimatedCost < 0` → `decision=deny`, `EvaluateAsync` is NOT called (the mock provider records 0 calls of `EvaluateAsync`), judgeUsed=false; with a sufficient budget → transition to `EvaluateAsync` and `actualCost` from `costTrace`. (It connects the field `estimatedCost` of the ledger of line 2019 and `CostBudgetLedgerOverrunDenialTests` of line 2020 with a real pre-call source.)
  - Runtime no-external (positive): in the runtime path of the EXE `externalAiCalls = 0` (the external judge is only in the LocalTeacher/QA path).
  - Honest-untrained: not applicable (the Teacher is a deterministic eval instrument of data labelling, not runtime-authority; only CriticUnit/ImproverUnit are trainable, see ST-3/ST-6).

---

### Completion Gate of Phase 5 (Teacher visual comparison + AI judge)

> Exit conditions of Phase 5 (sub-Phase 5.1 ST-5). All rows green → `phases_done += 1`, `done_phases += [Phase 5]`, transition to Phase 6.

- **5-G1 (labeling-only type + purity of the runtime output of the Critic):** `TeacherLabelVerdict.rawAccuracy` ∈ [0,1] (written into SQL); the type `TeacherLabelVerdict`/`ComparisonResult` does NOT refer to the runtime `QualityVerdict` and is not imported into `DesignConversionFlow`/`Orchestrator`/`EXE` (static/architecture test). **Named compile/architecture tests (strengthening, not only in prose):** (a) `QualityVerdictHasNoChosenRejectedFieldTests`: a reflection/compile check that the record `QualityVerdict` does NOT contain the fields `label`/`chosenRejected`/`ChosenRejected` (the label belongs to the labelling layer `TeacherLabelVerdict`, not to the runtime output); (b) `RuntimeAssemblyNoTeacherLabelReferenceTests`: an architecture test (by assemblies/references) that the runtime assembly (`DesignConversionFlow`/`Orchestrator`/`CriticUnit`/`EXE`) has NO reference to the type `TeacherLabelVerdict`/`ComparisonResult` (the pixel-diff `rawAccuracy` is structurally unreachable from the inference path). **Anti-example (pinned in the Hidden Determinism Guard):** the codex plan in §5 gives the runtime output of the Critic `QualityVerdict { score, defects, label: ChosenRejected }`: the label `ChosenRejected` on the runtime output of the Critic is a leak of the labelling authority into the inference (violates R4/R-15/FC-30) and an internal contradiction with its own §1 (where the Critic returns `{accuracy, defects[]}`); both our tests catch this template, and in a merge of the codex text the field `label`/`ChosenRejected` is NOT returned into `QualityVerdict`.
- **5-G2 (provider abstraction + JudgeResponse):** every provider (Claude/OpenAI/Gemini) returns the normalized `JudgeResponse` (score/accuracy/defects/confidence/label/costTrace); fallback Claude→OpenAI→Gemini→available with bounded backoff at a rate-limit; malformed-output → quarantine/diagnostic (the pipeline does not crash), `PolicyTraceWriter` records selection/fallback.
- **5-G3 (budget/tariff ≠ quality, pre-call overrun-denial):** `budget=0` → 0 external calls; `allowExternalVisualAi=false` → the judge is not called regardless of the budget; `EstimateCostAsync` gives `estimatedCost` BEFORE the call, at `budgetBefore − estimatedCost < 0` → `decision=deny`, `EvaluateAsync` is NOT called (overrun-denial before the spending).
- **5-G4 (isolation of keys, G-22):** the key of the external AI goes through `ITenantKeyProvider`; the runtime under `tenantId=A` uses key A (not B, not the master); the training path uses the master key; absence of the key of the tenant → `TENANT_KEY_MISSING`, 0 external calls, no fallback to a foreign/master one. **Concurrent-isolation negative e2e (strengthening):** two simultaneous runtime calls of different tenants A and B (parallel `ExternalAIJudgeClient.EvaluateAsync` through `ResolveExternalAiKey("A")`/`ResolveExternalAiKey("B")`) NEVER share one and the same resolved key object: `ReferenceEquals(keyA, keyB) == false` AND the value of key A ≠ the value of key B; the cache of keys (if there is one) is keyed strictly by `tenantId`, there is no common mutable key object between tenants (`TenantKeyConcurrentIsolationTests`). **Observability of the isolation in the audit (not only a unit test):** every external AI call stamps `resolvedKeyId` (a stable id of the key, NOT the secret itself) into the row `CostBudgetLedger` (field `resolvedKeyId`, see Check 19 (a)); the rows of tenant A carry only the `keyId` of tenant A, the rows of the master path carry the `master` keyId: the isolation is visible in the audit ledger and is not proven by a unit test alone.
- **5-G5 (runtime no-external):** in the runtime path of the EXE `externalAiCalls = 0` (the external judge is only in the LocalTeacher/QA path).
- **5-G6 (docs-sync, G-20):** `docs/SUBPROJECT-MAP.md` (provider abstraction) + `docs/ARCHITECTURE.md` (TeacherLabelVerdict labeling-only, boundary of the type; ITenantKeyProvider) are updated in the slice.

---

## Phase 6: Improvement cycle

> **Phase 6** builds `ImprovementLoopFlow`: `ILogicalFlow<DesignConversionInput>` with the cycle Critic→Improver→Teacher→repeat (sub-Phase 6.1, ST-6). The trainable `ImproverUnit` only PROPOSES a typed `ImproverOutput`; the deterministic validators/gates and the best-candidate selector (with tie-break and rollback to previous-best) DECIDE: "learned proposes, deterministic decides" (no hidden determinism). The stop conditions are typed `ImprovementStopReason` through `LoopBudgetTracker.ShouldContinue`; the budget of the cycle is per-request from the tariff (`loopBudget`). This is a trainable ST (double gate) and the only end-to-end runtime e2e (client→FLOW-47→EXE→Flow→HTML without mock layers). It rests on Phases 3/4/5 (EXE, Teacher render, Teacher comparison). The anchor `ST-6` is kept as a stable name of the sub-Phase.

### Phase 6 · sub-Phase 6.1 · ST-6: the improvement cycle (R-05; layer: Flow)

> The sub-steps of this sub-Phase are numbered 6.1.K. The anchor `ST-6` is kept. Phase 6 is a trainable ST (double gate) + the only end-to-end runtime e2e (client→FLOW-47→EXE→Flow→HTML without mock layers).

- **What we do.** We create ImprovementLoopFlow: an ILogicalFlow<DesignConversionInput> that implements the cycle Critic→Improver→Teacher→repeat. Strengthened (improvement from codex, K3/K4): **the trainable ImproverUnit only PROPOSES**: it gives a typed `ImproverOutput` (a proposal with rationale/patchMetadata/changedRegions/candidateTrace/evidenceRefs) that passes **the deterministic validators/gates BEFORE the re-render**; the final selection of the candidate is made by **the deterministic best-candidate selector** with tie-break and rollback to previous-best. The lineage of the candidates is introduced (`CandidateTrace`: candidateId/parentCandidateId/previousBestCandidateId/iterationIndex), and every attempt (accepted/rejected/regressed/quarantined) is persisted for negative-DPO. This directly strengthens "no hidden determinism": learned proposes, deterministic decides. The stop conditions are encapsulated in `LoopBudgetTracker.ShouldContinue`; the single list of outcomes is extended with the typed `ImprovementStopReason`: `quality_threshold_met`(=quality_floor) / `max_loops_reached`(=max_iterations_reached) / `max_cost_reached`(=budget_exhausted) / `no_improvement` / `regression_detected` / `rollback_to_previous_best` / `quarantined` / `render_failed` / `not_ready`. The budget of the cycle is per-request from the tariff (`loopBudget`, §1 algorithm 6), NOT static. **`no_improvement` has a numeric criterion (improvement from codex, MEDIUM): a candidate becomes the new best only if `accuracy − previousBest.accuracy >= minAccuracyDelta`; otherwise the counter `patience` grows (the number of iterations in a row without a min-delta growth), and when the `patience` limit is reached → stop `no_improvement`. The parameters `minAccuracyDelta`/`patience` live in `LoopConfiguration` (defaults/ceilings), NOT in the tariff fields: this is loop-control (early stop), not an acceptance threshold and not the labels chosen/rejected (G-07 is not violated); without min-delta the cycle could spin on sub-epsilon gains until the budget is exhausted instead of an early stop.** Before the training the units honestly return not_ready: the cycle makes no deterministic substitutions. For every stop decision `PolicyTraceWriter.Record` writes a record (verifiability).

- **What happens.** ImprovementLoopFlow.ExecuteAsync(request) initializes currentHtml=request.Input.Html, currentCss=request.Input.Css, iteration=0, `budget=request.Input.loopBudget` (per-request from the tariff: `remainingCycles=maxVisualLoops`, `allowExternalVisualAi`, `costBudget`, `maxRenderViewports`, `maxCandidates`). Iteration 1..min(MaxIterations, maxVisualLoops):
  1. **Runtime evidence (NOT the eval-time Teacher, improvement from codex #1):** `RuntimeRenderEvidenceService.RenderAsync(currentHtml, currentCss, viewports)` → `RuntimeRenderEvidence` for **a subset of the 4 viewports limited by `loopBudget.maxRenderViewports`**, then `RuntimeVisualDiffService.BuildAsync(evidence, designRef)` → `ComparisonEvidence` (screenshots/diff/dom/layoutBounds/computedStyles + raw geometric defects). This is a deterministic boundary INSIDE the EXE runtime cycle (`NN.DesignConversionDomain/Runtime/`), separate from the eval-time `TeacherRenderService`/`TeacherComparisonService` (ST-4/ST-5, which render/diff during the LABELLING of data in LocalTraining and write the labeling-only `TeacherLabelVerdict` into SQL). The live cycle does NOT depend on the labeling Teacher.
  2. CriticUnit.ExecuteAsync(screenshots + designImage) → QualityVerdict { accuracy, defects }. accuracy IS COMPUTED from the trained weights + the KNN memory of CriticUnit; the pixel-diff of the Teacher (`TeacherLabelVerdict.rawAccuracy`) is NOT forwarded here (the visual diff enters only as a raw feature, see §1 CriticUnit, the no-passthrough boundary).
  3. `LoopBudgetTracker.ShouldContinue(LoopState{iteration, accuracy, remainingCycles, maxIterations})` → if `false`: determine the outcome (quality_floor / budget_exhausted / max_iterations_reached), `PolicyTraceWriter.Record(outcome, artifactRef)`, stop, return the best verdict and the current HTML.
  4. If CriticUnit is not_ready → `PolicyTraceWriter.Record(not_ready, artifactRef)`; return { status = not_ready } (an honest scaffold, not a masquerade: exit after the first iteration).
  5. **ImproverUnit proposes (does not decide):** ImproverUnit.ExecuteAsync(the full `ImproverInput { tree/sourceTree, currentHtml, currentCss, comparisonEvidence (THE SAME that CriticUnit received in step 2: actualScreenshots/diffImages/domSnapshots/layoutBounds/computedStyles/defects/rawAccuracy refs), defects, tierPolicy, candidateTrace(candidateId/parentCandidateId/previousBestCandidateId/iterationIndex) }`) → a typed `ImproverOutput { improvedHtml, improvedCss, rationale, patchMetadata, changedRegions, candidateTrace(candidateId/parentCandidateId/previousBestCandidateId/iterationIndex), evidenceRefs }` (the number of proposed candidates is limited by `loopBudget.maxCandidates`). `comparisonEvidence` is taken from the same rendering/diff that the Critic received in step 2 (symmetry of the input) and is not built anew; `tierPolicy` = the `loopBudget` source of the tariff. This is a **proposal**, not the final result.
  6. If ImproverUnit is not_ready → `PolicyTraceWriter.Record(not_ready, artifactRef)`; return { status = not_ready }.
  7. **Deterministic gate BEFORE the re-render:** `ImproverProposalValidator` checks the proposal (valid HTML/CSS, changedRegions are consistent, there are no forbidden insertions). Invalid/identical/leaking → `quarantined` (the attempt is persisted for negative-DPO, does not go to the re-render).
  8. **Re-render + repeated Critic** of the candidate that passed the gate: **`RuntimeRenderEvidenceService`+`RuntimeVisualDiffService` (the same runtime producer as in step 1, NOT the eval-time Teacher)** build `ComparisonEvidence` of the new candidate, CriticUnit gives the accuracy of the candidate (from the trained weights+KNN). `DeterministicBestCandidateSelector` compares the candidate with previous-best (tie-break by fixed keys): if `accuracy − previousBest.accuracy >= minAccuracyDelta` → new best, the `patience` counter is reset; if it is worse than previous-best → `regression_detected` → `rollback_to_previous_best` (rollback to previous-best); if there is a gain but `< minAccuracyDelta` (sub-epsilon) → the best does not change, the `patience` counter grows, and when the `patience` limit is reached → `no_improvement`.
  9. **Persisting of every attempt** (accepted/rejected/regressed/quarantined) with the `candidateTrace` lineage for negative-DPO (ST-8).
  10. currentHtml/currentCss = best-candidate; budget.RemainingCycles -= 1 (accounting of cost); iteration++.
  The stop is fixed by `LoopBudgetTracker` and recorded by `PolicyTraceWriter`; status is the typed `ImprovementStopReason` (quality_threshold_met / max_loops_reached / max_cost_reached / no_improvement / regression_detected / rollback_to_previous_best / quarantined / render_failed / not_ready). The final selection is deterministic (selector), not trainable.

- **Files (create / change):** *(the paths are aligned with §2, block 1, the source of truth; the Flow itself lives in the core `NN.DesignConversionDomain/Flows/`, only its flow adapter is registered in `15.OrchestratorModel/Logical/`)*
  - NN.DesignConversionDomain/Flows/DesignConversionFlow.cs: implements ILogicalFlow<DesignConversionFlowInput> (the cycle Critic→Improver→Teacher; the class ImprovementLoopFlow in this file)
  - NN.DesignConversionDomain/Flows/LoopConfiguration.cs: **only defaults/ceilings**: MaxIterations, AccuracyThreshold, **minAccuracyDelta** (the minimum gain of accuracy for a new best), **patience** (the number of iterations without a min-delta growth until the stop `no_improvement`) (NOT a source of the per-request budget: the budget comes from the tariff through `loopBudget`)
  - NN.DesignConversionDomain/Flows/LoopBudgetTracker.cs: `ShouldContinue(LoopState)`; stop conditions of the cycle, including `no_improvement` by `minAccuracyDelta`/`patience` (the counter of iterations without a min-delta growth); the budget is from `loopBudget` (tariff)
  - NN.DesignConversionDomain/Flows/PolicyTraceWriter.cs: `Record(LoopStopDecision, artifactRef)`; a record for every stop decision (verifiability) into `artifacts/design-conversion/{requestId}/loop-trace/`
  - NN.DesignConversionDomain/Policy/DesignTierPolicy.cs: the record of the budget of the cycle (maxCandidates/maxRenderViewports/maxVisualLoops/allowExternalVisualAi/costBudget)
  - NN.DesignConversionDomain/Policy/DesignTierPolicyResolver.cs: `Resolve(tier) → DesignTierPolicy` (tariff free/paid/pro → LoopBudget; called in the EXE at the entrance)
  - NN.DesignConversionDomain/Flows/ImproverProposalValidator.cs: deterministic validator/gate of the proposal of ImproverUnit BEFORE the re-render (valid HTML/CSS, changedRegions, no forbidden insertions) → accept/quarantine
  - NN.DesignConversionDomain/Flows/DeterministicBestCandidateSelector.cs: deterministic selection of the best candidate with tie-break + rollback to previous-best (regression → rollback); the final selection is NOT trainable
  - NN.DesignConversionDomain/Flows/CandidateAttemptStore.cs: persisting of every attempt (accepted/rejected/regressed/quarantined) with the lineage for negative-DPO (ST-8)
  - NN.DesignConversionDomain/Runtime/RuntimeRenderEvidenceService.cs: **the runtime producer of the render evidence for the live cycle (improvement from codex #1)**; `RenderAsync(html, css, viewports) → RuntimeRenderEvidence`; reuses `SafeRenderDocumentBuilder`/`RenderSandboxPolicy`/`ViewportMatrixResolver` (ST-4, without duplication), but the owner of the call is the EXE runtime, NOT the eval-time Teacher; does NOT compute accuracy
  - NN.DesignConversionDomain/Runtime/RuntimeVisualDiffService.cs: **the runtime producer of the diff evidence for the live cycle (improvement from codex #1)**; `BuildAsync(RuntimeRenderEvidence, designRef) → ComparisonEvidence` (the same evidence for the Critic and the Improver); `rawDiff`/`rawAccuracy` is NOT forwarded into `QualityVerdict.accuracy` (no-passthrough); separate from the eval-time `TeacherComparisonService` (ST-5)
  - 15.OrchestratorModel/Logical/DesignConversionFlowAdapter.cs: registration of the flow adapter (by the rule "Register the unit's flow adapter in 15.OrchestratorModel/Logical/")
  - 00.Core/DesignConversionContracts.cs: add `ImproverInput` (the named record of the input of ImproverUnit: `tree`/`sourceTree`, `currentHtml`, `currentCss`, `comparisonEvidence`, which is THE SAME `ComparisonEvidence` that CriticUnit receives: actualScreenshots/diffImages/domSnapshots/layoutBounds/computedStyles/defects/rawAccuracy refs, `defects`, `tierPolicy: DesignTierPolicy`, `candidateTrace: CandidateTrace`; it removes the asymmetry of the input Critic↔Improver and grounds the fix-edit KNN on the same visual evidence: Part-A↔contracts parity with §0/§1/§2), `ImproverOutput` (typed proposal: improvedHtml/improvedCss/rationale/patchMetadata/changedRegions/candidateTrace/evidenceRefs), `CandidateTrace` (candidateId/parentCandidateId/previousBestCandidateId/iterationIndex), `ImprovementStopReason` (enum: quality_threshold_met/max_loops_reached/max_cost_reached/no_improvement/regression_detected/rollback_to_previous_best/quarantined/render_failed/not_ready), `ImprovementLoopResult` (fields: `Html`, `Css`, `FinalAccuracy`, `Iterations`, `Status: ImprovementStopReason`, **+ additively (observability of the outcome upwards):** `chosenCandidateId`, `lineage` (candidateTrace chain), `rollbackApplied: bool`, `policyTraceRef`, `comparisonEvidenceRef`, `screenshotRefs`, `diffRefs`: the data are already collected by CandidateAttemptStore/PolicyTraceWriter/DeterministicBestCandidateSelector, the contract only returns them upwards; `stopReason` is lifted into `LogicalFlowResult` (Level 3) and `LogicalOrchestratorResult` (Level 4) by the same three output records), `LoopBudget` (tariff fields: `maxVisualLoops`/`maxCandidates`/`maxRenderViewports`/`allowExternalVisualAi`/`costBudget`), `LoopState`, `LoopStopDecision`. **The parameters of the no_improvement criterion `minAccuracyDelta: float` and `patience: int` live in `LoopConfiguration` (defaults/ceilings) and NOT in the tariff fields `DesignTierPolicy`/`LoopBudget`**: this is loop-control (early stop), NOT an acceptance threshold (`AccuracyThreshold`=0.8 is unchanged) and NOT the labels chosen/rejected, therefore G-07 "tariff ≠ quality" is not violated
  - Reference to §2: "Block 1: the core DesignConversionDomain" (Flow level 3 + tariff policy/tracker/trace + proposal-validator/best-candidate-selector are rows of the table of §2).

- **Documentation (the same slice: documentation-follows-code; skill `documentation-sync-SKILL`):** this ST registers a new flow adapter in `15.OrchestratorModel/Logical/` and adds the contracts `ImproverOutput`/`CandidateTrace`/`ImprovementStopReason`/`ImprovementLoopResult` + the deterministic `ImproverProposalValidator`/`DeterministicBestCandidateSelector`/`CandidateAttemptStore`, therefore these are updated in the same slice:
  - `docs/COMPONENT-INTERFACES.md`: addition of `ImproverOutput` (typed proposal), `CandidateTrace`, `ImprovementStopReason`, `ImprovementLoopResult` to the block of contracts `00.Core/DesignConversionContracts.cs`; the record that the final selection of the candidate is deterministic (`DeterministicBestCandidateSelector`) and not trainable;
  - `docs/ARCHITECTURE.md`: the edge of registering `DesignConversionFlowAdapter` (under `design-conversion-flow`) in `15.OrchestratorModel/Logical/` and the place of Flow level 3 in the §hierarchy (trainable-unit routing);
  - `docs/SUBPROJECT-MAP.md`: the status column of `NN.DesignConversionDomain` (the Flow/adapter is added).
  Gate (see G-20): the registration of a flow adapter is a direct trigger of documentation-follows-code (contracts, trainable-unit routing); the docs are updated in the same slice, otherwise the phase is not done. The work order of the executor of ST-6 must carry the loaded skill `documentation-sync-SKILL`.

- **Addendum: a single per-tier table `DesignTierPolicyResolver` (form from codex_stronger #3, WITHOUT `accuracyTarget`).** So that the reviewer sees the concrete tier matrix as one block (and not only the numbers in the rows of the §0 simulation), `DesignTierPolicyResolver.Resolve(tier)` returns by a fixed form. **The key difference from codex: the field `accuracyTarget` is INTENTIONALLY excluded (G-07: the tariff sets only the budget/stop conditions, NOT the acceptance threshold/labels).** The acceptance threshold `qualityThreshold/AccuracyThreshold=0.8` and `minAccuracyDelta`/`patience` live in `LoopConfiguration` and are tier-invariant.

  | Field of `DesignTierPolicy` | Free | Paid | Pro | Purpose (only budget/conditions, NOT quality) |
  |---|---|---|---|---|
  | `maxVisualLoops` | 1 | 3 | 6 | per-tier limit of the iterations of the cycle (the effective one = `min(LoopConfiguration.MaxIterations, maxVisualLoops)`) |
  | `maxCandidates` | 1 | 2 | 4 | the number of proposed Improver candidates per iteration (ST-6 step 5) |
  | `maxRenderViewports` | 1 | 2 | 4 | a subset of the 4 viewports for the rendering (a ceiling over the caller `viewportMetadata[]`) |
  | `allowExternalVisualAi` | false | true | true | per-tier permission of the external AI judge (ST-5 step 4b; if false, the judge is not called) |
  | `costBudget` / `maxCostPerUser` | 0.00 | 1.50 | 5.00 | the cost ceiling of the external AI in the LocalTeacher/QA path (currency from `CostBudgetLedger`); at runtime `externalAiCalls=0` |
  | `stopConditions` | `[quality_threshold_met, max_loops_reached]` | `+ [max_cost_reached, no_improvement]` | `+ [regression_detected→rollback_to_previous_best, manual_or_architect_review(only if enabled as a real product behaviour)]` | the per-tier set of active stop conditions from `ImprovementStopReason` (the numeric `minAccuracyDelta`/`patience` for `no_improvement` are from `LoopConfiguration`, not from the tariff) |
  | ~~`accuracyTarget`~~ | — | — | — | **EXCLUDED (G-07): the tariff does NOT set the acceptance threshold/quality; the codex per-tier `accuracyTarget` Low/Medium/High is a rejected template** |

  The numbers are the planned defaults of the resolver (PLAN-ONLY); the exact values are configurable, but the form is fixed, and the invariant "no `accuracyTarget` in the tariff" is hard (6-G6/G-07). This table is aligned with the numbers in the rows of the §0 simulation (`DesignTierPolicyResolver→DesignTierPolicy` for free/pro).

- **UML/diagram (Check 18):** `DCM-MMD-03` (render/judge loop: `DesignConversionFlow → CriticUnit → (accuracy<threshold) → ImproverUnit → re-render`; the deterministic gate before the re-render, K3/K4) + `DCM-UML-00` (§0 classes: `ImprovementLoopFlow`/`ImproverProposalValidator`/`DeterministicBestCandidateSelector`/`CandidateAttemptStore` and the place of Flow level 3 in the hierarchy). See §0.1 Diagram Index; the governing rule is the centralized Check 18.
- **Code refs / discovery gate (Check 18):** the known `file:line` (from §3 Block A): `00.Core/LogicalContracts.cs:166` (`ILogicalFlow<TInput>`: the contract of level 3 that `DesignConversionFlow`/`ImprovementLoopFlow` implements). The reference of ILogicalFlow in the repo: `42.ProjectWikiDomain/ProjectWikiOrchestrationFlow.cs` (the pattern of the cycle). `DesignConversionFlow.cs`/the validator/the selector themselves are target files of the core (new code after the sample of §3 Block A). This ST does not touch platform/flows paths (the Flow is in the core): there are no `UNKNOWN_UNTIL_DISCOVERY` dependencies.

- **Algorithm (→ §1, steps):**
  1. ImprovementLoopFlow : ILogicalFlow<DesignConversionInput>, the method ExecuteAsync(LogicalFlowRequest<DesignConversionInput>).
  2. Load `LoopConfiguration` from DI: **only defaults/ceilings** (`MaxIterations`, `AccuracyThreshold`). **The per-request budget of the cycle is taken from `request.Input.loopBudget`** (derived from the tariff through `DesignTierPolicyResolver`, §1 algorithm 6), NOT from `LoopConfiguration`. The effective limit of iterations = `min(LoopConfiguration.MaxIterations, loopBudget.maxVisualLoops)`; `remainingCycles = loopBudget.maxVisualLoops`.
  3. currentHtml = request.Input.Html.
  4. for iteration = 1 to the effective limit:
     - Call of CriticUnit.ExecuteAsync → QualityVerdict { accuracy, defects[] } (the unit verdict of §1/§5; the status not_ready is carried by the envelope LogicalUnitResult/OperationResult and not by a field of QualityVerdict).
     - if the critic result is not_ready (envelope) → `PolicyTraceWriter.Record(not_ready, artifactRef)`; return LogicalFlowResult { Status = not_ready }.
     - `LoopBudgetTracker.ShouldContinue(LoopState{iteration, accuracy, remainingCycles, maxIterations})`: if `false`, determine the stop outcome (`quality_floor` at accuracy ≥ AccuracyThreshold; `budget_exhausted` at remainingCycles ≤ 0; `max_iterations_reached` at iteration ≥ the effective limit), `PolicyTraceWriter.Record(outcome, artifactRef)`, break.
     - Call of ImproverUnit.ExecuteAsync → typed proposal `ImproverOutput` (the status not_ready is on the envelope of the result).
     - if the improver result is not_ready (envelope) → `PolicyTraceWriter.Record(not_ready, artifactRef)`; return not_ready.
     - `ImproverProposalValidator.Validate(proposal)` BEFORE the re-render: invalid/leaking → `quarantined` (the attempt is persisted by `CandidateAttemptStore`, does not go to the re-render).
     - re-render + repeated Critic of the candidate → `DeterministicBestCandidateSelector.SelectBest(...)`: `accuracy − previousBest.accuracy >= minAccuracyDelta` → new best (reset of patience); worse than previous-best → `regression_detected`→`rollback_to_previous_best`; a gain `< minAccuracyDelta` → the best does not change, the `patience` counter++ (when the limit is reached → `no_improvement`). `CandidateAttemptStore.Persist(attempt)` for every attempt (negative-DPO).
     - currentHtml/currentCss = best-candidate (from the selector, not directly from the proposal).
     - remainingCycles -= 1 (accounting of `iterationCost`; at `costBudget` the cost is also written off).
  5. Return ImprovementLoopResult { Html = currentHtml, Css = currentCss, FinalAccuracy, Iterations, Status, **chosenCandidateId** (id of the winning candidate from DeterministicBestCandidateSelector), **lineage** (candidateTrace chain of the best candidate), **rollbackApplied** (true if there was a rollback to previous-best), **policyTraceRef** (ref to the record of PolicyTraceWriter), **comparisonEvidenceRef** + **screenshotRefs**/**diffRefs** (visual evidence) } (Status is one of the single list: quality_threshold_met / max_loops_reached / max_cost_reached / no_improvement / regression_detected / rollback_to_previous_best / quarantined / render_failed / not_ready). Levels 3/4 (LogicalFlowResult/LogicalOrchestratorResult) lift `chosenCandidateId`/`stopReason`(=Status)/`lineage`/`rollbackApplied` + refs upwards to the caller: the data are already collected, they are only returned (additively, the core does not change).

- **Sample code (→ §3):** Sample of ILogicalFlow → 42.ProjectWikiDomain/ProjectWikiOrchestrationFlow.cs; the pattern of the cycle → an analogue in 15.OrchestratorModel (if there is a retry-flow).

- **Gate B:**
  - E2E (Flow level): a bad HTML + trained weights → after the cycle accuracy >= 0.8.
  - E2E (end-to-end runtime path, without mock layers between the host and the core): the real path client → real FLOW-47 Minimal API → real EXE HTTP service (`Program.cs`, called over HTTP through `ConversionEexClient`) → `DesignConversionFlow`/`ImprovementLoopFlow` → HTML+CSS is returned through the outbound callback. Not a single mock layer between the HTTP host of FLOW-47 and the core EXE/Flow (the EXE is a real HTTP service, not a mock). This is the only test that closes the true runtime path of the Target Outcome (line ~1407).
  - **PolicyTrace (verifiability, strengthening of ST-6/tariff):** for EVERY stop decision of the cycle `PolicyTraceWriter.Record` writes a record with a non-empty `artifactRef` and an outcome from the single list (quality_floor / budget_exhausted / max_iterations_reached / not_ready). Test: after a run of N iterations the trace artifact `artifacts/design-conversion/{requestId}/loop-trace/` contains exactly one stop record with iteration, accuracy, budget and artifact ref; a stop without a record = fail.
  - **Result contract of the observability of the outcome (improvement from codex, MEDIUM):** the returned contract of the cycle at both levels contains the outcome OBSERVABLY: `ImprovementLoopResult`, `LogicalFlowResult` (Level 3) and `LogicalOrchestratorResult` (Level 4) carry `chosenCandidateId` + `lineage` (candidateTrace chain) + `stopReason` (= ImprovementStopReason) + `rollbackApplied: bool`. Test: after a run with a rollback the result contract of the upper level (Flow AND Orchestrator) contains a non-empty `chosenCandidateId`, a non-empty `lineage`, a concrete `stopReason` and `rollbackApplied=true`; the absence of any of the four fields at the top = fail (analogue of codex line 1360).
  - **Tariff ≠ quality (G-07 on ST-6, negative):** at different tariffs (free/paid/pro) `AccuracyThreshold`/`qualityThreshold` (=0.8) and the labels chosen/rejected do NOT change; ONLY the number of iterations / calls of the judge / candidates changes (the budget of the cycle). See the block "Tests".
  - Honest-untrained: without weights → status = not_ready already at the first iteration; no deterministic HTML output (ablation: the output HTML is not equal to the input one and is not a hardcoded sample).

- **Tests:**
  - Unit: mock CriticUnit(accuracy=0.5) + mock ImproverUnit → the cycle makes N iterations, stop by the budget.
  - Unit: mock CriticUnit(accuracy=0.9) → stop at the first iteration (outcome quality_floor).
  - Unit (LoopBudgetTracker stop outcomes: the subset that the tracker owns): for each of the 4 budget/threshold outcomes `{quality_threshold_met(quality_floor), max_loops_reached(max_iterations_reached), max_cost_reached(budget_exhausted), not_ready}` `ShouldContinue`/the cycle returns precisely this `ImprovementLoopResult.Status`; the tracker does NOT return `no_improvement`/`regression_detected`/`rollback_to_previous_best`/`quarantined`/`render_failed` (these 5 are the zone of selector/validator/render, see the separate tests K3/K4/typed-stop below). `user_approval_required` as a stop outcome of the cycle is absent (manual_or_architect_review: only if enabled as a real product behaviour per-tier).
  - Unit (PolicyTraceWriter, verifiability): for every stop decision exactly one record is written into `loop-trace/` with a non-empty artifactRef + iteration + accuracy + budget + outcome; a run without a stop record = fail.
  - **Negative (G-07, tariff ≠ quality):** one and the same input + one and the same trained weights, the tariffs free/paid/pro give a DIFFERENT number of iterations / calls of the judge / candidates (amount of work), but `AccuracyThreshold`/`qualityThreshold`=0.8 and the labels chosen/rejected are IDENTICAL in all three runs. It proves that the tariff governs ONLY the budget of the cycle and not the acceptance threshold/the quality of the DPO (a dimension of Luba). Reference: governance gate G-07 (ST-5 AND ST-6).
  - Integration: the chain Critic→Improver→Teacher on mock units (the Critic returns a defect → the Improver applies a fix → the repeated Critic records the growth of accuracy) → check that the Flow correctly passes the defects between the units and renders the intermediate HTML through the Teacher between the iterations.
  - Honest-untrained: CriticUnit without weights → not_ready at iteration 1; ImprovementLoopResult.Status = not_ready / "scaffold_no_weights"; the test checks the absence of a numeric accuracy in the scaffold answer (not a random and not a deterministic score).
  - No-passthrough ablation (CriticUnit): with one and the same trained weights replace/zero the input pixel-diff (visual-diff) → `QualityVerdict.accuracy` does NOT repeat the pixel-diff `rawAccuracy` and changes only within the contribution of the diff feature; it proves that the accuracy comes from the trained weights+KNN and not from the forwarded pixel-diff of the Teacher.
  - **Runtime/eval-time render separation (improvement from codex #1):** `RuntimeRenderEvidenceServiceOwnsLiveLoopTests`: the live cycle (`ImprovementLoopFlow`) builds `ComparisonEvidence` through `RuntimeRenderEvidenceService`+`RuntimeVisualDiffService` (`NN.DesignConversionDomain/Runtime/`) and NOT through the eval-time `TeacherRenderService`/`TeacherComparisonService`; the mock eval-time Teacher is NOT called in the runtime cycle (runtime `externalAiCalls=0`, the Teacher labelling does not take part in the inference). `RuntimeVisualDiffNoPassthroughTests`: `RuntimeVisualDiffService` gives `ComparisonEvidence` with the raw diff, but `rawDiff`/`rawAccuracy` structurally does not get into `QualityVerdict.accuracy` (accuracy from weights+KNN; the no-passthrough holds on the runtime boundary too and not only on the eval boundary).
  - Type-boundary (static): the runtime assembly (DesignConversionFlow/Orchestrator/EXE) has no reference to `TeacherLabelVerdict`/`ComparisonResult`; the CriticUnit output does not contain the field `label`/ChosenRejected.
  - E2E (after the training, Flow level): real units + a test HTML with explicit defects (a red background on a white mockup) → no less than 2 iterations, FinalAccuracy >= 0.8.
  - **Cross-reference (trained-lifecycle of the same Critic/Improver):** the held-out numeric metrics + fresh-load probe + continue-training probe are proven in ST-10/ST-11 for the same trained Critic/Improver; ST-6 (the Flow consumer) closes its share of trained-acceptance through the ablation (no-passthrough, accuracy from weights+KNN and not from the forwarded pixel-diff) + e2e with trained weights (FinalAccuracy >= 0.8). This removes the literal divergence from Rule 1 without duplicating the full lifecycle inside ST-6.
  - **E2E (end-to-end runtime path, real host→EXE→Flow, without mock layers):** bring up the real FLOW-47 Minimal API (WebApplicationFactory / Kestrel TestServer) AND the real DesignConversionEXE as an HTTP service (`Program.cs`, Minimal API; started on a test port), make a real internal HTTP POST from FLOW-47 to the real EXE on `POST /internal/design-conversion/evaluate` (`ConversionEexClient`) → the EXE runs `DesignConversionFlow`/`ImprovementLoopFlow` → improved HTML+CSS; `JobStatusStore` for `jobId` becomes `completed`, and the public job-polling (a mock of the platform or the real platform) gives `succeeded` + the result. Between the HTTP host and the core EXE/Flow there are no mock layers (unlike ST-2, where the EXE is mocked at the HTTP boundary, and unlike the integration test above on mock units). The outbound callback is NOT used (the result goes through job-polling, §1.1/K2). The names of the classes correspond to §2: `DesignConversionFlow`/`ImprovementLoopFlow` (`NN.DesignConversionDomain/Flows/`), `Program.cs` Minimal API (`NN.DesignConversionDomain.Host/Program.cs` and `flows/FLOW-47-design-conversion/.../Program.cs`), NOT `DesignConversionController`/`RefinementCycleFlow`.
  - **Improver proposal + deterministic gate (K3):** ImproverUnit gives a typed `ImproverOutput` (proposal); `ImproverProposalValidator` accepts/quarantines it BEFORE the re-render; an invalid proposal → `quarantined` (the attempt is persisted), does not go to the re-render. The test proves: the final selection is made by the deterministic selector and not by the trainable Improver.
  - **Best-candidate + rollback (K4):** with a candidate worse than previous-best → `regression_detected` → `rollback_to_previous_best` (previous-best is returned, not the candidate that regressed); the tie-break is deterministic.
  - **Lineage + persist-all-attempts:** every attempt (accepted/rejected/regressed/quarantined) is saved by `CandidateAttemptStore` with `candidateTrace` (candidateId/parentCandidateId/previousBestCandidateId/iterationIndex) for negative-DPO (ST-8).
  - **Typed stop reasons:** for each of `quality_threshold_met/max_loops_reached/max_cost_reached/no_improvement/regression_detected/rollback_to_previous_best/quarantined/render_failed/not_ready` the cycle returns precisely this `ImprovementStopReason`; `PolicyTraceWriter` writes it at the stop.
  - **no_improvement min-delta/patience (improvement from codex, MEDIUM; analogue of `ImprovementLoopNoImprovementStopTests`):** the mock CriticUnit gives sub-epsilon gains of accuracy (`delta < minAccuracyDelta`) on `patience+1` iterations in a row → the cycle stops precisely with `stopReason = no_improvement` (and does not spin until the budget is exhausted). Counter-check: a gain `>= minAccuracyDelta` resets the `patience` counter (the best is updated, the stop is not by no_improvement). It proves that "growth" is defined numerically (`minAccuracyDelta`) and the patience is limited (`patience`).
  - **Result contract of observability (improvement from codex, MEDIUM):** after a run with a rollback `ImprovementLoopResult` AND the `LogicalFlowResult`/`LogicalOrchestratorResult` lifted to the top contain a non-empty `chosenCandidateId`, a non-empty `lineage`, a concrete `stopReason` and `rollbackApplied=true`; the absence of any of the four at the top = fail (the outcome of the cycle is observable in the answer to the caller, not only in the DB/artifacts).
  - Negative: MaxIterations = 0 → an immediate return without a rendering and without calling the units.

---

### Completion Gate of Phase 6 (Improvement cycle)

> Exit conditions of Phase 6 (sub-Phase 6.1 ST-6). All rows green → `phases_done += 1`, `done_phases += [Phase 6]`, transition to Phase 7.

- **6-G1 (`PASS_AS_HONEST_UNTRAINED_SCAFFOLD`):** without weights → `status = not_ready` at the first iteration; no deterministic HTML output (ablation: output ≠ input and ≠ a hardcoded sample).
- **6-G2 (`PASS_AS_TRAINED_FEATURE`, the share of ST-6, Flow level):** a bad HTML + trained Critic/Improver → ≥2 iterations, FinalAccuracy ≥ 0.8; no-passthrough ablation: a replaced/zeroed pixel-diff is NOT repeated in `QualityVerdict.accuracy` (accuracy from weights+KNN). The full held-out/fresh-load/continue-training is a cross-reference to Phases 10/11.
- **6-G3 (end-to-end runtime e2e of the Target Outcome):** the real path client → real FLOW-47 Minimal API → real EXE HTTP service (`ConversionEexClient`) → `DesignConversionFlow`/`ImprovementLoopFlow` → HTML+CSS; `JobStatusStore=completed` → public job-polling `succeeded`+result; WITHOUT mock layers between the host and the core; the callback is not used.
- **6-G4 (learned proposes, deterministic decides: K3/K4):** ImproverUnit gives a typed `ImproverOutput` (proposal); `ImproverProposalValidator` accept/quarantine BEFORE the re-render; `DeterministicBestCandidateSelector` tie-break + rollback to previous-best at `regression_detected`; every attempt is persisted by `CandidateAttemptStore` with the lineage (negative-DPO).
- **6-G5 (stop conditions + verifiability):** typed `ImprovementStopReason` (quality_threshold_met/max_loops_reached/max_cost_reached/no_improvement/regression_detected/rollback_to_previous_best/quarantined/render_failed/not_ready); `no_improvement` by `minAccuracyDelta`/`patience`; `PolicyTraceWriter.Record` writes exactly one stop record (iteration/accuracy/budget/artifactRef); the outcome is observable at the top (`chosenCandidateId`/`lineage`/`stopReason`/`rollbackApplied` in `LogicalFlowResult`/`LogicalOrchestratorResult`).
- **6-G6 (tariff ≠ quality, G-07; negative-acceptance test):** `TierDoesNotChangeAcceptanceTests`: ONE AND THE SAME html+css + ONE AND THE SAME trained weights under free/paid/pro give a BIT-FOR-BIT identical `QualityVerdict.accuracy` AND an identical label chosen/rejected (`accuracy_free == accuracy_pro` AND `label_free == label_pro`); ONLY the number of iterations/calls of the judge/candidates/viewport differs. `DesignTierPolicy` does NOT contain `accuracyTarget` (only the budget inputs `maxCandidates`/`maxRenderViewports`/`maxVisualLoops`/`allowExternalVisualAi`/`costBudget`). Anti-example: the codex per-tier `accuracyTarget` (Free low/Paid medium/Pro high) is precisely what G-07 forbids (the tariff as a quality authority); in a merge of the codex text the field is NOT added.
- **6-G7 (docs-sync, G-20):** `docs/COMPONENT-INTERFACES.md` (`ImproverOutput`/`CandidateTrace`/`ImprovementStopReason`/`ImprovementLoopResult`) + `docs/ARCHITECTURE.md` (the flow adapter in `15.OrchestratorModel/Logical/`) + `docs/SUBPROJECT-MAP.md` are updated in the slice.

---

Phases 7–11 are the line of data, DPO, review, training and continued training (sub-Phases 7.1..11.1 = ST-7..ST-11). Below, each of these phases goes under a separate H2 heading `## Phase N: ...` in the same style as Phases 3–6 (a single sub-Phase N.1 + the completion Gate inside its own phase).

> **The convention "Sample code" for ST-7..ST-11 (sub-Phases 7.1..11.1).** Unlike §3 (Part A) and the blocks ST-1..ST-6, where every code reference is marked `[SAMPLE from existing code]`/`[CROSS-REPO SAMPLE]` (a real file:line) or `[NEW CODE, there is no sample in the repo]`, the subsections "Sample code" in ST-7..ST-11 state **the target contracts of code that is not written yet** in the projected files `Infrastructure/*` and `LocalTraining/*`. These files are for now **absent** in the repository (checked by `git ls-files`: `DpoDatasetBuilder.cs`, `ConversionResultRepository.cs`, `RetrainOnDemandOrchestrator.cs`, `DpoPairReviewViewModel.cs`, `DpoDatasetFilter.cs`: 0 matches; `LocalTraining/TrainingRunner.cs` is also absent, the existing `TrainingRunner.cs` live in other domains). Therefore every such reference is marked `[NEW CODE, there is no sample in the repo; target file]`, and the line numbers are **approximate** positions in the future file and not a quote of existing code. The real reference samples for this new code are already quoted in §3: the contracts of the levels (Block A, `00.Core/LogicalContracts.cs`), `IModelRepository`/the lifecycle of the promotion of weights (Block C, `25.ModelServer/Local/LocalModelRepository`), and the training pattern `27.TranslationDomain`.

---

## Phase 7: SQL DB of the results (sub-Phase 7.1 ST-7)

> **Phase 7** creates the SQL store of the labelled results of the conversion in the Infrastructure layer (sub-Phase 7.1, ST-7; R-06): the table `ConversionResults` + tenant-RLS, typed `ArtifactRef` with a lifecycle (verify-hash/quarantine/retention/purge/tombstone) and the multi-condition gate `trainingEligible`. This is the only source of truth for the subsequent training (DPO, Phase 8). It rests on Phases 1–6 (contracts of the core, EXE, Teacher, improvement cycle). The anchor `ST-7` is kept as a stable name of the sub-Phase.

### Phase 7 · sub-Phase 7.1 · ST-7: the SQL database of the results (R-06; layer: Infrastructure / data)

> The sub-steps of this sub-Phase are numbered 7.1.K. The anchor `ST-7` is kept. The strong points of the phase (tenant-RLS, ArtifactRef lifecycle) are kept without changes.

- **What we do**
  We create an SQL storage for the labeled conversion results: every fact of processing (the tree of components, HTML, renders, diff, verdict, the chosen and the rejected variants, the tenant) is saved to a relational database through stored procedures. This is the only source of truth for the subsequent training. The format and the semantics of the fields must correspond to the requirements of DPO (Direct Preference Optimization).

- **What happens (data flow)**
  The conversion service has finished the processing → calls the SP (Stored Procedure) `usp_SaveConversionResult` → a row appears in the table `ConversionResults` with the fields: `tree_json`, `html_result`, `render_blob_ref`, `diff_json`, `verdict` (accepted/rejected/quarantine), `chosen_candidate_id`, `rejected_candidate_id`, `tenant_id`, `timestamp`. The local training project reads this table through `IConversionResultRepository`.

  **The dictionary of labels on the boundary Teacher→SQL→DPO (a fixed mapping, the label does not change its meaning):** the Teacher label `chosen` is saved in the SQL field `verdict` as `accepted`; `rejected` and `quarantine` are saved under the same names. At the reading for DPO (ST-8) the reverse mapping is: `verdict=accepted` → DPO label `chosen`, `rejected` → `rejected`, `quarantine` → `quarantine`. That is, a single three-valued dictionary {chosen↔accepted, rejected, quarantine}; no other values of `verdict` are permitted.

  **The boundary of access to raw rows (tenant-isolation / row-level security):** raw `ConversionResults` are private at the level of the tenant. Cross-tenant reading (a selection of rows of different tenants for training the common Global model) is permitted ONLY to the master-tenant context (the role/key of the main tenant). The Personal training of a concrete tenant is limited to the rows of its own `tenant_id`. `usp_GetDpoRows` accepts `@RequestingTenantId` and `@IsMasterContext`: at a non-master request only the rows `tenant_id = @RequestingTenantId` are returned; the cross-tenant (master) selection is performed only by the master-tenant path. This is the operationalization of R6/privacy at the level of the DB. *(This is my strong layer, which codex does not have: it is kept.)*

  **Artifacts as typed DB entities (ArtifactRef lifecycle, improvement from codex).** The renders/diff/screens are NOT stored as bare PNG paths in the row of the result. Every artifact is a separate DB entity `ArtifactRef` with its own life cycle:
  - `ArtifactRef { artifactRefId, kind (screenshot|dom|layout_bounds|computed_styles|asset_report|diff|raw_provider), path, sha256Hash, status (active|missing|hash_mismatch|quarantined|expired|purged|tombstone), retentionClass, trainingEligible, createdAt, expiresAt, purgeAfter }` (`layout_bounds` was added in round 9: the fifth stable render artifact of ST-4, so that the field `layoutBounds` consumed by `ComparisonEvidence`/`ImproverInput` is persisted as a typed DB entity with hash/status and not as a bare path).
  - **Verification before giving out DPO rows:** before a row gets into the DPO set (ST-8), its artifacts are checked: `sha256Hash` matched the file AND `status = active`. At a mismatch of the hash → `status = hash_mismatch` → the artifact goes to `quarantined`, the row is not given out as a training one.
  - **Invariant `trainingEligible` (the full multi-condition gate of fitness, improvement from codex):** `trainingEligible = true` is set ONLY when all conditions are met at the same time: `status = active` AND `sha256` verified (the hash matched the file) AND privacy-redaction passed (the artifact passed the redaction of private fields) AND `schemaVersion` is compatible (by `SchemaCompatibilityMatrix`) AND the retention has not expired (`expiresAt`/`purgeAfter` have not passed) AND the row is not `quarantined`. Any of the conditions is false → `trainingEligible = false`. The DPO builder (ST-8) reads the eligibility ONLY from the DB (`ArtifactRef.trainingEligible` through `IArtifactRefRepository`) and CANNOT "restore" the fitness from the file system (the presence of a file on disk does not make an artifact a training one). *(Additively on top of tenant-RLS and the per-unit DPO vector: it does not change them.)*
  - **Redaction gate on the `raw_provider` artifact:** the artifact `kind = raw_provider` (the raw answer of the external provider) is stored ONLY as a redacted ref: a raw payload without redaction or with detected PII (Personally Identifiable Information) → `trainingEligible = false` + `status = quarantined`, such an artifact does not get into the training set. This is a condition of the storage layer (ST-7), and it is additive to the Global-sync redaction ST-11/G-21 (`AssertNoPrivateFields`), which stays as it is.
  - **Retention / expiry / purge / tombstone:** the artifacts have `retentionClass` and `expiresAt`/`purgeAfter`. The purge goes in a fixed order: **the raw provider artifact is deleted first** (heavy/sensitive), then the derived ones; after the purge the record is not deleted physically but becomes `tombstone`, so that the audit chain (ledger) does not break. This gives reproducibility and rollback (cf. DPO export, ST-8).
  - **Schema migration + compatibility matrix:** the changes of the schema are recorded in `SchemaMigrationHistory`; `SchemaCompatibilityMatrix` describes which versions of the schema are compatible with which versions of the DPO export/manifest (ST-8). The old path-only rows (before the introduction of ArtifactRef) are **backfill**-ed into `ArtifactRef` (kind+hash+status) by a migration and do not stay bare paths.

- **Files (create/change)**
  - `Infrastructure/Sql/ConversionResultsSchema.sql`: the DDL (Data Definition Language) of the table `ConversionResults` + tenant-RLS
  - `Infrastructure/Sql/ArtifactLifecycleSchema.sql`: the DDL of the tables `ConversionArtifactRefs` (entity `ArtifactRef`), `ArtifactRetentionLedger` (retention/expiry/purge/tombstone ledger), `SchemaMigrationHistory`, `SchemaCompatibilityMatrix`
  - `Infrastructure/Sql/usp_SaveConversionResult.sql`: the SP of writing (creates the row of the result + the connected `ArtifactRef` with hash/status=active)
  - `Infrastructure/Sql/usp_GetDpoRows.sql`: the SP of reading the rows for DPO; signature `usp_GetDpoRows(@RequestingTenantId NVARCHAR, @IsMasterContext BIT, @FromDate DATETIME2, @Verdict NVARCHAR)`. **The RLS predicate (pinned in the signature, checkable against SQL):** `WHERE (@IsMasterContext = 1 OR tenant_id = @RequestingTenantId) AND ...date/verdict...`: at `@IsMasterContext=0` a row of a foreign tenant is structurally unreachable even if its `tenant_id` is explicitly requested (the predicate does NOT trust a requested foreign `tenant_id`); a cross-tenant selection only at `@IsMasterContext=1` (master-tenant role/key). It gives only the rows whose `ArtifactRef` passed the verification (`status=active` AND the hash matched). 8-G6 compares the actual predicate of the SP with this condition.
  - `Infrastructure/Sql/usp_PurgeExpiredArtifacts.sql`: the SP of the purge by `expiresAt`/`purgeAfter` (raw provider first → tombstone, the audit does not break)
  - `Infrastructure/Repositories/ConversionResultRepository.cs`: the implementation of `IConversionResultRepository`
  - `Infrastructure/Repositories/ArtifactRefRepository.cs`: the implementation of `IArtifactRefRepository` (save/get/verify-hash/quarantine/purge/tombstone)
  - `Infrastructure/Contracts/IConversionResultRepository.cs`: the contract
  - `Infrastructure/Contracts/IArtifactRefRepository.cs`: the contract of the ArtifactRef lifecycle

- **Documentation (the same slice: documentation-follows-code; skill `documentation-sync-SKILL`):** this ST adds the new public contracts `IConversionResultRepository` and `IArtifactRefRepository` (ArtifactRef lifecycle) and a new set of Infrastructure files, therefore these are updated in the same slice:
  - `docs/COMPONENT-INTERFACES.md`: the signature blocks of the interfaces `IConversionResultRepository` (methods `SaveAsync`, `GetDpoRowsAsync`) and `IArtifactRefRepository` (methods `SaveAsync`, `VerifyAsync`, `PurgeExpiredAsync`, `MigrateBackfillAsync`), the list of implementations (`ConversionResultRepository`, `ArtifactRefRepository`) and consumers (the local training project, ST-8);
  - `docs/SUBPROJECT-MAP.md`: the status column/row of the Infrastructure layer (the SQL store of the conversion results + ArtifactRef lifecycle/retention/migration).
  Gate (see G-20): a new `I*` contract + a lifecycle of data → the docs are updated in the same slice, otherwise the phase is not done. The work order of the executor of ST-7 must carry the loaded skill `documentation-sync-SKILL`.

- **UML/diagram (Check 18):** `DCM-MMD-04` (DPO/training lifecycle: `SQL → DpoDatasetBuilder → ...`; the SQL store of the results is the source of truth for training) + `DCM-UML-00` (§0 classes: `IConversionResultRepository`/`IArtifactRefRepository`/`ArtifactRef` lifecycle). See §0.1 Diagram Index; the governing rule is the centralized Check 18.
- **Code refs / discovery gate (Check 18):** `[NEW CODE, there is no sample in the repo; target files]` (checked by `git ls-files`: `ConversionResultRepository.cs`: 0 matches; the Infrastructure layer is not written yet). Target positions: `Infrastructure/Repositories/ConversionResultRepository.cs` (≈ :38 call of `usp_SaveConversionResult`, ≈ :72 materialization from `usp_GetDpoRows`), `Infrastructure/Repositories/ArtifactRefRepository.cs` (≈ :30 `VerifyAsync`/`PurgeExpiredAsync`) are approximate positions of the future file, not a quote. The reference of the promotion/lifecycle for adjacent code is §3 Block C `25.ModelServer/Local/LocalModelRepository`. This ST does not touch platform/flows paths (data/Infrastructure): there are no `UNKNOWN_UNTIL_DISCOVERY` dependencies.

- **Algorithm (→ §1)**
  The class `ConversionResultRepository`, the method `SaveAsync(ConversionResultRecord record)`:
  1. Open a connection through `IDbConnectionFactory`.
  2. Call `usp_SaveConversionResult` with the parameters from `record`.
  3. Get `inserted_id`: the primary key of the new row.
  4. Return `OperationResult<long>.Ok(inserted_id)`.
  The method `GetDpoRowsAsync(DpoQueryParams params)`:
  1. Determine the context of access: `params.RequestingTenantId` + `params.IsMasterContext` (tenant-isolation / RLS). A cross-tenant selection is possible only at `IsMasterContext = true` (master-tenant role/key); otherwise the selection is strictly limited by `tenant_id = params.RequestingTenantId`.
  2. Call `usp_GetDpoRows` with the filters date/verdict AND `@RequestingTenantId`/`@IsMasterContext`: at a non-master request the SP returns only the rows of its own tenant; cross-tenant rows are private and are not given out.
  3. **Artifact verification (ArtifactRef lifecycle):** for every row check the connected `ArtifactRef` through `IArtifactRefRepository`: `status = active` AND `sha256Hash` matched the file. Rows with `hash_mismatch`/`missing`/`quarantined`/`expired`/`purged`/`tombstone` artifacts are excluded from the training set (are not given out as DPO rows).
  4. Materialise the list `ConversionResultRecord`.
  5. Return `OperationResult<IReadOnlyList<ConversionResultRecord>>.Ok(list)`.
  The class `ArtifactRefRepository` (ArtifactRef lifecycle): `SaveAsync` (creates `ArtifactRef` with hash+status=active), `VerifyAsync` (the hash matched AND status=active, otherwise → `hash_mismatch`/`quarantined`), `PurgeExpiredAsync` (`usp_PurgeExpiredArtifacts`: raw provider first → `tombstone`, the audit ledger does not break), `MigrateBackfillAsync` (old path-only rows → typed `ArtifactRef`).

- **Sample code (→ §3)** **[NEW CODE, there is no sample in the repo; target file]** (the line numbers are approximate positions in the future file, not a quote of existing code)
  `Infrastructure/Repositories/ConversionResultRepository.cs` (≈ line 38): the call of `usp_SaveConversionResult` with parameters
  `Infrastructure/Repositories/ConversionResultRepository.cs` (≈ line 72): materialization of the list from `usp_GetDpoRows` (only rows with a verified `ArtifactRef`)
  `Infrastructure/Repositories/ArtifactRefRepository.cs` (≈ line 30): `VerifyAsync` (hash+status) and `PurgeExpiredAsync` (raw provider first → tombstone)

- **Gate B**
  After the processing of one test design a row appears in `ConversionResults` with the correct fields `chosen_candidate_id`, `rejected_candidate_id`, `verdict = 'accepted'` and a matching `tenant_id`. The SQL query `SELECT COUNT(*) FROM ConversionResults WHERE verdict IS NOT NULL` returns 1. **Tenant-isolation (RLS):** a request `GetDpoRowsAsync` under an ordinary `tenant_id = "A"` (not master) does NOT return a single row of tenant B; a cross-tenant selection (rows of several tenants) is given only by the master context (`IsMasterContext = true`). **ArtifactRef lifecycle:** (a) round-trip of `ArtifactRef` (save→get, all fields); (b) a replaced file → `VerifyAsync` sets `hash_mismatch` → `quarantined`, the row is not given out into the DPO; (c) an expired artifact after `PurgeExpiredAsync` has `status=tombstone` (raw provider purged first), the audit-ledger row is intact; (d) `SchemaCompatibilityMatrix` marks the compatibility of the version of the schema with the version of the DPO export (ST-8).

- **Tests**
  - Unit: `ConversionResultRepositoryTests`: mock `IDbConnectionFactory`, check of the parameters of the SP (including `@RequestingTenantId`/`@IsMasterContext`)
  - Integration: a real test DB, insert + select, check of the round-trip of all fields
  - Negative: a record without `tenant_id` → `OperationResult.Fail`; an SP with a wrong `verdict` → the exception is caught and logged
  - Negative (tenant-isolation / RLS): the DB holds rows of tenants A and B; a request under `tenant_id = "A"`, `IsMasterContext = false` → only the rows of A are returned, not a single row of B
  - Positive (master cross-tenant): a request under the master context (`IsMasterContext = true`) → returns rows of several tenants (for training the common Global model)
  - Unit (`DbArtifactReferenceRoundTripTests`): `ArtifactRef` save→get round-trip of all fields (kind/path/sha256Hash/status/retentionClass/trainingEligible/expiresAt/purgeAfter)
  - Negative (`ArtifactHashMismatchQuarantineTests`): the file was changed after the writing → `VerifyAsync` → `hash_mismatch` → `quarantined`; `GetDpoRowsAsync` does not give out a row with such an artifact
  - Lifecycle (`ArtifactRetentionLifecycleTests`): the expiry of `expiresAt`/`purgeAfter` → `PurgeExpiredAsync` purges the raw provider first → `status=tombstone`; the audit-ledger row stays (the chain does not break)
  - Migration (`MigrationCompatibilityTests`): old path-only rows are backfilled into `ArtifactRef`; `SchemaCompatibilityMatrix` records the compatibility of the version of the schema with the version of the DPO export (ST-8); an incompatible combination → an explicit fail, not a silent drift
  - Eligibility (`PrivacyRedactionArtifactEligibilityTests`): the artifact `kind = raw_provider` with an unredacted payload / with PII gets `trainingEligible = false` + `status = quarantined` and is not given out into the DPO; an artifact after the redaction with `status=active` + hash verified + a compatible schema + an unexpired retention gets `trainingEligible = true`. It covers the full multi-condition gate `trainingEligible` (status/hash/redaction/schema/retention/quarantine) at the level of ST-7
  - Honest-untrained scaffold: before the first real start `GetDpoRowsAsync` returns an empty list + the status `TRAINING_DATA_NOT_YET_COLLECTED`, does not throw exceptions

---

### Completion Gate of Phase 7 (DB of the results)

> Exit conditions of Phase 7 (sub-Phase 7.1 ST-7). All rows green → `phases_done += 1`, `done_phases += [Phase 7]`, transition to Phase 8.

- **7-G1 (round-trip of the result):** after the processing of a test design there is a row in `ConversionResults` with `chosen_candidate_id`/`rejected_candidate_id`/`verdict='accepted'`/`tenant_id`; `SELECT COUNT(*) WHERE verdict IS NOT NULL = 1`; the dictionary of labels is {chosen↔accepted, rejected, quarantine}.
- **7-G2 (tenant-RLS, the strong point is kept):** `GetDpoRowsAsync` under `tenant_id=A`, `IsMasterContext=false` does NOT return rows of tenant B; a cross-tenant selection is given only by the master context (`IsMasterContext=true`).
- **7-G3 (ArtifactRef lifecycle):** round-trip of `ArtifactRef`; a replaced file → `VerifyAsync` sets `hash_mismatch`→`quarantined`, the row is not given out into the DPO; an expired artifact after `PurgeExpiredAsync` → `status=tombstone` (raw provider purged first), the audit ledger is intact.
- **7-G4 (trainingEligible multi-condition gate):** `trainingEligible=true` only at `status=active` AND sha256 verified AND privacy-redaction passed AND schemaVersion compatible AND the retention has not expired AND not quarantined; `raw_provider` with PII → `trainingEligible=false`+`quarantined`; the eligibility is read ONLY from the DB (it is not restored from the file system).
- **7-G5 (migration/compatibility):** old path-only rows are backfilled into `ArtifactRef`; `SchemaCompatibilityMatrix` records the compatibility of the version of the schema with the version of the DPO export (Phase 8); an incompatible combination → an explicit fail, not a silent drift.
- **7-G6 (honest scaffold):** before the first run `GetDpoRowsAsync` → an empty list + `TRAINING_DATA_NOT_YET_COLLECTED`, without exceptions.
- **7-G7 (docs-sync, G-20):** `docs/COMPONENT-INTERFACES.md` (`IConversionResultRepository`/`IArtifactRefRepository`) + `docs/SUBPROJECT-MAP.md` (the Infrastructure store) are updated in the slice.

---

## Phase 8: Building of the DPO (sub-Phase 8.1 ST-8)

> **Phase 8** builds the training DPO pairs (Direct Preference Optimization) in the local training project `LocalTraining/` (sub-Phase 8.1, ST-8; R-07, R-08): `DpoDatasetBuilder` reads the SQL rows (through the tenant-RLS of Phase 7), builds the pairs **separately for every unit** (CriticUnit/ImproverUnit), selects chosen by evidence and rejected as a high-quality near-miss, keeps a source-disjoint held-out and a reproducible export (`DpoExportRun` + a manifest with SHA-256). It rests on Phase 7 (the source of truth) and the guides `dcm-*`. The anchor `ST-8` is kept as a stable name of the sub-Phase.

### Phase 8 · sub-Phase 8.1 · ST-8: building of the DPO (R-07, R-08; layer: the local training project)

> The sub-steps of this sub-Phase are numbered 8.1.K. The anchor `ST-8` is kept. The strong points (per-unit DPO vector, source-disjoint, reproducible export `DpoExportRun`) are kept.

- **What we do**
  The class `DpoDatasetBuilder` reads rows from the SQL DB and builds the training pairs **separately for every unit** (CriticUnit and ImproverUnit are different trainable states, the field `unitTarget`): for every conversion unit a pair [the internal state of the unit + the original design + the candidate result] "chosen vs rejected". The negative (rejected) is selected as a high-quality near-miss (close, but with one dominating defect) and not as the most broken candidate; garbage/trivially broken/multi-error negatives go to quarantine. The held-out sample is formed from sources that do not intersect with the training sample (source-disjoint). The metric `usefulness_score` is computed by §12 of the guide `dcm-dpo-construction`.

- **What happens (data flow)**
  `DpoDatasetBuilder.BuildAsync(DpoBuildRequest req)` → reads `IConversionResultRepository.GetDpoRowsAsync` **with the tenant context of access (RLS, ST-7)**: the building of the Global dataset (cross-tenant) is performed ONLY under the master-tenant context (`IsMasterContext = true`); the building of the Personal dataset of a concrete tenant is limited to its `tenant_id` (the Personal-leg builder does not read private designs of a foreign tenant) → groups by `source_design_id` → for every group and **for every unit separately** (`unitTarget ∈ {critic, improver}`) selects chosen (**from visual/eval-evidence**: the variant marked by the Teacher `ComparisonEvidence`/`teacher_labels` as accepted/the best in quality, NOT by `usefulness_score`) and rejected (**a high-quality near-miss** through `DominantErrorClassifier` + `NegativeQualityValidator`, NOT the minimum `usefulness_score`; garbage/trivially broken/multi-error → `quarantine`) → computes `usefulness_score` (only for the priority of display at the review ST-9, NOT as a selector of the sides of the pair) → forms `DpoPair` by the **canonical vector of the guide `dcm-dpo-construction-GUIDE.md` §4** (the single source of truth): `{ id, unit (critic|improver), unit_internal_state_snapshot, source_design_snapshot, candidate_result, teacher_labels, chosen, rejected, teaching_point, pair_family, curriculum_tier, validation_outcome, usefulness_score, sourceHash, renderHash, diffHash, checkpointRef, modelUnitIds }` → splits into the train (training) and held-out (checking) sets with a control of source-disjoint (through `source_design_snapshot.id` and through `sourceHash`) and an absolute floor ≥50+50 for every `unit` → saves JSONL (JSON Lines, a file format with one object per line).

  **Reproducible export (immutable export run, improvement from codex).** On top of the canonical per-unit vector (it is richer than the codex `DesignDpoRow` and is kept without changes) **a deterministic reproducible export wrapper** is built. The build goes as `DpoExportRun`:
  - **Deterministic ordering+seed:** before the train/held-out split the rows are sorted by a fixed set of keys (`unit`, `pair_family`, `sourceHash`, `id`); the split and any sampling use `deterministicSeed` from `DpoBuildRequest` (not the system time/random). One and the same snapshot of the DB + the same seed → one and the same order and the same split.
  - **`DpoExportRun { exportId, dbSnapshotId, dbSchemaVersion, dpoJsonlSchemaVersion, deterministicSeed, splitPolicy, sourceQueryHash, jsonlHash, heldOutHash, manifestHash, criticPairCount, improverPairCount, heldOutCount }`**: an immutable record of the export run.
  - **`dpo_export_manifest.json`** with SHA-256: `jsonlSha256` (train JSONL), `heldOutSha256` (held-out JSONL), `manifestSha256` (self-check), `sourceDbSnapshotId`, `dbSchemaVersion`, `dpoJsonlSchemaVersion`, `deterministicSeed`, counts (`criticPairCount`/`improverPairCount`/`heldOutCount`). The manifest connects the export with the version of the DB schema (ST-7 `SchemaCompatibilityMatrix`).
  - **`SOURCE_SNAPSHOT_CHANGED` fail:** if during the build the snapshot of the DB shifted (a new row/migration changed `dbSnapshotId`/`sourceQueryHash` between the beginning and the end of the build) → the build returns `SOURCE_SNAPSHOT_CHANGED` and does NOT publish the export (protection from a drift of the source during the build).
  - **Repeated-build invariant:** a repeated build on THE SAME `dbSnapshotId` with the same `deterministicSeed` gives a **byte-identical** train JSONL + held-out JSONL + `dpo_export_manifest.json` (the same SHA-256). This operationalizes reproducibility/rollback (cf. ST-7 ArtifactRef retention/tombstone).

- **Files (create/change)**
  - `LocalTraining/DpoDatasetBuilder.cs`: the main class
  - `LocalTraining/Contracts/IDpoDatasetBuilder.cs`: the contract
  - `LocalTraining/Models/DpoPair.cs`: **the authoritative model of the pair; the schema = the canonical vector of the guide `dcm-dpo-construction-GUIDE.md` §4 (the single source of truth for the §0 simulation, §2, §3-Block-B and the strengthening `DesignDpoRow`)**. Fields:
    - `id` — `dcm-{unit}-{pair_family}-{run_id}`;
    - `unit` (critic|improver): the target trainable unit;
    - `unit_internal_state_snapshot`: **the internal part of the machine**: a snapshot of the state of the concrete leg/unit BEFORE the candidate (the core of the DPO vector by the task); only the allowlist fields of §10, without private leakage fields (names, paths, candidate_index, exact prompt, tier, raw filenames);
    - `source_design_snapshot`: **normalized snapshot of the source figma/canva**: `{tree, tokens, constraints, breakpoints, diff_refs}` (NOT a bare `source_ref` pointer but the snapshot of the tree/tokens/constraints itself);
    - `candidate_result`: the checkable output of the unit (`QualityVerdict` for the Critic, `ImprovedHtmlCss` for the Improver);
    - `teacher_labels`: render-QA + optional external-AI labels: defect evidence, preference reason, quality class (eval labelling);
    - `chosen`, `rejected`: the preferred variant and the high-quality near-miss variant;
    - `teaching_point`: one sentence, why chosen > rejected (the former `reason`);
    - `pair_family` / `negativeReasonTaxonomy`: **a CLOSED validated enum of the class of the difference (improvement from codex #2, ADOPT: no longer an open-ended `…`):** exactly `spacing | color | typography | overflow_responsive | missing_element | z_order_layering | asset_image_mismatch | semantic_layout_hierarchy | accessibility_contrast | platform_normalization_mismatch | trivial_broken | multi_error | leakage_shortcut`. The former open names are brought to the closed ones: `overflow`+`responsive` → `overflow_responsive`; `z_order` → `z_order_layering`; those that were absent in my version are added: `asset_image_mismatch`, `semantic_layout_hierarchy`, `accessibility_contrast`, `platform_normalization_mismatch`. The categories `trivial_broken`/`multi_error`/`leakage_shortcut` are quarantine classes (their rows go to `validation_outcome=quarantine`, NOT to rejected). A value outside this enum → `DpoJsonlSchemaTests` rejects the row (closed vocabulary, not free text);
    - `curriculum_tier`: the training difficulty of the defect 1-5 (NOT subscription tier);
    - `validation_outcome` — accepted|quarantine|rejected;
    - `usefulness_score`: the usefulness metric (§12 of the guide);
    - provenance/anti-leakage: `sourceHash`, `renderHash`, `diffHash` (SHA-256), `checkpointRef`, `modelUnitIds` (the connection of the pair with the trained state, see ST-4/ST-5 `CandidateTrace`).
    The forbidden field `source_ref` (a thin reference) is replaced with the full `source_design_snapshot`; the field `prompt`/exact-prompt is not stored (§10).
  - `LocalTraining/Models/DpoBuildRequest.cs`: the parameters (carries `deterministicSeed`, `splitPolicy` for the reproducible export)
  - `LocalTraining/Models/DpoExportRun.cs`: **an immutable record of the export run** (reproducible export): `{ exportId, dbSnapshotId, dbSchemaVersion, dpoJsonlSchemaVersion, deterministicSeed, splitPolicy, sourceQueryHash, jsonlHash, heldOutHash, manifestHash, criticPairCount, improverPairCount, heldOutCount }`
  - `LocalTraining/Export/DpoExportManifestWriter.cs`: writes `dpo_export_manifest.json` (SHA-256: `jsonlSha256`/`heldOutSha256`/`manifestSha256` + `sourceDbSnapshotId` + `dbSchemaVersion` + `dpoJsonlSchemaVersion` + `deterministicSeed` + counts); deterministic sorting of the rows before the split; `SOURCE_SNAPSHOT_CHANGED` at a drift of the snapshot during the build
  - `LocalTraining/Output/dpo_train.jsonl`: the result (training; deterministic order)
  - `LocalTraining/Output/dpo_held_out.jsonl`: the result (check; deterministic order)
  - `LocalTraining/Output/dpo_export_manifest.json`: the export manifest with SHA-256 (reproducible export)

- **Documentation (the same slice: documentation-follows-code; skill `documentation-sync-SKILL`):** this ST adds the new public contract `IDpoDatasetBuilder`, the new subproject `LocalTraining/`, and rests on the three skill guides `dcm-*`, therefore these are updated in the same slice:
  - `docs/COMPONENT-INTERFACES.md`: the signature block of the interface `IDpoDatasetBuilder` (method `BuildAsync`), the implementation `DpoDatasetBuilder`, the contract of the reproducible export (`DpoExportRun`, `DpoExportManifestWriter`, `dpo_export_manifest.json` SHA-256), the consumers (UI panel of ST-9, runner of ST-10);
  - `docs/SUBPROJECT-MAP.md`: the new row/status of the subproject `LocalTraining` (the local training project; reproducible DPO export);
  - `docs/HOW-TO-USE-SKILLS.md`: the index row and the activation trigger for each of the three new guides `dcm-dpo-construction-GUIDE.md`, `dcm-training-GUIDE.md`, `dcm-measurement-GUIDE.md` (Maintenance Map: "New skill added to `docs/skills/`" → update HOW-TO-USE-SKILLS.md), and the check of the synchronization of the index files of the skills (document-hierarchy/skill-graph), if they are present;
  - `CLAUDE.md` Quick Reference: a reference to the guides dcm-* if they become a canonical entrance.
  Gate (see G-20 and R-08/R-12): the new `I*` contract + the new subproject + the three new skill guides are registered in `docs/HOW-TO-USE-SKILLS.md` (index + activation trigger); the docs are updated in the same slice, otherwise the phase is not done. The work order of the executor of ST-8 must carry the loaded skill `documentation-sync-SKILL`.

- **UML/diagram (Check 18):** `DCM-MMD-04` (DPO/training lifecycle: `SQL → DpoDatasetBuilder → DpoExportRun(manifest) → ReviewPanel → ...`) + `DCM-UML-00` (§0 classes: `DpoDatasetBuilder`/`DpoPair`/`DpoExportRun`/`DpoExportManifestWriter`). See §0.1 Diagram Index; the governing rule is the centralized Check 18.
- **Code refs / discovery gate (Check 18):** the known `file:line` (from §3 Block B, the sample of the structure of a DPO pair): `27.TranslationDomain/TranslationStructuredBatchBuilder.cs:7` (`record TranslationTrainReadyPair`: the fields chosen/rejected/quarantine+metadata; the JSONL format is the same, but the schema of the row is the canonical DCM vector `dcm-dpo-construction-GUIDE.md` §4, NOT a translation of this record). The target files of the builder are `[NEW CODE, there is no sample in the repo]`: `LocalTraining/DpoDatasetBuilder.cs` (≈ :55 per-unit branches + near-miss rejected, ≈ :101 source-disjoint split ≥50+50) are approximate positions. This ST does not touch platform/flows paths (the local training project): there are no `UNKNOWN_UNTIL_DISCOVERY` dependencies.

- **Algorithm (→ §1)**
  The class `DpoDatasetBuilder`, the method `BuildAsync(DpoBuildRequest req)`:
  1. Request the rows through the repository: `GetDpoRowsAsync(req.QueryParams)`. `QueryParams` carry `RequestingTenantId`/`IsMasterContext` (RLS, ST-7): for the Global dataset, the master context (cross-tenant); for the Personal dataset of a tenant, only its `tenant_id`. A non-master request does not receive rows of a foreign tenant.
  2. Group by `source_design_id`.
  3. For every group with `count >= 2` build the pairs **separately for every unit** (canonical field `unit ∈ {critic, improver}`; below, `unitTarget` is an outdated alias of the same field), because CriticUnit and ImproverUnit have different trainable states and a different target signal (§1 #1: the memory of the Critic = "vector of features → {accuracy, defects}"; §1 #2: the memory of the Improver = "context of the defect → fix-edit"):
     a. `chosen` is **the variant marked by visual/eval-evidence as accepted/the best in quality** (Teacher `ComparisonEvidence`/`teacher_labels`) and NOT the row with the maximum `usefulness_score`. The label chosen is set by the evidence/`NegativeQualityValidator`, not by a meta-ranking score (the invariant of label authority, see §1 algorithm 4 and Gate B below); `usefulness_score` is used only as a ranking of the priority of display at the review (ST-9), not as a selector of a side of the pair.
     b. `rejected` is **a high-quality near-miss** and NOT the row with the minimum `usefulness_score`. The selection is made by `DominantErrorClassifier` (exactly one dominating defect per pair) together with `NegativeQualityValidator`: rejected = a candidate close to chosen with one dominating defect and a high `usefulness_score` as the training signal. Trivially broken/garbage negatives, multi-error, identical chosen/rejected, label-leakage are sent to `quarantine` (NOT to rejected). The row with the minimum `usefulness_score` is, as a rule, precisely a trivially broken negative → quarantine and not rejected (aligned with §1 #3 "prioritize near-miss" and the strengthening of ST-8 NegativeQualityValidator/DominantErrorClassifier).
     c. Branch `unitTarget = critic`: the pair is built by the target signal of the evaluation: `chosen`/`rejected` differ by {accuracy, defects} (what the critic had to evaluate higher/lower).
     d. Branch `unitTarget = improver`: the pair is built by the target signal of the correction: `chosen`/`rejected` differ by {context of the defect → fix-edit} (which edit of html/css removes the dominating defect and which does not).
     e. Compute `teaching_point` (canonical field of §4; the former `reason`): one sentence, why chosen is preferable to rejected (the dominating defect/gap).
     f. Check: `chosen_path != rejected_path`, there is no match by `candidate_index`.
  4. **Snapshot fixation (reproducible export):** fix `dbSnapshotId` and `sourceQueryHash` at the moment of reading; if in the course of the build the snapshot shifted (a new row/migration) → return `SOURCE_SNAPSHOT_CHANGED`, do not publish the export.
  5. **Deterministic sorting BEFORE the split:** sort all pairs by a fixed set of keys (`unit`, `pair_family`, `sourceHash`, `id`). Split the groups into train/held-out **source-disjoint** (see the step criterion below) using `req.deterministicSeed` (not random/time): the held-out sources do not get into train. The same snapshot+seed → the same order and the same split.
  6. Serialize into JSONL by the **canonical vector of the guide §4** (the single source of truth) in a deterministic order. Every row: `{ id, unit (critic|improver), unit_internal_state_snapshot, source_design_snapshot, candidate_result, teacher_labels, chosen, rejected, teaching_point, pair_family, curriculum_tier, validation_outcome, usefulness_score, sourceHash, renderHash, diffHash, checkpointRef, modelUnitIds }`. Mandatory and non-empty: `unit` (so that the pair trains the needed KNN memory), `unit_internal_state_snapshot` (the internal part of the machine, the core of the DPO vector; only the allowlist of §10, without private fields), `source_design_snapshot` (a normalized snapshot of tree/tokens/constraints, NOT a bare ref), `candidate_result`.
  7. **Write `DpoExportRun` + `dpo_export_manifest.json`** (`DpoExportManifestWriter`): compute `jsonlSha256`/`heldOutSha256`, fill `exportId`/`dbSnapshotId`/`dbSchemaVersion`/`dpoJsonlSchemaVersion`/`deterministicSeed`/`splitPolicy`/counts, then `manifestSha256` (self-check). The manifest connects the export with the version of the DB schema (ST-7 `SchemaCompatibilityMatrix`).
  8. Return `OperationResult<DpoBuildResult>.Ok(result)` with metrics (including `critic_pair_count`, `improver_pair_count`, `exportId`, `manifestHash`).

  **Criterion of the train/held-out split (step 4, reconciliation of 80/20 ↔ the floor 50+50):** the unique `source_design_id` are split into train/held-out in the proportion 80/20, BUT the absolute floor holds with priority: ≥50 pairs in train and ≥50 in held-out for every `unitTarget`, the sources of train and held-out are strictly disjoint. If there are few data (the 80/20 split does not give ≥50 in held-out) → do not crash with an error: return `DATASET_TOO_SMALL` (warning), do not publish the JSONL as ready for training. That is, 80/20 is the proportion at a sufficient volume, and 50+50 is the hard lower threshold of readiness; they do not conflict, because at a shortage of data an explicit warning path fires and not a silent violation of the threshold.

- **Sample code (→ §3)** **[NEW CODE, there is no sample in the repo; target file]** (the line numbers are approximate positions in the future file, not a quote of existing code)
  `LocalTraining/DpoDatasetBuilder.cs` (≈ line 55): grouping, per-unit branches (critic/improver) and the selection of chosen + near-miss rejected (DominantErrorClassifier + NegativeQualityValidator)
  `LocalTraining/DpoDatasetBuilder.cs` (≈ line 101): the source-disjoint split of train/held-out with the floor ≥50+50 for every unitTarget

- **Gate B**
  The schema of every row corresponds to the **canonical vector of the guide §4** (the single source of truth). Every pair in the JSONL has non-empty `unit` (critic|improver), `unit_internal_state_snapshot`, `source_design_snapshot`, `candidate_result`, `chosen`, `rejected`, `teaching_point`. **(a) A non-empty `unit_internal_state_snapshot`** (the internal part of the machine) is present in EVERY pair. **(b) Anti-leakage of `unit_internal_state_snapshot`**: a `jq` check that the snapshot does NOT contain the private fields forbidden by §10 (names/identifiers of the user/project/session, local paths and file names, `candidate_index`, exact prompt, raw `.fig`/`.canva` filenames, subscription tier): it contains only allowlist fields. **(c)** `source_design_snapshot` is a normalized snapshot (`tree`/`tokens`/`constraints`/`diff_refs`) and NOT a bare `source_ref`. Pairs for BOTH units are present: `critic_pair_count > 0` AND `improver_pair_count > 0`. Rejected is a high-quality near-miss (one dominating defect), garbage/trivially broken/multi-error ones are absent in rejected (they went to `quarantine`). **The invariant of label authority (checkable):** `chosen`/`rejected` are taken from the evidence/`NegativeQualityValidator` (Teacher `ComparisonEvidence`/`teacher_labels`) and NOT from the max/min `usefulness_score`. Check: in a group where the row with the maximum `usefulness_score` ≠ the evidence-accepted row, the published `chosen` matches the evidence-accepted row and NOT the row of the maximum `usefulness_score` (symmetrically, rejected is an evidence-backed near-miss, not the row of the minimum `usefulness_score`). `jq` check (a command-line JSON processor): not a single pair has matching `candidate_index` (this field must not be in the snapshot at all, see item "b"). **(d) Source-disjoint through the hash:** not a single `sourceHash` from held-out occurs in train (the operationalization of source-disjoint through SHA-256, it strengthens the check by `source_design_snapshot.id`); the held-out `source_design_id` also do not intersect with train. **(e) The connection with the trained state:** every pair carries non-empty `checkpointRef` and `modelUnitIds`. The absolute floor of readiness: ≥50 pairs in train and ≥50 in held-out for every `unit`; at a shortage of data the builder returns `DATASET_TOO_SMALL` (warning) and does not publish the JSONL as ready: 80/20 and the floor 50+50 do not conflict (80/20 is the proportion when there is enough, 50+50 is the hard threshold of readiness). **(f) Reproducible export:** `dpo_export_manifest.json` is present with non-empty `jsonlSha256`/`heldOutSha256`/`manifestSha256`/`sourceDbSnapshotId`/`deterministicSeed`/counts. **Repeated-build invariant:** a repeated build on the same `dbSnapshotId` with the same `deterministicSeed` gives a **byte-identical** train JSONL + held-out JSONL + manifest (all three SHA-256 match). **`SOURCE_SNAPSHOT_CHANGED`:** at a drift of the snapshot of the DB during the build the export is not published.

- **Tests**
  - Unit: `DpoDatasetBuilderTests`: a mock of the repository, check of the group logic, source-disjoint, per-unit branches (critic/improver)
  - Unit: per-unit pairs: for a mixed group the builder gives both a critic pair and an improver pair with the correct `unit`
  - Unit: **non-empty `unit_internal_state_snapshot`**: every built pair carries a non-empty snapshot of the internal state of the leg/unit (the core of the DPO vector of the guide §4); a pair without a snapshot → is not published/`quarantine`
  - Unit: **anti-leakage of `unit_internal_state_snapshot`**: the snapshot does NOT contain the private fields forbidden by §10 (names/identifiers of the user/project/session, local paths, `candidate_index`, exact prompt, raw `.fig`/`.canva` filenames, subscription tier); only allowlist fields are present
  - Unit: **`source_design_snapshot` is normalized**: it contains `tree`/`tokens`/`constraints`/`diff_refs` and not a bare `source_ref` pointer
  - Unit: near-miss selection of rejected: `DominantErrorClassifier` + `NegativeQualityValidator`: rejected = the candidate with one dominating defect and a high usefulness; the most broken one (min. usefulness) → `quarantine`, NOT rejected
  - Unit (`DpoJsonlSchemaTests`, improvement from codex #2): `pair_family`/`negativeReasonTaxonomy` is a CLOSED enum; a row with a known value (`spacing`/`accessibility_contrast`/`platform_normalization_mismatch`/`semantic_layout_hierarchy`/…) is valid; a row with an UNKNOWN taxonomy value (free text outside the enum) → the schema rejects it (the row is not published); `trivial_broken`/`multi_error`/`leakage_shortcut` → `validation_outcome=quarantine`, not rejected
  - Unit (`DpoLabelSourceNotUsefulnessTests`): **the source of the labels is evidence, not usefulness.** A group where the row with the maximum `usefulness_score` ≠ the evidence-accepted row (Teacher `ComparisonEvidence`/`teacher_labels`): the builder takes `chosen` by evidence (= the evidence-accepted row) and NOT the row of the maximum `usefulness_score`; symmetrically, `rejected` = an evidence-backed near-miss and not the row of the minimum `usefulness_score`. It closes the risk of a hidden deterministic shortcut (a meta-ranking score as the authority of the label)
  - Unit: **provenance connection**: every pair carries non-empty `sourceHash`/`renderHash`/`diffHash`, `checkpointRef`, `modelUnitIds` (the connection with the trained state)
  - Integration: a real test database, the full cycle build → JSONL, a check of the files
  - Negative: a group with one row → is skipped without an error; `candidate_index` leakage → the pair is marked `quarantine`; a multi-error candidate → `quarantine`, not rejected
  - Negative (small set): the data are below the threshold → `DATASET_TOO_SMALL` (warning), the JSONL is not published as ready (80/20 does not violate the floor 50+50)
  - Negative (tenant-isolation): the Personal build of tenant A (`IsMasterContext = false`) does not include a single row of tenant B; a cross-tenant Global build requires the master context (under an ordinary tenant context cross-tenant rows are not available, RLS ST-7)
  - `DpoExportReproducibilityTests`: two builds on one `dbSnapshotId` with one `deterministicSeed` → byte-identical train+held-out JSONL (the content matches byte by byte)
  - `DpoExportManifestHashTests`: `dpo_export_manifest.json` contains the correct `jsonlSha256`/`heldOutSha256` (they match the real files) and the self-check `manifestSha256`
  - `DpoDeterministicSplitSeedTests`: one and the same seed → one and the same train/held-out split and one and the same order of the rows; another seed → another split (but always source-disjoint)
  - `DpoSourceSnapshotChangedTests`: a drift of the snapshot of the DB (an insertion of a row) during the build → `SOURCE_SNAPSHOT_CHANGED`, the export is not published
  - Honest-untrained scaffold: with an empty DB it returns `DATASET_EMPTY`, does not save the JSONL/manifest
  - Trained-acceptance: after the accumulation of ≥100 rows in the DB the JSONL is formed, the metrics are `critic_pair_count >= 50` AND `improver_pair_count >= 50` in train, `held_out_count >= 50` for every `unit`, `leakage_count = 0`. `leakage_count` covers: a match of `candidate_index` (which must not be in the snapshot), **AND a collision of `sourceHash`/`renderHash` between train and held-out** (source-disjoint through the hash)

---

### Completion Gate of Phase 8 (Building of the DPO)

> Exit conditions of Phase 8 (sub-Phase 8.1 ST-8). All rows green → `phases_done += 1`, `done_phases += [Phase 8]`, transition to Phase 9.

- **8-G1 (canonical per-unit vector §4 + closed taxonomy enum):** every JSONL pair has non-empty `unit`(critic|improver)/`unit_internal_state_snapshot`/`source_design_snapshot`/`candidate_result`/`chosen`/`rejected`/`teaching_point`; pairs for BOTH units are present (`critic_pair_count>0` AND `improver_pair_count>0`). **The closed `pair_family`/`negativeReasonTaxonomy` enum (improvement from codex #2):** `DpoJsonlSchemaTests` rejects any taxonomy value outside the closed list (`spacing|color|typography|overflow_responsive|missing_element|z_order_layering|asset_image_mismatch|semantic_layout_hierarchy|accessibility_contrast|platform_normalization_mismatch|trivial_broken|multi_error|leakage_shortcut`); `trivial_broken`/`multi_error`/`leakage_shortcut` → `validation_outcome=quarantine`, not rejected.
- **8-G2 (anti-leakage of the snapshot, the exact forbidden set as a jq assert):** `unit_internal_state_snapshot` contains only the allowlist fields of §10 (no names/paths/`candidate_index`/exact prompt/raw `.fig`/`.canva` filenames/subscription tier); `source_design_snapshot` is a normalized snapshot (tree/tokens/constraints/diff_refs), NOT a bare `source_ref`. **The exact forbidden-field set (a jq assert in the gate and not in prose):** for every row of the JSONL `jq` checks the ABSENCE of the forbidden keys in `unit_internal_state_snapshot` and in the root of the pair: forbidden are exactly `candidate_index`, any `*_path`/`path`, `source_ref`, `exact_prompt`/`prompt`, raw `.fig`/`.canva` filename (`*.fig`/`*.canva`), `tenant_id`, `subscription_tier`/`tier`, `user_id`/any PII identifier. The assert: `jq -e '.. | objects | (has("candidate_index") or has("source_ref") or has("prompt") or has("exact_prompt") or has("tenant_id") or has("subscription_tier") or has("user_id")) | not'` for every row → true for ALL rows; a single match = HARD FAIL of ST-8 (the row is not published/quarantine). Anti-example (pinned in §3 Block B): the codex `DpoPair { chosen, rejected, reason, source_ref, ... }` keeps `source_ref` and in `Addendum DesignDpoRow` still carries `prompt`: our jq assert rejects both fields; in a merge of the codex text `source_ref`/`prompt` are NOT returned.
- **8-G3 (label authority = evidence, not usefulness):** `chosen`/`rejected` are taken from the Teacher `ComparisonEvidence`/`teacher_labels` (evidence-accepted + evidence-backed near-miss through `DominantErrorClassifier`+`NegativeQualityValidator`) and NOT from the max/min `usefulness_score`; garbage/multi-error → quarantine, not rejected.
- **8-G4 (source-disjoint + floor of readiness):** not a single `sourceHash` from held-out occurs in train (and `source_design_id` are disjoint); ≥50 train + ≥50 held-out for every `unit`; at a shortage → `DATASET_TOO_SMALL` (warning, the JSONL is not published); 80/20 is the proportion when there is enough, 50+50 is the hard threshold (they do not conflict).
- **8-G5 (reproducible export, G-25):** `dpo_export_manifest.json` with `jsonlSha256`/`heldOutSha256`/`manifestSha256`/`sourceDbSnapshotId`/`deterministicSeed`/counts; a repeated build on the same `dbSnapshotId`+`deterministicSeed` → byte-identical train+held-out JSONL+manifest; a drift of the snapshot during the build → `SOURCE_SNAPSHOT_CHANGED`, the export is not published.
- **8-G6 (tenant-isolation at the source, the RLS predicate is checkable against SQL):** the Personal build of tenant A (`IsMasterContext=false`) does not include rows of B; a cross-tenant Global build goes only under the master context (RLS of Phase 7). **DB-level negative (explicit test, strengthening):** `DpoSourceTenantRlsCrossReadDeniedTests`: the Personal build of tenant A that EXPLICITLY requests rows of tenant B (`RequestingTenantId="A"`, `IsMasterContext=false`, the filter tries to include `tenant_id="B"`) returns EXACTLY 0 rows of tenant B (the RLS predicate ignores the requested foreign `tenant_id` and does not trust it). **The RLS predicate is pinned in the signature of the SP (checkable against SQL, not only in prose):** `usp_GetDpoRows(@RequestingTenantId, @IsMasterContext, @FromDate, @Verdict)` carries `WHERE (@IsMasterContext = 1 OR tenant_id = @RequestingTenantId)`: at `@IsMasterContext=0` a row of a foreign tenant is structurally unreachable even when it is requested; the master path (`@IsMasterContext=1`) is the only cross-tenant one. The test compares the actual predicate of the SP with this condition (and not only the behaviour). Anti-example (the codex `usp_GetDpoRows` filters only by "tenant, date, verdict" without `@RequestingTenantId`/`@IsMasterContext`): an ordinary tenant context there can read foreign raw `ConversionResults` for the Global aggregation: precisely this is forbidden by our predicate; in a merge of the codex text the predicate is NOT weakened.
- **8-G7 (data-stage two passes):** honest = an empty DB → `DATASET_EMPTY` (the JSONL is not saved); acceptance = ≥100 rows → `critic_pair_count`/`improver_pair_count ≥ 50`, `held_out_count ≥ 50`, `leakage_count=0` (incl. hash collisions sourceHash/renderHash).
- **8-G8 (docs-sync, G-20):** `docs/COMPONENT-INTERFACES.md` (`IDpoDatasetBuilder` + reproducible export) + `docs/SUBPROJECT-MAP.md` (LocalTraining) + `docs/HOW-TO-USE-SKILLS.md` (3 guides dcm-* index+activation) are updated in the slice.

---

## Phase 9: Panel of the architect (sub-Phase 9.1 ST-9)

> **Phase 9** gives the architect a local Desktop/Local panel for the review of DPO pairs BEFORE the training (sub-Phase 9.1, ST-9; R-09): viewing of chosen/rejected with `usefulness_score`, comparison images, taxonomy/evidence-health badges and filters; the decision (accept/reject/quarantine/needs_more_evidence) is written back into the DB (`ReviewDecisionRows`, Phase 7) and into jsonl; only `accept` pairs go into the final set. The UI is local (NOT tenant-runtime), responsive/a11y are mandatory. It rests on Phase 8 (dataset+manifest). The anchor `ST-9` is kept as a stable name of the sub-Phase.

### Phase 9 · sub-Phase 9.1 · ST-9: the DPO usefulness panel for the architect (R-09; layer: a local UI, NOT the xiigen tenant)

> The sub-steps of this sub-Phase are numbered 9.1.K. The anchor `ST-9` is kept. The UI is a local Desktop/Local (not tenant-runtime); responsive/a11y are mandatory.

- **What we do**
  The local training project shows the architect the DPO pairs with the metric `usefulness_score` before the training starts. The architect looks through every pair, sees the chosen/rejected variant and the reason, then marks: accept, reject, quarantine or **`needs_more_evidence`** (improvement from codex). Strengthened (from codex): prioritization (`DpoReviewPrioritySorter`), **taxonomy badge** (`negativeReasonTaxonomy`), **evidence-health badge** (`EvidenceHealthBadge`: whether the artifacts of the pair are intact by ArtifactRef ST-7), filters by `decision`/`taxonomy`/`usefulness`/`evidence-health`/`artifact-status`, comparison images (original/expected/actual/diff), and the writing of the decision of the architect **back into the DB** (`ReviewDecisionRows`, ST-7) and not only into the local jsonl. Only accepted pairs get into the final training set. The interface is a Desktop/Local UI of the repository, without external dependencies.

- **What happens (data flow)**
  The architect starts the local UI → `DpoPairReviewViewModel` loads the pairs from `dpo_train.jsonl` → `DpoReviewPrioritySorter` prioritizes; for every pair it shows: comparison images (original/expected/actual/diff), chosen HTML, rejected HTML, `usefulness_score`, `teaching_point`, **taxonomy badge** and **evidence-health badge** → filters (`decision`/`taxonomy`/`usefulness`/`evidence-health`/`artifact-status`) → the architect presses Accept/Reject/Quarantine/NeedsMoreEvidence → `ReviewDecisionWriter` writes `approvalRef`/`reviewer`/`decision` back into `ReviewDecisionRows` (ST-7 DB) AND into `review_results.jsonl` → `DpoDatasetFilter` excludes rejected/quarantine/needs_more_evidence from the final set before the training.

- **Files (create/change)**
  - `LocalTraining/UI/DpoPairReviewViewModel.cs`: the View Model
  - `LocalTraining/UI/DpoPairReviewView.cs`: the view (comparison images, taxonomy/evidence-health badges, filters)
  - `LocalTraining/UI/DpoReviewPrioritySorter.cs`: prioritization of the pairs for the review
  - `LocalTraining/UI/EvidenceHealthBadge.cs`: the badge of the integrity of the artifacts of the pair (by ArtifactRef ST-7: active/hash_mismatch/quarantined/expired)
  - `LocalTraining/UI/DpoPairReviewResult.cs`: the result of the decision of the architect (`decision ∈ {accept, reject, quarantine, needs_more_evidence}`; carries `exportId`/`sourceDbSnapshotId`/`evidenceRefs`/`negativeReasonTaxonomy`/`evidenceHealth`/`artifactStatus`: an anti-stale binding of the decision to the fresh export snapshot, improvement from codex)
  - `LocalTraining/UI/ReviewDecisionWriter.cs`: the writing of `approvalRef`/`reviewer`/`decision` back into `ReviewDecisionRows` (ST-7 DB)
  - `LocalTraining/Filters/DpoDatasetFilter.cs`: the filter of the final set

- **Documentation (the same slice: documentation-follows-code; skill `documentation-sync-SKILL`):** this ST adds a new local Desktop/Local UI (the panel of the architect) and a filter, therefore these are updated in the same slice:
  - `docs/projects/PROJECT-DOCUMENTATION-INDEX.md` + the corresponding `docs/projects/*` document of the panel (Maintenance Map: "New dashboard, desktop UI, or API lab project added"): a human-readable description of the panel, the boundaries of the evidence (local UI ≠ tenant-runtime);
  - `docs/SUBPROJECT-MAP.md`: the status column of `LocalTraining` (UI panel of the DPO + DpoDatasetFilter + taxonomy/evidence-health badges + filters + `ReviewDecisionWriter`→`ReviewDecisionRows` ST-7 + comparison images are added).
  Gate (see G-20): a new local UI project → the docs/projects index + SUBPROJECT-MAP are updated in the same slice. The work order of the executor of ST-9 must carry the loaded skill `documentation-sync-SKILL`.

- **UML/diagram (Check 18):** `DCM-MMD-04` (DPO/training lifecycle: the node `ReviewPanel` between `DpoExportRun(manifest)` and `TrainingRunner`) + `DCM-UML-00` (§0 classes: `DpoPairReviewViewModel`/`DpoReviewPrioritySorter`/`EvidenceHealthBadge`/`ReviewDecisionWriter`/`DpoDatasetFilter`). See §0.1 Diagram Index; the governing rule is the centralized Check 18.
- **Code refs / discovery gate (Check 18):** `[NEW CODE, there is no sample in the repo; target files]`: `LocalTraining/UI/DpoPairReviewViewModel.cs` (≈ :28 loading/sorting of the pairs), `LocalTraining/Filters/DpoDatasetFilter.cs` (≈ :44 filtering by the decision of the architect) are approximate positions of the future file, not a quote. The decision of the architect is written back into `ReviewDecisionRows` (ST-7 DB). This ST does not touch platform/flows paths (a local Desktop/Local UI, not tenant-runtime): there are no `UNKNOWN_UNTIL_DISCOVERY` dependencies.

- **Algorithm (→ §1)**
  The class `DpoPairReviewViewModel`, the method `LoadAsync()`:
  1. Read `dpo_train.jsonl`, deserialise the list `DpoPair`.
  2. Sort by descending `usefulness_score`.
  3. Set `CurrentIndex = 0`, `TotalCount = list.Count`.
  The method `ReviewCurrentPair(ReviewDecision decision)` (`decision ∈ {accept, reject, quarantine, needs_more_evidence}`):
  1. Write `DpoPairReviewResult { pair_id, decision, reviewer, approvalRef, timestamp, exportId, sourceDbSnapshotId, evidenceRefs, negativeReasonTaxonomy, evidenceHealth, artifactStatus }` into `review_results.jsonl`. The fields `exportId`/`sourceDbSnapshotId` are taken from the current `dpo_export_manifest.json` (ST-8) at the moment of the decision: this binds the approval of the architect to a concrete snapshot of the export (anti-stale approval at the level of the review, improvement from codex).
  2. `ReviewDecisionWriter` writes `approvalRef`/`reviewer`/`decision` back into `ReviewDecisionRows` (ST-7 DB): the decision of the architect is recorded in the DB and not only in the local jsonl.
  3. Go over to the next pair.
  The class `DpoDatasetFilter`, the method `FilterAsync()`:
  1. Read `dpo_train.jsonl`, `review_results.jsonl` and the current `dpo_export_manifest.json` (ST-8).
  2. Exclude the pairs with `decision = reject | quarantine | needs_more_evidence`.
  3. **Anti-stale snapshot gate (improvement from codex):** for every `accept` pair check that `DpoPairReviewResult.exportId`/`sourceDbSnapshotId` match `exportId`/`sourceDbSnapshotId` of the current `dpo_export_manifest.json`; at a desynchronization (the approval was made against an old export) the pair is NOT accepted into the set: `accepted_against_stale_export`. Additionally cut off the pairs with a non-empty `negativeReasonTaxonomy` outside the permitted taxonomy, `evidenceHealth` ∈ {`hash_mismatch`, `quarantined`, `expired`} (unhealthy evidence) or a `artifactStatus` unfit for training (non-training-eligible artifact), and the pairs without a valid `approvalRef`/`reviewer`/`timestamp`/a non-empty `reason`.
  4. Return `OperationResult<IReadOnlyList<DpoPair>>.Ok(accepted)`.
  *(This check of the freshness of the APPROVAL at the level of the review complements but does not duplicate ST-10 step 1b `DpoExportReproducibilityGate`: step 1b checks the integrity of the dataset (SHA-256 JSONL↔manifest), and this gate binds the decision of the architect to the snapshot of the export against which it was taken.)*

- **Sample code (→ §3)** **[NEW CODE, there is no sample in the repo; target file]** (the line numbers are approximate positions in the future file, not a quote of existing code)
  `LocalTraining/UI/DpoPairReviewViewModel.cs` (≈ line 28): loading and sorting of the pairs
  `LocalTraining/Filters/DpoDatasetFilter.cs` (≈ line 44): filtering by the decision of the architect

- **Gate B**
  The architect sees all pairs with the fields `usefulness_score`, `teaching_point`, chosen/rejected HTML, comparison images (original/expected/actual/diff), taxonomy badge and evidence-health badge by ArtifactRef ST-7; the filters `decision`/`taxonomy`/`usefulness`/`evidence-health`/`artifact-status` work without showing internal ids on the primary path. After the labelling `review_results.jsonl` contains a decision for every pair, and `ReviewDecisionRows` (ST-7 DB) contains the same `approvalRef`/`reviewer`/`decision`. `DpoDatasetFilter` returns only the pairs with `decision = accept`; `reject`, `quarantine` and `needs_more_evidence` do not get into `TrainBatchAsync`.

- **Tests**
  - Unit: `DpoPairReviewViewModelTests`: loading, sorting (`DpoReviewPrioritySorter`), transition between the pairs, filters (decision/taxonomy/usefulness/evidence-health/artifact-status)
  - Unit: `DpoDatasetFilterTests`: correct exclusion of reject/quarantine/needs_more_evidence; cutting off of unhealthy evidence (`hash_mismatch`/`quarantined`/`expired`) and of a non-training-eligible artifact
  - Unit: `ReviewDecisionSnapshotConsistencyTests` (improvement from codex): an `accept` decision whose `exportId`/`sourceDbSnapshotId` does NOT match the current `dpo_export_manifest.json` is rejected by the filter (`accepted_against_stale_export`) and does not get into the training set; when the snapshot matches, it passes. It closes the transfer of an old approval of the architect to a new export.
  - Unit: `ReviewDecisionWriterTests`: `approvalRef`/`reviewer`/`decision` are written into `ReviewDecisionRows` (ST-7 DB), not only into the jsonl
  - Unit: `EvidenceHealthBadge`: for a pair with a `hash_mismatch`/`quarantined` ArtifactRef (ST-7) the badge shows a degradation, not "healthy"
  - Integration: the full cycle load → review → filter → final JSONL; the decision is also visible in `ReviewDecisionRows`
  - `DpoPairReviewVisualEvidenceTests`: the panel shows comparison images (original/expected/actual/diff); with a broken image there is a broken-image fallback, not an empty place/a crash
  - `TrainingDashboardResponsiveAccessibilityTests`: the panel is correct at mobile/tablet/desktop; accessible names; keyboard focus/tab-order (merged with the UX-automation below: my injection block ui-testing/ui-quality-standard is kept)
  - Negative: an empty JSONL → the UI shows "no pairs", does not crash
  - UX-automation (performed under the loaded skill `ui-testing-SKILL` + `ui-quality-standard-SKILL` and the injection block SK-QA from `skill-injection-SKILL`, see the block "Skills and guides"; the loaded skills/injection blocks must be stated in the work order of the executor by OP-55/FC-26):
    - labels: all labels of the buttons (Accept/Reject/Quarantine/NeedsMoreEvidence) are human-readable in Russian and English; the field `usefulness_score` has a tooltip with an explanation; the help text explains the criteria accept/reject/needs_more_evidence without technical jargon
    - accessibility (accessible names): every interactive element of the panel (buttons Accept/Reject/Quarantine/NeedsMoreEvidence, field `usefulness_score`, navigation between the pairs) has an accessible name (screen-reader name); the tab-order and the full keyboard accessibility are checked (the focus is reachable and works without a mouse)
    - layout/bounds: with a typical and a borderline pair (a long `reason`, a large chosen/rejected HTML preview) the elements of the panel are not cut off and stay within the visible bounds of the window
    - a safe raw/debug affordance: internal identifiers (`pair_id`, file paths) are not displayed on the primary path by default; the secondary diagnostic surface with `pair_id`/paths is available only through an explicitly labelled action (for example, "Show technical details"), is marked as a debugging one, and these ids/paths do not leak onto the main screen
  - Honest-untrained scaffold (before the first accumulation of data): the UI shows "The data for labeling have not been collected yet", does not show empty rows

---

### Completion Gate of Phase 9 (Panel of the architect)

> Exit conditions of Phase 9 (sub-Phase 9.1 ST-9). All rows green → `phases_done += 1`, `done_phases += [Phase 9]`, transition to Phase 10.

- **9-G1 (display of the DPO + evidence):** the architect sees every pair with `usefulness_score`/`teaching_point`/chosen-rejected HTML/comparison images (original/expected/actual/diff)/taxonomy badge/evidence-health badge; the filters `decision`/`taxonomy`/`usefulness`/`evidence-health`/`artifact-status` work; internal ids are not on the primary path.
- **9-G2 (decision → DB + filter):** Accept/Reject/Quarantine/NeedsMoreEvidence are written by `ReviewDecisionWriter` into `ReviewDecisionRows` (the DB of Phase 7) AND into `review_results.jsonl`; `DpoDatasetFilter` lets only `decision=accept` through; `reject`/`quarantine`/`needs_more_evidence` do not go into `TrainBatchAsync`.
- **9-G3 (anti-stale approval):** an `accept` pair with `exportId`/`sourceDbSnapshotId` that do not match the current `dpo_export_manifest.json` is rejected by the filter (`accepted_against_stale_export`); unhealthy evidence (`hash_mismatch`/`quarantined`/`expired`) and a non-training-eligible artifact are cut off.
- **9-G4 (responsive/a11y, Rule 3):** the panel is correct at mobile/tablet/desktop; accessible names on all interactive elements; tab-order/keyboard; layout/bounds are not cut off on borderline pairs; comparison images with a broken-image fallback (not a crash); a safe raw/debug affordance (ids/paths only through the explicit "technical details").
- **9-G5 (honest scaffold):** before the accumulation of data → "The data for labeling have not been collected yet", without empty rows/a crash.
- **9-G6 (docs-sync, G-20):** `docs/projects/PROJECT-DOCUMENTATION-INDEX.md` + docs/projects/* (the new local UI) + `docs/SUBPROJECT-MAP.md` (LocalTraining UI) are updated in the slice.

---

## Phase 10: Training + lifecycle (sub-Phase 10.1 ST-10)

> **Phase 10** implements the full training cycle `ILearningMachine<DesignConversionDomain>` in the core (sub-Phase 10.1, ST-10; R-10, R-19): `TrainBatchAsync` through the Pair (both legs Personal+Global), save/load/export/import of the checkpoint, ablation + fresh-load + continue-training BEFORE the promotion, a consumption-side reproducibility gate, the promotion of the weights through `25.ModelServer` (`IModelRepository.UploadAsync`, A-LM-07) and an audit trail visible to the architect. A trainable ST (double gate `PASS_AS_HONEST_UNTRAINED_SCAFFOLD` + `PASS_AS_TRAINED_FEATURE`). It rests on Phases 8–9 (dataset+review). The anchor `ST-10` is kept as a stable name of the sub-Phase.

### Phase 10 · sub-Phase 10.1 · ST-10: training + lifecycle (R-10, R-19; layer: the core)

> The sub-steps of this sub-Phase are numbered 10.1.K. The anchor `ST-10` is kept. A trainable ST (double gate); both legs (Personal+Global) are trained on DPO through the Pair dispatcher.

- **What we do**
  We implement the full training cycle `ILearningMachine<DesignConversionDomain>`: `TrainBatchAsync` on the pairs (Personal + Global), saving/loading of the checkpoint, export/import, promotion of the weights through `IModelRepository.UploadAsync` on `25.ModelServer` (decision A-LM-07), continue-training from the loaded checkpoint. The measurement is by `dcm-measurement`: `accuracy_delta`, `exact_percent`, `held_out_score`.

- **What happens (data flow)**
  `TrainingRunner.RunAsync(TrainRequest req)` → `DpoDatasetFilter.FilterAsync()` (only `accept`; `reject`/`quarantine`/`needs_more_evidence` are excluded before the training) → `ILearningMachine.TrainBatchAsync(batch)` → update of the weights of the units → saving of `checkpoint.bin` → measurement on held-out → `AblationRunner.RunNoShortcutEval(heldOutWithoutSourceIds)` → `LifecycleProbeRunner.FreshLoadProbeAsync`+`ContinueTrainingProbeAsync` (BEFORE the promotion) → `TrainingDecisionGate.Decide` → `PromotionGate.PromoteOrRollbackAsync` (only at `PromoteCandidate` → `IModelRepository.UploadAsync(manifest, checkpoint)` on `25.ModelServer` + update of the locator; otherwise rollback/quarantine/continue without a publication) → `RunnerReport` with the metrics and the outcome `decision`.

- **Files (create/change)**
  - `00.Core/LearningMachineContracts.cs`: make sure that `TrainBatchAsync` exists only on `ILearningMachine`/`ILearningMachinePair` (A-LM-02)
  - `NN.DesignConversionDomain/DesignConversionLearningMachinePair.cs`: `TrainBatchAsync(TrainingBatch, TrainingDispatchPolicy)`: the owner of the training orchestration; dispatches the batch to the legs (Personal/Global/Both) and writes `TrainingDispatchReport`; the runner calls PRECISELY the pair, not Global directly (§1 algorithm 5b)
  - `NN.DesignConversionDomain/Training/TrainingDispatchPolicy.cs`: `Route(DesignDpoPair) → TrainingLegTarget {Personal, Global, Both}` + `BuildReport() → TrainingDispatchReport{personalRows, globalRows, bothRows, quarantinedRows}`; tenant-scoped → Personal, anonymized accepted (after `PrivacyRedactionValidator`/G-21) → Global; a deterministic routing, NOT a trainable decider
  - `LocalTraining/TrainingRunner.cs`: the orchestrator of the training
  - `LocalTraining/Checkpoints/CheckpointManager.cs`: save/load/export/import of the checkpoint
  - `LocalTraining/Manifests/DcmModelManifest.cs`: the manifest of the model
  - `LocalTraining/Registration/DcmModelRepositoryRegistration.cs`: a thin wrapper (Fabric First, Rule 2): injection of the existing `25.ModelServer/Local/LocalModelRepository` (implements `IModelRepository.UploadAsync`, see §3 Block C). We do NOT create a new implementation of `UploadAsync`; the promotion of the weights goes only through `25.ModelServer` (A-LM-07, R-16)
  - `LocalTraining/Reports/RunnerReport.cs`: the report with the metrics (carries the selected outcome `TrainingDecision`, speed/throughput, per-unit Critic/Improver metrics, `approval_authority_ok`, and the full audit trail, see below)
  - `LocalTraining/Reports/TrainingAuditTrail.cs`: **the record of the audit trail of the promotion decision that is visible to the architect (improvement from codex, round 16):** `record TrainingAuditTrail { approvedBy, approvalSourceKind, modelVersion, modelChecksum, cost, stopReason, datasetExportRef, uploadTarget, rollbackLocator, rollbackPlanRef, quarantineVisibilityRef }`: who approved (reviewer/user approval ref), the kind of the source of the approval, the version and the checksum of the model, the cost of the run, the stop reason, a reference to the export of the dataset, the upload target, the rollback locator, a reference to the rollback plan, a reference to the visibility of the quarantine. It is carried inside `RunnerReport`/`RetrainResult` so that the architect on the metrics screen sees the full picture of the promotion decision before the approval.
  - `LocalTraining/Reports/TrainingMetrics.cs`: the record of the training metrics: `{ training_duration_ms, pairs_per_second, critic_metrics{precision,recall,defect_label_accuracy,accuracy_delta}, improver_metrics{acceptance_rate,improvement_delta,reward_margin_by_unit} }` (UNKNOWN/NaN/null are forbidden for promote)
  - `LocalTraining/Gates/TrainingApprovalAuthorityGate.cs`: `Validate(approvalRef)`: accepts only current-session user/architect/work-order refs; quoted old text / stale approval → rejected
  - `LocalTraining/Validation/DpoExportReproducibilityGate.cs`: **consumption-side reproducibility re-verification (improvement from codex, round 13):** `Verify(DpoExportRun selectedRun, trainJsonlPath, heldOutJsonlPath, manifestPath)`: loads `dpo_export_manifest.json` of the selected run of ST-8 (`DpoExportRun`), compares `jsonlSha256`/`heldOutSha256`/`manifestSha256` anew against the actual `dpo_train.jsonl`/`dpo_held_out.jsonl`, rechecks `sourceDbSnapshotId`/`dbSchemaVersion`/`dpoJsonlSchemaVersion` and the compatibility with `trainingBatchSchemaVersion` through the existing ST-7 `SchemaCompatibilityMatrix`; at manifest absent / hash mismatch / snapshot drift / schema-incompatible → `OperationResult.Fail("DPO_EXPORT_NOT_REPRODUCIBLE_OR_INCOMPATIBLE")`, the training does not start. **It reuses the existing `DpoExportRun`/`DpoExportManifestWriter` (ST-8) and `SchemaCompatibilityMatrix` (ST-7) and does NOT duplicate them.** This closes the loop of reproducibility on the consumption side (the build side is already covered by ST-8: byte-identical/seed/ordering/`SOURCE_SNAPSHOT_CHANGED`/manifest+SHA).
  - `LocalTraining/Ablation/AblationRunner.cs`: `RunNoShortcutEval(checkpoint, heldOutWithoutSourceIds)` → `NoShortcutEvalReport` (no-shortcut ablation on zeroed source/id; separately from "without weights → not_ready")
  - `LocalTraining/Lifecycle/LifecycleProbeRunner.cs`: `FreshLoadProbeAsync` (import of the checkpoint into a new instance BEFORE the promotion) + `ContinueTrainingProbeAsync` → `LifecycleProbeReport`
  - `LocalTraining/Gates/TrainingDecisionGate.cs`: `enum TrainingDecision { PromoteCandidate, Continue, Rollback, Quarantine }` + `Decide(...)` (rejects promote at null/UNKNOWN/NaN metrics or an invalid authority) + per-decision `record TrainingDecisionReport`
  - `LocalTraining/Gates/PromotionGate.cs`: `PromoteOrRollbackAsync(TrainingDecision, manifest, checkpoint)`: `UploadAsync` + update of the locator only at `PromoteCandidate`, otherwise rollback (the old checkpoint is active). **`PromoteCandidate` additionally requires `dpo_export_reproducible = true` AND `schema_compatibility_pass = true` (consumption-side reproducible DPO export gate, step 1b/improvement from codex): one of the conditions of the promotion along with fresh-load/continue-training/held-out/no-shortcut/authority.**

- **Documentation (the same slice: documentation-follows-code; skill `documentation-sync-SKILL`):** this ST touches the training lifecycle, the manifest, the runner output and the promotion of the weights through registry/locator, therefore these are updated in the same slice:
  - `docs/ARCHITECTURE.md`: the training lifecycle (`TrainBatchAsync`/checkpoint/manifest), the path of the promotion of the weights through `25.ModelServer` (`IModelRepository.UploadAsync`, A-LM-07) and the discoverability through `IRemoteUnitLocator`; the updated format of the runner output (`RunnerReport`: accuracy_delta, exact_percent, held_out_score, training_duration_ms, pairs_per_second, critic_metrics, improver_metrics, checkpoint_path, upload_ok, is_cold_start, approval_authority_ok); `TrainingApprovalAuthorityGate` (current-session refs only);
  - `docs/COMPONENT-INTERFACES.md`: the record that `TrainBatchAsync` stays only on `ILearningMachine` (`00.Core/LearningMachineContracts.cs`, A-LM-02) and the manifest/checkpoint contracts (`DcmModelManifest`);
  - `docs/SUBPROJECT-MAP.md`: the status column of `LocalTraining`/`NN.DesignConversionDomain.Runner` (runner + lifecycle are active);
  - `docs/DECISIONS-LOCKED.md`: an entry if a decision is recorded (for example, the path of the promotion of the dcm-v1 weights, a derivative of A-LM-07).
  Gate (see G-20): a change of lifecycle/manifest/runner/registry + import/export → the docs are updated in the same slice, otherwise the phase is not done. The work order of the executor of ST-10 must carry the loaded skill `documentation-sync-SKILL`.

- **UML/diagram (Check 18):** `DCM-MMD-04` (DPO/training lifecycle: `... → TrainingRunner → PromotionGate → ModelServer`, the training/promotion of the weights) + `DCM-UML-00` (§0 classes: `DesignConversionLearningMachinePair`/`TrainingDispatchPolicy`/`TrainingRunner`/`TrainingDecisionGate`/`PromotionGate`/level 5 of the hierarchy). See §0.1 Diagram Index; the governing rule is the centralized Check 18.
- **Code refs / discovery gate (Check 18):** known `file:line` (references in the repo, §3): the training life cycle is Block B `27.TranslationDomain/TranslationMachine.cs:45` (`TrainBatchAsync`), `:106` (`trainer.TrainOnExample`), `:384` (`SaveCheckpointAsync`), `:447` (`LoadCheckpointAsync`), `:197-212` (`ExportAsync`), `TranslationTrainedUnits.cs:253` (shared KNN store), `TatoebaPilotLoopRunner.cs:189`/`:658` (runner load/save checkpoint); the promotion of the weights is Block C `25.ModelServer/Contracts/IModelRepository.cs:8` (`LoadWeightsAsync`), `:14` (`UploadAsync`), `25.ModelServer/Local/LocalModelRepository.cs`, `25.ModelServer/Remote/RemoteLogicalUnitProxy.cs`, `25.ModelServer/Remote/InMemoryRemoteUnitLocator.cs`, `42.ProjectWikiDomain/DocumentationGeneratorManifestPublisher.cs:30` (pattern `PublishAsync`); the contract of level 5 is Block A `00.Core/LearningMachineContracts.cs:208` (`ILearningMachine`), `:245` (`ILearningMachinePair`). The target runner/gate files (`LocalTraining/*`) are `[NEW CODE]` after these samples (approximate positions). This ST does not touch platform/flows paths (the core): there are no `UNKNOWN_UNTIL_DISCOVERY` dependencies.

- **Algorithm (→ §1)**
  The class `TrainingRunner`, the method `RunAsync(TrainRequest req)`:
  1. Load the checkpoint: `CheckpointManager.LoadAsync(req.CheckpointPath)` → if there is none → cold-start (training from scratch, marked `is_cold_start=true`).
  1b. **DPO export reproducibility re-verification BEFORE the training (improvement from codex, round 13):** `DpoExportReproducibilityGate.Verify(selectedDpoExportRun, dpo_train.jsonl, dpo_held_out.jsonl, dpo_export_manifest.json)`: load `dpo_export_manifest.json` of the selected `DpoExportRun` (ST-8), compute the SHA-256 of the actual `dpo_train.jsonl`/`dpo_held_out.jsonl` anew and compare them with `jsonlSha256`/`heldOutSha256`, check the self-check `manifestSha256`, compare `sourceDbSnapshotId`/`dbSchemaVersion`/`dpoJsonlSchemaVersion` and the compatibility with `trainingBatchSchemaVersion` through the existing ST-7 `SchemaCompatibilityMatrix`. At manifest absent / hash mismatch (a desynchronization JSONL↔manifest) / snapshot drift between `exportId` and the start of the training / schema-incompatible → `OperationResult.Fail("DPO_EXPORT_NOT_REPRODUCIBLE_OR_INCOMPATIBLE")`, the training does NOT start (TrainBatchAsync is not called). This closes the loop of reproducibility on the consumption side: ST-8 proved the reproducibility at the build of the export, and this step catches a desynchronization at the consumption. It reuses the existing `DpoExportRun`/`DpoExportManifestWriter` (ST-8) and `SchemaCompatibilityMatrix` (ST-7), does not duplicate them.
  2. Get the accepted pairs: `DpoDatasetFilter.FilterAsync()` returns only `decision = accept`; `reject`/`quarantine`/`needs_more_evidence` are not passed into the training.
  3. Call `DesignConversionPair.TrainBatchAsync(batch, TrainingDispatchPolicy, cancellationToken)`: the training goes **through the Pair** (Train* at the level Pair/ILearningMachine, A-LM-02; the runner calls the pair, NOT Global directly: a ban on a Global-only runner call). The Pair dispatches through `TrainingDispatchPolicy.Route`: tenant-scoped pairs → `DesignConversionPersonal.TrainBatchAsync`; anonymized accepted rows (after `PrivacyRedactionValidator`/G-21) → `DesignConversionGlobal.TrainBatchAsync`; `Both` to both; it writes `TrainingDispatchReport{personalRows, globalRows, bothRows, quarantinedRows}` (§1 algorithm 5b).
  4. Save the checkpoint: `CheckpointManager.SaveAsync(path, weights)`.
  5. Measure on held-out: `Evaluator.EvaluateAsync(held_out, weights)` → `accuracy_delta`, `exact_percent`, `held_out_score`. **TrainingMetrics (improvement from codex):** additionally record speed/throughput (`training_duration_ms`, `pairs_per_second`) and **per-unit metrics**: `CriticUnit` (precision/recall/`defect_label_accuracy`/`accuracy_delta`/held-out defect-quality) and `ImproverUnit` (`acceptance_rate`/`improvement_delta`/`reward_margin_by_unit`/held-out improvement). Any mandatory metric that remained `null`/`UNKNOWN`/`NaN` forbids promote (see step 8).
  6. No-shortcut ablation: `AblationRunner.RunNoShortcutEval(checkpoint, heldOutWithoutSourceIds)` → `NoShortcutEvalReport`. PASS only if the accuracy does NOT hold without the trained weights AND does not hold on the set with zeroed source/id fields (a proof against a deterministic id/source shortcut). This is an ablation **separate** from "without weights → not_ready" (see "Tests") and from the no-passthrough pixel-diff ablation of ST-6.
  7. Lifecycle probes BEFORE the promotion: `LifecycleProbeRunner.FreshLoadProbeAsync(checkpoint)` (import of the checkpoint into a **new** instance of the machine) + `LifecycleProbeRunner.ContinueTrainingProbeAsync(checkpoint)` → `LifecycleProbeReport`.
  7b. **TrainingApprovalAuthorityGate (improvement from codex):** check that the request for the promotion carries a valid authority: only current-session user/architect/work-order refs; quoted old text / stale approval / historical refs are rejected (aligned with the governance on authority in CLAUDE.md). Without a valid current-session authority → the promotion is forbidden.
  7c. **Metrics review screen BEFORE the promotion decision (improvement from codex, round 16):** show the architect the metrics review screen with the `accuracy_delta`/held-out/speed/per-unit metrics AND the full audit trail: `uploadTarget` (where the model will be uploaded), `rollbackLocator`/`rollbackPlanRef` (where it will be rolled back to and by which plan) and `quarantineVisibilityRef` (where the quarantine lies). The architect sees the upload target, the rollback locator/plan and the visibility of the quarantine BEFORE the approval of the promotion. (The same `RetrainingMetricsReviewView` as in ST-11.)
  8. Decision gate: `decision = TrainingDecisionGate.Decide(runnerMetrics, trainingMetrics, lifecycleProbeReport, noShortcutEvalReport, approvalAuthority, dpoExportReproducibilityResult)` → `TrainingDecision { PromoteCandidate, Continue, Rollback, Quarantine }`. `PromoteCandidate` is possible only at `accuracy_delta > 0` AND `held_out_score` PASS AND fresh-load PASS AND continue-training PASS AND no-shortcut PASS **AND reproducible DPO export gate PASS (`dpo_export_reproducible = true`, `schema_compatibility_pass = true` from step 1b)** **AND all mandatory metrics (including the per-unit Critic/Improver and speed) are present and not `UNKNOWN`/`NaN`/`null`** AND the current-session approval authority is valid; otherwise `Continue` (continue the training without a publication) / `Rollback` (rollback to the old checkpoint) / `Quarantine` (the weights are isolated). `TrainingDecisionGate` REJECTS promote at absent/UNKNOWN/NaN metrics (corresponds to the CLAUDE.md completion-evidence pattern: `cpu_ms`/accuracy=UNKNOWN are not permissible). *(Note: at a failure of step 1b the training does not reach this gate at all: `Fail("DPO_EXPORT_NOT_REPRODUCIBLE_OR_INCOMPATIBLE")` stops the flow earlier; here `dpo_export_reproducible` appears again as an explicit promote condition, so that the reproducibility gate is a part of the promotion criterion and not only a pre-train check.)*
  9. Promotion/rollback: `PromotionGate.PromoteOrRollbackAsync(decision, manifest, checkpoint)`: `IModelRepository.UploadAsync(manifest, checkpoint)` + update of the locator are performed ONLY at `PromoteCandidate`; at `Rollback`/`Quarantine`/`Continue` the locator is not updated and the old checkpoint stays active.
  10. Write `RunnerReport { accuracy_delta, exact_percent, held_out_score, training_duration_ms, pairs_per_second, critic_metrics{precision,recall,defect_label_accuracy,accuracy_delta}, improver_metrics{acceptance_rate,improvement_delta,reward_margin_by_unit}, checkpoint_path, upload_ok, is_cold_start, decision, fresh_load_ok, continue_training_ok, no_shortcut_ok, approval_authority_ok, dpo_export_reproducible, dpo_export_manifest_hash, dpo_export_id, schema_compatibility_pass, audit_trail }` (+ per-decision `TrainingDecisionReport`). The fields `dpo_export_reproducible`/`dpo_export_manifest_hash` (= `manifestSha256`)/`dpo_export_id` (= `exportId`)/`schema_compatibility_pass` carry the result of the consumption-side reproducibility gate (step 1b, improvement from codex). **`audit_trail` = `TrainingAuditTrail { approvedBy, approvalSourceKind, modelVersion, modelChecksum, cost, stopReason, datasetExportRef, uploadTarget, rollbackLocator, rollbackPlanRef, quarantineVisibilityRef }`: the full trace of the promotion decision that is visible to the architect (improvement from codex, round 16): who approved, version/checksum of the model, cost, stop reason, upload target, rollback locator and plan, reference to the visibility of the quarantine.** `approvedBy`/`approvalSourceKind` are taken from `TrainingApprovalAuthorityGate` (current-session ref, step 7b); `rollbackLocator`/`rollbackPlanRef` point to the active (old) checkpoint and the rollback plan; `quarantineVisibilityRef` points to the isolated weights (if the outcome is `Quarantine`).
  11. Return `OperationResult<RunnerReport>.Ok(report)`.

- **Sample code (→ §3)** **[NEW CODE, there is no sample in the repo; target file]** (the line numbers are approximate positions in the future file; the real reference of the promotion of the weights and of the lifecycle is §3 Block C `25.ModelServer/Local/LocalModelRepository` and the pattern `27.TranslationDomain`)
  `LocalTraining/TrainingRunner.cs` (≈ line 34): loading of the checkpoint or cold-start
  `LocalTraining/TrainingRunner.cs` (≈ line 78): the call of `TrainBatchAsync` and the saving
  `LocalTraining/Ablation/AblationRunner.cs` (≈ line 20): `RunNoShortcutEval` on `heldOutWithoutSourceIds`
  `LocalTraining/Lifecycle/LifecycleProbeRunner.cs` (≈ line 18): `FreshLoadProbeAsync` (new instance) + `ContinueTrainingProbeAsync` before the promotion
  `LocalTraining/Gates/TrainingDecisionGate.cs` (≈ line 16): `Decide(...)` → `TrainingDecision`
  `LocalTraining/Gates/PromotionGate.cs` (≈ line 24): `PromoteOrRollbackAsync`: `UploadAsync` + locator only at `PromoteCandidate`, otherwise rollback

- **Gate B**
  - `DpoDatasetFilter` passes into the training only `decision = accept`; the rows `reject`/`quarantine`/`needs_more_evidence` are excluded and are visible in `ReviewDecisionRows`/`review_results.jsonl` as not accepted.
  - The order of the promotion: the locator is updated and the weights are uploaded (`upload_ok = true`) ONLY after fresh-load PASS AND continue-training PASS AND held-out PASS AND no-shortcut PASS (i.e. `decision = PromoteCandidate`). If any probe failed: `upload_ok = false`, the locator is not touched.
  - No-shortcut ablation (separately from "without weights → not_ready"): `RunNoShortcutEval` on `heldOutWithoutSourceIds` PASS = the accuracy does NOT hold without the trained weights AND does not hold on the set with zeroed source/id fields; `no_shortcut_ok = true`.
  - Every outcome of `TrainingDecision` has an observable consequence: `PromoteCandidate` → the locator is updated + `SELECT * FROM ModelManifests WHERE model_name = 'dcm-v1'` returns a record with the version and the path to the checkpoint; `Rollback` → the old checkpoint is active, there is no new record of the manifest; `Quarantine` → the weights are isolated (not in the active path, not in the manifest); `Continue` → the continued training goes on, there is no publication/update of the locator.
  - `RunnerReport` contains `accuracy_delta`, `training_duration_ms`, `pairs_per_second`, `critic_metrics`, `improver_metrics`, `checkpoint_path` (not empty), `upload_ok`, `decision`, `fresh_load_ok`, `continue_training_ok`, `no_shortcut_ok`, `approval_authority_ok`.
  - **Speed/per-unit metrics + UNKNOWN ban (improvement from codex):** `RunnerReport` carries `training_duration_ms`/`pairs_per_second` and the per-unit Critic/Improver metrics, all numeric; any mandatory metric `UNKNOWN`/`NaN`/`null` → `TrainingDecisionGate` does NOT return `PromoteCandidate`.
  - **TrainingApprovalAuthorityGate (improvement from codex):** the promotion is accepted only at a current-session user/architect/work-order ref; quoted old text / stale approval → the promotion is rejected (`approval_authority_ok = false`).
  - **Consumption-side reproducible DPO export gate (improvement from codex, round 13):** before the training (step 1b) `DpoExportReproducibilityGate.Verify` loads `dpo_export_manifest.json` of the selected `DpoExportRun` (ST-8) and compares `jsonlSha256`/`heldOutSha256`/`manifestSha256` anew against the actual `dpo_train.jsonl`/`dpo_held_out.jsonl`, plus `sourceDbSnapshotId`/`dbSchemaVersion`/`dpoJsonlSchemaVersion`/the compatibility with `trainingBatchSchemaVersion` through ST-7 `SchemaCompatibilityMatrix`. A replacement of a row of the JSONL after the manifest / snapshot drift / non-byte-identical rebuild / schema-incompatible → `OperationResult.Fail("DPO_EXPORT_NOT_REPRODUCIBLE_OR_INCOMPATIBLE")`, the training does NOT start. On success `RunnerReport` carries `dpo_export_reproducible = true`, `dpo_export_manifest_hash` (= `manifestSha256`), `dpo_export_id` (= `exportId`), `schema_compatibility_pass = true`; these fields are a mandatory condition of the promotion in `PromotionGate.PromoteOrRollbackAsync` (along with fresh-load/continue-training/held-out/no-shortcut/authority). It closes the loop of reproducibility on the consumption side (the build side is already proven by ST-8: byte-identical/seed/ordering/`SOURCE_SNAPSHOT_CHANGED`/manifest+SHA).
  - **Audit trail of the promotion decision (improvement from codex, round 16):** `RunnerReport` carries the full `audit_trail` (`TrainingAuditTrail`) with non-empty `approvedBy`, `approvalSourceKind`, `modelVersion`, `modelChecksum`, `cost`, `stopReason`, `datasetExportRef`, `uploadTarget`, `rollbackLocator`, `rollbackPlanRef`, `quarantineVisibilityRef`: the architect sees who approved, which version/checksum of the model is being uploaded, where to (`uploadTarget`), how much the run cost, for which reason it stopped, where the model will be rolled back to (`rollbackLocator`/`rollbackPlanRef`) and where the quarantine lies (`quarantineVisibilityRef`). The audit trail is written for any outcome `TrainingDecision`, not only at `PromoteCandidate`.

- **Tests**
  - Unit: `TrainingRunnerTests`: mock `DesignConversionPair` (training-orchestration owner), `CheckpointManager`, `IModelRepository`, `LifecycleProbeRunner`, `AblationRunner`, `TrainingDecisionGate`, `PromotionGate`; check of the order of the calls (ablation+fresh-load+continue-training BEFORE `UploadAsync`) and that the runner calls `DesignConversionPair.TrainBatchAsync` and NOT `DesignConversionGlobal.TrainBatchAsync` directly
  - Unit: `TrainingAuditTrailCompletenessTests` (improvement from codex, round 16): after `RunAsync` the `RunnerReport.audit_trail` contains all mandatory fields (`approvedBy`, `approvalSourceKind`, `modelVersion`, `modelChecksum`, `cost`, `stopReason`, `datasetExportRef`, `uploadTarget`, `rollbackLocator`, `rollbackPlanRef`, `quarantineVisibilityRef`) non-empty for every outcome `TrainingDecision`; the absence of any field → the test fails (the audit trail is incomplete)
  - Unit: `TrainingDispatchPolicyTests`: the accepted batch is dispatched by `TrainingDispatchPolicy`: tenant-scoped pairs → Personal leg, anonymized accepted rows → Global leg, `Both` → both; `TrainingDispatchReport{personalRows>0, globalRows>0}` proves that **both legs are trained**; anonymous signals pass `PrivacyRedactionValidator`/`AssertNoPrivateFields` (G-21) BEFORE Global, a row with a residual private field → quarantined, does not get into Global; **ban on a Global-only runner call** (a runner path without a call of the pair → the test fails)
  - Unit: `TrainingDecisionGateTests`: all four outcomes (PromoteCandidate/Continue/Rollback/Quarantine) and their per-decision report
  - Unit: `PromotionGateTests`: `UploadAsync`/the locator are called only at `PromoteCandidate`; at Rollback/Quarantine/Continue there is no publication, the old checkpoint is active
  - Integration: the real cycle train → save → no-shortcut ablation → fresh-load+continue-training → gate → (only at PASS) upload → check of the manifest
  - Ablation (without weights): a run without weights → `not_ready`, there is no deterministic answer
  - Ablation (no-shortcut, separately): `AblationRunner.RunNoShortcutEval` on `heldOutWithoutSourceIds` → the accuracy does not hold on zeroed source/id (not a win at the expense of an id/source shortcut)
  - Fresh-load: after `UploadAsync` a new instance loads the weights through `LoadWeightsAsync(unitId, serverBaseUrl, localFallbackPath)` → answers correctly
  - Continue-training: a second start from the saved checkpoint → `accuracy_delta >= 0`, not a cold-start
  - Held-out numeric metrics: `accuracy_delta`, `exact_percent`, `held_out_score` are numeric, not UNKNOWN
  - `TrainingSpeedMetricsTests`: `RunnerReport.training_duration_ms`/`pairs_per_second` are present and numeric (not UNKNOWN)
  - `TrainingPerUnitMetricsTests`: `critic_metrics` (precision/recall/defect_label_accuracy/accuracy_delta) and `improver_metrics` (acceptance_rate/improvement_delta/reward_margin_by_unit) are present and numeric
  - `TrainingDecisionGateMissingMetricsTests`: any mandatory metric `null`/`UNKNOWN`/`NaN` → `Decide` does NOT return `PromoteCandidate` (rejection of the promotion)
  - `TrainingApprovalAuthorityGateTests`: current-session ref → accepted; quoted old text / stale approval → rejected, the promotion does not happen
  - `TrainingDpoExportReproducibilityGateTests` (improvement from codex, round 13): the training does NOT start (step 1b → `Fail("DPO_EXPORT_NOT_REPRODUCIBLE_OR_INCOMPATIBLE")`, `TrainBatchAsync` is not called) at: (a) a replacement of a row of `dpo_train.jsonl`/`dpo_held_out.jsonl` after the manifest (a desynchronization JSONL↔manifest, `jsonlSha256`/`heldOutSha256` do not match); (b) source DB snapshot drift (`sourceDbSnapshotId` of the manifest ≠ the current one); (c) non-byte-identical rebuild (a repeated export gives another `manifestSha256`); (d) an absent `dpo_export_manifest.json`. At a valid manifest → `dpo_export_reproducible = true`/`dpo_export_manifest_hash`/`dpo_export_id`/`schema_compatibility_pass = true` in `RunnerReport`, and these fields are required for `PromoteCandidate`. The schema-incompatible combination (`dbSchemaVersion`/`dpoJsonlSchemaVersion`/`trainingBatchSchemaVersion`) is covered by ST-7 `SchemaCompatibilityMatrix`; see ST-7 `MigrationCompatibilityTests` (an incompatible version → an explicit fail). The test reuses `DpoExportRun`/`DpoExportManifestWriter` (ST-8) and `SchemaCompatibilityMatrix` (ST-7), does not create duplicates.
  - **PASS_AS_HONEST_UNTRAINED_SCAFFOLD**: before the first TrainBatchAsync the unit returns `TRAINING_RUNNER_MISSING`, does not give a deterministic answer, the test checks the absence of a BM25/regex/dictionary answer
  - **PASS_AS_TRAINED_FEATURE**: after a successful RunAsync with `accuracy_delta > 0` and `upload_ok = true` the unit gives a semantic answer confirmed by the held-out numeric metrics

---

### Completion Gate of Phase 10 (Training + lifecycle)

> Exit conditions of Phase 10 (sub-Phase 10.1 ST-10). All rows green → `phases_done += 1`, `done_phases += [Phase 10]`, transition to Phase 11.

- **10-G1 (accept-only training):** `DpoDatasetFilter` passes into the training only `decision=accept`; `reject`/`quarantine`/`needs_more_evidence` are excluded and visible in `ReviewDecisionRows`/`review_results.jsonl`.
- **10-G2 (both legs are trained: a countable hard gate, G-01/G-19):** the runner calls `DesignConversionPair.TrainBatchAsync(batch, TrainingDispatchPolicy)`, NOT Global directly (ban on a Global-only runner call). **Hard exit condition (countable, not a footnote to a test):** in `RunnerReport.training_dispatch_report` the fields `personalRows > 0` AND `globalRows > 0` are both strictly positive in a batch where there are both tenant-scoped and anonymized accepted pairs; `personalRows == 0` OR `globalRows == 0` (when there is material for both legs) = NOT a PASS of 10-G2 (one leg was not trained: `PASS_AS_TRAINED_FEATURE` for R-19 is not reached). Anonymous signals pass `PrivacyRedactionValidator`/`AssertNoPrivateFields` (G-21) BEFORE Global, a residual private field → `quarantinedRows++` (does not get into Global). The proof is `TrainingDispatchPolicyTests` + the reading of `training_dispatch_report` in `RunnerReport`.
- **10-G3 (order of the promotion):** the locator is updated and the weights are uploaded (`upload_ok=true`) ONLY at `decision=PromoteCandidate` = fresh-load PASS AND continue-training PASS AND held-out PASS AND no-shortcut PASS AND reproducible-DPO-export PASS AND authority PASS AND all metrics are not UNKNOWN/NaN/null; otherwise `upload_ok=false`, the locator is not touched.
- **10-G4 (lifecycle/ablation BEFORE the promotion):** `LifecycleProbeRunner.FreshLoadProbeAsync` (new instance) + `ContinueTrainingProbeAsync` + `AblationRunner.RunNoShortcutEval(heldOutWithoutSourceIds)` (the accuracy does not hold without weights AND on zeroed source/id) are performed BEFORE `UploadAsync`.
- **10-G5 (consumption-side reproducibility, G-31; TWO wired places of the check, not one):** one and the same `DpoExportReproducibilityGate.Verify` is mandatory at TWO points, and both are green: **(point 1: pre-train fail-fast, step 1b)** before `TrainBatchAsync` it compares `jsonlSha256`/`heldOutSha256`/`manifestSha256` + `sourceDbSnapshotId`/`dbSchemaVersion`/`dpoJsonlSchemaVersion`/the compatibility with `trainingBatchSchemaVersion` anew (through ST-7 `SchemaCompatibilityMatrix`, without duplication); mismatch/drift/non-byte-identical/schema-incompat → `Fail("DPO_EXPORT_NOT_REPRODUCIBLE_OR_INCOMPATIBLE")`, the training does NOT start (`TrainBatchAsync` is not called); **(point 2: promote-precondition, step 8)** `dpo_export_reproducible == true` AND `schema_compatibility_pass == true` are mandatory conditions of `PromoteCandidate` in `PromotionGate.PromoteOrRollbackAsync` (along with fresh-load/continue-training/held-out/no-shortcut/authority); without them `upload_ok=false`. The check is made twice (fail-fast AND promote-condition) and is NOT collapsed into one: the test `TrainingDpoExportReproducibilityGateTests` proves that (a) a replacement of the JSONL after the manifest is caught BEFORE the training, and (b) `dpo_export_reproducible` appears as a promote condition in `PromotionGate` (if the field is false, the promotion is forbidden even if the training passed for some reason). It reuses ST-8 `DpoExportRun`/`DpoExportManifestWriter` and ST-7 `SchemaCompatibilityMatrix`, does not duplicate them.
- **10-G6 (metrics + authority + audit trail):** `RunnerReport` carries numeric `accuracy_delta`/`training_duration_ms`/`pairs_per_second`/per-unit critic+improver (UNKNOWN/NaN ban); `TrainingApprovalAuthorityGate` accepts only current-session refs; the full `audit_trail` (`approvedBy`/`modelVersion`/`modelChecksum`/`cost`/`stopReason`/`uploadTarget`/`rollbackLocator`/`rollbackPlanRef`/`quarantineVisibilityRef`) for every outcome.
- **10-G7 (the outcomes are observable):** `PromoteCandidate`→manifest `dcm-v1` with version+path; `Rollback`→the old checkpoint is active, there is no new record; `Quarantine`→the weights are isolated; `Continue`→continued training without a publication.
- **10-G8 (two passes):** honest = before `TrainBatchAsync` → `TRAINING_RUNNER_MISSING`, there is no BM25/regex/dict; trained = after `accuracy_delta>0`+`upload_ok=true` → a semantic answer with held-out numeric.
- **10-G9 (docs-sync, G-20):** `docs/ARCHITECTURE.md` (lifecycle/manifest/locator/runner output) + `docs/COMPONENT-INTERFACES.md` (A-LM-02, manifest) + `docs/SUBPROJECT-MAP.md` + `docs/DECISIONS-LOCKED.md` (if there is a decision) are updated in the slice.

---

## Phase 11: Continued training on request + upload of the weights (sub-Phase 11.1 ST-11)

> **Phase 11** adds continued training on request from the accumulated DB (sub-Phase 11.1, ST-11; R-10; layer: the core + the process): `RetrainOnDemandOrchestrator` starts the reading of new data → the filter of the architect → `TrainBatchAsync` from the current checkpoint → held-out + ablation + lifecycle probes → at PASS `UploadAsync` of the new weights through `25.ModelServer`; the EXE at the start pulls the new weights through locator/`LoadWeightsAsync`; the anonymous sync Personal→Global passes the redaction (A-LM-08). A trainable ST (double gate); the held-out gate protects from the publication of a regression. It rests on Phase 10 (lifecycle/promotion). The anchor `ST-11` is kept as a stable name of the sub-Phase.

### Phase 11 · sub-Phase 11.1 · ST-11: continued training on request + upload (R-10; layer: the core + the process)

> The sub-steps of this sub-Phase are numbered 11.1.K. The anchor `ST-11` is kept. A trainable ST (double gate); architect-triggered retrain + held-out gate + UploadAsync; the EXE pulls the weights through locator/LoadWeightsAsync.

- **What we do**
  The tenant (or the architect in the session) initiates the continued training from the accumulated DB. `RetrainOnDemandOrchestrator` starts the full cycle: reading of new data → the filter of the architect → `TrainBatchAsync` from the current checkpoint → validation on held-out → if the validation passed → `UploadAsync` of the new weights. At the next start the EXE (executable file) pulls the new weights through `LoadWeightsAsync(unitId, serverBaseUrl, localFallbackPath)`. If held-out failed, the new weights are NOT published, the old checkpoint stays active.

- **What happens (data flow)**
  A request for continued training → `RetrainOnDemandOrchestrator.RunAsync(RetrainRequest req)` → `DpoDatasetBuilder.BuildAsync` (only new rows with `timestamp > last_train_timestamp`) → `DpoDatasetFilter.FilterAsync` (the panel of the architect is optional at `req.SkipManualReview = false`; only `accept`, `needs_more_evidence` is excluded from the training) → `TrainingRunner.RunAsync` → `AblationRunner.RunNoShortcutEval(heldOutWithoutSourceIds)` → `LifecycleProbeRunner.FreshLoadProbeAsync`+`ContinueTrainingProbeAsync` (BEFORE the promotion) → `TrainingApprovalAuthorityGate.Validate(req.approvalRef)` → `RetrainingMetricsReviewView` shows the metrics and the authority before the decision → `TrainingDecisionGate.Decide` (`PromoteCandidate` only at `accuracy_delta > 0` AND `held_out_score >= req.MinHeldOutScore` AND fresh-load+continue-training+no-shortcut PASS AND current-session approval authority PASS) → `PromotionGate.PromoteOrRollbackAsync` (only at `PromoteCandidate` → `IModelRepository.UploadAsync` + update of the locator; otherwise rollback/quarantine/continue without a publication) → the EXE at the start calls `IRemoteUnitLocator.ResolveAsync` → `LoadWeightsAsync(unitId, serverBaseUrl, localFallbackPath)` of the new checkpoint.

- **Files (create/change)**
  - `LocalTraining/RetrainOnDemandOrchestrator.cs`: the orchestrator of the continued training
  - `LocalTraining/Contracts/IRetrainOnDemandOrchestrator.cs`: the contract
  - `LocalTraining/UI/RetrainingCommandFlowController.cs`: bounded train-command flow (improvement from codex): the start of the continued training as a bounded work order, without auto-promotion
  - `LocalTraining/UI/RetrainingMetricsReviewView.cs`: the metrics review screen of the continued training (accuracy_delta/held_out/speed/per-unit) before the explicit approval of the promotion; **additionally it shows the architect `uploadTarget`, `rollbackLocator`/`rollbackPlanRef` and `quarantineVisibilityRef` from the audit trail (improvement from codex, round 16)**: the architect sees where the model will be uploaded, where it will be rolled back to (locator and plan) and where the quarantine lies, BEFORE the approval of the promotion
  - `LocalTraining/Models/RetrainRequest.cs`: the parameters of the request (carries the `approvalRef` current-session for the explicit promotion approval)
  - `LocalTraining/Models/RetrainResult.cs`: the result with the metrics and the selected outcome `TrainingDecision` (carries `decision`, `fresh_load_ok`, `continue_training_ok`, `no_shortcut_ok`, `approval_authority_ok`, and the full `audit_trail` = `TrainingAuditTrail` with `approvedBy`/`approvalSourceKind`/`modelVersion`/`modelChecksum`/`cost`/`stopReason`/`datasetExportRef`/`uploadTarget`/`rollbackLocator`/`rollbackPlanRef`/`quarantineVisibilityRef`: improvement from codex, round 16)
  - these are reused (see ST-10, §2 Block 4): `LocalTraining/Ablation/AblationRunner.cs` (`RunNoShortcutEval`), `LocalTraining/Lifecycle/LifecycleProbeRunner.cs` (`FreshLoadProbeAsync`/`ContinueTrainingProbeAsync`), `LocalTraining/Gates/TrainingDecisionGate.cs`, `LocalTraining/Gates/TrainingApprovalAuthorityGate.cs`, `LocalTraining/Gates/PromotionGate.cs` (`PromoteOrRollbackAsync`)
  - privacy of the sync (see §2 Block 1, §1 algorithm 7): `NN.DesignConversionDomain/Privacy/PrivacyRedactionValidator.cs` (`Redact`/`AssertNoPrivateFields`), `NN.DesignConversionDomain/Privacy/AnonymizedDesignSignal.cs` (allowlist signal) are called by `DesignConversionLearningMachinePair.SyncPersonalToGlobalAsync` BEFORE the sending to Global
  - EXE entry point: add `LoadWeightsAsync(unitId, serverBaseUrl, localFallbackPath)` at the start if `last_checkpoint_version < server_version`

- **Documentation (the same slice: documentation-follows-code; skill `documentation-sync-SKILL`):** this ST adds the new public contract `IRetrainOnDemandOrchestrator` and touches lifecycle/locator/upload and the EXE entry point, therefore these are updated in the same slice:
  - `docs/COMPONENT-INTERFACES.md`: the signature block of the interface `IRetrainOnDemandOrchestrator` (method `RunAsync`), the implementation `RetrainOnDemandOrchestrator`, the consumers (EXE entry point, the local training project);
  - `docs/ARCHITECTURE.md`: the lifecycle of the continued training (continue-training from the checkpoint, protection from a publication at a failure of held-out), discoverability/fresh-load through `IRemoteUnitLocator.ResolveAsync` + `IModelRepository.LoadWeightsAsync`, runner metrics review (`RetrainingMetricsReviewView`) and current-session `approvalRef`/`TrainingApprovalAuthorityGate`, the updated contract of the promotion decisions (endpoint `POST /api/design-conversion/models/{candidateId}/promotion-decisions`);
  - `docs/projects/PROJECT-DOCUMENTATION-INDEX.md` + the corresponding `docs/projects/*` document of the retraining UI/command flow: a human-readable description of `RetrainingCommandFlowController` and `RetrainingMetricsReviewView`, the boundaries of "bounded train-command flow, without auto-promotion";
  - `docs/SUBPROJECT-MAP.md`: the status column of `LocalTraining` (RetrainOnDemand + `RetrainingCommandFlowController` + `RetrainingMetricsReviewView` are active);
  - `docs/DECISIONS-LOCKED.md`: an entry if a decision on the on-demand promotion/upload is recorded.
  Gate (see G-20): a new `I*` contract + lifecycle/manifest/locator/import-export + a change of the EXE runtime → the docs are updated in the same slice, otherwise the phase is not done. The work order of the executor of ST-11 must carry the loaded skill `documentation-sync-SKILL`.

- **UML/diagram (Check 18):** `DCM-MMD-04` (DPO/training lifecycle: continued training from the checkpoint → `PromotionGate → ModelServer`, the EXE pulls the new weights through locator/`LoadWeightsAsync`) + `DCM-UML-00` (§0 classes: `RetrainOnDemandOrchestrator`/`RetrainingMetricsReviewView`/`PrivacyRedactionValidator`/`AnonymizedDesignSignal`/`SyncPersonalToGlobalAsync`). See §0.1 Diagram Index; the governing rule is the centralized Check 18.
- **Code refs / discovery gate (Check 18):** known `file:line` (references of the promotion/locator in the repo, §3 Block C): `25.ModelServer/Contracts/IModelRepository.cs:8` (`LoadWeightsAsync`: the EXE pulls the new checkpoint at `server_version > local_version`), `:14` (`UploadAsync`: upload of the new weights at `PromoteCandidate`), `25.ModelServer/Local/LocalModelRepository.cs`, `25.ModelServer/Remote/RemoteLogicalUnitProxy.cs`, `25.ModelServer/Remote/InMemoryRemoteUnitLocator.cs` (discovery through `IRemoteUnitLocator.ResolveAsync`); the contract of the pair Personal+Global is Block A `00.Core/LearningMachineContracts.cs:245` (`ILearningMachinePair`: the owner of `SyncPersonalToGlobalAsync`). The target `LocalTraining/RetrainOnDemandOrchestrator.cs` (≈ :44 check of `MinNewRows`, ≈ :89 ablation+probes BEFORE the promotion) and the EXE `Program.cs` (≈ :22 `LoadWeightsAsync` at the start) are `[NEW CODE]` (approximate positions). This ST does not touch platform/flows paths (core+process): there are no `UNKNOWN_UNTIL_DISCOVERY` dependencies.

- **Algorithm (→ §1)**
  The class `RetrainOnDemandOrchestrator`, the method `RunAsync(RetrainRequest req)`:
  1. Request the new rows: `GetDpoRowsAsync({ since: req.LastTrainTimestamp })`.
  2. If `count < req.MinNewRows` → return `OperationResult.Fail("NOT_ENOUGH_NEW_DATA")`.
  3. Build the pairs: `DpoDatasetBuilder.BuildAsync`.
  4. If `req.SkipManualReview = false` → wait for the decision of the architect in the UI.
  5. Filter: `DpoDatasetFilter.FilterAsync`: only `decision = accept` gets into the training batch; `reject`/`quarantine`/`needs_more_evidence` stay in the review evidence and do not train the model.
  6. Start the training: `TrainingRunner.RunAsync` with `continue_from_checkpoint = true`.
  7. No-shortcut ablation: `AblationRunner.RunNoShortcutEval(new_checkpoint, heldOutWithoutSourceIds)` → `NoShortcutEvalReport` (separately from "without weights → not_ready").
  8. Lifecycle probes BEFORE the promotion: `LifecycleProbeRunner.FreshLoadProbeAsync(new_checkpoint)` (import into a **new** instance) + `LifecycleProbeRunner.ContinueTrainingProbeAsync(new_checkpoint)` → `LifecycleProbeReport`.
  9. Decision gate: `TrainingApprovalAuthorityGate.Validate(req.approvalRef)` → `RetrainingMetricsReviewView` shows the metrics (`accuracy_delta`/held-out/speed/per-unit), the outcomes lifecycle/no-shortcut, the authority **AND the audit trail: `uploadTarget`, `rollbackLocator`/`rollbackPlanRef`, `quarantineVisibilityRef` (improvement from codex, round 16): the architect sees the upload target, the rollback locator/plan and the visibility of the quarantine BEFORE the decision** → `decision = TrainingDecisionGate.Decide(report, lifecycleProbeReport, noShortcutEvalReport, approvalAuthority)`. `PromoteCandidate` only at `report.accuracy_delta > 0` AND `report.held_out_score >= req.MinHeldOutScore` AND fresh-load PASS AND continue-training PASS AND no-shortcut PASS AND current-session approval authority PASS; a quoted/stale/historical `approvalRef` gives `approval_authority_ok = false` and forbids the publication.
  10. Promotion/rollback: `PromotionGate.PromoteOrRollbackAsync(decision, new_manifest, new_checkpoint)`:
     a. `PromoteCandidate` → `IModelRepository.UploadAsync(new_manifest, new_checkpoint)` + update of the locator → `RetrainResult { uploaded = true, decision = PromoteCandidate, accuracy_delta, held_out_score, fresh_load_ok, continue_training_ok, no_shortcut_ok, approval_authority_ok = true, audit_trail }`.
     b. `Rollback` (failure of held-out/fresh-load/continue-training/no-shortcut) → `RetrainResult { uploaded = false, decision = Rollback, reason = "HELD_OUT_OR_LIFECYCLE_VALIDATION_FAILED", audit_trail }`, the old checkpoint is active, the locator is not touched.
     c. `Quarantine` → the weights are isolated, `RetrainResult { uploaded = false, decision = Quarantine, audit_trail }`.
     d. `Continue` → the continued training goes on without a publication, `RetrainResult { uploaded = false, decision = Continue, audit_trail }`.
     *(`audit_trail` = `TrainingAuditTrail { approvedBy, approvalSourceKind, modelVersion, modelChecksum, cost, stopReason, datasetExportRef, uploadTarget, rollbackLocator, rollbackPlanRef, quarantineVisibilityRef }`: improvement from codex, round 16; it is filled in for every outcome.)*
  11. Anonymous sync Personal→Global (only at `PromoteCandidate`, A-LM-08, see §1 algorithm 7): `DesignConversionLearningMachinePair.SyncPersonalToGlobalAsync` collects `PersonalSignalDraft` → `PrivacyRedactionValidator.Redact(draft)` builds the allowlist-only `AnonymizedDesignSignal` (source paths, raw screenshots/text, PII, `tenant_id`, exact prompt, raw `.fig`/`.canva` filenames are cut out) → `PrivacyRedactionValidator.AssertNoPrivateFields(signal)`; at a residual private field the sync is blocked (`OperationResult.Fail`) and the candidate goes to quarantine and not to Global.
  The EXE at the start:
  1. `IRemoteUnitLocator.ResolveAsync("dcm-model")` → get `server_version`.
  2. If `server_version > local_version` → `IModelRepository.LoadWeightsAsync(unitId, serverBaseUrl, localFallbackPath)` → load the new checkpoint.

- **Sample code (→ §3)** **[NEW CODE, there is no sample in the repo; target file]** (the line numbers are approximate positions in the future file; the real reference of the promotion of the weights and of the lifecycle is §3 Block C `25.ModelServer/Local/LocalModelRepository`)
  `LocalTraining/RetrainOnDemandOrchestrator.cs` (≈ line 44): the check of `MinNewRows` and the conditional start
  `LocalTraining/RetrainOnDemandOrchestrator.cs` (≈ line 89): no-shortcut ablation + fresh-load/continue-training probes BEFORE the promotion, then `TrainingDecisionGate.Decide` and `PromotionGate.PromoteOrRollbackAsync` (protection from a publication at a failure of held-out/lifecycle)
  EXE entry point: `Program.cs` (≈ line 22): `LoadWeightsAsync(unitId, serverBaseUrl, localFallbackPath)` at `server_version > local_version`

- **Gate B**
  - `RetrainingCommandFlowController` starts the continued training as a bounded train-command flow: without auto-promote, without a direct parent execution; `RetrainingMetricsReviewView` shows the `accuracy_delta`/held-out/speed/per-unit metrics, the lifecycle/no-shortcut outcomes, `approval_authority_ok` **AND the audit trail: `uploadTarget`, `rollbackLocator`/`rollbackPlanRef`, `quarantineVisibilityRef` (improvement from codex, round 16)** before the promotion decision; the architect sees in human-readable form where the model will be uploaded, where it will be rolled back to (locator/plan) and where the quarantine is.
  - The order of the promotion: the locator is updated only after fresh-load PASS AND continue-training PASS AND held-out PASS AND no-shortcut PASS (`decision = PromoteCandidate`). At `PromoteCandidate`: the new weights are uploaded (`upload_ok = true`), the EXE at the next start receives `server_version > local_version` and loads the new checkpoint, `accuracy_delta > 0` on held-out.
  - Approval authority: `approvalRef` is accepted only as a current-session user/architect/work-order ref; quoted old text / stale approval / historical refs → `approval_authority_ok = false`, `uploaded = false`, the locator is not updated.
  - No-shortcut ablation: `RunNoShortcutEval` on `heldOutWithoutSourceIds` PASS (the accuracy does not hold on zeroed source/id), `no_shortcut_ok = true`.
  - Every outcome of `TrainingDecision` has an observable consequence: `PromoteCandidate` → the locator is updated, the new version is on the server; `Rollback` → `uploaded = false`, the old checkpoint is active, there are no new weights on the server; `Quarantine` → the weights are isolated; `Continue` → the continued training goes on without a publication.
  - **Audit trail of the promotion decision (improvement from codex, round 16):** `RetrainResult` carries the full `audit_trail` (`TrainingAuditTrail`) with non-empty `approvedBy`, `approvalSourceKind`, `modelVersion`, `modelChecksum`, `cost`, `stopReason`, `datasetExportRef`, `uploadTarget`, `rollbackLocator`, `rollbackPlanRef`, `quarantineVisibilityRef` for every outcome `TrainingDecision`; `RetrainingMetricsReviewView` displays `uploadTarget`/`rollbackLocator`/`rollbackPlanRef`/`quarantineVisibilityRef` in human-readable form before the promotion decision. At a failure of any gate the rollback/quarantine visibility is available to the architect on the metrics screen.
  - **Sync allowlist-only (privacy, A-LM-08):** the payload `AnonymizedDesignSignal` that goes to Global contains ONLY allowlist fields (`featureWeightDeltas`, `defectToFixPatterns`, `aggregatedQualityStats`) and does NOT contain raw screenshots/text, PII, `tenant_id`, source paths, exact prompt, raw `.fig`/`.canva` filenames. An attempt to carry through a private field → `AssertNoPrivateFields` signals, the sync is rejected/quarantine, nothing went to Global. (The same guarantee that G-09/G-10 give for the DPO leakage, here for the sync.)

- **Tests**
  - Unit: `RetrainOnDemandOrchestratorTests`: a mock of all dependencies, check of the order (ablation+fresh-load+continue-training BEFORE `UploadAsync`) and of all four outcomes `TrainingDecision`
  - Unit: `RetrainingCommandFlowControllerTests`: the continued training starts as a bounded train-command flow, does not perform auto-promote and does not publish the weights without `PromoteCandidate`
  - Unit: `RetrainingMetricsReviewViewTests`: the screen shows the `accuracy_delta`/held-out/speed/per-unit metrics, the lifecycle/no-shortcut statuses and `approval_authority_ok` in human-readable form; **additionally (improvement from codex, round 16) it checks that `uploadTarget`, `rollbackLocator`/`rollbackPlanRef` and `quarantineVisibilityRef` are shown in human-readable form before the promotion decision** (the architect sees the upload target, the rollback locator/plan and the visibility of the quarantine)
  - Unit: `RetrainResultAuditTrailCompletenessTests` (improvement from codex, round 16): after `RetrainOnDemandOrchestrator.RunAsync` the `RetrainResult.audit_trail` contains all mandatory fields (`approvedBy`, `approvalSourceKind`, `modelVersion`, `modelChecksum`, `cost`, `stopReason`, `datasetExportRef`, `uploadTarget`, `rollbackLocator`, `rollbackPlanRef`, `quarantineVisibilityRef`) non-empty for every outcome `TrainingDecision`; the absence of any field → the test fails
  - Unit: `TrainingApprovalAuthorityGateTests`: a current-session `approvalRef` is accepted; quoted/stale/historical refs are rejected, the publication does not happen
  - Unit (`AnonymizedDesignSignal` allowlist): the formed sync payload contains ONLY allowlist fields; raw screenshots/text, PII, `tenant_id`, source paths, exact prompt are absent
  - Unit (`PrivacyRedactionValidator.Redact`): at the input `PersonalSignalDraft` with private fields (source paths, raw screenshots, `tenant_id`) the output does NOT contain them; `AssertNoPrivateFields` → Ok
  - Negative (sync redaction): an attempt to put a private field into the sync payload → `AssertNoPrivateFields` Fail → the sync is rejected/quarantine, the record did not go to Global
  - Integration: a real database → build → filter → train → upload → a check of the version on the server
  - Negative: `held_out_score < MinHeldOutScore` → `uploaded = false`, the old checkpoint is intact
  - Negative: `count < MinNewRows` → an immediate `Fail`, the training is not started
  - E2E: the EXE starts → detects a new version → downloads it → works with the new weights
  - Continue-training: the training goes from the existing checkpoint, not from scratch (except for an explicit cold-start)
  - Fresh-load probe: import of the new checkpoint into a new instance of the machine BEFORE the promotion (order: the probe before `UploadAsync`)
  - Ablation (no-shortcut, separately from "without weights → not_ready"): `RunNoShortcutEval` on `heldOutWithoutSourceIds` → the accuracy does not hold on zeroed source/id; failure → `decision = Rollback`, there is no publication
  - Negative: fresh-load or continue-training failure → `decision = Rollback`, `uploaded = false`, the old checkpoint is active
  - **PASS_AS_HONEST_UNTRAINED_SCAFFOLD**: at `uploaded = false` (there are no valid weights) the EXE honestly returns `NOT_READY`, there is no deterministic stub answer
  - **PASS_AS_TRAINED_FEATURE**: after a successful `uploaded = true` the EXE gives a semantic answer with held-out numeric metrics

---

### Completion Gate of Phase 11 (Continued training on request + upload of the weights)

> Exit conditions of Phase 11 (sub-Phase 11.1 ST-11). All rows green → `phases_done += 1`, `done_phases += [Phase 11]`, transition to Phase 12.

- **11-G1 (bounded retrain command):** `RetrainingCommandFlowController` starts the continued training as a bounded train-command flow: without auto-promote, without a direct parent execution; `RetrainingMetricsReviewView` shows `accuracy_delta`/held-out/speed/per-unit + audit trail (`uploadTarget`/`rollbackLocator`/`rollbackPlanRef`/`quarantineVisibilityRef`) BEFORE the promotion decision.
- **11-G2 (order of the promotion + held-out gate):** the locator is updated only at `decision=PromoteCandidate` = `accuracy_delta>0` AND `held_out_score>=MinHeldOutScore` AND fresh-load PASS AND continue-training PASS AND no-shortcut PASS AND current-session authority PASS; at `PromoteCandidate` the `UploadAsync` uploaded the weights, the EXE at the next start receives `server_version>local_version` and pulls the new checkpoint through `LoadWeightsAsync(unitId, serverBaseUrl, localFallbackPath)`.
- **11-G3 (authority):** `approvalRef` is accepted only as a current-session user/architect/work-order ref; quoted/stale/historical → `approval_authority_ok=false`, `uploaded=false`, the locator is not touched.
- **11-G4 (the outcomes are observable + audit trail):** `Rollback`→`uploaded=false`, the old checkpoint is active; `Quarantine`→the weights are isolated; `Continue`→without a publication; `RetrainResult.audit_trail` is non-empty for every outcome.
- **11-G5 (sync allowlist-only, A-LM-08/G-21):** the sync Personal→Global carries ONLY allowlist fields (`featureWeightDeltas`/`defectToFixPatterns`/`aggregatedQualityStats`), without raw screenshots/text/PII/`tenant_id`/source paths/exact prompt; `AssertNoPrivateFields` blocks the sync at a residual private field → quarantine, it did not go to Global.
- **11-G6 (negative paths):** `count<MinNewRows` → an immediate `Fail`, the training is not started; `held_out_score<MinHeldOutScore` or fresh-load/continue-training/no-shortcut failure → `Rollback`, `uploaded=false`, the old checkpoint is intact.
- **11-G7 (two passes):** honest = `uploaded=false`/no valid weights → the EXE honestly gives `NOT_READY`, there is no stub; trained = after `uploaded=true` → a semantic answer with held-out numeric; E2E: the EXE starts → detects the new version → downloads it → works with the new weights.
- **11-G8 (docs-sync, G-20):** `docs/COMPONENT-INTERFACES.md` (`IRetrainOnDemandOrchestrator`) + `docs/ARCHITECTURE.md` (lifecycle/locator/EXE-runtime/promotion endpoint; PrivacyRedactionValidator/AnonymizedDesignSignal) + `docs/SUBPROJECT-MAP.md` + `docs/DECISIONS-LOCKED.md` (if there is a decision) are updated in the slice.

---

## Phase 12: Production controls + documentation + final acceptance

> **Phase 12** is the final one: production controls (R-20), documentation/guides/runbooks sync, the coverage matrix and the target-outcome e2e. Sub-Phases: 12.1 test strategy by phases · 12.2 Checks (discovery/diagram/R-20) · 12.3 Anti-Hidden-Determinism · 12.4 DOC-deliverables · 12.5 governance block · 12.6 coverage matrix · 12.7 target-outcome · 12.8 strengthenings (codex index). The anchors "Stage-4/5", `Check 17/18/19`, `DOC-01..06`, `G-01..G-31` and the matrices are kept as stable names of sections.

### Phase 12 · sub-Phase 12.1: Test strategy by phases (former Stage-4)

> The rows of the table correspond to the actual decomposition ST-1..ST-11 (= sub-Phases 2.1..11.1) of this
> document (see the headings above: ST-1 clients, ST-2 FLOW-47, ST-3 EXE+API,
> ST-4 Teacher rendering, ST-5 Teacher comparison+AI judge, ST-6 improvement cycle,
> ST-7 SQL DB, ST-8 building of the DPO, ST-9 DPO panel, ST-10 training,
> ST-11 continued training). This is a summary index; the detailed blocks "Tests" inside every
> ST stay the source of truth.

| ST | unit | integration | e2e/host | qa/ux | negative | untrained-honesty | trained-acceptance | regression | docs-sync (G-20) |
|----|------|-------------|----------|-------|----------|-------------------|--------------------|------------|------------------|
| ST-1 Integration of the clients | ✓ building of the submit request to the public xiigen-platform | ✓ POST to a mock of the public platform (msw) + job-polling | △ only a mock of the public platform (msw): the real end-to-end path is covered by the runtime-e2e in ST-6 | ✓ labels/error codes of the client | ✓ broken html/css, no answer; boundary: the client does not hit the internal FLOW-47 (§1.1/G-23) | — | — | ✓ at a refactoring | — (cross-repo clients; there is no trigger of llm_mvp_core docs) |
| ST-2 Internal intake FLOW-47 | ✓ internal intake handler + JobStatusStore | ✓ internal intake/EXE call, defence-in-depth auth | ✓ the real endpoint of FLOW-47 (internal intake; JobStatusStore→completed) | ✓ labels/error codes | ✓ EXE down/timeout→JobStatusStore=failed; boundary: there is no public client endpoint (§1.1/G-23) | — | — | ✓ | ✓ ARCHITECTURE.md the node platform→FLOW-47→core (cross-repo docs are in the repo of FLOW-47/the platform) |
| ST-3 EXE + API (Critic/Improver) | ✓ Flow with a mock repository → not_ready | ✓ EXE HTTP endpoint (POST→JSON), DI (mock units) | △ EXE HTTP endpoint with mock units: the real end-to-end runtime path is covered by the runtime-e2e in ST-6 | ✓ status labels of ConversionResponse | ✓ an invalid JSON → HTTP 400 error | ✓ without weights → not_ready, not a deterministic mock score | ✓ ablation (with weights a semantic answer vs without weights not_ready) + e2e through the real EXE with trained weights; held-out+fresh-load+continue-training through ST-10/ST-11 (the same Critic/Improver) | ✓ | ✓ COMPONENT-INTERFACES (contracts) + SUBPROJECT-MAP (domain+Host) + ARCHITECTURE (node+flow adapter) + CLAUDE QuickRef |
| ST-4 Teacher: render-QA | ✓ mock Playwright → 4 screenshots | ✓ real Chromium → 4 PNG | — | ✓ RenderQaReport: screenshot.png/dom.json/layout-bounds.json/computed-styles.json/asset-report.json on fixed paths for 4 viewports (5 artifacts, round 9) + CSS verification (the same HTML + 2 CSS → a different computed-style/screenshot SHA-256) | ✓ broken/empty HTML → Warnings, not a crash | — (deterministic eval instrument) | — | ✓ | ✓ SUBPROJECT-MAP status (Teacher/Playwright .csproj) + ARCHITECTURE (Teacher eval-only) |
| ST-5 Teacher: comparison + AI judge | ✓ branching threshold/budget (mock diff+judge); the key through ITenantKeyProvider | ✓ a real pixel-diff on identical PNG ≈ 1.0 | — | — | ✓ reference_missing; budget=0 → 0 external calls; tenant-key isolation (A≠B); master-key in training; tenant-key missing → TENANT_KEY_MISSING without a fallback (G-22) | — (deterministic eval instrument of labelling) | — | ✓ | ✓ SUBPROJECT-MAP status + ARCHITECTURE (TeacherLabelVerdict labeling-only, boundary of the type; ITenantKeyProvider) |
| ST-6 Improvement cycle (Flow) | ✓ contract ExecuteAsync, stop conditions | ✓ the chain Critic→Improver→Teacher | ✓ end-to-end runtime-e2e: client→real FLOW-47→real EXE→Flow→HTML, without mock layers (plus the Flow level: a bad HTML → accuracy ≥ the threshold) | ✓ labels of the steps of the cycle | ✓ budget=0 / maxIterations / no weights → not_ready | ✓ the scaffold is honestly not_ready, without deterministic substitutions | ✓ the cycle improves on the trained Critic/Improver | ✓ | ✓ COMPONENT-INTERFACES (ImprovementLoopResult) + ARCHITECTURE (flow adapter 15.OrchestratorModel) + SUBPROJECT-MAP status |
| ST-7 SQL DB of the results | ✓ mock IDbConnectionFactory, parameters of the SP (+ @RequestingTenantId/@IsMasterContext) | ✓ a real test DB: insert+select round-trip; master cross-tenant selection | — | — | ✓ without tenant_id → Fail; a wrong verdict → caught; tenant-isolation/RLS: a request tenant=A (not master) does not give out rows of B (G-22/ST-7) | ✓ scaffold: GetDpoRows is empty + TRAINING_DATA_NOT_YET_COLLECTED | — | ✓ | ✓ COMPONENT-INTERFACES (IConversionResultRepository) + SUBPROJECT-MAP (Infrastructure store) |
| ST-8 Building of the DPO | ✓ the pair chosen/rejected, usefulness_score | ✓ from the SQL source, source-disjoint held-out | — | — | ✓ empty/duplicating/near-miss; tenant-isolation: the Personal build of A does not include rows of B, a cross-tenant Global build only by the master (RLS ST-7) | — (not a trainable runtime unit; the block "Tests" has empty-DB honesty: an empty DB → `DATASET_EMPTY`) | — (not a trainable runtime unit; the block "Tests" has data-volume acceptance: ≥100 rows → `critic_pair_count`/`improver_pair_count ≥ 50`) | ✓ | ✓ COMPONENT-INTERFACES (IDpoDatasetBuilder) + SUBPROJECT-MAP (LocalTraining) + HOW-TO-USE-SKILLS (3 guides dcm-*) |
| ST-9 DPO panel (local UI) | ✓ component of the panel | ✓ API calls to the DPO layer | ✓ e2e host (local UI) | ✓ human-readable labels, accessible names/accessibility (tab-order, keyboard), correctness of layout/bounds, no internal ids on the primary path | ✓ errors without internal jargon, an empty set | — (not a trainable runtime unit; the block "Tests" has empty-data honesty: "The data have not been collected yet") | — (not a trainable runtime unit) | ✓ | ✓ docs/projects index (the new local UI) + SUBPROJECT-MAP (LocalTraining UI) |
| ST-10 Training + lifecycle | ✓ TrainBatchAsync, manifest+locator | ✓ lifecycle user/cache→repo/common, export/import | ✓ fresh-load probe through the real host | ✓ the status of the training is clear to the user | ✓ a broken checkpoint/version, no data | ✓ before the training honestly not_ready | ✓ checkpoint+held-out+ablation+continue-training | ✓ | ✓ ARCHITECTURE (lifecycle/manifest/locator/runner output) + COMPONENT-INTERFACES (A-LM-02, manifest) + SUBPROJECT-MAP + DECISIONS-LOCKED (if there is a decision) |
| ST-11 Continued training on request + upload | ✓ resume from a checkpoint, upload of the weights; AnonymizedDesignSignal allowlist + PrivacyRedactionValidator.Redact | ✓ continue-training on top of the loaded checkpoint | ✓ e2e continued training→upload→fresh-load | ✓ the status of the continued training/upload is clear | ✓ no base checkpoint, a conflict of versions; sync redaction: a private field in the sync → AssertNoPrivateFields Fail → quarantine, it did not go to Global (G-21) | ✓ before the upload not_ready if the weights are invalid | ✓ the further trained weights give metrics + ablation | ✓ | ✓ COMPONENT-INTERFACES (IRetrainOnDemandOrchestrator) + ARCHITECTURE (lifecycle/locator/EXE-runtime/promotion endpoint; PrivacyRedactionValidator/AnonymizedDesignSignal) + SUBPROJECT-MAP + DECISIONS-LOCKED (if there is a decision) |

> **Legend of the symbols of the table.** `✓`: the layer is covered by a test in the authoritative block "Tests" of this ST. `—`: the layer is not applicable/not required. `△`: the layer is covered only at a narrow/mock level in the ST itself (not the real end-to-end path); the real end-to-end runtime path for ST-1 and ST-3 is closed by a separate end-to-end runtime-e2e in ST-6 (client→real FLOW-47→real EXE→Flow→HTML, without mock layers between the host and the core). The e2e/host column of every ST is brought into line with its block "Tests": ST-1 (msw/mock endpoint) and ST-3 (mock units) by themselves do not give an end-to-end e2e and are marked `△`; the real endpoint of FLOW-47 is the final gate of ST-2, the real end-to-end path is ST-6.

**Rule 1.** The trainable ST-3 (Critic/Improver through the EXE), ST-6 (the improvement cycle on the same Critic/Improver), ST-10 (training) and ST-11 (continued training) must have BOTH passes: `PASS_AS_HONEST_UNTRAINED_SCAFFOLD` (the scaffold honestly reports `not_ready`, there is no deterministic masquerade, a test proves the absence of a hidden BM25/dict/regex as a runtime authority) AND `PASS_AS_TRAINED_FEATURE` (checkpoint + held-out numeric metrics + ablation + fresh-load probe + continue-training probe + e2e through the real host). For ST-3 and ST-6 (the Flow consumers of the same Critic/Improver) the full trained-lifecycle held-out+fresh-load+continue-training is proven in ST-10/ST-11; their own trained pass = ablation (accuracy from the weights and not from a deterministic signal) + e2e with trained weights, with an explicit cross-reference to ST-10/ST-11 in their blocks "Tests". ST-8 (building of the DPO) is not a trainable runtime unit, therefore its two passes have the form of a data-stage: honest = an empty DB → `DATASET_EMPTY` (the JSONL is not saved), acceptance = data-volume ≥100 rows → `critic_pair_count`/`improver_pair_count >= 50`, `held_out_count >= 50` for `unitTarget`, `leakage_count = 0` (this is exactly the set `ST-3,6,8,10,11` from G-09; ST-8 is counted as dataset-acceptance, not as checkpoint-acceptance). ST-4 and ST-5 (Teacher) are deterministic eval instruments of data labelling and not trainable units and not runtime-authority, therefore the double pass does not apply to them (untrained-honesty in their rows is marked with a dash).

**The matrix of ownership of ablation/two-PASS by ST (a per-ST audit and not only the text of Rule 1).** Every trainable ST explicitly owns its passes and inherits the rest by cross-reference, so that the coverage of two-PASS is checkable row by row:

| ST | honest-untrained pass (owns) | trained pass: what it OWNS locally | trained pass: what it INHERITS (cross-ref) | ablation(s) of this ST |
|----|--------------------------------|-----------------------------------|-------------------------------------------|----------------------|
| ST-3 (Critic/Improver through the EXE) | OWNS: scaffold → `not_ready`, no BM25/dict/regex (test) | OWNS: ablation "without weights → not_ready" + e2e with trained weights through the real EXE | INHERITS held-out numeric + fresh-load + continue-training from ST-10/ST-11 (the same Critic/Improver) | no-weights honesty ablation (own) |
| ST-6 (the improvement cycle on the same Critic/Improver) | OWNS: scaffold → `not_ready` at iteration 1, without deterministic substitutions | OWNS: **no-passthrough pixel-diff ablation** (accuracy from weights+KNN, a zeroed pixel-diff does not change the verdict) + e2e FinalAccuracy ≥ 0.8 | INHERITS held-out + fresh-load + continue-training from ST-10/ST-11 | no-passthrough pixel-diff ablation (own); no-weights honesty (own) |
| ST-8 (building of the DPO) | OWNS (data-stage): an empty DB → `DATASET_EMPTY` | OWNS (data-stage acceptance): ≥100 rows → `critic_pair_count`/`improver_pair_count ≥ 50`, `held_out_count ≥ 50`, `leakage_count=0` | — (not a runtime unit; checkpoint-acceptance does not apply) | source-disjoint/leakage gate (own; not a model ablation) |
| ST-10 (training + lifecycle) | OWNS: before `TrainBatchAsync` → `TRAINING_RUNNER_MISSING`, there is no deterministic answer | OWNS IN FULL: checkpoint + held-out numeric + **no-shortcut ablation on `heldOutWithoutSourceIds`** + fresh-load probe + continue-training probe + e2e | — (the source of the lifecycle evidence for ST-3/ST-6) | **no-shortcut ablation (own; separately from no-weights and from the ST-6 no-passthrough)** + no-weights ablation (own) |
| ST-11 (continued training on request) | OWNS: before the upload `not_ready` if the weights are invalid | OWNS: continue-training on top of the loaded checkpoint + held-out + ablation + upload by the gate | reuses the lifecycle probes/ablation of ST-10 (without duplication of code) | no-shortcut ablation (reuse ST-10) + held-out regression gate (own) |

> The three DIFFERENT ablations are not mixed up: (1) **no-weights** (without a trained state → `not_ready`/degradation) is the honesty pass, owned by ST-3/ST-6/ST-10/ST-11; (2) **no-shortcut** on `heldOutWithoutSourceIds` (the accuracy does not hold on zeroed source/id) is owned by ST-10, reused by ST-11; (3) **no-passthrough pixel-diff** (Critic accuracy from the weights, not from the forwarded pixel-diff of the Teacher) is owned by ST-6. Every trainable ST has BOTH passes of two-PASS (`PASS_AS_HONEST_UNTRAINED_SCAFFOLD` + `PASS_AS_TRAINED_FEATURE`); the Teacher (ST-4/ST-5) is eval-only, two-PASS does not apply (dash).

**Rule 2.** The host ST-2: e2e is mandatory through the real endpoint FLOW-47; a helper call or a PowerShell script without a real HTTP host is a narrow intermediate evidence base, not the final gate.

**Rule 3.** The UI ST-9: ux-automation checks the human-readable labels and error messages, accessible names, the absence of internal ids/codes on the primary path to the user, the correctness of layout/bounds.

**Rule 4 (docs-sync, documentation-follows-code / G-20).** Every ST that changes contracts, lifecycle, manifest, runner output, registry/flow adapter, a subproject (`.csproj`) or adds a skill guide must in the same slice update the canonical docs by the Maintenance Map `documentation-sync-SKILL` (see the sub-step "Documentation" inside the ST, the source of truth) and list them in the commit message (Rule 6/G-17). The column `docs-sync (G-20)` records the target docs files of every ST; `—` stands only where there is no trigger of llm_mvp_core-docs (cross-repo ST-1, partly ST-2). "I will update the docs later"/post-commit-cleanup = failure of the slice (CLAUDE.md "Do not claim done while known documentation drift remains"). The work order of the corresponding ST must carry the loaded skill `documentation-sync-SKILL`.

**The row Check 19 (cross-cutting, R-20: production controls / security boundary).** This axis is not tied to one ST, therefore it is not a row of the ST table above but a separate cross-cutting row of the test strategy (the source of truth is Stage-5 → Check 19). The layers of coverage by the same columns:
- **integration/negative (security):** auth of the internal seam: `InternalDesignConversionServiceAuthTests`, `InternalDesignConversionTenantIsolationTests`, `InternalDesignConversionIdempotencyReplayTests`, `InternalDesignConversionRateLimitTests`, `InternalDesignConversionDirectCallerForbiddenTests`; access to artifacts: `ArtifactAccessPolicyAuthorizedReadTests`, `ArtifactAccessPolicyCrossTenantDeniedTests`, `ArtifactSignedUrlExpiryTests`, `ArtifactPathTraversalDeniedTests`, `ArtifactNoRawPathExposureTests`; license: `LicenseAndDataUseGateUnlicensedRejectionTests`, `LicenseAndDataUseGateQuarantineTests`, `ExternalCorpusAllowlistTests`; provider/keys: `ProviderSecurityGateSecretManagerOnlyTests`, `ProviderSecurityGateSecretLogLeakageTests`, `ProviderSecurityGateOutboundPayloadRedactionTests`, `ProviderSecurityGatePayloadHashRefOnlyTests`; cost: `CostBudgetLedgerOverrunDenialTests`, `CostBudgetLedgerFallbackAccountingTests`, `CostBudgetLedgerPersistenceTests`, `CostBudgetLedgerIdempotencyReplayTests`; observability: `DcmTelemetryRequiredFieldsTests`, `DcmTelemetryMetricNamesTests`, `DcmObservabilityRedactionTests`.
- **umbrella/regression:** `ProductionControlsGateTests` (aggregator) is green.
- **docs-sync (G-20):** ARCHITECTURE/COMPONENT-INTERFACES are updated when the contracts `InternalDesignConversionAuthGate`/`ArtifactAccessPolicy`/`LicenseAndDataUseGate`/`ProviderSecurityGate`/`CostBudgetLedger`/observability appear.
- **binding to my architecture:** secret provider → `ITenantKeyProvider`/`TenantSecretResolver` (ST-5), cost ledger → LocalTeacher/QA path (runtime `externalAiCalls=0`), license gate → LocalTeacher/DPO sources; tenant-RLS (ST-7), privacy-redaction (ST-11) and key-isolation (ST-5) of my plan do not change.

---

## Phase 12 · sub-Phase 12.2: Checks and cross-cutting controls (former Stage-5; Check 17/18/19)

> This section is added from the codex version. All Checks/sections below are `PLAN-ONLY`; the exact paths inside the platform repositories are marked `UNKNOWN_UNTIL_DISCOVERY` (recorded by Check 17) and are not invented.

### Check 17: Reference coverage + Pre-Execution Discovery Gate (improvement 9)

**Reference coverage table.** Every reference folder of the task is tied to ST/deliverable, so that the coverage of Luba's sources is provable.

| Reference source | ST / deliverable | What the executor must extract |
|---|---|---|
| Small model racional | §0/§1/§5 (Critic/Improver as ILogicalUnit), ST-3/ST-6 | the pattern of a small trainable model (features+KNN+weights), the boundaries of the levels of the hierarchy |
| Language translate learning | §1 (TranslationDomain as the reference), ST-10 | training lifecycle, checkpoint/manifest/continue-training, DPO format |
| Local wiki learning | §2/§3 (42.ProjectWikiDomain reference), ST-3 | Bootstrap ILogicalUnit → trainable replacement, registry/locator |
| Extensions | ST-1, R-06/R-17, §1.1 | a thin client: only submit+job-polling, without ML logic |
| Documentation learning | ST-3..ST-11 sub-steps "Documentation", G-20 | documentation-follows-code in the same slice |
| Planning sessions | the whole plan (Part A §0–§5, governance) | the format of a readable plan, Part A completeness |
| xiigen-platform | §1.1, ST-1, Check 17 discovery gate | the public submit/job-polling addressee; the exact paths: discovery gate |
| xiigen-flows | §1.1, ST-2, §2 Block 3 | the internal intake FLOW-47 behind the public boundary |
| FigmaToCode | ST-1, §3 Block E | a deterministic converter; designTree as it is |
| CanvaToCode | ST-1, §3 Block E | a deterministic converter; designTree as it is |

**Pre-Execution Discovery Gate.** Since the plan moved to the public `xiigen-platform` as the addressee of the clients, the exact controller/route/middleware of the platform and of the internal FLOW-47 are unknown and are NOT invented. Before writing any platform/flows code the executor must create `docs/discovery/dcm-platform-endpoint-location.md` with the following fields: `endpoint_file_path`, `routing`, `auth-middleware`, `openapi`, `tests`. `PlatformEndpointDiscoveryGateTests` blocks the slice of platform/flows code until this discovery document is filled with the actual paths (and not `UNKNOWN`). This closes the risk of invented paths in the platform repository.

### Check 18: Diagram index + per-ST UML/discovery refs (improvement 14)

The named diagram index is defined in §0.1 (`DCM-UML-00`, `DCM-MMD-01..04`). This is the governing rule: every ST carries two reference lines, and the work order of the executor inherits them and extends them if needed:
- **UML/diagram ref (Check 18):** which diagram of §0.1 covers the given ST (for example, ST-1/ST-2 → `DCM-MMD-01`/`DCM-MMD-02`; ST-3 → `DCM-MMD-01`+`DCM-UML-00`; ST-4/ST-5/ST-6 → `DCM-MMD-03`; ST-7/ST-8/ST-9/ST-10/ST-11 → `DCM-MMD-04`; all classes → `DCM-UML-00`).
- **Code refs / discovery gate (Check 18):** known `file:line` (for the llm_mvp_core references of §3) OR `UNKNOWN_UNTIL_DISCOVERY` (for platform/flows paths, until Check 17). An unknown is marked explicitly as `blocked` and is not invented.

> **Pre-binding per stage (compare round 18, references-discovery).** These two lines are no longer postponed to the work order: they are **pre-filled directly in every block ST-1..ST-11** (the sub-lines "UML/diagram (Check 18)" and "Code refs / discovery gate (Check 18)" right after the sub-line "Documentation"). Every ST front-loads the known `file:line` references from its own §3 Blocks A–F that it reuses, and explicitly marks the platform/flows paths as `UNKNOWN_UNTIL_DISCOVERY` (`blocked` by Check 17): a mirror of the codex approach "every stage shows which references it consumes and which exact paths are still blocked". The centralized Check 18 stays the governing rule; the per-ST lines are its instantiation, and the work order inherits them (and does not invent them anew).

> My table of simulations for all connections of §0 (richer in data-flow) is kept; the diagram index §0.1 gives additional named flow/sequence references on top of it.

### Check 19: Production controls / security boundary (improvement 5)

> `PLAN-ONLY` section of cross-cutting controls. Adapted to the architecture of DCM: the secret provider refers to my `ITenantKeyProvider`/`TenantSecretResolver` (it is not duplicated); the license gate is tied to the LocalTeacher/DPO sources (CLAUDE.md license/source gate); the cost ledger is tied to the LocalTeacher/QA budget (NOT to runtime: at runtime `externalAiCalls=0`). One may start with a subset (internal-API auth + artifact access + license + cost ledger), marking the rest as cross-cutting controls. The registry row is **R-20**.

> **Depth of the named tests (compare round 1, e2e-coverage).** This is an addition from codex Check 19: each of the 6 subsystems gets 4–5 concrete named test families (and not one umbrella test), and `ProductionControlsGateTests` stays the umbrella aggregator. This is the only axis where the end-to-end pipeline on the step "special DB/security" was worked out by me in less depth than by codex; tenant-RLS (ST-7, `usp_GetDpoRows` with `@RequestingTenantId/@IsMasterContext`), privacy-redaction (`PrivacyRedactionValidator`/`AnonymizedDesignSignal`, ST-11) and key-isolation (`ITenantKeyProvider`/`TenantSecretResolver`, ST-5) of my plan are kept as they are: the details below are tied to them and do not replace them.

| # | Subsystem | What it does | Named test families (codex depth) + the umbrella one |
|---|---|---|---|
| 1 | `InternalDesignConversionAuthGate` | Protection of the internal seam `POST /internal/design-conversion/evaluate`: mTLS/signed token between FLOW-47 and the core, check of tenant/job ownership, idempotency replay, rate-limit; **a direct call by the client/platform is forbidden** (§1.1 Forbidden ownership) | `InternalDesignConversionServiceAuthTests`, `InternalDesignConversionTenantIsolationTests`, `InternalDesignConversionIdempotencyReplayTests`, `InternalDesignConversionRateLimitTests`, `InternalDesignConversionDirectCallerForbiddenTests` (+ umbrella `InternalDesignConversionAuthGateTests`) |
| 2 | `ArtifactAccessPolicy` | Access to the artifacts (ST-7 ArtifactRef) is tenant-scoped; signed/expiring URL; ban on path traversal; audit | `ArtifactAccessPolicyAuthorizedReadTests`, `ArtifactAccessPolicyCrossTenantDeniedTests`, `ArtifactSignedUrlExpiryTests`, `ArtifactPathTraversalDeniedTests`, `ArtifactNoRawPathExposureTests` (+ umbrella `ArtifactAccessPolicyTests`) |
| 3 | `LicenseAndDataUseGate` | Provenance of the license of the source; allow/deny/quarantine before DPO/training/provider (tied to the LocalTeacher/DPO sources, CLAUDE.md license/source gate: MIT/Apache-2.0 preferred, private/user: adaptive only) | `LicenseAndDataUseGateUnlicensedRejectionTests`, `LicenseAndDataUseGateQuarantineTests`, `ExternalCorpusAllowlistTests` (the provenance fields and the behaviour of allow/deny/quarantine are in subsection (b) below) (+ umbrella `LicenseAndDataUseGateTests`) |
| 4 | `ProviderSecurityGate` | The keys of the providers (ST-5) only through a secret manager (`ITenantKeyProvider`/`TenantSecretResolver`, NOT appsettings); outbound redaction allowlist; persisting of hash/ref, not raw | `ProviderSecurityGateSecretManagerOnlyTests`, `ProviderSecurityGateSecretLogLeakageTests`, `ProviderSecurityGateOutboundPayloadRedactionTests`, `ProviderSecurityGatePayloadHashRefOnlyTests` (+ rotation of `kid`/secret-version; persisting of `providerPayloadHash`/`redactionTraceRef`/`rawProviderResponseRef`) (+ umbrella `ProviderSecurityGateTests`) |
| 5 | `CostBudgetLedger` | Accounting of the cost of the external AI judge in the LocalTeacher/QA path; denial at an overrun; fallback accounting; idempotency replay (NOT in runtime: runtime `externalAiCalls=0`) | `CostBudgetLedgerOverrunDenialTests`, `CostBudgetLedgerFallbackAccountingTests`, `CostBudgetLedgerPersistenceTests`, `CostBudgetLedgerIdempotencyReplayTests` (the full field schema of the ledger is in subsection (a) below) (+ umbrella `CostBudgetLedgerTests`) |
| 6 | Structured observability | Structured logs/traces with redaction (no raw screenshots/PII/secrets/tenant_id in the logs); the named span/metric are in subsection (c) below | `DcmTelemetryRequiredFieldsTests`, `DcmTelemetryMetricNamesTests`, `DcmObservabilityRedactionTests` (+ umbrella `ProductionControlsGateTests`) |

**(a) The field schema of `CostBudgetLedger`** (accounting of the cost of the external AI judge in the LocalTeacher/QA path; at runtime `externalAiCalls=0`, therefore the ledger is written only on the path of training/labelling, not in the client runtime):

`costLedgerId`, `correlationId`, `requestId`, `jobId`, `tenantId`, `userId`, `tier`, `providerName`, `providerModel`, `resolvedKeyId`, `keyScope` (`tenant` | `master`), `loopName`, `loopIteration`, `operationKind` (`render` | `diff` | `judge` | `dpo_export` | `training` | `promotion`), `budgetBefore`, `estimatedCost`, `actualCost`, `budgetAfter`, `currency`, `providerCallId`, `fallbackFromProviderCallId`, `fallbackToProviderCallId`, `idempotencyKey`, `payloadHash`, `policyTraceRef`, `decision` (`allow` | `deny` | `fallback` | `quarantine` | `replay`), `decisionReason`, `createdAt`.
`resolvedKeyId`/`keyScope` stamp WHICH key (a stable id, NOT the secret) and under which scope (`tenant`/`master`) was resolved through `ITenantKeyProvider` for this call: this operationalizes G-22 in the audit: for a runtime row of tenant A `keyScope=tenant` and `resolvedKeyId` = the id of key A (NOT B, NOT the master); for the training path `keyScope=master`. `TenantKeyLedgerStampTests`: rows of different tenants carry different `resolvedKeyId`, not a single runtime row carries the master-`resolvedKeyId`. `policyTraceRef` refers to my `PolicyTraceWriter`/`DesignTierPolicy` trace (improvement 6): `tier`/`loopName`/`loopIteration` are compared with `LoopBudgetTracker` (the budget of the cycle is from the tariff, not a signal of quality, G-07). Tests: `CostBudgetLedgerOverrunDenialTests` (overrun → `decision=deny`), `CostBudgetLedgerFallbackAccountingTests` (the provider fallback is accounted through `fallbackFrom/ToProviderCallId`), `CostBudgetLedgerPersistenceTests` (the row is persisted with the full schema), `CostBudgetLedgerIdempotencyReplayTests` (a repeat by `idempotencyKey` → `decision=replay`, without a double charge).

**(b) The provenance fields of the license (`LicenseAndDataUseGate`)** + the behaviour of allow/deny/quarantine (tied to the LocalTeacher/DPO sources and the CLAUDE.md license/source gate):

the mandatory provenance fields of the source: `licenseSource`, `licenseType`, `licenseUrlOrRef`, `licenseCapturedAt`, `sourceOwner`, `datasetOrigin`, `usageScope`, `tenantConsentRef`, `dataUsePolicyVersion`, `licenseReviewStatus`.
Behaviour: `allow`: MIT/Apache-2.0 (or a source explicitly approved by Luba) with filled-in provenance fields and `licenseReviewStatus=approved` → the row goes to common-DPO/training; `deny`: the license is absent/unknown or GPL/unknown without approval → the source is not used; `quarantine`: private/user material (`usageScope=private-user`) → only the adaptive leg of the user, not common-training (CLAUDE.md: private prompts/chats/local files → adaptive user leg, not common without redaction+approval). Tests: `LicenseAndDataUseGateUnlicensedRejectionTests` (no/unknown license → `deny`), `LicenseAndDataUseGateQuarantineTests` (private-user → `quarantine` in the adaptive leg), `ExternalCorpusAllowlistTests` (an external corpus only from the allowlist of MIT/Apache sources with the provenance fields).

**(c) Observability: named span/metric + redaction denylist:**

OpenTelemetry span names: `dcm.public.submit`, `dcm.flow47.job`, `dcm.internal.evaluate`, `dcm.render.viewport`, `dcm.diff.compare`, `dcm.judge.provider`, `dcm.loop.iteration`, `dcm.dpo.export`, `dcm.training.run`, `dcm.promotion.gate`, `dcm.artifact.read`.
Metric names: `dcm_request_total`, `dcm_request_duration_ms`, `dcm_job_status_total`, `dcm_render_duration_ms`, `dcm_render_failure_total`, `dcm_judge_provider_calls_total`, `dcm_judge_provider_cost_total`, `dcm_loop_iterations_total`, `dcm_loop_stop_reason_total`, `dcm_dpo_rows_exported_total`, `dcm_training_duration_ms`, `dcm_training_pairs_per_second`, `dcm_promotion_decision_total`, `dcm_artifact_access_denied_total`, `dcm_cost_budget_denied_total`.
Redaction denylist (never gets into logs/traces/span attributes): PII; secrets; bearer tokens; provider credentials; raw local paths; signed URLs; screenshot bytes; DOM snapshots; raw provider payloads; full HTML/CSS; unlicensed source data. (Compatible with my privacy boundary of ST-11: `tenant_id`/raw screenshot/source path/exact prompt are not logged, just as in the sync redaction G-21.)
Tests: `DcmTelemetryRequiredFieldsTests` (the mandatory attributes of the spans/metrics are present), `DcmTelemetryMetricNamesTests` (the names of the metrics = the list above), `DcmObservabilityRedactionTests` (not a single field from the denylist leaks into the telemetry).

**Gate B (Check 19):** `ProductionControlsGateTests` (umbrella) + the per-subsystem named test families from the table and from subsections (a)/(b)/(c) are green; the internal seam is not directly accessible to the client/platform; keys only through a secret manager (`ITenantKeyProvider`/`TenantSecretResolver`); the license gate blocks non-MIT/Apache without approval (private-user → quarantine into the adaptive leg); `CostBudgetLedger` denies an overrun with the full field schema and idempotency replay; observability: named span/metric with the redaction denylist. The registry row is **R-20**.

### Phase 12 · sub-Phase 12.3: Anti-Hidden-Determinism Boundary (improvement 10): an extension of the Hidden Determinism Guard

> It extends the existing Hidden Determinism Guard (see "Strengthening of the governance") with two explicit tables and a forbidden-invariants rule. It directly strengthens R4/R-15 and formalizes the role of Critic/Improver as evidence and NOT authority. It is merged with the existing Guard (an extension, not a duplicate).

**Deterministic-owned (each with a mandatory gate):**

| Mechanism | Where it lives | Mandatory gate |
|---|---|---|
| render (Playwright, ST-4) | Teacher eval | ST-4 Gate B (artifacts; does not compute accuracy) |
| diff / pixel-diff (ST-5) | Teacher labeling | type-boundary + no-passthrough ablation (ST-6) |
| routing (Pair leg selection, §5) | EXE | §5 rule of selecting the leg (deterministic) |
| tier budget (ST-6) | EXE/Policy | G-07 negative (tariff ≠ quality) |
| DB / RLS / ArtifactRef (ST-7) | Infrastructure | tenant-isolation + ArtifactRef verify tests |
| privacy redaction (ST-11) | Privacy | G-21 (AssertNoPrivateFields) |
| validation / proposal gate (ST-6 K3) | Flow | ImproverProposalValidator accept/quarantine test |
| upload / promotion (ST-10/ST-11) | Gates | PromotionGate: upload only at PromoteCandidate |
| paths / quarantine / tombstone (ST-7) | Infrastructure | ArtifactRetentionLifecycle test |
| best-candidate / rollback (ST-6 K4) | Flow | DeterministicBestCandidateSelector + rollback test |
| auth (internal seam, Check 19) | AuthGate | InternalDesignConversionAuthGateTests |

**Learned-owned (does NOT own auth/storage/routing/promotion):**

| Mechanism | Level | Limitation |
|---|---|---|
| Pair (Personal+Global) | ILearningMachinePair | does not decide auth/storage/promotion |
| Flow (Critic→Improver loop) | ILogicalFlow | does not own the sequencing authority over upload/quarantine (this is a deterministic gate) |
| CriticUnit | ILogicalUnit | gives accuracy/defects as evidence, NOT the label chosen/rejected and not an upload decision |
| ImproverUnit | ILogicalUnit | PROPOSES a proposal, does NOT select the final one/rollback (K3/K4) |
| DPO (dataset/training) | ILearningMachine | does not own paths/quarantine/promotion: these are deterministic gates |

**Forbidden-invariants rule.** A trainable model (Critic/Improver/Pair/Flow/DPO) does NOT decide budget, quarantine, auth, paths, upload, rollback, promotion without passing the corresponding deterministic gate. Gate B of this invariant: the privacy (G-21) / schema (ST-7) / quarantine (ST-4/ST-7/ST-8) / promotion (ST-10/ST-11) / no-shortcut (ST-10) tests are green; not a single trainable unit is the final authority over the listed decisions.

### Phase 12 · sub-Phase 12.4: Documentation deliverables as a separate gate (DOC-01..06, improvement 13)

> It merges both lines: per-ST docs-sync (canonical repo docs: COMPONENT-INTERFACES/SUBPROJECT-MAP/ARCHITECTURE/HOW-TO-USE-SKILLS; it is kept, see the sub-steps "Documentation" and Rule 4) **plus** the new block of product DOC-deliverables (api/runbooks/contracts/integration/ui/discovery docs) with Gate B on the match of the names endpoint/schema/test.

| DOC-ID | Deliverable (doc files) | What it must cover | Gate B proof |
|---|---|---|---|
| DOC-01 | API docs (public `xiigen-platform`: submit + job-polling) | endpoint names, status model queued/running/succeeded/failed/not_ready | `DocumentationApiSchemaSyncTests`: the names of the endpoints/schemas match the code |
| DOC-02 | Internal integration docs (FLOW-47 ↔ EXE `/internal/...`) | the internal seam, ConversionEexClient, JobStatusStore | `DocumentationContractNameTests`: the names of the contracts match |
| DOC-03 | Runbooks (train/retrain/promote/rollback) | order of the promotion, fresh-load/continue-training, rollback | `DocumentationRunbookSmokeTests`: the steps correspond to ST-10/ST-11 |
| DOC-04 | Contracts docs (DpoPair/DpoExportRun/ArtifactRef/JudgeResponse) | fields of the canonical vector §4, reproducible export, ArtifactRef lifecycle | `DocumentationContractNameTests` |
| DOC-05 | UI docs (panel of the architect ST-9) | labels/accessible names/badges/filters/comparison-images | `DocumentationCoverageTests` |
| DOC-06 | Discovery docs (`dcm-platform-endpoint-location.md`, Check 17) | endpoint_file_path/routing/auth/openapi/tests | `DocumentationPlatformDiscoveryGateTests` |

**Gate B (DOC):** `DocumentationCoverageTests`, `DocumentationContractNameTests`, `DocumentationApiSchemaSyncTests`, `DocumentationRunbookSmokeTests`, `DocumentationReferenceCoverageTests`, `DocumentationPlatformDiscoveryGateTests` are green; the names endpoint/schema/test in the docs match the code. The rows DOC-01..06 are counted in the coverage matrix.

---

## Phase 12 · sub-Phase 12.5: Governance block of the plan (orchestration)

**Governance gates → sections of the plan → gate**

> This is a **separate** scheme of the engineering governance gates `G-01..G-22`, NOT to be confused with
> the authoritative "Register of requirements" `R-01..R-19` (lines 28–48 of this document).
> The source of truth on the meanings of R-01..R-19 is precisely that register; the column
> "Authority (R-ID)" below shows which requirement of the register is ensured by
> every governance gate. Earlier this table wrongly reused the marks
> R-01..R-19 for other meanings; now it is renumbered into `G-##`, so that one and
> the same identifier does not mean two different things in the plan.

| # | Governance gate | Authority (R-ID of the register) | Section | Gate |
|---|-----------|--------|--------|------|
| G-01 | ILearningMachinePair personal+common: **both legs are trained on DPO** | R-19, R-16 | §2 (block 1: `TrainingDispatchPolicy`), §1 algorithm 5b, ST-10/ST-11 | The training goes through `DesignConversionPair.TrainBatchAsync(batch, TrainingDispatchPolicy)`; `TrainingDispatchReport{personalRows>0, globalRows>0}` proves the training of both legs; the runner calls the pair, not Global directly (`TrainingDispatchPolicyTests`); checkpoint+ablation, e2e |
| G-02 | DPO pairs chosen/rejected/quarantine | R-07 | ST-7, ST-8 | source-disjoint held-out |
| G-03 | No determinism as runtime-authority | R-15 | §2, all ST | FC-30, R4 anti-masquerade |
| G-04 | Export/Import/Backup/Continue-training | R-19 | ST-10, ST-11 | fresh-load+resume probe |
| G-05 | Manifest+Locator in 25.ModelServer | R-10, R-16 | ST-10, ST-11 | locator lookup smoke |
| G-06 | Teacher=eval-only (not a runtime selector) | R-15 (supports R-04) | ST-4, ST-5 | ablation: without the Teacher the result is not better |
| G-07 | Tariff/budget is not a signal of quality | supports R-04, R-05 | ST-5, ST-6 | ST-5 budget-gate negative; ST-6 negative `TierDoesNotChangeAcceptanceTests`: ONE AND THE SAME html+css + ONE AND THE SAME trained weights under free/paid/pro give a BIT-FOR-BIT identical `QualityVerdict.accuracy` AND an identical label chosen/rejected (assertion: `accuracy_free == accuracy_pro` AND `label_free == label_pro`); ONLY the number of iterations/calls of the judge/candidates/viewport (the budget of the cycle) differs. `AccuracyThreshold`/`qualityThreshold`=0.8 are tier-invariant. **Anti-example (G-07 forbids exactly this): the codex `Addendum DesignTierPolicy` gives every tariff an `accuracyTarget` (Free low / Paid medium / Pro high)**: this turns a paid tariff into a quality authority (a free conversion is "good" by a lower bar = hidden determinism/unfairness); our `DesignTierPolicy` does NOT contain the field `accuracyTarget` (only budget inputs), in a merge of the codex text the field `accuracyTarget` is NOT added to the tariff |
| G-08 | HTTP endpoint FLOW-47 | R-01 | ST-2 | e2e through the real host |
| G-09 | Honest scaffold (not_ready without weights) | supports R-13, R-14 | ST-3,6,8,10,11 | untrained-honesty tests |
| G-10 | Held-out source-disjoint | R-07, R-19 | ST-8 | held-out row-ids are not in train |
| G-11 | Numeric metrics (accuracy/reward margin) | R-10, R-19 | ST-3,6,8,10,11 | runner report with numbers |
| G-12 | UI human-readable (without internal id) | R-09 | ST-9 | ux-automation |
| G-13 | Core logic in llm_mvp_core | R-11, R-16 | all §2/§3 | R6 boundary check |
| G-14 | No external ML frameworks | R-11 | all §2/§3 | Rule 10 gate |
| G-15 | OperationResult<T> everywhere | (Rule 1, cross-cutting) | all code | Rule 1 gate |
| G-16 | Every line has comment | (Rule 3, cross-cutting) | all code | Rule 3 gate |
| G-17 | Commit/push = a checkpoint, not a stop | (governance) | §governance | state.stop_allowed=false |
| G-18 | Human-readable artifacts in Russian | R-14 (and R2/R3) | all artifacts | R2/R3 human-readable gate |
| G-19 | ILearningMachine/ILearningMachinePair level for Train* | R-19 | §2 (block 1), §1 algorithm 5/5b, ST-10 | A-LM-02 separation rule: Train* only on Pair/ILearningMachine; the runner calls `DesignConversionPair.TrainBatchAsync` (the Pair dispatches into the per-leg `ILearningMachine.TrainBatchAsync`), Train* does not leak into Flow/Unit; ban on a Global-only runner call (`TrainingDispatchPolicyTests`) |
| G-20 | Documentation follows code (sync in the same slice) | R-08, R-12 (and the cross-cutting CLAUDE.md "Documentation follows code") | ST-1..ST-11 sub-steps "Documentation", governance, test strategy | When contracts/lifecycle/manifest/runner/registry/a subproject/a new skill change, the docs are listed and updated in the same slice (Maintenance Map `documentation-sync-SKILL`); otherwise the phase is not done |
| G-21 | Sync allowlist-only / privacy redaction (A-LM-08) | R-19 (supports R-16, privacy) | §1 algorithm 7, §2 (block 1: `PrivacyRedactionValidator`/`AnonymizedDesignSignal`), ST-11 Gate B/tests | The sync payload Personal→Global contains only allowlist fields; no raw screenshots/text/PII/`tenant_id`/source paths/exact prompt; `AssertNoPrivateFields` blocks the sync at a residual private field (unit + negative tests of ST-11) |
| G-22 | Isolation of the keys of the external AI (per-tenant runtime / master in training) | R-18 (supports R-04, privacy/R6) | §1 algorithm 8, §2 (block 1: `ITenantKeyProvider`/`TenantSecretResolver`), ST-5 Gate B/tests | The key of the external AI is resolved through `ITenantKeyProvider`; the key of tenant A is not used for tenant B; the training path uses the master key; absence of the key of the tenant → `TENANT_KEY_MISSING` without a fallback (negative tests of ST-5) |
| G-23 | Two-level boundary: public xiigen-platform / internal FLOW-47 (improvement 1) | R-01, R-02, R-06, R-17 | §1.1, §0 (classes/edges), ST-1, ST-2, §2 Blocks 2–3 | The client addresses only the public `xiigen-platform` (submit+job-polling); FLOW-47 is the internal intake behind the boundary; `client/platform → internal API of the core directly` is forbidden (§1.1 Forbidden ownership; boundary tests ST-1/ST-2) |
| G-24 | Job-polling status model (the callback is NOT active) (improvement 2) | R-01 | §1.1 (status mapping), §0 (`JobStatusStore`), ST-1, ST-2 | The active path of reading the result is the public `GET /conversion/jobs/{jobId}`; internal `pending\|running\|completed\|failed\|quarantined\|not_ready` → public `queued\|running\|succeeded\|failed\|not_ready`; the outbound callback is not used (tests JobStatusStore/job-polling) |
| G-25 | Reproducible DPO export (immutable run + byte-identical manifest) (improvement 3) | R-07, R-19 | ST-8 (`DpoExportRun`/`dpo_export_manifest.json`) | deterministic seed/ordering; a repeated build on the same snapshot+seed → byte-identical JSONL+manifest (SHA-256); `SOURCE_SNAPSHOT_CHANGED` at a drift (`DpoExportReproducibilityTests`/`DpoExportManifestHashTests`/`DpoDeterministicSplitSeedTests`/`DpoSourceSnapshotChangedTests`) |
| G-26 | DB artifact lifecycle (ArtifactRef + retention/quarantine/purge/tombstone + migration) (improvement 4) | R-06, R-07 | ST-7 (`ArtifactRef`/`ArtifactRetentionLedger`/`SchemaMigrationHistory`/`SchemaCompatibilityMatrix`) | artifact verify (hash+status=active) before giving out the DPO; hash_mismatch→quarantine; purge raw-provider first→tombstone (the audit is intact); migration backfill + compatibility matrix (`DbArtifactReferenceRoundTripTests`/`ArtifactHashMismatchQuarantineTests`/`ArtifactRetentionLifecycleTests`/`MigrationCompatibilityTests`) |
| G-27 | Production controls / security boundary (improvement 5) | R-18 (supports R-06/privacy); **R-20** | Check 19 | the internal seam is protected (mTLS/signed token, direct-caller forbidden), artifact access tenant-scoped/signed-URL, license gate before DPO/training/provider, keys only secret manager (`ITenantKeyProvider`), the cost ledger denies an overrun (runtime `externalAiCalls=0`); `ProductionControlsGateTests` |
| G-28 | Anti-Hidden-Determinism Boundary (deterministic-owned vs learned-owned) (improvement 10) | R-15 | Stage-5 (two tables + forbidden-invariants), §1/§5/ST-6 | a trainable unit is NOT the final authority over budget/quarantine/auth/paths/upload/rollback/promotion: each passes a deterministic gate; learned proposes, deterministic decides (K3/K4); it extends the Hidden Determinism Guard |
| G-29 | Pre-Execution platform discovery gate (improvement 9) | R-01, R-17 | Check 17 | before platform/flows code `docs/discovery/dcm-platform-endpoint-location.md` is filled in (endpoint_file_path/routing/auth/openapi/tests); `PlatformEndpointDiscoveryGateTests` blocks the slice at `UNKNOWN`; the paths are not invented |
| G-30 | Training speed/per-unit metrics + UNKNOWN ban + authority gate (improvement 11) | R-10, R-19 | ST-10/ST-11 | `training_duration_ms`/`pairs_per_second` + per-unit Critic/Improver metrics are mandatory and numeric; promote is rejected at null/UNKNOWN/NaN; `TrainingApprovalAuthorityGate` accepts only current-session refs (`TrainingSpeedMetricsTests`/`TrainingPerUnitMetricsTests`/`TrainingDecisionGateMissingMetricsTests`/`TrainingApprovalAuthorityGateTests`) |
| G-31 | Consumption-side reproducible DPO export re-verification gate (improvement 15; codex round 13) | R-10, R-19 | ST-10 (`DpoExportReproducibilityGate`), reuses ST-8 (`DpoExportRun`/`DpoExportManifestWriter`) + ST-7 (`SchemaCompatibilityMatrix`) | before `TrainBatchAsync` (step 1b) a repeated comparison of `dpo_export_manifest.json`: `jsonlSha256`/`heldOutSha256`/`manifestSha256` against the actual JSONL + `sourceDbSnapshotId`/`dbSchemaVersion`/`dpoJsonlSchemaVersion`/compatibility with `trainingBatchSchemaVersion`; mismatch/snapshot drift/non-byte-identical rebuild/schema-incompat → `Fail("DPO_EXPORT_NOT_REPRODUCIBLE_OR_INCOMPATIBLE")`, the training does not start; `dpo_export_reproducible`/`schema_compatibility_pass` are a promote condition in `PromotionGate` (`TrainingDpoExportReproducibilityGateTests`; schema-incompat → ST-7 `MigrationCompatibilityTests`). It closes the loop on top of the build side G-25 |

**Main goal:** a working server-side pipeline design → HTML+CSS with a real trainable `ILearningMachinePair`, architecturally validated DPO pairs, the upload of the weights through `25.ModelServer`, fresh-load and continue-training through `IRemoteUnitLocator`.

**Branch:** `DesignToCode`: do not switch, do not checkout, do not reset. The verification is the targeted Gate B (table §3). Broad ritual `dotnet test` are forbidden except for the cases of an explicit Gate B or a direct instruction of Luba.

**Branch convention:** in ALL participating repositories (llm_mvp_core, xiigen-platform-dot-net-angular, xiigen-flows-dot-net-angular, FigmaToCode-design-gen, CanvaToCode) THE LATEST updated branch of this repo is taken as the authority (source of truth). The working name of the new development branch is `DesignToCode`, it is created from this authority branch in every repo. The creation/switching of real git branches is a step of the execution with the explicit approval of Luba, not a part of the plan-only artifact.

**Role loop:**
```
ARCHITECT_INTERNAL → EXECUTOR (bounded sub-agent) → REVIEW_INTERNAL → ARCHITECT_REPAIR → EXECUTOR_CONTINUE
```
Soft stops, false completions, soft-stop wording = a serious violation (−1000). Commit/push = a checkpoint, not a stop.

**Skills and guides:**
- Planning: `planning-session-startup-SKILL`, `plan-review-SKILL`, `trainable-architecture-decision-SKILL`, `human-readable-architecture-audit-SKILL`
- Source-map: `reference-inventory-and-source-map-SKILL` is mandatory for plan review, governance repair and any claim on existing files; the source/license and universal-vs-project-specific boundaries are fixed before details are transferred between the plan, the guide, the skill and the runtime task.
- Guides: `dcm-dpo-construction`, `dcm-training`, `dcm-measurement`
- Code review: `generated-code-review-SKILL` (Layers 1-5), `test-integrity-SKILL`, `implementation-integrity-SKILL`, `documentation-sync-SKILL` (mandatory for all ST that change code/contracts/lifecycle/manifest/runner/registry/subprojects: check the docs-drift by the Maintenance Map before the commit, G-20)
- UI/UX automation (ST-9, the local DPO panel): `ui-testing-SKILL` + `ui-quality-standard-SKILL` plus the injection block SK-QA from `skill-injection-SKILL` set and check the UX criteria of the panel (human-readable labels, accessible names/accessibility, layout/bounds, a safe raw/debug affordance). By OP-55/FC-26 the work order of the executor for the ux-automation of ST-9 must carry these loaded skills/injection blocks.
- Completion: `phase-completion-packager-SKILL`, `verification-before-completion-SKILL`, `documentation-sync-SKILL` (before the commit: the docs are synchronized by the Maintenance Map; the commit message by Rule 6/G-17 lists the changed files, including docs)

**Document-RAG (order of the search):** the active plan DCM-v1 → its sections → the dcm-* guides → the 00.Core contracts (`LearningMachineContracts.cs`) → the references `27.TranslationDomain` / `25.ModelServer` / `42.ProjectWikiDomain`.

**State fields of STATE.json:** `goal_reached`, `stop_allowed`, `next_action`, `completion_matrix`, `score_audit`, `hole_register`.

**Anti-loophole register:**
- FC-30 / R4: Teacher-score/Budgeter/SimilarityCache are not runtime-authority → only eval/diag (governance gates G-03, G-06)
- Separation of the types Teacher↔Critic: the Teacher verdict is a separate labeling-only type `TeacherLabelVerdict` (field `rawAccuracy`, label chosen/rejected), FORBIDDEN in `DesignConversionFlow`/`Orchestrator`/`EXE`-runtime; `CriticUnit.QualityVerdict.accuracy` is computed from the trained weights+KNN, the pixel-diff is not forwarded, the inference does not give out the label ChosenRejected. The proof: type-boundary test + no-passthrough ablation (ST-6); the allowed/forbidden row is the Hidden Determinism Guard (see the strengthening of the governance).
- Determinism as a masquerade: the scaffold must honestly return not_ready, a test proves it (G-09)
- Tariff ≠ quality: governance gate G-07 (ST-5 budget-gate negative + ST-6 negative: the tariff changes only the budget of the cycle, not the acceptance threshold/labels; `DesignTierPolicy`/`LoopBudgetTracker`/`PolicyTraceWriter` are pinned in the PLAN-ONLY sections §0/§1/§2/§4/ST-6)
- Held-out leakage: governance gate G-10, row-ids are checked
- Sync leakage (privacy, G-21): the anonymous sync Personal→Global carries only allowlist fields; `PrivacyRedactionValidator.AssertNoPrivateFields` blocks the sync at a residual raw screenshot / PII / `tenant_id` / source path / exact prompt; checked by the unit + negative tests of ST-11 (the same guarantee that G-09/G-10 give for the DPO leakage)
- Tenant-key cross-leak (isolation of keys, G-22): the key of the external AI of tenant A does not leak to tenant B; the training path uses the master key; absence of the key of the tenant → `TENANT_KEY_MISSING`, no fallback to a foreign/master key at runtime (negative tests of ST-5)
- Tenant raw-row cross-read (RLS, ST-7): raw `ConversionResults` of a foreign tenant are not available to an ordinary tenant context; cross-tenant reading for the Global training goes only by the master-tenant path (negative tests ST-7/ST-8)
- Exact-memory: there is no exact replay of the training set in the inference
- False completion: the coverage matrix is mandatory before `ARCHITECT_VERDICT_ALLOW_FINAL`
- Plan evidence boundary: this PLAN-ONLY document and a governance repair do not replace runtime/product evidence; the active artifact for the execution must be named by an exact work order, and a product-ready claim is permissible only after the mapped Gate B proofs.
- Documentation drift (documentation-follows-code, G-20): when contracts/lifecycle/manifest/runner/registry/a subproject/a new skill change, the corresponding docs (`COMPONENT-INTERFACES.md`, `SUBPROJECT-MAP.md`, `ARCHITECTURE.md`, `HOW-TO-USE-SKILLS.md`, `CLAUDE.md` Quick Reference, `docs/projects/*`, `DECISIONS-LOCKED.md`) are updated in the same slice and listed in the commit message; otherwise the phase is not done (CLAUDE.md "Do not claim done while known documentation drift remains"). The skill `documentation-sync-SKILL` must be loaded in the work order of the corresponding ST.

**Model of the sub-agents:** it is set by every bounded work order explicitly. If the acting governance chain requires `requested_model=gpt-6-astra` and `requested_reasoning_effort=xhigh`, the work order must record these fields or an explicit current quote of Luba on a downgrade; the plan itself does not appoint the parent session as the executor. Every bounded work order contains: `requested_artifact_type`, `allowed_write_scope`, `exact_current_luba_quote`, `forbidden_broad_verification`, `commit_push_authorized=false` (if it is not a commit-only WO), `may_derive_next_phase=false`.

## Phase 12 · sub-Phase 12.6: Coverage matrix (Completion Coverage Matrix)

> The columns "R-ID" and "ST/section" are brought into line with the authoritative Register
> of requirements (lines 28–48) and with the actual headings of the ST blocks (see the list of
> R-ID in the headings of ST-1..ST-11). The column "Proof" uses the names
> of the classes from §2 (the source of truth on files/classes).

| R-ID (by the register) | ST/section | Gate | Proof (§2 classes) | Status |
|------|-----------|------|----------------|--------|
| R-01 Reception of the conversion result (public) + reading | ST-1, ST-2 (§1.1, §2 block 3) | Gate B: the public `POST /conversion/submit` → 202 + jobId; `GET /conversion/jobs/{jobId}` → `queued\|running\|succeeded\|failed\|not_ready`; the client does NOT hit the internal FLOW-47 (§1.1/G-23) | `XiigenPlatformPublicApi` (submit+job-polling); FLOW-47 internal intake; `JobStatusStore`; OperationResult→HTTP | PLAN-ONLY |
| R-02 Platform→FLOW-47→core through the internal seam | ST-3 (§1.1, §2 block 2) | Gate B: the EXE returns ConversionResponse on `POST /internal/design-conversion/evaluate`; there is no algorithm in the host; the client/platform do not call internal directly | DesignConversionEXE; ConversionEexClient (internal seam); host = HTTP call | PLAN-ONLY |
| R-03 Rendering QA in 4 resolutions | ST-4 (§2 block 1) | Gate B: 4 PNG screenshots (360/768/1280/1920) at the output of the test | TeacherRenderService; RenderResult | PLAN-ONLY |
| R-04 Visual comparison through the AI judge | ST-5 (§2 block 1) | Gate B: rawAccuracy∈[0,1]; budget=0 → 0 external calls; the labeling type does not enter the runtime | TeacherComparisonService; ExternalAIJudgeClient; TeacherLabelVerdict (labeling-only, ≠ runtime QualityVerdict) | PLAN-ONLY |
| R-05 Improvement cycle up to the quality threshold | ST-6 (§2 block 1) | Gate B: ≥2 iterations to accuracy≥0.8; scaffold→not_ready | DesignConversionFlow (ImprovementLoopFlow); CriticUnit/ImproverUnit | PLAN-ONLY |
| R-06 SQL DB of the results (chosen/rejected) | ST-7 (§2 Infrastructure) | Gate B: round-trip insert/select; verdict is not NULL | ConversionResultRepository; usp_SaveConversionResult; SQL schema | PLAN-ONLY |
| R-07 DPO pairs with negative candidates | ST-8 (the local training project) | Gate B: JSONL by the canonical vector §4; a non-empty `unit_internal_state_snapshot` without leakage (§10); a normalized `source_design_snapshot`; no candidate_index leakage; held-out disjoint (incl. sourceHash) | DpoDatasetBuilder; `DpoPair.cs` = the canonical vector of the guide §4 (`unit`/`unit_internal_state_snapshot`/`source_design_snapshot`/`candidate_result`/`teacher_labels`/chosen/rejected/`teaching_point`/`checkpointRef`/`modelUnitIds`) | PLAN-ONLY |
| R-08 The guides for building the DPO are written | ST-8 (+files of the guides; docs-sync sub-step) | Gate B: the files exist + are readable; AND are registered in `docs/HOW-TO-USE-SKILLS.md` (index + activation trigger), G-20 | `docs/skills/dcm-dpo-construction-GUIDE.md` (ALREADY CREATED); the registration in HOW-TO-USE-SKILLS is in the slice of ST-8 | PLAN-ONLY |
| R-09 Showing the DPO with the usefulness to the architect | ST-9 (local UI) | Gate B: the architect sees the pairs with usefulness_score, badges/filters/comparison evidence; `ReviewDecisionRows` and `review_results.jsonl` contain the decision; `needs_more_evidence` does not train the model | DpoPairReviewViewModel; ReviewDecisionWriter; ReviewDecisionRows; DpoDatasetFilter | PLAN-ONLY |
| R-10 The architect continues the training + uploads the weights | ST-10, ST-11 (§2 core+runner) | Gate B: held-out accuracy_delta>0; fresh-load/continue-training/no-shortcut PASS; current-session `approvalRef` PASS; UploadAsync ok only at `PromoteCandidate` | TrainingRunner; RetrainOnDemandOrchestrator; TrainingApprovalAuthorityGate; IModelRepository.UploadAsync | PLAN-ONLY |
| R-11 Sub-agents through bounded work orders; the core in llm_mvp_core | ST-11 + all orders | Gate B: there is no logic outside the core | IModelRepository; IRemoteUnitLocator; bounded sub-agent | PLAN-ONLY |
| R-12 Guides on DPO/training/measurement | ST-8 (+files of the guides; docs-sync sub-step) | Gate B: the files exist, are not empty; AND each is registered in `docs/HOW-TO-USE-SKILLS.md` (index + activation trigger); the index files of the skills are synchronized, G-20 | `docs/skills/dcm-training-GUIDE.md`, `dcm-measurement-GUIDE.md` (ALREADY CREATED); the registration in HOW-TO-USE-SKILLS is in the slice of ST-8 | PLAN-ONLY |
| R-13 Decomposition ST-1..ST-11 | all ST (§ of the decomposition) | Gate B: every ST → UML+algo+code references+gate | ST-1..ST-11 are expanded as full blocks | PLAN-ONLY |
| R-14 Every subtask is a full block of Part A | §0–§5 | Gate B: Part A is full (UML+algo+hierarchy) | §0 UML; §1 algo; §2–§3 code-refs; §5 hierarchy | PLAN-ONLY |
| R-15 No hidden determinism (runtime-authority) | §2, all ST | Gate B: ablation: without weights there is a degradation/not_ready | No BM25/regex/dict as the final authority; G-03/G-06 | PLAN-ONLY |
| R-16 The common model in llm_mvp_core | §2 core (block 1) | Gate B: the checkpoint is in the repo; UploadAsync = ModelServer in llm_mvp_core. **API-reality note: the loading of the weights = `LoadWeightsAsync` (there is no `DownloadAsync` in `IModelRepository`, §3 Block C `IModelRepository.cs:8`)** | DesignConversionCheckpoint/Manifest; `IModelRepository.UploadAsync` (:14) / `LoadWeightsAsync` (:8) | PLAN-ONLY |
| R-17 Thin clients/host (the logic is in the core) | ST-1, ST-2 (§2 blocks 3,5) | Gate B: host/client = a set of API calls, without ML | FLOW-47 proxies; the client is only packing+POST | PLAN-ONLY |
| R-18 The external AI judge is permitted by Luba | ST-5 (§2 block 1) | Gate B: the explicit permission of Luba is recorded | Luba approved the external AI judge in this plan | PLAN-ONLY |
| R-19 Real trainability (lifecycle) + both legs are trained (countably) | ST-10, ST-11 (§2 core) | Gate B: fresh-load+continue-training+held-out+ablation; **+ countable both-legs hard gate (10-G2): `RunnerReport.training_dispatch_report.personalRows > 0` AND `globalRows > 0`: both legs received rows in the batch (not a footnote to a test but an exit condition of the phase)** | DesignConversionLearningMachinePair; TrainingRunner; `TrainingDispatchReport{personalRows,globalRows,bothRows,quarantinedRows}` (the countable artifact "both legs are trained"); no shortcut | PLAN-ONLY |
| G-20 Documentation follows code (sync in the same slice) | ST-1..ST-11 sub-steps "Documentation", governance G-20, test strategy column docs-sync, Rule 4 | Gate B: for every ST with a change of contracts/lifecycle/manifest/runner/registry/a subproject/a new skill the docs are listed and updated by the Maintenance Map; the commit message includes the docs; there is no known docs-drift | The sub-step "Documentation" in ST-3..ST-11; G-20; column docs-sync; anti-loophole "Documentation drift"; `documentation-sync-SKILL` in the orders | PLAN-ONLY |
| R-20 Production controls / security boundary (improvement 5) | Check 19 (Stage-5) | Gate B: `ProductionControlsGateTests` (umbrella) + the per-subsystem named test families are green; the internal seam is not directly accessible; keys only secret manager; license gate (private-user→quarantine); the cost ledger denies an overrun (the full field schema + idempotency replay); observability span/metric + redaction denylist. Tests: auth: `InternalDesignConversionServiceAuthTests`/`InternalDesignConversionTenantIsolationTests`/`InternalDesignConversionIdempotencyReplayTests`/`InternalDesignConversionRateLimitTests`/`InternalDesignConversionDirectCallerForbiddenTests`; artifact: `ArtifactAccessPolicyAuthorizedReadTests`/`ArtifactAccessPolicyCrossTenantDeniedTests`/`ArtifactSignedUrlExpiryTests`/`ArtifactPathTraversalDeniedTests`/`ArtifactNoRawPathExposureTests`; license: `LicenseAndDataUseGateUnlicensedRejectionTests`/`LicenseAndDataUseGateQuarantineTests`/`ExternalCorpusAllowlistTests`; provider: `ProviderSecurityGateSecretManagerOnlyTests`/`ProviderSecurityGateSecretLogLeakageTests`/`ProviderSecurityGateOutboundPayloadRedactionTests`/`ProviderSecurityGatePayloadHashRefOnlyTests`; cost: `CostBudgetLedgerOverrunDenialTests`/`CostBudgetLedgerFallbackAccountingTests`/`CostBudgetLedgerPersistenceTests`/`CostBudgetLedgerIdempotencyReplayTests`; observability: `DcmTelemetryRequiredFieldsTests`/`DcmTelemetryMetricNamesTests`/`DcmObservabilityRedactionTests` | `InternalDesignConversionAuthGate`/`ArtifactAccessPolicy`/`LicenseAndDataUseGate`/`ProviderSecurityGate`/`CostBudgetLedger`/observability; binding secret→`ITenantKeyProvider`, cost→LocalTeacher/QA, license→LocalTeacher/DPO; G-27 | PLAN-ONLY |
| DOC-01..06 Product documentation deliverables (improvement 13) | Stage-5 DOC table | Gate B: `DocumentationCoverageTests`/`DocumentationContractNameTests`/`DocumentationApiSchemaSyncTests`/`DocumentationRunbookSmokeTests`/`DocumentationReferenceCoverageTests`/`DocumentationPlatformDiscoveryGateTests`; the names endpoint/schema/test in the docs = the code | api/integration/runbooks/contracts/ui/discovery docs; the per-ST docs-sync is kept (G-20) | PLAN-ONLY |

> **Note:** the plan is executed only after Luba's explicit approval in the current dialogue; until then all statuses are PLAN-ONLY, not an execution. The guides R-08/R-12 are the only artifacts already CREATED (`docs/skills/dcm-*`).

---

## Phase 12 · sub-Phase 12.7: Matrix of the target outcome (Target Outcome: FC-33)

| Luba's literal result | Observable final state | Work orders (ST) | Evidence gates | Negative evidence ("not achieved" if…) |
|---------------------------|-------------------------------|----------------------|----------------------|----------------------------------------------------|
| A fully functional pipeline design→HTML+CSS | An HTTP request with an image passes the public `xiigen-platform` submit → the internal FLOW-47 → ST-3..ST-6 and returns improved HTML+CSS that the client reads through the public job-polling (`GET /conversion/jobs/{jobId}`) and NOT through the outbound callback | ST-1,ST-2,ST-3,ST-4,ST-5,ST-6 | end-to-end runtime-e2e (ST-6): the request of the client → the public `xiigen-platform` submit → the internal FLOW-47 Minimal API (`Program.cs`) → DesignConversionEXE (`POST /internal/design-conversion/evaluate`, `Program.cs`) → `DesignConversionFlow`/`ImprovementLoopFlow` → HTML+CSS; `JobStatusStore`=`completed` → the public job-polling gives `succeeded`+result; without mock layers between the host and the core; Gate B of every ST is passed; the client does NOT call FLOW-47/internal directly (§1.1/G-23). (The names of the classes are from §2: `DesignConversionFlow`/`ImprovementLoopFlow`, `Program.cs` Minimal API; there is no controller `DesignConversionController` and no class `RefinementCycleFlow` in §2.) | The request does not reach the improved result; the client hits the internal API directly (a violation of §1.1); the host contains algorithmic logic; the result goes only through the callback (job-polling is absent); OperationResult.Fail at e2e |
| A real trainable model: backup/export/import/share/continue-training | `TrainingRunner`/`RetrainOnDemandOrchestrator` saves the checkpoint; UploadAsync uploads to IModelRepository; fresh-load → the inference works; continue-training improves the metric | ST-10,ST-11 | ablation: without the weights the accuracy falls; fresh-load from the checkpoint: the accuracy is restored; continue-training: accuracy_delta>0 on held-out; manifest+locator pass the round-trip. (The names of the classes are from §2 Block 4: `TrainingRunner`, `RetrainOnDemandOrchestrator`; there is no separate `DCMFinetuneRunner` in §2.) | The quality does not fall without the weights (= deterministic masquerade); fresh-load does not restore the metric; continue-training does not improve held-out |
| The growth of the conversion quality is proven | On the held-out sample (not the training one) accuracy_delta>0 train-vs-control; the DPO triples are correct | ST-8,ST-10 | held-out accuracy_delta>0; the DPO JSONL is valid; there is no leakage (the test rows are not in train) | There is no growth on held-out; leakage is detected (test = train); accuracy_delta≤0 |
| The architect checks the DPO and uploads the weights | `DpoPairReviewViewModel`/`DpoPairReviewView` show the usefulness score, chosen/rejected, badges/filters/comparison evidence; the approval of the architect = `DpoPairReviewResult`+`ReviewDecisionRows`+`DpoDatasetFilter` (R-09, only `accept`), and `PromotionGate.PromoteOrRollbackAsync` blocks UploadAsync until the held-out/lifecycle/no-shortcut/current-session approval gate; the upload only after a valid `approvalRef` | ST-9,ST-11 | The architect sees the record in the panel and in `ReviewDecisionRows`; `needs_more_evidence` does not get into the train batch; UploadAsync is called only at `PromoteCandidate` with a valid current-session `approvalRef`; the held-out/lifecycle/no-shortcut gate is passed before the upload. (The names of the classes are from §2 ST-9/ST-11: `DpoPairReviewViewModel`/`DpoPairReviewView`, `DpoPairReviewResult`, `ReviewDecisionWriter`, `DpoDatasetFilter`, `TrainingApprovalAuthorityGate`, `PromotionGate`; there is no separate `UsefulnessReviewPanel`/`ArchitectApprovalUnit` in §2: the approval is implemented through review rows + filter and the blocking of the publication in `PromotionGate`.) | The DPO is not visible to the architect; `needs_more_evidence` trains the model; the upload takes place without the held-out/lifecycle/no-shortcut/current-session approval gate; UploadAsync is called automatically without the architect |

---

## Phase 12 · sub-Phase 12.8: Strengthenings from the comparison with the previous plan (codex index)

The source is the previous plan `DESIGN-CONVERSION-SERVER-ILEARNINGMACHINE-PLAN-v1.md` and **the codex review of the DCM plan**. The core of the architecture of DCM is NOT changed: EXE core, `ILearningMachinePair`, Critic/Improver, Teacher eval-only. **The boundary of the host is changed (improvement 1, permissible by Luba's task: she named both repos):** now the public addressee of the clients = `xiigen-platform` (`POST /conversion/submit` + `GET /conversion/jobs/{jobId}`), and `FLOW-47` (in `xiigen-flows`) is the internal intake/orchestration behind this public boundary (see §1.1). My internal transport-seam `FLOW-47 → EXE` (`ConversionEexClient`, a single HTTP) is kept as the internal seam. What conflicts from the old plan (Angular specifics, old "NOT AUTHORIZED" lock) is NOT transferred. This appendix stays a part of the PLAN-ONLY document: it records the planned structure, not a claim about finished product code, and does not permit a direct parent execution. **The full list of the improvements from codex and their placement is in the subsection "Addendum-2" below.**

### Strengthening of ST-8 (building of the DPO)
- **The canonical schema of the DPO row = the vector of the guide `dcm-dpo-construction-GUIDE.md` §4** (the only source of truth; the planned implementation target is `DpoPair.cs`, ST-8). The §0 simulation (line 240), §2 (`DpoDatasetBuilder` "What it does"), §3-Block-B (HOW `DpoDatasetBuilder.BuildAsync`), ST-8 (`DpoPair.cs`, algorithm, Gate B, tests) and this strengthening describe ONE and the same schema. `DesignDpoRow` below is NOT a separate schema but a field-mapping of the old names to the canonical one.
- **DesignDpoRow** → field-mapping to the canonical vector §4 (not an alternative schema):
  - `chosenResponse`/`rejectedResponse` → `chosen`/`rejected`;
  - `rowClass` → `validation_outcome` (accepted|heldOut→accepted+held-out split|quarantine) together with `pair_family`;
  - **`prompt` is REMOVED and replaced with `source_design_snapshot`**: the exact-prompt is forbidden as a training feature (§10, guide line 274); instead of the request a normalized snapshot of the source is stored (tree/tokens/constraints/diff_refs);
  - `sourceDisjointGroup` → a service field of the split on top of `source_design_snapshot.id` and `sourceHash`;
  - the provenance hashes `sourceHash`/`renderHash`/`diffHash` (SHA-256) are part of the canonical vector and of Gate B of ST-8 (source-disjoint through the hash, `leakage_count` covers hash collisions);
  - the mandatory canonical fields that were absent in the old `DesignDpoRow` and are now added: `unit`, `unit_internal_state_snapshot` (the internal part of the machine, the core of the DPO vector), `candidate_result`, `teacher_labels`, `teaching_point`, `curriculum_tier`, `checkpointRef`, `modelUnitIds`.
- **NegativeQualityValidator**: the rules of rejecting the negatives: reject garbage/trivially broken negatives, multi-error, identical chosen/rejected, label-leakage; explicit criteria of a high-quality near-miss.
- **The closed `negativeReasonTaxonomy` enum (improvement from codex #2, ADOPT):** `pair_family` became a CLOSED validated vocabulary (`spacing|color|typography|overflow_responsive|missing_element|z_order_layering|asset_image_mismatch|semantic_layout_hierarchy|accessibility_contrast|platform_normalization_mismatch|trivial_broken|multi_error|leakage_shortcut`) instead of the former open-ended `…`. The classes that were absent in my version (`accessibility_contrast`, `platform_normalization_mismatch`, `semantic_layout_hierarchy`, `asset_image_mismatch`) and explicit quarantine classes (`trivial_broken`/`multi_error`/`leakage_shortcut`) are added. `DpoJsonlSchemaTests` rejects an unknown taxonomy value (closed vocabulary). It is pinned in ST-8 (`DpoPair.cs` field `pair_family`/`negativeReasonTaxonomy`, test `DpoJsonlSchemaTests`, 8-G1).
- **DesignDpoRowRouter**: the routing of a row: accepted / heldOut / quarantine with explicit criteria.
- **DominantErrorClassifier**: exactly one dominating defect per pair; multi-error → quarantine (not reject).
- **sourceDisjointGroup**: a context field: prevents the source-bleed between train and held-out.
- **Reproducible export (improvement 3) is pinned in the plan:** `DpoExportRun` + `dpo_export_manifest.json` (SHA-256 jsonl/heldOut/manifest + sourceDbSnapshotId + schemaVersion + counts), deterministic sorting before the split + `deterministicSeed`, `SOURCE_SNAPSHOT_CHANGED` at a drift, the repeated-build byte-identical invariant. It is pinned in the PLAN-ONLY ST-8 (files/"What happens"/algorithm steps 4–8/Gate B item "f"/tests `DpoExport*`) and G-25. The canonical per-unit vector §4 (richer than the codex `DesignDpoRow`) is kept as the content of the rows; the reproducibility is a wrapper on top of it.

### Strengthening of ST-4/ST-5 (Teacher / render-QA / AI judge)
- **RenderQaReport**: fixed paths of the artifacts: `artifacts/design-conversion/{requestId}/render/{candidateId}/{viewport}/screenshot.png`, `dom.json`, `layout-bounds.json` (round 9: the fifth stable artifact, it grounds the field `layoutBounds` consumed by `ComparisonEvidence`/`ImproverInput`; `ArtifactRef.kind=layout_bounds`), `computed-styles.json`, `asset-report.json`. The CSS-effect sentinel diagnostic (`css_not_applied`) confirms that the controlled CSS was really applied to the rendering.
- **ApprovalBoundVisualEvidence**: an external AI proof = evidence-only, requires `approvalRef`; by itself it does NOT pass the visual-QA.
- **CandidateTrace**: the fields of the candidate: `checkpointRef`, `promptTraceHash`, `modelUnitIds`. The link with the DPO is operationalized: `checkpointRef` and `modelUnitIds` are part of the canonical vector §4 (`DpoPair.cs`) and are checked by Gate B of ST-8 (item "e": every pair carries non-empty `checkpointRef`+`modelUnitIds` that tie it to the trained state). `promptTraceHash` is the provenance hash of the trace (NOT a storing of the exact-prompt, §10).

### Strengthening of ST-10 (training / lifecycle): pointer to the plan blocks
> These lifecycle mechanisms are NOT postponed to a future completion of the plan: they are already pinned in the PLAN-ONLY sections of Part A as planned files/classes (§2 Block 4), status rows (§4), steps of the algorithm and Gate B of ST-10 (promotion steps 6–9) and ST-11 (promotion steps 7–10). The section below is only a summary pointer, not a claim about finished product code.
- **AblationRunner.RunNoShortcutEval** is pinned in the plan: §2 Block 4 + ST-10 algorithm step 6 + ST-10/ST-11 Gate B (no-shortcut). A run on `heldOutWithoutSourceIds`; PASS = the accuracy does NOT hold without the trained weights AND does not hold on the set with zeroed source/id fields (separately from "without weights → not_ready" and from the no-passthrough pixel-diff ablation of ST-6).
- **LifecycleProbeRunner.FreshLoadProbeAsync / ContinueTrainingProbeAsync** are pinned in the plan: §2 Block 4 + ST-10 algorithm step 7 + ST-11 step 8; the import of the checkpoint into a NEW instance of the machine BEFORE the promotion; the portability is checked separately from the accuracy.
- **TrainingDecisionGate** is pinned in the plan: §2 Block 4 + ST-10 algorithm step 8 + ST-11 step 9; `enum TrainingDecision { PromoteCandidate, Continue, Rollback, Quarantine }` + per-decision `TrainingDecisionReport`; `RunnerReport`/`RetrainResult` carry the selected outcome.
- **PromotionGate.PromoteOrRollbackAsync** is pinned in the plan: §2 Block 4 + ST-10 algorithm step 9 + ST-11 step 10; it updates the locator/publishes the weights ONLY at `PromoteCandidate` (all lifecycle gates + fresh-load + continue-training + no-shortcut PASS); otherwise rollback/quarantine/continue without a publication.

### Strengthening of ST-11 (sync / continued training / privacy): pointer to the plan blocks
> The mechanisms of privacy and of the isolation of keys are NOT postponed to a future completion of the plan: they are pinned in the PLAN-ONLY sections of Part A as planned files/classes (§2 Block 1), classes and arrows of §0, steps of the algorithm of §1 (#7 sync redaction, #8 isolation of keys), status rows of §4 and Gate B/tests of ST-5 and ST-11. The section below is only a summary pointer, not a claim about finished product code.
- **PrivacyRedactionValidator** is pinned in the plan: §0 classDiagram + §2 Block 1 (`NN.DesignConversionDomain/Privacy/PrivacyRedactionValidator.cs`) + §1 algorithm 7 (`Redact`/`AssertNoPrivateFields` before `SyncPersonalToGlobalAsync`) + §4 status + ST-11 step 11 + ST-11 Gate B/tests. What does NOT leave the device: source paths, tenant secrets, raw screenshots/text, personal identifiers, `tenant_id`, exact prompt, raw `.fig`/`.canva` filenames.
- **AnonymizedDesignSignal** is pinned in the plan: §0 classDiagram + §2 Block 1 (`AnonymizedDesignSignal.cs`) + §1 algorithm 7 + §4 status + ST-11 Gate B "Sync allowlist-only" + tests. The allowlist fields of the global-sync (`featureWeightDeltas`, `defectToFixPatterns`, `aggregatedQualityStats`); it excludes raw screenshots/text/PII/`tenant_id`/source paths/exact prompt. Governance gate G-21.
- **ITenantKeyProvider / TenantSecretResolver** are pinned in the plan: §0 classDiagram + §2 Block 1 + §1 algorithm 8 (per-tenant key at runtime / master key in training) + §4 status + ST-5 (files/algorithm/Gate B/tests). Governance gate G-22 (isolation of the keys of the external AI).
- **TrainingDispatchPolicy (the owner of the training orchestration at the level of the Pair)** is pinned in the plan: §0 classDiagram (class + arrows `Pair → TrainingDispatchPolicy/Personal/Global`) + simulation (`TrainingDispatchReport{personalRows:18, globalRows:30, …}`) + §2 Block 1 (`TrainingDispatchPolicy.cs` + Pair-`TrainBatchAsync(batch, TrainingDispatchPolicy)`) + §1 algorithm 5b (Pair training-dispatch) + §5 Scenario-2 + §4 status + ST-10 (files/algorithm step 3/Gate B/`TrainingDispatchPolicyTests`). It removes the §0↔§2/§5 divergence (training through the Pair, not Global-only) and ensures the training of both legs on DPO: tenant-scoped → Personal, anonymized accepted (after G-21) → Global, Both → both. Governance gates G-01/G-19, register R-19. My strong points are kept without changes: `PrivacyRedactionValidator`/`AnonymizedDesignSignal` (G-21), `ITenantKeyProvider`/`TenantSecretResolver` (G-22), tenant-RLS `usp_GetDpoRows`, `unit_internal_state_snapshot`, Pair routing in inference.
- **CorrectionNormalizer**: a normalised edit: target node/ref, expected visual change, approval scope, privacy scope.
- **Endpoint** `POST /api/design-conversion/models/{candidateId}/promotion-decisions`: the contract of the promotion decisions.

### Strengthening of ST-6 / the tariff policy: pointer to the plan blocks
> These classes are NOT postponed to a future completion of the plan: they are pinned in the PLAN-ONLY sections of Part A as planned classes/notes of §0, edges of the simulation of §0, steps of the algorithm of §1 (algorithm 6) and ST-6 §1, files/classes of §2 Block 1, status rows of §4, files of ST-6 and Gate B/tests of ST-6. The section below is only a summary pointer, not a claim about finished product code.
- **DesignTierPolicy / DesignTierPolicyResolver** are pinned in the plan: §0 (classes+notes+edges `DesignConversionEXE→DesignTierPolicyResolver→DesignTierPolicy`) + §2 Block 1 (`NN.DesignConversionDomain/Policy/`) + §1 algorithm 6 + ST-6 files/algorithm + §4 status. The budget fields (inputs of the policy, NOT numbers): `maxCandidates` (the number of improvement candidates, ST-6 step 5), `maxRenderViewports` (a subset of the 4 viewports for `Teacher.RenderAsync`, ST-6 step 1), `maxVisualLoops` (per-tier limit of the cycle; the effective limit = `min(LoopConfiguration.MaxIterations, maxVisualLoops)`), `allowExternalVisualAi` (per-tier permission of the judge; if false, ST-5 step 4b: the judge is not called, judgeUsed=false regardless of the budget), `costBudget` (cost ceiling). The source of the budget is ONE: per-request from the tariff (`loopBudget`), `LoopConfiguration` stores only defaults/ceilings.
- **LoopBudgetTracker.ShouldContinue** is pinned in the plan: §0 (class+note+edge `DesignConversionFlow→LoopBudgetTracker`) + §2 Block 1 (`Flows/LoopBudgetTracker.cs`) + §1 algorithm 6 + ST-6 §1 + ST-6 tests. **The tracker owns a SUBSET (4 of 9) of the typed `ImprovementStopReason`:** `quality_threshold_met`(quality_floor) / `max_cost_reached`(budget_exhausted) / `max_loops_reached`(max_iterations_reached) / `not_ready`. The remaining 5 values of the enum (`no_improvement`, `regression_detected`, `rollback_to_previous_best`, `quarantined`, `render_failed`, improvement from codex #4/#8) are decided by `DeterministicBestCandidateSelector`/`ImproverProposalValidator`/`RuntimeRenderEvidenceService` and NOT by the tracker: the full 9-value enum `ImprovementStopReason` lives in `00.Core/DesignConversionContracts.cs` and in `ImprovementLoopResult.Status`. (The state `user_approval_required` as an auto-stop of the cycle is NOT introduced; `manual_or_architect_review`: only if enabled as a real product behaviour per-tier in `stopConditions`.)
- **PolicyTraceWriter.Record** is pinned in the plan: §0 (class+note+edge `LoopBudgetTracker→PolicyTraceWriter`) + §2 Block 1 (`Flows/PolicyTraceWriter.cs`) + §1 algorithm 6 + ST-6 §1 + ST-6 Gate B/test ("PolicyTrace verifiability"). For every stop decision it writes a record (outcome + iteration + accuracy + budget + artifact ref) into `artifacts/design-conversion/{requestId}/loop-trace/`. Governance: G-07 on ST-6 (tariff ≠ quality, negative test).

### Strengthening of the governance (anti-determinism)
- **Hidden Determinism Guard**: a standing table allowed/forbidden for every deterministic mechanism (render, diff, parser, tier): where it is admissible (labeling/eval) and where it is forbidden (runtime authority of the trainable branch).

| Deterministic mechanism | Type | Allowed (where it is permissible) | Forbidden (where it is forbidden) | Test proof |
|---|---|---|---|---|
| pixel-diff / `rawAccuracy` (`TeacherLabelVerdict`, also `ComparisonResult`) | labeling-only | Teacher labelling: writing of `rawAccuracy`/labels into the SQL DB (ST-5, ST-7), reading by the local training project for the DPO (ST-8) | runtime-authority of the trainable branch: input/output of `DesignConversionFlow` / `DesignConversionOrchestrator` / `CriticUnit` / EXE; forwarding into `QualityVerdict.accuracy` | (a) Type-boundary: the runtime assembly does not refer to `TeacherLabelVerdict`/`ComparisonResult`; (b) No-passthrough ablation in ST-6: a replaced pixel-diff does not change the runtime verdict of CriticUnit with the same trained weights |
| Playwright rendering of 4 viewports (`TeacherRenderService`) | eval instrument | Teacher: generation of screenshots for the diff/judge (ST-4) | as a source of the final quality score in runtime | ST-4 Gate B: render artifacts; the rendering does not compute accuracy |
| ChosenRejected label | labelling | DPO dataset (Teacher → SQL → DPO-builder, ST-7/ST-8) | a field of the runtime output of `CriticUnit.QualityVerdict` (§5): **anti-example: codex §5 `QualityVerdict { score, defects, label: ChosenRejected }` (the label on the runtime output of the Critic) is forbidden** | `QualityVerdictHasNoChosenRejectedFieldTests` (record `QualityVerdict` without the field `label`/`ChosenRejected`) + `RuntimeAssemblyNoTeacherLabelReferenceTests` (the runtime assembly does not refer to `TeacherLabelVerdict`/`ComparisonResult`) + ST-6 Type-boundary |

**Result on the compatibility of the tail.** The conflicting part of the old plan, host/Angular, is intentionally excluded. These strengthenings are NOT "we will write it in at the implementation": the sections above are a pointer to the blocks already pinned in this PLAN-ONLY document as planned files/classes (§2), status (§4), steps of the algorithm (§1) and Gate B.

- The lifecycle mechanisms of ST-10 (`AblationRunner.RunNoShortcutEval`, `LifecycleProbeRunner.FreshLoadProbeAsync`/`ContinueTrainingProbeAsync`, `TrainingDecisionGate`, `PromotionGate.PromoteOrRollbackAsync`) are pinned in §2 Block 4, §4 status and the algorithm/Gate B of ST-10 (steps 6–9) and ST-11 (steps 7–10) and are not defined only here.
- The schema of the DPO row is agreed at the level of the plan as ONE canonical schema (the vector of the guide §4 = `DpoPair.cs`), and `DesignDpoRow`/§3-Block-B are brought to it through the explicit field-mapping above, so that the executor does not fix a diverging schema without `unit_internal_state_snapshot` or with the forbidden `prompt`.
- The mechanisms of privacy/isolation (`PrivacyRedactionValidator`, `AnonymizedDesignSignal`, `ITenantKeyProvider`/`TenantSecretResolver`) are pinned in §0 (classes+arrows+simulation), §1 (algorithms 7 and 8), §2 Block 1, §4 status and Gate B/tests of ST-5 (keys), ST-7/ST-8 (tenant-RLS) and ST-11 (sync allowlist), and also the governance gates G-21/G-22 and the anti-loophole register.
- The mechanisms of the tariff policy/budget of the cycle (`DesignTierPolicy`, `DesignTierPolicyResolver`, `LoopBudgetTracker.ShouldContinue`, `PolicyTraceWriter.Record`) are pinned in §0 (classes+notes+edges of the simulation), §1 (algorithm 6 and ST-6 §1), §2 Block 1 (`Policy/` + `Flows/`), §4 status, the files of ST-6 and Gate B/tests of ST-6 (PolicyTrace verifiability + G-07 negative "tariff ≠ quality"), with a single per-request source of the budget from the tariff and a single list of the stop outcomes of the cycle.

### Addendum-2: improvements from the codex review (placement index)

> Every improvement is entered into the body of the plan (§/ST/Gate/tests) and is not left here as a name. The conflicts are resolved in favour of codex/merge, as the task requires; the core (EXE, ILearningMachinePair, Critic/Improver, Teacher eval-only) is not broken.

| # | Improvement | Type | Where it is entered |
|---|---|---|---|
| 1 | Public API = `xiigen-platform`; FLOW-47 = internal intake (two-level boundary) | HIGH/ADAPT | §1.1 (ownership/public-vs-internal/forbidden/status-map), §0 (`XiigenPlatformPublicApi`/`JobStatusStore`+edges), R-01/R-02, ST-1, ST-2, §2 Blocks 2–3, §4, G-23, Target Outcome |
| 2 | Job-polling status model instead of the outbound callback | MEDIUM/ADAPT | §1.1 (status-map), §0 (`JobStatusStore`), ST-1 (job-polling), ST-2 (store, without callback), R-01, test strategy ST-1/ST-2, G-24, Target Outcome |
| 3 | Reproducible DPO export (immutable run, seed/ordering, byte-identical manifest) | HIGH/ADOPT | ST-8 (`DpoExportRun`/`dpo_export_manifest.json`/`DpoExportManifestWriter`, algorithm steps 4–8, Gate B item "f", tests `DpoExport*`), Addendum ST-8, G-25 |
| 4 | DB artifact lifecycle (ArtifactRef + retention/quarantine/purge/tombstone + migration) | HIGH/ADAPT | ST-7 ("What happens", files, algorithm, Gate B, tests `*Artifact*`/`Migration*`); my tenant-RLS is kept; §4; G-26 |
| 5 | Production controls / security boundary | HIGH/ADAPT | Check 19 (Stage-5, 6 subsystems + `ProductionControlsGateTests`), R-20, G-27; tied to `ITenantKeyProvider`/LocalTeacher/DPO |
| 6 | Runtime render/diff evidence boundary (RuntimeRenderEvidenceService + RuntimeVisualDiffService) as an explicit deterministic boundary INSIDE the EXE cycle + safe-doc/sandbox/configurable viewports/asset-report/failure→quarantine | MEDIUM/ADAPT | **Two first-class runtime classes:** §2 Block 1 (`NN.DesignConversionDomain/Runtime/RuntimeRenderEvidenceService.cs`+`RuntimeVisualDiffService.cs` → `ComparisonEvidence`), ST-6 ("What happens" step 1/8, files, tests `RuntimeRenderEvidenceServiceOwnsLiveLoopTests`/`RuntimeVisualDiffNoPassthroughTests`), §4 status. **The eval-time part:** ST-4 safe-doc/sandbox/configurable-viewports/asset-report (`SafeRenderDocumentBuilder`/`RenderSandboxPolicy`/`ViewportMatrixResolver`/`AssetResolver`, reused by the runtime services without duplication). Kept: `RenderQaReport`, Teacher=eval-only, no-passthrough (`rawDiff`↛`QualityVerdict.accuracy`); the live cycle does NOT depend any more on the eval-time labeling-Teacher (the codex insight "WHO renders for the live loop" is closed) |
| 7 | A single JudgeResponse + provider abstraction (Claude/OpenAI/Gemini) with fallback/rate-limit/malformed/cost | MEDIUM/ADAPT | ST-5 (`IVisualAiJudgeProvider`+`VisualAiJudgeProviderRegistry`+providers, `JudgeResponse`, algorithm step 6, tests `VisualAiJudge*`); the keys through my `ITenantKeyProvider`; runtime `externalAiCalls=0` |
| 8 | Improvement loop: lineage/previous-best/rollback/typed stop reasons + typed proposal + deterministic selector | MEDIUM/ADAPT (K3/K4) | ST-6 ("What we do"/"What happens" steps 5–10, files `ImproverProposalValidator`/`DeterministicBestCandidateSelector`/`CandidateAttemptStore`, contracts `ImproverOutput`/`CandidateTrace`/`ImprovementStopReason`, tests), §0/§1/§2/§5 (ImproverUnit→`ImproverOutput`); my `PolicyTraceWriter`/single budget/no-passthrough ablation are kept |
| 9 | Reference coverage table + Pre-Execution platform discovery gate | MEDIUM/ADAPT | Check 17 (Stage-5: table of the sources + `dcm-platform-endpoint-location.md` + `PlatformEndpointDiscoveryGateTests`), G-29 |
| 10 | Anti-Hidden-Determinism Boundary (deterministic-owned vs learned-owned + forbidden-invariants) | MEDIUM/ADOPT | Stage-5 (two tables + forbidden-invariants rule), it extends the Hidden Determinism Guard, G-28; it strengthens R4/R-15 |
| 11 | Training speed/throughput + per-unit metrics as a promotion gate, UNKNOWN ban, TrainingApprovalAuthorityGate | HIGH/ADAPT | ST-10 (`TrainingMetrics`, algorithm steps 5/7b/8/10, Gate B, tests `Training*`), ST-11 (`approval_authority_ok`), §4, G-30; my ablation/lifecycle probes are kept |
| 12 | Architect workflow: DPO badges/filters/evidence-health, ReviewDecisionRows in the DB, comparison images, bounded retrain command | MEDIUM/ADAPT | ST-9 (badges/filters/`ReviewDecisionWriter`→ST-7/`needs_more_evidence`/comparison images/responsive tests), ST-11 (`RetrainingCommandFlowController`/`RetrainingMetricsReviewView`); my ui-testing/ui-quality injection block is kept |
| 13 | Documentation deliverables as a separate gate (DOC-01..06) | MEDIUM/ADAPT | Stage-5 (DOC table + `Documentation*Tests`); my per-ST docs-sync is kept (G-20) |
| 14 | Solved-block: diagram index (DCM-MMD-01..04) + per-ST UML/discovery refs | LOW/ADAPT | §0.1 (diagram index + sequence), Check 18 (per-ST UML/code-refs/discovery); my table of simulations for all connections of §0 is kept. **Compare round 18 (references-discovery):** the per-ST lines "UML/diagram (Check 18)" and "Code refs / discovery gate (Check 18)" are now **pre-filled in every block ST-1..ST-11** (front-load of the known §3 Block A–F `file:line` + an explicit `UNKNOWN_UNTIL_DISCOVERY`/`blocked` for platform/flows paths), a mirror of codex "every stage shows the consumed references and the blocked paths"; the centralized Check 18 stays the governing rule |
| 15 | Training-time reproducibility re-verification gate (the consumption side of the reproducible DPO export; codex round 13) | HIGH/ADAPT | ST-10 (`LocalTraining/Validation/DpoExportReproducibilityGate.cs`, algorithm step 1b, steps 8/9/10, Gate B, test `TrainingDpoExportReproducibilityGateTests`; fields `RunnerReport` `dpo_export_reproducible`/`dpo_export_manifest_hash`/`dpo_export_id`/`schema_compatibility_pass`; promote condition in `PromotionGate`); it closes the loop on top of the build side (row 3): it reuses `DpoExportRun`/`DpoExportManifestWriter` (ST-8) and `SchemaCompatibilityMatrix` (ST-7, schema-incompat → `MigrationCompatibilityTests`) without duplicating them. My strong ST-8/ST-7 artifacts (per-unit counts, sourceHash source-disjoint, tenant-RLS on the DPO source, the rich per-unit vector, `DpoLabel*`/`DpoExport*` tests) are kept |
| 16 | Closed `negativeReasonTaxonomy` enum for the DPO + a schema test for unknown values (codex_stronger #2) | MEDIUM/ADOPT | ST-8 (`DpoPair.cs` field `pair_family`/`negativeReasonTaxonomy` became a closed enum: `spacing|color|typography|overflow_responsive|missing_element|z_order_layering|asset_image_mismatch|semantic_layout_hierarchy|accessibility_contrast|platform_normalization_mismatch|trivial_broken|multi_error|leakage_shortcut`; the test `DpoJsonlSchemaTests` rejects an unknown value; 8-G1; Strengthening of ST-8). The former open-ended list `…` became a verifiable closed vocabulary; `trivial_broken`/`multi_error`/`leakage_shortcut` → `validation_outcome=quarantine`, not rejected |
| 17 | Runtime render/diff evidence boundary in the EXE cycle (RuntimeRenderEvidenceService + RuntimeVisualDiffService) (codex_stronger #1) | MEDIUM/ADAPT | §0 (2 classes+notes+4 edges+legend+4 simulation rows), §2 Block 1 (`Runtime/RuntimeRenderEvidenceService.cs`+`RuntimeVisualDiffService.cs`→`ComparisonEvidence`), ST-6 (step 1/8, files, tests `RuntimeRenderEvidenceServiceOwnsLiveLoopTests`/`RuntimeVisualDiffNoPassthroughTests`), §4 status, Addendum-2 row 6. The live cycle does NOT depend any more on the eval-time labeling-Teacher; no-passthrough (`rawDiff`↛`accuracy`) is kept; it reuses the ST-4 safe-render without duplication |
| 18 | A single per-tier table Free/Paid/Pro (maxVisualLoops/maxCandidates/maxRenderViewports/allowExternalVisualAi/maxCostPerUser/stopConditions) WITHOUT accuracyTarget (codex_stronger #3) | LOW/ADAPT | ST-6 "Addendum: a single per-tier table `DesignTierPolicyResolver`" (the form of the table from codex is accepted, but the field `accuracyTarget` is EXCLUDED, G-07: the tariff = only budget/stopConditions, not quality); it is pinned in §1 algorithm 6 / §0 note `DesignTierPolicy` |

**Conflicts, resolution:**
- **K1** (public addressee): MERGE: the two-level boundary of codex (platform=public, FLOW-47=internal) is accepted; my internal transport-seam `FLOW-47→EXE` (`ConversionEexClient`) is kept. Result: `client→xiigen-platform→FLOW-47→EXE`. The platform paths go through the discovery gate (Check 17).
- **K2** (delivery of the result): CODEX: job-polling (`GET /conversion/jobs/{jobId}`) is active; the callback is NOT active; my emphasis "inbound≠outbound" is moved into the internal-vs-public status mapping (§1.1).
- **K3** (ImproverUnit output): CODEX: typed `ImproverOutput` (proposal) + deterministic gate; ImproverUnit stays an `ILogicalUnit` of level 2; selector/validator in the Flow own the final result (learned proposes, deterministic decides). `LoopBudgetTracker`/`PolicyTraceWriter` are kept.
- **K4** (volume of ST-6): MERGE: lineage/best-candidate/rollback/persist-all-attempts from codex; my `PolicyTraceWriter`/single budget/no-passthrough ablation are kept; the stop outcomes are merged in `ImprovementStopReason`.

---

### Completion Gate of Phase 12 (Production controls + documentation + final acceptance)

> The final phase. The exit conditions of Phase 12 = the conditions of the final acceptance of the WHOLE plan. All rows green → `phases_done=13` (Phase 0..12), `phases_left=0`, the project is completed; until this moment the final status is `IN_PROGRESS_NEXT_STEP_KNOWN` (CLAUDE.md Completion coverage matrix pattern).

- **12-G1 (production controls / R-20, sub-Phase 12.2 Check 19):** `ProductionControlsGateTests` (umbrella) + the per-subsystem named test families are green (internal-API auth, artifact access tenant-scoped/signed-URL, license gate, provider secrets through `ITenantKeyProvider`, the cost ledger denies an overrun, observability span/metric+redaction); the internal seam is not directly accessible to the client/platform; runtime `externalAiCalls=0`.
- **12-G2 (discovery/diagram gates, sub-Phase 12.2 Check 17/18):** `docs/discovery/dcm-platform-endpoint-location.md` is filled with the actual paths (not `UNKNOWN`), `PlatformEndpointDiscoveryGateTests` is green; the per-ST UML/code-refs (Check 18) are present.
- **12-G3 (anti-hidden-determinism, sub-Phase 12.3):** the forbidden-invariants rule is green: not a single trainable unit (Critic/Improver/Pair/Flow/DPO) is the final authority over budget/quarantine/auth/paths/upload/rollback/promotion; each passes a deterministic gate (the type-boundary + no-passthrough + promotion + no-shortcut tests are green).
- **12-G4 (DOC-deliverables, sub-Phase 12.4 DOC-01..06):** `DocumentationCoverageTests`/`DocumentationContractNameTests`/`DocumentationApiSchemaSyncTests`/`DocumentationRunbookSmokeTests`/`DocumentationReferenceCoverageTests`/`DocumentationPlatformDiscoveryGateTests` are green; the names endpoint/schema/test in the docs = the code; the per-ST docs-sync (G-20) is performed in all phases.
- **12-G5 (governance, sub-Phase 12.5):** the governance block is present; `G-01..G-31` are mapped to sections+gate; the anti-loophole register and the role cycle are fixed; the branch `DesignToCode` was not switched.
- **12-G6 (completion coverage matrix, sub-Phase 12.6):** the coverage matrix `R-01..R-20` + `DOC-01..06`: every row has a Gate B and a proof (§2 classes); not a single failed row; the status matches `STATE.json` and the git boundary.
- **12-G7 (target-outcome e2e, sub-Phase 12.7):** all literal outcomes of Luba from the Target Outcome matrix are observable: (a) a fully functional pipeline design→HTML+CSS through the end-to-end runtime-e2e (Phase 6 6-G3, without mock layers, job-polling); (b) a real trainable model backup/export/import/share/continue-training (Phases 10/11: ablation+fresh-load+continue-training+manifest/locator round-trip); (c) the growth of the quality on held-out is proven (accuracy_delta>0, without leakage); (d) the architect checks the DPO and uploads the weights (Phases 9/11: review rows + filter + `PromotionGate` blocks the upload until the gate + current-session approval). Not a single row is `NOT_PROVEN`.
- **12-G8 (all previous phases are completed):** the completion Gates of Phases 0..11 are all PASSED (`phases_done=12` at the entrance to the final acceptance); not a single open phase.

> After 12-G1..12-G8 are green: update the progress board (`phases_done=13`, `phases_left=0`, `done_phases=[Phase 0..Phase 12]`, `gate_status=PASSED`), `STATE.json` `goal_reached=true` only when there is an exact `ARCHITECT_VERDICT_ALLOW_FINAL` after the final review (CLAUDE.md Mandatory architect finish review).

---

END OF PLAN v1 (PLAN-ONLY). Execution only after Luba's explicit approval in the current dialogue and only through bounded sub-agent work orders; this document does not permit a direct parent execution.
