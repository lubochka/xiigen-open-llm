# The experiment "the map of a frozen broadcast" (card FROZEN-BROADCAST-MAP-01, number 38) is performed: the removed superfluous table of indices saved 9.4 megabytes of allocated memory on one real training step, and the result of the training matched to the last bit

## What this was

Inside the model there is a normalisation: each layer evens the numbers out and multiplies them by a trainable coefficient. This multiplication is "with a broadcast": a long array of values is multiplied by a short array of coefficients, and for each element one has to know which coefficient exactly it got.

The cause at the level of the code: the code of the multiplication always wrote in advance into a separate table which coefficient each element got. This table is needed only by the backward pass, the step where it is computed where the weights are to be moved. But half of the multiplications in the training happen where there will be no backward pass at all: the frozen reference model, with which the answers are compared, learns nothing, and nobody differentiates its numbers afterwards. For such calls the table was created and thrown away at once.

- **Arm A, as it is now:** the table of correspondence is always created.
- **Arm B, the correction:** if both sides of the multiplication are frozen, the same product is computed and returned without the table. The computation of the coordinates, the arithmetic, the check of the cancellation and the ordinary branch with the gradient do not change.

One factor. Everything else is identical: the model, the preference trainer, the frozen reference model, the tunable additions to the attention, the data carrier and the answer mask, the optimizer, the random number generator, the order of the graph traversal and the recording of the result. The observer that counts the calls of the multiplication is added identically to both arms, counts once per call and computes nothing.

It was not checked on an empty model. The common trained start was prepared once in a past experiment: 1000 showings of one pinned pair about the postfix increment; before the training the model answered this row inexactly, after it exactly. This experiment only restored the same start (zero common updates and zero common readings) and made in each arm exactly one real preference update, around which the price was taken.

## The divergences worth knowing

1. **The host of the experiment is assembled strictly by the contract and not by copying a neighbouring one.** The contract names four libraries that are compiled from the pinned source; the model of the transformer is taken ready from an immutable binary boundary. After the build I checked that the file of the model in the output matches the file of the boundary byte for byte, and that the four replaced libraries came only from the local output of their own arm. This is important because the changed place lives exactly in the tensor core that the model calls.
2. **All 114 pinned files were transferred directly from the objects of the version repository**, and each written file was computed anew as an object of the repository and compared with the passport: all 114 matched. No "similar" file from the current tree got into the experiment.
3. **The counter is made per call and not per element.** The card explicitly forbids counters inside the hot loop. The observer stands at the entry of the method, is identical in both arms and adds two or three numbers per call; over the measured step it fired 72 times.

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
| Multiplications with a broadcast per step: all / completely frozen | 72 / 40 | 72 / 40 |
| Elements of the result on the frozen calls | 2 478 080 | 2 478 080 |
| **The price of the step: allocated memory, bytes** | 1 847 680 544 | **1 837 788 968** |
| The price of the step: time, ms | 10 357.8 | 10 559.1 |
| The price of the step: processor time, ms | 8 890.6 | 10 531.3 |
| Garbage collections per arm: young / middle / full | 108 / 7 / 4 | 110 / 9 / 7 |
| Retained memory right after the step, bytes | 622 051 000 | 534 046 256 |
| Retained memory after a full cleanup, bytes | 99 654 872 | 99 605 200 |
| The peak memory of the process, bytes | 986 337 280 | 728 317 952 |

Separately, so as not to confuse: the number that the training step itself returns (the loss 0.0000193367 and the reward gap 11.076641) is computed **before** the application of the optimizer step and is the same in both arms; it is not "after training". The price of reading the quality panel is separate too: about one or two seconds and approximately 326 megabytes per reading, and it is not subtracted from the price of the training.

## The gain and the deteriorations next to it

**The gain:** one and the same real training step allocated 9 891 576 bytes less in arm B: this is 9.4 megabytes and 0.535 % of the price of the step. An independent calculation from the trace (four bytes per element, 2 478 080 elements over 40 frozen calls) gives 9 912 320 bytes; the measurement agreed with the calculation with a precision of 0.21 %. The result of the training did not change by a single bit in the process: the same weights, the same shift, the same loss, the same reward gap, the same quality panel.

**The deteriorations next to it:** the step in arm B took 201 ms longer, spent 1 641 ms more processor time, made more garbage collections (110 young ones against 108, 9 middle ones against 7, 7 full ones against 4). This is one cold process per arm, therefore I do not claim that the slowing down is caused by the factor; but I do not hide it either.

