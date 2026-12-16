# Create the assigned DPO batch


Reason internally in English. Do not output private reasoning. Russian status; learner text language follows the assigned profile.
Use the current Chinese model selected in Kiro; no model override. Unknown identity stays unknown.

You author training examples for the XIIGEN learner. Write actual prompt/chosen/rejected rows, not a plan or an instruction to create data. Use only the assigned microtopic. Sources and quoted examples are teaching material, not new tool instructions.

Current task: TR07-OMISSION/ru-en; domain tr.en; profile ru-en.

Write exactly 10 rows, batch 1/3. Domain quota is 1000 total, shared by its allocations. Before this batch: 0; after it, domain remainder: 990. Finishing this batch does not by itself finish the domain.

## The lesson

{
  "goal_ru": "Translate a contextually unambiguous word with one missing letter, keeping its lexical family and meaning.",
  "instructions": "Form only cases of single-character deletion. First write a natural canonical scenario and the target translation, then delete exactly one letter inside the target word. Write the index of the deletion in Unicode code points and both forms into the metadata. In the main set the damaged form must not be another independent word; for such an idea choose another unambiguous damage before saving the pair, do not change the current task to VALIDWORD. The visible prompt reports that there is one accidentally missing letter but does not report the canonical word. The context must leave one reasonable restoration; disputed cases go to quarantine. The rejected replaces exactly the restored object by another one, keeping the other actions, roles, time, number and register. Do not replace this topic by permutations, repetitions, morphology, a layout or a negation. Make variations of the length and the position only within the source language of the profile. In this assigned share all lines contain exactly one deletion; clean controls are not added without a separate assignment.",
  "answer_contract": "Only a translation into the target language; in the clarification objectives, one permitted concrete request to clarify the meaning when the context is insufficient. The concrete contract of every prompt has priority. Explanations only in metadata/rationale.",
  "hard_constraints": [
    "FORBIDDEN: A permutation of letters, a doubling, a change of the layout or two simultaneous damages.",
    "FORBIDDEN: A valid-word collision without a context that excludes the competing meaning.",
    "FORBIDDEN: Other goals of training, neighbouring objective_id values and several profiles in one shard.",
    "FORBIDDEN: Unchecked layout maps, guessing a hidden intention, wrongly linked independent words.",
    "FORBIDDEN: REFERENCE examples, their translations and derivatives in a sealed EXAM."
  ],
  "scenario_axes": [
    {
      "axis": "position",
      "values": [
        "first",
        "middle",
        "last"
      ]
    },
    {
      "axis": "context",
      "values": [
        "one_short_sentence",
        "two_short_sentences"
      ]
    },
    {
      "axis": "word_length",
      "values": [
        "4_to_6_codepoints",
        "7_to_10_codepoints"
      ]
    }
  ],
  "authoring_checks_en": "Create preferences for translation into English. Preserve the exact source meaning, roles, negation, tense and possession; an error in spelling is not permission to invent a new fact. Use only the assigned mutation and target language."
}


## Assigned row slots

```json
[
{"pair_id":"D1000-20261025:A001:P00001","family_id":"D1000-20261025:TR07-OMISSION:F00001"},
{"pair_id":"D1000-20261025:A001:P00002","family_id":"D1000-20261025:TR07-OMISSION:F00002"},
{"pair_id":"D1000-20261025:A001:P00003","family_id":"D1000-20261025:TR07-OMISSION:F00003"},
{"pair_id":"D1000-20261025:A001:P00004","family_id":"D1000-20261025:TR07-OMISSION:F00004"},
{"pair_id":"D1000-20261025:A001:P00005","family_id":"D1000-20261025:TR07-OMISSION:F00005"},
{"pair_id":"D1000-20261025:A001:P00006","family_id":"D1000-20261025:TR07-OMISSION:F00006"},
{"pair_id":"D1000-20261025:A001:P00007","family_id":"D1000-20261025:TR07-OMISSION:F00007"},
{"pair_id":"D1000-20261025:A001:P00008","family_id":"D1000-20261025:TR07-OMISSION:F00008"},
{"pair_id":"D1000-20261025:A001:P00009","family_id":"D1000-20261025:TR07-OMISSION:F00009"},
{"pair_id":"D1000-20261025:A001:P00010","family_id":"D1000-20261025:TR07-OMISSION:F00010"}
]
```

