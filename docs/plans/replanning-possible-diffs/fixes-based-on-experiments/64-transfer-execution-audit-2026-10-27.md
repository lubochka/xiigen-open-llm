# Audit of the execution of the transfers of 26 October 2026

The date of the audit: **27 October 2026**, Asia/Jerusalem. The checked source: `4ce8bdd0dd3942a20b32c569c2b0f0c37894dd23`, branch `codex/dpo-implementation`. The volume is **17 transfers from Luba's message and the classification of three neighbouring experimental commits**. This is an audit of the source files, tests and saved evidence; builds, tests, discovery, inference and training were not launched here. The absence of all possible errors of the product is not claimed.

The practical result: the transfers really contain code changes, but the completion of the full contract of the check is not confirmed. Two concrete defects of memory tests were found, a divergence of the transferred ATS factor from the experiment, a gap between the checked SVD helper and the real Run, and also a missing confirmation of the training/state/consumer. The order of the corrections is in [65](65-transfer-repair-plan-2026-10-27.md). The other applicable cards are strengthened with counterexamples; the common contract is [03§24](03-test-and-execution-contract.md#transfer-audit-20261027).

## What was checked and what counts as proof

The parent read the product diff of the ten transfers WC/KHE/KS/IM/KR/BPE/BW/AST/HNQ/PQ, the corresponding tests, the addressed fragments of the owner plans, the real calls and the primary reports PQ/HNQ/AST/BW/MKSC/WC/KR. For KHE/IM/BPE, the code/test and the evidence pins of the owners were checked; not all of their raw runs were analysed anew. The independent researcher `/root/transfer_math_audit` checked ATS/MB/RRD/CS/LC/SVD/HCL; its exact references, mathematical analysis and limitations are in [a separate packet](audits/2026-10-27-math-transfers-review.md). This is one independent packet on seven transfers and not an independent check of all seventeen or N cycles.

The presence of the source of a test is not counted as its passing. The messages of the transfer commits claim successful builds, tests and some mutation checks; they were read as reports of the author and not as results independently reproduced here. For example, KHE checked a mutation of clearing the memory; KS, the removal of the target projection/the descent into nested bodies; PQ, arithmetic and structural mutations. These are not the counterexamples R1/F5 for which gaps are found below. In the checked assigned places `artifacts/fbe/` and `Tests.Support/ExperimentTransfer/` were absent; in `Tests/ExperimentFixes/`, `WikiFeatureReuseLearningTests.cs` was found. This is an absence of the assigned confirmations at these paths, and not proof that nobody launched the tests anywhere. The untracked learning-sets/training-artifacts of others and the changes of Tests/Fixtures that appeared during the audit were not used as completed results of the transfer.

The skills were read in a targeted way: architecture, planning startup, plan review, generated-code review, readability and the glossary of human communication; the huge AGENTS/CLAUDE and skills are not claimed to be fully loaded. The active phase is reading and Markdown. No conclusions below are a fresh runtime failure or a runtime PASS.

## The matrix of the actual transfer

"The code is introduced" means that a concrete commit and an implementation were found. "The check is incomplete" does not automatically mean a wrong algorithm.

| FIX / experiment | Commit | Where it is introduced and what is visible in the code | The part not closed |
|---|---|---|---|
| WC / WC01 | `4cb23f0f7e8` | ProjectWikiRequestRoutingTrainableModel.Train prepares the features once per row before the epochs | There is an independent historical state oracle; acquisition/readout, cold restore, public gate and costs are explicitly deferred by the test itself |
| KHE / KH-EXT-01 | `73a86de4658` | SemanticCompilerFacade.TrainMethodKnn admits ≥4 real adjacent same-file pairs | The refusal is checked, but the positive replacement-test repeats the same set and does not detect a no-op; F2 |
| KS / MKSC01 | `4f85ac9c7d7` | Separate ExtractWithTargetScope / TrainWithTargetScope / facade ingress; only Next gets the outer-body scope | The refusal test then retrains the memory; F1. The opt-in k=1 is intentional, the default k=5 is not qualified |
| IM / IDENTITY-M1-01 | `e2b844f5068` | FindLearnedPair restricts kNN to the FlowRef already chosen; PlanMachine calls this method | There is no full proof of the assigned restore→GeneratePlanAsync→wrapper; the direct reader tests stay partial |
| KR / KR01 | `a88c019acce` | The Reader uses the same C#/ .NET replacements as the writer | The test creates the profiles manually instead of loading the pinned trained payload; F5 |
| HCL / HCL01 | `f5c5049337b` | The local-history reader of module 34 is corrected; Run uses the common mechanism | The new synthetic panel does not cover the whole historical 7/152/16 panel and its provenance; it is not neural RP01 |
| SVD / SVD01 | `3852e774fa9` | The directed and symmetric readers in module 34 are separated; the current Run calls the directed one | FitFixedTraining duplicates the training core of Run; the new tests bypass the real Run; F4 |
| LC / LC-REF-CACHE | `8056157ed88` | The reference-score cache is connected to DpoTrainer | Metrics do not replace full state parity; the negative lifecycle/authority/rollback need coverage |
| CS / CS01 | `91154df3311` | The causal-score path is introduced into SimdOps/TensorOps/CausalSelfAttention | Local numerical/gradient tests do not replace the assigned restored SFT steps and the full state/consumer contract |
| RRD / RD01 | `416a64d7e0e` | The last axis of Sum is read as a contiguous row | The former last-axis/keepDims scope and a native restored SFT qualification are needed |
| MB / MB01 | `39330a83a58` | The Mean backward of the last axis uses row addressing | Full state parity and the preservation of the fallback are needed; a primitive test by itself is not a qualified transfer |
| ATS / AT01 | `046e0ded876` | The generic Transpose is changed: int[rank] is reused | This is a different implementation relative to the rank4 swap1↔2/direct formula of the experiment; F3 |
| BPE / BPE-NO-MATCH-COPY-01 | `f317cd7ee32` | MergeChunk returns the same list when the pair is absent | There is no strict full old→new tokenizer golden and no native resource receipt; identical candidate fits do not prove legacy parity |
| BW / BW01 | `8565b6cdb32` | Duplicates of chunks are represented by multiplicity; the first-occurrence order is kept | There are particular weight/tie tests; the full old state/ordered merges and the two native resource profiles are not confirmed |
| AST / AST01 | `d28c925795a` | The cache of sibling fields per tree is applied in TrainFromSource and in the multi-file facade | Direct vectors/ParentWalks do not protect the whole facade batch/readout and both narrow/wide resource profiles |
| HNQ / HNQ01 | `a37d0b9f52a` | The norm of the query is computed once in GreedySearch, SearchLayer, SelectNeighbours | The whole path genuine lesson insertion→trained representation→index→old/new HNQ answers is not there |
| PQ / PQ01 | `4ce8bdd0dd3` | The query bigram set is created once in Predict, after the empty guard | A private signature does not prove the cost; the full PQ128/32 acquisition/readout/cost qualification is absent |

The side E05 fits in Compile are already accounted for in the owners 26/35/37; this is a checked existing reservation, not a new finding and not a ground for declaring the MethodKNN EXAM a training one for its table.

For PQ/HNQ/BW/AST the conditions of mathematical equivalence were reconciled: query/input is unchanged inside a call; the sequence of float accumulation for the norm is the same; the sum of multiplicity equals the number of original occurrences; the sibling count/position depend on one immutable tree. These are arguments about corresponding computations, not new measurements of speed or quality.

### Three neighbouring commits — experimental results

| Commit | Content | The status in this audit |
|---|---|---|
| `a23026550e6` | Experiment 144, the saturation of the dose | Not an additional production transfer |
| `e585a3290e5` | KNN-DOMAIN-PRINCIPLES-01 | A separate experiment; a production constructor is not confirmed by this list of transfers |
| `f1309ffb219` | KNN-DOMAIN-CONSTRUCTOR-ROUTE-01 | A separate experiment; the routing of the constructor is not declared connected to ProductHost |

A look through the changes of these three commits outside the experimental source folders found required-changes.md and not a new production constructor. Their full experimental methodology was not part of this audit of the execution of the seventeen transfers. The positive results are kept; the absence of a production integration does not cancel them.

## Concrete findings and corrections

<a id="f1-ks-retention"></a>
### F1. The check of the preservation of the KS memory masks its possible loss

**High priority, a test defect.** [MethodKnnTargetScopeLearningTests.cs](../../../../Tests/MethodKnnTargetScopeLearningTests.cs), source lines 148–172: after the refusal at 159–167, TrainMethodKnnWithTargetScope is called again at 170. Even if the refusal had cleared the table, this training would have returned it to four pairs, and the assertions171–172 would have passed. The comment about the kept scoped answer is not supported by a reading of the answer.

Repair: keep the injected predictor, take its four correct answers before the refusal, then check the same answers and the ordered memory **immediately after** the refusal. Do not do a repair-fit. After this, separately go through the real Compile on the given C#-marker query. This is not an established loss of memory by the current product: the current guard branch exits before Train; what is established is a test that will miss such a regression.

<a id="f2-khe-replacement"></a>
### F2. The KHE check does not distinguish repeated training from skipped training

**High priority, a test defect.** [MethodKnnAdmissionLearningTests.cs](../../../../Tests/MethodKnnAdmissionLearningTests.cs):99–116 presents TrainableBatchSource twice and expects the same counts/answer. The implementation "do not train any more after the first load" would satisfy this scenario.

Repair: the second admissible presentation must have four Guard targets instead of four Loop. According to [CanonicalType](../../../../12.SemanticCompiler/Prediction/MethodKnn.cs):297–309 If+Ret gives Guard. What is expected is Loop→Guard through Compile, still four pairs. For the refusal, check the literal correct Loop and not merely non-null. The historical one-class panel stays a check of retention, not of generalization.

<a id="f3-ats-factor"></a>
### F3. ATS does not transfer the narrow factor that was measured

**High priority as regards the accuracy of the transfer; a numerical defect is not established.** AT01 measured the rank4 swap1↔2 with a direct address formula and an unchanged fallback. In [TensorOps.cs](../../../../00.TensorCore/Core/TensorOps.cs):868–898 the common Transpose is reworked: the array of coordinates is reused, but the generic division/modulo and FlatIndex remain. [Plan 45](45-attention-transpose-strides.md) kept the common branch.

Repair: return the planned bounded fast path and the former fallback. If the generic optimization is kept as a separate idea, it needs its own small experiment and must not appropriate the success of AT01. The exact proofs and the mathematics of the indices are in [the independent packet](audits/2026-10-27-math-transfers-review.md). The gain of this optimization on its own was not measured by this session.

<a id="f4-svd-consumer"></a>
### F4. SVD tests a different training input than the real Run

**Medium priority, an integration gap and code duplication.** E10 contains FitFixedTraining and a separate counts→PPMI path in Run; the new tests use the first one. What remains common is TruncatedSvd. The current Run chooses ArgmaxDirected correctly, but a future return in it to the symmetric reader will not make the helper tests red.

Repair: a common training core and one explicit directed consumer for the fixed panel and Run; the symmetric API is kept separately. Check a non-symmetric directed matrix and the input of the real Run. Do not ascribe to this module the work of the neural RP01 or of the common prompt→domain router. The references to the exact lines are in [the packet of the seven transfers](audits/2026-10-27-math-transfers-review.md).

<a id="f5-evidence"></a>
### F5. Some of the tests give a narrower proof than the card requires

- [BpeNoMatchCopyTests.cs](../../../../Tests/BpeNoMatchCopyTests.cs):56–67 compares two fits made by the new version. They can change the merge-order in the same way. Round-trip32–51 does not prove the old table of merges either. A pinned historical tokenizer and exact IDs are needed.
- [RouterLearnedKeyReadingTests.cs](../../../../Tests/RouterLearnedKeyReadingTests.cs):145–166 constructs the profiles manually. This is an admissible reader contract, but not a check of the restore of the learned KR01 payload. The name of the source in a string field does not replace provenance.
- [PosQueryBigramTests.cs](../../../../Tests/PosQueryBigramTests.cs):192–205 checks a private parameter type. Building the HashSet inside every iteration would keep this signature. Actual operation/cost observations in the training readout are needed.
- [WikiFeatureReuseLearningTests.cs](../../../../Tests/ExperimentFixes/WikiFeatureReuseLearningTests.cs):24–27 **honestly** leaves readout/cold restore/gate/receipts outside the implemented volume. Its fixture SHA was checked by reading: `e684017bcf44cb96c2951e2a49926d08cc9a869f38e5f229bedcda8cc23f8210`; this is a positive example of an independent state oracle that needs to be supplemented and not deleted.
- For LC/CS/RRD/MB/ATS the assigned training from a restored state and the full consequences of the update remain unproven; for HCL/SVD, the original historical panel. Equal mean metrics can hide different parameters or errors of the rows that compensate each other.

It is not claimed here that the listed microtests are useless or that the product is necessarily wrong. What is established is the exact boundary of their proof and the corresponding part of the original plans that is not closed.

<a id="f6-plan-state"></a>
### F6. Old commands can mistakenly call an already optimized HEAD the baseline

**High priority for the next execution.** README/registry and the cards kept "the implementation has not been performed yet" and the recipe of a baseline before the product diff. In [03](03-test-and-execution-contract.md) the original §9–11 and [51](51-pos-query-bigram-reuse.md):167–202 recorded baselineCommit=HEAD before the change. After the listed commits this command will already choose B.

Repair: the current statuses and links are entered into README/registry/the cards, the common §24 separates the first implementation from the later qualification. The old results and budgets are not erased. A concrete later qualification uses an explicit pair of source revisions and a common test harness; A=B is inadmissible. An absent old native receipt is not "restored" by renaming a historical experimental report.

## The limitations of the consumers and of the breadth of the audit

The nearest places where a success could turn out to be false were checked: KS changes only Next, not the query features; IM filters the FlowRef already chosen without adding it to the query; KR keeps the former confidence floors, the refusal on weak/tied evidence and the known DomainHint/substring boundaries. The MethodKNN Mixed fallback already gives 2/4 in the original panel; this is not an acquisition from zero. The AST/POS caches are not a new trained domain selector.

HCL/SVD are current algorithms of the experimental module 34. KS is deliberately opt-in at k=1. IM was found in the real OrchestrationPlanMachine, but the helper test does not prove the whole final rendering/receiver. The full public chain prompt→domain→model→update of only the chosen state, the external execution by specialists and the common export-accuracy policy are **not confirmed** by this local audit.

A broader audit may find errors in the routing, in the publication/rollback of checkpoints, in the contention between owners and in the joining of several optimizations. Only the stated nearest boundaries were checked here; this is not a claim that the whole architecture is sufficient.

## Primary sources for a repeated reading

- The Product/test changes are the 17 commits listed above and the source HEAD above.
- [PQ raw/report](../../../../experiments-v2/RP01-MICRO/PQ01/results/attempt-0001/report.md), [HNQ](../../../../experiments-v2/RP01-MICRO/HNQ01/results/report.md), [AST](../../../../experiments-v2/RP01-MICRO/AST01/results/attempt-0001/report-for-user.md), [BW](../../../../experiments-v2/RP01-MICRO/BW01/results/attempt-0001/report-for-user.md).
- [MKSC](../../../../experiments-v2/RP01-MICRO/MKSC01/results/attempt-0001/report-for-user.md), [WC](../../../../experiments-v2/RP01-MICRO/WC01/results/attempt-001/report-for-user.md), [KR](../../../../experiments-v2/RP01-MICRO/KR01/results/report.md).
- For KHE/IM/BPE, the source pins and payload paths in the former owners 26/48/12; for the seven mathematical ones, the independent packet. The references to an experiment do not mean a repeated launch of it.

No new hypotheses or quality indicators were invented here. Only the documents of the audit, of the repair plan and of the applicable cards were changed. A future execution requires a separate direct order, stays on a concrete ID and does not launch the whole queue automatically.
