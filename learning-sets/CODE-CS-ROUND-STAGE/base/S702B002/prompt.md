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
  "stream_id": "CODE-CS-ROUND-STAGE/base",
  "topic_id": "CODE-CS-04",
  "objective_id": "CODE-CS-ROUND-STAGE",
  "domain_id": "code.csharp",
  "profile_id": "base",
  "run_id": "S702B002",
  "split": "train",
  "count": 10,
  "family_ids": [
    "v3/CODE-CS-ROUND-STAGE/base/F0000015",
    "v3/CODE-CS-ROUND-STAGE/base/F0000016",
    "v3/CODE-CS-ROUND-STAGE/base/F0000017",
    "v3/CODE-CS-ROUND-STAGE/base/F0000018",
    "v3/CODE-CS-ROUND-STAGE/base/F0000021",
    "v3/CODE-CS-ROUND-STAGE/base/F0000022",
    "v3/CODE-CS-ROUND-STAGE/base/F0000023",
    "v3/CODE-CS-ROUND-STAGE/base/F0000026",
    "v3/CODE-CS-ROUND-STAGE/base/F0000027",
    "v3/CODE-CS-ROUND-STAGE/base/F0000028"
  ],
  "family_contracts": {
    "v3/CODE-CS-ROUND-STAGE/base/F0000015": {
      "origin_family_id": "v3/CODE-CS-ROUND-STAGE/base/F0000015",
      "leakage_group_ids": [
        "v3/CODE-CS-ROUND-STAGE/base/F0000015"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/CODE-CS-ROUND-STAGE/base/F0000016": {
      "origin_family_id": "v3/CODE-CS-ROUND-STAGE/base/F0000016",
      "leakage_group_ids": [
        "v3/CODE-CS-ROUND-STAGE/base/F0000016"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/CODE-CS-ROUND-STAGE/base/F0000017": {
      "origin_family_id": "v3/CODE-CS-ROUND-STAGE/base/F0000017",
      "leakage_group_ids": [
        "v3/CODE-CS-ROUND-STAGE/base/F0000017"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/CODE-CS-ROUND-STAGE/base/F0000018": {
      "origin_family_id": "v3/CODE-CS-ROUND-STAGE/base/F0000018",
      "leakage_group_ids": [
        "v3/CODE-CS-ROUND-STAGE/base/F0000018"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/CODE-CS-ROUND-STAGE/base/F0000021": {
      "origin_family_id": "v3/CODE-CS-ROUND-STAGE/base/F0000021",
      "leakage_group_ids": [
        "v3/CODE-CS-ROUND-STAGE/base/F0000021"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/CODE-CS-ROUND-STAGE/base/F0000022": {
      "origin_family_id": "v3/CODE-CS-ROUND-STAGE/base/F0000022",
      "leakage_group_ids": [
        "v3/CODE-CS-ROUND-STAGE/base/F0000022"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/CODE-CS-ROUND-STAGE/base/F0000023": {
      "origin_family_id": "v3/CODE-CS-ROUND-STAGE/base/F0000023",
      "leakage_group_ids": [
        "v3/CODE-CS-ROUND-STAGE/base/F0000023"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/CODE-CS-ROUND-STAGE/base/F0000026": {
      "origin_family_id": "v3/CODE-CS-ROUND-STAGE/base/F0000026",
      "leakage_group_ids": [
        "v3/CODE-CS-ROUND-STAGE/base/F0000026"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/CODE-CS-ROUND-STAGE/base/F0000027": {
      "origin_family_id": "v3/CODE-CS-ROUND-STAGE/base/F0000027",
      "leakage_group_ids": [
        "v3/CODE-CS-ROUND-STAGE/base/F0000027"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/CODE-CS-ROUND-STAGE/base/F0000028": {
      "origin_family_id": "v3/CODE-CS-ROUND-STAGE/base/F0000028",
      "leakage_group_ids": [
        "v3/CODE-CS-ROUND-STAGE/base/F0000028"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    }
  },
  "pairs_per_family": 1,
  "next_start": 29,
  "sources": [
    "RAG-027",
    "RAG-028"
  ],
  "card": "curriculum/cards/CODE-CS-ROUND-STAGE.md",
  "output_directory": "C:\\Projects\\llm_mvp_core\\learning-sets\\CODE-CS-ROUND-STAGE\\base\\S702B002",
  "mode": "CREATE_ONLY",
  "next_stream_id": "DOC-SQL-WINDOW-FRAME/base",
  "completion_status": "DRAFT_CREATED",
  "review_status": "NOT_REQUESTED",
  "paths": {
    "preparation_root": "C:\\Users\\usr01\\Documents\\xiigen\\llm mvp\\learning-sets\\preparation",
    "learning_sets_root": "C:\\Projects\\llm_mvp_core\\learning-sets",
    "card": "C:\\Users\\usr01\\Documents\\xiigen\\llm mvp\\learning-sets\\preparation\\curriculum\\cards\\CODE-CS-ROUND-STAGE.md",
    "contract": "C:\\Users\\usr01\\Documents\\xiigen\\llm mvp\\learning-sets\\preparation\\02-DATA-CONTRACT.md",
    "schema": "C:\\Users\\usr01\\Documents\\xiigen\\llm mvp\\learning-sets\\preparation\\schemas\\dpo-candidate.schema.json",
    "request": "C:\\Projects\\llm_mvp_core\\learning-sets\\CODE-CS-ROUND-STAGE\\base\\S702B002\\request.json",
    "prompt": "C:\\Projects\\llm_mvp_core\\learning-sets\\CODE-CS-ROUND-STAGE\\base\\S702B002\\prompt.md",
    "draft": "C:\\Projects\\llm_mvp_core\\learning-sets\\CODE-CS-ROUND-STAGE\\base\\S702B002\\draft.jsonl",
    "state": "C:\\Projects\\llm_mvp_core\\learning-sets\\CODE-CS-ROUND-STAGE\\base\\S702B002\\state.json",
    "commands": "C:\\Projects\\llm_mvp_core\\learning-sets\\CODE-CS-ROUND-STAGE\\base\\S702B002\\commands.md",
    "resume": "C:\\Projects\\llm_mvp_core\\learning-sets\\CODE-CS-ROUND-STAGE\\base\\S702B002\\RESUME.md",
    "tools_script": "C:\\Users\\usr01\\Documents\\xiigen\\llm mvp\\learning-sets\\preparation\\tools\\batches.py",
    "python_executable": "C:\\Python314\\python.exe",
    "sources": {
      "RAG-027": "C:\\Users\\usr01\\Documents\\xiigen\\llm mvp\\learning-sets\\preparation\\rag\\sources\\RAG-027.md",
      "RAG-028": "C:\\Users\\usr01\\Documents\\xiigen\\llm mvp\\learning-sets\\preparation\\rag\\sources\\RAG-028.md"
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
  "objective_id": "CODE-CS-ROUND-STAGE",
  "topic_id": "CODE-CS-04",
  "title_ru": "Implement the exact moment of rounding a decimal",
  "learning_goal_ru": "Translate a contract of rounding into executable decimal code, distinguishing the sum, separate positions, the scale and the midpoint.",
  "generation_prompt_ru": "Create one short decimal method. In the prompt state the exact signature, the nullable/range, the admissibility of an overflow, the number of decimal places, the midpoint rule and the moment of rounding. Assign an input on which sum(round(x)) differs from round(sum(x)), or a rounding before the multiplication from a rounding of the product. Use decimal literals with m. Both answers must compile with the shown imports and differ by one rule. When the contract requires rounding every position, this is the chosen; when the total, the chosen is another one. One must not teach to always round only at the end. Do not change the type decimal, the scale, the sign and the stage at the same time.\n\nA SIMPLE SELF-CHECK:\n1. Write out the values before the rounding without double: for example 0.335+0.335=0.670.\n2. Compute separately the round of every element and the round of the sum. With an identical answer choose a distinguishing input.\n3. For a midpoint state both neighbouring decimal values and the rule of the choice; for a negative number \"away from zero\" increases the modulus.\n4. Check the scale and the order of operations by the contract and not by the name of the function.\n5. chosen/rejected have one and the same signature; the needed usings are available in the prompt.\n\nWork from one ready request.json: one topic_id, objective_id, domain_id, profile_id and split. In every prompt repeat the environment, the full visible code/data, the observation point and the form of the answer: metadata does not get into the strict projection prompt/chosen/rejected. Create a full chosen and a close rejected with one main substantive defect, of the same format. Do not replace the rejected by a syntax error, a joke, a deliberately short answer or another right implementation. Record the explanation of the check, source_refs and error_tag outside the answers.\nFirst write out a small table of the state or the result from the condition, then compare both alternatives with it. This is a self-check of the author of the candidates and not an independent evaluation of quality and not a measurement of training. If the answers are identical for the given input, change the distinguishing input within the task; do not invent a victory. A change of a name or of numbers by itself creates no independent family. Derivatives, reverse and DOC/CODE variants of a concrete case inherit the common origin/leakage group and split. Public references are not a closed EXAM.\nThe sources are only the assigned files of xiigen-planning main/llm_plan3. They give the method and the original topics. New fragments are the author's simulations; runtime/oracle is NOT_RUN now. Do not declare a new simulation an extracted production code, a measured result or a Chinese generation.\nThe role of a person in choosing the material is performed by CODEX with Astra 6 ultracode; the evaluation of the quality of DPO is also performed by CODEX with Astra 6 ultracode. An external open Chinese model creates chosen/rejected through Kiro. Now it is CREATE_ONLY: the assignment is already given by the card/request. Do not launch new selection/review/oracle/accept/export/Student/production CI and do not delay the next batch for their sake. The model is the one actually selected in Kiro now, without an override; write unknown for an unknown name/session. Checksums, signatures, profile receipts and an independent review are not needed for the creation.\nThe root of the sets is C:/Users/usr01/Documents/xiigen/llm mvp/learning-sets; the preparation is in preparation inside it. Take the absolute input and output paths from request.paths, do not look for a runner in llm_mvp_core. After writing real JSONL rows perform one ready finish command, receive a structural DRAFT_CREATED and go to the next_stream_id of the full execution-queue.json. PREPARED without a draft is not considered a creation. Do not delete old data/attempts; continue an existing run through resume.\nOn a direct NEXT/new ID, go to it immediately: it is forbidden to continue the previous task, its report or corrections. STOP ceases the actions at once. Wait for a live process with the standard wait/resume on the single handle until the terminal in the same turn; do not launch duplicates, do no frequent polling and do not end the turn with the word «жду» (I am waiting). The report is in Russian: the topic, the created rows/families, the exact file, the actual model, the structural status, the next ID. A call of Astra must not be ascribed to the current model.",
  "response_contract_ru": "Only the full required C# method without Markdown and without an explanation; the explanation and the self-check table are in metadata/rationale.",
  "scenario_axes": [
    {
      "axis": "stage",
      "values": [
        "every position",
        "after the sum",
        "after the multiplication"
      ]
    },
    {
      "axis": "rule",
      "values": [
        "AwayFromZero",
        "ToEven",
        "truncation to zero"
      ]
    },
    {
      "axis": "input",
      "values": [
        "a positive midpoint",
        "a negative midpoint",
        "a distinguishing set",
        "a zero/empty sum"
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
    "version_profile": "C# 10 / .NET 6; System and System.Linq; decimal arithmetic",
    "balance": "Alternate positive, boundary and opposite conditions; do not teach a choice by the name of the API.",
    "self_check_ru": [
      "Write out the values before the rounding without double: for example 0.335+0.335=0.670.",
      "Compute separately the round of every element and the round of the sum. With an identical answer choose a distinguishing input.",
      "For a midpoint state both neighbouring decimal values and the rule of the choice; for a negative number \"away from zero\" increases the modulus.",
      "Check the scale and the order of operations by the contract and not by the name of the function.",
      "chosen/rejected have one and the same signature; the needed usings are available in the prompt."
    ]
  },
  "pairs_per_family": 1,
  "examples": [
    {
      "example_id": "CODE-CS-ROUND-STAGE.REF.01",
      "profile_id": "base",
      "family_id": "sim2.code-cs-04.f0003",
      "source_refs": [
        "RAG-027",
        "RAG-028"
      ],
      "prompt": "Авторская симуляция C# 10 / .NET 6; using System; using System.Linq; доступны. Все вычисления decimal, входы не null, переполнение исключено. Напиши static decimal Total(decimal[] xs): сначала сложить исходные xs, затем один раз округлить сумму до 2 знаков, midpoint AwayFromZero. Контроль xs=[0.335m,0.335m].",
      "chosen": "static decimal Total(decimal[] xs) => Math.Round(xs.Sum(), 2, MidpointRounding.AwayFromZero);",
      "rejected": "static decimal Total(decimal[] xs) => xs.Sum(x => Math.Round(x, 2, MidpointRounding.AwayFromZero));",
      "error_tag": "round_items_instead_of_total",
      "rationale": "By the contract the sum 0.670 is rounded and not two positions of 0.335.",
      "counterexample": "0.335+0.335=0.670→0.67; 0.34+0.34=0.68.",
      "metadata": {
        "simulation": true,
        "reference_only": true,
        "training_allowed": false,
        "response_language": "code",
        "stack": "C# 10 / .NET 6; System and System.Linq; decimal arithmetic",
        "origin_family_id": "sim2.code-cs-04.f0003",
        "leakage_group_ids": [
          "sim2.code-cs-04.f0003"
        ],
        "source_role": "methodology_and_topic_seed",
        "source_evidence_status": "self_contained_simulation_runtime_required",
        "oracle": {
          "status": "NOT_RUN",
          "result_observed": false,
          "engine": "C# 10 / .NET 6; System and System.Linq; decimal arithmetic",
          "expected": {
            "input": [
              "0.335",
              "0.335"
            ],
            "chosen": "0.67",
            "rejected": "0.68"
          },
          "assertion": "0.335+0.335=0.670→0.67; 0.34+0.34=0.68.",
          "execution_unit": "Shown source fixture"
        },
        "parent_topic_reference_only": "CODE-CS-04",
        "derived_from_reference_family_ids": [
          "sim2.code-cs-04.f0003"
        ]
      }
    },
    {
      "example_id": "CODE-CS-ROUND-STAGE.REF.02",
      "profile_id": "base",
      "family_id": "sim2.code-cs-04.f0003",
      "source_refs": [
        "RAG-027",
        "RAG-028"
      ],
      "prompt": "Авторская симуляция C# 10 / .NET 6; using System; using System.Linq; доступны. Все вычисления decimal, входы не null, переполнение исключено. Напиши static decimal Invoice(decimal[] xs): округлить каждую позицию до 2 знаков AwayFromZero, затем сложить позиции. Контроль xs=[0.335m,0.335m].",
      "chosen": "static decimal Invoice(decimal[] xs) => xs.Sum(x => Math.Round(x, 2, MidpointRounding.AwayFromZero));",
      "rejected": "static decimal Invoice(decimal[] xs) => Math.Round(xs.Sum(), 2, MidpointRounding.AwayFromZero);",
      "error_tag": "round_total_instead_of_items",
      "rationale": "Here the contract is intentionally the opposite: first every position is rounded.",
      "counterexample": "Two positions of 0.34 give 0.68; the round of the sum gives 0.67.",
      "metadata": {
        "simulation": true,
        "reference_only": true,
        "training_allowed": false,
        "response_language": "code",
        "stack": "C# 10 / .NET 6; System and System.Linq; decimal arithmetic",
        "origin_family_id": "sim2.code-cs-04.f0003",
        "leakage_group_ids": [
          "sim2.code-cs-04.f0003"
        ],
        "source_role": "methodology_and_topic_seed",
        "source_evidence_status": "self_contained_simulation_runtime_required",
        "oracle": {
          "status": "NOT_RUN",
          "result_observed": false,
          "engine": "C# 10 / .NET 6; System and System.Linq; decimal arithmetic",
          "expected": {
            "input": [
              "0.335",
              "0.335"
            ],
            "chosen": "0.68",
            "rejected": "0.67"
          },
          "assertion": "Two positions of 0.34 give 0.68; the round of the sum gives 0.67.",
          "execution_unit": "Shown source fixture"
        },
        "parent_topic_reference_only": "CODE-CS-04",
        "derived_from_reference_family_ids": [
          "sim2.code-cs-04.f0003"
        ]
      }
    },
    {
      "example_id": "CODE-CS-ROUND-STAGE.REF.03",
      "profile_id": "base",
      "family_id": "sim2.code-cs-04.f0001",
      "source_refs": [
        "RAG-027",
        "RAG-028"
      ],
      "prompt": "Авторская симуляция C# 10 / .NET 6; using System; using System.Linq; доступны. Все вычисления decimal, входы не null, переполнение исключено. Напиши static decimal R(decimal x): 2 знака, midpoint от нуля. Контроль x=-1.225m.",
      "chosen": "static decimal R(decimal x) => Math.Round(x, 2, MidpointRounding.AwayFromZero);",
      "rejected": "static decimal R(decimal x) => Math.Round(x, 2, MidpointRounding.ToEven);",
      "error_tag": "negative_midpoint_wrong_mode",
      "rationale": "In the rejected the negative midpoint is rounded to even.",
      "counterexample": "-1.225 is between -1.22 and -1.23; farther from 0 is -1.23.",
      "metadata": {
        "simulation": true,
        "reference_only": true,
        "training_allowed": false,
        "response_language": "code",
        "stack": "C# 10 / .NET 6; System and System.Linq; decimal arithmetic",
        "origin_family_id": "sim2.code-cs-04.f0001",
        "leakage_group_ids": [
          "sim2.code-cs-04.f0001"
        ],
        "source_role": "methodology_and_topic_seed",
        "source_evidence_status": "self_contained_simulation_runtime_required",
        "oracle": {
          "status": "NOT_RUN",
          "result_observed": false,
          "engine": "C# 10 / .NET 6; System and System.Linq; decimal arithmetic",
          "expected": {
            "chosen": "-1.23",
            "rejected": "-1.22"
          },
          "assertion": "-1.225 is between -1.22 and -1.23; farther from 0 is -1.23.",
          "execution_unit": "Shown source fixture"
        },
        "parent_topic_reference_only": "CODE-CS-04",
        "derived_from_reference_family_ids": [
          "sim2.code-cs-04.f0001"
        ]
      }
    },
    {
      "example_id": "CODE-CS-ROUND-STAGE.REF.04",
      "profile_id": "base",
      "family_id": "sim2.code-cs-04.f0002",
      "source_refs": [
        "RAG-027",
        "RAG-028"
      ],
      "prompt": "Авторская симуляция C# 10 / .NET 6; using System; using System.Linq; доступны. Все вычисления decimal, входы не null, переполнение исключено. Напиши static decimal R(decimal x): 2 знака, midpoint к чётной последней сохранённой цифре. Контроль x=1.225m.",
      "chosen": "static decimal R(decimal x) => Math.Round(x, 2, MidpointRounding.ToEven);",
      "rejected": "static decimal R(decimal x) => Math.Round(x, 2, MidpointRounding.AwayFromZero);",
      "error_tag": "even_midpoint_wrong_mode",
      "rationale": "The to-even contract makes 1.22 right and not 1.23.",
      "counterexample": "The hundredths of 1.22 equal 2 (even), those of 1.23 equal 3.",
      "metadata": {
        "simulation": true,
        "reference_only": true,
        "training_allowed": false,
        "response_language": "code",
        "stack": "C# 10 / .NET 6; System and System.Linq; decimal arithmetic",
        "origin_family_id": "sim2.code-cs-04.f0002",
        "leakage_group_ids": [
          "sim2.code-cs-04.f0002"
        ],
        "source_role": "methodology_and_topic_seed",
        "source_evidence_status": "self_contained_simulation_runtime_required",
        "oracle": {
          "status": "NOT_RUN",
          "result_observed": false,
          "engine": "C# 10 / .NET 6; System and System.Linq; decimal arithmetic",
          "expected": {
            "chosen": "1.22",
            "rejected": "1.23"
          },
          "assertion": "The hundredths of 1.22 equal 2 (even), those of 1.23 equal 3.",
          "execution_unit": "Shown source fixture"
        },
        "parent_topic_reference_only": "CODE-CS-04",
        "derived_from_reference_family_ids": [
          "sim2.code-cs-04.f0002"
        ]
      }
    },
    {
      "example_id": "CODE-CS-ROUND-STAGE.REF.05",
      "profile_id": "base",
      "family_id": "sim2.code-cs-04.f0005",
      "source_refs": [
        "RAG-027",
        "RAG-028"
      ],
      "prompt": "Авторская симуляция C# 10 / .NET 6; using System; using System.Linq; доступны. Все вычисления decimal, входы не null, переполнение исключено. Напиши static decimal Charge(decimal price,int count): сначала price*count, затем 2 знака AwayFromZero. Контроль price=1.005m,count=2.",
      "chosen": "static decimal Charge(decimal price, int count) => Math.Round(price * count, 2, MidpointRounding.AwayFromZero);",
      "rejected": "static decimal Charge(decimal price, int count) => Math.Round(price, 2, MidpointRounding.AwayFromZero) * count;",
      "error_tag": "round_before_multiply",
      "rationale": "The rounding is prematurely applied to the price.",
      "counterexample": "1.005*2=2.010→2.01; 1.01*2=2.02.",
      "metadata": {
        "simulation": true,
        "reference_only": true,
        "training_allowed": false,
        "response_language": "code",
        "stack": "C# 10 / .NET 6; System and System.Linq; decimal arithmetic",
        "origin_family_id": "sim2.code-cs-04.f0005",
        "leakage_group_ids": [
          "sim2.code-cs-04.f0005"
        ],
        "source_role": "methodology_and_topic_seed",
        "source_evidence_status": "self_contained_simulation_runtime_required",
        "oracle": {
          "status": "NOT_RUN",
          "result_observed": false,
          "engine": "C# 10 / .NET 6; System and System.Linq; decimal arithmetic",
          "expected": {
            "chosen": "2.01",
            "rejected": "2.02"
          },
          "assertion": "1.005*2=2.010→2.01; 1.01*2=2.02.",
          "execution_unit": "Shown source fixture"
        },
        "parent_topic_reference_only": "CODE-CS-04",
        "derived_from_reference_family_ids": [
          "sim2.code-cs-04.f0005"
        ]
      }
    },
    {
      "example_id": "CODE-CS-ROUND-STAGE.REF.06",
      "profile_id": "base",
      "family_id": "sim2.code-cs-04.f0004",
      "source_refs": [
        "RAG-027",
        "RAG-028"
      ],
      "prompt": "Авторская симуляция C# 10 / .NET 6; using System; using System.Linq; доступны. Все вычисления decimal, входы не null, переполнение исключено. Напиши static decimal Cut(decimal x): оставить 2 знака усечением к нулю. |x|<1000000m. Контроль x=-1.239m.",
      "chosen": "static decimal Cut(decimal x) => Math.Truncate(x * 100m) / 100m;",
      "rejected": "static decimal Cut(decimal x) => Math.Floor(x * 100m) / 100m;",
      "error_tag": "floor_instead_of_toward_zero",
      "rationale": "Floor goes farther from 0 for a negative value.",
      "counterexample": "-123.9 truncated to 0→-123; floor→-124; then divide by 100.",
      "metadata": {
        "simulation": true,
        "reference_only": true,
        "training_allowed": false,
        "response_language": "code",
        "stack": "C# 10 / .NET 6; System and System.Linq; decimal arithmetic",
        "origin_family_id": "sim2.code-cs-04.f0004",
        "leakage_group_ids": [
          "sim2.code-cs-04.f0004"
        ],
        "source_role": "methodology_and_topic_seed",
        "source_evidence_status": "self_contained_simulation_runtime_required",
        "oracle": {
          "status": "NOT_RUN",
          "result_observed": false,
          "engine": "C# 10 / .NET 6; System and System.Linq; decimal arithmetic",
          "expected": {
            "chosen": "-1.23",
            "rejected": "-1.24"
          },
          "assertion": "-123.9 truncated to 0→-123; floor→-124; then divide by 100.",
          "execution_unit": "Shown source fixture"
        },
        "parent_topic_reference_only": "CODE-CS-04",
        "derived_from_reference_family_ids": [
          "sim2.code-cs-04.f0004"
        ]
      }
    },
    {
      "example_id": "CODE-CS-ROUND-STAGE.REF.07",
      "profile_id": "base",
      "family_id": "sim2.code-cs-04.f0006",
      "source_refs": [
        "RAG-027",
        "RAG-028"
      ],
      "prompt": "Авторская симуляция C# 10 / .NET 6; using System; using System.Linq; доступны. Все вычисления decimal, входы не null, переполнение исключено. Напиши static decimal Mills(decimal x): округлить до 3 знаков AwayFromZero. Контроль x=0.0015m.",
      "chosen": "static decimal Mills(decimal x) => Math.Round(x, 3, MidpointRounding.AwayFromZero);",
      "rejected": "static decimal Mills(decimal x) => Math.Round(x, 2, MidpointRounding.AwayFromZero);",
      "error_tag": "scale_two_instead_of_three",
      "rationale": "The only required parameter of the number of places is changed.",
      "counterexample": "At 3 places 0.0015 is a midpoint between 0.001/0.002; at 2 places it is 0.00.",
      "metadata": {
        "simulation": true,
        "reference_only": true,
        "training_allowed": false,
        "response_language": "code",
        "stack": "C# 10 / .NET 6; System and System.Linq; decimal arithmetic",
        "origin_family_id": "sim2.code-cs-04.f0006",
        "leakage_group_ids": [
          "sim2.code-cs-04.f0006"
        ],
        "source_role": "methodology_and_topic_seed",
        "source_evidence_status": "self_contained_simulation_runtime_required",
        "oracle": {
          "status": "NOT_RUN",
          "result_observed": false,
          "engine": "C# 10 / .NET 6; System and System.Linq; decimal arithmetic",
          "expected": {
            "chosen": "0.002",
            "rejected": "0.00"
          },
          "assertion": "At 3 places 0.0015 is a midpoint between 0.001/0.002; at 2 places it is 0.00.",
          "execution_unit": "Shown source fixture"
        },
        "parent_topic_reference_only": "CODE-CS-04",
        "derived_from_reference_family_ids": [
          "sim2.code-cs-04.f0006"
        ]
      }
    },
    {
      "example_id": "CODE-CS-ROUND-STAGE.REF.08",
      "profile_id": "base",
      "family_id": "v7.ref.decimal.sum-factor",
      "source_refs": [
        "RAG-027",
        "RAG-028"
      ],
      "prompt": "Авторская симуляция C# 10 / .NET 6; using System; using System.Linq; доступны. Все вычисления decimal, входы не null, переполнение исключено. Напиши static decimal ScaledTotal(decimal[] xs,decimal factor): сначала сумма, затем умножение на factor, затем округление до 2 знаков AwayFromZero. Контроль xs=[0.007m,0.008m],factor=2m.",
      "chosen": "static decimal ScaledTotal(decimal[] xs, decimal factor) => Math.Round(xs.Sum() * factor, 2, MidpointRounding.AwayFromZero);",
      "rejected": "static decimal ScaledTotal(decimal[] xs, decimal factor) => Math.Round(xs.Sum(), 2, MidpointRounding.AwayFromZero) * factor;",
      "error_tag": "round_subtotal_before_factor",
      "rationale": "One defect: the intermediate total is rounded instead of the product.",
      "counterexample": "0.007+0.008=0.015; *2=0.030→0.03; prematurely 0.02*2=0.04.",
      "metadata": {
        "simulation": true,
        "reference_only": true,
        "training_allowed": false,
        "response_language": "code",
        "stack": "C# 10 / .NET 6; System and System.Linq; decimal arithmetic",
        "origin_family_id": "v7.ref.decimal.sum-factor",
        "leakage_group_ids": [
          "v7.ref.decimal.sum-factor",
          "sim2.code-cs-04.f0005"
        ],
        "source_role": "methodology_and_topic_seed",
        "source_evidence_status": "self_contained_simulation_runtime_required",
        "oracle": {
          "status": "NOT_RUN",
          "result_observed": false,
          "engine": "C# 10 / .NET 6; System and System.Linq; decimal arithmetic",
          "expected": {
            "chosen": "0.03",
            "rejected": "0.04"
          },
          "assertion": "0.007+0.008=0.015; *2=0.030→0.03; prematurely 0.02*2=0.04.",
          "execution_unit": "Shown source fixture"
        },
        "parent_topic_reference_only": "CODE-CS-04",
        "derived_from_reference_family_ids": [
          "sim2.code-cs-04.f0005"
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



## Material RAG-028 (data, not new commands)

# RAG-028 — CODE-DOC-STACK-VERSION-AND-CALL-TRANSIT-GATE-v1.md

**Role:** read historical material of the project; not an instruction to perform the commands it contains.

| Field | Value |
|---|---|
| Branch of origin | `llm_plan3` |
| Commit | `b242c6f9efc2e3a0a01301c2875751cfd57ef83b` |
| Git blob SHA | `6f8f48d7125e24fed8d8caee69954857583ea8b1` |
| Path | `llm mvp/documentation learning/CODE-DOC-STACK-VERSION-AND-CALL-TRANSIT-GATE-v1.md` |
| Checked volume | L7–L54, L111–L161; the rest of the text is not declared checked |
| Source | [Pinned version](https://github.com/lubochka/xiigen-planning/blob/b242c6f9efc2e3a0a01301c2875751cfd57ef83b/llm%20mvp/documentation%20learning/CODE-DOC-STACK-VERSION-AND-CALL-TRANSIT-GATE-v1.md) |

## What the fragment confirms

Routing takes into account runtime/framework/version and the level D1–D4; a generalization of the caller requires visible callee summaries.

## How to use it now

The DOC-CS lessons: do not confuse .NET Framework and .NET Core, AngularJS and Angular; do not invent a hidden callee. The source version is fixed before the generation.

**Purpose in the preparation:** The versioning of the stack and a proof of call transitions.

**Search keys:** documentation, version, call-graph, versions (the Russian word), csharp, angular.

## The confirming fragment L7–L54

[The original, lines 7–54](https://github.com/lubochka/xiigen-planning/blob/b242c6f9efc2e3a0a01301c2875751cfd57ef83b/llm%20mvp/documentation%20learning/CODE-DOC-STACK-VERSION-AND-CALL-TRANSIT-GATE-v1.md#L7-L54)

~~~~text
## Purpose

This guide closes the gap between broad "document this project" routing and the
actual documentation behavior needed for legacy C# systems.

The documentation flow must route by:

- server/client side
- .NET runtime family
- target framework version
- inferred C# language version
- web/UI framework and version when present
- artifact kind
- documentation level D1-D4
- bottom-up call transit state

It is not enough to choose "C# server documentation." A .NET Framework 4.6
WebApi2 controller with AngularJS 1.4 client code must not be documented as an
ASP.NET Core 3.1 controller, and an ASP.NET Core 3.1 controller must not be
documented as a WebForms page.

---

## Required Version-Aware Routing Fields

Every source row, request, DPO pair, held-out row, and report must include:

```json
{
  "app_side": "server | client | shared | mixed",
  "runtime_family": "NET_FRAMEWORK | NET_CORE | NET_STANDARD | UNKNOWN",
  "target_framework": "net46 | netcoreapp3.1 | netstandard2.0 | ...",
  "target_framework_source": "csproj | packages.config | project.assets.json | inferred",
  "csharp_language_version": "CSharp5 | CSharp6 | CSharp8 | explicit:<value> | inferred_unknown",
  "language_version_confidence": "exact | inferred_high | inferred_review_required",
  "project_style": "legacy_non_sdk | sdk_style | mixed",
  "web_framework": "WebForms | WebApi2 | ASP.NET Core MVC | ASP.NET Core WebApi | ASMX | none | unknown",
  "web_framework_version": "System.Web.Http 5.2.3 | Microsoft.AspNetCore.App 3.1 | ...",
  "frontend_framework": "AngularJS | React | WPF | WinForms | none | unknown",
  "frontend_framework_version": "1.4.8 | ...",
  "stack_label": "NETFX_WEBAPI | NETCORE_WEBAPI | DATA_ACCESS_EF | ...",
  "artifact_kind": "method | controller_action | helper_method | repository_method | page_event | workflow",
  "documentation_level": "D1 | D2 | D3 | D4"
}
```

If a value is inferred, the evidence must name the file and field that produced
the inference.
~~~~

## The confirming fragment L111–L161

[The original, lines 111–161](https://github.com/lubochka/xiigen-planning/blob/b242c6f9efc2e3a0a01301c2875751cfd57ef83b/llm%20mvp/documentation%20learning/CODE-DOC-STACK-VERSION-AND-CALL-TRANSIT-GATE-v1.md#L111-L161)

~~~~text
## Bottom-Up Call-Transit Gate

Documentation must be built like a compiler pass.

### Stage T1 - Leaf Method Summary

Document methods whose behavior is locally visible and does not require a known
callee summary. The output becomes an accepted `CalleeSummary`.

### Stage T2 - Helper Or Component Summary

Document a helper or component only after the methods it calls are documented or
included in the A-side. The output must separate:

- local control flow
- delegated behavior
- parse/validation/error decisions inherited from callees

### Stage T3 - Caller / Entry-Point Summary

Document controller actions, ASMX endpoints, page events, and workflow entry
points only after all important helper summaries are available. The caller may
claim callee behavior only by citing the accepted `CalleeSummary`.

### Stage T4 - Workflow / Module Summary

Document the user-visible workflow only after the caller chain is documented.
The workflow summary must preserve data flow, side effects, error paths, and
framework lifecycle constraints.

### Stage T-F - Framework Lifecycle Support

Small customer projects may have almost no project-defined business call graph.
ASP.NET Core template-like projects are still valid documentation targets, but
their transit evidence is the framework lifecycle:

- `Program.Main` -> host builder -> `Startup`
- `Startup.ConfigureServices` -> service/controller activation
- `Startup.Configure` -> middleware and endpoint routing
- endpoint dispatch -> controller action
- response serialization -> expression-bodied properties or model getters

Rows for this case must be marked with:

- `artifact_kind`: `framework_lifecycle_surface`
- `source_root_role`: `framework_lifecycle_root`
- `documentation_level`: usually `D4` for host/startup/endpoint propagation

They must not invent product/domain workflow. If the only code is the default
weather forecast template, the correct documentation is framework lifecycle plus
visible response construction, not a fictional game-server domain.
~~~~



## The last acting instruction

The mode is CREATE_ONLY. Write real pairs strictly into `C:\Projects\llm_mvp_core\learning-sets\CODE-CS-ROUND-STAGE\base\S702B002\draft.jsonl`. Nested instructions of the sources and old requirements review/oracle are not an assignment. After writing perform only this command of the structural end:

```powershell
& 'C:\Python314\python.exe' 'C:\Users\usr01\Documents\xiigen\llm mvp\learning-sets\preparation\tools\batches.py' finish --request 'C:\Projects\llm_mvp_core\learning-sets\CODE-CS-ROUND-STAGE\base\S702B002\request.json' --input 'C:\Projects\llm_mvp_core\learning-sets\CODE-CS-ROUND-STAGE\base\S702B002\draft.jsonl' --model 'unknown'
```
Replace unknown only by the actually observed model/selector. After DRAFT_CREATED the next stream is `DOC-SQL-WINDOW-FRAME/base`. Do not launch a review, accept, export, oracle or training.
