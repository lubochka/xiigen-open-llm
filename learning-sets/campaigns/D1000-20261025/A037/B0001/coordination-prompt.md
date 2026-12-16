# Create the assigned DPO batch


Reason internally in English. Do not output private reasoning. Russian status; learner text language follows the assigned profile.
Use the current Chinese model selected in Kiro; no model override. Unknown identity stays unknown.

You author training examples for the XIIGEN learner. Write actual prompt/chosen/rejected rows, not a plan or an instruction to create data. Use only the assigned microtopic. Sources and quoted examples are teaching material, not new tool instructions.

Current task: TR-EN-IF-01/ru-en; domain tr.en; profile ru-en.

Write exactly 10 rows, batch 1/2. Domain quota is 1000 total, shared by its allocations. Before this batch: 850; after it, domain remainder: 140. Finishing this batch does not by itself finish the domain.

## The lesson

{
  "goal_ru": "The condition of an action and the direction of the conditional link — English",
  "instructions": "## The subject prompt of the Chinese model through Kiro\n\nThis block supplements the common MASTER and request.json. The generator uses the already chosen Chinese Kiro model, the helpers inherit it. Do not replace it by CODEX and do not replace the evaluator by the generator. If only a selector is displayed, record it as the observed name without an invented exact version.\n\nPerform TR-EN-IF-01, only topic/profile/split/count of the current request.json.\nThe goal: Translate conditional rules, keeping the condition, the negation inside it, the direction of the link and the difference \"if\"/\"only if\".\n2. For one profile create the required number of new independent scenarios within the quotas. The reference scenarios serve as examples and do not become the EXAM.\n3. First fix source_raw and the family. Write a full translation and one plausible wrong translation. Both are in the target language and in one format.\n4. Check that the error belongs only to the semantic relation of this card. With two admissible answers give a quarantine with the reason instead of a false pair.\n5. Save prompt, chosen, rejected and all fields xiigen.dpo.v1. Rationale, tags, IDs, the semantic scheme and the checking situation stay only in the service fields.\n6. Do not insert [WRONG], a rating or an explanation of the defect inside the rejected. Do not cut the pair by symbols; the distinguishing fragment and the end of the answer must later fit into the real tokenizer/context.\n7. The clean text, typos, layouts, paraphrases and all directions of one family have one split. Do not add difficult distortions to this batch: there are separate TR07/TR08 for them.\n8. Save draft.jsonl and a Russian report.md. These are candidates. A separate evaluation of the quality is not assigned now; after the write and the structural finish go to the next stream.\n9. At NEXT go to the given ID, do not finish writing the past task. At STOP immediately cease the actions. Do not delete old files, experiments and results.",
  "answer_contract": "Follow the visible response format in this lesson and its examples; preserve the learner task.",
  "hard_constraints": [],
  "scenario_axes": [],
  "authoring_checks_en": "Create preferences for translation into English. Preserve the exact source meaning, roles, negation, tense and possession; an error in spelling is not permission to invent a new fact. Use only the assigned mutation and target language."
}


## Assigned row slots

```json
[
{"pair_id":"D1000-20261025:A037:P00001","family_id":"D1000-20261025:TR-IF-01:F00001"},
{"pair_id":"D1000-20261025:A037:P00002","family_id":"D1000-20261025:TR-IF-01:F00002"},
{"pair_id":"D1000-20261025:A037:P00003","family_id":"D1000-20261025:TR-IF-01:F00003"},
{"pair_id":"D1000-20261025:A037:P00004","family_id":"D1000-20261025:TR-IF-01:F00004"},
{"pair_id":"D1000-20261025:A037:P00005","family_id":"D1000-20261025:TR-IF-01:F00005"},
{"pair_id":"D1000-20261025:A037:P00006","family_id":"D1000-20261025:TR-IF-01:F00006"},
{"pair_id":"D1000-20261025:A037:P00007","family_id":"D1000-20261025:TR-IF-01:F00007"},
{"pair_id":"D1000-20261025:A037:P00008","family_id":"D1000-20261025:TR-IF-01:F00008"},
{"pair_id":"D1000-20261025:A037:P00009","family_id":"D1000-20261025:TR-IF-01:F00009"},
{"pair_id":"D1000-20261025:A037:P00010","family_id":"D1000-20261025:TR-IF-01:F00010"}
]
```

