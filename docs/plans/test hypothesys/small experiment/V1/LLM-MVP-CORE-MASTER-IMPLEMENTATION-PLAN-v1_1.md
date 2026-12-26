# LLM-MVP-CORE: Master Implementation Plan v1.0
## Implementation of E01-E50 — Subprojects 12–17
## Detailed plan for Claude Code v1.0

**Ground:** 50 experiments completed. 28 PASS, 4 SCALE_UP, 18 FAILED/ARCH.
**This document does not concern XIIGen.**

---

## What is already done (not part of this plan)

| What | Where | Status |
|---|---|---|
| Base pipeline 01-11 | `/home/claude/llm_mvp2/llm_mvp_core/` | ✅ done |
| AgentInfrastructure 21 | `21.AgentInfrastructure/` | ✅ db80dc5 |
| AgentAlgorithms 22 v5.0 | plan ready, not implemented | ⏳ next |
| OssEquivalents 23 | `23.OssEquivalents/` | ✅ done |
| Session & Skills library | plan ready | ⏳ next |
| Experiments E01-E50 | `35.ExperimentsV2/` | ✅ done |

---

## Canonical domain names

Use them uniformly everywhere: in the enum, in code, in tests, in documents.

| Short (in code) | Full (in comments) | What it means |
|---|---|---|
| `CODE_Q` | CodeQuestion | A question about how code works, an explanation |
| `BUG` | BugFix | Correcting a bug |
| `PLAN` | Planning | Planning, the architecture of a task |
| `ARCH` | Architecture | System design |
| `REFACTOR` | Refactoring | Improving code without changing behaviour |

The short forms (`CODE_Q`, `BUG`, `PLAN`, `ARCH`, `REFACTOR`) are used
in enum values and comparisons. The long forms only in comments.
This list is the single source of truth. D-04 in DECISIONS-LOCKED.md
and all plans of subprojects 12 and 15 must use exactly these names.

---

## Six subprojects — order and dependencies

```
01.Tokenizer ──────┐
09.Inference ──────┤──► 12.SemanticCompiler ──┬──► 13.VS Extension
10.LoRA ───────────┤                          │
11.DPO ────────────┤──► 14.ContinuousLearning─┤
22.AgentOrchestrator──► 15.OrchestratorModel  │──► 17.DynamicDomains
                        16.AutonomousLearning ─┘
```

**Three independent tracks that can be run in parallel:**
- Track A: 12 → 13 (compressor + VS Extension)
- Track B: 12 → 14 → 16 (training)
- Track C: 22 → 15 → 17 (orchestrator)

12.SemanticCompiler is needed by all of them — it comes first.

---

---

# Subproject 12 — SemanticCompiler
## All E01-E27 results in one pipeline

**Folder:** `12.SemanticCompiler/`
**Days:** 15
**Depends on:** 01.Tokenizer, 09.Inference (already done)

### Structure

```
12.SemanticCompiler/
├── Compression/
│   ├── AstTokenizer.cs         — E01 +93%: AST instead of BPE
│   ├── RoleAssigner.cs         — E08+E09 +56%/+45%: syntactic roles
│   ├── SemanticNormalizer.cs   — E15 +9.7%: stop words + stemming
│   ├── FamilyCollapser.cs      — E16 +8.4%: family grouping
│   └── LogicExtractor.cs       — E17 +97%: predicates → 5% of the size
├── Routing/
│   ├── StackDetector.cs        — E20: C#/TS/PY BEFORE normalization
│   └── RouteClassifier.cs      — E18: 95% domain accuracy
├── Planning/
│   ├── Decomposer.cs           — E21 +143%: subtask boundaries
│   ├── StopSignalDetector.cs   — E33 +25%: when to stop
│   └── DependencyGraph.cs      — E35 +30%: A→B vs A||B
├── Translation/
│   ├── PatternClassifier.cs    — E25 +154%: SVO/SOV/VSO
│   ├── ContextualDictionary.cs — E26 +150%: word + context
│   └── PatternReorderer.cs     — E27 +250%: into English SVO
└── Beautification/
    ├── TemplateBeautifier.cs   — E23 +820%: SUCCESS=RETURN mapping
    ├── CSharpBeautifier.cs     — predicates → C# code
    └── MergeAssembler.cs       — merge the answers of the domains
```

