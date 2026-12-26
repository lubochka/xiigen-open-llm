# 159. Addressed plan after Q011: correcting the causes and the acceptance

Ground: [audit 158](codex-158-postq011-transfer-and-experiment-audit-2026-11-04.md), core `45bd4e371f511e29c053f8117d61f43365abb460`, planning `9cd53517311be504a89f0e04cdcea0afb011bf8c`. Date 4 November 2026. The plan strengthens existing work items; the IDs below denote sections of this delta, not a new queue. Production and native tests are neither corrected nor accepted by this documentary package.

## 1. Order and checkable completion

On the source slice of this audit, Q01/135-R01-CONCURRENCY was first. **After the acceptance of Q01 in `85aa3c847b6`, the current order is Q02(PAIR)→Q03(execution)→Q06(SEP)** according to the [registry](01-registry.md#executor-next). The clarification of the orders and of the neighbouring cards is in [161](codex-161-postq011-executor-context-repair-2026-11-04.md). Q04/FIX-MC remains suspended because of the established resource regression; Q05 waits for it. The new proof of Q007 does not lift the pause of the general SFT continuation. A separate repair of the promised numerical refusal is allowed only in the assigned narrow area of the existing owner, without silently including the whole MC chain. A direct assignment by the user has priority.

Every implemented edit must have: the exact source and the changed consumer, an honest positive example, a distinguishing negative example through the real guard/finalizer, proof that the old state is preserved after a refusal, a fresh build and the execution result that corresponds to it. The word PASS from a third-party reader, the existence of a test method or a published pointer do not replace these parts. Native acceptance is assigned in the implementation; the absence of a runtime in this audit is recorded as UNRUN.

## 2. Q007: safe import and the completeness of a specific continuation

**Owners:** the existing contracts [02](02-learning-state-and-fixtures.md), [101](101-persistent-state-bundle-contract-2026-10-30.md), [P12](../experimets/cards/P12-optimizer-boundaries.md), and Q04/FIX-MC in its allowed assigned area. The source proof is [native-result-002](../../../../experiments-v2/RP01-MICRO/P0601/results/codex-review-2026-11-04/native-result-002.json), the current `AdamW.TryImportPortableState`, `DpoTrainer.TryRestoreOptimizerState` and `TryRestoreContinuationState`.

### 2.1. What to change and why

1. In `04.TrainingLoop/Optimizers/AdamW.cs`, inside `TryImportPortableState`, keep the format/key/shape/duplicate checks that already work. For every copy of m/v prepared for writing, check `float.IsFinite`; for v, additionally `v >= 0`. Check exactly the detached values that will go into the restored dictionary; then the single swap `_state/_step`. Do not allow a partial write of early entries when a later refusal happens. A helper method is allowed locally; a new general optimizer framework is not needed.
2. A numeric rejection returns the refusal established for this function before the swap. If an upper consumer needs a detailed reason, keep the compatibility of the existing bool API and its callers; do not turn wrong bytes into a fresh state or a successful fallback. A syntactically correct trusted file must also pass numerical validity.
3. Check completeness at the continuation consumer against the **external trusted contract**: optimizer family/version, the expected step, the exact set of parameter keys/shapes that are already initialized, and the membership of recipient/bundle. Do not derive the expected keyset from the presented Entries itself. Do not replace it with all bindings of the model: the export lawfully leaves out moments that are not accumulated yet.
4. In `11.DPO/DpoTrainer.cs`, go through the real branches `TryRestoreOptimizerState`/`TryRestoreContinuationState`; the project `RequireAllowedState` is responsible for the allowed bindings, and the new contract check for the required composition of the specific bundle. Do not delete the existing byte proof and do not declare it a bypass: it solves a different task. Perform the RNG restore and the cache invalidation only in a consistent successful transaction; on a refusal keep the former weights/moments/step/RNG/cache/version.

The proposed order; its branches are not implemented yet by this edit:

```mermaid
flowchart TD
  A["Parsed detached state"] --> B["Keys, shapes, finite m/v, v >= 0"]
  B -->|"correct"| C["Trusted contract of the specific continuation"]
  B -->|"refusal"| R["Old state preserved"]
  C -->|"complete composition"| D["Atomic application"]
  C -->|"refusal"| R
  D --> E["Successful readback and cache state"]
```

For the general primitive import, check C applies only when the caller really requires a specific continuation. The intrinsic numerical check B is mandatory regardless of the caller.

### 2.2. An acceptance matrix that distinguishes the old and the corrected code

Extend the existing `Tests/AdamWOptimizerStateRecoveryTests.cs` and add addressed cases of the actual DpoTrainer restore to a suitable existing test project. The names below are **proposed new cases**; discovery of their presence has not been performed yet.

| Case | Expected result | What to measure before/after |
|---|---|---|
| Original Q007 A/B, Step401, 4 entries | The primitive accepts; the trusted Q007 consumer accepts | Exact keys/shapes/values/step; the correct RNG from the Q007 bundle itself |
| Fresh Step0, Entries=[] | The general importer accepts; the existing positive is kept | Step0 and an empty accumulated state |
| A lawful sparse state with one trained parameter and two bindings | Accepted with the corresponding trusted expected set | The exact existing state, no invented moments |
| NaN,+Infinity,−Infinity in m and separately in v | The primitive rejects each of the 6 substitutions | The complete former optimizer state and step are unchanged |
| One v<0 | The primitive rejects | No earlier write of the package is applied |
| Of the four mandatory Q007 entries, one is removed / all are removed at Step401 | The Q007 continuation consumer rejects both copies | The old live bundle is unchanged; the supplied keyset does not become the authority |
| A late bad entry after several good ones | Refusal of the whole import | Byte-by-byte/element-by-element comparison of all former moments and of the counter |
| Foreign key/shape/recipient or a different step | The existing exact refusals of the corresponding layer are kept | Do not replace the expected reason with any exception |
| A correct repeated import of the same allowed bundle | Accepted under the current contract | No hidden extra optimizer update or change of the RNG |

These admission/readback controls need no new training. Take the existing original saved states or deterministic portable DTOs; do not run a training fixture for the sake of "preparing" the reader. The check of the further training trajectory is a separate, already assigned regression with its own budget. The complete required set, actualFQN, framework data rows and consumer branches are recorded before the run, not derived from a successful percentage.

**Acceptance receipt:** separately `native_import_accepted`, `continuation_contract_accepted`, `external_reader_guard_accepted`, `before_state`, `after_state`, the refusal stage, the actual caller and the sources of the expectations. For the Q007 substitutions, a refusal by the corresponding product is expected after the correction; the former diagnostic expectation `native==true` must not be carried over into a regression test. Do not rewrite the historical native-result-002.

## 3. Saved science: close the missing links without new updates

### 3.1. P10/P11/P86/P87 — one objective and one state point

**Owner:** the existing R29-D1 and the derivative/weighted-objective owners in [88](88-gradient-warmup-transfer-repair-plan-2026-10-28.md), P10/P11/P86/P87. The executable scope-probe158 showed a limitation of the Q011 saved checker, not a wrong historical gradient.

In the assigned saved verifier, link: exact pair/mask/tokenizer/reference → policy chosen/rejected logP → beta-adjusted margin → ExactObjective loss/derivative → FD numerator at the same S0±epsilon. The computations must take the producer float32 operations into account. When the immutable historical payload does not match, the verifier reports a refusal; it does not correct the source fields to fit its own expectations. Version/checker identity is kept separate from the producer identity.

The already reproducible part of Q011 is the saved chain logP/reference/beta→margin→loss/derivative and the FD from these losses. The broader per-evaluation provenance pair/mask/tokenizer/S0±epsilon requires really saved independent bytes and a recipe. The FD rows have coordinate/epsilon/sign/base_value but no complete state/mask receipt of each call. If the grounds for a separate gate are absent, record NOT_RECORDED/NOT_PROVEN; do not manufacture a primary trace with a new Forward/Train. Apply the following controls only in the reachable area with such grounds or in an explicitly separate complete synthetic fixture.

Distinguishing copies: change only the chosen logP, only the reference score, only beta, only the response mask/normalization, or one point S0 to post-update; each control must reach the corresponding gate and give a nonzero external result. The honest original12 evaluations→6 comparisons pass. The current derivative sign mutant continues to be rejected. For the synthetic complete scheme, provide an honest numerical failure of the hypothesis: procedure VALID, scientific FAIL, without requiring a pretended historical origin.

To recover the derivative from AdamW, record the conditions: fresh moments,Step0→1,beta1/beta2,vector scalar,weight decay and the place where clipping is applied. If the moments are restored or already accumulated, the fresh first-step formula must not be applied. In Q011, scalar1.0833334 is removed from the applied derivative; the second moment checks the consistency of the magnitude but is not an independent finite-difference proof. In P86, the weighted objective includes the same fractional mask in the loss and in backward; in P87, the early mixed-objective refusal and the late rollback are different cases.

First perform the saved-only repair. The current native derivative tests and the model backward run only in the assigned implementation; do not repeat the positive learning/reachability results of P11 for the sake of a new report. The damaged shared S1 is corrected by 29-D3 according to 157, without Train.

### 3.2. P03/P04/P05/P101 — accuracy, probability and the paid stage

In the report/checker, bind every row to `attempt/arm/phase/RowId/actual/gold/metric definition`. An independent strict/semantic rubric evaluates the whole answer, not a ready Correct or the first character. Keep the acquired, lost and retained answers separately.

| Subject control | Why it is needed | Expected reaction |
|---|---|---|
| P03: replace lostE2 with retained in the summary with the same actual | The probability gain of T1 hid the drop 2/4→1/4 | The summary binding refuses; an honest deterioration passes as a scientific result |
| P03: pass off the 21-target pre-update loss as the response-only after NLL | One figure belongs to another stage and denominator | A mismatch of metric kind/phase is a refusal; both honest values are kept separately |
| P04: compare A/B chosen>rejected with different rejected as a common accuracy | The definition of a win changes between the arms | Do not declare a winner; the common panel uses the same gold/decoder |
| P04: replace the final margin with the last step-margin | The last update is not yet applied in the step log | Refuse on the phase binding; do not repeat DPO to fill in what was not saved |
| P05: replace the response-mask sum with a mean without a target count | The length/mask change the objective | Recompute from the real target positions; catch a single off-by-one/denominator mutation |
| P05Q01: call 400SFT a qualification with 21 panels at 0/6 | The number of updates does not prove a skill | Keep UNQUALIFIED and do not pass off the unexecuted A/B/EXAM as a 0-score run |

Do not manufacture the complete final state from counts/hashes. The archive must be genuine; otherwise the specific fields are NOT_RECORDED and the reuse is NOT_PROVEN. Account separately for the donor preparation, the initial attempt, recovery, qualification, diagnostic/rejected attempts, build, Load and inference. An expense already paid does not disappear after a nice final receipt.

## 4. P07/P08/P09/P100: boundary, behaviour and resources

**Current owners:** BPE [82/83](83-learned-bpe-boundary-transfer-addendum.md), sampling/cache [85](85-reporting-sampling-cache-repair-plan-2026-10-27.md), and their own cards. Q009 names R30-test in its report; this is the name of its native regression, **not** row R30/R31-OO of the registry. Keep the accepted strict-CDF, cache and P09-CONSUMER/R46 parts; the fresh UNRUN of this audit does not reopen them.

For P07, before any conclusion about the response loss, present the actual learned tokenizer identity and `InputIds/TargetIds/ResponseMask/scored positions`. The pair (a,b) after the merge gives 0 pure targets with joint and 1 with segmented; the control (a,c) and (x,y) is kept. A mutation of one scored position must be rejected by recomputation, as the saved checker already does. Do not rewrite the existing Validate. A new broad language acceptance does not follow from the ASCII control and requires its own assigned set; do not repeat the current PRIMARY.

For P08/P100, store the complete support/probabilities, the parameters topK/topP/temperature and the actual sampled token/seed separately from the greedy answer. A correct character outside the support is not acquired through renormalisation. Do not pass off a computed probability as a measured frequency. In the assigned consumer regression, the real Generate uses the same recorded model logits and parameters; a separate imitation of callbacks does not replace the ordinary route. The existing strict-CDF positive and the no-tie controls are kept.

For P09, distinguish three contracts: full vs empty-cache prefill, repeated/chunked reading and incremental next-token decode. The result 21 504/84 closes only the first. A new counterexample must touch the needed cache phase length/position, and the comparison includes all logits and the argmax; one changed non-leading logit must break the numeric parity. Do not replace the native trained 7/7/7 from the current test source and the accepted R46 with a new PRIMARY, and do not declare them not passed because the auditor has no runtime.

**Resource acceptance only with an assigned performance claim:** define the call/arm/process window; keep the warmup separately; alternate AB/BA and keep the same wrapper or measure its baseline; record separate CPU/wall/allocated/retained/peak indicators with their units and spread. The threshold and the number of repetitions are taken from the current card/noise policy before the run. Do not assign an arbitrary new sweep and do not subtract process peaks as an independent cost of the arms.

It is enough to recompute the data already saved: the Q009 ratios block medians1.949–2.672 belong to the sampler; Q010 7.0148→7.2893 ms are descriptive medians of 4 calls of one run. Do not record the value 22 928 bytes as a nativeForward invariant. The conclusion about speed remains NOT_ESTABLISHED, even if the numerical result is parityVALID.

## 5. Runner: a real deadline without a repeated scientific experiment

**Owner:** [03-test-and-execution-contract](03-test-and-execution-contract.md), and the corresponding `P0701/Run-Experiment.ps1` and `P1001/Run-Experiment.ps1`. This is an addressed implementation of the already declared limits of 600 s build/1200 s run, not a new scientific factor and not a permission to launch the old COMPLETED attempt.

Replace the unbounded synchronous waiting with a bounded process invocation with an explicit deadline, capture of stdout/stderr, termination of the tree of child processes and waiting for them to finish. Keep the exclusion claim/ownership, the former terminal and the absence of writes inside the original input. On a timeout, record FAILED/TIMED_OUT with the applied limit and the actual elapsed time, partial logs, the PID/exit/termination result; a success message from the child does not turn a timeout of the outer runner into 0. Do not release the claim before its own child tree has stopped. Do not destroy foreign processes or a foreign claim.

Checks on an artificial child that does **not** create a model: (1) normalexit0 before the deadline; (2) a child nonzero is returned to the outside; (3) the child exceeds a short test deadline and creates a grandchild: both are stopped, outer nonzero, logs kept; (4) a repeated refusal on an occupied claim does not start the child; (5) a saved COMPLETED result does not start PRIMARY. The time condition is a measured limit with an allowed technical error stated in advance for termination; the mere presence of the word `deadline` in the JSON is not enough.

The existing helper `Invoke-Bounded` from other runners may be used after checking its real kill/reap and exit semantics; the mere existence of the name does not prove these properties. Assign the final commands, the source test target and a small runtime budget before the technical run. For such a check there is no reason to pay for BPETrain or a DPO update.

<a id="existing-owners"></a>
## 6. Existing product remainders: the exact acceptance is kept

| Work item and files | What to finish | Positive / negative control | When to consider it closed |
|---|---|---|---|
| Q01, `TranslationMachine.cs`, `TranslationStateVersionLostUpdateTests`, `TranslationLostCandidateArtifactTests` | **Closed by the later addressed acceptance 29/29; keep it**, do not assign a repetition of observed CAS/late cancel/store | B wins,A loses,C publishes: receipt A names B. Cancel in the Evaluate barrier keeps state/version/accuracy. The ordinary Tatoeba and the separate process are confirmed | [The saved report of Q01](../../../../qa-results/q01-concurrency-2026-11-04-20261104091631764/codex-report.md); this is not a full suite, not a CLI run and not a new measurement of training |
| R128-02, `DpoTrainer`, `DpoMutationAdmissionCapability`, owner ledger, real issuer in 14.ContinuousLearning | Trusted owner→real mutable recipient with a consistent lifetime/ledger, a check of the constructor branches | Two objects from the same checkpoint, a reissued capability, an ownerless issuer/null recipient; lawful same-owner repeats/sharing/legacy under its own contract | Refusal before mutation on the real caller; independent string helper tests are not enough |
| R128-03, `CapabilityMaterialLineageGuard` | Choose the claimedID among independently matched trusted content/family rows; separate Dev/Test flags | Two lawfulTrainID of the same content in both orders; foreignID/content,ambiguousfamily, an exact forbiddenoverlap | The semantic typed refusal is kept; the fixture is not weakened to "any exception" |
| R28/R117-04, `CorpusStatisticsSnapshot.DescribeOutput`, `LlmIngredientLogicalUnits` | Keep null/emptyOutput before the hash in Train and in reuse | A lawful producer, identical Id/Text,null/emptyOutput; own/foreign snapshot; the former approved→cancelled | The actual corpus identities differ; the assigned 153 fixture2Train/2reuse/4Execute and the other guards passed, PRIMARY not repeated |
| P117 /R117-06 | Connect the checker to the actual KNN export and the ordinary restored reader | A saved expected journal can match while the actual export is corrupted; such a copy must refuse. An honest partial 3/5 remains a valid scientific observation | Actual serialized memory→restore→answer are linked; helper existence does not close the chain |
| P127 /R154-D, `Program.cs` and the actual checker | External manifest from 155; route↔ordered steps↔edges↔trace; exact chosen-attempt sets; finalizer/outerexit | Honest68read/12graph keys, a negative with changed label/steps+local hashes; a separate honest synthetic scientific FAIL | Native0→nonzero→0 on the complete honest archive; the missing historical native-flow remains NOT_RECORDED |
| P131 /R154-C, `SavedEvidence`, `Provenance`, `Scoring`, `Run-Experiment.ps1` | Separate producer/verifieridentity/schema, then nativebinding128keys, absolute childargs | Honesthistorical; changedactual+length;missing/duplicate/extra key; a wrong parentroot;relativeinvoke | The complete producerarchive passes the new build; the native output determines the refusal; the real outerexit/status/report are consistent |

All budget/command details of the previously assigned 146/150/153/155/157 are kept. The 152/49 test filter must not be extended automatically, and the whole acceptance must not be declared on the basis of one non-empty TRX. The required FQN must include the known three former failure groups; the two outdated tail expected values and the unreachable floor fixture are repaired according to 150/46, not deleted for the sake of a green report.

### 6.1. Producer and verifier: do not re-sign history

P127 receives the trusted historical manifest from the external commit `f3b64f87159193c2897092d6e571b2b65e3b75c4`, as 155 already defines; suppliedmanifest is not an authority. For P131, the genuine producer archive must really exist; a missing DLL/source mapping means NOT_PROVEN. The checker's new DLL has its own identity and checks-version, and the archived requiredGates are interpreted according to the producer schema. The honest old package must first pass provenance/layout, otherwise the negative mutation does not reach the gate under check.

For P131, the input is: `experiments-v2/RP01-MICRO/P13101/results/attempt-0001/continuation-0001/evidence`. Resolve both InputRoot/VerificationOutputRoot to absolute values and pass exactly those to the child; the output is separate from the input and from the producer archive. Do not create stubs in a wrongly passed parent. Every honest/mutant/honest output root is new. None of these saved repairs runs Train/Flow to manufacture the historical output that was missing.

## 7. Artifacts: addressed reuse after 92 restored identities

Use the [updated projection158](../../../../experiments-v2/_audits/postq011-2026-11-04/codex-current-tree-projection.json) together with the original inventory154. 92 paths are already equal to the original; do not restore them again on the basis of the old top texts of the cards. 3358 is the former Gitidentity, not a proven status of each materialized payload.

Before a specific reuse: exactpath→originalpointer/OID/size→actualpayload→format/fullbundle→nativeLoad→ordinaryreadout, with separate statuses for each level. When the original bytes are absent, stop only the dependent reuse with an exact reason; do not declare a general ban on independent work items. 19 conflict identities and the shared P11/P12 require their own originals; one must not "mend the CR" by guessing. The rules [155§2](codex-155-postq003-addressed-repair-plan-2026-11-03.md) and [157](codex-157-postq003-executor-context-repair-2026-11-04.md) apply, including a separate reader without training fixtures.

## 8. Commands and the limit of what has been done now

To reproduce the **saved analysis**, from the core root with Python/Node, with a separate output folder:

```bash
python experiments-v2/_audits/postq011-2026-11-04/codex-audit-saved.py --output /absolute/separate/postq011/saved-checks.json
python experiments-v2/_audits/postq011-2026-11-04/transfer-saved-recount.py --output /absolute/separate/postq011/transfer-recount.json
```

This is a kind of reading that has already been performed; it does not call C# libraries/model. The first package includes 5 Node checks, independent arithmetic/Float32/objective/resource recomputations and the Git inventory. The second descriptively recounts the saved P127/P131 outputs: its exit0 means that the counting has finished, not an automatic verdict on integrity. Check the fields raw_count, unique_keys, native_matching, binding_mismatches and panel; in the published result 128/128 links matched, and mismatches is empty. In a separate clone, the listed JSON and the pinned projection must be available; LFS materialization is not checked by these commands.

For a future **assigned native repair**: first build the actual test project/isolated checker in Release; check the build exit and the source/DLL inputs; perform discovery; reconcile the exact required FQN/data rows; then run one agreed filter with a new results-directory and an explicit TRX. Take the commands from the existing 146/150/153/157 for the chosen owner after the new cases are created. If the build failed, do not run a stale DLL as a new one; if a fixture is wrong, correct it according to an independent contract; if the runtime is unavailable, state UNRUN without a fictitious PASS.

The executor's final report first answers the human: what was corrected, what is now checked, how this protects the next transfer and what remains with which owner. Then exactcommit,commands/exits/FQN/rows, the positive and the negative result,all paid stages and the limitations. Do not raise the transfer status before there is proof. The documentary publication of this plan does not start any of the described implementations.
