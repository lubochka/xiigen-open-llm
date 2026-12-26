# 82. New results P06/P07: what really to add to the transfer

Date: 27 October 2026. The phase is **READ_ONLY_RESEARCH + Markdown**. The slice of the sources: `797dfb5702c6d67f025164630352bf311e0b8e78`. In this work training, inference, builds and tests were not launched; the product and the historical results were not changed. The sources were checked and the requirements for the future executor were prepared.

## The open remainder first

1. **P07:** add a connected training coverage of the boundary BPE → exact DPO → scored targets to the existing FIX-PD, with the common snapshot of FIX-TS and the reader limitations of FIX-SEP. [Plan 83](83-learned-bpe-boundary-transfer-addendum.md) does not create one more FIX and does not replace the working native framing.
2. **P06:** keep the result of the sign-invariance diagnostics; the transfer of the norm of the vector is **not qualified by a measured improvement**. Do not assign it to the executor as a ready optimisation.
3. The full configured restore KNN, the native quality oracle, the P05 reader and the qualification, which were opened earlier, remain with [plan 80](80-followup-repair-plan-2026-10-27.md). The new results do not close them.

The rule of admission: a useful improvement of more than 5% without a deterioration of other indicators by more than 5% is the first queue; a smaller positive effect is the second. A growth of CPU time is excluded from the ban. A proven correction of the logic of measurement/saving/restoring is admissible separately. Unmeasured RAM/disk/quality are not called "without deterioration". For percentages always state the base and distinguish a relative change from percentage points; with a zero A the relative percentage is not computed.

## 1. P07: the result is positive, the proposed place of the correction is inexact

