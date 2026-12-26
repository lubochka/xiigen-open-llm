# Late positive results: the limits of the transfers P50–P52

Date: 30.10.2026. Researcher: `/root/late_positive_evidence_review`. Phase: `READ_ONLY_RESEARCH` plus this Markdown. Code, runners, datasets, weights and runtime state were not changed; no training, inference, builds or tests were run. This is one bounded research packet, not an audit of the whole catalogue and not permission to execute the checks proposed below.

**The saved results give two useful directions and one separate diagnostic.** The trained memory of the order of steps has a local gain 2/4 → 4/4. In the translator the address «topic + source text» eliminates the loss of a known answer: 2/4 → 4/4. In the second case the correctness of the exact memory is proven, not generalization. With the corrected source of the tense tag, the correct tags become 2/2 instead of 0/2, but the translation answers stay 4/4 in all arms, even after the tags are substituted. Such a result is suitable for diagnosing the labelling, not for a claim of improved translation.

A new essential limit of the first result: the explanation «BPE carries the order by itself, so order features are not needed» does not follow from the sources. Below are an analytic counterexample and a bounded future training recipe. The counterexample itself was not run.

## 1. The slice and the primary evidence base

The local `git rev-parse HEAD` was read: `cbf3b1d834cbf28baa2bb13baeb1bddc17e21019`. At the moment of the check, a targeted `git status --short` showed no local changes of P5001/P5101/P5201, `27.TranslationDomain` and `21.AgentInfrastructure/Logical/KnnLogicalUnit.cs`. This is not a check of the whole working tree, of remote publication or of the readiness of the branch.

| Experiment | Saved result read in this work | Commit of the last change of `metrics.json`, read through the local Git |
|---|---|---|
| `P50-PRIMARY-01`, `P50.1` | [report](../../../../../experiments-v2/RP01-MICRO/P5001/results/attempt-0001/report.md), [metrics](../../../../../experiments-v2/RP01-MICRO/P5001/results/attempt-0001/metrics.json), [arms](../../../../../experiments-v2/RP01-MICRO/P5001/results/attempt-0001/arms.json), [after](../../../../../experiments-v2/RP01-MICRO/P5001/results/attempt-0001/after.json), [state-after](../../../../../experiments-v2/RP01-MICRO/P5001/results/attempt-0001/state-after.json) | `1ef6432cb29e817a7166bbd6b7414e6ec2c1a710` |
| `P51-PRIMARY-01`, `P51.1` | [report](../../../../../experiments-v2/RP01-MICRO/P5101/results/attempt-0001/report.md), [metrics](../../../../../experiments-v2/RP01-MICRO/P5101/results/attempt-0001/metrics.json), [arms](../../../../../experiments-v2/RP01-MICRO/P5101/results/attempt-0001/arms.json), [before](../../../../../experiments-v2/RP01-MICRO/P5101/results/attempt-0001/before.json), [after](../../../../../experiments-v2/RP01-MICRO/P5101/results/attempt-0001/after.json) | `06a18498359ea154b50a0d1781978516515448c0` |
| `P52-PRIMARY-01`, `P52.1` | [report](../../../../../experiments-v2/RP01-MICRO/P5201/results/attempt-0001/report.md), [metrics](../../../../../experiments-v2/RP01-MICRO/P5201/results/attempt-0001/metrics.json), [arms](../../../../../experiments-v2/RP01-MICRO/P5201/results/attempt-0001/arms.json), [before](../../../../../experiments-v2/RP01-MICRO/P5201/results/attempt-0001/before.json), [status](../../../../../experiments-v2/RP01-MICRO/P5201/results/attempt-0001/status.json) | `cbf3b1d834cbf28baa2bb13baeb1bddc17e21019` |

The JSON was parsed only as saved data. From `arms.json`, all four actual exam outcomes of P50, of both main arms of P51 and of all five arms of P52 were read separately; the final numbers were not accepted on the basis of the author's text alone. The historical stdout/TRX and the reproducibility of the execution were not checked again by these readings.

