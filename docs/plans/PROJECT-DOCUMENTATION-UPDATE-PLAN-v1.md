# PROJECT-DOCUMENTATION-UPDATE-PLAN-v1

Status: a plan of updating the documentation, without an implementation of the documentation and without changes of the production code.\
The branch at the moment of creation: `codex/chat-gpt-5.5`.\
Area: all existing projects `llm_mvp_core` and three smart-skills extensions repositories.

This plan is needed so that for every project there appears documentation that can be read as a map of the system: what the project is, which data pass through it, which algorithms really work, where they are in the code, and what still is a stub or infrastructure.

## 0. What Luba asked for

It is necessary to make a plan of updating the documentation at the level of every project.

The documentation for every project must:

1. Explain clearly and in human language how the project works.
2. Cover the existing projects from `C:\Projects\llm_mvp_core`.
3. Cover the extension repositories:
   - `C:\Projects\claude-xiigen-smart-skills`
   - `C:\Projects\cursor-xiigen-smart-skills`
   - `C:\Projects\codex-xiigen-smart-skills`
4. Necessarily contain the first three parts in the format that is already fixed for plans:
   - a simple UML diagram that can be imported into draw.io;
   - a description of the algorithms without code;
   - a detailed explanation of the algorithms with short important quotes of the code and exact references to the real files.

The plan must not simply say "add documentation" but set a verifiable process: what to read, what to write, how to check, and why a document must not be accepted if it again turned out as a technical stub.

## 1. What there already is and why this is insufficient

The repository already has useful overview files:

| File | What to use it for | Why it is not enough |
|---|---|---|
| `docs/SUBPROJECT-MAP.md` | Map of the projects, statuses, key files | This is a brief reference and not an explanation of the work of every project |
| `docs/ARCHITECTURE.md` | General architecture and large flows | There are general diagrams, but there is no depth for every project |
| `docs/COMPONENT-INTERFACES.md` | Interfaces, methods, contracts | Too technical a reference; does not explain the algorithms in human terms |
| `AGENTS.md`, `CLAUDE.md` | Rules of the documentation quality | These are rules and not the documentation of projects |
| README in the extension repositories | Current status of the host packages | The READMEs are short and in places old; they do not explain the real code of the entrypoints |

The conclusion: the existing files become sources for the new documentation but do not replace it.

## 2. A single documentation format for every project

Every core project must get a separate file:

```text
docs/projects/<project-id>-<project-name>.md
```

Every extension repository must get a file:

```text
docs/PROJECT-DOC.md
```

The README of every project must remain short: what the project is, how to start it, and where the detailed documentation is.

### 2.1 Part 1 - a simple UML for draw.io

Every document must have a simple Mermaid or PlantUML diagram that can be imported into draw.io.

The diagram must show:

- the main classes or components of the project;
- which data come in;
- which data go out;
- which neighbouring projects are used;
- where there is a trainable unit, where deterministic infrastructure, where a host-thin-client, where an honest stub;
- a short note in Russian for every node.

After the diagram there must be a table of simulations by the links.

An example of a row:

| Link | Example of the input | What happens | Expected result | What is forbidden |
|---|---|---|---|---|
| `Cursor extension -> XiigenExtensionRequest` | The user asks to select skills | The host collects the request and sends it to the core | The core returns `XiigenExtensionResponse` | The host does not choose the skills itself |

### 2.2 Part 2 - the algorithms without code

For every important algorithm it is necessary to write:

- the human name of the algorithm;
- the exact class;
- the exact method or function;
- which parameters the method accepts;
- a step-by-step description of what the method does;
- which branches of behavior there are;
- what this algorithm does not do;
- the status: trainable logic, deterministic infrastructure, bootstrap, honest scaffold, legacy.

Insufficient:

> `SkillSelectionMachine` chooses skills.

Sufficient:

> Algorithm: the choice of skills from the trained state.\
> Class: `SkillSelectionMachine`.\
> Method: `DecideFromTrainedState(SkillSelectionRequest request)`.\
> Parameters: prompt, project root, available skill ids, host facts, source entry id.\
> Steps: normalises the key of the prompt, reads the weights from the checkpoint, builds evidence features, scores the candidate skills, returns selected/rejected skills and confidence.\
> Does not do: does not accept a ranking from the host as the final semantic authority.

