# After P117: audit of transfer, precision of experiments and execution

**Date:** 3 November 2026. **Checked core:** `879a07bcd4dd747b3672f9ab32492bd23d14b5ea`, branch `codex/dpo-implementation`. **Checked planning:** `66c53bbb654f4e297e611767cd10298a6f4567bb`, branch `llm_plan3`. This is a new pass after [134](codex-134-post113-transfer-and-experiment-audit-2026-11-02.md), not a repeated attestation of all 130 experiments.

**Result:** the useful changes of P114–P117 are confirmed in their narrow scope. Several former errors are really corrected in the product source. But the whole transfer cannot yet be closed on the basis of a recorded result, the presence of a test or a match with the expected journal: there remain the loss of access to the losing trained candidate, weak checkers, a wrong common accounting of expenses and an incomplete proof of restoring the real memory. No recorded PRIMARY is assigned again by this audit.

**Publication delta:** while the audit was running, core c257523 appeared. It was checked separately: the actual finalPreferences/combinedTrainingText are already linked to the carrier and to a negative heldout check before the mutation permit. The old statement about the absence of this link no longer applies to the current HEAD. The limits and two new narrow remainders PUB01/PUB02 are described in section 8 and in a [separate reconciliation](../../../../experiments-v2/_audits/2026-11-03-post117-audit/publication-c257-reconciliation.md); the original scientific pin879a07b is kept.

**Second publication delta 918765f:** S03/S06 got trusted-threshold/finite/import-before-mutation guards; do not assign them again as absent. Together with them the result files of P118 appeared: the presence of status/outcome is confirmed, the scientific fitness was not checked by this audit. At SHA 918 the report was still absent; at 84f it is already published, and the current card requires a check of the existing report/raw without new training. The accounting is updated to 118 recorded/12 designed, Q119 is navigation. The main scientific audit is still P114–P117 at 879a07b. Details: §9.

**Reconciliation before publication:** the changes of 84f and cb1 are kept in the common documents. The single registry still contains 114 independent works with the queue Q01–Q66; R117 clarify the existing owners. The parallel audit of 43 items belongs to its author and is not declared performed again by this package. Details and limits are in the [reconciliation record](../../../../experiments-v2/_audits/2026-11-03-post117-audit/publication-84f-merge-note.md).

Working continuation: [addressed plan 139](codex-139-post117-addressed-repair-plan-2026-11-03.md), [card coverage 140](codex-140-post117-card-coverage-2026-11-03.md), [mandatory contract 44](../experimets/codex-44-post117-saved-evidence-and-finalizer-contract-2026-11-03.md). The former N/R numbers are kept; the findings of this pass have their own F01–F11.

## 1. How the conclusion was obtained and where the proof ends

The changes after the last audit, the current product owners, the new tests, programs, launchers and text results of P114–P117 were read; the open branches of P108–P113 and the product admission/import were rechecked in a targeted way. The sources were reconciled by Git blob; the checked files are listed in the [manifest](../../../../experiments-v2/_audits/2026-11-03-post117-audit/source-manifest.json). Earlier experiments are not certified anew.

A repeated arithmetic analysis of the saved data was performed by two reproducible scripts:

- [P115–P117: script](../../../../experiments-v2/_audits/2026-11-03-post117-audit/recount-p115-p117.py) and [result](../../../../experiments-v2/_audits/2026-11-03-post117-audit/p115-p117-saved-evidence-recount.json).
- [P114 and branch models: script](../../../../experiments-v2/_audits/2026-11-03-post117-audit/recount-p114-and-branch-proofs.py) and [result](../../../../experiments-v2/_audits/2026-11-03-post117-audit/p114-and-branch-proofs.json).

This is Python over already recorded JSON/text and explicit models of number comparison/branching. **There were no new Train, generations, model forward, .NET builds, PowerShell or native tests.** Such checks are marked `NATIVE_UNRUN`; the presence of the source of a test does not mean PASS. For P114 the Git LFS pointers are available: the match of the OID is confirmed, the binary weights/moments themselves were not read again. For P115 a new check of the bytes of the weight binary was not performed either.

