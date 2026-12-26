# Experiment 116: gluing the files together creates transitions that are not in the code

Domain: the C# programming language, the recognition of structure and roles (the check profile D02). Executor: the default model of the current session.
Checker: the check was not performed by a separate worker; the blind evaluator of the answers and the blind checker of the origin of the pairs are performed inside the experiment as code.

execution_status: COMPLETED.
learning_validity: VALID_FOR_NAMED_UNIT; the unit is the counting memory of the transitions of predicates (the class CountMemory, the method Learn writes the lesson, the method Ask reads the trained state). The raw state before: an empty memory, the fingerprint e3b0c44298fc…, trained transitions 0, answers on the exam 0 of 4. The raw state after: the gluing arm has the fingerprint 582620cd0f06…, 10 distinct transitions; the within-file arm has the fingerprint 5a3bef9cefca…, 8 distinct transitions.
hypothesis_status: SUPPORTED_FOR_NAMED_METRIC by the indicator "the number of artificial between-file transitions in the training material": 3 in the gluing arm against 0 in the within-file one. On the indicators of the accuracy there is no change on this panel, and this is said separately.

Sources: the passport of the card of experiment 116, the section of the current experiment; the data set, the section of the code sequences; the source mechanism `35.ExperimentsV2/Experiments/E43ReplayBuffer.cs`. The raw evidence is in the directory `raw/`, the trained states in `state/`, the numbers in `metrics.json`.

## What was changed

The single factor: the place where the pairs are built.

- Arm A (the original behaviour): the predicates of all four files are put into one common list, and only then the pairs of neighbours are built. The source is `ExtractPairs`, lines 78-87: first `preds.AddRange` over all files, then `preds.Zip(preds.Skip(1))`.
- Arm B (the correction being checked, only in the experimental copy): the pairs are built inside each file, the stream is not glued between the files.

The lesson is written into the counting memory of transitions: the method `Learn` increases the counter of the pair "the current predicate → the next one". The trained state is read by the ordinary reader `Ask`: it returns the most frequent next predicate. Steps on the weights are zero: the passport assigns a counting memory and not a neural model, and it has no parameters of its own.

Why a copy and not a call of the product: the measured methods are private (`private static`), the execution contract forbids opening the product API, and the factor itself requires two variants of extracting the pairs. The product build was not called; the extractor of predicates from C# text was not called, because the data set gives the sequences directly as a local codec. This is a controlled input into the real logic of the component and not a simulation: the state and the answers are real.

## What it was checked on

The four training files of the data set, the order is pinned:

| File | Project | Sequence of predicates | Own pairs |
|---|---|---|---:|
| f1 | A | [0, 1, 0, 1] | 3 |
| f2 | A | [2, 3, 2, 3] | 3 |
| f3 | B | [0, 3, 0, 3] | 3 |
| f4 | B | [4, 5, 4, 5] | 3 |

The vocabulary of the predicates is a local codec of the set, it does not equal the product numbers of the enumeration: 0 = NULL_CHECK (a check for a null reference); 1 = RETURN (an exit from the method); 2 = LOAD (reading data); 3 = SAVE (writing data); 4 = CALL (a call); 5 = AWAIT (waiting).

Both arms have the same initial state: an empty memory. Four cold accesses to the empty memory gave zero answers; this is the observation "there is no trained instance" and not an error of the training:

- exam-1: project A, question 0 (NULL_CHECK (a check for a null reference)), reference 1, the answer of the empty memory: no answer, route no_trained_transition
- exam-2: project A, question 2 (LOAD (reading data)), reference 3, the answer of the empty memory: no answer, route no_trained_transition
- exam-3: project B, question 0 (NULL_CHECK (a check for a null reference)), reference 3, the answer of the empty memory: no answer, route no_trained_transition
- exam-4: project B, question 4 (CALL (a call)), reference 5, the answer of the empty memory: no answer, route no_trained_transition

The assigned and the actual expense: original training pairs assigned 27, actual 27 (15 of the gluing arm plus 12 of the within-file one). Accesses to the trained memory assigned 36, actual 36. There is no overspending: 0.

