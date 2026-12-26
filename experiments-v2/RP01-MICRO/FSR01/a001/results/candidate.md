# Candidate: do not demand a check for null from a static field

The gain: false labels "add a check for null" in the training lessons, the topic "the choice
of an action for a file in C#". Delta: false labels 4 → 1 on a panel of 11 rows;
right answers 7 of 11 → 10 of 11; on the trained static rows 0 of 3 → 3
of 3. A constant answer gives 7 of 11, that is, the "control" does not beat it,
and the "edit" beats it by 3.

Regressions: the labelling became more expensive: 9.88 ms → 916.02 ms and 85 000 → 3 329 632 bytes
for nine lessons (the building of the compilation and of the model of the values). The control of the collision
remained wrong: the features do not see the word `static`. The gain is obtained on
trained rows; on the two untrained prompts there is no growth.

The address in the product: `12.SemanticCompiler/Prediction/FileActionKnn.cs`, the method
`ActionLabelGenerator.Label`: exclude from the feature `hasMemberAccess` an access
that Roslyn resolved to a static field.

Status: a candidate for a decision of Luba. The analysis: [`report.md`](report.md).
