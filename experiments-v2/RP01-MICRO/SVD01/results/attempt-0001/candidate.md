# The candidate is accepted: to keep the right side of the decomposition and to read it for the candidate

The experiment "to keep the side of the candidate in a directed factorisation" (`SVD-DIRECTED-TARGET-01`),
23 October 2026. The product code is not changed. The candidate is recorded only in the result of this experiment;
the common list of possible edits was not touched.

## What is proposed

In the file `34.Experiments/Experiments/E10SvdPmiEmbedding.cs`:

1. The method of the truncated decomposition (lines 126–186) returns **both** sides: besides the present
   `U[i*rank+k] = u[i]*sqrtSigma` to fill `V[j*rank+k] = v[j]*sqrtSigma` in the same loop.
2. The choice of the best candidate (lines 189–201) reads for a directed prediction the left side
   of the observed event and the **right** side of the candidate.
3. For the consumer of likeness and of the search of nearest neighbours a separate explicitly named mode
   of the left side from both parts is kept.

The formula of the mutual information, the vocabulary 500, the rank 30, ten iterations, the seed 42, the subtraction of the part
found, the order of the candidates and the rule of a strict comparison do not change.

## Why it is accepted

| Indicator on five assigned requests after the training | The present reading | With the right side |
|---|---:|---:|
| Right answers | 2 of 5 | **5 of 5** |
| Right directed transitions | 0 of 3 | **3 of 3** |
| Error of the restoration of the matrix (the Frobenius norm) | 6.327 | **2.0·10⁻¹⁵** |
| Norm of the matrix itself for comparison | 5.291 | 5.291 |
| Controls of the waiting | 2 of 2 | 2 of 2 |

The left sides of both arms matched bit for bit, so the difference is given only by which side is read.
An unchanged counting reference on the same data gives 5 of 5: the order is certainly learnable, and the present
reading fails exactly the direction: its score of "this very same event" is ≈2.58, and of the right
next one ≈0.

## The deteriorations and the limits

- The memory grows by exactly one array of 500 × 30 double-precision numbers: the held state
  120 000 → 240 000 bytes, the allocations at the training +120 024 bytes.
- The present reading became worse after the training (3 of 5 → 2 of 5), because its only
  directed "luck" before the training was a tie with zero scores on an untrained row.
- The mode of likeness **was not measured** by this experiment: the symmetric assembly may be needed as before
  for the search of nearest neighbours, and the edit must not cancel it.
- The set is a synthetic one, of one subject: five events, 600 and 2400 training tokens, five requests. This
  is neither a test of a generalisation to unknown texts nor a reproduction of the full original experiment.
- There is nothing to attribute to the time: one pair of runs in a fixed order.

The raw files: `metrics.json`, `predictions.jsonl`, `verdict.json`, `native-copy.diff`; the full analysis is
`report.md` next to it.
