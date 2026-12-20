# NEW-DOMAIN-DEVELOPMENT-GUIDE-v1.md
# How a new trainable domain is developed in ILearningMachine
# Version 1.3 — 2026-05-29
# On the basis of: «Рабочая сессия нового домейна.txt» ("Working session of a new domain") + TranslationDomain + documentation learning + local wiki learning
# 22 passes of improvement: CODE-DOC-ACTIVE-GOAL, CODE-DOC-LOCAL-GAP, EXECUTOR-PROMPT-CODE-DOC-SESSION,
#   CODE-DOC-50-PAIR-LEARNING, ORCHESTRATION-PROTOCOL-SESSION-1/2, PROTOCOL-ORCHESTRATION-EXTRACTION,
#   CODE-DOC-DPO-REJECTED-PROMPTS, CODE-DOC-STACK-VERSION-AND-CALL-TRANSIT-GATE,
#   LINGUISTIC-RULES-PROTOCOL-RU-EN (Pass 21), LANGUAGE-RULE-SOURCE-REGISTRY (Pass 22)

---

## Purpose of the document

This document describes the full process of creating a new trainable domain
in the architecture `ILearningMachine<TDomain>`. TranslationDomain (27.TranslationDomain)
was the first domain that went through this process completely. Here it is documented
as a repeatable template for every next domain.

---

## The principal scheme: what a domain is in this system

```
ILearningMachine<TDomain>          ← the upper level: Train/Evaluate/Export/Import
    ↓
ILogicalOrchestrator               ← coordinates the flows at inference
    ↓
ILogicalFlow<TInput>               ← the topology of the units for one scenario
    ↓
ILogicalUnit<TInput, TOutput>      ← the smallest trainable cell
```

Every domain is `ILearningMachine<TDomain>` with a set of domain-specific
`ILogicalUnit` implementations, DPO pairs and a training runner.

**Rule A-LM-02 (locked):** the `Train*` methods exist ONLY on `ILearningMachine`.
`ILogicalUnit` and `ILogicalFlow` are pure inference contracts. Never add
training methods to an executing interface.

**An important difference (Pass 14): Orchestration vs Inventory**

Orchestration says HOW the work moves: input → transformation → verification → persisted state.
Inventory says WHAT exists: units, stores, artifacts, numbers.

When describing a domain and when building training sets always start with the orchestration
(how a user request becomes a controlled path to the result)
and not with the inventory (which classes are in the code).

---

## Step 0: Preconditions

Before a new domain is created, three technical debts must be closed:

| Debt | What is required | Status |
|------|--------------|--------|
| TD3 | The `ILearningMachine<TDomain>` interface in `00.Core` | ✅ Closed 2026-05-28 |
| TD1 | Bootstrap ILogicalUnits as wrappers of the existing logic | ✅ Closed 2026-05-28 |
| TD2 | The connection to `ILogicalOrchestrator` through a registered flow | ✅ Closed 2026-05-28 |

If any of them is not closed, a new domain must not be created, because
it will not have the right training contract.

**Self-check before the start (Pass 3 self-check rule):**
- Does `<Domain>RoutingFlow : ILogicalFlow<TInput>` exist in `15.OrchestratorModel`?
- Can the runner read training pairs and held-out rows for this domain?
- Was a DPO training started with real metrics and not only with unit tests?
- Are CPU, RAM, timing recorded as real numbers and not as null/UNKNOWN?

If there is at least one "no", the domain is in the mode `PAIRSET_READY_TRAINING_RUNNER_MISSING`.
The work on building the pairs may be started, but a batch must not be accepted.

---

## Step 1: Designing the architecture of the domain

### 1A. Define the domain-specific ILogicalUnits

Every domain requires a set of units that break its task into
separately trainable steps.

**Example: TranslationDomain**

| Unit | What is trained | Key storage |
|------|--------------|-------------------|
| `SemanticTokenizerUnit` | The right structural signature (POS-bigram pattern) for the input | `_signatureCorrections`, `_patternCorrections` |
| `ExecutorUnit` | The choice of words in the context of the structure: KNN retrieval | `TranslationKnnStore` (common with the inference) |
| `QualityVerifierUnit` | Which terms are mandatory for the given structural pattern | `_requiredTermsBySignature`, `_conceptRules` |

**The rule of designing units:**
- Every unit learns one decision and not everything at once.
- The units must be trainable independently.
- Training all units together is not the same as training each one separately.
  If only one unit is trained, this is an incomplete gate.

**Pass 13 — Array unit rule (from ORCHESTRATION-PROTOCOL-SESSION-2):**
Some units are **array units**: they are executed once per element
and not once per the whole pipeline run. Examples: domain translator, domain processor,
applier, result translator.

For array units the rule of building pairs:
- `A` = one element (one area, one sub-request, one fragment of the result), NOT the full list
- `B` = one output for this element, NOT all outputs joined

Pairs where `A` = the full list, `B` = all outputs joined are invalid, rewrite them.

### 1B. Define the Bootstrap implementation

Before the training starts every unit must have a deterministic Bootstrap implementation
that does the same as the current logic.

Bootstrap is a **starting point**, not the final code. Example:
- `BootstrapSemanticTokenizerUnit`: returns a signature on the basis of rules
- `BootstrapExecutorUnit`: returns `[DIRECTION:BOOTSTRAP]` when there is no KNN

Bootstrap is not broken. `[DIRECTION:BOOTSTRAP]` is an honest answer "there are no trained pairs
for this pattern". But it must not be shown to the user as if it were a translation.

### 1C. Define the routing flow

For the domain `ILogicalFlow<TInput>` is defined, which:
1. Chooses the direction (RU_EN / EN_RU / HE_EN / EN_HE for translation)
2. Chooses the topic / register / risk adapter
3. Starts the units in the right order

The flow is registered in `15.OrchestratorModel/Logical/LogicalOrchestratorAssistant.cs`.

**Pass 14: the routing flow must route, not compute the result:**
A routing flow is orchestration (how a request moves through the units)
and not inventory (a list of the units that exist). The concrete routing fields
must be explicit in `TInput`:
- AppSide (server/client/mixed)
- RuntimeFamily + TargetFramework
- DocumentationLevel or TranslationDirection
- ArtifactKind
- Version routing fields

### 1D. Anti-determinism: a hard rule

**Forbidden in the code of the domain:**
```csharp
// ❌ if (word == "run") return "запустить";
// ❌ dictionary["run"] = "запустить";
// ❌ regex pattern → hardcoded translation
```

The code computes only **structural addresses** (POS bigrams, signatures).
All concrete decisions come from what KNN has learned through DPO pairs.

If the code has an if/else or a dictionary that produces the domain output directly,
this is deterministic code. It must be removed and replaced by DPO pairs.

---

## Step 2: Planning the corpus and the data sources

### 2A. Define the required volume

The typical basic block for a language domain:

| Component | Volume |
|-----------|-------|
| Words per language | 3 000 |
| Sentences per word | 10 |
| Sentence pairs per direction | 30 000 |
| DPO examples (× 3 units) | 90 000 per direction |
| Held-out (20%) | 6 000 pairs |

For other domains the volume is different, but the principle is the same:
- a basic block (general patterns)
- pilot first (100 examples)
- scale only after passing the pilot gate

**Pass 8: Gap analysis before the start:**
Before the batches are built, draw up a coverage table for every source/subproject:

| Source/subproject | Examples | Structural edges | Current coverage | Gaps |
|---|---:|---:|---|---|
| (name) | N | M | Good/Weak | What exactly is missing |

