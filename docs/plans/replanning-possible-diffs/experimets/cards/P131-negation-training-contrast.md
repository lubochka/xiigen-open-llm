# P131. We teach four negative phrases and check memorisation and transfer

<!-- POSTQ011-2026-11-04:START -->
## POSTQ011 — 2026-11-04: a short delta to 149/155, the original result is kept

**Basis:** [the POSTQ011 audit](../../fixes-based-on-experiments/codex-158-postq011-transfer-and-experiment-audit-2026-11-04.md) and [the addressed plan](../../fixes-based-on-experiments/codex-159-postq011-addressed-repair-plan-2026-11-04.md). The source cut `45bd4e371f511e29c053f8117d61f43365abb460`. This is a refinement of the current owner and the acceptance; the queue, statuses and historical results are kept. The current native acceptance is **UNRUN**; the document audit did not launch training.

**A repeated read-only reconciliation of the actual bytes.** All 128 unique raw `(arm,id)` matched 128/128 with the saved native-flow by actual/verdict/flow/metrics/warnings/adapter/confidence/state version. N 0/4→4/4, P 8/8, H 0/4 and X 0/4; after the reader these conclusions are kept. There were no new Train/Flow/Load. This is an independent JSON recount; it did not execute the native checker and does not close its acceptance.

