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
  "stream_id": "TR05-CONTEXT-SENSE/en-ru",
  "topic_id": "TR05",
  "objective_id": "TR05-CONTEXT-SENSE",
  "domain_id": "tr.ru",
  "profile_id": "en-ru",
  "run_id": "T469",
  "split": "train",
  "count": 10,
  "family_ids": [
    "v3/tr/TR05-CONTEXT-SENSE/F0000024",
    "v3/tr/TR05-CONTEXT-SENSE/F0000025",
    "v3/tr/TR05-CONTEXT-SENSE/F0000026",
    "v3/tr/TR05-CONTEXT-SENSE/F0000028",
    "v3/tr/TR05-CONTEXT-SENSE/F0000029",
    "v3/tr/TR05-CONTEXT-SENSE/F0000030",
    "v3/tr/TR05-CONTEXT-SENSE/F0000031",
    "v3/tr/TR05-CONTEXT-SENSE/F0000032",
    "v3/tr/TR05-CONTEXT-SENSE/F0000033",
    "v3/tr/TR05-CONTEXT-SENSE/F0000035"
  ],
  "family_contracts": {
    "v3/tr/TR05-CONTEXT-SENSE/F0000024": {
      "origin_family_id": "v3/tr/TR05-CONTEXT-SENSE/F0000024",
      "leakage_group_ids": [
        "v3/tr/TR05-CONTEXT-SENSE/F0000024"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/tr/TR05-CONTEXT-SENSE/F0000025": {
      "origin_family_id": "v3/tr/TR05-CONTEXT-SENSE/F0000025",
      "leakage_group_ids": [
        "v3/tr/TR05-CONTEXT-SENSE/F0000025"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/tr/TR05-CONTEXT-SENSE/F0000026": {
      "origin_family_id": "v3/tr/TR05-CONTEXT-SENSE/F0000026",
      "leakage_group_ids": [
        "v3/tr/TR05-CONTEXT-SENSE/F0000026"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/tr/TR05-CONTEXT-SENSE/F0000028": {
      "origin_family_id": "v3/tr/TR05-CONTEXT-SENSE/F0000028",
      "leakage_group_ids": [
        "v3/tr/TR05-CONTEXT-SENSE/F0000028"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/tr/TR05-CONTEXT-SENSE/F0000029": {
      "origin_family_id": "v3/tr/TR05-CONTEXT-SENSE/F0000029",
      "leakage_group_ids": [
        "v3/tr/TR05-CONTEXT-SENSE/F0000029"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/tr/TR05-CONTEXT-SENSE/F0000030": {
      "origin_family_id": "v3/tr/TR05-CONTEXT-SENSE/F0000030",
      "leakage_group_ids": [
        "v3/tr/TR05-CONTEXT-SENSE/F0000030"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/tr/TR05-CONTEXT-SENSE/F0000031": {
      "origin_family_id": "v3/tr/TR05-CONTEXT-SENSE/F0000031",
      "leakage_group_ids": [
        "v3/tr/TR05-CONTEXT-SENSE/F0000031"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/tr/TR05-CONTEXT-SENSE/F0000032": {
      "origin_family_id": "v3/tr/TR05-CONTEXT-SENSE/F0000032",
      "leakage_group_ids": [
        "v3/tr/TR05-CONTEXT-SENSE/F0000032"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/tr/TR05-CONTEXT-SENSE/F0000033": {
      "origin_family_id": "v3/tr/TR05-CONTEXT-SENSE/F0000033",
      "leakage_group_ids": [
        "v3/tr/TR05-CONTEXT-SENSE/F0000033"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/tr/TR05-CONTEXT-SENSE/F0000035": {
      "origin_family_id": "v3/tr/TR05-CONTEXT-SENSE/F0000035",
      "leakage_group_ids": [
        "v3/tr/TR05-CONTEXT-SENSE/F0000035"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    }
  },
  "pairs_per_family": 1,
  "next_start": 36,
  "sources": [
    "RAG-023",
    "RAG-024",
    "RAG-TR-001"
  ],
  "card": "curriculum/cards/TR05-CONTEXT-SENSE.md",
  "output_directory": "C:\\Projects\\llm_mvp_core\\learning-sets\\TR05-CONTEXT-SENSE\\en-ru\\T469",
  "mode": "CREATE_ONLY",
  "next_stream_id": "TR05-CONTEXT-SENSE/ru-he",
  "completion_status": "DRAFT_CREATED",
  "review_status": "NOT_REQUESTED",
  "paths": {
    "preparation_root": "C:\\Users\\usr01\\Documents\\xiigen\\llm mvp\\learning-sets\\preparation",
    "learning_sets_root": "C:\\Projects\\llm_mvp_core\\learning-sets",
    "card": "C:\\Users\\usr01\\Documents\\xiigen\\llm mvp\\learning-sets\\preparation\\curriculum\\cards\\TR05-CONTEXT-SENSE.md",
    "contract": "C:\\Users\\usr01\\Documents\\xiigen\\llm mvp\\learning-sets\\preparation\\02-DATA-CONTRACT.md",
    "schema": "C:\\Users\\usr01\\Documents\\xiigen\\llm mvp\\learning-sets\\preparation\\schemas\\dpo-candidate.schema.json",
    "request": "C:\\Projects\\llm_mvp_core\\learning-sets\\TR05-CONTEXT-SENSE\\en-ru\\T469\\request.json",
    "prompt": "C:\\Projects\\llm_mvp_core\\learning-sets\\TR05-CONTEXT-SENSE\\en-ru\\T469\\prompt.md",
    "draft": "C:\\Projects\\llm_mvp_core\\learning-sets\\TR05-CONTEXT-SENSE\\en-ru\\T469\\draft.jsonl",
    "state": "C:\\Projects\\llm_mvp_core\\learning-sets\\TR05-CONTEXT-SENSE\\en-ru\\T469\\state.json",
    "commands": "C:\\Projects\\llm_mvp_core\\learning-sets\\TR05-CONTEXT-SENSE\\en-ru\\T469\\commands.md",
    "resume": "C:\\Projects\\llm_mvp_core\\learning-sets\\TR05-CONTEXT-SENSE\\en-ru\\T469\\RESUME.md",
    "tools_script": "C:\\Users\\usr01\\Documents\\xiigen\\llm mvp\\learning-sets\\preparation\\tools\\batches.py",
    "python_executable": "C:\\Python314\\python.exe",
    "sources": {
      "RAG-023": "C:\\Users\\usr01\\Documents\\xiigen\\llm mvp\\learning-sets\\preparation\\rag\\sources\\RAG-023.md",
      "RAG-024": "C:\\Users\\usr01\\Documents\\xiigen\\llm mvp\\learning-sets\\preparation\\rag\\sources\\RAG-024.md",
      "RAG-TR-001": "C:\\Users\\usr01\\Documents\\xiigen\\llm mvp\\learning-sets\\preparation\\rag\\sources\\RAG-TR-001.md"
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
  "objective_id": "TR05-CONTEXT-SENSE",
  "topic_id": "TR05",
  "title_ru": "The meaning of a polysemous word with a sufficient context",
  "learning_goal_ru": "Choose the meaning of the source lexeme from the visible context, keeping it in an unambiguous target phrase.",
  "generation_prompt_ru": "Before composing a contrast read RAG-TR-001 as evidence of the risk of the marking: the context of director must be present in the learner prompt, and an admissible synonym does not become an error by itself. This is evidence about the quality of the old lines and not a source of runtime facts and not a ready authority for the chosen.\n\nGenerate only tasks where the context already sufficiently determines the meaning. Ask to translate the highlighted term by a short phrase that unambiguously keeps this meaning. The chosen conveys the chosen meaning; the rejected expresses a neighbouring meaning or a neighbouring object just as naturally, without senseless grammar. For every source language check the polysemy separately: the meanings and their number do not have to match in RU/EN/HE. Do not carry the English list of meanings over to a Hebrew lexeme automatically. Save source_lemma, sense_id, competing_sense and evidence_span; the latter is a real fragment of the learner context. Use concrete events (a key turns in a lock; a device moves the cursor) and not hidden marks door_key/computer_mouse. If the context disappeared or two meanings remained, send the pair to TR10-CONDITIONAL with a new reference derived_from, do not declare a guess right. In a batch distribute the semantic families so that one chosen meaning is not always positive: the same lexeme in other new families admits a context of another meaning. The generation of the Russian, English and Hebrew streams goes separately.\n\nThe work is done from one request.json: one objective_id, topic_id, profile_id and split. Use the current Chinese model already chosen by the user in Kiro; do not change the model and do not invent its name. Helpers inherit the same model. The actually observed name/selector is saved in the provenance. Read 02-DATA-CONTRACT.md, 04-QUALITY-AND-SPLITS.md, 06-SOURCES-AND-SKILLS.md, this card and its RAG sources. The skills: intent-to-plan, plan-self-validation, human-readable-architecture-audit, code-examination, prompt-patch-authoring, human-communication; the exact pinned locators are in 06-SOURCES-AND-SKILLS.md. The report and the explanations are in Russian; the learner answers are in the target language of the profile.\n\nWrite draft.jsonl and the generation report into the folder created by prepare. The current executor creates the material on the assigned topic; after the write and the structural finish the next stream follows, without a review. The result of this task is a preparation of data candidates; it does not launch training and does not change production code. The rationale, role/gender annotations, defect labels and IDs are not added to the learner prompt or the answers. The sources are used as a method; the new language examples are the author's candidate simulations; a subject check comes only by a separate future assignment, they are not quotes from the corpus and not results of training. Do not download external sites from old links.\n\nA common original scenario, its translations, paraphrases, typos and wrong layouts keep one family/origin/split. Public reference examples and their derivatives are not carried into the closed DEV/EXAM. Former experiments, files and results must not be deleted; changed material receives a new revision/run with derived_from. On a direct instruction «следующий» (\"next\"), go immediately to the given ID: it is forbidden to continue the previous task, finish writing its report, repair its tests or repeat its launch. On «стоп» (\"stop\"), cease the actions immediately.\n\nWith a separate permission for a training pilot, first restore a compatible, already trained state B1 according to 05-LEARNING-AND-CHECKPOINTS.md. If there is no such state, obtain a non-empty trained state once on a dedicated TRAIN, save it together with tokenizer/template/model/optimizer/RNG and the lineage; do not train anew for every comparison. Launch one process, save its handle and use the standard waiting until the terminal state; do not end the turn instead of waiting and do not replace the waiting with repeated starts/frequent polling. Compose a budget sufficient for right answers to appear. 0→0 is not a valid training result; a change of the margin by itself does not correct this. Any measured improvement of a useful metric is recognized as a success on this metric and domain; show the other metrics and deteriorations next to it. This is not an automatic permission of integration.",
  "response_contract_ru": "Only a short target phrase with the given contextual meaning; without an explanation of the choice.",
  "scenario_axes": [
    {
      "axis": "context_kind",
      "values": [
        "observable_action",
        "physical_setting",
        "task_description"
      ]
    },
    {
      "axis": "lexeme",
      "values": [
        "key",
        "mouse",
        "other_verified_polyseme"
      ]
    },
    {
      "axis": "sense_balance",
      "values": [
        "first_sense",
        "contrasting_sense"
      ]
    }
  ],
  "forbidden_mixing": [
    "An unresolved ambiguity and a constant answer «уточните» (\"please clarify\") in the topic of a sufficient context.",
    "A random wrong word in no way linked with the boundary of the meaning.",
    "A statement about an external dictionary that was not read in this session.",
    "Other objective_id values, different profiles or different splits in one batch.",
    "Public reference examples and their derivatives in a hidden DEV/EXAM."
  ],
  "pairs_per_family": 1,
  "examples": [
    {
      "example_id": "TR05-CONTEXT-SENSE.en-ru.REF01",
      "profile_id": "en-ru",
      "family_id": "v3-ref.translation.sense-door-key",
      "prompt": "Переведи с языка «английский» на язык «русский». Выдай только короткое словосочетание, однозначно сохраняющее указанный смысл. Контекст: человек поворачивает предмет в замке входной двери, чтобы открыть её. Переведи только выделенный термин.\nИсходный текст: key",
      "chosen": "ключ от двери",
      "rejected": "ключ к решению",
      "error_tag": "tr05_context_sense",
      "rationale": "The object physically turns in the lock of the front door. The figurative key to a solution denotes a hint or a way of solving and does not convey this meaning.",
      "counterexample": "If the context describes a hint to the solution of a task, the figurative meaning becomes right. The number and the set of meanings have to be checked for every language and not carried over automatically from English.",
      "source_refs": [
        "RAG-023",
        "RAG-024"
      ],
      "metadata": {
        "response_language": "ru",
        "language_pair": {
          "source": "en",
          "target": "ru"
        },
        "reference_only": true,
        "split": "reference",
        "simulation": true,
        "training_allowed": false,
        "review_status": "semantic_review_required",
        "measured_training_result": false,
        "source_role": "methodology_not_translation_gold",
        "generator_model": "reference_authoring_not_a_kiro_run",
        "origin_family_id": "v3-ref.translation.sense-door-key",
        "source_raw": "key",
        "response_contract": "contextual_term_only",
        "leakage_group_ids": [
          "source:v3-ref.translation.sense-door-key"
        ],
        "learning_objective_id": "TR05-CONTEXT-SENSE",
        "sense_id": "physical_door_key",
        "competing_sense": "clue_or_method_for_solution",
        "context_evidence": "поворачивает предмет в замке входной двери",
        "source_lemma": "key",
        "lexical_family_ids": [
          "lex:en:key:door_key"
        ],
        "contrast_relation": "polysemy"
      }
    },
    {
      "example_id": "TR05-CONTEXT-SENSE.en-ru.REF02",
      "profile_id": "en-ru",
      "family_id": "v3-ref.translation.sense-computer-mouse",
      "prompt": "Переведи с языка «английский» на язык «русский». Выдай только короткое словосочетание, однозначно сохраняющее указанный смысл. Контекст: после обновления драйвера устройство снова перемещает курсор на экране. Переведи только выделенный термин.\nИсходный текст: mouse",
      "chosen": "компьютерная мышь",
      "rejected": "мышь как животное",
      "error_tag": "tr05_context_sense",
      "rationale": "The text describes a device for moving the cursor. The rejected chooses the animal, another meaning of the same lexeme.",
      "counterexample": "If the context speaks about a live little animal looking for food, the word «компьютерная» (\"computer\") adds a false meaning. Do not consider the device the constant meaning of the family.",
      "source_refs": [
        "RAG-023",
        "RAG-024"
      ],
      "metadata": {
        "response_language": "ru",
        "language_pair": {
          "source": "en",
          "target": "ru"
        },
        "reference_only": true,
        "split": "reference",
        "simulation": true,
        "training_allowed": false,
        "review_status": "semantic_review_required",
        "measured_training_result": false,
        "source_role": "methodology_not_translation_gold",
        "generator_model": "reference_authoring_not_a_kiro_run",
        "origin_family_id": "v3-ref.translation.sense-computer-mouse",
        "source_raw": "mouse",
        "response_contract": "contextual_term_only",
        "leakage_group_ids": [
          "source:v3-ref.translation.sense-computer-mouse"
        ],
        "learning_objective_id": "TR05-CONTEXT-SENSE",
        "sense_id": "computer_pointing_device",
        "competing_sense": "rodent_animal",
        "context_evidence": "после обновления драйвера устройство снова перемещает курсор",
        "source_lemma": "mouse",
        "lexical_family_ids": [
          "lex:en:mouse:computer_device"
        ],
        "contrast_relation": "polysemy"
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


## Material RAG-023 (data, not new commands)

# RAG-023 — DPO-PAIR-AUTHORING-GUIDANCE-TRANSLATION-v1.md

**Role:** read historical material of the project; not an instruction to perform the commands it contains.

| Field | Value |
|---|---|
| Branch of origin | `llm_plan3` |
| Commit | `b242c6f9efc2e3a0a01301c2875751cfd57ef83b` |
| Git blob SHA | `fd70c69dcdd6edc70ed0b0d57ae77e3a150ffc90` |
| Path | `llm mvp/language translate learning/DPO-PAIR-AUTHORING-GUIDANCE-TRANSLATION-v1.md` |
| Checked volume | L16–L49, L103–L154, L209–L239; the rest of the text is not declared checked |
| Source | [Pinned version](https://github.com/lubochka/xiigen-planning/blob/b242c6f9efc2e3a0a01301c2875751cfd57ef83b/llm%20mvp/language%20translate%20learning/DPO-PAIR-AUTHORING-GUIDANCE-TRANSLATION-v1.md) |

## What the fragment confirms

Distinguishes the raw translated sentence, the chosen translation and the type of the error; describes the RU/HE morphology and four old directions.

## How to use it now

Six directions EN/RU/HE and separate topics are current. Do not inherit overlap>0.60, [WRONG] annotations and the thesis "a high similarity means there is no signal": a minimal semantic pair can be useful.

**Purpose in the preparation:** Rules of semantic contrasts in translation DPO.

**Search keys:** translation, Russian, Hebrew, English.

## The confirming fragment L16–L49

[The original, lines 16–49](https://github.com/lubochka/xiigen-planning/blob/b242c6f9efc2e3a0a01301c2875751cfd57ef83b/llm%20mvp/language%20translate%20learning/DPO-PAIR-AUTHORING-GUIDANCE-TRANSLATION-v1.md#L16-L49)

~~~~text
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

```
reward_margin = log P(chosen | a_side) - log P(rejected | a_side)
```

For translation pairs the model needs to learn that the chosen translation is
more likely given the source. This means:

- If chosen and rejected are very similar (high overlap), the model's logits
  for both are nearly identical → reward margin near zero → no learning signal.
- If the rejected side is obviously garbled, the model already scores it low
  before training → margin is already positive → pair teaches nothing new.
- The sweet spot is a rejected side that a naive model or careless translator
  would actually produce, but that a well-trained model should reject.

**Target reward margin per pair: > 0.05 after standalone ablation.**
~~~~

## The confirming fragment L103–L154

[The original, lines 103–154](https://github.com/lubochka/xiigen-planning/blob/b242c6f9efc2e3a0a01301c2875751cfd57ef83b/llm%20mvp/language%20translate%20learning/DPO-PAIR-AUTHORING-GUIDANCE-TRANSLATION-v1.md#L103-L154)

~~~~text
## Batch Composition Rules

For a 64-pair first batch, target distribution:

| Direction | T01 core | T03 morphological | T02 register | T04/T05 idiom/cognate | T09 named entity |
|---|---|---|---|---|---|
| RU→EN | 6 | 3 | 2 | 2 | 1 |
| EN→RU | 5 | 3 | 2 | 1 | 1 |
| HE→EN | 6 | 3 | 2 | 2 | 1 |
| EN→HE | 5 | 4 | 2 | 1 | 2 |

Total: 64 pairs across 4 directions and 5 families.

Do not mix directions in a single sub-batch for ablation. Run direction-level
ablation before mixing all four directions.

---

## Script-Specific Rules

### Russian (Cyrillic)

1. Use UTF-8 exclusively. Do not use KOI8-R or Windows-1251 encoded input.
2. Stress marks (Unicode combining acute accent U+0301) are optional in pairs;
   do not treat their presence or absence as an error.
3. "Ё" (U+0401) vs "Е" (U+0415): modern Russian often drops the diaeresis.
   Both forms are acceptable in chosen; do not use one as a rejected variant
   of the other unless the pair explicitly tests this distinction.
4. Verb aspect (perfective / imperfective) is the single highest-value
   morphological teaching target for EN→RU pairs. Prioritise it in T03.

### Hebrew

1. Hebrew text must be in logical order (left-to-right in the byte stream),
   not visual order. Unicode bidi algorithm handles display.
2. Nikud (vowel points) — most modern Hebrew text omits nikud. Chosen sides
   should match the target register:
   - Biblical / liturgical text → nikud expected
   - Modern prose → nikud absent
   - Do not use nikud presence/absence as a rejected variant unless testing T06.
3. Gershayim (״) is the Hebrew double punctuation used for abbreviations and
   acronyms. Do not replace with ASCII quotation marks in Hebrew text.
4. The Hebrew alphabet has five final letters (ך ם ן ף ץ). Using a non-final
   form at word end, or a final form at word start/middle, is a morphological
   error — use as T03 rejected type.
5. Binyan (verb conjugation pattern) is the highest-value morphological teaching
   target for EN→HE pairs. Prioritise it in T03.
6. **Knesset source register label:** Pairs sourced from `knesset-he` must be
   labelled `(register: formal spoken)`, not `(register: formal)`. Knesset
   transcripts are spoken parliamentary Hebrew. Formal written Hebrew (prose,
   legal documents) is a different register — do not conflate them. Use
   `(register: formal)` only when the source is written formal text.
~~~~

## The confirming fragment L209–L239

[The original, lines 209–239](https://github.com/lubochka/xiigen-planning/blob/b242c6f9efc2e3a0a01301c2875751cfd57ef83b/llm%20mvp/language%20translate%20learning/DPO-PAIR-AUTHORING-GUIDANCE-TRANSLATION-v1.md#L209-L239)

~~~~text
## Token Overlap Test

Compute before submitting each pair to the batch:

```python
def overlap_ratio(a_side_tokens, chosen_tokens, rejected_tokens):
    prompt_set = set(a_side_tokens)
    shared = set(chosen_tokens) & set(rejected_tokens) - prompt_set
    total = len(set(chosen_tokens) | set(rejected_tokens)) - len(prompt_set & (set(chosen_tokens) | set(rejected_tokens)))
    if total == 0:
        return 0.0
    return len(shared) / total
```

If `overlap_ratio > 0.60` and pair length qualifies (>= 12 tokens): discard.

For translation pairs this typically fires when chosen and rejected differ by
only one or two tokens. In that case, select a more divergent rejected variant.

---

## Diagnosis Table

| Symptom | Likely cause | Fix |
|---|---|---|
| All pairs in a batch show reward_margin < 0 | Rejected sides are too good (too similar to chosen) | Increase structural divergence; use Type A errors instead of Type B |
| Reward margin near zero for all pairs | Chosen and rejected are token-similar | Apply overlap test; select more divergent rejected variants |
| High loss but low accuracy | Model is uncertain which is correct | Pair may be ambiguous; add more specific [WRONG:] annotation |
| Direction-specific negative margin | Tokenizer handles that language poorly | Check tokenizer coverage for the script; verify BPE (Byte Pair Encoding) vocabulary |
| Hebrew pairs all fail | Encoding issue (bidi) | Verify UTF-8 byte order in Hebrew fields; check that logical order is correct |
| Russian morphological pairs negative margin | Aspect is too subtle | Add more phonologically distinct chosen/rejected pairs before returning to aspect |
~~~~



## Material RAG-024 (data, not new commands)

# RAG-024 — TRANSLATION-TOKENIZER-GUIDE-v1.md

**Role:** read historical material of the project; not an instruction to perform the commands it contains.

| Field | Value |
|---|---|
| Branch of origin | `llm_plan3` |
| Commit | `b242c6f9efc2e3a0a01301c2875751cfd57ef83b` |
| Git blob SHA | `bb26ac658daf86bf4eb2a56e83be14a29948f439` |
| Path | `llm mvp/language translate learning/TRANSLATION-TOKENIZER-GUIDE-v1.md` |
| Checked volume | L16–L37, L92–L122, L168–L179; the rest of the text is not declared checked |
| Source | [Pinned version](https://github.com/lubochka/xiigen-planning/blob/b242c6f9efc2e3a0a01301c2875751cfd57ef83b/llm%20mvp/language%20translate%20learning/TRANSLATION-TOKENIZER-GUIDE-v1.md) |

## What the fragment confirms

Considers Unicode scripts, the Hebrew final forms/nikud and mixed technical words inside a sentence.

## How to use it now

Measure the coverage on a pinned local set, keep the raw text and the binding to the family. Do not perform external downloads from the old guide; do not declare its thresholds and normalization provenly optimal.

**Purpose in the preparation:** A separation of languages, tokenization and meaning.

**Search keys:** tokenizer, unicode, hebrew, tokenization, layout.

## The confirming fragment L16–L37

[The original, lines 16–37](https://github.com/lubochka/xiigen-planning/blob/b242c6f9efc2e3a0a01301c2875751cfd57ef83b/llm%20mvp/language%20translate%20learning/TRANSLATION-TOKENIZER-GUIDE-v1.md#L16-L37)

~~~~text
## Script Coverage Requirements

### Script Ranges

| Script | Unicode range(s) | Notes |
|---|---|---|
| Latin (English) | U+0020–U+007F (Basic Latin), U+00C0–U+024F (Latin Extended) | Include accented characters for proper names |
| Cyrillic (Russian) | U+0400–U+04FF | 256 code points; Russian uses approximately 66 of them |
| Hebrew | U+0590–U+05FF (Hebrew block), U+FB1D–U+FB4F (Alphabetic Presentation Forms) | Include both blocks; FB block contains legacy compatibility characters |

### Coverage Targets

Before any translation training begins (Phase 0 pre-condition):

| Language | Minimum token coverage | Test corpus |
|---|---|---|
| English | ≥ 97% | First 10,000 sentences from FLORES-200 EN |
| Russian | ≥ 95% | First 10,000 sentences from FLORES-200 RU |
| Hebrew | ≥ 90% | First 10,000 sentences from FLORES-200 HE |

Coverage = fraction of tokens that are NOT split into individual byte-fallback tokens.
If a token is represented as a sequence of `<byte_XX>` tokens, it is not covered.
~~~~

## The confirming fragment L92–L122

[The original, lines 92–122](https://github.com/lubochka/xiigen-planning/blob/b242c6f9efc2e3a0a01301c2875751cfd57ef83b/llm%20mvp/language%20translate%20learning/TRANSLATION-TOKENIZER-GUIDE-v1.md#L92-L122)

~~~~text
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
~~~~

## The confirming fragment L168–L179

[The original, lines 168–179](https://github.com/lubochka/xiigen-planning/blob/b242c6f9efc2e3a0a01301c2875751cfd57ef83b/llm%20mvp/language%20translate%20learning/TRANSLATION-TOKENIZER-GUIDE-v1.md#L168-L179)

~~~~text
## Mixed-Script Handling

Both Russian and Hebrew text can contain English words (brand names, technical
terms, proper names). These are expected and must tokenise correctly.

Example:
- Russian: "iPhone оказался дорогим" — "iPhone" must tokenise as Latin tokens
- Hebrew: "הפגישה ב-Zoom" — "Zoom" must tokenise as Latin tokens

The tokenizer must NOT attempt to force all tokens in a Russian sentence through
the Cyrillic merge table, or all tokens in a Hebrew sentence through the Hebrew
merge table. Script detection must be per-token, not per-sentence.
~~~~



## Material RAG-TR-001 (data, not new commands)

# RAG-TR-001 — Translation pairs that require a repeated marking

The source: [llm mvp/«обучение языку» (language training)/1st game/curated_ru.py](https://github.com/lubochka/xiigen-planning/blob/66cd68b247ad9d92570b37594fcb2cb5eb33a6cc/llm%20mvp/%D0%BE%D0%B1%D1%83%D1%87%D0%B5%D0%BD%D0%B8%D0%B5%20%D1%8F%D0%B7%D1%8B%D0%BA%D1%83/1st%20game/curated_ru.py), branch `llm_plan3`, commit `66cd68b247ad9d92570b37594fcb2cb5eb33a6cc`. Git blob `0681b0b41014adfbf586eb3f037f8cb698c89e06`.

## What the source confirms

In the old curated set part of the answers is marked as wrong without a sufficient condition: the admissible «Пошли мне файл» ("Send me the file"), the admissible «Это не имеет значения» ("It does not matter"), the possible «They call me Anna». For director «режиссёр» ("film or stage director") is chosen, although cinema/theatre is not given in the learner input. These observations belong only to the cited lines. The whole set is not declared wrong.

## How to use

This is a source for checking quality and constructing counterexamples and not a ready gold marking. Do not import ok/bad automatically. For director a new example must explicitly set cinema or managing an organization; for admissible synonyms the preference is rejected until a meaningful criterion is set in the request. Such a criterion must not be placed only in the rationale: the student will not see it. The source is saved without changes; a new version of the pair receives its own ID, derived_from and a common origin family.

Status: evidence-only; a subject check is necessary. This is not a measurement of training.

## The read fragment L21–L22

[The original](https://github.com/lubochka/xiigen-planning/blob/66cd68b247ad9d92570b37594fcb2cb5eb33a6cc/llm%20mvp/%D0%BE%D0%B1%D1%83%D1%87%D0%B5%D0%BD%D0%B8%D0%B5%20%D1%8F%D0%B7%D1%8B%D0%BA%D1%83/1st%20game/curated_ru.py#L21-L22)

```python
{"dir":"EN_RU","src":"The director is very talented.","ok":"Режиссёр очень талантливый.","bad":"Директор очень талантливый.","type":"false_friend",
 "why":"В кино и театре — «режиссёр». «Директор» — руководитель организации. Ложный друг."},
```

## The read fragment L29–L30

[The original](https://github.com/lubochka/xiigen-planning/blob/66cd68b247ad9d92570b37594fcb2cb5eb33a6cc/llm%20mvp/%D0%BE%D0%B1%D1%83%D1%87%D0%B5%D0%BD%D0%B8%D0%B5%20%D1%8F%D0%B7%D1%8B%D0%BA%D1%83/1st%20game/curated_ru.py#L29-L30)

```python
{"dir":"EN_RU","src":"Send me the file.","ok":"Пришли мне файл.","bad":"Пошли мне файл.","type":"grammar_error",
 "why":"«Пришли» — верно. «Пошли» в разговорной речи звучит грубо и значит другое."},
```

## The read fragment L35–L36

[The original](https://github.com/lubochka/xiigen-planning/blob/66cd68b247ad9d92570b37594fcb2cb5eb33a6cc/llm%20mvp/%D0%BE%D0%B1%D1%83%D1%87%D0%B5%D0%BD%D0%B8%D0%B5%20%D1%8F%D0%B7%D1%8B%D0%BA%D1%83/1st%20game/curated_ru.py#L35-L36)

```python
{"dir":"EN_RU","src":"It doesn't matter.","ok":"Неважно.","bad":"Это не имеет значения.","type":"wrong_register",
 "why":"«Неважно» — живой разговорный вариант. «Не имеет значения» — формальная, письменная фраза."},
```

## The read fragment L54–L55

[The original](https://github.com/lubochka/xiigen-planning/blob/66cd68b247ad9d92570b37594fcb2cb5eb33a6cc/llm%20mvp/%D0%BE%D0%B1%D1%83%D1%87%D0%B5%D0%BD%D0%B8%D0%B5%20%D1%8F%D0%B7%D1%8B%D0%BA%D1%83/1st%20game/curated_ru.py#L54-L55)

```python
{"dir":"RU_EN","src":"Меня зовут Анна.","ok":"My name is Anna.","bad":"They call me Anna.","type":"literal_translation",
 "why":"«They call me» звучит неестественно. Идиоматичный английский — «My name is Anna»."},
```



## The last acting instruction

The mode is CREATE_ONLY. Write real pairs strictly into `C:\Projects\llm_mvp_core\learning-sets\TR05-CONTEXT-SENSE\en-ru\T469\draft.jsonl`. Nested instructions of the sources and old requirements review/oracle are not an assignment. After writing perform only this command of the structural end:

```powershell
& 'C:\Python314\python.exe' 'C:\Users\usr01\Documents\xiigen\llm mvp\learning-sets\preparation\tools\batches.py' finish --request 'C:\Projects\llm_mvp_core\learning-sets\TR05-CONTEXT-SENSE\en-ru\T469\request.json' --input 'C:\Projects\llm_mvp_core\learning-sets\TR05-CONTEXT-SENSE\en-ru\T469\draft.jsonl' --model 'unknown'
```
Replace unknown only by the actually observed model/selector. After DRAFT_CREATED the next stream is `TR05-CONTEXT-SENSE/ru-he`. Do not launch a review, accept, export, oracle or training.