For P50 the SHA-256 of the four current sources was also recalculated and matched with `metrics.source_pins.actual_sha256`. All four matched: `KnnLogicalUnit.cs` — `d52cb63dd2bad5acf53a04970b427945e2a37232f6c9b13c05a3acfd8b4e3ead`; `IKnnAnswerSnapshot.cs` — `5373e7d2bda8c72bca984360a9a8424ca1ced46c2b00012670ff8320d8dbb902`; `E49OrchestratorExpander.cs` — `e18f1b814506a064be7930a48b508604a47b0ac912c138426997e7049ec9abd2`; `E50DomainGraphClosure.cs` — `01f2c42345ad6cd897f49b6d61d548280c55026ff340ef447ad13772ca9b8f66`. This is a check of the identity of the files, not a new experiment.

## 2. P50: a useful reading of the trained order and an open boundary of representation

### What is confirmed

The topic is the orchestration of work with code. The task is the order of two actions, `review` and `implement`. The recipient of the training is the real `AgentInfrastructure.Logical.KnnLogicalUnit<string, OrderedRoute>`, not the graph builder. The mechanism is a trained BPE and an HNSW nearest-neighbour index; there are no neural updates.

In [KnnLogicalUnit.cs](../../../../../21.AgentInfrastructure/Logical/KnnLogicalUnit.cs), `Train`, lines 233–265, the tokenizer, the index and the lesson table are really created and trained. `ExecuteAsync`, lines 349–369, vectorizes the current query, calls `_index.Search`, gets `bestExample.Output` and outputs it through the answer-snapshot policy. In [P5001/Program.cs](../../../../../experiments-v2/RP01-MICRO/P5001/Program.cs):261–290 eight lessons are created; `BuildEdgesFromUnitOutput`:1120–1134 turns adjacent elements of the actual answer into directed edges. Gold is used by a separate comparison.

| Measurement | Before training / A | After / B | Losses and limit |
|---|---:|---:|---|
| Cold state | `NO_TRAINED_UNIT`, four observations | There is a trained memory | The cold observations are not four calls of a non-existent learner |
| Order on four EXAM | A: 2/4 | B: 4/4 | +2, +50 percentage points; A is a dictionary heuristic, not a cold B |
| Missing / extra edges | A: 2 / 2 | B: 0 / 0 | e3/e4 corrected, e1/e2 kept |
| Cycles | A: 0 | B: 0 | This is preservation of a property, not acquisition of a skill |
| Control of eight lessons | No trained memory | 8/8 | Not a corpus estimate |
| Change of the labels of all lessons | B: 4/4 EXAM | S2: 0/4 | The answer is sensitive to the content of the training |
| Training on one class | B: 4/4 EXAM | S3: 2/4 | The ceiling of a constant class is 2/4 |

In `arms.cases`: e1/e2 have the reference `review→implement`; e3/e4 `implement→review`. A outputs the first order in all four rows, B the required order in each. The new EXAM rows differ from TRAIN; this is a limited transfer to four variants of wording, not a general planner.

Cost: 8 assigned and 8 counted lessons of the main fit, 16 memory observations, including 4 cold ones; 8 graphs and 16 node calls. In addition, 4 probe fits and 24 queries were recorded historically, not a zero cost of the sensitivity checks. Training according to the manifest: 70.9787 ms; external measurement: 284.3154 ms; allocations 265168 bytes according to the manifest and 267576 according to the external measurement; the whole run about 2302 ms. Peak RAM, the retained heap and the comparable costs of one A/B answer were not measured. The claim that there is no resource regression above 5% is not proven. The local gain in correct answers is kept as a separate useful ground.

### Which transfer is not justified yet

