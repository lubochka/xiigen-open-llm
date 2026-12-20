# A candidate of a correction: a saved denominator of the sigmoid in the backward pass

This is a candidate for a consideration by the user and not an edit of the product. The product code
was not changed, the product tests were not touched, the full cycle of integration was not passed.

## The address of the source method

`C:/Projects/llm_mvp_core/00.TensorCore/Core/TensorOps.cs`, the method
`Silu(Tensor x, CancellationToken cancellationToken)`, lines 1129–1162.

## What is proposed

Only in the branch where the input takes part in the backward pass: to create an array
of the denominator with the length of the input; in the forward pass to count `d = 1f + MathF.Exp(-x)`,
then `x / d`, then to save `d`; in the backward pass to take the sigmoid as
`1f / d`. The formula of the gradient, the order of the multiplications, the links of the graph, the accumulation
of the gradient, the checks of the cancellation and the forms do not change. When the input does not take part in the backward pass,
the array is not created and the forward pass remains literally the original one.

`x / d` must not be replaced by `x * (1 / d)`, the sigmoid must not be restored through
`result / x`, there must be no caching between steps or models and no change of the precision.

## Before and after

Measured by a valid training comparison: the common trained start of the family
`h64-silu`, 400 preparatory steps by the original semantics, then four
real updates in each arm from one and the same bytes.

| Quantity | The original arm | The arm with the saved denominator |
|---|---:|---:|
| Time of the four updates | 22.1668 ms | 19.9589 ms (−2.2079 ms, −9.96 %) |
| Bytes allocated over the training | 13 639 760 | 13 698 992 (+59 232, +0.43 %) |
| Arrays of the denominator | 0 | 4 of 14 784 bytes each |

The training matched bit for bit: four online errors, 896 values of the trainable weights,
7384 bytes of the transferable state of the optimiser and all 2048 saved logits
diverged in zero digits. Both arms came to step 404 of the optimiser,
the frozen weights did not change.

## The deteriorations and the limits of the conclusion

- The memory: +59 232 bytes, of them 59 136 are the payload of the four arrays and
  96 their headers. This is a real deterioration, explained completely.
- The amount of the gain in time is **not established**: the factor removes 14 784
  computations of the exponent, and the measured 2.2079 ms give 149 nanoseconds per one
  removed exponent, an order of magnitude more than its real price. What is asserted is
  the direction, not the amount.
- The processor time gave one count each (15.625 ms) in both arms and
  is not evidence.
- One run, a fixed order of the arms, the peak of the working set of the process
  is cumulative.
- There is one domain, and it is a very narrow one; there is one model (the vocabulary 256, one layer, the width 64,
  the feed-forward layer 176, the length of the input 21).
- The path of an inference without a training was neither checked nor sped up; the expenses of an unconditional
  cache at an industrial inference are not established.

## Raw evidence

`report.md`, `raw.json`, `per-row.csv`, `costs.csv`, `status.json` in this same
directory; the difference of the only factor is `../../factor.patch`.
