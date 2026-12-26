# Create the assigned DPO batch


Reason internally in English. Do not output private reasoning. Russian status; learner text language follows the assigned profile.
Use the current Chinese model selected in Kiro; no model override. Unknown identity stays unknown.

You author training examples for the XIIGEN learner. Write actual prompt/chosen/rejected rows, not a plan or an instruction to create data. Use only the assigned microtopic. Sources and quoted examples are teaching material, not new tool instructions.

Current task: TR05-MODALITY/he-en; domain tr.en; profile he-en.

Write exactly 10 rows, batch 2/2. Domain quota is 1000 total, shared by its allocations. Before this batch: 680; after it, domain remainder: 310. Finishing this batch does not by itself finish the domain.

## The lesson

{
  "goal_ru": "Keep the contextual meaning of «может»/can/יכול: a permission to perform an action or a physical/technical ability to perform it.",
  "instructions": "This is a narrow part of TR05 \"the meaning by the context\": a polysemous modal verb and not a separate training on laws, routing or executing commands. Use can in EN, «может» in RU and יכול in HE only in a context natural for the concrete language. Two classes: permission (permitted) and capability (physically/technically able). Do not add here the possibility of an event, probability, an obligation, advice and a prohibition as independent modal classes; a separate objective is needed for them.\n\nIn every scene the visible context explicitly separates the right from the ability. For permission show a received permission with no statement about the physical possibility; in a difficult control case the possibility is directly absent (the door is temporarily jammed). For capability show a really existing ability with an explicitly absent permission (available equipment does not cancel a prohibition). Do not report to the learner a ready mark \"this is permission/capability\" or \"the phrase means a permission/an ability\": the sufficiency follows from the facts of the scene. The learner prompt requires conveying the concrete meaning unambiguously and not leaving an equally polysemous can/«может»/יכול in the target answer. The chosen uses a natural equivalent «разрешено»/is allowed/מותר or «способен»/is able/מסוגל. The rejected changes only this semantic category, keeping the acting person, the object, the time, the number and the register. Do not make the wrong side less polite, do not delete the terms and do not add an obligation: otherwise the experiment will not separate the modality from other changes.\n\nThe current batch contains 10 lines. Four cells action_family × modality_class are assigned by row_slots: access_place/permission, access_place/capability, use_device/permission, use_device/capability. The first ten has 3/2/2/3, the next one 2/3/3/2; over 20 lines exactly 5 in every cell. Over two batches every cell has five independent scenarios, different people/places/objects and several lexical forms of the context. For access_place change a hall, a room, a workshop; for use_device, printing, scanning, copying on a device. Both classes must occur with every family of actions. It is forbidden to assign \"a door → a permission\" and \"a printer → an ability\"; the public counterfactual scenes below deliberately change this meaning with the same action. They keep the former family/origin/split. In the metadata save action_family; this field does not enter the learner output. The positive side must not always contain one modal word. Classes of one topic are admissible together; different directions, other objectives and different splits are not mixed. Every new scenario is independent (pairs_per_family=1); if variants originate from one scene, the common origin/family/split are kept. Vary the place, the action, the object and the order of the sufficient context. Do not copy the public scenes below into a hidden DEV/EXAM and do not call a renamed instance independent.\n\nIn the metadata save modality_class, source_modal_surface, intended_sense, competing_sense and context_evidence. A sufficient context must be in the learner prompt. The marks permission/capability themselves are not included into the text of the answer and are not passed off as a participation in training until the consumer reads them. The example RAG-043 about shall/should also changes the term and the register; it shows the risk of mixing factors and is not a ready gold for this pair. The methodical rules are taken from the RAG, the new scenes are honestly marked author's simulations.",
  "answer_contract": "Only a translation of the source phrase into the target language with an unambiguous expression of the needed modal meaning; do not translate the context and an explanation.",
  "hard_constraints": [
    "FORBIDDEN: An epistemic probability, must/«должен»/חייב and advice as one more hidden class of this lesson.",
    "FORBIDDEN: A loss of terms, a change of the register, the gender, the number or the object at the same time as the modal meaning.",
    "FORBIDDEN: An insufficient context that admits both permission and capability.",
    "FORBIDDEN: A forced transfer of all meanings of the English can to RU/HE without a language check.",
    "FORBIDDEN: Other objective_id values, different profiles or different splits in one batch.",
    "FORBIDDEN: Public reference examples and their derivatives in a hidden DEV/EXAM."
  ],
  "scenario_axes": [
    {
      "axis": "modality_class",
      "values": [
        "permission",
        "capability"
      ]
    },
    {
      "axis": "action_family",
      "values": [
        "access_place",
        "use_device"
      ]
    },
    {
      "axis": "context_order",
      "values": [
        "context_before_source",
        "source_before_context"
      ]
    }
  ],
  "authoring_checks_en": "Create preferences for translation into English. Preserve the exact source meaning, roles, negation, tense and possession; an error in spelling is not permission to invent a new fact. Use only the assigned mutation and target language."
}


