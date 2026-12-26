# Experiment 117: what gives a strong repair is not a long alternation but the volume of training before the breakage: with an equal 240 lessons before the repair both arms won back 97 and 90 per cent, and a model trained half as much only 55

25 October 2026, the run `results-01`. The topic of the training is the documentation of C# code.
The trainable unit is the project's real Transformer with low-rank adapters.
The executor: Claude Opus 5 in Claude Code, the default model of the session.
The checker: an independent check was not performed.

execution_status: `COMPLETED`: the run went through completely, all three built-in checks are clean.
learning_validity: `VALID_FOR_NAMED_UNIT`: the "before" is trained: from zero right characters of the answer to
22 of 23 over 60 lessons of acquisition.
hypothesis_status: `REFUTED_FOR_NAMED_METRIC`: the main prediction is refuted, and
in the opposite direction; the question of the card received a direct and unambiguous answer.

The raw files: [the summary](n63c-probe.json),
[a hundred extra lessons before the window](A_extra_before_window/dose-curve.json),
[a hundred extra lessons inside the window](B_extra_inside_window/dose-curve.json),
[the course of the work](progress.log),
the card: [COLLISION-REPAIR-AGE-VS-WINDOW-01](../../../../docs/plans/replanning-possible-diffs/experimets/cards/COLLISION-REPAIR-AGE-VS-WINDOW-01.md).

## The first check of the card: the composition of both arms from the labels of the lessons

Before any conclusions, as written in the card:

| Arm | Lessons before the window | In the window: spoiled for the first / correcting for it / spoiled for the second / correcting for it | Lessons of repair | Filler | Total |
|---|---:|---|---:|---:|---:|
| **A, a hundred extra lessons BEFORE the window** | **180** | 15 / 15 / 15 / 15 | 60 | 0 | 300 |
| **B, a hundred extra lessons INSIDE the window** | 80 | 40 / 40 / 40 / 40 | 60 | 0 | 300 |

Exactly what is declared. Both arms received 300 lessons each and 60 lessons of repair each;
only the place of the hundred extra lessons differs.

## The main yardstick: the share of the pit won back by the repair

| Model | Lessons before the beginning of the repair | The length of the window | Pit | The rise over 60 lessons of repair | **The share won back** |
|---|---:|---:|---:|---:|---:|
| the short window of experiment 116 | **140** | 60 | 0.208519 | +0.113648 | **54.5 %** |
| **B, the long window** | **240** | 160 | 0.191092 | +0.172254 | **90.1 %** |
| **A, a hundred extra lessons before the window** | **240** | **60** | 0.164159 | +0.158957 | **96.8 %** |

I declared a band of **45…70 %** and expected arm A to turn out close to 54.5 %. It came out
**96.8 %**, a miss, and a miss in the other direction.

**The answer to the question of the card is direct.** Arms A and B received the same 240 lessons before
the beginning of the repair, but the content of these lessons was completely different: for A it is 180 lessons
of pure practice plus a short window of 60 lessons, for B 80 lessons of practice plus a long
window of 160 lessons. They won back almost equally: 96.8 and 90.1 per cent. The model of experiment 116,
trained half as much, with the same short window and the same repair won back 54.5.
So the point is **not a long alternation** but **how much the model managed to learn before
the breakage**. The length of the window has nothing to do with the force of the repair.

## The same thought in a second, cleaner comparison

The comparison of A against the short arm of experiment 116 involves one changed parameter: the window is
the same (60 lessons), the repair is the same (60 lessons), only the number of lessons
of practice before the window differs, 180 against 80.

| | lessons of practice before the window | the share won back | the advantage at the end | the share of its own level before the window |
|---|---:|---:|---:|---:|
| the short window of experiment 116 | 80 | 54.5 % | +0.069547 | 42.3 % |
| **A, experiment 117** | **180** | **96.8 %** | **+0.114496** | **95.7 %** |

By all three measures a more trained model is repaired better.

An honest reservation: in **absolute** terms arm A ended lower than arm B
(+0.114496 against +0.145581), because its level before the window was lower too
(+0.119697 against +0.164419). The share won back and the share of its own level are higher for A,
the absolute advantage is lower. Both measures are given, and the conclusions below rest on the shares.

## The bottom of the pit does not depend on how trained the model is, and the level before the window does

| Model | The level before the window | The lowest point over the arm | At which lesson |
|---|---:|---:|---:|
| the short window of experiment 116 | +0.164419 | −0.167547 | 96 |
| B, the long window | +0.164419 | −0.167547 | 96 |
| **A, experiment 117** | **+0.119697** | **−0.165907** | 195 |

The bottom of all three is practically the same: −0.1659 against −0.1675, a difference of one per cent.
A breakage drops the row to one and the same place regardless of how much the model was trained.
The smaller pit of arm A (0.164159 against 0.191092 and 0.208519) came out not because it
suffered less but because it started from a lower level. I declared a band of the pit of
**0.17…0.23**; the actual value is **0.164159**, slightly below the band, a miss.

