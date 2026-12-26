# Create the assigned DPO batch


Reason internally in English. Do not output private reasoning. Russian status; learner text language follows the assigned profile.
Use the current Chinese model selected in Kiro; no model override. Unknown identity stays unknown.

You author training examples for the XIIGEN learner. Write actual prompt/chosen/rejected rows, not a plan or an instruction to create data. Use only the assigned microtopic. Sources and quoted examples are teaching material, not new tool instructions.

Current task: TR01-NEGATION-SCOPE/he-en; domain tr.en; profile he-en.

Write exactly 10 rows, batch 3/3. Domain quota is 1000 total, shared by its allocations. Before this batch: 320; after it, domain remainder: 670. Finishing this batch does not by itself finish the domain.

## The lesson

{
  "goal_ru": "Keep which statement is negated: the message/promise as a whole or the nested action.",
  "instructions": "Compose new short phrases with exactly one negation and two semantic levels: «не сказал, что…» (\"did not say that…\") against «сказал, что не…» (\"said that … not\"), «не обещал сделать…» (\"did not promise to do…\") against «обещал не делать…» (\"promised not to do…\"). The chosen keeps the original scope of the negation; the rejected moves the same operator to another predicate. The time, the participants, the subject and the direction of the translation stay the same. Do not make the rejected a random opposite phrase: note negation_scope_expected and negation_scope_rejected in the metadata. The learner prompt must contain the whole source text and not only the word «не» (\"not\"). In a batch of 10 lines use 5 negations of the message/promise and 5 negations of the nested action, so that the model does not learn a constant position of the operator. These are two classes of one skill; new classes are not new domains. Do not include idioms with a double negation, modal prohibitions, jokes or irony into this micro-goal. Do not justify the preference by a large divergence of tokens: a change of the place of one negation is sufficient if it changes the statement.",
  "answer_contract": "Only a translation of the source text into the target language; the metadata and an explanation are not part of the answer.",
  "hard_constraints": [
    "FORBIDDEN: The aspect of the verb, the number of participants, the layout and typos as additional defects.",
    "FORBIDDEN: A double negation, ambiguous modal constructions and intonation without a written context.",
    "FORBIDDEN: Other objective_id values, different profiles or different splits in one batch.",
    "FORBIDDEN: Public reference examples and their derivatives in a hidden DEV/EXAM."
  ],
  "scenario_axes": [
    {
      "axis": "predicate",
      "values": [
        "say",
        "promise"
      ]
    },
    {
      "axis": "scope",
      "values": [
        "matrix_predicate",
        "embedded_predicate"
      ]
    },
    {
      "axis": "context_length",
      "values": [
        "one_sentence",
        "two_short_sentences"
      ]
    }
  ],
  "authoring_checks_en": "Create preferences for translation into English. Preserve the exact source meaning, roles, negation, tense and possession; an error in spelling is not permission to invent a new fact. Use only the assigned mutation and target language."
}


## Assigned row slots

```json
[
{"pair_id":"D1000-20261025:A012:P00021","family_id":"D1000-20261025:TR01-NEGATION-SCOPE:F00021"},
{"pair_id":"D1000-20261025:A012:P00022","family_id":"D1000-20261025:TR01-NEGATION-SCOPE:F00022"},
{"pair_id":"D1000-20261025:A012:P00023","family_id":"D1000-20261025:TR01-NEGATION-SCOPE:F00023"},
{"pair_id":"D1000-20261025:A012:P00024","family_id":"D1000-20261025:TR01-NEGATION-SCOPE:F00024"},
{"pair_id":"D1000-20261025:A012:P00025","family_id":"D1000-20261025:TR01-NEGATION-SCOPE:F00025"},
{"pair_id":"D1000-20261025:A012:P00026","family_id":"D1000-20261025:TR01-NEGATION-SCOPE:F00026"},
{"pair_id":"D1000-20261025:A012:P00027","family_id":"D1000-20261025:TR01-NEGATION-SCOPE:F00027"},
{"pair_id":"D1000-20261025:A012:P00028","family_id":"D1000-20261025:TR01-NEGATION-SCOPE:F00028"},
{"pair_id":"D1000-20261025:A012:P00029","family_id":"D1000-20261025:TR01-NEGATION-SCOPE:F00029"},
{"pair_id":"D1000-20261025:A012:P00030","family_id":"D1000-20261025:TR01-NEGATION-SCOPE:F00030"}
]
```

