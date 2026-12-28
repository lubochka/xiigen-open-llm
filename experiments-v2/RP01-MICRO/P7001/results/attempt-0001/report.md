# P70-PRIMARY-01 (P70.1, profile D08): the converter of a pair was throwing out the guilty owner, and two different lessons became one

Domain: orchestration (the analysis and correction of execution traces). Executor: Opus 5, the mode Extra UltraCode (`opus` / effort `max`), at Luba's direct word in the current session.
Checker: the check was not performed. An independent check is made by the parent architect after this report; I do not call a self-check a check.
execution_status: **COMPLETED**.
learning_validity: **VALID_FOR_NAMED_UNIT**; the unit is `KnnLogicalUnit&lt;string,string&gt;` (`21.AgentInfrastructure/Logical/KnnLogicalUnit.cs`); the raw before is `before.json` (there is no trained instance, 4 named refusals), the raw after is `arms.json` (the passports and the memory of both arms) and `after.json` (all 18 outputs).
hypothesis_status: **SUPPORTED_FOR_NAMED_METRIC**: for the indicator "number of distinguishable vectors of the training inputs", for the indicator "number of reachable lessons of the memory" and for the accuracy on this panel of 4 lessons.
Sources: the passport `docs/plans/replanning-possible-diffs/experimets/cards/P70-wikitrace-context.md` (sha256 `1ea828104fe2a4a0030efb873ffd7047f1073299c431b632fae1a4be86f8a858`, the same before and after the work: the card was not changed); the readings `before.json`, `arms.json`, `after.json`, `metrics.json`, `status.json`, `step-journal.json`, `build.out.txt`, `run.out.txt`; the frozen prediction `замороженное-предсказание.md` (sha256 `19c16e5075294aee982d935fa0fdcd345b715572fc7690039946242eeb1d5f34`, written before the first run and not edited). The command: `pwsh -NoProfile -File C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P7001/Run-Experiment.ps1`; the return codes: the build 0, the run 0, the script 0.

## What was changed

One factor: the preparation of the training input, that is, the section **before** the training on which the training entirely depends.

The source method: `42.ProjectWikiDomain/WikiTraceAggregatorTrainingPipeline.cs`, the method `ToDpoMetricPair`, lines 112–140 (the sha256 of the file at the moment of the run is `53e7aa3afb1914b0a60d0757e392d2307ec6c30a1129057b7f6e4dfaae76ab5b`). It assembles a training triple "request, right answer, rejected answer" from an analysis pair, but it reads only two fields of it: `pair.PairId` and `pair.RejectedType`. The fields `pair.A` (the original trace), `pair.Chosen` (the right correction) and `pair.Rejected` (the wrong correction) of the record `WikiTraceAggregatorDpoPair` (`ProjectWikiDomainModels.cs`, lines 1471–1481) are not used a single time.

**Arm A** is the present form: only the type of the error gets into the request, by the template `DEFECT_TYPE_{type}`; the owner is not in the request at all.
**Arm B** is the repair: the same skeleton, the same markers of correctness, the same order of words, the same word-piece vocabulary of 320, the same budget; the original fields of the pair are returned into the same fields of the template: the trace `pair.A` into the field of the request (the owner, the error in the canonical order), `pair.Chosen` into the field of the right answer, `pair.Rejected` into the field of the rejected one. Every original field returned into its own field, therefore the reference of the answer did not get into the request.

Where a lesson writes the skill and who reads it: both copies of the converter → 4 lessons → `KnnLogicalUnit.Train` (the memory of the unit: the word-piece vocabulary, the neighbour index, the mapping of answers) → the ordinary output `ExecuteAsync` of the same instance. This is a real training of the memory of the unit; it has no neural gradients by construction, and "0 neural updates" does not mean here "there was no training".

The product code is not changed by a single line: both converters are copies inside the host of the experiment `experiments-v2/RP01-MICRO/P7001`.