If the coverage for any critical source is empty, add framework lifecycle support rows
(Pass 9) or an external source proof stream (Pass 10) for this source before the training starts.

### 2B. Define the legal whitelist of the sources

**Mandatory questions before using any source:**

1. Is commercial use permitted?
2. Is attribution required? Where will it be kept?
3. Is there an NC (Non-Commercial) restriction? → Exclude.
4. Is the source a translation made after 1928? → Check the copyright.

**Examples for TranslationDomain (EN↔RU):**

| Source | License | Use |
|----------|----------|--------------|
| Tatoeba | CC BY 2.0 FR | ✅ with attribution |
| UN Parallel Corpus | Free | ✅ an official language |
| Project Gutenberg | Public domain (US) | ✅ originals before 1928 |
| Standard Ebooks | CC0 | ✅ without restrictions |
| Wikisource / «Викитека» (the Russian Wikisource) | PD only | ✅ check the translator |
| PMC Open Access | CC0 / CC BY | ✅ only these licenses |
| OpenSubtitles | Mixed | ❌ excluded |
| ParaCrawl / CCMatrix | Web-crawl | ❌ excluded |
| CC BY-NC everything | NC license | ❌ excluded |

**The full whitelist:** `docs/plans/TRANSLATION-CORPUS-SOURCING-PLAN-v1.md §4`

**Source registry: mandatory fields for every source row (from CODE-DOC-SOURCE-REGISTRY-v1.md):**

```json
{
  "source_id": "<traceable — not invented>",
  "repository_url": "https://...",
  "commit_sha": "<exact sha or immutable tag — NOT a branch name>",
  "file_path": "src/...",
  "symbol_id": "Namespace.Type.Method(...)",
  "line_span": "L10-L42",
  "license_spdx": "<exact SPDX license>",
  "license_file_path": "LICENSE",
  "license_proof_excerpt": "<the first lines of the LICENSE file>",
  "extracted_at": "2026-05-29T...",
  "source_role": "chosen_authority | support_only | held_out_only | review_required | blocked",
  "allowed_training_use": true
}
```

**Critically important:** do not trust the name of the repository, a record in memory or a blog post about the license.
Capture `license_proof_excerpt` from the real license file at the concrete commit/tag.
Synthetic source_ids (for example, `tatoeba-style-example-001` without a real sentence ID) are forbidden as a chosen authority.

### 2C. Pilot-first: 100 before 3000

**Mandatory order:**

```
P0: Pilot — 100 words × 10 sentences
    Gate: unseen batch shows zero contamination
          runtimeProductAccuracy is recorded (even 0.00 = an honest baseline)
    ↓ only after the P0 gate
P1: Scale — 3000 words × 10 sentences
```

Why the pilot is mandatory:
- It proves that the contamination guard works in practice and not only in the documentation.
- If contamination is not checked on 100 words, declaring 85% on 3000 is senseless.
- The pattern TR-HO-17..32: without a pilot they went straight to 3000 → accuracy = 1.000 = memorisation.

### 2D. What is kept in git and what is not

| Artifact | Git | Private |
|----------|-----|---------|
| `word-list-*.jsonl` (only words, licenses, rank) | ✅ | |
| `sentence-index-*.jsonl` (only IDs, licenses) | ✅ | |
| `source-ledger.jsonl` (attribution manifest) | ✅ | |
| Runner reports (numeric metrics) | ✅ | |
| Manifests + checkpoint references | ✅ | |
| Raw corpus dumps (Tatoeba, UN) | | ✅ locally |
| Raw sentence pairs (text) | | ✅ privately |
| DPO JSONL with chosen/rejected pairs | | ✅ privately |
| Held-out source IDs | ✅ | |
| Held-out expected_translation | | ✅ privately (mandatory!) |

**Important:** the held-out files in git must contain ONLY `input_text` / source IDs.
But the private eval file **MUST** have `expected_translation`, otherwise only
"not Bootstrap" is checked and not the quality of the translation.

### 2E. External source proof stream (Pass 10)

For domains where local sources give a weak coverage in some categories,
a parallel **external source proof stream** is created.

**Requirements for the external stream:**
1. Every source has an exact commit SHA and a license file captured as a proof
2. Every batch: 50 training pairs + 50 held-out rows
3. Every source row has a `EXTERNAL-SOURCE-PROOF.jsonl` record
4. Framework lifecycle docs do not invent a business-domain behavior that is not in the source

**Examples from the documentation domain (an analogue for other domains):**

| Repository | Commit SHA | License | Role |
|---|---|---|---|
| `dotnet/AspNetCore.Docs` | `acba8a58d2c...` | MIT code samples | framework lifecycle support |
| `dotnet-architecture/eShopModernizing` | `63bc9ec4414d...` | MIT | clean code authority |
| `aspnet/AspNetWebStack` | `af67fe18a182...` | Apache-2.0 | clean code authority |

**Gate for an external source batch:**
- 50 train + 50 held-out rows are present
- the source/license proof is attached
- the generated output includes stack/version/direction facts from the source
- the source evidence is cited in the output
- the framework/domain lifecycle docs do not invent business domain behavior

---

## Step 3: Building the DPO pairs for every unit

### 3A. The structure of a DPO pair and the mandatory restrictions

Every pair contains:
- `a_side`: the input text (source)
- `b_side_chosen`: the right output of the unit
- `b_side_rejected`: a wrong output with the annotation `[WRONG: weakness - gap - consequence]`
- `unit`: the name of the unit (`semantic-tokenizer` / `executor-ru_en` / `quality-verifier`)
- `source_id`: the ID of the pair in the source (Tatoeba sentence ID etc.)
- `license`: the license of the source

**The mandatory extended format of a pair (from CODE-DOC-DPO-REGISTRY-GUIDE-v1.md):**

```
Pair[ID]
A:
  input: <the input text for the unit>
  context: <additional context: signatures, call edges, callee summaries>
  domain_routing: <direction / topic / register / stack, depends on the domain>
B:
  chosen: <the right output of the unit with full content, not a description>
  rejected: <a close but wrong output>
Reason:
  why_chosen_is_correct: <explanation>
  why_rejected_is_wrong: <explanation>
Phrasing-B:
  alternate_phrasing: <another wording of the right output>
Coverage:
  source_id: <traceable ID, including the commit SHA or an immutable tag>
  license_state: <exact SPDX license>
  rejected_type: <the type of the error in rejected>
  overlap_ratio: <0.25–0.55>
```

**The format of the `[WRONG:]` annotation:**
```
[WRONG: weakness (what exactly is weak) - gap (what is missing) - consequence (what goes wrong)]
```

An example for ExecutorUnit:
```
[WRONG: word map empty - executor never received context words - translation falls back to Bootstrap]
```

**The overlap ratio rule (from CODE-DOC-DPO-PAIR-AUTHORING-GUIDANCE-v1.md):**
- Target: 0.25–0.55 for normal pairs
- Hard limit: always < 0.60
- Forbidden: rejected = chosen with an inserted «не»/"not": this is zero training

**The A-side evidence rule:**
Every A-side must contain enough context for the chosen output.
If the context is not present, the pair cannot teach this output.
Synthetic source IDs (invented without a traceable repo + commit) are forbidden as a chosen authority.

**The runtime pair format rule (from local wiki learning):**
The pairs must look like what the unit gets at runtime and not like ledger records.
A ledger (an inventory "which row of the document corresponds to which node") is an audit trail and not training data.
A model trained on ledger rows learns to process a ledger and not real requests.

**Pass 12 — INLINE CONSTRAINTS for the training pairs (from ORCHESTRATION-PROTOCOL-SESSION-2):**

