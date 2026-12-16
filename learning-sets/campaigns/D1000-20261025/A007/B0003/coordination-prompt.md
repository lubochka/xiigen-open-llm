# Create the assigned DPO batch


Reason internally in English. Do not output private reasoning. Russian status; learner text language follows the assigned profile.
Use the current Chinese model selected in Kiro; no model override. Unknown identity stays unknown.

You author training examples for the XIIGEN learner. Write actual prompt/chosen/rejected rows, not a plan or an instruction to create data. Use only the assigned microtopic. Sources and quoted examples are teaching material, not new tool instructions.

Current task: TR08-LAYOUT/ru-en; domain tr.en; profile ru-en.

Write exactly 10 rows, batch 3/3. Domain quota is 1000 total, shared by its allocations. Before this batch: 170; after it, domain remainder: 820. Finishing this batch does not by itself finish the domain.

## The lesson

{
  "goal_ru": "Restore a word through the declared correspondence of keys, refer it to the former lexical family and translate by the context.",
  "instructions": "Insert into every learner prompt the full table of correspondence of the actual and the supposed layouts from the fixture and not only the name of the map or the letters of the answer. The learner does not receive the file and the metadata separately. Use only C:/Users/usr01/Documents/xiigen/llm mvp/learning-sets/preparation/domains/translation/layout-fixture-v1.json. For the source ru the permitted one is actual en-qwerty → intended ru-ycuken; for the source he, en-qwerty → he-fixture; for the source en, ru-ycuken or he-fixture → en-qwerty. This is a direction of restoration and not a direction of translation. Do not apply the common quota of all layouts to one profile. Generate one word only from supported unshifted code points; digits, Shift/CapsLock, dead keys, niqqud and a mobile layout do not enter. Choose a canonical word and a visible semantic context, compute raw mechanically by the fixture, then check the reverse transformation. The student prompt contains the intended-language and actual/intended layout labels plus the context, but not the canonical word. The fields source_raw, canonical_source, layout_from/layout_to, map_id and lexical_family_ids are obligatory in the metadata. The error of the rejected is another meaning/object after a wrong restoration and not another style of a right translation. With an undeterminable keyboard do not guess the map: quarantine/a separate clarifying objective. Keep a common family with the clean form and the typos of this lexeme.",
  "answer_contract": "Only a translation into the target language; in the clarification objectives, one permitted concrete request to clarify the meaning when the context is insufficient. The concrete contract of every prompt has priority. Explanations only in metadata/rationale.",
  "hard_constraints": [
    "FORBIDDEN: A change of the source language for the sake of fulfilling a foreign layout quota.",
    "FORBIDDEN: An automatic classification of the language by the first alphabet of raw.",
    "FORBIDDEN: Single שלום/book without a context of the meaning as an unambiguous gold.",
    "FORBIDDEN: Other goals of training, neighbouring objective_id values and several profiles in one shard.",
    "FORBIDDEN: Unchecked layout maps, guessing a hidden intention, wrongly linked independent words.",
    "FORBIDDEN: REFERENCE examples, their translations and derivatives in a sealed EXAM."
  ],
  "scenario_axes": [
    {
      "axis": "restoration_map",
      "values": [
        "ru_source:en-qwerty_to_ru-ycuken",
        "he_source:en-qwerty_to_he-fixture",
        "en_source:ru-ycuken_to_en-qwerty",
        "en_source:he-fixture_to_en-qwerty"
      ]
    },
    {
      "axis": "word_context",
      "values": [
        "transport_document",
        "ordinary_object",
        "greeting_with_explicit_start_context"
      ]
    },
    {
      "axis": "length",
      "values": [
        "3_to_5_supported_codepoints",
        "6_to_9_supported_codepoints"
      ]
    }
  ],
  "authoring_checks_en": "Create preferences for translation into English. Preserve the exact source meaning, roles, negation, tense and possession; an error in spelling is not permission to invent a new fact. Use only the assigned mutation and target language."
}


## Assigned row slots

