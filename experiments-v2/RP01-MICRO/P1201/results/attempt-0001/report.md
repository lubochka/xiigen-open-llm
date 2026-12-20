# P12-PRIMARY-01 (subcase P12.1): with a zero rate of the warm-up the first lesson is lost entirely, and one edit of the zero step brings it to the weights

Domain: a programming language, the sign of the result of an ordinary integer difference in
a C#-like setting. Executor: Claude Opus 5 (`claude-opus-5`), the default model
of the current session, without a reassignment of the model and of the reasoning effort.
Checker: the check was not performed (an independent check by another worker was not
carried out).
execution_status: COMPLETED.
learning_validity: VALID_FOR_NAMED_UNIT; the unit is the four trainable arrays
of the q/v adapters of one block (`lora.block_0000.q_proj.lora_a|lora_b`,
`lora.block_0000.v_proj.lora_a|lora_b`), 896 numbers in total; the raw "before" and "after" are
`before.json` (`start_hashes`, `panel_before`) and `after.json`
(`final_hashes`, `panel_after`), step by step `arms.json` (`arm_b.steps`).
hypothesis_status: SUPPORTED_FOR_NAMED_METRIC, for the named pair of observations
(zero updates and a full preservation of the state in arm A against four
real updates with an independently confirmed dose in arm B).
Sources: the passport `<!-- BEGIN PRIMARY-2026-10-27:P12 -->` of the card
`cards/P12-optimizer-boundaries.md` (lines 3–27); the raw data are
`before.json`, `arms.json`, `after.json`, `metrics.json`, `status.json`,
`gold-oracle.json`, `source-hashes.json`, `source-snapshot-compare.json`,
`build.log`, `run.log`, `timing.json`; the command is
`pwsh -NoProfile -File C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P1201/Run-Experiment.ps1`.
The completed updates are counted separately from the errors of writing; there were no errors
of writing. There are no arms left undone.

## What was changed

The single factor is **the number that the learning rate schedule outputs on the very
first (zero) step of the supervised training**.

The source mechanism: `04.TrainingLoop/Schedulers/CosineWithWarmup.cs::GetLr`
computes the warm-up as `top * step / warm-up`, therefore with a warm-up of 4 and step 0
it outputs exactly 0. This number is taken by the product training step
`04.TrainingLoop/Trainer.cs::TrainSupervisedNextTokenStep`, and with
a nonpositive rate it zeroes the gradients and refuses to work
(`Trainer.cs:129` is the check, `Trainer.cs:132` is the refusal itself). The lesson is written into
the trainable arrays of the q/v adapters, and they are read by the ordinary product generator
of the answer `09.Inference/TextGenerator.cs::GenerateDetailed`.

- **Arm A is the source code without changes.** The schedule is
  `CosineWithWarmup(warm-up 4, total 8, top .001, bottom .0001)`; at step 0 it
  output 0. One attempt of lesson T1, a bypass of the refusal by calling the next step was not
  performed.
- **Arm B is an edit of only the experimental copy, and only of the zero step.**
  For the time of one call the private field of the schedule inside `Trainer` holds a second
  explicit schedule whose value at step 0 equals `top/4 = .00025`; right
  after the step the product schedule returns to its place, and steps 1, 2, 3 take
  the ordinary product .00025, .0005, .00075.

An important correction to the set-up of the work order: `TrainSupervisedNextTokenStep` **does not
accept the learning rate as an argument**; its signature is
`(LlmModel model, AdamW optimizer, IReadOnlyList<int> tokenIds, float weight)`,
and the rate is taken inside from the private `_scheduler` (`Trainer.cs:128`). Therefore
another number at the zero step is set by a narrow reflection adapter to this
private field (`src/NativeAccess.cs`, `src/FirstStepRateSchedules.cs`).
The product sources were not edited at that, and the product ban on
a nonpositive rate was not disabled in either arm: in arm A it fired
for real.

