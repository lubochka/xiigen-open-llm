# The prediction of the hundred and first experiment, written BEFORE the first build

Written before any build of the host of the experiment and before any access to the trained
state of the common start. The source of each number is the live code, the lines are stated.
If the prediction diverges from the measurement, the divergence is analysed down to the mechanism.

The experiment: the passport `P101-PRIMARY-01` from the card
`docs/plans/replanning-possible-diffs/experimets/cards/P101-learning-budget.md`,
the hundred and first row of the queue. The question of the passport: is a budget of a hundred updates
at a learning rate of one hundred-thousandth sufficient for the goal of preference training
to turn into subject quality.

The executor: Opus 5 (the internal name of the model `claude-opus-5`), the default mode of
the session, without an override.

## Part 1. Predictions about the accessibility of the product path

**P1. The product step of continued preference training will refuse an outside host.**
The public constructor `11.DPO/DpoTrainer.cs:419-443` sets
`_mutationAdmission = null` (line 440). The issue of the permission to change the weights
happens in `AcquireMutationPermit` (lines 1340-1347), where in the absence
of a permission `DpoMutationAdmissionException` is thrown with the code
`DPO_TRAINER_MUTATION_ADMISSION_CAPABILITY_REQUIRED`
(`11.DPO/DpoMutationAdmissionCapability.cs:22-23`). I predict: a call of
`StepVector` on such a trainer will give exactly this exception and exactly this code, and not
one weight will change.

**P2. The issue of the server permission is closed at the level of compilation.** The only
factory `ServerOwnedLegalTrainingTeacherAdmissionAuthority.Issue` is declared
`internal` (`14.ContinuousLearning/Core/ServerOwnedLegalTrainingTeacherAdmissionAuthority.cs:1149`
and `:1183`), and only these are declared the friend assemblies of `ContinuousLearning`:
`42.ProjectWikiDomain`, `27.TranslationDomain`, `TrainableRouter` and
`LlmFromScratch.Tests` (`14.ContinuousLearning/ContinuousLearning.csproj:19-29`).
I predict: a trial compilation of an access to this factory from my assembly will give
a compiler error about inaccessibility (I expect `CS0122`), and this will be a measurement and
not a reading of the code. The hundredth experiment honestly recorded that it had established the inaccessibility
only by reading; it is exactly this weakness that I close.

**P3. The other links of the chain are closed too.** `DpoTrainer.CreateForProjectLora`
(`11.DPO/DpoTrainer.cs:478`), `DpoProjectLoraRecipient.Capture` (line 213),
`DpoExecutionProfile.Capture` (line 134) are declared `internal`. I predict
errors of inaccessibility on each of the three.

**P4. The product SCORING of the training goal is open and will be executed.** `EvaluateMany`
(`11.DPO/DpoTrainer.cs:850-894`) does not take a permission to change the weights and is not
part of the publication. I predict: the call will pass and return numbers, that is,
the indicators of the training goal in this experiment will be computed by PRODUCT code and not
by my copy.

**P5. The exact material of a pair cannot be assembled from outside.** The constructor of
`DpoExactPairMaterial` is private (`11.DPO/Models/DpoExactPairMaterial.cs:30`),
`CreateBatch` and `CaptureAndValidate` are `internal` (lines 64 and 94), and with an exact
version of the material the field `ExactMaterial` must be non-empty. I predict:
the only open product path is the public
`LogicalDpoPreparedBatchMaterializer.Prepare`
(`18.CapabilityTraining/LogicalDpoPreparedBatchMaterializer.cs:14-21`), explicitly
declared "for limited experimental runs", and it will pull into the build
`00.Core` and `21.AgentInfrastructure`.

**P6. The build of the host with this dependency will pass** and will fit into the limit of six hundred
seconds from the passport.

## Part 2. Predictions of exact numbers at the start

**P7. At checkpoint zero the product scoring will return EXACTLY zeros and ln2.**
The policy and the reference are restored from one and the same file of weights, so their
forward passes are equal bit for bit, so
`ChosenReward = 0,1 · (polChosen − refChosen) = 0` and the same for the rejected
answer. Hence `RewardMargin = 0`. The loss with a zero margin is computed as
`ExactObjective` (`11.DPO/DpoTrainer.cs:1265-1272`): `tail = exp(0) = 1`,
`loss = max(0, 0) + log(1 + 1) = 0,6931472`. The correctness of a pair is computed as
`margin > 0 ? 1 : 0` (line 878), with an exact zero this is zero. In all I predict:
Loss = 0,6931472; ChosenReward = 0; RejectedReward = 0; RewardMargin = 0;
Accuracy = 0.

**P8. The version of the goal will be `response-sum-softplus-signal-weighted-v3`**
(`11.DPO/Models/DpoExactPairMaterial.cs:22`), because the material is exact.

**P9. The first gradient has exact multipliers.** The derivative of the goal with a zero
margin is the branch `margin >= 0`: `−tail/(1+tail) = −0,5`. The weight of a pair:
`totalWeight = max(1e-6; 1 + 1) = 2`, so `vectorWeight = 0,5`
(lines 958-965). The density of the training vector with an empty vector equals one
(`VectorSignal`, lines 1290-1296), so `scaledWeight = 0,5`. Hence
`gradMargin = −0,5 · 0,5 = −0,25`, and into the backward pass will go
`gradMargin · beta = −0,025` for the preferred answer and `+0,025` for
the rejected one (lines 1021-1024, `beta = 0,1` is line 334).

## Part 3. Predictions about the budget

