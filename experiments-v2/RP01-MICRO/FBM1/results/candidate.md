# Candidate: do not create the reverse mapping of indices in a frozen multiplication

**The axis and the profile of the gain.** One real preference update on the trained start allocated 1 837 788 968 bytes instead of 1 847 680 544, 9 891 576 bytes (−0.535 %) less. The calculation by the trace (4 bytes × 2 478 080 elements of the result over 40 completely frozen calls that were reached) is 9 912 320 bytes; the divergence from the measurement is 0.21 %.

**All the regressions are next to it.** The time of the transition is larger by 201.3 ms, the processor time by 1 640.6 ms, there are more garbage collections: 110/9/7 against 108/7/4. One cold start per arm, no causality by the time is claimed. The retained heap and the peak memory of the process are lower in arm B, but this is one start as well.

**The initial method.** `00.TensorCore/Core/TensorOps.cs::MultiplyBroadcast(Tensor,Tensor,CancellationToken)` (commit `883496bc…`): `mappedBIndices` is always created, only the backward pass reads it.

**The exact change.** After the check of the sizes and the creation of `data`, before `mappedBIndices`, add the branch `if (!a.RequiresGrad && !b.RequiresGrad)`: the same loop without the recording of the mapping and `return new Tensor(data, a.Shape)`. The coordinates, the arithmetic, the cancellation and the gradient branch do not change.

**The equivalence.** The weights after the transition, the weight file, the shift of the weights, the loss, the reward gap and the whole training panel matched bitwise (`comparison.json`, `allEqual=true`).

**The limitation.** It is measured on one update, one pair and one sequence length. Multi-step training, throughput and other shapes of the graph were not checked.

**The decision about a transfer to the product is made by Luba.** There is no automatic transfer. The details are in the neighbouring [report.md](report.md).
