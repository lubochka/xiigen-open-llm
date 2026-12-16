# Create the assigned DPO batch


Reason internally in English. Do not output private reasoning. Russian status; learner text language follows the assigned profile.
Use the current Chinese model selected in Kiro; no model override. Unknown identity stays unknown.

You author training examples for the XIIGEN learner. Write actual prompt/chosen/rejected rows, not a plan or an instruction to create data. Use only the assigned microtopic. Sources and quoted examples are teaching material, not new tool instructions.

Current task: TR03-EVENT-ORDER/he-en; domain tr.en; profile he-en.

Write exactly 10 rows, batch 1/2. Domain quota is 1000 total, shared by its allocations. Before this batch: 830; after it, domain remainder: 160. Finishing this batch does not by itself finish the domain.

## The lesson

{
  "goal_ru": "Keep the temporal link between two explicitly described events even when the order of the parts of the sentence differs from the order of the events.",
  "instructions": "Create short sentences with exactly two completed events and an explicit before/after, «до»/«после» (\"before\"/\"after\") or לפני/אחרי. The participants and the objects are named; a pronoun is admitted only with an unambiguous referent. In the learner prompt ask to keep which event was earlier. Chosen conveys the original sequence. Rejected changes only the temporal link to the opposite one: before↔after, «до»↔«после», לפני↔אחרי. Do not change the participants, the verbs, the numbers, the negation and the completion. The agreements necessary for natural grammar must stay right.\nFor a batch of 10 assigned scenarios use 5 with before/«до»/לפני and 5 with after/«после»/אחרי. Inside every class vary the main/subordinate part at the beginning or at the end; do not make the word order always equal to the chronology. This is one topic of a temporal link and not a mixing of domains. Do not use until/«пока не»/עד ש, the condition if, simultaneity, an intention or an uncompleted action: they have other meanings. Do not create a causal conclusion from a temporal order alone.\nSelf-check: separately write A and B; then \"earlier ___; later ___\" for source, chosen and rejected. Source and chosen must give one pair, rejected the reverse one. The paraphrase \"After A, B\"→\"B after A\" keeps A→B and therefore does not suit as a rejected. In the metadata event_order and rejected_event_order keep the order of the facts; they are not substituted into the learner input. Leave the wordings natural in the target language. The self-check is a part of the creation and not a separate review-gate and not a measurement of training.",
  "answer_contract": "Only a full translation of the source line into the target language; explanations and the author's self-check stay outside the learner prompt/chosen/rejected.",
  "hard_constraints": [
    "FORBIDDEN: A condition, a negation, until, simultaneity or incompleteness as a second factor.",
    "FORBIDDEN: A causal conclusion not set by the source.",
    "FORBIDDEN: Declaring a permutation of the parts of the sentence a semantic error if the temporal link is the former one.",
    "FORBIDDEN: Ambiguous pronouns or a change of the participant together with the connective.",
    "FORBIDDEN: Several directions, objectives or splits in one shard.",
    "FORBIDDEN: A hidden hint in rationale/metadata instead of a visible context.",
    "FORBIDDEN: Declaring an admissible synonym or translation a bad answer.",
    "FORBIDDEN: A separation of the translations and derivatives of one original plot between TRAIN/DEV/EXAM.",
    "FORBIDDEN: A transfer of public references and derivatives into a sealed DEV/EXAM."
  ],
  "scenario_axes": [
    {
      "axis": "connector",
      "values": [
        "before",
        "after"
      ]
    },
    {
      "axis": "clause_order",
      "values": [
        "main_first",
        "subordinate_first"
      ]
    },
    {
      "axis": "agent_count",
      "values": [
        "one_explicit_agent",
        "two_named_agents"
      ]
    }
  ],
  "authoring_checks_en": "Create preferences for translation into English. Preserve the exact source meaning, roles, negation, tense and possession; an error in spelling is not permission to invent a new fact. Use only the assigned mutation and target language."
}


## Assigned row slots

