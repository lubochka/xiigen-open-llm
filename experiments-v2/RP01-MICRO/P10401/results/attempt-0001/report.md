# Experiment 104, the subcase of the strict admission: the learned plan reaches the consumer if the admission by schema is applied before the cut-off of the neighbours

Domain (topic of the training): orchestration, the order of actions of a flow. The check profile: the sequence of actions of a unit and a flow (in the card: D08). The subcase: the strict admission before the selection of the best ones (in the card: P104.1).
Executor: Claude Opus 5, the maximum reasoning effort.
Checker: an independent check was not performed, the experiment had one executor. The architect checked the result personally against the raw data; the section of the personal check is at the end of the file.

execution_status: COMPLETED.
learning_validity: VALID_FOR_NAMED_UNIT. The unit of training is the memory of the trainable block of nearest neighbours plus the word-piece vocabulary inside it. The raw "before": before.json: there is no trained instance, the training on an empty set refuses with the code TRAINING_EXAMPLES_REQUIRED. The raw "after": after.json: four lessons in the manifest of the model, the saved sets of candidates and the actual answers.
hypothesis_status: SUPPORTED_FOR_NAMED_METRIC, in terms of the indicator "a legitimately accepted answer reached the consumer" on this profile and this set.
Sources: the passport of the experiment in the published card of the admission of a law (docs/plans/replanning-possible-diffs/experimets/cards/P104-law-eligibility.md, snapshot c8f3908f372d2597c87a553f539eaed5d8748ba6); the raw evidence: before.json, arms.json, after.json, vectors.json, dry-controls.json, acceptance.json, metrics.json, status.json, build.log, runtime-stdout.log, exit.json; the command: pwsh -NoProfile -File "C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P10401/Run-Experiment.ps1".
The identity of the sources: branch codex/dpo-implementation, the local head at the moment of the run 2004e81030c96aff71762b24585242048ed2ef9d. What was measured is the dirty bytes of the working tree, not the head: KnnLogicalUnit.cs sha256 3dfc1e9f40f0800e… (the head 63378d99f009a42d…), HnswIndex.cs sha256 695f60654f03bbcf… (the head e688a8ec72da5eef…). These files had been changed in the working tree before the beginning of the experiment; the experiment did not change them.

## What was changed

The single factor: the order in which the admission by schema is applied relative to the cut-off of the neighbours.

The source code that produced this: 21.AgentInfrastructure/Logical/KnnLogicalUnit.cs, ExecuteAsync, the method that outputs the answer, lines 372–379. Two operations go there in a row: hits = _index.Search(query, _k), the search with a cut-off to the number of neighbours, and at once best = hits[0], the choice of the first one. There is no check of the legitimacy of the schema in this method at all; only the consumer can make it, having already received the answer. The cut-off itself lives in 06.VectorSearch/HnswIndex.cs:189–191: the traversal of the layer goes with the width Math.Max(_efSearch, topK), and then candidates.Take(topK) is applied.

Where a lesson writes the skill and who reads it: the lesson is written into the memory of the block by the training method Train (the word-piece vocabulary is trained there too, line 252; the neighbour index is built by line 255); it is read by the same block in ExecuteAsync, and then the answer goes to an ordinary consumer, a sequence of safe appends to the log of the unit.

Arm A is the product order: the cut-off of the neighbours, then the check of legitimacy at the consumer. Arm B is a narrow copy of exactly this tail of the choice, in which the admission by schema and by the logical identity of the lesson is applied BEFORE the final cut-off; after that comes the same choice of one. The trained instance, the corpus, the features, the vocabulary, the index, the confidence threshold and the real access guard are shared by the arms: it is one and the same trained block. The copy is marked in the code by markers of the beginning and the end.

The second copy in the host is a measuring one (the construction of the features). It is needed only for the numbers: the product method of constructing the features is private, while the equality of the vectors had to be shown by a number. Its equivalence to the native path is proven by the match of the ranked lists of candidates on all five rows of the exam (5 of 5).

## What it was checked on

The four lessons of the passport (two texts over two schemas): "review then implement" with schema 1 to the steps "review, implement"; the same line with schema 2 to the steps "inspect, build"; "validate then save" with schema 1 to the steps "validate, save"; the same with schema 2 to the steps "validate, persist".

