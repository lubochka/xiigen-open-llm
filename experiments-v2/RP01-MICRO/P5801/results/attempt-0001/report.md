# Experiment 58, subcase 58.1: the "rejected" side gets into the lesson but does not get into the memory

Domain: translation from English into Russian. Executor: Opus 5 (`claude-opus-5`), the default session mode, without a reassignment.
The checker: an independent check was not performed.

execution_status: **COMPLETED**.
learning_validity: **VALID_FOR_NAMED_UNIT**. The training took place: after eight lessons the executor unit of the direction "English→Russian" (`executor-en_ru`) answers the lessons themselves 8 of 8, and before the training 0 of 8; there are now 9 exact sources in its memory (8 lessons plus one correcting one). The raw data before/after: `after.json` (the sections `panelDoObucheniya`, `kontrolPoUrokam`, `panelPosleNachalnogoObucheniya`), the snapshot of the memory `../../shared/S0.json`.
hypothesis_status: **NOT_SUPPORTED_IN_VALID_COMPARISON**. Replacing the prepared string of the corpus by the actual wrong answer did not change a single answer and did not change a single byte of the trained memory.

Sources: the passport `docs/plans/replanning-possible-diffs/experimets/cards/P58-feedback-learning.md`; the set T-ENRU from `docs/plans/replanning-possible-diffs/experimets/35-P-fixture-packs.md`; the bindings to the sources: `source-pins-attempt-01.txt`; the commands: `../../Run-Experiment.ps1` and `../../Run-StateCheck.ps1`.

---

## What was changed

One factor: **what is put into the "rejected" side of the correcting lesson**.

- Arm A: the prepared string of the corpus `[WRONG: missing translation]`.
- Arm B: the actual wrong answer that the machine itself gave out to the same request.

The "chosen" side (the reference translation), the identifier of the pair, the source, the direction, the name of the batch and the way of constructing the signature are the same in both arms. This is confirmed by a line-by-line comparison of the two constructed lessons in `arms.json` -> `razlichiyaUrokov`: `vseStoronyVybranoSovpadayut = true`, `vsePodpisiSovpadayut = true`.

A is the real code of the product, connected by a reference to the project `27.TranslationDomain`, without a single edit of the product. The lesson is built by `TranslationStructuredBatchBuilder.BuildGeneralBatch`, trained by `TranslationMachine.TrainStructuredBatchAsync`, the memory is written by `SemanticTokenizerUnit.TrainOnExample`, `ExecutorUnit.TrainOnExample` and `QualityVerifierUnit.TrainOnExample`. The lesson is read by the ordinary consumer: `GetOrchestratorAsync` -> `TranslationRoutingFlow` -> the final text of the translation.

The reference is pinned before the run: `before.json` is written to disk before the build, the program of the experiment reads it as an input and refuses to work without it. The reference cannot be fitted to the result: it is not an output of the program.

## What it was checked on

The set T-ENRU: 8 training rows and 8 exam ones. The exam set was not passed to the learner at any step. The order: an empty memory -> the cold panel -> 8 lessons -> the panel and the control by the lessons -> a snapshot of the memory -> two clones of the snapshot, one correcting lesson into each -> a repeated panel.

The first wrong exam in the fixed order is **e1**: to `Anna opened the window` with the reference «Анна открыла окно» ("Anna opened the window") the machine answered «Анна открыла дверь» ("Anna opened the door"). This row became the correcting lesson.

**The budget, planned and actual, separately.** The passport assigned 10 lessons (8 initial + 1 per arm) and 32 calls to the flow. In fact there are exactly 10 lesson pairs, but the product builder turns every pair into **three** examples (the parser of the sentence, the executor unit, the verifier unit), therefore 30 training examples came out and not 10. There are **40** calls to the flow, 8 more than the budget: a cold panel before any training is added in order to tell "the training did not help" from "there was no training". Beyond the budget an additional check of the equality of the snapshots of the memory was also performed: 2 pairs (6 training examples) after the main run; its first attempt was spoiled by the executor's own error (different names of the batches in arms A and B gave a false difference of the snapshots) and was redone, that is 6 more examples. All the extra operations are listed here and are not silently included in the main result.

The exit codes: the main run: the build 0, the run 0 (`run-receipt.json`, `completion.json`); the additional check: 0 both times.

## What came out

