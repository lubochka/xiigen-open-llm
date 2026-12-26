# 123. Audit after P107: what is transferred, what is proven and what still breaks acceptance

Date: 2 November 2026. Checked core: `e235f0971d6172f020822d42c61fe34a2819f9f8`, branch `codex/dpo-implementation`; planning: `ee34c1a3cefac92c0b4b7b4c8001586dfa5da208`, branch `llm_plan3`. This is a new addressed audit of the published code and of the saved results of P103–P107. It clarifies [120](120-post102-transfer-and-executor-audit-2026-11-02.md) and [121](121-post102-addressed-repair-plan-2026-11-02.md), keeping their historical conclusions within the corresponding limits.

## The main conclusion

Over the latest changes several repairs really reached the working code: final metrics are no longer replaced by averages over training; fourteen publication doors reject unmeasured numbers; route choice checks the finiteness of the scores. This is confirmed by reading the owners and by saved native logs, including failing checks on deliberately corrupted code. These parts need not be assigned again.

But acceptance still admits a false success. In P104 four controls substitute `false` instead of a real corruption of data. In the router a separate pass through `+Infinity` remained in the loaded quality confirmation. P107 ends the process with code 0 regardless of the computed control flags. The training `PAIR:` still influences the working KNN admission. Therefore a result record, correct individual numbers and a green test set do not mean a completed transfer of all the behaviour.

The corrections are assigned in [plan 124](codex-124-post107-addressed-repair-plan-2026-11-02.md). [Coverage 125](codex-125-post107-card-coverage-2026-11-02.md) shows the cards strengthened in a targeted way, and [context 41](../experimets/codex-41-post107-executor-checks-2026-11-02.md) the current order of the future check. Product files, hosts of experiments and historical raw data are not changed by this package.

## 1. Scope of the check and strength of the evidence

Analysed: the fourteen latest commits from the request, the owners of the new corrections, the related ordinary consumers and the saved experiments P103–P107; in addition, the already introduced tie rule P85 was reconciled. A separate agent check recomputed the results of five experiments. The architectural decisions and the final boundary of the transfer were checked by the main executor. This is not a repeated full certification of all 275 cards or of all 62 stable IDs of the catalogue.

The relevant sections of the skills of architecture, planning, plan and code review, test integrity, experiment design, instruction writing and human explanation from `docs/skills` were used. Their application is visible in the chains below: for each substantial conclusion the owner, the observation, the counterexample and the ordinary consumer are named. Reading individual sections of a large skill is not called a full reading of all its pages.

| Level | What was executed in this audit | What it allows to claim |
|---|---|---|
| Sources | Reading of exact Git blobs, comparison of commit diffs and call paths | Presence/absence of a concrete check in the named method |
| Saved data | Python recomputation of answers, votes, fingerprints, budgets and log totals | Consistency of the published numbers with the published data |
| Counterexample from the source | A numerical example of the gate and a replacement of the answer content at an unchanged length | An error of the visible predicate; this is not a new .NET run |
| Saved native logs | Commands, filters, final numbers and corrupted variants were checked | The author's executions of exactly these tests, not a new run by the auditor |
| Not executed | .NET/PowerShell, model inference, Train, deserialization of LFS weights | New native and end-to-end acceptance remains future work |

Repeatable materials: [recomputation of the experiments](../../../../experiments-v2/_audits/2026-11-02-post107-audit/codex-experiment-recheck.py), [its result](../../../../experiments-v2/_audits/2026-11-02-post107-audit/codex-experiment-recheck.json), [check of the transfers](../../../../experiments-v2/_audits/2026-11-02-post107-audit/codex-transfer-recheck.py), [its result](../../../../experiments-v2/_audits/2026-11-02-post107-audit/codex-transfer-recheck.json). The first contains 67 consistency checks, the second 58; there are no discrepancies with the expected observations. Part of the expected observations are exactly the existing defects. These numbers must not be called the number of successfully passed conditions of scientific or product acceptance.

## 2. Which transfers have already taken place