The subject rules of the skills from `docs/skills` were applied: classification of behaviour and of the owner; task-slice and phase planning; plan/code review; test integrity; addressed prompt patches; a human explanation of the problem next to the action. The roles used are separated: the main auditor checks the product, the second one checks the planning and P115–P117, then a cross-reconciliation is done. This is not a claim of a full repeated reading of all historical large guides and not invented «30 passes».

## 2. Already corrected: do not assign a repeated implementation

| Change at the checked SHA | What the source does now | What is not proven yet |
|---|---|---|
| `9c2167f`, `TranslationMachine.TryPublishVersion` | All five publication paths use a comparison with the captured base through `Interlocked.CompareExchange`; the evaluation is bound to the measured holder | A real late conflict and the preservation of the losing candidate: F01 |
| `3b4d2b8`, `EvaluateAsync` | The interface signature `ILearningMachine` is restored; the former mismatch of the number of parameters is removed in the source | A new build and a check through the interface were not performed |
| `1aaa3bc` + `945fe36`, semantic key | The main key and PairId are separated; the schema version is checked against the shape of the data; the candidate in the floor check is first proven; schema and reading after restore are checked separately | The other reader/import/RULE cases and an actual native PASS |
| `5bb7642`, structured batch | The kind of JSON is checked before reading the properties; non-object gets a managed refusal; the intended null is handled separately | A positive trainable case and the whole native batch contract |
| `e16987c`, material lineage | The guard recomputes the fingerprint of the material and rejects an ambiguous family before training | The identity of the verified rows with the DPO/text/KNN inputs actually passed; the experimental P112 is checked separately |
| `3499063`, DPO | Zero pairs are excluded before the loss, the gradient and the denominator; all-zero returns `UpdateApplied=false` before the optimizer/publication | Native execution of the three tests; the correction of the old experimental copy does not follow from the product diff |
| `ff1f9fe`, lexical statistics | Corpus statistics are built once and reused by the candidates; the scoring formula is kept | A real product cost/consumer gate and an unambiguous serialisation of identity: F02 |
| `d673add` + `57f24d7`, UTF-8 | The generator does not decode a cut tail of an unfinished code point; the source of the checks is fit for publication | This is not a validation of any internal corruption of UTF-8, not a grapheme policy; unknown token IDs are still a separate remainder |

