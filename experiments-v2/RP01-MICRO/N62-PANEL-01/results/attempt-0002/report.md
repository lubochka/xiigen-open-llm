# N62-PANEL-01: a diagnostic panel for position 04 of the queue

The date: 27 October 2026. The card: **N62-R1**, the experiment **N62-R1-01**, the row of the queue **04**.
The role: reading of already saved states. **There was no training**: zero calls of Train,
zero steps of the optimizer, the product meter compared the snapshot of the weights before and after
each reading and confirmed `stateUnchanged = true` in all four cases.

## Why the panel was needed

The original experiment compared two arms on the weights and on the allocated memory, but about the
main thing, whether the student mastered anything at all, it said nothing. This is written in
its own bridge word for word:

> "Evaluate/Generate are not called; the quality of the answers is not measured here"

The audit of 23 October therefore demanded: first build a panel from the saved
states and **do not pay for a new training**; if the panel shows only 0 → 0,
the training qualification did not take place.

## What was measured

The two lessons are a mirror pair. In the first the method returns "the first minus the second",
in the second "the second minus the first"; their right answers are opposite. Such a pair
catches a student that simply always answers one and the same: it will get exactly
a half.

For each state and each lesson the following are measured: the likelihood of the right answer,
the likelihood of the wrong one, their gap, the freely generated answer, the match with
the exact right answer and the number of matching leading words.

The material is the same as in the experiment: `train.jsonl`, the checksum
`abb353b31fd5c973fe2e84efbb91e465bf9027a90e870903f36ca66718c78a41` is verified.
The base is the same: the configuration `e1f960b8…`, the tokenizer `e51c91d8…`, the weights of the base
`a65887cc…`, 55 records of the checkpoint and 39 base parameters are checked.

## The first measurement: the saved states of the experiment

| state | gap D-T1 | gap D-T2 | right sign | exact answer | matching words |
|---|---:|---:|:---:|:---:|---|
| the base before the training | +0.0151 | −0.0501 | 1 of 2 | 0 of 2 | 0/8 and 0/8 |
| arm A, 2 updates | +0.0210 | −0.0515 | 1 of 2 | 0 of 2 | 0/8 and 0/8 |
| arm B, 2 updates | +0.0210 | −0.0515 | 1 of 2 | 0 of 2 | 0/8 and 0/8 |

This is read as follows. On the first lesson the gap was positive **even before the training** and
grew by 0.0058. On the second lesson it was negative, that is, the student
preferred the wrong answer, and after the training it became **slightly worse**. The free
answers both before and after are an incoherent set of tokens, not one matching word.

This is exactly the signature of a constant answer, for the sake of which the pair was taken as a mirror one:
the student leans to "the first minus the second" in both cases, therefore it hits
one lesson of two both before and after. There is no gain.

**The conclusion for position 04: the training qualification did not take place.** 0 of 2 → 0 of 2 on
the exact answer, 0 of 8 → 0 of 8 on the words, 1 of 2 → 1 of 2 on the sign of the gap.
Two updates did not teach anything that is visible in the answers.

Separately confirmed is what the experiment itself claimed: arms A and B gave numbers **identical
bit for bit** on all axes. The factor of comparing bytes instead of an element-by-element
traversal does not influence the result of the training, but it had nothing to measure either.

## The correction and the repeated measurement

The audit named what to do if the qualification is not passed: take an already existing
suitable trained start. The package assigned as such a start is
`_shared-learned-starts/h512-dt-segmented/v1`. Its fitness is checked not by taking its word
but by a match of the passports: it has **the same checksum of the configuration
file** `e1f960b8…`, **the same tokenizer** `e51c91d8…` and **the same two
lessons word for word**; the passport declares `status: COMPLETE`,
`learning_qualified: true`, `acquired_ids: [D-T1, D-T2]`, 1000 steps of the optimizer.

| state | gap D-T1 | gap D-T2 | right sign | exact answer at the beginning | matching words |
|---|---:|---:|:---:|:---:|---|
| the base before the training | +0.0151 | −0.0501 | 1 of 2 | 0 of 2 | 0/8 and 0/8 |
| the saved A, 2 updates | +0.0210 | −0.0515 | 1 of 2 | 0 of 2 | 0/8 and 0/8 |
| the trained start, 1000 steps | **+0.3681** | **+0.3316** | **2 of 2** | **2 of 2** | **7/8 and 8/8** |

The likelihood of the right answer of the trained start is −0.000166 and −0.000168 against
−7.21 and −7.34 of the saved states. The free answer on the second lesson comes out
word for word: "Returns the second argument minus the first argument."

This is what a mastering looks like. The difference from the saved states is not in tenths but
in four orders of magnitude of the likelihood and in the very presence of a meaningful answer.

## What is honestly not proved here

The exact answer is counted **by the beginning of the string** and not by the whole of it: the generation does not
stop at the end of the sentence and goes on outputting garbage up to the limit of
256 tokens. The right sentence is output entirely and word for word, but after it there is
noise, therefore a comparison of the whole string gives "no". This is a property of the generation and not
of the training, and it is shown next to it and not hidden.

The panel does not explain why two updates gave nothing: it only
measures this. It also does not carry the conclusion over to the B arms of other positions: positions 05, 06
and 07 have their own saved states, and 07 has a different final
checksum.

The comparison "2 updates against 1000" is not an A/B comparison of a factor: these are
different budgets of training. It answers only the question of the audit, what
a qualified mastering looks like on these same two lessons.

## What this changes for the queue

Position 04 is closed as a diagnostic one: the answer is obtained, it is negative.
The saved states of N62-R1-01 **are not fit** as a proof of a mastering, and
the resource result of the experiment (minus the allocated memory) remains right only as
a mechanical observation inside a run that taught nothing.

The next step according to the audit is not a repetition of the same run but a new A/B check
of the resource factor on top of a qualified start, where there is something to preserve.
The panel is already ready for this: it reads any state from its path and computes the same
axes.

## The files

`Program.cs`, `Panel.csproj`, `References.props`, `Run.ps1` are the node of the panel;
`results/attempt-0001/` is the first measurement (three states);
`results/attempt-0002/` is the repeated measurement after the correction (four
states), `comparison.json` and this report.
The receipts of the product meter are in
`training-artifacts/experiments/code-documentation-simulation/n62-panel-01-*`.
