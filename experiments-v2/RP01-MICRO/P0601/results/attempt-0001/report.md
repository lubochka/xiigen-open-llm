# P06-PRIMARY-01: a permutation of the signs of the training vector with one density

The domain: the sign of the result of an ordinary integer difference in C#. The executor: Claude Opus 5 (`claude-opus-5`), a Claude Code sub-agent; the reasoning mode is not disclosed by the platform.
The checker: was not performed; an independent check by another worker was not carried out.
execution_status: COMPLETED (`TERMINAL_OK`, exit code 0).
learning_validity: VALID_FOR_NAMED_UNIT; the unit is the q/v adapters of one block of the model H64 (4 trainable arrays of numbers of 16); raw before/after: `before.json` (the fingerprint of all the numbers `afc5e585a04d9473…`, the step counter of the optimizer 400) and `after.json` + `arm-A/weights-after-update-01.bin`, `arm-B/weights-after-update-01.bin` (the fingerprint of all the numbers `08e3e77eb31e86aa…`, the step counter 401).
hypothesis_status: SUPPORTED_FOR_NAMED_METRIC by the preregistered rule; the rule is written in the code before the run and was not rewritten. The hypothesis being checked: "the present path of the training reads only the DENSITY of the training vector and is insensitive to a permutation of its signs".
The sources: the passport is `docs/plans/replanning-possible-diffs/experimets/cards/P06-teaching-vector-adamw.md`, section "P06-PRIMARY-01" (lines 3–27). The raw data is in this same folder: `before.json`, `arms.json`, `after.json`, `metrics.json`, `status.json`, `run.log`, `build.log`, `head.txt`, `arm-A/*`, `arm-B/*`. The command is `pwsh -NoProfile -File "C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P0601/Run-Experiment.ps1"`. The head of the branch at the moment of the run is `11447281c0167e5f681cd395be954b67f1541df0`. The completed updates (2) are recorded separately from any errors of saving: there were no errors of saving.

## 0. The main result in plain words

Each training pair brings into the training not only a text but also a small "training vector": a set of numbers by which the pair expresses its meaning. The experiment gave one and the same pair two different vectors: in arm A `[-1, +1]`, in arm B `[+1, -1]`. There are as many numbers, the same two cells are filled, only the signs differ.

After a real training of both arms **everything** that the experiment measured matched byte for byte:

- the multiplier of the strength of the contribution of the pair is 1.0333333 in both arms;
- the multipliers that went into the backward pass are −0.025833333 and +0.025833333 in both arms;
- the loss and the reward margin at the update are 0.7162521 and 0 in both arms;
- the fingerprint of all the numbers of the model after the training is `08e3e77eb31e86aac913626188ed732bbebb29b5a6554b968bfe108e5b007677` in both arms;
- the fingerprint of the moments of the optimizer is `226753892ab9c1f274eb9777fcedc742203234367a02556612f8df2ae2178144`;
- the fingerprint of the state of the generator of random numbers is `663abae4617d1e88deeffbeb14d1c049e5219c56411a0fc99145acf07b183263`;
- all four rows of the reading of the panel and both logarithmic scores on each row.

The divergence of the multipliers equals exactly zero, not "less than the tolerance": the numbers matched bit for bit. This is the measured observation: **the present formula of reading the training vector sees only HOW MANY cells are filled and completely loses their signs.**

What this does NOT mean: this is neither a proof that the optimizer is broken nor a proof that the training vector is useless in general. The passport itself demands this reservation, and it is fulfilled here.

## 1. What was changed

**One factor: the materialised values of the training vector of a pair.**

- A is the original behaviour: the pair gets the training vector `[-1, +1]`.
- B: the same pair gets `[+1, -1]`.

The vector is put into the package of the pair by the **product** materialiser: `18.CapabilityTraining/LlmIngredientLogicalUnits.cs::LogicalDpoTrainingUnit.PrepareExecution` (lines 1805–1839) through `LogicalDpoPreparedBatchMaterializer.Prepare`. The experiment only passes the values into the field `LogicalDpoPreferenceExample.TeachingVector`; further the product works. The product sets the weight of a pair to 1: the experiment checked this and would have refused with another value.

The vector is read during the training by `11.DPO/DpoTrainer.cs::VectorSignal` (lines 1240–1247):

```csharp
var activeSlots = vector.Count(value => MathF.Abs(value) > 1e-6f);
return Math.Clamp(1f + (activeSlots / 60f), 1f, 2f);
```