| Change | Verified implementation | Proof and limit |
|---|---|---|
| Final metric instead of the average, `d79c0d34` | `ProjectWikiDpoMetricRunner`: after the update a separate measurement of the final state is performed; `BuildPublishedTrainingMetrics` keeps the trajectory separately. The CrossStack pipeline and publisher use the common `ProjectWikiDpoPublicationMetricGate`. | R09 of the former plan is implemented in this chain. The saved ordinary test project: 173/173; corrupting the runner gives 2 failures, corrupting the gate gives 4. This is not proof of the quality of all learned units. |
| Fourteen publication doors, `35df0ac0` | The finiteness check stands before the comparison of the reading with the existing threshold in the checked pipelines/publishers; the common numerical contract is extracted into `ProjectWikiMeasuredNumberRule`. | 26/26; weakening the check gives 12 failures; restoring it gives 26/26. A check of all saved gate DTOs is not covered by this set: see F01. |
| Choice by measured scores, `e9e2ef06` | The max choice, margin, confidence, grounding score and the finiteness of the imported accuracy were changed. | 27/27; weakening NaN gives 6 failures, Infinity 9; restoring gives 27/27. The threshold of the imported finite accuracy stayed different: F05. |
| Test build, `0d87089c` | The missing namespace in a test was corrected; the later logs really build `Tests/LlmFromScratch.Tests.csproj`. | The former claim «the native project does not build» is outdated. Execution of individual MethodKnn tests and of the facade is not confirmed by this. |
| P85: a tie is resolved by distance, `e7b131f1` | `MethodKnn` takes the minimal distance into account after the number of votes, then keeps the ordinal fallback. | The component oracle 35/35 remains useful. The filter of 173 tests contains ProjectWiki/CrossStack, not MethodKnn. R05 remains open as regards native targeted/facade execution. |
| `PAIR:` in the semantic signature, `e235f097` | The last commit added the finding and the logs; the path `hasExactPairSignature` remains in the product. | This is a discovered defect, not a completed mending. A concrete architectural route is now chosen in S04 of plan 124. |

Sources: [runner of final metrics](../../../../42.ProjectWikiDomain/ProjectWikiDpoMetricRunner.cs), [publication gate](../../../../42.ProjectWikiDomain/ProjectWikiDpoPublicationMetricGate.cs), [numerical rule](../../../../42.ProjectWikiDomain/ProjectWikiMeasuredNumberRule.cs), [choice checks](../../../../Tests/ExperimentFixes/ChoiceDoorsMeasuredRuleRejectsNonFiniteScoresTests.cs), [saved 173](../../../../Tests/ExperimentFixes/run-final-metrics-gate-output-reverted-clean.txt), [runner corruption](../../../../Tests/ExperimentFixes/run-final-metrics-gate-output-corrupted-runner.txt), [gate corruption](../../../../Tests/ExperimentFixes/run-final-metrics-gate-output-corrupted-gate.txt). The sets overlap; their totals do not add up to the number of unique tests.

## 3. Errors and unclosed limits

### F01. The saved quality confirmation accepts infinity — high, new finding

In [ProjectWikiRequestRoutingTrainableModel](../../../../42.ProjectWikiDomain/ProjectWikiRequestRoutingTrainableModel.cs), lines 334–339 of the checked SHA:

```csharp
gateEvidence.HeldOutGatePassed &&
gateEvidence.RouteAccuracy >= gateEvidence.MinimumRouteAccuracy &&
gateEvidence.WrongAnnotationRate >= gateEvidence.MinimumWrongAnnotationRate &&
gateEvidence.AverageConfidence >= gateEvidence.MinimumAverageConfidence;
```

This predicate has no finiteness check of the three readings and the three compared thresholds. `+Infinity >= 0.95` is true. If only one of the readings of a good gate is replaced by `+Infinity`, one at a time, each of the three cases passes. `NaN` here, on the contrary, is rejected by `>=` itself; it is wrong to describe the defect as the same for all non-numeric values. `-Infinity` in the saved threshold also lets through a finite value below the normal threshold.

The counterexample does not require an infinite candidate score: biases `[0.1, 0.5, 0.05, 0, …]` and empty token weights give a finite margin of 0.4 and a confidence of about 0.922425. The checks of the new commit let such a normal candidate through, after which the corrupted gate allows its choice. This is a conclusion from the source and from independent arithmetic; there was no new native execution of this snapshot.

```mermaid
flowchart TD
  A["ModelSnapshot from the Unit input"] --> B["FromSnapshot and ToGateEvidence"]
  B --> C["Route: scores and margin are finite"]
  C --> D{"Saved quality passes?"}
  D -->|"+Infinity passes >="| E["Selected; CanStartTargetRunner=true"]
  D -->|"Threshold not passed"| F["NeedsSecondPass"]
```

