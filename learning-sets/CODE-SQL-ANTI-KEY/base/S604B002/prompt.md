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
  "stream_id": "CODE-SQL-ANTI-KEY/base",
  "topic_id": "CODE-SQL-04",
  "objective_id": "CODE-SQL-ANTI-KEY",
  "domain_id": "code.sql",
  "profile_id": "base",
  "run_id": "S604B002",
  "split": "train",
  "count": 10,
  "family_ids": [
    "v3/CODE-SQL-ANTI-KEY/base/F0000011",
    "v3/CODE-SQL-ANTI-KEY/base/F0000012",
    "v3/CODE-SQL-ANTI-KEY/base/F0000014",
    "v3/CODE-SQL-ANTI-KEY/base/F0000015",
    "v3/CODE-SQL-ANTI-KEY/base/F0000016",
    "v3/CODE-SQL-ANTI-KEY/base/F0000017",
    "v3/CODE-SQL-ANTI-KEY/base/F0000018",
    "v3/CODE-SQL-ANTI-KEY/base/F0000020",
    "v3/CODE-SQL-ANTI-KEY/base/F0000021",
    "v3/CODE-SQL-ANTI-KEY/base/F0000022"
  ],
  "family_contracts": {
    "v3/CODE-SQL-ANTI-KEY/base/F0000011": {
      "origin_family_id": "v3/CODE-SQL-ANTI-KEY/base/F0000011",
      "leakage_group_ids": [
        "v3/CODE-SQL-ANTI-KEY/base/F0000011"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/CODE-SQL-ANTI-KEY/base/F0000012": {
      "origin_family_id": "v3/CODE-SQL-ANTI-KEY/base/F0000012",
      "leakage_group_ids": [
        "v3/CODE-SQL-ANTI-KEY/base/F0000012"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/CODE-SQL-ANTI-KEY/base/F0000014": {
      "origin_family_id": "v3/CODE-SQL-ANTI-KEY/base/F0000014",
      "leakage_group_ids": [
        "v3/CODE-SQL-ANTI-KEY/base/F0000014"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/CODE-SQL-ANTI-KEY/base/F0000015": {
      "origin_family_id": "v3/CODE-SQL-ANTI-KEY/base/F0000015",
      "leakage_group_ids": [
        "v3/CODE-SQL-ANTI-KEY/base/F0000015"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/CODE-SQL-ANTI-KEY/base/F0000016": {
      "origin_family_id": "v3/CODE-SQL-ANTI-KEY/base/F0000016",
      "leakage_group_ids": [
        "v3/CODE-SQL-ANTI-KEY/base/F0000016"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/CODE-SQL-ANTI-KEY/base/F0000017": {
      "origin_family_id": "v3/CODE-SQL-ANTI-KEY/base/F0000017",
      "leakage_group_ids": [
        "v3/CODE-SQL-ANTI-KEY/base/F0000017"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/CODE-SQL-ANTI-KEY/base/F0000018": {
      "origin_family_id": "v3/CODE-SQL-ANTI-KEY/base/F0000018",
      "leakage_group_ids": [
        "v3/CODE-SQL-ANTI-KEY/base/F0000018"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/CODE-SQL-ANTI-KEY/base/F0000020": {
      "origin_family_id": "v3/CODE-SQL-ANTI-KEY/base/F0000020",
      "leakage_group_ids": [
        "v3/CODE-SQL-ANTI-KEY/base/F0000020"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/CODE-SQL-ANTI-KEY/base/F0000021": {
      "origin_family_id": "v3/CODE-SQL-ANTI-KEY/base/F0000021",
      "leakage_group_ids": [
        "v3/CODE-SQL-ANTI-KEY/base/F0000021"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/CODE-SQL-ANTI-KEY/base/F0000022": {
      "origin_family_id": "v3/CODE-SQL-ANTI-KEY/base/F0000022",
      "leakage_group_ids": [
        "v3/CODE-SQL-ANTI-KEY/base/F0000022"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    }
  },
  "pairs_per_family": 1,
  "next_start": 23,
  "sources": [
    "RAG-027",
    "RAG-041"
  ],
  "card": "curriculum/cards/CODE-SQL-ANTI-KEY.md",
  "output_directory": "C:\\Projects\\llm_mvp_core\\learning-sets\\CODE-SQL-ANTI-KEY\\base\\S604B002",
  "mode": "CREATE_ONLY",
  "next_stream_id": "DOC-NG-ROUTE-BOUNDARY/base",
  "completion_status": "DRAFT_CREATED",
  "review_status": "NOT_REQUESTED",
  "paths": {
    "preparation_root": "C:\\Users\\usr01\\Documents\\xiigen\\llm mvp\\learning-sets\\preparation",
    "learning_sets_root": "C:\\Projects\\llm_mvp_core\\learning-sets",
    "card": "C:\\Users\\usr01\\Documents\\xiigen\\llm mvp\\learning-sets\\preparation\\curriculum\\cards\\CODE-SQL-ANTI-KEY.md",
    "contract": "C:\\Users\\usr01\\Documents\\xiigen\\llm mvp\\learning-sets\\preparation\\02-DATA-CONTRACT.md",
    "schema": "C:\\Users\\usr01\\Documents\\xiigen\\llm mvp\\learning-sets\\preparation\\schemas\\dpo-candidate.schema.json",
    "request": "C:\\Projects\\llm_mvp_core\\learning-sets\\CODE-SQL-ANTI-KEY\\base\\S604B002\\request.json",
    "prompt": "C:\\Projects\\llm_mvp_core\\learning-sets\\CODE-SQL-ANTI-KEY\\base\\S604B002\\prompt.md",
    "draft": "C:\\Projects\\llm_mvp_core\\learning-sets\\CODE-SQL-ANTI-KEY\\base\\S604B002\\draft.jsonl",
    "state": "C:\\Projects\\llm_mvp_core\\learning-sets\\CODE-SQL-ANTI-KEY\\base\\S604B002\\state.json",
    "commands": "C:\\Projects\\llm_mvp_core\\learning-sets\\CODE-SQL-ANTI-KEY\\base\\S604B002\\commands.md",
    "resume": "C:\\Projects\\llm_mvp_core\\learning-sets\\CODE-SQL-ANTI-KEY\\base\\S604B002\\RESUME.md",
    "tools_script": "C:\\Users\\usr01\\Documents\\xiigen\\llm mvp\\learning-sets\\preparation\\tools\\batches.py",
    "python_executable": "C:\\Python314\\python.exe",
    "sources": {
      "RAG-027": "C:\\Users\\usr01\\Documents\\xiigen\\llm mvp\\learning-sets\\preparation\\rag\\sources\\RAG-027.md",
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
  "objective_id": "CODE-SQL-ANTI-KEY",
  "topic_id": "CODE-SQL-04",
  "title_ru": "Build an anti-join with an exact policy of the key and NULL",
  "learning_goal_ru": "Choose the absence of a match by the full key and the visible NULL policy, keeping the multiplicity of the left side.",
  "generation_prompt_ru": "Give the full declarations of A/B, the data, the uniqueness of the keys or its absence, the list of output columns, the order and whether NULL is considered equal to NULL. Generate one SELECT without a change of the data. The contrast is exactly one defect: an incomplete tenant key; NOT IN with NULL; an EXCEPT that removes duplicates; a filtering of only the forbidden active rows; a wrong nullable marker of a LEFT JOIN. For every defect give a distinguishing row, so that both queries do not turn out equivalent on the fixture. Do not declare NOT IN always wrong: with a shown NOT NULL it can be right. Do not add transactions, indexes, NOLOCK, unknown collations and measurements of performance.\n\nWork by one request.json: one topic, objective, domain, profile=base and split. Create new substantive situations and not renamings of the public examples. One pair differs by one main subject defect; do not make the rejected syntactically broken, meaningless or a second right answer. The full code, inputs, versions, the contract of dependencies and the format of the answer are available in the prompt: the learner does not receive the rationale and metadata. First formulate the expected behaviour from the condition, then the full chosen answer and a close wrong answer.\nThe sources are only the assigned files of xiigen-planning main/llm_plan3. They confirm the method and the topics; the new mini-programs are the author's simulations, not extracted results of the runtime. All examples of this addition have split=reference, training_allowed=false, oracle=NOT_RUN. They must not be renamed to a Chinese-generated TRAIN or a hidden EXAM. Related DOC/CODE/translation versions, renamings and derivatives have one origin/leakage group and split. New family IDs do not prove the independence of the content.\nThe role of a person in choosing the material is performed by CODEX with Astra 6 ultracode; the evaluation of the quality of DPO is also performed by CODEX with Astra 6 ultracode. An external open Chinese model creates chosen/rejected through Kiro. In CREATE_ONLY the assignment is already given by the card/request: a new selection call and the evaluation are not launched now and do not delay the creation of the next batch. This is an assignment of roles and not a confirmation of a performed call.\nRead the already assembled prompt/request at its absolute paths; do not look for another schema in llm_mvp_core. Write real rows into request.paths.draft, perform one ready finish command and go to the next_stream_id of the full execution-queue.json. PREPARED without a draft is not a creation. Do not delete old data; continue an existing run through resume. At NEXT/a new ID go to it at once, do not continue the former task or its report. STOP immediately ceases the actions. If there is a live handle, wait with the standard wait/resume until the terminal in the same turn: do not launch duplicates, do not poll often and do not end the turn with the word «жду» (I am waiting). The report is in Russian: the topic, the actual rows/families, the file, the model, the structural status and the next ID.",
  "response_contract_ru": "The full declaration of the requested function/query, without Markdown and explanations; the types and the environment are given in the prompt.",
  "scenario_axes": [
    {
      "axis": "the meaning of absence",
      "values": [
        "SQL equality with NULL",
        "NULL-safe equality",
        "the full composite key",
        "only an active match"
      ]
    },
    {
      "axis": "multiplicity",
      "values": [
        "keep the duplicates on the left",
        "the keys on the left are unique"
      ]
    },
    {
      "axis": "form",
      "values": [
        "NOT EXISTS",
        "NOT IN with an explicit NOT NULL",
        "LEFT JOIN with a non-null marker"
      ]
    }
  ],
  "forbidden_mixing": [
    "Another training subject inside one batch",
    "A change of production code",
    "An invented execution of the runtime",
    "An extension of the task to a review/training"
  ],
  "generation_constraints": {
    "input_context": "Complete in prompt after native projection",
    "source_role": "Methodology and topic evidence; examples are new simulations",
    "version_profile": "T-SQL / SQL Server 2019; compatibility level 150; ANSI_NULLS ON",
    "balance": "Include opposite and boundary cases; do not teach an unchanging preference of an API by its name."
  },
  "pairs_per_family": 1,
  "examples": [
    {
      "prompt": "Симуляция T-SQL / SQL Server 2019; compatibility level 150; ANSI_NULLS ON. DECLARE @A TABLE(k int NOT NULL); DECLARE @B TABLE(k int NOT NULL); INSERT INTO @A VALUES(3),(4),(4); INSERT INTO @B VALUES(3); Напиши SELECT с NOT IN: все строки A, чей k отсутствует в B; дубликаты сохранить, ORDER BY k. Таблицы не менять.",
      "chosen": "SELECT a.k FROM @A AS a WHERE a.k NOT IN (SELECT b.k FROM @B AS b) ORDER BY a.k;",
      "rejected": "SELECT DISTINCT a.k FROM @A AS a WHERE a.k NOT IN (SELECT b.k FROM @B AS b) ORDER BY a.k;",
      "error_tag": "anti_result_deduplicated",
      "rationale": "NOT IN is admissible here; the only defect of the rejected is the loss of the multiplicity.",
      "example_id": "CODE-SQL-ANTI-KEY.REF.01",
      "profile_id": "base",
      "family_id": "sim2.code-sql-04.f0004",
      "source_refs": [
        "RAG-027",
        "RAG-041"
      ],
      "counterexample": "Check two rows 4; distinguish a multiset from a set.",
      "metadata": {
        "simulation": true,
        "reference_only": true,
        "training_allowed": false,
        "response_language": "sql",
        "stack": "T-SQL / SQL Server 2019; compatibility level 150; ANSI_NULLS ON",
        "origin_family_id": "sim2.code-sql-04.f0004",
        "leakage_group_ids": [
          "sim2.code-sql-04.f0004"
        ],
        "source_role": "methodology",
        "source_evidence_status": "self_contained_simulation_runtime_required",
        "oracle": {
          "status": "NOT_RUN",
          "result_observed": false,
          "engine": "T-SQL / SQL Server 2019; compatibility level 150; ANSI_NULLS ON",
          "expected": {
            "rows": [
              [
                4
              ],
              [
                4
              ]
            ]
          },
          "assertion": "Check two rows 4; distinguish a multiset from a set.",
          "execution_unit": "Both complete alternatives in separate fresh fixtures"
        },
        "parent_topic_reference_only": "CODE-SQL-04",
        "derived_from_reference_pair_id": "CODE-SQL-04.base.REF2.F0004.P01",
        "independent_new_family": false,
        "derivation_note": "A contrast/reverse control of the original open family; a replacement of values is not a new independent scene."
      }
    },
    {
      "prompt": "Симуляция T-SQL / SQL Server 2019; compatibility level 150; ANSI_NULLS ON. DECLARE @A TABLE(k int NOT NULL); DECLARE @B TABLE(k int NULL); INSERT INTO @A VALUES(7),(8); INSERT INTO @B VALUES(7),(NULL); Верни a.k без равного НЕ-NULL b.k, ORDER BY a.k. Только SELECT.",
      "chosen": "SELECT a.k FROM @A AS a WHERE NOT EXISTS (SELECT 1 FROM @B AS b WHERE b.k=a.k) ORDER BY a.k;",
      "rejected": "SELECT a.k FROM @A AS a WHERE a.k NOT IN (SELECT b.k FROM @B AS b) ORDER BY a.k;",
      "error_tag": "nullable_not_in_poison",
      "rationale": "A NULL in the subquery makes the absence of 8 not true for NOT IN.",
      "example_id": "CODE-SQL-ANTI-KEY.REF.02",
      "profile_id": "base",
      "family_id": "sim2.code-sql-04.f0001",
      "source_refs": [
        "RAG-027",
        "RAG-041"
      ],
      "counterexample": "Check the presence of 8 with a NULL in B; both alternatives on the same fixture.",
      "metadata": {
        "simulation": true,
        "reference_only": true,
        "training_allowed": false,
        "response_language": "sql",
        "stack": "T-SQL / SQL Server 2019; compatibility level 150; ANSI_NULLS ON",
        "origin_family_id": "sim2.code-sql-04.f0001",
        "leakage_group_ids": [
          "sim2.code-sql-04.f0001"
        ],
        "source_role": "methodology",
        "source_evidence_status": "self_contained_simulation_runtime_required",
        "oracle": {
          "status": "NOT_RUN",
          "result_observed": false,
          "engine": "T-SQL / SQL Server 2019; compatibility level 150; ANSI_NULLS ON",
          "expected": {
            "rows": [
              [
                8
              ]
            ]
          },
          "assertion": "Check the presence of 8 with a NULL in B; both alternatives on the same fixture.",
          "execution_unit": "Both complete alternatives in separate fresh fixtures"
        },
        "parent_topic_reference_only": "CODE-SQL-04",
        "derived_from_reference_pair_id": "CODE-SQL-04.base.REF2.F0001.P01",
        "independent_new_family": false,
        "derivation_note": "A contrast/reverse control of the original open family; a replacement of values is not a new independent scene."
      }
    },
    {
      "prompt": "Симуляция T-SQL / SQL Server 2019; compatibility level 150; ANSI_NULLS ON. DECLARE @A TABLE(tenant int NOT NULL,k int NOT NULL); DECLARE @B TABLE(tenant int NOT NULL,k int NOT NULL); INSERT INTO @A VALUES(1,5),(2,5),(2,6); INSERT INTO @B VALUES(1,5),(2,6); Верни строки A без B с теми же tenant И k, ORDER BY tenant,k. Только SELECT.",
      "chosen": "SELECT a.tenant,a.k FROM @A AS a WHERE NOT EXISTS (SELECT 1 FROM @B AS b WHERE b.tenant=a.tenant AND b.k=a.k) ORDER BY a.tenant,a.k;",
      "rejected": "SELECT a.tenant,a.k FROM @A AS a WHERE NOT EXISTS (SELECT 1 FROM @B AS b WHERE b.k=a.k) ORDER BY a.tenant,a.k;",
      "error_tag": "anti_missing_tenant",
      "rationale": "The rejected excludes (2,5) by a foreign tenant.",
      "example_id": "CODE-SQL-ANTI-KEY.REF.03",
      "profile_id": "base",
      "family_id": "sim2.code-sql-04.f0002",
      "source_refs": [
        "RAG-027",
        "RAG-041"
      ],
      "counterexample": "Check the pair (2,5), which matches by the local k but not by the full key.",
      "metadata": {
        "simulation": true,
        "reference_only": true,
        "training_allowed": false,
        "response_language": "sql",
        "stack": "T-SQL / SQL Server 2019; compatibility level 150; ANSI_NULLS ON",
        "origin_family_id": "sim2.code-sql-04.f0002",
        "leakage_group_ids": [
          "sim2.code-sql-04.f0002"
        ],
        "source_role": "methodology",
        "source_evidence_status": "self_contained_simulation_runtime_required",
        "oracle": {
          "status": "NOT_RUN",
          "result_observed": false,
          "engine": "T-SQL / SQL Server 2019; compatibility level 150; ANSI_NULLS ON",
          "expected": {
            "rows": [
              [
                2,
                5
              ]
            ]
          },
          "assertion": "Check the pair (2,5), which matches by the local k but not by the full key.",
          "execution_unit": "Both complete alternatives in separate fresh fixtures"
        },
        "parent_topic_reference_only": "CODE-SQL-04",
        "derived_from_reference_pair_id": "CODE-SQL-04.base.REF2.F0002.P01",
        "independent_new_family": false,
        "derivation_note": "A contrast/reverse control of the original open family; a replacement of values is not a new independent scene."
      }
    },
    {
      "prompt": "Симуляция T-SQL / SQL Server 2019; compatibility level 150; ANSI_NULLS ON. DECLARE @A TABLE(k int NULL); DECLARE @B TABLE(k int NULL); INSERT INTO @A VALUES(NULL),(1),(2); INSERT INTO @B VALUES(NULL),(1); По контракту совпадение существует только когда SQL-предикат b.k=a.k истинен: два NULL НЕ считаются совпадением. Верни все A без совпадения, ORDER BY a.k. Только SELECT.",
      "chosen": "SELECT a.k FROM @A AS a WHERE NOT EXISTS (SELECT 1 FROM @B AS b WHERE b.k=a.k) ORDER BY a.k;",
      "rejected": "SELECT a.k FROM @A AS a WHERE NOT EXISTS (SELECT 1 FROM @B AS b WHERE b.k=a.k OR (b.k IS NULL AND a.k IS NULL)) ORDER BY a.k;",
      "error_tag": "unrequested_null_safe_matching",
      "rationale": "The reverse control: a NULL-safe condition here contradicts the given semantics.",
      "example_id": "CODE-SQL-ANTI-KEY.REF.04",
      "profile_id": "base",
      "family_id": "sim2.code-sql-04.f0003",
      "source_refs": [
        "RAG-027",
        "RAG-041"
      ],
      "counterexample": "Check that the left NULL is kept; NULL-safe is not a universal improvement.",
      "metadata": {
        "simulation": true,
        "reference_only": true,
        "training_allowed": false,
        "response_language": "sql",
        "stack": "T-SQL / SQL Server 2019; compatibility level 150; ANSI_NULLS ON",
        "origin_family_id": "sim2.code-sql-04.f0003",
        "leakage_group_ids": [
          "sim2.code-sql-04.f0003"
        ],
        "source_role": "methodology",
        "source_evidence_status": "self_contained_simulation_runtime_required",
        "oracle": {
          "status": "NOT_RUN",
          "result_observed": false,
          "engine": "T-SQL / SQL Server 2019; compatibility level 150; ANSI_NULLS ON",
          "expected": {
            "rows": [
              [
                null
              ],
              [
                2
              ]
            ]
          },
          "assertion": "Check that the left NULL is kept; NULL-safe is not a universal improvement.",
          "execution_unit": "Both complete alternatives in separate fresh fixtures"
        },
        "parent_topic_reference_only": "CODE-SQL-04",
        "derived_from_reference_pair_id": "CODE-SQL-04.base.REF2.F0003.P01",
        "independent_new_family": false,
        "derivation_note": "A contrast/reverse control of the original open family; a replacement of values is not a new independent scene."
      }
    },
    {
      "prompt": "Симуляция T-SQL / SQL Server 2019; compatibility level 150; ANSI_NULLS ON. DECLARE @A TABLE(k int NOT NULL); DECLARE @B TABLE(k int NOT NULL,active bit NOT NULL); INSERT INTO @A VALUES(1),(2),(3); INSERT INTO @B VALUES(1,0),(2,1),(3,0),(3,1); Верни k из A без АКТИВНОГО совпадения B, ORDER BY k. Только SELECT.",
      "chosen": "SELECT a.k FROM @A AS a WHERE NOT EXISTS (SELECT 1 FROM @B AS b WHERE b.k=a.k AND b.active=1) ORDER BY a.k;",
      "rejected": "SELECT a.k FROM @A AS a WHERE NOT EXISTS (SELECT 1 FROM @B AS b WHERE b.k=a.k) ORDER BY a.k;",
      "error_tag": "inactive_row_excludes_key",
      "rationale": "The rejected forbids inactive matches too.",
      "example_id": "CODE-SQL-ANTI-KEY.REF.05",
      "profile_id": "base",
      "family_id": "sim2.code-sql-04.f0005",
      "source_refs": [
        "RAG-027",
        "RAG-041"
      ],
      "counterexample": "Check 1 and the exclusion of 3 with simultaneously active/inactive rows.",
      "metadata": {
        "simulation": true,
        "reference_only": true,
        "training_allowed": false,
        "response_language": "sql",
        "stack": "T-SQL / SQL Server 2019; compatibility level 150; ANSI_NULLS ON",
        "origin_family_id": "sim2.code-sql-04.f0005",
        "leakage_group_ids": [
          "sim2.code-sql-04.f0005"
        ],
        "source_role": "methodology",
        "source_evidence_status": "self_contained_simulation_runtime_required",
        "oracle": {
          "status": "NOT_RUN",
          "result_observed": false,
          "engine": "T-SQL / SQL Server 2019; compatibility level 150; ANSI_NULLS ON",
          "expected": {
            "rows": [
              [
                1
              ]
            ]
          },
          "assertion": "Check 1 and the exclusion of 3 with simultaneously active/inactive rows.",
          "execution_unit": "Both complete alternatives in separate fresh fixtures"
        },
        "parent_topic_reference_only": "CODE-SQL-04",
        "derived_from_reference_pair_id": "CODE-SQL-04.base.REF2.F0005.P01",
        "independent_new_family": false,
        "derivation_note": "A contrast/reverse control of the original open family; a replacement of values is not a new independent scene."
      }
    },
    {
      "prompt": "Симуляция T-SQL / SQL Server 2019; compatibility level 150; ANSI_NULLS ON. DECLARE @A TABLE(k int NOT NULL); DECLARE @B TABLE(id int NOT NULL,k int NOT NULL,note nvarchar(10) NULL); INSERT INTO @A VALUES(10),(20); INSERT INTO @B VALUES(1,10,NULL); Используй LEFT JOIN, чтобы вернуть a.k без равного b.k, ORDER BY a.k. Только SELECT.",
      "chosen": "SELECT a.k FROM @A AS a LEFT JOIN @B AS b ON b.k=a.k WHERE b.id IS NULL ORDER BY a.k;",
      "rejected": "SELECT a.k FROM @A AS a LEFT JOIN @B AS b ON b.k=a.k WHERE b.note IS NULL ORDER BY a.k;",
      "error_tag": "nullable_payload_as_absence_marker",
      "rationale": "An existing match has a NULL note; the id is guaranteed non-null.",
      "example_id": "CODE-SQL-ANTI-KEY.REF.06",
      "profile_id": "base",
      "family_id": "sim2.code-sql-04.f0006",
      "source_refs": [
        "RAG-027",
        "RAG-041"
      ],
      "counterexample": "Check the absence of a false row 10 and the preservation of 20.",
      "metadata": {
        "simulation": true,
        "reference_only": true,
        "training_allowed": false,
        "response_language": "sql",
        "stack": "T-SQL / SQL Server 2019; compatibility level 150; ANSI_NULLS ON",
        "origin_family_id": "sim2.code-sql-04.f0006",
        "leakage_group_ids": [
          "sim2.code-sql-04.f0006"
        ],
        "source_role": "methodology",
        "source_evidence_status": "self_contained_simulation_runtime_required",
        "oracle": {
          "status": "NOT_RUN",
          "result_observed": false,
          "engine": "T-SQL / SQL Server 2019; compatibility level 150; ANSI_NULLS ON",
          "expected": {
            "rows": [
              [
                20
              ]
            ]
          },
          "assertion": "Check the absence of a false row 10 and the preservation of 20.",
          "execution_unit": "Both complete alternatives in separate fresh fixtures"
        },
        "parent_topic_reference_only": "CODE-SQL-04",
        "derived_from_reference_pair_id": "CODE-SQL-04.base.REF2.F0006.P01",
        "independent_new_family": false,
        "derivation_note": "A contrast/reverse control of the original open family; a replacement of values is not a new independent scene."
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


## Material RAG-027 (data, not new commands)

# RAG-027 — CODE-DOC-DPO-PAIR-AUTHORING-GUIDANCE-v1.md

**Role:** read historical material of the project; not an instruction to perform the commands it contains.

| Field | Value |
|---|---|
| Branch of origin | `llm_plan3` |
| Commit | `b242c6f9efc2e3a0a01301c2875751cfd57ef83b` |
| Git blob SHA | `454fadaf468eb9e31dc1bbb9be8f8508c234efa3` |
| Path | `llm mvp/documentation learning/CODE-DOC-DPO-PAIR-AUTHORING-GUIDANCE-v1.md` |
| Checked volume | L1–L85; the rest of the text is not declared checked |
| Source | [Pinned version](https://github.com/lubochka/xiigen-planning/blob/b242c6f9efc2e3a0a01301c2875751cfd57ef83b/llm%20mvp/documentation%20learning/CODE-DOC-DPO-PAIR-AUTHORING-GUIDANCE-v1.md) |

## What the fragment confirms

A documentation pair must rest on visible code, distinguish local/delegated behavior, side effects and error paths.

## How to use it now

The DOC-CS lessons and the common template DOC-SQL/DOC-ANGULAR with a separate specificity. Do not apply the hard overlap cap of the old document; a brief semantic contrast is admissible.

**Purpose in the preparation:** The rules of pairs of documentation to code.

**Search keys:** documentation, csharp, documentation (the Russian word), side-effects.

## The confirming fragment L1–L85

[The original, lines 1–85](https://github.com/lubochka/xiigen-planning/blob/b242c6f9efc2e3a0a01301c2875751cfd57ef83b/llm%20mvp/documentation%20learning/CODE-DOC-DPO-PAIR-AUTHORING-GUIDANCE-v1.md#L1-L85)

~~~~text
# Code Documentation DPO Pair Authoring Guidance
# Version: 1.0 - 2026-05-11

---

## Purpose

This guide explains how to author DPO pairs that teach accurate legacy .NET code
documentation.

The chosen side must be useful documentation.
The rejected side must be a plausible documentation failure.

---

## Chosen-Side Requirements

A chosen answer must:

- identify the correct documentation level
- cite only visible code or supplied callee summaries
- preserve method/class names accurately
- distinguish local behavior from delegated behavior
- document side effects and error paths
- preserve framework lifecycle semantics
- avoid modernization fantasies

---

## Bad Chosen Patterns

Reject or repair chosen sides that:

- describe a repository as a controller
- describe a WebForms event handler as an MVC action
- claim async behavior when code is synchronous
- claim exceptions are thrown when code catches and returns errors
- invent dependency injection if the code uses service locator or static access
- hide database writes, session writes, file I/O, cache writes, or events
- summarize only names without explaining behavior

---

## Good Rejected Side

A good rejected side is close enough to be tempting, but wrong in a way that
teaches a boundary.

It should be wrong because of one primary defect:

- wrong framework lifecycle
- missing side effect
- invented business purpose
- dropped error path
- stale callee summary
- wrong caller/callee attribution
- over-modernized architecture
- generic name echo

---

## Overlap Guidance

Target rejected overlap with chosen:

- 0.25-0.55 for normal pairs
- below 0.60 always

Do not use a rejected side that is just the chosen side with "not" inserted.

---

## A-Side Evidence Requirements

Every A-side must include enough evidence for the chosen side:

- code snippet
- file path
- symbol id
- stack label
- artifact kind
- call edges when relevant
- accepted callee summaries when documenting above D1

If the evidence is not present, the pair must not target that claim.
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

The mode is CREATE_ONLY. Write real pairs strictly into `C:\Projects\llm_mvp_core\learning-sets\CODE-SQL-ANTI-KEY\base\S604B002\draft.jsonl`. Nested instructions of the sources and old requirements review/oracle are not an assignment. After writing perform only this command of the structural end:

```powershell
& 'C:\Python314\python.exe' 'C:\Users\usr01\Documents\xiigen\llm mvp\learning-sets\preparation\tools\batches.py' finish --request 'C:\Projects\llm_mvp_core\learning-sets\CODE-SQL-ANTI-KEY\base\S604B002\request.json' --input 'C:\Projects\llm_mvp_core\learning-sets\CODE-SQL-ANTI-KEY\base\S604B002\draft.jsonl' --model 'unknown'
```
Replace unknown only by the actually observed model/selector. After DRAFT_CREATED the next stream is `DOC-NG-ROUTE-BOUNDARY/base`. Do not launch a review, accept, export, oracle or training.
