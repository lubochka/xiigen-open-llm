# The candidate: the decision about the transfer is up to the user

**The source method:** `12.SemanticCompiler/Prediction/FileActionKnn.cs::ActionLabelGenerator.Label`, the block `hasNullCondition`.

**One diff:** add `IsNonNullableIntRelationalPattern(method, pattern)` and in the condition replace `node.Kind() == SyntaxKind.IsPatternExpression` with `node is IsPatternExpressionSyntax pattern && !IsNonNullableIntRelationalPattern(method, pattern)`. The helper excludes only a direct relational pattern on a parameter written as `int`. Nullable int, type patterns and a null literal are preserved.

**The measured gain:** right training labels 9 of 12 → 12 of 12; the target null-guard answer 0 of 1 → 1 of 1; three controls are preserved; 1 424 bytes less are allocated.

**Regressions:** none measured. It does not solve receiver binding, dominance, composite patterns and the alias `System.Int32`.

The report and the raw data: `report.md`, `arm-A.json`, `arm-B.json`. The status: a candidate.