The ordinary consumer is **`ProjectWikiRequestRoutingUnit.ExecuteAsync` in the same file**, lines 517–566, not another class `ProjectWikiRequestRouterUnit`. `FromSnapshot` accepts the input snapshot, `Route` checks the gate, and the result outwards has `CanStartTargetRunner`. The current choice tests use a constantly good `PassedGateEvidence()` and change the candidate scores, therefore they do not see this case. Repair S03 checks the saved readings/thresholds and the ordinary Unit separately, keeping the current numerical limits.

### F02. Four P104 checks substitute their own verdict — critical for the reliability of acceptance

In [P10401/Program.cs](../../../../experiments-v2/RP01-MICRO/P10401/Program.cs) four «corruptions» do not change the checked receipt, data or algorithm. They recognize the enum and answer `false` in advance:

| Condition | Place | Substitution | Needed real corruption |
|---|---|---|---|
| 2.4 | 694–709 | `MergedAssertions → return false` | Damage the retained answers/mix the observations; the unchanged evaluator compares the full content |
| 3.5 | 745–756 | `MergedPoolCounts → return false` | Replace the separate native/synthetic counters with a mixed receipt |
| 4.1 | 760–775 | `DropEligibleSubset → return false` | Really delete the admissible subset or the mandatory schemas |
| 4.4 | 799–806 | `AbstainCountedAsSuccess ? false : …` | Supply a false success counter when there are only refusals |

`AddCheck` computes sensitivity as `honest && !corrupted`. The number 21/21 corresponds arithmetically to the recorded bools, but four of them do not prove detection of the named error. The remaining 17 cannot be certified automatically by subtraction. Separately, 1.4 toggles a local `learned`, not the serialized `gateDescriptor`.

A stronger counterexample: the honest retention branch checks the number of rows and the length of two steps. Replacing **all** answers with `[WRONG_A, WRONG_B]` keeps it successful. The length of the result does not prove the preservation of knowledge.

The main observation is not cancelled: lawfully accepted answers 2/5 → 4/5; correct outcomes, taking lawful refusal into account, 3/5 → 5/5; false refusals 2 → 0. In B, for E2/E4 the content was chosen from `trained_corpus_row`, while E1/E3 come from `native_rank1`. Therefore this is a result of the experimental adapter. For the transfer, the ordinary API must return the payload of a non-first neighbour, and the consumer must execute exactly that payload. S01 repairs the measuring instrument on the saved rows/pools, without retraining.

### F03. The success of the P107 process does not certify the controls — high

In [P10701/Program.cs](../../../../experiments-v2/RP01-MICRO/P10701/Program.cs), lines 652–811, `permutationStable`, `controlledOk` and `duplicateOk` are computed; then lines 852–854 write exit 0 without checking these flags. This is not a claim that the saved controls really failed: their recomputation is successful. It is the absence of an executable refusal in case a control fails in the next run.

Separate statuses are needed for process completion, instrument validity, budget compliance and the scientific result. A lawful «B is not better than A» remains a valid negative result. A violated control must not be masked by code 0. For the repair it is first enough to reproduce the computations on the saved data and to corrupt the receipt; a new Train is not required.

The saved budget is 51/50: 12 cold + 13 S0 + 12 A + 12 B + 2 controlled. An additional request outside the panel is already indicated by the author; it cannot be subtracted from the cost. The S0 lines 409–441 use the same live Unit after Save. Saving the files is confirmed; a fresh Load is not proven by them.

### F04. Training identity becomes permission to choose — high, found earlier

In [TranslationTrainedUnits.cs](../../../../27.TranslationDomain/TranslationTrainedUnits.cs), lines 94–104 and 135–142, the corrected signature is written and returned on the exact source text. Then 288–296:

```csharp
var hasExactPairSignature = tokens.Signature.Contains("|PAIR:", StringComparison.Ordinal);
if (hasSemanticConcept || hasExactPairSignature)
    TrySelectKnnCandidate(tokens, minimumSourceSimilarity: 0.0, ...);
```

If there is no semantic concept, `PAIR:` still enables admission with zero similarity. Without it, the ordinary EN_RU branch uses 0.60. It is important to reach this branch: exact/topic, phrase and word lookup can return an answer earlier. P106 does not prove that each of its corrected requests went through this KNN.