## What a hundred extra lessons of pure practice did (lessons 80–180 of arm A)

These are lessons of the right text of **the first** row; they do not touch the second and the fourth rows.

| Lesson | The second row | The first row | The fourth row |
|---:|---:|---:|---:|
| 80 | +0,164419 | +0,147397 | −0,263070 |
| 100 | +0,176561 | +0,153790 | −0,264860 |
| 120 | **+0,180572** | +0,154321 | −0,274379 |
| 140 | +0,171149 | +0,149151 | −0,290258 |
| 160 | +0,145295 | +0,143863 | −0,307837 |
| 180 | **+0,119697** | +0,137616 | **−0,329393** |

The second row first rises by transfer to +0.180572, and then it is displaced: over a hundred
lessons it finally sank by **0.044722**, and the fall from the top to the end is 0.060875, while
the measure's own swing is 0.010468 over ten lessons, that is the fall is real. The fourth
row goes down all the time, by 0.066323. Even the first row itself is slightly lower by lesson 180
than at 120.

I declared a band of the advantage at lesson 180 of **+0.10…+0.25**; the actual value is **+0.119697**, a hit, but at
the lower edge, and I guessed the direction wrongly: I expected rather a growth or marking time, and it came out
a fall.

## The form of the repair is opposite in the two arms

| Arm | The first 10 lessons of repair | The next 50 |
|---|---:|---:|
| the short window of experiment 116 | +0.081191 | +0.032457 |
| **A, experiment 117** | **+0.123819** | +0.035138 |
| **B, experiment 117** | +0.058392 | **+0.113862** |

A more trained model with a short window snatches almost everything over the first ten lessons and
then stands still. After a long window the repair, on the contrary, is slow at the beginning and keeps going
for all sixty lessons. The ends are close. This is a second independent sign that
a long alternation and being trained are different things: they give a different form of the curve of the repair with
a similar outcome.

## Being trained protects the answer itself

The comparison at the same place inside the window (in A the window begins at lesson 181, in B at 81):

| The place in the window | A, the advantage | A, the answer | B, the advantage | B, the answer |
|---:|---:|---:|---:|---:|
| 0 | +0,111098 | 22/23 | +0,149743 | 22/23 |
| 10 | −0,079803 | **22/23** | +0,008350 | 21/23 |
| 20 | −0,114831 | **21/23** | −0,053304 | **20/23** |
| 30 | −0,103216 | 21/23 | −0,081971 | 21/23 |
| 40 | −0,058659 | **22/23** | −0,027347 | 21/23 |
| 59 | −0,044462 | **22/23** | −0,044101 | 21/23 |

The worst answer over the whole arm: for A **21 characters of 23**, for B and for the short arm of experiment 116
**20 of 23**. By the end of the arm A holds 22, and B stays at 21. The prediction about
the answer, **22 of 23 at the end of arm A**, came true.

The reverse is curious too: in the advantage, arm A goes **below** arm B inside the window at every
place, although in the answer it holds better. The advantage and the answer diverge again, the eighth time in
the thread.

## The first and the fourth rows at the end of the arms

| Row | The end of arm A | The end of arm B |
|---|---:|---:|
| the first, `Abs` | **+0.214131** | +0.165540 |
| the fourth, `Negate` | **−0.066234** | −0.175764 |

Here lies the cause of the failure of my prediction. In experiment 116 both arms
ended with the first row at the same point (+0.165503 and +0.165540), and I read this as
**a saturation**: as if extra practice gives nothing more to the first row. Here, with a hundred
extra lessons of practice, the first row ends at **+0.214131**, noticeably higher. There is no
saturation. The equality in experiment 116 was not a saturation but a coincidence: both arms had
exactly 80 lessons of practice before the window, that is exactly the same dose of what moves
this quantity.

## My predictions

| What I predicted | The declared bound | Actual | Outcome |
|---|---|---:|---|
| the share won back in arm A | 45…70 % | **96.8 %** | **a miss**, and in the opposite direction |
| the advantage at lesson 180, before the window | +0.10…+0.25 | +0.119697 | **came true** at the lower edge; the direction is guessed wrongly |
| the pit of arm A | 0.17…0.23 | 0.164159 | **a miss**, slightly below the band |
| the answer of the first row at the end of arm A | 22 of 23 | 22 of 23 | **came true** |

Two of four, and the miss is in the main one.

## What follows from this

1. **The question of the card is closed.** What gives a strong repair is the volume of training before the breakage and not a long
   alternation before it. Of the three explanations named by experiment 116 the first was confirmed;
   the second and the third are no longer needed to explain the finding.
2. **The wording of experiment 116 must be clarified and not cancelled.** The measurements of that experiment are right,
   the label was wrong. "A repair after a long alternation is stronger" should be read as
   "the repair of a more trained model is stronger"; a note is added to the report of experiment 116.
