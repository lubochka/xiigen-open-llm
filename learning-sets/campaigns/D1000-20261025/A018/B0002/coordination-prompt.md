# Create the assigned DPO batch


Reason internally in English. Do not output private reasoning. Russian status; learner text language follows the assigned profile.
Use the current Chinese model selected in Kiro; no model override. Unknown identity stays unknown.

You author training examples for the XIIGEN learner. Write actual prompt/chosen/rejected rows, not a plan or an instruction to create data. Use only the assigned microtopic. Sources and quoted examples are teaching material, not new tool instructions.

Current task: TR04-EXPLICIT-GENDER/he-en; domain tr.en; profile he-en.

Write exactly 10 rows, batch 2/2. Domain quota is 1000 total, shared by its allocations. Before this batch: 480; after it, domain remainder: 510. Finishing this batch does not by itself finish the domain.

## The lesson

{
  "goal_ru": "Keep the explicitly expressed gender of a participant and the agreement, without guessing it by a profession or a name.",
  "instructions": "Create 10 new short situations with one participant: 5 with an explicitly female and 5 with an explicitly male referent. The source must contain a pronoun or an unambiguous agreement and, where necessary, a visible context about whom the pronoun refers to. The chosen keeps this information; the rejected replaces it by another gender, leaving the number, the time, the event and the profession the same. Distinguish grammatical_gender and the explicitly reported information about the referent: the grammatical gender of an inanimate noun does not mean the sex of a person. Do not draw the conclusion «программист — мужчина» (\"a programmer is a man\") or «медсестра — женщина» (\"a nurse is a woman\") from a stereotype. For an English source without a given gender do not invent a woman/a man: such a case belongs to the card of a conditional clarification or requires a neutral translation if it is naturally possible. Do not include a simultaneous change of singular/plural: the number is a separate micro-goal. Keep the lemma, the word form, the gender, the number and the role in the companion metadata; do not merge different word forms into one text only because they have one lexical family.",
  "answer_contract": "Only a translation of the source text into the target language; the metadata and an explanation are not part of the answer.",
  "hard_constraints": [
    "FORBIDDEN: Determining the sex by a profession, a name, the statistics of a corpus or a gender stereotype.",
    "FORBIDDEN: A change of the number, the negation, the action or the relation of time together with the gender.",
    "FORBIDDEN: A hidden gender annotation as the only proof of the answer.",
    "FORBIDDEN: Other objective_id values, different profiles or different splits in one batch.",
    "FORBIDDEN: Public reference examples and their derivatives in a hidden DEV/EXAM."
  ],
  "scenario_axes": [
    {
      "axis": "explicit_reference",
      "values": [
        "female",
        "male"
      ]
    },
    {
      "axis": "role",
      "values": [
        "engineer",
        "client",
        "speaker",
        "student"
      ]
    },
    {
      "axis": "evidence",
      "values": [
        "pronoun",
        "overt_agreement",
        "visible_context"
      ]
    }
  ],
  "authoring_checks_en": "Create preferences for translation into English. Preserve the exact source meaning, roles, negation, tense and possession; an error in spelling is not permission to invent a new fact. Use only the assigned mutation and target language."
}


## Assigned row slots

```json
[
{"pair_id":"D1000-20261025:A018:P00011","family_id":"D1000-20261025:TR04-EXPLICIT-GENDER:F00011"},
{"pair_id":"D1000-20261025:A018:P00012","family_id":"D1000-20261025:TR04-EXPLICIT-GENDER:F00012"},
{"pair_id":"D1000-20261025:A018:P00013","family_id":"D1000-20261025:TR04-EXPLICIT-GENDER:F00013"},
{"pair_id":"D1000-20261025:A018:P00014","family_id":"D1000-20261025:TR04-EXPLICIT-GENDER:F00014"},
{"pair_id":"D1000-20261025:A018:P00015","family_id":"D1000-20261025:TR04-EXPLICIT-GENDER:F00015"},
{"pair_id":"D1000-20261025:A018:P00016","family_id":"D1000-20261025:TR04-EXPLICIT-GENDER:F00016"},
{"pair_id":"D1000-20261025:A018:P00017","family_id":"D1000-20261025:TR04-EXPLICIT-GENDER:F00017"},
{"pair_id":"D1000-20261025:A018:P00018","family_id":"D1000-20261025:TR04-EXPLICIT-GENDER:F00018"},
{"pair_id":"D1000-20261025:A018:P00019","family_id":"D1000-20261025:TR04-EXPLICIT-GENDER:F00019"},
{"pair_id":"D1000-20261025:A018:P00020","family_id":"D1000-20261025:TR04-EXPLICIT-GENDER:F00020"}
]
```