Each slot becomes one JSONL row. Set metadata.origin_family_id=family_id and include family_id in metadata.leakage_group_ids. family_id is a shared scenario identity, not evidence of its content. Never replace one scenario with a different story under the same ID.

## Concrete family material

Existing facts, reused without changing their meaning:
```json
{}
```

For missing families, read material.required.json and author real records in C:\Projects\llm_mvp_core\learning-sets\campaigns\D1000-20261025\A001\B0001\family-material.jsonl. A record needs family_id, origin_family_id, scenario_group, a concrete scenario, and a nonempty semantic_facts list. It is not a template, label or numeric ID. Existing material may be omitted from this new file; it is already in the ledger.

For every new translation family, author the same scenario in source_text_by_language with en, ru and he, plus participant/action/owner/time/number facts. Other directions reuse these exact canonical texts and facts. metadata.canonical_source uses source_text_by_language[source].

The learner prompt receives only the assigned source-language input and its authorized visible context/typo/layout variation. Do not leak target answers, other language versions, sense translations, rationale or canonical restoration. Set metadata.language_pair to assigned source/target codes and metadata.source_raw to the actual input text. Keep lexical families of the same lexeme linked, but do not merge independent words just because strings resemble each other.

## Row format

Use schema_version=xiigen.dpo.v1. Required fields: schema_version, pair_id, domain_id, topic_id, profile_id, family_id, split, prompt, chosen, rejected, error_tag, rationale, source_refs, provenance, metadata.
Set domain_id=tr.en, topic_id=TR07, profile_id=ru-en, split=train. metadata.learning_objective_id=TR07-OMISSION; metadata.scenario_group=TR07-OMISSION; metadata.review_status=not_requested; metadata.measured_training_result=false. source_refs must use assigned source IDs: ["RAG-024", "RAG-023"]. provenance needs kind and generator_model (actual observed identity or unknown).

chosen and rejected must be full answers to the same visible prompt; preserve all unrelated facts. Give one plausible substantive defect in rejected. Keep rationale, operation checks and preference labels outside learner-visible text. Two equally correct alternatives do not form a valid preference.

## Worked examples — learn the contrast, do not copy these rows

