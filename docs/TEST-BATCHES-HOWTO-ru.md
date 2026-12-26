# Batch runs of tests: how to read the canonical evidence

A canonical run launches the rows of `tools/test-batches/batches.tsv` strictly
one after another and writes evidence into `TestResults/batches-<slice>/run-<UTC>Z`.
The goal is not to make a red tree green but to avoid losing the results of the other
groups when one group fails or hangs.

Folders of test results are not code. The historical `Tests/TestResults`
were taken off tracking, and new runs must write only into excluded
folders of the form `TestResults/...`. If evidence has to be kept for a
discussion, the report names the path and the hash, but the TRX, the XML log
or the dump itself is not added to git.

## The state of the root

`state.txt = FINISHED` means that the queue reached the end of the published
manifest. This does not mean a full-suite green. A green suite can be claimed only
if all rows of the journal are proven, there are no product failures, and all not-executed rows
are lawfully named.

If a repeat of the same command with the same `RunRoot` finished a run that was incomplete before,
the runner deletes the old `incomplete-reason.txt` when `FINISHED` is written. Otherwise
the reason for yesterday's break would look like the current status of an already closed root.

`state.txt = INCOMPLETE` is left for really unfinished evidence:
the plan-only mode, the manual limiters `--max-leaves` / `--max-elapsed-minutes`,
the error fingerprint/discovery or an unclosed `STARTED` / `RUNNING` leaf.

## Timeout leaf

If a separate leaf was broken off by an external `timeout`, the runner writes `LEAF_TIMED_OUT`.
Such a leaf:

- does not promote `result.trx` into the root of the leaf folder;
- counts all expected rows of the leaf as `not_executed`;
- makes the parent batch red (`COMPLETED_RED`);
- does not stop the other rows of the canonical queue.

The verifier checks this as red/blocked evidence and not as a green TRX.

The short self-check of the protection from a hung process does not launch product
tests. It replaces `dotnet vstest` by a synthetic process: discovery gives
one test, the launch itself writes a partial `result.trx` and then sleeps longer than the short
external limit. The runner must end the attempt with an external `timeout`, record
`LEAF_TIMED_OUT`, leave the parent group red, keep stdout,
stderr, the command and `blame-hang.runsettings`, while an old green
`result.trx` put there in advance must not become evidence of the success of the current attempt.

```bash
bash tools/test-batches/run-test-batches.sh \
  --no-build \
  --self-check-hang-guard \
  --run-root "TestResults/hang-guard-self-check-$(date -u +%Y%m%dT%H%M%SZ)"
```

This check proves only one thing: the protection of the launch from a hung test
process works and writes readable evidence. It does not prove that the full suite is
green, that a concrete product group is repaired, or that Windows-only tests
can be considered executed in Linux/WSL.

In leaf mode the root batch row takes `started_utc`, `finished_utc` and
`seconds` from the leaf journal. If an old RunRoot has to be checked where the parent's
`seconds` is still zero, count the time by `leaf-journal.tsv` and not by
the batch row.

## Resume and journal projection

The resumption is done by the same command and the same `RunRoot`: a new folder is not
created, closed batch/leaf are skipped, and unclosed ones are executed further.
`journal.tsv` stays an append-only event log. Therefore on resume one batch
can have two rows: the old `LEAF_INCOMPLETE` and a new terminal row.

The runner summary and the verifier count the current result only by the last row
of every batch in the order of the manifest. The raw event count is printed separately:
`run_root_rows` is the projected current rows, `run_root_raw_journal_rows` is all
rows of the journal without the header.

A good example: `LEAF_INCOMPLETE` and then `COMPLETED_GREEN` for the same batch:
projected rows = 1, raw rows = 2, the result takes the terminal counts. A bad example:
two different terminal rows of one batch with different counts or result paths:
the verifier must return a problem of evidence and not hide the conflict behind the last
row.

## Theory/data rows

`leaf-plan.tsv` stores the estimate of rows for packing leaf packs. If VSTest
returns more rows for the same planned method, the verifier accepts the
actual counters of the TRX: these are ordinary theory/data rows. If the TRX contains
an unrelated method or fewer rows than planned, the leaf stays invalid.

A good example: the manifest planned one `[Theory]` method as one row,
and the TRX returned six data rows of the same fully-qualified method. This is more than
planned, but the method is not an unrelated one: the leaf is proven by the actual counters.

A bad example: the TRX contains a method that is not in `leaf-methods.tsv`, or
returns zero rows for a planned method. This is no longer a theory expansion
but invalid evidence.

## The lower threshold of result rows

The minimum number of results (`min_rows`) from `tools/test-batches/batches.tsv`
is checked by the physical rows `UnitTestResult` that were really read
from the TRX. The number of methods found, the estimate from `leaf-plan.tsv`, the expected rows of a
timeout and the summary row of the journal cannot close a shortage. If a group of
small portions (`leaf-pack`) or an ordinary group (`batch`) ended in a green
or a red state but gave fewer physical rows than
`min_rows` promises, the launcher (`runner`) writes `INVALID_TOO_FEW_ROWS`, and the checking
script (`verifier`) returns an error. The flag `-AllowIncomplete` permits only an
honest unclosed folder of results (`RunRoot`) after
`MaxLeaves`/`MaxElapsedMinutes`; it does not turn an old green result below
the threshold into an accepted result.

Explicit `NotExecuted` stay result rows and are counted in `total` but are not
added to `passed`. Extra rows of the same `[Theory]` method are accepted as an
actual expansion of data if they belong to the same method; unrelated or
missing rows stay invalid results of the check (`evidence`).

The self-check of the new threshold does not require a .NET build and is launched from WSL into a new
folder `TestResults`:

```bash
bash tools/test-batches/run-test-batches.sh \
  --no-build \
  --self-check-min-rows \
  --run-root "TestResults/min-rows-self-check-$(date -u +%Y%m%dT%H%M%SZ)"
```

## Choosing tests by class before the exact launch of methods

The ladder of groups assigns tests by the name of the class and not by words inside the name of a
method. The launcher (`run-test-batches.sh`) first takes the full list
of tests of the chosen assembly through `dotnet vstest ... /ListTests`, finds the
first owner by class for every method and then launches the already exact list of
methods. This protects from cases when a word of an earlier group occurs
only in the name of a method of another class.

For large groups the exact list of methods can be longer than the safe size of
Linux arguments. Therefore the launcher puts the filter into a VSTest settings file
(`.runsettings`) and passes only the path to this file in the command line.
The checking script (`verify-test-batches.ps1`) compares the closed results with the
full saved list `ListTests` and not only with the methods that already
got into the derived plan.

