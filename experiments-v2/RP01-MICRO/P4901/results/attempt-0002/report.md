# P49-PRIMARY-01, the second attempt: the verdict of the warm start is checked on the correct derivative

The experiment: the forty-ninth row of the index of the experiments, the designation `P49-PRIMARY-01`, the subcase `P49.1`,
the profile of the check `D02`. The human name: "the warm start of a probe: an early saving
of examples and the order of the backward pass".

The domain (the subject matter of the training): a programming language, the recognition of the structure of a method in
C#, which step goes next after the current one.
The executor: Claude Opus 5 (`claude-opus-5`), the default mode of the session.
The checker: the check was not performed (no independent checker was assigned to this attempt).

execution_status: COMPLETED: both runs reached the end, exit code 0, the error stream is empty.

learning_validity: VALID_FOR_NAMED_UNIT. The expression from which it is obtained: the guard of the run
is passed (12 checks of 12); the fitness of the warm start is confirmed before the intervention
(the old skill 6 of 6 with a ceiling of a constant answer of 2); both arms have an acquisition of a
behaviour.

hypothesis_status: SUPPORTED_FOR_NAMED_METRIC. The expression from which it is obtained: right answers on
new material: warm arm = 7 against cold arm = 6 of 8; the comparison `7 > 6` is true. This
is so in **both** orders of the backward pass.

## Why a second attempt was needed

The first attempt computed the backward pass so that the derivative of the lower layer read an **already
updated** weight. Such a step does not go where the loss function points, therefore the conclusion
of the first attempt formally stood on a wrong derivative. The second attempt repeats the same experiment
on the same data twice, in the former and in the right order, and answers with numbers whether the
conclusion changes from this.

## What was changed: one factor

**The order of the backward pass** in the experimental copy of the network is changed. The edit is a minimal one and
is made in the second attempt's own copy `attempt-0002/src/ProbeNeuralNetworkCopy.cs`;
the files of the first attempt are not changed by a single byte.

There turned out to be **two** places of the defect and not one:

| Where | Former order (mode `inplace`) | Right order (mode `prestep`) |
|---|---|---|
| second layer | the weight is updated, then the derivative with respect to the hidden state reads the new weight | the derivative with respect to the hidden state is computed before the updates |
| first layer | the weight is updated, then the derivative with respect to the embedding reads the new weight | the derivative with respect to the embedding is computed before the updates |

The former order is left available through the switch `--backward=inplace|prestep`, therefore "before"
and "after" are computed by one and the same program on one and the same data. The right order
literally repeats the already corrected native class
`35.ExperimentsV2/Core/ProbeNeuralNetwork.cs`, lines 106–167.

## What it was checked on

The network: 22 → 32 → 22, the initial state 42, the learning rate 0.05, 2486 trainable numbers,
a snapshot of the state of 9944 bytes. The set `SEQ-CODE`, a closed vocabulary of six steps of a method.

The preparation: 100 passes over 6 pairs of the files f1/f2 = 600 updates. Then two arms of
10 passes over 6 pairs of the files f3/f4 = 60 updates each. The cold arm starts from the initial
state, the warm one from the prepared one; everything else is the same.

The assigned and the actual budget matched exactly: 600 + 60 + 60 = 720 updates, 64
presentations of the panel. There are no operations beyond the budget. The preparation in both runs was performed
anew (there was no reuse of a saved state), therefore its price is recorded separately
and is not included in the price of the new training.

## Question 1: did the state diverge in the published run: no

The saved states of the first attempt are read from the raw bytes: 2486 numbers of single
precision in each file.

| State of the first attempt | not-a-number | infinities | finite | max. modulus of a weight |
|---|---:|---:|---:|---:|
| initial | 0 | 0 | 2486 of 2486 | 0.192360 |
| warm, after 600 updates | 0 | 0 | 2486 of 2486 | 1.127308 |
| cold arm after 60 updates | 0 | 0 | 2486 of 2486 | 0.744477 |
| warm arm after 60 updates | 0 | 0 | 2486 of 2486 | 1.099632 |

