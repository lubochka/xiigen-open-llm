# P110-PRIMARY-01: the network learned to predict the next step of a method, and its trained matrix was computed by two implementations of multiplication

Domain: a programming language, the prediction of the next step of a method in C# (the set SEQ-CODE). Executor: Opus 5 (`claude-opus-5`), the default mode of the current session.
Checker: an independent check by a separate worker **was not performed**; all the checks below are the experiment's own machine controls, that is, a self-check, and they are called so.
execution_status: COMPLETED.
learning_validity: VALID_FOR_NAMED_UNIT; the unit is the native network of the experiments `ExperimentsV2.ProbeNeuralNetwork` (input 22 → hidden 32 → output 22); the raw "before" is `before.json` (0 of 16), the raw "after" is `after.json` (12 of 16).
hypothesis_status: for the equality of the function: SUPPORTED_FOR_NAMED_METRIC; for the speedup: **OPEN**: two measured windows gave opposite signs, and the cause was not checked by a separate control.
Sources: the passport `cards/P110-numeric-matrix-cost.md` (subcase P110.1), the set `35-P-fixture-packs.md` (the section SEQ-CODE, lines 124–135), the raw data are `before.json`, `after.json`, `arms.json`, `metrics.json`, `state/`, `raw/`. The updates that took place (2400) are recorded separately from the errors of saving (there were none); unknown quantities are recorded as `null`, arms that were not performed are recorded with the words "not measured".

## What was changed

One factor: **which implementation of multiplying a matrix by a vector computes the projection of the trained network**.

- **A** is the original code: `35.ExperimentsV2/Core/SimdMatMul.cs::MatVecPlain` (ordinary nested loops, lines 44–55).
- **B** is the same product file, the method `MatVec` (the SIMD instruction set through `System.Numerics.Vector<float>`, lines 17–41).

Both implementations are already in the product in one file, therefore **neither of them was copied or edited**. The product files were not changed by a single character.

The lesson writes the skill into the weights of the native network: the training section is `35.ExperimentsV2/Core/ProbeNeuralNetwork.cs::TrainStep`, lines 71–170; the step of the optimizer is ordinary gradient descent, "the weight minus the learning rate times the derivative", lines 146, 150, 157, 161, 167. This skill is read by the native private method `Predict`, lines 184–205.

**The main fault found, which must be stated plainly.** The retelling of the work order assumed that the trained consumer already passes through the kernel being checked. This is not so. The product `ProbeNeuralNetwork.Predict` **does not call `SimdMatMul` in a single line**: it computes the projection by its own loops over the private field `float[,] _w2`. A search over the tracked files gives exactly two consumers of `SimdMatMul`: the benchmark `35.ExperimentsV2/Experiments/E12MatrixOpt.cs` (lines 101, 102, 107, 112) and its unit checks `Tests/SimdMatMulTests.cs`. That is, the actual role of the file is **a historical kernel of the benchmark and not a kernel of a trained consumer**; it is exactly this that the D profiles of the card warn about with the word CONDITIONAL. The way to correct it, if a transfer is ever ordered: create in `ProbeNeuralNetwork` a shared projection adapter that accepts the matrix in a flat row-by-row form and calls the chosen kernel, exactly what is done here in the experimental copy (`src/LearnedProjectionAdapter.cs`). The passport assigns this very path: "In the experimental copy open read-only parameters, a shared projection adapter".

## What it was checked on

The set SEQ-CODE, carried over from the common file of the sets without changes. The six steps of a method: `NULL_CHECK`, `RETURN`, `LOAD`, `SAVE`, `CALL`, `AWAIT`. The training files f1/A `[0,1,0,1]`, f2/A `[2,3,2,3]`, f3/B `[0,3,0,3]`, f4/B `[4,5,4,5]`; transitions only inside a file: **12 training pairs**. The panel is **16 presentations**: the 4 check questions of the set and the 12 training pairs as a control of retention.

The initial state: seed 42, learning rate 0.05, hidden layer 32, input and output 22 (six coordinates are occupied, the rest are zeros). There is one training: 200 passes over 12 pairs = **2400 updates**, not one extra.