```json
[
{"pair_id":"D1000-20261025:A036:P00001","family_id":"D1000-20261025:TR03-EVENT-ORDER:F00001"},
{"pair_id":"D1000-20261025:A036:P00002","family_id":"D1000-20261025:TR03-EVENT-ORDER:F00002"},
{"pair_id":"D1000-20261025:A036:P00003","family_id":"D1000-20261025:TR03-EVENT-ORDER:F00003"},
{"pair_id":"D1000-20261025:A036:P00004","family_id":"D1000-20261025:TR03-EVENT-ORDER:F00004"},
{"pair_id":"D1000-20261025:A036:P00005","family_id":"D1000-20261025:TR03-EVENT-ORDER:F00005"},
{"pair_id":"D1000-20261025:A036:P00006","family_id":"D1000-20261025:TR03-EVENT-ORDER:F00006"},
{"pair_id":"D1000-20261025:A036:P00007","family_id":"D1000-20261025:TR03-EVENT-ORDER:F00007"},
{"pair_id":"D1000-20261025:A036:P00008","family_id":"D1000-20261025:TR03-EVENT-ORDER:F00008"},
{"pair_id":"D1000-20261025:A036:P00009","family_id":"D1000-20261025:TR03-EVENT-ORDER:F00009"},
{"pair_id":"D1000-20261025:A036:P00010","family_id":"D1000-20261025:TR03-EVENT-ORDER:F00010"}
]
```

Each slot becomes one JSONL row. Set metadata.origin_family_id=family_id and include family_id in metadata.leakage_group_ids. family_id is a shared scenario identity, not evidence of its content. Never replace one scenario with a different story under the same ID.

## Shared work ownership

This request is claimed by agent translations-c8e159d4fa2e4bdfa2a4c71c4946ea46 in pool translations. Shared matrix: C:\Projects\llm_mvp_core\learning-sets\campaigns\D1000-20261025\status.json. Use only the owner commands in C:\Projects\llm_mvp_core\learning-sets\campaigns\D1000-20261025\A036\B0001\coordination-commands.md; the saved original request/prompt are historical assignments, not current ownership authority. Never edit state.json or status.json by hand. Do not work on another agent's domain. A stale timestamp does not authorize takeover.

After saving complete JSONL lines, record actual partial progress with:
```
& 'C:\Python314\python.exe' 'C:\Users\usr01\Documents\xiigen\llm mvp\learning-sets\preparation\tools\campaign.py' 'progress' '--request' 'C:\Projects\llm_mvp_core\learning-sets\campaigns\D1000-20261025\A036\B0001\request.json' '--agent-id' 'translations-c8e159d4fa2e4bdfa2a4c71c4946ea46' '--claim-token' '3628b43a73a04541a93113984091c16e'
```
The command counts real assigned rows; it does not credit the domain quota before finish. If explicitly stopped or switched, preserve files and use the supplied release command when actions remain authorized. Direct STOP forbids further tools, so the durable claim remains for an explicit later resume/release. No hidden polling or automatic time-based reassignment.

## Concrete family material

