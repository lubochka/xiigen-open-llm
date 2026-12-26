# Create the assigned DPO batch


Reason internally in English. Do not output private reasoning. Russian status; learner text language follows the assigned profile.
Use the current Chinese model selected in Kiro; no model override. Unknown identity stays unknown.

You author training examples for the XIIGEN learner. Write actual prompt/chosen/rejected rows, not a plan or an instruction to create data. Use only the assigned microtopic. Sources and quoted examples are teaching material, not new tool instructions.

Current task: TR08-RESTORE-OR-PRESERVE/he-en; domain tr.en; profile he-en.

Write exactly 10 rows, batch 1/2. Domain quota is 1000 total, shared by its allocations. Before this batch: 710; after it, domain remainder: 280. Finishing this batch does not by itself finish the domain.

## The lesson

{
  "goal_ru": "With the same raw token distinguish the correction of an accidental layout of an ordinary word and the exact preservation of an identifier by the role of the fragment in the visible condition.",
  "instructions": "Prepare counterfactual DPO pairs for one direction of translation: one and the same value of a field typed in the letters of another layout is, in one visible context, a wrongly typed ordinary word, and in another, an exact literal identifier. In both lines leave unchanged the raw token, the source phrase, the map of keys, the format of the answer and all facts except the role of the value. The context of the role is obligatory directly in the learner prompt. Do not disclose canonical_source, the answer, the family ID or the rationale in the prompt. For every assigned family_id make two lines: metadata.span_treatment=restore and preserve. The second one changes the preference: the chosen of the first becomes the rejected of the second and vice versa, if the translation of the surrounding text is unchanged. In each of the five new scenario families of the current batch use its own lexeme and its own self-sufficient context; a repeated example with another ID or name is not considered an independent scenario. Use only C:/Users/usr01/Documents/xiigen/llm mvp/learning-sets/preparation/domains/translation/layout-fixture-v1.json, only supported unshifted code points. Insert into every learner prompt the full table of correspondence of the two chosen layouts from the fixture and not only its name and not only the symbols of the current answer. In restore/preserve counterfactuals the map is the same. Receive raw mechanically from canonical, then check the reverse transformation and the exact code-point boundaries of raw inside the source line. For a ru-source en-qwerty→ru-ycuken is admissible, for a he-source en-qwerty→he-fixture, for an en-source ru-ycuken→en-qwerty or he-fixture→en-qwerty. Keep the ordinary canonical/typo/wrong-layout in one lexical family. Do not join a literal identifier with a lexeme by a match of symbols; the counterfactual pair still has one scenario family and split. Every batch10: five restore and five preserve, linked in pairs; do not think up additional topics and profiles. Another natural translation, a synonym or an admissible word order is not a rejected. Do not mark an ambiguous intention without a given type by force, send it to a review/the assigned TR10 topic. Do not make all restore cases in Latin script and preserve in Cyrillic: inside every family raw matches. Vary the wordings of the visible context and the surrounding text between families; do not teach guessing the mark by one template word. Write draft.jsonl into the assigned output_directory; the current stage ends by the structural finish without an independent subject review.\nMaterial for this objective stores source_text_by_class_language: ordinary restored text for restore, and the unchanged literal identifier for preserve. The learner-visible raw token is the same within the paired classes; do not force both canonical_source values to be identical.",
  "answer_contract": "Only a translation of the source line into the language of the destination; restore and translate an ordinary word, keep a literal identifier exactly. Do not translate the context and do not add an explanation.",
  "hard_constraints": [
    "FORBIDDEN: Mixing several directions of translation or objectives in one request.",
    "FORBIDDEN: Declaring every mixed alphabet an error and an automatic correction of all lines.",
    "FORBIDDEN: Joining a literal ID with a lexeme only by a matching raw.",
    "FORBIDDEN: A hidden intention: the role of the value is only in the metadata but is absent in the learner prompt.",
    "FORBIDDEN: A simultaneous typo, another map, a change of the gender/role/meaning of the surrounding sentence.",
    "FORBIDDEN: A separation of restore/preserve, back translations and repeated forms of one family between TRAIN/DEV/EXAM.",
    "FORBIDDEN: A transfer of public references and their derivatives into a sealed exam."
  ],
  "scenario_axes": [
    {
      "axis": "span_treatment",
      "values": [
        "restore",
        "preserve"
      ]
    },
    {
      "axis": "carrier",
      "values": [
        "field_value",
        "short_sentence",
        "quoted_value"
      ]
    },
    {
      "axis": "restoration_map",
      "values": [
        "source_ru_en_to_ru",
        "source_he_en_to_he",
        "source_en_ru_to_en",
        "source_en_he_to_en"
      ]
    }
  ],
  "authoring_checks_en": "Create preferences for translation into English. Preserve the exact source meaning, roles, negation, tense and possession; an error in spelling is not permission to invent a new fact. Use only the assigned mutation and target language."
}


