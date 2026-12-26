# Independent check of the audit continuation — result

Date: 11 November 2026. Checker: `/root/skills_scope`.

**Verdict: PASS for the checked documentary continuation after the repair of the remarks R1–R5.** The numerical checkpoint was reproduced. The gaps found about concurrent duplicates, authority/restore receipts, a repeated PairId, the P49 example and assert that can be disabled were removed in the design before hand-over; the changed wordings were read again. This PASS refers to the calculations and the concreteness of the plan. Product implementation, native execution and the full suite are not accepted by this.

The final `followup/02-audit-and-repair-addendum.md` was read separately; no substantial overstatement of the strength of the numerical/source/receipt proof was found in it. The full link and publication check of the whole package remains an action of the parent before commit/push.

## Closing of the remarks and the limit of independence

| Remark | What was read after the correction | Result |
|---|---|---|
| R1: Python optimization switches off assert | In `main`, before parser/output, there is an explicit refusal when `not __debug__`. Removing only the two added lines gives the original SHA256 of the script: the numerical body is unchanged. | Closed at checker level. The separate `-O` run was done by the parent; I did not run it again. |
| R2: concurrent duplicate/an unsuccessful already paid delivery | Card 106 and the priority clarification of the repair-plan require an atomic claim before Train, a canonical fingerprint, shared task/IN_PROGRESS, terminal `REJECTED_BEFORE_TRAIN`/`FAILED_AFTER_TRAIN`/`UNKNOWN_COMMIT_STATE`/`COMMITTED`. A CAS failure after Train does not release the key for a new dose. | Closed at design level; the absence of a second physical Train is checked with a counter. |
| R3: receipt authority and restore | A server-owned immutable issued/verification registry at TranslationMachine, opaque IDs and canonical lookup were chosen. The same checkpoint carries authoritative records for committed keys; import checks links/payload before atomic publication. Arbitrary caller JSON does not create authority; an unknown receipt gives Train=0. | Closed at design level; crash-before-durable-save remains outside the guarantee. |
| R4: PairId/body/weights/import | Cards 15/48 and the repair-plan forbid a changed payload for an already existing PairId before mutation. An exact duplicate is idempotent. Import checks the whole revision/pairs/weights link and keeps the former state on refusal. The phrase about a «changed ID» was corrected to a repeat of an ID with a changed payload. | Closed at design level; an ordinary new lesson/revision identity is not forbidden. |
| R5: non-existent P49 example | The priority dated correction uses the actual e-t1=(0,1) and new-only 0→3; the former text is explicitly withdrawn, the historical bytes are preserved. | Closed in the plan and in P49. |

**Budget of 106:** two adapter deliveries use one of the two already assigned corrective doses in the original 8+2; the second delivery does not add flow/verifier/Train calls. The failure-after-Train infrastructure scenario explicitly has counting trainer calls=1 and real learner calls=0. If a native Unit failure path is required separately, it gets its own dose declared in advance. This concretely excludes a hidden eleventh lesson.

All 12 insertions of the parent were read in full: 20/32/48/P49/P50/P54/15/106/repair-plan and planning28/29/60-01. The five insertions 03/04/P48/P52/P58 were written by me under a separate order, so I do not call my own check of them independent: the parent reported direct reading and acceptance; its clarifications about «arms» and the difference between TRAIN acquisition/a zero A/B consumer effect were put in. In P58, a usable zero A/B effect remains VALID with a negative scientific outcome.

For all 17 changed existing files it was checked that removing exactly the dated insertion restores the baseline bytes and the Git blob SHA1. Source code/tests/raw were not changed. The giant former cards were not re-read in full for the sake of an insertion: the new blocks, the relevant former contracts and the preservation of the rest of the text were checked.

The count of documents was recomputed from the first table of the former `card-strengthening.md` and the new manifests: 11 former existing cards/contracts + 16 current − 3 overlaps (core 15/106, planning 60-01) = **24 unique cards/contracts**. The separate repair-plan gives 25 existing changed documents in the union. The new audit supplements are not included in this number.

The count of inputs was also checked independently: 9 product + 50 evidence − 1 common P52 source = **58 unique files**; the hash of the common source matched. This is the volume of checked inputs, not the number of scientific experiments.

## Checked materials

Read in full: `followup/recompute_product_measurements.py`, `source-manifest.json`, `product-recomputation.json`, `01-checkpoint-evidence.md` from `publish/llm_mvp_core` (the control publication `0b2cca56`), and also `repair-plan.md` and `acceptance-contract.md` from `current/llm_mvp_core/.../audits/2026-11-11/`. In addition, limited sections of the current sources on which they rely were read. The full audit of the repository was not repeated, and .NET/PowerShell or models were not run.

