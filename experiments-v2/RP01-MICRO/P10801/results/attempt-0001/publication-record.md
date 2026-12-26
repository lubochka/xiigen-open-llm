# The record of the publication of experiment 108 (P108-PRIMARY-01)

This file is the human-readable trace of the publication. It does not change a single measurement: all the numbers below
are taken from the already saved readings of this same attempt (`metrics.json`, `arms.json`, `exit.json`,
`status.json`).

## The final numbers of the experiment

| What is measured | Arm A (the original intake) | Arm B (the corrected intake) | Difference |
|---|---:|---:|---:|
| delivery of the predicate identifiers into the features, 12 observations | 4 of 12 | 12 of 12 | +8 |
| accuracy of the route and of the order of the steps, exam, 12 observations | 12 of 12 | 12 of 12 | 0 |
| mean confidence of the answer, exam | 0.6030 | 0.8773 | +0.2743 |
| named refusals on two unfit inputs | 0 of 2 | 2 of 2 | +2 |

The training took place for real: before the training there are four cold observations "there is no trained
unit" (0 of 4), after the training eight training control rows are exact (8 of 8). The expense of the training:
one training per attempt, eight presentations of lessons, the time of the training 88.2236 ms, allocated
448 072 bytes. There were two physical attempts of the run: the first stopped with code 3 because of a defect
of the host of the experiment before the comparison of the arms and is kept whole in `raw/aborted-run-1`; over both attempts
there are 2 trainings and 16 presentations of lessons.

The states of the results: the execution is completed (exit code 0), the training is valid for the named unit,
the hypothesis is supported on the named indicator of the delivery of the identifiers, the transfer into the product is not proven.

## What published the bytes

A part of the bytes of this experiment is published by a FOREIGN commit of a parallel session
`136f652370cf4ab03909cbc279d53e3242886525` with the generic message "local audit" and an EMPTY
body. The exact statistics of that commit according to `git show --numstat`: 46 files, 4397
lines added, 6 lines deleted. It took in 39 files of the directory of this experiment, 37 of them in
`results/attempt-0001`, and also 7 experiment-plan documents that belong to other work.

Two rules of publication are violated by this foreign commit: a generic message is forbidden for a new
publication, and a commit of the executor must have a body of at least three lines following the
human template. The history is not rewritten; the body is written in the body of the next commit
by the line «Тело для 136f652370c: …» ("Body for 136f652370c: …"), as the rule of the human report of the executor requires.

## What my commit adds

This record file and a human-readable body of the commit with the number of the experiment, the final numbers of both arms,
the fact and the expense of the training and a direct pointer to the foreign commit without a body. Not one byte of the
measurements is rewritten, there was no repeated run, a second attempt was not created.
