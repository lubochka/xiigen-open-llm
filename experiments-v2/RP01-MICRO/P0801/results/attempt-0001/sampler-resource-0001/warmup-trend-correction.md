# A correction to the resource measurement: the first measured row fell on the warm-up of the process

This file is appended to the record of the measurement after the run, from the data of the very same record. Nothing is
rewritten: all the numbers are taken from the already saved file of the record of the measurement `receipt.json`, not a single
new run was made. The files `report.md`, `resource-axis-conclusion.md` and `receipt.json` are
what the measuring host created; here it is explained how to read them correctly.

## What is discovered

The measurement went over the rows of the experiment in a constant order, and the training and
retention row number one was measured first (in the experiment it is designated T1). Its medians over five repetitions fall almost
fivefold from the first repetition to the last, while those of the other three rows hold evenly.
This is a property not of the row but of the moment: the first measured row got a process that was not warmed up yet.
One hundred warm-up calls per arm and row is the dose of the plan, and on this machine it was not enough for
the runtime to have time to turn the hot code into a fully optimised form before the beginning of the first
measured repetition.

The time of one call, the median of a repetition, nanoseconds:

| Row | Arm | Repetition 1 | Repetition 2 | Repetition 3 | Repetition 4 | Repetition 5 |
|---|---|---|---|---|---|---|
| T1 (training and retention) | the previous rule | 106200 | 96750 | 94250 | 33650 | 20300 |
| T1 (training and retention) | the present rule | 266850 | 251850 | 255900 | 143000 | 56700 |
| T2 (training and retention) | the previous rule | 17650 | 21000 | 22000 | 19600 | 13950 |
| T2 (training and retention) | the present rule | 34700 | 31100 | 46400 | 44000 | 38200 |
| E1 (examination) | the previous rule | 21750 | 23650 | 22150 | 15500 | 22200 |
| E1 (examination) | the present rule | 48200 | 47850 | 32200 | 48600 | 44900 |
| E2 (examination) | the previous rule | 20600 | 21250 | 17000 | 14850 | 21650 |
| E2 (examination) | the present rule | 44600 | 44300 | 45000 | 41550 | 30700 |

By the last repetition the first row comes to the same level as the other three: about 20
thousand nanoseconds for the previous rule and about 57 thousand for the present one. The same warm-up is seen also in
the memory: in the first row the present rule allocates 25936 bytes in the first four repetitions and 25872
bytes in the last one, while in the other three rows there are exactly 25872 bytes in all the repetitions. The difference
of 64 bytes disappears together with the warm-up.

## What this changes in the conclusion and what it does not

It does not change the direction. The present rule is more expensive than the previous one both by the time and by the memory in all
four rows, in all twenty repetitions and by both instruments of accounting for the noise. The warm-up acted
on both arms at once and was removed by the paired comparison inside a repetition.

It does not change the conclusion by the memory. The allocated memory per call does not depend on the warm-up of the code:
10120 bytes for the previous rule against 25872 bytes for the present one, that is, plus 15752 bytes, or
approximately 2.56 times more. This number is stable in all the rows and repetitions.

It changes the reading of the absolute values of the time of the first row. Its medians 94250 and 251850 nanoseconds
are the level of a process that was not warmed up yet and not a property of this row. The stable level on this
machine: about 20 thousand nanoseconds for the previous rule and about 40–57 thousand for the present one.

It changes the reading of one figure of the ready wording. The line "the largest measured excess over
the rows is 132.2 per cent" in the file `resource-axis-conclusion.md` is computed from the first row, that
is, from warm-up repetitions, and as an estimate it is overstated in absolute nanoseconds. The right
cautious wording is given below.

## The corrected estimate by the time

The ratio "the present rule to the previous one" by the medians of the rows:

| Row | Previous rule, ns | Present rule, ns | How many times more expensive |
|---|---|---|---|
| T1 (training and retention) | 94250 | 251850 | 2.67 |
| T2 (training and retention) | 19600 | 38200 | 1.95 |
| E1 (examination) | 22150 | 47850 | 2.16 |
| E2 (examination) | 20600 | 44300 | 2.15 |

The ratio holds in a narrow corridor both in warmed-up and in not warmed-up repetitions: over all twenty
repetitions its median equals approximately 2.2. Therefore the stable conclusion by the time is this: the choice of a character
by the present rule costs approximately twice as much as by the previous one, within 1.9 to 2.7 times over
the rows. These data do not allow one more exact number to be asserted.

## What should be done in the next such measurement

This is a recommendation and not work that was done: in this run nothing was redone and there were no repetitions
"until a beautiful result".

- Warm up not by one hundred calls per arm and row but until the median of a repetition stops
  falling; or discard the first measured row and measure it anew at the end.
- Output into the record of the measurement itself the sign "the medians of the repetitions fall monotonically": then the warm-up
  will be seen automatically and not when a human reads the table.
