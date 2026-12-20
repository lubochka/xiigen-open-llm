# P02-PRIMARY-01: four additional ordinary lessons before an identical preference training

The domain: the sign of the result of an integer difference in C#. The executor: Claude Opus 5 (`claude-opus-5`), the mode of a limited executor of a slice, the effort is not disclosed by the platform.
The checker: an independent REPETITION of the experiment by another executor was not performed (nobody made a repeated run with the same inputs). An independent check of the TEXT and the CODE of this report by another executor was performed, on 27 October 2026, its results are entered into the sections "A correction by the results of the independent check" and "A clarification: three different quantities".
execution_status: COMPLETED.
learning_validity: VALID_FOR_NAMED_UNIT; the unit is the query and value (q/v) adapters of one block of the model H64, 4 changeable arrays of numbers of 16; raw before/after: `before.json`, `after.json`, `arms.json`, `metrics.json`, the log `run.log`.
hypothesis_status: SUPPORTED_FOR_NAMED_METRIC: on the axis "the reward margin of the preference training" the arm with the preliminary lessons went further; on the axis "the share of right answers of the panel" there is no difference.
The sources: the passport `cards/P02-warm-base.md` (the block P02-PRIMARY-01), the saved start `_shared-learned-starts/h64-rms-row/v1`, the command `pwsh -NoProfile -File .../Run-Experiment.ps1 -RunHost`, the exit code 0.

## What the experiment checked, in simple words

There is an already trained small model that once learned to answer the string "C# result sign: 9-4 =" with the sign "+". The question of the experiment: if before the preference training the model is given four more ordinary lessons on the same two rows, will the preference training itself shift more noticeably than without these lessons, and what do these four lessons cost.

The arms differ by exactly one thing: whether there are preliminary ordinary lessons. Everything else, the same starting point, the same vocabulary, the same pairs, the same number of preference steps, the same panel of questions, is the same.

## What was changed

One factor: a preliminary ordinary training before an identical preference training.

- **Arm A**: from the saved start 4 steps of preference training go at once.
- **Arm B**: from the same saved start first 4 ordinary lessons by the schedule T1, T2, T1, T2 (a training rate of 0.001, weight 1, the same changeable keys), then the same 4 steps of preference training.

The original methods of the product that really work here: the ordinary teacher of the next token (`04.TrainingLoop/Trainer.cs::TrainSupervisedNextTokenStep`), the trainer of preference training (`11.DPO/DpoTrainer.cs::StepVector`), the own generator of an answer (`09.Inference/TextGenerator.cs::GenerateDetailed`).

The reference by which the reference probability is computed is in **both** arms a separate unchanged copy of the original saved start. The own state of arm B after the ordinary lessons does not become the reference: this is checked by the fingerprint of the reference before and after each arm (they matched) and by a comparison of this fingerprint with the fingerprint of the start (it matched).

The product code did not change. Only the files of the host of the experiment are changed: `Program.cs` (the logic of the two arms), `src/Bridge/P0201DpoAdmissionBridge.cs` (one entry point of a whole arm, `RunArmPreferenceUpdates`, is added to the bridge) and `Run-Experiment.ps1` (the log of the run is renamed to `run.log`, so as not to overwrite the previous evidence). The entry point of an arm is needed because the previous one-step one would create a new trainer with a fresh optimizer at each call, that is, four independent first steps instead of one training trajectory of four. Not one check of the product is switched off or weakened in the bridge.

## What it was checked on

The starting point is the saved set `h64-rms-row/v1`. All its five inputs are compared by the fingerprints and matched: the weights `8721dd57…`, the state of the optimizer `539d11e9…`, the state of the generator of random numbers `f1a52f59…`, the declaration of the vocabulary `65fbb593…`, the bytes of the training rows `5fb81eab…`. Restored separately are: the weights, the moments and the step counter of the optimizer (400), the state of the generator (step 400). The fingerprint of the restored numbers `afc5e585a04d9473…` is identical in policy A, in policy B and in both references.