When checking the exact human groups the checking script first builds once
a map "the full name of the class + the assembly → the first group" for the current main
list of groups. This map is used only within one call, so as not to
repeat one and the same traversal of the list for every protective rule. If a row
of the list changed or the map lacks the needed class, the owner of the class is recomputed
anew by the current rows; this keeps the protection from a lost class, another
assembly, a similar class name and the same short name in another
namespace: they cannot be included into the target group by mistake.

Inside the same call the checking script parses the filters of the rows
of the list once into positive and negative conditions. This is not a long-lived cache:
the prepared parse is used only while the original filter string matches
it byte for byte. If the filter changed, even only in the case of an operator name,
the script falls back to a fresh check along the old path. An unsupported branch of a filter
behaves lazily, as before: if the evaluation did not reach it, it does not break the
matched row; if it did, the check ends with an error.

The short self-check of the accelerated parse does not launch .NET tests:

```powershell
pwsh -NoProfile -File .\tools\test-batches\verify-test-batches.ps1 -SelfCheckPreparedFilterParsing
```

The preparatory full list of tests is also limited in time: the launcher
uses the same limit as for small portions (`--leaf-timeout`) and writes
separate `list-tests.command.txt`, `list-tests.started-utc.txt`,
`list-tests.finished-utc.txt`, `list-tests.seconds.txt`, stdout/stderr and
`list-tests.exit.txt`. If discovery hung or ended with a non-zero code, the
old cache and the old plan are not accepted.

The self-check of this choice does not require a .NET build and is launched from the root
of the repository in WSL into a new folder of results:

```bash
bash tools/test-batches/run-test-batches.sh \
  --no-build \
  --self-check-class-first-selection \
  --run-root "TestResults/class-first-selection-self-check-$(date -u +%Y%m%dT%H%M%SZ)"
```

## A confirmed empty residual group

The last residual row of the main list of groups, where the filter is written
as an asterisk (`*`), can turn out to be really empty after all
methods have already been taken by the earlier named groups. In this single case
the launcher (`run-test-batches.sh`) writes a separate state `EMPTY_VERIFIED`:
it saves the full list of methods of this assembly, the derived assignment of methods
by class, the binding to the current commit, the checksums of the assembly, of the list of groups,
of the launcher and of the checking script. Then it does not create an attempt to launch tests
through VSTest, does not write a results file (`TRX`) and does not launch an empty filter or
`*`.

Such a row does not mean "zero passed tests". In the journal it has `total=0`,
`passed=0`, `failed=0`, `not_executed=0`, and the summary counts it in a separate line,
«Подтверждённо пустых остаточных групп» (confirmed empty residual groups). The lower threshold of results (`min_rows`)
is still mandatory for all non-empty launches; emptiness is permitted only for the
last residual row of the main list of groups, when the full list of tests
obtained by the discovery command (`ListTests`) is not empty and independently shows
that there are no residual methods.

The checking script (`verify-test-batches.ps1`) does not trust one row
of the journal: it distributes the saved full list of tests anew by the current
ladder of groups and rejects a named empty group, an arbitrary list of groups
or a choice of separate methods (`custom`/`focused`), an outdated checksum, an
empty or unsuccessfully obtained list of tests, a change of the saved list and
a new method that appeared in the residue.

If a repeated launch in an already existing folder of results found that
this group was not empty before and the folder still has a leaf journal, an attempt or a TRX,
the launcher stops before overwriting the files and asks to name a new
`--run-root`. This keeps the old evidence byte for byte: an empty
receipt must appear in a fresh folder or on top of its own former
`EMPTY_VERIFIED` receipt and not on top of a non-empty launch.

The fast self-check of this branch does not require a .NET build and is launched from the root
of the repository in WSL:

```bash
bash tools/test-batches/run-test-batches.sh \
  --no-build \
  --self-check-empty-residual \
  --run-root "TestResults/empty-residual-self-check-$(date -u +%Y%m%dT%H%M%SZ)"
```

The checking script has a separate short self-check of the same receipt:

```powershell
C:\Users\usr01\.cache\codex-runtimes\codex-primary-runtime\dependencies\native\powershell\pwsh.exe `
  -NoLogo -NoProfile `
  -File tools\test-batches\verify-test-batches.ps1 `
  -SelfCheckEmptyResidual