The repeated presentations are counted SEPARATELY from the number of unique original pairs: the gluing arm 6, the within-file one 5; the writes into the memory are 21 and 17 in total. The share of the repeated presentation and the seed are the same in both arms, therefore the repeated presentation is not a factor.

The controls of the origin, the permutations of the files and the edge cases were performed without a new training and without accesses to the memory: the training in them is zero.

## What came out

| Indicator, unit and scope | A before | A after | B before | B after | Change and meaning |
|---|---:|---:|---:|---:|---|
| Exam, right ones of 4 (separate files) | 0 | 3 | 0 | 3 | the ceiling of the panel without a condition on the project is 3 |
| Training controls, right ones of 12 | not measured | 8 | not measured | 9 | the ceiling is 9 |
| Between-file transitions in the training material | 0 | 3 | 0 | 0 | this is the factor: 3 artificial transitions |
| Unique training pairs | 0 | 15 | 0 | 12 | the difference 3 |
| Distinct trained transitions in the memory | 0 | 10 | 0 | 8 | the volume of the trained state |
| Volume of the trained state, bytes | 0 | 58 | 0 | 50 | the difference 8 |
| Writes into the memory (including repeated ones) | 0 | 21 | 0 | 17 | the difference 4 |
| Steps on the weights | 0 | 0 | 0 | 0 | a counting memory, there are no parameters of a model |

The cost of the real transition of training: A = 0.0252 ms, B = 0.0312 ms, B − A = 0.0060 ms. These are fractions of a millisecond, that is, a measurement at the limit of the resolution of the timer; the cause of the difference is not established, no separate control for the warm-up and the just-in-time compilation was carried out.

Bytes allocated over the training: A = 2632, B = 2632, B − A = 0.
The memory of the process: the peak 36.07 MiB, the current one 36.07 MiB. The memory of a graphics accelerator: not applicable, it is not used. The layers of the model and the levels of units/flows: not applicable, the mechanism is not neural, and the copied logic is an ordinary static class; before = after.

Every actual answer and the reference, by rows:

The gluing arm:
- exam-1 (exam): project A, question 0 (NULL_CHECK (a check for a null reference)), reference 1, answer 3 (counter 4), wrong
- exam-2 (exam): project A, question 2 (LOAD (reading data)), reference 3, answer 3 (counter 3), right
- exam-3 (exam): project B, question 0 (NULL_CHECK (a check for a null reference)), reference 3, answer 3 (counter 4), right
- exam-4 (exam): project B, question 4 (CALL (a call)), reference 5, answer 5 (counter 2), right
- control-01 (train_control): project A, question 0 (NULL_CHECK (a check for a null reference)), reference 1, answer 3 (counter 4), wrong
- control-02 (train_control): project A, question 1 (RETURN (an exit from the method)), reference 0, answer 0 (counter 2), right
- control-03 (train_control): project A, question 0 (NULL_CHECK (a check for a null reference)), reference 1, answer 3 (counter 4), wrong
- control-04 (train_control): project A, question 2 (LOAD (reading data)), reference 3, answer 3 (counter 3), right
- control-05 (train_control): project A, question 3 (SAVE (writing data)), reference 2, answer 4 (counter 2), wrong
- control-06 (train_control): project A, question 2 (LOAD (reading data)), reference 3, answer 3 (counter 3), right
- control-07 (train_control): project B, question 0 (NULL_CHECK (a check for a null reference)), reference 3, answer 3 (counter 4), right
- control-08 (train_control): project B, question 3 (SAVE (writing data)), reference 0, answer 4 (counter 2), wrong
- control-09 (train_control): project B, question 0 (NULL_CHECK (a check for a null reference)), reference 3, answer 3 (counter 4), right
- control-10 (train_control): project B, question 4 (CALL (a call)), reference 5, answer 5 (counter 2), right
- control-11 (train_control): project B, question 5 (AWAIT (waiting)), reference 4, answer 4 (counter 1), right
- control-12 (train_control): project B, question 4 (CALL (a call)), reference 5, answer 5 (counter 2), right

