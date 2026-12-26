# Experiment 94: a preference step won back +0.005 against +0.985 for ten lessons, but this is not about the mechanisms, it is about the learning rate, and it also turned out that the "correcting step" of the whole thread moved the advantage by only 0.01

24 October 2026, the run `results-02` (the corrected one; the first run `results-01` crashed at
the recovery step and is kept as proof). The topic of the training is the documentation of C# code.
The trainable unit is the project's real Transformer with low-rank adapters.
The executor: Claude Opus 5 in Claude Code, the default model of the session.
The checker: an independent check was not performed.

execution_status: `COMPLETED_AFTER_FIX`.
learning_validity: `VALID_FOR_NAMED_UNIT`: the "before" is trained: from zero right characters of the answer to
22 of 23 over 60 lessons of acquisition.
hypothesis_status: `REFUTED`: the prediction did not come true, and the analysis showed that its very
premise was not true.

The raw files: [the summary](n63c-probe.json),
[the recovery by lessons](A_sft_recovery/dose-curve.json),
[the recovery by a preference step](B_dpo_recovery/dose-curve.json),
[the readings of the step of the recovery](B_dpo_recovery/recovery-dpo.json), [the work log](progress.log),
the first, crashed run: [results-01](../results-01/),
the card: [COLLISION-DPO-VS-SFT-RECOVERY-01](../../../../docs/plans/replanning-possible-diffs/experimets/cards/COLLISION-DPO-VS-SFT-RECOVERY-01.md).

## First, about the crash of the first run

The first run crashed at the recovery step:

```
DPO_CHECKPOINT_COLLISION: step 000001 already has a published policy and metrics pair.
```

This is **a protection of the product code and not a breakdown**. I called the second preference step with the same
step number `1` that the correcting step at the beginning of the arm had already taken, and the trainer refused
to publish a second checkpoint under the same number. The edit: the number of the step of the recovery
is changed to `2`. The first run is kept whole with a separate note.

As a by-product this is the first confirmation in the whole thread that the protection of the publication in `DpoTrainer` works
on live code.

## Both built-in checks are passed

All hundred lessons of arm A matched the arm "a narrow recovery" of experiment 93 **byte for byte over all
eleven fields**. The first ninety lessons of arms A and B matched each other. The twenty-third
exact reproduction in a row.

## The result

| Row | Reference | A: 10 lessons | B: 1 preference step |
|---|---:|---:|---:|
| **`Abs` (affected)** | +0.8356 | **+0.5087** | **−0.4709** |
| near | +0.1723 | +0.0171 | −0.1039 |
| middle | +0.3243 | +0.0440 | +0.2948 |
| far | −0.2692 | −0.3367 | −0.3239 |
| **the sum of the set** | **+1.0630** | **+0.2331** | **−0.6039** |

From the common bottom after the portion (−0.4759):

| The way of the recovery | Won back |
|---|---:|
| ten ordinary lessons | **+0.9846** |
| one preference step | **+0.0050** |

The prediction that the preference step would turn out **stronger** is refuted with a difference
of about two hundred times.

## But the conclusion "a preference step is weak" would be wrong

Two things make such a reading inadmissible.

**First: the learning rates differ by a factor of three hundred.** The lessons in this thread go at `3e-3`,
and the preference step at `1e-5`, this is `DefaultLearningRate` of the product trainer. The difference in
the result is almost entirely explained by this, and the experiment **does not compare the mechanisms**: it
compares two means in their present settings.

**Second, and this is more important: my premise was mistaken.** I predicted the strength of the preference
step relying on the fact that the correcting step at the beginning of every run raised
the affected row from +0.228 to +0.836. **This is not true.** This is what really raised it:

| Stage | The advantage of the affected row | Contribution |
|---|---:|---:|
| the untrained base | +0.2280 | — |
| after 60 lessons of acquisition | +0.8254 | **+0.5974** |
| after the correcting preference step | +0.8356 | **+0.0102** |

