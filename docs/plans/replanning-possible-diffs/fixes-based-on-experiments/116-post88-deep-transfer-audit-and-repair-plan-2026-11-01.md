# 116. The gaps between the transfers: the check of the markup, the confirmation of a lesson and the trained consumer

<!-- EXECUTOR-CONTEXT-120:START -->
## The mandatory entry into the chosen transfer or owner section

[Contract 120](120-executor-context-and-test-repair-contract-2026-11-02.md) is mandatory: before a new audit/assignment read freshly and in full local/canonical AGENTS, CLAUDE, the 12 main skills and the additional experiment-design/test-integrity by role; restore truncations. The model is the default one without an override. This entry does not permit a run and does not change the data, budget, commands or the queue.

**Area:** this entry relates to each FIX/TEST/R/RF/C chosen below and to its own acceptance, and does not turn the whole file into one order. Do not reopen the already accepted parts; first reconcile the current source and the saved receipts of exactly the chosen owner.

**Applicable risks TRANSLATION/RUN/STATE:** Compare builder→learned memory→the ordinary tokenizer/executor/verifier. A true negative and marker-only, the exact topic/direction and the normalized RuleTags are not mixed; the negative semantic contrast and the kept correct translation are assessed separately, without a substitution of gold. Bind source/config/inputs to the actually consumed child bytes and the effective MSBuild instances; late mutation versus unchanged: these are different controls. The parent terminal/exit is not replaced by a child Passed. Such a structural guard does not require an invented model Train. Check the full typed learned payload and the applicable RNG/tokenizer/index/maps, the state directly after the intervention and a separate fresh-load only through the assigned API. The positive old answer is kept; an external mutation/a foreign identity must be detected. Count/hash by themselves do not prove a restoration.

**What is expected from the tests:** this card's own data/positive/negative and the named ordinary caller have priority over the examples of 120. An example of another family does not add a fixture, Train or a new API. The full set of outer/nested Train/BPE/Grammar, readouts, restore and stages stays within the existing budget. A structural guard with Train0 is not declared new training.

**The order of the self-check:** source SHA + dirty bytes → named producer/caller/learner/state/consumer → own positive/negative witnesses → full outer/nested expense → assigned ordinary/restore/E2E checks. On a failure save input/expected/actual/stack + source/assembly SHA before restore; fixture/outdated contract/regression/infrastructure separately, gold/threshold/Skip do not cure an error. An assigned transfer/QA/repair includes the build, discovery, tests and the correction of a filter, fixture or expected value according to an independent contract; a repeated permission for this is not needed. Compare the mandatory names with discovery and the results of the same build, keeping the whole assigned coverage. Hand over to the author any unavailable source data, a disputed contract or the need for a new API/scientific experiment; do not replace them with a convenient analogue. With the current task for documents only, a run is not permitted. The terminal of the same handle, a report in Russian, STOP/NEXT are immediate; future checks remain UNRUN.
<!-- EXECUTOR-CONTEXT-120:END -->


Date: 1 November 2026. Phase: **READ_ONLY_RESEARCH and changes of Markdown**. This is an addition to [the audit 113](113-post88-transfer-and-experiment-audit-2026-11-01.md), [the repair 114](114-post88-addressed-repair-plan-2026-11-01.md) and [the coverage 115](115-post88-card-hardening-and-coverage-2026-11-01.md). The old positive results are preserved; below other conditions, not closed by them, are analysed. In this work no builds, tests, training, inference or experimental counterexamples were launched. The proposed checks are a future acceptance and not obtained results.

## What has to be corrected first of all

| Priority and address | The new gap | The owner of the repair | The ground, not a new result |
|---|---|---|---|
| 1 — D1 | The check of verified tags precedes a conversion that changes their meaning or deletes them | P52 / plan 105 | The published transfer of P52; a contradiction between two consecutive functions |
| 1 — D2 | The confirmation of a contrast is not linked to the new markup, which changes the training address | P65 × P52 / plan 111 | The positive P65 and the published P52; an incomplete contract of 111 itself |
| 1 — D3 | After the training the full address is corrected, but `RuleTags`, prefix and structure are not consistent with it; the evaluation of Pattern does not see this | P52 / plan 105, the saving by 101 | An uncompleted requirement of 105 to the trained consumer; the helper checks do not close it |

