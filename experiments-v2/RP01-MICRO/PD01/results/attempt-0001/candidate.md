# E-DPO-VALID-LENGTH, a candidate: to execute a side of a pair at its own length

In `11.DPO/DpoTrainer.cs`, in `BatchLogProbs` and `ForwardPolicyBatchLogProbs`, for a checked exact carrier to build the protective prefixes of the identifiers and of the target mask with the length `ExactMaterial.ChosenLength` or `RejectedLength` instead of the aligned `SequenceLength`. The carrier, the masks, the fingerprint, the admission and the profile of the execution are not to be touched.

The grounds: the tail of the filler is masked and is not part of the training but is executed. On two pairs this is 60 superfluous positions of 616 (−9.7%) and −7.75% of the memory allocated with the signal preserved: loss, margin, the active logits and the norms of the gradients matched within the set boundary, the change of the weights to the tenth digit.

The deteriorations: the final weights are not the same bit for bit; the peak of the memory in one launch is higher by 27%; the gain in time is not established causally.
