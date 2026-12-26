# E-SFT-RESPONSE-MASK: the candidate: the overload is ready, but its benefit on this start is not shown

The status: a candidate for a decision of Luba. The product code is not changed by this experiment. The ground is `report.md` and the raw data next to it.

## What must not be done

The mask must not be transferred into the product training function on the basis of the result of this measurement. The overload is correct and checked, but the measured change is **negative**: on the exam the margin fell on three tasks of four (−0.0133, −0.0139, −0.0007), and the NLL of the answer on the training rows grew slightly (0.000156 → 0.000159 and 0.000160 → 0.000164). There is no resource gain: the allocations differ by 0.1%, because the graph of the forward and backward pass is identical.

## Why it came out this way

The common trained start is already saturated **with respect to the answer**: both rows are reproduced exactly, the NLL is about 0.00016, the average rank of the reference is 1. The mask removes the contribution of the question from the function, and after this arm B has almost no gradient left: the value of the function is 0.000042 against 0.006104 in arm A. Two updates on such a gradient carry mainly the imported moment of the optimizer of step 1000, therefore the result shifts in the worse direction and not in the better one. That is, the experiment measured not the uselessness of the mask but **the unfitness of a saturated start for checking it**.

## The exact next step

1. The same only factor, but on a start **not** saturated with respect to the answer: a common start of the same family with a smaller number of preparation steps, where the NLL of the answer is noticeably larger than zero and the exact answer is not reached yet. Then the masked arm will have a nonzero gradient, and the comparison will become meaningful.
2. Or the same start, but with a larger number of lessons assigned in advance by the author of the card: two updates on a saturated start are indistinguishable by construction.
3. In both cases keep the same denominator, the same carrier, the same panel and the same order of the lessons; it is forbidden to choose the number of steps based on the result.

## What is already proved and fit for reuse

- The overload with the mask: all the original checks, the counters, the clipping of the norm, the checks of finiteness and the clearing of the gradients are preserved; the order of the computations of the cross entropy is native word for word; the denominator T−1 is unchanged; the zero rows remain in the graph, the prefix of the question goes on feeding the attention.
- The byte boundary of the answer: the spans of the tokens are concatenated into the original string byte for byte, there is no crossing of the boundary, the refusal `MASK_BOUNDARY_CROSSING` is provided for and was not needed.
- The research assessment: a word-for-word copy of the native one with the only edit of an address; all the pins, the checks of the candidate, the flags without a gradient and the check that the state is unchanged are preserved.
- The common trained start of the family `h512-dt-joint` is restored exactly into both arms together with the state of the optimizer of step 1000: this is the mechanism that saves 1000 steps for each next card.
