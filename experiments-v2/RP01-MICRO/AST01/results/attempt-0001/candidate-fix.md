# A candidate for a correction: the decision is the user's

**The recipient:** `12.SemanticCompiler/Prediction/StructuralKnn.cs`, the methods `StructuralVectorExtractor.Extract` and `StructuralKnnPredictor.TrainFromSource`.

**Exactly the experimental diff of B:** add `internal sealed class SiblingFeatureCache` with two dictionaries `SyntaxNode → byte`; add an internal overload `Extract(node, fileId, cache)` where the block of the position/the number of neighbours takes the values from the cache instead of `ChildNodes().ToList()` and `IndexOf`; in `TrainFromSource` create the cache after `nodes` are received and pass it to this overload. Leave the public `Extract(node, fileId)` the former one.

**Measured:** the trained state and 16 answers matched bitwise; the allocations are −93.6% on the wide tree and −13.3% on the narrow one.

**Not included:** `SemanticCompilerFacade.TrainStructuralKnn` requires a separate integration.

The outcome: `CANDIDATE_FOR_USER_DECISION`, without an automatic transfer to the product.
