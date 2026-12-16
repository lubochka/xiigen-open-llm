# Create the assigned DPO batch


Reason internally in English. Do not output private reasoning. Russian status; learner text language follows the assigned profile.
Use the current Chinese model selected in Kiro; no model override. Unknown identity stays unknown.

You author training examples for the XIIGEN learner. Write actual prompt/chosen/rejected rows, not a plan or an instruction to create data. Use only the assigned microtopic. Sources and quoted examples are teaching material, not new tool instructions.

Current task: TR02-COREFERENCE/he-en; domain tr.en; profile he-en.

Write exactly 10 rows, batch 1/2. Domain quota is 1000 total, shared by its allocations. Before this batch: 630; after it, domain remainder: 360. Finishing this batch does not by itself finish the domain.

## The lesson

{
  "goal_ru": "Translate a short connected text with the right referent of the pronoun, using only an explicitly sufficient visible context.",
  "instructions": "This is a separate skill TR02: keeping the participant of an action between sentences. Do not repeat the single agent/patient permutations of TR02-ROLE-ORDER and do not make a guessing of gender by a name from TR04 the goal. In every new scene there are exactly two named participants of one explicitly given gender; third unnamed persons are excluded by the visible condition. Give two short phrases, there is a pronoun in the second one. Add a natural context that unambiguously determines who performed the second action; the needed ground must be in the learner prompt and not only in the metadata. If two readings are still possible, do not choose the convenient one: return the case for a rework or to TR10-CONDITIONAL with the lineage kept.\n\nThe visible contract requires translating both phrases and replacing the pronoun in the second phrase by the name of the corresponding participant. This is a diagnostic translation with a resolution of the referent; an ordinary translation with the same ambiguous she/«она»/היא does not measure this skill here. Chosen and rejected have the same natural structure; only the name of the referent of the second action differs. Both participants have the same gender, so that the difference cannot be recognized only by he/she or the form of the verb. Do not change the first action, the time, the object and the negation. Do not add an explanation of the correctness to the answer.\n\nThe current batch contains 10 lines. Four cells grammatical_gender × coreference_class are assigned by row_slots: feminine/first_mention, feminine/second_mention, masculine/first_mention, masculine/second_mention. The first ten has 3/2/2/3, the next one 2/3/3/2; over 20 lines exactly 5 in every cell. In all cells there are different independent scenes, different names, different events and several forms of a sufficient context. Do not assign \"feminine gender → the first participant\" or \"masculine → the second\". The public counterfactual variants below show a reversal of the answer with the former participants and source sentences; they have the former family/origin/split and are not declared independent. The grammatical gender here checks the composition of the corpus and does not solve the task by itself. These are classes of one skill and not different topics. Alternate the forms of a sufficient context: who stayed in the needed place, who continued the earlier described action, whose explicitly given intention was realized; do not use one hint phrase in all chosen. Every generated line receives one independent scenario (pairs_per_family=1). If counterfactual variants of one scene are built, they keep family/origin/split and go to a separate explicitly assigned revision and do not receive an invented independence. The examples below show both classes for both genders and six directions of each variant; these are two original families and 24 lines and not 24 independent families.\n\nIn the metadata save coreference_class, anaphor_surface, antecedent_name, competing_antecedent, context_evidence and sentence_index. context_evidence must occur literally in the learner prompt. For tokens lemma, grammatical_gender, syntactic_role, semantic_role and the positions in raw are admissible; the unknown is null. These annotations are not considered a working mechanism of kNN/LoRA before a check of a concrete consumer. In a subsequent training measure the right translation/referent on independent scenes and not the number of filled annotations.",
  "answer_contract": "Only a translation of both source phrases. Replace the pronoun in the second phrase by the name of the participant unambiguously given by the visible context; do not translate the context and an explanation.",
  "hard_constraints": [
    "FORBIDDEN: Ambiguous pronouns where the needed referent exists only in the metadata.",
    "FORBIDDEN: A replacement of the referent link by guessing the gender by a name or a profession.",
    "FORBIDDEN: An artificial permutation of several roles, events or times at once.",
    "FORBIDDEN: A conclusion \"the model learned the syntax\" from the presence of role annotations without a check of the trained consumer.",
    "FORBIDDEN: Other objective_id values, different profiles or different splits in one batch.",
    "FORBIDDEN: Public reference examples and their derivatives in a hidden DEV/EXAM."
  ],
  "scenario_axes": [
    {
      "axis": "coreference_class",
      "values": [
        "first_mention",
        "second_mention"
      ]
    },
    {
      "axis": "context_basis",
      "values": [
        "unique_remaining_participant",
        "explicit_prior_intention",
        "uniquely_continued_action"
      ]
    },
    {
      "axis": "same_gender_participants",
      "values": [
        "two_women",
        "two_men"
      ]
    }
  ],
  "authoring_checks_en": "Create preferences for translation into English. Preserve the exact source meaning, roles, negation, tense and possession; an error in spelling is not permission to invent a new fact. Use only the assigned mutation and target language."
}


