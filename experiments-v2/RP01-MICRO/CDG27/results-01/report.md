# Experiment 101: the rule of observation by the loss on the right text **was not confirmed**: a character of the answer was lost at a loss of 0.62, where the table promised a full answer

24 October 2026, the run `results-01`. The topic of the training is the documentation of C# code.
The trainable unit is the project's real Transformer with low-rank adapters.
The executor: Claude Opus 5 in Claude Code, the default model of the session.
The checker: an independent check was not performed.

execution_status: `COMPLETED`.
learning_validity: `VALID_FOR_NAMED_UNIT`: the "before" is trained: from zero right characters of the answer to
22 of 23 over 60 lessons of acquisition.
hypothesis_status: `PARTIALLY_REFUTED`: three side predictions of four were confirmed,
but **the main one is refuted**, and in addition the schedule did not bring the loss to the alarming area
for the sake of which it was invented.

The raw files: [the summary](n63c-probe.json),
[a solid portion](A_solid_batch/dose-curve.json),
[a thinned portion](B_spread_batch/dose-curve.json), [the work log](progress.log),
the card: [COLLISION-ANSWER-LOSS-MONITOR-01](../../../../docs/plans/replanning-possible-diffs/experimets/cards/COLLISION-ANSWER-LOSS-MONITOR-01.md).

## Both built-in checks are passed

**The first.** All hundred and ten lessons of the solid arm matched the arm "the repair of the affected row"
of experiment 100: 1540 values are compared, zero divergences. The thirtieth exact reproduction in a row.

**The second.** The first eighty lessons of both arms matched each other: 1120 values are compared,
zero divergences.

## The main thing: 99.3 % of hits is a deception, and the card required in advance that it be exposed

Formally the declared prediction is fulfilled with a margin: **139 hits of 140, 99.3 %**
against the declared threshold of 85 %.

But the card required separately: "the report must show the share of hits separately for the lessons
where there are fewer than 22 characters". There turned out to be **one** such lesson in the arm, and on it the rule **was wrong**:

| Lesson | The loss on the right text | The rule predicted | Actual | Advantage |
|---:|---:|---:|---:|---:|
| 94 | **0,6203** | **22** | **21** | +0,0032 |

That is, on the informative lessons the score is **0 of 1**, and 99.3 % are entirely explained by 139
lessons of 140 standing at 22 characters, where the rule guessed trivially.

Worse still, the value 0.6203 lies **deep inside** the band that the retrospective table
built from 650 lessons assigned to a guaranteed 22 characters (0.490…0.814). A character was lost where
according to the table the loss foretold nothing. So one and the same loss on the right text
gives both 22 characters and 21.

**The conclusion: the loss on the right text is not a sufficient sign of the quality of the answer.**
The table of thresholds from the retrospective of experiment 100 cannot serve as a rule of observation for a product.

## The second thing: the experiment did not fulfil its own task of gathering data

The schedule with a thinned portion was invented exactly in order to hold
the loss for long in the area 0.7…1.3, where the retrospective table is almost empty.

| What was promised | What came out |
|---|---|
| lead the loss through the area 0.7…1.3 | the loss reached only **0.760** and never rose above it |
| gather lessons in the alarming area | 36 lessons, and all in a narrow band of 0.70…0.76 |
| pass the thresholds 0.82, 0.90, 1.20, 1.27 | **none of them is reached** |

The alternation "one spoiled lesson per three correcting ones" turned out too soft: three lessons
of repair have time to return the loss almost to the original level, and no accumulation happens. My
second prediction, "the loss will not exceed 1.20, the answer will not go below 20 characters",
formally came true but **vacuously**: it would have come true with any outcome, because it did not come
anywhere near 1.20.

This is a mistake of my design and not a failure of the instrument. To populate the alarming area,
a density of the spoiled lessons between a solid one and one quarter is needed, for example one
spoiled per one correcting.

## Third: the divergence of the advantage and the loss turned out to be massive

The fourth prediction, "not fewer than five lessons where the advantage and the loss on the right text
moved in different directions", was confirmed with a huge margin:

**at 77 lessons of 139 transitions**, that is **more than half**, the advantage grew together with a growth
of the loss on the right text. In other words, in more than half of the cases the advantage reported
an improvement when the model was becoming worse on the right text.

This is the second confirmation, independent of experiment 100, that the advantage is unfit as the only signal
of observation. But unlike experiment 100, it also turned out here that no replacement for it
has been found yet.

## A side result: a thinned portion is 1.6 times milder than a solid one

