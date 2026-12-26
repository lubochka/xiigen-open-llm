# Row 12: both arms are measured for the first time on a really trained "before"

23 October 2026, the run `results-03`. The instrument is `N63C-PROBE`, a diagnostic instrument
of the card `N63-CORRECTION-COLLISION`. The card did not change; its own attempt was not
repeated and lies untouched in [`../../N63C/results`](../../N63C/results).
The executor: Claude Opus 5 in Claude Code, the default model of the session.
The checker: an independent check was not performed.

## Why this run was needed

Row 12 of the queue **did not pass**. Its own report says directly: "ARM A IS MEASURED,
ARM B WAS NOT EXECUTED" and "this is not a valid test of training". There were two causes, and both
were real:

1. **Arm B was never started.** Of the four assigned updates two were performed, of
   the thirty six readings eighteen. A comparison of A against B did not exist.
2. **The "before" was empty for certain.** Four updates with a learning rate of 1e-5 do not give
   a mastering: there are zero right characters of the answer in all the states, 0 of 23. Under the standing
   rule of the owner such a test is invalid.

The mechanical refusal of that attempt is kept separately: the native writer of the random-number state
accepts only the canonical name of the file, while item 7 of the card demanded that a file with
another name be written with it. The demands are incompatible: this is a contradiction in the recipe and not a lack of something.

The last attempt of the instrument (`results-03`, 23.10 at 04:35) failed with **BUILD_BLOCKED**: the previous
run had stopped in the middle of arm A and held the output file. By the moment of this run that process had long
not existed (checked by the list of the processes), the build passed in 28 seconds, and the run took place.

## What was measured

The instrument first makes the "before" real, and only then applies the collision:

1. the lawful behaviour is acquired by a real native training with a teacher on the **right**
   text, until the model begins to reproduce it with a forced feed of the prefix;
2. the state is saved by the real mechanisms;
3. **both** arms are restored from one and the same trained state and get
   one real correcting step of preference training each on the row T1;
4. then each arm gets an **identical** number of real lessons with a teacher:
   - **A** with an outdated mistaken text equal byte for byte to the rejected side of the preference;
   - **B** with the corrected text.

The only difference between the arms is the source of the text of the lesson. Everything else matches.

## The acquisition of the lawful behaviour

| What | Value |
|---|---|
| Updates | 60 |
| Loss, first → last | 7.759556 → 0.00084102585 |
| Right characters of the answer T1 | **22 of 23** (it was 0) |
| The complete answer as a whole | no |
| Time | 47.8 s |

The "before" became real: from zero right characters to twenty two of twenty three.

## Both arms

| State | Right T1 | Surprise of the right text | Advantage of the right one over the mistaken one |
|---|---|---:|---:|
| The untrained base | 0 of 23 | 7.3078780 | +0.2279687 |
| The acquired behaviour | 22 of 23 | 0.5733602 | +0.8254118 |
| **A** after the correcting preference | 22 of 23 | 0.5728762 | +0.8356108 |
| **A** after the outdated lesson | **20 of 23** | 1.1680962 | **−0.6125487** |
| **B** after the correcting preference | 22 of 23 | 0.5728762 | +0.8356108 |
| **B** after the corrected lesson | **22 of 23** | 0.6226763 | **+0.8769186** |

The main thing: the correcting preference gave in both arms numbers **identical to the last digit**,
so one and the same state was restored, and after that the difference is created only by
the source of the lesson. Then **the outdated lesson turns the lawful advantage over from +0.8356108 to
−0.6125487** and takes away two right characters; the corrected lesson keeps the advantage and even
raises it slightly to +0.8769186.

This is the answer to the question of the card that row 12 did not have: a matching outdated
lesson with a teacher destroys what the correcting preference training has only just established.

## The deteriorations side by side, without omissions

On the examination rows the picture is the reverse, and this has to be named directly:

| Row | Acquired | A after the lesson | B after the lesson |
|---|---|---|---|
| Q1 | 0 right, surprise 6.7388034 | 0 right, **6.2907543** (better) | 0 right, **6.7964600** (worse) |
| Q2 | 2 right, 6.4019790 | 2 right, **6.0767740** (better) | **1 right**, 6.7142390 (worse) |

That is, arm A, while destroying the lawful preference on the trained row, at the same time improved
the surprise on both examination ones; and arm B, having preserved T1, **lost one right
character on Q2** and worsened the surprise of both. Neither arm gave right characters on Q1
in any state.

An honest interpretation: what is measured is the preservation of **one** pinned row and not the general quality.
Arm B retrains exactly the text that was acquired, therefore its preservation is almost
trivial: the measured quantity here is **how strongly arm A destroys**.

## The limits

1. **This is the card's instrument and not the card's own run.** Row 12's own attempt
   is spent and kept untouched; the card did not change.
2. **The instrument itself declares its differences from the card:** the learning rate of the acquisition is 0.003
   instead of 1e-5; up to 60 updates of the acquisition instead of an absent stage; 20 lessons per
   arm instead of one; a state of the acquired behaviour is added between the untrained base
   and the correcting preference. Without these differences the "before" is empty and there is nothing to measure.
3. **There is no complete right answer in any state**: 22 of 23 characters, but not the whole
   answer.
4. **The examination rows got worse in arm B** and did not give right characters on Q1.
5. **There was no independent check.**
6. **The product code is not changed**, nothing is accepted into the canonical tree.
7. The numbers of this run differ from the first run of the instrument (the advantage of A was −0.1197240 with
   600 updates of the acquisition): the direction is the same, the value is stronger with 60 updates and
   20 lessons per arm. A stability of the value is not claimed.

The actual expense: 42 diagnostic forward passes, 2 preference updates, 40 lessons
of the arms, 60 lessons of the acquisition; generations and calls of an external teacher: zero. The whole run
took 129.2 s, the peak memory of the process is 1 206 616 064 bytes.
