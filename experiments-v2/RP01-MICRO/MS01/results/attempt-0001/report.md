# E-SFT-RESPONSE-MASK: the answer mask and a real gradient over the answer

The domain: the documentation of code (an explanation of the returned value of a method and of the order of the arguments), the material is the laboratory specification simulation.
The executor: Claude Opus 5 (the default model of the session, without an override). The checker: the check was not performed.

execution_status: COMPLETED. The only entry went through entirely: the build of A, the build of B, the freezing of the inputs, arm A, arm B, the summary, all with the exit code 0. The actual budget matched the assigned core: 2 updates, 2 passes forward and 2 backward per arm, 4 diagnostic readings each, 2 states of the assessment each (8 assessments of the likelihood and 4 generations in each), that is, 32 paired assessments and 16 generations per pair of arms. **There are zero common updates and common readings here**: the trained start is read from the published common set of the family `h512-dt-joint`.

learning_validity: VALID_FOR_NAMED_UNIT. The trainable unit is a policy on the root `rp01-csharp-small/v1` with q/v adapters; the lesson goes through the real chain `ProductionSupervisedTrainingStepExecutor` → `Trainer` → the forward pass → the cross entropy and the backward pass → the clipping of the norm → the native AdamW step → the check of finiteness. The common start is restored **exactly**: the weights are loaded after the ordinary construction and check of the root, the snapshot of the generator is restored by the identity of the topology and of the configuration of the adapters, the state of the optimizer of the training with a teacher is imported by the key bindings and confirmed by step **1000**. The initial panels of the arms matched byte for byte: on the training rows 33 of 33 right tokens, an exact answer, the average rank of the reference 1, the NLL 0.000156 and 0.000160; on the exam all four margins matched to the fifth digit. This obligatory condition "A0 = B0 = a qualified S0" is fulfilled.

hypothesis_status: NOT_SUPPORTED_IN_VALID_COMPARISON. The mechanism of the mask works exactly as intended, but on this start it **did not give** a measurable gain on any axis and slightly worsened the margins of the exam.

The sources: the card `docs/plans/replanning-possible-diffs/experimets/cards/E-SFT-RESPONSE-MASK.md`; the contract of the common starts `experimets/33-shared-learned-starts.md` and `reconciliation/shared-learned-starts-2026-10-21.json`; the common set `experiments-v2/RP01-MICRO/_shared-learned-starts/h512-dt-joint/v1` (the status COMPLETE, the training is recognised as having taken place, both rows are acquired); the copy of the logic `35.ExperimentsV2/Experiments/Rp01Micro/MS01` (101 source files, three libraries, 27 ready assemblies as a binary boundary, the pin of the sources `ab583032…`: the current bytes matched it byte for byte); the raw ones are `A/metrics.json`, `B/metrics.json`, `pair-summary.json`, per state `evaluation/<state>/evaluation-receipt.json` with separate files of each assessment and each generation, the checkpoints of the arms, the logs.

## What was changed

The only factor is the weights of the shifted targets in the training function. Arm A: all targets weigh 1 (the original method). Arm B: the targets of the question and of the line feed weigh 0, the targets of the answer weigh 1, according to the byte boundaries computed from the exact spans of the tokens. There is no normalisation by the number of the targets of the answer: the denominator is one and the same in both arms, T−1 = 124.

An overload `TrainSupervisedNextTokenStepMasked` is added to the copy of the trainer, with all the original checks, counters, the clipping, the checks of finiteness and the clearing of the gradients preserved; the order of the computations of the cross entropy repeats the native one word for word (the maximum, the logarithm of the sum of exponentials, the logarithm of the probability of the target), the multiplier of each position is the same quantity `вес/(T−1)` (weight/(T−1)) multiplied by the mask. The zero rows are not deleted from the graph, therefore the prefix of the question goes on feeding the attention. The copies of the trainer in the arms are **identical byte for byte**: the factor is implemented at the call site: arm A calls the original method, arm B the overload. A narrow `ExecuteMasked` is added to the copy of the executor, the original `Execute` is preserved.

The assessment is performed by the added `EvaluateResearch`, a word-for-word copy of the native assessment with the only admitted edit of an address: the root is only the assigned one, the arm is A or B, the state is A0/A1/B0/B1, the candidate must lie in the checkpoints of the same arm. All the original checks are preserved: the pin of the panel, the pin of the candidate and the full typed check of the checkpoint, the materialisation and the capture of the exact material, the removal of the gradient flags, the accounting of issued and completed calls, the check that the state is unchanged and the obligatory receipt. The native assessment did not change.

## What it was checked on

