# Experiment 132: the donor is qualified, but what let it down was not the last position of the answer but the very first: the model loses exactly the word "static"

> **A correction of 25 October 2026, on the same day.** The measurements of this report are right and
> remain in force, but **the interpretation of the only wrong position is withdrawn**.
> Reading the code showed that the training joins the prompt and the answer with a line feed, and
> the measurement joins them end to end without a separator; the model predicts a line feed in this
> position exactly because it was trained to do this. The words
> "the model does not know that the answer begins" and the next question declared below are withdrawn.
> The details and exact quotations of the code:
> [the correction about the divergence of the separator](CORRECTION-2026-10-25-separator-mismatch.md).
> The original text below is preserved without changes.

25 October 2026. The node DQ01, two runs: `results-01` (the first reading) and
`results-02` (the same training plus a decoding of the characters into words). The card
`DPO-TERMINAL-TARGET-QUALIFIED-02` was written **before** the run and did not change. This is
the fulfilment of the item of the first priority of your audit of all experiments from the first to the one
hundred and twenty ninth: the previous experiment 43 was withdrawn as incorrectly set up, and
instead of it the card assigned a qualification experiment of the donor.

**The main prediction is refuted.** I predicted: the donor will not be qualified,
a constant mistake sits exactly in the last position of the answer. The instrument says
the opposite, and the finding turned out to be sharper than all four outcomes declared in advance.

## What was asked

It is known from the saved data: the parent checkpoint used by
the whole thread about the collision of corrections masters, after sixty lessons,
22 answer characters of 23. What is not known is **which exactly** position remains
wrong. The counter "22 of 23" does not say this. The card put the question as
a choice of two: the last character or the middle of the answer.

## What came out

The answer is **neither the one nor the other**. In both trained rows exactly one
position is wrong, and it is **the very first** position of the answer.

| Row | Needed | The model puts in the first place | Right characters |
|---|---|---|---|
| the repairing Abs | `static int Abs(int n)=>n<0?-n:n;` | `\natic int Abs(int n)=>n<0?-n:n;` | 22 of 23 |
| the damaged Sign | `static int Sign(int x)=>x<0?-1:1;` | `\natic int Sign(int x)=>x<0?-1:1;` | 20 of 21 |

The model loses exactly the first piece of the word, `st`, and puts a line feed
in its place. Everything else, including the final semicolon, it puts in the first
place correctly. In both rows this is **one and the same** required character (number 408,
`st`) and **one and the same** wrong answer of the model (number 10, a line feed).

The last position is mastered completely in both rows:

| Row | Last character in the first place | Place of the right last character: before the training → after |
|---|---|---|
| the repairing Abs | yes | 580 → **1** |
| the damaged Sign | yes | 446 → **1** |

That is, over the lessons of the acquisition the right last character rises from the fifth or sixth
hundred to the first place, and it does so already by the tenth lesson; after that it stays there.

## The verdict of the qualification

By the rule declared by the card, the last character in the first place on at least
two different rows of the material and not more than one wrong position in all,
the donor is **qualified**: both rows, with one wrong position in each.

**But this verdict has to be read narrowly, and this is more important than the verdict itself.** All
readings were taken with a forced feed of the right prefix. This means that, when
predicting the last character, the model already sees the whole right answer before it.
The task "put a semicolon after `...?-n:n`" is almost trivial. What is proved is
only that the model is able to **complete** the last character from a right beginning.
Whether it is able to **produce** it itself, in free generation, this experiment did not
check and by its construction could not check.

## Why my reasoning was turned upside down

I relied on the fact that the last character has no right-hand context, so it is
harder than all the others. With a forced feed of the prefix everything is exactly the other way round:
each position sees the **right** previous characters, therefore the last position has
the longest right context: it is the easiest in the answer. The first position
of the answer has nothing except the string of the prompt. It is the one that let it down.

And it let it down in an understandable way: the prompt is a comment line `// file: Abs.cs`,
after which a line feed follows. In an untrained model the strongest continuation
after a comment line is again a line feed. Sixty lessons did not overcome
this habit, although they raised the right `st` from distant places to the fifth in the row Abs.

The asymmetry between the rows is noticeable: in the row Abs the right `st` stands in the fifth
place, in the row Sign in the hundredth. One and the same character in one and the same position
is mastered very differently.

## The score of the predictions

- The main one ("the donor will not be qualified, the mistake is in the last position") is **refuted
  entirely**: it is qualified, the last position is right.
- The first rival ("the donor will be qualified, the mistake sits in the middle") **came true
  by half**: the verdict is guessed, the place of the mistake is not. The mistake is not in the middle.
- The second rival ("a partial qualification, exactly one row") is **refuted**:
  both rows.