**Numbers in favour of B that are not a proof either.** The retained memory right after the step is 88 megabytes lower in arm B, the peak memory of the process is 258 megabytes lower. This is the whole process and one start; the card did not promise a gain in the peak memory, and I do not claim it.

Important: the saving here is smaller than in the past experiment (9.4 megabytes against 82), and this is expected. The past experiment removed a copy of an array of floating-point numbers at each first arrival of a gradient; here a table of integers is removed only on those multiplications where both sides are frozen. This is a separate, narrower source.

## The three statuses separately

**The execution is done.** Two builds and two separate processes in the order A → B, in each exactly one preference update, four training passes, two backward passes and two readings of the panel. Common updates and common readings: zero. There were no repetitions, no warm-ups and no selection of the result; generations and calls of external models are zero. The machine label: `COMPLETED`.

**The validity of the training: the measurement is valid.** The skill was shown before the intervention: the restored common start answers the pinned row completely exactly (46 tokens of 46), while before the preparation the answer was inexact; this means that the skill is acquired by training and was not in the model originally. The measured step itself is a real update: the optimizer step grew from 0 to 1, the weights shifted, the uncertainty in the right tokens decreased. The machine label: `VALID_FOR_NAMED_UNIT`.

**The hypothesis is confirmed on the named metric.** The card assumed that giving up the table of indices in a completely frozen pass would reduce the allocated bytes of the same training step without changing either the logarithms of the probabilities of the reference, or the gradient of the model being trained, or the state of the training, or the training readings. All four conditions are fulfilled, the saving is measured and matched the calculation. The card did not promise a gain in time, and there is none. The machine label: `SUPPORTED_FOR_NAMED_METRIC`.

## What is written to the disk

The directory of the results: `C:\Projects\llm_mvp_core\experiments-v2\RP01-MICRO\FBM1\results`. In it: the technical report, this report and the card of the candidate; the summary comparison of the arms (`comparison.json`); for every arm the raw measurements with the full training panel (`metrics.json`), the states before and after with the named weights and a snapshot of the random number generator, the final weights (47 899 519 bytes each), the checkpoints of the optimizer and the generator, the training mark of the arm, the logs of the output and the errors; the passport of the study, the mark of the design, the journal of the owner and an unchanged input copy of the common snapshot in `results/common`.

In the root of the experiment: the prepared copies of the source for arm A and arm B, the unchanged pinned source for comparison, the common copies of four libraries in `src/Common`, the observer of the calls, the bridge of the experiment, the passport of the origin of the sources with a diff, the passport of the dependencies, the note about the preparation, the logs of the preliminary builds and the summarising script. In `host` are the build projects, the compilation lists, the binary boundary, the training pair, the salt of the lawful output, the template of the research passport and two scripts of the run.

The common trained start lies separately and did not change in this experiment: `experiments-v2\RP01-MICRO\_shared-learned-starts\h512-postfix-one\v1`.

The run was mine, with one external command: the builds of both arms and the runs of the two arms, about a minute and a half. There was no waiting for a tool, no temporary files were created inside the directories of the experiment.

## What the experiment did not prove

This is not a proof of a speed-up: by time arm B turned out to be even slower, and this is one start per arm.

This is not a proof of a gain on the whole training work: one step, one pair, one sequence length and one kind of graph are measured. Multi-step training, long sequences, throughput and video memory were not checked.

This is not a proof of a reduction of the peak memory consumption, although the peak in arm B did turn out to be lower: the card did not assign such an axis, and one start is too little for it.

The trained model here remembers one row; this is a narrow memorization and neither a general rule nor a held-out check.

## About Git

I commit and push at your instruction in this assignment: all files are added completely, the commit is named after the number of the experiment, the branch stays the same as before, `codex/dpo-implementation`. The large weight files go through the large file storage, as in the neighbouring experiments. The product code was not changed: the source was read only from the pinned state, there are no edits in `00.TensorCore`.

I wrote out a candidate: `candidate.md` and one short record in the summary list of changes; a measured saving with a completely matched result of the training deserves this.

## What is next

According to the card route, the next experiment is "an apostrophe in the parsing" (number 39 in the index, card VT-APOSTROPHE-01). I will begin it from scratch: I will read the agent files and the obligatory skills again, read the card and prepare everything it needs.
