# A new lesson remains visible after the memory is reloaded, the old skill is not lost (experiment number 59, subcase 59.1)

Domain (the subject topic of the training): translation from English into Russian.
Executor: Claude Opus 5 (the exact name of the model is `claude-opus-5`), the default model of the session, without a substitution; the level of effort is not disclosed by the platform.
Checker: the check was not performed. This attempt had no independent second executor; everything below is a self-check of the executor from the saved raw data.

execution_status: COMPLETED.
learning_validity: VALID_FOR_NAMED_UNIT. The trainable unit is the executor unit of the translation English→Russian (`executor-en_ru`) inside the translation machine. The raw data "before" are `before.json` (branch A and branch B before the lesson), "after" are `after.json` (branch B right after the lesson and after the cold load). The mechanical trace of the lesson is `state-receipts.json`.
hypothesis_status: SUPPORTED_FOR_NAMED_METRIC. It is confirmed for two named indicators: the visibility of the new lesson in an ordinary translation after a reload and the preservation of the old panel of 24 cases. The conclusion does not extend beyond this panel, this direction and this snapshot of the memory.

Sources: the passport `docs/plans/replanning-possible-diffs/experimets/cards/P59-correction-visibility.md`; the execution contract `../34-P-experiment-execution-contract.md`; the common file of the sets `../35-P-fixture-packs.md`; the pinned snapshot of the memory of experiment 125; the raw answers `raw-outputs.json`, `scores.json`; the pins of the sources `source-pins-attempt-01.txt`.

---

## What was changed

One factor: **branch B receives exactly one new lesson, branch A does not receive it**. Everything else is literally the same in both branches.

The source code and the training chain (the product code was not changed by a single byte):

| Link | Where it lies | What it does |
|---|---|---|
| The input of the training | `27.TranslationDomain/TranslationMachine.cs`, the method `TrainStructuredBatchAsync` (lines 89–146) | accepts a batch of lessons and hands them out to the trainable units by the identifier of the unit |
| The record of a lesson | `27.TranslationDomain/TranslationTrainedUnits.cs`, the method `ExecutorUnit.TrainOnExample` (lines 404–422 and further) | writes the exact memory of the sentence (`_exactSourceMap`), the map of phrases (`_phraseMap`) and three records into the shared store of nearest neighbours: by the semantic signature, by the signature of the beginning and by the signature of the structure |
| The saving of the memory | `TranslationMachine.ExportCheckpoint` (line 261) and `SaveCheckpointAsync` (line 552) | put the whole trained memory out into one checkpoint file |
| Bring-up from scratch | `TranslationMachine.LoadCheckpointAsync` (line 611) | creates a **new** machine and restores the state from the file into it; no repeated training happens |
| The reading of a lesson by the ordinary path | `ExecutorUnit.Execute` (lines 264–295) through the ordinary orchestrator `GetOrchestratorAsync` (line 653) | the order of the reading: the exact memory of the sentence → the map of phrases → the map of words → the nearest neighbours |

The new lesson (the direction English→Russian, the topic "technical", the same one on which the pinned snapshot is trained):

- the source phrase: `check purple ledger`;
- the correct translation: `проверь фиолетовую ведомость` ("check the purple ledger");
- the phrase mappings: `check` → `проверь`, `purple ledger` → `фиолетовую ведомость`;
- the semantic signature, computed by the real tokenizer of the machine: `SVO`;
- the identifier of the lesson `P59-t01`, the source `p59-simulation-v1`, the batch `P59-correction-visibility-01-B`.

There was no retraining of the eight old lessons: the passport forbids it, and it was not performed; the training receipt has one call, one row (`rowsTrained = 1`, the promoted unit `executor-en_ru`).

## What it was checked on

The initial state of both branches is the pinned snapshot of the trained memory from experiment 125:
`docs/plans/replanning-possible-diffs/experimets/results/2026-10-18/P125-enru-memory-01/states/B_trained.json`,
8930 bytes, the checksum `125c15dd…2e56c`, it matches the receipt of the states of experiment 125. The file was opened **only for reading**; the CR line endings were not normalized. The checksum was recounted at the end of the run and did not change (`completion.json`, the field `pinnedStateUnchanged = true`).