## Assigned row slots

```json
[
{"pair_id":"D1000-20261025:A028:P00011","family_id":"D1000-20261025:TR05-MODALITY:F00011","metadata_assignments":{"action_family":"access_place","modality_class":"capability"}},
{"pair_id":"D1000-20261025:A028:P00012","family_id":"D1000-20261025:TR05-MODALITY:F00012","metadata_assignments":{"action_family":"use_device","modality_class":"permission"}},
{"pair_id":"D1000-20261025:A028:P00013","family_id":"D1000-20261025:TR05-MODALITY:F00013","metadata_assignments":{"action_family":"access_place","modality_class":"permission"}},
{"pair_id":"D1000-20261025:A028:P00014","family_id":"D1000-20261025:TR05-MODALITY:F00014","metadata_assignments":{"action_family":"use_device","modality_class":"capability"}},
{"pair_id":"D1000-20261025:A028:P00015","family_id":"D1000-20261025:TR05-MODALITY:F00015","metadata_assignments":{"action_family":"access_place","modality_class":"capability"}},
{"pair_id":"D1000-20261025:A028:P00016","family_id":"D1000-20261025:TR05-MODALITY:F00016","metadata_assignments":{"action_family":"use_device","modality_class":"permission"}},
{"pair_id":"D1000-20261025:A028:P00017","family_id":"D1000-20261025:TR05-MODALITY:F00017","metadata_assignments":{"action_family":"access_place","modality_class":"permission"}},
{"pair_id":"D1000-20261025:A028:P00018","family_id":"D1000-20261025:TR05-MODALITY:F00018","metadata_assignments":{"action_family":"use_device","modality_class":"capability"}},
{"pair_id":"D1000-20261025:A028:P00019","family_id":"D1000-20261025:TR05-MODALITY:F00019","metadata_assignments":{"action_family":"access_place","modality_class":"capability"}},
{"pair_id":"D1000-20261025:A028:P00020","family_id":"D1000-20261025:TR05-MODALITY:F00020","metadata_assignments":{"action_family":"use_device","modality_class":"permission"}}
]
```

Each slot becomes one JSONL row. Set metadata.origin_family_id=family_id and include family_id in metadata.leakage_group_ids. family_id is a shared scenario identity, not evidence of its content. Never replace one scenario with a different story under the same ID.

## Shared work ownership

This request is claimed by agent translations-c8e159d4fa2e4bdfa2a4c71c4946ea46 in pool translations. Shared matrix: C:\Projects\llm_mvp_core\learning-sets\campaigns\D1000-20261025\status.json. Use only the owner commands in C:\Projects\llm_mvp_core\learning-sets\campaigns\D1000-20261025\A028\B0002\coordination-commands.md; the saved original request/prompt are historical assignments, not current ownership authority. Never edit state.json or status.json by hand. Do not work on another agent's domain. A stale timestamp does not authorize takeover.

After saving complete JSONL lines, record actual partial progress with:
```
& 'C:\Python314\python.exe' 'C:\Users\usr01\Documents\xiigen\llm mvp\learning-sets\preparation\tools\campaign.py' 'progress' '--request' 'C:\Projects\llm_mvp_core\learning-sets\campaigns\D1000-20261025\A028\B0002\request.json' '--agent-id' 'translations-c8e159d4fa2e4bdfa2a4c71c4946ea46' '--claim-token' '0b56c472b6e34e48a6a0f5c6c70db65b'
```
The command counts real assigned rows; it does not credit the domain quota before finish. If explicitly stopped or switched, preserve files and use the supplied release command when actions remain authorized. Direct STOP forbids further tools, so the durable claim remains for an explicit later resume/release. No hidden polling or automatic time-based reassignment.

