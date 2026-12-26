# Late reconciliation of the moving branch: B01 partly implemented, F02 repeated

11 November 2026. Source: **05caa77dc629d4801783f839f2011db06b1a92ac**, a merge with the parallel commits 730685af and **6a6628c4cd349805386552595374f0a2f51b658c**. The check is limited to the B01 changes and their resource justification. There is no new native run by the auditor.

**Later reconciliation 45cd22:** only the audit board was changed. The author has already acknowledged that the new decision about the expense relied on an incomparable denominator and requires matched A/B; B13=F02, B14=F05, B15=F07, B16=F13 and a correction of B03 were added. Therefore the analysis below covers the real repetition of the error in the source/card and does not claim that the author still denies it. Our current insertions keep this corrected position.

## 1. Current status of B01 — IN_PROGRESS

PlanAdmissible was added to [the planner](https://github.com/lubochka/llm_mvp_core/blob/05caa77dc629d4801783f839f2011db06b1a92ac/27.TranslationDomain/TranslationPhraseCompositionPlanner.cs). It keeps the best suffix for each **exact** number of spans, then applies the caller predicate to whole candidates. The former Plan is kept. [The ordinary caller](https://github.com/lubochka/llm_mvp_core/blob/05caa77dc629d4801783f839f2011db06b1a92ac/27.TranslationDomain/TranslationTrainedUnits.cs) still calls Plan; its blob matches the original 55cfd byte for byte.

The new algorithm matches the documented condition: the predicate depends on coverage/count/non-emptiness, is monotone in coverage at a fixed count and does not choose specific addresses/translations. The exact-count table keeps the needed alternatives for such a contract. An arbitrary Func predicate does not get a proof of completeness automatically.

This is a useful implemented layer of the repair. The three-category model 0/1/≥2 from the audit remains a possible optimization for the current predicate, **not a requirement to replace the exact-count helper**. The next step is to connect it to the genuine admission owner and check the ordinary path, the target compatibility/fallback and the price. The new formula in the helper does not by itself close the product wiring.

## 2. What the saved checks say

[The new class](https://github.com/lubochka/llm_mvp_core/blob/05caa77dc629d4801783f839f2011db06b1a92ac/Tests/ExperimentFixes/TranslationPhraseAdmissionAlignmentTests.cs) contains nine Facts. Two product-path cases call the genuine TrainStructuredBatchAsync and the orchestrator. [The saved run-after.log](https://github.com/lubochka/llm_mvp_core/blob/05caa77dc629d4801783f839f2011db06b1a92ac/artifacts/fbe/AUDIT-A07-PHRASE-ADMISSION/attempt-0001/run-after.log) reports BUILD_EXIT_CODE_3=0, **27 passed / 2 failed / 29 total**, TEST_EXIT_CODE_3=1.

The log shows by name two failures, ProductPath_EqualCoverageTie and ProductPath_WiderCoverageWouldBeRefused. For the first, expected «закрой пользователя окно сеанса» (close the user's session window), actual «панель окна сеанса пользователя» (panel of the user's session window). For the second, the actual text is cut off by xUnit itself; the full answer cannot be restored from this line. Consequently, a refusal of phrase-composition does not equal the absence of an answer from the whole product: another path can output a long unsuitable phrase.

27 passed is the overall result of the selected run, not 27 checks of the new class and not an independently confirmed list of all the individual helper PASS results. This is a saved native run by another executor; an auditor's build, its DLL identity and a repeated native acceptance are absent. The current DRAFT itself does not claim a completed acceptance either.

## 3. Repetition of F02: a component measurement is again called a product admission

[The allocation risk document](https://github.com/lubochka/llm_mvp_core/blob/05caa77dc629d4801783f839f2011db06b1a92ac/artifacts/fbe/AUDIT-A07-PHRASE-ADMISSION/attempt-0001/allocation-risk-before-wiring.md) and the new postscript of card 109 use the old 239 488 process bytes for the conclusion «3.3→4.4%, below 5%». At the same time, the receipts' own Boundary honestly says: only the planner arms were measured, the whole product was not measured again.

| Saved planner scenario | Plan | PlanAdmissible | Component delta |
|---|---:|---:|---:|
| Six direct calls | 7 232 B | 9 864 B | +2 632 B; +36.3938% |
| Dense, 8 tokens / 14 phrases | 3 792 B | 13 552 B | +9 760 B; +257.3840% |

Both receipts have seven identical repetitions; the medians matched the arrays. The six readings have lengths **3,2,2,1,8,9**; the nine-word string lies outside the ordinary product planner scope≤8. This is confirmed by the source of the test, not assumed from the name of the panel.

The arithmetic ((9248−1344)+(9864−7232))/239488≈4.3994% is reproducible. But the numerators and the former process/harness window are not a whole-product A/B pair of one current call. A lower bound and a mixed share do not turn into an upper bound. The claims «below 5%» and «margin of 0.6 percentage points» are therefore not confirmed by these data. The measured dense multiplier 3.574 is not a proven upper bound for the whole input domain either.

A separate admission for correcting an explicit logical error can be the ground of the decision. It must be named separately from the unproven percentage resource admission. The audit does not cancel the useful helper and does not change someone else's product code.

## 4. The new absolute caps are not an exact five percent limit

In the source, the checks require **admissibleMedian < cap**. Cap 10 400 relative to the new baseline 9 864 corresponds to a limit of +5.4339%; cap 14 300 relative to 13 552, to +5.5195%. They guard future growth of the new helper and do not prove its overhead against the former product.

Arithmetic counterexamples: 10 368<10 400 at a growth of +5.1095%; 14 240<14 300 at a growth of +5.0767%. Therefore the phrase «growth above five percent turns red; the band is not wider» is inaccurate. This is a calculation of the limit, not observed native mutations.

The first draft of our calculator used <=; before publication the comparison was corrected to the actual strict < and the result was recounted into a new output. Both chosen counterexamples are strictly below the caps, so the numerical conclusion did not change. [The current script](recompute_delta_allocations.py) and [the result](delta-allocation-recomputation.json) contain the source pin and the hashes of the two inputs.

## 5. How the next work was adjusted

1. §3.1 of the plan was moved to IN_PROGRESS: the helper exists, wiring/native acceptance remain. In the 14-step queue done=0, in-progress=1, remaining=13; this is a limited marking of this queue, not of the whole work of the project.
2. The cards P54 and 109 acknowledge the existing exact-count variant; a requirement of a mandatory rewrite into three categories is not introduced.
3. Card 109 explicitly separates the logical-fix admission, the current component A/B, a future regression of the helper and the not yet measured whole-product A/B.
4. After wiring, the resource checks must guard the path actually used. The former direct Plan guard does not become proof of the costs of PlanAdmissible merely because of the name of the test class.
5. The frozen 55cfd calculators were not silently re-pinned: they still check the former inputs. The late delta has its own source fingerprints and review.

The adjacent commit730685af about the whole-term ordinary path is preserved in the branch. Its full acceptance package is not certified by this limited delta review; it is not used to close other F/B items.

## 6. Grounds and independent check

[The late delta review](delta-b01-review.md) distinguishes the source, the author's saved native log and the new arithmetic recount. [The manifest of new sources](delta-source-manifest.json) records their bytes. The insertion into 109 was made on top of the merged blob88382e3f, preserving both the executor's work and the former addition d9fc.

After adding 109, this continuation changes **18 existing documents: 14 core cards/contracts, the core repair-plan and 3 planning setups**. The combined number of cards/contracts remains 24: the former 11 + the present 17 − four overlaps. The original bytes of all 18 are preserved.