Cutting the line only at the reader is not enough: the writer/reader of corrections, the executor memory and the verifier use linked keys. Cutting everything after `PAIR:` is not allowed either: useful `RULE:` segments may follow it. The S04 architecture separates the training origin from the semantic key, moves all keys in one migration and keeps the verified rule tags. The pair number stops being a ground for a bypass; the former thresholds 0 and 0.60 are kept for their lawful grounds.

The last commit published logs with 5 failed/2 passed and the earlier ones with 6 failed/1 passed with erroneous expectations. The sources of the local diagnostic check and of its runner did not go into the commit, which is stated explicitly in required-changes. Therefore repeating them from the logs alone is impossible. The plan requires publishing reproducible diagnostic material with the reason for the expected failure, keeping both versions of the logs; the assertion must not be weakened for the sake of a green build.

### F05. Imported accuracy 0.1 gets a passed gate — a contract mismatch

In [OrchestrationPlanMachine.cs](../../../../42.ProjectWikiDomain/OrchestrationPlanMachine.cs) the ordinary evaluation compares accuracy with `EvaluationAccuracyGateThreshold = 0.75` (17, 275). `CreateImportedEvaluationGate` (523–560), after the new finite guard, rejects only `<= 0`, checks the eval references and creates `PassesGate=true`.

With admissible eval references, 0.1 does not pass the local threshold but passes the import. This is a reachable mismatch of the original contract, not a bad checkpoint found in the history. The finiteness correction is correct, but it deliberately did not change the threshold. The chosen S06 route: apply the existing common threshold 0.75 at import too, keeping the provenance of the measurement. The reference `#eval/...` is the address of the proof, not a replacement of the comparison itself; a missing number of trials is not invented from a saved zero.

**The second entry point was found during an independent check of the plan.** `ImportCheckpoint` (359–380) copies `checkpoint.LastEvaluationGate` directly, changing only `SemanticQualityClaimed=false`. There is no call of `CreateImportedEvaluationGate` here. `LoadCheckpointAsync` creates a new machine and calls this import (439); `GetExportAccuracyFromGate` (486–489) and `GetLastPassedEvaluationGate` (518–521) then trust one `PassesGate=true`. Therefore a finite accuracy of 0.1 with this flag can again leave through the ordinary `ExportAsync` with eval references even after only the first entry point is corrected. S06 covers **both** import paths and checks a repeated export. A native incident is not claimed.

### F06. The corrected signature does not correct the roles of words — a confirmed limit of P106

In [26-arm-B-reads-and-verdicts.json](../../../../experiments-v2/RP01-MICRO/P10601/results/attempt-0001/26-arm-B-reads-and-verdicts.json) «проверь» (check) remains `NOUN`, and «файл» (file) is `VERB/IMPERATIVE` with the lemma «фай» (a cut-off stem), although the pattern and the signature already coincide with the correction. The second row, «файл проверен» (the file is checked), has the same problem of role assignment. The rows with a full stop are still 0/2.

[TranslationSemanticTokenizer](../../../../27.TranslationDomain/TranslationSemanticTokenizer.cs) allows the ending `л` of a word longer than three letters to determine a verb; «файл» (file) satisfies this condition. «проверь» (check) is not recognized by these endings. `DetermineRole` and `BuildRuleTags` get an erroneous POS. Replacing two fields of the annotation leaves the tokens as before. S05 checks a coherent parse by words and related forms; two corrected fields do not become proof of a corrected grammar.

### F07. Corrections in prose do not reach the machine totals

P103 has already honestly withdrawn the claim about forgetting in the report. But `metrics.json#/контрольная_точка_и_продолжение/продолжение_обучения/вывод` (keys: checkpoint and continuation / continuation of training / conclusion) keeps saying that former lessons are lost. The source creates two independent `Train` objects and does not continue one. The raw records are kept; an [addressed receipt of clarifications](../../../../experiments-v2/_audits/2026-11-02-post107-audit/codex-claim-corrections.json) was created. It also limits P10421/21 and the labels P105/P107. Automatic reading of this receipt by the existing reporter is not implemented yet; this is a separate part of S07.

## 4. Accuracy and execution of P103–P107

