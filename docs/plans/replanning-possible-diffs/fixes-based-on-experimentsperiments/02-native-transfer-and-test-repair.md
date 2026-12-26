# Transfer of new results into native tests

<!-- EXECUTOR-CONTEXT-120:START -->
## Mandatory entry before a new audit or assignment

[Contract 120](../fixes-based-on-experiments/120-executor-context-and-test-repair-contract-2026-11-02.md) is mandatory: before a new audit/assignment read freshly and in full local/canonical AGENTS, CLAUDE, the 12 main skills and the additional experiment-design/test-integrity by role; restore truncations. The model is the default one without an override. This entry does not permit a run and does not change the data, budget, commands or the queue.

Before any action read the chosen card in full and its local section 120, source/raw and the actual route producer→ordinary caller→learner→consumer; local HEAD, published SHA and dirty bytes are distinguished. The lists of skills below are additional, not an exemption from the full fresh stack of 120. The historical Tier3/vocab/split/UI/Git/model rules do not extend the current passport and authorization.

**The order of the self-check:** source SHA + dirty bytes → named producer/caller/learner/state/consumer → own positive/negative witnesses → full outer/nested expense → assigned ordinary/restore/E2E checks. On a failure save input/expected/actual/stack + source/assembly SHA before restore; fixture/outdated contract/regression/infrastructure separately, gold/threshold/Skip do not cure an error. An assigned transfer/QA/repair includes the build, discovery, tests and the correction of a filter, fixture or expected value according to an independent contract; a repeated permission for this is not needed. Compare the mandatory names with discovery and the results of the same build, keeping the whole assigned coverage. Hand over to the author any unavailable source data, a disputed contract or the need for a new API/scientific experiment; do not replace them with a convenient analogue. With the current task for documents only, a run is not permitted. The terminal of the same handle, a report in Russian, STOP/NEXT are immediate; future checks remain UNRUN.

**Preserving the setup:** do not repeat an exact recorded result; an old NOT_RUN does not rank above the current Q row. The full outer/nested budget and the independent gold stay with the card; a recount of raw data/a structural guard with Train0 does not replace the mandatory training cycle and does not get a fictitious Train. The executor must not invent commands, API and filters. The entry is mandatory also in the passed prompt of the chosen ID.
<!-- EXECUTOR-CONTEXT-120:END -->


Date: 23.10.2026. This is a plan, not a permission to execute. Reading base: `ff6ed114e49f275da50891b8dd13e9d9288a8692`. The new tests/helpers below are not created yet. Historical results are not results of the current product.

## The common part already exists