The following constraints are active for all pairs in all batches:

```
1. One source — no content from other documents/sources in one batch
2. Do not shorten the text — the source text is not cut
3. f(x) = rephrase(x) — every concept appears in a reworded form in at least one pair
4. One document, self-check — validate before marking as complete
5. Forbidden phrases in B (chosen side): "a clear work statement", "produce a result that preserves",
   "translate it", "plan it", "a translated version", "a processed requirement"
   If any of these phrases is found, the pair is not a training pair, rewrite it with a real output
```

### 3B. Building the pairs by units and the typology of pairs

**Universal pair types (Pass 1 — CD-A through CD-F from CODE-DOC-DPO-SESSION-v1.md):**

Every pair is assigned a type applicable to any domain:

| Type | What it trains |
|-----|------------|
| CD-A | The local behavior of the unit from the data of only this context |
| CD-B | Inputs, outputs, error paths, null handling |
| CD-C | Side effects and data access (records, DB calls, events, cache) |
| CD-D | Domain lifecycle routing (framework, direction, register: must be exact) |
| CD-E | Callee/upstream propagation (local vs delegated behavior) |
| CD-F | A component or workflow summary from the accumulated facts from the bottom up |

**A typical mix for a 50-pair batch at level L1 (atomic facts):**
```
20 × CD-A (local purpose)
10 × CD-B (inputs/outputs/errors)
8 × CD-C (side effects/data access)
6 × CD-D (domain lifecycle routing)
6 × CD-F (rejection pairs for invented behavior)
```

---

**SemanticTokenizerUnit:**
- `a_side`: the input sentence
- `b_side_chosen`: the right POS-bigram signature (VERB_NOUN, ADJ_NOUN, ...)
- `b_side_rejected`: a wrong signature + `[WRONG:]`
- The goal: teaches the model to determine the structural pattern of the input correctly

**ExecutorUnit:**
- `a_side`: the input sentence + the structural signature
- `b_side_chosen`: the right translation with `WordMappings` (non-empty)
- `b_side_rejected`: a Bootstrap fallback or a wrong translation + `[WRONG:]`
- The goal: teaches KNN to choose the right words in the context of the structure
- **Critically important:** `WordMappings` must not be `null`. This is the main reason of the failure

**QualityVerifierUnit:**
- `a_side`: the input sentence + the expected keywords
- `b_side_chosen`: the verifier accepted (all mandatory terms are present)
- `b_side_rejected`: the verifier rejected + `[WRONG:]` why exactly
- The goal: teaches to determine the minimum set of terms for the given pattern

**Pass 9 — Domain lifecycle support rows:**
Some sources give "thin" examples without a rich internal call graph
(for example, minimal template projects, simple utility methods, template endpoints).

For such sources **domain lifecycle support rows** are required: a separate class of pairs:
- They are marked: `source_role: "framework_lifecycle_support"` or `"domain_lifecycle_support"`
- They teach the model to document a thin source correctly through lifecycle knowledge and not through an invented business domain behavior
- Lifecycle docs do NOT invent a business domain behavior that is not in the code/text of the source
- `documentation_level` for such rows: `D3_DOMAIN_ENTRYPOINT` or `D4_DOMAIN_PIPELINE`

### 3C. Three bugs that destroyed the first cycle of TranslationDomain

These bugs were in the code before the correction and led to `accuracy = 0.0` on unseen data.
They are documented here as a reminder: the right DPO pairs are useless without the right code.

| Bug | Problem | Correction |
|-----|---------|------------|
| `confidence > 0.5` instead of `>= 0.5` | The fallback path always failed | `>= 0.5` |
| `SourceWord` at training vs `Lemma` at inference | The word map never hit | Normalise the keys |
| `WordMappings = null` in the builder | The Executor never got the context of the words | Always fill `WordMappings` |

**Lesson:** before considering that the DPO pairs do not work, check the mechanism of the KNN cascade.
The exact places of breakage are found by reading the code line by line and not through tests.

### 3D. The shared bridge between training and inference

**Critically important:** the only bridge between `TrainBatchAsync` and `GetOrchestratorAsync`
is `TranslationKnnStore` (for TranslationDomain).

If training and inference do not use **one and the same instance** of this storage,
the training has no effect on the output. This is the first thing to check
at any `accuracy = 0.000` result.

### 3E. Hard gates of the pair quality and the patterns of rejected

A pair does NOT get into training if at least one of the conditions holds:

| Violation | Why |
|-----------|--------|
| `b_side_chosen == b_side_rejected` | There is no training signal |
| `b_side_rejected` does not contain `[WRONG: ...]` | There is no diagnostics of the error |
| `b_side_rejected` = `b_side_chosen` with an added «не»/"not" | Zero training |
| `b_side_chosen` describes a behavior not visible in the context | Invented behavior: the model learns to hallucinate |
| `source_id` is synthetic (without a traceable repo + commit) | There is no provenance: it cannot be reproduced |
| overlap_ratio ≥ 0.60 | The pairs are too similar: a weak DPO signal |
| `metric_mode` not `actual` when marking the batch as accepted | Projected metrics ≠ a real training result |
| Stack label / domain routing = `UNKNOWN_REVIEW_REQUIRED` | Must not be used in train-ready |
| Synthetic source locator without a traceable path | Only `support_only`, not a chosen authority |

**Pass 15: Patterns of weak rejected sides (A/B/C/D from CODE-DOC-DPO-REJECTED-PROMPTS-v1.md):**

A weak rejected is not simply "a wrong answer". The categories:

| Pattern | Description | Example of the problem |
|---------|----------|-----------------|
| A — Negation-only | Rejected = chosen with an added "not"/«не» or an inversion of one sentence | The model learns to avoid "not" instead of the right behavior |
| B — Generic placeholder | Rejected = a template bad answer without a link to the concrete context | There is no specific training signal |
| C — Too similar | overlap_ratio > 0.55 without a concrete structural error | The DPO margin will be close to zero |
| D — Wrong scope | Rejected describes the right answer for another context, not for this one | The model learns routing instead of the quality of the output |

**Requirements for the runner for checking the rejected quality:**
- `same_answer_prefix` check: rejected must not have the same prefix as chosen
- Mask prompt tokens in training: prompt tokens must not get a gradient
- Persist `dpo-pair-diagnostics.jsonl`: group by rejected_type
- Never publish when held-out DPO reward margin < 0.75 threshold
- If accuracy = 1.000 at the first correct run, check the contamination (again!)

**A historical example (CODE-DOC domain):**
Before the correction policy/reference: accuracy 1.0, margin near 0 → promoted NegativeDpoGenerator
After the correction: best corrected 0.58 accuracy, margin 0.003840186
After the full fix: accuracy 0.98, margin 0.003840186

The conclusion: accuracy 1.0 with margin ≈ 0 = either contamination or trivial rejected sides.

### 3F. Levels of training: the lower before the upper (bottom-up)

Domains with a complex hierarchy of knowledge are trained level by level, from the bottom up.
The upper level must not be taught while the lower one has no accepted batch.

**The principle (from CODE-DOC-FOUR-LEVEL-TRAINING-PLAN-v1.md):**

```
L1 (atomic facts — method, phrase, word)
    ↓ accepted batch → promotion gate
L2 (component context — class, paragraph, fragment)
    ↓ accepted batch → promotion gate
L3 (chain of calls / cause-and-effect link)
    ↓ accepted batch → promotion gate
L4 (workflow / module / document as a whole)
```

