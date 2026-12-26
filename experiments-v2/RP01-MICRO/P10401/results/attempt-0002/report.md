# Experiment 104, attempt two: the correction of the measuring instrument; all 21 acceptance conditions became refutable

Domain (topic of the training): orchestration, the order of actions of a flow. The check profile: the sequence of actions of a unit and a flow (in the card: D08). The subcase: the strict admission before the selection of the best ones (in the card: P104.1).
Executor: Claude Opus 5, the maximum reasoning effort.
Checker: an independent check was not performed; the architect checked the result personally against the raw data, the section of the personal check is at the end of the file. The architect checked attempt one personally and published it with commit 6df186dfde5164f7a4e386f617b23bea219a41a7.

execution_status: COMPLETED.
learning_validity: VALID_FOR_NAMED_UNIT. The unit of training is the memory of the trainable block of nearest neighbours plus the word-piece vocabulary inside it. The raw "before": before.json: there is no trained instance, the training on an empty set refuses with the code TRAINING_EXAMPLES_REQUIRED. The raw "after": after.json: four lessons in the manifest, the saved sets of candidates and the actual answers.
hypothesis_status: SUPPORTED_FOR_NAMED_METRIC, in terms of the indicator "a legitimately accepted answer reached the consumer" on this profile and this set.
Sources: the passport in the published card of the admission of a law (snapshot c8f3908f372d2597c87a553f539eaed5d8748ba6); the raw evidence of attempt two: expectations.json, before.json, arms.json, after.json, vectors.json, dry-controls.json, acceptance.json, metrics.json, status.json, build.log, runtime-stdout.log, exit.json; the command: pwsh -NoProfile -File "C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P10401/Run-Experiment.ps1". Attempt one is kept in results/attempt-0001 and was not changed.
The identity of the sources: branch codex/dpo-implementation, the local head at the moment of the run 2004e81030c96aff71762b24585242048ed2ef9d. What was measured is the dirty bytes of the working tree, not the head: KnnLogicalUnit.cs sha256 3dfc1e9f40f0800e… (the head 63378d99f009a42d…), HnswIndex.cs sha256 695f60654f03bbcf… (the head e688a8ec72da5eef…). These files had been changed in the working tree before the beginning of the experiment; the experiment did not change them.

## What was changed

Attempt two changes ONLY the measuring instrument. The arms, the corpus, the four lessons, the exam and the single factor (the order in which the admission by schema is applied relative to the cut-off of the neighbours) were not changed. The training was performed anew and for real: one native block, one training, 15 accesses to the memory according to the passport.

Edit 1: the condition "all candidates are illegitimate: a typed refusal and not an imposed choice". The former corruption "count the unknown third schema as the first" did not change the outcome: in that set there is no lesson with the first schema either, therefore the substitution of the schema broke nothing. A targeted corruption is introduced, "when there are no eligible ones, impose the first of the set": the honest path must return a typed refusal, the corrupted one outputs an answer of another schema.

Edit 2: the conditions about aliases (two rows of the acceptance). The former set was unfit: the five aliases had schema 2 while the request went with schema 1, therefore the admission by schema discarded them BEFORE the merging of aliases began to work. This is an overlap of checks in which the lower branch is dead code. A new dry control is added, the former one is not rewritten: five aliases of a LEGITIMATE schema but of another lesson (the lesson "validate" with schema 1), and the right legitimate lesson ("review" with schema 1) as the sixth, beyond the limit of the cut-off 5. Now the branch is reachable. The statement checks the composition of the limited choice: the right legitimate lesson must reach it, and there must be not fewer than two distinct logical lessons in the choice.

Edit 3: the condition "five other schemas and one eligible". The former statement only checked "a candidate is chosen", while the product order chooses a candidate too, only an illegitimate one, and the legitimacy is checked there by the consumer later. Now the steps actually passed to the consumer are checked.

One field of the decision is added in the program of the host: the logical numbers of the lessons that actually reached the limited choice. Without it there is nothing to refute the requirement "the aliases do not take all the places" with.

## What it was checked on

The expectation was written down BEFORE the run, as the first file of the attempt (expectations.json), before the training and before any check: for each of the 21 conditions what is expected is "it passes on the honest value, it fails under the named corruption"; the pair "condition and corruption" is registered in advance; the expected number of sensitive ones is 21; the expected exit code on a success of the work order is 0.

The lessons, the exam, the initial state, the number of neighbours and the equivalence "the search width 32 is not less than the number of neighbours 4" are as in attempt one, without changes.

