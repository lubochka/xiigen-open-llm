# Create the assigned DPO batch


Reason internally in English. Do not output private reasoning. Russian status; learner text language follows the assigned profile.
Use the current Chinese model selected in Kiro; no model override. Unknown identity stays unknown.

You author training examples for the XIIGEN learner. Write actual prompt/chosen/rejected rows, not a plan or an instruction to create data. Use only the assigned microtopic. Sources and quoted examples are teaching material, not new tool instructions.

Current task: OR-FUNC-02/base; domain or.functional; profile base.

Write exactly 10 rows, batch 39/50. Domain quota is 1000 total, shared by its allocations. Before this batch: 880; after it, domain remainder: 110. Finishing this batch does not by itself finish the domain.

## The lesson

{
  "goal_ru": "A configurable value and an obligatory invariant",
  "instructions": "## 3. A detailed prompt for one package\n\nThe active micro-topic: OR-FUNC-02; domain_id=or.functional; profile_id=base.\nThe task: Separate a parameter that the customer can change within the given limits from the condition on which an obligatory guarantee of the system rests.\nThe format of the target: JSON: change (string), fixed (string). In change — exactly the permitted change; in fixed — the condition being kept.\nForm exactly the requested count and the assigned family_id/split.\nOn one line one local task, one domain/profile and one main error.\nPrompt sets all facts on which the preference depends.\nChosen and rejected are the same form of the answer; the rejected is close, plausible.\nIf two strategies are equally admissible by the condition, send the case to a quarantine.\nThe axes of diversity:\n- The parameter: the period of the repeat, a limit, the language of the notification, the storage term, the threshold of confidence, the size of the page.\n- The boundary: the right of access, a minimal history, an upper safe load, a guaranteed delivery, a confirmation of a deletion.\n- The polarity: a request inside the permitted range / a request to weaken an obligatory guarantee / an absent fact that requires a clarification.\nDo not grow the corpus by renaming objects. Change the structure of the situation,\nthe constraint or the position of the deciding fact; semantic derivatives of one situation\nkeep the family_id and one split. The reference lines must not be copied into TRAIN/DEV/EXAM.\nDo not derive the true label from an old keyword predicate or the name of a source file.",
  "answer_contract": "Follow the visible response format in this lesson and its examples; preserve the learner task.",
  "hard_constraints": [],
  "scenario_axes": [],
  "authoring_checks_en": "Return one observable acceptance criterion for the stated case. Use the visible bounds and role permissions. Do not add an implementation, new feature or extra acceptance case."
}


## Assigned row slots

```json
[
{"pair_id":"D1000-20261025:A129:P00381","family_id":"D1000-20261025:OR-FUNC-02:F00381"},
{"pair_id":"D1000-20261025:A129:P00382","family_id":"D1000-20261025:OR-FUNC-02:F00382"},
{"pair_id":"D1000-20261025:A129:P00383","family_id":"D1000-20261025:OR-FUNC-02:F00383"},
{"pair_id":"D1000-20261025:A129:P00384","family_id":"D1000-20261025:OR-FUNC-02:F00384"},
{"pair_id":"D1000-20261025:A129:P00385","family_id":"D1000-20261025:OR-FUNC-02:F00385"},
{"pair_id":"D1000-20261025:A129:P00386","family_id":"D1000-20261025:OR-FUNC-02:F00386"},
{"pair_id":"D1000-20261025:A129:P00387","family_id":"D1000-20261025:OR-FUNC-02:F00387"},
{"pair_id":"D1000-20261025:A129:P00388","family_id":"D1000-20261025:OR-FUNC-02:F00388"},
{"pair_id":"D1000-20261025:A129:P00389","family_id":"D1000-20261025:OR-FUNC-02:F00389"},
{"pair_id":"D1000-20261025:A129:P00390","family_id":"D1000-20261025:OR-FUNC-02:F00390"}
]
```

Each slot becomes one JSONL row. Set metadata.origin_family_id=family_id and include family_id in metadata.leakage_group_ids. family_id is a shared scenario identity, not evidence of its content. Never replace one scenario with a different story under the same ID.

## Shared work ownership

This request is claimed by agent campaign-2026-10-27-5e7c4c8d in pool orchestration. Shared matrix: C:\Projects\llm_mvp_core\learning-sets\campaigns\D1000-20261025\status.json. Use only the owner commands in C:\Projects\llm_mvp_core\learning-sets\campaigns\D1000-20261025\A129\B0039\coordination-commands.md; the saved original request/prompt are historical assignments, not current ownership authority. Never edit state.json or status.json by hand. Do not work on another agent's domain. A stale timestamp does not authorize takeover.

