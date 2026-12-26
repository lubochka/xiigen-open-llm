# Check of the executor's entry point and of the transfers after P117 — 3 November 2026

Executor: `/root/post117_card_review`. The parent's order: independently read the transfer cards, contract 120 and documents 138–140; propose addressed Markdown corrections. The phase is `READ_ONLY_RESEARCH` plus this report. Product code, original results and tests were not changed; experiments, builds, training and tests were not run. The proposals below were passed to the parent for entering into the current cards. This file by itself does not mean that the cards are corrected.

Local HEAD that was read: `9a8042c06bc86bac04dca66207cc36f59d65008f`. The publication of this SHA and the correspondence to the remote were not checked. The historical scientific slice of audit 138 is `879a07bcd4dd747b3672f9ab32492bd23d14b5ea`; it must not be silently replaced with the current HEAD.

## The main result

Contract 120 already has the main stack of 12 files, the additional roles, the preservation of an independent gold, the classification of failing checks and the limit of the scientific budget. Plan 139 already describes the actual export, a late CAS conflict, a reliable receipt and the general accounting of expenses. There is no need to repeat these requirements as if they did not exist. The remainder is to carry them through to the current copyable task and to a concrete final decision, to take into account the changes of the source after the old audit and to remove the unconfirmed claims about checks performed.

## Targeted changes

### 1. P115: the finalizer is already written, but its refusal is not yet linked to the exit of the program

On the current source, `experiments-v2/RP01-MICRO/P11501/src/MandatoryControlFinalizer.cs:105–180` really computes the mandatory controls. `Program.cs:655–687` creates the assignment and calls it; lines 707, 816–817 keep the computed validity. The historical description «validity is always a constant» no longer describes this part of the current code.

The remainder is visible in `Program.cs:156–168`: after `Run(started, watch)`, `exit_code=0` and `status=COMPLETED` are written and 0 is returned. `Run` ends at line 828 without returning a verdict; `MeasurementValid=false` in 688–689 only adds a warning. This is a static conclusion from the branching, not an executed demonstration.

**Enter into 139/R117-01/02, card P115 and 44:** keep the existing finalizer and check the whole chain `mandatory result → Run → Main → exit receipt → runner → general result`. For each mandatory control, failure/absence/unknown must forbid accepting the measurement; the working process may be completed, but this is not a successful scientific acceptance. A lawful negative hypothesis with a sound instrument remains a completed experiment and does not turn into a technical error. Assign a checkable policy of the general exit/acceptance, not only two JSON fields. Budget of the new clean control: model0/train0; do not repeat PRIMARY.

### 2. P115: a trusted list does not make the observed expectation independent

`MandatoryControlFinalizer.cs:72–75` accepts `ExperimentId`, `AttemptId` and only `RequiredCheckIds`. `ExpectedOutcome` is in `MandatoryControlObservation:52–65`; `Finalize` compares `match.Accepted` at 154. In the current Program, the expectations are hard-coded by the caller at 675–681. Therefore a current external substitution of expectations is not declared proven. But a future saved-only reader must not be built so that the expected value is read from the same untrusted receipt as the observation.

Separately: at 109–162, an empty/null assignment together with empty observations leaves all five lists of reasons empty and outputs `valid=true`. `PanelIdentity.Compare:206–253` compares the panels with each other, without a trusted composition; two null/empty arrays or identically truncated panels do not detect the absence of the assigned rows. This is not a claim that such an input was saved by a real experiment.

**Enter into 139/R117-01 and card P115:** the assignment stores the trusted expected outcome and the composition/number of rows independently of the result; a null/empty assignment does not allow a vacuous PASS if mandatory controls are assigned by the card. Each arm is reconciled with its own trusted panel ID-set, then the arms with each other. Add future pure cases: both panels lost the same row; both are empty; the expectation in the receipt is inverted; an honest full assignment. Do not extend the scientific panel.

### 3. The static tests in 139 must not be called executed

In the version that was read, `codex-139…md:108–122` lists ten sources of checks, then writes «Red … were» and «green both before and after», but it states explicitly: the build and the tests were not executed. The source `Tests/ExperimentFixes/P11501MandatoryControlFinalizerTests.cs` confirms the presence of ten `[Fact]` methods; the source does not confirm a run result.

