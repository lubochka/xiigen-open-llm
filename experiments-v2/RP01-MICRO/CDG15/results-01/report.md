# Experiment 89: the damage saturates: one spoiled lesson gives 14 % of the damage, ten already 91 %, fifty 100 %; and ninety-nine right lessons do not erase one bad one completely

24 October 2026, the run `results-01`. The topic of the training is the documentation of C# code.
The trained unit is a real Transformer of the project with low-rank adapters.
The executor: Claude Opus 5 in Claude Code, the default model of the session.
The checker: an independent check was not performed.

execution_status: `COMPLETED`.
learning_validity: `VALID_FOR_NAMED_UNIT`: the "before" is trained: from zero right characters of the answer to
22 of 23 over 60 lessons of acquisition.
hypothesis_status: `SUPPORTED_FOR_NAMED_METRIC`: the prediction was declared in advance
("the affected row will return above +0.6") and was confirmed: **+0.7277**.

The raw files: [the summary](n63c-probe.json),
[ten spoiled lessons](A_tenth_contaminated/dose-curve.json),
[one spoiled lesson](B_single_bad_lesson/dose-curve.json), [the course of the work](progress.log),
the card: [COLLISION-SINGLE-BAD-LESSON-01](../../../../docs/plans/replanning-possible-diffs/experimets/cards/COLLISION-SINGLE-BAD-LESSON-01.md).

## The built-in check is passed

All hundred lessons of arm A matched the arm of the tenth share of experiment 88 **byte for byte over all
eleven fields**. The eighteenth exact reproduction in a row.

## The answer

| Row | Reference | A: 10 spoiled | B: **1 spoiled** | Damage A | Damage B |
|---|---:|---:|---:|---:|---:|
| **`Abs` (affected)** | +0.8356 | +0.1320 | **+0.7277** | −0.704 | **−0.108** |
| near | +0.1723 | +0.2092 | +0.1344 | +0.037 | −0.038 |
| middle | +0.3243 | +0.2453 | +0.2823 | −0.079 | −0.042 |
| far | −0.2692 | −0.3328 | −0.3207 | −0.064 | −0.051 |
| **the sum of the set** | **+1.0630** | **+0.2537** | **+0.8238** | −0.809 | **−0.239** |

Kept of the advantage of the set: **23.9 %** with ten spoiled lessons against **77.5 %** with
one.

## The curve finally got a form: this is a saturation

| Spoiled lessons | The damage to the affected row | The share of the damage at fifty |
|---:|---:|---:|
| 50 | −0,7716 | **100 %** |
| 10 | −0,7036 | **91 %** |
| **1** | **−0,1079** | **14 %** |

Three points show **a saturation curve** and not a straight line. Between one lesson and ten the damage
grows **6.5 times**; between ten and fifty only by 10 %. That is, the destruction
**ends at about the tenth spoiled lesson**, and further there is nothing to add.

This specifies experiment 88, where I wrote "there is no threshold of safety". More exactly: **there is no threshold at
a tenth share because by ten lessons the destruction is already finished**. Lower on the curve
there is a safe zone, and it begins somewhere between one and ten spoiled lessons.

## Ninety-nine right lessons do not erase one bad one completely

The affected row returned to **87 %** of its reference point (+0.7277 of +0.8356). This is a lot, and
the prediction came true. But **the remainder of −0.108 did not go anywhere**, although the repair had
the largest possible head start: the bad lesson stood first, and after it ninety-nine
right ones went in a row without a single contradiction.

So even **one** spoiled document leaves a trace that an ordinary training
does not remove completely.

## What follows from here for the product

1. **One bad document is almost harmless, ten are already almost as bad as fifty.**
   The dangerous border lies between them and is closer to ones than to tens.
2. **The main task of supervision is not to allow an accumulation** and not to hold a share. The count goes by
   single spoiled documents on one and the same topic and not by per cents of the stream.
3. **There is no complete erasure.** Ninety-nine right lessons per one bad one
   leave 13 % of the damage. If a row is critical, a check is needed after any contamination and
   not a hope for further training.
4. **The neighbouring rows are almost not affected by one bad lesson** (from −0.038 to −0.051): this is
   exactly the weak compression to the average level that experiment 87 described.

## The limits

1. **One run per arm.**
2. **The spoiled lesson stood first**, the most favourable case for the repair. With a bad
   lesson at the end of the stream the result will almost certainly be worse; the experiment did not check this.
3. **Three points of a curve are three points.** Where exactly between one and ten lessons the
   border goes the experiment does not say.
4. **There is one affected row**, `Abs`. Experiment 87 showed that the numbers depend on the row.
5. **The advantage is measured** and not the overall quality of the model.
6. **There was no independent check.** The product code is not changed; the nodes of the former experiments were only
   read.
7. **The named panel of the summary lists three rows of four**, a legacy of the former nodes.
   The readings of the fourth one are there completely in the arrays `arms[*].afterDpo` and `arms[*].afterSft`,
   all numbers of this report are taken from there.

The expense (measured, the field `budget.scoringForwards`): 1654 diagnostic passes, 2 preference
steps, 200 lessons of the arms, 60 lessons of acquisition; generations and calls of the external
teacher: zero.

> A note of 24.10.2026 (the executor), after experiment 90: the wording of this report "one bad
> document is almost harmless" **must not be left without a reservation**. Experiment 90 measured the size
> of the blow itself: the same single lesson took **0.615 of the advantage** off the affected row, this is
> 80 % of what fifty such lessons do. The final −0.1079 came out only
> because ninety-nine corrections went after it and won back 82 % of what was inflicted.
> The right wording: **one bad document inflicts an almost full blow and becomes
> almost harmless only after a long right further training**. If a model is rolled out
> right after taking the data in, it gets −0.615 and not −0.108. Separately experiment 90 showed
> that a margin accumulated by a right training works as armour: from the state +0.9656 the same
> lesson took only 0.305, that is half as much. The original text is kept.

> A note of 24.10.2026 (the executor), after experiment 91: "the saturation curve" of this report must not be
> read as **a ceiling of harm**. Experiment 91 took exactly the same composition of the stream as measured here in
> the arm of the tenth share, 10 spoiled and 90 right lessons, and only moved
> the spoiled ones in a row to the end. The damage grew from **−0.7036** to **−1.3124**, that is 1.87
> times, and turned out worse than from fifty spoiled lessons spread out. So the saturation
> here was not a limit of the destruction but **an equilibrium between the spoiling and the repair**: the lessons
> stood spread out, and corrections were wedged between them. The right wording:
> there is no ceiling of harm, and the curve measured here describes a mixed stream but not
> a concentrated portion. The original text is kept.