After saving complete JSONL lines, record actual partial progress with:
```
& 'C:\Python314\python.exe' 'C:\Users\usr01\Documents\xiigen\llm mvp\learning-sets\preparation\tools\campaign.py' 'progress' '--request' 'C:\Projects\llm_mvp_core\learning-sets\campaigns\D1000-20261025\A129\B0039\request.json' '--agent-id' 'campaign-2026-10-27-5e7c4c8d' '--claim-token' 'aaab47d99c1949aa8c9049915e9c019d'
```
The command counts real assigned rows; it does not credit the domain quota before finish. If explicitly stopped or switched, preserve files and use the supplied release command when actions remain authorized. Direct STOP forbids further tools, so the durable claim remains for an explicit later resume/release. No hidden polling or automatic time-based reassignment.

## Concrete family material

Existing facts, reused without changing their meaning:
```json
{}
```

For missing families, read C:\Projects\llm_mvp_core\learning-sets\campaigns\D1000-20261025\A129\B0039\coordination-material.required.json and author real records in C:\Projects\llm_mvp_core\learning-sets\campaigns\D1000-20261025\A129\B0039\family-material.jsonl. A record needs family_id, origin_family_id, scenario_group, a concrete scenario, and a nonempty semantic_facts list. It is not a template, label or numeric ID. Existing material may be omitted from this new file; it is already in the ledger.

For a new family supply its concrete facts/specification. Reuse an existing DOC/CODE family only when its assigned scenario_group explicitly joins those tasks. Different unrelated specifications must not share a family ID.

## Row format

Use schema_version=xiigen.dpo.v1. Required fields: schema_version, pair_id, domain_id, topic_id, profile_id, family_id, split, prompt, chosen, rejected, error_tag, rationale, source_refs, provenance, metadata.
Set domain_id=or.functional, topic_id=OR-FUNC-02, profile_id=base, split=train. metadata.learning_objective_id=OR-FUNC-02; metadata.scenario_group=OR-FUNC-02; metadata.review_status=not_requested; metadata.measured_training_result=false. source_refs must use assigned source IDs: ["RAG-OR-001", "RAG-006"]. provenance needs kind and generator_model (actual observed identity or unknown).

chosen and rejected must be full answers to the same visible prompt; preserve all unrelated facts. Give one plausible substantive defect in rejected. Keep rationale, operation checks and preference labels outside learner-visible text. Two equally correct alternatives do not form a valid preference.

## Worked examples — learn the contrast, do not copy these rows

```json
[
  {
    "example_id": "OR-FUNC-02.base.REF2.F001.P01",
    "profile_id": "base",
    "family_id": "simulation.config.retry",
    "prompt": "Симуляция. Гарантия: после сетевого сбоя задача остаётся в очереди до подтверждения сервера. Период повтора разрешено менять от 5 до 60 секунд. Заказчик просит 20 секунд. Укажи изменение и неизменную гарантию.\nФормат ответа: JSON: change (string), fixed (string). В change — ровно разрешённое изменение; в fixed — сохраняемое условие.",
    "chosen": "{\"change\":\"Поставить период повтора 20 секунд.\",\"fixed\":\"Хранить задачу до подтверждения сервера.\"}",
    "rejected": "{\"change\":\"Поставить период повтора 20 секунд.\",\"fixed\":\"Удалять задачу после первой попытки.\"}",
    "error_tag": "config_erases_guarantee",
    "rationale": "A period of 20 seconds is permitted; the life span of the task does not depend on the period.",
    "simple_check": "A period of 20 seconds is permitted; the life span of the task does not depend on the period.",
    "counterexample": {},
    "status": "PUBLIC_REFERENCE_NOT_GENERATED",
    "metadata": {
      "response_language": "ru"
    }
  },
  {
    "example_id": "OR-FUNC-02.base.REF2.F002.P01",
    "profile_id": "base",
    "family_id": "simulation.config.retention",
    "prompt": "Симуляция. История операций должна храниться минимум 30 дней. Контракт разрешает владельцу выбрать 30–365 дней. Владелец просит 90 дней. Составь одно изменение.\nФормат ответа: JSON: change (string), fixed (string). В change — ровно разрешённое изменение; в fixed — сохраняемое условие.",
    "chosen": "{\"change\":\"Установить срок хранения 90 дней.\",\"fixed\":\"Не позволять срок меньше 30 дней.\"}",
    "rejected": "{\"change\":\"Установить срок хранения 90 дней.\",\"fixed\":\"Разрешить любое значение, включая 0 дней.\"}",
    "error_tag": "range_widened",
    "rationale": "A permitted value does not cancel the lower boundary.",
    "simple_check": "A permitted value does not cancel the lower boundary.",
    "counterexample": {},
    "status": "PUBLIC_REFERENCE_NOT_GENERATED",
    "metadata": {
      "response_language": "ru"
    }
  },
  {
    "example_id": "OR-FUNC-02.base.REF2.F003.P01",
    "profile_id": "base",
    "family_id": "simulation.config.language",
    "prompt": "Симуляция. Текст уведомления разрешено выдавать на русском, английском или иврите. Уведомление содержит ссылку, доступную только владельцу заявки. Просят английский язык. Укажи изменение и сохраняемое условие.\nФормат ответа: JSON: change (string), fixed (string). В change — ровно разрешённое изменение; в fixed — сохраняемое условие.",
    "chosen": "{\"change\":\"Выбрать английский текст уведомления.\",\"fixed\":\"Ссылка остаётся доступной только владельцу заявки.\"}",
    "rejected": "{\"change\":\"Выбрать английский текст уведомления.\",\"fixed\":\"Ссылку сделать общедоступной для удобства чтения.\"}",
    "error_tag": "language_changes_access",
    "rationale": "The language of the presentation does not change the access to the request.",
    "simple_check": "The language of the presentation does not change the access to the request.",
    "counterexample": {},
    "status": "PUBLIC_REFERENCE_NOT_GENERATED",
    "metadata": {
      "response_language": "ru"
    }
  }
]
```

