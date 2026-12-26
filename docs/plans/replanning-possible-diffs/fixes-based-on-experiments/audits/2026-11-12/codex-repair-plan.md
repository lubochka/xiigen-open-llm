# An addressed plan of corrections after the audit of 12 November 2026

**Purpose:** to bring the experimental transfers to verifiable ordinary behaviour and to stop the repetition of proof errors. This is an implementation plan, not a claim that the listed repair has already been done. Product code is not changed by this audit delivery.

Sources of the checked slice: core `dcb931773147267c8864a532351d22b4c351265b`, planning `405e7e5bcfc245c4f68980175e57912dfd108b96`. [Audit result](codex-audit.md), [numbers](codex-experiment-review.md), [ordinary translation path](codex-product-review.md), [new concrete confidence witness](codex-flow-confidence-review.md). The details of the former [plan of 11 November](../2026-11-11/repair-plan.md) are kept unless they are clarified below; do not write the ready PlanAdmissible again.

## Order and independent streams of work

| Queue | Work | Why now | Dependency and completion condition |
|---|---|---|---|
| 1 | R01: evidence owner and external terminal | The next run must keep usable evidence even on a crash | Small infrastructure checks before new training; immutable raw intact |
| 1 | R02: mandatory guards P50 | At present a detected violation can coexist with a usable result | One outcome builder governs JSON and the actual exit; a process check without the learner |
| 2 | R03: connect the ready admissible planner | The real caller still loses an admissible alternative | Two existing ordinary-path reds become green; the reverse mutation brings back red |
| 2 | R04: own confidence witness | A lesson of another flow opens admission of the chosen flow | Counterexample A/B through GeneratePlanAsync; both positive controls and the body identity are kept |
| 2, in parallel | R05: ceiling, novelty, full expense | Derived summaries are recomputed without Train; acceptance of the changed runtime writer has a separate ledger | Reporter and explanation agree with an independent recomputation; raw unchanged |
| 3 | R06: active target revision; R07: actual-answer provenance | They need an explicit product contract of state and recovery | Typed ownership, atomic state publication and addressed negative scenarios |
| 3 | R08: reconcile loss/gradient | The currently reported loss does not correspond to the gradient used in saturation | Independent finite differences and finite/stable loss on given logits |
| 4 | R09: exact resource acceptance; R10: batch inventory | There is progress, but the current evidence does not close the claimed coverage | Matched A/B and fail-closed discovery; no arithmetic «subtraction of the reds» |

The documentary R05 and the preparation of R03/R04 do not need to wait for long runs. R03/R04 have their own acceptance after the common correction of evidence saving. R06/R07 are not hidden in a «one-line bugfix» and do not block the completion of the already ready narrow planner.

## R01. One owner of a new attempt; the final status after the process ends

**Board:** B05/B06, former F03/F04. **Files:** `Tests/ExperimentFixes/ExperimentEvidenceSink.cs`, its tests/callers, the external runner; concretely, add the writer `TranslationRequiredWholeTermOrdinaryPathTests` and the already marked `Learn07RollbackRunnerTests` to the existing registry of writers. For P56 the new run-subdirectory is useful, but static Lazy+File.WriteAllText does not give exclusive ownership.

Before setup/Train, obtain a run-local handle by atomic creation of an owner marker (`CreateNew` or an equivalent existing primitive). In the handle: run ID, source/dirty identity, project/filter/config, start, owner. Do not choose the directory on the basis of the absence of tracked files. A non-empty foreign/interrupted attempt is kept and yields a refusal or a separately assigned new address. The writers' paths are determined by one handle, not each by its own timestamp. The final receipt is not overwritten; progress has a separately defined sole writer and atomic update.

Separate scientific observations from the result of the test run. The test may write rows, the dose performed and a local decision, but not the actual exit of a process that has not yet finished. The external runner links the process handle, source/DLL identity, command, stdout/stderr, TRX, exact test IDs and the real terminal. Crash/abort/no-TRX/late assertion is INCOMPLETE/FAILED, even if the inner status was positive.

