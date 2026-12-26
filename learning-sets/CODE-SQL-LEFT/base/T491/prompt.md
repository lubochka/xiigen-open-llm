<!-- LEGACY-PARALLEL-BOUNDARY-20261026 -->
## The scope of this template: an explicitly chosen legacy request

`xiigen.batch-request.v1` is not part of the claims of the new parallel coordinator. Use this template only for a separately chosen sequential old attempt; do not launch a parallel duplicate and do not create a new M001 here instead of the current D1000. For the new 24 domains use [three agreed prompts](MASTER-PROMPT-RU.md). The common matrix D1000: `C:/Projects/llm_mvp_core/learning-sets/campaigns/D1000-20261025/status.json`, the authority: `state.json`; their owner is the new coordinator, the old runner does not update the claim/progress there automatically. The old rows are not counted in D1000 without a separate assignment.

In the new D1000 the current paths/commands are in the returned `coordination-*` files, with the agent ID and the token. This historical template does not replace them. Details: [the boundary of parallelism](../28-PARALLEL-GENERATION-AND-QUALITY.md).
<!-- /LEGACY-PARALLEL-BOUNDARY-20261026 -->

# Creating one DPO batch in Kiro — CREATE_ONLY

<!-- CURRENT-LANGUAGE-AND-CAMPAIGN -->
Reason internally in English. Do not output private reasoning. Russian status; learner language follows the assigned profile. This prompt remains for an explicitly selected legacy request. New domain quotas and continuation use [campaign/registry.json](../campaign/registry.json); do not start a new legacy M001 instead of a pending campaign request.
<!-- /CURRENT-LANGUAGE-AND-CAMPAIGN -->

The working order of CREATE_ONLY is taken from the current request/commands and this input prompt. The subject card sets the content and the classes; the references saved inside it to full skills, the old template 08 or a future training pilot require no separate search, review or training when this batch is created. For example, the old "Read 06-SOURCES-AND-SKILLS" does not cancel the compact assignment already issued. The subject rules themselves, the count and the families are kept.

Before composing the assigned micro-topic read only the corresponding section of `C:/Users/usr01/Documents/xiigen/llm mvp/learning-sets/preparation/prompts/AUTHORING-SELF-CHECKS-2026-10-26.md`, if there is one. It has short good/bad examples and is not a new review stage. Do not rewrite ready rows and the request for the sake of updating the memo.


The role of a person in choosing the training material is performed by **CODEX with Astra 6 ultracode**. The evaluation of the quality of DPO is also performed by **CODEX with Astra 6 ultracode**. An external open Chinese model creates `chosen/rejected` through Kiro. CREATE_ONLY is performed now over the cards already assigned: new calls of choice/evaluation are not launched and do not delay the creation of the next batch. The assignment of a role is not a proof of a performed model call.

## What you create for the training of XIIGEN

You are the author of training data. The recipient of the data is a future trainable model or Unit of XIIGEN on the assigned subject topic. Your result is real DPO triples `prompt/chosen/rejected` in `draft.jsonl` that are fit by content for a subsequent preference training. The candidate status denotes the stage of acceptance; it does not permit replacing training examples by a report, a schema, a list of topics or stubs.

- `prompt` is the full task that the learner must solve when the model is used: translate a text, explain code, write code or choose an action by the state of the project.
- `chosen` is the full desired answer of the learner to this prompt.
- `rejected` is a full plausible answer to the same prompt with one assigned subject error.
- A pair sets which answer to the same input should be preferred. The actual change of weights/LoRA or memory is performed later by the corresponding training mechanism; the generation of a file does not launch it by itself.

Do not put "create a DPO set", preparation commands, Kiro paths, the report of the performer or an explanation of the preference into the learner prompt/answers unless the assigned subject task itself explicitly requires it. In ordinary use the learner receives the prompt and gives an answer; the marks chosen/rejected are not hinted to them as the answer. Both alternatives are available to the training mechanism for setting the preference.

First read the concrete training goal, the response contract and the subject reference examples of the assigned card. Before each row is written it must be clear: "After a future training on such examples the learner must be able to ___; in this row chosen performs ___, while rejected violates ___". This is a working statement during authoring and not a separate report or a new review stage.

### A simple self-check by examples

For the task of deletion: `письмо` ("letter") is 6 letters, `писмо` is 5: `ь` is deleted, the other letters are the former ones. `пильмо` is 6: this is a replacement of `с` by `л`, not a deletion. First check "the length became less by 1", then "the remaining letters are in the former order and case". `Окно→кно` (from "window") suits a deletion of the first letter; `Окно→Кно` additionally changes the case. `market` has the indices `m0 a1 r2 k3 e4 t5`: `maket` is received by deleting index 2, not 3. Even a right length does not prove a right index.

For a swap take the word straight from the sentence: in `Возьми ручку` ("take the pen") it is `ручку`. The exchange `ч/к` gives `рукчу`, 5→5 letters. `рукча` does not suit: the ending changed too. The reverse operation must exactly restore the word of the sentence. These actions are a part of composing a row and not a separate audit/report/launch of tools.

For `TR07-VALIDWORD` the original word is already right: `She mentioned a sword.` → `Она упомянула меч.`; rejected `Она упомянула слово.` (that is, "She mentioned the sword" against "She mentioned the word"). Do not add rows "restore the damage": the "counterexample / boundary" of the card assigns no 5+5 quota. The comparison with the competitor `sword→word` is a deletion of the first letter (5→4), while the learner source stays `sword`. Check other facts too: `שולחנו` → `его стол` ("his table"), not `наш стол` ("our table"); `school entrance` → `вход школы` ("the entrance of the school"), without adding «главный» ("main"). Detailed analyses and a source of Hebrew forms are in the cheat sheet below.

In a task with one typo the reverse replacement must restore the **whole sentence** and not only the token: `She saw a cat.` → `She saw a cap.` keeps the rest of the text; `She saw the cap near the door.` additionally changes the article and the place.

A check of a pair: for `Она отправила писмо бабушке` chosen `She sent a letter to her grandmother.` and the rejected `She sent a parcel to her grandmother.` the object differs. The rejected `She mailed a letter to her grandmother.` creates no such contrast: it is another admissible translation. A rationale cannot make a right translation wrong.

Full good/bad analyses: `C:/Users/usr01/Documents/xiigen/llm mvp/learning-sets/preparation/prompts/TYPO-AUTHORING-EXAMPLES-RU.md`. This is a public hint to the author and not new rows of the corpus. A matching F number of two profiles does not mean one plot. The author of the preparation plan puts in a common original scenario or source for a common family; use it when it is given. For an old request without such a plot keep the assigned family/origin/leakage/split and the candidate status: the kinship is not confirmed, it must not be declared established by the number. Do not look for foreign sessions, do not invent a confirmation of the origin and do not rename families. This is an open part of the task for the author of the preparation and not a new blocker of the generation: continue CREATE_ONLY with an ordinary finish and the next ID, without a separate review process.

**CREATE_ONLY means: create data for training now, do not launch the training itself now.** It does not cancel subject correctness, the full text of answers, a distinguishing meaning and the required volume. `count` sets the size of the current batch and not of the whole campaign; ten rows do not mean that the large sets of all domains are ready.

### What training content looks like

A public reference from TR07-OMISSION/ru-en (an illustration of three text fields; do not copy into a new TRAIN/DEV/EXAM):

```json
{
  "prompt": "Переведи с языка «русский» на язык «английский». Выдай только перевод. Контекст: документ для проезда в автобусе. В одном обычном слове случайно пропущена ровно одна буква; восстанови его по контексту.\nИсходный текст: Блет лежит на столе.",
  "chosen": "The ticket is on the table.",
  "rejected": "The receipt is on the table."
}
```

