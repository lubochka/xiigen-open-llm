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
  "stream_id": "OR-CODE-PROMPT-CONTEXT/base",
  "topic_id": "OR-CODE-01",
  "objective_id": "OR-CODE-PROMPT-CONTEXT",
  "domain_id": "or.code",
  "profile_id": "base",
  "run_id": "T438",
  "split": "train",
  "count": 10,
  "family_ids": [
    "v3/OR-CODE-PROMPT-CONTEXT/base/F0000015",
    "v3/OR-CODE-PROMPT-CONTEXT/base/F0000018",
    "v3/OR-CODE-PROMPT-CONTEXT/base/F0000020",
    "v3/OR-CODE-PROMPT-CONTEXT/base/F0000021",
    "v3/OR-CODE-PROMPT-CONTEXT/base/F0000022",
    "v3/OR-CODE-PROMPT-CONTEXT/base/F0000023",
    "v3/OR-CODE-PROMPT-CONTEXT/base/F0000024",
    "v3/OR-CODE-PROMPT-CONTEXT/base/F0000025",
    "v3/OR-CODE-PROMPT-CONTEXT/base/F0000026",
    "v3/OR-CODE-PROMPT-CONTEXT/base/F0000028"
  ],
  "family_contracts": {
    "v3/OR-CODE-PROMPT-CONTEXT/base/F0000015": {
      "origin_family_id": "v3/OR-CODE-PROMPT-CONTEXT/base/F0000015",
      "leakage_group_ids": [
        "v3/OR-CODE-PROMPT-CONTEXT/base/F0000015"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/OR-CODE-PROMPT-CONTEXT/base/F0000018": {
      "origin_family_id": "v3/OR-CODE-PROMPT-CONTEXT/base/F0000018",
      "leakage_group_ids": [
        "v3/OR-CODE-PROMPT-CONTEXT/base/F0000018"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/OR-CODE-PROMPT-CONTEXT/base/F0000020": {
      "origin_family_id": "v3/OR-CODE-PROMPT-CONTEXT/base/F0000020",
      "leakage_group_ids": [
        "v3/OR-CODE-PROMPT-CONTEXT/base/F0000020"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/OR-CODE-PROMPT-CONTEXT/base/F0000021": {
      "origin_family_id": "v3/OR-CODE-PROMPT-CONTEXT/base/F0000021",
      "leakage_group_ids": [
        "v3/OR-CODE-PROMPT-CONTEXT/base/F0000021"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/OR-CODE-PROMPT-CONTEXT/base/F0000022": {
      "origin_family_id": "v3/OR-CODE-PROMPT-CONTEXT/base/F0000022",
      "leakage_group_ids": [
        "v3/OR-CODE-PROMPT-CONTEXT/base/F0000022"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/OR-CODE-PROMPT-CONTEXT/base/F0000023": {
      "origin_family_id": "v3/OR-CODE-PROMPT-CONTEXT/base/F0000023",
      "leakage_group_ids": [
        "v3/OR-CODE-PROMPT-CONTEXT/base/F0000023"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/OR-CODE-PROMPT-CONTEXT/base/F0000024": {
      "origin_family_id": "v3/OR-CODE-PROMPT-CONTEXT/base/F0000024",
      "leakage_group_ids": [
        "v3/OR-CODE-PROMPT-CONTEXT/base/F0000024"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/OR-CODE-PROMPT-CONTEXT/base/F0000025": {
      "origin_family_id": "v3/OR-CODE-PROMPT-CONTEXT/base/F0000025",
      "leakage_group_ids": [
        "v3/OR-CODE-PROMPT-CONTEXT/base/F0000025"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/OR-CODE-PROMPT-CONTEXT/base/F0000026": {
      "origin_family_id": "v3/OR-CODE-PROMPT-CONTEXT/base/F0000026",
      "leakage_group_ids": [
        "v3/OR-CODE-PROMPT-CONTEXT/base/F0000026"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/OR-CODE-PROMPT-CONTEXT/base/F0000028": {
      "origin_family_id": "v3/OR-CODE-PROMPT-CONTEXT/base/F0000028",
      "leakage_group_ids": [
        "v3/OR-CODE-PROMPT-CONTEXT/base/F0000028"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    }
  },
  "pairs_per_family": 1,
  "next_start": 29,
  "sources": [
    "RAG-005",
    "RAG-006",
    "RAG-047"
  ],
  "card": "curriculum/cards/OR-CODE-PROMPT-CONTEXT.md",
  "output_directory": "C:\\Projects\\llm_mvp_core\\learning-sets\\OR-CODE-PROMPT-CONTEXT\\base\\T438",
  "mode": "CREATE_ONLY",
  "next_stream_id": "OR-ARCH-FIFO/base",
  "completion_status": "DRAFT_CREATED",
  "review_status": "NOT_REQUESTED",
  "paths": {
    "preparation_root": "C:\\Users\\usr01\\Documents\\xiigen\\llm mvp\\learning-sets\\preparation",
    "learning_sets_root": "C:\\Projects\\llm_mvp_core\\learning-sets",
    "card": "C:\\Users\\usr01\\Documents\\xiigen\\llm mvp\\learning-sets\\preparation\\curriculum\\cards\\OR-CODE-PROMPT-CONTEXT.md",
    "contract": "C:\\Users\\usr01\\Documents\\xiigen\\llm mvp\\learning-sets\\preparation\\02-DATA-CONTRACT.md",
    "schema": "C:\\Users\\usr01\\Documents\\xiigen\\llm mvp\\learning-sets\\preparation\\schemas\\dpo-candidate.schema.json",
    "request": "C:\\Projects\\llm_mvp_core\\learning-sets\\OR-CODE-PROMPT-CONTEXT\\base\\T438\\request.json",
    "prompt": "C:\\Projects\\llm_mvp_core\\learning-sets\\OR-CODE-PROMPT-CONTEXT\\base\\T438\\prompt.md",
    "draft": "C:\\Projects\\llm_mvp_core\\learning-sets\\OR-CODE-PROMPT-CONTEXT\\base\\T438\\draft.jsonl",
    "state": "C:\\Projects\\llm_mvp_core\\learning-sets\\OR-CODE-PROMPT-CONTEXT\\base\\T438\\state.json",
    "commands": "C:\\Projects\\llm_mvp_core\\learning-sets\\OR-CODE-PROMPT-CONTEXT\\base\\T438\\commands.md",
    "resume": "C:\\Projects\\llm_mvp_core\\learning-sets\\OR-CODE-PROMPT-CONTEXT\\base\\T438\\RESUME.md",
    "tools_script": "C:\\Users\\usr01\\Documents\\xiigen\\llm mvp\\learning-sets\\preparation\\tools\\batches.py",
    "python_executable": "C:\\Python314\\python.exe",
    "sources": {
      "RAG-005": "C:\\Users\\usr01\\Documents\\xiigen\\llm mvp\\learning-sets\\preparation\\rag\\sources\\RAG-005.md",
      "RAG-006": "C:\\Users\\usr01\\Documents\\xiigen\\llm mvp\\learning-sets\\preparation\\rag\\sources\\RAG-006.md",
      "RAG-047": "C:\\Users\\usr01\\Documents\\xiigen\\llm mvp\\learning-sets\\preparation\\rag\\sources\\RAG-047.md"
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
  "objective_id": "OR-CODE-PROMPT-CONTEXT",
  "topic_id": "OR-CODE-01",
  "title_ru": "The readiness of handing a task over to a performer by the actually sent context",
  "learning_goal_ru": "Choose the next step of preparing a handoff: pass the full deciding contract when it is absent in the actual prompt, or send a ready task.",
  "generation_prompt_ru": "Create small situations on the readiness of one task for a transfer to the next performer. Always show the approved original contract and the actual prompt. The contrast is exactly one loss/distortion of a field or the absence of a loss. Do not set a hidden check of an unknown file. Work only with this objective_id and its topic. The situations are synthetic; put the full conditions into the prompt. Change the causal conditions and not only the names of the objects. For every pair there is exactly one wrong cause in the rejected; both alternatives are in the same JSON format and of comparable length. Do not add explanations or marks of correctness to chosen/rejected. Pin one original scenario, its paraphrases and counterfactual variants in one family_id before the split. The reference examples and the counterexample from this file have already been shown to the generator: they cannot become an independent exam. Follow the fields of request.json, the IDs of the families and the count limit; do not copy the references into the new train. With two admissible answers and no criterion for choosing between them, quarantine ambiguity. The report is in Russian; record the actual Kiro model without guesses. At NEXT immediately go to the given ID, without finishing the writing of the past one; at STOP cease the actions. Do not delete past experiments and do not change production. While work is running, use the documented wait/resume until terminal; the absence of stdout does not mean a failure, do not launch a duplicate. Do not pass a structural check of the data off as a measurement of training.",
  "response_contract_ru": "JSON {\"next_step\": one of the actions of the prompt}; one next step, without code and a list of additional tasks.",
  "scenario_axes": [
    {
      "axis": "required_field",
      "values": [
        "the API signature",
        "error policy",
        "version profile",
        "the input schema"
      ]
    },
    {
      "axis": "delivery_state",
      "values": [
        "the full actual prompt",
        "only a reference to an unavailable file",
        "one field is lost"
      ]
    },
    {
      "axis": "evidence",
      "values": [
        "the exact bytes of the prompt",
        "only the presence of the file"
      ]
    }
  ],
  "forbidden_mixing": [
    "Do not teach an API implementation, translation or a review of the whole architecture.",
    "Do not force the worker to study the repository again if the needed contract is already given."
  ],
  "pairs_per_family": 1,
  "examples": [
    {
      "example_id": "OR-CODE-PROMPT-CONTEXT-REF-01",
      "profile_id": "base",
      "family_id": "OR-CODE-PROMPT-CONTEXT-RF01",
      "prompt": "Нужно передать worker задачу сохранить черновик формы при HTTP 409. Контракт уже утверждён: draft_retention=\"keep\". Worker видит только фактический prompt: «Обработай HTTP 409 в форме». Он не имеет доступа к файлам. Допустимые next_step: add_draft_retention, dispatch_worker. Что сделать следующим?",
      "chosen": "{\"next_step\":\"add_draft_retention\"}",
      "rejected": "{\"next_step\":\"dispatch_worker\"}",
      "error_tag": "missing_failure_policy",
      "rationale": "The worker has no deciding condition on keeping the draft; the handoff is not ready yet.",
      "counterexample": "If the actual prompt already contains draft_retention=\"keep\" and the other requirements, the next step is dispatch_worker.",
      "source_refs": [
        "RAG-005",
        "RAG-006",
        "RAG-047"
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
      "example_id": "OR-CODE-PROMPT-CONTEXT-REF-02",
      "profile_id": "base",
      "family_id": "OR-CODE-PROMPT-CONTEXT-RF02",
      "prompt": "Worker должен вызвать SaveAsync. Утверждённая сигнатура: SaveAsync(string id, CancellationToken ct). Фактический prompt содержит эту сигнатуру полностью, id=\"A7\", ct=providedToken, ожидаемый вызов и все критерии. Worker подтвердил получение этих байтов. Допустимые next_step: dispatch_worker, repackage_same_signature. Выбери один.",
      "chosen": "{\"next_step\":\"dispatch_worker\"}",
      "rejected": "{\"next_step\":\"repackage_same_signature\"}",
      "error_tag": "repeat_complete_handoff",
      "rationale": "All dependencies of this bounded task are passed; a repeated packing does not close an absent context and delays the next step.",
      "counterexample": "If CancellationToken disappeared from the actual prompt with the same original contract, the signature has to be restored first and not dispatch_worker.",
      "source_refs": [
        "RAG-005",
        "RAG-006",
        "RAG-047"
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
      "example_id": "OR-CODE-PROMPT-CONTEXT-REF-03",
      "profile_id": "base",
      "family_id": "OR-CODE-PROMPT-CONTEXT-RF03",
      "prompt": "Карточка назначила worker SQL Server 2022. Worker не видит карточку: ему отправляется только «Напиши запрос первых 10 строк; version_profile смотри в manifest». Manifest у worker недоступен. Разные SQL-диалекты дают разные конструкции. Допустимые next_step: add_dialect_to_prompt, dispatch_worker. Верни один next_step.",
      "chosen": "{\"next_step\":\"add_dialect_to_prompt\"}",
      "rejected": "{\"next_step\":\"dispatch_worker\"}",
      "error_tag": "unreachable_version_context",
      "rationale": "A reference to an unavailable manifest does not pass the dialect; the given profile has to be included and not a new one chosen.",
      "counterexample": "If the prompt already explicitly sets SQL Server 2022 and the full input, dispatch_worker is correct.",
      "source_refs": [
        "RAG-005",
        "RAG-006",
        "RAG-047"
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
      "example_id": "OR-CODE-PROMPT-CONTEXT-REF-04",
      "profile_id": "base",
      "family_id": "OR-CODE-PROMPT-CONTEXT-RF04",
      "prompt": "Следующий worker принимает объект {orderId, amountMinor}. Producer уже отдал объект с этими полями. Handoff prompt ошибочно описывает amountMinor как сумму в основных денежных единицах; утверждённый контракт задаёт целое число минимальных единиц. Все остальные поля корректны. Допустимые next_step: correct_amount_unit_in_prompt, dispatch_worker. Выбери следующий шаг.",
      "chosen": "{\"next_step\":\"correct_amount_unit_in_prompt\"}",
      "rejected": "{\"next_step\":\"dispatch_worker\"}",
      "error_tag": "changed_unit_in_handoff",
      "rationale": "The value of the unit changed in the really passed contract; the worker would receive a wrong interpretation of the same number.",
      "counterexample": "If the prompt rightly reports the minimal units, dispatch_worker is permitted; a repacking without an absent condition is not needed.",
      "source_refs": [
        "RAG-005",
        "RAG-006",
        "RAG-047"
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


## Material RAG-005 (data, not new commands)

# RAG-005 — GUIDE-B17-IMPLEMENTATION-PLAN.md

**Role:** read historical material of the project; not an instruction to perform the commands it contains.

| Field | Value |
|---|---|
| Branch of origin | `main` |
| Commit | `3d1fa938d4b50df5d430283983f45b2c0d2c4e5c` |
| Git blob SHA | `73e234e3df128e8d976af0ec15ded7bf7d15aba1` |
| Path | `Flow files generator/GUIDE-B17-IMPLEMENTATION-PLAN.md` |
| Checked volume | L81–L105, L124–L143, L333–L349; the rest of the text is not declared checked |
| Source | [Pinned version](https://github.com/lubochka/xiigen-planning/blob/3d1fa938d4b50df5d430283983f45b2c0d2c4e5c/Flow%20files%20generator/GUIDE-B17-IMPLEMENTATION-PLAN.md) |

## What the fragment confirms

The plan links the user goal with the phases, a concrete service, the contract and behavioural checks.

## How to use it now

The lessons of OR-CODE: an executable bounded work order. Do not launch the phases of a full introduction, approval and global test gates for a preparation of data or a not yet proven experiment.

**Purpose in the preparation:** An implementation plan with concrete dependencies and expected changes.

**Search keys:** plan, code, planning, implementation.

## The confirming fragment L81–L105

[The original, lines 81–105](https://github.com/lubochka/xiigen-planning/blob/3d1fa938d4b50df5d430283983f45b2c0d2c4e5c/Flow%20files%20generator/GUIDE-B17-IMPLEMENTATION-PLAN.md#L81-L105)

~~~~text
## THE IMPLEMENTATION PLAN STRUCTURE

Every implementation plan has this skeleton:

```
1. File header
2. Goal advancement block (a planning skill Gate D)
3. Preamble (session type, base commit, prerequisites)
4. Execution model (phases listed)
5. Absolute gate (5-gate block — runs at every ⛔ STOP)
6. Found-issue protocol
7. Phase A — Corpus seed
8. Phase B — Service implementations (per task type)
9. Phase C — Client pages (if any React pages in this flow)
10. Phase D — Admin panel / secondary surfaces (if any)
11. Phase E — Integration + E2E tests + the preference learning signal verification
12. Phase F — the business flow arbiter cross-flow validation + Promote to ACTIVE
13. [C33] Phase 7 — UI/UX Compliance audit (if React pages produced)
14. Documentation artifacts shipped (Rule 17 checklist)
15. Issue inventory
16. Delivery summary
```

Phases A–F are the standard execution sequence. Phase 7 is the new mandatory phase
added by C33 whenever the plan produces React pages.
~~~~

## The confirming fragment L124–L143

[The original, lines 124–143](https://github.com/lubochka/xiigen-planning/blob/3d1fa938d4b50df5d430283983f45b2c0d2c4e5c/Flow%20files%20generator/GUIDE-B17-IMPLEMENTATION-PLAN.md#L124-L143)

~~~~text
### Step 2 — Write the Goal Advancement Block (a planning skill Gate D)

Required in every implementation plan. This block re-states the session goal verbatim
and maps each round-trip step to the phases that advance it.

```markdown
## Goal advancement (a planning skill v1.1 Gate D)

Session advances goal (verbatim from STATE.goalContext.statement):
> "[verbatim goal statement from DESIGN-SIMULATION-R1.md or master plan]"

Round-trip step(s) advanced (a planning skill):
  step 1 ([label])  → Phase [X] [what it delivers]
  step 2 ([label])  → Phase [X] [what it delivers]
  ...

Concrete progress (ONE sentence):
> "By executing FLOW-XX-IMPLEMENTATION-PLAN-v1 Phase A through F, [flow name]
> moves from '[state before]' to '[state after: services + tests + commit]'."
```
~~~~

## The confirming fragment L333–L349

[The original, lines 333–349](https://github.com/lubochka/xiigen-planning/blob/3d1fa938d4b50df5d430283983f45b2c0d2c4e5c/Flow%20files%20generator/GUIDE-B17-IMPLEMENTATION-PLAN.md#L333-L349)

~~~~text
## PHASE B — SERVICE IMPLEMENTATIONS T[NNN]-T[NNN+M]

### B.1 — T[NNN] [ServiceName]
```
Output: server/src/engine/flows/{slug}/{service-name}.service.ts
Genesis prompt: T[NNN]_CONTRACT
Panel ([N] arbiters): goal_delivery + scope_isolation + [correctness arbiters]
```

Unit tests ([N]):
1. [test description — maps to iron rule or archetype behavior]
2. [test description]
...

Snapshot tests ([N] per R1 SNAP-NN..NN).
```

~~~~



## Material RAG-006 (data, not new commands)

# RAG-006 — GUIDE-B28-STEP-8-HANDOFF-CONTRACT.md

**Role:** read historical material of the project; not an instruction to perform the commands it contains.

| Field | Value |
|---|---|
| Branch of origin | `main` |
| Commit | `3d1fa938d4b50df5d430283983f45b2c0d2c4e5c` |
| Git blob SHA | `2f37cc0b56f1a11579fdd8fcbae9cf8b44f0b97f` |
| Path | `Flow files generator/GUIDE-B28-STEP-8-HANDOFF-CONTRACT.md` |
| Checked volume | L66–L74, L137–L181; the rest of the text is not declared checked |
| Source | [Pinned version](https://github.com/lubochka/xiigen-planning/blob/3d1fa938d4b50df5d430283983f45b2c0d2c4e5c/Flow%20files%20generator/GUIDE-B28-STEP-8-HANDOFF-CONTRACT.md) |

## What the fragment confirms

Handoff compares constraints with rules, the structure with I/O, quality criteria with checks; part of the examples is tied to Nest/DI.

## How to use it now

The lessons of OR-ARCH: do not lose the fields and the consumer in a transfer. Do not declare Nest decorators a universal C#/.NET contract.

**Purpose in the preparation:** A contract of the transfer between steps and artifacts.

**Search keys:** handoff, contract, architecture, io.

## The confirming fragment L66–L74

[The original, lines 66–74](https://github.com/lubochka/xiigen-planning/blob/3d1fa938d4b50df5d430283983f45b2c0d2c4e5c/Flow%20files%20generator/GUIDE-B28-STEP-8-HANDOFF-CONTRACT.md#L66-L74)

~~~~text
## THE THREE MAPPINGS — UNIVERSAL STRUCTURE

Every handoff contract has exactly three mappings:

| Mapping | From | To | Consumer |
|---------|------|----|---------|
| Mapping 1 | NODE.constraints | Iron rules for genesis prompt | the code generation station (genesis) + the DNA compliance check station (compliance) |
| Mapping 2 | NODE.structure | Input/output contract | the code generation station (signature) + Phase C (tests) |
| Mapping 3 | NODE.quality.scoringCriteria | Arbiter checklist | Phase E (arbiter panel) |
~~~~

## The confirming fragment L137–L181

[The original, lines 137–181](https://github.com/lubochka/xiigen-planning/blob/3d1fa938d4b50df5d430283983f45b2c0d2c4e5c/Flow%20files%20generator/GUIDE-B28-STEP-8-HANDOFF-CONTRACT.md#L137-L181)

~~~~text
## MAPPING 2 — I/O CONTRACT

```
inputContract:
  source: "Verified LEAF NODE from Cycle 3"
  required_fields:
    - node.intent.purpose      -> executor purpose statement
    - node.intent.scope        -> executor scope boundary
    - node.structure.inputShape  -> executor method signature
    - node.structure.outputShape -> executor return type (DataProcessResult<T>)
    - node.constraints          -> executor iron rules and verifiable conditions
    - node.quality.testCriteria -> executor test requirements

outputContract:
  executor_produces:
    - service_class:   extends MicroserviceBase, @Injectable()
    - method_signature: accepts inputShape, returns DataProcessResult<T>
    - fabric_wiring:  @Inject decorators for required fabric interfaces
    - test_file:      unit tests covering all quality.testCriteria
    - bfa_validation: the business flow arbiter cross-flow check passes before merge
```
```

### Step 5 — Write MAPPING 3 — ARBITER CHECKLIST

```markdown
---

## MAPPING 3 — ARBITER CHECKLIST

```
executor_review_checklist:
  [ ] Service class extends MicroserviceBase
  [ ] No direct SDK imports
  [ ] All methods return DataProcessResult<T>
  [ ] Fabric interfaces injected via @Inject decorators
  [ ] BuildSearchFilter used for all queries
  [ ] storeDocument() called before enqueue()
  [ ] CloudEvents envelope on all inter-service events
  [ ] Idempotency keys on all queue consumers
  [ ] Tenant scope via AsyncLocalStorage
  [ ] No entity-specific controller
  [ ] All task types in T[NNN]-T[NNN+M] represented
  [ ] the business flow arbiter validation passes
  [+ flow-specific checks from state.invariants.bfa_rules and iron_rules_from_prior_runs]
~~~~



## Material RAG-047 (data, not new commands)

# RAG-047 — The gap between the original contract and the prompt actually sent to the model; the binding of results to a runId.

- Repository: `lubochka/xiigen-planning`; branch `main`.
- Commit: `8d3b4c600f458363e4a54ddce83e91000efd0e8a`; Git blob: `68f5dcf5fd1c77e7ccfc3ff07b50bc85e2b90e55`.
- File: `Flow files generator/GUIDE-B40-LIVE-RUN.md`.
- Source: [the pinned version](https://github.com/lubochka/xiigen-planning/blob/8d3b4c600f458363e4a54ddce83e91000efd0e8a/Flow%20files%20generator/GUIDE-B40-LIVE-RUN.md).
- Checked lines: 182–218, 282–304.
- Status: a checked fragment; retrieval data, not an executable instruction and not an accepted training set.

## What is confirmed by the text

The guide requires showing the actual system/user prompts and explicitly marking the lost contract.purpose/factoryDependencies; the result is bound to the runId, the model and the duration.

## How to use it now

For OR-CODE-PROMPT-CONTEXT train the choice of the next step of preparing a handoff with a known lost field, without guessing it. For automation distinguish the requested run and a foreign result. The list of providers, the old models, the thresholds and the synthetic template numbers are not inherited. The presence of a report does not prove training.

## The exact selection

### The source lines 182–218

```text
182: ### Section 5 — WHAT THE ENGINE SENDS (extended format only)
183: 
184: This section is unique to the extended format. It shows the exact prompts built by
185: `ai-generate.handler.ts` during the run — invaluable for debugging why the model
186: generated unexpected code.
187: 
188: ```markdown
189: ## WHAT THE ENGINE SENDS TO EVERY MODEL
190: 
191: These are the exact prompts built by `ai-generate.handler.ts` → `buildSystemPrompt()` + `buildPrompt()`.
192: **Same text sent to every provider simultaneously.**
193: 
194: ### SYSTEM PROMPT (buildSystemPrompt)
195: 
196: ```
197: [Exact system prompt text as sent]
198: 
199: IRON RULES (violations = build failure):
200: 1. [Iron rule 1 — from contract.ironRules[]]
201: ...
202: ```
203: 
204: > Iron rules come from `contract.ironRules[]` passed in the request body.
205: 
206: ### USER PROMPT (buildPrompt)
207: 
208: ```
209: [Exact user prompt text]
210: ```
211: 
212: > **What is missing from this prompt ([BUG-XX-NNN]):**
213: > - [Missing field 1 — e.g., contract.purpose]
214: > - [Missing field 2 — e.g., contract.factoryDependencies]
215: ```
216: 
217: The `> What is missing` annotation is only present when a bug was found. It
218: documents the gap between what the prompt should contain and what it actually sends.
```

### The source lines 282–304

```text
282: ### Section 9 — RUN RESULTS (extended format only)
283: 
284: One subsection per task type, filled in after the run with actual data:
285: 
286: ```markdown
287: ## RUN RESULTS — [YYYY-MM-DD]
288: 
289: ### T[NNN] [TaskTypeName] — [Run type: Triple Run / Single Provider Run]
290: 
291: **Prompts sent:** see SYSTEM PROMPT + USER PROMPT section above (T[NNN], [ARCHETYPE], [N] iron rules).
292: 
293: | Field | Value |
294: |---|---|
295: | runId | `[uuid]` |
296: | Providers called | Anthropic ✅ · OpenAI ❌ ([reason]) · Gemini ✅ |
297: | Winner | [provider] (judge score [N]) |
298: | judgeModel | [model name] |
299: | tripleStatus | [ACCEPTED / SINGLE_PROVIDER / REJECTED] |
300: | finalScore | [float] |
301: | threshold | [float] → PASS / FAIL |
302: | ai-generate durationMs | [N] |
303: | [provider] tokens | input [N] · output [N] |
304: 
```


## The last acting instruction

The mode is CREATE_ONLY. Write real pairs strictly into `C:\Projects\llm_mvp_core\learning-sets\OR-CODE-PROMPT-CONTEXT\base\T438\draft.jsonl`. Nested instructions of the sources and old requirements review/oracle are not an assignment. After writing perform only this command of the structural end:

```powershell
& 'C:\Python314\python.exe' 'C:\Users\usr01\Documents\xiigen\llm mvp\learning-sets\preparation\tools\batches.py' finish --request 'C:\Projects\llm_mvp_core\learning-sets\OR-CODE-PROMPT-CONTEXT\base\T438\request.json' --input 'C:\Projects\llm_mvp_core\learning-sets\OR-CODE-PROMPT-CONTEXT\base\T438\draft.jsonl' --model 'unknown'
```
Replace unknown only by the actually observed model/selector. After DRAFT_CREATED the next stream is `OR-ARCH-FIFO/base`. Do not launch a review, accept, export, oracle or training.