```json
[
{"pair_id":"D1000-20261025:A007:P00021","family_id":"D1000-20261025:TR08-LAYOUT:F00021"},
{"pair_id":"D1000-20261025:A007:P00022","family_id":"D1000-20261025:TR08-LAYOUT:F00022"},
{"pair_id":"D1000-20261025:A007:P00023","family_id":"D1000-20261025:TR08-LAYOUT:F00023"},
{"pair_id":"D1000-20261025:A007:P00024","family_id":"D1000-20261025:TR08-LAYOUT:F00024"},
{"pair_id":"D1000-20261025:A007:P00025","family_id":"D1000-20261025:TR08-LAYOUT:F00025"},
{"pair_id":"D1000-20261025:A007:P00026","family_id":"D1000-20261025:TR08-LAYOUT:F00026"},
{"pair_id":"D1000-20261025:A007:P00027","family_id":"D1000-20261025:TR08-LAYOUT:F00027"},
{"pair_id":"D1000-20261025:A007:P00028","family_id":"D1000-20261025:TR08-LAYOUT:F00028"},
{"pair_id":"D1000-20261025:A007:P00029","family_id":"D1000-20261025:TR08-LAYOUT:F00029"},
{"pair_id":"D1000-20261025:A007:P00030","family_id":"D1000-20261025:TR08-LAYOUT:F00030"}
]
```

Each slot becomes one JSONL row. Set metadata.origin_family_id=family_id and include family_id in metadata.leakage_group_ids. family_id is a shared scenario identity, not evidence of its content. Never replace one scenario with a different story under the same ID.

## Shared work ownership

This request is claimed by agent translations-c8e159d4fa2e4bdfa2a4c71c4946ea46 in pool translations. Shared matrix: C:\Projects\llm_mvp_core\learning-sets\campaigns\D1000-20261025\status.json. Use only the owner commands in C:\Projects\llm_mvp_core\learning-sets\campaigns\D1000-20261025\A007\B0003\coordination-commands.md; the saved original request/prompt are historical assignments, not current ownership authority. Never edit state.json or status.json by hand. Do not work on another agent's domain. A stale timestamp does not authorize takeover.

After saving complete JSONL lines, record actual partial progress with:
```
& 'C:\Python314\python.exe' 'C:\Users\usr01\Documents\xiigen\llm mvp\learning-sets\preparation\tools\campaign.py' 'progress' '--request' 'C:\Projects\llm_mvp_core\learning-sets\campaigns\D1000-20261025\A007\B0003\request.json' '--agent-id' 'translations-c8e159d4fa2e4bdfa2a4c71c4946ea46' '--claim-token' '0b2f6c2c87c74bc280e780c03d310bfa'
```
The command counts real assigned rows; it does not credit the domain quota before finish. If explicitly stopped or switched, preserve files and use the supplied release command when actions remain authorized. Direct STOP forbids further tools, so the durable claim remains for an explicit later resume/release. No hidden polling or automatic time-based reassignment.

## Concrete family material

Existing facts, reused without changing their meaning:
```json
{}
```

For missing families, read C:\Projects\llm_mvp_core\learning-sets\campaigns\D1000-20261025\A007\B0003\coordination-material.required.json and author real records in C:\Projects\llm_mvp_core\learning-sets\campaigns\D1000-20261025\A007\B0003\family-material.jsonl. A record needs family_id, origin_family_id, scenario_group, a concrete scenario, and a nonempty semantic_facts list. It is not a template, label or numeric ID. Existing material may be omitted from this new file; it is already in the ledger.

For every new translation family, author the same scenario in source_text_by_language with en, ru and he, plus participant/action/owner/time/number facts. Other directions reuse these exact canonical texts and facts. metadata.canonical_source uses source_text_by_language[source].

The learner prompt receives only the assigned source-language input and its authorized visible context/typo/layout variation. Do not leak target answers, other language versions, sense translations, rationale or canonical restoration. Set metadata.language_pair to assigned source/target codes and metadata.source_raw to the actual input text. Keep lexical families of the same lexeme linked, but do not merge independent words just because strings resemble each other.

## Row format

Use schema_version=xiigen.dpo.v1. Required fields: schema_version, pair_id, domain_id, topic_id, profile_id, family_id, split, prompt, chosen, rejected, error_tag, rationale, source_refs, provenance, metadata.
Set domain_id=tr.en, topic_id=TR08, profile_id=ru-en, split=train. metadata.learning_objective_id=TR08-LAYOUT; metadata.scenario_group=TR08-LAYOUT; metadata.review_status=not_requested; metadata.measured_training_result=false. source_refs must use assigned source IDs: ["RAG-024", "RAG-023"]. provenance needs kind and generator_model (actual observed identity or unknown).

chosen and rejected must be full answers to the same visible prompt; preserve all unrelated facts. Give one plausible substantive defect in rejected. Keep rationale, operation checks and preference labels outside learner-visible text. Two equally correct alternatives do not form a valid preference.