### 2.3 Part 3 - important code quotes and an explanation

After the description of the algorithm short code quotes with exact references to the real files are needed.

Every quote must explain:

- why this code is important;
- which data come in;
- which data go out;
- which branch of behavior the quote proves;
- what the quote does not prove.

The rules:

- the quotes are short;
- give the file and the line;
- read the file before quoting;
- do not refer to "future code";
- if it is a stub, honestly write "this is a stub";
- if it is trainable logic, there must be references to checkpoint, manifest, locator, fresh-load or continue evidence next to it, if such claims are made.

## 3. Checks of the documentation quality

Every project document must pass these checks.

| Check | What must be visible |
|---|---|
| Human language | A Russian explanation without bare shortcodes and without "read the code yourself" |
| UML | The diagram is imported into draw.io, the nodes have explanations |
| Simulations | Every important link in the UML has an example of the input and the expected result |
| Algorithms | There is a class, a method, parameters and real steps |
| Code refs | The quotes are short, exact, from the current code |
| Honesty of the status | Stubs, scaffolds and partial implementation are named directly |
| Anti-stub | JSON/PowerShell/report/smoke are not passed off as an implementation of the code |
| Anti-determinism | BM25, KNN, regex, dictionaries are described as infrastructure/bootstrap if they are not a trainable semantic authority |
| Testability | Every branch of an algorithm and every UML link is connected with a test, QA or an honest "there is no test, a work order is needed" |
| Drift check | The document is compared with `docs/ARCHITECTURE.md`, `docs/SUBPROJECT-MAP.md`, `docs/COMPONENT-INTERFACES.md` |

## 4. Which projects the plan covers

### 4.1 The main projects `llm_mvp_core`

| ID | Project | Priority | What must be explained |
|---|---|---|---|
| D00-A | `00.Core` | High | `ILearningMachine`, `ILogicalUnit`, `ILogicalFlow`, `ILogicalOrchestrator`, `OperationResult` |
| D00-B | `00.TensorCore` | Medium | Tensor ops, autograd, that this is infrastructure and not product logic |
| D01 | `01.Tokenizer` | Medium | BPE tokenization |
| D02 | `02.DatasetPipeline` | Medium | Loading of data and batching |
| D03 | `03.TransformerModel` | Medium | Transformer blocks and the data flow inside the model |
| D04 | `04.TrainingLoop` | Medium | Training loop, loss tracking |
| D05 | `05.Embeddings` | Medium | Embedding layer |
| D06 | `06.VectorSearch` | Medium | Vector/KNN search as infrastructure |
| D07 | `07.GraphEngine` | Medium | Symbol graph, PageRank |
| D08 | `08.GraphRag` | Medium | Graph RAG retrieval |
| D09 | `09.Inference` | Medium | TextGenerator, sampler |
| D10 | `10.LoRA` | Medium | Low-Rank Adaptation |
| D11 | `11.DPO` | High | DPO training, chosen/rejected, near-miss negatives |
| D12-A | `12.SearchEngine` | Medium | BM25/KNN search as deterministic infrastructure |
| D12-B | `12.SemanticCompiler` | Low | Historical/superseded status |
| D13 | `13.CodeOptimizer` | Medium | Roslyn analysis and optimization |
| D14-A | `14.MachineLearning` | Medium | Classic ML algorithms |
| D14-B | `14.ContinuousLearning` | High | Feedback, DPO pairs, LoRA adaptation, registry |
| D15 | `15.OrchestratorModel` | High | User task -> decomposition -> route -> quality checks |
| D16 | `16.AutonomousLearning` | Medium | Automated training cycle |
| D17 | `17.DynamicDomains` | Low | Planned/placeholder honesty |
| D18 | `18.CapabilityTraining` | High | Capability DPO training pipeline |
| D21-A | `21.AgentInfrastructure` | High | Agent loop, storage, file editor, tool registry |
| D21-B | `21.AgentInfrastructure.Desktop` | Medium | Desktop surface |
| D22-A | `22.AgentAlgorithms` | High | Decomposer, multi-agent orchestration, dependency graph |
| D22-B | `22.AgentAlgorithms.Desktop` | Medium | Desktop algorithm surface |
| D23-A | `23.OssEquivalents` | Medium | MCP, Roslyn analyzer, schema |
| D23-B | `23.OssEquivalents.Desktop` | Low | Desktop equivalent surface |
| D23-C | `23.SemanticCompilerAdapter` | Medium | Adapter boundary |
| D24 | `24.Compression` | Medium | Semantic compression levels, partial status |
| D25 | `25.ModelServer` | High | Model repository, manifests, locators, checkpoints |
| D26 | `26.TrainableRouter` | High | Trainable routing flow |
| D27-A | `27.TranslationDomain` | Very high | TranslationMachine, training, inference, asset lifecycle |
| D27-B | `27.TranslationDomain.Tools` | High | CLI export/import/publish/load/continue |
| D28 | `28.SemanticNlp` | Medium | NLP utilities |
| D29 | `29.SemanticCompiler` | High | SemanticCompiler pipeline E01-E27 |
| D33 | `33.MatrixAlgorithms` | Medium | Matrix algorithms for training |
| D34 | `34.Experiments` | Low | Historical experiments |
| D35 | `35.ExperimentsV2` | Medium | Experiment runner and evidence |
| D36 | `36.LibraryComparison` | Low | OSS comparison and benchmarks |
| D42 | `42.ProjectWikiDomain` | Very high | Project wiki, documentation graph, OrchestrationPlanMachine, anti-runtime-detector rules |
| D43-A | `43.LearningLocalWikiData` | High | Local wiki data, training runners, hooks |
| D43-A-tools | `43.LearningLocalWikiData/tools/*` | High | PluginHostInvocationHarness, ProjectWikiTrainingRunner, WikiContextHook |
| D43-B | `43.SmartSkillsDomain` | Very high | SkillSelectionMachine, PromptToTask scaffold, OrchestrationReasoning scaffold, extension API |
| DTests | `Tests` | High | Which tests prove what |
| DInspector-A | `LlmInspector.Core` | Medium | Inspector core |
| DInspector-B | `LlmInspector` | Medium | Inspector app/UI |
| DExpRunners | `experiments-v2/*/runner/*` | Low/as a group | Group the runners if they are not an active product path |

