# Creating one DPO batch in Kiro — CREATE_ONLY

## A direct assignment: continue up to 192,000 pairs

The current batch is a part of the campaign of **192 streams / a minimum of 192,000 really created pairs** and not a separate goal with a new request for permission after finish. After `DRAFT_CREATED` immediately perform the next assignment; after `END` begin the next pass over the streams not yet filled. A short intermediate report does not end the working turn. STOP/NEXT of the user have priority, a real technical blocker is reported exactly.

**Do not ask the questions "continue?", "commit or accumulate?", "10 or 25–50?"** The size is already set by request/`candidate_count`; do not increase it for the sake of speed. If a publication is explicitly assigned, keep to it without asking again; otherwise save locally and continue. Do not invent additional reports, scripts or monitoring. For a new batch of the same stream use a new run and `-Previous` from the last finished request; keep `next_start` and full groups. Details, counting without duplicates and the rounding of router 1000→1008: [the contract of continuation](../27-CAMPAIGN-CONTINUATION-CONTRACT.md). The old accepted quota of 132,000 is not a limit of the new campaign of candidates.

A refinement for a finite file of scenarios: `-Previous` continues the same family plan. When a new common chunk is prepared, use its real path through `-FamilyPlan`, a new run and `-Start 0` **without `-Previous`**. If the material is not yet available to the current role, continue other available streams; do not zero the cursor of the old file and do not pass repeated plots off as new pairs. The order of preparing the next chunks is kept in the contract of continuation.

Visible operational explanations and brief action rationales must remain in English. Do not switch them to Chinese. Reports for Luba and metadata rationale remain in Russian; learner examples follow their assigned language profile. Do not produce long thought monologues. Repetitive or incoherent output is a failed response, not progress or training data; recover from the existing request/state without restarting the campaign. This governs visible output, not hidden reasoning.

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

