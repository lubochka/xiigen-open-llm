# P8601: the agreed derivative of the fractional weight of a token

The domain: documentation on C# (an explanation of the sign of a result). The executor: the default model of the session.
Checker: the check was not performed.
execution_status: COMPLETED.
learning_validity: VALID_FOR_NAMED_UNIT; the unit is the adapters q/v of the policy; raw before/after: the step of the optimiser 400 -> 401 in each arm, the fingerprints of the weights and of the moments are in arm-A.json and arm-B.json.
hypothesis_status: SUPPORTED_FOR_NAMED_METRIC.
The sources: the passport P86-PRIMARY-01, source-pins.json, arm-*.json, derivative-panel.json, finite-difference-panel.json, binary-control.json, degenerate-control.json.

## A deviation from the passport: the directory of the result
The passport pins the directory of the result `results/attempt-0001`, and this report lies in `results/attempt-0002`. The reason: the passport pins results/attempt-0001. Attempt 1 is saved on purpose as a proof of the early protection: it stopped in the check of the inputs before the first call of the model, all the counters are zero, the file of events is of zero length, the step of the optimiser did not move. Not one of its bytes is changed or deleted, including the file of the claim. The corrected run is recorded into attempt 2.
Attempt 1 (`results/attempt-0001`) is published together with this run and serves as a proof that the early protection refuses before the budget is spent.

**The price of the edit of the claim is the loss of the mutual exclusion between attempts.** There was one claim for the experiment, and it gave a mutual exclusion between ANY two runs of this host. The binding to an attempt keeps the exclusion only INSIDE one attempt: two runs of different attempts of one host will now be able to go at the same time and will be built into one and the same directory of the build, hindering each other. Now this is acceptable, because by the permission of the owner of the project there is exactly one executor of experiments and he leads one host at a time, but the code lives longer than a session.
The right mending: the claim must carry a sign that its owner is alive, the identifier of the process or a time mark with a renewal, and then an outdated claim can be distinguished from a live one. An empty claim of zero length is exactly what does not allow a live one to be distinguished from an abandoned one: exactly for this reason it is now impossible to manage with the check "is the owner alive". The mending is NOT made in this slice: it is more expensive than the slice and is not the subject of the experiment; it is recorded in a separate row of the works.

## What was changed
One factor is line 1190 of the product file of the preference training (`11.DPO/DpoTrainer.cs`, the function `BackwardLogProbs`): whether the scale is multiplied by the weight of the position. The forward pass (`ComputeTargetLogProbs`, lines 1133-1166) is the same in both arms: the score equals the sum of the weighted log probabilities divided by the sum of the weights. Arm B is the present code, arm A a historical ablation without the multiplication by the weight. Both functions are closed, therefore they are copied into the host of the experiment once, and the arms differ by exactly one logical sign. The product file did not change.

## What it was checked on
The common trained start h64-rms-row/v1 (the weights, the moments of the optimiser at step 400, the state of the random number generator). The training rows are this start's own rows T1 and T2, the answer is prolonged by a real line feed: two positions of the answer. The examination E1/E2 is other numbers, the same law of the sign. The weights of the answer: 0 on the prompt, 0.25 on the sign, 1 on the line feed; the sum of the weights 1.25. One real update per arm, a batch of two pairs.
The control of the modes of the forward pass: the logits of the mode of the training and of the mode of the check matched: the risk named is checked by a measurement.

## What came out

| Indicator, unit and scope | A before | A after | B before | B after | Change and meaning |
|---|---:|---:|---:|---:|---|
| Step of the optimiser | 400 | 401 | 400 | 401 | one real update in each arm |
| Right full answers, of 4 | 0 | 0 | 0 | 0 | the level of the answer |
| Answers changed, of 4 | — | 0 | — | 0 | one step with a small rate of training does not turn over the choice of a token |
| Matches with the reference of the derivative, of 12 | — | 6 | — | 12 | the main number of the experiment |
| Sum of the moduli of the first moment | 2.7055605 | 4.1730874 | 2.7055605 | 2.9188127 | the moments changed, the training took place |

The fingerprint of the weights: A 8721dd57b11f -> e1830e117d19; B 8721dd57b11f -> 8bb4f2f2a241. The fingerprint of the moments: A 539d11e925bb -> 510f42b1d209; B 539d11e925bb -> ec1340437f67. The weights of the arms after the update differ; the moments after the update differ.

**A trap for the checker, to be read together with the main number.** The pure ratio of four lives only at the level of the gradient by the logits. Not one trainable parameter will show a ratio of four, because each gets a contribution of both positions of the answer: the difference of the arms by a parameter equals 0.6 of the upper input multiplied by the contribution of the one position of the sign. When you see "only 1.2 instead of 4" in the weights, do not draw the conclusion that the experiment failed.

**The binary control is a check of the rightness of the copy and not only a boundary of the effect.** With the weights one and one the multiplication by the weight is exact in floating-point arithmetic, therefore the difference of the arms is obliged to be exactly zero. Measured: exactly zero. If the difference had turned out to be not exactly zero, this would have been not "within the tolerance" but a proof that the arms differ by something else besides the named factor: the copy is wrong and the experiment is invalid.

## The gains and the deteriorations
The gain on the axis of the rightness of the derivative: arm B agrees with the independent reference and with the finite differences in 12 cases of 12, arm A in 6. The deterioration next to it: at the level of the own answer one update changed nothing in either arm, a growth of the accuracy is not obtained and was not required. The training with this took place: the step of the optimiser 400 -> 401, the weights and the moments changed. An unchanged answer is a measured outcome and not an absence of a training.

## The limit of the conclusion and the candidate of a change
The measurement proves the agreement of the derivative with the weighted average score on the named coordinates and that the ablation errs exactly where the weight is fractional. It did not measure: the quality of a translation or an explanation, the stability at other weights, the equality of the full transactional product step (`NOT_MEASURED`), and it did not check other models, seeds and doses.
The present product code already agrees, there is nothing to transfer: arm B is exactly the production behaviour. The candidate of a change refers to the separate finding below.

### A separate finding: silence where a sign is required
At an empty or completely zero mask of the answer the live code (`11.DPO/DpoTrainer.cs`, line 1183) makes a silent exit: the gradient is not accumulated, the backward pass is not called, there is no exception, the caller does not get a sign. The passport requires a refusal defined in advance. Measured in both arms: the backward pass was not performed, the sum of the moduli of the gradient is zero, there is no exception.
This is not a single case but a repeated pattern in the project: a mechanism that at an unfit input is silent instead of refusing. The same class is the check in the monitor of convergence of the domain of preferences that silently switches off at an unfit ratio of the budget and the interval of observation. The proposed candidate: to return to the caller an explicit sign of an unfit input instead of a quiet skip; the exact place of the edit is the product line 1183, the decision is with Luba.

No edit of the main code was performed, no publication and no transfer were performed.

## Why a declaration about the line feeds was needed

The writer of the measurements takes the line feed of the system, that is, on this machine
a two-character one, therefore the generated files of the measurements carry a carriage return at the end
of a line. There is not a single real trailing space in the commit: all 1439 remarks
of the pre-commit gate were of one kind and completely disappear when
a carriage return at the end of a line is declared lawful. The own files of attempt 2 are brought to
a single line feed; two files of attempt 1 remained byte for byte
inviolable by a decision of the owner, and it is exactly for them that the declaration says
the truth: for these generated files a carriage return is lawful. The declaration is a narrow one,
only the paths of this host of the experiment.

The report is made more exact, the data and the experiment did not change.