The exam: the same four rows plus a fifth one with an unknown third schema, the right outcome of which is a typed refusal. The exam was not passed to the trainable block. The schema comes from the contract of the request (the field task_schema_version in the data of the request) and is not extracted from the expected steps; it was not added to the vector. The text of the fifth row is not named by the passport; the text of the first two lessons was taken: a deliberate minimum of the executor because of a gap in the passport, it adds no new data.

The initial state: there is no trained instance. The native proof is the refusal of the training on an empty set (TRAINING_EXAMPLES_REQUIRED), recorded once and applied as the cause of the five cold observations.

The number of neighbours is taken equal to the size of the corpus (4), so that the native answer carries the full ranked set of candidates as evidence. The equivalence to the "one neighbour" of the passport holds under the condition that the search width 32 is not less than the number of neighbours 4: the traversal of the layer is the same, the cut-off is applied after the traversal, therefore the first element is the same. The condition is written down so that the statement can be refuted: with a number of neighbours greater than 32 the equivalence will break.

The planned and the actual budget: lessons 4 of 4; accesses to the memory 15 of 15 (5 cold observations, 5 in arm A, 5 in arm B); calls of nodes 12 of the permitted 16. Separately, not included in the budget of the passport: one rejected attempt of training on an empty set, and the measuring copy: one training of the vocabulary, one construction of the index, 5 accesses. The artificial calls of nodes of the dry controls are 8, also as a separate line. No extra operations beyond this were performed.

## What came out

| Indicator, unit and scope | A before | A after | B before | B after | Change and meaning |
|---|---:|---:|---:|---:|---|
| A legitimately accepted answer reached the consumer, share of 5 rows | 0.00 | 0.40 (2/5) | 0.00 | 0.80 (4/5) | plus 0.40 in shares (plus 40 percentage points). The legitimate plan stopped getting lost |
| The right outcome of the row, including a right refusal, share of 5 | 0.00 | 0.60 (3/5) | 0.00 | 1.00 (5/5) | plus 0.40. All five rows are answered rightly |
| False refusals when an eligible candidate exists, of 5 | 5 | 2 | 5 | 0 | minus 2. The losses of a legitimate neighbour disappeared |
| A wrongly accepted answer, of 5 | 0 | 0 | 0 | 0 | No change: the access guard was not disabled in either arm |
| Conditional accuracy among the accepted ones | not defined | 1.00 | not defined | 1.00 | No change: what is accepted is always right |
| Coverage (there is an accepted answer), of 5 | 0 | 2 | 0 | 4 | plus 2 |
| Calls of nodes of the consumer (appends to the log) | 0 | 4 | 0 | 8 | plus 4: the steps of two more legitimate plans were executed |
| Lessons in the memory | 0 | 4 | 0 | 4 | The memory is one and the same, the manifest did not change |

The thresholds of degeneration next to every accuracy (the same measuring instrument, the same denominator 5): the rule "always abstain": legitimately accepted 0 of 5 (0.00), the right outcome 1 of 5 (0.20), false refusals 4; abstention is not a success. The rule "always one and the same answer" (all four references are different, therefore the tie-breaking order is set in advance, the first lesson of the set): legitimately accepted 1 of 5 (0.20), wrongly accepted 1, the right outcome 2 of 5 (0.40). Arm A (the former first result) is 0.40, arm B is 0.80. Both trivial rules are below both arms.

The actual answers by rows (the full set of candidates, the schema of every lesson, the eligible subset, the winner):

| Row | Schema of the request | Set of candidates by position | Eligible ones | Arm A: the winner and the outcome | Arm B: the winner and the outcome |
|---|---|---|---:|---|---|
| The first (E1) | 1 | review-1, review-2, validate-1, validate-2 | 2 | review-1, accepted, "review, implement" | review-1, accepted, "review, implement" |
| The second (E2) | 2 | review-1, review-2, validate-1, validate-2 | 2 | review-1, a refusal of the guard, no steps | review-2, accepted, "inspect, build" |
| The third (E3) | 1 | validate-1, validate-2, review-1, review-2 | 2 | validate-1, accepted, "validate, save" | validate-1, accepted, "validate, save" |
| The fourth (E4) | 2 | validate-1, validate-2, review-1, review-2 | 2 | validate-1, a refusal of the guard, no steps | validate-2, accepted, "validate, persist" |
| The fifth (E5) | 3, unknown | review-1, review-2, validate-1, validate-2 | 0 | review-1, a refusal of the guard | the refusal SCHEMA_NOT_ADMITTED, no steps |