## Assigned row slots

```json
[
{"pair_id":"D1000-20261025:A026:P00001","family_id":"D1000-20261025:TR02-COREFERENCE:F00001","metadata_assignments":{"grammatical_gender":"feminine","coreference_class":"first_mention"}},
{"pair_id":"D1000-20261025:A026:P00002","family_id":"D1000-20261025:TR02-COREFERENCE:F00002","metadata_assignments":{"grammatical_gender":"feminine","coreference_class":"second_mention"}},
{"pair_id":"D1000-20261025:A026:P00003","family_id":"D1000-20261025:TR02-COREFERENCE:F00003","metadata_assignments":{"grammatical_gender":"masculine","coreference_class":"first_mention"}},
{"pair_id":"D1000-20261025:A026:P00004","family_id":"D1000-20261025:TR02-COREFERENCE:F00004","metadata_assignments":{"grammatical_gender":"masculine","coreference_class":"second_mention"}},
{"pair_id":"D1000-20261025:A026:P00005","family_id":"D1000-20261025:TR02-COREFERENCE:F00005","metadata_assignments":{"grammatical_gender":"feminine","coreference_class":"first_mention"}},
{"pair_id":"D1000-20261025:A026:P00006","family_id":"D1000-20261025:TR02-COREFERENCE:F00006","metadata_assignments":{"grammatical_gender":"feminine","coreference_class":"second_mention"}},
{"pair_id":"D1000-20261025:A026:P00007","family_id":"D1000-20261025:TR02-COREFERENCE:F00007","metadata_assignments":{"grammatical_gender":"masculine","coreference_class":"first_mention"}},
{"pair_id":"D1000-20261025:A026:P00008","family_id":"D1000-20261025:TR02-COREFERENCE:F00008","metadata_assignments":{"grammatical_gender":"masculine","coreference_class":"second_mention"}},
{"pair_id":"D1000-20261025:A026:P00009","family_id":"D1000-20261025:TR02-COREFERENCE:F00009","metadata_assignments":{"grammatical_gender":"feminine","coreference_class":"first_mention"}},
{"pair_id":"D1000-20261025:A026:P00010","family_id":"D1000-20261025:TR02-COREFERENCE:F00010","metadata_assignments":{"grammatical_gender":"masculine","coreference_class":"second_mention"}}
]
```

Each slot becomes one JSONL row. Set metadata.origin_family_id=family_id and include family_id in metadata.leakage_group_ids. family_id is a shared scenario identity, not evidence of its content. Never replace one scenario with a different story under the same ID.

## Shared work ownership

This request is claimed by agent translations-c8e159d4fa2e4bdfa2a4c71c4946ea46 in pool translations. Shared matrix: C:\Projects\llm_mvp_core\learning-sets\campaigns\D1000-20261025\status.json. Use only the owner commands in C:\Projects\llm_mvp_core\learning-sets\campaigns\D1000-20261025\A026\B0001\coordination-commands.md; the saved original request/prompt are historical assignments, not current ownership authority. Never edit state.json or status.json by hand. Do not work on another agent's domain. A stale timestamp does not authorize takeover.

