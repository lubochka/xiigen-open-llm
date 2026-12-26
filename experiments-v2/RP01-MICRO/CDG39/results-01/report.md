# Experiment 113: again no answer: decreasing the dose of the spoiling, I unintentionally added a repair. The same mistake as in experiment 111 in a new form

24 October 2026, the run `results-01`. The topic of the training is the documentation of C# code.
The trainable unit is the project's real Transformer with low-rank adapters.
The executor: Claude Opus 5 in Claude Code, the default model of the session.
The checker: an independent check was not performed.

execution_status: `COMPLETED`: the run went through completely, both built-in checks are clean.
learning_validity: `VALID_FOR_NAMED_UNIT`: the "before" is trained: from zero right characters of the answer to
22 of 23 over 60 lessons of acquisition.
hypothesis_status: `NOT_TESTED`: **the question of the experiment again stayed without an answer through my fault.**

The raw files: [the summary](n63c-probe.json),
[a dose of 15 lessons](A_dose_15/dose-curve.json),
[a dose of 5 lessons](B_dose_5/dose-curve.json), [the course of the work](progress.log),
the card: [COLLISION-RECOVERY-BY-PIT-DEPTH-01](../../../../docs/plans/replanning-possible-diffs/experimets/cards/COLLISION-RECOVERY-BY-PIT-DEPTH-01.md).

## What did not go as planned

I decreased the dose of the spoiling of the second row by turning its spoiled places above the quota into
**correcting lessons of the same row**. In the card I wrote that in this way "the number of lessons and
the schedule of the first row do not change, and the only difference of the arms stays the dose of the second
row". This is wrong: there were now two differences.

| The composition of the window for the second row | Spoiled | Correcting |
|---|---:|---:|
| the arm of the full dose | **15** | **15** |
| the arm of the small dose | **5** | **25** |

The arm of the small dose received not only three times less spoiling but also **ten more correcting
lessons**. The spoiling and the repair changed at the same time.

The result is predictable in hindsight: the correcting lessons outweighed, and over "the window of the spoiling" the second
row did not worsen but **improved**: the pit came out negative, −0.126272. A share
won back of a negative pit makes no sense.

The main yardstick, which I honestly declared first, turned out inapplicable. The question whether the
share won back depends on the depth of the pit stayed without an answer.

## This is already the second such mistake in this line, and they have a common root

| Experiment | What I changed | What changed second, unnoticed |
|---|---|---|
| 111 | the form of the mistake of the second row | the text of the spoiling turned out to be almost the right text |
| 113 | the dose of the spoiling of the second row | the number of correcting lessons changed together with the dose |

The root is the same: **I change one parameter and do not check what fills the freed place.**
In experiment 111 the place of "another mistake" was filled by an almost right text; here the place
of the removed spoiling was filled by a repair.

The rule that I derive and write down: **when changing a quantity, name explicitly what takes
the freed place, and check that it is neutral to what is measured.**

## How to repair this in the next experiment

The freed places of the spoiling of the second row must go to **the first row** and not to the second.
Then the second row keeps exactly fifteen correcting lessons in both arms, only the number of
spoiled ones changes, and the comparison becomes clean. The first row will get more lessons,
but its schedule influences both arms equally only if its composition does not change either,
so the freed places must become **correcting** ones for the first row, like
its other lessons that are not spoiled.

This must be checked in the same way as I found the mistake now: **count the composition of the window from
the labels of the lessons before making conclusions.** In this run the composition was counted, and it was exactly what
revealed the mistake.

## What is measured after all

**The built-in checks.** The arm of the full dose matched the arm "a swap of the branches" of experiment 112
entirely: 2800 values, zero divergences, the forty-eighth exact reproduction in a row.
The first eighty lessons of both arms matched each other.

**The composition of the window confirmed the corrected number of lessons.** In the arm of the full dose there are exactly fifteen
spoiled lessons per row, the same number that I mistakenly called ten in
the cards of experiments 109–112 and corrected by a separate commit before this experiment.

**A repeated observation that is now worth noting.** For the second time in a row the arm where the second
row received **more training during the window** leaves the first row **worse**:

| | Experiment 112 | Experiment 113 |
|---|---|---|
| the arm with the smaller spoiling of the neighbour | +0.3671, the answer 21 | +0.4197, the answer 21 |
| the arm with the larger spoiling of the neighbour | +0.4497, the answer 22 | +0.4497, the answer 22 |

In experiment 112 I wrote this down as unexplained. Now the common thing is visible: in both cases the arm with
the smaller spoiling of the neighbour received **more lessons on the neighbour**, and the first row
lost from this. This agrees with the displacement measured by experiment 100: training a neighbour goes at
the expense of the affected row.

It is early to claim this as established (both observations are incidental), but the direction matched
twice, and the explanation stopped being a riddle.

## My predictions

The predictions referred to a case that the experiment did not create, and are not checked:

| What I predicted | The declared bound | Status |
|---|---|---|
| the share won back at a small dose | 90…200 % | **not checked**: the pit is negative |
| the absolute rises are close | within 0.04 | the actual value is 0.0711, but with incomparable windows |

**The conclusion of experiment 112 stays unproven.** I promised to withdraw it if the share won back
grows with a shallow pit. The check did not take place, so there is nothing to withdraw and nothing to confirm:
the conclusion "the repair of a neighbour rolls back a damage of any form" was grounded but not
proven and stays so.

## What follows from this

1. **For the thread:** the question about the influence of the depth of the pit is open, the way of the repair is named above.
2. **For the product:** this experiment gives nothing new, and I will not pretend that it does.
3. **For my work:** the second rule in a row derived from my own mistake. After
   experiment 112: "name an honest yardstick before declaring a band". Now: "name what
   fills the freed place". Both are added to my preparation procedure.

## The limits

1. **The main limit is that the experiment did not answer its question.** Everything else in it is secondary.
2. **One run per arm.**
3. **The repeated observation about the displacement rests on two side cases** and not on an experiment
   set up for its sake.
4. **The node records the right characters of the answer only for the first row.**
5. **There is one rate of the lessons, `3e-3`;** preference steps were not used. Experiments 87 and 97–99
   showed that the numbers are tied to the row and to the rate.
6. **There was no independent check.** The product code is not changed; the nodes of the former experiments were only
   read.

The expense (measured, the field `budget.scoringForwards`): 3254 diagnostic passes, 2 preference
steps, 400 lessons of the arms, 60 lessons of acquisition; generations and calls of the external
teacher: zero. The whole run took 1493.0 seconds.

> A note of 24.10.2026 (the executor), after experiment 114: the repair named here was done
> and succeeded structurally: the composition of the window came out exactly as intended, 5 spoiled lessons to the second
> row, 15 correcting ones to it too, 10 lessons of the fourth row as a filler. But the question
> is again without an answer, and the cause is new: I considered the number of spoiled lessons to be the dose, and the depth
> of the pit is determined by their **ratio** to the correcting ones. Having pinned the correcting ones at fifteen,
> I changed the ratio from one-to-one to one-to-three in favour of the repair, and the row
> improved over the window again: the pit is −0.0965. The recipe from this report (give the places to the first
> row) was also checked before experiment 114 and rejected: its schedule would have changed.
> The original text is kept.