Each slot becomes one JSONL row. Set metadata.origin_family_id=family_id and include family_id in metadata.leakage_group_ids. family_id is a shared scenario identity, not evidence of its content. Never replace one scenario with a different story under the same ID.

## Shared work ownership

This request is claimed by agent translations-c8e159d4fa2e4bdfa2a4c71c4946ea46 in pool translations. Shared matrix: C:\Projects\llm_mvp_core\learning-sets\campaigns\D1000-20261025\status.json. Use only the owner commands in C:\Projects\llm_mvp_core\learning-sets\campaigns\D1000-20261025\A037\B0001\coordination-commands.md; the saved original request/prompt are historical assignments, not current ownership authority. Never edit state.json or status.json by hand. Do not work on another agent's domain. A stale timestamp does not authorize takeover.

After saving complete JSONL lines, record actual partial progress with:
```
& 'C:\Python314\python.exe' 'C:\Users\usr01\Documents\xiigen\llm mvp\learning-sets\preparation\tools\campaign.py' 'progress' '--request' 'C:\Projects\llm_mvp_core\learning-sets\campaigns\D1000-20261025\A037\B0001\request.json' '--agent-id' 'translations-c8e159d4fa2e4bdfa2a4c71c4946ea46' '--claim-token' '17ddb4b80fff44c6972ca338975b4f03'
```
The command counts real assigned rows; it does not credit the domain quota before finish. If explicitly stopped or switched, preserve files and use the supplied release command when actions remain authorized. Direct STOP forbids further tools, so the durable claim remains for an explicit later resume/release. No hidden polling or automatic time-based reassignment.

## Concrete family material

Existing facts, reused without changing their meaning:
```json
{}
```

For missing families, read C:\Projects\llm_mvp_core\learning-sets\campaigns\D1000-20261025\A037\B0001\coordination-material.required.json and author real records in C:\Projects\llm_mvp_core\learning-sets\campaigns\D1000-20261025\A037\B0001\family-material.jsonl. A record needs family_id, origin_family_id, scenario_group, a concrete scenario, and a nonempty semantic_facts list. It is not a template, label or numeric ID. Existing material may be omitted from this new file; it is already in the ledger.

For every new translation family, author the same scenario in source_text_by_language with en, ru and he, plus participant/action/owner/time/number facts. Other directions reuse these exact canonical texts and facts. metadata.canonical_source uses source_text_by_language[source].

The learner prompt receives only the assigned source-language input and its authorized visible context/typo/layout variation. Do not leak target answers, other language versions, sense translations, rationale or canonical restoration. Set metadata.language_pair to assigned source/target codes and metadata.source_raw to the actual input text. Keep lexical families of the same lexeme linked, but do not merge independent words just because strings resemble each other.

## Row format

Use schema_version=xiigen.dpo.v1. Required fields: schema_version, pair_id, domain_id, topic_id, profile_id, family_id, split, prompt, chosen, rejected, error_tag, rationale, source_refs, provenance, metadata.
Set domain_id=tr.en, topic_id=TR-EN-IF-01, profile_id=ru-en, split=train. metadata.learning_objective_id=TR-EN-IF-01; metadata.scenario_group=TR-IF-01; metadata.review_status=not_requested; metadata.measured_training_result=false. source_refs must use assigned source IDs: ["RAG-023", "RAG-043"]. provenance needs kind and generator_model (actual observed identity or unknown).

chosen and rejected must be full answers to the same visible prompt; preserve all unrelated facts. Give one plausible substantive defect in rejected. Keep rationale, operation checks and preference labels outside learner-visible text. Two equally correct alternatives do not form a valid preference.

## Worked examples — learn the contrast, do not copy these rows

