# Experiment 86: the mechanisms of the thread were repeated on another spoiled row, and the numbers were not; and one statement had to be clarified, and it was worded too widely on the old row too

24 October 2026, the run `results-01`. The topic of the training is the documentation of C# code.
The trainable unit is the project's real Transformer with low-rank adapters.
The executor: Claude Opus 5 in Claude Code, the default model of the session.
The checker: an independent check was not performed.

execution_status: `COMPLETED`.
learning_validity: `VALID_FOR_NAMED_UNIT`: the "before" is trained: from zero right characters of the answer
to **20 of 21** over 60 lessons of acquisition.
hypothesis_status: `PARTIALLY_SUPPORTED`: two statements of three were repeated as they are,
the third one needed a clarification.

The raw files: [the summary](n63c-probe.json),
[a narrow repair](A_narrow_repair_sign/dose-curve.json),
[a wide repair](B_broad_repair_sign/dose-curve.json), [the work log](progress.log),
the card: [COLLISION-REPLICATION-OTHER-ROW-01](../../../../docs/plans/replanning-possible-diffs/experimets/cards/COLLISION-REPLICATION-OTHER-ROW-01.md).

## What was checked

Twenty-nine experiments in a row, from the 57th to the 85th, spoiled **one and the same row** `Abs`. All
conclusions of the thread stand on one case, and this was not named anywhere. Here `Sign`
became the spoiled one, and the formerly spoiled `Abs` an outside one.

The price is declared in the card in advance: **there is no reconciliation with experiment 73 here, and there cannot be one**,
the acquisition trains another row. Instead there is an internal anchor, and it worked: the first forty
lessons of both arms matched byte for byte, zero divergences.

## The first risk is removed: another row is trainable

The acquisition brought `Sign` to **20 right characters of 21**. For comparison, `Abs`
reached 22 of 23. Both are trainable but to a different level: this is the first evidence
that the rows are not equivalent.

## The result

| Row | Reference | A: a narrow repair | B: a wide repair |
|---|---:|---:|---:|
| **`Sign` (spoiled)** | +0.3852 | **+0.6222 (162 %)** | +0.4455 (116 %) |
| `Abs` (outside) | +0.1901 | +0.0029 (**2 %**) | **+0.7612 (400 %)** |
| `Magnitude` (outside) | −0.0691 | +0.0714 | +0.5496 |
| `Negate` (outside) | −0.3824 | −0.1569 | +0.4085 |
| **the sum of the set** | **+0.1238** | **+0.5395** | **+2.1648** |

## Three statements of the thread under check

| Statement | On `Abs` | On `Sign` | Outcome |
|---|---|---|---|
| a wide repair gives a substantially larger set | 2.13 against 1.05 (twice) | **2.16 against 0.54 (four times)** | **repeated** |
| a narrow repair returns the spoiled row better | 86 % against 64 % | **162 % against 116 %** | **repeated** |
| outside rows lose the advantage with a narrow repair | — | **1 of 3** lost | **not repeated as it is** |

## The clarification of the third statement, and an admission that it was too wide even before

With a narrow repair of `Sign` the outside rows behaved differently:

| Outside row | Reference | End | Change |
|---|---:|---:|---:|
| `Abs` | **+0,1901** | +0,0029 | **−0,187** |
| `Magnitude` | **−0,0691** | +0,0714 | **+0,140** |
| `Negate` | **−0,3824** | −0,1569 | **+0,226** |

The law is visible at once: **only the outside row that started above zero loses; those that
started below zero are pulled up to zero.**

And this is **not a peculiarity of the new row**. The same law lay in the data of the former thread, and I did not
name it. In experiment 79, with a narrow repair and the switching off after the fortieth lesson: the near one
+0.172 → +0.124 (lost), the middle one +0.324 → +0.160 (lost), the far one −0.269 → +0.043
(**gained**). Three cases on `Abs` and three on `Sign`, six of six follow one rule.

