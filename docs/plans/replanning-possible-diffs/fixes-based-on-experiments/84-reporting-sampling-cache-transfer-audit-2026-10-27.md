# 84. Audit of the corrections of P02 and of the new results P08/P09

27 October 2026. The phase is **READ_ONLY_RESEARCH + Markdown**. The HEAD that was read: `dd5d786879ea0e92d471eb84eb4fa0b252458127`. The new sources, the saved results and the corresponding tests were checked; training, inference, builds and tests were not launched in this work. The historical results are not rewritten. The addressed next actions are [plan 85](85-reporting-sampling-cache-repair-plan-2026-10-27.md).

## What was really transferred and what is left

| Change | Confirmed extent | Remainder |
|---|---|---|
| `8370a1f70a990e87e14a26a1f8cdc00aa37078f6`, then `be1c9e56da1286ca1e28cdce33379160b2b68816` | A non-serialisable semantic alias is added to the product DpoMetrics; the current builder of the separated metrics and its tests are added to experiment P0201 | The writer keeps the wrong definition of the field and the unmeasured time of SFT as 0; the common report key still requires an explicit unit of aggregation |
| `f4dcf691cf239b14c428d2efc72a31738f18ec93`, P08 | An experimental sequential top-k/top-p after real training | The product Sampler is not changed; a call of the new choice through the real TextGenerator is not proven |
| `239d7557f468044bc87de57340999ec3362755c3`, P09 | Real training and a comparison of native full/empty-cache readings of one S1 | This is prefill, not a sequential decode; native checks of this kind exist already |
| Queue `7e50b52283c`, `051df1f444c`, `dd5d786879e` | Navigation of the recorded results | A movement of the queue does not mean the introduction of the mechanism or an admission of a general transfer |

P06/P07 keep the decisions of [82](82-positive-transfer-delta-audit-2026-10-27.md) / [83](83-learned-bpe-boundary-transfer-addendum.md): count→norm has no measured correcting arm; segmented DPO works already and has a learned-BPE test. The new commits do not close the former KNN restore/quality and the P05 reader from [80](80-followup-repair-plan-2026-10-27.md).

## 1. P02: the semantic repair is applied partly

The primary files: [DpoMetrics](../../../../11.DPO/Models/DpoMetrics.cs), [the current builder](../../../../experiments-v2/RP01-MICRO/P0201/src/PreferenceSeparationReport.cs), [Program](../../../../experiments-v2/RP01-MICRO/P0201/Program.cs), [tests](../../../../Tests/PreferenceSeparationReportTests.cs), [report](../../../../experiments-v2/RP01-MICRO/P0201/results/attempt-0001/report.md), [the saved test log](../../../../experiments-v2/_runners/Run-PreferenceSeparationTests.log).

**Confirmed in the source:** `DpoMetrics.cs:39–69` now distinguishes the share of the pairs that improved relative to the reference from the right answers; `ReferenceRelativeImprovementRate => Accuracy` is marked JsonIgnore. This is an alias of the former measurement, not a change of DPO. The historical JSON receipt is not extended by a new serialisable field. The tests of the builder really use the same file that is included in the host; the saved log reports `Test Run Successful`, `Total tests:103`. This is the result of a saved launch by somebody else, not 103 new checks of this session.

**R28-M1, a confirmed error of the writer.** `Program.cs:441` still writes into `metric_definitions.accuracy_field_in_step_metrics`: "keeps the share of steps". In fact one receipt contains the share of the pairs of this step; StepVector uses normalised weights with a lower cut-off of 0.01. In `PreferenceSeparationReport.cs:294` a similar comment has remained: "this is the historical field Accuracy". The last edit corrected the common text, but not these surfaces. The test `SerializedReportCarriesAllThreeNamesAndTheirDefinitions` checks a separate builder, and not the whole object that Program creates; therefore this error is not detected by its assertions.

**R28-M2, a different denominator remains a different quantity.** Let m[t,i] be the margin of pair i of step t, and w[t,i] its normalised weight. Then:

- the share of improved pairs of one receipt: `R[t] = Σ_i w[t,i] · 1(m[t,i]>0)`;
- the share of steps with a positive mean margin: `S = mean_t 1(Σ_i w[t,i]·m[t,i]>0)`;
- the mean of the shares of the receipts: `A = mean_t R[t]`;
- the share of improved pairs of the final panel and the actual right answers are two more separate measurements.

For one step with equal weights and margins `[+1,−3]` R=0.5, S=0. This is a mathematical counterexample, not a new model launch. Therefore the value from `Build(...stepRewardMargins)` must not be considered an aggregation of the historical Accuracy. On P02 S and A coincided because of the uniform signs inside every step; the correction be1 honestly admits this. But the current documents 03/69/78 call the report key `reference_relative_improvement_rate` "canonical" for S, whereas the native alias of the same name means R. The new common contract must state the unit of observation, the weights, the phase and the aggregation, or give different names to different quantities. The historical 0.750/1.000 are preserved together with their definitions.

**R28-W1, a former defect that is not closed.** `Program.cs:546` returns `ArmResult(...,0d)`, `:500` writes `wall_ms_arm_b_sft=armB.SftWallMs`; the type `:695` does not admit null. The text of the report already calls the time of SFT unmeasured, but the next writer will write 0 again. This is a remainder of 80, and not a new finding with a new ID. The 12 paid updates must not be repeated for the sake of correcting the designation of an unknown time.

The improvement over the observed DPO interval of approximately 1.504% is preserved; it does not become a threefold strengthening of the gradient, a final post-update estimate or an improvement of accuracy. The correction of the report does not turn the preliminary SFT lessons into a universal policy.

