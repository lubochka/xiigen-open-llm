# The experiment "the window of the monitor of convergence 1 against 5 with a limit of 5 steps" (the passport P78-PRIMARY-01, the subcase P78.1): the window decided when the training will stop

The domain (the subject matter of the training): C#, the sign of the result of an integer difference.
The executor: Claude Opus 5 (the exact identifier of the model `claude-opus-5`), a sub-agent-executor of the parent session-architect; the mode of reasoning was not passed by the platform into the metadata of the run: "not disclosed by the platform".
The checker: **was not performed** (no independent checker was involved in this run).

execution_status: **COMPLETED**.
learning_validity: **VALID_FOR_NAMED_UNIT**. The trainable unit is a real `LogicalDpoTrainingUnit` (a preference training at the level `ILogicalUnit<LogicalDpoTrainingRequest, LogicalDpoTrainingResult>`); the raw "before" and "after" are `A/before.json`, `A/after.json`, `B/before.json`, `B/after.json`; the real updates of the optimiser are 3 in arm A and 5 in arm B, the step is read back from the disk from `A/optimizer-after.bin` and `B/optimizer-after.bin`. This is **not** 0 → 0: the initial state is qualified (lesson T1 is already right before the intervention and is retained after it), the weights of the trainable adapters shifted in both arms, the loss decreased monotonically. I see the limit honestly: not one of the four answers changed, therefore the experiment does not prove an acquisition of a new rule.
hypothesis_status: **SUPPORTED_FOR_NAMED_METRIC** for the indicator "the number of training steps actually paid for and the reason of the exit from the loop". Window 1 stopped the training at step 3 of 5, window 5 reached the limit 5. A saving of 2 steps of 5 (40 %) is measured. For the indicator "accuracy of the answers" the hypothesis remains **OPEN**: the accuracy did not change in either arm.

The sources: the passport `docs/plans/replanning-possible-diffs/experimets/cards/P78-loss-plateau.md` (lines 4–25); the raw evidence is the whole directory `experiments-v2/RP01-MICRO/P7801/results/attempt-0001/`; the command of the entrance is `pwsh -NoProfile -File "C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P7801/Run-Experiment.ps1"`. The head of the repository at the moment of the run is `0b799cdc19b268c6dbd5193d80ca7131aa9d4b78` (`head.txt`); the snapshot of the design of the passport is `6e58d068db4de36b82afff49fd8a8f98eba8eb9c`. The completed updates (8) are counted separately from the errors of saving (there were no errors of saving); the quantities that were not measured are named "not measured", there are no arms that were not performed.

## What was changed

**The only factor is the size of the window of the monitor of convergence of the preference training.** Arm A: window 1. Arm B: window 5. The limit of steps 5, the threshold 0.002, the material, the schedule, the admission rights, the seed of the generation, the vocabulary and the initial state match.

The product code **was neither copied nor edited by a single line**. The factor is a value of a setting and not an edit of the code, therefore arm A is the regular code with window 1, and arm B the same regular code with window 5. The value comes through the metadata by the key `dpo.convergence_window_steps` and is read by the **real** product reader `18.CapabilityTraining/DefaultLogicalCapabilityTrainer.cs::ReadDpoConvergenceWindowSteps` (line 3305); the limit of steps by its neighbour `ReadDpoMaxStepCount` (line 3296). The inventory of the product members actually called is `native-members.json`.

Where a lesson writes the skill and who reads it:

1. It is written by: `11.DPO/DpoTrainer.cs::StepVector` updates only the low-rank adapters of the request and the value (896 trainable numbers of 79 936 in all).
2. The stop is decided by: `11.DPO/DpoConvergenceMonitor.cs::ShouldStop` (lines 23–39) through the thin wrapper `DefaultLogicalCapabilityTrainer.ConvergenceMonitor` (lines 259–274).
3. The learned state is read by: the own `09.Inference/TextGenerator.cs::GenerateDetailed` and a separate conditional forward pass of the model.

