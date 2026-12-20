# KH-COST-01 — a candidate: to parse a training row once

In `12.SemanticCompiler/Prediction/FileActionKnn.cs` add to `ActionLabelGenerator` the overloads `Label(SyntaxNode root)` and `FeatureVector(SyntaxNode root)` with the former bodies, and leave the string overloads delegating. In `SemanticCompilerFacade.TrainFileActionKnn` parse every training source once and pass the ready tree to both functions.

The justification: the prepared labels and the feature vectors coincided bit for bit, the answers coincided, with this 38 376 bytes less were allocated (−0.77%) and the preparation went 39.567 ms faster (−21%).

Deteriorations: the processor time is higher by 15.625 ms — this is one step of the system counter, that is, at the limit of the resolution. One launch per arm; the stability of the gain in time is not established.
