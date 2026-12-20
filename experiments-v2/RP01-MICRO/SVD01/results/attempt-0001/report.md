# SVD-DIRECTED-TARGET-01: the saved right side of the decomposition returns the direction of a transition

The subject of the training is orchestration: the order of the stages of a task. The trainable mechanism is the native counters
of co-occurrence → a positive mutual information → a truncated decomposition by the power method from
project 34; this is neither a further training of a neural network nor a low-rank adapter.
The executor: Claude Opus 5 in Claude Code, the default model of the session.
The checker: an independent check was not performed.

execution_status: `COMPLETED`.
learning_validity: `VALID_FOR_NAMED_UNIT`: the unit is a directed factorisation
(the trainer `E10FactorProbe.FitForProbe` → the changed state: the saved sides of the decomposition →
the consumer: the choice of the best candidate by a scalar product).
hypothesis_status: `SUPPORTED_FOR_NAMED_METRIC` on two axes: "right answers on five assigned
requests after the training" and "the error of the restoration of the directed matrix".

The raw files: `metrics.json`, `predictions.jsonl` (all 30 decisions), `verdict.json`, `source-manifest.json`,
`native-copy.diff` (the differences of the laboratory copy from the pinned source), `train.json` and
`exam.json` in the root of the node, `candidate.md`.

## The conclusion

The matrix of transitions is **a directed one**: "got the task → checked it" occurs 400 times, and there is no reverse
transition at all. The decomposition honestly computes both sides, the left and the right, but the original code
keeps only the left one and then compares two events by **one and the same** side. What comes out is
a likeness of contexts and not a transition.

The keeping of the already computed right side and the reading "the left side of the observed one · the right side
of the candidate" returned the direction: 5 right answers of 5 against 2 of 5, and all three directed
transitions against zero. The error of the restoration of the directed matrix fell from 6.33 (this is **greater** than the norm
of the matrix itself, 5.29) to 2.0·10⁻¹⁵, that is, to the machine precision.

The payment is measured and named: the keeping of the right side costs exactly one additional array of
500 × 30 double-precision numbers, 120 000 bytes of the held state and as many of allocations at
the training.

## The table "before" and "after" on one and the same five requests

| Condition | Right of 5 | Directed of 3 | Controls of the waiting of 2 | Answers with a zero score |
|---|---:|---:|---:|---:|
| The control (A), before | 3 | 1 | 2 | 3 |
| **The control (A), after** | **2** | **0** | 2 | 0 |
| The change (B), before | 3 | 1 | 2 | 3 |
| **The change (B), after** | **5** | **3** | 2 | 0 |
| The common counting reference, before | 3 | 1 | 2 | — |
| The common counting reference, after | 5 | 3 | 2 | — |
| The constant answer "got the task" | 1 | 1 | 0 | — |

The analytical lower control matched the one assigned by the card: a constant answer gives 1 of 5
(directed 1 of 3, controls 0 of 2). The common counting reference, an unchanged counter of pairs, gives
5 of 5 after the training: the assigned order is **certainly learnable**, and the failure of the arm "control" is
a property of the way of reading and not of the data.

The training really took place in both arms:

| What is checked | Before | After |
|---|---|---|
| The positive mutual information "waiting for an input → waiting for an input" | 0.9976 | 1.9970 |
| The sum of the transitions from "waiting for an input" | 300 | 600 |
| The three main singular values | 0.9976 · 0.9976 · 0 | 2.584 · 2.583 · 2.582 |
| The controls of the waiting are right in both arms | 2 of 2 | 2 of 2 |
| The asymmetry of the active block | 0 | 2.5844 |

Before the lessons the matrix is **symmetric** (only the diagonal: two states of waiting), therefore both arms
behave in the same way, 3 of 5. The asymmetry appears together with the working cycle, and exactly then
the way of reading begins to decide.

## Concrete improvements

1. **The direction is acquired.** All three transitions of the working cycle are right in the arm "change"; the arm
   "control" has no right ones. The score of the chosen candidate of "change" equals exactly the value
   of the trained matrix: 2.584361 for "got the task → checked it", 2.584361 for
   "checked it → saved it", 2.580750 for "saved it → got the task".
2. **The restoration of the matrix.** The Frobenius norm of the error: the symmetric assembly 6.327, the directed
   assembly 2.0·10⁻¹⁵ with the norm of the matrix itself 5.291. The symmetric assembly errs more strongly than if
   it predicted zeros.
3. **The acquisition is confirmed.** The arm "change" got two completely new right
   directed answers with a positive trained transition; the third went from a zero tie into
   a real positive answer.
4. **The left sides of the arms matched bit for bit** in both states (the greatest difference is exactly 0).
   The keeping of the right side did not change what was computed; so the difference is given only by which side
   is read.

## The concrete deteriorations

1. **The memory grows, and this is an honest price.** The held trained state is 120 000 bytes for "control"
   against 240 000 for "change"; the allocations at the training are 7 577 464 against 7 697 488 bytes:
   a difference of 120 024 bytes, that is, exactly the second array of 500 × 30. The arm "control" did not
   allocate this array: it was not given a free keeping.