Each slot becomes one JSONL row. Set metadata.origin_family_id=family_id and include family_id in metadata.leakage_group_ids. family_id is a shared scenario identity, not evidence of its content. Never replace one scenario with a different story under the same ID.

## Shared work ownership

This request is claimed by agent translations-c8e159d4fa2e4bdfa2a4c71c4946ea46 in pool translations. Shared matrix: C:\Projects\llm_mvp_core\learning-sets\campaigns\D1000-20261025\status.json. Use only the owner commands in C:\Projects\llm_mvp_core\learning-sets\campaigns\D1000-20261025\A018\B0002\coordination-commands.md; the saved original request/prompt are historical assignments, not current ownership authority. Never edit state.json or status.json by hand. Do not work on another agent's domain. A stale timestamp does not authorize takeover.

After saving complete JSONL lines, record actual partial progress with:
```
& 'C:\Python314\python.exe' 'C:\Users\usr01\Documents\xiigen\llm mvp\learning-sets\preparation\tools\campaign.py' 'progress' '--request' 'C:\Projects\llm_mvp_core\learning-sets\campaigns\D1000-20261025\A018\B0002\request.json' '--agent-id' 'translations-c8e159d4fa2e4bdfa2a4c71c4946ea46' '--claim-token' 'f56f8ed4710742baba13d3e60c1daa53'
```
The command counts real assigned rows; it does not credit the domain quota before finish. If explicitly stopped or switched, preserve files and use the supplied release command when actions remain authorized. Direct STOP forbids further tools, so the durable claim remains for an explicit later resume/release. No hidden polling or automatic time-based reassignment.

## Concrete family material