The grounds: [commit797dfb5702c](https://github.com/lubochka/llm_mvp_core/commit/797dfb5702c6d67f025164630352bf311e0b8e78), [report](../../../../experiments-v2/RP01-MICRO/P0701/results/attempt-0001/report.md), [metrics](../../../../experiments-v2/RP01-MICRO/P0701/results/attempt-0001/metrics.json), [gold](../../../../experiments-v2/RP01-MICRO/P0701/results/attempt-0001/gold-oracle.json), [status](../../../../experiments-v2/RP01-MICRO/P0701/results/attempt-0001/status.json), [Program](../../../../experiments-v2/RP01-MICRO/P0701/Program.cs).

| Observation | Joint A | Native separate B | The limit of the conclusion |
|---|---|---|---|
| After one BPE Train, prompt=a, response=b | `[256]`, 0 clean targets | `[97,98]`, 1 target | B keeps one scored position; this is not an increase of the accuracy of the answers |
| Decoded string | `ab` | `ab` | A round-trip does not detect the loss of the boundary |
| prompt=a,response=c | `[97,99]`, 1 target | The same | The control is unchanged |
| prompt=x,response=y | `[120,121]`, 1 target | The same | The control is unchanged |
| Trainable state | A common BPE table: vocab0→257, merge0→1 | The same | Real training of the tokenizer; 0 neural updates does not mean 0 training of this program |

In before the vocabulary is not initialised yet: there are IDs, Decode is empty. Therefore before is not declared to be suitable for native exact materialization or to be a trained LLM. The receipt has 16 Encode: 13 direct ones and 3 internal ones, the latter counted **from the source**, and not instrumented. There is no neural Forward/Generate. There is no separate A/B comparison of CPU/RAM/disk.

The recommendation of the original report to add a guard to `DpoExactPairMaterial.Validate`, because the lengths allegedly do not catch a dissolved answer, is **not confirmed by the current code**:

- [DpoExactPairMaterial.cs](../../../../11.DPO/Models/DpoExactPairMaterial.cs), 30–46, 64–90: the private carrier is built from separately encoded prompt/chosen/rejected, the tokenizer is captured before the encoding; the length of the answer is positive, the mask is constructed on the segment of the answer.
- In the same file, 120–137, 166–181: Validate checks the lengths and the exact match of all IDs/masks with the carrier, and not only the sum of the mask; `EncodeSegment` 140–146 requires a non-empty round-trip of every segment. A substitution of the mask does not pass Match.
- [DpoExactPairMaterialTests.cs](../../../../Tests/DpoExactPairMaterialTests.cs), 49–58: there is `Segmentation_DoesNotMergeAcrossAssessedBoundaryOrAddSeparator` already, with a real BPE Train. Separately, 64–73 check first/last response masks, 173–202 check independent score/finite differences.

Consequently, P07 did not find a new bypass of the product admission. The missing part is **to connect in one training example the learned merge between segments, independent bytes, exact response masks and causal target indices**. It is forbidden to rewrite Validate or to insert LF into exact DPO for the sake of this result. The connected test will strengthen the contract that exists already, and will not prove a new ability of the model.

## 2. Mathematics and a new boundary of the diagnostic instrument

Let E be a trained BPE. From `Decode(E(p+r)) = p+r` it does not follow that `E(p+r) = E(p) || E(r)`. With p=a,r=b after merge(a,b) the left sequence has one token; a next-token target to the right of the prompt is absent. The separate sequence contains two tokens: the response ID at position 1 is scored by the logit of position 0. This counterexample is confirmed by P07.

The new static risk refers **to the measuring instrument itself**, and not to the numbers of the ASCII experiment: `P0701/Program.cs:585–606` computes the length of a token through `UTF8.GetByteCount(tokenizer.Decode([id]))`. [BpeTokenizer.cs:139–143](../../../../01.Tokenizer/BpeTokenizer.cs) first joins the bytes of the tokens and only then decodes UTF-8. A single byte token of a Russian/Hebrew character can be an incomplete UTF-8 sequence; U+FFFD has another byte length. Therefore the lengths of separately decoded strings are not the lengths of the original tokens.

For the new common test helper take the length from the canonical `Vocab` Base64 → byte[], saved by the same tokenizer snapshot (`BpeTokenizer.cs:560–575`), and the original response spans from the independent UTF-8 bytes of the input. Do not derive gold from the answer of the reader under check. **The RU/HE transfer of this instrument is not measured yet**; the ASCII result of P07 is preserved. Plan 83 sets protective RU/HE cases inside the same BPE fixture that is trained once, without presenting them as a positive experiment that took place or as a new quality of translation.

## 3. P06: invariance is not an improvement brought by the proposed replacement

The grounds: commit`b6e688bf383`, [report P0601](../../../../experiments-v2/RP01-MICRO/P0601/results/attempt-0001/report.md), [the source of DpoTrainer](../../../../11.DPO/DpoTrainer.cs):1240–1247. Both arms use one narrow experimental copy of the step; this is not proof of the full native StepVector parity.

`VectorSignal(v)=Clamp(1+count(|v_i|>1e-6)/60,1,2)`. For `[-1,+1]` and `[+1,-1]` both have count=2, scale=1.0333333. The weights/optimizer/RNG matched; the answers are 2/4→2/4, 51 Forward in total with three separate control ones. There were real updates; there is no subject gain of B over A.

The norm is also the same: L1=2, L2=√2 for both vectors. Therefore a replacement of count with the norm **will not be distinguished by this experiment**; the sensitivity to the magnitude still requires its own factor pair and a measured useful gain. Sign/coordinate training is a separate unchecked architectural hypothesis. It does not get the priority of a ready transfer only from the presence of a formula or from the invariance that was found.

## 4. The connection with the existing owners and completeness

At the reconciliation of the small resource successes the admission of two plans that exist already was explicitly clarified. From all six `runs` of the primary verdict, three per arm: OPT01 median peak`1 280 729 088→1 362 112 512`bytes(+6.35446%), BWS01`1 378 791 424→1 598 201 856`(+15.91324%). Allocations improve respectively by approximately 0.0205966% and 0.008775%. The gain on its own axis is preserved, but the general transfer is **HOLD** according to [69](69-transfer-admission-and-priority-2026-10-27.md). In OPT01 the former wording "the ranges overlap" hid the size of the median; [58](58-optimizer-step-metadata-read.md) is corrected. In BWS01 the size was in the table already, now an explicit HOLD is moved to the beginning of [60](60-backward-softmax-scratch.md). This is a recomputation of the saved raw, not new measurements and not proof of the causality of peak.

| Ground | Owner | Decision |
|---|---|---|
| P07 learned boundary | [22/FIX-PD](22-dpo-valid-length.md) | The common addendum 83; native materialization is preserved |
| Preservation of one BPE snapshot | [28/FIX-TS](28-dpo-tokenizer-snapshot.md) | Accepts the same receipt, without a repeated Train |
| Diagnostics of actual training targets | [62/FIX-SEP](62-supervised-framing-and-learning-readout.md) | A common byte-safe oracle; SFT-LF and exact DPO remain different profiles |
| Prompt→domain→model | [20/FIX-E2E](20-prompt-domain-e2e.md), [74/KDP/KDR](74-knn-domain-constructor-transfer.md) | A check of the linkage of the artifacts in their existing training E2E; P07 does not qualify the router or KNN |
| P06 count→norm | No new owner | Not included in the permitted list of algorithmic transfers without a measured gain |

The reconciliation of the old recorded positive grounds is assigned to the single research worker `/root/knn_repair_followup`; a separate package is the [review](reviews/2026-10-27-unplanned-positive-transfer-review.md). Its catalogue reconciliation and the chosen primary read-through are not a repeated runtime audit of every experiment. The matrix of 62 ID from 81 is kept; the new addendum does not increase the number of independent FIX.

Source/result/plan are separated: the facts of P06/P07 are read from the saved files, the conclusion about the native guards is from the current sources, the Unicode risk is a static analysis, the checks of 83 **are not performed yet**. No new numbers of training were obtained in this session.

## 5. A check of the documentary delta

In the live paths the owners 20/22/28/58/60/62/74, the README/registry, required-changes, the introductions of P06/P07 and of the index are updated; 82/83 and the library record `possibleDifs/2026-10-27-P06-P07-TRANSFER-DELTA.md` are added. The historical results and the code are preserved. The check of the paths of 1596 local links in 17 documents found no missing files; the suffixes `:line` were counted as line numbers, the section fragments are not confirmed by this check. `git diff --check` over the documentary area finished with exit0; this is not a build or a product test.

The independent addressed review by `/root/knn_repair_followup`, recorded in section 5 of its package, checked the source guard, the target shift, the formula of Score, the budget 35Encode, the single receipt and the resource HOLD. No remarks were found within this boundary. This is one static review, not a series of runtime checks. The HEAD that was read afterwards is `7e50b52283c822ec4afa5b4150989b8542e8dcfd`; the documents are in the common working tree and are not declared included in this commit. A commit/publication was not performed in this work.
