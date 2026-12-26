# 108. Preservation of the trained memory of two routers and acceptance of the publication

Date of the reconciliation: 30.10.2026. Phase: READ_ONLY_RESEARCH and Markdown. The current sources, the history of the target file and the saved journals were read. No tests, training, builds or child processes were launched in this work. This is an addition to [102](102-late-transfer-repair-plan-2026-10-29.md), and not a new plan of a repeated implementation of the already corrected rows.

## What remains open

1. The full path of an ordinary prompt through the trained memory to the choice of the domain is R9 of plan 102. The correction of the ownership of the arrays does not by itself connect this path.
2. Reconciliation of 01.11: the former failure of the publication below is a historical baseline. `C03-PUB-REPAIR-attempt-0001` was found: green3/3, two actual calls of the trainer, one publisher and one reservation loser; GO_TIMEOUT now calls Assert.Fail. [Audit 110](110-transfer-state-and-new-evidence-audit-2026-11-01.md) links the source and the TSV. Do not assign a repeated repair of C03; this narrow acceptance does not close the whole common set and R9.
3. The boundary of an empty batch differs between the two owners. In `RouteClassifier` it is rejected; `PredicateDatasetRouter` publishes an empty memory. This is a difference of the contracts in force, and not proof of an automatically allowed common edit.

## Two owners, two sets of evidence

| Owner | The actually transferred invariant | The checked ground | What this does not prove |
|---|---|---|---|
| `22.AgentAlgorithms/Context/PredicateDatasetRouter.cs:28–55` | Copies of the features **and of the bool labels**, the new table is published after a full reading; an unsuccessful reading does not erase the accepted memory | History of the file: `a218264d666`; two separate sets R102-R3/R4 below | Not a new voting algorithm; not a refusal on an empty batch; not a save to disk |
| `29.SemanticCompiler/Routing/RouteClassifier.cs:77–112` | A copy of the features, a check for null/an empty batch and the publication after the copying; a valid Train replaces the memory | `e093aa83d02`; C03 red81/90 → green90/90 | Not a connection of `Classify(string[])` to the trained table; not a green extended acceptance |

The first one has the original pair `(int[] Predicates, bool[] Datasets)`, the second one `(int[] Predicates, Domain Domain)`. The Enum Domain does not require copying an array of labels. The common label "router" does not allow a defect of one owner to be closed with the tests of the other.

### Dataset router: R3 and R4 are implemented within their limits

The source [PredicateDatasetRouter](../../../../22.AgentAlgorithms/Context/PredicateDatasetRouter.cs:28) first creates `ownedRows`, copies both arrays and only then assigns `_train = ownedRows`. The refusal on null now arises when an absent object is read; this audit does not ascribe a new typed error protocol to the code. For the preservation of the memory the moment of the publication is essential.

[DatasetRouterMemoryOwnershipTests](../../../../Tests/ExperimentFixes/DatasetRouterMemoryOwnershipTests.cs) checks an external mutation of the features and labels, the independence of the returned answer, admissible short/long masks and a refusal at equal opposite neighbours. [DatasetRouterTrainingAtomicityTests](../../../../Tests/ExperimentFixes/DatasetRouterTrainingAtomicityTests.cs) checks a real replacement: two former lessons for the first bucket are replaced by one for the second; the expected answer changes from `[true,false]` to `[false,true]`. With append this condition does not pass. A null batch, null features/labels and an enumeration error keep the right answer set in advance. A successful enumeration and a following valid batch are positive controls.

