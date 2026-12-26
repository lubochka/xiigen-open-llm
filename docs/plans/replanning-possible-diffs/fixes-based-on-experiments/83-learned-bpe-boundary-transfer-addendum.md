# 83. The training boundary BPE → DPO: an addendum to FIX-PD, FIX-TS and FIX-SEP

<!-- EXECUTOR-CONTEXT-120:START -->
## The mandatory entry into the chosen transfer or owner section

[Contract 120](120-executor-context-and-test-repair-contract-2026-11-02.md) is mandatory: before a new audit/assignment read freshly and in full local/canonical AGENTS, CLAUDE, the 12 main skills and the additional experiment-design/test-integrity by role; restore truncations. The model is the default one without an override. This entry does not permit a run and does not change the data, budget, commands or the queue.

**Area:** this entry relates to each FIX/TEST/R/RF/C chosen below and to its own acceptance, and does not turn the whole file into one order. Do not reopen the already accepted parts; first reconcile the current source and the saved receipts of exactly the chosen owner.

**Applicable risks BPE/LEARN:** For BpeTokenizer.Train, separately requested/achieved/merges/reason and the real reader of the outcome; the lawful roundtrip is kept, the shortfall is not hidden. All nested and twin BPE fits are part of the full budget; a larger request does not prove a larger achieved vocab. Keep the assigned lesson/RowId and before→factor→after against the independent gold; margin/hash/update do not replace the correct answer. The positive control holds the earlier correct answer, the negative one shows a lost/unacquired row; gained/lost TRAIN and EXAM separately.

**What is expected from the tests:** this card's own data/positive/negative and the named ordinary caller have priority over the examples of 120. An example of another family does not add a fixture, Train or a new API. The full set of outer/nested Train/BPE/Grammar, readouts, restore and stages stays within the existing budget. A structural guard with Train0 is not declared new training.

**The order of the self-check:** source SHA + dirty bytes → named producer/caller/learner/state/consumer → own positive/negative witnesses → full outer/nested expense → assigned ordinary/restore/E2E checks. On a failure save input/expected/actual/stack + source/assembly SHA before restore; fixture/outdated contract/regression/infrastructure separately, gold/threshold/Skip do not cure an error. An assigned transfer/QA/repair includes the build, discovery, tests and the correction of a filter, fixture or expected value according to an independent contract; a repeated permission for this is not needed. Compare the mandatory names with discovery and the results of the same build, keeping the whole assigned coverage. Hand over to the author any unavailable source data, a disputed contract or the need for a new API/scientific experiment; do not replace them with a convenient analogue. With the current task for documents only, a run is not permitted. The terminal of the same handle, a report in Russian, STOP/NEXT are immediate; future checks remain UNRUN.
<!-- EXECUTOR-CONTEXT-120:END -->
<!-- POST102-AUDIT-2026-11-02:START -->
## The valid clarification after P102 — The boundary of the evaluated answer and the actual tokens

**Check `POST102-FIX-PD/TS/SEP`. WRONG.** A Decode of every BPE token or a repeated Encode of the text restores the actual sampled sequence and the response boundary.

**CORRECT.** The byte-span oracle remains independent of the per-token Decode; true sampled IDs, reencoded IDs and source bytes are different representations. The compatibility of the trained tokenizer, the assessment mask and the downstream reader must be explicit.

**Addressed acceptance.** Hold the learned boundary merge witness and check the actual assessed rows. For generation additionally check the canonical cap and the UTF-8 prefix/terminal policy in the real caller; do not introduce an ASCII whitelist. New training for the correction of the report is not required, the fit originally assigned to the transfer is kept.

Apply [the single context 40](../experimets/40-effective-executor-context-2026-11-02.md) and [the addressed plan 121](121-post102-addressed-repair-plan-2026-11-02.md): the current roles of the skills, one working evaluator, the ordinary consumer and the reaction to a test/report failure. This limits the conclusion and strengthens the acceptance; the original factor, dose, fixed panel and order are kept. A correction of the saved evidence is not a new PRIMARY, and the presence of this block does not allow a launch. The historical instructions below apply only in their original area; at a contradiction of the budget/factor an addressed decision is required before the execution.
<!-- POST102-AUDIT-2026-11-02:END -->


Date: 27 October 2026. **PLANNED / NOT_RUN.** The ground is the positive P07-PRIMARY-01/P0701, commit `797dfb5702c`, with the clarifications of [audit 82](82-positive-transfer-delta-audit-2026-10-27.md). This is an addressed strengthening of the existing transfer and of the tests, not a new FIX and not a permission to start the execution. The historical hosts/results are not edited.