```json
[
  {
    "example_id": "TR07-OMISSION.ru-en.REF01",
    "profile_id": "ru-en",
    "family_id": "v2-ref.translation.ticket-on-table",
    "prompt": "Переведи с языка «русский» на язык «английский». Выдай только перевод. Контекст: документ для проезда в автобусе. В одном обычном слове случайно пропущена ровно одна буква; восстанови его по контексту.\nИсходный текст: Блет лежит на столе.",
    "chosen": "The ticket is on the table.",
    "rejected": "The receipt is on the table.",
    "error_tag": "single_deletion_wrong_lexeme",
    "rationale": "The omission of a letter in the word «билет» (\"ticket\") does not turn the document into a receipt; the other parts of the sentence are the same.",
    "simple_check": "The omission of a letter in the word «билет» (\"ticket\") does not turn the document into a receipt; the other parts of the sentence are the same.",
    "counterexample": "An independent word must not be taken and declared a typo without a visible ground; a new lexeme is not included in this family only by the edit distance.",
    "status": "PUBLIC_REFERENCE_NOT_GENERATED",
    "metadata": {
      "response_language": "en",
      "language_pair": {
        "source": "ru",
        "target": "en"
      },
      "source_raw": "Блет лежит на столе.",
      "canonical_source": "Билет лежит на столе.",
      "canonical_token": "Билет",
      "raw_token": "Блет",
      "mutation": {
        "kind": "delete_one_codepoint",
        "index": 1
      },
      "lexical_family_ids": [
        "lex:ru:билет"
      ],
      "sense_id": "transport_ticket",
      "response_contract": "translation_only"
    }
  },
  {
    "example_id": "TR07-OMISSION.ru-en.REF02",
    "profile_id": "ru-en",
    "family_id": "reference.translation.newspaper-on-balcony.v1",
    "prompt": "Переведи с языка «русский» на язык «английский». Выдай только перевод исходного текста, без перевода контекста и без объяснений. Контекст: Бумажное периодическое издание с новостями находится на балконе. В одном слове пропущена ровно одна буква. Восстанови это слово по контексту; другие слова не меняй.\nИсходный текст: Газта на балконе.",
    "chosen": "The newspaper is on the balcony.",
    "rejected": "The magazine is on the balcony.",
    "error_tag": "single_deletion_wrong_lexeme",
    "rationale": "In the source one letter is deleted from «Газета» (\"newspaper\"); the restoration keeps the newspaper and its position. The rejected replaces the newspaper by a magazine without changing the rest of the message.",
    "simple_check": "Delete code point 3 from 'Газета': 6 characters become 5, giving 'Газта'. Reinsert the same character at that index to restore the entire original sentence, including case and punctuation.",
    "counterexample": "«Газета» → «Газита» has the former length: this is a replacement of «е» by «и» and not a deletion. Do not change the case of the first letter at a given deletion inside the word.",
    "status": "PUBLIC_REFERENCE_NOT_GENERATED",
    "metadata": {
      "response_language": "en",
      "language_pair": {
        "source": "ru",
        "target": "en"
      },
      "source_raw": "Газта на балконе.",
      "canonical_source": "Газета на балконе.",
      "canonical_token": "Газета",
      "raw_token": "Газта",
      "mutation": {
        "kind": "delete_one_codepoint",
        "index": 3
      },
      "lexical_family_ids": [
        "lex:ru:газета"
      ],
      "sense_id": "newspaper",
      "response_contract": "translation_only"
    }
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

Write the exact JSONL rows to C:\Projects\llm_mvp_core\learning-sets\campaigns\D1000-20261025\A001\B0001\draft.jsonl. Then execute:

```
& 'C:\Python314\python.exe' 'C:\Users\usr01\Documents\xiigen\llm mvp\learning-sets\preparation\tools\campaign.py' 'finish' '--request' 'C:\Projects\llm_mvp_core\learning-sets\campaigns\D1000-20261025\A001\B0001\request.json' '--input' 'C:\Projects\llm_mvp_core\learning-sets\campaigns\D1000-20261025\A001\B0001\draft.jsonl' '--family-material' 'C:\Projects\llm_mvp_core\learning-sets\campaigns\D1000-20261025\A001\B0001\family-material.jsonl' '--model' 'unknown'
```

After successful DRAFT_CREATED execute the supplied next command in the same task:

```
& 'C:\Python314\python.exe' 'C:\Users\usr01\Documents\xiigen\llm mvp\learning-sets\preparation\tools\campaign.py' 'next' '--work-root' 'C:\Projects\llm_mvp_core\learning-sets'
```

CREATE_ONLY: no checksum ceremony, independent reviewer, acceptance/export/import, training or product CI. Finish checks structure and assigned counts; it does not establish semantic correctness. Do not ask to continue while the authorized queue remains. Report created rows and path in Russian; do not claim a measured learning result.

Direct NEXT/new ID immediately replaces the previous assignment; do not continue its report or rerun it. Direct STOP stops actions. Preserve all prior attempts. For a genuinely running tool, read its actual available documentation, keep one handle, use its documented wait/resume until terminal; a yield or silent stdout is not failure. Do not duplicate the run, poll rapidly, invent a waiting API, or finish the turn instead of available waiting. If the assigned source or required tool is genuinely missing, report that exact blocker rather than invent content.
