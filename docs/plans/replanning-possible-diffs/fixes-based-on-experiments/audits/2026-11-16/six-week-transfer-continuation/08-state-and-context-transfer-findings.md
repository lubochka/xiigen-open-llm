# Where the meaning of an already trained state gets lost

**Product slice:** `98c4239e4a0c6f333ad326bfbab478326d0c7202`, 16 November 2026. This is an addition to the six-week audit, not a re-check of all experiments. [The already done corrections of Q11](07-current-head-followup.md) are kept. Below are three conclusions from the source; new native tests and training were **not run** here.

## Conclusion for execution

The remaining marker-reader of Q60 still requires the nearest small transfer of the ready matcher. In addition, two errors were found in preserving the meaning of a structured rule of the verifier, and one error in the consistency of the continued-training cache. They have concrete existing owners: card 11 and Q01 / R128-01. No new top-level work items are created.

| Finding | What is lost | Reachable area | Minimal edit |
|---|---|---|---|
| C1 | The correspondence of the changed model to the saved cursor | `TatoebaPilotLoopRunner.RunAsync` with an explicitly passed `Cache`; the default without a cache is not affected by this conclusion | Evict the cache entry before each actual training; return a consistent record after a successful Save |
| V1 | The context condition in the rule `(src, ctx)` | An existing structural-batch lesson or a checkpoint with concept rules | Check both parts of the condition in the existing `Verify` |
| V2 | The roles `concept` and `context` when a lesson is parsed | The same supported form of the concept lesson | Read the two named fields separately, keeping the existing format |

V1/V2 are not attributed to every new default batch: the present `BuildGeneralBatch` creates marker lessons. C1 is not declared a defect of the current CLI, where the examined `Program.cs` does not call this runner.

<a id="cache-continuation"></a>
## C1. After a refused Save the cache can join a new model with an old cursor

`TranslationCheckpointCache` keeps the full `TranslationMachineLoadResult` with a reference to the mutable machine. A cache hit is checked by the date and the length of the file. The runner takes this machine, trains it and then saves the model together with the new `TatoebaLoop`. But `Invalidate` is called only after a successful Save. If the model has already changed and the write failed or was cancelled, the old file and its stamp can stay as they were, while the machine object in the cache is already new.

A repeated entry gets the new translation memory with the old cursor and the list of accepted rows. This affects not only the cycle number: `BuildCheckpointExactSourceMemory(machine)` reads the new memory, while `trainingRows` is restored from the old cursor. A row that was already learned but not saved can be excluded from selection as familiar. The behaviour of a concrete corpus was not reproduced in this audit.

**Trace at the pinned slice:**