```

## A source-only check of the verifier

The verifier scans the sources of `Tests` and `Tests.ApiDashboardWpf` to check the
completeness of the canonical manifest. It intentionally does not enter `bin` and `obj`: these folders
belong to the build and to VSTest, inside them there are temporary `TestResults` that
can disappear or become incomplete independently of the published RunRoot.

A good example: the verifier reads `Tests/FooTests.cs` and distributes the found
public test class over the batch manifest.

A bad example: the verifier recursively enters
`Tests/bin/Release/net9.0/TestResults/...` and fails on a temporary folder that
disappeared. This is an infrastructure error of the traversal and not a red product test.

## A platform skip

A Windows-only batch in Linux/WSL is written as `SKIPPED_PLATFORM` with the reason and the
number of rows. This is an honest boundary of the environment, neither passed rows nor a hidden
exclusion from the manifest. Even in a focused manifest such a skip stays batch-only
evidence without a leaf/TRX: the verifier accepts it only if `total` equals the
manifest's `min_rows`, `passed=0`, `failed=0`, and all rows are counted as
`not_executed`.

The Qwen quality canary has one more exact boundary: without Windows or without
`XIIGEN_RUN_LOCAL_QWEN_JUDGE_CANARY=1` it must be a discovery-time
`Skip`/`NotExecuted`. With an explicit Windows opt-in the absence of production pins,
an error of the model or a wrong choice stay `Failed`. The old
`$XunitDynamicSkip$WINDOWS_ONLY_RUNTIME:` is normalized by the verifier only for
the exact canary FQN as historical evidence; today's env of the verifier process
must not change the old counts. Another dynamic-skip prefix, another FQN and
a real error of quality stay red, while a fresh Windows opt-in canary
must give a real 1/1 pass or a real fail.

## The inventory guard of the ladder

`TestSuiteBatchInventoryGuardTests` is not one more way to launch the suite.
It checks the map before a run: it reads `tools/test-batches/batches.tsv`,
finds the current test classes in the three test assemblies, takes linked
source files into account and checks that every class gets exactly one first-match
assignment. The Windows-only `Tests.ApiDashboardWpf` stays in the inventory even when
launched from Linux/WSL: the environment can honestly skip the execution but has no
right to erase the assembly from the manifest.

The main list of groups now consists of 32 groups: 31 named human
groups and one residual safety row. The historical mark of an early
slice, 25 human groups, is no longer the current count. The group
`training-entrypoints-and-admission` takes six input classes of training:
the legacy check of the admission of a DPO pair, the quarantine of old DPO artifacts, the model
config, the basic trainer, pretraining and the scheduler. Before, these classes fell through
to the wildcard residue and got lost among dozens of unrelated tests, and now a
failure points at once at a concrete input of training. The group
`compression-codecs` takes eight test classes of compression algorithms
that before got into the safety basket only because of the absence of a
namespace. Both steps compress the residual batch
`core-m-z-and-remainder`: the inputs of training are needed for the upcoming edits of DPO and
pretraining, while the codecs stay a fast algorithmic route without servers,
training and external processes.
The group `model-core-math-tokenizer` takes fifteen test classes of the
mathematics of the model, tensors, sampling, the tokenizer and the transformer. This is the next
small diagnostic address after the codecs: if the computing
kernel of the model breaks, it no longer hides among dozens of unrelated M-Z classes.
The immutable baseline of weak classes is not widened by this: only those rows were removed from the active
snapshot that received a strong `FullyQualifiedName~`
route in `batches.tsv`. For the six inputs of training the full class FQN is used,
therefore the route stays exact for a class without the focused syntax `FullyQualifiedName=`.
The body of the baseline is additionally tied to the code through
SHA-256 `bf61271266a0ba29510763c634fffcc3fa41706b21bdd5d644bcfe97df5fe9bc`,
therefore one cannot quietly add a new weak class to both snapshot files and
recompute their internal header hashes.

The group `model-activation` is no longer a wildcard row for the separate
assembly of switching on the design conversion model. In the canonical TSV it lists
exactly six existing classes through class-boundary terms of the form
`FullyQualifiedName~DesignConversionHumanApprovalTests.`: the dot after the name
of the class is needed by the VSTest runtime filter, which sees methods as `Class.Method`.
Therefore a future `DesignConversionHumanApprovalTestsLookalike` will not get into
this batch and will not change the time of a targeted run; the inventory guard/verifier
will require a separate human route. After this compression alone the active weak
snapshot contained nine rows; the WPF slice below compresses it once more.

The group `api-dashboard-wpf-windows` is no longer a wildcard row for the
separate Windows assembly of the desktop observation panel either. Now
`Tests.ApiDashboardWpf` has one public test class
`ApiDashboardWindowInteractiveTests` and nine `[Fact]` checks, therefore the TSV
sets the class-boundary filter `FullyQualifiedName~ApiDashboardWindowInteractiveTests.`
and leaves `min_rows=9`. The dot after the name of the class is important: the runtime filter
matches the class itself and its methods `ApiDashboardWindowInteractiveTests.*`,
but a future `ApiDashboardWindowInteractiveTestsLookalike` will not widen this
Windows batch silently. Such a new class must receive a separate human
route or a conscious inclusion into an existing group. After the WPF slice
the canonical manifest contained 24 groups and the active weak snapshot eight rows;
the next server-owned replay/passport slice compresses the residue once more.
This source-only split does not prove the Windows/WPF runtime: in Linux/WSL
`api-dashboard-wpf-windows` must still be read as an honest
`SKIPPED_PLATFORM` for nine not-executed rows and not as a green launch of the window.

The group `server-owned-replay-manifest-attestation` takes exactly one class
`LlmFromScratch.Tests.ServerOwnedLogicalCapabilityReplayVerificationCompositionTests`.
It has three source methods and five physical xUnit rows: one `[Theory]`
expands into three cases of the HMAC configuration, and two `[Fact]` check
replay attestation and the passport of the executed manifest. The TSV uses the
class-boundary filter
`FullyQualifiedName~LlmFromScratch.Tests.ServerOwnedLogicalCapabilityReplayVerificationCompositionTests.`:
the dot is needed so that VSTest matches `Class.Method` but a future
`ServerOwnedLogicalCapabilityReplayVerificationCompositionTestsLookalike` does not
get into this short group. After this compression the canonical manifest contained
25 groups: 24 rows with an explicit `FullyQualifiedName~...` signal and one
wildcard residue `core-m-z-and-remainder`; the next Phase 08 lifecycle slice
compresses the residue once more.

A short launch of the new group:

```powershell
$runRoot = ".\TestResults\batches-server-owned-replay-manifest-attestation"
pwsh -NoProfile -ExecutionPolicy Bypass -File .\tools\test-batches\run-test-batches.ps1 -Only "server-owned-replay-manifest-attestation" -RunRoot $runRoot -LeafMode pack
pwsh -NoProfile -ExecutionPolicy Bypass -File .\tools\test-batches\verify-test-batches.ps1 -RunRoot $runRoot -AllowIncomplete
```

Such a targeted launch proves only the server-owned replay/passport group and
is not a full-suite green.

The group `phase08-common-user-two-leg-lifecycle` takes exactly one class,
`LlmFromScratch.Tests.Phase08CommonUserTwoLegLifecycleTests`. It has three
`[Fact]` methods, therefore `batches.tsv` sets `min_rows=3`. The filter
`FullyQualifiedName~LlmFromScratch.Tests.Phase08CommonUserTwoLegLifecycleTests.`
is a class-boundary one: it matches the methods `Class.Method` but will not capture a
future `Phase08CommonUserTwoLegLifecycleTestsLookalike`. After the previous
Phase 08 compression there historically were 26 groups and six weak rows. After the
singleton slice the count historically became 27 groups: 26 named and one residual.
The slice of the structure of flows and of the hierarchy of correcting a result historically brought the
ladder to 28 groups: 27 named and one residual. The current three groups
of recording pairs, of executing a graph and of the protected folder of saved models
brought the ladder to 31 groups: 30 named and one residual. The next
separation of the slow local server brought the current list to 32 groups: 31
named and one residual, and the list of classes without their own exact
route to an empty active snapshot.

A short launch of the new group:

```powershell
$runRoot = ".\TestResults\batches-phase08-common-user-two-leg-lifecycle"
pwsh -NoProfile -ExecutionPolicy Bypass -File .\tools\test-batches\run-test-batches.ps1 -Only "phase08-common-user-two-leg-lifecycle" -RunRoot $runRoot -LeafMode pack
pwsh -NoProfile -ExecutionPolicy Bypass -File .\tools\test-batches\verify-test-batches.ps1 -RunRoot $runRoot -AllowIncomplete
```

Such a targeted launch answers only for the portable profile, the approved exchange, the
continuation of training and the proof of the Phase 08 rollback; it is not
full-suite green.

The group `singleton-flow-node-identity` takes exactly one class,
`LlmFromScratch.Tests.SingletonIdentityTests` from `UniversalFlowSingletonTests.cs`.
Four checks confirm that a repeated creation of the work scheme returns the
same objects of flows and nodes and does not add repeated registrations. Their separate
launch does not check the whole project. The neighbouring classes
`ConcurrentExecutionIsolationTests` and `DeduplicationTests` from the same file
stay in their groups. The filter
`FullyQualifiedName~LlmFromScratch.Tests.SingletonIdentityTests.` is given as a
technical example after the human description: the final dot separates the name
of the needed class from similar names such as `SingletonIdentityTestsLookalike`. At the
moment of the singleton slice there were 27 groups: 26 named and one residual; this is
a historical count after the next separation. The slice of the structure of flows and
of the hierarchy of correcting a result historically brought the ladder to 28 groups: 27
named and one residual. The current three groups of recording pairs, of executing
a graph and of the protected folder of saved models brought the ladder to 31
groups: 30 named and one residual. The next separation of the slow
local server brought the current list to 32 groups: 31 named and one
residual. The list of classes without their own exact route is now empty;
this does not remove the safety residual row.
The original list of classes without an exact route stays immutable: it must not be
widened by new classes.

A short launch of the new group:

```powershell
$runRoot = ".\TestResults\batches-singleton-flow-node-identity"
pwsh -NoProfile -ExecutionPolicy Bypass -File .\tools\test-batches\run-test-batches.ps1 -Only "singleton-flow-node-identity" -RunRoot $runRoot -LeafMode pack
pwsh -NoProfile -ExecutionPolicy Bypass -File .\tools\test-batches\verify-test-batches.ps1 -RunRoot $runRoot -AllowIncomplete
```

Such a separate launch proves only the common objects of flows and nodes and the
absence of a repeated registration; it does not close the state of the whole project.

The group `logical-topology-and-result-gap` separates the two remaining light classes
of checking the logical structure: `LlmFromScratch.Tests.TopologyMutationFlowTests`
and `ResultGapLogicalHierarchyTests`. The first class contains sixteen `[Fact]`
about mutations of the structure of flows, the second one four `[Fact]` about the link of a node, a flow and the
orchestrator when a result is corrected. Therefore `min_rows=20` is
twenty physical checks and not two classes. The TSV uses a filter with
the boundary of the full name of the class
`FullyQualifiedName~LlmFromScratch.Tests.TopologyMutationFlowTests.|FullyQualifiedName~ResultGapLogicalHierarchyTests.`:
the final dot is needed by the VSTest launch filter, which sees methods as
`Class.Method`, and does not capture future
`TopologyMutationFlowTestsLookalike` or `ResultGapLogicalHierarchyTestsLookalike`.
At the moment of this compression there historically were 28 groups: 27 named and one
residual. The list of classes without their own exact route contained three
old rows; the immutable original list of weak classes does not change.

A short launch of the new group:

```powershell
$runRoot = ".\TestResults\batches-logical-topology-and-result-gap"
pwsh -NoProfile -ExecutionPolicy Bypass -File .\tools\test-batches\run-test-batches.ps1 -Only "logical-topology-and-result-gap" -RunRoot $runRoot -LeafMode pack
pwsh -NoProfile -ExecutionPolicy Bypass -File .\tools\test-batches\verify-test-batches.ps1 -RunRoot $runRoot -AllowIncomplete
```

This separate launch confirms only the structure of flows and the hierarchy
of correcting a result; it does not confirm that all tests of the project pass.

The group `result-gap-training-pair-writer` separates the class
`ResultGapPhase07DpoWriterTests`, which records anonymized training
pairs and rows of corrections. The class has six ordinary tests, therefore `min_rows=6`
means six executions and not the quality of training. The filter
`FullyQualifiedName~ResultGapPhase07DpoWriterTests.` ends with a dot:
it keeps the launch on the full name of the class and does not capture a similar name.
In the TSV this exact row stands early, at order 11, right after
`design-conversion-remainder-n-z`, that is, before the wide `dynamic-graph`,
`teaching-translation-dpo` and `orchestration-skills-wiki`: the launcher checks the
groups by the first match and never gets as far as putting it into a wide route by a
word from the name of a method.

A short launch of recording pairs:

```powershell
$runRoot = ".\TestResults\batches-result-gap-training-pair-writer"
pwsh -NoProfile -ExecutionPolicy Bypass -File .\tools\test-batches\run-test-batches.ps1 -Only "result-gap-training-pair-writer" -RunRoot $runRoot -LeafMode pack
pwsh -NoProfile -ExecutionPolicy Bypass -File .\tools\test-batches\verify-test-batches.ps1 -RunRoot $runRoot -AllowIncomplete
```

This separate launch confirms only the route of recording anonymized pairs and
corrections; it does not launch training of the model and does not prove the quality of training.

The group `single-combination-graph-runner` separates the class
`SingleCombinationGraphCandidateRunnerTests`, which checks the execution
of one variant of a graph, cancellation and exceeding the time. Fourteen ordinary
tests and two tests with two sets of input data give 18 executions, therefore
`min_rows=18`. The filter
`FullyQualifiedName~SingleCombinationGraphCandidateRunnerTests.` also
ends with a dot and keeps the launch on the full name of the class.
This exact row stands early, at order 12, before the wide graph, training and
orchestration groups. Therefore all 18 rows of test execution stay in their own
group,
including the method
`PublicSurface_IsOneAsyncCandidateMethodWithoutMultiPlanOrchestrationOrTrainingAuthority`,
where the word `Orchestration` is only in the name of the method and not in the name of the class.

A short launch of executing a graph:

```powershell
$runRoot = ".\TestResults\batches-single-combination-graph-runner"
pwsh -NoProfile -ExecutionPolicy Bypass -File .\tools\test-batches\run-test-batches.ps1 -Only "single-combination-graph-runner" -RunRoot $runRoot -LeafMode pack
pwsh -NoProfile -ExecutionPolicy Bypass -File .\tools\test-batches\verify-test-batches.ps1 -RunRoot $runRoot -AllowIncomplete
```

The group `retained-domain-model-registry` separates the class
`RetainedDomainModelRegistryTests`, which checks the protected folder
of saved models. In Linux a short launch gives 42 result rows: three
portable rows are executed, and 39 Windows-only rows are honestly counted as
NotExecuted. This is neither a green substitution nor a skip of the whole group. The filter
`FullyQualifiedName~RetainedDomainModelRegistryTests.` ends with a dot,
therefore a future `RetainedDomainModelRegistryTestsLookalike` will not widen the group
silently.

A short launch of the protected folder together with the residue:

```powershell
$runRoot = ".\TestResults\batches-retained-domain-model-registry"
pwsh -NoProfile -File .\tools\test-batches\run-test-batches.ps1 -Only "retained-domain-model-registry,core-m-z-and-remainder" -RunRoot $runRoot -LeafMode pack -NoBuild
pwsh -NoProfile -File .\tools\test-batches\verify-test-batches.ps1 -RunRoot $runRoot -AllowIncomplete
```

After the slow local server was separated there are 32 groups in total: 31 named
and one residual. The active
list of classes without their own exact route is empty; the residual row
stays a safety net for future new classes and must be confirmed as
empty by a separate state and not by an empty launch of tests.

Fifteen classes of the group `model-core-math-tokenizer` are listed in the TSV by full
class names: `MachineLearningTests`, `MatrixAlgorithmsTests`,
`MeanPoolingTests`, `NpyReaderTests`, `NpyWriterTests`,
`RotaryEmbeddingPositionOffsetTests`, `SamplerTests`, `SimdMatMulTests`,
`TensorCoreTests`, `TensorOpsCausalMaskWithPastTests`,
`TextGeneratorSeededSamplingTests`, `TokenizerEdgeCaseTests`, `TokenizerTests`,
`TransformerKnnTokenizerE15Tests` and `TransformerModelTests`. Short terms
of the form `Tokenizer`, `Transformer`, `Tensor` and `Npy` are forbidden here: they can
catch an unrelated method by name even if the class belongs to another group.

The group `semantic-compiler-search-vector` takes ten classes of semantic
compilation, search and vector search: `OssEquivalentsTests`,
`OssEquivalentsV4Tests`, `PatternFusionTests`, `RoslynCodeAnalyzerTests`,
`SearchEngineTests`, `SemanticCompiler29Tests`, `SemanticCompilerTests`,
`SemanticNlpTests`, `VectorSearchEdgeCaseTests` and `VectorSearchTests`. These
classes used to fall through to `core-m-z-and-remainder`, therefore an edit of search
or compiler logic required looking at a large residual batch. In the TSV
they are listed by full class names with the namespace `LlmFromScratch.Tests`,
so that the filter does not fire on a similar name of a method in another group. A green
result of this group means only a fast signal about search and the semantic
compiler; it is not a full green run of the project.

The group `orchestration-routing-product-boundaries` takes seven classes
of orchestration, routing and the boundaries of connecting the product:
`MultiSubPhaseRouterLearnedAuthorityTests`, `OrchestratorModelTests`,
`PluginBoundaryTests`, `PromptRoutingInputCompilerUnitTests`,
`ReflectionWiringTests`, `SolutionProductProjectRegistrationTests` and
`ThinClientApiContractTests`. This is the path "prompt -> compiled request -> route
choice -> orchestrator/model -> reflection wiring -> plugin/thin-client
contract" taken out of the common basket into a short diagnostic batch.
`ProjectTaskOrchestrationPipelineTests` is not added here: it already receives a
strong route in the group `orchestration-skills-wiki`, which stands higher in the
first-match ladder.

A short launch of the new group:

```powershell
$runRoot = ".\TestResults\batches-orchestration-routing-product-boundaries"
pwsh -NoProfile -ExecutionPolicy Bypass -File .\tools\test-batches\run-test-batches.ps1 -Only "orchestration-routing-product-boundaries" -RunRoot $runRoot -LeafMode pack
pwsh -NoProfile -ExecutionPolicy Bypass -File .\tools\test-batches\verify-test-batches.ps1 -RunRoot $runRoot -AllowIncomplete
```

Such a short launch is needed to see quickly a breakage of routing,
links and the plugin surface. It is not a green full run: the full
status of the project appears only from the summary of all groups of the current list.

The group `design-conversion-live-local-server-method-diagnostic` stands first in the
main ladder and takes only the global class
`DesignConversionLiveLocalServerTests` from the main test assembly. The filter
`FullyQualifiedName~DesignConversionLiveLocalServerTests.` intentionally contains
a dot after the name of the class: it matches the methods `Class.Method` but is not
extended to `DesignConversionLiveLocalServerTestsExtended` and to classes of the same name
in another namespace. The old group `design-conversion-local-host`
stays the second one and keeps the family term `DesignConversionLiveLocalServer`,
so that similar classes still go into the ordinary local portion and do not
become a hidden extension of the new group.

The new group has a mandatory row in
`tools/test-batches/leaf-mode-overrides.tsv`: every method of the slow class
receives a separate portion and a separate results file. A fresh plan-only for the
current DLL showed 46 methods, 46 portions and 60 estimated rows. This is not
a proof that all server tests pass; only a
closed RunRoot with results files can be called green. If the class or its xUnit collection
gets a real common resource of tests (`IClassFixture<...>`,
`ICollectionFixture<...>` or a write to `leaf-shared-collections.tsv`),
the planning of this group must stop fail-closed and not cut the common
resource by methods. This is a narrow conservative refusal and not a universal C# analysis:
any list of base classes or interfaces of the exact class, a common object of the
current collection obtained through inheritance or a type alias, the same kind of
list in any partial part of the definition class of this collection, another collection
or an absent description of the current collection count as unsafe for
an automatic launch by methods.

The group `test-infrastructure-evidence-measurement` takes five classes
that check not a product scenario but the honesty of the checking
machine itself: `CrossStackFlowSeedHonestyTests`, `MeasurementNoisePolicyTests`,
`TestOwnedOutputRootTests`, `TestSuiteBatchInventoryGuardTests` and
`WorkLeftRagEvidenceIndexTests`. Before, they lived in the wildcard residue; now
a breakage of the batch tools, of the RAG inventory or of the measurement noise policy is visible through a
short targeted launch of this group.

A short launch of the new group:

```powershell
$runRoot = ".\TestResults\batches-test-infrastructure-evidence-measurement"
pwsh -NoProfile -ExecutionPolicy Bypass -File .\tools\test-batches\run-test-batches.ps1 -Only "test-infrastructure-evidence-measurement" -RunRoot $runRoot
pwsh -NoProfile -ExecutionPolicy Bypass -File .\tools\test-batches\verify-test-batches.ps1 -RunRoot $runRoot -AllowIncomplete
```

Such a short launch answers only the question "are the tools of the
test inventory, of the isolation of temporary files, of the RAG index and the measurement
noise policy alive". It does not replace the summary of all groups of the current list.

This group too has a live override in
`tools/test-batches/leaf-mode-overrides.tsv`: the methods of the guard are built in the mode
`method-diagnostic`, that is, one method = one portion with an exact
`FullyQualifiedName=...` filter. The class-level assignment in `batches.tsv`
stays as it was and goes on protecting from lost classes; only the
way of launching inside the group changes. This is needed because `TestSuiteBatchInventoryGuardTests`
itself checks heavy mutations of manifest/snapshot/verifier: if one such method
hung or reddened, the neighbouring RAG and measurement methods are already recorded by separate
evidence and are not lost together with it. The fingerprint includes the effective mode,
the hash of the override file and the override row, therefore an old pack run cannot be
reused as method-level evidence on resume.

If one method of the guard checks several bad variants of one and the same
list of groups, it must build the snapshot of the repository inventory once and
reuse it for all mutations. Otherwise every corruption launches the
heavy traversal of the tests again: such a method can hang as a whole and destroy a
resumable run, because instead of one diagnostic portion there will be
several hidden full scans.

If a short hand-over of work between sittings is needed, limit the launch through `-MaxLeaves` or
`-MaxElapsedMinutes`: the verifier with `-AllowIncomplete` will honestly show the closed
leaves and the remaining open leaves. Such a limited set is useful for
diagnostics but is still not a green full run and does not close the whole
group if a part of the leaves has not been launched yet.

`-MaxLeaves` is the common budget of new attempts to execute portions (`leaf`) per
call of the launcher (`runner`) over all chosen groups. For example,
`-MaxLeaves 3` can first close two portions of the first group and one portion
of the second; the next group will not begin an extra test in the same sitting. A repeat of the same
command with the same `RunRoot` begins a new budget, skips the already closed
portions and continues from the next open portion. The value `0` means "without
a limit on the number of portions".

The PowerShell wrapper with `-ChangedPath`/`-ChangedSince` divides a positive
`-MaxLeaves` between the sets of mandatory checks (`focused manifest`) and the main groups. After
every child launch it reads the growth of `leaf-journal.tsv`: new
leaf portions decrease the remainder, while work already closed does not spend the
limit on resume. If the remainder became zero, the next child process does not start, and the
wrapper does not pass `--max-leaves 0`, because for a bash launch this is the
unlimited mode.

With an explicit `RunRoot` the short mandatory results are written next to it:
`RunRoot-focused-obligations/<manifest>`. This is a stable handle of continuation for a
repeat of the same command; the main `RunRoot` does not contain focused leaf journals and
does not mix them into its summary. If a short focused folder ended with
`INCOMPLETE`, reddened, lost `state.txt` or has a damaged
`journal.tsv`, the PowerShell wrapper does not count it as green and does not launch the
main groups after it.

If a positive `-MaxLeaves` is given without an explicit `RunRoot`, the PowerShell wrapper
itself chooses one main folder `TestResults/batches-<slice>/run-<UTC>Z`,
prints it as the path for continuation and passes it to the Linux launch. Otherwise the
wrapper could not honestly measure how many leaf portions the
main child process really added.

A positive `-MaxLeaves` is incompatible with `-LeafMode off`: in this mode there is no
`leaf-journal.tsv`, so there is nothing by which to honestly write off the common budget between child
processes. Such a combination is refused before WSL; `-LeafMode off -MaxLeaves 0`
stays an unlimited launch.

`-MaxElapsedMinutes` also concerns the current sitting, but this is not a hard
guarantee of the total time of the command: the launcher checks the time before launching
the next portion and does not kill an already safely begun VSTest in the middle. Both
limits are written into the journal in the folder of results for an honest report but are not
part of the control fingerprint of the plan (`fingerprint`). If the override, the
effective leaf mode, the filter, the source map, the test DLL or another meaning of the plan changes,
a continuation with the same folder of results must refuse fail-closed through a
mismatch of the control fingerprint.

With an automatic launch of the PowerShell wrapper this time limit is for now
counted separately in every child process. The total time of the whole command
can be longer; in this correction only the limit of the number of
portions became common (`MaxLeaves`).

The self-check of this budget across groups does not launch product tests: it
uses a synthetic `dotnet` that only imitates listing tests
(`ListTests`) and results files (`TRX`):

```bash
bash tools/test-batches/run-test-batches.sh --no-build --self-check-invocation-budget --run-root "TestResults/invocation-budget-self-check-$(date -u +%Y%m%dT%H%M%SZ)"
```

The PowerShell wrapper has a separate self-check with a controlled substitution. It
launches a copy of the live wrapper with a substituted choice of groups and Linux launch
(`synthetic selector`, `fake WSL`), writes evidence under `TestResults` and
proves only the control of the calls and not the product .NET tests:

```powershell
pwsh -NoProfile -File .\tools\test-batches\self-check-wrapper-budget.ps1 -EvidenceRoot .\TestResults\wrapper-budget-self-check-<date>
```

The history of such sittings is stored separately in `RunRoot/run-invocations.tsv`. This is an
append-only journal: every call of the runner first checks the history already
recorded and then appends exactly one new row with the time, the chosen
groups, the requested and the actual leaf mode, `MaxLeaves` and
`MaxElapsedMinutes`. The rows are linked by a hash chain: each has the hash of all
previous rows and the hash of its own content. Therefore a second resume sitting
does not erase the budget of the first, and the verifier sees an absent or spoiled
header, a deleted first row, a broken sequence, a duplicate
invocation-id, a non-numeric budget and a substitution of an old row as separate red
facts of evidence. This journal is needed for an audit of the calls; it is intentionally not part of the
fingerprint of the leaf plan.

The RAG check inside this group is not excluded in WSL. If a historical path
is recorded as `C:\...`, the loader converts it into `/mnt/c/...` before reading, so that
Linux does not glue a Windows drive to the current folder as a relative tail.
The sources of WorkLeft are first looked for in the live folder of the session and, after the archiving of
25.08.2026, in its `archive`; the hash and the public `workleft://...` stay the
same, therefore the same document is checked and not a new copy.