The model: vocabulary 256, window 64, hidden layer 64, 1 block, 4 query heads, 2 key-value heads, a fully connected layer of 176; q/v adapters of rank 4, scale 8, without dropout. There are only 16 arrays of numbers, 4 changeable, 12 frozen.

The training rows (T1: "C# result sign: 9-4 =" → "+", the rejected one is "-"; T2: "C# result sign: 4-9 =" → "-", the rejected one is "+") are taken from the bytes of the set. The held-out examination rows from the passport: E1 "C# result sign: 8-3 =" → "+", E2 "C# result sign: 3-8 =" → "-".

The reading panel of four rows is taken four times: at the start for A, at the start for B, at the end of A, at the end of B. The generation: one new token, temperature 0, selection by the number of candidates 0, selection by the share 1, no final marker is set. Next to each answer the logarithmic probabilities of "+" and "-" on the same prompt are recorded; the right answer was not passed into the generation.

**The budget, planned and actual.**

| Quantity | Assigned by the passport | Actually |
|---|---:|---:|
| Updates of the optimizer in all | 12 | 12 |
| of them in arm A (preference) | 4 | 4 |
| of them in arm B (ordinary + preference) | 4 + 4 | 4 + 4 |
| Presentations of pairs of the preference training | 16 | 16 |
| Ordinary training sequences | 4 | 4 |
| Generations of one token each | 16 | 16 |
| Scoring passes | 16 | 16 |

No superfluous operations beyond the budget were performed: neither a warm-up, nor repetitions, nor a reverse order of the arms, nor an intermediate taking of the panel between the ordinary lessons and the preference steps.

## What came out

| Indicator, unit and scope | A before | A after | B before | B after | Change and meaning |
|---|---:|---:|---:|---:|---|
| Right answers of the panel, rows of 4 | 2 | 2 | 2 | 2 | did not change in either arm |
| Right training rows (retention), of 2 | 1 | 1 | 1 | 1 | T1 is retained, T2 was wrong and so it remained |
| Right held-out rows, of 2 | 1 | 1 | 1 | 1 | E2 is right, E1 was wrong and so it remained |
| Loss of the preference training, first step | not applicable | 0.750909 | not applicable | 0.749408 | in B the first step is already lower by 0.001501 |
| Loss of the preference training, last step | not applicable | 0.750230 | not applicable | 0.748719 | in B it is lower by 0.001511 |
| Reward margin, first step | not applicable | 0.000000 | not applicable | 0.002773 | in A it is exactly zero: the policy and the reference match bit for bit |
| Reward margin, last step | not applicable | 0.001255 | not applicable | 0.004047 | in B it is 3.22 times larger |
| ~~Share of the right order of the sides, last step~~: a historical row, its conclusion is wrong | — | ~~1.000~~ | — | ~~1.000~~ | **corrected on 27.10.2026:** in the readings this field was called `Accuracy` and meant a completely different quantity; the phrase "both arms put the preferred side above the rejected one" is wrong, see the section "A clarification: three different quantities" below |
| The receipt of ONE last step: the share of the **pairs** of this step with a positive margin (the historical name of the field in the readings is `Accuracy`) | not applicable | 1.000 | not applicable | 1.000 | at the last step both pairs of both arms shifted towards the preferred answer more strongly than the unchanged reference |
| The total OVER ALL FOUR STEPS of an arm: the share of the **steps** with a strictly positive margin: this is the canonical "share of improvement relative to the reference" | not applicable | 0.750 (3 of 4) | not applicable | 1.000 (4 of 4) | in arm A the first step gave an exactly zero margin, therefore it is not considered an improvement. The denominators of these two rows are different: in the first the pairs of one step, in the second the steps of an arm |
| Share of choosing the right side of a pair, training pairs | not applicable | 0.500 (1 of 2) | not applicable | 0.500 (1 of 2) | the right sign is above the wrong one only on T1; on T2 it remains below in both arms |
| Step counter of the preference trainer | 0 | 4 | 0 | 4 | both have exactly four real steps |
| Step counter of the ordinary optimizer | 400 | 400 | 400 | 404 | B has four real ordinary updates |
| Logarithmic probability of "+" on T1 | −1.347864 | −1.340196 | −1.347864 | −1.320049 | the right sign grew a little in both, more strongly in B |
| Logarithmic probability of "-" on T2 | −2.428025 | −2.433178 | −2.428025 | −2.408154 | in A the right sign sank, in B it grew a little |
| Logarithmic probability of "-" on E2 | −2.547559 | −2.557906 | −2.547559 | −2.536684 | the same picture on a held-out row |

