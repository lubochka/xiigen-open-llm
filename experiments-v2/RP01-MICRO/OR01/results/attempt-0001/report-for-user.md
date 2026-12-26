# The experiment "the order of two stages of training" (card number 22) is performed: the order decides almost nothing, because the stages are incommensurable in strength

## What this was

The model has two different stages of training, and until now nobody has chosen their order deliberately.

The first is training on preference pairs: the model is shown a good answer and a bad one to one question and is shifted towards the good one. The second is ordinary lessons with a teacher: the model is given a ready text as a whole and is taught to reproduce it. In this experiment the lessons were two files of source code.

Exactly one thing was checked: whether the result changes if the stages are swapped.

- **Arm A:** first the preference pairs, then the lesson on the first file, then on the second.
- **Arm B:** first two lessons, then the preference pairs.

The one and only factor is the order alone. The texts, the reference, the checks of the admission and both optimizers are identical. Both optimizers are created before the first edit on one and the same parameter objects: the optimizer of the preferences begins from zero, the optimizer of the lessons continues from step 1000 of the common start. The model is not reloaded between the stages, the reference is not recreated.

I will say separately what was training here. First a one-time preparation: 1000 real lessons that taught the model four pinned rows. Then one preference update and two lessons in each arm. Saving the weights, checking the file and the snapshot of the generator are not training.

## The divergences worth knowing

There was no common trained start for this card on the disk, and its only producer is this card itself. Therefore the experiment included a one-time paid preparation: 35 minutes, 1000 lessons. For the future cards of this family the start is now ready.

The second entry of the family described by the contract, an export of an already prepared state from another owner's directory, was not created: it is not needed when the preparation is performed anew.

## The result

| Indicator | Arm A, first the preferences | Arm B, first the lessons |
|---|---|---|
| Quality: final shift of the weights from the start | 0.03162499 | 0.03161401: a divergence of 0.035% of the total shift |
| Quality: maximum change of one weight | 0.00102697 | 0.00102887 |
| Quality: margin at the preference stage itself | 1.483827 | 1.463837: 1.3% lower |
| Quality: error on the lesson of the first file | 0.011223 | 0.011227: matched |
| Quality: error on the lesson of the second file | 0.013142 | 0.013138: matched |
| Old positive control: retention of the first pair | entirely right, the error 0.000853 → 0.001005 | the same, 0.000853 → 0.001004 |
| Old positive control: retention of the second pair | entirely right, 0.000912 → 0.001102 | exactly the same |
| Old positive control: retention of the two files | entirely right, 0.000830 → 0.000867 and 0.000764 → 0.000780 | exactly the same |
| Negative control: starting weights of the arms | matched bit for bit | matched bit for bit |
| Negative control: the frozen reference and the base | did not change | did not change |
| Subject group: examination, right directions of 4 | there were 2, there are now 2 | there were 2, there are now 2 |
| Subject group: examination, sum of the margins | −0.59540 → −0.54144 | −0.59540 → −0.54062 |
| Price: time of the stages | 21 362 ms | 20 646 ms |
| Price: peak memory of the process | 1 132 277 760 bytes | 924 786 688 bytes |
| Number of updates of the model | 1 for the preferences + 2 lessons; 0 common | 1 for the preferences + 2 lessons; 0 common |

Why it came out so is visible in the numbers. A lesson with a teacher goes at a learning rate of 0.001 and moves the weights by 0.0208 and 0.0175 in norm. A preference update goes at a learning rate of 0.00001 and moves them only by 0.0023, nine times less in norm and fifty times less per separate weight. The two stages are simply incommensurable: whatever goes first, the result is determined by the lessons.

The only trace of the order was found inside the preference stage itself. When it goes after the lessons, its margin between the good and the bad answer is 1.3% lower: the lessons slightly wash this gap out. There is no reverse influence: the errors of the lessons matched in the arms to the fifth digit.

## The gain and the deteriorations next to it

**The gain** is substantive but not a product one. The experiment showed where the real problem is: not in the order but in the fact that a preference update is fifty times weaker than a lesson per separate weight and at the same time costs thirteen times more in time: 18 seconds against 1.4 seconds. There are no grounds for changing the order in the product.