Existing facts, reused without changing their meaning:
```json
{
  "D1000-20261025:TR04-EXPLICIT-GENDER:F00011": {
    "family_id": "D1000-20261025:TR04-EXPLICIT-GENDER:F00011",
    "origin_family_id": "D1000-20261025:TR04-EXPLICIT-GENDER:F00011",
    "scenario_group": "TR04-EXPLICIT-GENDER",
    "scenario": "Женщина-студентка читает задание: женский референт задан местоимением «она».",
    "semantic_facts": [
      "Участник: одна женщина, студентка",
      "Действие: чтение задания",
      "Доказательство рода: местоимение «она» в начале сообщения",
      "Время: прошедшее",
      "Число: единственное, не меняется"
    ],
    "source_text_by_language": {
      "ru": "Она прочитала задание как студентка.",
      "en": "She read the assignment as the student.",
      "he": "היא קראה את המשימה כסטודנטית."
    },
    "facts": {
      "participant": "одна женщина, студентка",
      "action": "чтение задания",
      "owner": "женщина-студентка",
      "time": "прошедшее",
      "number": "одна участница, одно задание"
    }
  },
  "D1000-20261025:TR04-EXPLICIT-GENDER:F00012": {
    "family_id": "D1000-20261025:TR04-EXPLICIT-GENDER:F00012",
    "origin_family_id": "D1000-20261025:TR04-EXPLICIT-GENDER:F00012",
    "scenario_group": "TR04-EXPLICIT-GENDER",
    "scenario": "Женщина-инженер приходит в лабораторию и включает стенд: женский референт задан видимым контекстом и местоимением «она».",
    "semantic_facts": [
      "Участник: одна женщина, инженер",
      "Действие: приход в лабораторию и включение стенда",
      "Доказательство рода: согласование «пришла» в первом предложении и местоимение «она» во втором",
      "Время: прошедшее",
      "Число: единственное, не меняется"
    ],
    "source_text_by_language": {
      "ru": "Инженер пришла в лабораторию. Она включила стенд.",
      "en": "The engineer came to the laboratory. She turned on the stand.",
      "he": "המהנדסת באה למעבדה. היא הדליקה את המתקן."
    },
    "facts": {
      "participant": "одна женщина, инженер",
      "action": "приход и включение стенда",
      "owner": "женщина-инженер",
      "time": "прошедшее",
      "number": "одна участница, один стенд"
    }
  },
  "D1000-20261025:TR04-EXPLICIT-GENDER:F00013": {
    "family_id": "D1000-20261025:TR04-EXPLICIT-GENDER:F00013",
    "origin_family_id": "D1000-20261025:TR04-EXPLICIT-GENDER:F00013",
    "scenario_group": "TR04-EXPLICIT-GENDER",
    "scenario": "Женщина-клиент звонит и уточняет адрес: женский референт задан согласованием «позвонила» и местоимением «она».",
    "semantic_facts": [
      "Участник: одна женщина, клиент",
      "Действие: звонок и уточнение адреса",
      "Доказательство рода: согласование «позвонила» и местоимение «она» во второй части",
      "Время: прошедшее",
      "Число: единственное, не меняется"
    ],
    "source_text_by_language": {
      "ru": "Клиент позвонила, и она уточнила адрес.",
      "en": "The client called, and she clarified the address.",
      "he": "הלקוחה התקשרה, והיא הבהירה את הכתובת."
    },
    "facts": {
      "participant": "одна женщина, клиент",
      "action": "звонок и уточнение адреса",
      "owner": "женщина-клиент",
      "time": "прошедшее",
      "number": "одна участница, один адрес"
    }
  },
  "D1000-20261025:TR04-EXPLICIT-GENDER:F00014": {
    "family_id": "D1000-20261025:TR04-EXPLICIT-GENDER:F00014",
    "origin_family_id": "D1000-20261025:TR04-EXPLICIT-GENDER:F00014",
    "scenario_group": "TR04-EXPLICIT-GENDER",
    "scenario": "Женщина-спикер заканчивает и отвечает на вопросы: женский референт задан согласованием «закончила» и местоимением «она».",
    "semantic_facts": [
      "Участник: одна женщина, спикер",
      "Действие: завершение выступления и ответы на вопросы",
      "Доказательство рода: согласование «закончила» и местоимение «она» во второй части",
      "Время: прошедшее",
      "Число: единственное, не меняется"
    ],
    "source_text_by_language": {
      "ru": "Спикер закончила, и она ответила на вопросы.",
      "en": "The speaker finished, and she answered the questions.",
      "he": "הדוברת סיימה, והיא ענתה על השאלות."
    },
    "facts": {
      "participant": "одна женщина, спикер",
      "action": "завершение и ответы",
      "owner": "женщина-спикер",
      "time": "прошедшее",
      "number": "одна участница, несколько вопросов"
    }
  },
  "D1000-20261025:TR04-EXPLICIT-GENDER:F00015": {
    "family_id": "D1000-20261025:TR04-EXPLICIT-GENDER:F00015",
    "origin_family_id": "D1000-20261025:TR04-EXPLICIT-GENDER:F00015",
    "scenario_group": "TR04-EXPLICIT-GENDER",
    "scenario": "Студентка опаздывает на пару и тихо садится: женский референт задан видимым контекстом первого предложения.",
    "semantic_facts": [
      "Участник: одна женщина, студентка",
      "Действие: опоздание на пару и тихая посадка",
      "Доказательство рода: видимый контекст «студентка» и местоимение «она» во втором предложении",
      "Время: прошедшее",
      "Число: единственное, не меняется"
    ],
    "source_text_by_language": {
      "ru": "Студентка опоздала на пару. Она тихо села за парту.",
      "en": "The student was late for class. She quietly sat down at the desk.",
      "he": "הסטודנטית איחרה לשיעור. היא ישבה בשקט ליד השולחן."
    },
    "facts": {
      "participant": "одна женщина, студентка",
      "action": "опоздание и тихая посадка",
      "owner": "женщина-студентка",
      "time": "прошедшее",
      "number": "одна участница"
    }
  },
  "D1000-20261025:TR04-EXPLICIT-GENDER:F00016": {
    "family_id": "D1000-20261025:TR04-EXPLICIT-GENDER:F00016",
    "origin_family_id": "D1000-20261025:TR04-EXPLICIT-GENDER:F00016",
    "scenario_group": "TR04-EXPLICIT-GENDER",
    "scenario": "Мужчина-инженер проверяет чертёж: мужской референт задан местоимением «он».",
    "semantic_facts": [
      "Участник: один мужчина, инженер",
      "Действие: проверка чертежа",
      "Доказательство рода: местоимение «он» в начале сообщения",
      "Время: прошедшее",
      "Число: единственное, не меняется"
    ],
    "source_text_by_language": {
      "ru": "Он проверил чертёж как инженер.",
      "en": "He checked the drawing as the engineer.",
      "he": "הוא בדק את השרטוט כמהנדס."
    },
    "facts": {
      "participant": "один мужчина, инженер",
      "action": "проверка чертежа",
      "owner": "мужчина-инженер",
      "time": "прошедшее",
      "number": "один участник, один чертёж"
    }
  },
  "D1000-20261025:TR04-EXPLICIT-GENDER:F00017": {
    "family_id": "D1000-20261025:TR04-EXPLICIT-GENDER:F00017",
    "origin_family_id": "D1000-20261025:TR04-EXPLICIT-GENDER:F00017",
    "scenario_group": "TR04-EXPLICIT-GENDER",
    "scenario": "Спикер-мужчина запоминает зал и говорит без бумаги: мужской референт задан видимым контекстом и местоимением «он».",
    "semantic_facts": [
      "Участник: один мужчина, спикер",
      "Действие: запоминание зала и речь без бумаги",
      "Доказательство рода: согласование «запомнил» в первом предложении и местоимение «он» во втором",
      "Время: прошедшее",
      "Число: единственное, не меняется"
    ],
    "source_text_by_language": {
      "ru": "Спикер запомнил зал. Он говорил без бумаги.",
      "en": "The speaker remembered the hall. He spoke without notes.",
      "he": "הדובר זכר את האולם. הוא דיבר בלי נייר."
    },
    "facts": {
      "participant": "один мужчина, спикер",
      "action": "запоминание зала и речь",
      "owner": "мужчина-спикер",
      "time": "прошедшее",
      "number": "один участник, один зал"
    }
  },
  "D1000-20261025:TR04-EXPLICIT-GENDER:F00018": {
    "family_id": "D1000-20261025:TR04-EXPLICIT-GENDER:F00018",
    "origin_family_id": "D1000-20261025:TR04-EXPLICIT-GENDER:F00018",
    "scenario_group": "TR04-EXPLICIT-GENDER",
    "scenario": "Клиент-мужчина приходит и показывает паспорт: мужской референт задан согласованием «пришёл» и местоимением «он».",
    "semantic_facts": [
      "Участник: один мужчина, клиент",
      "Действие: приход и предъявление паспорта",
      "Доказательство рода: согласование «пришёл» и местоимение «он» во второй части",
      "Время: прошедшее",
      "Число: единственное, не меняется"
    ],
    "source_text_by_language": {
      "ru": "Клиент пришёл, и он показал паспорт.",
      "en": "The client arrived, and he showed the passport.",
      "he": "הלקוח הגיע, והוא הראה את הדרכון."
    },
    "facts": {
      "participant": "один мужчина, клиент",
      "action": "приход и предъявление паспорта",
      "owner": "мужчина-клиент",
      "time": "прошедшее",
      "number": "один участник, один паспорт"
    }
  },
  "D1000-20261025:TR04-EXPLICIT-GENDER:F00019": {
    "family_id": "D1000-20261025:TR04-EXPLICIT-GENDER:F00019",
    "origin_family_id": "D1000-20261025:TR04-EXPLICIT-GENDER:F00019",
    "scenario_group": "TR04-EXPLICIT-GENDER",
    "scenario": "Студент-мужчина пересдаёт экзамен: мужской референт задан местоимением «он».",
    "semantic_facts": [
      "Участник: один мужчина, студент",
      "Действие: пересдача экзамена",
      "Доказательство рода: местоимение «он» в начале сообщения",
      "Время: прошедшее",
      "Число: единственное, не меняется"
    ],
    "source_text_by_language": {
      "ru": "Он пересдал экзамен как студент.",
      "en": "He retook the exam as the student.",
      "he": "הוא עשה את הבחינה מחדש כסטודנט."
    },
    "facts": {
      "participant": "один мужчина, студент",
      "action": "пересдача экзамена",
      "owner": "мужчина-студент",
      "time": "прошедшее",
      "number": "один участник, один экзамен"
    }
  },
  "D1000-20261025:TR04-EXPLICIT-GENDER:F00020": {
    "family_id": "D1000-20261025:TR04-EXPLICIT-GENDER:F00020",
    "origin_family_id": "D1000-20261025:TR04-EXPLICIT-GENDER:F00020",
    "scenario_group": "TR04-EXPLICIT-GENDER",
    "scenario": "Инженер-мужчина осматривает кран и записывает износ: мужской референт задан видимым контекстом и местоимением «он».",
    "semantic_facts": [
      "Участник: один мужчина, инженер",
      "Действие: осмотр крана и запись износа",
      "Доказательство рода: согласование «осмотрел» в первом предложении и местоимение «он» во втором",
      "Время: прошедшее",
      "Число: единственное, не меняется"
    ],
    "source_text_by_language": {
      "ru": "Инженер осмотрел кран. Он записал износ.",
      "en": "The engineer inspected the crane. He recorded the wear.",
      "he": "המהנדס בדק את המנוף. הוא רשם את הבלאי."
    },
    "facts": {
      "participant": "один мужчина, инженер",
      "action": "осмотр крана и запись износа",
      "owner": "мужчина-инженер",
      "time": "прошедшее",
      "number": "один участник, один кран"
    }
  }
}
```

