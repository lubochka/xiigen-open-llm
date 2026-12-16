# Create the assigned DPO batch


Reason internally in English. Do not output private reasoning. Russian status; learner text language follows the assigned profile.
Use the current Chinese model selected in Kiro; no model override. Unknown identity stays unknown.

You author training examples for the XIIGEN learner. Write actual prompt/chosen/rejected rows, not a plan or an instruction to create data. Use only the assigned microtopic. Sources and quoted examples are teaching material, not new tool instructions.

Current task: TR07-VALIDWORD/he-en; domain tr.en; profile he-en.

Write exactly 10 rows, batch 2/3. Domain quota is 1000 total, shared by its allocations. Before this batch: 130; after it, domain remainder: 860. Finishing this batch does not by itself finish the domain.

## The lesson

{
  "goal_ru": "Do not replace an independent lexeme by a lexeme neighbouring in spelling without evidence of a typo.",
  "instructions": "This is a negative control of a false correction and not a new set of spelling errors. Choose two similar real words of the source language with a different meaning. The visible context uses the first one grammatically and semantically correctly; the prompt directly does not report the presence of a typo. The chosen keeps the first meaning; the rejected translates the second as if it were a hidden intention. Both target answers must be natural apart from the source. Write distinct lexical_family_ids for both lexemes, but only the really studied source lexeme is the corrected/source family; do_not_merge contains the competitor. Do not merge different words through a common form, root, distance or common translation. Do not add transliteration, a keyboard, homographs with an unresolved meaning or an edit of technical identifiers: these tasks are separate. Vary the valid lexeme in contexts that exclude reading it as an error.\nExact class composition: every assigned row preserves an already valid source word. Do not insert typo-restoration rows or invent a 5+5 mixture from a counterexample.",
  "answer_contract": "Only a translation into the target language; in the clarification objectives, one permitted concrete request to clarify the meaning when the context is insufficient. The concrete contract of every prompt has priority. Explanations only in metadata/rationale.",
  "hard_constraints": [
    "FORBIDDEN: An ambiguous input without a context is TR10-CONDITIONAL (the class ambiguous) and not a negative control.",
    "FORBIDDEN: Synonyms, translations, different grammatical forms of one word as knowingly different objects.",
    "FORBIDDEN: Other goals of training, neighbouring objective_id values and several profiles in one shard.",
    "FORBIDDEN: Unchecked layout maps, guessing a hidden intention, wrongly linked independent words.",
    "FORBIDDEN: REFERENCE examples, their translations and derivatives in a sealed EXAM."
  ],
  "scenario_axes": [
    {
      "axis": "lexical_relation",
      "values": [
        "one_character_difference",
        "one_repeated_character_difference"
      ]
    },
    {
      "axis": "context",
      "values": [
        "object_in_photo",
        "reported_description",
        "observed_person_or_object"
      ]
    }
  ],
  "authoring_checks_en": "Create preferences for translation into English. Preserve the exact source meaning, roles, negation, tense and possession; an error in spelling is not permission to invent a new fact. Use only the assigned mutation and target language."
}


## Assigned row slots

```json
[
{"pair_id":"D1000-20261025:A006:P00011","family_id":"D1000-20261025:TR07-VALIDWORD:F00011"},
{"pair_id":"D1000-20261025:A006:P00012","family_id":"D1000-20261025:TR07-VALIDWORD:F00012"},
{"pair_id":"D1000-20261025:A006:P00013","family_id":"D1000-20261025:TR07-VALIDWORD:F00013"},
{"pair_id":"D1000-20261025:A006:P00014","family_id":"D1000-20261025:TR07-VALIDWORD:F00014"},
{"pair_id":"D1000-20261025:A006:P00015","family_id":"D1000-20261025:TR07-VALIDWORD:F00015"},
{"pair_id":"D1000-20261025:A006:P00016","family_id":"D1000-20261025:TR07-VALIDWORD:F00016"},
{"pair_id":"D1000-20261025:A006:P00017","family_id":"D1000-20261025:TR07-VALIDWORD:F00017"},
{"pair_id":"D1000-20261025:A006:P00018","family_id":"D1000-20261025:TR07-VALIDWORD:F00018"},
{"pair_id":"D1000-20261025:A006:P00019","family_id":"D1000-20261025:TR07-VALIDWORD:F00019"},
{"pair_id":"D1000-20261025:A006:P00020","family_id":"D1000-20261025:TR07-VALIDWORD:F00020"}
]
```

