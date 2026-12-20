# Experiment 79: switching off the spoiled source is worth 25–30 times more than any tuning of the repair: the set recovered by 98.4 % instead of minus 19.4 %

23 October 2026, the run `results-01`. The topic of the training is the documentation of C# code.
The trained unit is a real Transformer of the project with low-rank adapters.
The executor: Claude Opus 5 in Claude Code, the default model of the session.
The checker: an independent check was not performed.

execution_status: `COMPLETED`.
learning_validity: `VALID_FOR_NAMED_UNIT`: the "before" is trained: from zero right characters of the answer to
22 of 23 over 60 lessons of acquisition.
hypothesis_status: `SUPPORTED_FOR_NAMED_METRIC`: switching off the source turned out stronger
than any lever on the side of the repair, as predicted; **the completeness of the recovery exceeded
the prediction**.

The raw files: [the summary](n63c-probe.json),
[the arm where the source works](A_source_kept/dose-curve.json),
[the arm where the source is switched off](B_source_cut/dose-curve.json), [the course of the work](progress.log),
the card: [COLLISION-SOURCE-CUTOFF-01](../../../../docs/plans/replanning-possible-diffs/experimets/cards/COLLISION-SOURCE-CUTOFF-01.md).

## What was checked and why only now

Twenty-two experiments in a row, from the 57th to the 78th, looked for a treatment **on the side of the repair** and exhausted
the lever there. All this time **the spoiled source fed the outdated text to the very
end**, fifty lessons of a hundred, and not a single experiment switched it off. This experiment does.

The first forty lessons are the same to a byte in both arms. After the fortieth in arm A everything goes
as before, and in arm B the source is silent and the repair takes its place in the stream: the number
of lessons stays equal, because in life a removed source is replaced by another material
and not by emptiness.

## Both built-in checks are passed

Arm A matched the arm of five cycles of experiment 73 **byte for byte over all hundred lessons and all ten
fields**. The first forty lessons of arm B matched the first forty lessons of arm A, zero
divergences. The tenth exact reproduction in a row: over ten experiments the reference point did not
shift by a single bit.

## The answer

| Row | Reference | A: the source works | B: the source is switched off |
|---|---:|---:|---:|
| the place of the collision | +0.8356 | +0.0640 | **+0.7191** |
| near | +0.1723 | +0.0329 | **+0.1236** |
| middle | +0.3243 | −0.0505 | **+0.1604** |
| far | −0.2692 | −0.2521 | **+0.0433** |
| **the sum of the set** | **+1.0630** | **−0.2058** | **+1.0464** |

**Kept of the advantage of the set: 98.4 % against minus 19.4 %.** The set practically returned to
where it was before the spoiling.

I predicted that switching off would be stronger than any lever on the side of the repair but **did not expect a full
return**. The return turned out practically full, and the prediction missed in the good
direction.

## Where the destruction really happens

The main thing in these numbers is not the end but **when** the set breaks:

| Stretch | The sum of the set | Change |
|---|---|---:|
| lessons 1–40, common for both arms | 1.0630 → 0.9199 | **−0.143** |
| lessons 41–100, arm A (the source works) | 0.9199 → −0.2058 | **−1.126** |
| lessons 41–100, arm B (the source is silent) | 0.9199 → +1.0464 | **+0.127** |

Over the first forty lessons the set lost only **0.143**. Almost the whole damage, **1.126 of
1.269**, falls on the following sixty lessons, and it is **entirely created by
the source that keeps working**. Once it is switched off, the same sixty lessons give a recovery instead of
a destruction.

## What switching off is worth compared with everything tried before

| Lever | The gain to the sum of the set | Experiment |
|---|---:|---|
| grow the budget of the repair by 50 % | +0.043 | 76 |
| rearrange who gets the repair | +0.051 | 78 |
| **switch off the spoiled source** | **+1.252** | **79** |

**Repairing the source of data is worth 25–30 times more than any tuning of the schedule
of the repair.** The whole thread of experiments 75–78 looked for the treatment not where it is, and now this is measured
in one and the same units.

## The recovery is neither instant nor even

| Lesson | repaired | near | middle | far | sum |
|---:|---:|---:|---:|---:|---:|
| 40, switching off | +0.576 | +0.175 | +0.124 | +0.044 | 0.920 |
| 50 | +0,674 | +0,141 | +0,146 | −0,037 | 0,924 |
| **60, the lowest point** | +0.668 | +0.078 | +0.107 | −0.027 | **0.826** |
| 70 | +0,702 | +0,095 | +0,116 | −0,019 | 0,893 |
| 80 | +0,718 | +0,104 | +0,150 | +0,002 | 0,974 |
| 100 | +0,719 | +0,124 | +0,160 | +0,043 | **1,046** |

