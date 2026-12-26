# P107-PRIMARY-01: the memory learned the order of actions, but the second reader answered exactly like the product one

Domain: orchestration, the order of actions in work with code (not a programming language and not translation).
Executor: Opus 5 (`claude-opus-5`), the default session mode, without a reassignment of the model.
Checker: the check was not performed; an independent checker is not assigned by this work order; a self-check is not independence.
execution_status: COMPLETED.
learning_validity: VALID_FOR_NAMED_UNIT; the unit is the trainable block of nearest neighbours (`KnnLogicalUnit<string, OrchestrationAnswer>` in `21.AgentInfrastructure/Logical/KnnLogicalUnit.cs`); the raw "before" is `raw/cold-observations.json`, the raw "after" is `raw/s0-readout.json`, `raw/arm-a.json`, `raw/arm-b.json`; the state is `state/S0.*`.
hypothesis_status: NOT_SUPPORTED_IN_VALID_COMPARISON for the named indicator (the exact match of the route and of the order of the steps on a panel of twelve inputs). The comparison is precisely valid and not spoiled: arm A is proven to follow the product path, the set of candidates is shared, there is one training.
Sources: the passport is `passport-and-skills.md`; the raw readings are `raw/*.json`; the state is `state/*`; the commands and the exit codes are `build-1.receipt.json`, `run-1.receipt.json`, `exit.json`; the correction of the accounting is `raw/budget-correction.json`.

## What was changed

The single factor is the **reader** of the trained memory. There is one training, one memory, the neighbour index is one and the same object.

The source file and the method: `21.AgentInfrastructure/Logical/KnnLogicalUnit.cs`, the writing of the lesson into the memory (`Train`) and the reading (`ExecuteAsync`).

Arm A is the product path without a single edit: a search with one neighbour (line 372) and the answer of the first response (line 377). Arm B is a separate reader that lives **only** in the host of the experiment: among the same three candidates it counts the votes per route, on a tie it takes the sum of the nonnegative similarities, then the ordinal byte order of the route, and it takes the steps from the first response of the chosen route. Distinct logical lessons vote and not records.

The product code, the product tests, the card, the index and the skills were not changed. There is no copy of the product algorithm in the host of the experiment: the query vector is built by the private builder of the vector of the product unit itself, called by reflection, and the search goes in the same object of the index.

The honest limit of the consumer: this trainable unit has no callers in the product code, the references come only from tests. Therefore the "product path" means the product reading method of the unit itself and not a product flow that calls it. The registry of the trained units and the panel are the harness of the experiment.

## What it was checked on

The set "memory of the order of actions of one topic of orchestration", verbatim: eight lessons (four "review first", four "build first") and four exam inputs that are not in the training. The panel of readings is twelve requests: eight training control requests and four exam requests, they are counted separately.

The initial state: there is no trained unit at all. The cold twelve are exactly twelve observations "there is no trained unit" before the registration: there was no training on an empty set (it is impossible), there was no search.

The model: the native unit, vectors of 64, one neighbour, the threshold of ordering a lesson 0, the word-piece vocabulary 320 only on the training rows, the neighbour index m8 / efConstruction64 / efSearch32. One training is one batch of eight lessons through the native path of writing. The type of the answer is mutable (an array of steps), therefore the policy of owning the answer is passed explicitly: the memory copies the answer both at the intake and at the output; in the manifest of the model this is visible as `knn-answer-snapshot:custom`.

The budget: 50 assigned, 51 in fact, one call more. Beyond the budget exactly one ordinary reading was performed: the observational input about translating a greeting. The work order permits observing and recording it and does not require giving it up, but it is not part of the assigned 50. It is not included in the numbers of the panel; the analysis is `raw/budget-correction.json`. This is a defect of the accounting of the host of the experiment, found from its own exit receipt, and not a change of the factor or the dose.

## What came out

| Indicator, unit and scope | A before | A after | B before | B after | Change and meaning |
|---|---:|---:|---:|---:|---|
| Accuracy, training control rows (the route AND the steps exactly), 8 inputs | no answer | 8 of 8 | no answer | 8 of 8 | 0; the threshold of degeneration: a constant label gives 4 of 8 |
| Accuracy, exam (the route AND the steps exactly), 4 inputs | no answer | 4 of 4 | no answer | 4 of 4 | 0; the threshold of degeneration: a constant label gives not more than 2 of 4 |
| Reading of the saved state, control rows / exam | — | 8 of 8 / 4 of 4 | — | the same state | a common beginning for both arms |
| Records of the index per logical lesson | — | 1 (measured: 8 records for 8 lessons) | — | 1 | there were no duplicates |
| Equality of arm A to the product path | — | 12 of 12 | — | — | the condition of the validity of arm A is fulfilled |
| Inputs where the first response and the majority gave a different route | — | — | — | 0 of 12 | the cause of the equality of the arms |

