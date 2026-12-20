# The experiment "a close error against an outside one" (passport P04-PRIMARY-01): the plausibility of the bad answer did not improve the training

The domain: the sign of the result of an integer difference in C#. The executor: Claude Opus 5 (the platform reports the name `claude-opus-5`), the mode of a bounded executor.
The checker: was not performed; the independent check by the code is made by the parent architect.
execution_status: COMPLETED.
learning_validity: VALID_FOR_NAMED_UNIT; the unit is the real preference trainer `11.DPO/DpoTrainer.cs::StepVector`; the raw evidence "before/after" is `before.json` and `after.json` next to this file.
hypothesis_status: NOT_SUPPORTED_IN_VALID_COMPARISON: the comparison is fit, but the hypothesis was not confirmed on the assigned subject axes.
The sources: the passport of the experiment `docs/plans/replanning-possible-diffs/experimets/cards/P04-preference-contrast.md`; the raw files `before.json`, `arms.json`, `after.json`, `metrics.json`, `status.json`, `build.log`, `run.log`; the command of the start `pwsh -NoProfile -File .../P0401/Run-Experiment.ps1`.

## What was changed

One single question was checked: does it matter how **plausible** the bad answer is. The model is shown a pair "good answer / bad answer", and it shifts the weights so that the good one becomes more probable than the bad one. The question: will it learn better if the bad answer is a close, deceptive error and not obvious nonsense?

The only differing factor is the **rejected answer**:

- arm A: the rejected answer is `x` in both pairs: an outside character, an obviously irrelevant error;
- arm B: the rejected answer is the opposite sign (`-` where `+` is right, and the other way round): a close, plausible error.

Everything else matches: the prompts, the preferred answers, the starting weights, the moments and the counter of the optimizer, the generator of random numbers, the separate frozen reference model, the number of updates, the order of the pairs, the training vector and the whole reading panel.

The native path of the product was reproduced without a substitution: the preparation of exact pairs is `18.CapabilityTraining/LogicalDpoPreparedBatchMaterializer.cs`, the training itself `11.DPO/DpoTrainer.cs::StepVector`. The product code and the product tests did not change by a single byte. The only added file is the bridge of the experiment `P0401/src/P0401AdmissionBridge.cs`: it is needed because the real preference trainer does not issue a permission to change the weights to itself, and the server door of the admission is visible only to its own assemblies. The bridge goes through exactly the same path of the admission as a regular product run and does not bypass anything.

**The proof of one factor (byte by byte).** The prompt takes 21 characters, the answer exactly 1 character. Between the arms exactly one position diverges, number 21, that is, the answer itself: the character number 120 (`x`) in arm A against 45 (`-`) and 43 (`+`) in arm B. The preferred side, all four masks and the training vector matched byte for byte. The first distinguishing scored character exists in both pairs of both arms: it is the one that stands at position 21.

## What it was checked on

The training rows are taken from the bytes of the donor `data.source.jsonl`: "C# result sign: 9-4 =" → `+` and "C# result sign: 4-9 =" → `-`. The examination ones: "C# result sign: 8-3 =" → `+` and "C# result sign: 3-8 =" → `-`. The reference of the right answer is computed by an ordinary integer difference, independently of the model, and is not passed into the generation. The training rows are measured separately as retention, this is not a held-out sample.

The start is the common saved set `_shared-learned-starts/h64-rms-row/v1`. All six inputs are compared by the fingerprints before the first access to the model; the fingerprint of the weights matched the one declared in the passport. The moments and the step counter of the optimizer from the set are restored in both arms: the counter 0 → 400 in each. The reference model is a separate unchangeable copy of the original start, its own one for each arm; after the training its fingerprint did not change.

**The control of the harness is passed.** A pair in which the good and the bad answer are identical was rejected inside the preparation of the material with the code `DPO_EXACT_MATERIAL_INVALID`, before any access to the optimizer. The package was not created and was not added to the main updates. The check lives in `11.DPO/Models/DpoExactPairMaterial.cs` and fires twice: by a comparison of the strings before the encoding and by a comparison of the numbers of the characters after the encoding.

**The budget: the plan and the fact matched completely.** The numbers of the forward and backward passes are not estimated by a formula: the trainer itself counted them through the regular observation of the phases.

