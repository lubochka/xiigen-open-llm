# Candidate: an address by integer division instead of two arrays of coordinates

The method: in the backward pass of an averaging over the last kept axis the address of the source
equals `srcFlat / axisSize`, therefore two temporary arrays of coordinates for each
element of the gradient are not needed. The branch is guarded by checks: the axis is the last one, the ranks
are equal, the last size of the output is 1, the previous sizes match; otherwise the previous
code works.

The only difference: `00.TensorCore/Core/TensorOps.cs`, the method
`BroadcastGradAlongAxis` — [`../one-factor.diff`](../one-factor.diff).

The metric and the topic: the allocations of managed memory for four real updates
of training with adapters, the topic "the sign of a difference in C#". Measured 13 642 496 →
12 782 336 bytes, that is, −860 160 (−6.31 %). These are exactly 21 504 removed objects
`int[3]` of 40 bytes each: the count and the measurement agreed to the byte.

Limitations: in time the result is **negative**: 74.021 → 77.774 ms on one
pair of runs; the processor time and the number of garbage collections are identical, there is no explanation
of the difference, a speed-up is not claimed. The training matched bit for bit: the logits, the losses,
the weights, the moments, step 404. The accuracy did not change: 2 of 4 in both arms. The donor
acquired one answer of two, which does not exceed a constant label.

Status: a candidate for a decision of Luba. The analysis: [`report.md`](report.md).