The guard differs from runner/verifier in this way: the runner launches the chosen rows and
writes `RunRoot`; the verifier checks that `RunRoot`, the journals, the fingerprints and the TRX
are not substituted; the inventory guard looks at the sources and the canonical TSV. It catches a
new test class that would silently fall into the wildcard residue, a deleted or
moved class, an extra test assembly without a batch row, a manual exact-method
filter in the canonical manifest and a break of indivisible groups.

`Tests/TestSuiteBatchLegacySnapshot.txt` now stores only weak classes:
those that fell through to the wildcard residue without an explicit `FullyQualifiedName~...`
signal in `batches.tsv`. Next to it lies
`Tests/TestSuiteBatchLegacyWeakBaseline.txt`, an immutable list of old
weak classes that permits only a compression of the active snapshot. After
the groups of orchestration, test infrastructure, switching on the model, the WPF
panel, server-owned replay/passport, the Phase 08 lifecycle, the singleton checks of
common flows/nodes, the structure of flows/the hierarchy of correcting a result,
recording pairs, executing a graph and the protected folder of saved models were separated,
the list of classes without their own exact route is empty. The check
first compares the body of the baseline with an external anchor in `TestSuiteBatchManifest` and
then compares the active snapshot with the current inventory. If a class received a strong
rule, it is removed from the active snapshot; if a new weak class appeared,
it must not be added to the snapshot until a human
batch signal in `batches.tsv` has been chosen for it.