Existing facts, reused without changing their meaning:
```json
{
  "D1000-20261025:TR03-EVENT-ORDER:F00001": {
    "family_id": "D1000-20261025:TR03-EVENT-ORDER:F00001",
    "origin_family_id": "D1000-20261025:TR03-EVENT-ORDER:F00001",
    "scenario_group": "TR03-EVENT-ORDER",
    "scenario": "Она сначала закрыла тетрадь, потом вышла из класса: раньше закрытие тетради, позже выход.",
    "semantic_facts": [
      "Участник: одна женщина",
      "Событие A: закрыла тетрадь",
      "Событие B: вышла из класса",
      "Порядок фактов: A раньше B, связка «до того, как»",
      "Оба события завершены, причинный вывод не добавляется"
    ],
    "source_text_by_language": {
      "ru": "Она закрыла тетрадь до того, как вышла из класса.",
      "en": "She closed the notebook before she left the classroom.",
      "he": "היא סגרה את המחברת לפני שיצאה מהכיתה."
    },
    "facts": {
      "participant": "одна женщина",
      "action": "закрытие тетради и выход",
      "owner": "женщина",
      "time": "прошедшее",
      "number": "одна тетрадь, один выход"
    }
  },
  "D1000-20261025:TR03-EVENT-ORDER:F00002": {
    "family_id": "D1000-20261025:TR03-EVENT-ORDER:F00002",
    "origin_family_id": "D1000-20261025:TR03-EVENT-ORDER:F00002",
    "scenario_group": "TR03-EVENT-ORDER",
    "scenario": "Хозяин сначала накрыл стол, потом пришёл гость: раньше накрытие стола, позже приход гостя.",
    "semantic_facts": [
      "Участники: хозяин и гость",
      "Событие A: хозяин накрыл стол",
      "Событие B: гость пришёл",
      "Порядок фактов: A раньше B, связка «до того как»",
      "Оба события завершены, причинный вывод не добавляется"
    ],
    "source_text_by_language": {
      "ru": "До того как пришёл гость, хозяин накрыл стол.",
      "en": "Before the guest arrived, the host set the table.",
      "he": "לפני שהאורח הגיע, בעל הבית כיסה את השולחן."
    },
    "facts": {
      "participant": "хозяин и гость",
      "action": "накрытие стола и приход",
      "owner": "хозяин",
      "time": "прошедшее",
      "number": "один стол, один гость"
    }
  },
  "D1000-20261025:TR03-EVENT-ORDER:F00003": {
    "family_id": "D1000-20261025:TR03-EVENT-ORDER:F00003",
    "origin_family_id": "D1000-20261025:TR03-EVENT-ORDER:F00003",
    "scenario_group": "TR03-EVENT-ORDER",
    "scenario": "Механик сначала проверил тормоза, потом клиент уехал: раньше проверка, позже отъезд.",
    "semantic_facts": [
      "Участники: механик и клиент",
      "Событие A: механик проверил тормоза",
      "Событие B: клиент уехал",
      "Порядок фактов: A раньше B, связка «до того, как»",
      "Оба события завершены, причинный вывод не добавляется"
    ],
    "source_text_by_language": {
      "ru": "Механик проверил тормоза до того, как клиент уехал.",
      "en": "The mechanic checked the brakes before the client left.",
      "he": "המכונאי בדק את הבלמים לפני שהלקוח נסע."
    },
    "facts": {
      "participant": "механик и клиент",
      "action": "проверка тормозов и отъезд",
      "owner": "механик",
      "time": "прошедшее",
      "number": "одна проверка, один отъезд"
    }
  },
  "D1000-20261025:TR03-EVENT-ORDER:F00004": {
    "family_id": "D1000-20261025:TR03-EVENT-ORDER:F00004",
    "origin_family_id": "D1000-20261025:TR03-EVENT-ORDER:F00004",
    "scenario_group": "TR03-EVENT-ORDER",
    "scenario": "Он сначала купил билет на вокзале, потом сел в поезд: раньше покупка, позже посадка.",
    "semantic_facts": [
      "Участник: один мужчина",
      "Событие A: купил билет на вокзале",
      "Событие B: сел в поезд",
      "Порядок фактов: A раньше B, связка «до того как»",
      "Оба события завершены, причинный вывод не добавляется"
    ],
    "source_text_by_language": {
      "ru": "До того как сесть в поезд, он купил билет на вокзале.",
      "en": "Before boarding the train, he bought the ticket at the station.",
      "he": "לפני העלייה לרכבת, הוא קנה את הכרטיס בתחנה."
    },
    "facts": {
      "participant": "один мужчина",
      "action": "покупка билета и посадка",
      "owner": "мужчина",
      "time": "прошедшее",
      "number": "один билет, один поезд"
    }
  },
  "D1000-20261025:TR03-EVENT-ORDER:F00005": {
    "family_id": "D1000-20261025:TR03-EVENT-ORDER:F00005",
    "origin_family_id": "D1000-20261025:TR03-EVENT-ORDER:F00005",
    "scenario_group": "TR03-EVENT-ORDER",
    "scenario": "Медсестра сначала измерила температуру, потом врач вошёл в палату: раньше измерение, позже вход врача.",
    "semantic_facts": [
      "Участники: медсестра и врач",
      "Событие A: медсестра измерила температуру",
      "Событие B: врач вошёл в палату",
      "Порядок фактов: A раньше B, связка «до того, как»",
      "Оба события завершены, причинный вывод не добавляется"
    ],
    "source_text_by_language": {
      "ru": "Медсестра измерила температуру до того, как врач вошёл в палату.",
      "en": "The nurse measured the temperature before the doctor entered the ward.",
      "he": "האחות מדדה את החום לפני שהרופא נכנס לחדר החולים."
    },
    "facts": {
      "participant": "медсестра и врач",
      "action": "измерение температуры и вход",
      "owner": "медсестра",
      "time": "прошедшее",
      "number": "одно измерение, один вход"
    }
  },
  "D1000-20261025:TR03-EVENT-ORDER:F00006": {
    "family_id": "D1000-20261025:TR03-EVENT-ORDER:F00006",
    "origin_family_id": "D1000-20261025:TR03-EVENT-ORDER:F00006",
    "scenario_group": "TR03-EVENT-ORDER",
    "scenario": "Сначала дождь кончился, потом дети вышли во двор: раньше конец дождя, позже выход детей.",
    "semantic_facts": [
      "Участники: дети",
      "Событие A: дождь кончился",
      "Событие B: дети вышли во двор",
      "Порядок фактов: A раньше B, связка «после того как»",
      "Оба события завершены, причинный вывод не добавляется"
    ],
    "source_text_by_language": {
      "ru": "После того как дождь кончился, дети вышли во двор.",
      "en": "After the rain ended, the children went out to the yard.",
      "he": "אחרי שהגשם נגמר, הילדים יצאו לחצר."
    },
    "facts": {
      "participant": "группа детей",
      "action": "конец дождя и выход",
      "owner": "дети",
      "time": "прошедшее",
      "number": "один дождь, один выход"
    }
  },
  "D1000-20261025:TR03-EVENT-ORDER:F00007": {
    "family_id": "D1000-20261025:TR03-EVENT-ORDER:F00007",
    "origin_family_id": "D1000-20261025:TR03-EVENT-ORDER:F00007",
    "scenario_group": "TR03-EVENT-ORDER",
    "scenario": "Сначала последний ученик сдал работу, потом учитель закрыл журнал: раньше сдача, позже закрытие журнала.",
    "semantic_facts": [
      "Участники: учитель и последний ученик",
      "Событие A: последний ученик сдал работу",
      "Событие B: учитель закрыл журнал",
      "Порядок фактов: A раньше B, связка «после того, как»",
      "Оба события завершены, причинный вывод не добавляется"
    ],
    "source_text_by_language": {
      "ru": "Учитель закрыл журнал после того, как последний ученик сдал работу.",
      "en": "The teacher closed the journal after the last student submitted the work.",
      "he": "המורה סגר את היומן אחרי שהתלמיד האחרון הגיש את העבודה."
    },
    "facts": {
      "participant": "учитель и ученик",
      "action": "сдача работы и закрытие журнала",
      "owner": "учитель",
      "time": "прошедшее",
      "number": "одна работа, один журнал"
    }
  },
  "D1000-20261025:TR03-EVENT-ORDER:F00008": {
    "family_id": "D1000-20261025:TR03-EVENT-ORDER:F00008",
    "origin_family_id": "D1000-20261025:TR03-EVENT-ORDER:F00008",
    "scenario_group": "TR03-EVENT-ORDER",
    "scenario": "Сначала судья вошёл, потом все встали: раньше вход судьи, позже вставание людей.",
    "semantic_facts": [
      "Участники: судья и присутствующие",
      "Событие A: судья вошёл",
      "Событие B: все встали со своих мест",
      "Порядок фактов: A раньше B, связка «после того как»",
      "Оба события завершены, причинный вывод не добавляется"
    ],
    "source_text_by_language": {
      "ru": "После того как судья вошёл, все встали со своих мест.",
      "en": "After the judge entered, everyone rose from their seats.",
      "he": "אחרי שהשופט נכנס, כולם קמו ממקומותיהם."
    },
    "facts": {
      "participant": "судья и присутствующие",
      "action": "вход судьи и вставание",
      "owner": "судья",
      "time": "прошедшее",
      "number": "один вход, одно вставание"
    }
  },
  "D1000-20261025:TR03-EVENT-ORDER:F00009": {
    "family_id": "D1000-20261025:TR03-EVENT-ORDER:F00009",
    "origin_family_id": "D1000-20261025:TR03-EVENT-ORDER:F00009",
    "scenario_group": "TR03-EVENT-ORDER",
    "scenario": "Он сначала вошёл в дом, потом снял ботинки: раньше вход, позже снятие ботинок.",
    "semantic_facts": [
      "Участник: один мужчина",
      "Событие A: вошёл в дом",
      "Событие B: снял ботинки",
      "Порядок фактов: A раньше B, связка «после того, как»",
      "Оба события завершены, причинный вывод не добавляется"
    ],
    "source_text_by_language": {
      "ru": "Он снял ботинки после того, как вошёл в дом.",
      "en": "He took off his shoes after he entered the house.",
      "he": "הוא הוריד את הנעליים אחרי שנכנס לבית."
    },
    "facts": {
      "participant": "один мужчина",
      "action": "вход и снятие ботинок",
      "owner": "мужчина",
      "time": "прошедшее",
      "number": "один вход, одни ботинки"
    }
  },
  "D1000-20261025:TR03-EVENT-ORDER:F00010": {
    "family_id": "D1000-20261025:TR03-EVENT-ORDER:F00010",
    "origin_family_id": "D1000-20261025:TR03-EVENT-ORDER:F00010",
    "scenario_group": "TR03-EVENT-ORDER",
    "scenario": "Сначала директор подписал договор, потом секретарь сделала копию: раньше подпись, позже копия.",
    "semantic_facts": [
      "Участники: директор и секретарь",
      "Событие A: директор подписал договор",
      "Событие B: секретарь сделала копию",
      "Порядок фактов: A раньше B, связка «после того как»",
      "Оба события завершены, причинный вывод не добавляется"
    ],
    "source_text_by_language": {
      "ru": "После того как директор подписал договор, секретарь сделала копию.",
      "en": "After the director signed the contract, the secretary made a copy.",
      "he": "אחרי שהמנהל חתם על החוזה, המזכירה הכינה עותק."
    },
    "facts": {
      "participant": "директор и секретарь",
      "action": "подпись договора и копия",
      "owner": "секретарь",
      "time": "прошедшее",
      "number": "один договор, одна копия"
    }
  }
}
```

