# 104. Audit of the transfer and of the reliability of the experiments — 30 October 2026

<!-- EFFECTIVE-AUDIT-2026-11-01:START -->
## The current reconciliation — 1 November 2026

Core `790228c256168a336b01abae4387e28391048c0c`: **6 DONE / 2 PARTIAL / 1 OPEN / 1 CONDITIONAL** in the queue of 102. R2 is accepted; R6 does not close reference-only imports and a legacy terminal without a new claim; R7 keeps the constant-tie defect. Therefore neither the old 5/3/1/1 nor the late 8/0/1/1 is the current acceptance.

- [107 — the evidence, the accepted transfers and the accuracy of P55–P81](107-transfer-and-experiment-audit-2026-11-01.md).
- [108 — the concrete owners, decisions and closing checks](108-addressed-repair-plan-2026-11-01.md).
- [109 — the addressed additions to 89 cards and the check of their preservation](109-card-hardening-and-coverage-2026-11-01.md).

All earlier slices below remain history at their dates. This block does not assign a new scientific NEXT, a launch or a repetition of training.
<!-- EFFECTIVE-AUDIT-2026-11-01:END -->

## An addition at the publication: new commits after the main audit

The documentary package is agreed with core `aab5e5143f2516b92b42ce82606759bb6b4ef0b2` and planning `9b58737da5183da37af5685e86f9e89d3eabe895`. The main audit below relates to `cbf3b1d...`; its initial 16 observations are kept. During the preparation three new core commits appeared, which are taken into account separately:

- `2afbfd7d43c0c5048c0e1454ff26593cb7bdfd4f`: the evaluators P30/P40 are implemented, the saved controls pass. R7 is now **PARTIAL**: a new independent no-Train counterexample showed that a constant tie `(BM25,KNN)=(1,1)` of both candidates is wrongly counted as `INFORMATIVE_FACTOR_PANEL`. The absence of a proof of a strict winner does not prove a change of the winner.
- `aab5e5143f2516b92b42ce82606759bb6b4ef0b2`: R8 is **DONE in the assigned scope**: the P31 effective reader with a hash-bound correction, an explicit choice of the compatible version and a refusal of incompatible corrections. The source and the five saved PASS controls are checked; a repeated execution of R8 itself is not claimed here.
- `d190722004b0bc45e4ef343e3824d84e343c0374`: P53 appeared. The saved report shows a partial recording of a spoiled batch into the native live state (+5 records), while the experimental clone-then-commit leaves 0; the valid control gives 3/3 in both arms. This is a new experimental result, not a production fix. The actual expense of 14 training attempts/24 flow queries stated in the report is kept, the initial budget 9/18 is not passed off as the actual one.

**The current status of 102 at the publication slice: 5 DONE / 3 PARTIAL / 1 OPEN / 1 CONDITIONAL.** The historical 4/2/3/1 below relates strictly to the initial audit. The R7tie-case and the positive controls were executed separately with `Train=0`; they do not change the initial budget of the scientific experiments. The proofs and the reproducers are in the [folder of the audit](../../../../experiments-v2/_audits/2026-10-30-transfer-execution-audit/README.md).