- The third rival ("the donor is incompatible") is **refuted**: the material, the vocabulary and
  the length of the context allow the question to be put.

**An honest correction to my own card.** The question "the last character or
the middle" was a false fork: I wrote it myself, and it excluded the only
variant that turned out to be right. This is a defect of the statement of the question and not of the measurement.
The right wording of the question is "which position remains wrong", without
listing the variants.

## Repeatability

Two runs with different binary files (in the second only the decoding of the
characters is added, the training did not change) are compared over all rows, all positions and all
fields: **1694 values compared, zero divergences**, the verdict is identical.

Besides that, the saved weights themselves matched. The checksums of the trained states
of both runs are identical byte for byte:

| State | Size | Fingerprint of run 1 | Fingerprint of run 2 |
|---|---:|---|---|
| the repairing row Abs is trained | 47 899 519 bytes | `59810def905c4ead…` | `59810def905c4ead…` |
| the damaged Sign is trained | 47 899 519 bytes | `af714d961cc8d2cd…` | `af714d961cc8d2cd…` |

This is stronger than a match of the readings: what matched is not the conclusions of the instrument but the result of the training
itself, byte for byte, in two separate starts with different binary files. The decoding did not touch
the path of the training, and the determinism of the instrument, proved in experiment
131, is confirmed here independently.

## What is visible along the way

**The untrained base is honestly empty.** Without a single lesson all four rows give zero
right characters, and its output is a set of disconnected pieces such as
`\x19="ub 3byteH< prec paramete`. There is no hidden skill at the starting point that could be
taken for training.

**There is a transfer between the rows, but a small one.** After the training of the repairing row Abs
the damaged row Sign rises from 0 to 2 right characters of 21, and the place of its
right last character improves from 446 to 22. After the training of the row Sign
the row Abs gives 1 right character of 23, and the nearest outside one, Magnitude, gives 1 of 29.
The distant other row Negate remains at zero in both cases.

**The mastering is not monotonic.** On the row Sign the number of right characters went 16, 19, 18, 19,
20, 20, and the set of wrong positions fluctuated: at first five wrong ones, then two,
then three again, then two, then one. The position "the fourth from the end" had time to become
right, wrong again and right again. On the row Abs there was nothing of the kind: 21, then 22,
and after that evenly.

## The expense

Three separate numbers, as the card demands: **120** training updates of the
producing phases (60 per row), **0** lessons of consumers, **0** steps
of preference training. Besides that 24 measuring passes. One run took
164 seconds; there were two runs.

This is three times cheaper than the previous bridge of experiment 43, where according to the code 8000
training applications plus 400 preference steps were performed, while the raw expense had
200 recorded.

## What this closes and what it opens

**What is closed** is the question for the sake of which the card was written: in this family there is
a model on which the question about training the last position can be put. The start is
qualified in the declared sense. The item of the first priority of your audit is
fulfilled: the withdrawn experiment 43 is replaced and the run is performed.

**What is opened** is another question that was neither in the card nor in the audit:
the only position that sixty lessons do not master is the transition from the prompt to
the answer. The model knows the whole answer and does not know that the answer begins. This looks like
a property of the material (the prompt is a comment line, after it there is always a line feed) and
not a property of the model, and it is checked directly: give a prompt that does not end
with a line feed, or add an explicit sign of the beginning of the answer.

**What remains unproved** is the main thing: whether the model is able to produce the answer without a hint.
A forced feed of the prefix makes the last position easy by construction, and
as long as free generation is not measured, the words "mastered the last character" mean
only "completed it from a right beginning".

## The limitations of this run

1. **Everything is measured with a forced feed of the right prefix.** Free
   generation was not measured. This limitation was declared in the card in advance and
   turned out to be decisive for reading the verdict.
2. **Two producing rows are just two rows.** The conclusion about the family rests on
   a common vocabulary, a common architecture and common adapters, and not on a full enumeration
   of the material.
3. **The difference from the card is declared:** the card says "the preparation is performed
   once", meaning a ban on the four identical trainings of the previous bridge.
   Here there are two producing phases, and they are not identical: each trains its own row from
   its own independent load. Two is the smallest number with which the condition declared
   by the card itself, "on at least two different rows", can be checked at all.
4. **An increase of the hidden size, of the rank of the adapters, of the training rate and
   an unfreezing of the output head were not assigned and were not checked.** The card
   explicitly calls them separate factors and a product decision for the owner.
5. **The place of the right character is counted from the raw values at the output of the model**, without
   temperature and without a cut-off.
6. **The comparison was not performed with any outcome.** The card assigns only
   the qualification; the previous scenario of experiment 43 was not repeated, the previous results were not
   deleted and not changed.
7. This is a diagnostic instrument. The product code did not change, other cards and
   other experiments were not touched.