The budget: lessons 4 of 4; accesses to the memory 15 of 15 (5 cold, 5 arm A, 5 arm B); calls of nodes 12; trainings 1; rejected attempts of training 1. Separately, not included in the budget of the passport: the measuring copy: 1 training of the vocabulary, 1 construction of the index, 5 accesses; the artificial calls of nodes of the dry controls are 10. There are no extra operations.

The passport limit of 16 calls of nodes is unreachable on this set, and the cause was registered before the run: 16 equals 4 matched, times 2 steps, times 2 arms, and requires a right answer of arm A on all four known rows. The vectors of the lessons of one text are identical (distance 0), therefore the first neighbour of both rows of a pair is one and the same and is legitimate for exactly one of them: the maximum of arm A is 2 of 4, the reachable maximum in total is (2 plus 4), times 2, equals 12. Reaching 16 would mean the absence of the defect being measured, that is, a refutation of the hypothesis of the experiment.

## What came out

| Indicator of the acceptance | Attempt one | Attempt two | Change and meaning |
|---|---:|---:|---|
| Conditions in total | 21 | 21 | no change |
| Passed on the honest value | 21 | 21 | no change |
| Sensitive to the corruption (refutable) | 17 | 21 | plus 4: all insensitive ones are closed |
| Insensitive to the corruption | 4 | 0 | minus 4 |
| Requirements without a refuting run | 1 | 0 | minus 1: the requirement about aliases is closed |
| Matched the expectation written down before the run | was not registered | 21 of 21 | divergences 0 |
| The corruption matched the registered one | was not registered | 21 of 21 | there is no fitting of the statement to the result |
| Exit code of the host | 7 | 0 | the gate is passed |

The three corrected rows of the acceptance and their actual result: the condition "all are illegitimate" with the targeted corruption "impose the first one" passes honestly and fails under the corruption; the conditions about aliases on a reachable set with the corruption "ignore the logical identity" pass honestly, and both fail under the corruption; the condition "five other schemas and one eligible" with the strengthened statement about the steps actually passed and the corruption "the admission after the cut-off" passes honestly and fails under the corruption.

The substance of the experiment did not shift; this is a mandatory check that the edit of the measuring instrument did not become an edit of the result:

| Indicator, unit and area | Arm A | Arm B | Change |
|---|---:|---:|---|
| A legitimately accepted answer reached the consumer, of 5 | 2 (0.40) | 4 (0.80) | plus 0.40 |
| The right outcome of the row, including a right refusal, of 5 | 3 (0.60) | 5 (1.00) | plus 0.40 |
| False refusals when an eligible one exists, of 5 | 2 | 0 | minus 2 |
| A wrongly accepted answer, of 5 | 0 | 0 | no change |
| Coverage, of 5 | 2 | 4 | plus 2 |
| Calls of nodes of the consumer | 4 | 8 | plus 4 |

The thresholds of degeneration next to them (the same measuring instrument, the denominator 5): "always abstain": legitimately accepted 0 (0.00), the right outcome 1 (0.20), false refusals 4; "always one and the same answer": legitimately accepted 1 (0.20), wrongly accepted 1, the right outcome 2 (0.40). Both trivial rules are below both arms.

The equality of the similarities, measured by a number: the distance between the vectors of the lessons of one text with different schemas is 0 and 0; the control between different texts is 0.755928993225; the native confidence of the first and the second rows of the exam is 1.0 and 1.0; the sets of candidates are identical. The fingerprints of the single factor in arms A and B match, under a deliberate corruption of the factor they diverge. The binding of the content to the memory: 5 checks of 5 matched. The equivalence of the measuring copy of the features to the native path: the match of the ranked lists 5 of 5. The manifest of the trained memory before and after the arms is the same byte for byte, the four lessons are in place.

The dry controls on the saved positions (new trainings 0, new accesses to the memory 0; the native number of candidates is 4, the artificial sets are 6, 6, 3, 2, 2, 6, they are counted separately):

| Control | Arm A | Arm B | Eligible ones | Reached the limited choice | To the consumer |
|---|---|---|---:|---|---|
| Five of other schemas, the legitimate one is the sixth | the lesson "review" with schema 2 | the lesson "review" with schema 1 | 1 | "review" with schema 1 | review, implement |
| Aliases of another schema (the former one) | "review" with schema 2 | "review" with schema 1 | 1 | "review" with schema 1 | review, implement |
| The top one is legitimate at once | "review" with schema 1 | "review" with schema 1 | 1 | "review" with schema 1 | review, implement |
| All are illegitimate | "review" with schema 2 | the refusal SCHEMA_NOT_ADMITTED | 0 | — | — |
| The limit is one, the legitimate one is the second | "review" with schema 2 | "review" with schema 1 | 1 | "review" with schema 1 | review, implement |
| Aliases of a legitimate schema (the new one) | "validate" with schema 1 | "validate" with schema 1 | 2 | "validate" with schema 1 and "review" with schema 1 | validate, save |