Use the [former contract, §1–9](../fixes-based-on-experiments/03-test-and-execution-contract.md) and its prerequisite [02§10](../fixes-based-on-experiments/02-learning-state-and-fixtures.md#native-build-prerequisite). Only new PlanIds and their matrices are added here. Do not rewrite the old package and do not launch its queue. Two sequential stages in `C:/Projects/llm_mvp_core`: A before the product diff, B after it; one checkout and one branch. `ARM` is provenance, not a switch of the new algorithm. Copies of the algorithm from the experiment are a source of comparison, not the product implementation in the test.

When implementation is allowed in the future: first the common harness/fixtures and capture A, then exactly the factor of the chosen ID, then capture B and the comparison. The actual source SHA, the hashes of the fixtures and of the loaded native DLLs are part of the receipts. A completed A is reused; do not repeat training because of a broken formatter, a save overload or the reading of a receipt. An unconfirmed source/binary mismatch is a concrete setup defect, not negative training.

## Exact addresses of the new parent plans

Namespace of the new classes: `LlmFromScratch.Tests.ExperimentFixes`. The file of each class: `Tests/ExperimentFixes/<Class>.cs`. Fixture root: `Tests/Fixtures/ExperimentFixes/v1/<Fixture>/`. First transfer the named frozen inputs byte by byte, record their SHA256 and source path in `manifest.json`; do not generate a different set to get the desired answer.

| PlanId | Class | Fixture |
|---|---|---|
| FIX-KR | RoutingLearnedKeyTransferTests | RoutingLearnedKey01 |
| FIX-FSR | FileStaticReceiverTransferTests | FileStaticReceiver01 |
| FIX-PQ | PosQuerySetTransferTests | PosQuerySetOnce01 |
| FIX-JO | TranslationJsonOptionsTransferTests | JsonOptionsReuse01 |
| FIX-IDX | TranslationIdentityIndexTransferTests | IdentityTrainIndex01 |
| FIX-QVA | QualityTermApostropheTransferTests | QualityTermApostrophe01 |
| FIX-HNQ | HnswQueryNormTransferTests | HnswQueryNorm01 |
| FIX-HCL | HierarchicalLocalHistoryTransferTests | HierarchicalLocalHistory01 |
| FIX-SVD | SvdDirectedTargetTransferTests | SvdDirectedTarget01 |
| FIX-IL | SftIngressLengthTransferTests | SftIngressLength01 |

Each class has two main Facts: `CaptureLearning` (exactly the assigned training matrix) and `CompareCompletedReceipts` (B-only, 0 Train/Forward/Generate). FIX-IDX additionally has one B-only `RepeatedIdentityStillLearns` with a separate budget from 52. Small checks of equalities/contracts from the corresponding plan are performed on the already captured states inside capture, and the comparison assertions read raw. New standalone fits for each assertion are forbidden. The classes of the neural [plan 41](41-neural-learning-resource-deltas.md) have their own matrix and budget.

The exceptions are listed explicitly: [FIX-IL, 55](55-supervised-ingress-length.md) has three additional B-only Facts `AdmissionContracts`, `AllDeferredDoesNotPublish`, `NativeAdmissionWiring`, without training. The native capture uses a frozen test fixture and the real IncrementalTrainer: A refuses, as expected, without updates, B makes 200. The product SFT admission and its wiring require the prerequisite FIX-MC; the research donor does not turn into a canonical parent. For the [addition to FIX-N63C, 54](54-correction-collision-measured-followup.md) its own matrix of the old ID applies, without a second assignment of the former 17. The new evidence receipts do not give the right to implement the prerequisites automatically or to launch their measurements.

## Commands of the future execution

The chosen ID defines one output: `C:/Projects/llm_mvp_core/artifacts/fbe/<PlanId>/attempt-0001/`, with `learning/A`, `learning/B`, `contracts/B`, `report.ru.md` inside. Extend `Tests.Support/ExperimentTransfer/Run-NativeAB.ps1`, planned by the existing package, with the named IDs, and do not create a separate launcher for each experiment. It assigns the test-only `XIIGEN_FBE_SOURCE_ROOT`, `XIIGEN_FBE_OUTPUT`, `XIIGEN_FBE_ARM`, `XIIGEN_FBE_PAIR_ROOT`; it explicitly binds the baseline SHA and the candidate SHA and writes the immutable intent/stage/binding according to the old §9.

In each stage: one Rebuild of the chosen Tests project, then discovery and one capture of the chosen class. Example **FIX-KR** (for another ID the substitution comes unambiguously from the table, not from a search by the executor):

~~~powershell
Set-Location -LiteralPath 'C:/Projects/llm_mvp_core'
dotnet build Tests/LlmFromScratch.Tests.csproj -c Release -t:Rebuild
dotnet test Tests/LlmFromScratch.Tests.csproj -c Release --no-build --list-tests --filter "FullyQualifiedName=LlmFromScratch.Tests.ExperimentFixes.RoutingLearnedKeyTransferTests.CaptureLearning"
dotnet test Tests/LlmFromScratch.Tests.csproj -c Release --no-build --filter "FullyQualifiedName=LlmFromScratch.Tests.ExperimentFixes.RoutingLearnedKeyTransferTests.CaptureLearning" --logger "trx;LogFileName=capture.trx" --results-directory artifacts/fbe/FIX-KR/attempt-0001/learning/A
~~~

After product diff/Rebuild B the capture command is the same, output `learning/B`; then exactly one `CompareCompletedReceipts`, output `contracts/B`. Discovery must find 1 assigned Fact; zero is an error. These are commands for a future harness context with assigned variables, not a ready launch command for a test that is not created yet. Rebuild ≤15 minutes; capture ≤5 minutes (if plan 41 sets another limit, its limit applies); comparison ≤1 minute. A deadline is a reason to check the state of one's own handle, not to declare the process killed or to restart it immediately.

## How to repair failing tests

Fresh failures were not measured: builds/tests were not launched in this research. The existing methods listed in the plans are addresses for the analysis of consequences, not an invented list of red tests.

1. Record the failing assertion, the actual output and the native assembly. Separate a compile/API break, a wrong former expected value, a difference of the trained state and a real regression. An archive host does not replace the product build.
2. Stable contracts (authority, tie order, instance null guard, checkpoint schema, held-out) are kept. When they fail, correct the factor, do not lower the threshold.
3. An expected value that literally pins the error being corrected is changed only to an independent gold from the named fixture, keeping the old example and a control next to it. Do not take the expected value from the actual B.
4. If a helper lost the training setup, restore the chosen compatible snapshot. For an in-memory learner without Save/Load perform the single assigned fit; do not call the JSON of an array a supported restore. Do not add "1000 steps just in case".
5. Show the known regressions QVA/FSR/IDX/HNQ next to the gain; do not weaken old checks to hide them. A narrow usefulness gives a candidate, not a general production admission.
6. Run the existing guards listed in the plan separately from the resource capture after B, by the exact method. Their own Train/Execute counters are separated into `guards-budget.json`; do not include them in the A/B cost. If an existing guard performs training, reuse it once and count the expense, instead of adding the same new check.

Assigned additional checks after B (the methods are named in 50–53; no row launches the whole test class):

| ID | Additional expense outside the main pair |
|---|---|
| FIX-KR | 3 existing guards: 0 Train, 3 ScoreAsync |
| FIX-FSR | 3 existing guards: 0 Train, 3 Label and 1 FeatureVector |
| FIX-PQ | 3 existing rule guards: 0 Train, 3 Predict on an empty memory |
| FIX-JO | 1 checkpoint guard: 1 batch/1 lesson, 1 translation flow; save/load without a repeated fit |
| FIX-IDX | Continuation guard: 2 batch/2 lesson/5 flow; the new RepeatedIdentityStillLearns: 1 restore/1 batch/1 lesson/1 flow |
| FIX-QVA | 1 scope guard: 1 TrainOnExample, 1 Verify |
| FIX-HNQ | 2 edge guards: 0 learner Train, 1 Add, 2 Search; save/load compares capture bytes without a fit |
| FIX-HCL | TooFewTokens: 0 fit; SmallVocab: 1 flat Bigram Train on 240tokens and 59Predict until the refusal of the vocabulary guard. Three full-size successful E05 Runs are not assigned here |
| FIX-SVD | No existing directed guard was found; the new matrix assertions read the already captured factors, 0 additional fits |

The runner builds the FQN filter only from these methods in one separate guards process after B, output `artifacts/fbe/<ID>/attempt-0001/guards/existing`. The new IDX guard has a separate output from 52. If the current source of a guard changed the number of training calls relative to this table, first reconcile the concrete diff and update the bounded work order; do not hide additional calls in setup. Build/discovery and ordinary JSON parsing are not presented as training. 41 has its own table of contract/learning calls.

## Mandatory prompt for the executor of every ID

Applies to all sections of the package, including 41. Implementation starts only after the user's direct permission for the chosen PlanId. The executor's model is the current default session model; do not choose another one. Read the concrete plan and this contract, and also `C:/Projects/llm_mvp_core/docs/skills/architect-behavior-classifier-SKILL.md`, `planning-session-startup-SKILL.md`, `plan-review-SKILL.md`, `generated-code-review-SKILL.md`, `code-examination-SKILL.md`, `prompt-patch-authoring-SKILL.md`, `human-readable-architecture-audit-SKILL.md`, `output-readability-gate-SKILL.md` and `human-communication-GLOSSARY.md` from the same folder. The exact paths/fixtures/tests are already chosen; analyse an unexpected conflict by these rules and do not create an alternative experiment.

Before continuing your own launch, check its handle/terminal state once. If it is running, use the standard blocking wait on the same handle; look for an available wait/status tool in the documentation of the environment. For Codex `exec_command` with session_id continue through `write_stdin`, for a yielded `functions.exec` use `functions.wait` with cell_id. Do not mix IDs of different tools. If the ordinary tool does not block, use a really available bounded wait, reconciling elapsed/status, instead of repeating an empty call. No background loop-monitor of your own, no polling of one file, no duplicate waiter and no invented work while waiting. Do not end the task with the phrase «жду уведомления» (waiting for a notification). Completion is checked by the exit/receipt of the same process. On a new turn first check whether it has finished.

STOP immediately ends the former task; NEXT switches to the explicitly named ID, not to the old row number. Do not finish the former reports/skills/manifest after a direct switch. Do not delete historical outputs. Use the saved trained state after a formatter/API-save error automatically: correct only the write/read and finish the report without a choice "train again or save".

Report in Russian: topic and recipient → A before/after and B before/after → useful axes → all deteriorations → the actual Train/readout budget → source/state/raw links → candidate and limits. 0→0 is not a measurement of successful training; partially correct tokens must be named partial explicitly. Any measured useful shift counts as a success of its own axis, but a single timing does not prove stable causality. A report/commit does not replace the completion of the allowed chosen transfer.
