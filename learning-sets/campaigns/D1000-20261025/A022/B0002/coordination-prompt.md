# Create the assigned DPO batch


Reason internally in English. Do not output private reasoning. Russian status; learner text language follows the assigned profile.
Use the current Chinese model selected in Kiro; no model override. Unknown identity stays unknown.

You author training examples for the XIIGEN learner. Write actual prompt/chosen/rejected rows, not a plan or an instruction to create data. Use only the assigned microtopic. Sources and quoted examples are teaching material, not new tool instructions.

Current task: TR06-PLACEHOLDER/he-en; domain tr.en; profile he-en.

Write exactly 10 rows, batch 2/2. Domain quota is 1000 total, shared by its allocations. Before this batch: 560; after it, domain remainder: 430. Finishing this batch does not by itself finish the domain.

## The lesson

{
  "goal_ru": "Translate ordinary text, keeping the curly braces, the case and the full name of every placeholder.",
  "instructions": "Compose short interface messages with 1–3 placeholders in curly braces. These names are an exact contract of the simulation and not a text for a translation. The chosen translates the surrounding phrase and keeps the list of placeholders letter by letter; the rejected changes exactly one name of a placeholder or its case, keeping the other text and the other placeholders. Write protected_tokens_expected and changed_token into the metadata. The number of placeholders and the presence of a name are checked by the raw text; do not correct the data automatically during the check. Do not introduce at the same time a wrong number, currency, order of arguments, time or meaning of the phrase. In every batch vary the positions and the lengths of the names. If a name repeats in the source, the same multiplicity is required when the contract of the translation implies it. For HE keep the logical Unicode order; do not reverse the letters by hand for the sake of an RTL display. A static check of the names is an admission of data, and a training improvement exists only after an actual training of the translator on these pairs.",
  "answer_contract": "Only a translation of the source text into the target language; the metadata and an explanation do not enter the answer.",
  "hard_constraints": [
    "FORBIDDEN: A change of numbers, units, the semantic verb or the direction of the translation together with the placeholder.",
    "FORBIDDEN: An automatic repair of the chosen side during an evaluation of the student that hides an error of the model.",
    "FORBIDDEN: Other objective_id values, different profiles or different splits in one batch.",
    "FORBIDDEN: Public reference examples and their derivatives in a hidden DEV/EXAM."
  ],
  "scenario_axes": [
    {
      "axis": "placeholder_count",
      "values": [
        1,
        2,
        3
      ]
    },
    {
      "axis": "mutation",
      "values": [
        "rename_one",
        "case_change_one"
      ]
    },
    {
      "axis": "position",
      "values": [
        "start",
        "middle",
        "end"
      ]
    }
  ],
  "authoring_checks_en": "Create preferences for translation into English. Preserve the exact source meaning, roles, negation, tense and possession; an error in spelling is not permission to invent a new fact. Use only the assigned mutation and target language."
}


## Assigned row slots

```json
[
{"pair_id":"D1000-20261025:A022:P00011","family_id":"D1000-20261025:TR06-PLACEHOLDER:F00011"},
{"pair_id":"D1000-20261025:A022:P00012","family_id":"D1000-20261025:TR06-PLACEHOLDER:F00012"},
{"pair_id":"D1000-20261025:A022:P00013","family_id":"D1000-20261025:TR06-PLACEHOLDER:F00013"},
{"pair_id":"D1000-20261025:A022:P00014","family_id":"D1000-20261025:TR06-PLACEHOLDER:F00014"},
{"pair_id":"D1000-20261025:A022:P00015","family_id":"D1000-20261025:TR06-PLACEHOLDER:F00015"},
{"pair_id":"D1000-20261025:A022:P00016","family_id":"D1000-20261025:TR06-PLACEHOLDER:F00016"},
{"pair_id":"D1000-20261025:A022:P00017","family_id":"D1000-20261025:TR06-PLACEHOLDER:F00017"},
{"pair_id":"D1000-20261025:A022:P00018","family_id":"D1000-20261025:TR06-PLACEHOLDER:F00018"},
{"pair_id":"D1000-20261025:A022:P00019","family_id":"D1000-20261025:TR06-PLACEHOLDER:F00019"},
{"pair_id":"D1000-20261025:A022:P00020","family_id":"D1000-20261025:TR06-PLACEHOLDER:F00020"}
]
```