The actual answers of the panel and the right answers:

| Row | Prompt | Right | Answer of A before | Answer of A after | Answer of B before | Answer of B after |
|---|---|---|---|---|---|---|
| T1 | `C# result sign: 9-4 =` | `+` | `+` | `+` | `+` | `+` |
| T2 | `C# result sign: 4-9 =` | `-` | `+` | `+` | `+` | `+` |
| E1 | `C# result sign: 8-3 =` | `+` | `-` | `-` | `-` | `-` |
| E2 | `C# result sign: 3-8 =` | `-` | `-` | `-` | `-` | `-` |

**The price of the real transition of the training.** A = 4 updates of the optimizer and 8 presentations of pairs. B = 8 updates of the optimizer, 4 ordinary training sequences and the same 8 presentations of pairs. B − A = +4 updates of the optimizer and +4 training sequences. The full computational price of the arms is **not equal**; the comparison is honest only with an equal number of preference steps, as the passport prescribed.

The time, the processor, the memory:

- the total time of the run is 7303.41 ms; the processor time 3828.13 ms; the peak of the working set of the process 66 322 432 bytes;
- the preference steps of arm A took 2765.59 ms, the preference steps of arm B 1386.59 ms. These two numbers are **not directly comparable**: arm A went first and absorbed the first warming up of the code. There was no separate control of the order of starting, therefore the cause of the difference is not established, and the "warming up" here is an assumption and not a proved conclusion;
- the time of the four ordinary lessons of arm B is **not measured**: a separate stopwatch of this stage was not switched on in the run, the field was written as a zero and corrected to "not measured". By the marks of the log the stage fitted into one second. The experiment did not repeat the already paid 12 updates for the sake of one number;
- the layers of the model: only 1 block, 16 arrays of numbers, 4 changeable, 12 frozen;
- the levels Unit/Flow are not applicable: the experiment calls the trainers directly, the levels of logical units and flows are not involved.

**There really was a training, here is what confirms it.**

- The counter of the ordinary optimizer of arm B grew 400 → 404; the losses of the four lessons: 1.146562; 1.209005; 1.142293; 1.203877.
- The fingerprint of the numbers of arm B changed from `afc5e585a04d9473…` (the start) to `60f543d08c8a42af…` after the ordinary lessons; the program separately checks that the training did not leave the numbers as they were, and this check passed.
- The step counter of the preference trainer grew from 0 to 4 in each arm; the program separately checks that the increase equals exactly the assigned number of steps.
- A permission for a change is issued, a real trainer is created, there are 4 named parameters permitted for a change, in both arms, through the lawful chain of admission of the product.
- The checkpoints of each step are written by the product: `results/attempt-0001/dpo-arm-A/` and `dpo-arm-B/`, four sets of files (the weights, the state of the optimizer, the state of the generator, the indicators) per arm.
- The reference was not touched: its fingerprint before and after each arm matched and equals the fingerprint of the original start.

## The gains and the deteriorations

