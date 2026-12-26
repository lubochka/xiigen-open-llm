# After P113: execution of transfers, precision of experiments and errors of acceptance

**The late publication base is 3499063:** the author of the next commit already reports a product exclusion of zero-weight pairs; three new native checks remain UNRUN. This code is kept, but its implementation was not re-attested by this audit. R08 now sets the acceptance of the transfer that appeared; the defects of the experimental copy P114 remain separate. The scientific slice and the checked M03 pin are not extended. Details are in the publication reconciliation.

## The last reconciliation of the source before publication — 1aaa3bc

On top of b8c76da a commit `1aaa3bcde570b393e012c6f63dd3c31940a9e7ae` appeared with an implementation of M03. The canonical main builder, a separate PairId, a number of readers/imports, the refusal of collisions and the removal of the PAIR bypass of the floor are already in the source. They must not be assigned again as absent. The author left all six native checks UNRUN; version/default, the reaching of the candidate N16, RULE and the behavioural acceptance remain open. For N15 the main builder case is corrected, for N17 the former cause of the early PAIR refusal; this is SOURCE_IMPLEMENTED / NATIVE_UNRUN.

In the same narrow reconciliation **N18** was found: the new collision-preflight calls TryGetProperty on `[]`/`null` and throws an InvalidOperationException instead of the former managed typed contract. The repair is included in R09. In total the package contains 18 findings on three pinned slices, with a separate current status for each. The scientific part is still limited to 21007e25/b8c; Q129 and the forecast of 39 AddPair did not change. Details and six source hashes are in the [publication reconciliation](../../../../experiments-v2/_audits/2026-11-02-post113-audit/publication-reconciliation.md).

## Publication reconciliation: P114 and the new M03 are already taken into account

During the audit core advanced to `b8c76da72257d07fd13c11353de78f9cae355415`, and planning to `ef93337f29f763ace9e97f09ec701575a0b47a23`. The main evidential slice below remains 21007e25; the delta was checked separately. It contains P114, the preparation of M03 and the independent plans 130–133. Our documents received the numbers 134–136; the already published plans are kept as subject owners, and their acceptance is strengthened.

Now the 130 unique Q contain 114 recorded results (including the partial Q002) and 16 DESIGNED_NOT_RUN; the first unrecorded one is Q115. P114 was not repeated. The saved B coincides with P-onlyC, but the final PASS does not apply all mandatory controls and the full expense. In the new M03 tests the contract is changed, and the full migration and the native gate are not completed.

| ID | Finding in the delta | Proof and the required repair |
|---|---|---|
| N10 | P114 ReceiptVerifier accepts a NaN denominator/normalized weight | Source-equivalent false comparison; R08a finite guard, the historical finite result separately |
| N11 | The P114 copy with activeCount 0 reaches AdamW, although the policy declares no-update | Reachability of the branch, not a measured movement of all-zero weights; R08d actual optimizer boundary |
| N12 | P114 verifierOk is recorded but does not determine VALID/exit0 | R08b required finalizer with a false/missing control |
| N13 | P114 budget PASS ignores the additional 16 Forward | The expense is disclosed by the report; R08c includes all physical calls and does not zero the diagnostics |
| N14 | The P114 deadline is recorded after completion | R08e executable timeout; existing-exit4 is not a false 0 and is not attributed to N04 |
| N15 | M03 default schema 2 marks a still legacy PAIR payload as canonical | R09 versioned writer/import; helper and DTO fields are not a full migration |
| N16 | M03 floor-negative may pass because of an empty candidate set | R09 actual candidate and refusal at 0.60; a lawful RULE from the builder is kept in the expected |
| N17 | The M03 noPAIR assertion runs before the restored ordinary reader | R09 separate schema/behavior gates; the former atomic gate does not prove this new check |

Sources and limitations: [analysis of the delta](../../../../experiments-v2/_audits/2026-11-02-post113-audit/delta-review.md), [recomputation](../../../../experiments-v2/_audits/2026-11-02-post113-audit/delta-checks.json), [plan 135 R08/R09](codex-135-post113-addressed-repair-plan-2026-11-02.md). In total 17 addressed gaps of the main and the additional scope are confirmed; some of them concern the tests and the measuring instrument. N05/N06 are also independently described by the published 130/132; exclusive authorship of these findings is not claimed.