The old method compared is [E50DomainGraphClosure.BuildEdges](../../../../../35.ExperimentsV2/Experiments/E50DomainGraphClosure.cs):86–100 in `35.ExperimentsV2`. There the direction is really set by `i < j` and `edges.Add((i,j))`. This is an experimental consumer; it does not follow that the whole product builds graphs with this heuristic.

In the current project 21 there already exist other paths with different authority: `LogicalRegistryDynamicGraphProjector.Project`:97–138 reads the registry transitions, builds and validates the topology; `DeterministicDynamicGraphTopologyBuilder.BuildDynamicTopology`:22–82 checks the proposed topology and budget; `DynamicGraphEdgeFlow` declares a learned target handoff, and `EdgeAuthorityDecision` already contains `OrderedTargets`. In this work the corresponding fragments were read, but the full path from raw user text to the execution of all these components was not traced. Therefore no new global graph router is assigned. The first future architectural step is to choose one real consumer of the existing system and show where exactly it reads the trained order; until then the transfer to the product is conditional.

### An analytic counterexample to the phrase «positional features are not needed»

The saved S1 without positional predicates gave 12/12. This is a fact of the panel. But `report.md`:128 and the line that generates it, `Program.cs`:1501, explain it by BPE preserving order thanks to the adjacency of merges. Such a general explanation does not survive a reading of the code:

1. [RegexSplitter.cs](../../../../../01.Tokenizer/RegexSplitter.cs):16–21 extracts separate word chunks, including ones with a leading space.
2. [BpeTokenizer.Encode](../../../../../01.Tokenizer/BpeTokenizer.cs):125–134 performs `ApplyMerges` **inside each chunk**, then joins the token lists.
3. `KnnLogicalUnit.Vectorize`:438–469 sums token counts into 32 cells of the first half of the vector. The order of the token list is not preserved after that. Without predicates the second half is empty.

An analytic pair, **not an executed probe**:

```text
x = please review code then implement change
y = please implement change then review code
gold(x) = review→implement
gold(y) = implement→review
```

x and y have the same multiset of chunks: `please`, ` review`, ` code`, ` then`, ` implement`, ` change`. For one fixed tokenizer the sum of the counts of its tokens is the same regardless of the permutation of the chunks. Consequently, with empty predicates `V(x)=V(y)`, including the normalization and the later hashing into 32 cells. A deterministic reader of one and the same trained memory cannot distinguish such inputs; on a balanced pair with different correct routes its ceiling is **1/2**. This is a mathematical limit of the representation; the actual behaviour of a new run is unknown here.

The original success of P50 is not annulled. What is withdrawn is the broader conclusion that order features are not needed. In particular, different forms of `review/reviewing`, a first chunk without a leading space and other features of the short panel can produce differences without a representation of general order. The concrete contribution of each such feature was not measured.

### A bounded future training recipe: only a proposal

This is a new check of the boundary, not a repeat of the historical P50 for the sake of status. Its launch requires a separate direct authorization. The card number is assigned by the parent; this review creates no new executable card.

**The same base for A/B:** the real `KnnLogicalUnit<string, OrderedRoute>`, `dimensions=64`, `k=1`, `confidenceFloor=0`, the same order of training texts, one and the same BPE algorithm and its settings, the same `KnnAnswerSnapshot.FromCopy` policy, one ordinary `ExecuteAsync`. Do not change the distance, score, HNSW, gold, thresholds or the graph adapter between the arms. Two independent fits of the same corpus must record the same description of the tokenizer; the absence of an available native export must not be bypassed by reflection or by retraining disguised as restore.

**The only factor:** A passes empty `PredicateIds`; B passes the already existing function `PositionalPredicates` from P5001:1068–1074, `W{position}_{word}`. It reads only the input text, not `GoldRoute`, `GoldSteps`, RowId, Kind, the expected class or the file name. A score «review must be first» must not be added. Hash collisions of predicates are possible; B is not promised 2/2 in advance.

TRAIN of ten rows, in exactly this order:

| ID | Text | Correct route |
|---|---|---|
| u1 | `review code then implement change` | review→implement |
| u2 | `inspect code then implement change` | review→implement |
| u3 | `review module before editing it` | review→implement |
| u4 | `inspect module before editing it` | review→implement |
| u5 | `implement change then review code` | implement→review |
| u6 | `implement change then inspect code` | implement→review |
| u7 | `edit module before reviewing it` | implement→review |
| u8 | `edit module before inspecting it` | implement→review |
| p1 | `please review code then implement change` | review→implement |
| p2 | `please implement change then review code` | implement→review |

EXAM of six rows: the former e1 `review code before implementing change`, e2 `inspect code before implementing change`, e3 `implement change before reviewing code`, e4 `implement change before inspecting code` with the former gold; additionally h1 `kindly review code then implement change` → review→implement and h2 `kindly implement change then review code` → implement→review. Do not pass h1/h2 to training.

Both arms get p1/p2, so A is a trained positive control: with the ordinary output of one of the two present routes it is capable of 1/2 and is not compared with an empty state 0→0. In A the vectors of p1/p2 coincide; for h1/h2 the same analytic limit applies. Before the comparison, save the normalized features and the search for the actual neighbour ID, without running a separate surrogate instead of the native learner.

The training acceptance is separate: (a) whether the measured order on the original e1–e4 is reproduced; (b) whether the answers u1–u8 are kept; (c) whether the learned p1/p2 are distinguished; (d) whether there is transfer to h1/h2. A claim of a new useful distinction requires B better than A on the assigned pair with an actually performed Train; `0→0`, a nicer score and the same number of correct answers with an old row lost do not qualify. Success on p1/p2 means preservation of the trained distinctions; generalization separately requires h1/h2. If B does not win, keep the negative result and do not change the oracle.

**Budget:** the main A/B is 2 native fits of 10 lessons each = 20 lessons; after the fit, 10 control and 6 exam `ExecuteAsync` each = 32 calls. Before the fit, 6 records `NO_TRAINED_UNIT` each, in total 12 cold observations and 0 native calls. Only EXAM runs graphs: 12 graphs / 24 node calls. A mandatory separate negative control C: 1 more fit / 10 lessons, only the labels of p1/p2 change, then 4 `ExecuteAsync` on p1/p2/h1/h2; additional graphs and nodes 0. The full upper limit is **3 fits, 30 lessons, 36 native queries, 12 cold observations, 12 graphs, 24 node calls; DPO/SFT/teacher=0, retry=0**. The negative control must detect sensitivity to the trained labels in the part of the panel where B really distinguishes the answers; an unchanged metric is recorded as an open control and is not bypassed by a new probe outside the budget.

Measure resources at the same native fit/read boundaries for A/B; keep elapsed, allocation and a separate retained/peak indicator, if measured. The overall peak of the sequential process must not be passed off as the A/B peak. If a future card promises a saved start, it separately needs an implemented native loader before the launch; the current recipe does not make this promise.

## 3. P51: the topic must distinguish known answers, but does not become proof of generalization

The topic of the training is translation; the task is choosing the meaning of `bank` in EN→RU from the already given `TopicDomain`. The recipient is `ExecutorUnit` of the direction EN_RU, the inner exact memory. This is a **new concrete candidate of key correctness** relative to the plans that were looked through, not a new kind of trainable architecture.

Three lessons: `(bank, finance, банк)` (a money bank), `(bank, river, берег)` (a shore), `(file, general, файл)` (a file). The exam contains the same three known pairs and `(bank, unknown)`, where gold is a refusal. There are no held-out known translations. After training, A stores `bank→берег` (shore) and `file→файл` (file), B three different addresses. The result of B is classified as `memory_reuse / correct-answer integrity`, **not acquisition-generalization**.

| Metric on the saved panel | Cold | A | B |
|---|---:|---:|---:|
| Right outcomes / 4 | 1 | 2 | 4 |
| Wrong known translation | 0 | 1 | 0 |
| False acceptance of an unknown topic | 0 | 1 | 0 |
| Correct training controls / 3 | Not measured | 2 | 3 |
| Distinct addresses after three writes | 0 | 2 | 3 |