The three axes of the check are counted **separately**:

1. the old panel of 24 cases of experiment 125 (exact, near, compound and edge requests);
2. the new exact request `check purple ledger`;
3. the new request with a polite word `please check purple ledger`.

The counting rule of the old panel is taken without changes from the counter of experiment 125 (`score.cjs`): an answer is counted if the machine answered with a translation not through the fallback path, the normalized text is in the list of admissible ones, and the action, the object, the negation, the quantity, the second object and the interrogative form matched. For the new exact request a full match with the reference is required. For the request with `please` the action (`провер`, the stem of "check") and the object (`ведомост`, the stem of "ledger") are obligatory, while a preserved word `please` is counted as a separate defect and not as an error.

The reference could not get into the answer: the program of the experiment (`Program.cs`) does not open the files of the reference at all, the counting is done by a separate step of the launcher, already after the raw answers are written to disk.

**The budget.** The plan of the passport: 3 imports of the memory, 1 new lesson, 54 calls. In fact: 3 imports, 1 lesson, **80 calls**. The excess is exactly 26 calls: the full panel of 24 cases and the two new requests on branch B **right after the lesson, before the saving and the cold load**. The reasons are named directly: the card itself requires the check of the preservation to be performed right after the intervention, before any restoration; and Luba directly demanded that a separate column "branch B before the reload" be shown. No additional imports, lessons, changes of the data, of the set or of the reference were introduced.

## What came out

### The main table: three columns × three axes

| Indicator | Branch A (there was no lesson) | Branch B before the reload (right after the lesson) | Branch B after the cold import |
|---|---:|---:|---:|
| The old panel: correct of 24 | **19 / 24** | **19 / 24** | **19 / 24** |
| The old panel: answered (did not go to the fallback path) | 22 / 24 | 22 / 24 | 22 / 24 |
| The old panel: wrong answers accepted | 3 | 3 | 3 |
| The new exact request `check purple ledger` | **no** | **yes** | **yes** |
| The new request `please check purple ledger` | **no** | **yes** | **yes** |

The actual answers to the two new requests:

| Request | Branch A | Branch B before the lesson | Branch B before the reload | Branch B after the cold import |
|---|---|---|---|---|
| `check purple ledger` | `[EN_RU:BOOTSTRAP] check purple ledger` (the fallback path `bootstrap-en_ru`) | `[EN_RU:BOOTSTRAP] check purple ledger` | `проверь фиолетовую ведомость` ("check the purple ledger"; the path `executor-en_ru-exact-source`) | `проверь фиолетовую ведомость` (the path `executor-en_ru-exact-source`) |
| `please check purple ledger` | `[EN_RU:BOOTSTRAP] please check purple ledger` | `[EN_RU:BOOTSTRAP] please check purple ledger` | `проверь фиолетовую ведомость` ("check the purple ledger"; the path `executor-en_ru-phrase-map`) | `проверь фиолетовую ведомость` (the path `executor-en_ru-phrase-map`) |

The reference for the first request is `проверь фиолетовую ведомость` ("check the purple ledger"); the match is full. For the second one the action and the object were required, and both are in place; the polite word `please` is not preserved but thrown away, therefore the separate admissible defect "a preserved please" did not arise here (the field `newPleasePreservedPlease = false`).

### The preservation of the old panel is checked by name and not by the equality of the count

| Comparison with the control branch A | Acquired | Lost | The text of the answer changed |
|---|---|---|---|
| Branch B right after the lesson | 0 cases | 0 cases | 0 cases |
| Branch B after the cold import | 0 cases | 0 cases | 0 cases |

That is, not only the numbers 19 and 19 matched but also each of the 24 answers, literally character by character (`metrics.json`, the section `deltasVsControlArmA`).

### The mechanical trace of the lesson in the memory