**P10. There will be exactly 800 forward passes of the training and exactly 400 backward ones.** Each
update has two pairs; each pair has two forward passes of the reference and two
forward passes of the policy (lines 988-1008) and two backward ones (lines 1021-1024).
In all 100 × 2 × 4 = 800 and 100 × 2 × 2 = 400: exactly the limits of the passport.

**P11. The memory of the answers of the reference will not reduce the budget.** The public constructor creates
it with a capacity of zero (`11.DPO/DpoTrainer.cs:433`), therefore the reference is recomputed at
each update. I predict: not a single hit in this memory.

**P12. There will be exactly 20 and 20 readings:** five checkpoints (0, 10, 25, 50, 100),
in each four greedy generations of one new token each and four scoring
passes.

**P13. The step of the updater will grow from 400 exactly to 500:** one call of `AdamW.Step` per
update, the counter grows in `04.TrainingLoop/Optimizers/AdamW.cs:72`.

## Part 4. Predictions about the size of the change of the weights

**P14. The bias corrections of the moments are practically equal to one from the first step.**
`bc1 = 1 − 0,9^401 ≈ 1 − 4,5·10⁻¹⁹`, `bc2 = 1 − 0,95^401 ≈ 1 − 1,2·10⁻⁹`
(lines 74-75). So the corrected moments equal the moments themselves, and
there will be no "warm-up" of the first steps because of the corrections.

**P15. The weight decay will give an exact multiplier.** At each step each trainable
weight is multiplied by `1 − lr · wd = 1 − 10⁻⁵ · 0,01 = 1 − 10⁻⁷`
(`AdamW.cs:103`, `DefaultWeightDecay = 0,01` is `DpoTrainer.cs:381`). Over a hundred steps
the multiplier is `(1 − 10⁻⁷)^100 = 0,999990000`, that is, a compression by 1.0·10⁻⁵ of
the size of the weight. This is the only change that would have happened even with a strictly
zero gradient.

**P16. The accumulated shift per coordinate will be of the order of 1·10⁻³.** The step
of the updater per coordinate equals `lr · mHat/(sqrt(vHat) + eps)` (line 106); with
a stable sign of the gradient this tends to `lr = 10⁻⁵`. Over 100 steps it is about
10⁻³. **This is four times LESS than the dose of the hundredth experiment** (four steps at a rate of
10⁻³ give 4·10⁻³). The main consequence: the assigned budget is weaker than the predecessor's budget, which
already did not change a single subject answer.

**P17. The inherited first moment pulls the first steps in the old direction.** The moments
are carried over from step 400, which was reached under another training goal (the common start was
prepared with the ordinary next-token training step, not with preferences).
The influence of the inherited moment falls as `0,9^k`: below ten per cent after
22 steps, below one per cent after 44. I predict that this is seen as
a disproportionately small or even reverse change of the margin at the first
updates.

## Part 5. The main subject prediction

**P18. Not one of the four subject answers will change at any of the five
checkpoints.** The mechanism: to flip the answer on the training row "4-9",
a gap of the logits of about 0.17 must be closed (the measurement of the hundredth experiment: "plus" 4.5932
against "minus" 4.4211). The accumulated per-coordinate shift of 10⁻³ on the trainable
adapters of rank 4 gives a change of a logit one or two orders of magnitude smaller than the required one.
For the examination row "8-3" the gap is even larger: the needed "plus" stands there
only fourth.

**P19. The correctness: 2 of 4 at point 0 and 2 of 4 at point 100.** The threshold of degeneration
is 2 of 4: the trivial rule "always answer plus" gives just as much, because
the references of the panel are plus, minus, plus, minus. **I declare the indicator degenerate
IN ADVANCE, before the run.**

**P20. The retention 1 of 2 and the generalisation 1 of 2 at all five points.** The threshold
of degeneration in both cases is 1 of 2. **Both indicators I also declare degenerate
in advance.**

## Part 6. The prediction about the training goal, and the answer of the card

**P21. The preference loss will decrease monotonically from 0.6931472.** The point estimate
of the decrease by the hundredth update is 0.02; the range that I admit in advance is
0.003…0.08. The margin is deliberately wide: this is the main unknown of the experiment.

**P22. The preference margin will become positive, and the product correctness of a pair
will grow from 0 to 1.** The reward of the preferred answer will become positive,
of the rejected one negative.

**P23. The answer of the card about the sufficiency of the budget is a SPLIT one:** a hundred updates
at a rate of one hundred-thousandth are sufficient for the training goal to pass its threshold
(the preference margin will become positive) and NOT sufficient for even
one subject answer to change. If this comes true, the measured boundary of the sufficiency
of the budget lies not between "few steps" and "many steps" but between two different
axes: the internal goal of the preferences and the subject quality.

**P24. The additional price of the second fifty steps will not pay off in subject terms.**
Arm A (the snapshot at 50) and arm B (the continuation to 100) will give identical
subject answers; the difference will be only in the loss and the preference margin.

## Part 7. Predictions about the fingerprints

**P25. The reading will not change any of the three markers**: the fingerprint of the trainable
weights, the fingerprint of the moments, the step of the updater. The training will change all three.

**P26. The frozen weights will not change over the whole run.** `ApplyOptimizer` gives
the updater only the parameters with a permitted gradient
(`11.DPO/DpoTrainer.cs:1352-1354`), the others are unreachable for the step.

## What this prediction does NOT claim

- It does not claim that a hundred updates at another learning rate are also
  insufficient: the rate is set here by the passport.
- It does not claim to know why the loss decreased by that much: the range 0.003…0.08 is
  an admission of ignorance and not a calculation.
- It does not claim anything about other subject topics except the sign of the result
  of an integer difference in C#.
- It does not claim that the product path of preference training is unreachable in
  principle: it is reachable from the friend assemblies of the product but not from an outside
  host of the experiment.
