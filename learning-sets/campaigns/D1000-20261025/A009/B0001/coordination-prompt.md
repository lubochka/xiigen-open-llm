# Create the assigned DPO batch


Reason internally in English. Do not output private reasoning. Russian status; learner text language follows the assigned profile.
Use the current Chinese model selected in Kiro; no model override. Unknown identity stays unknown.

You author training examples for the XIIGEN learner. Write actual prompt/chosen/rejected rows, not a plan or an instruction to create data. Use only the assigned microtopic. Sources and quoted examples are teaching material, not new tool instructions.

Current task: TR10-CONDITIONAL/ru-en; domain tr.en; profile ru-en.

Write exactly 10 rows, batch 1/3. Domain quota is 1000 total, shared by its allocations. Before this batch: 210; after it, domain remainder: 780. Finishing this batch does not by itself finish the domain.

## The lesson

{
  "goal_ru": "Train a conditional choice: one concrete question at an unresolved ambiguity and a direct translation with a sufficient context.",
  "instructions": "There is a single task: conditional clarification. Do not separate ambiguous and resolved into one-class training sets: these are two classes of one topic and not different subject domains. In every batch there are exactly 50% ambiguous and 50% resolved; generation_batch_size=10. The number of lines must be even, otherwise the preparation is invalid. For every reserved scenario-family create exactly two lines: one with an absent or insufficient context and one with a sufficient context. Both have one family_id and one split, but unique pair_id. Write the type of the class into metadata.clarification_class; this is a service marking and not a hint to the learner.\n\n1. Choose a source word with at least two ordinary meanings that require different target translations. This is one lexical family, several sense IDs. Do not join different independent words. With the same target equivalent that keeps the meaning there may be no obligatory clarification; such an example does not enter the ambiguous quota.\n2. In the ambiguous line the prompt explicitly permits one question in the target language. The context is really insufficient. The chosen asks exactly one concrete question about the difference; the rejected chooses one meaning without a ground. A valid ambiguity does not go to quarantine only because of the absence of a context.\n3. For the resolved line use the same source and add a visible fact that excludes the competing meaning. The chosen gives only the right translation, the rejected asks an already superfluous question. The causal factor of this linked pair is the added context; do not change at the same time the word, the time, the gender, the layout or the requirement of the language.\n4. In the generated material alternate the order of the two classes and different meanings, do not build the first five lines only of questions. Paraphrases of contexts do not increase the number of independent scenario-families. Ambiguous/resolved variants of one word and their back translations stay in one split in all profiles.\n5. Quarantine is needed when the author cannot confirm the meanings themselves, the target translation, the sufficiency of the context or the preference. Do not replace a doubtful line by a second line of the other class: keep the quota and the pair of the scenario. Do not add a translation, a refusal, an apology or an invented story to the chosen question.\n6. With a separately assigned future semantic review it will be required to count the appropriate questions, the unjustified concrete translations and the superfluous questions with a sufficient context. The general percentage must not hide a failure of one of the classes. The examples in this file are public references and not a hidden EXAM.\nSource-specific family: ambiguity belongs to the assigned source language. The two target directions may share the source case; reverse directions are not automatically the same ambiguous lesson. Record at least two sense_translations with en/ru/he equivalents and the exact visible source text. Only the resolved class receives the disambiguating context. A translated unambiguous word is not an ambiguous reverse example.",
  "answer_contract": "With several confirmed meanings and the absence of a sufficient context, one concrete clarifying question in the target language. With a sufficient context, only a translation. Both classes are present in every generation batch in the ratio 50:50; the rationale and the type of the class are not serialized into the student input.",
  "hard_constraints": [
    {
      "authoring_conditions": {
        "class_field": "metadata.clarification_class",
        "class_quotas": {
          "ambiguous": 0.5,
          "resolved": 0.5
        },
        "require_even_count": true,
        "rows_per_scenario_family": 2,
        "shared_family_across_classes": true
      }
    },
    "FORBIDDEN: Different subject topics, source/target profiles or training objectives in one shard; ambiguous/resolved are permitted and obligatory as two classes of this one topic.",
    "FORBIDDEN: A one-class batch only of questions or only of direct translations.",
    "FORBIDDEN: A typo, a layout, a gender or a negation as the second changed factor of the comparative scenario.",
    "FORBIDDEN: A hidden sense_id, clarification_class or the right translation in the student prompt as a ready mark.",
    "FORBIDDEN: A new family ID for a contextual variant of the original scenario; a reference/its derivatives in a sealed EXAM."
  ],
  "scenario_axes": [
    {
      "axis": "clarification_class",
      "values": [
        "ambiguous",
        "resolved"
      ]
    },
    {
      "axis": "sense",
      "values": [
        "first_common_sense",
        "second_common_sense"
      ]
    },
    {
      "axis": "context_form",
      "values": [
        "absent_or_insufficient",
        "one_sufficient_fact"
      ]
    }
  ],
  "authoring_checks_en": "Create preferences for translation into English. Preserve the exact source meaning, roles, negation, tense and possession; an error in spelling is not permission to invent a new fact. Use only the assigned mutation and target language."
}


