# The experiment "the count of the actually performed merges when learning to split into parts" (card BR01, number 36) is performed: another aim of the choice really changes the first learned merge: the lambda rows became shorter by a quarter, the comment row longer by 4 tokens

## What this was

The tokenizer learns to split a text into parts. It looks at which pair of neighbouring characters occurs most often and joins it into one new part. The budget of such joins is limited, so the first join decides what exactly will be compressed well.

The cause at the level of the code: the counter of pairs and the executor of replacements count differently. The counter takes every neighbouring position into account, and the executor replaces from left to right with a step of two. For a row of seven slashes the pair "slash-slash" stands at six neighbouring positions, but it can be replaced only three times. For the pair "equals-greater" there are no such overlaps: four occurrences are four replacements.

- **Arm A, as it is now:** all neighbouring positions are counted. Six is more than four, so the training chooses `//`.
- **Arm B, the correction:** for a pair of two identical characters as many occurrences are credited as replacements are really executable. Three is less than four, so the training chooses `=>`.

One factor. The split into words, the encoding, the order of the rows, the training text, the target size of the vocabulary, the rule of resolving ties, the executor of replacements, the saving and the loading are the same. The match of the inputs is checked by hashes before the comparison.

## The divergences worth knowing

There are no divergences between the card and the measurement: the prediction of the card derived from the code before the launch matched the actual result on all six rows. The prediction was not carried over into the columns of the measurements.

## The result

| Reading | Arm A | Arm B |
|---|---|---|
| What is learned (one merge) | `//` (codes 47,47 → 256) | `=>` (codes 61,62 → 256) |
| The subject group "lambda", three rows: tokens before → after | 12 → 12 | 12 → **9** |
| The subject group "comment", one row: tokens before → after | 9 → **5** | 9 → 9 |
| The negative control "a neutral row": there must be no false compression | 3 → 3, no false one | 3 → 3, no false one |
| The whole examination panel, five rows: tokens before → after | 24 → **20** | 24 → 21 |
| The training text: tokens before → after | 27 → 24 | 27 → **23** |
| The text is restored exactly | yes, all five rows | yes, all five rows |
| The untrained control tokenizer changed | no | no |
| The number of model updates (trainings) | 1 | 1 |
| The vocabulary before → after | 256 → 257 | 256 → 257 |
| The price: memory allocated in training, bytes | 26 176 | 26 176 |
| The price: the time of training, ms | 5.479 | 4.436 |
| The price: processor time, ms | 15.625 | 15.625 |
| The price: garbage collections, three generations | 0 / 0 / 0 | 0 / 0 / 0 |

## The gain and the deteriorations next to it

**The gain:** the corrected count spent the only available join on `=>`, and three rows with lambda became shorter by 3 tokens of 12, by a quarter. The training text was compressed better by 1 token (23 against 24). The text is restored exactly, the neutral row did not suffer.

**The deteriorations next to it:** the comment row of nine slashes was not compressed at all in arm B (9 tokens against 5 in arm A, worse by 4), and the whole panel of five rows turned out worse by 1 token (21 against 20). This is not a side effect but the direct price of the choice: the budget of one join is spent on another pair.

**The resource numbers are an observation of one launch and not a stable effect.** The memory allocated in training matched to a byte (26 176 in both arms), there were no garbage collections. The processor time is the same, 15.625 ms, this is exactly one step of the counter, that is the limit of the resolution of the meter. The time of work is 5.479 against 4.436 ms, one cold process per arm; I do not establish causality on this axis.

## The three statuses separately

**The execution is done.** Two builds, two separate processes in the order A → B, one meaningful training in each, without repetitions and warm-ups. The budget matched the card: 4 calls of training (2 initial vocabularies + 2 meaningful ones), 40 pairs of encoding and reverse parse on the examination, 4 encodings of the training text, no more than one learned join per arm; neural passes, launches of preference training and calls of external models: zero. The whole run took 1.2 seconds. The machine label: `COMPLETED`.

**The validity of the training: the measurement is valid.** The state really changed: the vocabulary 256 → 257, the table of joins 0 → 1 record, the hashes of the state before and after differ in both arms. An untrained control tokenizer worked next to it, obtained by saving and loading back the initial state: its hash before and after matches the initial one, and to the end it answers with the former lengths. So the difference in the answers came from the training and not from the order of the launch. The machine label: `VALID_FOR_NAMED_UNIT`.

**The hypothesis is confirmed on the named metric, with a measured price.** The choice by the number of executable replacements really switched the first join and improved the compression of the lambda rows and of the training text. On comments and on the panel as a whole it is worse. This is not "B is always better". The machine label: `SUPPORTED_FOR_NAMED_METRIC`.

## What is written to the disk

The directory of the results: `C:\Projects\llm_mvp_core\experiments-v2\RP01-MICRO\BR01\r\0001`. In it: the raw data of both arms with all identifiers, lengths and the reverse parse before and after (`A.json`, `B.json`), the summary comparison (`comparison.json`), the journal of the output and statuses (`intent.jsonl`), the initial and final states of both arms in four files, the claims for training of both arms, the output and the error stream of both processes, the technical report and the candidate.

In the root of the experiment: the prepared copies of the source A and B, the common splitter into words, the training and examination data, the passport of the origin of the source with the hashes and the diff, a note about the preparation, the build project, the launch script, the claim for execution and the logs of two builds.

The launch was mine, with one command, without a queue and waiting: the build of two arms, then the controller, 1.2 seconds for both processes. No temporary files were created outside the directory of the experiment.

## What the experiment did not prove

This is not a proof that the standard count of pairs is wrong. The overlap is known and is kept on purpose in other cards; here another aim of the choice was checked.

It is measured only with a vocabulary of 257 and one join. The benefit with a vocabulary of 320 was not checked, the whole chain of the search by the nearest neighbours was not launched, the accuracy of the neural network and the quality of the answers were not measured. The peak memory, the retained heap and the video memory were not measured.

An open question and not noise: the gain on the training text and the loss on the examination panel point in different directions. On this material the new count compresses better what it learned on and compresses the held-out panel as a whole worse. Which of these is more important for the product the experiment does not decide.

## About Git

I committed and pushed at your instruction in this assignment: all files are added completely, the commit is named after the number of the experiment, the branch stays the same as before, `codex/dpo-implementation`. The product code was not changed: the source was read only from the pinned state, there are no edits in `01.Tokenizer`.

I wrote out a candidate: `candidate.md` and one short record in the summary list of changes; a measured gain on lambda with a completely shown price deserves this.

## What is next

According to the card's route, the next experiment is "copying at the accumulation of the gradient" (number 37 in the index). It waits for your word.
