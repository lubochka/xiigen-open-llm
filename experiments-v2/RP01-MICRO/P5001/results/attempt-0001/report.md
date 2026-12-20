# P50-PRIMARY-01: a builder of a graph that reads the actual answer of a trained memory arranged the steps of the work more exactly than a match of names

The domain: orchestration of work with code, the order of the two steps "look at the code" and "make an edit". The executor: the model of the current session (Claude Opus 5, the exact mode is not disclosed by the platform).
Checker: the check was not performed (an independent checker was not assigned by this work order).
execution_status: COMPLETED.
learning_validity: VALID_FOR_NAMED_UNIT; the unit is the product memory of nearest neighbours `AgentInfrastructure.Logical.KnnLogicalUnit<string, OrderedRoute>`; the raw evidence before/after is `state-before.json` (the fingerprint `216d2db2464ee7cebe45aefa82a910c7a01b5d685a99daf569ea1f12f273958f`) and `state-after.json` (the fingerprint `ad687b3b37714e91333168025c5a18792f76581c7a7f2a1ab34f371e1548cdbc`).
hypothesis_status: SUPPORTED_FOR_NAMED_METRIC.
The sources: the card `docs/plans/replanning-possible-diffs/experimets/cards/P50-graph-dependencies.md`, the contract of execution 34, the sets of rows 35 (the set U-OR); the raw files `before.json`, `state-before.json`, `state-after.json`, `after.json`, `arms.json`, `metrics.json`; the journals of the run are `experiments-v2/_runners/P50-GRAPH-DEPENDENCIES-attempt-0001/`.

## What was changed

Exactly one thing was changed: from where the builder of the graph takes the directed edges between the steps of the work.

- **Arm A is a match of names.** A transfer of the historical heuristic from `35.ExperimentsV2/Experiments/E49OrchestratorExpander.cs` and `35.ExperimentsV2/Experiments/E50DomainGraphClosure.cs`: the Jaccard measure between the dictionary profiles with the threshold 0.35, and the direction of an edge is taken by the pair `(i, j)` at `i < j`, that is, from the order of registration of the nodes (the method `E50DomainGraphClosure.BuildEdges`). The arithmetic is transferred without a change; the copy lives only inside the host of the experiment, the product code is not touched.
- **Arm B is the actual answer of the trained memory.** The same builder of the graph, but the edges are read from the typed answer of the memory: the neighbouring steps of the answer become a directed edge (`review -> implement` or `implement -> review`). The names of the steps are linked with the registered nodes of the graph.

A lesson is written into the memory by the product method `KnnLogicalUnit.Train` (the file `21.AgentInfrastructure/Logical/KnnLogicalUnit.cs`): it trains a vocabulary of frequent pieces of words (BPE, Byte Pair Encoding, a byte-by-byte merging of pairs) on the text of the lessons and builds an index of nearest neighbours (HNSW, Hierarchical Navigable Small World). This state is read by the ordinary consumer, `KnnLogicalUnit.ExecuteAsync`, that is, the regular path of giving out an answer. The builder of the graph itself learns nothing.

## What it was checked on

The set U-OR from the common file of the sets 35: eight training rows (u1–u8) and four examination ones (e1–e4). The examination rows were not presented to the memory at the training by a single byte.

The feature that the memory sees apart from the text is positional predicates of the kind `W0_review`, `W1_code`: "which word stands in which place". The map is the same in both arms, it does not read the reference, and there is no rule "if a word about a review goes first, then first a review" in it: the memory is obliged to derive the link between the position of the words and the route from the eight lessons itself.

The initial state: there is no trained instance. The product training method refuses to create an empty memory (`TRAINING_EXAMPLES_REQUIRED`), it is forbidden to get round the closed constructor, therefore the cold stage is recorded as 4 observations `NO_TRAINED_UNIT`.

| Budget | Plan | Fact |
|---|---:|---:|
| lessons | 8 | 8 |
| observations of the memory in all | 16 | 16 |
| of them cold | 4 | 4 |
| of them the control of the preservation | 8 | 8 |
| of them the examination | 4 | 4 |
| graphs in all | 8 | 8 |
| calls of the nodes | 16 | 16 |

Performed beyond the budget and counted separately: 4 trainings of separate check memories and 24 requests to them; this is the check of the sensitivity directly demanded by the work order. There are no superfluous graphs and no superfluous calls of nodes (0 and 0).

### Two attempts of this run: honestly, what happened

The first pass ended with exit code 0 and gave the same main numbers (the experiment is deterministic, there are no random initial values in it). But its only check of the sensitivity, a removal of the feature of the order of words, did not bring the metric down, that is, the obligatory check "the measurement is not self-fulfilling" remained unclosed. This is a shortcoming of the setting of the check and not a failure of the code and not a loss of data.

What is corrected: instead of one probe four independent ones are made (the feature of the order removed, a permutation of the labels of the lessons, a training on one class, an input with renamed actions). The run is repeated into the same folder of results. The raw files of the first pass are saved in full and not erased: `results/attempt-0001/run-01-first-pass/`, the journals are `experiments-v2/_runners/P50-GRAPH-DEPENDENCIES-attempt-0001/run-01-first-pass/`.

