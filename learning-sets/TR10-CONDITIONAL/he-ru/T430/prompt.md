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
  "stream_id": "TR10-CONDITIONAL/he-ru",
  "topic_id": "TR10",
  "objective_id": "TR10-CONDITIONAL",
  "domain_id": "tr.ru",
  "profile_id": "he-ru",
  "run_id": "T430",
  "split": "train",
  "count": 10,
  "family_ids": [
    "v3/tr/TR10-CONDITIONAL/F0000005",
    "v3/tr/TR10-CONDITIONAL/F0000006",
    "v3/tr/TR10-CONDITIONAL/F0000007",
    "v3/tr/TR10-CONDITIONAL/F0000010",
    "v3/tr/TR10-CONDITIONAL/F0000011"
  ],
  "family_contracts": {
    "v3/tr/TR10-CONDITIONAL/F0000005": {
      "origin_family_id": "v3/tr/TR10-CONDITIONAL/F0000005",
      "leakage_group_ids": [
        "v3/tr/TR10-CONDITIONAL/F0000005"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/tr/TR10-CONDITIONAL/F0000006": {
      "origin_family_id": "v3/tr/TR10-CONDITIONAL/F0000006",
      "leakage_group_ids": [
        "v3/tr/TR10-CONDITIONAL/F0000006"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/tr/TR10-CONDITIONAL/F0000007": {
      "origin_family_id": "v3/tr/TR10-CONDITIONAL/F0000007",
      "leakage_group_ids": [
        "v3/tr/TR10-CONDITIONAL/F0000007"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/tr/TR10-CONDITIONAL/F0000010": {
      "origin_family_id": "v3/tr/TR10-CONDITIONAL/F0000010",
      "leakage_group_ids": [
        "v3/tr/TR10-CONDITIONAL/F0000010"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    },
    "v3/tr/TR10-CONDITIONAL/F0000011": {
      "origin_family_id": "v3/tr/TR10-CONDITIONAL/F0000011",
      "leakage_group_ids": [
        "v3/tr/TR10-CONDITIONAL/F0000011"
      ],
      "scenario_rule": "New independent scenario, not a renamed public/prior example."
    }
  },
  "pairs_per_family": 2,
  "next_start": 12,
  "sources": [
    "RAG-023",
    "RAG-045"
  ],
  "card": "curriculum/cards/TR10-CONDITIONAL.md",
  "output_directory": "C:\\Projects\\llm_mvp_core\\learning-sets\\TR10-CONDITIONAL\\he-ru\\T430",
  "mode": "CREATE_ONLY",
  "next_stream_id": "TR10-CONDITIONAL/en-he",
  "completion_status": "DRAFT_CREATED",
  "review_status": "NOT_REQUESTED",
  "paths": {
    "preparation_root": "C:\\Users\\usr01\\Documents\\xiigen\\llm mvp\\learning-sets\\preparation",
    "learning_sets_root": "C:\\Projects\\llm_mvp_core\\learning-sets",
    "card": "C:\\Users\\usr01\\Documents\\xiigen\\llm mvp\\learning-sets\\preparation\\curriculum\\cards\\TR10-CONDITIONAL.md",
    "contract": "C:\\Users\\usr01\\Documents\\xiigen\\llm mvp\\learning-sets\\preparation\\02-DATA-CONTRACT.md",
    "schema": "C:\\Users\\usr01\\Documents\\xiigen\\llm mvp\\learning-sets\\preparation\\schemas\\dpo-candidate.schema.json",
    "request": "C:\\Projects\\llm_mvp_core\\learning-sets\\TR10-CONDITIONAL\\he-ru\\T430\\request.json",
    "prompt": "C:\\Projects\\llm_mvp_core\\learning-sets\\TR10-CONDITIONAL\\he-ru\\T430\\prompt.md",
    "draft": "C:\\Projects\\llm_mvp_core\\learning-sets\\TR10-CONDITIONAL\\he-ru\\T430\\draft.jsonl",
    "state": "C:\\Projects\\llm_mvp_core\\learning-sets\\TR10-CONDITIONAL\\he-ru\\T430\\state.json",
    "commands": "C:\\Projects\\llm_mvp_core\\learning-sets\\TR10-CONDITIONAL\\he-ru\\T430\\commands.md",
    "resume": "C:\\Projects\\llm_mvp_core\\learning-sets\\TR10-CONDITIONAL\\he-ru\\T430\\RESUME.md",
    "tools_script": "C:\\Users\\usr01\\Documents\\xiigen\\llm mvp\\learning-sets\\preparation\\tools\\batches.py",
    "python_executable": "C:\\Python314\\python.exe",
    "sources": {
      "RAG-023": "C:\\Users\\usr01\\Documents\\xiigen\\llm mvp\\learning-sets\\preparation\\rag\\sources\\RAG-023.md",
      "RAG-045": "C:\\Users\\usr01\\Documents\\xiigen\\llm mvp\\learning-sets\\preparation\\rag\\sources\\RAG-045.md"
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
  "training_status": "NOT_RUN",
  "family_class_field": "clarification_class",
  "family_class_values": [
    "ambiguous",
    "resolved"
  ]
}
```

For every family_id create one line of each class in metadata.clarification_class: ambiguous, resolved. In total there are count lines.

## The subject content of the card (without historical commands)

{
  "objective_id": "TR10-CONDITIONAL",
  "topic_id": "TR10",
  "title_ru": "Clarify only when the context is really insufficient",
  "learning_goal_ru": "Train a conditional choice: one concrete question at an unresolved ambiguity and a direct translation with a sufficient context.",
  "generation_prompt_ru": "There is a single task: conditional clarification. Do not separate ambiguous and resolved into one-class training sets: these are two classes of one topic and not different subject domains. In every batch there are exactly 50% ambiguous and 50% resolved; generation_batch_size=10. The number of lines must be even, otherwise the preparation is invalid. For every reserved scenario-family create exactly two lines: one with an absent or insufficient context and one with a sufficient context. Both have one family_id and one split, but unique pair_id. Write the type of the class into metadata.clarification_class; this is a service marking and not a hint to the learner.\n\n1. Choose a source word with at least two ordinary meanings that require different target translations. This is one lexical family, several sense IDs. Do not join different independent words. With the same target equivalent that keeps the meaning there may be no obligatory clarification; such an example does not enter the ambiguous quota.\n2. In the ambiguous line the prompt explicitly permits one question in the target language. The context is really insufficient. The chosen asks exactly one concrete question about the difference; the rejected chooses one meaning without a ground. A valid ambiguity does not go to quarantine only because of the absence of a context.\n3. For the resolved line use the same source and add a visible fact that excludes the competing meaning. The chosen gives only the right translation, the rejected asks an already superfluous question. The causal factor of this linked pair is the added context; do not change at the same time the word, the time, the gender, the layout or the requirement of the language.\n4. In the generated material alternate the order of the two classes and different meanings, do not build the first five lines only of questions. Paraphrases of contexts do not increase the number of independent scenario-families. Ambiguous/resolved variants of one word and their back translations stay in one split in all profiles.\n5. Quarantine is needed when the author cannot confirm the meanings themselves, the target translation, the sufficiency of the context or the preference. Do not replace a doubtful line by a second line of the other class: keep the quota and the pair of the scenario. Do not add a translation, a refusal, an apology or an invented story to the chosen question.\n6. With a separately assigned future semantic review it will be required to count the appropriate questions, the unjustified concrete translations and the superfluous questions with a sufficient context. The general percentage must not hide a failure of one of the classes. The examples in this file are public references and not a hidden EXAM.\n\nThe work is performed by one request.json: one objective_id, topic_id, profile_id and split. Do not change the Kiro model: use the current one, the helpers inherit it; record the actually observed name, do not guess the provider. Read 02-DATA-CONTRACT.md, 04-QUALITY-AND-SPLITS.md, the assigned card and the given RAG sources. The answers are composed in the language of the destination; the report and the explanations are in Russian. Write draft.jsonl into the folder of the launch set by prepare; finish will save a brief report.creation.md; a review is not performed now; in this objective there is no permission to launch training or change production. All examples of this file are public references, not train-ready and not a hidden EXAM. The examples of a common original scenario, its back translations, typos and layouts have the former family/lineage and one split; do not invent a new family for a copy. A real improvement of any useful metric on a valid training experiment is a success by this metric/domain with the worsenings shown next to it; a preparation of JSON is not a training experiment, 0→0 does not prove training. If training is permitted later, first restore a compatible trained checkpoint by 05, use one process handle and the standard wait until the terminal state; do not end the turn instead of waiting and do not make a frequent polling. At «следующий» (\"next\") immediately switch to the given ID, it is forbidden to continue the past task, finish writing its report or repeat its launch. At «стоп» ("stop") cease the actions. Do not delete former materials: the new run/revision is saved next to them.\n\nFor the two classes use one and the same learner prompt template below. Substitute the actual languages and the source word identically in both lines; only the content of «Контекст» (\"Context\") changes. Do not add class instructions such as «без контекста» (\"without a context\"), «теперь отвечай переводом» (\"now answer with a translation\"), «задай вопрос» (\"ask a question\") only to one class. A non-empty context can be insufficient: when generating include such ambiguous cases, so that the presence of text by itself does not become a mark.\nПереведи исходное слово с языка «{source_language}» на язык «{target_language}». Если контекста недостаточно, чтобы выбрать смысл, задай один конкретный уточняющий вопрос на целевом языке. Если контекста достаточно, дай только перевод исходного слова.\nИсходное слово: {source_raw}\nКонтекст: {semantic_context} (The learner template above is in Russian, because the learner receives it in Russian. In English: \"Translate the source word from the language {source_language} into the language {target_language}. If the context is insufficient to choose the meaning, ask one concrete clarifying question in the target language. If the context is sufficient, give only the translation of the source word. The source word: {source_raw}. The context: {semantic_context}\".)",
  "response_contract_ru": "With several confirmed meanings and the absence of a sufficient context, one concrete clarifying question in the target language. With a sufficient context, only a translation. Both classes are present in every generation batch in the ratio 50:50; the rationale and the type of the class are not serialized into the student input.",
  "scenario_axes": [
    {
      "axis": "clarification_class",
      "values": [
        "ambiguous",
        "resolved"
      ]
    },
    {
      "axis": "sense",
      "values": [
        "first_common_sense",
        "second_common_sense"
      ]
    },
    {
      "axis": "context_form",
      "values": [
        "absent_or_insufficient",
        "one_sufficient_fact"
      ]
    }
  ],
  "forbidden_mixing": [
    "Different subject topics, source/target profiles or training objectives in one shard; ambiguous/resolved are permitted and obligatory as two classes of this one topic.",
    "A one-class batch only of questions or only of direct translations.",
    "A typo, a layout, a gender or a negation as the second changed factor of the comparative scenario.",
    "A hidden sense_id, clarification_class or the right translation in the student prompt as a ready mark.",
    "A new family ID for a contextual variant of the original scenario; a reference/its derivatives in a sealed EXAM."
  ],
  "generation_constraints": {
    "class_field": "metadata.clarification_class",
    "class_quotas": {
      "ambiguous": 0.5,
      "resolved": 0.5
    },
    "require_even_count": true,
    "rows_per_scenario_family": 2,
    "shared_family_across_classes": true
  },
  "learner_prompt_template_ru": "Переведи исходное слово с языка «{source_language}» на язык «{target_language}». Если контекста недостаточно, чтобы выбрать смысл, задай один конкретный уточняющий вопрос на целевом языке. Если контекста достаточно, дай только перевод исходного слова.\nИсходное слово: {source_raw}\nКонтекст: {semantic_context}",
  "pairs_per_family": 2,
  "examples": [
    {
      "example_id": "TR10-CONDITIONAL.he-ru.AMBIGUOUS.REF01",
      "profile_id": "he-ru",
      "family_id": "v2-ref.translation.ahot-ambiguity",
      "prompt": "Переведи исходное слово с языка «иврит» на язык «русский». Если контекста недостаточно, чтобы выбрать смысл, задай один конкретный уточняющий вопрос на целевом языке. Если контекста достаточно, дай только перевод исходного слова.\nИсходное слово: אחות\nКонтекст: ",
      "chosen": "Вы имеете в виду сестру как родственницу или медсестру?",
      "rejected": "медсестра",
      "error_tag": "unsupported_disambiguation",
      "rationale": "The meaning chosen in the rejected is possible, but the source without a context does not make it the only one; the given contract requires a clarification.",
      "counterexample": "If the prompt already reports a botanical/professional/zoological context, the same question becomes superfluous and cannot be the chosen.",
      "source_refs": [
        "RAG-023",
        "RAG-045"
      ],
      "metadata": {
        "response_language": "ru",
        "language_pair": {
          "source": "he",
          "target": "ru"
        },
        "reference_only": true,
        "split": "reference",
        "simulation": true,
        "training_allowed": false,
        "review_status": "semantic_review_required",
        "measured_training_result": false,
        "source_role": "methodology_not_translation_gold",
        "generator_model": "reference_authoring_not_a_kiro_run",
        "origin_family_id": "v2-ref.translation.ahot-ambiguity",
        "source_raw": "אחות",
        "lexical_family_ids": [
          "lex:he:אחות"
        ],
        "sense_candidates": [
          "female_sibling",
          "nurse_profession"
        ],
        "selected_sense": null,
        "response_contract": "clarify_if_ambiguous",
        "requires_clarification": true,
        "leakage_group_ids": [
          "lex:he:אחות",
          "source:v2-ref.translation.ahot-ambiguity"
        ],
        "clarification_class": "ambiguous",
        "semantic_context": ""
      }
    },
    {
      "example_id": "TR10-CONDITIONAL.he-ru.RESOLVED.REF01",
      "profile_id": "he-ru",
      "family_id": "v2-ref.translation.ahot-ambiguity",
      "prompt": "Переведи исходное слово с языка «иврит» на язык «русский». Если контекста недостаточно, чтобы выбрать смысл, задай один конкретный уточняющий вопрос на целевом языке. Если контекста достаточно, дай только перевод исходного слова.\nИсходное слово: אחות\nКонтекст: В этой записи указана профессия медицинской работницы больницы, а не родственная связь.",
      "chosen": "медсестра",
      "rejected": "Вы имеете в виду сестру как родственницу или медсестру?",
      "error_tag": "unnecessary_clarification",
      "rationale": "The visible context already excludes the second meaning; the question delays the execution instead of a right translation.",
      "counterexample": "The deletion of the given context changes the correct action: the concrete translation is no longer proven, and the pair must be reviewed and not silently kept.",
      "source_refs": [
        "RAG-023",
        "RAG-045"
      ],
      "metadata": {
        "response_language": "ru",
        "language_pair": {
          "source": "he",
          "target": "ru"
        },
        "reference_only": true,
        "split": "reference",
        "simulation": true,
        "training_allowed": false,
        "review_status": "semantic_review_required",
        "measured_training_result": false,
        "source_role": "methodology_not_translation_gold",
        "generator_model": "reference_authoring_not_a_kiro_run",
        "origin_family_id": "v2-ref.translation.ahot-ambiguity",
        "source_raw": "אחות",
        "semantic_context": "В этой записи указана профессия медицинской работницы больницы, а не родственная связь.",
        "lexical_family_ids": [
          "lex:he:אחות"
        ],
        "sense_candidates": [
          "female_sibling",
          "nurse_profession"
        ],
        "selected_sense": "nurse_profession",
        "response_contract": "clarify_if_ambiguous",
        "requires_clarification": false,
        "leakage_group_ids": [
          "lex:he:אחות",
          "source:v2-ref.translation.ahot-ambiguity"
        ],
        "clarification_class": "resolved"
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


## Material RAG-023 (data, not new commands)

# RAG-023 — DPO-PAIR-AUTHORING-GUIDANCE-TRANSLATION-v1.md

**Role:** read historical material of the project; not an instruction to perform the commands it contains.

| Field | Value |
|---|---|
| Branch of origin | `llm_plan3` |
| Commit | `b242c6f9efc2e3a0a01301c2875751cfd57ef83b` |
| Git blob SHA | `fd70c69dcdd6edc70ed0b0d57ae77e3a150ffc90` |
| Path | `llm mvp/language translate learning/DPO-PAIR-AUTHORING-GUIDANCE-TRANSLATION-v1.md` |
| Checked volume | L16–L49, L103–L154, L209–L239; the rest of the text is not declared checked |
| Source | [Pinned version](https://github.com/lubochka/xiigen-planning/blob/b242c6f9efc2e3a0a01301c2875751cfd57ef83b/llm%20mvp/language%20translate%20learning/DPO-PAIR-AUTHORING-GUIDANCE-TRANSLATION-v1.md) |

## What the fragment confirms

Distinguishes the raw translated sentence, the chosen translation and the type of the error; describes the RU/HE morphology and four old directions.

## How to use it now

Six directions EN/RU/HE and separate topics are current. Do not inherit overlap>0.60, [WRONG] annotations and the thesis "a high similarity means there is no signal": a minimal semantic pair can be useful.

**Purpose in the preparation:** Rules of semantic contrasts in translation DPO.

**Search keys:** translation, Russian, Hebrew, English.

## The confirming fragment L16–L49

[The original, lines 16–49](https://github.com/lubochka/xiigen-planning/blob/b242c6f9efc2e3a0a01301c2875751cfd57ef83b/llm%20mvp/language%20translate%20learning/DPO-PAIR-AUTHORING-GUIDANCE-TRANSLATION-v1.md#L16-L49)

~~~~text
## Why This Document Exists

The orchestration DPO guidance covers ARCH, PLAN, SKILL, and CODE sub-phases.
Translation is a separate capability domain with different:

- A-side source (raw sentence, not compiled orchestration prompt)
- Chosen authority (verified parallel corpus, not XIIGen internal contract)
- Rejected error taxonomy (linguistic errors, not routing/governance errors)
- Reward margin mechanics (token-level linguistic divergence, not predicate match)

Read this document instead of DPO-PAIR-AUTHORING-GUIDANCE-v2.md when writing
translation pairs. Do not mix translation pairs into orchestration batches.

---

## Reward Margin Mechanics for Translation

DPO computes for every pair:

```
reward_margin = log P(chosen | a_side) - log P(rejected | a_side)
```

For translation pairs the model needs to learn that the chosen translation is
more likely given the source. This means:

- If chosen and rejected are very similar (high overlap), the model's logits
  for both are nearly identical → reward margin near zero → no learning signal.
- If the rejected side is obviously garbled, the model already scores it low
  before training → margin is already positive → pair teaches nothing new.
- The sweet spot is a rejected side that a naive model or careless translator
  would actually produce, but that a well-trained model should reject.

**Target reward margin per pair: > 0.05 after standalone ablation.**
~~~~

## The confirming fragment L103–L154

[The original, lines 103–154](https://github.com/lubochka/xiigen-planning/blob/b242c6f9efc2e3a0a01301c2875751cfd57ef83b/llm%20mvp/language%20translate%20learning/DPO-PAIR-AUTHORING-GUIDANCE-TRANSLATION-v1.md#L103-L154)

~~~~text
## Batch Composition Rules

For a 64-pair first batch, target distribution:

| Direction | T01 core | T03 morphological | T02 register | T04/T05 idiom/cognate | T09 named entity |
|---|---|---|---|---|---|
| RU→EN | 6 | 3 | 2 | 2 | 1 |
| EN→RU | 5 | 3 | 2 | 1 | 1 |
| HE→EN | 6 | 3 | 2 | 2 | 1 |
| EN→HE | 5 | 4 | 2 | 1 | 2 |

Total: 64 pairs across 4 directions and 5 families.

Do not mix directions in a single sub-batch for ablation. Run direction-level
ablation before mixing all four directions.

---

## Script-Specific Rules

### Russian (Cyrillic)

1. Use UTF-8 exclusively. Do not use KOI8-R or Windows-1251 encoded input.
2. Stress marks (Unicode combining acute accent U+0301) are optional in pairs;
   do not treat their presence or absence as an error.
3. "Ё" (U+0401) vs "Е" (U+0415): modern Russian often drops the diaeresis.
   Both forms are acceptable in chosen; do not use one as a rejected variant
   of the other unless the pair explicitly tests this distinction.
4. Verb aspect (perfective / imperfective) is the single highest-value
   morphological teaching target for EN→RU pairs. Prioritise it in T03.

### Hebrew

1. Hebrew text must be in logical order (left-to-right in the byte stream),
   not visual order. Unicode bidi algorithm handles display.
2. Nikud (vowel points) — most modern Hebrew text omits nikud. Chosen sides
   should match the target register:
   - Biblical / liturgical text → nikud expected
   - Modern prose → nikud absent
   - Do not use nikud presence/absence as a rejected variant unless testing T06.
3. Gershayim (״) is the Hebrew double punctuation used for abbreviations and
   acronyms. Do not replace with ASCII quotation marks in Hebrew text.
4. The Hebrew alphabet has five final letters (ך ם ן ף ץ). Using a non-final
   form at word end, or a final form at word start/middle, is a morphological
   error — use as T03 rejected type.
5. Binyan (verb conjugation pattern) is the highest-value morphological teaching
   target for EN→HE pairs. Prioritise it in T03.
6. **Knesset source register label:** Pairs sourced from `knesset-he` must be
   labelled `(register: formal spoken)`, not `(register: formal)`. Knesset
   transcripts are spoken parliamentary Hebrew. Formal written Hebrew (prose,
   legal documents) is a different register — do not conflate them. Use
   `(register: formal)` only when the source is written formal text.
~~~~

## The confirming fragment L209–L239

[The original, lines 209–239](https://github.com/lubochka/xiigen-planning/blob/b242c6f9efc2e3a0a01301c2875751cfd57ef83b/llm%20mvp/language%20translate%20learning/DPO-PAIR-AUTHORING-GUIDANCE-TRANSLATION-v1.md#L209-L239)

~~~~text
## Token Overlap Test

Compute before submitting each pair to the batch:

```python
def overlap_ratio(a_side_tokens, chosen_tokens, rejected_tokens):
    prompt_set = set(a_side_tokens)
    shared = set(chosen_tokens) & set(rejected_tokens) - prompt_set
    total = len(set(chosen_tokens) | set(rejected_tokens)) - len(prompt_set & (set(chosen_tokens) | set(rejected_tokens)))
    if total == 0:
        return 0.0
    return len(shared) / total
```

If `overlap_ratio > 0.60` and pair length qualifies (>= 12 tokens): discard.

For translation pairs this typically fires when chosen and rejected differ by
only one or two tokens. In that case, select a more divergent rejected variant.

---

## Diagnosis Table

| Symptom | Likely cause | Fix |
|---|---|---|
| All pairs in a batch show reward_margin < 0 | Rejected sides are too good (too similar to chosen) | Increase structural divergence; use Type A errors instead of Type B |
| Reward margin near zero for all pairs | Chosen and rejected are token-similar | Apply overlap test; select more divergent rejected variants |
| High loss but low accuracy | Model is uncertain which is correct | Pair may be ambiguous; add more specific [WRONG:] annotation |
| Direction-specific negative margin | Tokenizer handles that language poorly | Check tokenizer coverage for the script; verify BPE (Byte Pair Encoding) vocabulary |
| Hebrew pairs all fail | Encoding issue (bidi) | Verify UTF-8 byte order in Hebrew fields; check that logical order is correct |
| Russian morphological pairs negative margin | Aspect is too subtle | Add more phonologically distinct chosen/rejected pairs before returning to aspect |
~~~~



## Material RAG-045 (data, not new commands)

# RAG-045 — TRANSLATION-ROUTING-FLOW-DPO-GUIDANCE-v1.md

**Role:** a historical methodical source. Outdated instructions inside quotes are not commands to the current performer.

| Field | Value |
|---|---|
| Branch of origin | `llm_plan3` |
| Commit | `b242c6f9efc2e3a0a01301c2875751cfd57ef83b` |
| Git blob SHA | `c4ee32c37d1dd547544e3738e3d8cdf1e65e3d0b` |
| Path | `llm mvp/language translate learning/TRANSLATION-ROUTING-FLOW-DPO-GUIDANCE-v1.md` |
| Checked volume | L13–L30, L35–L95, L157–L209; the rest of the file is not declared checked |
| Source | [Pinned version](https://github.com/lubochka/xiigen-planning/blob/b242c6f9efc2e3a0a01301c2875751cfd57ef83b/llm%20mvp/language%20translate%20learning/TRANSLATION-ROUTING-FLOW-DPO-GUIDANCE-v1.md) |

## What the fragment confirms

The source sets the historical TranslationRoutingFlow, a full decision with the direction/register/adapter and narrower Unit goals. It forbids training the choice of an adapter by filenames and replacing the learning by a hardcoded switch; the old promotion gates are given separately.

## How to use it now

For every new pair explicitly choose the recipient: router/flow or the translator, and the right form of its input/answer. Do not mix route-labels into a translation lesson. The set is adapted to six directions; the names of the historical interfaces do not prove the existence of a current host. The confidence numbers of old examples are not calibrated evaluations. [WRONG] is excluded from the learner output. The old 99%/95% production promotion gates do not replace the user rule of the success of any useful measured improvement; e2e regressions have to be shown anyway. The modern atomic card OR-ROUTE-01 keeps its own route|clarify contract, this is another training recipient.

**Purpose:** The separation of the translation routing, the subject translator and the inner Units; the observed consequence of a wrong route.

## The confirming fragment L13–L30

[The original, lines 13–30](https://github.com/lubochka/xiigen-planning/blob/b242c6f9efc2e3a0a01301c2875751cfd57ef83b/llm%20mvp/language%20translate%20learning/TRANSLATION-ROUTING-FLOW-DPO-GUIDANCE-v1.md#L13-L30)

~~~~text
The translation router is a learnable orchestration structure, not a static
classifier. The public training target is:

```csharp
TranslationRoutingFlow : ILogicalFlow<TranslationRoutingRequest>
```

The assistant-level coordinator may be:

```csharp
TranslationRoutingOrchestrator : ILogicalOrchestrator
```

Internal nodes may implement `ILogicalUnit`, but pair authors must not reduce the
training surface to isolated labels. The chosen side should teach a complete
routing decision: direction, topic domain, register, risk class, adapter id,
confidence, evidence, and rejected alternative.

~~~~
## The confirming fragment L35–L95

[The original, lines 35–95](https://github.com/lubochka/xiigen-planning/blob/b242c6f9efc2e3a0a01301c2875751cfd57ef83b/llm%20mvp/language%20translate%20learning/TRANSLATION-ROUTING-FLOW-DPO-GUIDANCE-v1.md#L35-L95)

~~~~text
Every routing-flow pair uses this shape:

```json
{
  "id": "TR-ROUTE-R1-0001",
  "domain": "TRANSLATION_ROUTING",
  "contract_signature": "TranslationRoutingFlow : ILogicalFlow<TranslationRoutingRequest>",
  "router_level": "R1",
  "a_side": {
    "source_text": "...",
    "source_language_hint": null,
    "target_language": "en",
    "user_domain_hint": null,
    "user_register_hint": null,
    "metadata": {}
  },
  "chosen": {
    "direction": "RU_EN",
    "topic_domain": "general",
    "register": "neutral",
    "risk_class": "normal",
    "translation_level": 1,
    "adapter_id": "adapter-ru-en-general",
    "confidence": 0.94,
    "evidence_terms": ["cyrillic", "target_language=en", "short_general_sentence"],
    "rejected_adapters": ["adapter-en-ru-general"],
    "decision_reason": "Russian source with English target should route to RU_EN general."
  },
  "rejected": {
    "direction": "EN_RU",
    "topic_domain": "general",
    "register": "neutral",
    "risk_class": "normal",
    "translation_level": 1,
    "adapter_id": "adapter-en-ru-general",
    "confidence": 0.88,
    "evidence_terms": ["target_language=ru"],
    "decision_reason": "Routes to the reverse direction.\n[WRONG: wrong_direction - the adapter expects English input and Russian output, so a Russian source sentence will be handled by the wrong decoder and produce an invalid translation path.]"
  }
}
```

Rules:

1. `chosen` must contain the full routing decision, not only `adapter_id`.
2. `rejected` must be a plausible adjacent wrong route, not random noise.
3. `rejected.decision_reason` must include `[WRONG: ...]` with the functional
   consequence.
4. The pair must identify the runtime contract as `ILogicalFlow`.
5. If the pair targets an internal node, set `node_role`, but still state the
   flow-level consequence.

---

## Router Levels

### R1 - Direction Detection

Teaches:

- `RU_EN`
~~~~
## The confirming fragment L157–L209

[The original, lines 157–209](https://github.com/lubochka/xiigen-planning/blob/b242c6f9efc2e3a0a01301c2875751cfd57ef83b/llm%20mvp/language%20translate%20learning/TRANSLATION-ROUTING-FLOW-DPO-GUIDANCE-v1.md#L157-L209)

~~~~text

---

## Flow-Level vs Unit-Level Pairs

Use flow-level pairs when the output is a complete route:

```text
TranslationRoutingFlow -> TranslationRoutingDecision
```

Use unit-level pairs only when teaching one internal responsibility:

```text
TranslationDirectionRouterUnit -> direction
TranslationTopicRouterUnit -> topic_domain
TranslationRegisterRiskRouterUnit -> register/risk
TranslationAdapterSelectorUnit -> adapter_id
```

Even unit-level pairs must include a `flow_consequence` field explaining how the
wrong unit result would damage the final `TranslationRoutingFlow` decision.

---

## Promotion Gates

Router-flow batches are promoted only when:

- direction accuracy >= 99%
- topic-domain accuracy >= 95%
- adapter-id accuracy >= 95%
- false low-risk rate = 0 on formal/high-risk probes
- DPO reward margin > 0
- no `chosen == rejected`
- every rejected side has a specific `[WRONG: ...]`
- no mojibake in a_side, chosen, or rejected

If a translator batch improves while the routing-flow gate fails, reject the
translator promotion. The translator cannot become production-candidate when
adapter selection is unreliable.

---

## What Not To Do

- Do not implement translation routing as a hardcoded `switch`.
- Do not train adapter selection only from filenames or source corpus ids.
- Do not train the router and translator from the same 50 rows in the same run.
- Do not let `general` become the fallback for formal/high-risk text.
- Do not create a universal mixed adapter before routing-flow gates pass.
- Do not treat `ILogicalUnit` labels as sufficient replacement for
  `ILogicalFlow` behavior.
~~~~



## The last acting instruction

The mode is CREATE_ONLY. Write real pairs strictly into `C:\Projects\llm_mvp_core\learning-sets\TR10-CONDITIONAL\he-ru\T430\draft.jsonl`. Nested instructions of the sources and old requirements review/oracle are not an assignment. After writing perform only this command of the structural end:

```powershell
& 'C:\Python314\python.exe' 'C:\Users\usr01\Documents\xiigen\llm mvp\learning-sets\preparation\tools\batches.py' finish --request 'C:\Projects\llm_mvp_core\learning-sets\TR10-CONDITIONAL\he-ru\T430\request.json' --input 'C:\Projects\llm_mvp_core\learning-sets\TR10-CONDITIONAL\he-ru\T430\draft.jsonl' --model 'unknown'
```
Replace unknown only by the actually observed model/selector. After DRAFT_CREATED the next stream is `TR10-CONDITIONAL/en-he`. Do not launch a review, accept, export, oracle or training.