Each slot becomes one JSONL row. Set metadata.origin_family_id=family_id and include family_id in metadata.leakage_group_ids. family_id is a shared scenario identity, not evidence of its content. Never replace one scenario with a different story under the same ID.

## Shared work ownership

This request is claimed by agent translations-c8e159d4fa2e4bdfa2a4c71c4946ea46 in pool translations. Shared matrix: C:\Projects\llm_mvp_core\learning-sets\campaigns\D1000-20261025\status.json. Use only the owner commands in C:\Projects\llm_mvp_core\learning-sets\campaigns\D1000-20261025\A012\B0003\coordination-commands.md; the saved original request/prompt are historical assignments, not current ownership authority. Never edit state.json or status.json by hand. Do not work on another agent's domain. A stale timestamp does not authorize takeover.

After saving complete JSONL lines, record actual partial progress with:
```
& 'C:\Python314\python.exe' 'C:\Users\usr01\Documents\xiigen\llm mvp\learning-sets\preparation\tools\campaign.py' 'progress' '--request' 'C:\Projects\llm_mvp_core\learning-sets\campaigns\D1000-20261025\A012\B0003\request.json' '--agent-id' 'translations-c8e159d4fa2e4bdfa2a4c71c4946ea46' '--claim-token' '88133fef474043c8a787aa367bf0ec24'
```
The command counts real assigned rows; it does not credit the domain quota before finish. If explicitly stopped or switched, preserve files and use the supplied release command when actions remain authorized. Direct STOP forbids further tools, so the durable claim remains for an explicit later resume/release. No hidden polling or automatic time-based reassignment.

## Concrete family material