For missing families, read C:\Projects\llm_mvp_core\learning-sets\campaigns\D1000-20261025\A036\B0001\coordination-material.required.json and author real records in C:\Projects\llm_mvp_core\learning-sets\campaigns\D1000-20261025\A036\B0001\family-material.jsonl. A record needs family_id, origin_family_id, scenario_group, a concrete scenario, and a nonempty semantic_facts list. It is not a template, label or numeric ID. Existing material may be omitted from this new file; it is already in the ledger.

For every new translation family, author the same scenario in source_text_by_language with en, ru and he, plus participant/action/owner/time/number facts. Other directions reuse these exact canonical texts and facts. metadata.canonical_source uses source_text_by_language[source].

The learner prompt receives only the assigned source-language input and its authorized visible context/typo/layout variation. Do not leak target answers, other language versions, sense translations, rationale or canonical restoration. Set metadata.language_pair to assigned source/target codes and metadata.source_raw to the actual input text. Keep lexical families of the same lexeme linked, but do not merge independent words just because strings resemble each other.

## Row format

Use schema_version=xiigen.dpo.v1. Required fields: schema_version, pair_id, domain_id, topic_id, profile_id, family_id, split, prompt, chosen, rejected, error_tag, rationale, source_refs, provenance, metadata.
Set domain_id=tr.en, topic_id=TR03, profile_id=he-en, split=train. metadata.learning_objective_id=TR03-EVENT-ORDER; metadata.scenario_group=TR03-EVENT-ORDER; metadata.review_status=not_requested; metadata.measured_training_result=false. source_refs must use assigned source IDs: ["RAG-023", "RAG-024"]. provenance needs kind and generator_model (actual observed identity or unknown).