The hash is computed over the LF canon of the snapshot body: a CRLF checkout does not change the accepted
inventory. An automatic refresh is forbidden: a red snapshot is a review signal and not
a request to the test to rewrite itself. The message
`new_test_class_without_strong_batch_signal` means a simple thing: a new test
for now rests only on the common basket, therefore one has to add a meaningful
`FullyQualifiedName~...` prefix or decide explicitly to which group it belongs.

`DesignConversionLocalIndependentQwenRuntimeCanaryTests` must no longer
lie in the weak snapshot: its name receives a strong signal through
`DesignConversionL` and stays in the batch `design-conversion-remainder-a-m`. This is
neither a proof of the quality of Qwen nor a green runtime canary: the contract layer of
Qwen holds a separate boundary of 24 of 24 without calling the model, while the four
real production attempts of the canary stay at 0 of 4 accepted until the operator
switches on the Windows route with the opt-in flag and the three production pins of the
model. In Linux/WSL such a real-model canary without an opt-in must be an honest
Skip/NotExecuted; it must not be counted as green or excluded from the inventory
to hide an unproven runtime.

## Where the new checks of the life cycle of code documentation go

This is neither a new division of tests nor a second system of batches. This is a small
adaptation of the already existing first-match ladder: the new checks of
how code documentation creates DPO sets and publishes model checkpoints into
the repository must go next to the other repository training artifacts
and not fall into the large catch-all basket of the remainder.

