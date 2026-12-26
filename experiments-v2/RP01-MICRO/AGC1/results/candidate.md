# The candidate: remove the external copy of the first contribution of the gradient

**The axis and the profile of the gain.** One real preference update on a trained start allocated 1 761 735 608 bytes instead of 1 847 691 280, that is 85 955 672 bytes (−4.652 %) less. The calculation from the trace (4 bytes × 21 492 528 values over 424 reached first arrivals of the gradient) is 85 970 112 bytes; the divergence from the measurement is 0.017 %.

**All regressions next to it.** There are more garbage collections: 114/14/8 against 110/10/4. The retained heap right after the transition is higher by 28 461 768 bytes; after a full collection the difference is 1 560 bytes. The time and the peak memory are one cold launch per arm, causality is not claimed.

**The original method.** `00.TensorCore/Core/TensorOps.cs::AccumulateGrad` (commit `883496bc…`): with `target.Grad == null` the array is copied by `ToArray`, and the constructor `Tensor` copies it once more into the storage.

**The exact change.** `target.Grad = new Tensor(gradToAdd.Data, gradToAdd.Shape);` instead of `new Tensor(gradToAdd.Data.ToArray(), gradToAdd.Shape);`. The protective copy of the constructor is kept.

**The equivalence.** The weights after the transition, the weight file, the shift of the weights, the loss, the reward gap and the whole training panel matched bitwise (`attempt-0001/comparison.json`, `allEqual=true`).

**The limitation.** It is measured on one update, one pair and one sequence length. Multi-step training, throughput and other shapes of the graph were not checked.

**The decision about a transfer to the product is made by Luba.** There is no automatic transfer. The details are in the neighbouring [report.md](report.md).