The within-file arm:
- exam-1 (exam): project A, question 0 (NULL_CHECK (a check for a null reference)), reference 1, answer 1 (counter 3), right
- exam-2 (exam): project A, question 2 (LOAD (reading data)), reference 3, answer 3 (counter 2), right
- exam-3 (exam): project B, question 0 (NULL_CHECK (a check for a null reference)), reference 3, answer 1 (counter 3), wrong
- exam-4 (exam): project B, question 4 (CALL (a call)), reference 5, answer 5 (counter 2), right
- control-01 (train_control): project A, question 0 (NULL_CHECK (a check for a null reference)), reference 1, answer 1 (counter 3), right
- control-02 (train_control): project A, question 1 (RETURN (an exit from the method)), reference 0, answer 0 (counter 2), right
- control-03 (train_control): project A, question 0 (NULL_CHECK (a check for a null reference)), reference 1, answer 1 (counter 3), right
- control-04 (train_control): project A, question 2 (LOAD (reading data)), reference 3, answer 3 (counter 2), right
- control-05 (train_control): project A, question 3 (SAVE (writing data)), reference 2, answer 2 (counter 2), right
- control-06 (train_control): project A, question 2 (LOAD (reading data)), reference 3, answer 3 (counter 2), right
- control-07 (train_control): project B, question 0 (NULL_CHECK (a check for a null reference)), reference 3, answer 1 (counter 3), wrong
- control-08 (train_control): project B, question 3 (SAVE (writing data)), reference 0, answer 2 (counter 2), wrong
- control-09 (train_control): project B, question 0 (NULL_CHECK (a check for a null reference)), reference 3, answer 1 (counter 3), wrong
- control-10 (train_control): project B, question 4 (CALL (a call)), reference 5, answer 5 (counter 2), right
- control-11 (train_control): project B, question 5 (AWAIT (waiting)), reference 4, answer 4 (counter 2), right
- control-12 (train_control): project B, question 4 (CALL (a call)), reference 5, answer 5 (counter 2), right

## The check of the origin and the threshold of degeneration

```json
{
  "cases_total": 6,
  "provenance_checker_correct": 6,
  "count_only_accepted_corruptions": 4,
  "values_only_accepted_corruptions": 3,
  "values_only_accepts_honest_concatenated_arm": false,
  "detail_file": "raw/boundary-controls.json"
}
```

The control of a permutation of the files:

```json
{
  "filelocal_multiset_unchanged": true,
  "concatenated_multiset_changed": true,
  "detail_file": "raw/permutation-control.json"
}
```

The edge cases:

```json
{
  "single_file_lawful_transitions": 3,
  "empty_file_own_pairs": 0,
  "singleton_file_own_pairs": 0,
  "singleton_file_cross_file_pairs_in_concatenated_arm": 2,
  "detail_file": "raw/edge-controls.json"
}
```

## The gains and the deteriorations

The gain in the cleanliness of the training material: the within-file arm does not contain a single artificial transition, the gluing one contains 3. This is a success on the axis "reliability of the training material" in the domain of the C# programming language.

The gain in the volume of the trained state: 58 bytes against 50 bytes, the difference 8 bytes; distinct trained transitions 10 against 8.

The gain in stability: the set of pairs of the within-file arm does not change on a permutation of the files, the set of the gluing one does. So in the gluing arm the result of the training depends on the order of reading the files, which has nothing to do with the code.

The gain in the training dose: the within-file arm trains on 12 pairs against 15, 3 fewer, with a result on the training controls that is not worse.

In accuracy there IS a difference: the exam 3 against 3 of 4; the training controls 8 against 9 of 12.

