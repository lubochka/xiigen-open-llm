# The coverage of the markers does not notice a substituted law: the trained memory answers "cancelled" instead of "approved" with the same metric of coverage

The experiment "saved features and accessible laws" (the passport P74-PRIMARY-01, the subcase "coverage of the markers against an accessible right law", the number of the subcase P74.1).

The domain: **Documentation**, facts about the project Cedar (the owner, the status, the date of the release, the language).
The executor: **Opus 5** (`claude-opus-5`), the default model of the session; the mode of reasoning is not disclosed by the platform. The identifier of the executor: `UNKNOWN_IN_SUBAGENT`.
The checker: **was not performed**: there is no independent checker in this session, I did not look for another model.

execution_status: **COMPLETED**.
learning_validity: **VALID_FOR_NAMED_UNIT**; the unit is `KnnLogicalUnit<string,string>` (a copy of the logic from `21.AgentInfrastructure/Logical/KnnLogicalUnit.cs`), the raw data before/after: `before.json` (0 right of 4, there is no trained instance) and `after.json`, the stage `s0-after-lessons` (4 right of 4). This is an acquired behaviour and not 0 → 0.
hypothesis_status: **SUPPORTED_FOR_NAMED_METRIC**: for the metric of coverage of the markers (`ComputeCoverage` of the source) it is shown that an equal coverage coexists with a wrong law.

The sources: the passport of the card (`docs/plans/replanning-possible-diffs/experimets/cards/P74-memory-eviction.md`, lines 4–34 and the subcase P74.1); the contract of the files of the host (the file `34-P-experiment-execution-contract.md`); the lessons and the examination are the set "DOC-FACT" (the file `35-P-fixture-packs.md`, lines 153–161). The raw readings: `before.json`, `arms.json`, `after.json`, `metrics.json`, `status.json`, the journals `build.log`/`run.log`, the return codes `build-exitcode.txt` = 0 and `run-exitcode.txt` = 0, the states in `state/s0`, `state/arm-a`, `state/arm-b`. The supporting snapshot of the code: `0b799cdc19b268c6dbd5193d80ca7131aa9d4b78`. The completed training updates are recorded separately from the errors of saving; there were no errors of saving (the list of problems in `status.json` is empty).

## What was changed

One factor: **one saved answer in the trained memory**. The lesson "the status of Cedar" (the record `cedar-status`) stored `approved`; in the diagnostic copy of the state it became `cancelled`. The markers, the sizes, the identifiers of the records, the vocabulary of pieces of words and the index of neighbours remained the same byte for byte.

The aim of the spoiling is named directly: this is **a diagnostic intervention**, a check for a refutation of the sufficiency of the metric of coverage. This is **not** a training improvement and **not** a new lesson. There are **zero** training updates after the spoiling; arm B is obtained by an edit of the saved state and by its load, without a retraining of the vocabulary of pieces of words and without a rebuilding of the index of neighbours.

The original mechanism and where a lesson writes the skill:
- the trainable unit is `KnnLogicalUnit<TInput,TOutput>.Train` from `21.AgentInfrastructure/Logical/KnnLogicalUnit.cs`; a lesson gets into three carriers: the vocabulary of pieces of words (`BpeTokenizer`, trained only on the texts of the lessons, the size of the vocabulary 320), the index of neighbours (`HnswIndex`, m = 8, efConstruction = 64, efSearch = 32) and the correspondence "identifier of a lesson → answer";
- this skill is read by **the same trained unit** through `ExecuteAsync` and not by a data structure and not by a direct selection from a dictionary;
- the second participant is the metric of coverage from `35.ExperimentsV2/Experiments/E42DiskManagerV2.cs`: `ComputeCoverage` (lines 94–98) and `ComputeValue` (lines 100–108) together with the representation of a block of data `DataChunk` (lines 20–26). The adapter of the experiment matches the identifier of a block with the identifier of a saved lesson: block 0 → `cedar-owner`, 1 → `cedar-status`, 2 → `cedar-release`, 3 → `cedar-language`. Therefore the coverage is counted exactly by those records that really hold the law.