The rule `repository-owned-training-artifacts` now takes the remaining classes
whose full name begins with `CodeDocumentation`. This covers the new checks of the
life cycle: the command line of the batch launch of code documentation,
the server lease of creating a DPO set, the executor of training on a DPO set,
the start of a repository checkpoint, the publication of a checkpoint and the coordinator of the full
path "a saved DPO set → continued training → a new published model".

Two older classes stay in `core-a-f`: `CodeDocumentationRoutingFlowTests`
and `CodeDocumentationTrainingRunnerTests`. They are already taken by an earlier row of the
ladder, therefore the first-match rule does not give them to the late group
`repository-owned-training-artifacts`. This is important: we do not widen the old
core batch and do not create a double owner of tests; we only keep the new
life-cycle checks from flying off into the last common remainder.

To view the plan of only this group without launching tests:

```powershell
.\tools\test-batches\run-test-batches.ps1 -Only "repository-owned-training-artifacts" -PlanOnly -NoBuild -SkipFocusedObligations
```

To check the distribution table itself after a change of the batches:

```powershell
.\tools\test-batches\select-impacted-batches.ps1 -SelfCheck
```

## A fast choice of the affected batches from the changed files

`tools/test-batches/select-impacted-batches.ps1` is needed for the first short
run after a small edit. It reads the changed paths, parses the
C# source of the tests with a Roslyn syntax tree and assigns the classes found
according to the first match in the current main list of groups (`batches.tsv`). The active
weak snapshot is no longer a map of owners: it can be empty but
stays a checkable control list of old classes without their own
exact route. The parameter `SnapshotPath` is kept for the compatibility of old
commands but does not determine the chosen groups. This does not replace a full run of all
main groups before a full-suite green is claimed: the selector only helps not to
spend a whole day on exploring groups that are obviously not affected.

