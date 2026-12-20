# The experiment "preserving the moments of the optimizer between two lessons" (card number 20) is performed: the memory of the optimizer has to be transferred: without the transfer the second lesson erases the first

## What this was

The model learns in portions. After each portion the training session is closed, and the next one is opened anew: this is how further training in parts is arranged.

The optimizer has a memory of its own at that: it remembers what the gradients were at the past steps, and by this memory it decides how large a step to make next. The cause at the level of the code is simple: when a session is closed, a new optimizer is created, and by default this memory is not transferred.

Exactly one thing was checked: whether it has to be transferred across the boundary of the session.

Both arms got one and the same trained start and one and the same first lesson: a method with the subtraction "the first argument minus the second", the right answer "returns the first argument minus the second". The second lesson is common too: the same method, but the subtraction is turned over. This is a direct rival of the first lesson: the model must learn the second without forgetting the first.

Between the lessons both arms do one and the same: they export the memory of the optimizer **before** the session is closed, save a full copy of the model and a snapshot of the generator of random numbers, open a fresh checked model anew, check the saved copy with a typed check, load it, restore the same generator, create a new trainer and a new optimizer.

The one and only factor is what happens next:

- **arm A, the control**: the second lesson goes on a clean optimizer, there is no memory;
- **arm B, the change**: the memory and the step number are transferred into the new optimizer, and this is mandatory: if the transfer did not succeed, the experiment stops with an error and does not quietly continue on a clean one.

I will say separately what was training here and what was not. The training was exactly two steps per arm: a real forward pass, a backward pass, the clipping of the norm of the gradient and a step of the optimizer. Saving a copy of the model, the typed check of the file, the snapshot of the generator and the checksums are not training: they prove only that the state is saved and read back without distortions.

## The divergences worth knowing

In the card the section about the commands of the run is marked as a specification of the future that was not checked at the time of writing. A part of the commands described there refers to the preparation of the common trained start, and by the contract of the common starts another card prepares it, the one that published this start. Therefore in the experimental copy I made only the consumer commands: the preparation of the research, two arms and the summary. The commands for preparing the start are deliberately not in it.

This does not influence the result: the common start is read ready, there are zero common updates of the model.

## The result

The first yardstick is how well the model remembers what it has already learned: the learned row is fed by force, and one looks at the average error of predicting the answer; the smaller, the better. The second yardstick is an examination of four similar tasks that were not in the lessons: for each the margin is computed, how much the model prefers the right answer to the wrong one; a positive margin means "prefers the right one".

| Indicator | Arm A, a clean optimizer | Arm B, the memory is transferred |
|---|---|---|
| Quality: the error on the first learned row, was → became | 0.000156 → 0.000312: **twice as bad** | 0.000156 → 0.000156: **preserved** |
| Quality: the error on the second learned row, was → became | 0.000160 → 0.000312: **twice as bad** | 0.000160 → 0.000160: **preserved** |
| Examination: right answers of four | 3 → **2** | 3 → **3** |
| Examination: sum of the margins | 0.247 → 0.147 (**−40%**) | 0.247 → 0.268 (**+8.5%**) |
| Subject group 1: the method `Gap`, a direct subtraction | 0.020 → **−0.042**, the answer **turned over** to the wrong one | 0.020 → 0.028, better |
| Subject group 2: the method `Gap`, a reverse subtraction | 0.272 → 0.216, worse | 0.272 → 0.275, better |
| Subject group 3: a short notation, a direct subtraction | 0.155 → 0.126, worse | 0.155 → 0.163, better |
| Subject group 4: a short notation, a reverse subtraction | −0.201 → −0.153, wrong both before and after | −0.201 → −0.199, wrong both before and after |
| Negative control: the arms before the intervention | matched: the checksums of the copy of the model and of the snapshot of the generator are identical, the error of the first lesson matched to the eighth digit, all four tasks of the examination gave identical numbers | the same |
| Old positive control | not assigned by this card | not assigned by this card |
| Number of updates of the model | 2 of its own, 0 common | 2 of its own, 0 common |