Sources: [AlphaPanelEvaluator](https://github.com/lubochka/llm_mvp_core/blob/aab5e5143f2516b92b42ce82606759bb6b4ef0b2/experiments-v2/RP01-MICRO/P3001/verdict/AlphaPanelEvaluator.cs#L154-L165), [P31 controls](https://github.com/lubochka/llm_mvp_core/blob/aab5e5143f2516b92b42ce82606759bb6b4ef0b2/experiments-v2/_runners/R102-R8-EFFECTIVE-RESULTS-RESOLVER-attempt-0001/P3101-acceptance-controls.json), [P53 report](https://github.com/lubochka/llm_mvp_core/blob/aab5e5143f2516b92b42ce82606759bb6b4ef0b2/experiments-v2/RP01-MICRO/P5301/results/attempt-0001/report.md).

## The decision on the initial slice cbf3b1d

The transfers were really performed; a part of the corrections is confirmed by the behaviour of the current code. However, the presence of commits for 14 rows of the queues 88/95 does not mean the completion of the whole work. In queue 102 at the checked slice **4 items are completed, 2 are partial, 3 are open and 1 is conditional**. In addition, repetitions of the same errors in neighbouring owners, incomplete savings of the state and violations of single execution in separate runner scripts are found.

The corrections must be continued by [the addressed plan 105](105-addressed-repair-plan-2026-10-30.md). The updated requirements are directly in the cards P01–P64; [106](106-card-hardening-and-coverage-2026-10-30.md) explains the coverage and the limits. The new repair plan does not change the scientific NEXT in the execution index and does not permit a repeated training of the old attempts.

### The checked slice and the way of checking

| Source | Recorded state |
|---|---|
| `llm_mvp_core`, `codex/dpo-implementation` | `cbf3b1d834cbf28baa2bb13baeb1bddc17e21019` |
| `xiigen-planning`, `llm_plan3` | `3b7537c267e45002ebab4f44845fe4ce92f204f9` |
| Date of the audit | 30.10.2026, UTC |
| The last additional commit | P52 about the tense mark from rejected; already included, although it was absent in the list that was sent |

The check compares the initial hypothesis of possibleDifs, the current card, the executed host and raw, the native owner, the ordinary consumer and the limits of the saved state. The project skills of architectural analysis, of planning and of plan checking, code examination/review, experiment design/measurement, prompt patch authoring and human-readable architecture audit are used. Their application is expressed in the addresses of the owners, in executable counterexamples and in the separation of an observation from its cause.

95 elements of fixes-based-on-experiments are inventoried (93 flat files and two directories), the possibleDifs tree and the last 40 records of the history. This is **not** a statement about a semantic check of all 558 elements of possibleDifs or of all old experiments. The deepened analysis concerns the queues 88/95/102/103, the changes listed by the user, the connected current owners and the experiments in the table below.

Isolated C# checks on the sources of this SHA are performed: .NET9, without third-party packages, **16 confirmed observations**. Of them 10 confirm working invariants, and 6 reproduce defects. These are not "16 green product tests". The reproducer contains the unchanged native files; only the file of the common contracts is shortened to the necessary interfaces, which is noted in the manifest. For the public SemanticCompilerPipeline the real router, extractor and projector are used; only the sinks of storage/journal are substituted. In every process of the reproducer one TrainStep of a tiny ProbeNN was performed for a numerical check of the derivative. There were three diagnostic executions in all: the primary 13 observations, the extended 16 and the final 16 on sources reconciled byte for byte; in total 3 ProbeNN updates. This is not a repeat of the scientific P48. The large training programs and the full ProductHost/solution test suite were not launched.

Separately Python recomputed the saved P25/P49/P50/P52. A recomputation of the raw confirms the arithmetic but is not a repeated independent training. The local receipts, the sources of the checks and the manifests are attached to the package of the audit.

## 1. What already works

| Correction | Confirmation at the current slice | Limit of the statement |
|---|---|---|
| Duplicates of the normalized example ID | `same-id` and its Trim variant are rejected; the consistency of the counters is checked | Does not prove the isolation of a mutable answer |
| An explicit `FromCopy` for KNN | A mutation of the input DTO and of the received DTO does not change the next answer | Only the overload with an assigned right copy policy |
| `PredicateDatasetRouter` | Own copies of features/labels; null and a late error of a new batch keep the memory; a valid Train replaces the table | Does not extend automatically to another `RouteClassifier` |
| The actual number of neighbours | One found neighbour gives its vote, and not a division by the requested k | Does not prove the generalisation of the trained router |
| HNSW/BruteForce vector ownership and shape | A mutation of the initial vector does not change the record; a wrong length is rejected; a valid HNSW save/load works | A separate graph structure has a new gap F10 at load |
| RNG by fields | The current helper compares the structure/keys/seed/cursor, and not ToString of the collection | Source/test review; the full cache parity suite was not launched here |
| Native child exit | The common runner keeps the nonzero code of the run before a discovery error | Does not correct every separate runner automatically |
| P25 checkpoint | In the raw cold0/24 → trained19/24 → restored19/24; the answers before/after matched 24/24 | Five wrong answers matched too; this is the checkpoint API, not any export/import |

Sources: [KNN owner][S1], [snapshot policy][S2], [dataset router][S3], [RNG assertions][S4], [common runner][S5], [P25 raw/report][S6]. A part of the confirmations is obtained by execution; a part by a direct reading of the current source and of the saved receipts, as noted in the table.

## 2. The historical remainder of queue 102 at cbf3b1d

| ID | Status at the checked SHA | What remains |
|---|---|---|
| R1 | DONE | The uniqueness of the normalized ID and the four counters are already implemented; do not assign again |
| R2 | PARTIAL | The explicit copy policy works; the old overload by default accepts an unknown mutable output with shared ownership |
| R3 | DONE | The dataset router owns the input arrays |
| R4 | DONE | The dataset router keeps the old model at a refusal of a batch |
| R5 | DONE | The RNG is compared by fields; commit 703e3c5 |
| R6 | PARTIAL | f, the priority of the real exit, is closed by 5068766; a–e remain; add a check of the separate P50/P52 entry points |
| R7 | OPEN | Effective evaluators P30/P40 by raw observations |
| R8 | OPEN | The P31 resolver of the versioned numerical correction |
| R9 | OPEN | The ordinary compiler calls the keyword overload; the learned route is not consumed |
| R10 | CONDITIONAL | Only the remaining empirical question after a repair of the setup; this is not an obligatory repeat of every experiment |

The old `done=0, remaining=10` in 102 is outdated. Table 103 answers historically correctly about the presence of commits and itself limits its conclusion. Its 14 slots are not 14 independent improvements: warmup is present in both queues, one slot records a HOLD of the RNG boundary, and the reachability check ended with a negative result. [The initial queue 102][S7], [map 103][S8].

### What the closure of the 14 rows of 88/95 means

| Queue / slot | Commit or result | The accepted statement |
|---|---|---|
| 88/1 warmup | `2a8d9a0fbf` | The first step of SFT is corrected; the common owner Trainer |
| 88/2 P05 | `8649f0790f` | Eight receipt controls; do not declare them a permanent regression set |
| 88/3 P11 | `9e91fdb1a6` | The controls of the corresponding receipt are kept |
| 88/4 P10 | `8bfede6f24` | The numerical conclusion is corrected: the measured factor is 3.713, not the promised ≥4 |
| 88/5 DPO | `cfef8a9650`, `1cb9c87ec9` | Permanent tests of the native composed gradient and of the embedding reachability are added; a production repair is not claimed |
| 95/1 warmup | `2a8d9a0fbf` | The same transfer; do not double the number of improvements |
| 95/2 sampler fallback | `e9e491d009` | The invalid top-tail fallback is corrected; the sampling-policy claim is limited |
| 95/3 metadata | `51add391e2` | Another owner is corrected: `TransformerEmbeddingKnnLogicalUnit` |
| 95/4 DPO ref cache | `9c0edc7f80` | After an accepted restore the reference-score cache is cleared |
| 95/5 consumers | `2b804e4e74`, `4b40c25cb8` | The native sampler composition and the chunked cache have consumer checks |
| 95/6 pruning | `cf8f286e5a` | The reachability control is executed; protected removals prevented=0, there is no positive effect |
| 95/7 shape admission | `fd6054de53` | There are positive/negative controls; valid admission 8→9 |
| 95/8 RNG boundary | `7d0817d469` | The native/adapted difference is recorded, HOLD; not a native exact-resume PASS |
| 95/9 source/run binding | `7d0817d469`, the continuation 72b | The real part is implemented; R6 contains the concrete unfinished remainder |

This is a source/history audit, and not a repeat of the full test set of every listed commit. The new defects below do not automatically cancel the neighbouring corrections with another owner.

## 3. Open findings

### F01 — the default KNN still gives out a mutable answer by a shared reference · P1

The old public `Train` calls `ResolveDefault`. For an unknown mutable type the fallback chooses `DeclaredShared`, where storage/read return the initial object. The reproducer accepted such a lesson, got the same output reference and after a change of `Steps` read `CORRUPTED_BY_READER` from the memory. The explicit `FromCopy` passed both mutation controls.

The new tests for an unsupported mutable type check the explicit `KnownImmutable<T>` and a null policy, but allow the old overload `declared-shared`. They do not close the initial promise to own the mutable payload by default. [S1], [S2], [S9].

In a bounded inventory of 94 files of the production areas 21/18/23/50 no direct call of the plain `KnnLogicalUnit<TInput,TOutput>.Train` is found. Another `TransformerEmbeddingKnnLogicalUnit<string>` occurs there. A mutable plain caller is found in the experiment P39; P50 uses an explicit copy policy. Therefore a defect of the public API and an incomplete acceptance of R2 are proven; a corruption of the current ProductHost by this concrete path is **not established**. Before a breaking change a full caller inventory is needed. The plan: for an unknown mutable type require an explicit policy before the memory is built, keep the immutable allowlist; qualify the explicit shared mode separately.

### F02 — the neighbouring RouteClassifier repeats the alias and the clearing before a refusal · P1

`29.SemanticCompiler/Routing/RouteClassifier.Train` executes `_train.Clear(); _train.AddRange(examples);`. The inner `int[]` stay the property of the caller. In the native probe a change of the first training array changes request 2 from PLAN to CODE_Q. `Train(null)` refuses, but the next access gives NOT_TRAINED: the former memory is already removed. [S10].

The correction of 22.PredicateDatasetRouter is right and is not reopened. The same contract of ownership/atomic publication is required for **another owner**: check and copy the whole new table, then replace the accepted one; keep the valid replacement. The repair is mandatory before this learned path is connected to the facade.

### F03 — the ordinary Compile does not read the trained decision · P1, the remainder of R9

The real `SemanticCompilerPipeline.Compile` calls `Classify(string[])`, which uses predicate words. `Train` fills the table for another overload, `Classify(int[])`. In the probe one and the same router after a change of the training label returns PLAN→ARCH through the trained overload, but the ordinary `Compile("fix null")` stays BUG→BUG. This is a directly reproduced break of the consumer path. [S10], [S11].

Along with this the source review found a separate working learned branch in `23.SemanticCompilerAdapter/DomainClassifierUnit`, through the compatibility wrapper12. The conclusion about the bypass relates exactly to 29.Compile, and not to all product routes. The result of an inner learned test must not be transferred to another public path without an end-to-end trace. It is necessary to choose the existing owner extraction/routing, to check the compatibility of the schema and to assign an observable fallback; the connection must not turn an unknown input into an invented confident answer. Also do not mix this owner with the keyword wrapper from 22.AgentAlgorithms.

### F04 — ProbeNN uses already changed weights in backprop twice · P1

`TrainStep` updates W2 before the computation of dH and W1 before dEmbedding. The repair recipe of P48 illustrates only the first place. Finite differences on one pre-step state gave the maximal absolute error: embedding **0.02029646**, W1 **0.01132778**, W2 **1.57×10⁻⁷**. This is an actual check of the native method with lr0.1, a small fixed network and one step, and not an estimate of the quality of the training. [S12].

The needed sequence is forward → all gradients on the old weights → application of all updates. The acceptance covers embedding/W1/W2 and the whole step; a fixed output loss alone is not enough. Which share of the NaN in P48 is caused by exactly this defect is not established; the correction does not guarantee the stability of the initial lr0.05.

### F05 — the protection of the common runner does not cover the real entry points · P1

In P50/P52 an existing claim is deleted as allegedly left by a dead process, without a check of PID+start/terminal/ownership. The code admits a second launch into the same directory while the first one is still alive. The fact of a simultaneous collision is not established by the journal; **the possibility follows from the branching in the source**. In P50 two sequential main executions under attempt-0001 are actually confirmed; the first one ended with exit0, then the repeat was permitted by the presence of an archived status. [S13], [S14].

The common R6 is also partial: the PS1 of P20/P21 state attempt-0002, but the C# saves into the hardcoded attempt-0001; the mandatory parent metrics of P20 is marked optional; consumed-launch is not recorded atomically before the process; the entry DLL/runtimeconfig is checked, but not all the recorded dependency DLL/deps; the import scope is not equal to the full evaluated MSBuild graph. Keep the corrected priority of the real exit. [S5], [S15], [S16].

A common contract with an executable test of every entry point is needed. A CreateNew terminal after the training protects the late write, and not the budget that is already spent.

### F06 — P50/P52 do not leave a restorable state of the learner · P1

P50 writes a manifest, the lessons and a hash of a separately trained tokenizer witness; the real tokenizer/index/output map of the KNN is not serialized. The further reading goes from the same object. The different forms of the JSON before/after and the timing make a difference of the SHA an insufficient proof of a change of the saved model. P52 gets a full `ExportCheckpoint`, but saves hash/counts/signatures instead of a full checkpoint. [S17], [S18].

The narrow observed effect of the training is kept, but the promise of a restoration after a crash is not. A recipe of a repeated Train does not replace a saved memory. The KNN needs its own state contract, the neural exact continuation needs weights/optimizer/RNG/data order. To require AdamW from a discrete memory is wrong. P25 shows a good new process/Train0 for its checkpoint API; P42 still has a separate failure of ExportAsync/ImportAsync.

### F07 — the summary price of P50 does not include both main executions · P1 for the reporting

The current table 8lessons/8graphs/16node calls reflects the second pass; the archive of the first one contains 8/8/16 more. The full main expense is **16/16/32**. Taking the additional probe fits into account, source/raw give 52 presentations of lessons to the native memory, 60 native unit queries, 8 cold observations and 2 separate BPE witness fits. The five additional probe fits and their 36 queries are kept as separate stages. [S19].

The additional controls are not declared unlawful: the problem is in the identity of the repeated execution and in the incomplete sum. It is corrected by reading the existing receipts, without Train. Fits, lessons, optimizer updates and queries are different units. A lost measurement is denoted by unknown, not by 0.

### F08 — the independence of files is not equal to the independence of the learner's inputs · P2

In P49 all 4 exam pairs `(Input,Gold)`, `(0,1),(2,3),(0,3),(4,5)`, occur in TRAIN. The network sees Input, but not file/project. A file-disjoint split is suitable for the retention of a familiar mapping, but it does not prove generalization on an unfamiliar input. The connected P46/P48 need the same control. [S20].

The result 6/16→11/16 remains a useful observation of this panel. It does not prove a speed-up of the training: there is one seed and one point after 60 new updates, and B additionally had 600 warmup updates. The price of the preparation and its possible amortisation must be visible.

### F09 — addressed corrections must not be confused with a product gain · P1/P2

P47: the main EXAM4/4 in both arms; on the contextual transitions 8/12→12/12, destructive collisions4→0. P51: after the training A2/4, B4/4, a wrong acceptance 1→0; topic removes the overwriting of the two meanings of bank **in the experimental copy**. The native exact map is still addressed by the normalized source, without TopicDomain. [S21], [S22], [S23].

P52: the address labels A0/2, B2/2, mutation0/2; the final text 4/4 in all trained arms, including copy-off/mutation. The admissible conclusion is KEY_SHAPE_ONLY/NO_CONTRAST by the text. The current builder still builds rule tags from `pair.Rejected`. The primary N29 described the masking of exact/prefix routes in advance. [S24], [S25], [S26].

When a feature is transferred, it must be proven that it can be obtained from the runtime source/context before the known answer. The teacher annotation and the rejected explanation must be stored as provenance, and must not turn unnoticed into a feature that is unavailable at runtime. A trace of the chosen route and a counterexample that really reaches the changeable memory are needed. This must not be substituted by a direct call of the inner store.

### F10 — HNSW Load accepts a wrong EntryPoint · P2, a new separate defect

From a valid save with one node only EntryPoint is changed to 99. Length/count checks pass; Load returns an object, and Search fails with ArgumentOutOfRangeException. The valid save in the control probe is loaded and searched. [S27].

Add a check of the entry point, the empty sentinel, the level and the admissible neighbor IDs before the loaded object is published. Do not require the symmetry of all edges without a ground: pruning may store directed links. This finding does not refute the length/ownership guards that already work.

### F11 — raw results must be read through the effective evaluator · P1

P30: the same winner at the extreme alpha of a linear score does not allow distinguishing an intermediate alpha; a successful selection requires a counterexample with a change of the real consumer. P40: accuracy1/2 in both arms, spread0; the diagnostic 50 percentage points of headroom at another setup are not equal to a gain of the main experiment. P31: the existing correction must be resolved by identity/hash of the initial receipt; 6 lessons, 21budget queries and 4extras must not be merged into 27 identical "calls". These are the remaining R7/R8, and not a new reason for training. [S7].

### F12 — the wording of the result and the current status must follow the data · P2

P48 has 3 more non-finite weights in the final B, but without a time series it must not be claimed that it "speeds up the destruction". N33 separates the historical failure of weighted E44/E45 from the target-topology confound: this limits the causal explanation and does not cancel the established policy D09. In a number of PRIMARY DESIGNED/SHALL_IMPLEMENT are still visible although executed receipts are present. The cards are updated by addressed current notes with priority over the historical text; an old attempt does not turn into a new permitted launch. [S28], [S29].

## 4. What the checked experiments really showed

| Experiment | Checked result | Admissible conclusion / open part |
|---|---|---|
| [P23](https://github.com/lubochka/llm_mvp_core/blob/cbf3b1d834cbf28baa2bb13baeb1bddc17e21019/experiments-v2/RP01-MICRO/P2301/results/attempt-0001/report.md) | The former "7 gains" are corrected | Unique vector maximum; not 7 improved final answers |
| [P24](https://github.com/lubochka/llm_mvp_core/blob/cbf3b1d834cbf28baa2bb13baeb1bddc17e21019/experiments-v2/RP01-MICRO/P2401/results/attempt-0001/report.md) | There was SFT; DPO0 in both arms; the panel 1/4 | The replay hypothesis is not closed; the exact continuation bundle is incomplete |
| [P25-02](https://github.com/lubochka/llm_mvp_core/blob/cbf3b1d834cbf28baa2bb13baeb1bddc17e21019/experiments-v2/RP01-MICRO/P2502/results/attempt-0001/report.md) | 0/24→19/24; restored19/24, equality24/24 | The trained memory survived a new process by the checked checkpoint API |
| [P28](https://github.com/lubochka/llm_mvp_core/blob/cbf3b1d834cbf28baa2bb13baeb1bddc17e21019/experiments-v2/RP01-MICRO/P2801/results/attempt-0001/report.md) | A2/4, B4/4; given-family baseline4/4 | A reading of a given family, not a proven acquisition of morphology |
| [P41](https://github.com/lubochka/llm_mvp_core/blob/cbf3b1d834cbf28baa2bb13baeb1bddc17e21019/experiments-v2/RP01-MICRO/P4101/results/attempt-0001/report.md) | A2/4, B4/4; threshold.5 and .7 are not distinguished | Consumer reached; the value of the chosen threshold is not identified by the panel |
| [P42](https://github.com/lubochka/llm_mvp_core/blob/cbf3b1d834cbf28baa2bb13baeb1bddc17e21019/experiments-v2/RP01-MICRO/P4201/results/attempt-0001/report.md) | Feedback reaches the lesson and changes the answer | The public export/import does not transfer the trained state |
| [P43](https://github.com/lubochka/llm_mvp_core/blob/cbf3b1d834cbf28baa2bb13baeb1bddc17e21019/experiments-v2/RP01-MICRO/P4301/results/attempt-0001/report.md) | Rules3/4, learned2/4; train7/8 | On this panel the rule is more reliable; a general conclusion about the uselessness of learning does not follow |
| [P44](https://github.com/lubochka/llm_mvp_core/blob/cbf3b1d834cbf28baa2bb13baeb1bddc17e21019/experiments-v2/RP01-MICRO/P4401/results/attempt-0001/report.md) | Route4/4, selector2/4 in both arms | The representation loses the order of the same steps; the projection gave no gain |
| [P45](https://github.com/lubochka/llm_mvp_core/blob/cbf3b1d834cbf28baa2bb13baeb1bddc17e21019/experiments-v2/RP01-MICRO/P4501/results/attempt-0001/report.md) | Train8/8, exam0/8; reorder calls0 | The mechanism is not reached by the ordinary path; its uselessness is not proven |
| [P46](https://github.com/lubochka/llm_mvp_core/blob/cbf3b1d834cbf28baa2bb13baeb1bddc17e21019/experiments-v2/RP01-MICRO/P4601/results/attempt-0001/report.md) | Both 0→12/16; the answers are the same, ties8→0 | The distinguishability improved, not the accuracy; the useful axis must stay in the report |
| [P47](https://github.com/lubochka/llm_mvp_core/blob/cbf3b1d834cbf28baa2bb13baeb1bddc17e21019/experiments-v2/RP01-MICRO/P4701/results/attempt-0001/metrics.json) | Exam4/4 both; controls8/12→12/12; collisions4→0 | The addressed effect of the context is confirmed in a copy, not a native transfer |
| [P48](https://github.com/lubochka/llm_mvp_core/blob/cbf3b1d834cbf28baa2bb13baeb1bddc17e21019/experiments-v2/RP01-MICRO/P4801/results/attempt-0001/report.md) | 2400updates each, both networks NaN, exam0/4 | The question of weighting stays open; first correct the learner and the setup |
| [P49](https://github.com/lubochka/llm_mvp_core/blob/cbf3b1d834cbf28baa2bb13baeb1bddc17e21019/experiments-v2/RP01-MICRO/P4901/results/attempt-0001/report.md) | A6/16, B11/16; new material6/8→7/8 | Retention/reading of familiar mappings; not speed and not unseen-input generalization |
| [P50](https://github.com/lubochka/llm_mvp_core/blob/cbf3b1d834cbf28baa2bb13baeb1bddc17e21019/experiments-v2/RP01-MICRO/P5001/results/attempt-0001/report.md) | A2/4, B4/4, mutation0/4; train8/8 | A narrow causal effect of learned dependencies; there are runner/state/cost defects |
| [P51](https://github.com/lubochka/llm_mvp_core/blob/cbf3b1d834cbf28baa2bb13baeb1bddc17e21019/experiments-v2/RP01-MICRO/P5101/results/attempt-0001/report.md) | A2/4, B4/4; wrong accept1→0 | The topic-aware exact address removes the collision in a copy |
| [P52](https://github.com/lubochka/llm_mvp_core/blob/cbf3b1d834cbf28baa2bb13baeb1bddc17e21019/experiments-v2/RP01-MICRO/P5201/results/attempt-0001/report.md) | Key labels0/2→2/2, mutation0/2; text4/4 all | KEY_SHAPE_ONLY; a translation-quality contrast is absent |

All fractions relate to their own small panels; they must not be averaged into a common "accuracy of the system". Where the full raw was not recomputed by an own script, the conclusion relies on the report/metrics/source that were read, and not on a claimed repeated execution.

## 5. How to avoid a repetition

1. **The acceptance follows the public call.** Check the default overload, the facade, the real writer and every runner; an inner positive test does not carry the proof over to another API.
2. **A counterexample is mandatory together with a positive control.** A mutable alias, a rejected batch, a changed label, a missing state, a changed dependency and a duplicate launch must break exactly the guard being checked. The valid case must keep working.
3. **A state has a type and a consumer.** A hash describes a check of bytes; the bytes of the model, the loader and a fresh-process Train0 prove a restoration. Exact continuation additionally requires the next step.
4. **The outcome is decided by the evaluator.** The derived status is obtained from the versioned raw, and not from the line PASS in a report. The constant/rule/given-family controls and the model-visible overlap limit the meaning of the result.
5. **A repair does not relaunch the history.** The old raw and the negative results are kept. New training is required only for a concrete question that is still open; debugging report/receipt does not require Train.

The full contract and a ready prompt block: [39](../experimets/39-transfer-evidence-contract-2026-10-30.md). The addressed changes of the 64 cards are listed in 106. The repository skills are used as a method of work; their normative files are not rewritten by this package.

## Links to the checked slice

[S1]: https://github.com/lubochka/llm_mvp_core/blob/cbf3b1d834cbf28baa2bb13baeb1bddc17e21019/21.AgentInfrastructure/Logical/KnnLogicalUnit.cs#L116-L155
[S2]: https://github.com/lubochka/llm_mvp_core/blob/cbf3b1d834cbf28baa2bb13baeb1bddc17e21019/21.AgentInfrastructure/Logical/IKnnAnswerSnapshot.cs#L185-L224
[S3]: https://github.com/lubochka/llm_mvp_core/blob/cbf3b1d834cbf28baa2bb13baeb1bddc17e21019/22.AgentAlgorithms/Context/PredicateDatasetRouter.cs
[S4]: https://github.com/lubochka/llm_mvp_core/blob/cbf3b1d834cbf28baa2bb13baeb1bddc17e21019/Tests/RandomStateFieldAssertions.cs
[S5]: https://github.com/lubochka/llm_mvp_core/blob/cbf3b1d834cbf28baa2bb13baeb1bddc17e21019/experiments-v2/_runners/run-binding/New-RunBinding.ps1
[S6]: https://github.com/lubochka/llm_mvp_core/tree/cbf3b1d834cbf28baa2bb13baeb1bddc17e21019/experiments-v2/RP01-MICRO/P2502/results
[S7]: https://github.com/lubochka/llm_mvp_core/blob/cbf3b1d834cbf28baa2bb13baeb1bddc17e21019/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/102-late-transfer-repair-plan-2026-10-29.md
[S8]: https://github.com/lubochka/llm_mvp_core/blob/cbf3b1d834cbf28baa2bb13baeb1bddc17e21019/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/103-transfer-queue-commit-mapping-2026-10-30.md
[S9]: https://github.com/lubochka/llm_mvp_core/blob/cbf3b1d834cbf28baa2bb13baeb1bddc17e21019/Tests/ExperimentFixes/KnnAnswerOwnershipTests.cs#L222-L289
[S10]: https://github.com/lubochka/llm_mvp_core/blob/cbf3b1d834cbf28baa2bb13baeb1bddc17e21019/29.SemanticCompiler/Routing/RouteClassifier.cs#L52-L99
[S11]: https://github.com/lubochka/llm_mvp_core/blob/cbf3b1d834cbf28baa2bb13baeb1bddc17e21019/29.SemanticCompiler/Pipeline/SemanticCompilerPipeline.cs#L55-L80
[S12]: https://github.com/lubochka/llm_mvp_core/blob/cbf3b1d834cbf28baa2bb13baeb1bddc17e21019/35.ExperimentsV2/Core/ProbeNeuralNetwork.cs#L76-L106
[S13]: https://github.com/lubochka/llm_mvp_core/blob/cbf3b1d834cbf28baa2bb13baeb1bddc17e21019/experiments-v2/RP01-MICRO/P5001/Run-Experiment.ps1#L78-L108
[S14]: https://github.com/lubochka/llm_mvp_core/blob/cbf3b1d834cbf28baa2bb13baeb1bddc17e21019/experiments-v2/RP01-MICRO/P5201/Run-Experiment.ps1#L82-L112
[S15]: https://github.com/lubochka/llm_mvp_core/tree/cbf3b1d834cbf28baa2bb13baeb1bddc17e21019/experiments-v2/RP01-MICRO/P2001/reachability-control
[S16]: https://github.com/lubochka/llm_mvp_core/tree/cbf3b1d834cbf28baa2bb13baeb1bddc17e21019/experiments-v2/RP01-MICRO/P2101/shape-preflight-acceptance
[S17]: https://github.com/lubochka/llm_mvp_core/blob/cbf3b1d834cbf28baa2bb13baeb1bddc17e21019/experiments-v2/RP01-MICRO/P5001/Program.cs#L317-L399
[S18]: https://github.com/lubochka/llm_mvp_core/blob/cbf3b1d834cbf28baa2bb13baeb1bddc17e21019/experiments-v2/RP01-MICRO/P5201/Program.cs#L1143-L1176
[S19]: https://github.com/lubochka/llm_mvp_core/tree/cbf3b1d834cbf28baa2bb13baeb1bddc17e21019/experiments-v2/RP01-MICRO/P5001/results/attempt-0001
[S20]: https://github.com/lubochka/llm_mvp_core/blob/cbf3b1d834cbf28baa2bb13baeb1bddc17e21019/experiments-v2/RP01-MICRO/P4901/Program.cs#L125-L152
[S21]: https://github.com/lubochka/llm_mvp_core/tree/cbf3b1d834cbf28baa2bb13baeb1bddc17e21019/experiments-v2/RP01-MICRO/P4701/results
[S22]: https://github.com/lubochka/llm_mvp_core/tree/cbf3b1d834cbf28baa2bb13baeb1bddc17e21019/experiments-v2/RP01-MICRO/P5101/results
[S23]: https://github.com/lubochka/llm_mvp_core/blob/cbf3b1d834cbf28baa2bb13baeb1bddc17e21019/27.TranslationDomain/TranslationTrainedUnits.cs#L251-L268
[S24]: https://github.com/lubochka/llm_mvp_core/tree/cbf3b1d834cbf28baa2bb13baeb1bddc17e21019/experiments-v2/RP01-MICRO/P5201/results
[S25]: https://github.com/lubochka/llm_mvp_core/blob/cbf3b1d834cbf28baa2bb13baeb1bddc17e21019/27.TranslationDomain/TranslationStructuredBatchBuilder.cs#L88-L102
[S26]: https://github.com/lubochka/xiigen-planning/blob/3b7537c267e45002ebab4f44845fe4ce92f204f9/llm%20mvp/design%20to%20code%20session/replanning/possibleDifs/29-NEW-REJECTED-ANNOTATION-IN-TRAIN-ONLY-KNN-KEY-2026-10-16.md
[S27]: https://github.com/lubochka/llm_mvp_core/blob/cbf3b1d834cbf28baa2bb13baeb1bddc17e21019/06.VectorSearch/HnswIndex.cs
[S28]: https://github.com/lubochka/llm_mvp_core/tree/cbf3b1d834cbf28baa2bb13baeb1bddc17e21019/experiments-v2/RP01-MICRO/P4801/results
[S29]: https://github.com/lubochka/xiigen-planning/blob/3b7537c267e45002ebab4f44845fe4ce92f204f9/llm%20mvp/design%20to%20code%20session/replanning/possibleDifs/33-NEW-E44-E45-PAIR-TARGET-CONFOUND-2026-10-16.md