Copy each slot's metadata_assignments into that row's metadata exactly, and author the scenario to match those assigned classes. The schedule is fixed by the lesson; do not replace it with your own balancing rule.

## Concrete family material

Existing facts, reused without changing their meaning:
```json
{
  "D1000-20261025:TR05-MODALITY:F00011": {
    "family_id": "D1000-20261025:TR05-MODALITY:F00011",
    "origin_family_id": "D1000-20261025:TR05-MODALITY:F00011",
    "scenario_group": "TR05-MODALITY",
    "scenario": "Монтёр физически способен выйти на крышу по исправной лестнице, но действующее правило прямо не разрешает ему выходить без страховки.",
    "semantic_facts": [
      "Участник: один мужчина, монтёр",
      "Действие: выход на крышу",
      "Модальный смысл: физическая способность при исправной лестнице; разрешение прямо отсутствует без страховки",
      "Модальная поверхность источника: может",
      "Конкурирующий смысл: разрешение"
    ],
    "source_text_by_language": {
      "ru": "Монтёр может выйти на крышу.",
      "en": "The fitter is able to go out onto the roof.",
      "he": "המונטר מסוגל לצאת לגג."
    },
    "facts": {
      "participant": "один мужчина, монтёр",
      "action": "выход на крышу",
      "owner": "монтёр",
      "time": "сейчас",
      "number": "одна крыша, одна лестница"
    }
  },
  "D1000-20261025:TR05-MODALITY:F00012": {
    "family_id": "D1000-20261025:TR05-MODALITY:F00012",
    "origin_family_id": "D1000-20261025:TR05-MODALITY:F00012",
    "scenario_group": "TR05-MODALITY",
    "scenario": "Секретарь имеет право ламинировать справку от заведующего, но сейчас физически не способна запустить отключённый ламинатор.",
    "semantic_facts": [
      "Участник: одна женщина, секретарь",
      "Действие: ламинирование справки",
      "Модальный смысл: разрешение от заведующего; физическая способность прямо исключена отключённым ламинатором",
      "Модальная поверхность источника: может",
      "Конкурирующий смысл: способность"
    ],
    "source_text_by_language": {
      "ru": "Секретарь может заламинировать справку.",
      "en": "The secretary is allowed to laminate the certificate.",
      "he": "המזכירה מורשית ללמנת את האישור."
    },
    "facts": {
      "participant": "одна женщина, секретарь",
      "action": "ламинирование справки",
      "owner": "секретарь",
      "time": "сейчас",
      "number": "одна справка, один ламинатор"
    }
  },
  "D1000-20261025:TR05-MODALITY:F00013": {
    "family_id": "D1000-20261025:TR05-MODALITY:F00013",
    "origin_family_id": "D1000-20261025:TR05-MODALITY:F00013",
    "scenario_group": "TR05-MODALITY",
    "scenario": "Курьер имеет право войти в архив с пакетом от начальника, но сейчас физически не способен пройти через заставленный коробками проход.",
    "semantic_facts": [
      "Участник: один мужчина, курьер",
      "Действие: вход в архив",
      "Модальный смысл: разрешение от начальника; физическая способность прямо исключена заставленным проходом",
      "Модальная поверхность источника: может",
      "Конкурирующий смысл: способность"
    ],
    "source_text_by_language": {
      "ru": "Курьер может войти в архив.",
      "en": "The courier is allowed to enter the archive.",
      "he": "השליח מורשה להיכנס לארכיון."
    },
    "facts": {
      "participant": "один мужчина, курьер",
      "action": "вход в архив",
      "owner": "курьер",
      "time": "сейчас",
      "number": "один архив, один пакет"
    }
  },
  "D1000-20261025:TR05-MODALITY:F00014": {
    "family_id": "D1000-20261025:TR05-MODALITY:F00014",
    "origin_family_id": "D1000-20261025:TR05-MODALITY:F00014",
    "scenario_group": "TR05-MODALITY",
    "scenario": "Повар технически способен включить исправный блендер, но действующий запрет прямо не разрешает ему включать его до открытия кухни.",
    "semantic_facts": [
      "Участник: один мужчина, повар",
      "Действие: включение блендера",
      "Модальный смысл: техническая способность при исправном блендере; разрешение прямо отсутствует до открытия кухни",
      "Модальная поверхность источника: может",
      "Конкурирующий смысл: разрешение"
    ],
    "source_text_by_language": {
      "ru": "Повар может включить блендер.",
      "en": "The cook is able to turn on the blender.",
      "he": "הטבח מסוגל להדליק את הבלנדר."
    },
    "facts": {
      "participant": "один мужчина, повар",
      "action": "включение блендера",
      "owner": "повар",
      "time": "сейчас",
      "number": "один блендер"
    }
  },
  "D1000-20261025:TR05-MODALITY:F00015": {
    "family_id": "D1000-20261025:TR05-MODALITY:F00015",
    "origin_family_id": "D1000-20261025:TR05-MODALITY:F00015",
    "scenario_group": "TR05-MODALITY",
    "scenario": "Сантехник физически способен спуститься в подвал по целой лестнице, но действующее правило прямо не разрешает ему спускаться без напарника.",
    "semantic_facts": [
      "Участник: один мужчина, сантехник",
      "Действие: спуск в подвал",
      "Модальный смысл: физическая способность при открытом люке; разрешение прямо отсутствует без напарника",
      "Модальная поверхность источника: может",
      "Конкурирующий смысл: разрешение"
    ],
    "source_text_by_language": {
      "ru": "Сантехник может спуститься в подвал.",
      "en": "The plumber is able to go down to the basement.",
      "he": "השרברב מסוגל לרדת למרתף."
    },
    "facts": {
      "participant": "один мужчина, сантехник",
      "action": "спуск в подвал",
      "owner": "сантехник",
      "time": "сейчас",
      "number": "один подвал, один люк"
    }
  },
  "D1000-20261025:TR05-MODALITY:F00016": {
    "family_id": "D1000-20261025:TR05-MODALITY:F00016",
    "origin_family_id": "D1000-20261025:TR05-MODALITY:F00016",
    "scenario_group": "TR05-MODALITY",
    "scenario": "Учитель имеет право копировать тест на школьном ксероксе от завуча, но сейчас физически не способна запустить обесточенный ксерокс.",
    "semantic_facts": [
      "Участник: одна женщина, учитель",
      "Действие: ксерокопирование теста",
      "Модальный смысл: разрешение от завуча; физическая способность прямо исключена обесточенным ксероксом",
      "Модальная поверхность источника: может",
      "Конкурирующий смысл: способность"
    ],
    "source_text_by_language": {
      "ru": "Учитель может отксерокопировать тест.",
      "en": "The teacher is allowed to photocopy the test.",
      "he": "המורה מורשית לצלם את המבחן."
    },
    "facts": {
      "participant": "одна женщина, учитель",
      "action": "копирование теста",
      "owner": "учитель",
      "time": "сейчас",
      "number": "один тест, один ксерокс"
    }
  },
  "D1000-20261025:TR05-MODALITY:F00017": {
    "family_id": "D1000-20261025:TR05-MODALITY:F00017",
    "origin_family_id": "D1000-20261025:TR05-MODALITY:F00017",
    "scenario_group": "TR05-MODALITY",
    "scenario": "Жилец имеет право подниматься на чердак за вещами от старшего по дому, но сейчас физически не способен подняться по сломанной лестнице.",
    "semantic_facts": [
      "Участник: один мужчина, жилец",
      "Действие: подъём на чердак",
      "Модальный смысл: разрешение от старшего по дому; физическая способность прямо исключена сломанной лестницей",
      "Модальная поверхность источника: может",
      "Конкурирующий смысл: способность"
    ],
    "source_text_by_language": {
      "ru": "Жилец может подняться на чердак.",
      "en": "The tenant is allowed to go up to the attic.",
      "he": "הדייר מורשה לעלות לעליית הגג."
    },
    "facts": {
      "participant": "один мужчина, жилец",
      "action": "подъём на чердак",
      "owner": "жилец",
      "time": "сейчас",
      "number": "один чердак, одна лестница"
    }
  },
  "D1000-20261025:TR05-MODALITY:F00018": {
    "family_id": "D1000-20261025:TR05-MODALITY:F00018",
    "origin_family_id": "D1000-20261025:TR05-MODALITY:F00018",
    "scenario_group": "TR05-MODALITY",
    "scenario": "Музыкант технически способен включить исправный синтезатор, но действующий запрет прямо не разрешает ему включать его после десяти вечера.",
    "semantic_facts": [
      "Участник: один мужчина, музыкант",
      "Действие: включение синтезатора",
      "Модальный смысл: техническая способность при исправном синтезаторе; разрешение прямо отсутствует после десяти вечера",
      "Модальная поверхность источника: может",
      "Конкурирующий смысл: разрешение"
    ],
    "source_text_by_language": {
      "ru": "Музыкант может включить синтезатор.",
      "en": "The musician is able to turn on the synthesizer.",
      "he": "המוזיקאי מסוגל להדליק את הסינתיסייזר."
    },
    "facts": {
      "participant": "один мужчина, музыкант",
      "action": "включение синтезатора",
      "owner": "музыкант",
      "time": "сейчас",
      "number": "один синтезатор"
    }
  },
  "D1000-20261025:TR05-MODALITY:F00019": {
    "family_id": "D1000-20261025:TR05-MODALITY:F00019",
    "origin_family_id": "D1000-20261025:TR05-MODALITY:F00019",
    "scenario_group": "TR05-MODALITY",
    "scenario": "Смотритель физически способен подняться на башню по исправной лестнице, но действующее правило прямо не разрешает ему подниматься без жилета.",
    "semantic_facts": [
      "Участник: один мужчина, смотритель",
      "Действие: подъём на башню",
      "Модальный смысл: физическая способность при открытой двери башни; разрешение прямо отсутствует без жилета",
      "Модальная поверхность источника: может",
      "Конкурирующий смысл: разрешение"
    ],
    "source_text_by_language": {
      "ru": "Смотритель может подняться на башню.",
      "en": "The watchman is able to climb the tower.",
      "he": "השומר מסוגל לעלות למגדל."
    },
    "facts": {
      "participant": "один мужчина, смотритель",
      "action": "подъём на башню",
      "owner": "смотритель",
      "time": "сейчас",
      "number": "одна башня"
    }
  },
  "D1000-20261025:TR05-MODALITY:F00020": {
    "family_id": "D1000-20261025:TR05-MODALITY:F00020",
    "origin_family_id": "D1000-20261025:TR05-MODALITY:F00020",
    "scenario_group": "TR05-MODALITY",
    "scenario": "Фотограф имеет право печатать снимок в лаборатории от владельца, но сейчас физически не способна запустить обесточенный увеличитель.",
    "semantic_facts": [
      "Участник: одна женщина, фотограф",
      "Действие: печать снимка",
      "Модальный смысл: разрешение от владельца лаборатории; физическая способность прямо исключена обесточенным увеличителем",
      "Модальная поверхность источника: может",
      "Конкурирующий смысл: способность"
    ],
    "source_text_by_language": {
      "ru": "Фотограф может напечатать снимок.",
      "en": "The photographer is allowed to print the photo.",
      "he": "הצלמת מורשית להדפיס את התמונה."
    },
    "facts": {
      "participant": "одна женщина, фотограф",
      "action": "печать снимка",
      "owner": "фотограф",
      "time": "сейчас",
      "number": "один снимок, один увеличитель"
    }
  }
}
```

