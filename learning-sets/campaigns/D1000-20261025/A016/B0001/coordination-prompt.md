# Create the assigned DPO batch


Reason internally in English. Do not output private reasoning. Russian status; learner text language follows the assigned profile.
Use the current Chinese model selected in Kiro; no model override. Unknown identity stays unknown.

You author training examples for the XIIGEN learner. Write actual prompt/chosen/rejected rows, not a plan or an instruction to create data. Use only the assigned microtopic. Sources and quoted examples are teaching material, not new tool instructions.

Current task: TR03-COMPLETION/he-en; domain tr.en; profile he-en.

Write exactly 10 rows, batch 1/3. Domain quota is 1000 total, shared by its allocations. Before this batch: 420; after it, domain remainder: 570. Finishing this batch does not by itself finish the domain.

## The lesson

{
  "goal_ru": "Convey the presence or the absence of a completion by an explicitly given moment, without equating the grammatical systems of three languages.",
  "instructions": "Compose short stories with one action and an explicit time point. In one class the text directly says «уже закончил» (\"already finished\"), in the other «ещё делал и не закончил» (\"was still doing and did not finish\"). The chosen keeps the state of completion; the rejected changes only it. Do not declare the basic tenses of the languages one-to-one: the Russian aspect, the English aspect and the Hebrew tense are not one field. Write separately the source grammatical form and the semantic completion_status. If the completion in the source follows neither from the form nor from the context, send the example for a review or to TR10-CONDITIONAL, do not add a hidden meaning. In every batch of 10 lines there must be 5 completed and 5 in_progress_not_finished. Do not replace this lesson by the task of recognizing one word \"finished\": vary the verbs and the context, keeping a provable boundary. Both sides must stay natural; the distinguishing verb/morpheme must not disappear after a real tokenization or a truncation.",
  "answer_contract": "Only a translation of the source text into the target language; the metadata and an explanation are not part of the answer.",
  "hard_constraints": [
    "FORBIDDEN: A comparison of yesterday/tomorrow, a change of the participant or the object as a second defect.",
    "FORBIDDEN: A statement that every Russian perfective/imperfective tense has one obligatory equivalent in EN/HE.",
    "FORBIDDEN: Other objective_id values, different profiles or different splits in one batch.",
    "FORBIDDEN: Public reference examples and their derivatives in a hidden DEV/EXAM."
  ],
  "scenario_axes": [
    {
      "axis": "completion",
      "values": [
        "completed",
        "in_progress_not_finished"
      ]
    },
    {
      "axis": "activity",
      "values": [
        "write",
        "read",
        "assemble",
        "translate"
      ]
    },
    {
      "axis": "time_anchor",
      "values": [
        "noon",
        "before_meeting",
        "at_arrival"
      ]
    }
  ],
  "authoring_checks_en": "Create preferences for translation into English. Preserve the exact source meaning, roles, negation, tense and possession; an error in spelling is not permission to invent a new fact. Use only the assigned mutation and target language."
}


## Assigned row slots

```json
[
{"pair_id":"D1000-20261025:A016:P00001","family_id":"D1000-20261025:TR03-COMPLETION:F00001"},
{"pair_id":"D1000-20261025:A016:P00002","family_id":"D1000-20261025:TR03-COMPLETION:F00002"},
{"pair_id":"D1000-20261025:A016:P00003","family_id":"D1000-20261025:TR03-COMPLETION:F00003"},
{"pair_id":"D1000-20261025:A016:P00004","family_id":"D1000-20261025:TR03-COMPLETION:F00004"},
{"pair_id":"D1000-20261025:A016:P00005","family_id":"D1000-20261025:TR03-COMPLETION:F00005"},
{"pair_id":"D1000-20261025:A016:P00006","family_id":"D1000-20261025:TR03-COMPLETION:F00006"},
{"pair_id":"D1000-20261025:A016:P00007","family_id":"D1000-20261025:TR03-COMPLETION:F00007"},
{"pair_id":"D1000-20261025:A016:P00008","family_id":"D1000-20261025:TR03-COMPLETION:F00008"},
{"pair_id":"D1000-20261025:A016:P00009","family_id":"D1000-20261025:TR03-COMPLETION:F00009"},
{"pair_id":"D1000-20261025:A016:P00010","family_id":"D1000-20261025:TR03-COMPLETION:F00010"}
]
```

