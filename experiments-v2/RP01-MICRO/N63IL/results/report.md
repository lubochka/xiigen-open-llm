# The first measurement of experiment 11: the recipe of the card does not reach its own factor

23 October 2026. This is **the first measurement** of the experiment
"screening out a row that is too long before it reaches the trainer", performed word for word according to the text of the card.
The full report and the second measurement after the correction are next to it:
[`../results-after-fix/report.md`](../results-after-fix/report.md).

execution_status: `COMPLETED`: both arms worked to the end and returned a result.
learning_validity: `NOT_EVALUATED`: there was no training in either arm.
hypothesis_status: `OPEN`: the factor of the experiment is not checked.

## What happened

The card prescribes building the identifier of the source of a lesson from the name of the file and the content, and
the list of the lessons from one hundred repetitions of the triple [`One.cs`, `Two.cs`, `Long.cs`]. With such a construction
the identifier is the same for a hundred presentations of one lesson, and the native passport of the training refuses **before**
the check of the length:

```text
TRAINING_SOURCE_ID_DUPLICATE — Training source ids must be unique.
```

| Arm | Fed | Result of the call | Updates | The weights changed |
|---|---|---|---|---|
| A (as it is now) | 300 | refusal `TRAINING_SOURCE_ID_DUPLICATE` | 0 (1000 → 1000) | no |
| B (the edit) | 200 | refusal `TRAINING_SOURCE_ID_DUPLICATE` | 0 (1000 → 1000) | no |

Both arms refused **identically and for one and the same cause**, therefore the only factor
of the experiment, the length admission, was not observed in this measurement at all.

## What this proves

That the recipe of the card in a word-for-word execution does not reach its own goal: the protection against
repeating identifiers works earlier than the length protection. This is a real observation about
the product code and not a failure of the wrapper: not one guard was bypassed, the trainer was called in the standard way.

## What was done next

The number of the presentation is put into the origin of the identifier (`fixture/One.cs#7`), the content of the lesson did not
change. The second measurement with this edit is performed in a separate root and kept entirely;
the first measurement is not rewritten here.

The start of both arms in this measurement was right and identical: the accepted set number 2, the step
of the optimizer 1000, matching fingerprints of the manifest and of the state of the model.
