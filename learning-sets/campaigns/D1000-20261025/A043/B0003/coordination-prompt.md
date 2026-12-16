# Create the assigned DPO batch


Reason internally in English. Do not output private reasoning. Russian status; learner text language follows the assigned profile.
Use the current Chinese model selected in Kiro; no model override. Unknown identity stays unknown.

You author training examples for the XIIGEN learner. Write actual prompt/chosen/rejected rows, not a plan or an instruction to create data. Use only the assigned microtopic. Sources and quoted examples are teaching material, not new tool instructions.

Current task: TR07-OMISSION/en-ru; domain tr.ru; profile en-ru.

Write exactly 10 rows, batch 3/3. Domain quota is 1000 total, shared by its allocations. Before this batch: 20; after it, domain remainder: 970. Finishing this batch does not by itself finish the domain.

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
  "authoring_checks_en": "Create preferences for translation into Russian. Choose one semantic defect in rejected; a valid synonym is not a defect. Preserve correct source words unless the visible task explicitly declares a recoverable typo."
}


## Assigned row slots

```json
[
{"pair_id":"D1000-20261025:A043:P00021","family_id":"D1000-20261025:TR07-OMISSION:F00021"},
{"pair_id":"D1000-20261025:A043:P00022","family_id":"D1000-20261025:TR07-OMISSION:F00022"},
{"pair_id":"D1000-20261025:A043:P00023","family_id":"D1000-20261025:TR07-OMISSION:F00023"},
{"pair_id":"D1000-20261025:A043:P00024","family_id":"D1000-20261025:TR07-OMISSION:F00024"},
{"pair_id":"D1000-20261025:A043:P00025","family_id":"D1000-20261025:TR07-OMISSION:F00025"},
{"pair_id":"D1000-20261025:A043:P00026","family_id":"D1000-20261025:TR07-OMISSION:F00026"},
{"pair_id":"D1000-20261025:A043:P00027","family_id":"D1000-20261025:TR07-OMISSION:F00027"},
{"pair_id":"D1000-20261025:A043:P00028","family_id":"D1000-20261025:TR07-OMISSION:F00028"},
{"pair_id":"D1000-20261025:A043:P00029","family_id":"D1000-20261025:TR07-OMISSION:F00029"},
{"pair_id":"D1000-20261025:A043:P00030","family_id":"D1000-20261025:TR07-OMISSION:F00030"}
]
```

Each slot becomes one JSONL row. Set metadata.origin_family_id=family_id and include family_id in metadata.leakage_group_ids. family_id is a shared scenario identity, not evidence of its content. Never replace one scenario with a different story under the same ID.

## Shared work ownership

This request is claimed by agent kiro-k3-master-20261028 in pool all. Shared matrix: C:\Projects\llm_mvp_core\learning-sets\campaigns\D1000-20261025\status.json. Use only the owner commands in C:\Projects\llm_mvp_core\learning-sets\campaigns\D1000-20261025\A043\B0003\coordination-commands.md; the saved original request/prompt are historical assignments, not current ownership authority. Never edit state.json or status.json by hand. Do not work on another agent's domain. A stale timestamp does not authorize takeover.

After saving complete JSONL lines, record actual partial progress with:
```
& 'C:\Python314\python.exe' 'C:\Users\usr01\Documents\xiigen\llm mvp\learning-sets\preparation\tools\campaign.py' 'progress' '--request' 'C:\Projects\llm_mvp_core\learning-sets\campaigns\D1000-20261025\A043\B0003\request.json' '--agent-id' 'kiro-k3-master-20261028' '--claim-token' 'd6d8467d98434358af518f0d019eaa30'
```
The command counts real assigned rows; it does not credit the domain quota before finish. If explicitly stopped or switched, preserve files and use the supplied release command when actions remain authorized. Direct STOP forbids further tools, so the durable claim remains for an explicit later resume/release. No hidden polling or automatic time-based reassignment.

## Concrete family material