D1–D3 are conclusions from the published sources, not a measured size of a regression of the training. They justify a repair of the correctness and the completion of the already assigned transfers, but not a new universal accuracy, performance or portability between domains. The new findings in RF02/RF09 and their limitations are set out below after an independent analysis.

## The slice of the sources and the limit of the claims

A GitHub GET was read for `codex/dpo-implementation`: the checked published HEAD is `76c1276584ef7e34412497e5433e8571a0ec61d5`. In the history P52 `1c6eb412af3ddaf30dc61482c6923fc50739e13a`, P65 `e992769a5499c90749c0b34bae6b54c095a429be`, P83 `2df183aebc07b7907a4fdd28d3fd61f04e8651ba`, RF02 `9412c931df55cd1fab76d06fb7f25b0181ec0aaf`, RF09 `dc4f725a45beea1fec61c7d26548ea684bb215f8` were found. The local HEAD `2004e81030c` lags behind and does not describe the whole content of the working copy. Therefore the old remark about the incompleteness of the local P56 commit is not carried over automatically to the published branch.

The four translation files given below were additionally obtained through GitHub by this SHA. A comparison of their text with the local content, with CRLF brought to LF **only in memory**, gave an equality of the blob:

| File in `27.TranslationDomain` | The checked Git blob |
|---|---|
| `VerifiedTranslationContrast.cs` | `b5d618de9bb681db1c0abfd4c0e37fc7cab1e981` |
| `TranslationVerifiedRuleTags.cs` | `c122e8016210330108a066597afe4201bc908200` |
| `TranslationStructuredBatchBuilder.cs` | `2405b991b043fbfb262d5f15281d6931f726c202` |
| `TranslationTrainedUnits.cs` | `dd7a27c938fa957b938ebd131a357a8879c445b8` |

This is a check of the origin of the sources that were read, not a launch of the product. The line numbers relate to the slice that was read; at a future repair reconcile the method and the diff. The former runtime evidence in 113 and in the attached library audit stays evidence of the previous works. It was not repeated here.

## D1. The markup is checked in one form, but is written into the lesson in another

**The chain.** [TranslationVerifiedRuleTags.cs](../../../../27.TranslationDomain/TranslationVerifiedRuleTags.cs), lines 64–99, checks the trimmed entry, recognizes the family TENSE only by `_`, `:`, `=` and looks for a conflict of the canonical `TENSE=PAST`/`TENSE=PRESENT`. Lines 127–132 assign another continuation of the word TENSE to another family. Then [TranslationStructuredBatchBuilder.cs](../../../../27.TranslationDomain/TranslationStructuredBatchBuilder.cs):107–114,564–591 converts the permitted value once more: it replaces the other characters with an underscore, trims the underscores, converts to upper case and silently discards an empty one.

| The input verified tags | The conclusion from the branches of the source, **not a performed test** | The violated contract |
|---|---|---|
| `TENSE=PAST`, `TENSE.PRESENT` | The second entry passes as another family, then becomes `RULE:TENSE_PRESENT`; both opposite tags reach the signature | A refusal of contradictory tenses |
| `TENSE.FUTURE` | Passes the check of the family, then turns into `RULE:TENSE_FUTURE` | A refusal of an unsupported tense |
| `!!!` | A non-empty entry passes, then becomes empty and disappears | A refusal of an empty annotation instead of a silent skip |

Applicability: any pairs with `VerifiedRuleTags`, not only RU_EN. The link to the training is direct: the final address gets into the semantic/executor/verifier records of the same batch. It is not claimed that these strings already occurred in a real set or that a loss of answers is measured.

**The change.** One function must return the final canonical bodies. First perform a consistent conversion of the admissible characters, then check the emptiness, the family, the supported values and a conflict. The builder only adds the prefix `RULE:` and serializes; a repeated conversion of the meaning and a silent deletion are forbidden. Keep the meaningful other families, for example `CASE=DATIVE`, and the explicitly set aliases `_`, `:`, `=`. An absent list and a list with an unacceptable entry are different cases. Do not guess the right tense from rejected or EXAM.