The cost. The transition of training is one for both arms: 99.2 ms, 444 600 bytes allocated. The whole run: 0.51 s, 3 350 560 bytes allocated, the peak of the working set 45 821 952 bytes, the processor time 0.5625 s. The difference B−A in the cost of the training = 0 (there is one training, the arms only read). The time of one reading separately for each arm is **not measured**. The layers of the model: **N/A with the reason**: a memory of nearest neighbours has no neural layers and no optimizer. The levels: the level Unit (`ILogicalUnit`), the executed depth 1; the level Flow is not involved.

The actual answers of the exam of both arms: "review code before implementing change" → "review first" from lesson u1 (confidence 0.8367); "inspect code before implementing change" → "review first" from u1 (0.8018); "implement change before reviewing code" → "build first" from u5 (0.6); "implement change before inspecting code" → "build first" from u5 (0.6). The reference matched on all four.

The observational input "translate a greeting" received the answer "build first" with the confidence 0.4472. This is an observation: the unit always answers with the nearest neighbour, even when the input is not from its topic. It is not a check of a refusal: the contract of a refusal is not assigned by the card.

The proof that arm A is the product path: for all twelve inputs the record of the real reading matched the first candidate of the set of width three, and the confidence matched. The answering record is identified from the product output itself (the first identifier in the list of evidence of the result) and not by reflection. The match was expected from the mechanism (the width of the search beam is taken as the maximum of the setting 32 and the requested number, therefore the beam with one and with three candidates is the same), but "usually" does not go into the acceptance, and the twelve matches were obtained in fact. On a divergence on even one input the program would have exited with code 3 and would not have admitted the arms to the comparison.

The controls. Equal similarities were found in the real sets (u1 and u2 on "inspect code before implementing change", exactly 0.801784; u5 and u6 on the last two exam inputs, exactly 0.6); all permutations inside the equal groups were recomputed on the saved set, the winner did not change anywhere. Two controlled calls of the reader on three real records with a declared equal similarity gave one and the same route in the direct and in the reverse order. The rule "lessons vote and not records" was checked on a failing case: three records of one lesson against one of another lesson give two distinct lessons and not three against one, and the tie is decided by the sum of the nonnegative similarities. The calibration of the single evaluator (five cases, without accessing the memory): a right answer is a success, a wrong route is a failure, a right route with reversed steps is a failure, an extra step is a failure, an absence of an answer is a separate field. The rule of a tie by the ordinal of the route was announced in advance but was never reached: not measured.

## The gains and the deteriorations

The gain of the training is real and measured: it was "no answer" on all twelve inputs, it became 8 of 8 on the training control rows and 4 of 4 on the exam, that is, above both thresholds of degeneration. This is not the case "zero to zero": the memory acquired the skill of the order of actions and generalized it to four inputs that were not in the training.

There is no gain from the change of the reader: the difference B−A equals zero on both halves of the panel. There is no deterioration either. The cause is named by a number: on none of the twelve inputs did the first response and the majority by the route diverge. Under the work order the equality of the arms here is an honest result and a confirmation of the limit (the product reader already chooses a legitimate neighbour on this panel), and not a gain of the second reader.

The price of the second reader: the same set of candidates but requested with width three instead of one; additional trainings zero. The separate cost of one reading for each arm is not measured, therefore "cheaper/more expensive" is not asserted.

A side observation worth recording: on the input "inspect code before implementing change" the memory answered from the lesson "review code then implement change", and its own lesson "inspect code then implement change" turned out to have exactly the same similarity 0.801784, that is, it did not come out ahead. The word "inspect" in the 64-dimensional vector of word pieces did not pull its own lesson out. This did not influence the result (the route of both is one), but for future experiments it is a real fact about the representation and not noise: the representation does not distinguish the synonymous pair.

## The limit of the conclusion and the candidate of a change

What the measurement proves: on this panel and on this trained memory the product reading by the first response gives exactly the same answers as a legitimate aggregation by the majority; both readers are completely right; the rule "lessons vote and not duplicates" is implemented and checked on a failing case; the stability to a permutation of equal candidates is confirmed where equal candidates really existed.

What the measurement did not measure: the case where the first response errs and the majority is right; it did not arise on this panel even once, therefore the benefit of the aggregation is not refuted but simply not checked. Not measured: the separate cost of one reading for each arm; the rule of a tie by the ordinal of the route; the behaviour with more than one record per lesson (measured: exactly one); refusing an input outside the topic; an independent check by another executor. The quality of an ordinary search was not measured with a synthetic list of identifiers.

The candidate for a transfer is **not the aggregation**. There are no data for replacing the product reader: on the only measured panel the gain is zero, therefore this measurement does not permit changing the answer of the first response (line 377) to a majority by the route. Such a replacement can be assigned only after a panel where the top candidate and the majority diverge; there is no such panel in this set.