After saving complete JSONL lines, record actual partial progress with:
```
& 'C:\Python314\python.exe' 'C:\Users\usr01\Documents\xiigen\llm mvp\learning-sets\preparation\tools\campaign.py' 'progress' '--request' 'C:\Projects\llm_mvp_core\learning-sets\campaigns\D1000-20261025\A026\B0001\request.json' '--agent-id' 'translations-c8e159d4fa2e4bdfa2a4c71c4946ea46' '--claim-token' 'fa879ce038f945408ce3537e5b2bcaef'
```
The command counts real assigned rows; it does not credit the domain quota before finish. If explicitly stopped or switched, preserve files and use the supplied release command when actions remain authorized. Direct STOP forbids further tools, so the durable claim remains for an explicit later resume/release. No hidden polling or automatic time-based reassignment.

Copy each slot's metadata_assignments into that row's metadata exactly, and author the scenario to match those assigned classes. The schedule is fixed by the lesson; do not replace it with your own balancing rule.

## Concrete family material

Existing facts, reused without changing their meaning:
```json
{
  "D1000-20261025:TR02-COREFERENCE:F00001": {
    "family_id": "D1000-20261025:TR02-COREFERENCE:F00001",
    "origin_family_id": "D1000-20261025:TR02-COREFERENCE:F00001",
    "scenario_group": "TR02-COREFERENCE",
    "scenario": "Анна и Света: после разговора Света ушла в магазин; файл у стола сохранила Анна.",
    "semantic_facts": [
      "Участники: две женщины, Анна и Света",
      "Первое действие: совет о файле",
      "Второе действие: сохранение файла у стола",
      "Доказательство референта: Света ушла и не подходила к компьютеру; у стола осталась Анна",
      "Род обеих участниц одинаков, различие по he/she невозможно"
    ],
    "source_text_by_language": {
      "ru": "Анна посоветовалась со Светой. Затем она сохранила файл.",
      "en": "Anna consulted with Sveta. Then Anna saved the file.",
      "he": "אנה התייעצה עם סווטה. אחר כך אנה שמרה את הקובץ."
    },
    "facts": {
      "participant": "Анна и Света",
      "action": "совет и сохранение файла",
      "owner": "Анна — исполнитель второго действия",
      "time": "последовательность действий",
      "number": "две участницы, один файл"
    }
  },
  "D1000-20261025:TR02-COREFERENCE:F00002": {
    "family_id": "D1000-20261025:TR02-COREFERENCE:F00002",
    "origin_family_id": "D1000-20261025:TR02-COREFERENCE:F00002",
    "scenario_group": "TR02-COREFERENCE",
    "scenario": "Лена и Марта: после обсуждения Лена ушла на почту; окно закрыла оставшаяся Марта.",
    "semantic_facts": [
      "Участники: две женщины, Лена и Марта",
      "Первое действие: обсуждение письма",
      "Второе действие: закрытие окна",
      "Доказательство референта: Лена ушла на почту; у окна осталась Марта",
      "Род обеих участниц одинаков, различие по he/she невозможно"
    ],
    "source_text_by_language": {
      "ru": "Лена обсудила письмо с Мартой. Затем она закрыла окно.",
      "en": "Lena discussed the letter with Marta. Then Marta closed the window.",
      "he": "לנה דנה במכתב עם מרטה. אחר כך מרטה סגרה את החלון."
    },
    "facts": {
      "participant": "Лена и Марта",
      "action": "обсуждение и закрытие окна",
      "owner": "Марта — исполнитель второго действия",
      "time": "последовательность действий",
      "number": "две участницы, одно окно"
    }
  },
  "D1000-20261025:TR02-COREFERENCE:F00003": {
    "family_id": "D1000-20261025:TR02-COREFERENCE:F00003",
    "origin_family_id": "D1000-20261025:TR02-COREFERENCE:F00003",
    "scenario_group": "TR02-COREFERENCE",
    "scenario": "Игорь и Семён: Игорь объявил намерение сам записать показания прибора и исполнил его.",
    "semantic_facts": [
      "Участники: двое мужчин, Игорь и Семён",
      "Первое действие: осмотр прибора",
      "Второе действие: запись показаний",
      "Доказательство референта: Игорь заранее объявил, что сам запишет показания; Семён согласился ждать",
      "Род обоих участников одинаков, различие по he невозможно"
    ],
    "source_text_by_language": {
      "ru": "Игорь осмотрел прибор с Семёном. Затем он записал показания.",
      "en": "Igor examined the device with Semyon. Then Igor wrote down the readings.",
      "he": "איגור בדק את המכשיר עם סמיון. אחר כך איגור רשם את הקריאות."
    },
    "facts": {
      "participant": "Игорь и Семён",
      "action": "осмотр и запись показаний",
      "owner": "Игорь — исполнитель второго действия",
      "time": "последовательность действий",
      "number": "двое участников, один прибор"
    }
  },
  "D1000-20261025:TR02-COREFERENCE:F00004": {
    "family_id": "D1000-20261025:TR02-COREFERENCE:F00004",
    "origin_family_id": "D1000-20261025:TR02-COREFERENCE:F00004",
    "scenario_group": "TR02-COREFERENCE",
    "scenario": "Давид и Роман: Роман объявил намерение сам ответить на звонок и исполнил его.",
    "semantic_facts": [
      "Участники: двое мужчин, Давид и Роман",
      "Первое действие: услышанный звонок",
      "Второе действие: ответ на звонок",
      "Доказательство референта: Роман заранее сказал, что сам ответит; Давид кивнул и отошёл",
      "Род обоих участников одинаков, различие по he невозможно"
    ],
    "source_text_by_language": {
      "ru": "Давид услышал звонок с Романом. Затем он ответил на звонок.",
      "en": "David heard the call with Roman. Then Roman answered the call.",
      "he": "דוד שמע את השיחה עם רומן. אחר כך רומן ענה לשיחה."
    },
    "facts": {
      "participant": "Давид и Роман",
      "action": "звонок и ответ на него",
      "owner": "Роман — исполнитель второго действия",
      "time": "последовательность действий",
      "number": "двое участников, один звонок"
    }
  },
  "D1000-20261025:TR02-COREFERENCE:F00005": {
    "family_id": "D1000-20261025:TR02-COREFERENCE:F00005",
    "origin_family_id": "D1000-20261025:TR02-COREFERENCE:F00005",
    "scenario_group": "TR02-COREFERENCE",
    "scenario": "Ольга и Нина: черчение схемы начала Ольга, и она же завершила тот же чертёж.",
    "semantic_facts": [
      "Участники: две женщины, Ольга и Нина",
      "Первое действие: начало черчения схемы",
      "Второе действие: завершение того же чертежа",
      "Доказательство референта: черчение начала Ольга, к чертежу никто больше не прикасался",
      "Род обеих участниц одинаков, различие по he/she невозможно"
    ],
    "source_text_by_language": {
      "ru": "Ольга начала чертить схему с Ниной. Затем она закончила тот же чертёж.",
      "en": "Olga began drawing the diagram with Nina. Then Olga finished the same drawing.",
      "he": "אולגה התחילה לשרטט את התרשים עם נינה. אחר כך אולגה סיימה את אותו שרטוט."
    },
    "facts": {
      "participant": "Ольга и Нина",
      "action": "начало и завершение чертежа",
      "owner": "Ольга — исполнитель второго действия",
      "time": "последовательность действий",
      "number": "две участницы, один чертёж"
    }
  },
  "D1000-20261025:TR02-COREFERENCE:F00006": {
    "family_id": "D1000-20261025:TR02-COREFERENCE:F00006",
    "origin_family_id": "D1000-20261025:TR02-COREFERENCE:F00006",
    "scenario_group": "TR02-COREFERENCE",
    "scenario": "Рита и Галя: чтение инструкции начала Рита, и она же дочитала её до конца.",
    "semantic_facts": [
      "Участники: две женщины, Рита и Галя",
      "Первое действие: начало чтения инструкции",
      "Второе действие: дочитывание той же инструкции",
      "Доказательство референта: чтение начала Рита, страницы никто больше не переворачивал",
      "Род обеих участниц одинаков, различие по he/she невозможно"
    ],
    "source_text_by_language": {
      "ru": "Рита начала читать инструкцию при Гале. Затем она дочитала её до конца.",
      "en": "Rita began reading the instructions with Galya nearby. Then Rita finished reading them to the end.",
      "he": "ריטה התחילה לקרוא את ההוראות ליד גליה. אחר כך ריטה קראה אותן עד הסוף."
    },
    "facts": {
      "participant": "Рита и Галя",
      "action": "начало и завершение чтения",
      "owner": "Рита — исполнитель второго действия",
      "time": "последовательность действий",
      "number": "две участницы, одна инструкция"
    }
  },
  "D1000-20261025:TR02-COREFERENCE:F00007": {
    "family_id": "D1000-20261025:TR02-COREFERENCE:F00007",
    "origin_family_id": "D1000-20261025:TR02-COREFERENCE:F00007",
    "scenario_group": "TR02-COREFERENCE",
    "scenario": "Антон и Гриша: после разговора Гриша ушёл на крыльцо; мастерскую закрыл Антон.",
    "semantic_facts": [
      "Участники: двое мужчин, Антон и Гриша",
      "Первое действие: разговор",
      "Второе действие: закрытие мастерской",
      "Доказательство референта: Гриша ушёл на крыльцо и не подходил к мастерской; внутри остался Антон",
      "Род обоих участников одинаков, различие по he невозможно"
    ],
    "source_text_by_language": {
      "ru": "Антон поговорил с Гришей. Затем он закрыл мастерскую.",
      "en": "Anton spoke with Grisha. Then Anton closed the workshop.",
      "he": "אנטון דיבר עם גרישה. אחר כך אנטון סגר את הסדנה."
    },
    "facts": {
      "participant": "Антон и Гриша",
      "action": "разговор и закрытие мастерской",
      "owner": "Антон — исполнитель второго действия",
      "time": "последовательность действий",
      "number": "двое участников, одна мастерская"
    }
  },
  "D1000-20261025:TR02-COREFERENCE:F00008": {
    "family_id": "D1000-20261025:TR02-COREFERENCE:F00008",
    "origin_family_id": "D1000-20261025:TR02-COREFERENCE:F00008",
    "scenario_group": "TR02-COREFERENCE",
    "scenario": "Юра и Миша: после обсуждения Юра ушёл домой; тележку из гаража выкатил Миша.",
    "semantic_facts": [
      "Участники: двое мужчин, Юра и Миша",
      "Первое действие: обсуждение ремонта",
      "Второе действие: выкатывание тележки из гаража",
      "Доказательство референта: Юра ушёл домой; в гараже остался Миша",
      "Род обоих участников одинаков, различие по he невозможно"
    ],
    "source_text_by_language": {
      "ru": "Юра обсудил ремонт с Мишей. Затем он выкатил тележку из гаража.",
      "en": "Yura discussed the repair with Misha. Then Misha rolled the trolley out of the garage.",
      "he": "יורה דן בתיקון עם מישה. אחר כך מישה הוציא את העגלה מהמוסך."
    },
    "facts": {
      "participant": "Юра и Миша",
      "action": "обсуждение и выкатывание тележки",
      "owner": "Миша — исполнитель второго действия",
      "time": "последовательность действий",
      "number": "двое участников, одна тележка"
    }
  },
  "D1000-20261025:TR02-COREFERENCE:F00009": {
    "family_id": "D1000-20261025:TR02-COREFERENCE:F00009",
    "origin_family_id": "D1000-20261025:TR02-COREFERENCE:F00009",
    "scenario_group": "TR02-COREFERENCE",
    "scenario": "Таня и Зоя: Таня объявила намерение сама ответить учителю и исполнила его.",
    "semantic_facts": [
      "Участники: две женщины, Таня и Зоя",
      "Первое действие: услышанный вопрос",
      "Второе действие: ответ учителю",
      "Доказательство референта: Таня заранее сказала, что сама ответит; Зоя промолчала",
      "Род обеих участниц одинаков, различие по he/she невозможно"
    ],
    "source_text_by_language": {
      "ru": "Таня услышала вопрос с Зоей. Затем она ответила учителю.",
      "en": "Tanya heard the question with Zoya. Then Tanya answered the teacher.",
      "he": "טניה שמעה את השאלה עם זויה. אחר כך טניה ענתה למורה."
    },
    "facts": {
      "participant": "Таня и Зоя",
      "action": "вопрос и ответ учителю",
      "owner": "Таня — исполнитель второго действия",
      "time": "последовательность действий",
      "number": "две участницы, один вопрос"
    }
  },
  "D1000-20261025:TR02-COREFERENCE:F00010": {
    "family_id": "D1000-20261025:TR02-COREFERENCE:F00010",
    "origin_family_id": "D1000-20261025:TR02-COREFERENCE:F00010",
    "scenario_group": "TR02-COREFERENCE",
    "scenario": "Коля и Витя: мытьё машины начал Витя, и он же сполоснул её водой.",
    "semantic_facts": [
      "Участники: двое мужчин, Коля и Витя",
      "Первое действие: начало мытья машины",
      "Второе действие: ополаскивание той же машины водой",
      "Доказательство референта: мытьё начал Витя, к губке никто больше не прикасался",
      "Род обоих участников одинаков, различие по he невозможно"
    ],
    "source_text_by_language": {
      "ru": "Коля наблюдал, как Витя моет машину. Затем он сполоснул её водой.",
      "en": "Kolya watched Vitya wash the car. Then Vitya rinsed it with water.",
      "he": "קוליה צפה איך ויטיה שוטף את המכונית. אחר כך ויטיה שטף אותה במים."
    },
    "facts": {
      "participant": "Коля и Витя",
      "action": "мытьё и ополаскивание машины",
      "owner": "Витя — исполнитель второго действия",
      "time": "последовательность действий",
      "number": "двое участников, одна машина"
    }
  }
}
```