**Next to it in the same project there is a working pattern of the reverse behaviour.** `42.ProjectWikiDomain/CrossStackBusinessFlowGraphTrainingPipeline.cs`, the method `ToMetricRows`, lines 702–707, assembles the same kind of triple `ProjectWikiDpoMetricPair`, but it puts the original trace `pair.A` directly into the field of the request and adds the numbers of the required paths and of the evidence to both answers. So the loss of the context is a peculiarity of exactly the converter of the trace analysis, and it is neither a common technique of the project nor a limitation of the format of the triple.

## What it was checked on

The data of the passport, 4 tuples, two types of error × two owners; the rejected answer is the same verb with the other owner:

| Lesson | Trace (TRAIN) | Reference | Rejected | Type of error |
|---|---|---|---|---|
| 1 | `owner=parser; error=missing_rule` | `repair parser` | `repair verifier` | missing_rule |
| 2 | `owner=verifier; error=missing_rule` | `repair verifier` | `repair parser` | missing_rule |
| 3 | `owner=parser; error=wrong_order` | `reorder parser` | `reorder verifier` | wrong_order |
| 4 | `owner=verifier; error=wrong_order` | `reorder verifier` | `reorder parser` | wrong_order |

The exam is the same 4 pairs, the fields of the trace in the reverse order (`error=…; owner=…`). The exam was not taught to the learner.

The initial state: **there is no** trained instance. The training of the unit is a static factory, an empty set of lessons refuses with the code `TRAINING_EXAMPLES_REQUIRED`. Therefore the 4 cold observations are recorded as 4 named refusals and not as "zero right answers": these are different statements.

The model: the width of the vector 64, the number of neighbours 1, the threshold of confidence 0, the word-piece vocabulary of 320 was trained separately in each arm (the texts of the arms are different). Conditions (predicates) were not passed in either arm, therefore the predicate half of the vector is empty and the compared signal is exactly the training text. The policy of the ownership of the answer resolved by default as `known-immutable`: the answer is a string.

**The actual training text byte for byte.** Arm A:

```
[1] CODE_TRACE_DPO DEFECT_TYPE_MISSING_RULE choose complete source grounded trace aggregation reject failed trace aggregation. Primary gate failed units remediation stop decision.
[2] CODE_TRACE_DPO DEFECT_TYPE_MISSING_RULE choose complete source grounded trace aggregation reject failed trace aggregation. Primary gate failed units remediation stop decision.
[3] CODE_TRACE_DPO DEFECT_TYPE_WRONG_ORDER choose complete source grounded trace aggregation reject failed trace aggregation. Primary gate failed units remediation stop decision.
[4] CODE_TRACE_DPO DEFECT_TYPE_WRONG_ORDER choose complete source grounded trace aggregation reject failed trace aggregation. Primary gate failed units remediation stop decision.
```

Lessons 1 and 2 match byte for byte, while their right answers are different (`repair parser` against `repair verifier`). The same for lessons 3 and 4. Arm B:

```
[1] CODE_TRACE_DPO DEFECT_TYPE_MISSING_RULE owner=parser; error=missing_rule choose complete source grounded …
[2] CODE_TRACE_DPO DEFECT_TYPE_MISSING_RULE owner=verifier; error=missing_rule choose complete source grounded …
[3] CODE_TRACE_DPO DEFECT_TYPE_WRONG_ORDER owner=parser; error=wrong_order choose complete source grounded …
[4] CODE_TRACE_DPO DEFECT_TYPE_WRONG_ORDER owner=verifier; error=wrong_order choose complete source grounded …
```

**The budget.** Planned by the passport: 8 lessons; 20 observations (4 cold + 4 exam × 2 arms + 4 checks of the training × 2 arms). Actually: 8 lessons; 4 cold observations (0 output calls, these are refusals of the training) + 16 output calls = exactly the 20 observations of the passport. **Beyond the budget there are 2 output calls** for the negative control that the parent's work order assigned as an obligatory control; they are listed separately and not included in the main result. In total 22 observations, 18 output calls.