| Item of the budget | Plan | Fact |
|---|---:|---:|
| Calls of the training step (2 pairs each) | 8 | 8 |
| Applications of the optimizer | 8 | 8 |
| Presentations of pairs | 16 | 16 |
| Forward passes of the training | no more than 64 | 64 |
| Backward passes of the training | no more than 32 | 32 |
| Generations of 1 character each | 16 | 16 |
| Scoring forward passes | 16 | 16 |

No superfluous operations were performed. The time of the run is 12.4 s with a limit of 1200 s; the build fitted into the limit of 600 s (the first full build took about 4.5 minutes).

## What came out

| Indicator, unit and scope | A before | A after | B before | B after | Change and meaning |
|---|---:|---:|---:|---:|---|
| Share of right answers of the panel (4 rows, the reference is the arithmetic) | 0.50 | 0.50 | 0.50 | 0.50 | Did not move in either arm: over 4 updates not one answer changed |
| Reward margin relative to the reference, average over 2 training pairs | 0 | 0.001858 | 0 | 0.000711 | Arm A went 2.6 times farther from the reference than arm B |
| Share of pairs where the good answer is more probable than the bad one | 1.00 | 1.00 | 0.50 | 0.50 | Not comparable between the arms: the bad answers are different by the design of the experiment |
| Share of pairs with an improvement relative to the reference | 0 | 1.00 | 0 | 1.00 | Both pairs of both arms improved relative to the reference |
| Examination rows where the right sign is more probable than the opposite one | 1 of 2 | 1 of 2 | 1 of 2 | 1 of 2 | Did not move |
| Largest absolute shift of a weight | — | 0.00004214 | — | 0.00004079 | Both arms really learned; the shift of A is slightly larger |
| Largest relative shift of a weight | — | 0.0189 | — | 0.0255 | By the relative measure arm B went farther |
| Arrays of weights that shifted | — | 4 of 4 | — | 4 of 4 | The training touched all the permitted adapters |

The actual answers of the panel (identical in both arms both before and after): "9-4" → `+` (right), "4-9" → `+` (the reference is `-`, wrong), "8-3" → `-` (the reference is `+`, wrong), "3-8" → `-` (right).

The cost of the transition of the training: A = 2078 ms, B = 1890 ms, B − A = −188 ms. This is one observation without a control of the order of starting, the causality of the difference is not established. The total time is 12.4 s, the processor time 2.375 s, the peak of the memory of the process 68.17 MB. The model: 1 block, 16 arrays of weights, of them 4 trainable and 12 frozen. The levels Unit/Flow are not involved: the experiment calls the trainer directly.

### Trap 1: to which state each number refers

The independent audit of 27.10.2026 pointed out that in `11.DPO/DpoTrainer.cs` the reward margin is computed on the current weights approximately at lines 971–993, and the optimizer is applied below, approximately at 1000–1021. This is read and confirmed. So the last record of the indicators of the trainer describes the state **before** the last update.

How important this is numerically:

| Arm | Last record of the trainer (describes the state after 3 updates) | Taken separately on the published weights (after 4 updates) | Understatement |
|---|---:|---:|---:|
| A | 0.001246 | 0.001858 | by 33 % |
| B | 0.000470 | 0.000711 | by 34 % |

That is, if the last number of the trainer is taken as the result, the effect will be understated by a third. Therefore the final readings are taken separately: these are the 16 generations and 16 scoring passes permitted by the passport.

These final numbers, computed on their own, are not another quantity but a continuation of the same one. The series of the trainer for arm A grows by steps 0.000282 → 0.000430 → 0.000534; the next step of about 0.00061 gives 0.00186: 0.001858 is measured. For arm B the steps are 0.000101 → 0.000162 → 0.000207; a continuation gives about 0.00071: 0.000711 is measured. The match confirms that the very same quantity is computed.

### Trap 2: three different quantities that must not be mixed

The field "accuracy" in the indicators of the trainer (`Accuracy`) computes the share of pairs with a positive margin **relative to the reference model**. In the source code a comment "fraction where chosen > rejected" stands next to it: it is misleading. This is neither the one nor the other: it is not "the good answer is more probable than the bad one" and not "the share of right answers".

How important this is here: beginning with the second update the field "accuracy" equals **1.0 in both arms**. Read as "the model answers right", it would look like a hundred per cent success. In fact the share of right answers remained 0.50 and did not move once.

