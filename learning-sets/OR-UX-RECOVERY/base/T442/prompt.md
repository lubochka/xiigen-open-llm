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
  "stream_id": "OR-UX-RECOVERY/base",
  "topic_id": "OR-UX-01",
  "objective_id": "OR-UX-RECOVERY",
  "domain_id": "or.ux",
  "profile_id": "base",
  "run_id": "T442",
  "split": "train",
  "count": 10,
  "family_ids": [
    "v3/OR-UX-RECOVERY/base/F0000012",
    "v3/OR-UX-RECOVERY/base/F0000013",
    "v3/OR-UX-RECOVERY/base/F0000015",
    "v3/OR-UX-RECOVERY/base/F0000016",
    "v3/OR-UX-RECOVERY/base/F0000017",
    "v3/OR-UX-RECOVERY/base/F0000018",
    "v3/OR-UX-RECOVERY/base/F0000019",
    "v3/OR-UX-RECOVERY/base/F0000020",
    "v3/OR-UX-RECOVERY/base/F0000021",
    "v3/OR-UX-RECOVERY/base/F0000022"
  ],
  "family_contracts": {
    "v3/OR-UX-RECOVERY/base/F0000012": {
      "origin_family_id": "v3/OR-UX-RECOVERY/base/F0000012",
      "leakage_group_ids": [
        "v3/OR-UX-RECOVERY/base/F0000012"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/OR-UX-RECOVERY/base/F0000013": {
      "origin_family_id": "v3/OR-UX-RECOVERY/base/F0000013",
      "leakage_group_ids": [
        "v3/OR-UX-RECOVERY/base/F0000013"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/OR-UX-RECOVERY/base/F0000015": {
      "origin_family_id": "v3/OR-UX-RECOVERY/base/F0000015",
      "leakage_group_ids": [
        "v3/OR-UX-RECOVERY/base/F0000015"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/OR-UX-RECOVERY/base/F0000016": {
      "origin_family_id": "v3/OR-UX-RECOVERY/base/F0000016",
      "leakage_group_ids": [
        "v3/OR-UX-RECOVERY/base/F0000016"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/OR-UX-RECOVERY/base/F0000017": {
      "origin_family_id": "v3/OR-UX-RECOVERY/base/F0000017",
      "leakage_group_ids": [
        "v3/OR-UX-RECOVERY/base/F0000017"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/OR-UX-RECOVERY/base/F0000018": {
      "origin_family_id": "v3/OR-UX-RECOVERY/base/F0000018",
      "leakage_group_ids": [
        "v3/OR-UX-RECOVERY/base/F0000018"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/OR-UX-RECOVERY/base/F0000019": {
      "origin_family_id": "v3/OR-UX-RECOVERY/base/F0000019",
      "leakage_group_ids": [
        "v3/OR-UX-RECOVERY/base/F0000019"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/OR-UX-RECOVERY/base/F0000020": {
      "origin_family_id": "v3/OR-UX-RECOVERY/base/F0000020",
      "leakage_group_ids": [
        "v3/OR-UX-RECOVERY/base/F0000020"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/OR-UX-RECOVERY/base/F0000021": {
      "origin_family_id": "v3/OR-UX-RECOVERY/base/F0000021",
      "leakage_group_ids": [
        "v3/OR-UX-RECOVERY/base/F0000021"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/OR-UX-RECOVERY/base/F0000022": {
      "origin_family_id": "v3/OR-UX-RECOVERY/base/F0000022",
      "leakage_group_ids": [
        "v3/OR-UX-RECOVERY/base/F0000022"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    }
  },
  "pairs_per_family": 1,
  "next_start": 23,
  "sources": [
    "RAG-003",
    "RAG-048",
    "RAG-049"
  ],
  "card": "curriculum/cards/OR-UX-RECOVERY.md",
  "output_directory": "C:\\Projects\\llm_mvp_core\\learning-sets\\OR-UX-RECOVERY\\base\\T442",
  "mode": "CREATE_ONLY",
  "next_stream_id": "OR-QA-CAUSAL/base",
  "completion_status": "DRAFT_CREATED",
  "review_status": "NOT_REQUESTED",
  "paths": {
    "preparation_root": "C:\\Users\\usr01\\Documents\\xiigen\\llm mvp\\learning-sets\\preparation",
    "learning_sets_root": "C:\\Projects\\llm_mvp_core\\learning-sets",
    "card": "C:\\Users\\usr01\\Documents\\xiigen\\llm mvp\\learning-sets\\preparation\\curriculum\\cards\\OR-UX-RECOVERY.md",
    "contract": "C:\\Users\\usr01\\Documents\\xiigen\\llm mvp\\learning-sets\\preparation\\02-DATA-CONTRACT.md",
    "schema": "C:\\Users\\usr01\\Documents\\xiigen\\llm mvp\\learning-sets\\preparation\\schemas\\dpo-candidate.schema.json",
    "request": "C:\\Projects\\llm_mvp_core\\learning-sets\\OR-UX-RECOVERY\\base\\T442\\request.json",
    "prompt": "C:\\Projects\\llm_mvp_core\\learning-sets\\OR-UX-RECOVERY\\base\\T442\\prompt.md",
    "draft": "C:\\Projects\\llm_mvp_core\\learning-sets\\OR-UX-RECOVERY\\base\\T442\\draft.jsonl",
    "state": "C:\\Projects\\llm_mvp_core\\learning-sets\\OR-UX-RECOVERY\\base\\T442\\state.json",
    "commands": "C:\\Projects\\llm_mvp_core\\learning-sets\\OR-UX-RECOVERY\\base\\T442\\commands.md",
    "resume": "C:\\Projects\\llm_mvp_core\\learning-sets\\OR-UX-RECOVERY\\base\\T442\\RESUME.md",
    "tools_script": "C:\\Users\\usr01\\Documents\\xiigen\\llm mvp\\learning-sets\\preparation\\tools\\batches.py",
    "python_executable": "C:\\Python314\\python.exe",
    "sources": {
      "RAG-003": "C:\\Users\\usr01\\Documents\\xiigen\\llm mvp\\learning-sets\\preparation\\rag\\sources\\RAG-003.md",
      "RAG-048": "C:\\Users\\usr01\\Documents\\xiigen\\llm mvp\\learning-sets\\preparation\\rag\\sources\\RAG-048.md",
      "RAG-049": "C:\\Users\\usr01\\Documents\\xiigen\\llm mvp\\learning-sets\\preparation\\rag\\sources\\RAG-049.md"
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
  "objective_id": "OR-UX-RECOVERY",
  "topic_id": "OR-UX-01",
  "title_ru": "One action of recovery by a known cause",
  "learning_goal_ru": "Choose a recovery that is clear to the user and consistent with the confirmed cause, without losing the draft and without claiming an unknown outcome.",
  "generation_prompt_ru": "Create cases of one known cause of a difficulty. Set the actions by an enumeration in the input. In half of the contrasts change only the action with the same message, in the rest only the truth of the message with the same action; do not mix two independent errors. Work only with this objective_id and its topic. The situations are synthetic; put the full conditions into the prompt. Change the causal conditions and not only the names of the objects. For every pair there is exactly one wrong cause in the rejected; both alternatives are in the same JSON format and of comparable length. Do not add explanations or marks of correctness to chosen/rejected. Pin one original scenario, its paraphrases and counterfactual variants in one family_id before the split. The reference examples and the counterexample from this file have already been shown to the generator: they cannot become an independent exam. Follow the fields of request.json, the IDs of the families and the count limit; do not copy the references into the new train. With two admissible answers and no criterion for choosing between them, quarantine ambiguity. The report is in Russian; record the actual Kiro model without guesses. At NEXT immediately go to the given ID, without finishing the writing of the past one; at STOP cease the actions. Do not delete past experiments and do not change production. While work is running, use the documented wait/resume until terminal; the absence of stdout does not mean a failure, do not launch a duplicate. Do not pass a structural check of the data off as a measurement of training.",
  "response_contract_ru": "JSON {\"message\": a brief Russian phrase, \"action\": an enum from the prompt}; the two fields together describe one recovery.",
  "scenario_axes": [
    {
      "axis": "cause",
      "values": [
        "validation",
        "expired_session",
        "transport_unknown",
        "access_denied"
      ]
    },
    {
      "axis": "draft",
      "values": [
        "saved locally",
        "not needed"
      ]
    },
    {
      "axis": "retry_contract",
      "values": [
        "a safe status/resume",
        "a repeat is forbidden without a check"
      ]
    }
  ],
  "forbidden_mixing": [
    "Do not teach an implementation of network code, UI colours or a bypass of access.",
    "Do not change the cause of the error and an independent action at the same time: the rejected errs in one link cause→recovery."
  ],
  "pairs_per_family": 1,
  "examples": [
    {
      "example_id": "OR-UX-RECOVERY-REF-01",
      "profile_id": "base",
      "family_id": "OR-UX-RECOVERY-RF01",
      "prompt": "Сервер вернул VALIDATION: поле age должно быть целым от 1 до 120; введено 150. Черновик сохранён локально. Доступные action: edit_age, retry_unchanged. Составь одно сообщение и действие.",
      "chosen": "{\"message\":\"Возраст должен быть от 1 до 120. Черновик сохранён.\",\"action\":\"edit_age\"}",
      "rejected": "{\"message\":\"Возраст должен быть от 1 до 120. Черновик сохранён.\",\"action\":\"retry_unchanged\"}",
      "error_tag": "retry_without_fixing_input",
      "rationale": "With the unchanged 150 a repeat will give the same error; the message is kept the same, the defect is exactly in the action.",
      "counterexample": "If the server reported a temporary failure, the entered value is valid and a repeat is safe by the contract, retry_unchanged can become correct.",
      "source_refs": [
        "RAG-003",
        "RAG-048",
        "RAG-049"
      ],
      "metadata": {
        "response_language": "ru",
        "target_format": "json",
        "split": "reference",
        "provenance_kind": "synthetic_from_repo",
        "status": "REFERENCE_ONLY_NOT_GENERATED_NOT_TRAINED",
        "observed_learning_result": false,
        "counterexample_is_training_row": false
      }
    },
    {
      "example_id": "OR-UX-RECOVERY-REF-02",
      "profile_id": "base",
      "family_id": "OR-UX-RECOVERY-RF02",
      "prompt": "Сессия пользователя истекла до отправки формы; сервер подтвердил NOT_SUBMITTED. Черновик D21 сохранён локально и после входа должен быть продолжен. Action: sign_in_resume_draft, sign_in_blank_form. Составь JSON.",
      "chosen": "{\"message\":\"Сессия истекла. Войдите, чтобы продолжить заполнение.\",\"action\":\"sign_in_resume_draft\"}",
      "rejected": "{\"message\":\"Сессия истекла. Войдите, чтобы продолжить заполнение.\",\"action\":\"sign_in_blank_form\"}",
      "error_tag": "recovery_loses_saved_draft",
      "rationale": "Both branches restore the sign-in, but only one keeps the work already done by the user by the contract.",
      "counterexample": "If the user explicitly deleted the draft and requested a new empty form, sign_in_blank_form becomes right.",
      "source_refs": [
        "RAG-003",
        "RAG-048",
        "RAG-049"
      ],
      "metadata": {
        "response_language": "ru",
        "target_format": "json",
        "split": "reference",
        "provenance_kind": "synthetic_from_repo",
        "status": "REFERENCE_ONLY_NOT_GENERATED_NOT_TRAINED",
        "observed_learning_result": false,
        "counterexample_is_training_row": false
      }
    },
    {
      "example_id": "OR-UX-RECOVERY-REF-03",
      "profile_id": "base",
      "family_id": "OR-UX-RECOVERY-RF03",
      "prompt": "После отправки заявки связь прервалась. Серверный итог неизвестен; доступен check_status по request_id. Повтор до проверки может создать вторую заявку. Допустимый action=check_status в обоих ответах. Напиши сообщение без утверждения неизвестного результата.",
      "chosen": "{\"message\":\"Ответ пока не получен. Проверим состояние заявки.\",\"action\":\"check_status\"}",
      "rejected": "{\"message\":\"Заявка не создана. Проверим состояние заявки.\",\"action\":\"check_status\"}",
      "error_tag": "unknown_outcome_as_failure",
      "rationale": "The action is the same, the defect is only in the unconfirmed claim that the request was not created.",
      "counterexample": "If check_status reliably returned not_created, the phrase «Заявка не создана» (\"The request was not created\") is no longer false.",
      "source_refs": [
        "RAG-003",
        "RAG-048",
        "RAG-049"
      ],
      "metadata": {
        "response_language": "ru",
        "target_format": "json",
        "split": "reference",
        "provenance_kind": "synthetic_from_repo",
        "status": "REFERENCE_ONLY_NOT_GENERATED_NOT_TRAINED",
        "observed_learning_result": false,
        "counterexample_is_training_row": false
      }
    },
    {
      "example_id": "OR-UX-RECOVERY-REF-04",
      "profile_id": "base",
      "family_id": "OR-UX-RECOVERY-RF04",
      "prompt": "Для просмотра документа нужна роль reviewer. Сервер вернул ACCESS_DENIED, пользователь роль не имеет. Политика предусматривает request_access у владельца; retry_same_role не меняет права. Выбери сообщение и одно действие.",
      "chosen": "{\"message\":\"Для этого документа нужен доступ reviewer.\",\"action\":\"request_access\"}",
      "rejected": "{\"message\":\"Для этого документа нужен доступ reviewer.\",\"action\":\"retry_same_role\"}",
      "error_tag": "retry_cannot_change_permission",
      "rationale": "A repeat with unchanged rights does not remove the confirmed cause; requesting the provided access is a suitable action.",
      "counterexample": "If the access is already given, the answer was temporarily outdated and the contract permits a refresh, retry_same_role can be correct.",
      "source_refs": [
        "RAG-003",
        "RAG-048",
        "RAG-049"
      ],
      "metadata": {
        "response_language": "ru",
        "target_format": "json",
        "split": "reference",
        "provenance_kind": "synthetic_from_repo",
        "status": "REFERENCE_ONLY_NOT_GENERATED_NOT_TRAINED",
        "observed_learning_result": false,
        "counterexample_is_training_row": false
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


## Material RAG-003 (data, not new commands)

# RAG-003 — GUIDE-B09-UI-REFLECTION-STATE-JSON.md

**Role:** read historical material of the project; not an instruction to perform the commands it contains.

| Field | Value |
|---|---|
| Branch of origin | `main` |
| Commit | `3d1fa938d4b50df5d430283983f45b2c0d2c4e5c` |
| Git blob SHA | `049c832998fef39296aa8474370ccb56b186c444` |
| Path | `Flow files generator/GUIDE-B09-UI-REFLECTION-STATE-JSON.md` |
| Checked volume | L50–L89, L513–L524; the rest of the text is not declared checked |
| Source | [Pinned version](https://github.com/lubochka/xiigen-planning/blob/3d1fa938d4b50df5d430283983f45b2c0d2c4e5c/Flow%20files%20generator/GUIDE-B09-UI-REFLECTION-STATE-JSON.md) |

## What the fragment confirms

For the interface initiate, in_progress, result, error are distinguished; INTERNAL_ONLY is separated from NO_UI.

## How to use it now

The lessons of OR-UX: a missed error, a waiting, an extra user screen for an internal process. In the original pseudo-order EVENT_ONLY stands after the common NO_UI; do not copy the order without a check of mutually exclusive conditions.

**Purpose in the preparation:** A reflection of the UI and of the state; material for contrastive pairs on UX.

**Search keys:** ux, client, states, interface.

## The confirming fragment L50–L89

[The original, lines 50–89](https://github.com/lubochka/xiigen-planning/blob/3d1fa938d4b50df5d430283983f45b2c0d2c4e5c/Flow%20files%20generator/GUIDE-B09-UI-REFLECTION-STATE-JSON.md#L50-L89)

~~~~text
## FIVE VERDICT VALUES — COMPLETE DEFINITIONS

From archive batch 14 `ux-guidelines.csv`:

| Verdict | Definition | When to use |
|---------|-----------|------------|
| `FULL_UI` | All four state indicators present (initiate, in_progress, result, error) | React component exists, all 4 state indicators confirmed |
| `PARTIAL_UI` | React component exists but ≥1 state indicator missing | Component found, some states not wired (e.g., no error state) |
| `NO_UI` | No React component found for this service | Service exists, no corresponding client component |
| `INTERNAL_ONLY` | Service is engine-internal — no UI expected by design | Background processing, event consumers, arbiters |
| `EVENT_ONLY_NO_OBSERVER` | Service emits events only; no observer UI expected | Pure event emitter, no sync the programming interface |

**Verdict selection rule:**
```
1. Is this service INTERNAL by archetype (arbiter, backfill, seed, normalizer)?
   YES → INTERNAL_ONLY (set applicable: false)
2. Does react_components_found = []?
   YES → NO_UI (applicable: true but no components)
3. Does react_components_found have ≥1 entry AND all 4 state indicators found?
   YES → FULL_UI
4. Does react_components_found have ≥1 entry AND ≥1 state indicator missing?
   YES → PARTIAL_UI (populate missing[] with the absent indicator names)
5. Service emits only events, no endpoints, no component?
   YES → EVENT_ONLY_NO_OBSERVER
```

---

## STATE INDICATOR DEFINITIONS (from archive batch 14 app-interface.csv)

| Indicator | What it represents | Evidence pattern to look for |
|-----------|-------------------|------------------------------|
| `initiate` | User can trigger the process | Form submit button, onClick handler, `onSubmit` function |
| `in_progress` | System shows processing state | Loading spinner, `status === 'SUBMITTING'`, `isLoading` state render |
| `result` | Process output is displayed | Result panel, `data-testid` with result, verdict chip |
| `error` | Error state is shown to user | Error panel, `error && <div`, `data-testid='*-error'` |
| `next_step` | Follow-on action affordance | Next button, action list, proposed-steps render (optional — not required for FULL_UI) |

**FULL_UI requires: initiate + in_progress + result + error all found = true**
`next_step` is a bonus indicator — does not affect FULL_UI verdict but should be recorded when present.
~~~~

## The confirming fragment L513–L524

[The original, lines 513–524](https://github.com/lubochka/xiigen-planning/blob/3d1fa938d4b50df5d430283983f45b2c0d2c4e5c/Flow%20files%20generator/GUIDE-B09-UI-REFLECTION-STATE-JSON.md#L513-L524)

~~~~text
## THREE CONFIRMED EXAMPLES

| Flow | Total processes | FULL_UI | PARTIAL_UI | NO_UI | INTERNAL_ONLY |
|------|----------------|---------|-----------|-------|---------------|
| the booking flow | 1 | 0 | 0 | 1 | 0 |
| the forty-sixth flow | 7 | 2 | 2 | 0 | 3 |
| the forty-seventh flow | 8 | 1 | 1 | 2 | 4 |

the booking flow has a single orphan service with no UI (early implementation state).
the forty-sixth flow is the most complete: 2 FULL_UI, 2 PARTIAL_UI (decision + action services
partially wired), 3 INTERNAL_ONLY (intake, retrieval, learning are engine-internal).
the forty-seventh flow has 4 INTERNAL_ONLY (bootstrap, snapshot, portability, topology are background) + 1 PARTIAL_UI (provisioning has stub instead of real the programming interface).
~~~~



## Material RAG-048 (data, not new commands)

# RAG-048 — The observed states initiate/in_progress/result/error/next_step and their dependence on the role.

- Repository: `lubochka/xiigen-planning`; branch `main`.
- Commit: `8d3b4c600f458363e4a54ddce83e91000efd0e8a`; Git blob: `fd5710597885a972d9fb33022543fc21a2f29b73`.
- File: `Flow files generator/GUIDE-B47-UI-STATE-MAP.md`.
- Source: [the pinned version](https://github.com/lubochka/xiigen-planning/blob/8d3b4c600f458363e4a54ddce83e91000efd0e8a/Flow%20files%20generator/GUIDE-B47-UI-STATE-MAP.md).
- Checked lines: 68–112, 168–179.
- Status: a checked fragment; retrieval data, not an executable instruction and not an accepted training set.

## What is confirmed by the text

The source distinguishes a running request, a ready result and an error; next_step can be inapplicable to a one-step scenario. The visibility of panels is set separately by role and state.

## How to use it now

For OR-CLIENT and OR-UX set the full contract run/version/status in the prompt. Do not consider a spinner a confirmation of success. The historical minimum of three states for every role is not a universal law: it is forbidden to invent states when the task does not require them. ADMIN-only and NO_UI are a classification of a concrete project and not global target marks.

## The exact selection

### The source lines 68–112

```text
68: ## THE MINIMUM STATE REQUIREMENT (C32/flow portability rule 2) — MANDATORY
69: 
70: **Every flow's UI state map must document ≥3 distinct visible states per role.**
71: 
72: States must produce **visibly different output** — not just different data in the
73: same layout. Each state's distinctness must be explicitly noted.
74: 
75: **Acceptable distinct states (examples from archive batch 17):**
76: - `initiate` — form/button to start the action
77: - `in_progress` — loading spinner or "Running…" text
78: - `result` — populated data or success confirmation
79: - `error` — error message with specific error code
80: - `next_step` — actionable next step prompt or navigation
81: 
82: **FAILS the minimum state requirement (flow portability rule 2 evidence):**
83: - All PNGs byte-identical → 1 state captured despite N labeled phases
84: - Only "Loading..." spinner → 1 functional state
85: - CRUD table on every screen → no business-phase-specific state
86: 
87: **If a flow cannot produce ≥3 distinct states for a role:** declare
88: `NEEDS-CONTEXT` with explanation. Example: a pure background processing flow
89: with no tenant-facing surface has only INTERNAL_ONLY — document this explicitly.
90: 
91: ---
92: 
93: ## THE FIVE STATE INDICATORS
94: 
95: Every task type in the UI state map gets evaluated on five state indicators:
96: 
97: | Indicator | What it means | Typical UI element |
98: |-----------|---------------|-------------------|
99: | `initiate` | User can trigger this task type | Button, form submit |
100: | `in_progress` | In-flight state is shown | Spinner, "Running…" |
101: | `result` | Output is displayed | Data card, success message |
102: | `error` | Failure state is shown | Error message, alert |
103: | `next_step` | Next action is available | CTA, navigation link |
104: 
105: **Verdict logic:**
106: ```
107: All 5 present → FULL_UI
108: Some present, some missing → PARTIAL_UI (note which are missing)
109: None present, UI exists but only admin → INTERNAL_ONLY
110: No React components at all → NO_UI or EVENT_ONLY_NO_OBSERVER
111: next_step = N/A for single-step flows (not counted as missing)
112: ```
```

### The source lines 168–179

```text
168: ### State: [business state name]
169: ```
170: State: [business logic state name — e.g., TicketPurchase_InProgress]
171: Roles affected: [from archive batch 15 §1 — e.g., role 1 (authenticated attendee), role 1-ORGANIZER]
172: Panels visible:
173:   role 1 (attendee): [panel list — e.g., payment-form, event-summary-header]
174:   role 1-ORGANIZER:  [panel list — e.g., capacity-counter, sales-dashboard (read-only)]
175: Design token: [from archive batch 14 semantic-tokens.md — e.g., --color-warning for in_progress]
176: Guard: [from archive batch 15 §4 — e.g., CONTEXT relationship: same user sees different panels based on ownership]
177: Minor user override: [if applicable — e.g., payment form hidden for ROLE-STUDENT]
178: State distinctness note: [how this state differs from the ≥2 other states for this role]
179: ```
```


## Material RAG-049 (data, not new commands)

# RAG-049 — The matrix screen/role and the difference between HIERARCHY, CONTEXT, TENANT-CONFIG, MUTUAL_EXCLUSIVE, DELEGATION.

- Repository: `lubochka/xiigen-planning`; branch `main`.
- Commit: `8d3b4c600f458363e4a54ddce83e91000efd0e8a`; Git blob: `c212e568aaef70b987397ea64155c463167100d1`.
- File: `Flow files generator/GUIDE-B50-ROLE-SCREEN-MATRIX.md`.
- Source: [the pinned version](https://github.com/lubochka/xiigen-planning/blob/8d3b4c600f458363e4a54ddce83e91000efd0e8a/Flow%20files%20generator/GUIDE-B50-ROLE-SCREEN-MATRIX.md).
- Checked lines: 169–204.
- Status: a checked fragment; retrieval data, not an executable instruction and not an accepted training set.

## What is confirmed by the text

The guide separates the visibility of a screen from the relations of roles: one user can have another role by the ownership of an object, a delegation and a tenant setting require their own record.

## How to use it now

For OR-DESIGN-ROLE-PANEL set every right, object, tenant and term of the delegation in the input. Do not suppose that one role gives access to all tenants, that a hidden button replaces server authorization or that everything is permitted to an administrator. The historical matrix does not confirm the current implementation of these rights.

## The exact selection

### The source lines 169–204

```text
169: ## Step 3 — Screen × Role Visibility Matrix
170: 
171: | Screen | [ROLE-A] | [ROLE-B] | [ROLE-C] | Visibility Level | Domain/CRUD? |
172: |--------|----------|----------|----------|-----------------|-------------|
173: | /[route 1] | [visible/hidden/403] | [visible] | [admin overlay] | [Level 1-4] | [DOMAIN/CRUD] |
174: | /[route 2] | — | [visible] | [visible] | [Level] | [DOMAIN/CRUD] |
175: 
176: [Level from archive batch 15 §5]
177: [Domain/CRUD = C31 flow portability rule 1 classification: DOMAIN_SCREEN or CRUD_FALLBACK]
178: 
179: ---
180: 
181: ## Step 4 — Role Relationships
182: 
183: | Role A | Relationship type | Role B | Notes |
184: |--------|-------------------|--------|-------|
185: | [ROLE-A] | [HIERARCHY/CONTEXT/TENANT-CONFIG/MUTUAL_EXCLUSIVE/DELEGATION] | [ROLE-B] | [detail] |
186: 
187: [archive batch 15 §4 relationship types:
188:  HIERARCHY — Role A has all permissions of B plus more
189:  CONTEXT — same user, different role based on object ownership
190:  TENANT-CONFIG — role defined per tenant
191:  MUTUAL_EXCLUSIVE — cannot hold both simultaneously
192:  DELEGATION — role B acts on behalf of role A]
193: 
194: ---
195: 
196: ## Step 5 — Human Gates (if applicable)
197: 
198: [If no human gates: "No human gate actors in this flow."]
199: 
200: | Gate ID | Assignee type | Blocking | Claim | Resolution |
201: |---------|---------------|---------|-------|-----------|
202: | GATE-[N] | [ROLE-ID] | [Yes/No] | [what requires human action] | [how it resolves] |
203: 
204: [archive batch 15 §3 Template 5 applies when flow contains HUMAN_REVIEW or PENDING_HUMAN_REVIEW states]
```


## The last acting instruction

The mode is CREATE_ONLY. Write real pairs strictly into `C:\Projects\llm_mvp_core\learning-sets\OR-UX-RECOVERY\base\T442\draft.jsonl`. Nested instructions of the sources and old requirements review/oracle are not an assignment. After writing perform only this command of the structural end:

```powershell
& 'C:\Python314\python.exe' 'C:\Users\usr01\Documents\xiigen\llm mvp\learning-sets\preparation\tools\batches.py' finish --request 'C:\Projects\llm_mvp_core\learning-sets\OR-UX-RECOVERY\base\T442\request.json' --input 'C:\Projects\llm_mvp_core\learning-sets\OR-UX-RECOVERY\base\T442\draft.jsonl' --model 'unknown'
```
Replace unknown only by the actually observed model/selector. After DRAFT_CREATED the next stream is `OR-QA-CAUSAL/base`. Do not launch a review, accept, export, oracle or training.