**Acceptance with Train=0:** two concurrent claims of one address — exactly one owner; two invocations of one process — different addresses; an untracked nonempty root is not considered free; the claim error occurs before the fake training callback; foreign frozen bytes do not change; late-fail after useful measurements gives a failed terminal; a killed child process without finally gives incomplete, not PASS. The mutation «ordinary WriteAllText instead of an exclusive final commit» must be detected. After this, one already assigned regression uses the same harness; repeating the whole set of scientific experiments is not required.

## R02. P50: usability must govern the result and the return code

**Board:** B14/F05. **Owner:** `experiments-v2/RP01-MICRO/P5001/attempt-0002/Program.cs`, the existing builder/writer of results. The previous source-level conclusion and the new recomputation of the healthy saved2/4→4/4 describe different boundaries; do not revoke the healthy historical experiment.

Compute the decision once: stages complete + mandatory guards clear → validity; then, only for valid, the evaluation of the hypothesis. Serialization and the process exit read the same decision object. Add a read-only replay mode of saved inputs in the same host/outcome path for checking without training; this is a future implementation, a ready CLI is not claimed.

**Acceptance:** the healthy fixture stays valid; a change of only main lessons8→9, an unknown step ID and a missing stage give invalid, a non-zero real exit and learner_calls=0 in replay. A change of only the serializer with the old exit0 does not pass. Do not call the endpoint gain monotonicity: either rename the field or, for the new requirement, check every transition and distinguish the series 2,4,1,4. Do not rewrite frozen attempt-0002; no new scientific Train is needed for these checks.

## R03. B01: connect the written helper to the ordinary consumer

**Files:** `27.TranslationDomain/TranslationTrainedUnits.cs::TryComposeFromPhraseMappings`, the ready `TranslationPhraseCompositionPlanner.PlanAdmissible`, `Tests/ExperimentFixes/TranslationPhraseAdmissionAlignmentTests.cs`.

In the allowed branch EN→RU, ≤8 normalized source tokens, without accepted word maps, call the ready PlanAdmissible. Use the current coverage/span conditions: non-empty parts/spans and coverage≥0.85, or spans≥2 together with phrase coverage≥0.50. The compatibility check target/direction after composition and the remaining fallbacks are kept. Do not move the target-dependent predicate inside the compressed DP without proof that the state is sufficient.

**Acceptance:** the existing wide-rejected and equal-coverage ProductPath tests already call `TranslationMachine.GetOrchestratorAsync().RunAsync` through `TranslateEnRuAsync`. Keep exactly this public facade: direct `ExecutorUnit.Execute` or the helper do not replace the stronger acceptance that already exists. Keep the remaining positive, ties, nonempty, normalization and 8/9 boundary checks from the already written class. Connect the accepted ordinary translation regression; record phrase/word/exact preemption, do not guess it. The reverse mutation of only PlanAdmissible→Plan must again bring down the two distinguishing product-path assertions. Do not change gold, confidence or the coverage threshold for the sake of this.

The memory-expense claim is closed by R09. Until there is a matched ordinary A/B, the resource admission must not be considered proven from the former component ratio. The correctness acceptance and the resource trade-off have separate fields.

## R04. B12-CW: the confirming neighbour belongs to the chosen flow

**File/method:** `42.ProjectWikiDomain/PromptFlowGroundingModel.TryGround`, the call on line 115 of the current pin. **Minimal form:** pass `best.FlowRef` as the third argument of the existing `FindNearestWithScore`. Keep the old two-argument API, ranking, query, finite/positive guards, the formula/thresholds and the already correct filter in FindLearnedPair. Do not replace the absence of the flow's own confirmation with a global fallback.

In the existing owner `Tests/OrchestrationPlanTests.cs`, add an addressed ordinary regression of the chosen invariant; do not duplicate the production algorithm in expected. Name the new proposed Fact `LearnedGrounding_ConfidenceWitnessBelongsToSelectedFlow`, and confirm the actual FQN with discovery before execution. Preparation and comparison of states are laid out in detail in the [confidence review](codex-flow-confidence-review.md).