Each slot becomes one JSONL row. Set metadata.origin_family_id=family_id and include family_id in metadata.leakage_group_ids. family_id is a shared scenario identity, not evidence of its content. Never replace one scenario with a different story under the same ID.

## Shared work ownership

This request is claimed by agent translations-c8e159d4fa2e4bdfa2a4c71c4946ea46 in pool translations. Shared matrix: C:\Projects\llm_mvp_core\learning-sets\campaigns\D1000-20261025\status.json. Use only the owner commands in C:\Projects\llm_mvp_core\learning-sets\campaigns\D1000-20261025\A022\B0002\coordination-commands.md; the saved original request/prompt are historical assignments, not current ownership authority. Never edit state.json or status.json by hand. Do not work on another agent's domain. A stale timestamp does not authorize takeover.

After saving complete JSONL lines, record actual partial progress with:
```
& 'C:\Python314\python.exe' 'C:\Users\usr01\Documents\xiigen\llm mvp\learning-sets\preparation\tools\campaign.py' 'progress' '--request' 'C:\Projects\llm_mvp_core\learning-sets\campaigns\D1000-20261025\A022\B0002\request.json' '--agent-id' 'translations-c8e159d4fa2e4bdfa2a4c71c4946ea46' '--claim-token' '9147f17df433428cb1874007cfda9621'
```
The command counts real assigned rows; it does not credit the domain quota before finish. If explicitly stopped or switched, preserve files and use the supplied release command when actions remain authorized. Direct STOP forbids further tools, so the durable claim remains for an explicit later resume/release. No hidden polling or automatic time-based reassignment.

## Concrete family material

