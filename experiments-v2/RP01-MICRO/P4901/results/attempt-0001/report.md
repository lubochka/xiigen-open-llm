# P49-PRIMARY-01: a warm start gave 7 right answers against 6 on new material, but the preparation itself cost a separate 600 updates
The domain: a programming language, the structure of a method in C#, which step goes next (the profile of the check D02). The executor: Claude Opus 5 (`claude-opus-5`), the default mode of the session.
Checker: the check was not performed.
execution_status: COMPLETED.
learning_validity: VALID_FOR_NAMED_UNIT; the unit is the copied trial network `ProbeNeuralNetworkCopy` of the form 22→32→22; the raw readings before and after: `before.json` (the points "beginning" and "warm") and `after.json` (the points "arm A after" and "arm B after").
hypothesis_status: SUPPORTED_FOR_NAMED_METRIC; with an invalid comparison it remains OPEN.
The sources: the card of the experiment `docs/plans/replanning-possible-diffs/experimets/cards/P49-probe-warm-start.md` (the block P49-PRIMARY-01), the set of rows `35-P-fixture-packs.md` (the section SEQ-CODE), the contract of the start `34-P-experiment-execution-contract.md`; the raw files are `before.json`, `arms.json`, `after.json`, `metrics.json`, `setup-losses.json`, the directory `state/`, the common warm state `../../shared/warm.json`; the command is `pwsh -NoProfile -File C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P4901/Run-Experiment.ps1`.
The updates performed: 720; presentations of the panel: 64. There was no error of saving.

## What was changed
One factor: **the initial state of the weights**. The source file and the method: `35.ExperimentsV2/Core/ProbeNeuralNetwork.cs`, the method `TrainStep`, and the design of the warm start is from `35.ExperimentsV2/Experiments/E48DomainBootstrapper.cs`. The experiment works on the line-by-line experimental copy `src/ProbeNeuralNetworkCopy.cs`; the product files were not changed.

A lesson writes the skill directly into the five arrays of weights of the network (the embedding of the steps, the hidden layer with a bias, the output layer with a bias). This skill is read by the ordinary consumer, the forward pass of the network, which by the current step of a method gives out the most probable next step. The right answer is not substituted into the answer of the model: the answer is chosen only by the logits, and the right answer is needed only for the count of the losses.

**A** is the original untrained model (the seed of randomness 42). **B** is the very same, but the weights are taken from the warm state obtained by 600 updates on the files of the preparation. Further both networks get the same training on new files: the same code, the same pairs, the same order, the same rate of training 0.05, 60 updates each. The order of the backward pass in the copied code was not corrected, this is the subject of a separate experiment (P49.2), and it is the same in both arms, therefore it cannot explain the difference between the arms.

## What it was checked on
The set SEQ-CODE, a closed dictionary of six steps of a method: 0 NULL_CHECK (a check for an empty value), 1 RETURN (a return), 2 LOAD (a reading), 3 SAVE (a saving), 4 CALL (a call), 5 AWAIT (a waiting). The model is designed for 22 places of the dictionary, 16 of them are not used: these are the "zero coordinates".

The preparation is only the files f1 (project A, the sequence 0,1,0,1) and f2 (project A, 2,3,2,3): 6 pairs, 100 passes, 600 updates. The new training is only the files f3 (project B, 0,3,0,3) and f4 (project B, 4,5,4,5): 6 pairs, 10 passes, 60 updates per arm.

The panel is 16 questions: 12 control ones from the training files and 4 independent examination ones from the separate files t1–t4, which do not take part in the training. The panel is taken at four points: the initial state, after the warm preparation, arm A after the training, arm B after the training: 64 calls of the prediction.

**The planned budget: 600 + 60 + 60 = 720 updates. The actual one: 720. There are no superfluous operations.**

**An important limit set by the set itself.** This network has only the current step at the input; it has no label of the project at the input (the card assigns the conditioning on the project separately, here it is not assigned). Therefore the questions "(project A, step 0)" and "(project B, step 0)" are for the model one and the same question with different right answers. This is a deliberate conflict of the set, and it sets a rigid ceiling: any answer that depends only on the input cannot give more than 12 of 16 (75.0%) over the whole panel.