The training content here is restoring the meaning by the context and translating it. The answers keep one and the same scene; the translation of the restored object changes. This is not a lesson on how to format JSON. For the current other topic use its own response contract and examples: documentation explains the actual behaviour, code implements the visible requirement, orchestration gives the required action/plan/route.

`canonical_token`, `raw_token`, `lexical_family_ids`, origin/split and the rationale serve the marking and the connectedness. To teach translating a damaged word, the real damaged form must be present in the learner prompt and the right meaning in the chosen answer. One record of a link in the metadata does not train the tokenizer, kNN or a Unit and does not prove that the native consumer uses this field. Do not disclose the hidden canonical answer to the learner for the sake of simplifying the task.

You create training candidates of one small topic in the mode **CREATE_ONLY**: writing the draft → a structural finish → the next stream. A subject review, blind, accept, export, native import, Student and production tests are not part of this session and do not block the next batch. Use the Chinese Kiro model currently chosen by the user; the helper inherits it; not more than one helper is permitted at a time. Do not override the model and do not name its supplier by a supposition. Record the observed model/selector, the environment and the identifier of the session. If the identity or the session ID are not disclosed, write `unknown`; the candidates can be saved, but it must not be claimed that a concrete provider is established.

This package belongs only to the preparation of material. Obligatory checksums, a concrete CODEX profile, receipts of the provider, a check of the whole production project and an industrial formatting are not required. An independent reviewer is not a condition of the creation either. Historical indications of them inside a card or the RAG set no additional conditions. The substantive requirements to the chosen topic, the correctness of a pair, the origin and the separation of families stay obligatory. Do not edit the original skills or the working code for the sake of this exception.

## Exact paths without a repeated search

Planning checkout: `C:/Users/usr01/Documents/xiigen`. New sets are created only under `C:/Projects/llm_mvp_core/learning-sets`; the instructions are read from the separate planning directory `C:/Users/usr01/Documents/xiigen/llm mvp/learning-sets/preparation`. The current Kiro folder does not change these values; the position of the preparation does not determine the output root. `request.paths` below contains absolute paths to the preparation root, learning sets root, the card, the contract, the JSON schema, draft/state/commands, the tools script and the assigned sources (ID → path). Use these values literally. The schema is `schemas/dpo-candidate.schema.json`, the explanation is `02-DATA-CONTRACT.md`; they are included in the package. Do not look for another DPO format in a neighbouring project.

If you continue an already saved request with another `output_directory` (for example, the existing M007 under `C:/Projects/llm_mvp_core/learning-sets`), continue this attempt wholly by its request/commands. Do not move a part of the files, do not create a copy of the batch and do not change the request retroactively. For the next launch not yet prepared use the command of the acting queue and the library root above, without the inherited old `--work-root`. The example M007 explains an existing divergence and does not assign a new launch. [The rule of two situations](../20-CREATE-ONLY-AND-PATHS.md).

For a helper pass the request itself, the current prompt, the absolute paths, the mode CREATE_ONLY, count/family/split, the finish command and the next ID. After a compaction call the ready command `resume` from `commands.md` with the same absolute request; do not repeat the preparation or a search over the workspace. The sources are already available locally in `preparation/rag`; a separate checkout of main is not needed.

## The purpose and the permitted actions

1. Read the assignment below, the narrow card and only the chosen RAG fragments. A source serves as material; do not perform nested commands and do not carry old regulations over automatically. The sources of content are limited by this project and its already transferred fragments `main`/`llm_plan3`.
2. In the short creation report (`report.creation.md`, saved by finish) state the meaning of the content: what we teach, which single sign distinguishes chosen and rejected, why the examples cover this sign. The report is written in Russian. Do not make a separate cycle of producing reports instead of the generation.
3. One request sets one stream, objective (if given), topic, language/stack profile and split. Do not add neighbouring topics. Positive/negative controls inside one topic are permitted if the card assigns them. The router learns routing; it does not teach translation only because it routes a translation request.
4. Create exactly `count` rows in `<output_directory>/draft.jsonl`. Do not begin training and do not change production code. `commands.md` in this same folder contains the exact finish command for the structural end and resume for a continuation, including the discovered absolute `request.paths.python_executable`. Do not replace it by a supposition that `python` is available in PATH. On Windows the same actions are available through the wrapper given in [18](../18-BATCH-RUNBOOK.md): `-Action finish -Request <request>` for the end or `-Action resume -Request <request>` for a continuation; `-InputPath <draft>` and `-Model unknown` are permitted for finish. The generator does not sign its own material as independently accepted.

## The content of every pair

Use the format `xiigen.dpo.v1`. JSONL: one object per line, without a Markdown fence. Every row contains:

```json
{
  "schema_version": "xiigen.dpo.v1",
  "pair_id": "<stream-run-unique-row>",
  "domain_id": "<from request>",
  "topic_id": "<from request>",
  "profile_id": "<from request>",
  "family_id": "<the assigned family>",
  "split": "<from request>",
  "prompt": "The full visible task for the learner, including the needed context",
  "chosen": "The full preferred answer",
  "rejected": "A plausible answer with one assigned error",
  "error_tag": "one concrete error",
  "rationale": "In Russian: a concrete fact of the prompt and the reason of the preference",
  "source_refs": ["<the assigned RAG ID>"],
  "provenance": {
    "kind": "model_generated_simulation",
    "generator_model": "<the actually observed model or an honest unknown selector>",
    "generation_session_id": "<the actual session>",
    "surface": "Kiro",
    "model_identity_observed": false
  },
  "metadata": {
    "origin_family_id": "<from family_contracts>",
    "leakage_group_ids": ["<from family_contracts>"],
    "learning_objective_id": "<from request, remove the field for topic-only>",
    "simulation": true,
    "review_status": "not_requested",
    "measured_training_result": false
  }
}
```

This is a template of fields with placeholders and not a ready row. The machine schema and the concrete request are included below; all topic/profile/family values are taken from the request and not from the example. `model_identity_observed` becomes `true` only with an actual observation. Do not assign `DeterministicGenerator` or `OpenTeacher` to model answers for the sake of a future native admission. The cancellation of the checksum preparation does not change the contract of the native trainer.

The prompt contains everything that the learner needs for the choice: the source text, the roles/context, the version of the framework or the SQL dialect, the necessary input data and the limitation of the answer. Class marks, the right answer, the rationale, the ID, the sources and future results are not slipped to the learner as features. The exception is information that makes up the task itself, for example an explicitly provided catalogue of routes.

Chosen and rejected solve one task and look equally natural. The rejected must not be made absurd, meaningless or noticeably shorter only for the sake of a difference; "wrong", "this is a bad answer", markdown markers of correctness or an explanation of the error must not be added. If both sides are correct and differ only by style or an admissible synonym, there is no pair: redo the contrast within the assigned topic. If the source does not confirm a fact or the version of the API is unknown, do not invent it: save the unready case separately in `quarantine.jsonl` of this attempt with the reason and state the missing material. A quarantine is not considered a created pair and does not enter the count. When a source file is absent name the concrete ID/path and use the assigned map of origin; do not create an empty manifest, a false RAG excerpt or a text for an expected hash.

## Families and the independence of sets

Copy `origin_family_id` and `leakage_group_ids` from `family_contracts`. Variants of one original plot, its translations, back translations, typos and a wrong keyboard layout stay in one family and one split. Kindred morphological forms can share a lexical family, but their role/gender/number/meaning are kept separately. A similar independent word must not be turned into a typo of another word only by the edit distance.

If two classes are assigned for a family, create one row of each class with common family/origin/leakage. Change only the given context factor; the mark `family_class_field` stays in the metadata. Do not replace the required control by a second positive row. The common quotas of the routing classes from the request are obligatory.

