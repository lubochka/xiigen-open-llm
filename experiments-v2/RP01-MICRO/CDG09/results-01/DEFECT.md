# This run failed the built-in check and is kept as a proof of a defect

24 October 2026. The run `results-01` of the node of experiment 83 **is not an answer to the question
of the card**. It is kept whole for two reasons: it is a proof of a defect and a source
of a lawful side observation.

## What the check caught

The second built-in check required the first eighty lessons of arm B to match
the arm of five cycles of experiment 73 byte for byte. It gave **651 divergences**.

## The cause

A defect in the code of the node: the distribution of the lessons of repair in a circle was applied to **all** lessons of repair,
including those that go inside the cycles **before** the source is switched off. Arm B was treated
with the check set from the eleventh lesson instead of the eighty-first.

The consequence: the arms came to the moment of the switching off in **different** states: the sum of the set at
the 80th lesson is **+1.3353** in arm B against **−0.2066** in arm A. They must not be compared on the question
of the card.

## The correction

The distribution over the set is switched on only when the source is already silent; before the switching off the lessons of repair
go to the place of the collision, as in all former experiments. The corrected run is `results-02`,
both checks are clean there.

## What of this run is still usable

The first eighty lessons of arm B differ from experiment 73 in exactly one thing, the content of the lessons
of repair while the source works. This is a lawful one-factor comparison:

| At lesson 80 | The whole repair to one row (experiment 73) | The repair to the whole set |
|---|---:|---:|
| the sum of the set | −0.2066 | **+1.3353** |

The observation is unintended; it is recorded in the report of the corrected run in a separate section
with this same reservation.
