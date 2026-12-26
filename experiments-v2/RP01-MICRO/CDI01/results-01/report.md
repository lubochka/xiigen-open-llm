# Experiment 58: mixing in the corrected text does not save the advantage, but it reduces the damage 28 times and is the only one that improves the examination

23 October 2026, the run `results-01`. The topic of the training is the documentation of C# code. The trainable
unit is a real Transformer of the project with low-rank adapters.
The executor: Claude Opus 5 in Claude Code, the default model of the session.
The checker: an independent check was not performed.

execution_status: `COMPLETED`.
learning_validity: `VALID_FOR_NAMED_UNIT`: the "before" is really trained: from zero right
characters of the answer to 22 of 23 over 60 lessons.
hypothesis_status: `PARTIALLY_SUPPORTED`: the correction works partly: the advantage all the same
goes into the minus, but the damage falls 28 times, and the reversal shifts from the second lesson to the fifth.

The raw files: [the summary](n63c-probe.json), [the curve without the correction](A_all_stale/dose-curve.json),
[the curve with the correction](B_interleaved_correction/dose-curve.json), [the log of the work](progress.log),
the card: [COLLISION-INTERLEAVE-01](../../../../docs/plans/replanning-possible-diffs/experimets/cards/COLLISION-INTERLEAVE-01.md).

## The question and the correction

Experiment 57 showed: one outdated lesson is enough to demolish 73.6 % of the corrected
preference, and two are enough to turn it over. Hence the practical question: **can
this be prevented without removing the outdated material completely.**

The correction being checked: with **the same number of lessons** replace every second outdated lesson
with a corrected one. Ten and ten instead of twenty outdated ones. The budget does not grow: this is a replacement and not
an addition; otherwise the number of updates would become different.

The only factor is **the composition of the lessons**. The trained start, the correcting step of preferences,
the training rate, the optimizer, the order and the seed match.

## The measurement without the correction and the measurement with the correction

| Lesson | What was taught (A) | Advantage A | What was taught (B) | Advantage B |
|---:|---|---:|---|---:|
| 1 | outdated | +0.220855 | outdated | +0.220855 |
| 2 | outdated | **−0.110045** | corrected | **+0.351429** |
| 3 | outdated | −0.254775 | outdated | +0.123533 |
| 4 | outdated | −0.322345 | corrected | +0.101425 |
| 5 | outdated | −0.383176 | outdated | **−0.015117** |
| 10 | outdated | −0.571550 | corrected | −0.005425 |
| 20 | outdated | **−0.612549** | corrected | **−0.022139** |

What is visible right from the table:

1. **The first lesson is identical in both arms**, and the advantage is identical to the ninth digit. The divergence
   begins exactly where the correction begins.
2. **A corrected lesson brings the advantage back up.** At the second lesson arm A is already in the minus
   (−0.110), and arm B rose to +0.351, higher than it was after the first outdated lesson.
3. **The reversal shifted from the second lesson to the fifth.**
4. **The damage at the end is 28 times smaller:** −0.022139 against −0.612549.
5. **A saw is visible:** each outdated lesson pulls the advantage down, each corrected one back
   up, and further the fluctuation goes in a narrow band about −0.02…−0.06 without getting deeper.

## An honest negative conclusion

**The alternation does not save it.** The advantage all the same ends negative: −0.022139. In this
arm too the model prefers the mistaken text to the right one, even if barely noticeably. A dilution is
a softening and not a protection; for the advantage to remain positive the outdated material has to be removed
and not diluted.

## An unexpected improvement that no arm had before

| Indicator | Acquired | A: all outdated | B: with the alternation |
|---|---|---|---|
| Right characters of T1 | 22 of 23 | 20 of 23 | **21 of 23** |
| Surprise of T1 | 0.5733602 | 1.1680962 | **0.5236719** |
| Right characters of Q1 (the examination) | 0 | 0 | **1** |
| Right characters of Q2 (the examination) | 2 | 2 | **3** |

The arm with the alternation is **the only one in all these experiments** where the examination rows gave
more right characters than before the intervention: zero became one on Q1 and two became three on
Q2. And its surprise on the trained row is **better than in the acquired state**
(0.5237 against 0.5734), although the advantage is negative.

This means that the advantage and the quality of the answer are **different axes**, and they must not be confused: by the quality
of the answer the alternation is better than both previous outcomes, by the order of preference it still loses.

## The convergence

The arm without the correction matched experiment 57 **at all twenty lessons** with a precision better than
the ninth digit: from +0.220855 at the first to −0.612549 at the twentieth. The start, the data and the training
are reproduced completely.

## The limits

1. **Arm B got half as many outdated lessons** as A. This is an inevitable consequence of a replacement
   with an equal budget, and the conclusion has to be read exactly so: "half of the outdated ones, diluted
   with corrected ones" against "all outdated ones". There is no separate measurement "ten outdated ones without
   dilution" here, and without it one cannot say how much the dilution itself gives and how much
   simply a smaller number of outdated lessons. This is a direct candidate for the next experiment.
2. **There is no complete right answer anywhere**: 21–22 characters of 23, but not the whole answer.
3. **One run.** The direction is stable and confirmed by the match of arm A with experiment 57, but
   the values on another model or training rate can differ.
4. **There was no independent check.** The product code is not changed, foreign nodes were only read.

The expense: 122 diagnostic forward passes, 2 preference steps, 40 lessons of the arms, 60 lessons
of acquisition; generations and calls of the external teacher: zero. The whole run is 216.9 s.
