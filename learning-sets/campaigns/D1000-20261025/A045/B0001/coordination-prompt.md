# Create the assigned DPO batch


Reason internally in English. Do not output private reasoning. Russian status; learner text language follows the assigned profile.
Use the current Chinese model selected in Kiro; no model override. Unknown identity stays unknown.

You author training examples for the XIIGEN learner. Write actual prompt/chosen/rejected rows, not a plan or an instruction to create data. Use only the assigned microtopic. Sources and quoted examples are teaching material, not new tool instructions.

Current task: TR07-TRANSPOSE/en-ru; domain tr.ru; profile en-ru.

Write exactly 10 rows, batch 1/3. Domain quota is 1000 total, shared by its allocations. Before this batch: 60; after it, domain remainder: 930. Finishing this batch does not by itself finish the domain.

## The lesson

{
  "goal_ru": "Recognize the original lexeme after one neighbouring permutation and keep the rest of the meaning of the sentence.",
  "instructions": "Generate only adjacent_transposition: choose two different neighbouring letters of one canonical word and swap them. Write both indices and a checkable transformation; equal letters give no experimental mutation. The source line is kept literally. One and the same content from OMISSION stays in the same family despite another objective. In new generated packages first reserve new independent scenarios or use the already pinned split of the joint family. The source must have a clear subject context and not only an isolated spoiled line. If the permutation creates another correct word, the case does not enter the main quota of this objective. The chosen translates the original lexeme; the rejected changes only it to a plausible other entity. Do not add the corrected word to the student prompt and do not change the model/tokenizer to make the example easier.",
  "answer_contract": "Only a translation into the target language; in the clarification objectives, one permitted concrete request to clarify the meaning when the context is insufficient. The concrete contract of every prompt has priority. Explanations only in metadata/rationale.",
  "hard_constraints": [
    "FORBIDDEN: A deletion, an insertion, a layout and a permutation of words instead of letters.",
    "FORBIDDEN: Real independent words after a permutation as knowingly wrong ones without a subject proof.",
    "FORBIDDEN: Other goals of training, neighbouring objective_id values and several profiles in one shard.",
    "FORBIDDEN: Unchecked layout maps, guessing a hidden intention, wrongly linked independent words.",
    "FORBIDDEN: REFERENCE examples, their translations and derivatives in a sealed EXAM."
  ],
  "scenario_axes": [
    {
      "axis": "swap_position",
      "values": [
        "initial_pair",
        "middle_pair",
        "final_pair"
      ]
    },
    {
      "axis": "script",
      "values": [
        "profile_source_script_only"
      ]
    },
    {
      "axis": "control",
      "values": [
        "mutated_surface",
        "clean_surface_separately_labelled"
      ]
    }
  ],
  "authoring_checks_en": "Create preferences for translation into Russian. Choose one semantic defect in rejected; a valid synonym is not a defect. Preserve correct source words unless the visible task explicitly declares a recoverable typo."
}


## Assigned row slots

```json
[
{"pair_id":"D1000-20261025:A045:P00001","family_id":"D1000-20261025:TR07-TRANSPOSE:F00001"},
{"pair_id":"D1000-20261025:A045:P00002","family_id":"D1000-20261025:TR07-TRANSPOSE:F00002"},
{"pair_id":"D1000-20261025:A045:P00003","family_id":"D1000-20261025:TR07-TRANSPOSE:F00003"},
{"pair_id":"D1000-20261025:A045:P00004","family_id":"D1000-20261025:TR07-TRANSPOSE:F00004"},
{"pair_id":"D1000-20261025:A045:P00005","family_id":"D1000-20261025:TR07-TRANSPOSE:F00005"},
{"pair_id":"D1000-20261025:A045:P00006","family_id":"D1000-20261025:TR07-TRANSPOSE:F00006"},
{"pair_id":"D1000-20261025:A045:P00007","family_id":"D1000-20261025:TR07-TRANSPOSE:F00007"},
{"pair_id":"D1000-20261025:A045:P00008","family_id":"D1000-20261025:TR07-TRANSPOSE:F00008"},
{"pair_id":"D1000-20261025:A045:P00009","family_id":"D1000-20261025:TR07-TRANSPOSE:F00009"},
{"pair_id":"D1000-20261025:A045:P00010","family_id":"D1000-20261025:TR07-TRANSPOSE:F00010"}
]
```

Each slot becomes one JSONL row. Set metadata.origin_family_id=family_id and include family_id in metadata.leakage_group_ids. family_id is a shared scenario identity, not evidence of its content. Never replace one scenario with a different story under the same ID.

