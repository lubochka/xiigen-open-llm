# SESSION PROMPT AND SKILLS ADAPTATION PLAN — LlmFromScratch
## Adaptation of XIIGEN-SESSION-START-PROMPT-v5.4 and the skills to the LlmFromScratch project
## v1.0

---

## What we do and why

XIIGEN-SESSION-START-PROMPT-v5.4 is a powerful session management system,
but it contains ~200 references to XIIGen-specific concepts:
`DataProcessResult`, `MicroserviceBase`, `DNA patterns`, `scope_isolation`,
`Elasticsearch`, `NestJS`, `TypeScript`, `TIER-A/B/C`, `flow-slug`, portability, etc.

All this is irrelevant for LlmFromScratch (.NET 9, C#, from-scratch ML).

**The strategy: do not rewrite — cut out and replace.**
The core (Round Contract, Human Override, Human Language, Stop Format, Session Types)
remains identical. Only the domain-specific parts change.

**The result:** three files:
1. `docs/SESSION-START-PROMPT.md` v2.0: a full replacement of the current v1.0
2. `docs/HOW-TO-USE-SKILLS.md` v2.0: an extension of the current one (not a replacement)
3. `docs/skills/`: 3 new skills + 3 updated ones

---

## Map of the changes

### What remains without changes (from XIIGEN v5.4)

| Section | Why keep it |
|---|---|
| Human Override Protocol (4 levels) | Universal: applicable to any project |
| Human Language rule (without shortcodes) | Universal |
| Round Contract (5 checks) | Universal: already in AGENTS.md |
| Mandatory Stop Format | Universal |
| Behavioral corrections quick-reference | Applicable: goal drift, ignored feedback, etc. |
| Session type classification | Applicable: ARCHITECT / EXECUTOR / REVIEW / EXPERIMENT |
| Session Boot Protocol | Adapt the structure, replace the files |

### What to remove completely (XIIGEN-only)

| Remove | Reason |
|---|---|
| PRE-FORK GATE | There are no forks, no tenant-CI, no GitHub Actions fork flow |
| Flow lifecycle (Phase G/H/I, Tier A/B/C/D) | There is no flow lifecycle: there is a subproject lifecycle |
| Auth plan (Phases 1-4, JWT/RBAC) | There is no multi-tenant auth: there is no sense |
| `XIIGEN-DESIGN-ARCHITECT-SESSION-GUIDE` | This document does not exist in the project |
| DNA patterns 1-9 | Replace by the 10 Rules from CLAUDE.md |
| `scope_isolation`, `DataProcessResult`, `MicroserviceBase` | These concepts do not exist |
| Elasticsearch / SQS / Redis fabric | These dependencies do not exist |
| `TRANSLATION-MAP.md` loading | There are no shortcodes in LlmFromScratch |
| NDJSON arbiter requirements | There are no arbiters |
| `flow-slug`, portability checks | There are no flows in this sense |

### What to replace (adapt)

| XIIGEN concept | LlmFromScratch equivalent |
|---|---|
| `XIIGEN-DESIGN-ARCHITECT-SESSION-GUIDE` | `docs/SUBPROJECT-MAP.md` + `docs/DECISIONS-LOCKED.md` |
| DNA patterns 1-9 | 10 Rules from `CLAUDE.md` |
| `DataProcessResult<T>` | `OperationResult<T>` |
| `MicroserviceBase` | `BaseService` |
| `scope_isolation` arbiter | `NullSessionStorage` pattern |
| TIER-A/B/C/D certification | Subproject completion gate (Gate B) |
| `failures === 0` (NestJS jest) | `dotnet test → 0 failed` |
| `npx tsc --noEmit` | `dotnet build → 0 errors` |
| Flow sessions (GENERATION, QA, MAINTENANCE) | EXECUTOR, EXPERIMENT, REVIEW |
| HOW-TO-USE-SKILLS-v5.4.md (129 skills) | `docs/HOW-TO-USE-SKILLS.md` (6 skills) |
| SKILL-INDEX-v4.4.0 | `docs/HOW-TO-USE-SKILLS.md` (inline) |
| `build-state.json` stale count | `dotnet test` real count (already in v1.0) |

---

## Phase 1 — Update SESSION-START-PROMPT.md (v1.0 → v2.0)

**File:** `docs/SESSION-START-PROMPT.md`
**Principle:** take the structure of XIIGEN v5.4, replace the content.

### Structure of v2.0

```markdown
# LlmFromScratch — Session Start Prompt v2.0

---

## HUMAN OVERRIDE PROTOCOL (ALWAYS WINS)
[← take verbatim from XIIGEN v5.4 — universal]

---

## HUMAN LANGUAGE — NO SHORTCODES OUTSIDE CODE FENCES
[← take verbatim from XIIGEN v5.4 — universal]
Remove the reference to TRANSLATION-MAP.md (it is not needed, there are no shortcodes in LlmFromScratch)

---

## ROUND CONTRACT — Before every response
[← take verbatim from XIIGEN v5.4 — universal]
Behavioral corrections quick-reference table — keep

---

## SESSION BOOT PROTOCOL — fires automatically

When Luba opens a session, automatically:

Step 1 — Read project rules:
    cat CLAUDE.md      # 10 Rules, BaseService, OperationResult<T>
    cat AGENTS.md      # Human Override, Round Contract, 6 OP rules

Step 2 — Read current state:
    dotnet test Tests/LlmFromScratch.Tests.csproj --no-build 2>&1 | tail -5
    # Record: N passed, 0 failed — if failed > 0: stop and report

Step 3 — Read reference documents:
    cat docs/SUBPROJECT-MAP.md          # what each subproject does + status
    cat docs/DECISIONS-LOCKED.md        # D-01..D-12 locked decisions
    cat docs/EXPERIMENT-RESULTS-MAP.md  # E01-E50 results + SCALE_UP flags

Step 4 — Load session-type skill (see Session Type Classification below)

Step 5 — State where you are (one paragraph):
    - session type
    - branch name
    - test baseline right now
    - what you are starting

---

## SESSION TYPE CLASSIFICATION

### EXECUTOR — implement a plan
Load: docs/skills/dev-safety-SKILL.md + docs/skills/code-execution-SKILL.md
Gate: every phase ends with dotnet build (0 errors) + dotnet test (0 failed) + commit

### ARCHITECT — design, feasibility, structural thinking
Load: docs/skills/plan-review-SKILL.md + docs/skills/no-product-decisions-SKILL.md
Rule: produce a .md plan file, present it, stop. No code in ARCHITECT mode.
Wait for "go" or "proceed" before writing any code.

### EXPERIMENT — design or run an E-N experiment
Load: docs/skills/experiment-design-SKILL.md + docs/skills/code-execution-SKILL.md
Rule: every experiment has baseline, enhanced, metric, and tier declared.

### REVIEW — evaluate a plan or code output
Load: docs/skills/plan-review-SKILL.md
Rule: check all 5 FC questions before approval.

DEFAULT: every session starts as ARCHITECT unless declared otherwise.

---

## MANDATORY STOP FORMAT

Before every approval wait, produce:

    ROUND CONTRACT:
    1. Baseline:    [N tests passing, 0 failing — from dotnet test]
    2. Current:     [run dotnet test now — actual numbers]
    3. Produced:    [exactly what changed this turn — files, tests, commands]
    4. Phase gate:  [what "done" looks like — exact bash assertion]
    5. Gap:         [what is still missing between item 3 and item 4]

    SESSION GOAL: [verbatim goal from session opening]
    THIS ROUND PRODUCED: [named artifact or decision]
    OUTPUT CONTRACT: MET / PARTIAL / NOT MET
    LAST CORRECTION: [quote if Luba corrected anything, else NONE]

---

## QUICK REFERENCE

    10 Rules:              CLAUDE.md
    Subproject map:        docs/SUBPROJECT-MAP.md
    Locked decisions:      docs/DECISIONS-LOCKED.md
    Experiment results:    docs/EXPERIMENT-RESULTS-MAP.md
    Skills:                docs/HOW-TO-USE-SKILLS.md
    Session plans:         docs/plans/
    Build state:           dotnet test (always live — not build-state.json)

---

## THE 10 RULES — quick ref (full text in CLAUDE.md)

    Rule 1:  OperationResult<T> everywhere — no throw, no null
    Rule 2:  Fabric First — interfaces, not concrete types
    Rule 3:  Every line has a comment
    Rule 4:  Zero failures is a hard gate
    Rule 5:  Read before touching
    Rule 6:  One commit per phase
    Rule 7:  Test-before-after (metric measured before AND after)
    Rule 8:  Gate B per placement (measurable, not "works correctly")
    Rule 9:  No abbreviations without expansion
    Rule 10: No external ML frameworks
```

### Gate B of Phase 1

```bash
# The file is created and is in the right place:
cat docs/SESSION-START-PROMPT.md | grep "Session Start Prompt v2.0"
# Expectation: one line

# There are no XIIGEN-specific words:
grep -n "DNA pattern\|MicroserviceBase\|DataProcessResult\|scope_isolation\|TIER-A\|flow-slug\|NestJS\|Elasticsearch\|PRE-FORK GATE" \
  docs/SESSION-START-PROMPT.md
# Expectation: 0 lines

# There are references to the right project files:
grep -n "CLAUDE.md\|SUBPROJECT-MAP\|DECISIONS-LOCKED\|EXPERIMENT-RESULTS" \
  docs/SESSION-START-PROMPT.md | wc -l
# Expectation: >= 4 lines
```

---

## Phase 2 — Update HOW-TO-USE-SKILLS.md (v1.0 → v2.0)

**File:** `docs/HOW-TO-USE-SKILLS.md`
**Principle:** extend the current one (do not break what works), add activation triggers.

### New content of v2.0

```markdown
# HOW-TO-USE-SKILLS.md — When to load which skill
## v2.0: activation triggers + experiment triggers added

---

## Load order: always start here

    Step 1: cat CLAUDE.md + AGENTS.md           (every session)
    Step 2: dotnet test — record baseline        (every session)
    Step 3: load session-type skill (table below)
    Step 4: load activation triggers if applicable

---

## Session type → skills

| Session type | Load before first output |
|---|---|
| EXECUTOR | dev-safety-SKILL.md + code-execution-SKILL.md |
| ARCHITECT | plan-review-SKILL.md + no-product-decisions-SKILL.md |
| EXPERIMENT | experiment-design-SKILL.md + code-execution-SKILL.md |
| REVIEW | plan-review-SKILL.md |

---

## Activation triggers — load when condition is true

| When | Load |
|---|---|
| Any test fails unexpectedly | mental-debug-SKILL.md |
| Plan has no Gate B | plan-review-SKILL.md |
| Choosing between two design approaches | no-product-decisions-SKILL.md |
| New experiment E-N designed | experiment-design-SKILL.md |
| Commit about to happen | dev-safety-SKILL.md |
| New .cs service file created | dev-safety-SKILL.md (Rule 1 + Rule 2 check) |
| Subproject phase completing | code-execution-SKILL.md (Gate B check) |
| SCALE_UP result in experiment | experiment-design-SKILL.md (Tier escalation) |
| D-09 max_weight used anywhere | experiment-design-SKILL.md (formula reminder) |
| ProbeNeuralNetwork used | experiment-design-SKILL.md (vocabSize=22 reminder) |
| E20 pipeline order referenced | experiment-design-SKILL.md (StackDetector first) |
| New subproject 12-17 started | code-execution-SKILL.md + plan-review-SKILL.md |
| ISemanticCompiler injected into new class | dev-safety-SKILL.md (Fabric First check) |

---

## Skill index

| Skill file | What it governs |
|---|---|
| code-execution-SKILL.md | Test gate, tier system, Gate B format |
| dev-safety-SKILL.md | Build gate, commit discipline, Rule 1+2 quick check |
| experiment-design-SKILL.md | Experiment structure, SCALE_UP, locked decisions D-03..D-10 |
| mental-debug-SKILL.md | Test failure triage, 4-step debug protocol |
| no-product-decisions-SKILL.md | When to stop and ask Luba vs self-resolve |
| plan-review-SKILL.md | FC-1..FC-12, Gate B format, 5 questions |
```

### Gate B of Phase 2

```bash
grep -c "activation trigger\|When.*Load\|Activation" docs/HOW-TO-USE-SKILLS.md
# Expectation: >= 3 lines

grep -n "experiment-design-SKILL\|D-09\|vocabSize\|ProbeNeuralNetwork\|StackDetector" \
  docs/HOW-TO-USE-SKILLS.md
# Expectation: activation triggers for D-09, vocabSize=22, E20 are present
```

---

## Phase 3 — Create 3 new skills + update 3 existing ones

### New skill 1: `docs/skills/experiment-design-SKILL.md`

```markdown
# experiment-design-SKILL.md — Design and run experiments correctly

## When to load
Load for any EXPERIMENT session. Load when a SCALE_UP result is found.
Load when designing a new E-N experiment from scratch.

## Experiment structure — every experiment must have all five

    ExperimentId:         "E-N-NAME" (unique, from EXPERIMENT-RESULTS-MAP.md)
    Baseline:             what the system does without the change
    Enhanced:             what the system does with the change
    Metric:               one named, measurable number (not "better")
    Tier:                 1 (1-10 files), 2 (11-100), 3 (100+)

## Tier escalation rule
FAILED at Tier 2 does not mean the hypothesis is wrong.
It means: escalate to Tier 3 before final verdict.
SCALE_UP flag in EXPERIMENT-RESULTS-MAP = "needs more data, algorithm correct."

## Three critical rules — always active (from DECISIONS-LOCKED.md)

### D-07 — StackDetector before normalisation (E20)
    CORRECT:   StackDetector → RouteClassifier → SemanticNormalizer → FamilyCollapser → LogicExtractor
    WRONG:     SemanticNormalizer → StackDetector (destroys C#/TS/PY markers)

### D-09 — max_weight is dynamic, never a constant ×10
    maxWeight = totalExamples / (numClasses × rareExamples)
    // Example: 1000 examples, 5 domains, 50 security → maxWeight = 4.0
    // NEVER: const double maxWeight = 10.0;
    // Reason: E44v2 −98% — constant ×10 caused catastrophic forgetting

### D-08 — StratifiedSplit for all experiments
    Use StratifiedSplit, not RandomSplit(seed:42).
    Reason: E40 / E42 failed because seed-42 put all rare classes in val-set.
    StratifiedSplit.cs exists in 35.ExperimentsV2/Infrastructure/.

## ProbeNeuralNetwork rules
    vocabSize MUST be 22 — not 12, not 10.
    LogicExtractor returns predicates 0-21 (22 total).
    Wrong vocabSize → IndexOutOfRangeException on first TrainStep.

## Locked decisions quick reference (D-01..D-12)
Load docs/DECISIONS-LOCKED.md for full table.
D-01: OperationResult<T>  D-02: Fabric First  D-03: 5-level compression
D-04: Domain names (CODE_Q/BUG/PLAN/ARCH/REFACTOR — short form in code)
D-05: LoRA 2MB per project  D-06: 70/30 Replay Buffer  D-07: StackDetector first
D-08: StratifiedSplit  D-09: dynamic max_weight  D-10: BM25+KNN fusion
D-11: No external ML frameworks  D-12: Domain labels — short in code, long in comments
```

### New skill 2: `docs/skills/no-product-decisions-SKILL.md` (update of an existing one)

```markdown
# no-product-decisions-SKILL.md — When to stop vs self-resolve

## When to load
Load for ARCHITECT sessions. Load when a plan contains two design alternatives.

## The rule
If a plan requires choosing between two approaches that affect:
- user-facing behaviour
- public API shape
- architectural direction
- locked decision (D-01..D-12)

→ STOP. Present both options. Wait for Luba's decision.
→ Do not self-select. Do not pick the "obviously better" one.

## Exception: purely implementation details
Minor implementation choices (variable names, internal helper structure,
test helper naming) may be self-resolved without stopping.
The test is: "would changing this require updating DECISIONS-LOCKED.md?"
If yes → stop. If no → proceed.

## Three anti-patterns (from behavioral corrections)
1. Declaring a visual regression "correct behaviour" without asking Luba
2. Marking a phase done when Gate B is not met
3. Processing a mid-session file without asking whether to switch tasks
```

### Update: `docs/skills/plan-review-SKILL.md` (add FC checks)

```markdown
# plan-review-SKILL.md — Check a plan before implementation
## v2.0: FC-1..FC-12 checks added

## When to load
Load for ARCHITECT sessions before writing a plan.
Load for REVIEW sessions when evaluating a submitted plan.

## The 12 FC checks — run before approving any plan

### FC-1 — Count drift
Every test count appears exactly once as a running total.
877 → 880 → 885. Each number in exactly one place. No contradictions.

### FC-2 — Path errors
Every file path is verified against the actual codebase.
grep -n "class BaseService" path/to/file.cs before writing "extends BaseService".

### FC-3 — Phantom components
Every component mentioned in the plan exists in exactly one phase.
No component appears in two phases. No phase creates a component not in the table.

### FC-4 — Duplicate test numbers
No test count appears twice (except baseline in pre-condition and Round Contract).

### FC-5 — Missing coverage
Every component in the component map has at least one test.
No phase completes without a test that verifies its output.

### FC-6 — Stale numbers
Baseline is read live from dotnet test — not copied from memory.
If a parallel plan ran, recalculate all target counts from the new baseline.

### FC-7 — Phase placement
Every phase has: deliverable + Gate B + commit message.
No phase ends without all three.

### FC-8 — Self-containment
No plan references "see master plan" or "per CLAUDE.md rule X" without inlining the rule.
Plans are self-contained documents.

### FC-9 — Gate B as literal bash
Every Gate B is a bash command that returns a number or string, not English prose.
"Verify it works" is not a Gate B. "Assert.Equal(4, result.Value!.Count)" is a Gate B.

### FC-10 — Type contract propagation
Every type used in the plan is verified to exist with that exact name and signature.
grep -rn "public interface ISemanticCompiler" before using ISemanticCompiler in a plan.

### FC-11 — Overview-detail consistency
The summary table and the phase detail sections must agree on file names and counts.
If the table says +5 tests but the detail shows 4 test methods → fail.

### FC-12 — Principles compliance
Rule 1: every public method returns OperationResult<T>.
Rule 2: every external dependency through an interface (Fabric First).
Rule 3: every BaseService subclass has (ISessionStorage storage) : base(storage).

## The 5 original questions (still required)
1. Does every placement have a Gate B?
2. Does every placement name exactly which file changes?
3. Are new tests listed by name and expected assertion?
4. Is the commit message specified?
5. Is the test count baseline stated?
```

### Update: `docs/skills/code-execution-SKILL.md` (add the subproject gate)

```markdown
# code-execution-SKILL.md — Test gate, tier system, Gate B format
## v2.0: subproject gate + BaseService reminder added

## When to load
Load for any session that adds, modifies, or reviews code or tests.

## Zero failures is a hard gate — Rule 4
dotnet test must report 0 failed before every commit.
Not "only new tests fail." Not "pre-existing failures excluded." Zero.

## One test = one metric (Rule 8)
    // ✅ Assert.Equal(0.895, result.BoundaryAccuracy, precision: 2);
    // ✅ Assert.True(enhanced > baseline, $"expected enhanced > {baseline}, got {enhanced}");
    // ❌ Assert.True(result.IsSuccess);  // too vague — what succeeded?

## Tier system for experiments
    Tier 1: 1-10 files    (unit validation)
    Tier 2: 11-100 files  (integration signal)
    Tier 3: 100+ files    (production signal)
FAILED at Tier 2 → escalate to Tier 3 (load experiment-design-SKILL.md).
SCALE_UP at any tier → needs more data, algorithm is correct.

## Subproject completion gate
Before any subproject phase is marked done, verify:

    dotnet build LlmFromScratch.sln   # zero errors
    dotnet test Tests/LlmFromScratch.Tests.csproj  # zero failures, count >= baseline
    git diff --name-only              # only expected files changed

## BaseService rule — every new service class
    public sealed class MyService : BaseService, IMyInterface
    {
        public MyService(ISessionStorage storage) : base(storage) { }
    }
    // ❌ public sealed class MyService : BaseService  // missing constructor
    // ❌ public sealed class MyService : IMyInterface  // missing BaseService

## OperationResult<T> rule — every public method
    // ✅ public OperationResult<string> GetName() => ...
    // ✅ public Task<OperationResult<bool>> SaveAsync(...) => ...
    // ❌ public string GetName() => ...  // no OperationResult wrapper
    // ❌ public bool Save() => ...       // bool without context
```

### Gate B of Phase 3

```bash
# All 6 skill files exist:
ls docs/skills/
# Expectation: code-execution-SKILL.md, dev-safety-SKILL.md, experiment-design-SKILL.md,
#            mental-debug-SKILL.md, no-product-decisions-SKILL.md, plan-review-SKILL.md

# experiment-design-SKILL.md contains the three critical rules:
grep -n "D-07\|D-09\|D-08\|StackDetector\|max_weight\|StratifiedSplit\|vocabSize" \
  docs/skills/experiment-design-SKILL.md
# Expectation: >= 6 lines (all three rules + their examples)

# plan-review-SKILL.md contains FC-1..FC-12:
grep -c "^### FC-" docs/skills/plan-review-SKILL.md
# Expectation: 12

# code-execution-SKILL.md contains the BaseService template:
grep -n "BaseService\|ISessionStorage\|: base(storage)" docs/skills/code-execution-SKILL.md
# Expectation: >= 3 lines
```

---

## Phase 4 — Delete the outdated, check the integrity

```bash
# Make sure that the old SESSION-START-PROMPT.md is replaced
cat docs/SESSION-START-PROMPT.md | grep "v2.0"
# Expectation: "Session Start Prompt v2.0"

# No XIIGEN words in docs/
grep -rn "DNA pattern\|MicroserviceBase\|DataProcessResult\|scope_isolation\
\|NestJS\|TypeScript\|Elasticsearch\|TIER-A\|flow-slug\|portability tier\
\|TRANSLATION-MAP\|PRE-FORK GATE" docs/
# Expectation: 0 lines

# The references in SESSION-START-PROMPT are correct (the files exist):
for f in docs/SUBPROJECT-MAP.md docs/DECISIONS-LOCKED.md docs/EXPERIMENT-RESULTS-MAP.md \
  docs/HOW-TO-USE-SKILLS.md CLAUDE.md AGENTS.md; do
  ls "$f" && echo "OK: $f" || echo "MISSING: $f"
done
# Expectation: all OK

# The tests did not break after the change of the documents:
dotnet test Tests/LlmFromScratch.Tests.csproj --no-build 2>&1 | tail -3
# Expectation: N passed, 0 failed (N = the same number as before phase 1)
```

### Commit of Phase 4

```bash
git add docs/SESSION-START-PROMPT.md docs/HOW-TO-USE-SKILLS.md docs/skills/
git commit -m "phase 4: SESSION-START-PROMPT v2.0, HOW-TO-USE-SKILLS v2.0, 3 skills updated — adapt from XIIGEN to LlmFromScratch"
git push
```

---

## The result: what has changed

| File | Before | After |
|---|---|---|
| `docs/SESSION-START-PROMPT.md` | v1.0 (5 steps, no Round Contract, no Stop Format) | v2.0 (Human Override + Round Contract + Stop Format + Session Types) |
| `docs/HOW-TO-USE-SKILLS.md` | v1.0 (4 session types, 5 activation triggers) | v2.0 (4 types + 13 activation triggers including D-09/vocabSize/E20) |
| `docs/skills/experiment-design-SKILL.md` | None | Created (D-07/D-08/D-09, vocabSize=22, StratifiedSplit, tier escalation) |
| `docs/skills/plan-review-SKILL.md` | v1.0 (5 questions) | v2.0 (5 questions + FC-1..FC-12) |
| `docs/skills/code-execution-SKILL.md` | v1.0 (tests + tiers) | v2.0 (+ BaseService template + subproject gate) |
| `docs/skills/no-product-decisions-SKILL.md` | Minimal | v2.0 (when to stop vs decide independently) |

**What is NOT added (deliberately):**
- PRE-FORK GATE: there is no fork workflow
- TRANSLATION-MAP.md: there are no shortcodes in LlmFromScratch
- Auth plan checks: there is no multi-tenant auth
- 129 skills from XIIGEN HOW-TO-USE: 6 skills are enough for this project
- TIER-A/B/C certification: the subproject Gate B covers the same

---

## The order of the execution in Claude Code

```bash
# Start after the completion of ORCHESTRATOR-MODEL-SESSION-PLAN-v1.1

# 1. Check the baseline:
dotnet test Tests/LlmFromScratch.Tests.csproj --no-build 2>&1 | tail -3

# 2. Create SESSION-START-PROMPT.md v2.0
# 3. Update HOW-TO-USE-SKILLS.md v2.0
# 4. Update/create 6 skill files
# 5. Run the Gate B checks from every phase
# 6. One commit: phase 4 (all 4 phases are documents, not code — they do not break the tests)

dotnet test Tests/LlmFromScratch.Tests.csproj --no-build 2>&1 | tail -3
# Expectation: the same count as at the beginning — documents do not change the tests
```

---

*If this plan diverges from the content of the current files in the repository,
the current files govern. Read CLAUDE.md and AGENTS.md before the adaptation.*
