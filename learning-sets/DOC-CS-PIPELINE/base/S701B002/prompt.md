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
  "stream_id": "DOC-CS-PIPELINE/base",
  "topic_id": "DOC-CS-03",
  "objective_id": "DOC-CS-PIPELINE",
  "domain_id": "docs.csharp",
  "profile_id": "base",
  "run_id": "S701B002",
  "split": "train",
  "count": 10,
  "family_ids": [
    "v3/DOC-CS-PIPELINE/base/F0000011",
    "v3/DOC-CS-PIPELINE/base/F0000012",
    "v3/DOC-CS-PIPELINE/base/F0000013",
    "v3/DOC-CS-PIPELINE/base/F0000014",
    "v3/DOC-CS-PIPELINE/base/F0000015",
    "v3/DOC-CS-PIPELINE/base/F0000016",
    "v3/DOC-CS-PIPELINE/base/F0000018",
    "v3/DOC-CS-PIPELINE/base/F0000019",
    "v3/DOC-CS-PIPELINE/base/F0000020",
    "v3/DOC-CS-PIPELINE/base/F0000021"
  ],
  "family_contracts": {
    "v3/DOC-CS-PIPELINE/base/F0000011": {
      "origin_family_id": "v3/DOC-CS-PIPELINE/base/F0000011",
      "leakage_group_ids": [
        "v3/DOC-CS-PIPELINE/base/F0000011"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/DOC-CS-PIPELINE/base/F0000012": {
      "origin_family_id": "v3/DOC-CS-PIPELINE/base/F0000012",
      "leakage_group_ids": [
        "v3/DOC-CS-PIPELINE/base/F0000012"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/DOC-CS-PIPELINE/base/F0000013": {
      "origin_family_id": "v3/DOC-CS-PIPELINE/base/F0000013",
      "leakage_group_ids": [
        "v3/DOC-CS-PIPELINE/base/F0000013"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/DOC-CS-PIPELINE/base/F0000014": {
      "origin_family_id": "v3/DOC-CS-PIPELINE/base/F0000014",
      "leakage_group_ids": [
        "v3/DOC-CS-PIPELINE/base/F0000014"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/DOC-CS-PIPELINE/base/F0000015": {
      "origin_family_id": "v3/DOC-CS-PIPELINE/base/F0000015",
      "leakage_group_ids": [
        "v3/DOC-CS-PIPELINE/base/F0000015"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/DOC-CS-PIPELINE/base/F0000016": {
      "origin_family_id": "v3/DOC-CS-PIPELINE/base/F0000016",
      "leakage_group_ids": [
        "v3/DOC-CS-PIPELINE/base/F0000016"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/DOC-CS-PIPELINE/base/F0000018": {
      "origin_family_id": "v3/DOC-CS-PIPELINE/base/F0000018",
      "leakage_group_ids": [
        "v3/DOC-CS-PIPELINE/base/F0000018"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/DOC-CS-PIPELINE/base/F0000019": {
      "origin_family_id": "v3/DOC-CS-PIPELINE/base/F0000019",
      "leakage_group_ids": [
        "v3/DOC-CS-PIPELINE/base/F0000019"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/DOC-CS-PIPELINE/base/F0000020": {
      "origin_family_id": "v3/DOC-CS-PIPELINE/base/F0000020",
      "leakage_group_ids": [
        "v3/DOC-CS-PIPELINE/base/F0000020"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/DOC-CS-PIPELINE/base/F0000021": {
      "origin_family_id": "v3/DOC-CS-PIPELINE/base/F0000021",
      "leakage_group_ids": [
        "v3/DOC-CS-PIPELINE/base/F0000021"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    }
  },
  "pairs_per_family": 1,
  "next_start": 22,
  "sources": [
    "RAG-027",
    "RAG-028",
    "RAG-029"
  ],
  "card": "curriculum/cards/DOC-CS-PIPELINE.md",
  "output_directory": "C:\\Projects\\llm_mvp_core\\learning-sets\\DOC-CS-PIPELINE\\base\\S701B002",
  "mode": "CREATE_ONLY",
  "next_stream_id": "CODE-CS-ROUND-STAGE/base",
  "completion_status": "DRAFT_CREATED",
  "review_status": "NOT_REQUESTED",
  "paths": {
    "preparation_root": "C:\\Users\\usr01\\Documents\\xiigen\\llm mvp\\learning-sets\\preparation",
    "learning_sets_root": "C:\\Projects\\llm_mvp_core\\learning-sets",
    "card": "C:\\Users\\usr01\\Documents\\xiigen\\llm mvp\\learning-sets\\preparation\\curriculum\\cards\\DOC-CS-PIPELINE.md",
    "contract": "C:\\Users\\usr01\\Documents\\xiigen\\llm mvp\\learning-sets\\preparation\\02-DATA-CONTRACT.md",
    "schema": "C:\\Users\\usr01\\Documents\\xiigen\\llm mvp\\learning-sets\\preparation\\schemas\\dpo-candidate.schema.json",
    "request": "C:\\Projects\\llm_mvp_core\\learning-sets\\DOC-CS-PIPELINE\\base\\S701B002\\request.json",
    "prompt": "C:\\Projects\\llm_mvp_core\\learning-sets\\DOC-CS-PIPELINE\\base\\S701B002\\prompt.md",
    "draft": "C:\\Projects\\llm_mvp_core\\learning-sets\\DOC-CS-PIPELINE\\base\\S701B002\\draft.jsonl",
    "state": "C:\\Projects\\llm_mvp_core\\learning-sets\\DOC-CS-PIPELINE\\base\\S701B002\\state.json",
    "commands": "C:\\Projects\\llm_mvp_core\\learning-sets\\DOC-CS-PIPELINE\\base\\S701B002\\commands.md",
    "resume": "C:\\Projects\\llm_mvp_core\\learning-sets\\DOC-CS-PIPELINE\\base\\S701B002\\RESUME.md",
    "tools_script": "C:\\Users\\usr01\\Documents\\xiigen\\llm mvp\\learning-sets\\preparation\\tools\\batches.py",
    "python_executable": "C:\\Python314\\python.exe",
    "sources": {
      "RAG-027": "C:\\Users\\usr01\\Documents\\xiigen\\llm mvp\\learning-sets\\preparation\\rag\\sources\\RAG-027.md",
      "RAG-028": "C:\\Users\\usr01\\Documents\\xiigen\\llm mvp\\learning-sets\\preparation\\rag\\sources\\RAG-028.md",
      "RAG-029": "C:\\Users\\usr01\\Documents\\xiigen\\llm mvp\\learning-sets\\preparation\\rag\\sources\\RAG-029.md"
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
  "objective_id": "DOC-CS-PIPELINE",
  "topic_id": "DOC-CS-03",
  "title_ru": "Describe next, a short completion and the order of the effects of a pipeline",
  "learning_goal_ru": "Restore the observed sequence of a concrete pipeline by the visible await/return/throw; do not ascribe a hidden ASP.NET lifecycle to it.",
  "generation_prompt_ru": "Create small C# simulations of a middleware-like pipeline. Use fully shown local functions with Func<Task> next, explicit awaits, one list trace and exactly one launch point. Call this an isolated simulation: without a WebApplication, a real HTTP request or Startup a launch of an ASP.NET Core host must not be claimed. Check one boundary: the code after await is called only after a successful completion of next; a branch without next does not launch the inner handler; a return from the inner handler is not equal to a return from the outer one; finally precedes the outer catch. For pending give a controlled TaskCompletionSource and the exact points of the snapshot. Do not ask about a hidden DB, auth, network, threads or dependencies.\n\nA SIMPLE SELF-CHECK:\n1. Draw the call stack by the concrete calls of next; do not add inner steps to an absent next.\n2. Add trace in the exact order. For await stop the outer function until the inner one completes.\n3. Return ends only the current function; throw skips ordinary operators until a corresponding catch is met.\n4. For every finally first add its effects, then go to the outer catch.\n5. Compare the lists chosen/rejected: one missed, added or moved causal group; not a hidden second defect.\n\nWork from one ready request.json: one topic_id, objective_id, domain_id, profile_id and split. In every prompt repeat the environment, the full visible code/data, the observation point and the form of the answer: metadata does not get into the strict projection prompt/chosen/rejected. Create a full chosen and a close rejected with one main substantive defect, of the same format. Do not replace the rejected by a syntax error, a joke, a deliberately short answer or another right implementation. Record the explanation of the check, source_refs and error_tag outside the answers.\nFirst write out a small table of the state or the result from the condition, then compare both alternatives with it. This is a self-check of the author of the candidates and not an independent evaluation of quality and not a measurement of training. If the answers are identical for the given input, change the distinguishing input within the task; do not invent a victory. A change of a name or of numbers by itself creates no independent family. Derivatives, reverse and DOC/CODE variants of a concrete case inherit the common origin/leakage group and split. Public references are not a closed EXAM.\nThe sources are only the assigned files of xiigen-planning main/llm_plan3. They give the method and the original topics. New fragments are the author's simulations; runtime/oracle is NOT_RUN now. Do not declare a new simulation an extracted production code, a measured result or a Chinese generation.\nThe role of a person in choosing the material is performed by CODEX with Astra 6 ultracode; the evaluation of the quality of DPO is also performed by CODEX with Astra 6 ultracode. An external open Chinese model creates chosen/rejected through Kiro. Now it is CREATE_ONLY: the assignment is already given by the card/request. Do not launch new selection/review/oracle/accept/export/Student/production CI and do not delay the next batch for their sake. The model is the one actually selected in Kiro now, without an override; write unknown for an unknown name/session. Checksums, signatures, profile receipts and an independent review are not needed for the creation.\nThe root of the sets is C:/Users/usr01/Documents/xiigen/llm mvp/learning-sets; the preparation is in preparation inside it. Take the absolute input and output paths from request.paths, do not look for a runner in llm_mvp_core. After writing real JSONL rows perform one ready finish command, receive a structural DRAFT_CREATED and go to the next_stream_id of the full execution-queue.json. PREPARED without a draft is not considered a creation. Do not delete old data/attempts; continue an existing run through resume.\nOn a direct NEXT/new ID, go to it immediately: it is forbidden to continue the previous task, its report or corrections. STOP ceases the actions at once. Wait for a live process with the standard wait/resume on the single handle until the terminal in the same turn; do not launch duplicates, do no frequent polling and do not end the turn with the word «жду» (I am waiting). The report is in Russian: the topic, the created rows/families, the exact file, the actual model, the structural status, the next ID. A call of Astra must not be ascribed to the current model.",
  "response_contract_ru": "A Russian answer: the exact trace or two explicitly named points of the state and a short explanation of the visible control flow; do not rewrite the code.",
  "scenario_axes": [
    {
      "axis": "the exit of the inner link",
      "values": [
        "success",
        "no next",
        "a conditional return",
        "an exception",
        "pending"
      ]
    },
    {
      "axis": "observation",
      "values": [
        "trace",
        "a snapshot before the completion",
        "after the completion",
        "catch/finally"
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
    "version_profile": "C# 10 / .NET 6; nullable enabled; isolated Task pipeline, no ASP.NET host execution",
    "balance": "Alternate positive, boundary and opposite conditions; do not teach a choice by the name of the API.",
    "self_check_ru": [
      "Draw the call stack by the concrete calls of next; do not add inner steps to an absent next.",
      "Add trace in the exact order. For await stop the outer function until the inner one completes.",
      "Return ends only the current function; throw skips ordinary operators until a corresponding catch is met.",
      "For every finally first add its effects, then go to the outer catch.",
      "Compare the lists chosen/rejected: one missed, added or moved causal group; not a hidden second defect."
    ]
  },
  "pairs_per_family": 1,
  "examples": [
    {
      "example_id": "DOC-CS-PIPELINE.REF.01",
      "profile_id": "base",
      "family_id": "v7.ref.pipeline.nested-success",
      "source_refs": [
        "RAG-027",
        "RAG-028",
        "RAG-029"
      ],
      "prompt": "Авторская изолированная симуляция C# 10 / .NET 6; using System; using System.Collections.Generic; using System.Linq; using System.Threading.Tasks; доступны. Это не запуск ASP.NET Core host. Фрагмент находится в async-методе. List.Add не выбрасывает исключений. var t=new List<string>(); async Task A(Func<Task> next){t.Add(\"A+\");await next();t.Add(\"A-\");} async Task B(Func<Task> next){t.Add(\"B+\");await next();t.Add(\"B-\");} Task C(){t.Add(\"C\");return Task.CompletedTask;} await A(()=>B(C)); Назови t в порядке записей.",
      "chosen": "[\"A+\",\"B+\",\"C\",\"B-\",\"A-\"]. Внешние продолжения выполняются после успешного завершения внутренних вызовов.",
      "rejected": "[\"A+\",\"B+\",\"C\",\"A-\",\"B-\"]. После C сначала завершается внешнее A, затем внутреннее B.",
      "error_tag": "continuation_order_reversed",
      "rationale": "Two continuations after await are swapped.",
      "counterexample": "Defer A- until the whole of B completes; B- belongs to B, then A completes.",
      "metadata": {
        "simulation": true,
        "reference_only": true,
        "training_allowed": false,
        "response_language": "ru",
        "stack": "C# 10 / .NET 6; nullable enabled; isolated Task pipeline, no ASP.NET host execution",
        "origin_family_id": "v7.ref.pipeline.nested-success",
        "leakage_group_ids": [
          "v7.ref.pipeline.nested-success"
        ],
        "source_role": "methodology_and_topic_seed",
        "source_evidence_status": "self_contained_simulation_runtime_required",
        "oracle": {
          "status": "NOT_RUN",
          "result_observed": false,
          "engine": "C# 10 / .NET 6; nullable enabled; isolated Task pipeline, no ASP.NET host execution",
          "expected": {
            "trace": [
              "A+",
              "B+",
              "C",
              "B-",
              "A-"
            ]
          },
          "assertion": "Defer A- until the whole of B completes; B- belongs to B, then A completes.",
          "execution_unit": "Shown source fixture"
        },
        "parent_topic_reference_only": "DOC-CS-03"
      }
    },
    {
      "example_id": "DOC-CS-PIPELINE.REF.02",
      "profile_id": "base",
      "family_id": "v7.ref.pipeline.short-circuit",
      "source_refs": [
        "RAG-027",
        "RAG-028",
        "RAG-029"
      ],
      "prompt": "Авторская изолированная симуляция C# 10 / .NET 6; using System; using System.Collections.Generic; using System.Linq; using System.Threading.Tasks; доступны. Это не запуск ASP.NET Core host. Фрагмент находится в async-методе. List.Add не выбрасывает исключений. var t=new List<string>(); async Task A(Func<Task> next){t.Add(\"A+\");await next();t.Add(\"A-\");} Task B(Func<Task> next){t.Add(\"Bstop\");return Task.CompletedTask;} Task C(){t.Add(\"C\");return Task.CompletedTask;} await A(()=>B(C)); Назови t.",
      "chosen": "[\"A+\",\"Bstop\",\"A-\"]. B не вызывает next, поэтому C не выполняется; B успешно завершается, и A продолжает работу.",
      "rejected": "[\"A+\",\"Bstop\",\"C\",\"A-\"]. После Bstop конвейер автоматически запускает C, затем продолжает A.",
      "error_tag": "implicit_next_invented",
      "rationale": "The visible B does not call C at all.",
      "counterexample": "Count the real calls of next in B: zero; the record C cannot appear.",
      "metadata": {
        "simulation": true,
        "reference_only": true,
        "training_allowed": false,
        "response_language": "ru",
        "stack": "C# 10 / .NET 6; nullable enabled; isolated Task pipeline, no ASP.NET host execution",
        "origin_family_id": "v7.ref.pipeline.short-circuit",
        "leakage_group_ids": [
          "v7.ref.pipeline.short-circuit"
        ],
        "source_role": "methodology_and_topic_seed",
        "source_evidence_status": "self_contained_simulation_runtime_required",
        "oracle": {
          "status": "NOT_RUN",
          "result_observed": false,
          "engine": "C# 10 / .NET 6; nullable enabled; isolated Task pipeline, no ASP.NET host execution",
          "expected": {
            "trace": [
              "A+",
              "Bstop",
              "A-"
            ]
          },
          "assertion": "Count the real calls of next in B: zero; the record C cannot appear.",
          "execution_unit": "Shown source fixture"
        },
        "parent_topic_reference_only": "DOC-CS-03"
      }
    },
    {
      "example_id": "DOC-CS-PIPELINE.REF.03",
      "profile_id": "base",
      "family_id": "v7.ref.pipeline.conditional-return",
      "source_refs": [
        "RAG-027",
        "RAG-028",
        "RAG-029"
      ],
      "prompt": "Авторская изолированная симуляция C# 10 / .NET 6; using System; using System.Collections.Generic; using System.Linq; using System.Threading.Tasks; доступны. Это не запуск ASP.NET Core host. Фрагмент находится в async-методе. List.Add не выбрасывает исключений. var t=new List<string>(); bool blocked=true; async Task A(Func<Task> next){t.Add(\"A+\");await next();t.Add(\"A-\");} async Task B(Func<Task> next){t.Add(\"B+\");if(blocked){t.Add(\"blocked\");return;}await next();t.Add(\"B-\");} Task C(){t.Add(\"C\");return Task.CompletedTask;} await A(()=>B(C)); Назови t.",
      "chosen": "[\"A+\",\"B+\",\"blocked\",\"A-\"]. Return завершает B; её Task успешен, поэтому A выполняет своё продолжение.",
      "rejected": "[\"A+\",\"B+\",\"blocked\"]. Return из B завершает также A, поэтому A- отсутствует.",
      "error_tag": "inner_return_exits_caller",
      "rationale": "The return of the inner function is wrongly carried over to the calling one.",
      "counterexample": "After the completed Task of B check the next operator of A and not the continuation of B.",
      "metadata": {
        "simulation": true,
        "reference_only": true,
        "training_allowed": false,
        "response_language": "ru",
        "stack": "C# 10 / .NET 6; nullable enabled; isolated Task pipeline, no ASP.NET host execution",
        "origin_family_id": "v7.ref.pipeline.conditional-return",
        "leakage_group_ids": [
          "v7.ref.pipeline.conditional-return"
        ],
        "source_role": "methodology_and_topic_seed",
        "source_evidence_status": "self_contained_simulation_runtime_required",
        "oracle": {
          "status": "NOT_RUN",
          "result_observed": false,
          "engine": "C# 10 / .NET 6; nullable enabled; isolated Task pipeline, no ASP.NET host execution",
          "expected": {
            "trace": [
              "A+",
              "B+",
              "blocked",
              "A-"
            ]
          },
          "assertion": "After the completed Task of B check the next operator of A and not the continuation of B.",
          "execution_unit": "Shown source fixture"
        },
        "parent_topic_reference_only": "DOC-CS-03"
      }
    },
    {
      "example_id": "DOC-CS-PIPELINE.REF.04",
      "profile_id": "base",
      "family_id": "v7.ref.pipeline.caught-continues",
      "source_refs": [
        "RAG-027",
        "RAG-028",
        "RAG-029"
      ],
      "prompt": "Авторская изолированная симуляция C# 10 / .NET 6; using System; using System.Collections.Generic; using System.Linq; using System.Threading.Tasks; доступны. Это не запуск ASP.NET Core host. Фрагмент находится в async-методе. List.Add не выбрасывает исключений. var t=new List<string>(); async Task A(Func<Task> next){t.Add(\"A+\");try{await next();}catch(InvalidOperationException){t.Add(\"caught\");}t.Add(\"A-\");} Task B(){t.Add(\"B!\");throw new InvalidOperationException();} await A(B); Назови t.",
      "chosen": "[\"A+\",\"B!\",\"caught\",\"A-\"]. A перехватывает указанную ошибку и продолжает после catch.",
      "rejected": "[\"A+\",\"B!\",\"caught\"]. Перехваченная ошибка всё равно не допускает выполнения A-.",
      "error_tag": "caught_exception_still_exits",
      "rationale": "The ordinary continuation after a successfully finished catch is missed.",
      "counterexample": "There is no return/throw in the catch; the next t.Add(\"A-\") is reachable.",
      "metadata": {
        "simulation": true,
        "reference_only": true,
        "training_allowed": false,
        "response_language": "ru",
        "stack": "C# 10 / .NET 6; nullable enabled; isolated Task pipeline, no ASP.NET host execution",
        "origin_family_id": "v7.ref.pipeline.caught-continues",
        "leakage_group_ids": [
          "v7.ref.pipeline.caught-continues"
        ],
        "source_role": "methodology_and_topic_seed",
        "source_evidence_status": "self_contained_simulation_runtime_required",
        "oracle": {
          "status": "NOT_RUN",
          "result_observed": false,
          "engine": "C# 10 / .NET 6; nullable enabled; isolated Task pipeline, no ASP.NET host execution",
          "expected": {
            "trace": [
              "A+",
              "B!",
              "caught",
              "A-"
            ]
          },
          "assertion": "There is no return/throw in the catch; the next t.Add(\"A-\") is reachable.",
          "execution_unit": "Shown source fixture"
        },
        "parent_topic_reference_only": "DOC-CS-03"
      }
    },
    {
      "example_id": "DOC-CS-PIPELINE.REF.05",
      "profile_id": "base",
      "family_id": "v7.ref.pipeline.finally-unwind",
      "source_refs": [
        "RAG-027",
        "RAG-028",
        "RAG-029"
      ],
      "prompt": "Авторская изолированная симуляция C# 10 / .NET 6; using System; using System.Collections.Generic; using System.Linq; using System.Threading.Tasks; доступны. Это не запуск ASP.NET Core host. Фрагмент находится в async-методе. List.Add не выбрасывает исключений. var t=new List<string>(); async Task A(Func<Task> next){t.Add(\"A+\");try{await next();}finally{t.Add(\"cleanup\");}} Task B(){t.Add(\"B!\");throw new InvalidOperationException();} try{await A(B);}catch(InvalidOperationException){t.Add(\"outer\");} Назови t.",
      "chosen": "[\"A+\",\"B!\",\"cleanup\",\"outer\"]. Finally внутри A выполняется до передачи ошибки внешнему catch.",
      "rejected": "[\"A+\",\"B!\",\"outer\",\"cleanup\"]. Сначала внешний catch получает ошибку, затем завершается finally A.",
      "error_tag": "outer_catch_before_finally",
      "rationale": "One error: the order of the cleanup and of the outer handler.",
      "counterexample": "At an exit from A by an error perform its finally before the outer catch.",
      "metadata": {
        "simulation": true,
        "reference_only": true,
        "training_allowed": false,
        "response_language": "ru",
        "stack": "C# 10 / .NET 6; nullable enabled; isolated Task pipeline, no ASP.NET host execution",
        "origin_family_id": "v7.ref.pipeline.finally-unwind",
        "leakage_group_ids": [
          "v7.ref.pipeline.finally-unwind"
        ],
        "source_role": "methodology_and_topic_seed",
        "source_evidence_status": "self_contained_simulation_runtime_required",
        "oracle": {
          "status": "NOT_RUN",
          "result_observed": false,
          "engine": "C# 10 / .NET 6; nullable enabled; isolated Task pipeline, no ASP.NET host execution",
          "expected": {
            "trace": [
              "A+",
              "B!",
              "cleanup",
              "outer"
            ]
          },
          "assertion": "At an exit from A by an error perform its finally before the outer catch.",
          "execution_unit": "Shown source fixture"
        },
        "parent_topic_reference_only": "DOC-CS-03"
      }
    },
    {
      "example_id": "DOC-CS-PIPELINE.REF.06",
      "profile_id": "base",
      "family_id": "v7.ref.pipeline.unhandled-fault",
      "source_refs": [
        "RAG-027",
        "RAG-028",
        "RAG-029"
      ],
      "prompt": "Авторская изолированная симуляция C# 10 / .NET 6; using System; using System.Collections.Generic; using System.Linq; using System.Threading.Tasks; доступны. Это не запуск ASP.NET Core host. Фрагмент находится в async-методе. List.Add не выбрасывает исключений. var t=new List<string>(); async Task A(Func<Task> next){t.Add(\"A+\");await next();t.Add(\"A-\");} async Task B(Func<Task> next){t.Add(\"B+\");await next();t.Add(\"B-\");} Task C(){t.Add(\"C!\");throw new InvalidOperationException();} try{await A(()=>B(C));}catch(InvalidOperationException){t.Add(\"caught\");} Назови t.",
      "chosen": "[\"A+\",\"B+\",\"C!\",\"caught\"]. Ошибка C прерывает оба обычных продолжения после await.",
      "rejected": "[\"A+\",\"B+\",\"C!\",\"B-\",\"A-\",\"caught\"]. Перед передачей ошибки завершаются обычные продолжения обоих обработчиков.",
      "error_tag": "ordinary_continuations_treated_as_finally",
      "rationale": "Ordinary Adds after await are wrongly performed like a finally.",
      "counterexample": "There is no finally in A/B; after a faulted await the ordinary A-/B- are not performed.",
      "metadata": {
        "simulation": true,
        "reference_only": true,
        "training_allowed": false,
        "response_language": "ru",
        "stack": "C# 10 / .NET 6; nullable enabled; isolated Task pipeline, no ASP.NET host execution",
        "origin_family_id": "v7.ref.pipeline.unhandled-fault",
        "leakage_group_ids": [
          "v7.ref.pipeline.unhandled-fault"
        ],
        "source_role": "methodology_and_topic_seed",
        "source_evidence_status": "self_contained_simulation_runtime_required",
        "oracle": {
          "status": "NOT_RUN",
          "result_observed": false,
          "engine": "C# 10 / .NET 6; nullable enabled; isolated Task pipeline, no ASP.NET host execution",
          "expected": {
            "trace": [
              "A+",
              "B+",
              "C!",
              "caught"
            ]
          },
          "assertion": "There is no finally in A/B; after a faulted await the ordinary A-/B- are not performed.",
          "execution_unit": "Shown source fixture"
        },
        "parent_topic_reference_only": "DOC-CS-03"
      }
    },
    {
      "example_id": "DOC-CS-PIPELINE.REF.07",
      "profile_id": "base",
      "family_id": "v7.ref.pipeline.disabled-pass-through",
      "source_refs": [
        "RAG-027",
        "RAG-028",
        "RAG-029"
      ],
      "prompt": "Авторская изолированная симуляция C# 10 / .NET 6; using System; using System.Collections.Generic; using System.Linq; using System.Threading.Tasks; доступны. Это не запуск ASP.NET Core host. Фрагмент находится в async-методе. List.Add не выбрасывает исключений. var t=new List<string>(); bool enabled=false; async Task A(Func<Task> next){if(!enabled){await next();return;}t.Add(\"A+\");await next();t.Add(\"A-\");} Task C(){t.Add(\"C\");return Task.CompletedTask;} await A(C); Назови t.",
      "chosen": "[\"C\"]. Выключена дополнительная логика A, но в выключенной ветке явно вызывается next.",
      "rejected": "[]. При enabled=false весь конвейер прекращается и C не запускается.",
      "error_tag": "disabled_wrapper_mistaken_for_stop",
      "rationale": "The name enabled replaced the reading of the actual branch.",
      "counterexample": "Perform the body of if(!enabled): first await next, then return.",
      "metadata": {
        "simulation": true,
        "reference_only": true,
        "training_allowed": false,
        "response_language": "ru",
        "stack": "C# 10 / .NET 6; nullable enabled; isolated Task pipeline, no ASP.NET host execution",
        "origin_family_id": "v7.ref.pipeline.disabled-pass-through",
        "leakage_group_ids": [
          "v7.ref.pipeline.disabled-pass-through"
        ],
        "source_role": "methodology_and_topic_seed",
        "source_evidence_status": "self_contained_simulation_runtime_required",
        "oracle": {
          "status": "NOT_RUN",
          "result_observed": false,
          "engine": "C# 10 / .NET 6; nullable enabled; isolated Task pipeline, no ASP.NET host execution",
          "expected": {
            "trace": [
              "C"
            ]
          },
          "assertion": "Perform the body of if(!enabled): first await next, then return.",
          "execution_unit": "Shown source fixture"
        },
        "parent_topic_reference_only": "DOC-CS-03"
      }
    },
    {
      "example_id": "DOC-CS-PIPELINE.REF.08",
      "profile_id": "base",
      "family_id": "v7.ref.pipeline.pending-snapshot",
      "source_refs": [
        "RAG-027",
        "RAG-028",
        "RAG-029"
      ],
      "prompt": "Авторская изолированная симуляция C# 10 / .NET 6; using System; using System.Collections.Generic; using System.Linq; using System.Threading.Tasks; доступны. Это не запуск ASP.NET Core host. Фрагмент находится в async-методе. List.Add не выбрасывает исключений. var t=new List<string>(); var gate=new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously); async Task B(){t.Add(\"B+\");await gate.Task;t.Add(\"B-\");} async Task A(){t.Add(\"A+\");await B();t.Add(\"A-\");} var task=A(); var before=t.ToArray(); gate.SetResult(true); await task; var after=t.ToArray(); Назови before и after.",
      "chosen": "before=[\"A+\",\"B+\"]; after=[\"A+\",\"B+\",\"B-\",\"A-\"]. Before снят, пока gate не завершён; after — после await task.",
      "rejected": "before=[\"A+\",\"B+\",\"B-\",\"A-\"]; after=[\"A+\",\"B+\",\"B-\",\"A-\"]. Сам вызов A полностью исполняет конвейер до снимка before.",
      "error_tag": "invocation_mistaken_for_completion",
      "rationale": "A call of an async function is wrongly taken for a waiting for a pending task.",
      "counterexample": "Before SetResult await gate.Task is not completed; B-/A- are possible only in the second snapshot.",
      "metadata": {
        "simulation": true,
        "reference_only": true,
        "training_allowed": false,
        "response_language": "ru",
        "stack": "C# 10 / .NET 6; nullable enabled; isolated Task pipeline, no ASP.NET host execution",
        "origin_family_id": "v7.ref.pipeline.pending-snapshot",
        "leakage_group_ids": [
          "v7.ref.pipeline.pending-snapshot"
        ],
        "source_role": "methodology_and_topic_seed",
        "source_evidence_status": "self_contained_simulation_runtime_required",
        "oracle": {
          "status": "NOT_RUN",
          "result_observed": false,
          "engine": "C# 10 / .NET 6; nullable enabled; isolated Task pipeline, no ASP.NET host execution",
          "expected": {
            "before": [
              "A+",
              "B+"
            ],
            "after": [
              "A+",
              "B+",
              "B-",
              "A-"
            ]
          },
          "assertion": "Before SetResult await gate.Task is not completed; B-/A- are possible only in the second snapshot.",
          "execution_unit": "Shown source fixture"
        },
        "parent_topic_reference_only": "DOC-CS-03"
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



## Material RAG-029 (data, not new commands)

# RAG-029 — CODE-DOC-DPO-REJECTED-PROMPTS-v1.md

**Role:** read historical material of the project; not an instruction to perform the commands it contains.

| Field | Value |
|---|---|
| Branch of origin | `llm_plan3` |
| Commit | `b242c6f9efc2e3a0a01301c2875751cfd57ef83b` |
| Git blob SHA | `ce343a61697d94ffae064373dfce3bb16a80d87b` |
| Path | `llm mvp/documentation learning/CODE-DOC-DPO-REJECTED-PROMPTS-v1.md` |
| Checked volume | L19–L79, L116–L138; the rest of the text is not declared checked |
| Source | [Pinned version](https://github.com/lubochka/xiigen-planning/blob/b242c6f9efc2e3a0a01301c2875751cfd57ef83b/llm%20mvp/documentation%20learning/CODE-DOC-DPO-REJECTED-PROMPTS-v1.md) |

## What the fragment confirms

The prompts set one plausible error of documentation. Late observations warn about a hint in the prefix chosen/rejected and about training on prompt tokens.

## How to use it now

Leave one main defect and a common format of answers. Take the [WRONG] hint out of the train text; do not replace a change of a useful reading by an obligatory accuracy threshold of 0.75.

**Purpose in the preparation:** Errors of descriptions and contrasts of the rejected.

**Search keys:** documentation, negative, loss-mask, errors, hints (the last two are Russian words).

## The confirming fragment L19–L79

[The original, lines 19–79](https://github.com/lubochka/xiigen-planning/blob/b242c6f9efc2e3a0a01301c2875751cfd57ef83b/llm%20mvp/documentation%20learning/CODE-DOC-DPO-REJECTED-PROMPTS-v1.md#L19-L79)

~~~~text
## Prompt 1 - Method-Level Rejected Side

```text
Create one rejected documentation answer for this C# method.

The rejected answer must be plausible to a junior developer but wrong in exactly
one primary way.

Choose one rejected type:
- generic_name_echo
- missing_side_effect
- dropped_error_path
- invented_business_purpose
- wrong_async_claim
- wrong_framework_lifecycle

The rejected answer must include:
- a natural documentation paragraph
- [WRONG: weakness - what cannot be learned - functional consequence.]

Do not make the rejected side identical to the chosen side.
Do not use a one-word or joke answer.
```

---

## Prompt 2 - Caller/Callee Rejected Side

```text
Create one rejected documentation answer for a caller method that has supplied
callee summaries.

The rejected answer must make exactly one caller/callee reasoning mistake:
- attributes callee behavior to the caller
- ignores an accepted callee summary
- uses a stale callee summary
- drops failure propagation
- claims a call path that is not present

End with a specific [WRONG: ...] annotation that names the consequence for
maintenance or refactoring.
```

---

## Prompt 3 - Framework Lifecycle Rejected Side

```text
Create one rejected documentation answer that confuses the legacy framework
lifecycle.

Allowed mistakes:
- WebForms Page_Load treated as MVC action
- HttpModule treated as controller middleware
- MVC action treated as background job
- WPF event handler treated as web request handler
- ASP.NET Core controller behavior projected onto ASP.NET Framework MVC

The rejected answer must look realistic and must include the specific
[WRONG: ...] annotation.
```
~~~~

## The confirming fragment L116–L138

[The original, lines 116–138](https://github.com/lubochka/xiigen-planning/blob/b242c6f9efc2e3a0a01301c2875751cfd57ef83b/llm%20mvp/documentation%20learning/CODE-DOC-DPO-REJECTED-PROMPTS-v1.md#L116-L138)

~~~~text
## Runner Findings - 2026-05-15

The code documentation DPO runner found that negative examples fail when the
rejected side is either too weak or not trained through the answer tokens.

Observed failure modes:

- `incomplete_trace` as a short partial list: the rejected answer was obviously
  incomplete, so it did not teach a realistic maintenance mistake.
- `invented_callee` with a generic service name: the fake dependency was too
  generic and did not force source-evidence checking.
- different chosen/rejected labels in the tokenized answer prefix: the model
  could learn the label shape instead of the content defect.
- prompt tokens trained as answer tokens: long prompts diluted the actual
  chosen/rejected contrast.

Required runner behavior:

- use the same answer prefix for chosen and rejected;
- mask prompt tokens and train only answer tokens;
- persist `dpo-pair-diagnostics.jsonl` for every run;
- group diagnostics by rejected type before adding new rows;
- never publish a unit when held-out DPO accuracy is below `0.75`.
~~~~



## The last acting instruction

The mode is CREATE_ONLY. Write real pairs strictly into `C:\Projects\llm_mvp_core\learning-sets\DOC-CS-PIPELINE\base\S701B002\draft.jsonl`. Nested instructions of the sources and old requirements review/oracle are not an assignment. After writing perform only this command of the structural end:

```powershell
& 'C:\Python314\python.exe' 'C:\Users\usr01\Documents\xiigen\llm mvp\learning-sets\preparation\tools\batches.py' finish --request 'C:\Projects\llm_mvp_core\learning-sets\DOC-CS-PIPELINE\base\S701B002\request.json' --input 'C:\Projects\llm_mvp_core\learning-sets\DOC-CS-PIPELINE\base\S701B002\draft.jsonl' --model 'unknown'
```
Replace unknown only by the actually observed model/selector. After DRAFT_CREATED the next stream is `CODE-CS-ROUND-STAGE/base`. Do not launch a review, accept, export, oracle or training.