| File at the start of the review | SHA256 |
|---|---|
| `recompute_product_measurements.py` | `c0a7096b13997fe6c4750af3b1860855a9a213cac3d6cb2a86cb67757b72055b` |
| `source-manifest.json` | `53adb7a3bdb672747943f6fdeeff8b2a7c08bb8301f5a1b6d08fc1c72553592e` |
| `product-recomputation.json` | `861ecd3fce9f8a64fe9f237c42aae0b0631916aa8719d506c21ad05746388297` |
| `01-checkpoint-evidence.md` | `e8dd5ae6d4eca93b57e67f1dd2e33459741e2248b80b8a6fc4ba053c597c144b` |
| `repair-plan.md` | `f4c51e4d3bec4827786771ccb4b39e877f4ae0167184ec2e41bc750712cdd897` |
| `acceptance-contract.md` | `f7f1552e36490073958db8217c77e1af135c1180ae658e587cdafa97301759aa` |

## Calculations: confirmed

The script, after being read, was run with `--core repos/llm_mvp_core --output audit_work/review-product-recomputation.json`. Exit 0; the new JSON **matched byte for byte** the published `product-recomputation.json`, including the nine source fingerprints and `inputs_unchanged=true`. This is a repetition of the calculation, not an independent execution of C#.

- The DP candidate and a separate exhaustive subsets oracle agree on 33 866 synthetic graphs for lengths 1–5. The sum was checked separately: 2+8+64+1024+32768. The two counterexamples of 8/6 words correctly reproduce the loss of an admissible alternative plan. The bound of three categories is justified for the coverage/span predicate and the common canonical-prefix order. The limitations about the tokenizer, target compatibility, the facade, resources and the absence of an exhaustive check of lengths 6–8 are explicitly kept.
- The Wiki replay matches the Train, Score and Featurize that were read, on the pinned ASCII corpus: single-object order of features, 18 epochs, learning rate 0.14, first maximum. In addition, the form of the snapshot was independently checked: 15 labels, 264 feature vectors of length 15, 15 biases, 3 975 finite doubles in total. The result of 7 updates in 4 active and 14 empty epochs is confirmed; there is no carry-over of the number 4 or 7 into a general early-stop.
- P49: the actual FrozenPair/PanelRow were parsed. Warm+new has input/pair overlap 4/4; new-only has input3/4, exact pair2/4, one familiar input/new target and one input unseen. A constant answer gives a maximum of 2/4; a function of the input token alone gives 3/4.
- P52: the ASCII gold gives answer ceiling2/4 and tense ceiling2/4; the saved attempt2 JSON has the field ceiling0. The field of the source and the correct recount are not mixed.
- Loss: at target logit−20 the clipped objective is constant in the neighbourhood, its central difference is 0; CE derivative≈−1, p−y≈−1. This is a scalar counterexample, not a fresh gradient test of a neural network.

**Remark R1, WRITE-TIME for the reproducible checker:** the candidate/oracle, bit-exact and input-unchanged checks use `assert`; Python `-O` disables them, but the fields `candidate_mismatches=0`, `bit_exact=true`, `PASS_ANALYTICAL_MODEL` remain. The mandatory SHA mismatch check uses an explicit raise and does not suffer from this. Required: a refusal when `not __debug__`, or explicit runtime guards. The ordinary published calculation is correct; R1 does not cancel its numbers.

## Plan: the remarks found and the grounds of the repair

### R2 — two concurrent duplicates can physically train twice

**Tag: BLOCKING for the promise of a live-process replay without a second dose; status at the start of the review: an addition is required.**

`repair-plan.md` §3.3 defines `lookup committed outcome → validate captured version → Train → atomic publish outcome+state`. Two deliveries of one `ReceiptId+LessonId` can simultaneously see the absence of a committed outcome and the same current version. `TranslationMachine.TrainStructuredBatchAsync` checks the version before staging (446–458), but the final `TryPublishVersion` comes after training (669). CAS prevents a second publication, not a second actual Train.

An atomic in-flight reservation of the key and an immutable payload fingerprint before Train are needed. A second identical request waits/gets IN_PROGRESS or the saved terminal without Train. A changed payload with the same key is rejected before joining. The transitions reservation→trained→committed/failed/unknown must forbid an automatic new dose; the crash durability guarantee remains separately limited, as already written.

Acceptance: two simultaneous identical duplicates, a conflicting payload duplicate, a duplicate after commit/load, a failure after a spent Train. Count the real calls, not only the change of the published state.

### R3 — authenticity must have a named owner

**Tag: BLOCKING for provenance acceptance; status at the start of the review: an addition is required.**

§3.3 `TranslationIssuedAnswerReceipt`/`TranslationVerificationReceipt` lists fields, but `validate authenticity` does not choose the source of trust. Typed caller-supplied fields or a string identifier do not confirm that the answer was really issued and checked.