The rise of 0.597 was given by **the lessons of acquisition**, and the correcting preference step added only
**0.0102**. I ascribed the work of the lessons to the step.

## What this means for the whole thread

The "correcting preference step" that stands at the beginning of **each** of the thirty-eight
experiments of the thread and by which the reference point is determined moves the advantage by **one hundredth**. All
effects measured in the thread (the spoiling, the repair, the recovery) are created by **ordinary lessons**
and not by preferences.

This does not devalue the former conclusions: they are all worded relative to the reference point and are comparable
with each other. But this changes their name. Wherever the thread says "the correcting step",
one must understand "a formality that has almost no influence and sets the reference point" and not "a powerful
correction".

And the consistency confirms this: the preference step gave +0.0102 at the beginning and +0.0050 during
the recovery, quantities of one order, both about a hundredth.

## What the experiment did not separate

Two explanations of the weakness of the preference step, a low learning rate (`1e-5` against `3e-3`)
and a strong departure of the model from the reference one after ninety lessons, are **not separated** by this run.
The readings of the step of the recovery give a hint: `chosenReward = 14,13`,
`rejectedReward = 15,75`, that is the rewards relative to the reference model are huge, and the model
went very far. But which share of the weakness is from the rate and which from the distance the experiment does not
say.

A direct check suggests itself as the next one: repeat the step of the recovery at the rate `3e-3`,
as for the lessons. This will separate the rate and the state.

## What follows from here for the product

1. **A preference step with the default settings does not repair the damage done by training at
   a high rate.** The difference of the rates, `1e-5` against `3e-3`, makes it powerless.
2. **If preferences and ordinary training go at such different rates in a product,
   preferences will not be able to correct the consequences of the training.** This is a question of aligning
   the settings and not of choosing a mechanism.
3. **For a recovery after an incident ordinary lessons are now the only working
   means** of the two checked.
4. **The protection of the publication in the trainer works** and does not let a checkpoint be accidentally
   overwritten.

## The limits

1. **One run per arm** (after the correction).
2. **The units are not comparable**, and this is declared in the card in advance: one preference step and
   ten lessons are different things; means are compared and not equal portions of work.
3. **The rate and the distance from the reference model are not separated**, see above; a direct check
   is named.
4. **There is one preference step.** How many of them are needed with the default settings the experiment does not say.
5. **Arm B is shorter by ten lessons**, because its recovery does not consist of lessons.
6. **There is one affected row**, `Abs`. Experiment 87 showed that the numbers depend on the row.
7. **The advantage is measured** and not the overall quality of the model.
8. **There was no independent check.** The product code is not changed; the nodes of the former experiments were only
   read.
9. **The named summary panel lists three rows out of four**, a legacy of the former nodes.
   The readings of the fourth one are there completely in the arrays `arms[*].afterDpo` and `arms[*].afterSft`,
   all numbers of this report are taken from there.

The expense of the corrected run (measured, the field `budget.scoringForwards`): 1582 diagnostic
passes, 3 preference steps, 190 lessons of the arms, 60 lessons of acquisition; generations and
calls of the external teacher: zero.

> A note of 24.10.2026 (the executor), after experiment 95: the gap between the means measured
> here as "about two hundred times" **is overstated by the incomparability of the units**, which is said right
> here too. Experiment 95 compared ten preference steps with ten lessons, that is with an equal
> number of applications: ten steps won back **+0.0728** against **+0.9846** for the lessons, that is
> a gap of **13.5 times** and not two hundred. The conclusion of the report does not change from this (the lessons stay
> the only practical means of recovery), but the size must be named rightly.
> Separately experiment 95 found what could not be seen here: the preference steps **do not
> weaken, they strengthen**, the gain grows by 70 % from the first step to the tenth, and the sum
> of ten steps is 46 % larger than the sum of ten single ones. So multiplying the effect of one step
> by their number is wrong. The original text is kept.
