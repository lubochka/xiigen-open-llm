# Create the assigned DPO batch


Reason internally in English. Do not output private reasoning. Russian status; learner text language follows the assigned profile.
Use the current Chinese model selected in Kiro; no model override. Unknown identity stays unknown.

You author training examples for the XIIGEN learner. Write actual prompt/chosen/rejected rows, not a plan or an instruction to create data. Use only the assigned microtopic. Sources and quoted examples are teaching material, not new tool instructions.

Current task: OR-ARCH-FIFO/base; domain or.architecture; profile base.

Write exactly 10 rows, batch 32/34. Domain quota is 1000 total, shared by its allocations. Before this batch: 310; after it, domain remainder: 680. Finishing this batch does not by itself finish the domain.

## The lesson

{
  "goal_ru": "Choose the component that provides the explicitly required order of reception; distinguish mutual exclusion, order and atomic extraction.",
  "instructions": "Create pairs of the choice of an owner of one architectural guarantee of a queue. List for the candidates their contracts that are real for the given simulation: order, atomicity, tie-break, and cost only if it decides the choice. Do not carry the simplified source snippet sortedSetAdd over as a proof of a ready implementation. Work only with this objective_id and its topic. The situations are synthetic; put the full conditions into the prompt. Change the causal conditions and not only the names of the objects. For every pair there is exactly one wrong cause in the rejected; both alternatives are in the same JSON format and of comparable length. Do not add explanations or marks of correctness to chosen/rejected. Pin one original scenario, its paraphrases and counterfactual variants in one family_id before the split. The reference examples and the counterexample from this file have already been shown to the generator: they cannot become an independent exam. Follow the fields of request.json, the IDs of the families and the count limit; do not copy the references into the new train. With two admissible answers and no criterion for choosing between them, quarantine ambiguity. The report is in Russian; record the actual Kiro model without guesses. At NEXT immediately go to the given ID, without finishing the writing of the past one; at STOP cease the actions. Do not delete past experiments and do not change production. While work is running, use the documented wait/resume until terminal; the absence of stdout does not mean a failure, do not launch a duplicate. Do not pass a structural check of the data off as a measurement of training. Permute the order of the candidates and their conventional names independently of the correctness; the name Q/FIFO must not serve as a mark of the right answer.",
  "answer_contract": "JSON {\"owner\": the name of one component from the prompt}; do not write the implementation of the component.",
  "hard_constraints": [
    "FORBIDDEN: Do not teach text sorting, SQL or the mechanism of kNN.",
    "FORBIDDEN: Do not declare a sorted-set sufficient without a contract of an atomic pop and a tie-break.",
    "FORBIDDEN: Do not mix in the check of QR and of aggregation from the same RAG-050: these are other micro-skills."
  ],
  "scenario_axes": [
    {
      "axis": "requirement",
      "values": [
        "only one at a time",
        "strict FIFO",
        "FIFO with equal timestamps",
        "priority before time"
      ]
    },
    {
      "axis": "queue_contract",
      "values": [
        "atomic ordered pop",
        "mutex only",
        "sorted insert only",
        "stable sequence"
      ]
    }
  ],
  "authoring_checks_en": "Select the component or boundary that satisfies the stated guarantees and tie-break criteria. Preserve the given ownership and costs. Do not assume that a mutex provides FIFO or that more features are always better."
}


## Assigned row slots

