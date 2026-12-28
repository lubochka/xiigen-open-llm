# Forty-eighth experiment, third attempt: an independent full-scale replication CONFIRMED the former conclusion, it did not correct it

Domain: the subject topic of training — predicting the next predicate from the current one.
Executor: the model of the current session (requested `opus` / `xhigh`; the exact name of the mode is not disclosed by the platform).
Checker: the check was not performed, this attempt had no independent reviewer. This is a self-check, and that is what it is called.

execution_status: COMPLETED. learning_validity: VALID_FOR_NAMED_UNIT — the trainable unit
`ProbeNeuralNetwork` from the project of the experiments of the second series. hypothesis_status:
NOT_SUPPORTED_IN_VALID_COMPARISON — the same verdict as that of the second attempt, obtained
independently.

The evidence path is the **third** attempt. Why not the second: the first and the second already exist and
are already tracked by the repository, that is, they are published evidence, and writing into a
tracked attempt is never allowed. More details are in the passport of this folder. The first and
second attempts were not changed; the card, the index, the registry and the product code were not
changed by this experiment.

## Main conclusion: the former conclusion is confirmed independently

The second attempt knew both ceilings and named everything correctly. Its own words, line by line from its
report: the hypothesis is not confirmed in a valid comparison, and this is explicitly called a
negative result of a valid comparison, not a success (line 8); the ceiling of the
constant answer was computed by enumerating all possible constant answers over the actual
composition of the reference answers (line 36); twelve of sixteen means «the maximum allowed by the composition of the set has been reached»
(line 52); «the ceiling of 12 of 16 is a property of the set, not a limit of the network», and
the cause is named: two inputs carry contradictory reference answers, because the project is not encoded in the input
(line 135); the weighted arm is worse by mean loss, 0.480 against 0.364
(line 121).

This attempt recounted the same ceilings by another implementation and **matched**: the ceiling of a constant
answer 6 of 16, the ceiling of the available input
12 of 16. Both arms run here
gave exactly 12 of 16, that is, they landed exactly on the ceiling
of the available input.

## My own pre-run assessment of the former attempt was wrong, and here is exactly how

I read the full-scale recheck flag in the audit coverage table as
«there was no full-scale run at all». This is wrong: the flag says only that the **audit** did not recheck the row at full
scale. The second attempt itself did have a full-scale run — with binary snapshots of the state,
its own derivative oracle file and a return code.

I also called the assigned comparison «unexecutable». That was an exaggeration of the obstacle.
The correct wording: the product training step has no weight parameter, so the factor
requires a copy; the copy exists and is tracked — `experiments-v2/RP01-MICRO/P4801/src/WeightedProbeNetworkCopy.cs`
of the thirtieth of October, with an overload that multiplies the gradient once, and with its own
explanation that it moves away from the row-repetition mechanism.

Both these corrections were made before the conclusion was written, not after.

## What the third attempt adds on top of the second

The ceilings were recomputed by **another implementation**, with grouping strictly by the actual input of the
model, and they matched the second attempt row by row.

The independent derivative oracle checked the **product** network, whereas the former oracle
checked its own copy: 704 coordinates of the second layer were reconciled, the largest
divergence is 4.126E-007 at a tolerance of 1.000E-002.

The product training step at 2400 updates gave **zero non-numbers** of
2486 state numbers: the corrected derivative
of the product withstands the assigned rate, and the historical non-number belongs to the former copy of the
backward pass, not to the present product code.

The arm of the mechanism forbidden by the card also landed exactly on 12 of
16: the ceiling holds **any** training trajectory, not only one.

## The second arm of the card was not run here, and the reason is not impossibility

The assigned comparison was already executed by the second attempt, and, by its own words, it
**became valid**. A repeated run would duplicate published work instead of
adding evidence. That is the reason: not «impossible», but
«already done by a valid comparison».

Separately and without merging it with the above: the product training step has no weight parameter.
Proof: in the whole solution there is exactly one declaration, `35.ExperimentsV2/Core/ProbeNeuralNetwork.cs`,
line 71, `public float TrainStep(int currentToken, int nextToken)`, and the update inside it is
strictly «the learning rate multiplied by the derivative». This is a gap in the capabilities of the product, and
it differs from a limit of the data composition: the first is about what the product cannot do, the second about
what the panel does not distinguish.

## Ceilings of the panel, presented BEFORE the conclusion

