# RMS-COORD-ALLOC-01, a candidate: an index of the extension without an array of coordinates

In `00.TensorCore/Core/TensorOps.cs`, in `MultiplyBroadcast`, to stop calling `FlatToIndices` for each element: the same `bFlat` is counted from right to left by an integer division and a remainder over the dimensions, an axis with a size of 1 gives the coordinate 0. What remains the former is `data`, `mappedBIndices`, the checks of the forms, the step of the cancellation, the multiplications of numbers, the creation of a tensor, the children, the backward pass and the order of the accumulation of the gradient.

The grounds: on four real training steps the trainable weights after, the online losses, the answers and the ranks matched bit for bit, and 1 290 240 bytes fewer are allocated, 9.46% of the price of the four steps.

The deteriorations: the time of these steps is greater by 12.9 ms, the processor time by 15.7 ms with one measurement about 80 ms long; the peak of the memory of the process is higher by 176 128 bytes. The details are in `report.md`.
