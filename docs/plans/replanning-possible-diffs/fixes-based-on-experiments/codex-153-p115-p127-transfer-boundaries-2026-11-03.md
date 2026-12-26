# 153. Two clarifications of transfers: the answer before the fingerprint and the figures of each attempt

**R28 · Transferred and corrected.** The ordinary Train keeps the difference in DescribeOutput, and a separate presence field gets into the fingerprint. The test reads both answers and rejects the snapshot of another corpus even when the number of documents and the average length coincide. In experiment P115 the answers to two of the four questions were correct. The 10/20 stated in the metrics are repeated presentations of the same four questions, therefore the number of different checked questions remains four. [Answers of the regular reader and the count](../../../../experiments-v2/RP01-MICRO/P11501/results/attempt-0001/report.md).

**A good example for the acceptance.** Match null and the empty string in really trained units, then present the snapshot of another corpus and check the mismatch code. **A bad example.** Proving the difference of the corpora by a different unit name, or requiring an improvement of 2/4 from the identity correction. [The analysis of the original experiment and of the history](<audits/2026-11-15/additional-16-transfer-audit.md#follow-r28>).

### R28. Which lesson changes the identity of the corpus

**A good example.** In the check `AbsentOutputAndExplicitlyEmptyOutput_AreDifferentCorpusVersions` only the expected answer changes for one and the same lesson. The memory's own snapshot is accepted, the other memory's snapshot is rejected. The presence of a value is part of the fingerprint separately. The criterion is reproducible on one lesson in each memory. [Snapshot code](../../../../18.CapabilityTraining/CorpusStatisticsSnapshot.cs) · [Check of the snapshot's ownership](../../../../Tests/ExperimentFixes/LexicalCorpusSnapshotIdentityTests.cs).

**A bad example.** Counting the similar name `AbsentFieldAndEmptyField` as a check of the answer. There the text of the document changes, while the answer «approved» stays the same. The needed check of the answer appeared in `97c03a5f103` with a title about P50. For P115, the reduction of the number of normalisations from 156 to 4 and the two correct answers out of four in both variants measure different properties. [Neighbouring text test](../../../../Tests/ExperimentFixes/LexicalCorpusStatisticsTests.cs) · [Primary result of P115](../../../../experiments-v2/RP01-MICRO/P11501/results/attempt-0001/report.md).

### What the accepted transfer confirms · 15 November

**A good example.** In R28 the memory's own statistics snapshot accepts the same corpus, and the snapshot of another corpus is rejected, including when the answers differ by an absent value and an empty string. The historical answer of the search on four questions remained 2/4. This is a separate observation about the already trained search.

**A bad example.** Deriving an improvement of the answers from different fingerprints or from the reduction of the number of normalisations 156 → 4. A correct identification of the state is a separate accepted result.

**The historical work order R28 is done within its limit.** Two trained corpora and the reuse through the ordinary entry already belong to the accepted transfer, including the difference between Output=null and Output="" in 97c03a5f103. The [saved work order R28](audits/2026-11-12/transfer-unblocking-by-work.md#decision-r28) is the source of the former command and criteria, not a new assignment. A repeat of PRIMARY or of training for the sake of this audit is not required; take the next work from the [current registry](01-registry.md#executor-next).

3 November 2026. Documentary preparation; no new experiments, builds or tests were run here. Checked code: `3552bd170d0a82f89d7d4f1e5690d461b90423ba`. This is an addition to the existing owners **R28 / EVID-P115-ACCEPTANCE / R117-04** and **105§5 / Q127**, not a new queue and not two new finished implementations.

## What needs to be done next

| Work | Established from the sources and saved results | Next action |
|---|---|---|
| P115 / R28: statistics of the trained memory | Done: the producer and the fingerprint distinguish Output=null and Output=""; the corresponding check of the answer was added in 97c03a5f103. The four different questions of the original experiment gave 2/4; 10/20 are repeated presentations | Keep the accepted transfer and the existing evidence. Do not repeat cache, PRIMARY or training; choose the current work through executor-next, not from the historical row R117-04 |
| P127: order of identical words | The useful result is recorded twice. In the report of the second attempt the resources and the membership of one improved row in EXAM are mixed up. The ordinary product path uses a different KNN | Apply the tables below when deciding on the transfer; do not repeat PRIMARY. Clarify the existing owner of the integration and the resource limit before a product implementation is assigned |

Any measured improvement of a useful indicator remains a success **precisely in this indicator and domain**. The readiness of the transfer is decided separately: a substantial deterioration on another axis must not be hidden by the general word «successful»; the user's exception concerns CPU, and not automatically wall-time, RAM or disk. What is not measured is not equal to zero. These clarifications do not cancel the useful results of P115/P127 and do not add a request for permission for the already assigned technical repair.

## 1. P115: what improved and what stayed the same

Ground: [the original metrics](../../../../experiments-v2/RP01-MICRO/P11501/results/attempt-0001/metrics.json), fields `cost`, `parity`, `invalidation`, `blind`; [report](../../../../experiments-v2/RP01-MICRO/P11501/results/attempt-0001/report.md). The topic is project documentation. The trained memory answers on Cedar facts; what changes is the way the word statistics are prepared for scoring candidates, not the encoder weights.

| Indicator on four warm queries | Recomputation for candidates | Statistics snapshot | Change and limit |
|---|---:|---:|---|
| Normalisations of the text to stems | 156 | 4 | −152, −97.44%; this is the main reproducible gain |
| Characters viewed | 1 988 | 88 | −1 900, −95.57% |
| Allocated bytes | 159 344 | 28 336 | −131 008, −82.22%; these are allocations, not retained memory |
| Time, ms | 14.2165 | 1.0302 | An observed decrease; a short sequential measurement does not establish a causal acceleration |
| Scores, order, returned targets and confidence | Original | Coincide | 4 queries / 16 candidates; maximum score divergence 0. This is parity, not a growth of accuracy |
| Accuracy of the four exam answers | 2/4, 50% | 2/4, 50% | According to the report section «Actual answers of the short panel»: the errors about the owner and the date remained; the native answers matched the arms |
| Former answer after the correcting lesson | Not returned | Not returned | Both paths see the correction |

The one-off preparation of the snapshot additionally costs **4 normalisations, 50 characters, 6 800 allocated bytes, 10.0631 ms**. It must not be hidden inside the warm gain. The overall process peak of 48 275 456 bytes is not divided between the arms. The field `blind` gives **10/20 correct, 50%**, the constant answer 5/20, 25%; this is a separate result of the panel, not a measurement of «accuracy A→B». Therefore no new growth of accuracy is derived from it. The resource benefit is confirmed; the absence of all possible regressions is not.

### 1.1. The missing acceptance limit

**Historical contract before 97c03a5f103.** The transfer Output=null/Output="" and the ordinary reuse have already been accepted within the stated narrow limit. The instructions and commands given below are kept as the history of this acceptance; this direct entry does not assign a repeat of Train, PRIMARY or of the full test class. The current action is only according to executor-next.

The transfer `ff1f9fee2c4` introduced the snapshot; `61732d9981d` the framing; `854b6084da5` the separate price of the ordinary scoring. Their presence was checked with `git log`, not accepted from the report as a new run.

Exact places in the current code:

- [CorpusStatisticsSnapshot.cs](../../../../18.CapabilityTraining/CorpusStatisticsSnapshot.cs): `LexicalCorpusStatistics.DescribeOutput`, lines 174–176, returns `string.Empty` for `null`; `ComputeContentHash`, lines 333–335, receives the already converted `OutputTextForm`.
- [LlmIngredientLogicalUnits.cs](../../../../18.CapabilityTraining/LlmIngredientLogicalUnits.cs): `TransformerEmbeddingKnnLogicalUnit<TOutput>.Train`, lines 159–199, does not reject `Output=null` and passes it through `DescribeOutput`; `DescribeCorpus`, lines 484–488, repeats the conversion; `WithCandidatePrinciples`, lines 242–245, uses this description for `RequireBelongsTo`.
- [LexicalCorpusStatisticsTests.cs](../../../../Tests/ExperimentFixes/LexicalCorpusStatisticsTests.cs): `AbsentFieldAndEmptyField_WereOneMaterialForThePriorDigest_AndAreSeparatedNow` checks **Text** directly in `LexicalCorpusDocument`. The lawful `Train` rejects an empty Text; this helper test is useful for encoding but does not check the reachable `Output=null`.

This is a conclusion from the code, **not a reproduced substitution of a live snapshot and not a measured loss of accuracy**. Mathematical reason: if producer `P(null)=P("")`, then for any later framing `E` and hash `H` also `H(E(P(null)))=H(E(P("")))`. A stricter encoder will not restore a difference that was lost before it. The risk concerns the identity of the saved training answers and reuse, which is part of the logical corrections allowed by the user.

### 1.2. A concrete addition to the repair R117-04

**Historical contract before 97c03a5f103.** The transfer Output=null/Output="" and the ordinary reuse have already been accepted within the stated narrow limit. The instructions and commands given below are kept as the history of this acceptance; this direct entry does not assign a repeat of Train, PRIMARY or of the full test class. The current action is only according to executor-next.

Work in the same two product files and `Tests/ExperimentFixes/LexicalCorpusStatisticsTests.cs`; the owner remains [139§5](codex-139-post117-addressed-repair-plan-2026-11-03.md). Keep the current admissibility of an absent Output: pass the absence as a separate value/tag through `DescribeOutput` and `OutputTextForm` into the already existing writer. Do not replace this with the string `"null"` or with a forbidden user separator. Do not introduce a new public ban on null for the sake of a green test. Agree a change of nullability of the internal DTO with both projections, not only with Build. A universal identity of an arbitrary `TOutput.ToString()` is not promised by this.

Future addressed acceptance:

1. **Distinguishing producer test, without a model:** identical ID/Text and `Output=null` versus `Output=""` go precisely through `DescribeOutput` → `LexicalCorpusDocument` → `Build`. The old code gives the same content hash; the corrected code gives different ones. For an honest copy of each corpus the hash coincides. `RequireBelongsTo` accepts its own copy and rejects the cross copy through the existing `ContentMismatchErrorCode`. Do not substitute a nullable OutputTextForm manually, bypassing the producer.
2. **Ordinary trained path:** extend the existing `TrainedUnit` fixture with `SharedModel`/`SharedTokenizer`, without a new model from the network. Two units, each with one lesson with the same `StatusId/StatusText`: one has null-output, the second empty-output. Two calls of `Train`, two `WithCandidatePrinciples(CreateEmpty("documentation"))`; both lawful reuses pass. Four ordinary `ExecuteAsync` (one before and one after the reuse of each unit) keep the original actual values null/empty and do not invent a correct text. This is a diagnostic of the contract, not an acquisition experiment with 0→0.
3. **A positive training control and the actual identity are mandatory:** do not delete or weaken the existing `AfterTrainingTheCorrectedLesson_TheOrdinaryReaderAnswersTheNewOutput` with `approved→cancelled` and the old parity/cost tests. It is mandatory to compare the actual `CorpusContentHash` of the two trained units from item 2: they differ, and each is kept after its own reuse. If the observation is not available now, add a narrow internal read-only diagnostic accessor to the already built snapshot; do not assemble a second «expected» snapshot instead of observing the actual one. One producer test is not enough for this item.
4. An empty/absent **Text** is still rejected by `Train`; the helper framing test stays separate. Unicode, separators and the former lawful corpus/reuse are kept. Do not change the BM25 score, the P115 data, gold or the list of candidates for the sake of the identity check.
5. The old remark at the beginning of the test file «there was no run / commands are forbidden» is a historical message of the author, not a limit of the assigned repair. The executor performs a fresh build/discovery/runs according to [46](../experimets/46-qa-execution-test-repair-and-fresh-results-2026-11-03.md). A failure is analysed against the independent contract, and fixture/expected is mended if the test is wrong; UNRUN is not left as acceptance.

Expected affected tests: the new producer contrast must turn red on the former code; the old null-Text test stays green and is not sufficient coverage. In the new ordinary fixture exactly 2 Train / 2 reuse / 4 Execute; the overall run of the class includes the former tests and their separate dose and is not declared «only two trainings». Run only when this repair is assigned, not as a repeat of P115 PRIMARY.

~~~powershell
Set-Location -LiteralPath 'C:/Projects/llm_mvp_core'
dotnet build 'Tests/LlmFromScratch.Tests.csproj' -c Release
if ($LASTEXITCODE -ne 0) { throw 'Test project build failed' }
dotnet test 'Tests/LlmFromScratch.Tests.csproj' -c Release --no-build --list-tests --filter 'FullyQualifiedName~LexicalCorpusStatisticsTests'
if ($LASTEXITCODE -ne 0) { throw 'Test discovery failed' }
dotnet test 'Tests/LlmFromScratch.Tests.csproj' -c Release --no-build --filter 'FullyQualifiedName~LexicalCorpusStatisticsTests' --logger trx
if ($LASTEXITCODE -ne 0) { throw 'Targeted tests failed' }
~~~

Before the run, reconcile discovery with the names of all old and added tests; do not let a non-zero exit or a missing mandatory name pass. Keep the actual path of the fresh TRX, source/DLL and the start time; old TRX files do not count as a run. The commands were not executed here. Report in Russian: what was corrected, before/after on each axis, the concrete commands/exit, the tests found and executed, the remainder. Wait for the original handle according to contract 31; on a direct next ID do not go back to extending the past experiment.

## 2. P127: two errors of the report and the real result

Ground: [attempt-0001 metrics](../../../../experiments-v2/RP01-MICRO/P12701/results/attempt-0001/metrics.json), [attempt-0002 metrics](../../../../experiments-v2/RP01-MICRO/P12701/results/attempt-0002/metrics.json), [historical report of the second attempt](../../../../experiments-v2/RP01-MICRO/P12701/results/attempt-0002/report.md). Commits of the experiments: `2eaf758a699`, `c9ad1583b6a`. The saved raw and reports were not rewritten; this section is an explicit correction to how they are read.

Topic D08 is the order of orchestration actions: `review→implement` and `implement→review`. A uses BPE counts without positional features, B additionally uses `W{position}_{word}` from the input itself. This is a trained KNN memory, not DPO/LoRA and not training of general syntax.

| Panel; the same in both attempts | A | B | What really improved |
|---|---:|---:|---|
| TRAIN, 10 previously presented rows | 9/10, 90% | 10/10, 100% | +1 row `p2`, +10 p.p., +11.11% relative to A |
| EXAM, 6 rows not presented before | 5/6, 83.33% | 6/6, 100% | +1 row `h2`, +16.67 p.p., +20% relative to A |
| Main pair p1/p2 | 1/2 | 2/2 | +50 p.p.; both rows are part of TRAIN |
| Pair h1/h2 | 1/2 | 2/2 | +50 p.p.; a limited transfer to two assigned wordings |
| Full panel | 14/16 | 16/16 | +2 rows; all 14 former correct ones are kept |
| Answer changed with the reversed order of candidates | 5/16 | 0/16 | Stability on one given permutation |
| Correct answers with the reversed order of candidates | 13/16 | 16/16 | +3; this is a different control panel, do not add it to the main +2 |

The cold state answers `NO_TRAINED_UNIT`; the numerical accuracy of the cold model is not replaced by zero. In [Program.cs](../../../../experiments-v2/RP01-MICRO/P12701/Program.cs), `PositionalPredicates` (752–759) reads only words/input, without gold and without the candidate number; `TrainArm` (579) and `Ask` (670–672) use it on both sides. In [KnnLogicalUnit.Vectorize](../../../../21.AgentInfrastructure/Logical/KnnLogicalUnit.cs) (454–484) the token tier sums counts, the predicate tier sums hashed features, then the vector is normalised. For identical bags of tokens without predicates the vector is identical: a reader that distinguishes only this representation cannot give two different correct orders for opposite targets. The position features remove precisely this information limit; collisions and all other domains are not checked by this.

**Error No. 1: the EXAM rows.** §15 of the report says that p2 and h2 are «two rows out of the six exam ones». In `reads` and `memorization_versus_generalization`, p2 has `Kind=TRAIN` and h2 has `Kind=EXAM`. Corrected conclusion: one acquired TRAIN row and one EXAM row. Do not combine acquisition and transfer into an invented 2/6.

**Error No. 2: mixed attempts.** §13 of the attempt-0002 report gives A=181.27 ms / 309808 bytes and B=5.26 ms / 311680 bytes: these are the resources of attempt-0001. The real values of `resources.fits`:

| Attempt and comparison | Wall A→B, ms | Allocated A→B, bytes | CPU A→B, ms |
|---|---:|---:|---:|
| 0001, main fit | 181.2719→5.2572 | 309808→311680, **+0.60%** | 62.5→0 |
| 0002, main fit | 212.5824→5.1400 | 304968→311720, **+2.21%** | 109.375→15.625 |
| 0001, reversed order | 2.6729→2.8122, **+5.21%** | 301064→308632, **+2.51%** | 15.625→0 |
| 0002, reversed order | 3.9522→3.4845, **−11.83%** | 301064→308592, **+2.50%** | 15.625→0 |

C: 0001 is 2.4443 ms / 308672 bytes; 0002 is 2.8950 ms / 308592 bytes. The internal `manifest_training_time_ms` A/B: 68.6099/5.1734 and 81.4652/5.0686 respectively; do not mix these nested windows with the outer fit. Zero CPU is the resolution of the counter, not free training. The first A includes warm-up; its drop to B does not prove acceleration. The +5.21% wall in one short control must not be hidden by the CPU exception, but the opposite sign in the second attempt does not establish a stable regression. For admission on all axes the resource conclusion remains limited. Retained/peak per arm and the checkpoint size were not measured; there was no Save/Load API in this experiment. «Practically free in memory» is replaced by the exact allocations and these limits.

SHA256 of the original metrics: 0001 `17281eec15e54859a8a6d95b0c633be83e6b7be91ea75bf65e2ca5d19abc7d3e`; 0002 `9e214c6d96208f7a343b9182fdeb68e2bae9f16fe9377eb25e2edc4197675432`.

### 2.1. Where to transfer and what is still missing

Q127 remains **RESULT_RECORDED**, not DESIGNED_NOT_RUN. The repair of the saved checks is according to 150/152, without new Train. The product transfer remains a conditional part of [105§5](105-late-learning-transfer-plan-2026-10-30.md#knn-order-permutation-01): the result is useful, but a concrete ordinary caller of this BPE/predicate KNN is not assigned.

A search for direct C# references to `\bKnnLogicalUnit<` outside Tests/experiments/docs/bin/obj found the type's own declaration and `tools/Rp01MechanismProbe`, but no ordinary product caller. This is a limit of static search, not proof of the absence of any reflection path. The checked real training/serving use **a different type**: [DefaultLogicalCapabilityTrainer.cs:1063](../../../../18.CapabilityTraining/DefaultLogicalCapabilityTrainer.cs) calls `TransformerEmbeddingKnnLogicalUnit<string>.Train`, [CapabilityServingCompositionRoot.cs:665–667](../../../../50.ProductHost/CapabilityServing/CapabilityServingCompositionRoot.cs) requires this type. Renaming the KNN or referencing project 21 does not close this gap.

The architectural next step of the existing owner: name the actual chain prompt→domain→recipient→representation→ordered output→graph; choose the exact place of one and the same input-only encoder on Train and query. If TransformerEmbedding KNN is chosen, this is a change of the measured mechanism: P127 cannot be considered a direct acceptance of this change. Do not change production universally and do not assign a new experiment from this document. Mandatory future checks for the assigned mechanism: the whole original panel of 16, separate TRAIN/EXAM, the positive 14, reverse candidate order, ablation without positions, independence from gold/ID, domain negative queries and real graph traces. Fresh-load is added only with a real assigned persistence contract, and a fit log does not stand in for it. The exact budget and host of such a new experiment must be defined before it is launched.

## 3. What to pass to the executor of other cards

**Good:** «P127, attempt 0002, `resources.fits[B].allocated_bytes=311720`, A=304968, +2.21%; EXAM gain h2/6, p2 is part of TRAIN; retained not measured». **Bad:** «2 exam answers improved, resources as in the previous attempt, costs almost no memory».

**Good:** «The new identity limit is checked through `DescribeOutput` of the ordinary producer; non-empty text and null-output reach Train». **Bad:** «Length-prefix distinguishes null/empty in the helper, so all callers are protected». For the neighbouring P112/P116/lineage apply this as prevention: check the conversions **before** the hash and the fields that the caller actually admits; no new error found in each neighbour is claimed here.

In [contract 39](../experimets/39-transfer-evidence-contract-2026-10-30.md) and [entry 120](120-executor-context-and-test-repair-contract-2026-11-02.md) the requirement of attempt/arm/phase/key for every number and of a check of the whole producer path was added. Every future prompt for these two owners includes this 153, its own card, the skills really read and 46 for QA. The executor uses its default model; the present documentary session remains research. A direct instruction to move to the next ID must not be replaced by a continuation of the past experiment.

## 4. Limit of the check of this session

The named code sections, the results of both P127 attempts, the P115 raw, the current owner sections and the git history of these files were read personally. The P127 numbers were rechecked from `AnswerSteps==GoldSteps`, the membership in panels from `Kind`; this is an analysis of saved data, not a native repeat. The subagent `/root/post131_context_review` investigated both edges and returned a separate package of sources. New scientific results, native PASS, a full audit of all branches or of the whole catalogue are not claimed. A full repeated re-reading for meaning of all multi-megabyte AGENTS/skills is not confirmed: full indexing and targeted reading are not declared to be one.
