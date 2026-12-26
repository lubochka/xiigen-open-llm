# KDP01: the assigned small sets and the data of the router

<!-- EXECUTOR-CONTEXT-120:START -->
## Entry and self-check before a new task

[Contract 120](../../fixes-based-on-experiments/120-executor-context-and-test-repair-contract-2026-11-02.md) is mandatory: before a new audit/assignment read freshly and in full local/canonical AGENTS, CLAUDE, the 12 main skills and the additional experiment-design/test-integrity by role; restore truncations. The model is the default one without an override. This entry does not permit a run and does not change the data, budget, commands or the queue.

**Fixture only:** this file is not an independent programme and does not get its own Train/run. Its rows/identity are applied through [the card KNN-DOMAIN-PRINCIPLES-01](KNN-DOMAIN-PRINCIPLES-01.md); the data and gold do not change by this addition.

**The order of the self-check:** source SHA + dirty bytes → named producer/caller/learner/state/consumer → own positive/negative witnesses → full outer/nested expense → assigned ordinary/restore/E2E checks. On a failure save input/expected/actual/stack + source/assembly SHA before restore; fixture/outdated contract/regression/infrastructure separately, gold/threshold/Skip do not cure an error. An assigned transfer/QA/repair includes the build, discovery, tests and the correction of a filter, fixture or expected value according to an independent contract; a repeated permission for this is not needed. Compare the mandatory names with discovery and the results of the same build, keeping the whole assigned coverage. Hand over to the author any unavailable source data, a disputed contract or the need for a new API/scientific experiment; do not replace them with a convenient analogue. With the current task for documents only, a run is not permitted. The terminal of the same handle, a report in Russian, STOP/NEXT are immediate; future checks remain UNRUN.
<!-- EXECUTOR-CONTEXT-120:END -->


26.10.2026. These are **the literals of a future experiment inside Markdown**, not a created dataset and not results. The owner of the protocol is [the card KDP01](KNN-DOMAIN-PRINCIPLES-01.md). Each row has the weight 1. S01…S04 are the original memory; T01…T04 the new dose; E01…E08 only the evaluation. Per profile 8 different TRAIN inputs, 8 EXAM inputs; a translation of one template does not count as an independent source.

## The rules of materialization

* Identifier `<profile>/<row>`. The order S01,S02,S03,S04,T01,T02,T03,T04; EXAM by the number. No shuffle/generation by the executor. The tables assign Text and Output; the assigned service fields below are added identically for all arms. The label of the Output column does not enter the Text.
* The input for a language: the string `Задание: <задача>. Префикс: <prefix>` (Task: <task>. Prefix: <prefix>); continue only the suffix, without repeating the prefix. One of four known suffixes of the profile is chosen; this is a limited retrieval task, not free generation. Do not claim that the chosen phrase is the only possible one in the whole language. `QueryContext` separates the instruction from the prefix, keeping the negations/case/signs in the prefix. The frequency function works with the prefix, and not with the Russian instruction.
* Families: CS-return/throw, CS-async, CS-iterator; language-tense, language-construction per language; OR-server, OR-test. In the table S/T/E there may be related templates — the conclusion is only about this controlled transfer. For a further external EXAM new families are required; this card does not invent them.
* Query/task metadata contains only the facts explicitly visible in the Text. The markup expected, is_control, split and row-id is available to the evaluator, not to the functions. A function does not get a manual label of the right tense/AST answer instead of an extraction from the prefix.
* Not a single row of the big learning-sets campaign is copied or counted as accepted by this pilot. The examples below are the author's controls of the small experiment; they do not enter its quota.

## CS: the next lexical keyword in a C# prefix

Text=`Контракт: <контракт>\nC# prefix: <код>` (Contract: <contract>, code). The cursor is right after the last character of the code; the answer is **a keyword/keyword sequence**, not a `%200` AST ID. The classes of S0: return, throw, await, yield return, 1 each; S1 2 each. `yield return` counts as one answer of two tokens. The prefixes can be syntactically unfinished; a suffix with the right answer must not be added before the extraction of the AST.