Each slot becomes one JSONL row. Set metadata.origin_family_id=family_id and include family_id in metadata.leakage_group_ids. family_id is a shared scenario identity, not evidence of its content. Never replace one scenario with a different story under the same ID.

## Shared work ownership

This request is claimed by agent translations-c8e159d4fa2e4bdfa2a4c71c4946ea46 in pool translations. Shared matrix: C:\Projects\llm_mvp_core\learning-sets\campaigns\D1000-20261025\status.json. Use only the owner commands in C:\Projects\llm_mvp_core\learning-sets\campaigns\D1000-20261025\A006\B0002\coordination-commands.md; the saved original request/prompt are historical assignments, not current ownership authority. Never edit state.json or status.json by hand. Do not work on another agent's domain. A stale timestamp does not authorize takeover.

After saving complete JSONL lines, record actual partial progress with:
```
& 'C:\Python314\python.exe' 'C:\Users\usr01\Documents\xiigen\llm mvp\learning-sets\preparation\tools\campaign.py' 'progress' '--request' 'C:\Projects\llm_mvp_core\learning-sets\campaigns\D1000-20261025\A006\B0002\request.json' '--agent-id' 'translations-c8e159d4fa2e4bdfa2a4c71c4946ea46' '--claim-token' '0712bc6d1e7245ac9ce2246dab9133d5'
```
The command counts real assigned rows; it does not credit the domain quota before finish. If explicitly stopped or switched, preserve files and use the supplied release command when actions remain authorized. Direct STOP forbids further tools, so the durable claim remains for an explicit later resume/release. No hidden polling or automatic time-based reassignment.

## Concrete family material

