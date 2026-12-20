# Experiment 74: the conclusion of experiment 73 stood but with a correction: ordinary forgetting gives from 8 to 41 % of the damage to the neighbours, the contradiction multiplies it 2.5–12.8 times

23 October 2026, the run `results-01`. The topic of the training is the documentation of C# code.
The trained unit is a real Transformer of the project with low-rank adapters.
The executor: Claude Opus 5 in Claude Code, the default model of the session.
The checker: an independent check was not performed.

execution_status: `COMPLETED`.
learning_validity: `VALID_FOR_NAMED_UNIT`: the "before" is trained: from zero right characters of the answer to
22 of 23 over 60 lessons of acquisition.
hypothesis_status: `PARTIALLY_SUPPORTED`: the contradiction is really to blame but not entirely:
ordinary forgetting gives a part of the damage to the neighbours, and this part is measured.

The raw files: [the summary](n63c-probe.json),
[the arm with the contradiction](A_all_stale_control/dose-curve.json),
[the arm without the contradiction](B_all_corrected_control/dose-curve.json), [the course of the work](progress.log),
the card: [COLLISION-PLAIN-FORGETTING-CONTROL-01](../../../../docs/plans/replanning-possible-diffs/experimets/cards/COLLISION-PLAIN-FORGETTING-CONTROL-01.md).

## Why this experiment was needed

Experiment 73 showed that rows that the contradiction did not touch lose the advantage and go into
minus, and I made a strong conclusion from this. The conclusion had a hole, and it is mine: **in the whole thread from
experiment 57 to experiment 73 there was no control for ordinary forgetting.** Any training on one row
shifts the weights and may worsen the others; a contradiction is not needed for that.

This experiment closes the hole. Arm B teaches a hundred lessons with **the same text that is pinned
by the preference**: there is no contradiction at all.

## Two built-in checks are passed

The arm with the contradiction matched the corresponding arm of experiment 73 **byte for byte over all hundred
lessons**. The advantage of the trained row in the arm without the contradiction stayed positive at all
hundred lessons, as it should.

## The answer counted from a common reference point

Both arms start from one state, after the correcting preference step:

| Row | Before the lessons | With the contradiction | Without the contradiction |
|---|---:|---:|---:|
| trained | +0.835611 | −0.758762 (**−1.594**) | +0.965545 (**+0.130**) |
| untrained 1 | +0.172338 | −0.065858 (**−0.238**) | +0.153790 (**−0.019**) |
| untrained 2 | +0.324272 | −0.039016 (**−0.363**) | +0.176561 (**−0.148**) |

From here a direct count:

| Row | The damage without the contradiction | The damage with the contradiction | How many times more | The share of ordinary forgetting |
|---|---:|---:|---:|---:|
| untrained 1 | −0.019 | −0.238 | **12.8** | **8 %** |
| untrained 2 | −0.148 | −0.363 | **2.5** | **41 %** |

## What this means

**The conclusion of experiment 73 stood but needs a correction.**

The main thing stood: **without the contradiction the neighbours stay in plus** (+0.154 and +0.177), and with
the contradiction **both go into minus**. The qualitative difference, the crossing of zero, is completely on
the account of the contradiction. It is exactly what turns "became worse" into "prefers the wrong text".

The correction is essential: **ordinary forgetting is not zero.** For the second untrained row it
gives 41 % of the whole damage; this part would have happened with any training, even an ideally right one.
To say "the whole damage to the neighbours is from the collision of versions" would be wrong, and in the report of experiment 73
I specify this by a separate note.

**Ordinary forgetting in its pure form is visible as a by-product.** In the arm without the contradiction the trained row
keeps improving (+0.130 over a hundred lessons), and the neighbouring ones sink slightly. This is a textbook
picture: what you teach grows stronger, the rest slowly fades.

## The limits

1. **One run per arm.**
2. **Two untrained rows are two points**, and their shares are different: 8 % and 41 %. This experiment does not give
   a single number "how much forgetting gives", and it should not: it depends on the row.
3. **Both neighbouring rows are from the same topic** as the trained one. About far topics the experiment is silent.
4. **The advantage is measured** and not the overall quality of the model.
5. **There was no independent check.** The product code is not changed; the nodes of the former experiments were only
   read.

The expense: 842 diagnostic forward passes, 2 preference steps, 200 lessons of the arms, 60 lessons
of acquisition; generations and calls of the external teacher: zero.