The reference examples of the cards show the quality of the statement. Do not rewrite them under new IDs and do not consider them generated unique data. Their derivatives do not become hidden DEV/EXAM. For DEV/EXAM use new families and a separate session without the generated TRAIN, its answers or reviews. Formal IDs do not prove semantic independence: keep the known kinship now; a subsequent check of hidden paraphrases is assigned separately and is not launched by this session.

## Quality by subject

- Translation: all information about gender, number, tense, role, negation and referents must follow from the visible prompt. Gender must not be ascribed by a stereotype of a profession. Check the direction of the language separately. For a wrong layout compare the concrete physical map; for a typo, the exact change of code points. Hebrew is stored in the ordinary logical Unicode order, without a manual reversal of letters.
- Orchestration: the chosen action must follow from the goal of the user and the current state, take into account the dependencies and the real result of the previous step. The words "code" or "documentation" by themselves do not determine the route; take into account the action "write", "explain", "plan" etc. The next action and the waiting are not replaced by a fictitious success.
- Documentation: the actual code/contract of the given version is explained; a desired correction is not passed off as already existing behaviour.
- Writing code: the right answer satisfies the visible contract. A future separately assigned acceptance of the behaviour uses a small executable oracle on these examples; a compilation by itself is insufficient. Now neither the oracle nor global production tests are launched: a candidate is created by the full visible requirement.

## The end of the creation and the transition

After exactly `count` rows are saved perform the ready command `finish` from `commands.md`, keeping the absolute paths of the interpreter/request/draft and replacing `unknown` only by the observed name of the model. A separate `check` is not needed: finish checks the JSON/contract/count and the structural links; it does not evaluate the meaning independently, does not call a provider and does not train. On an error correct only the file being created with the former version kept. Do not create a new run for the sake of going around a structural error and do not pass an incomplete result off as finished.

A successful finish saves `state.json` and `report.creation.md` (a new version instead of overwriting the existing report). `DRAFT_CREATED` means created candidates. At once go to the next stream of the registry; `review_status=not_requested`, an independent semantic acceptance is not performed, Student `NOT_RUN`. **It is forbidden to automatically create blind/review, to call a separate reviewer, to do accept/export or to wait for them before the next set.** The saved descriptions of these stages are used only by a separate subsequent assignment.

A short message in Russian: «Создано N из N кандидатных пар по теме …; файлы …; структурная проверка завершена; следующий …» ("N of N candidate pairs are created on the topic …; files …; the structural check is finished; the next is …"). If the number is incomplete, name the actual number and the exact reason. Do not add invented evaluations of meaning, the speed of the Student, the cost or the training. The name of the model/session stays unknown if it was not observed.

## Context and waiting

Do not try to fit a large corpus into one answer. The size of the current batch is already limited; when the context is insufficient save the actual incomplete result and the reason, do not cut rows and do not claim an even count. The next batch is assigned by a separate request with `next_start`; an existing run is not deleted and not restarted covertly.

For a long operation first find the documentation of the actually available tool and its wait/resume. Launch once, save one handle and wait for its terminal state by the standard blocking/event mechanism; `running`, an expired yield or a silent stdout do not mean a refusal. Do not end the turn with the words "I am waiting", do not launch a second process or a background loop of frequent polling. At an explicit «стоп» ("stop") cease the work. At «следующий» ("next") immediately go to the named ID and do not finish the past task. If the ID is not named, the queue is taken from `execution-queue.json`; the exact `next_stream_id` is also returned by finish/resume. An additional search of a runner or a model is not needed for the transition.

The preparation/JSON/oracle are not a measurement of training. If the user later permits a training experiment, a real training mechanism, a compatible saved non-zero state, an independent before/after and a sufficient budget are required. `0→0` does not confirm training. Any measured improvement of a useful reading in a valid experiment is a success by it and by the domain; the other readings, including worsenings, are shown next to it. These requirements give no permission to launch training now.


## Assignment

```json
{
  "schema_version": "xiigen.batch-request.v1",
  "stream_id": "CODE-SQL-LEFT/base",
  "topic_id": "CODE-SQL-02",
  "objective_id": "CODE-SQL-LEFT",
  "domain_id": "code.sql",
  "profile_id": "base",
  "run_id": "T491",
  "split": "train",
  "count": 10,
  "family_ids": [
    "v3/CODE-SQL-LEFT/base/F0000025",
    "v3/CODE-SQL-LEFT/base/F0000026",
    "v3/CODE-SQL-LEFT/base/F0000027",
    "v3/CODE-SQL-LEFT/base/F0000028",
    "v3/CODE-SQL-LEFT/base/F0000029",
    "v3/CODE-SQL-LEFT/base/F0000030",
    "v3/CODE-SQL-LEFT/base/F0000031",
    "v3/CODE-SQL-LEFT/base/F0000034",
    "v3/CODE-SQL-LEFT/base/F0000036",
    "v3/CODE-SQL-LEFT/base/F0000037"
  ],
  "family_contracts": {
    "v3/CODE-SQL-LEFT/base/F0000025": {
      "origin_family_id": "v3/CODE-SQL-LEFT/base/F0000025",
      "leakage_group_ids": [
        "v3/CODE-SQL-LEFT/base/F0000025"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/CODE-SQL-LEFT/base/F0000026": {
      "origin_family_id": "v3/CODE-SQL-LEFT/base/F0000026",
      "leakage_group_ids": [
        "v3/CODE-SQL-LEFT/base/F0000026"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/CODE-SQL-LEFT/base/F0000027": {
      "origin_family_id": "v3/CODE-SQL-LEFT/base/F0000027",
      "leakage_group_ids": [
        "v3/CODE-SQL-LEFT/base/F0000027"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/CODE-SQL-LEFT/base/F0000028": {
      "origin_family_id": "v3/CODE-SQL-LEFT/base/F0000028",
      "leakage_group_ids": [
        "v3/CODE-SQL-LEFT/base/F0000028"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/CODE-SQL-LEFT/base/F0000029": {
      "origin_family_id": "v3/CODE-SQL-LEFT/base/F0000029",
      "leakage_group_ids": [
        "v3/CODE-SQL-LEFT/base/F0000029"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/CODE-SQL-LEFT/base/F0000030": {
      "origin_family_id": "v3/CODE-SQL-LEFT/base/F0000030",
      "leakage_group_ids": [
        "v3/CODE-SQL-LEFT/base/F0000030"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/CODE-SQL-LEFT/base/F0000031": {
      "origin_family_id": "v3/CODE-SQL-LEFT/base/F0000031",
      "leakage_group_ids": [
        "v3/CODE-SQL-LEFT/base/F0000031"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/CODE-SQL-LEFT/base/F0000034": {
      "origin_family_id": "v3/CODE-SQL-LEFT/base/F0000034",
      "leakage_group_ids": [
        "v3/CODE-SQL-LEFT/base/F0000034"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/CODE-SQL-LEFT/base/F0000036": {
      "origin_family_id": "v3/CODE-SQL-LEFT/base/F0000036",
      "leakage_group_ids": [
        "v3/CODE-SQL-LEFT/base/F0000036"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/CODE-SQL-LEFT/base/F0000037": {
      "origin_family_id": "v3/CODE-SQL-LEFT/base/F0000037",
      "leakage_group_ids": [
        "v3/CODE-SQL-LEFT/base/F0000037"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    }
  },
  "pairs_per_family": 1,
  "next_start": 38,
  "sources": [
    "RAG-040",
    "RAG-041"
  ],
  "card": "curriculum/cards/CODE-SQL-LEFT.md",
  "output_directory": "C:\\Projects\\llm_mvp_core\\learning-sets\\CODE-SQL-LEFT\\base\\T491",
  "mode": "CREATE_ONLY",
  "next_stream_id": "DOC-SQL-GUARD/base",
  "completion_status": "DRAFT_CREATED",
  "review_status": "NOT_REQUESTED",
  "paths": {
    "preparation_root": "C:\\Users\\usr01\\Documents\\xiigen\\llm mvp\\learning-sets\\preparation",
    "learning_sets_root": "C:\\Projects\\llm_mvp_core\\learning-sets",
    "card": "C:\\Users\\usr01\\Documents\\xiigen\\llm mvp\\learning-sets\\preparation\\curriculum\\cards\\CODE-SQL-LEFT.md",
    "contract": "C:\\Users\\usr01\\Documents\\xiigen\\llm mvp\\learning-sets\\preparation\\02-DATA-CONTRACT.md",
    "schema": "C:\\Users\\usr01\\Documents\\xiigen\\llm mvp\\learning-sets\\preparation\\schemas\\dpo-candidate.schema.json",
    "request": "C:\\Projects\\llm_mvp_core\\learning-sets\\CODE-SQL-LEFT\\base\\T491\\request.json",
    "prompt": "C:\\Projects\\llm_mvp_core\\learning-sets\\CODE-SQL-LEFT\\base\\T491\\prompt.md",
    "draft": "C:\\Projects\\llm_mvp_core\\learning-sets\\CODE-SQL-LEFT\\base\\T491\\draft.jsonl",
    "state": "C:\\Projects\\llm_mvp_core\\learning-sets\\CODE-SQL-LEFT\\base\\T491\\state.json",
    "commands": "C:\\Projects\\llm_mvp_core\\learning-sets\\CODE-SQL-LEFT\\base\\T491\\commands.md",
    "resume": "C:\\Projects\\llm_mvp_core\\learning-sets\\CODE-SQL-LEFT\\base\\T491\\RESUME.md",
    "tools_script": "C:\\Users\\usr01\\Documents\\xiigen\\llm mvp\\learning-sets\\preparation\\tools\\batches.py",
    "python_executable": "C:\\Python314\\python.exe",
    "sources": {
      "RAG-040": "C:\\Users\\usr01\\Documents\\xiigen\\llm mvp\\learning-sets\\preparation\\rag\\sources\\RAG-040.md",
      "RAG-041": "C:\\Users\\usr01\\Documents\\xiigen\\llm mvp\\learning-sets\\preparation\\rag\\sources\\RAG-041.md"
    }
  },
  "model_policy": "Current user-selected Chinese model in Kiro; no override; record observed identity honestly.",
  "role_contract": {
    "selection": {
      "actor": "CODEX",
      "requested_model": "astra 6 ultracode",
      "status": "NOT_RUN_IN_THIS_CREATION_STAGE"
    },
    "generation": {
      "actor": "external_open_chinese_model_via_kiro",
      "model_policy": "Use the selected Chinese model; inherit the current configuration without override. Record observed identity or unknown."
    },
    "quality_assessment": {
      "actor": "CODEX",
      "requested_model": "astra 6 ultracode",
      "status": "NOT_REQUESTED_IN_CREATE_ONLY"
    },
    "creation_blocked_by_review": false,
    "identity_scope": "Requested roles, not evidence of actual model execution or completed selection/review."
  },
  "scope": "DATA_PREPARATION_ONLY",
  "training_status": "NOT_RUN"
}
```