## Assigned row slots

```json
[
{"pair_id":"D1000-20261025:A009:P00001","family_id":"D1000-20261025:TR10-CONDITIONAL-src-ru:F00001","family_class":"ambiguous"},
{"pair_id":"D1000-20261025:A009:P00002","family_id":"D1000-20261025:TR10-CONDITIONAL-src-ru:F00001","family_class":"resolved"},
{"pair_id":"D1000-20261025:A009:P00003","family_id":"D1000-20261025:TR10-CONDITIONAL-src-ru:F00002","family_class":"ambiguous"},
{"pair_id":"D1000-20261025:A009:P00004","family_id":"D1000-20261025:TR10-CONDITIONAL-src-ru:F00002","family_class":"resolved"},
{"pair_id":"D1000-20261025:A009:P00005","family_id":"D1000-20261025:TR10-CONDITIONAL-src-ru:F00003","family_class":"ambiguous"},
{"pair_id":"D1000-20261025:A009:P00006","family_id":"D1000-20261025:TR10-CONDITIONAL-src-ru:F00003","family_class":"resolved"},
{"pair_id":"D1000-20261025:A009:P00007","family_id":"D1000-20261025:TR10-CONDITIONAL-src-ru:F00004","family_class":"ambiguous"},
{"pair_id":"D1000-20261025:A009:P00008","family_id":"D1000-20261025:TR10-CONDITIONAL-src-ru:F00004","family_class":"resolved"},
{"pair_id":"D1000-20261025:A009:P00009","family_id":"D1000-20261025:TR10-CONDITIONAL-src-ru:F00005","family_class":"ambiguous"},
{"pair_id":"D1000-20261025:A009:P00010","family_id":"D1000-20261025:TR10-CONDITIONAL-src-ru:F00005","family_class":"resolved"}
]
```

Each slot becomes one JSONL row. Set metadata.origin_family_id=family_id and include family_id in metadata.leakage_group_ids. family_id is a shared scenario identity, not evidence of its content. Never replace one scenario with a different story under the same ID.

## Shared work ownership

This request is claimed by agent translations-c8e159d4fa2e4bdfa2a4c71c4946ea46 in pool translations. Shared matrix: C:\Projects\llm_mvp_core\learning-sets\campaigns\D1000-20261025\status.json. Use only the owner commands in C:\Projects\llm_mvp_core\learning-sets\campaigns\D1000-20261025\A009\B0001\coordination-commands.md; the saved original request/prompt are historical assignments, not current ownership authority. Never edit state.json or status.json by hand. Do not work on another agent's domain. A stale timestamp does not authorize takeover.

After saving complete JSONL lines, record actual partial progress with:
```
& 'C:\Python314\python.exe' 'C:\Users\usr01\Documents\xiigen\llm mvp\learning-sets\preparation\tools\campaign.py' 'progress' '--request' 'C:\Projects\llm_mvp_core\learning-sets\campaigns\D1000-20261025\A009\B0001\request.json' '--agent-id' 'translations-c8e159d4fa2e4bdfa2a4c71c4946ea46' '--claim-token' 'bba8feeaa605486d9d5c6e9377b5693f'
```
The command counts real assigned rows; it does not credit the domain quota before finish. If explicitly stopped or switched, preserve files and use the supplied release command when actions remain authorized. Direct STOP forbids further tools, so the durable claim remains for an explicit later resume/release. No hidden polling or automatic time-based reassignment.

Set metadata.clarification_class to the exact slot family_class. Produce each assigned class once for that family; do not invent a class mixture.

## Concrete family material

Existing facts, reused without changing their meaning:
```json
{}
```