Fixed pairs A=(FLOW-01,alpha,ALPHA_BODY_ONLY), B=(FLOW-02,beta,BETA_BODY_ONLY), separate PairIds. The query `beta FLOW-01` goes through the real classifier. On the original code, A-only gives Mode2, and A+B gives learnedA with confidence29/30. After the repair, both negative situations give the former Mode2; `alpha FLOW-01` and `beta FLOW-02` continue to output their own full payload. Compare RouteMode, FlowRef, literal body/title, warnings; do not present confidence as a calibrated probability.

**Proposed budget:** 2 single-element batches, 17 Generate, 2 Save, 5 Load; the exact breakdown is in the review. **Baseline order:** save S-A/S-AB and the observed outputs before the distinguishing failing assertion on the original code. Otherwise the expected failure deprives the candidate of its prepared checkpoint. After load, Train=0. The reverse mutation of only scoped→global again breaks the negative oracle. After the restoration, repeat negative+both positive. Additional regression classes have their own count of calls.

This step does not resolve the ambiguous active revision and does not prove the semantic relevance of all same-flow lessons. R06 separately links the witness with membership in the active revision. The historical FIX-IM is not revoked: it solved the source of the body and executed the former card correctly.

## R05. Correct the computable claims; accept the changed writers separately

| Owner | What to change | Distinguishing oracle |
|---|---|---|
| `P5201RejectedAnnotationAddressArmsTests` writer | Answer ceiling from the gold histogram and the same comparer; tense ceiling separately; keep cold as a separate field | Cold0 at ceiling2/4; gold3+1→3/4; allsame→4/4; empty explicitly invalid; a change of cold with the former gold does not change the ceiling |
| `P4901/src/FinitenessGovernedVerdict.cs::ComputeOverlap` | Three mutually exclusive groups exact pair / seen input,new target / unseen input relative to the TRAIN of the arm | Current EXAM cold2+1+1, warm4+0+0; a new label does not make the input new |
| P49 reporter / card 107 | The full panel and NEW_PROJECT_B/NEW_ONLY separately, with their own ceilings | 6/16→11/16; 6/8→7/8 only projectB; NEW_ONLY3/4 of both=ceiling3/4 |
| `P5801CorrectiveLessonCounterExampleArmsTests` | Actual main/arm setup, correction, readout counters and an external incomplete terminal | Main105TrainOnExample/56reads on the current healthy path; missing stage/early-fail do not become complete |
| `P4801WeightingCurriculumCeilingTests` budget/report | Count the additional real gradient-oracle TrainStep | 4800arm+1oracle=4801 main; full class separately |

Separate two jobs: the derived recomputation of saved rows has Train=0; the native acceptance of the changed runtime writer executes the assigned Facts with a separate actual ledger, including their training. For the historical correction, publish a new derived report with raw hashes and the version of the computation. Do not append fields to the old receipt as if they had been observed then. For the current producer, create new execution evidence from the assigned test if the runtime writer changes; the Python recomputation by itself does not execute it. The names of the current ceiling helper P58 and of the finite guards P48/P49 already exist — do not assign their creation again.

## R06. The active revision of the target, not an eternal ban imposed by old history

**Board:** B11/F08. **Owners:** PromptFlowGroundingModel, OrchestrationKnnStore, checkpoint contracts/OrchestrationPlanMachine, the existing `ExperimentBasedPromptFlowRetentionTests` and the tests of card 48. This is a kept open contract of the former plan, not a new entity implemented today.

A typed active revision links FlowRef/RevisionId/target/body/MemberPairIds. Input features are accumulated only inside the current compatible revision. History A stays history; B1 creates a new revision, and B2 of the same B merges only B features. Body selection and the confidence witness use its membership. Do not guess the «last» target by PairId, JSON order or file time.

Export/import carries weights, pairs and the active revision together, and checks the references and that the PairId payload is unchanged. For an old ambiguous A+B snapshot: an explicit ambiguity, without silently assigning an active target. Acceptance through the ordinary consumer checks B1/B2/B3 retention, the correct bodyB and competitorC, including restore; oldPairId-before-new and renaming IDs do not change the choice.

