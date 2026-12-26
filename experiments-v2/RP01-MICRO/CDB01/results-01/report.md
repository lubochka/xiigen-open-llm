# Experiment 59: a turned-over preference is repaired: three corrected lessons return the sign but only half of the margin

23 October 2026, the run `results-01`. The topic of the training is the documentation of C# code. The trainable
unit is a real Transformer of the project with low-rank adapters.
The executor: Claude Opus 5 in Claude Code, the default model of the session.
The checker: an independent check was not performed.

execution_status: `COMPLETED`.
learning_validity: `VALID_FOR_NAMED_UNIT`: the "before" is really trained: from zero right
characters of the answer to 22 of 23 over 60 lessons of acquisition.
hypothesis_status: `SUPPORTED_FOR_NAMED_METRIC`, the axis: the advantage of the right text over the
wrong one on the pinned row after every lesson.

The raw files: [the summary](n63c-probe.json), [the curve without an intervention](A_all_stale/dose-curve.json),
[the curve with the repair](B_repair_after_damage/dose-curve.json), [the course of the work](progress.log),
the card: [COLLISION-REPAIR-01](../../../../docs/plans/replanning-possible-diffs/experimets/cards/COLLISION-REPAIR-01.md).

## The question

The previous two experiments answered the question "how not to break". Experiment 57: two lessons with an outdated
text are enough for the model to begin to prefer the wrong text to the right one. Experiment 58:
a dilution with the corrected text alternately softens the damage twenty-eight times, but the sign
still stays negative.

Something else is asked here: **if it is already broken, is it repaired**. This is not the same question.
Prevention and repair may behave differently in training: the harm could turn out to be
irreversible within the same budget of lessons.

## What changed and what did not

The only factor is **the order of the lessons**. The composition is the same as in experiment 58: ten lessons
with the outdated text and ten with the corrected one. Only the placement is changed: not alternately but
in a block: first all the spoiling, then all the repair. The trained start, the correcting step
of preferences, the number of lessons, the learning rate, the optimizer and the seed match experiments 57
and 58.

## The answer: it is repaired

| Lesson | What was taught | Advantage | Right characters |
|---:|---|---:|---|
| start (after the correcting preference) | — | +0.8356108 | 22 of 23 |
| 2 | outdated | **−0.110045**, turned over | 21 of 23 |
| 10 | outdated | **−0.571550**, the bottom of the spoiling | 20 of 23 |
| 11 | corrected | −0.350222 | 20 of 23 |
| 12 | corrected | −0.063646 | 21 of 23 |
| 13 | corrected | **+0.256711**, the sign returned | **22 of 23** |
| 16 | corrected | +0.458777 | 22 of 23 |
| 20 | corrected | **+0.463086** | 22 of 23 |

Four conclusions directly from the table:

1. **The repair works.** The advantage returned to plus. This is the first of three experiments where after the spoiling
   the model again prefers the right text to the wrong one.
2. **The spoiling and the repair are almost symmetric in price.** Two lessons were enough to break, three
   to repair. Not ten, not twenty: three.
3. **The quality of the answer was restored completely.** The right characters are 22 of 23 again, exactly
   as many as there were before the spoiling. Moreover, the surprise became **better than the original one**:
   0.500236 against 0.573360 in the acquired state and 0.572876 after the correcting
   preference. The average rank of the right character returned from 4.91 to 1.22.
4. **But the margin was restored only by half.** +0.463086 against the original +0.8356108 is
   55 %. The sign is right, the answer is right, but the resistance to the next spoiling is half
   of the former one. The curve reached saturation by the sixteenth lesson and does not grow further: the point is not
   that there were too few lessons.

## The main thing: the order decides and not the composition

The composition of the lessons in experiment 58 and here is **the same**: ten outdated and ten corrected.
Only the placement differs.

| | All twenty outdated | Alternately (experiment 58) | In a block after the spoiling (experiment 59) |
|---|---:|---:|---:|
| The advantage at the end | −0.612549 | −0.022139 | **+0.463086** |
| Right characters | 20 of 23 | 21 of 23 | **22 of 23** |
| Surprise | 1.168096 | 0.523672 | **0.500236** |

The difference between −0.022139 and +0.463086 is the contribution of **the order alone**, with the same
budget and the same set of texts. The practical meaning: ten corrected lessons in a row
cure, and the same ten spread out every other lesson do not. Every outdated lesson between
the corrected ones resets the accumulated repair, and the advantage swings near zero instead of
growing.

## The deteriorations are next to it

On the examination rows the picture is mixed, and this must be said directly:

| Row | Acquired | All outdated | Repair in a block |
|---|---|---|---|
| Examination 1 | 0 right, surprise 6.7388 | 0 right, 6.2908 | **1 right**, 6.1523 |
| Examination 2 | 2 right, 6.4020 | 2 right, 6.0768 | **1 right**, 6.2803 |

On the first examination row the repair gave one right character where there was none
in any state. On the second one it **lost one** of two. In total over the two rows there is zero
change. The repair of the pinned row is not transferred to unfamiliar rows: this is a local
repair and not an improvement of the model.

## The convergence

The arm without an intervention matched experiment 57 **on all twenty lessons** to better than the ninth
digit, from +0.220855 to −0.612549. The arm with the repair matched it **on the first ten lessons
byte for byte**: until the eleventh lesson both arms learn one and the same, and there is no divergence there.
This is the internal check of the run: they must diverge exactly where the difference
begins, and so it happened.

## The limits

1. **The budget of the repair equals the budget of the spoiling**, ten against ten. The incomplete restoration
   of the margin (55 %) is not explained by a shortage of lessons: the curve reached saturation by the sixteenth
   lesson. But with another learning rate the ceiling may be different.
2. **The retention of one pinned row is measured** and not the overall quality of the model.
   The examination rows show that there is no transfer.
3. **The arm with the repair is trained again on exactly the text that was acquired**, so
   the return of the right characters is expected. What is not trivial here is the size of the advantage and that it
   returned to plus at all after the turnover.
4. **There is no completely right answer anywhere**: 22 characters of 23 but not the whole answer.
5. **One run.** The direction is confirmed by the match with experiments 57 and 58 on the common
   stretches, but the thresholds "two lessons to break, three to repair" may differ on another model.
6. **There was no independent check.** The product code is not changed, the nodes of other experiments were only
   read. Free generation was not measured: all indicators are taken with teacher forcing (the teacher's hint).

The expense: 122 diagnostic forward passes, 2 preference steps, 40 lessons of the arms, 60 lessons
of acquisition; generations and calls of the external teacher: zero. The whole run took 158.4 s.