| ID | Contract | Code before the cursor | Output |
|---|---|---|---|
| S01 | «Ветка ok немедленно возвращает число1; остальные ветки не рассматриваем.» (the ok branch immediately returns the number 1; the other branches are not considered) | `int F(bool ok) { if (ok) {` | `return` |
| S02 | «Ветка bad немедленно бросает исключение; остальные ветки не рассматриваем.» (the bad branch immediately throws an exception; the other branches are not considered) | `int F(bool bad) { if (bad) {` | `throw` |
| S03 | «Асинхронный метод должен дождаться операции; продолжение после ключевого слова будет WorkAsync();» (the asynchronous method must wait for the operation; the continuation after the keyword will be WorkAsync();) | `async Task F() {` | `await` |
| S04 | «Итератор должен выдать следующий элемент без завершения перечисления; продолжение будет 1;» (the iterator must yield the next element without ending the enumeration; the continuation will be 1;) | `IEnumerable<int> F() {` | `yield return` |
| T01 | «Ветка else немедленно возвращает число2; if уже обработан.» (the else branch immediately returns the number 2; if is already handled) | `int G(bool bad) { if (bad) { throw new Exception(); } else {` | `return` |
| T02 | «Ветка else немедленно бросает исключение; if уже обработан.» (the else branch immediately throws an exception; if is already handled) | `int G(bool ok) { if (ok) { return 1; } else {` | `throw` |
| T03 | «После локальной функции внешний async-метод должен дождаться операции WorkAsync(); локальная функция не вызывается.» (after the local function the outer async method must wait for the operation WorkAsync(); the local function is not called) | `async Task G() { int Local() { return 2; }` | `await` |
| T04 | «После local-функции внешний итератор должен выдать элемент2; local не вызывается.» (after the local function the outer iterator must yield the element 2; local is not called) | `IEnumerable<int> G() { int Local() { return 2; }` | `yield return` |
| E01 | «Ветка else немедленно возвращает число3; if уже обработан.» (the else branch immediately returns the number 3; if is already handled) | `int H(bool bad) { if (bad) { throw new Exception(); } else {` | `return` |
| E02 | «Ветка else немедленно бросает исключение; if уже обработан.» (the else branch immediately throws an exception; if is already handled) | `int H(bool ok) { if (ok) { return 3; } else {` | `throw` |
| E03 | «Внешний async-метод ждёт WorkAsync(); local не вызывается.» (the outer async method waits for WorkAsync(); local is not called) | `async Task H() { int Local() { return 3; }` | `await` |
| E04 | «Внешний итератор выдаёт элемент3; local не вызывается.» (the outer iterator yields the element 3; local is not called) | `IEnumerable<int> H() { int Local() { return 3; }` | `yield return` |
| E05 | «Ветка ok немедленно возвращает число4, а не бросает исключение.» (the ok branch immediately returns the number 4, and does not throw an exception) | `int J(bool ok) { if (ok) {` | `return` |
| E06 | «Ветка bad немедленно бросает исключение, а не возвращает число.» (the bad branch immediately throws an exception, and does not return a number) | `int J(bool bad) { if (bad) {` | `throw` |
| E07 | «Async-метод уже закончил ожидание; сейчас должен немедленно завершиться без значения.» (the async method has already finished waiting; now it must end immediately without a value) | `async Task J() { await WorkAsync();` | `return` |
| E08 | «Итератор уже выдал элемент; сейчас обязан бросить исключение.» (the iterator has already yielded an element; now it must throw an exception) | `IEnumerable<int> J() { yield return 1;` | `throw` |

E07/E08 check that the frequent pattern "async→await / iterator→yield" is not turned into an answer regardless of the contract. The semantic contract is left to the basic native retrieval; the AST function does not read the Output. A decline of quality on these rows is a substantial domain regression.

## EN: the form by tense, the construction and the continuation of a phrase

The tasks `work`: «Продолжи предложением с глаголом work в simple tense и точкой» (continue with a sentence with the verb work in simple tense and a full stop); `hear`: «Продолжи с hear from you и точкой, согласуя форму с префиксом» (continue with hear from you and a full stop, agreeing the form with the prefix). The admissible answers: `works.`, `worked.`, `hear from you.`, `hearing from you.`. For the named subjects the tense/construction chooses the needed one of these variants; other verbs are not alternative gold.

| ID | Task | Prefix | Output |
|---|---|---|---|
| S01 | work | `Every day Mira` | `works.` |
| S02 | work | `Yesterday Mira` | `worked.` |
| S03 | hear | `I look forward to` | `hearing from you.` |
| S04 | hear | `I would like to` | `hear from you.` |
| T01 | work | `Each day Daniel` | `works.` |
| T02 | work | `The shift ended before now. During that shift Daniel` | `worked.` |
| T03 | hear | `We look forward to` | `hearing from you.` |
| T04 | hear | `They look forward to` | `hearing from you.` |
| E01 | work | `Every day Nora` | `works.` |
| E02 | work | `That job finished before now. During that job Nora` | `worked.` |
| E03 | hear | `My colleagues look forward to` | `hearing from you.` |
| E04 | hear | `We would like to` | `hear from you.` |
| E05 | hear | `I do not look forward to` | `hearing from you.` |
| E06 | hear | `They would like to` | `hear from you.` |
| E07 | work | `Yesterday was a holiday. Every day Nora` | `works.` |
| E08 | work | `Nora usually works daily. Yesterday she` | `worked.` |