The assigned and the actual budget matched (`raw/budget-audit.json`): 1 training, 2400 updates, 64 presentations (16 before the training + 16 after the training by the native `Predict`; 16 in arm A + 16 in arm B through the shared adapter), 0 warm-ups, 0 additional gradient steps. A separate ledger of the physical calls of the kernel (`raw/call-ledger.json`): planned 43, actual 43, of them the arms 32, the repeated control 1, the controls of the component 10; the distinct inputs are 11. Extra operations: there are none.

**Two limits of the panel are computed before the result and not after.** The set is deliberately contradictory: the input `NULL_CHECK` is declared both with the answer `RETURN` (file f1) and with the answer `SAVE` (file f3), and the input `SAVE` both with `LOAD` and with `NULL_CHECK`; the name of the file and of the project is not passed to the model. Therefore with a deterministic answer **not more than 12 of 16** are reachable on the panel, and a network that always answers `SAVE` would close **6 of 16**. The second number is the control of a constant answer: a result not above 6 would prove nothing.

**The limit of the composition of the data.** All 4 check inputs occur in the training (`raw/representations.json`, the field `overlap_after_encoding`: 4 of 4). So the panel measures **the retention of known mappings and not generalization to a new input**. This is a property of the set and not a shortcoming of the run.

## What came out

| Indicator, unit and scope | A before | A after | B before | B after | Change and meaning |
|---|---:|---:|---:|---:|---|
| Right answers on the panel of 16, pcs (a common training, one for both arms) | 0 | 12 | 0 | 12 | +12. The skill is acquired and equals the limit of the panel 12; a constant answer would have given 6 |
| Of them the 4 check questions of the set, pcs | 0 | 3 | 0 | 3 | +3 of the reachable 3 |
| Of them the 12 training control checks, pcs | 0 | 9 | 0 | 9 | +9 of the reachable 9 |
| Mean loss over a pass (the first → the last pass) | 3.067961 | 0.412131 | — | — | −2.655830; a decrease on 96.0 % of the passes |
| The answer of the arm matched the native product `Predict`, of 16 | — | 16 | — | 16 | The adapter answers like the product on all presentations |
| The largest absolute difference from the double-precision reference | — | 1.344e−6 | — | 5.638e−7 | Both are within the declared tolerance; B is closer to the reference |
| The largest relative difference from the reference | — | 2.023e−5 | — | 3.237e−5 | Both are within the declared tolerance |
| The largest absolute difference between the arms | — | — | — | 1.907e−6 | There is a difference, and it is measured; the order of summation differs |
| Divergences of the answer between the arms, pcs | — | — | — | 0 | The class matched, but **this is recorded separately and by itself does not count as equality** |
| The window of the arm: 16 full presentations, ms | — | 3.8354 | — | 1.3959 | B − A = −2.4395 ms (−63.6 %) |
| The median of one presentation, µs | — | 60.2 | — | 42.3 | B − A = −17.9 µs (−29.7 %) |
| The time inside the kernel itself, the sum over 16 calls, ms | — | 0.5039 | — | 0.7418 | B − A = **+0.2379 ms (+47.2 %)**, the sign is OPPOSITE |
| The processor time of the arm, ms | — | 0 | — | 0 | Below the step of the counter; this is "less than one step" and not "zero expense" |
| Memory allocated in the arm, bytes | — | 11 744 | — | 11 032 | B − A = −712 bytes |
| Garbage collections in the arm (generation 0/1/2) | — | 0/0/0 | — | 0/0/0 | No change |
| The peak of the working set per arm | — | not measured | — | not measured | Measurable only for the process as a whole: 45 883 392 bytes |

The cost of the real transition of training is counted separately from the arms and is not included in either arm: the preparation (the creation of the network, taking the weights and converting them into a flat form) A = B = 3.3077 ms and 33 664 bytes, **once, before the arms**; the training 156.5562 ms by the clock, 156.2500 ms of processor time, 3 863 504 bytes; the reading of the trained state is included in the preparation. Compilation and copying are not included in one arm and excluded from the other: the order of actions in `src/LearnedProjectionAdapter.cs::Predict` is one and the same byte for byte in the arms, only the passed reference to the method differs.

