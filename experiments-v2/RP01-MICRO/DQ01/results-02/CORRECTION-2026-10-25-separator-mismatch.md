# A correction to the report of experiment 132: the only wrong position is explained by a divergence of the format between the training and the measurement

25 October 2026, on the same day, before the beginning of the next experiment. The correction is written
after the publication of the report and **does not rewrite** it: the original text is preserved
entirely below in the file `report.md`, only a reference to here is added to it.

## What is corrected

The report of experiment 132 **measured** correctly that in both trained rows exactly
one position is wrong, the very first position of the answer. This measurement remains in force.

What was wrong was the **interpretation**. The report says: "The model knows the whole answer and does not
know that the answer begins", and calls this an open question about the transition from
the prompt to the answer. This interpretation is withdrawn: the divergence is almost certainly
created by the instrument itself and not by the model.

## What this is proven by

The working code of both sides was read.

**The side of the training.** The acquiring phase trains the model on a string joined
with a line feed:

```
experiments-v2/RP01-MICRO/DQ01/host/DonorQualificationProbe.cs
    var ids = donor.Tokenizer.Encode(prompt + "\n" + chosen);
```

The same kind of joining is used in the whole thread about the collision of corrections:

```
experiments-v2/RP01-MICRO/CDG57/host/CollisionRepairSlowGapPitProbe.cs:432
    var correctIds = shared.Tokenizer.Encode(fixture.Prompt + "\n" + fixture.Chosen);
```

**The side of the measurement.** The prepared pair joins the characters of the prompt and the characters
of the answer **end to end, without a separator**:

```
11.DPO/Models/DpoExactPairMaterial.cs
    private static float[] Tokens(int[] prompt, int[] response, int length)
    {
        var ids = new float[length];
        for (var i = 0; i < prompt.Length; i++) ids[i] = prompt[i];
        for (var i = 0; i < response.Length; i++) ids[prompt.Length + i] = response[i];
        return ids;
    }
```

The pieces are encoded separately and checked for reversibility, that is, nothing
hidden is inserted between them:

```
11.DPO/Models/DpoExactPairMaterial.cs
    private static int[] EncodeSegment(BpeTokenizer tokenizer, string text)
    {
        var ids = tokenizer.Encode(text);
        if (ids.Count == 0 || !StringComparer.Ordinal.Equals(tokenizer.Decode(ids), text)) Invalid();
```

## What follows from this

In training the transition position looks like this: the input is the last character of the prompt,
the right answer is **a line feed**. In the measurement the same position looks
different: the input is the same last character of the prompt, but what is declared right is already the first
character of the answer, `st`.

That is, in this position the model predicts a line feed **exactly because
it was trained to do this**. The measured "miss" is a match with the training and not
a divergence from it.

This is confirmed also by a reading already taken: the first place in this position was taken
not by a random quantity but exactly by the line feed, the very continuation that
stood in the training string.

## What remains in force

- The measurement "exactly one position is wrong, and it is the first" remains.
- The mastering of the last position (places 580 and 446 → the first) remains: there the formats
  of the training and the measurement match.
- The verdict of the qualification remains and even becomes stronger: the only wrong
  position has an external cause, so in its own format the model
  probably reproduces the answer entirely.
- The byte-for-byte repeatability of the two runs remains.
- The refutation of my main prediction remains: the mistake is really not
  in the last position.

## What is withdrawn

- The interpretation "the model does not know that the answer begins".
- The "next question" declared in the report: whether this is a property of the material or of the model.
  The question is put wrongly, because the cause is found in the instrument.

## What this correction does NOT prove

The divergence of the formats is proved by reading the code. That correcting the separator
will really remove the wrong position is **not measured**. This is an assumption, and
it is checked by the next experiment: measure the same trained model on
a sequence joined in the same way as in the training, and compare the number of
right characters in both formats. Until this is measured, the honest wording is:
"the divergence of the formats is proved, its sufficiency as an explanation is not".

## What this means for the whole thread about the collision of corrections

The same gap of the formats is present in all experiments of the thread: the acquiring phase
everywhere trains on a string joined with a line feed, and the panel everywhere reads the prepared
pair without a separator. Hence also the known count "22 of 23": one position is wrong
for this mechanical cause.

**This does not cancel the comparisons inside the thread.** All arms are measured identically, and
the gap of the formats is identical in all of them, therefore it cancels out in the comparisons of the arms.
The quantities on which the conclusions of the thread were built, the advantages of the rows and their changes,
are not tied to this position.

**What this does cancel is something else:** the absolute statement "the model masters 22 answer
characters of 23" must not be read as a limit of the model. This is a limit of a measurement in a format different from that of
the training.
