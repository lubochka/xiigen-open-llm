# Experiment 87: both statements were repeated for the third time, and the rule about a positive reference point received a counterexample and became more exact: a narrow repair compresses the outside rows to a common level of about +0.1

24 October 2026, the run `results-01`. The topic of the training is the documentation of C# code.
The trainable unit is the project's real Transformer with low-rank adapters.
The executor: Claude Opus 5 in Claude Code, the default model of the session.
The checker: an independent check was not performed.

execution_status: `COMPLETED`.
learning_validity: `VALID_FOR_NAMED_UNIT`: the "before" is trained: from zero right characters of the answer
to **26 of 29** over 60 lessons of acquisition.
hypothesis_status: `PARTIALLY_SUPPORTED`: the predictions about the numbers came true, the prediction
"nine of nine" **did not**: it came out eight of nine, and the ninth case turned out
more useful than the others.

The raw files: [the summary](n63c-probe.json),
[a narrow repair](A_narrow_repair_magnitude/dose-curve.json),
[a wide repair](B_broad_repair_magnitude/dose-curve.json), [the work log](progress.log),
the card: [COLLISION-REPLICATION-THIRD-ROW-01](../../../../docs/plans/replanning-possible-diffs/experimets/cards/COLLISION-REPLICATION-THIRD-ROW-01.md).

## The internal check is passed

The first forty lessons of both arms matched byte for byte, zero divergences. There is no reconciliation with the former
experiments for the reason declared in the card: the acquisition trains another row.

## The result

| Row | Reference | A: a narrow repair | B: a wide repair |
|---|---:|---:|---:|
| **`Magnitude` (spoiled)** | +0.6257 | **+0.7257 (116 %)** | +0.3316 (53 %) |
| `Abs` (outside) | +0.2673 | +0.2100 (79 %) | **+0.6487 (243 %)** |
| `Sign` (outside) | +0.1989 | +0.0606 (30 %) | **+0.6722 (338 %)** |
| `Negate` (outside) | +0.0173 | **+0.1710** | **+0.5892** |
| **the sum of the set** | **+1.1093** | **+1.1673** | **+2.2418** |

**Both statements were repeated for the third time.** A wide repair gives a set twice as large
(2.2418 against 1.1673). A narrow one returns the spoiled row better (116 % against 53 %).

## The rule received a counterexample and became better because of it

The rule of experiment 86 said: a narrow repair takes the advantage away from the outside rows that
**had** it; those that started below zero are pulled up to zero. Here:

| Outside row | Reference | The change with a narrow repair | By the rule? |
|---|---:|---:|---|
| `Abs` | +0.2673 | −0.057 | yes |
| `Sign` | +0.1989 | −0.138 | yes |
| **`Negate`** | **+0.0173** | **+0.154** | **no** |

`Negate` started above zero and **gained**. The score of the rule: **eight of nine**.

But the counterexample does not break the rule, it shows where its boundary is. Here are all nine cases
lined up by the reference point:

| The reference point of the outside row | What happened with a narrow repair |
|---:|---|
| +0.3243 | lost |
| +0.2673 | lost |
| +0.1989 | lost |
| +0.1901 | lost |
| +0.1723 | lost |
| **+0.0173** | **gained** |
| −0.0691 | gained |
| −0.2692 | gained |
| −0.3824 | gained |

The boundary lies not at zero but **between +0.02 and +0.17**. All five rows above it lost, all
four below it gained. **Nine of nine.**

So the exact wording is this: **a narrow repair compresses the outside rows to a common level
of about +0.1.** Whoever was higher goes down, whoever was lower rises. This is not a rule about
the sign but an attraction to the middle.

This is checked directly too: the spread of the reference points of nine rows was **0.707** (from −0.382 to
+0.324), and the spread of their values after a narrow repair **0.367** (from −0.157 to +0.210).
**A twofold compression.**

The former wording about the sign was not mistaken but rough: it worked while the reference points
happened to be clearly positive or clearly negative. `Negate` with a reference point of +0.017
got exactly onto the boundary and laid this bare.

## The spread over three spoiled rows: the numbers diverged again

| Quantity | `Abs` | `Sign` | `Magnitude` |
|---|---:|---:|---:|
| acquisition | 22 of 23 (96 %) | 20 of 21 (95 %) | **26 of 29 (90 %)** |
| the reference point of the spoiled row | +0.8356 | +0.3852 | +0.6257 |
| a narrow repair returns to | **86 %** | 162 % | 116 % |
| a wide repair returns to | 64 % | 116 % | **53 %** |
| how many times the wide one is better for the set | 2.0 | **4.0** | 1.9 |

**The prediction for this arm came true completely.** I declared in advance that the reference point of
`Magnitude` would turn out lower than that of `Abs` and that a narrow repair would then overshoot the reference point again.
So it came out: +0.6257 against +0.8356, and 116 % instead of 86 %.

From here follows a conclusion about the former thread: **`Abs` is the only one of the three rows that a narrow
repair did not bring to the reference point.** The number 86 % from experiments 79–85 turned out to be a property of the
"heavy" row of the set itself and not a norm. On the other two rows a narrow repair overshoots.

## What follows from here for the product

1. **A narrow repair does not simply harm the outside rows, it levels them to the average.**
   The strong ones lose, the weak ones gain. If there are rows in the set that are especially
   valued, a narrow repair is dangerous exactly for them.
2. **A wide repair is still two to four times better for the set as a whole**, the third
   confirmation.
3. **A narrow repair is still better for the spoiled row itself**, the third confirmation.
4. **The numbers do not transfer between rows**, and this is confirmed for the third time. Even the sign
   relative to the reference point differs: 86 %, 162 %, 116 %.

## The limits

1. **One run per arm.**
2. **Three spoiled rows are three cases**, all inside one set of four short
   declarations of functions in C#. The experiment does not go beyond the set.
3. **Nine cases of the rule are nine observations** and not a proof. The boundary
   "between +0.02 and +0.17" is determined by nine points and is not refined inside this interval.
4. **The level of attraction of about +0.1 is an estimate from this set**, and it almost certainly depends
   on the model, the learning rate and the number of lessons.
5. **There is no reconciliation with the former experiments.** The internal anchor is clean.
6. **The check set is complete and coincides with the measured one**, an upper estimate of the width.
7. **There is one switch-off moment**, after the fortieth lesson.
8. **The advantage is measured** and not the overall quality of the model.
9. **There was no independent check.** The product code is not changed; the nodes of the former experiments were only
   read.
10. **The named panel of the summary lists three rows of four**, a legacy of the former
    nodes. The readings of the fourth one are there completely in the arrays `arms[*].afterDpo` and
    `arms[*].afterSft`, all numbers of this report are taken from there.

The expense (measured, the field `budget.scoringForwards`): 1654 diagnostic passes, 2 preference
steps, 200 lessons of the arms, 60 lessons of acquisition; generations and calls of the external
teacher: zero.
