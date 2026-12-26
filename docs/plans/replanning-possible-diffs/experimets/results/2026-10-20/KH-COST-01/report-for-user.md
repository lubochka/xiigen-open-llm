# The experiment "one tree instead of two when preparing a lesson" (card number 23) is performed: the result is the same, the work is less

## What this was

Here it is not a neural model that is trained, but a table of nearest examples: it is shown ready code files with the right hint "what should be added here", it memorizes them, and then on a new file it answers by the most similar of the memorized ones.

To turn a code file into a training row, two things are needed: a set of numeric features and the right label. In the original code each of these two functions takes the text of the file and builds a syntax tree from it, its own. That is, one and the same text is parsed twice in a row, and the second tree is thrown away at once.

Exactly one thing was checked: whether the text can be parsed once and the ready tree passed to both functions, and whether the result does not change because of this.

- **Arm A, as now:** two parses per training row, in total twelve for six rows.
- **Arm B, the fix:** one parse per row, in total six.

The one and only factor is just this. Arm A is a verbatim copy of the original file; it differs only by the namespace. In arm B two overloads taking a ready tree were added, and the former string functions are kept and simply call them. The admission threshold, the number of neighbours and the feature set did not change.

Separately, what counts as training here. Training is one call that replaces the content of the table's memory with six training rows. Parsing the text, computing the features and reading the answers are not training.

## The divergences worth knowing

Inside the card itself there are two different addresses for the results: the placement table names a directory in the documentation, and the command block gives the executor a directory inside the experiment host. I did not choose for the author: the raw data are written where the command pointed, the reports into the directory from the table. Both paths are named in the technical report.

## The result

| Reading | Arm A — two parses | Arm B — one parse |
|---|---|---|
| Quality: right answers after training | 4 of 4 | 4 of 4 |
| Quality: the family with a loop | 2 of 2 | 2 of 2 |
| Quality: the family without a loop | 2 of 2 | 2 of 2 |
| Old positive control: a constant answer with one label | would give 2 of 4 | would give 2 of 4 |
| The old positive control: a refusal to answer | would give 0 of 4 | would give 0 of 4 |
| Negative control: answers before training | empty in all four | empty in all four |
| Negative control: six labels | matched arm B | matched arm A |
| Negative control: six feature vectors | matched bitwise, divergence 0 | matched bitwise, divergence 0 |
| Subject group: text parse sites for six rows | 12 | 6 |
| Price: memory allocated at preparation | 5 014 352 bytes | 4 975 976 bytes (−38 376, −0.77%) |
| Price: time of preparation and training | 188.474 ms | 148.907 ms (−39.567 ms, −21%) |
| The price: the processor time | 140.625 ms | 156.250 ms (+15.625) |
| The price: the peak of the memory of the process | 39 653 376 bytes | 39 596 032 bytes |
| Number of model trainings | 1 | 1 |

The main thing in this table is the first rows together with the last ones. The answers and the prepared training rows matched fully, that is, the fix broke nothing. At the same time there is less work: six parses instead of twelve.

The training here is real and it is visible: before it the table is empty and an empty answer comes to all four questions; after it both arms answer all four right and distinguish both groups. If the table simply always said one and the same word, it would score 2 of 4.

## The gain and the deteriorations next to it

**Gain:** at fully matching prepared rows and answers arm B allocated 38 376 bytes less and prepared 39.567 milliseconds faster.

**Worsenings next to it:** the CPU time of arm B is higher by 15.625 milliseconds. This is exactly one step of the system counter — both values are multiples of this step, therefore the difference lies on the resolution limit of the meter, and I do not count it as a signal. The memory gain is small in share: of five megabytes, most goes to the initial warm-up of the parser, which both arms pay equally. And this is one launch per arm, without repetitions.

## The three statuses separately

**Execution: performed.** The build and both arms passed with exit code zero. The budget matched exactly: two trainings, twelve presentations of training rows with six unique ones, sixteen logical queries — eight empty answers by the admission threshold and eight predictions. There were no repetitions, warmup or reversed order.

**Learning validity: the measurement is valid.** Before training the memory is empty and there are no answers; after training both arms give four right of four and distinguish both structural families, that is, they surpass the constant answer.

**Hypothesis: confirmed as an equivalence with a resource gain.** The prepared features and labels matched bitwise, the answers matched, the allocations and preparation time of the fixed arm are smaller.

## What is written to the disk

Raw receipts of both arms: `C:\Projects\llm_mvp_core\experiments-v2\RP01-MICRO\KHC\results`; each has the full inputs, the prepared features and labels, the memory sizes, all answers before and after, the rubric, the counters and the price. The start marks of each arm are there too.

Reports: `C:\Projects\llm_mvp_core\docs\plans\replanning-possible-diffs\experimets\results\2026-10-20\KH-COST-01`: the technical report, the change candidate and this report.

Copies of the logic: `C:\Projects\llm_mvp_core\35.ExperimentsV2\Experiments\Rp01Micro\KHC`: arms A and B. Experiment host: `C:\Projects\llm_mvp_core\experiments-v2\RP01-MICRO\KHC`.

Launch details: the build and both arms were performed by one command assigned by the card, once, sequentially A and then B; there were no repeated launches. I put the service file with this command outside the project, into a temporary directory of the session, because a direct build command in the shell is forbidden by the policy; no temporary files were created inside the project.

I did not touch the card, other experiments and the product code. I did not run checksums by hand or tests: by your rule they are not needed for these experiments.

## What this experiment did not prove

The exam is close to the training rows: the same two structural families, different names and numbers. This is a check of recognizing the family, and not a transfer to independent code. On an unfamiliar structure the result is unknown.

The time gain was measured by one launch per arm in a fixed order. I do not call it a stable speed-up.

The experiment did not check big files and big training sets — and it is exactly there that the repeated parse would cost noticeably more. The share of the gain on six short rows is small exactly because parsing is cheap here.

Allocated bytes are not occupied memory, and the peak working set of the process is not the peak of the training itself.

## About Git

I did not commit. The branch is `codex/dpo-implementation`, the same as it was. I did no merges. The experiment files and reports lie on the disk untracked; the entry in the summary list of changes is added and also not committed. If you say so, I will commit.

## What is next

By the programme index the next card is number 24: "a second poor training set must not erase the already learned memory" — a check that an unfit set is rejected before the memory is cleared, and not after. It waits for your word: if you say «дальше» (next), I take it.