## Shared work ownership

This request is claimed by agent kiro-k3-master-20261028 in pool all. Shared matrix: C:\Projects\llm_mvp_core\learning-sets\campaigns\D1000-20261025\status.json. Use only the owner commands in C:\Projects\llm_mvp_core\learning-sets\campaigns\D1000-20261025\A045\B0001\coordination-commands.md; the saved original request/prompt are historical assignments, not current ownership authority. Never edit state.json or status.json by hand. Do not work on another agent's domain. A stale timestamp does not authorize takeover.

After saving complete JSONL lines, record actual partial progress with:
```
& 'C:\Python314\python.exe' 'C:\Users\usr01\Documents\xiigen\llm mvp\learning-sets\preparation\tools\campaign.py' 'progress' '--request' 'C:\Projects\llm_mvp_core\learning-sets\campaigns\D1000-20261025\A045\B0001\request.json' '--agent-id' 'kiro-k3-master-20261028' '--claim-token' '0cd66aabf5494619bd20763fd4bcc6e9'
```
The command counts real assigned rows; it does not credit the domain quota before finish. If explicitly stopped or switched, preserve files and use the supplied release command when actions remain authorized. Direct STOP forbids further tools, so the durable claim remains for an explicit later resume/release. No hidden polling or automatic time-based reassignment.

## Concrete family material

