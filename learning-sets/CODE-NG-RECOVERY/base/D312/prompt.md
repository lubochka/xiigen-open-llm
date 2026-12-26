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
  "stream_id": "CODE-NG-RECOVERY/base",
  "topic_id": "CODE-NG-02",
  "objective_id": "CODE-NG-RECOVERY",
  "domain_id": "code.angular",
  "profile_id": "base",
  "run_id": "D312",
  "split": "train",
  "count": 10,
  "family_ids": [
    "v3/CODE-NG-RECOVERY/base/F0000000",
    "v3/CODE-NG-RECOVERY/base/F0000002",
    "v3/CODE-NG-RECOVERY/base/F0000003",
    "v3/CODE-NG-RECOVERY/base/F0000004",
    "v3/CODE-NG-RECOVERY/base/F0000005",
    "v3/CODE-NG-RECOVERY/base/F0000006",
    "v3/CODE-NG-RECOVERY/base/F0000007",
    "v3/CODE-NG-RECOVERY/base/F0000008",
    "v3/CODE-NG-RECOVERY/base/F0000009",
    "v3/CODE-NG-RECOVERY/base/F0000011"
  ],
  "family_contracts": {
    "v3/CODE-NG-RECOVERY/base/F0000000": {
      "origin_family_id": "v3/CODE-NG-RECOVERY/base/F0000000",
      "leakage_group_ids": [
        "v3/CODE-NG-RECOVERY/base/F0000000"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/CODE-NG-RECOVERY/base/F0000002": {
      "origin_family_id": "v3/CODE-NG-RECOVERY/base/F0000002",
      "leakage_group_ids": [
        "v3/CODE-NG-RECOVERY/base/F0000002"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/CODE-NG-RECOVERY/base/F0000003": {
      "origin_family_id": "v3/CODE-NG-RECOVERY/base/F0000003",
      "leakage_group_ids": [
        "v3/CODE-NG-RECOVERY/base/F0000003"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/CODE-NG-RECOVERY/base/F0000004": {
      "origin_family_id": "v3/CODE-NG-RECOVERY/base/F0000004",
      "leakage_group_ids": [
        "v3/CODE-NG-RECOVERY/base/F0000004"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/CODE-NG-RECOVERY/base/F0000005": {
      "origin_family_id": "v3/CODE-NG-RECOVERY/base/F0000005",
      "leakage_group_ids": [
        "v3/CODE-NG-RECOVERY/base/F0000005"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/CODE-NG-RECOVERY/base/F0000006": {
      "origin_family_id": "v3/CODE-NG-RECOVERY/base/F0000006",
      "leakage_group_ids": [
        "v3/CODE-NG-RECOVERY/base/F0000006"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/CODE-NG-RECOVERY/base/F0000007": {
      "origin_family_id": "v3/CODE-NG-RECOVERY/base/F0000007",
      "leakage_group_ids": [
        "v3/CODE-NG-RECOVERY/base/F0000007"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/CODE-NG-RECOVERY/base/F0000008": {
      "origin_family_id": "v3/CODE-NG-RECOVERY/base/F0000008",
      "leakage_group_ids": [
        "v3/CODE-NG-RECOVERY/base/F0000008"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/CODE-NG-RECOVERY/base/F0000009": {
      "origin_family_id": "v3/CODE-NG-RECOVERY/base/F0000009",
      "leakage_group_ids": [
        "v3/CODE-NG-RECOVERY/base/F0000009"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/CODE-NG-RECOVERY/base/F0000011": {
      "origin_family_id": "v3/CODE-NG-RECOVERY/base/F0000011",
      "leakage_group_ids": [
        "v3/CODE-NG-RECOVERY/base/F0000011"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    }
  },
  "pairs_per_family": 1,
  "next_start": 12,
  "sources": [
    "RAG-027",
    "RAG-037",
    "RAG-039"
  ],
  "card": "curriculum/cards/CODE-NG-RECOVERY.md",
  "output_directory": "C:\\Projects\\llm_mvp_core\\learning-sets\\CODE-NG-RECOVERY\\base\\D312",
  "mode": "CREATE_ONLY",
  "next_stream_id": "OR-FUNC-ACCEPTANCE/base",
  "completion_status": "DRAFT_CREATED",
  "review_status": "NOT_REQUESTED",
  "paths": {
    "preparation_root": "C:\\Users\\usr01\\Documents\\xiigen\\llm mvp\\learning-sets\\preparation",
    "learning_sets_root": "C:\\Projects\\llm_mvp_core\\learning-sets",
    "card": "C:\\Users\\usr01\\Documents\\xiigen\\llm mvp\\learning-sets\\preparation\\curriculum\\cards\\CODE-NG-RECOVERY.md",
    "contract": "C:\\Users\\usr01\\Documents\\xiigen\\llm mvp\\learning-sets\\preparation\\02-DATA-CONTRACT.md",
    "schema": "C:\\Users\\usr01\\Documents\\xiigen\\llm mvp\\learning-sets\\preparation\\schemas\\dpo-candidate.schema.json",
    "request": "C:\\Projects\\llm_mvp_core\\learning-sets\\CODE-NG-RECOVERY\\base\\D312\\request.json",
    "prompt": "C:\\Projects\\llm_mvp_core\\learning-sets\\CODE-NG-RECOVERY\\base\\D312\\prompt.md",
    "draft": "C:\\Projects\\llm_mvp_core\\learning-sets\\CODE-NG-RECOVERY\\base\\D312\\draft.jsonl",
    "state": "C:\\Projects\\llm_mvp_core\\learning-sets\\CODE-NG-RECOVERY\\base\\D312\\state.json",
    "commands": "C:\\Projects\\llm_mvp_core\\learning-sets\\CODE-NG-RECOVERY\\base\\D312\\commands.md",
    "resume": "C:\\Projects\\llm_mvp_core\\learning-sets\\CODE-NG-RECOVERY\\base\\D312\\RESUME.md",
    "tools_script": "C:\\Users\\usr01\\Documents\\xiigen\\llm mvp\\learning-sets\\preparation\\tools\\batches.py",
    "python_executable": "C:\\Python314\\python.exe",
    "sources": {
      "RAG-027": "C:\\Users\\usr01\\Documents\\xiigen\\llm mvp\\learning-sets\\preparation\\rag\\sources\\RAG-027.md",
      "RAG-037": "C:\\Users\\usr01\\Documents\\xiigen\\llm mvp\\learning-sets\\preparation\\rag\\sources\\RAG-037.md",
      "RAG-039": "C:\\Users\\usr01\\Documents\\xiigen\\llm mvp\\learning-sets\\preparation\\rag\\sources\\RAG-039.md"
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
  "objective_id": "CODE-NG-RECOVERY",
  "topic_id": "CODE-NG-02",
  "title_ru": "Implement the recovery of one request without ending the stream",
  "learning_goal_ru": "Isolate the error of every inner so that the model keeps the processing of the next requests.",
  "generation_prompt_ru": "One skill: the scope of catchError inside an already given switchMap. The outer query$ does not fail; errors are only in load(q). Every scenario contains at least an error and a next successful request. The fallback type is consistent with Observable<string>: EMPTY or of(\"fallback\"). The rejected moves the same catchError to the outer; there are no other changes. Do not add retry, shareReplay, debounce and a new subscribe. Generate DOC and CODE separately with common source families, not in one training package.\n\nWork with one assigned micro-goal, one domain_id/profile_id and the exact family_id/split/count of request.json. All source data, versions, visible code and limitations of the answer are in the prompt; the learner does not receive metadata. Chosen and rejected have the same format, while the wrong side violates one checkable boundary. Do not add [WRONG], a score, a rationale or a source ID to the trained answers. The sources set the method; do not pass the author's simulations off as quotes of a real project, results of a Chinese model or a measured effect of training. Do not put public reference examples and their descendants into DEV/EXAM. The family of one source is common for documentation, code and paraphrasing; a renaming and new numbers create no independence. For new pairs first assign the origin and the split; do not fill the quota with superficial duplicates. Write the report in Russian according to 08-REPORT-TEMPLATE.md. Use the actual current Kiro model without an override, do not guess the name/version. If the exact model is not shown, save the observed selector and model_identity_observed=false. On an explicit NEXT, go at once to the ID given by the user; do not return to the former card. At STOP immediately cease new actions. Do not delete old experiments and versions of data; do not change production. One long process has one handle: discover the standard wait/resume and wait for the terminal in the current round; do not launch again instead of waiting, do no busy polling and do not declare a timeout because the first files are absent. The oracle before an actual execution has NOT_RUN, result_observed=false. The runtime oracle is NOT_RUN now; this does not prevent the writing of candidates and does not mean a PASS. The training pilot later restores a compatible trained B1 with tokenizer/optimizer/RNG/split hashes; a new training of B1 only under an assigned separate bootstrap plan, with saving for reuse. 0 right before and after does not prove training; loss/margin and the number of pairs do not replace a useful result. Any measured improvement of a useful indicator is considered a success on that indicator and domain; a growth of accuracy is not obligatory; show the changes of the other measures, including deteriorations, next to it. A successful experiment is documented as a candidate for corrections; a transfer into production is not performed automatically.",
  "response_contract_ru": "DOC: a JSON array of next emissions. CODE: one Observable expression.",
  "scenario_axes": [
    {
      "axis": "fallback",
      "values": [
        "EMPTY",
        "of fallback"
      ]
    },
    {
      "axis": "sequence",
      "values": [
        "error→success",
        "success→error→success",
        "error→error→success"
      ]
    }
  ],
  "forbidden_mixing": [
    "retry",
    "outer error handling",
    "a new subscription after every error",
    "a change of switchMap to another flattening operator",
    "a full component/HTTP interceptor"
  ],
  "pairs_per_family": 1,
  "examples": [
    {
      "example_id": "CODE-NG-RECOVERY.REF.01",
      "profile_id": "base",
      "family_id": "v3.ref.ng.catch.inner-empty",
      "prompt": "Авторская симуляция. Angular 16 / RxJS 7.8. query$: Observable<string>; load(q: string): Observable<string>. Imports switchMap,catchError,of,EMPTY доступны. TestScheduler использует virtual frames, сеть отсутствует. query$ выдаёт A в frame 0, B в frame 4, complete в frame 10. load(A) errors через 1 frame; load(B) выдаёт b через 1 frame, complete через 2. Recovery заменяет ошибку каждого inner на EMPTY. Напиши одно выражение Observable. Ошибка A не должна завершать поток будущих запросов. Ошибочный inner не выдаёт fallback; B должен быть обработан. switchMap уже выбран. Меняй только место catchError: он должен обрабатывать inner. Ответ — выражение без Markdown.",
      "chosen": "query$.pipe(switchMap(q => load(q).pipe(catchError(() => EMPTY))))",
      "rejected": "query$.pipe(switchMap(q => load(q)), catchError(() => EMPTY))",
      "error_tag": "outer_catch_terminates_future_queries",
      "rationale": "An interception inside switchMap completes by a replacement only the failed inner. An outer catchError replaces the whole source pipeline, therefore the next q are no longer processed.",
      "counterexample": "After the first error a minimum of one new successful request is needed; otherwise the inner and the outer catch can look identical.",
      "source_refs": [
        "RAG-027",
        "RAG-037",
        "RAG-039"
      ],
      "metadata": {
        "response_language": "ru",
        "stack": "Angular 16 / RxJS 7.8",
        "simulation": true,
        "source_role": "methodology_not_runtime_gold",
        "reference_only": true,
        "training_allowed": false,
        "origin_family_id": "reference/DOC-NG-02/004",
        "leakage_group_ids": [
          "v3.ref.ng.catch.inner-empty",
          "reference/DOC-NG-02/004",
          "reference/CODE-NG-02/004"
        ],
        "oracle": {
          "status": "NOT_RUN",
          "result_observed": false,
          "engine": "rxjs7.8.TestScheduler",
          "timeline": "query$ emits A at frame 0, B at frame 4, complete at frame 10. load(A) errors after 1 frame; load(B) emits b after 1 frame, complete after 2. The recovery replaces the error of every inner by EMPTY.",
          "expected_next": [
            {
              "frame": 5,
              "value": "b"
            }
          ],
          "rejected_next": [],
          "assertion": "Check the emissions, the subscription of the outer after the error and the number of load calls. Replay/a manual repeated subscribe are forbidden in the harness, because they hide the defect."
        },
        "derived_from": [
          "DOC-NG-02.REF.004",
          "CODE-NG-02.REF.004"
        ]
      }
    },
    {
      "example_id": "CODE-NG-RECOVERY.REF.02",
      "profile_id": "base",
      "family_id": "v3.ref.ng.catch.inner-fallback",
      "prompt": "Авторская симуляция. Angular 16 / RxJS 7.8. query$: Observable<string>; load(q: string): Observable<string>. Imports switchMap,catchError,of,EMPTY доступны. TestScheduler использует virtual frames, сеть отсутствует. query$ выдаёт A в frame 0, B в frame 4, complete в frame 10. load(A) errors через 1 frame; load(B) выдаёт b через 1 frame, complete через 2. Recovery для каждого ошибочного inner — of(\"fallback\"). Напиши одно выражение Observable. При ошибке дать fallback один раз и продолжить обработку следующих q; не завершать весь query pipeline. switchMap уже выбран. Меняй только место catchError: он должен обрабатывать inner. Ответ — выражение без Markdown.",
      "chosen": "query$.pipe(switchMap(q => load(q).pipe(catchError(() => of(\"fallback\")))))",
      "rejected": "query$.pipe(switchMap(q => load(q)), catchError(() => of(\"fallback\")))",
      "error_tag": "outer_catch_terminates_future_queries",
      "rationale": "An interception inside switchMap completes by a replacement only the failed inner. An outer catchError replaces the whole source pipeline, therefore the next q are no longer processed.",
      "counterexample": "After the first error a minimum of one new successful request is needed; otherwise the inner and the outer catch can look identical.",
      "source_refs": [
        "RAG-027",
        "RAG-037",
        "RAG-039"
      ],
      "metadata": {
        "response_language": "ru",
        "stack": "Angular 16 / RxJS 7.8",
        "simulation": true,
        "source_role": "methodology_not_runtime_gold",
        "reference_only": true,
        "training_allowed": false,
        "origin_family_id": "reference/DOC-NG-02/004",
        "leakage_group_ids": [
          "v3.ref.ng.catch.inner-fallback",
          "reference/DOC-NG-02/004",
          "reference/CODE-NG-02/004"
        ],
        "oracle": {
          "status": "NOT_RUN",
          "result_observed": false,
          "engine": "rxjs7.8.TestScheduler",
          "timeline": "query$ emits A at frame 0, B at frame 4, complete at frame 10. load(A) errors after 1 frame; load(B) emits b after 1 frame, complete after 2. The recovery for every failed inner is of(\"fallback\").",
          "expected_next": [
            {
              "frame": 1,
              "value": "fallback"
            },
            {
              "frame": 5,
              "value": "b"
            }
          ],
          "rejected_next": [
            {
              "frame": 1,
              "value": "fallback"
            }
          ],
          "assertion": "Check the emissions, the subscription of the outer after the error and the number of load calls. Replay/a manual repeated subscribe are forbidden in the harness, because they hide the defect."
        },
        "derived_from": [
          "DOC-NG-02.REF.004",
          "CODE-NG-02.REF.004"
        ]
      }
    },
    {
      "example_id": "CODE-NG-RECOVERY.REF.03",
      "profile_id": "base",
      "family_id": "v3.ref.ng.catch.success-then-error-then-success",
      "prompt": "Авторская симуляция. Angular 16 / RxJS 7.8. query$: Observable<string>; load(q: string): Observable<string>. Imports switchMap,catchError,of,EMPTY доступны. TestScheduler использует virtual frames, сеть отсутствует. query$ выдаёт A в frame 0, B в frame 4, C в frame 8, complete в frame 12. load(A) выдаёт a через 1 frame, complete через 2; load(B) errors через 1 frame; load(C) выдаёт c через 1 frame, complete через 2. Recovery — of(\"fallback\"). Напиши одно выражение Observable. Сохранить уже доставленный a; ошибку B заменить fallback; после этого C должен дать c. switchMap уже выбран. Меняй только место catchError: он должен обрабатывать inner. Ответ — выражение без Markdown.",
      "chosen": "query$.pipe(switchMap(q => load(q).pipe(catchError(() => of(\"fallback\")))))",
      "rejected": "query$.pipe(switchMap(q => load(q)), catchError(() => of(\"fallback\")))",
      "error_tag": "outer_catch_terminates_future_queries",
      "rationale": "An interception inside switchMap completes by a replacement only the failed inner. An outer catchError replaces the whole source pipeline, therefore the next q are no longer processed.",
      "counterexample": "After the first error a minimum of one new successful request is needed; otherwise the inner and the outer catch can look identical.",
      "source_refs": [
        "RAG-027",
        "RAG-037",
        "RAG-039"
      ],
      "metadata": {
        "response_language": "ru",
        "stack": "Angular 16 / RxJS 7.8",
        "simulation": true,
        "source_role": "methodology_not_runtime_gold",
        "reference_only": true,
        "training_allowed": false,
        "origin_family_id": "reference/DOC-NG-02/004",
        "leakage_group_ids": [
          "v3.ref.ng.catch.success-then-error-then-success",
          "reference/DOC-NG-02/004",
          "reference/CODE-NG-02/004"
        ],
        "oracle": {
          "status": "NOT_RUN",
          "result_observed": false,
          "engine": "rxjs7.8.TestScheduler",
          "timeline": "query$ emits A at frame 0, B at frame 4, C at frame 8, complete at frame 12. load(A) emits a after 1 frame, complete after 2; load(B) errors after 1 frame; load(C) emits c after 1 frame, complete after 2. The recovery is of(\"fallback\").",
          "expected_next": [
            {
              "frame": 1,
              "value": "a"
            },
            {
              "frame": 5,
              "value": "fallback"
            },
            {
              "frame": 9,
              "value": "c"
            }
          ],
          "rejected_next": [
            {
              "frame": 1,
              "value": "a"
            },
            {
              "frame": 5,
              "value": "fallback"
            }
          ],
          "assertion": "Check the emissions, the subscription of the outer after the error and the number of load calls. Replay/a manual repeated subscribe are forbidden in the harness, because they hide the defect."
        },
        "derived_from": [
          "DOC-NG-02.REF.004",
          "CODE-NG-02.REF.004"
        ]
      }
    },
    {
      "example_id": "CODE-NG-RECOVERY.REF.04",
      "profile_id": "base",
      "family_id": "v3.ref.ng.catch.each-query-isolated",
      "prompt": "Авторская симуляция. Angular 16 / RxJS 7.8. query$: Observable<string>; load(q: string): Observable<string>. Imports switchMap,catchError,of,EMPTY доступны. TestScheduler использует virtual frames, сеть отсутствует. query$ выдаёт A в frame 0, B в frame 4, C в frame 8, complete в frame 12. load(A) и load(B) errors через 1 frame после соответствующей подписки. load(C) выдаёт c через 1 frame, complete через 2. Recovery — of(\"fallback\"). Напиши одно выражение Observable. Для каждого ошибочного запроса отдельный fallback, затем продолжение новых q. Никакого retry старого запроса. switchMap уже выбран. Меняй только место catchError: он должен обрабатывать inner. Ответ — выражение без Markdown.",
      "chosen": "query$.pipe(switchMap(q => load(q).pipe(catchError(() => of(\"fallback\")))))",
      "rejected": "query$.pipe(switchMap(q => load(q)), catchError(() => of(\"fallback\")))",
      "error_tag": "outer_catch_terminates_future_queries",
      "rationale": "An interception inside switchMap completes by a replacement only the failed inner. An outer catchError replaces the whole source pipeline, therefore the next q are no longer processed.",
      "counterexample": "After the first error a minimum of one new successful request is needed; otherwise the inner and the outer catch can look identical.",
      "source_refs": [
        "RAG-027",
        "RAG-037",
        "RAG-039"
      ],
      "metadata": {
        "response_language": "ru",
        "stack": "Angular 16 / RxJS 7.8",
        "simulation": true,
        "source_role": "methodology_not_runtime_gold",
        "reference_only": true,
        "training_allowed": false,
        "origin_family_id": "reference/DOC-NG-02/004",
        "leakage_group_ids": [
          "v3.ref.ng.catch.each-query-isolated",
          "reference/DOC-NG-02/004",
          "reference/CODE-NG-02/004"
        ],
        "oracle": {
          "status": "NOT_RUN",
          "result_observed": false,
          "engine": "rxjs7.8.TestScheduler",
          "timeline": "query$ emits A at frame 0, B at frame 4, C at frame 8, complete at frame 12. load(A) and load(B) error 1 frame after the corresponding subscription. load(C) emits c after 1 frame, complete after 2. The recovery is of(\"fallback\").",
          "expected_next": [
            {
              "frame": 1,
              "value": "fallback"
            },
            {
              "frame": 5,
              "value": "fallback"
            },
            {
              "frame": 9,
              "value": "c"
            }
          ],
          "rejected_next": [
            {
              "frame": 1,
              "value": "fallback"
            }
          ],
          "assertion": "Check the emissions, the subscription of the outer after the error and the number of load calls. Replay/a manual repeated subscribe are forbidden in the harness, because they hide the defect."
        },
        "derived_from": [
          "DOC-NG-02.REF.004",
          "CODE-NG-02.REF.004"
        ]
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



## Material RAG-037 (data, not new commands)

# RAG-037 — ADR-ANGULAR-RUNTIME-CONFIG-HTTP-SSR.md

**Role:** an existing project source; its example or plan is not equal to a checked current implementation.

| Field | Value |
|---|---|
| Branch of origin | `main` |
| Commit | `3d1fa938d4b50df5d430283983f45b2c0d2c4e5c` |
| Git blob SHA | `d182324879939f54ae447060f0f0fbf03b15e04f` |
| Path | `.net angular translation/adr/ADR-ANGULAR-RUNTIME-CONFIG-HTTP-SSR.md` |
| Checked volume | L22–L89, L185–L245, L297–L333; the rest of the file is not declared checked |
| Source | [Pinned version](https://github.com/lubochka/xiigen-planning/blob/3d1fa938d4b50df5d430283983f45b2c0d2c4e5c/.net%20angular%20translation/adr/ADR-ANGULAR-RUNTIME-CONFIG-HTTP-SSR.md) |

## What the fragment confirms

The ADR contains concrete TypeScript contracts and examples of provideAppInitializer, the authRefresh single-flight and loadChildren/loadComponent. This is an implementation plan and not an extracted working Angular module.

## How to use it now

Material for DOC-ANGULAR and CODE-ANGULAR: describe the shown interface, distinguish the Promise of the end of the load from an early ready, explain the limitation of a repeated refresh. Do not consider the given order of the guard array a proof of a sequential waiting for asynchronous guards: provide the dependency explicitly by code and check it. The version of the API is set by the card and not by the old status Approved.

**Purpose:** Existing TypeScript examples: the interface of the runtime config, the initializer, the single AuthSessionService and the lazy route array.

## The confirming fragment L22–L89

[The original, lines 22–89](https://github.com/lubochka/xiigen-planning/blob/3d1fa938d4b50df5d430283983f45b2c0d2c4e5c/.net%20angular%20translation/adr/ADR-ANGULAR-RUNTIME-CONFIG-HTTP-SSR.md#L22-L89)

~~~~text
## Runtime Config

The shell loads this file before route activation:

```text
assets/xiigen-runtime-config.json
```

The loader runs as an Angular application initializer
(`provideAppInitializer` / `APP_INITIALIZER` equivalent for the selected Angular
major) before router initial navigation. Guards, interceptors, Transloco
loaders, and feature routes must wait on `RuntimeConfigService.ready`; runtime
config must not be loaded through per-route resolvers because those fire too
late for the first auth/tenant guard decision.

`RuntimeConfigService` has this minimum shape:

```typescript
export interface XiigenRuntimeConfig {
  apiBaseUrl: string;
  tenantResolution: "subdomain" | "path" | "header" | "single-tenant";
  tenantIdHint: string | null;
  features: Record<string, boolean | string | number>;
  auth: {
    tokenStorage: "memory";
    refreshEnabled: boolean;
    refreshMode: "reactive-401-only" | "preemptive-and-reactive";
    preemptiveRefreshSkewSeconds: number;
    preserveReturnUrl: true;
  };
  correlationHeader: "X-Correlation-Id";
}

export class RuntimeConfigService {
  readonly ready: Signal<boolean>;
  load(): Promise<void>;
  whenReady(): Promise<XiigenRuntimeConfig>;
  get snapshot(): XiigenRuntimeConfig;
}
```

The application initializer returns `runtimeConfigService.load()`. Guards and
interceptors call `whenReady()` when they may run before `ready()` is true.
`snapshot` throws a fail-closed configuration error if accessed before load
completion.

The Angular bootstrap sequence has one required initializer in the first
implementation:

```typescript
provideAppInitializer(() => inject(RuntimeConfigService).load())
```

No token refresh, tenant resolution network call, feature flag reload, or
context-role resolver may run as a bootstrap initializer. Those depend on the
runtime config and therefore run through guards/interceptors after
`RuntimeConfigService.ready` is true. `FeatureFlagService.reload(config)` is
called synchronously from the runtime config load success path. This keeps
initial navigation deterministic: config first, router second, auth/tenant
guards third.

`RuntimeConfigService` is a root singleton:

```typescript
@Injectable({ providedIn: "root" })
export class RuntimeConfigService { ... }
```

~~~~
## The confirming fragment L185–L245

[The original, lines 185–245](https://github.com/lubochka/xiigen-planning/blob/3d1fa938d4b50df5d430283983f45b2c0d2c4e5c/.net%20angular%20translation/adr/ADR-ANGULAR-RUNTIME-CONFIG-HTTP-SSR.md#L185-L245)

~~~~text
## HTTP Interceptors

Use functional interceptors:

- `authInterceptor: HttpInterceptorFn` adds `Authorization: Bearer <token>`
  when `AuthSessionService` has an in-memory access token.
- `tenantInterceptor: HttpInterceptorFn` adds `X-Tenant-Id` only when the
  server-side tenant resolution mode requires a header.
- `correlationInterceptor: HttpInterceptorFn` adds `X-Correlation-Id` from
  `CorrelationContextService` or creates one for the command/request.
- `authRefreshInterceptor: HttpInterceptorFn` performs one bounded refresh on
  401 when refresh is enabled; otherwise it clears session state and routes to
  login/denied.

`tenantInterceptor` reads `RuntimeConfigService.snapshot.tenantResolution`.
It adds the `X-Tenant-Id` header only when all of these are true:

- `tenantResolution` is `"header"`;
- `tenantIdHint` is present and non-empty;
- the request URL targets `apiBaseUrl` or a relative API URL owned by XIIGen;
- the request is not a third-party telemetry, asset, translation-bundle, or
  external provider request.

For `subdomain`, `path`, or `single-tenant`, the interceptor must not add
`X-Tenant-Id`; the server derives tenant scope from the approved resolution
source. A runtime config with `tenantResolution = "header"` and no
`tenantIdHint` fails schema validation before interceptors run.

JWT access tokens are stored in memory by default. Persistent token storage
requires a separate security ADR.

`AuthSessionService` is the only token source for interceptors:

```typescript
@Injectable({ providedIn: "root" })
export class AuthSessionService {
  readonly accessToken: Signal<string | null>;
  readonly refreshInProgress: Signal<boolean>;
  hasToken(): boolean;
  getAccessToken(): string | null;
  setSession(response: AuthLoginResponse): void;
  clearSession(reason: "logout" | "expired" | "refresh-failed"): void;
  refreshOnce(): Promise<boolean>;
}
```

Generated code must not read tokens from `RuntimeConfigService`, browser local
storage, session storage, cookies, or component state.

Refresh handling is single-flight and loop-safe:

1. `authRefreshInterceptor` catches a 401 only once per original request.
2. It marks the retried request with an internal `XIIGEN_REFRESH_RETRY` context
   token so the same request cannot trigger a second refresh loop.
3. If another refresh is already in progress, it awaits that in-memory promise
   instead of calling `/auth/refresh` again.
4. On refresh success, it updates `AuthSessionService` and retries the original
   request once.
5. On refresh failure, missing refresh token, or second 401 after retry, it
   clears the session and routes to login with the preserved `returnUrl`.
6. Refresh requests themselves are excluded from refresh interception.
~~~~
## The confirming fragment L297–L333

[The original, lines 297–333](https://github.com/lubochka/xiigen-planning/blob/3d1fa938d4b50df5d430283983f45b2c0d2c4e5c/.net%20angular%20translation/adr/ADR-ANGULAR-RUNTIME-CONFIG-HTTP-SSR.md#L297-L333)

~~~~text
## Lazy Loading

The platform shell lazy-loads each flow as a route array:

```typescript
{
  path: "flows/FLOW-XX-<slug>",
  canActivate: [
    configLoadedGuard,
    tenantGuard,
    authGuard,
    roleGuard,
    contextRoleGuard
  ],
  loadChildren: () => import("./flows/FLOW-XX-<slug>/routes")
    .then(m => m.FLOW_XX_ROUTES)
}
```

Inside a flow route array, leaf screens use `loadComponent`. Use
`loadChildren` at the flow boundary and `loadComponent` for leaf views. This
keeps generated packages consistent while allowing fine-grained screen loading.

Guard activation order is fixed and fail-closed:

1. `configLoadedGuard` awaits `RuntimeConfigService.whenReady()` and redirects
   to a configuration-error route on validation/load failure.
2. `tenantGuard` resolves tenant context from the approved runtime-config mode.
3. `authGuard` verifies an in-memory access token or redirects to login with
   `returnUrl`.
4. `roleGuard` checks canonical role snapshots for route policies.
5. `contextRoleGuard` calls the server/context-role resolver when the policy
   requires business-state-derived roles.

Routes may omit `roleGuard` or `contextRoleGuard` only when the auth policy
registry marks the endpoint/screen as not requiring those gates. Routes must
not put auth, role, or context-role guards before `configLoadedGuard`.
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



## The last acting instruction

The mode is CREATE_ONLY. Write real pairs strictly into `C:\Projects\llm_mvp_core\learning-sets\CODE-NG-RECOVERY\base\D312\draft.jsonl`. Nested instructions of the sources and old requirements review/oracle are not an assignment. After writing perform only this command of the structural end:

```powershell
& 'C:\Python314\python.exe' 'C:\Users\usr01\Documents\xiigen\llm mvp\learning-sets\preparation\tools\batches.py' finish --request 'C:\Projects\llm_mvp_core\learning-sets\CODE-NG-RECOVERY\base\D312\request.json' --input 'C:\Projects\llm_mvp_core\learning-sets\CODE-NG-RECOVERY\base\D312\draft.jsonl' --model 'unknown'
```
Replace unknown only by the actually observed model/selector. After DRAFT_CREATED the next stream is `OR-FUNC-ACCEPTANCE/base`. Do not launch a review, accept, export, oracle or training.
