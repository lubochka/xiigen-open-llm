# Experiment 73: the deafness spreads, and the repair protects only the row that is being repaired, while the neighbouring one loses 1.6 times more

23 October 2026, the run `results-01`. The topic of the training is the documentation of C# code.
The trainable unit is a real Transformer of the project with low-rank adapters.
The executor: Claude Opus 5 in Claude Code, the default model of the session.
The checker: an independent check was not performed.

execution_status: `COMPLETED`.
learning_validity: `VALID_FOR_NAMED_UNIT`: the "before" is trained: from zero right characters of the answer to
22 of 23 over 60 lessons of acquisition.
hypothesis_status: `SUPPORTED_FOR_NAMED_METRIC`: it was checked whether the deafness is local.
**It is not local.** It spreads to rows that the contradiction did not touch.

The raw files: [the summary](n63c-probe.json),
[the arm of continuous spoiling](A_all_stale_radius/dose-curve.json),
[the arm of five cycles](B_five_cycles_radius/dose-curve.json), [the course of the work](progress.log),
the card: [COLLISION-BLAST-RADIUS-01](../../../../docs/plans/replanning-possible-diffs/experimets/cards/COLLISION-BLAST-RADIUS-01.md).

## The built-in check is passed

The advantage of the trained row over **all hundred lessons** matched experiment 69 byte for byte. Only
readings are added; the measurement did not interfere with the run.

## The answer: it spreads, and almost at once

Two pairs in the set are **never trained**. Not one of the hundred lessons touches them. This is what
happens to them:

| Arm | Row | Start | End | Change | The lesson of going into minus |
|---|---|---:|---:|---:|---:|
| A | trained | +0.2209 | −0.7588 | −0.9796 | **2** |
| A | untrained 1 | +0.1391 | −0.0659 | −0.2050 | **3** |
| A | untrained 2 | +0.2035 | −0.0390 | −0.2425 | 78 |
| B | trained | +0.2209 | **+0.0640** | −0.1569 | 2 (then returned) |
| B | untrained 1 | +0.1391 | +0.0329 | −0.1062 | **3** |
| B | untrained 2 | +0.2035 | **−0.0505** | **−0.2540** | **43** |

The untrained row number one goes into minus at **the third lesson**, only one lesson
after the trained one. This is not a gradual seeping but an almost instant transfer.

## The main thing: the repair protects only what is being repaired

| Arm | The damage of the trained one | The damage of the untrained ones | Share |
|---|---:|---:|---:|
| A: continuous spoiling | −0.9796 | −0.2050 and −0.2425 | 21 % and 25 % |
| **B: five cycles** | **−0.1569** | **−0.1062 and −0.2540** | **68 % and 162 %** |

In the arm with the cycles the trained row is protected: its damage is six times smaller than at the continuous
spoiling. But the neighbouring untrained row lost **1.6 times more than the trained one itself**.

The cause is transparent: the repair precisely mends the row that guides it. The neighbouring rows
receive the spoiling but do not receive the repair. As a result what is watched looks healthy, and
what is not watched keeps degrading, and in relative terms more strongly.

## How this looks in the course of the cycles

| Lesson | Trained | Untrained 1 | Untrained 2 |
|---:|---:|---:|---:|
| 20 | +0,4631 | −0,0401 | +0,2029 |
| 40 | +0,5761 | +0,1753 | +0,1243 |
| 60 | +0,2039 | −0,0541 | +0,0733 |
| 80 | +0,1186 | −0,1064 | −0,0717 |
| 100 | +0,0640 | +0,0329 | −0,0505 |

The untrained rows swing together with the cycles too, so both the outdated and the corrected
lessons act on them. But they swing **around zero** and not around a positive
value, and by the end both turn out lower than they were.

## What this changes in the conclusions of the thread

Experiments 67–72 looked encouraging: the cycle "spoiling, repair" withstands repetitions, the resistance
grows, a preference step made in time helps. All this is true, **but only for the
row that is being repaired.**

This experiment shows a price that was not seen until now: **the repair does not stop the spoiling
of the neighbours.** The scheme protects what is measured and does not protect the rest.