Additional admission axes were recomputed: the maximum relative error of P110 grows by about 59.98% while the absolute maximum decreases; the short fraction of predicate energy of P113 decreases by about 9.48% without a loss of the 4/4 answers. Raw P113 contains 5 arithmetic ledger entries, whereas the report names 6. The limitations are kept; the common default transfer P110/P113 remains HOLD.

**Date:** 2 November 2026. **Checked core:** `21007e25ec3f6f6634dd8733fc8631ae267e518c`, branch `codex/dpo-implementation`. **Checked planning:** `5fc34f3c19a12d46b7e48707aea89c28b6ec32a0`, branch `llm_plan3`. Later commits do not receive acceptance automatically.

## 1. Decision based on the results of the check

Part of the previous plan has really been executed: the contracts of Unicode and of the restored consumer are corrected; Translation publishes a consistent new batch as a whole; P104 stopped accepting three established substitutions; P107 and P108 distinguish the technical fitness of the measurement, the scientific result and the budget. These works must not be issued to the executor again as absent.

There is no general readiness of the transfer yet. In the Translation publication the coordination of writers is absent, and the evaluation may get another writer's version. New false admissions were found in the checkers of P110–P113. In the launchers, the build stage or the mere existence of an exit file may turn into a message about a successful experiment. The precision of the saved numbers and the reliability of the checker are different questions: the recomputation found no substitution in the historical materials of P109–P113, but it showed that the evaluator will not notice some substitutions.

The corrections are assigned in [plan 135](codex-135-post113-addressed-repair-plan-2026-11-02.md); the concrete strengthening of the other cards is in [matrix 136](codex-136-post113-card-coverage-2026-11-02.md). The old [127](codex-127-postmerge-addressed-repair-plan-2026-11-02.md) is reconciled with the current execution. On the main slice 21007e25 there were 130 unique Q, 113 recorded results (including the partial Q002) and 17 DESIGNED_NOT_RUN; the current publication delta 114/16 and Q115 are given above. RESULT_RECORDED means that a result exists with its limitations.

## 2. What was checked and by what method

The fresh check covers the repairs after audits 126–129, the implementation of the Translation batch, the saved results P104/P107/P108 and the fully listed materials of P10901–P11301. The sources of the checkers and launchers, the real reads of the state, the new test contracts and the narrow open S03/S04/S06 were checked. This is not a repeated scientific attestation of all 130 experiments and not a full pass over the C# solution.

The [evidence package](../../../../experiments-v2/_audits/2026-11-02-post113-audit/README.md) keeps three reproducible Python checkers (two for the main slice and one for the delta), the JSON results, the Git blob/SHA256 of the sources and a separate research analysis. `experiment-checks.py` checks 150 experiment files and parses 93 JSON; in addition the native KnnLogicalUnit is pinned. `root-checks.py` checks 22 sources and extracts 9 results of previously saved test journals. The overlap of the source lists is not summed as a number of unique files.

**.NET, PowerShell, Train, new model readouts or native replay were not executed** here. `dotnet` and `pwsh` are absent in the available environment. Python repeats the arithmetic of the saved observations and the explicitly named branches of the evaluators; for P113 a proof of identical dependencies of the branches is used. This is not presented as a launch of the corresponding C# or OS process. A zero exit code of these audit scripts means a reproduction of the claims of the audit, including the defects.

The skill roles from `docs/skills` were applied: architect-behavior-classifier and trainable-architecture-decision — the boundaries of the owners and the choice of publication; intent-to-plan/phase-planning/plan-review — the dependencies and separate completion conditions; code-examination/generated-code-review/test-integrity/experiment-design — the consumers, negative controls and the scientific boundary; prompt-patch-authoring — the concrete task to hand over; human-readable-architecture-audit/human-communication-GLOSSARY/output-readability-gate — the separation of the result, the error and the next step. Reading the applicable sections is not declared a full execution of all historical multi-step regulations and does not replace native acceptance.

## 3. What is already executed and what remains