| Experiment | Recomputed results | What can be concluded | What must not be concluded |
|---|---|---|---|
| P103 | A0/3 → B3/3 known answers; with the refusal row 1/4 → 4/4; after lowercase, 1 marker of 6 was kept | The normalization order changes the recipients of three concrete lessons | The three known inputs coincide with TRAIN; generalization and forgetting were not measured. Additional actions were performed outside the main panel |
| P104 attempt2 | Lawful 2/5 → 4/5; correct outcomes 3/5 → 5/5; false refusals 2→0 | Admission up to the cap helps on the saved panel | 21 real negative controls are not proven; the payload of two answers was taken from the corpus; the product transfer is not closed |
| P105 | Reference0/16 changed keys; policy4/16, step 400→401 in both arms; identical final value digests | The recorded fingerprints are consistent with an unchanged reference during the policy update | Six `.bin` files are available here as LFS pointers, the backing bytes were not read; accuracy2/4, an acquired capability is not shown |
| P106 | Exact pattern/signature0/2→2/2; with a full stop 0/2→0/2; new ImportCheckpoint2/2 | The corrected annotation got into the memory and was restored | Morphology/roles, punctuation generalization and the ordinary translation/verifier are not corrected by this experiment |
| P107 | A and B 8/8 TRAIN controls and 4/4 EXAM; disagreements first/majority0/12; 15 permutations, 0 unstable | The memory acquired distinguishing behaviour on these new wordings; the selected answers are stable in the checked permutations | There is no distinguishing case of a benefit of majority; a fresh restore was not executed; the cost of the individual readers A/B is not isolated |

**P105: different probabilities.** For the negative gold T2/E2 the absolute `logP(gold)` decreased by 0.0001368/0.0004916, although `log-odds(gold/rejected)` grew by 0.0012517/0.0011521. E1 deteriorated on both axes. Therefore «a shift towards the reference» must name the concrete metric; «no deteriorations» is admissible only about the unchanged accuracy of this panel. The weight shift does not separate the data gradient from the restored moments and decay.

**P104: the budget depends on the refusals.** The actual 12 native node calls correspond to `(2 accepted A +4 accepted B) ×2 steps`. Requiring 16 as a mandatory fact when investigating false refusals is wrong. Ten synthetic node calls are counted separately. Correcting the passport does not require adding four executions.

**P107: duplicates.** The control contains two records of u1 and one of u5, not three records of one lesson plus another one. With an honest dedup build-first wins; with an independent recomputation without dedup, review-first wins. The fixture is useful; the author's host did not keep a corrupted reader next to it. A synthetic control of the function does not turn into a natural search discrepancy.

Detailed rows and limitations: [independent analysis](../../../../experiments-v2/_audits/2026-11-02-post107-audit/codex-experiment-review.md). The historical results and their limitations are kept together and are not replaced by desirable numbers.

## 5. What was changed by this package

Created: the audit, the addressed plan, the common context of the future executor, the receipt of the claim correction and reproducible checks of the saved data. 30 experiment cards were strengthened, including all 23 not yet executed positions Q108–Q130; separately, 14 transfer cards/contracts and 9 source planning cards were strengthened. The common contracts and entry indexes were updated separately from these numbers. The exact matrix and the preservation check are in 125.

Current table: **130 Q = 107 RESULT_RECORDED + 23 DESIGNED_NOT_RUN; next Q108/P108-PRIMARY-01**. Recorded means that a result exists, not that the hypothesis succeeded. This audit does not execute Q108 and does not increase the budgets of completed experiments. The product works that were not done remain an explicitly named plan, not a hidden continuation of the audit.

## 6. Technical limits of the publication

The core slice contains the current main as an ancestor; compare was checked before the change. For planning, GitHub reports that `main` and `llm_plan3` have no common ancestor, therefore the other history is not merged: the changes are addressed to the branch named by the user. During the work the planning `266f15da44cc0ace772a3e72e39b5cb132b1da56` (`local audit`) appeared: its changes are kept, and the README is reconciled on top of the new content. Two links of this addition to local `C:/Projects/.../120-executor-context-*.md` do not resolve in the published core directory of the checked SHA; they are not called read or published contracts. The publication/portability of these sources is a separate explicit remainder of S16. Before publication both branches are rechecked, and the changes are written on top of their full tree with a check of the expected SHA. The accuracy of the new document is not presented as a repeated native run of the current HEAD.