The practical consequence is direct: **what must be checked is not the row that was repaired but the one that
was not touched.** If a quality control looks at the corrected piece of documentation, it will see
a healthy model and will miss the degradation over everything else.

## The limits

1. **One run per arm.** The conclusion rests on two untrained rows, which both showed one direction in both arms,
   and on the built-in check of the match with experiment 69.
2. **Two untrained pairs are two points and not the whole model.** They are from the same topic as
   the trained row, so they represent the nearest surroundings; about far topics the experiment is silent.
3. **The untrained row number one starts with a smaller margin** (+0.139 against +0.220), and its
   quick going into minus is partly explained by this. Row number two started almost like
   the trained one and still went into minus.
4. **The advantage is measured** and not the overall quality of the model.
5. **There was no independent check.** The product code is not changed; the nodes of the former experiments were only
   read.

The expense: 842 diagnostic forward passes, 2 preference steps, 200 lessons of the arms, 60 lessons
of acquisition; generations and calls of the external teacher: zero.

> Note of 23.10.2026 (executor), after experiment 74: the conclusion of this report **stood but with
> a correction**. The thread had no control for ordinary forgetting, and experiment 74 set it up: a hundred
> lessons with the right text alone, without any contradiction. It turned out that
> forgetting gives **8 % of the damage** to the first untrained row and **41 %** to the second; this part
> would have happened with any training. The contradiction multiplies the damage **12.8 and 2.5 times**
> respectively, and, the main thing, only with it the neighbours **cross zero**: without
> a contradiction both stay in plus (+0.154 and +0.177). Therefore the wording "the repair does not
> stop the spoiling of the neighbours" must be read as "does not stop the part of the spoiling that
> is caused by the contradiction, and that part is the decisive one"; a part of the damage is unavoidable and is caused by the very
> fact of training. The original text of the report is kept.

> Note of 23.10.2026 (executor), after experiment 77: the table "the lesson of going into minus" in this
> report **measures not what I thought**. The untrained row number one goes into minus at
> the 3rd lesson, number two at the 43rd, and I read this as "the first one suffers more". Experiment 77
> counted the damage from each row's own reference point and showed the opposite: the first one loses
> **−0.139**, the second one **−0.375**, that is the second one suffers 2.7 times more. The early crossing
> of zero by the first one is explained by a smaller margin (+0.172 against +0.324) and not by the force of the blow.
> "The lesson of the first going into minus" measures the margin and not the damage, and it must not be used
> as a measure of the damage. The other conclusions of the report are not affected. The original text is kept.

> Note of 24.10.2026 (executor), after experiment 86: the conclusion of this report "the repair does not
> stop the spoiling of the neighbours" must be read **more narrowly**: it concerns the neighbouring rows that
> **had** an advantage. Experiment 86 spoiled another row of the set and with a narrow repair obtained:
> the outside row with a positive reference point lost (+0.190 → +0.003), and two with a negative one
> **gained** (−0.069 → +0.071 and −0.382 → −0.157). The same law lay in the data of this
> thread too, and I did not name it: in experiment 79 the near and the middle rows that started in plus
> lost, and the far one that started in minus gained. Six cases out of six follow one
> rule. The right wording: **a narrow repair takes the advantage away from those outside
> rows that had it.** The original text is kept.

> Note of 24.10.2026 (executor), after experiment 97: the conclusion about the crossing of zero by the affected
> row **is narrowed to the learning rate 3e-3**, at which all experiments of the thread from the 57th to
> the 96th went. Experiment 97 repeated the same spoiling at a rate ten times lower: the affected row
> **never went into minus**, the bottom after the portion was **+0.1810** instead of −0.4759, with
> practically the same level before the portion (+0.9433 against +0.9558). The damage
> decreased only 1.9 times, that is sharply sublinearly, but this was enough
> for the crossing of zero not to happen. The numbers of this report stay true for
> their rate and comparable with other experiments of the thread, but the wording "the model begins
> to prefer the wrong text" must be read as referring to the rate 3e-3. The original
> text is kept.