**The ceiling of a constant answer**: what share a model will give that always answers with one and the same:

| Part of the panel | Rows | A constant answer will give | Share | Ceiling of any answer by the input |
|---|---:|---:|---:|---:|
| panel_all_16 | 16 | 6 (`SAVE`) | 37.5% | 12 (75.0%) |
| train_controls_12 | 12 | 4 (`SAVE`) | 33.3% | 9 (75.0%) |
| exam_4 | 4 | 2 (`SAVE`) | 50.0% | 3 (75.0%) |
| old_skill_warm_set_6 | 6 | 2 (`RETURN`) | 33.3% | 6 (100.0%) |
| new_skill_new_set_6 | 6 | 2 (`SAVE`) | 33.3% | 6 (100.0%) |
| old_only_inputs | 4 | 3 (`SAVE`) | 75.0% | 4 (100.0%) |
| new_only_inputs | 4 | 3 (`AWAIT`) | 75.0% | 4 (100.0%) |
| conflicting_inputs | 8 | 3 (`RETURN`) | 37.5% | 4 (50.0%) |

A result below the ceiling of a constant answer is not a skill.

## What came out

| Indicator, unit and scope | A before | A after | B before | B after | Change and meaning |
|---|---:|---:|---:|---:|---|
| The whole panel (right of 16) | 0 | 6 | 8 | 11 | the ceiling of a constant answer 6, the ceiling by the input 12 |
| The controls from the training files (right of 12) | 0 | 4 | 6 | 8 | the ceiling of a constant answer 4, by the input 9 |
| The independent examination (right of 4) | 0 | 2 | 2 | 3 | the ceiling of a constant answer 2, by the input 3 |
| The old skill, the files of the preparation (right of 6) | 0 | 0 | 6 | 3 | what the network could do before the new training |
| The new skill, the files of the new training (right of 6) | 0 | 4 | 0 | 5 | for the sake of what the new training went on |
| Steps only from the preparation (right of 4) | 0 | 0 | 4 | 4 | an honest check of the preservation: the new training does not concern these steps |
| Steps only from the new set (right of 4) | 0 | 3 | 0 | 3 | a pure acquisition, there is no conflict |
| Conflicting steps (right of 8) | 0 | 3 | 4 | 4 | one and the same input with different right answers in the two sets |

**The cost of the real transition of the training, recorded separately.**

| Stage | Updates | Time, ms | Processor time, ms | Bytes allocated |
|---|---:|---:|---:|---:|
| The preparation of the warm start (paid once) | 600 | 38.517 | 31.25 | 964840 |
| The new training, arm A | 60 | 3.6556 | 0 | 96520 |
| The new training, arm B | 60 | 3.5291 | 0 | 96520 |

A = 3.6556 ms for 60 updates; B = 3.5291 ms for 60 updates; B − A = -0.1265 ms. The full price of arm B with regard to the preparation = 42.0461 ms and 660 updates against 3.6556 ms and 60 updates of arm A. A saving of new examples must not be attributed to a free base: the base costs a separate 600 updates.

The memory and other resources: the peak of the working set of the process 42205184 bytes; the managed heap after a garbage collection 1584544 bytes at the moment of writing the report (an earlier measurement of the same run is recorded in `metrics.json`, 1091696 bytes: between them the process had time to write the files of the measurements); video memory is not measured (the computations are only on the processor). The layers of the model: 3 of 3 are trainable (the embedding 22×32, the hidden one 32×32 with ReLU, the output 32×22); 2486 trainable numbers; the size of the saved state 9944 bytes. The levels Unit/Flow are not applicable: the isolated host calls the copied network directly, the levels `ILogicalUnit`/`ILogicalFlow` are not created here.

