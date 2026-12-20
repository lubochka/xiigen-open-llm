# DPO-TOKENIZER-SNAPSHOT-01, a candidate: one closed snapshot of the tokenizer per preparation

To add to `11.DPO/Models/DpoExactPairMaterial.cs` an internal opaque carrier of a closed copy of the tokenizer with its fingerprint, and next to the original `CreateBatch` an overload that accepts this carrier by reference: the checks of the text and of the inequality of the sides go first, the copy is created lazily after them. In `18.CapabilityTraining/LlmIngredientLogicalUnits.cs` to declare the carrier inside `PrepareExecution` and to pass it by reference into `BuildBatch`; with an active observer of the tokenization to reset it and to use the former path per pair.

The grounds: the prepared lengths, the fingerprints of the pairs and of the states of the tokenizer, the loss, the reward margin, the shift of the weights and the final weights matched; the copies became 1 instead of 2, 471 336 bytes fewer are allocated (−11.88%).

The deteriorations: the time of the preparation is higher by 374.8 ms, the processor time by 125 ms with one call; on one pair there is no saving.