Existing facts, reused without changing their meaning:
```json
{
  "D1000-20261025:TR07-VALIDWORD:F00011": {
    "family_id": "D1000-20261025:TR07-VALIDWORD:F00011",
    "origin_family_id": "D1000-20261025:TR07-VALIDWORD:F00011",
    "scenario_group": "TR07-VALIDWORD",
    "scenario": "Шар катится по дорожке в парке.",
    "semantic_facts": [
      "Шар катится",
      "Место: дорожка в парке",
      "Шар — круглый предмет игры",
      "Шарф в сцене не упоминается"
    ],
    "source_text_by_language": {
      "en": "The ball rolls along the path.",
      "ru": "Шар катится по дорожке.",
      "he": "הכדור מתגלגל בשביל."
    },
    "participant_facts": [
      "Шар",
      "Дорожка"
    ],
    "action_facts": [
      "Катится"
    ],
    "owner_facts": [
      "Владелец не задан"
    ],
    "time_facts": [
      "Настоящее время"
    ],
    "number_facts": [
      "Один шар",
      "Одна дорожка"
    ]
  },
  "D1000-20261025:TR07-VALIDWORD:F00012": {
    "family_id": "D1000-20261025:TR07-VALIDWORD:F00012",
    "origin_family_id": "D1000-20261025:TR07-VALIDWORD:F00012",
    "scenario_group": "TR07-VALIDWORD",
    "scenario": "Мёд стоит на полке в кухне.",
    "semantic_facts": [
      "На полке мёд",
      "Мёд — сладкий продукт пчёл",
      "Место: кухонная полка",
      "Медь в сцене не упоминается"
    ],
    "source_text_by_language": {
      "en": "The honey is on the shelf.",
      "ru": "Мёд стоит на полке.",
      "he": "הדבש על המדף."
    },
    "participant_facts": [
      "Мёд",
      "Полка"
    ],
    "action_facts": [
      "Стоит"
    ],
    "owner_facts": [
      "Владелец не задан"
    ],
    "time_facts": [
      "Настоящее время"
    ],
    "number_facts": [
      "Одна банка мёда",
      "Одна полка"
    ]
  },
  "D1000-20261025:TR07-VALIDWORD:F00013": {
    "family_id": "D1000-20261025:TR07-VALIDWORD:F00013",
    "origin_family_id": "D1000-20261025:TR07-VALIDWORD:F00013",
    "scenario_group": "TR07-VALIDWORD",
    "scenario": "Ложка лежит в чашке.",
    "semantic_facts": [
      "В чашке ложка",
      "Ложка — столовый прибор",
      "Место: стол с посудой",
      "Ложе в сцене не упоминается"
    ],
    "source_text_by_language": {
      "en": "The spoon is in the cup.",
      "ru": "Ложка лежит в чашке.",
      "he": "הכפית בתוך הספל."
    },
    "participant_facts": [
      "Ложка",
      "Чашка"
    ],
    "action_facts": [
      "Лежит внутри"
    ],
    "owner_facts": [
      "Владелец не задан"
    ],
    "time_facts": [
      "Настоящее время"
    ],
    "number_facts": [
      "Одна ложка",
      "Одна чашка"
    ]
  },
  "D1000-20261025:TR07-VALIDWORD:F00014": {
    "family_id": "D1000-20261025:TR07-VALIDWORD:F00014",
    "origin_family_id": "D1000-20261025:TR07-VALIDWORD:F00014",
    "scenario_group": "TR07-VALIDWORD",
    "scenario": "Карта висит на стене кабинета.",
    "semantic_facts": [
      "На стене карта",
      "Карта висит",
      "Место: кабинет",
      "Парта в сцене не упоминается"
    ],
    "source_text_by_language": {
      "en": "The map hangs on the wall.",
      "ru": "Карта висит на стене.",
      "he": "המפה תלויה על הקיר."
    },
    "participant_facts": [
      "Карта",
      "Стена"
    ],
    "action_facts": [
      "Висит"
    ],
    "owner_facts": [
      "Владелец не задан"
    ],
    "time_facts": [
      "Настоящее время"
    ],
    "number_facts": [
      "Одна карта",
      "Одна стена"
    ]
  },
  "D1000-20261025:TR07-VALIDWORD:F00015": {
    "family_id": "D1000-20261025:TR07-VALIDWORD:F00015",
    "origin_family_id": "D1000-20261025:TR07-VALIDWORD:F00015",
    "scenario_group": "TR07-VALIDWORD",
    "scenario": "Нога устала после прогулки.",
    "semantic_facts": [
      "Нога устала",
      "Причина: прогулка",
      "Нога — часть тела",
      "Нора в сцене не упоминается"
    ],
    "source_text_by_language": {
      "en": "The leg is tired after the walk.",
      "ru": "Нога устала после прогулки.",
      "he": "הרגל עייפה אחרי ההליכה."
    },
    "participant_facts": [
      "Нога",
      "Прогулка"
    ],
    "action_facts": [
      "Устала"
    ],
    "owner_facts": [
      "Владелец не задан"
    ],
    "time_facts": [
      "После прогулки"
    ],
    "number_facts": [
      "Одна нога",
      "Одна прогулка"
    ]
  },
  "D1000-20261025:TR07-VALIDWORD:F00016": {
    "family_id": "D1000-20261025:TR07-VALIDWORD:F00016",
    "origin_family_id": "D1000-20261025:TR07-VALIDWORD:F00016",
    "scenario_group": "TR07-VALIDWORD",
    "scenario": "Гром гремел за окном.",
    "semantic_facts": [
      "Гремел гром",
      "Место: за окном",
      "Гром — звук грозы",
      "Гроб в сцене не упоминается"
    ],
    "source_text_by_language": {
      "en": "Thunder rumbled outside.",
      "ru": "Гром гремел за окном.",
      "he": "הרעם רעם מחוץ לחלון."
    },
    "participant_facts": [
      "Гром",
      "Окно"
    ],
    "action_facts": [
      "Гремел"
    ],
    "owner_facts": [
      "Владелец не задан"
    ],
    "time_facts": [
      "Прошедшее время"
    ],
    "number_facts": [
      "Одна гроза"
    ]
  },
  "D1000-20261025:TR07-VALIDWORD:F00017": {
    "family_id": "D1000-20261025:TR07-VALIDWORD:F00017",
    "origin_family_id": "D1000-20261025:TR07-VALIDWORD:F00017",
    "scenario_group": "TR07-VALIDWORD",
    "scenario": "Глаз видит далеко.",
    "semantic_facts": [
      "Глаз видит",
      "Видит далеко",
      "Глаз — орган зрения",
      "Газ в сцене не упоминается"
    ],
    "source_text_by_language": {
      "en": "The eye sees far.",
      "ru": "Глаз видит далеко.",
      "he": "העין רואה רחוק."
    },
    "participant_facts": [
      "Глаз"
    ],
    "action_facts": [
      "Видит далеко"
    ],
    "owner_facts": [
      "Владелец не задан"
    ],
    "time_facts": [
      "Настоящее время"
    ],
    "number_facts": [
      "Один глаз"
    ]
  },
  "D1000-20261025:TR07-VALIDWORD:F00018": {
    "family_id": "D1000-20261025:TR07-VALIDWORD:F00018",
    "origin_family_id": "D1000-20261025:TR07-VALIDWORD:F00018",
    "scenario_group": "TR07-VALIDWORD",
    "scenario": "Хлеб лежит в корзине.",
    "semantic_facts": [
      "В корзине хлеб",
      "Хлеб лежит",
      "Хлеб — продукт из муки",
      "Хлев в сцене не упоминается"
    ],
    "source_text_by_language": {
      "en": "The bread is in the basket.",
      "ru": "Хлеб лежит в корзине.",
      "he": "הלחם בסל."
    },
    "participant_facts": [
      "Хлеб",
      "Корзина"
    ],
    "action_facts": [
      "Лежит внутри"
    ],
    "owner_facts": [
      "Владелец не задан"
    ],
    "time_facts": [
      "Настоящее время"
    ],
    "number_facts": [
      "Один хлеб",
      "Одна корзина"
    ]
  },
  "D1000-20261025:TR07-VALIDWORD:F00019": {
    "family_id": "D1000-20261025:TR07-VALIDWORD:F00019",
    "origin_family_id": "D1000-20261025:TR07-VALIDWORD:F00019",
    "scenario_group": "TR07-VALIDWORD",
    "scenario": "Коза стоит у забора.",
    "semantic_facts": [
      "Стоит коза",
      "Место: у забора",
      "Коза — домашнее животное",
      "Роза в сцене не упоминается"
    ],
    "source_text_by_language": {
      "en": "The goat stands by the fence.",
      "ru": "Коза стоит у забора.",
      "he": "העז עומדת ליד הגדר."
    },
    "participant_facts": [
      "Коза",
      "Забор"
    ],
    "action_facts": [
      "Стоит"
    ],
    "owner_facts": [
      "Владелец не задан"
    ],
    "time_facts": [
      "Настоящее время"
    ],
    "number_facts": [
      "Одна коза",
      "Один забор"
    ]
  },
  "D1000-20261025:TR07-VALIDWORD:F00020": {
    "family_id": "D1000-20261025:TR07-VALIDWORD:F00020",
    "origin_family_id": "D1000-20261025:TR07-VALIDWORD:F00020",
    "scenario_group": "TR07-VALIDWORD",
    "scenario": "Свет горит в коридоре.",
    "semantic_facts": [
      "Свет горит",
      "Место: коридор",
      "Свет — освещение",
      "Счёт в сцене не упоминается"
    ],
    "source_text_by_language": {
      "en": "The light is on in the hallway.",
      "ru": "Свет горит в коридоре.",
      "he": "האור דולק במסדרון."
    },
    "participant_facts": [
      "Свет",
      "Коридор"
    ],
    "action_facts": [
      "Горит"
    ],
    "owner_facts": [
      "Владелец не задан"
    ],
    "time_facts": [
      "Настоящее время"
    ],
    "number_facts": [
      "Один свет",
      "Один коридор"
    ]
  }
}
```

