# Experiment 70: the fading is not cured by preference steps, and a model gone deaf responds to them three times more weakly than a damaged one

23 October 2026, the run `results-01`. The topic of the training is the documentation of C# code.
The trainable unit is a real Transformer of the project with low-rank adapters.
The executor: Claude Opus 5 in Claude Code, the default model of the session.
The checker: an independent check was not performed.

execution_status: `COMPLETED`.
learning_validity: `VALID_FOR_NAMED_UNIT`: the "before" is trained: from zero right characters of the answer to
22 of 23 over 60 lessons of acquisition.
hypothesis_status: `REFUTED_FOR_NAMED_METRIC`: what was checked is whether preference steps will bring
the sensitivity back to a model gone deaf. **They will not.**

The raw files: [the summary](n63c-probe.json),
[the damaged arm](A_damaged_then_preference/recalibration-curve.json),
[the arm gone deaf](B_numb_then_preference/recalibration-curve.json),
the curves of the lessons are in the same directories, [the log of the work](progress.log),
the card: [COLLISION-RECALIBRATION-01](../../../../docs/plans/replanning-possible-diffs/experimets/cards/COLLISION-RECALIBRATION-01.md).

## Two built-in checks are passed

The first ten lessons matched in both arms. The first **one hundred** lessons of the arm gone deaf matched
experiment 69 exactly. The fifth confirmation in a row of the byte-for-byte reproducibility.

## A direct answer: it is not cured

| Arm | Advantage after one hundred lessons | After ten preference steps | Change | Per step |
|---|---:|---:|---:|---:|
| **A, deeply damaged** | −0.758762 | −0.694412 | **+0.064350** | +0.0064 |
| **B, gone deaf** | +0.063970 | +0.083653 | **+0.019682** | **+0.0020** |

Both curves are strictly linear: each step adds one and the same tiny quantity, there is no
acceleration. The steps did not change the right characters of the answer in either arm: 20 of 23 in
the damaged one, 22 of 23 in the one gone deaf.

To bring the arm gone deaf back to the initial +0.836 at a pace of +0.0020 per step, one would need
about **380 preference steps**. This is not a mending but another way to spend the budget.

## A finding I did not expect: a model gone deaf is deaf to the instrument itself as well

The damaged arm responds to a preference step **3.3 times more strongly** than the one gone deaf:
+0.0064 against +0.0020 per step.

This is important. Until now the fading looked like a loss of sensitivity **to the lessons**, both
outdated and corrected. It turned out that it extends to the **preference steps** as well,
that is, to a completely different mechanism of training. So the matter is not in what exactly is fed to the
input: a model gone deaf responds worse to any influence that changes the preference.

## What this means in practice

1. **Preference steps do not restore a model gone deaf.** Not in ten steps, and, judging by
   the linear pace, not within a reasonable budget.
2. **After several cycles "pollution, cleaning" what remains is a rollback to a saved point.**
   No other instrument was found in this series.
3. **This cannot be caught by the answers.** The arm gone deaf outputs 22 characters of 23 all this time and
   a surprise of 0.5548, better than the acquired state. What has to be watched is exactly
   the advantage between the right and the mistaken text and not the quality of the answer.

## What the experiment does not say

Ten steps are a budget assigned in advance. The pace is linear over these ten points; whether it will come to
a saturation or speed up further is **not measured**. I give the estimate of 380 steps as a direct
recalculation of the current pace and not as a measured result, and one must not rest on it.

Other instruments of restoration, a larger training step, another pair of preferences, a repeated
acquisition, were not checked here.

## The limits

1. **One run per arm.**
2. **Ten preference steps** are a budget assigned in advance, not found by a search.
3. **The retention of one pinned row is measured** and not the overall quality of the model.
4. **There was no independent check.** The product code is not changed; the nodes of the former experiments were only
   read.

The expense: 482 diagnostic forward passes, 22 preference steps, 200 lessons of the arms, 60 lessons
of acquisition; generations and calls of the external teacher: zero. The whole run is 714.1 s.