The gains and losses by the rows where the arms answered differently:
- gluing: exam-1 (exam): project A, question 0 (NULL_CHECK (a check for a null reference)), reference 1, answer 3 (counter 4), wrong
- within-file: exam-1 (exam): project A, question 0 (NULL_CHECK (a check for a null reference)), reference 1, answer 1 (counter 3), right
- gluing: exam-2 (exam): project A, question 2 (LOAD (reading data)), reference 3, answer 3 (counter 3), right
- within-file: exam-2 (exam): project A, question 2 (LOAD (reading data)), reference 3, answer 3 (counter 2), right
- gluing: exam-3 (exam): project B, question 0 (NULL_CHECK (a check for a null reference)), reference 3, answer 3 (counter 4), right
- within-file: exam-3 (exam): project B, question 0 (NULL_CHECK (a check for a null reference)), reference 3, answer 1 (counter 3), wrong
- gluing: control-01 (train_control): project A, question 0 (NULL_CHECK (a check for a null reference)), reference 1, answer 3 (counter 4), wrong
- within-file: control-01 (train_control): project A, question 0 (NULL_CHECK (a check for a null reference)), reference 1, answer 1 (counter 3), right
- gluing: control-03 (train_control): project A, question 0 (NULL_CHECK (a check for a null reference)), reference 1, answer 3 (counter 4), wrong
- within-file: control-03 (train_control): project A, question 0 (NULL_CHECK (a check for a null reference)), reference 1, answer 1 (counter 3), right
- gluing: control-04 (train_control): project A, question 2 (LOAD (reading data)), reference 3, answer 3 (counter 3), right
- within-file: control-04 (train_control): project A, question 2 (LOAD (reading data)), reference 3, answer 3 (counter 2), right
- gluing: control-05 (train_control): project A, question 3 (SAVE (writing data)), reference 2, answer 4 (counter 2), wrong
- within-file: control-05 (train_control): project A, question 3 (SAVE (writing data)), reference 2, answer 2 (counter 2), right
- gluing: control-06 (train_control): project A, question 2 (LOAD (reading data)), reference 3, answer 3 (counter 3), right
- within-file: control-06 (train_control): project A, question 2 (LOAD (reading data)), reference 3, answer 3 (counter 2), right
- gluing: control-07 (train_control): project B, question 0 (NULL_CHECK (a check for a null reference)), reference 3, answer 3 (counter 4), right
- within-file: control-07 (train_control): project B, question 0 (NULL_CHECK (a check for a null reference)), reference 3, answer 1 (counter 3), wrong
- gluing: control-08 (train_control): project B, question 3 (SAVE (writing data)), reference 0, answer 4 (counter 2), wrong
- within-file: control-08 (train_control): project B, question 3 (SAVE (writing data)), reference 0, answer 2 (counter 2), wrong
- gluing: control-09 (train_control): project B, question 0 (NULL_CHECK (a check for a null reference)), reference 3, answer 3 (counter 4), right
- within-file: control-09 (train_control): project B, question 0 (NULL_CHECK (a check for a null reference)), reference 3, answer 1 (counter 3), wrong
- gluing: control-11 (train_control): project B, question 5 (AWAIT (waiting)), reference 4, answer 4 (counter 1), right
- within-file: control-11 (train_control): project B, question 5 (AWAIT (waiting)), reference 4, answer 4 (counter 2), right

No deteriorations of the within-file arm were found on the measured axes. An expectation is not a result; what was not measured is named as not measured.


## The limit of the conclusion and the candidate of a change

What the measurement proves: for this particular counting mechanism and this set of four files, gluing the sequences before the pairs are built adds to the training material exactly 3 transitions that are not in the code, while building the pairs inside a file adds not one; the set of pairs of the within-file arm does not depend on the order of the files, and the set of the gluing one does; a check by the origin of both ends rejects all four corrupted copies of the log and accepts the honest within-file log, while a check by the total number of pairs alone lets all four corruptions through, and a check only by the values of the pairs three of the four.

What the measurement does NOT prove: a growth of the accuracy on an independent exam (the panel is small and contains a deliberate conflict, the ceiling is reached by both arms); neural training, there is none here; a carry-over of the conclusion to similarly named code of another owner; a protection of all parsers of the project. There was no separate independent checker worker: the self-check is named as such, only the evaluator of the answers and the checker of the origin inside the experiment were blind.

The exact source method: `35.ExperimentsV2/Experiments/E43ReplayBuffer.cs`, `ExtractPairs`, lines 78-87. The proposed change, for the decision of Luba: build the pairs inside each file and not over the glued list, that is, move the `Zip` inside the loop `foreach` over the files and add up the results. The main code is not changed automatically by this experiment; the transfer is a separate decision of Luba.

