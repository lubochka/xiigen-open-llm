# Experiment 144: ten lessons gave as much as sixty: the dispute of the yardsticks did not take place, but a saturation of the dose was found

26 October 2026. The card
[COLLISION-REPAIR-MEASURE-ARBITRATION-01](../../../../docs/plans/replanning-possible-diffs/experimets/cards/COLLISION-REPAIR-MEASURE-ARBITRATION-01.md)
was written before the run and did not change after the run.

The experiment was conceived as a judge between two yardsticks. The thread measures the transfer of the repair in two ways:
by the share of right tokens (the discrete yardstick) and by the advantage (the average difference of the logarithms of the probabilities).
Experiment 141 showed that on a medium effect the discrete yardstick is consistent at 96.7% of the points and the advantage
at 56.2%. Experiment 142 checked both on a very large effect: both coped. Experiment 143 put
one and the same question to both and got opposite answers. What remained was a case that the
thread did not have: **an answer known in advance with a medium size of the effect**. In order to get it,
the dose of the direct training of the row Sign was reduced sixfold, from sixty lessons to ten.

The judging did not take place because the effect did not become medium. And exactly this turned out to be the finding.

## What came out instead of the plan

| What is compared | Sixty lessons of Sign (experiment 143) | Ten lessons of Sign (this experiment) |
|---|---:|---:|
| Average difference on the pair Sign, share of right tokens | +0.244340 | **+0.272443** |
| Ratio to the dose of sixty | 1.00 | **0.90** |
| What a strict proportion would give | — | 6.00 |

Ten lessons gave not a sixth part of the effect but **slightly more than all sixty**. The difference
between them is small, and I do not claim that ten lessons are better than sixty. I claim exactly what
is visible: **between ten and sixty lessons of direct training of this row the effect does not
grow**. It saturates at ten lessons or earlier; where exactly, this run does not know, because
there are no doses smaller than ten in it.

The prediction of the card rested on the estimate "with a linear dependence ten lessons will give about
+0.04, with a fading one less", and the band 0.01…0.12 was taken as covering both possibilities.
The reality turned out to be outside the band on the other side: not less but more than six times
more than the linear estimate. The card itself warned that the dependences in this instrument are not linear
and not monotonic, and that then the adjudication would turn out to be on the wrong scale. That is what happened.

## The built-in checks: all agreed

| Check | Declared in the card | Actually compared | Result |
|---|---|---|---|
| 1. The arm "zero" equals arm A of experiment 143 bit for bit | 11 020 values | 14 500 values | agreed |
| 2. Both arms are equal bit for bit up to lesson 185 | 7 030 values | 9 250 values | agreed |
| 3. Ten lessons of `corrected-sign` at the given places | 186, 197, 208, 219, 230, 246, 257, 268, 279, 290 | exactly these | agreed |
| 4. The composition of the stretch | 290 lessons, 120 of the stretch, 60 repair ones, 24 blocks | the same in both arms | agreed |

There are more compared values than declared, because I compared fifty quantities per lesson
(fourteen scalar fields plus three arrays of twelve pairs), and the card counted
thirty eight. This is a superset of what was declared, and it is entirely clean.

The first check is more important than the others: the arm "zero" reproduced arm A of experiment 143 **bit for bit on
all 14 500 values**. This means that the computation was not disturbed by anything from outside.
The boundary of the second check, lesson 186, was derived from the arithmetic of the schedule before the run, as in
experiment 143, and it agreed.

## The dispute of the yardsticks: both coped, so the dispute was not settled

| Part of the main prediction | Required | Came out | Result |
|---|---|---:|---|
| 1. The effect is medium | 0.01…0.12 | +0.272443 | did not come true |
| 2. The discrete yardstick copes | ≥ 90% | 100.0% | came true |
| 3. The advantage does not cope | < 90% | 100.0% | did not come true |

**The main prediction is refuted.** Of the rival ones two came true: "both yardsticks cope"
and "the effect is not medium". The instrument is not broken: all four built-in checks are clean, there are exactly ten
lessons with the label.

Both yardsticks put the arm "ten" higher at all 61 stopping points: the discrete one with an average
difference of +0.272443, the advantage with an average one of +0.420786. At the last lesson the arm "zero" gives 14
right tokens of 21, the arm "ten" gives 20 of 21.

This is the third case in a row when both yardsticks agree with an answer known in advance, and
the only known case of their divergence, experiment 141, remains unexplained. The card
named in advance what to look for then: "the failure of the advantage in experiment 141 gets another explanation, and
it has to be looked for". The card also pointed at a possible direction: experiment 141 compared two different
schedules, while here and in experiment 142 it is the dose of one and the same training. This is a hypothesis and not a conclusion
of this run.

## The cell of the name and the other eleven pairs

Three pairs with the name "Sign" (cell A of the card):

| Pair | Share of right tokens | Consistency | Advantage | Consistency |
|---|---:|---:|---:|---:|
| Sign | +0,272443 | 100,0% | +0,420786 | 100,0% |
| Signum | +0,175644 | 100,0% | +0,314872 | 100,0% |
| SignOf | +0,172131 | 100,0% | +0,048288 | 77,0% |
| over the cell | +0.206740 | — | +0.261315 | — |