This formula **did not change in either arm**. The narrow experimental copy of the training step (`src/P0601PreferenceStep.cs`) repeats it character for character; unlike the previous experiment of the series, there is not a single switch between the arms here: the whole code of the arms is the same, only the data of the vector differs. The only place where the arms diverge is the file `src/B/P0601TeachingVectorFactor.cs`, in which exactly two arrays of numbers lie.

Where the lesson is written: into the q/v adapters of one block of the model (`lora.block_0000.q_proj.lora_a/lora_b`, `lora.block_0000.v_proj.lora_a/lora_b`), 4 trainable arrays of 16; the other 12 are frozen. Who reads what was learned: the product's own generator of text `Inference.TextGenerator.GenerateDetailed` and the native scoring of the logarithmic probability on the same mask of the answer.

The right to change the weights is not issued by the trainer to itself but by the product server side of the admission: a decision on the management of the data → `TrainingDataGovernanceAdmission.Validate` → `DpoPairTrainingContentAuthority.Project` → `ServerOwnedLegalTrainingTeacherAdmissionAuthority.Issue` → a lease by the name of the domain → `IssueDpoTrainerMutationAdmissionCapability()`. The guards were not removed (`src/P0601AdmissionBridge.cs`). The salt of the checking journal is one and the same in both arms, the fingerprint is `30bfb7a120d11347…`; the fingerprint of the content of the lease is also one in both arms: `1e51b4ba7d030dc9f4da…`.

The product code and the product tests are not changed by a single byte.

## 2. On what it was checked

**The start.** The common saved trained point `experiments-v2/RP01-MICRO/_shared-learned-starts/h64-rms-row/v1`. The fingerprint of the weights matched the one declared by the passport, `8721dd57b11fa61b…`, **before the first access to the model**; the step counter of the optimizer in the set is 400. Five independent copies are restored: the trained A and B, an unchanged reference for each arm and one model only for the control of the harness. The fingerprints of the starts of A and B and of both references matched. The moments of the optimizer are restored in both arms (the counter 0 → 400); at a failure of the restoration the experiment would have been interrupted.

**The training (TRAIN), donor bytes.** T1 `C# result sign: 9-4 =` → the preferred `+`, the rejected `-`; T2 `C# result sign: 4-9 =` → the preferred `-`, the rejected `+`. The prompts and the preferred answers are compared byte for byte with the donor rows `data.material.json`/`data.source.jsonl`; at a divergence the experiment would have refused.

**The examination (EXAM).** E1 `C# result sign: 8-3 =` → `+`; E2 `C# result sign: 3-8 =` → `-`. T1 and T2 stand on the panel as retention and not as a held-out check.

**The reference of the right answer** is computed from the prompt itself by an ordinary integer difference and is never passed into the generation.

**The reading.** The own `TextGenerator.GenerateDetailed`, no more than one character, temperature 0, topK 0, topP 1, seed 62001, the final marker is absent, which is checked (`eos: null`). Next to it, on the same prompt, there are the logarithmic probabilities of `+` and `-`. By causality the row of the output that predicts the character of the answer depends only on the prompt, therefore both quantities are honestly taken by **one** conditional forward pass; this is separately proved by control 3.

**The budget: the plan and the fact.**

| Quantity | Plan of the passport | Fact |
|---|---:|---:|
| Updates of the weights (both arms) | 2 | 2 |
| Applications of the optimizer | 2 | 2 |
| Presentations of pairs | 4 | 4 |
| Forward passes of the training | no more than 16 | 16 |
| Backward passes of the training | no more than 8 | 8 |
| Generations of one character each | 16 | 16 |
| Conditional forward passes of the scoring | 16 | 16 |
| Forward passes of the control of the harness | declared separately | 3 |
| Forward passes of the model in all | — | 51 |
| Characters presented to the training | — | 176 |
| Characters presented to the panel | — | 688 |

Beyond the training budget **only three** forward passes of the control of the harness are performed; they are listed as a separate row and not included in the training budget. There were no other superfluous operations: neither a warm-up, nor repetitions, nor the order B→A, nor a third update.

## 3. The control of the harness: three checks

### 3.1. The sensitivity of the multiplier of the vector to the sign

The native formula is computed on three vectors of identical density (2 filled cells of 2):

| Vector | Filled cells | Multiplier |
|---|---:|---:|
| `[-1, 1]`: arm A | 2 | 1.0333333 |
| `[1, -1]`: arm B | 2 | 1.0333333 |
| `[1, 1]`: the control one | 2 | 1.0333333 |

The divergence of A and B: 0.000E+000, a bitwise equality of the single-precision numbers: yes. The control vector `[1, 1]` is recomputed **analytically, without a third update of the weights** (`extra_update_performed: false`). This is an observation and not a refusal: the equality is expected here with the formula "density only" and by itself says nothing about the optimizer.