**For TranslationDomain this is:**
- L1 = SemanticTokenizerUnit (the structural signature of a word/phrase)
- L2 = ExecutorUnit (a word in the context of the structure)
- L3 = QualityVerifierUnit (the correspondence of the minimum set of terms)
- L4 = the full pipeline inference through the orchestrator

**Pass 2: Concrete gate thresholds by levels (from EXECUTOR-PROMPT-CODE-DOC-SESSION-v1.md):**

| Level | Gate threshold | What is checked |
|---------|---------------|----------------|
| L1/D1 | factual_accuracy ≥ 0.80; invented_behavior_count ≤ 2 per 50 | Local behavior, parameters, return, side effects |
| L2/D2 | member_coverage ≥ 0.85; collaborator_precision ≥ 0.80 | Class responsibility from method summaries |
| L3/D3 | call_edge_preservation ≥ 0.85; failure_propagation_recall ≥ 0.75 | Caller with accepted callee summaries |
| L4/D4 | factual_accuracy ≥ 0.78; no high-severity invented subsystem | Full workflow from the accumulated facts |

**Pass 16: 6 conditions of the promotion gate:**

A promotion from level N to level N+1 requires all 6 conditions:
1. At least one accepted batch for level N by the given stream/stack label
2. Two stable mixed batches (positive + negative gate rows) in a row
3. `dpo-pair-diagnostics.jsonl` by the rejected types for level N
4. An explicit confirmation batch (a batch specially for checking the readiness for the promotion)
5. DPO reward margin > 0 on held-out inference
6. `metric_mode: "actual"` on all acceptance metrics (not "projected", not "not_run")

### 3G. The lifecycle of a batch: three states and mandatory artifacts

A batch is NOT an accepted batch until it has passed the whole lifecycle:

```
PAIRSET_READY_TRAINING_PENDING
    → the pairs are built, the static gates are passed
    → BUT the training is NOT started
    ↓
TRAINED_EVALUATION_PENDING
    → the DPO training is started
    → BUT the held-out inference is NOT completed
    ↓
ACCEPT_BATCH
    → the training is started
    → the held-out inference is started through the real routing flow
    → the metrics are recorded (metric_mode: "actual")
    → the stream state is updated
```

**What this means:**
- Prepared pairset → `prepared_batches` (not into `accepted_batches`)
- Only a really trained and evaluated batch → `accepted_batches`
- If the runtime flow does not exist yet → the status `PAIRSET_READY_TRAINING_PENDING`,
  record `metric_mode: "not_run"`, do not stop: go on building pairs

**Pass 4: RUNNER-CONTRACT.md when the runner is absent:**
When `PAIRSET_READY_TRAINING_RUNNER_MISSING`, do NOT stop and do NOT ask what to do.
Write `RUNNER-CONTRACT.md` with the exact runtime surfaces that the runner needs:
- Which flow interface must be used
- Which format of TRAIN-PAIRS.jsonl is expected
- Which format of HELDOUT-ROWS.jsonl is expected
- Which metrics must be recorded
- What is considered the acceptance threshold

**Mandatory files of every batch (from CODE-DOC-EXECUTOR-HARD-RESET-v1.md):**

```
<runs-dir>/YYYY-MM-DD/<stream-id>/batch-<NNN>/
  DOCUMENT-USE-LOG.md           — which documents were read and what was taken from each
  SOURCE-LEDGER.jsonl           — attribution manifest with the commit SHA
  TRAIN-PAIRS.jsonl             — 50 pairs in the training-ready format
  HELDOUT-ROWS.jsonl            — 50 disjoint held-out rows
  PAIR-VALIDATION-LEDGER.jsonl  — failed/repaired of the pair by the concrete gate
  TRAINING-METRICS.json         — training metrics (including gate_b_dotnet_test)
  HELDOUT-EVALUATION.json       — held-out inference metrics
  LOOK-LIKE-RUN-REPORT.md       — human-readable report (5 sample outputs)
  STREAM-STATE.json             — the current status of the stream
  NEXT-BATCH-DECISION.md        — one decision: continue/promote/repair/stop
```

If the training was not started, also:
```
  RUNNER-CONTRACT.md            — the exact contract for the runner
```

If the license proof is absent, also:
```
  SOURCE-REGISTRATION-REQUIRED.md  — which fields are absent
```

**Pass 3: Self-check before every accepted batch:**
```
☐ Does the real routing flow exist and was it used for the held-out inference?
☐ Was the DPO training started (not only a check of the files)?
☐ Was the held-out inference started (not only static validation)?
☐ CPU, RAM, elapsed time — real numbers, not null/UNKNOWN?
☐ Is gate_b_dotnet_test fulfilled and pass count ≥ session floor?
☐ All metrics have metric_mode: "actual"?
```

**Metrics that MUST be recorded for every accepted batch:**

```json
{
  "rows_trained": ...,
  "rows_held_out": ...,
  "elapsed_ms": ...,
  "cpu_avg_pct": ...,
  "cpu_peak_pct": ...,
  "ram_avg_mb": ...,
  "ram_peak_mb": ...,
  "training_loss": ...,
  "dpo_reward_margin": ...,
  "dpo_accuracy": ...,
  "runtime_product_accuracy": ...,
  "factual_accuracy": ...,
  "member_api_coverage": ...,
  "side_effect_recall": ...,
  "error_path_recall": ...,
  "call_edge_preservation": ...,
  "invented_behavior_count": ...,
  "missing_side_effect_count": ...,
  "missing_error_path_count": ...,
  "wrong_domain_routing_count": ...,
  "metric_mode": "actual",
  "next_batch_decision": "continue_same_level | promote_to_next_level | repair_same_batch | switch_stream | stop_stream",
  "gate_b_dotnet_test": {
    "floor_before": ...,
    "floor_after": ...,
    "verdict": "PASS | FAIL"
  }
}
```

**Pass 19: Normalized cost metrics (from CODE-DOC-ACTIVE-GOAL-2026-05-13.md):**

For every accepted batch additionally record:
```json
{
  "cost_metrics": {
    "cpu_ms_per_row": ...,
    "elapsed_ms_per_row": ...,
    "avg_peak_ram_mb_per_batch": ...,
    "normalized_peak_ram_mb_per_row": ...
  }
}
```

A remark: peak RAM is not cumulative (unlike CPU/elapsed). Use
avg_peak_ram_mb_per_batch as the normalized pressure metric.

If `metric_mode` ≠ `"actual"`, the batch must not be accepted and must not be promoted.

### 3H. Two-stream design (Pass 5)

For domains with a sufficient volume a parallel two-stream strategy is used:

**Stream 1: Hand-authored pairs**
- The pairs are written by hand for concrete edge case / antipattern coverage
- A controlled and accurate source
- Slower to produce, higher quality per pair
- Used for the initial training and the coverage of corner cases

**Stream 2: Actual-extracted pairs**
- The pairs are generated from really extracted structures (call graph edges, actual sentence pairs from corpora)
- For code documentation: 284 methods, 277 actual call edges from real projects
- For translation: actual sentence pairs from the Tatoeba dump with verified sentence IDs
- Scales much faster; tests generalization on actually occurring patterns

**The rule:** a batch from the extracted stream is mandatory for the final gate.
Hand-authored pairs may be used for the training, but the held-out evaluation
must include actual-extracted examples for proving the generalisation.

**Transit stages for the code documentation stream (from CODE-DOC-STACK-VERSION-AND-CALL-TRANSIT-GATE):**
```
T1 — leaf method (no callees, local behavior only)
T2 — helper with one accepted callee summary
T3 — caller/entry-point with accepted callee chain
T4 — workflow/module with accumulated callee summaries
T-F — framework lifecycle surface (Program.Main, Startup.Configure, etc.)
```