**Replacement:** «According to a reading of the former logic, cases missing/unknown/truncated should detect the defect; honest positive should be kept. These are expected outcomes of a static check. Tests UNRUN». Do not erase the former comments in the sources in this documentary order; new cards must not retell them as proven execution.

### 4. Translation: a late conflict and the current incompatibility of the test call

`TranslationMachine.cs:119–138` already contains `Interlocked.CompareExchange`; CAS must not be created again. `TranslationStateVersionLostUpdateTests.cs:54–86` fully executes the first write before calling the second one with the old expected version. This is a useful early refusal, but not two prepared candidates that captured one basis. Likewise, 92–117 first publishes a new state and then starts the evaluation with the old version; this is not a late-finishing evaluation of S0.

An additional current gap: the test at 106–111 calls `EvaluateAsync(... expectedStateVersion: versionToMeasure)`. In the product `TranslationMachine.cs:727–732`, the interface `EvaluateAsync` has only evalSet/ct, and the version parameter is on `EvaluateAtVersionAsync:743–746`. A search for declarations in `27.TranslationDomain` showed only these methods. This is a statically incompatible call site; the compiler error was not reproduced.

**Enter into 135/R01 and 139/R117-03:** first reconcile and, in a future permitted slice, correct exactly the test call to the existing versioned API, rather than return a third parameter to the interface method. Then separately check the actual late-CAS and stale-Evaluate barriers, the durable checkpoint of the losing candidate and the ordinary reader. Keep the early refusals as separate positive cases. The `BuildCheckpoint(candidateVersion, stagedRuntime)` already chosen in 139 is kept; the ordinary `SaveCheckpointAsync` after a conflict is not suitable. The full native budget must be set before execution; this check is not permitted by the present documentary order.

### 5. P117: a saved expected value does not turn into a historical actual value

`P11701/Program.cs:264–275` trains the instances and separately computes `ExpectedKnnWrites`. Lines 280–283 check the count; 359 writes `journalB` as `arm-b.knn-memory.json`; 367–369 create a new store by AddPair calls from this journal. The real executor maps are exported at 355 and imported at 372–373, therefore their preservation and the three matched answers have their own narrow meaning.

The saved `results/attempt-0001/metrics.json` was read: A3/5, B3/5, reload2/3. The budget shows 18 scientific reads+5 implementation-control reads and 6+3 TrainOnExample. These are existing JSON values, not a new experiment. That all 3 reloads match does not mean 3 correct translations.

**Enter into the current prompt of P117 and transfer R117-06:** compare expected/live/reloaded separately; missing historical live export = `NOT_OBSERVED`, do not construct it by training. For a future separate native assignment, one target/signature changes with the same count; a sound oracle must notice this. The direction namespace is not silently added to the existing schema; new directions and the same-cell guard remain separate owners. The full answer with «сейчас» (now) is checked independently of reaching KNN.

### 6. Do not lose partial progress in P115 lineage and BM25 identity

`P11501/src/BlindEvaluator.cs:117–154` still builds the expected revision from `receipt.DeclaredSnapshotRevision` and compares the average length without `IsFinite`. The correction of panel confidence in the new finalizer does not close this separate numeric/lineage branch. `18.CapabilityTraining/CorpusStatisticsSnapshot.cs:293–306` still glues ID/Text/Output together through separators. This confirms that the assigned R117-01/04 still stand, not that the already transferred cache is absent.

**Enter into their own transfer tasks:** the expected revision is set independently; honest passes; NaN average/tolerance, a superfluous doc and a same-count replacement give a definite refusal exactly from `SnapshotLineageVerifier`; the version identity/length-prefix is checked by the ordinary consumer. A success of the new `PanelIdentity` does not close these cases automatically. The data P115: 156→4 calls and 159344→28336 bytes are kept as the result of four warm queries; the cold build4 calls/6800bytes is read separately, not discarded.

## Which transfer entries to change without a new queue

The map was read from `01-registry.md:1821–1834`; the concrete queue rows were reconciled at 1863, 1865, 1871, 1874, 1914, 1927–1928, 1954, 1964. This is a map of existing owners, not additional work done.