A minimal concrete variant: a server-owned immutable issued/verification registry. After a successful `flowResult`, the issuer saves the canonical request/result/captured-version payload; the verifier saves its own record linked to the issued ID. The adapter resolves the ID through this record, compares the sent payload and takes actual/state/receiver from the canonical record. A changed/unknown ID and an arbitrary self-authored record are rejected before Train. This is provenance/outcome state, not a new memory of translations. Another trust mechanism needs an equally concrete authority contract; the plan must not be left with only the verb «check».

An additional mandatory joint with restore: because the authenticity lookup precedes the committed lookup, the jointly loaded checkpoint must contain authoritative issued/verification records for committed keys or a full equivalent canonical record. Otherwise a lawful duplicate after load will be refused as an unknown receipt before the idempotent return. An outstanding uncommitted receipt after load may be explicitly rejected as UNKNOWN without Train; this is not a new crash recovery guarantee.

### R4 — a repeated PairId can put the active revision and the body out of agreement

**Tag: BLOCKING for active-revision acceptance; status at the start of the review: an addition is required.**

`OrchestrationKnnStore.Add`, 16–21, silently ignores an already existing PairId. `PromptFlowGroundingModel.Train`, 30–61, still builds and publishes new weights after that. With a new target B carrying the PairId of the former A, the intended MemberPairIds can refer to the old body with new weights/revision.

An immutable `PairId→canonical payload` must be pinned. A changed duplicate is rejected before the mutation of weights/revision/history; an exact duplicate has an explicit idempotent outcome. At import, not only the existence of the links is checked, but also the FlowRef/mode/normalized positive target of each active member. A damaged/ambiguous import leaves the former state entirely.

Acceptance: a repeat of ID A with target B, an exact duplicate, a conflicting duplicate checkpoint, a member with a foreign flow/target, a load refusal after the preliminary parse with the current state unchanged. The plan already correctly separates history and ambiguous legacy from the active revision, but these specific inputs are not named yet.

### R5 — the P49 example does not belong to the pinned rows

**Tag: WRITE-TIME; status at the start of the review: an exact wording is required.**

`repair-plan.md` §2.2 contains «Input1→5 at warm1→0». There is no such row in the pinned FrozenPair/PanelRow. The real case of a new target with a familiar input: exam `e-t1=(0,1)`, new-only training contains `(0,3)`. Replace the example with the actual row or explicitly call it a separate proposed synthetic fixture. The correct aggregates 2+1+1 and 4+0+0 are not disputed.

## Parts of the plan that are already sufficient

Ownership requires an atomic CreateNew before prep/Train, separate owner-only operations, the preservation of foreign/interrupted attempts and refusal of traversal. The terminal is moved into the outer process; partial invalid/no-contrast and the real required cases are kept. P50 decision→status→actual exit is reached by the same host through a validate-measurements mode marked as new; this is not passed off as a ready command. Legacy ambiguity, clone/load, stale-version admission and the crash-before-save limits of the correction are explicitly described. The batch fallback distinguishes an absent and an invalid solution; the weak baseline is not extended for the sake of the green colour. These parts are not declared missing again.

From the previous evidence review, an addressed clarification to §1.2 remains: name `summarize-test-batches.ps1` and its missing-TRX→journal fallback as the specific place of change, and do not count any existing summarizer as a ready finalizer. The general acceptance norm of §4 already forbids missing TRX→PASS; this is an implementation of the existing contract, not a new scientific gate.

## Final fingerprints and the limit of this work order

After R1, SHA256 `recompute_product_measurements.py` = `32883458296466e5010aa0bdf338eb48b38e839fbf780ceca6c46a0c6be8a132`; the computational body is byte-for-byte equal to the original after excluding the single guard. The result of the original normal run and of my copy remains `861ecd3fce9f8a64fe9f237c42aae0b0631916aa8719d506c21ad05746388297`. No new numerical run was made after the guard was added.

The detailed final hashes of the 17 files and the proofs of preservation of the original bytes are in the working `final-review-document-hashes.json`; the calculation of the card union is in `final-review-card-union.json`. They are the review's accounting, while the common published `document-change-manifest.json` is prepared by the parent.

New Train/Predict/Flow/Load/native tests: 0. Only reading of the pinned code, an arithmetic replay and a review of documents. My check does not accept a product that is not yet implemented, does not certify the completeness of all 131 experiments and does not change the former raw. `skill_load_status` as before: the chosen current skills and 45/46 were read in full; AGENTS partly, CLAUDE I did not read. `subagent_id_or_NONE: /root/skills_scope`.

## Late addition after the original review

The original 17 files above are kept as the scope of this review. Before publication, a parallel B01 DRAFT appeared; a separate [delta review](delta-b01-review.md) checked the current exact-count helper, the unconnected caller, saved27/29 and the resource corrections. The 18th existing card, 109, was added; its former bytes are preserved. The common map/manifest contains the final 18 files; the combined coverage of cards remains 24.
