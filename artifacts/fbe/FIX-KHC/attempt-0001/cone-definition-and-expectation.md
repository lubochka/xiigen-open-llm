# The dependency cone of the edit, the declaration before the run and the limit of honesty

Date: 12 November 2026. Work: a single parse for the feature and the label of a lesson
(work identifier FIX-KHC).

## Why the gate is a limited regression and not a full run. The reason is named correctly

**The reason is not a hang.** The full run executed all checks: 14 694 result
rows, 14 126 passed, 473 failed, 95 not executed, 53 minutes 28 seconds.
The process hung only AFTER the summary line, during teardown, and was killed; the details and
numbers are in the evidence `full-suite-baseline-record.md` of this same attempt.

**The real reason for the narrowing: the second executor and I are editing one test**
**project at the same time.** My full baseline was taken at 17:30, when that executor had three
checks; after its repair there are five. Therefore any "before and after" reconciliation over the whole
project would show divergences born of a FOREIGN slice, and attributing them to my
transfer would be impossible. The dependency cone of my edit is free of this: the files
of the second executor are not part of it, so the reconciliation over the cone belongs to the
transfer and not to the neighbouring work.

**I name the limit directly anyway: everything outside the cone was not executed and is not**
**declared green.** What is claimed is exactly a limited regression over the named area,
not "the project is green" and not "the project has no regressions".

## The cone: how it is defined by addresses, not by eye

All check files that access at least one of the affected points are taken:
the facade of the semantic compiler, the preparation of the recognizer's lessons, the labeller of the
file label, the predictor of the file label, the advice field in the compilation
result. For each access the enclosing outer check class is found.

| Check class | File | Access addresses |
|---|---|---|
| `E02E03E05E11IntegrationTests` | `Tests/E02E03E05E11IntegrationTests.cs` | 227, 229, 240, 242 |
| `E09E10FeatureFlagTests` | `Tests/E09E10FeatureFlagTests.cs` | 18, 42, 43, 56, 94 and further, 8 in total |
| `E13E14FeatureFlagTests` | `Tests/E13E14FeatureFlagTests.cs` | 17, 28, 39, 50, 89 and further, 22 in total |
| `E13E14Tests` | `Tests/ExperimentsV2Tests.cs` | 776, 779, 788, 792, 800 and further, 16 in total |
| `MethodKnnAdmissionLearningTests` | `Tests/MethodKnnAdmissionLearningTests.cs` | 84, 118, 142, 161, 170 |
| `MethodKnnExpressionBodyLearningTests` | `Tests/ExperimentFixes/MethodKnnExpressionBodyLearningTests.cs` | 60 |
| `MethodKnnTargetScopeLearningTests` | `Tests/MethodKnnTargetScopeLearningTests.cs` | 169 |
| `MethodKnnTieReachedThroughFacadeTests` | `Tests/ExperimentFixes/MethodKnnTieReachedThroughFacadeTests.cs` | 154, 157, 168, 185 |
| `NullGuardLabelNarrowingTests` | `Tests/ExperimentFixes/NullGuardLabelNarrowingTests.cs` | 116–119, 140 and further, 37 in total |
| `SemanticCompilerTests` | `Tests/SemanticCompilerTests.cs` | 285, 309, 318, 327, 336 and further, 7 in total |
| `StructuralSiblingCacheTests` | `Tests/StructuralSiblingCacheTests.cs` | 236, 298, 300 |
| `MethodKnnTieIsResolvedByDistanceTests` | `Tests/ExperimentFixes/MethodKnnTieIsResolvedByDistanceTests.cs` | a mention only in the head comment, no accesses in the code |
| `FileActionPreparationLearningTests` | `Tests/FileActionPreparationLearningTests.cs` | my new check |

The class with a mention only in a comment is **included deliberately, for breadth**:
an extra check in the area cannot hide a regression, while a missing one can.

## How many checks will be run, declared before the run

Methods in the cone: **142**, of which 140 with one data set and 2 with data sets.
There may turn out to be more than 142 result rows: for a check with data sets each
set gives its own row. Therefore the numbers are counted **by listing the result rows**
**according to the schema of the result file**, not by the "total" field, and both sides are compared
with one and the same instrument.

## Expectation on the "before" side (rolled-back code)

I expect that the "before" side will pass **not in full**: the project has failures
that existed before me. Therefore I do **not** declare "all green". I declare
something else, verifiable: my new check is green; the eleven previously selected
existing ones are green; the rest will show the state that exists, and precisely that state
will become the "before" side.

## Expectation on the "after" side (transfer made)

**Gate:** not a single full name that passed on the "before" side fails on the
"after" side.

What must stay the same: my new check is green; the eleven selected ones
are green; the set of failed names gets not a single new member from among those
that passed.

What must NOT change and is not the subject of the gate: the names that already failed on the
"before" side; their repair is not my slice, and I do not make them green.

If a new failed name appears that did not exist at all on the "before" side, I will name
it directly and attribute it to a cause, not to spread.
