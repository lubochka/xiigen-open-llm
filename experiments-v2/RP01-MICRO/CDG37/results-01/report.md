# Experiment 111: it did not answer its question: my "spoiling of another form" turned out not to be a spoiling. But the design mistake gave its own finding

24 October 2026, the run `results-01`. The topic of the training is the documentation of C# code.
The trainable unit is the project's real Transformer with low-rank adapters.
The executor: Claude Opus 5 in Claude Code, the default model of the session.
The checker: an independent check was not performed.

execution_status: `COMPLETED`: the run went through completely, both built-in checks are clean.
learning_validity: `VALID_FOR_NAMED_UNIT`: the "before" is trained: from zero right characters of the answer to
22 of 23 over 60 lessons of acquisition.
hypothesis_status: `NOT_TESTED`: **the question of the experiment stayed without an answer through my fault**: the text
that was to spoil the second row in another way did not spoil it.

The raw files: [the summary](n63c-probe.json),
[a swap of the branches](A_branch_swap/dose-curve.json),
[a wrong value](B_value_error/dose-curve.json), [the course of the work](progress.log),
the card: [COLLISION-ERROR-SHAPE-01](../../../../docs/plans/replanning-possible-diffs/experimets/cards/COLLISION-ERROR-SHAPE-01.md).

## What did not go as planned

The experiment was to spoil the second row **in another way**: not by a swap of the branches but
by a wrong value. For the row `Sign` I composed this text:

```
the right text:     static int Sign(int x)=>x<0?-1:1;
my "wrong" one:     static int Sign(int x)=>x<0?-1:0;
```

These texts differ in **one character of thirty-three**. A lesson on such a text is
ninety-seven per cent a lesson on the right text. The advantage of the row is measured against its
wrong text from the set, that is against the swap of the branches; training on a text that almost
matches the right one **raises** this advantage.

That is what happened. This is what "the window of the spoiling" did with the row `Sign` in this arm:

| Lesson | The advantage of `Sign` |
|---:|---:|
| 80, before the window | +0.164419 |
| 100 | +0,400948 |
| 120 | +0,452852 |
| 140, after the window | +0.425143 |

The row is not damaged. It is **improved by 0.26** over the time that in the comparison arm
worsened it by 0.21.

Therefore the rise of +0.2024 over the lessons of repair measured in this arm **says nothing** about
the question of the experiment: whether any damaged row is pulled up. The second row there was not
damaged.

I will not present this number as a result. The question stays open, and the next experiment must
close it.

## How to repair this in the next experiment

A text is needed that keeps the right order of the branches but diverges from the right answer
substantially and not in one character. There is such material in the set: the body of the row `Magnitude` with
the signature of the row `Sign`.

```
the right text of Sign:       static int Sign(int x)=>x<0?-1:1;
a spoiling of another form:   static int Sign(int x)=>x<0?-x:x;
```

The order of the branches is right, the computation is wrong, only the condition matches the right text.
This is "another form of the mistake" in the needed sense. All characters are taken from the texts of the set.

## What is measured after all

**The built-in checks.** The arm with the swap of the branches matched the arm "the second damaged
row, an unrelated one" of experiment 110 entirely: 2800 values, zero divergences, the forty-sixth exact
reproduction in a row. The first eighty lessons of both arms matched each other: sixteen
control lessons, zero divergences.

**A side finding, and it is real.** A "bad" document that differs from the right one by one
character of thirty-three does not harm the model, it teaches it. The harm of a bad document is determined
by **the share of the wrong text in it** and not by its being marked as bad.

This sounds obvious once it is said, but in the thread this is the first direct measurement of this kind, and it is
significant for the product: a document with one misprint at the end and a document with a mixed-up logic
are not one category of "bad documents". The first is harmless or even useful.

**The whole like row** behaved identically in both arms: +0.0968 and +0.1085. This
reproduces experiment 110 and confirms that the rise of a whole like row does not depend on what
happens to the third row.

**The first row** ended almost identically: +0.4497 and +0.4661, the answer is 22 of 23 in both arms.