Existing facts, reused without changing their meaning:
```json
{
  "D1000-20261025:TR07-OMISSION:F00021": {
    "family_id": "D1000-20261025:TR07-OMISSION:F00021",
    "origin_family_id": "D1000-20261025:TR07-OMISSION:F00021",
    "scenario_group": "TR07-OMISSION",
    "scenario": "Школьная доска полна предложений; учитель стирает их.",
    "semantic_facts": [
      "Доска полна предложений",
      "Учитель стирает их",
      "Доска — поверхность для письма на уроке",
      "Стена в сцене не упоминается"
    ],
    "source_text_by_language": {
      "en": "The board is full of sentences. The teacher is erasing it.",
      "ru": "Доска полна предложений. Учитель стирает их.",
      "he": "הלוח מלא משפטים. המורה מנקה אותו."
    },
    "participant_facts": [
      "Доска",
      "Учитель"
    ],
    "action_facts": [
      "Полна предложений",
      "Стирает"
    ],
    "owner_facts": [
      "Владелец не задан"
    ],
    "time_facts": [
      "Настоящее время"
    ],
    "number_facts": [
      "Одна доска",
      "Один учитель"
    ]
  },
  "D1000-20261025:TR07-OMISSION:F00022": {
    "family_id": "D1000-20261025:TR07-OMISSION:F00022",
    "origin_family_id": "D1000-20261025:TR07-OMISSION:F00022",
    "scenario_group": "TR07-OMISSION",
    "scenario": "Звезда сияет в небе.",
    "semantic_facts": [
      "Сияет звезда",
      "Место: небо",
      "Звезда светит ночью",
      "Луна в сцене не упоминается"
    ],
    "source_text_by_language": {
      "en": "The star shines in the sky.",
      "ru": "Звезда сияет в небе.",
      "he": "הכוכב זוהר בשמים."
    },
    "participant_facts": [
      "Звезда",
      "Небо"
    ],
    "action_facts": [
      "Сияет"
    ],
    "owner_facts": [
      "Владелец не задан"
    ],
    "time_facts": [
      "Ночь"
    ],
    "number_facts": [
      "Одна звезда",
      "Одно небо"
    ]
  },
  "D1000-20261025:TR07-OMISSION:F00023": {
    "family_id": "D1000-20261025:TR07-OMISSION:F00023",
    "origin_family_id": "D1000-20261025:TR07-OMISSION:F00023",
    "scenario_group": "TR07-OMISSION",
    "scenario": "Сахар в чае.",
    "semantic_facts": [
      "В чае сахар",
      "Сахар кладут в чай",
      "Напиток: чай",
      "Соль в сцене не упоминается"
    ],
    "source_text_by_language": {
      "en": "The sugar is in the tea.",
      "ru": "Сахар в чае.",
      "he": "הסוכר בתה."
    },
    "participant_facts": [
      "Сахар",
      "Чай"
    ],
    "action_facts": [
      "Находится в чае"
    ],
    "owner_facts": [
      "Владелец не задан"
    ],
    "time_facts": [
      "Настоящее время"
    ],
    "number_facts": [
      "Одна порция сахара",
      "Одна чашка чая"
    ]
  },
  "D1000-20261025:TR07-OMISSION:F00024": {
    "family_id": "D1000-20261025:TR07-OMISSION:F00024",
    "origin_family_id": "D1000-20261025:TR07-OMISSION:F00024",
    "scenario_group": "TR07-OMISSION",
    "scenario": "Библиотека сегодня тихая; студенты читают в ней.",
    "semantic_facts": [
      "Библиотека тихая сегодня",
      "Студенты читают в ней",
      "Библиотека — место для чтения",
      "Музей в сцене не упоминается"
    ],
    "source_text_by_language": {
      "en": "The library is quiet today. The students are reading in it.",
      "ru": "Библиотека сегодня тихая. Студенты читают в ней.",
      "he": "הספרייה שקטה היום. הסטודנטים קוראים בה."
    },
    "participant_facts": [
      "Библиотека",
      "Студенты"
    ],
    "action_facts": [
      "Тихая",
      "Читают"
    ],
    "owner_facts": [
      "Владелец не задан"
    ],
    "time_facts": [
      "Сегодня"
    ],
    "number_facts": [
      "Одна библиотека",
      "Несколько студентов"
    ]
  },
  "D1000-20261025:TR07-OMISSION:F00025": {
    "family_id": "D1000-20261025:TR07-OMISSION:F00025",
    "origin_family_id": "D1000-20261025:TR07-OMISSION:F00025",
    "scenario_group": "TR07-OMISSION",
    "scenario": "Город большой и шумный.",
    "semantic_facts": [
      "Город большой",
      "Город шумный",
      "Город — крупное поселение",
      "Деревня в сцене не упоминается"
    ],
    "source_text_by_language": {
      "en": "The city is big and noisy.",
      "ru": "Город большой и шумный.",
      "he": "העיר גדולה ורועשת."
    },
    "participant_facts": [
      "Город"
    ],
    "action_facts": [
      "Большой",
      "Шумный"
    ],
    "owner_facts": [
      "Владелец не задан"
    ],
    "time_facts": [
      "Настоящее время"
    ],
    "number_facts": [
      "Один город"
    ]
  },
  "D1000-20261025:TR07-OMISSION:F00026": {
    "family_id": "D1000-20261025:TR07-OMISSION:F00026",
    "origin_family_id": "D1000-20261025:TR07-OMISSION:F00026",
    "scenario_group": "TR07-OMISSION",
    "scenario": "Дом белый снаружи.",
    "semantic_facts": [
      "Дом белый",
      "Цвет виден снаружи",
      "Дом — здание для жилья",
      "Забор в сцене не упоминается"
    ],
    "source_text_by_language": {
      "en": "The house is white outside.",
      "ru": "Дом белый снаружи.",
      "he": "הבית לבן מבחוץ."
    },
    "participant_facts": [
      "Дом"
    ],
    "action_facts": [
      "Белый снаружи"
    ],
    "owner_facts": [
      "Владелец не задан"
    ],
    "time_facts": [
      "Настоящее время"
    ],
    "number_facts": [
      "Один дом"
    ]
  },
  "D1000-20261025:TR07-OMISSION:F00027": {
    "family_id": "D1000-20261025:TR07-OMISSION:F00027",
    "origin_family_id": "D1000-20261025:TR07-OMISSION:F00027",
    "scenario_group": "TR07-OMISSION",
    "scenario": "Деньги в кошельке; папа считает их.",
    "semantic_facts": [
      "Деньги в кошельке",
      "Папа считает их",
      "Деньги — купюры и монеты",
      "Чек в сцене не упоминается"
    ],
    "source_text_by_language": {
      "en": "The money is in the wallet. Dad is counting it.",
      "ru": "Деньги в кошельке. Папа считает их.",
      "he": "הכסף בארנק. אבא סופר אותו."
    },
    "participant_facts": [
      "Деньги",
      "Кошелёк",
      "Папа"
    ],
    "action_facts": [
      "Находятся в кошельке",
      "Считает"
    ],
    "owner_facts": [
      "Папа — владелец кошелька"
    ],
    "time_facts": [
      "Настоящее время"
    ],
    "number_facts": [
      "Один кошелёк"
    ]
  },
  "D1000-20261025:TR07-OMISSION:F00028": {
    "family_id": "D1000-20261025:TR07-OMISSION:F00028",
    "origin_family_id": "D1000-20261025:TR07-OMISSION:F00028",
    "scenario_group": "TR07-OMISSION",
    "scenario": "Ночь холодная; звёзды сияют.",
    "semantic_facts": [
      "Ночь холодная",
      "Звёзды сияют",
      "Ночью видны звёзды",
      "День в сцене не упоминается"
    ],
    "source_text_by_language": {
      "en": "The night is cold. The stars are shining.",
      "ru": "Ночь холодная. Звёзды сияют.",
      "he": "הלילה קר. הכוכבים זוהרים."
    },
    "participant_facts": [
      "Ночь",
      "Звёзды"
    ],
    "action_facts": [
      "Холодная",
      "Сияют"
    ],
    "owner_facts": [
      "Владелец не задан"
    ],
    "time_facts": [
      "Ночь"
    ],
    "number_facts": [
      "Одна ночь",
      "Несколько звёзд"
    ]
  },
  "D1000-20261025:TR07-OMISSION:F00029": {
    "family_id": "D1000-20261025:TR07-OMISSION:F00029",
    "origin_family_id": "D1000-20261025:TR07-OMISSION:F00029",
    "scenario_group": "TR07-OMISSION",
    "scenario": "Школьные задания сегодня трудные.",
    "semantic_facts": [
      "Задания трудные сегодня",
      "Задания — школьные упражнения",
      "Трудность оценивается учениками",
      "Уроки в сцене не упоминаются"
    ],
    "source_text_by_language": {
      "en": "The exercises are hard today.",
      "ru": "Задания сегодня трудные.",
      "he": "התרגילים קשים היום."
    },
    "participant_facts": [
      "Задания"
    ],
    "action_facts": [
      "Трудные"
    ],
    "owner_facts": [
      "Владелец не задан"
    ],
    "time_facts": [
      "Сегодня"
    ],
    "number_facts": [
      "Несколько заданий"
    ]
  },
  "D1000-20261025:TR07-OMISSION:F00030": {
    "family_id": "D1000-20261025:TR07-OMISSION:F00030",
    "origin_family_id": "D1000-20261025:TR07-OMISSION:F00030",
    "scenario_group": "TR07-OMISSION",
    "scenario": "Небо голубое; птицы летят высоко.",
    "semantic_facts": [
      "Небо голубое",
      "Птицы летят высоко",
      "Птицы летают в небе",
      "Море в сцене не упоминается"
    ],
    "source_text_by_language": {
      "en": "The sky is blue. The birds are flying high.",
      "ru": "Небо голубое. Птицы летят высоко.",
      "he": "השמים כחולים. הציפורים עפות גבוה."
    },
    "participant_facts": [
      "Небо",
      "Птицы"
    ],
    "action_facts": [
      "Голубое",
      "Летят высоко"
    ],
    "owner_facts": [
      "Владелец не задан"
    ],
    "time_facts": [
      "Настоящее время"
    ],
    "number_facts": [
      "Одно небо",
      "Несколько птиц"
    ]
  }
}
```