**The future acceptance.** Extend the existing `Tests/ExperimentFixes/TranslationVerifiedRuleTagTests.cs` and do not rewrite the product algorithm inside the test. Add four distinguishing inputs: the three rows of the table and the positive `CASE=DATIVE`. Check the real unit-records and the absence of lessons at a refusal. The expected strings/refusal codes are literals of the contract, not the result of a call of the same normalizer in the assert. The old checks of the aliases, of a bare TENSE, of whitespace and of both canonical tenses are preserved. These are four additional checks of the input contract; they are not counted as four training experiments.

Combine the training acceptance with D3: the same set and the same two trainings from 105, not one more hidden pair A/B. The change must preserve the positive result of P52 on admissible data, and unacceptable material must not change the already trained state.

## D2. The new part of a lesson is not included in the confirmed content of P65

**The chain.** [VerifiedTranslationContrast.cs](../../../../27.TranslationDomain/VerifiedTranslationContrast.cs):48–65 calculates the digest strictly from `[Id, Direction, ASide, Chosen]`. `VerifiedRuleTags` is absent. At the same time builder:107–114 uses this list to change the signature; lines 115–116 also read `Rejected` for the type of the error and the phrase mappings. So an editing of the markup after the manual check keeps the former digest, but changes what the lesson will be presented to. This concerns the candidate and the reference. `with { VerifiedRuleTags = ... }` does not change any of the four hashed fields.

This is **not** a claim of a break of SHA-256 or of the existence of a cryptographically certified signature of a human. `ReviewReceiptSha256` is still a reference to evidence, not an authentication of the checker. The new problem is a mismatch between "this content is confirmed" and the training material really used. The four-field schema was directly assigned in 111: the plan has to be corrected too, and following it must not be declared an unauthorized error of the executor.

**The change.** Version the manifest as v2. Its canonical payload must contain all the fields of the frozen `TranslationTrainReadyPair`: `Id`, `Source`, `Direction`, `PairFamily`, `Prompt`, `ASide`, `Chosen`, `Rejected`, `ValidationOutcome`, `ValidationErrors`, `VerifiedRuleTags`. The order of the fields is fixed, UTF-8 JSON; null is kept as null, an empty list as `[]`, the order of the elements of the lists is kept, the strings are not trimmed. Before the check copy the mutable collections; the check and the building of the lessons get one and the same immutable snapshot. Do not check the list and then reread it from an external mutable owner.

Such a schema deliberately binds also the fields that today may be only metadata: this is a conservative contract of checking all the presented material. If a future schema excludes a field, its new version must name the concrete read-set of the admission and of the training that proves the independence. Adding a new training field requires a new version/an extension of the canonical payload and a mutation test, and not a silent compatibility.

The exact proposed wire contract: add the manifest field `ContentSchemaVersion=2`; the content digest is the SHA-256 of the UTF-8 compact JSON array `["translation-reviewed-material/v2", Id, Source, Direction, PairFamily, Prompt, ASide, Chosen, Rejected, ValidationOutcome, ValidationErrors, VerifiedRuleTags]` in this order. The strings are escaped by one pinned serializer contract; the writer and the verifier use one serializer, and the test contains independently fixed literal payload bytes. An error/an absence of the version is not interpreted as v2. This is a proposal of a new version, not a description of an already existing API.

**Compatibility.** The historical v1 manifests/results are kept as evidence of the former schema. For a new exception from the history filter v1 must not be automatically raised to v2 and certify the new fields: a new confirmation v2 is required. The old saved lessons are not deleted and are not retrained by this rule. Show the user the exact reason of the refusal and the version, do not pass it off as a "bad quality of the contrast".

**The future acceptance.** The owners are `VerifiedTranslationContrast`, the real Batch029 ingress and the existing `TranslationVerifiedContrastAdmissionLearningTests`. Continue the positive profile 111-P65: history «Этот важный файл уже доступен» (this important file is already available); contrast «Этот важный файл уже не доступен» (this important file is no longer available); a punctuation duplicate; an independent held-out «Открой красную папку» (open the red folder). Do not change these strings to get a convenient result. Keep **12 native unit-lessons, 5 batches, 14 Flow, one fresh-process readout** from 111; this is the budget of the whole linked profile, not of a new separate experiment.

