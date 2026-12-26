# 62. Check a learned answer in the format in which the model was trained

### Q06 and Q35. How to establish which transfer is published · 9–15 November

**A good example.** In `d114b9eaf27`, trace Q06 by the test that reads the answer from the restored donors. In the same commit the change of `Trainer.cs` keeps the computed exponentials for the gradient of Q35; its separate acceptance is published in `eeacc115622`.

**A bad example.** To assign all files of the commit to Q06 by its title, or to record the restored binary evidence of Q35 as a second transfer of the kernel. The ordinary reading has a separate format test. The donor test also pins the observed predictions; the exact place is given below. [Details and primary sources](audits/2026-11-15/weekly-transfer-audit.md).

### What the accepted transfer confirms · 15 November

**A good example.** The regular `IncrementalTrainer` encodes the request, LF and the answer jointly. The harness from the test assembly feeds the model the correct previous tokens and reads the chosen token of the next position. On the same restored weights the correction of the boundary gave Abs 22/23 → 23/23 and Sign 20/21 → 21/21. In each case the difference fell on the first position of the answer. [The call from the trainer](../../../../14.ContinuousLearning/Training/IncrementalTrainer.cs) · [The way of reading](../../../../Tests/ExperimentFixes/SupervisedResponseReadout.cs) · [Both boundaries on the same weights](../../../../Tests/ExperimentFixes/SupervisedDonorBoundaryReadoutTests.cs).

**A bad example.** To present the existence of two files of the right size and SHA as answers that were read, or to turn token positions into independent free generations. No new training is required for the correction of the boundary.

The permanent SupervisedDonorBoundaryReadoutTests also checks two different properties. On the pinned weights the test requires AllCorrect for SFT, and for the former format exactly one error at the first position (lines 182–193). This reproduces the historical answer of the two snapshots, but the correct SFT boundary does not depend on whether another reader errs. At the next edit of the test, move these values into the observations and keep the receipt before/after. A sufficient transfer test already exists: JointLfEncoding_EqualsIncrementalTrainerInput compares with the input of the trainer; ResponseSpan_StartsAtFirstResponseTargetAndMatchesTrainerShift checks the first target with the index length(request + LF) − 1. A BPE merge across the boundary gives response_boundary_unresolved. A new set and repeated training are not needed for this repair. [The format test](../../../../Tests/ExperimentFixes/SupervisedFramingTests.cs) · [The donor test](../../../../Tests/ExperimentFixes/SupervisedDonorBoundaryReadoutTests.cs).

<a id="q06-min"></a>
## 124 → Q06. Read two answers that are already learned

