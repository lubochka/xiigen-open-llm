# P50-PRIMARY-01, attempt 0002: the training really decides the order of the steps, but the arm of comparison turned out to be a constant answer

The domain: orchestration, the order of the steps of work with code ("look" and "make an edit").
The executor: Opus 5 (the exact name of the mode is not disclosed by the platform), the default model of the session, without a reassignment.
The checker: an independent check was not performed: there was no other executor for this experiment.
execution_status: COMPLETED (the expression: `guard_problems.Count(0) == 0`).
learning_validity: VALID_FOR_NAMED_UNIT (the expression: `train_calls(1)>0 && lessons(8)>0 && после(4/4) > до(2/4) && после > предел постоянного ответа(2/4)`, that is, after (4/4) > before (2/4) && after > the limit of a constant answer (2/4)); the unit is the product memory of nearest neighbours `AgentInfrastructure.Logical.KnnLogicalUnit<string, OrderedRoute>`; the raw data before/after are `before.json`, `after.json`, `arms.json`.
hypothesis_status: SUPPORTED_FOR_NAMED_METRIC (the expression: `предел превзойдён(True) && рост относительно «до»(True) && развёртка растёт(последняя 4 > первая 2)`, that is, the limit is surpassed (True) && growth relative to "before" (True) && the sweep grows (the last 4 > the first 2)).
The sources: the card `docs/plans/replanning-possible-diffs/experimets/cards/P50-graph-dependencies.md`; the host `../../attempt-0002/`; the raw files next to this report; the published first attempt `../attempt-0001/` is not changed by a single byte.

## What was changed

One factor: from where the builder of the graph of dependences takes the direction of an edge.
Arm A (the original arithmetic of the heuristic of a match of names from the experiments E49/E50, transferred line by line): the Jaccard measure with the threshold 0.35, the direction of an edge from the order of registration of the nodes.
Arm B (the same building of the graph): the direction of an edge is read from the actual answer of the trained memory: the neighbouring steps of the answer become a directed edge.

The training chain is real in full: eight lessons of the set U-OR pass through the product training method `KnnLogicalUnit.Train` (the file `21.AgentInfrastructure/Logical/KnnLogicalUnit.cs`), which trains a vocabulary of frequent pieces of words (BPE, Byte Pair Encoding, a byte-by-byte merging of pairs) and builds an index of nearest neighbours (HNSW, Hierarchical Navigable Small World); the changed state is read by the ordinary consumer, the builder of the graph. The reference is not substituted into the answer: the consumer sees only the answer of the memory.

## What it was checked on

The panel is 12 rows: 8 training ones and 4 examination ones; the examination ones were not presented to the memory at the training. Separately there are 4 rows with renamed actions (`verify`, `apply`, `audit`, `rewrite`): there are no such words in the lessons.

**The budget: three numbers next to each other.**

| Quantity | Assigned by the card (one pass) | Honest minimum of the card for the two passes of the first attempt | Fact of the first attempt (measured by its receipts) | Fact of this pass, the main part |
|---|---:|---:|---:|---:|
| lessons | 8 | 16 | **16** | 8 |
| observations of the memory | 16 | — | **32** | 16 |
| graphs | 8 | 16 | **16** | 8 |
| accesses to the nodes | 16 | 32 | **32** | 16 |

The discrepancies: the actual main part of the first attempt is **exactly twice** greater than what is assigned to one pass and **exactly matches** the honest minimum of the card (16/16/32). Beyond this the first attempt spent, and this was not shown in its total price: **5** trainings of the memory in the probes (1 in the first pass, 4 in the second), **36** lessons in the probes, **36** requests in the probes, **2** trainings of the separate vocabulary-witness. It is checked by the code and not by the caption: all four probes of the second pass really call a training (`Program.cs:532,545,558,571` -> `RunProbe` -> `Program.cs:962`), therefore the caption of probe 4 "the same trained memory" is inexact: it trains a fifth memory anew.

The expense of this pass **beyond** the budget, declared separately: 7 trainings, 46 lessons, 32 requests to the memory, 40 graphs, 80 accesses to the nodes, 1 refused attempt to train an empty memory, 1 training of the vocabulary-witness. The superfluous operations are listed line by line in `metrics.json`, the section `budget.this_pass_extra_declared.items`. One inexactness of my own human description: in the line about the sweep the graphs and the requests are stated, but its 40 accesses to the nodes are not stated; they are taken into account in the numerical total (80).

