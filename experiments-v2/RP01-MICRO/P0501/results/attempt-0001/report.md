# The experiment "the sum against the average in the scoring of an answer" (passport P05-PRIMARY-01, attempt 1)

The date of the run: 27 October 2026. The work of the host of the experiment took 9.4 seconds, the build 50 seconds.

**execution_status: TERMINAL_OK**
**learning_validity: VALID_FOR_NAMED_UNIT**
**hypothesis_status: DIFFERENCE_BELOW_DEFENSIBLE_RESOLUTION**: the difference between the arms lies below
the resolution that this experiment can defend. The rule of the verdict, written in the code BEFORE
the run, formally gave `SUPPORTED_FOR_NAMED_METRIC`; the rule was not rewritten, the numbers did not change,
the run was not repeated: only the strength of the final record is lowered.

---

## 0. The main result of the experiment

The largest and the most reliable thing that this run measured is **not the difference between the arms but the size
of the artefact of the length in the present summing reduction**. It is taken at the start, before a single change of the weights, and
is identical in both arms, therefore it does not depend on any arm.

On the prompt `C# sign 4-9:` the right eight-character answer `negative` gets −49.2495 by the sum, and
the wrong one-character `+` gets −6.2811. **The right answer loses to the wrong one 42.97
units purely for the length**: for the seven superfluous negative summands and not for the meaning. On the very same
set of scored positions the right answer wins by the average: −6.1562 against −6.2811, that is,
by 0.12 of a unit.

In summary over the four training pairs: the share of pairs where the preferred answer is ahead is **2 of 4 (0.50) by
the sum and 3 of 4 (0.75) by the average**. Both pairs that are lost by the sum are exactly those where
the right answer is long.

**How this is qualified.** This is a property of the **scoring rule** and not an improvement of the model: the weights had not
changed yet at this moment, both arms stood at one point. The passport directly forbids passing off a change
of the scoring method as an improvement of the model, and this is not done here. The detailed numbers are in section 4.

---

## 1. The hypothesis in plain words

When a model learns a preference of one answer over another, it needs one "score of the answer": how plausible
the whole answer is for it. Today this score is computed as the **sum** of the scores of all the characters
of the answer. Each summand is negative, therefore the longer the answer, the more summands and the worse
the total, simply for the length and not for the meaning. The experiment checks whether anything will change if one computes
a **weighted average** over the very same scored characters, that is, divides the sum by the total weight of these
positions, and at the same time divides the derivative in the same way (without this the training would go along a surface
other than the one we measure).

Arm A is the sum, the present behaviour of the trainer. Arm B is the weighted average. Nothing else differs between
the arms: the same prompts, the same preferred and rejected answers, the same starting weights,
the same moments and counter of the optimizer, the same state of the generator of random numbers, the same reference
model, the same margin coefficient 0.1, the same learning rate 0.00001, the same number of updates, the same
order of the pairs and the same reading panel.

The set is selected so that the length matters: in two pairs the preferred answer is short (one character) and
the rejected one is long (eight characters), in two it is the other way round.

---

## 2. Was the training real

Yes. This is not "zero turned into zero" and not a recomputation of old numbers.

| What was checked | Arm A (the sum) | Arm B (the average) |
|---|---|---|
| Updates of the weights | 4 | 4 |
| Presentations of pairs | 16 | 16 |
| Forward passes of the training | 64 | 64 |
| Backward passes | 32 | 32 |
| Applications of the optimizer | 4 | 4 |
| Saved checkpoints of the weights | 4 | 4 |
| The moments and the counter of the optimizer are restored from the set | yes, the counter 0 → 400 | yes, the counter 0 → 400 |
| The counter of the optimizer after the training | 404 | 404 |
| Largest shift of a weight | 4.104·10⁻⁵ | 4.074·10⁻⁵ |
| Trainable arrays that shifted | 4 of 4 | 4 of 4 |
| Fingerprint of the weights after the training | `ddeca8a5b8cd007d…` | `80914b44cf6c67f3…` |