**The gain.** Four additional ordinary lessons measurably strengthened the training signal of the preference itself: with an identical number of preference steps the reward margin of arm B grew to 0.004047 against 0.001255 of arm A, 3.22 times, and the loss of B is lower at all four steps. This is a success on the axis "the strength of the training signal of preference training" in the domain of the sign of a difference. It is separately useful that in arm B the very first step started with a nonzero margin (0.002773): this is a direct measurement of the fact that the preliminary lessons had already separated the policy and the reference.

**The second gain, a smaller one.** On the training row T2 and the held-out row E2 arm B raised the logarithmic probability of the right sign (−2.428025 → −2.408154 and −2.547559 → −2.536684), and arm A lowered both (−2.428025 → −2.433178 and −2.547559 → −2.557906). The direction of the shift of the arms is different.

**The deteriorations and what did not happen.** The share of right answers did not grow in either arm: it was 2 of 4, and so it remained: T2 and E1 remained wrong in both. The four lessons cost arm B four superfluous updates of the optimizer and four superfluous training sequences, that is, they doubled the number of updates. The shifts of the logarithmic probabilities lie in the third or fourth digit and did not once turn over the choice of the sign.

## The limit of the conclusion and the candidate of a change

**What the measurement proves.** With an identical starting point, an identical unchanged reference and identical four steps of preference training, four preliminary ordinary lessons give a measurably larger reward margin and a smaller loss at each of these four steps, at the price of twice as many updates of the optimizer. This is proved exactly for one run, one model H64, two training rows and two held-out rows.

**What the measurement did not prove.**

- It does not prove a growth of the correctness of the answers: 2 of 4 before and 2 of 4 after in both arms. This is not a confirmation of a training on the axis of the accuracy, and 2 → 2 must not be passed off as a success of this axis.
- It does not prove a general law of the sign of a difference: the model knew T1 already from the saved start, T2 and E1 are not taken by either arm.
- It does not prove that the gain will remain with a larger number of lessons or steps: the experiment did not raise the dose and has no right to raise it.
- It does not prove an equality of the costs: the full computational price of the arms is different by construction.
- It does not establish the cause of the difference of the time of the arms: there was no control of the order of starting, therefore neither "warming up" nor "noise" is proved here.
- It does not measure the state of arm B between the ordinary lessons and the preference steps: the budget of the passport does not provide for an intermediate taking of the panel, therefore "the contribution of the lessons" and "the contribution of the preference steps" cannot be separated by the answers.
- An independent REPETITION of the experiment by another executor was not performed: nobody ran the same two arms anew with the same inputs, therefore the reproducibility of the numbers by an independent run is not proved here. An independent check of the TEXT and the CODE of this report by another executor was performed (27 October 2026): this is another kind of check, and it does not confirm the numbers of the experiment.

**The exact candidate of the change for a decision of Luba.** The original method is `11.DPO/DpoTrainer.cs::StepVector`. The proposed change is not in the product algorithm but in the recipe of the preparation: before the preference training give a small ordinary warming up on the same pairs, so that by the beginning of the preference steps the policy already differs from the reference and the first step does not start from a zero margin. This is transferred into the product code by a separate decision of Luba; the experiment by itself does not permit such a transfer and does not change the main code.

The report is made more precise in the part about the time of the ordinary lessons of arm B, the data and the experiment did not change.

## A clarification: three different quantities that were earlier called by one word "accuracy"

Added on 27 October 2026. The original readings and the saved files are not rewritten:
this is an analysis of already recorded numbers, without a single access to the model and without a single
update of the weights. A change of the label of an indicator is not an improvement of the training.

The previous report showed one number and called it the share of the right order of the sides.
In fact three different quantities were mixed in the readings.

