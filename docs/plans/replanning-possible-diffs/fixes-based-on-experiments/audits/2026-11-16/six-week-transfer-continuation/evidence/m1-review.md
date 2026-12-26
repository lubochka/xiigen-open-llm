# Independent review of M1

## The result

**NEEDS_FIX: one targeted clarification of the future Wiki entry.** The other checked conclusions are accepted in the stated limited area. There is no request for a new ML experiment, a change of the product or an enlargement of the test programme.

Checker: `/root/audit_instructions_history`. Date: 16 November 2026. Ground: the current core sources `2227b2c99215c0b198101f8387eb216acafa6ce4`, the assembled M1 documents, the saved XML TRX. The check of 02/03 is independent of their authors. Section 01 was earlier prepared by this same checker; here only a consistency reconciliation was done for it, and it is not counted as an independent review of the checker's own content.

## The only mandatory clarification

`02-runtime-transfer-findings.md`, RUNTIME-02, the paragraph "The next narrow training transfer…" mixes two different classes in the description of the boundary. `ProjectWikiTrainingOrchestrator` holds `ProjectWikiRequestRouterUnit _router` (lines 12,29,45) and calls `_router.Route(prompt)` at 205. This class is a static router by expressions. The admission test creates another class: `ProjectWikiRequestRoutingUnit` without a snapshot, lines 1568–1584 of the test. Such a separate probe is not an observation of the admission inside the existing TrainingOrchestrator.

Required edit: explicitly name both classes and the current difference; mark the new entry that accepts an already chosen decision as a future implementation. It must bind the actual instance/state of the trainable admitting unit and keep the existing checks root/registry/continuation; it must not call the static `_router.Route(prompt)` again. Do not claim that such an overload already exists. This is a clarification of the task, not a separate accusation of an admission bypass that has already happened and not a reason to withdraw the accepted Wiki answering.

For the repeated check the changed paragraph and the new SHA256 are enough; re-reading the whole package anew or running models is not required.

## Confirmed conclusions

- **RUNTIME-01:** `LearnedPromptDomainDispatchFlow.BuildFlowResult` creates eight route metrics and empty EvidenceIds, and does not carry over the recipient's own metrics/evidence. `ProjectLocalWikiOrchestrator` really issues its own EvidenceIds; `TranslationRoutingFlow` issues direction/topic, `TranslationMachine` adds StateVersionMetricKey. The assistant correctly copies the already reduced result. `TranslationIssuedAnswerReceipt.FromOrdinaryIssuance` requires exactly the three lost fields. The document correctly limits the defect to a potential composition through dispatch and does not declare the present direct `TranslationOrdinaryConfirmationApplication` broken.
- **RUNTIME-02:** the actual recipient is built as `ProjectLocalWikiOrchestrator` of five real parts; RunAsync calls AskWithTraceAsync, not training. A separate `new ProjectWikiRequestRoutingUnit()` before/after does not prove a built-in check. The positive third connection is not devalued.
- **RUNTIME-03:** three catalog bindings do not prove a joint selector. WikiPrepareSelector uses a separate checkpoint with one lesson. The plan does not require a repeated research of generalization; it allows reuse of the state and, if that state is really absent, one fit of three published lessons.
- **F-EXP-01:** the builder creates `translated quality marker`; QualityVerifierUnit.Train does not write this form into the signature dictionary, but fills the marker dictionary. The signature reader applies the whole-word helper, the marker reader calls `Any(required => candidateText.Contains(required,...))`. The condition to keep Any is mandatory: Q60 teaches two acceptable alternatives. The candidate uncalmly is explicitly proposed as a new contract input, not presented as an observed result.
- **P56:** the original report was read, including main3/4→4/4, edge2/4→4/4, the signature-only restriction, the empty marker/concept memories and the admissibility of not ready only under the lexical contract. These limits are not extended retroactively.
- **F-EXP-02:** the current map of Q60 and the executed test diverge from the old entry of card 11. The document correctly keeps the historical price of N60 and the already accepted narrow 2/2, does not present it as the historical 4/4 and does not require a return to the large A/B.
- **XML results:** the Counters and UnitTestResult of all five TRX were read independently. Wiki7/7, assistant22/22, Wiki-domain89/89, translation101/101; Q602/2. For Q60 both names and the stdout were read: the omission was rejected, serenely was accepted, learned terms calmly/serenely. There are no new native runs.
- **History 01:** in evidence1251 records and 1251 unique SHAs. The mapping 1075+167+9 is correct, all_previous_present=true. The number of commits is separated from the number of transfers and of acquired capabilities.

## Size of the checks

The proposed checks are limited to concrete boundaries: 0Train for metadata/receipt/evidence, the existing Q60 fit3 rows with one added read, one deferred Wiki entry on the actual gate, minimal familiar requests for the common composition. No bit-for-bit comparisons of ML states, repeated large A/B, quality matrices or new criteria of generalization are assigned.

## Checked documents and SHA256

| File | SHA256 at the moment of the first review |
|---|---|
| `01-history-and-preserved-transfers.md` | `8db5ffe1c2c0acd0d6e6f7c405c6488229b1b35e2b66858668a5b047846810a5` |
| `02-runtime-transfer-findings.md` | `1168bbd242b59f9cf7d13992e2218e83cbe32a793645ee73e9715e37f0e53b46` |
| `03-verifier-consumer-findings.md` | `0176bd1f23bc28905e1b56546a2b7c2b63fa583448bb74b15bc470844093674e` |

Additional checked source: `42.ProjectWikiDomain/ProjectWikiRequestRouterUnit.cs` was read from the pinned SHA through GitHub; cache `agent_work/review/sources/42.ProjectWikiDomain/ProjectWikiRequestRouterUnit.cs`. The sources of the reports were not changed by this review; there were no deleted records.


## Repeated check of the corrected paragraph: result PASS

**REVIEW_ACCEPT / PASS in the stated scope of the documentary M1.** The corrected paragraph RUNTIME-02 (line 55) was read again: the two classes are named separately; the existing TrainingOrchestrator and its root/registry/continuation are kept; the new entry that accepts a decision is explicitly marked as missing and future; a real instance/state of the trainable admitting unit is required, and a repeat of `_router.Route(prompt)` is excluded. The only remark is closed.

01 and 03 did not change after the first reading; 02 was changed only in the discussed boundary of the task. The check does not mean native acceptance of the product. No new mandatory tests or ML experiments were added.

| File | SHA256 of the final checked version |
|---|---|
| `01-history-and-preserved-transfers.md` | `8db5ffe1c2c0acd0d6e6f7c405c6488229b1b35e2b66858668a5b047846810a5` |
| `02-runtime-transfer-findings.md` | `9ae0ac7628ea9a9a7fbc2f6751a93f401e23fc596e3a51b24697ccd2032c2872` |
| `03-verifier-consumer-findings.md` | `0176bd1f23bc28905e1b56546a2b7c2b63fa583448bb74b15bc470844093674e` |