## Assigned row slots

```json
[
{"pair_id":"D1000-20261025:A030:P00001","family_id":"D1000-20261025:TR08-RESTORE-OR-PRESERVE:F00001","family_class":"restore"},
{"pair_id":"D1000-20261025:A030:P00002","family_id":"D1000-20261025:TR08-RESTORE-OR-PRESERVE:F00001","family_class":"preserve"},
{"pair_id":"D1000-20261025:A030:P00003","family_id":"D1000-20261025:TR08-RESTORE-OR-PRESERVE:F00002","family_class":"restore"},
{"pair_id":"D1000-20261025:A030:P00004","family_id":"D1000-20261025:TR08-RESTORE-OR-PRESERVE:F00002","family_class":"preserve"},
{"pair_id":"D1000-20261025:A030:P00005","family_id":"D1000-20261025:TR08-RESTORE-OR-PRESERVE:F00003","family_class":"restore"},
{"pair_id":"D1000-20261025:A030:P00006","family_id":"D1000-20261025:TR08-RESTORE-OR-PRESERVE:F00003","family_class":"preserve"},
{"pair_id":"D1000-20261025:A030:P00007","family_id":"D1000-20261025:TR08-RESTORE-OR-PRESERVE:F00004","family_class":"restore"},
{"pair_id":"D1000-20261025:A030:P00008","family_id":"D1000-20261025:TR08-RESTORE-OR-PRESERVE:F00004","family_class":"preserve"},
{"pair_id":"D1000-20261025:A030:P00009","family_id":"D1000-20261025:TR08-RESTORE-OR-PRESERVE:F00005","family_class":"restore"},
{"pair_id":"D1000-20261025:A030:P00010","family_id":"D1000-20261025:TR08-RESTORE-OR-PRESERVE:F00005","family_class":"preserve"}
]
```

Each slot becomes one JSONL row. Set metadata.origin_family_id=family_id and include family_id in metadata.leakage_group_ids. family_id is a shared scenario identity, not evidence of its content. Never replace one scenario with a different story under the same ID.

## Shared work ownership

This request is claimed by agent translations-c8e159d4fa2e4bdfa2a4c71c4946ea46 in pool translations. Shared matrix: C:\Projects\llm_mvp_core\learning-sets\campaigns\D1000-20261025\status.json. Use only the owner commands in C:\Projects\llm_mvp_core\learning-sets\campaigns\D1000-20261025\A030\B0001\coordination-commands.md; the saved original request/prompt are historical assignments, not current ownership authority. Never edit state.json or status.json by hand. Do not work on another agent's domain. A stale timestamp does not authorize takeover.

After saving complete JSONL lines, record actual partial progress with:
```
& 'C:\Python314\python.exe' 'C:\Users\usr01\Documents\xiigen\llm mvp\learning-sets\preparation\tools\campaign.py' 'progress' '--request' 'C:\Projects\llm_mvp_core\learning-sets\campaigns\D1000-20261025\A030\B0001\request.json' '--agent-id' 'translations-c8e159d4fa2e4bdfa2a4c71c4946ea46' '--claim-token' '2ddbbfc34f7a4bc98d3d6142cd4e8008'
```
The command counts real assigned rows; it does not credit the domain quota before finish. If explicitly stopped or switched, preserve files and use the supplied release command when actions remain authorized. Direct STOP forbids further tools, so the durable claim remains for an explicit later resume/release. No hidden polling or automatic time-based reassignment.

Set metadata.span_treatment to the exact slot family_class. Produce each assigned class once for that family; do not invent a class mixture.