There was no divergence. The analogy with a neighbouring experiment (the forty-eighth row of the index), where the first
non-numeric value appeared at step 548, **was not confirmed by a measurement** here: after 660
updates the greatest modulus of a weight equals 1.13, an order of magnitude below the threshold of 10. The logits are finite in
all 64 presentations, refusals 0. There was no case of having nothing to check with: the states are on the disk.

In the states of the second attempt it is the same: zero non-numeric values in eight files,
the greatest modulus of a weight 1.185.

## Question 2: does the verdict survive on the correct derivative: it survives

This is the main result. The run in the former order reproduced the first attempt **byte for byte**:
all four fingerprints of the states matched the published ones (the warm one `b8509c5b…`, the cold arm
`7c1bd5fc…`, the warm arm `ba73e1e5…`). So the second attempt measures exactly the same as
the first.

In the right order the fingerprints of the states are different (the warm one `40e731b8…`, the cold arm
`4d388f41…`, the warm arm `56078cea…`), that is, the training really went along another
path. But **all the measured indicators of the panel matched exactly, down to one**, and all 64 answers of the network
matched row by row.

| Indicator, unit and area | cold before | cold after | warm before | warm after | Former / right order |
|---|---:|---:|---:|---:|---|
| the whole panel, right of 16 | 0 | 6 | 8 | 11 | the same in both |
| controls of the training files, of 12 | 0 | 4 | 6 | 8 | the same in both |
| independent exam, of 4 | 0 | 2 | 2 | 3 | the same in both |
| old skill (the files of the preparation), of 6 | 0 | 0 | 6 | 3 | the same in both |
| new skill (the files f3/f4), of 6 | 0 | 4 | 0 | 5 | the same in both |
| the whole new material, of 8 | — | 6 | — | 7 | the same in both |
| different answers on the panel | 6 | 2 | 4 | 3 | the same in both |
| finite weights of 2486 | 2486 | 2486 | 2486 | 2486 | the same in both |
| non-numbers in the weights | 0 | 0 | 0 | 0 | the same in both |
| max. modulus of a weight | 0.192 | 0.744 / 0.748 | 1.127 / 1.185 | 1.100 / 1.131 | former / right |
| average loss, the last epoch | — | 1.955 / 2.005 | — | 0.629 / 0.705 | former / right |
| rows of the panel acquired | — | 6 | — | 7 | the same in both |
| rows of the panel lost | — | 0 | — | 4 | the same in both |

The cost of a real training transition: the preparation 600 updates and 26.9 ms; the cold arm
60 updates and 3.5 ms; the warm arm 60 updates and 2.7 ms; 96 520 bytes per arm are allocated
and 964 840 bytes for the preparation. The difference in time between the arms at such a short measurement is
noise, the reason is not established, and it is not called a speed-up.

**The direct conclusion without softening.** The published "the hypothesis is confirmed" was really
obtained on a wrong derivative: this is a fact, and the first attempt directly justified such a calculation
by the order being "the same in both arms". The first half of this argument is right, the second is wrong:
on a wrong derivative both arms learn the wrong thing. But on this budget the defect **did not influence**
the conclusion: at the transition to the right derivative not one indicator of the panel changed, the warm
arm remains above the cold one by exactly one right row of eight. Therefore the conclusion of the experiment
is kept, and the grounds of the first attempt are replaced by a measurement.

## Question 3: why the guard said "everything is fine": it does not check the finiteness of the weights

The guard of the run consists of 12 checks: the budget of updates, the number of presentations of the panel,
the starting fingerprints of the arms, the exactness of the transfer of the weights there and back, whether the state
changed by the training, the sameness of the composition of the panel. **Not one of them checks that the weights remained
numbers.**

