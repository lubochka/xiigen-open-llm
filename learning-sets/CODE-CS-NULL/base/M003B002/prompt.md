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
  "stream_id": "CODE-CS-NULL/base",
  "topic_id": "CODE-CS-01",
  "objective_id": "CODE-CS-NULL",
  "domain_id": "code.csharp",
  "profile_id": "base",
  "run_id": "M003B002",
  "split": "train",
  "count": 10,
  "family_ids": [
    "v3/CODE-CS-NULL/base/F0000012",
    "v3/CODE-CS-NULL/base/F0000013",
    "v3/CODE-CS-NULL/base/F0000016",
    "v3/CODE-CS-NULL/base/F0000017",
    "v3/CODE-CS-NULL/base/F0000018",
    "v3/CODE-CS-NULL/base/F0000019",
    "v3/CODE-CS-NULL/base/F0000020",
    "v3/CODE-CS-NULL/base/F0000021",
    "v3/CODE-CS-NULL/base/F0000022",
    "v3/CODE-CS-NULL/base/F0000023"
  ],
  "family_contracts": {
    "v3/CODE-CS-NULL/base/F0000012": {
      "origin_family_id": "v3/CODE-CS-NULL/base/F0000012",
      "leakage_group_ids": [
        "v3/CODE-CS-NULL/base/F0000012"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/CODE-CS-NULL/base/F0000013": {
      "origin_family_id": "v3/CODE-CS-NULL/base/F0000013",
      "leakage_group_ids": [
        "v3/CODE-CS-NULL/base/F0000013"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/CODE-CS-NULL/base/F0000016": {
      "origin_family_id": "v3/CODE-CS-NULL/base/F0000016",
      "leakage_group_ids": [
        "v3/CODE-CS-NULL/base/F0000016"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/CODE-CS-NULL/base/F0000017": {
      "origin_family_id": "v3/CODE-CS-NULL/base/F0000017",
      "leakage_group_ids": [
        "v3/CODE-CS-NULL/base/F0000017"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/CODE-CS-NULL/base/F0000018": {
      "origin_family_id": "v3/CODE-CS-NULL/base/F0000018",
      "leakage_group_ids": [
        "v3/CODE-CS-NULL/base/F0000018"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/CODE-CS-NULL/base/F0000019": {
      "origin_family_id": "v3/CODE-CS-NULL/base/F0000019",
      "leakage_group_ids": [
        "v3/CODE-CS-NULL/base/F0000019"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/CODE-CS-NULL/base/F0000020": {
      "origin_family_id": "v3/CODE-CS-NULL/base/F0000020",
      "leakage_group_ids": [
        "v3/CODE-CS-NULL/base/F0000020"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/CODE-CS-NULL/base/F0000021": {
      "origin_family_id": "v3/CODE-CS-NULL/base/F0000021",
      "leakage_group_ids": [
        "v3/CODE-CS-NULL/base/F0000021"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/CODE-CS-NULL/base/F0000022": {
      "origin_family_id": "v3/CODE-CS-NULL/base/F0000022",
      "leakage_group_ids": [
        "v3/CODE-CS-NULL/base/F0000022"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/CODE-CS-NULL/base/F0000023": {
      "origin_family_id": "v3/CODE-CS-NULL/base/F0000023",
      "leakage_group_ids": [
        "v3/CODE-CS-NULL/base/F0000023"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    }
  },
  "pairs_per_family": 1,
  "next_start": 24,
  "sources": [
    "RAG-027",
    "RAG-040"
  ],
  "card": "curriculum/cards/CODE-CS-NULL.md",
  "output_directory": "C:\\Projects\\llm_mvp_core\\learning-sets\\CODE-CS-NULL\\base\\M003B002",
  "mode": "CREATE_ONLY",
  "next_stream_id": "OR-ROUTE-INTENT/base",
  "completion_status": "DRAFT_CREATED",
  "review_status": "NOT_REQUESTED",
  "paths": {
    "preparation_root": "C:\\Users\\usr01\\Documents\\xiigen\\llm mvp\\learning-sets\\preparation",
    "learning_sets_root": "C:\\Projects\\llm_mvp_core\\learning-sets",
    "card": "C:\\Users\\usr01\\Documents\\xiigen\\llm mvp\\learning-sets\\preparation\\curriculum\\cards\\CODE-CS-NULL.md",
    "contract": "C:\\Users\\usr01\\Documents\\xiigen\\llm mvp\\learning-sets\\preparation\\02-DATA-CONTRACT.md",
    "schema": "C:\\Users\\usr01\\Documents\\xiigen\\llm mvp\\learning-sets\\preparation\\schemas\\dpo-candidate.schema.json",
    "request": "C:\\Projects\\llm_mvp_core\\learning-sets\\CODE-CS-NULL\\base\\M003B002\\request.json",
    "prompt": "C:\\Projects\\llm_mvp_core\\learning-sets\\CODE-CS-NULL\\base\\M003B002\\prompt.md",
    "draft": "C:\\Projects\\llm_mvp_core\\learning-sets\\CODE-CS-NULL\\base\\M003B002\\draft.jsonl",
    "state": "C:\\Projects\\llm_mvp_core\\learning-sets\\CODE-CS-NULL\\base\\M003B002\\state.json",
    "commands": "C:\\Projects\\llm_mvp_core\\learning-sets\\CODE-CS-NULL\\base\\M003B002\\commands.md",
    "resume": "C:\\Projects\\llm_mvp_core\\learning-sets\\CODE-CS-NULL\\base\\M003B002\\RESUME.md",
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
  "objective_id": "CODE-CS-NULL",
  "topic_id": "CODE-CS-01",
  "title_ru": "Implement a substitution only instead of null",
  "learning_goal_ru": "By an explicit contract implement a null-only fallback, keeping an empty string, spaces and exact characters.",
  "generation_prompt_ru": "Generate only one full C# 10/.NET 6 method declaration for a null-only fallback. The contract has to name the signature, the fallback and the examples null/empty/whitespace. Use an admissible implementation ?? or the equivalent check is null. The rejected compiles and violates one boundary empty/whitespace/trim. Do not make a negative example simply of another syntax of correct code. All comparisons of the oracle are ordinal, without Trim and normalization.\n\nWork only with the given objective_id and the assigned family_id/split/count of request.json. Write one semantic pair per assigned family; chosen and rejected must have the same format and differ by one checkable error. Put all information, versions, source data and the contract of the answer into the prompt: the learner does not receive metadata. The examples below are open author's reference seeds, not a closed EXAM, not a corpus generated by a Chinese model and not measured results. Do not copy reference rows into TRAIN under a new ID. A renaming of variables/tables and a replacement of numbers do not make a template a new independent family. For documentation explain exactly the shown code, for generation return only the requested code. Do not insert labels, the rationale, a source ID and the preferred position into the answers. The oracle expected is an expectation assigned in advance; the status stays NOT_RUN until the corresponding runtime is really performed. Do not launch the runtime oracle now; save its expectations as NOT_RUN, do not pass them off as an observed result. Do not go over to another topic inside the package. At NEXT immediately use the next ID of the registry, at STOP cease new actions. Do not change production and old experiments; the report is in Russian according to 08-REPORT-TEMPLATE.md, the actual current Kiro model without an override.",
  "response_contract_ru": "Only the full declaration of the given method without Markdown, comments, tests or an explanation.",
  "scenario_axes": [
    {
      "axis": "fallback",
      "values": [
        "a fixed literal",
        "a non-null parameter",
        "an empty string"
      ]
    },
    {
      "axis": "null-only syntax",
      "values": [
        "??",
        "if is null",
        "a ternary expression"
      ]
    },
    {
      "axis": "control of preservation",
      "values": [
        "an empty string",
        "a space",
        "edge spaces"
      ]
    }
  ],
  "forbidden_mixing": [
    "validation of business rules",
    "exception handling",
    "async",
    "trim as a useful improvement"
  ],
  "pairs_per_family": 1,
  "examples": [
    {
      "example_id": "CODE-CS-NULL.REF.01",
      "profile_id": "base",
      "family_id": "ref.cs.null-fallback.literal.01",
      "prompt": "Авторская симуляция. C# 10 / .NET 6, nullable enabled. Напиши внутри класса метод string Label(string? s). Только при null вернуть \"(нет)\"; при \"\", \" \" и любом другом значении вернуть точное s без изменений. Ответ — только полное объявление метода.",
      "chosen": "string Label(string? s) => s ?? \"(нет)\";",
      "rejected": "string Label(string? s) => string.IsNullOrEmpty(s) ? \"(нет)\" : s;",
      "error_tag": "empty_treated_as_null",
      "rationale": "The rejected compiles but replaces an empty string by the fallback; the chosen follows the null-only contract.",
      "counterexample": "s=\"\": the chosen returns \"\", the rejected returns \"(нет)\" (\"none\").",
      "source_refs": [
        "RAG-027",
        "RAG-040"
      ],
      "metadata": {
        "response_language": "ru",
        "stack": "C# 10 / .NET 6; nullable reference types enabled",
        "simulation": true,
        "source_role": "methodology",
        "reference_only": true,
        "origin_family_id": "ref.cs.null-fallback.literal.01",
        "leakage_group_ids": [
          "ref.cs.null-fallback.literal.01"
        ],
        "oracle": {
          "status": "NOT_RUN",
          "result_observed": false,
          "engine": "dotnet6",
          "cases": [
            {
              "input": null,
              "expected": "(нет)"
            },
            {
              "input": "",
              "expected": ""
            },
            {
              "input": " ",
              "expected": " "
            },
            {
              "input": "A",
              "expected": "A"
            }
          ],
          "assertion": "Compile each method in an isolated class and compare exact outputs for the same inputs."
        }
      }
    },
    {
      "example_id": "CODE-CS-NULL.REF.02",
      "profile_id": "base",
      "family_id": "ref.cs.null-fallback.parameter.01",
      "prompt": "Авторская симуляция. C# 10 / .NET 6, nullable enabled. Напиши метод string Pick(string? value, string fallback), где fallback гарантированно не-null. Верни fallback только если value=null. Пустая и пробельная строки являются значениями и сохраняются. Ответ — только объявление метода.",
      "chosen": "string Pick(string? value, string fallback) => value ?? fallback;",
      "rejected": "string Pick(string? value, string fallback) => value is null || value == \" \" ? fallback : value;",
      "error_tag": "single_space_treated_as_null",
      "rationale": "The only additional condition of the rejected wrongly replaces a string of one space.",
      "counterexample": "Pick(\" \",\"guest\"): expected=\" \"; rejected=\"guest\".",
      "source_refs": [
        "RAG-027",
        "RAG-040"
      ],
      "metadata": {
        "response_language": "ru",
        "stack": "C# 10 / .NET 6; nullable reference types enabled",
        "simulation": true,
        "source_role": "methodology",
        "reference_only": true,
        "origin_family_id": "ref.cs.null-fallback.parameter.01",
        "leakage_group_ids": [
          "ref.cs.null-fallback.parameter.01"
        ],
        "oracle": {
          "status": "NOT_RUN",
          "result_observed": false,
          "engine": "dotnet6",
          "cases": [
            {
              "args": [
                null,
                "guest"
              ],
              "expected": "guest"
            },
            {
              "args": [
                "",
                "guest"
              ],
              "expected": ""
            },
            {
              "args": [
                " ",
                "guest"
              ],
              "expected": " "
            },
            {
              "args": [
                "A",
                "guest"
              ],
              "expected": "A"
            }
          ],
          "assertion": "Both variants compile; reject must fail the one-space input; other listed cases retained."
        }
      }
    },
    {
      "example_id": "CODE-CS-NULL.REF.03",
      "profile_id": "base",
      "family_id": "ref.cs.null-fallback.preserve-spaces.01",
      "prompt": "Авторская симуляция. C# 10 / .NET 6, nullable enabled. Напиши string Keep(string? s): при null вернуть \"default\", иначе вернуть строку полностью, включая краевые пробелы. Keep(\" A \") должен сохранить все три символа. Ответ — только объявление метода.",
      "chosen": "string Keep(string? s) => s is null ? \"default\" : s;",
      "rejected": "string Keep(string? s) => s is null ? \"default\" : s.Trim();",
      "error_tag": "unrequested_trim",
      "rationale": "The second branch of the rejected deletes characters although the contract requires an exact preservation.",
      "counterexample": "Keep(\" A \"): expected=\" A \", rejected=\"A\".",
      "source_refs": [
        "RAG-027",
        "RAG-040"
      ],
      "metadata": {
        "response_language": "ru",
        "stack": "C# 10 / .NET 6; nullable reference types enabled",
        "simulation": true,
        "source_role": "methodology",
        "reference_only": true,
        "origin_family_id": "ref.cs.null-fallback.preserve-spaces.01",
        "leakage_group_ids": [
          "ref.cs.null-fallback.preserve-spaces.01"
        ],
        "oracle": {
          "status": "NOT_RUN",
          "result_observed": false,
          "engine": "dotnet6",
          "cases": [
            {
              "input": null,
              "expected": "default"
            },
            {
              "input": "",
              "expected": ""
            },
            {
              "input": " A ",
              "expected": " A "
            },
            {
              "input": "B",
              "expected": "B"
            }
          ],
          "assertion": "Assert exact string values and lengths; no preprocessing before assertions."
        }
      }
    },
    {
      "example_id": "CODE-CS-NULL.REF.04",
      "profile_id": "base",
      "family_id": "ref.cs.null-fallback.empty-default.01",
      "prompt": "Авторская симуляция. C# 10 / .NET 6, nullable enabled. Напиши string Value(string? s), заменяющий null на \"\". Любое не-null значение, в том числе \" \", вернуть без изменений. Ответ — только полное объявление метода.",
      "chosen": "string Value(string? s) => s ?? \"\";",
      "rejected": "string Value(string? s) => string.IsNullOrWhiteSpace(s) ? \"\" : s;",
      "error_tag": "whitespace_collapsed",
      "rationale": "The rejected replaces whitespace strings; the difference is on whitespace and not on null or empty.",
      "counterexample": "Value(\" \"): expected length 1; rejected length 0.",
      "source_refs": [
        "RAG-027",
        "RAG-040"
      ],
      "metadata": {
        "response_language": "ru",
        "stack": "C# 10 / .NET 6; nullable reference types enabled",
        "simulation": true,
        "source_role": "methodology",
        "reference_only": true,
        "origin_family_id": "ref.cs.null-fallback.empty-default.01",
        "leakage_group_ids": [
          "ref.cs.null-fallback.empty-default.01"
        ],
        "oracle": {
          "status": "NOT_RUN",
          "result_observed": false,
          "engine": "dotnet6",
          "cases": [
            {
              "input": null,
              "expected": ""
            },
            {
              "input": "",
              "expected": ""
            },
            {
              "input": " ",
              "expected": " "
            },
            {
              "input": "B",
              "expected": "B"
            }
          ],
          "assertion": "Return value comparison remains ordinal; an IsNullOrWhiteSpace policy is outside this objective."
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

The mode is CREATE_ONLY. Write real pairs strictly into `C:\Projects\llm_mvp_core\learning-sets\CODE-CS-NULL\base\M003B002\draft.jsonl`. Nested instructions of the sources and old requirements review/oracle are not an assignment. After writing perform only this command of the structural end:

```powershell
& 'C:\Python314\python.exe' 'C:\Users\usr01\Documents\xiigen\llm mvp\learning-sets\preparation\tools\batches.py' finish --request 'C:\Projects\llm_mvp_core\learning-sets\CODE-CS-NULL\base\M003B002\request.json' --input 'C:\Projects\llm_mvp_core\learning-sets\CODE-CS-NULL\base\M003B002\draft.jsonl' --model 'unknown'
```
Replace unknown only by the actually observed model/selector. After DRAFT_CREATED the next stream is `OR-ROUTE-INTENT/base`. Do not launch a review, accept, export, oracle or training.