There is no copy of the product training algorithm in the experiment: the model, the training step,
the AdamW optimizer, the schedule and the generator are real product objects
connected through `ProjectReference`. Exactly two private members of the
product are touched: `Trainer._scheduler` and `Trainer._supervisedStep` (the last one is only
read).

## What it was checked on

The shared start S0 is
`experiments-v2/RP01-MICRO/_shared-learned-starts/h64-rms-row/v1`; the fingerprint
of the weights matched the passport (`8721dd57…fdec`), all seven inputs matched the manifest
of the set, the donor step counter of the optimizer is 400. The model: vocabulary 256, window 64,
hidden layer 64, one layer, 4 heads, 2 key/value heads, the fully connected one
176; the q/v adapters of rank 4, alpha 8, dropout 0. Both arms received **separate**
copies of the weights, separate optimizers with equally imported donor
moments and the counter 400, a restored state of the generator and a separate step
of the schedule 0. The reference is a third unchangeable copy of S0, it was not trained.

The lessons are taken byte for byte from the donor `data.source.jsonl` and compared with the ready
material `data.material.json`: T1 `C# result sign: 9-4 =` → `+`,
T2 `C# result sign: 4-9 =` → `-`; the length of the request is 21 characters, of the answer 1 character,
there is no invented line feed. The exam: E1 `C# result sign: 8-3 =` → `+`,
E2 `C# result sign: 3-8 =` → `-`. T1 and T2 stand on the panel separately as
retention and not as a held-out sample. The reference is the literal sign of an ordinary
integer difference; it is computed independently and written to disk
(`gold-oracle.json`) **earlier** than the consumer, read back already from the file and was not passed to the
generation.

The answer is taken by the product `TextGenerator.GenerateDetailed`, exactly one new
character, temperature 0, the cut-offs by the number of candidates and by the sum of probabilities are
switched off. The end marker is in fact not set: in the detailed mode the generator
takes it only from the passed value (`TextGenerator.cs:213`), therefore
the fallback `tokenizer.EosToken = 255` does not take part in this reading; all 16 readings
stopped by the length limit. Next to it, on the same request, the logarithmic probabilities of "+" and "-"
were read by a separate forward pass.

**The budget: the planned and the actual one matched exactly.**

| Operation | Plan | Fact |
|---|---:|---:|
| Training forward passes | 5 (A 1, B 4) | 5 |
| Training backward passes | 5 (A 1, B 4) | 5 |
| Updates of the optimizer, arm A | 0 | 0 |
| Updates of the optimizer, arm B | 4 | 4 |
| Generations of one character each | 16 | 16 |
| Evaluating forward passes | 16 | 16 |
| Presentations of characters in the lessons | — | 105 |

The mandatory guards of the passport are counted **separately** and do not enter the training
dose: 23 requests to the schedule, 12 snapshots of the state, **zero** additional
forward and backward passes over the model. The independent recomputation of the dose did not cost a
single extra pass, because it restores the gradient from the already
exported moments of the optimizer. There were no extra operations beyond the budget.

The time limits: the build 259.5 s (limit 600), the run 4.4 s (limit 1200), in total 263.9 s
(limit 1800). All limits are kept.

## What came out