The finiteness is computed separately and only for the **warm** state: it is part of the fitness
of the start. The finiteness of the final states of the arms is recorded in the raw data in the field
`weights_all_finite` but is not part of the guard and influences neither `guard_all_ok`, nor
`execution_status`, nor `learning_validity`, nor `hypothesis_status`. That is,
if the weights of an arm diverged into not-a-number, the guard would still say "everything is fine": exactly this
is the hole of the guard. In the neighbouring experiment such a divergence happened; here it did not, and therefore the hole
remained unnoticed. It is named but not plugged: an edit of the guard would change the meaning
of `guard_all_ok` between the attempts, and the decision about this belongs to the author of the card.

## The independent oracles of the derivative

The backward pass is written anew, in double precision, directly from the snapshot of the weights before the step, and not one
of its lines calls the trainable class (`attempt-0002/src/DerivativeOracle.cs`).

**Oracle 1 is a separate derivative, by blocks of weights** (the relative discrepancy
of the actual step with the independently computed derivative, the initial state):

| Block of weights | Former order | Right order | Ratio |
|---|---:|---:|---:|
| embeddings of the input tokens | 5.410e-2 | 1.337e-6 | about 40 000 times |
| weights of the first layer | 4.622e-2 | 4.672e-6 | about 9 900 times |
| biases of the first layer | 4.622e-2 | 1.934e-7 | about 239 000 times |
| weights of the second layer | 9.272e-7 | 9.272e-7 | 1 |
| biases of the second layer | 2.816e-8 | 2.816e-8 | 1 |

The second layer matches in both orders, and this is exactly what must be: it is updated
first, from the state before the step. Exactly the blocks below the place of the premature write are spoiled, and
the embeddings worst of all, that is, the second place of the defect (the first layer, the derivative with respect to
the embedding) also makes a contribution and not only the first.

**Oracle 2 is a central difference over the loss function itself.** 1209 coordinates are compared,
0 kinks of the negative-value cut-off are excluded, the greatest relative discrepancy
of the independent derivative with the numerical one is 1.160e-6. That is, the reference derivative of oracle 1 itself
is checked independently of any formulas of the backward pass. The cut-off of the logarithm of the loss did not
set in (the probability of the reference 0.0436), the losses of the class and of the oracle match to 1.1e-7.

**Oracle 3 is the linearity of the step in the learning rate, the deciding number.** The step is divided by the learning
rate; in the right order the result does not depend on it at all.

| Learning rate of the step | Former order | Right order |
|---|---:|---:|
| 0,05 | 8,537e-3 | 1,580e-7 |
| 0,025 | 4,268e-3 | 3,138e-7 |
| 0,0125 | 2,134e-3 | 6,271e-7 |
| 0,00625 | 1,067e-3 | 1,247e-6 |
| 0,003125 | 5,335e-4 | 2,492e-6 |

Two opposite behaviours. In the former order the deviation **decreases exactly by half**
together with the learning rate: this is the signature of an extraneous term proportional to the rate
itself. In the right order the deviation, on the contrary, **doubles** as the
rate decreases: this is the signature of a pure rounding of single precision divided by an ever smaller
number, that is, there is no dependence on the learning rate at all. At the working rate 0.05 the gap
between the orders is 54 000 times.

An honest limitation of this oracle: on the warm state (after 600 updates) it does not distinguish
the orders (1.605e-3 against 1.413e-3), because the derivative itself is small there (1.1e-2) and at
small learning rates everything drowns in the rounding of single precision. There oracle 1 distinguishes:
6.844e-4 against 7.567e-5. The first edition of oracle 3 was wrong: it trained the preparation
anew at each learning rate, that is, it compared different states and not different rates
in one state; its output is saved next to it as
`oracle/derivative-oracle-01-invalid-linearity.json`, the corrected one is
`oracle/derivative-oracle.json`.

## The limits without which "so many right" means nothing

They are counted by an enumeration over the rows of the panel and not taken by eye.

| Area of the panel | Rows | Ceiling of a constant answer | Reachable maximum based on the input |
|---|---:|---:|---:|
| the whole panel | 16 | 6 (the token `SAVE`) | 12 |
| controls of the training files | 12 | 4 | 9 |
| independent exam | 4 | 2 | 3 |
| new material (the set of the verdict) | 8 | 3 (the token `SAVE`) | 8 |

