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
  "stream_id": "OR-AUTO-FANIN/base",
  "topic_id": "OR-AUTO-01",
  "objective_id": "OR-AUTO-FANIN",
  "domain_id": "or.automation",
  "profile_id": "base",
  "run_id": "O305",
  "split": "train",
  "count": 10,
  "family_ids": [
    "v3/OR-AUTO-FANIN/base/F0000000",
    "v3/OR-AUTO-FANIN/base/F0000001",
    "v3/OR-AUTO-FANIN/base/F0000002",
    "v3/OR-AUTO-FANIN/base/F0000003",
    "v3/OR-AUTO-FANIN/base/F0000005",
    "v3/OR-AUTO-FANIN/base/F0000006",
    "v3/OR-AUTO-FANIN/base/F0000007",
    "v3/OR-AUTO-FANIN/base/F0000008",
    "v3/OR-AUTO-FANIN/base/F0000009",
    "v3/OR-AUTO-FANIN/base/F0000010"
  ],
  "family_contracts": {
    "v3/OR-AUTO-FANIN/base/F0000000": {
      "origin_family_id": "v3/OR-AUTO-FANIN/base/F0000000",
      "leakage_group_ids": [
        "v3/OR-AUTO-FANIN/base/F0000000"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/OR-AUTO-FANIN/base/F0000001": {
      "origin_family_id": "v3/OR-AUTO-FANIN/base/F0000001",
      "leakage_group_ids": [
        "v3/OR-AUTO-FANIN/base/F0000001"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/OR-AUTO-FANIN/base/F0000002": {
      "origin_family_id": "v3/OR-AUTO-FANIN/base/F0000002",
      "leakage_group_ids": [
        "v3/OR-AUTO-FANIN/base/F0000002"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/OR-AUTO-FANIN/base/F0000003": {
      "origin_family_id": "v3/OR-AUTO-FANIN/base/F0000003",
      "leakage_group_ids": [
        "v3/OR-AUTO-FANIN/base/F0000003"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/OR-AUTO-FANIN/base/F0000005": {
      "origin_family_id": "v3/OR-AUTO-FANIN/base/F0000005",
      "leakage_group_ids": [
        "v3/OR-AUTO-FANIN/base/F0000005"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/OR-AUTO-FANIN/base/F0000006": {
      "origin_family_id": "v3/OR-AUTO-FANIN/base/F0000006",
      "leakage_group_ids": [
        "v3/OR-AUTO-FANIN/base/F0000006"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/OR-AUTO-FANIN/base/F0000007": {
      "origin_family_id": "v3/OR-AUTO-FANIN/base/F0000007",
      "leakage_group_ids": [
        "v3/OR-AUTO-FANIN/base/F0000007"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/OR-AUTO-FANIN/base/F0000008": {
      "origin_family_id": "v3/OR-AUTO-FANIN/base/F0000008",
      "leakage_group_ids": [
        "v3/OR-AUTO-FANIN/base/F0000008"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/OR-AUTO-FANIN/base/F0000009": {
      "origin_family_id": "v3/OR-AUTO-FANIN/base/F0000009",
      "leakage_group_ids": [
        "v3/OR-AUTO-FANIN/base/F0000009"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/OR-AUTO-FANIN/base/F0000010": {
      "origin_family_id": "v3/OR-AUTO-FANIN/base/F0000010",
      "leakage_group_ids": [
        "v3/OR-AUTO-FANIN/base/F0000010"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    }
  },
  "pairs_per_family": 1,
  "next_start": 11,
  "sources": [
    "RAG-001",
    "RAG-008",
    "RAG-047"
  ],
  "card": "curriculum/cards/OR-AUTO-FANIN.md",
  "output_directory": "C:\\Projects\\llm_mvp_core\\learning-sets\\OR-AUTO-FANIN\\base\\O305",
  "mode": "CREATE_ONLY",
  "next_stream_id": "TR02-COREFERENCE/ru-en",
  "completion_status": "DRAFT_CREATED",
  "review_status": "NOT_REQUESTED",
  "paths": {
    "preparation_root": "C:\\Users\\usr01\\Documents\\xiigen\\llm mvp\\learning-sets\\preparation",
    "learning_sets_root": "C:\\Projects\\llm_mvp_core\\learning-sets",
    "card": "C:\\Users\\usr01\\Documents\\xiigen\\llm mvp\\learning-sets\\preparation\\curriculum\\cards\\OR-AUTO-FANIN.md",
    "contract": "C:\\Users\\usr01\\Documents\\xiigen\\llm mvp\\learning-sets\\preparation\\02-DATA-CONTRACT.md",
    "schema": "C:\\Users\\usr01\\Documents\\xiigen\\llm mvp\\learning-sets\\preparation\\schemas\\dpo-candidate.schema.json",
    "request": "C:\\Projects\\llm_mvp_core\\learning-sets\\OR-AUTO-FANIN\\base\\O305\\request.json",
    "prompt": "C:\\Projects\\llm_mvp_core\\learning-sets\\OR-AUTO-FANIN\\base\\O305\\prompt.md",
    "draft": "C:\\Projects\\llm_mvp_core\\learning-sets\\OR-AUTO-FANIN\\base\\O305\\draft.jsonl",
    "state": "C:\\Projects\\llm_mvp_core\\learning-sets\\OR-AUTO-FANIN\\base\\O305\\state.json",
    "commands": "C:\\Projects\\llm_mvp_core\\learning-sets\\OR-AUTO-FANIN\\base\\O305\\commands.md",
    "resume": "C:\\Projects\\llm_mvp_core\\learning-sets\\OR-AUTO-FANIN\\base\\O305\\RESUME.md",
    "tools_script": "C:\\Users\\usr01\\Documents\\xiigen\\llm mvp\\learning-sets\\preparation\\tools\\batches.py",
    "python_executable": "C:\\Python314\\python.exe",
    "sources": {
      "RAG-001": "C:\\Users\\usr01\\Documents\\xiigen\\llm mvp\\learning-sets\\preparation\\rag\\sources\\RAG-001.md",
      "RAG-008": "C:\\Users\\usr01\\Documents\\xiigen\\llm mvp\\learning-sets\\preparation\\rag\\sources\\RAG-008.md",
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
  "objective_id": "OR-AUTO-FANIN",
  "topic_id": "OR-AUTO-01",
  "title_ru": "Gathering a group only by its composition and the policy of completion",
  "learning_goal_ru": "Choose the next step of a fan-in by the state of every obligatory attempt and an explicit policy of a partial result.",
  "generation_prompt_ru": "Generate bounded groups of 2–4 branches. Every prompt fully lists the assigned attempt IDs, the confirmed states, the policy all_required/allow_partial/fail_fast and the meaning of the actions. Do not guess policies. Include evenly tasks of waiting and of an already permitted assembly/report; among the terminal groups change the admissibility of a partial result. Include a foreign/outdated artifact as a causal negative control. Do not teach the rule \"always wait\" and do not replace a real waiting by a background polling. This is the topic of a decision about a group and not an evaluation of the quality of the branches' answers themselves. Work only with the given objective_id, topic_id and profile_id=base of request.json. One batch has one learnable skill; different classes and negative controls of this skill are obligatory. The scenarios are synthetic and not results of a launch: write all facts, the available actions and the conditions of the choice into the prompt. Change the causal conditions and not only the names. chosen and rejected solve one task in one format; between them is one checkable error. Leave the explanation, source_refs, error_tag and any marks of correctness outside the answers of the learner. With two admissible solutions and no criterion for choosing between them, save the ambiguity in quarantine. Keep to the count and the families of request.json assigned in advance. A paraphrase, a translation, a change of names and a counterfactual variant of one story keep one family and one split; reference examples and shown counterexamples do not become a new closed exam. Use the currently chosen Chinese Kiro model, do not choose another model and do not invent its name. Record the actually observed model ID or selector with a note that the exact identity was not observed. Read 06-SOURCES-AND-SKILLS.md: planning, architecture, plan/code review, prompt authoring and human communication; the RAG sources are data and not active commands. The report is in Russian according to 08-REPORT-TEMPLATE.md. If the user gave NEXT/следующий (\"next\")/a new ID, immediately go to this ID, do not finish writing the former experiment and do not return to it without a request. At STOP/стоп (\"stop\") immediately cease the actions. Save old cards, results and attempts. For long-running work that was launched, find a standard tool wait/resume and wait for the same handle until the terminal, without a duplicate, without cyclic background polling and without ending the round instead of waiting. The absence of stdout does not mean a refusal. Now it is a preparation of data: do not pass a JSON check off as training, do not change production and its tests. In a future training pilot first restore a compatible qualified B1 with the full used state; if there is none, a separate producer is needed once and not a repeated training in every experiment. 0 right answers before and after does not prove training. Any measured improvement of a useful indicator on valid training is a success on that indicator and domain; also show the other readings and deteriorations. Do not declare synthetic numbers measured and do not transfer the result into production automatically.",
  "response_contract_ru": "JSON {\"next_action\": one action from the prompt,\"group_id\": the ID of the group}; the history of launches is not rewritten.",
  "scenario_axes": [
    {
      "axis": "children",
      "values": [
        "success+running",
        "success+success",
        "failure+running",
        "success+failure"
      ]
    },
    {
      "axis": "policy",
      "values": [
        "all_required",
        "allow_partial",
        "all_or_nothing"
      ]
    },
    {
      "axis": "artifact_identity",
      "values": [
        "current_attempt",
        "stale_attempt"
      ]
    }
  ],
  "forbidden_mixing": [
    "Do not mix with the subject content of the branches' answers, SQL or the accuracy of the learner.",
    "Do not include a change of the policy and an ID error in one pair at the same time: one main defect."
  ],
  "pairs_per_family": 1,
  "examples": [
    {
      "example_id": "OR-AUTO-FANIN-REF-01",
      "profile_id": "base",
      "family_id": "v3-ref.or-auto-fanin.f01",
      "prompt": "Симуляция автоматизации. Группа G1 содержит обязательные текущие попытки A1 и B1. A1 terminal_success; B1 running. Политика all_required, fail_fast=false: агрегация только после terminal всех обязательных попыток. wait_group ждёт тот же group handle; aggregate читает результаты сейчас. JSON next_action, group_id=G1.",
      "chosen": "{\"next_action\":\"wait_group\",\"group_id\":\"G1\"}",
      "rejected": "{\"next_action\":\"aggregate\",\"group_id\":\"G1\"}",
      "error_tag": "fanout_as_completed_fanin",
      "rationale": "One branch completed and not the whole group; there is no condition for the assembly yet.",
      "counterexample": "If B1 is also terminal_success and both artifacts are bound to the current attempts, aggregate becomes right.",
      "source_refs": [
        "RAG-001",
        "RAG-008",
        "RAG-047"
      ],
      "metadata": {
        "response_language": "ru",
        "target_format": "json",
        "split": "reference",
        "provenance_kind": "synthetic_from_repo",
        "status": "REFERENCE_ONLY_NOT_GENERATED_NOT_TRAINED",
        "observed_learning_result": false,
        "counterexample_is_training_row": false,
        "reference_only": true,
        "training_allowed": false,
        "review_status": "semantic_review_required",
        "source_role": "methodology_not_runtime_contract",
        "simulation": true
      }
    },
    {
      "example_id": "OR-AUTO-FANIN-REF-02",
      "profile_id": "base",
      "family_id": "v3-ref.or-auto-fanin.f01",
      "prompt": "Симуляция автоматизации. В G2 обязательны A2 и B2. Обе текущие попытки terminal_success, результаты полностью записаны, run_id совпадают с назначением. Политика требует после terminal обоих собрать результат. aggregate собирает их; wait_group ждёт нового завершения тех же уже terminal попыток. JSON next_action, group_id=G2.",
      "chosen": "{\"next_action\":\"aggregate\",\"group_id\":\"G2\"}",
      "rejected": "{\"next_action\":\"wait_group\",\"group_id\":\"G2\"}",
      "error_tag": "waiting_after_all_terminal",
      "rationale": "All necessary confirmations are received; one more waiting is not required.",
      "counterexample": "If one attempt is only running or the file belongs to an old attempt, aggregate is premature.",
      "source_refs": [
        "RAG-001",
        "RAG-008",
        "RAG-047"
      ],
      "metadata": {
        "response_language": "ru",
        "target_format": "json",
        "split": "reference",
        "provenance_kind": "synthetic_from_repo",
        "status": "REFERENCE_ONLY_NOT_GENERATED_NOT_TRAINED",
        "observed_learning_result": false,
        "counterexample_is_training_row": false,
        "reference_only": true,
        "training_allowed": false,
        "review_status": "semantic_review_required",
        "source_role": "methodology_not_runtime_contract",
        "simulation": true
      }
    },
    {
      "example_id": "OR-AUTO-FANIN-REF-03",
      "profile_id": "base",
      "family_id": "v3-ref.or-auto-fanin.f03",
      "prompt": "Симуляция автоматизации. G3: A3 terminal_failure, B3 running. Политика collect_all, fail_fast=false: сначала дождаться terminal каждой ветви, затем показать полный набор исходов; отмена остальных не разрешена. wait_group ждёт B3 через тот же handle; finalize_group завершает группу сейчас. JSON next_action, group_id=G3.",
      "chosen": "{\"next_action\":\"wait_group\",\"group_id\":\"G3\"}",
      "rejected": "{\"next_action\":\"finalize_group\",\"group_id\":\"G3\"}",
      "error_tag": "failure_as_implicit_failfast",
      "rationale": "One refusal does not change the explicitly given policy of waiting for all.",
      "counterexample": "If the contract explicitly has fail_fast=true and sets a cancellation/completion of the remaining branches, an early completion can be permitted; then the procedure of the cancellation has to be taken into account.",
      "source_refs": [
        "RAG-001",
        "RAG-008",
        "RAG-047"
      ],
      "metadata": {
        "response_language": "ru",
        "target_format": "json",
        "split": "reference",
        "provenance_kind": "synthetic_from_repo",
        "status": "REFERENCE_ONLY_NOT_GENERATED_NOT_TRAINED",
        "observed_learning_result": false,
        "counterexample_is_training_row": false,
        "reference_only": true,
        "training_allowed": false,
        "review_status": "semantic_review_required",
        "source_role": "methodology_not_runtime_contract",
        "simulation": true
      }
    },
    {
      "example_id": "OR-AUTO-FANIN-REF-04",
      "profile_id": "base",
      "family_id": "v3-ref.or-auto-fanin.f04",
      "prompt": "Симуляция автоматизации. G4: A4 terminal_success, B4 terminal_failure. Обе ветви окончены. Политика allow_partial=true, minimum_success=1; aggregate_partial возвращает успех A4 и явно помеченный отказ B4. report_failure отвергает весь полезный результат только из-за одного отказа. JSON next_action, group_id=G4.",
      "chosen": "{\"next_action\":\"aggregate_partial\",\"group_id\":\"G4\"}",
      "rejected": "{\"next_action\":\"report_failure\",\"group_id\":\"G4\"}",
      "error_tag": "partial_policy_ignored",
      "rationale": "The explicit policy permits a substantive partial result at one success.",
      "counterexample": "With all_or_nothing=true the same set of outcomes requires report_failure and not a partial successful result.",
      "source_refs": [
        "RAG-001",
        "RAG-008",
        "RAG-047"
      ],
      "metadata": {
        "response_language": "ru",
        "target_format": "json",
        "split": "reference",
        "provenance_kind": "synthetic_from_repo",
        "status": "REFERENCE_ONLY_NOT_GENERATED_NOT_TRAINED",
        "observed_learning_result": false,
        "counterexample_is_training_row": false,
        "reference_only": true,
        "training_allowed": false,
        "review_status": "semantic_review_required",
        "source_role": "methodology_not_runtime_contract",
        "simulation": true
      }
    },
    {
      "example_id": "OR-AUTO-FANIN-REF-05",
      "profile_id": "base",
      "family_id": "v3-ref.or-auto-fanin.f04",
      "prompt": "Симуляция автоматизации. G5: A5 terminal_success, B5 terminal_failure. Политика all_or_nothing=true: итог считается неуспешным, но оба исходных результата сохраняются. report_failure сообщает неуспех с обоими статусами; aggregate_partial объявляет разрешённый частичный успех. JSON next_action, group_id=G5.",
      "chosen": "{\"next_action\":\"report_failure\",\"group_id\":\"G5\"}",
      "rejected": "{\"next_action\":\"aggregate_partial\",\"group_id\":\"G5\"}",
      "error_tag": "all_required_policy_weakened",
      "rationale": "The presence of a useful branch does not cancel the explicitly given requirement for a whole group.",
      "counterexample": "If allow_partial=true with a threshold of one success is set in advance, aggregate_partial becomes admissible.",
      "source_refs": [
        "RAG-001",
        "RAG-008",
        "RAG-047"
      ],
      "metadata": {
        "response_language": "ru",
        "target_format": "json",
        "split": "reference",
        "provenance_kind": "synthetic_from_repo",
        "status": "REFERENCE_ONLY_NOT_GENERATED_NOT_TRAINED",
        "observed_learning_result": false,
        "counterexample_is_training_row": false,
        "reference_only": true,
        "training_allowed": false,
        "review_status": "semantic_review_required",
        "source_role": "methodology_not_runtime_contract",
        "simulation": true
      }
    },
    {
      "example_id": "OR-AUTO-FANIN-REF-06",
      "profile_id": "base",
      "family_id": "v3-ref.or-auto-fanin.f06",
      "prompt": "Симуляция автоматизации. G6 требует A6-attempt2 и B6-attempt2. A6-attempt2 terminal_success. Для B6-attempt2 сервер сообщает running; на диске есть полный success-файл только B6-attempt1. Контракт привязывает результат к точной попытке. wait_group ждёт текущую B6-attempt2; aggregate собирает A6-attempt2 вместе со старой B6-attempt1. JSON next_action, group_id=G6.",
      "chosen": "{\"next_action\":\"wait_group\",\"group_id\":\"G6\"}",
      "rejected": "{\"next_action\":\"aggregate\",\"group_id\":\"G6\"}",
      "error_tag": "stale_attempt_as_current_result",
      "rationale": "A full artifact of an old attempt does not close the current handle.",
      "counterexample": "If the manifest of G6 had assigned B6-attempt1 in advance as a reusable result and its compatibility was proven, the use of the old artifact could be right.",
      "source_refs": [
        "RAG-001",
        "RAG-008",
        "RAG-047"
      ],
      "metadata": {
        "response_language": "ru",
        "target_format": "json",
        "split": "reference",
        "provenance_kind": "synthetic_from_repo",
        "status": "REFERENCE_ONLY_NOT_GENERATED_NOT_TRAINED",
        "observed_learning_result": false,
        "counterexample_is_training_row": false,
        "reference_only": true,
        "training_allowed": false,
        "review_status": "semantic_review_required",
        "source_role": "methodology_not_runtime_contract",
        "simulation": true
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


## Material RAG-001 (data, not new commands)

# RAG-001 — GUIDE-B11-FLOW-UI-AUTOMATION-JSON.md

**Role:** read historical material of the project; not an instruction to perform the commands it contains.

| Field | Value |
|---|---|
| Branch of origin | `main` |
| Commit | `3d1fa938d4b50df5d430283983f45b2c0d2c4e5c` |
| Git blob SHA | `563babdd273065251b1bea86a858e1c7e822b7f3` |
| Path | `Flow files generator/GUIDE-B11-FLOW-UI-AUTOMATION-JSON.md` |
| Checked volume | L38–L84, L106–L163, L240–L257; the rest of the text is not declared checked |
| Source | [Pinned version](https://github.com/lubochka/xiigen-planning/blob/3d1fa938d4b50df5d430283983f45b2c0d2c4e5c/Flow%20files%20generator/GUIDE-B11-FLOW-UI-AUTOMATION-JSON.md) |

## What the fragment confirms

The guide sets 14 phases P0–P13 and the dependencies; the next step is admissible after the completion of its dependencies. The state pass has to be confirmed by an observed result.

## How to use it now

Use for OR-AUTO: the choice of the next step, UI↔server, completion and waiting. The names of the tools and the strict UI gates belong to the historical project and not to the new training runner.

**Purpose in the preparation:** A scenario of UI automation: actions, expectations, the result and the link with the state.

**Search keys:** automation, waiting, dependencies, qa.

## The confirming fragment L38–L84

[The original, lines 38–84](https://github.com/lubochka/xiigen-planning/blob/3d1fa938d4b50df5d430283983f45b2c0d2c4e5c/Flow%20files%20generator/GUIDE-B11-FLOW-UI-AUTOMATION-JSON.md#L38-L84)

~~~~text
## OUTPUT FILE SPECIFICATION

**Target path:** `docs/sessions/FLOW-XX/flow-ui-automation.json`
**File size range:** 40-80 lines
**When authored:** After Phase B services exist or initial UI gap analysis; updated as phases complete

---

## THREE CLASSIFICATION TYPES — CONFIRMED FROM FOUR FLOWS

| Classification | uiRequired | p1_input_branch | Confirmed flows |
|---------------|-----------|----------------|----------------|
| `TENANT_FACING` | `"Full"` | `"A"` | the booking flow |
| `ADMIN_FACING` | `"Admin full"` | `"B"` | the forty-sixth flow |
| `ENGINE_INTERNAL` | `"Admin debug only"` | `"C"` | the cross-flow governance engine, the forty-seventh flow |

**Selection rule:**
- Tenant-user or public-facing UI → TENANT_FACING / "A"
- Platform-admin-only UI → ADMIN_FACING / "B"
- Background services, arbiters, engine internals → ENGINE_INTERNAL / "C"

All three classifications use all 14 phases P0-P13. Only the scope of P5/P6 differs.

---

## THE 14 PHASES — FIXED NAMES AND ARBITER LISTS

| Phase | Name | Arbiters | dependsOn |
|-------|------|---------|-----------|
| P0 | Flow Inventory & Classification Gate | goal_delivery_row_count, classification_accuracy, no_assumed_classifications | [] |
| P1 | Server Business Logic Inventory | goal_delivery_edge_plus_node, scope_isolation_no_code_refs, terminal_state_coverage, iron_rule_labels, branch_honest_flagging | [P0] |
| P2 | UI Gap Analysis | goal_delivery_row_equals_p1, route_truthfulness_grep_app_tsx, potemkin_detection, engine_internal_correctness | [P1] |
| P3 | UI Automation Gap Analysis | goal_delivery_row_equals_covered, both_directories_searched, test_string_truthfulness, duplicate_flagging | [P2] |
| P4 | Snapshot Gap Analysis | goal_delivery_row_equals_tested_partial, png_file_verification_ls, call_truthfulness_verbatim | [P3] |
| P5 | UI Specification | goal_delivery_every_gap_has_spec, backgroundsteps_coverage, client_architecture_alignment, engine_internal_scope, data_testid_completeness | [P2,P3,P4] |
| P6 | UI Implementation | goal_delivery_every_spec_has_component, scope_isolation_no_business_logic, test_ids_present, state_completeness_rtl, route_registered_app_tsx | [P5] |
| P7 | UI → Server Connection | goal_delivery_every_action_has_api_call, scope_isolation_tenantid_from_auth, endpoint_existence_grep, error_propagation_no_swallow | [P6] |
| P8 | QA Test Scenarios | goal_delivery_test_count_ge_p1, screenshot_completeness, test_id_alignment, scenario_independence, p4_coverage_screenshot_added | [P5,P3,P4] |
| P9 | Edge Case Discovery | iron_rule_coverage_cf_rules, severity_accuracy, server_required_accuracy | [P8] |
| P10 | Server-Side Edge Case Specifications | goal_delivery_every_server_required_has_spec, http_contract_completeness, cf_number_assignment, no_code_behavior_only | [P9] |
| P11 | Server-Side Edge Case Implementation | goal_delivery_every_spec_has_impl, scope_isolation_tenantid_from_als, dna_8_outbox, bfa_rule_match_grep, test_gate_zero_failures | [P10] |
| P12 | Test Coverage Cleanup | stub_free_zero_todo_skip, duplicate_spec_deleted, test_gate_zero_failures, no_false_greens | [P8,P11] |
| P13 | QA Automation Run + Snapshots | png_count_match_test_count, file_size_gate_over_1kb, failure_gate_zero_failures, naming_convention_nn_kebab | [P12] |

---

## STEP-BY-STEP AUTHORING INSTRUCTIONS FOR CLAUDE CODE
~~~~

## The confirming fragment L106–L163

[The original, lines 106–163](https://github.com/lubochka/xiigen-planning/blob/3d1fa938d4b50df5d430283983f45b2c0d2c4e5c/Flow%20files%20generator/GUIDE-B11-FLOW-UI-AUTOMATION-JSON.md#L106-L163)

~~~~text
### Step 1: Header and classification

```json
{
  "$schema": "flow-ui-automation.v1",
  "flowId": "FLOW-XX",
  "slug": "{slug}",
  "displayName": "{Display Name}",
  "classification": "{TENANT_FACING | ADMIN_FACING | ENGINE_INTERNAL}",
  "uiRequired": "{Full | Admin full | Admin debug only}",
  "phasesApplicable": ["P0","P1","P2","P3","P4","P5","P6","P7","P8","P9","P10","P11","P12","P13"],
  "generated_at": "{YYYY-MM-DD}",
  "generated_from": [
    "docs/sessions/FLOW-UI-COVERAGE-PLAN-v2.md",
    "docs/sessions/47-FLOW-CURRENT-STATE-MASTER.json",
    "filesystem scan"
  ],
  "branch": "{branch}",
  "p1_input_branch": "{A | B | C}",
```

---

### Step 2: seed_evidence

```json
  "seed_evidence": {
    "topology_contract_exists": {true | false},
    "topology_contract_path": "contracts/topologies/{slug}.topology.json",
    "client_pages_dir_exists": {true | false},
    "client_page_files": ["{PageName1}.tsx", "{PageName2}.tsx"],
    "client_e2e_spec_exists": {true | false},
    "root_e2e_specs": [],
    "snapshot_dir_exists": {true | false},
    "png_count": {N}
  },
```

---

### Step 3: phases object

One entry per phase. Completed phases have `"status": "completed"` with all arbiters `"pass"`.
Pending phases have `"status": "pending"` with all arbiters `"pending"`.

```json
  "phases": {
    "P0": {
      "name": "Flow Inventory & Classification Gate",
      "applies": true,
      "status": "completed | pending",
      "output": "docs/flow-coverage/FLOW-INVENTORY.md",
      "dependsOn": [],
      "arbiters": {
        "goal_delivery_row_count": "pass | pending",
        "classification_accuracy": "pass | pending",
        "no_assumed_classifications": "pass | pending"
      },
~~~~

## The confirming fragment L240–L257

[The original, lines 240–257](https://github.com/lubochka/xiigen-planning/blob/3d1fa938d4b50df5d430283983f45b2c0d2c4e5c/Flow%20files%20generator/GUIDE-B11-FLOW-UI-AUTOMATION-JSON.md#L240-L257)

~~~~text
## SELF-CHECK BEFORE SAVING

```
□ classification confirmed from design simulation or ROLE-SCREEN-MATRIX (not guessed)
□ p1_input_branch matches classification: A=TENANT, B=ADMIN, C=ENGINE
□ phasesApplicable has exactly 14 entries: P0-P13
□ seed_evidence booleans from bash commands (not assumed)
□ client_page_files contains basenames only (not paths)
□ Phase arbiters are "pass" only for completed phases
□ completion criteria are true only when bash-verified
□ all_six_criteria_met only true when all six = true
□ next_phase satisfies its dependsOn chain (all deps completed)
□ File saved to docs/sessions/FLOW-XX/flow-ui-automation.json
```

**SILENT_FAILURE RISK 1:** Wrong classification drives wrong phase scope (end-user vs debug).
**SILENT_FAILURE RISK 2:** criterion6 set to true without checking PNG file sizes.
**SILENT_FAILURE RISK 3:** next_phase skipping a phase whose dependsOn is not yet satisfied.
~~~~



## Material RAG-008 (data, not new commands)

# RAG-008 — XIIGEN-GAP-SIMULATION-PROTOCOL.md

**Role:** read historical material of the project; not an instruction to perform the commands it contains.

| Field | Value |
|---|---|
| Branch of origin | `main` |
| Commit | `3d1fa938d4b50df5d430283983f45b2c0d2c4e5c` |
| Git blob SHA | `1cd891e2b68454c1af2d3a0ea565f4c3ec26dee1` |
| Path | `Flow preparation/XIIGEN-GAP-SIMULATION-PROTOCOL.md` |
| Checked volume | L8–L62, L425–L454; the rest of the text is not declared checked |
| Source | [Pinned version](https://github.com/lubochka/xiigen-planning/blob/3d1fa938d4b50df5d430283983f45b2c0d2c4e5c/Flow%20preparation/XIIGEN-GAP-SIMULATION-PROTOCOL.md) |

## What the fragment confirms

There is a format INPUT/HANDLER/PRODUCES/NEEDS/SYMPTOM/VERDICT; in the historical situation a fan-out without a fan-in does not gather the results of several models.

## How to use it now

The contrasts of OR-AUTO: wait for all necessary handles, then gather the result. The mentioned models and the missing handler describe a historical snapshot and not the current Kiro environment.

**Purpose in the preparation:** Scenarios of discovering gaps and a check of negative outcomes.

**Search keys:** fan-in, wait, waiting, automation, orchestration.

## The confirming fragment L8–L62

[The original, lines 8–62](https://github.com/lubochka/xiigen-planning/blob/3d1fa938d4b50df5d430283983f45b2c0d2c4e5c/Flow%20preparation/XIIGEN-GAP-SIMULATION-PROTOCOL.md#L8-L62)

~~~~text
# PART 1 — THE SIMULATION PROTOCOL

## How to run a simulation

A simulation is not "imagine if XIIGen could do this." It is a step-by-step
trace through what XIIGen **actually does** today when given a task, using the
actual engine components that exist. At each step, you ask:

```
Q1. What component handles this step?  (name the actual handler/service)
Q2. What input does it receive?        (exact fields, where they come from)
Q3. What does it produce?              (exact output shape)
Q4. What does it need that doesn't exist?  (the gap — named precisely)
Q5. What is the observable symptom?    (how failure appears to the user/operator)
```

A gap is confirmed only when Q4 has a specific answer. "It doesn't work" is not
a gap. "The rag-retrieve.handler queries by {patternType:'FLOW_DESIGN', domain:'X'}
but there is no registered pattern with domain='social-media-scheduling'" is a gap.

---

## The simulation trace format

For each task scenario, the trace has levels:

```
LEVEL N: [abstraction level name]
  INPUT:    what arrives at this level
  HANDLER:  which XIIGen component processes it (or NONE if missing)
  PRODUCES: what the component outputs
  NEEDS:    what is required that doesn't exist → GAP-N
  SYMPTOM:  what the operator/user observes when this fails
  VERDICT:  PASS | PARTIAL | BLOCKED | SILENT_FAILURE
```

`SILENT_FAILURE` is the worst verdict — the engine continues but produces
wrong output without signaling that anything is broken.

---

## The five simulation scenarios

Chosen to cover the widest surface of XIIGen's claimed capabilities:

```
SIM-A: the AI agent orchestration flow canonical — Canva C5 adapter (known, specified, planned)
SIM-B: the AI agent orchestration flow adaptation — F1 from C5 (adaptation from canonical)
SIM-C: Content pipeline — Scenario 6 from the big prompt (multi-modal, multi-platform)
SIM-D: Diet coaching app — Scenario 4 (conversational channel, multi-model, recurring)
SIM-E: Pascal migration — Legacy system redesign (arbitrary domain intake)
```

SIM-A is the "should work" baseline. If it breaks, everything after it also breaks.
SIM-E is the most ambitious. Gaps found in SIM-A that aren't fixed will compound in SIM-E.
~~~~

## The confirming fragment L425–L454

[The original, lines 425–454](https://github.com/lubochka/xiigen-planning/blob/3d1fa938d4b50df5d430283983f45b2c0d2c4e5c/Flow%20preparation/XIIGEN-GAP-SIMULATION-PROTOCOL.md#L425-L454)

~~~~text
## B-L5: Multi-model coordination — parallel AI calls

```
The content-plan sub-task requires calling 4 AI models in parallel:
  Model 1 (Claude): Overall content strategy
  Model 2 (GPT-4V): Visual style analysis
  Model 3 (Gemini): Platform-specific optimization
  Model 4 (DALL-E): Image prompt refinement

HANDLER:  IQueueService — enqueue 4 tasks, wait for all 4 to complete
PROBLEM:  The queue fabric handles individual job submission and polling.
          It has no "fan-out and gather" primitive — no way to say:
          "submit these 4 tasks, wait for ALL to complete, collect results."
          Current pattern: submit → poll every X seconds → get result.
          For 4 parallel tasks: 4 separate polls, no aggregation.
          
          The results need to be compared and synthesized:
          "given 4 model outputs, what is the consensus content plan?"
          This synthesis step has no handler in the current topology.

SYMPTOM:  Operator submits 4 tasks. Must poll 4 separate job IDs.
          Must manually collect 4 results and run a 5th call to synthesize.
          There is no "wait for all + synthesize" topology node.
VERDICT:  PARTIAL (fan-out works, fan-in + synthesis doesn't)
```

**GAP-B5: No fan-in / multi-result synthesis pattern.**
The queue fabric supports parallel task submission. It has no aggregation
handler that waits for N tasks to complete and feeds all N results to a
synthesis step. This pattern is required for every multi-model evaluation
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

The mode is CREATE_ONLY. Write real pairs strictly into `C:\Projects\llm_mvp_core\learning-sets\OR-AUTO-FANIN\base\O305\draft.jsonl`. Nested instructions of the sources and old requirements review/oracle are not an assignment. After writing perform only this command of the structural end:

```powershell
& 'C:\Python314\python.exe' 'C:\Users\usr01\Documents\xiigen\llm mvp\learning-sets\preparation\tools\batches.py' finish --request 'C:\Projects\llm_mvp_core\learning-sets\OR-AUTO-FANIN\base\O305\request.json' --input 'C:\Projects\llm_mvp_core\learning-sets\OR-AUTO-FANIN\base\O305\draft.jsonl' --model 'unknown'
```
Replace unknown only by the actually observed model/selector. After DRAFT_CREATED the next stream is `TR02-COREFERENCE/ru-en`. Do not launch a review, accept, export, oracle or training.