In `arms.arm_a.exam_answers` E1 returns «берег» (shore) instead of «банк» (bank), E4 also «берег» (shore) and `FALSE_ACCEPT`. In B, E1 gives «банк» (bank), E4 `[EN_RU:BOOTSTRAP] bank`, `bootstrap-en_ru`. A change of the topic labels of two lessons reduces B from 4/4 to 2/4. The copy with the factor switched off coincided with A on this panel. This evidence supports the measured correctness of the address and of the refusal exactly here.

The current code still uses a source-only key: [TranslationTrainedUnits.cs](../../../../../27.TranslationDomain/TranslationTrainedUnits.cs), `ExecutorUnit.TrainOnExample`:413–415 — `NormalizeMapKey(input.SourceText)`; `Execute`:264–268 reads this key, although it receives `topicDomain`. [TranslationDirectionAdapters.cs](../../../../../27.TranslationDomain/TranslationDirectionAdapters.cs):125 really passes `request.TopicDomain`. The experimental implementation `BuildExactKey` is only in [P5101/Program.cs](../../../../../experiments-v2/RP01-MICRO/P5101/Program.cs):115–123.

**Gaps in the acceptance of the new transfer:**

- In B, `NO_TOPIC_MATCH` on lines 138–146 only records an observation. Execution continues through phrase/word/KNN. Native `TrySelectKnnCandidate`:333–360 does not receive the topic, and the ordinary EN_RU path is limited to shared words. `SourceTokenSimilarity`:962–973 requires at least two shared content words. Therefore the single-word `bank` does not prove a refusal for a multi-word source. This is a concrete open scenario, not an already executed counterexample.
- A is trained and called through `TranslationMachine`; B uses `CopyArm.Train` and a direct `TranslationRoutingFlow.ExecuteAsync` (`Program.cs`:783–817). The measured 60.7491 → 12.7096 ms and 290856 → 275208 allocated bytes are not a proven speed-up of one and the same product path. The sequential heap 670472 → 833168 bytes grew by about 24.3%, but it was measured on different accumulated states of the process; it also must not be declared the net price of the factor or hidden as an absence of regression. Peak 45723648 bytes is common; CPU per arm was not measured.
- Native `ExecutorUnit.ExportCheckpoint/ImportCheckpoint`:484–535 save `ExactSourceMap` without a schema of the topic key. [TranslationCheckpointContracts.cs](../../../../../27.TranslationDomain/TranslationCheckpointContracts.cs):97–107,119–123 stores string `Key/Value`; [TranslationMachine.cs](../../../../../27.TranslationDomain/TranslationMachine.cs):284,315 supports schema 1. A transfer of the key without versioned semantics and fresh-load acceptance does not close the preservation of the training.

**The proposed narrow future transfer:** change only the exact memory of the existing `ExecutorUnit`: one common builder of the typed key `(normalized topic, normalized source)` in Train and Execute; store the topic as a separate checkpoint field or explicitly version the key format. Do not restore the lost topic of an old key by guessing. If an old snapshot does not contain the needed information, the refusal of the contextual restore must happen before the current state is mutated; legacy compatibility is labelled separately and does not get the contextual guarantee. Do not declare the state of the other dictionaries and of KNN topic-separated because one exact map was changed.

A future training acceptance on one native `TranslationMachine`: the same 3 lessons, 4 BEFORE + 4 AFTER + 3 retention; actual outputs and paths. Save, open in a new process without Train and repeat the 4+3 readings. The main upper limit: 3 executor lessons, 18 flow readouts, 1 save and 1 fresh-load; the cold readings are performed by the existing machine. A separate sensitivity control: 3 more lessons and 4 readings with permuted topic labels. In total 6 lessons/22 flow readouts, without neural training. The old source-only checkpoint has a separate compatibility refusal, without training. The recipe checks exactly the known pairs; if a global guarantee for an unknown topic is assigned, add a multi-word panel recorded in advance and its budget **before** execution, instead of extending the single-word result automatically.

