# The resource axis of the transfer of the sequential cut-offs: the mark "not measured" is removed

This text replaces the previous line "the expense is not measured" on the resource axis of the third part
of the item about the transfer of the sequential cut-offs. The historical receipts of the first two parts are not
rewritten: this is a separate record next to them.

## The ready wording for the resource axis

> The expense of the sampler of the character is measured. On the same saved numbers of the four rows
> of the eighth experiment, with identical random values and an identical boundary of the choice,
> 8000 measured calls are performed: five repetitions per arm and row, 200 calls in a repetition,
> with an alternation of the order of the arms. The indicators per call are the time and the allocated memory,
> the report is by the median and the interquartile range, the boundary of the noise is taken by the policy of the noise of the measurements
> of the project: the doubled sample deviation over five paired repetitions, the comparison is strict.
>
> By the time the difference is above the noise: the present rule is more expensive than the previous one, the largest measured
> excess over the rows is 132.2 per cent per call.
> By the allocated memory the difference is above the noise: the present rule allocates more, the largest
> measured excess over the rows is 15803 bytes per call (156.2 per cent).
>
> The previous statement of the report of the eighth experiment that the change of the sampler "does not give and cannot
> give" an influence on the speed and the memory is not confirmed by this measurement as a general
> rule: the new order really adds work. The measurement concerns only the time and
> the memory and says nothing about the quality of the output.

## A correction appended after the run

The whole text above was created by the measuring host. This section is appended to it by hand from the data of the same
record, without a new run and without a rewriting of the lines above.

The training and retention row number one was measured first (in the experiment it is designated T1), and it got
a process that was not warmed up yet: its medians fall almost fivefold from the first repetition to the last, while
those of the other three rows hold evenly. Therefore the figure "the largest measured excess over
the rows is 132.2 per cent" is computed from warm-up repetitions and is overstated as an estimate in nanoseconds.

A stable cautious wording by the time: the choice of a character by the present rule costs approximately twice
as much as by the previous one, within 1.9 to 2.7 times over the rows; these data do not confirm one more exact
number. The conclusion by the memory is not touched by the warm-up and remains as it is: plus 15752 bytes per
call, approximately 2.56 times more. The direction of the conclusion does not change in any row or in any
repetition.

The details, the tables by the repetitions and a recommendation for the next such measurement are in the file
`warmup-trend-correction.md` in this same directory.

## What is still not measured

- The warm-up of the process in the first measured row: one hundred warm-up calls per arm and row turned out to be
  too few, therefore the absolute level of the time of this row is not measured in a steady mode.
- The expense of the whole path of the output of a character together with the pass of the model: only the choice of the character itself
  on ready numbers is measured, therefore the share of this expense in a full answer is unknown from here.
- The behaviour with another size of the vocabulary and other settings of the selection: the measurement is made on
  a vocabulary of 256 candidates with two candidates and a sum of the probabilities of 0.6.
- The quality of the output, the correctness of the answers and the benefit of the transfer: this is another axis, and it was not
  touched here.