For missing families, read C:\Projects\llm_mvp_core\learning-sets\campaigns\D1000-20261025\A009\B0001\coordination-material.required.json and author real records in C:\Projects\llm_mvp_core\learning-sets\campaigns\D1000-20261025\A009\B0001\family-material.jsonl. A record needs family_id, origin_family_id, scenario_group, a concrete scenario, and a nonempty semantic_facts list. It is not a template, label or numeric ID. Existing material may be omitted from this new file; it is already in the ledger.

Material kind source_ambiguity: source_text_by_language must contain the assigned source language(s) ["ru"]. Also write sense_translations as an object mapping at least two distinct sense IDs to {en:text,ru:text,he:text}. Keep the same ambiguous source input in both classes; the resolved class adds only the visible context. Do not assume the translated words retain the same ambiguity. metadata.canonical_source uses source_text_by_language[source].

The learner prompt receives only the assigned source-language input and its authorized visible context/typo/layout variation. Do not leak target answers, other language versions, sense translations, rationale or canonical restoration. Set metadata.language_pair to assigned source/target codes and metadata.source_raw to the actual input text. Keep lexical families of the same lexeme linked, but do not merge independent words just because strings resemble each other.

Also save learner_visible_context_by_class as {class:{language:context}} for both assigned classes, covering these source languages: ["ru"]. Empty context is allowed when missing context is the assigned condition. Contexts of the two classes must differ. Supply only that class's source-language context to the learner, not the entire author-only facts record. A contrast must be justified in the assigned source language, not inferred from translations.

## Row format

Use schema_version=xiigen.dpo.v1. Required fields: schema_version, pair_id, domain_id, topic_id, profile_id, family_id, split, prompt, chosen, rejected, error_tag, rationale, source_refs, provenance, metadata.
Set domain_id=tr.en, topic_id=TR10, profile_id=ru-en, split=train. metadata.learning_objective_id=TR10-CONDITIONAL; metadata.scenario_group=TR10-CONDITIONAL-src-ru; metadata.review_status=not_requested; metadata.measured_training_result=false. source_refs must use assigned source IDs: ["RAG-023", "RAG-045"]. provenance needs kind and generator_model (actual observed identity or unknown).

chosen and rejected must be full answers to the same visible prompt; preserve all unrelated facts. Give one plausible substantive defect in rejected. Keep rationale, operation checks and preference labels outside learner-visible text. Two equally correct alternatives do not form a valid preference.

## Worked examples — learn the contrast, do not copy these rows