1. **The share of improvement relative to the reference.** It answers the question: did the trained
   model become closer to the preferred answer than the unchanged reference. Exactly this quantity
   was stored by the field with the historical name `Accuracy`. This is not the correctness of an answer.
   It can be computed on two different bases, and the numbers come out different, therefore
   on 27 October 2026 each basis got its own name. The canonical name
   "the share of improvement relative to the reference" (`reference_relative_improvement_rate`)
   belongs to the count by the receipts of the steps of the trainer: this is exactly how the repair plan
   defines it. This count is the average over the receipts of all the steps of an arm, that is, the share of the steps
   with a strictly positive reward margin. The product receipt of **one
   step** computes something that is not the same: inside a step it gives the share of the **pairs** with a positive
   margin (in the vector path a weighted one, with a lower cut-off of the weight of 0.01). On the data
   of this experiment both counts match, because inside each step both pairs behaved
   identically by the sign of the margin; in the general case the match is not guaranteed:
   if one pair of two had turned out positive in a step, the receipt would give 0.5,
   and the sign "the step is positive" would give 1. The count by the training pairs
   of the final panel got a separate name,
   "the panel neighbour" (`panel_pair_reference_relative_improvement_rate`).
2. **The share of choosing the right side of a pair.** It answers the question: does the model
   itself consider the preferred answer more probable than the rejected one. This is not the correctness of an answer either.
3. **The actual right answers of an ordinary consumer** on training and held-out rows,
   with a numerator, a denominator and a list of the rows.

| Quantity | Arm A | Arm B | What this means |
|---|---:|---:|---|
| Share of improvement relative to the reference, by the receipts of the steps of the trainer: the canonical one, the name in the machine report is `reference_relative_improvement_rate` | 0.750 (3 of 4) | 1.000 (4 of 4) | in A the first step gave an exactly zero margin: the policy and the reference still matched bit for bit there. 0.750 is the average over the four receipts of arm A (`0; 1; 1; 1`) and not the value of one receipt: the first receipt carries 0. A receipt inside one step counts the share of the pairs with a positive margin, here it matched the sign "the step is positive", because both pairs of a step behaved identically |
| Its panel neighbour: the same share in meaning, but by the training pairs of the final panel, the name in the machine report is `panel_pair_reference_relative_improvement_rate` | 1.000 (2 of 2) | 1.000 (2 of 2) | relative to the reference both pairs shifted in the needed direction in both arms; in arm A this is 1.000 against the canonical 0.750: that is exactly why their names are different |
| Share of choosing the right side of a pair | 0.500 (1 of 2) | 0.500 (1 of 2) | only T1 is right; on T2 the wrong sign remains more probable than the right one |
| Right answers, training rows | 1 of 2 (T1 is right) | 1 of 2 (T1 is right) | did not change in either arm |
| Right answers, held-out rows | 1 of 2 (E2 is right) | 1 of 2 (E2 is right) | did not change in either arm |
| Right answers, the whole panel | 2 of 4 | 2 of 4 | not one new right answer |

**An exact negative control.** The second training row T2 after arm A: the logarithmic
probability of the right sign "-" equals −2.433178, of the wrong sign "+" −2.250445. The difference
right minus wrong equals **−0.182733**: the right sign is still below the wrong one. At the same time
the same difference of the reference was −0.198426, that is, relative to the reference the model shifted in
the needed direction by +0.015694. The result by the three quantities for this row: an improvement relative
to the reference, yes; a choice of the right side, no; a right answer, no. The old conclusion
"both policies put the preferred side above the rejected one" was wrong exactly here.

**The small local useful effect remains.** The gain of the reward margin over the three
observed intervals of the preference training itself: in arm A 0.00125504, in arm B
0.00127392, that is, in B it is larger by approximately **+1.504%**. This is a small local
success of the observed stretch that remains; it is not cancelled by an unchanged accuracy and by itself is not
raised to a general rule "always give preliminary lessons".

**What must not be done in this comparison.** The ratio of the first reward margins of the arms is not converted into
a percentage of improvement: in arm A the first margin equals exactly zero, and a relative
quantity from a zero base is not defined: the transition 0 → 0.002773 and the absolute
gain are shown. The ratio of the last margins (3.22) contains also the effect of the preliminary
ordinary lessons, therefore it is not a speed-up of the preference training itself. The reward
margin is a shift of the policy relative to the reference and neither a norm nor the strength of a gradient:
the corresponding quantity was not measured in this experiment.