**The deteriorations side by side:** the retention sank slightly, identically in both arms, for example the error on the first pair grew from 0.000853 to 0.001005; all four rows remained entirely right in the process. The examination did not change the number of right directions: it was 2 of 4, and so it remained. The difference of the peak memory (1.13 against 0.92 gigabytes) and of the time are observations of one start per arm, I do not call them a consequence of the order.

## The three statuses separately

**The execution is performed.** The producer and the consumer went through with the exit code zero. The budget matched exactly: 1000 lessons of the preparation and 8 readings of the panel for the producer; each arm has one preference update, two lessons, eight diagnostic readings, two states of the assessment with four generated answers in each.

**The validity of the training: the measurement is valid for the named unit.** The common start is qualified: all four rows were wrong as a whole before the preparation and right as a whole after it. The arms started from weights identical bit for bit, the frozen reference and the base tensors did not change in either arm, both stages went through the real native chains.

**The hypothesis: there is no significant difference in a valid comparison.** The order gives a measurable but vanishingly small trace: 0.035% of the total shift of the weights.

## What is written to the disk

The directory of the results: `C:\Projects\llm_mvp_core\experiments-v2\RP01-MICRO\OR01\results\attempt-0001`. In it: the technical report, the candidate of the change, this report, the passport of the research, the frozen inputs, the panel of the examination, the summary of the pair, the salt of the lawful check and an unchanged input copy of the common start in the subfolder `common`. For each arm: the receipt of the issue, the metrics with the numbers of each stage, the checkpoints, the final weights, and two directories of the assessment, before and after, where each assessment and each generated answer lie as a separate file.

The common trained start of the family: `C:\Projects\llm_mvp_core\experiments-v2\RP01-MICRO\_shared-learned-starts\h512-order-mixed\v1`, eleven obligatory files, the manifest is published last, after all the checks.

The host of the experiment: `C:\Projects\llm_mvp_core\experiments-v2\RP01-MICRO\OR01`, 101 files of the pinned slice of the source code, the bridge of the experiment and a self-contained copy of the assessment. The native files were not replaced: the factor of this card lives in the order of calling the stages and not in the library.

Information about the run: the entry of the producer was issued once, it worked from 00:39:39 to 01:15:54, the exit code 0. The entry of the consumer was issued once, it finished at 01:22:41 with the code 0. There were no repeated issues. There were three waits, all standard ones: the mark of the build, the completion of the producer, the completion of the consumer. The experiment did not create temporary files.

This experiment adds no record to the summary list of changes: it is obligatory when there is a useful measured gain, and there is no gain here that would be worth transferring into the product. I did not invent one.

I did not touch the card, other experiments and the product code. I did not run checksums by hand or tests: by your rule they are not needed for these experiments.

## What this experiment did not prove

Free generation did not give a single fit answer: in all sixteen cases the text is incoherent, in none is there the needed beginning of the phrase. The conclusions on the examination are drawn from a forced feed of the answer and not by generation.

The examination remained at two right directions of four both before and after: this start is weak at transfer, and neither of the stages changes this in one pass. This is an open question and not noise.

The experiment did not check comparable learning rates of the stages. Exactly this is the main limitation of the conclusion: as long as one stage is fifty times stronger than the other per separate weight, the order cannot decide anything. The question "do the stages hinder each other" with an equal strength remains unmeasured.

Also not checked are a larger number of preference updates, another composition of the lessons, held-out examples and repetitions with a rearrangement of the order of the arms.

## About Git

I did not commit. The branch is `codex/dpo-implementation`, the same as it was. I made no merges.

The state of the files: the host of the experiment, the results and the published common start lie on the disk as untracked.

The cause: you did not order a commit and a publication for this card, and you explicitly forbade merges. If you say so, I will commit.

## What is next

According to the program index, the next card is number 23, "one parse of the code instead of two before the same real training of the nearest-example search". It waits for your word: say "go on" and I will take it.