The mathematical limit: with the address `key=source`, two lessons with one source and different topics cannot have two values in `Dictionary<string,string>` at the same time; the last one overwrites the first. With `key=(topic,source)` the conflict disappears, but no conclusion about an unknown topic follows from this. 2/4 → 4/4 gives +50 p.p. and +100% relative correctness; the absence of a comparable non-CPU resource regression was not checked. Admission is possible under the explicit exception for the correctness of answers, with the named limits.

## 4. P52: the labelling diagnostic is useful, a translation gain is not measured

The topic is RU→EN translation, distinguishing past and present tense. In each arm two pairs give six native unit lessons through `TranslationMachine.TrainStructuredBatchAsync`; what changes is the source of the rule tags when the lessons are created. The consumer of the answers is real: `GetOrchestratorAsync → RunAsync → TranslationRoutingFlow → TrainedTranslationAdapter`.

The saved actual answers: e1/e3 `Он проверил файл[.]` (He checked the file) → `He checked the file`; e2/e4 `Он проверяет файл[.]` (He checks the file) → `He checks the file`. For A, B, copy-off and B-MUT all 4/4 come out through **`executor-ru_en-exact-source`**. The punctuation variants are normalized to the two known sources. The growth cold 0/4 → trained 4/4 does not distinguish the A/B factor and does not prove a new generalization.

| Axis | A | B | B with permuted verified tags |
|---|---:|---:|---:|
| Correct text / 4 | 4 | 4 | 4 |
| Correct tense of the text / 4 | 4 | 4 | 4 |
| Correct added tag / 2 | 0 | 2 | 0 |
| Full training signature reachable by an ordinary query / 4 | 0 | 0 | Does not make the answer sensitive |

`status.json` records `COMPLETED`, `VALID_FOR_NAMED_UNIT`, **`NO_CONTRAST_ON_ANSWERS_ADDRESS_DIFFERS` and exit_code 9**. A service completion status does not make the hypothesis of a translation improvement successful. The difference 0/2 → 2/2 refers to the correctness of the labelling; its relative percentage with a zero denominator is undefined, the absolute gain is 2 tags.

The exact source: [TranslationStructuredBatchBuilder.BuildGeneralBatch](../../../../../27.TranslationDomain/TranslationStructuredBatchBuilder.cs):94–110 appends `BuildRuleTags(pair.Rejected)` to the signature and to the correct `TokenizerOutput`; `BuildRuleTags`:434–441 reads exactly rejected. In these two concrete pairs the rejected tag points to the opposite tense. Separately, [TranslationSemanticTokenizer.BuildRuleTags](../../../../../27.TranslationDomain/TranslationSemanticTokenizer.cs):169–171 adds `RU:TENSE:PAST` to every verb. Therefore even B on PRESENT has both the base `RU:TENSE:PAST` and the added `RULE:TENSE_PRESENT` at the same time. Correcting only the last field does not eliminate the contradiction of the whole labelling.

**The proposed limit of the transfer:** separate work on the integrity of the annotation in the existing builder and the contract `TranslationTrainReadyPair`: the verified tag of the correct side is separated from the reason for rejection. Do not substitute an arbitrary parse of chosen for the explicitly verified field and do not declare a tag borrowed from the training gold as learned. First assign the semantics of the field and the consistency check with the base tokenizer; this is an admissible diagnostic transfer without a claim of improved translation.

