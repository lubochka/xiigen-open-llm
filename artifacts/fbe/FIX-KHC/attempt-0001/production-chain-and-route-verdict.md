# The production chain up to the file label and the fate of the check route

Date: 12 November 2026. Work: a single parse for the feature and the label of a lesson
(work identifier FIX-KHC). Not a single build and not a single run was needed for this
analysis: everything is established by reading the live code at addresses.

## Question one: is this the right consumer. Answer: it is the ONLY one, and it has no production caller

### Where the file label exists at all, by address

- the labeller of the label: `12.SemanticCompiler/Prediction/FileActionKnn.cs:22`
  (`ActionLabelGenerator.Label(string)`);
- the labeller of the features: same file, line 112 (`FeatureVector(string)`);
- the trained table and the prediction: same file, lines 147, 158, 165
  (`FileActionKnnPredictor`, `Train`, `Predict`);
- the lesson preparation: `12.SemanticCompiler/SemanticCompilerFacade.cs:244`
  (`TrainFileActionKnn`), the region of the pair "features and label" itself is line 248;
- issuing the advice: same file, line 381 (`PredictFileAction`), the call from compilation is
  line 163, the write into the result is line 176;
- the result field: `12.SemanticCompiler/Core/Core.cs:53`
  (`PredictedFileAction`).

### Who calls this in the product: NOBODY

Checked over the tracked sources, excluding checks and experiments:

1. **The compilation result type is read only inside project 12.** A search
   for `CompilationResult` outside checks and experiments gives exactly two files, and both are
   `12.SemanticCompiler/Core/Core.cs` and
   `12.SemanticCompiler/SemanticCompilerFacade.cs`.
2. **Nobody creates the facade of project 12 in the product.** A search
   for `new SemanticCompilerFacade` outside checks and experiments: not a single occurrence.
3. **Four production projects reference project 12 in their build files**
   (18.CapabilityTraining, 21.AgentInfrastructure, 22.AgentAlgorithms,
   23.SemanticCompilerAdapter), but none of them contains a single
   access to the facade, to the file label, to the lesson preparation or to the labeller:
   a search over their sources gives zero matches in each.
4. **Those who really compile sources in the product use a DIFFERENT**
   **compiler**: the interface of project 29, not the facade of project 12:
   `14.ContinuousLearning/Indexer/ProjectIndexer.cs:61`,
   `15.OrchestratorModel/EpisodeClassifier.cs:56`,
   `16.AutonomousLearning/Preprocessing/DatasetPreprocessor.cs:64`: all three
   call `_compiler.Compile(...)` on `ISemanticCompiler29`.

### What follows from this

The facade of project 12 is not "one of" the consumers of the file label, but **the only**
**path to it**, and this path itself is not called from the product. That is, another,
"correct" production consumer through which the exam could be conducted
**does not exist**: there is nowhere else to look for it; it is absent, not hidden.

A direct consequence for the card follows from this: its premise "an ordinary user
request really uses the acquired memory" is not fulfilled for the file label now.
The capability exists in the product as unwired: it can be
trained, but there is nothing to call it with in the production path. This is an observation about the product, and
it is broader than my transfer.

## Question two: do the expected labels of the two reachable rows differ. Answer: NO, they are the same

Taken from the saved observation `experiments-v2/RP01-MICRO/KHC/results/arm-A.json`,
field `inputs.exam`, **without computation by the product labeller**:

| Row | Expected label from the observation | Reachable through the facade |
|---|---|---|
| KQ1 | `ADD_METHOD` | yes, compilation succeeded |
| KQ2 | `ADD_METHOD` | yes, compilation succeeded |
| KQ3 | `ADD_LOOP` | **no**: refusal `No predicates extracted`, code `ERROR` |
| KQ4 | `ADD_LOOP` | **no**: the same refusal, code `ERROR` |

The two reachable rows have the **same** expected label. So the exam made of
these two rows is empty: a labeller that always answers `ADD_METHOD` would pass it
completely. This is also confirmed by the observation itself: its rubric records
constant answers as 2 of 4 for each label
(`constantAddLoopBaseline: 2`, `constantAddMethodBaseline: 2`), that is,
the discriminating power of the set rests precisely on the presence of both families, and when
the family without a loop drops out, it turns to zero.

**The route is dead.** Under the coordinator's rule this is a question for the owner, not a repair.

## I did not cross the boundary

All four rows of the set stayed in place; none was deleted, changed or
lost a single byte; the fingerprints of the set files in the passport did not change. The two
unreachable rows are reported as unreachable through this consumer, with the refusal text
of the product itself as the cause, and the verdict on them is
**"did not reach the labeller"**, not "passed". The precondition "the facade compiles before training" is not
weakened, the expectation "four correct out of four" is not lowered, the product code
was not edited, and no leading feature carrier was added to the exam rows.

## What remained right and usable from this work

The eleven existing checks are green on unchanged code (exactly
11 of the 11 selected were executed, listed by full names). The data set is created at the card's addresses
and is reconciled by fingerprints. The training part of the check (the preparation of six
lessons, six rows in the table, the pair "features and label of one lesson") does not depend on the
refusing consumer and stays usable: it reads the trained
table, not the answers of the exam through compilation. If the owner decides to conduct
the acceptance of the transfer without an exam through compilation, this part already works now.