The useful and cheap candidate is another one. The order of the list of evidence in the product reading (lines 397–401: first the identifiers of the responses of the search, then the evidence of the lesson) turned out to be the only way to learn the answering record **without** reflection, and it is exactly what made the proof of the product path possible. Now this order is not pinned as a contract anywhere: any future edit that swaps the concatenation of the lists will silently break every external check of "from which lesson the answer came". The proposal: pin the order with a contract comment and with one product test "the first identifier of the evidence is the record of the answer". The main code is not changed automatically; the edit and the test are a separate decision of Luba.

The second candidate, also outside an edit of the product: if a legitimate aggregation is ever needed, it must be built as a separate logical block on top of the memory and not as a branch inside the product reading. The reader of arm B is a deterministic aggregation over a trained memory, it learns nothing itself; it must not be passed off as a trained mechanism.

No new launches were performed for the sake of writing this report.

## The declared deviations

The first: a narrow access by reflection to the private links of the trained unit (the neighbour index, the word-piece vocabulary, the selector of the text, the dimension of the vector, the map of the records) and to the private static builder of the vector, exactly so that both arms read one and the same index and one and the same builder, that is, "the set of candidates is the same by construction". The second: the entry of the script accepts the limited steps of the build and the run of the same entry, the same directory of results and the same claim; the command of the card without arguments stays valid.

An open defect created by the executor: the accounting of the observational input on the axis of the panel readings, because of which the actual count of calls is 51 against the assigned 50. Corrected by a corrective receipt from the saved readings, without repeated calls and without a repeated training.

## The personal check by the architect from the raw data

I read the numbers below myself from the saved files, not from the report of the executor, and they matched.

| Check | What was read | Result |
|---|---|---|
| the training is real and not "zero to zero" | `metrics.json`, the section of the accuracy | cold 0 of 8 and 0 of 4 ("no answer") → 8 of 8 and 4 of 4 |
| the thresholds of degeneration next to every number | the same | 4 of 8 for the control rows, not more than 2 of 4 for the exam: they are written in the indicators themselves |
| the difference of the arms | the same | 0 on both halves; inputs with a divergence of the first response and the majority 0 of 12 |
| arm A is the product path | `raw/product-path-equality-proof.json` | 12 of 12 on the record and 12 of 12 on the confidence |
| records of the index per lesson | `raw/records-per-lesson.json` | exactly 1 (8 records for 8 lessons), measured |
| the control of the permutation is not empty | `raw/permutation-control.json` | equal groups are found in the real sets, the winner is stable everywhere |
| the duplicates of a lesson do not vote twice | the same, `metrics.json` | true, proven by a separate recomputation on a failing case |
| the budget | `metrics.json`, the section of the budget | 50 assigned, 51 in fact, the flag "the budget is kept = false" is written in the indicators themselves |
| the cost | the same | one training for both arms, 99.2 ms; the difference B−A in the training 0; the layers and the optimizer are N/A with the reason |

What I accept in particular. The executor itself found its overspending from its own exit receipt and recorded it with the flag "the budget is kept = false" directly in the indicators, instead of fitting the axis of the accounting. And it said directly what it was tempting to keep silent about: the rule "lessons vote and not duplicates" **never fired** on the real sets, because there were no duplicates, and it proved the rule by a separate recomputation on a failing case. The main limit is named just as honestly: the benefit of the aggregation is not refuted but **not checked**, because the case "the first response errs, the majority is right" did not arise on this panel.

What I did not check personally: the content of the saved state byte for byte (the presence of the files and the recorded signatures were checked); I accepted the reflected access to the private links as a declared deviation: the training went through the native path of writing, the reading of arm A through the native method, and the equality to the product path is proven on all twelve inputs.

## A note about the version of the card: it was corrected after the work order had been issued

The experiment was performed against the **published** version of the card, its signature is recorded in the passport of the executor. After the work order was issued, a parallel session of documentation corrected the card locally, and at the moment of writing this report its edit is not yet published. I compared the difference myself:

- **the address of the source did not change**: the same `21.AgentInfrastructure/Logical/KnnLogicalUnit.cs` that the experiment followed;
- the new version replaces the dated blocks of the acceptance by one block of the entry and the self-check and says directly that it **does not change the data, the budget, the commands and the queue**;
- one acceptance requirement is **added** in it, and this experiment did not cover it: a negative witness from the data of the card must detect the loss of an eligible candidate. Such a case did not arise in this experiment; it is honestly recorded as "not checked", and now it also becomes the named remainder under the new version of the card.

Therefore the result of the experiment stays valid for its version of the task, and the added requirement is separate future work and not a hidden gap.