| Clarification | Existing owner / live document | Addressed reason |
|---|---|---|
| R117-03 | Q01 /135-R01-CONCURRENCY;135 current-R01 and 139§4 | Late-CAS, actual candidate, versioned test call |
| R117-01/02 | Q03 /135-R02; the general 03§7 | The full path finalizer→terminal, a strict receipt, saved-only |
| R117-01 | Q52 /124-S01 | A reachable corruption, a technical failure separately from a correct refusal |
| R117-01/02 | T110/130, T111/131, T112/132, T113/133 | Its own numeric/owner/material/channel oracle and terminal; not foreign fixtures |
| T111 integration | FIX-KDP /74; T111 is a child | Do not count 131 and 74 as two separate transfers |
| R117-01/04 | Q09/T112 /132,135-R04 | Actual consumed material, an independent expected, receipt; do not write the ready binding again |
| R117-01/02 | R18 /135-R08-P114 | Keep the already written zero filter; all-zero/finite/full expense separately |
| R117-04 | R28 /EVID-P115-ACCEPTANCE;135,139§5 | Corpus identity, ordinary consumer, cold and warm cost |
| R117-05 | EVID-P116; card P116 | Project+file+position, replay, all attempts, without a new PRIMARY |
| R117-06 | Card P117;139§7 | Expected/live/reloaded; EVID-P117-INDEX is already closed |

`120-executor-context-and-test-repair-contract…md:49–51` lists 41/42/43, but 44 was not yet directly included. `03-test-and-execution-contract.md:378` copied entry also listed 120/40/42. Direct inclusion of 44 inside the current copyable entry is more useful than a new summary report. The general 02/04/90 should be linked with this single contract according to applicability; do not add foreign experiment fixtures to them. The order Q01–Q66 does not change.

## Good and bad examples for cards

These are examples of the required reasoning and of future control cases, **not run results**.

| Bad example | Good example |
|---|---|
| «The finalizer returned false, so everything is closed» | «False must reach the refusal of acceptance and the general terminal; separately we check that Main/runner did not overwrite it with a successful receipt. The process is completed, but the measurement is not accepted» |
| «In the receipt expected=false, observed=false — so PASS» | «Expected is set by the trusted assignment. If the candidate receipt changed expected, the checker rejects it; an honest negative is correctly rejected and passes as a control» |
| «Both panels contain the same three rows, so they are full» | «According to the task, four QueryId. A row lost in the same way in both is rejected before A/B parity; four lawful rows are accepted» |
| «The second writer's test gave a refusal: concurrency is closed» | «Both writers first captured S0 and prepared a candidate; A publishes, B reaches the real CAS. The B checkpoint is available after the return, A is not overwritten. The early stale entry is checked separately» |
| «KNN9/9 and 3/3 reload matches proved restore and accuracy» | «Expected journal, actual live export and new-store import are three different kinds of evidence. The old experiment has no actual export; 3 matches give only equality of answers, and 2/3 of them are exact» |
| «18 reads in the budget, implementation checks are free» | «P117:18+5=23 Execute, 6+3=9 TrainOnExample. The categories are separate, the total expense is not zeroed; the original cap is not extended retroactively» |
| «After the changes red→green» | «The sources of the checks are changed; from reading, such a difference is expected. Not a single check was run here, TESTS_UNRUN» |

When a verifier is assessed, the false acceptance of a corrupted item and the false refusal of an honest one are kept separately, with numerators/denominators. An exception/invalid fixture/unreached branch is not recorded as a correct detection of corruption. A change of expected is admitted only under an explicit new contract with an independent gold and a kept old witness; actual does not become gold.

## Reading and the limits of the proof

Both user attachments were read: `1eb15e1a-f839-4dfc-89ac-9d126df00acd/Pasted text.txt` and `21f58df5-3885-4ee3-890d-4f1879734911/Pasted text.txt`. The first contains the journal of the former work, the second the published result; their claims about a run/publication are not counted as my new execution. Document 139 was read in full by ranges; 44 in full; 140 in full. 120 and 138 were read in addressed ranges, not in full. 135/registry/02/03/04/90 were read in the applicable sections, not in full. Sources: the named exact methods/ranges, not a full repeated revision of the project.