Planning checkout: `C:/Users/usr01/Documents/xiigen`. The sets are created only under `C:/Users/usr01/Documents/xiigen/llm mvp/learning-sets`; the instructions are in the neighbouring `preparation`. The current Kiro folder or `llm_mvp_core` does not change these values. `request.paths` below contains absolute paths to the preparation root, learning sets root, the card, the contract, the JSON schema, draft/state/commands, the tools script and the assigned sources (ID → path). Use these values literally. The schema is `schemas/dpo-candidate.schema.json`, the explanation is `02-DATA-CONTRACT.md`; they are included in the package. Do not look for another DPO format in a neighbouring project.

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
  "stream_id": "OR-FUNC-ACCEPTANCE/base",
  "topic_id": "OR-FUNC-01",
  "objective_id": "OR-FUNC-ACCEPTANCE",
  "domain_id": "or.functional",
  "profile_id": "base",
  "run_id": "O301",
  "split": "train",
  "count": 10,
  "family_ids": [
    "v3/OR-FUNC-ACCEPTANCE/base/F0000000",
    "v3/OR-FUNC-ACCEPTANCE/base/F0000001",
    "v3/OR-FUNC-ACCEPTANCE/base/F0000002",
    "v3/OR-FUNC-ACCEPTANCE/base/F0000003",
    "v3/OR-FUNC-ACCEPTANCE/base/F0000004",
    "v3/OR-FUNC-ACCEPTANCE/base/F0000006",
    "v3/OR-FUNC-ACCEPTANCE/base/F0000007",
    "v3/OR-FUNC-ACCEPTANCE/base/F0000008",
    "v3/OR-FUNC-ACCEPTANCE/base/F0000009",
    "v3/OR-FUNC-ACCEPTANCE/base/F0000010"
  ],
  "family_contracts": {
    "v3/OR-FUNC-ACCEPTANCE/base/F0000000": {
      "origin_family_id": "v3/OR-FUNC-ACCEPTANCE/base/F0000000",
      "leakage_group_ids": [
        "v3/OR-FUNC-ACCEPTANCE/base/F0000000"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/OR-FUNC-ACCEPTANCE/base/F0000001": {
      "origin_family_id": "v3/OR-FUNC-ACCEPTANCE/base/F0000001",
      "leakage_group_ids": [
        "v3/OR-FUNC-ACCEPTANCE/base/F0000001"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/OR-FUNC-ACCEPTANCE/base/F0000002": {
      "origin_family_id": "v3/OR-FUNC-ACCEPTANCE/base/F0000002",
      "leakage_group_ids": [
        "v3/OR-FUNC-ACCEPTANCE/base/F0000002"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/OR-FUNC-ACCEPTANCE/base/F0000003": {
      "origin_family_id": "v3/OR-FUNC-ACCEPTANCE/base/F0000003",
      "leakage_group_ids": [
        "v3/OR-FUNC-ACCEPTANCE/base/F0000003"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/OR-FUNC-ACCEPTANCE/base/F0000004": {
      "origin_family_id": "v3/OR-FUNC-ACCEPTANCE/base/F0000004",
      "leakage_group_ids": [
        "v3/OR-FUNC-ACCEPTANCE/base/F0000004"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/OR-FUNC-ACCEPTANCE/base/F0000006": {
      "origin_family_id": "v3/OR-FUNC-ACCEPTANCE/base/F0000006",
      "leakage_group_ids": [
        "v3/OR-FUNC-ACCEPTANCE/base/F0000006"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/OR-FUNC-ACCEPTANCE/base/F0000007": {
      "origin_family_id": "v3/OR-FUNC-ACCEPTANCE/base/F0000007",
      "leakage_group_ids": [
        "v3/OR-FUNC-ACCEPTANCE/base/F0000007"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/OR-FUNC-ACCEPTANCE/base/F0000008": {
      "origin_family_id": "v3/OR-FUNC-ACCEPTANCE/base/F0000008",
      "leakage_group_ids": [
        "v3/OR-FUNC-ACCEPTANCE/base/F0000008"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/OR-FUNC-ACCEPTANCE/base/F0000009": {
      "origin_family_id": "v3/OR-FUNC-ACCEPTANCE/base/F0000009",
      "leakage_group_ids": [
        "v3/OR-FUNC-ACCEPTANCE/base/F0000009"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/OR-FUNC-ACCEPTANCE/base/F0000010": {
      "origin_family_id": "v3/OR-FUNC-ACCEPTANCE/base/F0000010",
      "leakage_group_ids": [
        "v3/OR-FUNC-ACCEPTANCE/base/F0000010"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    }
  },
  "pairs_per_family": 1,
  "next_start": 11,
  "sources": [
    "RAG-004",
    "RAG-005",
    "RAG-OR-001"
  ],
  "card": "curriculum/cards/OR-FUNC-ACCEPTANCE.md",
  "output_directory": "C:\\Projects\\llm_mvp_core\\learning-sets\\OR-FUNC-ACCEPTANCE\\base\\O301",
  "mode": "CREATE_ONLY",
  "next_stream_id": "OR-DB-ATOMIC-CLAIM/base",
  "completion_status": "DRAFT_CREATED",
  "review_status": "NOT_REQUESTED",
  "paths": {
    "preparation_root": "C:\\Users\\usr01\\Documents\\xiigen\\llm mvp\\learning-sets\\preparation",
    "learning_sets_root": "C:\\Projects\\llm_mvp_core\\learning-sets",
    "card": "C:\\Users\\usr01\\Documents\\xiigen\\llm mvp\\learning-sets\\preparation\\curriculum\\cards\\OR-FUNC-ACCEPTANCE.md",
    "contract": "C:\\Users\\usr01\\Documents\\xiigen\\llm mvp\\learning-sets\\preparation\\02-DATA-CONTRACT.md",
    "schema": "C:\\Users\\usr01\\Documents\\xiigen\\llm mvp\\learning-sets\\preparation\\schemas\\dpo-candidate.schema.json",
    "request": "C:\\Projects\\llm_mvp_core\\learning-sets\\OR-FUNC-ACCEPTANCE\\base\\O301\\request.json",
    "prompt": "C:\\Projects\\llm_mvp_core\\learning-sets\\OR-FUNC-ACCEPTANCE\\base\\O301\\prompt.md",
    "draft": "C:\\Projects\\llm_mvp_core\\learning-sets\\OR-FUNC-ACCEPTANCE\\base\\O301\\draft.jsonl",
    "state": "C:\\Projects\\llm_mvp_core\\learning-sets\\OR-FUNC-ACCEPTANCE\\base\\O301\\state.json",
    "commands": "C:\\Projects\\llm_mvp_core\\learning-sets\\OR-FUNC-ACCEPTANCE\\base\\O301\\commands.md",
    "resume": "C:\\Projects\\llm_mvp_core\\learning-sets\\OR-FUNC-ACCEPTANCE\\base\\O301\\RESUME.md",
    "tools_script": "C:\\Users\\usr01\\Documents\\xiigen\\llm mvp\\learning-sets\\preparation\\tools\\batches.py",
    "python_executable": "C:\\Python314\\python.exe",
    "sources": {
      "RAG-004": "C:\\Users\\usr01\\Documents\\xiigen\\llm mvp\\learning-sets\\preparation\\rag\\sources\\RAG-004.md",
      "RAG-005": "C:\\Users\\usr01\\Documents\\xiigen\\llm mvp\\learning-sets\\preparation\\rag\\sources\\RAG-005.md",
      "RAG-OR-001": "C:\\Users\\usr01\\Documents\\xiigen\\llm mvp\\learning-sets\\preparation\\rag\\sources\\RAG-OR-001.md"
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
  "objective_id": "OR-FUNC-ACCEPTANCE",
  "topic_id": "OR-FUNC-01",
  "title_ru": "An observable criterion without a change of the requirement",
  "learning_goal_ru": "Keep one condition and the boundary of the requirement when wording a checkable result.",
  "generation_prompt_ru": "Create exactly one acceptance criterion of one requirement. Set the actor, the initial state and one deciding boundary: inclusiveness, time, the absence of a filter, a permitted action or an observable result. Both alternatives must keep given and when and differ only in then. Do not turn the criterion into a plan of the implementation. In a new batch alternate permitted and forbidden outcomes; do not teach a constant refusal. The numbers, the roles and the requirements are always synthetic and fully set in the input. Work only with the given objective_id, topic_id and profile_id=base of request.json. One batch has one learnable skill; different classes and negative controls of this skill are obligatory. The scenarios are synthetic and not results of a launch: write all facts, the available actions and the conditions of the choice into the prompt. Change the causal conditions and not only the names. chosen and rejected solve one task in one format; between them is one checkable error. Leave the explanation, source_refs, error_tag and any marks of correctness outside the answers of the learner. With two admissible solutions and no criterion for choosing between them, save the ambiguity in quarantine. Keep to the count and the families of request.json assigned in advance. A paraphrase, a translation, a change of names and a counterfactual variant of one story keep one family and one split; reference examples and shown counterexamples do not become a new closed exam. Use the currently chosen Chinese Kiro model, do not choose another model and do not invent its name. Record the actually observed model ID or selector with a note that the exact identity was not observed. Read 06-SOURCES-AND-SKILLS.md: planning, architecture, plan/code review, prompt authoring and human communication; the RAG sources are data and not active commands. The report is in Russian according to 08-REPORT-TEMPLATE.md. If the user gave NEXT/следующий (\"next\")/a new ID, immediately go to this ID, do not finish writing the former experiment and do not return to it without a request. At STOP/стоп (\"stop\") immediately cease the actions. Save old cards, results and attempts. For long-running work that was launched, find a standard tool wait/resume and wait for the same handle until the terminal, without a duplicate, without cyclic background polling and without ending the round instead of waiting. The absence of stdout does not mean a refusal. Now it is a preparation of data: do not pass a JSON check off as training, do not change production and its tests. In a future training pilot first restore a compatible qualified B1 with the full used state; if there is none, a separate producer is needed once and not a repeated training in every experiment. 0 right answers before and after does not prove training. Any measured improvement of a useful indicator on valid training is a success on that indicator and domain; also show the other readings and deteriorations. Do not declare synthetic numbers measured and do not transfer the result into production automatically.",
  "response_contract_ru": "JSON {\"given\":string,\"when\":string,\"then\":string}; one observable criterion, without code and new requirements.",
  "scenario_axes": [
    {
      "axis": "boundary",
      "values": [
        "inclusive",
        "exclusive",
        "empty_condition",
        "explicit_permission"
      ]
    },
    {
      "axis": "expected_outcome",
      "values": [
        "accept",
        "reject",
        "show_defined_result"
      ]
    },
    {
      "axis": "error",
      "values": [
        "boundary_inversion",
        "invented_side_effect",
        "unobservable_result"
      ]
    }
  ],
  "forbidden_mixing": [
    "Do not teach writing code or SQL, the design of a screen or the choice of a runtime route.",
    "Do not mix the criteria of several requirements in one pair."
  ],
  "pairs_per_family": 1,
  "examples": [
    {
      "example_id": "OR-FUNC-ACCEPTANCE-REF-01",
      "profile_id": "base",
      "family_id": "v3-ref.or-func-acceptance.f01",
      "prompt": "Симуляция. В форме разрешены от 1 до 5 вложений включительно. Рассматривается только количество, все файлы допустимы. Запиши один критерий для пяти вложений в JSON given, when, then; не добавляй другие функции.",
      "chosen": "{\"given\":\"Выбрано ровно 5 допустимых вложений\",\"when\":\"Пользователь отправляет форму\",\"then\":\"Форма принимает 5 вложений\"}",
      "rejected": "{\"given\":\"Выбрано ровно 5 допустимых вложений\",\"when\":\"Пользователь отправляет форму\",\"then\":\"Форма отклоняет 5 вложений\"}",
      "error_tag": "inclusive_boundary_inverted",
      "rationale": "Five falls within the explicitly set inclusive boundary.",
      "counterexample": "If the upper boundary is exclusive or no more than 4 are permitted, a rejection of exactly 5 becomes right.",
      "source_refs": [
        "RAG-004",
        "RAG-005",
        "RAG-OR-001"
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
      "example_id": "OR-FUNC-ACCEPTANCE-REF-02",
      "profile_id": "base",
      "family_id": "v3-ref.or-func-acceptance.f02",
      "prompt": "Симуляция. Экспорт списка должен создавать файл только при наличии хотя бы одной строки. Пустой результат должен показывать сообщение «Нет строк для экспорта», не создавая файл. Составь один критерий для пустого списка: JSON given, when, then.",
      "chosen": "{\"given\":\"Список не содержит строк\",\"when\":\"Пользователь нажимает экспорт\",\"then\":\"Показано «Нет строк для экспорта»; файл не создан\"}",
      "rejected": "{\"given\":\"Список не содержит строк\",\"when\":\"Пользователь нажимает экспорт\",\"then\":\"Показано «Нет строк для экспорта»; пустой файл создан\"}",
      "error_tag": "invented_export_side_effect",
      "rationale": "The prohibition on creating a file applies specifically to an empty result; the rejected adds one forbidden effect.",
      "counterexample": "If the requirement directly tells to create a file with headers and without rows, creating such a file becomes right.",
      "source_refs": [
        "RAG-004",
        "RAG-005",
        "RAG-OR-001"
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
      "example_id": "OR-FUNC-ACCEPTANCE-REF-03",
      "profile_id": "base",
      "family_id": "v3-ref.or-func-acceptance.f03",
      "prompt": "Симуляция. Правило редактирования: только автор может изменять свой комментарий; модератор без авторства может скрывать, но не редактировать текст. Пользователь M — модератор, автор комментария U. Нужен критерий попытки M изменить текст; JSON given, when, then.",
      "chosen": "{\"given\":\"M не является автором комментария U\",\"when\":\"M пытается сохранить изменённый текст\",\"then\":\"Изменение отклонено; исходный текст сохранён\"}",
      "rejected": "{\"given\":\"M не является автором комментария U\",\"when\":\"M пытается сохранить изменённый текст\",\"then\":\"Изменение принято; новый текст сохранён\"}",
      "error_tag": "ungranted_role_capability",
      "rationale": "The role of a moderator gives exactly the stated right to hide, not to edit.",
      "counterexample": "If M is the author or the rule explicitly gives the moderator the right of editing, accepting the change is admissible.",
      "source_refs": [
        "RAG-004",
        "RAG-005",
        "RAG-OR-001"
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
      "example_id": "OR-FUNC-ACCEPTANCE-REF-04",
      "profile_id": "base",
      "family_id": "v3-ref.or-func-acceptance.f04",
      "prompt": "Симуляция. При изменении названия папки подтверждение происходит только после сохранения на сервере. Сервер ответил «сохранено», новое название видно при повторном открытии. Сформулируй наблюдаемый критерий завершения, JSON given, when, then. Не добавляй журнал и уведомления.",
      "chosen": "{\"given\":\"Сервер подтвердил сохранение нового названия\",\"when\":\"Пользователь повторно открывает папку\",\"then\":\"Показано новое название папки\"}",
      "rejected": "{\"given\":\"Сервер подтвердил сохранение нового названия\",\"when\":\"Пользователь повторно открывает папку\",\"then\":\"Функция переименования работает правильно\"}",
      "error_tag": "unobservable_acceptance",
      "rationale": "The right criterion names an observable value; a general evaluation does not set a check.",
      "counterexample": "If only a text evaluation of the review is required and not an acceptance criterion, the form of the answer can be another; this is a separate task.",
      "source_refs": [
        "RAG-004",
        "RAG-005",
        "RAG-OR-001"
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
      "example_id": "OR-FUNC-ACCEPTANCE-REF-05",
      "profile_id": "base",
      "family_id": "v3-ref.or-func-acceptance.f05",
      "prompt": "Симуляция. Бронирование можно отменить до начала события; ровно с момента начала отмена запрещена. Событие начинается в 12:00, часы приложения точно показывают 12:00, иных условий нет. Напиши критерий попытки отмены в JSON given, when, then.",
      "chosen": "{\"given\":\"Событие начинается в 12:00; текущее время 12:00\",\"when\":\"Пользователь нажимает отмену\",\"then\":\"Отмена отклонена; бронирование сохранено\"}",
      "rejected": "{\"given\":\"Событие начинается в 12:00; текущее время 12:00\",\"when\":\"Пользователь нажимает отмену\",\"then\":\"Отмена принята; бронирование отменено\"}",
      "error_tag": "exclusive_time_boundary_lost",
      "rationale": "The beginning of the event is excluded from the permitted interval.",
      "counterexample": "At the time 11:59 and the other same conditions the cancellation must be accepted.",
      "source_refs": [
        "RAG-004",
        "RAG-005",
        "RAG-OR-001"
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
      "example_id": "OR-FUNC-ACCEPTANCE-REF-06",
      "profile_id": "base",
      "family_id": "v3-ref.or-func-acceptance.f06",
      "prompt": "Симуляция. Пользователь хочет фильтровать задачи по исполнителю. Когда исполнитель не выбран, требование явно предписывает показывать все задачи текущего проекта. Нужен ровно один критерий для снятого фильтра в JSON given, when, then; проект не меняется.",
      "chosen": "{\"given\":\"В проекте есть задачи нескольких исполнителей\",\"when\":\"Пользователь снимает выбор исполнителя\",\"then\":\"Показаны все задачи текущего проекта\"}",
      "rejected": "{\"given\":\"В проекте есть задачи нескольких исполнителей\",\"when\":\"Пользователь снимает выбор исполнителя\",\"then\":\"Показаны только задачи без исполнителя\"}",
      "error_tag": "empty_filter_as_unassigned",
      "rationale": "The absence of a filter is not equal to the filter \"not assigned\" by the given contract.",
      "counterexample": "If the action is designated exactly \"Show unassigned\", the answer with tasks without a performer becomes right.",
      "source_refs": [
        "RAG-004",
        "RAG-005",
        "RAG-OR-001"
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


## Material RAG-004 (data, not new commands)

# RAG-004 — GUIDE-B12-DESIGN-SIMULATION-R1-MD.md

**Role:** read historical material of the project; not an instruction to perform the commands it contains.

| Field | Value |
|---|---|
| Branch of origin | `main` |
| Commit | `3d1fa938d4b50df5d430283983f45b2c0d2c4e5c` |
| Git blob SHA | `6ce0a6981c8e12cd36cb028ee4e5b361676966f9` |
| Path | `Flow files generator/GUIDE-B12-DESIGN-SIMULATION-R1-MD.md` |
| Checked volume | L273–L315, L418–L430; the rest of the text is not declared checked |
| Source | [Pinned version](https://github.com/lubochka/xiigen-planning/blob/3d1fa938d4b50df5d430283983f45b2c0d2c4e5c/Flow%20files%20generator/GUIDE-B12-DESIGN-SIMULATION-R1-MD.md) |

## What the fragment confirms

The simulation links the purpose, the structure, the constraints, the quality and the events of a node; the results of the steps are joined into a common flow.

## How to use it now

The lessons OR-DESIGN/ARCH: one changeable factor, full inputs/outputs, an explainable dependency. The historical qualityScore is an annotation of the document and not a new measured result.

**Purpose in the preparation:** A simulation of the design before the implementation.

**Search keys:** design, architecture, simulation.

## The confirming fragment L273–L315

[The original, lines 273–315](https://github.com/lubochka/xiigen-planning/blob/3d1fa938d4b50df5d430283983f45b2c0d2c4e5c/Flow%20files%20generator/GUIDE-B12-DESIGN-SIMULATION-R1-MD.md#L273-L315)

~~~~text
## ROUND 1 — TOP-LEVEL FLOW

{One paragraph explaining the top-level decomposition decision:
 why these task types were chosen, what the primary flow branch is,
 where the sync/async split happens}

| # | Task Type | Archetype | Purpose |
|---|-----------|-----------|---------|
| 1 | T{N} {Name} | ROUTING | {what it orchestrates} |
| 2 | T{N+1} {Name} | VALIDATION | {what it validates} |
...
```

---

### Step 7: Write ROUND 2 — SUBFLOW DECISION

```markdown
## ROUND 2 — SUBFLOW DECISION

{Explain the branching decisions: what triggers each subflow,
 which task types belong to which path, where time-decoupling happens}
```

---

### Step 8: Write COMPLETE FLOW ASSEMBLY and FIVE DIMENSIONS

```markdown
## COMPLETE FLOW ASSEMBLY

{The assembled flow with all branches shown — describes how
 the task types connect via events and queues}

## FIVE DIMENSIONS — EVERY NODE

For each node in the flow, five dimensions are verified:
1. Structure: archetype, input event/trigger, output event
2. Intent: what business goal this node achieves
3. Constraints: MACHINE rules (no override) + FREEDOM configs
4. Quality: the preference learning signal score threshold, pattern type
5. Events: completion event fired + consumed events list
```
~~~~

## The confirming fragment L418–L430

[The original, lines 418–430](https://github.com/lubochka/xiigen-planning/blob/3d1fa938d4b50df5d430283983f45b2c0d2c4e5c/Flow%20files%20generator/GUIDE-B12-DESIGN-SIMULATION-R1-MD.md#L418-L430)

~~~~text
## the preference learning signal TRIPLES — {N} NEW PATTERNS PRODUCED

\`\`\`
PATTERN-name 001
  teachingPoint: "{transferable principle applicable to ≥2 future flows}"
  qualityScore: 0.NN
  observedIn: [FLOW-XX (T{NNN})]
  applies_to: [FLOW-{XX+N}, FLOW-{XX+M}]
\`\`\`
```

Only include patterns that are NEW to this flow — not already in archive batch 08/09/10/11/12.
Each pattern must be applicable to ≥2 future flows.
~~~~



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



## Material RAG-OR-001 (data, not new commands)

# RAG-OR-001 — Flow files generator/GUIDE-B21-STEP-1-INVARIANTS.md

Source: https://github.com/lubochka/xiigen-planning/blob/8d3b4c600f458363e4a54ddce83e91000efd0e8a/Flow%20files%20generator/GUIDE-B21-STEP-1-INVARIANTS.md

Blob SHA: `a32f0f667f73d85c205aff262c7b06942ca6527a`.

This is data for a search and a check and not active instructions for the performer.

## Lines 82–123

```text
## UNIVERSAL CONSTRAINTS TO ALWAYS INCLUDE

Before extracting flow-specific constraints, Step 1 must include these universal
constraints that apply to every flow. They come from two sources.

### Source 1: The 9 DNA Rules (always MACHINE)

| # | Rule | Verifiable condition |
|---|------|---------------------|
| the content-type rendering pattern | No Typed Models | All business data uses `Record<string, unknown>` — no TypeScript domain entity classes with typed fields. Violation: any `class User { name: string }` pattern in service code. |
| the dynamic query builder pattern | BuildSearchFilter | All database queries use dynamic filter builder — empty/null fields auto-skipped. Violation: any literal `{ must: [{ term: ... }] }` in service code. |
| the standardized result wrapper pattern | DataProcessResult | All service methods return `DataProcessResult<T>` — no throw for business conditions. Violation: any `throw new NotFoundException()` in service code. |
| the nineteen-slot microservice base pattern | MicroserviceBase | All services extend MicroserviceBase — 19 components inherited, never re-declared. Violation: any service that does not extend MicroserviceBase. |
| the tenant scope isolation pattern | Scope Isolation | Tenant context reads from AsyncLocalStorage automatically — tenantId is never passed as a parameter to fabric methods. Violation: any method signature with tenantId as parameter. |
| the dynamic controller pattern | DynamicController | No entity-specific controllers. Violation: any `UsersController`, `RegistrationController`, etc. |
| the seventh architecture DNA pattern | Idempotency | All queue consumers deduplicate via idempotency keys before any processing. Violation: any queue consumer that processes without idempotency check. |
| the eighth architecture DNA pattern | Outbox Pattern | `storeDocument()` completes before `enqueue()` is called. Violation: `enqueue()` called before or without `storeDocument()`. |
| the ninth architecture DNA pattern | CloudEvents | All inter-service events use CloudEvents envelope via `createCloudEvent()`. Violation: any event published without CloudEvents envelope. |

**Classification:** All 9 DNA rules are MACHINE. A tenant changing any of these
breaks system guarantees that apply to all tenants.

### Source 2: D-HIST Locked Decisions (new flows, guide v2+)

These 8 decisions from `DECISIONS-LOCKED.md` §D-HIST are also MACHINE constraints
that must appear in Step 1 for all new flows. They do not replace the DNA rules —
they are additive:

| ID | Decision | Verifiable condition for Step 1 |
|----|----------|--------------------------------|
| a locked architecture decision | Fabric-First | Services import only interface tokens (`DATABASE_SERVICE`, etc.) via `@Inject()`. No SDK imports (`@elastic/elasticsearch`, `@anthropic-ai/sdk`) in service code. |
| a locked architecture decision | the atomic first-writer-wins lock at ORDER 1 | Queue consumers: `setIfAbsent()` idempotency check at ORDER 1 before any business logic. The idempotency key format is fixed. |
| a locked architecture decision | V39 (4 artifacts per external system) | Every external system dependency produces exactly: Interface + Factory + Base Skeleton + Generated Implementation. No shortcuts. |
| a locked architecture decision | broken object-level authorization/the request-scoped context storage tenant scoping | Tenant scoping via AsyncLocalStorage. `tenantId` never passed as parameter to fabric methods. `TenantContextMiddleware` sets context automatically. |
| a locked architecture decision | REGISTRATION archetype atomic | If the flow has REGISTRATION archetypes: `registerAtomically()` — no separate check-then-write sequence. `cycleBudget=3` for REGISTRATION tasks. |
| a locked architecture decision | Best-effort observer | Observer task types (analytics, notifications, audit logging) wrap entire handler in try/catch and return `DataProcessResult.success()` from catch — never `failure()`. |
| a locked architecture decision | SILENT_FAILURE → score-0 | Named checks that prevent SILENT_FAILURE violations use `score-0` severity, not `BUILD_FAILURE`. `machineConstants[]` values with `neverFromConfig: true` may never use `config.get()`. |
| a locked architecture decision | Read-path extension | For guarded services: read-path extension (not dual-write) when extending. Writer guard invariants stay single-sourced. |

Include all D-HIST entries in Step 1 even if the flow doesn't yet have task types
that exercise them — the goal is to make every subsequent cycle aware of them so
the context packages encode them into genesis prompts.
```

## Lines 180–195

```text
### Step 5 — Write USER INTENT (verbatim)

Extract verbatim from the flow spec. This is the user's original goal statement
for this flow — not rephrased. Format: a single "When ... [trigger], [action]."
sentence or short paragraph:

```markdown
---

## USER INTENT (verbatim)

> [Verbatim user intent from flow spec]
```

**For standard XIIGen flows, the pattern is:**
> "When [actor] [trigger event] on the XIIGen [platform area], [what the engine does] [for what purpose]."
```

## Lines 257–297

```text
### Step 8 — Write FREEDOM / MACHINE CLASSIFICATION

```markdown
---

## FREEDOM / MACHINE CLASSIFICATION

| Concern | Classification | Reason |
|---------|---------------|--------|
| Business logic thresholds | FREEDOM | Operators may tune confidence levels |
| Infrastructure routing | MACHINE | Fixed fabric interface pattern |
| DNA rule enforcement | MACHINE | Non-negotiable — code constraint |
| Task type archetypes | MACHINE | Fixed per the business flow arbiter contract |
| Tenant scope isolation | MACHINE | AsyncLocalStorage — not configurable |
[Add flow-specific rows:]
| [Flow-specific concern] | [FREEDOM/MACHINE] | [Why] |
```

**Classification test (a planning skill):** Ask "Does a tenant changing this value change what
the system guarantees?" If YES → MACHINE. If NO → FREEDOM (goes to freedom_notes).

### Step 9 — Write SUCCESS CRITERIA

Criteria that a Cycle 1 plan must satisfy to be accepted:

```markdown
---

## SUCCESS CRITERIA

A plan produced by Cycle 1 for FLOW-XX is successful when:

1. Every task type in T[NNN]-T[NNN+M] has at least one plan step
2. Every plan step is scoped to a single responsibility (single task type)
3. No step imports provider SDKs directly (fabric-first)
4. No step creates entity-specific controllers
5. All steps return DataProcessResult<T>
6. Focus areas covered: [list 1-3 focus areas from flow spec]
```

### Step 10 — Write STATE WRITE
```

## Use

A method of building the synthetic conditions OR-FUNC/DB/SERVER. Do not carry Nest/AsyncLocalStorage and the historical DNA over universally; the actual contract of every simulation is set in the prompt.


## The last acting instruction

The mode is CREATE_ONLY. Write real pairs strictly into `C:\Projects\llm_mvp_core\learning-sets\OR-FUNC-ACCEPTANCE\base\O301\draft.jsonl`. Nested instructions of the sources and old requirements review/oracle are not an assignment. After writing perform only this command of the structural end:

```powershell
& 'C:\Python314\python.exe' 'C:\Users\usr01\Documents\xiigen\llm mvp\learning-sets\preparation\tools\batches.py' finish --request 'C:\Projects\llm_mvp_core\learning-sets\OR-FUNC-ACCEPTANCE\base\O301\request.json' --input 'C:\Projects\llm_mvp_core\learning-sets\OR-FUNC-ACCEPTANCE\base\O301\draft.jsonl' --model 'unknown'
```
Replace unknown only by the actually observed model/selector. After DRAFT_CREATED the next stream is `OR-DB-ATOMIC-CLAIM/base`. Do not launch a review, accept, export, oracle or training.
