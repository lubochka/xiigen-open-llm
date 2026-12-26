# The experiment "the answer mask and a real gradient over the answer" (card E-SFT-RESPONSE-MASK, number 19) is performed: the mechanism works, but its benefit on this start is not shown

**What this was.** The domain is the documentation of code: the model explains what a method returns and in what order the arguments go. In training with a teacher the model is penalised for **all** the predicted tokens, including the question itself, which it must not rewrite. One factor was checked: to zero the weight of the question and train only on the answer. Arm A is the original logic (all targets weigh 1); arm B is the same logic, but the targets of the question and of the line feed weigh 0, the targets of the answer weigh 1. The denominator, the carrier, the order of the lessons and everything else are identical.

**The main difference from the previous cards.** The trained start was **not trained anew** here: it is read from the common set of the family `h512-dt-joint`, which I had published before this. There are **zero** common updates in this experiment: exactly the reuse that you spoke about. The start is restored exactly into both arms together with the state of the optimizer of step 1000, and the initial panels of the arms matched byte for byte.

**The factor really worked.** The value of the training function with the same denominator: arm A 0.0061, arm B **0.000042**, that is, 145 times less. The contribution of the question is removed from the training, as intended.

**The result (four close tasks of the exam, the normalised margin; positive = the right answer is preferred).**

| Task | A before → after | change of A | B before → after | change of B |
|---|---|---:|---|---:|
| D1 | 0,0202 → 0,0280 | **+0,0078** | 0,0202 → 0,0070 | **−0,0133** |
| D2 | 0,2723 → 0,2752 | +0,0029 | 0,2723 → 0,2715 | −0,0007 |
| D3 | 0,1547 → 0,1632 | **+0,0085** | 0,1547 → 0,1408 | **−0,0139** |
| D4 | −0,2006 → −0,1988 | +0,0018 | −0,2006 → −0,1951 | +0,0055 |
| Right directions of 4 | 3 → 3 | 0 | 3 → 3 | 0 |

On the training rows themselves: in A the accuracy of the answer and the NLL did not change (0.000156 and 0.000160), in B the NLL grew slightly (0.000159 and 0.000164). Both rows are reproduced exactly in all the states, 33 of 33 tokens, the rank of the reference is 1.

**The conclusion, and it is negative for the factor.** The mask is correct, but **there is no benefit on this start**: the margin fell on three tasks of four, the NLL of the answer grew slightly, there is no resource gain (the allocations of memory differ by 0.1%, because the graph of the pass is the same: as the card demands, the zero rows are not deleted from it).

**Why it is so, in substance.** The common start is already saturated **with respect to the answer**: both rows are reproduced ideally, the NLL is about 0.00016. The mask removes the contribution of the question, and after this arm B has almost no gradient left at all. Two updates on such a gradient carry mainly the imported moment of the optimizer, therefore the shift came out in the worse direction. That is, the experiment measured not the uselessness of the mask but **the unfitness of a saturated start for checking it**. This is a useful result: it closes the question by a measurement and says what the next measurement must be like.

**An honest boundary that is important to know.** Free generation in all four states is incoherent text, not one usable answer. The model reproduces two learned answers with a forced feed of the prefix, but it is not able to write them freely. All 16 raw answers are saved; the card explicitly forbids inferring mastery of the task from these indicators. Separately: task D4 is wrong in all the states: this is a property of the start and not a consequence of the mask.

**Three statuses separately:** the execution is COMPLETED (the build, the freezing of the inputs, both arms, the summary, all with the exit code 0; the budget matched exactly: 2 updates, 2 passes forward and backward, 4 diagnostic readings, 2 states of the assessment each, 32 paired assessments and 16 generations per pair, **0 common updates**); the validity of the training is VALID_FOR_NAMED_UNIT (the start is restored exactly, the optimizer is continued from step 1000, the panels of the arms before the intervention are equal byte for byte, the lessons went through the real chain of the training); the hypothesis is NOT_SUPPORTED_IN_VALID_COMPARISON.

**What I propose next** (transfer nothing into the product): the same factor on a start **not** saturated with respect to the answer, or with a larger number of lessons assigned in advance: then the masked arm will have a nonzero gradient and the comparison will become meaningful. The number of steps must not be chosen based on the result.

**What is written to the disk** (`experiments-v2/RP01-MICRO/MS01/results/attempt-0001`): the technical report, the candidate, this report, the passport of the research, the frozen inputs with the exact identifiers of the tokens and the mask, per arm the metrics, the receipts of the lessons, the checkpoints (the initial one, the one after the first lesson, the final one with the state of the optimizer and of the generator), per state the receipt of the assessment with each assessment and each raw answer as a separate file, and the common summary of the pair. The common trained start is in `_shared-learned-starts/h512-dt-joint/v1`. I did not touch the card, other experiments and the product code.

**The next.** According to the index, the next experiment is "preserving the moments of the optimizer between two lessons" (E-SFT-MOMENT-CONTINUITY, number 20): it consumes **the same** common start and does not pay for the training anew. Say "go on" and I will go.