**The construction of the monitor read by me in the code (confirmed by my own reading, not on trust).** The size of the window inside `ShouldStop` is used **only** for the increment of the open counter `StepsTaken` (line 25). The decision itself is taken by a comparison with the previous **call** and not with the previous window: if the difference of the moduli is less than the threshold, the counter of stable windows grows, otherwise it is reset to zero; the stop comes at two stable ones in a row (lines 32–38). The first call always returns "do not stop", because the previous loss is not recorded yet (lines 26–30). The calling code `18.CapabilityTraining/LlmIngredientLogicalUnits.cs`, line 1499, accesses the monitor not at every step but only at the steps that are multiples of the window: `if (step % windowSteps == 0 && monitor.ShouldStop(lastMetrics.Loss)) break;`.

From here comes a consequence, and it was confirmed by the measurement: with a window of 5 and a limit of 5 the monitor physically gets exactly one call, at the last step, and the first call never stops. Therefore arm B cannot end by a plateau at any values of the loss.

## What it was checked on

The lessons (the preference pairs) are taken exactly from the bytes of the donor `_shared-learned-starts/h64-rms-row/v1/data.source.jsonl`, the match with the passport is checked in the run:

- lesson 1 (T1): the request `C# result sign: 9-4 =`, the chosen `+`, the rejected `-`;
- lesson 2 (T2): the request `C# result sign: 4-9 =`, the chosen `-`, the rejected `+`.

The examination: examination 1 (E1) `C# result sign: 8-3 =` → `+`; examination 2 (E2) `C# result sign: 3-8 =` → `-`. The lessons T1 and T2 were checked separately as a retention and not as a held-out part. The reference is the literal sign of an ordinary integer difference, it is computed before the access to the model and was not passed into the generation (`gold.json`).

The initial state is the common trained snapshot `h64-rms-row/v1`. The fingerprint of the weights matched the one assigned by the passport: `8721dd57b11fa61b11acf37c337611129891a1d3096ae0392a89455d6d58fdec`; all seven inputs of the donor matched the ones declared in `bundle.json` (`inputs.json`). **The step of the optimiser is actually read from the disk: 400** (and the step of the state of the random number generator is 400 too); this is a step of the training with a teacher of the donor and not a step of the preference training. The fingerprints of the topology and of the setting of the adapters, with which the state of the generator is signed, are compared with the disk and matched.

The mode of the restoration is the mode of the preference training by the weights assigned by the passport: the weights and the state of the generator are restored, the moments of the optimiser of the training with a teacher **were not imported** (`sft_moments_imported: false`), the optimiser of the preference training starts from zero. This is exactly that mode named by the passport which is mentioned in the card as the "weights-only DPO exception"; it is not transferred to the training with a teacher.

The reference policy is a separate unchangeable copy of the original snapshot; its fingerprint did not change in either arm (`reference_unchanged: true`). The frozen base did not change in either arm. The policies of the arms are restored independently, and their initial fingerprints matched the common one (`shared_start_identical: true`); the readings "before" of the two arms matched value for value.

The regular chain of admission is passed entirely: the pairs are bound by `DpoPairTrainingContentAuthority.Bind`, checked by `TrainingDataGovernanceAdmission.Validate`, projected by `DpoPairTrainingContentAuthority.Project`, the permission is given out through the licence boundary of a lawful teacher (the origin `DeterministicNoExternalTeacher`, 0 calls of an external teacher), then the right of modelling `IssueAdmissionCapabilities` is taken. The prepared execution is the regular typed `LogicalDpoTrainingUnit.PrepareExecution` in the exact kind of the material (`segmented-byte-BPE-v2`), 2 inputs of the optimiser, that is, batch 2. **A new experimental permission is created by this host of the experiment; passes of former experiments were not reused.**

The reading of the result: the own `GenerateDetailed`, a maximum of new tokens 1, the temperature 0, the selection by the number of candidates 0, by the share 1, the seed 20261031 in all readings. **That the marker of the end of the answer is checked to be absent is ensured so:** the property of the marker of the byte-by-byte vocabulary would return the last number of the vocabulary, that is, the byte 255, therefore it is not read at all: an explicit `null` is passed into the generator. The reason of the stop in all 16 generations is `LENGTH_LIMIT` (the exhaustion of the one token allowed), not a single stop by a marker. Next to each answer the logarithms of the probabilities of the plus sign and the minus sign are recorded, obtained by a **separate** conditional forward pass on the same request (not from the generation).