Therefore in `metrics.json` and in this report three different quantities are separated under different names:

1. **The share of improvement relative to the reference**: what the field "accuracy" computes. At the start it equals zero by definition: the trained model and the reference are the same weights, the margin is exactly 0, and the condition "strictly greater than zero" is not fulfilled. After the training it is 1.00 in both arms.
2. **The share of pairs where the good answer is really more probable than the bad one** in the model itself, without any reference. A: 1.00 both before and after. B: 0.50 both before and after: the model still considers `+` more probable than `-` for "4-9 =". These two numbers **must not be compared between the arms**: the bad answers in the arms are different by design, and the outside character `x` is improbable from the beginning.
3. **The share of actually right answers** by the arithmetic reference: 0.50 in both arms, before and after, without changes.

## The gains and the deteriorations

There is a measured gain, but it is in **arm A** and not in the arm that the hypothesis assumed: by the own measure of preference training, the reward margin relative to the reference, the irrelevant bad answer shifted the model 2.6 times farther over the same four updates. By the relative shift of the weights, on the contrary, arm B went farther (0.0255 against 0.0189): this is the opposite direction by another measure, and this experiment does not allow one of them to be discarded.

No deteriorations are recorded in either arm: not one right answer became wrong, the loss on the right sign of the training rows practically did not change (in arm A on the row "9-4" it even decreased slightly, from 1.347864 to 1.347579).

There is no advance on the subject topic in either arm: over four updates the share of right answers did not move. This is expected with such a tiny dose and by itself is not a negative result on the subject axis: the dose is simply too small to move this axis.

## The limit of the conclusion and the candidate of a change

**What the measurement proves.** In a fit training comparison, where exactly one character of the rejected answer differs, a close plausible error **did not teach better** than an irrelevant one: neither by the share of right answers, nor by the strength of the preference, nor in the examination. By the own measure of preference training there is a difference, and it is in favour of the irrelevant error. The hypothesis of the passport was not confirmed; this is a normal and valuable result.

**What the measurement does not prove.**

- It does not prove a generalisation: one domain, one model with 64 hidden values, two arms, four updates each, one seed, one run. The stability of the effect was not checked.
- It does not explain the cause of the difference of the margin. A plausible guess, that it is cheaper to push down the already almost impossible character `x` than to push down the strong rival `-`, **was not checked** here and remains a guess.
- It was not checked by an independent control by finite differences: it would have required passes beyond the exact budget of the passport.
- The equality "the sum over the answer = the logarithmic probability of one character" follows from the fact that the answer takes exactly one character (checked by the material) and from the causal mask; it was not measured by a separate pass, but it is indirectly confirmed by the match with the series of numbers of the trainer itself (see above).
- It does not prove that four updates are at all able to move the subject accuracy: neither arm moved it.

**A divergence of the passport and the implementation (recorded, not corrected).** The passport names a weight decay of 0 and a clipping of the gradient norm of 1. The real preference trainer rigidly sets a decay of 0.01 and does not clip the gradient norm at all. The other parameters matched: the margin coefficient 0.1, the learning rate 0.00001, AdamW 0.9 / 0.95 / 0.00000001. The divergence acts on both arms identically, therefore the single factor is preserved and the comparison remains fit. The product code did not change: this is an addressed shortcoming of the passport for the author of the card and not a defect of the experiment.

**The candidate of a change for a decision of Luba.** The original method is `11.DPO/DpoTrainer.cs::StepVectorCore`. The proposed edit: rename the field `Accuracy` in `DpoMetrics` or supply it with an explicit name of the kind `ImprovementVersusReferenceShare`, and replace the misleading comment "fraction where chosen > rejected" in `11.DPO/Models/DpoMetrics.cs` with an exact description. Additionally: give out together with the indicators a mark "these numbers describe the state before the application of the optimizer of this step". Both edits are documenting ones, they do not change the behaviour of the training. The main code does not change automatically; the decision is Luba's.

**Not performed within this work order.** The passport demands that at an ordinary completion one short record of the candidate be added to `docs/plans/replanning-possible-diffs/required-changes.md`. The work order of the executor limited the writing to the directory of the experiment, therefore this record is not made and is passed to the parent as a remainder.
