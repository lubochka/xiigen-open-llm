# Experiment 114: the repair of the schedule succeeded, the question is again without an answer: I considered the number of spoiled lessons to be the dose, and the pit is determined by their **ratio** to the correcting ones

24 October 2026, the run `results-01`. The topic of the training is the documentation of C# code.
The trainable unit is the project's real Transformer with low-rank adapters.
The executor: Claude Opus 5 in Claude Code, the default model of the session.
The checker: an independent check was not performed.

execution_status: `COMPLETED`: the run went through completely, both built-in checks are clean.
learning_validity: `VALID_FOR_NAMED_UNIT`: the "before" is trained: from zero right characters of the answer to
22 of 23 over 60 lessons of acquisition.
hypothesis_status: `NOT_TESTED`: **for the third time in a row in this line the question stayed without
an answer.** The cause is new every time, and this is more important than the question itself.

The raw files: [the summary](n63c-probe.json),
[a dose of 15 lessons](A_dose_15/dose-curve.json),
[a dose of 5 lessons](B_dose_5/dose-curve.json), [the course of the work](progress.log),
the card: [COLLISION-RECOVERY-BY-PIT-DEPTH-02](../../../../docs/plans/replanning-possible-diffs/experimets/cards/COLLISION-RECOVERY-BY-PIT-DEPTH-02.md).

## The repair of the schedule succeeded

The first check of the card is the composition of the window from the labels of the lessons, before any conclusions:

| Arm | Spoiled to the second row | Correcting to it too | Filler |
|---|---:|---:|---:|
| **A** | 15 | 15 | 0 |
| **B** | **5** | **15** | **10** |

Exactly what is declared. The fourth row took the freed places, the schedule of the first
row did not change, the number of correcting lessons of the second row is the same. The mistake of experiment 113
is corrected.

**The built-in checks.** The arm of the full dose matched the arm "a dose of 15" of experiment 113 entirely: 2800
values, zero divergences, the forty-ninth exact reproduction in a row. The first eighty
lessons of both arms matched each other.

## And still there is no pit

| Arm | The pit of the second row over the window |
|---|---:|
| a dose of 15 | **+0.208519** |
| a dose of 5 | **−0.096549** |

The pit is negative again: over "the window of the spoiling" the second row **improved**. The main yardstick, the share
won back, is again inapplicable.

The cause is different from that in experiment 113, and now it is clear. **I considered the number of spoiled
lessons to be the dose, and the depth of the pit is determined by their ratio to the correcting ones.**

In the arm of the full dose the second row receives fifteen spoiled and fifteen correcting
lessons, equally, and the spoiling outweighs: the pit is +0.209. In the arm of the small dose it receives five
spoiled and the same fifteen correcting ones: the ratio became one to three in favour of the repair,
and the row grew over the window.

Keeping the number of correcting lessons constant, I thought that I was removing a difference. In reality I
changed **the ratio**, that is exactly the quantity that sets the sign and the depth of the pit.

## Three failures in a row, and they have a common form

| Experiment | What I changed | What changed unnoticed |
|---|---|---|
| 111 | the form of the mistake | the text of the spoiling turned out to be almost the right text |
| 113 | the number of spoiled lessons | the number of correcting ones grew together with it |
| 114 | the number of spoiled lessons, the number of correcting ones is pinned | their **ratio** changed |

Every time I held constant the quantity that seemed to me the parameter, and every time
what is measured depended not on it but on something next to it. The rules derived after experiments 112 and
113, "name an honest yardstick in advance" and "name what fills the freed place",
were both followed in this experiment, and neither helped, because they did not cover the new case.

The rule that I derive now and consider more general: **before changing a quantity, name
what the measured thing depends on, and check that the design changes exactly that.** The depth of the pit depends
on the ratio of spoiled and correcting lessons; so the ratio should have been changed or
kept.

## How this is repaired, and this is the last attempt in this line

The ratio must be **kept**, and the total number of lessons of the second row decreased:

| Arm | Spoiled | Correcting | Filler |
|---|---:|---:|---:|
| the full dose | 15 | 15 | 0 |
| **the small dose** | **5** | **5** | **20** |

The ratio is one to one in both arms, as in the arm of the full dose; the total attention to the second
row is three times smaller; the pit should come out positive and about three times shallower.

If this attempt does not give a positive pit either, the point is not in choosing the quantities but in the structure
of the probe, and I will say this directly and go on to another question and will not repair it a fourth time.

## A side measurement that I do not explain

The fourth row `Negate`, used as a filler:

| Arm | Was it trained | The change of its advantage |
|---|---|---:|
| a dose of 15 | **no, never** | **+0.066977** |
| a dose of 5 | **yes, ten lessons** | **−0.017701** |

The row that was **trained** on the right text ten times ended **lower** than the one that was not
trained at all. This contradicts what was expected, and I have no explanation. I note it as measured and
make no guesses.

The first row ended almost identically: +0.449734 and +0.439943, the answer is 22 of 23 in both
arms. The displacement that I expected from ten lessons of the filler is practically not visible.

## My predictions

| What I predicted | The declared bound | Status |
|---|---|---|
| the share won back at a small dose | 90…250 % | **not checked**: the pit is negative |
| the pit in the arm of the small dose | 0.05…0.09 | **−0.096549**, a miss, even in the sign |
| the fourth row will grow, the first will sink slightly | — | **the other way round**: the trained one sank, the first did not sink |

**The conclusion of experiment 112 stays unproven.** The check did not take place again, there is nothing to withdraw and
nothing to confirm.

## What follows from this

1. **For the thread:** the question about the influence of the depth of the pit is open; the way of the repair is named, and it is the last one
   in this line.
2. **For the product:** this experiment gives nothing, and I will not pretend that it does.
3. **For my work:** the third rule in a row from my own mistake, and it covers
   the two previous ones. The former rules were about the consequences of a change; this one is about
   first naming what the measured thing depends on.

## The limits

1. **The main limit is that the experiment did not answer its question.**
2. **One run per arm.**
3. **The behaviour of the fourth row is not explained.**
4. **The node records the right characters of the answer only for the first row.**
5. **There is one rate of the lessons, `3e-3`;** preference steps were not used. Experiments 87 and 97–99
   showed that the numbers are tied to the row and to the rate.
6. **There was no independent check.** The product code is not changed; the nodes of the former experiments were only
   read.

The expense (measured, the field `budget.scoringForwards`): 3254 diagnostic passes, 2 preference
steps, 400 lessons of the arms, 60 lessons of acquisition; generations and calls of the external
teacher: zero. The whole run took 1556.8 seconds.

> A note of 24.10.2026 (the executor), after experiment 115: the unexplained observation of this
> report has been explained, and the explanation is in the choice of the stretch. Experiment 115 repeated the experiment with twenty
> lessons of the filler and received the same picture on the same stretch: −0.047566 against
> +0.066977. But on the stretch of the whole experiment (lessons 80→200) the row trained by the filler,
> `Negate`, grew by +0.627696 against +0.027746 of the untrained one, and in this run by
> +0.595136. At the end of the window the trained row stands high, the untrained one low; over the next
> sixty lessons the first slides slightly from the height, the second rises slightly from the bottom.
> There is no paradox: I looked only at the last sixty lessons. The original text is kept.
