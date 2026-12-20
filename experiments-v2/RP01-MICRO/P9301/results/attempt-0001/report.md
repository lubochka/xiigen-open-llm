# Experiment 93: a calibrated confidence of a trainable unit, and why the measurement honestly did not take place

The passport `P93-PRIMARY-01`, the subcase `P93.1`, the calibration of a score by the check
set with an unchanged order of the neighbours. The card is in the set of the cards of the experiments.
The host of the experiment: `experiments-v2/RP01-MICRO/P9301`, the attempt `attempt-0001`.
The subject matter of the training: the orchestration of work with code in C#.
The outcome: completed, the exit code zero; the run 2.30 s, the whole entry point 125.63 s:
the limits of the passport were not reached.
The training is valid for the named unit. The hypothesis of the subcase is **open**:
the fitting of the calibration was not performed because of a terminal statistical
outcome named in advance.
No independent check was performed.

## What was changed: one factor

The mechanism being measured is **the real product trainable unit of the nearest
neighbours** (`21.AgentInfrastructure/Logical/KnnLogicalUnit.cs`). There is no copy of this
class in the experiment: the passport requires one native unit, therefore the project
of the infrastructure is connected by a reference, and only the sequence
of the calls is transferred as a copy, with the file and the lines of the source stated.

- **The arm "before the correction":** the native confidence of the unit, a rounded cosine
  (line 378), is used directly as an estimate of the probability of a right
  answer.
- **The arm "after the correction":** a separate limited trainable unit
  of a monotonic calibration, trained **only** on eight rows of the check
  set. It stands **after** the ordinary output and touches neither the vocabulary of pieces
  of words, nor the index of neighbours, nor the neighbour chosen, nor the answer itself.

The twelve requests are performed **exactly once**, and both arms read one and the
same set of native answers. Therefore the equality of the accuracy in the arms is not a promise but
a property of the construction, and it is recorded so in the raw data.

## What it was checked on

Eight lessons literally from the set of the memory of the order of actions; eight rows
of the check set literally from the passport, including two repeated presentations
of lessons as a control of the preservation of the memory; four examination inputs literally from
the same set. The right answers were not passed into the vector.

**The training took place and is checked:** one call of the training, eight lessons; what was trained is
the native vocabulary of pieces of words and the native memory of neighbours; the inventory of the trained model
confirms eight lessons, the width of the vector 64, one neighbour, the threshold of the confidence
0.70. The state before the training is twelve observations "the trained unit does not
exist". There are zero neural updates: there are no weights of a model in this unit.

**The encoder is frozen, this is proved:** the fingerprint of the inventory of the trained model before
the twelve requests and after them matched. In addition, by the code: the output does not
assign any field of the trained state, all the fields are declared only for
reading.

## What came out

| Indicator | Before the correction | After the correction | Threshold of degeneration | Margin |
|---|---:|---:|---:|---|
| Right on the check set | 8 of 8 | the same by construction | 4 of 8 | +0.50 |
| Right on the examination | 4 of 4 | the same by construction | 2 of 4 | +0.50 |
| Error of the probability (Brier) | **0.0964875** | **not measured** | 0.25 at a constant 0.5 | below the threshold |
| Identical calibration (a control) | 0.0964875 | — | — | **matched exactly** |
| Ceiling of any calibration | — | **0** | reachable only by a degenerate constant 1.0 | — |

The answer **did not degenerate** into a constant one: among the twelve answers both
routes are present, among the four examination ones also both. Six of the eight lessons
turned out to be in demand as nearest neighbours.

**Why there is no measurement "after".** The check set came out completely right,
that is, **of one class**. The empirical probability of a right answer is then not
defined on any segment of the scores, and the calibrator returned a named refusal
without performing the fitting. The passport named this outcome in advance as a terminal
statistical one and not as a request to choose other data. The data did not change,
the threshold was not tweaked until it passed. Fittings zero of the one allowed,
translations of the score zero of the twelve allowed, requests twelve of
twelve, trainings one of one: there are no superfluous operations.