| Saved journal | Result |
|---|---|
| [R3 control without copies](../../../../experiments-v2/_runners/R102-R3-DATASET-ROUTER-MEMORY-attempt-0001/Run-DatasetRouterMemoryOwnershipTests-CONTROL-input-array-copy-removed.log) | 45/47, two failures |
| [R3 final](../../../../experiments-v2/_runners/R102-R3-DATASET-ROUTER-MEMORY-attempt-0001/Run-DatasetRouterMemoryOwnershipTests-FINAL-after-restore.log) | 47/47 |
| [R4 control Clear-before-read](../../../../experiments-v2/_runners/R102-R4-DATASET-ROUTER-ATOMICITY-attempt-0001/Run-DatasetRouterTrainingAtomicityTests-CONTROL-clear-before-read-restored.log) | 52/56, four failures |
| [R4 final](../../../../experiments-v2/_runners/R102-R4-DATASET-ROUTER-ATOMICITY-attempt-0001/Run-DatasetRouterTrainingAtomicityTests-FINAL-after-restore.log) | 56/56 |

47 and 56 are the sizes of the corresponding test sets, not the number of new experiments or independent cycles. There is a real `Train` of the memory here and a reading of the learned answer; this is not gradient training and not proof of a growth of the overall accuracy of the model. R3/R4 are not put into the implementation queue again.

### Domain classifier: the narrow acceptance is successful, the extended one is not

[RouteClassifierMemoryOwnershipAndAtomicityTests](../../../../Tests/ExperimentFixes/RouteClassifierMemoryOwnershipAndAtomicityTests.cs:91) accepts two lessons PLAN/CODE_Q. After an external substitution of the features of the first lesson the former PLAN is expected. For an empty batch the real lesson PLAN is accepted first; the refusal must preserve it. Covered separately are null, a reading error, a valid replacement instead of append, the resumption of acceptance after a refusal, the compatibility wrapper and the consumer unit.

| Saved C03 journal | Result and admissible conclusion |
|---|---|
| [Before the correction](../../../../experiments-v2/_runners/C03-ROUTE-MEMORY-OWNERSHIP-attempt-0001/Run-RouteClassifierMemoryOwnershipTests-attempt-01-BEFORE-FIX-red.log) | 81/90, nine failures |
| [After the correction](../../../../experiments-v2/_runners/C03-ROUTE-MEMORY-OWNERSHIP-attempt-0001/Run-RouteClassifierMemoryOwnershipTests-attempt-02-AFTER-FIX-green.log) | 90/90 in the chosen set |
| [Extended set](../../../../experiments-v2/_runners/C03-ROUTE-MEMORY-OWNERSHIP-attempt-0001/Run-RouteClassifierMemoryOwnershipTests-attempt-03-FINAL-all-consumers.log) | 225/226; not a completed general acceptance |
| [Separate repeat of the failing test](../../../../experiments-v2/_runners/C03-ROUTE-MEMORY-OWNERSHIP-attempt-0001/Run-RouteClassifierMemoryOwnershipTests-attempt-04-isolated-child-process-test.log) | The parent test 0/1; the nested rows Passed1/1 refer to the child processes |

The failing test: `DefaultLogicalCapabilityTrainerTests.Publication_TwoChildProcessesOneReservationOnePublisher`. The fact of its failure does not prove a regression of the routing algorithm, but forbids hiding the gate that is not closed. The comparative memory/speed of the new copies are not measured. The isolation corrects an explicit logical error in the preservation of the right learned answer; this is a separate ground of admission given by the user, not an invented resource gain.

## Historical plan C03-PUB — the repair is confirmed on 01.11, do not execute again

Below, the original recipe of 30.10 is preserved. It describes the code **before the repair**. The current state: `Assert.Fail` at GO_TIMEOUT, traces of the stages and the saved green3/3; the exact limitations are in 110. The commands of this section are not a new assignment for a repeat.

**Ground:** the successful transfers of the preservation of memory above need an honest acceptance; in addition, a direct defect of the diagnostics was found. In [RunPublicationChildAsync](../../../../Tests/DefaultLogicalCapabilityTrainerTests.cs:4906) the absence of `go` writes `GO_TIMEOUT` and does an ordinary `return`. Therefore the child xUnit test can turn green without reaching `TrainAndRegisterAsync`. This is visible from the code, and is not proven by the single line Passed. The saved journals do not contain a time trace sufficient to establish the reason why the child processes were not ready.

