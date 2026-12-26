# FIX-PQ — build the set of POS bigrams of the query once when reading the trained memory

### What the transfer R15 protects · 15 November

On an empty memory Predict first applies the rules. For a non-empty memory 4ce8bdd0dd3 moved the collection of the ordered bigrams of the query before the traversal of the rows. With Q queries this is Q collections. The original experiment with 128 rows of memory and 32 queries observed a decrease of the allocations by 1 251 712 bytes. A good check uses a known memory and an outcome of the vote calculated in advance. A bad one requires the four old errors on PQ01 or counts 308 bytes as a mandatory saving on any query. For the separate work on the expectations see [card Q45](34-pos-bigram-learning-coverage.md). [The primary measurements of PQ01](../../../../experiments-v2/RP01-MICRO/PQ01/results/attempt-0001/costs.json) · [The product method](../../../../12.SemanticCompiler/Translation/PatternClassifier.cs).


<!-- EXECUTOR-CONTEXT-120:START -->
## The mandatory entry into the chosen transfer or owner section

[Contract 120](120-executor-context-and-test-repair-contract-2026-11-02.md) is mandatory: before a new audit/assignment read freshly and in full local/canonical AGENTS, CLAUDE, the 12 main skills and the additional experiment-design/test-integrity by role; restore truncations. The model is the default one without an override. This entry does not permit a run and does not change the data, budget, commands or the queue.

**Area:** this entry relates to each FIX/TEST/R/RF/C chosen below and to its own acceptance, and does not turn the whole file into one order. Do not reopen the already accepted parts; first reconcile the current source and the saved receipts of exactly the chosen owner.

**Applicable risks TRANSLATION:** Compare builder→learned memory→the ordinary tokenizer/executor/verifier. A true negative and marker-only, the exact topic/direction and the normalized RuleTags are not mixed; the negative semantic contrast and the kept correct translation are assessed separately, without a substitution of gold.

**What is expected from the tests:** this card's own data/positive/negative and the named ordinary caller have priority over the examples of 120. An example of another family does not add a fixture, Train or a new API. The full set of outer/nested Train/BPE/Grammar, readouts, restore and stages stays within the existing budget. A structural guard with Train0 is not declared new training.

**The order of the self-check:** source SHA + dirty bytes → named producer/caller/learner/state/consumer → own positive/negative witnesses → full outer/nested expense → assigned ordinary/restore/E2E checks. On a failure save input/expected/actual/stack + source/assembly SHA before restore; fixture/outdated contract/regression/infrastructure separately, gold/threshold/Skip do not cure an error. An assigned transfer/QA/repair includes the build, discovery, tests and the correction of a filter, fixture or expected value according to an independent contract; a repeated permission for this is not needed. Compare the mandatory names with discovery and the results of the same build, keeping the whole assigned coverage. Hand over to the author any unavailable source data, a disputed contract or the need for a new API/scientific experiment; do not replace them with a convenient analogue. With the current task for documents only, a run is not permitted. The terminal of the same handle, a report in Russian, STOP/NEXT are immediate; future checks remain UNRUN.
<!-- EXECUTOR-CONTEXT-120:END -->


<!-- BEGIN audit-91-applicability -->
## Addition of 28.10: the actual output and the provenance of the readings

For a resource transfer compare the actual native operations on the same trained state and in an equal window. Managed allocations, peak and CPU differ; the warm-up/drift are shown by blocks. P08 demonstrated a useful gold-mass effect at allocations+155.65%: the presence of a quality gain and of the code in the product does not cancel the HOLD on memory. The constant of a counter is not an observation.

For FIX-PQ the initial data, the doses, the model, the domain area and the oracle of the owner are preserved. This is an addressed condition of a future acceptance, not evidence of an already passed check and not a new run. The source of the error and the exact repairs are in [91/92](92-positive-transfer-followup-plan-2026-10-28.md).
<!-- END audit-91-applicability -->


<!-- BEGIN audit-84-applicability -->
## Clarification of the execution by the audit P02/P08/P09

The cost relates to an exactly named window. The counterexample P09: the difference of the allocations of four arm windows divided by 4 includes the creation of the inputs/cache/receipts and is not the constant cost of one Forward. For this optimization state the size of the work, the warmup, what is inside/outside the counters, and an equal harness of A/B; do not pin down exact bytes by one such average. Check the existing tests and supplement them with a learned fixture, do not declare them absent on the basis of one report.

Applicability: FIX-PQ. The ground and the addressed checks are in [plan 85](85-reporting-sampling-cache-repair-plan-2026-10-27.md), [the common contract 03](03-test-and-execution-contract.md). This is a strengthening of the setup, not a statement about the presence of a defect in every given source and not a new run. The initial experiment/budget/admission status are preserved; a continuation of a missed stage uses the same trained state; a new independent program must contain the assigned real training. On STOP/NEXT, follow the direct instruction of the user; do not continue the former task.
<!-- END audit-84-applicability -->


<!-- BEGIN audit-87-applicability -->
## Acceptance and the state of training: the audit of 28 October