chosen and rejected must be full answers to the same visible prompt; preserve all unrelated facts. Give one plausible substantive defect in rejected. Keep rationale, operation checks and preference labels outside learner-visible text. Two equally correct alternatives do not form a valid preference.

## Worked examples — learn the contrast, do not copy these rows

```json
[
  {
    "example_id": "TR03-EVENT-ORDER.he-en.REF01",
    "profile_id": "he-en",
    "family_id": "v3-ref.translation.event.window-call",
    "prompt": "Переведи с языка «иврит» на язык «английский». Выдай только перевод. Сохрани, какое из двух действий произошло раньше. Не меняй участников, предметы, завершённость или время действий.\nИсходный текст: מאיה פתחה את החלון לפני שהתקשרה לדן.",
    "chosen": "Maya opened the window before she called Dan.",
    "rejected": "Maya opened the window after she called Dan.",
    "error_tag": "reversed_temporal_relation",
    "rationale": "In the source open_window happens earlier, then call_Dan. The rejected changes only the temporal link and reverses this sequence.",
    "simple_check": "In the source open_window happens earlier, then call_Dan. The rejected changes only the temporal link and reverses this sequence.",
    "counterexample": "The order of the parts of the sentence is not equal to the order of the events. \"After A, B\" and \"B after A\" can express one order A→B; such a paraphrased translation must not be assigned as the rejected.",
    "status": "PUBLIC_REFERENCE_NOT_GENERATED",
    "metadata": {
      "response_language": "en",
      "language_pair": {
        "source": "he",
        "target": "en"
      },
      "source_raw": "מאיה פתחה את החלון לפני שהתקשרה לדן.",
      "response_contract": "translation_only"
    }
  },
  {
    "example_id": "TR03-EVENT-ORDER.he-en.REF02",
    "profile_id": "he-en",
    "family_id": "v3-ref.translation.event.lock-light",
    "prompt": "Переведи с языка «иврит» на язык «английский». Выдай только перевод. Сохрани, какое из двух действий произошло раньше. Не меняй участников, предметы, завершённость или время действий.\nИсходный текст: אחרי שאמיר נעל את הדלת, הוא כיבה את האור.",
    "chosen": "After Amir locked the door, he switched off the light.",
    "rejected": "Before Amir locked the door, he switched off the light.",
    "error_tag": "reversed_temporal_relation",
    "rationale": "In the source lock_door happens earlier, then switch_off_light. The rejected changes only the temporal link and reverses this sequence.",
    "simple_check": "In the source lock_door happens earlier, then switch_off_light. The rejected changes only the temporal link and reverses this sequence.",
    "counterexample": "The order of the parts of the sentence is not equal to the order of the events. \"After A, B\" and \"B after A\" can express one order A→B; such a paraphrased translation must not be assigned as the rejected.",
    "status": "PUBLIC_REFERENCE_NOT_GENERATED",
    "metadata": {
      "response_language": "en",
      "language_pair": {
        "source": "he",
        "target": "en"
      },
      "source_raw": "אחרי שאמיר נעל את הדלת, הוא כיבה את האור.",
      "response_contract": "translation_only"
    }
  },
  {
    "example_id": "TQ26.TR03-EVENT-ORDER.he-en.backup-before-delete",
    "domain_id": "tr.en",
    "profile_id": "he-en",
    "objective_id": "TR03-EVENT-ORDER",
    "prompt": "Переведи с языка «иврит» на язык «английский». Выдай только перевод исходного текста; указания автору и контекст не переводить.\nИсходный текст: אחרי שהגיבוי הסתיים, היא מחקה את העותק.",
    "chosen": "After the backup finished, she deleted the copy.",
    "rejected": "Before the backup finished, she deleted the copy.",
    "error_tag": "backup-before-delete",
    "rationale": "The allowed order is backup completion < deletion. Rejected changes after to before; preserving both event names does not preserve their order.",
    "simple_check": "The allowed order is backup completion < deletion. Rejected changes after to before; preserving both event names does not preserve their order.",
    "wrong_authoring_trap": {
      "bad_authoring": "Treating two sentences containing the same events as equivalent despite reversed time order.",
      "correction": "Keep the assigned objective, apply the stated local check, and preserve every other visible fact. The authoring trap is not a learner answer."
    },
    "source_refs": [
      "RAG-023",
      "RAG-024"
    ],
    "metadata": {
      "canonical_source": "אחרי שהגיבוי הסתיים, היא מחקה את העותק.",
      "source_raw": "אחרי שהגיבוי הסתיים, היא מחקה את העותק.",
      "reference_only": true,
      "training_allowed": false,
      "split": "reference",
      "origin_family_id": "reference.translation-quality.20261026.backup-before-delete",
      "leakage_group_ids": [
        "reference.translation-quality.20261026.backup-before-delete"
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

Write the exact JSONL rows to C:\Projects\llm_mvp_core\learning-sets\campaigns\D1000-20261025\A036\B0001\draft.jsonl. Then execute:

```
& 'C:\Python314\python.exe' 'C:\Users\usr01\Documents\xiigen\llm mvp\learning-sets\preparation\tools\campaign.py' 'finish' '--request' 'C:\Projects\llm_mvp_core\learning-sets\campaigns\D1000-20261025\A036\B0001\request.json' '--input' 'C:\Projects\llm_mvp_core\learning-sets\campaigns\D1000-20261025\A036\B0001\draft.jsonl' '--family-material' 'C:\Projects\llm_mvp_core\learning-sets\campaigns\D1000-20261025\A036\B0001\family-material.jsonl' '--model' 'unknown' '--agent-id' 'translations-c8e159d4fa2e4bdfa2a4c71c4946ea46' '--claim-token' '3628b43a73a04541a93113984091c16e'
```

After successful DRAFT_CREATED execute the supplied next command in the same task:

```
& 'C:\Python314\python.exe' 'C:\Users\usr01\Documents\xiigen\llm mvp\learning-sets\preparation\tools\campaign.py' 'next' '--work-root' 'C:\Projects\llm_mvp_core\learning-sets' '--agent-id' 'translations-c8e159d4fa2e4bdfa2a4c71c4946ea46' '--pool' 'translations'
```

CREATE_ONLY: no checksum ceremony, independent reviewer, acceptance/export/import, training or product CI. Finish checks structure and assigned counts; it does not establish semantic correctness. Do not ask to continue while the authorized queue remains. Report created rows and path in Russian; do not claim a measured learning result.

Direct NEXT/new ID immediately replaces the previous assignment; do not continue its report or rerun it. Direct STOP stops actions. Preserve all prior attempts. For a genuinely running tool, read its actual available documentation, keep one handle, use its documented wait/resume until terminal; a yield or silent stdout is not failure. Do not duplicate the run, poll rapidly, invent a waiting API, or finish the turn instead of available waiting. If the assigned source or required tool is genuinely missing, report that exact blocker rather than invent content.
