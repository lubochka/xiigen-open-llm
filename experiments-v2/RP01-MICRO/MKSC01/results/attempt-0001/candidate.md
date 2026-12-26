# METHOD-KNN-TARGET-SCOPE-01: the candidate: the target category from the area of the outer method

In `12.SemanticCompiler/Prediction/MethodKnn.cs` add to `MethodExtractor` a projection of the area: a traversal of `method.Body.DescendantNodes` with the condition of descent `node is not LocalFunctionStatementSyntax && node is not AnonymousFunctionExpressionSyntax`, do not put these nodes themselves into the set, the rest as before: `AbbreviateKind`, the skipping of "?", an ordinal comparison. Give it back together with the original methods from the same parse. In `MethodKnnPredictor.Train` assign to the target side of a pair the new set from the projection; the current side, the distance, the neighbours, the order of the pairs and `CanonicalType` do not change.

The justification: 2 of 4 right answers after the training against 4 of 4, on the target queries 0 of 2 against 2 of 2, two false categories against zero, both outer controls are preserved.

Deteriorations: the training allocates 1 024 bytes more. The limits: the nested bodies are not called; local functions that are called were not checked. The details are in `report.md`.