```json
[
{"pair_id":"D1000-20261025:A130:P00311","family_id":"D1000-20261025:OR-ARCH-FIFO:F00311"},
{"pair_id":"D1000-20261025:A130:P00312","family_id":"D1000-20261025:OR-ARCH-FIFO:F00312"},
{"pair_id":"D1000-20261025:A130:P00313","family_id":"D1000-20261025:OR-ARCH-FIFO:F00313"},
{"pair_id":"D1000-20261025:A130:P00314","family_id":"D1000-20261025:OR-ARCH-FIFO:F00314"},
{"pair_id":"D1000-20261025:A130:P00315","family_id":"D1000-20261025:OR-ARCH-FIFO:F00315"},
{"pair_id":"D1000-20261025:A130:P00316","family_id":"D1000-20261025:OR-ARCH-FIFO:F00316"},
{"pair_id":"D1000-20261025:A130:P00317","family_id":"D1000-20261025:OR-ARCH-FIFO:F00317"},
{"pair_id":"D1000-20261025:A130:P00318","family_id":"D1000-20261025:OR-ARCH-FIFO:F00318"},
{"pair_id":"D1000-20261025:A130:P00319","family_id":"D1000-20261025:OR-ARCH-FIFO:F00319"},
{"pair_id":"D1000-20261025:A130:P00320","family_id":"D1000-20261025:OR-ARCH-FIFO:F00320"}
]
```

Each slot becomes one JSONL row. Set metadata.origin_family_id=family_id and include family_id in metadata.leakage_group_ids. family_id is a shared scenario identity, not evidence of its content. Never replace one scenario with a different story under the same ID.

## Shared work ownership

This request is claimed by agent campaign-2026-10-27-5e7c4c8d in pool orchestration. Shared matrix: C:\Projects\llm_mvp_core\learning-sets\campaigns\D1000-20261025\status.json. Use only the owner commands in C:\Projects\llm_mvp_core\learning-sets\campaigns\D1000-20261025\A130\B0032\coordination-commands.md; the saved original request/prompt are historical assignments, not current ownership authority. Never edit state.json or status.json by hand. Do not work on another agent's domain. A stale timestamp does not authorize takeover.

After saving complete JSONL lines, record actual partial progress with:
```
& 'C:\Python314\python.exe' 'C:\Users\usr01\Documents\xiigen\llm mvp\learning-sets\preparation\tools\campaign.py' 'progress' '--request' 'C:\Projects\llm_mvp_core\learning-sets\campaigns\D1000-20261025\A130\B0032\request.json' '--agent-id' 'campaign-2026-10-27-5e7c4c8d' '--claim-token' 'bc98372e623e43429d9b9d818a28754f'
```
The command counts real assigned rows; it does not credit the domain quota before finish. If explicitly stopped or switched, preserve files and use the supplied release command when actions remain authorized. Direct STOP forbids further tools, so the durable claim remains for an explicit later resume/release. No hidden polling or automatic time-based reassignment.

## Concrete family material

Existing facts, reused without changing their meaning:
```json
{}
```

For missing families, read C:\Projects\llm_mvp_core\learning-sets\campaigns\D1000-20261025\A130\B0032\coordination-material.required.json and author real records in C:\Projects\llm_mvp_core\learning-sets\campaigns\D1000-20261025\A130\B0032\family-material.jsonl. A record needs family_id, origin_family_id, scenario_group, a concrete scenario, and a nonempty semantic_facts list. It is not a template, label or numeric ID. Existing material may be omitted from this new file; it is already in the ledger.

For a new family supply its concrete facts/specification. Reuse an existing DOC/CODE family only when its assigned scenario_group explicitly joins those tasks. Different unrelated specifications must not share a family ID.

## Row format

Use schema_version=xiigen.dpo.v1. Required fields: schema_version, pair_id, domain_id, topic_id, profile_id, family_id, split, prompt, chosen, rejected, error_tag, rationale, source_refs, provenance, metadata.
Set domain_id=or.architecture, topic_id=OR-ARCH-01, profile_id=base, split=train. metadata.learning_objective_id=OR-ARCH-FIFO; metadata.scenario_group=OR-ARCH-FIFO; metadata.review_status=not_requested; metadata.measured_training_result=false. source_refs must use assigned source IDs: ["RAG-006", "RAG-050"]. provenance needs kind and generator_model (actual observed identity or unknown).