To the eight admission probes assigned in 111 add seven pure contract cases: the candidate tags are changed after the v2 review; the reference tags are changed; the candidate Rejected is changed; the reference Rejected is changed; the original collection of tags is mutated after the freeze; an unchanged v2 passes; v1 asks for a new exception and is explicitly rejected. In total **15 admission probes**, without additional Train. In the case of the mutation after the freeze check the preservation of the snapshot and the use of exactly it; a changed external collection must not be accepted under the former review. For null/empty and a permutation of the elements pin literal payload examples as a serialization contract, not as separate training/flow.

Show the training result next to the admission: the exact answers of history/contrast, the retention of the former answer, the number of lessons actually presented, the saving/restoration, the resources of Train. The old gain of P65 2/3→3/3 is the original positive evidence; the numbers of the future native repair are not announced in advance. A substitution of the hash helper alone without a pass of the real admission→builder→learner does not close D2.

## D3. A corrected training address does not yet mean a consistent trained tokenizer

**What already works.** [TranslationTrainedUnits.cs](../../../../27.TranslationDomain/TranslationTrainedUnits.cs):124–140 really saves the chosen `TokenizerOutput`; lines 94–101 return its full `Signature` for a known text. The statement "the checked signature is lost altogether" would be wrong.

**What remains.** The same branch returns `seq with { ... }` without changing `RuleTags`, and rebuilds prefix/structure from the base `Tokens` by the functions 150–160 without tags. The base [TranslationSemanticTokenizer.cs](../../../../27.TranslationDomain/TranslationSemanticTokenizer.cs):125–141, on the contrary, includes the tags in these representations; line 171 adds `RU:TENSE:PAST` to every recognized VERB. The builder adds the checked tag to the already existing full signature and does not bring the two systems of tags into agreement. For a recognized verb of the present tense the original `RU:TENSE:PAST` and the checked `RULE:TENSE=PRESENT` are possible at the same time; the returned `RuleTags` stays the original one. There is no proven mechanism here for removing the contradiction.

This is a reachable main path: [TranslationDirectionAdapters.cs](../../../../27.TranslationDomain/TranslationDirectionAdapters.cs):124–126 passes the result of the trained Tokenize to the executor and the verifier. The `MeasureAccuracy` of the semantic unit itself:179–184 compares only `Pattern`; a right Pattern does not distinguish a right annotation and a contradictory one. Checkpoint:196–203 saves pattern/signature, but not an explicit consistent state of the annotation and its version. Therefore a helper test for the appearance of `RULE:` and a green Pattern accuracy do not prove that the requirements of 105 to the reader/fresh restore are met.

**The change.** Complete the existing FIX-P52-TAGS, do not create one more tokenizer. For a trained known input save the checked annotation in a typed correction and apply a single algorithm for building `RuleTags`, full/prefix/structure. A checked TENSE must bring one family into agreement in all the representations; at PRESENT remove the former PAST and the agreement facts that depend on PAST, do not erase the independent families. A rule for an unseen input stays a separate task that is not proven by this experiment. Do not add a universal recognition of grammar without evidence on other domains.

Add the observable `InspectTokenization` promised in 105 or a precisely defined equivalent of the existing native API: this method does not exist in the tree that was read. It must read the same trained unit that the adapter uses, without a second implementation of Tokenize. Version the checkpoint of this correction under 101. Read an old state without a verified annotation as explicitly legacy; do not restore "confirmed" tags by a guess from the rejected side or from the text of the signature. The semantics of an old checkpoint must not be changed silently.

**The future acceptance is exactly the recipe of 105, with a strengthened oracle.** Two TRAIN pairs `P52-TAGS-t1/t2`, Structural: «Он проверил файл» (he checked the file) / «Он проверяет файл» (he is checking the file), correct past/present translations; EXAM is the same two strings and the variants with a full stop. This is an exact/variant panel, not a proof of generalization. The main native test: 4 cold Flow+2 inspection; 1 batch/6 unit-lessons; 4 after Flow+2 inspection; save; fresh process 4 Flow+2 inspection. The control with swapped annotations: a new machine, the same batch of two pairs with the verified tags exchanged, 6 unit-lessons; 4 Flow+2 inspection. In total **2 batches, 12 unit-lessons, 16 Flow, 8 inspection, 1 save/fresh load**. Repeating this same training separately for D1 is forbidden.

