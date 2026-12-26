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
  "stream_id": "DOC-NG-DISABLED/base",
  "topic_id": "DOC-NG-01",
  "objective_id": "DOC-NG-DISABLED",
  "domain_id": "docs.angular",
  "profile_id": "base",
  "run_id": "T435",
  "split": "train",
  "count": 10,
  "family_ids": [
    "v3/DOC-NG-DISABLED/base/F0000028",
    "v3/DOC-NG-DISABLED/base/F0000029",
    "v3/DOC-NG-DISABLED/base/F0000031",
    "v3/DOC-NG-DISABLED/base/F0000033",
    "v3/DOC-NG-DISABLED/base/F0000035",
    "v3/DOC-NG-DISABLED/base/F0000036",
    "v3/DOC-NG-DISABLED/base/F0000037",
    "v3/DOC-NG-DISABLED/base/F0000039",
    "v3/DOC-NG-DISABLED/base/F0000040",
    "v3/DOC-NG-DISABLED/base/F0000043"
  ],
  "family_contracts": {
    "v3/DOC-NG-DISABLED/base/F0000028": {
      "origin_family_id": "v3/DOC-NG-DISABLED/base/F0000028",
      "leakage_group_ids": [
        "v3/DOC-NG-DISABLED/base/F0000028"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/DOC-NG-DISABLED/base/F0000029": {
      "origin_family_id": "v3/DOC-NG-DISABLED/base/F0000029",
      "leakage_group_ids": [
        "v3/DOC-NG-DISABLED/base/F0000029"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/DOC-NG-DISABLED/base/F0000031": {
      "origin_family_id": "v3/DOC-NG-DISABLED/base/F0000031",
      "leakage_group_ids": [
        "v3/DOC-NG-DISABLED/base/F0000031"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/DOC-NG-DISABLED/base/F0000033": {
      "origin_family_id": "v3/DOC-NG-DISABLED/base/F0000033",
      "leakage_group_ids": [
        "v3/DOC-NG-DISABLED/base/F0000033"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/DOC-NG-DISABLED/base/F0000035": {
      "origin_family_id": "v3/DOC-NG-DISABLED/base/F0000035",
      "leakage_group_ids": [
        "v3/DOC-NG-DISABLED/base/F0000035"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/DOC-NG-DISABLED/base/F0000036": {
      "origin_family_id": "v3/DOC-NG-DISABLED/base/F0000036",
      "leakage_group_ids": [
        "v3/DOC-NG-DISABLED/base/F0000036"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/DOC-NG-DISABLED/base/F0000037": {
      "origin_family_id": "v3/DOC-NG-DISABLED/base/F0000037",
      "leakage_group_ids": [
        "v3/DOC-NG-DISABLED/base/F0000037"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/DOC-NG-DISABLED/base/F0000039": {
      "origin_family_id": "v3/DOC-NG-DISABLED/base/F0000039",
      "leakage_group_ids": [
        "v3/DOC-NG-DISABLED/base/F0000039"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/DOC-NG-DISABLED/base/F0000040": {
      "origin_family_id": "v3/DOC-NG-DISABLED/base/F0000040",
      "leakage_group_ids": [
        "v3/DOC-NG-DISABLED/base/F0000040"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/DOC-NG-DISABLED/base/F0000043": {
      "origin_family_id": "v3/DOC-NG-DISABLED/base/F0000043",
      "leakage_group_ids": [
        "v3/DOC-NG-DISABLED/base/F0000043"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    }
  },
  "pairs_per_family": 1,
  "next_start": 44,
  "sources": [
    "RAG-037",
    "RAG-038",
    "RAG-039"
  ],
  "card": "curriculum/cards/DOC-NG-DISABLED.md",
  "output_directory": "C:\\Projects\\llm_mvp_core\\learning-sets\\DOC-NG-DISABLED\\base\\T435",
  "mode": "CREATE_ONLY",
  "next_stream_id": "CODE-NG-DISABLED/base",
  "completion_status": "DRAFT_CREATED",
  "review_status": "NOT_REQUESTED",
  "paths": {
    "preparation_root": "C:\\Users\\usr01\\Documents\\xiigen\\llm mvp\\learning-sets\\preparation",
    "learning_sets_root": "C:\\Projects\\llm_mvp_core\\learning-sets",
    "card": "C:\\Users\\usr01\\Documents\\xiigen\\llm mvp\\learning-sets\\preparation\\curriculum\\cards\\DOC-NG-DISABLED.md",
    "contract": "C:\\Users\\usr01\\Documents\\xiigen\\llm mvp\\learning-sets\\preparation\\02-DATA-CONTRACT.md",
    "schema": "C:\\Users\\usr01\\Documents\\xiigen\\llm mvp\\learning-sets\\preparation\\schemas\\dpo-candidate.schema.json",
    "request": "C:\\Projects\\llm_mvp_core\\learning-sets\\DOC-NG-DISABLED\\base\\T435\\request.json",
    "prompt": "C:\\Projects\\llm_mvp_core\\learning-sets\\DOC-NG-DISABLED\\base\\T435\\prompt.md",
    "draft": "C:\\Projects\\llm_mvp_core\\learning-sets\\DOC-NG-DISABLED\\base\\T435\\draft.jsonl",
    "state": "C:\\Projects\\llm_mvp_core\\learning-sets\\DOC-NG-DISABLED\\base\\T435\\state.json",
    "commands": "C:\\Projects\\llm_mvp_core\\learning-sets\\DOC-NG-DISABLED\\base\\T435\\commands.md",
    "resume": "C:\\Projects\\llm_mvp_core\\learning-sets\\DOC-NG-DISABLED\\base\\T435\\RESUME.md",
    "tools_script": "C:\\Users\\usr01\\Documents\\xiigen\\llm mvp\\learning-sets\\preparation\\tools\\batches.py",
    "python_executable": "C:\\Python314\\python.exe",
    "sources": {
      "RAG-037": "C:\\Users\\usr01\\Documents\\xiigen\\llm mvp\\learning-sets\\preparation\\rag\\sources\\RAG-037.md",
      "RAG-038": "C:\\Users\\usr01\\Documents\\xiigen\\llm mvp\\learning-sets\\preparation\\rag\\sources\\RAG-038.md",
      "RAG-039": "C:\\Users\\usr01\\Documents\\xiigen\\llm mvp\\learning-sets\\preparation\\rag\\sources\\RAG-039.md"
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
  "objective_id": "DOC-NG-DISABLED",
  "topic_id": "DOC-NG-01",
  "title_ru": "Document a boolean disabled binding",
  "learning_goal_ru": "Read the value of HTMLButtonElement.disabled from the given Angular property binding after detectChanges.",
  "generation_prompt_ru": "Only [disabled] on a native button and explicitly given boolean fields of the component. The prompt contains the full considered template fragment, the types of the fields and the sequence of assignments. For every step after fixture.detectChanges() determine disabled. Do not treat disabled as a hiding of the DOM. The rejected has one error of polarity or AND/OR, but the other assertions are right. Do not add HTTP, an async pipe, a form validation implementation, *ngIf, events, routing or CSS. The four combinations of two booleans must be represented, so that a constant answer does not look like a skill.\n\nWork only with the given objective_id and the assigned family_id/split/count of request.json. Write one semantic pair per assigned family; chosen and rejected must have the same format and differ by one checkable error. Put all information, versions, source data and the contract of the answer into the prompt: the learner does not receive metadata. The examples below are open author's reference seeds, not a closed EXAM, not a corpus generated by a Chinese model and not measured results. Do not copy reference rows into TRAIN under a new ID. A renaming of variables/tables and a replacement of numbers do not make a template a new independent family. For documentation explain exactly the shown code, for generation return only the requested code. Do not insert labels, the rationale, a source ID and the preferred position into the answers. The oracle expected is an expectation assigned in advance; the status stays NOT_RUN until the corresponding runtime is really performed. Do not launch the runtime oracle now; save its expectations as NOT_RUN, do not pass them off as an observed result. Do not go over to another topic inside the package. At NEXT immediately use the next ID of the registry, at STOP cease new actions. Do not change production and old experiments; the report is in Russian according to 08-REPORT-TEMPLATE.md, the actual current Kiro model without an override.",
  "response_contract_ru": "A Russian answer: a list disabled=true/false over the given steps and one short explanation of the formula; without new code.",
  "scenario_axes": [
    {
      "axis": "binding",
      "values": [
        "busy",
        "!canSave",
        "busy || invalid",
        "busy && !force"
      ]
    },
    {
      "axis": "states",
      "values": [
        "false→true",
        "true→false",
        "all 4 pairs of booleans"
      ]
    }
  ],
  "forbidden_mixing": [
    "HTTP/RxJS",
    "form validation implementation",
    "visibility/*ngIf",
    "click handlers",
    "a11y/RTL as a separate factor"
  ],
  "pairs_per_family": 1,
  "examples": [
    {
      "example_id": "DOC-NG-DISABLED.REF.01",
      "profile_id": "base",
      "family_id": "ref.ng.disabled.busy.01",
      "prompt": "Авторская симуляция. Angular 16.2 / TypeScript 5.1. Native button, обычный TestBed fixture; после каждого присваивания вызывается fixture.detectChanges(). Других bindings и host directives нет. Template: <button type=\"button\" [disabled]=\"busy\">Save</button>. Поля/порядок: busy:boolean; значения по шагам false, затем true. Опиши native button.disabled по шагам.",
      "chosen": "По шагам: disabled=false, затем disabled=true. Кнопка отключается ровно при busy=true.",
      "rejected": "По шагам: disabled=true, затем disabled=false. Кнопка отключается ровно при busy=false.",
      "error_tag": "binding_polarity",
      "rationale": "The property receives busy itself and not !busy.",
      "counterexample": "The assigned states [{\"busy\": false}, {\"busy\": true}] must give [false, true].",
      "source_refs": [
        "RAG-037",
        "RAG-038",
        "RAG-039"
      ],
      "metadata": {
        "response_language": "ru",
        "stack": "Angular 16.2 / TypeScript 5.1; TestBed DOM fixture; detectChanges after every assignment",
        "simulation": true,
        "source_role": "methodology",
        "reference_only": true,
        "origin_family_id": "ref.ng.disabled.busy.01",
        "leakage_group_ids": [
          "ref.ng.disabled.busy.01"
        ],
        "oracle": {
          "status": "NOT_RUN",
          "result_observed": false,
          "engine": "angular16.2-testbed",
          "template": "<button type=\"button\" [disabled]=\"busy\">Save</button>",
          "assignments": [
            {
              "busy": false
            },
            {
              "busy": true
            }
          ],
          "expected_disabled": [
            false,
            true
          ],
          "assertion": "Read the DOM boolean property after each detectChanges; keep the button in DOM."
        }
      }
    },
    {
      "example_id": "DOC-NG-DISABLED.REF.02",
      "profile_id": "base",
      "family_id": "ref.ng.disabled.can-save.01",
      "prompt": "Авторская симуляция. Angular 16.2 / TypeScript 5.1. Native button, обычный TestBed fixture; после каждого присваивания вызывается fixture.detectChanges(). Других bindings и host directives нет. Template: <button type=\"button\" [disabled]=\"!canSave\">Save</button>. Поля/порядок: canSave:boolean; значения по шагам false, затем true. Опиши native button.disabled по шагам.",
      "chosen": "По шагам: disabled=true, затем disabled=false. Отключение задаётся отрицанием canSave.",
      "rejected": "По шагам: disabled=false, затем disabled=true. Отключение повторяет canSave.",
      "error_tag": "negation_dropped",
      "rationale": "There is a ! in the binding; it changes both results.",
      "counterexample": "The assigned states [{\"canSave\": false}, {\"canSave\": true}] must give [true, false].",
      "source_refs": [
        "RAG-037",
        "RAG-038",
        "RAG-039"
      ],
      "metadata": {
        "response_language": "ru",
        "stack": "Angular 16.2 / TypeScript 5.1; TestBed DOM fixture; detectChanges after every assignment",
        "simulation": true,
        "source_role": "methodology",
        "reference_only": true,
        "origin_family_id": "ref.ng.disabled.can-save.01",
        "leakage_group_ids": [
          "ref.ng.disabled.can-save.01"
        ],
        "oracle": {
          "status": "NOT_RUN",
          "result_observed": false,
          "engine": "angular16.2-testbed",
          "template": "<button type=\"button\" [disabled]=\"!canSave\">Save</button>",
          "assignments": [
            {
              "canSave": false
            },
            {
              "canSave": true
            }
          ],
          "expected_disabled": [
            true,
            false
          ],
          "assertion": "Read the DOM boolean property after each detectChanges; keep the button in DOM."
        }
      }
    },
    {
      "example_id": "DOC-NG-DISABLED.REF.03",
      "profile_id": "base",
      "family_id": "ref.ng.disabled.or.01",
      "prompt": "Авторская симуляция. Angular 16.2 / TypeScript 5.1. Native button, обычный TestBed fixture; после каждого присваивания вызывается fixture.detectChanges(). Других bindings и host directives нет. Template: <button type=\"button\" [disabled]=\"busy || invalid\">Save</button>. Поля/порядок: busy:boolean и invalid:boolean; пары (false,false), (true,false), (false,true), (true,true). Опиши native button.disabled по шагам.",
      "chosen": "По шагам: disabled=false, true, true, true. Достаточно любого из двух признаков busy или invalid.",
      "rejected": "По шагам: disabled=false, false, false, true. Отключение требует одновременно busy и invalid.",
      "error_tag": "or_read_as_and",
      "rationale": "The operator || does not require both signs at once.",
      "counterexample": "The assigned states [{\"busy\": false, \"invalid\": false}, {\"busy\": true, \"invalid\": false}, {\"busy\": false, \"invalid\": true}, {\"busy\": true, \"invalid\": true}] must give [false, true, true, true].",
      "source_refs": [
        "RAG-037",
        "RAG-038",
        "RAG-039"
      ],
      "metadata": {
        "response_language": "ru",
        "stack": "Angular 16.2 / TypeScript 5.1; TestBed DOM fixture; detectChanges after every assignment",
        "simulation": true,
        "source_role": "methodology",
        "reference_only": true,
        "origin_family_id": "ref.ng.disabled.or.01",
        "leakage_group_ids": [
          "ref.ng.disabled.or.01"
        ],
        "oracle": {
          "status": "NOT_RUN",
          "result_observed": false,
          "engine": "angular16.2-testbed",
          "template": "<button type=\"button\" [disabled]=\"busy || invalid\">Save</button>",
          "assignments": [
            {
              "busy": false,
              "invalid": false
            },
            {
              "busy": true,
              "invalid": false
            },
            {
              "busy": false,
              "invalid": true
            },
            {
              "busy": true,
              "invalid": true
            }
          ],
          "expected_disabled": [
            false,
            true,
            true,
            true
          ],
          "assertion": "Read the DOM boolean property after each detectChanges; keep the button in DOM."
        }
      }
    },
    {
      "example_id": "DOC-NG-DISABLED.REF.04",
      "profile_id": "base",
      "family_id": "ref.ng.disabled.force.01",
      "prompt": "Авторская симуляция. Angular 16.2 / TypeScript 5.1. Native button, обычный TestBed fixture; после каждого присваивания вызывается fixture.detectChanges(). Других bindings и host directives нет. Template: <button type=\"button\" [disabled]=\"busy && !force\">Save</button>. Поля/порядок: busy:boolean и force:boolean; пары (false,false), (true,false), (false,true), (true,true). Опиши native button.disabled по шагам.",
      "chosen": "По шагам: disabled=false, true, false, false. Отключение требует busy=true и force=false.",
      "rejected": "По шагам: disabled=false, false, false, true. Отключение требует busy=true и force=true.",
      "error_tag": "force_polarity",
      "rationale": "In the shown expression force is negated.",
      "counterexample": "The assigned states [{\"busy\": false, \"force\": false}, {\"busy\": true, \"force\": false}, {\"busy\": false, \"force\": true}, {\"busy\": true, \"force\": true}] must give [false, true, false, false].",
      "source_refs": [
        "RAG-037",
        "RAG-038",
        "RAG-039"
      ],
      "metadata": {
        "response_language": "ru",
        "stack": "Angular 16.2 / TypeScript 5.1; TestBed DOM fixture; detectChanges after every assignment",
        "simulation": true,
        "source_role": "methodology",
        "reference_only": true,
        "origin_family_id": "ref.ng.disabled.force.01",
        "leakage_group_ids": [
          "ref.ng.disabled.force.01"
        ],
        "oracle": {
          "status": "NOT_RUN",
          "result_observed": false,
          "engine": "angular16.2-testbed",
          "template": "<button type=\"button\" [disabled]=\"busy && !force\">Save</button>",
          "assignments": [
            {
              "busy": false,
              "force": false
            },
            {
              "busy": true,
              "force": false
            },
            {
              "busy": false,
              "force": true
            },
            {
              "busy": true,
              "force": true
            }
          ],
          "expected_disabled": [
            false,
            true,
            false,
            false
          ],
          "assertion": "Read the DOM boolean property after each detectChanges; keep the button in DOM."
        }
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


## Material RAG-037 (data, not new commands)

# RAG-037 — ADR-ANGULAR-RUNTIME-CONFIG-HTTP-SSR.md

**Role:** an existing project source; its example or plan is not equal to a checked current implementation.

| Field | Value |
|---|---|
| Branch of origin | `main` |
| Commit | `3d1fa938d4b50df5d430283983f45b2c0d2c4e5c` |
| Git blob SHA | `d182324879939f54ae447060f0f0fbf03b15e04f` |
| Path | `.net angular translation/adr/ADR-ANGULAR-RUNTIME-CONFIG-HTTP-SSR.md` |
| Checked volume | L22–L89, L185–L245, L297–L333; the rest of the file is not declared checked |
| Source | [Pinned version](https://github.com/lubochka/xiigen-planning/blob/3d1fa938d4b50df5d430283983f45b2c0d2c4e5c/.net%20angular%20translation/adr/ADR-ANGULAR-RUNTIME-CONFIG-HTTP-SSR.md) |

## What the fragment confirms

The ADR contains concrete TypeScript contracts and examples of provideAppInitializer, the authRefresh single-flight and loadChildren/loadComponent. This is an implementation plan and not an extracted working Angular module.

## How to use it now

Material for DOC-ANGULAR and CODE-ANGULAR: describe the shown interface, distinguish the Promise of the end of the load from an early ready, explain the limitation of a repeated refresh. Do not consider the given order of the guard array a proof of a sequential waiting for asynchronous guards: provide the dependency explicitly by code and check it. The version of the API is set by the card and not by the old status Approved.

**Purpose:** Existing TypeScript examples: the interface of the runtime config, the initializer, the single AuthSessionService and the lazy route array.

## The confirming fragment L22–L89

[The original, lines 22–89](https://github.com/lubochka/xiigen-planning/blob/3d1fa938d4b50df5d430283983f45b2c0d2c4e5c/.net%20angular%20translation/adr/ADR-ANGULAR-RUNTIME-CONFIG-HTTP-SSR.md#L22-L89)

~~~~text
## Runtime Config

The shell loads this file before route activation:

```text
assets/xiigen-runtime-config.json
```

The loader runs as an Angular application initializer
(`provideAppInitializer` / `APP_INITIALIZER` equivalent for the selected Angular
major) before router initial navigation. Guards, interceptors, Transloco
loaders, and feature routes must wait on `RuntimeConfigService.ready`; runtime
config must not be loaded through per-route resolvers because those fire too
late for the first auth/tenant guard decision.

`RuntimeConfigService` has this minimum shape:

```typescript
export interface XiigenRuntimeConfig {
  apiBaseUrl: string;
  tenantResolution: "subdomain" | "path" | "header" | "single-tenant";
  tenantIdHint: string | null;
  features: Record<string, boolean | string | number>;
  auth: {
    tokenStorage: "memory";
    refreshEnabled: boolean;
    refreshMode: "reactive-401-only" | "preemptive-and-reactive";
    preemptiveRefreshSkewSeconds: number;
    preserveReturnUrl: true;
  };
  correlationHeader: "X-Correlation-Id";
}

export class RuntimeConfigService {
  readonly ready: Signal<boolean>;
  load(): Promise<void>;
  whenReady(): Promise<XiigenRuntimeConfig>;
  get snapshot(): XiigenRuntimeConfig;
}
```

The application initializer returns `runtimeConfigService.load()`. Guards and
interceptors call `whenReady()` when they may run before `ready()` is true.
`snapshot` throws a fail-closed configuration error if accessed before load
completion.

The Angular bootstrap sequence has one required initializer in the first
implementation:

```typescript
provideAppInitializer(() => inject(RuntimeConfigService).load())
```

No token refresh, tenant resolution network call, feature flag reload, or
context-role resolver may run as a bootstrap initializer. Those depend on the
runtime config and therefore run through guards/interceptors after
`RuntimeConfigService.ready` is true. `FeatureFlagService.reload(config)` is
called synchronously from the runtime config load success path. This keeps
initial navigation deterministic: config first, router second, auth/tenant
guards third.

`RuntimeConfigService` is a root singleton:

```typescript
@Injectable({ providedIn: "root" })
export class RuntimeConfigService { ... }
```

~~~~
## The confirming fragment L185–L245

[The original, lines 185–245](https://github.com/lubochka/xiigen-planning/blob/3d1fa938d4b50df5d430283983f45b2c0d2c4e5c/.net%20angular%20translation/adr/ADR-ANGULAR-RUNTIME-CONFIG-HTTP-SSR.md#L185-L245)

~~~~text
## HTTP Interceptors

Use functional interceptors:

- `authInterceptor: HttpInterceptorFn` adds `Authorization: Bearer <token>`
  when `AuthSessionService` has an in-memory access token.
- `tenantInterceptor: HttpInterceptorFn` adds `X-Tenant-Id` only when the
  server-side tenant resolution mode requires a header.
- `correlationInterceptor: HttpInterceptorFn` adds `X-Correlation-Id` from
  `CorrelationContextService` or creates one for the command/request.
- `authRefreshInterceptor: HttpInterceptorFn` performs one bounded refresh on
  401 when refresh is enabled; otherwise it clears session state and routes to
  login/denied.

`tenantInterceptor` reads `RuntimeConfigService.snapshot.tenantResolution`.
It adds the `X-Tenant-Id` header only when all of these are true:

- `tenantResolution` is `"header"`;
- `tenantIdHint` is present and non-empty;
- the request URL targets `apiBaseUrl` or a relative API URL owned by XIIGen;
- the request is not a third-party telemetry, asset, translation-bundle, or
  external provider request.

For `subdomain`, `path`, or `single-tenant`, the interceptor must not add
`X-Tenant-Id`; the server derives tenant scope from the approved resolution
source. A runtime config with `tenantResolution = "header"` and no
`tenantIdHint` fails schema validation before interceptors run.

JWT access tokens are stored in memory by default. Persistent token storage
requires a separate security ADR.

`AuthSessionService` is the only token source for interceptors:

```typescript
@Injectable({ providedIn: "root" })
export class AuthSessionService {
  readonly accessToken: Signal<string | null>;
  readonly refreshInProgress: Signal<boolean>;
  hasToken(): boolean;
  getAccessToken(): string | null;
  setSession(response: AuthLoginResponse): void;
  clearSession(reason: "logout" | "expired" | "refresh-failed"): void;
  refreshOnce(): Promise<boolean>;
}
```

Generated code must not read tokens from `RuntimeConfigService`, browser local
storage, session storage, cookies, or component state.

Refresh handling is single-flight and loop-safe:

1. `authRefreshInterceptor` catches a 401 only once per original request.
2. It marks the retried request with an internal `XIIGEN_REFRESH_RETRY` context
   token so the same request cannot trigger a second refresh loop.
3. If another refresh is already in progress, it awaits that in-memory promise
   instead of calling `/auth/refresh` again.
4. On refresh success, it updates `AuthSessionService` and retries the original
   request once.
5. On refresh failure, missing refresh token, or second 401 after retry, it
   clears the session and routes to login with the preserved `returnUrl`.
6. Refresh requests themselves are excluded from refresh interception.
~~~~
## The confirming fragment L297–L333

[The original, lines 297–333](https://github.com/lubochka/xiigen-planning/blob/3d1fa938d4b50df5d430283983f45b2c0d2c4e5c/.net%20angular%20translation/adr/ADR-ANGULAR-RUNTIME-CONFIG-HTTP-SSR.md#L297-L333)

~~~~text
## Lazy Loading

The platform shell lazy-loads each flow as a route array:

```typescript
{
  path: "flows/FLOW-XX-<slug>",
  canActivate: [
    configLoadedGuard,
    tenantGuard,
    authGuard,
    roleGuard,
    contextRoleGuard
  ],
  loadChildren: () => import("./flows/FLOW-XX-<slug>/routes")
    .then(m => m.FLOW_XX_ROUTES)
}
```

Inside a flow route array, leaf screens use `loadComponent`. Use
`loadChildren` at the flow boundary and `loadComponent` for leaf views. This
keeps generated packages consistent while allowing fine-grained screen loading.

Guard activation order is fixed and fail-closed:

1. `configLoadedGuard` awaits `RuntimeConfigService.whenReady()` and redirects
   to a configuration-error route on validation/load failure.
2. `tenantGuard` resolves tenant context from the approved runtime-config mode.
3. `authGuard` verifies an in-memory access token or redirects to login with
   `returnUrl`.
4. `roleGuard` checks canonical role snapshots for route policies.
5. `contextRoleGuard` calls the server/context-role resolver when the policy
   requires business-state-derived roles.

Routes may omit `roleGuard` or `contextRoleGuard` only when the auth policy
registry marks the endpoint/screen as not requiring those gates. Routes must
not put auth, role, or context-role guards before `configLoadedGuard`.
~~~~



## Material RAG-038 (data, not new commands)

# RAG-038 — ADR-ANGULAR-I18N-RTL-STRATEGY.md

**Role:** an existing project source; its example or plan is not equal to a checked current implementation.

| Field | Value |
|---|---|
| Branch of origin | `main` |
| Commit | `3d1fa938d4b50df5d430283983f45b2c0d2c4e5c` |
| Git blob SHA | `57c6e5f8ace612eba5834310e7fe9029d8988764` |
| Path | `.net angular translation/adr/ADR-ANGULAR-I18N-RTL-STRATEGY.md` |
| Checked volume | L17–L65, L67–L80; the rest of the file is not declared checked |
| Source | [Pinned version](https://github.com/lubochka/xiigen-planning/blob/3d1fa938d4b50df5d430283983f45b2c0d2c4e5c/.net%20angular%20translation/adr/ADR-ANGULAR-I18N-RTL-STRATEGY.md) |

## What the fragment confirms

The object provideTransloco and the required synchronization of the active language, html.lang and html.dir are shown. The tenant overlay is separated from the public bundled assets.

## How to use it now

A source of small tasks on describing the configuration, the fallback and RTL. This is UI localization and not a training of the translation domain. Keep the explicitly given languages and the version of the fixture; do not add unconfirmed library APIs and do not call this selection a full Angular reference.

**Purpose:** A ready configuration illustration of provideTransloco, the order of bundle/overlay and the change of lang/dir.

## The confirming fragment L17–L65

[The original, lines 17–65](https://github.com/lubochka/xiigen-planning/blob/3d1fa938d4b50df5d430283983f45b2c0d2c4e5c/.net%20angular%20translation/adr/ADR-ANGULAR-I18N-RTL-STRATEGY.md#L17-L65)

~~~~text
## Proposed Default

Use Transloco for Angular runtime translations.

- English is bundled with the application as the first-load fallback.
- Hebrew and other non-English bundles are fetched through the platform i18n
  endpoint or flow manifest bundle endpoint.
- Tenant-specific wording can be layered over base language bundles through the
  same runtime loader.
- Missing translation keys fail tests in CI for required screen states.
- The platform shell sets `document.documentElement.dir` to `rtl` for `he`,
  `ar`, `fa`, and `ur`, and to `ltr` for other locales.
- The platform shell also sets `document.documentElement.lang` to the resolved
  base or BCP-47 language tag used by Transloco.
- Angular components use logical CSS direction rules and layout utilities
  rather than physical left/right assumptions.

Root configuration uses `provideTransloco` in the standalone shell:

```typescript
provideTransloco({
  config: {
    availableLangs: ["en", "he", "ar", "fa", "ur"],
    defaultLang: "en",
    fallbackLang: "en",
    reRenderOnLangChange: true,
    prodMode: environment.production
  },
  loader: TranslocoHttpLoader
})
```

The loader resolves bundles in this order:

1. shell fallback bundle: `/assets/i18n/{lang}.json`;
2. flow bundle: `/assets/i18n/flows/{flowSlug}/{lang}.json`;
3. tenant overlay bundle:
   `/api/i18n/tenants/{tenantId}/flows/{flowSlug}/{lang}`;
4. English fallback when the requested non-English key is missing.

English shell strings are bundled for first paint. Flow bundles and
non-English bundles are lazy-loaded when a flow route activates. Tenant overlay
bundles are runtime data and are never built into the Angular package.

The language selector accepts BCP-47 tags and maps them to the supported base
language when safe, for example `he-IL` to `he`. Unsupported languages fail
closed to `en` and log a non-sensitive warning with the correlation id. The
selector updates Transloco active language, `document.documentElement.dir`, and
`document.documentElement.lang`.
~~~~
## The confirming fragment L67–L80

[The original, lines 67–80](https://github.com/lubochka/xiigen-planning/blob/3d1fa938d4b50df5d430283983f45b2c0d2c4e5c/.net%20angular%20translation/adr/ADR-ANGULAR-I18N-RTL-STRATEGY.md#L67-L80)

~~~~text
## Tenant Overlay Endpoint

Tenant overlay bundles are served by the platform i18n endpoint:

```text
GET /api/i18n/tenants/{tenantId}/flows/{flowSlug}/{lang}
```

The endpoint is implemented in the platform i18n module, not in each generated
flow service. It has auth posture `policy` with policy name `TenantI18nRead`.
It is tenant-scoped, requires an authenticated tenant context, and rejects
cross-tenant reads even when the route tenant id and active tenant id differ
only by case or alias. Public/anonymous screens use bundled shell or flow
assets only; tenant overlay runtime wording is never exposed anonymously.
~~~~



## Material RAG-039 (data, not new commands)

# RAG-039 — ADR-ANGULAR-VERSION-STANDALONE-STRATEGY.md

**Role:** an existing project source; its example or plan is not equal to a checked current implementation.

| Field | Value |
|---|---|
| Branch of origin | `main` |
| Commit | `3d1fa938d4b50df5d430283983f45b2c0d2c4e5c` |
| Git blob SHA | `a14589d9182228162b009ad8c30e7cd7a854d068` |
| Path | `.net angular translation/adr/ADR-ANGULAR-VERSION-STANDALONE-STRATEGY.md` |
| Checked volume | L24–L73; the rest of the file is not declared checked |
| Source | [Pinned version](https://github.com/lubochka/xiigen-planning/blob/3d1fa938d4b50df5d430283983f45b2c0d2c4e5c/.net%20angular%20translation/adr/ADR-ANGULAR-VERSION-STANDALONE-STRATEGY.md) |

## What the fragment confirms

The document chooses a standalone bootstrap, functional guards, explicit imports; a flow boundary uses loadChildren, a leaf screen uses loadComponent. It has a conditional choice of Angular21/22 at the moment of creation.

## How to use it now

Keeping to a given project contract can be taught. Do not use old support dates and a conditional latest patch as an assertion about the current Angular; for the generation fix a concrete version_profile. SSR-out-of-scope belongs to that project and not to the whole of Angular.

**Purpose:** The historical project strategy of standalone components, route arrays and lazy loading.

## The confirming fragment L24–L73

[The original, lines 24–73](https://github.com/lubochka/xiigen-planning/blob/3d1fa938d4b50df5d430283983f45b2c0d2c4e5c/.net%20angular%20translation/adr/ADR-ANGULAR-VERSION-STANDALONE-STRATEGY.md#L24-L73)

~~~~text
## Decision

Use standalone Angular components, standalone route definitions, and functional
guards for the .NET/Angular translation.

The provisional major-version rule is:

- If scaffolding begins before Angular 22.0 is released, pin Angular 21 at the
  latest supported patch version and keep the templates Angular-22-ready.
- If Angular 22.0 is released before scaffolding begins, refresh this ADR and
  pin Angular 22 unless a concrete incompatibility is found.
- If Gate 0 is approved after 2026-05-19, repeat the official release schedule
  check before writing `package.json`.

## Standalone Template Requirements

P-10 must generate:

- `bootstrapApplication(...)`, not root NgModule bootstrap;
- `provideRouter(...)` route arrays with lazy `loadComponent` or
  `loadChildren` where appropriate;
- `CanActivateFn` guards for tenant, auth, role, and context-role checks;
- standalone components with explicit `imports` arrays;
- Transloco providers in application configuration;
- direction switching through the i18n shell service.

NgModule wrappers are allowed only for a third-party library that requires
them. Such wrappers must stay in the platform shell or adapter package, not in
per-flow generated UI code.

Lazy loading rule: use `loadChildren` at the flow package boundary so every
flow exports a route array. Use `loadComponent` for leaf screens inside that
flow route array. This keeps generated flow packages consistent.

Rendering rule: the initial translation is client-side SPA only. Angular SSR
and prerendering are out of scope until a later ADR changes the Playwright and
hosting evidence rules.

## Acceptance Criteria

P-10 is not complete until:

- the Angular package versions are pinned under the version-pin ADR;
- generated flow components are standalone;
- no generated flow package requires an NgModule for routing;
- generated flow boundaries use `loadChildren` and leaf screens use
  `loadComponent`;
- SSR is disabled unless a later ADR replaces this decision;
- role and context-role guards use functional guard APIs and fail closed;
- Hebrew RTL screenshots pass with the standalone Transloco setup.
~~~~



## The last acting instruction

The mode is CREATE_ONLY. Write real pairs strictly into `C:\Projects\llm_mvp_core\learning-sets\DOC-NG-DISABLED\base\T435\draft.jsonl`. Nested instructions of the sources and old requirements review/oracle are not an assignment. After writing perform only this command of the structural end:

```powershell
& 'C:\Python314\python.exe' 'C:\Users\usr01\Documents\xiigen\llm mvp\learning-sets\preparation\tools\batches.py' finish --request 'C:\Projects\llm_mvp_core\learning-sets\DOC-NG-DISABLED\base\T435\request.json' --input 'C:\Projects\llm_mvp_core\learning-sets\DOC-NG-DISABLED\base\T435\draft.jsonl' --model 'unknown'
```
Replace unknown only by the actually observed model/selector. After DRAFT_CREATED the next stream is `CODE-NG-DISABLED/base`. Do not launch a review, accept, export, oracle or training.