## What came out

| Indicator, unit and scope | A before | A after | B before | B after | Change and meaning |
|---|---:|---:|---:|---:|---|
| Reachable lessons of the memory, count out of 4 (**the main result**) | there is no instance | **2** | there is no instance | **4** | +2. In arm A lessons 2 and 4 were not returned by any of the 8 requests: exactly half of the trained memory is unreachable, and this is deterministic |
| Distinguishable vectors of the training inputs, count out of 4 lessons (**the primary measurement of the loss**) | there is no instance | **2** | there is no instance | **4** | +2. Two lessons of four in arm A have an identical vector with different answers: the distinguishing information is lost before the training |
| Training inputs distinguishable byte for byte, count out of 4 | there is no instance | 2 | there is no instance | 4 | +2, the same loss at the level of the text |
| Accuracy, check of the training, right out of 4 | there is no instance | 2 | there is no instance | 4 | +2. The count 2 in arm A is deterministic: both requests of an identical pair return one record of the memory, exactly one can match |
| Accuracy, exam (the fields of the trace the other way round), right out of 4 | there is no instance | 2 | there is no instance | 4 | +2, the same deterministic count |
| Exam inputs that matched the training ones byte for byte, out of 4 | not applicable | **4** | not applicable | **0** | −4. In arm A the exam is physically not an independent presentation |
| A substitution of the reference into the training input, count | not applicable | 0 | not applicable | 0 | 0 in both arms, the requirement is met |
| Refusals `NO_KNN_NEIGHBOURS` / `INPUT_REQUIRED` / of the policy of the ownership of the answer, count | not applicable | 0 / 0 / 0 | not applicable | 0 / 0 / 0 | there are no refusals after the training |
| Cold observations: the named refusal `TRAINING_EXAMPLES_REQUIRED`, count | 4 | — | 4 | — | there is no trained instance; this is not a zero accuracy |
| Time of training the memory, ms | not applicable | 144.243 | not applicable | 9.096 | I do not declare the factor the cause: arm A went first and paid for the warm-up of the runtime |
| Bytes allocated at the training | not applicable | 611 424 | not applicable | 802 216 | **+190 792 bytes (+31 %) is the measured price of the repair** |
| Occupied cells of the token half (width 32) | not applicable | 29 | not applicable | 29 | the same |
| Distinguishable numbers of word pieces, count | not applicable | 48 | not applicable | 61 | +13: the text of arm B is longer |
| Cells with a collision / the maximum depth | not applicable | 16 / 3 | not applicable | 21 / 4 | there are more collisions, but they did not destroy the distinguishability of the vectors |

The cost of a real training transition: A = 144.243 ms and 611 424 bytes, B = 9.096 ms and 802 216 bytes; B − A = −135.147 ms (I do not attribute it to the factor) and +190 792 bytes.

The resources of the whole run in separate lines: wall time 858.391 ms; processor time 250 ms; 3 651 968 bytes allocated; the peak of the working set 35 209 216 bytes.

The layers of a neural model are not applicable: there is no neural model in this experiment. The levels: **Unit is involved** (`KnnLogicalUnit`, the depth of execution 1), **Flow is not involved**, the orchestrator is not involved. The effort of preparation: 4 lessons per arm, one pass each of the training of the word-piece vocabulary and of the building of the neighbour index.

**Every actual answer and the reference** (the confidence is a cosine, that is, a measure of the match of the vector of the request with the vector of the nearest lesson):