## What came out

| Indicator, unit and scope | A before | A after | B before | B after | Change and meaning |
|---|---:|---:|---:|---:|---|
| Right orders on the examination, of 4 | not measured | 2 | there is no trained instance | 4 | +2: the actual answer of the memory gives a direction, a match of names does not |
| Ceiling of a constant answer on the examination, of 4 | 2 | 2 | 2 | 2 | arm A stands exactly on the ceiling, arm B exceeds it by 2 |
| Missed edges on the examination, pieces | not measured | 2 | not measured | 0 | -2 |
| Superfluous edges on the examination, pieces | not measured | 2 | not measured | 0 | -2 |
| Cycles in the graph, pieces | not measured | 0 | not measured | 0 | 0 |
| Label of the route by the memory: the control of the preservation, of 8 | n/a | n/a | there is no trained instance | 8 | the memory remembers its lessons |
| Label of the route by the memory: the examination, of 4 | n/a | n/a | there is no trained instance | 4 | a transfer to unseen rows |
| Updates of the memory assigned | 0 (arm A does not train the memory) | 0 | 8 | 8 | a common trained instance |
| Updates of the memory performed | 0 | 0 | 0 | 8 | the training really took place |

The cost of the real transition of the training: A = 0 updates (the arm does not train the memory), B = 8 updates, B−A = 8.
The time: the training of the memory 70.979 ms by its own counter, 284.315 ms by the clock of the host of the experiment; the whole run 2302 ms.
The allocations at the training by the inventory of the model: 265168 bytes. The peak of the process and the held heap were not measured.
The layers of a neural model: not applicable, the trainable unit is a discrete one (a memory of nearest neighbours), it has no neural layers. The levels Unit/Flow: one level `ILogicalUnit` is involved, the depth of the execution is 1, the same before and after.

Each actual answer and the reference on the examination panel:

| Task | Text | Reference order | Arm A: journal | Arm B: answer of the memory | Arm B: journal |
|---|---|---|---|---|---|
| e1 | review code before implementing change | review -> implement | review -> implement | review-first | review -> implement |
| e2 | inspect code before implementing change | review -> implement | review -> implement | review-first | review -> implement |
| e3 | implement change before reviewing code | implement -> review | review -> implement | build-first | implement -> review |
| e4 | implement change before inspecting code | implement -> review | review -> implement | build-first | implement -> review |

The whole journal of arm A: `review, implement, review, implement, review, implement, review, implement`.
The whole journal of arm B: `review, implement, review, implement, implement, review, implement, review`.

### The obligatory honest checks

**1. The ceiling of a constant answer.** The silliest strategy "always answer one and the same" gives 2 of 4 on the examination (the best constant label is `review-first`) and 6 of 12 on the whole panel. Arm A scored 2 of 4, exactly the ceiling, that is, there is no skill in it. Arm B scored 4 of 4, above the ceiling by 2.

**2. The training really happened.** 8 updates of the memory are assigned, 8 are actually performed (the inventory of the trained model: `training_example_count = 8`, the width of the vector 64, neighbours 1). The state changed: the fingerprint of the saved state before the training is `216d2db2464ee7cebe45aefa82a910c7a01b5d685a99daf569ea1f12f273958f`, after it `ad687b3b37714e91333168025c5a18792f76581c7a7f2a1ab34f371e1548cdbc`. A separate witness is the vocabulary of frequent pieces of words trained on the same text by the same product method: the size of the vocabulary grew from 0 to 309, the fingerprint of the state changed from `bde2ccb48d63d208dfd5ca0d9335c242c779fdd2d9f66f8131c9e959a99e4196` to `5ff0a1bbd48c7865d612a941061bda71385008fdff63e084a712896c9b2197b7`. This is exactly a training of a discrete memory and of a vocabulary; there are no neural updates of weights here and there must not be any.

**3. The sensitivity.** It was checked whether the measurement is self-fulfilling. For each probe exactly one detail was broken, and the same chain of arm B was measured: the answer of the memory, the directed edges, the topological order, the comparison with the reference. The basic level for the comparison: arm B gives 4 of 4 on the examination (a share of 1.00).

| Probe | What is broken | Right | Share | Metric fell |
|---|---|---:|---:|---|
| S1_no_positional_predicates | the feature of the order of words (the positional predicates) is removed from the lessons and the requests; only the text remained | 12 of 12 | 1.00 | no |
| S2_permuted_labels | the same eight texts of the lessons, but the routes are turned over (review-first <-> build-first) | 0 of 4 | 0.00 | yes |
| S3_single_class_train | a training only on four lessons of one class (u1-u4, all review-first) | 2 of 4 | 0.50 | yes |
| S4_renamed_actions_probe | the same trained memory, but an input with renamed actions (verify, apply, audit, rewrite): there were no such words in the lessons | 4 of 4 | 1.00 | no |