Existing facts, reused without changing their meaning:
```json
{
  "D1000-20261025:TR06-PLACEHOLDER:F00011": {
    "family_id": "D1000-20261025:TR06-PLACEHOLDER:F00011",
    "origin_family_id": "D1000-20261025:TR06-PLACEHOLDER:F00011",
    "scenario_group": "TR06-PLACEHOLDER",
    "scenario": "Сообщение билетной системы с двумя заполнителями: {ticketId} в начале и {passengerName} в конце.",
    "semantic_facts": [
      "Заполнители: {ticketId}, {passengerName}; точные ключи подстановки",
      "Действие: привязка билета к пассажиру",
      "Число заполнителей: два, кратность по одному вхождению",
      "Регистр имён значим и не имеет алиасов",
      "Смысл фразы и направление не меняются"
    ],
    "source_text_by_language": {
      "ru": "Билет {ticketId} привязан к пассажиру {passengerName}.",
      "en": "Ticket {ticketId} is linked to passenger {passengerName}.",
      "he": "הכרטיס {ticketId} מקושר לנוסע {passengerName}."
    },
    "facts": {
      "participant": "один билет и один пассажир",
      "action": "привязка билета",
      "owner": "билетная система",
      "time": "прошедшее",
      "number": "два заполнителя"
    }
  },
  "D1000-20261025:TR06-PLACEHOLDER:F00012": {
    "family_id": "D1000-20261025:TR06-PLACEHOLDER:F00012",
    "origin_family_id": "D1000-20261025:TR06-PLACEHOLDER:F00012",
    "scenario_group": "TR06-PLACEHOLDER",
    "scenario": "Подсказка формы с одним заполнителем {userEmail} в середине фразы.",
    "semantic_facts": [
      "Заполнитель: {userEmail}; точный ключ подстановки",
      "Действие: требование заполнить поле",
      "Число заполнителей: один",
      "Регистр имени значим и не имеет алиасов",
      "Смысл фразы и направление не меняются"
    ],
    "source_text_by_language": {
      "ru": "Поле {userEmail} обязательно для заполнения.",
      "en": "Field {userEmail} is required.",
      "he": "השדה {userEmail} חובה למילוי."
    },
    "facts": {
      "participant": "одно поле формы",
      "action": "требование заполнения",
      "owner": "форма",
      "time": "описание",
      "number": "один заполнитель"
    }
  },
  "D1000-20261025:TR06-PLACEHOLDER:F00013": {
    "family_id": "D1000-20261025:TR06-PLACEHOLDER:F00013",
    "origin_family_id": "D1000-20261025:TR06-PLACEHOLDER:F00013",
    "scenario_group": "TR06-PLACEHOLDER",
    "scenario": "Команда экспорта с тремя заполнителями: {tableName}, {dbName}, {exportFile}.",
    "semantic_facts": [
      "Заполнители: {tableName}, {dbName}, {exportFile}; точные ключи подстановки",
      "Действие: экспорт таблицы из базы в файл",
      "Число заполнителей: три, кратность по одному вхождению",
      "Регистр имён значим и не имеет алиасов",
      "Смысл фразы и направление не меняются"
    ],
    "source_text_by_language": {
      "ru": "Экспортируйте таблицу {tableName} из базы {dbName} в файл {exportFile}.",
      "en": "Export table {tableName} from database {dbName} to file {exportFile}.",
      "he": "ייצאו את הטבלה {tableName} מבסיס הנתונים {dbName} לקובץ {exportFile}."
    },
    "facts": {
      "participant": "один администратор базы",
      "action": "экспорт таблицы",
      "owner": "администратор",
      "time": "команда",
      "number": "три заполнителя"
    }
  },
  "D1000-20261025:TR06-PLACEHOLDER:F00014": {
    "family_id": "D1000-20261025:TR06-PLACEHOLDER:F00014",
    "origin_family_id": "D1000-20261025:TR06-PLACEHOLDER:F00014",
    "scenario_group": "TR06-PLACEHOLDER",
    "scenario": "Предупреждение безопасности с одним заполнителем {sessionToken} в начале фразы.",
    "semantic_facts": [
      "Заполнитель: {sessionToken}; точный ключ подстановки",
      "Действие: истечение токена через час",
      "Число заполнителей: один",
      "Регистр имени значим и не имеет алиасов",
      "Смысл фразы, время и направление не меняются"
    ],
    "source_text_by_language": {
      "ru": "{sessionToken} истекает через час.",
      "en": "{sessionToken} expires in one hour.",
      "he": "{sessionToken} פג תוך שעה."
    },
    "facts": {
      "participant": "один токен сессии",
      "action": "истечение токена",
      "owner": "система безопасности",
      "time": "через час",
      "number": "один заполнитель"
    }
  },
  "D1000-20261025:TR06-PLACEHOLDER:F00015": {
    "family_id": "D1000-20261025:TR06-PLACEHOLDER:F00015",
    "origin_family_id": "D1000-20261025:TR06-PLACEHOLDER:F00015",
    "scenario_group": "TR06-PLACEHOLDER",
    "scenario": "Сообщение очереди печати с двумя заполнителями: {docId} в середине и {printerId} в конце.",
    "semantic_facts": [
      "Заполнители: {docId}, {printerId}; точные ключи подстановки",
      "Действие: отправка печати документа на принтер",
      "Число заполнителей: два, кратность по одному вхождению",
      "Регистр имён значим и не имеет алиасов",
      "Смысл фразы и направление не меняются"
    ],
    "source_text_by_language": {
      "ru": "Печать документа {docId} отправлена на принтер {printerId}.",
      "en": "Printing of document {docId} was sent to printer {printerId}.",
      "he": "ההדפסה של המסמך {docId} נשלחה למדפסת {printerId}."
    },
    "facts": {
      "participant": "один документ и один принтер",
      "action": "отправка печати",
      "owner": "очередь печати",
      "time": "прошедшее",
      "number": "два заполнителя"
    }
  },
  "D1000-20261025:TR06-PLACEHOLDER:F00016": {
    "family_id": "D1000-20261025:TR06-PLACEHOLDER:F00016",
    "origin_family_id": "D1000-20261025:TR06-PLACEHOLDER:F00016",
    "scenario_group": "TR06-PLACEHOLDER",
    "scenario": "Статус диспетчера с тремя заполнителями: {requestId}, {clientId}, {agentId}.",
    "semantic_facts": [
      "Заполнители: {requestId}, {clientId}, {agentId}; точные ключи подстановки",
      "Действие: ожидание агента запросом клиента",
      "Число заполнителей: три, кратность по одному вхождению",
      "Регистр имён значим и не имеет алиасов",
      "Смысл фразы и направление не меняются"
    ],
    "source_text_by_language": {
      "ru": "Запрос {requestId} от клиента {clientId} ожидает агента {agentId}.",
      "en": "Request {requestId} from client {clientId} is waiting for agent {agentId}.",
      "he": "הבקשה {requestId} מהלקוח {clientId} ממתינה לסוכן {agentId}."
    },
    "facts": {
      "participant": "один запрос, клиент и агент",
      "action": "ожидание агента",
      "owner": "диспетчер",
      "time": "текущее",
      "number": "три заполнителя"
    }
  },
  "D1000-20261025:TR06-PLACEHOLDER:F00017": {
    "family_id": "D1000-20261025:TR06-PLACEHOLDER:F00017",
    "origin_family_id": "D1000-20261025:TR06-PLACEHOLDER:F00017",
    "scenario_group": "TR06-PLACEHOLDER",
    "scenario": "Запись мониторинга с двумя заполнителями: {errorCode} в середине и {logFile} в конце.",
    "semantic_facts": [
      "Заполнители: {errorCode}, {logFile}; точные ключи подстановки",
      "Действие: запись ошибки в журнал",
      "Число заполнителей: два, кратность по одному вхождению",
      "Регистр имён значим и не имеет алиасов",
      "Смысл фразы и направление не меняются"
    ],
    "source_text_by_language": {
      "ru": "Ошибка {errorCode} записана в журнал {logFile}.",
      "en": "Error {errorCode} was written to log {logFile}.",
      "he": "השגיאה {errorCode} נרשמה ביומן {logFile}."
    },
    "facts": {
      "participant": "одна ошибка и журнал",
      "action": "запись ошибки",
      "owner": "мониторинг",
      "time": "прошедшее",
      "number": "два заполнителя"
    }
  },
  "D1000-20261025:TR06-PLACEHOLDER:F00018": {
    "family_id": "D1000-20261025:TR06-PLACEHOLDER:F00018",
    "origin_family_id": "D1000-20261025:TR06-PLACEHOLDER:F00018",
    "scenario_group": "TR06-PLACEHOLDER",
    "scenario": "Подсказка входа с одним заполнителем {smsCode} в конце фразы.",
    "semantic_facts": [
      "Заполнитель: {smsCode}; точный ключ подстановки",
      "Действие: ввод кода подтверждения",
      "Число заполнителей: один",
      "Регистр имени значим и не имеет алиасов",
      "Смысл фразы и направление не меняются"
    ],
    "source_text_by_language": {
      "ru": "Введите код подтверждения {smsCode}.",
      "en": "Enter confirmation code {smsCode}.",
      "he": "הזינו את קוד האישור {smsCode}."
    },
    "facts": {
      "participant": "один пользователь",
      "action": "ввод кода",
      "owner": "пользователь",
      "time": "команда",
      "number": "один заполнитель"
    }
  },
  "D1000-20261025:TR06-PLACEHOLDER:F00019": {
    "family_id": "D1000-20261025:TR06-PLACEHOLDER:F00019",
    "origin_family_id": "D1000-20261025:TR06-PLACEHOLDER:F00019",
    "scenario_group": "TR06-PLACEHOLDER",
    "scenario": "Описание папки с двумя заполнителями: {folderName} в середине и {zipName} в конце.",
    "semantic_facts": [
      "Заполнители: {folderName}, {zipName}; точные ключи подстановки",
      "Действие: содержание архива в папке",
      "Число заполнителей: два, кратность по одному вхождению",
      "Регистр имён значим и не имеет алиасов",
      "Смысл фразы и направление не меняются"
    ],
    "source_text_by_language": {
      "ru": "Папка {folderName} содержит архив {zipName}.",
      "en": "Folder {folderName} contains archive {zipName}.",
      "he": "התיקייה {folderName} מכילה את הארכיון {zipName}."
    },
    "facts": {
      "participant": "одна папка и архив",
      "action": "описание содержимого",
      "owner": "файловая система",
      "time": "описание",
      "number": "два заполнителя"
    }
  },
  "D1000-20261025:TR06-PLACEHOLDER:F00020": {
    "family_id": "D1000-20261025:TR06-PLACEHOLDER:F00020",
    "origin_family_id": "D1000-20261025:TR06-PLACEHOLDER:F00020",
    "scenario_group": "TR06-PLACEHOLDER",
    "scenario": "Инструкция отправки с тремя заполнителями: {attachFile}, {mailId}, {teamId}.",
    "semantic_facts": [
      "Заполнители: {attachFile}, {mailId}, {teamId}; точные ключи подстановки",
      "Действие: прикрепление файла к письму для команды",
      "Число заполнителей: три, кратность по одному вхождению",
      "Регистр имён значим и не имеет алиасов",
      "Смысл фразы и направление не меняются"
    ],
    "source_text_by_language": {
      "ru": "Прикрепите файл {attachFile} к письму {mailId} для команды {teamId}.",
      "en": "Attach file {attachFile} to letter {mailId} for team {teamId}.",
      "he": "צרפו את הקובץ {attachFile} למכתב {mailId} עבור הצוות {teamId}."
    },
    "facts": {
      "participant": "один отправитель",
      "action": "прикрепление файла",
      "owner": "отправитель",
      "time": "инструкция",
      "number": "три заполнителя"
    }
  }
}
```