A good example after an edit of one test file:

```powershell
.\tools\test-batches\select-impacted-batches.ps1 -ChangedPath Tests\DesignConversionLocalIndependentQwenRuntimeCanaryTests.cs
.\tools\test-batches\run-test-batches.ps1 -ChangedPath Tests\DesignConversionLocalIndependentQwenRuntimeCanaryTests.cs -NoBuild -MaxLeaves 2
```

The first call shows a human why the batch
`design-conversion-remainder-a-m` was chosen. The second call passes this choice to the launcher
as `-Only "design-conversion-remainder-a-m"` and leaves the other groups
untouched.

If one C# file is connected to two test assemblies, the selector must return both
routes. For example, `Tests/DesignConversionModelActivationRegistryTests.cs`
gets both into the main assembly and into the separate assembly for switching on the model, therefore
the first short launch must choose both batch ids:
`design-conversion-remainder-a-m,model-activation`.

The automatic choice needs PowerShell 7 with the built-in Roslyn assemblies
(`Microsoft.CodeAnalysis*.dll`) in the folder of PowerShell itself. If there is no such
parser, or the file contains a C# method attribute that the selector cannot
reliably link to xUnit, the script refuses and asks for a manual `-Only`; a partial
green launch is forbidden.

If there are several paths, pass them as a comma-separated list or through
`-ChangedPathsFile`. The scripts switch off positional matching of parameters:
an extra path cannot accidentally become `RepoRoot` or another launch parameter
but stops as an explicit error of the call.

Paths are normalized through a full path inside the repository: duplicates in a different
case collapse, while `../...` and absolute paths outside the repository
stop with an error. This is important so that the selector does not choose a batch for a file
that does not in fact belong to the checked working copy.

For an edit of the batch infrastructure itself the selector chooses the main group with the
guard of the inventory and separately names the short set of mandatory checks
(`focused manifest`) `tools/test-batches/test-suite-batch-inventory-guard-focused.tsv`. Now this
list file enumerates 43 exact methods of the guard. This is a fast first signal that
the main list of groups, the weak snapshot and the guard have not diverged. If
only a document, a production file without a safe map prepared in advance, a deleted
file or a C# file with an ambiguous test attribute changed, the selector honestly writes that
a manual choice by `-Only` or a separate focused manifest is needed; it does not invent
coverage and does not return a partial list.

The PowerShell wrapper launches a short focused command for the infrastructure before
the main group if the launcher itself, the selector, the weak snapshot or the
guard was changed. This protects from a silent loss of the focused manifest: the small guard first
checks the ladder, the snapshot and the guard, and only then may time be spent on a
heavier group.
If only this mandatory short check is needed, use
`-FocusedObligationsOnly`.

If the PowerShell wrapper is launched with `-ChangedPath`/`-ChangedSince` and
`-PlanOnly`, it stops after the PowerShell choice of the scope of the check and does not open WSL.
Such a mode is needed for a fast check of the choice itself: it shows the chosen
batch ids and the short mandatory checks but says directly that the tests were
not executed.

## What exactly this runner/verifier slice repairs

The first incomplete RunRoot showed that `timeout` of a separate leaf pack wrongly
stopped the whole queue as `INCOMPLETE`. Now such a leaf is recorded as an
explicit `LEAF_TIMED_OUT`, its expected rows go into `not_executed`, the batch
becomes red, and the other 17 rows of the manifest go on being executed.