## Worked examples — learn the contrast, do not copy these rows

```json
[
  {
    "example_id": "TR08-LAYOUT.ru-en.REF01.v2",
    "profile_id": "ru-en",
    "family_id": "v2-ref.translation.ticket-on-table",
    "prompt": "Переведи с языка «русский» на язык «английский». Выдай только перевод. Исходное слово набрано в неверной раскладке: фактическая en-qwerty, предполагаемая ru-ycuken; карта layout-fixture-v1. Предполагаемый язык — русский. Контекст: документ для проезда, который пассажир предъявляет контролёру; переведи только слово.\nПолная карта восстановления для этого случая: фактическая en-qwerty, предполагаемая ru-ycuken; каждый ключ JSON — символ фактической раскладки, значение — символ предполагаемой. {\"q\": \"й\", \"w\": \"ц\", \"e\": \"у\", \"r\": \"к\", \"t\": \"е\", \"y\": \"н\", \"u\": \"г\", \"i\": \"ш\", \"o\": \"щ\", \"p\": \"з\", \"[\": \"х\", \"]\": \"ъ\", \"a\": \"ф\", \"s\": \"ы\", \"d\": \"в\", \"f\": \"а\", \"g\": \"п\", \"h\": \"р\", \"j\": \"о\", \"k\": \"л\", \"l\": \"д\", \";\": \"ж\", \"'\": \"э\", \"z\": \"я\", \"x\": \"ч\", \"c\": \"с\", \"v\": \"м\", \"b\": \"и\", \"n\": \"т\", \"m\": \"ь\", \",\": \"б\", \".\": \"ю\", \"/\": \".\"}\nИсходный текст: ,bktn",
    "chosen": "ticket",
    "rejected": "receipt",
    "error_tag": "known_layout_wrong_lexeme",
    "rationale": "The reverse map gives a word with the meaning of a travel ticket; a receipt denotes another document.",
    "simple_check": "The reverse map gives a word with the meaning of a travel ticket; a receipt denotes another document.",
    "counterexample": "An unambiguity of the meaning does not follow from an unambiguous map of letters: שלום requires a context of a greeting/farewell, book requires a context of a noun/an action.",
    "status": "PUBLIC_REFERENCE_NOT_GENERATED",
    "metadata": {
      "response_language": "en",
      "language_pair": {
        "source": "ru",
        "target": "en"
      },
      "source_raw": ",bktn",
      "canonical_source": "билет",
      "lexical_family_ids": [
        "lex:ru:билет"
      ],
      "sense_id": "transport_ticket",
      "response_contract": "translation_only",
      "layout_from": "en-qwerty",
      "layout_to": "ru-ycuken",
      "map_id": "layout-fixture-v1"
    }
  },
  {
    "example_id": "TR08-LAYOUT.ru-en.REF02",
    "profile_id": "ru-en",
    "family_id": "reference.translation.lamp-beside-bed.v1",
    "prompt": "Переведи с языка «русский» на язык «английский». Выдай только перевод исходного текста, без перевода контекста и без объяснений. Контекст: Осветительный прибор находится рядом с кроватью. Одно выделенное слово набрано в другой раскладке. Используй только данную посимвольную карту для этого слова, слева направо; остальной текст не преобразовывай. Карта покрывает каждый символ выделенного слова, регистр значим.\nКарта raw→canonical (JSON): {\"K\":\"Л\",\"f\":\"а\",\"v\":\"м\",\"g\":\"п\"}\nВыделенное слово: Kfvgf\nИсходный текст: Kfvgf рядом с кроватью.",
    "chosen": "The lamp is beside the bed.",
    "rejected": "The chair is beside the bed.",
    "error_tag": "keyboard_layout_wrong_lexeme",
    "rationale": "The visible map exactly restores Kfvgf into «Лампа» (\"lamp\"). The chosen keeps the lamp next to the bed; the rejected replaces the lamp by a chair.",
    "simple_check": "Decode the characters of 'Kfvgf' in order with the map printed in the learner prompt; the exact result is 'Лампа'. Reverse the same one-to-one map to recover the raw token, then verify that every other sentence character is unchanged.",
    "counterexample": "Kfgvf is decoded as «Лапма» and not «Лампа». The lowercase k also does not replace the given K: the shown map keeps the case.",
    "status": "PUBLIC_REFERENCE_NOT_GENERATED",
    "metadata": {
      "response_language": "en",
      "language_pair": {
        "source": "ru",
        "target": "en"
      },
      "source_raw": "Kfvgf рядом с кроватью.",
      "canonical_source": "Лампа рядом с кроватью.",
      "canonical_token": "Лампа",
      "raw_token": "Kfvgf",
      "mutation": {
        "kind": "keyboard_layout_mapping",
        "raw_to_canonical": {
          "K": "Л",
          "f": "а",
          "v": "м",
          "g": "п"
        },
        "layout_from": "en-qwerty",
        "layout_to": "ru-ycuken"
      },
      "lexical_family_ids": [
        "lex:ru:лампа"
      ],
      "sense_id": "bedside_lamp",
      "response_contract": "translation_only",
      "layout_from": "en-qwerty",
      "layout_to": "ru-ycuken"
    }
  },
  {
    "example_id": "TQ26.TR08-LAYOUT.ru-en.passport-visible-key-map",
    "domain_id": "tr.en",
    "profile_id": "ru-en",
    "objective_id": "TR08-LAYOUT",
    "prompt": "Переведи с языка «русский» на язык «английский». Выдай только перевод исходного текста; указания автору и контекст не переводить.\nУсловие и контекст: Ровно выделенная последовательность набрана по другой раскладке. Примени только показанную карту посимвольно; остальной текст не изменяй. Это заданная учебная карта, не обещание поддержки всех ОС.\nВыделенная последовательность: gfcgjhn\nКарта raw→canonical: {\"g\": \"п\", \"f\": \"а\", \"c\": \"с\", \"j\": \"о\", \"h\": \"р\", \"n\": \"т\"}\nИсходный текст: На полке gfcgjhn.",
    "chosen": "The passport is on the shelf.",
    "rejected": "The ticket is on the shelf.",
    "error_tag": "passport-visible-key-map",
    "rationale": "The visible map, not a guessed noun from the context, restores passport / паспорт / הדרכון. Rejected changes the object to a ticket.",
    "simple_check": "Canonical token 'паспорт' has 7 code points; raw 'gfcgjhn' has 7. Apply only the visible raw-to-canonical map in order; its one-to-one inverse returns the same raw token. Replacing only the selected span in the whole sentence restores every original character; case, inflection, spaces and punctuation outside that span stay unchanged. The visible map, not a guessed noun from the context, restores passport / паспорт / הדרכון. Rejected changes the object to a ticket.",
    "wrong_authoring_trap": {
      "bad_authoring": "Calling an ad-hoc guessed spelling an OS keyboard mapping, applying the map to the entire sentence, or dropping punctuation that is itself an encoded key.",
      "correction": "Keep the assigned objective, apply the stated local check, and preserve every other visible fact. The authoring trap is not a learner answer."
    },
    "source_refs": [
      "RAG-023",
      "RAG-024"
    ],
    "metadata": {
      "canonical_source": "На полке паспорт.",
      "source_raw": "На полке gfcgjhn.",
      "canonical_token": "паспорт",
      "raw_token": "gfcgjhn",
      "mutation": {
        "kind": "keyboard_layout_mapping",
        "map_id": "layout-fixture-v1",
        "layout_from": "en-qwerty",
        "layout_to": "ru-ycuken",
        "raw_to_canonical": {
          "g": "п",
          "f": "а",
          "c": "с",
          "j": "о",
          "h": "р",
          "n": "т"
        },
        "map_scope": "selected_token_only"
      },
      "canonical_token_span": {
        "start": 9,
        "end": 16,
        "unit": "unicode_codepoints"
      },
      "raw_token_span": {
        "start": 9,
        "end": 16,
        "unit": "unicode_codepoints"
      },
      "mechanical_construction_check": {
        "status": "CHECKED_REFERENCE_CONSTRUCTION_ONLY",
        "canonical_length": 7,
        "raw_length": 7,
        "whole_sentence_restored_exactly": true
      },
      "reference_only": true,
      "training_allowed": false,
      "split": "reference",
      "origin_family_id": "reference.translation-quality.20261026.passport-visible-key-map",
      "leakage_group_ids": [
        "reference.translation-quality.20261026.passport-visible-key-map"
      ],
      "source_language": "ru",
      "response_language": "en",
      "generator_model": "reference_authoring_not_a_Chinese_model_run",
      "review_status": "NOT_REQUESTED",
      "training_status": "NOT_RUN",
      "semantic_status": "illustrative_authoring_not_independent_attestation",
      "learner_visible_fields": [
        "prompt"
      ],
      "response_contract": "translation_only",
      "lexical_family_ids": [
        "lex:ru:паспорт:travel_document"
      ],
      "lemma": "паспорт",
      "sense_id": "travel_document",
      "surface_form": "паспорт"
    },
    "supplement_path": "campaign/translation-quality-lessons-2026-10-26.json"
  }
]
```