**To change in the future implementation:** only the protocol of the test and its helpers in `Tests/DefaultLogicalCapabilityTrainerTests.cs`: `Publication_TwoChildProcessesOneReservationOnePublisher` (4627), `StartPublicationChild` (4823), `RunPublicationChildAsync` (4906), `WaitForFilesAsync` (4936). The product reservation/training/publication do not change on the ground of these journals.

1. `GO_TIMEOUT` remains a saved diagnostic result, but ends the child test with a failure, and not with a successful return. Do not count the timeout as a won or lost reservation.
2. Separate the measured stages of the process launch, of the entry into the child test, ready, go, the call of the trainer and terminal. Record monotonic durations and the ID of the process/attempt; do not report exit=-1 as the true exit if the process is still alive: designate it `RUNNING`.
3. Wait for the readiness/exit by one descriptor of the process with a limited deadline. Now the diagnostic branch waits for `ReadToEndAsync` after 30 s without a limit of its own; this can delay the failure until the child ends. First end/wait for the child within a limit, then collect the available output. In `finally` do not delete the common folder while the child processes can still write. Do not add repeated launches as a means to hide the first failure.
4. The budget of the future repair: one addressed launch of the parent test, two child processes. The original `BuildTrainingRequest`, `BuildTopologyFor44`, `RecordingLogicalCapabilityTrainingAdmissionAuthority`, Domain.BUG and the native `TrainAndRegisterAsync` are kept; a maximum of two calls of the trainer, one PUBLISHED and one of the already allowed reservation refusals are expected. This is a diagnosis of the existing training publication, not a new comparative quality experiment and not a permission to replace training with a mock success. Two negative controls of the protocol (no go; an early exit of a child) do not call the trainer; they supplement, but do not replace the main training scenario.
5. It is forbidden to mend the test by removing the child assertions, by searching for the word Passed, by excluding it from the filter, by accepting GO_TIMEOUT or by increasing the delays without measuring the stages. If the measurements show a slow start of testhost, choose a separate startup deadline by the observation; do not change the budget of the training itself. The reason is now **OPEN**, and not "the environment is slow".

The future addressed commands from `C:/Projects/llm_mvp_core` (the build includes the restoration of the dependencies; then one parent test):

```powershell
dotnet build Tests/LlmFromScratch.Tests.csproj --configuration Debug
dotnet test Tests/LlmFromScratch.Tests.csproj --configuration Debug --no-build --no-restore --filter "FullyQualifiedName~Publication_TwoChildProcessesOneReservationOnePublisher" --logger "trx;LogFileName=parent-publication.trx" --results-directory experiments-v2/_runners/C03-PUB-REPAIR-attempt-0001
```

This is **not an executed command**. If the folder already exists, use the next free `attempt-NNNN`, do not erase the former results. The preliminary build must include the changed test owner; an old `--no-build` binary does not prove the repair. The report is in Russian: the time of each stage, the parent terminal, both child terminal/result, the number of actual trainer calls, the saved publisher and reservation loser, the remaining limit. The navigation over the skills, the waiting and the rule of the immediate execution of a direct "stop/next" is in [03](03-test-and-execution-contract.md). The executor uses its default model, it does not choose an additional expensive model.

## A concrete e2e path to check the transfer of the memory

The current consumer can already be named exactly: [InternalLlmGateway.InspectRouting](../../../../21.AgentInfrastructure/Loop/InternalLlmGateway.cs:80) → `SemanticTeachingPromptCompiler.Compile` → [DomainClassifierUnit.BuildRequestFromCompilation](../../../../23.SemanticCompilerAdapter/DomainClassifierUnit.cs:80) → `EncodePredicateProfile` → the registered or passed `DomainClassifierUnit` → the trained `Classify(int[])` → `MapDomain` → `ResolveAdapterWithFallback`. At confidence<0.30 Generic is chosen; the availability of the adapter is checked separately from the chosen domain. It is forbidden to replace this chain silently with the old `SemanticCompilerPipeline.Compile` with another overload.

