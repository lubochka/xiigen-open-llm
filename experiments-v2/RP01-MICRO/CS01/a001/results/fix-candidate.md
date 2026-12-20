# Candidate: do not compute the future cells of the attention scores

The gain: the time of four real updates, the topic "the sign of a C# expression".
Delta: 110.362 → 85.296 ms, that is, −25.066 ms (0.773×). The memory allocations and
the garbage collections matched to the byte; the logits, losses, moments and the step of the optimizer are
identical bit for bit.

Regressions: there are no measured ones. The accuracy did not grow: 2 of 4 in both arms, level
with a constant answer. The processor time did not show a difference (a resolution of
15.625 ms). One pair of runs: a reproducible speed-up is not proved.

The addresses in the product: `00.TensorCore/Core/SimdOps.cs` (a narrow
`MatVecRowCausalUnpublished` and a private `MatVecRowCausalCore` with the limit
`col <= row`), `00.TensorCore/Core/TensorOps.cs` (`MatMulCausalScores` only for
scores of rank 4), `03.TransformerModel/Layers/CausalSelfAttention.cs`
(a switch at the line where the scores are computed).

Status: a candidate for a decision of Luba. The analysis: [`report.md`](report.md).