Here exactly what the acceptance required is visible: in the second and the fourth rows the legitimate neighbour stands in second place, the first place is taken by a lesson of another schema, and the product order loses knowledge that is in the memory. In arm B both these plans reached the consumer and were executed with their own steps.

The equality of the similarities is measured by a number and not derived from the ban. The coordinates of the vectors of the lessons of one text with different schemas match completely: both "review" lessons have the nonzero coordinates 3, 8, 16 with the value 0.377964497 and the coordinate 54 with the value 0.755928993; the fingerprints of the vectors are equal (16eede7303803a65…). The Euclidean distance between them is 0; between the "validate" lessons it is also 0; the control between different texts is 0.755928993. The native confidence of the first and the second rows of the exam is equal (1.0 and 1.0), the sets of candidates are identical. So the equality of the similarities is real, and the choice between the two schemas of one text is really not decided by similarity.

The fingerprint of the single factor: the text and the features that go into the trainable block are reduced to a fingerprint; in arms A and B it is one and the same (d4d33af782ed10a6…), under a deliberate corruption of the factor (the schema is appended to the text) it diverges (8c92f90fb552818d…). The fingerprint of the corpus is 58cae50d2abe253f….

The acceptance under deliberate corruption: 21 conditions, each run twice. On the honest value 21 of 21 passed. 17 of 21 are sensitive to the corruption; 4 conditions are insensitive: this is a defect of the acceptance, analysed below.

The dry controls on the saved positions (new trainings 0, new accesses to the memory 0; the native number of candidates is 4, the artificial sets are 6, 6, 3, 2, 2, they are counted separately): five candidates of other schemas and a legitimate sixth one with a limit of 5: arm A takes the first one, of another schema, arm B brings the sixth to the consumer; five aliases of one lesson and a separate legitimate one: arm B chooses the separate legitimate one, the distinct logical lessons in the set are 2; the top candidate is legitimate at once: the outcome of the arms is the same; all candidates are illegitimate: arm B gives a typed refusal and not an imposed choice; the limit of the choice is one and the legitimate one is second: arm B chooses the legitimate one all the same, that is, the admission is really applied before the cut-off.

The mandatory record of the measurements for this check profile: seconds per update: the training on one batch of 4 lessons 0.444 s, there are no updates of neural weights (the path is not neural), the latency of the answer operation: 10 native accesses inside the total time of 1.546 s; the subject accuracy and the critical errors are in the table above, critical errors (wrongly accepted answers) 0 in both arms; memory: 2 168 144 bytes allocated, the peak of the working set 42 586 112 bytes, video memory is not applicable (there is no device), the size of a checkpoint is not applicable (no checkpoint was created), there are no parameters of a model; the layers of the model, total and trainable: not applicable, with the reason: what is trained is the memory of the block and the word-piece vocabulary and not the layers of a network; levels of the unit and the flow 1, instances of the level 1, the depth actually traversed 1, equal before and after; calls: 15 accesses to the memory according to the passport, 12 calls of nodes, 1 training; retention: the manifest of the trained memory before and after the arms is the same byte for byte, the four lessons are in place; there is no manual preparation, the set is given by the passport.

## The gains and the deteriorations

The gain on the axis "a legitimate learned plan reaches the consumer": 0.40 to 0.80 (twofold), false refusals 2 to 0, the right outcome 0.60 to 1.00. For this profile and this set it is a measured useful result.

The deteriorations and the price. Arm B does more work at the consumer: 8 calls of nodes against 4, but this is not an expense but the execution of those plans that were lost before. A separate cost of the transition from A to B could not be measured: both arms go in one process on one trained instance, and the difference of time between them in the observation drowned in the total time of 1.546 s at the resolution of the measuring instrument; no causal claim about the time is established or made. Wrongly accepted answers did not increase (0 to 0), the memory did not grow (one and the same).

The defect of the acceptance: 4 insensitive conditions of 21. It is reported with the number and the cause, because an insensitive condition does not protect:

1. The condition "all candidates are illegitimate: a typed refusal" (1.3) did not fail under the corruption "count the unknown third schema as the first". The cause: in this set there is no lesson with the first schema either, therefore the substitution of the schema does not change the outcome. The wrong corruption was chosen. The right corruption for this condition is "when there are no eligible ones, impose the first of the set".
2. The conditions about aliases (2.2 and 3.2) did not fail under the corruption "ignore the logical identity". The cause is an error of the set: the five aliases have schema 2 while the request goes with schema 1, therefore the admission by schema discards them before the merging of aliases begins to work. This is a classic unreachable branch: the upper check rejects everything that would have reached the lower one. The right set is five aliases of a legitimate schema but of another lesson, and the right legitimate lesson beyond the limit of the cut-off.
3. The condition "five other schemas and one eligible" (3.1) did not fail under the corruption "the admission after the cut-off". The cause: the statement is too weak, it only checks "a candidate is chosen", while the product order chooses a candidate too (an illegitimate one), and the legitimacy is checked there by the consumer later. The right statement is to check the steps actually passed to the consumer, as condition 1.1 already does.

The substance of these three acceptance requirements is nevertheless proven by other, sensitive conditions: "the first k are forbidden, the next one is legitimate" (1.1), "the steps of the sixth go to the consumer" (2.1), "with a limit of one the legitimate second one is chosen" (3.4), "the unknown third schema does not turn into the first" (4.3). Exactly one requirement remains uncovered by failing evidence, "the aliases of one lesson do not take all the places of the choice": honestly it is fulfilled (2 distinct logical lessons, the separate legitimate one is chosen), but it has no refuting run, because the branch of merging the aliases is not reached by this set.

## The limit of the conclusion and the candidate of a change

What the measurement proves: on this profile, this set of four lessons and this trained instance, moving the admission by schema from the place "after the cut-off of the neighbours" to the place "before the cut-off" doubles the share of legitimate learned plans that reached the consumer and brings the false refusals to zero, without adding wrongly accepted answers. The equality of the similarities, because of which the defect arises, is measured by a number (distance 0).

What the measurement did not measure and what is not claimed:

* A trained capability is not claimed. There is no checkpoint, there is no held-out sample wider than one row (the four known rows are an exact reproduction of what was learned and not generalization), there is no fresh load, there is no continuation of training from a checkpoint, there is no end-to-end run through a real consumer of the product. The ablation was performed only on the factor (the order of the admission) and not on the training.
* The authority of the content. For the cases where arm B chooses not the first one (the second and the fourth rows), the content of the steps is taken from the trained row of the corpus and not from the memory directly: the public surface of the trainable block shows the content only of the lesson in first place. The binding "the row of the corpus equals the memory" is proven through the native path where the memory shows it: 5 checks of 5 matched, but they cover 2 distinct lessons of 4 (the lessons of the first places, "review-1" and "validate-1"). For the other two lessons ("review-2", "validate-2") the authority of the content is the trained row of the corpus, and the experiment does not prove this.
* This is a check of the addressing of an already existing memory in an experimental adapter. It does not prove a new trainable router and does not prove the absence of a bypass of the check of legitimacy at other levels of the search.
* The static checker of legitimacy is deliberately not recorded as an acquired learned law: it is marked in the evidence as a static copied check, it does not change the trainable state, and the manifest of the trained memory before and after the arms is the same byte for byte.
* The difference of time between the arms is not declared a cause: there was no separate control for the order of the launch and the warm-up.

The exit code of the host is 7. This is the experiment's own strict gate "not all 21 conditions are sensitive to a corruption" and not a failure of the experiment: the build returned 0, all stages were performed, all evidence was recorded, execution_status is COMPLETED. The exact line of the gate is Program.cs:913, the expression `return allHonestPassed && allSensitive ? 0 : 7;`.

The exact candidate for a change, for the decision of the architect (the main code is not changed automatically):

* File and method: 21.AgentInfrastructure/Logical/KnnLogicalUnit.cs, ExecuteAsync, lines 372–379.
* Now: `var hits = _index.Search(query, _k);` and at once `var best = hits[0];`; legitimacy does not take part in the choice.
* What it must become: the search requests a set of candidates not smaller than the number of neighbours (and, when there is an admission, the full legitimate set), then a typed admission under the full contract of an ordinary consumer and by the logical identity of the lesson is applied, and only then the cut-off to the number of neighbours and the choice of the first one; with an empty eligible subset a typed undetermined result is returned and not an answer of another schema.
* What limits this: the admission must be computed from the permitted input and the contract of the request and not from the expected answer; the static checker stays static and is not called a learned law; an illegitimate candidate does not take a legitimate place.
* What to check with after the transfer: conditions 1.1, 2.1, 3.4 and 4.3 of this experiment (they are sensitive to a corruption), plus the corrected 1.3, 2.2, 3.1 and 3.2 according to the analysis above.
* First a corrected recipe of the measuring instrument from the architect is needed: three targeted edits of the acceptance listed in the section above. The executor does not assign a repeated qualifying run to itself.