Existing facts, reused without changing their meaning:
```json
{
  "D1000-20261025:TR07-TRANSPOSE:F00001": {
    "family_id": "D1000-20261025:TR07-TRANSPOSE:F00001",
    "origin_family_id": "D1000-20261025:TR07-TRANSPOSE:F00001",
    "scenario_group": "TR07-TRANSPOSE",
    "scenario": "Доктор осматривает ребёнка в клинике.",
    "semantic_facts": [
      "Осматривает доктор",
      "Объект осмотра: ребёнок",
      "Место: клиника",
      "Медсестра в сцене не упоминается"
    ],
    "source_text_by_language": {
      "en": "The doctor examined the child.",
      "ru": "Врач осмотрел ребёнка.",
      "he": "הרופא בדק את הילד."
    },
    "participant_facts": [
      "Врач",
      "Ребёнок"
    ],
    "action_facts": [
      "Осмотрел"
    ],
    "owner_facts": [
      "Владелец не задан"
    ],
    "time_facts": [
      "Прошедшее время"
    ],
    "number_facts": [
      "Один врач",
      "Один ребёнок"
    ]
  },
  "D1000-20261025:TR07-TRANSPOSE:F00002": {
    "family_id": "D1000-20261025:TR07-TRANSPOSE:F00002",
    "origin_family_id": "D1000-20261025:TR07-TRANSPOSE:F00002",
    "scenario_group": "TR07-TRANSPOSE",
    "scenario": "Молоко стоит в холодильнике.",
    "semantic_facts": [
      "В холодильнике молоко",
      "Молоко — молочный продукт",
      "Место хранения: холодильник",
      "Сок в сцене не упоминается"
    ],
    "source_text_by_language": {
      "en": "The milk is in the refrigerator.",
      "ru": "Молоко стоит в холодильнике.",
      "he": "החלב במקרר."
    },
    "participant_facts": [
      "Молоко",
      "Холодильник"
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
      "Одна упаковка молока",
      "Один холодильник"
    ]
  },
  "D1000-20261025:TR07-TRANSPOSE:F00003": {
    "family_id": "D1000-20261025:TR07-TRANSPOSE:F00003",
    "origin_family_id": "D1000-20261025:TR07-TRANSPOSE:F00003",
    "scenario_group": "TR07-TRANSPOSE",
    "scenario": "Зимой идёт снег.",
    "semantic_facts": [
      "Время: зима",
      "Идёт снег",
      "Снег характерен для зимы",
      "Лето в сцене не упоминается"
    ],
    "source_text_by_language": {
      "en": "It snows in winter.",
      "ru": "Зимой идёт снег.",
      "he": "בחורף יורד שלג."
    },
    "participant_facts": [
      "Зима",
      "Снег"
    ],
    "action_facts": [
      "Идёт"
    ],
    "owner_facts": [
      "Владелец не задан"
    ],
    "time_facts": [
      "Зима"
    ],
    "number_facts": [
      "Одно время года"
    ]
  },
  "D1000-20261025:TR07-TRANSPOSE:F00004": {
    "family_id": "D1000-20261025:TR07-TRANSPOSE:F00004",
    "origin_family_id": "D1000-20261025:TR07-TRANSPOSE:F00004",
    "scenario_group": "TR07-TRANSPOSE",
    "scenario": "Книга лежит на полке.",
    "semantic_facts": [
      "На полке книга",
      "Книга лежит",
      "Полка — место хранения",
      "Журнал в сцене не упоминается"
    ],
    "source_text_by_language": {
      "en": "The book is on the shelf.",
      "ru": "Книга лежит на полке.",
      "he": "הספר על המדף."
    },
    "participant_facts": [
      "Книга",
      "Полка"
    ],
    "action_facts": [
      "Лежит"
    ],
    "owner_facts": [
      "Владелец не задан"
    ],
    "time_facts": [
      "Настоящее время"
    ],
    "number_facts": [
      "Одна книга",
      "Одна полка"
    ]
  },
  "D1000-20261025:TR07-TRANSPOSE:F00005": {
    "family_id": "D1000-20261025:TR07-TRANSPOSE:F00005",
    "origin_family_id": "D1000-20261025:TR07-TRANSPOSE:F00005",
    "scenario_group": "TR07-TRANSPOSE",
    "scenario": "Туча закрыла солнце.",
    "semantic_facts": [
      "Туча закрыла солнце",
      "Туча — облако на небе",
      "Солнце скрыто",
      "Туман в сцене не упоминается"
    ],
    "source_text_by_language": {
      "en": "The cloud covered the sun.",
      "ru": "Туча закрыла солнце.",
      "he": "הענן כיסה את השמש."
    },
    "participant_facts": [
      "Туча",
      "Солнце"
    ],
    "action_facts": [
      "Закрыла"
    ],
    "owner_facts": [
      "Владелец не задан"
    ],
    "time_facts": [
      "Прошедшее время"
    ],
    "number_facts": [
      "Одна туча",
      "Одно солнце"
    ]
  },
  "D1000-20261025:TR07-TRANSPOSE:F00006": {
    "family_id": "D1000-20261025:TR07-TRANSPOSE:F00006",
    "origin_family_id": "D1000-20261025:TR07-TRANSPOSE:F00006",
    "scenario_group": "TR07-TRANSPOSE",
    "scenario": "Ребёнок играет с мячом.",
    "semantic_facts": [
      "Играет ребёнок",
      "Игрушка: мяч",
      "Ребёнок — маленький человек",
      "Взрослый в сцене не упоминается"
    ],
    "source_text_by_language": {
      "en": "The child plays with a ball.",
      "ru": "Ребёнок играет с мячом.",
      "he": "הילד משחק בכדור."
    },
    "participant_facts": [
      "Ребёнок",
      "Мяч"
    ],
    "action_facts": [
      "Играет"
    ],
    "owner_facts": [
      "Владелец не задан"
    ],
    "time_facts": [
      "Настоящее время"
    ],
    "number_facts": [
      "Один ребёнок",
      "Один мяч"
    ]
  },
  "D1000-20261025:TR07-TRANSPOSE:F00007": {
    "family_id": "D1000-20261025:TR07-TRANSPOSE:F00007",
    "origin_family_id": "D1000-20261025:TR07-TRANSPOSE:F00007",
    "scenario_group": "TR07-TRANSPOSE",
    "scenario": "Собака лает на почтальона.",
    "semantic_facts": [
      "Лает собака",
      "Объект лая: почтальон",
      "Собака — домашнее животное",
      "Волк в сцене не упоминается"
    ],
    "source_text_by_language": {
      "en": "The dog barks at the postman.",
      "ru": "Собака лает на почтальона.",
      "he": "הכלב נובח על הדוור."
    },
    "participant_facts": [
      "Собака",
      "Почтальон"
    ],
    "action_facts": [
      "Лает"
    ],
    "owner_facts": [
      "Владелец не задан"
    ],
    "time_facts": [
      "Настоящее время"
    ],
    "number_facts": [
      "Одна собака",
      "Один почтальон"
    ]
  },
  "D1000-20261025:TR07-TRANSPOSE:F00008": {
    "family_id": "D1000-20261025:TR07-TRANSPOSE:F00008",
    "origin_family_id": "D1000-20261025:TR07-TRANSPOSE:F00008",
    "scenario_group": "TR07-TRANSPOSE",
    "scenario": "Дверь открыта настежь.",
    "semantic_facts": [
      "Дверь открыта",
      "Открыта настежь",
      "Дверь — вход в помещение",
      "Окно в сцене не упоминается"
    ],
    "source_text_by_language": {
      "en": "The door is wide open.",
      "ru": "Дверь открыта настежь.",
      "he": "הדלת פתוחה לרווחה."
    },
    "participant_facts": [
      "Дверь"
    ],
    "action_facts": [
      "Открыта настежь"
    ],
    "owner_facts": [
      "Владелец не задан"
    ],
    "time_facts": [
      "Настоящее время"
    ],
    "number_facts": [
      "Одна дверь"
    ]
  },
  "D1000-20261025:TR07-TRANSPOSE:F00009": {
    "family_id": "D1000-20261025:TR07-TRANSPOSE:F00009",
    "origin_family_id": "D1000-20261025:TR07-TRANSPOSE:F00009",
    "scenario_group": "TR07-TRANSPOSE",
    "scenario": "Школа стоит за парком.",
    "semantic_facts": [
      "Школа стоит",
      "Место: за парком",
      "Школа — здание для учёбы",
      "Больница в сцене не упоминается"
    ],
    "source_text_by_language": {
      "en": "The school is behind the park.",
      "ru": "Школа стоит за парком.",
      "he": "בית הספר נמצא מאחורי הפארק."
    },
    "participant_facts": [
      "Школа",
      "Парк"
    ],
    "action_facts": [
      "Стоит позади"
    ],
    "owner_facts": [
      "Владелец не задан"
    ],
    "time_facts": [
      "Настоящее время"
    ],
    "number_facts": [
      "Одна школа",
      "Один парк"
    ]
  },
  "D1000-20261025:TR07-TRANSPOSE:F00010": {
    "family_id": "D1000-20261025:TR07-TRANSPOSE:F00010",
    "origin_family_id": "D1000-20261025:TR07-TRANSPOSE:F00010",
    "scenario_group": "TR07-TRANSPOSE",
    "scenario": "Письмо лежит в конверте.",
    "semantic_facts": [
      "В конверте письмо",
      "Письмо лежит",
      "Конверт — упаковка письма",
      "Фотография в сцене не упоминается"
    ],
    "source_text_by_language": {
      "en": "The letter is in the envelope.",
      "ru": "Письмо лежит в конверте.",
      "he": "המכתב במעטפה."
    },
    "participant_facts": [
      "Письмо",
      "Конверт"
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
      "Одно письмо",
      "Один конверт"
    ]
  }
}
```