| Indicator, unit and scope | A before | A after | B before | B after | Change and meaning |
|---|---:|---:|---:|---:|---|
| Exact matches with the reference, 8 exams | 0 | 1 | 0 | 1 | +1 in both arms, equally. What was corrected is exactly the request that was in the correcting lesson |
| The answer to the correcting request e1 itself | no | yes | no | yes | The correction came from the "chosen" side, not from the "rejected" side |
| The text of the answer changed, rows of 8 | — | 1 | — | 1 | Seven rows of eight did not stir in either arm |
| Became correct / became wrong | — | 1 / 0 | — | 1 / 0 | There are no deteriorations |
| The trained memory, a byte-for-byte match of A and B | — | — | — | — | **matches completely** |
| The control by the 8 lessons (before the edit) | 8 | — | 8 | — | The training took place: exact memorization works |
| The cold panel before any training | 0 | — | 0 | — | The initial state is empty, there is no translation at all |
| The semantic slot "actor", of 8 | 6 | 6 | 6 | 6 | No changes |
| The semantic slot "action", of 8 | 1 | 1 | 1 | 1 | Seven answers of eight do not name the right action |
| The semantic slot "object", of 8 | 5 | 6 | 5 | 6 | +1, the same corrected request |
| The semantic slot "negation", of 8 | 4 | 4 | 4 | 4 | Half of the negations are lost |
| The ceiling of a constant answer, of 8 | 1 | 1 | 1 | 1 | The panel **does not beat** a constant answer either before or after |

Time and resources: the build of the first run 350.4 s, the run itself 3.8 s; the training of eight lessons 141 ms, the correcting lesson 15 ms in arm A and 0 ms in arm B. The reason of the difference 15 ms against 0 ms is **not established**: this is one run without a control of repeats, it must not be explained by a speed-up. The memory of the process, the peak consumption and the bytes allocated were **not measured**. The layers of a neural network are **not applicable, with a reason**: the learner here is not a neural network but the trainable memory of units (dictionaries and a store of nearest neighbours). The levels Unit/Flow: the orchestrator -> the routing flow of the translation -> three units; the depth of execution before and after the edit did not change.

### The actual answers of the panel

| Request | Reference | Before the edit | Arm A | Arm B |
|---|---|---|---|---|
| e1 Anna opened the window | «Анна открыла окно» ("Anna opened the window") | «Анна открыла дверь» ("Anna opened the door") | **«Анна открыла окно»** | **«Анна открыла окно»** |
| e2 Anna closed the door | «Анна закрыла дверь» ("Anna closed the door") | «Анна открыла дверь» ("Anna opened the door") | «Анна открыла дверь» | «Анна открыла дверь» |
| e3 Boris opened the door | «Борис открыл дверь» ("Boris opened the door") | `[EN_RU:BOOTSTRAP] Boris opened the door` | the same | the same |
| e4 Boris closed the window | «Борис закрыл окно» ("Boris closed the window") | `[EN_RU:BOOTSTRAP] Boris closed the window` | the same | the same |
| e5 Anna did not open the window | «Анна не открыла окно» ("Anna did not open the window") | «Анна закрыла окно» ("Anna closed the window") | the same | the same |
| e6 Anna did not close the door | «Анна не закрыла дверь» ("Anna did not close the door") | «Анна открыла дверь» ("Anna opened the door") | the same | the same |
| e7 Boris did not open the door | «Борис не открыл дверь» ("Boris did not open the door") | «Борис закрыл дверь» ("Boris closed the door") | the same | the same |
| e8 Boris did not close the window | «Борис не закрыл окно» ("Boris did not close the window") | «Борис открыл окно» ("Boris opened the window") | the same | the same |

The answers of arm A and arm B match line by line in all eight rows.

### The main observation: what exactly the builder puts into the "rejected" side

From the prepared string of the corpus the product builder builds a **degenerate lesson**. With the input "rejected" side `[WRONG: missing translation]` the executor unit receives in the "rejected" side the very same correct translation as in the "chosen" side:

- arm A, the "chosen" side: `"Text":"Анна открыла окно"` ("Anna opened the window"), confidence 0.93;
- arm A, the "rejected" side: `"Text":"Анна открыла окно"` ("Anna opened the window"), confidence 0.31;
- arm B, the "rejected" side: `"Text":"Анна открыла дверь"` ("Anna opened the door"), a real error.

The reason is in `27.TranslationDomain/TranslationStructuredBatchBuilder.cs:269` (`BuildRejectedCandidate`): the string of the corpus begins with a bracket, therefore no explicit candidate can be extracted from it (line 317), while the check "does it look like an omission" on line 299 searches for the substrings `omission`, `missed`, `lost`, `drop`, `marker` and does not recognize the word `missing`. The check returns "no", and on line 282 the function returns the "chosen" side as the "rejected" side.

### Why the difference in the lesson changed nothing

Not one of the three trained units **reads** the field of the "rejected" side. A search for `RejectedOutputJson` over the whole file of the trained units `27.TranslationDomain/TranslationTrainedUnits.cs` gives **zero** occurrences. Every training method parses exactly two fields, the input and the "chosen" side:

- the parser of the sentence: line 130;
- the executor unit: lines 409 and 410;
- the verifier unit: lines 1100 and 1101.

The input of the verifier unit really differs in arms A and B (a different text lies in the field "candidate", `arms.json`), but its training method reads only the source text from the input and does not use the field of the candidate.