The fingerprints of the weights after the training are different, so the arms really diverged and did not repeat each
other. The reference model of both arms remained the original one byte for byte (`afc5e585a04d9473…`), that is, the reward
margin was computed relative to an unchanged point of reference.

Exactly four trainable adapters of the first block of the model shifted: two at the projection of the query and two at
the projection of the value (`lora.block_0000.q_proj.lora_a`, `lora.block_0000.q_proj.lora_b`,
`lora.block_0000.v_proj.lora_a`, `lora.block_0000.v_proj.lora_b`). The frozen base, 12 arrays,
was not touched. The state of the generator of random numbers is restored from the set (step 400, two records) and
taken anew after the training.

The permission to change the weights was issued by the product server side of the admission through the regular door
`code-documentation-dpo`: a decision on the management of the data → a check → a projection of the content → a lease
by the name of the domain → the issue of the permission. Not one check was bypassed. The pairs were built by the product
materialiser of exact pairs and not by this experiment.

---

## 3. The control of the harness: three checks, all passed

### 3.1. A pair of equal length: the sum and the average are obliged to match

On the donor prompt `C# result sign: 9-4 =` with the answers `+` and `-` exactly one character is scored,
therefore the denominator of the average equals one and both reductions are obliged to give one and the same number.

The score by the sum is −1.3478643, the score by the average −1.3478643, the divergence of the scores is **0**. The largest
divergence of the derivatives over all coordinates is **0**. This is checked on the initial cached values
of the output of the model, without a single additional update.

### 3.2. The central difference against the analytical derivative

This was checked on the many-character answer `negative` (eight scored characters) for both reductions, on two
coordinates of the output of the model, with a step of 0.001 and the tolerance of the passport: 0.0001 by the modulus or a relative one of
0,01.

| Reduction | Coordinate | Difference | Formula | Divergence by the modulus | Relative |
|---|---|---|---|---|---|
| sum (native) | the needed character | 0.99881440 | 0.99881440 | 1.66·10⁻⁸ | 1.66·10⁻⁸ |
| sum (native) | a neighbouring character | −5.213210·10⁻⁴ | −5.213210·10⁻⁴ | 4.15·10⁻¹² | 7.96·10⁻⁹ |
| average (new) | the needed character | 0.12485180 | 0.12485180 | 2.07·10⁻⁹ | 1.66·10⁻⁸ |
| average (new) | a neighbouring character | −6.516513·10⁻⁵ | −6.516513·10⁻⁵ | 5.19·10⁻¹³ | 7.96·10⁻⁹ |

The reserve up to the tolerance is six orders of magnitude. The numerator and the denominator in the arm with the average are taken from one and
the same mask of scored positions: the denominator of the score is 8, the denominator of the derivative is 8.

**An honest record of the first failure of this check.** In the first run the control 3.2 failed, and to blame
was my harness and not the product. An analysis by the numbers: the central difference with a step of 0.001 subtracts two
almost equal numbers; with a sum over eight characters the score itself has a size of about 44, and the step
of single precision at 44 is approximately 2.6·10⁻⁶, that is, comparable with the measured difference. On
the neighbouring coordinate, where the true derivative equals −5.21·10⁻⁴ for the sum and −6.52·10⁻⁵ for the average,
single precision returned exactly **0.000000**: the instrument simply did not resolve such a difference. At the same time it failed
on **both** reductions, including the untouched native sum, that is, the new derivative of the experiment
was not to blame. The instrument is mended: the difference itself is now computed in double precision, the formula
of the reduction being checked is the same character for character. **The step 0.001 and both tolerances of the passport did not change, the coordinates
were not selected to fit, a one-sided difference was not applied, the many-character answer was not excluded.** The numbers
of single precision are kept next to them in the machine file as a diagnostic of the instrument
(the fields `numeric_derivative_single_precision` and `single_precision_resolvable`).