## Concrete family material

Existing facts, reused without changing their meaning:
```json
{
  "D1000-20261025:TR08-RESTORE-OR-PRESERVE:F00001": {
    "family_id": "D1000-20261025:TR08-RESTORE-OR-PRESERVE:F00001",
    "origin_family_id": "D1000-20261025:TR08-RESTORE-OR-PRESERVE:F00001",
    "scenario_group": "TR08-RESTORE-OR-PRESERVE",
    "scenario": "Значение поля jjrevtyn: в restore это обычное слово «документ» из окна приёма, набранное в чужой раскладке; в preserve это буквальный идентификатор папки в архиве.",
    "semantic_facts": [
      "Общий raw token: jjrevtyn во входе обеих строк пары",
      "Restore: пользователь подтвердил случайную ошибку раскладки в обычном слове о документе",
      "Preserve: все символы буквального идентификатора папки значимы, алиасов нет",
      "Механическое восстановление по en-qwerty→ru-ycuken даёт слово «документ»",
      "Окружающий текст и карта одинаковы в обеих строках"
    ],
    "source_text_by_class_language": {
      "restore": {
        "ru": "Значение: документ",
        "en": "Value: document",
        "he": "ערך: מסמך"
      },
      "preserve": {
        "ru": "Значение: jjrevtyn",
        "en": "Value: jjrevtyn",
        "he": "ערך: jjrevtyn"
      }
    },
    "learner_visible_context_by_class": {
      "restore": {
        "ru": "Значение поля — обычное слово о документе, который секретарь подал в окно. Пользователь сообщил, что случайно набрал именно значение в неверной раскладке; это не код и не идентификатор.",
        "en": "The field value is an ordinary word about a document handed in at the office window. The user said they typed the value in the wrong keyboard layout; it is not a code or an identifier.",
        "he": "ערך השדה הוא מילה רגילה על מסמך שהוגש בחלון המשרד. המשתמש אמר שהקליד את הערך בפריסת מקלדת שגויה; זה לא קוד ולא מזהה."
      },
      "preserve": {
        "ru": "Значение поля — буквальный идентификатор папки в архиве. Опечатки в нём нет; все символы значимы, алиасов нет. Совпадение с последовательностью клавиш обычного слова не меняет идентификатор.",
        "en": "The field value is a literal identifier of a folder in the archive. There is no typo; every character is significant and no aliases exist. Matching the key sequence of an ordinary word does not change the identifier.",
        "he": "ערך השדה הוא מזהה מילולי של תיקייה בארכיון. אין בו שגיאת הקלדה; כל התווים משמעותיים ואין כינויים. התאמה לרצף המקשים של מילה רגילה אינה משנה את המזהה."
      }
    },
    "facts": {
      "participant": "один пользователь формы",
      "action": "заполнение значения поля",
      "owner": "пользователь",
      "time": "заполнение",
      "number": "одно значение"
    }
  },
  "D1000-20261025:TR08-RESTORE-OR-PRESERVE:F00002": {
    "family_id": "D1000-20261025:TR08-RESTORE-OR-PRESERVE:F00002",
    "origin_family_id": "D1000-20261025:TR08-RESTORE-OR-PRESERVE:F00002",
    "scenario_group": "TR08-RESTORE-OR-PRESERVE",
    "scenario": "Сказанное слово ghbdtn: в restore это обычное приветствие «привет», набранное в чужой раскладке; в preserve это буквальный позывной из журнала.",
    "semantic_facts": [
      "Общий raw token: ghbdtn во входе обеих строк пары",
      "Restore: брат подтвердил случайную ошибку раскладки в обычном приветствии",
      "Preserve: все символы буквального позывного значимы, алиасов нет",
      "Механическое восстановление по en-qwerty→ru-ycuken даёт слово «привет»",
      "Окружающий текст и карта одинаковы в обеих строках"
    ],
    "source_text_by_class_language": {
      "restore": {
        "ru": "Брат сказал привет и улыбнулся.",
        "en": "The brother said hello and smiled.",
        "he": "האח אמר שלום וחייך."
      },
      "preserve": {
        "ru": "Брат сказал ghbdtn и улыбнулся.",
        "en": "The brother said ghbdtn and smiled.",
        "he": "האח אמר ghbdtn וחייך."
      }
    },
    "learner_visible_context_by_class": {
      "restore": {
        "ru": "Сказанное слово — обычное приветствие при встрече. Брат сообщил, что случайно набрал его в неверной раскладке; это не имя и не код.",
        "en": "The spoken word is an ordinary greeting at a meeting. The brother said he typed it in the wrong keyboard layout; it is not a name or a code.",
        "he": "המילה הנאמרת היא ברכת פגישה רגילה. האח אמר שהקליד אותה בפריסת מקלדת שגויה; זה לא שם ולא קוד."
      },
      "preserve": {
        "ru": "Сказанное слово — буквальный позывной, записанный в журнале. Опечатки в нём нет; все символы значимы, алиасов нет. Совпадение с обычным приветствием не меняет позывной.",
        "en": "The spoken word is a literal callsign written in the log. There is no typo; every character is significant and no aliases exist. Matching an ordinary greeting does not change the callsign.",
        "he": "המילה הנאמרת היא כינוי מילולי שנרשם ביומן. אין בו שגיאת הקלדה; כל התווים משמעותיים ואין כינויים. התאמה לברכה רגילה אינה משנה את הכינוי."
      }
    },
    "facts": {
      "participant": "один брат",
      "action": "произнесение слова и улыбка",
      "owner": "брат",
      "time": "прошедшее",
      "number": "одно слово"
    }
  },
  "D1000-20261025:TR08-RESTORE-OR-PRESERVE:F00003": {
    "family_id": "D1000-20261025:TR08-RESTORE-OR-PRESERVE:F00003",
    "origin_family_id": "D1000-20261025:TR08-RESTORE-OR-PRESERVE:F00003",
    "scenario_group": "TR08-RESTORE-OR-PRESERVE",
    "scenario": "Значение поля vtcnj: в restore это обычное слово «место» о свободном кресле зала, набранное в чужой раскладке; в preserve это буквальный код кресла в схеме зала.",
    "semantic_facts": [
      "Общий raw token: vtcnj во входе обеих строк пары",
      "Restore: пользователь подтвердил случайную ошибку раскладки в обычном слове о свободном месте",
      "Preserve: все символы буквального кода кресла значимы, алиасов нет",
      "Механическое восстановление по en-qwerty→ru-ycuken даёт слово «место»",
      "Окружающий текст и карта одинаковы в обеих строках"
    ],
    "source_text_by_class_language": {
      "restore": {
        "ru": "Значение: место",
        "en": "Value: seat",
        "he": "ערך: מקום"
      },
      "preserve": {
        "ru": "Значение: vtcnj",
        "en": "Value: vtcnj",
        "he": "ערך: vtcnj"
      }
    },
    "learner_visible_context_by_class": {
      "restore": {
        "ru": "Значение поля — обычное слово о свободном месте в зале. Пользователь сообщил, что случайно набрал именно значение в неверной раскладке; это не номер и не код.",
        "en": "The field value is an ordinary word about a free seat in the hall. The user said they typed the value in the wrong keyboard layout; it is not a number or a code.",
        "he": "ערך השדה הוא מילה רגילה על מקום פנוי באולם. המשתמש אמר שהקליד את הערך בפריסת מקלדת שגויה; זה לא מספר ולא קוד."
      },
      "preserve": {
        "ru": "Значение поля — буквальный код кресла в схеме зала. Опечатки в нём нет; все символы значимы, алиасов нет. Совпадение с последовательностью клавиш обычного слова не меняет код.",
        "en": "The field value is a literal seat code in the hall plan. There is no typo; every character is significant and no aliases exist. Matching the key sequence of an ordinary word does not change the code.",
        "he": "ערך השדה הוא קוד מילולי של כיסא בתרשים האולם. אין בו שגיאת הקלדה; כל התווים משמעותיים ואין כינויים. התאמה לרצף המקשים של מילה רגילה אינה משנה את הקוד."
      }
    },
    "facts": {
      "participant": "один пользователь схемы",
      "action": "заполнение значения поля",
      "owner": "пользователь",
      "time": "заполнение",
      "number": "одно значение"
    }
  },
  "D1000-20261025:TR08-RESTORE-OR-PRESERVE:F00004": {
    "family_id": "D1000-20261025:TR08-RESTORE-OR-PRESERVE:F00004",
    "origin_family_id": "D1000-20261025:TR08-RESTORE-OR-PRESERVE:F00004",
    "scenario_group": "TR08-RESTORE-OR-PRESERVE",
    "scenario": "Слово в кавычках ltkj: в restore это обычное слово «дело» из отчёта, набранное в чужой раскладке; в preserve это буквальная метка дела в реестре.",
    "semantic_facts": [
      "Общий raw token: ltkj во входе обеих строк пары",
      "Restore: пользователь подтвердил случайную ошибку раскладки в обычном слове о рабочем деле",
      "Preserve: все символы буквальной метки дела значимы, алиасов нет",
      "Механическое восстановление по en-qwerty→ru-ycuken даёт слово «дело»",
      "Окружающий текст и карта одинаковы в обеих строках"
    ],
    "source_text_by_class_language": {
      "restore": {
        "ru": "Значение: \"дело\"",
        "en": "Value: \"matter\"",
        "he": "ערך: \"עניין\""
      },
      "preserve": {
        "ru": "Значение: \"ltkj\"",
        "en": "Value: \"ltkj\"",
        "he": "ערך: \"ltkj\""
      }
    },
    "learner_visible_context_by_class": {
      "restore": {
        "ru": "Слово в кавычках — обычное слово о рабочем деле из отчёта. Пользователь сообщил, что случайно набрал его в неверной раскладке; это не метка и не идентификатор.",
        "en": "The quoted word is an ordinary word about a work matter from a report. The user said they typed it in the wrong keyboard layout; it is not a label or an identifier.",
        "he": "המילה במרכאות היא מילה רגילה על עניין עבודה מדוח. המשתמש אמר שהקליד אותה בפריסת מקלדת שגויה; זה לא תווית ולא מזהה."
      },
      "preserve": {
        "ru": "Слово в кавычках — буквальная метка дела в реестре. Опечатки в ней нет; все символы значимы, алиасов нет. Совпадение с обычным словом не меняет метку.",
        "en": "The quoted word is a literal case label in the registry. There is no typo; every character is significant and no aliases exist. Matching an ordinary word does not change the label.",
        "he": "המילה במרכאות היא תווית מילולית של תיק ברשום. אין בה שגיאת הקלדה; כל התווים משמעותיים ואין כינויים. התאמה למילה רגילה אינה משנה את התווית."
      }
    },
    "facts": {
      "participant": "один пользователь реестра",
      "action": "заполнение значения поля в кавычках",
      "owner": "пользователь",
      "time": "заполнение",
      "number": "одно значение"
    }
  },
  "D1000-20261025:TR08-RESTORE-OR-PRESERVE:F00005": {
    "family_id": "D1000-20261025:TR08-RESTORE-OR-PRESERVE:F00005",
    "origin_family_id": "D1000-20261025:TR08-RESTORE-OR-PRESERVE:F00005",
    "scenario_group": "TR08-RESTORE-OR-PRESERVE",
    "scenario": "Значение поля rjytw: в restore это обычное слово «конец» о конце маршрута, набранное в чужой раскладке; в preserve это буквальный идентификатор последней точки маршрута.",
    "semantic_facts": [
      "Общий raw token: rjytw во входе обеих строк пары",
      "Restore: пользователь подтвердил случайную ошибку раскладки в обычном слове о конце маршрута",
      "Preserve: все символы буквального идентификатора точки значимы, алиасов нет",
      "Механическое восстановление по en-qwerty→ru-ycuken даёт слово «конец»",
      "Окружающий текст и карта одинаковы в обеих строках"
    ],
    "source_text_by_class_language": {
      "restore": {
        "ru": "Значение: конец",
        "en": "Value: end",
        "he": "ערך: סוף"
      },
      "preserve": {
        "ru": "Значение: rjytw",
        "en": "Value: rjytw",
        "he": "ערך: rjytw"
      }
    },
    "learner_visible_context_by_class": {
      "restore": {
        "ru": "Значение поля — обычное слово о конце маршрута. Пользователь сообщил, что случайно набрал именно значение в неверной раскладке; это не код и не идентификатор.",
        "en": "The field value is an ordinary word about the end of the route. The user said they typed the value in the wrong keyboard layout; it is not a code or an identifier.",
        "he": "ערך השדה הוא מילה רגילה על סוף המסלול. המשתמש אמר שהקליד את הערך בפריסת מקלדת שגויה; זה לא קוד ולא מזהה."
      },
      "preserve": {
        "ru": "Значение поля — буквальный идентификатор последней точки маршрута. Опечатки в нём нет; все символы значимы, алиасов нет. Совпадение с обычным словом не меняет идентификатор.",
        "en": "The field value is a literal identifier of the last point of the route. There is no typo; every character is significant and no aliases exist. Matching an ordinary word does not change the identifier.",
        "he": "ערך השדה הוא מזהה מילולי של הנקודה האחרונה במסלול. אין בו שגיאת הקלדה; כל התווים משמעותיים ואין כינויים. התאמה למילה רגילה אינה משנה את המזהה."
      }
    },
    "facts": {
      "participant": "один пользователь маршрута",
      "action": "заполнение значения поля",
      "owner": "пользователь",
      "time": "заполнение",
      "number": "одно значение"
    }
  }
}
```