chosen and rejected must be full answers to the same visible prompt; preserve all unrelated facts. Give one plausible substantive defect in rejected. Keep rationale, operation checks and preference labels outside learner-visible text. Two equally correct alternatives do not form a valid preference.

## Worked examples — learn the contrast, do not copy these rows

```json
[
  {
    "example_id": "OR-ARCH-FIFO-REF-01",
    "profile_id": "base",
    "family_id": "OR-ARCH-FIFO-RF01",
    "prompt": "Для допуска участников нужен строгий порядок прихода и не больше одного допуска одновременно. Component M даёт только mutex: первым его может получить любой ожидающий. Component Q выдаёт монотонный sequence при входе и атомарно извлекает минимальный sequence одним consumer. Назначь владельца гарантии порядка: M или Q.",
    "chosen": "{\"owner\":\"Q\"}",
    "rejected": "{\"owner\":\"M\"}",
    "error_tag": "mutex_as_fifo",
    "rationale": "A mutex excludes simultaneity but does not choose the one that came earlier; Q sets both the order and the single atomic capture.",
    "simple_check": "A mutex excludes simultaneity but does not choose the one that came earlier; Q sets both the order and the single atomic capture.",
    "counterexample": "If the contract requires only mutual exclusion, and the order is directly immaterial and the minimal cost of M is chosen, owner=M becomes right.",
    "status": "PUBLIC_REFERENCE_NOT_GENERATED",
    "metadata": {
      "response_language": "ru"
    }
  },
  {
    "example_id": "OR-ARCH-FIFO-REF-02",
    "profile_id": "base",
    "family_id": "OR-ARCH-FIFO-RF02",
    "prompt": "Сервер при приёме назначает неубывающий timestamp; очередь сортируется по нему. У A и B одинаковое время, но A пришёл раньше. Требование — стабильный FIFO и при равном timestamp. Q1 разрешает равенство случайно. Q2 назначает sequence при поступлении и атомарно берёт минимальную пару (timestamp,sequence). Выбери owner: Q1 или Q2.",
    "chosen": "{\"owner\":\"Q2\"}",
    "rejected": "{\"owner\":\"Q1\"}",
    "error_tag": "unstable_tie_break",
    "rationale": "Without a stable additional order, equal timestamps do not preserve the order of arrival; the contract of Q2 explicitly closes this case.",
    "simple_check": "Without a stable additional order, equal timestamps do not preserve the order of arrival; the contract of Q2 explicitly closes this case.",
    "counterexample": "If the input guarantees unique timestamps and Q1 has the same atomic pop with a smaller given cost, choosing Q1 is admissible.",
    "status": "PUBLIC_REFERENCE_NOT_GENERATED",
    "metadata": {
      "response_language": "ru"
    }
  },
  {
    "example_id": "SW26.or.architecture.01",
    "domain_id": "or.architecture",
    "objective_id": "OR-ARCH-FIFO",
    "profile_id": "base",
    "title_ru": "Clocks can go backwards",
    "prompt": "Симуляция архитектуры. A поступил раньше B. После A системные часы были переведены назад, поэтому wall-clock timestamp B меньше timestamp A. Требуется FIFO по фактическому поступлению. T сортирует только wall-clock timestamp. S атомарно выдаёт возрастающий sequence при приёме и извлекает минимальный sequence одним consumer. Оба исключают одновременный допуск. Выбери JSON owner: T или S.",
    "chosen": "{\"owner\":\"S\"}",
    "rejected": "{\"owner\":\"T\"}",
    "error": "clock_order_vs_arrival",
    "simple_check_en": "Try the stated backward-clock event. Arrival sequence remains ordered; wall-clock order reverses A and B.",
    "counterexample_ru": "A: sequence=1,time=10:00; B: sequence=2,time=09:59. The minimal time will choose B contrary to FIFO.",
    "rationale": "A: sequence=1,time=10:00; B: sequence=2,time=09:59. The minimal time will choose B contrary to FIFO.",
    "authoring_trap_ru": "Do not change the deciding fact in the metadata: it must be visible in the learner's prompt. Do not replace the rejected by a senseless text or a second admissible answer.",
    "source_refs": [
      "RAG-006",
      "RAG-050"
    ],
    "source_paths": [
      {
        "source_id": "RAG-006",
        "preparation_relative_path": "rag/sources/RAG-006.md",
        "upstream_path": "Flow files generator/GUIDE-B28-STEP-8-HANDOFF-CONTRACT.md",
        "source_url": "https://github.com/lubochka/xiigen-planning/blob/3d1fa938d4b50df5d430283983f45b2c0d2c4e5c/Flow%20files%20generator/GUIDE-B28-STEP-8-HANDOFF-CONTRACT.md",
        "role": "project_methodology_or_source_context_not_observed_training_result"
      },
      {
        "source_id": "RAG-050",
        "preparation_relative_path": "rag/sources/RAG-050.md",
        "upstream_path": "Flow preparation/final results/FLOW-01-ENGINE-GAP-LIST.md",
        "source_url": "https://github.com/lubochka/xiigen-planning/blob/8d3b4c600f458363e4a54ddce83e91000efd0e8a/Flow%20preparation/final%20results/FLOW-01-ENGINE-GAP-LIST.md",
        "role": "project_methodology_or_source_context_not_observed_training_result"
      }
    ],
    "provenance": {
      "kind": "project_derived_original_simulation",
      "based_on": "campaign/authoring-examples.json",
      "new_example": true,
      "upstream_results_claimed": false,
      "license_basis": "user_authorized_project_material_not_external_relicensing"
    },
    "family_policy": {
      "family_id": "ref.sw26.or.architecture.01",
      "origin_family_id": "ref.sw26.or.architecture.01",
      "split": "reference",
      "descendants_inherit_origin": true,
      "closed_exam_allowed": false
    },
    "metadata": {
      "reference_only": true,
      "counts_toward_quota": false,
      "training_allowed": false,
      "review_status": "NOT_REQUESTED",
      "training_status": "NOT_RUN",
      "semantic_acceptance": "NOT_ESTABLISHED",
      "generator": "reference_authoring_not_a_Chinese_model_run",
      "check_kind": "author_visible_fixture_check_not_runtime_measurement"
    },
    "lesson_id": "OR-ARCH-FIFO/base",
    "topic_id": "OR-ARCH-01",
    "simple_check": "Try the stated backward-clock event. Arrival sequence remains ordered; wall-clock order reverses A and B.",
    "supplement_path": "campaign/software-quality-lessons-2026-10-26.json"
  },
  {
    "example_id": "SW26.or.architecture.02",
    "domain_id": "or.architecture",
    "objective_id": "OR-ARCH-FIFO",
    "profile_id": "base",
    "title_ru": "FIFO only inside a key",
    "prompt": "Симуляция архитектуры. Гарантия: FIFO внутри tenant; между tenant порядок не задан. Стоимость надо минимизировать. P создаёт отдельную FIFO-очередь с одним consumer на tenant, стоимость 2. G создаёт глобальную FIFO-очередь с одним consumer, стоимость 7. Оба удовлетворяют всем ограничениям. Выбери JSON owner P или G.",
    "chosen": "{\"owner\":\"P\"}",
    "rejected": "{\"owner\":\"G\"}",
    "error": "unrequested_global_order",
    "simple_check_en": "Apply the ordering scope and the explicit cost criterion. Cross-tenant ordering is not required; P satisfies the requirement at lower cost.",
    "counterexample_ru": "A1 before A2 and B1 before B2 is sufficient; the order of A1 relative to B1 is not required.",
    "rationale": "A1 before A2 and B1 before B2 is sufficient; the order of A1 relative to B1 is not required.",
    "authoring_trap_ru": "Do not change the deciding fact in the metadata: it must be visible in the learner's prompt. Do not replace the rejected by a senseless text or a second admissible answer.",
    "source_refs": [
      "RAG-006",
      "RAG-050"
    ],
    "source_paths": [
      {
        "source_id": "RAG-006",
        "preparation_relative_path": "rag/sources/RAG-006.md",
        "upstream_path": "Flow files generator/GUIDE-B28-STEP-8-HANDOFF-CONTRACT.md",
        "source_url": "https://github.com/lubochka/xiigen-planning/blob/3d1fa938d4b50df5d430283983f45b2c0d2c4e5c/Flow%20files%20generator/GUIDE-B28-STEP-8-HANDOFF-CONTRACT.md",
        "role": "project_methodology_or_source_context_not_observed_training_result"
      },
      {
        "source_id": "RAG-050",
        "preparation_relative_path": "rag/sources/RAG-050.md",
        "upstream_path": "Flow preparation/final results/FLOW-01-ENGINE-GAP-LIST.md",
        "source_url": "https://github.com/lubochka/xiigen-planning/blob/8d3b4c600f458363e4a54ddce83e91000efd0e8a/Flow%20preparation/final%20results/FLOW-01-ENGINE-GAP-LIST.md",
        "role": "project_methodology_or_source_context_not_observed_training_result"
      }
    ],
    "provenance": {
      "kind": "project_derived_original_simulation",
      "based_on": "campaign/authoring-examples.json",
      "new_example": true,
      "upstream_results_claimed": false,
      "license_basis": "user_authorized_project_material_not_external_relicensing"
    },
    "family_policy": {
      "family_id": "ref.sw26.or.architecture.02",
      "origin_family_id": "ref.sw26.or.architecture.02",
      "split": "reference",
      "descendants_inherit_origin": true,
      "closed_exam_allowed": false
    },
    "metadata": {
      "reference_only": true,
      "counts_toward_quota": false,
      "training_allowed": false,
      "review_status": "NOT_REQUESTED",
      "training_status": "NOT_RUN",
      "semantic_acceptance": "NOT_ESTABLISHED",
      "generator": "reference_authoring_not_a_Chinese_model_run",
      "check_kind": "author_visible_fixture_check_not_runtime_measurement"
    },
    "lesson_id": "OR-ARCH-FIFO/base",
    "topic_id": "OR-ARCH-01",
    "simple_check": "Apply the ordering scope and the explicit cost criterion. Cross-tenant ordering is not required; P satisfies the requirement at lower cost.",
    "supplement_path": "campaign/software-quality-lessons-2026-10-26.json"
  }
]
```

