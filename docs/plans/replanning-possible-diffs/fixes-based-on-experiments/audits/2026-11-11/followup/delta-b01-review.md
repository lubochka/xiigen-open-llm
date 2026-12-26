# Independent narrow check of the late B01 — 11 November 2026

**Verdict:** `PASS` for the limited correction to the audit and the plan; the state of the product correction is **IN_PROGRESS, NOT ACCEPTED**. A correctly built candidate `PlanAdmissible` has already appeared in the branch, but the ordinary calling code still uses `Plan`. The saved run by another executor shows two red tests of the product path. No new positive native verdict was obtained here.

Checker: `/root/skills_scope`, `subagent_id_or_NONE=/root/skills_scope`. Scope: the late DRAFT `6a6628c4cd349805386552595374f0a2f51b658c` that became part of `05caa77dc629d4801783f839f2011db06b1a92ac`; the original large check remains tied to `55cfd9d00bbebdeae04da7c505b84d0b1cb9b747`. Read here: the new planner, the new test class, the needed sections of the unchanged caller, the terminal part of the saved log, the resource note, two JSON receipts, the new recount script and three late documentary insertions. This is not a repetition of the full audit.

`skill_load_status`: the current `audit-protocol`, `code-examination`, `experiment-design`, `test-integrity`, `test-failure-triage`, `human-readable-architecture-audit`, `human-communication-GLOSSARY` and contracts 45/46, previously read in full, were applied. AGENTS was read by its applicable sections, not as a whole; there is no new claim of a full load of all rules. New native tests, `Train`, `Predict`, `Flow`, `Load` were not run; production files, raw receipts and the other executor's attempt were not changed. Reading, Git blob reconciliation and an arithmetic recount of the saved JSON were performed.

## 1. Sources and integrity

All the listed sources were obtained through the GitHub connector exactly at `05caa77dc629d4801783f839f2011db06b1a92ac`; the SHAs from the response were reconciled with the Git blob SHA1 of the decoded bytes. For the resource note and the two receipts, byte-for-byte equality with the root files already saved in `delta/llm_mvp_core` was additionally checked.

| Source relative to the core root | Git blob SHA |
|---|---|
| `27.TranslationDomain/TranslationPhraseCompositionPlanner.cs` | `8e4485bfee6f5e443d89e950f3bf4661a51b1524` |
| `27.TranslationDomain/TranslationTrainedUnits.cs` | `a801d0c02cc61ab71fa9aa98ab2757498f0067c1` |
| `Tests/ExperimentFixes/TranslationPhraseAdmissionAlignmentTests.cs` | `e9c7183533c4be97f0745458b7b3ce98eacb500d` |
| `artifacts/fbe/AUDIT-A07-PHRASE-ADMISSION/attempt-0001/run-after.log` | `cb71f01943488180c31e18eed5fb76638ef315e6` |
| `artifacts/fbe/AUDIT-A07-PHRASE-ADMISSION/attempt-0001/allocation-risk-before-wiring.md` | `16bedbe21a85ce8e7f277db4632561e8b43c9f46` |
| `artifacts/fbe/AUDIT-A07-PHRASE-ADMISSION/attempt-0001/receipts/allocation-admissible-search-accepted-six-reading-panel.json` | `ba9376436504264632feb3e1723a90cc383a26ba` |
| `artifacts/fbe/AUDIT-A07-PHRASE-ADMISSION/attempt-0001/receipts/allocation-admissible-search-versus-single-answer-dense.json` | `be7943b852b7f62f0dc9750d319eed31d6186154` |

The caller at 05caa was additionally compared byte for byte with the local baseline55cfd: **it matches**. Therefore the absence of wiring is confirmed by the source of the revision currently under check, not only by the old report.

## 2. What is really implemented