### 4.2 Extension repositories

| ID | Repository | Priority | What must be explained |
|---|---|---|---|
| E-Claude | `C:\Projects\claude-xiigen-smart-skills` | Very high | The real Claude entrypoint, request to core, debug trace |
| E-Cursor | `C:\Projects\cursor-xiigen-smart-skills` | Very high | VS Code/Cursor command, request to core, QA path |
| E-Codex | `C:\Projects\codex-xiigen-smart-skills` | Very high | Codex plugin/app entrypoint, request to core, debug trace |

In every extension document explain separately:

- which file is the real entrypoint;
- how the user's prompt turns into `XiigenExtensionRequest`;
- what exactly is sent to `llm_mvp_core`;
- what exactly is returned;
- how the debug setting shows `xiigen <method>`, `input`, `output`;
- why JSON/PowerShell/log files are evidence and not a replacement of the plugin code;
- what the host never does: semantic skill ranking, DPO generation, training, private corpus handling, final semantic decisions.

## 5. Where the documentation must be kept

In the core repo:

```text
docs/projects/
  PROJECT-DOCUMENTATION-INDEX.md
  PROJECT-DOCUMENTATION-TEMPLATE.md
  _status/coverage-matrix.json
  00-core.md
  00-tensor-core.md
  01-tokenizer.md
  ...
  43-smart-skills-domain.md
  tests.md
  llm-inspector.md
  experiments-v2-runners.md
```

In the extension repo:

```text
C:\Projects\claude-xiigen-smart-skills\docs\PROJECT-DOC.md
C:\Projects\cursor-xiigen-smart-skills\docs\PROJECT-DOC.md
C:\Projects\codex-xiigen-smart-skills\docs\PROJECT-DOC.md
```

## 6. Phases of the execution

The phases below do not permit production-code changes. This is only documentation, README links and coverage/status files.

### D0 - the common template and the index