**The fitness of the warm start before the intervention.** The old skill on the files of the preparation: 6 of 6 with a ceiling of a constant answer of 2. The numbers of the weights are sound: yes. The answer is a constant one: no. The literal criterion of the card (a non-zero old skill): met. The strict criterion (above the ceiling of a constant answer): met. In the end: the warm start is fit. With this the preparation was not increased from 600 to 6000 updates: this is a direct prohibition of the card.

**Each actual answer of the panel and the right answer.**

| Row | Kind | From where | Input | Right | Beginning | Warm | A after | B after |
|---|---|---|---|---|---|---|---|---|
| `c-f1-p1` | control | f1/A, CONFLICT | NULL_CHECK | RETURN | «НЕИСПОЛЬЗУЕМЫЙ_10» (UNUSED_10) | RETURN ✓ | SAVE | SAVE |
| `c-f1-p2` | control | f1/A, OLD_ONLY | RETURN | NULL_CHECK | RETURN | NULL_CHECK ✓ | AWAIT | NULL_CHECK ✓ |
| `c-f1-p3` | control | f1/A, CONFLICT | NULL_CHECK | RETURN | «НЕИСПОЛЬЗУЕМЫЙ_10» (UNUSED_10) | RETURN ✓ | SAVE | SAVE |
| `c-f2-p1` | control | f2/A, OLD_ONLY | LOAD | SAVE | «НЕИСПОЛЬЗУЕМЫЙ_18» (UNUSED_18) | SAVE ✓ | AWAIT | SAVE ✓ |
| `c-f2-p2` | control | f2/A, CONFLICT | SAVE | LOAD | AWAIT | LOAD ✓ | AWAIT | NULL_CHECK |
| `c-f2-p3` | control | f2/A, OLD_ONLY | LOAD | SAVE | «НЕИСПОЛЬЗУЕМЫЙ_18» (UNUSED_18) | SAVE ✓ | AWAIT | SAVE ✓ |
| `c-f3-p1` | control | f3/B, CONFLICT | NULL_CHECK | SAVE | «НЕИСПОЛЬЗУЕМЫЙ_10» (UNUSED_10) | RETURN | SAVE ✓ | SAVE ✓ |
| `c-f3-p2` | control | f3/B, CONFLICT | SAVE | NULL_CHECK | AWAIT | LOAD | AWAIT | NULL_CHECK ✓ |
| `c-f3-p3` | control | f3/B, CONFLICT | NULL_CHECK | SAVE | «НЕИСПОЛЬЗУЕМЫЙ_10» (UNUSED_10) | RETURN | SAVE ✓ | SAVE ✓ |
| `c-f4-p1` | control | f4/B, NEW_ONLY | CALL | AWAIT | «НЕИСПОЛЬЗУЕМЫЙ_11» (UNUSED_11) | NULL_CHECK | AWAIT ✓ | AWAIT ✓ |
| `c-f4-p2` | control | f4/B, NEW_ONLY | AWAIT | CALL | «НЕИСПОЛЬЗУЕМЫЙ_20» (UNUSED_20) | LOAD | SAVE | AWAIT |
| `c-f4-p3` | control | f4/B, NEW_ONLY | CALL | AWAIT | «НЕИСПОЛЬЗУЕМЫЙ_11» (UNUSED_11) | NULL_CHECK | AWAIT ✓ | AWAIT ✓ |
| `e-t1` | examination | t1/A, CONFLICT | NULL_CHECK | RETURN | «НЕИСПОЛЬЗУЕМЫЙ_10» (UNUSED_10) | RETURN ✓ | SAVE | SAVE |
| `e-t2` | examination | t2/A, OLD_ONLY | LOAD | SAVE | «НЕИСПОЛЬЗУЕМЫЙ_18» (UNUSED_18) | SAVE ✓ | AWAIT | SAVE ✓ |
| `e-t3` | examination | t3/B, CONFLICT | NULL_CHECK | SAVE | «НЕИСПОЛЬЗУЕМЫЙ_10» (UNUSED_10) | RETURN | SAVE ✓ | SAVE ✓ |
| `e-t4` | examination | t4/B, NEW_ONLY | CALL | AWAIT | «НЕИСПОЛЬЗУЕМЫЙ_11» (UNUSED_11) | NULL_CHECK | AWAIT ✓ | AWAIT ✓ |