The full resource budget must include the mandatory diagnostic calls and the failed attempts, with separate units model/layer and optimizer-call/effective-update. The counterexample P11: 40 model Forward of the main part +19 control ones =59; 8 optimizer calls give only 4 changes of the weights. Oracle/FD, declared mandatory, must influence the acceptance of the result and not only be output into the JSON. Confirm the equality to the old algorithm by an independent check, not by a comment in the source.

Applicability: FIX-PQ. The control of the report: the exact panel, a real training stage, a terminal completion and the performed mandatory checks are separate fields; the success of one axis does not equal the overall admission. The requirements from [plan 88](88-gradient-warmup-transfer-repair-plan-2026-10-28.md) are added to the initial recipe, do not change the historical results and do not assign a repetition of the training. The checks of a saved receipt use the raw of the already performed training; a new independent program must contain the assigned Train. If a new call of the model is needed, first assign the full budget explicitly, and do not hide it in the diagnostics. This is a preventive applicability, not an established defect of every given source. STOP/NEXT and the waiting for the original process handle from the card are preserved.
<!-- END audit-87-applicability -->

**Strengthening after R4:** exact128TRAIN/32EXAM and the resource check of the real reader are already introduced. A good oracle is the ordered memory/input+gold of every row, before11/32→after28/32 and identical A/B answers, plus the allocations on the same reader. A bad one: the helper accepts a HashSet, but the callback still copies it for every row; a signature alone does not check the reuse. The second Train must replace the assigned memory, and not silently double it 128→256; do not obtain the expected by the current Predict. The set of bigrams belongs to the query; another query must not receive the old set. Do not declare a resource improvement a new accuracy gain if the A/B answer is equal. The new assertions use the existing outputs, not additional fits. [67](67-transfer-repair-followup-audit-2026-10-27.md), [03§25](03-test-and-execution-contract.md#repair-followup-20261027).

**Clarification of the execution, 27 October 2026.** The code was introduced in `4ce8bdd0dd3`. A check of the type of the private SequenceDistance will not detect a collection of a HashSet inside OrderBy for every row. Confirm the number of collections/the expense of the real after-reader together with the assigned PQ panel 128/32, keeping all before/after answers and losses. The expected is not built by a call of the changed classifier. The empty fallback stays before the preparation of the query; the sizes of the memory and an unchanged method signature are not a measurement of training.

Common examples of a right and an erroneous check are in [contract 03§24](03-test-and-execution-contract.md#transfer-audit-20261027). This is an addition to the plan; new checks were not launched now.

ID: **FIX-PQ**. Date: 22 October 2026 UTC. Status: **a candidate for a narrow transfer; now only a plan**. The ground is the completed **POS-QUERY-SET-ONCE-01 / PQ01**, published in the new commit [a87fef91ba52e81c69dd63fbc094daa776f57095](https://github.com/lubochka/llm_mvp_core/commit/a87fef91ba52e81c69dd63fbc094daa776f57095). The number of the old experiment 50 and the number of this document 51 do not set the queue: the order and the next ID are taken only from [the registry](01-registry.md).

**Decision:** in the native `SemanticCompiler.PatternClassifier` of project 12, move the creation of the query bigram set out of every comparison with a learned row to the beginning of one `Predict`, after the check for an empty memory. In the historical panel of 32 reads of a memory of 128 rows the allocation decreased **3 050 752→1 799 040 bytes, −1 251 712, −41.03%**, with the same memory and the same answers. The quality after a real training is the same A/B: **11/32→28/32**. This is a success by the cost of using the result of the training; neural training, the quality of the translation of text and the routing of domains were not measured by this experiment.

## 1. The evidence, the limitations and the novelty

| Primary source at a87fef91… | What is checked |
|---|---|
| [Report](https://github.com/lubochka/llm_mvp_core/blob/a87fef91ba52e81c69dd63fbc094daa776f57095/experiments-v2/RP01-MICRO/PQ01/results/attempt-0001/report.md) | The factor, the source of the data, the scope and the historical limitations |
| [Raw A](https://github.com/lubochka/llm_mvp_core/blob/a87fef91ba52e81c69dd63fbc094daa776f57095/experiments-v2/RP01-MICRO/PQ01/results/attempt-0001/A/arm.json), [raw B](https://github.com/lubochka/llm_mvp_core/blob/a87fef91ba52e81c69dd63fbc094daa776f57095/experiments-v2/RP01-MICRO/PQ01/results/attempt-0001/B/arm.json) | `answers_before/after`, `memory_before/after_train`, `rows`, `composition`, three cost windows, the actual budget |
| [One diff](https://github.com/lubochka/llm_mvp_core/blob/a87fef91ba52e81c69dd63fbc094daa776f57095/experiments-v2/RP01-MICRO/PQ01/results/attempt-0001/one-factor.diff) | Only Predict and the private SequenceDistance; Train and the fallback did not change |
| [Fixture](https://github.com/lubochka/llm_mvp_core/blob/a87fef91ba52e81c69dd63fbc094daa776f57095/experiments-v2/RP01-MICRO/PQ01/results/attempt-0001/fixture.json), [source manifest](https://github.com/lubochka/llm_mvp_core/blob/a87fef91ba52e81c69dd63fbc094daa776f57095/experiments-v2/RP01-MICRO/PQ01/results/attempt-0001/source-manifest.json) | The saved 160 rows and the exact hashes; a repetition of the generator is not needed |
| [Historical host](https://github.com/lubochka/llm_mvp_core/blob/a87fef91ba52e81c69dd63fbc094daa776f57095/experiments-v2/RP01-MICRO/PQ01/host/Program.cs#L128-L164) | One native Train between 32before/32after; separate windows of reading and writing |

The source pin of the experiment itself is `d962f95805ae0c9c4ef5b3f50f0f65b2a4109d19`, the Git blob of the classifier `4d7a4c6ba2c9bb84bc915adebf7bd818135ebeba`, SHA256 of the source/A-copy `ccf8dd99d8e071c551eb176e1487d4c0272f6b32aa4979041f1fc650e25c468c`, of the B-copy `8a81dbd342920f0446a8eaab957f4ae940fa9b100e0184c6d3e8b7a1199497f8`. The source-copy experiment is not passed off as an already performed transfer to a native ProjectReference. The present documentary check read the raw A/B and compared the full memory and answer arrays; no new Train/Predict was performed.

| Measurement | A | B | Conclusion |
|---|---:|---:|---|
| Memory after Train | 128 rows | The same 128 rows, the same order | A real filling of the memory 0→128 |
| Correct before→after | 11/32→28/32 | 11/32→28/32 | There is an acquisition; factor accuracy delta0 |
| Became right / became wrong / answers changed | 19 /2 /22 | The same | All rows stay in the report |
| Different gold classes among the right after | 6 of 8 | 6 of 8 | Not a constant-label result |
| Allocation32after Predict | 3 050 752B | 1 799 040B | −1 251 712B, −41,03% |
| Allocation32before Predict | 3 336B | 3 336B | The frozen empty-memory fallback is not affected |
| Allocation of one Train | 2 072B | 2 072B | The cost of writing is not improved by this factor |
| Wall32after Predict | 20.5231ms | 16.0949ms | −4.4282ms, an observation of one pair |
| CPU32after Predict | 31.25ms | 15.625ms | A delta of one quantum of the CPU counter |
| Wall of one Train | 0.6109ms | 0.5236ms | Train is byte for byte the same; the shift is not ascribed to the query cache |
| CPU before-readout | 0ms | 15.625ms | A deterioration of the observation, despite the unchanged fallback branch |
| Peak working set of the process | 35 950 592B | 34 705 408B | A noisy process maximum; not a separate proof of causality |
| GC0/1/2 in all three windows | 0/0/0 | 0/0/0 | The allocation delta is not substituted with a retained-heap estimate |

**Any measured improvement of a useful reading is a success by this reading and profile; a growth of accuracy is not required.** What is measured here is a useful expense of the reader of the trained memory. A stable speed-up from one fixed order A→B is not established; a future native percentage is not promised in advance.

The composition of the data substantially limits the conclusion: TRAIN128 contains 49 unique sequences and 79 repetitions; EXAM32 contains 19 unique sequences. **26/32 of EXAM are literally present in TRAIN** and give 9/26→26/26; the other 6 give 2/6→2/6. The whole net increase +17 falls on familiar sequences. The two losses are the zero-based EXAM indexes11,21, both SOV; after the training TOPIC_OV7 and VSO2 are predicted. These are preserved shortcomings of the learner, not a regression of B against A. All four wrong after rows 11,21,24,30 stay in raw and in the report; no new data for the correction of these errors are assigned here.

Two inaccuracies of the historical prose are not inherited. First, the raw TRAIN counts show **classes 5 and 7 with 19 rows each**, so the constant label5 is indeed chosen by the smaller ID in case of equality; it gives 1/32. The phrase of the report «the tie was not needed» is inaccurate. Second, the 308 bytes below are an average over a specific panel, not a guaranteed price of a HashSet of any size.

[TEST-POS34](34-pos-bigram-learning-coverage.md) already sets a separate 6-row/4-query test of the acquisition of SVO/VSO **without a product diff**. FIX-PQ adds a new measured reader factor and a native resource comparison on the saved PQ160 data. The files of 34, its fixture, the budget and the former E25 result are not rewritten and are not executed automatically.

## 2. The exact code and the path of using the trained state

The only production file: [12.SemanticCompiler/Translation/PatternClassifier.cs](https://github.com/lubochka/llm_mvp_core/blob/a87fef91ba52e81c69dd63fbc094daa776f57095/12.SemanticCompiler/Translation/PatternClassifier.cs), class **`SemanticCompiler.PatternClassifier`**, not `SemanticCompiler29.PatternClassifier` of the same name.

| Section | The assigned diff / the contract to be kept |
|---|---|
| `Train`, lines 39–43 | **Do not change**: `_train.Clear(); _train.AddRange(examples)`. This is the writing of a labelled memory that preserves the order and the references to the arrays |
| `Predict`, lines 46–56 | After `if (_train.Count == 0) return PredictByRules(posSequence);` create one `HashSet<(int,int)> queryBigrams`; fill it with the neighbouring pairs in the former order; pass it into every distance call |
| `SequenceDistance`, lines 78–87 | Change the private first argument `int[] a` to `HashSet<(int,int)> bigramsA`; delete only the building of the query set. Keep the building of the set of the memory row `bigramsB`, intersection/union and `union==0 ? 0` |
| kNN/vote | `.OrderBy(...).Take(_k).GroupBy(...).OrderByDescending(g=>g.Count()).First().Key` is kept in full, including the stable order of ties |
| `PredictByRules` and `GenerateExamples` | Do not change; do not move the computation of the query set before the empty-memory guard |

The exact fragment to be replaced:

~~~csharp
if (_train.Count == 0) return PredictByRules(posSequence);
var queryBigrams = new HashSet<(int, int)>();
for (int i = 0; i < posSequence.Length - 1; i++)
    queryBigrams.Add((posSequence[i], posSequence[i + 1]));
return _train
    .OrderBy(t => SequenceDistance(queryBigrams, t.PosSeq))
    .Take(_k)
    .GroupBy(t => t.Pattern)
    .OrderByDescending(g => g.Count())
    .First().Key;
~~~

The private distance accepts the already built set **only for reading**. Do not add `IntersectWith`, a sorting of the query, a mutable static cache, a dictionary by the reference of the array, a cache of the memory rows, a dedup of the training rows or a new API. The method stays synchronous; a separate runtime switch by arm is not needed. The input and training arrays are not changed between/during this operation. The native API does not now protect against a concurrent mutation; a cached query is not declared a correction of thread safety.

The checked caller is [E25PatternClassifier.Run:20–47](https://github.com/lubochka/llm_mvp_core/blob/a87fef91ba52e81c69dd63fbc094daa776f57095/35.ExperimentsV2/Experiments/E25PatternClassifier.cs#L20-L47): Train128→Predict validation; [GlobalUsings:11](https://github.com/lubochka/llm_mvp_core/blob/a87fef91ba52e81c69dd63fbc094daa776f57095/35.ExperimentsV2/GlobalUsings.cs#L11) directs the alias to project12. The native test of this plan uses the same public Train/Predict directly. Therefore the specific reader on which the result of the training depends is measured, and not an abstract HashSet benchmark.

An important limit of the consumer: [18.CapabilityTraining/LlmIngredientLogicalUnits.cs:213–238](https://github.com/lubochka/llm_mvp_core/blob/a87fef91ba52e81c69dd63fbc094daa776f57095/18.CapabilityTraining/LlmIngredientLogicalUnits.cs#L213-L238) creates **another** `SemanticCompiler29.PatternClassifier` and gives its rule-label a contribution of 0.20 in the fusion. PQ does not prove an improvement of this path. The introduction of the report must not be repeated as a proof of a call of project12 from this fusion. FIX-PQ does not change project29/18, the lexical weights, the semantic authority or the route of the request.

## 3. The mathematics of preserving the answer and of the cost

For a sequence s we define the set of neighbouring **ordered** pairs:

\[
B(s)=\{(s_i,s_{i+1}):0\le i<|s|-1\},\qquad
d(q,t)=\begin{cases}0,&|B(q)\cup B(t)|=0,\\
1-\frac{|B(q)\cap B(t)|}{|B(q)\cup B(t)|},&\text{otherwise.}\end{cases}
\]

With an unchanged q the set B(q) does not depend on the chosen row t. Moving its building out of the loop changes neither the cardinalities nor the double division for any row. Inside `SequenceDistance` the passed set is not changed. Hence the whole ordered list of distances is the former one; the former stable OrderBy/Take/group order gives the same top-k and vote. The empty-memory branch returns before the building of the set. With length 0 or 1 the set is empty; with two empty sets the distance stays 0. A repetition of a pair does not increase its multiplicity; this is the former set semantics, and not a new simplification of the sentence.

This is an independent proof for the given native algorithm, and not a statement that POS bigrams preserve the full syntax. For example, `[3,8,7,3]` and `[3,8,7,3,8,7,3]` have one set of pairs; the global repetition is lost in both implementations. The direction of the pairs is preserved, but long dependencies, negation, AST and the quality of the translation of words are not proven here.

Let N be the number of memory rows, Q the number of answers. A builds the query set QN times, B Q times; the memory-row sets are still built QN times. Here N128,Q32, so **4096→32** query constructions, 4064 are saved. By the allocation delta the average price of one suppressed construction of the set is `1 251 712 / 4064 = 308B`. Equivalently, the sum of the prices of the query sets over the 32 inputs of the panel is equal to 9856B; the average 308 is not a universal constant for a long sequence/another runtime. The common kNN still goes through N rows and sorts the distances; the asymptotics of the whole search must not be called constant.

The mathematics supports the priority of a narrow neutral change, and the measured bytes confirm the benefit precisely after the training of this memory. The resource of Train is not obliged to decrease: its code does not change. The preservation of the answers does not turn into a statement about a new acquisition from the optimization of the reader.

## 4. The exact fixture, the state and the reuse

The future files:

- `Tests/Fixtures/ExperimentFixes/v1/PosQueryBigram01/fixture.json`: **a byte-exact copy** of the saved PQ fixture from §1;
- `Tests/Fixtures/ExperimentFixes/v1/PosQueryBigram01/manifest.json`: source/blob/SHA, split, k, domain/profile, expected composition and ownership;
- `Tests/ExperimentFixes/PosQueryBigramFixture.cs`: the native loader, separate TRAIN/query/gold views, a read-only snapshot and receipts; not a copy of the classifier.

Fixture SHA256 **`a62864516bc053f1d5a99f46dc9f913b3c13b776d9fe1fec02e70538b2a4027c`**. The actual JSON schema: `Seed=42`, `PerPattern=20`, `Split=128`, `Rows`160 with `PosSeq`/`Pattern`. Rows 0..127 are TRAIN, 128..159 are EXAM, without a re-sorting/deduplication/a new split. `GenerateExamples` is called **0 times** in the future transfer; the seed describes the historical origin, it does not assign a repetition of the generator.

Ordered TRAIN digest **`186baee96795c3822a96c07f86c45d1645728529f232758af082b302b80870a9`**, EXAM **`47d7861f1bb208b2c62248a08ae11669f6d42d99e6a46af6ee6ec8131512adf6`**. The hash algorithm from the host: SHA256 UTF-8 `string.Join("|", rows.Select(r => string.Join(".", r.PosSeq) + "#" + r.Pattern))`; no trailing newline. The manifest also keeps the raw SHA of the fixture, so that the canonical digest does not hide a change of the bytes.

The topic is **translation**, the profile is **word order by POS, 8 synthetic classes**. The language directions EN/RU and a textual POS tagger are not used. The values of the classes 0SVO,1SOV,2VSO,3IMPERATIVE_V,4IMPERATIVE_VS,5QUESTION_SV,6QUESTION_VS,7TOPIC_OV are kept. The tags 0..11 are the native vocabulary; the examiner passes only int[] into Predict and after the reading compares with a separate gold. The TRAIN labels are meant for Train; the EXAM labels do not enter the classifier and do not choose k, the budget, the checkpoint or a subset.

**The class has no ready native save/load API.** Train is the only public way to fill the table. Therefore do not promise a restoration of the learned S0 from the JSON of the memory through private reflection, a new constructor or a serialization of the whole object. On each of the two native sides one `PatternClassifier(k:3)` is created, one 128-row fit is performed, then the same instance is used by all 32after queries. These are exactly two acquisitions assigned in advance, and not an unnoticed producer for every assert. A training from the state of another card/on the six-row TEST-POS fixture does not suit the resource of a memory of 128 rows.

After the fit `state/learned-memory.json` and `state/manifest.json` are saved with the ordered sequences/labels, the input hash, the native identity and the result receipt. This is **an evidence snapshot, not a restore checkpoint**. The comparison/the report/a later check reads these files without Train/Predict. An additional live consumer may reuse the same instance only inside this assigned process; a new process would require a new explicitly assigned fit and is not launched here. An absent/unsuitable fixture is a setup defect, without a generation of another sample.

## 5. The native learning Fact and the proof that the memory is preserved

The new planned file `Tests/ExperimentFixes/PosQueryBigramLearningTests.cs`, namespace `LlmFromScratch.Tests.ExperimentFixes`, the only Fact **`OnePinnedBatch_PreservesLearnedAnswersAndMeasuresReaderCost`**. Use an ordinary ProjectReference to the native project12 from `Tests/LlmFromScratch.Tests.csproj`. Write the type in the code in full, `SemanticCompiler.PatternClassifier`; the one of the same name in project29 does not suit. Before the calls record the assembly Location/SHA/MVID and the source stage SHA. No Compile Include of a copied classifier or of the historical PQ assembly.

One arm, one fresh OS test process, the exact order:

1. Check the root/ownership/fixture hashes and the composition 128/32; create query views without the EXAM gold in the learner; allocate in advance two arrays answers32 and a prepared Train list. Create the classifier k3. Take a read-only memory snapshot: count0.
2. In one measured window perform **32 Predict before** over EXAM in the original order. This is the native rule fallback; its 11/32 are not passed off as a trained S0.
3. In a separate window **one `Train(train128)`**. After the window take the memory snapshot128 and the ordered digest, compare all rows/labels with the input. A non-zero after result then proves the participation of the memory; the number of entries by itself does not replace the quality.
4. In the third window **32 Predict after**, the same EXAM and order, the same instance. Save every label. No repetitions/warmup/separate hard-panel call.
5. Only from the saved arrays/gold compute before11/32,after28/32,19acquired/2lost/22changed, 6 different right classes, constant1/32, the known26 and unseen6 groups. A and B must coincide row by row before/after and by the learned-memory snapshot. If the native A diverges from the pinned semantics, record the drift, do not edit the gold/data for the sake of 28.
6. Write one terminal receipt; all further assertions/comparison/report work with it without a new fit/answers.

A read-only check of the actual `_train` is admissible here as an explicitly assigned test instrumentation from [host:275–289](https://github.com/lubochka/llm_mvp_core/blob/a87fef91ba52e81c69dd63fbc094daa776f57095/experiments-v2/RP01-MICRO/PQ01/host/Program.cs#L275-L289): `GetField("_train", Instance|NonPublic)`, a reading of the actual `List<(int[] PosSeq,int Pattern)>`, an immediate separate copy for the snapshot. An absence/another type of the field is a named compatibility failure. **A write of private state/reflection restore is forbidden**; the production API and the visibility do not change. Such an observation is not transferred to TEST-POS34, where the separate contract does not assign private reflection.

Measure according to [host Measure:249–273](https://github.com/lubochka/llm_mvp_core/blob/a87fef91ba52e81c69dd63fbc094daa776f57095/experiments-v2/RP01-MICRO/PQ01/host/Program.cs#L249-L273): current-thread allocated bytes, monotonic wall, process CPU and GC0/1/2. Data load, memory reflection, hash, scoring, IO and snapshots are outside the windows; the answers arrays are already allocated. Record the managed-thread identity before/after, the same runtime/ISA/config. CPU/peak are separate observations; do not add the windows to the process lifetime. Do not warm up Predict and do not perform a forced GC. The main measured success is the expense of the **after reader**, and not Train and not the empty fallback panel.

The main budget: **2Train, 256 presentations, 128Predict**; in each arm 1Train of 128 rows and 32before+32after. The generator, neural updates, optimizer, DPO, external models, warmups, repeats, additional hard readouts: 0. The hard subset is determined only by the already saved before-errors; its 19 right after out of 21 are read from the same arrays, no new Predict is assigned.

## 6. Two narrow contracts and the existing checks

The new `Tests/ExperimentFixes/PosQueryBigramContractTests.cs` contains two Facts. These are small contracts of the native reader, and not new independent experimental hypotheses. Their expenses are declared separately and are not part of the 32after allocation window.

**`EmptyMemory_UsesRulesWithoutMutation`**: one new k3classifier, 0Train. Four calls of Predict: `[]→3`, `[7]→0`, `[8]→3`, `[3,7,8]→1`. The expected values are set explicitly by the native rule contract, they are not computed by a call of the function being changed. Check that the input arrays are unchanged. This protects the early return, which must stay before the query set.

**`LearnedMemory_ZeroUnionRepeatedBigramsAndTiesAreStable`**: one new k3classifier, one Train of four rows **in this order**:

| TRAIN row | POS | Label |
|---|---|---:|
| T1 | `[3,7,8]` | SOV1 |
| T2 | `[8,3,7]` | VSO2 |
| T3 | `[3,8,7]` | SVO0 |
| T4 | `[]` | IMPERATIVE_V3 |

Six Predict: `[]→3`, `[7]→3`, `[8]→3`, `[6,6]→1`, `[3,8,7,3]→0`, `[3,8,7,3,8,7,3]→0`. The explanation of the oracle: an empty/singleton query has an empty set and distance0 to T4; for `[6,6]` all distances1, therefore the stable top3=T1,T2,T3 and with an equal vote label1 stays the first; the last two queries have the same set and the nearest T3. Compare all input and training arrays with the original copies after these six reads. The unusual inputNUMNUM checks the deterministic tie contract, it is not declared a right syntactic interpretation of a natural sentence.

Contracts A+B in total: **2Train, 8 presentations, 20Predict**; no private method calls/second fit for the sake of separate assertions. The matrix checks union0, singleton, an empty memory, set repeat, stable ties and immutability; separate additional contracts are not assigned automatically.

Six existing rule Facts keep their assertions and do not call Train:

| Full FQN after `LlmFromScratch.Tests.` | Decision |
|---|---|
| `E25E26E27Tests.E25_PredictByRules_ImperativeV_DetectedWhenVerbFirst` | The former verb-first expected |
| `E25E26E27Tests.E25_PredictByRules_SVO_WhenNounBeforeVerb` | The former SVO expected |
| `E25E26E27Tests.E25_PredictByRules_SOV_WhenVerbLast` | The former SOV expected |
| `SemanticCompilerTests.SemanticCompiler_PatternClassifier_Imperative_VerbFirst` | The former native rule contract |
| `SemanticCompilerTests.SemanticCompiler_PatternClassifier_SVO_NounVerbNoun` | The former native rule contract |
| `SemanticCompilerTests.SemanticCompiler_PatternClassifier_SOV_EndsWithVerb` | The former native rule contract |

Sources: [ExperimentsV2Tests:1589–1614](https://github.com/lubochka/llm_mvp_core/blob/a87fef91ba52e81c69dd63fbc094daa776f57095/Tests/ExperimentsV2Tests.cs#L1589-L1614), [SemanticCompilerTests:159–182](https://github.com/lubochka/llm_mvp_core/blob/a87fef91ba52e81c69dd63fbc094daa776f57095/Tests/SemanticCompilerTests.cs#L159-L182). For the two arms this is 12 direct `PredictByRules`, 0Train. The existing `E25_Run_Tier1_ProducesResult`, `E25_Run_EnhancedNotWorseThanBaseline`, `E25_GenerateExamples_HasAllPatterns` are kept, but are not launched by this filter: they would add a generation/fit and additional hard calls outside the budget.

Fresh failures **were not reproduced and are not declared established**. If A passes/B fails, mend the only factor: a query set mutation, a move before the guard, a lost stable-sort/group order or a wrong private argument. Do not change the old gold/expected/k and do not weaken the accuracy tolerance of the former E25. If the memory got another order, correct the fixture loader/the unintended Train diff. A wrong assembly is corrected by the ProjectReference/type binding, not by copying the classifier. For a build blocker there is only the common [02§10 prerequisite](02-learning-state-and-fixtures.md#native-build-prerequisite), identical A/B; the whole solution is not repaired.

## 7. The exact native A/B, the commands and the finite budget

Apply [03§9](03-test-and-execution-contract.md#native-ab-transfer). The future common helpers `Tests.Support/ExperimentTransfer/Run-NativeAB.ps1` / `Compare-NativeAB.ps1` are extended with one record **FIX-PQ**. Now they are **not created and not launched** by this document. Canonical root `C:/Projects/llm_mvp_core`, branch `codex/dpo-implementation`.

First the common harness commit: the new tests/helper/fixture and only the necessary identical build prerequisite with an unchanged product A. Its SHA is `$baselineCommit`. Perform the terminal A; then in the same root, outside the runner, introduce only the two sections of PatternClassifier, review/commit → `$candidateCommit`; perform B. The native A/B are not substituted with a flag in one candidate, a worktree, a sibling clone or the former PQ source-copy DLL.

~~~powershell
Set-Location C:/Projects/llm_mvp_core
$baselineCommit = (git rev-parse HEAD).Trim()
powershell -NoProfile -ExecutionPolicy Bypass -File Tests.Support/ExperimentTransfer/Run-NativeAB.ps1 -PlanId FIX-PQ -Stage Baseline -SourceRoot C:/Projects/llm_mvp_core -BaselineCommit $baselineCommit
~~~

After the terminal A and a separate product commit:

~~~powershell
$candidateCommit = (git rev-parse HEAD).Trim()
powershell -NoProfile -ExecutionPolicy Bypass -File Tests.Support/ExperimentTransfer/Run-NativeAB.ps1 -PlanId FIX-PQ -Stage Candidate -SourceRoot C:/Projects/llm_mvp_core -BaselineCommit $baselineCommit -CandidateCommit $candidateCommit
~~~

Per stage: one `dotnet build Tests/LlmFromScratch.Tests.csproj -c Release -t:Rebuild`, one discovery **9cases=6existing+2contracts+1learning**, then three separate test processes **existing→contracts→learning**. All execution calls are `-c Release --no-build`, with their own TRX/stdout/result paths. Zero/superfluous discovered tests are a setup defect. The existing filter is the OR of the six exact FQNs from §6 with `FullyQualifiedName=`. Contracts: `FullyQualifiedName~LlmFromScratch.Tests.ExperimentFixes.PosQueryBigramContractTests.`. Learning:

~~~text
FullyQualifiedName=LlmFromScratch.Tests.ExperimentFixes.PosQueryBigramLearningTests.OnePinnedBatch_PreservesLearnedAnswersAndMeasuresReaderCost
~~~

| Part A+B | Train | Rows presented | Predict | Direct PredictByRules |
|---|---:|---:|---:|---:|
| The main 128-row acquisition/readout | 2 | 256 | 128 | 0 |
| Two new contract Facts per arm | 2 | 8 | 20 | 0 |
| Six existing Facts per arm | 0 | 0 | 0 | 12 |
| Compare/report/snapshot analysis | 0 | 0 | 0 | 0 |
| **Overall limit** | **4** | **264** | **148** | **12** |

In all 6test processes/2Rebuild/2discovery. The internal call of the fallback from the empty-memory Predict does not count as a separate external `PredictByRules`; the separate last column is only the 12existing direct calls. Hard-panel repetitions 0, generator 0. Deadline5min/test process,15min/Rebuild; the deadline does not increase the number of fits.

Output **`artifacts/fbe/FIX-PQ/attempt-0001/`**: `baseline/A`, `contracts/A`, `learning/A`, `after/B`, `contracts/B`, `learning/B`. CreateNew `intent.json` before the first substantive call, `candidateCommit:null`; B separately creates `candidate-binding.json` with the SHA/ancestry/intent digest. The native DLL Location/SHA/MVID, the test/fixture/source hashes and runtime/ISA are checked at every stage. B accepts only its own rebuilt native assemblies, not the old A binary.

The learning arm saves `arm.json` with all before/after arrays, `costs.json`, `input-manifest.json`, `state/learned-memory.json`, `state/manifest.json`, `ownership.json`, `status.json`, native provenance, completed/not_reached counts. In the finally, save the available raw before the original error; do not write an absent after down as a measured 0correct. The final comparer reads the ready A/B and writes `comparison.json`, the Russian `report.md` and `report-for-user.md`. An absence/error of the formatter does not assign one more fit.

An existing completed output is read; a live handle is waited for; an incomplete/unknown owner is documented as a defect. Do not delete folders/claims, do not choose attempt-0002 automatically. The native measured allocation advantage is assessed by the facts, without a hard threshold41.03%. A gain that is not reproduced is recorded honestly; a useful improvement of another axis is still shown with its limitations and all regressions, but it does not replace the confirmation of the allocation hypothesis itself.

## 8. Prompt→domain, the result and the ready prompt

This factor does not create a learned route and does not convert class0 into domain0. [FIX-E2E20](20-prompt-domain-e2e.md) keeps its own selector/FlowRef/receiver/data/budget; FIX-PQ adds 0Train/Route/HTTP to it. The PQ receipt may be attached as provenance only of the project12 reader that is actually used. A change of the project29 fusion to project12 would need a separate positive experiment text→POS→the chosen receiver→the answer and is not assigned here. Do not declare direct POS predictions a performed user E2E.

The report in Russian: the exact native learner and factor → memory 0→128 and answers 11→28 → familiar 26/new 6 → all four after errors and two losses → source/memory/answer parity → after-reader allocation next to before/Train/CPU/peak → domain/consumer/state-restore limitations → the candidate decision. Do not correct the original PQ raw/report and TEST-POS34 retroactively; the inaccuracies of the report that were found are explained separately above.

~~~text
The current entry of this task to hand over (02.11.2026): read in full the card C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/51-pos-query-bigram-reuse.md. A fresh full reading of AGENTS/CLAUDE and of the main skill stack: C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/120-executor-context-and-test-repair-contract-2026-11-02.md, §1; additional roles and the result of their application: C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/experimets/40-effective-executor-context-2026-11-02.md, §2; the check of applicability and the analysis of failures: C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/experimets/codex-42-postmerge-executor-checks-2026-11-02.md. The short lists of skills below only supplement this entry. Only the ID/stage directly assigned by the user is executed; the old imperative "implement/launch" does not permit execution under a documentary order. The data, one factor, the model, the commands, the budget and the good/bad examples are taken from this full card; an unresolved contradiction is not resolved by fitting gold, by new training or by a mechanism of another owner.

Execute only the separately assigned FIX-PQ; for now this is a documentary plan.
The model of the executor is the default of the current session, without an override; the reports are in Russian:
artifacts/fbe/FIX-PQ/attempt-0001/report.md and report-for-user.md.
Read AGENTS.md/CLAUDE.md,02/03 and this card. The skills in docs/skills:
architect-behavior-classifier-SKILL.md,trainable-architecture-decision-SKILL.md,
intent-to-plan-SKILL.md,phase-planning-SKILL.md,plan-review-SKILL.md,
code-examination-SKILL.md,generated-code-review-SKILL.md,test-integrity-SKILL.md,
prompt-patch-authoring-SKILL.md,human-communication-GLOSSARY.md,
human-readable-architecture-audit-SKILL.md. Do not look for another host/model/corpus.
Native type SemanticCompiler.PatternClassifier project12; k3; pinnedPQfixture.
One factor: a queryHashSet once per Predict after the emptyguard; the memory and the vote are as before.
Main:2Train/256rows/128Predict; with the exact contracts the total is 4Train/264rows/
148Predict+12directrulecalls,6testprocesses. Generator0; do not start TEST-POS/E25Run.
A native Save/Load is absent: 0reflection restore; one fit per arm and reuseinstance/raw.
Any useful measuredgain is a success of the axis/profile, accuracy does not have to grow.
Do not call TRAIN-overlap a generalization and do not pass off project29fusion as project12.
The default executor does not replace CODEX astra 6 ultracode in the separate role of DPO selection/
quality. An external open Chinese model generates new DPO only under
a separate assignment; here DPO/teacher0.
One live process/handle: an execsession is waited for with write_stdin of the same session_id;
a yielded functions.exec: functions.wait of the same cell_id only after the yield.
First study other tools by their schema; wait for terminal in the same turn in portions of ≤60 seconds.
Do not end the round instead of waiting; do no blind polling, watcher loop, relaunch.
At STOP/NEXT stop the former ID immediately: it is forbidden to finish its report,
tests,commit,cleanup. NEXT only by the stableID of registry 01, not by the old number of the experiment.
Keep the old experiments/results; use ready receipts without a new Train.
~~~

The present document did not perform product edits, build, tests, Train/Predict or a publication of the trained state. The future result must name separately the execution status, the learning validity, the measured useful axes and the limitations; parity alone or the number of records alone is not enough for a statement about training.