The goal: to create the standard by which all documents are written later.

Files:

- `docs/projects/PROJECT-DOCUMENTATION-TEMPLATE.md`
- `docs/projects/PROJECT-DOCUMENTATION-INDEX.md`
- `docs/projects/_status/coverage-matrix.json`

Gate:

- the coverage matrix has every row from section 4;
- the template requires UML, algorithms without code, code quotations;
- the template requires method names, parameters, branch simulations, test mapping.

### D1 - foundation stack

The projects:

- `00.Core`
- `00.TensorCore`
- `01.Tokenizer`
- `02.DatasetPipeline`
- `03.TransformerModel`
- `04.TrainingLoop`
- `05.Embeddings`
- `09.Inference`
- `33.MatrixAlgorithms`

Gate:

- `00.Core` explains the five-level learning hierarchy;
- it is clearly written that training lives only on `ILearningMachine`;
- the tensor/model docs do not hide product logic inside math infrastructure.

### D2 - retrieval, search, graph, RAG, compression

The projects:

- `06.VectorSearch`
- `07.GraphEngine`
- `08.GraphRag`
- `12.SearchEngine`
- `24.Compression`

Gate:

- BM25, KNN, PageRank, graph retrieval are called infrastructure/bootstrap;
- there is a section "what this does not prove";
- there is no claim "this is trainable reasoning" if it is retrieval.

### D3 - DPO, LoRA, continuous learning, model server

The projects:

- `10.LoRA`
- `11.DPO`
- `14.MachineLearning`
- `14.ContinuousLearning`
- `16.AutonomousLearning`
- `18.CapabilityTraining`
- `25.ModelServer`
- `26.TrainableRouter`

Gate:

- DPO explains chosen/rejected and near-miss negatives;
- the model server explains manifest, checkpoint, locator, import/export, fresh-load, continue-training;
- continuous learning explains the common/adaptive split.

### D4 - agent and orchestration

The projects:

- `15.OrchestratorModel`
- `21.AgentInfrastructure`
- `21.AgentInfrastructure.Desktop`
- `22.AgentAlgorithms`
- `22.AgentAlgorithms.Desktop`
- `23.OssEquivalents`
- `23.OssEquivalents.Desktop`
- `23.SemanticCompilerAdapter`
- `29.SemanticCompiler`

Gate:

- every orchestration branch has a simulation row;
- the user interrupt / authority boundary is documented for agent-facing projects;
- deterministic pipeline steps are not called trainable decisions.

### D5 - trainable product domains

The projects:

- `27.TranslationDomain`
- `27.TranslationDomain.Tools`
- `42.ProjectWikiDomain`
- `43.LearningLocalWikiData`
- `43.LearningLocalWikiData/tools/ProjectWikiTrainingRunner`
- `43.LearningLocalWikiData/tools/PluginHostInvocationHarness`
- `43.LearningLocalWikiData/tools/WikiContextHook`
- `43.SmartSkillsDomain`

Gate:

- `27.TranslationDomain` shows training, inference, export/import, continue-training, checkpoint guard;
- `42.ProjectWikiDomain` separates documentation graph, project wiki, OrchestrationPlanMachine, build-time audit helpers;
- `43.SmartSkillsDomain` honestly distinguishes the trained `SkillSelectionMachine`, the skeleton `PromptToTaskMachine`, the skeleton `OrchestrationReasoningMachine`, host API boundary;
- no skeleton machine is described as a trained feature.

### D6 - experiments and inspection

The projects:

- `34.Experiments`
- `35.ExperimentsV2`
- `36.LibraryComparison`
- `28.SemanticNlp`
- `LlmInspector.Core`
- `LlmInspector`
- grouped `experiments-v2/*/runner/*`

Gate:

- active/historical/generated runner statuses are separated;
- the runners are grouped if they are not an active product path;
- the inspector docs explain input/output and the core/UI split.

### D7 - extension repo docs

Repositories:

- `C:\Projects\claude-xiigen-smart-skills`
- `C:\Projects\cursor-xiigen-smart-skills`
- `C:\Projects\codex-xiigen-smart-skills`

Gate:

- every repo has `docs/PROJECT-DOC.md`;
- the README refers to it;
- the real source entrypoint is named;
- the request/response flow up to `llm_mvp_core` is shown;
- the debug behavior is described;
- JSON/PS1 evidence is not passed off as a plugin implementation;
- the code quotations are taken from the real JS/TS/PS1 entrypoint and not from reports.

### D8 - navigation and final review

Files:

- `docs/projects/PROJECT-DOCUMENTATION-INDEX.md`
- `docs/ARCHITECTURE.md`
- `docs/SUBPROJECT-MAP.md`
- README links in the extension repo

Gate:

- the index refers to all project docs;
- `SUBPROJECT-MAP.md` points to the new docs;
- `ARCHITECTURE.md` no longer tries to hold all details but leads to the per-project docs;
- the coverage matrix says: done / not applicable / repair required for every project.

## 7. The template of a bounded work order

```text
DOC-WO-XX: <project>
Max active time: 15 minutes
Mode: documentation-only

Allowed files:
  - docs/projects/<project>.md
  - docs/projects/_status/coverage-matrix.json
  - README link if needed

Mandatory reads:
  - AGENTS.md
  - CLAUDE.md
  - docs/projects/PROJECT-DOCUMENTATION-TEMPLATE.md
  - docs/SUBPROJECT-MAP.md row for this project
  - docs/ARCHITECTURE.md relevant section
  - docs/COMPONENT-INTERFACES.md relevant section
  - every source file quoted in the doc

Required skills/guides:
  - implementation-doc-uml-SKILL.md
  - implementation-doc-algorithms-SKILL.md
  - implementation-doc-code-refs-SKILL.md
  - implementation-doc-status-SKILL.md
  - implementation-doc-hierarchy-SKILL.md when ILearningMachine/ILogical* appears

Deliverable:
  - Russian human-readable project document
  - coverage matrix row update

Gate:
  - UML has notes and simulations
  - algorithms name class + method + parameters
  - code quotes are exact and current
  - stubs and deterministic helpers are labelled honestly
  - test/QA mapping exists or gap is explicit
```

## 8. How the architect checks every document

1. Can the project be understood without reading the code as the first step?
2. Is the UML imported into draw.io?
3. Does every arrow have an example of the input and the expected result?
4. Is there class + method + parameters for every algorithm?
5. Is the algorithm itself described and not only "what it must do"?
6. Are the code quotes short and explained?
7. Does the document describe the current implementation, not a future wish?
8. Are stubs and the partial status honestly named?
9. Are deterministic helpers not hidden as trainable logic?
10. Is there a link to tests, QA or an honest documentation gap?

If at least one point does not pass, the document is not accepted. The next step is a documentation repair and not an implementation.

## 9. Completion matrix

| Requirement | Evidence | Status |
|---|---|---|
| All core projects are covered | Section 4.1 + coverage matrix | Planned |
| All extension repos are covered | Section 4.2 + coverage matrix | Planned |
| Human Russian language | Template + review gate | Planned |
| UML for draw.io | Part 1 | Planned |
| No-code algorithms | Part 2 | Planned |
| Code quotations + explanation | Part 3 | Planned |
| Only the actual implementation | Code quote rule + stub honesty | Planned |
| No hidden deterministic shortcut | D2/D5 gates | Planned |
| Documentation follows code | Mandatory source reads | Planned |
| Test/QA mapping | Review gate | Planned |

## 10. What this plan does not do

The plan does not:

- change production code;
- train models;
- start broad tests;
- change runtime extension behavior;
- declare that the existing documentation is already complete;
- accept JSON/PowerShell/smoke reports as a replacement of an explanation of the real code.

## 11. The first step after the acceptance

Start D0:

1. Create `docs/projects/PROJECT-DOCUMENTATION-TEMPLATE.md`.
2. Create `docs/projects/PROJECT-DOCUMENTATION-INDEX.md`.
3. Create `docs/projects/_status/coverage-matrix.json`.
4. Fill the matrix with all projects and extension repos from section 4.

Before the review of D0 the mass writing of project docs must not be started: first it is necessary to prove that the template itself does not admit the old error "the UML is too high-level, there are no algorithms, the code quotes do not explain the behavior".