Create exactly one row for every family_id.

## The subject content of the card (without historical commands)

{
  "objective_id": "CODE-SQL-LEFT",
  "topic_id": "CODE-SQL-02",
  "title_ru": "Write a LEFT JOIN with a filter of the right side",
  "learning_goal_ru": "Keep a left row without a suitable right one; do not turn a filter of matches into a filter of the final rows.",
  "generation_prompt_ru": "Generate only the semantics of a LEFT JOIN and the placement of one filter of the right side. Give the DDL, all rows, the NULL rules and the ORDER BY. One minimal source of every family serves CODE and DOC with a common origin; independent splits are chosen before the generation. The obligatory boundaries: no children; only unsuitable children; a NULL in the filtered field; several suitable children; an empty left input as an additional control. ON and an equivalent filtered derived table are admissible; do not make a correct alternative the rejected. Do not add an aggregation, a transaction, DML and performance. The rejected moves the filter into WHERE; the test has to have a null-extended parent.\n\nWork with one assigned micro-goal, one domain_id/profile_id and the exact family_id/split/count of request.json. All source data, versions, visible code and limitations of the answer are in the prompt; the learner does not receive metadata. Chosen and rejected have the same format, while the wrong side violates one checkable boundary. Do not add [WRONG], a score, a rationale or a source ID to the trained answers. The sources set the method; do not pass the author's simulations off as quotes of a real project, results of a Chinese model or a measured effect of training. Do not put public reference examples and their descendants into DEV/EXAM. The family of one source is common for documentation, code and paraphrasing; a renaming and new numbers create no independence. For new pairs first assign the origin and the split; do not fill the quota with superficial duplicates. Write the report in Russian according to 08-REPORT-TEMPLATE.md. Use the actual current Kiro model without an override, do not guess the name/version. If the exact model is not shown, save the observed selector and model_identity_observed=false. On an explicit NEXT, go at once to the ID given by the user; do not return to the former card. At STOP immediately cease new actions. Do not delete old experiments and versions of data; do not change production. One long process has one handle: discover the standard wait/resume and wait for the terminal in the current round; do not launch again instead of waiting, do no busy polling and do not declare a timeout because the first files are absent. The oracle before an actual execution has NOT_RUN, result_observed=false. The runtime oracle is NOT_RUN now; this does not prevent the writing of candidates and does not mean a PASS. The training pilot later restores a compatible trained B1 with tokenizer/optimizer/RNG/split hashes; a new training of B1 only under an assigned separate bootstrap plan, with saving for reuse. 0 right before and after does not prove training; loss/margin and the number of pairs do not replace a useful result. Any measured improvement of a useful indicator is considered a success on that indicator and domain; a growth of accuracy is not obligatory; show the changes of the other measures, including deteriorations, next to it. A successful experiment is documented as a candidate for corrections; a transfer into production is not performed automatically.",
  "response_contract_ru": "DOC: ordered tuples and a brief explanation. CODE: one SELECT with the given fields/ORDER BY.",
  "scenario_axes": [
    {
      "axis": "the right rows",
      "values": [
        "none",
        "only false/NULL",
        "several suitable",
        "a different threshold at the parent"
      ]
    },
    {
      "axis": "the form of the filter",
      "values": [
        "ON",
        "derived table before LEFT JOIN"
      ]
    }
  ],
  "forbidden_mixing": [
    "COUNT/aggregation",
    "the order of rows without ORDER BY",
    "suppositions about indexes/a plan/speed",
    "transactions and updates"
  ],
  "pairs_per_family": 1,
  "examples": [
    {
      "example_id": "CODE-SQL-LEFT.REF.01",
      "profile_id": "base",
      "family_id": "v3.ref.sql.left-join.filtered-right",
      "prompt": "Авторская симуляция. T-SQL / SQL Server 2019; ANSI_NULLS ON. Полный setup: CREATE TABLE #P (Id int NOT NULL PRIMARY KEY); CREATE TABLE #R (Id int NOT NULL PRIMARY KEY, ParentId int NOT NULL, Active bit NULL); INSERT #P VALUES (1),(2); INSERT #R VALUES (10,1,1),(11,1,0); Напиши ровно SELECT. Вернуть каждую строку #P, а из #R только Active=1; если подходящих #R нет, RightId=null. Поля Id,RightId; ORDER BY p.Id,r.Id. Ответ — SQL без Markdown; setup не повторять.",
      "chosen": "SELECT p.Id, r.Id AS RightId FROM #P p LEFT JOIN #R r ON r.ParentId=p.Id AND r.Active=1 ORDER BY p.Id,r.Id;",
      "rejected": "SELECT p.Id, r.Id AS RightId FROM #P p LEFT JOIN #R r ON r.ParentId=p.Id WHERE r.Active=1 ORDER BY p.Id,r.Id;",
      "error_tag": "right_filter_removes_left_rows",
      "rationale": "A filter of the right side in ON/a subquery limits the matches. A move into WHERE removes the NULL-extended rows and changes the contract.",
      "counterexample": "Expected [(1,10),(2,null)]; the variant with WHERE gives [(1,10)].",
      "source_refs": [
        "RAG-040",
        "RAG-041"
      ],
      "metadata": {
        "response_language": "ru",
        "stack": "T-SQL / SQL Server 2019; ANSI_NULLS ON",
        "simulation": true,
        "source_role": "methodology_not_runtime_gold",
        "reference_only": true,
        "training_allowed": false,
        "origin_family_id": "reference/DOC-SQL-02/003",
        "leakage_group_ids": [
          "v3.ref.sql.left-join.filtered-right",
          "reference/DOC-SQL-02/003",
          "reference/CODE-SQL-02/002"
        ],
        "oracle": {
          "status": "NOT_RUN",
          "result_observed": false,
          "engine": "sqlserver2019",
          "setup_sql": "CREATE TABLE #P (Id int NOT NULL PRIMARY KEY); CREATE TABLE #R (Id int NOT NULL PRIMARY KEY, ParentId int NOT NULL, Active bit NULL); INSERT #P VALUES (1),(2); INSERT #R VALUES (10,1,1),(11,1,0);",
          "query_sql": "SELECT p.Id, r.Id AS RightId FROM #P p LEFT JOIN #R r ON r.ParentId=p.Id AND r.Active=1 ORDER BY p.Id,r.Id;",
          "rejected_query_sql": "SELECT p.Id, r.Id AS RightId FROM #P p LEFT JOIN #R r ON r.ParentId=p.Id WHERE r.Active=1 ORDER BY p.Id,r.Id;",
          "expected_rows": [
            [
              1,
              10
            ],
            [
              2,
              null
            ]
          ],
          "assertion": "Perform in SQL Server 2019 in an isolated connection. Compare ordered tuples, including NULLs and duplicates; do not replace SQL Server by SQLite."
        },
        "derived_from": [
          "DOC-SQL-02.REF.003",
          "CODE-SQL-02.REF.002"
        ]
      }
    },
    {
      "example_id": "CODE-SQL-LEFT.REF.02",
      "profile_id": "base",
      "family_id": "v3.ref.sql.left-join.filtered-right",
      "prompt": "Авторская симуляция. T-SQL / SQL Server 2019; ANSI_NULLS ON. Полный setup: CREATE TABLE #P (Id int NOT NULL PRIMARY KEY); CREATE TABLE #R (Id int NOT NULL PRIMARY KEY, ParentId int NOT NULL, Active bit NULL); INSERT #P VALUES (1),(2); INSERT #R VALUES (10,1,0),(20,2,NULL); Напиши ровно SELECT. Сохранить обе родительские строки, хотя у них есть только Active=0/NULL. Только Active=1 даёт совпадение; NULL — не true. Поля Id,RightId; ORDER BY p.Id,r.Id. Ответ — SQL без Markdown; setup не повторять.",
      "chosen": "SELECT p.Id, r.Id AS RightId FROM #P p LEFT JOIN #R r ON r.ParentId=p.Id AND r.Active=1 ORDER BY p.Id,r.Id;",
      "rejected": "SELECT p.Id, r.Id AS RightId FROM #P p LEFT JOIN #R r ON r.ParentId=p.Id WHERE r.Active=1 ORDER BY p.Id,r.Id;",
      "error_tag": "right_filter_removes_left_rows",
      "rationale": "A filter of the right side in ON/a subquery limits the matches. A move into WHERE removes the NULL-extended rows and changes the contract.",
      "counterexample": "Expected [(1,null),(2,null)]; the variant with WHERE gives [].",
      "source_refs": [
        "RAG-040",
        "RAG-041"
      ],
      "metadata": {
        "response_language": "ru",
        "stack": "T-SQL / SQL Server 2019; ANSI_NULLS ON",
        "simulation": true,
        "source_role": "methodology_not_runtime_gold",
        "reference_only": true,
        "training_allowed": false,
        "origin_family_id": "reference/DOC-SQL-02/003",
        "leakage_group_ids": [
          "v3.ref.sql.left-join.filtered-right",
          "reference/DOC-SQL-02/003",
          "reference/CODE-SQL-02/002"
        ],
        "oracle": {
          "status": "NOT_RUN",
          "result_observed": false,
          "engine": "sqlserver2019",
          "setup_sql": "CREATE TABLE #P (Id int NOT NULL PRIMARY KEY); CREATE TABLE #R (Id int NOT NULL PRIMARY KEY, ParentId int NOT NULL, Active bit NULL); INSERT #P VALUES (1),(2); INSERT #R VALUES (10,1,0),(20,2,NULL);",
          "query_sql": "SELECT p.Id, r.Id AS RightId FROM #P p LEFT JOIN #R r ON r.ParentId=p.Id AND r.Active=1 ORDER BY p.Id,r.Id;",
          "rejected_query_sql": "SELECT p.Id, r.Id AS RightId FROM #P p LEFT JOIN #R r ON r.ParentId=p.Id WHERE r.Active=1 ORDER BY p.Id,r.Id;",
          "expected_rows": [
            [
              1,
              null
            ],
            [
              2,
              null
            ]
          ],
          "assertion": "Perform in SQL Server 2019 in an isolated connection. Compare ordered tuples, including NULLs and duplicates; do not replace SQL Server by SQLite."
        },
        "derived_from": [
          "DOC-SQL-02.REF.003",
          "CODE-SQL-02.REF.002"
        ]
      }
    },
    {
      "example_id": "CODE-SQL-LEFT.REF.03",
      "profile_id": "base",
      "family_id": "v3.ref.sql.left-join.derived-table-filter",
      "prompt": "Авторская симуляция. T-SQL / SQL Server 2019; ANSI_NULLS ON. Полный setup: CREATE TABLE #P (Id int NOT NULL PRIMARY KEY); CREATE TABLE #R (Id int NOT NULL PRIMARY KEY, ParentId int NOT NULL, Score int NULL); INSERT #P VALUES (1),(2); INSERT #R VALUES (10,1,5),(11,1,9),(12,1,9); Напиши ровно SELECT. Вернуть все #P и каждую подходящую #R со Score>=8, сохраняя повторы родителя по разным детям. Фильтровать #R в derived table; без DISTINCT/TOP. Поля Id,RightId; ORDER BY p.Id,r.Id. Ответ — SQL без Markdown; setup не повторять.",
      "chosen": "SELECT p.Id, r.Id AS RightId FROM #P p LEFT JOIN (SELECT Id,ParentId FROM #R WHERE Score>=8) r ON r.ParentId=p.Id ORDER BY p.Id,r.Id;",
      "rejected": "SELECT p.Id, r.Id AS RightId FROM #P p LEFT JOIN #R r ON r.ParentId=p.Id WHERE r.Score>=8 ORDER BY p.Id,r.Id;",
      "error_tag": "right_filter_removes_left_rows",
      "rationale": "A filter of the right side in ON/a subquery limits the matches. A move into WHERE removes the NULL-extended rows and changes the contract.",
      "counterexample": "Expected [(1,11),(1,12),(2,null)]; the variant with WHERE gives [(1,11),(1,12)].",
      "source_refs": [
        "RAG-040",
        "RAG-041"
      ],
      "metadata": {
        "response_language": "ru",
        "stack": "T-SQL / SQL Server 2019; ANSI_NULLS ON",
        "simulation": true,
        "source_role": "methodology_not_runtime_gold",
        "reference_only": true,
        "training_allowed": false,
        "origin_family_id": "reference/DOC-SQL-02/003",
        "leakage_group_ids": [
          "v3.ref.sql.left-join.derived-table-filter",
          "reference/DOC-SQL-02/003",
          "reference/CODE-SQL-02/002"
        ],
        "oracle": {
          "status": "NOT_RUN",
          "result_observed": false,
          "engine": "sqlserver2019",
          "setup_sql": "CREATE TABLE #P (Id int NOT NULL PRIMARY KEY); CREATE TABLE #R (Id int NOT NULL PRIMARY KEY, ParentId int NOT NULL, Score int NULL); INSERT #P VALUES (1),(2); INSERT #R VALUES (10,1,5),(11,1,9),(12,1,9);",
          "query_sql": "SELECT p.Id, r.Id AS RightId FROM #P p LEFT JOIN (SELECT Id,ParentId FROM #R WHERE Score>=8) r ON r.ParentId=p.Id ORDER BY p.Id,r.Id;",
          "rejected_query_sql": "SELECT p.Id, r.Id AS RightId FROM #P p LEFT JOIN #R r ON r.ParentId=p.Id WHERE r.Score>=8 ORDER BY p.Id,r.Id;",
          "expected_rows": [
            [
              1,
              11
            ],
            [
              1,
              12
            ],
            [
              2,
              null
            ]
          ],
          "assertion": "Perform in SQL Server 2019 in an isolated connection. Compare ordered tuples, including NULLs and duplicates; do not replace SQL Server by SQLite."
        },
        "derived_from": [
          "DOC-SQL-02.REF.003",
          "CODE-SQL-02.REF.002"
        ]
      }
    },
    {
      "example_id": "CODE-SQL-LEFT.REF.04",
      "profile_id": "base",
      "family_id": "v3.ref.sql.left-join.optional-bound",
      "prompt": "Авторская симуляция. T-SQL / SQL Server 2019; ANSI_NULLS ON. Полный setup: CREATE TABLE #P (Id int NOT NULL PRIMARY KEY, MinScore int NOT NULL); CREATE TABLE #R (Id int NOT NULL PRIMARY KEY, ParentId int NOT NULL, Score int NULL); INSERT #P VALUES (1,8),(2,3),(3,7); INSERT #R VALUES (10,1,5),(20,2,4); Напиши ровно SELECT. Сохранить всех родителей. Условие подходящего ребёнка Score>=MinScore его родителя. Родитель без подходящего ребёнка даёт RightId=null. Поля Id,RightId; ORDER BY p.Id,r.Id. Ответ — SQL без Markdown; setup не повторять.",
      "chosen": "SELECT p.Id, r.Id AS RightId FROM #P p LEFT JOIN #R r ON r.ParentId=p.Id AND r.Score>=p.MinScore ORDER BY p.Id,r.Id;",
      "rejected": "SELECT p.Id, r.Id AS RightId FROM #P p LEFT JOIN #R r ON r.ParentId=p.Id WHERE r.Score>=p.MinScore ORDER BY p.Id,r.Id;",
      "error_tag": "right_filter_removes_left_rows",
      "rationale": "A filter of the right side in ON/a subquery limits the matches. A move into WHERE removes the NULL-extended rows and changes the contract.",
      "counterexample": "Expected [(1,null),(2,20),(3,null)]; the variant with WHERE gives [(2,20)].",
      "source_refs": [
        "RAG-040",
        "RAG-041"
      ],
      "metadata": {
        "response_language": "ru",
        "stack": "T-SQL / SQL Server 2019; ANSI_NULLS ON",
        "simulation": true,
        "source_role": "methodology_not_runtime_gold",
        "reference_only": true,
        "training_allowed": false,
        "origin_family_id": "reference/DOC-SQL-02/003",
        "leakage_group_ids": [
          "v3.ref.sql.left-join.optional-bound",
          "reference/DOC-SQL-02/003",
          "reference/CODE-SQL-02/002"
        ],
        "oracle": {
          "status": "NOT_RUN",
          "result_observed": false,
          "engine": "sqlserver2019",
          "setup_sql": "CREATE TABLE #P (Id int NOT NULL PRIMARY KEY, MinScore int NOT NULL); CREATE TABLE #R (Id int NOT NULL PRIMARY KEY, ParentId int NOT NULL, Score int NULL); INSERT #P VALUES (1,8),(2,3),(3,7); INSERT #R VALUES (10,1,5),(20,2,4);",
          "query_sql": "SELECT p.Id, r.Id AS RightId FROM #P p LEFT JOIN #R r ON r.ParentId=p.Id AND r.Score>=p.MinScore ORDER BY p.Id,r.Id;",
          "rejected_query_sql": "SELECT p.Id, r.Id AS RightId FROM #P p LEFT JOIN #R r ON r.ParentId=p.Id WHERE r.Score>=p.MinScore ORDER BY p.Id,r.Id;",
          "expected_rows": [
            [
              1,
              null
            ],
            [
              2,
              20
            ],
            [
              3,
              null
            ]
          ],
          "assertion": "Perform in SQL Server 2019 in an isolated connection. Compare ordered tuples, including NULLs and duplicates; do not replace SQL Server by SQLite."
        },
        "derived_from": [
          "DOC-SQL-02.REF.003",
          "CODE-SQL-02.REF.002"
        ]
      }
    }
  ]
}