| Transfer or repair | Verified fact | Current remainder |
|---|---|---|
| M02a, contract of a whole UTF-8 answer | `5883e55e`: positive multibyte sequences and negative unfinished answers are separated; journal 17 pass/5 fail of 22 | M02b is still needed in the ordinary TextGenerator; a correction of the contract does not mean a green generator |
| M03c, restored consumer | The same commit: a new target after ImportCheckpoint answers through its own orchestrator, without a third trained object | Journal 4/8 successful; a deliberate corruption of the reading gives 3/8. M03a/M03b and the product result remain open |
| M04/S09, atomic batch | `a28bc355`: a private copy of the runtime, a common holder Flow/Units/trainers/state, one publication; the old orchestrator reads the provider | Coordination of writers, ownership of the metrics by a version, late cancellation/error of the evaluation are separate conditions |
| P104/S01 | `b0a01344`: nine distinguishing pairs, zero harness errors; RowId→lesson and the ownership of the winner are pinned; an unknown CLI key is refused before Train | Five original conditions are migrated; 16 old conditions are not attested separately. A native consumer of the chosen payload remains open |
| P107/S02 | `3f434375`: four honest/corrupted pairs; mandatory controls govern the final verdict; a scientific zero is allowed | The saved expense of 51 with a limit of 50 remains BUDGET_OVERRUN/NOT_ACCEPTED, code 7; the historical exit0 is not rewritten |
| P108/M06, measuring instrument | `fbeba86c`, `16ebc2e6`: required-set, finalizer, saved-only analysis, a separate budget and an absent source do not become PASS | The old carrier/consumed-ID proofs are incomplete; the runner has N03/N09. Calibration of new fixtures does not restore the missing historical trace |
| Final metric of ProjectWiki DPO | `ProjectWikiDpoMetricRunner` records the observation of the final checkpoint and its published metrics | Do not assign again the old problem of a metric averaged over the trajectory. The Router/import gates below belong to other owners |