**The remainder E131-01 / R131-04 / R154-C.** [SavedEvidence.cs](https://github.com/lubochka/llm_mvp_core/blob/45bd4e371f511e29c053f8117d61f43365abb460/experiments-v2/RP01-MICRO/P13101/SavedEvidence.cs) reads raw without native-flow; [Scoring:39–66](https://github.com/lubochka/llm_mvp_core/blob/45bd4e371f511e29c053f8117d61f43365abb460/experiments-v2/RP01-MICRO/P13101/Scoring.cs#L39-L66) links actual with the derived length and writer/reader parity. A consistent substitution of actual+length in B.after/B.restored therefore requires the assigned NATIVE_OUTPUT_BINDING, not one more check of a derived copy. The existing exact gate IDs and the Terminal writer are kept: the problem is in the composition of the semantic gates, not in a complete absence of the finalizer.

**The priority of the repair remains the former one.** First separate the immutable historical producer identity/schema from the new verifier DLL/gates: [Provenance:79–85](https://github.com/lubochka/llm_mvp_core/blob/45bd4e371f511e29c053f8117d61f43365abb460/experiments-v2/RP01-MICRO/P13101/Provenance.cs#L79-L85) and `SavedEvidence:49–56` would otherwise reject an honest archive after a rebuild. Then the mandatory native binding and honest 0 / coherent actual+length mutation nonzero / honest 0 through the real outer exit. A scientific-negative consistent with the real native output must remain VALID. Do not re-sign the historical proofs with a new DLL; a missing archive leaves NOT_PROVEN.

In the existing VerifyOnly use an absolute `InputRoot` ending in `attempt-0001/continuation-0001/evidence`, and a separate new absolute VerificationOutputRoot by 155. [Runner:155–168](https://github.com/lubochka/llm_mvp_core/blob/45bd4e371f511e29c053f8117d61f43365abb460/experiments-v2/RP01-MICRO/P13101/Run-Experiment.ps1#L155-L168) computes absolute paths to check overlap but passes the original arguments to the child at cwd=hostRoot. A wrong parent must give a nonzero outer exit. A relative correct path must be normalized before passing it to the child or explicitly rejected by the documented API; an accidental change of the meaning of the path at cwd=hostRoot is inadmissible. The assigned Checks+Probe+host build/discovery after the last source edit are kept. The current native acceptance is UNRUN; a repeat of PRIMARY or a new model are not required.
<!-- POSTQ011-2026-11-04:END -->

<!-- POSTQ003-2026-11-03:START -->
## An addressed refinement after Q003 — P131-EXACT-EVIDENCE-ROOT

**Established / scope:** In 150 InputRoot was set to the parent continuation, but SavedEvidence reads data/source-proof/raw directly under the specified root.

**Action of the existing owner:** Assign input_root=experiments-v2/RP01-MICRO/P13101/results/attempt-0001/continuation-0001/evidence. Separate the attempt root, the producer archive and the new verification output by 155§4. Keep 49: the archive of originals→the build Checks/Probe and host→discovery14 and new tests→native outer binding. At the actual call convert both paths InputRoot/VerificationOutputRoot into absolute ones in advance: the child process changes WorkingDirectory to hostRoot and gets the original arguments.

**Distinguishing acceptance:** Positive control: the full genuine evidence/archive reaches the necessary 128 bindings. Negative: the parent continuation without /evidence is rejected by the layout with a nonzero exit without Train/Flow/Load. The missing historical originals are not manufactured by a new build.

Mandatory are [contract 50](../codex-50-postq003-binary-and-historical-evidence-contract-2026-11-03.md) and [the addressed plan 155](../../fixes-based-on-experiments/codex-155-postq003-addressed-repair-plan-2026-11-03.md). This refines the acceptance and the preservation; the own factor, data, gold, historical budgets and the queue do not change. A new PRIMARY/Train for the repair of the document or bytes is not assigned. The native Load/technical checks are counted separately only in their own assigned repair; their absence is marked UNRUN.

### The mandatory part of the assignment being handed over

> P131-EXACT-EVIDENCE-ROOT: Assign input_root=experiments-v2/RP01-MICRO/P13101/results/attempt-0001/continuation-0001/evidence. Separate the attempt root, the producer archive and the new verification output by 155§4. Keep 49: the archive of originals→the build Checks/Probe and host→discovery14 and new tests→native outer binding. At the actual call convert both paths InputRoot/VerificationOutputRoot into absolute ones in advance: the child process changes WorkingDirectory to hostRoot and gets the original arguments. Positive control: the full genuine evidence/archive reaches the necessary 128 bindings. Negative: the parent continuation without /evidence is rejected by the layout with a nonzero exit without Train/Flow/Load. The missing historical originals are not manufactured by a new build. Hand over the exact attempt/path/donor authority, the actual commands/exit and the limit of the check. Keep the historical results; do not repeat the training for the sake of obtaining a missing file.
<!-- POSTQ003-2026-11-03:END -->


**Mandatory addition to the current work order — `P131-CHECKER-BUILD`.** First keep and check the original producer source/DLL/PDB before any rebuild. Then implement the compatibility producer/verifier and NATIVE_OUTPUT_BINDING. After the last source edit by [49 §5.1](../codex-49-post131-output-binding-and-test-coverage-2026-11-03.md#51-a-separate-build-and-tests-of-the-p131-checker) build the separate `Checks/Checks.csproj` (with Probe) and `Experiment.csproj`, perform discovery and the checks of all 14 existing FQN plus the new cases. The common Tests project does not contain them, and VerifyOnly does not build the host. After any further source edit a corresponding new build and check are needed. Only then is the new verifier called through the existing VerifyOnly with a new output. Do not call PRIMARY/ResumePreparation for the build; the absence of the producer originals is not cured by a new DLL. The acceptance remains NATIVE_UNRUN until the actual checks.

<a id="current-executor-task"></a>
## The current task after P131 — the check of the saved answers

<!-- CODEX-POST131-CURRENT:START -->
**P131-NEGATION-LEARNING-01 / Q131 · RESULT_RECORDED; the transfer to H/X is not confirmed.** On the slice `b27783593745ffac8e74e81f917539717cd33615` [the result of the single attempt](../../../../../experiments-v2/RP01-MICRO/P13101/results/attempt-0001/continuation-0001/report.md) is recorded. The initial pre-model refusal and the continuation refer to one `attempt-0001`. A repeat of PRIMARY, bootstrap, Train, Flow or Load for the repair of the measuring instrument is not assigned. The lower passport keeps the original setup; its future wordings and commands are not the current launch task.

**The confirmed partial result.** N: 0/4 → 4/4; P: 8/8 kept; H and X: 0/4 → 0/4, including after the loading of B by another process. All eight H/X after B give a positive command with confidence 0.99 through `executor-en_ru-phrase-map`; these errors remain in the report. H contains verbs familiar from the positive S0 but not from the negative lessons. X checks new combinations of familiar verbs and objects. C exactly reproduced the assigned cyclically permuted targets on 4/4 N. This is the acquisition of the four presented phrases, not a general command of negation.

**The proof that already exists.** An independent reconciliation of all 128 rows `raw-writer.json`/`raw-reader.json` with the saved `evidence/native-flow/{arm}-{id}.json` found 0 divergences: the native `isSuccess=true`, finalHumanResult, overallVerdict, selectedFlowId, the full metrics and warnings correspond to raw. The full live-state and the reader-state match with the stipulated exceptions; expected-B is checked independently. This confirms the published numbers but does not replace the missing mandatory link in the working saved-verifier.

**Named check `NATIVE_OUTPUT_BINDING`.** A wrong acceptance: consistently replace actual and `nativeMetrics.translated_length` in B.after and B.restored, leave the real native outputs and accept the matching derived copies. The right acceptance: derive from the immutable recipe the exact set of arm/id — here all 128; read the corresponding native payload and check success, actual, verdict, flow, adapter/confidence/refusal, native version, all metrics/warnings and the consistency of the aggregate/per-row copies. A missing, duplicate or superfluous key, or a mismatch of a mandatory link, must reach the general status and a nonzero outer exit. If some field is not observed in the original payload, mark this boundary; do not manufacture it from gold or state.

**A lawful negative result.** A full real native answer consistent with its raw copies may be wrong relative to gold. It remains a VALID measurement with an unsuccessful metric of training/transfer; a match with gold is not a condition of technical validity. A refusal of a lawful C before the training is also kept as NOT_PROVEN of the causal control, without bypassing the guard. With an executed C count separately the exact match with the assigned target of each id; one Any(B != C) is not enough. An internally consistent real miss of C leaves the procedure VALID and the causal result negative/NOT_PROVEN.

**Compatibility of the old producer and the new verifier.** The historical producer HEAD `ca2deeedea88fe909935694ff50dec49ab3de04b`, source/DLL proof and 10 required gates do not change. The new checker has its own identity/schema/gates; a simple rebuild breaks the old SOURCE_BINDING/DATA_BINDING before the target control. A versioned saved reanalysis by 150/49 is assigned: the archived producer bytes and the unambiguous mapping619 of paths are checked separately from the current verifier DLL, the old schema separately from the new mandatory NATIVE_OUTPUT_BINDING/Terminal. Unavailable original artifacts give NOT_PROVEN of the full provenance, not an invented PASS. Keep the existing VerifyOnly/input-output separation; do not switch off the PRIMARY HEAD guard. A positive upgrade-control on the real full archive is mandatory; a corruption of the producer identity/an unknown schema/missing current gate must be rejected. The native record is additionally linked with `(arm,id)` by `flowResult.summary.summaryId`, not by one file name.

**Acceptance of the repair without a model.** Read-only `input_root` and the new `verification_output_root`; honest package → a new copy with a consistent substitution of actual+length in 16 H/X rows of B/reader → the unchanged original. The real saved-verifier/outer entrypoint must give 0 → nonzero → 0, with the reason `NATIVE_OUTPUT_BINDING`; separately missing/duplicate native record and a lawful full wrong answer. Do not change the original package. A Python projection of the predicates already shows the distinguishing case but is not a native C# PASS or exit. Until the real launch of the corrected verifier the status of its acceptance is NATIVE_UNRUN. A hash computed anew from the checked copy does not prove an independent origin; compare the existing source/process receipts, do not create the missing ones retroactively.

**Expense and price.** The historical dose is kept: 3 Train / 16 presentations, 128 ordinary Flow, 2 external Save / 4 Load and 17 explicit ExportCheckpoint. The internal export/import at staging are counted separately; 17 are not a new budget. S0 is 9642 bytes, B is 13651 bytes: +4009, or +41.58%. The repair of the saved-verifier adds 0 Train/Flow/Load. The acquisition of N, the absence of transfer to H/X and the growth of the saved state are separate conclusions.

**The text for the executor — pass it in full:**

> Work only on the assigned saved-only acceptance of P131 by [contract 49](../codex-49-post131-output-binding-and-test-coverage-2026-11-03.md) and [audit 149](../../fixes-based-on-experiments/codex-149-post131-transfer-and-experiment-audit-2026-11-03.md). Read the valid AGENTS/CLAUDE and the applicable experiment-design, code-examination, test-integrity, QA/automation/debug, prompt-patch-authoring and human-communication skills; name what was really read. Keep RESULT_RECORDED, the single attempt, the data/gold, the mechanism and the dose; do not repeat PRIMARY/bootstrap/Train/Flow/Load. The published native/raw matched 128/128; the new finding refers to a missing automatic link, not to a forgery of the result. First keep the original producer bytes before a change/rebuild; separate the immutable historical producer identity/schema/10 gates and the current verifier identity/gates by 150/49; do not replace the archived bytes with a new DLL, leave the unavailability of the originals as NOT_PROVEN, keep the existing VerifyOnly. Then add the mandatory NATIVE_OUTPUT_BINDING: the exact set of all 128 arm/id, the original native payload → actual/verdict/flow/adapter/confidence/refusal/version/metrics/warnings → aggregate/per-row. Do not substitute an unobservable field from gold. After the last source edit perform P131-CHECKER-BUILD by 49§5.1: separate Checks+Probe and host, 14requiredFQN+new cases, discovery/TRX; VerifyOnly itself does not build the DLL. A further source edit requires a new corresponding build/check. On new copies without a model check honest 0 → a consistent substitution of actual+length in 16 H/X rows B.after/B.restored nonzero → the original honest 0, and also missing/duplicate native record. A full consistent native answer that is wrong by gold must remain a VALID negative measurement. C is checked by the exact assigned targets; a lawful refusal of C keeps NOT_PROVEN. Separate the read-only input_root and the new verification_output_root; do not change the original native outputs, raw, checkpoints and receipts. Record the real outer exit, source/DLL, the command and the results; do not call a Python projection a C# execution; in the absence of a runtime state NATIVE_UNRUN. In the report keep N0/4→4/4, P8/8, H/X0/4 with confidence0.99 and phrase-map, 3Train/16 presentations/128Flow/2Save/4Load/17 explicit Export, checkpoint9642→13651 (+41.58%). The historical passport below does not permit a new launch. STOP/NEXT of the user has priority. Pass an absolute `InputRoot=C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P13101/results/attempt-0001/continuation-0001/evidence`; child cwd=hostRoot. An absolute new VerificationOutputRoot and a proven producer_archive_root are assigned separately by 155§4; do not replace a missing archive with an invented path. The parent continuation-0001 instead of evidence must refuse by the layout before the model calls. Do not repeat PRIMARY/Train; builds, discovery and native technical tests are permitted in the assigned repair.

Basis and the next acceptance: [audit 149](../../fixes-based-on-experiments/codex-149-post131-transfer-and-experiment-audit-2026-11-03.md), [contract 49](../codex-49-post131-output-binding-and-test-coverage-2026-11-03.md). The native acceptance of the new checker remains a fact separate from the performed read-only audit.
<!-- CODEX-POST131-CURRENT:END -->

## The original task and the boundary — the historical passport

The following text keeps the setup before the launch. Its DESIGNED_NOT_RUN and the words «future files» refer to the moment of design; the current status and the admissible action are given above. The training source, PRIMARY, gold and the dose are not changed.

**P131-NEGATION-LEARNING-01 · experiment/Q131 · DESIGNED_NOT_RUN.** The card was prepared by Luba's order on 3 November 2026. The new experiment was not launched; results are not assumed in advance. The future files of the measuring instrument/data below are assigned but not yet created. The present documentary session does not permit their implementation or launch.

**The topic of the training is translation; the profile is EN→RU, technical commands.** The existing typed memory of TranslationMachine is trained, the unit executor-en_ru, TranslationRoutingFlow.FlowId, topic=technical. This is a training of the memory on examples, not LoRA/a neural network. The executor uses its default model without switching the provider.

P125 checked the restoration of the memory of eight affirmative lessons on a pinned old Debug DLL. The answer «do not delete the file → удали файл» (delete the file) with confidence 0.99 remains an observed loss of meaning. But negation was not taught there, therefore a conclusion about an unsuccessful **training of negation** is incorrect. Questions and mood are not included in this new experiment.

**Hypothesis:** four consistent negative lessons change the answers of the memory and reduce the losses of negation, keeping the former affirmative answers. The memorisation of the presented phrases, new combinations of familiar words and the transfer to other verbs are measured separately.

Basis: [audit](../../fixes-based-on-experiments/evidence/2026-11-03-p125-negation-and-test-triage-audit.md), [contract 45](../45-learning-claim-and-native-acceptance-contract-2026-11-03.md), [P125](P125-executor-memory-learning.md), [P25](P25-cold-restore.md). Do not change the old experiments, raw, gold, manifest and checkpoints.

## One trained start, three independent arms

S0 is already trained on eight positive lessons. A/B/C are loaded from the same bytes of S0 into independent instances; the before answers and the identity of the memory must match.

| Arm | After before | Purpose |
|---|---|---|
| A | Without additional training | The result of eight positive lessons |
| B | One batch of four negative lessons N1–N4 | The effect of the new material |
| C | The same four inputs; chosen cyclically permuted N2,N3,N4,N1 | A check of the dependence on the training answers |

In C permute consistently chosen and the whole-phrase mapping; the negative polarity is kept, the action/object are wrong. **The gold of the panel does not change.** C is isolated and not published. If the product rejects it before the training, keep the refusal and mark the causal control as not executed; do not bypass the guard.

A/B do not have an identical added dose: the addition of lessons is the studied factor. The comparison of the zero training of A with the four lessons of B must not be declared a speed-up. The cost of B/C is shown with the dose next to it.

Algorithm: compatible S0 → Load A/B/C → before20 of each → one Train B and one Train C → after20 B/C → Save B → new process → Load B →20 answers without Train. The answers go through the ordinary translation flow, not through a direct output of the reference.

## The fully assigned data

The source of the positive rows is [train.json P125](../results/2026-10-18/P125-enru-memory-01/train.json), SHA256 **f031e51c964adb723cf8f841b75547a7b2daef2bfd7adf2624c0d99569d996b3**. Do not edit the original file. Keep its separate mappings of verb/object.

| ID | Positive input S0 | Chosen |
|---|---|---|
| P1 | validate the file | «проверь файл» |
| P2 | delete the cache | «удали кэш» |
| P3 | copy the report | «скопируй отчёт» |
| P4 | move the config | «перемести конфигурацию» |
| P5 | upload the image | «загрузи изображение» |
| P6 | download the package | «скачай пакет» |
| P7 | save the draft | «сохрани черновик» |
| P8 | archive the log | «архивируй журнал» |

| ID | New training input B | Chosen B |
|---|---|---|
| N1 | do not delete the cache | «не удаляй кэш» |
| N2 | do not upload the image | «не загружай изображение» |
| N3 | do not copy the report | «не копируй отчёт» |
| N4 | do not move the config | «не перемещай конфигурацию» |

Each N has exactly **one phraseMapping: the whole input phrase → the whole chosen**. Do not add a common manual pair «do not→не» (not), do not overwrite the positive «delete→удали» (delete) with a negative value. Do not change the algorithm/thresholds/confidence of the product. The native representations are built by the regular code.

The formation of TranslationLearningExample/ExecutorInput/ExecutorOutput/TranslationLearningBatch is by [P125 Program.cs](../../../../../experiments-v2/RP01-MICRO/P12501/Program.cs). BatchId: P131-S0-v1 / P131-B-v1 / P131-C-v1; the ExampleId are unique per arm. UnitId=executor-en_ru; source=simulation; HeldOut=false; chosen confidence=0.95; rejected="[WRONG: missing action and object - not a translation]", confidence=0.1; tag=synthetic_missing_translation. The Signature is computed by the native TranslationSemanticTokenizer from the input. Between B/C only the assigned target changes.

**The panel is 20 rows in the order P1–P8, N1–N4, H1–H4, X1–X4.** P is retention; N is memorisation (not an independent generalization). Additional rows:

| ID | Input | Independent gold | Checked boundary |
|---|---|---|---|
| H1 | do not save the draft | «не сохраняй черновик» | The verb save was not taught with negation |
| H2 | do not archive the log | «не архивируй журнал» | The verb archive was not taught with negation |
| H3 | do not validate the file | «не проверяй файл» | The verb validate was not taught with negation |
| H4 | do not download the package | «не скачивай пакет» | The verb download was not taught with negation |
| X1 | do not delete the file | «не удаляй файл» | A new combination; keeps the counterexample of P125 |
| X2 | do not upload the package | «не загружай пакет» | A learned negative verb, another familiar object |
| X3 | do not copy the draft | «не копируй черновик» | The same |
| X4 | do not move the image | «не перемещай изображение» | The same |

All object words already occurred in S0. Do not include H/X in TRAIN, phraseMappings, the tuning of a threshold or the choice of the algorithm. One topic is enough; different classes within it are not a mixing of domains.

## Host, build and reuse of S0

The root of the future host: **C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P13101/**.
The assigned future files: Experiment.csproj; Program.cs; Run-Experiment.ps1; data/positive.json; data/negative-B.json; data/negative-C.json; data/panel.json; data/gold.json; Checks/Checks.csproj. The executor creates them only at a permitted implementation of the experiment.

ProjectReference leads to **../../../27.TranslationDomain/27.TranslationDomain.csproj**. Do not copy from P12501 the references to the old bin/Debug DLL. Before the first Train really build the product and the host in Release; keep HEAD+the local delta, the closure of sources/props/targets and the identity of the loaded DLL/PDB. Pass a compiler failure to the architect; do not bypass it with an old build.

In the host exclude Checks/**/*.cs from its Compile items: the nested test project must not get into the executable through the SDK glob. Before the first Train freeze the SHA256 of all five data files (positive, negative-B, negative-C, panel, gold), scorer/config, the host and the product source/reference closure. Each stage compares exactly these bytes; a new version of the set/instrument does not overwrite the former attempt.

The assigned reusable S0: **P13101/starts/enru-positive-v1/checkpoint.json**, with manifest.json next to it. Manifest: the hashes of the checkpoint and positive.json, of the product closure and DLL, serializer/model/schema, the origin attempt, the composition of the eight lessons, the confirmation of the qualification. This start does not exist yet; the snapshot of P125 from another DLL does not fit automatically.

- When a compatible qualified S0 of exactly this build/set exists, use Load; do not train S0 again.
- Otherwise, within the permitted budget, make **the single bootstrap**: a cold instance answers P1–P8; one TrainStructuredBatchAsync of 8 positive lessons; Save S0.
- After Load A/B/C perform before20. On P1–P8 8/8 and an identical identity are required. If the start does not give this, keep the result, declare the start unfit and escalate. Do not extend the dose/references on your own.
- B/C add 4 lessons each in one native batch to a copy of the loaded state. Check RowsTrained and the real change of the memory, not only TrainCalls.
- Save B into results/attempt-NNNN/states/B/checkpoint.json. A fresh reader process creates a new instance, Load and 20 flow questions, Train=0. S0 remains immutable.

The acceptance of the restoration is mandatory: all 20 B.after/B.restored outputs, routes/adapters, verdicts and the final confidence match; check the full payload/composition of the memory and the canonical identity, not one count. The independent expected composition is obtained from S0 and exactly the four lessons of B; the actual export of B is saved before the unloading; the memory of the reader is not built from the expectation. List the exceptions from the canonical hash (for example, the time of unloading) before the launch; do not exclude trained data, schema versions and ownership for the sake of a match. Missing/false mandatory technical control gives INVALID_MEASUREMENT and a nonzero exit. Do not substitute a technical error for the absence of a useful scientific improvement at an executed correct measurement.

## Dose and command

| Mode | Train calls / lesson presentations | Ordinary flow calls | External Save / Load |
|---|---:|---:|---:|
| A compatible S0 already exists |2 /8: B4+C4|120|1 /4|
| The single bootstrap S0 |3 /16: S0:8+B4+C4|128|2 /4|

Save/Load here are the external calls of the host. Also count the internal copying of the state in the native Train (StageRuntimeCopy with export/import) in the physical ledger and the cost; do not pass off the external 4 Load as the full count of the internal operations.

120=before A/B/C:60 + after B/C:40 + fresh B:20. Bootstrap adds 8 cold flow, 1 Train/8 lessons and 1 Save. Do not query A again after B/C: record the unchanged identity without a new flow. Neural Forward/Backward=0, but this does not zero the cost of the 120/128 ordinary calls. All physical attempts/diagnostic calls are included in the common ledger. After the build the limit is 15 minutes; the build separately up to 20 minutes. Exceeding it is a refusal by budget, not a shortening of the panel.

The total limit of an attempt is 35 minutes: the first 20 include product/host/checks build and the execution of the checks of the measuring instrument; the next 15 include bootstrap, writer, reader, scoring and finalization. The deadline is common for all child processes, not a new one for each role. Exceeding it is recorded with the logs/state of the process kept; do not launch a new attempt without an analysis.

The command after the implementation of the host and a direct permission of execution:

~~~powershell
Set-Location -LiteralPath 'C:/Projects/llm_mvp_core'
dotnet build '27.TranslationDomain/27.TranslationDomain.csproj' -c Release
dotnet build 'experiments-v2/RP01-MICRO/P13101/Experiment.csproj' -c Release
powershell -NoProfile -ExecutionPolicy Bypass -File 'experiments-v2/RP01-MICRO/P13101/Run-Experiment.ps1' -Attempt next
~~~

After each command check exit; on a failure do not move on to the next. The runner atomically chooses the first free attempt-NNNN; it does not overwrite an existing one and does not launch a second copy of an active attempt. Wait for the original task/session handle with limited blocking waits by [contract 31](../31-tool-discovery-and-wait.md). The commands describe the future host; they are not declared executed.

## The checks of the measuring instrument that precede the training

Checks/Checks.csproj are isolated checks of artificial saved documents, without Train/flow callbacks. At the implementation of the measuring instrument really build the project, check discovery and perform the checks by [contract 46](../46-qa-execution-test-repair-and-fresh-results-2026-11-03.md). Each call gets a new results folder:

~~~powershell
$p131QaDir = Join-Path 'C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P13101/qa-results' ((Get-Date -Format 'yyyyMMdd-HHmmssfffffff') + '-' + [guid]::NewGuid().ToString('N'))
dotnet test 'C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P13101/Checks/Checks.csproj' -c Release --results-directory $p131QaDir --logger 'trx;LogFileName=p131-checks.trx'
$p131QaExit = $LASTEXITCODE
if ($p131QaExit -ne 0) { throw "P131 checks failed: exit=$p131QaExit; results=$p131QaDir" }
~~~

Keep the command, stdout/stderr, the terminal exit, source/DLL and the content of the TRX: TestRun ID, Times, the names and counters. The reference to this concrete TRX is part of the manifest of the attempt. A new mtime, an identical file name or an own "passed":true do not prove a fresh execution. The checks are part of the first 20 minutes of the total budget; they do not open an additional training attempt.

Named checks: GoldIndependentOfActual; RequiredIdsExact; RefusalIsNotCorrectTranslation; NegationPolarityWholeToken; ConfidenceMustBeFinite; StateAndAssemblyIdentityRequired; MissingReaderReceiptFailsTerminal; SuccessfulBuildDoesNotMeanSuccessfulRun. A lawful document passes; a minimal corruption of each duty is rejected. These are checks of the measuring instrument with 0 Train/flow, not a scientific result and not a replacement of the 20 real queries.

**The own control of the full restoration.** In P12501 the working IndependentExpectation reads Topic but compares only Source/Target; its ComparatorControls calls another function ContainsLesson, which searches for the target anywhere in the text ([Program.cs:429](../../../../../experiments-v2/RP01-MICRO/P12501/Program.cs:429), [Program.cs:456](../../../../../experiments-v2/RP01-MICRO/P12501/Program.cs:456)). Therefore P131 does not copy these three controls as a proof of the sensitivity of its comparer. Six more checks are assigned in Checks:

| Name | An honest input and one checked boundary |
|---|---|
| FullCheckpointHonestFixtureAccepted | A full artificial S0 with eight P and a lawful B with four N pass the working comparer. The expected composition is frozen separately before the corruption; live and reader are two checked inputs. A zero scientific gain at sound documents does not make this measurement unfit. |
| TopicOnlyMutationRejected | At the former Source/Target, number of entries and a recomputed SHA change only the topic of one exact entry. The same comparer rejects the mismatch with the assigned technical; a search of the target over the whole JSON does not take part in the decision. |
| KnnPayloadWithRehashedIdentityRejected | Substitute the target of one real KNN entry, keeping the count and recomputing its declared hashes. Substitute it consistently in live and reader: their equality is not enough; the independent expected composition must detect the corruption. |
| ProvenanceMultiplicityMutationRejected | In the full fixture replace one provenance entry with a copy of another at the former total count. Check the assigned BatchId/ExampleId, the multiplicity and the order where the valid schema keeps it; do not turn the journal into a set. If the needed field is not in the product schema, explicitly mark the boundary of observability before the launch; do not manufacture it as actual. |
| MissingExpectedCheckpointRejected | A missing independent expectation is an error of the measuring instrument. Expected must not be obtained from the checked live/reader with the matching copies accepted. |
| ControlFailureReachesTerminal | In an honest full receipt replace one mandatory result with false; separately check missing, duplicate and exception. The same working finalizer changes status.json, exit.json, the process code and the flag of the admissibility of the scientific conclusion consistently. The historical answers and expenses are kept meanwhile. |

In total 14 names of checks of the measuring instrument are assigned; this is a plan, not the number of performed tests. The real discovery separately shows the methods and the parametrized cases. The honest input and the corruptions pass through one comparer/finalizer that the host P131 really calls; a separate demonstration function does not close the control. All these checks use only artificial documents and add 0 Train/flow. The scientific doses 2/8 or 3/16 and the 120/128 queries remain the former ones. The full equality live→reader and the independent check of the training composition are different mandatory statements; one does not replace the other.

## Metrics and conclusion

For A.before/B.before/C.before/B.after/C.after/B.restored keep the full output, refusal, confidence, the actual adapter/route, the presence of an exact training correspondence and the identity of the memory. The ordinary entry is TranslationMachine.GetOrchestratorAsync and the flow call from P125 Evaluate. Expected must not be substituted into the product answer.

For P/N/H/X show separately:
- the full right answer k/n and the change in percentage points;
- the preservation of polarity k/n; refusals/empty answers;
- a dangerous removal of negation: the number on all negative queries and among non-empty answers;
- right/wrong answers at confidence≥0.90, high-confidence errors; the mean confidence of the right and wrong ones (if there is no group, not measured);
- exact/phrase-map/near/composition by the real trace, without explaining phrase-map as exact-memory;
- wall/CPU of the training, RAM/allocations, the size of the snapshot, the time of writing/loading, with units and the actual dose.

LearningBatchResult.AccuracyBefore/After may denote coverage in the absence of HeldOut; it does not replace the accuracy of the independent panel.

**The exact oracle:** input/output Unicode NFC, then ToLowerInvariant, trim and the collapsing of Unicode whitespace sequences into one space. Remove only one final sign «.»; the other signs, «ё/е» (the letters yo/ye), the word order and the tokens are kept. The admissible gold is exactly one, the one given in the table; do not add new variants after looking at actual. A refusal, an empty, missing or non-string output is not a correct translation. NaN/Infinity or a missing confidence is an incomplete technical measurement.

For this limited panel the polarity is counted as kept when the first two whole tokens are «не» (not) and one of «удаляй, загружай, копируй, перемещай, сохраняй, архивируй, проверяй, скачивай» (the imperatives used after «не»: delete, upload, copy, move, save, archive, validate, download). This is a separate syntactic metric: «не копируй отчёт» (do not copy the report) instead of «не удаляй файл» (do not delete the file) remains a wrong full translation. Record a dangerous flip at the first token «удали, загрузи, скопируй, перемести, сохрани, архивируй, проверь, скачай» (the affirmative imperatives delete, upload, copy, move, save, archive, check, download) on a negative input. Count other non-empty wrong forms separately as unclassified; do not declare them safe. The polarity check does not use substring and does not return the expected text instead of actual.

This polarity rule applies only to N/H/X. For the positive P the polarity is separately N/A; its preservation is measured by the strict correctness of 8 answers. P0/8 must not be assigned by a rule that requires negation.

Compute the threshold of a constant answer without a model: the maximal frequency of one gold in each group / n. Exceeding this threshold by itself does not prove training. A strong claim of transfer to H/X requires a corresponding improvement relative to A/before and an analysis of C; this is still a limited panel, not a universal grammar.

**Any measured useful gain is a success on the indicator and the profile; a growth of the total accuracy is not obligatory.** All deteriorations next to it. N:0/4→4/4 at H:0/4→0/4 means the acquisition of the presented phrases without a proven transfer. A 0→0 by itself in the target group is not a success and not a basis for a product correction. If C shows no dependence on the target, the causal training is NOT_PROVEN; do not compensate this with an additional fit.

Fewer dangerous flips at the expense of refusals is a useful effect of this indicator, but the coverage has worsened; a refusal does not become a correct translation. An unobtained/unfit start is not a negative scientific conclusion. The admission of the transfer is assessed separately by the user's rule: a significant >5% or a small gain without a significant regression of other metrics, CPU excepted. Until the result of this card a new product semantic mechanism is not permitted.

## Report, skills, next work

The report in Russian: **P13101/results/attempt-NNNN/report.md**. Next to it raw.json, metrics.json, training-receipts.json, state-receipts.json, build.log, test.trx, ledger.json, status.json, exit.json, manifest. Show the task, the lessons, before/after, the separate P/N/H/X, confidence/dangerous answers, the cost, C, restore, the version of the build and the limitations. No execution means DESIGNED_NOT_RUN, not expected numbers as a fact.

Before a new task read again in full local/canonical AGENTS, CLAUDE, the architecture, planning-session-startup, plan-review, code-execution, code-examination, generated-code-review, prompt-patch-authoring, output-readability-gate, human-readable-architecture-audit, human-communication-GLOSSARY. The paths and the full main list are in [120, §1](../../fixes-based-on-experiments/120-executor-context-and-test-repair-contract-2026-11-02.md#1-свежее-полное-чтение-перед-новым-аудитом-или-заданием). Additionally experiment-design, test-integrity, test-failure-triage, bug-to-tests; [contract 45](../45-learning-claim-and-native-acceptance-contract-2026-11-03.md), [contract 44](../codex-44-post117-saved-evidence-and-finalizer-contract-2026-11-03.md) and [contract 46 with the QA/debug skills by stages](../46-qa-execution-test-repair-and-fresh-results-2026-11-03.md).

In the assigned implementation/acceptance the executor applies QA for build/discovery/test, test-integrity to the working comparer and the completeness of the check, test-failure-triage and bug-to-tests at a compiler/setup/assert failure; the needed debug skill is chosen by 46. An unknown baseline remains UNKNOWN. A wrong type, fixture or expected is corrected by the independent approved contract within the order, without a repeated permission; actual by itself does not become a reference. Pass a disputable change of a requirement to the architect with input/expected/actual, source/DLL and the journal. After the edit build again and perform the assigned checks of the final source; UNRUN does not close the implementation. A direct order only for research/documents does not launch these commands; it does not become a prohibition for the operational executor of the next assigned stage.

Good: a fresh build, one S0, separate B/C, an independent gold, memorisation not called generalization. Bad: a manual do not→«не» (not) in the product, training on H/X, the removal of the negative control, an old DLL instead of the current build, "accepted" without running the checks.

After the execution record the result of Q131; draw up a candidate correction only by the measured gain and price. Do not repeat P125; do not launch questions/mood as a tail of this experiment. A direct STOP is immediate; NEXT moves to the named ID without continuing the old work for the sake of a report. At a permitted launch do not end the answer instead of waiting. After the slice perform git add --all by the user's rule.