The layers of the model: 3 in total, 3 trainable. The levels of Unit/Flow: not applicable and not changed; the native network of the experiments is not wrapped into the levels of Unit/Flow, and this experiment does not add them.

**Every actual answer of the short panel** is given in `after.json` (16 rows with the reference and the answer) and in `arms.json` (the answer and the fingerprint of the full numeric output for every presentation in every arm). All 4 errors are exactly the presentations that are contradictory by the construction of the set: three times `NULL_CHECK → RETURN` (the network answered `SAVE`) and once `SAVE → LOAD` (the network answered `NULL_CHECK`).

**The honest and the corrupted control** (`raw/corruption-control.json`). The already obtained output of arm B on the first presentation is taken; the control required no new trainings and presentations. A deep copy is made, in it one coordinate (number 7) is shifted by 1.977e−3 with the declared tolerance of this coordinate 1.977e−6, deliberately beyond the limit. The input and the weights were not changed. The same called checker `src/NumericOutputVerifier.cs::Verify` with the same array of the tolerance: the honest output is **accepted** (the largest difference 4.289e−7), the corrupted one is **rejected** on coordinate 7. Neither the name of the branch nor the expected outcome was passed to the checker; it did not recompute the reference: the fingerprint of the array of the reference in the honest and in the corrupted check is one and the same, and the fingerprint of the original output before and after the control matched. The boundary reached is a semantic comparison of the full numeric output with an independent reference and not an early refusal based on the form or a checksum.

**The controls of the kernel itself** (`raw/component-controls.json`) are marked as controls of the component and are not a result of the arms: a zero input on the trained matrix gives zeros in both implementations; a one-hot input gives a column of the trained matrix in both; the cross-subject control of the card `[[2,0],[0,3]] × [4,5]` gives `[8,15]` in both; a row of length 11 with a vector width of 8 (the scalar tail) gives the same outputs; an alternating-sign input ±1e6 on the trained matrix, the worst case of the order of summation, gives a difference of 0.375 between the arms, and **the implementation with the SIMD instruction set deviated less** from the double-precision reference (0.1448 against 0.2817).

**The control of the ledger** (`raw/call-ledger.json`): one extra physical call with an already presented input increased the ledger from 42 to 43 and left the number of distinct inputs 11 without change. The number of unique inputs is not the number of calls.

**Nested operations that were not measured are labelled separately and not as a zero**: the internal machine instructions of `Vector.Dot` are `null`, there is no counter; the hardware accesses to memory are `null`, the experiment does not take hardware counters; the step of the processor time counter is `null`, it was not measured separately.

## The gains and the deteriorations

**The gain in the reliability of the measuring instrument.** The numeric checker proved that it checks the numbers: it rejected a corruption of one coordinate with an unchanged class of the answer. This is a success on the axis "reliability of the measurement".

**The gain on the training axis.** The training is real and measured: 2400 updates, the mean loss fell from 3.067961 to 0.412131 (a decrease on 96.0 % of the passes), the fingerprint of the projection matrix changed (`6d40a7a117ee61f1…` → `f92b3a5a16bb7136…`), the largest shift of a projection weight is 1.198226. The frozen part is intact: the fingerprint of the live state before the arms and after both arms matched, that is, the arms only read. The panel grew from 0 to 12 of 16 and reached the limit set by the composition of the data, overtaking the control of a constant answer (6).

**The gain in the equality of the function.** Both implementations on one trained matrix and one input fitted into the tolerance derived from the bit width of the numbers **before** the outputs were obtained, on the full numeric output of all 22 coordinates on all 16 presentations; both arms matched the reference of the full pass in double precision too. The match of the class is recorded separately and is not declared an equality.