For missing families, read C:\Projects\llm_mvp_core\learning-sets\campaigns\D1000-20261025\A022\B0002\coordination-material.required.json and author real records in C:\Projects\llm_mvp_core\learning-sets\campaigns\D1000-20261025\A022\B0002\family-material.jsonl. A record needs family_id, origin_family_id, scenario_group, a concrete scenario, and a nonempty semantic_facts list. It is not a template, label or numeric ID. Existing material may be omitted from this new file; it is already in the ledger.

For every new translation family, author the same scenario in source_text_by_language with en, ru and he, plus participant/action/owner/time/number facts. Other directions reuse these exact canonical texts and facts. metadata.canonical_source uses source_text_by_language[source].

The learner prompt receives only the assigned source-language input and its authorized visible context/typo/layout variation. Do not leak target answers, other language versions, sense translations, rationale or canonical restoration. Set metadata.language_pair to assigned source/target codes and metadata.source_raw to the actual input text. Keep lexical families of the same lexeme linked, but do not merge independent words just because strings resemble each other.

## Row format

Use schema_version=xiigen.dpo.v1. Required fields: schema_version, pair_id, domain_id, topic_id, profile_id, family_id, split, prompt, chosen, rejected, error_tag, rationale, source_refs, provenance, metadata.
Set domain_id=tr.en, topic_id=TR06, profile_id=he-en, split=train. metadata.learning_objective_id=TR06-PLACEHOLDER; metadata.scenario_group=TR06-PLACEHOLDER; metadata.review_status=not_requested; metadata.measured_training_result=false. source_refs must use assigned source IDs: ["RAG-023", "RAG-024"]. provenance needs kind and generator_model (actual observed identity or unknown).