What follows from this, directly:

- on the **new material**, on which the verdict stands, the cold arm gives 6, the warm one 7 of 8:
  both are **above** the ceiling of a constant answer of 3, and the warm one is one row below the reachable
  maximum of 8. Unlike the neighbouring experiment, where the result was below a constant answer, here
  the result is a meaningful one;
- but on the **whole panel** the cold arm after the training gives 6 of 16: this is **exactly the ceiling
  of a constant answer**. By the number of right answers the cold arm cannot be distinguished from a model that
  always answers `SAVE`; it has only 2 different answers. The warm arm gives 11 of 16 with
  12 reachable;
- the reachable maximum is 12 of 16 and not 16, because the input `NULL_CHECK` occurs with two
  different right answers: `RETURN` in the preparation and `SAVE` in the new material. These 4
  rows cannot be right at the same time for any model that depends only on the input.
  The same explains the warm arm's "7 acquired, 4 lost".

## Is this an exact return or a generalisation: an exact return

Directly: all four exam rows match rows of the training set **both by the
input and by the reference**: `NULL_CHECK → RETURN` (is in f1), `LOAD → SAVE` (is in f2),
`NULL_CHECK → SAVE` (is in f3), `CALL → AWAIT` (is in f4). These are 4 matches of 4. So
the exam measures **a reproduction of an already learned mapping** and not a transfer to a new input.
The files are named differently (t1…t4 against f1…f4), but the network sees only the number of the step and not the name
of the file, therefore a renaming of the source does not create a new input. A generalisation requires a separate
panel assigned in advance with inputs that were not in the training.

## The level of the hierarchy of the trainable unit: none of the five

Honestly: the trainable unit of this experiment does not belong to any of the five permitted levels
(`ILearningMachine`, `ILogicalOrchestrator`, `ILogicalFlow`, `ILogicalUnit`,
`ILearningMachinePair`). This is an ordinary class of a network that the isolated host of the experiment calls
directly; the levels `ILogicalUnit`/`ILogicalFlow` are not created and not executed here, the fields
`unit_levels`, `flow_levels` and `executed_depth` in the raw data are empty for this reason. 3 of 3 layers
of the model are trainable: the embeddings 22×32, a linear layer with a cut-off of negative values
32×32, a linear output layer 32×22.

## The gains and the deteriorations

- The gain in reliability: the conclusion of the experiment now stands on a derivative checked by three
  independent ways and not on an order that mixed an extraneous term into it. This is a
  success on the axis of reliability and not a physical speed-up.
- The warm start's gain on new material is kept: 7 against 6 of 8, that is, one
  row. It is measured at one point of the budget and is not a speed-up of the training.
- The deterioration next to it: the warm start pays with the old skill, 6 of 6 before the intervention and 3 of 6
  right after, 4 rows of the panel are lost. On the inputs that the new training does not concern
  (`OLD_ONLY`) the preservation is full: 4 of 4 both before and after.
- A deterioration of the price: the warm start costs 600 updates of the preparation against 0 of the cold arm, that
  is, the gain of one row is bought for a tenfold price in comparison with the new
  training itself. A saving in new examples must not be attributed to a free base.
- The losses of the training on new material in the right order are slightly higher (2.005 against 1.955 of
  the cold arm and 0.705 against 0.629 of the warm one). This is an observation of one point and not
  a proved deterioration of the quality: the answers of the panel did not change in any row.

## The limit of the conclusion: what this slice does not close

- It does not close a generalisation to new inputs: the exam fully overlaps with the training in the input
  and the reference (4 of 4).
- It does not close the speed of training: one point of the budget is measured (60 new updates) and not
  the curve "how many updates until the same quality".
- It does not close a transfer of the conclusion to other experiments and to a preference training: one
  copy of the network of the probe is checked on one set of six steps of a method.