## 1. What exactly is transferred

After one real BPE Train, P07 measured the preservation of 1 scored position in the separate product representation against 0 in the joint control representation. The behaviour of the product is right already. **What is added is an example with a learned merge at the boundary, an independent byte reference and a connected check of the actual target position in the product tests.** This is the first queue of protecting the logic of the measurement and the preparation of the training input; an increase of the quality of the LLM, resources and an improvement of the router are not claimed on the basis of P07.

| File | Future action | What exists already |
|---|---|---|
| `Tests/DpoExactPairMaterialTests.cs` | Strengthen `Segmentation_DoesNotMergeAcrossAssessedBoundaryOrAddSeparator` with the single trained set below; add a check of the target row and of the restored tokenizer | A real BPE Train and the check that there is no boundary merge exist already, 49–58 |
| `Tests/ExperimentFixes/TokenByteSpanOracle.cs` **planned** | Only a test helper: source UTF-8 gold + the lengths of byte[] from the canonical Vocab, without a per-token Decode | It is not declared an existing API |
| `Tests/ExperimentFixes/SupervisedResponseReadout.cs` **planned by owner 62** | Use the same helper when a diagnosis of the boundary is needed; check the actual IDs and the profile before the metrics/stop | All obligations of 62 are kept, including the unresolved boundary |
| `11.DPO/Models/DpoExactPairMaterial.cs` | Keep the private constructor, the snapshot and the separate Encode, the exact Match of the masks | A new runtime check of the sum of the mask alone is not assigned: P07 did not show a bypass of the existing guards |
| `01.Tokenizer/BpeTokenizer.cs` | Use the current Train/Save/Load; do not introduce a new format of the state or public access to the mutable Vocab | The canonical Save already contains Base64 of the bytes of the tokens |

All paths are from the root `C:/Projects/llm_mvp_core`. The owner of the implementation of the test is [22/FIX-PD](22-dpo-valid-length.md). [28/FIX-TS](28-dpo-tokenizer-snapshot.md) and [62/FIX-SEP](62-supervised-framing-and-learning-readout.md) refer to **the same receipt**, and do not launch one more copy of the program.

## 2. The exact training set, the states and the domains

The unit that is really trained is the native BPE merge table. A new tokenizer before Train; record the initial state/hash and the IDs for `ab`,`a`,`b` (3Encode). Do not call the exact materialization on the uninitialised before: its Decode is still empty, this is not a suitable donor.

One `BpeTokenizer.Train("ab ab ab ab",257)`. Check the single merge(97,98)→256, vocab257, the non-zero acquisition merge0→1. If this is not fulfilled: `INVALID_LEARNING_FIXTURE`, without picking another corpus/dose. After the training save one frozen snapshot and reuse it for all rows of A/B. No neural model/LoRA/optimizer/RNG are created: the test concerns the trained preparation of data for the real DPO consumer, and not the quality of neural answers.

| Row | Prompt | Chosen | Rejected | Independent gold after Train |
|---|---|---|---|---|
| Main P07 | `a` | `b` | `c` | Segmented chosen `[97,98]`, rejected `[97,99]`; response mask `[0,1]`; joint chosen `[256]` has no separate next-token answer |
| ASCII control | `x` | `y` | `z` | Segmented `[120,121]`/`[120,122]`,mask`[0,1]`; joint does not cross the boundary |
| RU byte control | `а` | `б` | `в` | UTF-8 prompt`[208,176]`,chosen`[208,177]`,rejected`[208,178]`; response mask`[0,0,1,1]` |
| HE byte control | `א` | `ב` | `ג` | UTF-8 prompt`[215,144]`,chosen`[215,145]`,rejected`[215,146]`; response mask`[0,0,1,1]` |

The RU/HE rows are **new protective cases**, not performed yet and not proof of the quality of translation/grammar. The common topic is the boundary of the training material; these rows do not teach the subject topics of different domains. The only training of BPE remains the original ASCII TRAIN, in order to reveal separately an error of per-token UTF-8 decoding on byte IDs that are not merged yet.

