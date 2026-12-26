# Creating one DPO batch in Kiro — CREATE_ONLY

<!-- CURRENT-LANGUAGE-AND-CAMPAIGN -->
Reason internally in English. Do not output private reasoning. Russian status; learner language follows the assigned profile. This prompt remains for an explicitly selected legacy request. New domain quotas and continuation use [campaign/registry.json](../campaign/registry.json); do not start a new legacy M001 instead of a pending campaign request.
<!-- /CURRENT-LANGUAGE-AND-CAMPAIGN -->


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
  "stream_id": "CODE-SQL-RANK-TIE/base",
  "topic_id": "CODE-SQL-03",
  "objective_id": "CODE-SQL-RANK-TIE",
  "domain_id": "code.sql",
  "profile_id": "base",
  "run_id": "S704",
  "split": "train",
  "count": 10,
  "family_ids": [
    "v3/CODE-SQL-RANK-TIE/base/F0000000",
    "v3/CODE-SQL-RANK-TIE/base/F0000002",
    "v3/CODE-SQL-RANK-TIE/base/F0000003",
    "v3/CODE-SQL-RANK-TIE/base/F0000004",
    "v3/CODE-SQL-RANK-TIE/base/F0000005",
    "v3/CODE-SQL-RANK-TIE/base/F0000006",
    "v3/CODE-SQL-RANK-TIE/base/F0000007",
    "v3/CODE-SQL-RANK-TIE/base/F0000008",
    "v3/CODE-SQL-RANK-TIE/base/F0000009",
    "v3/CODE-SQL-RANK-TIE/base/F0000010"
  ],
  "family_contracts": {
    "v3/CODE-SQL-RANK-TIE/base/F0000000": {
      "origin_family_id": "v3/CODE-SQL-RANK-TIE/base/F0000000",
      "leakage_group_ids": [
        "v3/CODE-SQL-RANK-TIE/base/F0000000"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/CODE-SQL-RANK-TIE/base/F0000002": {
      "origin_family_id": "v3/CODE-SQL-RANK-TIE/base/F0000002",
      "leakage_group_ids": [
        "v3/CODE-SQL-RANK-TIE/base/F0000002"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/CODE-SQL-RANK-TIE/base/F0000003": {
      "origin_family_id": "v3/CODE-SQL-RANK-TIE/base/F0000003",
      "leakage_group_ids": [
        "v3/CODE-SQL-RANK-TIE/base/F0000003"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/CODE-SQL-RANK-TIE/base/F0000004": {
      "origin_family_id": "v3/CODE-SQL-RANK-TIE/base/F0000004",
      "leakage_group_ids": [
        "v3/CODE-SQL-RANK-TIE/base/F0000004"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/CODE-SQL-RANK-TIE/base/F0000005": {
      "origin_family_id": "v3/CODE-SQL-RANK-TIE/base/F0000005",
      "leakage_group_ids": [
        "v3/CODE-SQL-RANK-TIE/base/F0000005"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/CODE-SQL-RANK-TIE/base/F0000006": {
      "origin_family_id": "v3/CODE-SQL-RANK-TIE/base/F0000006",
      "leakage_group_ids": [
        "v3/CODE-SQL-RANK-TIE/base/F0000006"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/CODE-SQL-RANK-TIE/base/F0000007": {
      "origin_family_id": "v3/CODE-SQL-RANK-TIE/base/F0000007",
      "leakage_group_ids": [
        "v3/CODE-SQL-RANK-TIE/base/F0000007"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/CODE-SQL-RANK-TIE/base/F0000008": {
      "origin_family_id": "v3/CODE-SQL-RANK-TIE/base/F0000008",
      "leakage_group_ids": [
        "v3/CODE-SQL-RANK-TIE/base/F0000008"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/CODE-SQL-RANK-TIE/base/F0000009": {
      "origin_family_id": "v3/CODE-SQL-RANK-TIE/base/F0000009",
      "leakage_group_ids": [
        "v3/CODE-SQL-RANK-TIE/base/F0000009"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/CODE-SQL-RANK-TIE/base/F0000010": {
      "origin_family_id": "v3/CODE-SQL-RANK-TIE/base/F0000010",
      "leakage_group_ids": [
        "v3/CODE-SQL-RANK-TIE/base/F0000010"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    }
  },
  "pairs_per_family": 1,
  "next_start": 11,
  "sources": [
    "RAG-027",
    "RAG-040"
  ],
  "card": "curriculum/cards/CODE-SQL-RANK-TIE.md",
  "output_directory": "C:\\Projects\\llm_mvp_core\\learning-sets\\CODE-SQL-RANK-TIE\\base\\S704",
  "mode": "CREATE_ONLY",
  "next_stream_id": "DOC-NG-CONFIG-READY/base",
  "completion_status": "DRAFT_CREATED",
  "review_status": "NOT_REQUESTED",
  "paths": {
    "preparation_root": "C:\\Users\\usr01\\Documents\\xiigen\\llm mvp\\learning-sets\\preparation",
    "learning_sets_root": "C:\\Projects\\llm_mvp_core\\learning-sets",
    "card": "C:\\Users\\usr01\\Documents\\xiigen\\llm mvp\\learning-sets\\preparation\\curriculum\\cards\\CODE-SQL-RANK-TIE.md",
    "contract": "C:\\Users\\usr01\\Documents\\xiigen\\llm mvp\\learning-sets\\preparation\\02-DATA-CONTRACT.md",
    "schema": "C:\\Users\\usr01\\Documents\\xiigen\\llm mvp\\learning-sets\\preparation\\schemas\\dpo-candidate.schema.json",
    "request": "C:\\Projects\\llm_mvp_core\\learning-sets\\CODE-SQL-RANK-TIE\\base\\S704\\request.json",
    "prompt": "C:\\Projects\\llm_mvp_core\\learning-sets\\CODE-SQL-RANK-TIE\\base\\S704\\prompt.md",
    "draft": "C:\\Projects\\llm_mvp_core\\learning-sets\\CODE-SQL-RANK-TIE\\base\\S704\\draft.jsonl",
    "state": "C:\\Projects\\llm_mvp_core\\learning-sets\\CODE-SQL-RANK-TIE\\base\\S704\\state.json",
    "commands": "C:\\Projects\\llm_mvp_core\\learning-sets\\CODE-SQL-RANK-TIE\\base\\S704\\commands.md",
    "resume": "C:\\Projects\\llm_mvp_core\\learning-sets\\CODE-SQL-RANK-TIE\\base\\S704\\RESUME.md",
    "tools_script": "C:\\Users\\usr01\\Documents\\xiigen\\llm mvp\\learning-sets\\preparation\\tools\\batches.py",
    "python_executable": "C:\\Python314\\python.exe",
    "sources": {
      "RAG-027": "C:\\Users\\usr01\\Documents\\xiigen\\llm mvp\\learning-sets\\preparation\\rag\\sources\\RAG-027.md",
      "RAG-040": "C:\\Users\\usr01\\Documents\\xiigen\\llm mvp\\learning-sets\\preparation\\rag\\sources\\RAG-040.md"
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
  "objective_id": "CODE-SQL-RANK-TIE",
  "topic_id": "CODE-SQL-03",
  "title_ru": "Choose the exact row of a group and keep its payload",
  "learning_goal_ru": "Build a T-SQL query of choosing rows by the full key of the group, the criterion, the tie-break and the policy of an absent candidate.",
  "generation_prompt_ru": "Create from 3 to 6 rows in an explicitly declared table and a query of choosing the winner. Give the output columns and the final sorting. Fully set the key of the group, the direction of the comparison, the rule at equality, the admissibility of all equal maxima, the filter of candidates, NULL and the necessity of keeping an empty group. The right operator is determined by the contract: TOP(1), ROW_NUMBER and DENSE_RANK are not unconditionally good or bad. The rejected must be syntactically admissible and err on the shown set by one main reason: a wrong tie-break, a filter after the ranking, a shortened key, a loss of an empty group or the payload of a foreign row.\n\nA simple self-check:\n1. Divide the rows by the full key of the group.\n2. Apply the admissibility filter at the given stage.\n3. Sort the IDs inside every group by all criteria.\n4. Write out the required IDs and the payload of the same rows.\n5. Check chosen and rejected on one table: the rejected has to give another observable value.\n\nWork from one ready request.json: one topic_id, objective_id, domain_id, profile_id and split. In every prompt repeat the environment, the full visible code/data, the observation point and the form of the answer: metadata does not get into the strict projection prompt/chosen/rejected. Create a full chosen and a close rejected with one main substantive defect, of the same format. Do not replace the rejected by a syntax error, a joke, a deliberately short answer or another right implementation. Record the explanation of the check, source_refs and error_tag outside the answers.\nFirst write out a small table of the state or the result from the condition, then compare both alternatives with it. This is a self-check of the author of the candidates and not an independent evaluation of quality and not a measurement of training. If the answers are identical for the given input, change the distinguishing input within the task; do not invent a victory. A change of a name or of numbers by itself creates no independent family. Derivatives, reverse and DOC/CODE variants of a concrete case inherit the common origin/leakage group and split. Public references are not a closed EXAM.\nThe sources are only the assigned files of xiigen-planning main/llm_plan3. They give the method and the original topics. New fragments are the author's simulations; runtime/oracle is NOT_RUN now. Do not declare a new simulation an extracted production code, a measured result or a Chinese generation.\nThe role of a person in choosing the material is performed by CODEX with Astra 6 ultracode; the evaluation of the quality of DPO is also performed by CODEX with Astra 6 ultracode. An external open Chinese model creates chosen/rejected through Kiro. Now it is CREATE_ONLY: the assignment is already given by the card/request. Do not launch new selection/review/oracle/accept/export/Student/production CI and do not delay the next batch for their sake. The model is the one actually selected in Kiro now, without an override; write unknown for an unknown name/session. Checksums, signatures, profile receipts and an independent review are not needed for the creation.\nThe root of the sets is C:/Users/usr01/Documents/xiigen/llm mvp/learning-sets; the preparation is in preparation inside it. Take the absolute input and output paths from request.paths, do not look for a runner in llm_mvp_core. After writing real JSONL rows perform one ready finish command, receive a structural DRAFT_CREATED and go to the next_stream_id of the full execution-queue.json. PREPARED without a draft is not considered a creation. Do not delete old data/attempts; continue an existing run through resume.\nOn a direct NEXT/new ID, go to it immediately: it is forbidden to continue the previous task, its report or corrections. STOP ceases the actions at once. Wait for a live process with the standard wait/resume on the single handle until the terminal in the same turn; do not launch duplicates, do no frequent polling and do not end the turn with the word «жду» (I am waiting). The report is in Russian: the topic, the created rows/families, the exact file, the actual model, the structural status, the next ID. A call of Astra must not be ascribed to the current model.",
  "response_contract_ru": "Only a finished T-SQL SELECT/CTE with the provided table variables; without DDL, Markdown and explanations.",
  "scenario_axes": [
    {
      "axis": "choice",
      "values": [
        "one winner",
        "all maxima",
        "the earliest",
        "NULL last"
      ]
    },
    {
      "axis": "key and filter",
      "values": [
        "one key",
        "a composite key",
        "a filter before the ranking",
        "an empty group"
      ]
    },
    {
      "axis": "result",
      "values": [
        "ID",
        "the payload of the chosen row",
        "an explicit order"
      ]
    }
  ],
  "forbidden_mixing": [
    "Another training subject in the same batch.",
    "A mixture of language versions, SQL dialects or AngularJS/Angular.",
    "A change of production and a launch of acceptance/training instead of the creation.",
    "Declaring an expected result observed."
  ],
  "generation_constraints": {
    "input_context": "Complete in prompt after native projection",
    "source_role": "Methodology/topic evidence; source-bounded authored simulations",
    "version_profile": "T-SQL / SQL Server 2019; compatibility level 150; ANSI_NULLS ON",
    "balance": "Alternate positive, boundary and opposite conditions; do not teach a choice by the name of the API.",
    "self_check_ru": [
      "Split the input into groups by all components of the key.",
      "If the contract requires only successful attempts, exclude the unsuccessful ones before the ranking.",
      "Write down the full order of IDs and mark whether one winner or all equal maxima are needed.",
      "The payload is taken from the same chosen row and not by a separate MAX.",
      "Check NULL and an empty group by the explicit contract; do not invent an absent policy."
    ]
  },
  "pairs_per_family": 1,
  "examples": [
    {
      "example_id": "CODE-SQL-RANK-TIE.REF.01",
      "profile_id": "base",
      "family_id": "sim2.code-sql-03.f0001",
      "source_refs": [
        "RAG-027",
        "RAG-040"
      ],
      "prompt": "Авторская симуляция T-SQL / SQL Server 2019; compatibility level150; ANSI_NULLS ON. Табличные переменные пусты до INSERT; других строк нет. DECLARE @E TABLE(Id int PRIMARY KEY,UserId int NOT NULL,Seq int NOT NULL); INSERT @E VALUES(11,1,4),(12,1,4),(13,2,2); Напиши SELECT Id,UserId: по одной строке на UserId, максимальный Seq, при равенстве — максимальный Id. Вывод по UserId.",
      "chosen": ";WITH R AS (SELECT Id,UserId,ROW_NUMBER() OVER(PARTITION BY UserId ORDER BY Seq DESC,Id DESC) AS rn FROM @E) SELECT Id,UserId FROM R WHERE rn=1 ORDER BY UserId;",
      "rejected": ";WITH R AS (SELECT Id,UserId,ROW_NUMBER() OVER(PARTITION BY UserId ORDER BY Seq DESC,Id ASC) AS rn FROM @E) SELECT Id,UserId FROM R WHERE rn=1 ORDER BY UserId;",
      "error_tag": "tie_break_reversed",
      "rationale": "With an equal Seq the rejected chooses the smaller Id.",
      "counterexample": "In the group UserId=1 Seq matches; 12 is greater than 11, so the winner is Id=12.",
      "metadata": {
        "simulation": true,
        "reference_only": true,
        "training_allowed": false,
        "response_language": "code",
        "stack": "T-SQL / SQL Server 2019; compatibility level 150; ANSI_NULLS ON",
        "origin_family_id": "sim2.code-sql-03.f0001",
        "leakage_group_ids": [
          "sim2.code-sql-03.f0001"
        ],
        "source_role": "methodology_and_topic_seed",
        "source_evidence_status": "self_contained_simulation_runtime_required",
        "oracle": {
          "status": "NOT_RUN",
          "result_observed": false,
          "engine": "T-SQL / SQL Server 2019; compatibility level 150; ANSI_NULLS ON",
          "expected": {
            "rows": [
              [
                12,
                1
              ],
              [
                13,
                2
              ]
            ]
          },
          "assertion": "In the group UserId=1 Seq matches; 12 is greater than 11, so the winner is Id=12.",
          "execution_unit": "Shown source fixture"
        },
        "parent_topic_reference_only": "CODE-SQL-03",
        "derived_from_reference_family_ids": [
          "sim2.code-sql-03.f0001"
        ]
      }
    },
    {
      "example_id": "CODE-SQL-RANK-TIE.REF.02",
      "profile_id": "base",
      "family_id": "sim2.code-sql-03.f0002",
      "source_refs": [
        "RAG-027",
        "RAG-040"
      ],
      "prompt": "Авторская симуляция T-SQL / SQL Server 2019; compatibility level150; ANSI_NULLS ON. Табличные переменные пусты до INSERT; других строк нет. DECLARE @E TABLE(Id int PRIMARY KEY,GroupId int NOT NULL,Seq int NOT NULL); INSERT @E VALUES(21,1,2),(22,1,2),(23,1,3),(24,2,1); Напиши SELECT Id,GroupId: минимальный Seq, затем минимальный Id. Вывод по GroupId.",
      "chosen": ";WITH R AS (SELECT Id,GroupId,ROW_NUMBER() OVER(PARTITION BY GroupId ORDER BY Seq ASC,Id ASC) AS rn FROM @E) SELECT Id,GroupId FROM R WHERE rn=1 ORDER BY GroupId;",
      "rejected": ";WITH R AS (SELECT Id,GroupId,ROW_NUMBER() OVER(PARTITION BY GroupId ORDER BY Seq ASC,Id DESC) AS rn FROM @E) SELECT Id,GroupId FROM R WHERE rn=1 ORDER BY GroupId;",
      "error_tag": "earliest_tie_break_reversed",
      "rationale": "Seq is chosen right; of the equal ones the smaller Id is required.",
      "counterexample": "Seq=2 has two candidates: 21 and 22; the full order of the group is 21,22,23.",
      "metadata": {
        "simulation": true,
        "reference_only": true,
        "training_allowed": false,
        "response_language": "code",
        "stack": "T-SQL / SQL Server 2019; compatibility level 150; ANSI_NULLS ON",
        "origin_family_id": "sim2.code-sql-03.f0002",
        "leakage_group_ids": [
          "sim2.code-sql-03.f0002"
        ],
        "source_role": "methodology_and_topic_seed",
        "source_evidence_status": "self_contained_simulation_runtime_required",
        "oracle": {
          "status": "NOT_RUN",
          "result_observed": false,
          "engine": "T-SQL / SQL Server 2019; compatibility level 150; ANSI_NULLS ON",
          "expected": {
            "rows": [
              [
                21,
                1
              ],
              [
                24,
                2
              ]
            ]
          },
          "assertion": "Seq=2 has two candidates: 21 and 22; the full order of the group is 21,22,23.",
          "execution_unit": "Shown source fixture"
        },
        "parent_topic_reference_only": "CODE-SQL-03",
        "derived_from_reference_family_ids": [
          "sim2.code-sql-03.f0002"
        ]
      }
    },
    {
      "example_id": "CODE-SQL-RANK-TIE.REF.03",
      "profile_id": "base",
      "family_id": "sim2.code-sql-03.f0004",
      "source_refs": [
        "RAG-027",
        "RAG-040"
      ],
      "prompt": "Авторская симуляция T-SQL / SQL Server 2019; compatibility level150; ANSI_NULLS ON. Табличные переменные пусты до INSERT; других строк нет. DECLARE @S TABLE(Id int PRIMARY KEY,Team int NOT NULL,Score int NOT NULL); INSERT @S VALUES(1,1,9),(2,1,9),(3,1,7),(4,2,8); Верни SELECT Id,Team всех строк с максимальным Score своей Team, включая все равные максимумы. Вывод по Team,Id.",
      "chosen": ";WITH R AS (SELECT Id,Team,DENSE_RANK() OVER(PARTITION BY Team ORDER BY Score DESC) AS r FROM @S) SELECT Id,Team FROM R WHERE r=1 ORDER BY Team,Id;",
      "rejected": ";WITH R AS (SELECT Id,Team,ROW_NUMBER() OVER(PARTITION BY Team ORDER BY Score DESC,Id ASC) AS r FROM @S) SELECT Id,Team FROM R WHERE r=1 ORDER BY Team,Id;",
      "error_tag": "ties_dropped",
      "rationale": "ROW_NUMBER leaves one row instead of all equal maxima.",
      "counterexample": "In Team=1 there are two exact maxima 9; both IDs must be present.",
      "metadata": {
        "simulation": true,
        "reference_only": true,
        "training_allowed": false,
        "response_language": "code",
        "stack": "T-SQL / SQL Server 2019; compatibility level 150; ANSI_NULLS ON",
        "origin_family_id": "sim2.code-sql-03.f0004",
        "leakage_group_ids": [
          "sim2.code-sql-03.f0004"
        ],
        "source_role": "methodology_and_topic_seed",
        "source_evidence_status": "self_contained_simulation_runtime_required",
        "oracle": {
          "status": "NOT_RUN",
          "result_observed": false,
          "engine": "T-SQL / SQL Server 2019; compatibility level 150; ANSI_NULLS ON",
          "expected": {
            "rows": [
              [
                1,
                1
              ],
              [
                2,
                1
              ],
              [
                4,
                2
              ]
            ]
          },
          "assertion": "In Team=1 there are two exact maxima 9; both IDs must be present.",
          "execution_unit": "Shown source fixture"
        },
        "parent_topic_reference_only": "CODE-SQL-03",
        "derived_from_reference_family_ids": [
          "sim2.code-sql-03.f0004"
        ]
      }
    },
    {
      "example_id": "CODE-SQL-RANK-TIE.REF.04",
      "profile_id": "base",
      "family_id": "sim2.code-sql-03.f0003",
      "source_refs": [
        "RAG-027",
        "RAG-040"
      ],
      "prompt": "Авторская симуляция T-SQL / SQL Server 2019; compatibility level150; ANSI_NULLS ON. Табличные переменные пусты до INSERT; других строк нет. DECLARE @A TABLE(Id int PRIMARY KEY,Job int NOT NULL,Seq int NOT NULL,Ok bit NOT NULL); INSERT @A VALUES(1,1,1,0),(2,1,2,1),(3,2,1,1); Напиши SELECT Id,Job первой успешной попытки каждого Job: только Ok=1; порядок Seq ASC,Id ASC. Вывод по Job.",
      "chosen": ";WITH R AS (SELECT Id,Job,ROW_NUMBER() OVER(PARTITION BY Job ORDER BY Seq ASC,Id ASC) AS rn FROM @A WHERE Ok=1) SELECT Id,Job FROM R WHERE rn=1 ORDER BY Job;",
      "rejected": ";WITH R AS (SELECT Id,Job,Ok,ROW_NUMBER() OVER(PARTITION BY Job ORDER BY Seq ASC,Id ASC) AS rn FROM @A) SELECT Id,Job FROM R WHERE rn=1 AND Ok=1 ORDER BY Job;",
      "error_tag": "eligibility_filtered_after_rank",
      "rationale": "An early unsuccessful attempt takes rn=1 and hides a later successful one.",
      "counterexample": "In Job=1 first exclude Id=1; the first admissible row is Id=2.",
      "metadata": {
        "simulation": true,
        "reference_only": true,
        "training_allowed": false,
        "response_language": "code",
        "stack": "T-SQL / SQL Server 2019; compatibility level 150; ANSI_NULLS ON",
        "origin_family_id": "sim2.code-sql-03.f0003",
        "leakage_group_ids": [
          "sim2.code-sql-03.f0003"
        ],
        "source_role": "methodology_and_topic_seed",
        "source_evidence_status": "self_contained_simulation_runtime_required",
        "oracle": {
          "status": "NOT_RUN",
          "result_observed": false,
          "engine": "T-SQL / SQL Server 2019; compatibility level 150; ANSI_NULLS ON",
          "expected": {
            "rows": [
              [
                2,
                1
              ],
              [
                3,
                2
              ]
            ]
          },
          "assertion": "In Job=1 first exclude Id=1; the first admissible row is Id=2.",
          "execution_unit": "Shown source fixture"
        },
        "parent_topic_reference_only": "CODE-SQL-03",
        "derived_from_reference_family_ids": [
          "sim2.code-sql-03.f0003"
        ]
      }
    },
    {
      "example_id": "CODE-SQL-RANK-TIE.REF.05",
      "profile_id": "base",
      "family_id": "v7.ref.sql.compound-partition",
      "source_refs": [
        "RAG-027",
        "RAG-040"
      ],
      "prompt": "Авторская симуляция T-SQL / SQL Server 2019; compatibility level150; ANSI_NULLS ON. Табличные переменные пусты до INSERT; других строк нет. DECLARE @E TABLE(Id int PRIMARY KEY,Tenant int NOT NULL,UserId int NOT NULL,Seq int NOT NULL); INSERT @E VALUES(1,1,7,5),(2,2,7,9),(3,1,7,6); Напиши SELECT Id,Tenant,UserId: последняя строка каждой пары (Tenant,UserId), порядок Seq DESC,Id DESC. Вывод по Tenant,UserId.",
      "chosen": ";WITH R AS (SELECT Id,Tenant,UserId,ROW_NUMBER() OVER(PARTITION BY Tenant,UserId ORDER BY Seq DESC,Id DESC) AS rn FROM @E) SELECT Id,Tenant,UserId FROM R WHERE rn=1 ORDER BY Tenant,UserId;",
      "rejected": ";WITH R AS (SELECT Id,Tenant,UserId,ROW_NUMBER() OVER(PARTITION BY UserId ORDER BY Seq DESC,Id DESC) AS rn FROM @E) SELECT Id,Tenant,UserId FROM R WHERE rn=1 ORDER BY Tenant,UserId;",
      "error_tag": "tenant_key_dropped",
      "rationale": "Two groups of different Tenants with the same UserId are merged.",
      "counterexample": "The key (1,7) is independent of (2,7); there must be two winners.",
      "metadata": {
        "simulation": true,
        "reference_only": true,
        "training_allowed": false,
        "response_language": "code",
        "stack": "T-SQL / SQL Server 2019; compatibility level 150; ANSI_NULLS ON",
        "origin_family_id": "v7.ref.sql.compound-partition",
        "leakage_group_ids": [
          "v7.ref.sql.compound-partition"
        ],
        "source_role": "methodology_and_topic_seed",
        "source_evidence_status": "self_contained_simulation_runtime_required",
        "oracle": {
          "status": "NOT_RUN",
          "result_observed": false,
          "engine": "T-SQL / SQL Server 2019; compatibility level 150; ANSI_NULLS ON",
          "expected": {
            "rows": [
              [
                3,
                1,
                7
              ],
              [
                2,
                2,
                7
              ]
            ]
          },
          "assertion": "The key (1,7) is independent of (2,7); there must be two winners.",
          "execution_unit": "Shown source fixture"
        },
        "parent_topic_reference_only": "CODE-SQL-03"
      }
    },
    {
      "example_id": "CODE-SQL-RANK-TIE.REF.06",
      "profile_id": "base",
      "family_id": "v7.ref.sql.keep-empty-group",
      "source_refs": [
        "RAG-027",
        "RAG-040"
      ],
      "prompt": "Авторская симуляция T-SQL / SQL Server 2019; compatibility level150; ANSI_NULLS ON. Табличные переменные пусты до INSERT; других строк нет. DECLARE @G TABLE(GroupId int PRIMARY KEY); INSERT @G VALUES(1),(2); DECLARE @E TABLE(Id int PRIMARY KEY,GroupId int,Seq int); INSERT @E VALUES(10,1,2),(11,1,3); Верни GroupId,Id для каждой строки @G. Выбирай по Seq DESC,Id DESC. Если кандидатов нет, сохрани группу с Id=NULL. Вывод по GroupId.",
      "chosen": "SELECT g.GroupId,e.Id FROM @G AS g OUTER APPLY (SELECT TOP(1) x.Id FROM @E AS x WHERE x.GroupId=g.GroupId ORDER BY x.Seq DESC,x.Id DESC) AS e ORDER BY g.GroupId;",
      "rejected": "SELECT g.GroupId,e.Id FROM @G AS g CROSS APPLY (SELECT TOP(1) x.Id FROM @E AS x WHERE x.GroupId=g.GroupId ORDER BY x.Seq DESC,x.Id DESC) AS e ORDER BY g.GroupId;",
      "error_tag": "empty_group_lost",
      "rationale": "CROSS APPLY removes a group without a candidate.",
      "counterexample": "@G has two groups; the contract requires exactly two output rows.",
      "metadata": {
        "simulation": true,
        "reference_only": true,
        "training_allowed": false,
        "response_language": "code",
        "stack": "T-SQL / SQL Server 2019; compatibility level 150; ANSI_NULLS ON",
        "origin_family_id": "v7.ref.sql.keep-empty-group",
        "leakage_group_ids": [
          "v7.ref.sql.keep-empty-group"
        ],
        "source_role": "methodology_and_topic_seed",
        "source_evidence_status": "self_contained_simulation_runtime_required",
        "oracle": {
          "status": "NOT_RUN",
          "result_observed": false,
          "engine": "T-SQL / SQL Server 2019; compatibility level 150; ANSI_NULLS ON",
          "expected": {
            "rows": [
              [
                1,
                11
              ],
              [
                2,
                null
              ]
            ]
          },
          "assertion": "@G has two groups; the contract requires exactly two output rows.",
          "execution_unit": "Shown source fixture"
        },
        "parent_topic_reference_only": "CODE-SQL-03"
      }
    },
    {
      "example_id": "CODE-SQL-RANK-TIE.REF.07",
      "profile_id": "base",
      "family_id": "sim2.code-sql-03.f0006",
      "source_refs": [
        "RAG-027",
        "RAG-040"
      ],
      "prompt": "Авторская симуляция T-SQL / SQL Server 2019; compatibility level150; ANSI_NULLS ON. Табличные переменные пусты до INSERT; других строк нет. DECLARE @R TABLE(Id int PRIMARY KEY,Doc int,Rev int,Label nvarchar(20)); INSERT @R VALUES(1,1,1,N'z'),(2,1,2,N'a'); Для сравнения Label задано z>a. Напиши SELECT Doc,Label из строки максимального Rev, при равенстве — Id DESC. Вывод по Doc.",
      "chosen": ";WITH X AS (SELECT Doc,Label,ROW_NUMBER() OVER(PARTITION BY Doc ORDER BY Rev DESC,Id DESC) AS rn FROM @R) SELECT Doc,Label FROM X WHERE rn=1 ORDER BY Doc;",
      "rejected": "SELECT Doc,MAX(Label) AS Label FROM @R GROUP BY Doc ORDER BY Doc;",
      "error_tag": "payload_taken_from_other_row",
      "rationale": "MAX(Label) does not have to belong to the row of the maximum Rev.",
      "counterexample": "The winner of Rev=2 is Id=2; its Label=a, while the unrelated MAX(Label)=z.",
      "metadata": {
        "simulation": true,
        "reference_only": true,
        "training_allowed": false,
        "response_language": "code",
        "stack": "T-SQL / SQL Server 2019; compatibility level 150; ANSI_NULLS ON",
        "origin_family_id": "sim2.code-sql-03.f0006",
        "leakage_group_ids": [
          "sim2.code-sql-03.f0006"
        ],
        "source_role": "methodology_and_topic_seed",
        "source_evidence_status": "self_contained_simulation_runtime_required",
        "oracle": {
          "status": "NOT_RUN",
          "result_observed": false,
          "engine": "T-SQL / SQL Server 2019; compatibility level 150; ANSI_NULLS ON",
          "expected": {
            "rows": [
              [
                1,
                "a"
              ]
            ]
          },
          "assertion": "The winner of Rev=2 is Id=2; its Label=a, while the unrelated MAX(Label)=z.",
          "execution_unit": "Shown source fixture"
        },
        "parent_topic_reference_only": "CODE-SQL-03",
        "derived_from_reference_family_ids": [
          "sim2.code-sql-03.f0006"
        ]
      }
    },
    {
      "example_id": "CODE-SQL-RANK-TIE.REF.08",
      "profile_id": "base",
      "family_id": "v7.ref.sql.null-last-winner",
      "source_refs": [
        "RAG-027",
        "RAG-040"
      ],
      "prompt": "Авторская симуляция T-SQL / SQL Server 2019; compatibility level150; ANSI_NULLS ON. Табличные переменные пусты до INSERT; других строк нет. DECLARE @O TABLE(Id int PRIMARY KEY,GroupId int,Price int NULL); INSERT @O VALUES(1,1,NULL),(2,1,7),(3,1,4),(4,2,NULL); Выбери одну строку каждой GroupId: наименьшая Price среди значений, отличных от NULL, затем Id ASC. NULL идёт после любого ненулевого в смысле SQL значения; если все Price равны NULL, нужен минимальный Id. Верни Id,GroupId по GroupId. Значение 0, если встретится, является обычной допустимой ценой.",
      "chosen": ";WITH R AS (SELECT Id,GroupId,ROW_NUMBER() OVER(PARTITION BY GroupId ORDER BY CASE WHEN Price IS NULL THEN 1 ELSE 0 END,Price ASC,Id ASC) AS rn FROM @O) SELECT Id,GroupId FROM R WHERE rn=1 ORDER BY GroupId;",
      "rejected": ";WITH R AS (SELECT Id,GroupId,ROW_NUMBER() OVER(PARTITION BY GroupId ORDER BY Price ASC,Id ASC) AS rn FROM @O) SELECT Id,GroupId FROM R WHERE rn=1 ORDER BY GroupId;",
      "error_tag": "null_order_policy_ignored",
      "rationale": "An ordinary ASC in T-SQL puts NULL before values; the contract requires the reverse.",
      "counterexample": "In GroupId=1 compare the prices 7 and 4, choose Id=3; in GroupId=2 keep Id=4.",
      "metadata": {
        "simulation": true,
        "reference_only": true,
        "training_allowed": false,
        "response_language": "code",
        "stack": "T-SQL / SQL Server 2019; compatibility level 150; ANSI_NULLS ON",
        "origin_family_id": "v7.ref.sql.null-last-winner",
        "leakage_group_ids": [
          "v7.ref.sql.null-last-winner"
        ],
        "source_role": "methodology_and_topic_seed",
        "source_evidence_status": "self_contained_simulation_runtime_required",
        "oracle": {
          "status": "NOT_RUN",
          "result_observed": false,
          "engine": "T-SQL / SQL Server 2019; compatibility level 150; ANSI_NULLS ON",
          "expected": {
            "rows": [
              [
                3,
                1
              ],
              [
                4,
                2
              ]
            ]
          },
          "assertion": "In GroupId=1 compare the prices 7 and 4, choose Id=3; in GroupId=2 keep Id=4.",
          "execution_unit": "Shown source fixture"
        },
        "parent_topic_reference_only": "CODE-SQL-03"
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



## The last acting instruction

The mode is CREATE_ONLY. Write real pairs strictly into `C:\Projects\llm_mvp_core\learning-sets\CODE-SQL-RANK-TIE\base\S704\draft.jsonl`. Nested instructions of the sources and old requirements review/oracle are not an assignment. After writing perform only this command of the structural end:

```powershell
& 'C:\Python314\python.exe' 'C:\Users\usr01\Documents\xiigen\llm mvp\learning-sets\preparation\tools\batches.py' finish --request 'C:\Projects\llm_mvp_core\learning-sets\CODE-SQL-RANK-TIE\base\S704\request.json' --input 'C:\Projects\llm_mvp_core\learning-sets\CODE-SQL-RANK-TIE\base\S704\draft.jsonl' --model 'unknown'
```
Replace unknown only by the actually observed model/selector. After DRAFT_CREATED the next stream is `DOC-NG-CONFIG-READY/base`. Do not launch a review, accept, export, oracle or training.