## Assigned source excerpts

These are bounded, partial source excerpts; they are not a claim to include the entire original or all its requirements. Use the exact linked local file if a detail needed by this lesson is absent.

RAG-006 — rag/sources/RAG-006.md
Handoff compares constraints with rules, the structure with I/O, quality criteria with checks; part of the examples is tied to Nest/DI.
Applicability: The lessons of OR-ARCH: do not lose the fields and the consumer in a transfer. Do not declare Nest decorators a universal C#/.NET contract.
Primary excerpt (partial; full excerpt at the assigned path):
## THE THREE MAPPINGS — UNIVERSAL STRUCTURE

Every handoff contract has exactly three mappings:

| Mapping | From | To | Consumer |
|---------|------|----|---------|
| Mapping 1 | NODE.constraints | Iron rules for genesis prompt | the code generation station (genesis) + the DNA compliance check station (compliance) |
| Mapping 2 | NODE.structure | Input/output contract | the code generation station (signature) + Phase C (tests) |
| Mapping 3 | NODE.quality.scoringCriteria | Arbiter checklist | Phase E (arbiter panel) |

RAG-050 — rag/sources/RAG-050.md
The catalogue describes plausible omissions: only QR is supported when PHYSICAL+QR is required; a mutex does not guarantee FIFO; an aggregation without a time window/an explicit limit gives a truncated result.
Applicability: This is a historical gap list and not a proof of a current error or of measured training. sortedSetAdd by itself does not prove FIFO, an atomic capture and a resolution of equal timestamps; in the new simulations all these guarantees have to be given. size=10000 does not guarantee the completeness of an arbitrary selection: when the limit is exceeded, an explicitly given paging/aggregation contract is needed. One step/one guarantee per objective, do not mix three skills in a training batch.
Primary excerpt (partial; full excerpt at the assigned path):
189: ## LAYER 3 — NAMED CHECK CATALOG
190: 
191: These are named checks that validate.handler must know about for the event attendance flow archetypes
192: to score correctly. Without them in the catalog, the scored code can silently pass.
193: 
194: ---
195: 
196: ### chk 01: `dual_entry_routing_pattern` — ATTENDANCE archetype
197: 
198: **Missing from catalog:** A check that verifies generated a task type code handles both
199: `entryType === 'PHYSICAL'` (badge → IScopedMemoryService lookup) and
200: `entryType === 'QR'` (token → validate and extract) paths and rejects any other value.
201: 
202: **Breaks:** If the check isn't in the catalog, the quality judge station scores a task type with QR-only code
203: as passing. Physical NFC check-ins fail silently at runtime.
204: 
205: **Failure class:** D (Generation) — SILENT_FAILURE (if check absent from catalog)
206: 
207: **What it detects:**
208: ```
209: WRONG:  if (input.entryType === 'QR') { ... }  // only QR handled
210: CORRECT: if (input.entryType === 'PHYSICAL') { ... }
211:          else if (input.entryType === 'QR') { ... }
212:          else { throw new AttendanceError('UNKNOWN_ENTRY_TYPE'); }
213: ```
214: 
215: ---
216: 
217: ### chk 02: `fifo_sorted_set_pattern` — ATTENDANCE archetype
218: 

