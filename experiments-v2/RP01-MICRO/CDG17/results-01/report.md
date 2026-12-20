# Experiment 91: the same ten bad lessons do twice as much harm if they stand at the end; three lessons are enough for a trained row to go into minus

24 October 2026, the run `results-01`. The topic of the training is the documentation of C# code.
The trained unit is a real Transformer of the project with low-rank adapters.
The executor: Claude Opus 5 in Claude Code, the default model of the session.
The checker: an independent check was not performed.

execution_status: `COMPLETED`.
learning_validity: `VALID_FOR_NAMED_UNIT`: the "before" is trained: from zero right characters of the answer to
22 of 23 over 60 lessons of acquisition.
hypothesis_status: `SUPPORTED_FOR_NAMED_METRIC`: the prediction was declared in advance ("the damage is
worse than −0.9, the final advantage is in minus at about −0.1…−0.3") and was confirmed: the damage is **−1.3124**,
the final advantage **−0.4768**.

The raw files: [the summary](n63c-probe.json),
[one bad lesson at the end](A_single_bad_at_end/dose-curve.json),
[ten bad lessons at the end](B_ten_bad_at_end/dose-curve.json), [the course of the work](progress.log),
the card: [COLLISION-BAD-BATCH-AT-END-01](../../../../docs/plans/replanning-possible-diffs/experimets/cards/COLLISION-BAD-BATCH-AT-END-01.md).

## The built-in check is passed

All hundred lessons of arm A matched the arm "the bad lesson is last" of experiment 90 **byte for byte over all
eleven fields**. The twentieth exact reproduction in a row.

## The answer: this is the worst case of the whole thread

| Row | Reference | A: 1 bad at the end | B: 10 bad at the end | Damage A | Damage B |
|---|---:|---:|---:|---:|---:|
| **`Abs` (affected)** | +0.8356 | +0.6611 | **−0.4768** | −0.175 | **−1.312** |
| near | +0.1723 | +0.1495 | −0.0871 | −0.023 | −0.260 |
| middle | +0.3243 | +0.1627 | +0.3114 | −0.162 | −0.013 |
| far | −0.2692 | −0.2793 | −0.3350 | −0.010 | −0.066 |
| **the sum of the set** | **+1.0630** | **+0.6941** | **−0.5875** | −0.369 | **−1.651** |

Kept of the advantage of the set: **−55.3 %**. Worse than in any former experiment of the thread.

## The main thing: the placement decides and not the quantity

The comparison here is **exact** and not approximate. In experiment 89 the arm with the tenth share had
exactly **10 spoiled and 90 right** lessons, as many as here. Only
their placement differs.

| The same 10 bad and 90 right lessons | The damage to the affected row |
|---|---:|
| spread out, one every ten | **−0.7036** |
| **in a row at the very end** | **−1.3124** |

**A rearrangement of the lessons alone doubles the damage** (1.87 times), with a completely identical
composition of the stream.

The full scale of harm, everything on the same row and the same reference point:

| The placement of the contamination | Damage |
|---|---:|
| one lesson at the beginning | −0.108 |
| one lesson at the end | −0.175 |
| ten spread out | −0.704 |
| fifty spread out | −0.772 |
| **ten in a row at the end** | **−1.312** |

Ten bad lessons at the end are more harmful than **fifty** spread out, 1.7 times.

## Three lessons are enough for a trained row to go into minus

| Lesson | The advantage of the affected row | What was taught |
|---:|---:|---|
| 90 | +0.9641 | the right text |
| 91 | +0.6664 | the wrong one |
| 92 | +0.2752 | the wrong one |
| **93** | **−0.0029** | the wrong one |
| 95 | −0.3229 | the wrong one |
| 97 | −0.4304 | the wrong one |
| 100 | −0.4768 | the wrong one |

The row entered the blow with a margin of **+0.9641**, above its reference point, after ninety
corrections. **The third bad lesson in a row already moves it into minus**, that is the model
begins to prefer the wrong text. Further the fall slows down: from the 93rd to the 100th lesson
only 0.47 more is lost.

## This corrects the reading of experiment 89

Experiment 89 found "a saturation curve": 1 lesson gives 14 % of the damage, 10 lessons 91 %, 50 lessons 100 %.
From this one could conclude that the harm has a ceiling of about −0.77.

**There is no ceiling.** The saturation in experiment 89 was not a limit of the destruction but **an equilibrium between
the spoiling and the repair**: the lessons stood spread out, and corrections had time to wedge in
between them. Remove the corrections, and the same ten lessons lead the row to −1.31, that is
70 % deeper than the "ceiling".

## What follows from here for the product

1. **The placement of the contamination is more important than its quantity.** Ten bad documents in a row
   are more harmful than fifty spread out.
2. **The most dangerous thing is a portion of contamination right before the rollout.** This is the only
   configuration in the whole thread where the set goes into a deep minus.
3. **Three bad documents in a row on one topic are already enough** for a well trained
   row to begin to prefer the mistake.
4. **There is no ceiling of harm.** Any estimate "it will not get worse" is wrong if it is received with
   a mixed stream.
5. **Hence a practical rule:** what matters is not the share of contamination in the sample but whether there were
   spoiled documents in a row at the end of the training, and whether a right
   further training went after them.

## The limits

1. **One run per arm.**
2. **Two sizes of the portion are checked** (one and ten) and not a curve.
3. **The portion stands right at the end.** The case "a portion at the end, then a little further training" was not
   checked, although it is practically important and suggests itself as the next one.
4. **The advantage is measured right after the last lesson**, without a pause: this is what the state looks like at
   the moment of the rollout.
5. **There is one affected row**, `Abs`. Experiment 87 showed that the numbers depend on the row.
6. **The advantage is measured** and not the overall quality of the model.
7. **There was no independent check.** The product code is not changed; the nodes of the former experiments were only
   read.
8. **The named panel of the summary lists three rows of four**, a legacy of the former nodes.
   The readings of the fourth one are there completely in the arrays `arms[*].afterDpo` and `arms[*].afterSft`,
   all numbers of this report are taken from there.

The expense (measured, the field `budget.scoringForwards`): 1654 diagnostic passes, 2 preference
steps, 200 lessons of the arms, 60 lessons of acquisition; generations and calls of the external
teacher: zero.

> A note of 24.10.2026 (the executor), after experiment 92: the limit named here, "a portion at
> the end, then a little further training", **is closed**. Experiment 92 moved the same portion ten
> lessons back, so that ten right lessons went after it. The damage to the affected row
> fell from **−1.3124** to **−0.3269**, that is **75 % of the damage is removed**, and the row itself
> returns from −0.4768 to **+0.5087**. The fall and the rise go at a close speed: three
> bad lessons in a row lead into minus, three right ones in a row return into plus. This does not
> cancel the conclusion of this report (the worst case stays the worst) but means that it
> comes only at a rollout **right** after the portion. Separately: the pause cures the affected row
> partly at the expense of the neighbours, the middle row lost from it. The original text is kept.

> A note of 24.10.2026 (the executor), after experiment 97: the conclusion about the crossing of zero by the affected
> row **is narrowed to the learning rate 3e-3**, at which all experiments of the thread from the 57th to
> the 96th went. Experiment 97 repeated the same spoiling at a rate ten times lower: the affected row
> **never went into minus**, the bottom after the portion was **+0.1810** instead of −0.4759, with
> practically the same level before the portion (+0.9433 against +0.9558). The damage
> decreased only 1.9 times, that is sharply sublinearly, but this was enough
> for the crossing of zero not to happen. The numbers of this report stay true for
> their rate and comparable with other experiments of the thread, but the wording "the model begins
> to prefer the wrong text" must be read as referring to the rate 3e-3. The original
> text is kept.