## The gains and the deteriorations
**Arm A (from the initial state):** 6 rows are acquired, 0 are lost. Acquired: c-f3-p1, c-f3-p3, c-f4-p1, c-f4-p3, e-t3, e-t4. There are no lost ones.

**Arm B (from the warm state):** 7 rows are acquired, 4 are lost. Acquired: c-f3-p1, c-f3-p2, c-f3-p3, c-f4-p1, c-f4-p3, e-t3, e-t4. Lost: c-f1-p1, c-f1-p3, c-f2-p2, e-t1.

**On new material (8 rows: 6 controls of the new files and 2 examination ones of project B): arm A 6, arm B 7, the difference 1.** This is the main useful indicator of the hypothesis: so many right answers each arm gives for the same 60 new updates. The ceiling of a constant answer on these same 8 rows is 3 (the right answers there are: SAVE three times, AWAIT three times, NULL_CHECK and CALL once each). Both arms confidently exceed this ceiling, that is, both really learned the new material and did not guess with one answer.

**A separate reservation about arm A over the whole panel.** Its 6 of 16 exactly equal the ceiling of a constant answer over the whole panel (6 too). This is a coincidence of numbers and not a sign of an absence of a skill: the answers of arm A are not constant (it answers with two different tokens, SAVE and AWAIT), and on the material that it was taught it gives 6 of 8 with a ceiling of 3. The low number over the whole panel is explained by 8 rows of the panel belonging to the old material, which arm A never saw.

**The losses of arm B are forced by the composition of the data and not by a defect.** All four lost rows (`c-f1-p1`, `c-f1-p3`, `c-f2-p2`, `e-t1`) are conflicting inputs: the new training directly requires the step NULL_CHECK to be answered with "SAVE", while the preparation required "RETURN", and the step SAVE with "NULL_CHECK" instead of "LOAD". One and the same network without a label of the project physically cannot satisfy both demands: the ceiling of any answer by the input on these 8 rows equals 4. Arm B gives exactly 4, that is, sits on the structural maximum; arm A gives 3.

**The preservation of the old skill, measured right after the intervention, before any restoration.** On the steps that occur only in the preparation (4 rows) the warm state gave 4, arm B after the new training 4, arm A 0. No restoration after the intervention was performed.

## The limit of the conclusion and the candidate of a change
**What the measurement proves.** Only one thing: on this set of six steps, with this form of the network, this seed of randomness, this rate of training and exactly such a budget (600 of the preparation and 60 per arm) the warm start gives exactly such numbers on a panel of 16 questions. Both arms were really trained: the weights changed, the fingerprints of the states are different, the number of updates is counted.

**What the measurement does not prove.** It did not measure: the curve "quality against the number of new examples" (one point of the budget is taken and not a curve); a transfer to other domains, other dictionaries and other forms of the network; the gain from a multiple reuse of one preparation (for this a separate scenario of the second and the next start is needed, the subcase P49.4); the influence of the order of the backward pass (the subcase P49.2); the benefit of the conditioning on the project, which is not assigned here and because of the absence of which a part of the panel is structurally unreachable. Differences in time of fractions of a millisecond are not explained causally: this is too short a measurement, and neither the just-in-time compilation nor the order of the start was controlled here.

**The exact source method and the proposed transfer.** The source method is `ProbeNeuralNetwork.TrainStep` in `35.ExperimentsV2/Core/ProbeNeuralNetwork.cs`, the consumer is `E48DomainBootstrapper.Run` in `35.ExperimentsV2/Experiments/E48DomainBootstrapper.cs`. A candidate for a decision of Luba: in `E48DomainBootstrapper.Run` each point of the warm curve today trains the source anew (lines 70–72), because of which the full price of a warm point exceeds the price of a cold one, and the report does not show this. The proposed change is to train the source once, save its state and reuse it, and to add to the result a separate field of the full price of the preparation. The main code is not changed automatically. No new launches were made for the sake of writing the report.
