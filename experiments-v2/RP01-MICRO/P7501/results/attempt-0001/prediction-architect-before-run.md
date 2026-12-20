# Experiment 75: the prediction of the architect BEFORE the run

Recorded by the parent-architect before the work order was issued to the executor. The calculation is made
by hand by the live code of the mechanism and not by a report of the executor. This
file was not passed to the executor.

## A decision of the architect about the setting, taken before the work order

The passport describes arm B as "the last number with a finite positive
probability, an empty support is an error". I read the live code
`09.Inference/Sampler.cs::MultinomialSample` and established: **this is exactly the present
behaviour of the product.** Line 147 returns `lastPositiveIndex` with
the comment "returns the last candidate with positive probability, not
the final vocabulary ID", and an empty support is rejected by the error
`SAMPLER_INVALID_PROBABILITY_MASS` on lines 128-129. Besides, the random
value is already scaled by the actual total mass (line 133).

The history confirms: the edits came by three commits: a zero random
value no longer chooses a character with a zero probability (28.10), both
restrictions work together (28.10) and the sampler no longer gives out a dropped
candidate in the upper tail (29.10). The card was designed on a snapshot of
27.10, that is, before them.

Therefore the experiment is set up as **an explicit historical ablation**, which the card directly
permits: arm A reproduces the old behaviour ONLY in an experimental
copy, arm B equals the present product. A twofold benefit is measured:
(1) numerically, what exactly the already sent edit prevents;
(2) something not yet closed by the register: that a restored trained state
really gets through the REAL sampler and the REAL generator and not
only through a bridge in the experiment.

The report is obliged not to hint that the product is broken now. It was not broken: it
was broken until 29 October.

## How the mechanism is arranged (read by the code)

The present `MultinomialSample` does three things that the old one did not do:
it counts the total mass once in double precision and rejects a non-positive one;
it stretches the random value to the actual mass (`r = NextDouble() * mass`);
the protective return gives out the last positive candidate.

From this follows something important for the budget: in the present code the protective branch
is practically unreachable. The accumulated sum `acc` is added up from the same
values in the same order and in the same double precision as `mass`, therefore
after a full pass `acc == mass`, and `r < mass` strictly, since `NextDouble`
returns a value from a half-open interval. So on real logits a remainder will not
occur at all.

The old behaviour (arm A) broke differently: the random value was not
scaled by the mass, therefore at a sum of probabilities slightly less than one
a gap remained between the end of the last segment and one, and a hit into this
gap led into the protective return, which gave out the last number of the dictionary,
that is, a masked token with a zero probability.

The consumer is confirmed: `09.Inference/TextGenerator.cs` holds the sampler
as a substitutable function (line 43), by default connects `Sampler.Sample`
(line 54) and has an inner entrance with a substitution (line 62). So both
arms are substituted without an edit of the product, and `GenerateWithFirstDecision`
(line 136) gives the real path of the consumer.

The saved trained start exists: the fingerprint of the weights `8721dd57b11fa61b…`
matched the passport, the file of 320 620 bytes is a real binary one, next to it are the moments
of the optimiser, 7 384 bytes, and the state of the generator of random numbers.

## The prediction (counted by hand, before the run)

1. **On real logits there will be NO difference between the arms.** All eight
   presentations through the real consumer and all the direct presentations on
   saved logits will give **one and the same token given out** in the arms A and B.
   The reason is named above: on a real distribution the remainder is not reached.
   This is not a failure of the experiment but an expected result, and the card directly allows it.

2. **A difference will appear only on the component-by-component control.** A set of 62
   logits where the last one equals minus a hundred, with a restriction on the number of candidates
   of 61, masks exactly the last number. At a forced random value of
   0.99999999 arm A will go into the protective return and give out **the number 61,
   a masked token with a zero probability**. Arm B will give out **the number 60**,
   the last supported one. This is the measured violation of the support.

3. **At a forced random value of 0.25 both arms will give out one and the same
   supported token.** The calculation: with 61 equally probable candidates
   0.25 divided by one sixty-first gives 15.25, that is, **the number 15**.
   This shows that the defect was an edge one and not a general discrepancy.

4. **Violations of the support: arm A exactly one, arm B zero.** A violation
   arises only at an edge random value.

5. **The training is real.** The counter of the step of the optimiser 400 → 404, exactly four
   real training steps and four backward passes, the shift of a weight is non-zero in
   all four adapters q and v. If the shift turns out to be zero in at least one,
   the training did not take place, and this must be recorded as an invalidity and not
   as a result.