**And this is a useful result by itself.** If the fitting had been performed on
a set of one class, it would have given one block with a constant probability of 1.0 and
an error of **zero**: an outwardly perfect improvement, actually a degenerate constant
answer. In the raw data this is counted directly: a constant probability equal to
the accuracy of the examination gives an error of zero. So the prohibition of the passport turned out to be not
a hindrance but **a working protection from self-deception**, and the experiment showed this on live
numbers.

## A measured useful result: the confidence is out of agreement with the rightness

All twelve answers are right, and the average native confidence is 0.780 (on
the examination 0.710). The gap of 0.220 is a pure **underconfidence**: with completely
right answers the decomposition of the error of the probability has no summand of distinction,
only the summand of agreement remains. So the whole error 0.0964875 is
an underconfidence and nothing else.

**The consequence is directly visible in the product behaviour:** the threshold of the confidence 0.70 raised
the warning "the edge of knowledge" on **four answers of twelve** (the confidences
0.6761, 0.6, 0.6, 0.6 with a minimal native one of 0.6 and a maximal one of 1.0). All
twelve answers are right, so **all four warnings are false** and
the precision of the signal of the warning is **zero of four**. This is a measured defect
of the agreement and not a supposition about it.

The costs: the processor time 0.34 s, 1 814 336 bytes allocated, the peak of the working set
40 001 536 bytes, the training of the unit 417.3 ms and 446 776 bytes, the fitting of the calibration
2.15 ms (it returned a refusal). One run, no causality in time is established.

## The prediction and the analysis of the miss

The prediction is recorded before the build and before the first access to the model. It rested
on four details read in the live code, and **all six predictions about
the outcome came true**: the examination 4 of 4; the check set 8 of 8; the calibration is not
measured, with the very code of the refusal; the error of the arm "before" in the predicted segment
(the fact is 0.0964875); warnings below the threshold in the predicted segment (the fact is 4);
the fingerprints of the freezing matched.

**But at the level of separate rows the prediction missed twice, and this is more important than
the hit.** The executor predicted which lesson exactly would turn out to be the nearest for
all twelve rows; ten matched, two did not.

**Where exactly the model of the mechanism was wrong.** The prediction counted the vector as an exact
bag of pieces of words and estimated the closeness by the number of common pieces. The code counts
otherwise: the frequencies are added up into **32 cells by the remainder of the division of the number of a piece
by 32** (lines 457–467), that is, this is a bag **with collisions**, and the identity of a piece
is lost: only the cell matters. The proof is directly in the observed numbers:
the confidences 0.8452 and 0.6761 equal 5/√35 and 4/√35, exactly the form that is given by
a collision of two different pieces in one cell inside one row. With
an honest bag without collisions all the values would be multiples of 1/5: 0.2; 0.4; 0.6; 0.8;
1.0; and a part of the values came out exactly so, and the others did not.

The second part of the same error: the model did not hold **the rule of the resolution
of equal scores** at all. It exists (`06.VectorSearch/HnswIndex.cs`, lines 433–439): at
equal scores the order is set by the smaller internal number, that is, by the lesson
added earlier. Three observations with a confidence of exactly 0.6 all went to one
and the same lesson, which agrees exactly with this rule. **Strictly this is not
proved:** with one neighbour requested the second claimant is not saved, and
the passport sets exactly one.

Both misses are one error: "a bag of pieces with 32 cells and a resolution of ties by
the order of the addition" was replaced by "an exact bag of pieces". And the conclusion that
the executor made himself: **the outcome survived not because the model was right but
because the set is cleanly divided by the first word and the collisions by chance
remained inside their own class. This is luck and not stability.**

## The divergences from the published head are checked line by line

Three files of the measured path in the working tree differ from the head; these are not edits
of the executor, they were in the tree before the beginning of the experiment.