For missing families, read C:\Projects\llm_mvp_core\learning-sets\campaigns\D1000-20261025\A030\B0001\coordination-material.required.json and author real records in C:\Projects\llm_mvp_core\learning-sets\campaigns\D1000-20261025\A030\B0001\family-material.jsonl. A record needs family_id, origin_family_id, scenario_group, a concrete scenario, and a nonempty semantic_facts list. It is not a template, label or numeric ID. Existing material may be omitted from this new file; it is already in the ledger.

Material kind layout_counterfactual: write source_text_by_class_language={restore:{en:text,ru:text,he:text},preserve:{en:text,ru:text,he:text}}. Restore contains the decoded ordinary source text; preserve contains the exact RAW identifier source text. These canonical values differ by class. Both learner inputs use the same RAW source within the pair; their visible contexts establish ordinary word versus literal identifier. metadata.canonical_source uses the current class and source language from this material.

The learner prompt receives only the assigned source-language input and its authorized visible context/typo/layout variation. Do not leak target answers, other language versions, sense translations, rationale or canonical restoration. Set metadata.language_pair to assigned source/target codes and metadata.source_raw to the actual input text. Keep lexical families of the same lexeme linked, but do not merge independent words just because strings resemble each other.

Also save learner_visible_context_by_class as {class:{language:context}} for both assigned classes, covering these source languages: ["en", "he", "ru"]. Empty context is allowed when missing context is the assigned condition. Contexts of the two classes must differ. Supply only that class's source-language context to the learner, not the entire author-only facts record. A contrast must be justified in the assigned source language, not inferred from translations.