### Key implementation rules

**E20 CRITICAL — pipeline order:**
```
RIGHT:     StackDetector → RouteClassifier → E15 → E16 → E17
WRONG:     E15 → E16 → StackDetector (the markers are destroyed)
```

**E23 CRITICAL — SUCCESS=RETURN mapping:**
```csharp
// Without it: template_match_rate = 10.9%
// With it:    template_match_rate = 100%
["VALIDATE_OP(X) → SUCCESS"] = "return Validate({X});",  // SUCCESS = return!
```

**E44 CRITICAL — the max_weight formula:**
```csharp
// NOT a constant ×10 — this caused catastrophic forgetting
double maxWeight = totalExamples / ((double)numClasses * rareExamples);
// With 1000 examples, 5 classes, 50 security: maxWeight = 4.0
```

### Gate B

```bash
# Full pipeline on Tier 3 (xiigen 343 + TS + PY files):
# E17 perplexity on the test: < 10.0 (was 5.6 in the experiment)
# E18 domain accuracy: > 90%
# E23 template_match_rate: = 100%
# E20 StackDetector: TypeScript found BEFORE normalization
dotnet test --filter "SemanticCompiler" --no-build
```

---

# Subproject 13 — VisualStudioExtension
## Local AI assistant in the IDE

**Folder:** `13.VisualStudioExtension/`
**Days:** 15
**Depends on:** 09.Inference, 12.SemanticCompiler, 23.OssEquivalents (McpTransport)

### Architecture

```
User in VS / VS Code / JetBrains / Cursor
         ↕ Named Pipe (McpTransport from 23 — already done!)
LlmServer.exe (background process)
         ↕ inside
12.SemanticCompiler → 09.Inference → answer
```

### Structure

```
13.VisualStudioExtension/
├── LlmServer/
│   └── Program.cs              — load the model + Named Pipe loop
├── Chat/
│   ├── ChatToolWindow.cs       — VSIX ToolWindow
│   └── ChatWindowControl.xaml  — WPF UI (input field + feed)
├── Context/
│   └── VsSolutionContextProvider.cs — DTE.ActiveDocument + Solution
└── Server/
    └── LlmServerProxy.cs       — client to the Named Pipe
```

### VS Code / JetBrains (one JSON file, no plugin needed)

```json
// .vscode/mcp.json — VS Code, Cursor, JetBrains 2025.2+
{
  "servers": {
    "llm-local": {
      "type": "stdio",
      "command": "LlmServer.exe"
    }
  }
}
```

Visual Studio (full) — a separate VSIX.
VS Code, Cursor, JetBrains 2025.2+ — only mcp.json.

### Freemium monetization model

Activation through the website (like Tabnine/Wallaby):
- **Free:** Small 29M model, basic chat
- **Pro $15-30/month:** Default 888M, LEGACY + DOCS domains
- **Enterprise $50-100/seat:** air-gapped, corporate server, SLA

### Gate B

```bash
# Integration test:
# 1. LlmServer.exe starts
# 2. The Named Pipe accepts a connection
# 3. The answer to "Add null check" arrives in < 5 seconds
# 4. VS Code mcp.json connects without errors
```

---

# Subproject 14 — ContinuousLearning
## LoRA adaptation to the user's project

**Folder:** `14.ContinuousLearning/`
**Days:** 12
**Depends on:** 10.LoRA, 11.DPO, 12.SemanticCompiler

### Structure

```
14.ContinuousLearning/
├── ProjectIndexer.cs      — scan the project → domain datasets
├── DomainDatasetCache.cs  — SQLite: (prompt, answer, domain, weight, type)
├── FeedbackRouter.cs      — ACCEPTED/EDITED/REJECTED → DPO pair
├── IncrementalTrainer.cs  — LoRA fine-tuning on new examples
└── DomainModelRegistry.cs — base.bin + project.lora ≤2 MB
```

### Three feedback signals

```
Accepted answer → positive example (chosen)    → domain dataset
Rejected        → negative example (rejected)  → domain dataset
Edited by hand  → DPO pair: chosen=edit, rejected=original
```