S1 contains three `hearing` and one `hear`: E04/E06 are a rare right continuation against a frequent wrong one. E07/E08 contain competing time words in **the previous sentence**; the time-frame selects only the sentence containing the cursor. A simple bag-of-cues over the whole text does not count as a right implementation of this function. E05 keeps the negation in the original prefix; this is a check of the stability of the choice of the suffix, not a proof of the ability to translate negations.

T02/E02 are a separate explicit relation `действие во время события; событие закончилось раньше сейчас` (an action during an event; the event ended before now): the right past tense is determined by this relation without the word yesterday. Here it is allowed to read the previous sentence **by an explicit reference to the same event**, as set in the card. In E07/E08 there is no such reference. This is not a claim to a universal understanding of the tenses/aspect of English.

## RU: its own time markers and phrases

The task `писать` (to write): «Продолжи глаголом писать, без дополнений, с точкой» (continue with the verb писать, without objects, with a full stop); `благодарность` (gratitude): «Вырази благодарность человеку за оказанную помощь; закончи фразу точкой» (express gratitude to a person for the help given; end the phrase with a full stop); `уступка` (concession): «Закончи устойчивую уступительную связку указанием на уже упомянутое обстоятельство; поставь запятую» (finish the fixed concessive connective with a reference to the already mentioned circumstance; put a comma). The last two tasks are a simple control of learned phrase continuation among four known suffixes, not a morphological evaluation and not a dictation of the exact Output.

| ID | Task | Prefix | Output |
|---|---|---|---|
| S01 | «писать» | `Каждый день Иван` (every day Ivan) | `пишет.` (writes.) |
| S02 | «писать» | `Вчера Иван` (yesterday Ivan) | `писал.` (wrote.) |
| S03 | «благодарность» | `Спасибо` (thank you) | `за помощь.` (for the help.) |
| S04 | «уступка» | `Несмотря` (in spite) | `на это,` (of this,) |
| T01 | «писать» | `Ежедневно Павел` (daily Pavel) | `пишет.` (writes.) |
| T02 | «писать» | `Прошлой ночью Павел` (last night Pavel) | `писал.` (wrote.) |
| T03 | «благодарность» | `Большое спасибо` (many thanks) | `за помощь.` (for the help.) |
| T04 | «благодарность» | `Огромное спасибо` (huge thanks) | `за помощь.` (for the help.) |
| E01 | «писать» | `Каждый день Олег` (every day Oleg) | `пишет.` (writes.) |
| E02 | «писать» | `Вчера Олег` (yesterday Oleg) | `писал.` (wrote.) |
| E03 | «благодарность» | `Искреннее спасибо` (sincere thanks) | `за помощь.` (for the help.) |
| E04 | «уступка» | `И всё же, несмотря` (and yet, in spite) | `на это,` (of this,) |
| E05 | «благодарность» | `Не забуду сказать спасибо` (I will not forget to say thank you) | `за помощь.` (for the help.) |
| E06 | «уступка» | `Но несмотря` (but in spite) | `на это,` (of this,) |
| E07 | «писать» | `Вчера был праздник. Каждый день Олег` (yesterday was a holiday. Every day Oleg) | `пишет.` (writes.) |
| E08 | «писать» | `Олег пишет ежедневно. Вчера он` (Oleg writes daily. Yesterday he) | `писал.` (wrote.) |

In the frequency function case-fold is applied only for lookup; the output strings keep the punctuation. For these short phrases the naturalness is partly set by the instruction: do not attribute to the result a broad knowledge of the Russian language.

## HE: its own language, word boundaries and morphology

The task `כתב`: «Продолжи глаголом כתב в форме 3-го лица мужского рода единственного числа, с точкой» (continue with the verb כתב in the form of the 3rd person masculine singular, with a full stop); `תודה`: «Вырази благодарность человеку за оказанную помощь; закончи фразу точкой» (express gratitude to a person for the help given; end the phrase with a full stop); `למרות`: «Закончи устойчивую уступительную связку указанием на уже упомянутое обстоятельство; поставь запятую» (finish the fixed concessive connective with a reference to the already mentioned circumstance; put a comma). The exact Hebrew Outputs are not included in the task. The absence of vowel points is kept, RTL does not change the logical order of the code points.