- [TranslationCheckpointCache.cs](https://github.com/lubochka/llm_mvp_core/blob/98c4239e4a0c6f333ad326bfbab478326d0c7202/27.TranslationDomain/TranslationCheckpointCache.cs), lines 22–49: keeping the reference and checking the stamp.
- [TatoebaPilotLoopRunner.cs](https://github.com/lubochka/llm_mvp_core/blob/98c4239e4a0c6f333ad326bfbab478326d0c7202/27.TranslationDomain/TatoebaPilotLoopRunner.cs), 15–26, 196–228, 267–276: the optional entry, cache/disk load, the machine and the old loop state; 241–247, 344–350, 465–471: training; 681–686: Save before Invalidate.
- [TranslationMachine.cs](https://github.com/lubochka/llm_mvp_core/blob/98c4239e4a0c6f333ad326bfbab478326d0c7202/27.TranslationDomain/TranslationMachine.cs), 1798–1825: a refused save does not roll back the already trained machine.
- [TranslationOrdinaryCandidateStoreTests.cs](https://github.com/lubochka/llm_mvp_core/blob/98c4239e4a0c6f333ad326bfbab478326d0c7202/Tests/ExperimentFixes/TranslationOrdinaryCandidateStoreTests.cs), 51–70: the existing public runner really is called with `Cache`. This is proof of the API path, not of a new refused Save.

**Correction:** before each nonempty `TrainRowsAsync` that can change such a machine, remove the entry of the corresponding path from the passed cache. A successful `SaveLoopCheckpointAsync` can already save a consistent pair again. Take rollover, replay and promotion into account; the fresh path may use the same small helper. An empty set does not require a reset. A single reset at load is not enough: each successful intermediate Save fills the cache again. Moving the reset to just before Save leaves a gap from the mutation up to the entry into Save.

This keeps the existing cache-first successful path, CAS, the candidate store and the checkpoint format. The accepted [Q01 29/29](https://github.com/lubochka/llm_mvp_core/blob/98c4239e4a0c6f333ad326bfbab478326d0c7202/qa-results/q01-concurrency-2026-11-04-20261104091631764/codex-report.md) stay accepted; there is no check there of the new case "training passed, the write was refused".

**Small acceptance:** extend the existing tiny runner/cache fixture with one accepted batch and one controlled refused write. Until the old checkpoint is read again, the cache must not issue the changed object. After resumption the former consistent pair is read; after a successful continuation the cache is available again with the new cursor. Compare one former answer and check whether the new row belongs to the saved state. Do not compare weights bit by bit, do not run a new corpus or a full set of crash scenarios. The injection concerns the file write, while the training and the reading of the machine stay real.

<a id="concept-context"></a>
## V1. The rule keeps the context, but the reader ignores it

The contract `_conceptRules[(src, ctx)]` requires the word only when two concepts occur together. `TrainOnExample` and the checkpoint keep both. In `Verify`, `(src, ctx)` are unpacked, but only the presence of `src` is checked. The rule starts rejecting answers outside its trained context.

This is not harmless diagnostics: the ordinary `TrainedTranslationAdapter` calls the verifier and, on a refusal for an exact/KNN candidate, returns bootstrap. An answer that was already learned can survive at the executor and get lost at the next reader. The existing separate exception for phrase-map does not change.

**Trace:** [TranslationTrainedUnits.cs](https://github.com/lubochka/llm_mvp_core/blob/98c4239e4a0c6f333ad326bfbab478326d0c7202/27.TranslationDomain/TranslationTrainedUnits.cs), 1396–1399: the contract, 1430–1442: the one-sided read, 1474–1486: the write, 1545–1575: export/import of the pair. [TranslationDirectionAdapters.cs](https://github.com/lubochka/llm_mvp_core/blob/98c4239e4a0c6f333ad326bfbab478326d0c7202/27.TranslationDomain/TranslationDirectionAdapters.cs), 124–140: the real reader. [TranslationMachine.cs](https://github.com/lubochka/llm_mvp_core/blob/98c4239e4a0c6f333ad326bfbab478326d0c7202/27.TranslationDomain/TranslationMachine.cs), 541–554: the structural-batch trainer; 1971–2020: the composition of directions with this verifier.

**Correction:** before requiring the word, check the presence of both concepts. Do not change the translation memory, the confidence thresholds or the alternatives of the marker branch. This is a small repair of reading an already saved condition, without new quality research.

**Small acceptance together with V2:** one explicit lesson of the existing `TrainOnExample` with `chosen.Pass=false` and a real issue; from the resulting state check the named SourceConcept/ContextConcept. A ready imported rule is enough only for the reader of V1, but it bypasses the parser of V2 and does not close the joint acceptance. Then two reads: `src` without `ctx`: the rule does not apply; both concepts but the mandatory word is missing: the rule applies. The trainer at the same time writes a signature requirement, therefore the canonical keys of these reads must differ from the key of the lesson: otherwise the result can be wrongly attributed to the concept branch. One different PairId is not enough; these reads also must not activate another trained source-marker requirement. It is enough to check exactly this boundary; do not add separate training for each read. One already existing ordinary read of the adapter keeps the check of the final consumer.

**The limit of the old proof:** the test `TranslationMachine_CheckpointRoundTrip_QualityVerifierConceptRule` in [TranslationDomainTests.cs](https://github.com/lubochka/llm_mvp_core/blob/98c4239e4a0c6f333ad326bfbab478326d0c7202/Tests/TranslationDomainTests.cs), 3093–3126, calls the helper `BuildVerifierExample` (2706–2721), which creates `chosen.Pass=true` and empty issues. Such a lesson does not create a concept rule. The test name does not confirm a check of this branch. Do not add a duplicate roundtrip suite: clarify the input and the meaning of one existing check when this repair is done.

<a id="concept-parser"></a>
## V2. The parser determines the roles by the enum, not by the text of the lesson

`TryParseIssue` promises to read `expected '{word}' for concept {src} in context {ctx}`. Instead of parsing the two places, it iterates over `Enum.GetNames` and looks for a name anywhere in the rest of the line. The first name found becomes `src`, the second becomes `ctx`.

Two lines with the same concepts swapped between `concept` and `context` give the same `Contains` checks and the same pair. This algorithm cannot keep both original roles. For example, for `expected 'handle' for concept HANDLE_OP in context ERROR_EXCEPTION` the enum order puts `ERROR_EXCEPTION` before `HANDLE_OP`. This is a conclusion from the code, not an executed .NET test.

**Trace:** [TranslationTrainedUnits.cs](https://github.com/lubochka/llm_mvp_core/blob/98c4239e4a0c6f333ad326bfbab478326d0c7202/27.TranslationDomain/TranslationTrainedUnits.cs), 1668–1704: the parser; 1473–1486: its call and the learned map; 1545–1551: the checkpoint. Names and order: [TranslationUnitContracts.cs](https://github.com/lubochka/llm_mvp_core/blob/98c4239e4a0c6f333ad326bfbab478326d0c7202/27.TranslationDomain/TranslationUnitContracts.cs), 59–78.

**Correction:** parse the places after `for concept` and `in context` separately and check each named enum value. Keep the existing contract single-concept/fallback where it is supported; do not assign roles by a general search for names and do not introduce a new lesson format.

**Small acceptance:** in the same lesson of V1, choose an order of concepts opposite to the enum order and check the pair in the saved state before the two reads. If needed, parse the line with swapped roles a second time; this is a check of deterministic parsing, not one more ML fit.

Old checkpoints must not be "repaired" en masse by swapping all pairs: without the original lesson it is unknown which roles it set. For a concrete set in use, if affected rules are present, restore only these rules from its original lessons. If the lesson is missing, mark the uncertainty; do not retrain the translation state as a whole. After the V1 repair the combination of two ordinary concepts is checked symmetrically, but V2 is still needed for the accuracy of the saved contract, of the rule address and of further lessons.

## What is withdrawn and what is kept

The hypothesis of an orchestrator frozen forever is withdrawn: `TranslationMachine.GetOrchestratorAsync` gets a resolver of the current version, and a request pins one version (1884–1897, 2128–2134). No new defect of the common `ContinuousLearningPipeline` was established in the examined area. The accepted Q11 server metadata / recipient metrics/evidence, the Q01 CAS/candidate store, the P56 signature matcher, the narrow Q60 guard and the early gradient fixes are not reopened.

This is an addressed check of the transfer. A full matrix of all host defaults, exports and trainable blocks was not checked here. [The current plan](09-current-minimal-repair-plan.md) sets only the needed changes and stopping points. [The manifest of sources](evidence/state-context-source-manifest.json) records 18 obtained files and their Git blobs; the saved results and the new conclusions are separated in [the reconciliation](evidence/current-results-recheck.json).