The former exact dose of one order is kept: 5 batches, 25readouts, 1Save/1Load; the reverse order is a separate identical run, together 10/50/2/2. New structural rejects have Train0. R04 uses two different flows without a change of revisions and does not spend this budget.

## R07. The correction uses the answer actually issued

**Board:** B10/F09. **Owners:** `TranslationMachine.InlineTranslationOrchestrator.RunAsync`, `TranslationCorrectionLearningAdapter`, the existing conditional `TrainStructuredBatchAsync`, publication/checkpoint state and `TranslationCorrectiveLearningTests`.

The producer creates the receipt from the actually issued successful flow result captured by request/state/version, direction/topic/receiver. Include the low-confidence/source-echo under correction; do not require a successful semantic verdict for the provenance of the answer. The linked verifier receipt certifies the check of the same actual. A caller-owned string «verified» does not replace provenance.

Order: authenticity+immutable payload → lookup of an already committed outcome → for a new delivery, a check of the captured state → conditional training with the old expectedStateVersion → atomic publish state+outcome. A repeat of an accepted receipt after the version has grown returns the former outcome without Train. A new stale receipt or a changed payload under the old key is rejected before mutation. This cannot be repaired with a single comparison rejected!=source: a lawful echo can also be the actual answer, and an invented third text can also be unequal.

**Acceptance:** true echo with a genuine receipt, a foreign request/direction/topic/receiver/state, a forged actual, a duplicate before/after a saved restore, a CAS loser. The existing training scenario 10 lessons/60flowcalls/8verifier/2Save/3Load keeps its scope; the new structural/commit probes have a separate ledger. A crash before the durable saving of state+outcome stays UNKNOWN_COMMIT_STATE; automatic retrain is forbidden. Do not declare an in-memory CAS exactly-once across an arbitrary crash.

## R08. Loss and gradient describe one function

**Board:** B04/F10. **File:** `35.ExperimentsV2/Core/ProbeNeuralNetwork.TrainStep`; the existing gradient tests and loss consumers.

Return a stable CE in the logit domain: `(maxLogit-targetLogit)+log(sum(exp(logits-maxLogit)))`. Move the clip needed for display into a separate diagnostic quantity. Do not zero the correct p−y gradient for the sake of matching the erroneous clipped loss.

**Acceptance:** logits[0,-20] give CE≈20.000000002, not 16.11809565; the saturated and the ordinary region, finite extremes, independent central finite differences over all trainable blocks away from the ReLU/argmax boundaries; assign dtype/tolerance before execution. One W2 oracle of P48 in the ordinary region does not close all blocks and saturation. Do not retroactively recompute the old loss raw as an observed new objective.

## R09. Prove the resource trade-off on the right path

**B13/F02, planner:** matched old/new ordinary caller, identical loaded state, panel, build/config, warmup and boundaries of the allocation/time counters, alternation of arms. Publish raw per-repeat values, the helper separately from the whole path. The formula overhead=(new−old)/old only on comparable windows. Caps10400/14300 relative to 9864/13552 are not a strict 5%; compute the integer limit by the declared rounding rule. The median does not guard against a regression in a minority of repeats; either name the limitation or define an additional tail/max criterion in advance.

**Wiki:** the accepted extraction of Featurize is kept. Its rollback mutation, which stayed green on quality, shows the absence of resource protection, not an error of the semantic acceptance. A resource claim needs its own counter/measurement of the called operation and identical data.

**B02/F11, epochs:** on WC01, updates2,2,2,1, then 14 zeros. Stop after the first complete zero-update epoch, keeping the maximum cap; do not hard-code «4 epochs» and do not derive runtime speed from the Python replay. Acceptance: the exact weights/predictions and presented/update counts of WC01, a fixture with a late zero-update, a fixture without a zero-update up to the cap, an explicit empty TRAIN contract. If the training loop gets shuffle, stochastic updates or a scheduler, recheck the argument about a repeatable unchanged state.

