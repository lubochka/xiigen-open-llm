# The experiment "the label of the protection from a null reference" (card NG01, number 35) is performed: the correction taught the model to see the needed protection: there were 3 right answers of 4, there are now 4 of 4, and the target case is solved for the first time

## What this was

The model suggests to the programmer the next action in a file: add a check for a null reference, add a loop, take code out into a method and so on. The teacher (the labeller) looks at the text and puts the right answer; the student learns from these pairs and then answers itself.

The mistake is in the teacher: it considered that **any** comparison with a pattern inside a condition already protects from a null reference. An example: `if (n is > 0) return x.Length;`: here the number `n` is checked, while what is dereferenced is the string `x`, which can be null. The teacher saw "there is a comparison with a pattern" and took away the needed hint "add a check for null".

- **Arm A, as it is now:** any comparison with a pattern inside a condition is considered a protection.
- **Arm B, the correction:** only a direct comparison with a pattern on a parameter written as an integer (`int`) is excluded. Everything else, a check for a null value, a comparison of a type, a nullable integer, remains a protection, as it was.

One factor. The features (30 of them), the number of neighbours in the vote (3), the distance, the priorities of the labels, the order and the training data themselves are identical; the vectors of the queries of both arms matched bit for bit.

## What I prepared myself

The preparation of the host is entirely my work. I created the project, copied the pinned source into two arms, brought the copy to the point where it builds and started it. Two places required my decision, and neither changes the meaning of the experiment:

1. **There is no PowerShell 7 on the machine**: the same preparation script is performed by Windows PowerShell.
2. **The check of the type of the parameter is written differently.** The call `IsKind` for a token requires a namespace that the pinned file does not import, therefore the same condition is written as a comparison of the code of the kind of the token with `int`. Exactly the same is checked.

The factor, the training and the examination data, the number of neighbours, the features, the budget and the measurements are without changes. Recorded in `preparation-notes.json`.

## The result

| Reading | Arm A | Arm B |
|---|---|---|
| Quality: right answers of 4 after the training | 3 | **4** |
| The target case (a protection from a null reference is needed) | **wrong** (ADD_METHOD) | **right** (ADD_NULL_CHECK) |
| Old positive control: a check for a null value | right | right |
| Old positive control: a comparison of a type | right | right |
| Negative control: a nullable integer, there must be no false hint | there is no false one | there is no false one |
| Correctness of the training labels | 9 of 12 (rows T01–T03 are wrong) | **12 of 12** |
| The number of model updates (trainings) | 1 | 1 |
| Rows in the memory before → after | 0 → 12 | 0 → 12 |
| Answers before the training | blocked by the guard (the memory < 4 rows) | blocked by the guard |
| Price: memory allocated in the training section, bytes | 221 720 | **220 296 (−1 424)** |
| Price: time, ms | 52.6 | 29.6 |
| The price: processor time, ms | 15.625 | 31.25 |

## The gain and the deteriorations next to it

**The gain:** the corrected teacher stopped making mistakes on three training rows of the family "an unrelated integer" (9 of 12 → 12 of 12), and the student for the first time gave the right answer on the target query (0 of 1 → 1 of 1) without outputting a single false hint on the three control cases. As a side effect 1 424 bytes less are allocated (−0.6%).

**The deteriorations side by side:** not one measured. The processor time grew from 15.625 to 31.25 ms: these are exactly one and two steps of the counter, that is, the limit of the resolution of the meter and not a slowing down. The working time 52.6 → 29.6 ms is an observation of one cold process per arm, I do not establish causality. The peak memory, the retained heap, the video memory and the end-to-end quality of a large scenario were not measured.

## The three statuses separately

**The execution is performed.** One build, two arms with one process each, one training in each. The budget matched the card: 16 constructions of features, 12 labels, 1 training, 4 predictions after the training and 4 queries blocked by the guard before the training per arm; generations, warm-ups and repetitions zero.

**The validity of the training: the measurement is valid.** The memory was really filled: 0 → 12 rows in both arms. Before the training the guard honestly blocked all four queries (fewer than four rows in the memory), after the training four real predictions were performed in each. The answers are taken from the learned memory and not from a counter.

**The hypothesis is confirmed on the named metric.** A numeric comparison with a pattern really did hide a training need for a protection; a narrow filter removed the mistake and did not break a single control.

## What is written to the disk

The directory of the results: `C:\Projects\llm_mvp_core\experiments-v2\RP01-MICRO\NG01\r\attempt-0001`. In it: the raw data of both arms with all the vectors, labels and answers before/after, the journal of events, the status, the logs of the build and of the starts, the claims for the training, the report of the card and the candidate.

In the root of the experiment: four literal files of the card, the prepared copies A and B of the source, the passport of the origin of the source and a note about the preparation.

The launch was mine, by one command, without a queue and waiting: the build about 6 seconds, arm A 2.2 seconds, arm B 0.8 seconds. There are no temporary files outside the directory of the experiment.

## What the experiment did not prove

This is not a full analyzer of null references. Not solved are: the binding to a particular receiver, the overlapping of checks, local functions that are called, composite and parenthesised patterns, the alias `System.Int32` and other types.

This is a memorising within the same four structural families and not a generalisation to new families; "add a loop" and "take out a method" are not mastered: there were no such cases in the set.

The answer "add a method" on the controls is the current policy of the residual category and not a proof that it is useful to add a method. The full end-to-end path of the product was not started.

## About Git

I did not commit and did not merge. The branch is the previous one, `codex/dpo-implementation`. The host and the results lie untracked. The product code did not change: the source was read only from the pinned state.

I wrote out a candidate: `candidate.md` and one record in the summary list of changes: a corrected label with a right target answer and preserved controls deserves this.

## What is next

According to the card's route, the next experiment is "the count of the actually performed merges when learning to split into parts" (number 36 in the index). It waits for your word.
