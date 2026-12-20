# The candidate: to read a row in succession at a summation over the last axis

**The axis and the profile of the gain.** The allocations over four real training steps: 12 984 816 bytes instead of 13 640 016, that is, −655 200 (−4.8 %). The saving is exactly equal to what ceased to be allocated: 3 normalisations × 21 rows × 65 arrays of coordinates × 40 bytes = 163 800 bytes per step.

**All the regressions next to it.** The peak of the working set of the process is higher by 245 760 bytes (a noisy quantity, not the held heap). The time and the processor time are lower by 50.6 ms and 31.2 ms, but no causality is declared: one cold process per arm and the fixed order A → B. The accuracy and the losses did not change at all: the states are equal bit for bit.

**The source method.** `00.TensorCore/Core/TensorOps.cs::SumAlongAxis` (the commit `66947785d1`): for each summand the array of coordinates of the row is copied (`var srcIdx = dstIdx.ToArray();`), although with the last axis the elements of the row lie in succession. The only caller is `TensorOps.Mean(axis:-1, keepDims:true)` from `RmsNorm.Forward`.

**The exact change.** At the beginning of `SumAlongAxis`, before the original loop, to add a branch for the case `axis == srcShape.Rank - 1 && srcShape.Rank == dstShape.Rank && dstShape.Dimensions[axis] == 1`: the beginning of the row `dstFlat * axisSize`, the sum `sum += src[start + k]` in the former order, the former check of the cancellation every 4096 steps. The original loop remains whole for all the other forms; `Mean`, the division by the length of the axis, the backward pass and the broadcast multiplication do not change. The text of the branch is [one-factor.diff](one-factor.diff).

**What it is proved by.** Equal bit for bit are the four online losses, the weights before and after, the state of the optimiser, the frozen parameters and all 16 vectors of 256 logits each of both arms ([arm A](A/code-sign.json), [arm B](B/code-sign.json)).

**The limitation.** One attempt, one model (the hidden dimension 64, one block), the length of the sequence 21, two training rows. A transfer to other sizes, to an inference without a training and to a training of preferences was not measured.

**The decision about a transfer to the product is made by Luba.** The details are in the neighbouring [report.md](report.md).