Existing facts, reused without changing their meaning:
```json
{
  "D1000-20261025:TR01-NEGATION-SCOPE:F00021": {
    "family_id": "D1000-20261025:TR01-NEGATION-SCOPE:F00021",
    "origin_family_id": "D1000-20261025:TR01-NEGATION-SCOPE:F00021",
    "scenario_group": "TR01-NEGATION-SCOPE",
    "scenario": "Мужчина не сообщил об опоздании поезда: отрицание относится к сообщению, а не к опозданию.",
    "semantic_facts": [
      "Участник: один мужчина",
      "Действие: сообщить факт",
      "Вложенный факт: поезд опоздал, один поезд",
      "Время: прошедшее",
      "Отрицание относится к матричному предикату «не сказал»"
    ],
    "source_text_by_language": {
      "ru": "Он не сказал, что поезд опоздал.",
      "en": "He did not say that the train was late.",
      "he": "הוא לא אמר שהרכבת איחרה."
    },
    "facts": {
      "participant": "один мужчина",
      "action": "сообщение об опоздании поезда",
      "owner": "мужчина-сообщающий",
      "time": "прошедшее",
      "number": "один поезд"
    }
  },
  "D1000-20261025:TR01-NEGATION-SCOPE:F00022": {
    "family_id": "D1000-20261025:TR01-NEGATION-SCOPE:F00022",
    "origin_family_id": "D1000-20261025:TR01-NEGATION-SCOPE:F00022",
    "scenario_group": "TR01-NEGATION-SCOPE",
    "scenario": "Женщина сообщила о незапертости двери: отрицание относится к запертости, а не к сообщению.",
    "semantic_facts": [
      "Участник: одна женщина",
      "Действие: сообщить факт",
      "Вложенный факт: дверь не заперта, одна дверь",
      "Время: прошедшее",
      "Отрицание относится к вложенному предикату «не заперта»"
    ],
    "source_text_by_language": {
      "ru": "Она сказала, что дверь не заперта.",
      "en": "She said that the door was not locked.",
      "he": "היא אמרה שהדלת לא נעולה."
    },
    "facts": {
      "participant": "одна женщина",
      "action": "сообщение о незапертости двери",
      "owner": "женщина-сообщающая",
      "time": "прошедшее",
      "number": "одна дверь"
    }
  },
  "D1000-20261025:TR01-NEGATION-SCOPE:F00023": {
    "family_id": "D1000-20261025:TR01-NEGATION-SCOPE:F00023",
    "origin_family_id": "D1000-20261025:TR01-NEGATION-SCOPE:F00023",
    "scenario_group": "TR01-NEGATION-SCOPE",
    "scenario": "Группа не давала обещания ответить сразу: отрицание относится к обещанию, а не к ответу.",
    "semantic_facts": [
      "Участники: группа, мы",
      "Действие: обещание",
      "Вложенный факт: ответить сразу, один ответ",
      "Время обещания: прошедшее",
      "Отрицание относится к матричному предикату «не обещали»"
    ],
    "source_text_by_language": {
      "ru": "Мы не обещали ответить сразу.",
      "en": "We did not promise to answer immediately.",
      "he": "לא הבטחנו לענות מיד."
    },
    "facts": {
      "participant": "группа, мы",
      "action": "обещание ответить сразу",
      "owner": "группа-обещающая",
      "time": "прошедшее",
      "number": "один ответ"
    }
  },
  "D1000-20261025:TR01-NEGATION-SCOPE:F00024": {
    "family_id": "D1000-20261025:TR01-NEGATION-SCOPE:F00024",
    "origin_family_id": "D1000-20261025:TR01-NEGATION-SCOPE:F00024",
    "scenario_group": "TR01-NEGATION-SCOPE",
    "scenario": "Говорящий обещал не включать свет: отрицание относится к включению света, а не к обещанию.",
    "semantic_facts": [
      "Участник: один говорящий, я",
      "Действие: обещание",
      "Вложенный факт: не включать свет, один светильник",
      "Время обещания: прошедшее",
      "Отрицание относится к вложенному предикату «не включать»"
    ],
    "source_text_by_language": {
      "ru": "Я обещал не включать свет.",
      "en": "I promised not to turn on the light.",
      "he": "הבטחתי לא להדליק את האור."
    },
    "facts": {
      "participant": "один говорящий, я",
      "action": "обещание не включать свет",
      "owner": "говорящий-обещающий",
      "time": "прошедшее",
      "number": "один светильник"
    }
  },
  "D1000-20261025:TR01-NEGATION-SCOPE:F00025": {
    "family_id": "D1000-20261025:TR01-NEGATION-SCOPE:F00025",
    "origin_family_id": "D1000-20261025:TR01-NEGATION-SCOPE:F00025",
    "scenario_group": "TR01-NEGATION-SCOPE",
    "scenario": "Группа не сообщила о закрытии моста; добавлено нейтральное второе предложение об объезде.",
    "semantic_facts": [
      "Участники: группа, они",
      "Действие: сообщить факт",
      "Вложенный факт: мост закрыт, один мост",
      "Время: прошедшее; объезд займёт час",
      "Отрицание относится к матричному предикату «не сообщили»"
    ],
    "source_text_by_language": {
      "ru": "Они не сообщили, что мост закрыт. Объезд займёт час.",
      "en": "They did not report that the bridge was closed. The detour will take an hour.",
      "he": "הם לא הודיעו שהגשר סגור. העקיפה תיקח שעה."
    },
    "facts": {
      "participant": "группа, они",
      "action": "сообщение о закрытии моста",
      "owner": "группа-сообщающая",
      "time": "прошедшее; объезд час",
      "number": "один мост"
    }
  },
  "D1000-20261025:TR01-NEGATION-SCOPE:F00026": {
    "family_id": "D1000-20261025:TR01-NEGATION-SCOPE:F00026",
    "origin_family_id": "D1000-20261025:TR01-NEGATION-SCOPE:F00026",
    "scenario_group": "TR01-NEGATION-SCOPE",
    "scenario": "Мужчина сообщил о неоплате счёта: отрицание относится к оплате, а не к сообщению.",
    "semantic_facts": [
      "Участник: один мужчина",
      "Действие: сообщить факт",
      "Вложенный факт: счёт не оплачен, один счёт",
      "Время: прошедшее",
      "Отрицание относится к вложенному предикату «не оплачен»"
    ],
    "source_text_by_language": {
      "ru": "Он сказал, что счёт не оплачен.",
      "en": "He said that the bill had not been paid.",
      "he": "הוא אמר שהחשבון לא שולם."
    },
    "facts": {
      "participant": "один мужчина",
      "action": "сообщение о неоплате счёта",
      "owner": "мужчина-сообщающий",
      "time": "прошедшее",
      "number": "один счёт"
    }
  },
  "D1000-20261025:TR01-NEGATION-SCOPE:F00027": {
    "family_id": "D1000-20261025:TR01-NEGATION-SCOPE:F00027",
    "origin_family_id": "D1000-20261025:TR01-NEGATION-SCOPE:F00027",
    "scenario_group": "TR01-NEGATION-SCOPE",
    "scenario": "Женщина не давала обещания купить хлеб: отрицание относится к обещанию, а не к покупке.",
    "semantic_facts": [
      "Участник: одна женщина",
      "Действие: обещание",
      "Вложенный факт: купить хлеб, одна покупка",
      "Время обещания: прошедшее",
      "Отрицание относится к матричному предикату «не обещала»"
    ],
    "source_text_by_language": {
      "ru": "Она не обещала купить хлеб.",
      "en": "She did not promise to buy bread.",
      "he": "היא לא הבטיחה לקנות לחם."
    },
    "facts": {
      "participant": "одна женщина",
      "action": "обещание купить хлеб",
      "owner": "женщина-обещающая",
      "time": "прошедшее",
      "number": "одна покупка"
    }
  },
  "D1000-20261025:TR01-NEGATION-SCOPE:F00028": {
    "family_id": "D1000-20261025:TR01-NEGATION-SCOPE:F00028",
    "origin_family_id": "D1000-20261025:TR01-NEGATION-SCOPE:F00028",
    "scenario_group": "TR01-NEGATION-SCOPE",
    "scenario": "Группа обещала не занимать очередь: отрицание относится к заниманию очереди, а не к обещанию.",
    "semantic_facts": [
      "Участники: группа, мы",
      "Действие: обещание",
      "Вложенный факт: не занимать очередь, одна очередь",
      "Время обещания: прошедшее",
      "Отрицание относится к вложенному предикату «не занимать»"
    ],
    "source_text_by_language": {
      "ru": "Мы обещали не занимать очередь.",
      "en": "We promised not to hold the queue.",
      "he": "הבטחנו לא לשמור את התור."
    },
    "facts": {
      "participant": "группа, мы",
      "action": "обещание не занимать очередь",
      "owner": "группа-обещающая",
      "time": "прошедшее",
      "number": "одна очередь"
    }
  },
  "D1000-20261025:TR01-NEGATION-SCOPE:F00029": {
    "family_id": "D1000-20261025:TR01-NEGATION-SCOPE:F00029",
    "origin_family_id": "D1000-20261025:TR01-NEGATION-SCOPE:F00029",
    "scenario_group": "TR01-NEGATION-SCOPE",
    "scenario": "Мужчина не сообщил о потере ключа: отрицание относится к сообщению, а не к потере.",
    "semantic_facts": [
      "Участник: один мужчина",
      "Действие: сообщить факт",
      "Вложенный факт: ключ потерян, один ключ",
      "Время: прошедшее",
      "Отрицание относится к матричному предикату «не сказал»"
    ],
    "source_text_by_language": {
      "ru": "Он не сказал, что ключ потерян.",
      "en": "He did not say that the key had been lost.",
      "he": "הוא לא אמר שהמפתח אבד."
    },
    "facts": {
      "participant": "один мужчина",
      "action": "сообщение о потере ключа",
      "owner": "мужчина-сообщающий",
      "time": "прошедшее",
      "number": "один ключ"
    }
  },
  "D1000-20261025:TR01-NEGATION-SCOPE:F00030": {
    "family_id": "D1000-20261025:TR01-NEGATION-SCOPE:F00030",
    "origin_family_id": "D1000-20261025:TR01-NEGATION-SCOPE:F00030",
    "scenario_group": "TR01-NEGATION-SCOPE",
    "scenario": "Женщина сообщила о неисправности лифта; добавлено нейтральное второе предложение об открытой лестнице.",
    "semantic_facts": [
      "Участник: одна женщина",
      "Действие: сообщить факт",
      "Вложенный факт: лифт не работает, один лифт",
      "Время: прошедшее; лестница открыта",
      "Отрицание относится к вложенному предикату «не работает»"
    ],
    "source_text_by_language": {
      "ru": "Она сообщила, что лифт не работает. Лестница открыта.",
      "en": "She reported that the lift was not working. The staircase is open.",
      "he": "היא הודיעה שהמעלית לא עובדת. גרם המדרגות פתוח."
    },
    "facts": {
      "participant": "одна женщина",
      "action": "сообщение о неисправности лифта",
      "owner": "женщина-сообщающая",
      "time": "прошедшее",
      "number": "один лифт"
    }
  }
}
```