The data are taken from the literal table and from the saved [gold](../../../../experiments-v2/RP01-MICRO/P0701/results/attempt-0001/gold-oracle.json), [trained state](../../../../experiments-v2/RP01-MICRO/P0701/results/attempt-0001/tokenizer-trained-state.json), [untrained state](../../../../experiments-v2/RP01-MICRO/P0701/results/attempt-0001/tokenizer-untrained-state.json). Do not change the files of the experiment. The future output: `artifacts/fbe/FIX-PD/P07-boundary/attempt-0001/`, in it `tokenizer-before.json`, `tokenizer-trained-state.json`, `manifest.json`, `rows.json`, `report.md`. Do not overwrite an existing attempt: choose the first free `attempt-NNNN`, record the path once, do not delete the former one.

The manifest records the TRAIN literal/hash, the tokenizer hash, Vocab/merge, the profiles `prompt-response-segments-no-separator-v2` and the diagnostic joint, the expected byte spans, the git HEAD, the command, the actual counters. For the next owners restore this snapshot and receipt; an absence/incompatibility is an explicit refusal of the consumer, and not a hidden repetition of the training.

## 3. The checks of one receipt and the causal link with the training

1. Before/after Train confirm the changed table and the merge that appeared. The state is not created by hand from a list of ready merges. A/B read one learned snapshot.
2. For every row obtain B through the existing test helper `Batch` as a real `DpoExactPairMaterial.CreateBatch`; A is only the diagnostic `Encode(prompt+chosen)`/`Encode(prompt+rejected)`. Do not send A into training, do not forge the admission and do not weaken the production input.
3. Gold is the original UTF-8 bytes/the range of the answer from the literal table. Take the byte lengths of the tokens from the Base64 Vocab snapshot. The sum of the lengths must equal the original length, the restored token bytes must equal the original text. A separate `Decode([id])` is not used for the length: an incomplete UTF-8 byte can become U+FFFD. Leave the match of the Decode of the whole row as an additional, insufficient condition.
4. For native B check the **exact** IDs, PromptLength, ChosenLength, RejectedLength, response masks, source spans and target count. For a token position j where responseMask[j]=1, the training target is IDs[j], the row of the logits is j−1; j≥1. For the ASCII pair the only target is `(row0,token98)`; for RU chosen it is `(row1,token208),(row2,token177)`. Obtain the indices from the independent gold bytes, and not from the returned masks.
5. Connect the existing native score helper `Score(...,sum:true)` of the test class with a deterministic tensor logitsV257: all are 0, the expected target in the expected row has the value 1. The independent sum for ntargets equals `n*(1−log(exp(1)+256))`. Check with tolerance1e−5; there is no Forward/Generate and there is no invented accuracy. The existing finite-difference test remains a separate check of the derivative, it is not rewritten to fit the new code.
6. Check that joint chosen `[256]` in the main case gives 0 clean response targets and is therefore **unsuitable for response-score/stop**. It must not be recorded as a right empty answer, and the problem row must not be removed from the denominator. Native B has 1target, the controls 1/2/2; this is a qualification of the learned input, and not a requirement that a random LLM answer rightly.
7. One native Save/Load of this learned tokenizer. Materialize the four B pairs again; the IDs, masks, spans, hashes match. There is no repeated Train. The restored result is used by 28/62, not three different fixtures.

A mathematical expectation does not replace a result: before the launch all new asserts are `NOT_RUN`. The old ASCII P07 is confirmed only within its own scope. The unconfirmed RU/HE numbers are not entered into the table of the measured improvement.

## 4. How to handle failing tests

In this session the failures **were not launched and are not established**. First one baseline of the existing selector, after the edit one rerun. Save the names/expected values of the original `Masks_IncludeFirstAndLastResponseExcludePromptAndRightPadding`, `ResponseSumAndBackward_MatchIndependentFiniteDifferencesWithPromptAndPaddingExcluded` and `Commitment_IsStableAndBindsRawSegmentsAdmissionAndTokenizer`.

If an expected ID/a mask has changed, reconcile the frozen tokenizer and the framing, do not rewrite gold to fit actual. If the old test continues to compare only Decode, add byte/target assertions instead of removing the old condition. If the new oracle does not agree on RU/HE, repair the test helper, do not change the native tokenizer and do not consider the row "unsupported". A change of the product is admissible only on the basis of a separately proven defect and an assignment; this plan did not establish such a defect.

## 5. E2E prompt→domain→model and the preservation of the boundaries

In the existing training E2E [20](20-prompt-domain-e2e.md) / [74](74-knn-domain-constructor-transfer.md) pass on the connected identity from the domain profile that is chosen already: model/checkpoint, tokenizer hash, framing version and functions catalogue version. The new diagnostics receives the **real tokenizer of the chosen model**, and not a global default or an artifact of the neighbouring domain. Check on the materials that are obtained already that after restore the identity and the response target map are the former ones; these are additional assertions of the existing run, not a new budget of calls.

