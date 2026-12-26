# FIX-HNQ — remove the repeated computation of the query norm inside the HNSW training

**R14 · The calculation is transferred, the common priority is held.** Before the commit `5242fc81b67` the test required a sum of 7.526 on eight English requests of its own. Now it writes the sum into the log. In the published checks a corruption of the distance gave 11/12, a change of the sum with a right distance 12/12. [The original TRX](../../../../artifacts/fbe/R14-QUERY-NORM-UNPIN/attempt-0001/tests). The vector consists of BPE features and predicates. The test has two separate trainings and dimension 32; the main donor has other requests and dimension 64.

**A good example for the acceptance.** To check the formula of the distance on known vectors and the use of the value by the real traversal of the index. To label the sum of the old panel as an observation of this harness. **A bad example.** To require the former sum 7.526 from a changed trainable unit or to count it as a confirmation of the donor's panel. [The analysis of the original experiment and of the history](<audits/2026-11-15/additional-16-transfer-audit.md#follow-r14>).

<!-- transfer-entry-reload -->
**Entry point for the executor.** [R14](01-registry.md#work-fix-hnq). For the common switch-on the measured limitation of this row is in force. The return to the work goes by the recorded condition for its domain. Before every transfer and after a restoration of the context, read again completely the agent files, the assigned skills, the corrected list of Luba, the current index and the card. [How to apply what was read to this work](03-test-and-execution-contract.md#read-and-apply) · [What to take now](01-registry.md#executor-next).

## Clarification of the admission by the indicators — 3 November 2026

**FIX-HNQ: Do not admit the common mode; separate the profiles.** It entered the list because of the warm window. The opposite result of the main measurement must not be hidden, and different windows must not be mixed.

- Accuracy: New answers in A and B 0/4 → 4/4.
- Useful result: Warm training 100.7398 → 83.0755 ms (−17.53%); CPU 109.375 → 78.125 ms.
- Price and limitations: The main measurement 3.1809 → 3.9071 ms (+22.83%); allocations +56 B; the nested warm Add is slower.
- [The full comparison and the status of the code](C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/01-registry.md#benefit-fix-hnq).

This conclusion relates to the named IDs, and not to all mechanisms of the document. The old text of the plan and of the experiment is kept as evidence, but its general status "for transfer / permitted" does not override this clarification. The nearest action is an analysis of the already saved data and of the concrete regression; new training, a repetition of PRIMARY and a switch of the product default are not assigned by this addition. For a separate logical repair name the violated contract and preserve the negative controls, and do not transfer the whole experiment under the word "bugfix".


<!-- EXECUTOR-CONTEXT-120:START -->
## The mandatory entry into the chosen transfer or owner section

[Contract 120](120-executor-context-and-test-repair-contract-2026-11-02.md) is mandatory: before a new audit/assignment read freshly and in full local/canonical AGENTS, CLAUDE, the 12 main skills and the additional experiment-design/test-integrity by role; restore truncations. The model is the default one without an override. This entry does not permit a run and does not change the data, budget, commands or the queue.

**Area:** this entry relates to each FIX/TEST/R/RF/C chosen below and to its own acceptance, and does not turn the whole file into one order. Do not reopen the already accepted parts; first reconcile the current source and the saved receipts of exactly the chosen owner.

**Applicable risks STATE:** Check the full typed learned payload and the applicable RNG/tokenizer/index/maps, the state directly after the intervention and a separate fresh-load only through the assigned API. The positive old answer is kept; an external mutation/a foreign identity must be detected. Count/hash by themselves do not prove a restoration.

**What is expected from the test.** Use the data of this ID and the ordinary path named in its current row. The initial evidence is preserved. Open the additional diagnostics from the former plan at a concrete divergence. For a training result write down what was before the lesson and what came after. Call a technical check of a format or of a route exactly that.

**The check by the executor.** Build the affected project and perform the assigned small scenario on your own build. State the called method, the input and the actual result. For trained behaviour compare the meaning of the answer and of the chosen receiver. For a resource measure the named value over the same call. If the check fails, save the input, the expectation and the error. The executor can repair a defect of the test by an independent criterion and repeat this check. A fingerprint is needed when the provenance of a file or of a build is analysed. Wait for the started check to finish. Then move on by the current queue. The right to perform the transfer is determined by the assignment in force.
<!-- EXECUTOR-CONTEXT-120:END -->


**Addressed strengthening of 29.10.2026:** [97, R31-QD](97-learned-knn-state-integrity-transfer-plan-2026-10-29.md) uses the common `TrainWithIndexFactory` already described here for the access to the same really trained index. Do not create a second factory/a bypassing Search. The normalization does not permit a comparison of vectors of different dimensions: a short query must be rejected before the distance, then the same instance keeps 12/12 ordinary answers. This is a separate ground P18, not an additional measurement of the HNQ speed-up.

<!-- BEGIN audit-91-applicability -->
## Addition of 28.10: the actual output and the provenance of the readings

For a resource transfer compare the actual native operations on the same trained state and in an equal window. Managed allocations, peak and CPU differ; the warm-up/drift are shown by blocks. P08 demonstrated a useful gold-mass effect at allocations+155.65%: the presence of a quality gain and of the code in the product does not cancel the HOLD on memory. The constant of a counter is not an observation.

For FIX-HNQ the initial data, the doses, the model, the domain area and the oracle of the owner are preserved. This is an addressed condition of a future acceptance, not evidence of an already passed check and not a new run. The source of the error and the exact repairs are in [91/92](92-positive-transfer-followup-plan-2026-10-28.md).
<!-- END audit-91-applicability -->


<!-- BEGIN audit-84-applicability -->
## Clarification of the execution by the audit P02/P08/P09

The cost relates to an exactly named window. The counterexample P09: the difference of the allocations of four arm windows divided by 4 includes the creation of the inputs/cache/receipts and is not the constant cost of one Forward. For this optimization state the size of the work, the warmup, what is inside/outside the counters, and an equal harness of A/B; do not pin down exact bytes by one such average. Check the existing tests and supplement them with a learned fixture, do not declare them absent on the basis of one report.

Applicability: FIX-HNQ. The ground and the addressed checks are in [plan 85](85-reporting-sampling-cache-repair-plan-2026-10-27.md), [the common contract 03](03-test-and-execution-contract.md). This is a strengthening of the setup, not a statement about the presence of a defect in every given source and not a new run. The initial experiment/budget/admission status are preserved; a continuation of a missed stage uses the same trained state, a new independent program must contain the assigned real training. At STOP/NEXT follow the direct instruction of the user, do not continue the former task.
<!-- END audit-84-applicability -->


<!-- BEGIN audit-87-applicability -->
## Acceptance and the state of training: the audit of 28 October

The full resource budget must include the mandatory diagnostic calls and the failed attempts, with separate units model/layer and optimizer-call/effective-update. The counterexample P11: 40 model Forward of the main part +19 control ones =59; 8 optimizer calls give only 4 changes of the weights. Oracle/FD, declared mandatory, must influence the acceptance of the result and not only be output into the JSON. Confirm the equality to the old algorithm by an independent check, not by a comment in the source.

Applicability: FIX-HNQ. The control of the report: the exact panel, a real training stage, a terminal completion and the performed mandatory checks are separate fields; the success of one axis does not equal the overall admission. The requirements from [plan 88](88-gradient-warmup-transfer-repair-plan-2026-10-28.md) are added to the initial recipe, do not change the historical results and do not assign a repetition of the training. The checks of a saved receipt use the raw of the already performed training; a new independent program must contain the assigned Train. If a new call of the model is needed, first assign the full budget explicitly, and do not hide it in the diagnostics. This is a preventive applicability, not an established defect of every given source. STOP/NEXT and the waiting for the initial process handle from the card are preserved.
<!-- END audit-87-applicability -->

<!-- BEGIN audit-76-specific-controls -->
## A clarification from the new audit of 27 October: FIX-HNQ

<!-- OWNER-CONTEXT-120 --> **Self-check of the chosen section:** STATE by contract 120 in the entry of the file; this row's own source/caller/data/dose and negative+positive are obligatory. Do not reopen an old completed result; on a failure keep input/expected/actual/stack+SHA, do not change the oracle for the sake of green. Examples of another owner do not add checks or Train to this section.

The ground is [76](76-new-transfers-and-experiment-evidence-audit-2026-10-27.md), the repair is [77](77-new-transfer-repair-plan-2026-10-27.md). This is a protection against a repetition of a verified error of another transfer, **not a statement that a defect was found in the implementation of every ID**. The card keeps its own data, algorithm, criteria and limits; additional Train/Forward are not assigned by this insertion.

**K — ownership of the admitted state and restoration.** Show which object stores the admitted parameters, examples, configuration or cache key; the interface IReadOnlyList by itself does not prove immutability. The control after the creation/admission: a change of the original caller-owned array or of an external representation does not change the captured record unnoticed. A lawful update/change of the model identity causes the provided update or invalidation of the cache, and not a prohibition of training. If the reader is saved/restored, compare the behaviour of the ordinary consumer by the saved data and settings: a reconstruction with the default is not an equivalent restore of the opt-in mode. The error from KDP: the catalogue was checked and then changed through the returned array; the schema did not contain the catalogue. For this card check its own carrier, do not add a foreign KNN mechanism for the sake of the test. If there is no mutable carrier/saving, mark this explicitly in the evidence and do not invent a superfluous runtime.

**W — the report must be reproducible by its own source.** Do not close a correction only by a manual replacement of JSON/Markdown: check the current writer that will create the next report. Attempted, completed updates, diagnostic/model calls and native memory fits are different things. An unmeasured resource is null/NOT_MEASURED, a measured zero is a separate outcome. The control of a refusal goes through the real producer/handler of the result; a ready hand-written JSON proves only the format. After an error of the report do not repeat the training that already took place. A unit check of the producer without Train is not a new experiment; a new experimental program contains an assigned training part.
<!-- END audit-76-specific-controls -->

**Limitation of the resource conclusion, 27 October 2026.** Main Train wall3.1809→3.9071 ms (+22.83%) is not CPU and not a permitted exception for a growth of CPU. Therefore the warm window and the reduction of norm calculations56→14 do not qualify the common transfer with an absence of >5% regressions. The full-profile rollout stays HOLD/CONDITIONAL; a separate warm profile may be evaluated only by its own comparable metrics, with the main result kept. The +56 allocated bytes are recorded together with the original denominator, not automatically as an admissible ≤5%. The existing acquired/retained outputs, confidence bits and seeded-seam controls stay; a new resource snapshot does not give the right to re-create HNSW with another RNG or to substitute the trained graph for the sake of a beautiful time.

**Strengthening after R4:** the real 4 old + 4 new lessons and the owner-input cases are already introduced. A bad check is the same query twice and only the final selected ID: it lets a stale norm and a score drift pass. A good one changes the query and a separately saved vector, compares score/confidence and the retention of the old answers plus the acquisition of the new ones. The cached norm lives in one traversal/query, not in a global mutable state. Do not replace the .745/.963 observations with an expectation of 1.0 for the sake of a green test. The number of computations 56→14 is a conclusion about operations, not a measured CPU; show the reported allocations+56B as a deterioration. Do not turn a timing without a control of the order into a promised percentage of speed-up. Do not extend the budget of the existing two learning stages. [67](67-transfer-repair-followup-audit-2026-10-27.md), [03§25](03-test-and-execution-contract.md#repair-followup-20261027).

**Clarification of the execution, 27 October 2026.** The code was introduced in `a37d0b9f52a`. A helper cosine parity and several Search calls do not prove the path of a new lesson through the insertion and the back-pruning. Use the assigned HNQ panel: the trained splitting/vector→index, 4→8 lessons, the former and the new full answers, graph/state parity. Compute the norm once per specific traversal, do not store it between calls or by the address of a mutable array. The old cosine and the manual values remain separate oracles.

Common examples of a right and an erroneous check are in [contract 03§24](03-test-and-execution-contract.md#transfer-audit-20261027). This is an addition to the plan; new checks were not launched now.

Date: 22 October 2026, UTC. ID: **FIX-HNQ**. Ground: **HNSW-QUERY-NORM-REUSE-01 / HNQ01/run01**. Status: **a limited candidate by the reduction of the arithmetical work of the training**. This publication creates a plan; production, the new tests and the training were not launched. The checked code is core [ebaf7760a36d43172bd88317ff469edfd09a615b](https://github.com/lubochka/llm_mvp_core/commit/ebaf7760a36d43172bd88317ff469edfd09a615b). The next ID is set only by [registry 01](01-registry.md); [contract 03](03-test-and-execution-contract.md#native-ab-transfer) is inherited.

## 1. Why the candidate is admitted and what is not proven

During a real `KnnLogicalUnit.Train` every lesson is added to HNSW. Three traversal methods compare a query that is unchanged within the call with several vectors. The original cosine computes the sum of squares of the query anew at every comparison; B computes it once per call of the traversal method. This works inside the building of the trained memory, not in an unrelated benchmark.

| Axis of the original experiment | A | B | Limit of the conclusion |
|---|---:|---:|---|
| Main: constructions of the sum q² | 56 | 14 | −42, −75% of this component; **derived from the measured calls and the source**, not a measurement of CPU instructions |
| Main: elements of these sums | 3584 | 896 | −2688; not −75% of the whole work of the learner |
| Main Train wall | 3,1809 ms | 3,9071 ms | **+0,7262 ms**, +22,83% |
| Main Train allocations | 590 816 B | 590 872 B | **+56 B** |
| Main nested Add wall / allocations | 0.6745 ms / 15 592 B | 0.8039 ms / 15 648 B | Both axes are worse; the time is already included in Train |
| Warm Train wall / CPU | 100.7398 / 109.375 ms | 83.0755 / 78.125 ms | An observed gain of the first fit; cold/JIT and the fixed order A→B do not allow it to be ascribed to the factor |
| Warm nested Add wall | 24.9038 ms | 26.3246 ms | Worse, despite the better full Train |
| Warm Train allocations | 370 984 B | 371 016 B | +32 B |
| Warm: constructions of q² / elements | 14 / 896 | 8 / 512 | This is a separate panel, it must not be replaced with the main numbers |
| Old exact / new exact, warm→main | 4/4→4/4; 0/4→4/4 | The same | The training really acquires four new answers |
| Main near / composition / edge | 3/3; 0/8; 0/5 | The same | A generalization to composite and edge requests is not shown |

Primary sources: [A/A.json](https://github.com/lubochka/llm_mvp_core/blob/ebaf7760a36d43172bd88317ff469edfd09a615b/experiments-v2/RP01-MICRO/HNQ01/results/A/A.json), [B/B.json](https://github.com/lubochka/llm_mvp_core/blob/ebaf7760a36d43172bd88317ff469edfd09a615b/experiments-v2/RP01-MICRO/HNQ01/results/B/B.json), [metrics.json, including warm](https://github.com/lubochka/llm_mvp_core/blob/ebaf7760a36d43172bd88317ff469edfd09a615b/experiments-v2/RP01-MICRO/HNQ01/results/metrics.json), [report](https://github.com/lubochka/llm_mvp_core/blob/ebaf7760a36d43172bd88317ff469edfd09a615b/experiments-v2/RP01-MICRO/HNQ01/results/report.md), [the historical candidate.md](https://github.com/lubochka/llm_mvp_core/blob/ebaf7760a36d43172bd88317ff469edfd09a615b/experiments-v2/RP01-MICRO/HNQ01/results/candidate.md). The original source pin is `fb9175cc752d41e1cb525e0609b7c96140940217`.

The historical `NOT_SUPPORTED_FOR_MEASURED_AXIS` refers to main wall/allocations and is kept. The new plan recognizes a separate useful reading, less repeated arithmetic in an actual training, by the user's rule «any measured improvement of a useful axis». Raw honestly marks `derivedIsArithmeticProxyNotCpuTime:true`: 56 cosine calls and 14 query-method calls were measured directly, then the exact source links them with the number of sums. This is stronger than a free hypothesis, but not a proof of speed. Main CPU=0/0 means the resolution limit of the counter, not an absence of work. The first Add, which is not affected by the factor, also shifted the time; this is an additional reason for caution, not a proof of the cause of all fluctuations.

The saved indexes are bitwise identical A/B: warm `8513b90d12d0c0fa509b81f5d47b6dbf878b1e7bc05fa8e81fb6e3cdc9adf73e`, main `f99a03825ff16f17754e3909f64a4b4085563890471659345aee5c101d8cdb5f`. The 24 answers of each panel coincide together with confidence bits/evidence/warnings. +56 B agrees with an additional captured field in seven SelectNeighbours. A graph of eight nodes does not check the backward pruning of the links or concurrency.

Novelty: FIX-ATS/RRD/RMS refer to tensor kernels; FIX-HNQ changes the repeated norm of the dense query in `06.VectorSearch`. The BPE merge objective, other KNN distance functions and the routing are not added here.

## 2. The native path and the only substantive factor

| Section on the checked SHA | Future delta |
|---|---|
| [KnnLogicalUnit.Train:103–197](https://github.com/lubochka/llm_mvp_core/blob/ebaf7760a36d43172bd88317ff469edfd09a615b/21.AgentInfrastructure/Logical/KnnLogicalUnit.cs#L103-L197) | The real learner: BPE Train → Vectorize → index.Add. The substantive logic of the training is preserved |
| [HnswIndex.Add:49–96](https://github.com/lubochka/llm_mvp_core/blob/ebaf7760a36d43172bd88317ff469edfd09a615b/06.VectorSearch/HnswIndex.cs#L49-L96) | Already calls GreedySearch, SearchLayer and SelectNeighbours, including the backward pruning; do not rewrite the algorithm of adding |
| [GreedySearch:164–182, SearchLayer:190–223, SelectNeighbours:225–231](https://github.com/lubochka/llm_mvp_core/blob/ebaf7760a36d43172bd88317ff469edfd09a615b/06.VectorSearch/HnswIndex.cs#L164-L231) | One `QuerySquaredNorm(query)` at the beginning of every call; pass the result to all five cosine call sites |
| [Distances.CosineSimilarity](https://github.com/lubochka/llm_mvp_core/blob/ebaf7760a36d43172bd88317ff469edfd09a615b/06.VectorSearch/Distances.cs#L10-L22) | Leave the public method as before; it is an independent legacy oracle |
| [KnnLogicalUnit.ExecuteAsync:201–262](https://github.com/lubochka/llm_mvp_core/blob/ebaf7760a36d43172bd88317ff469edfd09a615b/21.AgentInfrastructure/Logical/KnnLogicalUnit.cs#L201-L262) | The real consumer of the trained tokenizer/index/examples. Do not copy it into Tests |

New private helpers in HnswIndex: `QuerySquaredNorm(float[] query)` and `CosineWithQueryNorm(float[] query, float[] candidate, float querySquaredNorm)`. The first sums `q[i]*q[i]` in float and in the former order. The second leaves dot and the candidate norm in float, then **the same** `MathF.Sqrt(na) * MathF.Sqrt(nb)` and `denom < 1e-9f ? 0f : dot / denom`. Do not cache sqrt instead of the sum, do not change the precision/SIMD, the search widths, the tie order or the zero guard. The norm is not saved between calls or in a checkpoint. The product factor B changes only the named sections of `06.VectorSearch/HnswIndex.cs`.

## 3. An explicit common RNG seam before A

Now `HnswIndex._rng` is a private static readonly `new Random()`; there is no seeded native API. The source-copy replaced it with seed7331. **This seed must not be transferred into the production default.** For the native A/B one common seam is assigned, the same before A and after B:

1. Keep the public `HnswIndex(int m=16, int efConstruction=200, int efSearch=50)`. It delegates to a new **internal** `HnswIndex(int m, int efConstruction, int efSearch, Random levelRandom)` with the former static `_rng`. The new readonly instance field `_levelRandom` is used only by RandomLevel; a passed null is rejected. The old callers and Load continue to use the same default RNG.
2. `06.VectorSearch/Properties/AssemblyInfo.cs` gets only `InternalsVisibleTo("LlmFromScratch.Tests")`. In `21.AgentInfrastructure/AgentInfrastructure.csproj` such a friend **already exists**; do not duplicate it.
3. Keep the public `KnnLogicalUnit<TInput,TOutput>.Train` with all former parameters/defaults. Move the common current body into the only private `TrainCore(..., Func<HnswIndex> indexFactory)`. The public Train passes `static () => new HnswIndex(8,64,32)`. The new internal `TrainWithIndexFactory` has the same eight mandatory arguments and the ninth `Func<HnswIndex> indexFactory`; it calls this same TrainCore. Neither a copied learner nor a second body appears. The new factory is checked for null before the training; the other guards and the operation envelope are kept.
4. In the learning process **one `new Random(7331)` per arm** is created. The factory creates the indexes m=8, efConstruction=64, efSearch=32, passing the same Random first to warm4, then to main8. Between the panels the RNG **is not reset**. The Existing/contract tests are launched as separate processes and do not spend this stream.

For exact counters the common Hnsw seam also sets an internal `Action<string,int>? TrainingTraceObserver`, null by default. The events: `AddBegin`/`AddEnd` in the try/finally of Add; `QueryMethod` with the length of the query at the beginning of the three methods; `Cosine` before each of the five comparisons. The common private `MeasuredCosine` in A merely reports the event and calls the unchanged Distances.CosineSimilarity; B passes the ready norm into its extended private form and then into CosineWithQueryNorm. The test collector counts only inside Add; the observer does not change the candidates, the RNG or the output of the algorithm. The collector is created before the measurement; the per-Add receipt is written after the interval is taken. This is a measuring precondition of the A/B, not a separate improvement and not a permanent telemetry of production. The future resources include identical probes of both arms; the historical percentages do not become expected. The A/B isolates the norm-factor on top of the common seam and does not measure the total price of all service changes against the original code without the seam. This limitation and the additional instance fields are stated in the report; a free integration is not promised.

The common harness commit affects these two native source files, one friend file, Tests/helpers/fixtures and the conditional build precondition 02. The candidate commit contains **only the norm factor of HnswIndex**, and not the seam anew. The old public APIs, the default RNG, the Save/Load schema and the tokenizer algorithm are kept. Both stages use native assemblies; the arm metadata does not choose the algorithm.

## 4. The mathematics and the limitations of the domain

For an unchanged q and a candidate v:

\[
a=\sum_i q_i^2,\quad b=\sum_i v_i^2,\quad c=\sum_iq_iv_i,\quad
\operatorname{cos}(q,v)=c/(\sqrt a\sqrt b).
\]

With N comparisons of one q the sum a does not depend on v. Moving its computation before the loop preserves the order of the summands inside a, b and c. The former threshold of the denominator remains in the implementation; the equality of the answers and of the float bits is confirmed on the original runtime. On the main trace C=56 cosine calls and Q=14 query-method calls: the work of the query norm changes from C·64 to Q·64. This is −75% of **the component of the query norm**, and not of wall, of the FLOPS of the whole Train or of the expense of BPE.

The condition is that q does not change until the end of the given method. The native Train passes fresh Vectorize arrays and completes Add synchronously; a concurrent mutation of the saved arrays is not checked by this experiment. After a Search is completed the user has the right to change the query and to call Search again: the new norm must be computed anew. For the backward pruning the query may be `_vectors[nb]`; no assumption about its unit norm is introduced. This is applicable to the cosine dense-vector path of different domains, but the measured training is only EN→RU technical instructions. An AST/order-aware distance, the accuracy of the translation on new constructions and the E2E dispatch do not follow from the identity.

## 5. The exact data, two minimal preparations and the repeated reading

There is no full saved KnnLogicalUnit in HNQ01: the index JSON does not contain the BPE tokenizer and the table of answers. Therefore **two minimal Train per arm** are justified here: warm on the first four lessons, then **a new Train on all eight**, not «to add four more». The saved graph is not presented as if it were the full trained Unit.

The only source of data: [`docs/plans/replanning-possible-diffs/experimets/results/2026-10-18/P125-enru-memory-01/`](https://github.com/lubochka/llm_mvp_core/tree/ebaf7760a36d43172bd88317ff469edfd09a615b/docs/plans/replanning-possible-diffs/experimets/results/2026-10-18/P125-enru-memory-01), the exact inputs are in [manifest HNQ01](https://github.com/lubochka/llm_mvp_core/blob/ebaf7760a36d43172bd88317ff469edfd09a615b/experiments-v2/RP01-MICRO/HNQ01/harness/manifest.json). The future fixture `Tests/Fixtures/ExperimentFixes/v1/HnswQueryNorm01/` contains byte-exact copies and a manifest with the source pin, the Git blob and SHA-256:

| File | Git blob |
|---|---|
| training-batch-B.json | `0c2a3d9a0da31b7277c0d215fb79ddebda49aa6c` |
| eval-inputs.json | `585bf30cad84b57b2e1f3fe8c00f171f2348c313` |
| panel-gold.json | `af73d89cfd5b42f954380437bc5596b46dae9498` |

| ID | TRAIN source | Target |
|---|---|---|
| tr01 | validate the file | «проверь файл» |
| tr02 | delete the cache | «удали кэш» |
| tr03 | copy the report | «скопируй отчёт» |
| tr04 | move the config | «перемести конфигурацию» |
| tr05 | upload the image | «загрузи изображение» |
| tr06 | download the package | «скачай пакет» |
| tr07 | save the draft | «сохрани черновик» |
| tr08 | archive the log | «архивируй журнал» |

Settings: UnitId=`hnq01-enru`, role=`translation-executor`, domain=`TranslationDomain`, dimensions=64, k=3, confidenceFloor=.70; BPE vocab=320. Parse the examples in the original order; check sourceId=simulation, heldOut=false, unique ID and the literal source/target. The native training examples have PredicateIds=[], DomainTags=["translation"], EvidenceIds=["P125-enru-memory-01:"+id]. The text selector is `s => s`. In the request: runId=`run01`, the same unit/role/domain, the source from eval, `new LogicalExecutionFlags()`, an empty metadata. The gold is not fed into the request. All 24 eval cases are taken from the file, without a selection of a convenient panel; the scorer reads the accepted variants and the original normalization after the outputs are saved.

On each panel perform Train once, 24 ExecuteAsync, save the state, restore a fresh instance and read **only x01,x04,x05,x08** for the restore parity with the already saved output of this panel. This is not a new fit. In warm, x05/x08 are not learned yet; the outputs of the restore are compared, not an invented correctness. Warm must have four different right oldExact, main four new right exact; 0→0 does not count as training.

### The full read-only bundle without a new production checkpoint schema

The future test helper `HnswQueryNormFixture.cs` saves under `learning/<arm>/state/{warm4|main8}/`:

- `tokenizer.json` through the existing BpeTokenizer.Save;
- `index.json` through the existing HnswIndex.Save;
- `examples.json`: the full LogicalKnnTrainingExample<string,string> from the trained `_examples`;
- `unit.json`: the original Manifest, identity, dimensions/k/floor and the assignment selector=string-identity-v1; `bundle.json`: hashes and native assembly identities.

Only the test helper reads the exact private project fields `_tokenizer`, `_index`, `_examples` through reflection. For the restore it calls BpeTokenizer.Load, HnswIndex.Load and the existing only private KnnLogicalUnit constructor with **11** parameters: string unitId, string role, string domain, BpeTokenizer, HnswIndex, Dictionary<string,LogicalKnnTrainingExample<string,string>>, Func<string,string>, int dimensions, int k, double floor, LogicalKnnModelManifest. The field/type/signature must coincide; otherwise it is a specific setup failure, without a search for another factory and without Train. This is a fixture adapter to the real native consumer, not a copy of Execute/Vectorize and not a public checkpoint API. An access to the private fields of Random is forbidden.

The snapshot is suitable for further **reads** of this string→string Unit; a continuation of Add/Train from it is not promised, the RNG continuation is not saved. After this assignment the reports and the already assigned E2E read the bundle/receipts; they do not repeat the warm/main preparation. A Missing/hash mismatch blocks the corresponding input, it does not permit a new attempt.

## 6. The native tests, the real existing assertions and the full budget

The future files in the namespace `LlmFromScratch.Tests.ExperimentFixes`:

- `Tests/ExperimentFixes/HnswQueryNormLearningTests.cs`: one Fact `NativeTraining_ReducesRepeatedNormWorkAndPreservesMemory`.
- `Tests/ExperimentFixes/HnswQueryNormContractTests.cs`: three candidate-only Facts below.
- `Tests/ExperimentFixes/HnswQueryNormFixture.cs`: loader/collector/bundle/scorer; without a learner copy.

The learning Fact performs the two panels of §5, records the real Train/Add/Execute/cosine/query-method counters, the outcomes of all rows, the confidence bits, the index/tokenizer/examples hashes, the manifest and wall/CPU/allocations separately for warm/main. The derived norm fields are always named source-derived; the scorer does not pass them off as CPU. The manifest parity excludes only TrainingTimeMs and ManagedAllocationBytes, which are shown as separate deltas; the other fields, the output strings, the confidence bits, evidence, warnings and the payload state must coincide A/B. The common assertions of A check a valid acquisition and the integrity; the improvement of the norm component and the A/B parity are checked by Compare after two terminal receipts. Main wall/allocations may get worse and must stay in the report.

The B-only Facts get the new private helpers through an exact lazy MethodInfo **inside the Fact**; the common test source does not access the absent B method during the compilation or the discovery of A. A missing method on B is an error, not a Skip.

1. `CachedNormCosine_MatchesLegacyOnFixedVectors`: six pairs q/v: [1,2,3]/[1,2,3], [1,0]/[−1,0], [1,0]/[0,1], [0,0]/[1,0], [1e−6,0]/[1e−6,0], [−2,.5,3]/[.25,−1,2]. The former Distances.CosineSimilarity is a bitwise oracle with one runtime; independently check the sign/zero/threshold by the formula of §4. Six computations of the new norm/cosine, six legacy cosine; without Add/Train.
2. `SeparateSearches_RecomputeQueryNorm`: a native seeded index with a=[1,0], b=[0,1]; two Add. Query=[1,.1] gives a; after the same array is changed to [.1,2] the next Search gives b and a new right score. Two Search in all; do not cache the norm by the object between calls.
3. `SeededSeam_PreservesLegacyPublicApiAndDefaultRandom`: both public signatures are unchanged, the default ctor keeps a reference to the old static RNG, the internal ctor to the passed Random. The check of the project fields is only read-only; zero Add/Train/Search. This is a compatibility of the common seam, not a separate measured win.

Three exact existing methods are launched before A and after B, the assertions do not change:

| Existing FQN after `LlmFromScratch.Tests.` | Expense of one launch |
|---|---|
| [KnnLogicalUnitTests.KnnLogicalUnit_TrainsWithBpeAndHnswThenPredictsNearestOutput](https://github.com/lubochka/llm_mvp_core/blob/ebaf7760a36d43172bd88317ff469edfd09a615b/Tests/KnnLogicalUnitTests.cs#L14-L57) | 1 Train, 1 BPE Train, 2 Add, 1 Execute; SECURITY is expected |
| [VectorSearchTests.Hnsw_SaveLoad_PreservesResults](https://github.com/lubochka/llm_mvp_core/blob/ebaf7760a36d43172bd88317ff469edfd09a615b/Tests/VectorSearchTests.cs#L55-L69) | 2 Add, 1 Search, 1 index Save/Load; a is expected |
| [VectorSearchTests.CosineSimilarity_IdenticalVectors_ReturnsOne](https://github.com/lubochka/llm_mvp_core/blob/ebaf7760a36d43172bd88317ff469edfd09a615b/Tests/VectorSearchTests.cs#L71-L76) | 1 legacy cosine, without training |

Fresh failures were not measured here. On a regression correct the five HNSW call sites, the norm scope/float order/threshold or a superfluous diff that was let in; do not change the expected SECURITY/a/one, do not remove the zero/negative case. On a mismatched graph first check the one RNG7331 between warm/main and the identical source/data hashes; do not change the seed for the sake of a PASS. A broken restore is corrected in the test bundle adapter by the exact native types, without a new fit. The preparation [02§10](02-learning-state-and-fixtures.md#native-build-prerequisite) is identical A/B.

**The full expense of the assignment:** the main A/B pair is 4 Unit Train, 4 BPE Train, 24 Add, 112 Execute (96 main +16 restore), 4 each of index Save/Load and BPE Save/Load. The existing tests add 2 Train/2 BPE Train, 8 Add, 2 Execute, 2 direct Search and 2 index Save/Load. The candidate contracts add 2 Add and 2 direct Search. In total **6 Unit Train, 6 BPE Train, 34 Add, 114 Execute, 4 direct Search, 6 index Save/Load, 4 BPE Save/Load**; DPO/SFT/teacher=0. The restoration adds nothing to the index. A:3 existing+1 learning=4 cases; B:3 existing+3 contracts+1 learning=7. In all 11 cases, five test processes, two Rebuild/discovery. The nested cosine calls are shown separately and do not count as additional Train.

## 7. The exact stages and the execution

The only root: `C:/Projects/llm_mvp_core`, branch `codex/dpo-implementation`. The future `Tests.Support/ExperimentTransfer/Run-NativeAB.ps1` is extended with PlanId=FIX-HNQ. The common harness §3/fixture/collector/test source is recorded **before A**. A: Rebuild Tests Release → discovery4 → existing → learning → terminal baseline-stage. Then one product norm factor/review/commit. B: Rebuild → discovery7 → existing → contracts → learning → compare. No checkout/worktree/copy or repetition of A.

```powershell
Set-Location C:/Projects/llm_mvp_core
$hnqBaselineCommit = (git rev-parse HEAD).Trim()
powershell -NoProfile -ExecutionPolicy Bypass -File Tests.Support/ExperimentTransfer/Run-NativeAB.ps1 -PlanId FIX-HNQ -Stage Baseline -SourceRoot C:/Projects/llm_mvp_core -BaselineCommit $hnqBaselineCommit
```

Only after the completed A and the candidate commit:

```powershell
$hnqCandidateCommit = (git rev-parse HEAD).Trim()
if ($hnqCandidateCommit -eq $hnqBaselineCommit) { throw "CANDIDATE_EQUALS_BASELINE" }
git merge-base --is-ancestor $hnqBaselineCommit $hnqCandidateCommit
if ($LASTEXITCODE -ne 0) { throw "BASELINE_IS_NOT_CANDIDATE_ANCESTOR" }
powershell -NoProfile -ExecutionPolicy Bypass -File Tests.Support/ExperimentTransfer/Run-NativeAB.ps1 -PlanId FIX-HNQ -Stage Candidate -SourceRoot C:/Projects/llm_mvp_core -BaselineCommit $hnqBaselineCommit -CandidateCommit $hnqCandidateCommit
```

The runner **is not implemented yet**. The existing filter is the OR of the three full FQNs of the table. The learning filter: `FullyQualifiedName=LlmFromScratch.Tests.ExperimentFixes.HnswQueryNormLearningTests.NativeTraining_ReducesRepeatedNormWorkAndPreservesMemory`; B contracts: `FullyQualifiedName~LlmFromScratch.Tests.ExperimentFixes.HnswQueryNormContractTests.`. Every test process is `dotnet test Tests/LlmFromScratch.Tests.csproj -c Release --no-build --filter <exact-filter>` with a separate TRX/results. A discovery of zero is an error. Root/HEAD/branch, the common harness/fixture hashes, the terminal A and the B-only diff are checked according to 03§9; the native VectorSearch/AgentInfrastructure/Tokenizer DLL Location/SHA/MVID are recorded after a separate Rebuild of each stage.

Output: `artifacts/fbe/FIX-HNQ/attempt-0001/`, the subdirectories `baseline/A`, `learning/A`, `after/B`, `contracts/B`, `learning/B`; the states are in §5. The A intent is immutable with candidate:null; B writes the candidate-binding separately. Foreign/completed results are not deleted. The main process deadline is 5 min, Rebuild 15 min; the actual counters/not_reached are saved in finally. Neither a formatter failure nor the absence of a new file assigns a replay by itself.

## 8. E2E and the ready assignment

This is a training of the EN→RU recipient, and not a choice of the domain. In [FIX-E2E](20-prompt-domain-e2e.md) the outer learned selector keeps the responsibility for the domain/role/typed handoff; the HNQ bundle may be a read-only receiver fixture only under a compatible assigned contract. It does not replace the existing receiver automatically and does not increase budget20. The direct Execute of the panel is not called a full prompt→domain E2E.

> **Only FIX-HNQ is assigned, after a separate decision on the transfer.** The model is the current default of the session without an override; the report is in Russian. Read AGENTS.md, CLAUDE.md, 50, 01, 02§10, 03§1–9; the skills in docs/skills: architect-behavior-classifier-SKILL.md, trainable-architecture-decision-SKILL.md, phase-planning-SKILL.md, plan-review-SKILL.md, code-examination-SKILL.md, test-integrity-SKILL.md, prompt-patch-authoring-SKILL.md, human-communication-GLOSSARY.md.
>
> NAMED_CHECK HNQ-TRACE-AXIS: WRONG: to call 56→14 a measured CPU speed-up or to replace the default RNG with 7331; CORRECT: the exact source-derived norm work inside the native Train, an explicit common RNG seam, the preserved default API and all resource regressions next to it. Use only the data and the budget of this card. After the only warm4/main8 save the full read-only bundle; do not retrain for the report. `report.md`, `report-for-user.md`, `comparison.json`, `status.json` are in the exact output root of §7. Any useful measured improvement is a success of its own axis/profile; this is not an automatic ProductReady. No new DPO: if there is a separate need, the generator is the external open Chinese model, the role of the human in the choice and the evaluation of the quality are performed by CODEX with astra 6 ultracode.
>
> One launch, one handle: exec_command.session_id → write_stdin with empty chars, a yielded functions.exec.cell_id → functions.wait, for another tool its documented wait. Wait in portions ≤60 s until terminal in the same turn; do not end with «жду» (I am waiting), do not do blind polling, a relaunch or a new attempt. A direct STOP/NEXT immediately ends the former ID, including the old report/commit/cleanup. Read the next stable ID from the row FIX-HNQ of the current registry, not from the old number of the experiment. Keep the old experiments. The documentary publication does not now permit an introduction, a training or a full CI.