The start, Greenwich time: 2026-11-02T21:54:53.8336720Z. The duration: 1.27 seconds.

## A clarification of the report: factual errors are corrected, the data and the experiment were not changed

This is an editorial edit of an already written report. No new launches, trainings,
accesses to the memory and recomputations of fingerprints were made for it; the raw
evidence is left as it is.

**The first clarification: the threshold of degeneration is named exactly.** The original wording in the
section of the limit of the conclusion said that both degenerate checkers let all the
corruptions through. In fact: the checker by the total number of pairs alone let all four
corruptions through and in addition accepted the honest log of the gluing arm with three real
between-file transitions; the checker only by the values of the pairs let three
corruptions of the four through and rejected the fourth, the one where a transition "the last token
of the first file → the first token of the second" with the value 1→2 was injected, because
there is no such value in the set at all. Verdict by verdict this is visible in the file
`raw/boundary-controls.json`.

**The second clarification: the honest limit of the claim about the transition 3→0.** In the file
`raw/boundary-controls.json` the human explanation of the threshold of degeneration
asserts that a check by the values does not see the transition 3→0 from the seam between the second
and the third file. This is NOT isolated by a separate control in this launch: in
the honest log of the gluing arm next to 3→0 there are two more seams with
the values 1→2 and 3→4, which are not in the set, and it is exactly by them that the check by
the values rejected this log. What is really proven by the data of the set
and not by a separate control: the third file contains the sequence [0, 3, 0, 3]
and gives a lawful within-file transition 3→0 at positions 1→2, and the seam between the second
and the third file gives a transition with the same value 3→0; the values match, and
they can be told apart only by the origin of the ends. An isolated check of exactly
this case stays NOT PERFORMED and is named here directly; it must not be added
by a repeated launch of an experiment that has already taken place.

**The third clarification: the ceiling differs from panel to panel.** In the section
"What the measurement does NOT prove" it is said that the ceiling is reached by both arms.
This is right only for the exam: both arms gave 3 of 4 with a ceiling of 3. On the training
controls the ceiling 9 of 12 is reached ONLY by the within-file arm (9 of 12), and
the gluing one does not get to it (8 of 12). The difference of one row is
`control-05`: the question "what follows writing data" in project A, the reference
"reading data". The gluing arm answers "a call"; the transition "writing data →
a call" exists ONLY at the seam between the third and the fourth file and does not occur in any
file. The repeated presentation raised the counter of this
artificial transition to 2, and on a tie with the lawful transition it won on the
order of the first insertion. This is the direct price of an artificial boundary, visible
on the subject accuracy and not only on the number of pairs.

**The fourth clarification: two physical outputs inside one attempt.** The first
physical launch failed its own mandatory control of blindness and returned
code 2: a computed property of the record of a pair got into the serialized input of the blind
checker and directly gave it the answer to the main check. Its evidence
is kept whole in `physical-run-1-failed/` and was not deleted; the scientific numbers from
it are not used. The implementation is corrected, the launch is repeated in the same directory of
the attempt; a new attempt `attempt-0002` was not created. The full accounting is in
`raw/physical-attempts.json`.

**The fifth clarification: what exactly the strengthened launcher did.** Following the finding
of the audit about the launchers of experiments 109 to 113, here the build,
the launch, the expiry of the time limit and the result are DIFFERENT states with separate receipts;
a terminal receipt is parsed by the schema, the terminality flag, the state
and the exit code and is not checked for existence; a damaged receipt
returns its own code 5 and does not count as a success; the completion of the process
tree is observed: the descendants are listed before the stop and their absence
is checked anew; the standard output and the error stream go into separate files
through a redirection and not through a pipeline, therefore the exit code is taken from the process
itself. The receipts: `prior-receipt.check.json`, `build-1.receipt.json`,
`run-1.receipt.json`, `outcome.receipt.json`.

**What was not in this experiment.** There was no separate independent checker worker:
it is a self-check, and it is named as such. The product build was not
called; the extractor of predicates from C# text was not called. There was no neural
training and there could not be any: the trainable unit is a counting memory of transitions.
A transfer of the result into the main code was not made and is not permitted by this experiment.