| Indicator, unit and scope | A before | A after | B before | B after | Change and meaning |
|---|---:|---:|---:|---:|---|
| Updates of the optimizer per arm, pcs | 0 | 0 | 0 | 4 | A: a product refusal before the optimizer; B: four real updates |
| Changed numbers of the trainable arrays, of 896 | 0 | 0 | 0 | 896 | A did not shift by a single number; B shifted all the permitted ones |
| Step counter of the optimizer | 400 | 400 | 400 | 404 | A did not touch the counter; B passed four steps |
| Step counter of the schedule | 0 | 0 | 0 | 4 | A did not credit the step even as a used one |
| Changed numbers of the moments of the optimizer | 0 | 0 | 0 | all four arrays | A: the moments are whole; B: the moments are updated |
| Length of the vector of the change of the weights | 0 | 0 | 0 | 0.017472 | A measure of how far the lesson reached the weights |
| The largest change of one number | 0 | 0 | 0 | 0.0019078 | The same |
| Right answers of the panel, of 4 | 2 | 2 | 2 | 2 | The accuracy did not change in either arm |
| Retention (T1, T2), right ones of 2 | 1 | 1 | 1 | 1 | T1 is retained, T2 was wrong and stayed so |
| Exam (E1, E2), right ones of 2 | 1 | 1 | 1 | 1 | E2 is right, E1 was wrong and stayed so |

**Arm A: what exactly happened before the refusal.** It must not be called "there was no backward
pass". The product order inside the step is this: the check of the inputs, the collection of
the trainable arrays, the forward pass of the model, the calculation of the loss, the backward pass,
the clipping of the gradient norm, and only then the request for the rate and the refusal. A direct
piece of evidence in the raw data: after the refusal the gradient arrays of all four
trainable arrays are **allocated** (`grad_allocated: true`) and **zeroed**
(`grad_all_zero: true`). Only the backward pass could have allocated them, and the refusal itself
zeroed them. The refusal came from the product code and not from an exception invented
in the experiment: the type `System.InvalidOperationException`, the text
"Training learning rate must be finite and positive.", the method
`TrainingLoop.Trainer.TrainSupervisedNextTokenStep`, the assembly `TrainingLoop`,
the file `C:\Projects\llm_mvp_core\04.TrainingLoop\Trainer.cs`, **line 132**
(the check stands above it, on 129). The step did not return a loss: the exception
interrupted it before the value was returned.

**Arm A: the preservation of the state.** The snapshots were taken immediately before and right
after the attempt, without a silent restoration between them. Everything matched:
changed numbers of the weights 0, changed numbers of the moments 0, the step counter
of the optimizer 400 → 400, the step counter of the schedule 0 → 0, the fingerprint of the state of
the generator did not change. The panel of arm A after the attempt matched the panel before
character for character and number for number.

**Arm B: an independent check of the dose.** It is checked not by the word of the product but
by own arithmetic under the rule of AdamW pinned in advance. The gradient
is restored from the exported moments as `g = (m' − b1·m)/(1 − b1)`;
the second moment serves as an independent comparison (`v' = b2·v + (1 − b2)·g²`) and agreed
in all 896 numbers. Then the expected weight is computed by the rule. With the named
rate .00025 the divergences are **zero** of 896 with the tolerance declared in advance
(absolute 1e-5, relative 1e-4 outside the near-zero zone 1e-6); the actual
largest divergence over the arrays is 7.3e-09…2.9e-08, that is, two to three orders
smaller than the tolerance. The inverse problem gives a derived rate in the range
0.00024706…0.00025262 with the named 0.00025.

The decisive check of the candidates at the zero step: the observed shift of the weights
is explained **only** by the rate .00025.

| Candidate rate | Unexplained numbers of 896 | Fits |
|---|---:|---|
| 0 | 704 | no |
| .00025 | 0 | **yes** |
| .0005 | 704 | no |
| .001 | 832 | no |

Steps 1, 2, 3 of arm B are checked by the same method: divergences 0, the derived
rates 0.000246…0.000253, 0.000498…0.000502, 0.000746…0.000751 with
the product .00025, .0005, .00075. The substitution of the schedule lived exactly one step: at
every following step it is checked that inside `Trainer` its
own product schedule object stands again.

**Arm B: the loss and the panel.** The loss by steps: T1 1.1465623 → (the second pass of
the same lesson) 1.1454793, that is, −0.0010830; T2 1.2088256 → 1.2075834, that is,
−0.0012422. The answers of the panel and the logarithmic probabilities:

| Row | Reference | Answer before | Answer after | logP(+) before → after | logP(−) before → after | Margin "the reference minus the other sign" before → after |
|---|---|---|---|---|---|---|
| T1 (retention) | `+` | `+` | `+` | −1.347864 → −1.343394 | −3.209101 → −3.206702 | +1.861236 → +1.863307 (+0.002071) |
| T2 (retention) | `-` | `+` | `+` | −2.229599 → −2.232680 | −2.428025 → −2.411757 | −0.198426 → −0.179078 (+0.019349) |
| E1 (exam) | `+` | `-` | `-` | −3.050160 → −3.052927 | −2.571303 → −2.558470 | −0.478857 → −0.494457 (−0.015601) |
| E2 (exam) | `-` | `-` | `-` | −2.933742 → −2.934527 | −2.547559 → −2.533243 | +0.386183 → +0.401284 (+0.015101) |

The panels "before" of both arms matched number for number: this was checked by a separate guard
and was a condition of the launch.

**The cost of the transition of training.** Arm A: one forward and one backward pass,
zero updates, zero changed numbers, that is, the whole work of the forward and the backward
pass was spent for nothing. Arm B: four forward, four backward passes,
four updates, 896 changed numbers. The difference B − A: +4 updates,
+896 changed numbers, +3 forward and +3 backward passes (by the set-up: A is one
attempt, B is four lessons), the length of the vector of the change +0.017472.

The time, the processor and the memory were measured for the whole run and not by the arms,
therefore they are not divided by the arms: the time of the run of the host of the experiment 1823.7 ms,
the processor time 1187.5 ms, the peak of the working set of the process 59,990,016 bytes,
the total allocations 87,557,024 bytes, the managed heap at the end 10,951,192 bytes.
The build took 259.5 s.

The layers of the model: 1 in total, trainable arrays 4 (896 numbers). The levels of Unit/Flow are not
applicable: the experiment works directly on the product training step and does not touch these levels;
the preparation effort was not measured separately.

## The gains and the deteriorations

**The gain on the axis "the lesson reaches the trainable state".** It is measured, and it is
the main one: with the present product schedule the first lesson is lost entirely:
zero updates, zero changed numbers of 896, the counters and the generator are untouched,
and at the same time the forward and the backward pass are performed all the same and thrown away. One edit
of the zero step is enough for the very same lesson to reach the weights: 4 updates,
896 changed numbers, and the dose of exactly .00025 is confirmed by an independent recomputation.

**The gain on the axis "an honest refusal".** The product refusal turned out to be exactly
fail-closed and clean: it does not spoil the state. This is also a measured useful
fact: after the refusal the weights, the moments, both counters and the generator stayed
bitwise the former ones, so a repeated attempt with a corrected rate starts
from exactly the same state, without a hidden partial mutation.

**A small gain by the confidence on three rows of four.** The margin of the reference
grew on T1 (+0.002071), T2 (+0.019349) and E2 (+0.015101).

**The deteriorations are side by side, they must not be hidden.**
1. The accuracy did not grow: 2 right ones of 4 both before and after, in both arms. Four
   lessons are too small a dose to flip the wrong answers; nobody promised
   this.
2. On the exam row E1 (reference `+`) the margin worsened by 0.015601.
   Together with the growth on T2 and E2 this says that over four lessons the model shifted
   towards the answer "-" and did not learn the conditional rule of the sign: it helped two
   rows with the reference "-" and harmed the only row with the reference "+", which
   was wrong before that too.
3. Arm A spent a full forward and backward pass on a lesson of which
   nothing remained. This is the price of the present behaviour and not a gain.
4. The build took 259.5 s against 4.4 s of the run, that is, almost the whole
   observed cost of the experiment fell on the compilation and not on the training.

An expectation of a result is not a result; not one number above was obtained
by an expectation.

## The limit of the conclusion and the candidate of a change

