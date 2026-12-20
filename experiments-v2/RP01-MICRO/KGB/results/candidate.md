# GRADB-LOCALITY-01: the candidate: the order of going round the right gradient by the row

In `00.TensorCore/Core/TensorOps.cs`, in the branch of the right gradient of the backward pass of the matrix multiplication (lines 679–698), replace the nested loops inside the previous loop over the batch: instead of "inner index → column → row" go "row → inner index", take the left number out of the inner loop, and let the inner loop go over the column. Do not change the offsets, the modulus of the batch, the array of the result and the accumulation of the gradient.

The justification: the work of the stretch matched to the operation (46 calls, 123 420 672 multiplications with addition), the losses, the reward margin, the shift of the weights and the final weights matched bit for bit, and the time of the stretch fell by 349.8 and 346.1 ms, by 62.6% and 60.7%, twice.

Deteriorations: 32 456 bytes more are allocated; one start per arm, other shapes of the matrices were not checked.