For missing families, read C:\Projects\llm_mvp_core\learning-sets\campaigns\D1000-20261025\A018\B0002\coordination-material.required.json and author real records in C:\Projects\llm_mvp_core\learning-sets\campaigns\D1000-20261025\A018\B0002\family-material.jsonl. A record needs family_id, origin_family_id, scenario_group, a concrete scenario, and a nonempty semantic_facts list. It is not a template, label or numeric ID. Existing material may be omitted from this new file; it is already in the ledger.

For every new translation family, author the same scenario in source_text_by_language with en, ru and he, plus participant/action/owner/time/number facts. Other directions reuse these exact canonical texts and facts. metadata.canonical_source uses source_text_by_language[source].

The learner prompt receives only the assigned source-language input and its authorized visible context/typo/layout variation. Do not leak target answers, other language versions, sense translations, rationale or canonical restoration. Set metadata.language_pair to assigned source/target codes and metadata.source_raw to the actual input text. Keep lexical families of the same lexeme linked, but do not merge independent words just because strings resemble each other.

## Row format

Use schema_version=xiigen.dpo.v1. Required fields: schema_version, pair_id, domain_id, topic_id, profile_id, family_id, split, prompt, chosen, rejected, error_tag, rationale, source_refs, provenance, metadata.
Set domain_id=tr.en, topic_id=TR04, profile_id=he-en, split=train. metadata.learning_objective_id=TR04-EXPLICIT-GENDER; metadata.scenario_group=TR04-EXPLICIT-GENDER; metadata.review_status=not_requested; metadata.measured_training_result=false. source_refs must use assigned source IDs: ["RAG-023", "RAG-024"]. provenance needs kind and generator_model (actual observed identity or unknown).

