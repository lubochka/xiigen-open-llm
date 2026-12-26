# Experiment 67: the repaired model did not become more fragile, it became noticeably more resistant

23 October 2026, the run `results-01`. The topic of the training is the documentation of C# code.
The trainable unit is a real Transformer of the project with low-rank adapters.
The executor: Claude Opus 5 in Claude Code, the default model of the session.
The checker: an independent check was not performed.

execution_status: `COMPLETED`.
learning_validity: `VALID_FOR_NAMED_UNIT`: the "before" is really trained: from zero right
characters of the answer to 22 of 23 over 60 lessons of acquisition.
hypothesis_status: `REFUTED_FOR_NAMED_METRIC`: the hypothesis that the repair leaves
the model fragile was checked. It is **refuted**: on all three signs the second spoiling goes more slowly and
is shallower than the first.

The raw files: [the summary](n63c-probe.json), [the curve of continuous corruption](A_all_stale_30/dose-curve.json),
[the curve with the repair](B_repair_then_damage_again/dose-curve.json), [the course of the work](progress.log),
the card: [COLLISION-FRAGILITY-01](../../../../docs/plans/replanning-possible-diffs/experimets/cards/COLLISION-FRAGILITY-01.md).

## The question

Experiment 59 showed that a turned-over preference is repaired by three corrected lessons, but the margin
is restored only by half: +0.463 against the original +0.836. So after the repair the model is
in another state than it was. From here comes a practical question: **does it break faster now?**
If yes, the cycle "spoiling, repair" will not withstand repetitions, and one will have to roll back to a saved
point.

Thirty lessons in three blocks of ten: a spoiling, a repair, a spoiling again. Arm A goes all
thirty lessons with the outdated text and gives the curve of continuous spoiling.

## The built-in check is passed

The first ten lessons of the arms matched **to the sixth digit**: until the eleventh lesson they learn
one and the same and must match. The repair was reproduced too: by the twentieth lesson the advantage
of arm B was +0.463086, exactly as in experiment 59.

## The answer: not more fragile but more resistant

| Sign | The first spoiling | The second spoiling, after the repair |
|---|---|---|
| The advantage at the start of the block | +0.835611 | +0.463086 |
| **The lesson at which the advantage crossed zero** | **the second** | **the third** |
| How much of the margin the first lesson ate | 0.614756, **73.6 %** | 0.236714, **51.1 %** |
| The advantage after two lessons | **−0.110045** (already turned over) | **+0.015247** (still holds) |
| The depth after ten lessons | −0.571550 | **−0.486940** |

All three signs point in one direction, and this is **opposite** to the expectation. The repaired
model holds longer, loses a smaller share of the margin per lesson and does not fall as deep, although
it started from half the margin, which should have sped up the turnover and not slowed it down.

## The comparison with the continuous spoiling

By the thirtieth lesson the arm of continuous spoiling reached −0.661017, and the arm with the repair
−0.486940. That is, even after living through a full cycle "broken, repaired, broken again" the model
turned out **26 % less damaged** than the one that was simply being spoiled all this time.

## The quality of the answer and the examination

| State | Right characters of the trained row | Surprise | Examination 1 | Examination 2 |
|---|---|---:|---|---|
| acquired | 22 of 23 | 0.5734 | 0 of 29 | 2 of 21 |
| continuous spoiling | 20 of 23 | 1.2558 | 0 of 29 | **3 of 21** |
| a repair and a second spoiling | 20 of 23 | **1.0690** | **2 of 29** | 2 of 21 |

Both branches lost the right characters of the trained row equally, two each. But the surprise of the one
that went through the repair is better, and on the first examination row it gave **two right characters
where there were none in any state of any former experiment**. This is an observation and not
a proven transfer: the examination here is tiny.

## What this means in practice

The cycle "spoiling, repair" **withstands at least one repetition and leaves the model in a better
state than continuous spoiling**. A rollback to a saved point right after the first repair is not
obligatory. This removes the concern that this experiment was set up to check.

What the experiment does **not** say: that it will be so after three cycles too, and that the margin will ever
return to the original +0.836. The margin after the repair stayed half of the original one, and the second
spoiling spent it again.

## The limits

1. **One run per arm.** The direction is confirmed by three independent signs and by the
   match of the first ten lessons with experiment 59, but the sizes on another model may differ.
2. **One cycle of spoiling and repair.** The experiment does not answer what will happen after three.
3. **The starting margins of the two stretches of spoiling are different** (+0.836 and +0.463), so the absolute
   depths must not be compared directly. The main sign here is the share of the margin eaten per lesson,
   and it is in favour of the repaired model too.
4. **The retention of one pinned row is measured** and not the overall quality of the model.
5. **There was no independent check.** The product code is not changed; the nodes of experiments 57, 58 and 59
   were only read.

The expense: 162 diagnostic forward passes, 2 preference steps, 60 lessons of the arms, 60 lessons
of acquisition; generations and calls of the external teacher: zero. The whole run took 223.5 s.
