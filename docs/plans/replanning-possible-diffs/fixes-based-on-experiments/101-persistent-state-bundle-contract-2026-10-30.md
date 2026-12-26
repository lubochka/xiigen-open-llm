# 101. Contract for the creators of a saved trained state — 30 October 2026

<!-- POSTQ011-2026-11-04:START -->
## POSTQ011 — 2026-11-04: applicable completeness does not replace numerical admission

**Basis:** [the POSTQ011 audit](codex-158-postq011-transfer-and-experiment-audit-2026-11-04.md) and [the addressed plan](codex-159-postq011-addressed-repair-plan-2026-11-04.md). The source cut `45bd4e371f511e29c053f8117d61f43365abb460`. This is a refinement of the current owner and the acceptance; the queue, statuses and historical results are kept. The current native acceptance is **UNRUN**; the document audit did not launch training.

**The addressed remainder of the owners 02/101 and AdamW/DpoTrainer.** [native-result-002.json Q007](https://github.com/lubochka/llm_mvp_core/blob/45bd4e371f511e29c053f8117d61f43365abb460/experiments-v2/RP01-MICRO/P0601/results/codex-review-2026-11-04/native-result-002.json) keeps on record that the native importer accepted two corruptions, empty moments at Step401 and a NaN moment; the external reader guard rejected both. This difference is confirmed by the current [AdamW.TryImportPortableState:234–307](https://github.com/lubochka/llm_mvp_core/blob/45bd4e371f511e29c053f8117d61f43365abb460/04.TrainingLoop/Optimizers/AdamW.cs#L234-L307). Published/retrieved bytes, the external FullStateAccepted and native acceptance are separate facts; not one of them substitutes for the others.

**Clarification of the composition of the bundle.** The trusted manifest of a concrete continuation must independently set the optimizer family, the step and the expected set of the already created moment entries. The completeness is checked relative to this set, and not to all trainable parameters and not to the list inside the presented copy. The loss of one or of all four entries of the initial Q007 at Step401 is a negative case of exactly this bundle. For a fresh/sparse state the expected set can be empty/partial. The mandatory positives are [PortableState_SparseAndKeyContractsRemainStable:286–300](https://github.com/lubochka/llm_mvp_core/blob/45bd4e371f511e29c053f8117d61f43365abb460/Tests/AdamWOptimizerStateRecoveryTests.cs#L286-L300) and the authentic Q007 bundle. Neural components that are absent by the mechanism of the memory are still N/A; moments that exist but were not read do not become N/A.

**Numerical and transactional controls.** Before the native publication check finite m/v and `v≥0`; reject NaN/±Infinity/a negative v without changing `_state`/`_step`. Through [DpoTrainer.TryRestoreOptimizerState / TryRestoreContinuationState:572–676](https://github.com/lubochka/llm_mvp_core/blob/45bd4e371f511e29c053f8117d61f43365abb460/11.DPO/DpoTrainer.cs#L572-L676) confirm the consistency of the other applicable owners at a refusal. Missing required entries are checked separately from finite. The trusted proof/hash is not a finite predicate, but its existing checks of identity are preserved; a bypass of the proof is not claimed. Honest → one corruption → honest passes the same admission/restore consumer, without a new Train/Step. In the receipt name separately the direct native import, the external guard, the expected-contract authority and before/after of the full applicable state; an aggregate "9/9" does not replace these fields.

The strengthening relates to the existing state contract and to the future technical acceptance of P06/P12; it does not create a new queue, a repetition of the restoration of Q007 or a launch of the suspended Q04/FIX-MC. The full keyset of a neural model is not imposed globally. `Q02` keeps the meaning PAIR.
<!-- POSTQ011-2026-11-04:END -->

<!-- POSTQ003-2026-11-03:START -->
## A refinement after Q003 — SERIALIZED-COMPONENTS-BEFORE-RESTORE

P03 after.json contains digest/counts, not the full finalstate. For the required bundle list the actually serialized applicable components; the positive is the authentic full set, the negative is a receipt-only replacement of the mandatory weights/moments/RNG. Before Load check the materialized content; a correct pointer to conflict text does not pass. For the shared P11/P12 restore the original S1, do not change the manifest and do not repeat the warmup/embedding training. Do not introduce neural fields for a discrete memory.

Ground: [154](codex-154-postq003-artifact-and-transfer-audit-2026-11-03.md), the action of the existing owner: [155](codex-155-postq003-addressed-repair-plan-2026-11-03.md), the mandatory [contract 50](../experimets/codex-50-postq003-binary-and-historical-evidence-contract-2026-11-03.md). Include this addressed case, positive/negative and the refusal criterion in the passed assignment. Keep the actual source/bytes/commands/exit, separate statuses artifact/native/science/product; do not repeat PRIMARY for the sake of a file or a report.
<!-- POSTQ003-2026-11-03:END -->


<!-- POSTMERGE-HARDENING-2026-11-02:START -->
## After a merge: the reading of the bundle is not replaced with new training

A new imported target must use the same saved full bundle through the ordinary consumer. After Import there is zero Train in the read arm; a third object trained anew and a re-export are counted separately. An intact re-export with a damaged reader is a mandatory negative. At an atomic stage a consistent holder graph is published, and not one runtime with old Flow/Units.

Basis and the chosen repair: [127](codex-127-postmerge-addressed-repair-plan-2026-11-02.md). The original results and the learning doses are kept. The controls of the implementation do not add hidden Train/Read to the scientific passport; their cost and scope are given separately.
<!-- POSTMERGE-HARDENING-2026-11-02:END -->

<!-- EXECUTOR-CONTEXT-120:START -->
## Mandatory entry before a new audit or assignment

[120-executor-context-and-test-repair-contract](120-executor-context-and-test-repair-contract-2026-11-02.md) is mandatory: before a new audit/assignment read freshly and in full local/canonical AGENTS, CLAUDE, the 12 main skills and the additional experiment-design/test-integrity by role; restore truncations. The model is the default one without an override. This entry does not permit a run and does not change the data, budget, commands or the queue.

Before any action read the chosen card in full and its local section 120, source/raw and the actual route producer→ordinary caller→learner→consumer; local HEAD, published SHA and dirty bytes are distinguished. The lists of skills below are additional, not an exemption from the full fresh stack of 120. The historical Tier3/vocab/split/UI/Git/model rules do not extend the current passport and authorization.

**The order of the self-check:** source SHA + dirty bytes → named producer/caller/learner/state/consumer → own positive/negative witnesses → full outer/nested expense → assigned ordinary/restore/E2E checks. On a failure save input/expected/actual/stack + source/assembly SHA before restore; fixture/outdated contract/regression/infrastructure separately, gold/threshold/Skip do not cure an error. An assigned transfer/QA/repair includes the build, discovery, tests and the correction of a filter, fixture or expected value according to an independent contract; a repeated permission for this is not needed. Compare the mandatory names with discovery and the results of the same build, keeping the whole assigned coverage. Hand over to the author any unavailable source data, a disputed contract or the need for a new API/scientific experiment; do not replace them with a convenient analogue. With the current task for documents only, a run is not permitted. The terminal of the same handle, a report in Russian, STOP/NEXT are immediate; future checks remain UNRUN.

**Preserving the setup:** do not repeat an exact recorded result; an old NOT_RUN does not rank above the current Q row. The full outer/nested budget and the independent gold stay with the card; a recount of raw data/a structural guard with Train0 does not replace the mandatory training cycle and does not get a fictitious Train. The executor must not invent commands, API and filters. The entry is mandatory also in the passed prompt of the chosen ID.
**The POST102 agreement:** [40-effective-executor-context](../experimets/40-effective-executor-context-2026-11-02.md) is mandatory for a concrete assignment together with the full stack of the contract 120. [120-post102-transfer-and-executor-audit](https://github.com/lubochka/llm_mvp_core/blob/d18b716e4a855f6dd94415104f48999876108a51/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/120-post102-transfer-and-executor-audit-2026-11-02.md) is a separate source of facts, [121-post102-addressed-repair-plan](https://github.com/lubochka/llm_mvp_core/blob/d18b716e4a855f6dd94415104f48999876108a51/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/121-post102-addressed-repair-plan-2026-11-02.md) are future addressed repairs. The acceptance uses the actual caller and the same callable/options as the calibration. A document number, a new object or a nonzero exit does not allow a repeat of a paid update: record owner/checkpoint/stage; after a saved S1, restore only the assigned readings/report with additionalTrain0. An unknown stage is HOLD, not a new entry suffix. Do not mix Mechanism N/A with an unmeasured existing state.
**Addressed technical acceptance `BUNDLE-CONTENT-RESTORE` (prevention POST107).** For the chosen owner list in advance the required IDs `BUNDLE-APPLICABLE-PARTS`, `BUNDLE-NEW-OWNER-LOAD`, `BUNDLE-ORDINARY-CONTENT`, `BUNDLE-FAILURE-NO-PUBLICATION`. Record the exact Save/Load/import inputs, the caller and the actually consumed bytes; if the owner has two import APIs, one is not enough for the statement "all inputs". Save→a new object/process→Load→ordinary consumer is confirmed by the full payload and the former right answers, not by count/hash. In a copy of the observation replace one ordered step/term with another of the same length and preserve the form/the agreed transport digest: the content-evaluator must reach the independent semantic expectation. An early integrity-reject is a separate positive control of integrity, not a proof of semantic retention; do not switch off the protection of Load for the sake of reaching a late branch. After a rejected partial import compare the same live owner before the restore. Missing/NOT_RUN required ID does not give a PASS of the finalizer from 41. N/A is admissible only for a part that is absent by the mechanism; existing moments/weights that were not read remain NOT_MEASURED. The initial snapshots and the gold are unchanged, the calibration of receipts does not add Train/Load/model reads; the native restore is performed only within the budget assigned earlier.
<!-- EXECUTOR-CONTEXT-120:END -->


**Clarification from the late primary data of 30.10:** P50 `state-after.json` contains a manifest/lessons and a tokenizer-witness, and not a proved native export of `_index/_examples/_tokenizer`; it must not be assigned as a restored start. Until a real loader appears the new Q127 honestly performs Train, without disguising it as a restore. P42 distinguishes metadata Export/Import (0/8 transferred answers) and SaveCheckpointAsync/LoadCheckpointAsync (8/8); use the latter pair for the training state. P51 adds the semantics `(topic,source)` to the exact map: its version must be preserved, the old lost topic must not be guessed. P49 separately counts the 600 setup updates and the loss of the old skill 6/6→3/6: the presence of a file of 9944bytes proves neither the preservation of the whole product model nor a free reuse of the base. These are limitations of the concrete sources from [104](104-late-learning-evidence-audit-2026-10-30.md), without new runs and without an extension of the full bundle with neural fields for a discrete KNN memory.
<!-- POST107-ROOT-AUDIT-2026-11-02:START -->
## Refinement after P107: 2 November 2026

**A bundle is considered restored only after it is read by a new unit.** P107 saved the components, then read the former live Unit; P106 really created a new instance and called ImportCheckpoint and preserved the exact 2/2. For every statement name one of SAME_LIVE_OBJECT_READ/NEW_OBJECT_LOADED/FRESH_PROCESS_LOADED, the hashes of the input bytes, the type of the component and the ordinary consumer.

The bundle includes all applicable learned components, key schema/provenance, readiness/version/history and the necessary tokenizer/index data. N/A is admissible only for a really absent mechanism; an LFS pointer is not materialized weights. At a PAIR migration all linked readers/writers are updated atomically; a conflict does not leave half of the new memory.

Control: corrupt one component/version, call the real loader, check the refusal with a reason and the preservation of the former answers. A sound bundle returns the full content of the answers, not only the size of the index. After UPDATE_ISSUED/report failure resume the reading of the same S1, not Train. The full cost includes the saving, the loading and the queries outside the panel, and unknown costs are not filled with a zero.

Ground: [audit 123](codex-123-post107-transfer-and-experiment-audit-2026-11-02.md), [plan 124](codex-124-post107-addressed-repair-plan-2026-11-02.md), [context 41](../experimets/codex-41-post107-executor-checks-2026-11-02.md). This is a refinement of the acceptance of a future transfer; the former results and the assigned dose are kept.

For OrchestrationPlanMachine check also the direct ImportCheckpoint: it must not restore PassesGate=true with accuracy 0.1 and then give out trusted eval references through ExportAsync. A validation of only ImportAsync does not close this chain; see S06.
<!-- POST107-ROOT-AUDIT-2026-11-02:END -->


<!-- POST102-AUDIT-2026-11-02:START -->
## The valid clarification after P102 — The full bundle and recovery after an already issued update

**The check `POST102-STATE-BUNDLE`. WRONG.** Checkpoint weights plus step restored optimizer/RNG, or an unsuccessful report permits starting anew.

**CORRECT.** The bundle links the actually applicable components with the exact accepted S1: for a neural model weights/tokenizer/config/keyed moments/counters/RNG; for a native memory its schema/memory/identity/version. Inapplicable neural fields are not required from a KNN. A field that was not read does not become 0/N/A. Claim/stage relate to the logical attempt, not to the next name of a folder.

**Addressed acceptance.** A fresh child checks the compatibility before the reading and the ordinary answers after the load; a missing/mismatched payload gives an explicit incomplete. The R02 late-failure recovery preserves the update count1 and uses the same S1. If there is no native loader, the status is NO_NATIVE_RESTORE; a surrogate is not passed off as a product restore.

Apply [the single context 40](../experimets/40-effective-executor-context-2026-11-02.md) and [the addressed plan 121](121-post102-addressed-repair-plan-2026-11-02.md): the current roles of the skills, one working evaluator, the ordinary consumer and the reaction to a test/report failure. This limits the conclusion and strengthens the acceptance; the original factor, dose, fixed panel and order are kept. A correction of the saved evidence is not a new PRIMARY, and the presence of this block does not allow a launch. The historical instructions below apply only in their original area; at a contradiction of the budget/factor an addressed decision is required before the execution.
<!-- POST102-AUDIT-2026-11-02:END -->


## The type of the state determines the bundle

An addition of the audit 104: the rule "actual bytes + a reader of a new process" is in force for all learners; the list of neural weights/AdamW/RNG below relates to neural exact continuation.

| Type | What to save | What the acceptance proves |
|---|---|---|
| KNN / discrete memory | Actual trained tokenizer/encoder/schema, the table/index/IDs, its own answers/metadata and config | A new PID, Train0, the same literal answers and counts |
| Translation checkpoint | The full ExportCheckpoint, including the trained tables and corrections; the hash beside it | ImportCheckpoint in a new process; the public ExportAsync/ImportAsync is checked separately |
| Neural inference | Weights, topology/config, tokenizer | Inference restoration; an exact training continuation is not claimed by this |
| Neural exact continuation | All really consumed model/optimizer/RNG/scheduler/data-order/cursor fields | Reader Train0 for the loading; separately the same next update as in the uninterrupted branch |

For a KNN without an optimizer no fictitious AdamW is created. If a later ANN Add consumes RNG, its state is part of the continuation of this index. The hash, lessons, manifest and a separately trained tokenizer witness do not replace the actual state. Different JSON forms/timing do not prove a model delta. The historical P50/P52 state gap is recorded explicitly; the lost bytes are not restored from the SHA and do not require a repeated Train for the sake of reporting. [The addressed repair C05](105-addressed-repair-plan-2026-10-30.md#c05-save-the-real-learner-and-check-a-new-process).

## Why this contract exists

An experiment saves a trained start and writes in the report that the training can be continued from it. To continue **exactly** means to get in a new process precisely the same state from which one left: the same numbers, the same optimizer moments, the same position of the random number generator, the same text tokenizer, the same setting and the same recipient. If even one part is not saved, the continuation will be **similar**, but not the same, and the divergence will not show itself at once.

The twenty-fourth experiment showed how this breaks silently. It saved the weights and the optimizer moments into two files, but assembled the snapshot of the generator **into a variable in memory** and passed it to the assembler of the arms inside the same process. Inside the process everything matched, the comparison of the arms was real. Together with the process the variable disappeared. In the receipts only a one-way fingerprint of the snapshot remained, from which the bytes are not restored. [The analysis of the bundle](../../../../experiments-v2/RP01-MICRO/P2401/results/attempt-0001/persistent-state-bundle-audit-2026-10-30-src387013f5.md).

This contract is mandatory for the next experiments that publish a trained start as fit for continuation.

## The parts of the neural exact-continuation bundle

The table of seven parts describes a neural bundle in which these owners really exist. For a KNN/count/Translation memory the composition is derived from its schema: tokenizer/index/maps/lesson identity/version; optimizer/moments/scheduler that are absent by the mechanism are N/A with a reason, not a requirement to invent neural files. AdamW moments that exist but were not measured after a step are NOT_MEASURED, and not N/A. Completeness means all applicable parts linked by one description. In the settings and the schedule data-order/cursor and other really consumed mutable fields are also saved. The completeness is determined by the actual consumer; seven names of files do not by themselves prove it.

| Part | What must be in it | What it is checked by |
|---|---|---|
| Trainable state | Named arrays of numbers of the model and of the adapters | The fingerprint of the content matched the declared one; the names of the arrays are read |
| Optimizer | Named moments for every trainable array and **the real step counter** | The keys/forms/values and the actual step correspond to the portable schema; the absence of a moment that is not yet created is explicitly explained, not filled up with invented zeros |
| Random number generator | Typed records for every stream, **the consumption position** of every record and the identifiers of the structure: the fingerprint of the topology and the fingerprint of the setting of the adapters | The file exists; the fields are read; the identifiers match those under which the state will be opened |
| Text tokenizer | The vocabulary and the merge rules of exactly the tokenizer by which the inputs were calculated | The fingerprint matched; a trial tokenization gives the same numbers |
| Setting | The numerical frame of the model, the training goal and the map of the recipient of the training | The fields are read; the recipient is named as a concrete unit, and not as a role |
| State of the schedule | The assigned state of the learning rate schedule | The field exists; the value corresponds to the actual position |
| Description of the bundle | One description that lists all six parts with their fingerprints and sizes | Every row of the description resolves to an existing file with a matching fingerprint |

## The rule of completeness

**A bundle is considered complete only after a new process opens it and performs the assigned reading without a single new update.**

These are not considered a proof of completeness:

- a successful writing of files in the same process that created them;
- a match of the signatures of the state inside one process;
- the presence of a description of the bundle without the files themselves;
- a successful loading of only the weights, without the other six parts.

The auxiliary writing of the state does not change the training budget of the experiment: to save a snapshot of the generator is a writing of a file, and not an update of weights, and it does not get into the training counters. A shortage of the training budget is never a reason not to save the state.

## Four bans derived from the twenty-fourth experiment

**A variable in memory is not a state.** If a snapshot is assembled but not written, it disappears together with the process. Once assembled, write it down next to the weights, in the same directory, in the same pass.

**A one-way fingerprint is not a state.** A SHA-256 fingerprint is fit to **check** an already available candidate, and is not fit to **obtain** the candidate: the initial bytes are not calculated from it. A textual representation in a journal is not a state either: the bytes are not automatically restored from the text, and it must not be written down instead of the snapshot.

**A pointer to a large file without the content is not a state.** The presence of the pointer and the presence of the content are checked separately: whether the fingerprint and the size of the content match those promised by the pointer, and whether the content materializes in a fresh copy of the repository.

**The metadata of the step and the RNG cursor are checked separately.** In P24 the `RandomStateStep` of the snapshot is set by the constant 0 at optimizer step401; this is an inconsistent mark of the snapshot. The `ConsumedCursor` of every RNG stream is another field: the number of consumed random values does not have to equal the number of optimizer steps. Both are taken from their actual owners, are compared by fields and are not substituted for each other.

## If the already finished artifacts have no exact state of the generator

The order of actions for all past experiments whose bundle turned out to be incomplete.

1. Write down `persistent_bundle_incomplete: rng` and list the other missing parts by name.
2. Do **not** put in the state of the generator from the initial start, do **not** put in a fresh seed, do **not** pass off a textual representation or a fingerprint as the state.
3. Preserve the valid comparison inside the process: it was real. Only its limit is clarified: it is fit inside one process, it is not fit as a ground of an exact continuation in a new one.
4. Do **not** start the historical training anew for the sake of a beautiful mark "complete".
5. If a future task really requires the restoration of the missing bytes, first **a separate bounded recipe** with its own acceptance is created for it: where the candidate comes from, which proof of identity confirms it, what is considered a refusal. Such a recipe is not assigned along the way inside examination work.

## The acceptance of the contract for a future creator of a state

The creator of a trained start reports with seven rows with an explicit applicability/N/A "part → present/absent/incomplete → what it is proved by" and with one row about the reading by a new process. A report without the row about the new process is not considered complete, even if all seven parts are in place.

If some part is consciously not saved, for example the text tokenizer is built anew and this is safe, this is written directly: which part, why its absence does not hinder an exact continuation and what this is proved by. A silent omission of a part is a defect of the publication.

## What this contract does not do

It does not assign a repetition of any performed experiment, does not change their training conclusions and does not reopen the queue. It does not permit a launch of training. It sets only the composition of the bundle and the rule by which a bundle may be called complete.