In [the planner](https://github.com/lubochka/llm_mvp_core/blob/05caa77dc629d4801783f839f2011db06b1a92ac/27.TranslationDomain/TranslationPhraseCompositionPlanner.cs), lines 195–305 add `PlanAdmissible` next to the former `Plan`. The table `best[position, spans]` keeps the best suffix for **each exact number of phrases**. The zero row allows only skips; adding a phrase uses the suffix with `spans−1`; impossible states remain `null`. After the construction, the predicate is applied to the ready candidates `best[0, spans]`, then the best one is chosen by the former `IsBetter`: coverage descending, span count ascending, ordinal keys.

For the current check coverage/count this is a sufficient construction. At a fixed number of phrases, a less covering suffix cannot become admissible when the best one has already been rejected; adding a fixed prefix preserves the comparison of coverage and the ordinal order. Therefore keeping one best suffix per exact number of phrases does not lose a needed admissible alternative. This is a source-level argument, not a new native/exhaustive test.

The author explicitly recorded the limits of completeness in lines 172–194: the predicate reads only coverage, count and non-emptiness and is monotone in coverage at a fixed count. A condition on specific keys/targets or a non-monotone limit on coverage is not covered by this proof. There is no need to declare the helper missing or to require a replacement with 0/1/≥2 only for the sake of matching the former variant of the plan. The three-category variant can remain a separate optimization with its own proof.

In [the caller](https://github.com/lubochka/llm_mvp_core/blob/05caa77dc629d4801783f839f2011db06b1a92ac/27.TranslationDomain/TranslationTrainedUnits.cs), lines 1043–1063 still call `Plan`; lines 1095–1105 then apply coverage/count and the target-direction checks. The form of the test predicate in the new class (452–463) matches the coverage/count part inside the allowed domain, where accepted word mappings are absent and both coverage counters are equal. A proof of the helper is not a proof of the whole target-direction/fallback contract; these checks stay with the ordinary owner during wiring.

## 3. What the test class and the saved run show

The new class contains **9 `[Fact]`**. Two product tests (lines 97–139) each train three phrases through `TranslationMachine.TrainStructuredBatchAsync`, then go through `GetOrchestratorAsync` and `RunAsync` (682–702). This is not a substitution of the product path by a direct call of the new helper. Their expected strings distinguish the admissible plan of two short phrases from the former choice of a long phrase.

Five helper-level tests (143–268) include both counterexamples, the recording of the refusal of the former search, the case of no admissible plan and a comparison with the former algorithm under `predicate=true`. The last one iterates over five inputs × four memories; this is not an independent exhaustive enumeration of all partitions. The two remaining tests measure allocation.

In [the saved log](https://github.com/lubochka/llm_mvp_core/blob/05caa77dc629d4801783f839f2011db06b1a92ac/artifacts/fbe/AUDIT-A07-PHRASE-ADMISSION/attempt-0001/run-after.log), lines 1291–1318 record `BUILD_EXIT_CODE_3=0`, then **27 Passed / 2 Failed / 0 Skipped / 29 Total**, `TEST_EXIT_CODE_3=1`. Both FAILs named in it belong to the ordinary product path:

| Case | Test expectation | Actually printed in the saved log |
|---|---|---|
| EqualCoverageTie | «закрой пользователя окно сеанса» (close the user's session window) | «панель окна сеанса пользователя» (panel of the user's session window) |
| WiderCoverageWouldBeRefused | «закрой пользователя список панели» (close the user's panel list) | «окно сеанса пользователя со списком панел» (the user's session window with the list of panel…, cut off) with further shortening by xUnit itself |

The full second actual cannot be restored from this output. The log lists by name only the two FAILs and the overall result: it does not allow attributing all 27 green tests to the new class or presenting a by-name confirmation of every helper check. This is a receipt of another executor, not a native run performed by this audit, and not a separate proof that the build that was run is identical to the current HEAD.

Precision is needed in describing the symptom. The phrases of the new source «nobody gets an answer»/«there was no answer» refer to the refusal of the composition branch. The whole product returns a different answer. Caller391–431, after a refusal of phrase composition, allows the word-map/KNN continuation; the saved actual matches long learned answers. The log does not contain AdapterId, so the specific KNN branch cannot be declared separately measured merely from the answer string.

## 4. Allocation: the observations are usable, the conclusion about the whole product is not proven

The raw JSON were independently parsed and recounted. Each arm has exactly seven identical values; the saved medians match the series:

| Measured helper scenario | Old Plan | New PlanAdmissible | Increase | Component increase |
|---|---:|---:|---:|---:|
| Six direct calls | 7 232 | 9 864 | 2 632 | 36.393805% |
| Dense input, eight tokens | 3 792 | 13 552 | 9 760 | 257.383966% |

Test 370–436 and helpers529–570 measure direct synchronous calls on the current thread through `GC.GetAllocatedBytesForCurrentThread`. Inside the new six-string arm, the construction of the predicate for each string is counted; the outer delegate of the measuring instrument is created before the initial reading. Preparing the memory, training, the normalization of the ordinary caller and the whole orchestrator are not part of this window. The order of repetitions is always old→new after one warm-up of each arm; this is not a time benchmark and not an alternation of the order AB/BA.

The six lengths are **3,2,2,1,8,9** (379–387). The nine-word string is called directly in both helper arms, although caller1131–1134 routes it past the planner, which is limited to eight words. Consequently, this is a comparable helper panel, but not a measurement of the same set of actually called product branches. In the current scope1126–1143 there is also no limit of the memory to fourteen phrases; one chosen dense case does not prove a global upper bound of the expense for the whole domain.

The number 239488 in the new receipt is a historical context string, not a new whole-product observation. The arithmetic `(9248−1344)/239488 + (9864−7232)/239488 = 4,399385%` reproduces the mixed calculation, but a lower bound does not become an upper bound after adding a component from another window. The words «below five percent», «margin of 0.6 percentage points» and the decision about resource admission cannot be justified by these JSON files. A separate rule of admission for the repair of a logical error can remain an independent ground; it does not need to be backed by an unproven resource estimate.

The new caps guard future growth **from the new helper baseline**. Lines 347/416 use the strict `< cap`, not `<=`:

| Baseline | Cap | Increase limit of the cap | Example above 5% that passes the strict cap |
|---:|---:|---:|---:|
| 9 864 | 10 400 | 5,433901% | 10 368: +5,109489%, 10 368 < 10 400 |
| 13 552 | 14 300 | 5,519481% | 14 240: +5,076741%, 14 240 < 14 300 |

These are arithmetic examples of the limit, **not an executed native mutation**. Therefore the wording «a band of exactly five percent, not wider» is inaccurate. A rounded regression cap may honestly be called rounded; a contract of a strict limit requires the corresponding comparator. The 20-fold limit remains a separate coarse safeguard and does not prove five-percent conformance. Median checks do not guarantee the detection of a deterioration in a minority of repetitions.

## 5. Acceptance of the root's late corrections

Read: `late-b01-109.txt`, `late-b01-plan.txt`, `late-b01-p54.txt`, then the current insertion into 109 with the clarification of the strict comparator. The clarifications of the plan and of P54 are present in the current `root-card-additions.json`; they record **IN_PROGRESS**, keep the exact-count helper and assign the remaining ordinary wiring/acceptance. There is no longer an order to roll the helper back to three categories. The dated 109 withdraws the wrong interpretation of the denominator, distinguishes the cost of the component, the product delta and the future regression, and keeps the independent ground of the logical mending.

The new 109 is based on core05caa, base blob `88382e3f639719855ddc8898ba70e55a2068c9cc`. The checked file after the insertion has blob `6357325f97f5ae506d1ed8774c088f37b2b057c0`; extracting the insertion according to the manifest fully restores the former bytes. The insert hash and the blob of the new file were checked. The old text, including other people's claims, is preserved with an explicit later correction.

`recompute_delta_allocations.py` was read before the result was checked; it reconciles two pinned Git blobs, recounts the medians, checks that the inputs are unchanged and creates a new output exclusively. The numbers `delta-allocation-recomputation.json` were reconciled by an independent parse of the original series. During the review a small mismatch `witness <= cap` was found; the root changed it to `witness < cap`, and the corrected line 52 was re-read. For the two chosen witnesses the JSON result does not change, but the wording of the executable check now matches the native source. No new native run follows from this.

The late change increases the current package of existing documents from 17 to **18, including the repair-plan**: there are now 17 cards/contracts. Card 109 was already part of the previous package, so the total number of unique strengthened cards/contracts remains 24: the former 11 + the current 17 − an overlap of 4. The previous `final-followup-review.md` keeps its honest checkpoint of 17 files; this document adds a limited late check of the 18th file and of the new insertions without rewriting the history of that review.

## 6. What remains before product acceptance

1. Route the new helper through the current admission owner, keeping scope, target checks, exact memory and fallback. Do not carry the numbers 0.85/0.50 over into a second production owner.
2. Obtain the result of both ordinary counterexamples and of keeping the former refusal where an admissible plan really does not exist; separately prove sensitivity when the product caller is returned to the former choice. The present red saved tests are a useful starting point, but not a closed acceptance.
3. Measure the required resource domain over identical product states, routes and paired windows; the direct9-token helper call separately from the actual ordinary path. Reassign the old guards to the mechanism actually called; do not close this with a new helper cap against a different baseline.
4. Name the receipt status according to the actual terminal, link it to the source/build and do not declare the whole run green on the basis of local helper checks. The real saved run here has exit1.

## 7. Later movement of the board: the root's metadata

After this review, the root reported the next HEAD `45cd22eb4cd15ad75511ac8580d185775c965c06`. According to the comparison performed by the root, only `docs/plans/replanning-possible-diffs/claude-audit-board-2026-11-11.md` was changed and the product code stayed the same; the SHAs of the fifteen edited core base files matched. The board now adds the correspondences B13=F02, B14=F05, B15=F07, B16=F13, clarifies B03 and acknowledges that the denominator of the earlier new resource decision is not comparable. These are **metadata passed on by the root**, not an additional independent reading of the board by this subagent. All code/log/receipt facts of this report keep pin05caa; the error acknowledged by the author must not be described as still unacknowledged at the later 45cd HEAD.

**The limit of the conclusion:** the late documentation corrections are accepted in substance; no source-level defect was found in the new exact-count algorithm under the declared predicate. Product wiring, native acceptance and the current whole-product resource admission remain unclosed.