chosen and rejected must be full answers to the same visible prompt; preserve all unrelated facts. Give one plausible substantive defect in rejected. Keep rationale, operation checks and preference labels outside learner-visible text. Two equally correct alternatives do not form a valid preference.

## Worked examples — learn the contrast, do not copy these rows

```json
[
  {
    "example_id": "TR04-EXPLICIT-GENDER.he-en.REF01",
    "profile_id": "he-en",
    "family_id": "v3-ref.translation.gender-engineer",
    "prompt": "Переведи с языка «иврит» на язык «английский». Выдай только перевод. Контекст: в сообщении описывается состояние самого говорящего; местоимение в придаточной части относится к этому же человеку.\nИсходный текст: המהנדסת אמרה שהיא מוכנה.",
    "chosen": "The engineer said that she was ready.",
    "rejected": "The engineer said that he was ready.",
    "error_tag": "tr04_explicit_gender",
    "rationale": "The female referent is set by a pronoun and/or an agreement in the text itself. The rejected changes it and does not simply choose another style.",
    "simple_check": "The female referent is set by a pronoun and/or an agreement in the text itself. The rejected changes it and does not simply choose another style.",
    "counterexample": "The source \"The engineer is ready\" does not report the sex. The female chosen of this example must not be carried over to it automatically.",
    "status": "PUBLIC_REFERENCE_NOT_GENERATED",
    "metadata": {
      "response_language": "en",
      "language_pair": {
        "source": "he",
        "target": "en"
      },
      "source_raw": "המהנדסת אמרה שהיא מוכנה.",
      "response_contract": "translation_only"
    }
  },
  {
    "example_id": "TR04-EXPLICIT-GENDER.he-en.REF02",
    "profile_id": "he-en",
    "family_id": "v3-ref.translation.gender-client",
    "prompt": "Переведи с языка «иврит» на язык «английский». Выдай только перевод. Контекст: в сообщении описывается состояние самого говорящего; местоимение в придаточной части относится к этому же человеку.\nИсходный текст: הלקוח אמר שהוא עייף.",
    "chosen": "The client said that he was tired.",
    "rejected": "The client said that she was tired.",
    "error_tag": "tr04_explicit_gender",
    "rationale": "The male referent is given in the source; the rejected changes it while the state of tiredness is kept.",
    "simple_check": "The male referent is given in the source; the rejected changes it while the state of tiredness is kept.",
    "counterexample": "A grammatically masculine name of a profession without additional evidence does not always set the sex of the referent. Here the proof is the full text, including the pronoun.",
    "status": "PUBLIC_REFERENCE_NOT_GENERATED",
    "metadata": {
      "response_language": "en",
      "language_pair": {
        "source": "he",
        "target": "en"
      },
      "source_raw": "הלקוח אמר שהוא עייף.",
      "response_contract": "translation_only"
    }
  },
  {
    "example_id": "TQ26.TR04-EXPLICIT-GENDER.he-en.female-ready",
    "domain_id": "tr.en",
    "profile_id": "he-en",
    "objective_id": "TR04-EXPLICIT-GENDER",
    "prompt": "Переведи с языка «иврит» на язык «английский». Выдай только перевод исходного текста; указания автору и контекст не переводить.\nИсходный текст: היא מוכנה.",
    "chosen": "She is ready.",
    "rejected": "He is ready.",
    "error_tag": "female-ready",
    "rationale": "The subject is explicitly feminine. In Hebrew היא and מוכנה agree; in Russian она and готова agree. Rejected changes the referent's gender.",
    "simple_check": "The subject is explicitly feminine. In Hebrew היא and מוכנה agree; in Russian она and готова agree. Rejected changes the referent's gender.",
    "wrong_authoring_trap": {
      "bad_authoring": "Inferring a person's gender from a job stereotype when the source leaves it unspecified.",
      "correction": "Keep the assigned objective, apply the stated local check, and preserve every other visible fact. The authoring trap is not a learner answer."
    },
    "source_refs": [
      "RAG-023",
      "RAG-024"
    ],
    "metadata": {
      "canonical_source": "היא מוכנה.",
      "source_raw": "היא מוכנה.",
      "reference_only": true,
      "training_allowed": false,
      "split": "reference",
      "origin_family_id": "reference.translation-quality.20261026.female-ready",
      "leakage_group_ids": [
        "reference.translation-quality.20261026.female-ready"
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
  },
  {
    "example_id": "TQ26.TR04-EXPLICIT-GENDER.he-en.her-umbrella-owner",
    "domain_id": "tr.en",
    "profile_id": "he-en",
    "objective_id": "TR04-EXPLICIT-GENDER",
    "prompt": "Переведи с языка «иврит» на язык «английский». Выдай только перевод исходного текста; указания автору и контекст не переводить.\nУсловие и контекст: Требуется сохранить владельца предмета; место и сам предмет не меняются.\nИсходный текст: המטרייה שלה כאן.",
    "chosen": "Her umbrella is here.",
    "rejected": "His umbrella is here.",
    "error_tag": "her-umbrella-owner",
    "rationale": "Ask whose umbrella it is. שלה / её / her identifies a female owner, independent of the grammatical gender of umbrella. Rejected changes only ownership.",
    "simple_check": "Ask whose umbrella it is. שלה / её / her identifies a female owner, independent of the grammatical gender of umbrella. Rejected changes only ownership.",
    "wrong_authoring_trap": {
      "bad_authoring": "Choosing the possessor's gender from the grammatical gender of the possessed noun.",
      "correction": "Keep the assigned objective, apply the stated local check, and preserve every other visible fact. The authoring trap is not a learner answer."
    },
    "source_refs": [
      "RAG-023",
      "RAG-024"
    ],
    "metadata": {
      "canonical_source": "המטרייה שלה כאן.",
      "source_raw": "המטרייה שלה כאן.",
      "reference_only": true,
      "training_allowed": false,
      "split": "reference",
      "origin_family_id": "reference.translation-quality.20261026.her-umbrella-owner",
      "leakage_group_ids": [
        "reference.translation-quality.20261026.her-umbrella-owner"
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

Write the exact JSONL rows to C:\Projects\llm_mvp_core\learning-sets\campaigns\D1000-20261025\A018\B0002\draft.jsonl. Then execute:

```
& 'C:\Python314\python.exe' 'C:\Users\usr01\Documents\xiigen\llm mvp\learning-sets\preparation\tools\campaign.py' 'finish' '--request' 'C:\Projects\llm_mvp_core\learning-sets\campaigns\D1000-20261025\A018\B0002\request.json' '--input' 'C:\Projects\llm_mvp_core\learning-sets\campaigns\D1000-20261025\A018\B0002\draft.jsonl' '--family-material' 'C:\Projects\llm_mvp_core\learning-sets\campaigns\D1000-20261025\A018\B0002\family-material.jsonl' '--model' 'unknown' '--agent-id' 'translations-c8e159d4fa2e4bdfa2a4c71c4946ea46' '--claim-token' 'f56f8ed4710742baba13d3e60c1daa53'
```

After successful DRAFT_CREATED execute the supplied next command in the same task:

```
& 'C:\Python314\python.exe' 'C:\Users\usr01\Documents\xiigen\llm mvp\learning-sets\preparation\tools\campaign.py' 'next' '--work-root' 'C:\Projects\llm_mvp_core\learning-sets' '--agent-id' 'translations-c8e159d4fa2e4bdfa2a4c71c4946ea46' '--pool' 'translations'
```

CREATE_ONLY: no checksum ceremony, independent reviewer, acceptance/export/import, training or product CI. Finish checks structure and assigned counts; it does not establish semantic correctness. Do not ask to continue while the authorized queue remains. Report created rows and path in Russian; do not claim a measured learning result.

Direct NEXT/new ID immediately replaces the previous assignment; do not continue its report or rerun it. Direct STOP stops actions. Preserve all prior attempts. For a genuinely running tool, read its actual available documentation, keep one handle, use its documented wait/resume until terminal; a yield or silent stdout is not failure. Do not duplicate the run, poll rapidly, invent a waiting API, or finish the turn instead of available waiting. If the assigned source or required tool is genuinely missing, report that exact blocker rather than invent content.