The same ten spoiled lessons, only the density of their arrival differs:

| The placement of the ten spoiled lessons | The pit from the level before the portion | Characters of the answer at the end of the window |
|---|---:|---:|
| solid, lessons 81–90 | **1.431644** | **20 of 23** |
| one per three good ones, lessons 81–120 | **0.887450** | **22 of 23** |

The thinning gave a damage **1.61 times** smaller and **completely saved the answer**. This agrees
with experiment 91, where ten bad lessons in a row at the end were about 1.87 times worse than ten
scattered ones; here the dilution is also interleaved with a direct repair, so the gain is similar.

The final advantages after twenty lessons of repair: the solid arm +0.636547, the thinned one
+0.421942. The thinned one ends **lower** despite the smaller damage, because its
repair started from a much higher point and got into the area of the diminishing return found by
experiment 100.

## My predictions

| What I predicted | The declared bound | Actual | Outcome |
|---|---|---:|---|
| hits by the thresholds | at least 85 % | **99.3 %** | formally yes, **in substance no**: 0 of 1 on the informative lessons |
| the loss will not exceed 1.20, the answer not below 20 characters | — | 0.760 and 21 characters | came true **vacuously**: the area is not reached |
| the advantage at the end of the window | −0.10…+0.20 | **+0.068329** | a hit |
| lessons with a divergence | not fewer than 5 | **77** | a hit with a margin |

The main prediction, that the rule of observation works, **is refuted** by the only
informative lesson. Two hits of four refer to side quantities.

## What follows from here for the product

1. **There is no ready cheap sign of the quality of the answer yet.** The advantage deceives (experiments 100 and
   101), the loss on the right text is insufficient (this experiment). For now the only reliable
   way to learn whether the answer is being spoiled is **to measure the answer itself**.
2. **The loss on the right text stays useful but as a necessary and not a sufficient
   condition.** A high loss always meant a spoiled answer; a low loss does not
   guarantee it.
3. **Diluting a stream of bad documents with good ones works.** The same ten bad
   documents stretched four times and interleaved with corrections did 1.6 times less
   damage and did not touch the answer at all.
4. **It is more profitable to begin a repair from a deep pit.** The arm with the smaller damage ended lower, because
   its repair got into the area of the diminishing return at once. This is not a reason to harm on purpose, but
   it means that twenty lessons of repair after a small damage are a waste.

## The limits

1. **One run per arm.**
2. **The main conclusion rests on one informative lesson.** The statement "the loss is insufficient"
   is proven by one counterexample: for refuting a sufficient condition this is enough, but
   the size of the error of the rule is not measured by this.
3. **The alarming area is not populated.** This experiment did not check the thresholds above 0.82 at all; their status
   stays retrospective.
4. **There is one rate, `3e-3`;** one affected row, `Abs`. Experiments 87 and 97–99 showed that
   the numbers are tied both to the row and to the rate; the thresholds are almost certainly tied too.
5. **The right characters of the answer are counted with a supplied continuation**, not with a free
   generation.
6. **The arms are of different length** (110 and 140 lessons); the comparisons are made at the marks of the schedule and not
   at the last lesson.
7. **There was no independent check.** The product code is not changed; the nodes of the former experiments were only
   read.
8. **The named summary panel lists three rows out of four**, a legacy of the former nodes.
   The readings of the fourth one are there completely in the arrays `arms[*].afterDpo` and `arms[*].afterSft`,
   all numbers of this report are taken from there.

The expense (measured, the field `budget.scoringForwards`): 2054 diagnostic passes, 2 preference
steps, 250 lessons of the arms, 60 lessons of acquisition; generations and calls of the external
teacher: zero. The whole run took 1458.2 seconds.

> A note of 24.10.2026 (the executor), after experiment 102: the repair named here, a step
> of thinning of one to one instead of one to three, is performed, and the main conclusion is strengthened from
> one counterexample to twenty-two. With a density of one to two the answer held at 21
> characters for 22 lessons in a row, and the loss on the right text stayed all this time in the band
> 0.639…0.843, that is almost entirely in the area of a guaranteed 22 characters. The share of hits
> of the thresholds on the informative lessons is **1 of 22, 4.5 %**, with the rejection
> bound of 40 % declared in the card. All 21 errors are missed spoiling; there are zero false alarms. The sign is not simply
> insufficient, it is blind exactly in the area where the spoiling begins. The alarming
> area itself could not be populated again (2 lessons instead of 8), but this turned out unimportant: the spoiling
> of the answer happens to the left of it. The original text is kept.