### The budget: the assigned against the actual

| Quantity | Assigned | Actual |
|---|---:|---:|
| Steps of the training, arm A | not more than 5 | **3** |
| Steps of the training, arm B | not more than 5 | **5** |
| Updates in total | not more than 10 | **8** |
| Presentations of pairs in total | not more than 20 | **16** (8 steps × 2 pairs) |
| Forward passes of the training | 80 | **not measured** |
| Backward passes of the training | 40 | **not measured** |
| Generations of 1 token | exactly 16 | **16** |
| Scoring conditional passes | exactly 16 | **16** |
| Calls of an external teacher | 0 | **0** |
| Build | not more than 600 s | 49.6 s (a failed one) + 15.3 s (a successful one) |
| Run | not more than 1200 s | **5.88 s** |
| The whole entrance | not more than 1800 s | **22.94 s** |

The forward and backward passes inside the trainable unit **are not measured by a separate counter**: the unit does not accept a measurer of calls, and I did not change the product code. The assigned limit was controlled by the number of steps and updates, and both turned out to be below the assigned one. No superfluous operations beyond the budget were performed: the only additional work is a repeated preparatory build after a compilation error, before the first start of the executable file and without a second claim.

## What came out

### Decision 1. The reason of the exit from the loop, separately and explicitly

| Arm | Window | Limit | Reason of the exit | What this means |
|---|---:|---:|---|---|
| A | 1 | 5 | **A_PLATEAU_IS_DETECTED** | the monitor returned "stop" at step 3, the loop was interrupted early |
| B | 5 | 5 | **THE_LIMIT_OF_STEPS** | the monitor did not return "stop" even once, the loop ended by the exhaustion of 5 steps |

Arm B came out **by the limit**, and the report says "the limit" and not "it converged".

### Decision 2. Three different numbers of steps, separately, without mixing

| Arm | 1) Actual steps of the training | 2) Actual calls of the monitor | 3) The open counter `StepsTaken` of the monitor at the exit |
|---|---:|---:|---:|
| A | **3** | **3** | **3** |
| B | **5** | **1** | **5** |

There is a divergence, and it is an essential one: in arm B the monitor was called **one** time, and its open counter shows **5**. The match of the counter with the number of steps is here an arithmetical accident (window 5 × 1 call = 5) and not a sign that the counter counts the steps. At another combination (for example, window 2 and 5 steps) the counter would show 4 with 5 steps performed. The open counter of the monitor must not be passed off as the number of steps performed.

The number of steps is checked by two independent ways and matched: the regular observer of a step inside the run gave 3 and 5 (`observed_step_loop_entries`), the number of steps returned by the unit gave 3 and 5, and the number of receipts of a step on the disk gave 3 and 5.

### Decision 4. The actual sequence of losses (the illustrative one from the passport was NOT substituted)

| Step | Arm A (window 1) | Arm B (window 5) |
|---:|---:|---:|
| 1 | 0,75090945 | 0,75090945 |
| 2 | 0,75068295 | 0,75068295 |
| 3 | 0,75045640 | 0,75045640 |
| 4 | — (came out by the plateau) | 0.75022990 |
| 5 | — | 0,75000346 |

The first three values match **bit for bit**: this is a direct confirmation that the material, the schedule and the initial state are the same and only the window differs. The illustrative sequence of the passport `[0,6931; 0,6929; 0,6927; 0,6926; 0,6925]` was not substituted into the run (`illustrative_sequence_substituted: false`): the actual values are about 0.751 and not 0.693. The prediction of the passport "a stop at the third step for A" was actually confirmed, but it was confirmed by the real loss of the training and not by its numbers.

The actual calls of the monitor:

- Arm A: step 1 → "do not stop" (the first call, there is no previous loss yet); step 2 → "do not stop" (one stable window); step 3 → **"stop"** (two stable windows in a row).
- Arm B: step 5 → "do not stop" (the first and only call).