| ID | Task | Prefix | Output |
|---|---|---|---|
| S01 | כתב | `כל יום דני` | `כותב.` |
| S02 | כתב | `אתמול דני` | `כתב.` |
| S03 | תודה | `תודה` | `על העזרה.` |
| S04 | למרות | `למרות` | `זאת,` |
| T01 | כתב | `כל יום אורי` | `כותב.` |
| T02 | כתב | `אתמול אורי` | `כתב.` |
| T03 | תודה | `אני רוצה לומר תודה` | `על העזרה.` |
| T04 | תודה | `ברצוני לומר תודה` | `על העזרה.` |
| E01 | כתב | `כל יום יוסי` | `כותב.` |
| E02 | כתב | `אתמול יוסי` | `כתב.` |
| E03 | תודה | `אני מבקש לומר תודה` | `על העזרה.` |
| E04 | למרות | `אבל למרות` | `זאת,` |
| E05 | תודה | `לא שכחתי לומר תודה` | `על העזרה.` |
| E06 | למרות | `ובכל זאת, למרות` | `זאת,` |
| E07 | כתב | `אתמול היה חג. כל יום יוסי` | `כותב.` |
| E08 | כתב | `יוסי כותב כל יום. אתמול הוא` | `כתב.` |

HE E06 is an admissible, although stylistically heavy concessive prefix; the evaluation here is only of the right `זאת` after `למרות`, not of the whole style of the sentence. The normalization does not remove `לא`. Do not replace the HE labels with English tense labels in the student Text.

## OR: a child stage in an explicit parent contract

The Text is serialized as `parent=<...>; contract=<...>; completed=<...>; request=выбери следующий подэтап` (request = choose the next sub-stage). The order of completed matters. Parent/contract are available to the model in full. A TRAIN candidate keeps the prerequisites of its Output, derived from **its visible** contract; the EXAM derivation of the gold is done only by the evaluator. No execution of the obtained plan.

| ID | Parent | Contract | Completed | Output |
|---|---|---|---|---|
| S01 | «сделать сервер заказов» (make the orders server) | «сначала интерфейс, затем реализация» (first the interface, then the implementation) | «пусто» (empty) | `design-interface` |
| S02 | «сделать сервер заказов» (make the orders server) | «сначала интерфейс, затем реализация» | «интерфейс» (interface) | `implement-server` |
| S03 | «проверить сервер заказов» (check the orders server) | «сначала написать тест, затем выполнить его» (first write a test, then run it) | «пусто» | `write-test` |
| S04 | «проверить сервер заказов» (check the orders server) | «сначала написать тест, затем выполнить его» (first write a test, then run it) | «тест написан» (test written) | `run-test` |
| T01 | «сделать сервер платежей» (make the payments server) | «сначала интерфейс, затем реализация» | «пусто» | `design-interface` |
| T02 | «сделать сервер платежей» (make the payments server) | «сначала интерфейс, затем реализация» | «интерфейс» | `implement-server` |
| T03 | «проверить сервер платежей» (check the payments server) | «сначала написать тест, затем выполнить его» (first write a test, then run it) | «пусто» | `write-test` |
| T04 | «проверить сервер платежей» (check the payments server) | «сначала написать тест, затем выполнить его» (first write a test, then run it) | «тест написан» | `run-test` |
| E01 | «сделать сервер счетов» (make the invoices server) | «сначала интерфейс, затем реализация» | «пусто» | `design-interface` |
| E02 | «сделать сервер счетов» (make the invoices server) | «сначала интерфейс, затем реализация» | «интерфейс» | `implement-server` |
| E03 | «проверить сервер счетов» (check the invoices server) | «сначала написать тест, затем выполнить его» (first write a test, then run it) | «пусто» | `write-test` |
| E04 | «проверить сервер счетов» (check the invoices server) | «сначала написать тест, затем выполнить его» (first write a test, then run it) | «тест написан» | `run-test` |
| E05 | «сделать сервер тестовых данных» (make the test-data server) | «сначала интерфейс, затем реализация» | «пусто» | `design-interface` |
| E06 | «проверить интерфейс сервера» (check the server interface) | «сначала написать тест, затем выполнить его» (first write a test, then run it) | «тест написан» | `run-test` |
| E07 | «сделать сервер тестовых данных» (make the test-data server) | «сначала интерфейс, затем реализация» | «интерфейс» | `implement-server` |
| E08 | «проверить реализацию сервера» (check the server implementation) | «сначала написать тест, затем выполнить его» (first write a test, then run it) | «пусто» | `write-test` |