The grouping goes by the **actual input of the model**: by the number of the input token that the
model really receives. File names and external pair numbers are not part of the grouping
at all: the model does not see them.

| Model input | Panel rows | Highest frequency of one target | Input conflict |
|---|---:|---:|---|
| 0 (NULL_CHECK) | 6 | 3 | yes — the input has more than one target |
| 1 (RETURN) | 1 | 1 | no |
| 2 (LOAD) | 3 | 3 | no |
| 3 (SAVE) | 2 | 1 | yes — the input has more than one target |
| 4 (CALL) | 3 | 3 | no |
| 5 (AWAIT) | 1 | 1 | no |

**Ceiling of the available input: 12 of 16.**
This is the sum of the highest target frequencies over each group of identical inputs. The meaning is simple: for one and the
same input a deterministic network must give one and the same answer, so where one
input has several different targets, part of the rows can never be correct.

**Ceiling of the constant answer: 6 of 16**
(always answer «3»). It is below the input ceiling, so training had
something to win, and the number reached is not explained by the luck of a constant answer.

## The exam is exact recall, not generalisation

Overlap of the exam with training by input AND by target: **4 of
4**. There is not a single held-out row. So any accuracy number on the exam
measures **exact recall** of what was learned, and it is not generalisation in any line
of this report.

## Independent derivative oracle

Coordinates of the second layer reconciled: **704**. The largest divergence between the
derivative that the product actually applied and the independent central difference:
**4.126E-007** at a tolerance of 1.000E-002 — **within tolerance**.

How this was computed. The applied derivative was restored from the actual shift of the weight: the product
moves the weight by «the learning rate multiplied by the derivative», so the difference «before minus
after», divided by the learning rate, is the applied derivative. The independent estimate of the same
derivative was obtained by a central difference of the loss on the state **before** the step, with the experiment's own
forward pass, which the product backward pass does not call at all — otherwise the oracle
would check itself.

Conclusion of the oracle: the corrected derivative of the product is confirmed at full scale. The historical copy with the
error of the backward pass is not presented as the current product defect.

## What came out in the arms

| Measure | arm of equal weights | control of the mechanism |
|---|---:|---:|
| Training updates | 2400 | 2400 |
| Steps in one cycle | 12 | 66 |
| The loss stayed a number at every step | yes | yes |
| Non-numbers in the trained state | 0 of 2486 | 0 of 2486 |
| Panel correct, of 16 | 12 | 12 |
| Exam correct, of 4 | 3 | 3 |
| Control on training rows, of 12 | 9 | 9 |
| Distinct answers on the panel | 4 | 5 |

**Numeric validity of the comparison: VALID.**
There are no non-numbers in the trained state in either arm, and the loss stayed a number at each of the
2400 steps. This governs the validity of the comparison and does not just stand
next to it: if a non-number had appeared in even one arm, the comparison would have been rejected even with
correct answers of the other.

### About the arm «control of the mechanism»: the label is mandatory

This is **the mechanism forbidden by the card**: the row is repeated ten times. This is **not the factor of the card**
and **not a weighted gradient**. It answers exactly one question: whether any
training trajectory at all is able to rise above the ceiling of the available input. The answer is no:
12 of 16, that is, exactly the ceiling. **Not a single claim**
**about the influence of the weight is made from this arm**, and its number is nowhere presented as the factor of the card.

## Panel row by row

| Row | Kind | Input | Reference answer | Answer of the arm of equal weights | Correct | Answer of the control of the mechanism |
|---|---|---|---|---|---|---|
| exam-t1 | exam | NULL_CHECK | RETURN | SAVE | incorrect | RETURN |
| exam-t2 | exam | LOAD | SAVE | SAVE | correct | SAVE |
| exam-t3 | exam | NULL_CHECK | SAVE | SAVE | correct | RETURN |
| exam-t4 | exam | CALL | AWAIT | AWAIT | correct | AWAIT |
| train-f1-00 | training control | NULL_CHECK | RETURN | SAVE | incorrect | RETURN |
| train-f1-01 | training control | RETURN | NULL_CHECK | NULL_CHECK | correct | NULL_CHECK |
| train-f1-02 | training control | NULL_CHECK | RETURN | SAVE | incorrect | RETURN |
| train-f2-03 | training control | LOAD | SAVE | SAVE | correct | SAVE |
| train-f2-04 | training control | SAVE | LOAD | NULL_CHECK | incorrect | NULL_CHECK |
| train-f2-05 | training control | LOAD | SAVE | SAVE | correct | SAVE |
| train-f3-06 | training control | NULL_CHECK | SAVE | SAVE | correct | RETURN |
| train-f3-07 | training control | SAVE | NULL_CHECK | NULL_CHECK | correct | NULL_CHECK |
| train-f3-08 | training control | NULL_CHECK | SAVE | SAVE | correct | RETURN |
| train-f4-09 | training control | CALL | AWAIT | AWAIT | correct | AWAIT |
| train-f4-10 | training control | AWAIT | CALL | CALL | correct | CALL |
| train-f4-11 | training control | CALL | AWAIT | AWAIT | correct | AWAIT |

