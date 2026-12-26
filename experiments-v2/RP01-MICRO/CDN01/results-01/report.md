# Experiment 71: the model goes deaf because it learns both texts as admissible, and the two illnesses turned out to be different

23 October 2026, the run `results-01`. The topic of the training is the documentation of C# code.
The trainable unit is a real Transformer of the project with low-rank adapters.
The executor: Claude Opus 5 in Claude Code, the default model of the session.
The checker: an independent check was not performed.

execution_status: `COMPLETED`.
learning_validity: `VALID_FOR_NAMED_UNIT`: the "before" is trained: from zero right characters of the answer to
22 of 23 over 60 lessons of acquisition.
hypothesis_status: `SUPPORTED_FOR_NAMED_METRIC`: of the three explanations declared in advance
**the first** was confirmed, the two others are refuted by the measurement.

The raw files: [the summary](n63c-probe.json),
[the arm of continuous spoiling](A_all_stale_diagnosed/dose-curve.json),
[the arm of five cycles](B_five_cycles_diagnosed/dose-curve.json), [the course of the work](progress.log),
the card: [COLLISION-NUMBNESS-CAUSE-01](../../../../docs/plans/replanning-possible-diffs/experimets/cards/COLLISION-NUMBNESS-CAUSE-01.md).

## The built-in check: the diagnostics did not influence the run

The advantage over **all one hundred lessons** matched experiment 69 byte for byte. Only readings were added, the training
is not changed: this is checked and not merely stated.

## The answer: the model learns both texts as admissible

Here is what happens at the peaks of the repair in the arm with the cycles:

| Lesson | Surprise of the **right** one | Surprise of the **mistaken** one | Advantage |
|---:|---:|---:|---:|
| 20 | 0,5002 | 0,9633 | +0,4631 |
| 40 | 0,5474 | 1,1236 | +0,5761 |
| 60 | 0,5262 | 0,7301 | +0,2039 |
| 80 | 0,5400 | 0,6586 | +0,1186 |
| 100 | **0,5636** | **0,6276** | **+0,0640** |

**The surprise of the right text does not grow.** It stays at about 0.55 for all one hundred lessons:
the model is as sure of the right answer as it was.

**It is the other side that collapses.** The surprise of the mistaken text falls from 0.96 to 0.63:
the model becomes more and more sure of the **mistaken** variant. By the hundredth lesson both estimates almost
matched: 0.56 and 0.63.

This is the mechanism. The two texts differ by **one character**, and the model is trained now on
one of them, now on the other. It does exactly what it is trained to do: **it learns that both are admissible.**
The fading of the preference is not a breakage but the right answer to a contradictory training.

## The two other explanations are refuted

**A loss of the general confidence: no.** A surprise of the right text of 0.56 is a high
confidence and not a blurred distribution. The model did not "drift away"; it remained confident, only
now in two variants at once.

**The parameters running into a ceiling: no.** The length of the vector of the trainable parameters grows monotonically for all
one hundred lessons, without a plateau:

| What | Beginning | End | Growth |
|---|---:|---:|---:|
| the entry matrix of the adapters | 14.0587 | 15.4501 | +9.9 % |
| the exit matrix of the adapters | 5.5673 | 7.5813 | **+36.2 %** |
| the largest value by modulus | 0.22167 | 0.30305 | +36.7 % |

The weights go on moving. The training did not run into anything: it goes on and leads the model exactly
where the lessons lead it.

## An unexpected side result: the two illnesses are different

The mechanism of the continuous spoiling is **the opposite one**:

| Lesson | Arm A: the right one | Arm A: the mistaken one | Advantage |
|---:|---:|---:|---:|
| 1 | 0,7181 | 0,9389 | +0,2209 |
| 30 | 1,2558 | 0,5948 | −0,6610 |
| 100 | **1,4197** | 0,6609 | −0,7588 |

Here the surprise of the mistaken text shows almost no change (0.59…0.66), and **that of the right one grows
twofold**: the model forgets the right answer.

That is, these are two different illnesses:

| | Continuous spoiling | Cycles of spoiling and repair |
|---|---|---|
| What happens | **forgets the right text** | **accepts both texts** |
| The right answer | gets worse, 20 characters of 23 | is preserved, 22 of 23 |
| The confidence in the right one | falls by half | does not change |

They have to be treated with different means, and the general conclusion "the advantage fell" hid this difference.

## What follows from this

1. **The fading is not a defect of the instrument of repair.** Experiment 70 looked for something to cure it with and did
   not find it; now it is clear why. There is nothing to cure: the model correctly learned what it was
   shown.
2. **The remedy is not in the repair but in not giving contradictory lessons mixed together.**
   If one and the same question is trained now with one answer, now with another, the model will naturally
   come to "both are right".
3. **What has to be watched is the surprise of the mistaken variant and not only the advantage.** It is the one
   that collapses first and warns in advance of an approaching fading.

## The limits

1. **One run per arm.** The diagnosis rests on the monotonicity of five points and on the built-in
   check of the match with experiment 69.
2. **The three named causes do not exhaust all possible ones.** The experiment told exactly these apart, and honestly
   did so.
3. **The length of the vector of the parameters is a rough measure**: it shows that there is movement, but not
   which weights exactly changed.
4. **The retention of one pinned row is measured** and not the overall quality of the model.
5. **There was no independent check.** The product code is not changed; the nodes of the former experiments were only
   read.

The expense: 442 diagnostic forward passes, 2 preference steps, 200 lessons of the arms, 60 lessons
of acquisition; generations and calls of the external teacher: zero.