Every type requires different pairs. Mixing without an explicit tagging = a noisy batch.

### 3I. Two-session protocol for building the training sets (Pass 11)

When a training set is built from existing documents (not from a corpus dump):

**Session 1 — Evidence inventory:**
1. Read the full prompt/task before any action
2. Extract all nodes and edges from the target UML/flow diagram
3. Choose ONE source document (not a derivative, not a reference plan)
4. Evidence inventory: path, size, line count; a search for version copies; creation session
5. Record: Gate 1A (prompt read) → Gate 1B (UML extracted) → Gate 1C (one doc selected) → Gate 1D (inventory) → Gate 1E (UML frame file)

**Session 2 — Per-node training sets:**
1. For every node from the UML frame: what the node gets as runtime input, what the production is as output
2. ≥ 8 runtime A→B pairs per node
3. Check the banned phrases in the B column
4. Array node check (for array nodes: one record in A, one output in B)
5. Derived example marking: `[DERIVED from: section name]`
6. Gate 2F — one-document boundary: no content from other documents

**9 nodes in the orchestration flow (the typical structure):**
1. Domain Splitter (not array: breaks the request into parts)
2. Domain Translator (array: translates every part)
3. Scheme Planner (not array: plans the approach)
4. Domain Processor (array: processes every part)
5. Applier (array: applies the result of the processing)
6. Result Translator (array: translates the result for the output)
7. Arbiter Selector (not array: chooses the arbiter — a SEPARATE NODE from Result Translator)
8. Arbiter Units (array: every arbiter checks the result)
9. Formatter (not array: formats the final output)

---

### 3J. The protocol of linguistic rules: mandatory DPO signals (RU/EN)

Linguistic rules are a **training signal, not code**.
Every rule must appear in the training pairs (chosen + rejected) and in the held-out tests.
The rules must not be written into production code as `if/else` or a dictionary.

Detailed examples of DPO pairs by rules: `docs/plans/TRANSLATION-UNIT-DPO-PAIR-AUTHORING-GUIDE-v1.md §3B`.
The registry of rejected pairs by rules: `docs/plans/GRAMMAR-RULE-DPO-REGISTRY-GUIDE-v1.md`.
The registry of the sources of the rules: `docs/plans/LANGUAGE-RULE-SOURCE-REGISTRY-v1.md`.

---

#### Universal categories of features for the KNN matrix

| Group of features | What to store |
|---|---|
| Part of speech (POS) | noun, verb, adjective, adverb, pronoun, preposition, conjunction |
| Lemma | the base form of the word |
| Word form | the concrete form in the text |
| Morphological features | number, gender, case, person, tense, aspect, mood |
| Syntactic role | subject, object, modifier, predicate |
| Government | which case/preposition the word requires |
| Agreement | noun-adjective, subject-verb, pronoun-antecedent |
| Word order | normal / inversion / question |
| Exceptions | irregular forms, suppletive forms, spelling exceptions |
| Negation | not/no/never; «не»/«ни» (the Russian "not"/"nor") |
| Question | auxiliary verb, word order, interrogative particle |
| Modality | can, must, should; «можно», «должен», «следует» ("may", "must", "should") |
| Degrees of comparison | good→better→best; «хороший→лучше→лучший» (the same in Russian) |
| Collocations | make a decision; «принять решение» (the same in Russian) |
| Phrasal/set expressions | look up, give in; «иметь в виду» ("to bear in mind") |
| Punctuation | commas, direct speech, clauses |
| Semantic class | animate/inanimate, human, abstract, countable |
| Register | formal, informal, technical, legal, literary |

The canonical schema of features is from Universal Dependencies (UD Features).
All sources are mapped into UD-compatible names of features.

---

#### Russian rules: the mandatory list

**2.1 Cases**

| Case | Question | Example | What to check |
|---|---|---|---|
| Nominative | «кто? что?» ("who? what?") | «дом стоит» ("the house stands") | the subject |
| Genitive | «нет кого/чего?» ("there is no whom/what?") | «нет дома» ("there is no house") | negation, quantity, possession |
| Dative | «кому/чему?» ("to whom/to what?") | «дать брату, к морю» ("to give to the brother, to the sea") | the addressee, the direction |
| Accusative | «вижу кого/что?» ("I see whom/what?") | «вижу брата, вижу дом» ("I see the brother, I see the house") | the object; animacy changes the form |
| Instrumental | «кем/чем?» ("by whom/with what?") | «горжусь сыном» ("I am proud of my son") | the instrument, the predicative, the agreed predicate |
| Prepositional | «о ком/о чём?» ("about whom/about what?") | «говорить о доме» ("to talk about the house") | the prepositions «о»/«в»/«на» ("about"/"in"/"on") |

DPO signal: `[RULE: case=dative]` + `[PHRASE: declined_form => english_with_preposition]`
Rejected type: `wrong_case`

**2.2 Gender**

| Gender | Example | Typical error |
|---|---|---|
| Masculine | «большой дом» ("a big house") | «большая дом» |
| Feminine | «большая книга» ("a big book") | «большой книга» |
| Neuter | «большое окно» ("a big window") | «большая окно» |
| Common (depends on the context) | «умница, сирота» ("clever person, orphan") | — |

DPO signal: `[RULE: agreement=gender_fem]`
Rejected type: `gender_agreement_error`

**2.3 Agreement**

Mandatory agreement pairs:
- adjective + noun (gender, number, case)
- numeral + noun
- pronoun + noun («кот → он», «кошка → она»: "tomcat → he", "cat → she")
- subject + predicate
- participle + noun

DPO signal: `[AGREEMENT: subject => pronoun]`; `[AGREEMENT: verb_m => verb_en]`
Rejected type: `agreement_error`

**2.4 Aspect of the verb**

| Aspect | Example | Meaning | Translation |
|---|---|---|---|
| Imperfective | «читал / делал» | process, repetition | was reading / was doing |
| Perfective | «прочитал / сделал» | result, completeness | read (completed) / did |

DPO signal: `[RULE: aspect=perfective]` / `[RULE: aspect=imperfective]`
Rejected type: `wrong_aspect`
Note: rejected here is not a grammatical error but an unsuitable meaning.

**2.5 Tense**

| Tense | Example |
|---|---|
| Past | «я писал / написал» ("I was writing / wrote") |
| Present | «я пишу» ("I write") |
| Simple future | «я напишу» ("I will write") |
| Compound future | «я буду писать» ("I will be writing") |

DPO signal: `[RULE: tense=past]` / `[RULE: tense=future_compound]`

**2.6 Gender agreement in the past tense**

| Form | Ending | Example |
|---|---|---|
| Masculine | «-л» | «забыл, ответил, пошёл» ("forgot, answered, went") |
| Feminine | «-ла» | «забыла, ответила, пошла» ("forgot, answered, went") |
| Neuter | «-ло» | «случилось, прошло» ("happened, passed") |
| Plural | «-ли» | «ушли, пошли» ("left, went") |

Machine stores both forms («-л» and «-ла») for the same English target.
DPO: `[AGREEMENT: забыл => forgot]` + `[AGREEMENT: забыла => forgot]`
Alternate form derivation: «-ла → -л» (fem to masc); «-л → -ла» (masc to fem).

**2.7 Person / Conjugation**

| Person | Example |
|---|---|
| 1st person sing. | «я пишу» ("I write") |
| 2nd person sing. | «ты пишешь» ("you write") |
| 3rd person sing. | «он пишет» ("he writes") |
| 1st person pl. | «мы пишем» ("we write") |
| 2nd person pl. | «вы пишете» ("you write") |
| 3rd person pl. | «они пишут» ("they write") |