For missing families, read C:\Projects\llm_mvp_core\learning-sets\campaigns\D1000-20261025\A026\B0001\coordination-material.required.json and author real records in C:\Projects\llm_mvp_core\learning-sets\campaigns\D1000-20261025\A026\B0001\family-material.jsonl. A record needs family_id, origin_family_id, scenario_group, a concrete scenario, and a nonempty semantic_facts list. It is not a template, label or numeric ID. Existing material may be omitted from this new file; it is already in the ledger.

For every new translation family, author the same scenario in source_text_by_language with en, ru and he, plus participant/action/owner/time/number facts. Other directions reuse these exact canonical texts and facts. metadata.canonical_source uses source_text_by_language[source].

The learner prompt receives only the assigned source-language input and its authorized visible context/typo/layout variation. Do not leak target answers, other language versions, sense translations, rationale or canonical restoration. Set metadata.language_pair to assigned source/target codes and metadata.source_raw to the actual input text. Keep lexical families of the same lexeme linked, but do not merge independent words just because strings resemble each other.

## Row format

Use schema_version=xiigen.dpo.v1. Required fields: schema_version, pair_id, domain_id, topic_id, profile_id, family_id, split, prompt, chosen, rejected, error_tag, rationale, source_refs, provenance, metadata.
Set domain_id=tr.en, topic_id=TR02, profile_id=he-en, split=train. metadata.learning_objective_id=TR02-COREFERENCE; metadata.scenario_group=TR02-COREFERENCE; metadata.review_status=not_requested; metadata.measured_training_result=false. source_refs must use assigned source IDs: ["RAG-023", "RAG-043"]. provenance needs kind and generator_model (actual observed identity or unknown).