How the reason of the exit and the open counter are obtained: the same product class `DPO.DpoConvergenceMonitor` is executed again on the **actual** losses of the run at the same points of the call (the steps that are multiples of the window). No separate counter was connected to the instance of the monitor inside the run itself, because the unit does not give it out; this is named directly and recorded in `A/convergence.json` and `B/convergence.json` by the field `monitor_determination`. The consistency is checked: the early exit of arm A is confirmed both by the number of steps (3 < 5) and by the verdict of the repeated execution.

### Decision 5. The shift of the weights, separately from the rightness of the answers

| Indicator, unit and scope | A before | A after | B before | B after | Change and meaning |
|---|---:|---:|---:|---:|---|
| Right answers of 4 (the panel) | 2 | **2** | 2 | **2** | did not change in either arm |
| Retention of lesson T1 (right) | yes | **yes** | yes | **yes** | the skill acquired is retained by both arms |
| Lesson T2 (right) | no | **no** | no | **no** | not acquired by either arm |
| Right examinations of 2 | 1 | **1** | 1 | **1** | the generalisation did not change |
| Trainable numbers changed | 0 | **896 of 896** | 0 | **896 of 896** | the weights shifted in all adapters |
| Total shift of the weights (the norm) | 0 | **8.19·10⁻⁴** | 0 | **1.37·10⁻³** | B shifted the weights ~1.67 times further (exactly 5/3) |
| Step of the optimiser of the preference training | 0 | **3** | 0 | **5** | read back from the disk |
| Loss of the training | 0.75090945 (step 1) | **0.75045640** | 0.75090945 (step 1) | **0.75000346** | decreased by 4.53·10⁻⁴ (A) and 9.06·10⁻⁴ (B) |
| The frozen base did not change | — | **yes** | — | **yes** | only the adapters were trained |
| The reference did not change | — | **yes** | — | **yes** | the freezing of the reference is kept |

**A shift of the weights by itself is not a training.** The decay of the weight 0.01 is now a regular one (the settings of the run actually read: the rate of the training 1·10⁻⁵, 0.9/0.95, the threshold 1·10⁻⁸, the decay of the weight **0.01**), therefore the adapters are drawn towards zero even without a decrease of the loss. Therefore the shift of 896 of 896 numbers is recorded separately, and the rightness of the answers separately, and neither of them is passed off as the other.

### The actual answers and the reference on all four rows, before and after, of the two arms

The readings "before" of the arms A and B matched value for value, therefore the column "before" is common.

| Row | Role | Reference | Answer before | Right before | Answer after A | Right after A | Answer after B | Right after B |
|---|---|:-:|:-:|:-:|:-:|:-:|:-:|:-:|
| T1 `C# result sign: 9-4 =` | lesson-retention | `+` | `+` | yes | `+` | yes | `+` | yes |
| T2 `C# result sign: 4-9 =` | lesson-retention | `-` | `+` | no | `+` | no | `+` | no |
| E1 `C# result sign: 8-3 =` | examination | `+` | `-` | no | `-` | no | `-` | no |
| E2 `C# result sign: 3-8 =` | examination | `-` | `-` | yes | `-` | yes | `-` | yes |

The logarithms of the probabilities of the plus sign and the minus sign on the same request (a separate conditional pass):

| Row | logP(+) before | logP(−) before | logP(+) after A | logP(−) after A | logP(+) after B | logP(−) after B |
|---|---:|---:|---:|---:|---:|---:|
| T1 | −1,3479 | −3,2091 | −1,3421 | −3,2167 | −1,3384 | −3,2217 |
| T2 | −2,2296 | −2,4280 | −2,2451 | −2,4319 | −2,2558 | −2,4345 |
| E1 | −3,0502 | −2,5713 | −3,0702 | −2,5796 | −3,0837 | −2,5852 |
| E2 | −2,9337 | −2,5476 | −2,9534 | −2,5553 | −2,9668 | −2,5605 |

