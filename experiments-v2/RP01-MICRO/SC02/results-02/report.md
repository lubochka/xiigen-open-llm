# A corrected setting of experiment 43: the last character is not learned by a training with a teacher either, so the former zero is explained not by the construction of the losses but by the abilities of the model

23 October 2026, the run `results-02`. The subject is the last character of an answer in a training of preferences.
The trainable unit is the Transformer of the project, the hidden size 16, one block, low-rank
adapters of rank 2 on the query and the value.
The executor: Claude Opus 5 in Claude Code, the default model of the session.
The checker: an independent check was not performed.

execution_status: `COMPLETED`.
learning_validity: `NOT_QUALIFIED`: no qualifying start could be obtained: within the assigned
ceiling of 2000 updates with a teacher the last character did not come to be guessed. This is a measured
outcome and not a refusal of the run.
hypothesis_status: `NOT_TESTED_BLOCKED_BY_CAPACITY`: a distinction of the last character from
a qualified start could not be measured, because the start was not qualified. But
something else is measured, and it is more important.

The raw files: [arm A](compare/A/arm-result.json), [arm B](compare/B/arm-result.json),
the card is [DPO-TERMINAL-TARGET-QUALIFIED-01](../../../../docs/plans/replanning-possible-diffs/experimets/cards/DPO-TERMINAL-TARGET-QUALIFIED-01.md).

## First about my error in the setting

In the card I wrote that on the set with a length of 64 arm A "works but does not see the last character",
and on this ground I chose exactly this length. **The run refuted this.**

With a length of 64 there are 64 rows of logits, row number 62 predicts character number 63, that is, exactly
the last one. So arm A **sees** it. The factor begins to work only with a length of 65, where
arm A refuses as a whole by the capacity.

The measurement showed exactly this: the arms differ only in the eighth digit after the point.

| What was compared | Arm A | Arm B | Difference |
|---|---:|---:|---:|
| Surprise of the answer, the first pair | 4.113788016764364 | 4.113787974655483 | 4.2·10⁻⁸ |
| Loss of the first preference step | 0.75090945 | 0.75090945 | zero |
| Loss of the two-hundredth step | 0.74991065 | 0.74991065 | zero |
| Rank of the last character | 98 and 41 | 98 and 41 | zero |

The fingerprints of the weights after the training differ, but this is a consequence of another order of adding floating-point
numbers and not of another behaviour. **With a length of 64 the factor does nothing.**

The arms with this are really different: the fingerprints of the source files of the trainer of preferences and of the parsing
of a pair of the variants A and B differ, the assembled libraries also differ in size and
fingerprint. This is checked and not supposed.

## The main result: the last character is not learned at all

The part of the acquisition teaches **with a teacher** by the right text. The last character is certainly
present in its targets: this is not a preference step. And all the same:

| Updates with a teacher | Loss | Last character guessed |
|---:|---:|---|
| 25 | 5.4377 | 0 of 2 |
| 100 | 5.5232 | 0 of 2 |
| 1000 | ≈4.4 | 0 of 2 |
| **2000 (the ceiling)** | **4.3106** | **0 of 2** |

Eighty inspections, each time zero. The loss fell from 5.52 to 4.31 and reached a plateau. The rank
of the right last character at the start is **100** in the first pair and **41** in the second, that is, it
stands far beyond the first places.

Hence the direct conclusion for the sake of which the setting was made: **the former zero on the last character in
experiment 43 must not be attributed to the construction of the losses of a training of preferences.** The model does not
acquire this character even when it explicitly enters the targets of a training with a teacher. The reason is in the abilities
of the model itself: the hidden size 16, one block, adapters of rank 2 only on the query and the value,
a frozen base.

This narrows the diagnosis and removes a false accusation from the factor that was checked.

## But the preference at the last position shifts all the same

If one looks not at "whether the character is guessed among all 256" but at "what the model prefers of two
candidates", the picture is different and encouraging:

| Pair | Gap before the preferences | Gap after 200 updates | Growth |
|---|---:|---:|---:|
| the first | 0.223611 | **0.391076** | +75 % |
| the second | 0.399679 | **0.418243** | +4.6 % |

The choice between the two candidates at the last position **is right for the right side both before and
after**, and the gap grew. So the last position is not at all invisible to the losses with a length of 64:
a training of preferences really forms it. Simply, with a rank of 100 this is not enough to reach the first place
among the whole vocabulary.

On the side of the rejected text the shift is also visible: its rank worsened from 113 to 122 and from 66 to 68,
that is, the model came to think worse exactly of the rejected variant. This is the expected
direction of a training of preferences.

## The price for the other positions

| Indicator | Before | After |
|---|---:|---:|
| Right characters in the answer | 7 of 48 | **6 of 48** |
| Surprise of the answer | 4.1171 | 4.1138 |

One right character is lost in both arms. The surprise improved barely. That is, two hundred
preference updates cost one right position in the rest of the answer.

## What stayed unclosed

The question of the analysis, "does a training of preferences distinguish the last character from a qualified
start", **remains without an answer**, and this must be said directly. A qualified start on this
model is unreachable. To reach it, another configuration is needed: a larger hidden size,
a larger rank of the adapters or an unfreezing of the output head. Any of these steps is a separate
product decision and not an edit inside this card.

The right next setting, if Luba assigns it: the same check on a model that
is able to learn the last character, and with a length of 65, where the factor really works.

## The limits

1. **The ceiling of the acquisition was not fitted to a success.** 2000 updates are assigned before the run and
   recorded in the card; the failure to reach is honestly declared.
2. **The length of 64 was chosen by me by an erroneous reasoning**, and this is corrected above by a measurement and not
   by a silence. The refusal of arm A with a length of 65 was not rechecked here: it was measured earlier.
3. **One minimal contrast pair is measured** and not the general quality of the model.
4. **All the readings are taken with a prompting by the teacher**; a free generation was not checked.
5. **One run per arm.**
6. **There was no independent check.** The product code did not change; the sources and both variants
   of the factor of the node of experiment 43 were only read.

Separately about a technical hitch: the first start refused before any training with a message about
a missing directory of the arm: the bridge requires it and the claim for the training in advance, and in the original node
they were created by a separate scenario of the phase, which I did not copy. Not a single update of the weights happened
with this; the entry is supplemented with the creation of the directory and of the claim, the run is performed anew in
`results-02`.

The expense: the acquisition 2000 updates with a teacher per arm plus 160 diagnostic forward
passes, the training of preferences 200 updates per arm, the panels of 7 forward passes each;
generations and calls of an external teacher: zero.