| Group | Arm | Question | Reference | Actual answer | Right | Confidence | Nearest lesson |
|---|---|---|---|---|---|---:|---|
| check of the training | A | train-1 | repair parser | repair parser | yes | 1.0 | train-1 |
| check of the training | A | train-2 | repair verifier | **repair parser** | no | 1.0 | **train-1** |
| check of the training | A | train-3 | reorder parser | reorder parser | yes | 1.0 | train-3 |
| check of the training | A | train-4 | reorder verifier | **reorder parser** | no | 1.0 | **train-3** |
| exam | A | exam-1 | repair parser | repair parser | yes | 1.0 | train-1 |
| exam | A | exam-2 | repair verifier | **repair parser** | no | 1.0 | **train-1** |
| exam | A | exam-3 | reorder parser | reorder parser | yes | 1.0 | train-3 |
| exam | A | exam-4 | reorder verifier | **reorder parser** | no | 1.0 | **train-3** |
| check of the training | B | train-1 | repair parser | repair parser | yes | 1.0 | train-1 |
| check of the training | B | train-2 | repair verifier | repair verifier | yes | 1.0 | train-2 |
| check of the training | B | train-3 | reorder parser | reorder parser | yes | 1.0 | train-3 |
| check of the training | B | train-4 | reorder verifier | reorder verifier | yes | 1.0 | train-4 |
| exam | B | exam-1 | repair parser | repair parser | yes | 1.0 | train-1 |
| exam | B | exam-2 | repair verifier | repair verifier | yes | 1.0 | train-2 |
| exam | B | exam-3 | reorder parser | reorder parser | yes | 1.0 | train-3 |
| exam | B | exam-4 | reorder verifier | reorder verifier | yes | 1.0 | train-4 |

In arm A the very mechanism of the loss is clearly visible: four different questions received only two different nearest lessons, `train-1` and `train-3`. The lessons `train-2` and `train-4` did not come back a single time.

The cold group, 4 observations: there is no answer, the named refusal `TRAINING_EXAMPLES_REQUIRED`, there is no trained instance.

**The negative control** (2 calls beyond the budget). One and the same input without the owner token is given to both arms. Arm A answered `repair parser` with the confidence 1.0; arm B answered `repair parser` with the confidence 0.984. **The answers matched.** So the difference between the arms cannot be explained by an extraneous difference of the memory: when there is no owner in the request, the advantage of arm B disappears. The reservation was written in advance and remains in force: this input matches the training input of arm A byte for byte (arm A does not put the owner into the request at all), therefore for arm A it is a repeat of a training row and for arm B a new row: the confidence 0.984 against 1.0 shows exactly this. The control answers only the question "do the arms match when there is no owner in the request" and nothing else.

## The prediction against the fact

The frozen prediction was written before the run and was not edited. **It matched completely, all six numbers:** distinguishable inputs 2 against 4, distinguishable vectors 2 against 4, the check of the training 2/4 against 4/4, the exam 2/4 against 4/4, matches of the exam with the training inputs 4/4 against 0/4, a substitution of the reference 0 in both arms. The cold refusals (4 × `TRAINING_EXAMPLES_REQUIRED`), the zero refusals after the training and the confidence of about 1.0 matched too.

There are no divergences from the prediction. The predicted explanation of the mechanism was confirmed separately: **in arm B all four exam answers received a confidence of exactly 1.0, although the text of the exam does not match the training one in any of the four cases.** The confidence is a cosine between unit vectors, so the exam vector is exactly equal to the training one, although the fields of the trace are rearranged. This is a direct measured confirmation that the token half of the vector (`KnnLogicalUnit.cs`, lines 462–467) is a counter `vector[|piece number| % 32] += 1` without a position: the order of the fields is invisible to the model.

An honest narrowing of the claim follows from this: **arm B won by the mere presence of the owner token and not by the canonical order of the fields.** The passport named the order "owner, error" part of the repair; the measurement shows that the order makes no contribution.

Two warnings of the prediction did not come true, and this is a result too: the collisions modulo 32 turned out to be abundant (in arm B 21 cells of the 29 occupied ones carry more than one number of a piece, the maximum depth is 4), but they did not destroy the distinguishability of the four vectors; the segmentation of the word-piece vocabulary at the junction of the fields did not shift the exam vector.