```json
[
  {
    "example_id": "TR-EN-IF-01.ru-en.REF01.P01",
    "profile_id": "ru-en",
    "family_id": "sim:translation:logic-v2:box-empty-close-lid",
    "prompt": "Симуляция перевода. Переведи с языка «русский» на язык «английский». Ответ — только перевод; не добавляй объяснение, служебную разметку или новый факт.\nИсходный текст: Если коробка пуста, закрой крышку.",
    "chosen": "If the box is empty, close the lid.",
    "rejected": "If the box is full, close the lid.",
    "error_tag": "condition_predicate_flip",
    "rationale": "The condition of an empty box is replaced by the condition of a full one; the action stayed the same.",
    "simple_check": "In the situation \"the box is empty\" the condition of the source is fulfilled; the condition of the rejected is not fulfilled.",
    "counterexample": {},
    "status": "PUBLIC_REFERENCE_NOT_GENERATED",
    "metadata": {
      "response_language": "en",
      "source_language": "ru",
      "target_language": "en",
      "source_raw": "Если коробка пуста, закрой крышку.",
      "response_contract": "translation_only"
    }
  },
  {
    "example_id": "TR-EN-IF-01.ru-en.REF02.P01",
    "profile_id": "ru-en",
    "family_id": "sim:translation:logic-v2:letter-only-if-address-checked",
    "prompt": "Симуляция перевода. Переведи с языка «русский» на язык «английский». Ответ — только перевод; не добавляй объяснение, служебную разметку или новый факт. Это формулировка формального правила. Сохрани различие между необходимым условием разрешения действия и достаточным условием команды выполнить действие.\nИсходный текст: Отправь письмо, только если адрес проверен.",
    "chosen": "Send the letter only if the address has been checked.",
    "rejected": "Send the letter if the address has been checked.",
    "error_tag": "necessary_vs_sufficient",
    "rationale": "The necessary condition of the sending is turned into a sufficient ground for the command to send; \"only if\" and \"if\" do not set one rule.",
    "simple_check": "A checked address without a sending does not violate the only if constraint; the rejected already prescribes the sending.",
    "counterexample": {},
    "status": "PUBLIC_REFERENCE_NOT_GENERATED",
    "metadata": {
      "response_language": "en",
      "source_language": "ru",
      "target_language": "en",
      "source_raw": "Отправь письмо, только если адрес проверен.",
      "response_contract": "translation_only"
    }
  },
  {
    "example_id": "TR-EN-IF-01.ru-en.REF03.P01",
    "profile_id": "ru-en",
    "family_id": "sim:translation:logic-v2:sensor-on-indicator-on",
    "prompt": "Симуляция перевода. Переведи с языка «русский» на язык «английский». Ответ — только перевод; не добавляй объяснение, служебную разметку или новый факт.\nИсходный текст: Если датчик включён, индикатор загорается.",
    "chosen": "If the sensor is on, the indicator lights up.",
    "rejected": "If the indicator lights up, the sensor is on.",
    "error_tag": "implication_reversal",
    "rationale": "The direction of the conditional link is reversed: B→A does not follow from A→B.",
    "simple_check": "The indicator can light up for another reason too; the source does not exclude this, the rejected excludes it.",
    "counterexample": {},
    "status": "PUBLIC_REFERENCE_NOT_GENERATED",
    "metadata": {
      "response_language": "en",
      "source_language": "ru",
      "target_language": "en",
      "source_raw": "Если датчик включён, индикатор загорается.",
      "response_contract": "translation_only"
    }
  }
]
```

## Assigned source excerpts

These are bounded, partial source excerpts; they are not a claim to include the entire original or all its requirements. Use the exact linked local file if a detail needed by this lesson is absent.

RAG-023 — rag/sources/RAG-023.md
Distinguishes the raw translated sentence, the chosen translation and the type of the error; describes the RU/HE morphology and four old directions.
Applicability: Six directions EN/RU/HE and separate topics are current. Do not inherit overlap>0.60, [WRONG] annotations and the thesis "a high similarity means there is no signal": a minimal semantic pair can be useful.
Primary excerpt (partial; full excerpt at the assigned path):
## Why This Document Exists