At every inspection check the consistency of `RuleTags`/full/prefix/structure and the preservation of all independent facts. In the readout of the ordinary adapter record which representations executor/verifier read. The goal of the control is the dependence of the result on the learned verified annotation: 2/2 correct tenses are expected against 0/2 with a deliberately swapped annotation, while the text may stay 4/4. This is an expectation, not a number that is already measured. This 0/2 control must not replace the requirement of non-zero correct answers of the main trained arm.

The check of the correctness of the annotation supplements Pattern accuracy and does not rename it. Show both metrics, the answers, gained/lost, the time of Train, memory/size/save/load. Do not hide a deterioration of a resource under the word "diagnostics". The user's CPU exception does not mean an automatic permission for the growth of any other metric.

## How not to repeat the errors in the neighbouring transfers

1. The validation must check the canonical value that will really be consumed, including the transformations after the check. The mere presence of a guard does not prove protection.
2. A new training field changes the contract of identity/review/checkpoint. For every field name the producer, the mutability boundary, the consumer and the place where it is saved. Metadata that change the choice of the lesson also take part in the training.
3. Check all representations of one piece of knowledge: exact key, aliases, prefix, structure, typed tags, checkpoint. A positive answer from the exact memory can mask damage of the other paths.
4. Derive the expected semantic result from the pinned TRAIN/gold, not from the same helper that is being checked. Auxiliary refusals by themselves do not count as a new training experiment.
5. Keep the distinction between "the auxiliary function admits", "the main path uses" and "the training has measurably deteriorated". A static defect does not receive an invented size of harm; a correction does not receive the old numbers as a new acceptance.

## Accounting of this work

The parent examined D1–D3 and compared them with 105/111 and the attached audit. The independent worker `/root/late_positive_evidence_review` returned [an addressed review RF02/RF09](reviews/2026-11-01-post88-rf02-rf09-deep-review.md); the parent read it completely. The worker additionally confirmed the chains D1/D2 and the local inconsistency of the fields of D3, but did not recheck the whole downstream of D3. The table of findings is a registry, not a number of independent runs. This document does not claim any complete audit of all 53 cards or of the whole catalogue.

## RF02/RF09: four more gaps and one unverified case

<!-- OWNER-CONTEXT-120 --> **Self-check of the chosen section:** RUN by contract 120 in the entry of the file; this row's own source/caller/data/dose and negative+positive are obligatory. Do not reopen an old completed result; on a failure keep input/expected/actual/stack+SHA, do not change the oracle for the sake of green. Examples of another owner do not add checks or Train to this section.

The complete references to lines, the limitations and the budgets are in the [review](reviews/2026-11-01-post88-rf02-rf09-deep-review.md). These items supplement the existing RF02/RF09 from 114; they must not be turned into new competing serializers/runner APIs or into a repetition of the known AdditionalProperties and cross-node topology findings.