All twelve pairs by the share of right tokens:

| Pair | Difference | Consistency |
|---|---:|---:|
| Sign | +0,272443 | 100,0% |
| Signum | +0,175644 | 100,0% |
| SignOf | +0,172131 | 100,0% |
| SignDouble | +0,163115 | 100,0% |
| Direction | +0,125445 | 96,7% |
| Polarity | +0,110164 | 96,7% |
| Orientation | +0,051803 | 55,7% |
| SignScale | +0,037101 | 44,3% |
| Scaled | +0,025410 | 52,5% |
| SignTwice | +0,018982 | 31,1% |
| Doubled | +0,013661 | 49,2% |
| Twice | +0,010354 | 37,7% |

The picture is the same as in experiment 143, and it is obtained with a dose six times smaller: at the top are the pairs with a name
similar to the trained one, at the bottom the pairs of the rule of doubling, which no arm is trained on. The pairs with
a consistency of about a half are pairs where there is in fact no difference: the sign of the verdict there
changes from point to point, and such a difference must not be considered an effect.

`SignDouble` stands separately: the name is similar, the rule is a different one, and it is the fourth by size with
a full consistency. This is one more observation in favour of the conclusion of experiment 143 about the weight of the name, but
it is obtained on the same thread and with the same instrument, therefore it is not an independent confirmation.

## What is firm and what is not

Firm:

1. The arm trained on Sign ten times is above the arm never trained on it, at all 61 stopping
   points by both yardsticks. The answer known in advance is confirmed.
2. The effect of ten lessons is not smaller than the effect of sixty (+0.272 against +0.244).
3. The computation is reproducible bit for bit: the arm "zero" matched arm A of experiment 143 completely.

Not firm and not directly proved:

1. **Where exactly the saturation sets in.** There are no doses between zero and ten in the run. The statement
   "it saturates at ten" means only "between ten and sixty there is no growth".
2. **Why ten gave slightly more than sixty.** The difference of +0.028 is small; I have no grounds
   to consider it real and not accidental. A plausible explanation: the arm "ten" got
   fifty lessons of Abs against sixty of the arm "zero", that is, less training on other material
   on top; the card declared this asymmetry in advance as one that cannot be removed. This
   run cannot check it.
3. **The dispute of the yardsticks.** Not resolved. Both yardsticks passed the third known answer in a row identically.

## The limitations of this run

All limitations of the card remain in force: the known answer sets only the sign of the difference and not its
size; there is one level of the dose; the arms differ not only in the dose of Sign but also in the number of lessons of Abs;
the adjudication includes one pair; there are 61 stopping points; there is one grain size of the block; the state
of the optimizer is common to the two trainers.

Additionally about this run:

- The field `declaredDeviationsFromCard` in the machine summary contains a wording from an earlier
  experiment of the thread, about a length of the interval of 35 against 23 lessons. This is not the factor of this experiment.
  The proof: the arms match bit for bit up to lesson 185 inclusive (9250 values), which with
  a different length of the interval could not have been, and they diverge exactly from lesson 186, the first lesson with
  the dose. The field is outdated, the factor is confirmed by checks 2 and 3.

## The cost of the run

| Indicator | Declared | Actually |
|---|---:|---:|
| Measuring passes | 18 614 | 18 614 |
| Training updates of the arms | 580 | 580 |
| Updates of the acquiring phase | 60 | 60 |
| Updates of the direct preference | — | 2 |
| Calls to an external teacher | 0 | 0 |
| Peak of the working set of the process | — | 1 012 498 432 bytes |
| Time | 100–160 minutes | **385 minutes** |

**I speak plainly about the time.** The card declared an excess over 320 minutes as a sign of a fault, and
385 minutes crossed this threshold. The cause is known to me, and it is external: all this time my own
builds and test runs for the transfers of plans were going on the same machine, and also the work
of a parallel session. Therefore the timing of this run is **unfit as a reading of the instrument**,
neither for a confirmation that it is in order nor for a comparison with past experiments. The way of estimating "take
a direct timing of a run with the same load", which worked four times in a row, is not checked here:
the load of the machine was different.

What did NOT suffer from this: the computations themselves. The arm "zero" reproduced arm A of experiment 143
bit for bit on all 14 500 compared values: the outside load did not influence the result,
only the time.

## What is next

The card named what is to be considered the result with the outcome "the effect is not medium": the answer about the dose
is obtained, the dispute of the yardsticks is put off, the scale has to be chosen anew. The next questions that this
run put and did not close itself:

1. **Where the saturation is.** Doses between zero and ten are needed, for example one, two, three and five
   lessons. This is a direct way to the medium effect that this experiment was looking for.
2. **Why the advantage failed in experiment 141.** It passed three known answers in a row. The hypothesis
   of the card, that schedules and not doses were compared there, can be checked by a separate experiment.
3. **Whether the difference of +0.028 in favour of ten lessons is real.** It is separated by making the number
   of lessons of Abs equal and not the number of lessons in general.

The count of the thread by the main predictions: **three hits of fourteen**.
