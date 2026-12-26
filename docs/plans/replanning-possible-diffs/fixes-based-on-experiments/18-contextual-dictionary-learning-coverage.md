# TEST-TCTX — cover the preservation of the context when the translation dictionary is trained

<!-- TRANSFER-AUDIT-20261125-980a4b40 -->
## Audit of 25.11.2026: the positive arm does not yet execute the common panel

On `980a4b40b6004583f4e5724c9762be8dbc1d04ee` the negative arm with the removed POS reads Q1–Q4 from the common fixture. The positive `ContextualDictionary_TwoContextLessons_DisambiguateBookByPosContext` in `Tests/ContextualDictionaryLearningTests.cs:27–68` reads only Q1/Q2 before and after: four readings, without the common fixture and without Q4 (`before=[3,4], after=[9,7]`). Therefore the positive 4/4 and the 3/3 of unique inputs are not proven. In total the two assigned methods have 12 readings instead of 16; the problem is in different questions, and not in counting for the sake of counting.

The minimum work: move the existing positive method to `arm_b_pos_preserved` of the same train fixture and to all four exam rows with independent gold. In the two arms the questions/order/ordinary reading method match; only the POS of the two training records change. One addressed run of the two methods is enough. New neural training and a repeat of the experiment are not required.

The acceptance of the negative arm is kept within its limits; the full comparison of the arms is not closed yet. A new error of the dictionary itself is not claimed. For other cards the reuse of a test name is confirmed by a match of the inputs, branches and assertions. [The audit and the queue](https://github.com/lubochka/xiigen-planning/blob/llm_plan3/llm%20mvp/design%20to%20code%20session/replanning/possibleDifs/2026-11-25-transfer-audit-980a4b40/03-findings-and-next-actions.ru.md).


<!-- TRANSFER-AUDIT-2D66E13-20261123:START -->
## Current at 2d66e13 — The next independent transfer — ownership of the context arrays

At the current 2d66e13 AddEntry in ContextualDictionary.cs:27 still saves the entry directly, and ContextBefore/ContextAfter are mutable int[]. The former two-lesson counterexample with «запрос» (request / query) remains applicable by a reading of the current code; there is no new .NET run.

**The minimum transfer stays as before:** at the input of AddEntry save own copies of both arrays. A shallow record/with alone, without copying the nested arrays, is not enough. One existing two-lesson case of an external mutation of the source arrays; do not change distance, priority, stemming and the default corpus.

**A strengthening from error 55:** the immutability of the material and the admissibility of its form are different properties. State when the owner accepted the material and who may change it after that; pin it once at the intake, not at every reading/Forward. A normal form of a mask or record does not guarantee that the meaning is preserved. This is the preservation of already learned memory, not a new proof of TCTX, not a new neural Train and not the connection of another translator.

[The detailed audit and the continuation queue](https://github.com/lubochka/xiigen-planning/blob/llm_plan3/llm%20mvp/design%20to%20code%20session/replanning/possibleDifs/2026-11-23-transfer-audit-379247a/07-series-continuation-label-audit.ru.md).
<!-- TRANSFER-AUDIT-2D66E13-20261123:END -->


<!-- AUDIT-379247A-20261123:START -->
## The current remainder at 379247a — ownership of the saved context

Checked on 23 November 2026 at `379247ae373068942008c797998dbac88211fc70`. The correction of the two-lesson semantic check of TEST-TCTX in `a657b56` is done in its own area; do not assign it again. The restrictions of this check below do not forbid correcting separately the ownership of the saved material already described in §K.

**A static finding, a new .NET run was not performed.** `12.SemanticCompiler/Translation/ContextualDictionary.cs:13–18` stores ContextBefore/ContextAfter as mutable `int[]`; `AddEntry:27` performs only `_entries.Add(entry)`. The reading in lines 82–83 uses these same arrays again. Therefore an external owner of the array can change the context of a recorded lesson without a new AddEntry.

A distinguishing example by the current algorithm: two lessons with SourceWord «запрос» (request / query), an empty ContextAfter; the first — ContextBefore=[8], Translation=request, Priority=10; the second — [7], query, Priority=9. A request with [7] first chooses query. If after the addition the source array of the first lesson is changed from 8 to 7, both distances become zero, and the greater Priority chooses request. This is a change of the answer without a new lesson; the record by itself does not protect the elements of the array.

**The minimum transfer:** in AddEntry save the record with own copies of both arrays, observing the current contract of admissible inputs. Do not change ContextDistance, stemming, the default entries and the priorities. In the existing two-lesson scenario change the source arrays after the addition and make sure that the two former meanings were preserved. This is one check of the preservation of the captured memory, without new neural training or a repetition of the TCTX experiment.

The connection of this helper of project 12 to the final translator is not proven and is not created by this edit; do not replace the other memory of project 27 with it. For neighbouring cards: check separately the ownership of nested arrays at the boundary of the record, even when the outer record is named immutable/record. A historical confirmation of the accuracy does not close a later mutation of the saved material.
<!-- AUDIT-379247A-20261123:END -->


### Which implementations of the dictionary are really measured

The historical E26 calls BuildDefault of its own ExperimentsV2.ContextualDictionary in project 35. T-TRAIN-CONTEXT-01 builds a copy of the file from the folder 35/Rp01Micro/TTrainContext into a separate TTrainContextRunner. In source-manifest.json one SHA-256 is given for this copy and for the source file SemanticCompiler.ContextualDictionary of project 12. The regular tests of project 12 call BuildDefault through the product type. None of these facts by itself shows that a context lesson reached the ordinary translator. With a separate assignment of Q48, two AddEntry and two public readings in the product build cover the change of the dictionary memory. State a delivery to the final translator only when its calling code exists. [The historical E26](../../../../35.ExperimentsV2/Experiments/E26ContextualDictionary.cs) · [The build of the experiment with the source](../../../../experiments-v2/RP01-MICRO/T-TRAIN-CONTEXT-01/Runner.csproj) · [The fields of the primary result](../../../../experiments-v2/RP01-MICRO/T-TRAIN-CONTEXT-01/results/B/raw.json).


### What the answer of the trained unit is checked for · 15 November

**A good example.** On the same letters `book`, after two context lessons, ask `[0,9] / [8]` and `[3,4] / [7]`. The dictionary must give «книга» (a book) and «бронировать» (to reserve) respectively. Write down the answers before the lessons and after. The same output on both contexts is visible at once.

**A bad example.** Both BuildDefault tests now contain Assert.NotEmpty. When there is no dictionary entry, both TranslateWithContext and TranslateBaseline return the initial non-empty word: both checks will pass even with a complete miss. Q1 and Q3 are also not independent new inputs. Their word and surroundings are the same. The constant «книга» (a book) gets 2/4 rows and only 1/3 of the different questions.

<!-- transfer-entry-reload -->
**Entry point for the executor.** [Q48](01-registry.md#work-test-tctx). This is a separate task to check the training. The product executor takes it only when assigned to this row. Two lessons are enough for two meanings of book. On questions with a different POS context one meaning must be read as «книга» (a book), the other as «бронировать» (to reserve). Before the lessons and after them write down both answers. Before every transfer and after a restoration of the context, read the agent files, the assigned skills, Luba's corrected list, the current index and the card again in full. [How to apply what was read to this work](03-test-and-execution-contract.md#read-and-apply) · [What to take now](01-registry.md#executor-next).

<!-- EXECUTOR-CONTEXT-120:START -->
## The mandatory entry into the chosen transfer or owner section

[Contract 120](120-executor-context-and-test-repair-contract-2026-11-02.md) is mandatory: before a new audit/assignment read freshly and in full local/canonical AGENTS, CLAUDE, the 12 main skills and the additional experiment-design/test-integrity by role; restore truncations. The model is the default one without an override. This entry does not permit a run and does not change the data, budget, commands or the queue.

**Area:** this entry relates to each FIX/TEST/R/RF/C chosen below and to its own acceptance, and does not turn the whole file into one order. Do not reopen the already accepted parts; first reconcile the current source and the saved receipts of exactly the chosen owner.

**Applicable risks TRANSLATION:** Compare builder→learned memory→the ordinary tokenizer/executor/verifier. A true negative and marker-only, the exact topic/direction and the normalized RuleTags are not mixed; the negative semantic contrast and the kept correct translation are assessed separately, without a substitution of gold.

**What is expected from the test.** Use the data of this ID and the ordinary path named in its current row. The initial evidence is preserved. Open the additional diagnostics from the former plan at a concrete divergence. For a training result write down what was before the lesson and what came after. Call a technical check of a format or of a route exactly that.

**The check by the executor.** Build the affected project and perform the assigned small scenario on your own build. State the called method, the input and the actual result. For trained behaviour compare the meaning of the answer and of the chosen receiver. For a resource measure the named value over the same call. If the check fails, save the input, the expectation and the error. The executor can repair a defect of the test by an independent criterion and repeat this check. A fingerprint is needed when the provenance of a file or of a build is analysed. Wait for the started check to finish. Then move on by the current queue. The right to perform the transfer is determined by the assignment in force.
<!-- EXECUTOR-CONTEXT-120:END -->


**Addressed strengthening of 30.10 by P51:** this owner relates to the ContextualDictionary of project 12; its positive POS context does not close the source-only memory of the ExecutorUnit of project 27. For the latter [105/FIX-P51-TOPIC](105-late-learning-transfer-plan-2026-10-30.md) is assigned. The common acceptance principle: one source with two admissible contexts must keep both known answers; Train/read/fresh-load use one semantics of the key. An unknown context is checked separately, including the reachability of the fallback; the success of a one-word bank does not mean the protection of a multi-word source. Do not restore an old snapshot without a context with a guessed context. Do not combine the sets of two domain implementations into one experiment and do not declare an exact reproduction of saved pairs a generalisation.

<!-- BEGIN audit-91-applicability -->
## Addition of 28.10: the actual output and the provenance of the readings

Check the reading of exactly the memory changed by the assigned Train, with real keys and payload up to the consumer and after the restore. The lawful kNN retrieval is preserved; it is forbidden to substitute the gold/the archive oracle for the current search in the trained memory. A separate PASS of the structure or a constant counter does not prove this consumer or new updates.

For TEST-TCTX the initial data, the doses, the model, the domain area and the oracle of the owner are kept. This is an addressed condition of a future acceptance, not evidence of an already passed check and not a new run. The source of the error and the exact repairs are in [91/92](92-positive-transfer-followup-plan-2026-10-28.md).
<!-- END audit-91-applicability -->


<!-- BEGIN audit-84-applicability -->
## Clarification of the execution by the audit P02/P08/P09

Save the row-by-row outcomes and the independent gold of the chosen domain together with the final share. The same overall accuracy can hide the loss of a former lesson and an accidental gain of another row; a change of scorer/support does not by itself prove training. For this card confirm the assigned Train and the reading of its result by a real consumer; strengthen the existing check with the saved learned state instead of duplicating an artificial test.

Applicability: TEST-TCTX. The ground and the addressed checks are in [plan 85](85-reporting-sampling-cache-repair-plan-2026-10-27.md) and [the common contract 03](03-test-and-execution-contract.md). This is a strengthening of the setup, not a statement about the presence of a defect in every given source and not a new run. The initial experiment/budget/admission status are preserved; a continuation of a missed stage uses the same trained state; a new independent program must contain the assigned real training. On STOP/NEXT, follow the direct instruction of the user; do not continue the former task.
<!-- END audit-84-applicability -->


<!-- BEGIN audit-87-applicability -->
## Acceptance and the state of training: the audit of 28 October

The panel must preserve the exact set of unique RowId, Kind and gold. The counterexample of P05: [T1,T2]→[T1,T1] has the same size, but hides a lost lesson. The counterexample of P11: 2/4→2/4 hides an E1 gain and an E2 loss; count the constant-answer baseline separately. 1→0 after real training remains a valid regression. A shift of the weights does not by itself qualify the result, PARTIAL and a zero assigned Train do not close the training goal.

Applicability: TEST-TCTX. The control of the report: the exact panel, a real training stage, a terminal completion and the performed mandatory checks are separate fields; the success of one axis does not equal the overall admission. The requirements of [plan 88](88-gradient-warmup-transfer-repair-plan-2026-10-28.md) are added to the original recipe, do not change the historical results and do not assign a repetition of the training. The checks of a saved receipt use the raw of the already performed training; a new independent program must contain the assigned Train. If a new call of the model is needed, first assign the full budget explicitly, and do not hide it in the diagnostics. This is a preventive applicability, not an established defect of every given source. STOP/NEXT and the waiting for the original process handle from the card are preserved.
<!-- END audit-87-applicability -->

<!-- BEGIN audit-76-specific-controls -->
## Clarification based on the new audit of 27 October: TEST-TCTX

<!-- OWNER-CONTEXT-120 --> **Self-check of the chosen section:** TRANSLATION by contract 120 in the entry of the file; this row's own source/caller/data/dose and negative+positive are obligatory. Do not reopen an old completed result; on a failure keep input/expected/actual/stack+SHA, do not change the oracle for the sake of green. Examples of another owner do not add checks or Train to this section.

The ground is [76](76-new-transfers-and-experiment-evidence-audit-2026-10-27.md), the repair is [77](77-new-transfer-repair-plan-2026-10-27.md). This is a protection against a repetition of a verified error of another transfer, **not a statement that a defect was found in the implementation of every ID**. The card keeps its own data, algorithm, criteria and limits; additional Train/Forward are not assigned by this insertion.

**K — ownership of the admitted state and restoration.** Show which object stores the admitted parameters, examples, configuration or cache key; the interface IReadOnlyList by itself does not prove immutability. The control after the creation/admission: a change of the original caller-owned array or of an external representation does not change the captured record unnoticed. A lawful update/change of the model identity causes the provided update or invalidation of the cache, and not a prohibition of training. If the reader is saved/restored, compare the behaviour of the ordinary consumer by the saved data and settings: a reconstruction with the default is not an equivalent restore of the opt-in mode. The error from KDP: the catalogue was checked and then changed through the returned array; the schema did not contain the catalogue. For this card check its own carrier, do not add a foreign KNN mechanism for the sake of the test. If there is no mutable carrier/saving, mark this explicitly in the evidence and do not invent a superfluous runtime.

**W — the report must be reproducible by its own source.** Do not close a correction only by a manual replacement of JSON/Markdown: check the current writer that will create the next report. Attempted, completed updates, diagnostic/model calls and native memory fits are different things. An unmeasured resource is null/NOT_MEASURED, a measured zero is a separate outcome. The control of a refusal goes through the real producer/handler of the result; a ready hand-written JSON proves only the format. After an error of the report do not repeat the training that already took place. A unit check of the producer without Train is not a new experiment; a new experimental program contains an assigned training part.
<!-- END audit-76-specific-controls -->

Status: **a plan of new training coverage of an existing mechanism; not a correction of the product writer**. The ground is the `T-TRAIN-CONTEXT-01` with a measured success, added by the commit [`2297566a5c07b564031337c2b5d4187ca10ca729`](https://github.com/lubochka/llm_mvp_core/commit/2297566a5c07b564031337c2b5d4187ca10ca729). Date: 21.10.2026. This card supplements the initial snapshot of the package with a fresh result. Only documentation is being done now: tests and code were not created, training was not launched.

The ID `TEST-TCTX` is a separate row of the [registry](01-registry.md), **not a ninth correction of production**. Mandatory are the [contract of the fixtures](02-learning-state-and-fixtures.md) and the [tests, skills, waiting and STOP/NEXT](03-test-and-execution-contract.md).

## 1. What was measured

The trainable memory is `SemanticCompiler.ContextualDictionary`. One and the same mechanism got two lessons of the word `book`: «книга» (a book) and «бронировать» (to reserve). A recorded them without a POS context, B with the parts of speech of the neighbours stated by the author. From an empty memory both arms answered `book` and had 0/4 correct. After two real `AddEntry` A got 2/4, B 4/4. A answered «книга» (a book) to all the questions, that is, its two matches are explained by the constant answer and the order of insertion. This is a real acquisition of the distinction in B and a limited acquisition in A; there is no `0→0` here. [The programme of the experiment](https://github.com/lubochka/llm_mvp_core/blob/2297566a5c07b564031337c2b5d4187ca10ca729/experiments-v2/RP01-MICRO/T-TRAIN-CONTEXT-01/Program.cs#L24), [raw A](https://github.com/lubochka/llm_mvp_core/blob/2297566a5c07b564031337c2b5d4187ca10ca729/experiments-v2/RP01-MICRO/T-TRAIN-CONTEXT-01/results/A/raw.json), [raw B](https://github.com/lubochka/llm_mvp_core/blob/2297566a5c07b564031337c2b5d4187ca10ca729/experiments-v2/RP01-MICRO/T-TRAIN-CONTEXT-01/results/B/raw.json).

| Indicator | A: without the context at recording | B: the context is kept | Conclusion |
|---|---:|---:|---|
| Correct before → after, 4 observations | 0→2 | 0→4 | Between the arms after the training 2/4→4/4 |
| Correct among 3 different inputs after | 1/3 | 3/3 | Q1 and Q3 coincide; these are not 4 independent pieces of evidence |
| POS values kept | 0 | 4 | The single changed factor of the training data |
| JSON payload of the passed lessons | 255 bytes | 259 bytes | +4 bytes of the serialized payload; not the storage size of four `int` |
| Allocations in two AddEntry | 96 bytes | 96 bytes | `AddEntry` itself is the same in both arms |
| Allocations in 4 AFTER answers | 3304 bytes | 4328 bytes | +1024 bytes when the trained memory is read |
| Managed heap after | 725144 bytes | 733112 bytes | +7968; an observation of the process, not an isolated constant price of the dictionary |
| AFTER wall | 11.0406 ms | 10.1022 ms | A stable speed-up is not established |

The BEFORE panels with the same work diverged in wall by 5.4566 ms, more than the differences of AFTER and of the recording; CPU15.625→0 ms corresponds to the resolution of the timer. The accuracy result is useful regardless of these time observations and of the memory growth. Any other measured improvement of a useful indicator is also recorded for that indicator and topic, together with the deteriorations. [The report and the limitations](https://github.com/lubochka/llm_mvp_core/blob/2297566a5c07b564031337c2b5d4187ca10ca729/experiments-v2/RP01-MICRO/T-TRAIN-CONTEXT-01/results/report.md).

The topic is translation, the profile EN→RU, two meanings of one word; the learner gets a word and arrays of POS, **not a full phrase**. The POS here are given by a human and are correct by construction. The result does not prove the work of an automatic POS parse, robustness to a noisy context, the quality on other words, on syntax trees, of the whole TranslationMachine or of the voting of k neighbours.

## 2. Why the plan is limited to tests

The exact product mechanism is [`12.SemanticCompiler/Translation/ContextualDictionary.cs`](https://github.com/lubochka/llm_mvp_core/blob/2297566a5c07b564031337c2b5d4187ca10ca729/12.SemanticCompiler/Translation/ContextualDictionary.cs#L13): `DictionaryEntry` stores `ContextBefore`/`ContextAfter`; `AddEntry` on line 27 adds the record without a transformation; `TranslateWithContext` on line 68 uses these fields in `ContextDistance` and on equality takes Priority/order into account. Its `_k` is not used in this reading, but a correction of `_k` was not checked by this experiment and is not assigned.

In the addressed reading **57 C# files** of the current projects 12 and 27 were checked completely: 26 in `12.SemanticCompiler`, 31 in `27.TranslationDomain`. In this limited scope references to the class/reader were found only in the class itself. Its `BuildDefault` on lines 30–64 already records 15 context examples and 6 specially marked fallback records with empty arrays. An external training writer that loses the POS, and a link of this dictionary with project27, are **not established** in the scope that was read. This is not a global proof that there are no calls in the whole branch. [The candidate of the experiment itself](https://github.com/lubochka/llm_mvp_core/blob/2297566a5c07b564031337c2b5d4187ca10ca729/experiments-v2/RP01-MICRO/T-TRAIN-CONTEXT-01/results/candidate.md) also forbids declaring `AddEntry` defective.

Therefore do not change `AddEntry`, default entries, empty fallback, stemming, `ContextDistance`, Priority, `_k`, project27 routing or the POS parser. Do not create a new external writer in order to find a place for a correction. The goal is to transfer the proven training setup into a test of the real product: **empty memory → recording of the lessons → answers of the same reader**. A separate future task about an actual writer needs a concrete callsite that was found and its own ground.

## 3. Unchangeable future fixtures

On implementation create only `Tests/Fixtures/ExperimentFixes/v1/TTrainContext01/manifest.json`, `train.json`, `exam.json`, `gold.json`. The sources are the pinned Program/raw above; `train`/`exam` are copied without changing the values. The gold from [the initial setup of the experiment](https://github.com/lubochka/llm_mvp_core/blob/2297566a5c07b564031337c2b5d4187ca10ca729/experiments-v2/RP01-MICRO/T-TRAIN-CONTEXT-01/card-snapshot.md) is given below and is loaded only by the evaluator: it is not computed from B.actual, is not passed to `AddEntry` and does not take part in `TranslateWithContext`.

| Source | Identity |
|---|---|
| The commit of all the inputs of this card | `2297566a5c07b564031337c2b5d4187ca10ca729` |
| Product `ContextualDictionary.cs`, Git blob | `2627fbf0eb32f4f097666de60021bc775c8b0e2f` |
| Program.cs, Git blob | `670f418b2c13aa1c6c91d433a34951718115edf8` |
| A/raw.json, Git blob | `77964cae2548457167cd9685b815d4bf5c9cdc34` |
| B/raw.json, Git blob | `6742bebc4ef812ca01f556be84289d3522d713de` |
| SHA256 of product/copy by the saved source-manifest | `e612528dafd05790ead98c0131a140b5b649dea1c031dff9fbeafcb515a2c4c4` |
| SHA256 of Program.cs by the same manifest | `f500fabc272a24f7dded80213081064ceaf0845ba737cfc04135fbf4aa8acfa2` |

Git blob IDs and SHA256 bytes are different identities. The last two values are given in [source-manifest.json](https://github.com/lubochka/llm_mvp_core/blob/2297566a5c07b564031337c2b5d4187ca10ca729/experiments-v2/RP01-MICRO/T-TRAIN-CONTEXT-01/source-manifest.json); this is a receipt of the experiment that was read, not a new recount of this session. When creating the fixture, get the real initial bytes, check them and record the fixture's own SHA256 by contract 02. Do not normalise the translations, the order, the case or the arrays in order to get the expected result.

### TRAIN: two lessons, the order T1 then T2

| ID | SourceWord | ContextBefore B | ContextAfter B | Translation | Priority |
|---|---|---|---|---|---:|
| T1 | `book` | `[0]` | `[8]` | `книга` (a book) | 1 |
| T2 | `book` | `[3]` | `[7]` | `бронировать` (to reserve) | 1 |

For A **only** both arrays of every record change to `[]`. Both rows stay in the same order. The transition of the fields of the initial DTO: `Word→SourceWord`, `Before→ContextBefore`, `After→ContextAfter`; Translation and Priority without changes. POS:0=DET,3=PRON,4=AUX,7=NOUN,8=VERB,9=ADJ. Do not renumber the indices and do not derive them again with a parser.

### EXAM: four readings, three unique inputs

| ID | Word | Before | After | Independent expected answer |
|---|---|---|---|---|
| Q1 | `book` | `[0,9]` | `[8]` | `книга` (a book) |
| Q2 | `book` | `[3,4]` | `[7]` | `бронировать` (to reserve) |
| Q3 | `book` | `[0,9]` | `[8]` | `книга` (a book) |
| Q4 | `book` | `[3,4]` | `[9,7]` | `бронировать` (to reserve) |

Q3 is kept to match the initial setup and budget. The separate unique count groups by the exact `(Word, Before sequence, After sequence)`, not by the gold or the actual answer. The EXAM arrays are not added to TRAIN; the closeness of the templates and the repeat of Q1/Q3 are stated in the report. This is a narrow authored panel, not an independent corpus evaluation.

There is no saved neural checkpoint here and none is required. The test examines the acquisition of the content of the dictionary, so it starts with `new ContextualDictionary()`; `BuildDefault` is forbidden in these two new tests. To start with a ready dictionary would mean skipping the recording of the lessons that is being checked. Do not change the old results/folders of the experiment and do not launch its `Run.ps1` again.

## 4. Tests of the real product and a strict budget

The new file/class: **`Tests/ContextualDictionaryLearningTests.cs` / `ContextualDictionaryLearningTests`**. The reference goes to the real project12 through the existing `Tests/LlmFromScratch.Tests.csproj`, and not to a linked copy from `35.ExperimentsV2`. `typeof(ContextualDictionary).Assembly` must correspond to the product, not to `TTrainContextRunner`. This confirms the mechanism under test; a check of the assembly alone does not replace training.

| New test | The real action and the oracle | Price |
|---|---|---|
| `PreservedTrainingPos_DisambiguatesBook` | A fresh B: four BEFORE answers `book`; record T1/T2 with POS through the real AddEntry; four AFTER match the independent gold. Separately 4/4 and 3/3 unique, both meanings are present | 2 AddEntry, 8 TranslateWithContext |
| `ErasedTrainingPos_ExposesConstantAnswerControl` | A fresh A: the same BEFORE; two records with empty POS; AFTER all `книга` (a book), 2/4 and 1/3 unique. Do not declare this control a successful distinction | 2 AddEntry, 8 TranslateWithContext |

**In total for the new tests: two independent instances, 4 issued and 4 completed AddEntry, 16 issued and 16 completed TranslateWithContext, of them 8 BEFORE and 8 AFTER.** Defaults0, SFT0, DPO0, Generate0, external models 0, retry0, warmup0. The tests are independent of the order of their launch; they do not use a mutable shared fixture model and do not wait for each other's results. The gold answers are read after the learner outputs are received.

Save the per-row actual and the phase, the issued/completed calls, the payload and the resource observations of each arm. For future resource observations use the same boundaries `before-query` / `AddEntry-two-lessons` / `after-query`; do not include the JSON writing of the report in the learner phase. The resource numbers are informative; the historical milliseconds, bytes and heap are not assigned as exact CI thresholds. Do not make additional runs for the sake of a more beautiful result. An exception gives an incomplete attempt with the actual counts, not PASS.

Keep the existing tests:

- [`SemanticCompilerTests.cs:216`](https://github.com/lubochka/llm_mvp_core/blob/2297566a5c07b564031337c2b5d4187ca10ca729/Tests/SemanticCompilerTests.cs#L216), `SemanticCompiler_ContextualDictionary_Translate_ReturnsString` and `SemanticCompiler_ContextualDictionary_Baseline_ReturnsHighestPriority` — their BuildDefault stays; they check another initial state.
- [`ExperimentsV2Tests.cs:1648`](https://github.com/lubochka/llm_mvp_core/blob/2297566a5c07b564031337c2b5d4187ca10ca729/Tests/ExperimentsV2Tests.cs#L1648), `E26_ContextualDictionary_LogVsWrite_SelectedByContext` and `E26_ContextualDictionary_ThreadVsFlow_SelectedByContext` — keep the RU→EN checks of the ready default dictionary. Do not replace them with the new EN→RU fixture.

No fresh failing tests are established. If a new test finds a difference from the expectation, check the pinned inputs, the order, the real assembly and the fields of the record. Do not change the gold to fit the actual, do not delete the duplicate Q3 to improve the percentage, do not invent a correction of AddEntry. If a real new product regression is found, record it separately with a code reference and return to the boundary of the chosen task. The expense of the existing default tests is counted separately from the strict 4/16 budget of the two new training tests.

## 5. The order of the future work, the command and the results

After an assignment by the user: (1) materialise the exact fixtures and the independent gold; (2) add the two named tests over project12; (3) perform one addressed run; (4) save the results and the Russian report; (5) carry out the assigned review. There are no product changes in this assignment. A full-phrase E2E and a connection to project27 are not assigned: a corresponding consumer is not established.

The command **after the implementation** from `C:/Projects/llm_mvp_core`:

```powershell
dotnet test Tests/LlmFromScratch.Tests.csproj -c Release --filter "FullyQualifiedName~ContextualDictionaryLearningTests|FullyQualifiedName~SemanticCompilerTests.SemanticCompiler_ContextualDictionary_|FullyQualifiedName~ExperimentsV2Tests.E26_ContextualDictionary_LogVsWrite_SelectedByContext|FullyQualifiedName~ExperimentsV2Tests.E26_ContextualDictionary_ThreadVsFlow_SelectedByContext" --logger "trx;LogFileName=TEST-TCTX.trx" --results-directory artifacts/fbe/TEST-TCTX/attempt-0001/tests
```

What is expected is the discovery of the two new named tests and of the stated existing ones; zero tests is not PASS. Write the new `A.json`, `B.json` and `comparison.json` to `artifacts/fbe/TEST-TCTX/attempt-0001/resources/`; the Russian `report.md` — to `artifacts/fbe/TEST-TCTX/attempt-0001/`. The comparison is formed from the two completed results without a repeated call of the learner. If the folder already exists, first read the status/handle; do not delete it, do not make an autosuffix and do not repeat the launch because a log is absent.

In the report: what the learner recorded and how the answers changed; 0→2 against 0→4; separately the 3 unique inputs; all the real costs and deteriorations; the limits EN→RU/two senses/POS supplied; the exact references/commands/exit. The record of the result in the candidates relates to the coverage of the existing mechanism, not to an invented corrected writer. Any measured improvement of a useful indicator is recognised for its own indicator and domain; a full growth of accuracy must not be required for another useful indicator. Here the ground already is an improvement of right answers.

## 6. The ready prompt to the executor

> The current entry of this task to hand over (02.11.2026): read in full the card C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/18-contextual-dictionary-learning-coverage.md. A fresh full reading of AGENTS/CLAUDE and of the main skill stack: C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/120-executor-context-and-test-repair-contract-2026-11-02.md, §1; additional roles and the result of their application: C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/experimets/40-effective-executor-context-2026-11-02.md, §2; the check of applicability and the analysis of failures: C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/experimets/codex-42-postmerge-executor-checks-2026-11-02.md. The short lists of skills below only supplement this entry. Only the ID/stage directly assigned by the user is executed; the old imperative "implement/launch" does not permit execution under a documentary order. The data, one factor, the model, the commands, the budget and the good/bad examples are taken from this full card; an unresolved contradiction is not resolved by fitting gold, by new training or by a mechanism of another owner.
>
> Execute only the assigned TEST-TCTX from registry 01 after the user's decision about the test coverage. The model is the actual current model of the session by default, without an override. Read AGENTS.md, CLAUDE.md, contract 03, this card and the skills `docs/skills/architect-behavior-classifier-SKILL.md`, `intent-to-plan-SKILL.md`, `phase-planning-SKILL.md`, `plan-review-SKILL.md`, `generated-code-review-SKILL.md`, `test-integrity-SKILL.md`, `prompt-patch-authoring-SKILL.md`, `human-readable-architecture-audit-SKILL.md`, `human-communication-GLOSSARY.md`. Create only the named fixtures and two named tests with the real project12 learner. Do not edit AddEntry, k, distance, the default dictionary, the POS parser or project27; an external defective writer is not established. For the new tests the start is empty; 2 TRAIN and 4 BEFORE+4 AFTER per arm, in total 4 records/16 readings. Q1=Q3 is kept and honestly counted by a separate unique count. The gold is not taken from the learner's answer. Do not delete and do not repeat old experiments. The report is in Russian, with the measured gain, all the deteriorations, the real counts and the limitations. Wait for a live launch with the standard wait on the original handle, do not end the turn with the phrase «жду» (I am waiting), do not create a polling loop and do not relaunch because of an empty log. Execute STOP immediately. At a direct NEXT cease the former card: it is forbidden to finish writing its report, to mend its tests, to commit its files or to repeat its launch under the pretext of completion. Report only the confirmed status and go over to the given ID; the order is taken from the registry. New DPO, teacher calls and a re-tuning of models are not needed here.

> Note of 23.11.2026 (executor): one acceptance check was added,
> `Tests/ContextualDictionaryLearningTests.cs`, the method
> `ContextualDictionary_TwoContextLessons_DisambiguateBookByPosContext`: two context
> lessons on the same letters `book` through the real `AddEntry` of the product
> `SemanticCompiler.ContextualDictionary` of project 12, then two questions with a different context
> of the parts of speech. The product code did not change, the expectations of the existing checks did not change.
> The answers before the lessons: to the question `[0,9]/[8]` — `book`, to the question `[3,4]/[7]` — `book`
> (the initial non-empty word; this is exactly why the requirement of a non-empty string passes with a complete
> miss of the training). The answers after two lessons: to `[0,9]/[8]` — «книга» (a book), to `[3,4]/[7]` —
> «бронировать» (to reserve). This dictionary has no product caller: in the live code
> `TranslateWithContext`/`TranslateBaseline` of this type are called outside the class itself only by
> `Tests/SemanticCompilerTests.cs` and the new check; there are no mentions in the sources of project 27
> (matches only in the built binary files), and the classes of the same name in projects 29, 23 and 35 are
> other types. Therefore a delivery of the answer to the final translator is not claimed.
> Five names were run with addressed method filters: the new check,
> `SemanticCompiler_ContextualDictionary_Translate_ReturnsString`,
> `SemanticCompiler_ContextualDictionary_Baseline_ReturnsHighestPriority`,
> `E26_ContextualDictionary_LogVsWrite_SelectedByContext`,
> `E26_ContextualDictionary_ThreadVsFlow_SelectedByContext` — 5 requested, 5 executed,
> zero failures; the four existing checks stayed green without an edit of their expectations.
> The actual class of the E26 checks is `E25E26E27Tests`, and not `ExperimentsV2Tests`
> (section 4 names the file `ExperimentsV2Tests.cs`); a filter by the file name gave a match
> of only 3 names of 5 with exit code 0, the discrepancy was found by analysing the names in the results file.
> Three deliberate corruptions turned red by a comparison of the meaning of the answer, and not of emptiness: a removed record of one meaning,
> a reading without regard to the context and a recording that loses the parts of speech — in all three cases
> `Expected: "бронировать"` (to reserve), `Actual: "книга"` (a book). With the last two corruptions the product mechanism
> was broken, but only the new test turned red: both existing checks of the dictionary stayed
> green, which confirms the "bad example" of this card by a measurement.
> The numbers and conclusions of former experiments were not re-measured; training was not launched; no commit was made.
> Evidence: `artifacts/fbe/TEST-TCTX/contextual-dictionary-coverage/console.txt` and the subfolder `steps`.

> Note of 23.11.2026 (executor): the ownership of the context arrays at the intake of a lesson was transferred.
> What changed in the product: the lesson intake method `AddEntry` in
> `12.SemanticCompiler/Translation/ContextualDictionary.cs` saves the record of the lesson with
> own copies of the CONTENT of both arrays of the surroundings, and not the same reference; a
> shallow `with` alone, without copying the nested arrays, would not have been enough.
> When the owner accepted the material and who may change it afterwards: the material belongs to the dictionary
> exactly from the moment of the call `AddEntry`, and after that the meaning of an accepted lesson can be changed only by
> a new call `AddEntry`, and no longer by the former owner of the array. The copy is taken once, at
> the intake, and is not repeated at every reading: `TranslateWithContext`, `ContextDistance`,
> the extraction of the word stem, the default entries and the priorities did not change.
> No checks of the admissibility of the input were added: the immutability of the material and the admissibility of its
> form are different properties. The contract of admissible inputs is not changed: in the build file of the project
> `12.SemanticCompiler/SemanticCompiler.csproj` the ban on null values is switched on
> (`<Nullable>enable</Nullable>`), so by the contract an array of the surroundings is never a null
> value, and the unconditional copying does not tighten anything.
> There is no open access to the list of lessons: by a search in project 12 the private field of the list
> occurs only in the class itself — the declaration, the intake of a lesson and two readings; neither the list nor
> a separate record is given outside, so there is no way back to the saved arrays.
> There is one new check:
> `ContextualDictionary_CallerMutatesContextArraysAfterAddEntry_KeepsBothLessonSenses`
> in the current file `Tests/ContextualDictionaryLearningTests.cs`, next to the existing
> two-lesson scenario; the former assertions were not weakened and not rewritten.
> It holds the arrays of the surroundings of both lessons in variables of the caller, accepts two lessons
> on the same letters `book`, corrupts these arrays and asks the same two questions again. The expectation
> was written out by hand from the rules of the distance measure of the dictionary, and not obtained by calling the dictionary: to
> the question `[0,9]/[8]` — «книга» (a book), to the question `[3,4]/[7]` — «бронировать» (to reserve). The actual answers
> are printed to the run log before the assertions and are saved in the results files.
> The corruption goes in two stages, and this is my finding from the code of the distance measure: if the
> surroundings of only the first lesson are overwritten with the values of the second, the question `[0,9]/[8]` still gives
> «книга» (a book) because of the equality of the distances and the stable order of the records, and it is exactly the second
> question that turns red; this was confirmed by a run. But such a one-sided corruption does NOT distinguish a half-way
> edit that copies only one of the two surroundings: by the analysis of the distances both half-way
> edits pass it. Therefore the second stage also corrupts the surroundings of the second lesson — they are caught exactly
> by it.
> The distinguishing power is proven by a deliberate corruption, and not by reasoning: the edit was taken out (the file returned to
> the content of the head), a full rebuild without increment was performed, the check turned red with
> the exact text `Expected: "бронировать"` (to reserve), `Actual: "книга"` (a book) with exit code 1, while the first
> question stayed green. Then the edit was returned bit for bit (the object identifier,
> the checksum, 7337 bytes and 132 lines matched), the modification time was updated, a
> second full rebuild without increment was performed, the built files turned out newer than the source, and
> the final runs were made already on the rebuilt version.
> The numbers of the runs: the baseline before the edit — 1 found, 1 passed, 0 failed, exit code 0; the set on
> the rebuilt version — 2 found, 2 passed, 0 failed, exit code 0; the new check by its separate
> name — 1 found, 1 passed, exit code 0; the neighbouring checks of the dictionary by exact names —
> 6 requested, 6 found, 6 passed, 0 failed, exit code 0. Before the edit nothing failed.
> An honest reservation about the neighbours: of the six only two —
> `SemanticCompiler_ContextualDictionary_Translate_ReturnsString` and
> `SemanticCompiler_ContextualDictionary_Baseline_ReturnsHighestPriority` — really
> pass through the changed code of project 12, through `BuildDefault`, which itself calls
> `AddEntry` twenty-one times. The four checks of the historical experiment of the contextual dictionary in
> the file `Tests/ExperimentsV2Tests.cs` work with the class of the same name in project 35: in this
> file there is no `using SemanticCompiler;`, so it was impossible to spoil them with this edit.
> The copy of the dictionary of the same name in project 35 still has the same ownership defect and is
> not corrected by this card.
> What this work does NOT prove: the delivery of the answer to the final translator (this dictionary has
> no caller in the sources of project 27), the quality of the distance measure itself, the behaviour on
> an unknown context, the dictionaries of the same name in projects 29 and 35. Training was not launched,
> the training sets did not change, the former experiment of training this dictionary was not repeated, the numbers
> of former experiments were not re-measured; no commit and no push were made — the publication is done by
> the parent.
> Evidence: `artifacts/fbe/FIX-TCTX/own-context-copies/` with the subfolders `baseline`, `after`,
> `after-restore`.

> Note of 25.11.2026 (executor): a check in the live code of the work item
> "training check of the contextual dictionary" (number Q48 in the work list file `audits/2026-11-22-exact-work-list.md`,
> part two). **Verdict: the hole is closed, a new check was not written.**
> The hole recorded in the work list consists of two parts, and the decisive part, in the live code,
> was not confirmed. Part one — "adding an entry does not occur in the folder `Tests` even once",
> is wrong: the lesson intake `AddEntry` is called four times in
> `Tests/ContextualDictionaryLearningTests.cs` (lines 41, 44, 84, 87) on the product type
> of the dictionary of project 12 (`using SemanticCompiler;`, line 6). Part two — the two existing
> checks in `Tests/SemanticCompilerTests.cs` (lines 215-221 and 223-229) really take
> the default dictionary and require only a non-empty string — but it must stay exactly so: section 4
> of this card directly orders to keep them, because they check another initial state.
> Their expectations did not change.
> A shift of the address in the work list: the product entry is named as line 27, while the lesson intake
> `AddEntry` now stands on line 35 of the file `12.SemanticCompiler/Translation/ContextualDictionary.cs`
> (lines 27-34 were taken by human explanations about the ownership of the arrays of the surroundings). I searched by the name
> of the method, not by the line number.
> What closed it: two previously accepted works — the check judges by the meaning of the answer, and not by
> the string being non-empty (commit `a657b563285`), and the ownership of own copies of the surroundings of a lesson
> (commit `ae4061a1c69`). The requirement of the registry row is fulfilled literally: two explicit lesson intakes
> and two different surroundings of the word `book`, the chosen translation is read through `TranslateWithContext`,
> the assertions stand on the real values — «книга» (a book) (line 62) and «бронировать» (to reserve) (line 64),
> and the return of the initial word before the lessons is rejected by separate assertions (lines 57 and 59).
> What confirms this now, and is not just read: a forced full rebuild of the check
> project in release mode without increment — 0 errors, time 3 minutes 37 seconds, exit code 0;
> not one source file `.cs` turned out newer than the built assembly (0 files); the listing of the names on
> the rebuilt code found 16 950 names, of them six names of the affected dictionary family;
> the run of these six by exact names — 6 requested, 6 found, 6 passed, 0 failed, exit code 0.
> The executed names were compared with the baseline list BY NAMES: 0 names lost.
> The former clarification of this card was confirmed: the class of the historical checks of the contextual
> dictionary experiment is `E25E26E27Tests`, and not `ExperimentsV2Tests`, as section 4 says.
> What this work does NOT do and does not prove: the sensitivity control by a deliberate corruption
> of a value was not performed now, because there were no edits and there was nothing to corrupt — the distinguishing
> power of both checks was proven by deliberate corruptions in the two former accepted works (three corruptions by the meaning
> of the answer in the first check, a two-stage corruption of the surroundings in the second); these corruptions I did not
> re-check. The product code did not change, training was not launched, the training sets did not
> change, the numbers of former experiments were not re-measured, no commit and no push were made —
> the publication is done by the parent.
> A remainder for the parent's information, it was not taken into work: section 4 of this card sets a
> wider composition — two names of checks (`PreservedTrainingPos_DisambiguatesBook` and
> `ErasedTrainingPos_ExposesConstantAnswerControl`), a setup in
> `Tests/Fixtures/ExperimentFixes/v1/TTrainContext01/` and a budget of 4 lesson intakes for 16 readings.
> The live coverage already gives the arm that distinguishes the meanings, but a control arm with erased parts
> of speech (the constant answer «книга» (a book), 2 of 4) is not among the checks, and there is no setup in the folder
> of fixtures either. In the wording of the hole for row Q48 this is not written, so it remains a
> separate decision of the owner whether to close this remainder.
> Evidence: `artifacts/fbe/Q48-CONTEXTUAL-DICTIONARY-CHECK/` — the rebuild log, the full
> listing of the names, the list of names of the baseline measurement, the list of executed names, the run log
> and the results file of the run.

> Note of 25.11.2026 (executor), a correction of the previous note of the same day and the closing
> of the remainder by the same work order.
> **I correct my own classification.** In the note above I wrote that the absence of the control
> arm with erased parts of speech is "a separate decision of the owner". This is wrong, and the previous
> note I neither edit nor delete: section 4 of this card, "Tests of the real product and a strict budget",
> is a current assignment, and not history. With a table it assigns two names
> of checks and the total expense: two independent instances, four issued and four completed
> lesson intakes, sixteen issued and sixteen completed readings, of them eight before
> the lessons and eight after. The rules of the card are primary, and the work list is an auditor's document,
> its wording does not narrow the card. So the absence of the control arm was unclosed
> ASSIGNED work, and not a decision of the owner, and it is closed by this same work order.
> **The correspondence of the assigned names to the live ones.** The assigned arm with kept parts of speech
> `PreservedTrainingPos_DisambiguatesBook` is executed by the live check
> `ContextualDictionary_TwoContextLessons_DisambiguateBookByPosContext` (accepted earlier
> by the commit `a657b563285`); I did no renaming, it would have been an extra edit. The assigned
> control arm `ErasedTrainingPos_ExposesConstantAnswerControl` was added by this work order
> under the name from the card. The third live check,
> `ContextualDictionary_CallerMutatesContextArraysAfterAddEntry_KeepsBothLessonSenses`, is
> a separate concern about the ownership of the caller's arrays from the former accepted work (commit
> `ae4061a1c69`), it does not belong to the composition of section 4.
> **What was added in the checks.** One method `ErasedTrainingPos_ExposesConstantAnswerControl`
> in the current file `Tests/ContextualDictionaryLearningTests.cs`. The composition is literally by
> the table of section 4: a fresh empty instance `new ContextualDictionary()` (the ready dictionary
> `BuildDefault` is forbidden by the card in these checks), four questions of the panel before the lessons, two
> lessons with EMPTY surroundings of the parts of speech through the real lesson intake `AddEntry`, the same
> four questions after the lessons. The expense of the arm: 2 lesson intakes and 8 readings, as assigned.
> The expectation was written out BY HAND from the rule of the distance measure of the dictionary, and not obtained by calling
> the dictionary: for a record with two empty surroundings the distance to any question with non-empty
> surroundings equals 0.5 plus 0.5 plus 1.0, that is, 2.0, the same for both lessons, the priorities
> equal one, so the stable order gives the answer of the first record — «книга» (a book) to all
> four questions. It is said directly both in the check itself and here: this is a control of DEGENERATION, it
> is NOT declared a successful distinction of the meanings.
> **The actual printed answers of the run.** Before the lessons all four questions gave `book`.
> After the lessons all four gave «книга» (a book). Correct readings 2 of 4, correct unique
> inputs 1 of 3 — exactly the numbers that are assigned by the table of section 4. The word
> «бронировать» (to reserve) is not among the answers at all: the second meaning is lost completely.
> **What was added in the fixtures.** The folder assigned by the line of section 3 was created,
> `Tests/Fixtures/ExperimentFixes/v1/TTrainContext01/`, and only the four named files:
> `manifest.json`, `train.json`, `exam.json`, `gold.json`. The values of the lessons, the questions and
> the right answers were copied from the TRAIN and EXAM tables of this card without a change; the order
> of the lessons T1 then T2 and the repeat of the first question as the third are kept. There are no expected answers in the file
> of questions: by the contract on fixtures they are available only to the evaluator and lie separately.
> The new check reads the lessons, the questions and the right answers from these files, and the right
> answers are read ONLY after all the answers of the dictionary are received — so section 3 orders
> ("is loaded only by the evaluator"). The set of the passport fields was taken from the contract on states and
> fixtures; the fields that are absent in substance (donor, model, tokenizer,
> optimizer, source of randomness) are marked `none` with a human explanation next to them,
> there are no invented values. The fixture's own fingerprints were computed from the real
> bytes of the created files.
> **The honest boundary on the origin.** The fingerprints of the bytes of the experiment sources in the passport
> are QUOTED from this card and were not recomputed by this work order: the experiment folder
> `experiments-v2` is forbidden to the executor by the owner's word, so the source bytes were not read.
> In the passport this is recorded in a separate field with the value "not verified" and the reason. The card
> itself calls these fingerprints a receipt of the experiment that was read, and not a new recount.
> **There are no contradictions between the data of the card and the expectations of the first arm.** The lessons `[0]/[8]` →
> «книга» (a book) and `[3]/[7]` → «бронировать» (to reserve), the questions `[0,9]/[8]` and `[3,4]/[7]` in the live first arm
> match the tables of the card literally, so stopping and returning a discrepancy
> to the architect was not needed.
> **The proof of the full form, all the numbers are from the runs.** The baseline measurement before the edits:
> a forced full rebuild without increment in release mode — 0 errors, exit code 0;
> the listing of the names — 16 950 names, of them 6 names of the dictionary family; the run of these six by exact
> names — 6 passed, 0 failed; there is not a single pre-existing red one in the family (the red ones in
> the whole project were not measured: a full run without a filter is forbidden by the work order). The green run
> of the new check on the forcibly rebuilt code — 1 found, 1 passed, exit code 0.
> The sensitivity control by a corruption of a VALUE within the bounds of the code: in the reading
> `TranslateWithContext` the choice of the candidate was changed from the first to the last (the only
> feature that distinguishes the two lessons of this arm is the order of the records, because their distances and
> priorities are equal). After a forced rebuild the check turned red by its own
> assertion about the value: `Assert.Equal() Failure`, `Expected: "книга"` (a book),
> `Actual: "бронировать"` (to reserve), line 217, exit code 1; the printed answers became
> «бронировать» (to reserve) to all four questions. This is a failure by the meaning of the answer, and not a crash and not
> an exception. The byte-for-byte return of the source: the fingerprint
> `C5FDF078C1FA73D97494140441A9F8007E1F836E2F540C10FB1978B9502FD0BD`, 7337 bytes and 118 lines
> matched the baseline measurement, the modification time was updated, one more full rebuild
> without increment was performed — 0 errors, and not one source file `.cs` of project 12 and of the checks project turned out
> newer than the built assembly. The positive control after the failure: the same check is green again —
> 1 found, 1 passed, exit code 0. The preservation run of the family by EXACT NAMES: requested
> 7, executed 7, passed 7, failed 0, exit code 0; not one name of the baseline measurement was lost
> (0 lost).
> **What this work does NOT do and does not prove.** The product code in the end is not changed: the corruption
> was temporary and was returned byte for byte, there is no other edit of the product. The expectations of the existing
> checks did not change in a single line. Training was not launched, the training sets did not
> change, the numbers of former experiments were not re-measured. The delivery of the answer to the final translator
> is still not claimed: in the sources of project 27 a product caller of this dictionary
> does not exist. The quality of the distance measure itself, the behaviour on an unknown context, the automatic
> parse of the parts of speech and the dictionaries of the same name in projects 29 and 35 were not checked by this work.
> I made no commit and no push — the publication is done by the parent.
> Evidence: `artifacts/fbe/Q48-CONTEXTUAL-DICTIONARY-CHECK/` — the logs of four forced
> rebuilds, the listing of the names, the lists of names of the baseline measurement and of the executed names, the answers printed
> by the check, the exact text of the failure of the sensitivity control, the fingerprints of the sources before
> the edit and after the return, the results files of all the runs.

> Note of 25.11.2026 (executor): the fifth point of the audit queue of this day is closed — the positive
> arm was moved to the common fixture and to the whole exam panel. The audit edit at
> the beginning of this file (the mark `TRANSFER-AUDIT-20261125-980a4b40`) established that the positive
> arm `ContextualDictionary_TwoContextLessons_DisambiguateBookByPosContext` read only two
> questions of the panel out of four, held the lessons written right into the code, and the expectations as two
> constant strings. Now it reads the lessons from the arm with the kept parts of speech
> (`arm_b_pos_preserved`) of the same file of lessons `Tests/Fixtures/ExperimentFixes/v1/TTrainContext01/train.json`,
> all four questions — from the common file of questions `exam.json` in its order, and compares each
> row with its OWN independent right answer from `gold.json`, which is read only after
> all eight answers of the dictionary are received.
> A clarification of the wording of the task that is important for the next executors: `arm_b_pos_preserved`
> is an arm of LESSONS inside the common file of lessons, while the common exam panel of questions is
> a separate file `exam.json`, and the independent right answers are a third file `gold.json`. The compressed
> phrase of the audit edit mixed them; the control arm with erased parts of speech reads the panel
> of questions and the right answers, but does not read the arm `arm_b_pos_preserved` — it reads
> `arm_a_pos_erased`.
> What changed in the checks: only the body of one positive method. I did not change the name of the method —
> a renaming would have been an extra edit, this is already grounded by the note of the same day above.
> The helper readings of the fixture (`ReadLessons`, `ReadQuestions`, `ReadGold`,
> `FindRepositoryRoot`) are the existing ones reused, I added no new ones. The assertion about
> a non-empty string was not used in this file either before the edit or after it: the card directly
> calls it a bad example.
> The expense of the two assigned arms became exactly the one assigned by section 4 of this file: 4 lesson intakes and
> 16 readings, 8 per arm — four before the lessons and four after. Before the edit there were 12 readings.
> The expectations were written out BY HAND from the distance measure of the dictionary, and not obtained by calling the dictionary. The full
> measure consists of three rules: for each side of the surroundings — zero with a common part-of-speech tag and
> one and a half without a common tag, when both sides are non-empty; half a point when the side of the LESSON is empty and
> the side of the question is non-empty; and one more whole point when both surroundings of the lesson are empty. In all four
> questions of the panel both sides are non-empty, and in both lessons of this arm too, so here
> only the first rule of each pair works. Hence: the question `[0,9]/[8]` — 0 against 3.0 in favour of
> «книга» (a book); `[3,4]/[7]` — 3.0 against 0 in favour of «бронировать» (to reserve); the third question repeats the first;
> `[3,4]/[9,7]` — 3.0 against 0 in favour of «бронировать» (to reserve). The priorities of both lessons equal one,
> so it is exactly the distance that decides.
> No discrepancies between the data of this file and the product were found: all four answers computed by hand
> matched the independent right answers of the fixture, so an edit of the product code
> was not required and a return with the note "mending needed" was not necessary.
> The actual printed answers of the run in the positive arm: before the lessons all four questions
> gave `book`; after the lessons — «книга» (a book), «бронировать» (to reserve), «книга», «бронировать». Correct readings
> 4 of 4, correct unique inputs 3 of 3. The control arm, which by this work order was not
> changed, has on the same panel 2 of 4 and 1 of 3, there is no second meaning at all. This is exactly the visible
> contrast of the two arms on the same questions.
> What confirms this, and is not just read: one addressed run in release mode, as section 5
> of this file orders. Compilation errors 0, return code 0, the summary "Failed: 0, Passed: 3, Total: 3,"
> "Duration: 518 ms". The execution is proven name by name, by separate result records for each
> name, and not by the field "total": the positive arm — the outcome "passed", duration 0.497 s, start
> 11:04:56.860; the control arm — "passed", 0.016 s, start 11:04:56.881; the third check, of
> the ownership of the caller's arrays, — "passed", 0.002 s, start 11:04:56.868 (it got into the run
> because the filter is addressed to the class, and it does not belong to the composition of section 4).
> What this work does NOT do and does not prove: the product code did not change; the baseline measurement before
> the edit was not made, because the card limits the proof to one addressed run
> of two methods, while the failures are 0 and not one name of the class was lost from the execution; the sensitivity
> control by a deliberate corruption of a value was not performed — it is directly forbidden
> by the minimality of this task, and the distinguishing power of both checks is already proven by corruptions in two
> former accepted works; the acceptance of the control arm is kept within its limits and was not
> reopened. Training was not launched, the training sets did not change, the numbers of former experiments
> were not re-measured. The delivery of the answer to the final translator is still not claimed:
> this dictionary has no product caller in the sources of project 27. The other remainders of this
> file — the ownership of the arrays, the distance measure by context, the priorities, the extraction of the word stem
> and the default entries — were not taken into work.
> The honest boundary on reading the input: the file of the agent rules `AGENTS.md` (553 KB) and the contract of execution
> and checks (number 03 in this same folder, 326 KB) were not read completely — they do not fit into
> the executor's window, the limit of one reading is 25 thousand tokens. Read from the contract were the entry
> "Before the choice of every transfer", "How to finish an open transfer", "What to count as executed in the report of a transfer"
> and sections 1–8. Read completely and freshly were: this card, both arms of the file
> of checks, all four files of the fixture, the product dictionary (read only) and seven
> assigned skills — test integrity, code analysis, the review of generated code, the type
> of a quality control session, the human readability of the output, the golden rule of slices, the execution
> of code. The rules `CLAUDE.md` were delivered into the executor's context as project instructions; a separate
> full reading of the file was not done.
> I made no commit and no push — the publication is done by the parent after a personal check of the diff.
> Evidence: `artifacts/fbe/FIX-MC/contextual-dictionary-arms-2026-11-25/` — the full output of the run
> `console.txt`, the return code `exitcode.txt`, the results file `run/run.trx` and the name-by-name analysis
> of the executed cases with the printed answers `executed-cases.txt`.