DPO pairs are 10x more valuable than normal examples (information about what NOT to do).

### The max_weight parameter

```csharp
// It MUST be calculated dynamically (lesson of E44):
public double ComputeMaxWeight(int totalExamples, int numClasses, int rareExamples)
    => totalExamples / ((double)numClasses * rareExamples);
// DO NOT hard-code ×10
```

### Gate B

```bash
# First specialization test (E28v2 at Tier 3):
# ProjectAdaptor: adapted_accuracy > generic_accuracy
# If not → this is a real failure of LoRA, make the decision
dotnet test --filter "ContinuousLearning" --no-build
```

---

# Subproject 15 — OrchestratorModel
## Episode decomposition + launching agents

**Folder:** `15.OrchestratorModel/`
**Days:** 12
**Depends on:** 12.SemanticCompiler, 22.AgentOrchestrator (after v5.0)

### Components (all confirmed by experiments)

```
15.OrchestratorModel/
├── EpisodeClassifier.cs      — E18 RouteClassifier: task type
├── EpisodeDecomposer.cs      — E32 +11%: RESEARCH→4-5, BUILD→2-3
├── StopSignalDetector.cs     — E33 +25%: 4 stop signals
├── DependencyGraph.cs        — E35 +30%: order + parallelism
├── AgentLauncher.cs          — launch an agent for a sub-episode
├── ResultMerger.cs           — E23 Beautifier: merge the answers
└── EpisodeMemory.cs          — DomainDatasetCache from 14 for the history
```

### Training data (already exists)

220 episodes from EPISODE-MAP-EXTENDED.md = a ready corpus:
- INPUT: "what the user wanted"
- OUTPUT: how the task is divided + dependencies + where to stop

### QualityOrchestrator (16 checks before every STOP)

```
Normal orchestrator (horizontal):
  task → [agent A, agent B] → Merger

QualityOrchestrator (vertical):
  result → [check 1..16] → PASS or → correction
```

### Gate B

```bash
# "Deploy new application" → the right order:
# [ARCH, CODE_Q, DevOps] where ARCH is at level 0
# StopSignal at 3 levels does not go deeper
dotnet test --filter "OrchestratorModel" --no-build
```

---

# Subproject 16 — AutonomousLearning
## Autonomous data collection + training at night

**Folder:** `16.AutonomousLearning/`
**Days:** 10
**Depends on:** 14.ContinuousLearning, 12.SemanticCompiler

### Three-level store (≤2.5 GB always)

```
HOT  ≤500 MB  — raw data, deleted after the E01-E27 processing
WARM ≤1 GB    — predicates (5% of the source), rotated after 6 months
COLD ≤50 MB   — distilled LoRA adapter, does not grow
Base ≤0.9 GB  — base model, unchanged
```

### Structure

```
16.AutonomousLearning/
├── DataSourceDiscoverer.cs  — GitHub/SO/corporate by stack
├── TrustScorer.cs           — E40v2: 0.0-1.0 from the metadata
├── SourceFilter.cs          — date/domain/trust_score filters
├── IdleDetector.cs          — E41: CPU+input+battery+disk
├── DataPipeline.cs          — StackDetector→E15→E16→E17
├── ChunkBuilder.cs          — HOT/WARM/COLD + StratifiedSplit
└── AutonomousTrainer.cs     — E43 ReplayBuffer 70/30 + schedule
```

### User control

```
Sources:   [✓] Internal Git       Priority:  ████████ (1.0)
            [✓] GitHub dotnet/*   Priority:  ███████  (0.9)
            [ ] Internet (all)    Priority:  ░░░░     (off)

Filters: Date from [01.01.2022], language [C#][TS], trust ≥ [0.7]
Schedule: CPU < [15%], input delay [30 min], charge > [20%]

Security:     [ ] Internet ← Enterprise switches it off
              [✓] Corporate Git only
              [✓] Log the sources (audit trail)
```

### Gate B

