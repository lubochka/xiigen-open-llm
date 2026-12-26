# Experiment 108: both mechanisms of repair transferred to another row exactly. The numbers diverged, but not where I predicted

24 October 2026, the run `results-01`. The topic of the training is the documentation of C# code.
The trainable unit is the project's real Transformer with low-rank adapters.
The executor: Claude Opus 5 in Claude Code, the default model of the session.
The checker: an independent check was not performed.

execution_status: `COMPLETED`.
learning_validity: `VALID_FOR_NAMED_UNIT`: the "before" is trained: from zero right characters of the answer to
26 of 29 over 60 lessons of acquisition on the row `Magnitude`.
hypothesis_status: `PARTIALLY_CONFIRMED`: two predictions of three came true exactly, the third
is refuted, and the cause is instructive: I chose an unfortunate quantity for the check.

The raw files: [the summary](n63c-probe.json),
[the repair by a repetition of a lesson](A_lessons_magnitude/dose-curve.json),
[the repair by preference steps](B_dpo_magnitude/repair-dpo.json) and
[its lessons of the spoiling](B_dpo_magnitude/dose-curve.json), [the course of the work](progress.log),
the card: [COLLISION-REPAIR-OTHER-ROW-01](../../../../docs/plans/replanning-possible-diffs/experimets/cards/COLLISION-REPAIR-OTHER-ROW-01.md).

## Both built-in checks are passed

**The first.** The phase of acquisition on the row `Magnitude` matched the phase of acquisition of experiment 87 at
all six points of the course: the losses 0.949601 / 0.035238 / 0.008089 / 0.003114 / 0.001640 /
0.001022 and the numbers of right characters 22 / 25 / 27 / 26 / 26 / 26 of 29, to the sixth digit,
zero divergences. The reproducibility holds when the affected row is changed too; the forty-second exact
reproduction in a row.

**The second.** The first hundred lessons of both arms matched each other: 1400 values are compared,
zero divergences. The forty-third in a row.

As declared in the card, there is no byte-for-byte comparison of the arms against the nodes of experiments 103–107 here:
the replacement of the row happens before the common phase of acquisition, and both arms follow another trajectory from
the first lesson.

## The main thing: both mechanisms transferred, and exactly

**A repetition of a lesson again comes to a shelf.**

| Block of ten applications | `Magnitude` | `Abs` (experiment 103) |
|---|---:|---:|
| the first | +0.307474 | +0.246964 |
| the second | +0.086422 | +0.128279 |
| the third | **+0.027569** | **+0.022810** |
| the fourth | **+0.009698** | **−0.001083** |
| the fifth | **+0.001078** | **−0.007389** |
| the sixth | **−0.003144** | **−0.006266** |

The same form down to details: a quick first ten, a sharp fading by the second, a shelf by the third
and going into minus by the sixth. The outcome of thirty lessons is +0.447593, of sixty +0.455225, a difference of
**0.0076** against the declared threshold "less than 0.05".

**The preference steps again do not run out of breath**, and on this row even more evenly.

| Block of ten steps | `Magnitude` | `Abs` (experiment 104) |
|---|---:|---:|
| the first | +0.042241 | +0.042621 |
| the second | +0.035557 | +0.052707 |
| the third | +0.032607 | +0.053868 |
| the fourth | +0.032171 | +0.052743 |
| the fifth | +0.032347 | +0.051396 |
| the sixth | **+0.033073** | +0.048393 |

All six tens are positive; the sixth is **93 per cent** of the second against the declared
threshold "not less than 60 per cent". On `Abs` this ratio was 92 per cent, practically the
same.

**The order of the mechanisms was kept**: over sixty applications a repetition of a lesson is ahead of the steps,
+0.4552 against +0.2341, exactly as on `Abs` (+0.3837 against +0.3021).

Three of three signs of the transfer are present. **The picture of the repair of experiments 103–107 is not tied to the row
`Abs`.**

## The numbers diverged, but I checked them with an unfortunate quantity

My second prediction said: the outcome of sixty lessons will differ from +0.3837 by more than
0.10. Actual: **+0.4552, a difference of 0.0716**. The prediction **is refuted**.

But the conclusion "the numbers do not transfer" does not suffer from this, my yardstick does. This is how
the other quantities diverge:

| Quantity | `Abs` | `Magnitude` | Divergence |
|---|---:|---:|---|
| the level before the spoiling | +0.9558 | **+0.6207** | 1.5 times |
| the depth of the pit | 0.9554 | **0.5946** | 1.6 times |
| the share of the pit won back by lessons | 40.1 % | **72.2 %** | 1.8 times |
| the share of the pit won back by steps | 31.6 % | **35.0 %** | close |
| the outcome of the steps over 60 applications | +0.3021 | **+0.2341** | by 22 % |

