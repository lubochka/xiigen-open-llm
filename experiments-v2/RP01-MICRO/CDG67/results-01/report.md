# Experiment 143: both the name and the rule are transferred, but which of them weighs more depends on the chosen yardstick, and the thread cannot judge this

26 October 2026. The node CDG67, the run `results-01`. The card
[COLLISION-REPAIR-NAME-VERSUS-RULE-01](../../../../docs/plans/replanning-possible-diffs/experimets/cards/COLLISION-REPAIR-NAME-VERSUS-RULE-01.md)
was written **before** the run and did not change.

**All four built-in checks agreed**, including the one whose boundary was for the first time derived
from the code and not from my own idea of it. **The main prediction is refuted in the second part
of three**, and the cause is that I worded it badly.

The substantive result is twofold. There is a firm part: **the similarity of the name helps even with another
rule, and the similarity of the rule helps even with a dissimilar name**; both yardsticks confirm this.
And there is an unresolved one: **which of the two contributions is larger, the two yardsticks answer differently**, and
the thread cannot judge between them now.

## The built-in checks: all agreed

1. **Lessons 1–290 of the arm "repair of Abs"** matched the same arm of experiment 142: **4060 values, zero
   divergences**.
2. **Lessons 1–111 of both arms** matched bit for bit: **4218 values, zero**. This time I derived the boundary
   from the branching conditions in the code, the first lesson with the label `corrected` is the 112th, and it
   agreed. In experiment 142 the same check failed because I had declared the boundary from the prose. This
   mending worked.
3. **The pair Sign reproduced the previous reading** at each lesson of both arms: **580 values**.
4. **The composition of the stretch is exact** in both arms: 120 lessons of the stretch each, 60 repair lessons and 60 lessons of other rows,
   24 blocks of five, the stretch ends with a repair lesson, twelve readings at each lesson.

## The square: the share of right tokens

The difference of the arms = (the arm trained on Sign) minus (the arm trained on Abs), the average over the stopping points
230…290.

| | The name contains "Sign" | The name without "Sign" |
|---|---:|---:|
| **the rule of the sign** (it is trained on) | **A: +0.200814** | **B: −0.024794** |
| **the rule of doubling** (it is not trained on) | **C: +0.082485** | **D: −0.068304** |

The pairs inside the cells:

| Cell | Pairs and average differences | Consistency of the verdict |
|---|---|---:|
| A | Sign +0.244340, Signum +0.222482, SignOf +0.135618 | **183 of 183 (100%)** |
| B | Direction −0.101924, Polarity +0.020984, Orientation +0.006557 | 58 of 183 (31.7%) |
| C | SignDouble +0.167213, SignTwice −0.004314, SignScale +0.084556 | 122 of 183 (66.7%) |
| D | Twice −0.083693, Doubled −0.089253, Scaled −0.031967 | 4 of 183 (2.2%) |

The order of the cells by this yardstick: **A > C > B > D**. If the rule decided, the order would be
A > B > C > D. It is different.

The contributions, counting from the control cell D:

- **the contribution of the name with another rule:** C − D = **+0.150789**;
- **the contribution of the rule with a dissimilar name:** B − D = **+0.043510**;
- the contribution of the rule with a similar name: A − B = +0.225608.

By this yardstick the name weighs **three and a half times more** than the rule.

## The same square by the advantage gives another order

| | The name contains "Sign" | The name without "Sign" |
|---|---:|---:|
| **the rule of the sign** | **A: +0.463097** | **B: +0.114493** |
| **the rule of doubling** | **C: −0.136917** | **D: −0.188460** |

The order: **A > B > C > D**, that is, by the advantage the rule decides.

- the contribution of the name with another rule: C − D = **+0.051543**;
- the contribution of the rule with a dissimilar name: B − D = **+0.302953**.

By the advantage the rule weighs **almost six times more** than the name, the reverse ratio.

## What of this is firm and what is not

**Firm and confirmed by both yardsticks:** both contributions are positive.

| Contribution | By the share of right tokens | By the advantage |
|---|---:|---:|
| the name with another rule (C − D) | +0.150789 | +0.051543 |
| the rule with a dissimilar name (B − D) | +0.043510 | +0.302953 |

Both yardsticks agree that **the similarity of the name helps even when the rule is completely
different** (cell C is doubling, which no arm was trained on), and that **the similarity of the rule
helps even with a dissimilar name**. Neither of the two factors explains the transfer alone.