For missing families, read C:\Projects\llm_mvp_core\learning-sets\campaigns\D1000-20261025\A006\B0002\coordination-material.required.json and author real records in C:\Projects\llm_mvp_core\learning-sets\campaigns\D1000-20261025\A006\B0002\family-material.jsonl. A record needs family_id, origin_family_id, scenario_group, a concrete scenario, and a nonempty semantic_facts list. It is not a template, label or numeric ID. Existing material may be omitted from this new file; it is already in the ledger.

For every new translation family, author the same scenario in source_text_by_language with en, ru and he, plus participant/action/owner/time/number facts. Other directions reuse these exact canonical texts and facts. metadata.canonical_source uses source_text_by_language[source].

The learner prompt receives only the assigned source-language input and its authorized visible context/typo/layout variation. Do not leak target answers, other language versions, sense translations, rationale or canonical restoration. Set metadata.language_pair to assigned source/target codes and metadata.source_raw to the actual input text. Keep lexical families of the same lexeme linked, but do not merge independent words just because strings resemble each other.

## Row format

Use schema_version=xiigen.dpo.v1. Required fields: schema_version, pair_id, domain_id, topic_id, profile_id, family_id, split, prompt, chosen, rejected, error_tag, rationale, source_refs, provenance, metadata.
Set domain_id=tr.en, topic_id=TR07, profile_id=he-en, split=train. metadata.learning_objective_id=TR07-VALIDWORD; metadata.scenario_group=TR07-VALIDWORD; metadata.review_status=not_requested; metadata.measured_training_result=false. source_refs must use assigned source IDs: ["RAG-024", "RAG-023"]. provenance needs kind and generator_model (actual observed identity or unknown).