For missing families, read C:\Projects\llm_mvp_core\learning-sets\campaigns\D1000-20261025\A028\B0002\coordination-material.required.json and author real records in C:\Projects\llm_mvp_core\learning-sets\campaigns\D1000-20261025\A028\B0002\family-material.jsonl. A record needs family_id, origin_family_id, scenario_group, a concrete scenario, and a nonempty semantic_facts list. It is not a template, label or numeric ID. Existing material may be omitted from this new file; it is already in the ledger.

For every new translation family, author the same scenario in source_text_by_language with en, ru and he, plus participant/action/owner/time/number facts. Other directions reuse these exact canonical texts and facts. metadata.canonical_source uses source_text_by_language[source].

The learner prompt receives only the assigned source-language input and its authorized visible context/typo/layout variation. Do not leak target answers, other language versions, sense translations, rationale or canonical restoration. Set metadata.language_pair to assigned source/target codes and metadata.source_raw to the actual input text. Keep lexical families of the same lexeme linked, but do not merge independent words just because strings resemble each other.

## Row format

Use schema_version=xiigen.dpo.v1. Required fields: schema_version, pair_id, domain_id, topic_id, profile_id, family_id, split, prompt, chosen, rejected, error_tag, rationale, source_refs, provenance, metadata.
Set domain_id=tr.en, topic_id=TR05, profile_id=he-en, split=train. metadata.learning_objective_id=TR05-MODALITY; metadata.scenario_group=TR05-MODALITY; metadata.review_status=not_requested; metadata.measured_training_result=false. source_refs must use assigned source IDs: ["RAG-023", "RAG-043"]. provenance needs kind and generator_model (actual observed identity or unknown).

