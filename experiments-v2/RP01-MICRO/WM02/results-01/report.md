# The balanced experiment 14: the rule of the margin does not improve the distinction of the routes but turns a cautious refusal into a confident error

23 October 2026, the run `results-01`. The subject is the routing of requests to the wiki of the project.
The trainable unit is the linear classifier by words from the code of the project, copied byte for byte.
The executor: Claude Opus 5 in Claude Code, the default model of the session.
The checker: an independent check was not performed.

execution_status: `COMPLETED`.
learning_validity: `VALID_FOR_NAMED_UNIT`: the training took place in both arms: from zero rightly
chosen routes to five of eight, with answers of four different classes and not of one.
hypothesis_status: `REFUTED_FOR_NAMED_METRIC`; the axis: the distinction of the routes on a balanced
set. The rule of the margin did not improve it.

The raw files: [arm A](A/report.json), [arm B](B/report.json), [the comparison](comparison.json),
the card: [WIKI-MARGIN-BALANCED-01](../../../../docs/plans/replanning-possible-diffs/experimets/cards/WIKI-MARGIN-BALANCED-01.md).

## What this setting mended

In the original experiment 14 the training set contained **one class**. Therefore the "two right rows of
four" of the arm with the margin exactly matched what a model always answering
with the only class learned would give. The analysis named this directly and required a balanced set.

Here there are four classes of two lessons each, including **an explicit refusal** ("this is not a question to the wiki"), and eight
examination rows written in other words and not by rearranged words of the lessons. The code
of both models is copied **byte for byte**; separately it is checked that the sets of labels of the arms are the same:
fifteen each before and after the training. The only difference is the rule of the update.

## The balanced set did its work

| Check | It was in experiment 14 | It became here |
|---|---|---|
| Different classes in the answers | one | **four** in both arms |
| How much a constant answer would give | 2 of 4, the same number as came out | **2 of 8**, three times less than reached |
| Rightly chosen after the training | 2 of 4 | **5 of 8 in both arms** |

Now the matches cannot be explained by a constant answer: the model really distinguishes
the routes. This is the answer to the main question of the analysis, and it is a positive one, but it refers to **the set**
and not to the rule being checked.

## The rule of the margin: it works but improves nothing

| Indicator | Arm A, to update when wrong | Arm B, to update until there is a margin of 0.10 |
|---|---:|---:|
| Updates of the model | 4 | **16** |
| Rightly chosen | 5 of 8 | 5 of 8 |
| **Erroneously chosen** | **0** | **2** |
| Postponed until a second pass | 3 | 1 |
| **The right label without an account of the status** | **7 of 8** | **5 of 8** |
| Bytes allocated | 385 184 | 395 648 |
| The time of training, ms | 3.997 | 5.282 |

By classes both arms matched completely: the router 2 of 2, the code trace 1 of 2, the generator
of documentation 2 of 2, the refusal 0 of 2. Four superfluous passes over the lessons bought not one right
answer.

## Where exactly arm B lost: on the refusal

| Row | Reference | Arm A | Arm B |
|---|---|---|---|
| Q1, Q2 | the router | right, chosen | right, chosen |
| Q3 | the code trace | right, chosen | right, chosen |
| Q4 | the code trace | not the wiki, a second pass is needed | not the wiki, a second pass is needed |
| Q5, Q6 | the generator of documentation | right, chosen | right, chosen |
| **Q7** | **not the wiki** | **not the wiki, a second pass is needed** | **the generator of documentation, chosen** |
| **Q8** | **not the wiki** | **not the wiki, a second pass is needed** | **the generator of documentation, chosen** |

This is the main result of the experiment. On two outside requests, about a translation of a greeting and about
a trip to the sea, arm A **recognises the label rightly** ("this is not a question to the wiki") but does not gain
confidence and honestly postpones the decision. Arm B on the same two rows **confidently
sends them to the generator of documentation**.

A false capture of outside requests: zero in arm A, two of two in arm B.

The rule of the margin is arranged so that it trains further until there is confidence. On a balanced set this
means not "distinguishes better" but "stops doubting where it was right to doubt".

## The answer to the question of the analysis

The working of the condition is confirmed: 16 updates against 4. But for the common router
the rule **is not fit in this form**: the distinction did not grow, but two cautious refusals
turned into confident errors. If the rule of the margin is to be transferred, it needs a protection of the refusal,
for example not to raise the confidence on rows of the class "not the wiki".

## The limits

1. **This is a linear classifier by words** and not a neural model. The conclusion concerns the rule
   of the update in it.
2. **Eight lessons are still a tiny set.** The absence of a gain on it does not prove that
   the rule is useless at a real volume of data; it proves that on a balance of four
   classes there is no gain, and there is harm on the refusal.
3. **The examination paraphrases are written by a person** and could accidentally turn out simpler or
   harder than the lessons. The row Q4 was given by neither arm; this is a limitation of the set and not of the factor.
4. **The difference in the number of parameters is explainable and is not a second factor**: 930 in arm A
   against 1440 in arm B, because the features are created lazily at an update, and arm B
   was updated four times more often. The sets of labels of the arms are the same, fifteen in both.
5. **One run per arm**, the time is noisy.
6. **There was no independent check.** The product code was not changed; the node of the original experiment 14
   was only read.

Separately I will note a technical hitch: the first start went through with both arms but fell at the step
of the comparison because of my error in the scenario of the comparison: a real line feed got into a line instead of
its notation. The arms with this did their work and were saved; the comparison is restarted separately, without
a repeated training. The readings of the arms were not touched.