The orchestration DPO guidance covers ARCH, PLAN, SKILL, and CODE sub-phases.
Translation is a separate capability domain with different:

- A-side source (raw sentence, not compiled orchestration prompt)
- Chosen authority (verified parallel corpus, not XIIGen internal contract)
- Rejected error taxonomy (linguistic errors, not routing/governance errors)
- Reward margin mechanics (token-level linguistic divergence, not predicate match)

Read this document instead of DPO-PAIR-AUTHORING-GUIDANCE-v2.md when writing
translation pairs. Do not mix translation pairs into orchestration batches.

---

## Reward Margin Mechanics for Translation

DPO computes for every pair:


RAG-043 — rag/sources/RAG-043.md
The source proposes categories of an error, a step-by-step prompt for building the rejected and a check of the causal difference. At the same time it requires a built-in [WRONG] annotation and lists only four directions.
Applicability: Take the categories of contrasts and the criterion of one substantive defect. Keep [WRONG] and the explanation of the consequences in rationale/error_tag and not in the learner answer. All six directions EN/RU/HE are provided for the current set. The example of a formal register is not to be considered a pure style contrast if an obligation or a number of days is lost at the same time. Do not carry old texts over automatically as new accepted lines.
Primary excerpt (partial; full excerpt at the assigned path):
A good rejected side is not random bad text. It is a plausible wrong answer that
teaches one specific boundary:

- wrong direction
- wrong topic route
- wrong adapter
- mistranslation
- omission
- addition
- morphology error
- register shift
- named-entity corruption
- Hebrew RTL/script error

Every rejected side must include:

```text
[WRONG: specific_error - functional consequence]

## Create, finish, continue

Write the exact JSONL rows to C:\Projects\llm_mvp_core\learning-sets\campaigns\D1000-20261025\A037\B0001\draft.jsonl. Then execute:

```
& 'C:\Python314\python.exe' 'C:\Users\usr01\Documents\xiigen\llm mvp\learning-sets\preparation\tools\campaign.py' 'finish' '--request' 'C:\Projects\llm_mvp_core\learning-sets\campaigns\D1000-20261025\A037\B0001\request.json' '--input' 'C:\Projects\llm_mvp_core\learning-sets\campaigns\D1000-20261025\A037\B0001\draft.jsonl' '--family-material' 'C:\Projects\llm_mvp_core\learning-sets\campaigns\D1000-20261025\A037\B0001\family-material.jsonl' '--model' 'unknown' '--agent-id' 'translations-c8e159d4fa2e4bdfa2a4c71c4946ea46' '--claim-token' '17ddb4b80fff44c6972ca338975b4f03'
```

After successful DRAFT_CREATED execute the supplied next command in the same task:

```
& 'C:\Python314\python.exe' 'C:\Users\usr01\Documents\xiigen\llm mvp\learning-sets\preparation\tools\campaign.py' 'next' '--work-root' 'C:\Projects\llm_mvp_core\learning-sets' '--agent-id' 'translations-c8e159d4fa2e4bdfa2a4c71c4946ea46' '--pool' 'translations'
```

CREATE_ONLY: no checksum ceremony, independent reviewer, acceptance/export/import, training or product CI. Finish checks structure and assigned counts; it does not establish semantic correctness. Do not ask to continue while the authorized queue remains. Report created rows and path in Russian; do not claim a measured learning result.

Direct NEXT/new ID immediately replaces the previous assignment; do not continue its report or rerun it. Direct STOP stops actions. Preserve all prior attempts. For a genuinely running tool, read its actual available documentation, keep one handle, use its documented wait/resume until terminal; a yield or silent stdout is not failure. Do not duplicate the run, poll rapidly, invent a waiting API, or finish the turn instead of available waiting. If the assigned source or required tool is genuinely missing, report that exact blocker rather than invent content.