### 3.2. The instrument of the derivative: the central difference against the analytical formula

This is checked on two coordinates of the output of the model, step 1e-3, the difference is computed in double precision.

| Coordinate | Difference | Formula | Abs. divergence | Rel. divergence | Result |
|---|---:|---:|---:|---:|---|
| the needed character at the scored position | 0.7402054381779877 | 0.7402054667472839 | 2.857e-08 | 3.860e-08 | passed |
| a neighbouring character at the same position | −0.0003638317442877792 | −0.0003638315829448402 | 1.613e-10 | 4.435e-07 | passed |

The tolerance of this control is its own one (abs. 1e-4 or rel. 1e-2). It **neither replaces nor weakens** the tolerance of equality from the passport (abs. 1e-5 and rel. 1e-4), by which the quantities of the arms are judged; both are recorded in `metrics.json` separately.

### 3.3. A comparison with the product and the causality of the reading

- The narrow copy of the scoring against the product public `11.DPO/DpoTrainer.cs::EvaluateAverageNextTokenLogProbability` on the same mask: −1.3478643 against −1.3478643, the divergence 0.000E+000. There is one scored position, therefore the sum equals the average (`mask_weight = 1`).
- The distribution of the predicting row with an appended `+` and with an appended `-`: the largest divergence is 0.000E+000. So one conditional pass really gives both quantities `logP(+)` and `logP(-)` exactly and not approximately.

All three controls are passed.

## 4. What came out

The unit of measurement of "the advantage of the right sign" is the difference of the logarithmic probabilities `logP(верный) − logP(неверный)` (the right one minus the wrong one) on the same prompt; the larger, the better. The shares are computed on the panel of 4 rows and on 2 training pairs.

| Indicator, unit and scope | A before | A after | B before | B after | Change and meaning |
|---|---:|---:|---:|---:|---|
| Multiplier of the training vector (dimensionless, both pairs) | 1.0333333 | 1.0333333 | 1.0333333 | 1.0333333 | A and B are equal bit for bit: the signs are not read |
| Multiplier from above, the preferred side | not applicable | −0.025833333 | not applicable | −0.025833333 | equal: the gradient does not distinguish the arms |
| Multiplier from above, the rejected side | not applicable | +0.025833333 | not applicable | +0.025833333 | equal |
| Loss at the update (units of the goal, BEFORE the update) | not applicable | 0.7162521 | not applicable | 0.7162521 | equal |
| Reward margin at the update (BEFORE the update) | not applicable | 0.000E+000 | not applicable | 0.000E+000 | at the start the policy equals the reference |
| Largest shift of a named weight (absolute) | 0 | 1.0132790e-05 | 0 | 1.0132790e-05 | the training took place and is identical |
| Largest shift of a named weight (relative) | 0 | 0.004062374 | 0 | 0.004062374 | equal |
| Trainable arrays that shifted (of 4) | 0 | 4 | 0 | 4 | all the q/v adapters changed |
| Step counter of the optimizer | 400 | 401 | 400 | 401 | advanced by exactly 1 update |
| Fingerprint of all the numbers of the model | `afc5e585a04d9473…` | `08e3e77eb31e86aa…` | `afc5e585a04d9473…` | `08e3e77eb31e86aa…` | the final states are equal byte for byte |
| Fingerprint of the moments of the optimizer | `539d11e925bbff67…` | `226753892ab9c1f2…` | `539d11e925bbff67…` | `226753892ab9c1f2…` | equal |
| Fingerprint of the state of the generator | step 400 | `663abae4617d1e88…`, step 401 | step 400 | `663abae4617d1e88…`, step 401 | equal |
| **(a)** Share of right answers of the panel (4 rows) | 0.50 | 0.50 | 0.50 | 0.50 | did not change |
| **(b)** Share of improvement relative to the reference, neutral units (2 pairs) | 0.00 | 1.00 | 0.00 | 1.00 | both pairs improved, but by a tiny amount |
| **(c)** Share of "the preferred one is more probable than the rejected one" (2 pairs) | 0.50 | 0.50 | 0.50 | 0.50 | did not change |
| Advantage of the right sign, T1 (logarithmic units) | 1.861236 | 1.861983 | 1.861236 | 1.861983 | +0.000747 |
| Advantage of the right sign, T2 | −0.198426 | −0.197192 | −0.198426 | −0.197192 | +0.001234, but the sign remained wrong |
| Advantage of the right sign, E1 | −0.478857 | −0.479959 | −0.478857 | −0.479959 | −0.001102 (a deterioration) |
| Advantage of the right sign, E2 | 0.386183 | 0.387318 | 0.386183 | 0.387318 | +0.001135 |