Two training lessons D-T1 and D-T2 (one and the same method signature with a reversed order of the subtraction), the common carrier is the joint identifiers `вопрос + перевод строки + ответ` (question + line feed + answer), 125 tokens each, the boundary of the answer at the 148th byte, 33 target positions of the answer each. No token crosses the boundary. The exam is four close transfers D1–D4; the reference is passed neither into the training nor to the classifier or the assessor.

## What came out

The diagnostic panel on the training rows (teacher-forced, only the positions of the answer):

| Row | A before | A after | B before | B after |
|---|---|---|---|---|
| D-T1, NLL of the answer | 0.000156 | **0.000156** | 0.000156 | **0.000159** |
| D-T2, NLL of the answer | 0.000160 | **0.000160** | 0.000160 | **0.000164** |
| Right tokens, exact answer, rank | 33/33, yes, 1 | 33/33, yes, 1 | 33/33, yes, 1 | 33/33, yes, 1 |

The value of the training function itself (the targets are different, they are not subject to a direct comparison and are given as evidence that the factor works): A 0.006104 and 0.006108; B 0.000042 and 0.000043 with the same denominator of 124. The difference is approximately 145 times: the contribution of the question is really removed from the function.

The exam, the normalised margin (positive = the right answer is preferred):

| Task | A0 | A1 | change of A | B0 | B1 | change of B |
|---|---:|---:|---:|---:|---:|---:|
| D1 | 0,02023 | 0,02803 | **+0,0078** | 0,02023 | 0,00697 | **−0,0133** |
| D2 | 0,27227 | 0,27520 | +0,0029 | 0,27227 | 0,27153 | −0,0007 |
| D3 | 0,15474 | 0,16323 | **+0,0085** | 0,15474 | 0,14083 | **−0,0139** |
| D4 | −0,20064 | −0,19882 | +0,0018 | −0,20064 | −0,19511 | +0,0055 |
| Right directions of 4 | 3 | 3 | 0 | 3 | 3 | 0 |

Free generation: in all four states all 16 answers are incoherent text, not one usable answer and not one clean reversal of the order of the arguments. This is not a refusal and not an empty answer; the raw answers are saved next to it. The model reproduces two learned answers with a forced feed of the prefix, but it is not able to write them freely; the card explicitly forbids inferring mastery of the task from these indicators.

The costs: two lessons of A took 6 047.3 ms and 1 163 482 488 bytes of allocations; those of B 5 707.6 ms and 1 162 231 592 bytes. The peak of the working set of the process is 831 016 960 bytes for A, 848 408 576 bytes for B. The state did not change during the assessment in each of the four states (`stateUnchanged = true`), calls of the optimizer, external teachers and external assessors are zero.

## The gains and the deteriorations

There is no gain on any axis, and this is a measured result and not a failure. The mask does exactly what is stated: the contribution of the question disappears from the training function (0.0061 → 0.000042). But the common start is already trained to an almost zero error **on the answer**, therefore after the masking arm B has almost no gradient left: its two updates carry mainly the imported moment of the optimizer, and on the exam the margin falls on three tasks of four (−0.0133, −0.0139, −0.0007), and the NLL of the answer on the training rows grows slightly. Arm A goes on learning on the question, and its margins grow a little on all four tasks, although the direction of the answer does not change anywhere: 3 right of 4 in all four states.

There is no resource gain either, and it was not expected: the allocations differ by 1 250 896 bytes (0.1%), because the graph of the forward and backward pass is one and the same in both arms: as the card demands, the zero rows are not deleted from it. The difference of the time, 339.7 ms (5.6%), with an identical structure of the work remains an observation of one run and not a proved speed-up.

A separate deterioration not connected with the factor: task D4 is wrong in all four states (the margin is negative): the model prefers the reversed order on `int Diff(int left,int right)=>right-left;`. This is a property of the start and not a consequence of the mask.

## The limit of the conclusion and the candidate of a change

One A/B, one fresh process per arm, without a warm-up, repetitions and a rearrangement of the order. The measurement proves: the overload with the mask is correct and removes the contribution of the question from the training function with an unchanged denominator, graph and prefix of the attention. The measurement does **not** prove the benefit of the mask: on a start already saturated with respect to the answer two updates are not enough for the mask to show itself, and the measured change of the margins is negative. The measurement does **not** assess free generation (it is unreadable here in all the states), a generalisation beyond the four close transfers and the stability of the time costs.

The candidate of the change is deliberately **not** an edit of the product training function based on the result of this measurement: the right overload exists and is checked, but its benefit at this budget is not shown. The exact next step: the same factor on a start **not** saturated with respect to the answer (for example after a smaller number of common steps), or with a larger number of lessons, so that the masked arm has a nonzero gradient. The details are in `candidate.md` next to this report. The product code did not change; no new runs were performed for the sake of the report.