For a KNN-only profile that does not consume the BPE/DPO carrier this check does not apply: do not add another owner's tokenizer to it for the sake of a tick. An unknown/ambiguous route keeps the refusal without creating another model; the full configured restore of KNN remains open in 74/80. P07 does **not** prove that the router is trained, the quality of the domain functions or the choice of the RU/HE routes. These are admitted only by their own KDR evidence and native training E2E.

## 6. The command, the budget and the prompt for the executor

After a separate order for the implementation, from `C:/Projects/llm_mvp_core`:

```powershell
dotnet test Tests/LlmFromScratch.Tests.csproj -c Release --filter "FullyQualifiedName~DpoExactPairMaterialTests.Segmentation_DoesNotMergeAcrossAssessedBoundaryOrAddSeparator|FullyQualifiedName~DpoExactPairMaterialTests.Masks_IncludeFirstAndLastResponseExcludePromptAndRightPadding|FullyQualifiedName~DpoExactPairMaterialTests.ResponseSumAndBackward_MatchIndependentFiniteDifferencesWithPromptAndPaddingExcluded|FullyQualifiedName~DpoExactPairMaterialTests.Commitment_IsStableAndBindsRawSegmentsAdmissionAndTokenizer" --logger "trx;LogFileName=boundary.trx" --results-directory artifacts/fbe/FIX-PD/P07-boundary/attempt-0001/tests
```

For the baseline use a separate subfolder `baseline`/the name `baseline.trx`; for the rerun, `tests`/`boundary.trx`, with the chosen free attempt. 0discovered is not PASS. The command is prepared, it was not performed now.

**The new connected set for one launch:** 1 Train; 8 exact materializations (4 after Train + 4 after Load); a maximum of 35 Encode (3 before + 12 native + 8 joint + 12 native after Load); 0 neural updates, 0 model Forward, 0 Generate, 0 teacher calls. Count the internal Encode separately from the source, if they are not instrumented. Take the Save/Load of the internal snapshots into account separately from the single external restore as well; do not present them as 0. Score on artificial logits is an algebraic check, not a model Forward. One before/after output, one Russian report. The old companion tests and the baseline have their own actual Train/Encode and are not hidden in the budget of the new set. The limit of one build is 600s, of the new set 120s; a timeout means a terminal partial with the same handle, without raising the dose or a hidden retry.

**Prompt:** the full fresh entry is C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/120-executor-context-and-test-repair-contract-2026-11-02.md (§1), the roles are C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/experimets/40-effective-executor-context-2026-11-02.md (§2), the self-check is C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/experimets/codex-42-postmerge-executor-checks-2026-11-02.md. The full card is C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/83-learned-bpe-boundary-transfer-addendum.md; the list of skills below supplements it. The documentary order does not permit the execution of the command below; the model of the current session by default; AGENTS/CLAUDE and the skills `architect-behavior-classifier-SKILL.md`, `planning-session-startup-SKILL.md`, `plan-review-SKILL.md`, `generated-code-review-SKILL.md`, `prompt-patch-authoring-SKILL.md`, `output-readability-gate-SKILL.md` are mandatory, and also `human-communication-GLOSSARY.md` from `C:/Projects/llm_mvp_core/docs/skills`. Read 82 and 83 completely, then the existing tests/source according to the table. The work is limited to the assigned future test/helper changes, without the old hosts/results. The report is in Russian: what was trained; the exact before/after; A/B for every row; all deteriorations/what is not measured; the counters; restore; diff; the checks that are not closed.

WRONG: "Decode matched, the training is corrected"; "P07 proved the absence of guards"; "both have 0target, therefore parityPASS"; "the norm will solve the sign problem of P06"; "all domains became better". CORRECT: 1BPETrain, the saved merge, the byte gold, non-zero native targets, exact masks/shift, one common snapshot; RU/HE are NOT_RUN before the launch. Any measured useful improvement is recognised on its own metric/domain, all deteriorations are shown next to it; the accuracy of the LLM is not obligatory for a gain in the preparation of the input.

Wait for the original live operation by the regular wait of the same handle in portions of ≤60s; do not end the turn instead of waiting, do not launch a polling loop or a second copy. **A direct STOP/NEXT immediately ends the former task, including the report/commit/cleanup.** After a regular terminal result the continuation is determined by the live index and by a direct assignment of the user; this card does not permit getting stuck on the old experiment or extending the program.