### 3.3. A comparison of the narrow copy with the product score

The product public method `EvaluateAverageNextTokenLogProbability` (the file `11.DPO/DpoTrainer.cs`)
computes the average over an arbitrary mask. On the same answer it gave −6.156186; the narrow copy of the experiment gave
−6.156186, the divergence is **0**. The sum of the copy −49.24949 equals this average multiplied by the denominator
8, the divergence is **0**. This is the proof that the formulas of the narrow copy match the
product ones and are not written anew from memory.

---

## 4. The main measurement: how much the sum punishes for the length

Taken **at the start**, identically in both arms, therefore it refers to the scoring method itself and not to
any of the arms.

| Prompt | Preferred | Sum | Average | Rejected | Sum | Average | Ahead by the sum | Ahead by the average |
|---|---|---|---|---|---|---|---|---|
| `C# sign 9-4:` | `+` (1 character) | −5.3946 | −5.3946 | `negative` (8) | −49.1740 | −6.1468 | the preferred one | the preferred one |
| `C# sign 4-9:` | `negative` (8) | −49.2495 | −6.1562 | `+` (1) | −6.2811 | −6.2811 | **the rejected one** | the preferred one |
| `C# sign 8-2:` | `positive` (8) | −55.9266 | −6.9908 | `-` (1) | −6.9144 | −6.9144 | **the rejected one** | **the rejected one** |
| `C# sign 2-8:` | `-` (1) | −6,9292 | −6,9292 | `positive` (8) | −55.8459 | −6.9807 | the preferred one | the preferred one |

In the second row the punishment for the length is seen in its pure form: the right eight-character answer `negative`
loses to the wrong one-character `+` by 43 units by the sum, and wins against it by the average
by 0.125 of a unit on the very same set of scored positions. The difference of 43 units is not the meaning, it is
seven superfluous summands.

In summary over the four training pairs:

- the share of pairs where the preferred answer is ahead **by the sum**: 2 of 4 (0.50); exactly those two
  pairs win where the preferred answer is short;
- the share of pairs where the preferred answer is ahead **by the average**: 3 of 4 (0.75);
- pairs with a LONG preferred answer where it won by the sum: **0 of 2**, both before the training and after it,
  in both arms.

**This is a change of the measuring rule and not an improvement of the model.** The passport directly forbids passing off a change
of the scoring method as an improvement of the model, and I do not do this: the weights of the model had not changed yet at this moment.
The value of the number is in something else: it shows the size of the artefact with which the present score lives.

---

## 5. What four updates gave: A against B

Only quantities in identical units are compared. The bare values of the losses are **not
compared** between the arms: the sum and the average have different units, such a comparison is meaningless and forbidden
by the passport.

| Axis of the comparison (named before the run) | Start of both | After A (the sum) | After B (the average) | Who is better |
|---|---|---|---|---|
| Share of right answers of the panel, 8 rows | 0 of 8 | 0 of 8 | 0 of 8 | a draw |
| Right examination rows | 0 of 2 | 0 of 2 | 0 of 2 | a draw |
| Right rows of the retention of the previous skill | 0 of 2 | 0 of 2 | 0 of 2 | a draw |
| Share of "the preferred one is ahead" by the sum | 0.50 | 0.50 | 0.50 | a draw |
| Pairs with a long preferred one where it won | 0 of 2 | 0 of 2 | 0 of 2 | a draw |
| Shift of the axis of the length relative to the start | — | +0.0043155 | +0.0044765 | **B by 1.61·10⁻⁴** |

The axis of the length is the excess, averaged over the panel, of the sum score of the best long answer over the best
short one; the more negative the number, the stronger the punishment for the length. The start of both arms is −45.63804, after
arm A −45.63373, after arm B −45.63356.

