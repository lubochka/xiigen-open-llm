# E09: the transfer of kNN is confirmed, but the inclusion of the useful function into the ordinary path is a separate event

16.10.2026. READ_ONLY_RESEARCH. Core `d5c2409b24292d361593b8262b0c54997b15f539`. A repeated check of the helper `26-NEW-E09-GIT-PRODUCTION-TARGET-AND-TIE-DRIFT-2026-10-16.md`. Git was read through show/grep; checkout, changes of the sources and launches were not executed.

## What is confirmed

The commit `27ae03266ae2f7300d63e915795c0ff62369fa67` of 07.05.2026 is directly named a transfer of the E09/E10 structural KNN into production. It adds `12.SemanticCompiler/Prediction/StructuralKnn.cs` and deletes the experimental predictor/extractor. This is a real link through Git, and not a coincidence of names. By itself this is not yet the sought proof of the history "a failed matrix became a very successful kNN function".

In the parent `f8a41b76b26b7de4c53aecb845661d37837d686c`, `35.ExperimentsV2/Core/StructuralKnnPredictor.cs:25–35`, the votes of the nearest are collected into a Dictionary, after which MaxBy is taken without an explicit numeric tie-break. In [the present predictor](../../../12.SemanticCompiler/Prediction/StructuralKnn.cs:150) at an equal number of votes the smaller NextToken is chosen (`ThenBy(group.Key)`). This is a new fixed policy at an equality, but the frequency and the harm of such decisions in real requests are not measured. The Dictionary order of the old runtime must not be declared a subject preference.

[E09 BuildTokenVectors](../../../35.ExperimentsV2/Experiments/E09StructuralKnn.cs:107) builds a separate sorted kindMap for each file. A bare number of an old label has no universal meaning between files. The new [NodeTypeId](../../../12.SemanticCompiler/Prediction/StructuralKnn.cs:98) is SyntaxKind%200; TrainFromSource uses it for the next node (124–141). This is another codec, not automatically an error: its own train/query may be consistent. Real collisions modulo200 in the corpus were not computed here.

## An additional check of the actual inclusion

The helper rightly requires a real caller. It is found in [SemanticCompilerFacade](../../../12.SemanticCompiler/SemanticCompilerFacade.cs:206): TrainStructuralKnn aggregates pairs over several C# sources and trains the memory at ≥10 pairs. This path uses the same NodeTypeId for the target; it does not restore the former local kindMap labels. One cannot claim that the production is entirely deprived of kNN training.

But [PredictStructuralNextTokens](../../../12.SemanticCompiler/SemanticCompilerFacade.cs:298) returns an empty result if UseStructuralKnn is disabled, the stack is not CSharp or TrainingSize<10. [The option](../../../12.SemanticCompiler/SemanticCompilerOptions.cs:15) is false by default. The method Compile calls the predictor (157) and writes its prediction into CompilationResult; the existence of this output does not yet mean its application to a user answer.

The addressed `git grep` over the tracked C# found external calls of TrainStructuralKnn and explicit assignments UseStructuralKnn=true **only in Tests/E09E10FeatureFlagTests.cs**. A search of the property PredictedNextTokens also found only the declaration, the assignment in the facade and these Tests; an ordinary consumer of the prediction is not found. This is a limited source search: an external build, reflection and other ways of configuration are not excluded by it. But for RP01 there is no positive proof yet that this trained function is enabled, filled with examples and used in the answer. This is a closer practical question than an immediate replacement of the tie-break.

An additional limit of the state: TrainStructuralKnn with <10 new pairs does not call Train and does not clear the old memory (224–225), whereas a direct TrainFromSource on an empty text clears it (126–129). These are different contracts of the methods; an error of a real client was not observed. At a future check one must indicate which exact API was used.

## What to check in the future — without an execution now

1. First the same real consumer: the allowed setting, the number of training pairs, the version of the label codec, the receipt and the use of CompilationResult. If the function is not called, the quality for the user cannot be explained by its tie-break.
2. For the label codec match the semantic SyntaxKind, and not identical ints of different encodings. Establish the presence of real collisions on fixed sources.
3. For the tie-break keep the vectors, the labels, the neighbours and k unchanged; compare only the decisions at actual ties, including right/wrong transitions and refusals. The usefulness of a smaller ID is not assumed in advance.
4. For the ability to change the answer match separately the disabled/enabled trained function on the same independent C# tasks. This is a question of composition, not a new training of LoRA.

The proposed checks are not implemented and were not started. The old positive E09 metrics are kept with the known limitation of the mismatching baseline/treatment validation panels stated by the helpers. The link of the transfer of E09 into the source is confirmed; a causal improvement of the current RP01 and the exact matrix donor remain open.