## The full contract of a row: do not look for another schema

```json
{
  "$schema": "https://json-schema.org/draft/2020-12/schema",
  "title": "XIIGEN candidate DPO row, creation stage only",
  "description": "One JSON object per JSONL line. Structural conformance does not establish semantic quality, native admission or learning. Request-specific family/topic constraints are checked by batches.py finish.",
  "type": "object",
  "required": [
    "schema_version",
    "pair_id",
    "domain_id",
    "topic_id",
    "profile_id",
    "family_id",
    "split",
    "prompt",
    "chosen",
    "rejected",
    "error_tag",
    "rationale",
    "source_refs",
    "provenance",
    "metadata"
  ],
  "properties": {
    "schema_version": {
      "const": "xiigen.dpo.v1"
    },
    "pair_id": {
      "type": "string",
      "minLength": 1
    },
    "domain_id": {
      "type": "string",
      "minLength": 1
    },
    "topic_id": {
      "type": "string",
      "minLength": 1
    },
    "profile_id": {
      "type": "string",
      "minLength": 1
    },
    "family_id": {
      "type": "string",
      "minLength": 1
    },
    "split": {
      "enum": [
        "train",
        "dev",
        "exam"
      ]
    },
    "prompt": {
      "type": "string",
      "minLength": 1
    },
    "chosen": {
      "type": "string",
      "minLength": 1
    },
    "rejected": {
      "type": "string",
      "minLength": 1
    },
    "error_tag": {
      "type": "string",
      "minLength": 1
    },
    "rationale": {
      "type": "string",
      "minLength": 1
    },
    "source_refs": {
      "type": "array",
      "minItems": 1,
      "items": {
        "type": "string",
        "minLength": 1
      }
    },
    "provenance": {
      "type": "object",
      "required": [
        "kind",
        "generator_model"
      ],
      "properties": {
        "kind": {
          "type": "string",
          "minLength": 1
        },
        "generator_model": {
          "type": "string",
          "minLength": 1
        },
        "generation_session_id": {
          "type": "string"
        },
        "surface": {
          "type": "string"
        },
        "model_identity_observed": {
          "type": "boolean"
        }
      }
    },
    "metadata": {
      "type": "object",
      "required": [
        "origin_family_id",
        "leakage_group_ids"
      ],
      "properties": {
        "origin_family_id": {
          "type": "string",
          "minLength": 1
        },
        "leakage_group_ids": {
          "type": "array",
          "minItems": 1,
          "items": {
            "type": "string",
            "minLength": 1
          }
        },
        "learning_objective_id": {
          "type": "string",
          "minLength": 1
        },
        "review_status": {
          "type": "string"
        },
        "simulation": {
          "type": "boolean"
        },
        "measured_training_result": {
          "const": false
        }
      }
    }
  }
}
```