For missing families, read C:\Projects\llm_mvp_core\learning-sets\campaigns\D1000-20261025\A043\B0003\coordination-material.required.json and author real records in C:\Projects\llm_mvp_core\learning-sets\campaigns\D1000-20261025\A043\B0003\family-material.jsonl. A record needs family_id, origin_family_id, scenario_group, a concrete scenario, and a nonempty semantic_facts list. It is not a template, label or numeric ID. Existing material may be omitted from this new file; it is already in the ledger.

For every new translation family, author the same scenario in source_text_by_language with en, ru and he, plus participant/action/owner/time/number facts. Other directions reuse these exact canonical texts and facts. metadata.canonical_source uses source_text_by_language[source].

The learner prompt receives only the assigned source-language input and its authorized visible context/typo/layout variation. Do not leak target answers, other language versions, sense translations, rationale or canonical restoration. Set metadata.language_pair to assigned source/target codes and metadata.source_raw to the actual input text. Keep lexical families of the same lexeme linked, but do not merge independent words just because strings resemble each other.

## Row format

Use schema_version=xiigen.dpo.v1. Required fields: schema_version, pair_id, domain_id, topic_id, profile_id, family_id, split, prompt, chosen, rejected, error_tag, rationale, source_refs, provenance, metadata.
Set domain_id=tr.ru, topic_id=TR07, profile_id=en-ru, split=train. metadata.learning_objective_id=TR07-OMISSION; metadata.scenario_group=TR07-OMISSION; metadata.review_status=not_requested; metadata.measured_training_result=false. source_refs must use assigned source IDs: ["RAG-024", "RAG-023"]. provenance needs kind and generator_model (actual observed identity or unknown).