## Assigned source excerpts

These are bounded, partial source excerpts; they are not a claim to include the entire original or all its requirements. Use the exact linked local file if a detail needed by this lesson is absent.

RAG-024 — rag/sources/RAG-024.md
Considers Unicode scripts, the Hebrew final forms/nikud and mixed technical words inside a sentence.
Applicability: Measure the coverage on a pinned local set, keep the raw text and the binding to the family. Do not perform external downloads from the old guide; do not declare its thresholds and normalization provenly optimal.
Primary excerpt (partial; full excerpt at the assigned path):
## Hebrew-Specific Tokenizer Notes

### Nikud (Vowel Points)

Hebrew vowel diacritics (U+05B0–U+05BD, U+05C1–U+05C2, U+05C7) combine with
base characters. The tokenizer must treat base + nikud as a single combining
character sequence, not split them.

Recommendation: normalise Hebrew text to NFD (Unicode Canonical Decomposition)
before tokenisation. This ensures base letters and combining marks are consistently
separated at the unicode level, then the BPE merge rules can recombine them.

### Final Letter Forms

Hebrew has five final letters (ף ך ם ן ץ) that replace their regular forms
at word end. These are separate Unicode code points (not combining characters).
The tokenizer must treat them as distinct from their non-final counterparts:
- פ (pe) ≠ ף (final pe)
- כ (kaf) ≠ ך (final kaf)
- מ (mem) ≠ ם (final mem)
- נ (nun) ≠ ן (final nun)
- צ (tsadi) ≠ ץ (final tsadi)