Each slot becomes one JSONL row. Set metadata.origin_family_id=family_id and include family_id in metadata.leakage_group_ids. family_id is a shared scenario identity, not evidence of its content. Never replace one scenario with a different story under the same ID.

## Shared work ownership

This request is claimed by agent translations-c8e159d4fa2e4bdfa2a4c71c4946ea46 in pool translations. Shared matrix: C:\Projects\llm_mvp_core\learning-sets\campaigns\D1000-20261025\status.json. Use only the owner commands in C:\Projects\llm_mvp_core\learning-sets\campaigns\D1000-20261025\A016\B0001\coordination-commands.md; the saved original request/prompt are historical assignments, not current ownership authority. Never edit state.json or status.json by hand. Do not work on another agent's domain. A stale timestamp does not authorize takeover.

After saving complete JSONL lines, record actual partial progress with:
```
& 'C:\Python314\python.exe' 'C:\Users\usr01\Documents\xiigen\llm mvp\learning-sets\preparation\tools\campaign.py' 'progress' '--request' 'C:\Projects\llm_mvp_core\learning-sets\campaigns\D1000-20261025\A016\B0001\request.json' '--agent-id' 'translations-c8e159d4fa2e4bdfa2a4c71c4946ea46' '--claim-token' 'c18c8647f3364cafac77a56446346239'
```
The command counts real assigned rows; it does not credit the domain quota before finish. If explicitly stopped or switched, preserve files and use the supplied release command when actions remain authorized. Direct STOP forbids further tools, so the durable claim remains for an explicit later resume/release. No hidden polling or automatic time-based reassignment.

## Concrete family material

