# Experiment 116: an equal alternation of spoiling and correction does not return the row: it comes to a shelf at about minus 0.026 and crawls up seven times more slowly; but a repair after a long alternation wins back 90 per cent instead of 55

25 October 2026, the run `results-01`. The topic of the training is the documentation of C# code.
The trainable unit is the project's real Transformer with low-rank adapters.
The executor: Claude Opus 5 in Claude Code, the default model of the session.
The checker: an independent check was not performed.

execution_status: `COMPLETED`: the run went through completely, both built-in checks are clean.
learning_validity: `VALID_FOR_NAMED_UNIT`: the "before" is trained: from zero right characters of the answer to
22 of 23 over 60 lessons of acquisition.
hypothesis_status: `PARTIALLY_REFUTED`: the main prediction, on the band, missed, the prediction about
the fading came true, the prediction about the answer came true almost completely; the question of the card received
a direct answer, and on the way something larger than the question itself was found.

The raw files: [the summary](n63c-probe.json),
[a short window, 60 lessons](A_window_60/dose-curve.json),
[a long window, 160 lessons](B_window_160/dose-curve.json), [the course of the work](progress.log),
the card: [COLLISION-ALTERNATION-LONG-WINDOW-01](../../../../docs/plans/replanning-possible-diffs/experimets/cards/COLLISION-ALTERNATION-LONG-WINDOW-01.md).

## The first check of the card: the composition of the window from the labels of the lessons

Before any conclusions, as written in the card:

| Arm | Spoiled, for the first row | Correcting, for the same row | Spoiled, for the second | Correcting, for the same row | Filler |
|---|---:|---:|---:|---:|---:|
| **A, a window of 60 lessons** | 15 | 15 | 15 | 15 | 0 |
| **B, a window of 160 lessons** | **40** | **40** | **40** | **40** | **0** |

Exactly what is declared. Before the window both arms have 80 correcting lessons each, after the window 60 each.
There is not a single lesson of the filler in either arm: only the length of the window differs.

## The main yardstick: where the row ends up

| Moment | The advantage of the second row |
|---|---:|
| before the window, lesson 80 | **+0.164419** |
| the bottom of the pit, lesson 96 | −0.167547 |
| lesson 100 | −0.095476 |
| lesson 140 (the end of the short window) | −0.044101 |
| **lesson 240 (the end of the long window)** | **−0.026673** |

I declared a band of **+0.00…+0.12**. It came out **−0.026673**, **a miss**: the row stayed in minus.
The broad part of the prediction held (there is nothing close to a return to the level before the window), but
I set the concrete band wrongly, because I expected a continuation of the rise, and the rise ended.

## The form: this is a shelf and not a rise

The rise that experiment 115 saw between lessons 101 and 140 ends almost right after them.
After that the row stands still:

| A stretch of the window | Average | Spread (root mean square) |
|---|---:|---:|
| lessons 101–110 | −0.037149 | 0.016780 |
| lessons 111–140 | −0.043055 | 0.015744 |
| lessons 141–170 | −0.036742 | 0.006565 |
| lessons 171–200 | −0.032387 | 0.006321 |
| lessons 201–240 | −0.024042 | 0.006737 |

There is a movement, but a tiny one. A straight line drawn through lessons 111–240 gives a slope of
**+0.000202 per lesson**, that is **+0.026261 over all hundred and thirty lessons**, while the measure's own
swing is 0.011899. The rise is only twice as large as the swing: this is a slow real
drift and not a shelf in the strict sense, but not a continuation of the former rise either.

To understand the scale: at such a speed the row needs **about a hundred and thirty more lessons
of alternation just to reach zero**, and **about nine hundred and fifty to return to
the +0.164419 before the window**, almost six times more than the whole window of this experiment.

## The second prediction: the fading came true

| Stretch | Pairs to the second row | Change | Per pair |
|---|---:|---:|---:|
| lessons 81–100 (gaining the pit) | 5 | −0.259895 | **−0.051979** |
| lessons 101–140 | 10 | +0.051375 | **+0.005138** |
| lessons 141–180 | 10 | +0.009071 | +0.000907 |
| lessons 181–220 | 10 | +0.007581 | +0.000758 |
| lessons 221–240 | 5 | +0.000775 | +0.000155 |
| **lessons 141–240** | **25** | **+0.017428** | **+0.000697** |

I declared that the rise per pair in the second half of the window would be less than 0.005138 and not higher than
+0.0035. It came out **+0.000697**: the prediction came true, and with a margin, a slowdown of **7.4 times**.
Inside the second half the slowdown goes on to +0.000155 per pair by the end.

## The third prediction: the answer came true almost completely

I expected 21–22 right characters of 23 over the whole long window. The actual result over 160 lessons of the window: 22 characters
at 8 lessons, 21 at 150, **20 at two**, lessons 97 and 101, that is at the very bottom of the pit. Two lessons
of a hundred and sixty went beyond the declared band; the collapse that I feared did not happen.

## What I did not expect: a repair after a long alternation is twice as strong

This is larger than the question of the card itself.

| Arm | Pit | The rise over 60 lessons of repair | The share won back | The advantage at the end | The answer at the end |
|---|---:|---:|---:|---:|---:|
| the short window | 0.208519 | +0.113648 | **54.5 %** | +0.069547 | 22 of 23 |
| **the long window** | 0.191092 | **+0.172254** | **90.1 %** | **+0.145581** | 21 of 23 |

The repair is one and the same: sixty lessons of the right text of the first row. The pits are almost equal,
a difference of only 8 per cent. And 90 per cent is won back against 55, and the row ends twice as high.

I have three explanations, and **this run cannot separate them**:

1. in the long arm the model received a hundred more lessons altogether: this is a limitation recorded
   in the card in advance;