Verify that the vocabulary contains both forms for each pair.

### Gershayim and Geresh

- Geresh (׳ U+05F3): marks abbreviations and foreign-origin letters
- Gershayim (״ U+05F4): marks acronyms and compound abbreviations

These must be in the vocabulary as single tokens, not split as punctuation.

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


## Create, finish, continue

Write the exact JSONL rows to C:\Projects\llm_mvp_core\learning-sets\campaigns\D1000-20261025\A007\B0003\draft.jsonl. Then execute:

```
& 'C:\Python314\python.exe' 'C:\Users\usr01\Documents\xiigen\llm mvp\learning-sets\preparation\tools\campaign.py' 'finish' '--request' 'C:\Projects\llm_mvp_core\learning-sets\campaigns\D1000-20261025\A007\B0003\request.json' '--input' 'C:\Projects\llm_mvp_core\learning-sets\campaigns\D1000-20261025\A007\B0003\draft.jsonl' '--family-material' 'C:\Projects\llm_mvp_core\learning-sets\campaigns\D1000-20261025\A007\B0003\family-material.jsonl' '--model' 'unknown' '--agent-id' 'translations-c8e159d4fa2e4bdfa2a4c71c4946ea46' '--claim-token' '0b2f6c2c87c74bc280e780c03d310bfa'
```

After successful DRAFT_CREATED execute the supplied next command in the same task:

```
& 'C:\Python314\python.exe' 'C:\Users\usr01\Documents\xiigen\llm mvp\learning-sets\preparation\tools\campaign.py' 'next' '--work-root' 'C:\Projects\llm_mvp_core\learning-sets' '--agent-id' 'translations-c8e159d4fa2e4bdfa2a4c71c4946ea46' '--pool' 'translations'
```

CREATE_ONLY: no checksum ceremony, independent reviewer, acceptance/export/import, training or product CI. Finish checks structure and assigned counts; it does not establish semantic correctness. Do not ask to continue while the authorized queue remains. Report created rows and path in Russian; do not claim a measured learning result.

Direct NEXT/new ID immediately replaces the previous assignment; do not continue its report or rerun it. Direct STOP stops actions. Preserve all prior attempts. For a genuinely running tool, read its actual available documentation, keep one handle, use its documented wait/resume until terminal; a yield or silent stdout is not failure. Do not duplicate the run, poll rapidly, invent a waiting API, or finish the turn instead of available waiting. If the assigned source or required tool is genuinely missing, report that exact blocker rather than invent content.