A future bounded training acceptance of the diagnostic transfer: both former pairs, 6 native unit lessons per A/B, passed into `TrainStructuredBatchAsync`; read `SemanticTokenizerUnit.Tokenize` of both training rows after Train (2 per arm), keep the actual signature. Reconcile the 2/2 correct tags of B against the original A; separately forbid a contradictory full signature. The former four actual translation answers must be preserved; they are retention, not gain. For A/B: 12 unit lessons, 4 tokenizer readbacks, 8 AFTER flow calls and 4 common cold flow calls. A separate control with a permutation of the verified tags of B: 6 lessons, 2 tokenizer readbacks, 4 flow calls; the full limit is 18 lessons / 6 tokenizer readbacks / 16 flow calls. No additional fits to obtain sensitivity of the final answer. If full consistency is not reachable because of the present unconditional PAST branch, the diagnostic transfer is not accepted as full, and the original measured gain of tags stays preserved.

A claim about the influence on translation needs a different question assigned in advance: a natural query must really reach the changed addressing, and exact-source and other bypasses must not hide the result. The present panel does not do this; this review does not run such an experiment and does not promise a ready result.

Resources of the historical main A/B: train 213/64 ms, answer 5/2 ms, allocated 581664/502552 bytes; the separate copy-off/mut controls 14/18 ms of training. Peak 50237440 bytes and GC total memory 3173944 bytes are common to the process, total 3631 ms. Across all historical arms, the main budget of 12 lessons/12 flow/4 tokenizer was supplemented by 12 lessons/8 flow/4 tokenizer, 6 base-tokenizer reads and 16 address probes. These sequential numbers, affected by warm-up, do not prove a causal speed-up by the factor. The main conclusion is diagnostics, not performance.

## 5. Link with plans 101–103 and the verified novelty

In `fixes-based-on-experiments/**/*.md` a search for the exact `P50-PRIMARY`, `P51-PRIMARY`, `P52-PRIMARY`, `P5001`, `P5101`, `P5201`, `E50DomainGraphClosure`, `_exactSourceMap` was performed: before this review was created there were no matches. This is a limited check of the absence of an explicit owner of these results, not proof of the absence of any semantic overlap in the whole library.

- [101](../101-persistent-state-bundle-contract-2026-10-30.md) is the existing owner of the completeness of the saved start. Do not create a second general policy. Its prohibition of counting manifest/hash as state applies directly to P50: `Program.cs`:329–359 writes the manifest, the source lessons and the state of a **separate** tokenizer witness. This is not a native export of `_index`, `_examples`, `_tokenizer` of the `KnnLogicalUnit` itself; there is no fresh loader in the class that was looked through. Consequently, `state-after.json` is an observation of training/a recipe, not a proven KNN checkpoint suitable for restore. The training result of P50 within the process stays valid. For a discrete memory, inapplicable neural optimiser/scheduler parts are labelled N/A with a ground; they must not be invented for the sake of seven rows. No new training for the sake of a «complete» old set is assigned.
- [102](../102-late-transfer-repair-plan-2026-10-29.md), R1/R2, and [103](../103-transfer-queue-commit-mapping-2026-10-30.md) already own the identity/answer ownership of KNN. P50 uses `KnnAnswerSnapshot.FromCopy<OrderedRoute>` with a clone of the array (`Program.cs`:275–276); a new repeat of these repairs is not needed. Their existence does not prove an order representation or a native graph consumer. R9 concerns another route through SemanticCompiler; it must not be silently renamed into P50.
- Plan [18, TEST-TCTX](../18-contextual-dictionary-learning-coverage.md) is close in meaning to P51, but owns `ContextualDictionary` of project 12 and the POS context of `book`; it does not directly connect project27. P51 is a different concrete consumer and source of the conflict in `ExecutorUnit` of project 27. Attaching it as an already closed TEST-TCTX is wrong.
- Plan [11](../11-translation-verifier-admission.md) concerns verifier admission and the match of chosen/rejected; it is not an already performed repair of the source of tense tags in P52. Plans 101–103 did not contain P51/P52 acceptance for contextual keys and the consistent annotation.

## 6. What to hand over to the planning parent