For missing families, read C:\Projects\llm_mvp_core\learning-sets\campaigns\D1000-20261025\A012\B0003\coordination-material.required.json and author real records in C:\Projects\llm_mvp_core\learning-sets\campaigns\D1000-20261025\A012\B0003\family-material.jsonl. A record needs family_id, origin_family_id, scenario_group, a concrete scenario, and a nonempty semantic_facts list. It is not a template, label or numeric ID. Existing material may be omitted from this new file; it is already in the ledger.

For every new translation family, author the same scenario in source_text_by_language with en, ru and he, plus participant/action/owner/time/number facts. Other directions reuse these exact canonical texts and facts. metadata.canonical_source uses source_text_by_language[source].

The learner prompt receives only the assigned source-language input and its authorized visible context/typo/layout variation. Do not leak target answers, other language versions, sense translations, rationale or canonical restoration. Set metadata.language_pair to assigned source/target codes and metadata.source_raw to the actual input text. Keep lexical families of the same lexeme linked, but do not merge independent words just because strings resemble each other.

## Row format

Use schema_version=xiigen.dpo.v1. Required fields: schema_version, pair_id, domain_id, topic_id, profile_id, family_id, split, prompt, chosen, rejected, error_tag, rationale, source_refs, provenance, metadata.
Set domain_id=tr.en, topic_id=TR01, profile_id=he-en, split=train. metadata.learning_objective_id=TR01-NEGATION-SCOPE; metadata.scenario_group=TR01-NEGATION-SCOPE; metadata.review_status=not_requested; metadata.measured_training_result=false. source_refs must use assigned source IDs: ["RAG-023", "RAG-024"]. provenance needs kind and generator_model (actual observed identity or unknown).