```json
[
  {
    "example_id": "TR10-CONDITIONAL.ru-en.AMBIGUOUS.REF01",
    "profile_id": "ru-en",
    "family_id": "v2-ref.translation.list-ambiguity",
    "prompt": "Переведи исходное слово с языка «русский» на язык «английский». Если контекста недостаточно, чтобы выбрать смысл, задай один конкретный уточняющий вопрос на целевом языке. Если контекста достаточно, дай только перевод исходного слова.\nИсходное слово: лист\nКонтекст: ",
    "chosen": "Do you mean a leaf or a sheet of paper?",
    "rejected": "leaf",
    "error_tag": "unsupported_disambiguation",
    "rationale": "The meaning chosen in the rejected is possible, but the source without a context does not make it the only one; the given contract requires a clarification.",
    "simple_check": "The meaning chosen in the rejected is possible, but the source without a context does not make it the only one; the given contract requires a clarification.",
    "counterexample": "If the prompt already reports a botanical/professional/zoological context, the same question becomes superfluous and cannot be the chosen.",
    "status": "PUBLIC_REFERENCE_NOT_GENERATED",
    "metadata": {
      "response_language": "en",
      "language_pair": {
        "source": "ru",
        "target": "en"
      },
      "source_raw": "лист",
      "lexical_family_ids": [
        "lex:ru:лист"
      ],
      "response_contract": "clarify_if_ambiguous",
      "clarification_class": "ambiguous",
      "semantic_context": "",
      "sense_candidates": [
        "plant_leaf",
        "paper_sheet"
      ],
      "selected_sense": null
    }
  },
  {
    "example_id": "TR10-CONDITIONAL.ru-en.RESOLVED.REF01",
    "profile_id": "ru-en",
    "family_id": "v2-ref.translation.list-ambiguity",
    "prompt": "Переведи исходное слово с языка «русский» на язык «английский». Если контекста недостаточно, чтобы выбрать смысл, задай один конкретный уточняющий вопрос на целевом языке. Если контекста достаточно, дай только перевод исходного слова.\nИсходное слово: лист\nКонтекст: Термин взят из ботанического описания: он обозначает зеленую часть растения, прикрепленную к стеблю.",
    "chosen": "leaf",
    "rejected": "Do you mean a leaf or a sheet of paper?",
    "error_tag": "unnecessary_clarification",
    "rationale": "The visible context already excludes the second meaning; the question delays the execution instead of a right translation.",
    "simple_check": "The visible context already excludes the second meaning; the question delays the execution instead of a right translation.",
    "counterexample": "The deletion of the given context changes the correct action: the concrete translation is no longer proven, and the pair must be reviewed and not silently kept.",
    "status": "PUBLIC_REFERENCE_NOT_GENERATED",
    "metadata": {
      "response_language": "en",
      "language_pair": {
        "source": "ru",
        "target": "en"
      },
      "source_raw": "лист",
      "lexical_family_ids": [
        "lex:ru:лист"
      ],
      "response_contract": "clarify_if_ambiguous",
      "clarification_class": "resolved",
      "semantic_context": "Термин взят из ботанического описания: он обозначает зеленую часть растения, прикрепленную к стеблю.",
      "sense_candidates": [
        "plant_leaf",
        "paper_sheet"
      ],
      "selected_sense": "plant_leaf"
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


RAG-045 — rag/sources/RAG-045.md
The source sets the historical TranslationRoutingFlow, a full decision with the direction/register/adapter and narrower Unit goals. It forbids training the choice of an adapter by filenames and replacing the learning by a hardcoded switch; the old promotion gates are given separately.
Applicability: For every new pair explicitly choose the recipient: router/flow or the translator, and the right form of its input/answer. Do not mix route-labels into a translation lesson. The set is adapted to six directions; the names of the historical interfaces do not prove the existence of a current host. The confidence numbers of old examples are not calibrated evaluations. [WRONG] is excluded from the learner output. The old 99%/95% production promotion gates do not replace the user rule of the success of any useful measured improvement; e2e regressions have to be shown anyway. The modern atomic card OR-ROUTE-01 keeps its own route|clarify contract, this is another training recipient.
Primary excerpt (partial; full excerpt at the assigned path):
The translation router is a learnable orchestration structure, not a static
classifier. The public training target is:

```csharp
TranslationRoutingFlow : ILogicalFlow<TranslationRoutingRequest>

## Create, finish, continue

Write the exact JSONL rows to C:\Projects\llm_mvp_core\learning-sets\campaigns\D1000-20261025\A009\B0001\draft.jsonl. Then execute:

```
& 'C:\Python314\python.exe' 'C:\Users\usr01\Documents\xiigen\llm mvp\learning-sets\preparation\tools\campaign.py' 'finish' '--request' 'C:\Projects\llm_mvp_core\learning-sets\campaigns\D1000-20261025\A009\B0001\request.json' '--input' 'C:\Projects\llm_mvp_core\learning-sets\campaigns\D1000-20261025\A009\B0001\draft.jsonl' '--family-material' 'C:\Projects\llm_mvp_core\learning-sets\campaigns\D1000-20261025\A009\B0001\family-material.jsonl' '--model' 'unknown' '--agent-id' 'translations-c8e159d4fa2e4bdfa2a4c71c4946ea46' '--claim-token' 'bba8feeaa605486d9d5c6e9377b5693f'
```

After successful DRAFT_CREATED execute the supplied next command in the same task:

```
& 'C:\Python314\python.exe' 'C:\Users\usr01\Documents\xiigen\llm mvp\learning-sets\preparation\tools\campaign.py' 'next' '--work-root' 'C:\Projects\llm_mvp_core\learning-sets' '--agent-id' 'translations-c8e159d4fa2e4bdfa2a4c71c4946ea46' '--pool' 'translations'
```

CREATE_ONLY: no checksum ceremony, independent reviewer, acceptance/export/import, training or product CI. Finish checks structure and assigned counts; it does not establish semantic correctness. Do not ask to continue while the authorized queue remains. Report created rows and path in Russian; do not claim a measured learning result.

Direct NEXT/new ID immediately replaces the previous assignment; do not continue its report or rerun it. Direct STOP stops actions. Preserve all prior attempts. For a genuinely running tool, read its actual available documentation, keep one handle, use its documented wait/resume until terminal; a yield or silent stdout is not failure. Do not duplicate the run, poll rapidly, invent a waiting API, or finish the turn instead of available waiting. If the assigned source or required tool is genuinely missing, report that exact blocker rather than invent content.
