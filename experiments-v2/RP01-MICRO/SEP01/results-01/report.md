# Experiment 133: the miss was explained by the separator entirely: in its own format the trained model gives a full match, and the difference between the rows disappears

25 October 2026. The node SEP01, the run `results-01`. The card
[SEPARATOR-FORMAT-MISMATCH-01](../../../../docs/plans/replanning-possible-diffs/experimets/cards/SEPARATOR-FORMAT-MISMATCH-01.md)
was written **before** the run and did not change.

**All four built-in checks agreed. The main prediction was confirmed entirely, for the first time
in this thread.** Beyond what was predicted the instrument showed a thing that was not in the card, and it is
more important than the confirmation itself.

## What was checked

The correction to experiment 132 proved **by a reading of the code** that the training glues the request and the answer
by a line feed, while the measuring panel glues them end to end without a separator, and honestly recorded:
the sufficiency of this explanation is **not measured**. This experiment measures it. The only factor is
the format of the gluing of the measured sequence. Both readings are taken from **one and the same**
state of the weights in one run, therefore the difference between them cannot be explained by a different
training.

## The four built-in checks: all agreed

1. **The format of the panel repeated experiment 132 character for character:** the mending row Abs 22 of 23, wrong is
   position 22 from the end (the very first one), the place of the right last character 1; the damaged
   row Sign 20 of 21, wrong is position 20 from the end (the first one), the place of the last character 1.
2. **The trained states matched experiment 132 byte for byte**: the fingerprint `59810def905c4ead…` for
   the mending row and `af714d961cc8d2cd…` for the damaged one, 47 899 519 bytes each. This is
   the fourth independent confirmation that the instrument is deterministic.
3. **The prefix is preserved:** the characters of the request with the separator remained the beginning of the full
   sequence (12 characters of 35 on the row Abs, 9 of 30 on the row Sign).
4. **The target characters of the answer matched** in the two formats character for character. The rival prediction
   "the vocabulary glues a character across the boundary, a comparison is impossible" is **refuted**: the comparison
   is correct by construction.

## The main result

| Row | Format of the panel (end to end) | Format of the training (with a line feed) |
|---|---|---|
| the mending one, Abs | 22 of 23, the first position is wrong | **23 of 23, there are no wrong ones** |
| the damaged one, Sign | 20 of 21, the first position is wrong | **21 of 21, there are no wrong ones** |

What the model puts in the first place:

| Row | Required | The panel gives out | The format of the training gives out |
|---|---|---|---|
| the mending one, Abs | `static int Abs(int n)=>n<0?-n:n;` | `\natic int Abs(int n)=>n<0?-n:n;` | `static int Abs(int n)=>n<0?-n:n;` |
| the damaged one, Sign | `static int Sign(int x)=>x<0?-1:1;` | `\natic int Sign(int x)=>x<0?-1:1;` | `static int Sign(int x)=>x<0?-1:1;` |

**The divergence of the separator is enough.** The only wrong position is created by the instrument and not
by the model.

## The score of the predictions

The main prediction was checked in four parts, and all four came true:

1. the mending row in the format of the training is 23 of 23: **yes**;
2. the damaged row is 21 of 21: **yes**;
3. the format of the panel remained as in experiment 132: **yes**;
4. the place of the right character at the first position of the answer in the format of the training equals 1 on both
   rows: **yes**.

All four rival predictions are refuted: the explanation is not a partial one, it
was confirmed; the format of the training is not worse but better by exactly one character; the comparison turned out
possible.

For an honest weight: in experiment 131 not one of the five predictions came true, in experiment 132 the main one
was refuted entirely. This is the first full hit in the thread, and it is obtained on a question where
the reason was already found by a reading of the code, that is, it was easier to predict than in the former
experiments.

## What is more important than the confirmation: the difference between the rows was a property of the instrument

