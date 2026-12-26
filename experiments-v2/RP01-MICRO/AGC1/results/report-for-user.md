# The experiment "copying at the accumulation of the gradient" (card GRAD-ACCUM-COPY-01, number 37) is performed: one removed extra copy saved 82 megabytes of allocated memory on one real training step, and the result of the training matched to the last bit

## What this was

When a model learns, it computes a gradient, a hint in which direction to move the weights. The gradient comes to a node of the graph in parts, and the very first part creates a carrier for the node.

The cause at the level of the code: in this place the array was copied twice in a row. First the code of the gradient accumulation made an external copy of the array, and then the constructor of the tensor to which this copy was passed made one more protective copy for its storage. The first copy lived exactly until the second and was not needed by anyone else.

- **Arm A, as it is now:** the external copy is made, the constructor copies once more.
- **Arm B, the correction:** the external copy is removed, the protective copy of the constructor is kept. The ownership of the array and the order of accumulation do not change.

One factor. Everything else is the same: the model, the preference trainer, the frozen reference model, the tunable additions to the attention, the data carrier and the answer mask, the optimizer, the random number generator, the order of the graph traversal and the recording of the result. The counter that counts the first arrivals of the gradient is added identically to both arms and computes nothing.

It was checked not on an empty model. First a common start was trained once: 1000 presentations of one pinned pair about the postfix increment. Before training the model answered this row inexactly, after it exactly; this is the proof that the skill really existed by the moment of the measurement. Then every arm restored one and the same trained start and made exactly one real preference update, around which the price was taken.

## The divergences worth knowing

1. **The common trained start that the card requires did not exist in the project.** The family `h512-postfix-one` was listed as a future one: neither a directory nor a producer host. A consumer is forbidden to prepare the start itself, so I implemented the separate producer assigned by the contract inside the same host and launched it through one separate entry point. Its price (1000 updates, 38 minutes) is paid separately and is not part of the price of the arms.
2. **The environment that the card requires was not on the machine.** The card requires PowerShell 7 and explicitly forbids replacing it with the old Windows PowerShell. I installed PowerShell 7.6.7 as a user tool of the platform, without administrator rights; the scripts of the experiment check the version before any build.
3. **The first dispatch of the chain of arms stopped at my own check of the owner.** The execution mark was read from the file as a date object and compared with a string, and the inner chain refused to work. This happened before the build and before a single call of the model: the training did not begin, not a single arm started. I repaired the check, did not delete or rewrite the execution mark, and added the record about the continuation next to it as a separate line.

## The result

| Reading | Arm A | Arm B |
|---|---|---|
| Quality of the answer before the update: exact tokens of 46 | 46, the whole answer is exact | 46, the whole answer is exact |
| Quality of the answer after the update: exact tokens of 46 | 46, the whole answer is exact | 46, the whole answer is exact |
| Uncertainty of the model in the right tokens (less is better): before → after | 0.000013250 → 0.000013183 | 0.000013250 → 0.000013183 |
| Average rank of the right token: before → after | 1.0 → 1.0 | 1.0 → 1.0 |
| The weights after training (the fingerprint of the file) | `8cbe9ccbbdbed652…` | `8cbe9ccbbdbed652…`, the same bytes |
| The shift of the weights per step (the length of the change vector) | 0.00225587145855641 | 0.00225587145855641 |
| The number of model updates in the arm | 1 | 1 |
| First arrivals of the gradient per step | 424 calls, 21 492 528 values | 424 calls, 21 492 528 values |
| **The price of the step: allocated memory, bytes** | 1 847 691 280 | **1 761 735 608** |
| The price of the step: time, ms | 15 965.7 | 13 375.3 |
| The price of the step: processor time, ms | 13 328.1 | 12 468.8 |
| Garbage collections per arm: young / middle / full | 110 / 10 / 4 | 114 / 14 / 8 |
| Retained memory right after the step, bytes | 422 111 616 | 450 573 384 |
| Retained memory after a full cleanup, bytes | 99 599 592 | 99 601 152 |
| The peak memory of the process, bytes | 952 815 616 | 773 287 936 |

Separately, so as not to confuse: the number that the training step itself returns (the loss 0.0000193367 and the reward gap 11.076641) is computed **before** the application of the optimizer step and is the same in both arms; it is not "after training". The price of reading the quality panel is separate too: about two seconds and approximately 327 megabytes per reading, and it is not subtracted from the price of training.

## The gain and the deteriorations next to it

**The gain:** one and the same real training step allocated 85 955 672 bytes less in arm B; this is 82 megabytes and 4.65 % of the price of the step. An independent calculation from the trace (four bytes per value, 21 492 528 values) gives 85 970 112 bytes; the measurement agreed with the computation with an accuracy of 0.017 %. The result of the training did not change by a single bit at that: the same weights, the same shift, the same loss, the same reward gap, the same quality panel.