The mandatory record of the measurements for this check profile: seconds per update: the training on one batch of 4 lessons 0.098 s, there are no updates of neural weights (the path is not neural), the latency of the answer operation: 10 native accesses inside the total time of 1.278 s; the subject accuracy and the critical errors are in the table above, critical errors 0 in both arms; memory: 2 432 888 bytes allocated, the peak of the working set 43 454 464 bytes, video memory is not applicable (there is no device), the size of a checkpoint is not applicable (no checkpoint was created), there are no parameters of a model; the layers of the model, total and trainable: not applicable, with the reason: what is trained is the memory of the block and the word-piece vocabulary; levels of the unit and the flow 1, instances 1, the depth traversed 1, equal before and after; calls: 15 accesses to the memory, 12 calls of nodes, 1 training; retention: the manifest of the memory before and after the arms is the same byte for byte; there is no manual preparation.

## The gains and the deteriorations

The gain on the axis of the reliability of the measuring instrument: refutable conditions 17 to 21, requirements without a refuting run 1 to 0. This is a success of reliability and not an improvement of the product: the product numbers stayed the same.

The gain on the product axis is confirmed again and without changes: 0.40 to 0.80 of the legitimately accepted ones, false refusals 2 to 0, the right outcome 0.60 to 1.00, wrongly accepted ones 0 to 0.

The deteriorations and the price. The artificial calls of nodes became 10 instead of 8, the price of the new dry control; they are counted as a separate axis and are not included in the budget of the passport. The time of the training differs between the attempts with the same inputs: 0.444 s in the first and 0.098 s in the second. The executor does not establish the cause: there was no separate control for the warm-up and the order of the launch. The same observation confirms why the difference of time between the arms was not declared a cause in either attempt.

Two honest findings that are not turned into a convenient result:

1. On the set of legitimate aliases the winner does NOT change either honestly or under the corruption: the selection keeps the order of the places, and the aliases stand above the right lesson, therefore the first eligible one stays the lesson "validate", and the consumer receives its steps. What changes is the composition of the limited choice: honestly two lessons reach the choice, under the corruption only one, its five places eat up the whole limit. This is exactly what the requirement "the aliases do not take all the places" means, therefore the statement is built on the composition of the choice and not on the winner. A set in which "the winner would change" would require, with a selection by the order of the places, putting the right lesson above the aliases; then there is no displacement at all and there is nothing to check. This is a limitation of the requirement and not of the measuring instrument.
2. The passport limit of 16 calls of nodes is unreachable on this set, the fact is 12. The cause was written down before the run and is repeated above: 16 is reachable only if arm A answers rightly on all four known rows, that is, if there is no defect being measured.

## The limit of the conclusion and the candidate of a change

What is proven: the three corrected rows of the acceptance are now refutable, and not one of the 21 conditions passes under its own corruption. All 21 matched the expectation written down before the run, and the corruption of each is the one that was registered in advance; so the statements were not fitted to the result obtained. The product result of attempt one is reproduced by the numbers without changes.

What is not proven and what is not claimed:

* A trained capability is not claimed. There is no checkpoint, there is no held-out sample wider than one row (the four known rows are an exact reproduction of what was learned and not generalization), there is no fresh load, there is no continuation of training, there is no end-to-end run through a real consumer of the product. The ablation was performed only on the factor and on the acceptance conditions, not on the training.
* The authority of the content. For the cases where arm B chooses not the first one (the second and the fourth rows of the exam), the content of the steps is taken from the trained row of the corpus and not from the memory directly: the public surface of the block shows the content only of the lesson in first place. The binding is proven through the native path where the memory shows it: 5 checks of 5, but they cover 2 distinct lessons of 4. For the two other lessons the authority of the content is the trained row of the corpus, and the experiment does not prove this.
* This is a check of the addressing of an already existing memory in an experimental adapter. It does not prove a new trainable router and does not prove the absence of a bypass of the check of legitimacy at other levels of the search.
* The static checker of legitimacy is not recorded as an acquired learned law: it is marked as a static copied check, it does not change the trainable state, the manifest of the memory before and after the arms is the same byte for byte.
* The requirement about aliases is checked on the composition of the limited choice and not on a change of the winner: see finding 1.

The exit code of the host is 0. This is the same strict gate that returned 7 in attempt one: it lets through only the state "all conditions passed honestly AND all are sensitive to the corruption".

The candidate for a change of the product code did not change in comparison with attempt one and stays a decision of the architect:

* File and method: 21.AgentInfrastructure/Logical/KnnLogicalUnit.cs, ExecuteAsync, lines 372–379.
* Now: `var hits = _index.Search(query, _k);` and then `var best = hits[0];`; legitimacy does not take part in the choice.
* What it must become: the search requests a set of candidates not smaller than the number of neighbours, then a typed admission under the full contract of an ordinary consumer and by the logical identity of the lesson is applied, and only then the cut-off to the number of neighbours and the choice of the first one; with an empty eligible subset a typed undetermined result is returned and not an answer of another schema.
* What limits this: the admission is computed from the permitted input and the contract of the request and not from the expected answer; the static checker stays static and is not called a learned law; an illegitimate candidate does not take a legitimate place; the aliases of one lesson do not take different places of the limited choice.
* What to check with after the transfer: all 21 conditions of this attempt; now each of them is refutable.

## The personal check by the architect from the raw data

This check was performed by the architect independently, by reading the evidence and the code of the host of the experiment and not the packet of the executor.

What was compared and with what:

| Claim of the executor | What it was checked with | What was seen | Verdict |
|---|---|---|---|
| All 21 conditions are sensitive, insensitive ones 0 | acceptance.json, all 21 rows were gone through | insensitive or not passed: 0 | confirmed |
| Requirements without a refuting run 0 | status.json and going through the conditions | `осталось_требований_без_опровергающего_прогона: 0` (requirements left without a refuting run) | confirmed |
| Exit code 0 | exit.json | exit code of the build 0, exit code of the launch 0 | confirmed |
| The expectation was written down BEFORE the run and not fitted | Program.cs, lines 247–254 and 860–891 | the file of the expectations is written by line 248, before the training and before any check; the number is taken from a preregistered array of pairs "condition and corruption"; the comparison on line 875 is computed by the unchangeable rule "passed honestly AND did not pass under the corruption" | confirmed: a fitting after the fact is impossible |
| Edit 2 uses aliases of a LEGITIMATE schema | dry-controls.json, the new control | five candidates of one lesson "validate" with schema 1 for a request of schema 1; eligible ones 2; the limited choice was reached by "validate" with schema 1 and "review" with schema 1 | confirmed: the branch is reachable |
| The product numbers did not shift | metrics.json | arm A 2 of 5 (0.40), arm B 4 of 5 (0.80), wrongly accepted ones 0 in both, the thresholds of degeneration 0.00 and 0.20 | confirmed: matched attempt one |
| The training is real | before.json and after.json | before: the refusal TRAINING_EXAMPLES_REQUIRED; after: four lessons in the manifest, the vocabulary and the index are named | confirmed |
| Attempt one is not touched | the sha256 of every file against the published commit 6df186dfde5 | 13 files, divergences 0 | confirmed |
| The passport limit of 16 is unreachable | an independent recomputation by the architect | arm A accepts 2 rows of 2 steps each, equals 4; arm B 4 rows of 2 steps each, equals 8; in total 12. Sixteen requires that arm A accept all 4, that is, that there be no defect | confirmed, and this is a defect of the card |

The architect checked the reasoning of the executor about the aliases separately and accepted it. The selection keeps the order of the places; the aliases stand above the right lesson, therefore the first eligible one stays the alias lesson both honestly and under the corruption. A set in which the winner would change would require putting the right lesson above the aliases, but then there is no displacement at all and there is nothing to check. So the statement about the composition of the limited choice is not a weakening of the requirement but its literal wording. The limit is still written down: the requirement is proven at the level of "what reached the limited choice" and not at the level of "what the consumer received".

A defect of the card discovered by this attempt. The passport requires 16 calls of nodes, but this number is reachable only in the absence of exactly the defect that the experiment proves. That is, the passport asks for a number that presupposes a refutation of its own hypothesis. Under the work order the card was not changed and must not be changed by the executor; the defect is recorded as a work item in the register of required changes.

A change of the host of the experiment, checked by the hash and not by the size. The main program of the experiment grew from 81 797 to 95 336 bytes: these are the edits of the measuring instrument. The launch script is changed in exactly one line: the directory of the results `results/attempt-0001` is replaced by `results/attempt-0002`; the length of the line is the same, therefore the size of the file matches to the byte (5 838), and a check by the size wrongly showed "did not change". The project file did not change. The exact host with which attempt one was obtained is kept in the history by commit 6df186dfde5164f7a4e386f617b23bea219a41a7; attempt one is reproducible from it, and its own fingerprints are recorded in its report.

The decision of the architect: attempt two is ACCEPTED. The measuring instrument is completely refutable, the product finding is reproduced without changes, the expectations are preregistered and reconciled, attempt one is whole. A trained capability is still not claimed.