| Address | Proof and consequence | What exactly to add in the existing owner | Future distinguishing check |
|---|---|---|---|
| RFD-01 / RF09 | In the `HnswIndex` DTO the int EfConstruction:458–460 becomes 0 when it is absent; Load:303 and constructor:45–50 accept it. Add:119–132 calls SearchLayer, Take(0):436 gives empty neighbours | Check the presence/positivity of the construction beam before the instance is created; bring constructor and Load into agreement; do not change the RNG | Missing/0/−1 must be refused; then native Add→Save→Load→Add and a fresh reader preserve the old and the new self-answers |
| RFD-02 / RF09 | `NativeHnswShapePreflightTests`:430–444 calls the fixture two-level, but :511–519 builds a new random graph from vectors/Ids; the assert does not compare Graph/EntryPoint/MaxLevel | A separate permanent test reads the frozen P2101 S0 without Add; it compares topology/config/vectors/Ids and the saved answers | The original entry5/max1 and 12 nearest IDs; a random rebuild does not replace the test of preservation |
| RFD-03 / RF02 | `New-RunBinding`:1393–1410/1525 records the extra/optional fingerprints, but Invoke:1606–1694 does not reconcile them | In the same Invoke compare status+sha of the declared inputs; an unchanged optional MISSING is admissible, a change of the status/bytes is a drift | 6 fixtures through the real Invoke; 2 permitted calls of the final stub seam, 4 refusals; 0 real child/Train |
| RFD-04 / RF02 | `Test-RunnerContract`:275–279 checks the presence of the claim fields, :304–343 does not compare them with reservation/state/terminal | Bind run_id, the canonical root/attempt identity, the launch digest and the outcome, using the existing helper | One complete positive and 4 changes of one field each; the real checker must distinguish them; 0 launches/Train |
| RFD-05 / RF02, open | Evaluation Compile:358–397 is captured before the build; after it the former paths are checked. A Target-added Compile/changed assets are not proven by this | First qualify it; if it is confirmed, bind the actual compiler inputs and the really used assets state, not only the output DLL | Two synthetic builds with BeforeTargets=CoreCompile and Generated.Value42/43; the actual Csc source list against the captured set. The builds were not executed here |

**Limitations that influence the priority.** RFD-01 is a defect of the public Load→Add; an ordinary product KNN restore bridge was not found in the addressed search, `KnnLogicalUnit.Train` builds a new index. Do not ascribe a measured loss to the current product training and do not build a missing bridge for the sake of the check. RFD-03 is an incompletely fulfilled declared helper contract; no scientific launch with ExtraSourcePaths was found. RFD-04 is a false-positive checker, not a proven bypass of the launch admission. RFD-05 is an open build lead, not an eighth confirmed defect. Therefore the result of this work: **seven concrete gaps of the source/acceptance (D1–D3 + RFD-01–04) and one open case, RFD-05**; 0 new runtime results.

The additional quota of RF09 from the review: 3 native insertions, 3 Save, 6 Load, 22 Search, 0 KnnLogicalUnit.Train/optimizer updates; the negative Load and the frozen-only panel by themselves are not training experiments. The recipe includes the saving and continuation of a really filled vector-memory, but does not replace the training gate of the whole KNN from 101. The checks of RF02 are an acceptance of the infrastructure that influences the identity of a paid launch, not a measurement of the quality of the training. They are admissible only with this stated causal link and do not receive the status of new successful training experiments.

## Order of the future repair and closing

1. D1 and D3 are one sequential P52 slice under 105: canonicalization, typed correction, consistent representations, the version of the checkpoint, a common training budget. Do not close it by helper assertions.
2. D2 is the P65 v2 binding under 111, after the final P52 material contract is fixed; the same native sets and the ordinary ingress, without a new semantic oracle.
3. RF09 RFD-01/02: supplement the existing Load/positive fixture; do not declare the missing KNN bridge ready.
4. RF02 RFD-03/04: bring the existing prelaunch/checker up to the recorded contract. Qualify RFD-05 separately; the unconfirmed case does not block the addressed proven corrections.

Every future slice is closed separately: the exact diff, a distinguishing native test on the same owner, the positive training preserved where it is required, a fresh reader within the budget, a Russian report with the remaining limitations. Do not weaken the former tests and do not rename their metric into a stronger one. This queue is a plan, not a permission to launch works in the current research phase.

## Check of the recorded addition

The recorded additions in 15 Markdown files were read: this plan, the review, the attached library audit, five former planning documents and seven cards. 479 local links were checked for the existence of the files; no missing paths and no Unicode replacement characters U+FFFD were found. This is a check of paths/text, not a check of all Markdown anchors and not runtime QA.

The worker `/root/late_positive_evidence_review` separately read 116 and the new upper blocks of 105/111/P52/P65/P21: it did not report essential documentary errors and compared the budgets with the limitations of its review. It did not recount the old program 111 anew; it did not check the downstream of D3 again. The parent separately read the corresponding budgets of 105/111 and the actual adapter→executor/verifier. This is one limited documentary review, not a series of cycles or a complete audit of the catalogue. The loading of the large governance/skill files in this research was targeted, it is not claimed to be complete. The changes of this work are limited to Markdown; Git mutations, product changes and runtime acceptance were not performed.