Exceptions (irregular): «хотеть → хочу/хочешь» ("to want"); «бежать → бегу/бежишь» ("to run");
«есть» (to eat) → «ем/ешь»; «дать → дам/дашь» ("to give").

**2.8 Animacy**

| Type | Example |
|---|---|
| Inanimate | «вижу стол» ("I see a table") (Acc = Nom) |
| Animate | «вижу брата» ("I see the brother") (Acc = Gen) |
| Plural animate | «вижу студентов» ("I see students") |
| Plural inanimate | «вижу столы» ("I see tables") |

DPO signal: `[RULE: case=accusative_animate]`
Rejected type: `wrong_case` (the nominative form is used instead of the genitive one with an animate noun)

**2.9 Government**

| Word | Required case | Example |
|---|---|---|
| «ждать» ("to wait") | genitive / accusative | «ждать поезда / ждать поезд» ("to wait for a train") |
| «помогать» ("to help") | dative | «помогать брату» ("to help the brother") |
| «гордиться» ("to be proud") | instrumental | «гордиться сыном» ("to be proud of the son") |
| «нуждаться» ("to need") | «в» + prepositional | «нуждаться в помощи» ("to need help") |
| «благодаря» ("thanks to") | dative | «благодаря другу» ("thanks to a friend") |
| «согласно» ("according to") | dative | «согласно договору» ("according to the contract") |

DPO signal: `[RULE: government=dative_object]`
Rejected type: `wrong_case`

**2.10 Irregular / Exception Words**

| Type | Examples |
|---|---|
| Irregular plural | «человек → люди, ребёнок → дети» ("person → people, child → children") |
| Fleeting vowels | «сон → сна, день → дня» ("sleep", "day") |
| Alternations | «рука → ручной, друг → друзья» ("hand → manual, friend → friends") |
| Indeclinable nouns | «кофе, метро, пальто, такси» ("coffee, metro, coat, taxi") |
| Plural only | «ножницы, сутки, брюки» ("scissors, day and night, trousers") |
| Singular only | «молоко, золото, молодёжь» ("milk, gold, youth") |
| Compound numerals | «21 дом, 22 дома, 25 домов» ("houses" in three forms) |
| Words of common gender | «умница, плакса, сирота» ("clever person, crybaby, orphan") |

Keep as a separate dictionary of exceptions; do not sew into the conditions of the code.
DPO signal: `[RULE: exception=irregular_plural]`
Rejected type: `irregular_form_error`

---

#### English rules: the mandatory list

**3.1 Tenses**

| Group | Example | Russian equivalent |
|---|---|---|
| Present Simple | I work | «я работаю» (usually) |
| Present Continuous | I am working | «я работаю» (now) |
| Present Perfect | I have worked | «я поработал» (the result is important) |
| Present Perfect Continuous | I have been working | «я работаю уже» (process + result) |
| Past Simple | I worked | «я работал / поработал» |
| Past Continuous | I was working | «я работал» (at the moment of the event) |
| Past Perfect | I had worked | «я уже поработал» (before another past) |
| Future Simple | I will work | «я буду работать / поработаю» |
| Going to future | I am going to work | «я собираюсь работать» |

DPO signal: `[RULE: tense=present_perfect]`
Rejected type: `wrong_tense_aspect`

**3.2 Irregular Verbs**

| Base | Past | Participle |
|---|---|---|
| go | went | gone |
| be | was/were | been |
| have | had | had |
| do | did | done |
| see | saw | seen |
| write | wrote | written |
| bring | brought | brought |
| think | thought | thought |
| take | took | taken |
| give | gave | given |

DPO signal: `[RULE: exception=irregular_verb_go]`
Rejected type: `irregular_form_error` (rejected: goed, writed, bringed)

**3.3 Articles**

| Article | Example | Meaning |
|---|---|---|
| a / an | a book, an apple, an hour | one of many; an — before a vowel sound |
| the | the book | known / concrete |
| zero article | water, love, go to school | abstract / uncountable / institutional |

Russian has no articles: the model learns them from the context.
DPO signal: `[RULE: article=definite]` / `[RULE: article=indefinite]`
Rejected type: `wrong_article`

**3.4 Countable / Uncountable**

| Countable | Uncountable |
|---|---|
| a book / books | water |
| an idea / ideas | information |
| a problem / problems | advice |
| a dollar / dollars | money |

DPO: `[RULE: countability=uncountable]`
Rejected: `an advice`, `an information`
Rejected type: `wrong_article`

**3.5 Subject-verb agreement**

| Rule | Example |
|---|---|
| 3rd person singular | She works |
| plural subject | They work |
| existential there | There is a problem / There are problems |

DPO signal: `[RULE: agreement=3sg_verb]`
Rejected: `He work every day.`
Rejected type: `agreement_error`

**3.6 Word Order**

| Type | Example |
|---|---|
| Statement | She likes coffee |
| Direct question | Does she like coffee? |
| Negative | She does not like coffee |
| Embedded question | I know where she lives (NOT: where does she live) |

DPO signal: `[RULE: syntax=embedded_question]`
Rejected: `I know where does she live.`
Rejected type: `wrong_word_order`

**3.7 Prepositions**

| English | A typical trap for Russians |
|---|---|
| interested in | interested about |
| depend on | depend from |
| listen to | listen music |
| wait for | wait somebody |
| responsible for | responsible of |
| good at | good in |

DPO signal: `[RULE: preposition=interested_in]`
Rejected type: `wrong_preposition`

**3.8 Modal Verbs**

| Rule | Example |
|---|---|
| modal + base verb (no -s) | She can swim |
| no to after modal | must go, NOT must to go |

DPO: `[RULE: modal=no_third_person_s]`
Rejected: `He can speaks English.`
Rejected type: `agreement_error`

**3.9 False Friends RU↔EN**

| Russian word | Wrong translation | Right translation |
|---|---|---|
| «магазин» | magazine | store / shop |
| «аккуратный» | accurate | neat / tidy |
| «симпатичный» | sympathetic | nice-looking / cute |
| «записка» | note (right sometimes) | not notebook, not memo always |

DPO signal: `[RULE: exception=false_friend]`
Rejected type: `false_cognate`

---

#### Mandatory DPO annotations for the linguistic rules

```text
[RULE: case=accusative_animate]       — the case rule with animacy
[RULE: aspect=perfective]             — the aspect of the verb
[RULE: tense=past]                    — the tense
[RULE: agreement=subject_fem_past]    — the agreement of the subject with the past tense
[RULE: exception=irregular_plural]    — an irregular form
[RULE: exception=motion_verb_go]      — an irregular verb of motion
[RULE: article=indefinite]            — the indefinite article
[RULE: syntax=embedded_question]      — the word order in an embedded question
[AGREEMENT: «кот» => he]              — the pronoun-noun link ("tomcat")
[AGREEMENT: «забыл» => forgot]        — a masculine verb → the English verb
[AGREEMENT: «забыла» => forgot]       — a feminine verb → the same English verb
[PHRASE: declined_form => en_phrase]  — the case form of a noun → EN
[WRONG: error_type - weakness - gap - consequence]  — the mandatory annotation of rejected
```

Every pair that touches a linguistic rule must carry at least one `[RULE:]` tag in rejected.
Semantic-tokenizer: the signature must include `RU:CASE:DATIVE`, `RU:ASPECT:PERFECTIVE` etc.

---

#### The mandatory composition of a training batch when there are linguistic rules