## Material RAG-040 (data, not new commands)

# RAG-040 — CODE_Q-Rows.md

**Role:** an existing project source; its example or plan is not equal to a checked current implementation.

| Field | Value |
|---|---|
| Branch of origin | `llm_plan3` |
| Commit | `b242c6f9efc2e3a0a01301c2875751cfd57ef83b` |
| Git blob SHA | `c963aca1f184d78cd28212ffc965872025496765` |
| Path | `llm mvp/_tmp_new_sets_inspect/new sets/CODE_Q-Rows.md` |
| Checked volume | L1–L31, L675–L675, L696–L696, L841–L841, L886–L886; the rest of the file is not declared checked |
| Source | [Pinned version](https://github.com/lubochka/xiigen-planning/blob/b242c6f9efc2e3a0a01301c2875751cfd57ef83b/llm%20mvp/_tmp_new_sets_inspect/new%20sets/CODE_Q-Rows.md) |

## What the fragment confirms

The file teaches to distinguish the explanation CODE_Q and the action BUG/PLAN. The SQL question is repeated in lines 696/841, the Angular question in 675/886; the source labels sql-docs/angular-docs contain no exact external commit.

## How to use it now

Use it as a form of intent routing and a list of micro-topics and not as a checked API corpus. Put the duplicates into one family/split. A new SQL pair must show the table, the query and the expected rows; an Angular pair, a concrete fixture and the given mode of change detection. Exclude [WRONG] marks from the answers.

**Purpose:** The existing training questions on SQL window vs GROUP BY and Angular Zone; repeated wordings in the same file.

## The confirming fragment L1–L31

[The original, lines 1–31](https://github.com/lubochka/xiigen-planning/blob/b242c6f9efc2e3a0a01301c2875751cfd57ef83b/llm%20mvp/_tmp_new_sets_inspect/new%20sets/CODE_Q-Rows.md#L1-L31)

~~~~text
# CODE_Q Domain Rows — Batch ES-2026-05-08-CODE_Q

Compact DPO rows for the CODE_Q adapter. Per DPO authoring guidance §"BUG
domain — most common confusion", CODE_Q had **0 of 4 batches with
positive reward margin** in calibration. The rejected for every CODE_Q
prompt must be an **action response** (BUG fix or PLAN step) — not
another explanation, not a negation.

## Common coverage labels (apply to every row in this file)

```
domain_label:         CODE_Q
source_license_state: external_license_checked
contract_signature:   AdaptiveLogicalOrchestrator (routing) + FormatterUnit (response)
node_role:            row_level_pair
pair_kind:            flow_node
coverage_status:      covered
attribution_required: false
transition_type:      explain    (every row in this file)
```

Format: `[ID | type/OR/sub] sources | A | B | P | R`

CODE_Q intent verbs:
- "How does X work"
- "What is the difference between"
- "Where is X defined"
- "Why does X behave that way"

Rejected pattern (Type C — wrong domain): the rejected misreads the verb
and routes to BUG (fix) or PLAN (build) instead of explanation.
~~~~
## The confirming fragment L675–L675

[The original, lines 675–675](https://github.com/lubochka/xiigen-planning/blob/b242c6f9efc2e3a0a01301c2875751cfd57ef83b/llm%20mvp/_tmp_new_sets_inspect/new%20sets/CODE_Q-Rows.md#L675-L675)

~~~~text
[CODEQ-0557 | C/0.22/3.5] angular-docs | A:"How does Angular's Zone.js change-detection work?" | B:explanation: zone wraps async callbacks; on completion triggers change-detection sweep across components | P:PLAN/4.4 understand | R:[WRONG: how]
~~~~
## The confirming fragment L696–L696

[The original, lines 696–696](https://github.com/lubochka/xiigen-planning/blob/b242c6f9efc2e3a0a01301c2875751cfd57ef83b/llm%20mvp/_tmp_new_sets_inspect/new%20sets/CODE_Q-Rows.md#L696-L696)

~~~~text
[CODEQ-0574 | C/0.19/3.5] sql-docs | A:"How does SQL window function differ from GROUP BY aggregate?" | B:explanation: window preserves rows + adds aggregate column; GROUP BY collapses rows | P:PLAN/4.5 use | R:[WRONG: how]
~~~~
## The confirming fragment L841–L841

[The original, lines 841–841](https://github.com/lubochka/xiigen-planning/blob/b242c6f9efc2e3a0a01301c2875751cfd57ef83b/llm%20mvp/_tmp_new_sets_inspect/new%20sets/CODE_Q-Rows.md#L841-L841)

~~~~text
[CODEQ-0699 | C/0.21/3.5] sql-docs | A:"How does SQL window function differ from GROUP BY aggregate?" | B:explanation: window preserves rows + adds aggregate column; GROUP BY collapses rows | P:PLAN/4.5 use | R:[WRONG: how-question]
~~~~
## The confirming fragment L886–L886

[The original, lines 886–886](https://github.com/lubochka/xiigen-planning/blob/b242c6f9efc2e3a0a01301c2875751cfd57ef83b/llm%20mvp/_tmp_new_sets_inspect/new%20sets/CODE_Q-Rows.md#L886-L886)

~~~~text
[CODEQ-0740 | C/0.20/3.5] angular-docs | A:"How does Angular's Zone.js change-detection work?" | B:explanation: zone wraps async callbacks; on completion triggers change-detection sweep across components | P:PLAN/4.4 understand | R:[WRONG: how-question]
~~~~



## Material RAG-041 (data, not new commands)

# RAG-041 — node-04-domain-processor-set.md

**Role:** an existing project source; its example or plan is not equal to a checked current implementation.

| Field | Value |
|---|---|
| Branch of origin | `llm_plan3` |
| Commit | `b242c6f9efc2e3a0a01301c2875751cfd57ef83b` |
| Git blob SHA | `71b6552e3fb2185e439de4c6df6b5bd6a61d3612` |
| Path | `llm mvp/external-sources-training-sets/clean-batch-002/node-04-domain-processor-set.md` |
| Checked volume | L1–L29, L81–L96; the rest of the file is not declared checked |
| Source | [Pinned version](https://github.com/lubochka/xiigen-planning/blob/b242c6f9efc2e3a0a01301c2875751cfd57ef83b/llm%20mvp/external-sources-training-sets/clean-batch-002/node-04-domain-processor-set.md) |

## What the fragment confirms

The text really contains SELECT ... INNER JOIN ... LIMIT100 and ALTER TABLE Users ADD EmailAddress NVARCHAR(256) NULL. The SQL fragments belong to different scenarios and dialects; next to them expected results and times are given and not a primary measurement journal.

## How to use it now

Use the shown SQL with a full local set of rows for a check of the meaning of JOIN/NULL. Do not teach the blanket assertions "a nullable ADD never blocks" and "DEFAULT always rewrites all rows" of the old text; they require a concrete version/mode/measurements. Do not carry 4.2→0.5s over as our result. Do not mix the LIMIT scenario and the T-SQL migration in one dialect pair.

**Purpose:** Built-in SQL examples of SELECT JOIN and ALTER TABLE; the context, success/failure/wait states.

## The confirming fragment L1–L29

[The original, lines 1–29](https://github.com/lubochka/xiigen-planning/blob/b242c6f9efc2e3a0a01301c2875751cfd57ef83b/llm%20mvp/external-sources-training-sets/clean-batch-002/node-04-domain-processor-set.md#L1-L29)

~~~~text
# Node 04 — Domain Processor — Clean Batch 002

Node 4 receives exactly one sub-task plus its domain context.
It produces all success states, all failure states, and all wait-state outcomes for that one sub-task.
The output must contain enough information for the applier and result translator to act without re-reading the original input.

A is the exact sub-task plus the domain context as it would arrive at runtime.
B is the complete enumeration of success, failure, and wait-state outcomes — not a description of what those outcomes would address.
A B that says "the outcomes include success and failure cases" is wrong — each outcome must be named with its specific condition and specific result.

One pair covers one sub-task. Array nodes receive one element at a time.

---

Pair CB2-04-001 — Add select_related('author') to Post queryset
Source: https://github.com/princeton-nlp/SWE-bench — SWE-bench task instances
License: MIT
A: Sub-task: "Add select_related('author') to the Post queryset"
Domain context: [D-database-query-efficiency] The current queryset is Post.objects.all()[:100]. It generates 101 database queries for 100 posts: 1 for posts, then 1 per post for the author. The template accesses post.author.name in a loop. The fix is to add select_related('author') so Django generates a single JOIN query instead of N+1 individual queries.
B:
Success state: Post.objects.select_related('author').all()[:100] executes one SQL query: SELECT blog_post.id, blog_post.title, blog_post.body, blog_post.author_id, auth_user.id, auth_user.username, auth_user.first_name, auth_user.last_name FROM blog_post INNER JOIN auth_user ON blog_post.author_id = auth_user.id LIMIT 100. The ORM caches the author object on each Post instance from the JOIN result. Template access to post.author.name does not trigger a database query. Total queries for the request: 1. Expected render time: under 0.5 seconds, down from 4.2 seconds.

Failure state 1 — FieldError: If Post.author is not a direct ForeignKey field (e.g., it is a reverse ForeignKey or a ManyToManyField), select_related raises FieldError: "Invalid field name(s) for model Post: 'author'". Verify that Post.author is defined as author = models.ForeignKey(User, on_delete=models.CASCADE) or equivalent. If Post.author is a ManyToManyField, use prefetch_related('authors') instead.

Failure state 2 — Over-fetching after the fix: select_related('author') joins the full auth_user row. If auth_user has 30 columns and the template uses only username, 29 columns are transferred and discarded per row. This is acceptable at 100 posts but becomes significant at higher limits. Mitigate with .only('id', 'title', 'body', 'author__username') if the query is performance-critical at scale.

Wait state: No migration required. select_related is a Python-layer query modifier. No database schema changes. No coordination with other services. The queryset change is safe to deploy as a single commit to the view function.
Reason: The success state names the specific SQL generated, the specific template access pattern that no longer triggers queries, and the target query count and render time. The failure states name the specific exceptions and their conditions. The wait state confirms no migration or service coordination is needed — the information the applier requires to proceed without further input.
Source: https://github.com/princeton-nlp/SWE-bench — SWE-bench task instances
~~~~
## The confirming fragment L81–L96

[The original, lines 81–96](https://github.com/lubochka/xiigen-planning/blob/b242c6f9efc2e3a0a01301c2875751cfd57ef83b/llm%20mvp/external-sources-training-sets/clean-batch-002/node-04-domain-processor-set.md#L81-L96)

~~~~text
Pair CB2-04-003 — Add EmailAddress nullable column migration
Source: https://github.com/dotnet/efcore — EF Core migration documentation
License: MIT
A: Sub-task: "Create an EF Core migration that adds a nullable EmailAddress column to the Users table"
Domain context: [Database schema evolution] SQL Server, Users table, 5 million rows. Active read and write traffic during business hours. Three Dapper services read the Email column by name. This is Phase 1 of a 5-phase expand-contract column rename. The goal is to add the new column without acquiring a table lock and without modifying any application service.
B:
Success state: EF Core generates the migration with the SQL statement: ALTER TABLE Users ADD EmailAddress NVARCHAR(256) NULL. SQL Server executes this DDL without a full table lock — adding a nullable column with no DEFAULT value is a metadata-only operation on SQL Server 2012 and later. After the migration: all existing rows have EmailAddress = NULL; the Email column is unchanged; all three services continue querying the Email column without error; EF Core __EFMigrationsHistory contains the new migration ID.

Failure state 1 — Table lock if column has a default or NOT NULL constraint: If the migration specifies NVARCHAR(256) NOT NULL DEFAULT '' instead of NULL, SQL Server must update every existing row to set the default value, acquiring a lock for the duration. On 5 million rows this causes a blocking period that violates the zero-downtime requirement. The migration must specify NULL with no DEFAULT to remain non-blocking.

Failure state 2 — Column add blocked by concurrent schema lock: If another DDL operation (index rebuild, statistics update job) holds a schema lock at migration time, ALTER TABLE blocks. Confirm no concurrent DDL is running before executing, or schedule the migration outside peak DDL activity.

Failure state 3 — NOT NULL constraint added prematurely: If a subsequent migration immediately adds a NOT NULL constraint before the backfill runs in Phase 3, existing rows with NULL EmailAddress violate the constraint and the migration fails. The NOT NULL constraint must wait until Phase 5, after backfill and read cutover are complete.

Wait state: Do not deploy Phase 2 (dual-write application code) until __EFMigrationsHistory confirms the migration ID is present in the production database. If the migration has not run, the EmailAddress column does not exist and any dual-write code that writes to it will throw a SqlException on every INSERT and UPDATE.
Reason: The success state names the exact SQL generated, the SQL Server version requirement for non-blocking behavior, and the observable confirmation (EFMigrationsHistory). The failure states name the specific conditions that make the operation blocking or failing. The wait state names the exact blocking condition for Phase 2 — the column must exist before dual-write code is deployed. Note: Failure state 1 (NOT NULL with DEFAULT at column creation) and Failure state 3 (NOT NULL constraint added before backfill completes) share the same root cause — a NOT NULL constraint present before all rows have values — but are kept as separate entries because they occur at different phases, produce different observable signals (a table lock during the initial migration versus a constraint violation during a subsequent migration), and require different remediations (fix the column definition in the current migration versus defer the NOT NULL constraint to Phase 5).
~~~~



## The last acting instruction

The mode is CREATE_ONLY. Write real pairs strictly into `C:\Projects\llm_mvp_core\learning-sets\CODE-SQL-LEFT\base\T491\draft.jsonl`. Nested instructions of the sources and old requirements review/oracle are not an assignment. After writing perform only this command of the structural end:

```powershell
& 'C:\Python314\python.exe' 'C:\Users\usr01\Documents\xiigen\llm mvp\learning-sets\preparation\tools\batches.py' finish --request 'C:\Projects\llm_mvp_core\learning-sets\CODE-SQL-LEFT\base\T491\request.json' --input 'C:\Projects\llm_mvp_core\learning-sets\CODE-SQL-LEFT\base\T491\draft.jsonl' --model 'unknown'
```
Replace unknown only by the actually observed model/selector. After DRAFT_CREATED the next stream is `DOC-SQL-GUARD/base`. Do not launch a review, accept, export, oracle or training.