chosen and rejected must be full answers to the same visible prompt; preserve all unrelated facts. Give one plausible substantive defect in rejected. Keep rationale, operation checks and preference labels outside learner-visible text. Two equally correct alternatives do not form a valid preference.

## Worked examples — learn the contrast, do not copy these rows

```json
[
  {
    "example_id": "TR07-OMISSION.en-ru.REF01",
    "profile_id": "en-ru",
    "family_id": "v2-ref.translation.ticket-on-table",
    "prompt": "Переведи с языка «английский» на язык «русский». Выдай только перевод. Контекст: документ для проезда в автобусе. В одном обычном слове случайно пропущена ровно одна буква; восстанови его по контексту.\nИсходный текст: The tiket is on the table.",
    "chosen": "Билет лежит на столе.",
    "rejected": "Квитанция лежит на столе.",
    "error_tag": "single_deletion_wrong_lexeme",
    "rationale": "The omission of a letter in the word «билет» (\"ticket\") does not turn the document into a receipt; the other parts of the sentence are the same.",
    "simple_check": "The omission of a letter in the word «билет» (\"ticket\") does not turn the document into a receipt; the other parts of the sentence are the same.",
    "counterexample": "An independent word must not be taken and declared a typo without a visible ground; a new lexeme is not included in this family only by the edit distance.",
    "status": "PUBLIC_REFERENCE_NOT_GENERATED",
    "metadata": {
      "response_language": "ru",
      "language_pair": {
        "source": "en",
        "target": "ru"
      },
      "source_raw": "The tiket is on the table.",
      "canonical_source": "The ticket is on the table.",
      "canonical_token": "ticket",
      "raw_token": "tiket",
      "mutation": {
        "kind": "delete_one_codepoint",
        "index": 2
      },
      "lexical_family_ids": [
        "lex:en:ticket"
      ],
      "sense_id": "transport_ticket",
      "response_contract": "translation_only"
    }
  },
  {
    "example_id": "TR07-OMISSION.en-ru.REF02",
    "profile_id": "en-ru",
    "family_id": "reference.translation.newspaper-on-balcony.v1",
    "prompt": "Переведи с языка «английский» на язык «русский». Выдай только перевод исходного текста, без перевода контекста и без объяснений. Контекст: Бумажное периодическое издание с новостями находится на балконе. В одном слове пропущена ровно одна буква. Восстанови это слово по контексту; другие слова не меняй.\nИсходный текст: The newspper is on the balcony.",
    "chosen": "Газета на балконе.",
    "rejected": "Журнал на балконе.",
    "error_tag": "single_deletion_wrong_lexeme",
    "rationale": "In the source one letter is deleted from newspaper; the restoration keeps the newspaper and its position. The rejected replaces the newspaper by a magazine without changing the rest of the message.",
    "simple_check": "Delete code point 5 from 'newspaper': 9 characters become 8, giving 'newspper'. Reinsert the same character at that index to restore the entire original sentence, including case and punctuation.",
    "counterexample": "newspaper → newsqaper has the former length: this is a replacement of p by q and not a deletion. Such a case does not belong to this card.",
    "status": "PUBLIC_REFERENCE_NOT_GENERATED",
    "metadata": {
      "response_language": "ru",
      "language_pair": {
        "source": "en",
        "target": "ru"
      },
      "source_raw": "The newspper is on the balcony.",
      "canonical_source": "The newspaper is on the balcony.",
      "canonical_token": "newspaper",
      "raw_token": "newspper",
      "mutation": {
        "kind": "delete_one_codepoint",
        "index": 5
      },
      "lexical_family_ids": [
        "lex:en:newspaper"
      ],
      "sense_id": "newspaper",
      "response_contract": "translation_only"
    }
  },
  {
    "example_id": "TQ26.TR07-OMISSION.en-ru.envelope-one-deletion",
    "domain_id": "tr.ru",
    "profile_id": "en-ru",
    "objective_id": "TR07-OMISSION",
    "prompt": "Переведи с языка «английский» на язык «русский». Выдай только перевод исходного текста; указания автору и контекст не переводить.\nУсловие и контекст: Речь о почтовых принадлежностях. В одном выделенном слове пропущен ровно один Unicode code point; восстанови его, сохранив остальные слова.\nИсходный текст: The enelope is under the notebook.",
    "chosen": "Конверт под тетрадью.",
    "rejected": "Приглашение под тетрадью.",
    "error_tag": "envelope-one-deletion",
    "rationale": "Chosen preserves the mailed object's identity and its position. Rejected substitutes an invitation for the envelope; nothing authorizes that change.",
    "simple_check": "Canonical token 'envelope' has 8 code points; raw 'enelope' has 7. Deleting position 2 gives the exact raw token. Replacing only the selected span in the whole sentence restores every original character; case, inflection, spaces and punctuation outside that span stay unchanged. Chosen preserves the mailed object's identity and its position. Rejected substitutes an invitation for the envelope; nothing authorizes that change.",
    "wrong_authoring_trap": {
      "bad_authoring": "Checking length alone, or deleting from a dictionary lemma while using a different form in the sentence.",
      "correction": "Keep the assigned objective, apply the stated local check, and preserve every other visible fact. The authoring trap is not a learner answer."
    },
    "source_refs": [
      "RAG-023",
      "RAG-024"
    ],
    "metadata": {
      "canonical_source": "The envelope is under the notebook.",
      "source_raw": "The enelope is under the notebook.",
      "canonical_token": "envelope",
      "raw_token": "enelope",
      "mutation": {
        "kind": "delete_one_codepoint",
        "index": 2,
        "removed_codepoint": "v"
      },
      "canonical_token_span": {
        "start": 4,
        "end": 12,
        "unit": "unicode_codepoints"
      },
      "raw_token_span": {
        "start": 4,
        "end": 11,
        "unit": "unicode_codepoints"
      },
      "mechanical_construction_check": {
        "status": "CHECKED_REFERENCE_CONSTRUCTION_ONLY",
        "canonical_length": 8,
        "raw_length": 7,
        "whole_sentence_restored_exactly": true
      },
      "reference_only": true,
      "training_allowed": false,
      "split": "reference",
      "origin_family_id": "reference.translation-quality.20261026.envelope-one-deletion",
      "leakage_group_ids": [
        "reference.translation-quality.20261026.envelope-one-deletion"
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
        "lex:en:envelope:postal_container"
      ],
      "lemma": "envelope",
      "sense_id": "postal_container",
      "surface_form": "envelope"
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

Write the exact JSONL rows to C:\Projects\llm_mvp_core\learning-sets\campaigns\D1000-20261025\A043\B0003\draft.jsonl. Then execute:

```
& 'C:\Python314\python.exe' 'C:\Users\usr01\Documents\xiigen\llm mvp\learning-sets\preparation\tools\campaign.py' 'finish' '--request' 'C:\Projects\llm_mvp_core\learning-sets\campaigns\D1000-20261025\A043\B0003\request.json' '--input' 'C:\Projects\llm_mvp_core\learning-sets\campaigns\D1000-20261025\A043\B0003\draft.jsonl' '--family-material' 'C:\Projects\llm_mvp_core\learning-sets\campaigns\D1000-20261025\A043\B0003\family-material.jsonl' '--model' 'unknown' '--agent-id' 'kiro-k3-master-20261028' '--claim-token' 'd6d8467d98434358af518f0d019eaa30'
```

After successful DRAFT_CREATED execute the supplied next command in the same task:

```
& 'C:\Python314\python.exe' 'C:\Users\usr01\Documents\xiigen\llm mvp\learning-sets\preparation\tools\campaign.py' 'next' '--work-root' 'C:\Projects\llm_mvp_core\learning-sets' '--agent-id' 'kiro-k3-master-20261028' '--pool' 'all'
```

CREATE_ONLY: no checksum ceremony, independent reviewer, acceptance/export/import, training or product CI. Finish checks structure and assigned counts; it does not establish semantic correctness. Do not ask to continue while the authorized queue remains. Report created rows and path in Russian; do not claim a measured learning result.

Direct NEXT/new ID immediately replaces the previous assignment; do not continue its report or rerun it. Direct STOP stops actions. Preserve all prior attempts. For a genuinely running tool, read its actual available documentation, keep one handle, use its documented wait/resume until terminal; a yield or silent stdout is not failure. Do not duplicate the run, poll rapidly, invent a waiting API, or finish the turn instead of available waiting. If the assigned source or required tool is genuinely missing, report that exact blocker rather than invent content.