Experiment 132 recorded a noticeable asymmetry: the right first character of the answer stood in the **fifth** place
on the row Abs and in the **hundredth** on the row Sign, and the report called this "one and the same character at one and
the same position is acquired very differently". In the format of the training both these quantities equal **1**.

| Row | Place of the right first character, the panel | The same, the format of the training |
|---|---|---|
| the mending one, Abs | 5 | **1** |
| the damaged one, Sign | 100 | **1** |

There is no asymmetry between the rows. It was entirely created by how far the right character was moved away
in a foreign format and not by how differently the rows are acquired. The corresponding
paragraph of experiment 132 is narrowed by this: both cases are one and the same behaviour of the model read
by the instrument with a different degree of distortion.

## The indirect readings matched too

The loss of the training fell by the sixtieth lesson to 0.000841 on the mending row and 0.000775 on
the damaged one. Such a loss means "the sequence is learned practically exactly", and this
directly contradicted the panel, which insisted on one wrong position. Now both
readings say one and the same thing.

## A side consequence: the criterion of an early stop could not work

The acquiring phase stops early at a full acquisition but checks it **in the format
of the panel**. In this format by construction there is never a full match, therefore the criterion
never worked: both in experiment 132 and here both rows worked through all 60 lessons.

The course of the acquisition by the panel is visible in the run: on the mending row 21 of 23 by the tenth lesson, 22 of 23
by the twentieth and further evenly; on the damaged row 16, 19, **18**, 19, 20, 20, with a rollback at
the thirtieth lesson, that is, the non-monotonicity noted in experiment 132 is confirmed.

**What this experiment did not measure:** whether the criterion would have worked earlier if it had been read in the format
of the training. A reading in the format of the training was performed only after the saving of the weights, on purpose,
so that the built-in check of the byte-for-byte match remained meaningful. The question "how many lessons
are really needed" remains not measured.

## What this closes and what it does not close

**What is closed** is the absolute assertion "this model acquires 22 answer characters of 23". It
is replaced by: in its own format the model completes the whole answer by a right beginning; 22 of 23 is
a limit of a measurement in a format foreign to the training.

**Not closed** and not touched is any comparison of arms inside the thread about the collision
of edits. The gap of the formats is the same in all the arms and cancels out in a comparison; the quantities on
which the conclusions of the thread were built, the advantages of the rows and their changes, are not tied to this position.

**Not decided** here is the question which format is right for a prepared pair in the product
code. This is a separate decision and not a conclusion of a diagnostic instrument.

## The expense

Three declared numbers: **120** training updates of the acquiring phases (60 per row), **0**
lessons of the consumers, **0** steps of a training of preferences. Beyond this 26 measuring passes.
The run took 190 seconds, the peak of the working set is 608 megabytes. This fits into the budget declared
by the card (about three minutes and of the order of 30 passes were expected).

## The limitations of this run

1. **All the readings are taken with a forced feeding of the right prefix.** A free generation
   was not measured in either format. "It reproduces the whole answer" means only "it completes
   by a right beginning"; perhaps the model cannot generate the answer itself, and this experiment did not
   touch the question.
2. **The untrained base was measured only in the format of the panel.** There is no picture "before the training" in the format
   of the training, therefore the growth from the lessons in the own format is not counted.
3. **Two rows are two rows.** The conclusion rests on a common vocabulary, a common architecture and
   common adapters and not on a full enumeration of the material.
4. **An experiment about a measurement and not about a training.** Not one weight is changed beyond the same acquiring
   phase as in experiment 132; this is confirmed by the byte-for-byte match of the states.
5. **The place of the right character is counted by the raw values at the output of the model**, without a temperature
   and without a cut-off.
6. **The former cards and the former results did not change.** The correction to experiment 132 remains in
   force and is confirmed by this run: its supposition was named a supposition and is now
   measured.
7. This is a diagnostic instrument. The product code did not change, other experiments were not touched.