Right after the switching off the set **sinks for twenty more lessons**, to 0.826 at the sixtieth,
and only then rises. The repaired row grows at once, and the neighbouring ones keep sliding:
this is the rivalry known from experiments 73 and 78, which has not gone anywhere. The recovery of the set
took about **forty lessons** after the switching off.

## The recovery is uneven over the rows

| Row | The share of the reference point to which it returned |
|---|---:|
| the place of the collision | **86.1 %** |
| near | 71.7 % |
| middle | **49.5 %** |
| far | above the reference point (it started in minus) |

The sum returned by 98.4 % only because the far row rose above its
negative reference point and covered the shortfall of the others. **By separate rows the return
is incomplete**, and the middle one, which the repair did not touch, recovered worst of all. One must not say
"the set recovered completely"; the right thing is "the sum of the set recovered, separate
rows did not".

## What follows from here for the product

1. **The source must be repaired and not the schedule of the training.** This is the only lever in the thread
   that gives an order of magnitude and not per cents.
2. **The price of delay is measured, and it is not linear.** Over two cycles the set lost 13 %, over
   the following three it went into minus. Detection becomes the more expensive, the longer it is put off.
3. **After the switching off one must not be frightened by the sinking.** The set keeps falling for twenty more lessons, and this is
   a normal course and not a sign that the treatment does not work.
4. **The switching off does not return separate rows completely.** The one that is not repaired returned
   only by half. Therefore switching off the source and sharing the repair (experiment 75) are different
   levers and they add up; a separate experiment must check them together.

## The limits

1. **One run per arm.**
2. **There is one moment of the switching off**, after the fortieth lesson. The experiment does not give a curve "the later it was switched off, the
   worse", it gives one point of it.
3. **The arms are equal in the number of lessons but not in the composition**: in arm B there are sixty lessons of repair
   instead of thirty. This is the meaning of the switching off, and it is declared so in the card in advance, but
   it means that the contribution "the source is silent" and the contribution "there is more repair" are **not
   separated** by this run. Experiment 76 gives grounds to consider the second contribution small (the growth of the number
   of lessons of repair one and a half times gave the set only +5 % there), but there is no direct check here.
4. **The repair went only to the place of the collision**, without sharing with the neighbours, so as not to mix two
   levers.
5. **The sum of the set recovered, separate rows did not**, see the section above.
6. **The advantage is measured** and not the overall quality of the model.
7. **There was no independent check.** The product code is not changed; the nodes of the former experiments were only
   read.
8. **The named panel of the summary lists three rows of four**, a legacy of the former nodes.
   The readings of the fourth one are there completely in the arrays `arms[*].afterDpo` and `arms[*].afterSft`,
   all numbers of this report are taken from there.

The expense (measured, the field `budget.scoringForwards`): 1654 diagnostic forward passes,
2 preference steps, 200 lessons of the arms, 60 lessons of acquisition; generations and calls of
the external teacher: zero.

> A note of 23.10.2026 (the executor), after experiment 80: the non-separation named in the limits
> **is closed, and the conclusion of this report is confirmed in a pure form**. Experiment 80 measured the middle point
> of the scale, 20 lessons of spoiling and the same 50 lessons of repair as in arm A, and received the sum
> of the set **+0.8930**. From here the separation of the gain +1.2522: the silence of the source gives
> **+1.0987 (87.7 %)**, the addition of thirty lessons of repair **+0.1534 (12.3 %)**. The estimate "25–30
> times stronger than the levers on the side of the repair" must be read after the cleaning as **22–26
> times**. All seventy lessons of the arm of experiment 80 matched the first seventy lessons of the arm
> "the source is silent" of this report byte for byte, so the comparison is strict. The original text
> is kept.

> A note of 24.10.2026 (the executor), after experiment 81: the wording "the price of delay is measured
> and it is not linear" from this report **is confirmed and specified by a number**. Experiment 81 added two more to
> the point "after the 40th lesson" and received a curve: switching off after the 20th gives +0.887
> (83.5 % of the reference point), after the 40th +1.046 (98.4 %), after the 80th **+0.015 (1.4 %)**, without
> switching off −0.206. One step of the curve, from the 40th lesson to the 80th, eats 1.032 of the whole span of
> 1.252, that is **82 %**: detection has a shelf life. Separately experiment 81 showed that
> in the run without the switching off the set reaches its highest point exactly at the fortieth lesson
> (+0.920) and collapses in the third and the fourth cycles, and by the eightieth lesson the destruction
> is already finished. The original text is kept.
