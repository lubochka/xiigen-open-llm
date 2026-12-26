# Transfers after the acceptance of A07: what was corrected and what remains

## The conclusion

**At core `f089a7d55d359ff103d0cdd9ddfb26eee346a16b`, the former finding «PlanAdmissible is not connected to the ordinary consumer» is outdated.** The acceptance `b64ba198f6939440bb7e03365648d3b128720f37` is confirmed by the current call and the saved named results. This work must not be returned to the start of the queue. Current remainders: proof of the resource of exactly the ordinary path; an extended acceptance of the new counterexamples, including restoration; a separate mixing-up of the owner of the confidence witness in routing.

This is a documentary audit with a performed independent Python recomputation and an analysis of the saved results. No new C# tests, native training, GeneratePlanAsync or checkpoint IO were run here. The numbers of the saved native runs are marked below as a repeated reading, not as our own run. The [script](codex-product-recheck.py) checks the Git blob SHA before and after the computation; the [result](codex-product-rechecked.json) keeps the sources, raw, computations and `native_runtime_executed=false`.

## 1. What could be confirmed after the fresh acceptance

In `TranslationTrainedUnits.cs:1043–1084`, the ordinary phrase assembly calls `PlanAdmissible`. The predicate calls `IsPhraseCompositionAdmissible`, and on lines 1116–1118 the same owner checks the ready answer. The thresholds of 85% or two phrases at 50% are kept. The scope stays EN_RU, no more than eight words and no accepted one-word translations (`1187–1207`). Therefore the overall coverage count and the phrase coverage inside the search are equal: the arguments of the predicate and of the later check are really comparable. [Source of the ordinary consumer](https://github.com/lubochka/llm_mvp_core/blob/f089a7d55d359ff103d0cdd9ddfb26eee346a16b/27.TranslationDomain/TranslationTrainedUnits.cs).

The new search keeps the best path for each **exact** number of phrases; the applied admission contract is monotonic in coverage at a fixed number of phrases. Completeness also depends on coverage being the first substantive comparison criterion and on the predicate not choosing by the content of translations/addresses. These limitations are written directly at the method and fit the current consumer. This is a check of the algorithmic preservation of the admissible plan, not proof of the meaning of the translation. [Planner](https://github.com/lubochka/llm_mvp_core/blob/f089a7d55d359ff103d0cdd9ddfb26eee346a16b/27.TranslationDomain/TranslationPhraseCompositionPlanner.cs).

The real `UnitTestResult` were rechecked, not only the final log line:

| Saved file A07/attempt-0001/results | Analysis of the content |
|---|---|
| `final-two-classes-named.trx` | 30 executed, 30 Passed: 20 in the coverage class and 10 in the admission class |
| `final-card-four-named.trx` | 4 executed, 4 Passed in TranslationDomainTests |
| `sensitivity-algorithm-mutation-named.trx` | 30 executed, 25 Passed, 5 Failed; the old coverage class stays 20/20 |

The five mutation failures are two `ProductPath_*` counterexamples and three `Planner_*` admission checks: a larger but forbidden coverage; equal coverage with a wrong preference for the number of phrases; an honest absence of an admissible plan. The names are kept in full in the JSON. [Raw results](https://github.com/lubochka/llm_mvp_core/tree/f089a7d55d359ff103d0cdd9ddfb26eee346a16b/artifacts/fbe/AUDIT-A07-PHRASE-ADMISSION/attempt-0001/results).

**New independent check.** For all 33 866 subsets of contiguous phrases on strings of 1–5 distinct words, an exhaustive search over all skip/phrase paths was compared with a separate Python projection of the present algorithm. Discrepancies: 0. The former rule with a single winner differs from the admissible optimum on 2 136 graphs, which gives an independent negative control. In addition, both named counterexamples of length 6 and 8 were recomputed. This is not C# execution, not a test of the translation text, not an estimate of time/memory and not an acceptance of the future optimization by categories «0/1/2+». The report does not include a claim that the present code already uses such an optimization.

## 2. Resource limit: new guards exist, the upper estimate of the scope is not proven

**Status: a current limited gap in the proof, without revoking the logical correction.** The new absolute checks already measure `PlanAdmissible`: 10 400 bytes on six direct reads and 14 300 on DenseEdges. The saved seven repeats give 7 232→9 864 and 3 792→13 552 bytes. This is +36.39% and +257.38% of the component. It must not be written that the new path has no resource guard at all. Nor must these component changes be turned into a measured regression of the whole product: there is no paired new ordinary measurement in these JSON files. [Checks and measurement windows](https://github.com/lubochka/llm_mvp_core/blob/f089a7d55d359ff103d0cdd9ddfb26eee346a16b/Tests/ExperimentFixes/TranslationPhraseAdmissionAlignmentTests.cs).

New concretization: the DenseEdges fixture contains 14 phrases, but an eight-word string has 36 contiguous non-empty phrases. Removing the eight one-word ones and the full eight-word one leaves 27 multi-word proper substrings of length 2–7, still more than 14. This structural counterexample does not depend on one-word edges and does not contain the full exact-source key. Its reachability through the real producer and the ordinary route has not yet been executed and must be checked before the cost is measured. The size of the whole phrase-map is not limited by the scope condition at all. Therefore «the densest allowed case» in the comment is too strong a description of the named fixture. It is wrong to derive the upper bound of the scope from the ratio 3.574 of this panel. This is proven by combinatorics and by reading the loops/guard; large memory allocations were not measured in native.

A separate, already known comparability problem is kept: the six direct calls have lengths 3, 2, 2, 1, 8, 9; the last one does not pass the ordinary scope ≤8. Moreover, the ordinary consumer can return an exact answer before the planner. Therefore the sum of the six helper calls is not equal to the corresponding section of six ordinary reads. The old denominator 239 488 and the mixed «share of about 3.3%» do not turn the current increase into a proven share below 5%.

**Addressed repair of the setup.** Card 109 got a dated priority section that keeps the acceptance of the connection, the existing guards and the old bytes. The next resource comparison requires one ordinary caller, identical states/windows, an actual-route row for each query, the length, the total memory size and the number of matching phrases. The density of matching phrases and the growth of extraneous memory are distinguished. The named dense control must reach the planner and not be intercepted by exact-source. A new native dose is assigned before execution; this edit does not start any new Train. The logical admission repair has an independent ground and must not be rejected only because the resource gain is unproven.

## 3. The limit of the current acceptance of the new counterexamples

**Status: an open remainder of the already acknowledged partial acceptance.** The two `ProductPath_*` tests on lines 98–140 really train three phrases each and get a literal final answer through the orchestrator. This is stronger than a direct test of the helper. However, these two bodies do not save and do not load the trained state. Four neighbouring Passed and the general old roundtrip do not prove the restoration of exactly the two new distinguishing counterexamples. The [current board](https://github.com/lubochka/llm_mvp_core/blob/f089a7d55d359ff103d0cdd9ddfb26eee346a16b/docs/plans/replanning-possible-diffs/claude-audit-board-2026-11-11.md) itself marks B01 as «partly accepted, remainder assigned».

The next limited package must explicitly separate: the already accepted wiring; an independent decision whether an optimization of the number of rows is needed; extended ordinary controls and restoration; the resource contract. The new negative after-load cases need the same public consumer and full literal outputs, not a coincidence of state counters. If the full snapshots of the past attempt are missing, they must not be declared reused on the basis of one receipt; the dose of their preparation should be assigned in advance. The ordinary positive example and the honest fallback are kept. The accepted original program need not be repeated in full for the sake of new report lines.

## 4. The confidence witness of another flow remains a separate defect

**Status: a current finding of the previous audit, independently confirmed on fresh source blobs; native UNRUN.** `PromptFlowGroundingModel.TryGround:115` searches for the nearest Mode1 pair globally. `FindLearnedPair:167`, by contrast, already correctly restricts the body to the chosen FlowRef. The A07 translation acceptance did not change this file. [Model](https://github.com/lubochka/llm_mvp_core/blob/f089a7d55d359ff103d0cdd9ddfb26eee346a16b/42.ProjectWikiDomain/PromptFlowGroundingModel.cs), [neighbour store](https://github.com/lubochka/llm_mvp_core/blob/f089a7d55d359ff103d0cdd9ddfb26eee346a16b/42.ProjectWikiDomain/OrchestrationKnnStore.cs).

Independent arithmetic with A/FLOW-01/alpha and B/FLOW-02/beta reproduces the known query `beta FLOW-01`. A is selected, its own similarity is 0; adding B gives a similarity of 1/3 from the other flow and confidence A = 29/30. The reverse order of lessons changes nothing. If the witness is restricted to the chosen route, a refusal remains; A's and B's own positive queries are kept. This is the value of a formula, not a probability of correctness.

The repair stays narrow: apply the existing FlowRef overload only in the confirming search of TryGround, keep ranking, query, positivity/finiteness, thresholds and the present body filter. Card 48 now binds three observations to one ordinary result: candidate; witness with PairId/FlowRef/score; body with PairId/FlowRef/full text. A correct body does not yet prove that the admission is lawful. Export/import really carry pairs and weights (`OrchestrationPlanMachine:363–417`, `PromptFlowGroundingModel:179–187`), but the static path does not replace native fresh-load acceptance. The former 2 batches /17 Generate /2 Save /5 Load stay the future budget; no hidden additional calls are assigned.

The same-flow filter does not by itself resolve the active revision. When card 15 introduces revisions, weights, witness and body must belong to one active group; this is not a reason to delete history or to mix two repairs by changing the common confidence threshold.

## 5. A checked hypothesis that did not become a finding

The historical allocation JSON files lack the algorithm-identity fields that the present test already writes. This is not proof of a bad build: `receipts/где-лежат-доказательства.txt` (where the evidence lies) explicitly keeps the initial observations and explains the redirection of new writes after the directory was put under Git. `algorithm-identity-change.md` names the new directory; the final log separately contains a fresh Release build and named TRX. The absence of the new fields in the saved old JSON was not used as a false acceptance error.

## Reproduction and the scope of changes

```bash
python codex-product-recheck.py --core /path/to/pinned/core --output /tmp/post-admission-new.json
```

The sources and five saved raw files of the named pin are required. The script refuses on a changed blob and on an existing output. In total, 7 source blobs and 5 raw blobs were checked; new native calls: 0. For the changed cards 109/48 a byte ledger is kept: insertions after the heading; removing the insertion exactly restores the original bytes, including line breaks. Production code, tests and historical raw were not changed. The architectural-decision-testing, three-level-verification, bug-to-tests, test-failure-triage and locked decisions that were read were used; a full independent reload of the large AGENTS/CLAUDE is not claimed by this sub-report.