The final advantage after the lessons matched almost by accident: on this row **the pit is 1.6 times shallower
but is won back 1.8 times more fully**, and the two divergences almost cancelled each other. I chose
exactly the quantity in which they cancel.

The lesson is methodological, and it is the second such one in the thread in a row: in experiment 107 I took three averages for
a law, here I chose a summary quantity that hides a divergence. **A transfer of numbers must be checked
on the primary quantities, the depth of the pit and the share won back, and not on the final level.**

## The answer behaves differently, and this does not transfer either

| | `Abs` | `Magnitude` |
|---|---|---|
| characters before the spoiling | 22 of 23 | 27 of 29 |
| characters after the portion | **21, broke** | **27, not touched** |
| characters after the repair | 22, returned | **28, became better than before** |

On `Magnitude` the diluted spoiling **did not spoil the answer at all**, while on `Abs` it took away
one character. And the repair raised the answer **above the original level**: 28 of 29 against 27 before the spoiling.
This happened in both arms: in the repair by lessons by the 110th lesson, in the repair by steps at
**the 12th step**.

The explanation is most probably simple: both the lessons and the steps keep teaching the right text after
the damage is removed and teach the row further than its former state. This was not
measured directly, and I do not claim it.

The practical conclusion: **"a spoiling breaks the answer" is a property of the row and not a rule.** The thread saw
a breakage of the answer on `Abs` in experiments 100–106 and could have taken it for a general behaviour.

## My predictions

| What I predicted | The declared bound | Actual | Outcome |
|---|---|---:|---|
| a repetition of a lesson will come to a shelf | the outcome of 60 against 30 is less than 0.05 | **0.0076** | a hit |
| the steps will not run out of breath | all six tens are positive, the sixth ≥ 60 % of the second | **all six, 93 %** | a hit |
| the numbers will not transfer | the outcome of 60 lessons will differ from +0.3837 by more than 0.10 | **0.0716** | **a miss** |
| the order of the mechanisms will be kept | a repetition is ahead of the steps | **+0.4552 against +0.2341** | a hit |

## What follows from here for the product

1. **The whole line of the repair 103–107 transfers to another row.** The shelf of a repetition of a lesson,
   the evenness of the preference steps, the advantage of a repetition on a short horizon: everything
   was reproduced. The advice on the repair can be trusted as rules and not as observations on
   one example.
2. **The absolute numbers still must not be carried over**, and a transfer must be measured by the depth of the pit and
   the share won back: they diverged 1.6 and 1.8 times, while the final level matched almost
   by accident.
3. **How noticeable a damage is depends strongly on the row.** The same portion took away a character of the answer
   on one row and did not touch it at all on another. A damage "on the average over the
   set" must not be planned.
4. **A repair can leave a row better than it was.** On `Magnitude` the answer grew from 27 to 28
   characters of 29. This is not a reason to harm on purpose, but it means that stopping a repair exactly on
   reaching the former level is not an optimum.

## The limits

1. **One run per arm.**
2. **Two rows are two rows.** The transfer is shown on one pair; the third row (`Sign`) in
   the role of the affected one was not checked in the line of the repair.
3. **There is no byte-for-byte comparison of the arms against the nodes 103–107** by construction, as declared in advance.
   The acquisition against experiment 87 and the match of the arms with each other are checked.
4. **The absolute values are not directly comparable** with experiments 103–107: the length of the answer is different, 29
   characters against 23, and the level before the spoiling is different too.
5. **The explanation of the growth of the answer above the original level is a guess**, the experiment did not check it.
6. **The rate of the lessons is `3e-3`, the rate of the steps `1e-5`**; the difference of the mechanisms is mixed with the difference
   of the rates, as in all experiments from the 104th. Experiments 97–99 showed that the numbers are tied to the rate;
   this tie was not checked here.
7. **The right characters of the answer are counted with a hinted continuation.**
8. **There was no independent check.** The product code is not changed; the replacement of the row is carried over from
   the node of experiment 87 without changes, the nodes of the former experiments were only read.
9. **The named summary panel lists three rows out of four**, a legacy of the former nodes;
   after the replacement the names in it refer to the new roles. All numbers of the report are taken from the arrays
   `arms[*]`.

The expense (measured, the field `budget.scoringForwards`): 2614 diagnostic passes, 62 preference
steps, 260 lessons of the arms, 60 lessons of acquisition; generations and calls of the external
teacher: zero. The whole run took 2375.0 seconds.