## What came out

| Indicator, unit and scope | A before | A after | B before | B after | Change and meaning |
|---|---:|---:|---:|---:|---|
| right orders of the steps, examination (4 rows), through the real consumer | 2 | 2 | 2 | **4** | B: +2. A did not change, because it does not depend on the training at all |
| missed edges, examination | 2 | 2 | 2 | **0** | B closed both misses |
| superfluous edges, examination | 2 | 2 | 2 | **0** | B did not add a single superfluous one |
| cycles | 0 | 0 | 0 | 0 | no changes |
| right labels of the route by the memory itself, training control ones (8) | not measured | not measured | there is no memory | **8** | the memory reproduces its lessons |
| right labels of the route by the memory itself, examination (4) | not measured | not measured | there is no memory | **4** | |
| size of the vocabulary of pieces of words | not measured | not measured | 0 | **309** | the state grew from zero |
| records in the index of neighbours | not measured | not measured | 0 | **8** | |

The cost of the real transition of the training: A = 0 (arm A is not trained even once), B = one training on 8 lessons, B−A = one training.
The time of the training by the inventory of the memory 36.0757 ms; by the wall clock around the call 38.1028 ms; allocated at the training 267 648 bytes; the whole training process 471.6272 ms. The processor time of the process and the peak of the working set are not measured. The layers of a neural model are not applicable: the memory of the unit is trained and not the weights of a network. The levels Unit/Flow: one, `ILogicalUnit`.

The actual answers and the reference on the short panel (all 4 examination rows, arm B):

| row | input | answer of the memory | order of the consumer | reference | right |
|---|---|---|---|---|---|
| e1 | review code before implementing change | review-first | review -> implement | review -> implement | yes |
| e2 | inspect code before implementing change | review-first | review -> implement | review -> implement | yes |
| e3 | implement change before reviewing code | build-first | implement -> review | implement -> review | yes |
| e4 | implement change before inspecting code | build-first | implement -> review | implement -> review | yes |

Arm A gave out one and the same order review -> implement in all four rows.

### The limit of a constant answer and the reachable maximum, by my own enumeration

**All** the constant answers are tried over the rows of the panel, and not a formula taken:

| panel | "always review-first" | "always build-first" | "there is no answer, empty edges" | limit |
|---|---:|---:|---:|---:|
| examination (4) | 2 | 2 | 2 | **2 of 4** |
| training (8) | 4 | 4 | 4 | 4 of 8 |
| full (12) | 6 | 6 | 6 | **6 of 12** |

The reachable maximum by the inputs: **4 of 4** on the examination. There are zero contradictory inputs (the same input with different references): all 66 pairs of rows of the panel are tried.

**The main observation of the slice.** Arm A gave 2 of 4: this is **exactly** the limit of a constant answer. And this is not a coincidence: the Jaccard measure of the request with the node "look" and with the node "make an edit" turned out to be **equal in each of the rows** (0.181818 in all 12 rows by the receipt of the first attempt), therefore the direction of an edge is always decided by the order of registration and not by the meaning of the request. Arm A is a degenerate constant answer and not a weak heuristic. So the measured advantage of B is "a trained memory against a constant answer", and this is a narrower assertion than "a typed dependence is better than a dictionary match".

The state "before the training" also equals the limit and not zero: there is no memory, there is no answer, there are no edges, and the stable topological order on empty edges gives out review -> implement all the same, that is, 2 of 4. To declare "before" a zero would be untrue.

### The restorable state of the unit is given and not marked as absent

Error number three is closed in essence. The **actual** objects of the trained memory are taken and not similar ones: its own vocabulary of pieces of words, its own index of neighbours and its own records of answers are read from the closed fields by reflection (the fields `_tokenizer`, `_index`, `_examples`; the unit has no public output) and saved as bytes in `state-bundle/`.

By what it is proved that the state is read **without a training**:

| Check | Result |
|---|---|
| number of the training process / number of the restoring process | 1836 / **5140**: these are different processes |
| calls of the training in the restoring process | **0** |
| right answers after the load (12 rows of the panel + 4 renamed ones) | **16 of 16** |
| confidence of the loaded memory against the process that trained | matched in **12 of 12** rows of the panel to the last digit |
| the texts of the lessons are accessible to the reader | **no**: they are not in the bundle on purpose, the reader answers by the state |
| an independent oracle: the nearest neighbour by a simple scalar product, **without** a call of the index of neighbours | an agreement of **16 of 16** both by the neighbour and by the confidence |
| the vectors restored by the published formula against the **actual** vectors of the index | the greatest discrepancy is **0** over 512 components |
| the fingerprint of the vocabulary: the actual one inside the memory = the separate witness = the one published by the first attempt `5ff0a1bb…` | **all three matched** |

The last row also closes an old gap: the first attempt could not prove that its separate witness of the vocabulary is the same vocabulary as inside the memory. Now this is measured: it matches.

What this does **not** give: the product unit has no path of its own for an export and a load. The bytes are taken by reflection from its closed fields, and they are read by my experimental reader and not by `ExecuteAsync` of a restored unit. That is, the state is restorable, and **there is no product path of an import**: this is the exact technical gap that is worth closing by a transfer.

### A discriminator by the sign: the training or the building of the graph

The parameter is how many lessons of the second class (build-first) there are in the training. The builder of the graph knows nothing about the composition of the lessons: if it gave the advantage, the accuracy over this parameter would be **flat**.

| lessons of the second class | lessons in all | memory, examination | through the consumer, examination |
|---:|---:|---:|---:|
| 0 | 4 | 2 of 4 | **2 of 4** (= the limit of a constant answer) |
| 1 | 5 | 4 of 4 | **4 of 4** |
| 2 | 6 | 4 of 4 | 4 of 4 |
| 3 | 7 | 4 of 4 | 4 of 4 |
| 4 | 8 | 4 of 4 | 4 of 4 |

The direction is unambiguous: it **grows**, it is not flat. The advantage of arm B is given by **the training** and not by the building of the graph. An honest reservation: this is a step and not a smooth growth: one lesson of the second class is already enough to go from the limit to the maximum.

The second discriminator is a permutation of the order of registration of the nodes (the answers of the memory are reused, there are no new requests):

| order of registration | arm A | arm B |
|---|---:|---:|
| review, implement | 2 of 4 | 4 of 4 |
| implement, review | 2 of 4 | **4 of 4** |

Arm B is indifferent to the order of registration: it reads the meaning of the answer. Arm A remains at 2 of 4 with any order, because both constant answers give the limit.

### An exact return or a generalisation

Literal matches of an examination input with a training one: **0 of 4**. The nearest lessons and the overlap:

| row | nearest lesson | common words | common positional features | route used |
|---|---|---:|---:|---|
| e1 | u1 | 3 | 3 | review-first |
| e2 | u2 | 3 | 3 | review-first |
| e3 | u5 | 3 | 3 | build-first |
| e4 | u5 | 3 | 3 | build-first |

This is **a generalisation at the level of the input** and not an exact return: not one examination input occurred in the lessons. But a reservation is obligatory: there are only two references, therefore a match of a label with a training label is inevitable and by itself proves nothing; and the mechanism is the nearest neighbour at k=1 over eight memorised rows, that is, the generalisation is narrow, lexically near.

### The level of the hierarchy

Arm B is `AgentInfrastructure.Logical.KnnLogicalUnit<string, OrderedRoute>`, it actually implements the interface `ILogicalUnit` (checked by the type during the execution, the list of interfaces is recorded in `metrics.json`). This is **one** of the five permitted levels.
Arm A is **none** of the five: a heuristic of a match of names is not a level of the hierarchy, just as a scorer, a selector and a dictionary are not. The advantage of the second arm is given by the training (proved by the sweep above), and the building of the graph in both arms is the same and adds nothing distinguishing: on two nodes it simply retells the label of the route.

### The declared sensitivity of the first attempt: what it measures and whether it survives

The first attempt declared `sensitivity_demonstrated = True` and a mutation of the label 0 of 4. It is repeated here:

| Probe | What is broken | Result | What this proves |
|---|---|---:|---|
| a permutation of the labels of the lessons | the routes of the lessons are turned over, the texts are the same | **0 of 4** | the answer follows the **learned label**: it did not simply fall to the limit but turned over exactly to the contrary, the strongest possible refutation |
| the positional feature of the order of words is taken off | the features "which word in which place" are removed from the lessons and the requests | **4 of 4**: it did not fall | the distinguishing signal lives in the layer of pieces of words **and not** in the positional layer |
| renamed actions on the same memory | `verify`, `apply`, `audit`, `rewrite`: these words are not in the lessons | **4 of 4** | the answer does not rest on the concrete names of the actions |

The assertion about the sensitivity **survives, but in a narrow form**: what is measured is the dependence of the answer on the learned label of a lesson in the chain "answer of the memory -> edges -> topological order -> comparison with the reference", and this dependence is proved. A mutation of the label by itself does **not** prove an independence of the order and the names: it changes only the labels. Therefore both missing axes are closed here separately: by a permutation of the order of registration (B = 4 of 4 with any order) and by renamed actions (4 of 4). After these two probes the assertion "the answer depends on what was learned and not on the order or the names" is confirmed; by a mutation of the label alone it was not confirmed.

Separately: the claim of the sensitivity appeared **only in the second** physical pass of the first attempt. In the first pass there was one probe, the taking off of the positional feature, and it did not bring the metric down (`exam_drop_vs_arm_b = 0`), there is no field `sensitivity_demonstrated` in the status of the first pass. That is, the battery of probes was widened after the failure of the first probe, and both passes are paid for.

### The supports of the card: by the line number and by the commit, separately

**By the commit.** All three named commits exist: `cbf3b1d834c` (30.10.2026), `790228c2561` (31.10.2026), `6e58d068db4` (27.10.2026). The report of the first attempt at the path `experiments-v2/RP01-MICRO/P5001/results/attempt-0001/report.md` on the commit `cbf3b1d834c` is really there, 132 lines, as many as today. A reservation: the own caption of this commit is devoted to quite another topic (a note of the rule about a training address), that is, the commit is a hint about the place and not about the content.

**By the fingerprint of the sources there is a discrepancy.** Of the four fingerprints pinned by the first attempt **2 matched, 2 diverged**:

| file | fingerprint of the first attempt | fingerprint today | total |
|---|---|---|---|
| `21.AgentInfrastructure/Logical/KnnLogicalUnit.cs` | `63378d99…` | `155be7fb…` | **diverged** |
| `21.AgentInfrastructure/Logical/IKnnAnswerSnapshot.cs` | `0e6c43a6…` | `a36324e2…` | **diverged** |
| `35.ExperimentsV2/Experiments/E49OrchestratorExpander.cs` | `e18f1b81…` | `e18f1b81…` | matched |
| `35.ExperimentsV2/Experiments/E50DomainGraphClosure.cs` | `01f2c423…` | `01f2c423…` | matched |

Both files of the trainable unit diverged: the change came with the commit about the reading of features of a request. I checked whether the measured mechanism is touched: only the parsing of the carrier `predicate_ids` changed; the formula of the features, the formula of the confidence, the reduction of a string, the encoding and the search for a neighbour did not change. The confirmation is not in words but byte for byte: the fingerprint of the trained vocabulary of pieces of words was reproduced exactly, `5ff0a1bb…`, as in the first attempt. So there is a discrepancy of the fingerprints, but it did not influence the measured quantity.

**By the line number it is unreliable.** 4 line supports of the section "Direct sources" are checked: **1** matched in essence, two got into the header of the file, one got into the wrong content.

| support | claimed | actually on this line | total |
|---|---|---|---|
| `27-INDEX-CROSSWALK-…:1` | a distinction of the algorithms and transfers E49/E50 | the header of the file "an independent comparison E48/E49/E50…" | a hint about the file and not about the line |
| `27-NEW-E50-PREMATURE-…:1` | a missing goal at a premature closing of the graph | the header of the file | a hint about the file and not about the line |
| `27-NEW-E50-PREMATURE-…:12` | an early low gain against a stable window | a reference to `E50DomainGraphClosure.cs`, lines 32–66 | **NOT the right content** |
| `27-NEW-E50-PREMATURE-…:23` | the average against the last is not an effect of the intervention | "N27-B2 — false treatment effect from average vs last" | **matched** |

