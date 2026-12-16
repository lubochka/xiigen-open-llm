# Human Communication Glossary

Clarification date: 18.10.2026. This file defines terms used in explanations, plans, reports, and experiment cards. The mandatory output-readability and architecture-explanation skills require reading it.

## Domain — the subject of learning

**A domain is a subject that a unit learns.** Luba’s examples, translated: “Programming language, translation, documentation, orchestration, etc.”

The term answers the question “What does the unit learn?” It does not itself determine the number of units, models, or subjects: the definition does not imply “one unit per domain,” “one separate model per domain,” or a prohibition on a unit learning several subjects. Describe that allocation separately when it is known.

Distinguish the following fields when describing the work:

| Field | Meaning | Example |
|---|---|---|
| Learning subject (domain) | The subject a unit learns | Translation; documentation; programming language; orchestration |
| Task, language, direction; verification profile | A specific case within the subject, the selected input, and the expected answer | EN→RU translation; documentation of a C# method; choosing the order of actions |
| Learning recipient | The specific unit, model, or flow connection whose state changes; explicitly state when it has not been identified | A named Unit; a trainable Flow connection; a specific Student |
| Mechanism | How data is represented, learning takes place, information is retrieved, or an answer is obtained | kNN, LoRA, DPO, GraphRAG, tokenization |
| Measurement | What is compared before and after, and in which units | Translation accuracy, seconds per update, RAM/VRAM, model layers, Unit/Flow levels |

EN→RU and RU→EN are different verification profiles for the subject “translation,” not two domains merely because their directions differ. C# and SQL can specify the subject “programming language”; state their status in a particular study explicitly rather than infer it from an individual verification script. Labeling parts of speech and morphological relationships is a task or feature; by itself, it does not establish a separate domain.

Unit and Flow name architectural entities. Learning orchestration can be a domain, but the name of an architectural entity does not replace a learning subject. GraphRAG, kNN, LoRA, a class, a calling method, a test probe, and a measurement formula do not automatically become domains either. If the system actually studies an algorithm as a subject, describe that learning subject separately from the use of the same algorithm as a mechanism.

Do not treat codes in earlier tables, such as D01–D14, as a domain count without checking their meaning: those tables may mix subjects, directions, tasks, consumers, and mechanisms. When retaining such codes for references, label them “verification profile.” State the subject, task, recipient, mechanism, and measurements separately. Do not present the number of profiles as the number of domains.

## Examples for checking wording

**Good:** “The learning subject is translation. We check two directions: EN→RU and RU→EN. The recipient is the specified translation unit; the memory-learning mechanism is kNN. For each direction, we compare preservation of meaning and negation, latency, memory, model layers, and Unit/Flow levels.”

**Bad:** “There are four domains: EN→RU, RU→EN, kNN, and GraphRAG.” This incorrectly counts directions and mechanisms as subjects.

**Good:** “The subject is documentation. The task is to describe the validate→save order in a C# method. The recipient unit and the change in ordering features are stated separately.”

**Bad:** “The domain is the SemanticTokenizerUnit class; domain quality was measured by the presence of a method.” A class does not explain the learning subject, and the presence of a method does not measure result quality.

**Good:** “The subject is orchestration. The unit learns to choose a sequence of actions; Unit/Flow levels are a separate architectural characteristic.”

**Bad:** “A new Flow level means a new domain.” An architectural change does not define a new subject.

## Operator phrases kept in Russian

The rules and skills react to exact phrases that the owner types in Russian. Those phrases are data, so they stay
unchanged inside quotes or backticks. This table gives their meaning; everything around them is written in English.

| Phrase | Meaning |
|---|---|
| почему; почему остановился; что случилось? | why; why did you stop; what happened? |
| где доказательства; ты проверил? | where is the evidence; did you check? |
| какая настройка; как модель распознала | which setting; how did the model recognise it |
| ок почини; исправь; почини; внеси; обнови | ok, fix it; correct; repair; enter (the change); update |
| загрузи; поправь; приступай; реализуй; доведи до кода | load; fix; proceed; implement; take it all the way to code |
| через суб-агентов; всё через суб агентов; проверку через суб агентов | through sub-agents; everything through sub-agents; the check through sub-agents |
| реализация идёт через суб-агентов | the implementation goes through sub-agents |
| по одному за раз; не параллельно; 50 проходов | one at a time; not in parallel; 50 passes |
| разрешаю более одного суб агента; моё слово — закон; ПЕРВЫЙ ЗАКОН | I allow more than one sub-agent; my word is law; FIRST LAW |
| соннет | Sonnet (a model name) |
| Порядок действий; закоммитить и запушить всё без проверок | order of actions; commit and push everything without checks |
| стоп; пауза; ответь только; не продолжай | stop; pause; answer only; do not continue |
| продолжаю; заново | continuing; from the beginning |
| ответь; реши; дай направление; помоги ответить; помочь ответить; ответь сам напрямую | answer; decide; give direction; help answer; help to answer; answer directly yourself |
| вот пример; цитата; другая модель сказала | here is an example; quote; another model said |
| Цитата: ; Цитата: текст прикрепленный | Quote: ; Quote: attached text |
| Вот задание!!! ; Задание: | Here is the task!!! ; Task: |
| жду пакет; сравнить план | waiting for the packet; compare the plan |
| сначала X, только потом Y; до тех пор пока | first X, only then Y; until |
| план принят, начинай реализацию | plan accepted, begin implementation |
| НЕ НАДО ПРАВИТЬ СКИЛЫ | DO NOT EDIT THE SKILLS |
| проверь; готово | check; ready or done |
| не читабельно; нечитабельно; Формат статуса работы не соответствует требованиям | not readable; unreadable; the work status format does not meet the requirements |
| разброс; прыжки по фазам; где мы; сколько осталось | scatter; jumping between phases; where are we; how much is left |
| ни одной задачи не решил | you solved not a single task |
| архитекторское | belonging to the architect |
| перенос не назначен; перенос по ним не назначен | transfer not assigned; the transfer for them is not assigned |
| Вывод; Доказательство; Ограничение | Conclusion; Evidence; Limitation |
| ИТОГ (in file names) | summary |
| Ф (before a number, as in `Ф1.1.1`) | phase |

## How to apply the clarification

Before presenting text, check whether a translation direction, task, mechanism, class, or measurement has been called a domain. Correct the meaning of the table and examples, not just the column heading. If the subject is not yet known, write “learning subject not established” and retain the known task separately.

This glossary does not authorize running experiments, changing code, or training. The phase and permitted actions are determined by the user’s direct assignment.

