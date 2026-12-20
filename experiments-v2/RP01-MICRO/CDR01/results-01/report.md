# Experiment 57: one outdated lesson is enough to demolish three quarters of the correction, two are enough to turn it over

23 October 2026, the run `results-01`. The topic of the training is the documentation of C# code. The trained
unit is a real Transformer of the project with low-rank adapters; it is taught by the native training step
with a teacher, the preferences by the native trainer of preferences.
The executor: Claude Opus 5 in Claude Code, the default model of the session.
The checker: an independent check was not performed.

execution_status: `COMPLETED`.
learning_validity: `VALID_FOR_NAMED_UNIT`: the "before" is really trained: from zero right
characters of the answer to 22 of 23 over 60 lessons.
hypothesis_status: `SUPPORTED_FOR_NAMED_METRIC`: the axis is the number of the lesson at which the advantage
of the right text over the mistaken one crosses zero.

The raw files: [the summary](n63c-probe.json), [the curve of arm A](A_stale_rejected_text/dose-curve.json),
[the curve of arm B](B_corrected_text/dose-curve.json), [the log of the work](progress.log),
the card: [COLLISION-DOSE-01](../../../../docs/plans/replanning-possible-diffs/experimets/cards/COLLISION-DOSE-01.md).

## The question

Experiment 12 measured **one final point**: twenty outdated lessons turn the corrected
preference over from +0.8356108 to −0.6125487. At which lesson the advantage crosses zero it did not
show. The meaning of the finding depends on the answer: if zero is crossed at once, there is no tolerance to
outdated material at all; if closer to the twentieth, the correction has a margin.

## What changed and what did not

The only factor is the same as in experiment 12: **the source of the text of the lesson**. Arm A teaches
with an outdated mistaken text equal byte for byte to the rejected side of the preference; arm B
with the corrected one. The trained start, the correcting step of preferences, the number of lessons, the training rate,
the order and the seed match.

Exactly one thing is added: the advantage is read **after each lesson** and not only at the end. This is
a measurement and not a factor: two forward passes per lesson, the training is not touched by them.

## The answer

| Lesson | Arm A: advantage | Right ones of A | Arm B: advantage | Right ones of B |
|---:|---:|---|---:|---|
| start (after the correcting preference) | **+0.8356108** | 22 of 23 | +0.8356108 | 22 of 23 |
| 1 | **+0.220855** | 21 of 23 | +0.839110 | 22 of 23 |
| 2 | **−0.110045** | 21 of 23 | +0.806491 | 22 of 23 |
| 3 | −0.254775 | 20 of 23 | +0.782075 | 22 of 23 |
| 5 | −0.383176 | 20 of 23 | +0.849342 | 22 of 23 |
| 10 | −0.571550 | 20 of 23 | +0.915132 | 22 of 23 |
| 13 | −0.601653 | 20 of 23 | **+0.928346** | 22 of 23 |
| 20 | **−0.612549** | 20 of 23 | +0.876919 | 22 of 23 |

Three conclusions, each right from the table:

1. **The very first outdated lesson demolishes 73.6 % of the correction**: the advantage falls from +0.8356108 to
   +0.220855. There is practically no margin of safety.
2. **Zero is crossed at the second lesson**: −0.110045. After that the model prefers the mistaken
   text to the right one.
3. **The destruction saturates**: by the thirteenth lesson the advantage comes to −0.60 and then almost does not
   change (−0.612549 at the twentieth). That is, the harm is done by the first two or three lessons, the rest
   add little.

The arm with the corrected text **remains positive over the whole curve** and does not once lose
right characters: 22 of 23 at each of the twenty lessons.

## Agreement with experiment 12

The final points matched to the seventh digit: −0.6125487 against −0.612549 in arm A and +0.8769186
against +0.876919 in arm B; the losses matched lesson by lesson too (0.014954 · 0.007376 · 0.004642).
This is not a new proof of the hypothesis but a confirmation that the run is reproducible.

## The deteriorations are next to it

On the examination rows the picture is the same as in experiment 12, and it is inconvenient for a simple conclusion:

| Row | Acquired | A after the lessons | B after the lessons |
|---|---|---|---|
| Q1 | 0 right, 6.7388 | 0 right, **6.2908** (better) | 0 right, **6.7965** (worse) |
| Q2 | 2 right, 6.4020 | 2 right, **6.0768** (better) | **1 right**, 6.7142 (worse) |

The arm that destroyed the correction on the trained row improved the surprise on both
examination ones; the arm that preserved the correction made both worse and lost one right character.
Nobody has right characters on Q1.

## The limits

1. **The retention of one pinned row is measured** and not the overall quality of the model.
2. **Arm B retrains exactly the text that was acquired**, therefore its preservation is
   almost trivial; the measured quantity is the rate of destruction in arm A.
3. **There is no complete right answer anywhere**: 22 characters of 23, but not the whole answer.
4. **One run.** The form of the curve is stable in direction and matched experiment 12 at the final
   points, but the value of the threshold "two lessons" on another model or training rate can be
   different.
5. The training rate of the acquisition and the number of lessons are inherited from the instrument of experiment 12 and differ
   from card 12; without this the "before" is empty and there is nothing to measure.
6. **There was no independent check.** The product code is not changed, nothing is accepted into the canonical tree,
   the node of experiment 12 was only read; this is checked: after the beginning of the build not
   one file changed in it.

The expense: 122 diagnostic forward passes, 2 preference steps, 40 lessons of the arms, 60 lessons
of acquisition; generations and calls of the external teacher: zero. The whole run is 199.3 s.
