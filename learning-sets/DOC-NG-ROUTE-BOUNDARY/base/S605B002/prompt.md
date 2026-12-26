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
  "stream_id": "DOC-NG-ROUTE-BOUNDARY/base",
  "topic_id": "DOC-NG-05",
  "objective_id": "DOC-NG-ROUTE-BOUNDARY",
  "domain_id": "docs.angular",
  "profile_id": "base",
  "run_id": "S605B002",
  "split": "train",
  "count": 10,
  "family_ids": [
    "v3/DOC-NG-ROUTE-BOUNDARY/base/F0000015",
    "v3/DOC-NG-ROUTE-BOUNDARY/base/F0000016",
    "v3/DOC-NG-ROUTE-BOUNDARY/base/F0000018",
    "v3/DOC-NG-ROUTE-BOUNDARY/base/F0000019",
    "v3/DOC-NG-ROUTE-BOUNDARY/base/F0000021",
    "v3/DOC-NG-ROUTE-BOUNDARY/base/F0000023",
    "v3/DOC-NG-ROUTE-BOUNDARY/base/F0000024",
    "v3/DOC-NG-ROUTE-BOUNDARY/base/F0000026",
    "v3/DOC-NG-ROUTE-BOUNDARY/base/F0000027",
    "v3/DOC-NG-ROUTE-BOUNDARY/base/F0000028"
  ],
  "family_contracts": {
    "v3/DOC-NG-ROUTE-BOUNDARY/base/F0000015": {
      "origin_family_id": "v3/DOC-NG-ROUTE-BOUNDARY/base/F0000015",
      "leakage_group_ids": [
        "v3/DOC-NG-ROUTE-BOUNDARY/base/F0000015"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/DOC-NG-ROUTE-BOUNDARY/base/F0000016": {
      "origin_family_id": "v3/DOC-NG-ROUTE-BOUNDARY/base/F0000016",
      "leakage_group_ids": [
        "v3/DOC-NG-ROUTE-BOUNDARY/base/F0000016"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/DOC-NG-ROUTE-BOUNDARY/base/F0000018": {
      "origin_family_id": "v3/DOC-NG-ROUTE-BOUNDARY/base/F0000018",
      "leakage_group_ids": [
        "v3/DOC-NG-ROUTE-BOUNDARY/base/F0000018"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/DOC-NG-ROUTE-BOUNDARY/base/F0000019": {
      "origin_family_id": "v3/DOC-NG-ROUTE-BOUNDARY/base/F0000019",
      "leakage_group_ids": [
        "v3/DOC-NG-ROUTE-BOUNDARY/base/F0000019"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/DOC-NG-ROUTE-BOUNDARY/base/F0000021": {
      "origin_family_id": "v3/DOC-NG-ROUTE-BOUNDARY/base/F0000021",
      "leakage_group_ids": [
        "v3/DOC-NG-ROUTE-BOUNDARY/base/F0000021"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/DOC-NG-ROUTE-BOUNDARY/base/F0000023": {
      "origin_family_id": "v3/DOC-NG-ROUTE-BOUNDARY/base/F0000023",
      "leakage_group_ids": [
        "v3/DOC-NG-ROUTE-BOUNDARY/base/F0000023"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/DOC-NG-ROUTE-BOUNDARY/base/F0000024": {
      "origin_family_id": "v3/DOC-NG-ROUTE-BOUNDARY/base/F0000024",
      "leakage_group_ids": [
        "v3/DOC-NG-ROUTE-BOUNDARY/base/F0000024"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/DOC-NG-ROUTE-BOUNDARY/base/F0000026": {
      "origin_family_id": "v3/DOC-NG-ROUTE-BOUNDARY/base/F0000026",
      "leakage_group_ids": [
        "v3/DOC-NG-ROUTE-BOUNDARY/base/F0000026"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/DOC-NG-ROUTE-BOUNDARY/base/F0000027": {
      "origin_family_id": "v3/DOC-NG-ROUTE-BOUNDARY/base/F0000027",
      "leakage_group_ids": [
        "v3/DOC-NG-ROUTE-BOUNDARY/base/F0000027"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/DOC-NG-ROUTE-BOUNDARY/base/F0000028": {
      "origin_family_id": "v3/DOC-NG-ROUTE-BOUNDARY/base/F0000028",
      "leakage_group_ids": [
        "v3/DOC-NG-ROUTE-BOUNDARY/base/F0000028"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    }
  },
  "pairs_per_family": 1,
  "next_start": 29,
  "sources": [
    "RAG-027",
    "RAG-028",
    "RAG-039",
    "RAG-DC-001"
  ],
  "card": "curriculum/cards/DOC-NG-ROUTE-BOUNDARY.md",
  "output_directory": "C:\\Projects\\llm_mvp_core\\learning-sets\\DOC-NG-ROUTE-BOUNDARY\\base\\S605B002",
  "mode": "CREATE_ONLY",
  "next_stream_id": "CODE-NG-IMMUTABLE/base",
  "completion_status": "DRAFT_CREATED",
  "review_status": "NOT_REQUESTED",
  "paths": {
    "preparation_root": "C:\\Users\\usr01\\Documents\\xiigen\\llm mvp\\learning-sets\\preparation",
    "learning_sets_root": "C:\\Projects\\llm_mvp_core\\learning-sets",
    "card": "C:\\Users\\usr01\\Documents\\xiigen\\llm mvp\\learning-sets\\preparation\\curriculum\\cards\\DOC-NG-ROUTE-BOUNDARY.md",
    "contract": "C:\\Users\\usr01\\Documents\\xiigen\\llm mvp\\learning-sets\\preparation\\02-DATA-CONTRACT.md",
    "schema": "C:\\Users\\usr01\\Documents\\xiigen\\llm mvp\\learning-sets\\preparation\\schemas\\dpo-candidate.schema.json",
    "request": "C:\\Projects\\llm_mvp_core\\learning-sets\\DOC-NG-ROUTE-BOUNDARY\\base\\S605B002\\request.json",
    "prompt": "C:\\Projects\\llm_mvp_core\\learning-sets\\DOC-NG-ROUTE-BOUNDARY\\base\\S605B002\\prompt.md",
    "draft": "C:\\Projects\\llm_mvp_core\\learning-sets\\DOC-NG-ROUTE-BOUNDARY\\base\\S605B002\\draft.jsonl",
    "state": "C:\\Projects\\llm_mvp_core\\learning-sets\\DOC-NG-ROUTE-BOUNDARY\\base\\S605B002\\state.json",
    "commands": "C:\\Projects\\llm_mvp_core\\learning-sets\\DOC-NG-ROUTE-BOUNDARY\\base\\S605B002\\commands.md",
    "resume": "C:\\Projects\\llm_mvp_core\\learning-sets\\DOC-NG-ROUTE-BOUNDARY\\base\\S605B002\\RESUME.md",
    "tools_script": "C:\\Users\\usr01\\Documents\\xiigen\\llm mvp\\learning-sets\\preparation\\tools\\batches.py",
    "python_executable": "C:\\Python314\\python.exe",
    "sources": {
      "RAG-027": "C:\\Users\\usr01\\Documents\\xiigen\\llm mvp\\learning-sets\\preparation\\rag\\sources\\RAG-027.md",
      "RAG-028": "C:\\Users\\usr01\\Documents\\xiigen\\llm mvp\\learning-sets\\preparation\\rag\\sources\\RAG-028.md",
      "RAG-039": "C:\\Users\\usr01\\Documents\\xiigen\\llm mvp\\learning-sets\\preparation\\rag\\sources\\RAG-039.md",
      "RAG-DC-001": "C:\\Users\\usr01\\Documents\\xiigen\\llm mvp\\learning-sets\\preparation\\rag\\sources\\RAG-DC-001.md"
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
  "objective_id": "DOC-NG-ROUTE-BOUNDARY",
  "topic_id": "DOC-NG-05",
  "title_ru": "Describe the path, the export and the boundary of the route/component loader",
  "learning_goal_ru": "Explain the actual path and what every callback loads, without ascribing a load by the name of a file.",
  "generation_prompt_ru": "Show sufficient content of the root routes, the lazy route array and the exports of the target modules. Set a concrete URL and a switched-off preloading. Ask for the actual route, the name of the parameter, the chosen export or the boundary of the lazy load. A parent loadChildren can return Routes; a leaf loadComponent returns a component. The explanation must not invent an NgModule, SSR, a network request before the navigation or an eager load by the name of a directory. Include a direct import of a component as an eager control and routes with different export names. If the task is on pathMatch/order, show all competing routes. Do not draw a conclusion about the current latest version of Angular from an old ADR: use only the declared version of the simulation. A historical ADR sets a project strategy and not the only admissible way for all Angular applications.\n\nWork by one request.json: one topic, objective, domain, profile=base and split. Create new substantive situations and not renamings of the public examples. One pair differs by one main subject defect; do not make the rejected syntactically broken, meaningless or a second right answer. The full code, inputs, versions, the contract of dependencies and the format of the answer are available in the prompt: the learner does not receive the rationale and metadata. First formulate the expected behaviour from the condition, then the full chosen answer and a close wrong answer.\nThe sources are only the assigned files of xiigen-planning main/llm_plan3. They confirm the method and the topics; the new mini-programs are the author's simulations, not extracted results of the runtime. All examples of this addition have split=reference, training_allowed=false, oracle=NOT_RUN. They must not be renamed to a Chinese-generated TRAIN or a hidden EXAM. Related DOC/CODE/translation versions, renamings and derivatives have one origin/leakage group and split. New family IDs do not prove the independence of the content.\nThe role of a person in choosing the material is performed by CODEX with Astra 6 ultracode; the evaluation of the quality of DPO is also performed by CODEX with Astra 6 ultracode. An external open Chinese model creates chosen/rejected through Kiro. In CREATE_ONLY the assignment is already given by the card/request: a new selection call and the evaluation are not launched now and do not delay the creation of the next batch. This is an assignment of roles and not a confirmation of a performed call.\nRead the already assembled prompt/request at its absolute paths; do not look for another schema in llm_mvp_core. Write real rows into request.paths.draft, perform one ready finish command and go to the next_stream_id of the full execution-queue.json. PREPARED without a draft is not a creation. Do not delete old data; continue an existing run through resume. At NEXT/a new ID go to it at once, do not continue the former task or its report. STOP immediately ceases the actions. If there is a live handle, wait with the standard wait/resume until the terminal in the same turn: do not launch duplicates, do not poll often and do not end the turn with the word «жду» (I am waiting). The report is in Russian: the topic, the actual rows/families, the file, the model, the structural status and the next ID.",
  "response_contract_ru": "A Russian text with the exact result and one explanation based on the shown code. Do not rewrite the code.",
  "scenario_axes": [
    {
      "axis": "observation",
      "values": [
        "the URL and the parameters",
        "route-array loader",
        "leaf component loader",
        "named export",
        "eager import",
        "full redirect"
      ]
    },
    {
      "axis": "surface",
      "values": [
        "root route",
        "a child route",
        "neighbouring paths with the same prefix"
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
    "version_profile": "Angular 16.2.0 / TypeScript 5.1.6 / RxJS 7.8.1; client-side SPA",
    "balance": "Include opposite and boundary cases; do not teach an unchanging preference of an API by its name."
  },
  "pairs_per_family": 1,
  "examples": [
    {
      "prompt": "Симуляция Angular 16.2.0 / TypeScript 5.1.6. Client-side SPA; preloading отключён, guard/resolver отсутствуют. Routes импортирован из @angular/router. Все упомянутые страницы — корректные standalone-компоненты, пути файлов точны. app.routes.ts: export const routes: Routes=[{path:'reports',loadChildren:()=>import('./reports.routes').then(m=>m.REPORT_ROUTES)}]; reports.routes.ts: export const REPORT_ROUTES: Routes=[{path:'detail',loadComponent:()=>import('./detail.page').then(m=>m.DetailPage)}]; detail.page.ts экспортирует DetailPage. Для /reports/detail назови, что возвращают два loader callback; код не переписывай.",
      "chosen": "Первый callback возвращает массив REPORT_ROUTES; второй возвращает компонент DetailPage. URL составлен из родительского reports и дочернего detail.",
      "rejected": "Первый callback возвращает компонент DetailPage; второй возвращает тот же компонент. URL составлен из родительского reports и дочернего detail.",
      "error_tag": "route_array_mistaken_for_component",
      "rationale": "One loader is described as a component one instead of an array of routes.",
      "example_id": "DOC-NG-ROUTE-BOUNDARY.REF.01",
      "profile_id": "base",
      "family_id": "v6.ref.doc-ng-route-boundary.flow-then-leaf",
      "source_refs": [
        "RAG-027",
        "RAG-028",
        "RAG-039",
        "RAG-DC-001"
      ],
      "counterexample": "In a future router fixture check the match and the values of the callback; the runtime is NOT_RUN now.",
      "metadata": {
        "simulation": true,
        "reference_only": true,
        "training_allowed": false,
        "response_language": "ru",
        "stack": "Angular 16.2.0 / TypeScript 5.1.6 / RxJS 7.8.1; client-side SPA",
        "origin_family_id": "v6.ref.doc-ng-route-boundary.flow-then-leaf",
        "leakage_group_ids": [
          "v6.ref.doc-ng-route-boundary.flow-then-leaf"
        ],
        "source_role": "methodology",
        "source_evidence_status": "self_contained_simulation_runtime_required",
        "oracle": {
          "status": "NOT_RUN",
          "result_observed": false,
          "engine": "Angular 16.2.0 / TypeScript 5.1.6 / RxJS 7.8.1; client-side SPA",
          "expected": {
            "parent_export": "REPORT_ROUTES",
            "leaf_export": "DetailPage",
            "url": "/reports/detail"
          },
          "assertion": "In a future router fixture check the match and the values of the callback; the runtime is NOT_RUN now.",
          "execution_unit": "Shown source fixture"
        },
        "parent_topic_reference_only": "DOC-NG-05"
      }
    },
    {
      "prompt": "Симуляция Angular 16.2.0 / TypeScript 5.1.6. Client-side SPA; preloading отключён, guard/resolver отсутствуют. Routes импортирован из @angular/router. Все упомянутые страницы — корректные standalone-компоненты, пути файлов точны. export const routes: Routes=[{path:'groups/:groupId/feed',loadComponent:()=>import('./feed.page').then(m=>m.FeedPage)}]; feed.page.ts экспортирует FeedPage. Для URL /groups/17/feed назови компонент и параметр пути; других routes нет.",
      "chosen": "Выбирается FeedPage; параметр groupId имеет строковое значение \"17\".",
      "rejected": "Выбирается FeedPage; параметр id имеет строковое значение \"17\".",
      "error_tag": "route_parameter_renamed",
      "rationale": "The name of the parameter is taken from the visible path and not from a guess.",
      "example_id": "DOC-NG-ROUTE-BOUNDARY.REF.02",
      "profile_id": "base",
      "family_id": "v6.ref.doc-ng-route-boundary.parameter-name",
      "source_refs": [
        "RAG-027",
        "RAG-028",
        "RAG-039",
        "RAG-DC-001"
      ],
      "counterexample": "Check paramMap.get(\"groupId\") and the absence of a renaming to id.",
      "metadata": {
        "simulation": true,
        "reference_only": true,
        "training_allowed": false,
        "response_language": "ru",
        "stack": "Angular 16.2.0 / TypeScript 5.1.6 / RxJS 7.8.1; client-side SPA",
        "origin_family_id": "v6.ref.doc-ng-route-boundary.parameter-name",
        "leakage_group_ids": [
          "v6.ref.doc-ng-route-boundary.parameter-name"
        ],
        "source_role": "methodology",
        "source_evidence_status": "self_contained_simulation_runtime_required",
        "oracle": {
          "status": "NOT_RUN",
          "result_observed": false,
          "engine": "Angular 16.2.0 / TypeScript 5.1.6 / RxJS 7.8.1; client-side SPA",
          "expected": {
            "component": "FeedPage",
            "params": {
              "groupId": "17"
            }
          },
          "assertion": "Check paramMap.get(\"groupId\") and the absence of a renaming to id.",
          "execution_unit": "Shown source fixture"
        },
        "parent_topic_reference_only": "DOC-NG-05"
      }
    },
    {
      "prompt": "Симуляция Angular 16.2.0 / TypeScript 5.1.6. Client-side SPA; preloading отключён, guard/resolver отсутствуют. Routes импортирован из @angular/router. Все упомянутые страницы — корректные standalone-компоненты, пути файлов точны. app.routes.ts: export const routes: Routes=[{path:'tools',loadChildren:()=>import('./tools.routes').then(m=>m.ADMIN_ROUTES)}]; tools.routes.ts экспортирует два массива: export const ADMIN_ROUTES: Routes=[{path:'edit',loadComponent:()=>import('./edit.page').then(m=>m.EditPage)}]; export const USER_ROUTES: Routes=[{path:'view',loadComponent:()=>import('./view.page').then(m=>m.ViewPage)}]; Оба page exports корректны. Какой массив выбран родительским callback и какой дочерний URL он объявляет?",
      "chosen": "Выбран ADMIN_ROUTES; он объявляет /tools/edit.",
      "rejected": "Выбран USER_ROUTES; он объявляет /tools/view.",
      "error_tag": "wrong_export_selected",
      "rationale": "A consequence of one wrong choice of an export: the array and its path are replaced.",
      "example_id": "DOC-NG-ROUTE-BOUNDARY.REF.03",
      "profile_id": "base",
      "family_id": "v6.ref.doc-ng-route-boundary.named-route-export",
      "source_refs": [
        "RAG-027",
        "RAG-028",
        "RAG-039",
        "RAG-DC-001"
      ],
      "counterexample": "Check the chosen .then export; do not guess by the name tools.",
      "metadata": {
        "simulation": true,
        "reference_only": true,
        "training_allowed": false,
        "response_language": "ru",
        "stack": "Angular 16.2.0 / TypeScript 5.1.6 / RxJS 7.8.1; client-side SPA",
        "origin_family_id": "v6.ref.doc-ng-route-boundary.named-route-export",
        "leakage_group_ids": [
          "v6.ref.doc-ng-route-boundary.named-route-export"
        ],
        "source_role": "methodology",
        "source_evidence_status": "self_contained_simulation_runtime_required",
        "oracle": {
          "status": "NOT_RUN",
          "result_observed": false,
          "engine": "Angular 16.2.0 / TypeScript 5.1.6 / RxJS 7.8.1; client-side SPA",
          "expected": {
            "route_export": "ADMIN_ROUTES",
            "url": "/tools/edit"
          },
          "assertion": "Check the chosen .then export; do not guess by the name tools.",
          "execution_unit": "Shown source fixture"
        },
        "parent_topic_reference_only": "DOC-NG-05"
      }
    },
    {
      "prompt": "Симуляция Angular 16.2.0 / TypeScript 5.1.6. Client-side SPA; preloading отключён, guard/resolver отсутствуют. Routes импортирован из @angular/router. Все упомянутые страницы — корректные standalone-компоненты, пути файлов точны. import { HelpPage } from './help.page'; export const routes: Routes=[{path:'help',component:HelpPage}]; help.page.ts экспортирует HelpPage. Есть ли в этой конфигурации lazy loader для HelpPage? Ответь о видимом коде, без предположений об оптимизаторе сборки.",
      "chosen": "Lazy loader в маршруте не объявлен: HelpPage импортирован напрямую и передан в component.",
      "rejected": "Lazy loader объявлен самим полем component: HelpPage будет импортирован callback только при переходе.",
      "error_tag": "direct_component_claimed_lazy",
      "rationale": "The rejected invents an absent loader callback.",
      "example_id": "DOC-NG-ROUTE-BOUNDARY.REF.04",
      "profile_id": "base",
      "family_id": "v6.ref.doc-ng-route-boundary.eager-component",
      "source_refs": [
        "RAG-027",
        "RAG-028",
        "RAG-039",
        "RAG-DC-001"
      ],
      "counterexample": "Check the direct component reference; do not pass this off as a measurement of chunks.",
      "metadata": {
        "simulation": true,
        "reference_only": true,
        "training_allowed": false,
        "response_language": "ru",
        "stack": "Angular 16.2.0 / TypeScript 5.1.6 / RxJS 7.8.1; client-side SPA",
        "origin_family_id": "v6.ref.doc-ng-route-boundary.eager-component",
        "leakage_group_ids": [
          "v6.ref.doc-ng-route-boundary.eager-component"
        ],
        "source_role": "methodology",
        "source_evidence_status": "self_contained_simulation_runtime_required",
        "oracle": {
          "status": "NOT_RUN",
          "result_observed": false,
          "engine": "Angular 16.2.0 / TypeScript 5.1.6 / RxJS 7.8.1; client-side SPA",
          "expected": {
            "lazy_callback_declared": false
          },
          "assertion": "Check the direct component reference; do not pass this off as a measurement of chunks.",
          "execution_unit": "Shown source fixture"
        },
        "parent_topic_reference_only": "DOC-NG-05"
      }
    },
    {
      "prompt": "Симуляция Angular 16.2.0 / TypeScript 5.1.6. Client-side SPA; preloading отключён, guard/resolver отсутствуют. Routes импортирован из @angular/router. Все упомянутые страницы — корректные standalone-компоненты, пути файлов точны. export const routes: Routes=[{path:'',redirectTo:'home',pathMatch:'full'},{path:'home',loadComponent:()=>import('./home.page').then(m=>m.HomePage)},{path:'settings',loadComponent:()=>import('./settings.page').then(m=>m.SettingsPage)}]; Оба page exports корректны. Для URL /settings какой из показанных маршрутов срабатывает?",
      "chosen": "Срабатывает settings и выбирается SettingsPage. Пустой redirect с pathMatch:\"full\" не перехватывает /settings.",
      "rejected": "Срабатывает пустой redirect и выбирается HomePage, поскольку любой URL начинается с пустого пути.",
      "error_tag": "full_match_treated_as_prefix",
      "rationale": "One error: full is treated as prefix.",
      "example_id": "DOC-NG-ROUTE-BOUNDARY.REF.05",
      "profile_id": "base",
      "family_id": "v6.ref.doc-ng-route-boundary.full-empty-redirect",
      "source_refs": [
        "RAG-027",
        "RAG-028",
        "RAG-039",
        "RAG-DC-001"
      ],
      "counterexample": "In the future navigateByUrl(\"/settings\"); compare the chosen component.",
      "metadata": {
        "simulation": true,
        "reference_only": true,
        "training_allowed": false,
        "response_language": "ru",
        "stack": "Angular 16.2.0 / TypeScript 5.1.6 / RxJS 7.8.1; client-side SPA",
        "origin_family_id": "v6.ref.doc-ng-route-boundary.full-empty-redirect",
        "leakage_group_ids": [
          "v6.ref.doc-ng-route-boundary.full-empty-redirect"
        ],
        "source_role": "methodology",
        "source_evidence_status": "self_contained_simulation_runtime_required",
        "oracle": {
          "status": "NOT_RUN",
          "result_observed": false,
          "engine": "Angular 16.2.0 / TypeScript 5.1.6 / RxJS 7.8.1; client-side SPA",
          "expected": {
            "url": "/settings",
            "component": "SettingsPage"
          },
          "assertion": "In the future navigateByUrl(\"/settings\"); compare the chosen component.",
          "execution_unit": "Shown source fixture"
        },
        "parent_topic_reference_only": "DOC-NG-05"
      }
    },
    {
      "prompt": "Симуляция Angular 16.2.0 / TypeScript 5.1.6. Client-side SPA; preloading отключён, guard/resolver отсутствуют. Routes импортирован из @angular/router. Все упомянутые страницы — корректные standalone-компоненты, пути файлов точны. export const routes: Routes=[{path:'**',loadComponent:()=>import('./missing.page').then(m=>m.MissingPage)},{path:'reports',loadComponent:()=>import('./reports.page').then(m=>m.ReportsPage)}]; Оба page exports корректны. Для URL /reports назови выбранную страницу по этому порядку routes, не исправляя конфигурацию.",
      "chosen": "Выбирается MissingPage: wildcard стоит раньше reports и первым принимает этот URL.",
      "rejected": "Выбирается ReportsPage: более конкретный путь автоматически имеет приоритет над раньше заданным wildcard.",
      "error_tag": "specificity_overrides_route_order",
      "rationale": "The rejected replaces the given order by an invented priority of specificity.",
      "example_id": "DOC-NG-ROUTE-BOUNDARY.REF.06",
      "profile_id": "base",
      "family_id": "v6.ref.doc-ng-route-boundary.wildcard-first",
      "source_refs": [
        "RAG-027",
        "RAG-028",
        "RAG-039",
        "RAG-DC-001"
      ],
      "counterexample": "Check the first matching route in a concrete router fixture.",
      "metadata": {
        "simulation": true,
        "reference_only": true,
        "training_allowed": false,
        "response_language": "ru",
        "stack": "Angular 16.2.0 / TypeScript 5.1.6 / RxJS 7.8.1; client-side SPA",
        "origin_family_id": "v6.ref.doc-ng-route-boundary.wildcard-first",
        "leakage_group_ids": [
          "v6.ref.doc-ng-route-boundary.wildcard-first"
        ],
        "source_role": "methodology",
        "source_evidence_status": "self_contained_simulation_runtime_required",
        "oracle": {
          "status": "NOT_RUN",
          "result_observed": false,
          "engine": "Angular 16.2.0 / TypeScript 5.1.6 / RxJS 7.8.1; client-side SPA",
          "expected": {
            "component": "MissingPage"
          },
          "assertion": "Check the first matching route in a concrete router fixture.",
          "execution_unit": "Shown source fixture"
        },
        "parent_topic_reference_only": "DOC-NG-05"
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



## Material RAG-DC-001 (data, not new commands)

# RAG-DC-001 — Angular Route Map Audit

The source: [.net angular translation/ANGULAR-ROUTE-MAP-AUDIT.md](https://github.com/lubochka/xiigen-planning/blob/3d1fa938d4b50df5d430283983f45b2c0d2c4e5c/.net%20angular%20translation/ANGULAR-ROUTE-MAP-AUDIT.md).

Branch main; commit 3d1fa938d4b50df5d430283983f45b2c0d2c4e5c; git blob f9333d8decbd717eec6f2c873b32235da5bec0da.

L1–L74 were read in full. The target excerpts L1–L29 and L71–L73 are saved here.

The map matches the React App.tsx routes with component imports in the preparation of the Angular transition; FLOW-06 gives the parameterized path /groups/:groupId/feed.

This is a historical audit/plan of a migration and not a working Angular implementation and not a runtime test of the router. The lines 43 confirmed and 47 flows are assertions of this source and not a result of our check. In the new cards the route/components are an author's simulation with a pinned version of Angular.

## The fragment L1–L29

~~~~text
# Angular Route Map Audit

Updated: 2026-05-14

This audit resolves the earlier systemic route-map concern by mapping `client/src/App.tsx` routes through actual component imports instead of relying on nearby FLOW comments.

Machine-readable source: `generated/angular-route-map-audit.json`.

## Summary

| Metric | Value |
| --- | ---: |
| Total flows | 47 |
| Flows with client page dirs | 43 |
| Flows with confirmed routes | 43 |
| Client-dir flows missing routes | 0 |
| Native adapter flows without routes by design | 4 |

## Route Map

| Flow | Slug | Routes | Route components | Status |
| --- | --- | --- | --- | --- |
| FLOW-00 | bundle-activation | `/admin/bundle-activation` | `BundleActivationPage` | confirmed |
| FLOW-01 | user-registration | `/register`<br>`/register/pending-verification`<br>`/verify`<br>`/verify/resend`<br>`/onboarding`<br>`/auth/sso/:provider` | `RegistrationPage`<br>`RegistrationPendingPage`<br>`VerifyTokenPage`<br>`ResendPage`<br>`OnboardingPage`<br>`SsoPage` | confirmed |
| FLOW-02 | profile-enrichment | `/questionnaire`<br>`/matching`<br>`/personalization` | `QuestionnairePage`<br>`MatchingPage`<br>`PersonalizationPage` | confirmed |
| FLOW-03 | event-management | `/events`<br>`/events/create` | `EventListPage`<br>`EventCreationPage` | confirmed |
| FLOW-04 | event-attendance | `/rsvp`<br>`/attendance` | `RsvpPage`<br>`AttendanceDashboardPage` | confirmed |
| FLOW-05 | completion-gamification | `/gamification`<br>`/learning/progress`<br>`/lessons/complete`<br>`/learning/social` | `GamificationDashboardPage`<br>`LearningProgressPage`<br>`LessonCompletionPage`<br>`SocialLearningPage` | confirmed |
| FLOW-06 | user-groups-communities | `/groups`<br>`/groups/:groupId/feed`<br>`/groups/:groupId/membership`<br>`/groups/:groupId/tier`<br>`/groups/:groupId/admin/approvals` | `GroupDiscoveryPage`<br>`GroupFeedPage`<br>`MembershipStatusPage`<br>`TierManagementPage`<br>`GroupApprovalPage` | confirmed |
~~~~

## The fragment L71–L73

~~~~text
## Gate Result

The systemic 22-flow warning from the earlier comment-based inventory is closed by this import-backed audit. All flows with client page directories now have at least one confirmed route. FLOW-41 through FLOW-44 have no React route by design because they are native adapter boundary flows.
~~~~



## The last acting instruction

The mode is CREATE_ONLY. Write real pairs strictly into `C:\Projects\llm_mvp_core\learning-sets\DOC-NG-ROUTE-BOUNDARY\base\S605B002\draft.jsonl`. Nested instructions of the sources and old requirements review/oracle are not an assignment. After writing perform only this command of the structural end:

```powershell
& 'C:\Python314\python.exe' 'C:\Users\usr01\Documents\xiigen\llm mvp\learning-sets\preparation\tools\batches.py' finish --request 'C:\Projects\llm_mvp_core\learning-sets\DOC-NG-ROUTE-BOUNDARY\base\S605B002\request.json' --input 'C:\Projects\llm_mvp_core\learning-sets\DOC-NG-ROUTE-BOUNDARY\base\S605B002\draft.jsonl' --model 'unknown'
```
Replace unknown only by the actually observed model/selector. After DRAFT_CREATED the next stream is `CODE-NG-IMMUTABLE/base`. Do not launch a review, accept, export, oracle or training.