The three shares are separated deliberately and are **not called by one word "accuracy"**: (a) the share of right generated answers; (b) the share of training pairs with a positive margin relative to the reference model (at the start it equals zero by definition, therefore "0 → 1" is not an achievement here but a property of the definition); (c) the share of pairs where the preferred answer is really more probable than the rejected one, without any reference.

The margin relative to the reference after the training: T1 7.469e-05, T2 1.234e-04 (units of reward, the margin coefficient 0.1). Both quantities are positive but extremely small.

Each actual answer of the panel and the reference, by the taking on the final published weights (identical in both arms):

| Row | Kind | Reference | Output before | Output after | Right before | Right after | logP(+) after | logP(−) after |
|---|---|---|---|---|---|---|---:|---:|
| T1 | training and retention | `+` | `+` | `+` | yes | yes | −1.347509 | −3.209493 |
| T2 | training and retention | `-` | `+` | `+` | no | no | −2.230960 | −2.428152 |
| E1 | examination | `+` | `-` | `-` | no | no | −3.051791 | −2.571832 |
| E2 | examination | `-` | `-` | `-` | yes | yes | −2.935352 | −2.548033 |

The saved start proved only T1 acquired (`acquired_ids: ["T1"]` in the inventory of the set). It did not prove T2 acquired, and after one update T2 is still answered wrong. There is no "0 → 0 as retention" here: T1 was right both before and after, and this is recorded as retention and not as an acquisition.

The metrics of a step are computed BEFORE the application of the optimizer, therefore the record of an update describes the state BEFORE it. The final state is taken **separately** on the published weights: 4 generations and 4 conditional passes of the scoring per arm.

The cost of the run (one observation, no causality is established):

| Quantity | Value |
|---|---:|
| Total time of the run | 4655.1 ms |
| Processor time | 1937.5 ms |
| Peak of the working set of the process | 72 921 088 bytes |
| Time of the training of arm A | 316.72 ms |
| Time of the training of arm B | 233.37 ms |
| Allocated bytes and retained heap | not measured |

The difference of the time of the arms (83 ms) is not explained by a cause: there is one run, there was no warm-up, the first arm carries the cost of the first compilation of the execution code. This is an observation and not an established cause.

The layers of the model: 16 arrays of numbers in all, 4 trainable, 12 frozen, 1 transformer block. The levels Unit/Flow are **not applicable**: the experiment calls the narrow copy of the training step directly.

## 5. The gains and the deteriorations

**A gain in the reliability of the measurement.** The main useful thing that the experiment gave is an exactly measured fact about the mechanism: a permutation of the signs of the training vector with an unchanged density does not change a single number in the whole chain "vector → multiplier → gradient → weights → moments → generator → answer". Earlier this was a statement from a reading of the code; now it is an observation with fingerprints.

**A gain in the training signal (tiny, honestly).** Both arms really learned: the largest shift of a weight is 1.0132790e-05, all 4 trainable arrays shifted, the step counter of the optimizer 400 → 401. The margin relative to the reference became positive on both training pairs. The advantage of the right sign grew on T1 (+0.000747), T2 (+0.001234) and E2 (+0.001135).

**The deteriorations next to it.** On E1 the advantage of the right sign got worse by 0.001102. The share of right answers of the panel did not grow: 2 of 4 before and 2 of 4 after, in both arms. The share of "the preferred one is more probable than the rejected one" remained 0.50.

**There is no gain between the arms and there could not be one.** The arms matched bit for bit in all the measured quantities. To compare A and B by the quality is meaningless: this is one and the same state obtained twice.

## 6. The divergences of the passport and the actual implementation

Everything listed is recorded, but the product code was not edited. Each divergence is identical in both arms, therefore the single factor is preserved.