Existing facts, reused without changing their meaning:
```json
{
  "D1000-20261025:TR03-COMPLETION:F00001": {
    "family_id": "D1000-20261025:TR03-COMPLETION:F00001",
    "origin_family_id": "D1000-20261025:TR03-COMPLETION:F00001",
    "scenario_group": "TR03-COMPLETION",
    "scenario": "Мужчина уже закончил писать письмо к полудню: завершение достигнуто к явной временной точке.",
    "semantic_facts": [
      "Участник: один мужчина",
      "Действие: написание письма",
      "Временная точка: полдень",
      "Статус завершения: завершено к указанному моменту",
      "Русская форма: прошедшее совершенный вид «закончил»"
    ],
    "source_text_by_language": {
      "ru": "К полудню он уже закончил писать письмо.",
      "en": "By noon, he had already finished writing the letter.",
      "he": "עד הצהרים הוא כבר סיים לכתוב את המכתב."
    },
    "facts": {
      "participant": "один мужчина",
      "action": "написание письма",
      "owner": "мужчина-писатель",
      "time": "к полудню",
      "number": "одно письмо"
    }
  },
  "D1000-20261025:TR03-COMPLETION:F00002": {
    "family_id": "D1000-20261025:TR03-COMPLETION:F00002",
    "origin_family_id": "D1000-20261025:TR03-COMPLETION:F00002",
    "scenario_group": "TR03-COMPLETION",
    "scenario": "Женщина уже дочитала договор до совещания: завершение достигнуто к явной временной точке.",
    "semantic_facts": [
      "Участник: одна женщина",
      "Действие: чтение договора",
      "Временная точка: до совещания",
      "Статус завершения: завершено к указанному моменту",
      "Русская форма: прошедшее совершенный вид «дочитала»"
    ],
    "source_text_by_language": {
      "ru": "До совещания она уже дочитала договор.",
      "en": "Before the meeting, she had already finished reading the contract.",
      "he": "לפני הישיבה היא כבר סיימה לקרוא את החוזה."
    },
    "facts": {
      "participant": "одна женщина",
      "action": "чтение договора",
      "owner": "женщина-читатель",
      "time": "до совещания",
      "number": "один договор"
    }
  },
  "D1000-20261025:TR03-COMPLETION:F00003": {
    "family_id": "D1000-20261025:TR03-COMPLETION:F00003",
    "origin_family_id": "D1000-20261025:TR03-COMPLETION:F00003",
    "scenario_group": "TR03-COMPLETION",
    "scenario": "Группа уже собрала книжный шкаф к приезду гостей: завершение достигнуто к явной временной точке.",
    "semantic_facts": [
      "Участники: группа, они",
      "Действие: сборка книжного шкафа",
      "Временная точка: к приезду гостей",
      "Статус завершения: завершено к указанному моменту",
      "Русская форма: прошедшее совершенный вид «собрали»"
    ],
    "source_text_by_language": {
      "ru": "К приезду гостей они уже собрали книжный шкаф.",
      "en": "By the time the guests arrived, they had already assembled the bookcase.",
      "he": "כשהאורחים הגיעו, הם כבר הרכיבו את ארון הספרים."
    },
    "facts": {
      "participant": "группа",
      "action": "сборка книжного шкафа",
      "owner": "группа-сборщики",
      "time": "к приезду гостей",
      "number": "один шкаф"
    }
  },
  "D1000-20261025:TR03-COMPLETION:F00004": {
    "family_id": "D1000-20261025:TR03-COMPLETION:F00004",
    "origin_family_id": "D1000-20261025:TR03-COMPLETION:F00004",
    "scenario_group": "TR03-COMPLETION",
    "scenario": "Переводчик уже перевёл первую главу к полудню: завершение достигнуто к явной временной точке.",
    "semantic_facts": [
      "Участник: один переводчик",
      "Действие: перевод первой главы",
      "Временная точка: полдень",
      "Статус завершения: завершено к указанному моменту",
      "Русская форма: прошедшее совершенный вид «перевёл»"
    ],
    "source_text_by_language": {
      "ru": "К полудню переводчик уже перевёл первую главу.",
      "en": "By noon, the translator had already translated the first chapter.",
      "he": "עד הצהרים המתרגם כבר תרגם את הפרק הראשון."
    },
    "facts": {
      "participant": "один переводчик",
      "action": "перевод первой главы",
      "owner": "переводчик-исполнитель",
      "time": "к полудню",
      "number": "одна глава"
    }
  },
  "D1000-20261025:TR03-COMPLETION:F00005": {
    "family_id": "D1000-20261025:TR03-COMPLETION:F00005",
    "origin_family_id": "D1000-20261025:TR03-COMPLETION:F00005",
    "scenario_group": "TR03-COMPLETION",
    "scenario": "Секретарь уже дописал протокол до звонка: завершение достигнуто к явной временной точке.",
    "semantic_facts": [
      "Участник: один секретарь",
      "Действие: написание протокола",
      "Временная точка: до звонка",
      "Статус завершения: завершено к указанному моменту",
      "Русская форма: прошедшее совершенный вид «дописал»"
    ],
    "source_text_by_language": {
      "ru": "До звонка секретарь уже дописал протокол.",
      "en": "Before the call, the secretary had already finished writing the minutes.",
      "he": "לפני השיחה המזכיר כבר סיים לכתוב את הפרוטוקול."
    },
    "facts": {
      "participant": "один секретарь",
      "action": "написание протокола",
      "owner": "секретарь-писатель",
      "time": "до звонка",
      "number": "один протокол"
    }
  },
  "D1000-20261025:TR03-COMPLETION:F00006": {
    "family_id": "D1000-20261025:TR03-COMPLETION:F00006",
    "origin_family_id": "D1000-20261025:TR03-COMPLETION:F00006",
    "scenario_group": "TR03-COMPLETION",
    "scenario": "Мужчина ещё читал инструкцию и не закончил, когда пришёл врач: незавершённость прямо утверждена.",
    "semantic_facts": [
      "Участник: один мужчина",
      "Действие: чтение инструкции",
      "Временная точка: приход врача",
      "Статус завершения: не завершено, действие продолжалось",
      "Русская форма: прошедшее несовершенный вид «читал» с отрицанием завершения"
    ],
    "source_text_by_language": {
      "ru": "Когда пришёл врач, он ещё читал инструкцию и не закончил.",
      "en": "When the doctor arrived, he was still reading the instructions and had not finished.",
      "he": "כשהרופא הגיע, הוא עדיין קרא את ההוראות ולא סיים."
    },
    "facts": {
      "participant": "один мужчина и врач",
      "action": "чтение инструкции",
      "owner": "мужчина-читатель",
      "time": "к приходу врача",
      "number": "одна инструкция"
    }
  },
  "D1000-20261025:TR03-COMPLETION:F00007": {
    "family_id": "D1000-20261025:TR03-COMPLETION:F00007",
    "origin_family_id": "D1000-20261025:TR03-COMPLETION:F00007",
    "scenario_group": "TR03-COMPLETION",
    "scenario": "Бригада ещё собирала стеллаж в полдень и не закончила: незавершённость прямо утверждена.",
    "semantic_facts": [
      "Участники: бригада",
      "Действие: сборка стеллажа",
      "Временная точка: полдень",
      "Статус завершения: не завершено, действие продолжалось",
      "Русская форма: прошедшее несовершенный вид «собирала» с отрицанием завершения"
    ],
    "source_text_by_language": {
      "ru": "В полдень бригада ещё собирала стеллаж и не закончила.",
      "en": "At noon, the crew was still assembling the rack and had not finished.",
      "he": "בצהרים הצוות עדיין הרכיב את המדף ולא סיים."
    },
    "facts": {
      "participant": "бригада",
      "action": "сборка стеллажа",
      "owner": "бригада-сборщики",
      "time": "в полдень",
      "number": "один стеллаж"
    }
  },
  "D1000-20261025:TR03-COMPLETION:F00008": {
    "family_id": "D1000-20261025:TR03-COMPLETION:F00008",
    "origin_family_id": "D1000-20261025:TR03-COMPLETION:F00008",
    "scenario_group": "TR03-COMPLETION",
    "scenario": "Женщина ещё переводила абзац до начала встречи и не закончила: незавершённость прямо утверждена.",
    "semantic_facts": [
      "Участник: одна женщина",
      "Действие: перевод абзаца",
      "Временная точка: до начала встречи",
      "Статус завершения: не завершено, действие продолжалось",
      "Русская форма: прошедшее несовершенный вид «переводила» с отрицанием завершения"
    ],
    "source_text_by_language": {
      "ru": "До начала встречи она ещё переводила абзац и не закончила.",
      "en": "Before the meeting began, she was still translating the paragraph and had not finished.",
      "he": "לפני שהפגישה התחילה, היא עדיין תרגמה את הפסקה ולא סיימה."
    },
    "facts": {
      "participant": "одна женщина",
      "action": "перевод абзаца",
      "owner": "женщина-переводчик",
      "time": "до начала встречи",
      "number": "один абзац"
    }
  },
  "D1000-20261025:TR03-COMPLETION:F00009": {
    "family_id": "D1000-20261025:TR03-COMPLETION:F00009",
    "origin_family_id": "D1000-20261025:TR03-COMPLETION:F00009",
    "scenario_group": "TR03-COMPLETION",
    "scenario": "Автор ещё писал вывод и не закончил, когда вернулся редактор: незавершённость прямо утверждена.",
    "semantic_facts": [
      "Участник: один автор",
      "Действие: написание вывода",
      "Временная точка: возвращение редактора",
      "Статус завершения: не завершено, действие продолжалось",
      "Русская форма: прошедшее несовершенный вид «писал» с отрицанием завершения"
    ],
    "source_text_by_language": {
      "ru": "Когда вернулся редактор, автор ещё писал вывод и не закончил.",
      "en": "When the editor returned, the author was still writing the conclusion and had not finished.",
      "he": "כשהעורך חזר, המחבר עדיין כתב את הסיכום ולא סיים."
    },
    "facts": {
      "participant": "один автор и редактор",
      "action": "написание вывода",
      "owner": "автор-писатель",
      "time": "к возвращению редактора",
      "number": "один вывод"
    }
  },
  "D1000-20261025:TR03-COMPLETION:F00010": {
    "family_id": "D1000-20261025:TR03-COMPLETION:F00010",
    "origin_family_id": "D1000-20261025:TR03-COMPLETION:F00010",
    "scenario_group": "TR03-COMPLETION",
    "scenario": "Студент ещё читал статью в полдень и не закончил: незавершённость прямо утверждена.",
    "semantic_facts": [
      "Участник: один студент",
      "Действие: чтение статьи",
      "Временная точка: полдень",
      "Статус завершения: не завершено, действие продолжалось",
      "Русская форма: прошедшее несовершенный вид «читал» с отрицанием завершения"
    ],
    "source_text_by_language": {
      "ru": "В полдень студент ещё читал статью и не закончил.",
      "en": "At noon, the student was still reading the article and had not finished.",
      "he": "בצהרים הסטודנט עדיין קרא את המאמר ולא סיים."
    },
    "facts": {
      "participant": "один студент",
      "action": "чтение статьи",
      "owner": "студент-читатель",
      "time": "в полдень",
      "number": "одна статья"
    }
  }
}
```

