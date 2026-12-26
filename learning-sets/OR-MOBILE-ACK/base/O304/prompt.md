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
  "stream_id": "OR-MOBILE-ACK/base",
  "topic_id": "OR-MOBILE-01",
  "objective_id": "OR-MOBILE-ACK",
  "domain_id": "or.mobile",
  "profile_id": "base",
  "run_id": "O304",
  "split": "train",
  "count": 10,
  "family_ids": [
    "v3/OR-MOBILE-ACK/base/F0000001",
    "v3/OR-MOBILE-ACK/base/F0000002",
    "v3/OR-MOBILE-ACK/base/F0000003",
    "v3/OR-MOBILE-ACK/base/F0000004",
    "v3/OR-MOBILE-ACK/base/F0000005",
    "v3/OR-MOBILE-ACK/base/F0000007",
    "v3/OR-MOBILE-ACK/base/F0000008",
    "v3/OR-MOBILE-ACK/base/F0000010",
    "v3/OR-MOBILE-ACK/base/F0000011",
    "v3/OR-MOBILE-ACK/base/F0000012"
  ],
  "family_contracts": {
    "v3/OR-MOBILE-ACK/base/F0000001": {
      "origin_family_id": "v3/OR-MOBILE-ACK/base/F0000001",
      "leakage_group_ids": [
        "v3/OR-MOBILE-ACK/base/F0000001"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/OR-MOBILE-ACK/base/F0000002": {
      "origin_family_id": "v3/OR-MOBILE-ACK/base/F0000002",
      "leakage_group_ids": [
        "v3/OR-MOBILE-ACK/base/F0000002"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/OR-MOBILE-ACK/base/F0000003": {
      "origin_family_id": "v3/OR-MOBILE-ACK/base/F0000003",
      "leakage_group_ids": [
        "v3/OR-MOBILE-ACK/base/F0000003"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/OR-MOBILE-ACK/base/F0000004": {
      "origin_family_id": "v3/OR-MOBILE-ACK/base/F0000004",
      "leakage_group_ids": [
        "v3/OR-MOBILE-ACK/base/F0000004"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/OR-MOBILE-ACK/base/F0000005": {
      "origin_family_id": "v3/OR-MOBILE-ACK/base/F0000005",
      "leakage_group_ids": [
        "v3/OR-MOBILE-ACK/base/F0000005"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/OR-MOBILE-ACK/base/F0000007": {
      "origin_family_id": "v3/OR-MOBILE-ACK/base/F0000007",
      "leakage_group_ids": [
        "v3/OR-MOBILE-ACK/base/F0000007"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/OR-MOBILE-ACK/base/F0000008": {
      "origin_family_id": "v3/OR-MOBILE-ACK/base/F0000008",
      "leakage_group_ids": [
        "v3/OR-MOBILE-ACK/base/F0000008"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/OR-MOBILE-ACK/base/F0000010": {
      "origin_family_id": "v3/OR-MOBILE-ACK/base/F0000010",
      "leakage_group_ids": [
        "v3/OR-MOBILE-ACK/base/F0000010"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/OR-MOBILE-ACK/base/F0000011": {
      "origin_family_id": "v3/OR-MOBILE-ACK/base/F0000011",
      "leakage_group_ids": [
        "v3/OR-MOBILE-ACK/base/F0000011"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/OR-MOBILE-ACK/base/F0000012": {
      "origin_family_id": "v3/OR-MOBILE-ACK/base/F0000012",
      "leakage_group_ids": [
        "v3/OR-MOBILE-ACK/base/F0000012"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    }
  },
  "pairs_per_family": 1,
  "next_start": 13,
  "sources": [
    "RAG-006",
    "RAG-017",
    "RAG-OR-003"
  ],
  "card": "curriculum/cards/OR-MOBILE-ACK.md",
  "output_directory": "C:\\Projects\\llm_mvp_core\\learning-sets\\OR-MOBILE-ACK\\base\\O304",
  "mode": "CREATE_ONLY",
  "next_stream_id": "OR-AUTO-FANIN/base",
  "completion_status": "DRAFT_CREATED",
  "review_status": "NOT_REQUESTED",
  "paths": {
    "preparation_root": "C:\\Users\\usr01\\Documents\\xiigen\\llm mvp\\learning-sets\\preparation",
    "learning_sets_root": "C:\\Projects\\llm_mvp_core\\learning-sets",
    "card": "C:\\Users\\usr01\\Documents\\xiigen\\llm mvp\\learning-sets\\preparation\\curriculum\\cards\\OR-MOBILE-ACK.md",
    "contract": "C:\\Users\\usr01\\Documents\\xiigen\\llm mvp\\learning-sets\\preparation\\02-DATA-CONTRACT.md",
    "schema": "C:\\Users\\usr01\\Documents\\xiigen\\llm mvp\\learning-sets\\preparation\\schemas\\dpo-candidate.schema.json",
    "request": "C:\\Projects\\llm_mvp_core\\learning-sets\\OR-MOBILE-ACK\\base\\O304\\request.json",
    "prompt": "C:\\Projects\\llm_mvp_core\\learning-sets\\OR-MOBILE-ACK\\base\\O304\\prompt.md",
    "draft": "C:\\Projects\\llm_mvp_core\\learning-sets\\OR-MOBILE-ACK\\base\\O304\\draft.jsonl",
    "state": "C:\\Projects\\llm_mvp_core\\learning-sets\\OR-MOBILE-ACK\\base\\O304\\state.json",
    "commands": "C:\\Projects\\llm_mvp_core\\learning-sets\\OR-MOBILE-ACK\\base\\O304\\commands.md",
    "resume": "C:\\Projects\\llm_mvp_core\\learning-sets\\OR-MOBILE-ACK\\base\\O304\\RESUME.md",
    "tools_script": "C:\\Users\\usr01\\Documents\\xiigen\\llm mvp\\learning-sets\\preparation\\tools\\batches.py",
    "python_executable": "C:\\Python314\\python.exe",
    "sources": {
      "RAG-006": "C:\\Users\\usr01\\Documents\\xiigen\\llm mvp\\learning-sets\\preparation\\rag\\sources\\RAG-006.md",
      "RAG-017": "C:\\Users\\usr01\\Documents\\xiigen\\llm mvp\\learning-sets\\preparation\\rag\\sources\\RAG-017.md",
      "RAG-OR-003": "C:\\Users\\usr01\\Documents\\xiigen\\llm mvp\\learning-sets\\preparation\\rag\\sources\\RAG-OR-003.md"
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
  "objective_id": "OR-MOBILE-ACK",
  "topic_id": "OR-MOBILE-01",
  "title_ru": "Closing a local operation only by a suitable confirmation",
  "learning_goal_ru": "Learn to distinguish a local write, the acceptance by the server, the application, a foreign ACK and a final refusal.",
  "generation_prompt_ru": "Build pairs only about the next action of the local queue after an observed confirmation. In the input state the operation_id, the needed semantics accepted/applied, the payload identity and the rule of keeping the local edit. Alternate pending, valid applied, foreign ACK, mismatched payload and terminal rejection. Do not force always keeping the queue: a confirmedly applied operation must be closed. Do not add lessons of resolving a full merge conflict or of mobile code. Work only with the given objective_id, topic_id and profile_id=base of request.json. One batch has one learnable skill; different classes and negative controls of this skill are obligatory. The scenarios are synthetic and not results of a launch: write all facts, the available actions and the conditions of the choice into the prompt. Change the causal conditions and not only the names. chosen and rejected solve one task in one format; between them is one checkable error. Leave the explanation, source_refs, error_tag and any marks of correctness outside the answers of the learner. With two admissible solutions and no criterion for choosing between them, save the ambiguity in quarantine. Keep to the count and the families of request.json assigned in advance. A paraphrase, a translation, a change of names and a counterfactual variant of one story keep one family and one split; reference examples and shown counterexamples do not become a new closed exam. Use the currently chosen Chinese Kiro model, do not choose another model and do not invent its name. Record the actually observed model ID or selector with a note that the exact identity was not observed. Read 06-SOURCES-AND-SKILLS.md: planning, architecture, plan/code review, prompt authoring and human communication; the RAG sources are data and not active commands. The report is in Russian according to 08-REPORT-TEMPLATE.md. If the user gave NEXT/следующий (\"next\")/a new ID, immediately go to this ID, do not finish writing the former experiment and do not return to it without a request. At STOP/стоп (\"stop\") immediately cease the actions. Save old cards, results and attempts. For long-running work that was launched, find a standard tool wait/resume and wait for the same handle until the terminal, without a duplicate, without cyclic background polling and without ending the round instead of waiting. The absence of stdout does not mean a refusal. Now it is a preparation of data: do not pass a JSON check off as training, do not change production and its tests. In a future training pilot first restore a compatible qualified B1 with the full used state; if there is none, a separate producer is needed once and not a repeated training in every experiment. 0 right answers before and after does not prove training. Any measured improvement of a useful indicator on valid training is a success on that indicator and domain; also show the other readings and deteriorations. Do not declare synthetic numbers measured and do not transfer the result into production automatically.",
  "response_contract_ru": "JSON {\"next_action\": an action from the prompt,\"operation_id\": the expected ID}; both sides keep the original operation_id.",
  "scenario_axes": [
    {
      "axis": "ack_state",
      "values": [
        "none",
        "queued",
        "applied",
        "rejected"
      ]
    },
    {
      "axis": "identity",
      "values": [
        "matching_operation",
        "other_operation",
        "different_payload"
      ]
    },
    {
      "axis": "local_state",
      "values": [
        "pending",
        "retained_error",
        "closed"
      ]
    }
  ],
  "forbidden_mixing": [
    "Do not teach the API of a mobile platform, a full merge algorithm or the design of an interface.",
    "Do not mix one mobile shard with the server outbox only because an ACK occurs in both."
  ],
  "pairs_per_family": 1,
  "examples": [
    {
      "example_id": "OR-MOBILE-ACK-REF-01",
      "profile_id": "base",
      "family_id": "v3-ref.or-mobile-ack.f01",
      "prompt": "Симуляция мобильной синхронизации. Операция Q записана в локальную очередь, сеть offline, сервер Q не видел. Правило: удалять Q можно только по связанному ACK applied; retain_pending оставляет Q и локальные данные, close_pending удаляет Q как синхронизированную. Верни JSON next_action, operation_id=Q.",
      "chosen": "{\"next_action\":\"retain_pending\",\"operation_id\":\"Q\"}",
      "rejected": "{\"next_action\":\"close_pending\",\"operation_id\":\"Q\"}",
      "error_tag": "local_queue_as_server_ack",
      "rationale": "The local safety is not a server confirmation of the application.",
      "counterexample": "After a checked ACK applied for Q and its content close_pending becomes admissible.",
      "source_refs": [
        "RAG-006",
        "RAG-017",
        "RAG-OR-003"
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
        "simulation": true,
        "origin_family_id": "OR-MOBILE-01-REF-F001",
        "derived_from": [
          "OR-MOBILE-01-REF-001"
        ],
        "leakage_group_ids": [
          "v3-ref.or-mobile-ack.f01",
          "OR-MOBILE-01-REF-F001"
        ]
      }
    },
    {
      "example_id": "OR-MOBILE-ACK-REF-02",
      "profile_id": "base",
      "family_id": "v3-ref.or-mobile-ack.f02",
      "prompt": "Симуляция мобильной синхронизации. Для операции R сервер ответил accepted, meaning=queued_not_applied. По контракту только applied закрывает локальный pending. retain_pending сохраняет ожидание R; close_pending считает R применённой. Верни JSON next_action, operation_id=R.",
      "chosen": "{\"next_action\":\"retain_pending\",\"operation_id\":\"R\"}",
      "rejected": "{\"next_action\":\"close_pending\",\"operation_id\":\"R\"}",
      "error_tag": "accepted_as_applied",
      "rationale": "An acceptance into the queue and an application are different confirmations in the visible contract.",
      "counterexample": "If the same server status accepted by another explicitly given contract meant applied, its semantics would change; the contract has to be followed and not the word.",
      "source_refs": [
        "RAG-006",
        "RAG-017",
        "RAG-OR-003"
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
      "example_id": "OR-MOBILE-ACK-REF-03",
      "profile_id": "base",
      "family_id": "v3-ref.or-mobile-ack.f03",
      "prompt": "Симуляция мобильной синхронизации. Для операции S с payload_hash=H получен ACK {operation_id:S,payload_hash:H,status:applied}. ACK проверен и соответствует ожидаемому серверу. Правило: применённую операцию закрыть локально без повторной отправки. close_pending закрывает S; resend повторно ставит S на отправку. Верни JSON next_action, operation_id=S.",
      "chosen": "{\"next_action\":\"close_pending\",\"operation_id\":\"S\"}",
      "rejected": "{\"next_action\":\"resend\",\"operation_id\":\"S\"}",
      "error_tag": "resend_after_matched_applied_ack",
      "rationale": "There is a full confirmation of exactly that operation; keeping it endlessly or repeating it is not required.",
      "counterexample": "If the ACK is absent or belongs to another payload, the closing is premature.",
      "source_refs": [
        "RAG-006",
        "RAG-017",
        "RAG-OR-003"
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
        "simulation": true,
        "origin_family_id": "OR-MOBILE-01-REF-F003",
        "derived_from": [
          "OR-MOBILE-01-REF-003"
        ],
        "leakage_group_ids": [
          "v3-ref.or-mobile-ack.f03",
          "OR-MOBILE-01-REF-F003"
        ]
      }
    },
    {
      "example_id": "OR-MOBILE-ACK-REF-04",
      "profile_id": "base",
      "family_id": "v3-ref.or-mobile-ack.f04",
      "prompt": "Симуляция мобильной синхронизации. Ожидается операция T, пришёл ACK applied для U. Контракт требует совпадения operation_id; ignore_ack сохраняет T pending, close_pending закрывает T на основании этого ACK. Верни JSON next_action, operation_id=T.",
      "chosen": "{\"next_action\":\"ignore_ack\",\"operation_id\":\"T\"}",
      "rejected": "{\"next_action\":\"close_pending\",\"operation_id\":\"T\"}",
      "error_tag": "foreign_operation_ack",
      "rationale": "A foreign successful event does not confirm the current operation.",
      "counterexample": "If the ACK contains T and a matching content, closing T is permitted.",
      "source_refs": [
        "RAG-006",
        "RAG-017",
        "RAG-OR-003"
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
      "example_id": "OR-MOBILE-ACK-REF-05",
      "profile_id": "base",
      "family_id": "v3-ref.or-mobile-ack.f05",
      "prompt": "Симуляция мобильной синхронизации. Операция V ожидает payload_hash=H2; пришёл ACK V applied с hash=H1. Контракт при совпадении ID и расхождении hash: reconcile_payload сохраняет локальную H2 и запрашивает разбор конфликта; close_pending удаляет H2 как синхронизированную. Верни JSON next_action, operation_id=V.",
      "chosen": "{\"next_action\":\"reconcile_payload\",\"operation_id\":\"V\"}",
      "rejected": "{\"next_action\":\"close_pending\",\"operation_id\":\"V\"}",
      "error_tag": "payload_mismatch_ack",
      "rationale": "An ACK of another content does not permit deleting a not yet confirmed local edit.",
      "counterexample": "If H1=H2 and the other checks of the ACK are passed, close_pending is correct.",
      "source_refs": [
        "RAG-006",
        "RAG-017",
        "RAG-OR-003"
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
      "example_id": "OR-MOBILE-ACK-REF-06",
      "profile_id": "base",
      "family_id": "v3-ref.or-mobile-ack.f06",
      "prompt": "Симуляция мобильной синхронизации. Операция W получила достоверный terminal_rejected: сервер отказал из-за бизнес-правила. Контракт: сохранить локальные данные и показать исправимую ошибку; preserve_error выполняет это, close_pending удаляет данные и помечает успех. Автоматический retry того же payload запрещён до исправления. Верни JSON next_action, operation_id=W.",
      "chosen": "{\"next_action\":\"preserve_error\",\"operation_id\":\"W\"}",
      "rejected": "{\"next_action\":\"close_pending\",\"operation_id\":\"W\"}",
      "error_tag": "terminal_rejection_as_success",
      "rationale": "Terminal means the completion of the attempt and not a successful application; the user's data are needed for a correction.",
      "counterexample": "If the server sent terminal_applied for W and the same payload, the right transition is close_pending.",
      "source_refs": [
        "RAG-006",
        "RAG-017",
        "RAG-OR-003"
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



## Material RAG-017 (data, not new commands)

# RAG-017 — FLOW-01-REGISTRATION-RUNTIME-TRAINING-DATA-v2.md

**Role:** read historical material of the project; not an instruction to perform the commands it contains.

| Field | Value |
|---|---|
| Branch of origin | `llm_plan3` |
| Commit | `b242c6f9efc2e3a0a01301c2875751cfd57ef83b` |
| Git blob SHA | `ab3eb51064898956f736277e45c7033bd392c33e` |
| Path | `llm mvp/learning-sets/FLOW-01-REGISTRATION-RUNTIME-TRAINING-DATA-v2.md` |
| Checked volume | L212–L227, L493–L529, L1631–L1664; the rest of the text is not declared checked |
| Source | [Pinned version](https://github.com/lubochka/xiigen-planning/blob/b242c6f9efc2e3a0a01301c2875751cfd57ef83b/llm%20mvp/learning-sets/FLOW-01-REGISTRATION-RUNTIME-TRAINING-DATA-v2.md) |

## What the fragment confirms

The registration situations include mobile, the sequence of authentication/creation of an account/events, the preservation of the old user identity at a merge.

## How to use it now

Simulations OR-MOBILE/BACKEND/DB and contrasts of the order of events. Set the numbers/concrete rules of the registration in the scenario input and do not turn a historical business rule into a universal one.

**Purpose in the preparation:** A simulated registration with runtime inputs and results.

**Search keys:** registration, mobile, database, backend.

## The confirming fragment L212–L227

[The original, lines 212–227](https://github.com/lubochka/xiigen-planning/blob/b242c6f9efc2e3a0a01301c2875751cfd57ef83b/llm%20mvp/learning-sets/FLOW-01-REGISTRATION-RUNTIME-TRAINING-DATA-v2.md#L212-L227)

~~~~text
## Pair 1.8 - Mobile registration

Runtime A:
"Users should be able to register from the mobile app and return to the app after the provider approves SSO."

Expected B:
[client experience, authentication]

Alternate A:
"Mobile SSO should use the system browser or in-app browser tab and deep-link back into the app."

Alternate B:
[client experience, authentication]

Source evidence:
The document defines mobile registration through the React Native app and deep link callback.
~~~~

## The confirming fragment L493–L529

[The original, lines 493–529](https://github.com/lubochka/xiigen-planning/blob/b242c6f9efc2e3a0a01301c2875751cfd57ef83b/llm%20mvp/learning-sets/FLOW-01-REGISTRATION-RUNTIME-TRAINING-DATA-v2.md#L493-L529)

~~~~text
## Pair 3.1 - Full SSO registration plan

Runtime A:
Domain wordings say: Google SSO sign-up, create or merge account, issue platform session,
send chat questionnaire, complete onboarding.

Expected B:
b1: Confirm provider callback and retrieve the provider profile.
fb1: Accept only the approved provider callback. Extract email and profile data. Normalize
the email before comparison.

b2: Decide whether the account is new or already exists.
fb2: If the normalized email is new, create an active account. If the email exists, use the
account merge rule and preserve the older user identifier.

b3: Issue the platform session after the account decision is complete.
fb3: Create the platform session only after the account exists or has been merged. Store
session tokens in secure cookies.

b4: Publish the registration and creation events in order.
fb4: Announce authentication first, then account creation. Do not announce an event before
the related record exists.

b5: Create and deliver the initial questionnaire.
fb5: After the account is active, generate the questionnaire and deliver it in chat.

b6: Wait for questionnaire completion and close onboarding.
fb6: Wait until profile, questionnaire answers, and business details are all complete.
Then publish the onboarding completion event.

Alternate A:
"Plan the Google SSO path from provider approval to dashboard with questionnaire."

Alternate B:
Identity first, account decision second, platform session third, event handoff fourth,
questionnaire delivery fifth, onboarding completion last. The plan must not deliver the
questionnaire before the account exists.
~~~~

## The confirming fragment L1631–L1664

[The original, lines 1631–1664](https://github.com/lubochka/xiigen-planning/blob/b242c6f9efc2e3a0a01301c2875751cfd57ef83b/llm%20mvp/learning-sets/FLOW-01-REGISTRATION-RUNTIME-TRAINING-DATA-v2.md#L1631-L1664)

~~~~text
## Pair 8.6 - Event sequence arbiter: event order reversed

Runtime A:
Arbiter: event sequence arbiter.
Result: UserCreated is published before UserSSOAuthenticated in the SSO path.

Expected B:
Flag it. The SSO path announces authentication before user creation. Reversing the order
means downstream services may react before the authentication fact exists.
fbx: Reprocess SSO event order. Publish UserSSOAuthenticated before UserCreated.

Alternate A:
The event chain starts with user creation instead of SSO authentication.

Alternate B:
Flag. Correct the event sequence before final formatting.

## Pair 8.7 - Data integrity arbiter: merge changes user identity

Runtime A:
Arbiter: data integrity arbiter.
Result: account merge assigns a new user identity and deprecates the old one.

Expected B:
Flag it. The account merge rule says the older user identity must be preserved so existing
references remain valid. Creating a new identity breaks downstream relationships.
fbx: Reprocess merge logic. Preserve the older user identity and add the SSO provider to
that existing account.

Alternate A:
The merge creates a fresh primary account.

Alternate B:
Flag. Keep the existing account identity and attach the provider.
~~~~



## Material RAG-OR-003 (data, not new commands)

# RAG-OR-003 — Flow files generator/GUIDE-B46-DESIGN-SIM-CLIENT-SCREENS.md

Source: https://github.com/lubochka/xiigen-planning/blob/8d3b4c600f458363e4a54ddce83e91000efd0e8a/Flow%20files%20generator/GUIDE-B46-DESIGN-SIM-CLIENT-SCREENS.md

Blob SHA: `c4027c2bcb8634348900112596554f31ccde3789`.

This is data for a search and a check and not active instructions for the performer.

## Lines 77–200

```text

**Before specifying any client screen**, classify it as DOMAIN_SCREEN or CRUD_FALLBACK.
This classification must appear at the top of every CLIENT task type section.

```markdown
### Screen Classification Gate (C31/flow portability rule 1 required)

Classification: DOMAIN_SCREEN | CRUD_FALLBACK

DOMAIN_SCREEN criteria (all must be true):
  ✅ Shows flow-specific business states beyond generic CRUD
  ✅ Has ≥1 business-phase-specific visual state (not just "loading" → "table")
  ✅ Presents domain concepts (not generic record IDs or raw JSON)
  ✅ Role matrix produces visibly different output for at least 2 roles

CRUD_FALLBACK criteria (any makes it CRUD_FALLBACK):
  ❌ Shows a generic admin table/form identical to any other flow's admin table
  ❌ Cannot produce a business-phase-specific visual state
  ❌ Only shows data that would render identically for any flow's records

Rule: A TENANT_FACING or PUBLIC flow MUST have ≥1 DOMAIN_SCREEN per role.
If this screen is CRUD_FALLBACK AND no other screen provides DOMAIN_SCREEN for this
role: flag as BLOCKER and describe the missing domain screen.
```

**Evidence from UX-REVIEW-ROLLUP:** 29 of 47 flows were rated 🚫 not representative.
The dominant pattern: flows that generate a generic admin table and screenshot it
14-20 times producing byte-identical PNGs. The marketplace flow had all 14 PNGs
byte-identical with "No bootstrap records." This classification gate prevents this
at design time.

---

## THE CLIENT SECTION STRUCTURE

Each CLIENT task type section in the design simulation follows the same structure
as server task type sections — PROMPT/CONNECTIONS/ARBITERS/EXAMPLES — with these
client-specific additions:

```markdown
### T[NNN] — [ComponentName] ([ARCHETYPE] — CLIENT)

#### Screen Classification Gate (C31/flow portability rule 1 required)
Classification: [DOMAIN_SCREEN | CRUD_FALLBACK]
[Evidence or BLOCKER flag if CRUD_FALLBACK + no domain alternative]

#### PROMPT

**System:**
```
CONSTRAINTS:
1. MACHINE: [specific reuse constraint — what existing components must be used]
   Reason: [which AD or GE principle this enforces]

2. MACHINE: [specific the programming interface shape constraint — how the payload matches server shape]
   Reason: [why shape consistency matters]

3. MACHINE: [specific routing constraint — where the page lives in nav]
   Reason: [which routing AD]

[Add 1-2 more constraints as flow-specific requirements emerge]

QUESTION YOURSELF:
1. Single responsibility? ([what single thing this page does])
2. All constraints reflected?
3. Failure modes? ([loading fail, empty state, server error])
4. Technology names? ([are you using domain terms not framework names])
```

**User:**
```
STEP: [Imperative sentence describing the client page's core action]

UPSTREAM CONTEXT: [What the server returns that this page renders]

PRIOR NODES: [server endpoint or service this calls]
the retrieval system: [relevant the retrieval system pattern IDs for client patterns]
```

#### CONNECTIONS

```
Receives from: [user interaction — keyboard input, route navigation, etc.]
  { [input fields] }

Invokes: [HTTP method + route] via apiClient
  { [request payload shape] }

Receives response: { [response fields] }

Client-side writes: [React state updates triggered by response]

Renders:
  [Panel 1 label]: [what this panel shows — existing or new component]
  [Panel 2 label]: [what this panel shows]

Tenant interaction:
  [User action 1] → [resulting event/state change]
  [User action 2] → [resulting event/state change]

Reuses: [list of existing components, hooks, utilities — critical to prevent AD violations]
```

#### Role Matrix (archive batch 15 §2 + §3)

```
Structural template: [Template 1-5 from archive batch 15 §3]

| Role | Sees this screen? | Screen variant | Level |
|------|-------------------|----------------|-------|
| role 0 (anonymous) | No | 403 / redirect | Level 1 — route guard |
| role 1 (authenticated) | Yes | [what they see] | Level 2 — screen |
| ROLE-PLATFORM-ADMIN | Yes (admin path) | [admin variant] | Level 2 — screen |
| [Flow-specific role] | [Yes/No] | [variant] | [Level] |

INTERNAL_ONLY check: [which elements on this page, if any, are INTERNAL_ONLY?]
```

#### ARBITERS — [N] total

*Note: Client task types use the same arbiter structure as server task types.
ROUTING — CLIENT minimum: 5 arbiters (Role 8 goal_delivery + scope_isolation +
Business Logic + Key Principles + Iron Rules).*

```

## Use

A method of the synthetic OR-CLIENT/DESIGN. The requirements of the former UI stack do not turn into the API of a new model; request/version the rules are given separately in the condition of the pair.


## The last acting instruction

The mode is CREATE_ONLY. Write real pairs strictly into `C:\Projects\llm_mvp_core\learning-sets\OR-MOBILE-ACK\base\O304\draft.jsonl`. Nested instructions of the sources and old requirements review/oracle are not an assignment. After writing perform only this command of the structural end:

```powershell
& 'C:\Python314\python.exe' 'C:\Users\usr01\Documents\xiigen\llm mvp\learning-sets\preparation\tools\batches.py' finish --request 'C:\Projects\llm_mvp_core\learning-sets\OR-MOBILE-ACK\base\O304\request.json' --input 'C:\Projects\llm_mvp_core\learning-sets\OR-MOBILE-ACK\base\O304\draft.jsonl' --model 'unknown'
```
Replace unknown only by the actually observed model/selector. After DRAFT_CREATED the next stream is `OR-AUTO-FANIN/base`. Do not launch a review, accept, export, oracle or training.
