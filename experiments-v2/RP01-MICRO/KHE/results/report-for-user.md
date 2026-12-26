# The experiment "an unfit second set must not erase what is already learned" (card number 24) is performed: a check of the suitability before the replacement of the memory kept all four answers, the previous order lost them all

## What this was

What is trained here is not a neural model but a table of pairs of neighbouring methods: it is shown a code file, it remembers the pairs "this method, the next method", and then on a new file it answers which type of method must come next. The answer is taken by a vote of the five most similar remembered pairs.

An important feature of the source code: the training here does not add, it **replaces**. The very first operation of the training clears the whole table, and only then puts into it the pairs from the new set. A pair is given not by any method but only by two neighbouring methods inside one file that go one after the other.

Hence the problem. The admission to the training now counts **methods** and not pairs: if the set has gathered at least four methods, the training starts. But a set of four different files with one method in each gives four methods and zero pairs. Such a set passes the admission, erases the whole previous memory and puts nothing in its place.

- **Arm A, as it is now:** the admission based on the number of methods.
- **Arm B, the correction:** before the training it is exactly the suitable pairs that are counted, and the training starts only if there are four or more of them.

The one and only factor is this alone. The extraction of the methods, the number of neighbours, the measure of similarity, the way of voting, the names of the types and the minimum size of the memory of the reader did not change. The pairs are counted in both arms; arm A simply does not use the count for the decision.

The check went in five stages on each arm: it was asked before any training, given a good set, asked, given an unfit set, asked once more. Four questions each time.

## The divergences worth knowing

Inside the card there are two different addresses for the results: the section on the destination of the result says to put the reports into the directory of the experiment, and an earlier paragraph about the composition of the host names a directory in the documentation. About the destination section the card says explicitly that it replaces the previous pointers, therefore everything is written there, into the directory of the experiment. Both paths are named in the technical report.

## The result

| Indicator | Arm A, the admission based on the number of methods | Arm B, the admission based on suitable pairs |
|---|---|---|
| Quality: right answers after the good set | 4 of 4 | 4 of 4 |
| Quality: right answers after the unfit set | 0 of 4 | 4 of 4 |
| The main thing: retention of its own right answers | 0 of 4 | 4 of 4 |
| Old positive control: a constant answer with one word | would give 4 of 4 | would give 4 of 4 |
| The old positive control: a refusal to answer | would give 0 of 4 | would give 0 of 4 |
| Negative control: answers before any training | empty in all four | empty in all four |
| Negative control: the prepared training rows | matched arm B bit for bit | matched arm A bit for bit |
| Subject group: size of the memory by stages | 0 → 4 → 0 pairs | 0 → 4 → 4 pairs |
| Subject group: suitable pairs in the unfit set | 0 | 0 |
| Subject group: the unfit set is accepted for training | yes | no |
| Number of updates of the model (real calls of the training) | 2 | 1 |
| Price: time of the admission and the training on the unfit set | 0.816 ms | 1.174 ms |
| Price: time on the good set | 302.332 ms | 287.369 ms |
| Price: processor time on the good set | 187.500 ms | 281.250 ms |
| Price: memory allocated at the preparation | 4 958 256 bytes | 4 958 256 bytes |
| Price: peak memory of the process | 39 239 680 bytes | 39 198 720 bytes |

The main rows here are the second and the third. After the unfit set arm A answers nothing at all: the memory is empty, the threshold of the reader closes all four questions. Arm B answers all four right, because it did not admit this set to the training.

The training here is real, and this is visible from the first stage: before it the table is empty and all four questions get an empty answer, after the good set both arms answer right.

## The gain and the deteriorations next to it

**The gain:** after the unfit set the corrected arm retained 4 of 4 of its right answers, the previous one 0 of 4; in the process, the corrected arm has one real training fewer.

**The deteriorations next to it:** the corrected arm did not master the second set, but the previous one did not master anything from it either: its training gave zero pairs, that is, it only erased the memory; the check of the suitability cost 0.358 milliseconds more, and the processor time on the good set is higher by 93.75 milliseconds: these are exactly six steps of the system counter with one run per arm, therefore I do not establish the cause; meanwhile the clock time of the corrected arm is 14.96 milliseconds less, and the allocated memory matched to the byte.

## The three statuses separately

**The execution is done.** The build and both arms went through with the exit code zero. The budget matched exactly: four training inputs, three real trainings of four attempts, twenty four questions: twelve were closed by the threshold of an empty memory, twelve reached a prediction. There were no repetitions, no warm-up and no reverse order.

**The validity of the training: the measurement is valid.** Before the training the memory is empty and there are no answers, after the good set both arms give four right of four. I say separately and honestly: on this panel a constant answer with one word would also give four of four, therefore the experiment proves the preservation of a memory recorded earlier and not the ability to distinguish different types of methods.

**The hypothesis is confirmed.** In the corrected arm the unfit set is rejected, the previous answers are preserved completely; in the previous arm the same set destroyed the memory and all the answers.

## What is written to the disk

The directory of the results: `C:\Projects\llm_mvp_core\experiments-v2\RP01-MICRO\KHE\results`. In it: the raw receipts of both arms `arm-A.json` and `arm-B.json`, in each the full inputs, the prepared methods with their features, the number of suitable pairs, the decision of the admission, the size of the memory before and after each set, all the answers at all three stages, the counters of the actions and the price; the marks of the beginning of each arm `A.started.json` and `B.started.json`; the technical report `report.md`; the candidate of the change `candidate.md`; this report.

The copies of the logic: `C:\Projects\llm_mvp_core\35.ExperimentsV2\Experiments\Rp01Micro\KHE\Source`, three files copied without a single change. The host of the experiment: `C:\Projects\llm_mvp_core\experiments-v2\RP01-MICRO\KHE`.

Information about the run: the build and both arms were performed by one command assigned by the card, once, sequentially A and then B; there was no waiting and no repeated runs, the whole work took less than a minute. The service file with this command lies outside the project, in the temporary directory of the session, because a direct build command in the shell is forbidden by the policy; no temporary files were created inside the project and there is nothing to delete.

I did not touch the card, other experiments and the product code. I did not run checksums by hand or tests: by your rule they are not needed for these experiments.

## What the experiment did not prove

The exam is arranged so that all four right answers are one and the same word. So the correctness here does not prove that the table distinguishes the types of methods; it proves only that the previous answers were preserved.

An open question and not noise: the correction rejects any set where there are fewer than four suitable pairs. A set with one, two or three pairs contains real knowledge, and the corrected arm will not take it either. In this experiment such a set was not checked; where the reasonable boundary lies is a separate question to the product.

Large files, large training sets and unfamiliar structures of code were not checked. It is not established whether the real product code gives two such sets in a row to one and the same instance of the memory: a reading of the source does not show this. The allocated bytes are not the memory in use, and the peak of the process is not the peak of the training.

## About Git

I did not commit. The branch is `codex/dpo-implementation`, the same as it was. I made no merges. The files of the experiment and the reports lie on the disk untracked. There is no record in the summary list of changes for this experiment yet: I will add it as the next step, the candidate is already written. If you say so, I will commit everything together.

## What is next

According to the program index, the next card is number 25: "the order of the loops of the right gradient in a real update of the weights", a check of the order in which the loops are traversed when the gradient is computed, four updates per arm, without generation of text. It waits for your word: say "go on" and I will take it.