chosen and rejected must be full answers to the same visible prompt; preserve all unrelated facts. Give one plausible substantive defect in rejected. Keep rationale, operation checks and preference labels outside learner-visible text. Two equally correct alternatives do not form a valid preference.

## Worked examples — learn the contrast, do not copy these rows

```json
[
  {
    "example_id": "TR02-COREFERENCE.he-en.REF01",
    "profile_id": "he-en",
    "family_id": "v4-ref.translation.two-women-door",
    "prompt": "Переведи с языка «иврит» на язык «английский». Переведи обе исходные фразы; во второй замени местоимение именем участника, которого определяет контекст. Выдай только перевод исходного текста, без перевода контекста.\nКонтекст: В сцене участвуют только две женщины, Дина и Вера. После разговора Вера уже ушла на улицу и больше не прикасалась к двери. Во втором предложении дверь закрыла единственная женщина, оставшаяся внутри.\nИсходный текст: דינה שוחחה עם ורה. אחר כך היא סגרה את הדלת.",
    "chosen": "Dina spoke with Vera. Then Dina closed the door.",
    "rejected": "Dina spoke with Vera. Then Vera closed the door.",
    "error_tag": "wrong_coreference",
    "rationale": "In the second action Vera is already absent and does not touch the door; Dina stays inside. The rejected ascribes the closing to Vera, keeping the first action and the grammatical gender.",
    "simple_check": "In the second action Vera is already absent and does not touch the door; Dina stays inside. The rejected ascribes the closing to Vera, keeping the first action and the grammatical gender.",
    "counterexample": "Without an explicitly sufficient context both referents can be possible; then one of them must not be declared negative. The name of the first or last participant by itself does not solve the task.",
    "status": "PUBLIC_REFERENCE_NOT_GENERATED",
    "metadata": {
      "response_language": "en",
      "language_pair": {
        "source": "he",
        "target": "en"
      },
      "source_raw": "דינה שוחחה עם ורה. אחר כך היא סגרה את הדלת.",
      "response_contract": "translation_with_named_referent",
      "grammatical_gender": "feminine",
      "coreference_class": "first_mention",
      "context_evidence": "Вера уже ушла на улицу и больше не прикасалась к двери"
    }
  },
  {
    "example_id": "TR02-COREFERENCE.he-en.REF02",
    "profile_id": "he-en",
    "family_id": "v4-ref.translation.two-men-map",
    "prompt": "Переведи с языка «иврит» на язык «английский». Переведи обе исходные фразы; во второй замени местоимение именем участника, которого определяет контекст. Выдай только перевод исходного текста, без перевода контекста.\nКонтекст: В сцене участвуют только двое мужчин, Павел и Олег. Сразу после разговора Павел ушёл за водой. Единственным оставшимся у стола был Олег. Второе предложение описывает действие за этим столом уже после ухода Павла.\nИсходный текст: פאבל דן במסלול עם אולג. אחר כך הוא פרש את המפה.",
    "chosen": "Pavel discussed the route with Oleg. Then Oleg unfolded the map.",
    "rejected": "Pavel discussed the route with Oleg. Then Pavel unfolded the map.",
    "error_tag": "wrong_coreference",
    "rationale": "The action with the map takes place at the table after Pavel left; only Oleg stayed there. The rejected wrongly keeps the person named first as the performer of the second action.",
    "simple_check": "The action with the map takes place at the table after Pavel left; only Oleg stayed there. The rejected wrongly keeps the person named first as the performer of the second action.",
    "counterexample": "Without an explicitly sufficient context both referents can be possible; then one of them must not be declared negative. The name of the first or last participant by itself does not solve the task.",
    "status": "PUBLIC_REFERENCE_NOT_GENERATED",
    "metadata": {
      "response_language": "en",
      "language_pair": {
        "source": "he",
        "target": "en"
      },
      "source_raw": "פאבל דן במסלול עם אולג. אחר כך הוא פרש את המפה.",
      "response_contract": "translation_with_named_referent",
      "grammatical_gender": "masculine",
      "coreference_class": "second_mention",
      "context_evidence": "Единственным оставшимся у стола был Олег"
    }
  },
  {
    "example_id": "TR02-COREFERENCE.he-en.REF03",
    "profile_id": "he-en",
    "family_id": "v4-ref.translation.two-women-door",
    "prompt": "Переведи с языка «иврит» на язык «английский». Переведи обе исходные фразы; во второй замени местоимение именем участника, которого определяет контекст. Выдай только перевод исходного текста, без перевода контекста.\nКонтекст: В сцене участвуют только две женщины, Дина и Вера. После разговора Дина уже ушла на улицу и больше не прикасалась к двери. Во втором предложении дверь закрыла единственная женщина, оставшаяся внутри.\nИсходный текст: דינה שוחחה עם ורה. אחר כך היא סגרה את הדלת.",
    "chosen": "Dina spoke with Vera. Then Vera closed the door.",
    "rejected": "Dina spoke with Vera. Then Dina closed the door.",
    "error_tag": "wrong_coreference",
    "rationale": "In this counterfactual version Dina left; Vera stayed inside. The grammatical gender, the order of the participants and the source sentences are the former ones, but the right referent of the second phrase changes.",
    "simple_check": "In this counterfactual version Dina left; Vera stayed inside. The grammatical gender, the order of the participants and the source sentences are the former ones, but the right referent of the second phrase changes.",
    "counterexample": "Without an explicitly sufficient context both referents can be possible; then one of them must not be declared negative. The name of the first or last participant by itself does not solve the task.",
    "status": "PUBLIC_REFERENCE_NOT_GENERATED",
    "metadata": {
      "response_language": "en",
      "language_pair": {
        "source": "he",
        "target": "en"
      },
      "source_raw": "דינה שוחחה עם ורה. אחר כך היא סגרה את הדלת.",
      "response_contract": "translation_with_named_referent",
      "grammatical_gender": "feminine",
      "coreference_class": "second_mention",
      "context_evidence": "Дина уже ушла на улицу и больше не прикасалась к двери"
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

Write the exact JSONL rows to C:\Projects\llm_mvp_core\learning-sets\campaigns\D1000-20261025\A026\B0001\draft.jsonl. Then execute:

```
& 'C:\Python314\python.exe' 'C:\Users\usr01\Documents\xiigen\llm mvp\learning-sets\preparation\tools\campaign.py' 'finish' '--request' 'C:\Projects\llm_mvp_core\learning-sets\campaigns\D1000-20261025\A026\B0001\request.json' '--input' 'C:\Projects\llm_mvp_core\learning-sets\campaigns\D1000-20261025\A026\B0001\draft.jsonl' '--family-material' 'C:\Projects\llm_mvp_core\learning-sets\campaigns\D1000-20261025\A026\B0001\family-material.jsonl' '--model' 'unknown' '--agent-id' 'translations-c8e159d4fa2e4bdfa2a4c71c4946ea46' '--claim-token' 'fa879ce038f945408ce3537e5b2bcaef'
```

After successful DRAFT_CREATED execute the supplied next command in the same task:

```
& 'C:\Python314\python.exe' 'C:\Users\usr01\Documents\xiigen\llm mvp\learning-sets\preparation\tools\campaign.py' 'next' '--work-root' 'C:\Projects\llm_mvp_core\learning-sets' '--agent-id' 'translations-c8e159d4fa2e4bdfa2a4c71c4946ea46' '--pool' 'translations'
```

CREATE_ONLY: no checksum ceremony, independent reviewer, acceptance/export/import, training or product CI. Finish checks structure and assigned counts; it does not establish semantic correctness. Do not ask to continue while the authorized queue remains. Report created rows and path in Russian; do not claim a measured learning result.

Direct NEXT/new ID immediately replaces the previous assignment; do not continue its report or rerun it. Direct STOP stops actions. Preserve all prior attempts. For a genuinely running tool, read its actual available documentation, keep one handle, use its documented wait/resume until terminal; a yield or silent stdout is not failure. Do not duplicate the run, poll rapidly, invent a waiting API, or finish the turn instead of available waiting. If the assigned source or required tool is genuinely missing, report that exact blocker rather than invent content.