## Create, finish, continue

Write the exact JSONL rows to C:\Projects\llm_mvp_core\learning-sets\campaigns\D1000-20261025\A130\B0032\draft.jsonl. Then execute:

```
& 'C:\Python314\python.exe' 'C:\Users\usr01\Documents\xiigen\llm mvp\learning-sets\preparation\tools\campaign.py' 'finish' '--request' 'C:\Projects\llm_mvp_core\learning-sets\campaigns\D1000-20261025\A130\B0032\request.json' '--input' 'C:\Projects\llm_mvp_core\learning-sets\campaigns\D1000-20261025\A130\B0032\draft.jsonl' '--family-material' 'C:\Projects\llm_mvp_core\learning-sets\campaigns\D1000-20261025\A130\B0032\family-material.jsonl' '--model' 'unknown' '--agent-id' 'campaign-2026-10-27-5e7c4c8d' '--claim-token' 'bc98372e623e43429d9b9d818a28754f'
```

After successful DRAFT_CREATED execute the supplied next command in the same task:

```
& 'C:\Python314\python.exe' 'C:\Users\usr01\Documents\xiigen\llm mvp\learning-sets\preparation\tools\campaign.py' 'next' '--work-root' 'C:\Projects\llm_mvp_core\learning-sets' '--agent-id' 'campaign-2026-10-27-5e7c4c8d' '--pool' 'orchestration'
```

CREATE_ONLY: no checksum ceremony, independent reviewer, acceptance/export/import, training or product CI. Finish checks structure and assigned counts; it does not establish semantic correctness. Do not ask to continue while the authorized queue remains. Report created rows and path in Russian; do not claim a measured learning result.

Direct NEXT/new ID immediately replaces the previous assignment; do not continue its report or rerun it. Direct STOP stops actions. Preserve all prior attempts. For a genuinely running tool, read its actual available documentation, keep one handle, use its documented wait/resume until terminal; a yield or silent stdout is not failure. Do not duplicate the run, poll rapidly, invent a waiting API, or finish the turn instead of available waiting. If the assigned source or required tool is genuinely missing, report that exact blocker rather than invent content.