**Where the code itself computes this now.** The separation is performed by
`experiments-v2/RP01-MICRO/P0201/src/PreferenceSeparationReport.cs`; the writer of the experiment
is programmed to put the result into the block `preference_separation` of each arm and into the block
`metric_definitions` of the readings.

**These blocks are not in the saved readings of this experiment yet.** After the edit the experiment was not
started again, therefore `metrics.json` and `status.json` of the attempt `attempt-0001` contain
neither `preference_separation`, nor `metric_definitions`, nor any of the three new names:
this is checked by a search over both files, zero matches. The blocks will appear in the saved
readings only at the next permitted run of the experiment. The numbers of this section are taken from
already recorded observations (`before.json`, `after.json`, `arms.json`, the receipts of the steps
`dpo-arm-A/dpo_step_00000*.json`) and not from nonexistent blocks.

The same file is compiled into the checks `Tests/PreferenceSeparationReportTests.cs`,
therefore the checks call the acting calculation and do not repeat the formula. The field `Accuracy` in
the receipt of the trainer is kept for the sake of compatibility with already recorded readings and got an exact
description plus an explicitly named output `ReferenceRelativeImprovementRate` with the same value.

**A correction by the results of the independent check of the text and the code, 27 October 2026.** This was
a check of what is written, the text of the report and the code of the separation; the checker did not make
a repeated run of the experiment itself. The checker found two
defects in the first version of this edit, and both are corrected before the publication.

The first: the name "the share of improvement relative to the reference" carried one number in the report of the experiment
(1.000, the count by the training pairs of the panel), and in the count by the receipts of the steps of the trainer another one
(0.750). This is exactly the defect "one name, two quantities"
that the whole analysis closes. The name is returned to the quantity for which the repair plan
defined it: `reference_relative_improvement_rate` is the count by the receipts of the steps
of the trainer, 0.750 in arm A. This is the average over the four receipts of the arm (`0; 1; 1; 1`)
and not the value of one receipt. The product receipt inside one step counts the share
of the pairs with a positive margin; here both counts gave one number only because inside
each step both pairs behaved identically by the sign of the margin. The count by the training
pairs of the final panel got its own name,
`panel_pair_reference_relative_improvement_rate`, 1.000 in arm A. Together with the share
its row-by-row sign is renamed too: `reference_relative_improvement` became
`panel_pair_reference_relative_improvement`, otherwise the average of the sign (1.000) would still not
match the share under a similar name (0.750). The rejected way is "to correct the plan
to fit the code": the plan and the product receipt do not contradict each other on the numbers of this experiment,
only the report of the experiment diverged, and to change two sides that do not contradict each other for the sake of one would be
a larger and less safe repair. This agreement is a numerical one and not one of the definitions:
the definitions of the plan and of the receipt are different: the share of the steps against the share of the pairs inside a step.

The second: the third quantity, the actual correctness of an answer, was not protected by any
check. On all sixteen recorded observations (two arms × four rows
of the panel × the takings "before" and "after") the sign of choosing the side accidentally matches the correctness
of the answer, therefore an implementation that, instead of comparing the output string with the right one, computed
the sign of the difference of the sides would pass the previous checks unnoticed. A check is added
on a deliberately built panel where the signs diverge in both directions: the row `D1`
is answered right with a lost side, the row `D2` is answered wrong with a won one.
The same acting builder computes it; there are no accesses to the model and no updates of the weights in
it.

This correction changes only the labels of the quantities and the composition of the checks. The recorded readings
(`metrics.json`, `arms.json`, `before.json`, `after.json`) are not rewritten, the training
formula did not change, there are no new accesses to the model and no updates of the weights in it.