1. **The weight decay and the clipping of the norm.** The passport names a weight decay of 0 and a clipping of the gradient norm of 1. The native preference trainer rigidly sets `DpoTrainer.DefaultWeightDecay = 0,01` and does not clip the norm at all. The narrow copy of the step preserves exactly the native behaviour and not the one of the passport.
2. **The step counter: 401 and not 402.** The passport assigns "one StepVector batch 2 per arm: 2 updates / 4 presentations of pairs; no more than 16 training forward passes, no more than 8 backward ones". This is exactly **one** update per arm and two for both, therefore the step counter of the optimizer goes 400 → 401 in each arm. The wording "400 → 402 with 2 updates per arm" from the accompanying work order to the executor contradicts the budget of the passport: two updates per arm would have given 8 presentations of pairs and 32 training forward passes, that is, twice as much as the named limit. It is executed by the passport, the dose was not raised; the divergence of the work order and the passport is recorded here and in `metrics.json` (`card_versus_implementation.budget_note`).
3. **A copy of the step instead of the product trainer.** The path being checked lives in closed (private) methods of the product, which cannot be called from outside. Therefore **both** arms go through one narrow experimental copy of the step and not through the product `DpoTrainer`. The formulas of the copy are compared with the product public scoring (control 3, the divergence 0).
4. **What the copy does not do.** It does not publish a checkpoint by the means of the product trainer (the experiment saves the weights itself), does not roll back a step at an error of the publication, does not use the memory of the answers of the reference. This has nothing to do with the factor being checked.
5. **The only known irremovable difference of the arms that is not the factor.** The name of the run of the lease of the admission: `P0601-ARM-A` against `P0601-ARM-B`. This is a record in the journal of the admission; it takes part in no numerical computation. The salt of the checking journal and the fingerprint of the content of the lease are identical in the arms.

## 7. The limit of the conclusion and the candidate of a change

**What the measurement proves.** On the native path of preference training `DpoVectorBatch.TeachingVector` → `DpoTrainer.VectorSignal` → AdamW the values of the training vector influence the training **only through the number of filled cells**. Two vectors of identical density and mirrored signs gave a bitwise identical multiplier, gradient, weights, moments, state of the generator and reading.

**What the measurement did not check.**

- Exactly one path of reading the vector is checked (`StepVector` → `VectorSignal`); other possible readers of the vector in the product were not checked.
- Two vectors of length 2 with a density of 2 of 2 are checked. Other lengths, other densities and other sizes of the cells were not checked.
- One update per arm is an extremely short training. The stability and the behaviour over a larger number of updates are not established; there were no repetitions with other seeds.
- A generalisation to other subject domains, other models and other lengths of answers was not checked.
- The match of the arms speaks of an insensitivity to the signs but does **not** prove that the signal of the vector is useless, and does **not** prove that the optimizer is broken.
- The arms go through a narrow copy of the step and not through the product `DpoTrainer`; the formulas are compared with the product public scoring, but this is not a run of the product trainer itself.

**The exact source method.** `C:/Projects/llm_mvp_core/11.DPO/DpoTrainer.cs::VectorSignal`, lines 1240–1247.

**The proposed candidate of a change for a decision of Luba (the main code does not change automatically).** The present formula reduces the whole vector to one number, "how many cells are not empty", therefore the vector can carry neither the direction nor the strength of a lesson. The smallest honest change is to replace the count of filled cells with a quantity that reads the numbers themselves, for example the norm of the vector with the same limiter of the range:

```csharp
// now: only the density is read
var activeSlots = vector.Count(value => MathF.Abs(value) > 1e-6f);
return Math.Clamp(1f + (activeSlots / 60f), 1f, 2f);

// the candidate: the size of the numbers is read, the range and the limiter are kept
var magnitude = MathF.Sqrt(vector.Sum(value => value * value));
return Math.Clamp(1f + (magnitude / 60f), 1f, 2f);
```

This candidate makes the multiplier sensitive to the **size** of the cells but still **not** to a permutation of the signs: the norm of `[-1, +1]` and `[+1, -1]` is identical. If it is required that the signs mean anything at all, one scalar is not enough: the vector must enter the training not as a multiplier of the strength but as a separate input of a trainable unit of a permitted level (`ILogicalUnit`), and this is already a separate architectural decision and not an edit of one line. The present experiment neither takes nor checks such a decision.

A transfer into the main code was not performed and requires a separate decision of Luba.

## 8. The final fields

```text
execution_status:                          COMPLETED (TERMINAL_OK, exit 0)
learning_validity:                         VALID_FOR_NAMED_UNIT
hypothesis_status:                         SUPPORTED_FOR_NAMED_METRIC
hypothesis_status_from_preregistered_rule: SUPPORTED_FOR_NAMED_METRIC
real_training_performed:                   true
updates of the weights:                    2 (1 per arm)
step counter of the optimizer:             400 -> 401 in each arm
largest shift of a weight:                 1.0132790e-05 in both arms
control 1 / 2 / 3:                         passed / passed / passed
arms matched in all oracle quantities:     yes, divergences 0
independent review:                        not performed
```

The final mark was not lowered: the difference of the arms equals an **exact zero** (a bitwise match of the fingerprints) and not "a size below the resolution", therefore the conclusion about the insensitivity to the signs is defended without a reservation about noise. The preregistered rule of the verdict is written in `metrics.json` (the field `preregistered_decision_rule`) and matches the final mark.