Sources: [TranslationMachine](https://github.com/lubochka/llm_mvp_core/blob/879a07bcd4dd747b3672f9ab32492bd23d14b5ea/27.TranslationDomain/TranslationMachine.cs), [semantic key](https://github.com/lubochka/llm_mvp_core/blob/879a07bcd4dd747b3672f9ab32492bd23d14b5ea/27.TranslationDomain/TranslationSemanticKey.cs), [DpoTrainer](https://github.com/lubochka/llm_mvp_core/blob/879a07bcd4dd747b3672f9ab32492bd23d14b5ea/11.DPO/DpoTrainer.cs), [snapshot](https://github.com/lubochka/llm_mvp_core/blob/879a07bcd4dd747b3672f9ab32492bd23d14b5ea/18.CapabilityTraining/CorpusStatisticsSnapshot.cs), [lineage guard](https://github.com/lubochka/llm_mvp_core/blob/879a07bcd4dd747b3672f9ab32492bd23d14b5ea/18.CapabilityTraining/CapabilityMaterialLineageGuard.cs), [TextGenerator](https://github.com/lubochka/llm_mvp_core/blob/879a07bcd4dd747b3672f9ab32492bd23d14b5ea/09.Inference/TextGenerator.cs), [BpeTokenizer](https://github.com/lubochka/llm_mvp_core/blob/879a07bcd4dd747b3672f9ab32492bd23d14b5ea/01.Tokenizer/BpeTokenizer.cs), [new checks](https://github.com/lubochka/llm_mvp_core/tree/879a07bcd4dd747b3672f9ab32492bd23d14b5ea/Tests/ExperimentFixes).

## 3. What P114–P117 really showed

| Experiment | Confirmed by saved data | Subject answer | Limit of the conclusion |
|---|---|---|---|
| P114 | B with the zero pair excluded and C without it coincide in the saved loss/gradient/moments; the OIDs of the B/C binaries are identical. A/C have a maximum recorded weight discrepancy of `3.203749656677246e-7` | Each arm before/after 2/4; all 24 checks give 12 exact | This is the removal of an undesired contribution, not a demonstrated accuracy gain. There is no fresh comparison of the backing LFS bytes |
| P115 | 4 questions × 4 candidates: scores, order, chosen document, full answer and confidence coincide. On four warm queries the lexical tokenization 156→4; characters read 1988→88; allocation 159344→28336 bytes. A separate one-time build of the snapshot: 4 more tokenizations/6800 bytes | 2/4 in both arms | The 39-fold decrease of the number of calls and the −82.22% allocations refer to this path/corpus. The short time of one run is not transferred to the whole product. The tokenizer training saw all 4 exam questions |
| P116 | Unique pairs 15→12, transitions across file boundaries 3→0; the recorded text state 58→50 bytes, hash recomputed | Exam 3/4→3/4; controls 8/12→9/12 | The replay of lawful pairs also changed; the effect on controls is not isolated from it. Ceiling of the project-blind reader: 3/4 exam and 9/12 controls |
| P117 | An ordinary RU→EN query reaches KNN: 0→1 of five rows. The real executor maps are restored, 3 saved reload answers coincide | 3/5→3/5; the exam answer loses «сейчас» (now); reload exact 2/3 | An open path is not equal to a correct translation. KNN is restored from the expected journal, not from an export of the live store |

In P114 the original calibration compared different quantities. The correction based on the former numbers is lawful: product Loss = copy UnscaledLoss = 0.6931472; after the multiplier 1.0833334 the discrepancy with copy Loss 0.75090945 is `6.287647991154444e-8`, less than `1e-5`. This does not justify the old unconditional terminal and does not require repeated training.

Sources: the saved [P114](https://github.com/lubochka/llm_mvp_core/tree/879a07bcd4dd747b3672f9ab32492bd23d14b5ea/experiments-v2/RP01-MICRO/P11401/results/attempt-0001), [P115](https://github.com/lubochka/llm_mvp_core/tree/879a07bcd4dd747b3672f9ab32492bd23d14b5ea/experiments-v2/RP01-MICRO/P11501/results/attempt-0001), [P116](https://github.com/lubochka/llm_mvp_core/tree/879a07bcd4dd747b3672f9ab32492bd23d14b5ea/experiments-v2/RP01-MICRO/P11601/results/attempt-0001), [P117](https://github.com/lubochka/llm_mvp_core/tree/879a07bcd4dd747b3672f9ab32492bd23d14b5ea/experiments-v2/RP01-MICRO/P11701/results/attempt-0001); the independent recomputations above. All absolute values refer to this slice.

## 4. Findings and addressed action

### F01 — the CAS refusal protects the current machine, but the trained candidate becomes unavailable

**Priority P1.** In [TranslationMachine](https://github.com/lubochka/llm_mvp_core/blob/879a07bcd4dd747b3672f9ab32492bd23d14b5ea/27.TranslationDomain/TranslationMachine.cs), `DescribeLostUpdate` promises «the trained candidate is kept». However, after training stagedRuntime, a failed `TryPublishVersion` in `TrainStructuredBatchAsync` returns an ordinary `Fail`. There is no durable checkpoint, handle or returned result that would allow the already paid candidate to be restored. The private object goes out of scope. The CAS itself is useful and stays.

[TranslationStateVersionLostUpdateTests](https://github.com/lubochka/llm_mvp_core/blob/879a07bcd4dd747b3672f9ab32492bd23d14b5ea/Tests/ExperimentFixes/TranslationStateVersionLostUpdateTests.cs) call the second writer already after the first, with an expected version that is stale in advance. This reaches an early refusal **before** training, but not a CAS loss after two captures of the same base. The test «the candidate is kept» does not create such a candidate. Likewise the order «Evaluate captured S0 → writer published S1 → Evaluate finished» is not proven.

**Correction:** R117-03 keeps the rejected real checkpoint before returning the conflict, returns its identity and base, and does not apply it to the new version automatically. Deterministic barriers check the late CAS and the stale evaluation; removing the CAS must break the test. The old R01 in 135 is read with this clarification, not as an order to replace the already existing CAS with a new lock.

### F02 — the corpus fingerprint is ambiguous before the SHA is computed

**Priority P2.** In [CorpusStatisticsSnapshot.ComputeContentHash](https://github.com/lubochka/llm_mvp_core/blob/879a07bcd4dd747b3672f9ab32492bd23d14b5ea/18.CapabilityTraining/CorpusStatisticsSnapshot.cs#L310-L323) the fields are concatenated with unescaped `U+001F` and `U+001E`. Two different documents give identical input bytes: `Text="alpha\u001fbeta", Output="gamma"` and `Text="alpha", Output="beta\u001fgamma"` with one ID. This is a reproducible ambiguity of the encoding, not a SHA-256 collision.

In the current runtime the snapshot is built next to the unchanged rows; **a substitution of the live cache was not reproduced in this audit**. The error concerns the strength of `RequireBelongsTo` as a proof of identity, especially on reuse. Correction R117-04: a versioned length-prefix/canonical encoding, defined null/empty/order rules and negative examples with separators; do not replace this with simply a longer hash.

### F03 — P115 checks part of the provenance on the word of the receipt itself

**Priority P1.** [SnapshotLineageVerifier](https://github.com/lubochka/llm_mvp_core/blob/879a07bcd4dd747b3672f9ab32492bd23d14b5ea/experiments-v2/RP01-MICRO/P11501/src/BlindEvaluator.cs#L117-L205) uses `DeclaredSnapshotRevision` from the receipt as the revision of the new recomputation; there is no independent expected version. `Math.Abs(declaredAverage-recomputed)>tolerance` does not reject NaN; a NaN/Infinity tolerance also weakens the refusal. The loop over lengths checks the actual IDs in declared, but not an extra declared ID. The dictionary DF are already checked in both directions — this error is not attributed to them.

**Correction:** R117-01 accepts a trusted expected revision separately and checks finiteness/range and exact keysets. The honest case keeps PASS; revision-only, NaN, ghost/missing doc and same-count content replacement get a refusal. The IEEE-754 models in the evidence confirm the comparison branch; they do not replace C# execution.

### F04 — P115 declares the exam unseen, although its questions take part in tokenizer.Train

**Priority P1 for the scientific claim.** [Program.cs](https://github.com/lubochka/llm_mvp_core/blob/879a07bcd4dd747b3672f9ab32492bd23d14b5ea/experiments-v2/RP01-MICRO/P11501/Program.cs#L278-L360), the TrainingAlias array and the collection of `trainCorpusText`: all four aliases are equal to `exam_v1.Question` and then go into `tokenizer.Train`; the recorded explanation says the opposite.

**Correction without training:** mark the preprocessing exposure and narrow the conclusion to A/B parity/cost under a common preparation. A future independence check must cover the tokenizer, the normalisation, the vocabulary, the encoder fit, the parameter selection and the cache, not only the final KNN table. The historical gold/split is not redefined post factum. R117-01/06.

### F05 — the mandatory controls are recorded but do not govern the overall fitness

**Priority P1.** In [P115 Program](https://github.com/lubochka/llm_mvp_core/blob/879a07bcd4dd747b3672f9ab32492bd23d14b5ea/experiments-v2/RP01-MICRO/P11501/Program.cs#L640-L751) a change of the frozen weights is only a warning, and the fitness is set by a constant. [Compare](https://github.com/lubochka/llm_mvp_core/blob/879a07bcd4dd747b3672f9ab32492bd23d14b5ea/experiments-v2/RP01-MICRO/P11501/Program.cs#L854-L910) iterates up to the `Math.Min` of the two lengths; it does not check the exact QueryId/full output, and it compares the selected ID and the confidence without a finite guard. A truncated panel or another output of the same ID may fail to break the parity. On the actually saved data the full parity is confirmed separately.

In [P117 Program](https://github.com/lubochka/llm_mvp_core/blob/879a07bcd4dd747b3672f9ab32492bd23d14b5ea/experiments-v2/RP01-MICRO/P11701/Program.cs) copyFaithful, cold, journal, reload and budget are recorded, but the overall status is again a constant; only leakCheck throws explicitly. The runner relies on the process exit. The old P114 `verifierOk` has the same unclosed remainder.

**Correction R117-01:** the list of mandatory check IDs is set by a trusted assignment; missing/false/unknown forbids a scientific VALID and a successful result. A negative sample counts as a passed control only when the observed refusal matched the expectation set in advance. Each flag is broken separately, without a model. The process, the fitness of the measurement, the budget, the hypothesis and the product acceptance are separate fields, not one PASS.

### F06 — the total expense does not match the scientific panel; P116 trained for diagnostics and after a late failure

**Priority P1.** The actual expense is kept, not subtracted because of the name control/calibration:

| Experiment | Clarification from the source and the saved data |
|---|---|
| P114 | `budget-audit.json` explicitly writes 16 extra forward outside the assignment, but keeps `within_assigned_budget=true` |
| P115 | 18 main reads + 6 retention = 24 with 18 assigned; neural updates 0, the records of memory lessons have their own count |
| P116 | [RunArm](https://github.com/lubochka/llm_mvp_core/blob/879a07bcd4dd747b3672f9ab32492bd23d14b5ea/experiments-v2/RP01-MICRO/P11601/Program.cs#L647-L653) first trains `Train(uniquePairs)` for the before-fingerprint, then `Train(presented)`. A:15+21=36; B:12+17=29; one physical attempt is 65 Learn instead of the 38 counted. Two saved attempts give **130 source-derived Learn**, 72 recorded Ask |
| P117 | 18 scientific + 5 implementation-control = 23 Execute; 6 + 3 = 9 TrainOnExample. Two early build failures did not train; do not present them as three training runs |

P116 first failed already after training because of the formatting of the evidence; the repeat trained again. Correction R117-02: a ledger on the real inputs in Learn/Train/forward/Execute, summing of all physical attempts; a separate saved-only mode in which the training and model callbacks are unavailable. Do not increase the historical cap retroactively. The claim «130» is a reconstruction from the source and the saved maps of the two attempts, not a new instrumented measurement.

### F07 — the launchers admit a false terminality and an incomplete proof of process termination

**Priority P1.** In [P116 Run-Experiment.ps1](https://github.com/lubochka/llm_mvp_core/blob/879a07bcd4dd747b3672f9ab32492bd23d14b5ea/experiments-v2/RP01-MICRO/P11601/Run-Experiment.ps1#L325-L367) JSON `null` is parsed successfully; the object checks are skipped, the list of errors is empty. The result `COMPLETED_AND_PARSED` may coexist with `receipt_parsed=false` and exit0. This is an exact model of the branch; PowerShell was not run.

In [P117 Run-Experiment.ps1](https://github.com/lubochka/llm_mvp_core/blob/879a07bcd4dd747b3672f9ab32492bd23d14b5ea/experiments-v2/RP01-MICRO/P11701/Run-Experiment.ps1#L72-L129) `[bool]$o.terminal` treats the non-empty string `"false"` as true; an arbitrary state is not strictly bound to the expected stage/attempt. Neither runner gives a full observation of the tree: P116 lists the immediate children, and an observation error may become an empty list; P117 `HasExited` proves only the termination of the root. The audit does not claim that a live descendant really remained in the historical run.

**Correction R117-02:** a strict schema of the root object and of the mandatory types, the original expected experiment/attempt/stage/source, a boolean terminal and an enum state, the link exit/scientific outcome. For the tree distinguish absent/alive/not observed; count PID+start-time recursively. Check a dummy child+grandchild and an observation failure separately from the model. The former R02/P108–P113 remain necessary.

### F08 — the seam check of P116 does not bind the declared project to the source stream

**Priority P1 for provenance.** In [BoundaryChecker](https://github.com/lubochka/llm_mvp_core/blob/879a07bcd4dd747b3672f9ab32492bd23d14b5ea/experiments-v2/RP01-MICRO/P11601/src/BoundaryChecker.cs#L24-L123) the trusted `BlindStreamRecord` contains FileId/Tokens/hash, but not the project identity. The `CurrentProjectId/NextProjectId` of a pair are not proven by the stream: a change of the project alone keeps the verdict. The existing six file controls really work; they do not cover this case. A short hash with the slice `[..12]` and a repeated FileId through `ToDictionary` may give an exception instead of a refusal.

**Correction R117-05:** the stream key `(projectId,fileId)`, both ends/positions/tokens and the hash are checked against the bytes of this key. An honest stream passes; a project permutation with the former tokens/count and a malformed/duplicate input are rejected with an explanation. Do not present an isolated CountMemory as a reproduction of the whole native E43: the original E43 has a replay of the old corpus, P116 has ownPairs.

### F09 — P117 keeps the expected KNN journal instead of the state of the real store

**Priority P1.** [ExpectedKnnWrites](https://github.com/lubochka/llm_mvp_core/blob/879a07bcd4dd747b3672f9ab32492bd23d14b5ea/experiments-v2/RP01-MICRO/P11701/Program.cs#L725-L750) in [P117 Program](https://github.com/lubochka/llm_mvp_core/blob/879a07bcd4dd747b3672f9ab32492bd23d14b5ea/experiments-v2/RP01-MICRO/P11701/Program.cs) constructs the expected nine records from the lessons. Only Count is compared with the live KNN; then this journal is imported. Its identical hash proves the journal, not the actual source/target/signature, order and multiplicities of the live store under its existing schema.

The real executor maps were really exported; their hash and the saved answers after import coincide; this useful fact is not discarded. The explanation «the internal export is unavailable from a separate assembly» is wrong for the final [Experiment.csproj](https://github.com/lubochka/llm_mvp_core/blob/879a07bcd4dd747b3672f9ab32492bd23d14b5ea/experiments-v2/RP01-MICRO/P11701/Experiment.csproj#L33-L43): the native `.cs` files are included by `Compile Include` into the same assembly. The existing internal `ExportCheckpoint/ImportCheckpoint` in [contracts](https://github.com/lubochka/llm_mvp_core/blob/879a07bcd4dd747b3672f9ab32492bd23d14b5ea/27.TranslationDomain/TranslationUnitContracts.cs#L410-L424) and [trained units](https://github.com/lubochka/llm_mvp_core/blob/879a07bcd4dd747b3672f9ab32492bd23d14b5ea/27.TranslationDomain/TranslationTrainedUnits.cs#L549-L590) are accessible to such a host by the structure of the source. A new successful build is not claimed by this.

**Correction R117-06:** use the actual export/import, keep the journal as the oracle; a same-count corrupt target/signature must break the reconciliation. If the actual snapshot was historically not saved, honestly `NOT_OBSERVED`; it must not be invented from the lessons, and one must not «restore the proof» with a new Train. A check of the full TranslationMachine through a project reference remains a separate future product acceptance.

### F10 — a local gain is mixed with a stronger causal or semantic conclusion

**Priority P2.** The P115 report calls the IDF of cedar zero at df=N=4, although the formula gives `log(10/9)=0.10536051565782635`. The common normalised contribution does not distinguish the candidates, but numerically it is not zero. In P116 one seed on lists of length 15/12 chooses different lawful replays, so the +1 control cannot be attributed to the seams alone. In P117 the translation `the violet lantern glows` does not convey `now`; a fallback with a copy of the Russian text is not a typed refusal. The correct candidate stands first; one hit does not prove protection against FIFO, all collisions or all directions.

**Correction R117-05/06:** add a dated explanation next to the historical report and keep the raw. For a future causal assignment, pin the replay to the stable ID of the pair; check the quality of the full answer, lawful refusal, FIFO and a same-cell distractor with separate controls of their own. Do not raise the old score and do not change the gold in order to call a useful mechanism a subject success.

### F11 — the queue is closed, but the P116/P117 cards still offer the initial launch

**Priority P1 for the next executor.** At the original SHA Q117 is already `RESULT_RECORDED`; 130 rows, 117 recorded and 13 designed, the first unrecorded one is Q118. However, the passports [P116](../experimets/cards/P116-e43-file-boundary.md) and [P117](../experimets/cards/P117-translation-direction-memory.md) still have `DESIGNED_NOT_RUN / SHALL_IMPLEMENT` and an active primary work order. The warning at the top does not remove the contradiction inside the copyable task.

**The documentary correction is performed by this package:** the cards are converted into recorded/saved-evidence repair; the current prompt and index are clarified. The order, budgets, gold and numbers are kept. Q118 is navigation over the already assigned program, not a permission for a new launch from the audit. The detailed addressed coverage is in 140.

## 5. Unclosed former findings, checked in a targeted way

| Former owner | What remained | What must not be wrongly declared absent |
|---|---|---|
| 135/R02, P108–P113 runners | The P108 build may leave a common successful terminal; P109–P113 on a repeated entry return 0 because exit.json exists, without a strict check of the past result | P114 has repeat-exit4; do not extend another runner's defect to it |
| 135/R03, P110 NumericOutputVerifier | Non-finite actual/expected/tolerance and the tolerance boundaries | An executable numerical check is needed, not one list of values |
| 135/R05, P111 AddressingVerifier | The After owner keyset/extra owners are not proven by a single Before/count | Before owner checks already exist |
| 135/R04, P112 verifier and trainer | The experiment trusts the claimed hash; the product validated material still must be linked to the actually consumed DPO/text/KNN rows | Product guard e16987c exists; legacy material without lineage must not be turned into a blanket ban on Train; instead the corresponding scientific axis is marked NOT_EVALUATED |
| 135/R06, P113 channels | The full vector/per-channel energy and the exact fractions are not restored from the declared scalars alone | The finiteness check in P113 already exists |
| 135/R08, P114 copy | The all-zero copy still reaches the optimizer; the verifier and the common terminal require repair; extra forward and hard deadline | The product DpoTrainer already excludes all-zero; the old copy and the product are different owners |
| 124/S03, ProjectWiki routing | `HasPassedEvaluationGate` trusts the evidence thresholds and is not protected by a full finite/range/local-policy contract | Do not cancel the already implemented lawful positive paths |
| 124/S06, OrchestrationPlanMachine | Import carries over PassesGate and partly mutates fields before the import ends; the restored gate must be bound to the local policy and state | `CreateImportedEvaluationGate` already has finite checks; the problem is not their absence |
| 124/S14, BpeTokenizer | `DecodeToBytes` silently skips unknown token IDs | The new UTF-8 suffix guard solves a different, narrower task |

This list is limited to the branches viewed. It does not close the other historical R/S and does not create a new priority above Luba's direct task.

## 6. Decision on the transfers

**P114:** the mechanism of excluding zero is written in the product; accept it through its own active/all-zero/optimizer/ordinary-consumer checks, without repeating PRIMARY. **P115:** the snapshot is already written; correct the identity framing and accept the real invalidation/cost boundary, keeping the scalar formula. **P116:** a ban on false cross-file pairs is scientifically justified, but the transfer must use the actual project/file bytes in the native E43 and its own receipt. **P117:** the transfer of the RU→EN extension has a proven benefit for reachability, but not yet for an exact translation, all directions and a real KNN restore.

The full acceptance chain for each: the entry of an ordinary caller → the changed unit → the published trained state → the ordinary reader → the restored new machine. A control that bypasses even one named link closes only its own local part.

## 7. Opening the next work

The acceptance of the corresponding experiments needs R117-01/02: the repair of pure checkers, schemas and saved-only finalisation. The common queue keeps Q01 as the first subject owner; the R117 sections do not create a competing order. It does not require a new scientific trajectory. R117-03/04 pin the product remainders CAS/cache. R117-05/06 separate the actual evidence from the unproven parts of P116/P117 and prepare a separate acceptance. A native launch is closed only by a real result on the exact source; this document and the existence of future tests do not replace it.


## 8. Publication delta c257523: do not assign the already performed part of R04

The delta was checked on five source files, without a native run. In DefaultLogicalCapabilityTrainer the actual finalPreferences and combinedTrainingText pass through AdmittedTrainingMaterial.Admit **before the first AcquireMutationPermit**; both consumers receive one carrier. The new binding looks for the Content of frozen non-Train rows in the actual Prompt/Chosen/Rejected/common text; the receipt is really read by trace. Null provider/material keeps the former path NOT_EVALUATED_NO_LINEAGE. This is a real strengthening and a partial execution of R04.

Open: the KNN corpus outside this admission, the positive coverage of all consumed bytes by the allowed TRAIN, the transfer of the receipt into the durable training result/checkpoint, the old experimental P112 checker and the native integration check. The six new tests call Admit directly and remain UNRUN; the helper joins the combined text with a line break, while the product uses a space, so the helper does not prove the exact production materializer.

**PUB01, P2 — the same encoding error in the new digest.** ComputeConsumedDigest joins the fields with a newline. With identical combined/rejected, the pairs Prompt="alpha\nbeta", Chosen="gamma" and Prompt="alpha", Chosen="beta\ngamma" have different fields but identical serialized bytes and hash. The new heldout filter is not bypassed by this example: it reads the real strings separately. The correction is included in R117-04 together with F02, with an explicit scope of a text-only fingerprint.

**PUB02, P2 — the promise of full independence of the carrier is stronger than its shallow copy.** In preferences the outer array is copied, but TeachingVector is a mutable float[]. The caller and the issued copy keep a reference to this leaf; the current test changes only the array slot. The upstream SnapshotPreferences of the real trainer already deep-copies the vector, so a substitution in the current runtime is not proven by this audit. Correction R117-01: the carrier owns the mutable leaves and issues separate copies, or honestly narrows its contract; for the full ownership chosen in 139 — two leaf-mutation negatives and the former positive.

Moreover, the search over all non-Train Content is stricter than a user policy with an allowed Dev overlap. In the standard profiles both forbid flags are true; no regression of the standard profile was observed. Before a wide application the binding should be reconciled with the declared flags; this is not a ground to forbid legacy training.

Primary sources, limits and exact lines: [publication reconciliation](../../../../experiments-v2/_audits/2026-11-03-post117-audit/publication-c257-reconciliation.md). The [Python witness](../../../../experiments-v2/_audits/2026-11-03-post117-audit/recount-consumed-encoding.py) and [its result](../../../../experiments-v2/_audits/2026-11-03-post117-audit/consumed-encoding-witness.json) show the encoding and the alias model; this is not C# execution.


## 9. The last reconciled delta 918765f and protection against a repeated P118

Two changed product branches, nine new source tests and only status/outcome of P118 were checked. **A full audit of Program/runner/verifier/raw of P118 was not performed.** Source/results of the main 879a07b are not overwritten. Exact primary sources and limits: [publication reconciliation 918](../../../../experiments-v2/_audits/2026-11-03-post117-audit/publication-918-reconciliation.md).

**S03 is already corrected in the source part:** the ordinary routing helper checks the finiteness of three observations and the match of the saved thresholds with the trusted 0.95/1/.85, and compares with these constants; a false persisted flag forbids passage. **Remainder:** the upper bounds of the fractions and the link of the evidence to the actually evaluated snapshot/version. The finite values 2/2/2 pass exactly this gate with the correct thresholds: this is a source counterexample, not an executed bad request. The result of the ordinary Selected/CanStartTargetRunner and the full matrix of numbers/thresholds still require acceptance.

**S06 is already corrected in the source part:** a common validator before mutation on both import roads checks finite/[0,1]/.75 and rejects a contradicting passed checkpoint. An honest low result is allowed as an unverified state; do not require its full ban. **Remainder:** a legacy unknown count differs explicitly from a measured zero; file bytes → LoadCheckpointAsync and the preservation of the trained maps/ordinary answers on a refusal must be checked by a native slice of their own. Nine new tests UNRUN; a comparison of the cold export summary does not prove this last chain.

**P118 already has a recorded external attempt.** Status declares COMPLETED/VALID_FOR_NAMED_UNIT and 8 presentations/10 scientific GeneratePlanAsync; the outcome has terminal=true and build/run/exit0. These are observed claims of the files, not independently confirmed scientific fitness/expense/benefit. At this pin report.md was not found. Q118 gets RESULT_RECORDED_EXTERNAL_UNREVIEWED and the current saved-evidence prompt. The original lessons, gold, budget and commands remain in the historical passport; a new PRIMARY for the sake of a report is not assigned. The first unrecorded row is now Q119, navigation only. The historical 117/13 at 879a07b remain correct for their slice.

## 10. Reconciliation of the publication 84f

The publication reconciliation of 84f: the external register is rewritten by the owner into 114 independent works with a single queue Q01–Q66; this structure is kept, the R117 are put in as clarifications of the existing owners. The external row of the result P118 is kept; the report is already published. From 84f the diff of the paths, the overlapping documents and the presence of the report are checked, not a new ClaimCorrectionReader and not a scientific implementation of P118. The main checked owners F01–F10 are not changed by the delta 918→84f. The [P118 report](https://github.com/lubochka/llm_mvp_core/blob/84fcd8e43550d4fc23ed83c41f304c4d4b7a761d/experiments-v2/RP01-MICRO/P11801/results/attempt-0001/report.md) has Git blob7977da387f591cfc23f06dbc3ef707ebc3cff46c; the beginning was read to confirm presence, a full scientific review is not claimed. The historical absence at 918 does not mean absence in the current branch.