```text
Minimum for 100 training rows:
  20 rows — tense/aspect (the aspect and tense of the verb)
  20 rows — agreement/coreference (agreement, pronoun-antecedent)
  20 rows — case/preposition (case and government)
  15 rows — exception-word (exceptions: irregular verbs, plural)
  10 rows — article/countability (articles, countability)
  10 rows — word-order
   5 rows — false-friend / idiom
```

Before the start remove the candidates with overlap ≥ 70% to the training history.

---

### 3K. The sources of linguistic rules: how to find them for any language

The full whitelist and the search algorithm: `docs/plans/LANGUAGE-RULE-SOURCE-REGISTRY-v1.md`.

A short priority list:

| Tier | Source | What for |
|---|---|---|
| 1 | Universal Dependencies (UD) | canonical grammar features + syntax, CoNLL-U format |
| 1 | UniMorph | morphology paradigms, irregular forms, lemma→form→features |
| 1 | Unicode CLDR | plural rules, numbers, date/locale behavior |
| 2 | LanguageTool (grammar.xml) | real error rules → negative DPO examples |
| 2 | OpenCorpora (for Russian) | Russian morphology, declensions, paradigms |
| 2 | Wiktionary + Wiktextract | exceptions, inflections, translations, usage |
| 3 | Apertium | MT transfer rules, bilingual grammar rules |
| 3 | GF Resource Grammar Library | formal morphology/syntax generation |
| 4 | blogs/tutorials | only a manual reference, not a training source |

**The search algorithm for any language `<LANG>`:**
1. Universal Dependencies `<LANG>` treebank → `github.com/UniversalDependencies`
2. UniMorph `<LANG>` → `unimorph.github.io`
3. CLDR plural rules `<LANG>` → `unicode-org/cldr`
4. Wiktionary `<LANG>` inflection tables → Wiktextract
5. LanguageTool `<LANG>` grammar.xml → `github.com/languagetool-org`
6. Apertium `<LANG>` → `github.com/apertium`
7. GF RGL `<LANG>` → Grammatical Framework

For every source the following fields are mandatory: `source_id`, `language`, `license`, `feature_types`, `commercial_allowed`, `attribution_required`, `share_alike`, `allowed_for_training`, `allowed_for_distribution`.

---

## Step 4: The 100+100 training cycle

### 4A. The scheme of the cycle

```
Batch N (100 pairs) → conversion into DPO pairs → TRAINING of all 3 units
        ↓
Batch N+1 (100 pairs that have NEVER seen the training) → TEST
        ├─ runtimeProductAccuracy ≥ 0.95 → READY → we go to the domain fine-tune
        └─ runtimeProductAccuracy < 0.95 → N+1 → into training, N+2 → test
                                           REPEAT without a stop
```

**Pass 18 — Status report format during cycle (from EXECUTOR-PROMPT-CODE-DOC-SESSION):**

During the cycle every status report must be in the format:
```
Cycle: <stream-id>/batch-<NNN>
Stage: source | build_pairs | validate | train | evaluate | gate_b | report
Pairs: <built>/50 train, <heldout>/50 held-out
Repair-required: <n>
Elapsed: hh:mm:ss
CPU: <avg%> / peak <peak%>
RAM: <peak MB>
Current metric: <name=value>
Current verdict: pending | accept | repair | reject | pairset_ready
```

**Pass 6 — 500-row checkpoint rule (from CODE-DOC-ACTIVE-GOAL-2026-05-13.md):**

Every 500 new training rows a quality checkpoint is mandatory:
- Start a quality check on all validation sources/projects
- Record CPU, RAM, routing/domain accuracy, documentation/translation quality
- The checkpoint must include representative held-out examples from ALL sources/subprojects

### 4B. Invariants of the cycle

**Invariant 1:** the test batch is always the NEXT 100 sentences that the model has never seen.
This checks generalisation and not memorisation.

**Invariant 2:** the corpus source is the user's choice and not an optimisation of the executor.
Finding "similar old data" is NOT a replacement of the required source.
A recorded violation: 2026-05-29, branch `codex/chat-gpt-5.5`.
The full analysis: `docs/skills/translation-domain-reality-check-SKILL.md §FAQ-12`

**Invariant 3:** a mandatory contamination check before every result.
Open the training file and the held-out file. Compare `input_text` vs `a_side` line by line.
If any `input_text` == any `a_side`, this is memorisation and not generalisation.
The report: `CONTAMINATION_DETECTED`. The gate is not counted.

**Invariant 4:** `runtimeProductAccuracy = 1.000` is always suspicious.
KNN memorises exact signatures. 1.000 on unseen is impossible without contamination.

### 4C. Gate B: what "passed" means

A sentence is counted as having passed the gate if:
1. The model returned a translation (NOT Bootstrap)
2. Confidence ≥ 0.5
3. When there is a reference: BLEU-1 ≥ 0.60

`runtimeProductAccuracy ≥ 0.95` = at least 95% of the sentences from the test batch passed all three conditions.

### 4D. Diagnostics if the gate is not passed by iteration 50

If by iteration 50 (5 000 training sentences) `accuracy < 0.95`,
the problem is NOT a lack of data.

The problem is the absence of a structural KNN cascade. It is necessary to implement:
```
Full signature match → Prefix signature match → Structure signature match
→ Component overlap match → BootstrapFallback
```

Adding more data without correcting the cascade will not help.

### 4E. Ban on stopping before 95%

The 100+100 cycle is not a plan for several steps. It is a single continuous process.

**Forbidden:**
- To stop because the batch is committed
- To stop because the review findings are recorded in the documents
- To go over to the domain fine-tuning before passing the base 95% gate
- To use old batch files as a "replacement" for new unseen data

After any governance repair immediately return to the first open gate of the plan.

### 4F. 10-batch inventory and depth coverage check (Pass 7)

After every 10 accepted batches additionally start:

**Inventory coverage:**
- Methods/pairs/records covered at least once
- Edges covered at least once

**Depth coverage: what is absent:**
- Missing positive-ready examples (examples with complete context)
- Missing negative-gate examples (examples that deliberately violate the gate)
- Missing D4/workflow/full-pipeline examples
- Missing positive-ready edges/transitions
- Missing partial-coverage negative examples

**Comparison with the previous 10-batch checkpoint:**
If coverage_improved = false AND depth_improved = false:
- Start the gap analysis script
- Name the concrete absent resource/change before generating the next batches
- Do NOT generate more batches by the same patterns until the gap is named

---

## Step 5: Domain Fine-Tuning (only after Step 4)

### 5A. The architecture of copying

```
The base model (3000 words × the common language)
    ↓ gate: runtimeProductAccuracy ≥ 0.95
    ↓ COPY the weights (do not train from scratch!)
    ↓
Domain fine-tune (the same 100+100 cycle, domain corpus):
  Legal     → UN Parallel Corpus
  Literary  → Gutenberg + Wikisource PD
  Medical   → PMC OA CC0/CC BY
  Technical → GNOME/KDE/Ubuntu localization
```

**The key rule:** a new professional domain is **never** trained from scratch.
It starts from the weights of the base model and adds a domain-specific DPO shard.

### 5B. The gate after the domain fine-tuning

After the domain training it is mandatory to check:
- Domain gate: `runtimeProductAccuracy ≥ 0.95` on the domain corpus
- Regression check: the base accuracy has not fallen below **0.85**

If the base accuracy has fallen, the learning rate of the domain was too high. Decrease it and repeat.

---

## Step 6: Checking the successful training (real held-out prompts)

Tests do not prove that the training worked.
`dotnet test` is contract/static verification and not a proof of a real translation.

**The real examination: live user prompts**

