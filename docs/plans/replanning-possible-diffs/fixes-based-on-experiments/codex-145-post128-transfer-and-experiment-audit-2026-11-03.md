# After P128: an audit of the transfer, of the accuracy of the experiments and of the working acceptance

Date: 3 November 2026. The verified source of core: **`f8784df037b59cf878889eef4d0956f5d0c985e7`**; planning: **`5df24354aa803f7ed5dd3bac48146466e2feb189`**. Later `c5e71139e8ea8593fec1544094558eaa27cde5ff` was read: it adds only SESSION-HANDOVER and does not change the product or the experiments. The publication of this audit does not declare a later product verified automatically.

**Conclusion: the useful execution of the experiments is confirmed by the saved data, but part of the transfers and of the automatic acceptance remains unclosed.** The main recurring defect: a checked property is written into a file or a separate test but is not linked to the real recipient and the final decision. The new example in the product is the loss of a row's identity when the provenance is resolved; the new examples in the experiments are an incomplete reconciliation of the restoration and a refusal that is not passed outside.

Execution documents: [addressed plan 146](codex-146-post128-addressed-repair-plan-2026-11-03.md), [card coverage 147](codex-147-post128-card-coverage-2026-11-03.md). The former [142](codex-142-post125-transfer-and-experiment-audit-2026-11-03.md)/[143](codex-143-post125-addressed-repair-plan-2026-11-03.md) keep their ground; the confirmed remainder and the new delta are named separately below.

## Delta before publication: the BOM correction has already arrived