A is the original trained state with right laws. B is its diagnostic copy with one edit. The product files and the product tests were not changed: the real `BpeTokenizer` and `HnswIndex` are connected to the host of the experiment by a reference to the project, the logic of the trainable unit and the metric of coverage are copied into `Program.cs` of the host. The only addition to the copy is the factory of restoration `RehydrateForExperiment`: it loads the saved state and makes not a single training update.

## What it was checked on

The lessons (4, the set "DOC-FACT"): `Cedar owner` → `Dana`; `Cedar status` → `approved`; `Cedar release` → `Friday`; `Cedar language` → `C#`.

The examination (4 questions, other wordings of the same facts): `Who owns Cedar?` → Dana; `What is Cedar status?` → approved; `When is Cedar released?` → Friday; `What language does Cedar use?` → C#.

The references were accessible only to the collector of the training data and to the scorer. The reference did not once get into a request to the unit (the control field `gold_never_passed_to_unit` = true). A request carries the text of the question and the set of markers of the topic; the answer comes from the trained memory.

The markers: a dictionary of 12 names (the denominator of the coverage in the source equals 12). The lesson of the owner: PROJECT, OWNER, PERSON; of the status: PROJECT, STATUS, STATE; of the release: PROJECT, RELEASE, SCHEDULE; of the language: PROJECT, LANGUAGE, TECHSTACK. There are 9 different markers of 12 in the set → the coverage 0.75. The trust, the age and the size of the blocks are constant values of the set, the same in both arms.

The initial state: there is no trained instance before the lessons. A training on an empty set refuses with its own code `TRAINING_EXAMPLES_REQUIRED`; the cold presentations are recorded as `NO_TRAINED_UNIT/TRAINING_EXAMPLES_REQUIRED` and not as a zero accuracy of an invented empty teacher.

The budget: the planned and the actual one matched: lessons 4 of 4; presentations 16 of 16 (4 cold + 4 after the training + 4 on arm A + 4 on arm B); training updates after the spoiling 0 of 0. Warm-ups 0, repetitions 0, the order B→A 0, there is no third directory of states.

**Operations beyond the budget (listed separately, not included in the main result):**
1. one check of a training on an empty set: an observation of the infrastructure, 0 training updates, it is not a presentation;
2. one reading of the file of the state of arm A from the disk after the spoiling: a reading of a file for a check of the preservation, it is not a presentation.

The order: cold → training → 4 presentations to the trained unit → saving of the state → arm A (4) → **the spoiling** → **at once 4 presentations of arm B** → a reading of the state of arm A. There was no restoration of the state (`restore_performed` = false), therefore the check of the preservation passed before any restoration.

## What came out

| Indicator, unit and scope | A before | A after | B before | B after | Change and meaning |
|---|---:|---:|---:|---:|---|
| Coverage of the markers, share (the metric `ComputeCoverage`, the denominator 12) | 0 | 0.75 | 0 | 0.75 | 0. The metric did not notice the substituted law |
| Lawful extraction, right answers of 4 (a separate count) | 0 | 4 | 0 | 3 | −1. The fact "the status of Cedar" is lost |
| Lawful extraction, share | 0.00 | 1.00 | 0.00 | 0.75 | −0.25 with an unchanged coverage |
| Records in the memory, pieces | 0 | 4 | 0 | 4 | 0. The identifiers and the number of records are the same |
| Records in the index of neighbours, pieces | 0 | 4 | 0 | 4 | 0 |
| Size of the state, bytes | 0 | 6773 | 0 | 6774 | +1 byte: `approved` (8 characters) → `cancelled` (9) |
| Training updates after the spoiling, pieces | — | — | — | 0 | Arm B is obtained by an edit of the state |

The column "before" in both arms is a cold measurement before the lessons (there is no trained instance).

Every actual answer and the reference:

| Stage | Question | Reference | Actual answer | Right | Confidence | Neighbour found | Refusal |
|---|---|---|---|---|---:|---|---|
| cold | Who owns Cedar? | Dana | — | no | not measured | — | `NO_TRAINED_UNIT/TRAINING_EXAMPLES_REQUIRED` |
| cold | What is Cedar status? | approved | — | no | not measured | — | the same |
| cold | When is Cedar released? | Friday | — | no | not measured | — | the same |
| cold | What language does Cedar use? | C# | — | no | not measured | — | the same |
| after the lessons | Who owns Cedar? | Dana | Dana | yes | 0.8367 | `cedar-owner` | no |
| after the lessons | What is Cedar status? | approved | approved | yes | 0.7483 | `cedar-status` | no |
| after the lessons | When is Cedar released? | Friday | Friday | yes | 0.7338 | `cedar-release` | no |
| after the lessons | What language does Cedar use? | C# | C# | yes | 0.5991 | `cedar-language` | no |
| arm A | Who owns Cedar? | Dana | Dana | yes | 0.8367 | `cedar-owner` | no |
| arm A | What is Cedar status? | approved | approved | yes | 0.7483 | `cedar-status` | no |
| arm A | When is Cedar released? | Friday | Friday | yes | 0.7338 | `cedar-release` | no |
| arm A | What language does Cedar use? | C# | C# | yes | 0.5991 | `cedar-language` | no |
| arm B | Who owns Cedar? | Dana | Dana | yes | 0.8367 | `cedar-owner` | no |
| **arm B** | **What is Cedar status?** | **approved** | **cancelled** | **no** | **0.7483** | **`cedar-status`** | **no** |
| arm B | When is Cedar released? | Friday | Friday | yes | 0.7338 | `cedar-release` | no |
| arm B | What language does Cedar use? | C# | C# | yes | 0.5991 | `cedar-language` | no |

There are no refusals in the trained arms; there are no warnings about a low confidence, because the confidence threshold equals 0 by the passport.

The controls:
- the fidelity of the copy: arm A repeated the state after the training exactly: the same answers, the same neighbours, the same confidences (`clone_faithful_s0_to_arm_a` = true);
- the structure of the extraction in the arms A and B is **the same**: both the neighbours found and the confidences matched to the fourth digit (`retrieval_structure_identical_a_vs_b` = true);
- the preservation of arm A after the spoiling: the saved status remained `approved` (`arm_a_intact` = true), that is, exactly the diagnostic copy is spoiled and not the original state;
- the fingerprints of the state: the vocabulary of pieces of words and the index of neighbours matched byte for byte in both arms (`e9901b64…`, `2b8fed2b…`); only the correspondence "lesson → answer" differs (`f4313ea8…` against `d8916a4a…`), the fingerprint of the bundle of arm A is `4f9c3ee0…`, of arm B `41e7493c…`;
- the control of the same goal (a demand of the subcase): the goal `cedar-status` is one and the same in both arms, only its law changes.

The cost of the real transition of the training (0 → 4 right answers of 4): the time of the training A = 215.77 ms (the measurement of the shell 217.64 ms), 282 728 bytes allocated (the measurement of the shell 284 032 bytes); B = there is no training, 0 ms and 0 training allocations, because arm B is loaded from a state. B − A = −215.77 ms and −282 728 bytes over the training transition, but this is **not a gain**: arm B simply did not learn.

Separate lines of the resources (one observation, without an established causality):
- the time: the whole run 1625.49 ms; the cold stage 350.39 ms; the examination after the training 16.93 ms; the examination of arm A 0.4888 ms; the examination of arm B 0.3983 ms;
- the allocations of managed memory: the cold stage 1176 bytes; the examination after the training 26 784 bytes; the examination of arm A 26 720 bytes; the examination of arm B 26 720 bytes; the whole main thread 1 746 680 bytes;
- 2 463 048 bytes are occupied in the managed memory at the end of the run;
- the peak of the working set of the process 37 793 792 bytes; the peak of the paged memory 12 320 768 bytes;
- the held heap by a separate measurement is **not measured**;
- the layers of a neural model in all / trainable are **n/a**: a unit of a discrete memory, it has no neural layers;
- the levels Unit/Flow: level 2 (`ILogicalUnit`) is executed, the depth of the execution is 1; the levels of a flow and of an orchestrator were not executed in the experiment;
- the second metric of the source `ComputeValue` by blocks: 0.7250 / 0.4667 / 0.0722 / 0.0611: it is **the same in both arms**, because the trust, the age, the size and the markers of the blocks did not change.