2. by the beginning of the repair the second row already stood on the shelf, and the repair did not have to fight
   a continuing fall, as in the short arm;
3. the first row in the long window received 40 correcting lessons instead of 15, and by the beginning
   of the repair was represented more strongly.

I call this a measured observation and not a mechanism. The separation is a separate experiment.

## Again a divergence of the advantage and the answer

The arm of the long window ended with an advantage twice as high (+0.145581 against +0.069547) and at the same time
with **a worse answer**: 21 right characters against 22. Over all sixty lessons of repair of the long
arm the answer held at 21 and did not rise to 22, while in the short arm it rose. This is
the seventh case in the thread when the advantage and the answer diverge (experiments 99, 100, 101, 102, 106, 109).

## The first and the fourth rows

| Row | The end of the short arm | The end of the long arm |
|---|---:|---:|
| the first, `Abs` | +0.165503 | +0.165540 |
| the fourth, `Negate` | −0.235324 | −0.175764 |

The first row came to one and the same point to the fourth digit, although the long
arm had a hundred lessons more. The fourth row ended higher in the long arm, although it was not
trained a single time in either arm.

## My predictions

| What I predicted | The declared bound | Actual | Outcome |
|---|---|---:|---|
| the advantage at lesson 240 | +0.00…+0.12 | **−0.026673** | **a miss**: the row stayed in minus |
| there will be no return to the level before the window | — | −0.0267 against +0.1644 | **came true** |
| the rise per pair in the second half | not higher than 0.0035 | **+0.000697** | **came true** with a margin |
| the answer over the whole window is 21–22 of 23 | — | 20 at two lessons of 160 | **came true almost completely** |

## What follows from this

1. **The answer to the question of the card is direct.** An equal alternation of spoiling and correction does not
   return the row. It raises it from the bottom of the pit (−0.1675) to a level of about −0.026 and there
   practically stops. An unextinguished part of the damage of about 0.19 of
   the advantage remains, and equal doses of a right and a wrong text do not remove it.
2. **The wordings of experiments 109–115 need no clarification.** I feared that "the window of the spoiling" stops being
   a spoiling after the first pairs; this is not so. The row in the window stays below zero
   and below the original level all the time, that is the window really keeps it damaged.
3. **For the product.** If the source of mistakes is not switched off but only diluted by an equal quantity
   of right examples, the row does not recover, it stabilizes in a damaged state. What cures is
   not a balance but a separate repair: the same sixty lessons of repair raised the row by 0.17.
   A transfer to the product is decided by Luba.
4. **A new open question, larger than the original one.** Why a repair after a long alternation
   wins back 90 per cent instead of 55 with an almost equal pit. Three candidates are named above;
   the next experiment in this thread must separate them, for example by equalizing the total number of lessons
   between the arms.
5. **For my work.** I again built the prediction of the band by extending a past trend, and again
   was wrong, exactly as with the asymptote in experiment 107. The rule that I add: **if a band
   is derived by extending a trend, first check on the past data that the trend is not fading.**
   There were data for this check: the rise between lessons 101 and 140 was already slowing down.

## The limits

1. **A long window changes the total number of lessons of the model too.** This run cannot separate "the effect of alternation" from
   "the effect of more training in general". This is the main limitation, and it
   was recorded in the card before the run.
2. **The drift on the shelf is small relative to the measure's own swing**: +0.0263 over 130 lessons
   against a swing of 0.0119. The conclusion "practically stopped" rests on this ratio
   and not on a strict equality to zero.
3. **One run per arm.**
4. **There is one form of the mistake**, a swap of the branches.
5. **The node records the right characters of the answer only for the first row.**
6. **There is one rate of the lessons, `3e-3`;** preference steps were not used. Experiments 87 and 97–99
   showed that the numbers are tied to the row and to the rate.
7. **There was no independent check.** The product code is not changed; the nodes of the former experiments were only
   read.

**The built-in checks.** The arm of the short window matched the arm "a dose of 15" of experiment 115 entirely:
2800 values, zero divergences: **the fifty-first exact reproduction in a row**. The first
hundred and forty lessons of both arms matched each other: 1960 values, zero divergences.

The expense (measured, the field `budget.scoringForwards`): 4054 diagnostic passes, 2 preference
steps, 500 lessons of the arms, 60 lessons of acquisition; generations and calls of the external
teacher: zero. The whole run took 2211.1 seconds.

> A note of 25.10.2026 (the executor), after experiment 117. The measurements of this report are right and
> reproduced byte for byte: the arm "a window of 160" matched entirely in experiment 117, 4200 values,
> zero divergences. What is clarified is **the label of the finding** and not the numbers. Experiment 117 set up an arm with
> the same short window and the same repair but with a hundred extra lessons of practice BEFORE the window:
> it won back 96.8 per cent of the pit. It and the arm "a window of 160" each had 240 lessons
> before the beginning of the repair with completely different contents, and they won back almost equally
> (96.8 and 90.1), while a model trained half as much won back 54.5. Therefore the phrase "a repair
> after a long alternation wins back 90 per cent instead of 55" should be read as **"the repair
> of a more trained model wins back 90–97 per cent instead of 55"**: the length of the window of alternation
> has nothing to do with the force of the repair. Of the three explanations named in the section "What I did not
> expect" the first was confirmed (the model received a hundred more lessons); the second (the shelf) and
> the third (the representation of the first row) are not needed to explain the finding.
>
> My argument from the section "The first and the fourth rows" is clarified there too: I read the equality of the first
> row in both arms (+0.165503 and +0.165540) as a saturation. This was a wrong
> reading: both arms had exactly 80 lessons of practice before the window. In experiment 117 with a hundred
> extra lessons the first row ended at +0.214131, that is it does not saturate.