The conclusion about the supports matches the warning of the customer: a support is a hint about a file, it is more reliable to look for the place by a search over the text.

## The gains and the deteriorations

The gain: on the examination panel the order of the steps became right in 4 cases of 4 against 2 of 4 both "before the training", and for arm A, and for the limit of a constant answer, that is, +2 rows and exactly +0.5 in the share. The missed and the superfluous edges fell from 2 and 2 to 0 and 0. The state of the unit became restorable in a separate process without a training: this is a gain on the axis "the fitness of what was learned for a repeated use", which the first attempt did not have.

The deteriorations and the price next to it: the training costs 267 648 bytes of allocations and about 36 ms; arm A costs nothing. The positional feature, conceived as a carrier of "a typed dependence", turned out to be **inert**: its taking off worsens nothing, that is, a part of the design of the comparison was not confirmed. The comparison with arm A is weaker than it looked: it is a comparison with a constant answer. I cannot compare the time by the wall clock and the peak of the working set between the arms: arm A has no training transition, therefore there is no comparable work for a comparison of the resources; I do not establish a causality of the difference in time.

## The limit of the conclusion and the candidate of a change

Proved: on this panel of 12 rows and in this domain a trained memory of nearest neighbours (`ILogicalUnit`) gives the consumer, the builder of the graph, the right order of the steps in 4 cases of 4, which is above both the state before the training and the limit of a constant answer (both 2 of 4), and this advantage depends exactly on the composition of the lessons (the sweep 2 -> 4) and not on the building of the graph and not on the order of registration of the nodes. The state of the unit is restorable in a new process at zero trainings, and the restoration is confirmed by an independent oracle.

**What the slice does not close, directly.**
1. An independent check by another executor was not performed; everything here is a self-check.
2. The panel is tiny: 4 examination rows, 2 classes, 2 nodes. A difference of 2 rows is 2 rows and not a proved ability.
3. A graph of two nodes is trivial: there is neither a cycle, nor a diamond, nor an unreachable goal in it, therefore the slice says almost nothing about the building of a graph of dependences as such. The subcases P50.2–P50.5 and the control cases of the profile D08 (a cancellation before the completion, a diamond-shaped dependence, an empty output, two equal variants) were not checked.
4. The design "a typed dependence instead of a dictionary match" is confirmed only partly: the positional feature is inert, it is the layer of pieces of words that distinguishes.
5. The comparison with arm A is a comparison with a degenerate constant answer; a strong dictionary heuristic on this panel also runs into the limit, but this is a property of **the data** and not a proved property of heuristics in general.
6. The mechanism is the nearest neighbour at k=1 over 8 rows; the generalisation is narrow and lexically near. A transfer to real tasks of orchestration is not measured by this.
7. The unit has no product path of an export and a load: I got the state out by reflection and read it with my own reader. A full transfer, an inventory, a locator and a continuation of the training from a checkpoint were not checked.
8. The discrepancy of two fingerprints of the sources is recorded; I checked that only the parsing of the carrier of features changed, but I did not make a full comparison of the behaviour of the old and the new version of the unit.
9. The resources of the arms are not comparable, the causality of the difference in time is not established. The processor time and the peak of the working set are not measured.
10. The first attempt was not measured again: its numbers are taken from its own saved receipts.

**The exact candidate of the change for a decision of Luba.** The source method is `AgentInfrastructure.Logical.KnnLogicalUnit<TInput,TOutput>` (the file `21.AgentInfrastructure/Logical/KnnLogicalUnit.cs`): it has `Train`, `Manifest` and `ExecuteAsync`, but there is neither an export nor a load of the state, although both its component parts can do this (`BpeTokenizer.Save/Load`, `HnswIndex.Save/Load`). The proposed edit is to add to the unit a pair `ExportState`/`ImportState` through an inventory that writes and reads three parts: the vocabulary of pieces of words, the index of neighbours and the records of answers. This slice proves that such three parts are enough: a new process answers right by them in 16 rows of 16 at zero trainings, with a match of the confidence to the last digit. The main code is not changed automatically; I did not make the transfer. I did not add a record into the register of transfers: a live instruction directly forbade editing it.

No new starts were made for the sake of composing the report.