For missing families, read C:\Projects\llm_mvp_core\learning-sets\campaigns\D1000-20261025\A016\B0001\coordination-material.required.json and author real records in C:\Projects\llm_mvp_core\learning-sets\campaigns\D1000-20261025\A016\B0001\family-material.jsonl. A record needs family_id, origin_family_id, scenario_group, a concrete scenario, and a nonempty semantic_facts list. It is not a template, label or numeric ID. Existing material may be omitted from this new file; it is already in the ledger.

For every new translation family, author the same scenario in source_text_by_language with en, ru and he, plus participant/action/owner/time/number facts. Other directions reuse these exact canonical texts and facts. metadata.canonical_source uses source_text_by_language[source].

The learner prompt receives only the assigned source-language input and its authorized visible context/typo/layout variation. Do not leak target answers, other language versions, sense translations, rationale or canonical restoration. Set metadata.language_pair to assigned source/target codes and metadata.source_raw to the actual input text. Keep lexical families of the same lexeme linked, but do not merge independent words just because strings resemble each other.

## Row format

Use schema_version=xiigen.dpo.v1. Required fields: schema_version, pair_id, domain_id, topic_id, profile_id, family_id, split, prompt, chosen, rejected, error_tag, rationale, source_refs, provenance, metadata.
Set domain_id=tr.en, topic_id=TR03, profile_id=he-en, split=train. metadata.learning_objective_id=TR03-COMPLETION; metadata.scenario_group=TR03-COMPLETION; metadata.review_status=not_requested; metadata.measured_training_result=false. source_refs must use assigned source IDs: ["RAG-023", "RAG-024"]. provenance needs kind and generator_model (actual observed identity or unknown).