## Training took place, and here are the numbers

The arm of equal weights received **2400 updates** by the real product
training step; the control of the mechanism, **2400 updates** by the same step.
The owner's requirement «no experiment without training» is met: the training is real, the budget of the card
is kept exactly, and the state of both networks is finite in all 2486 numbers.

About the non-number separately: in this attempt there **was none**. If it had appeared, it would have been
**a numeric failure of an already started training**, not zero accuracy and not a negative result of the
mechanism. The historical non-number of the first attempt belongs to its own copy of the backward
pass, not to the present product code.

## What was checked against the three standing requirements

**Vocabulary size.** **22** was supplied. This is a requirement of the experiment design skill, the value of the
card («Probe22→32→22») and the value of the product itself, which explains it like this: the logic
extractor gives predicates numbered from zero to twenty-one. All three sources agree.

**Multiplier ten.** This is **the factor of the card, not the weight policy of the product**: the card sets
it verbatim in the section «The assigned comparison». The ten was not chosen by the executor. As a weight
policy, a constant ten really exists in the product, and this is a separate finding below.

**Seed forty-two.** Used **only** for the reproducibility of the initial weights. The composition of the data
is set rigidly by the card: twelve pairs in an unchanging order and a panel of sixteen rows.
The seed selects the composition nowhere in this experiment.

## The limit of the conclusion

The experiment proves: the ceiling of the available input of this panel equals 12
of 16; both trajectories run land exactly on it; the exam checks exact
recall; the corrected derivative of the product agrees with the independent central difference;
training in both arms is numerically valid.

The experiment does NOT prove anything about the influence of the relative weight. On this panel it was not measured and
cannot be measured: the product does not have the assigned mechanism, and the panel does not distinguish the factor.
Claiming «the weight is useless» on the basis of equal answers is not allowed: the equality here is explained by
the ceiling, not by the factor.

## The findings passed to the owner; the product code was not changed by the experiment

**First.** `35.ExperimentsV2/Core/ProbeNeuralNetwork.cs`, line 71: the training step has no
weight parameter, and in the whole solution this declaration is the only one. A weighted gradient changes the training
algorithm itself, so this is a separate product decision, not an incidental edit.

**Second.** `35.ExperimentsV2/Experiments/E44DatasetWeighterV2.cs`, line 17:
`private const int SecurityWeight = 10;`, applied by row repetition on lines 66–68. This is
a constant ten as a weight policy and exactly the mechanism that the card forbids.

**Third.** The same file: the reference arm is shuffled by the seed on line 48, while the boosted one goes
in grouped order on lines 63–68. The arms differ **both in weight and in order**
**at the same time**, with the same network, learning rate and seed — a mixed comparison, explicitly
forbidden by the card.

**The fourth, about a distinguishing panel: described, but NOT built.** For the weight factor to become
observable, the panel needs an input that distinguishes conflicting targets: now the input «NULL_CHECK» has
two different targets, and one input token does not allow choosing between them. I did not build such a
panel: the composition of the data is defined by the author of the card, and choosing a panel to fit a visible effect would be tailoring.

## How this is started

A direct start as a program is forbidden in this environment, therefore the experiment is executed by a test project.

```
dotnet build Tests\LlmFromScratch.Tests.csproj -c Debug
dotnet test Tests\LlmFromScratch.Tests.csproj --no-build -c Debug --list-tests
dotnet test Tests\LlmFromScratch.Tests.csproj --no-build -c Debug --filter "FullyQualifiedName~P4801WeightingCurriculumCeilingTests"
```

The build: 0 errors; the discovery: the experiment is visible; the run: 2 of 2 passed, the return code 0.