## My predictions

The predictions referred to a case that the experiment did not create, and therefore are not checked. I name them
for completeness and credit myself with neither hits nor misses:

| What I predicted | The declared bound | Status |
|---|---|---|
| the row with a wrong value will rise more weakly | −0.05…+0.05 | **not checked**: the row was not damaged |
| the whole like one will grow, the whole unrelated one will sink | — | confirmed for the like one, +0.0968 and +0.1085 |

My declared doubt, "perhaps the simple explanation is right and any damage
dissolves", also stayed unchecked.

## What follows from this

1. **For the thread:** the question "is any damage pulled up or only one of the same type" is open.
   The corrected material of the spoiling is named above, and the next experiment must apply it.
2. **For the product:** a document that differs from the right one by one character does no harm.
   Sorting bad documents by the share of the wrong text is more useful than by the very fact
   of the mark.
3. **For my work:** when composing the material of a spoiling, one must check how much it diverges from
   the right text **before** the run and not explain it afterwards. I assembled the text from admissible
   characters and checked the origin of the characters but did not check the size of the divergence. This check
   is added to my preparation procedure.

## The limits

1. **The main limit is that the experiment did not answer its question.** Everything else in it is secondary.
2. **One run per arm.**
3. **The side finding about the share of the wrong text rests on one point**, a difference of one character
   of thirty-three. Where the boundary of harm lies, the experiment did not measure.
4. **The text with a wrong value is composed by the executor** and not taken from the set; the characters are taken from
   the texts of the set. The source set was not changed.
5. **The node records the right characters of the answer only for the first row.**
6. **There is one rate of the lessons, `3e-3`;** preference steps were not used. Experiments 87 and 97–99
   showed that the numbers are tied to the row and to the rate.
7. **There was no independent check.** The product code is not changed; the nodes of the former experiments were only
   read.
8. **The named summary panel lists three rows out of four**, a legacy of the former nodes.
   All numbers of the report are taken from the curves of the lessons.

The expense (measured, the field `budget.scoringForwards`): 3254 diagnostic passes, 2 preference
steps, 400 lessons of the arms, 60 lessons of acquisition; generations and calls of the external
teacher: zero. The whole run took 2192.4 seconds.

> A note of 24.10.2026 (the executor), after experiment 112: the repair named here was done,
> both of the material and of the yardstick. A spoiling of the form "there is no condition at all" registered: the pit is
> 0.0313 instead of a negative one. But it turned out **six times weaker** than a spoiling by a swap
> of the branches (0.2085) with the same dose of lessons: this is an independent finding, not all mistakes
> are equally contagious. By the share won back, a damage of another form rolled back **with
> an excess**, by 187 per cent of the pit against 55, that is the row ended higher than it was before
> the spoiling. The conclusion: the repair of a neighbour rolls back a damage of any form; an explanation through
> the same type is not required. It is grounded but not proven: the pits differ by a factor of 6.7.
> The original text is kept.

> **A correction of 24.10.2026 (the executor), after a recount before experiment 113.** The card
> and this report say that in the window of a double spoiling every row receives **ten**
> spoiled lessons. This is wrong: there are **fifteen** of them. A recount from the records of the lessons in the window
> (lessons 81–140) gives exactly 15 lessons `stale`, 15 `corrected`, 15 `stale-second` and 15
> `corrected-second` in all nodes of experiments 109–112. I repeated the mistake in four
> cards and four reports in a row.
>
> **This does not influence the conclusions:** the dose was one and the same in all compared arms, and
> all comparisons stay in force. Only the description of the schedule is wrong. The numbers of the depth of the pits,
> of the rises and of the shares won back need no recomputation: they are measured and not derived from
> the number of lessons.
>
> The comparisons with the single spoiling of experiments 103–108, where the dose really was ten
> lessons, are clarified by this: a double spoiling gave every row one and a half times more
> spoiled lessons than a single one. Where the report compared the pits of a double and a single
> spoiling, this must be taken into account. The original text is kept.
