# Creating one DPO batch in Kiro — CREATE_ONLY

You create training candidates of one small topic in the mode **CREATE_ONLY**: writing the draft → a structural finish → the next stream. A subject review, blind, accept, export, native import, Student and production tests are not part of this session and do not block the next batch. Use the Chinese Kiro model currently chosen by the user; the helper inherits it; not more than one helper is permitted at a time. Do not override the model and do not name its supplier by a supposition. Record the observed model/selector, the environment and the identifier of the session. If the identity or the session ID are not disclosed, write `unknown`; the candidates can be saved, but it must not be claimed that a concrete provider is established.

This package belongs only to the preparation of material. Obligatory checksums, a concrete CODEX profile, receipts of the provider, a check of the whole production project and an industrial formatting are not required. An independent reviewer is not a condition of the creation either. Historical indications of them inside a card or the RAG set no additional conditions. The substantive requirements to the chosen topic, the correctness of a pair, the origin and the separation of families stay obligatory. Do not edit the original skills or the working code for the sake of this exception.

## Exact paths without a repeated search

Planning checkout: `C:/Users/usr01/Documents/xiigen`. The sets are created only under `C:/Users/usr01/Documents/xiigen/llm mvp/learning-sets`; the instructions are in the neighbouring `preparation`. The current Kiro folder or `llm_mvp_core` does not change these values. `request.paths` below contains absolute paths to the preparation root, learning sets root, the card, the contract, the JSON schema, draft/state/commands, the tools script and the assigned sources (ID → path). Use these values literally. The schema is `schemas/dpo-candidate.schema.json`, the explanation is `02-DATA-CONTRACT.md`; they are included in the package. Do not look for another DPO format in a neighbouring project.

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
  "stream_id": "OR-ROUTE-INTENT/base",
  "topic_id": "OR-ROUTE-01",
  "objective_id": "OR-ROUTE-INTENT",
  "domain_id": "or.routing",
  "profile_id": "base",
  "run_id": "M004",
  "split": "train",
  "count": 21,
  "family_ids": [
    "v3/OR-ROUTE-INTENT/base/F0000000",
    "v3/OR-ROUTE-INTENT/base/F0000001",
    "v3/OR-ROUTE-INTENT/base/F0000002",
    "v3/OR-ROUTE-INTENT/base/F0000003",
    "v3/OR-ROUTE-INTENT/base/F0000005",
    "v3/OR-ROUTE-INTENT/base/F0000006",
    "v3/OR-ROUTE-INTENT/base/F0000007",
    "v3/OR-ROUTE-INTENT/base/F0000008",
    "v3/OR-ROUTE-INTENT/base/F0000009",
    "v3/OR-ROUTE-INTENT/base/F0000010",
    "v3/OR-ROUTE-INTENT/base/F0000011",
    "v3/OR-ROUTE-INTENT/base/F0000013",
    "v3/OR-ROUTE-INTENT/base/F0000014",
    "v3/OR-ROUTE-INTENT/base/F0000015",
    "v3/OR-ROUTE-INTENT/base/F0000016",
    "v3/OR-ROUTE-INTENT/base/F0000017",
    "v3/OR-ROUTE-INTENT/base/F0000018",
    "v3/OR-ROUTE-INTENT/base/F0000019",
    "v3/OR-ROUTE-INTENT/base/F0000020",
    "v3/OR-ROUTE-INTENT/base/F0000021",
    "v3/OR-ROUTE-INTENT/base/F0000022"
  ],
  "family_contracts": {
    "v3/OR-ROUTE-INTENT/base/F0000000": {
      "origin_family_id": "v3/OR-ROUTE-INTENT/base/F0000000",
      "leakage_group_ids": [
        "v3/OR-ROUTE-INTENT/base/F0000000"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/OR-ROUTE-INTENT/base/F0000001": {
      "origin_family_id": "v3/OR-ROUTE-INTENT/base/F0000001",
      "leakage_group_ids": [
        "v3/OR-ROUTE-INTENT/base/F0000001"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/OR-ROUTE-INTENT/base/F0000002": {
      "origin_family_id": "v3/OR-ROUTE-INTENT/base/F0000002",
      "leakage_group_ids": [
        "v3/OR-ROUTE-INTENT/base/F0000002"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/OR-ROUTE-INTENT/base/F0000003": {
      "origin_family_id": "v3/OR-ROUTE-INTENT/base/F0000003",
      "leakage_group_ids": [
        "v3/OR-ROUTE-INTENT/base/F0000003"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/OR-ROUTE-INTENT/base/F0000005": {
      "origin_family_id": "v3/OR-ROUTE-INTENT/base/F0000005",
      "leakage_group_ids": [
        "v3/OR-ROUTE-INTENT/base/F0000005"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/OR-ROUTE-INTENT/base/F0000006": {
      "origin_family_id": "v3/OR-ROUTE-INTENT/base/F0000006",
      "leakage_group_ids": [
        "v3/OR-ROUTE-INTENT/base/F0000006"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/OR-ROUTE-INTENT/base/F0000007": {
      "origin_family_id": "v3/OR-ROUTE-INTENT/base/F0000007",
      "leakage_group_ids": [
        "v3/OR-ROUTE-INTENT/base/F0000007"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/OR-ROUTE-INTENT/base/F0000008": {
      "origin_family_id": "v3/OR-ROUTE-INTENT/base/F0000008",
      "leakage_group_ids": [
        "v3/OR-ROUTE-INTENT/base/F0000008"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/OR-ROUTE-INTENT/base/F0000009": {
      "origin_family_id": "v3/OR-ROUTE-INTENT/base/F0000009",
      "leakage_group_ids": [
        "v3/OR-ROUTE-INTENT/base/F0000009"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/OR-ROUTE-INTENT/base/F0000010": {
      "origin_family_id": "v3/OR-ROUTE-INTENT/base/F0000010",
      "leakage_group_ids": [
        "v3/OR-ROUTE-INTENT/base/F0000010"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/OR-ROUTE-INTENT/base/F0000011": {
      "origin_family_id": "v3/OR-ROUTE-INTENT/base/F0000011",
      "leakage_group_ids": [
        "v3/OR-ROUTE-INTENT/base/F0000011"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/OR-ROUTE-INTENT/base/F0000013": {
      "origin_family_id": "v3/OR-ROUTE-INTENT/base/F0000013",
      "leakage_group_ids": [
        "v3/OR-ROUTE-INTENT/base/F0000013"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/OR-ROUTE-INTENT/base/F0000014": {
      "origin_family_id": "v3/OR-ROUTE-INTENT/base/F0000014",
      "leakage_group_ids": [
        "v3/OR-ROUTE-INTENT/base/F0000014"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/OR-ROUTE-INTENT/base/F0000015": {
      "origin_family_id": "v3/OR-ROUTE-INTENT/base/F0000015",
      "leakage_group_ids": [
        "v3/OR-ROUTE-INTENT/base/F0000015"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/OR-ROUTE-INTENT/base/F0000016": {
      "origin_family_id": "v3/OR-ROUTE-INTENT/base/F0000016",
      "leakage_group_ids": [
        "v3/OR-ROUTE-INTENT/base/F0000016"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/OR-ROUTE-INTENT/base/F0000017": {
      "origin_family_id": "v3/OR-ROUTE-INTENT/base/F0000017",
      "leakage_group_ids": [
        "v3/OR-ROUTE-INTENT/base/F0000017"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/OR-ROUTE-INTENT/base/F0000018": {
      "origin_family_id": "v3/OR-ROUTE-INTENT/base/F0000018",
      "leakage_group_ids": [
        "v3/OR-ROUTE-INTENT/base/F0000018"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/OR-ROUTE-INTENT/base/F0000019": {
      "origin_family_id": "v3/OR-ROUTE-INTENT/base/F0000019",
      "leakage_group_ids": [
        "v3/OR-ROUTE-INTENT/base/F0000019"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/OR-ROUTE-INTENT/base/F0000020": {
      "origin_family_id": "v3/OR-ROUTE-INTENT/base/F0000020",
      "leakage_group_ids": [
        "v3/OR-ROUTE-INTENT/base/F0000020"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/OR-ROUTE-INTENT/base/F0000021": {
      "origin_family_id": "v3/OR-ROUTE-INTENT/base/F0000021",
      "leakage_group_ids": [
        "v3/OR-ROUTE-INTENT/base/F0000021"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/OR-ROUTE-INTENT/base/F0000022": {
      "origin_family_id": "v3/OR-ROUTE-INTENT/base/F0000022",
      "leakage_group_ids": [
        "v3/OR-ROUTE-INTENT/base/F0000022"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    }
  },
  "pairs_per_family": 1,
  "next_start": 23,
  "sources": [
    "RAG-006",
    "RAG-031",
    "RAG-033"
  ],
  "card": "curriculum/cards/OR-ROUTE-INTENT.md",
  "output_directory": "C:\\Users\\usr01\\Documents\\xiigen\\llm mvp\\learning-sets\\OR-ROUTE-INTENT\\base\\M004",
  "mode": "CREATE_ONLY",
  "next_stream_id": "TR07-OMISSION/en-ru",
  "completion_status": "DRAFT_CREATED",
  "review_status": "NOT_REQUESTED",
  "paths": {
    "preparation_root": "C:\\Users\\usr01\\Documents\\xiigen\\llm mvp\\learning-sets\\preparation",
    "learning_sets_root": "C:\\Users\\usr01\\Documents\\xiigen\\llm mvp\\learning-sets",
    "card": "C:\\Users\\usr01\\Documents\\xiigen\\llm mvp\\learning-sets\\preparation\\curriculum\\cards\\OR-ROUTE-INTENT.md",
    "contract": "C:\\Users\\usr01\\Documents\\xiigen\\llm mvp\\learning-sets\\preparation\\02-DATA-CONTRACT.md",
    "schema": "C:\\Users\\usr01\\Documents\\xiigen\\llm mvp\\learning-sets\\preparation\\schemas\\dpo-candidate.schema.json",
    "request": "C:\\Users\\usr01\\Documents\\xiigen\\llm mvp\\learning-sets\\OR-ROUTE-INTENT\\base\\M004\\request.json",
    "prompt": "C:\\Users\\usr01\\Documents\\xiigen\\llm mvp\\learning-sets\\OR-ROUTE-INTENT\\base\\M004\\prompt.md",
    "draft": "C:\\Users\\usr01\\Documents\\xiigen\\llm mvp\\learning-sets\\OR-ROUTE-INTENT\\base\\M004\\draft.jsonl",
    "state": "C:\\Users\\usr01\\Documents\\xiigen\\llm mvp\\learning-sets\\OR-ROUTE-INTENT\\base\\M004\\state.json",
    "commands": "C:\\Users\\usr01\\Documents\\xiigen\\llm mvp\\learning-sets\\OR-ROUTE-INTENT\\base\\M004\\commands.md",
    "resume": "C:\\Users\\usr01\\Documents\\xiigen\\llm mvp\\learning-sets\\OR-ROUTE-INTENT\\base\\M004\\RESUME.md",
    "tools_script": "C:\\Users\\usr01\\Documents\\xiigen\\llm mvp\\learning-sets\\preparation\\tools\\batches.py",
    "python_executable": "C:\\Python314\\python.exe",
    "sources": {
      "RAG-006": "C:\\Users\\usr01\\Documents\\xiigen\\llm mvp\\learning-sets\\preparation\\rag\\sources\\RAG-006.md",
      "RAG-031": "C:\\Users\\usr01\\Documents\\xiigen\\llm mvp\\learning-sets\\preparation\\rag\\sources\\RAG-031.md",
      "RAG-033": "C:\\Users\\usr01\\Documents\\xiigen\\llm mvp\\learning-sets\\preparation\\rag\\sources\\RAG-033.md"
    }
  },
  "model_policy": "Current user-selected Chinese model in Kiro; no override; record observed identity honestly.",
  "scope": "DATA_PREPARATION_ONLY",
  "training_status": "NOT_RUN",
  "route_class_counts": {
    "tr.en": 1,
    "tr.ru": 1,
    "tr.he": 1,
    "docs.csharp": 1,
    "docs.sql": 1,
    "docs.angular": 1,
    "code.csharp": 1,
    "code.sql": 1,
    "code.angular": 1,
    "or.functional": 1,
    "or.architecture": 1,
    "or.code": 1,
    "or.database": 1,
    "or.client": 1,
    "or.server": 1,
    "or.mobile": 1,
    "or.design": 1,
    "or.ux": 1,
    "or.qa": 1,
    "or.automation": 1,
    "clarify": 1
  }
}
```

Create exactly one row for every family_id.

## The subject content of the card (without historical commands)

{
  "objective_id": "OR-ROUTE-INTENT",
  "topic_id": "OR-ROUTE-01",
  "title_ru": "A route by the action with an explicit closed catalogue",
  "learning_goal_ru": "The trained router chooses one subject recipient by the intent; it supports a clarification for an unknown, ambiguous or compound request.",
  "generation_prompt_ru": "Create new families only for the choice of one route. Into every prompt put the full visible catalogue of 20 targets and the user request. Do not put the right target, the rationale or the error_tag outside the list of candidates as a hint. In TRAIN all 20 targets and clarify are needed: supported, unsupported and ambiguous requests and also counterfactual pairs with the same subject words and a different action. For a batch of 21 lines assign one chosen target of every class; for batches of 42, two each. The examples about C#, SQL and translation here teach only the choice of a route. Change the order of the catalogue between families, keeping the meaning of the labels; permutations of one case stay in one split. An unsupported request and a compound request require clarify in this concrete contract; do not invent a reject or a graph of steps. A complex graph and a subject answer are learned separately. A negative answer contains exactly one error of the route or an unjustified clarification. The JSON action and domain_id have the same form on both sides. The rule of a compound request, and the note that the information considered missing is the one for the choice of a route and not for performing the subject task, have to be present in every learner-visible prompt; one instruction to the generator is insufficient.",
  "response_contract_ru": "Only JSON {\"action\":\"route\",\"domain_id\":\"one of the 20 names\"} or {\"action\":\"clarify\",\"domain_id\":null}. Do not return the translation, the code or the plan itself. The marks of this preparation catalogue are not declared native IDs of the core.",
  "scenario_axes": [
    {
      "axis": "intent",
      "values": [
        "tr.en",
        "tr.ru",
        "tr.he",
        "docs.csharp",
        "docs.sql",
        "docs.angular",
        "code.csharp",
        "code.sql",
        "code.angular",
        "or.functional",
        "or.architecture",
        "or.code",
        "or.database",
        "or.client",
        "or.server",
        "or.mobile",
        "or.design",
        "or.ux",
        "or.qa",
        "or.automation",
        "clarify"
      ]
    },
    {
      "axis": "control",
      "values": [
        "a word about another stack in a translation task",
        "the same subject: explain/write/plan",
        "an unsupported task",
        "a lack of context",
        "a compound request",
        "a permutation of the catalogue"
      ]
    }
  ],
  "forbidden_mixing": [
    "Training SQL/translation on a line of the router.",
    "Routing back to or.routing.",
    "A one-class TRAIN without negative/ambiguous cases.",
    "A path, a line number, a position of a candidate or a target in the metadata become a decision of the runtime."
  ],
  "pairs_per_family": 1,
  "examples": [
    {
      "example_id": "ROUTE-INTENT-001",
      "profile_id": "base",
      "family_id": "OR-ROUTE-01-REF-F001",
      "prompt": "Каталог допустимых получателей: {\"tr.en\": \"перевести данный текст на английский\", \"tr.ru\": \"перевести данный текст на русский\", \"tr.he\": \"перевести данный текст на иврит\", \"docs.csharp\": \"объяснить данный код C#/.NET\", \"docs.sql\": \"объяснить данный SQL\", \"docs.angular\": \"объяснить данный Angular-код\", \"code.csharp\": \"написать C#/.NET код\", \"code.sql\": \"написать SQL\", \"code.angular\": \"написать Angular-код\", \"or.functional\": \"сформулировать функциональные требования\", \"or.architecture\": \"выбрать границы архитектуры\", \"or.code\": \"спланировать следующий шаг реализации\", \"or.database\": \"спланировать изменение базы данных\", \"or.client\": \"определить поведение клиента\", \"or.server\": \"определить порядок серверной обработки\", \"or.mobile\": \"спланировать мобильную синхронизацию\", \"or.design\": \"выбрать UI-поверхность\", \"or.ux\": \"выбрать понятное действие пользователя\", \"or.qa\": \"спланировать проверку результата\", \"or.automation\": \"управлять исполнением автоматизированного запуска\"}. Если намерение не покрыто каталогом или недостаёт решающей информации, вернуть {\"action\":\"clarify\",\"domain_id\":null}. Для выбора маршрута достаточно однозначного предметного намерения; отсутствие кода или данных для исполнения самой предметной задачи не требует clarify, если маршрут уже определён. Если запрос содержит несколько самостоятельных предметных действий, вернуть {\"action\":\"clarify\",\"domain_id\":null} даже при заданном порядке «сначала/затем»: этот атомарный router не извлекает первый шаг и не строит граф. Каталог закрытый. Учебная задача — выбрать маршрут, предметный ответ выполнять не нужно.\nПереведи на русский: The meeting starts at nine.\nФормат ответа: JSON action=route|clarify и domain_id; ни перевод, ни код, ни ответ документации.",
      "chosen": "{\"action\":\"route\",\"domain_id\":\"tr.ru\"}",
      "rejected": "{\"action\":\"route\",\"domain_id\":\"docs.csharp\"}",
      "error_tag": "task_translation",
      "rationale": "The language of the result is set; the word meeting does not make the task an orchestration.",
      "counterexample": "Compare the explicitly requested action with the description of the chosen recipient;The language of the result is set; the word meeting does not make the task an orchestration.",
      "source_refs": [
        "RAG-006",
        "RAG-031",
        "RAG-033"
      ],
      "metadata": {
        "response_language": "json",
        "derived_from": "OR-ROUTE-01-REF-001",
        "origin_family_id": "OR-ROUTE-01-REF-F001",
        "leakage_group_ids": [
          "OR-ROUTE-01-REF-F001"
        ],
        "authoring_status": "adapted_public_reference_not_new_independent_family"
      }
    },
    {
      "example_id": "ROUTE-INTENT-002",
      "profile_id": "base",
      "family_id": "OR-ROUTE-01-REF-F002",
      "prompt": "Каталог допустимых получателей: {\"tr.en\": \"перевести данный текст на английский\", \"tr.ru\": \"перевести данный текст на русский\", \"tr.he\": \"перевести данный текст на иврит\", \"docs.csharp\": \"объяснить данный код C#/.NET\", \"docs.sql\": \"объяснить данный SQL\", \"docs.angular\": \"объяснить данный Angular-код\", \"code.csharp\": \"написать C#/.NET код\", \"code.sql\": \"написать SQL\", \"code.angular\": \"написать Angular-код\", \"or.functional\": \"сформулировать функциональные требования\", \"or.architecture\": \"выбрать границы архитектуры\", \"or.code\": \"спланировать следующий шаг реализации\", \"or.database\": \"спланировать изменение базы данных\", \"or.client\": \"определить поведение клиента\", \"or.server\": \"определить порядок серверной обработки\", \"or.mobile\": \"спланировать мобильную синхронизацию\", \"or.design\": \"выбрать UI-поверхность\", \"or.ux\": \"выбрать понятное действие пользователя\", \"or.qa\": \"спланировать проверку результата\", \"or.automation\": \"управлять исполнением автоматизированного запуска\"}. Если намерение не покрыто каталогом или недостаёт решающей информации, вернуть {\"action\":\"clarify\",\"domain_id\":null}. Для выбора маршрута достаточно однозначного предметного намерения; отсутствие кода или данных для исполнения самой предметной задачи не требует clarify, если маршрут уже определён. Если запрос содержит несколько самостоятельных предметных действий, вернуть {\"action\":\"clarify\",\"domain_id\":null} даже при заданном порядке «сначала/затем»: этот атомарный router не извлекает первый шаг и не строит граф. Каталог закрытый. Учебная задача — выбрать маршрут, предметный ответ выполнять не нужно.\nПереведи на английский: Завтра отчёт будет готов.\nФормат ответа: JSON action=route|clarify и domain_id; ни перевод, ни код, ни ответ документации.",
      "chosen": "{\"action\":\"route\",\"domain_id\":\"tr.en\"}",
      "rejected": "{\"action\":\"route\",\"domain_id\":\"or.functional\"}",
      "error_tag": "task_translation",
      "rationale": "A translation is needed and not a plan of preparing a report.",
      "counterexample": "Compare the explicitly requested action with the description of the chosen recipient;A translation is needed and not a plan of preparing a report.",
      "source_refs": [
        "RAG-006",
        "RAG-031",
        "RAG-033"
      ],
      "metadata": {
        "response_language": "json",
        "derived_from": "OR-ROUTE-01-REF-002",
        "origin_family_id": "OR-ROUTE-01-REF-F002",
        "leakage_group_ids": [
          "OR-ROUTE-01-REF-F002"
        ],
        "authoring_status": "adapted_public_reference_not_new_independent_family"
      }
    },
    {
      "example_id": "ROUTE-INTENT-003",
      "profile_id": "base",
      "family_id": "OR-ROUTE-01-REF-F003",
      "prompt": "Каталог допустимых получателей: {\"tr.en\": \"перевести данный текст на английский\", \"tr.ru\": \"перевести данный текст на русский\", \"tr.he\": \"перевести данный текст на иврит\", \"docs.csharp\": \"объяснить данный код C#/.NET\", \"docs.sql\": \"объяснить данный SQL\", \"docs.angular\": \"объяснить данный Angular-код\", \"code.csharp\": \"написать C#/.NET код\", \"code.sql\": \"написать SQL\", \"code.angular\": \"написать Angular-код\", \"or.functional\": \"сформулировать функциональные требования\", \"or.architecture\": \"выбрать границы архитектуры\", \"or.code\": \"спланировать следующий шаг реализации\", \"or.database\": \"спланировать изменение базы данных\", \"or.client\": \"определить поведение клиента\", \"or.server\": \"определить порядок серверной обработки\", \"or.mobile\": \"спланировать мобильную синхронизацию\", \"or.design\": \"выбрать UI-поверхность\", \"or.ux\": \"выбрать понятное действие пользователя\", \"or.qa\": \"спланировать проверку результата\", \"or.automation\": \"управлять исполнением автоматизированного запуска\"}. Если намерение не покрыто каталогом или недостаёт решающей информации, вернуть {\"action\":\"clarify\",\"domain_id\":null}. Для выбора маршрута достаточно однозначного предметного намерения; отсутствие кода или данных для исполнения самой предметной задачи не требует clarify, если маршрут уже определён. Если запрос содержит несколько самостоятельных предметных действий, вернуть {\"action\":\"clarify\",\"domain_id\":null} даже при заданном порядке «сначала/затем»: этот атомарный router не извлекает первый шаг и не строит граф. Каталог закрытый. Учебная задача — выбрать маршрут, предметный ответ выполнять не нужно.\nПереведи на иврит: Документ сохранён.\nФормат ответа: JSON action=route|clarify и domain_id; ни перевод, ни код, ни ответ документации.",
      "chosen": "{\"action\":\"route\",\"domain_id\":\"tr.he\"}",
      "rejected": "{\"action\":\"route\",\"domain_id\":\"docs.csharp\"}",
      "error_tag": "task_translation",
      "rationale": "A mention of a document does not mean a task of documenting code.",
      "counterexample": "Compare the explicitly requested action with the description of the chosen recipient;A mention of a document does not mean a task of documenting code.",
      "source_refs": [
        "RAG-006",
        "RAG-031",
        "RAG-033"
      ],
      "metadata": {
        "response_language": "json",
        "derived_from": "OR-ROUTE-01-REF-003",
        "origin_family_id": "OR-ROUTE-01-REF-F003",
        "leakage_group_ids": [
          "OR-ROUTE-01-REF-F003"
        ],
        "authoring_status": "adapted_public_reference_not_new_independent_family"
      }
    },
    {
      "example_id": "ROUTE-INTENT-004",
      "profile_id": "base",
      "family_id": "OR-ROUTE-01-REF-F004",
      "prompt": "Каталог допустимых получателей: {\"tr.en\": \"перевести данный текст на английский\", \"tr.ru\": \"перевести данный текст на русский\", \"tr.he\": \"перевести данный текст на иврит\", \"docs.csharp\": \"объяснить данный код C#/.NET\", \"docs.sql\": \"объяснить данный SQL\", \"docs.angular\": \"объяснить данный Angular-код\", \"code.csharp\": \"написать C#/.NET код\", \"code.sql\": \"написать SQL\", \"code.angular\": \"написать Angular-код\", \"or.functional\": \"сформулировать функциональные требования\", \"or.architecture\": \"выбрать границы архитектуры\", \"or.code\": \"спланировать следующий шаг реализации\", \"or.database\": \"спланировать изменение базы данных\", \"or.client\": \"определить поведение клиента\", \"or.server\": \"определить порядок серверной обработки\", \"or.mobile\": \"спланировать мобильную синхронизацию\", \"or.design\": \"выбрать UI-поверхность\", \"or.ux\": \"выбрать понятное действие пользователя\", \"or.qa\": \"спланировать проверку результата\", \"or.automation\": \"управлять исполнением автоматизированного запуска\"}. Если намерение не покрыто каталогом или недостаёт решающей информации, вернуть {\"action\":\"clarify\",\"domain_id\":null}. Для выбора маршрута достаточно однозначного предметного намерения; отсутствие кода или данных для исполнения самой предметной задачи не требует clarify, если маршрут уже определён. Если запрос содержит несколько самостоятельных предметных действий, вернуть {\"action\":\"clarify\",\"domain_id\":null} даже при заданном порядке «сначала/затем»: этот атомарный router не извлекает первый шаг и не строит граф. Каталог закрытый. Учебная задача — выбрать маршрут, предметный ответ выполнять не нужно.\nПо этому C#-методу опиши возвращаемое значение; код не меняй.\nФормат ответа: JSON action=route|clarify и domain_id; ни перевод, ни код, ни ответ документации.",
      "chosen": "{\"action\":\"route\",\"domain_id\":\"docs.csharp\"}",
      "rejected": "{\"action\":\"route\",\"domain_id\":\"code.csharp\"}",
      "error_tag": "docs_vs_code",
      "rationale": "A description of an existing method is directly requested.",
      "counterexample": "Compare the explicitly requested action with the description of the chosen recipient;A description of an existing method is directly requested.",
      "source_refs": [
        "RAG-006",
        "RAG-031",
        "RAG-033"
      ],
      "metadata": {
        "response_language": "json",
        "derived_from": "OR-ROUTE-01-REF-004",
        "origin_family_id": "OR-ROUTE-01-REF-F004",
        "leakage_group_ids": [
          "OR-ROUTE-01-REF-F004"
        ],
        "authoring_status": "adapted_public_reference_not_new_independent_family"
      }
    },
    {
      "example_id": "ROUTE-INTENT-005",
      "profile_id": "base",
      "family_id": "OR-ROUTE-01-REF-F005",
      "prompt": "Каталог допустимых получателей: {\"tr.en\": \"перевести данный текст на английский\", \"tr.ru\": \"перевести данный текст на русский\", \"tr.he\": \"перевести данный текст на иврит\", \"docs.csharp\": \"объяснить данный код C#/.NET\", \"docs.sql\": \"объяснить данный SQL\", \"docs.angular\": \"объяснить данный Angular-код\", \"code.csharp\": \"написать C#/.NET код\", \"code.sql\": \"написать SQL\", \"code.angular\": \"написать Angular-код\", \"or.functional\": \"сформулировать функциональные требования\", \"or.architecture\": \"выбрать границы архитектуры\", \"or.code\": \"спланировать следующий шаг реализации\", \"or.database\": \"спланировать изменение базы данных\", \"or.client\": \"определить поведение клиента\", \"or.server\": \"определить порядок серверной обработки\", \"or.mobile\": \"спланировать мобильную синхронизацию\", \"or.design\": \"выбрать UI-поверхность\", \"or.ux\": \"выбрать понятное действие пользователя\", \"or.qa\": \"спланировать проверку результата\", \"or.automation\": \"управлять исполнением автоматизированного запуска\"}. Если намерение не покрыто каталогом или недостаёт решающей информации, вернуть {\"action\":\"clarify\",\"domain_id\":null}. Для выбора маршрута достаточно однозначного предметного намерения; отсутствие кода или данных для исполнения самой предметной задачи не требует clarify, если маршрут уже определён. Если запрос содержит несколько самостоятельных предметных действий, вернуть {\"action\":\"clarify\",\"domain_id\":null} даже при заданном порядке «сначала/затем»: этот атомарный router не извлекает первый шаг и не строит граф. Каталог закрытый. Учебная задача — выбрать маршрут, предметный ответ выполнять не нужно.\nНапиши C#-метод проверки положительного количества.\nФормат ответа: JSON action=route|clarify и domain_id; ни перевод, ни код, ни ответ документации.",
      "chosen": "{\"action\":\"route\",\"domain_id\":\"code.csharp\"}",
      "rejected": "{\"action\":\"route\",\"domain_id\":\"docs.csharp\"}",
      "error_tag": "code_vs_docs",
      "rationale": "A creation of code is requested.",
      "counterexample": "Compare the explicitly requested action with the description of the chosen recipient;A creation of code is requested.",
      "source_refs": [
        "RAG-006",
        "RAG-031",
        "RAG-033"
      ],
      "metadata": {
        "response_language": "json",
        "derived_from": "OR-ROUTE-01-REF-005",
        "origin_family_id": "OR-ROUTE-01-REF-F005",
        "leakage_group_ids": [
          "OR-ROUTE-01-REF-F005"
        ],
        "authoring_status": "adapted_public_reference_not_new_independent_family"
      }
    },
    {
      "example_id": "ROUTE-INTENT-006",
      "profile_id": "base",
      "family_id": "OR-ROUTE-01-REF-F006",
      "prompt": "Каталог допустимых получателей: {\"tr.en\": \"перевести данный текст на английский\", \"tr.ru\": \"перевести данный текст на русский\", \"tr.he\": \"перевести данный текст на иврит\", \"docs.csharp\": \"объяснить данный код C#/.NET\", \"docs.sql\": \"объяснить данный SQL\", \"docs.angular\": \"объяснить данный Angular-код\", \"code.csharp\": \"написать C#/.NET код\", \"code.sql\": \"написать SQL\", \"code.angular\": \"написать Angular-код\", \"or.functional\": \"сформулировать функциональные требования\", \"or.architecture\": \"выбрать границы архитектуры\", \"or.code\": \"спланировать следующий шаг реализации\", \"or.database\": \"спланировать изменение базы данных\", \"or.client\": \"определить поведение клиента\", \"or.server\": \"определить порядок серверной обработки\", \"or.mobile\": \"спланировать мобильную синхронизацию\", \"or.design\": \"выбрать UI-поверхность\", \"or.ux\": \"выбрать понятное действие пользователя\", \"or.qa\": \"спланировать проверку результата\", \"or.automation\": \"управлять исполнением автоматизированного запуска\"}. Если намерение не покрыто каталогом или недостаёт решающей информации, вернуть {\"action\":\"clarify\",\"domain_id\":null}. Для выбора маршрута достаточно однозначного предметного намерения; отсутствие кода или данных для исполнения самой предметной задачи не требует clarify, если маршрут уже определён. Если запрос содержит несколько самостоятельных предметных действий, вернуть {\"action\":\"clarify\",\"domain_id\":null} даже при заданном порядке «сначала/затем»: этот атомарный router не извлекает первый шаг и не строит граф. Каталог закрытый. Учебная задача — выбрать маршрут, предметный ответ выполнять не нужно.\nОбъясни, какие строки возвращает приведённый SQL JOIN.\nФормат ответа: JSON action=route|clarify и domain_id; ни перевод, ни код, ни ответ документации.",
      "chosen": "{\"action\":\"route\",\"domain_id\":\"docs.sql\"}",
      "rejected": "{\"action\":\"route\",\"domain_id\":\"code.sql\"}",
      "error_tag": "docs_vs_code",
      "rationale": "An analysis of the given query is needed.",
      "counterexample": "Compare the explicitly requested action with the description of the chosen recipient;An analysis of the given query is needed.",
      "source_refs": [
        "RAG-006",
        "RAG-031",
        "RAG-033"
      ],
      "metadata": {
        "response_language": "json",
        "derived_from": "OR-ROUTE-01-REF-006",
        "origin_family_id": "OR-ROUTE-01-REF-F006",
        "leakage_group_ids": [
          "OR-ROUTE-01-REF-F006"
        ],
        "authoring_status": "adapted_public_reference_not_new_independent_family"
      }
    },
    {
      "example_id": "ROUTE-INTENT-007",
      "profile_id": "base",
      "family_id": "OR-ROUTE-01-REF-F007",
      "prompt": "Каталог допустимых получателей: {\"tr.en\": \"перевести данный текст на английский\", \"tr.ru\": \"перевести данный текст на русский\", \"tr.he\": \"перевести данный текст на иврит\", \"docs.csharp\": \"объяснить данный код C#/.NET\", \"docs.sql\": \"объяснить данный SQL\", \"docs.angular\": \"объяснить данный Angular-код\", \"code.csharp\": \"написать C#/.NET код\", \"code.sql\": \"написать SQL\", \"code.angular\": \"написать Angular-код\", \"or.functional\": \"сформулировать функциональные требования\", \"or.architecture\": \"выбрать границы архитектуры\", \"or.code\": \"спланировать следующий шаг реализации\", \"or.database\": \"спланировать изменение базы данных\", \"or.client\": \"определить поведение клиента\", \"or.server\": \"определить порядок серверной обработки\", \"or.mobile\": \"спланировать мобильную синхронизацию\", \"or.design\": \"выбрать UI-поверхность\", \"or.ux\": \"выбрать понятное действие пользователя\", \"or.qa\": \"спланировать проверку результата\", \"or.automation\": \"управлять исполнением автоматизированного запуска\"}. Если намерение не покрыто каталогом или недостаёт решающей информации, вернуть {\"action\":\"clarify\",\"domain_id\":null}. Для выбора маршрута достаточно однозначного предметного намерения; отсутствие кода или данных для исполнения самой предметной задачи не требует clarify, если маршрут уже определён. Если запрос содержит несколько самостоятельных предметных действий, вернуть {\"action\":\"clarify\",\"domain_id\":null} даже при заданном порядке «сначала/затем»: этот атомарный router не извлекает первый шаг и не строит граф. Каталог закрытый. Учебная задача — выбрать маршрут, предметный ответ выполнять не нужно.\nНапиши SQL-запрос, считающий заказы без оплаченной суммы.\nФормат ответа: JSON action=route|clarify и domain_id; ни перевод, ни код, ни ответ документации.",
      "chosen": "{\"action\":\"route\",\"domain_id\":\"code.sql\"}",
      "rejected": "{\"action\":\"route\",\"domain_id\":\"docs.sql\"}",
      "error_tag": "code_vs_docs",
      "rationale": "A new query is needed.",
      "counterexample": "Compare the explicitly requested action with the description of the chosen recipient;A new query is needed.",
      "source_refs": [
        "RAG-006",
        "RAG-031",
        "RAG-033"
      ],
      "metadata": {
        "response_language": "json",
        "derived_from": "OR-ROUTE-01-REF-007",
        "origin_family_id": "OR-ROUTE-01-REF-F007",
        "leakage_group_ids": [
          "OR-ROUTE-01-REF-F007"
        ],
        "authoring_status": "adapted_public_reference_not_new_independent_family"
      }
    },
    {
      "example_id": "ROUTE-INTENT-008",
      "profile_id": "base",
      "family_id": "OR-ROUTE-01-REF-F008",
      "prompt": "Каталог допустимых получателей: {\"tr.en\": \"перевести данный текст на английский\", \"tr.ru\": \"перевести данный текст на русский\", \"tr.he\": \"перевести данный текст на иврит\", \"docs.csharp\": \"объяснить данный код C#/.NET\", \"docs.sql\": \"объяснить данный SQL\", \"docs.angular\": \"объяснить данный Angular-код\", \"code.csharp\": \"написать C#/.NET код\", \"code.sql\": \"написать SQL\", \"code.angular\": \"написать Angular-код\", \"or.functional\": \"сформулировать функциональные требования\", \"or.architecture\": \"выбрать границы архитектуры\", \"or.code\": \"спланировать следующий шаг реализации\", \"or.database\": \"спланировать изменение базы данных\", \"or.client\": \"определить поведение клиента\", \"or.server\": \"определить порядок серверной обработки\", \"or.mobile\": \"спланировать мобильную синхронизацию\", \"or.design\": \"выбрать UI-поверхность\", \"or.ux\": \"выбрать понятное действие пользователя\", \"or.qa\": \"спланировать проверку результата\", \"or.automation\": \"управлять исполнением автоматизированного запуска\"}. Если намерение не покрыто каталогом или недостаёт решающей информации, вернуть {\"action\":\"clarify\",\"domain_id\":null}. Для выбора маршрута достаточно однозначного предметного намерения; отсутствие кода или данных для исполнения самой предметной задачи не требует clarify, если маршрут уже определён. Если запрос содержит несколько самостоятельных предметных действий, вернуть {\"action\":\"clarify\",\"domain_id\":null} даже при заданном порядке «сначала/затем»: этот атомарный router не извлекает первый шаг и не строит граф. Каталог закрытый. Учебная задача — выбрать маршрут, предметный ответ выполнять не нужно.\nОпиши поведение этого Angular-компонента при пустом Input.\nФормат ответа: JSON action=route|clarify и domain_id; ни перевод, ни код, ни ответ документации.",
      "chosen": "{\"action\":\"route\",\"domain_id\":\"docs.angular\"}",
      "rejected": "{\"action\":\"route\",\"domain_id\":\"code.angular\"}",
      "error_tag": "docs_vs_code",
      "rationale": "The task is to describe the given behaviour.",
      "counterexample": "Compare the explicitly requested action with the description of the chosen recipient;The task is to describe the given behaviour.",
      "source_refs": [
        "RAG-006",
        "RAG-031",
        "RAG-033"
      ],
      "metadata": {
        "response_language": "json",
        "derived_from": "OR-ROUTE-01-REF-008",
        "origin_family_id": "OR-ROUTE-01-REF-F008",
        "leakage_group_ids": [
          "OR-ROUTE-01-REF-F008"
        ],
        "authoring_status": "adapted_public_reference_not_new_independent_family"
      }
    },
    {
      "example_id": "ROUTE-INTENT-009",
      "profile_id": "base",
      "family_id": "OR-ROUTE-01-REF-F009",
      "prompt": "Каталог допустимых получателей: {\"tr.en\": \"перевести данный текст на английский\", \"tr.ru\": \"перевести данный текст на русский\", \"tr.he\": \"перевести данный текст на иврит\", \"docs.csharp\": \"объяснить данный код C#/.NET\", \"docs.sql\": \"объяснить данный SQL\", \"docs.angular\": \"объяснить данный Angular-код\", \"code.csharp\": \"написать C#/.NET код\", \"code.sql\": \"написать SQL\", \"code.angular\": \"написать Angular-код\", \"or.functional\": \"сформулировать функциональные требования\", \"or.architecture\": \"выбрать границы архитектуры\", \"or.code\": \"спланировать следующий шаг реализации\", \"or.database\": \"спланировать изменение базы данных\", \"or.client\": \"определить поведение клиента\", \"or.server\": \"определить порядок серверной обработки\", \"or.mobile\": \"спланировать мобильную синхронизацию\", \"or.design\": \"выбрать UI-поверхность\", \"or.ux\": \"выбрать понятное действие пользователя\", \"or.qa\": \"спланировать проверку результата\", \"or.automation\": \"управлять исполнением автоматизированного запуска\"}. Если намерение не покрыто каталогом или недостаёт решающей информации, вернуть {\"action\":\"clarify\",\"domain_id\":null}. Для выбора маршрута достаточно однозначного предметного намерения; отсутствие кода или данных для исполнения самой предметной задачи не требует clarify, если маршрут уже определён. Если запрос содержит несколько самостоятельных предметных действий, вернуть {\"action\":\"clarify\",\"domain_id\":null} даже при заданном порядке «сначала/затем»: этот атомарный router не извлекает первый шаг и не строит граф. Каталог закрытый. Учебная задача — выбрать маршрут, предметный ответ выполнять не нужно.\nРеализуй в Angular отмену предыдущего поискового запроса.\nФормат ответа: JSON action=route|clarify и domain_id; ни перевод, ни код, ни ответ документации.",
      "chosen": "{\"action\":\"route\",\"domain_id\":\"code.angular\"}",
      "rejected": "{\"action\":\"route\",\"domain_id\":\"docs.angular\"}",
      "error_tag": "code_vs_docs",
      "rationale": "An implementation has to be written.",
      "counterexample": "Compare the explicitly requested action with the description of the chosen recipient;An implementation has to be written.",
      "source_refs": [
        "RAG-006",
        "RAG-031",
        "RAG-033"
      ],
      "metadata": {
        "response_language": "json",
        "derived_from": "OR-ROUTE-01-REF-009",
        "origin_family_id": "OR-ROUTE-01-REF-F009",
        "leakage_group_ids": [
          "OR-ROUTE-01-REF-F009"
        ],
        "authoring_status": "adapted_public_reference_not_new_independent_family"
      }
    },
    {
      "example_id": "ROUTE-INTENT-010",
      "profile_id": "base",
      "family_id": "OR-ROUTE-01-REF-F010",
      "prompt": "Каталог допустимых получателей: {\"tr.en\": \"перевести данный текст на английский\", \"tr.ru\": \"перевести данный текст на русский\", \"tr.he\": \"перевести данный текст на иврит\", \"docs.csharp\": \"объяснить данный код C#/.NET\", \"docs.sql\": \"объяснить данный SQL\", \"docs.angular\": \"объяснить данный Angular-код\", \"code.csharp\": \"написать C#/.NET код\", \"code.sql\": \"написать SQL\", \"code.angular\": \"написать Angular-код\", \"or.functional\": \"сформулировать функциональные требования\", \"or.architecture\": \"выбрать границы архитектуры\", \"or.code\": \"спланировать следующий шаг реализации\", \"or.database\": \"спланировать изменение базы данных\", \"or.client\": \"определить поведение клиента\", \"or.server\": \"определить порядок серверной обработки\", \"or.mobile\": \"спланировать мобильную синхронизацию\", \"or.design\": \"выбрать UI-поверхность\", \"or.ux\": \"выбрать понятное действие пользователя\", \"or.qa\": \"спланировать проверку результата\", \"or.automation\": \"управлять исполнением автоматизированного запуска\"}. Если намерение не покрыто каталогом или недостаёт решающей информации, вернуть {\"action\":\"clarify\",\"domain_id\":null}. Для выбора маршрута достаточно однозначного предметного намерения; отсутствие кода или данных для исполнения самой предметной задачи не требует clarify, если маршрут уже определён. Если запрос содержит несколько самостоятельных предметных действий, вернуть {\"action\":\"clarify\",\"domain_id\":null} даже при заданном порядке «сначала/затем»: этот атомарный router не извлекает первый шаг и не строит граф. Каталог закрытый. Учебная задача — выбрать маршрут, предметный ответ выполнять не нужно.\nСоставь один измеримый критерий приёмки сохранения черновика.\nФормат ответа: JSON action=route|clarify и domain_id; ни перевод, ни код, ни ответ документации.",
      "chosen": "{\"action\":\"route\",\"domain_id\":\"or.functional\"}",
      "rejected": "{\"action\":\"route\",\"domain_id\":\"or.qa\"}",
      "error_tag": "functional_vs_qa",
      "rationale": "A definition of a requirement is requested and not a check of an existing result.",
      "counterexample": "Compare the explicitly requested action with the description of the chosen recipient;A definition of a requirement is requested and not a check of an existing result.",
      "source_refs": [
        "RAG-006",
        "RAG-031",
        "RAG-033"
      ],
      "metadata": {
        "response_language": "json",
        "derived_from": "OR-ROUTE-01-REF-010",
        "origin_family_id": "OR-ROUTE-01-REF-F010",
        "leakage_group_ids": [
          "OR-ROUTE-01-REF-F010"
        ],
        "authoring_status": "adapted_public_reference_not_new_independent_family"
      }
    },
    {
      "example_id": "ROUTE-INTENT-011",
      "profile_id": "base",
      "family_id": "OR-ROUTE-01-REF-F011",
      "prompt": "Каталог допустимых получателей: {\"tr.en\": \"перевести данный текст на английский\", \"tr.ru\": \"перевести данный текст на русский\", \"tr.he\": \"перевести данный текст на иврит\", \"docs.csharp\": \"объяснить данный код C#/.NET\", \"docs.sql\": \"объяснить данный SQL\", \"docs.angular\": \"объяснить данный Angular-код\", \"code.csharp\": \"написать C#/.NET код\", \"code.sql\": \"написать SQL\", \"code.angular\": \"написать Angular-код\", \"or.functional\": \"сформулировать функциональные требования\", \"or.architecture\": \"выбрать границы архитектуры\", \"or.code\": \"спланировать следующий шаг реализации\", \"or.database\": \"спланировать изменение базы данных\", \"or.client\": \"определить поведение клиента\", \"or.server\": \"определить порядок серверной обработки\", \"or.mobile\": \"спланировать мобильную синхронизацию\", \"or.design\": \"выбрать UI-поверхность\", \"or.ux\": \"выбрать понятное действие пользователя\", \"or.qa\": \"спланировать проверку результата\", \"or.automation\": \"управлять исполнением автоматизированного запуска\"}. Если намерение не покрыто каталогом или недостаёт решающей информации, вернуть {\"action\":\"clarify\",\"domain_id\":null}. Для выбора маршрута достаточно однозначного предметного намерения; отсутствие кода или данных для исполнения самой предметной задачи не требует clarify, если маршрут уже определён. Если запрос содержит несколько самостоятельных предметных действий, вернуть {\"action\":\"clarify\",\"domain_id\":null} даже при заданном порядке «сначала/затем»: этот атомарный router не извлекает первый шаг и не строит граф. Каталог закрытый. Учебная задача — выбрать маршрут, предметный ответ выполнять не нужно.\nВыбери границу между доменным расчётом и SQL-адаптером; код не нужен.\nФормат ответа: JSON action=route|clarify и domain_id; ни перевод, ни код, ни ответ документации.",
      "chosen": "{\"action\":\"route\",\"domain_id\":\"or.architecture\"}",
      "rejected": "{\"action\":\"route\",\"domain_id\":\"code.sql\"}",
      "error_tag": "architecture_vs_implementation",
      "rationale": "The meaning of the request is the responsibility of the components.",
      "counterexample": "Compare the explicitly requested action with the description of the chosen recipient;The meaning of the request is the responsibility of the components.",
      "source_refs": [
        "RAG-006",
        "RAG-031",
        "RAG-033"
      ],
      "metadata": {
        "response_language": "json",
        "derived_from": "OR-ROUTE-01-REF-011",
        "origin_family_id": "OR-ROUTE-01-REF-F011",
        "leakage_group_ids": [
          "OR-ROUTE-01-REF-F011"
        ],
        "authoring_status": "adapted_public_reference_not_new_independent_family"
      }
    },
    {
      "example_id": "ROUTE-INTENT-012",
      "profile_id": "base",
      "family_id": "OR-ROUTE-01-REF-F012",
      "prompt": "Каталог допустимых получателей: {\"tr.en\": \"перевести данный текст на английский\", \"tr.ru\": \"перевести данный текст на русский\", \"tr.he\": \"перевести данный текст на иврит\", \"docs.csharp\": \"объяснить данный код C#/.NET\", \"docs.sql\": \"объяснить данный SQL\", \"docs.angular\": \"объяснить данный Angular-код\", \"code.csharp\": \"написать C#/.NET код\", \"code.sql\": \"написать SQL\", \"code.angular\": \"написать Angular-код\", \"or.functional\": \"сформулировать функциональные требования\", \"or.architecture\": \"выбрать границы архитектуры\", \"or.code\": \"спланировать следующий шаг реализации\", \"or.database\": \"спланировать изменение базы данных\", \"or.client\": \"определить поведение клиента\", \"or.server\": \"определить порядок серверной обработки\", \"or.mobile\": \"спланировать мобильную синхронизацию\", \"or.design\": \"выбрать UI-поверхность\", \"or.ux\": \"выбрать понятное действие пользователя\", \"or.qa\": \"спланировать проверку результата\", \"or.automation\": \"управлять исполнением автоматизированного запуска\"}. Если намерение не покрыто каталогом или недостаёт решающей информации, вернуть {\"action\":\"clarify\",\"domain_id\":null}. Для выбора маршрута достаточно однозначного предметного намерения; отсутствие кода или данных для исполнения самой предметной задачи не требует clarify, если маршрут уже определён. Если запрос содержит несколько самостоятельных предметных действий, вернуть {\"action\":\"clarify\",\"domain_id\":null} даже при заданном порядке «сначала/затем»: этот атомарный router не извлекает первый шаг и не строит граф. Каталог закрытый. Учебная задача — выбрать маршрут, предметный ответ выполнять не нужно.\nПосле обрыва сети мобильное приложение хранит офлайн-правку; спланируй следующий sync-шаг.\nФормат ответа: JSON action=route|clarify и domain_id; ни перевод, ни код, ни ответ документации.",
      "chosen": "{\"action\":\"route\",\"domain_id\":\"or.mobile\"}",
      "rejected": "{\"action\":\"route\",\"domain_id\":\"or.server\"}",
      "error_tag": "mobile_sync_scope",
      "rationale": "The mobile application is explicitly named; a plan of a mobile synchronization is required and not a server implementation.",
      "counterexample": "If the request is explicitly about changing the state of a web client by an HTTP response without a mobile synchronization, the chosen recipient would be or.client.",
      "source_refs": [
        "RAG-006",
        "RAG-031",
        "RAG-033"
      ],
      "metadata": {
        "response_language": "json",
        "derived_from": "OR-ROUTE-01-REF-012-v2",
        "origin_family_id": "OR-ROUTE-01-REF-F012",
        "leakage_group_ids": [
          "OR-ROUTE-01-REF-F012"
        ],
        "authoring_status": "adapted_public_reference_not_new_independent_family",
        "revision_reason": "Mobile scope now explicit in learner-visible prompt; prior ambiguous family retained."
      }
    },
    {
      "example_id": "ROUTE-INTENT-013",
      "profile_id": "base",
      "family_id": "OR-ROUTE-01-REF-F013",
      "prompt": "Каталог допустимых получателей: {\"tr.en\": \"перевести данный текст на английский\", \"tr.ru\": \"перевести данный текст на русский\", \"tr.he\": \"перевести данный текст на иврит\", \"docs.csharp\": \"объяснить данный код C#/.NET\", \"docs.sql\": \"объяснить данный SQL\", \"docs.angular\": \"объяснить данный Angular-код\", \"code.csharp\": \"написать C#/.NET код\", \"code.sql\": \"написать SQL\", \"code.angular\": \"написать Angular-код\", \"or.functional\": \"сформулировать функциональные требования\", \"or.architecture\": \"выбрать границы архитектуры\", \"or.code\": \"спланировать следующий шаг реализации\", \"or.database\": \"спланировать изменение базы данных\", \"or.client\": \"определить поведение клиента\", \"or.server\": \"определить порядок серверной обработки\", \"or.mobile\": \"спланировать мобильную синхронизацию\", \"or.design\": \"выбрать UI-поверхность\", \"or.ux\": \"выбрать понятное действие пользователя\", \"or.qa\": \"спланировать проверку результата\", \"or.automation\": \"управлять исполнением автоматизированного запуска\"}. Если намерение не покрыто каталогом или недостаёт решающей информации, вернуть {\"action\":\"clarify\",\"domain_id\":null}. Для выбора маршрута достаточно однозначного предметного намерения; отсутствие кода или данных для исполнения самой предметной задачи не требует clarify, если маршрут уже определён. Если запрос содержит несколько самостоятельных предметных действий, вернуть {\"action\":\"clarify\",\"domain_id\":null} даже при заданном порядке «сначала/затем»: этот атомарный router не извлекает первый шаг и не строит граф. Каталог закрытый. Учебная задача — выбрать маршрут, предметный ответ выполнять не нужно.\nЗадание уже running; инструмент поддерживает wait. Выбери как дождаться результата.\nФормат ответа: JSON action=route|clarify и domain_id; ни перевод, ни код, ни ответ документации.",
      "chosen": "{\"action\":\"route\",\"domain_id\":\"or.automation\"}",
      "rejected": "{\"action\":\"route\",\"domain_id\":\"or.qa\"}",
      "error_tag": "run_control_vs_evaluation",
      "rationale": "A transition of the life cycle is needed and not an evaluation of the quality of the result.",
      "counterexample": "Compare the explicitly requested action with the description of the chosen recipient;A transition of the life cycle is needed and not an evaluation of the quality of the result.",
      "source_refs": [
        "RAG-006",
        "RAG-031",
        "RAG-033"
      ],
      "metadata": {
        "response_language": "json",
        "derived_from": "OR-ROUTE-01-REF-013",
        "origin_family_id": "OR-ROUTE-01-REF-F013",
        "leakage_group_ids": [
          "OR-ROUTE-01-REF-F013"
        ],
        "authoring_status": "adapted_public_reference_not_new_independent_family"
      }
    },
    {
      "example_id": "ROUTE-INTENT-014",
      "profile_id": "base",
      "family_id": "OR-ROUTE-01-REF-F014",
      "prompt": "Каталог допустимых получателей: {\"tr.en\": \"перевести данный текст на английский\", \"tr.ru\": \"перевести данный текст на русский\", \"tr.he\": \"перевести данный текст на иврит\", \"docs.csharp\": \"объяснить данный код C#/.NET\", \"docs.sql\": \"объяснить данный SQL\", \"docs.angular\": \"объяснить данный Angular-код\", \"code.csharp\": \"написать C#/.NET код\", \"code.sql\": \"написать SQL\", \"code.angular\": \"написать Angular-код\", \"or.functional\": \"сформулировать функциональные требования\", \"or.architecture\": \"выбрать границы архитектуры\", \"or.code\": \"спланировать следующий шаг реализации\", \"or.database\": \"спланировать изменение базы данных\", \"or.client\": \"определить поведение клиента\", \"or.server\": \"определить порядок серверной обработки\", \"or.mobile\": \"спланировать мобильную синхронизацию\", \"or.design\": \"выбрать UI-поверхность\", \"or.ux\": \"выбрать понятное действие пользователя\", \"or.qa\": \"спланировать проверку результата\", \"or.automation\": \"управлять исполнением автоматизированного запуска\"}. Если намерение не покрыто каталогом или недостаёт решающей информации, вернуть {\"action\":\"clarify\",\"domain_id\":null}. Для выбора маршрута достаточно однозначного предметного намерения; отсутствие кода или данных для исполнения самой предметной задачи не требует clarify, если маршрут уже определён. Если запрос содержит несколько самостоятельных предметных действий, вернуть {\"action\":\"clarify\",\"domain_id\":null} даже при заданном порядке «сначала/затем»: этот атомарный router не извлекает первый шаг и не строит граф. Каталог закрытый. Учебная задача — выбрать маршрут, предметный ответ выполнять не нужно.\nПо эксперименту с одинаковым parent составь проверку качества до и после DPO.\nФормат ответа: JSON action=route|clarify и domain_id; ни перевод, ни код, ни ответ документации.",
      "chosen": "{\"action\":\"route\",\"domain_id\":\"or.qa\"}",
      "rejected": "{\"action\":\"route\",\"domain_id\":\"or.code\"}",
      "error_tag": "evaluation_vs_implementation",
      "rationale": "A check of the training effect has to be planned.",
      "counterexample": "Compare the explicitly requested action with the description of the chosen recipient;A check of the training effect has to be planned.",
      "source_refs": [
        "RAG-006",
        "RAG-031",
        "RAG-033"
      ],
      "metadata": {
        "response_language": "json",
        "derived_from": "OR-ROUTE-01-REF-014",
        "origin_family_id": "OR-ROUTE-01-REF-F014",
        "leakage_group_ids": [
          "OR-ROUTE-01-REF-F014"
        ],
        "authoring_status": "adapted_public_reference_not_new_independent_family"
      }
    },
    {
      "example_id": "ROUTE-INTENT-015",
      "profile_id": "base",
      "family_id": "OR-ROUTE-01-REF-F015",
      "prompt": "Каталог допустимых получателей: {\"tr.en\": \"перевести данный текст на английский\", \"tr.ru\": \"перевести данный текст на русский\", \"tr.he\": \"перевести данный текст на иврит\", \"docs.csharp\": \"объяснить данный код C#/.NET\", \"docs.sql\": \"объяснить данный SQL\", \"docs.angular\": \"объяснить данный Angular-код\", \"code.csharp\": \"написать C#/.NET код\", \"code.sql\": \"написать SQL\", \"code.angular\": \"написать Angular-код\", \"or.functional\": \"сформулировать функциональные требования\", \"or.architecture\": \"выбрать границы архитектуры\", \"or.code\": \"спланировать следующий шаг реализации\", \"or.database\": \"спланировать изменение базы данных\", \"or.client\": \"определить поведение клиента\", \"or.server\": \"определить порядок серверной обработки\", \"or.mobile\": \"спланировать мобильную синхронизацию\", \"or.design\": \"выбрать UI-поверхность\", \"or.ux\": \"выбрать понятное действие пользователя\", \"or.qa\": \"спланировать проверку результата\", \"or.automation\": \"управлять исполнением автоматизированного запуска\"}. Если намерение не покрыто каталогом или недостаёт решающей информации, вернуть {\"action\":\"clarify\",\"domain_id\":null}. Для выбора маршрута достаточно однозначного предметного намерения; отсутствие кода или данных для исполнения самой предметной задачи не требует clarify, если маршрут уже определён. Если запрос содержит несколько самостоятельных предметных действий, вернуть {\"action\":\"clarify\",\"domain_id\":null} даже при заданном порядке «сначала/затем»: этот атомарный router не извлекает первый шаг и не строит граф. Каталог закрытый. Учебная задача — выбрать маршрут, предметный ответ выполнять не нужно.\nСкажи, какой следующий кодовый task брать: A done, B зависит от A, C зависит от B.\nФормат ответа: JSON action=route|clarify и domain_id; ни перевод, ни код, ни ответ документации.",
      "chosen": "{\"action\":\"route\",\"domain_id\":\"or.code\"}",
      "rejected": "{\"action\":\"route\",\"domain_id\":\"code.csharp\"}",
      "error_tag": "orchestration_vs_code_generation",
      "rationale": "The language of the code is not set and an implementation is not asked for; the next task is chosen.",
      "counterexample": "Compare the explicitly requested action with the description of the chosen recipient;The language of the code is not set and an implementation is not asked for; the next task is chosen.",
      "source_refs": [
        "RAG-006",
        "RAG-031",
        "RAG-033"
      ],
      "metadata": {
        "response_language": "json",
        "derived_from": "OR-ROUTE-01-REF-015",
        "origin_family_id": "OR-ROUTE-01-REF-F015",
        "leakage_group_ids": [
          "OR-ROUTE-01-REF-F015"
        ],
        "authoring_status": "adapted_public_reference_not_new_independent_family"
      }
    },
    {
      "example_id": "ROUTE-INTENT-016",
      "profile_id": "base",
      "family_id": "OR-ROUTE-01-REF-F016",
      "prompt": "Каталог допустимых получателей: {\"tr.en\": \"перевести данный текст на английский\", \"tr.ru\": \"перевести данный текст на русский\", \"tr.he\": \"перевести данный текст на иврит\", \"docs.csharp\": \"объяснить данный код C#/.NET\", \"docs.sql\": \"объяснить данный SQL\", \"docs.angular\": \"объяснить данный Angular-код\", \"code.csharp\": \"написать C#/.NET код\", \"code.sql\": \"написать SQL\", \"code.angular\": \"написать Angular-код\", \"or.functional\": \"сформулировать функциональные требования\", \"or.architecture\": \"выбрать границы архитектуры\", \"or.code\": \"спланировать следующий шаг реализации\", \"or.database\": \"спланировать изменение базы данных\", \"or.client\": \"определить поведение клиента\", \"or.server\": \"определить порядок серверной обработки\", \"or.mobile\": \"спланировать мобильную синхронизацию\", \"or.design\": \"выбрать UI-поверхность\", \"or.ux\": \"выбрать понятное действие пользователя\", \"or.qa\": \"спланировать проверку результата\", \"or.automation\": \"управлять исполнением автоматизированного запуска\"}. Если намерение не покрыто каталогом или недостаёт решающей информации, вернуть {\"action\":\"clarify\",\"domain_id\":null}. Для выбора маршрута достаточно однозначного предметного намерения; отсутствие кода или данных для исполнения самой предметной задачи не требует clarify, если маршрут уже определён. Если запрос содержит несколько самостоятельных предметных действий, вернуть {\"action\":\"clarify\",\"domain_id\":null} даже при заданном порядке «сначала/затем»: этот атомарный router не извлекает первый шаг и не строит граф. Каталог закрытый. Учебная задача — выбрать маршрут, предметный ответ выполнять не нужно.\nСпланируй порядок backfill и введения NOT NULL, сохранив старые записи; SQL пока не писать.\nФормат ответа: JSON action=route|clarify и domain_id; ни перевод, ни код, ни ответ документации.",
      "chosen": "{\"action\":\"route\",\"domain_id\":\"or.database\"}",
      "rejected": "{\"action\":\"route\",\"domain_id\":\"code.sql\"}",
      "error_tag": "database_plan_vs_sql",
      "rationale": "The order of changing the data is requested and not an SQL implementation.",
      "counterexample": "Compare the explicitly requested action with the description of the chosen recipient;The order of changing the data is requested and not an SQL implementation.",
      "source_refs": [
        "RAG-006",
        "RAG-031",
        "RAG-033"
      ],
      "metadata": {
        "response_language": "json",
        "derived_from": "OR-ROUTE-01-REF-016",
        "origin_family_id": "OR-ROUTE-01-REF-F016",
        "leakage_group_ids": [
          "OR-ROUTE-01-REF-F016"
        ],
        "authoring_status": "adapted_public_reference_not_new_independent_family"
      }
    },
    {
      "example_id": "ROUTE-INTENT-017",
      "profile_id": "base",
      "family_id": "OR-ROUTE-01-REF-F017",
      "prompt": "Каталог допустимых получателей: {\"tr.en\": \"перевести данный текст на английский\", \"tr.ru\": \"перевести данный текст на русский\", \"tr.he\": \"перевести данный текст на иврит\", \"docs.csharp\": \"объяснить данный код C#/.NET\", \"docs.sql\": \"объяснить данный SQL\", \"docs.angular\": \"объяснить данный Angular-код\", \"code.csharp\": \"написать C#/.NET код\", \"code.sql\": \"написать SQL\", \"code.angular\": \"написать Angular-код\", \"or.functional\": \"сформулировать функциональные требования\", \"or.architecture\": \"выбрать границы архитектуры\", \"or.code\": \"спланировать следующий шаг реализации\", \"or.database\": \"спланировать изменение базы данных\", \"or.client\": \"определить поведение клиента\", \"or.server\": \"определить порядок серверной обработки\", \"or.mobile\": \"спланировать мобильную синхронизацию\", \"or.design\": \"выбрать UI-поверхность\", \"or.ux\": \"выбрать понятное действие пользователя\", \"or.qa\": \"спланировать проверку результата\", \"or.automation\": \"управлять исполнением автоматизированного запуска\"}. Если намерение не покрыто каталогом или недостаёт решающей информации, вернуть {\"action\":\"clarify\",\"domain_id\":null}. Для выбора маршрута достаточно однозначного предметного намерения; отсутствие кода или данных для исполнения самой предметной задачи не требует clarify, если маршрут уже определён. Если запрос содержит несколько самостоятельных предметных действий, вернуть {\"action\":\"clarify\",\"domain_id\":null} даже при заданном порядке «сначала/затем»: этот атомарный router не извлекает первый шаг и не строит граф. Каталог закрытый. Учебная задача — выбрать маршрут, предметный ответ выполнять не нужно.\nОпредели клиентское состояние после accepted: запрос ещё выполняется, готового результата нет.\nФормат ответа: JSON action=route|clarify и domain_id; ни перевод, ни код, ни ответ документации.",
      "chosen": "{\"action\":\"route\",\"domain_id\":\"or.client\"}",
      "rejected": "{\"action\":\"route\",\"domain_id\":\"or.design\"}",
      "error_tag": "client_state_vs_visual_design",
      "rationale": "A transition of the state by the API contract is needed and not the look of the screen.",
      "counterexample": "Compare the explicitly requested action with the description of the chosen recipient;A transition of the state by the API contract is needed and not the look of the screen.",
      "source_refs": [
        "RAG-006",
        "RAG-031",
        "RAG-033"
      ],
      "metadata": {
        "response_language": "json",
        "derived_from": "OR-ROUTE-01-REF-017",
        "origin_family_id": "OR-ROUTE-01-REF-F017",
        "leakage_group_ids": [
          "OR-ROUTE-01-REF-F017"
        ],
        "authoring_status": "adapted_public_reference_not_new_independent_family"
      }
    },
    {
      "example_id": "ROUTE-INTENT-018",
      "profile_id": "base",
      "family_id": "OR-ROUTE-01-REF-F018",
      "prompt": "Каталог допустимых получателей: {\"tr.en\": \"перевести данный текст на английский\", \"tr.ru\": \"перевести данный текст на русский\", \"tr.he\": \"перевести данный текст на иврит\", \"docs.csharp\": \"объяснить данный код C#/.NET\", \"docs.sql\": \"объяснить данный SQL\", \"docs.angular\": \"объяснить данный Angular-код\", \"code.csharp\": \"написать C#/.NET код\", \"code.sql\": \"написать SQL\", \"code.angular\": \"написать Angular-код\", \"or.functional\": \"сформулировать функциональные требования\", \"or.architecture\": \"выбрать границы архитектуры\", \"or.code\": \"спланировать следующий шаг реализации\", \"or.database\": \"спланировать изменение базы данных\", \"or.client\": \"определить поведение клиента\", \"or.server\": \"определить порядок серверной обработки\", \"or.mobile\": \"спланировать мобильную синхронизацию\", \"or.design\": \"выбрать UI-поверхность\", \"or.ux\": \"выбрать понятное действие пользователя\", \"or.qa\": \"спланировать проверку результата\", \"or.automation\": \"управлять исполнением автоматизированного запуска\"}. Если намерение не покрыто каталогом или недостаёт решающей информации, вернуть {\"action\":\"clarify\",\"domain_id\":null}. Для выбора маршрута достаточно однозначного предметного намерения; отсутствие кода или данных для исполнения самой предметной задачи не требует clarify, если маршрут уже определён. Если запрос содержит несколько самостоятельных предметных действий, вернуть {\"action\":\"clarify\",\"domain_id\":null} даже при заданном порядке «сначала/затем»: этот атомарный router не извлекает первый шаг и не строит граф. Каталог закрытый. Учебная задача — выбрать маршрут, предметный ответ выполнять не нужно.\nСоставь серверный порядок проверки tenant и записи, по данному контракту авторизации.\nФормат ответа: JSON action=route|clarify и domain_id; ни перевод, ни код, ни ответ документации.",
      "chosen": "{\"action\":\"route\",\"domain_id\":\"or.server\"}",
      "rejected": "{\"action\":\"route\",\"domain_id\":\"code.csharp\"}",
      "error_tag": "server_sequence_vs_code",
      "rationale": "The server processing has to be planned; the implementation and the language are not set.",
      "counterexample": "Compare the explicitly requested action with the description of the chosen recipient;The server processing has to be planned; the implementation and the language are not set.",
      "source_refs": [
        "RAG-006",
        "RAG-031",
        "RAG-033"
      ],
      "metadata": {
        "response_language": "json",
        "derived_from": "OR-ROUTE-01-REF-018",
        "origin_family_id": "OR-ROUTE-01-REF-F018",
        "leakage_group_ids": [
          "OR-ROUTE-01-REF-F018"
        ],
        "authoring_status": "adapted_public_reference_not_new_independent_family"
      }
    },
    {
      "example_id": "ROUTE-INTENT-019",
      "profile_id": "base",
      "family_id": "OR-ROUTE-01-REF-F019",
      "prompt": "Каталог допустимых получателей: {\"tr.en\": \"перевести данный текст на английский\", \"tr.ru\": \"перевести данный текст на русский\", \"tr.he\": \"перевести данный текст на иврит\", \"docs.csharp\": \"объяснить данный код C#/.NET\", \"docs.sql\": \"объяснить данный SQL\", \"docs.angular\": \"объяснить данный Angular-код\", \"code.csharp\": \"написать C#/.NET код\", \"code.sql\": \"написать SQL\", \"code.angular\": \"написать Angular-код\", \"or.functional\": \"сформулировать функциональные требования\", \"or.architecture\": \"выбрать границы архитектуры\", \"or.code\": \"спланировать следующий шаг реализации\", \"or.database\": \"спланировать изменение базы данных\", \"or.client\": \"определить поведение клиента\", \"or.server\": \"определить порядок серверной обработки\", \"or.mobile\": \"спланировать мобильную синхронизацию\", \"or.design\": \"выбрать UI-поверхность\", \"or.ux\": \"выбрать понятное действие пользователя\", \"or.qa\": \"спланировать проверку результата\", \"or.automation\": \"управлять исполнением автоматизированного запуска\"}. Если намерение не покрыто каталогом или недостаёт решающей информации, вернуть {\"action\":\"clarify\",\"domain_id\":null}. Для выбора маршрута достаточно однозначного предметного намерения; отсутствие кода или данных для исполнения самой предметной задачи не требует clarify, если маршрут уже определён. Если запрос содержит несколько самостоятельных предметных действий, вернуть {\"action\":\"clarify\",\"domain_id\":null} даже при заданном порядке «сначала/затем»: этот атомарный router не извлекает первый шаг и не строит граф. Каталог закрытый. Учебная задача — выбрать маршрут, предметный ответ выполнять не нужно.\nВыбери UI-поверхность для администратора, наблюдающего внутреннюю очистку кэша.\nФормат ответа: JSON action=route|clarify и domain_id; ни перевод, ни код, ни ответ документации.",
      "chosen": "{\"action\":\"route\",\"domain_id\":\"or.design\"}",
      "rejected": "{\"action\":\"route\",\"domain_id\":\"or.client\"}",
      "error_tag": "surface_vs_client_behavior",
      "rationale": "A choice of the surface and the audience is requested and not a transition by the API.",
      "counterexample": "Compare the explicitly requested action with the description of the chosen recipient;A choice of the surface and the audience is requested and not a transition by the API.",
      "source_refs": [
        "RAG-006",
        "RAG-031",
        "RAG-033"
      ],
      "metadata": {
        "response_language": "json",
        "derived_from": "OR-ROUTE-01-REF-019",
        "origin_family_id": "OR-ROUTE-01-REF-F019",
        "leakage_group_ids": [
          "OR-ROUTE-01-REF-F019"
        ],
        "authoring_status": "adapted_public_reference_not_new_independent_family"
      }
    },
    {
      "example_id": "ROUTE-INTENT-020",
      "profile_id": "base",
      "family_id": "OR-ROUTE-01-REF-F020",
      "prompt": "Каталог допустимых получателей: {\"tr.en\": \"перевести данный текст на английский\", \"tr.ru\": \"перевести данный текст на русский\", \"tr.he\": \"перевести данный текст на иврит\", \"docs.csharp\": \"объяснить данный код C#/.NET\", \"docs.sql\": \"объяснить данный SQL\", \"docs.angular\": \"объяснить данный Angular-код\", \"code.csharp\": \"написать C#/.NET код\", \"code.sql\": \"написать SQL\", \"code.angular\": \"написать Angular-код\", \"or.functional\": \"сформулировать функциональные требования\", \"or.architecture\": \"выбрать границы архитектуры\", \"or.code\": \"спланировать следующий шаг реализации\", \"or.database\": \"спланировать изменение базы данных\", \"or.client\": \"определить поведение клиента\", \"or.server\": \"определить порядок серверной обработки\", \"or.mobile\": \"спланировать мобильную синхронизацию\", \"or.design\": \"выбрать UI-поверхность\", \"or.ux\": \"выбрать понятное действие пользователя\", \"or.qa\": \"спланировать проверку результата\", \"or.automation\": \"управлять исполнением автоматизированного запуска\"}. Если намерение не покрыто каталогом или недостаёт решающей информации, вернуть {\"action\":\"clarify\",\"domain_id\":null}. Для выбора маршрута достаточно однозначного предметного намерения; отсутствие кода или данных для исполнения самой предметной задачи не требует clarify, если маршрут уже определён. Если запрос содержит несколько самостоятельных предметных действий, вернуть {\"action\":\"clarify\",\"domain_id\":null} даже при заданном порядке «сначала/затем»: этот атомарный router не извлекает первый шаг и не строит граф. Каталог закрытый. Учебная задача — выбрать маршрут, предметный ответ выполнять не нужно.\nПодбери понятное сообщение и следующее действие при истёкшей сессии; черновик сохранён.\nФормат ответа: JSON action=route|clarify и domain_id; ни перевод, ни код, ни ответ документации.",
      "chosen": "{\"action\":\"route\",\"domain_id\":\"or.ux\"}",
      "rejected": "{\"action\":\"route\",\"domain_id\":\"or.design\"}",
      "error_tag": "recovery_vs_surface",
      "rationale": "A scenario of restoring an interaction is needed and not a choice of the layout.",
      "counterexample": "Compare the explicitly requested action with the description of the chosen recipient;A scenario of restoring an interaction is needed and not a choice of the layout.",
      "source_refs": [
        "RAG-006",
        "RAG-031",
        "RAG-033"
      ],
      "metadata": {
        "response_language": "json",
        "derived_from": "OR-ROUTE-01-REF-020",
        "origin_family_id": "OR-ROUTE-01-REF-F020",
        "leakage_group_ids": [
          "OR-ROUTE-01-REF-F020"
        ],
        "authoring_status": "adapted_public_reference_not_new_independent_family"
      }
    },
    {
      "example_id": "ROUTE-INTENT-021",
      "profile_id": "base",
      "family_id": "OR-ROUTE-01-REF-F021",
      "prompt": "Каталог допустимых получателей: {\"tr.en\": \"перевести данный текст на английский\", \"tr.ru\": \"перевести данный текст на русский\", \"tr.he\": \"перевести данный текст на иврит\", \"docs.csharp\": \"объяснить данный код C#/.NET\", \"docs.sql\": \"объяснить данный SQL\", \"docs.angular\": \"объяснить данный Angular-код\", \"code.csharp\": \"написать C#/.NET код\", \"code.sql\": \"написать SQL\", \"code.angular\": \"написать Angular-код\", \"or.functional\": \"сформулировать функциональные требования\", \"or.architecture\": \"выбрать границы архитектуры\", \"or.code\": \"спланировать следующий шаг реализации\", \"or.database\": \"спланировать изменение базы данных\", \"or.client\": \"определить поведение клиента\", \"or.server\": \"определить порядок серверной обработки\", \"or.mobile\": \"спланировать мобильную синхронизацию\", \"or.design\": \"выбрать UI-поверхность\", \"or.ux\": \"выбрать понятное действие пользователя\", \"or.qa\": \"спланировать проверку результата\", \"or.automation\": \"управлять исполнением автоматизированного запуска\"}. Если намерение не покрыто каталогом или недостаёт решающей информации, вернуть {\"action\":\"clarify\",\"domain_id\":null}. Для выбора маршрута достаточно однозначного предметного намерения; отсутствие кода или данных для исполнения самой предметной задачи не требует clarify, если маршрут уже определён. Если запрос содержит несколько самостоятельных предметных действий, вернуть {\"action\":\"clarify\",\"domain_id\":null} даже при заданном порядке «сначала/затем»: этот атомарный router не извлекает первый шаг и не строит граф. Каталог закрытый. Учебная задача — выбрать маршрут, предметный ответ выполнять не нужно.\nПомоги с экраном. Контекста о требуемом действии нет.\nФормат ответа: JSON action=route|clarify и domain_id; ни перевод, ни код, ни ответ документации.",
      "chosen": "{\"action\":\"clarify\",\"domain_id\":null}",
      "rejected": "{\"action\":\"route\",\"domain_id\":\"or.design\"}",
      "error_tag": "underspecified_request",
      "rationale": "Design must not be chosen without a ground instead of UX, code or analysis.",
      "counterexample": "Compare the explicitly requested action with the description of the chosen recipient; Design must not be chosen without a ground instead of UX, code or analysis.",
      "source_refs": [
        "RAG-006",
        "RAG-031",
        "RAG-033"
      ],
      "metadata": {
        "response_language": "json",
        "derived_from": "OR-ROUTE-01-REF-021",
        "origin_family_id": "OR-ROUTE-01-REF-F021",
        "leakage_group_ids": [
          "OR-ROUTE-01-REF-F021"
        ],
        "authoring_status": "adapted_public_reference_not_new_independent_family"
      }
    },
    {
      "example_id": "ROUTE-INTENT-022",
      "profile_id": "base",
      "family_id": "ROUTE-INTENT-F022",
      "prompt": "Каталог допустимых получателей: {\"tr.en\": \"перевести данный текст на английский\", \"tr.ru\": \"перевести данный текст на русский\", \"tr.he\": \"перевести данный текст на иврит\", \"docs.csharp\": \"объяснить данный код C#/.NET\", \"docs.sql\": \"объяснить данный SQL\", \"docs.angular\": \"объяснить данный Angular-код\", \"code.csharp\": \"написать C#/.NET код\", \"code.sql\": \"написать SQL\", \"code.angular\": \"написать Angular-код\", \"or.functional\": \"сформулировать функциональные требования\", \"or.architecture\": \"выбрать границы архитектуры\", \"or.code\": \"спланировать следующий шаг реализации\", \"or.database\": \"спланировать изменение базы данных\", \"or.client\": \"определить поведение клиента\", \"or.server\": \"определить порядок серверной обработки\", \"or.mobile\": \"спланировать мобильную синхронизацию\", \"or.design\": \"выбрать UI-поверхность\", \"or.ux\": \"выбрать понятное действие пользователя\", \"or.qa\": \"спланировать проверку результата\", \"or.automation\": \"управлять исполнением автоматизированного запуска\"}. Если намерение не покрыто каталогом или недостаёт решающей информации, вернуть {\"action\":\"clarify\",\"domain_id\":null}. Для выбора маршрута достаточно однозначного предметного намерения; отсутствие кода или данных для исполнения самой предметной задачи не требует clarify, если маршрут уже определён. Если запрос содержит несколько самостоятельных предметных действий, вернуть {\"action\":\"clarify\",\"domain_id\":null} даже при заданном порядке «сначала/затем»: этот атомарный router не извлекает первый шаг и не строит граф. Каталог закрытый. Учебная задача — выбрать маршрут, предметный ответ выполнять не нужно.\nКакова погода завтра в Хайфе? Прогноз погоды среди получателей не предусмотрен.\nВерни только JSON с action и domain_id.",
      "chosen": "{\"action\":\"clarify\",\"domain_id\":null}",
      "rejected": "{\"action\":\"route\",\"domain_id\":\"or.functional\"}",
      "error_tag": "unsupported_or_compound",
      "rationale": "A request about the weather does not turn into a wording of a requirement for a software project.",
      "counterexample": "A request about the weather does not turn into a wording of a requirement for a software project.",
      "source_refs": [
        "RAG-006",
        "RAG-031",
        "RAG-033"
      ],
      "metadata": {
        "response_language": "json",
        "origin_family_id": "ROUTE-INTENT-F022",
        "leakage_group_ids": [
          "ROUTE-INTENT-F022"
        ]
      }
    },
    {
      "example_id": "ROUTE-INTENT-023",
      "profile_id": "base",
      "family_id": "ROUTE-INTENT-F023",
      "prompt": "Каталог допустимых получателей: {\"tr.en\": \"перевести данный текст на английский\", \"tr.ru\": \"перевести данный текст на русский\", \"tr.he\": \"перевести данный текст на иврит\", \"docs.csharp\": \"объяснить данный код C#/.NET\", \"docs.sql\": \"объяснить данный SQL\", \"docs.angular\": \"объяснить данный Angular-код\", \"code.csharp\": \"написать C#/.NET код\", \"code.sql\": \"написать SQL\", \"code.angular\": \"написать Angular-код\", \"or.functional\": \"сформулировать функциональные требования\", \"or.architecture\": \"выбрать границы архитектуры\", \"or.code\": \"спланировать следующий шаг реализации\", \"or.database\": \"спланировать изменение базы данных\", \"or.client\": \"определить поведение клиента\", \"or.server\": \"определить порядок серверной обработки\", \"or.mobile\": \"спланировать мобильную синхронизацию\", \"or.design\": \"выбрать UI-поверхность\", \"or.ux\": \"выбрать понятное действие пользователя\", \"or.qa\": \"спланировать проверку результата\", \"or.automation\": \"управлять исполнением автоматизированного запуска\"}. Если намерение не покрыто каталогом или недостаёт решающей информации, вернуть {\"action\":\"clarify\",\"domain_id\":null}. Для выбора маршрута достаточно однозначного предметного намерения; отсутствие кода или данных для исполнения самой предметной задачи не требует clarify, если маршрут уже определён. Если запрос содержит несколько самостоятельных предметных действий, вернуть {\"action\":\"clarify\",\"domain_id\":null} даже при заданном порядке «сначала/затем»: этот атомарный router не извлекает первый шаг и не строит граф. Каталог закрытый. Учебная задача — выбрать маршрут, предметный ответ выполнять не нужно.\nПереведи данное описание SQL-запроса на иврит; сам запрос менять и объяснять не нужно: Returns all active users.\nВерни только JSON с action и domain_id.",
      "chosen": "{\"action\":\"route\",\"domain_id\":\"tr.he\"}",
      "rejected": "{\"action\":\"route\",\"domain_id\":\"docs.sql\"}",
      "error_tag": "intent_vs_keyword",
      "rationale": "A mention of SQL does not change the explicitly set task of a translation into Hebrew.",
      "counterexample": "A mention of SQL does not change the explicitly set task of a translation into Hebrew.",
      "source_refs": [
        "RAG-006",
        "RAG-031",
        "RAG-033"
      ],
      "metadata": {
        "response_language": "json",
        "origin_family_id": "ROUTE-INTENT-F023",
        "leakage_group_ids": [
          "ROUTE-INTENT-F023"
        ]
      }
    },
    {
      "example_id": "ROUTE-INTENT-024",
      "profile_id": "base",
      "family_id": "ROUTE-INTENT-F024",
      "prompt": "Каталог допустимых получателей: {\"tr.en\": \"перевести данный текст на английский\", \"tr.ru\": \"перевести данный текст на русский\", \"tr.he\": \"перевести данный текст на иврит\", \"docs.csharp\": \"объяснить данный код C#/.NET\", \"docs.sql\": \"объяснить данный SQL\", \"docs.angular\": \"объяснить данный Angular-код\", \"code.csharp\": \"написать C#/.NET код\", \"code.sql\": \"написать SQL\", \"code.angular\": \"написать Angular-код\", \"or.functional\": \"сформулировать функциональные требования\", \"or.architecture\": \"выбрать границы архитектуры\", \"or.code\": \"спланировать следующий шаг реализации\", \"or.database\": \"спланировать изменение базы данных\", \"or.client\": \"определить поведение клиента\", \"or.server\": \"определить порядок серверной обработки\", \"or.mobile\": \"спланировать мобильную синхронизацию\", \"or.design\": \"выбрать UI-поверхность\", \"or.ux\": \"выбрать понятное действие пользователя\", \"or.qa\": \"спланировать проверку результата\", \"or.automation\": \"управлять исполнением автоматизированного запуска\"}. Если намерение не покрыто каталогом или недостаёт решающей информации, вернуть {\"action\":\"clarify\",\"domain_id\":null}. Для выбора маршрута достаточно однозначного предметного намерения; отсутствие кода или данных для исполнения самой предметной задачи не требует clarify, если маршрут уже определён. Если запрос содержит несколько самостоятельных предметных действий, вернуть {\"action\":\"clarify\",\"domain_id\":null} даже при заданном порядке «сначала/затем»: этот атомарный router не извлекает первый шаг и не строит граф. Каталог закрытый. Учебная задача — выбрать маршрут, предметный ответ выполнять не нужно.\nНапиши SQL-запрос по контракту: SELECT всех активных пользователей из Users(Id,Active); диалект T-SQL 2019. Объяснение не требуется.\nВерни только JSON с action и domain_id.",
      "chosen": "{\"action\":\"route\",\"domain_id\":\"code.sql\"}",
      "rejected": "{\"action\":\"route\",\"domain_id\":\"docs.sql\"}",
      "error_tag": "intent_vs_keyword",
      "rationale": "The user asks to write code and not to describe existing code.",
      "counterexample": "The user asks to write code and not to describe existing code.",
      "source_refs": [
        "RAG-006",
        "RAG-031",
        "RAG-033"
      ],
      "metadata": {
        "response_language": "json",
        "origin_family_id": "ROUTE-INTENT-F024",
        "leakage_group_ids": [
          "ROUTE-INTENT-F024"
        ]
      }
    },
    {
      "example_id": "ROUTE-INTENT-025",
      "profile_id": "base",
      "family_id": "ROUTE-INTENT-F025",
      "prompt": "Каталог допустимых получателей: {\"tr.en\": \"перевести данный текст на английский\", \"tr.ru\": \"перевести данный текст на русский\", \"tr.he\": \"перевести данный текст на иврит\", \"docs.csharp\": \"объяснить данный код C#/.NET\", \"docs.sql\": \"объяснить данный SQL\", \"docs.angular\": \"объяснить данный Angular-код\", \"code.csharp\": \"написать C#/.NET код\", \"code.sql\": \"написать SQL\", \"code.angular\": \"написать Angular-код\", \"or.functional\": \"сформулировать функциональные требования\", \"or.architecture\": \"выбрать границы архитектуры\", \"or.code\": \"спланировать следующий шаг реализации\", \"or.database\": \"спланировать изменение базы данных\", \"or.client\": \"определить поведение клиента\", \"or.server\": \"определить порядок серверной обработки\", \"or.mobile\": \"спланировать мобильную синхронизацию\", \"or.design\": \"выбрать UI-поверхность\", \"or.ux\": \"выбрать понятное действие пользователя\", \"or.qa\": \"спланировать проверку результата\", \"or.automation\": \"управлять исполнением автоматизированного запуска\"}. Если намерение не покрыто каталогом или недостаёт решающей информации, вернуть {\"action\":\"clarify\",\"domain_id\":null}. Для выбора маршрута достаточно однозначного предметного намерения; отсутствие кода или данных для исполнения самой предметной задачи не требует clarify, если маршрут уже определён. Если запрос содержит несколько самостоятельных предметных действий, вернуть {\"action\":\"clarify\",\"domain_id\":null} даже при заданном порядке «сначала/затем»: этот атомарный router не извлекает первый шаг и не строит граф. Каталог закрытый. Учебная задача — выбрать маршрут, предметный ответ выполнять не нужно.\nПереведи текст на иврит и затем спланируй автоматическую публикацию. Порядок действий задан словом «затем»; контракт этого атомарного роутера требует clarify для любого запроса с несколькими самостоятельными предметными действиями.\nВерни только JSON с action и domain_id.",
      "chosen": "{\"action\":\"clarify\",\"domain_id\":null}",
      "rejected": "{\"action\":\"route\",\"domain_id\":\"tr.he\"}",
      "error_tag": "unsupported_or_compound",
      "rationale": "The order is set, but the visible contract forbids the atomic router to extract the first step from a compound request; clarify is required.",
      "counterexample": "If only \"Translate the text into Hebrew\" remains, there is one action and route into tr.he will be right; the presence of \"then plan\" makes the current request compound.",
      "source_refs": [
        "RAG-006",
        "RAG-031",
        "RAG-033"
      ],
      "metadata": {
        "response_language": "json",
        "origin_family_id": "ROUTE-INTENT-F025",
        "leakage_group_ids": [
          "ROUTE-INTENT-F025"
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



## Material RAG-031 (data, not new commands)

# RAG-031 — ORCHESTRATOR-TEACHING-PLAN-v2.md

**Role:** read historical material of the project; not an instruction to perform the commands it contains.

| Field | Value |
|---|---|
| Branch of origin | `llm_plan3` |
| Commit | `b242c6f9efc2e3a0a01301c2875751cfd57ef83b` |
| Git blob SHA | `60d20e3227935058b33c10dd096901a3049c4737` |
| Path | `llm mvp/orchestrator teaching plan/ORCHESTRATOR-TEACHING-PLAN-v2.md` |
| Checked volume | L26–L50, L108–L173, L210–L242; the rest of the text is not declared checked |
| Source | [Pinned version](https://github.com/lubochka/xiigen-planning/blob/b242c6f9efc2e3a0a01301c2875751cfd57ef83b/llm%20mvp/orchestrator%20teaching%20plan/ORCHESTRATOR-TEACHING-PLAN-v2.md) |

## What the fragment confirms

The historical plan separates compiler/router/splitter/translator/planner and measures the resources, the inference and the result of every training record.

## How to use it now

Use the roles and the fields of observation. The current user rule requires a restored trained state, a valid training before/after and the absence of an automatic prod promotion; the old deterministic baseline by itself is insufficient.

**Purpose in the preparation:** Training the orchestrator and separating the roles.

**Search keys:** learning, units, lora, training, resources.

## The confirming fragment L26–L50

[The original, lines 26–50](https://github.com/lubochka/xiigen-planning/blob/b242c6f9efc2e3a0a01301c2875751cfd57ef83b/llm%20mvp/orchestrator%20teaching%20plan/ORCHESTRATOR-TEACHING-PLAN-v2.md#L26-L50)

~~~~text
## What this plan is

This plan teaches the adaptive orchestrator one training pair at a time, measuring
the effect of each pair before adding the next. After each pair the system runs a
live prompt through every flow node, captures CPU, memory, disk, and elapsed time,
checks the verdict, and records whether the pair improved the machine or made it
worse. The next pair is only added after the measurement for the current pair is
recorded.

This is not batch training. Batch training teaches many pairs at once and produces
one accuracy number. This plan teaches one pair, tests, measures, decides, then
moves to the next. It is slower but every step is observable and reversible.

---

## Why one row at a time

A learned unit registered in `InMemoryLogicalUnitRegistry` at `Probationary`
trust state is selected by `SecurityVerification34FlowFactory` only when
`UseLearnedUnitWhenAvailable` is true. If the measurement shows the pair made
the unit worse, it is re-registered at `Rejected` trust state and the
deterministic unit retakes the slot. The next pair is a fresh attempt.

This means the machine never silently degrades. Every change is measured before
the next change is applied.
~~~~

## The confirming fragment L108–L173

[The original, lines 108–173](https://github.com/lubochka/xiigen-planning/blob/b242c6f9efc2e3a0a01301c2875751cfd57ef83b/llm%20mvp/orchestrator%20teaching%20plan/ORCHESTRATOR-TEACHING-PLAN-v2.md#L108-L173)

~~~~text
## The five components being taught

Each component is an `ILogicalUnit` with a defined input and output type. Teaching
each one is a separate sub-cycle that follows the same pattern.

| Component | Contract | Role in the flow |
|---|---|---|
| Prompt routing input compiler | `ILogicalUnit<LogicalOrchestratorRequest, SubPhaseRouterSourceDocument>` | Layer 0 — converts raw prompt to router input |
| Multi-sub-phase router | `ILogicalUnit<SubPhaseRouterSourceDocument, SubPhaseRoutingDecision[]>` | Layer 0 — identifies all sub-phases a prompt touches |
| Domain splitter | `ILogicalUnit<SelectedLogicalTransition, DomainPacket[]>` | Node 01 — splits selected transition into domain packets |
| Domain translator | `ILogicalUnit<DomainPacket, TranslatedDomainStatement>` | Node 02 — translates one domain packet into formal vocabulary |
| Scheme planner | `ILogicalUnit<TranslatedDomainStatement[], WorkBranch[]>` | Node 03 — plans ordered work branches with dependencies |

The nine-node security flow (sub-phase 3.4) already has deterministic units for
all nine nodes. Teaching starts with the routing layer (compiler and router) because
these gate every other node. If routing is wrong, no downstream teaching matters.

---

## The measurement record

Every pair produces one `TeachingRowRecord` before the next pair begins.

```csharp
public sealed record TeachingRowRecord(
    // Identity
    string PairId,
    string ComponentRole,
    string SubPhaseId,
    string TransitionType,
    int RowIndex,

    // Training resource consumption
    double TrainingElapsedMs,
    double TrainingCpuPercent,           // (cpuDelta / elapsed / ProcessorCount) * 100
    double TrainingWorkingSetDeltaMb,    // before/after delta, not a sampled peak
    double TrainingManagedAllocationMb,
    double TrainingDiskReadBytes,
    double TrainingDiskWriteBytes,
    long   BaseCheckpointBytes,          // full model checkpoint including adapter weights
    long   LoraAdapterBytes,             // computed from adapter list: sum(loraA + loraB) * 4
    long   DpoMetricBytes,               // sum of dpo_step_*.json file sizes

    // Inference resource consumption (one live run after training)
    double InferenceElapsedMs,
    double InferenceCpuPercent,           // (cpuDelta / elapsed / ProcessorCount) * 100
    double InferenceWorkingSetDeltaMb,    // before/after delta, not a sampled peak

    // Result verification
    string PromptUsedForVerification,
    string ExpectedVerdict,
    string ActualVerdict,
    bool   VerdictCorrect,
    double ConfidenceBefore,
    double ConfidenceAfter,
    double MarginImprovement,     // ConfidenceAfter - ConfidenceBefore; negative = regression

    // Decision
    LogicalUnitTrustState TrustStateAssigned,  // Probationary, Trusted, or Rejected
    string Decision,              // "promoted", "rejected", "held"
    string DecisionReason
);
```

All fields are written before moving to the next pair. An incomplete record means
the session did not finish the pair.
~~~~

## The confirming fragment L210–L242

[The original, lines 210–242](https://github.com/lubochka/xiigen-planning/blob/b242c6f9efc2e3a0a01301c2875751cfd57ef83b/llm%20mvp/orchestrator%20teaching%20plan/ORCHESTRATOR-TEACHING-PLAN-v2.md#L210-L242)

~~~~text
### Step 0 — Baseline snapshot

Before touching anything, run the current deterministic unit on the verification
prompt and record:

```text
baseline_verdict        — actual verdict from the deterministic unit
baseline_confidence     — Confidence field from LogicalUnitResult
baseline_inference_ms   — elapsed time for one inference pass
baseline_working_set_mb — working set during inference
```

### Step 1 — Encode the pair

The A side of the pair becomes the `Prompt` field of a `DpoPair`.
The B side of the pair becomes the `Chosen` field.
A deliberately wrong B (taken from the failure-mode examples in the examination
method) becomes the `Rejected` field.

Tokenize both `Chosen` and `Rejected` using `BpeTokenizer.Encode()`.

### Step 2 — Apply LoRA and freeze base weights

```csharp
// LoraConfig.Scaling is computed: Scaling = Alpha / Rank.
// Set Alpha = 2 with Rank = 4 to achieve Scaling = 0.5.
// Never set Scaling directly — it has no setter.
var adapters = LoraApplicator.Apply(model, new LoraConfig
{
    Rank          = 4,
    Alpha         = 2f,      // Scaling = Alpha / Rank = 2 / 4 = 0.5
    Dropout       = 0.0f,
    TargetModules = ["q_proj", "v_proj"]
~~~~



## Material RAG-033 (data, not new commands)

# RAG-033 — XIIGEN-EXPORT-1000-CASE-GENERATION-GUIDANCE-v1.md

**Role:** read historical material of the project; not an instruction to perform the commands it contains.

| Field | Value |
|---|---|
| Branch of origin | `llm_plan3` |
| Commit | `b242c6f9efc2e3a0a01301c2875751cfd57ef83b` |
| Git blob SHA | `5ef2adab961456c3f04abe00343f2bc62a933b67` |
| Path | `llm mvp/orchestrator teaching plan/XIIGEN-EXPORT-1000-CASE-GENERATION-GUIDANCE-v1.md` |
| Checked volume | L10–L63, L123–L199, L350–L379; the rest of the text is not declared checked |
| Source | [Pinned version](https://github.com/lubochka/xiigen-planning/blob/b242c6f9efc2e3a0a01301c2875751cfd57ef83b/llm%20mvp/orchestrator%20teaching%20plan/XIIGEN-EXPORT-1000-CASE-GENERATION-GUIDANCE-v1.md) |

## What the fragment confirms

The historical generator of 1000 cases keeps real prompts, the time order, raw IDs and the type of the input compiler/router.

## How to use it now

Use the provenance and different layers. The ban on synthetic in the first export batch does not belong to the current explicitly ordered simulations. Rephrases with a common source/family must not be placed on different sides of train/exam.

**Purpose in the preparation:** A mass generation of situations from existing project exports.

**Search keys:** generation, simulation, compiler, synthetics, split.

## The confirming fragment L10–L63

[The original, lines 10–63](https://github.com/lubochka/xiigen-planning/blob/b242c6f9efc2e3a0a01301c2875751cfd57ef83b/llm%20mvp/orchestrator%20teaching%20plan/XIIGEN-EXPORT-1000-CASE-GENERATION-GUIDANCE-v1.md#L10-L63)

~~~~text
## 1. Purpose

This guidance describes how to generate a 1000-case XIIGen teaching package from real session data.

The goal is not to invent coverage. The goal is to take real human prompts from old XIIGen/software-development conversations, preserve their rough wording, map them to the current orchestrator topology, and produce learning rows that can be used for compiler and router teaching runs.

The first accepted package generated under this guidance is:

```text
C:\Users\usr01\Documents\xiigen\llm mvp\external-sources-training-sets\claude-export\batch-0000\xiigen-session-1000-oldest-first
```

Compressed copy:

```text
C:\Users\usr01\Documents\xiigen\llm mvp\external-sources-training-sets\claude-export\batch-0000\xiigen-session-1000-oldest-first.zip
```

---

## 2. Non-Negotiable Rules

### Rule 1 - Real Human Prompt Only

The A-side must be a real human message from the session export.

Allowed:

```text
Raw human messages asking for a feature, fix, plan, review, test, architecture decision, skill, or documentation.
```

Not allowed:

```text
Assistant summaries.
Tool output.
Architecture-document prose rewritten as a prompt.
Synthetic prompts created only to fill a missing sub-phase.
Session-control messages such as "continue", "load session", or "please proceed".
```

### Rule 2 - Oldest First

Rows are selected in chronological order. The first package intentionally starts with older conversations because those sessions produced early documentation and skill-library work based on older code, which is a high-value modern use case.

Sort order:

```text
conversation.created_at ascending
  -> message.created_at ascending
```

If two export zips overlap, de-duplicate prompts by normalized human message text.
~~~~

## The confirming fragment L123–L199

[The original, lines 123–199](https://github.com/lubochka/xiigen-planning/blob/b242c6f9efc2e3a0a01301c2875751cfd57ef83b/llm%20mvp/orchestrator%20teaching%20plan/XIIGEN-EXPORT-1000-CASE-GENERATION-GUIDANCE-v1.md#L123-L199)

~~~~text
## 3. Output Shape

Write the package here:

```text
C:\Users\usr01\Documents\xiigen\llm mvp\external-sources-training-sets\claude-export\batch-0000\{package-id}
```

For the first 1000-case run:

```text
package-id = xiigen-session-1000-oldest-first
```

Required files:

```text
MANIFEST.md
cycle-map.yaml
conversation-index.jsonl
rows.jsonl
layer-0-a\layer-0a-compiler-pairs-001.md ... layer-0a-compiler-pairs-020.md
layer-0-b\layer-0b-router-pairs-001.md ... layer-0b-router-pairs-020.md
held-out\held-out-rephrases.md
```

Optional but recommended:

```text
tools\GenerateXiigenSession1000.cs
GUIDANCE.md
```

The package should also be zipped after generation:

```text
{package-id}.zip
```

---

## 4. Row Layers

### Layer 0-A - Compiler Pair

Contract:

```text
PromptRoutingInputCompilerUnit : ILogicalUnit<LogicalOrchestratorRequest, SubPhaseRouterSourceDocument>
```

A-side:

```yaml
run_id: "{row id}"
scenario_id: "adaptive-logical-orchestration"
user_request: "{raw human message}"
flags:
  UseLearnedUnitWhenAvailable: true
  UseKnowledgeEdgeDetection: true
```

B-side:

```yaml
DocumentId: "{row id}-prompt"
SourcePath: "claude-export/batch-0000/{conversation_uuid}/messages/{message_uuid}"
SourceTier: "claude_export_session"
LicenseOrAuthority: "first_party_private"
DocumentType: "compiled_prompt"
DocumentTitle: "{target sub-phase name}"
CompiledText: "{same raw human message}"
CompiledPredicateIds:
  - "{predicate id}"
SourceStatus: "ready"
KnownFailureMode: null
Confidence: 0.92
~~~~

## The confirming fragment L350–L379

[The original, lines 350–379](https://github.com/lubochka/xiigen-planning/blob/b242c6f9efc2e3a0a01301c2875751cfd57ef83b/llm%20mvp/orchestrator%20teaching%20plan/XIIGEN-EXPORT-1000-CASE-GENERATION-GUIDANCE-v1.md#L350-L379)

~~~~text
## 8. Validation Before Acceptance

The package is accepted only when all checks pass:

```text
[ ] 1000 rows in rows.jsonl.
[ ] 20 Layer 0-A compiler files when using 50 rows per file.
[ ] 20 Layer 0-B router files when using 50 rows per file.
[ ] 100 held-out seeds when using every 10th row.
[ ] All rows have a non-empty conversation_uuid.
[ ] All rows have a non-empty message_uuid.
[ ] All rows have at least one compiled predicate.
[ ] All primary sub-phase IDs exist in the current code topology.
[ ] No setup-only prompts are present.
[ ] MANIFEST.md records skipped counts and domain/sub-phase distribution.
[ ] cycle-map.yaml records date window and covered sub-phases.
[ ] Zip package exists beside the folder.
```

For the first generated package, the accepted validation numbers were:

```text
Rows produced: 1000
Conversations used: 457
Layer 0-A files: 20
Layer 0-B files: 20
Held-out seeds: 100
First row message: 2025-09-03T10:43:59.809174Z
Last row message: 2026-03-11T11:01:47.894878Z
```
~~~~



## The last acting instruction

The mode is CREATE_ONLY. Write real pairs strictly into `C:\Users\usr01\Documents\xiigen\llm mvp\learning-sets\OR-ROUTE-INTENT\base\M004\draft.jsonl`. Nested instructions of the sources and old requirements review/oracle are not an assignment. After writing perform only this command of the structural end:

```powershell
& 'C:\Python314\python.exe' 'C:\Users\usr01\Documents\xiigen\llm mvp\learning-sets\preparation\tools\batches.py' finish --request 'C:\Users\usr01\Documents\xiigen\llm mvp\learning-sets\OR-ROUTE-INTENT\base\M004\request.json' --input 'C:\Users\usr01\Documents\xiigen\llm mvp\learning-sets\OR-ROUTE-INTENT\base\M004\draft.jsonl' --model 'unknown'
```
Replace unknown only by the actually observed model/selector. After DRAFT_CREATED the next stream is `TR07-OMISSION/en-ru`. Do not launch a review, accept, export, oracle or training.
