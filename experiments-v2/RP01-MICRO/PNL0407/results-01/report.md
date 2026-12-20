# The panel on the experiments 04, 05, 06 and 07: there was no training in any of them: zero right characters in all nine states

23 October 2026, the run `results-01`. The topic of the training is the documentation of C# code.
The executor: Claude Opus 5 in Claude Code, the default model of the session.
The checker: an independent check was not performed.

execution_status: `COMPLETED`.
learning_validity: `NOT_QUALIFIED`: on not one of the saved states did the model give out a
single right character of the answer. This is exactly the measured outcome of the panel and not its refusal.
hypothesis_status: `SUPPORTED_FOR_NAMED_METRIC`: the assertion of the analysis being checked, "the acquisition is not
proved", is confirmed by a direct reading.

The raw files: [the readings of the panel](panel.json), [the course of the work](progress.log), the card is
[SAVED-STATE-PANEL-0407-01](../../../../docs/plans/replanning-possible-diffs/experimets/cards/SAVED-STATE-PANEL-0407-01.md).

## What the panel did and what it did not do

It opened nine states only for reading: the common published base point and two
saved outcomes of each of the four experiments. There was no training: zero steps of an optimiser,
zero backward passes, zero writings into the directories of the experiments. The last is checked separately: after
the run the working tree in the directories of the saved experiments and in the storage of trained artefacts did not
change by a single file.

## The answer: there was no training in any experiment

| Experiment | Lesson | Characters of the answer guessed | Whole |
|---|---|---|---|
| 04, 05, 06, the starting point | the first | **0 of 33** | no |
| 04, 05, 06, the starting point | the second | **0 of 33** | no |
| 04, 05, 06, the outcome of arm A | the first | **0 of 33** | no |
| 04, 05, 06, the outcome of arm A | the second | **0 of 33** | no |
| 04, 05, 06, the outcome of arm B | both | **0 of 33** | no |
| 07, the starting point | the only one | **0 of 46** | no |
| 07, the outcome of both arms | the only one | **0 of 46** | no |

This is not "it almost worked out". The average rank of the right character is **294 and 304** for the experiments 04–06 and
**352** for experiment 07. That is, the right characters stand about at the three-hundredth place among all
the variants both before the updates and after them.

## How far the state shifted at all

| Experiment and lesson | Surprise before | Surprise after | Advantage before | Advantage after |
|---|---:|---:|---:|---:|
| 04–06, the first | 7.209176 | 7.206107 | +0.015128 | +0.020953 |
| 04–06, the second | 7.342259 | **7.342566** | −0.050145 | **−0.051518** |
| 07, the only one | 7.727688 | 7.725841 | +0.129083 | +0.132634 |

On the second lesson of the experiments 04–06 it became **worse by both indicators**: the surprise grew, and
the advantage went further into minus. That is, the two updates did not simply teach nothing: on one of
the two lessons they shifted the model towards the erroneous text.

The weights with this really changed: the fingerprint of the starting point is `00b0e927…`, the fingerprint of the outcome
of the experiments 04–06 `a5d3dc10…`, of the outcome of experiment 07 `ab7728a8…`. There was a writing of the parameters; there was no
effect on the answer.

## The control of a constant answer is to be read with care

Formally the control says "not constant": the advantage is positive on the first lesson and
negative on the second. But with zero right characters this is not a sign of a distinction but the toss of a coin:
the model slightly prefers the right text on one lesson and the erroneous one on the other, and
**it behaved exactly so before any training already**. The signs of the advantage before and after match.

## A confirmation of the guess of the analysis about the match of three experiments

The analysis supposed that the experiments 04, 05 and 06 have matching initial and final fingerprints, and one
panel need not be paid for three times. The panel confirmed this and strengthened it: **all six saved
outcomes of these three experiments are the same byte for byte**: the fingerprint of the file is `f0135918…` both for arm A and
for arm B, and in all three experiments. Experiment 07 has its own common fingerprint `24511f71…`, the same for both
arms.

This is good news for the resource experiments themselves: the equality of the arms for the sake of which they were set
is fulfilled literally byte for byte. The bad news is in something else: equal arms were compared on a trajectory
that taught nothing.

## What this means for the four experiments

Their resource numbers remain right observations **about the cost**: minus 312 328 bytes for experiment 05,
minus 467 944 for experiment 06, minus 646 816 for experiment 07 and so on. These numbers are measured on
trajectories that are the same byte for byte, and this is proved.

What they lack, and now this is proved and not supposed, is a connection to a training
that took place. The phrase "the same training work, but cheaper" is not grounded for them: a training work in
the sense of an acquisition of the answer did not happen. The right next step is the same one that worked in the repetition
of experiment 02: to take an already ready trained start and to measure the saving on it.

## The limits

1. **The panel trains nothing** and therefore can neither improve nor spoil the result. It
   measures only what is already recorded.
2. **Zero right characters on one or two updates does not prove that the factors themselves are bad.**
   It proves that with such a budget no conclusion about a training may be drawn.
3. **All the readings are taken with a prompting by the teacher.** A free generation was not checked.
4. **The panel does not restore the binding of arm B of experiment 05 to the build actually executed**:
   this is a separate question named by the analysis, and it remains open.
5. **There was no independent check.** The product code did not change; the saved states
   were opened only for reading.

The expense: nine loadings of a state, 14 forward passes, zero steps of a training, zero backward
passes, zero accesses to an external teacher. The whole run is about 80 s.
