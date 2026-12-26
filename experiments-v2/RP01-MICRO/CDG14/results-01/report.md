# Experiment 88: there is no threshold of safety: a tenth share of contamination does 91 % of the same damage to the spoiled row as a half

24 October 2026, the run `results-01`. The topic of the training is the documentation of C# code.
The trainable unit is the project's real Transformer with low-rank adapters.
The executor: Claude Opus 5 in Claude Code, the default model of the session.
The checker: an independent check was not performed.

execution_status: `COMPLETED`.
learning_validity: `VALID_FOR_NAMED_UNIT`: the "before" is trained: from zero right characters of the answer to
22 of 23 over 60 lessons of acquisition.
hypothesis_status: `REFUTED`: I predicted a threshold of safety, there is none.

The raw files: [the summary](n63c-probe.json),
[a half is contaminated](A_half_contaminated/dose-curve.json),
[a tenth is contaminated](B_tenth_contaminated/dose-curve.json), [the work log](progress.log),
the card: [COLLISION-CONTAMINATION-RATE-01](../../../../docs/plans/replanning-possible-diffs/experimets/cards/COLLISION-CONTAMINATION-RATE-01.md).

## What was checked

In all experiments of the thread from the 57th to the 87th exactly **half of the stream** was spoiled. This is convenient
for a measurement and unrealistic: in a real stream contamination is usually rare. The share never
changed and was never named in the limits.

## The built-in check is passed

All hundred lessons of arm A matched the arm of five cycles of experiment 73 **byte for byte over all ten
fields**. The anchor returned after two experiments where it could not be; this is the seventeenth exact
reproduction.

## The answer

| Row | Reference | A: 50 % of contamination | B: 10 % of contamination | Damage A | Damage B |
|---|---:|---:|---:|---:|---:|
| **`Abs` (spoiled)** | +0.8356 | +0.0640 | +0.1320 | **−0.772** | **−0.704** |
| near | +0.1723 | +0.0329 | +0.2092 | −0.139 | **+0.037** |
| middle | +0.3243 | −0.0505 | +0.2453 | −0.375 | −0.079 |
| far | −0.2692 | −0.2521 | −0.3328 | +0.017 | −0.064 |
| **the sum of the set** | **+1.0630** | **−0.2058** | **+0.2537** | **−1.269** | **−0.809** |

**The share fell by a factor of 5. The damage to the set fell only by a factor of 1.6.**

I predicted that at a tenth share the sum would stay above +0.8. It came out **+0.254**. There is no
threshold of safety.

## The main number: the damage to the spoiled row almost does not depend on the share

| The share of contamination | Spoiled lessons | The damage to the spoiled row |
|---:|---:|---:|
| 50 % | 50 | −0,7716 |
| **10 %** | **10** | **−0,7036** |

**Ten spoiled lessons do 91 % of the damage that fifty do.** Five times less
contamination and almost the same result for the row it touches.

The explanation is simple and therefore comfortless: **ten lessons are already enough to learn
the wrong text.** Further lessons add little because there is almost nowhere to add.

## This conclusion is even stronger than it seems

The arm with the tenth share received **ninety** lessons of repair against fifty in the arm with
the half share, that is twice as much treatment. And still the spoiled row stayed
almost as destroyed. **A rare contamination is not only almost as harmful but also is not
cured by a doubled repair.**

## What happens to the outside rows

Here the share matters much more: the middle row suffered 4.7 times less, the near one did not suffer at all at
the tenth share. That is, **the spreading to the neighbours really is
diluted**, and the direct blow to the affected row is not.

The exception is the far row, which lost 0.064 at the tenth share and gained 0.017 at the half
share. This agrees with the attraction to the average level from experiment 87: in the arm with
the tenth share ninety lessons of repair go to one row, and the compression of the others is stronger.

## What follows from here for the product

1. **Contamination cannot be made harmless by dilution.** Lowering the share fivefold removes only a third
   of the damage to the set and removes almost nothing from the affected row.
2. **One must watch the fact of contamination and not its share.** No threshold below which one can
   stop worrying was found in this experiment.
3. **A rare contamination is more insidious than a frequent one:** it does almost the same damage and is
   much harder to notice: there is less of it in the stream and less in the metrics.
4. **Dilution helps only the neighbours**, and not even all of them. The row that the contamination
   touches is destroyed in any case.

## The limits

1. **One run per arm.**
2. **Two shares are checked and not a curve.** What happens at one per cent the experiment does not say.
   It cannot be excluded that a threshold exists somewhere below 10 %.
3. **The share and the form of the distribution are not separated**: batches of ten against an even one in
   ten. This was declared in the card in advance and done deliberately (an even
   distribution is the realistic case), but a separate experiment must separate them.
4. **The number of lessons is the same**, so the arm with the tenth share received more lessons
   of repair. This is unavoidable with an equal stream and, as shown above, makes the conclusion stronger
   and not weaker.
5. **There is one spoiled row**, `Abs`. Experiment 87 showed that the numbers depend on the row; only
   this row is checked here.
6. **The advantage is measured** and not the overall quality of the model.
7. **There was no independent check.** The product code is not changed; the nodes of the former experiments were only
   read.
8. **The named summary panel lists three rows out of four**, a legacy of the former nodes.
   The readings of the fourth one are there completely in the arrays `arms[*].afterDpo` and `arms[*].afterSft`,
   all numbers of this report are taken from there.

The expense (measured, the field `budget.scoringForwards`): 1654 diagnostic passes, 2 preference
steps, 200 lessons of the arms, 60 lessons of acquisition; generations and calls of the external
teacher: zero.

> A note of 24.10.2026 (the executor), after experiment 89: the wording of this report "there
> is no threshold of safety" must be read **more exactly**. Experiment 89 added a third point, **one**
> spoiled lesson, and received a damage to the affected row of **−0.1079**, that is **14 %** of
> the damage at fifty lessons. Together with the 91 % at ten lessons measured here this gives
> not a straight line but **a saturation curve**: between one lesson and ten the damage grows 6.5 times,
> between ten and fifty only by 10 %. So the destruction is finished at about
> the tenth spoiled lesson. The right wording: **there is no threshold at a tenth share
> because by ten lessons the destruction is already finished**; a safe zone exists and
> lies between one and ten spoiled lessons. The conclusion "one must watch the fact and not the
> share" is kept and is even strengthened: single spoiled documents on
> one topic must be counted and not percentages of the stream. The original text is kept.
