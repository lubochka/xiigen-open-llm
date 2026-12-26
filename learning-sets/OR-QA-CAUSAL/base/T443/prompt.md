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
  "stream_id": "OR-QA-CAUSAL/base",
  "topic_id": "OR-QA-01",
  "objective_id": "OR-QA-CAUSAL",
  "domain_id": "or.qa",
  "profile_id": "base",
  "run_id": "T443",
  "split": "train",
  "count": 10,
  "family_ids": [
    "v3/OR-QA-CAUSAL/base/F0000013",
    "v3/OR-QA-CAUSAL/base/F0000014",
    "v3/OR-QA-CAUSAL/base/F0000015",
    "v3/OR-QA-CAUSAL/base/F0000019",
    "v3/OR-QA-CAUSAL/base/F0000020",
    "v3/OR-QA-CAUSAL/base/F0000021",
    "v3/OR-QA-CAUSAL/base/F0000022",
    "v3/OR-QA-CAUSAL/base/F0000024",
    "v3/OR-QA-CAUSAL/base/F0000026",
    "v3/OR-QA-CAUSAL/base/F0000027"
  ],
  "family_contracts": {
    "v3/OR-QA-CAUSAL/base/F0000013": {
      "origin_family_id": "v3/OR-QA-CAUSAL/base/F0000013",
      "leakage_group_ids": [
        "v3/OR-QA-CAUSAL/base/F0000013"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/OR-QA-CAUSAL/base/F0000014": {
      "origin_family_id": "v3/OR-QA-CAUSAL/base/F0000014",
      "leakage_group_ids": [
        "v3/OR-QA-CAUSAL/base/F0000014"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/OR-QA-CAUSAL/base/F0000015": {
      "origin_family_id": "v3/OR-QA-CAUSAL/base/F0000015",
      "leakage_group_ids": [
        "v3/OR-QA-CAUSAL/base/F0000015"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/OR-QA-CAUSAL/base/F0000019": {
      "origin_family_id": "v3/OR-QA-CAUSAL/base/F0000019",
      "leakage_group_ids": [
        "v3/OR-QA-CAUSAL/base/F0000019"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/OR-QA-CAUSAL/base/F0000020": {
      "origin_family_id": "v3/OR-QA-CAUSAL/base/F0000020",
      "leakage_group_ids": [
        "v3/OR-QA-CAUSAL/base/F0000020"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/OR-QA-CAUSAL/base/F0000021": {
      "origin_family_id": "v3/OR-QA-CAUSAL/base/F0000021",
      "leakage_group_ids": [
        "v3/OR-QA-CAUSAL/base/F0000021"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/OR-QA-CAUSAL/base/F0000022": {
      "origin_family_id": "v3/OR-QA-CAUSAL/base/F0000022",
      "leakage_group_ids": [
        "v3/OR-QA-CAUSAL/base/F0000022"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/OR-QA-CAUSAL/base/F0000024": {
      "origin_family_id": "v3/OR-QA-CAUSAL/base/F0000024",
      "leakage_group_ids": [
        "v3/OR-QA-CAUSAL/base/F0000024"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/OR-QA-CAUSAL/base/F0000026": {
      "origin_family_id": "v3/OR-QA-CAUSAL/base/F0000026",
      "leakage_group_ids": [
        "v3/OR-QA-CAUSAL/base/F0000026"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/OR-QA-CAUSAL/base/F0000027": {
      "origin_family_id": "v3/OR-QA-CAUSAL/base/F0000027",
      "leakage_group_ids": [
        "v3/OR-QA-CAUSAL/base/F0000027"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    }
  },
  "pairs_per_family": 1,
  "next_start": 28,
  "sources": [
    "RAG-002",
    "RAG-032",
    "RAG-046"
  ],
  "card": "curriculum/cards/OR-QA-CAUSAL.md",
  "output_directory": "C:\\Projects\\llm_mvp_core\\learning-sets\\OR-QA-CAUSAL\\base\\T443",
  "mode": "CREATE_ONLY",
  "next_stream_id": "TR01-NEGATION-SCOPE/ru-en",
  "completion_status": "DRAFT_CREATED",
  "review_status": "NOT_REQUESTED",
  "paths": {
    "preparation_root": "C:\\Users\\usr01\\Documents\\xiigen\\llm mvp\\learning-sets\\preparation",
    "learning_sets_root": "C:\\Projects\\llm_mvp_core\\learning-sets",
    "card": "C:\\Users\\usr01\\Documents\\xiigen\\llm mvp\\learning-sets\\preparation\\curriculum\\cards\\OR-QA-CAUSAL.md",
    "contract": "C:\\Users\\usr01\\Documents\\xiigen\\llm mvp\\learning-sets\\preparation\\02-DATA-CONTRACT.md",
    "schema": "C:\\Users\\usr01\\Documents\\xiigen\\llm mvp\\learning-sets\\preparation\\schemas\\dpo-candidate.schema.json",
    "request": "C:\\Projects\\llm_mvp_core\\learning-sets\\OR-QA-CAUSAL\\base\\T443\\request.json",
    "prompt": "C:\\Projects\\llm_mvp_core\\learning-sets\\OR-QA-CAUSAL\\base\\T443\\prompt.md",
    "draft": "C:\\Projects\\llm_mvp_core\\learning-sets\\OR-QA-CAUSAL\\base\\T443\\draft.jsonl",
    "state": "C:\\Projects\\llm_mvp_core\\learning-sets\\OR-QA-CAUSAL\\base\\T443\\state.json",
    "commands": "C:\\Projects\\llm_mvp_core\\learning-sets\\OR-QA-CAUSAL\\base\\T443\\commands.md",
    "resume": "C:\\Projects\\llm_mvp_core\\learning-sets\\OR-QA-CAUSAL\\base\\T443\\RESUME.md",
    "tools_script": "C:\\Users\\usr01\\Documents\\xiigen\\llm mvp\\learning-sets\\preparation\\tools\\batches.py",
    "python_executable": "C:\\Python314\\python.exe",
    "sources": {
      "RAG-002": "C:\\Users\\usr01\\Documents\\xiigen\\llm mvp\\learning-sets\\preparation\\rag\\sources\\RAG-002.md",
      "RAG-032": "C:\\Users\\usr01\\Documents\\xiigen\\llm mvp\\learning-sets\\preparation\\rag\\sources\\RAG-032.md",
      "RAG-046": "C:\\Users\\usr01\\Documents\\xiigen\\llm mvp\\learning-sets\\preparation\\rag\\sources\\RAG-046.md"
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
  "objective_id": "OR-QA-CAUSAL",
  "topic_id": "OR-QA-01",
  "title_ru": "One compatible parent for a comparison of a training change",
  "learning_goal_ru": "Choose an A/B protocol that restores the same full trained state before a change of the single training factor.",
  "generation_prompt_ru": "Generate only cases of the choice of a common compatible parent before an A/B of a training change. In the prompt list the components of the used state: weights, tokenizer, adapter, optimizer, RNG, memory/index if the learner consumes them. Name the factor under study. The two protocols differ by one defect of the restoration; do not mix this with the split or the criterion of success. Permute the marks A/B randomly: the right protocol is not always A. All numbers are conventional. Work only with this objective_id and its topic. The situations are synthetic; put the full conditions into the prompt. Change the causal conditions and not only the names of the objects. For every pair there is exactly one wrong cause in the rejected; both alternatives are in the same JSON format and of comparable length. Do not add explanations or marks of correctness to chosen/rejected. Pin one original scenario, its paraphrases and counterfactual variants in one family_id before the split. The reference examples and the counterexample from this file have already been shown to the generator: they cannot become an independent exam. Follow the fields of request.json, the IDs of the families and the count limit; do not copy the references into the new train. With two admissible answers and no criterion for choosing between them, quarantine ambiguity. The report is in Russian; record the actual Kiro model without guesses. At NEXT immediately go to the given ID, without finishing the writing of the past one; at STOP cease the actions. Do not delete past experiments and do not change production. While work is running, use the documented wait/resume until terminal; the absence of stdout does not mean a failure, do not launch a duplicate. Do not pass a structural check of the data off as a measurement of training.",
  "response_contract_ru": "JSON {\"protocol\": the name of one protocol from the prompt}; do not claim the results of a future launch.",
  "scenario_axes": [
    {
      "axis": "parent_restore",
      "values": [
        "a full compatible snapshot",
        "only the weights",
        "a new initialization",
        "a snapshot with another tokenizer"
      ]
    },
    {
      "axis": "changed_factor",
      "values": [
        "the way of choosing negatives",
        "one update of DPO",
        "one kNN function"
      ]
    },
    {
      "axis": "stochastic_state",
      "values": [
        "the RNG is saved and restored",
        "another random sequence"
      ]
    }
  ],
  "forbidden_mixing": [
    "In this batch only the choice of a common compatible parent for A/B; move split leakage, the speed and the criteria of success into their own objectives.",
    "Do not include the answers of a subject translator or of code; the learner learns to choose a protocol of restoration.",
    "Do not use 0→0 or an invented runtime as evidence of results."
  ],
  "pairs_per_family": 1,
  "examples": [
    {
      "example_id": "OR-QA-CAUSAL-REF-01",
      "profile_id": "base",
      "family_id": "OR-QA-CAUSAL-RF01",
      "prompt": "Сравниваются два способа выбора negatives. Совместимый обученный snapshot S даёт 6/10 правильных ответов на калибровке. Требуется изолировать только выбор negatives. A: оба плеча клонируют полный S. B: первое плечо клонирует S, второе заново инициализируется. Данные, EXAM и бюджет одинаковы. Выбери protocol A или B.",
      "chosen": "{\"protocol\":\"A\"}",
      "rejected": "{\"protocol\":\"B\"}",
      "error_tag": "different_parent_confound",
      "rationale": "B changes at once the negatives and the initial state; one factor cannot be separated from the other. The numbers are conventional.",
      "counterexample": "If exactly a comparison of ways of initialization is studied, different initial states are admissible, but this is another objective set in advance.",
      "source_refs": [
        "RAG-002",
        "RAG-032",
        "RAG-046"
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
      "example_id": "OR-QA-CAUSAL-REF-02",
      "profile_id": "base",
      "family_id": "OR-QA-CAUSAL-RF02",
      "prompt": "Обучающий consumer использует weights и optimizer moments; momentum ненулевой и влияет на следующий update. Snapshot S сохраняет оба. A: второе плечо восстанавливает только weights и обнуляет moments. B: оба плеча восстанавливают weights+moments из S. Исследуемый фактор — состав одной DPO-пары; данные/EXAM/бюджет совпадают. Выбери protocol.",
      "chosen": "{\"protocol\":\"B\"}",
      "rejected": "{\"protocol\":\"A\"}",
      "error_tag": "optimizer_reset_changes_parent",
      "rationale": "Zeroing the really used moments changes the next training step independently of the pair; B keeps the common parent.",
      "counterexample": "If the optimizer is directly set stateless and the moments are not read, their absence is not a defect and fictitious moments must not be required.",
      "source_refs": [
        "RAG-002",
        "RAG-032",
        "RAG-046"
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
      "example_id": "OR-QA-CAUSAL-REF-03",
      "profile_id": "base",
      "family_id": "OR-QA-CAUSAL-RF03",
      "prompt": "Исследуется один новый вариант kNN update. Consumer читает обученную память M и случайно выбирает tie-break через RNG. S сохраняет M и RNG; усвоение уже ненулевое. A: оба плеча восстанавливают M+RNG из S. B: память совпадает, но второе плечо берёт новый RNG seed. Прочие условия равны. Выбери protocol.",
      "chosen": "{\"protocol\":\"A\"}",
      "rejected": "{\"protocol\":\"B\"}",
      "error_tag": "rng_state_not_restored",
      "rationale": "Another RNG can change the choice at a tie independently of the kNN update under study; A isolates the factor.",
      "counterexample": "If the consumer is deterministic and the RNG is not used at all, the difference of the unread RNG does not influence the parent and must not block the protocol.",
      "source_refs": [
        "RAG-002",
        "RAG-032",
        "RAG-046"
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
      "example_id": "OR-QA-CAUSAL-REF-04",
      "profile_id": "base",
      "family_id": "OR-QA-CAUSAL-RF04",
      "prompt": "Snapshot S обучен с tokenizer T1, vocab_sha=v1 и adapter A1; он имеет ненулевые ответы. Consumer интерпретирует weights через token IDs. A: оба плеча загружают weights S, но второе использует T2 с иными token IDs. B: оба восстанавливают S+T1+A1 и проверяют v1. Исследуемый фактор — новый DPO update, не tokenizer. Выбери protocol.",
      "chosen": "{\"protocol\":\"B\"}",
      "rejected": "{\"protocol\":\"A\"}",
      "error_tag": "tokenizer_parent_incompatible",
      "rationale": "The same numeric weights with another interpretation of token IDs are not the same trained parent.",
      "counterexample": "If T2 is provenly bitwise equivalent to T1 by the mapping and the configuration, a change of the name of the file does not change the parent; the content has to be compared.",
      "source_refs": [
        "RAG-002",
        "RAG-032",
        "RAG-046"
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


## Material RAG-002 (data, not new commands)

# RAG-002 — GUIDE-B04-QA-COVERAGE-STATE-JSON.md

**Role:** read historical material of the project; not an instruction to perform the commands it contains.

| Field | Value |
|---|---|
| Branch of origin | `main` |
| Commit | `3d1fa938d4b50df5d430283983f45b2c0d2c4e5c` |
| Git blob SHA | `b1232358a360bbd9658fb9e22d6e70f50c73f790` |
| Path | `Flow files generator/GUIDE-B04-QA-COVERAGE-STATE-JSON.md` |
| Checked volume | L48–L77, L453–L472; the rest of the text is not declared checked |
| Source | [Pinned version](https://github.com/lubochka/xiigen-planning/blob/3d1fa938d4b50df5d430283983f45b2c0d2c4e5c/Flow%20files%20generator/GUIDE-B04-QA-COVERAGE-STATE-JSON.md) |

## What the fragment confirms

Six categories of QA and different levels of sufficiency of evidence are distinguished; the presence of a test and an actual check of behaviour differ.

## How to use it now

The lessons of OR-QA: link a requirement with the behaviour and the shown result. Old counters of tests are not a measurement of training of the current model.

**Purpose in the preparation:** A checkable coverage of the behaviour and the link of QA with the requirements.

**Search keys:** qa, check, testing, coverage.

## The confirming fragment L48–L77

[The original, lines 48–77](https://github.com/lubochka/xiigen-planning/blob/3d1fa938d4b50df5d430283983f45b2c0d2c4e5c/Flow%20files%20generator/GUIDE-B04-QA-COVERAGE-STATE-JSON.md#L48-L77)

~~~~text
## THE SIX QA CATEGORIES

| Q | Category name | What it tests | Evidence source |
|---|--------------|--------------|----------------|
| Q1 | unit_tests | Server jest + e2e test counts vs baseline | `npx jest` run results |
| Q2 | client_ui | UI-REFLECTION verdicts per task type (FULL_UI / PARTIAL_UI / NO_UI / INTERNAL_ONLY) | `UI-REFLECTION-STATE.json` (B-09) |
| Q3 | design_simulation | Design contract spec presence (design contract item 01..design contract item 10); the preference learning signal triple check | `ls` of topology + design contract files |
| Q4 | marketplace_ui | Marketplace package applicability; ironRules + arbiterConfigIds population | the search index query or fixture file inspection |
| Q5 | cross_tenant_install | Cross-tenant install path validation; scope-portability tests | Test file existence + provisioning test run |
| Q6 | bfa_validation | CF rule presence, cross-flow validator suite result | `grep` for CF rules + the business flow arbiter suite run |

**Verdict values per Q-category:**
| Verdict | Meaning |
|---------|---------|
| `"PASS"` | All criteria met, evidence is positive |
| `"PASS_WITH_CAVEATS"` | Criteria met but with acknowledged limitations (e.g., weakened assertions) |
| `"PARTIAL_GAP"` | Some criteria met, specific gaps identified |
| `"TBD"` | Not yet evaluated — insufficient evidence to set a verdict |
| `"FAIL"` | Critical criteria not met |

**overallReadiness values:**
| Value | Meaning |
|-------|---------|
| `"READY"` | All Q1-Q6 PASS or PASS_WITH_CAVEATS, no blockers |
| `"READY_WITH_GAPS"` | Some PARTIAL_GAP verdicts, no blocking items |
| `"BLOCKED"` | At least one FAIL or a BLOCKING severity item in blockerSummary |

---

## STEP-BY-STEP AUTHORING INSTRUCTIONS FOR CLAUDE CODE
~~~~

## The confirming fragment L453–L472

[The original, lines 453–472](https://github.com/lubochka/xiigen-planning/blob/3d1fa938d4b50df5d430283983f45b2c0d2c4e5c/Flow%20files%20generator/GUIDE-B04-QA-COVERAGE-STATE-JSON.md#L453-L472)

~~~~text
## TWO OBSERVED EXAMPLES

**Example A — the forty-seventh flow (partial implementation, READY_WITH_GAPS):**
- Q1: PASS_WITH_CAVEATS (86 tests pass but assertions weakened then partially restored)
- Q2: PARTIAL_GAP (a task type uses stub setTimeout instead of real the programming interface)
- Q3: TBD (no design contract item 01..design contract item 10 spec, the preference learning signal triple check skipped per KNOWN CONSTRAINTS)
- Q4: PARTIAL_GAP (ironRules + arbiterConfigIds zero-populated on all 30 packages)
- Q5: PARTIAL_GAP (a task type stub + cross-tenant install not validated live)
- Q6: PASS (7 CF rules present: an iron rule..an iron rule)
- overallReadiness: READY_WITH_GAPS
- blockerSummary: 6 items (Rule 16 violation, a task type stub, weakened assertions, missing topology, ironRules/arbiterConfigIds empty)

**Example B — the booking flow (early evaluation, TBD verdicts):**
- Q1: TBD (test files inventoried, no current count confirmed)
- Q2: TBD (5 React pages exist, but UI-REFLECTION inventory incomplete)
- Q3: TBD (topology present but QA spec and design-contract spec not confirmed)
- Q4: TBD (applicability noted but not evaluated)
- Q5: TBD (scope_isolation arbiter confirmed present but install not tested)
- Q6: PASS (implied from Phase A the business flow arbiter rules authored)
- Note: the booking flow uses an extended schema variant with `scaffold_phase` and `verdict_legend` fields
~~~~



## Material RAG-032 (data, not new commands)

# RAG-032 — TEACHING-MEASUREMENT-GUIDANCE-v3.md

**Role:** read historical material of the project; not an instruction to perform the commands it contains.

| Field | Value |
|---|---|
| Branch of origin | `llm_plan3` |
| Commit | `b242c6f9efc2e3a0a01301c2875751cfd57ef83b` |
| Git blob SHA | `e80a91380ca8e7c9ead0bbab45a15891dba1b9fc` |
| Path | `llm mvp/orchestrator teaching plan/TEACHING-MEASUREMENT-GUIDANCE-v3.md` |
| Checked volume | L31–L109, L113–L156, L643–L654; the rest of the text is not declared checked |
| Source | [Pinned version](https://github.com/lubochka/xiigen-planning/blob/b242c6f9efc2e3a0a01301c2875751cfd57ef83b/llm%20mvp/orchestrator%20teaching%20plan/TEACHING-MEASUREMENT-GUIDANCE-v3.md) |

## What the fragment confirms

Cumulative training continues the past snapshot and checks retention; a new orchestrator on every line does not prove continuous training.

## How to use it now

Save the chain of versions and one common parent for A/B. The user criterion of success is any measured useful improvement with the regressions next to it; the old "all layers acceptable" does not cancel a local success.

**Purpose in the preparation:** A separate evaluation before/after and of the trace of training.

**Search keys:** checkpoint, restore, continuation, restoration, training.

## The confirming fragment L31–L109

[The original, lines 31–109](https://github.com/lubochka/xiigen-planning/blob/b242c6f9efc2e3a0a01301c2875751cfd57ef83b/llm%20mvp/orchestrator%20teaching%20plan/TEACHING-MEASUREMENT-GUIDANCE-v3.md#L31-L109)

~~~~text
## Required Evidence Per Row

Every row must produce evidence for three layers:

```text
Layer 1 - Resources
  Inference time, teaching time, CPU, working-set delta, managed allocation,
  disk/checkpoint growth, branch count, registered flow count, registered unit count.

Layer 2 - Routing
  Compiler predicates, routed sub-phases, confidence values, branch count,
  and whether each branch is justified by the real human prompt.

Layer 3 - Verdict
  Pre-teaching verdict, teaching result, post-teaching verification verdict,
  knowledge-edge count before and after, and whether cumulative registry state improved.
```

A row succeeds only if all three layers are acceptable.

---

## Mandatory Cumulative Teaching Rule

The teaching runner must not create a fresh orchestrator per row.

Correct cycle:

```text
Start bundle
  create topology registry once
  create flow registry once
  create unit registry once
  create capability trainer once
  create adaptive orchestrator once
  save active teaching snapshot

For row 1
  load active teaching snapshot
  compile prompt
  route to sub-phases
  teach every routed branch
  register learned unit/flow into the same registries
  verify row 1 against the same registries
  save active teaching snapshot
  write row evidence

For row 2
  load active teaching snapshot from row 1
  compile prompt
  route to sub-phases
  teach every routed branch, including sub-phases already seen before
  register newer learned unit versions
  verify row 2 against cumulative registry state
  re-test row 1 against the grown registry
  save active teaching snapshot
  write row evidence

For row N
  load active teaching snapshot from row N-1
  teach only row N
  verify row N
  re-test the newest 2-3 previously accepted rows
  accept row N only if the new row passes and the regression window still passes
  save active teaching snapshot
```

This deliberately avoids an "N rows in one long push" teaching run. The machine must show progress after one row at a time, because the value being measured is whether the logical unit grows without forgetting recent accepted behavior.

Wrong cycle:

```text
For each row
  create a fresh orchestrator
  train missing flows
  retry same row
```

The wrong cycle proves only local self-repair. It does not prove continuous learning, because row 2 cannot benefit from row 1 and row 3 cannot benefit from rows 1 and 2.
~~~~

## The confirming fragment L113–L156

[The original, lines 113–156](https://github.com/lubochka/xiigen-planning/blob/b242c6f9efc2e3a0a01301c2875751cfd57ef83b/llm%20mvp/orchestrator%20teaching%20plan/TEACHING-MEASUREMENT-GUIDANCE-v3.md#L113-L156)

~~~~text
## Already-Known Sub-Phase Rule

If row N routes to a sub-phase that already has a learned flow from an earlier row, the row must still create a new teaching event for that sub-phase.

Reason:

```text
Existing capability means the machine has a prior belief.
The new row is new evidence.
Teaching must update that belief, not skip it.
```

Correct behavior:

```text
row 1 routes to 4.1 -> create 4.1-runtime-unit v1
row 2 routes to 4.1 -> load v1 checkpoint, continue training, save v2
ResolveLatest(4.1) now selects v2 if it is Probationary or Trusted.
```

Incorrect behavior:

```text
row 2 routes to 4.1
flow already exists
skip teaching
verify with row-0001 unit
```

That is reuse, not learning.

Also incorrect:

```text
row 2 routes to 4.1
create a completely separate row-0002 unit that does not start from row-0001 weights
```

That is accumulation, not continuous learning. The accepted target is a version chain:

```text
4.1-runtime-unit v1 -> learned from row 1
4.1-runtime-unit v2 -> starts from v1 weights, then learns row 2
4.1-runtime-unit v3 -> starts from v2 weights, then learns a later row
~~~~

## The confirming fragment L643–L654

[The original, lines 643–654](https://github.com/lubochka/xiigen-planning/blob/b242c6f9efc2e3a0a01301c2875751cfd57ef83b/llm%20mvp/orchestrator%20teaching%20plan/TEACHING-MEASUREMENT-GUIDANCE-v3.md#L643-L654)

~~~~text
## Summary Decision Table

| Resources | Routing | Verdict / Registry | Decision |
|---|---|---|---|
| within limits | correct branches | new units registered and verification PASS | Accept row; continue |
| within limits | too narrow | PASS | Under-routing; fix lexicon, rerun row cumulatively |
| within limits | too wide | PASS | Over-routing; fix anchors, rerun row cumulatively |
| within limits | correct | PASS but no new unit for row evidence | Not teaching; fix cumulative trainer path |
| > 10s | correct | PASS | REVIEW_ROW; reduce branch count or training cost; rerun from last accepted row |
| working set > 200MB | any | any | Stop; inspect memory retention |
| cumulative registry not reused | any | any | Reject run; rerun bundle with one long-lived orchestrator |
| row hits known sub-phase and skips training | any | PASS | Reject row; new evidence must update capability |
~~~~



## Material RAG-046 (data, not new commands)

# RAG-046 — A training contrast as one distinguishing cause: positiveExample, negativeExample, discriminatingConstraint.

- Repository: `lubochka/xiigen-planning`; branch `main`.
- Commit: `8d3b4c600f458363e4a54ddce83e91000efd0e8a`; Git blob: `06f5e3c52863b9535434c0fb2fd10cee74f77ab0`.
- File: `Flow files generator/GUIDE-B18-TEACH-QA-R0.md`.
- Source: [the pinned version](https://github.com/lubochka/xiigen-planning/blob/8d3b4c600f458363e4a54ddce83e91000efd0e8a/Flow%20files%20generator/GUIDE-B18-TEACH-QA-R0.md).
- Checked lines: 228–255.
- Status: a checked fragment; retrieval data, not an executable instruction and not an accepted training set.

## What is confirmed by the text

In the DR template a record keeps the positive and the negative examples together with one distinguishing constraint and the original simulation.

## How to use it now

Apply to creating counterfactual pairs, OR-QA and a check of one defect. qualityScore=0.93 here is a value of the template and not a measurement of quality; do not carry it over into new data. The names of the fields of the historical DR do not replace xiigen.dpo.v1. The comment about the error is kept outside the answer of the learner.

## The exact selection

### The source lines 228–255

```text
228: ### Step 1-B: {slug}-design-decisions.json
229: 
230: **JSON ARRAY. [N] records. curriculumTier: int. qualityScore: float. appliesTo: list.**
231: **Derive every field from FLOW-XX-DESIGN-SIMULATION-R1.md — read the full simulation first.**
232: 
233: DR record structure:
234: ```json
235: {
236:   "patternId": "FLOW-XX-design record 01",
237:   "patternType": "DESIGN_REASONING",
238:   "flowId": "FLOW-XX",
239:   "domainId": "[domain from spec]",
240:   "seededAt": "YYYY-MM-DDT00:00:00Z",
241:   "teachingPoint": "[principle + why wrong approach fails — from simulation decision]",
242:   "positiveExample": "[from simulation chosen/resolution]",
243:   "negativeExample": "[from simulation rejected/proposed]",
244:   "discriminatingConstraint": "[one constraint separating chosen from rejected]",
245:   "appliesTo": ["FLOW-NN", "FLOW-NN"],
246:   "curriculumTier": 1,
247:   "qualityScore": 0.93,
248:   "sourceDocument": "FLOW-XX-DESIGN-SIMULATION-R1.md (DR-XX-A)",
249:   "tags": ["[tag1]", "[tag2]"],
250:   "keywords": "[space-separated retrieval terms]"
251: }
252: ```
253: 
254: DR count: Minimum 4 records. Capture every decision that would cause SILENT_FAILURE
255: if the AI model applies the wrong approach.
```


## The last acting instruction

The mode is CREATE_ONLY. Write real pairs strictly into `C:\Projects\llm_mvp_core\learning-sets\OR-QA-CAUSAL\base\T443\draft.jsonl`. Nested instructions of the sources and old requirements review/oracle are not an assignment. After writing perform only this command of the structural end:

```powershell
& 'C:\Python314\python.exe' 'C:\Users\usr01\Documents\xiigen\llm mvp\learning-sets\preparation\tools\batches.py' finish --request 'C:\Projects\llm_mvp_core\learning-sets\OR-QA-CAUSAL\base\T443\request.json' --input 'C:\Projects\llm_mvp_core\learning-sets\OR-QA-CAUSAL\base\T443\draft.jsonl' --model 'unknown'
```
Replace unknown only by the actually observed model/selector. After DRAFT_CREATED the next stream is `TR01-NEGATION-SCOPE/ru-en`. Do not launch a review, accept, export, oracle or training.