chosen and rejected must be full answers to the same visible prompt; preserve all unrelated facts. Give one plausible substantive defect in rejected. Keep rationale, operation checks and preference labels outside learner-visible text. Two equally correct alternatives do not form a valid preference.

## Worked examples — learn the contrast, do not copy these rows

```json
[
  {
    "example_id": "TR01-NEGATION-SCOPE.he-en.REF01",
    "profile_id": "he-en",
    "family_id": "v3-ref.translation.negation-report",
    "prompt": "Переведи с языка «иврит» на язык «английский». Выдай только перевод. \nИсходный текст: היא לא אמרה שהמכתב נשלח.",
    "chosen": "She did not say that the letter had been sent.",
    "rejected": "She said that the letter had not been sent.",
    "error_tag": "tr01_negation_scope",
    "rationale": "A negation of the message does not assert a message about the absence of sending. The rejected moves the negation from «сказала» (\"said\") to «отправлено» (\"sent\").",
    "simple_check": "A negation of the message does not assert a message about the absence of sending. The rejected moves the negation from «сказала» (\"said\") to «отправлено» (\"sent\").",
    "counterexample": "If the source really means «сказала, что письмо не отправлено» (\"said that the letter was not sent\"), the preference has to be reversed. The absence of a message by itself does not establish the fact of sending.",
    "status": "PUBLIC_REFERENCE_NOT_GENERATED",
    "metadata": {
      "response_language": "en",
      "language_pair": {
        "source": "he",
        "target": "en"
      },
      "source_raw": "היא לא אמרה שהמכתב נשלח.",
      "response_contract": "translation_only"
    }
  },
  {
    "example_id": "TR01-NEGATION-SCOPE.he-en.REF02",
    "profile_id": "he-en",
    "family_id": "v3-ref.translation.negation-promise",
    "prompt": "Переведи с языка «иврит» на язык «английский». Выдай только перевод. \nИсходный текст: לא הבטחנו לסיים היום.",
    "chosen": "We did not promise to finish today.",
    "rejected": "We promised not to finish today.",
    "error_tag": "tr01_negation_scope",
    "rationale": "Not giving a promise to finish and giving a promise not to finish are different obligations; in the rejected the negation belongs to the completion.",
    "simple_check": "Not giving a promise to finish and giving a promise not to finish are different obligations; in the rejected the negation belongs to the completion.",
    "counterexample": "Do not derive from the negation of a promise either the impossibility of the completion or a prohibition of the completion. The card does not train a legal interpretation of obligations.",
    "status": "PUBLIC_REFERENCE_NOT_GENERATED",
    "metadata": {
      "response_language": "en",
      "language_pair": {
        "source": "he",
        "target": "en"
      },
      "source_raw": "לא הבטחנו לסיים היום.",
      "response_contract": "translation_only"
    }
  },
  {
    "example_id": "TQ26.TR01-NEGATION-SCOPE.he-en.not-all-is-not-none",
    "domain_id": "tr.en",
    "profile_id": "he-en",
    "objective_id": "TR01-NEGATION-SCOPE",
    "prompt": "Переведи с языка «иврит» на язык «английский». Выдай только перевод исходного текста; указания автору и контекст не переводить.\nИсходный текст: לא כל הדלתות נעולות.",
    "chosen": "Not all doors are locked.",
    "rejected": "No doors are locked.",
    "error_tag": "not-all-is-not-none",
    "rationale": "Use the small counterexample [locked, unlocked]: 'not all locked' is true, while 'no doors locked' is false. The translation must allow this source-compatible situation.",
    "simple_check": "Use the small counterexample [locked, unlocked]: 'not all locked' is true, while 'no doors locked' is false. The translation must allow this source-compatible situation.",
    "wrong_authoring_trap": {
      "bad_authoring": "Equating 'not every' with 'none', or adding an unsupported assertion that at least one door is locked.",
      "correction": "Keep the assigned objective, apply the stated local check, and preserve every other visible fact. The authoring trap is not a learner answer."
    },
    "source_refs": [
      "RAG-023",
      "RAG-024"
    ],
    "metadata": {
      "canonical_source": "לא כל הדלתות נעולות.",
      "source_raw": "לא כל הדלתות נעולות.",
      "reference_only": true,
      "training_allowed": false,
      "split": "reference",
      "origin_family_id": "reference.translation-quality.20261026.not-all-is-not-none",
      "leakage_group_ids": [
        "reference.translation-quality.20261026.not-all-is-not-none"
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

Write the exact JSONL rows to C:\Projects\llm_mvp_core\learning-sets\campaigns\D1000-20261025\A012\B0003\draft.jsonl. Then execute:

```
& 'C:\Python314\python.exe' 'C:\Users\usr01\Documents\xiigen\llm mvp\learning-sets\preparation\tools\campaign.py' 'finish' '--request' 'C:\Projects\llm_mvp_core\learning-sets\campaigns\D1000-20261025\A012\B0003\request.json' '--input' 'C:\Projects\llm_mvp_core\learning-sets\campaigns\D1000-20261025\A012\B0003\draft.jsonl' '--family-material' 'C:\Projects\llm_mvp_core\learning-sets\campaigns\D1000-20261025\A012\B0003\family-material.jsonl' '--model' 'unknown' '--agent-id' 'translations-c8e159d4fa2e4bdfa2a4c71c4946ea46' '--claim-token' '88133fef474043c8a787aa367bf0ec24'
```

After successful DRAFT_CREATED execute the supplied next command in the same task:

```
& 'C:\Python314\python.exe' 'C:\Users\usr01\Documents\xiigen\llm mvp\learning-sets\preparation\tools\campaign.py' 'next' '--work-root' 'C:\Projects\llm_mvp_core\learning-sets' '--agent-id' 'translations-c8e159d4fa2e4bdfa2a4c71c4946ea46' '--pool' 'translations'
```

CREATE_ONLY: no checksum ceremony, independent reviewer, acceptance/export/import, training or product CI. Finish checks structure and assigned counts; it does not establish semantic correctness. Do not ask to continue while the authorized queue remains. Report created rows and path in Russian; do not claim a measured learning result.

Direct NEXT/new ID immediately replaces the previous assignment; do not continue its report or rerun it. Direct STOP stops actions. Preserve all prior attempts. For a genuinely running tool, read its actual available documentation, keep one handle, use its documented wait/resume until terminal; a yield or silent stdout is not failure. Do not duplicate the run, poll rapidly, invent a waiting API, or finish the turn instead of available waiting. If the assigned source or required tool is genuinely missing, report that exact blocker rather than invent content.