- The file of the trainable unit: three places, all inside the overload of the training **by
  default**. The experiment calls the overload **with an explicit policy**. The measured path,
  the training, the output and the building of the vector, matches the head byte for byte.
- The file of the policy of the ownership of an answer: the explanations and the resolver of the policy by
  default are changed (now a refusal instead of a silent common access). The experiment passes
  the policy explicitly, therefore the resolver by default is not called; and it is exactly the explicit
  passing that makes the result the same on both versions.
- The file of the index of neighbours: 121 lines inserted, not one deleted; these are
  **our own** refusal of the constructor at a non-positive width of the building (the experiment
  passes 64) and checks of the path of the loading (the experiment loads nothing). The search, the traversal
  of a layer, the descent, the cosine and the addition did not change.

The inventory of sources is taken before the first build and again after the run: not one
source of the experiment changed.

## What is NOT proved by this

1. **It is not proved that the trainable unit can do anything beyond the rule "look at
   the first word".** The simplest rule "begins with one of two words →
   the first route, otherwise the second" gives on this panel the same 12 of 12. The margin above
   the threshold of degeneration of +0.50 shows only that the answer is not constant; it does not
   show that the unit learned the order of actions. The passport did not assign a separate check of a bypass
   through a deterministic rule, and the executor did not
   invent one.
2. **It is not proved that the order of the words inside a row takes part at all.** The distinction
   rests on the first word; what happens with the same first word and a different
   order of the rest is not checked by this panel.
3. **The calibration is not measured,** the hypothesis of the subcase remains open.
4. **At a full accuracy the error of the probability is altogether unable to show a benefit
   of a calibration:** a constant probability of 1.0 gives zero and beats any arm.
   This is a limitation of the composition of the check set and not a result of the measurement.
5. **A tie as the reason of the two misses is not proved**: with one neighbour the second
   claimant is not observed.
6. **The fingerprints prove that the inventory of the trained model and the settings are unchanged but do not prove
   that the table of merges of the vocabulary is unchanged byte for byte**: the trained vocabulary
   is private, and it is forbidden to change the product code.
7. **A refusal to answer was not checked**: this is another subcase, not assigned
   by the passport; the coverage by answers is full, four of four.
8. The costs are taken by one run; no causality was established.
9. No independent check was performed.

## The personal check of the architect

The numbers are accepted by the raw files. `metrics.json`: the check set 8 of 8 at
the threshold of degeneration 4 of 8 and the margin 0.5; the examination 4 of 4 at the threshold 2 of 4 and the margin
0.5; the equality of the accuracy of the arms by construction is true; there is no degeneration of the answer, two
different routes in both panels; four observations below the threshold of the confidence,
the minimal native confidence 0.6, the maximal 1.0; the calibration is not measured,
it did not degenerate into a constant probability; the budget: fittings zero of one,
translations of the score zero of twelve, requests twelve, trainings one, there are no superfluous
operations; the freezing of the trained state: the fingerprints matched.
`comparison.json`: the error of the probability of the arm "before" is 0.09648753250000003, of the arm
"after" it is absent, **the identical control matched the arm "before" exactly**: this is
exactly the proof that the measuring part of the experiment works and is not
fitted.

I note separately what makes this experiment strong. First, **its refusal to measure
the calibration is a result and not a failure**: it showed on live numbers that a fitting
on a set of one class would have given an error of zero and would have looked perfect while being
degenerate. Second, the executor himself applied to his result the check for
a deterministic bypass and **honestly said that a trivial rule by the first
word gives the same 12 of 12**, that is, he himself devalued his own "victory" where
it is not proved. Third, the analysis of the miss of the prediction found in the code the real
mechanism (a bag with collisions over 32 cells and a resolution of ties by the order
of the addition) and proved it by the arithmetic of the observed numbers.

The report is written down by the architect: the writing of report files is forbidden to the executor
by the platform; the content is the executor's, the check of the numbers is mine.