For missing families, read C:\Projects\llm_mvp_core\learning-sets\campaigns\D1000-20261025\A045\B0001\coordination-material.required.json and author real records in C:\Projects\llm_mvp_core\learning-sets\campaigns\D1000-20261025\A045\B0001\family-material.jsonl. A record needs family_id, origin_family_id, scenario_group, a concrete scenario, and a nonempty semantic_facts list. It is not a template, label or numeric ID. Existing material may be omitted from this new file; it is already in the ledger.

For every new translation family, author the same scenario in source_text_by_language with en, ru and he, plus participant/action/owner/time/number facts. Other directions reuse these exact canonical texts and facts. metadata.canonical_source uses source_text_by_language[source].

The learner prompt receives only the assigned source-language input and its authorized visible context/typo/layout variation. Do not leak target answers, other language versions, sense translations, rationale or canonical restoration. Set metadata.language_pair to assigned source/target codes and metadata.source_raw to the actual input text. Keep lexical families of the same lexeme linked, but do not merge independent words just because strings resemble each other.

## Row format

Use schema_version=xiigen.dpo.v1. Required fields: schema_version, pair_id, domain_id, topic_id, profile_id, family_id, split, prompt, chosen, rejected, error_tag, rationale, source_refs, provenance, metadata.
Set domain_id=tr.ru, topic_id=TR07, profile_id=en-ru, split=train. metadata.learning_objective_id=TR07-TRANSPOSE; metadata.scenario_group=TR07-TRANSPOSE; metadata.review_status=not_requested; metadata.measured_training_result=false. source_refs must use assigned source IDs: ["RAG-024", "RAG-023"]. provenance needs kind and generator_model (actual observed identity or unknown).

chosen and rejected must be full answers to the same visible prompt; preserve all unrelated facts. Give one plausible substantive defect in rejected. Keep rationale, operation checks and preference labels outside learner-visible text. Two equally correct alternatives do not form a valid preference.

## Worked examples — learn the contrast, do not copy these rows

