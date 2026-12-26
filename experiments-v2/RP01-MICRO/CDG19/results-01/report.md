# Experiment 93: the fork "the set or the affected row" was repeated on ten lessons of recovery too: a wide one is three times better for the set, a narrow one twice as good for the affected row

24 October 2026, the run `results-01`. The topic of the training is the documentation of C# code.
The trainable unit is the project's real Transformer with low-rank adapters.
The executor: Claude Opus 5 in Claude Code, the default model of the session.
The checker: an independent check was not performed.

execution_status: `COMPLETED`.
learning_validity: `VALID_FOR_NAMED_UNIT`: the "before" is trained: from zero right characters of the answer to
22 of 23 over 60 lessons of acquisition.
hypothesis_status: `SUPPORTED_FOR_NAMED_METRIC`: the prediction was declared in advance on **both**
quantities and came true on both: the affected row **+0.2251** (I expected +0.0…+0.3), the sum of the set
**+0.7090** (I expected above +0.5).

The raw files: [the summary](n63c-probe.json),
[a narrow recovery](A_narrow_recovery/dose-curve.json),
[a wide recovery](B_broad_recovery/dose-curve.json), [the work log](progress.log),
the card: [COLLISION-RECOVERY-BREADTH-01](../../../../docs/plans/replanning-possible-diffs/experimets/cards/COLLISION-RECOVERY-BREADTH-01.md).

## Both built-in checks are passed

All hundred lessons of arm A matched the arm "the portion and ten corrections" of experiment 92 **byte for byte
over all eleven fields**. The first ninety lessons of arms A and B matched each other, zero
divergences. The twenty-second exact reproduction in a row.

## The answer

The ten lessons of recovery in arm B were distributed as follows: 3 to the affected row, 3 to the near one, 2
to the middle one, 2 to the far one.

| Row | Reference | A: a narrow recovery | B: a wide one | Damage A | Damage B |
|---|---:|---:|---:|---:|---:|
| **`Abs` (affected)** | +0.8356 | **+0.5087** | +0.2251 | −0.327 | −0.611 |
| near | +0.1723 | +0.0171 | **+0.2283** | −0.155 | **+0.056** |
| middle | +0.3243 | +0.0440 | **+0.3425** | −0.280 | **+0.018** |
| far | −0.2692 | −0.3367 | **−0.0869** | −0.067 | **+0.182** |
| **the sum of the set** | **+1.0630** | **+0.2331** | **+0.7090** | −0.830 | **−0.354** |

Share of the advantage of the set kept: **21.9 %** with a narrow recovery against **66.7 %** with
a wide one, **three times more** with the same number of lessons.

## The fork did not disappear: being better on both quantities at once did not work out

| What we compare | Narrow | Wide | Which is better |
|---|---:|---:|---|
| the affected row | **+0.5087** | +0.2251 | **narrow, twice** |
| the sum of the set | +0.2331 | **+0.7090** | **wide, three times** |

This is **the third confirmation** of the fork found by experiment 84 and confirmed by experiment 85. It
is repeated here too, on a tiny budget of ten lessons, in the same form: what is good for the set
is bad for the affected row.

## But a wide recovery has something that a narrow one does not

All three outside rows came out **above their reference points** with a wide recovery:
+0.056, +0.018 and +0.182. That is, ten lessons not only cancelled the damage done to them by
the portion but also raised them above the original level.

With a narrow recovery all three stayed **in minus**: −0.155, −0.280, −0.067.

And three lessons were enough to pull the affected row out of −0.476 to **+0.225**, that
is after all across zero: this is exactly the symmetry "three lessons down, three up" that
experiment 92 found.

| Lesson | The advantage of the affected row | What it was trained on |
|---:|---:|---|
| 90 | −0.4759 | wrong, the bottom |
| 91 | −0.2157 | right, to the affected one |
| 92 | −0.1285 | to the near one |
| 95 | +0.0543 | right, to the affected one |
| 98 | +0.1775 | to the far one |
| 100 | +0.2251 | to the near one |

## What follows from here for the product

1. **The procedure after an incident depends on what is more valuable.** If the set is valuable, distribute
   the recovery widely: three times more kept advantage for the same count of lessons. If
   a particular affected row is valuable, narrowly: its return is twice as good.
2. **A wide recovery is a reasonable default choice.** It pulls the affected row
   out of minus (from −0.476 to +0.225) and leads all outside rows above their
   reference points. A narrow one repairs one and leaves three damaged.
3. **Ten lessons are enough in both cases** for the affected row to stop preferring
   the mistake. The difference is at what price.
4. **The fork is stable.** It showed itself on a budget of 120 lessons (experiment 84), on 80 (experiment
   85) and now on 10. Looking for a distribution that wins on both quantities is senseless:
   experiment 85 already showed this, and here it is confirmed for the third time.

## The limits

1. **One run per arm.**
2. **There is one length of the recovery**, ten lessons; **one size of the portion**, ten lessons.
3. **The check set is complete and coincides with the measured one**: a wide recovery here is
   an upper estimate of the method. In life a set is incomplete.
4. **The sum of the set counts four rows with an equal weight**, although three of them were almost
   not trained before the portion. The same reservation as in experiments 84 and 85: with weights by importance the conclusion
   would shift towards a narrow recovery.
5. **There is one affected row**, `Abs`. Experiment 87 showed that the numbers depend on the row.
6. **The advantage is measured** and not the overall quality of the model.
7. **There was no independent check.** The product code is not changed; the nodes of the former experiments were only
   read.
8. **The named summary panel lists three rows out of four**, a legacy of the former nodes.
   The readings of the fourth one are there completely in the arrays `arms[*].afterDpo` and `arms[*].afterSft`,
   all numbers of this report are taken from there.

The expense (measured, the field `budget.scoringForwards`): 1654 diagnostic passes, 2 preference
steps, 200 lessons of the arms, 60 lessons of acquisition; generations and calls of the external
teacher: zero.
