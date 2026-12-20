# Experiment 92: ten right lessons after a spoiled portion are enough to remove three quarters of the damage, and as many lessons as there were bad ones return the row into plus

24 October 2026, the run `results-01`. The topic of the training is the documentation of C# code.
The trained unit is a real Transformer of the project with low-rank adapters.
The executor: Claude Opus 5 in Claude Code, the default model of the session.
The checker: an independent check was not performed.

execution_status: `COMPLETED`.
learning_validity: `VALID_FOR_NAMED_UNIT`: the "before" is trained: from zero right characters of the answer to
22 of 23 over 60 lessons of acquisition.
hypothesis_status: `PARTIALLY_SUPPORTED`: the direction is guessed (the row returned into plus),
the size is **underestimated**: I expected +0.05…+0.40, it came out **+0.5087**.

The raw files: [the summary](n63c-probe.json),
[the portion at the very end](A_batch_at_very_end/dose-curve.json),
[the portion and ten corrections](B_batch_then_ten_fixes/dose-curve.json),
[the course of the work](progress.log),
the card: [COLLISION-POST-BATCH-RECOVERY-01](../../../../docs/plans/replanning-possible-diffs/experimets/cards/COLLISION-POST-BATCH-RECOVERY-01.md).

## Both built-in checks are passed

All hundred lessons of arm A matched the arm "ten bad at the end" of experiment 91 **byte for byte over all
eleven fields**. The first eighty lessons of arms A and B matched each other, zero
divergences. The twenty-first exact reproduction in a row.

## The answer

| Row | Reference | A: without a pause | B: +10 corrections | Damage A | Damage B |
|---|---:|---:|---:|---:|---:|
| **`Abs` (affected)** | +0.8356 | **−0.4768** | **+0.5087** | −1.312 | **−0.327** |
| near | +0.1723 | −0.0871 | +0.0171 | −0.260 | −0.155 |
| middle | +0.3243 | +0.3114 | +0.0440 | −0.013 | −0.280 |
| far | −0.2692 | −0.3350 | −0.3367 | −0.066 | −0.067 |
| **the sum of the set** | **+1.0630** | **−0.5875** | **+0.2331** | −1.651 | −0.830 |

**Ten right lessons remove 75 % of the damage** to the affected row: from −1.3124 to −0.3269.
The set moves from −55.3 % to +21.9 %.

I predicted a return to +0.05…+0.40. It came out **+0.5087**, better than I expected.

## Symmetry: three lessons down, three lessons up

| Lesson | The advantage of the affected row | What was taught |
|---:|---:|---|
| 80 | +0.9558 | right |
| **83** | **−0.0008** | wrong, **went into minus** |
| 86 | −0.4164 | wrong |
| 90 | −0.4759 | wrong, the bottom |
| 91 | −0.2157 | right |
| **93** | **+0.1515** | right, **returned into plus** |
| 96 | +0.3687 | right |
| 100 | +0.5087 | right |

The row needed **three bad lessons in a row** to go into minus (experiment 91 already saw this)
and exactly **three right ones in a row** to return. The fall and the rise go at a close
speed, and this makes the rule of operation simple.

## The working rule that follows from this

**As many right lessons as there were bad ones remove three quarters of the damage and
return the row into plus.** Ten for ten, and the row rises from −0.476 to +0.509.

But the return is **incomplete**: +0.5087 against the reference point of +0.8356, that is **61 %**. To come up to
the reference point noticeably more lessons are needed: experiment 90 showed that ninety-nine corrections
win back 82 % of the blow from one lesson.

## What this pause costs the outside rows

| Outside row | The damage without a pause | The damage with a pause |
|---|---:|---:|
| near | −0.260 | **−0.155** (better) |
| middle | −0.013 | **−0.280** (worse) |
| far | −0.066 | −0.067 |

The middle row **lost** from the pause: ten corrections go to the affected row, and this
compresses the others to the average level, the same attraction that experiment 87 measured. That
is, the pause cures the affected row partly at the expense of the neighbours.

## What follows from here for the product

1. **After a suspicious portion one must run about as many right lessons
   as there were suspicious ones.** This removes three quarters of the damage and leads the row out of
   minus.
2. **This is cheap.** Ten lessons are seconds of work, and the difference between −0.477 and +0.509
   is qualitative: the model stops preferring the mistake.
3. **But this is not a full recovery.** 39 % is left to the reference point. If the row is critical,
   a short pause is not enough.
4. **The pause helps the affected row and slightly harms the neighbours.** If the set as a whole is important,
   the corrections after the portion are worth distributing widely, as experiment 83 showed.

## The limits

1. **One run per arm.**
2. **One length of the pause is checked**, ten lessons. How many are needed for a full return
   the experiment does not say; it is known only that ninety-nine lessons give 82 % (experiment 90).
3. **A portion of one size**, ten lessons. The rule "as many as there were bad ones"
   is derived from one point and was not checked on other sizes.
4. **The corrections go only to the affected row.** Experiment 83 showed that a wide repair behaves
   differently; it was not checked here.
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

> A note of 24.10.2026 (the executor), after experiment 93: the limit named here, that the corrections
> go only to the affected row, **is closed**. Experiment 93 distributed the same ten lessons
> of recovery in a circle over all four rows of the set. The affected row came out at **+0.2251**
> instead of +0.5087, that is a narrow recovery is **twice as good** for it; but the sum of the set
> was **+0.7090** against +0.2331, that is a wide one is **three times better** for the set. All three
> outside rows rose **above their reference points** at the wide recovery, while
> here they stayed in minus. The price noted in this report, that the middle row
> lost from the narrow pause, is confirmed and explained: this is the same fork "the set or the affected
> row" from experiments 84 and 85, now shown on a budget of ten lessons too. The original
> text is kept.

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

> A note of 24.10.2026 (the executor), after experiment 100: the symmetry "as many lessons up
> as down" found here **is narrowed to the first ten lessons of repair**. Experiment 100
> extended a narrow repair from ten lessons to twenty at the same rate 3e-3 and measured:
> the first ten lessons gave +0.9846, the second ten only +0.1278, that is seven and a
> half times less. Over twenty lessons 77.7 % of the pit is won back; the former ceiling of
> +0.9558 the repair did not reach (the end is +0.6365). So the return of the repair decreases sharply, and the plan
> "let us finish it with ten more lessons" does not work. The original text is kept.