6. **The trained state after the lessons of both readers is one and the same
   byte for byte.** The dose of the training is one, the arms get a clone. If the fingerprints
   of the state diverge, the setting is violated.

7. **I do not predict the signs of the answers on the examination.** The card directly says that
   the saved preparation proves an acquisition of the first lesson only, not
   of the second and not a generalisation. Therefore an honest forecast: on the trained rows
   a measurable shift of the logarithms of the probabilities of the plus and the minus will be seen between
   the measurement before and the measurement after, and the rightness of the signs on the examination remains
   open. Zero right before and zero right after is not considered a confirmation of a training;
   if it comes out so, it must be recorded exactly so.

8. **The width of the gap of the remainder is not a frequency in the product.** A forced
   random value assesses a controlled edge and not how often this
   would happen on an ordinary generator of random numbers. Any attempt to pass
   the width of the gap off as a probability in the product is an overclaim.

## What the experiment will not prove

It will not prove that the product now chooses a forbidden token: it does not,
the edit was sent on 29 October. It will not prove a generalisation: the examination rows
differ by numbers, but the task and the format are the same. It will not prove a benefit of the training on
long answers: the maximum of new tokens equals one. It will not prove the frequency
of the defect in the product, only its possibility at a controlled edge. An independent
checker is not involved in this session, and this must be recorded honestly.

---

## Added by the parent-architect AFTER the run: the count of the prediction

**Came true, numerically exact.**
- The component-by-component control at the value 0.99999999: the historical arm gave out
  the number 61, a masked candidate with a probability of exactly zero; the present
  product gave out the number 60. It is predicted literally.
- The probability of a supported candidate 1.639e−02 equals one sixty-first,
  as I counted by hand.
- The control value 0.25 gave one and the same number 15 in both arms. My
  calculation was: 0.25 divided by one sixty-first equals 15.25, so
  the number 15. It matched.
- The training is real: the step 400 → 404, four updates, all four
  low-rank arrays shifted, the loss decreased at each lesson.
- The trained state of the two readers is byte for byte one and the same.
- The forced value is not passed off as a frequency in the product: the demand
  is observed in the measurements by a direct record.
- I deliberately did not predict the signs on the examination, and rightly so: 2 right of 4
  before the training and 2 of 4 after, exactly as many as a constant answer gives. The conditional
  rule of the sign is not proved and remains open.

**Did NOT come true: the main error of my calculation.**
I predicted that there would be no difference between the arms on real logits. In fact
the historical arm gave 3 violations of the support in 10 accesses, and one of them was
through the real generator of text and not only on the component-by-component control.

**Why the calculation failed, without excuses.** I rightly noticed that
the historical arm does not stretch the random value to the mass, and recorded this.
But then I carried over to it a conclusion counted for the PRESENT code: there the accumulated
sum equals the total mass, therefore the protective branch is unreachable. For the historical
arm this is wrong: its random value is not scaled, and the gap between
the end of the last segment and one remains reachable. I mixed the arithmetic
of the two arms.

The second layer of the error, which I did not consider at all: the last number of the dictionary
may itself turn out to be in the support. In three rows of four the arms matched not because
the factor is harmless but because the number 255 had a positive probability
(1.049e−02 and 5.819e−03), and the wrong protective return by chance gave out
a supported candidate. The difference happened exactly where 255 fell out of the support.
And in one row the mass turned out to be slightly GREATER than one (a gap of minus
3.725e−09), and the protective branch was unreachable for another reason.

The conclusion for the next predictions: when counting the behaviour of an arm, to take the arithmetic
of EXACTLY this arm and not to carry over a conclusion from the neighbouring one; and to check separately
whether the "wrong" answer gets by chance into the admissible set: then the defect
hides and does not disappear.

**Beyond my prediction.** The width of the gap of the remainder is measured for the first time on
the real native code: 5.5879354476928711e−08 against the 5.59e−08 claimed by the source,
where the source rested on a derivation over an array of single-precision
numbers and not on the native distribution. This is a gain of the trustworthiness of the measurement
that I did not foresee. The executor also proved the purity of the ablation by a machine
more strongly than I demanded: the file of the sampler differs from the state before the mending
by exactly one place, entirely inside the needed method, and the generator of text since
then has not changed at all; I checked this myself and confirm it.