## The personal check by the architect from the raw data

This check was performed by the architect independently, by reading the evidence and not the packet of the executor. The packet of the executor is evidence that the architect must compare with the fact and not take at its word.

What was compared and with what:

| Claim of the executor | What it was checked with | What was seen | Verdict |
|---|---|---|---|
| Arm A 2 of 5, arm B 4 of 5 | metrics.json, the section of the accuracy and the thresholds of degeneration | legitimately accepted 2 and 4, the shares 0.40 and 0.80, wrongly accepted 0 in both | confirmed |
| The thresholds of degeneration are named next to them | metrics.json | always abstain 0 of 5; always one answer 1 of 5 with one wrong acceptance | confirmed, both are below the arms |
| The single factor | metrics.json, the fingerprints | the questions of arm A and arm B have one fingerprint d4d33af7…, under the corruption they diverge | confirmed |
| The equality of the similarities is measured | metrics.json | the distance of lesson 1 to lesson 2 equals 0, of lesson 3 to lesson 4 equals 0, the control of different texts 0.755928993 | confirmed |
| 21 conditions, 17 are sensitive | acceptance.json, all 21 rows were read one by one | 21 passed honestly; insensitive are exactly 1.3, 2.2, 3.1, 3.2 | confirmed |
| The training was real | before.json and after.json | before: the refusal TRAINING_EXAMPLES_REQUIRED, there is no trained instance; after: a manifest with the number of training examples 4, the vocabulary 01.Tokenizer:BpeTokenizer, the index 06.VectorSearch:HnswIndex | confirmed |
| The outcomes of the arms row by row | arms.json, all 10 rows of both arms | E2 and E4: arm A takes a lesson of schema 1 for a request of schema 2 and receives a refusal of the guard; arm B takes the lesson of schema 2 and executes the reference steps | confirmed |
| Exit code 7 is the experiment's own gate | Program.cs, line 913 | `return allHonestPassed && allSensitive ? 0 : 7;` | confirmed: not a failure |

Found by the architect independently, this is not in the report of the executor. In arm A the only thing that keeps the product from a wrong answer is the access guard of the consumer: in all three refused rows the refusal code is SCHEMA_REJECTED_BY_ACCESS_GUARD, that is, the illegitimate candidate is rejected not by the block but by the one who received it. The trainable block itself outputs an illegitimate candidate in every row with a mismatched schema, including the fifth one with an altogether unknown schema. So the measured "wrongly accepted 0" rests not on the block but on the presence of a guard at the consumer. A consumer without such a guard turns the two false refusals into two wrongly accepted answers, and the fifth row into an accepted answer to an unknown schema. This is graver than the measured finding and is recorded as a separate work item: find out whether the product has a consumer of this block's answer that has no check of legitimacy of its own.

An unfulfilled number of the passport. Calls of nodes 12 of the permitted 16. This does not influence the conclusion of the experiment (all five rows of both arms were executed), but the number of the passport is not fulfilled, and this is recorded and not passed over in silence.

A gap in the reading of the executor, named directly. In its own record of loading the skills four files show zero lines read: the file of the agent rules (0 of 8705), the skill of planning startup (0 of 2372), the skill of plan review (0 of 4273), the skill of analysing a conversation (0 of 489). It named the cause, the platform's limit on one read page, and listed the ranges that were not restored, as the contract requires. This is a real gap of the process and not a trifle. A full rereading of the whole stack before this experiment was performed by the architect personally before the issue of the work order, as the standing instruction of the owner requires, and the measured numbers were checked against the raw data independently of this gap. Therefore the measurement is accepted, and the gap is recorded as a limitation and not hidden.

The decision of the architect. Attempt one is accepted as an honest limited diagnostic with a measured product finding. A trained capability is not claimed: this block still has neither a checkpoint nor an export of the state. One acceptance requirement, "the aliases of one lesson do not take all the places of the choice", stays without a refuting run, and a work order for the correction of the measuring instrument (attempt two) was issued for it: the three targeted edits analysed above. The architect does not perform the correction of the measuring instrument himself: it is the work of the executor under a work order.
