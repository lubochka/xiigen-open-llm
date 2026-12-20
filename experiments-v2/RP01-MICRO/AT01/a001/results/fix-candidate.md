# A candidate: compute the address of the permutation of the heads by arithmetic, without an array of coordinates

**The axis and the profile of the gain.** The allocations over four real training steps: 12 457 296 bytes
instead of 13 640 016, that is −1 182 720 (−8.67 %). On the readings without training with the same
factor switched on: 7 558 120 instead of 8 203 240, that is −645 120. Both numbers equal exactly
what stopped being allocated: 29 568 and 16 128 elements by 40 bytes per array of four
integers.

**All regressions next to it.** The time of training is higher by 4.26 ms, the processor time by 31.25 ms;
causality on time is not claimed (one cold process per arm, a fixed
order A → B, no repetitions), but this is not a gain in time either. The peak of the working
set of the process is lower by 147 456 bytes, a noisy quantity. The garbage collections are equal (2 / 1 / 0).
The accuracy, the losses and all logits did not change at all: the states are bitwise equal.

**The original method.** `00.TensorCore/Core/TensorOps.cs::Transpose` (the state
`66947785d1`): the common branch calls `FlatToIndices` for every element, which creates
a new array of coordinates, swaps two positions and computes the address through `IndicesToFlat`.
In the attention layer (`03.TransformerModel/Layers/CausalSelfAttention.cs`, the auxiliary
`Reshape4D` and `Reshape3D`) this is exactly the permutation of the second and the third axes of a four-axis
tensor: 28 such calls are measured over four training steps and 16 for every diagnostic
point.

**The exact change.** Before the common branch add the case
`rank == 4 && ((d1 == 1 && d2 == 2) || (d1 == 2 && d2 == 1))`: decompose the flat number into
four coordinates by division and remainder (`d = flat % width`, then `c`, `a`, `b`), get
the address `((b * cSize + c) * aSize + a) * width + d`, write the value. The order of the traversal,
the values and the former check of cancellation every 4096 steps are kept. The common branch stays
completely for all other ranks and pairs of axes. The text of the branch is in [one-factor.diff](one-factor.diff).

**What proves it.** Bitwise equal are the four online losses, all parameters after training,
the optimizer state (step 404), the frozen parameters and all 16 vectors of 256 logits
of both arms ([arm A](A/code-sign.json), [arm B](B/code-sign.json), [the comparison](comparison.json)).
The counters of reachability matched in both arms, and the saving agreed with the arithmetic twice, to
a byte.

**The limitation.** One attempt, one model (the hidden dimension 64, one block, 4 heads,
2 heads of keys and values), the sequence length 21–22, two training rows. The transfer to
other sizes, to inference without training and to preference training was not measured. Time
requires a separate experiment with repetitions.

**The decision about a transfer to the product is made by Luba.** The details are in the neighbouring [report.md](report.md).