The sensitivity is proved: at least one probe brings the metric down below the level of arm B.
The first concrete counterexample: S2_permuted_labels, the task e1 "review code before implementing change": the reference order is review -> implement, obtained is implement -> review.
Separately: the probe `S1_no_positional_predicates` did not bring the metric down (12 of 12). This is an independent fact, recorded as it is: the condition changed in it did not influence the result: the order of the words is brought to the memory by the vocabulary of frequent pieces of words itself.
Separately: the probe `S4_renamed_actions_probe` did not bring the metric down (4 of 4). This is an independent fact, recorded as it is: the condition changed in it did not influence the result: the memory arranged the steps correctly on verbs too that were not in the lessons.

**4. All the weights are finite.** 768 components of the vectors of features are checked (a restoration by the formula of the closed method `KnnLogicalUnit.Vectorize` with the same trained vocabulary of pieces of words: the inner array of the index of neighbours is not publicly accessible, and this is a limitation of the check and not a way round it). Non-finite components: 0. Non-finite values of the confidence among the actual answers: 0. The real-valued fields of the inventory of the model are finite: yes.

### Additional observations (beyond the budget, without an execution of graphs)

So that arm A does not look weakened on purpose, the strongest dictionary variant is counted too: the node goes first whose dictionary profile intersects with the request more strongly, at an equality the order of registration. It gives 2 of 4 on the examination and 4 of 8 on the training rows: the same ceiling. The reason is seen in the raw numbers `metrics.json`: the set U-OR is symmetrical in its vocabulary, in each row there is exactly one word about a review and one about an edit, therefore the Jaccard measure of both nodes matches to the last digit, and any comparison of a bag of words is blind to the order.

The same A with the reverse order of registration of the nodes gives 2 of 4. That is, the count of arm A is set by the order of registration and not by an analysis of the task.

## The gains and the deteriorations

**The gain.** The accuracy of the order of the steps on the examination: 2 → 4 of 4. Missed edges: 2 → 0. Superfluous edges: 2 → 0. There are no cycles in either (0 and 0).

**The price.** Arm B requires a trained memory: 8 lessons, 70.979 ms of training and 265168 bytes of allocations by the inventory of the model. Arm A requires nothing. Each answer of arm B is a search for the nearest neighbour in the index and not a comparison of two sets of words; the difference in the time of one answer was not measured and is not recorded as a gain.

**No deteriorations are discovered on any measured axis.** This does not mean that there are none: only the quantities listed above were measured.

## The limit of the conclusion and the candidate of a change

**What the measurement proves.** On the set U-OR, on two nodes and four unseen rows, a builder of a graph that reads the actual answer of a trained memory arranged the steps correctly more often than the heuristic of a match of names and more often than the ceiling of a constant answer. With this the memory was trained in earnest: the state changed, the lessons are recorded, the examination rows were not shown to it.

**What the measurement does NOT prove.**

- The graph here is only of two nodes and one edge. Neither a diamond (a common dependence), nor a cycle, nor an unreachable goal was checked: the detection of a cycle is implemented and returned zero, but there is no positive control for a cycle in this experiment.
- Four examination rows are a very small panel. A difference of one or two tasks cannot be distinguished from chance here, and no repeated runs with other splits were made.
- One subject matter (the order of two steps of work with code) and one set were checked. A transfer to graphs of facts, to a renaming of nodes and to superfluous irrelevant nodes (the subcases P50.2 and P50.3) was not checked.
- The experimental map of features (the positional predicates) turned out to be NOT needed: the probe `S1_no_positional_predicates` without it gave 12 of 12. That is, the order of the words is brought to the memory by the vocabulary of frequent pieces of words itself, because its merges depend on the neighbourhood. But the experiment did not check whether this property is stable on long and heterogeneous texts: there the merges may match for different orders.
- The time of one answer, the peak of the process and the held heap were not measured; a speed-up or a slowdown must not be claimed.

**The exact source method and the proposed transfer (the decision belongs to Luba, the main code does not change by itself).**

- The source method: `E50DomainGraphClosure.BuildEdges` in `35.ExperimentsV2/Experiments/E50DomainGraphClosure.cs`: it adds an edge by the pair `(i, j)` at `i < j`, that is, the direction of the dependence is taken from the order of registration of the domains, and there is no meaning in it. `E49OrchestratorExpander.Run` has the same trouble: the Jaccard measure decides only "there is a link or not", the direction is not computed at all.
- The proposed change: the builder of the graph of dependences gets the directed edges from a trained unit (`ILogicalUnit`, here `KnnLogicalUnit`), and the Jaccard measure remains only a selection of candidates. The check that must accompany the transfer: the directed edges are compared with the reference separately by the missed and the superfluous ones, and the result is obliged to exceed the ceiling of a constant answer.
- Good news for the transfer: a new feature of the order need not be invented. The same accuracy is obtained on the pure product path "text -> vocabulary of frequent pieces of words -> index of neighbours", without the experimental map of features.

No new runs were performed for the sake of composing this report; all the numbers are taken from the raw files of this attempt.

The text of two lines about the probes S1 and S4 is made more precise (the wording "a broken detail" did not suit the probe of a renaming); the data and the experiment did not change.