**What the measurement proves.** For this particular start, this configuration
of the schedule (warm-up 4, total 8, top .001, bottom .0001) and this training step:
the zero step really gives exactly 0; the product training step really
rejects such a rate from its own code on line `Trainer.cs:132`; the refusal
happens AFTER the forward and the backward pass and BEFORE the optimizer; the state
is preserved completely at that; a replacement of exactly one number of the zero step by
.00025 leads to a real update of exactly the permitted weights with a dose
confirmed by an independent recomputation.

**What the measurement does NOT prove.**
- It does not prove a growth of the quality: the accuracy 2/4 did not change, and the shift of the margin on
  three rows of four is not a learned rule of the sign.
- It does not prove that .00025 is the right or the best value of the first step.
  One number named in advance was checked, other values were not compared.
- It proves nothing about other subcases of P12 (the clipping of the norm, a partial
  state, a nonfinite gradient, a re-creation of the Trainer, pretraining): they were not
  launched.
- It proves nothing about the behaviour with a warm-up other than 4 and about
  the pretraining path `RunPretrainingCoreAsync`, where the check of the rate is different
  (0 is admitted there: `Trainer.cs:241`).
- The time, the processor and the memory are observations of one run without a control by repetitions;
  the cause of the differences in time was not established, nothing is asserted about the JIT and
  noise.
- An independent check by another worker was not performed. The check of the dose is
  independent by its method (own arithmetic under a pinned rule instead of the words of
  the product), but it was performed by the same executor.

**A divergence of the sources from the snapshot of the design.** Of the seventeen product files
used, sixteen matched the snapshot byte for byte,
`6e58d068db4de36b82afff49fd8a8f98eba8eb9c`. Exactly one diverged:
`00.TensorCore/Core/TensorOps.cs` (in the working tree `1cc7846516a…`, in the snapshot
`0f1118185c2…`). The difference is a narrowing of the fast branch `Transpose` to the four-axis
case of attention: the output is the same element for element, only the way of computing
the index changes, that is, the time. It does not influence the measured factor (the value of the schedule at the zero
step), and it does not influence the comparability of the arms either, because
the same code is executed in both arms. A reservation: it may influence the absolute numbers
of time and processor, therefore they are not attributed to
the factor. A separate correction: the summary counter of divergences in
`source-snapshot-compare.json` reports 5 instead of 1 because of a counting error in
the launcher; the analysis and the correction are in
`source-snapshot-compare-correction.md`, the row-by-row data themselves are right, the experiment was not
relaunched.

**The exact source method and the proposed candidate for a change, for the decision of Luba.**
The main code is not changed automatically.

The method: `04.TrainingLoop/Schedulers/CosineWithWarmup.cs::GetLr`, lines 31–32.
Now:

```csharp
if (step < _warmupSteps)
    return _maxLr * step / Math.Max(1, _warmupSteps);
```

The candidate (under discussion, not applied): make the warm-up 1-based, that is,
`_maxLr * (step + 1) / Math.Max(1, _warmupSteps)`, so that the first step receives
`top/warm-up` and not zero.

What this touches and why the decision is not automatic: such an edit shifts
THE WHOLE warm-up by one step, so it also changes the pretraining path
`RunPretrainingCoreAsync`, which calls the same schedule (`Trainer.cs:240`) and
does admit a zero rate. Therefore there are two variants different in meaning:
(1) edit the schedule itself, which touches both paths at once; (2) leave
the schedule as it is and forbid a zero rate at the input exactly in
`TrainSupervisedNextTokenStep`, for example by refusing even before the forward pass, so as
not to spend the forward and the backward pass for nothing, or by taking `GetLr(_supervisedStep + 1)`
only for the supervised training. This experiment checked only that a nonzero
number at the zero step works and reaches the weights; which of the two variants
to accept is the decision of Luba. No new runs were performed for the sake of writing this
report.