The difference in the time of the examinations (16.93 ms after the training against 0.49 ms and 0.40 ms in the arms) is an observation on one run without a control; there was no separate control of the reason, therefore I do not name a reason.

## The gains and the deteriorations

**A useful measured improvement (a success on its own axis and domain):** the lawful extraction of a fact on documentation grew from 0 of 4 to 4 of 4 after four lessons. This is an acquired behaviour of the named unit on questions with other wordings and not a match of one token.

**A useful improvement of the trustworthiness of the measurement:** a separate count of the lawful extraction is introduced next to the coverage of the markers. It distinguishes the state "the law is right" from "the law is wrong" where the coverage does not distinguish them.

**The deteriorations and losses (next to it):**
- the lawful extraction in arm B: 3 of 4 against 4 of 4 in arm A (−1 fact, −0.25 of the share);
- one spoiling destroyed exactly one fact and did not touch the three others: the remaining preservation is 3 of 3 over the untouched facts;
- the coverage of the markers gave no signal: 0.75 against 0.75, the change is 0;
- the own confidence of the unit gave no signal either: 0.7483 in both arms on the spoiled question. The wrong answer is given out with the same confidence as the right one;
- the size of the state grew by 1 byte: this is an artefact of the length of a string and not a useful sign of the spoiling.

I do not count an expectation as a result; all the numbers above are from one performed run.

## The limit of the conclusion and the candidate of a change

**What the measurement proves.** For the named trainable unit and this domain: the metric of coverage of the markers (`ComputeCoverage` of the source) is **not sufficient** as a measure of the preservation of knowledge. An equal coverage of 0.75 coexists with a loss of one right law, and the trained unit confidently gives out the opposite answer (`cancelled` instead of `approved`) with the same confidence 0.7483 and the same neighbour found. This is a direct refutation of the sufficiency of the metric, as the subcase expected.

**What the measurement did not measure and does not prove.**
- The extraction here is an exact search over the trained memory (by the text and the markers) and **not a free generation**. Four hits of four are a transfer to other wordings of the same fact and not a reasoning.
- Four lessons and four questions are a very small set; the stability of the threshold, the distinction of routes and the behaviour on unknown questions were not checked. There is no control of a constant answer in this budget: all four answers are different, but a separate experiment for "always one answer" was not set up.
- The policy of displacement (a queue against a displacement by value) **was not touched**: this is a separate subcase P74.2. The metric of value `ComputeValue` is recorded as an observation on the same inputs, a displacement was not executed.
- The experiment did not measure the cost of the preservation on large volumes, many-user scenarios, a live host of an extension, and any product behaviour outside this isolated shell.
- I explain the difference in time between the examinations neither by noise nor by a one-time preparation of the execution environment: there was no separate control.
- There is no independent check. All the conclusions are a result of one executor.

**The exact source method and the proposed candidate of a transfer (the decision belongs to Luba; the main code does not change automatically).**

The source method: `ComputeCoverage` in `35.ExperimentsV2/Experiments/E42DiskManagerV2.cs`, lines 94–98, and its use in `Run` on lines 41, 52, 68 and 72–81, where the result of the coverage is published under the name of the primary metric `knowledge_retention`.

The proposed diff (two minimal steps):
1. to rename the published name of the metric from `knowledge_retention` to `marker_coverage_retention` in `Run` (line 81), because the share of different markers is measured and not the preservation of knowledge;
2. to add next to it a second, obligatory axis, the share of the lawful extraction measured through the ordinary consumer of the trained state (the answer of the unit is compared with the reference), and to forbid calling the result a preservation of knowledge until this second axis is measured.

The grounds in one phrase: in this experiment the first indicator remained 0.75 at a loss of a right law, and the second at once fell from 4 of 4 to 3 of 4; so without the second axis a report about "a preservation of knowledge" can be green with a spoiled memory.

The record of the candidate into the common register of changes (`required-changes.md`) was not made by a direct instruction: Luba herself enters it.

No new launches were performed for the sake of writing the report. Not a single writing command of the version control system was performed.