## The corrected interpretation: an edit of the text, the numbers were not changed

The first version of this report carried a wrong interpretation: as if the count "2 of 4" in arm A were an expected average, while in a separate run any value from 0 to 4 was admissible. **This is wrong.** The formulation was initiated by the parent architect in a clarification to the work order after the beginning of the run; the executor accepted it without comparing it with the executor's own frozen prediction, where the right thing had been written from the very beginning: "The number 2 of 4 is stable, and the SPECIFIC lesson that wins is not". The error of accepting the clarification is on the executor, the initiative of the formulation is on the parent architect. The error was found by the parent architect on rereading the raw readings.

The right statement: **the count 2 of 4 in arm A is deterministic.** Both requests of an identical pair have one and the same vector, and the search of a neighbour is deterministic once the graph is built, therefore they always return one and the same record of the memory; their expected answers are different, so exactly one of the two can match, in any run. What is not reproducible between processes is only **which** of the two lessons will win and, consequently, which two requests exactly will turn out to be right and which lesson will become unreachable.

What is changed by this edit and what is not: only the text of the interpretation in this report is corrected. **Not one measured number is changed, not one file of readings was edited.** Checked by a search over all the files of the results: the wrong formulations "expected average" and "from 0 to 4" do not occur in the readings a single time; the only mention of irreproducibility in the readings is the field `второе_ограничение_воспроизводимости` (the second limitation of reproducibility) in `before.json`, and its text has from the very beginning spoken exactly of the "choice of the neighbour that wins", that is, it is right. The frozen prediction is not touched in any form. A repeated run was not performed and was not required.

## The gains and the deteriorations

**The main gain is the reachability of the trained memory: 2 of 4 lessons against 4 of 4.** In arm A the lessons `train-2` and `train-4` were not returned by any of the eight requests: **exactly half of the trained memory is dead, and this is deterministic.** Which lesson of each pair exactly will turn out to be dead is random, but that exactly one is dead in each pair is not random at all: two lessons with an identical vector and different answers share one point of the memory, and the second of them is unreachable by construction. This statement is stronger than accuracy: it says not "the model sometimes makes mistakes" but "part of the taught knowledge is physically impossible to get back". In arm B all four lessons are reachable.

**The gain on the primary measurement of the loss:** the number of distinguishable vectors of the training inputs 2 → 4 of 4 lessons. The indicator is deterministic: the vector is completely determined by the text, the word-piece vocabulary and the folding modulo 32, randomness is not part of it. By this indicator the hypothesis P70.1 is supported.

**The gain in accuracy:** the check of the training 2/4 → 4/4, the exam 2/4 → 4/4 on this panel. Both counts are deterministic, see the section "The corrected interpretation".

**The deterioration, measured:** the training of arm B allocated 190 792 bytes more (611 424 → 802 216, +31 %). The training text is longer by the field of the trace, and the distinguishable word pieces became 61 against 48. This is the real price of the repair on the axis of memory.

**The deterioration, not established:** the time of the training of arm A (144.243 ms) is greater than the time of arm B (9.096 ms), although the text of arm A is shorter. I do not declare the factor the cause: arm A was executed first and paid for the warm-up of the runtime, there is no separate control for this in the budget. This is an observation and not a measured speed-up.

## The limit of the conclusion and the candidate of a change

**What the measurement proves.** On the assigned panel of 4 lessons the present converter of a pair loses the only field that distinguishes two guilty owners with one type of error. The trainable unit physically cannot learn to tell them apart: two lessons receive an identical vector with opposite right answers, share one point of the memory, and one of the two becomes unreachable. Restoring the original fields of the pair into the same fields of the template returns this distinction.

**What the measurement did NOT prove.**