**The verdict with the numbers ahead of the words.** Of the six axes named before the run **five gave a complete draw**.
The only difference is the axis of the length, and its size equals **1.61·10⁻⁴ with the size of the axis itself of 45.64**:
this is 3.53·10⁻⁶ of the axis (0.00035 per cent) and 3.73 per cent of the shift that each arm gave
by itself. There were no repetitions with other seeds, there is no estimate of the spread, there are only four updates per
arm. The run is deterministic, therefore 1.61·10⁻⁴ is exact arithmetic and not sampling noise; but with
one run and without an estimate of the spread a difference of such a size **does not allow one to claim that the hypothesis
is confirmed**: it lies below the resolution that this experiment can defend. Therefore
the final mark of the experiment is `DIFFERENCE_BELOW_DEFENSIBLE_RESOLUTION`.

By the rule of the verdict written in the code **before** the run ("better on at least one axis and no worse on
any"), the formal outcome was `SUPPORTED_FOR_NAMED_METRIC`. The rule did not change and was not adjusted
to the result; only the strength of the final record is lowered.

**A remark for future settings and not a rule changed in hindsight.** The rule "better on at least
one axis and no worse on any" turned out to be too coarse for differences of such a size: it does not
contain a minimal significant difference and therefore fires on a difference in the fourth digit.
Future passports of this family should set a minimal significant difference for each axis and
demand at least several repetitions for an estimate of the spread. The rule of the present experiment remained
untouched in the code.

### The deteriorations: next to it, not hidden in an average

The reward margin relative to the reference, in the neutral units of the sum, after the training:

| Pair | Arm A | Arm B |
|---|---|---|
| `C# sign 9-4:` (the preferred one is short) | +1.549·10⁻⁴ | +1.154·10⁻⁵ |
| `C# sign 4-9:` (the preferred one is long) | +9.447·10⁻⁴ | +8.325·10⁻⁴ |
| `C# sign 8-2:` (the preferred one is long) | +8.046·10⁻⁴ | +3.409·10⁻⁴ |
| `C# sign 2-8:` (the preferred one is short) | **−6.186·10⁻⁴** | **−4.108·10⁻⁴** |

The fourth pair got worse relative to the reference in **both** arms. The share of improved pairs is 3 of 4
(0.75) in both arms, identically. In three pairs of four arm A shifted the neutral margin more strongly than
arm B; in the fourth, the one that got worse, arm B spoiled less.

### The raw sums, averages and lengths after the training

| Pair | Length of the preferred | Length of the rejected | A: sum | A: average | B: sum | B: average |
|---|---|---|---|---|---|---|
| `C# sign 9-4:` | 1 | 8 | −5,39269 | −5,39269 | −5,39410 | −5,39410 |
| `C# sign 4-9:` | 8 | 1 | −49,24342 | −6,15543 | −49,24689 | −6,15586 |
| `C# sign 8-2:` | 8 | 1 | −55,92168 | −6,99021 | −55,92735 | −6,99092 |
| `C# sign 2-8:` | 1 | 8 | −6,93188 | −6,93188 | −6,93297 | −6,93297 |

The prompt in all four pairs takes 12 characters; only the answer is scored.

---

## 6. What this result does NOT prove

1. **The advantage of arm B is tiny.** 1.61·10⁻⁴ with the size of the axis itself of 45.64 is a relative difference
   of 3.5 millionths. The rule of the verdict did not contain a minimal significant threshold, therefore formally
   "better" fired. This must not be called a proved advantage of the average over the sum.
2. **Not one discrete indicator moved.** The share of right answers, the examination, the retention, the share of
   "the preferred one is ahead", the victories of the long preferred ones: everything remained exactly the same. Over four
   updates with a rate of 0.00001 the weights shifted by 4·10⁻⁵; this is too little for something
   to switch over.
3. **0 → 0 by the share of right answers is neither a proof of an absence of training nor a proof
   of a loss of the skill.** There is a separate cause of a measuring nature here: the passport sets a generation
   of exactly up to eight characters without a final marker, and the admissible reference answers are sometimes one
   character long. The model physically cannot stop after one character, therefore a full answer will never
   match a one-character reference. An after-the-fact observation outside the assigned axes, not counted into
   an axis: on the retention row `C# result sign: 9-4 =` the first generated character equals `+`, that is,
   it is right; on the row `C# result sign: 4-9 =` the first character is also `+`, that is, it is wrong.
4. **One comparison of two arms over four updates does not establish stability.** There were no repetitions with
   other seeds, there were no other lengths of answers, there were no other subject domains, there were no other
   models.
5. **Arm A is a repetition by formulas of the present behaviour of the product and not a run of the product
   trainer itself.** The match of the formulas is confirmed by a comparison with the product public score (the divergence is
   0), but the publication of a checkpoint, the rollback of a step and the memory of the answers of the reference from the product path
   were not reproduced here.

---

## 7. The divergences of the passport and the implementation

Recorded honestly, the product code was not edited.

| What | Passport | Actually | Influence on the comparison |
|---|---|---|---|
| Weight decay | 0 | 0.01 (rigidly set in the product trainer) | identical in both arms, the factor is preserved |
| Clipping of the gradient norm | 1 | not done at all | identical in both arms, the factor is preserved |
| Margin coefficient | 0.1 | 0.1 | matched |
| Learning rate | 0.00001 | 0.00001 | matched |
| AdamW optimizer | 0.9 / 0.95 / 1e-8 | 0.9 / 0.95 / 1e-8 | matched |

The second divergence, a more important one: the reduction being checked lives in **private** methods of the product
trainer, and a private method cannot be replaced from outside without editing the product. Therefore **both** arms go through
one narrow experimental copy of the training step and not through the product class `DpoTrainer`. The copy
preserves all the guards: the check of the exact material of a pair, the passport of the admission of each pair, the ban on a paid
external side, the permission of the server side of the admission before the first change of the weights and an update of only
those arrays for which a gradient is explicitly permitted. Not reproduced are: the publication of a checkpoint
by the means of the product trainer (the experiment saves the weights itself), the rollback of a step at an error of the publication and
the memory of the answers of the reference.

The snapshot of the sources named by the passport: `6e58d068db4de36b82afff49fd8a8f98eba8eb9c`. The actual
head of the branch at the moment of the run: `236b2d27bf038924005e11ab57468ac89079ec72`. The divergence
is recorded before the first access to the model.

---

## 8. The costs

The total time is 9.04 seconds, the processor time 4.53 seconds, the peak of the working memory 80.6 megabytes.
The training of arm A took 1.43 seconds, of arm B 3.07 seconds. The deadline of the passport for the run, 1200 seconds,
is kept with a large reserve.

The budget is kept exactly, without excesses: updates 8 of 8, presentations of pairs 32 of 32, forward passes
of the training 128 of 128, backward ones 64 of 64, generations 32 of 32, batches of the scoring of candidates 32 of 32, in all
515 forward passes of the model with a limit of 1200. 1280 characters were presented to the training, 2856 to the panel.

---

## 9. The exact source file, the method and the candidate of a correction

The place in the product being checked: the file `C:/Projects/llm_mvp_core/11.DPO/DpoTrainer.cs`, the method
`ComputeTargetLogProbs` (lines 1116–1149) and the method `BackwardLogProbs` (lines 1152–1201). The choice
of the reduction is not an independent decision today: it is computed as
`sumTargets = batch.MaterialVersion == DpoExactPairMaterial.Version`, that is, "the exact material of a pair"
automatically means "the sum". Both reductions are already written in the product: the branch with the average is used
for outdated material.

**The candidate of a correction (a proposal, not a permission for an edit).** Make the reduction an explicit declared
parameter of the training goal and not a consequence of the version of the material: pass it together with the version of the goal,
change the denominator of the score and the denominator of the derivative by one and the same change and issue a new name
of the version of the goal, so that old receipts cannot be confused with new ones.

**What this run does NOT give as a ground for such a correction.** The influence of the average on the training itself is measured
here at the level of the fourth digit and is indistinguishable from an insignificant one. This run grounds another,
narrower conclusion: **the present summing reduction makes the length of an answer the decisive factor of the preference**:
the right eight-character answer loses to the wrong one-character one by 43 units, and the share of pairs with
a right preference falls from 3 of 4 to 2 of 4 only because of the method of the reduction. This is a measured fact
about the scoring rule, and it is exactly this that deserves a continuation: a longer training, other lengths of answers,
other subject domains.

---

## 10. Where the raw material lies

All the files are in the folder `C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P0501/results/attempt-0001`:

- `before.json`: the inventory of the inputs with the fingerprints, the identities of the sources, the description of the difference of the arms,
  the proof of the single factor, the whole control of the harness and the taking of the panel at the start for each
  arm;
- `arms.json`: both arms in full: the records of each update tied to the state, the row-by-row
  numbers of each pair, the shifts of each named weight, the state of the optimizer and of the admission;
- `after.json`: the final states of both arms, the fingerprints of the weights, the state of the optimizer and
  of the generator, the list of the saved checkpoints, the final taking of the panel;
- `metrics.json`: the summarised indicators, the definitions of all the shares, the divergences of the passport and the implementation,
  the limits of the conclusion;
- `status.json`: the acceptance document of the attempt with the full indicators;
- `build.log`, `run.log`: the full output of the build and of the run;
- `head.txt`: the actual head of the branch at the moment of the run;
- `arm-A/weights-after-update-01..04.bin` and `arm-B/weights-after-update-01..04.bin`: four
  saved checkpoints of the weights per arm, 320 620 bytes each; the fingerprints are written in
  `after.json`.

The source code of the experiment is in the folder `C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P0501`:
`Experiment.csproj`, `Program.cs`, `Run-Experiment.ps1`, `src/P0501AdmissionBridge.cs` (the bridge to
the product door of the admission), `src/P0501PreferenceStep.cs` (the narrow copy of the training step with all
the guards), `src/B/P0501ResponseReduction.cs` (the only place where the arms diverge),
`src/Libs/ContinuousLearning/ContinuousLearning.csproj` (the experimental copy of the assembly of continuous
training: the product sources plus three files of the experiment).

---

## 11. The final fields

```text
execution_status:                        TERMINAL_OK
learning_validity:                       VALID_FOR_NAMED_UNIT
hypothesis_status:                       DIFFERENCE_BELOW_DEFENSIBLE_RESOLUTION
hypothesis_status_from_preregistered_rule: SUPPORTED_FOR_NAMED_METRIC
```

In human terms, and first the numbers: the run took place completely and within the budget; the training was real in
both arms and is fit for a comparison. Of the six axes named before the run **five gave a complete draw**,
and the only difference was **1.61·10⁻⁴ with the size of the axis of 45.64**: 3.53·10⁻⁶ of the axis and 3.73
per cent of the own shift of each arm, without a single repetition and without an estimate of the spread, over four
updates. Only after these numbers can one speak of the word "confirmed": **to claim a confirmation
of the hypothesis on such a difference is not allowed**, it lies below the resolution of the experiment. The rule written in the code
before the run formally gave `SUPPORTED_FOR_NAMED_METRIC`; the rule was not rewritten, the numbers did not
change, the run was not repeated: only the strength of the final record is lowered.

The most valuable thing that this run measured is taken out into section 0: the size of the punishment for the length in the present
summing reduction is 42.97 units against the right long answer, and the share of a right
preference is 2 of 4 by the sum against 3 of 4 by the average. This is a property of the scoring rule and not an improvement
of the model.