Why it came out so is visible in the numbers and not only in the reasoning. A clean optimizer has no history, therefore it normalises its own first step by the same gradient that it has just computed, and the step degenerates into the maximum one: "in the direction of the gradient by the whole set training rate". The check: the largest change of one weight in arm A turned out to be 0.001000002 with a set training rate of exactly 0.001: the match is exact. It is such a maximum step that overrides the first lesson. The total value of the shift of the weights over the second lesson: 0.230 in arm A against 0.018 in arm B, 12.8 times less.

## The gain and the deteriorations next to it

**The gain:** the transfer of the memory completely preserved both learned rows and improved the examination by 8.5% in the sum of the margins, while without the transfer the retention became twice as bad, the sum of the margins fell by 40%, and one task turned over to the wrong answer.

**The deteriorations next to it:** in the arm with the transfer not one of the four examination margins got worse, but task 4 remained wrong there too; the price of the transfer is 1.4 milliseconds per boundary of the session and a file of the memory of the optimizer of 426 788 bytes; the peak memory of the process was higher (1.25 against 0.84 gigabytes): this is one start, the resolution of the meter is coarse, I do not claim this as a stable number.

## The three statuses separately

**The execution is performed.** The build of both arms, the freezing of the inputs, both arms and the summary went through with the exit code zero. The budget matched exactly: two updates per arm, two passes forward and backward each, four diagnostic readings each, two states of the assessment each, 32 paired assessments and 16 generations per pair, zero common updates.

**The validity of the training: the measurement is valid for the named unit.** The start is restored exactly, the optimizer is continued from step 1000, the arms before the intervention are identical byte for byte, both lessons went through the real chain of the training.

**The hypothesis is confirmed in a valid comparison.**

## What is written to the disk

The directory of the results: `C:\Projects\llm_mvp_core\experiments-v2\RP01-MICRO\MC01\results\attempt-0001`, 69 files in all.

In the root of the directory: the technical report, the candidate of the change, this report, the passport of the research, the frozen inputs with the exact numbers of the tokens and the common summary of the pair with the result of the negative control.

For each arm: the metrics, the receipt of the issue, the checkpoints: the initial one, the one after the first lesson together with the memory of the optimizer and the snapshot of the generator, and the final one. For each of the four states: the receipt of the assessment, where each assessment and each raw answer lie as a separate file.

Information about the run: the input was issued once, there was no repeated issue. Arm A was issued on 21.10.2026 at 14:41:37 universal time, process number 4608; arm B at 14:43:36, process number 32960. The common trained start is one and the same in both arms, its checksum begins with `346fab53`. The waiting was blocking, until the terminal mark of completion, without repeated starts.

The temporary files are deleted: the service note about the state of the work and the temporary file for the record in the summary list of changes are erased, their absence is checked by reading the directory.

I did not touch the card, other experiments and the product code. I did not run checksums by hand or tests: by your rule they are not needed for these experiments.

## What this experiment did not prove

Free generation in all four states is incoherent text, not one fit answer. The card directly forbids deriving a command of the task from this indicator, and I do not take it into the conclusions: the retention was measured by a forced feed of the beginning of the answer.

The choice of a word does not distinguish the arms: 33 right tokens of 33 and the first place of the right continuation everywhere. So the destruction in arm A went into the probabilities and not into the chosen text itself.

Task 4 of the examination is wrong in all the states. This is an open question and not noise: a property of the initial trained start that this experiment did not mend and did not explain.

This is one experiment of two arms, without repetitions, without a warm-up and without a rearrangement of the order of the lessons, at one training rate and with one pair of competing rows. The size of the effect with other settings was not measured.

## About Git

I did not commit. The branch is `codex/dpo-implementation`, the same as it was.

The state of the files: the folders of the experiment `experiments-v2/RP01-MICRO/MC01` and `35.ExperimentsV2/Experiments/Rp01Micro/MC01` lie on the disk as untracked, the summary list of changes `docs/plans/replanning-possible-diffs/required-changes.md` is changed but not committed either.

The cause: you did not order a commit and a publication for this card, and you forbade merges directly: "no merges, only testing". If you say so, I will commit.

## What is next

By the index of the program the next card goes on, number 21. It waits for your word: say "go on" and I will take it.