For TranslationDomain, examples of successful held-out prompts:
1. "Переведи этот пост для сети: 'Сегодня я закрыл сделку на 150к$. Клиент в восторге!' → English, сохрани эмоциональный тон и эмодзи." ("Translate this post for the network: 'Today I closed a deal for 150k$. The client is delighted!' → English, keep the emotional tone and the emoji.")
2. "Сделай естественный перевод чата: 'Брат, как ты вообще это реализовал? Я уже третий день мучаюсь с этим роутером' → English, разговорный стиль." ("Make a natural translation of the chat: 'Bro, how did you even implement this? I have been struggling with this router for the third day' → English, colloquial style.")
3. "Переведи маркетинговый текст: 'Наша система помогает аффилиатам зарабатывать пассивно без холодных звонков' → Hebrew." ("Translate the marketing text: 'Our system helps affiliates earn passively without cold calls' → Hebrew.")

**Gate B for the held-out prompts:**
- The output does NOT begin with `[DIRECTION:BOOTSTRAP]`
- The tone, meaning, named entities, numbers are preserved
- Back-translation accuracy ≥ 0.85 (for translation)
- There is no wrong-direction output

---

## Antipatterns (recorded violations)

| Antipattern | Why it is forbidden | The right action |
|-------------|-----------------|-------------------|
| To show `[DIRECTION:BOOTSTRAP]` as a translation | The user cannot use it | Say honestly that there are no trained pairs |
| `accuracy = 1.000` without a contamination check | KNN cannot give 1.000 on unseen data | Check contamination first |
| To replace Tatoeba by "old batch files that are already there" | A test on familiar data = memorisation, not generalisation | Use exactly the given source |
| To report the gate as passed because the artifacts look right | Tests ≠ a working translation | Start a live output |
| To stop after a review/governance repair | Documentation about what to do ≠ doing it | Continue from the first open gate |
| To train only one unit of three | All three units must be trained | Train all three |
| To start the domain fine-tune before the base 95% gate | Domains inherit from the base: without a base there is nothing to inherit | Complete the base loop first |
| To mark a prepared pairset as an accepted batch | PAIRSET_READY ≠ ACCEPT_BATCH; there is no real training and inference | The status `PAIRSET_READY_TRAINING_PENDING`; train and evaluate |
| To accept `metric_mode: "projected"` in a report as a proof | Projected metrics are not a result of real training | Start the real runner; metric_mode must be "actual" |
| To use ledger rows as training data | The model learns to process a ledger and not runtime requests | The pairs must look like runtime input → runtime output |
| overlap_ratio > 0.60 between chosen and rejected | A weak DPO signal; the pairs are too similar | Rewrite rejected with a more concrete error |
| source_id without a traceable repo + commit SHA | The data cannot be reproduced and verified | Give the repo URL + exact commit SHA + file_path |
| To teach L3/L4 without an accepted batch for L1/L2 | The upper levels require accumulated facts from below | From the bottom up: L1 → gate → L2 → gate → L3 → gate → L4 |
| To mix several documents/stacks in one batch without tagging | Noisy batches are harder to diagnose | One stream = one combination (stack × level × context) |
| Rejected side — generic negation ("this is wrong") without [WRONG:] | There is no specific training signal | Concrete `[WRONG: weakness - gap - consequence]` |
| To describe orchestration as inventory | "Flow X adds 14 factories and 8 task types" explains nothing | "Flow X teaches the movement of the work from X to Y through Z guards" |
| To document an array unit as if it were non-array | Array nodes: one record → one output; mixed output = invalid pair | Explicit tagging; split into separate pairs |
| To build 10 batches without a coverage gap check | The patterns repeat, the coverage does not grow | After every 10 batches: inventory + depth check |
| To build pairs from the B-column with forbidden phrases | "translate it", "plan it", "a translated version" is not a real output | Rewrite B with the full actual output |
| Promotion without the 6-condition gate | One achieved accuracy ≠ readiness for the next level | All 6 conditions: stable batches × 2, diagnostics, confirmation batch, margin > 0, metric_mode actual |

---

## The order of loading the documents in a new domain session (Pass 17)

**11-step document use protocol (from EXECUTOR-PROMPT-CODE-DOC-50-PAIR-LEARNING-v1.md):**

Write `DOCUMENT-USE-LOG.md` in the run directory while reading. Do not skip documents.

| Order | Document | What for |
|-------|---------|---------|
| 1 | `<Domain>-MINDSET-FAQ-v1.md` or `TRANSLATION-MINDSET-FAQ-v1.md` | The behavioral anchor: read it first |
| 2 | `<Domain>-SOURCE-REGISTRY-v1.md` | Verify the license proof for every source row |
| 3 | `<Domain>-CALL-TREE-ORCHESTRATION-PLAN-v1.md` | Bottom-up propagation, runtime contract, the node applicable to the batch |
| 4 | `<Domain>-FOUR-LEVEL-TRAINING-PLAN-v1.md` | The current level, the pair mix for 50 pairs, the promotion gate |
| 5 | `<Domain>-50-PAIR-ABLATION-RUNBOOK-v1.md` | The operational order: build → hard gates → state update → next-batch decision |
| 6 | `<Domain>-DPO-REGISTRY-GUIDE-v1.md` | Assign a pair type (CD-A through CD-F) to every row |
| 7 | `<Domain>-DPO-PAIR-AUTHORING-GUIDANCE-v1.md` | Write the chosen and rejected sides correctly |
| 8 | `<Domain>-EXAMINATION-METHOD-v1.md` | Evaluate every held-out row and take a decision about the batch |
| 9 | `<Domain>-DPO-REJECTED-PROMPTS-v1.md` | Create or repair the rejected sides; do not use a generic "bad answer" |
| 10 | `<Domain>-LOOK-LIKE-RUN-REPORT-TEMPLATE-v1.md` | Write a human-readable report |
| 11 | `<Domain>-SMALL-MODEL-RATIONALE-v1.md` | Motivation and framing of the task: not an authority for the gates |

---

## Related documents

| Document | Content |
|----------|-----------|
| `docs/plans/TRANSLATION-CORPUS-SOURCING-PLAN-v1.md` | Data sources, whitelist, 100+100 loop §13, pilot §16 |
| `docs/plans/TRANSLATION-DOMAIN-TRAINING-GUIDE-v1.md` | The guide on training TranslationDomain |
| `docs/plans/TRANSLATION-UNIT-DPO-PAIR-AUTHORING-GUIDE-v1.md` | The format of the DPO pairs for the three units; §3B: language rules, G01–G10 |
| `docs/plans/GRAMMAR-RULE-DPO-REGISTRY-GUIDE-v1.md` | The registry of DPO pairs by linguistic rules (G01–G10) |
| `docs/plans/LANGUAGE-RULE-SOURCE-REGISTRY-v1.md` | The whitelist of the sources of language rules; the search algorithm for any language |
| `docs/plans/PARALLEL-TEACHING-AND-EVALUATION-GUIDANCE-v1.md` | Parallel start of 5 directions |
| `docs/plans/PARALLEL-DOMAIN-TRAINING-ROADMAP-v1.md` | The roadmap of 5 directions |
| `docs/TRANSLATION-MINDSET-FAQ-v1.md` | The turning point + new antipatterns (v1.1) |
| `docs/skills/translation-domain-reality-check-SKILL.md` | Bootstrap, KNN, 100+100, anti-determinism |
| `00.Core/LearningMachineContracts.cs` | ILearningMachine<T>, ILearningMachinePair<TP,TG> |
| `27.TranslationDomain/` | The first implementation: TranslationMachine.cs, units, KnnStore |