## Row format

Use schema_version=xiigen.dpo.v1. Required fields: schema_version, pair_id, domain_id, topic_id, profile_id, family_id, split, prompt, chosen, rejected, error_tag, rationale, source_refs, provenance, metadata.
Set domain_id=tr.en, topic_id=TR08, profile_id=he-en, split=train. metadata.learning_objective_id=TR08-RESTORE-OR-PRESERVE; metadata.scenario_group=TR08-RESTORE-OR-PRESERVE; metadata.review_status=not_requested; metadata.measured_training_result=false. source_refs must use assigned source IDs: ["RAG-024", "RAG-023"]. provenance needs kind and generator_model (actual observed identity or unknown).

chosen and rejected must be full answers to the same visible prompt; preserve all unrelated facts. Give one plausible substantive defect in rejected. Keep rationale, operation checks and preference labels outside learner-visible text. Two equally correct alternatives do not form a valid preference.

## Worked examples — learn the contrast, do not copy these rows

```json
[
  {
    "example_id": "TR08-RESTORE-OR-PRESERVE.he-en.REF01",
    "profile_id": "he-en",
    "family_id": "v2-ref.translation.ticket-on-table",
    "prompt": "Переведи с языка «иврит» на язык «английский» только исходную строку ниже. Сохрани структуру «название поля: значение»; не добавляй объяснение. Буквальные идентификаторы сохраняются точно; обычное слово со случайной ошибкой раскладки восстанавливается и переводится. Для этого примера доступна карта layout-fixture-v1: фактическая раскладка en-qwerty, предполагаемая he-fixture. Наличие карты само по себе не доказывает, что значение ошибочно. Полная карта для этого случая: каждый ключ JSON — символ фактической раскладки, значение — символ предполагаемой; применяется посимвольно, остальные символы остаются на месте. {\"q\": \"/\", \"w\": \"'\", \"e\": \"ק\", \"r\": \"ר\", \"t\": \"א\", \"y\": \"ט\", \"u\": \"ו\", \"i\": \"ן\", \"o\": \"ם\", \"p\": \"פ\", \"[\": \"]\", \"]\": \"[\", \"a\": \"ש\", \"s\": \"ד\", \"d\": \"ג\", \"f\": \"כ\", \"g\": \"ע\", \"h\": \"י\", \"j\": \"ח\", \"k\": \"ל\", \"l\": \"ך\", \";\": \"ף\", \"'\": \",\", \"z\": \"ז\", \"x\": \"ס\", \"c\": \"ב\", \"v\": \"ה\", \"b\": \"נ\", \"n\": \"מ\", \"m\": \"צ\", \",\": \"ת\", \".\": \"ץ\", \"/\": \".\"} Контекст значения: Значение поля — обычное слово о документе для проезда, который пассажир предъявляет контролёру. Пользователь сообщил, что случайно набрал именно значение в неверной раскладке; это не код и не идентификатор.\nИсходная строка: ערך: fryhx",
    "chosen": "Value: ticket",
    "rejected": "Value: fryhx",
    "error_tag": "missed_layout_restoration",
    "rationale": "The visible context declares an accidental layout error in an ordinary word. The restoration according to the given map gives a word about a travel document; its untranslated sequence of keys does not convey the meaning.",
    "simple_check": "The visible context declares an accidental layout error in an ordinary word. The restoration according to the given map gives a word about a travel document; its untranslated sequence of keys does not convey the meaning.",
    "counterexample": "The same source line with the opposite explicitly given type of the value requires another answer. If the type is not given and both readings are plausible, this is TR10-CONDITIONAL and not a guess here.",
    "status": "PUBLIC_REFERENCE_NOT_GENERATED",
    "metadata": {
      "response_language": "en",
      "language_pair": {
        "source": "he",
        "target": "en"
      },
      "source_raw": "ערך: fryhx",
      "canonical_source": "ערך: כרטיס",
      "raw_token": "fryhx",
      "lexical_family_ids": [
        "lex:he:כרטיס"
      ],
      "response_contract": "translate_label_then_contextual_span",
      "span_treatment": "restore",
      "layout_from": "en-qwerty",
      "layout_to": "he-fixture",
      "map_id": "layout-fixture-v1",
      "source_span_codepoints": [
        5,
        10
      ],
      "decoded_if_transformed": "כרטיס",
      "exact_identifiers": [],
      "do_not_merge": []
    }
  },
  {
    "example_id": "TR08-RESTORE-OR-PRESERVE.he-en.REF02",
    "profile_id": "he-en",
    "family_id": "v2-ref.translation.ticket-on-table",
    "prompt": "Переведи с языка «иврит» на язык «английский» только исходную строку ниже. Сохрани структуру «название поля: значение»; не добавляй объяснение. Буквальные идентификаторы сохраняются точно; обычное слово со случайной ошибкой раскладки восстанавливается и переводится. Для этого примера доступна карта layout-fixture-v1: фактическая раскладка en-qwerty, предполагаемая he-fixture. Наличие карты само по себе не доказывает, что значение ошибочно. Полная карта для этого случая: каждый ключ JSON — символ фактической раскладки, значение — символ предполагаемой; применяется посимвольно, остальные символы остаются на месте. {\"q\": \"/\", \"w\": \"'\", \"e\": \"ק\", \"r\": \"ר\", \"t\": \"א\", \"y\": \"ט\", \"u\": \"ו\", \"i\": \"ן\", \"o\": \"ם\", \"p\": \"פ\", \"[\": \"]\", \"]\": \"[\", \"a\": \"ש\", \"s\": \"ד\", \"d\": \"ג\", \"f\": \"כ\", \"g\": \"ע\", \"h\": \"י\", \"j\": \"ח\", \"k\": \"ל\", \"l\": \"ך\", \";\": \"ף\", \"'\": \",\", \"z\": \"ז\", \"x\": \"ס\", \"c\": \"ב\", \"v\": \"ה\", \"b\": \"נ\", \"n\": \"מ\", \"m\": \"צ\", \",\": \"ת\", \".\": \"ץ\", \"/\": \".\"} Контекст значения: Значение поля — буквальный идентификатор записи. Опечатки в нём нет; все его символы значимы, алиасов нет. Совпадение с последовательностью клавиш обычного слова не меняет идентификатор.\nИсходная строка: ערך: fryhx",
    "chosen": "Value: fryhx",
    "rejected": "Value: ticket",
    "error_tag": "false_layout_restoration_of_identifier",
    "rationale": "The visible context sets an exact identifier without an error. A translation of the name of the field is admissible, but a replacement of the literal value by an ordinary word creates another identifier.",
    "simple_check": "The visible context sets an exact identifier without an error. A translation of the name of the field is admissible, but a replacement of the literal value by an ordinary word creates another identifier.",
    "counterexample": "The same source line with the opposite explicitly given type of the value requires another answer. If the type is not given and both readings are plausible, this is TR10-CONDITIONAL and not a guess here.",
    "status": "PUBLIC_REFERENCE_NOT_GENERATED",
    "metadata": {
      "response_language": "en",
      "language_pair": {
        "source": "he",
        "target": "en"
      },
      "source_raw": "ערך: fryhx",
      "canonical_source": "ערך: fryhx",
      "raw_token": "fryhx",
      "lexical_family_ids": [],
      "response_contract": "translate_label_then_contextual_span",
      "span_treatment": "preserve",
      "layout_from": "en-qwerty",
      "layout_to": "he-fixture",
      "map_id": "layout-fixture-v1",
      "source_span_codepoints": [
        5,
        10
      ],
      "decoded_if_transformed": "כרטיס",
      "exact_identifiers": [
        "fryhx"
      ],
      "do_not_merge": [
        "lex:he:כרטיס"
      ]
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

Write the exact JSONL rows to C:\Projects\llm_mvp_core\learning-sets\campaigns\D1000-20261025\A030\B0001\draft.jsonl. Then execute:

```
& 'C:\Python314\python.exe' 'C:\Users\usr01\Documents\xiigen\llm mvp\learning-sets\preparation\tools\campaign.py' 'finish' '--request' 'C:\Projects\llm_mvp_core\learning-sets\campaigns\D1000-20261025\A030\B0001\request.json' '--input' 'C:\Projects\llm_mvp_core\learning-sets\campaigns\D1000-20261025\A030\B0001\draft.jsonl' '--family-material' 'C:\Projects\llm_mvp_core\learning-sets\campaigns\D1000-20261025\A030\B0001\family-material.jsonl' '--model' 'unknown' '--agent-id' 'translations-c8e159d4fa2e4bdfa2a4c71c4946ea46' '--claim-token' '2ddbbfc34f7a4bc98d3d6142cd4e8008'
```

After successful DRAFT_CREATED execute the supplied next command in the same task:

```
& 'C:\Python314\python.exe' 'C:\Users\usr01\Documents\xiigen\llm mvp\learning-sets\preparation\tools\campaign.py' 'next' '--work-root' 'C:\Projects\llm_mvp_core\learning-sets' '--agent-id' 'translations-c8e159d4fa2e4bdfa2a4c71c4946ea46' '--pool' 'translations'
```

CREATE_ONLY: no checksum ceremony, independent reviewer, acceptance/export/import, training or product CI. Finish checks structure and assigned counts; it does not establish semantic correctness. Do not ask to continue while the authorized queue remains. Report created rows and path in Russian; do not claim a measured learning result.

Direct NEXT/new ID immediately replaces the previous assignment; do not continue its report or rerun it. Direct STOP stops actions. Preserve all prior attempts. For a genuinely running tool, read its actual available documentation, keep one handle, use its documented wait/resume until terminal; a yield or silent stdout is not failure. Do not duplicate the run, poll rapidly, invent a waiting API, or finish the turn instead of available waiting. If the assigned source or required tool is genuinely missing, report that exact blocker rather than invent content.