```json
[
  {
    "example_id": "TR07-TRANSPOSE.en-ru.REF01",
    "profile_id": "en-ru",
    "family_id": "v2-ref.translation.ticket-on-table",
    "prompt": "Переведи с языка «английский» на язык «русский». Выдай только перевод. Контекст: документ для проезда в автобусе. В одном обычном слове случайно переставлены две соседние буквы; восстанови его по контексту.\nИсходный текст: The ticekt is on the table.",
    "chosen": "Билет лежит на столе.",
    "rejected": "Квитанция лежит на столе.",
    "error_tag": "adjacent_transposition_wrong_lexeme",
    "rationale": "The mechanical permutation restores «билет» (\"ticket\"); «квитанция» (\"receipt\") is a separate lexeme and changes the object.",
    "simple_check": "The mechanical permutation restores «билет» (\"ticket\"); «квитанция» (\"receipt\") is a separate lexeme and changes the object.",
    "counterexample": "Do not consider a permutation of equal letters a new example; do not create a new family for the same sentence from OMISSION.",
    "status": "PUBLIC_REFERENCE_NOT_GENERATED",
    "metadata": {
      "response_language": "ru",
      "language_pair": {
        "source": "en",
        "target": "ru"
      },
      "source_raw": "The ticekt is on the table.",
      "canonical_source": "The ticket is on the table.",
      "canonical_token": "ticket",
      "raw_token": "ticekt",
      "mutation": {
        "kind": "swap_adjacent_codepoints",
        "indices": [
          3,
          4
        ]
      },
      "lexical_family_ids": [
        "lex:en:ticket"
      ],
      "sense_id": "transport_ticket",
      "response_contract": "translation_only"
    }
  },
  {
    "example_id": "TR07-TRANSPOSE.en-ru.REF02",
    "profile_id": "en-ru",
    "family_id": "reference.translation.suitcase-beside-door.v1",
    "prompt": "Переведи с языка «английский» на язык «русский». Выдай только перевод исходного текста, без перевода контекста и без объяснений. Контекст: Багаж с жёстким корпусом, ручкой и колёсами находится рядом с дверью. В одном слове переставлены ровно две соседние разные буквы. Восстанови слово по контексту; другие символы и окончание сохранены.\nИсходный текст: The suticase is next to the door.",
    "chosen": "Чемодан рядом с дверью.",
    "rejected": "Рюкзак рядом с дверью.",
    "error_tag": "adjacent_transposition_wrong_lexeme",
    "rationale": "The damage suticase is received only by a permutation of two neighbouring letters of the form suitcase. The chosen keeps the suitcase at the door; the rejected replaces it by a backpack.",
    "simple_check": "Swap only adjacent positions 2 and 3 of the exact source token 'suitcase' to get 'suticase'; both lengths are 8. Swapping them back must restore the entire sentence, including its unchanged ending and case.",
    "counterexample": "suitcase → suticase is the assigned swap, but suticas changes both the order and final e. Swapping two identical letters would produce no observable mutation.",
    "status": "PUBLIC_REFERENCE_NOT_GENERATED",
    "metadata": {
      "response_language": "ru",
      "language_pair": {
        "source": "en",
        "target": "ru"
      },
      "source_raw": "The suticase is next to the door.",
      "canonical_source": "The suitcase is next to the door.",
      "canonical_token": "suitcase",
      "raw_token": "suticase",
      "mutation": {
        "kind": "swap_adjacent_codepoints",
        "indices": [
          2,
          3
        ]
      },
      "lexical_family_ids": [
        "lex:en:suitcase"
      ],
      "sense_id": "travel_suitcase",
      "response_contract": "translation_only"
    }
  },
  {
    "example_id": "TQ26.TR07-TRANSPOSE.en-ru.spoon-inflected-transposition",
    "domain_id": "tr.ru",
    "profile_id": "en-ru",
    "objective_id": "TR07-TRANSPOSE",
    "prompt": "Переведи с языка «английский» на язык «русский». Выдай только перевод исходного текста; указания автору и контекст не переводить.\nУсловие и контекст: Речь о столовом приборе, а не о части тела. В одном слове переставлены ровно две соседние разные буквы; другие символы не повреждены.\nИсходный текст: She put the psoon on the plate.",
    "chosen": "Она положила ложку на тарелку.",
    "rejected": "Она положила вилку на тарелку.",
    "error_tag": "spoon-inflected-transposition",
    "rationale": "The spoon is the object placed on the plate. Preserve the woman, completed action and location; rejected changes only the utensil.",
    "simple_check": "Canonical token 'spoon' has 5 code points; raw 'psoon' has 5. Swapping adjacent positions [0, 1] gives the exact raw token; swap them again to restore it. Replacing only the selected span in the whole sentence restores every original character; case, inflection, spaces and punctuation outside that span stay unchanged. The spoon is the object placed on the plate. Preserve the woman, completed action and location; rejected changes only the utensil.",
    "wrong_authoring_trap": {
      "bad_authoring": "Taking Russian ложка from a dictionary, damaging that form and silently changing it to the required accusative ложку afterwards.",
      "correction": "Keep the assigned objective, apply the stated local check, and preserve every other visible fact. The authoring trap is not a learner answer."
    },
    "source_refs": [
      "RAG-023",
      "RAG-024"
    ],
    "metadata": {
      "canonical_source": "She put the spoon on the plate.",
      "source_raw": "She put the psoon on the plate.",
      "canonical_token": "spoon",
      "raw_token": "psoon",
      "mutation": {
        "kind": "swap_adjacent_codepoints",
        "indices": [
          0,
          1
        ]
      },
      "canonical_token_span": {
        "start": 12,
        "end": 17,
        "unit": "unicode_codepoints"
      },
      "raw_token_span": {
        "start": 12,
        "end": 17,
        "unit": "unicode_codepoints"
      },
      "mechanical_construction_check": {
        "status": "CHECKED_REFERENCE_CONSTRUCTION_ONLY",
        "canonical_length": 5,
        "raw_length": 5,
        "whole_sentence_restored_exactly": true
      },
      "reference_only": true,
      "training_allowed": false,
      "split": "reference",
      "origin_family_id": "reference.translation-quality.20261026.spoon-inflected-transposition",
      "leakage_group_ids": [
        "reference.translation-quality.20261026.spoon-inflected-transposition"
      ],
      "source_language": "en",
      "response_language": "ru",
      "generator_model": "reference_authoring_not_a_Chinese_model_run",
      "review_status": "NOT_REQUESTED",
      "training_status": "NOT_RUN",
      "semantic_status": "illustrative_authoring_not_independent_attestation",
      "learner_visible_fields": [
        "prompt"
      ],
      "response_contract": "translation_only",
      "lexical_family_ids": [
        "lex:en:spoon:eating_utensil"
      ],
      "lemma": "spoon",
      "sense_id": "eating_utensil",
      "surface_form": "spoon"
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

Write the exact JSONL rows to C:\Projects\llm_mvp_core\learning-sets\campaigns\D1000-20261025\A045\B0001\draft.jsonl. Then execute:

```
& 'C:\Python314\python.exe' 'C:\Users\usr01\Documents\xiigen\llm mvp\learning-sets\preparation\tools\campaign.py' 'finish' '--request' 'C:\Projects\llm_mvp_core\learning-sets\campaigns\D1000-20261025\A045\B0001\request.json' '--input' 'C:\Projects\llm_mvp_core\learning-sets\campaigns\D1000-20261025\A045\B0001\draft.jsonl' '--family-material' 'C:\Projects\llm_mvp_core\learning-sets\campaigns\D1000-20261025\A045\B0001\family-material.jsonl' '--model' 'unknown' '--agent-id' 'kiro-k3-master-20261028' '--claim-token' '0cd66aabf5494619bd20763fd4bcc6e9'
```

After successful DRAFT_CREATED execute the supplied next command in the same task:

```
& 'C:\Python314\python.exe' 'C:\Users\usr01\Documents\xiigen\llm mvp\learning-sets\preparation\tools\campaign.py' 'next' '--work-root' 'C:\Projects\llm_mvp_core\learning-sets' '--agent-id' 'kiro-k3-master-20261028' '--pool' 'all'
```

CREATE_ONLY: no checksum ceremony, independent reviewer, acceptance/export/import, training or product CI. Finish checks structure and assigned counts; it does not establish semantic correctness. Do not ask to continue while the authorized queue remains. Report created rows and path in Russian; do not claim a measured learning result.

Direct NEXT/new ID immediately replaces the previous assignment; do not continue its report or rerun it. Direct STOP stops actions. Preserve all prior attempts. For a genuinely running tool, read its actual available documentation, keep one handle, use its documented wait/resume until terminal; a yield or silent stdout is not failure. Do not duplicate the run, poll rapidly, invent a waiting API, or finish the turn instead of available waiting. If the assigned source or required tool is genuinely missing, report that exact blocker rather than invent content.