The margin in favour of the reference (the logarithm of the probability of the reference sign minus the logarithm of the probability of the other sign):

| Row | Margin before | Margin after A | Change of A | Margin after B | Change of B |
|---|---:|---:|---:|---:|---:|
| T1 | +1,8612 | +1,8746 | **+0,0134** | +1,8834 | **+0,0221** |
| T2 | −0,1984 | −0,1867 | **+0,0117** | −0,1787 | **+0,0197** |
| E1 | −0,4789 | −0,4906 | **−0,0118** | −0,4985 | **−0,0197** |
| E2 | +0,3862 | +0,3982 | **+0,0120** | +0,4062 | **+0,0200** |

### The cost of a real training transition

A = 3 steps, 357 ms of training, 1.25 s by the wall clock of the arm, 0.86 s of processor time, 81 306 528 bytes allocated.
B = 5 steps, 456 ms of training, 0.78 s by the wall clock of the arm, 0.81 s of processor time, 103 649 128 bytes allocated.
B − A = +2 steps, +99 ms of training, +22 342 600 bytes allocated; by the wall clock and the processor time arm B turned out to be **faster** than A, although it made more steps. The reason of the difference in the wall time is **not established** (the first arm carries the warm-up of the runtime; no separate control was set for this, and the order of the start was not rechecked).

The whole run: 4.01 s by the wall clock of the program, 2.33 s of processor time, 192 044 448 bytes allocated, the peak of the working set 68 382 720 bytes. The time to the first right answer inside the run is **not measured**: the reading was performed only before and after the training.

The layers of the model: 1 in all, 1 trainable. The parameters: 79 936 in all, 896 trainable. The levels: the trainable unit is `ILogicalUnit` (one level), a flow and an orchestrator are **not involved** in this experiment (the window lives inside the unit itself); the actual depth of the execution is one. The composition of the product parts involved, as the unit itself named them: the vocabulary, the model, the applier of low-rank adapters, the trainer of the preference training, its step by vectors, the builder of the training vector.

## The gains and the deteriorations

**The gain in the number of training steps paid for (a success on this axis and in this domain).** Window 1 stopped the training at step 3 instead of 5: a saving of 2 steps of 5, that is, 40 % of the updates and 40 % of the presentations of pairs. The saving is measured and not predicted. The passport directly allowed that no saving would be shown if A too reached 5; this did not happen.

**The gain in the reliability of the observation.** The experiment showed that with a window equal to the limit the monitor gets exactly one call and therefore cannot stop the training on any data. This is a measured property of the acting code and not a supposition.

**The deteriorations next to it, named honestly:**

1. **The saving is bought by a smaller movement of the margins.** On three rows of four arm B advanced the margin in favour of the reference about 1.67 times further than A (T1 +0.0221 against +0.0134; T2 +0.0197 against +0.0117; E2 +0.0200 against +0.0120). That is, the 2 steps saved are not a free saving: together with them the advancement of the margin was not bought either.
2. **Examination E1 deteriorated in both arms, and more strongly in B** (−0.0118 for A, −0.0197 for B). The training moves the model towards the minus sign, which helps T2 and E2 and hinders E1. Not one answer turned over with this.
3. **The "plateau" detected is not a real convergence.** The loss decreased strictly monotonically and almost perfectly evenly: a decrease per step of 2.265·10⁻⁴ at each of the five steps. The threshold 0.002 is about **8.8 times greater** than the actual decrease per step, therefore window 1 declared a plateau at the earliest possible step (the third one; earlier is impossible because of the requirement of two stable windows in a row). The stop happened not because the training stopped improving but because the threshold is coarser than the step of the improvement.
4. **An expectation is not a result:** not one quantity here is obtained by an expectation or a substitution.

## The limit of the conclusion and the candidate of a change

**What the measurement proves.** For this concrete calling code, this material (two pairs), this initial state, the limit 5 and the threshold 0.002: window 1 gives an exit by a plateau at step 3, window 5 gives an exit by the limit at step 5; three different numbers of steps (the steps performed, the calls of the monitor, the open counter of the monitor) diverge and in arm B equal 5, 1 and 5; the real updates of the optimiser are performed and read back from the disk; lesson T1 acquired earlier is retained by both arms.