**The deteriorations next to it:** there are more garbage collections in arm B (114 young against 110, 14 middle against 10, 8 full against 4), and the retained memory right after the step is higher by 28 461 768 bytes; after a forced full cleanup the difference converges to 1 560 bytes. That is, "to allocate less" does not mean "to hold less at the same moment".

**The resource numbers of time are an observation of one launch and not a stable effect.** The time of the step (15 965.7 against 13 375.3 ms), the processor time (13 328.1 against 12 468.8 ms) and the peak memory of the process (952.8 against 773.3 megabytes) are taken from one cold process per arm; I do not establish causality on these axes.

## The three statuses separately

**The execution is done.** A one-time preparation of the common start (1000 updates, 38 minutes), then two builds and two separate processes in the order A → B, in each exactly one preference update, four training passes, two backward passes and two readings of the panel. There were no repetitions, no warm-ups and no selection of the result; generations and calls of external models are zero. The machine label: `COMPLETED`.

**The validity of the training: the measurement is valid.** The skill was shown before the intervention: the restored common start answers the pinned row completely exactly (46 tokens of 46), while before the preparation the answer was inexact; this means that the skill is acquired by training and was not in the model originally. The measured step itself is a real update: the optimizer step grew from 0 to 1, the weights shifted, the uncertainty in the right tokens decreased. The machine label: `VALID_FOR_NAMED_UNIT`.

**The hypothesis is confirmed on the named metric.** The card supposed that the removal of the external copy would reduce the allocated bytes of one and the same training transition while keeping the independent ownership of the array, the order of accumulation, the values of the weights and the readings of the training. All four conditions are fulfilled, the saving is measured and matched the computation. The card did not promise a gain in time and in peak memory, and I do not claim it. The machine label: `SUPPORTED_FOR_NAMED_METRIC`.

## What is written to the disk

The directory of the results: `C:\Projects\llm_mvp_core\experiments-v2\RP01-MICRO\AGC1\results`. In it: the technical report, this report and the card of the candidate; the summary comparison of the arms (`attempt-0001/comparison.json`); for every arm the raw measurements with the full training panel (`metrics.json`), the states before and after with the named weights and a snapshot of the random number generator, the final weights (47 899 519 bytes each), the checkpoints of the optimizer and the generator, the training mark of the arm, the logs of the output and the errors; the passport of the study, the mark of the design, the journal of the owner and an unchanged input copy of the common snapshot in `results/common`.

In the root of the experiment: the prepared copies of the source for arm A and arm B, an unchanged pinned source for the comparison, common copies of five libraries, the training pair, the passport of the origin of the sources with the diff, a note about the preparation, the build projects, the launch scripts and the build logs.

The common trained start lies separately: `experiments-v2\RP01-MICRO\_shared-learned-starts\h512-postfix-one\v1`: the weights, the optimizer state, a snapshot of the random number generator, the passport of the preparation with the panel before and after, the data, the settings, the tokenizer and the manifest of the package.

The launch was mine, through two separate entry points: first the producer of the common start (38 minutes), then the only external command of the experiment (the builds and two arms, about a minute and a half). There was no waiting for a tool, no temporary files were created outside the directories of the experiment.

## What the experiment did not prove

This is not a proof of an acceleration: the time and the peak memory are taken from one launch per arm and are not recorded as a gain.

This is not a proof of a gain on the whole training work: one step, one pair, one sequence length and one kind of graph are measured. Multi-step training, long sequences, throughput and video memory were not checked.

An open question and not noise: the retained memory right after the step is higher by 28 megabytes in arm B, and there are more garbage collections. After a full cleanup the difference disappears, but on a short stretch between steps such a difference can matter; this must be checked by a separate experiment on several updates in a row.

The trained model memorized one row here; this is a narrow memorization and neither a general rule nor a held-out check.

## About Git

I commit and push at your instruction in this assignment: all files are added completely, the commit is named after the number of the experiment, the branch stays the same as before, `codex/dpo-implementation`. The large weight files go through the large file storage, as in the neighbouring experiments. The product code was not changed: the source was read only from the pinned state, there are no edits in `00.TensorCore`.

I wrote out a candidate: `candidate.md` and one short record in the summary list of changes; a measured saving with a completely matched result of the training deserves this.

## What is next

According to the card's route, the next experiment is "the map of the frozen broadcast" (number 38 in the index, card FROZEN-BROADCAST-MAP-01). I will begin it from scratch: I will read the agent files and the obligatory skills again, read the card and prepare everything it needs.