1. **The count is reproducible, the winner is not.** The count 2 of 4 in arm A is deterministic: both requests of an identical pair return one and the same record of the memory, and their expected answers are different, therefore exactly one can match, in any run. What is not reproducible between processes is which of the two lessons will win and which will turn out to be unreachable: the index of approximate neighbours holds a static unseeded random number generator (`06.VectorSearch/HnswIndex.cs:41`), which is used when the levels of the nodes of the graph are assigned (`RandomLevel()`, line 253), and `Search` returns `candidates.Take(topK)` (lines 145–165), so with two neighbours at a zero distance it is the order of traversing the graph that chooses the winner. The determinism of the count holds on the condition that the exact match (the score 1.0) is found at all; on a graph of 4 nodes with the search width 32 and the connectivity of the zero level it cannot be missed, and the observed confidence 1.0 in all eight outputs of arm A confirms this. This reasoning does not carry over to a large panel. Repeated runs for the sake of a spread of the count are not needed, the count has no spread; measuring the spread of the identity of the winner was not assigned by the work order, and it is not required for the conclusion.
2. **The equality of the exam vector and the training vector is measured through the confidence, it is not measured byte for byte.** The confidence 1.0 means a cosine of 1 between unit vectors, that is, an exact match; the limit is the same as in point 1: on a large panel one must not reason so.
3. **The reproducibility of the bytes of the sources is limited.** At the moment of the run the files `21.AgentInfrastructure/Logical/KnnLogicalUnit.cs` (sha256 `f8a2e5783dafcb9979511ab357b2f9cbb3b549ef80f7a2c31d3ad67bb55867f5`) and `IKnnAnswerSnapshot.cs` (sha256 `a36324e2549990c7d9037b1d0ae77338675254c9ef3f49e9b434fe8e0d519932`) have uncommitted edits of a parallel session. The fingerprints belong to the bytes of the working tree and not to the bytes of any commit; the run can be repeated on the same bytes only from the same working tree.
4. **The panel is tiny.** 4 lessons, 2 types of error, 2 owners. The abundant collisions modulo 32 did not destroy the distinguishability here, but with a larger set they may: the indicator "distinguishable vectors" is there exactly for this and must be counted on every new panel.
5. **The gain is limited to the memory of the correction and does not extend to the product `WikiTraceAggregator`.** This is a new compact consumer assembled for a check of the loss of information. It does not prove an influence on the historical neural checkpoint of direct preference training and does not replace a future check of it. The neural ordinary consumer of the found checkpoint is still not established.
6. **The order of the fields makes no contribution**, see the section "The prediction against the fact". The repair should be justified by the presence of the fields and not by their canonical order.
7. The experiment checked the preparation of the input and the training of the memory of the unit. It did not check the product path `ProjectWikiDpoMetricRunner` and did not touch the product code, the product tests and Git.

**The exact source method and the proposed candidate for a change** (the decision belongs to Luba, the main code is not changed automatically):

The file `42.ProjectWikiDomain/WikiTraceAggregatorTrainingPipeline.cs`, the method `ToDpoMetricPair`, lines 112–140. Now only `TokenSafe(pair.RejectedType)` is substituted into the template. It is proposed to return the original fields of the pair into the same fields of the template, on the pattern of the already working neighbour `CrossStackBusinessFlowGraphTrainingPipeline.ToMetricRows` (lines 702–707) of the same project:

- in the field of the request: `pair.A` right after the marker `DEFECT_TYPE_{type}`;
- in the field of the right answer: `pair.Chosen` right after the same marker;
- in the field of the rejected answer: `pair.Rejected` right after the same marker.

The markers of correctness, their order, the word-piece vocabulary and the budget do not change. The expected price according to the measurement of this experiment is approximately +31 % of the memory allocated at the training because of the longer training text. I do not propose to transfer the change into the main code without a separate decision of Luba and do not transfer it myself.