**The gain in allocations, a small one.** Arm B allocated 712 bytes less. An honest reservation: both arms by construction allocate the same arrays, therefore the probable source of the difference is the first filling of the ledger's own counters in arm A. This **was not checked** by a separate control, therefore the difference of 712 bytes is not attributed to a cause.

**A deterioration and a direct contradiction in speed.** Two windows gave opposite signs. In the window of the whole presentation and in the median of one presentation arm B is faster (−63.6 % and −29.7 %). In the sum of the time inside the kernel itself arm A is faster (the kernel of B is more expensive by 47.2 %). The cause is not established by any control. The observed facts: the first presentation of arm A took 1849.6 µs, the first presentation of arm B 761.5 µs, the others from 33.9 to 86.0 µs, and in arm A there is one outlier of 1202.0 µs on the tenth presentation; arm A was executed first, the reverse order B→A was not assigned by the card and was not executed. Neither tiered compilation, nor the order of the launch, nor jitter **is declared** a proven cause: that needs a separate control, which is not in this experiment.

**An expectation is not a result.** There is one run, exit code 0, 1.5 seconds.

## The limit of the conclusion and the candidate of a change

**What the measurement proves.** On this trained matrix 22×32 and this input two product implementations of multiplication give one and the same numeric result within a tolerance derived from the bit width of the numbers in advance, and one and the same answer of the network that matches the answer of the native product `Predict` on all 16 presentations. The numeric checker is sensitive to a corruption of one coordinate. The training is real, the frozen part was not changed in doing so.

**What the measurement did not measure.** A speedup is **not established**: the sign of the difference depends on which window is looked at, and the cause is not checked by a control. One short window on a panel of 16 presentations is not a promise of speed in the general case. The sizes 64×64 and 512×64, named in the text of the subcase exactly because the source reports **different signs of the speedup** on different sizes, are not assigned by this passport and are **not measured**; it is a separate comparison for the author of the card. The steady state after tiered compilation is not measured: 16 calls do not bring a method out of the initial tier, and the card forbids warm-ups. The peak of the working set per arm, the step of the processor time counter, the machine instructions inside `Vector.Dot` are not measured and are recorded as `null`. The reverse order of the arms was not executed. An independent check by a separate worker was not performed.

**What the experiment does not prove about the product.** `transfer_status` = NOT_ATTEMPTED. An ordinary product consumer that would read this trained projection through `SimdMatMul` **does not exist**; the adapter is created in the experimental copy of the experiment. A separate limit of the signature: the measured kernel is built into an instance of `P11001Experiment` from the product source by a link to the file (`Compile Include`, the fingerprints are in `raw/source-identity.json`) and not called from the product assembly `ExperimentsV2.dll`; the rejected possibility is a reference to the project `35.ExperimentsV2`: it would have given a stronger signature but would have pulled in nine extraneous references to projects whose build state does not relate to the hypothesis. The reason for the choice is recorded in `Experiment.csproj`.

**The exact candidate change for Luba's decision.** The main code is not changed automatically. The proposed edit is one, in `35.ExperimentsV2/Core/ProbeNeuralNetwork.cs`: move the computation of the output projection out of the method `Predict` (lines 197–203) into a separate method that accepts the matrix in a flat row-by-row form and calls `SimdMatMul`, and store `_w2` flat. The benefit: the trained consumer gets a real call site of the measured kernel, and then a measurement of the speedup will get a meaning for the product. The price and the risk: a change of the storage of `_w2` touches `TrainStep`, therefore the edit must not be accepted without a repeated check of the contract of the backward pass (`Tests/ExperimentFixes/ProbeNeuralNetworkGradientTests.cs`), and according to this experiment a speedup on a small size is **not proven**; so the edit itself is justified as a correction of a missing call site and not as a promise of speed. The second candidate is a separate card for the sizes 64×64 and 512×64, because it is exactly there that the source reports opposite signs.

No new launches were performed for the sake of writing the report. The noise and the limit of the resolution are stated: the step of the clock is 100 ns, the window of an arm is a few milliseconds, the processor time of an arm is below the step of its counter.