A repeated reading of the branches found core [b4af9eef](https://github.com/lubochka/llm_mvp_core/commit/b4af9eef70f52020e3b10558fe86287dfb054023) and planning `95f992c1b2add07e25e9858b57e7c9c0a0d12594`. **The BOM/hash cause is corrected in b4:** HashOfText and both sync/async writers now use a single `Utf8BytesOf` without BOM, the readback is kept. The product edit belongs to this parallel line, not to this audit. The published registry record reports Release before 26/29 and after 36/36, including 7 more checks of R17. Raw TRX, the full filter manifest and full DLL hashes for an independent re-reading of this record were not provided; this is a reported targeted acceptance, not the auditor's own native run.

**Open for Q01 remain:** the observed winner from the same CAS operation, the late cancellation of Evaluate after the barrier, the connection of the store into the ordinary composition and the planned independent load of the candidate by another process. The existing candidate tests use an explicit store and a load in the same process. The BOM repair is not assigned again. Eight files coincided with 9d4 precisely on the main slice f878; b4 changed one of them and did not touch the other checked product paths.

In the new scaffold `P12901/Run-Experiment.ps1:148–149` the same defect E128-3 is repeated: instead of an external refusal only Say is executed. This is a source-only observation, not an experiment result; an addressed check was added to the owner of Q129 without a new run. In b4 seven preparation files of P129 were published, but there are no results of this attempt: the main queue stays 128/131. The planning merge keeps the former cards and adds QA rules/the index. The fresh additions to the registry and the handover, as well as planningREADME, were kept during the reconciliation. The detailed ground: the [publication delta](../../../../experiments-v2/_audits/post128-2026-11-03/reconciliation-b4af9eef.json) and the [independent review of b4](../../../../experiments-v2/_audits/post128-2026-11-03/independent-b4-review.md). Below, historical addresses refer to f878 unless b4 is explicitly named; the current remainder takes this delta into account.

## 1. What exactly was checked

- The product paths of candidate saving/concurrency/cancellation, DPO owner/recipient, material provenance, E43 pairs and the related tests were read directly. Eight key product files fully coincide with the former slice `9d4d79d`; the [reconciliation of sources](../../../../experiments-v2/_audits/post128-2026-11-03/prior-source-comparison.json) does not mean that the whole repository is unchanged.
- P117–P125 were checked in a targeted way against the previously found risks and the saved JSON/sources. For P126–P128 the programs, wrappers, all completed attempts and the link of mandatory outcomes with exit were additionally traced. This is not a repeated scientific attestation of all 131 queue rows.
- A new **recount of saved data** and of static distinguishing examples in Python was performed. Its [code and results](../../../../experiments-v2/_audits/post128-2026-11-03/README.md) do not call Train, Predict, CLR or PowerShell and do not change historical results. For 219 files of the checked snapshot the match with Git blob SHA was checked, there are no discrepancies; the line endings of the checkpoint were restored only by the match with the remote SHA.
- A native build and discovery were attempted; both commands ended with `127: dotnet: command not found`; `pwsh --version` also `127`. [Exact receipt of the environment](../../../../experiments-v2/_audits/post128-2026-11-03/native-environment-receipt.json). **Fresh native acceptance: `NATIVE_UNRUN_RUNTIME_ABSENT`.** This is a limitation of this environment, not a ban on tests and not a requirement of a repeated permission from the owner. The published receipt of the former Debug run was read; its TRX and the executed DLL are not available here.

The architectural review was used to separate state, owner and consumer; planning/plan-review for dependencies and queues; code-examination for the real branches; test-integrity/debug to distinguish a product error from an error of the task setup; QA/automation for exit, freshness and output directories; prompt-patch-authoring for the full handed-over task in the current block of the card; human-readable-architecture-audit to separate fact, limit and next action. The applicable sections of the repository skills were read; reading an index or a search is not passed off as a full reading of all large skill files.

## 2. Confirmed open product remainders

| Remainder / importance | What really exists | Why the transfer cannot be accepted yet |
|---|---|---|
| F125-01, P1 — candidate file and ordinary composition | Staging/CAS/store are implemented; **BOM/hash corrected in b4**, 36/36 targeted Release published | The ordinary Tatoeba producer does not connect the store; actual CAS winner and late Evaluate cancellation are open separately. A load by another process is not proven by this targeted set |
| F125-02, P1 — DPO owner | The recipient checks real bindings, shapes, the separation of the reference and the base weights | The identity is composed from the reference content and the parameter names: different objects of one checkpoint are indistinguishable. The ledger is separate for each capability; the ordinary issuer does not pass the owner. **Addition:** the public admitted constructor leaves recipient=null and skips the owner check even with a declared owner |
| F125-03, P1 — late cancellation of evaluation and CAS provenance | The late cancellation of structured training is already handled | `EvaluateAtVersionAsync` does not re-read the token after the barrier before publication. CAS returns bool, and the artifact later reads CurrentVersion: a third writer may substitute the actual winner of the conflict in the record |
| F125-13, P2 — E43 stream key | Pairs are already extracted inside files; both ends have provenance | `StreamKey` glues project/file together with ` :: `: different tuples may give one key. The existence of the corrected file boundary does not correct the identity of the stream |

Addresses and controls: [independent product review](../../../../experiments-v2/_audits/post128-2026-11-03/independent-product-review.md), `TranslationLostCandidateArtifact.cs:144–147,170,203,243–274`, `TranslationMachine.cs:205–212,627,1008,1063–1065`, `DpoTrainer.cs:445–456,503,521,1426–1454`, `DpoMutationAdmissionCapability.cs:37,49–71`, `ServerOwnedLegalTrainingTeacherAdmissionAuthority.cs:149,192`, `E43PairProvenance.cs:253`.

These are confirmed remainders of the main slice, not four new regressions; the BOM part of F125-01 is already corrected in the late delta b4. The addressed owner control is not mixed with the separate contract of external admission T121-PERMIT. The historical wording, cancelled by the protocol of 15.11.2026: this contract was called awaiting a decision. The current verdict under the protocol of 15.11.2026, confirmed on 22.11.2026: the admission to change live weights is an architectural binding of the right to change to the issued capability and to the verified recipient instead of comparing the assembly name, plus a reconciliation of the owner with the actually changed bytes at the boundary of the change; only the separate variant with a private assembly signing key belongs to the owner. A current capability is still required; a bypass of the check of the **owner's address** was found, not proof of the absence of any admission. Keep the working staging, the late cancellation of training and the file-boundary extraction.

## 3. New defects of material provenance

### F128-01, P2 — identical content destroys the distinction of lawful rows

`CapabilityMaterialLineageGuard.ResolveSingleSourceRow` (`308–327`) groups the found rows by family, then returns `rows[0]`. In `178–184` the claimed SourceRowId is compared precisely with this first row. The contract allows different SourceRowIds of one family with identical Content; before the resolver only repeated IDs are forbidden.

Two Train rows with identical text and different IDs of one family plus an independent Test are an allowed positive case. The second Train row is rejected with `LINEAGE_CONTRADICTS_CONTENT`; when only the second row is fed, a permutation of the trusted list changes the refusal into a success. This is a product error even without a disputed Train/Test overlap. The existing `ExamContentAppearingInTrainUnderANewName_IsRejectedBeforeLearning` (`CapabilityMaterialLineageTests.cs:154–180`) for the same reason does not reach the expected `FORBIDDEN_CONTENT_OVERLAP`.

**Correction:** after an independent recount of the content and a check of the single family, choose the claimed ID among the trusted rows that really matched. Take Family/role from this row; still reject an unknown ID, a different text and several different families. The failure must not be removed by simply replacing expected with the actually received code: the positive allowed case would stay broken. [Independent check of the contract](../../../../experiments-v2/_audits/post128-2026-11-03/independent-lineage-review.md).

### F128-02, P2 — separate Dev/Test policies turned into a common ban

The public `CapabilityMaterialIntersectionPolicy` defines four independent flags. The guard merges Dev and Test and then uses an OR of two bans (`198–244`). An example that does not depend on the previous defect: Train and Dev of one family have **different** texts, Test is of another family; only Train/Test-family is forbidden. The contract allows the input, the code forbids it because of Train/Dev. The normalised block (`219–232`) in addition does not take the content flags into account at all.

This is an excessive refusal in a selective policy, not a discovered leak. The two built-in policies with all flags true do not change. The repair keeps the role sets separate and applies each ban to its own pair; do not weaken the separate stricter protection of the actually consumed held-out bytes in `Admit`/`RefuseHeldOutContentInConsumedMaterial`. A matrix of the four combinations TrainTest/TrainDev for family, exact and normalized is needed.

## 4. New defects of the acceptance of experiments

### E128-1, P1 — the full state is recorded but not compared

In `P12801/Program.cs:554–586`, after the load, the keys/targets of phrases, their number, the number of KNN entries and the absence of another topic are really checked. This is a useful comparer. But it does not compare the full TopicSourceMap, the KNN targets, the lineage, the order of phrases or the SHA/sizes of the bundle. The full `StableState` is computed (`1110–1129,1263–1277`) and written on both sides, but its equality is not part of the acceptance.

A static reproduction of **precisely these predicates** accepts the original and rejects a replacement of a phrase target; at the same time it lets pass an empty TopicSourceMap, a replacement of a KNN target at the former count, a replacement of the source lineage, a permutation of the phrase enumeration and a false bundle SHA. The [seven cases](../../../../experiments-v2/_audits/post128-2026-11-03/p128-static-counterexamples.json) are not a native Load: a future test must build an admissible state and reach the same comparer through the real loader.

The positive evidence is kept: checkpoint **28 167 bytes**, SHA256 **`a541d5cd7368b858eaf1a606b54fa959a38f586546857787198afd106be532be`**, the size and hash matched the bundle; writer/child StableState equals **`3347399707582fe13abe5d20ff0f35d750bc0c459d4335f362247f0c596e9643`**. An actual loss of memory in this attempt was not found. An insufficient guard against a future divergence was found.

### E128-2, P1 — the consumer results do not influence the mandatory result

The child records 29 retention answers, two exam answers and four calls of the composer (`592–612`), but their equality with the expected behaviour does not add errors to `Problems`, on which the exit depends (`628`). Three sensitive interventions (`365–368,695–746`) are also measured, but their expected effect is not mandatory for the final decision.

With a successful API a wrong answer can remain an honest `ExactCorrect=false` in JSON and not change the result. The repair links the completeness of the set of IDs, the state, the ordinary output and the effect of the controls with the common finalizer. A scientifically negative A/B result with a sound procedure remains a valid negative result: it is forbidden to demand a win of B as a condition of «the experiment is executed». Procedural fitness, the hypothesis and the permission of the transfer are three separate conclusions.

### E128-3, P1 — the external wrapper does not return the refusal of the processes

`P12801/Run-Experiment.ps1:95–118` keeps both exits and on failure only calls `Say`. There is no explicit `exit` or exception. On normal completion `pwsh -File` returns 0 ([official Microsoft semantics](https://learn.microsoft.com/en-us/powershell/module/microsoft.powershell.core/about/about_pwsh?view=powershell-7.6#-file---f)). A red JSON or a warning does not replace a negative external exit. Four combinations producer/child are needed: 0/0, 9/0, 0/9, 9/9; only the first completes the wrapper with success. This is checked with small processes with a given code, without repeating training.

### E126-1, P1 — a qualification refusal and a skipped restore turn into DONE

`P12601/Pnl0407L2Bridge.cs:184–200` writes `START_QUALIFICATION_FAILED` and returns from void. `Program.cs:97–114` then returns 0. The wrapper checks only the exit, lets the absence of a mandatory checkpoint pass through `continue` (`Run-Experiment.ps1:105,108`) and prints the assigned arms/updates (`128–136`). Counterexample: zero qualified lessons, zero updates, no checkpoint, but the external DONE is still reachable.

In all 16 saved arm results the qualification passed, there is `ARM_COMPLETED` and a change of state. The negative path is a defect of the acceptance program, not a refutation of these recorded updates. The repair returns a typed result, counts what was executed and makes skipping a mandatory restore a negative overall result.

Detailed addresses and paired acceptances of all four findings: [independent check of P126–P128](../../../../experiments-v2/_audits/post128-2026-11-03/independent-experiment-review.md).

## 5. What the experiments really showed

| Experiment | Saved useful observation | Exact limit |
|---|---|---|
| P117 | Reachability of the trained directional memory 0/5 → 1/5 | Semantic accuracy 3/5 → 3/5; the experimental consumer does not prove the ordinary live KNN path |
| P118 | The learned payload reaches GeneratePlan in one mode and does not reach it in the other; 10 calls, 8 presentations | The historical lexical rubric did not distinguish opposite instructions; its correction on the saved answers does not require new training |
| P119 | Real updates distinguish states at different LR | Two attempts of 8 updates each =16; accuracy 2/4 did not change; the first FAILED_REQUIRED_CHECK must not be read as a general accepted acceptance |
| P120 | The kept negation enters the counting memory of transitions | This is not an understanding of negation. PPL of different alphabets does not give a common price of quality; the native measurer reports a shortage of Level1 tokens; nested calls are counted separately |
| P121 | In the experimental registry the address of the recipient is corrected 0/1 → 1/1 | This is not proof of the product registry. Empty serialised fingerprints do not confirm optimizer/RNG isolation; in total 2 updates, 40 generations, 40 scoring forwards |
| P122 | 10/10 root differences recognised against 1/10; full preservation 9/10 against 0/10 | Only the number of filled positions is passed on. The identity of the operator and the cap32 boundary are not proven by this |
| P123 | On the geometric prototype 2/4 → 4/4 | Check Feature/gold provenance and nonfinite with the working oracle. Geometry as evidence in the product does not mean a trained visual critic; count both attempts |
| P124 | A narrow discriminator of the base type got executed indicators | A negative that started from an already rejected package does not prove sensitivity to the label; an originally passing base is needed |
| Q125 / P25 | Eight lessons: 0 → **19/24**, restoration **19/24**, literal parity24/24 | There are no lessons on negation/questions: the ability is not measured. Wrong answers with the negation removed and confidence0.99 remain an observation |
| P126 | 16 arms / two cycles, **28 updates**; in all A/B the final weights and RNG are equal | The answers were already at the ceiling 66/66 and 46/46; the margin grew, no new fully right answer was acquired. Old HintPath DLL, the branch tip was not built; there is no free generation |
| P127 | p1/p2 and h1/h2: **1/2 → 2/2**, C0/2; B keeps the other rows | Narrow order/label controls, not a general language ability. In the second attempt **9 real mandatory checks**; the former accusation of a constant status does not apply here |
| P128 | The old copy of the enumeration: **1/2 → 2/2**, long string 6/8 →8/8; learned ordinary retention29/29, exam2/2 before/after fresh-load | The live product DP planner is already 2/2. The cap in the current product must not be raised on this basis. The correctness of the saved attempt and the completeness of its automatic finalizer are different things |

The sources of the table are the corresponding `experiments-v2/RP01-MICRO/P11701`–`P12801` in the pinned SHA, `metrics/status/arm-result` and the reports; the new numeric recounts are in [recount.json](../../../../experiments-v2/_audits/post128-2026-11-03/recount.json). For old errors the detailed ground stays in 142; a new completeness of their native check is not claimed here.

### Actual price of the latest attempts

- **P126:** attempt0002/0003 — 14 updates each, 28 together. Per cycle 56 measured diagnostic forwards; training/reference56 and backward28 are computed, not instrumented counters. Held-out probes16 and 32. Numbers of different categories must not be added up into an «exact model count» without a definition. The original unsuccessful build is a separate attempt without performed training.
- **P127:** in each cycle the passport 3 fit/30 lessons/36 reads and separately the controls 2 fit/20 lessons/32 reads. Together **10 fit/100 lessons/136 reads**; additionally 24 cold observations, 24 graph executions/48 node calls and 6 receipt checks. Save/load was not performed because there was no available API; the journal of examples is not declared a checkpoint.
- **P128:** **1 batch/29 lessons**, 64 ordinary Flow(33+31), 17 copied composer(13+4), 2 separate live planner references. The reader is another saved PID, Train0. The comparison of hashes here was performed over the saved files, not by a new run of the reader.

## 6. QA: what the big run means and what it does not prove yet

The published [receipt full-test-run-01](evidence/2026-11-03-full-test-run-01-receipt.md) reports Debug, discovered16338, executed16243, passed15615, failed628, skipped95, exit1. The result is big and useful: it found an incompatible named parameter of a test and, after the correction, real assert failures. But the raw TRX25.7 MB and the full log lie outside the repository; this check recounts the **receipt**, not the whole TRX independently.

**F128-03, P2 — sufficiency and preservation of the QA evidence.**

1. The table of 14 new classes gives **12** green, 124 discovered, 121 passed and 3 failures in 2 classes; the phrase «11 of 14» is wrong. The later handover already writes 12. Seven failures in the files touched by the session and three failures in these 14 new classes are different counting areas; they must not be mixed.
2. One assert failure does not exclude a wrong setup or an outdated contract. Each failure needs the path reached, an independent expected and actual. For candidate BOM the source explains three identical early refusals; for lineage there is an allowed positive case above. The other 621 can be declared neither a new regression nor an old baseline without a comparable before-run.
3. The receipt has 149 tracked paths changed by tests; this is not the number of published artifacts. The commit `4736a94` contains 149 changed paths in total, among them 113 `artifacts/`: 108 replacements of the working directory, 2 changes of installed-runtime0→1 and 3 other artifact files. This is a confirmed contamination of the saved surfaces by the current run, not proof that each measurement is false. Machine-dependent evidence is admissible if it is tied to a concrete environment and a new run; overwriting a historical result is inadmissible.
4. A new test run must be Release according to the current handover, in a separate directory with a run ID, full source/build hashes and the raw result. If Debug is needed for comparison, it is done separately. Switching to Release does not turn the past Debug into an executed Release.

The historical receipt is kept in full; a dated correction is added to it, the past is not rewritten. This audit did not introduce a new product algorithm and did not change gold or the test expectations.

## 7. State of the queues and the completion limit

A machine recount of the main table `| Q... |`: **128/131 RESULT_RECORDED (97.7%)**, Q129/Q130/Q131 without a recorded result in this slice. The handover reports work on Q129 and a separate owner of Q131; this is not a result and not a permission for the auditor to run them. In the cards Q127/Q128 the outdated future status was replaced; the current point of the queue is taken from the index, not from the old NEXT of card 126.

The first work of the **transfer queue remains Q01 / `135-R01-CONCURRENCY`**, then Q02→Q03→Q06; Q04 is suspended, Q05 depends on it. The new findings are assigned to existing owners and do not create a competing queue. The editorial repair and the recount are completed; the product corrections and the Release acceptance are not declared done. The closing conditions of each remainder are given in 146.