So the statement must be read as follows: **a narrow repair takes the advantage away from the outside rows
that had it.** My former wording "the outside ones lose the advantage" was wider than
the data.

## The main conclusion: the mechanisms transfer, the numbers do not

All numbers of the thread turned out to be a property of the row and not of the model:

| Quantity | On `Abs` | On `Sign` |
|---|---:|---:|
| the level of acquisition | 22 of 23 | 20 of 21 |
| the reference point of the spoiled row | +0.8356 | +0.3852 |
| the sum of the set at the reference point | +1.0630 | +0.1238 |
| a narrow repair returns the spoiled one to | **86 %** | **162 %** |
| a wide repair returns it to | **64 %** | **116 %** |
| how many times the wide one is better for the set | **2.0** | **4.0** |

On `Abs` a narrow repair **did not reach** the reference point, on `Sign` it **overshot** it. These are
different signs relative to the reference point and not different percentages. The prediction "a qualitative
repetition with a mismatch of the numbers" was confirmed completely, and the mismatch turned out
stronger than I expected.

The practical consequence: **not a single number from reports 57–85 may be carried over to another
row.** Only the directions transfer: a wide repair is better for the set, a narrow one for
the spoiled row itself, training one row takes away from those who have something to lose.

## As a by-product: the acquisition reaches the other rows unequally

The acquisition of `Sign` raised `Abs` to +0.190 but left `Magnitude` (−0.069) and `Negate`
(−0.382) below zero. In experiment 77 the acquisition of `Abs` raised `Magnitude` and `Sign` but did not
reach `Negate`. That is, the spreading of the benefit during training also depends on
which row is trained; this agrees with experiment 77 and clarifies it.

Separately: `Abs` as an outside row reached **+0.7612, that is 400 %
of its reference point**, with a wide repair, more than any other row. It looks like this row is the easiest for the model, which indirectly
explains why the thread received its most even results exactly on it.

## The limits

1. **One run per arm.**
2. **A repetition on one other row is two cases and not a sample.** It can
   refute the generality and cannot prove it. Six of six by the rule about
   a positive reference point is already more noticeable, but still inside one set.
3. **There is no reconciliation with the former experiments** for the reason declared in the card; instead of it
   there is an internal anchor, and it is clean.
4. **The absolute numbers are not comparable with experiments 57–85**, only the signs and the orders of the ratios. This is
   the main conclusion of the experiment.
5. **The check set is complete and coincides with the measured one**, an upper estimate of the width.
6. **There is one switch-off moment**, after the fortieth lesson.
7. **The advantage is measured** and not the overall quality of the model.
8. **There was no independent check.** The product code is not changed; the nodes of the former experiments were only
   read.
9. **The named summary panel lists three rows out of four**, a legacy of the former nodes.
   The readings of the fourth one are there completely in the arrays `arms[*].afterDpo` and `arms[*].afterSft`,
   all numbers of this report are taken from there.

The expense (measured, the field `budget.scoringForwards`): 1654 diagnostic passes, 2 preference
steps, 200 lessons of the arms, 60 lessons of acquisition; generations and calls of the external
teacher: zero.

> A note of 24.10.2026 (the executor), after experiment 87: the rule derived in this report,
> "only the outside row that started above zero loses", **received a counterexample and
> is clarified**. The third spoiled row gave a ninth case: `Negate` with a reference point of **+0.0173**
> started above zero and **gained** +0.154. The score of the rule in the former wording is eight of
> nine. The exact wording is different: **a narrow repair compresses the outside rows to a common
> level of about +0.1**; whoever was higher goes down, whoever was lower rises. With this
> boundary all nine cases fit without exceptions: five rows with a reference point from +0.17 to
> +0.32 lost, four with a reference point from −0.38 to +0.02 gained. A direct confirmation
> of the compression: the spread of the reference points is 0.707, the spread after a narrow repair 0.367, half of it.
> The former wording about the sign was not mistaken but rough. The original text is kept.