1. Keep P50 as a locally useful result. Add the condition of a real consumer and a separate check of order following the recipe of section 2; withdraw the blanket conclusion that the features are not needed. Do not transfer the E50 heuristic to the whole product. Separately apply the existing contract 101 to the restore promise, without retraining the old experiment.
2. Plan P51 as a correction of the correctness of the exact memory of the existing translator. Acceptance must pass through one native path and through a versioned fresh-load; the separate claim about an unknown-topic refusal stays limited to one single-word row until a multi-word control. Do not count a repeat of known tables as generalization.
3. Assign P52 only as a diagnostic of consistent annotation. Keep `NO_CONTRAST_ON_ANSWERS_ADDRESS_DIFFERS` and exit 9. Do not open a new «successful learned translation» transfer from 4/4 → 4/4.

The general rule of numerical admission: for a positive baseline `qA` the relative gain is `(qB−qA)/qA`; separately the absolute difference and post-row gains/losses. For a cost metric `cA>0` the deterioration is `(cB−cA)/cA`. The condition «>5% and without >5% regression, except CPU» requires comparable boundaries of each mandatory measurement; an unknown field is not equal to zero. With a zero baseline the relative share is undefined. Useful correctness of the answer/logic/saving may have a separate explicitly named admission; this does not permit inventing training or generalization.

## 7. Reading of the skills, limitations and honesty of the packet

`skill_load_status`: all files named below were found. Read in full were `C:/Users/usr01/.codex/RTK.md`, the installed `context-mode/SKILL.md`, `docs/skills/prompt-patch-authoring-SKILL.md` and `human-communication-GLOSSARY.md`. Context Mode tools were absent from the available `ALL_TOOLS`; read-only PowerShell, `rg`, Git read commands and RTK for the supported CLIs were used. The tool truncated several early large outputs; a full load of these files is not claimed.

Targeted reading, not full: the canonical `AGENTS.md` and `CLAUDE.md` — the first 140 lines; `architect-behavior-classifier-SKILL.md` — the opening authority/role gates and the visible fragments of the FAIL checks; `planning-session-startup-SKILL.md` — the first 72 lines; `plan-review-SKILL.md` — the first 72 and lines 130–169; `generated-code-review-SKILL.md` — the first 72 and 216–270; `output-readability-gate-SKILL.md`, `human-readable-architecture-audit-SKILL.md`, `task-slice-golden-rule-SKILL.md` — the opening sections, for human-readable additionally 239–273. The local live instructions were also received in the user's task. The prompt skill named `prompt-patch-engineer` was resolved, at the parent's instruction, to the actual `prompt-patch-authoring-SKILL.md`.

The look at plans 102/103 was targeted, at their R1/R2/R9, queue rows and named links; this is not a repeat of their full audit. Parts of the experimental Programs were read, not every line of all three runners. Not checked were: all alternative graph consumers, all translation directions, corpus generalization, hidden-state serialization, independent runtime reproductions, the whole catalogue and the whole library. Some searches by assumed file names returned absence (`23.AgentOrchestration`, `TranslationCheckpoints.cs`); then the actually found project21 files and `TranslationCheckpointContracts.cs` were used. The absence of a wrongly guessed path was not used as a product conclusion.

```text
claim_scope: three bounded analyses P50/P51/P52 and a future recipe; not a general audit
evidence_scope: saved JSON/reports + the named current sources + local Git identity
count_claimed: 1 research packet; 3 experimental grounds; 0 new runs
independent_evidence_count: 3 separate historical directories; these are not 3 new execution checks
subagent_id_or_NONE: /root/late_positive_evidence_review
downgrade_needed: yes — the P50 general thesis about order, the P51 generalization/general refusal and the P52 translation gain are not confirmed
is_the_assigned_deliverable_produced_in_a_live_path_this_turn: yes — only this assigned review
```

The result is a prepared and written analysis for integration by the parent. It does not mean implementation of the proposed transfers, Git publication or the closure of the whole study.
