# N61 / LC-REF-CACHE: the candidate of the transfer: do not compute the score of the frozen reference twice

The status: a candidate for a decision of Luba. The product code is not changed by this experiment. The ground is `report.md` and the raw data next to it.

## What exactly to correct

The file: `11.DPO/DpoTrainer.cs`, the method `StepVectorCore`, two calls of the scoring of the frozen reference (in the pinned copy lines 879 and 882).

Add a limited cache of the scores of the reference within one instance of the trainer. The key: an exact digest of the whole pair, the already checked identity of the frozen reference (take it from the life cycle of the receiver and do not recompute the hash at each access), the identity and the size of the vocabulary of the tokenizer, the versions of the material, of the layout and of the target function. Store the scores of the preferred and of the rejected answer separately and write them only after both are obtained. The cache is empty before the first update; a new trainer means an empty cache; do not cache the logits of the policy and the graphs; pairs without exact material and the scoring path `EvaluateMany` go by the original path without a reuse. Set the capacity explicitly.

## What justifies it

It is measured by a valid A/B on an identical trained start: the time of scoring the reference 6 651 → 3 051 ms (−54%), the allocations of memory for the training transition 7.33 → 6.01 GB (−1.23 GB), the total time of the training 23.1 → 19.4 s (−16%). At that the losses of both steps, the result `EvaluateMany` and all the answers match byte for byte: the difference of the negative logarithm of the likelihood and of the margin equals 0.0 on each row.

## What to check before the transfer

1. The spread of the time: the pass of the policy in B turned out to be 1.3 s longer with identical work, therefore the stability of the gain in time has to be confirmed by a series; the gain in the allocations of memory is structural and confirmed by the number of the actual reference passes.
2. The behaviour on large sets where one and the same exact pair is repeated rarely: there the gain decreases, and the price of the key remains.
3. The invariant that the reference is unchanged: the cache is obliged to refuse at any change of the identity of the reference, of the tokenizer or of the version of the mode.
4. The eviction policy with a capacity of more than two pairs.