- It does not close the behaviour of the defect at other learning rates and budgets: here it is shown
  that at 0.05 and 660 updates the state does not diverge, and the conclusion does not change. At a larger
  budget or a larger learning rate the extraneous term can lead the training away: exactly this
  happened in the neighbouring experiment.
- It does not close the hole of the guard: it is named and measured but not corrected.
- The independent check was not performed. This is recorded honestly and does not require another
  model to be looked for.
- The entry in the registry of transfers (`required-changes.md`) **is not made on purpose**: the current
  work order directly forbids changing the index of the experiments, the registry of transfers, the files of the agent and the skills.
  The card's demand to add such an entry is overridden by this work order; the registry is kept by the author
  of the card.

## The reference points, the discrepancy of the reference points and what was touched

The run compares the fingerprints of the native sources before the first call to the mechanism. Here the reference points
**diverged**, and this had to be named and not got round:

| File | Reference point of the first attempt | Live value on 9 November 2026 | Matched |
|---|---|---|---|
| `35.ExperimentsV2/Core/ProbeNeuralNetwork.cs` | `d58b8541…` | `d4bbab18…` | no |
| `35.ExperimentsV2/Experiments/E48DomainBootstrapper.cs` | `7ac204a7…` | `7ac204a7…` | yes |

The reason for the discrepancy is established from the history of the repository: the first attempt ran on 30 October 2026 at
03:17 GMT, and the correction of the native class came on the same day at 11:41 GMT,
eight and a half hours after the run. That is, the first attempt honestly copied
the native calculation of that time, but its copy was not brought into correspondence with the corrected one. Therefore the host
of the first attempt, started as it is, would stop with code 5 ("the product source
changed"). In the copy of the second attempt the reference point is updated to the live value, the former value
is saved next to it and is recorded in `source-hashes.json` in the fields `previous_attempt_probe_pin` and
`previous_pin_still_matches_live_file`. The card already knows this discrepancy: its block of the audit of
1 November 2026 directly says that the derivatives are corrected, and requires the copy to be compared with
the corrected native calculation, including the embeddings. It is exactly this demand that the first attempt does not
fulfil.

The card and the index of the experiments have the same reference point for the artifact: both refer to one and the same
published evidence of the first attempt, and all four reference commits named by the card
exist in the repository.

Nothing belonging to others was touched. The first attempt is reconciled against fingerprints before the work and after it: all 26 of its files
matched; not one tracked file in `experiments-v2` is changed. No temporary directories were created in
the project. Not one writing command of the version repository was started.
A change by others is noted separately: during the work the head of the branch went from `b971f2b8c71` to
`159368208eb` (another author's commit about the dictionary of route features, 35 files). It touched neither
`35.ExperimentsV2`, nor `experiments-v2`, nor the card, and the live fingerprint of the native class remained
the same as is pinned in the runs: it does not influence the measurement.

## The files

The host of the second attempt: `experiments-v2/RP01-MICRO/P4901/attempt-0002/`, with `Experiment.csproj`,
`Program.cs` (a copy of the measuring program with five edits listed in its header),
`src/ProbeNeuralNetworkCopy.cs` (a copy of the network with a switch of the order),
`src/DerivativeOracle.cs` (an independent check of the derivative). The build succeeded at the first try,
0 warnings.

The results: `experiments-v2/RP01-MICRO/P4901/results/attempt-0002/`, with `inplace/` (the former
order), `prestep/` (the right order), `oracle/` (the check of the derivative), this report. In
each directory of a run there are: `before.json`, `arms.json`, `after.json`, `metrics.json`,
`setup-losses.json`, `source-hashes.json`, `status.json`, `report.md` of the program itself,
`state/` with four states of the weights, a literal capture of the output and of the errors, the exit code. All three
runs: exit code 0, the error stream 0 bytes.

The first attempt (`results/attempt-0001/`) and its host (`Program.cs`, `src/`, `shared/`, `bin/`,
`obj/`) are not changed.