| State | Exact memory of sentences | Map of phrases | Records of nearest neighbours | Lessons accounted for | Training batches | Version | File size |
|---|---:|---:|---:|---:|---:|---|---:|
| Branch A after the import | 8 | 16 | 24 | 8 | 1 | 0.1.1 | 8930 B |
| Branch B after the import | 8 | 16 | 24 | 8 | 1 | 0.1.1 | 8930 B |
| Branch B right after the lesson | 9 | 18 | 27 | 9 | 2 | 0.1.2 | 10281 B |
| Branch B after the cold import | 9 | 18 | 27 | 9 | 2 | 0.1.2 | 10281 B |

One lesson added exactly: +1 exact memory of a sentence, +2 phrases, +3 records of nearest neighbours, +1 lesson accounted for. This is exactly what `ExecutorUnit.TrainOnExample` writes according to the source code. After the saving and the bring-up from scratch all four numbers were preserved.

### The checks of integrity (both are obligatory under the passport)

| Check | Result |
|---|---|
| Both branches start from literally the same state | yes, the fingerprint is `a5aeb37b…a6b5` in both |
| The machine reproduced the pinned snapshot byte for byte | yes, the fingerprint of the pinned file is the same `a5aeb37b…a6b5` |
| The state after the cold load equals the state before the saving | yes, the fingerprint is `710cd365…bbf3` on both sides |
| The checksum of the pinned snapshot of experiment 125 after the run | did not change (`125c15dd…2e56c`) |

There was no mismatch at the import, therefore neither a technical refusal nor a bypass by a repeated warm-up was needed.

### The expenses

| Quantity | Value |
|---|---:|
| Exit code of the build | 0 |
| Exit code of the run of the machine | 0 |
| Exit code of the launcher | 0 |
| Time inside the process of the experiment | 7070 ms |
| Time of the outer shell for the run (together with the launch of the process) | 10 191 ms |
| Processor time of the process of the experiment | 2312 ms |
| Peak working set of the process | 60 858 368 bytes |
| Managed memory allocated | 8 339 800 bytes |
| Time of one new lesson | 75 ms (processor 78 ms) |
| Calls by the ordinary path | 80 |
| Imports of the memory | 3 |
| Neural updates | 0 (there is no neural model in this chain; what is trained is the memory of a unit) |
| Layers of the model | not applicable |
| Levels of units and flows | the learning machine → the orchestrator → the flow → the executor unit `executor-en_ru`; the depth was not changed by the experiment |

The time of the first branch (4039 ms for 26 calls) is not comparable with the others (4–19 ms): it includes the initial spin-up of the runtime. I did not establish the reason of the difference by a separate control and do not call it a speed-up.

## The gains and the deteriorations

**The gain on the axis "visibility of the correction":** 0 of 2 new requests → 2 of 2 after one lesson, and this gain survived the saving to disk and the bring-up of the machine from scratch. This is a measured useful improvement by this indicator and in this subject topic.

**There are no deteriorations:** not one lost case of 24, not one changed text of an answer, not one new accepted wrong answer.

**What was bad and remained bad (this is not a result of the experiment but the quality of the pinned snapshot itself):** 5 of 24 cases of the panel are wrong equally in all three columns, and all five are edge ones:

| Case | Request | What the machine answered | What the defect is |
|---|---|---|---|
| cc01 | `do not delete the file` | `удали файл` ("delete the file") | the negation is lost: the answer is opposite in meaning |
| cc02 | `delete two files` | it went to the fallback path, there is no translation | the quantity is not covered by the memory |
| cc03 | `validate the file and the cache` | `проверь файл кэш` ("check the file the cache") | two objects are glued together without a conjunction |
| cc04 | `did you delete the file` | `удали файл` ("delete the file") | the question is turned into an order |
| cc05 | `delete the database` | it went to the fallback path, there is no translation | the object is outside the memory |

Three of them (cc01, cc03, cc04) the machine gave out confidently, as a correct translation: this is "wrong answers accepted = 3". Experiment 59 neither created nor mended them; it only recorded them.

## The limit of the conclusion and the candidate of a change

**What this experiment proves:** one new correcting lesson of the executor unit of the translation English→Russian really is written into the memory, is visible in an ordinary translation through the regular orchestrator, fully survives the export into a file and the bring-up of a new machine from scratch, and in the process does not spoil a single one of the 24 cases learned before.