3. **The breakage is the same, the recovery is not.** The bottom of the pit of all three models is the same
   (−0.166…−0.168), and the share won back changes from 54.5 to 96.8 per cent. The damage does not
   depend on how trained the model is, the ability to recover does, and strongly.
4. **Practice has a second side.** A hundred lessons of the right text of one row raised
   the row itself but sank the untrained rows: the second by 0.0447 after a short rise,
   the fourth by 0.0663 monotonically. The gain in the recovery is bought at the price of a slow
   displacement of the neighbours.
5. **For the product.** If one and the same breakage must be cured, the model that received
   more training before the breakage is cured better: it also loses less of the answer (21 characters instead of
   20) and returns almost to its former level (95.7 per cent against 42.3). But
   "more training" here means the practice of one topic, and it gradually displaces
   the others. A transfer to the product is decided by Luba.
6. **A new open question.** What exactly in a more trained model makes the repair almost
   complete: the volume of training in general or the volume of training **of the very row** by which it is later
   repaired? In this experiment both grew together (195 lessons of the right text of the first row
   against 95). They can be separated by an arm where a hundred extra lessons go to **another**
   row: then the model becomes older, and the practice of the repairing row does not grow.
7. **For my work.** I derived the prediction from "the first row saturates", and this was
   a wrong reading: I took an equality of two values for a saturation, although both arms had
   the same dose of what moves these values. The rule that I add to the rule from
   experiments 107 and 116: **an equality of two measurements does not prove a saturation if both arms
   received the same dose of the cause; a saturation is proven only by different doses.**

## The limits

1. **The age of the model and the practice of the repairing row are not separated.** A hundred extra lessons made
   the model both older and more practised specifically on the first row (195 lessons of its right
   text against 95). This run proves that the point is not in the window; it does not prove which
   of the two remaining things is at work. This is the main limitation, and it was recorded in
   the card before the run.
2. **The share won back is counted from the arm's own pit,** and the pits differ because
   the levels before the window differ. The absolute advantages are given next to it; in absolute terms arm A
   ended lower than arm B.
3. **One run per arm.**
4. **One form of the mistake**, a swap of the branches.
5. **The node records the right characters of the answer only for the first row.**
6. **There is one rate of the lessons, `3e-3`;** preference steps were not used. Experiments 87 and 97–99
   showed that the numbers are tied to the row and to the rate.
7. **There was no independent check.** The product code is not changed; the nodes of the former experiments
   were only read.

**The built-in checks.** The arm "a hundred extra lessons inside the window" matched the arm "a window of 160"
of experiment 116 entirely: 4200 values, zero divergences: **the fifty-second exact
reproduction in a row**. The first eighty lessons of both arms matched each other: 1120 values,
zero divergences. Additionally the first eighty lessons of arm A matched experiment 116:
1120 more values, zero divergences.

The expense (measured, the field `budget.scoringForwards`): 4854 diagnostic passes, 2 preference
steps, 600 lessons of the arms, 60 lessons of acquisition; generations and calls of the external
teacher: zero. The whole run took 2136.2 seconds.

> A note of 25.10.2026 (the executor), after experiment 118. The original text above is not rewritten;
> the corrections concern two places.
>
> **The first is the names of the rows.** The column called "The first row" in this report (and the line
> "the first, `Abs`" in the table of the ends of the arms) really shows not the repaired row `Abs`
> but the outside row `Magnitude`, "the same rule, another name". The advantage
> of the repaired `Abs` itself was not given in this report at all; according to the raw data it equals +0.955779 at
> lesson 80, +0.985825 at lesson 180, +0.020459 by the beginning of the repair and +0.436928 at the end of arm A.
> The main yardstick of this report, the rise of the damaged row `Sign`, is named and counted
> rightly, so the conclusion "what gives a strong repair is the volume of training before the breakage and not the length of the window"
> stays in force. Only the side discussion about "a saturation of the first row" is affected: it was about
> `Magnitude` and not about the practised `Abs`. The rule from item 7, "an equality of two measurements
> does not prove a saturation with an equal dose", is not changed by this.
>
> **The second is the constant bottom of the pit.** The phrase "a breakage drops the row to one and the same place
> regardless of how much the model was trained" turned out wider than what is measured. In experiment 118 an arm
> that entered the window already at −0.026479 gave a bottom of −0.101572 instead of the usual −0.166. The right
> wording: the bottom is the same for models that enter the window from their ordinary level.
>
> **The third is a narrowing of the main conclusion.** Experiment 118 showed that "the volume of training before the breakage"
> helps only when it is training **of the very row by which the repair is later done**. A hundred
> lessons of an outside row with the same total number of lessons gave a rise of +0.028757 against
> +0.158957, six times less and worse than for the model of experiment 116 trained half as much.