```bash
# Night cycle simulation:
# IdleDetector: all 4 conditions → IDLE
# DataPipeline: 200 examples in 5 minutes
# AutonomousTrainer: LoRA training < 15 minutes
# HOT cleared after processing, WARM < 1 GB
dotnet test --filter "AutonomousLearning" --no-build

# MANDATORY: DataPipeline delegates to 12, does not copy the logic
grep -n "ISemanticCompiler" 16.AutonomousLearning/DataPipeline.cs
# There must be a line: ISemanticCompiler _compiler (constructor parameter)
# If not → FAIL: DataPipeline contains a duplicate copy of E15-E17
```

**Note:** `DataPipeline` in 16 takes `ISemanticCompiler` through the constructor
and delegates to `12.SemanticCompiler`. There is no implementation of
`StackDetector → E15 → E16 → E17` of its own in subproject 16. A bug in 12 is corrected
once — 16 gets the correction automatically.

---

# Subproject 17 — DynamicDomains
## New domain → find / train / extend

**Folder:** `17.DynamicDomains/`
**Days:** 10
**Depends on:** 14.ContinuousLearning, 15.OrchestratorModel

### Three paths for a new domain

```
RouteClassifier confidence < 0.6 → DomainExpansionOrchestrator
  ↓
  Path 1: ModelHub.Search → download a ready adapter (30 sec)
  Path 2: DataCollector → collect + train at night (3 nights)
  Path 3: Ask the user → the user clarifies what matters
```

### Structure

```
17.DynamicDomains/
├── DomainRegistry.cs        — registry: id, description, tasks, model, confidence
├── ModelHub.cs              — NuGet style for 2 MB LoRA adapters
├── IModelRepository.cs      — interface (public/corporate Hub)
├── DomainDiscoverer.cs      — analyses the tasks of the new domain
├── OrchestratorExpander.cs  — E49 +44%: dependency graph
└── TransferLearner.cs       — E50 +75%: from the nearest domain
```

### ModelHub monetization

```
Free:       download public adapters
Pro:        priority adapters
Enterprise: private ModelHub inside the perimeter
```

It is like NuGet/npm but for trained models.

### Gate B

```bash
# "Write Dockerfile for .NET app":
# RouteClassifier confidence < 0.6
# ModelHub finds the "devops-docker" adapter
# Download < 30 sec
# Next request "Create GitHub Actions" → confidence > 0.7 (the domain is known)
dotnet test --filter "DynamicDomains" --no-build
```

---

## Timeline and parallel tracks

```
Week 1-2:    22.AgentAlgorithms v5.0 + 21-23 Session Library
             (ContextWindowManager + AgentOrchestrator)

Week 3-5:    12.SemanticCompiler ← all three tracks start here

Track A      Track B             Track C
Week 6-8:    13.VS Extension     14.ContinuousLearning   15.OrchestratorModel
Week 9-10:   —                   16.AutonomousLearning    17.DynamicDomains

Total: ~10-12 weeks in parallel
```

## Not part of this plan (need more data)

| Experiment | Status | What is needed |
|---|---|---|
| E28-E31 v2 ProbeNN | SCALE_UP | Tier 3 data (≥200 files) |
| E22 RouteClassifier | SCALE_UP | TypeScript + Python dataset |
| E44-E45 Curriculum | SCALE_UP | Gradient + the right max_weight |

These three are checked in 14.ContinuousLearning with real LoRA —
PatternClassifier + LoRA layer + continued training on the project.
There, for the first time, there will be a real gradient signal.

## Final check of the whole system

After all six subprojects — an integration scenario:

```
User: "Write Dockerfile for this .NET app" (in the VS Extension)
  ↓
12.SemanticCompiler: compress the prompt → predicates
  ↓
RouteClassifier: confidence < 0.6 → new domain
  ↓
17.DynamicDomains: ModelHub → devops-docker.lora (30 sec)
  ↓
14.ContinuousLearning: load base.bin + devops-docker.lora
  ↓
09.Inference: generate the Dockerfile
  ↓
13.VS Extension: show it in the IDE chat
  ↓
User: accepted → FeedbackRouter → DomainDatasetCache
  ↓
16.AutonomousLearning: at night → continued training of the devops domain
```

The whole cycle: from the prompt to the answer < 5 seconds.
From an unfamiliar domain to a specialized model < 3 nights.