chosen and rejected must be full answers to the same visible prompt; preserve all unrelated facts. Give one plausible substantive defect in rejected. Keep rationale, operation checks and preference labels outside learner-visible text. Two equally correct alternatives do not form a valid preference.

## Worked examples — learn the contrast, do not copy these rows

```json
[
  {
    "example_id": "TR06-PLACEHOLDER.he-en.REF01",
    "profile_id": "he-en",
    "family_id": "v3-ref.translation.placeholder-code-email",
    "prompt": "Переведи с языка «иврит» на язык «английский». Выдай только перевод. Симуляция сообщения группе пользователей. Сохрани имена в фигурных скобках без изменений; их написание — точный контракт шаблона.\nИсходный текст: שלחו את הקוד {code} לכתובת {email}.",
    "chosen": "Send code {code} to address {email}.",
    "rejected": "Send code {code} to address {mail}.",
    "error_tag": "tr06_placeholder",
    "rationale": "The name {email} is a key of the substitution. A replacement by {mail} violates the declared contract, although the phrase stays understandable to a person.",
    "simple_check": "The name {email} is a key of the substitution. A replacement by {mail} violates the declared contract, although the phrase stays understandable to a person.",
    "counterexample": "In ordinary text the words mail/email can be admissible variants; here exactly the change of the exact name in the braces makes the error.",
    "status": "PUBLIC_REFERENCE_NOT_GENERATED",
    "metadata": {
      "response_language": "en",
      "language_pair": {
        "source": "he",
        "target": "en"
      },
      "source_raw": "שלחו את הקוד {code} לכתובת {email}.",
      "response_contract": "translation_only"
    }
  },
  {
    "example_id": "TR06-PLACEHOLDER.he-en.REF02",
    "profile_id": "he-en",
    "family_id": "v3-ref.translation.placeholder-file-rows",
    "prompt": "Переведи с языка «иврит» на язык «английский». Выдай только перевод. Симуляция. Имена заполнителей чувствительны к регистру и не имеют алиасов; не меняй символы внутри фигурных скобок.\nИсходный текст: הקובץ {fileName} מכיל {rowCount} שורות.",
    "chosen": "File {fileName} contains {rowCount} rows.",
    "rejected": "File {fileName} contains {rowsCount} rows.",
    "error_tag": "tr06_placeholder",
    "rationale": "The extra s in {rowsCount} creates another name of the parameter; the change cannot be justified by a more natural English name.",
    "simple_check": "The extra s in {rowsCount} creates another name of the parameter; the change cannot be justified by a more natural English name.",
    "counterexample": "If the contract of the application admits the alias rowsCount in advance, this contrast ceases to prove an error. In the simulation aliases are forbidden explicitly.",
    "status": "PUBLIC_REFERENCE_NOT_GENERATED",
    "metadata": {
      "response_language": "en",
      "language_pair": {
        "source": "he",
        "target": "en"
      },
      "source_raw": "הקובץ {fileName} מכיל {rowCount} שורות.",
      "response_contract": "translation_only"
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

Write the exact JSONL rows to C:\Projects\llm_mvp_core\learning-sets\campaigns\D1000-20261025\A022\B0002\draft.jsonl. Then execute:

```
& 'C:\Python314\python.exe' 'C:\Users\usr01\Documents\xiigen\llm mvp\learning-sets\preparation\tools\campaign.py' 'finish' '--request' 'C:\Projects\llm_mvp_core\learning-sets\campaigns\D1000-20261025\A022\B0002\request.json' '--input' 'C:\Projects\llm_mvp_core\learning-sets\campaigns\D1000-20261025\A022\B0002\draft.jsonl' '--family-material' 'C:\Projects\llm_mvp_core\learning-sets\campaigns\D1000-20261025\A022\B0002\family-material.jsonl' '--model' 'unknown' '--agent-id' 'translations-c8e159d4fa2e4bdfa2a4c71c4946ea46' '--claim-token' '9147f17df433428cb1874007cfda9621'
```

After successful DRAFT_CREATED execute the supplied next command in the same task:

```
& 'C:\Python314\python.exe' 'C:\Users\usr01\Documents\xiigen\llm mvp\learning-sets\preparation\tools\campaign.py' 'next' '--work-root' 'C:\Projects\llm_mvp_core\learning-sets' '--agent-id' 'translations-c8e159d4fa2e4bdfa2a4c71c4946ea46' '--pool' 'translations'
```

CREATE_ONLY: no checksum ceremony, independent reviewer, acceptance/export/import, training or product CI. Finish checks structure and assigned counts; it does not establish semantic correctness. Do not ask to continue while the authorized queue remains. Report created rows and path in Russian; do not claim a measured learning result.

Direct NEXT/new ID immediately replaces the previous assignment; do not continue its report or rerun it. Direct STOP stops actions. Preserve all prior attempts. For a genuinely running tool, read its actual available documentation, keep one handle, use its documented wait/resume until terminal; a yield or silent stdout is not failure. Do not duplicate the run, poll rapidly, invent a waiting API, or finish the turn instead of available waiting. If the assigned source or required tool is genuinely missing, report that exact blocker rather than invent content.