Sources: [TranslationMachine](https://github.com/lubochka/llm_mvp_core/blob/21007e25ec3f6f6634dd8733fc8631ae267e518c/27.TranslationDomain/TranslationMachine.cs), [atomic journals](../../../../Tests/BatchAtomicPublicationGate), [contracts and journals consumer/Unicode](../../../../Tests/ExperimentFixes), [P104 replay](../../../../experiments-v2/RP01-MICRO/P10401/results/s02-repair-0001/negative-controls-replay.json), [P107 replay](../../../../experiments-v2/_audits/2026-11-02-post107-audit/s02-outcome-separation/outcome-separation-replay.json), [P108 receipt](../../../../experiments-v2/RP01-MICRO/P10801/results/m06-repair-0001/m06-measurer-repair-receipt.json).

### 3.1. Why the atomic batch must not be called absent again

TrainStructuredBatchAsync creates a consistent staged runtime, trains it, measures the held-out rows on this same copy and switches the published holder. An error in a late training row returns `BATCH_ROW_TRAINING_FAILED` before the live state changes. ImportCheckpoint also prepares and publishes the linked graph. RunAsync resolves the provider once and records `state_version`.

The saved native journals show: before the repair 1 pass/5 fail; after it 6 pass/0 fail; a deliberate swap of only runtime4 pass/2 fail; the neighbouring set 114/114. This is a convincing narrow proof of the repair performed, but not a fresh run of this audit and not a proof of coordination of two simultaneous writers.

### 3.2. What exactly remains of the old M03/S03/S06

`TranslationStructuredBatchBuilder.cs:102` still adds PAIR to the signature; `TranslationTrainedUnits.cs:288–296` allows source floor 0 when `hasSemanticConcept || hasExactPairSignature`. On the main slice 21007e25 the test `StoredMemoryEntry_KeepsItsKeyAndItsStoredSignatureIncludingTheTail` pinned the storage of PAIR in the working key. On the additional slice b8c76da its contract is changed, but the full migration is not implemented; the new defects of this contract are analysed as N15–N17 and R09. The repair of the restored consumer does not correct this separate conflict with the chosen S04: what is needed is a canonical semantic key and a separate provenance, keeping RULE after PAIR, a refusal of a collision before publication and consistent tokenizer/executor/verifier/import.

`ProjectWikiRequestRoutingTrainableModel.HasPassedEvaluationGate:334–339` still compares the numbers and the saved thresholds without a finite/range/policy check. For example, +Infinity satisfies an ordinary lower threshold. The direction of comparison of WrongAnnotationRate is not redefined here without its semantic contract. `OrchestrationPlanMachine.CreateImportedEvaluationGate:523+` already rejects nonfinite values, but accepts a positive 0.1 with a local threshold of 0.75; `ImportCheckpoint:359+` carries over `LastEvaluationGate` with the former PassesGate. S03/S06 remain addressed repairs of two different inputs, not a repeat of the already performed finite protection of the first import.

## 4. New defects with distinguishing evidence

P1 below means a risk of a wrong publication/admission under a named reachable condition; P2 means an incomplete protective control. This is a repair priority, not a claim that a loss of user data happened.

| ID | Priority and owner | Confirmed defect | Distinguishing evidence |
|---|---|---|---|
| N01 | P1, TranslationMachine.PublishVersion:94–101 and all writers | One atomic reference does not serialise read→stage→publish. There is no lock/CAS/single writer queue inside the machine | Two calls read v 7, prepare A/B, both publish v 8; the last one loses the lesson of the first. A model of an admissible interleaving, not an observed race |
| N02 | P1, TranslationMachine.EvaluateAsync:430–451 | measuredVersion is evaluated, but AccuracyAfterLastBatch is written over latest | The evaluation of S0 finishes after the publication of S1; the metric of S0 becomes the metric of S1. The version of the number and the version of the knowledge diverge |
| N03 | P1, P108 Run-Experiment.ps1:73–83,284–287 | build writes a common terminal COMPLETED_SUCCESS; run takes it for a completed experiment. build may overwrite a former failure | build→run: experiment callback 0, external exit0. failed run→successful build→run: the former failure is hidden |
| N04 | P1, runners P109–P113, the branch of an existing exit.json | The file is not parsed: for any existing exit.json a repeated entry issues 0 | The same 0 with a recorded 7 and with invalid JSON. A historical wrong exit of these five experiments is not claimed by this |
| N05 | P1, P110 NumericOutputVerifier.Verify:32–65 | No finite protection of actual/expected/tolerance; the comparison NaN > tolerance is false | An honest finite output is accepted, a finite corruption is rejected, the same coordinate as NaN is accepted. A NaN/Infinity tolerance also cannot be an admissible contract |
| N06 | P1, P112 MaterialLedgerVerifier.Verify and SplitMaterializer.LessonsFor | The external identity is chosen by the declared hash, but the Content that is really trained is not reconciled with it | The text of an external exam is substituted into a train-entry while the hashes/family stay unchanged. The material is accepted, although the independent SHA differs |
| N07 | P2, P111 AddressingVerifier.Verify:212–322 | The Before owners and the equality of two declared counts are checked; the full After set is not linked to them | A third After owner is added with claimed2→2: ADDRESSED_CORRECTLY. A change of an existing foreign owner is honestly rejected |
| N08 | P2, P113 ChannelReceiptVerifier.Verify | The independent Build is called, but the finite arrays and the energy fractions are not fully compared with its result | Fraction0.5→0.9 or a permutation of finite components keeps all observed conditions of the checker. It already rejects NaN |
| N09 | P2, P108 runner selftest:343–357 | matched depends only on TIMEOUT_STAGE; a live descendant and the absence of its PID do not affect success | With alive=true or PID=null the result matched stays true. A separate cleanup of a live process does not prove the original termination of the tree |

The exact source paths, hashes, inputs and the limit of the Python evidence are in [root-checks.json](../../../../experiments-v2/_audits/2026-11-02-post113-audit/root-checks.json) and [experiment-checks.json](../../../../experiments-v2/_audits/2026-11-02-post113-audit/experiment-checks.json). The failed hypothesis about a repeated Train of P108 because of one early terminal-check is **not included**: the additional runtime.stdout guard forbids such a repeat. This does not cancel the separately proven N03.

## 5. What experiments 109–113 really show

| Experiment | Independent recomputation of the saved material | Admissible conclusion and the boundary of the transfer |
|---|---|---|
| P109, correct gold | Numeric exact answer0/3 in both; sign1/1. After training the probability of the correct TR in B/A=1.230071; E1=1.067544; E2=0.780880. Step400→404 in both, the trainable hash changed, the frozen one kept | The correct gold gave a local probabilistic signal, while the probability of E2 in B is lower than in A (relative to B's own start it grew). Neither solving the arithmetic nor a general quality 0→1 is proven; the native scorer controls the full answer |
| P110, matrix | Cold answer 0/16→12/16 after training, both readings 12/16. The deterministic ceiling of the fixed panel is 12/16 because of identical inputs with different labels; constant ceiling6/16. All saved outputs are finite, max A/B error≈1.90735e−6 | The learned function is kept on the panel. Wall3.8354→1.3959ms, kernel0.5039→0.7418ms: the promise of a general acceleration remains OPEN. Full tolerance vectors and weights are absent in this JSON; a new scalar oracle was not run here |
| P111, the addressee of the reward | A correctly updates 1/2, B2/2. For case-U2, A changes the first registered owner | Addressing by trace is useful in the checked local host with the native KnnLogicalUnit; the compiled fragment is copied. This is not yet a proof of a call of the real DefaultLogicalCapabilityTrainer/registry persistence |
| P112, families | A train/dev crosses g3/g4, B does not; all saved content hashes are recomputed. Test2/4 in both: B has 2 acquisitions and 2 losses; dev1/2. Train labels A4R/2B, B3R/3B | The honesty of the assigned family split on these data is proven, not a gain in accuracy. Replacing the composition of train changes the label balance; this is part of this split policy, it must not be hidden behind «everything except leakage is the same» |
| P113, energy | For 12 long receipts the mean fraction of predicate energy: A≈0.00123718, B≈0.50000004. Exam4/4 in both, retention8/8 and short4/4 in both | Per-half L2 removes the suppression of the channel on the panel; a gain in answers is absent. P1122/4→P1134/4 must not be counted as an effect of the normalisation: other corpus/predicates/floor |

For P113 the diff with the native `21.AgentInfrastructure/Logical/KnnLogicalUnit.cs`, blob `e406f5fe324481dad8a3cb61f367d794374362a9` was checked: in the Train/Execute path actually used, the computational delta of B is per-half L2 before the common normalisation. The differences of class/namespace/getter/service label and of an unused overload are not declared separate scientific factors. The check of the copy does not mean a transfer of B into the ordinary product.

The primary reports and raw stay in place: [P109](../../../../experiments-v2/RP01-MICRO/P10901/results/attempt-0001/report.md), [P110](../../../../experiments-v2/RP01-MICRO/P11001/results/attempt-0001/report.md), [P111](../../../../experiments-v2/RP01-MICRO/P11101/results/attempt-0001/report.md), [P112](../../../../experiments-v2/RP01-MICRO/P11201/results/attempt-0001/report.md), [P113](../../../../experiments-v2/RP01-MICRO/P11301/results/attempt-0001/report.md).

### 5.1. P108: the observed signal is kept, there is no full acceptance

The old 4/12→12/12 deliveries and 12/12 answers in both remain observed numbers. The new saved-only receipt honestly sets NOT_OBSERVED for the full carrier trace and the actually consumed input IDs; the old state guard knows the hash of the tokenizer and the counts, but not the full content of the memory. Calibration shows the ability of the new evaluator to distinguish specially prepared material, and does not make up for the missing historical trace.

Across the two physical processes 2 Train, 16 lesson presentations and 64 observations are confirmed, with 8 lessons/38 observations assigned; 8 of 64 are cold. The recorded «42 search» are 42 Execute calls; 41Search is a conclusion from the branches of the source, not an instrumented reading. The repair of the measuring instrument added no new Train. The conclusion about the transfer of carrier-admission remains a candidate with these limitations; the old SUPPORTED must not be cited as a full technical and budget acceptance.

## 6. How this changes the work with the other cards

The recurring cause of errors is trust in the description of an event instead of a check of what the next owner consumed. Therefore, in 25 concrete experiment cards, each card's own positive case, deliberate corruption and limit of the conclusion are pinned: actual content→hash→family; the actual set of owners; finite values and an element-wise comparison; state version→its metric; stage→its terminal. The requirements are bound to the mechanism of the card: P120 stays BigramModelV2, P122 the original ASCII panel, P114 three updates.

The transfer plans 19/52/02/20/29 and the common contracts 03/04/39/40 are reconciled with this same boundary. The historical planning research received addressed references and limitations. In Q129 the main wrong expectation was corrected as well: on the present staged A, after a refusal the live state is S0, after corrected 6 entries are expected for A/B; the old A9/B6 is no longer an oracle. The lesson processed in the copy and the published one differ; the source-derived AddPair cost of the restoration is disclosed in 136. The new criteria do not change the former gold, the order of Q, the training dose and the number of model calls; the checks of saved receipts are performed without Train. If a saved field is not sufficient, the correct result is NOT_OBSERVED, followed by a separate future native acceptance of the already assigned product repair.

## 7. Status of this package

The result of this work is an audit, reproducible proofs and corrected execution documents. The product C#/PowerShell, the training corpora and the historical results were not corrected by this documentary package. The previous commits keep the authorship of the repairs performed. The statuses of N01–N18 differ: part of N15/N17 was implemented by the later 1aaa3bc, but the new native gate was not observed; the concrete owners, the chosen decisions and the negative checks are given in 135.