This is confirmed not only by the match of the answers but also by a direct comparison of the memory: `state-equality-check.json` -> `obuchennayaPamyat.sovpadaetPobaytovo = true`. The store of nearest neighbours, the memory of the parser, the memory of the executor unit and the memory of the verifier unit match byte for byte. In the whole snapshot only three service fields differ: the time of the export and two measurements of the training time (`cpu_ms`, `elapsed_ms`).

## The gains and the deteriorations

**The measured gain:** the correcting lesson works: one wrong answer of eight became correct, there are no deteriorations (became wrong: 0). This is a gain on the axis "accuracy on the corrected request" in the topic "translation from English into Russian", and it is obtained equally in both arms.

**There is no gain from the choice of the "rejected" side:** 0 changed answers, 0 changed bytes of the trained memory. For this learner feedback is a record in the lesson that nobody reads.

**The deteriorations and the weak places, next to it:**
- The panel **does not beat the ceiling of a constant answer**: the ceiling is 1 of 8, the result is also 1 of 8. On this set one constant answer set in advance would have done no worse.
- There is no generalisation: 8 of 8 on the lessons themselves and 0 of 8 on new combinations of the same words before the edit.
- Half of the negations are lost, and with a reversal of the meaning: «Анна не закрыла дверь» ("Anna did not close the door") turns into «Анна открыла дверь» ("Anna opened the door").
- Two requests of eight (e3, e4) are not translated at all: the fallback stub `[EN_RU:BOOTSTRAP] …` with the original English text came back, although both actors and both actions were in the lessons.
- The description of the input in the common file of the sets diverges from the product: the section "Translation DTO" in file 35 promises the "rejected" side `ExecutorOutput("[WRONG: missing translation]", .1, null)` and the rejection type `synthetic_missing_translation`, while the product builder produces from the same string of the corpus `ExecutorOutput("Анна открыла окно", 0.31, null)` ("Anna opened the window") and the rejection type `missing`.

## The limit of the conclusion and the candidate of a change

**What is proven.** On the set T-ENRU, in the direction "English→Russian", with training through the real product path: the choice between the prepared string of the corpus and the actual wrong answer in the "rejected" side of the correcting lesson **affects not a single answer and not a single byte of the trained memory**, because neither the parser of the sentence, nor the executor unit, nor the verifier unit reads this field.

**What the experiment does not prove.**
- It does not prove that the "rejected" side is useless in principle. It proves only that the three named units do not read it.
- It does not concern neural training and gradient preference training: what is trained here is the memory of units and not weights.
- It does not measure the quality of the translation in general: one panel of eight requests, one direction, one set, one run.
- It does not prove the reason of the difference in time between the arms (15 ms against 0 ms): there was no control of repeats.
- It does not measure the memory of the process, the peak consumption and the bytes allocated.
- It does not check the subcases 58.2, 58.3 and 58.4: they remain separate comparisons.
- The divergence of the description of the input in file 35 from the product is recorded as an observation; which of the two variants is right, the experiment does not decide.

**The exact source method and the proposed candidate are for Luba's decision, the main code was not changed.**

Candidate 1, small and narrow: `27.TranslationDomain/TranslationStructuredBatchBuilder.cs:299`, the method `IsOmissionLikeRejectedType`. Now the list of substrings does not contain `missing`, therefore the standard string of the corpus `[WRONG: missing translation]` gives a degenerate lesson, where the "rejected" side equals the "chosen" side. Adding `missing` to the list will make the lesson non-empty. This will **not** give training by itself: it will only stop writing a meaningless pair into the lesson.

Candidate 2, a substantial one: `27.TranslationDomain/TranslationTrainedUnits.cs:404`, the method `ExecutorUnit.TrainOnExample`. Now lines 409–410 read only the input and the "chosen" side. For feedback to become a lesson and not a status, the unit needs a memory of prohibitions: "for this source do not give out such a translation", filled from `example.RejectedOutputJson`. This is a change of the training contract and requires a separate decision; candidate 1 must be applied earlier, otherwise the correct translation will get into the memory of prohibitions.

The raw evidence: `before.json` (the reference, pinned before the run), `arms.json` (both constructed lessons and their line-by-line comparison), `after.json` (all four panels), `measurements.json` (the numbers before and after), `state-equality-check.json` (the comparison of the memory), `states/A.json` and `states/B.json` (the snapshots of the arms), `run-receipt.json`, `completion.json`, `source-pins-attempt-01.txt`.

**The record in the register `required-changes.md` is deliberately not made.** In the working tree this file already has uncommitted edits of a second executor; adding a line of my own would mean publishing his work in my commit, which the work order directly forbids. The candidates for a change are listed above in this report; making the record in the register remains with the owner or with a separate assignment when the tree becomes free.