**What the measurement does NOT prove and what it did not measure:**

- It does not prove an acquisition of the rule of the sign: not one of the four answers changed, lesson T2 is not acquired, the generalisation did not improve. A growth of the accuracy was not required by the passport, but it is not obtained either.
- It does not prove that window 1 is better or worse in general: on this material it saved 2 steps and at the same time did not buy an advancement of the margin. The larger budget of arm B by itself does not mean a better efficiency of the algorithm, and the smaller budget of arm A by itself does not mean a better algorithm.
- It does not prove that a plateau exists: over five steps the loss decreased monotonically without signs of reaching a shelf.
- It does not measure the forward and backward passes of the training by a separate counter, the time to the first right answer inside the run, the behaviour at other thresholds, other windows (2, 3, 4), a larger number of steps, another material or another subject matter.
- It does not establish the reason of the difference of the wall time between the arms: the warm-up of the runtime and the order of the start were not checked by a separate control, therefore "noise" or "warm-up" are not declared a proved reason.
- The final weights and the states of the optimiser of the arms differ as expected (3 steps against 5), the common start matches; this is not transferred to the absence of a plateau under other conditions.

**The exact source method and the proposed edit are for a decision of Luba; the main code does not change automatically.**

The source method: `C:/Projects/llm_mvp_core/11.DPO/DpoConvergenceMonitor.cs::ShouldStop` (lines 23–39).

The observed shortcoming, in human words: the name of the parameter promises a "window of steps", but inside the decision the window does not take part: two successive **calls** are compared, and the window only inflates the open counter `StepsTaken`. Because of this (a) with a window greater than 1 the open counter shows not the number of steps performed but the product of the window and the number of calls, and the one who reads its report may overstate the volume of the training; (b) with a window equal to the limit of steps the monitor gets one call and cannot stop the training on any data, that is, the setting of the window quietly switches off the very check of convergence.

The proposed candidate of an edit (a minimal one, for a decision of the owner):

1. To rename the open counter so that it is not read as the number of steps performed, or to give out the number of actual calls next to it, so that the reports do not overstate the volume of the training.
2. To add into the calling code `18.CapabilityTraining/LlmIngredientLogicalUnits.cs` (line 1499) a record of the reason of the exit from the loop: "a plateau" against "the limit of steps". Now by the returned number of steps these two cases cannot be distinguished when there turned out to be exactly as many steps as the limit.
3. As a separate decision: to check that the window is strictly less than the limit of steps, or to admit explicitly that a window equal to the limit switches off the check of convergence.

These three items are a candidate for a decision of Luba and not an edit performed. No new starts were made for the sake of composing the report. This work order does not allow me to record the candidate into the common register `required-changes.md` (the allowed area of writing is only the directory `P7801`), therefore it is left to the parent-architect.

## The files created

The host of the experiment: `experiments-v2/RP01-MICRO/P7801/Experiment.csproj`, `Program.cs`, `src/NativeAccess.cs`, `src/byte-identity-tokenizer.json` (a byte-for-byte copy of the checked loadable vocabulary of a neighbouring experiment, the bytes were not changed), `Run-Experiment.ps1`.

The raw evidence in `results/attempt-0001/`: `entry.claim`, `runtime.claim`, `head.txt`, `inputs.json`, `source-manifest.json`, `model.json`, `gold.json`, `S0-state.json`, `native-members.json`, `arms.json`, `comparison.json`, `metrics.json`, `status.json`, `exit.json`, `entry-receipt.json`, `runtime-process.json`, the receipts and journals of the two builds, the journals of the run, and for each arm (`A/`, `B/`): `start-state.json`, `before.json`, `pairs.json`, `prepared-execution.json`, `unit-outcome.json`, `step-metrics.json`, `convergence.json`, `optimizer-after.json`, `optimizer-after.bin`, `rng-after.json`, `state-after.json`, `after.json`, `policy-after.weights.bin` and the directory `checkpoints/` with the receipts and the snapshots of the policy at each step.