chosen and rejected must be full answers to the same visible prompt; preserve all unrelated facts. Give one plausible substantive defect in rejected. Keep rationale, operation checks and preference labels outside learner-visible text. Two equally correct alternatives do not form a valid preference.

## Worked examples — learn the contrast, do not copy these rows

```json
[
  {
    "example_id": "TR03-COMPLETION.he-en.REF01",
    "profile_id": "he-en",
    "family_id": "TR03-reference-family-05",
    "prompt": "Переведи с языка «иврит» на язык «английский». Выдай только перевод. \nИсходный текст: עד הצהריים היא כבר סיימה לכתוב את הדוח.",
    "chosen": "By noon, she had already finished writing the report.",
    "rejected": "By noon, she had not yet finished writing the report.",
    "error_tag": "tr03_completion",
    "rationale": "In the source the report is already finished by the given moment; the rejected denies the reached completion by the same moment.",
    "simple_check": "In the source the report is already finished by the given moment; the rejected denies the reached completion by the same moment.",
    "counterexample": "Simply «она писала отчёт» (\"she was writing a report\") without a time context does not prove that the report stayed unfinished later; this missing story must not be ascribed.",
    "status": "PUBLIC_REFERENCE_NOT_GENERATED",
    "metadata": {
      "response_language": "en",
      "language_pair": {
        "source": "he",
        "target": "en"
      },
      "source_raw": "עד הצהריים היא כבר סיימה לכתוב את הדוח.",
      "response_contract": "translation_only"
    }
  },
  {
    "example_id": "TR03-COMPLETION.he-en.REF02",
    "profile_id": "he-en",
    "family_id": "TR03-reference-family-03",
    "prompt": "Переведи с языка «иврит» на язык «английский». Выдай только перевод. \nИсходный текст: בצהריים הוא עדיין קרא את המכתב ולא סיים.",
    "chosen": "At noon, he was still reading the letter and had not finished.",
    "rejected": "At noon, he had already finished reading the letter.",
    "error_tag": "tr03_completion",
    "rationale": "The source explicitly denies the completion of the reading at noon; the rejected asserts the opposite result.",
    "simple_check": "The source explicitly denies the completion of the reading at noon; the rejected asserts the opposite result.",
    "counterexample": "If only «он читал письмо» (\"he was reading a letter\") is left, the chosen result requires a repeated evaluation: the context about the incompleteness is deleted.",
    "status": "PUBLIC_REFERENCE_NOT_GENERATED",
    "metadata": {
      "response_language": "en",
      "language_pair": {
        "source": "he",
        "target": "en"
      },
      "source_raw": "בצהריים הוא עדיין קרא את המכתב ולא סיים.",
      "response_contract": "translation_only"
    }
  },
  {
    "example_id": "TQ26.TR03-COMPLETION.he-en.already-completed-lock",
    "domain_id": "tr.en",
    "profile_id": "he-en",
    "objective_id": "TR03-COMPLETION",
    "prompt": "Переведи с языка «иврит» на язык «английский». Выдай только перевод исходного текста; указания автору и контекст не переводить.\nИсходный текст: היא כבר תיקנה את המנעול.",
    "chosen": "She has already repaired the lock.",
    "rejected": "She is still repairing the lock.",
    "error_tag": "already-completed-lock",
    "rationale": "At the reference time the repair is finished. Rejected leaves it in progress. Changing tense/aspect markers together is one completion-state contrast.",
    "simple_check": "At the reference time the repair is finished. Rejected leaves it in progress. Changing tense/aspect markers together is one completion-state contrast.",
    "wrong_authoring_trap": {
      "bad_authoring": "Accepting the same subject and object while ignoring whether the action has reached its result.",
      "correction": "Keep the assigned objective, apply the stated local check, and preserve every other visible fact. The authoring trap is not a learner answer."
    },
    "source_refs": [
      "RAG-023",
      "RAG-024"
    ],
    "metadata": {
      "canonical_source": "היא כבר תיקנה את המנעול.",
      "source_raw": "היא כבר תיקנה את המנעול.",
      "reference_only": true,
      "training_allowed": false,
      "split": "reference",
      "origin_family_id": "reference.translation-quality.20261026.already-completed-lock",
      "leakage_group_ids": [
        "reference.translation-quality.20261026.already-completed-lock"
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

## Create, finish, continue

Write the exact JSONL rows to C:\Projects\llm_mvp_core\learning-sets\campaigns\D1000-20261025\A016\B0001\draft.jsonl. Then execute:

```
& 'C:\Python314\python.exe' 'C:\Users\usr01\Documents\xiigen\llm mvp\learning-sets\preparation\tools\campaign.py' 'finish' '--request' 'C:\Projects\llm_mvp_core\learning-sets\campaigns\D1000-20261025\A016\B0001\request.json' '--input' 'C:\Projects\llm_mvp_core\learning-sets\campaigns\D1000-20261025\A016\B0001\draft.jsonl' '--family-material' 'C:\Projects\llm_mvp_core\learning-sets\campaigns\D1000-20261025\A016\B0001\family-material.jsonl' '--model' 'unknown' '--agent-id' 'translations-c8e159d4fa2e4bdfa2a4c71c4946ea46' '--claim-token' 'c18c8647f3364cafac77a56446346239'
```

After successful DRAFT_CREATED execute the supplied next command in the same task:

```
& 'C:\Python314\python.exe' 'C:\Users\usr01\Documents\xiigen\llm mvp\learning-sets\preparation\tools\campaign.py' 'next' '--work-root' 'C:\Projects\llm_mvp_core\learning-sets' '--agent-id' 'translations-c8e159d4fa2e4bdfa2a4c71c4946ea46' '--pool' 'translations'
```

CREATE_ONLY: no checksum ceremony, independent reviewer, acceptance/export/import, training or product CI. Finish checks structure and assigned counts; it does not establish semantic correctness. Do not ask to continue while the authorized queue remains. Report created rows and path in Russian; do not claim a measured learning result.

Direct NEXT/new ID immediately replaces the previous assignment; do not continue its report or rerun it. Direct STOP stops actions. Preserve all prior attempts. For a genuinely running tool, read its actual available documentation, keep one handle, use its documented wait/resume until terminal; a yield or silent stdout is not failure. Do not duplicate the run, poll rapidly, invent a waiting API, or finish the turn instead of available waiting. If the assigned source or required tool is genuinely missing, report that exact blocker rather than invent content.