## R10. QA: exact class membership and fresh completeness of the run

**B08/F12:** `tools/test-batches/batches.tsv`, `Tests/TestSuiteBatchManifest.cs`, `TestSuiteBatchInventoryGuardTests`. For the 119 listed classes, assign semantic families and resource/serialization ownership. Check the positive route and the first-match of exactly one family against the actual discovery. Do not lump them into the weak baseline and do not cover them with a wide prefix for the sake of a green counter.

**B09:** the recursive fallback distinguishes an explicit synthetic mode without a solution from an existing unusable solution. With solution parsed0, a missing declared project and an unsupported entry: a diagnostic fail, not a search for foreign nested copies. The normal current solution branch and the already accepted 21-test fix are kept. malformed/foreign-copy fixtures do not need scientific Train.

**B07:** the historical full run has 13751passed, 501failed, 94not-executed recorded rows and an abort. 501 is not the current baseline; 501−21 must not be called the present 480. 342fail of one coordinator class is a triage group, not a proven single cause. Before a new full run, analyse its representative failures by stack/input/state; check the repairs on the final build. The full run, when assigned, matches the discovered test IDs with executed/skipped/failed/not-run and the actual terminal, not only with the sum of the TRX counters.

## Commands and the executor's output package

Not a single command below was executed in this audit. This is a sequence for an environment with the SDK; the project tests of the assigned repair may train their fixtures, so a separate actual ledger is mandatory.

```powershell
dotnet build Tests/LlmFromScratch.Tests.csproj -c Release
dotnet test Tests/LlmFromScratch.Tests.csproj -c Release --no-build --list-tests
dotnet test Tests/LlmFromScratch.Tests.csproj -c Release --no-build --filter "FullyQualifiedName~TranslationPhraseAdmissionAlignmentTests" --logger "trx;LogFileName=phrase-admission.trx" --results-directory <owned-new-run>/phrase
```

The remaining filters are filled with the exact discovered names of the owner of the corresponding repair. For R04, the new proposed Fact must first actually appear in discovery; the existing broad OrchestrationPlanTests is not included covertly in 17calls. The P50 replay command is published after its CLI is implemented, not invented now. `--no-build` is applied only after a successful build of the same source/dirty/config state.

The output of one repair: the problem in plain words; old/new source and DLL identity; scope; the real red/green and the reverse mutation with a named cause; a full inventory of the selected tests; commands/terminal/TRX; RowId input/expected/actual; the actual dose; what is closed and what remains. A red neighbouring test is first classified as product/fixture/contract/infrastructure; gold, Skip and threshold are not fitted to actual. Publication of code and publication of evidence are checked by readback separately.


---

## Applicability of the plan after A07 — 12 November 2026

The historical R03 above («connect the ready admissible planner») **was done and accepted in the assigned narrow scope** in `b64ba198`; at `f089a7d5` the connection was confirmed by reading the ordinary caller. R03 must not be executed again or used as a current blocker. The current new budgets `PlanAdmissible` already exist; the remaining memory work is the applicability of the card, the coverage of input sizes and a comparable ordinary path.

The [updated addressed plan](post-admission/codex-repair-plan.md) sets the current order and the negative cases. It keeps the unclosed R01/R02/R04–R10, clarifies the already existing launcher with exclusive capture, separates P58 corrected-item recall from the remaining literal Source; the independence of the holdout is not yet proven; it sets the cost of the **chosen class**, not only of the main Fact, and distinguishes confirmed old results from new audit recomputations. Old budgets, commands and observations stay historical and do not replace fresh discovery/the actual count of calls.


**Late reconciliation before publication:** in `f95a96b324ca59a97abf4a2a3e5c5efdc4e65f64` the common sink has already got the claim/occupied-check/single-shot write. The former description of the absence of these mechanisms refers to the old slice. [The exact delta and remainders](post-admission/codex-late-ownership-review.md) and [the current plan](post-admission/codex-repair-plan.md) keep the useful implementation and assign ordinary timing, closing, platform containment and the outer result.