The live cwd AGENTS.md and RTK.md were read. Canonical AGENTS/CLAUDE, architect-behavior-classifier, planning-session-startup, plan-review, generated-code-review, output-readability-gate, human-readable-architecture-audit, code-execution, code-examination and prompt-patch-authoring were read in addressed fragments; **there was no full reload of this stack**. Human-communication-GLOSSARY was read in full. The search found real code/prompt skills under the names `code-execution-SKILL.md`, `code-examination-SKILL.md`, `prompt-patch-authoring-SKILL.md`; an invented file `prompt-engineering-SKILL.md` is not required. The requirement of a full reading in 120§1 remains unfulfilled in this independent review slice; this report must not be used as evidence of a full skill-load or of a final plan acceptance.

The saved JSON P115/P117 and the named source/test branches were checked by reading. No recount scripts, tests, builds, runtime probes, training, inference, new export/import, remote check or git add/commit/push were executed. The presence of a new test and the static reachability of an error are not called an executed test.

```text
claim_scope: independent addressed proposals for the Markdown cards
evidence_scope: current source branches, test source, saved JSON and documents within the named limits
count_claimed: 1 independent research packet
independent_evidence_count: 1 — this packet /root/post117_card_review
subagent_id_or_NONE: /root/post117_card_review
downgrade_needed: yes — the full skill reload and the runtime/test acceptance were not performed; only an addressed source/saved-evidence review
```

## Continuation of the same review: check of the parent's documentary edit

Checked by reading the live Markdown and `git diff`, without runtime: the new subject blocks of 35 experiment cards, 8 transfer entries, the additions 120/44 and the correction of the wording of 139. These are 35 cards with checked new text, not 35 scientific audits and not 35 executed experiments. The common copyable paragraph of the 35 cards was read in full on P115/P119; a comparison of the others showed one and the same text after replacing only the absolute path of the card. Likewise, the 8 transfer entries have one common paragraph after replacing the path of the plan. Each new entry's own pairs of good/bad examples were read. Historical sections outside the changed lines were not reread in full.

Positively confirmed by the text: the absence of a new authorisation for runtime; links to the full stack 120 and 44; analysis of failures without actual→gold; separate scientific, process and product outcomes; P115 keeps the written finalizer and names the remainder Run/Main/exit/runner; 139 now marks red/green as expected `TESTS_UNRUN`; 135 names `EvaluateAtVersionAsync`, keeping the interface `EvaluateAsync`. The former scientific data and budgets were not changed by the diff that was looked through.

P119 was checked separately: the beginning of the existing `P11901/results/attempt-0002/report.md` was read, where exactly P119.1 with a change of LR is given. The new current entry 6–14 forbids a repetition of P119.1 and does not assign P119.2/.3; the lower correction links report/metrics/raw with the existing files. All three relative links resolve to really existing paths. The scientific validity of P119 is not attested by this reading.

The following concrete remarks on the first version of its edit were passed to the parent; this is an intermediate `NEEDS_FIX`, not a final acceptance:

1. `cards/P91-method-pair-split.md:8`: the requirement of identical pairs for «baseline and KNN» must not erase the intentional A5/B6. Needed: B6=baseline6 by pair/target/projection and a separate expected composition of A5. Ground: the card's own lines 54–56/73.
2. `cards/P41-stop-and-split.md:8–10`: the new examples about the origin of parts/the number of presentations replace the exact threshold task. Needed: `TuneThreshold → ProductionSplitCount`, a comparison of 0.5/0.7, a distinguishing score0.6 and the boundary `>=`; identical decisions do not prove an advantage of the value. Ground: the card's own lines 35–51/61–72.
3. `44§12`: the common row «Limits of P41/P76/P82/P91/P116» wrongly transfers project/file/position of both ends and replay to the scalar thresholdP41 and UTF-8P76. They should be separated according to their own mechanisms; the current lower reservation about inapplicable fixtures is not enough against a direct erroneous assignment in the table.
4. `44§12`: «Corpus and cache P09/P115» are described as a whole as BM25 statistics/revision. P09 has `Forward/ForwardWithCache` and identity weights/adapters/tokenIDs/positions; P115 has corpus statistics. Keep the common risk class, but separate the real contracts.
5. `codex-131…md:6`: the phrase «T111 / P111 and the child FIX-KDP» inverts the already accepted hierarchy. T111 is a child slice of FIX-KDP, not the other way round.
6. `codex-124…md:6–10`: the main S01 entry is shifted into the root/terminal/dummy-process check of R02. S01's own lines 50–60 are P104 AddCheck, a blind evaluator, real corrupt2.4/3.5/4.1/4.4, an exception as HARNESS_ERROR. A corresponding good/bad pair is needed so that the parser repair does not substitute for the original defect.
7. `P119…md:118–137`: the old PRIMARY passport contains «DESIGNED/SHALL_IMPLEMENT…now», attempt-0001 and the command. The common new entry forbids a repetition, but next to this recipe an explicit note «historical passport; current record attempt-0002; commands not assigned» is useful, with the data and budgets kept.