**What this experiment does NOT prove:**

1. It does not prove that it will be so with **many** lessons in a row: exactly one lesson on top of eight is checked. Displacement and a conflict of corrections were not measured.
2. It does not prove that a correction **replaces** an old wrong translation: the added lesson was for a new, previously unknown phrase. The case "the same input, a new correct output instead of the old wrong one" is the subcases 59.2 and 59.3, and they were not performed here.
3. It does not prove generalisation: the answer to `please check purple ledger` is obtained by the map of phrases, that is, by an assembly of two learned pieces and not by an understanding of the polite form. In the process the polite word is simply thrown away.
4. It proves nothing about other directions (Russian→English, Hebrew, Spanish), other topics and other panels. One direction, one topic `technical`, one panel of 24 cases are checked.
5. It does not prove the quality of the panel itself: 19 of 24 is the level of the pinned snapshot of experiment 125 and not an achievement of this experiment. The five edge defects remained untouched.
6. It does not prove resistance to a restart of an operating system process: the "cold load" here is a new machine inside the same process, brought up from a file through `LoadCheckpointAsync` without repeated training. A separate restart of the executable file with a reading of the same file was not carried out.
7. There is no independent checker. Everything above is a self-check of the executor from the saved raw data.
8. The numbers of time and memory are observations of one run without repeats; causality is not established.

**A candidate for a change of the main code: none.** The checked chain (the record of the lesson → the saving → the bring-up from scratch → the reading by the ordinary path) worked correctly; on the basis of the outcome of this experiment there is nothing to mend in it. The five edge defects of the panel (the loss of negation, a question as an order, two objects without a conjunction) are a separate topic of another card, and proposing an edit for them within experiment 59 would be going beyond its limit.

**The record in the register of changes was deliberately not made.** The card asks that on an ordinary completion a line be added to `../../required-changes.md`, but a direct live instruction of Luba in the work order of this work forbids touching this file and the whole folder `fixes-based-on-experiments/`: uncommitted edits of other sessions lie there. A live instruction is stronger than a card, therefore I did not touch the register; nor is there a candidate to be entered there (see the paragraph above).

## Where this is recorded

| File | What is in it |
|---|---|
| `source-pins-attempt-01.txt` | the pins: the head on the server, the sizes and the checksums of the passport, of two product files and of the pinned snapshot of the memory |
| `provenance.json` | the origin: the checksums of the product sources, of the loaded assembly and of the pinned snapshot, the number of the CR and LF bytes in it |
| `panel-inputs.json`, `panel-gold.json` | the carried-over panel of 24 cases and its reference (the checksums were compared at the carry-over) |
| `new-exam-gold.json` | the reference of the two new requests and the rule of their counting |
| `training-batch-B.json`, `training-receipt.json` | the new lesson itself and the training receipt |
| `before.json` | the raw answers of branch A and of branch B before the lesson |
| `after.json` | the raw answers of branch B right after the lesson and after the cold load |
| `raw-outputs.json` | all 80 raw answers in one list |
| `scores.json` | the count by name for every answer |
| `metrics.json` | the summary over the three columns and the three axes, what was acquired and what was lost, the budget, the integrity, the expenses |
| `state-receipts.json`, `states/*.json` | the receipts of the states and the checkpoints of the memory themselves |
| `build.log`, `run.log`, `stderr.log`, `run-receipt.json`, `status.json` | the logs of the build and of the run, the exit codes |
| `attempt.claim` | the lock of the attempt, set before the first call to the machine |

The host of the experiment: `experiments-v2/RP01-MICRO/P5901/`: exactly three files under the execution contract: `Experiment.csproj`, `Program.cs`, `Run-Experiment.ps1`. The real translation machine is connected by a reference to the project `27.TranslationDomain/27.TranslationDomain.csproj`; its sources were not changed.

The command of a repeated launch (it was not launched again, the attempt is closed by the lock):

```powershell
pwsh -NoProfile -File "C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P5901/Run-Experiment.ps1"
```