2. **The arm "control" became worse after the training: 3 of 5 → 2 of 5.** This is not noise. The only
   directed "right" answer before the training was a tie with zero scores on an untrained row
   (0 non-zero cells, the sum of the transitions 0). After the training the symmetric assembly gives the greatest
   score to the observed event itself, and this accidental point is lost.
3. **There is nothing to attribute to the time.** The trainings took 449.3 / 406.4 / 394.7 / 413.1 ms in the order
   of the start; the first includes the just-in-time compilation. The readings are 1.41 / 0.30 / 0.30 / 0.25 ms, the allocations per
   reading 40 bytes in each condition. One pair of runs in a fixed order does not prove
   a stable difference in time, and it is not declared.
4. **The controls of the waiting do not distinguish the arms**: 2 of 2 everywhere. There the transition goes into the same event, and both
   sides give one answer.

## Raw examples

| Request | What was observed | Reference | The control (A) after | The change (B) after |
|---|---|---|---|---|
| dir-01 | `receive_task` | `validate_task` | `receive_task`, the score 2.583622; the score of the reference 0.000446 | `validate_task`, the score 2.584361 = the score of the reference |
| dir-12 | `validate_task` | `persist_task` | `validate_task`, the score 2.583230; the score of the reference −0.000814 | `persist_task`, the score 2.584361 = the score of the reference |
| dir-20 | `persist_task` | `receive_task` | `persist_task`, the score 2.582449; the score of the reference 0.000153 | `receive_task`, the score 2.580750 = the score of the reference |

The arm "control" after the training confidently answers "this very same event": its score is ≈2.58, and
the score of the right next event ≈0. It learned "who is like whom" and not "what goes next".

| Request | State | Score of the chosen one | Non-zero cells of the trained row | Zero tie |
|---|---|---:|---:|---|
| dir-20 | before | 0.000000 | 0 | **yes** |
| self-33 | before | 0.997594 | 1 | no |
| dir-20 | after (the change) | 2.580750 | 1 | no |

This is the difference between an accidental hit and an acquisition: before the training the "right" answer of dir-20
was the choice of the first candidate with all the scores zero on a row where there was not a single transition.

## The fitness of the directed mode and of the mode of likeness

Both modes remain needed, and the experiment separates this explicitly:

- **The directed mode** (the left side of the observed one · the right side of the candidate) restores
  the matrix of transitions itself with the machine precision. It is needed where the question is "what next".
- **The mode of likeness** (the left side of both parts) gives a symmetric closeness of the original contexts.
  On this set it is unfit for "what next", but this does not make it useless: it is exactly such
  a symmetric closeness that the search of nearest neighbours reads. The experiment **did not measure** the quality of the search
  of similar ones and did not check whether it is better from this edit: there is no such measurement here.

Hence the practical conclusion: this is not a replacement of one mode by another but a separation of two consumers.

## The limits of the conclusion and the historical connection

- The set is a synthetic one, of one subject: five events, 600 and 2400 training tokens, five requests. This
  is a check of an acquisition and of a reading of familiar transitions, **not a test of a generalisation to unknown texts**.
- The external limit of the size of the corpus, the automatic division and the division of words into parts were not
  started: the training and examination data are assigned by the card. This is **not a full
  reproduction of the original experiment** and not a check of the neural part of RP01.
- A match with the earlier mentioned successful transfer "matrix → search of nearest neighbours"
  is **not proved** by this experiment and was not checked.
- The rule `dot > bestScore`, the order of the candidates 0…499, the vocabulary 500, the rank 30, ten iterations and
  the seed 42 did not change; the smoothing, the cutting, the mask of itself, the normalisation and the tokenizer did not either.
- One run in a fixed order of the conditions. The difference in the quality and in the error of the restoration
  is deterministic by construction, there are no assertions about a stability of the time.

## The candidate of a future change

The product code was not changed by this experiment. The address:
`34.Experiments/Experiments/E10SvdPmiEmbedding.cs`: the method of the decomposition (lines 126–186) must
return both sides, and the choice of the candidate (lines 189–201) must for a directed prediction
read the left side of the observed one and the right side of the candidate. For the consumer of likeness and of the search
of nearest neighbours a separate explicitly named mode of the left side is kept. The analysis of the candidate is
next to it in `candidate.md`. A transfer into the product is a separate decision of Luba; the common list of possible edits
is not changed by this experiment.

The actual budget matched the assigned one: 4 trainings of the decomposition, 2 trainings of the common reference,
20 requests of the decomposition, 10 requests of the reference. The diagnostics (the asymmetry, the norms of the restoration,
the comparison of the left sides) are performed after the training and the reading, outside the measured parts, and took
a separately accounted time.

The environment: the development kit `dotnet` 10.0.302, the working environment `net9.0` (execution on .NET 9.0.18).
The build passed without warnings, the only permitted entry ended with a zero code.
The copies of `Native/MarkovChain.cs` and `Native/ExperimentTypes.cs` are equal to the sources byte for byte; the pinned
fingerprint of the source of the factorisation `bc1d6b1733a615ce8c3b455867e2622fd0eabc29` matched.