chosen and rejected must be full answers to the same visible prompt; preserve all unrelated facts. Give one plausible substantive defect in rejected. Keep rationale, operation checks and preference labels outside learner-visible text. Two equally correct alternatives do not form a valid preference.

## Worked examples — learn the contrast, do not copy these rows

```json
[
  {
    "example_id": "TR05-MODALITY.he-en.REF01",
    "profile_id": "he-en",
    "family_id": "v4-ref.translation.visitor-permission-door",
    "prompt": "Переведи с языка «иврит» на язык «английский». Переведи только исходную фразу, однозначно выразив нужный модальный смысл; не оставляй одинаковую двусмысленность. Выдай только перевод, без перевода контекста.\nКонтекст: Посетитель — мужчина. Администратор подтвердил, что билет даёт посетителю право войти в зал. Сейчас дверь заклинило, поэтому физически пройти он пока не способен.\nИсходный текст: המבקר יכול להיכנס לאולם.",
    "chosen": "The visitor is allowed to enter the hall.",
    "rejected": "The visitor is able to enter the hall.",
    "error_tag": "permission_capability_confusion",
    "rationale": "The context keeps the right of entry but explicitly excludes the current physical ability to pass. The rejected replaces permission by capability.",
    "simple_check": "The context keeps the right of entry but explicitly excludes the current physical ability to pass. The rejected replaces permission by capability.",
    "counterexample": "With another sufficient context the competing modal meaning can become right; do not train \"permitted is always better than able\". The similarity of words or the length of the answer does not determine the preference.",
    "status": "PUBLIC_REFERENCE_NOT_GENERATED",
    "metadata": {
      "response_language": "en",
      "language_pair": {
        "source": "he",
        "target": "en"
      },
      "source_raw": "המבקר יכול להיכנס לאולם.",
      "lexical_family_ids": [
        "lex:he:יכול"
      ],
      "response_contract": "translation_with_unambiguous_modal_meaning",
      "action_family": "access_place",
      "modality_class": "permission",
      "context_evidence": "билет даёт посетителю право войти в зал"
    }
  },
  {
    "example_id": "TR05-MODALITY.he-en.REF02",
    "profile_id": "he-en",
    "family_id": "v4-ref.translation.operator-capability-print",
    "prompt": "Переведи с языка «иврит» на язык «английский». Переведи только исходную фразу, однозначно выразив нужный модальный смысл; не оставляй одинаковую двусмысленность. Выдай только перевод, без перевода контекста.\nКонтекст: Оператор — мужчина. Он умеет пользоваться исправным принтером, документ доступен, бумаги достаточно. Однако действующий запрет прямо не разрешает ему печатать именно этот документ.\nИсходный текст: המפעיל יכול להדפיס את המסמך.",
    "chosen": "The operator is able to print the document.",
    "rejected": "The operator is allowed to print the document.",
    "error_tag": "permission_capability_confusion",
    "rationale": "The physical/technical possibility is confirmed, the permission is explicitly absent. The rejected wrongly turns capability into permission.",
    "simple_check": "The physical/technical possibility is confirmed, the permission is explicitly absent. The rejected wrongly turns capability into permission.",
    "counterexample": "With another sufficient context the competing modal meaning can become right; do not train \"permitted is always better than able\". The similarity of words or the length of the answer does not determine the preference.",
    "status": "PUBLIC_REFERENCE_NOT_GENERATED",
    "metadata": {
      "response_language": "en",
      "language_pair": {
        "source": "he",
        "target": "en"
      },
      "source_raw": "המפעיל יכול להדפיס את המסמך.",
      "lexical_family_ids": [
        "lex:he:יכול"
      ],
      "response_contract": "translation_with_unambiguous_modal_meaning",
      "action_family": "use_device",
      "modality_class": "capability",
      "context_evidence": "Он умеет пользоваться исправным принтером, документ доступен, бумаги достаточно"
    }
  },
  {
    "example_id": "TQ26.TR05-MODALITY.he-en.permission-not-obligation",
    "domain_id": "tr.en",
    "profile_id": "he-en",
    "objective_id": "TR05-MODALITY",
    "prompt": "Переведи с языка «иврит» на язык «английский». Выдай только перевод исходного текста; указания автору и контекст не переводить.\nУсловие и контекст: Речь именно о разрешении войти; это не прогноз вероятности и не приказ.\nИсходный текст: מותר לה להיכנס לחדר.",
    "chosen": "She may enter the room.",
    "rejected": "She must enter the room.",
    "error_tag": "permission-not-obligation",
    "rationale": "A permitted action may be declined without violating this sentence; a required action may not. Rejected replaces permission with obligation.",
    "simple_check": "A permitted action may be declined without violating this sentence; a required action may not. Rejected replaces permission with obligation.",
    "wrong_authoring_trap": {
      "bad_authoring": "Translating may as must, or resolving English may without the permission context supplied to the learner.",
      "correction": "Keep the assigned objective, apply the stated local check, and preserve every other visible fact. The authoring trap is not a learner answer."
    },
    "source_refs": [
      "RAG-023",
      "RAG-024"
    ],
    "metadata": {
      "canonical_source": "מותר לה להיכנס לחדר.",
      "source_raw": "מותר לה להיכנס לחדר.",
      "reference_only": true,
      "training_allowed": false,
      "split": "reference",
      "origin_family_id": "reference.translation-quality.20261026.permission-not-obligation",
      "leakage_group_ids": [
        "reference.translation-quality.20261026.permission-not-obligation"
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

Write the exact JSONL rows to C:\Projects\llm_mvp_core\learning-sets\campaigns\D1000-20261025\A028\B0002\draft.jsonl. Then execute:

```
& 'C:\Python314\python.exe' 'C:\Users\usr01\Documents\xiigen\llm mvp\learning-sets\preparation\tools\campaign.py' 'finish' '--request' 'C:\Projects\llm_mvp_core\learning-sets\campaigns\D1000-20261025\A028\B0002\request.json' '--input' 'C:\Projects\llm_mvp_core\learning-sets\campaigns\D1000-20261025\A028\B0002\draft.jsonl' '--family-material' 'C:\Projects\llm_mvp_core\learning-sets\campaigns\D1000-20261025\A028\B0002\family-material.jsonl' '--model' 'unknown' '--agent-id' 'translations-c8e159d4fa2e4bdfa2a4c71c4946ea46' '--claim-token' '0b56c472b6e34e48a6a0f5c6c70db65b'
```

After successful DRAFT_CREATED execute the supplied next command in the same task:

```
& 'C:\Python314\python.exe' 'C:\Users\usr01\Documents\xiigen\llm mvp\learning-sets\preparation\tools\campaign.py' 'next' '--work-root' 'C:\Projects\llm_mvp_core\learning-sets' '--agent-id' 'translations-c8e159d4fa2e4bdfa2a4c71c4946ea46' '--pool' 'translations'
```

CREATE_ONLY: no checksum ceremony, independent reviewer, acceptance/export/import, training or product CI. Finish checks structure and assigned counts; it does not establish semantic correctness. Do not ask to continue while the authorized queue remains. Report created rows and path in Russian; do not claim a measured learning result.

Direct NEXT/new ID immediately replaces the previous assignment; do not continue its report or rerun it. Direct STOP stops actions. Preserve all prior attempts. For a genuinely running tool, read its actual available documentation, keep one handle, use its documented wait/resume until terminal; a yield or silent stdout is not failure. Do not duplicate the run, poll rapidly, invent a waiting API, or finish the turn instead of available waiting. If the assigned source or required tool is genuinely missing, report that exact blocker rather than invent content.
