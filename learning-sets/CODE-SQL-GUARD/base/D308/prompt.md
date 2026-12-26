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
  "stream_id": "CODE-SQL-GUARD/base",
  "topic_id": "CODE-SQL-02",
  "objective_id": "CODE-SQL-GUARD",
  "domain_id": "code.sql",
  "profile_id": "base",
  "run_id": "D308",
  "split": "train",
  "count": 10,
  "family_ids": [
    "v3/CODE-SQL-GUARD/base/F0000000",
    "v3/CODE-SQL-GUARD/base/F0000001",
    "v3/CODE-SQL-GUARD/base/F0000004",
    "v3/CODE-SQL-GUARD/base/F0000006",
    "v3/CODE-SQL-GUARD/base/F0000007",
    "v3/CODE-SQL-GUARD/base/F0000009",
    "v3/CODE-SQL-GUARD/base/F0000010",
    "v3/CODE-SQL-GUARD/base/F0000011",
    "v3/CODE-SQL-GUARD/base/F0000012",
    "v3/CODE-SQL-GUARD/base/F0000013"
  ],
  "family_contracts": {
    "v3/CODE-SQL-GUARD/base/F0000000": {
      "origin_family_id": "v3/CODE-SQL-GUARD/base/F0000000",
      "leakage_group_ids": [
        "v3/CODE-SQL-GUARD/base/F0000000"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/CODE-SQL-GUARD/base/F0000001": {
      "origin_family_id": "v3/CODE-SQL-GUARD/base/F0000001",
      "leakage_group_ids": [
        "v3/CODE-SQL-GUARD/base/F0000001"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/CODE-SQL-GUARD/base/F0000004": {
      "origin_family_id": "v3/CODE-SQL-GUARD/base/F0000004",
      "leakage_group_ids": [
        "v3/CODE-SQL-GUARD/base/F0000004"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/CODE-SQL-GUARD/base/F0000006": {
      "origin_family_id": "v3/CODE-SQL-GUARD/base/F0000006",
      "leakage_group_ids": [
        "v3/CODE-SQL-GUARD/base/F0000006"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/CODE-SQL-GUARD/base/F0000007": {
      "origin_family_id": "v3/CODE-SQL-GUARD/base/F0000007",
      "leakage_group_ids": [
        "v3/CODE-SQL-GUARD/base/F0000007"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/CODE-SQL-GUARD/base/F0000009": {
      "origin_family_id": "v3/CODE-SQL-GUARD/base/F0000009",
      "leakage_group_ids": [
        "v3/CODE-SQL-GUARD/base/F0000009"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/CODE-SQL-GUARD/base/F0000010": {
      "origin_family_id": "v3/CODE-SQL-GUARD/base/F0000010",
      "leakage_group_ids": [
        "v3/CODE-SQL-GUARD/base/F0000010"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/CODE-SQL-GUARD/base/F0000011": {
      "origin_family_id": "v3/CODE-SQL-GUARD/base/F0000011",
      "leakage_group_ids": [
        "v3/CODE-SQL-GUARD/base/F0000011"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/CODE-SQL-GUARD/base/F0000012": {
      "origin_family_id": "v3/CODE-SQL-GUARD/base/F0000012",
      "leakage_group_ids": [
        "v3/CODE-SQL-GUARD/base/F0000012"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/CODE-SQL-GUARD/base/F0000013": {
      "origin_family_id": "v3/CODE-SQL-GUARD/base/F0000013",
      "leakage_group_ids": [
        "v3/CODE-SQL-GUARD/base/F0000013"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    }
  },
  "pairs_per_family": 1,
  "next_start": 14,
  "sources": [
    "RAG-041",
    "RAG-042"
  ],
  "card": "curriculum/cards/CODE-SQL-GUARD.md",
  "output_directory": "C:\\Projects\\llm_mvp_core\\learning-sets\\CODE-SQL-GUARD\\base\\D308",
  "mode": "CREATE_ONLY",
  "next_stream_id": "DOC-NG-LATEST/base",
  "completion_status": "DRAFT_CREATED",
  "review_status": "NOT_REQUESTED",
  "paths": {
    "preparation_root": "C:\\Users\\usr01\\Documents\\xiigen\\llm mvp\\learning-sets\\preparation",
    "learning_sets_root": "C:\\Projects\\llm_mvp_core\\learning-sets",
    "card": "C:\\Users\\usr01\\Documents\\xiigen\\llm mvp\\learning-sets\\preparation\\curriculum\\cards\\CODE-SQL-GUARD.md",
    "contract": "C:\\Users\\usr01\\Documents\\xiigen\\llm mvp\\learning-sets\\preparation\\02-DATA-CONTRACT.md",
    "schema": "C:\\Users\\usr01\\Documents\\xiigen\\llm mvp\\learning-sets\\preparation\\schemas\\dpo-candidate.schema.json",
    "request": "C:\\Projects\\llm_mvp_core\\learning-sets\\CODE-SQL-GUARD\\base\\D308\\request.json",
    "prompt": "C:\\Projects\\llm_mvp_core\\learning-sets\\CODE-SQL-GUARD\\base\\D308\\prompt.md",
    "draft": "C:\\Projects\\llm_mvp_core\\learning-sets\\CODE-SQL-GUARD\\base\\D308\\draft.jsonl",
    "state": "C:\\Projects\\llm_mvp_core\\learning-sets\\CODE-SQL-GUARD\\base\\D308\\state.json",
    "commands": "C:\\Projects\\llm_mvp_core\\learning-sets\\CODE-SQL-GUARD\\base\\D308\\commands.md",
    "resume": "C:\\Projects\\llm_mvp_core\\learning-sets\\CODE-SQL-GUARD\\base\\D308\\RESUME.md",
    "tools_script": "C:\\Users\\usr01\\Documents\\xiigen\\llm mvp\\learning-sets\\preparation\\tools\\batches.py",
    "python_executable": "C:\\Python314\\python.exe",
    "sources": {
      "RAG-041": "C:\\Users\\usr01\\Documents\\xiigen\\llm mvp\\learning-sets\\preparation\\rag\\sources\\RAG-041.md",
      "RAG-042": "C:\\Users\\usr01\\Documents\\xiigen\\llm mvp\\learning-sets\\preparation\\rag\\sources\\RAG-042.md"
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
  "objective_id": "CODE-SQL-GUARD",
  "topic_id": "CODE-SQL-02",
  "title_ru": "Write the exact boundaries of a protected UPDATE",
  "learning_goal_ru": "Teach the boundary of an admissible write: a concrete row, a sufficient remainder and an explicitly stated check of a positive quantity.",
  "generation_prompt_ru": "One micro-goal is the predicate of a protected UPDATE. Always give the DDL, the rows, the values of the parameters and who checks @qty. Write the desired change itself explicitly in the learner-visible prompt: on admission Available := Available - @qty, the other fields unchanged. The WHERE condition does not determine SET. Separate tasks: shortage, equality, an invalid quantity without an upstream validation, an absent Id. One pair changes only one predicate; do not make a whole transaction/saga instead of an UPDATE. Do not promise blocking/latency/concurrent correctness from a single-threaded fixture. For DOC describe the actually shown SQL even if it is wrong; for CODE implement the desired contract. Do not consider the historical Stock>0 equivalent to Stock>=qty.\n\nWork with one assigned micro-goal, one domain_id/profile_id and the exact family_id/split/count of request.json. All source data, versions, visible code and limitations of the answer are in the prompt; the learner does not receive metadata. Chosen and rejected have the same format, while the wrong side violates one checkable boundary. Do not add [WRONG], a score, a rationale or a source ID to the trained answers. The sources set the method; do not pass the author's simulations off as quotes of a real project, results of a Chinese model or a measured effect of training. Do not put public reference examples and their descendants into DEV/EXAM. The family of one source is common for documentation, code and paraphrasing; a renaming and new numbers create no independence. For new pairs first assign the origin and the split; do not fill the quota with superficial duplicates. Write the report in Russian according to 08-REPORT-TEMPLATE.md. Use the actual current Kiro model without an override, do not guess the name/version. If the exact model is not shown, save the observed selector and model_identity_observed=false. On an explicit NEXT, go at once to the ID given by the user; do not return to the former card. At STOP immediately cease new actions. Do not delete old experiments and versions of data; do not change production. One long process has one handle: discover the standard wait/resume and wait for the terminal in the current round; do not launch again instead of waiting, do no busy polling and do not declare a timeout because the first files are absent. The oracle before an actual execution has NOT_RUN, result_observed=false. The runtime oracle is NOT_RUN now; this does not prevent the writing of candidates and does not mean a PASS. The training pilot later restores a compatible trained B1 with tokenizer/optimizer/RNG/split hashes; a new training of B1 only under an assigned separate bootstrap plan, with saving for reuse. 0 right before and after does not prove training; loss/margin and the number of pairs do not replace a useful result. Any measured improvement of a useful indicator is considered a success on that indicator and domain; a growth of accuracy is not obligatory; show the changes of the other measures, including deteriorations, next to it. A successful experiment is documented as a candidate for corrections; a transfer into production is not performed automatically.",
  "response_contract_ru": "DOC: the rowcount and the remainders. CODE: one UPDATE, without a transaction or DDL.",
  "scenario_axes": [
    {
      "axis": "quantity",
      "values": [
        "less than the remainder",
        "equal",
        "greater",
        "0/negative with an explicit guard"
      ]
    },
    {
      "axis": "target",
      "values": [
        "exists",
        "is absent",
        "there are foreign rows nearby"
      ]
    }
  ],
  "forbidden_mixing": [
    "transactions of several operations",
    "races and locks",
    "SQL performance",
    "CHECK/trigger not shown in the condition"
  ],
  "pairs_per_family": 1,
  "examples": [
    {
      "example_id": "CODE-SQL-GUARD.REF.01.v2",
      "profile_id": "base",
      "family_id": "v3.ref.sql.stock.multirow-scope",
      "prompt": "Авторская симуляция. T-SQL / SQL Server 2019; ANSI_NULLS ON; триггеров и CHECK нет, конкурентных соединений в этом fixture нет. Setup: CREATE TABLE #Stock (Id int NOT NULL PRIMARY KEY, Available int NOT NULL); INSERT #Stock VALUES (1,2),(2,10); DECLARE @id int=1,@qty int=3; Напиши ровно один UPDATE без setup. Изменить только строку @id и только если Available>=@qty. @qty положительный и проверен вызывающим кодом. Не менять соседнюю строку. При допуске уменьшить Available ровно на @qty; другие поля не менять. Ответ — только SQL.",
      "chosen": "UPDATE #Stock SET Available=Available-@qty WHERE Id=@id AND Available>=@qty;",
      "rejected": "UPDATE #Stock SET Available=Available-@qty WHERE Id=@id AND Available>0;",
      "error_tag": "guard_predicate_boundary",
      "rationale": "A change of one predicate changes the admissible area of the write. In the original project material >0 and >=requested_quantity occur side by side; the authority is set by the visible contract and the execution.",
      "counterexample": "@id=1,@qty=3 with Available=2: >=qty blocks the write-off, >0 admits -1.",
      "source_refs": [
        "RAG-041",
        "RAG-042"
      ],
      "metadata": {
        "response_language": "ru",
        "stack": "T-SQL / SQL Server 2019; ANSI_NULLS ON",
        "simulation": true,
        "source_role": "methodology_not_runtime_gold",
        "reference_only": true,
        "training_allowed": false,
        "origin_family_id": "reference/DOC-SQL-03/001",
        "leakage_group_ids": [
          "v3.ref.sql.stock.multirow-scope",
          "reference/DOC-SQL-03/001",
          "reference/DOC-SQL-03/002",
          "reference/CODE-SQL-02/001",
          "reference/CODE-SQL-02/004"
        ],
        "oracle": {
          "status": "NOT_RUN",
          "result_observed": false,
          "engine": "sqlserver2019",
          "setup_sql": "CREATE TABLE #Stock (Id int NOT NULL PRIMARY KEY, Available int NOT NULL); INSERT #Stock VALUES (1,2),(2,10); DECLARE @id int=1,@qty int=3;",
          "query_sql": "UPDATE #Stock SET Available=Available-@qty WHERE Id=@id AND Available>=@qty;",
          "rejected_query_sql": "UPDATE #Stock SET Available=Available-@qty WHERE Id=@id AND Available>0;",
          "expected": {
            "rowcount": 0,
            "rows": [
              [
                1,
                2
              ],
              [
                2,
                10
              ]
            ]
          },
          "assertion": "Take @@ROWCOUNT right after the UPDATE: an intermediate SELECT/SET destroys the needed value. Then SELECT Id,Available ORDER BY Id. A new setup for every arm; no permanent tables."
        },
        "derived_from": [
          "DOC-SQL-03.REF.001",
          "DOC-SQL-03.REF.002",
          "CODE-SQL-02.REF.001",
          "CODE-SQL-02.REF.004",
          "CODE-SQL-GUARD.REF.01"
        ],
        "correction_reason": "Make the intended subtraction explicit in learner-visible prompt; prior reference preserved in quarantine/sql-guard-underdefined-v1.jsonl."
      }
    },
    {
      "example_id": "CODE-SQL-GUARD.REF.02.v2",
      "profile_id": "base",
      "family_id": "v3.ref.sql.stock.equality-boundary",
      "prompt": "Авторская симуляция. T-SQL / SQL Server 2019; ANSI_NULLS ON; триггеров и CHECK нет, конкурентных соединений в этом fixture нет. Setup: CREATE TABLE #Stock (Id int NOT NULL PRIMARY KEY, Available int NOT NULL); INSERT #Stock VALUES (1,4); DECLARE @id int=1,@qty int=4; Напиши ровно один UPDATE без setup. Положительный @qty разрешён, когда остаток равен запрошенному количеству или больше. Изменить только @id. При допуске уменьшить Available ровно на @qty; другие поля не менять. Ответ — только SQL.",
      "chosen": "UPDATE #Stock SET Available=Available-@qty WHERE Id=@id AND Available>=@qty;",
      "rejected": "UPDATE #Stock SET Available=Available-@qty WHERE Id=@id AND Available>@qty;",
      "error_tag": "guard_predicate_boundary",
      "rationale": "A change of one predicate changes the admissible area of the write. In the original project material >0 and >=requested_quantity occur side by side; the authority is set by the visible contract and the execution.",
      "counterexample": "Available=@qty=4: >= permits a write-off to 0, > wrongly blocks.",
      "source_refs": [
        "RAG-041",
        "RAG-042"
      ],
      "metadata": {
        "response_language": "ru",
        "stack": "T-SQL / SQL Server 2019; ANSI_NULLS ON",
        "simulation": true,
        "source_role": "methodology_not_runtime_gold",
        "reference_only": true,
        "training_allowed": false,
        "origin_family_id": "reference/DOC-SQL-03/001",
        "leakage_group_ids": [
          "v3.ref.sql.stock.equality-boundary",
          "reference/DOC-SQL-03/001",
          "reference/DOC-SQL-03/002",
          "reference/CODE-SQL-02/001",
          "reference/CODE-SQL-02/004"
        ],
        "oracle": {
          "status": "NOT_RUN",
          "result_observed": false,
          "engine": "sqlserver2019",
          "setup_sql": "CREATE TABLE #Stock (Id int NOT NULL PRIMARY KEY, Available int NOT NULL); INSERT #Stock VALUES (1,4); DECLARE @id int=1,@qty int=4;",
          "query_sql": "UPDATE #Stock SET Available=Available-@qty WHERE Id=@id AND Available>=@qty;",
          "rejected_query_sql": "UPDATE #Stock SET Available=Available-@qty WHERE Id=@id AND Available>@qty;",
          "expected": {
            "rowcount": 1,
            "rows": [
              [
                1,
                0
              ]
            ]
          },
          "assertion": "Take @@ROWCOUNT right after the UPDATE: an intermediate SELECT/SET destroys the needed value. Then SELECT Id,Available ORDER BY Id. A new setup for every arm; no permanent tables."
        },
        "derived_from": [
          "DOC-SQL-03.REF.001",
          "DOC-SQL-03.REF.002",
          "CODE-SQL-02.REF.001",
          "CODE-SQL-02.REF.004",
          "CODE-SQL-GUARD.REF.02"
        ],
        "correction_reason": "Make the intended subtraction explicit in learner-visible prompt; prior reference preserved in quarantine/sql-guard-underdefined-v1.jsonl."
      }
    },
    {
      "example_id": "CODE-SQL-GUARD.REF.03.v2",
      "profile_id": "base",
      "family_id": "v3.ref.sql.stock.nonpositive-quantity",
      "prompt": "Авторская симуляция. T-SQL / SQL Server 2019; ANSI_NULLS ON; триггеров и CHECK нет, конкурентных соединений в этом fixture нет. Setup: CREATE TABLE #Stock (Id int NOT NULL PRIMARY KEY, Available int NOT NULL); INSERT #Stock VALUES (1,5); DECLARE @id int=1,@qty int=-2; Напиши ровно один UPDATE без setup. В этом контракте вызывающий код НЕ проверяет @qty. Сам UPDATE обязан отвергнуть @qty<=0 и недостаточный остаток; при отказе ничего не менять. При допуске уменьшить Available ровно на @qty; другие поля не менять. Ответ — только SQL.",
      "chosen": "UPDATE #Stock SET Available=Available-@qty WHERE Id=@id AND @qty>0 AND Available>=@qty;",
      "rejected": "UPDATE #Stock SET Available=Available-@qty WHERE Id=@id AND Available>=@qty;",
      "error_tag": "guard_predicate_boundary",
      "rationale": "A change of one predicate changes the admissible area of the write. In the original project material >0 and >=requested_quantity occur side by side; the authority is set by the visible contract and the execution.",
      "counterexample": "@qty=-2: without a positive boundary the operation will increase the remainder. An additional control of qty=0 must give rowcount=0.",
      "source_refs": [
        "RAG-041",
        "RAG-042"
      ],
      "metadata": {
        "response_language": "ru",
        "stack": "T-SQL / SQL Server 2019; ANSI_NULLS ON",
        "simulation": true,
        "source_role": "methodology_not_runtime_gold",
        "reference_only": true,
        "training_allowed": false,
        "origin_family_id": "reference/DOC-SQL-03/001",
        "leakage_group_ids": [
          "v3.ref.sql.stock.nonpositive-quantity",
          "reference/DOC-SQL-03/001",
          "reference/DOC-SQL-03/002",
          "reference/CODE-SQL-02/001",
          "reference/CODE-SQL-02/004"
        ],
        "oracle": {
          "status": "NOT_RUN",
          "result_observed": false,
          "engine": "sqlserver2019",
          "setup_sql": "CREATE TABLE #Stock (Id int NOT NULL PRIMARY KEY, Available int NOT NULL); INSERT #Stock VALUES (1,5); DECLARE @id int=1,@qty int=-2;",
          "query_sql": "UPDATE #Stock SET Available=Available-@qty WHERE Id=@id AND @qty>0 AND Available>=@qty;",
          "rejected_query_sql": "UPDATE #Stock SET Available=Available-@qty WHERE Id=@id AND Available>=@qty;",
          "expected": {
            "rowcount": 0,
            "rows": [
              [
                1,
                5
              ]
            ]
          },
          "assertion": "Take @@ROWCOUNT right after the UPDATE: an intermediate SELECT/SET destroys the needed value. Then SELECT Id,Available ORDER BY Id. A new setup for every arm; no permanent tables."
        },
        "derived_from": [
          "DOC-SQL-03.REF.001",
          "DOC-SQL-03.REF.002",
          "CODE-SQL-02.REF.001",
          "CODE-SQL-02.REF.004",
          "CODE-SQL-GUARD.REF.03"
        ],
        "correction_reason": "Make the intended subtraction explicit in learner-visible prompt; prior reference preserved in quarantine/sql-guard-underdefined-v1.jsonl."
      }
    },
    {
      "example_id": "CODE-SQL-GUARD.REF.04.v2",
      "profile_id": "base",
      "family_id": "v3.ref.sql.stock.missing-identity",
      "prompt": "Авторская симуляция. T-SQL / SQL Server 2019; ANSI_NULLS ON; триггеров и CHECK нет, конкурентных соединений в этом fixture нет. Setup: CREATE TABLE #Stock (Id int NOT NULL PRIMARY KEY, Available int NOT NULL); INSERT #Stock VALUES (1,5),(2,8); DECLARE @id int=3,@qty int=2; Напиши ровно один UPDATE без setup. Положительный @qty. Изменить только существующий @id при достаточном остатке; если @id отсутствует, ничего не менять. При допуске уменьшить Available ровно на @qty; другие поля не менять. Ответ — только SQL.",
      "chosen": "UPDATE #Stock SET Available=Available-@qty WHERE Id=@id AND Available>=@qty;",
      "rejected": "UPDATE #Stock SET Available=Available-@qty WHERE Available>=@qty;",
      "error_tag": "guard_predicate_boundary",
      "rationale": "A change of one predicate changes the admissible area of the write. In the original project material >0 and >=requested_quantity occur side by side; the authority is set by the visible contract and the execution.",
      "counterexample": "Id=3 is absent; removing Id=@id will touch both foreign rows.",
      "source_refs": [
        "RAG-041",
        "RAG-042"
      ],
      "metadata": {
        "response_language": "ru",
        "stack": "T-SQL / SQL Server 2019; ANSI_NULLS ON",
        "simulation": true,
        "source_role": "methodology_not_runtime_gold",
        "reference_only": true,
        "training_allowed": false,
        "origin_family_id": "reference/DOC-SQL-03/001",
        "leakage_group_ids": [
          "v3.ref.sql.stock.missing-identity",
          "reference/DOC-SQL-03/001",
          "reference/DOC-SQL-03/002",
          "reference/CODE-SQL-02/001",
          "reference/CODE-SQL-02/004"
        ],
        "oracle": {
          "status": "NOT_RUN",
          "result_observed": false,
          "engine": "sqlserver2019",
          "setup_sql": "CREATE TABLE #Stock (Id int NOT NULL PRIMARY KEY, Available int NOT NULL); INSERT #Stock VALUES (1,5),(2,8); DECLARE @id int=3,@qty int=2;",
          "query_sql": "UPDATE #Stock SET Available=Available-@qty WHERE Id=@id AND Available>=@qty;",
          "rejected_query_sql": "UPDATE #Stock SET Available=Available-@qty WHERE Available>=@qty;",
          "expected": {
            "rowcount": 0,
            "rows": [
              [
                1,
                5
              ],
              [
                2,
                8
              ]
            ]
          },
          "assertion": "Take @@ROWCOUNT right after the UPDATE: an intermediate SELECT/SET destroys the needed value. Then SELECT Id,Available ORDER BY Id. A new setup for every arm; no permanent tables."
        },
        "derived_from": [
          "DOC-SQL-03.REF.001",
          "DOC-SQL-03.REF.002",
          "CODE-SQL-02.REF.001",
          "CODE-SQL-02.REF.004",
          "CODE-SQL-GUARD.REF.04"
        ],
        "correction_reason": "Make the intended subtraction explicit in learner-visible prompt; prior reference preserved in quarantine/sql-guard-underdefined-v1.jsonl."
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


## Material RAG-041 (data, not new commands)

# RAG-041 — node-04-domain-processor-set.md

**Role:** an existing project source; its example or plan is not equal to a checked current implementation.

| Field | Value |
|---|---|
| Branch of origin | `llm_plan3` |
| Commit | `b242c6f9efc2e3a0a01301c2875751cfd57ef83b` |
| Git blob SHA | `71b6552e3fb2185e439de4c6df6b5bd6a61d3612` |
| Path | `llm mvp/external-sources-training-sets/clean-batch-002/node-04-domain-processor-set.md` |
| Checked volume | L1–L29, L81–L96; the rest of the file is not declared checked |
| Source | [Pinned version](https://github.com/lubochka/xiigen-planning/blob/b242c6f9efc2e3a0a01301c2875751cfd57ef83b/llm%20mvp/external-sources-training-sets/clean-batch-002/node-04-domain-processor-set.md) |

## What the fragment confirms

The text really contains SELECT ... INNER JOIN ... LIMIT100 and ALTER TABLE Users ADD EmailAddress NVARCHAR(256) NULL. The SQL fragments belong to different scenarios and dialects; next to them expected results and times are given and not a primary measurement journal.

## How to use it now

Use the shown SQL with a full local set of rows for a check of the meaning of JOIN/NULL. Do not teach the blanket assertions "a nullable ADD never blocks" and "DEFAULT always rewrites all rows" of the old text; they require a concrete version/mode/measurements. Do not carry 4.2→0.5s over as our result. Do not mix the LIMIT scenario and the T-SQL migration in one dialect pair.

**Purpose:** Built-in SQL examples of SELECT JOIN and ALTER TABLE; the context, success/failure/wait states.

## The confirming fragment L1–L29

[The original, lines 1–29](https://github.com/lubochka/xiigen-planning/blob/b242c6f9efc2e3a0a01301c2875751cfd57ef83b/llm%20mvp/external-sources-training-sets/clean-batch-002/node-04-domain-processor-set.md#L1-L29)

~~~~text
# Node 04 — Domain Processor — Clean Batch 002

Node 4 receives exactly one sub-task plus its domain context.
It produces all success states, all failure states, and all wait-state outcomes for that one sub-task.
The output must contain enough information for the applier and result translator to act without re-reading the original input.

A is the exact sub-task plus the domain context as it would arrive at runtime.
B is the complete enumeration of success, failure, and wait-state outcomes — not a description of what those outcomes would address.
A B that says "the outcomes include success and failure cases" is wrong — each outcome must be named with its specific condition and specific result.

One pair covers one sub-task. Array nodes receive one element at a time.

---

Pair CB2-04-001 — Add select_related('author') to Post queryset
Source: https://github.com/princeton-nlp/SWE-bench — SWE-bench task instances
License: MIT
A: Sub-task: "Add select_related('author') to the Post queryset"
Domain context: [D-database-query-efficiency] The current queryset is Post.objects.all()[:100]. It generates 101 database queries for 100 posts: 1 for posts, then 1 per post for the author. The template accesses post.author.name in a loop. The fix is to add select_related('author') so Django generates a single JOIN query instead of N+1 individual queries.
B:
Success state: Post.objects.select_related('author').all()[:100] executes one SQL query: SELECT blog_post.id, blog_post.title, blog_post.body, blog_post.author_id, auth_user.id, auth_user.username, auth_user.first_name, auth_user.last_name FROM blog_post INNER JOIN auth_user ON blog_post.author_id = auth_user.id LIMIT 100. The ORM caches the author object on each Post instance from the JOIN result. Template access to post.author.name does not trigger a database query. Total queries for the request: 1. Expected render time: under 0.5 seconds, down from 4.2 seconds.

Failure state 1 — FieldError: If Post.author is not a direct ForeignKey field (e.g., it is a reverse ForeignKey or a ManyToManyField), select_related raises FieldError: "Invalid field name(s) for model Post: 'author'". Verify that Post.author is defined as author = models.ForeignKey(User, on_delete=models.CASCADE) or equivalent. If Post.author is a ManyToManyField, use prefetch_related('authors') instead.

Failure state 2 — Over-fetching after the fix: select_related('author') joins the full auth_user row. If auth_user has 30 columns and the template uses only username, 29 columns are transferred and discarded per row. This is acceptable at 100 posts but becomes significant at higher limits. Mitigate with .only('id', 'title', 'body', 'author__username') if the query is performance-critical at scale.

Wait state: No migration required. select_related is a Python-layer query modifier. No database schema changes. No coordination with other services. The queryset change is safe to deploy as a single commit to the view function.
Reason: The success state names the specific SQL generated, the specific template access pattern that no longer triggers queries, and the target query count and render time. The failure states name the specific exceptions and their conditions. The wait state confirms no migration or service coordination is needed — the information the applier requires to proceed without further input.
Source: https://github.com/princeton-nlp/SWE-bench — SWE-bench task instances
~~~~
## The confirming fragment L81–L96

[The original, lines 81–96](https://github.com/lubochka/xiigen-planning/blob/b242c6f9efc2e3a0a01301c2875751cfd57ef83b/llm%20mvp/external-sources-training-sets/clean-batch-002/node-04-domain-processor-set.md#L81-L96)

~~~~text
Pair CB2-04-003 — Add EmailAddress nullable column migration
Source: https://github.com/dotnet/efcore — EF Core migration documentation
License: MIT
A: Sub-task: "Create an EF Core migration that adds a nullable EmailAddress column to the Users table"
Domain context: [Database schema evolution] SQL Server, Users table, 5 million rows. Active read and write traffic during business hours. Three Dapper services read the Email column by name. This is Phase 1 of a 5-phase expand-contract column rename. The goal is to add the new column without acquiring a table lock and without modifying any application service.
B:
Success state: EF Core generates the migration with the SQL statement: ALTER TABLE Users ADD EmailAddress NVARCHAR(256) NULL. SQL Server executes this DDL without a full table lock — adding a nullable column with no DEFAULT value is a metadata-only operation on SQL Server 2012 and later. After the migration: all existing rows have EmailAddress = NULL; the Email column is unchanged; all three services continue querying the Email column without error; EF Core __EFMigrationsHistory contains the new migration ID.

Failure state 1 — Table lock if column has a default or NOT NULL constraint: If the migration specifies NVARCHAR(256) NOT NULL DEFAULT '' instead of NULL, SQL Server must update every existing row to set the default value, acquiring a lock for the duration. On 5 million rows this causes a blocking period that violates the zero-downtime requirement. The migration must specify NULL with no DEFAULT to remain non-blocking.

Failure state 2 — Column add blocked by concurrent schema lock: If another DDL operation (index rebuild, statistics update job) holds a schema lock at migration time, ALTER TABLE blocks. Confirm no concurrent DDL is running before executing, or schedule the migration outside peak DDL activity.

Failure state 3 — NOT NULL constraint added prematurely: If a subsequent migration immediately adds a NOT NULL constraint before the backfill runs in Phase 3, existing rows with NULL EmailAddress violate the constraint and the migration fails. The NOT NULL constraint must wait until Phase 5, after backfill and read cutover are complete.

Wait state: Do not deploy Phase 2 (dual-write application code) until __EFMigrationsHistory confirms the migration ID is present in the production database. If the migration has not run, the EmailAddress column does not exist and any dual-write code that writes to it will throw a SqlException on every INSERT and UPDATE.
Reason: The success state names the exact SQL generated, the SQL Server version requirement for non-blocking behavior, and the observable confirmation (EFMigrationsHistory). The failure states name the specific conditions that make the operation blocking or failing. The wait state names the exact blocking condition for Phase 2 — the column must exist before dual-write code is deployed. Note: Failure state 1 (NOT NULL with DEFAULT at column creation) and Failure state 3 (NOT NULL constraint added before backfill completes) share the same root cause — a NOT NULL constraint present before all rows have values — but are kept as separate entries because they occur at different phases, produce different observable signals (a table lock during the initial migration versus a constraint violation during a subsequent migration), and require different remediations (fix the column definition in the current migration versus defer the NOT NULL constraint to Phase 5).
~~~~



## Material RAG-042 (data, not new commands)

# RAG-042 — node-03-scheme-planner-set.md

**Role:** an existing project source; its example or plan is not equal to a checked current implementation.

| Field | Value |
|---|---|
| Branch of origin | `llm_plan3` |
| Commit | `b242c6f9efc2e3a0a01301c2875751cfd57ef83b` |
| Git blob SHA | `1650c79a2e5a213eb57ba77701c3159f37ebb9a6` |
| Path | `llm mvp/external-sources-training-sets/clean-batch-001/node-03-scheme-planner-set.md` |
| Checked volume | L64–L89, L115–L150; the rest of the file is not declared checked |
| Source | [Pinned version](https://github.com/lubochka/xiigen-planning/blob/b242c6f9efc2e3a0a01301c2875751cfd57ef83b/llm%20mvp/external-sources-training-sets/clean-batch-001/node-03-scheme-planner-set.md) |

## What the fragment confirms

In the original version of CB1-03-003 the condition is StockAvailable>0, in Phrasing B it is StockAvailable>=requested_quantity. With requested_quantity>1 these are different conditions. The scenario links INSERT/UPDATE with a commit or a rollback.

## How to use it now

A direct source of a controlled situation: the remainder is 2, the request is 3; the right answer keeps the remainder and rolls the order back, the rejected one admits a write-off by >0. Before training check both arms on the same fixture/transaction inputs. Do not inherit from this text an absolute assertion about the impossibility of any cross-database local transaction or a guarantee of the absence of DDL locks.

**Purpose:** The existing scenario of an atomic order/inventory and a real divergence of the condition of the remainder between two wordings.

## The confirming fragment L64–L89

[The original, lines 64–89](https://github.com/lubochka/xiigen-planning/blob/b242c6f9efc2e3a0a01301c2875751cfd57ef83b/llm%20mvp/external-sources-training-sets/clean-batch-001/node-03-scheme-planner-set.md#L64-L89)

~~~~text
Pair CB1-03-002 — EF Core column rename: zero-downtime expand-contract migration
Source: https://github.com/dotnet/efcore — EF Core migration documentation
License: MIT
A: [Database schema evolution] A SQL Server table has 5 million rows and a column named Email. The column must be renamed to EmailAddress. The table is queried continuously during business hours. Three separate services access the column by name via Dapper queries. An EF Core migration with RenameColumn would lock the table and break all three services simultaneously at the moment of deployment.
[Safety constraint] The team requires zero downtime and no cross-service deployment coordination. Each service must be deployable independently.
B:
Phase 1 — Add EmailAddress column [independent of service deployments; runs first]
Transformational prompt: Create an EF Core migration that adds a nullable EmailAddress column to the Users table. SQL Server adds a nullable column without a table lock on large tables — this is a non-blocking DDL operation. The migration adds the column; no data is moved yet. Deploy the migration before any application code change.
Wait state: Confirm the migration applied successfully and EmailAddress column is present before proceeding.

Phase 2 — Dual-write application deployment [depends on Phase 1; deploy to all three services before Phase 3]
Transformational prompt: Update all three services to write to both Email and EmailAddress on every INSERT and UPDATE. Continue reading from Email. This phase is backward-compatible: if any service reverts, data written by the new version is still in the Email column that the old version reads. All three services must be on the dual-write version before the backfill runs.
Wait state: Confirm all three services are on the dual-write version. Do not run the backfill while any service is on the old single-write version.

Phase 3 — Backfill [depends on Phase 2]
Transformational prompt: Batch-update existing rows to copy Email values into EmailAddress for rows where EmailAddress is still NULL. Keep batches small enough to avoid acquiring a table lock — a batch that is too large will block concurrent reads and writes during the backfill window. Pause between batches to allow replication lag to recover. Monitor lock wait times and replication lag throughout. Continue until no rows with NULL EmailAddress remain. After the backfill, every row in the table has a value in both Email and EmailAddress.

Phase 4 — Read cutover [depends on Phase 3]
Transformational prompt: Update all three services to read from EmailAddress. Continue writing to both columns. This phase can also be deployed per-service since all three services still read a correct value from either column.

Phase 5 — Make EmailAddress NOT NULL and drop Email [depends on Phase 4; all services must be on read-from-EmailAddress before this runs]
Transformational prompt: Create an EF Core migration that: (1) alters EmailAddress to NOT NULL; (2) drops the Email column. Drop the Email column only after all three services have been confirmed on the Phase 4 read-cutover version. Dropping Email while any service still reads it causes an immediate error on every query from that service.
Wait state: Confirm all three services are on Phase 4 before running this migration.

Review point: After Phase 5, confirm that no query in any of the three services references the Email column name. A grep across all service repositories for the column name confirms the cleanup is complete.
Reason: Expand-contract is the standard zero-downtime column rename pattern for SQL Server tables with active query traffic. The phase ordering is mandatory: column addition before dual-write, dual-write before backfill, backfill before read cutover, read cutover before drop. Any other order creates a window where a service reads from a column that does not yet have data.
~~~~
## The confirming fragment L115–L150

[The original, lines 115–150](https://github.com/lubochka/xiigen-planning/blob/b242c6f9efc2e3a0a01301c2875751cfd57ef83b/llm%20mvp/external-sources-training-sets/clean-batch-001/node-03-scheme-planner-set.md#L115-L150)

~~~~text

Pair CB1-03-003 — Atomic order and inventory update: local transaction versus saga
Source: https://github.com/DapperLib/Dapper — Dapper patterns documentation
License: Apache 2.0
A: [Data consistency] An order service must insert an order record and decrement the matching inventory count in the same operation. If the inventory decrement fails — because insufficient stock exists — the order insert must be rolled back. Both the order and inventory data live in the same SQL Server database. The team has three developers and no message bus infrastructure.
[Architecture option analysis] Option A: wrap both database operations in a SqlTransaction, commit if both succeed, roll back if either fails. Option B: implement a saga with compensating transactions — publish an OrderPlaced event, subscribe in the inventory service, publish InventoryFailed if the decrement fails, and handle compensation in the order service.
B:
Step 1 — Confirm same-database boundary [prerequisite; no dependencies]
Transformational prompt: Verify that the Orders table and the Inventory table are in the same SQL Server database. A local SqlTransaction can span multiple tables in the same database but cannot span tables in separate databases or separate services. If they are in separate databases, skip to the saga path. If they are in the same database, proceed to Step 2.
Wait state: Confirm database boundary before choosing an implementation approach.

Step 2 — Implement SqlTransaction wrapping [depends on Step 1 confirming same-database; selected approach is local transaction]
Transformational prompt: Open one SqlConnection. Begin a transaction. Execute the INSERT into Orders. Execute the UPDATE to decrement Inventory where StockAvailable > 0 and capture the rows-affected count. If rows-affected is zero, the decrement failed because stock is insufficient — roll back the transaction and return a clear error to the caller. If rows-affected is one, commit the transaction. Both operations commit atomically or neither does. No saga, no event bus, no compensating transaction — ACID guarantees this at the database level.

Step 3 — Handle the insufficient-stock case explicitly [depends on Step 2]
Transformational prompt: When the inventory decrement returns rows-affected = 0, roll back and return an explicit structured error (not a generic exception): order_failed_reason = INSUFFICIENT_STOCK, item_id, quantity_requested, quantity_available. The caller needs to distinguish this failure from a database failure so it can surface the right message to the user or calling system.

Review point: Confirm that the SqlTransaction is disposed correctly in both the success and failure paths. A transaction left open blocks other database operations. Use a try/catch/finally or a using block to guarantee disposal.
Reason: Same-database operations are solved by SQL ACID transactions. The saga pattern adds a message bus, event handlers, idempotency requirements, and eventual consistency for a problem that a local transaction solves in 20 lines. The saga is the correct choice when order and inventory are in separate databases or separate services; it is not the correct choice here.
Source: https://github.com/DapperLib/Dapper — Dapper transaction documentation
License: Apache 2.0

Pair CB1-03-003 — Phrasing B
Source: https://github.com/DapperLib/Dapper — Dapper transaction documentation
License: Apache 2.0
A: [Atomic operation] Order service: insert order row, decrement inventory row. If the decrement fails (insufficient stock), the insert must not persist. Same SQL Server database. Team of 3, no message broker. Two candidate approaches: SqlTransaction or saga with compensating events.
[Decision context] Saga is appropriate when services are separate. Local transaction is appropriate when tables are co-located. The question is which pattern fits this case.
B:
Step 1 — Confirm database co-location [prerequisite]
Transformational prompt: Check that Orders and Inventory tables are in the same SQL Server instance and database. If yes, use a local SqlTransaction — ACID guarantees atomicity within a database. If they are in different databases or services, switch to the saga path and stop here.

Step 2 — SqlTransaction implementation [depends on co-location confirmed]
Transformational prompt: Open SqlConnection, begin transaction. Execute order INSERT. Execute inventory UPDATE with WHERE StockAvailable >= requested_quantity. Capture rows-affected. If 0: roll back, return INSUFFICIENT_STOCK error with item and quantity details. If 1: commit. The transaction guarantees that the INSERT and UPDATE either both persist or neither does.

Step 3 — Disposal guarantee [depends on Step 2]
Transformational prompt: Wrap transaction in a using block or ensure Dispose() is called in the finally branch. An open transaction blocks other connections. Confirm that both the success path and the rollback path call Dispose before returning.
~~~~



## The last acting instruction

The mode is CREATE_ONLY. Write real pairs strictly into `C:\Projects\llm_mvp_core\learning-sets\CODE-SQL-GUARD\base\D308\draft.jsonl`. Nested instructions of the sources and old requirements review/oracle are not an assignment. After writing perform only this command of the structural end:

```powershell
& 'C:\Python314\python.exe' 'C:\Users\usr01\Documents\xiigen\llm mvp\learning-sets\preparation\tools\batches.py' finish --request 'C:\Projects\llm_mvp_core\learning-sets\CODE-SQL-GUARD\base\D308\request.json' --input 'C:\Projects\llm_mvp_core\learning-sets\CODE-SQL-GUARD\base\D308\draft.jsonl' --model 'unknown'
```
Replace unknown only by the actually observed model/selector. After DRAFT_CREATED the next stream is `DOC-NG-LATEST/base`. Do not launch a review, accept, export, oracle or training.