In row 124 two snapshots were restored, then in Q06 the check of both answers was accepted. The originals of Abs and Sign are 47 899 519 bytes each. The full SHA were used to restore the files. [Sources of the restoration](audits/2026-11-12/transfer-unblocking-by-work.md#decision-124).

The harness loaded each snapshot and read its row with the same LF and the same answer boundary as in SFT. For Abs this is `static int Abs(int n)=>n<0?-n:n;`, for Sign `static int Sign(int x)=>x<0?-1:1;`. The accepted work does not require new lessons. No product evaluator of a free answer appeared in this transfer. [The source rows and the observations](../../../../experiments-v2/RP01-MICRO/SEP01/results-01/separator-format.json).

The sections below keep the history of the transfer and the extended test plan. The additional tests and the full restoration of the archive are not part of the order for these two files.

<!-- SNAPSHOT-AUDIT-2026-11-09-F37A:START -->
## Clarification of the audit: 9 November 2026

**Do not extend the narrow acceptance of Q06 to the full product.** A common format and a test readout do not mean that there is a product reader or a new stop-policy. [Audit F06](audits/2026-11-09/2026-11-09-experiment-transfer-audit.md), [A06](audits/2026-11-09/repair-plan.md). The historical success of the reading on the same weights is kept.

In the card of the next remainder, write down explicitly the real writer→framing→tokenizer→saved state→reader→ordinary consumer, the paths and the symbols. Accept the donor's own source bytes, their digest, the schema/tokenizer identity and the reading mode; a match of the donor name or of the metadata does not confirm the payload. If the assigned bytes are absent or the manifest contradicts them, stop the dependent readout and keep the reason; do not replace the donor with a similar model.

The reading of an already ready state uses the previously assigned Forward and 0 new updates; an absent stage is not masked by new training. A teacher-forced reading of training tokens is not declared free generation, generalization or a saving of steps. The decision to stop SFT is a separate product policy. The second manual builder of the format is checked for exact bytes by the same independent contract.

Every new technical receipt gets a new output root under A01; a repeat does not write into a published attempt. The checks of this clarification are UNRUN; the concrete accepted format scope stays accepted.
<!-- SNAPSHOT-AUDIT-2026-11-09-F37A:END -->


**The future extension, 4 November:** [158](codex-158-learning-sets-transfer-coverage-2026-11-04.md) assigns DOC-CS-NULL/M002 for a separate panel after the review and a really acquired start. The current 6Forward/0Train on two historical states stay unchanged. The new Chinese rows are not substituted into the old donor with its former qualification. Check the first/last response position, the spaces and the actual framing; SFT joint-LF does not change the exact-DPO no-separator. The corrected reader does not prove an improvement of free generation.

<!-- EXECUTOR-CONTEXT-120:START -->
## The mandatory entry into the chosen transfer or owner section

[Contract 120](120-executor-context-and-test-repair-contract-2026-11-02.md) is mandatory: before a new audit/assignment read freshly and in full local/canonical AGENTS, CLAUDE, the 12 main skills and the additional experiment-design/test-integrity by role; restore truncations. The model is the default one without an override. This entry does not permit a run and does not change the data, budget, commands or the queue.

**Area:** this entry relates to each FIX/TEST/R/RF/C chosen below and to its own acceptance, and does not turn the whole file into one order. Do not reopen the already accepted parts; first reconcile the current source and the saved receipts of exactly the chosen owner.

**Applicable risks TOK/LEARN:** Separate an unknown ID, EOS and the admissibility of UTF-8 bytes. A lawful multi-byte stream is preserved, an unknown ID/an uncompleted terminal does not disappear silently; check the ordinary caller and both assigned greedy/stochastic branches, and not only the new overload. Keep the assigned lesson/RowId and before→factor→after against the independent gold; margin/hash/update do not replace the correct answer. The positive control holds the earlier correct answer, the negative one shows a lost/unacquired row; gained/lost TRAIN and EXAM separately.

**What is expected from the tests:** this card's own data/positive/negative and the named ordinary caller have priority over the examples of 120. An example of another family does not add a fixture, Train or a new API. The full set of outer/nested Train/BPE/Grammar, readouts, restore and stages stays within the existing budget. A structural guard with Train0 is not declared new training.

**The order of the self-check:** source SHA + dirty bytes → named producer/caller/learner/state/consumer → own positive/negative witnesses → full outer/nested expense → assigned ordinary/restore/E2E checks. On a failure save input/expected/actual/stack + source/assembly SHA before restore; fixture/outdated contract/regression/infrastructure separately, gold/threshold/Skip do not cure an error. An assigned transfer/QA/repair includes the build, discovery, tests and the correction of a filter, fixture or expected value according to an independent contract; a repeated permission for this is not needed. Compare the mandatory names with discovery and the results of the same build, keeping the whole assigned coverage. Hand over to the author any unavailable source data, a disputed contract or the need for a new API/scientific experiment; do not replace them with a convenient analogue. With the current task for documents only, a run is not permitted. The terminal of the same handle, a report in Russian, STOP/NEXT are immediate; future checks remain UNRUN.
<!-- EXECUTOR-CONTEXT-120:END -->


<!-- BEGIN audit-91-applicability -->
## Addition of 28.10: the actual output and the provenance of the readings

From the frozen tokenizer/framing to model/trainer the actually obtained IDs, masks and boundaries are passed; the saved tensor serves as the oracle and not as a replacement for the output of the link being checked. A Partial-path/component PASS does not close the learned consumer. The evidence kind and the real calls are recorded separately from structural zeros; without an extension of the assigned training budget.

For FIX-SEP the original data, the doses, the model, the domain area and the oracle of the owner are kept. This is an addressed condition of a future acceptance, not evidence of an already passed check and not a new run. The source of the error and the exact repairs are in [91/92](92-positive-transfer-followup-plan-2026-10-28.md).
<!-- END audit-91-applicability -->


<!-- BEGIN audit-84-applicability -->
## Clarification of the execution by the audit P02/P08/P09

Separate the exact bytes of prompt/response, the readout positions and the actual loss function. A saved skill may be diagnosed by the same reader, but response-position scoring does not mean response-only SFT. The counterexample of P08/P09: the native full-sequence TrainSupervisedNextTokenStep was executed with the erroneous phrase exact response masks. Do not change the original training target for the sake of making the label agree; keep the training, the state and a separate correcting receipt.

Applicability: FIX-SEP. The ground and the addressed checks are in [plan 85](85-reporting-sampling-cache-repair-plan-2026-10-27.md) and [the common contract 03](03-test-and-execution-contract.md). This is a strengthening of the setup, not a statement about the presence of a defect in every given source and not a new run. The initial experiment/budget/admission status are preserved; a continuation of a missed stage uses the same trained state; a new independent program must contain the assigned real training. On STOP/NEXT, follow the direct instruction of the user; do not continue the former task.
<!-- END audit-84-applicability -->


<!-- BEGIN audit-87-applicability -->
## Acceptance and the state of training: the audit of 28 October

Record exactly the function of the training loss and the assigned trainable recipient; a response-position reader does not mean a response-only loss. The counterexample P11: full-sequence SFT and the single embedding recipient; the row "the same q/v keys" was incompatible with PRIMARY. Before/after require the same set of unique RowId, Kind and gold; an equal Count does not protect against a lost row.

Applicability: FIX-SEP. The control of the report: the exact panel, a real training stage, a terminal completion and the performed mandatory checks are separate fields; the success of one axis does not equal the overall admission. The requirements of [plan 88](88-gradient-warmup-transfer-repair-plan-2026-10-28.md) are added to the original recipe, do not change the historical results and do not assign a repetition of the training. The checks of a saved receipt use the raw of the already performed training; a new independent program must contain the assigned Train. If a new call of the model is needed, first assign the full budget explicitly, and do not hide it in the diagnostics. This is a preventive applicability, not an established defect of every given source. STOP/NEXT and the waiting for the original process handle from the card are preserved.
<!-- END audit-87-applicability -->

**Addition of P07, 27 October:** [83](83-learned-bpe-boundary-transfer-addendum.md) links the learned BPE, the independent source bytes and the actual response target indices; one receipt belongs to FIX-PD. The helper of this plan uses the bytes of the canonical Vocab, not the length of a separately decoded token. P07 does not permit replacing the joint-LF SFT with segmented DPO: each reader keeps its own framing and gets the actual training IDs. If the boundary is not confirmed, stop/readout is not admitted; the native full-sequence SFT is not cancelled. The new RU/HE checks are NOT_RUN for now; [82](82-positive-transfer-delta-audit-2026-10-27.md) limits the measured conclusion to an ASCII fixture.

<!-- BEGIN audit-79-followup -->
## A clarification after the later corrections and P03–P05

Extend the match of the framing to the termination contract. P05 kept the donor prompt but replaced the 1-token consumer with an 8-token EOSnull one and declared '+' lost because of '+x…'. Before/after must keep the same stopping; a new variable-length answer requires its own trained termination. Gold does not control the length of the generation; correct first characters are not equal to a whole answer. A check of the formatter on saved data is not called a new training experiment.

The grounds are [79](79-followup-transfers-and-learning-audit-2026-10-27.md), the addressed plan is [80](80-followup-repair-plan-2026-10-27.md). This is a change of the requirements and of the status by the sources read; checks that were not applied are not declared passed. The card's own budgets and historical results are kept.
<!-- END audit-79-followup -->

<!-- BEGIN audit-76-specific-controls -->
## Clarification based on the new audit of 27 October: FIX-SEP

<!-- OWNER-CONTEXT-120 --> **Self-check of the chosen section:** TOK/LEARN by contract 120 in the entry of the file; this row's own source/caller/data/dose and negative+positive are obligatory. Do not reopen an old completed result; on a failure keep input/expected/actual/stack+SHA, do not change the oracle for the sake of green. Examples of another owner do not add checks or Train to this section.

The ground is [76](76-new-transfers-and-experiment-evidence-audit-2026-10-27.md), the repair is [77](77-new-transfer-repair-plan-2026-10-27.md). This is a protection against a repetition of a verified error of another transfer, **not a statement that a defect was found in the implementation of every ID**. The card keeps its own data, algorithm, criteria and limits; additional Train/Forward are not assigned by this insertion.

**M — the metric is bound to the actual stage of training.** For the training loss/reward record the state on which it is computed, separately from the number of the weights published after the update. At DpoTrainer the last StepMetrics is pre-update; do not call it an evaluation of the final checkpoint. The example P02: B already started with margin 0.002773 after SFT; the ratio of the last values ×3.22 is not equal to the ratio of the DPO increments. Any comparison of an acquisition/repair uses each stage's own before and the same reader. DPO Accuracy=(reward_margin>0) means an improvement relative to the reference, and not a correct answer: T2 has policy chosen−rejected=−0.1827326 with a positive reward. TRAIN/EXAM correctness and the saved logP remain separate fields. If this card compares mathematically equal optimizations, keep its A/B equality; do not require an artificial growth of accuracy and do not add a post-update Forward when the needed reading is already provided for.

**W — the report must be reproducible by its own source.** Do not close a correction only by a manual replacement of JSON/Markdown: check the current writer that will create the next report. Attempted, completed updates, diagnostic/model calls and native memory fits are different things. An unmeasured resource is null/NOT_MEASURED, a measured zero is a separate outcome. The control of a refusal goes through the real producer/handler of the result; a ready hand-written JSON proves only the format. After an error of the report do not repeat the training that already took place. A unit check of the producer without Train is not a new experiment; a new experimental program contains an assigned training part.
<!-- END audit-76-specific-controls -->

**The boundary between a reader regression and a new programme, 27 October 2026.** The 6Forward/0Train assigned below check the production readout of a donor that has already been really trained; they are a regression fixture and not a new training experiment. The historical 120 SFT updates of §1 confirm the origin of this donor; they must not be recorded as newly performed updates. If a new experimental programme SEP is assigned separately, it must include its own real training section following the original, with a separate budget; a launch of a Quality reader alone does not satisfy this requirement.

For the repair itself, A(no-LF)/B(LF) get the same weights and independent expected IDs from the SFT framing. After Save/Load the comparison reads the actual payload; the restorer does not complete the answer from the Abs/Sign fixture. The comparator takes into account the sequence profile, the target count and measured/not_reached separately from correctness. These clarifications do not change the budget of the diagnostic unit/regression and do not give it the right to launch repeated training.

**Clarification of the execution, 27 October 2026.** Here the reader is corrected, therefore the weights of A/B must be the same, without Train between the no-LF and the LF reading. The expected response IDs are derived from the pinned SFT input and the independent framing contract, not from the logits of the corrected reader. Do not declare a full correct teacher-forced answer a free generation. The qualification of the donor stays one-time and passes the ready receipt to the consumers N63C/repair; it is not launched anew in every card.

Common examples of a right and an erroneous check are in [contract 03§24](03-test-and-execution-contract.md#transfer-audit-20261027). This is an addition to the plan; new checks were not launched now.

ID: **FIX-SEP**. Date: **25 October 2026**. Status: **a candidate correction of the measurement of the training result; the implementation has not been performed**. The only positive ground is the completed **SEPARATOR-FORMAT-MISMATCH-01 / SEP01 / experiment 133**. The code and the results were checked at `ce76f597a81221abe0224d4d09d5a77d99e0b47e`. This is a plan; it does not launch training, does not accept a model into the product and does not change old experiments.

## 1. What we correct and why it belongs to training

In SFT the request and the correct answer were joined with a line break. The panel checked the answer without this line break. At the first position the model predicted exactly the missing separator, and the instrument declared that the answer was not learned. On the same trained weights the correct framing of the input removed both false errors.

This is not a new ability of the model: **the way of reading an already acquired result is corrected**. The check takes a direct part in training: `RunProducer` uses its `AllCorrect` to decide whether to continue SFT. Therefore the candidate is admissible under the user's rule about the loading/measurement on which the training process depends. An arbitrary report that is not connected with training must not be corrected under this ID.

The topic of the training is a **programming language**; the task is the reproduction of two short C# functions from the file name. The recipient is two independently trained models of one configuration `rp01-csharp-small/v1`. The configuration name `code-documentation` does not turn this particular training set into a check of the quality of documentation. The mechanism is a real native SFT with LoRA; the area of the correction is the framing of the sequence and the reading of the answer positions. The transfer to translation, kNN, other tokenizers and free generation is not measured.

### The measured ground

Primary sources: [the SEP01 report](../../../../experiments-v2/RP01-MICRO/SEP01/results-01/report.md), [the full raw](../../../../experiments-v2/RP01-MICRO/SEP01/results-01/separator-format.json), [the code of the instrument](../../../../experiments-v2/RP01-MICRO/SEP01/host/SeparatorFormatProbe.cs), [the card of the original experiment](../experimets/cards/SEPARATOR-FORMAT-MISMATCH-01.md). For a stable reference to the original slice: [the raw at ce76f597](https://github.com/lubochka/llm_mvp_core/blob/ce76f597a81221abe0224d4d09d5a77d99e0b47e/experiments-v2/RP01-MICRO/SEP01/results-01/separator-format.json).

| Indicator | A: the panel without the separator | B: the SFT format with LF | The admissible conclusion |
|---|---:|---:|---|
| Abs, correct answer tokens | 22/23 | 23/23 | One false reading error is removed |
| Sign, correct answer tokens | 20/21 | 21/21 | One false reading error is removed |
| In total, only these two readings | 42/44 | 44/44 | +2 tokens, +4.545 percentage points; the weights are the same |
| The rank of the first correct token Abs / Sign | 5 / 100 | 1 / 1 | The error of the first position depends on the left context |
| The match of the target IDs of the answer | identical | identical | The denominators are comparable in this experiment |
| Additional updates for the A/B comparison | 0 | 0 | These are two readings of one state and not two new trainings |

Before these readings the experiment really performed **120 SFT updates: 60 for each row**, LR `0.003`; also counted are 26 diagnostic Forward, 0 DPO steps, 0 Generate, 0 external teacher calls. The last full-sequence loss: Abs `0.00084102585`, Sign `0.0007748399`. The time of the whole experiment is `189.7799817 s`, the peak working set `637665280 B`; there are no separate A/B time/allocation comparisons. The untrained base was read only in format A: **B-before is not measured**. It is forbidden to write `0/44 → 44/44` as an observed acquisition in the B format alone.

The useful indicator is the correctness of the measurement of the acquired answer and its fitness for the stop condition. A growth of the task accuracy is not required to recognise this axis as a success. All other indicators and deteriorations are shown next to it. **The saving of the number of steps, CPU/RAM, free answers and the quality outside TRAIN are not measured.** The word "success" gives no permission here to transfer a new DPO format or to switch on a new stop policy in the product.

## 2. Novelty and the only owner

55 documents of the current catalogue and 11 documents of `fixes-based-on-experimentsperiments` were reconciled. The external [54§2](../fixes-based-on-experimentsperiments/54-correction-collision-measured-followup.md) already noted the difference between `Prompt + LF + Response` and the exact DPO without LF, but directly called it an **unmeasured cause**. SEP01 now measures the sufficiency of this cause. The new contribution of 62 is the exact reading profile, the connection with the stopping, the repeated use of two trained states and the native test contract.

This is not FIX-N63C: the correction of a stale Response stays in [17](17-dpo-sft-correction-collision.md). This is not FIX-SC: the shift of input/target and the capacity of the exact DPO stay in [57§3](57-native-transfer-contract-gaps.md#3-fix-sc-a-consistent-shift-the-execution-version-and-the-cache-identity). This is not FIX-TS: the snapshot of the tokenizer stays in [28](28-dpo-tokenizer-snapshot.md). There is no new common router or importer here.

The attachment `Pasted text (2)(1).txt`, lines 642–664, already lists the local uncommitted `59-collision-repair-transfer.md`, `60-backward-softmax-scratch.md`, `61-initial-gradient-owned-copy.md`. The remote slice does not provide their content. The numbers 59–61 are not taken again; these topics are not declared new. On meeting the local changes the executor keeps them and adds only delta62, without reset/checkout/deletion.

## 3. The concrete code and the chosen change

All line numbers below refer to ce76f597. The new classes and tests are marked as **planned** and not as an existing API.

### 3.1. The native SFT already uses LF; its training data do not need to be changed

[IncrementalTrainer.cs:402–403](https://github.com/lubochka/llm_mvp_core/blob/ce76f597a81221abe0224d4d09d5a77d99e0b47e/14.ContinuousLearning/Training/IncrementalTrainer.cs#L402) calls:

```csharp
session.Tokenizer.Encode(string.Concat(example.Prompt, "\n", example.Response))
```

Through `tokenSequences[index]` these IDs reach `_supervisedTrainingStepExecutor.Execute` in lines 657–662. [Trainer.cs:102–108](https://github.com/lubochka/llm_mvp_core/blob/ce76f597a81221abe0224d4d09d5a77d99e0b47e/04.TrainingLoop/Trainer.cs#L102) builds the inputs from `ids[0..N-2]` and the targets from `ids[1..N-1]`.

**The decision:** move this exact assembly into a planned internal `14.ContinuousLearning/Training/SupervisedTextSequence.cs`, method `EncodeJointLf(BpeTokenizer tokenizer, string prompt, string response) : IReadOnlyList<int>`. The version of the profile is `sft-joint-lf-v1`. The result must coincide with the former single `Encode` in all IDs. Keep the checks of length, weight, admission and cancellation and the order of mutations. Do not add to the ordinary training path a repeated encoding of the prefix, a computation of metrics or a hash of large states: these operations belong to diagnostics.

This helper is a deterministic representation of data and not a trainable selector. The training is still performed by the native `Trainer`. No new factory/DI service, new matrix or new LoRA is needed.

The namespace is `ContinuousLearning`. In `14.ContinuousLearning/ContinuousLearning.csproj` there is already `InternalsVisibleTo("LlmFromScratch.Tests")`; the helper stays internal, the public API is not extended for the sake of a test.

### 3.2. The SFT check must read exactly the inputs and targets of SFT

[SeparatorFormatProbe.cs:394–422](https://github.com/lubochka/llm_mvp_core/blob/ce76f597a81221abe0224d4d09d5a77d99e0b47e/experiments-v2/RP01-MICRO/SEP01/host/SeparatorFormatProbe.cs#L394) trains the LF sequence, then calls `Read(... batches[rowIndex] ...)` and checks `if (own.AllCorrect) break;`. The `batches` are built by the exact DPO materializer without LF. The measured correction is implemented separately in `ReadTrainingFormat`, lines 450–497.

**The decision:** create a planned test helper `Tests/ExperimentFixes/SupervisedResponseReadout.cs` and use it in the new native fixture and in the future acquisition harness 62. It gets the **SFT token IDs that were actually passed**, prompt/response, the tokenizer identity and an explicit profile. From these IDs it builds the shift exactly as the native Trainer does; it chooses the target positions of the answer after the confirmed boundary of the prefix. The A-reader stays a named diagnostic control `dpo-segmented-no-separator`; its result does not control the stopping of SFT.

The check of the boundary is mandatory: `Encode(prompt + "\n")` must be an exact prefix of the full SFT encoding. If it is not, return `response_boundary_unresolved`, do not remove the first token and do not set `ResponseStart` from the length of a separately encoded prompt. This is a refusal of **response-readout/stop eligibility** and not a new prohibition of the existing full-sequence SFT. The helper must not drop a training row from the native training because a diagnostic boundary is absent.

The indices are defined without ambiguity. Let `N = fullIds.Count`, `P = Encode(prompt + LF).Count`. For `0 <= i <= N - 2`: `inputs[i] = fullIds[i]`, `targets[i] = fullIds[i + 1]`; the answer mask on the **shifted targets/logits** equals `P - 1 <= i <= N - 2`, the denominator is `N - P`. For Abs these are positions **11…33**, 23 tokens; for Sign, **8…28**, 21 tokens. The condition `i >= P` is wrong here: it will lose the first answer token again. The prefix and the equality of the actual IDs to the result of the joint Encode are checked before Forward.

The A-reader gets `Concat(Encode(prompt), Encode(response))`, the boundary `Encode(prompt).Count` and the same next-token shift. It needs no new rejected row and no admitted DPO pair: this is a named control of the representation and not a call of DPO training. In the historical instrument Forward got the full sequence, and the last logit was not evaluated; the new reader passes only the shifted inputs, as the native Trainer does. The causal mask must preserve the previous answer positions; this is checked by the expected token/rank results and is not declared an already performed native transfer.

If A and B are compared diagnostically, check the equality of the sequences of the **target IDs of the answer** and not only of their number. A mismatch is `different_target_sequences`, without a numeric A/B verdict. The case is possible with another BPE; two successful SEP examples do not prove that the boundary is preserved universally.

The planned types:

| Type / method | Contract |
|---|---|
| `SupervisedTextSequence.EncodeJointLf` | One native Encode; the same LF and the same list of IDs that IncrementalTrainer has now |
| `SupervisedResponseReadout.Prepare` | `OperationResult<ResponseReadoutMaterial>`; input: the actual IDs, the tokenizer, the source texts, the profile; result: shifted inputs/targets, the indices of the answer targets, the tokenizer identity, the digest of the sequence |
| `SupervisedResponseReadout.Evaluate` | Native `LlmModel.Forward(training:false)`; correct/total, per-position target/argmax/rank, full teacher-forced match; also the response mean logP and the mean NLL over the same target-mask from the logits already obtained, aggregation=`mean_response_log_probability`; 0 additional Forward/updates |
| `SftAcquisitionStop.IsSatisfied` | A planned test/harness predicate: true only with a compatible profile, a nonzero denominator and a full match of all answer targets |

A clarification of the result of `Evaluate` for repeated use in N63C: the planned readout returns `ResponseTargetCount`, `ResponseMeanLogProbability`, `ResponseMeanNll`, `ScoreAggregation` together with the positional results already described. For each chosen target compute `logit_gold − logsumexp(logits_row)` in a stable way, through the subtraction of the max, then average only over the response target-mask; the NLL equals minus the mean. Prompt/padding are not included, the denominator is nonzero and coincides with correct/total. Use the same single Forward: a second reader, a repeat of Generate or an additional pass for the sake of the NLL is not needed. This is a diagnostic NLL of the correct answer, not the full-sequence weighted loss of the last SFT-step and not the native DPO reward. The unconfirmed numeric LF-NLL is recorded as the result of a future reading and is not equated with the historical producer loss. The accounting of §6 stays as before: one Quality fixture, 6 Forward, 0 updates.

`SftAcquisitionStop` is not introduced as a new production stop policy: at present the shown loop of `IncrementalTrainer` has no such decision. First the correct measurement contract is transferred; the effectiveness of an earlier finish is a separate question that is not yet measured. The historical SEP01 runner/result stays unchanged.

### 3.3. The exact DPO has a different current contract

[DpoExactPairMaterial.cs:19–22,64–78](https://github.com/lubochka/llm_mvp_core/blob/ce76f597a81221abe0224d4d09d5a77d99e0b47e/11.DPO/Models/DpoExactPairMaterial.cs#L19) sets `segmented-byte-BPE-v2`, `prompt-response-segments-no-separator-v2` and a separate encoding of prompt/chosen/rejected. `ComputeDigest` binds the framing, the objective, the texts, the tokenizer and the masks.

**The decision:** keep this format, digest and objective. The new helper does not insert LF into the exact DPO, does not rewrite the assessed prompt and does not change the reference/cache identity. The DPO-score stays an evaluation of the preference in its own profile; the SFT-readout stays a check of the learning of another, explicitly named profile. A change of the DPO framing needs a separate measured factor and a new agreed version, which SEP01 does not provide.

## 4. Why this is mathematically correct

With fixed weights the answer probabilities depend on the whole available left context. In the usual autoregressive notation:

\[
\log p_\theta(y\mid x,s)
=\sum_t \log p_\theta(y_t\mid \operatorname{encode}(x,s),y_{<t}).
\]

Here `s` is the actual separator/encoding profile. A missing LF changes the condition, and the joint and the separate BPE encoding can additionally change the token IDs. The check `p(y|x)` does not have to coincide with the check `p(y|x,LF)`, even with the same weights and a literally identical answer. The correction does not "hint" the answer: gold is used only for the teacher-forced diagnostics, as in A; no new row is added to the learner.

In the book by Giansalvo, [Theorem 9.5, printed p. 282 / PDF 318](https://github.com/lubochka/xiigen-planning/blob/8ee6745378e9b8213ad9c58a302bd11a6b268277/llm%20mvp/math-theory/giansalvo-transformer-vol1/source/0318-0324-ch09-mlm-graph-feedforward-and-softmax.md#L22), `δ = z − t` and `∂L/∂W_D = Aᵀδ` are shown for softmax-cross-entropy. The theorem describes the MLM-head of BERT; it **is not a theorem about our SEP experiment or about an autoregressive E2E**. The common part applied here is the dependence of the signal on the representation of the context `A` and on the prediction `z`. A substitution of the context changes the conditional distribution being checked. The observed size of the effect is taken from SEP01 and is not derived from the book.

This is especially important for [FIX-N63C](17-dpo-sft-correction-collision.md):

\[
m_\theta(x,s)=\log p_\theta(y^+\mid x,s)-\log p_\theta(y^-\mid x,s).
\]

From the same `s` in the two arms it **does not follow** that
`m_B(x,LF) − m_A(x,LF) = m_B(x,∅) − m_A(x,∅)`.
A change of the context does not have to be one and the same additive constant for chosen/rejected or for different states. Therefore the phrase of the historical report of 133 "the gap of the formats cancels out in a comparison" is not accepted as proof of the transferability of all collision margins. The saved comparisons stay facts of their own no-separator profile; their values and signs in the LF profile are not measured. A repeat of the whole thread is not assigned by this clarification.

### Clarification of 25 October: a correct format does not guarantee the stability of another metric

The later [report CDG63/139, lines 150–157](../../../../experiments-v2/RP01-MICRO/CDG63/results-01/report.md) keeps the conclusion of SEP01/133: the comparison of the formats was performed on the same weights, with the exact 23/23 and 21/21. The correction of this reader is still a priority and does not depend on a future selection of a collision schedule. Do not retrain the ready SEP payloads in order to check the withdrawn comparisons 134–138.

At the same time the agreed framing and `training:false` do not turn the score into an estimate that is independent of the phase of the schedule. If the observation is denoted as `m_s(t)=μ_s+b_s(t)`, then the difference of the endpoints also contains `b_B(t_B)−b_A(t_A)`; without a separate justification it must not be identified with the constant advantage `μ_B−μ_A`. This is an algebraic description of a possible mixing of effects, not proof of the existence of a stationary μ and not an estimate of the variance. [The limitation and the change of the future comparator59](59-collision-repair-transfer.md#endpoint-comparison-limit) keep the measured axes separate. Neither the new helper nor the existing native learning Fact gets additional training, Generate or averaging runs. The result of 133 stays a success of the measuring instrument, not proof of the comparative quality of a scheduler or of free generation.

### Addition of 26 October: fraction from the same logits and a correct comparison

[141/CDG65](../../../../experiments-v2/RP01-MICRO/CDG65/results-01/report.md) confirms the usefulness of recording the share of correct tokens without a new Forward: use the already provided correct/total from `Evaluate`. Add a named computed `ResponseCorrectFraction` at total>0; keep the integers themselves. An empty denominator does not turn into 0. This is an extension of the same readout and not a second scorer; Quality62 stays 6F/0updates.

[63](63-paired-learning-effect-and-factor-contrasts.md) separates the stability of the paired difference from the fluctuations of the level, and the macro fraction from the pooled counts. Both historical141/142 readouts use their own no-separator material; their numeric 117/121 and 121/121 do not become the expected values for the LF-reader. 142 detects a large effect through margin too, therefore a blanket replacement of margin with fraction is not assigned. The correct format of 133, a nonzero gold and a comparison of matched results are different conditions; none of them replaces the others. The two helpers have different owners: this file reads real logits, 63 processes only values that are already recorded.

## 5. The saved data and the restoration without new training

The future fixture root: `Tests/Fixtures/ExperimentFixes/v1/SupervisedFraming01/`. Create `manifest.json`, `rows.json`, `historical-readout.json` in it; do not duplicate the large weights. The manifest refers to two **existing** LFS payloads and defines two separate model instances.

| Artifact | The exact source / the expected identity |
|---|---|
| Abs weights | `experiments-v2/RP01-MICRO/SEP01/results-01/producer-abs.bin`; SHA256 `59810def905c4ead2f22985c5e1d525f59feb45590256eca8b492a293206d44f`; 47,899,519 bytes |
| Sign weights | `experiments-v2/RP01-MICRO/SEP01/results-01/producer-sign.bin`; SHA256 `af714d961cc8d2cdc22a245afe3202e71564e9c5ac5f50dd09a8f7af4db426e4`; 47,899,519 bytes |
| Config | `config/code-documentation/generation-v1.json`; SHA256 `e1f960b8c7d883f84c9b4e55d24c7284794cee2fecfd71beac5835d199746f40` |
| Tokenizer identity | `e51c91d85ec486863f1862e49b378fa9f34873ee31a993114ba41995f38e5066`, from the actual verified config loader; do not train another tokenizer |
| Initial root manifest / weights | `c5f4f7da80f427b8e9aac1dabded5849f0cbc6cb444b99d2bf7daac44ec0246d` / `a65887cc9d97c793d00e77632013adeba5e2d36efd7e6cebe7e49ba8a9b37911`; the existing loader uses them only to create a compatible topology |
| Corpus source | [correction-collision.json](https://github.com/lubochka/xiigen-planning/blob/8ee6745378e9b8213ad9c58a302bd11a6b268277/llm%20mvp/design%20to%20code%20session/replanning/possibleDifs/2026-10-20-learning-ingress-and-retention-review/ingress/fixtures/correction-collision.json), SHA256 `fcf2e07aa283ad40622b7c05eee738d0c490c5c2448f686fde935775ecff1992` |
| Historical raw | SEP01 `separator-format.json`, Git blob `9b162d69ec2eb1592bb95d6359645b5d63d5263f`, SHA256 `e87aa38e1cff86a343276cc17c8d54f4572eb0afb24c6d148929a73f75af462a` |

The fixture texts are given in full:

| Model instance | Prompt | Response | Full SFT length / prefix / response targets |
|---|---|---|---:|
| Abs | `// file: Abs.cs` | `static int Abs(int n)=>n<0?-n:n;` | 35 / 12 / 23 |
| Sign | `// file: Sign.cs` | `static int Sign(int x)=>x<0?-1:1;` | 30 / 9 / 21 |

An additional connection, checked on 25 October at `7e79eb156f418dc76d699966ca948d4616b36cdd`: the CDB01 `authority-acquired.bin` has the same pointer blob `bdac5a6faced90cb8dc35618f737a3e69db955af`, the same payload SHA-256 and the same size as the Abs-state above. [17§11](17-dpo-sft-correction-collision.md#n63c-fixed-gold-readout) uses this for the check of retention without a repeated acquisition. The payload was not restored in this session; the common OID does not permit sharing a mutable model instance or transferring the absent moments. FIX-SEP itself keeps its former 6 Forward / 0 updates.

Do not mix the rows during the restoration: the Abs-state was trained on Abs, the Sign-state was trained on Sign. They must not be declared one model that knows both functions. Magnitude and Negate are not added to TRAIN; the executor does not invent new "useful" examples.

The exact restore: use the existing `CodeDocumentationGenerationConfiguration.ReadVerified` and `CodeDocumentationRepositoryOwnedModelCheckpointStartService.PrepareStart` in the same way as `SEP01/host/SeparatorFormatProbe.cs:612–638`; check config/tokenizer/55 named parameter entries/39 base parameters. **After** the q/v LoRA topology is created, load the assigned `producer-*.bin` through the native `LlmModel.LoadCheckpoint`. After the loading do not reinitialise the adapters. The native API and the check of the full-checkpoint are in [LlmModel.cs:1095–1192](https://github.com/lubochka/llm_mvp_core/blob/ce76f597a81221abe0224d4d09d5a77d99e0b47e/03.TransformerModel/LlmModel.cs#L1095).

H512/V629/C2048/L4/Q8/KV2/FF1408, q/v LoRA rank8/alpha16/dropout0. The optimizer moments, the scheduler cursor and the RNG after 60 updates are **not saved by these weights-only files**; do not declare a full continuation of SFT, do not create a new AdamW under the guise of a restore and do not repeat the acquisition. A read-only Forward(training:false) needs compatible weights/topology/tokenizer; this is a separate right to use the fixture and not a production mutation authority.

In the documentary session the Git LFS pointers, their OID/sizes, the exact bytes of JSON/config and the readings of the raw were checked. The 47.9 MB payloads themselves were not loaded into a model; the native restore was not performed. Before a future launch the LFS payloads themselves are needed, not the 133-byte pointer. Missing/hash mismatch → a concrete `missing_or_incompatible_fixture`; without a bootstrap, a deletion of the previous results or a false PASS.

## 6. Testing on the principle of the experiment

The main regression uses an existing trained state; **new training updates: 0**. The causal link with training is provided by the original 120 updates, the saved learned states and a real call of their native Forward. This is not an experiment with the answers `0→0` and not a replacement of the learner with a constant.

Create `Tests/ExperimentFixes/SupervisedFramingTests.cs`, `SupervisedFramingFixture.cs`, `SupervisedResponseReadout.cs`. Use the real `ProjectReference` from the existing `Tests/LlmFromScratch.Tests.csproj`; the B-reader calls the production `SupervisedTextSequence`, not a copy of the corrected algorithm. For A the former, explicitly named diagnostic no-separator reader is kept.

All new tests have the namespace `LlmFromScratch.Tests.ExperimentFixes`. **Quality is exactly one `[Fact]`** `SupervisedFramingTests.SavedStates_ReadBothProfilesColdRestoreAndStop`: it performs the first three checks of the table one after another, keeps the readouts locally and writes the receipt once. Do not turn these checks into independent facts with a repeated loading/Forward. Contracts does not launch this Fact and does not read a Quality receipt that has not been created yet.

| Test | The behaviour checked | Budget |
|---|---|---|
| The A/B assertion inside the Quality Fact | Abs A 22/23, B 23/23; Sign A 20/21, B 21/21; the targets are equal, the first position changes, the others do not get worse | 4 Forward, 0 updates |
| The ColdRestore assertion in the same Fact | New native instances from the same files; B23/23 and 21/21, the same IDs/positions | 2 more Forward, 0 updates |
| The AcquisitionStop assertion in the same Fact | On the already computed B results it is true; the A profile, empty targets, an inconsistent tokenizer/boundary do not give true | 0 Forward, 0 updates |
| `JointLfEncoding_EqualsIncrementalTrainerInput` | A spy on the existing `_supervisedTrainingStepExecutor` sees the exact IDs, LF and the unchanged weight; the helper does not change the old full-sequence contract | A small wiring test, 0 real updates; not a separate learning PASS |
| `BoundaryMergedByBpe_IsNotScoredAsResponse` | The existing BPE with a merge across the boundary; the diagnostic returns `response_boundary_unresolved`, the native training IDs stay available | 0 model Forward/updates |
| `ExactDpoFraming_RemainsNoSeparator` | The current segmented IDs, masks, framing/objective/digest; there is no added LF | The existing focused DPO contracts, not new training |

The quality fixture in total: **6 native Forward, 0 Backward, 0 optimizer, 0 Generate**, two rows and two independent models, once per execution of the fixture. The other assertions read the saved results. The native tensor hash before/after confirms the absence of mutation; do not present the absence of an optimizer change as a check of moments that do not exist. This is a bounded test repair, not a new 120-step experiment.

The Contracts filter is set in advance: two new Facts `JointLfEncoding_EqualsIncrementalTrainerInput`, `BoundaryMergedByBpe_IsNotScoredAsResponse` and exactly four existing methods of `LlmFromScratch.Tests.DpoExactPairMaterialTests`: `Segmentation_DoesNotMergeAcrossAssessedBoundaryOrAddSeparator`, `Masks_IncludeFirstAndLastResponseExcludePromptAndRightPadding`, `Commitment_IsStableAndBindsRawSegmentsAdmissionAndTokenizer`, `Capacity_ExactBoundaryAcceptedAndBothModelLimitsEnforced`. Masks has three InlineData, therefore this is **6 existing cases + 2 new cases = 8 Contracts cases**. Build the filter from the full `FullyQualifiedName=` of these six methods with `|`, not from the name of the whole class. The Quality filter is only the full FQN of the one Fact above. The Trainer/EmptyPairs tests mentioned below are preserved contracts and not additional assigned training runs.

The wiring case uses the existing `TinyTrainingFixtureCL` from `Tests/ContinuousLearningTests.cs:7036–7121`, the row `Example("BUG", "prompt", "response", 0.75d)` and the internal constructor `IncrementalTrainer` with a new recording `ISupervisedTrainingStepExecutor`. Its `Execute` saves IDs/weight and returns a finite loss without a call of the native Trainer; the DPO pairs are empty. Compare the captured IDs with the former single `Encode("prompt\nresponse")` and the weight `0.75f`. Use the connection scheme from `CreateTrainerWithStepExecutorCL:5704–5716`; do not import the private/file helpers as an accessible API, place the new minimal spy in its own test file. This is one Tiny fixture and 0 real neural updates, not proof of training.

The exact negative BPE case: one `BpeTokenizer.Train("\n\n\n\n", 257)`; prompt `"p"`, response `"\n\nb"`: two LF in the answer, three in the full text. The only merge `(10,10) → 256` is reachable inside a whitespace chunk: `Encode("p\n") = [112,10]`, `Encode("p\n\n\nb") = [112,256,10,98]`. Before `b` the regex `\s+(?!\S)` steps back by one LF, therefore the full chunks are `p`, two LF, one LF, `b`; two LF in the full text would not be enough for this purpose. The prefix check returns `response_boundary_unresolved`, 0 Forward, but the full joint IDs stay available for SFT. Do not try to get an LF→letter merge through RegexSplitter and do not change the two SEP training examples for the sake of this engineering guard.

The accounting of Contracts: the existing DPO guards call **7 small BPE Train**; the Tiny wiring fixture, 1 more (`"tiny tokenizer corpus",256`, without merges); the whitespace case, 1 more. In total **9 BPE Train in 8 cases**, 0 neural Forward/Backward/SFT/DPO updates. Quality does not call BPE Train: it loads the original tokenizer. These are two test processes, one Contracts and one Quality; Report does not launch a test process. The whole sequence must not be called "without training a tokenizer", and these synthetic guards must not be counted as a new useful training result.

On repeated use of `SupervisedResponseReadout` in [N63C](17-dpo-sft-correction-collision.md#n63c-fixed-gold-readout) the source of the IDs is named `acquired_gold` and the role is `retention_gold`: the reader gets the checked IDs of the original correct answer and not the current stale row A. This is a measurement of retention, therefore its gold is set before the intervention; the actual IDs of the next training step are checked separately through the wiring. Do not change the purpose of `SftAcquisitionStop` and do not switch on a new stop policy in the 20-step collision test. The additional digest assertion uses saved data and creates no new Forward inside SEP.

In the future harness `SftAcquisitionStop` is applied at the stage that really performs SFT, with the same actual IDs. Under this plan the correctness of the predicate on a qualified state is checked, **not the number of lessons saved**. To claim an earlier stop, a separate, explicitly chosen training experiment with measurements at intermediate states is needed; the current budget does not include it.

### Which failing tests to mend and which to keep

There is no fresh log of failures in this documentary session. The following rules are a classification assigned in advance and not a statement that the tests are red now.

1. If a test of SFT learning uses DPO material without LF, correct its preparation of the inputs/target mask and name the profile explicitly. Do not replace the expected `23/23` with `22/23` and do not ignore the first position.
2. In [DpoExactPairMaterialTests.cs:49–60](https://github.com/lubochka/llm_mvp_core/blob/ce76f597a81221abe0224d4d09d5a77d99e0b47e/Tests/DpoExactPairMaterialTests.cs#L49), `Segmentation_DoesNotMergeAcrossAssessedBoundaryOrAddSeparator` **stays as before**. Its failure after an LF insertion into DPO means a wrong implementation of 62 and not an outdated expected value.
3. `Masks_IncludeFirstAndLastResponseExcludePromptAndRightPadding`, `Commitment_IsStableAndBindsRawSegmentsAdmissionAndTokenizer`, `Capacity_ExactBoundaryAcceptedAndBothModelLimitsEnforced` stay protective contracts of the exact DPO. Do not disable them for the sake of the new SFT reader.
4. [IncrementalTrainerDpoWiringTests.EmptyPairs_PreserveSupervisedPathWithoutDpoExecution](https://github.com/lubochka/llm_mvp_core/blob/ce76f597a81221abe0224d4d09d5a77d99e0b47e/Tests/IncrementalTrainerDpoWiringTests.cs#L440) keeps its purpose; a separate new spy test checks the IDs. Do not present a fake executor as proof of training.
5. `TrainerTests.SupervisedSteps_DoNotAdvancePretrainingCounterOrScheduler` is kept. The new reader must not advance either the SFT or the pretraining counters. Do not mend the wide suites of other owners before this factor is checked.
6. Missing LFS/an incompatible loader/a build error is an error of the input or of the environment, not an absence of training of the model. Keep the concrete stderr and mend only the permitted precondition from 03; do not change the numerical expectations.

## 7. The connection with the route "prompt → domain → result"

The owner of the whole chain stays [20 / FIX-E2E](20-prompt-domain-e2e.md). SEP does not change the selector and does not add topic classes. Only the observation of an already called neural handler is clarified:

- `routing_correct` confirms the choice of the topic;
- `domain_invoked` confirms the real receiver;
- `teacher_forced_response_correct` refers to the explicit checkpoint/tokenizer/sequence profile;
- `answer_correct` refers to the actual Generate/domain function and is not filled in from the teacher-forced array.

For a recipient with `sft-joint-lf-v1` the diagnostics use this profile; an exact-DPO recipient keeps `prompt-response-segments-no-separator-v2`. The choice of the profile comes from the server-owned fixture/handler binding, not from the user's text. In the same existing E2E receipt add `sequence_profile`, `sequence_digest`, `readout_mode`, `response_target_count`; after a cold restore reconcile them before the comparison of quality. If an existing Q1–Q6 has no such neural recipient, `FIX-SEP=not_applicable`; do not insert Abs/Sign instead of the subject task and do not launch new training for the sake of filling in the column.

```mermaid
classDiagram
    class IncrementalTrainer
    class SupervisedTextSequence {
        EncodeJointLf()
    }
    class SupervisedResponseReadout {
        Prepare()
        Evaluate()
    }
    class SftAcquisitionStop {
        IsSatisfied()
    }
    IncrementalTrainer --> SupervisedTextSequence : actual training IDs
    SupervisedResponseReadout --> SupervisedTextSequence : same profile
    SftAcquisitionStop --> SupervisedResponseReadout : qualified result
```

The last two classes belong to the test/training harness and not to a hidden runtime routing. For the original experiment the two model states are separate; this diagram does not depict one universally trained model.

## 8. Execution, waiting and the report

The current phase is planning only. The following commands are **a future interface after a separate assignment of FIX-SEP**, not an existing ready runner and not a command to launch the experiment now.

Working directory: `C:/Projects/llm_mvp_core`; branch `codex/dpo-implementation`. Provide `Tests/ExperimentFixes/Run-SepReadout.ps1` with the parameters `-Phase Contracts|Quality|Report -RunId <id>`. The output: `experiments-v2/RP01-MICRO/SEP-NATIVE/<RunId>/`. The ID is **strictly the one passed in**, without an automatic substitution; the first launch below uses `results-01`. Contracts creates a new root/launch receipt with CreateNew; when the root is occupied it stops with `run_already_exists`, keeping the old results. For a separately assigned repeat all three commands use one and the same next ID, recorded before the launch; delete nothing. Contracts executes only the listed tests; Quality, one fixture with 6 Forward; Report reads the receipt again without Forward. The script records the directory and the handle before waiting. The new source files stay in Tests/14.ContinuousLearning, not under deep experimental scaffold copies.

The command after the implementation:

```powershell
Set-Location C:/Projects/llm_mvp_core
powershell -NoProfile -ExecutionPolicy Bypass -File Tests/ExperimentFixes/Run-SepReadout.ps1 -Phase Contracts -RunId results-01
powershell -NoProfile -ExecutionPolicy Bypass -File Tests/ExperimentFixes/Run-SepReadout.ps1 -Phase Quality -RunId results-01
powershell -NoProfile -ExecutionPolicy Bypass -File Tests/ExperimentFixes/Run-SepReadout.ps1 -Phase Report -RunId results-01
```

Quality requires a successful Contracts receipt and creates its phase-subdirectory once; Report requires a terminal Quality receipt and writes separate artifacts of the same run. A repeat of Quality on an occupied run is forbidden. A finite runtime deadline of 10 minutes is set for the command, the build separately; a timeout is a reason to check the same process handle and not a permission for a second launch. Do not copy the text of another tool as if the API existed: first discover the available launch/wait/status and read their schema. With `functions.exec → Script running with cell ID`, wait through `functions.wait` of the same cell; with `exec_command.session_id`, through `write_stdin` of the same session. In another environment use the documented equivalent. Wait for a live process in the same turn with bounded waits of up to 60 seconds, with short updates. An empty log and the timeout of a separate wait do not prove a failure. Busy polling, second launches and the final message «жду» (waiting) while a worker is active are forbidden. The source of the common rule: [31-tool-discovery-and-wait](../experimets/31-tool-discovery-and-wait.md).

**STOP/NEXT is immediate.** On a direct STOP cease the actions and new calls; on NEXT go to the named ID without finishing the previous report, fix, commit or cleanup "just in case". Do not repeat the incident from item 13 of the user's assignment. The canonical Next of 62 is **FIX-KHE** in [the registry](01-registry.md); when only one ID is ordered, the completion is END. Do not choose the next experiment by the number of an old story.

The model of the executor is the current model and effort of the session by default; the executor does not choose another model for itself. The data roles are separate: **the choice of the training task and the independent evaluation of the quality are performed by CODEX with `astra 6 ultracode`; an external open Chinese model creates the DPO pairs.** 62 does not require new generator/evaluation calls; the synthetic historical fixture is not renamed into an accepted teacher DPO pair.

The mandatory skills before the implementation: `docs/skills/trainable-architecture-decision-SKILL.md`, `phase-planning-SKILL.md`, `plan-review-SKILL.md`, `code-examination-SKILL.md`, `prompt-patch-authoring-SKILL.md`, `human-readable-architecture-audit-SKILL.md`, `human-communication-GLOSSARY.md`, `test-failure-triage-SKILL.md`. The common instructions of the experiments do not permit changing the source evidence, continuing after STOP or extending the budget.

The report is **in Russian**, `report.md` + `receipt.json`: a clear conclusion; the profile/domain/two models; the A/B correct/total table and the first-token ranks; prefix/target equality; the saved IDs and source/assembly identities; the actual 0 updates / 6 Forward; cold restore; all limitations; separately, the status of the native implementation and the generator provenance. For a test repair name the exact old wrong assumption, the new oracle and the preserved DPO invariants. Do not present teacher forcing as Generate and do not ascribe to 62 an effect on memory/speed.

### The former prompt of the full transfer. The current remainder is [124 → Q06](#q06-min)

> The current entry of this task to hand over (02.11.2026): read in full the card C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/62-supervised-framing-and-learning-readout.md. A fresh full reading of AGENTS/CLAUDE and of the main skill stack: C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/120-executor-context-and-test-repair-contract-2026-11-02.md, §1; additional roles and the result of their application: C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/experimets/40-effective-executor-context-2026-11-02.md, §2; the check of applicability and the analysis of failures: C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/experimets/codex-42-postmerge-executor-checks-2026-11-02.md. The short lists of skills below only supplement this entry. Only the ID/stage directly assigned by the user is executed; the old imperative "implement/launch" does not permit execution under a documentary order. The data, one factor, the model, the commands, the budget and the good/bad examples are taken from this full card; an unresolved contradiction is not resolved by fitting gold, by new training or by a mechanism of another owner.
>
> Perform only the explicitly assigned FIX-SEP according to 62 and the common 02/03. Before the implementation is assigned, documents only. After the assignment: canonical root C:/Projects/llm_mvp_core, the same branch, the default model of the session, Russian report.md/receipt.json. Read the listed skills, IncrementalTrainer:402–418/657–662, native Trainer:67–147, exact DPO:19–22/64–78, the SEP source and the two saved states. Create only the named SFT helper, native tests and a bounded runner; keep the old experiments/results and the local 59–61. The texts of the two rows, the LFS OID, the profile, the restore and the budget are fixed in 62. The production SFT token IDs must stay the same; do not change the DPO newline/masks/digest. Quality: one fixture, 6 Forward, 0 updates/Generate; do not replace a missing payload with retraining. Recognise any measured improvement of a useful axis within its area, show the other deteriorations next to it. Do not cure an error of the source format by lowering the expected values and skipping the first token. Wait for the active command with the supported wait in this same turn; do not busy-poll and do not relaunch. The user's STOP/NEXT are immediate, do not finish the previous task after the switch. When a single assigned ID is completed, END; in an assigned programme take the next stable ID only from the registry. On a conflict with local files keep both deltas, do not delete and do not overwrite the work of others. The choice/evaluation of DPO is CODEX astra6ultracode, the creation of DPO is an external open Chinese model; no such calls are required for this fixture. Return concrete results and limitations; do not claim an early speed-up of training or a product E2E that you did not measure.

## 9. The historical criterion of the full transfer

The readiness of transfer 62 is checked by the exact correction of the reader/stop predicate, a byte-equivalent native SFT input, the preservation of the exact DPO contracts and the restoration of the two learned states. A nonzero learned result is mandatory; the absence of a suitable state is not masked by `0→0`. The full E2E, new DPO labelling, an earlier stop and a common policy for correcting a collision stay independent areas. The decision on the implementation of a concrete candidate is made by the user.
