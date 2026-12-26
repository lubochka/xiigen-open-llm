# Audit of the XIIGEN transfers — intermediate save 1

Date: 12 November 2026 (Asia/Jerusalem). Author: ChatGPT / GPT-6 Astra; documentary audit, DRAFT.
Request: check the execution of the transfers and experiments, prepare corrections and strengthen the existing cards; save finished parts with commits during the work.

## Pinned state

- Core: `dcb931773147267c8864a532351d22b4c351265b`, the branch `codex/dpo-implementation`.
- Planning: `405e7e5bcfc245c4f68980175e57912dfd108b96`, branch `llm_plan3`.
- Core main at the start: `f84c67418de8e58a07dc9dc640ee6632a9411a5b`; GitHub compare shows that main is an ancestor of the core under check (behind_by=0).
- The previous final audit `d9fc526b61a11312baefef5b1246064552bc4c85` is separated from the present state by six commits. The last saved followup `dcb9317` already takes the late helper into account. The former conclusions are not declared new findings.

## Remainder already checked: B01 / F01

In the current [TranslationPhraseCompositionPlanner.cs](https://github.com/lubochka/llm_mvp_core/blob/dcb931773147267c8864a532351d22b4c351265b/27.TranslationDomain/TranslationPhraseCompositionPlanner.cs) there is `PlanAdmissible` (blob `8e4485bfee6f5e443d89e950f3bf4661a51b1524`).
But [TranslationTrainedUnits.cs](https://github.com/lubochka/llm_mvp_core/blob/dcb931773147267c8864a532351d22b4c351265b/27.TranslationDomain/TranslationTrainedUnits.cs), line 1050, still calls `Plan` (blob `a801d0c02cc61ab71fa9aa98ab2757498f0067c1`).
New ordinary-path checks exist in `TranslationPhraseAdmissionAlignmentTests.cs`, lines 98 and 120. This confirms that a check of the target path exists, but not that it succeeds.

**Conclusion at this stage:** the helper is implemented; the ordinary consumer has not been switched yet. This is a re-confirmed open remainder, not a new full implementation or a new C# run.
The full analysis of the admission, the saved logs, complex branches and cost continues.

## Work of the current audit

1. Reconcile the current implementation and evidence with all of F01–F13 and the linked rows B01–B16.
2. Check the new numerical and behavioural claims from the last six commits, including FIX-P56, which the past limited delta review did not certify.
3. Recount the saved experimental data and check the correctness of the recounting programs themselves.
4. Refine the repair down to specific calls, counterexamples, negative checks and closing conditions.
5. Strengthen the existing cards in both repositories without changing the historical raw and without giving changes of documentation the status of implementation.
6. Publish the next parts and the result in separate commits, reading them back by their SHA.

## Sufficiency and limitations

The GitHub connector reads exact versions; an ordinary git clone is not authenticated. Publication will be an ordinary continuation of the named branches through the Git objects API with a check of the expected head; force-push is not used.
dotnet and pwsh are absent in the working environment. New native build/test/Train are not claimed. Available are a check of the sources, XML/JSON/log analysis, a recount with standard Python and a comparison of Git blobs.
One internal subagent independently checks the numerical evidence; product corrections are not performed within the request for an audit and a plan.
