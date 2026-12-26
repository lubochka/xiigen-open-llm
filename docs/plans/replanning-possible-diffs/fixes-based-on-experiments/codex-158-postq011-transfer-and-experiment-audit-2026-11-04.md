# 158. After Q011: what has really been transferred, checked and remains to be corrected

4 November 2026. Checked core: `45bd4e371f511e29c053f8117d61f43365abb460`, planning: `9cd53517311be504a89f0e04cdcea0afb011bf8c`. This is an addressed continuation of the audits [149](codex-149-post131-transfer-and-experiment-audit-2026-11-03.md), [154](codex-154-postq003-artifact-and-transfer-audit-2026-11-03.md), [153](codex-153-p115-p127-transfer-boundaries-2026-11-03.md) and [157](codex-157-postq003-executor-context-repair-2026-11-04.md), taking into account the published Q004–Q011. [Correction plan 159](codex-159-postq011-addressed-repair-plan-2026-11-04.md), [card coverage 160](codex-160-postq011-card-coverage-2026-11-04.md), [evidence contract 51](../experimets/codex-51-postq011-evidence-boundaries-2026-11-04.md).

## 1. Conclusion for the decision

The restoration of the experiments has advanced substantially. It clarified the scientific conclusions and returned the original Git objects, but it did not close the product acceptance of the transfers. A concrete new link to the product is Q007: the external checker rejects an incomplete and numerically inadmissible optimizer state, while `AdamW.TryImportPortableState` itself accepts it. This is confirmed by a saved native observation and by the present source. The correction must keep the lawful fresh and sparse optimizer state.

The other main remainders already had owners: the provenance of a CAS conflict, the late cancellation of Evaluate, the binding of DPO to the real mutable recipient, lineage with identical content and different lawful IDs, null/empty Output before the fingerprint, the link of P127/P131 to the actual payload/output. They were re-checked against the current files; no new parallel queue was created. The corrected BOM/hash, late-cancel training and the existing cache/framing mechanisms are not declared absent.

On the saved scientific results: P03 really worsened B from 2/4 to 1/4; P04/P06/P08/P09/P10 did not get new correct answers on their panel, although separate probabilities and numerical properties improved. For P127 and P131 the positive results are kept and independently recomputed. An error of the checker does not equal the falsity of all results recorded by it.

The navigational reconciliation of the registry distinguishes **114 basic Q/R works and 7 late addresses 115–121, 121 unique work IDs in total**. All 121 rows are kept. This is a full count of addresses, not a repeated audit of the execution of all 121 implementations.