## 2. P08: the change has remained in the experiment for now

The addressed source/raw audit was performed by `/root/p08_transfer_audit`; its [package](reviews/2026-10-27-p08-generation-transfer-source-audit.md) contains the source lines and the limitations.

Three stretches must be distinguished: the real SFT preparation; the A/B choice of a token from the logits that were obtained; A/B through two chosen TextGenerator. In P08 the first two are performed, the third is not proven: a TextGenerator with the chosen sampler is created, but the A/B answers are obtained by a direct call of the sampler. The usual greedy TextGenerator was really called in the program; this does not close the A/B consumer. A created object and an available constructor do not equal a called consumer.

The current [Sampler.cs](../../../../09.Inference/Sampler.cs) chooses one branch when topK>0, and handles topP through else-if. The sequential cutting-off in B is implemented only in P0801. On T1 the probability of gold grew 0.86879754→1, support2→1; for the other 3 rows the distributions did not improve, actual correct2/4 in both arms. This is a useful local effect on the probability, and not a success of a decrease of support alone. On E1 gold is already absent from top-k. An unchanged argmax does not prove that a stochastic policy is useless, but it does not prove a general improvement of the output either.

Report:126 says that the sampler change "does not give and cannot give" an effect of speed/memory. This is an unfounded generalisation: the sampler costs are not measured, B adds sort/softmax/cumsum. The right status of the resource is NOT_MEASURED.

**A static edge, not a measured new result:** `Sampler.MultinomialSample`, lines 89–98, chooses the first i with `r<=acc`. For the probabilities `[0,1,0]` and the admissible r=0, id0 with a zero probability is returned. For example, the logits `[0,3,1]`,topK=1,temperature>0 give support{id1}, but this boundary of the choice violates it. The experimental B copies this edge. The future control uses `after.json → rows[id=T1].logits`,temperature1,topK1,topP1,draw0: the only admissible one is id43, the old condition returns id0. This is a control separate from the original K2/p0.6; an additional neural pass is not required for the saved logits.

**A conflict of the recipe:** P08/P09 name "exact response masks" for the training stretch H64-RD, but actually use native `TrainSupervisedNextTokenStep` over the full sequence prompt+response. The response positions refer here to the readout; this is not a response-only SFT loss. Correct the description, keeping the actual donor objective and the absence of LF; do not change the training retroactively for the sake of the text of the card.

## 3. P09: a correct narrow result, an inexact conclusion about the coverage

The sources: [report](../../../../experiments-v2/RP01-MICRO/P0901/results/attempt-0001/report.md), [metrics](../../../../experiments-v2/RP01-MICRO/P0901/results/attempt-0001/metrics.json), [the saved logits](../../../../experiments-v2/RP01-MICRO/P0901/results/attempt-0001/arms-logits.json), [Program](../../../../experiments-v2/RP01-MICRO/P0901/Program.cs), [LlmModel](../../../../03.TransformerModel/LlmModel.cs), [CacheAwareForwardTests](../../../../Tests/CacheAwareForwardTests.cs).

The receipts that were read confirm 4 SFT updates, optimizer400→404, the 4 q/v arrays that changed, the preserved T1 before/after. T2/E1 remain 0→0 and are not declared an acquisition. From the saved JSON 21 504 numbers were compared again; there are no differences, when float32 is reconstructed the bit representations match too. This is a processing of the available data, without Forward. The four B caches have the length 0→21. The recorded budget of 20 Forward is composed as 4before+4training+4A+4B+4ordinary after.

**R28-C1, coverage that exists already.** The statement of report:144 that a comparison with the cache-free path is absent is too broad. `CacheAwareForwardTests.cs:17–29` already compares an empty prefill with an ordinary Forward; `:32–48` compares chunked GQA with the corresponding absolute positions of the full context. This is the source of the checks, not a confirmation of their fresh PASS. The missing link is the learned donor/actual retained answer; it is not required to create similar general tests anew.

**R28-C2, the boundary of the resource.** Program:510–529 and 535–559 puts the allocated-byte counter around the whole arm, including the creation of the inputs, the cache, BuildArmRun and the reading of the process metadata. The value 91 712 bytes is the difference of these four-row arm windows. The division by 4 gives 22 928 bytes of a mean remainder per row, **not a measured constant size of one call of ForwardWithCache**. The time of one call is measured more narrowly, without the creation of the cache. Therefore 22 928 must not be pinned as an exact resource assert of the product. Preserve it as a historical observation with the boundary of the measurement; a future resource conclusion requires the same instrumental wrapping.

The positive shift of the margin of T1 after SFT is common to both readers. It qualifies the trained state, but is not an advantage of cache B over full A. Empty-cache parity is supported; an acceleration, a long decode and a correction of the cache algorithm are not proven by this result. The skipped zero-adapter control is recorded as NOT_MEASURED; it must not be closed by the match of the hashes of non-zero adapters.

## 4. The application to other cards

The common contract 03 receives rules about the unit of aggregation, the check of the whole writer, the actual consumer call, the existing coverage and the boundary of the resource counters. The addressed owners with DPO reports, reader/framing and E2E receive links to plan 85; P08/P09 receive the exact status of the result and of the training objective. The map of the applicability is [86](86-reporting-sampling-cache-card-coverage-2026-10-27.md). The presence of such a map does not mean a repeated audit of the code of all 62 transfers.

No new general algorithmic default is admitted by this audit. Small useful effects are preserved on their own axis; resources that are not established and domain generalization are not turned into "without deteriorations". The priorities and the exception for CPU remain according to 69.