The existing [DpcDomainClassifierLogicalUnitTests](../../../../Tests/DpcDomainClassifierLogicalUnitTests.cs:132) already describe the ordinary prompt→Arch/arch.lora and registry→Plan/plan.lora. Here their code was read; a new launch was not performed. Their labels deliberately override the keyword fallback, therefore this is evidence for the purpose **of checking the link with the memory**, and not an empirical accuracy of the semantic classification.

**The future extension of the same tests for C03, without a new architecture:** one source text from the existing fixture is `Fix the auth crash in the authorization endpoint`. First compile it with the real `SemanticTeachingPromptCompiler`, require a non-empty `EncodePredicateProfile`. Create independent A without training, B with one lesson `(profileCopyB, ARCH)` and C with one lesson `(profileCopyC, PLAN)`, using k=1. The profile for C is copied before any mutation of B. Call **InspectRouting with the source string**, do not pass manual slots into the gateway. For B Arch/arch.lora is expected before the event, after the mutation of the caller's array and after the rejected `Train([])`; for C, Plan/plan.lora. A records the ordinary fallback, it is not designated in advance as "a training error". For B/C the model registry contains the corresponding real fixture paths from the existing test; the change of the adapter must follow the label, and not the unavailability of a file. Keep the check of `UsedFallback` by the registry contract. Repeat the same scenario for the resolution through `InMemoryLogicalUnitRegistry`, without creating a third wrapper.

The budget of the two surfaces: **4 successful Train, 4 presentations of a lesson, 2 rejected empty Train, 10 InspectRouting** (5 each: A, B before the event, B after the mutation, B after the refusal, C). Two preparatory compilations plus 10 inside the gateway = 12 Compile. Do not add separate Classify unnoticed for the sake of the journal; the saved compiled IDs/profile, the assigned labels and the actual domain/adapter/fallback are enough for the diagnostics. The saving/restoration of this unit and the text generation of the LLM are not part of this budget; a native checkpoint API is not shown here. This is an addressed training regression coverage of the successful C03 transfer, and not a new quality result and not a permission to retrain the common router.

The owner of the future assertions is `Tests/DpcDomainClassifierLogicalUnitTests.cs`, for example `GatewayKeepsLearnedRouteAfterCallerMutationAndRejectedBatch` and the same case with the registry. The command after the build: `dotnet test Tests/LlmFromScratch.Tests.csproj --configuration Debug --no-build --no-restore --filter FullyQualifiedName~DpcDomainClassifierLogicalUnitTests`. The tests/command were not launched in this work. Keep the existing checks of the fallback and of the registry choice, do not change the expected domains for the sake of a green result. The overall accuracy on several domains, the training of the feature producer and fresh-load remain separate axes of R9; they are not closed by this narrow route.

## Strengthening of other cards without a substitution of the result

- The acceptance of the ownership/atomicity must name the full type of the owner, Train and the reading consumer; the same name of a method in a neighbouring project does not count as a transfer.
- A success of the child process does not replace the terminal of the parent test. The result of the broad filter is given next to the narrow one, including the failures.
- For a lifecycle repair the right answer known in advance is compared after a real Train, before/after the mutation or the refusal; the original untrained answer is not enough.
- A successful new batch checks replacement separately from append; an error of the batch gives no right to change the contract of an empty memory, of masks or of errors without an agreement.
- Any useful measured improvement is noted for its own metric and domain; the other changes are shown next to it. A dynamic reworking of code additionally requires that the quality and the training speed do not deteriorate, by the latest rule of the user.

These requirements are entered into the current general contract 03 and the addressed statuses of 102. New experiments, tests and product changes were not executed by this audit.