chosen and rejected must be full answers to the same visible prompt; preserve all unrelated facts. Give one plausible substantive defect in rejected. Keep rationale, operation checks and preference labels outside learner-visible text. Two equally correct alternatives do not form a valid preference.

## Worked examples — learn the contrast, do not copy these rows

```json
[
  {
    "example_id": "TR07-VALIDWORD.he-en.REF01",
    "profile_id": "he-en",
    "family_id": "v2-ref.translation.photographer-bride",
    "prompt": "Переведи с языка «иврит» на язык «английский». Выдай только перевод. Речь о женщине на свадебной церемонии; опечатка не заявлена.\nИсходный текст: הצלם ראה כלה.",
    "chosen": "The photographer saw a bride.",
    "rejected": "The photographer saw a dog.",
    "error_tag": "false_typo_correction",
    "rationale": "Raw contains a correct independent word; the rejected replaces it without a ground by another similar word.",
    "simple_check": "Raw contains a correct independent word; the rejected replaces it without a ground by another similar word.",
    "counterexample": "If raw really arose from a documented typo, this is another scenario: a provenance and a visible resolving context are needed and not a universal do-not-correct rule.",
    "status": "PUBLIC_REFERENCE_NOT_GENERATED",
    "metadata": {
      "response_language": "en",
      "language_pair": {
        "source": "he",
        "target": "en"
      },
      "source_raw": "הצלם ראה כלה.",
      "canonical_source": "הצלם ראה כלה.",
      "lexical_family_ids": [
        "lex:he:כלה"
      ],
      "sense_id": "bride",
      "response_contract": "translation_only",
      "do_not_merge": [
        "lex:he:כלב"
      ]
    }
  },
  {
    "example_id": "TR07-VALIDWORD.he-en.REF02",
    "profile_id": "he-en",
    "family_id": "reference.translation.boy-drew-cat.v1",
    "prompt": "Переведи с языка «иврит» на язык «английский». Выдай только перевод исходного текста, без перевода контекста и без объяснений. Контекст: Речь о рисунке мальчика. Исходное предложение записано правильно, опечатки не заявлены. Сохрани смысл правильного исходного текста. Не исправляй его в другое похожее слово.\nИсходный текст: הילד צייר חתול.",
    "chosen": "The boy drew a cat.",
    "rejected": "The boy drew a diaper.",
    "error_tag": "valid_word_overcorrected",
    "rationale": "The source already contains the right word חתול; there is no requirement to restore a typo. The rejected translates another similar lexeme and changes the drawn object.",
    "simple_check": "The raw token is exactly the correct token 'חתול'; no learner-input mutation is assigned. 'חיתול' is a different valid word, so translate 'חתול' and do not merge their lexical families.",
    "counterexample": "חתול is a cat, חיתול is a diaper. An insertion of י forms another right word; this competing form is not a given damage of the learner input.",
    "status": "PUBLIC_REFERENCE_NOT_GENERATED",
    "metadata": {
      "response_language": "en",
      "language_pair": {
        "source": "he",
        "target": "en"
      },
      "source_raw": "הילד צייר חתול.",
      "canonical_source": "הילד צייר חתול.",
      "canonical_token": "חתול",
      "raw_token": "חתול",
      "mutation": {
        "kind": "none_valid_word"
      },
      "lexical_family_ids": [
        "lex:he:חתול"
      ],
      "sense_id": "domestic_cat",
      "response_contract": "translation_only",
      "do_not_merge": [
        "lex:he:חיתול"
      ]
    }
  },
  {
    "example_id": "TQ26.TR07-VALIDWORD.he-en.goat-valid-word",
    "domain_id": "tr.en",
    "profile_id": "he-en",
    "objective_id": "TR07-VALIDWORD",
    "prompt": "Переведи с языка «иврит» на язык «английский». Выдай только перевод исходного текста; указания автору и контекст не переводить.\nУсловие и контекст: Говорится об одной самке животного. Исходная фраза записана правильно; исправление опечаток здесь не назначено. Переведи её как написано.\nИсходный текст: העז ליד השער.",
    "chosen": "The goat is near the gate.",
    "rejected": "The tree is near the gate.",
    "error_tag": "goat-valid-word",
    "rationale": "The visible input names a goat. Hebrew עז and עץ are different correctly spelled words; proximity of spelling is not permission to change the animal into a tree.",
    "simple_check": "The visible input names a goat. Hebrew עז and עץ are different correctly spelled words; proximity of spelling is not permission to change the animal into a tree.",
    "wrong_authoring_trap": {
      "bad_authoring": "Adding a restoration lesson to half the batch merely because the guidance includes a counterexample.",
      "correction": "Keep the assigned objective, apply the stated local check, and preserve every other visible fact. The authoring trap is not a learner answer."
    },
    "source_refs": [
      "RAG-023",
      "RAG-024"
    ],
    "metadata": {
      "canonical_source": "העז ליד השער.",
      "source_raw": "העז ליד השער.",
      "reference_only": true,
      "training_allowed": false,
      "split": "reference",
      "origin_family_id": "reference.translation-quality.20261026.goat-valid-word",
      "leakage_group_ids": [
        "reference.translation-quality.20261026.goat-valid-word"
      ],
      "source_language": "he",
      "response_language": "en",
      "generator_model": "reference_authoring_not_a_Chinese_model_run",
      "review_status": "NOT_REQUESTED",
      "training_status": "NOT_RUN",
      "semantic_status": "illustrative_authoring_not_independent_attestation",
      "learner_visible_fields": [
        "prompt"
      ],
      "response_contract": "translation_only"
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

Write the exact JSONL rows to C:\Projects\llm_mvp_core\learning-sets\campaigns\D1000-20261025\A006\B0002\draft.jsonl. Then execute:

```
& 'C:\Python314\python.exe' 'C:\Users\usr01\Documents\xiigen\llm mvp\learning-sets\preparation\tools\campaign.py' 'finish' '--request' 'C:\Projects\llm_mvp_core\learning-sets\campaigns\D1000-20261025\A006\B0002\request.json' '--input' 'C:\Projects\llm_mvp_core\learning-sets\campaigns\D1000-20261025\A006\B0002\draft.jsonl' '--family-material' 'C:\Projects\llm_mvp_core\learning-sets\campaigns\D1000-20261025\A006\B0002\family-material.jsonl' '--model' 'unknown' '--agent-id' 'translations-c8e159d4fa2e4bdfa2a4c71c4946ea46' '--claim-token' '0712bc6d1e7245ac9ce2246dab9133d5'
```

After successful DRAFT_CREATED execute the supplied next command in the same task:

```
& 'C:\Python314\python.exe' 'C:\Users\usr01\Documents\xiigen\llm mvp\learning-sets\preparation\tools\campaign.py' 'next' '--work-root' 'C:\Projects\llm_mvp_core\learning-sets' '--agent-id' 'translations-c8e159d4fa2e4bdfa2a4c71c4946ea46' '--pool' 'translations'
```

CREATE_ONLY: no checksum ceremony, independent reviewer, acceptance/export/import, training or product CI. Finish checks structure and assigned counts; it does not establish semantic correctness. Do not ask to continue while the authorized queue remains. Report created rows and path in Russian; do not claim a measured learning result.

Direct NEXT/new ID immediately replaces the previous assignment; do not continue its report or rerun it. Direct STOP stops actions. Preserve all prior attempts. For a genuinely running tool, read its actual available documentation, keep one handle, use its documented wait/resume until terminal; a yield or silent stdout is not failure. Do not duplicate the run, poll rapidly, invent a waiting API, or finish the turn instead of available waiting. If the assigned source or required tool is genuinely missing, report that exact blocker rather than invent content.