The second incomplete RunRoot showed that `[Theory]`/data rows of the same method
were wrongly counted as a violation of membership. Now extra rows of the same method
are permitted, but other methods and a shortage of rows are still forbidden.

The final check showed a third defect of the verifier: the source scan entered the
runtime folders `bin`/`obj`. Now the verifier walks only the source `.cs` files
without mixing published evidence with temporary artifacts of VSTest.

The fourth review edit closes the timing: the parent batch row is now counted
only after a strict check of every leaf journal row. The timestamp must
be exactly `yyyy-MM-ddTHH:mm:ssZ`, `seconds` must be non-negative integer text,
and the mandatory fields must not be empty. A bad timestamp or `seconds=2x`
make batch/root incomplete instead of a false `FINISHED`.

## The current canonical evidence `batches-full-f91d6c36-20260829T193803Z`

RunRoot:
`TestResults/batches-full-f91d6c36-20260829T193803Z`.

This evidence on the slice `f91d6c36` stays a product RED and not a full-suite green:

- the state of the root: `FINISHED`;
- the scope of the check: `CANONICAL`, `focused_mode=false`;
- projected current rows: 18;
- raw journal rows: 19;
- test rows in total: 11571;
- passed: 11188;
- failed: 124;
- not executed: 259;
- the Windows-only WPF batch: 9 rows, all 9 are recorded as `SKIPPED_PLATFORM`;
- a full-suite green is not claimed: there are real failed and not-executed rows.

Important for reading: the extra raw row is an old `LEAF_INCOMPLETE` for
`single-serial-groups`, after which there is a terminal `COMPLETED_GREEN`. It is not
deleted from the journal but is not counted a second time in the projected totals.

What was done on that historical slice: batching got all 20 human groups of that
time counted, a timeout leaf did not kill the queue, theory/data rows
of the same exact method were accepted, the verifier cut off corrupt timing and the runtime
`bin`/`obj` noise. Then the current `batches.tsv` grew to 24 groups. Now the
main list has 30 groups: the later slices added new exact routes, while the
old numbers in this paragraph stay a historical description of that launch.

What remains: product-test failures and lawful not-executed/platform rows.
This slice does not repair product failures and does not turn a red suite into a green one.

## How to get one honest result from a ready folder of batches

If the batches have already been launched, there is no need to reread dozens of `result.trx` by hand and
no need to launch the whole suite anew only for the sake of a report. There is
a portable summarizer for this:

```powershell
pwsh -NoProfile -ExecutionPolicy Bypass -File .\tools\test-batches\summarize-test-batches.ps1 `
  -RunRoot .\TestResults\batches-<slice>\run-<utc> `
  -AllowIncomplete
```

It creates two files next to `journal.tsv`:

- `summary.md`: the total count by batches: how many result rows were found,
  how many passed, how many failed, how many were not executed and which batches stayed
  unclosed;
- `notrun-report.md`: the list of checks and portions that were not executed: Windows-only,
  platform skip, a timeout without a readable TRX and physical `NotExecuted` rows from
  TRX.

The main rule: the summarizer counts physical `UnitTestResult` and does not trust the
header `Counters`. This protects from a known trap where the TRX writes
`notExecuted=0` in the header although there are real `NotExecuted` rows inside.
Identical test names from different assemblies are not collapsed either: while there is no
separate decision about deduplication, these are different physical result rows.

### An addition of 12.11.2026: where every number is taken from and when the result is not completeness

This is an addition to the section above; the former wordings stay in force.

The summarizer now names the **origin** of every number, because a number from the
journal and a number read from `result.trx` are different evidence, and after they were
added up they could not be told apart. In `summary.md` these lines appeared:

- `Происхождение чисел: TRX | JOURNAL_ONLY | MIXED | NONE` (origin of the numbers) — `TRX` means
  "read from the results files", `JOURNAL_ONLY` "claimed by the journal about itself",
  `MIXED` both together, `NONE` that there is not a single number in the result. The last
  value occurs not only on an empty run: for a corrupted, confirmed
  empty group the claimed total count is intentionally not imported into the result, therefore
  there are no numbers in the result, while the claim about executed checks is named by a line below;
- `Из них заявлено журналом без сырого файла результатов: N` (of them claimed by the journal without a raw results file);
- `Заявлено ИСПОЛНЕННЫМИ без сырого подтверждения (NOT_PROVEN_RAW): N` (claimed EXECUTED without a raw confirmation):
  it is this count that tells a lie from an honest absence of a file. It intentionally does not have the
  prefix "of them": a claim about executed checks also occurs where not a single
  journal number got into the result, for example for a confirmed empty
  group whose claimed total count is intentionally not imported into the result;
- the line `Подтверждённой полнотой этот итог НЕ является...` (this result is NOT a confirmed completeness) is printed only
  when the last count is greater than zero.

The table of batches received the columns `Происхождение` (origin) and `Не доказано сырым` (not proven by raw data).
The counter of batches was renamed to
`Батчей с прочитанным и подтверждённым результатом` (batches with a result that was read and confirmed): it requires not only a readable state of the journal but also that the
checks claimed as executed are confirmed by a raw file.

**What changed in the behaviour.** A batch whose journal declared the path
`result.trx` while there is no file at this path is **no** longer counted as read, and it
moves the run into an unclosed state. A platform skip and a confirmed
empty group with an honest journal row are not touched by this: they claim zero
executed checks, and this is true.

But **any** of the four branches with journal numbers now reads the checks claimed
as executed from the journal row. Therefore a row of a platform skip or of a
confirmed empty group that claims executed checks is reported by a
warning with the name of the batch and the number, does not get into the confirmed ones and gives
the exit code `66`. The claimed total count is not imported into the result in this case: the lie is
caught by the count of the ones claimed as executed and not by arithmetic.

**Exit codes.** `66`: the result has checks claimed as executed without a
raw results file. This code is **not removed** by the flag `-AllowIncomplete`:
the flag means "the folder is honestly not finished" and never meant "accept numbers
without proof". `65`: unclosed batches remain; this code, as before,
is suppressed by `-AllowIncomplete`. The warning about unproven completeness is printed
independently of the flag.

The external output of the summarizer received the line
`provenance=... journalOnly=... notProvenRaw=...`: the same information for the
caller without reading `summary.md`.

A fast check of the summarizer itself:

```powershell
pwsh -NoProfile -ExecutionPolicy Bypass -File .\tools\test-batches\summarize-test-batches.ps1 -SelfCheck
```

This check creates a small synthetic example under `TestResults/`, catches
two errors of reading a result and deletes only its own exact temporary folder.