**Queues:** 131/131 original results are recorded. In the separate sequential check of saved experiments Q001–Q011 are accepted, 11/131; 120 remain, and Q012 is not yet assigned. The product order according to the [registry](01-registry.md#executor-next) remains Q01→Q02→Q03→Q06; Q04 is suspended, Q05 depends on it. Q02 here is PAIR migration, not optimizer continuation.

## 2. What was checked personally and where the limit lies

| Kind of check | Done in this audit | What it does not prove |
|---|---|---|
| Currency of the sources | GitHub branches/trees and exact blob bytes; [183 transfer sources](../../../../experiments-v2/_audits/postq011-2026-11-04/transfer-source-manifest.json), the original cards and the saved materials of Q002–Q011 | Not a full line-by-line reading of all files of the repository |
| Product chains | Caller→guard/importer→mutable state/publication; addressed tests and the absence of the needed controls | Not a fresh C# PASS and not a new check of all 114 implementations |
| Numerical data | This audit's own [reproducible recount](../../../../experiments-v2/_audits/postq011-2026-11-04/codex-audit-saved.py), [output](../../../../experiments-v2/_audits/postq011-2026-11-04/codex-saved-checks.json): panels P03–P06, resources P08/P09, 21 504 Float32 pairs of P09, objective chain P10 | Not a new Forward/Generate/Train; not a restoration of absent logits or moments |
| Saved checkers | Q008 honest→exit0, corruption of the scored position→exit2; Q011 honest→0, corruption of the derivative→2, an additional scope probe below | Not an execution of native C#/PowerShell finalizers |
| P127/P131 | Independent [JSON recount](../../../../experiments-v2/_audits/postq011-2026-11-04/transfer-saved-recount.json), repeated by the main auditor with the same open [script](../../../../experiments-v2/_audits/postq011-2026-11-04/transfer-saved-recount.py) | Not a new run of native Flow or of the ordinary product consumer |
| Binary inventory | All 3502 paths of the former fixed inventory were updated through 137 root tree IDs and 7 changed trees | Git identity does not equal materialized LFS bytes or native Load |

`dotnet`, `pwsh`, `powershell`, `mono`, `csc`, `mcs` were not found in the checked PATH/standard places. Therefore **fresh native build/test/CLI/Load is UNRUN**; new model calls and training updates: 0. The historical native receipt of Q007 was read but not attributed to this session. The current GitHub `.bin` files are served as LFS pointers; there was no fresh fetch of backing payloads and no mass download. The receipts of the former LFS refetch are kept as evidence of their authors.

The saved completed package contains 5 Node subprocess checks. During preparation the package was repeated; an early call of Q011 with the wrong name `derivative-check.json` ended with ENOENT before the check, after which the real `derivative-comparison.json` was used. This is an error of preparation, not a negative scientific control. The zero native/model counts relate to all these readings.

The project skills of architecture, planning and review, code-examination, experiment-design, prompt-patch-authoring, improvement-measurement and human presentation were applied. The large AGENTS/CLAUDE/skills were read in the applicable sections; we do not claim a full re-reading of hundreds of kilobytes of each file. An independent researcher checked the product chains; the main auditor checked its evidence, the numerical results and the final documents. The [detailed analysis of the source](../../../../experiments-v2/_audits/postq011-2026-11-04/transfer-findings.md) contains methods, lines, SHA and counterexamples.

## 3. The main product gap: the checker's guard and the real import

### 3.1. What happened in Q007

In [native-result-002.json](../../../../experiments-v2/RP01-MICRO/P0601/results/codex-review-2026-11-04/native-result-002.json) nine required cases passed the **diagnostic** acceptance. For `optimizer-empty` and `optimizer-nan`, `NativeAccepted=true`, `FullStateAccepted=false` and a change of the optimizer digest are recorded at the same time. The external guard first protects a separate object; then a diagnostic call on another object deliberately shows that the product importer accepts these inputs. The overall `accepted=true` means that the diagnostic worked as expected.

The current [AdamW.cs](../../../../04.TrainingLoop/Optimizers/AdamW.cs), `TryImportPortableState`, checks the supplied keys/shapes/lengths, assembles a detached dictionary and replaces `_state`/`_step`. There is no check of NaN/Infinity or of a negative second moment. Empty Entries pass through an empty loop. The path `DpoTrainer.TryRestoreOptimizerState` really calls this importer; the project guard checks the supplied bindings, and the trusted proof binds the bytes, which by itself does not check the numerical admissibility of the original state. Here it is **not** claimed that an already issued proof is bypassed by substituting bytes.

The numerical defect and the completeness of the package are two duties. NaN/Infinity in m/v and v<0 are inadmissible for the AdamW formula. For Q007 Step401 the trusted contract expects four sets of moments, therefore an empty package is incomplete. But [AdamWOptimizerStateRecoveryTests](../../../../Tests/AdamWOptimizerStateRecoveryTests.cs) lawfully accepts an empty Step0 and a sparse state of one parameter with two bindings. A global ban on an empty state or a requirement of moments for each parameter of the model would break this contract.

**Repair:** intrinsic numerical validation before the swap; completeness against the external trusted expected initialized keyset of the concrete continuation. Check the refusal of the actual importer and of the actual DpoTrainer consumer with the old state unchanged. Success of the external reader guard alone is not enough. The owner is the existing Q04/FIX-MC and the state contracts02/101/P12; the pause of Q04 is kept. Detailed matrix: 159§2.

### 3.2. What useful results are already proven

Q007 restored two original checkpoints and natively loaded the A/B states in the historical reader: 16 weight arrays, 4 pairs of moments, Step401 and RNG were reconciled with an independent parse. In total 19 counted reading attempts including the first failed launch, with a limit of 20. This reader made no new training updates. Ordinary answers after fresh load were not measured. The historical experiment made two real updates400→401; both arms changed 896 LoRA coordinates and kept 12 frozen arrays. The identical answer 2/4 and the identical final states are consistent with the fact that `VectorSignal` counts the number of occupied slots, not their sign/meaning.

## 4. State of the old product corrections at the present source

| Remainder / current owner | Confirmed cause and the check that is still missing |
|---|---|
| Q01 /135-R01-CONCURRENCY | `TranslationMachine.TryPublishVersion` loses the `observed` of one CAS, and the diagnostic re-reads a late CurrentVersion. With B → loss of A → publication of C, the record of A may name C the winner instead of B. A deterministic three-writer order and the return of the observed snapshot are needed |
| The same Q01, Evaluate | After `BeforeMeasuredAccuracyPublishBarrier` there is no final cancellation check before the CAS. A cancellation in the barrier, when there is no other writer, may publish accuracy/version. The late cancellation of **Train is already protected**; keep it |
| Q01, ordinary-store/new process | The store and the durable candidate are already written; their ordinary composition wiring and the restoration of precisely the losing staged candidate in a new process are required. Do not reopen the BOM/hash correction from `b4af9eef70f` and the published 36/36 with R17 |
| R128-02 /T121-OWNER/BINDING/SHARING | The content hash of the checkpoint + binding names do not distinguish two mutable recipients with identical bytes. Separate capability ledgers, an ownerless real issuer and an admitted constructor without a recipient leave a bypass of the agreed binding. Check the real objects/issuer and reissue, not artificially different strings |
| R128-03 /P112 | Choosing the first SourceRowId by content rejects the second lawful ID of one family; the Dev/Test policy flags are merged. Lawful duplicate positives in both orders, the exact `FORBIDDEN_CONTENT_OVERLAP` and an independent Dev/Test content/family matrix are needed |
| R28/R117-04 /P115 | `DescribeOutput(null)` and `DescribeOutput("")` merge before the correct framed hash; the ordinary producer accepts this Output. The helper test with an inadmissible null Text does not cover this path. Cache/framing already exist |
| Q127/105§5 and R154-D | In the experiment `KnnLogicalUnit<string,OrderedRoute>` with input-only positional encoding is trained; the ordinary consumer uses another type. Label-only checks do not bind the route to the ordered payload. First the saved checker/authority, then the assigned decision about the real consumer |
| R131-04/R154-C | The P131 checker does not read native-flow, and a consistent substitution of actual+length in raw can pass. The historical producer DLL is wrongly compared with the new verifier DLL; the old requiredGates list is also tied to the current one. Before the new binding a separate producer archive/schema is needed; the child must get the absolute `/evidence` root |

This is an addressed confirmation of the open remainders, not a new division of all 114 works into «ready/not ready». The [matrix 159](codex-159-postq011-addressed-repair-plan-2026-11-04.md#existing-owners) keeps the former owners and the assigned acceptance conditions.

## 5. Check of the experiments Q002–Q011: accuracy, execution and price

The sources of the table are the published reports at the exact links; where a new independent recount was performed, it is stated. A historical update does not become a new expense of this audit; the common start preparation and the repeated/recovery stages are counted separately.

| QA / experiment | What is confirmed and what is corrected in the interpretation | Limit of transfer |
|---|---|---|
| Q002 /P01 | [22 files restored](../../../../experiments-v2/RP01-MICRO/P0101/results/binary-repair-2026-11-03/repair-report.md). The early 800SFT and recovery800SFT+8DPO are different paid stages; other attempts are not fully reconciled. A/B2/4→2/4, new correct/lost answers 0 | Repair must not be counted as training; native Load not confirmed, NOT_GRANTED |
| Q003 /P02 | [27 files restored](../../../../experiments-v2/RP01-MICRO/P0201/results/binary-repair-2026-11-03/codex-repair-report.md). The original 4SFT+8DPO and recovery4SFT+8DPO give 24 known updates; the late identity readback0. A/B2/4→2/4, TRAIN1/2 and EXAM1/2 | Reference kept; the fitness of the full continuation and native Load separately |
| Q004 /P03 | [Accuracy correction](../../../../experiments-v2/RP01-MICRO/P0301/results/codex-review-2026-11-03/codex-report.md), independently confirmed: A2/4→2/4; B2/4→1/4, E2 lost, gains0. T1 NLL1.347864→1.117266, but T2/E2 worse. The only presented lesson is T1; the loss over 21 next-token positions is not a response-only loss | There are no full final weights/moments/RNG/logits/token IDs in the published bundle. They cannot be restored from scalar/hash or U+FFFD; a repeat of Train is not a repair |
| Q005 /P04 | [Eight checkpoints](../../../../experiments-v2/RP01-MICRO/P0401/results/codex-review-2026-11-04/codex-report.md), 8DPO updates. A/B2/4→2/4, 0 gains/losses. 5 deteriorations of gold NLL independently confirmed. Different rejected sides of the arms make chosen>rejected an incomparable indicator of overall accuracy | The winner is not established; the last pre-update margin is not final. Native Load and the full final optimizer/RNG/logits not confirmed |
| Q006 /P05 | [30 restorations P0501/P05Q01](../../../../experiments-v2/RP01-MICRO/P0501/results/codex-review-2026-11-04/codex-report.md). Historical 8DPO+400SFT, donor400 separately. P0501 TRAIN0/4, EXAM0/2, full retention0/2 before/after. P05Q01 strict/semantic0/6 on all 21 panels, UNQUALIFIED; A/B/EXAM were not launched | Sum/mean already use the response mask. The length contrast by itself does not prove a DPO defect. Native Load UNRUN, HOLD |
| Q007 /P06 | [Historical native reader and state](../../../../experiments-v2/RP01-MICRO/P0601/results/codex-review-2026-11-04/codex-report.md); see §3.2. A/B2/4→2/4, T2/E1/E2 NLL worse; the source of the weight movement is established narrowly | The Guard/importer gap is open, post-load ordinary answers UNRUN; HOLD |
| Q008 /P07 | [One historical BPE Train](../../../../experiments-v2/RP01-MICRO/P0701/results/codex-review-2026-11-04/codex-report.md) on `ab ab ab ab`, vocab257, merge(97,98)→256. For (a,b): joint[256] has 0 pure-response targets, segmented[97,98] has 1; the controls (a,c)/(x,y) are kept. The new saved checker0/2 is confirmed | This is a trained tokenizer and a boundary effect, not an acquired answer skill, not RU/HE coverage. The Validate protection already existed; native82/83 UNRUN |
| Q009 /P08 | [4SFT and sampler](../../../../experiments-v2/RP01-MICRO/P0801/results/codex-review-2026-11-04/codex-report.md). Answers 2/4→2/4; gold NLL better 4/4, but the E1 gold-minus-opposite margin is worse. On T1 support2→1, P(gold)0.86879754→1 with the same answer | Narrowing of support does not mean a new correct answer; the sampler is more expensive on all 4 rows, see §6. NativeR30 UNRUN, HOLD |
| Q010 /P09 | [4SFT and forward parity](../../../../experiments-v2/RP01-MICRO/P0901/results/codex-review-2026-11-04/codex-report.md). Independently recomputed 4×21×256=21 504 Float32 pairs, 84 argmax, differences 0. Answers 2/4→2/4; gold NLL better 4/4, E1 margin worse | This is full forward against **empty-cache prefill**, not incremental decode. An acceleration and a constant price of the native call are not established; the present native tests UNRUN |
| Q011 /P10 | [One DPO update0→1](../../../../experiments-v2/RP01-MICRO/P1001/results/codex-review-2026-11-04/codex-report.md), fresh AdamW, donor400 separately. 6 comparisons of the derivative from 12 loss evaluations; max abs error0.000026932268, margin to the abs tolerance3.713018. Answers 2/4→2/4, NLL T1/E1 better, T2/E2 worse | Second moment is a consistency check, not an independent derivative. Two coordinates×3epsilon do not prove the whole backward; current native gradient tests UNRUN, HOLD |

In P03–P06 the repeated recount used the real full saved answer and gold derived independently from the arithmetic of the prompt; the ready `Correct` values were reconciled, not taken on trust. For P05 both answers assigned in advance are admissible, but a row with a correct first character and a wrong tail did not become correct.

### 5.1. What positive results are kept for P127/P131

Both attempts of P127: TRAIN9/10→10/10, EXAM5/6→6/6. `p2` is a new correct TRAIN row, `h2` a new correct EXAM row. In the 68 saved rows of each attempt, route and ordered payload are consistent. This is a confirmation of the given sample. It does not execute the present finalizer and does not prove integration into another ordinary consumer.

P131: 128 raw rows, 128 unique keys, 128/128 matches with the saved native output by actual/verdict/flow/metrics/warnings/adapter/confidence/state version. N0/4→4/4 and 4/4 after reader; P8/8 kept. H0/4, X0/4 remain limits of the general transfer. A consistent substitution of raw must still be rejected by the new checker on the basis of the primary native output, while the honest historical positive is kept.

## 6. Cost: which numbers must not be turned into an acceleration

For Q009 the medians of the saved block medians from the [sampler receipt](../../../../experiments-v2/RP01-MICRO/P0801/results/attempt-0001/sampler-resource-0001/receipt.json) were recomputed again:

| Row | Sampler A→B, ns | B/A by these medians | Allocations A→B, bytes |
|---|---:|---:|---:|
| T1 |94 250→251 850|2,672|10 120→25 936|
| T2 |19 600→38 200|1,949|10 120→25 872|
| E1 |22 150→47 850|2,160|10 120→25 872|
| E2 |20 600→44 300|2,150|10 120→25 872|

This is a **ratio of medians**, not a percentage of the mean paired delta from the old receipt: the formulas must not be mixed. A warm-up inside the series was also observed, therefore the result relates to this measurement procedure. The price of the whole Generate is not measured here. An improvement of the support selection rule may be useful at an accepted price, but the word «acceleration» is not supported by these numbers.

For Q010 the wide windows 100.1104→35.3144 ms look faster, while the medians of the four actual calls are 7.0148→7.2893 ms. In A there is an outlier of 65.4134 ms on T2. This is one recorded run without an assessment of stability; neither an acceleration nor a stable regression of 3.91% is established. The difference allocation91 712 bytes includes unequal wrapping. Division by 4 gives 22 928, but not a measured constant cost of the native call. The [already published correction r28](../../../../experiments-v2/RP01-MICRO/P0901/results/attempt-0001/report-corrections/r28/resource-boundary.json) is kept; assert22 928 must not be added.

## 7. Additional limits of the checker and runner

### 7.1. Q011: the numerical projection and the whole objective chain

The present saved checker is honestly named `VALID_SAVED_PROJECTION`. It recomputes the finite difference from `loss_plus/loss_minus`, binds moments and 6 comparisons and checks the panel. But the saved `chosen_log_probability`, `rejected_log_probability`, `margin`, `loss`, `objective_derivative` on the FD branch are checked only for finiteness; none of the transitions between them is recomputed.

On a separate copy only the first `chosen_log_probability` was changed by +0.1. The original checker still returned 0. The independent projection `logP→reference-adjusted float margin→softplus loss/derivative` found 1 inconsistent row out of 12. On the honest original all 12 chains are consistent at abs tolerance1e−6. The [executable evidence](../../../../experiments-v2/_audits/postq011-2026-11-04/codex-saved-checks.json), `saved_checkers`, keeps both outcomes.

This is a **limitation of the scope of the check**, not proof of a wrongly recorded gradient. The objective and point-in-time links must be added to the future full acceptance of P10/P11/P86/P87; do not rename the present limited checker into a full verifier. The derivative from the second moment remains a consistency check. The historical symmetry is the half-sum ±margin; for the worst pair its modulus is 0.000361317, not the doubled value.

### 7.2. A printed deadline does not stop the process

In the current `P0701/Run-Experiment.ps1:92–130` and `P1001/Run-Experiment.ps1:99–137` the build/exe calls are synchronous, the Stopwatch is read after completion, and the limits 600/1200 are only added to the log. These two wrappers have no mechanism for terminating the process tree on a deadline. This is a check of the source; a hang or a violation of the historical actual time was not observed. The old successful results are kept.

For a future assigned runner repair, a bounded child, termination/reap, a nonzero terminal and saved partial logs are mandatory; a negative timeout is checked with an artificial child without a model. `runtime_deadline_seconds` in JSON does not replace this execution. The owner is the existing 03-test-and-execution-contract and the corresponding runner, without a new PRIMARY; see 159§5.

## 8. Preservation after Q011

The fixed universe3502 from 154 was updated against the current Git trees: 130 of 137 directory roots did not change; in the 7 changed trees all paths belonging to the inventory were checked. [Projection and authority](../../../../experiments-v2/_audits/postq011-2026-11-04/codex-current-tree-projection.json), [recount and 43 deltas](../../../../experiments-v2/_audits/postq011-2026-11-04/codex-saved-checks.json).

| Git identity category | After Q003 | After Q011 |
|---|---:|---:|
| Equal to original |49|92|
| A changed previously existing path keeps identity187 |3401|3358|
| Other identity |19|19|
| Added paths of the original delta |33|33|
| Total |3502|3502|

New 43 equalities to original: P0401—8,P0501—8,P05Q01—22,P0601—2,P0801—1,P0901—1,P1001—1. They include the already published repairs of the authors of Q005–Q011; this session did not restore binaries. For the 19 other identities the former audit proved pointers to conflict text; a new mass payload read is not claimed. For the two shared S1 P11/P12 the roots and the known divergences did not change: the exact readback/repair from 157 applies, owners 29-D3 and 29-W1/R42. This does not cancel the soundness of the previously accepted algorithms.

## 9. How to hand over a task now

In the order, state one existing owner and the current status, then the concrete source/attempt, the actual consumer, the kept positive case, its own negative control and the expected external outcome. [Contract 51](../experimets/codex-51-postq011-evidence-boundaries-2026-11-04.md) defines the short format. [159](codex-159-postq011-addressed-repair-plan-2026-11-04.md) assigns the exact changes and checkable signs; [160](codex-160-postq011-card-coverage-2026-11-04.md) shows which cards are strengthened and why.

This package corrects the documentation, the addressed tasks and the checkable evidence. Production, the existing tests/runners, data, gold, old raw and binary files are not changed. Therefore the open code defects remain open until their assigned execution. The publication of the documents is not a scientific victory or native acceptance.