This is a continuation of the work of the same independent worker `/root/post117_card_review`; no new independent reviewer was involved, and a full skill reload is not claimed. Only this evidence file is changed. A separate record of the readback of the corrections will appear below after they are actually read.

### Readback of the seven corrections and a limited result

After the parent's message about the correction, the actual new lines of six files were read. All seven remarks above are removed in the checked text:

| Remark | Result read |
|---|---|
| P91, different arms | `P91…md:8`: «In B the exact 6 TRAIN pair IDs…coincide with baseline; A5 keeps its intentional difference as a split factor» |
| P41, its own mechanism | `P41…md:6–10`: `TuneThreshold → ProductionSplitCount`, a distinguishing score0.6, thresholds 0.5/0.7, the boundary `>=`; the future case does not assign a new panel/Train |
|44, a foreign schema for P41/P76 | In §12, «Files and pairs P82/P91/P116», «Separation threshold P41.1» and «Damage of UTF-8 in P76» are separated; project/file are not imposed on a foreign mechanism |
|44, two different caches | In §12 there is a separate «KV cache P09» with model/token/position identity; BM25 corpus/document fixtures are explicitly not assigned to P09 |
|131, hierarchy | Line 6: «T111 / P111 is a child slice of FIX-KDP» |
|124, owner S01 | Lines 6–10 return P104AddCheck, the label-blind evaluator/HARNESS_ERROR and its own corrupt2.4/4.1/4.4; terminal/dummy explicitly remain 135/R02 |
|P119, historical passport | Lines 118–121 keep the former anchor, call the passport historical, link attempt-0002/report and the current entry; the old SHALL_IMPLEMENT/attempt-0001/command are not the current assignment;P119.2/.3 are not assigned |

To bind this readback, the SHA256 of the files that were read are recorded:

| File relative to `docs/plans/replanning-possible-diffs` | SHA256 |
|---|---|
| `experimets/cards/P41-stop-and-split.md` | `f4d4eb8dfba6bda4de3f23dba1db90eea59540ebecd189c03f54d1c206a7a55c` |
| `experimets/cards/P91-method-pair-split.md` | `b02109a107c59f8e72efc2a0a303be01a4937c51f50b4d325433b5da319171b8` |
| `experimets/codex-44-post117-saved-evidence-and-finalizer-contract-2026-11-03.md` | `748c11e1b74258d52c9e1a39d4e751fd8e2647499ff4ebaea16caf6f17f759da` |
| `fixes-based-on-experiments/codex-131-p111-addressed-feedback-transfer-2026-11-02.md` | `213ce8129669cabcfd71d41bf6c4b6bbd2e68e28ae865168b4f7a9c29d1a76d2` |
| `fixes-based-on-experiments/codex-124-post107-addressed-repair-plan-2026-11-02.md` | `6ad09a88072ca96d28210a3eb66e3d0b3f2b7b32cf6cf3aee43bc3f21b77d794` |
| `experimets/cards/P119-learning-dynamics.md` | `56bf479379359edcf7ea3242f6cf3fd5047dd34bd8add2fa522e9d90b724bbc7` |

The new `codex-141-post117-executor-card-repair-2026-11-03.md` was also read: it keeps the limits of source/saved evidence and of the incomplete skill reload, and does not declare runtime and native tests executed. Its final general check of links/whitespace/stage remains the parent's task; this worker does not claim that it was performed.

**Result:** in the limited Markdown diff that was looked through, after the correction of these seven remarks, no open addressed remarks remain. This is an acceptance of the clarity, the subject applicability and the phase boundary of the new texts in the named volume; not `PLAN_READY` of the whole project, not a full re-attestation of the cards and not a scientific/runtime `PASS`. The cards were changed by the parent; the worker changed only this evidence file. New executions, a full reload and git add/commit/push are not claimed by this review.