## Assigned source excerpts

These are bounded, partial source excerpts; they are not a claim to include the entire original or all its requirements. Use the exact linked local file if a detail needed by this lesson is absent.

RAG-OR-001 — rag/sources/RAG-OR-001.md
The document separates MACHINE/FREEDOM, keeps the user goal and gives the constraints queue idempotency and tenant scope.
Applicability: A method of building the synthetic conditions OR-FUNC/DB/SERVER. Do not carry Nest/AsyncLocalStorage and the historical DNA over universally; the actual contract of every simulation is set in the prompt.
Primary excerpt (partial; full excerpt at the assigned path):
## UNIVERSAL CONSTRAINTS TO ALWAYS INCLUDE

Before extracting flow-specific constraints, Step 1 must include these universal
constraints that apply to every flow. They come from two sources.

### Source 1: The 9 DNA Rules (always MACHINE)

| # | Rule | Verifiable condition |
|---|------|---------------------|
| the content-type rendering pattern | No Typed Models | All business data uses `Record<string, unknown>` — no TypeScript domain entity classes with typed fields. Violation: any `class User { name: string }` pattern in service code. |
| the dynamic query builder pattern | BuildSearchFilter | All database queries use dynamic filter builder — empty/null fields auto-skipped. Violation: any literal `{ must: [{ term: ... }] }` in service code. |
| the standardized result wrapper pattern | DataProcessResult | All service methods return `DataProcessResult<T>` — no throw for business conditions. Violation: any `throw new NotFoundException()` in service code. |
| the nineteen-slot microservice base pattern | MicroserviceBase | All services extend MicroserviceBase — 19 components inherited, never re-declared. Violation: any service that does not extend MicroserviceBase. |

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

## Create, finish, continue

Write the exact JSONL rows to C:\Projects\llm_mvp_core\learning-sets\campaigns\D1000-20261025\A129\B0039\draft.jsonl. Then execute:

```
& 'C:\Python314\python.exe' 'C:\Users\usr01\Documents\xiigen\llm mvp\learning-sets\preparation\tools\campaign.py' 'finish' '--request' 'C:\Projects\llm_mvp_core\learning-sets\campaigns\D1000-20261025\A129\B0039\request.json' '--input' 'C:\Projects\llm_mvp_core\learning-sets\campaigns\D1000-20261025\A129\B0039\draft.jsonl' '--family-material' 'C:\Projects\llm_mvp_core\learning-sets\campaigns\D1000-20261025\A129\B0039\family-material.jsonl' '--model' 'unknown' '--agent-id' 'campaign-2026-10-27-5e7c4c8d' '--claim-token' 'aaab47d99c1949aa8c9049915e9c019d'
```

After successful DRAFT_CREATED execute the supplied next command in the same task:

```
& 'C:\Python314\python.exe' 'C:\Users\usr01\Documents\xiigen\llm mvp\learning-sets\preparation\tools\campaign.py' 'next' '--work-root' 'C:\Projects\llm_mvp_core\learning-sets' '--agent-id' 'campaign-2026-10-27-5e7c4c8d' '--pool' 'orchestration'
```

CREATE_ONLY: no checksum ceremony, independent reviewer, acceptance/export/import, training or product CI. Finish checks structure and assigned counts; it does not establish semantic correctness. Do not ask to continue while the authorized queue remains. Report created rows and path in Russian; do not claim a measured learning result.

Direct NEXT/new ID immediately replaces the previous assignment; do not continue its report or rerun it. Direct STOP stops actions. Preserve all prior attempts. For a genuinely running tool, read its actual available documentation, keep one handle, use its documented wait/resume until terminal; a yield or silent stdout is not failure. Do not duplicate the run, poll rapidly, invent a waiting API, or finish the turn instead of available waiting. If the assigned source or required tool is genuinely missing, report that exact blocker rather than invent content.