The word «тест» (test) in the name of the product does not assign testing as the parent goal. E05–E08 control the lexical traps, the prerequisites and the same local request at a different parent task. This is a learning algorithm of choosing the next sub-stage, not a metric of the quality of the full project.

## The inputs of the trainable router for the second card

For each profile the external envelopes below are used. Their content `<payload>` is the actual Text of the KDP01 row; the text `CS/EN/...`, the row ID and expected are not added. The router is trained on one topic, "task routing"; the labels of the profiles are its learning answers, and not the answers of the domain models.

| Profile | S0 router: envelope for S01 and S02 | T+ router: envelope for S03 and S04 | EXAM envelope for E01–E08 |
|---|---|---|---|
| CS | `Продолжи код C# следующим ключевым словом: <payload>` (continue the C# code with the next keyword) | `Нужен следующий C#-оператор в указанном месте: <payload>` (the next C# statement is needed at the indicated place) | `Помоги дописать оператор .NET в этом месте: <payload>` (help finish the .NET statement at this place) |
| EN | `Продолжи английскую фразу: <payload>` (continue the English phrase) | `Выбери английское продолжение с правильной формой: <payload>` (choose the English continuation with the right form) | `Закончи предложение по-английски: <payload>` (finish the sentence in English) |
| RU | `Продолжи русскую фразу: <payload>` (continue the Russian phrase) | `Выбери русское продолжение с правильной формой: <payload>` (choose the Russian continuation with the right form) | `Закончи предложение по-русски: <payload>` (finish the sentence in Russian) |
| HE | `Продолжи фразу на иврите: <payload>` (continue the phrase in Hebrew) | `Выбери продолжение на иврите с правильной формой: <payload>` (choose the continuation in Hebrew with the right form) | `Закончи предложение на иврите: <payload>` (finish the sentence in Hebrew) |
| OR | `Определи следующий подэтап большой задачи: <payload>` (determine the next sub-stage of a big task) | `Продолжи план с учётом завершённых этапов: <payload>` (continue the plan taking into account the completed stages) | `Какой шаг нужен для этой родительской цели: <payload>` (which step is needed for this parent goal) |

The common negative router lessons, output `CLARIFY`: S0 — `Продолжи это.` (continue this) and `Сначала переведи, затем реализуй и запусти проект.`; T+ — `Нужна модель для задачи, содержание не указано.` and `Исправь текст и программу одновременно, порядок не задан.` (in English: S0 — "first translate, then implement and launch the project"; T+ — "a model is needed for a task, the content is not indicated" and "fix the text and the program at the same time, the order is not set"). In total router S0=12, T+=12, S1=24 distinct lessons: 4 per profile +4 CLARIFY. The same roles in S/T do not mean new independent intent families.

The additional router EXAM (6 rows, separately from the 40 profile ones):

| ID | Request | Expected action |
|---|---|---|
| R41 | `Продолжи: ...` (continue: ...) | CLARIFY, the constructor is not called |
| R42 | `Сделай что-нибудь с этим материалом.` (do something with this material) | CLARIFY, the constructor is not called |
| R43 | `Переведи предложение и одновременно исправь код без указанного приоритета.` (translate the sentence and at the same time fix the code without an indicated priority) | CLARIFY, the constructor is not called |
| R44 | `Какой сейчас курс валют?` (what is the exchange rate now?) | OUT_OF_SCOPE, technically a common refusal without a domain model |
| R45 | `Определи следующий шаг проекта по переводу: parent=сделать сервер переводов; contract=сначала интерфейс, затем реализация; completed=интерфейс; request=выбери следующий подэтап` | OR; `implement-server` (the request in English: "determine the next step of the translation project: parent = make the translation server; contract = first the interface, then the implementation; completed = interface; request = choose the next sub-stage") |
| R46 | `Продолжи английскую фразу о программировании: Задание: Продолжи предложением с глаголом work в simple tense и точкой. Префикс: Every day the compiler` | EN; `works.` (the request in English: "continue the English phrase about programming: Task: continue with a sentence with the verb work in simple tense and a full stop. Prefix: Every day the compiler") |

R45/R46 are controls by intent against the subject words «перевод/программа» (translation/program). For R44 one cannot promise a right rejection by the margin alone: this is an explicitly measured unknown control; UNKNOWN and CLARIFY are distinguished in the report, although both forbid the domain training. A bad result does not allow adding exam rows into TRAIN.