**Not resolved:** which of the two contributions is larger. The two yardsticks give opposite answers, and
neither of them can be rejected on these data. I checked the consistency of the verdicts for each
cell, hoping that one yardstick would turn out to be noticeably more stable:

| Cell | Share of right tokens | Advantage |
|---|---:|---:|
| A | 100% | 100% |
| B | 61% | 95% |
| C | 66% | 100% |
| D | 100% | 100% |

Here **the advantage is no less stable** than the discrete quantity, contrary to what experiment
141 showed on another comparison. So the argument "trust the discrete yardstick because it is more stable"
does not work on these data, and the question remains open.

## Why the second part of the prediction did not come true: I worded it badly

I demanded that cell B show a **positive** average difference. It showed
**−0,024794**.

But this demand was put wrongly. The arm trained on Abs goes on repairing the trained
row, and this raises the readings of **all** pairs; the control cell D shows the size of this
common shift: **−0.068304**. The meaningful quantity is the difference **from the control** and not from zero, and
by it cell B is positive: **+0.043510**.

That is, the rule is transferred, but more weakly than the common shift. The prediction should have been written as
"cell B is above cell D", and then it would have come true. This is the fourth inaccuracy in a row in my
own wording, but unlike the three past ones it is not in a check but in the prediction itself.

The rivals: the first (the rule decides, C is indistinguishable from D) is refuted; the second (only the name decides,
B is indistinguishable from D) is refuted; the third (nothing is transferred) is refuted; the fourth (the instrument
is broken) is refuted.

The count of the thread: 131, zero of five; 132, 134, 135, 136, refuted; 133, came true, but the cause
was found by reading the code; 137, refuted by the rule; 138, 139, came true; 140, 141, 142, 143,
refuted. **Three hits of thirteen.**

## What this means for the product

**The transfer of training in this instrument is not purely semantic.** The pair `SignDouble`, which has in common with the trained
row only three letters in the name, and whose rule is completely different, gains from the training
noticeably: +0.167 on one of its pairs and +0.151 over the cell relative to the control. This cannot be
explained by an understanding of the rule.

**And it is not purely superficial.** The pairs with the same rule and another name also gain
relative to the control, and by the advantage they gain strongly.

**A practical consequence:** when estimating whether "the model has learned the rule", one must not take checking
examples whose names are similar to the training ones. Such a check will count a match of the name as a knowledge
of the rule. This is a direct requirement for the construction of checking sets.

## The limitations of this run

1. **There are three pairs per cell, and the spread inside the cells is large:** in cell C the pairs gave +0.167,
   −0.004 and +0.085. The averages of the cells are unreliable, and differences of less than 0.03 are not considered a conclusion.
2. **The ratio of the contributions is not established:** the two yardsticks give opposite orders, and neither is
   rejected.
3. **The similarity of the name here is the common prefix "Sign"**; other kinds of similarity were not checked.
4. **There is only one second rule, doubling.**
5. **The names of cell C contradict their bodies** (`SignDouble` means doubling). This
   is declared in the card in advance and cannot be removed: exactly this combination is what is checked.
6. **There are 61 stopping points.**
7. **The arms differ also in that they stop treating Abs**; the size of this common shift is visible
   from the control cell D and equals −0.068.
8. **One grain size of the block: five**, one interval length: 23, one training rate.
9. **The share of right tokens is measured while the right prefix is force-fed.**
10. **The state of the optimizer is common to the two trainers**, as in all arms of the thread beginning with experiment 119.
11. This is a diagnostic instrument. The product code did not change, the cards and the results of other
    experiments did not change, the file of the source data did not change.

## What is next

The main open question is **which of the two yardsticks is right about the ratio of the contributions**. A direct check:
build a case where the answer is known in advance **for an effect of a medium size** and not for
a very large one, as in experiment 142. For example, train two different texts for the same number of
lessons and ask which yardstick orders correctly two pairs known to be equal in strength.

The second open question is **what the similarity of a name consists of**: a common prefix, the length, separate
tokens. A direct check is pairs with a common suffix instead of a prefix and pairs with rearranged
letters.

This is the assignment for the next experiments and not conclusions of this one.

## The cost of the run

The acquisition is 60 updates. Two arms of 290 lessons each (580 training updates), 2
correcting preference steps, 18 614 measuring passes.

**The time is 2 hours 7 minutes 36 seconds (from 05:04:27 to 07:12:03) with a declared budget of 85–140
minutes. The run fitted into the budget.** The wide band, taken because of the changed mixture of the load
(less training, more measurements), turned out to be the right decision: the fourth budget hit
in a row.
