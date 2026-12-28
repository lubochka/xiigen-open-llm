# Experiment 77: the prediction of the architect BEFORE the run

Recorded by the parent-architect before the work order was issued. The calculation is made by hand from
the live code and not from a report of the executor. This file was not passed to the executor.

## What was checked against the live code before the calculation

1. **The voting is NOT weighted by the distance.** `35.ExperimentsV2/Experiments/E40TrustScorerV2.cs`
   lines 59-63: `.OrderBy(EuclideanDist).Take(5).GroupBy(Trust).OrderByDescending(g => g.Count()).First().Key`.
   The distance influences only the selection of the five; the label with the greatest
   NUMBER of votes wins. This is a deciding fact for a rare class.
2. **The building of the vector normalises, and with a cut-off from below** (lines 102-111):
   three features are binary; the fourth is `Math.Max(0, 1 - UpdateDaysAgo/365)`;
   the fifth `PopularityScore / 3`; the sixth and the seventh are binary.
3. **The cut-off saturates the fourth feature.** Ages of 365, 400, 450 and 500 days
   all give exactly 0. So a "very old" source cannot be distinguished from an "exactly
   one-year-old" one.
4. **The fifth feature is not scaled to one.** At the values 0, 10 and 100 it gives
   0, 3.3333 and 33.3333, while the other six lie in [0,1]. The Euclidean
   distance is determined almost exclusively by it.
5. **The split: `int nTrain = Math.Max(1, (int)(count * 0.8))`**
   (`35.ExperimentsV2/Infrastructure/StratifiedSplit.cs`). For a class of one
   example the training gets 1, the check sample 0. The minimum in the training
   is guaranteed, in the check it is not. This is the structural defect of the denominator.
6. **A breakdown by levels is already in the code** (lines 71-80) and gives out `N/A` for
   a level without examples in the check. That is, arm A does not hide the rare class but
   honestly shows it as not measured.
7. **The basic arm is a deterministic one** (lines 44-48):
   `pred = IsInternal || IsOfficialDocs ? HIGH : MEDIUM`. It never gives out the label
   LOW.

## Architectural decisions taken BEFORE the work order

**Decision 1. The factor is only the panel of the report.** The training pass, the index,
the ranking and the outputs are common for both arms. To change k, the normalisation, the split,
the labels or the order for the sake of a better result on the rare class is FORBIDDEN: this
would change the trainable part, and the passport requires "B changes only the report panel".

**Decision 2. The difference of the percentages of the panels is not a gain.** Arm A will show
a high accuracy on the original check and `N/A` on the rare class; arm B will show
a separate panel of the rare class. To subtract one from the other and to call this
a gain or a loss of the model is directly forbidden by the passport. The lawful axes are:
the measurability of the rare class (it was impossible, it became possible), the per-class
error, the coverage. This is a success on the axis of the reliability of the measurement and not of the accuracy.

**Decision 3. A failure of the control of the rare class is a result and not a failure
of the setup.** I predict that even the first TRAINING row of the rare class
will be predicted wrongly. The executor may consider this a breakage and begin
to "mend" it. This is forbidden: it is the property being measured. To be recorded as a result.

**Decision 4. Two findings about the features are independent candidates, NOT to be mended
in this experiment.** The saturation of the age by the cut-off and the incommensurable scale
of the popularity are to be named in the report separately, without an edit.

## A calculation by hand

The vectors of the training rows:
- the rare class LOW, 1 row: `(0, 0, 0, 0, 0, 0, 0)`, all seven are zeros, because
  the age 365 gives `1 - 365/365 = 0`, and the popularity 0 gives 0.
- MEDIUM, i = 1..5: `(0, 1, 0, 1-(30+i)/365, 3,3333, 0, 1)`; for i=1 the fourth one
  equals 0.9150685, for i=5 0.9041096.
- HIGH, i = 1..10: `(1, 1, 1, 1-i/365, 33,3333, 0, 1)`.

**The rows of the panel of the rare class** (the age 400, 450, 500, the other fields
are unchanged) give `Math.Max(0, negative) = 0`, that is, the vector
`(0, 0, 0, 0, 0, 0, 0)` is **identical to the only training row of the rare
class, and is the same for all three rows of the panel**. The distance to the right
class is exactly ZERO.

The distances from `(0,…,0)`:
- to the rare training one: **0**
- to MEDIUM: `sqrt(1 + 0,9150685² + 3,3333² + 1)` = `sqrt(13,9485)` ≈ **3.7348**
  (for i=5: `sqrt(13,9285)` ≈ 3.7321)
- to HIGH: `sqrt(1+1+1 + 0,9972603² + 33,3333² + 1)` = `sqrt(1116,11)` ≈ **33.408**

## The prediction

1. **The split:** the training 13 rows (1 rare, 4 MEDIUM, 8 HIGH), the check 3
   rows (0 rare, 1 MEDIUM, 2 HIGH).

2. **The original check: 3 of 3 right for both methods.** For the k nearest: for
   the check MEDIUM row the five is 4 training MEDIUM plus the rare row
   (3.73 is nearer than HIGH by 30), the vote is 4 against 1: MEDIUM is right; for the two
   check HIGH rows the five is entirely HIGH. For the basic rule: MEDIUM has
   neither the internal feature nor official documentation: MEDIUM; HIGH has
   the internal feature: HIGH.

3. **The breakdown by levels in arm A: the rare one = N/A, MEDIUM = 1/1, HIGH = 2/2.**

4. **THE MAIN THING: the panel of the rare class is 0 of 3.** All three rows will be
   predicted as MEDIUM. The reason: the five nearest are 1 rare row at
   a distance of exactly 0 plus 4 MEDIUM at a distance of ≈3.73, and the unweighted vote
   gives 4 against 1. **An exact match of the features does not save the rare class.**
   This is much sharper than "there are few examples": the distance is zero, and it is a loss
   all the same.

5. **The controls (the first training row of each class): 2 of 3.** The control
   of the rare class will FAIL for the same reason: its own vector
   matches itself, but the vote is 4 against 1 all the same. The controls of MEDIUM and HIGH
   will pass.

6. **The basic rule on the panel of the rare class: 0 of 3.** By construction it never
   gives out the label LOW.

7. **The neighbours chosen will be the same in both arms** in all nine
   predictions: the index and the ranking are common, the factor touches only the report.

8. **The budget will agree:** 1 split, 1 training pass on 13 rows, 9
   predictions (3 check ones + 3 rare ones + 3 control ones), 0 neural
   calls.

9. **What must not be in the report.** It must not be written "the accuracy grew" or
   "fell": the panels are different. A change of the measuring instrument must not be called an improvement of the model.
   0 of 3 must not be declared a proof that the rare class cannot
   be learned: this is a proof that with one example and an unweighted
   vote over five neighbours it cannot win, and that the original check did not
   show this at all.

## What the experiment will not prove

It will not prove that the normalisation or k are chosen wrongly: this experiment did not change them. It will not
prove the behaviour on a real set of sources: the pool of 16 rows is an artificial one
and is set by the passport. It will not prove a benefit for the product: this is an isolated
experimental copy. It will not prove the causes of the time and memory readings: nine
predictions are too short. An independent checker is not involved.
