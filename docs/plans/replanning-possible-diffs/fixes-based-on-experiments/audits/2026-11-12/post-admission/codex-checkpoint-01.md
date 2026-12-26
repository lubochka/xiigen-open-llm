# Continuation of the audit after the acceptance of phrase admission — checkpoint 1

Date: 12 November 2026, Asia/Jerusalem. Publication class: **intermediate audit**, not the acceptance of a product repair.

## Result already established

**The former finding «the admissible phrase plan is written, but the ordinary consumer does not call it» is outdated.** At the checked slice `f089a7d55d359ff103d0cdd9ddfb26eee346a16b`, the ordinary translation branch calls `TranslationPhraseCompositionPlanner.PlanAdmissible` and passes to it the current admission rule. The old connection work must not be repeated. The next audit must keep the accepted scope and check the remaining limits of the evidence.

This is the first publication under the current request of the owner. The remaining conclusions, the correction plan and the strengthening of the current cards will be added after the subject check. The intermediate publication keeps the substantive result until the audit is completed.

## Checked sources

| Repository | Branch | Recorded slice |
|---|---|---|
| `lubochka/llm_mvp_core` | `codex/dpo-implementation` | `f089a7d55d359ff103d0cdd9ddfb26eee346a16b` |
| `lubochka/xiigen-planning` | `llm_plan3` | `60a43da35df6452299134e1827014d6dc06e97e0` |

Core keeps the acceptance `b64ba198f6939440bb7e03365648d3b128720f37` and the later board/journal entry `f089a7d5`. The old reports `audits/2026-11-12/codex-audit.md` and `codex-repair-plan.md` describe an earlier state. They are kept as history; whether each conclusion is still current is checked separately.

## What is checked directly

### 1. The working call is already corrected

Source: [`TranslationTrainedUnits.cs`, lines 1059–1073](https://github.com/lubochka/llm_mvp_core/blob/f089a7d55d359ff103d0cdd9ddfb26eee346a16b/27.TranslationDomain/TranslationTrainedUnits.cs#L1059-L1073).

> `var plan = TranslationPhraseCompositionPlanner.PlanAdmissible(`

Further, `candidate => IsPhraseCompositionAdmissible(...)` is passed to the search. The admission threshold is not copied as a number into the new call; the same owner of the rule is used. This is a static check of the actual caller on the current slice. The saved acceptance and its results are checked by a separate package; no new native run is declared by this reading.

### 2. The new search already has its own memory checks

Source: [`TranslationPhraseAdmissionAlignmentTests.cs`, lines 313–330 and 448–465](https://github.com/lubochka/llm_mvp_core/blob/f089a7d55d359ff103d0cdd9ddfb26eee346a16b/Tests/ExperimentFixes/TranslationPhraseAdmissionAlignmentTests.cs#L313-L330).

Current limits: **14 300 bytes** for the dense example and **10 400 bytes** for the panel of the accepted transfer; in addition there is a coarse relative safeguard. Therefore the wording «the new path is not guarded on memory at all» is wrong.

The remainder is narrower: the former budgets of the card check the method `Plan`, which this product branch no longer calls. The new checks measure a component, and their own receipt explicitly separates this from a repeated measurement of the whole product read. What is needed is a transfer of the applicable expectations to the new algorithm and a comparable measurement of the ordinary path; arithmetic with the former denominator does not prove the five-percent limit.

### 3. The current documents need a reconciliation of statuses

The former `codex-audit.md` begins its conclusion with «the planner is not yet connected» and assigns the connection in R03. The historical truth of this text is not revoked; after the accepted publication, this item must no longer be handed to the executor as remaining work. A dated clarification must name the closed part and separately keep the uncovered extensions: state categories, additional material/dose and a comparable product expense. The acceptance of one piece does not close these additional requirements automatically.

## Ongoing check

1. Independently compare the saved positive, negative and restored results of the accepted phrase admission; check their exact scope.
2. Check the exclusive ownership of an unpublished attempt and a truthful external result of the run. This is the already assigned next priority of the board.
3. Recompute the experimental observations, compare the current measuring instruments with the saved attempts and separate new defects from known remainders.
4. Deepen the current cards with addressed acceptance conditions: a concrete negative example, the observed output, the source of evidence, the price and the limit of the conclusion.

Production code and the old raw measurements are not changed at this checkpoint. The check environment has Python; `dotnet` and `pwsh` were not found. Therefore the new analytical recomputations will be called recomputations, and the saved C# results a check of already published evidence.

## How the work is saved

Publication is made to the branch named by the owner through a new commit on top of the checked parent and an update of the reference with a check of the expected SHA, without a forced overwrite. The next publications will keep the intermediate subject packages and the card changes; the final report will link the actual commit SHAs.
