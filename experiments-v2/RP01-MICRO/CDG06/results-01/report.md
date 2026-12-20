# Experiment 80: the contributions are separated: the silence of the source gives 87.7 % of the gain, the addition of lessons of repair 12.3 %; the conclusion of experiment 79 is confirmed in a pure form

23 October 2026, the run `results-01`. The topic of the training is the documentation of C# code.
The trained unit is a real Transformer of the project with low-rank adapters.
The executor: Claude Opus 5 in Claude Code, the default model of the session.
The checker: an independent check was not performed.

execution_status: `COMPLETED`.
learning_validity: `VALID_FOR_NAMED_UNIT`: the "before" is trained: from zero right characters of the answer to
22 of 23 over 60 lessons of acquisition.
hypothesis_status: `SUPPORTED_FOR_NAMED_METRIC`: the prediction was declared in advance
("arm B not lower than +0.8") and was confirmed: it came out **+0.893**.

The raw files: [the summary](n63c-probe.json),
[the arm where the source works](A_source_kept/dose-curve.json),
[the arm with the silent source and an equal repair](B_source_cut_equal_repair/dose-curve.json),
[the course of the work](progress.log),
the card: [COLLISION-SOURCE-CUTOFF-ISOLATED-01](../../../../docs/plans/replanning-possible-diffs/experimets/cards/COLLISION-SOURCE-CUTOFF-ISOLATED-01.md).

## What was being separated

Experiment 79 showed a gain of +1.252 from switching off the source, but its arm had **eighty**
lessons of repair instead of fifty. I named this non-separation in the limits of that report
directly. Here it is closed.

The device is the reverse one. Experiment 79 kept **the number of lessons** equal. This experiment keeps **the number
of lessons of repair** equal, exactly fifty in both arms, and lets the total number of lessons
shrink from a hundred to seventy.

## All three built-in checks are passed

1. Arm A matched the arm of five cycles of experiment 73 **byte for byte over all hundred lessons and all
   ten fields**. The eleventh exact reproduction in a row.
2. The first forty lessons of arm B matched the first forty lessons of arm A, zero divergences.
3. **All seventy lessons of arm B matched the first seventy lessons of the arm with the silent
   source of experiment 79**, zero divergences over all six compared fields. This directly
   proves that the three points of the scale lie on one and the same run of the schedule and are comparable
   with each other.

## A scale of three points

| Run | Spoiling | Repair | Total | The sum of the set |
|---|---:|---:|---:|---:|
| experiment 79, arm A: the source works | 50 | 50 | 100 | **−0.2058** |
| **experiment 80, arm B: the source is silent** | **20** | **50** | **70** | **+0.8930** |
| experiment 79, arm B: the source is silent | 20 | 80 | 100 | **+1.0464** |

The neighbouring rows differ in exactly one thing. The upper and the middle ones differ **only in the silence of the source**.
The middle and the lower ones differ **only in the addition of thirty lessons of repair**.

## The separation of the contributions

| The contribution to the gain of experiment 79 (+1.2522) | Size | Share |
|---|---:|---:|
| **the silence of the source** | **+1.0987** | **87.7 %** |
| the addition of thirty lessons of repair | +0.1534 | 12.3 % |

**The conclusion of experiment 79 is confirmed in a pure form.** Almost nine tenths of the gain came exactly from
the spoiled source ceasing to feed the outdated text. The addition of repair helped but
six times more weakly.

With this separation an honest comparison of the levers looks so:

| Lever | The gain to the sum of the set | Experiment |
|---|---:|---|
| grow the budget of the repair by 50 % | +0.043 | 76 |
| rearrange who gets the repair | +0.051 | 78 |
| **switch off the spoiled source** | **+1.099** | **79 + 80** |

The former estimate "25–30 times stronger" holds after the cleaning too: it comes out **22–26 times**.

## A side finding: the repair is more useful when the source is already clean

| When the lessons of repair were added | How many were added | The gain of the set | Per one lesson |
|---|---:|---:|---:|
| the source keeps working (experiment 76) | 50 | +0.043 | +0.0009 |
| **the source is already silent** (experiments 80 → 79) | 30 | **+0.153** | **+0.0051** |

One and the same lesson of repair is worth about **six times more** after the source has been
repaired. This agrees with the whole thread: while the contradiction comes in, the repair is spent on
fighting it and not on the recovery.

The comparison is **indicative and not strict**: the settings of experiments 76 and 79–80 differ not only in
the state of the source (there was a sharing of the repair between three there, here the repair goes to one row).
The direction is reliable, the exact multiplier is not.

## How much is recovered over seventy lessons

| Row | Reference | The end of arm B | The share of the reference |
|---|---:|---:|---:|
| the place of the collision | +0.8356 | +0.7017 | **84.0 %** |
| near | +0.1723 | +0.0946 | 54.9 % |
| middle | +0.3243 | +0.1155 | **35.6 %** |
| far | −0.2692 | −0.0188 | above the reference point |
| **the sum of the set** | **+1.0630** | **+0.8930** | **84.0 %** |

Thirty lessons of repair after the switching off are enough for **84 %** of the return; sixty lessons in
experiment 79 brought the sum to 98.4 %. The unevenness over the rows is the same as yesterday: the middle row,
which the repair does not touch, recovers worst of all.

## What follows from here for the product

1. **To repair the source is almost the whole treatment**, 87.7 % of the effect. The rest is an addition.
2. **The order of the actions is determined by a number:** first switch off the source, then add
   repair. In the reverse order the same repair is worth six times less.
3. **Thirty lessons of repair after the switching off are enough for 84 % of the return**, sixty for
   98.4 %. Further lessons give a diminishing return, as everything in this thread does.
4. **The limit of experiment 79 is closed**, and its conclusion can be quoted without the reservation about
   the non-separation.

## The limits

1. **One run per arm.**
2. **The arms differ in the total number of lessons** (100 against 70): this is the reverse side of
   the number of lessons of repair differing in experiment 79. The two experiments together take the question into a fork;
   separately neither gives the full picture. That is exactly why the shares are counted by three
   points and not by two.
3. **The comparison with experiment 79 is between experiments**, but check 3 proved the match of all seventy
   lessons byte for byte, so here this comparison is strict and not approximate.
4. **The comparison with experiment 76 is indicative**: the settings differ not only in the state
   of the source.
5. **There is one moment of the switching off**, after the fortieth lesson.
6. **The repair goes only to the place of the collision**, without sharing with the neighbours.
7. **The advantage is measured** and not the overall quality of the model.
8. **There was no independent check.** The product code is not changed; the nodes of the former experiments were only
   read.
9. **The named panel of the summary lists three rows of four**, a legacy of the former nodes.
   The readings of the fourth one are there completely in the arrays `arms[*].afterDpo` and `arms[*].afterSft`,
   all numbers of this report are taken from there.

The expense (measured, the field `budget.scoringForwards`): 1414 diagnostic forward passes,
2 preference steps, 170 lessons of the arms, 60 lessons of acquisition; generations and calls of
the external teacher: zero.
