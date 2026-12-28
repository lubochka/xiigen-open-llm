# The experiment of queue row 127: does the trained memory keep the order of the same words

The requirement of the card is "the opposite order of the same words" (row 127 of the queue of the single index of experiments, the card `KNN-ORDER-PERMUTATION-01`). The check profile is the sequence of actions inside a task (the card designation D08). The topic of the training is orchestration, that is, the choice of the order of the steps of the work. Date: 3 November 2026. The node of the experiment: `experiments-v2/RP01-MICRO/P12701`.

## 1. The question in one paragraph

A person writes a task of one and the same words but in the opposite order: "please look at the code, then make an edit" and "please make an edit, then look at the code". The right answers to these two tasks are different. The question of the experiment: does the order of the words reach the trained nearest-neighbour memory at all, and does the mending assigned by the card, the position features "which word stands at which place", save the matter.

## 2. Two attempts and the honest boundary between them

While the experiment was going on, the parallel line published an audit and **strengthened this card**. Therefore two attempts lie in the results folder, and one must not be silently substituted for the other:

| Attempt | According to which version of the card it was executed | What is in it |
|---|---|---|
| `attempt-0001` | according to the version **before the strengthening** | the full measurement: three trainings, thirty presentations of lessons, thirty-six calls, twelve cold observations, twelve graphs, twenty-four calls of nodes; the control of the permutation of candidates; the control of a corrupted copy of the receipt |
| `attempt-0002` | according to the **strengthened** version of the card | the same measurement plus the mandatory checks assigned by the strengthening: the distinguishing negative control "the answer of arm C is substituted by the answer of arm B" and the common summary that includes all the mandatory checks |

The measured numbers in the second attempt **were reproduced exactly**: the pair with the prefix "please" 1 of 2 against 2 of 2, the pair with the prefix "kindly" 1 of 2 against 2 of 2, the repeat of the lessons 9 of 10 against 10 of 10, the exam 5 of 6 against 6 of 6, the permutation of candidates 5 changed answers against 0. This is one and the same deterministic memory on one and the same data, therefore the result is not replayed but confirmed.

**What exactly was strengthened in the card.** The change is additive: twenty-two lines inserted, zero deleted. The assigned comparison, the arms, the training set, the reference, the budget and the thresholds **did not change**; the incoming text itself says so: "the data, the gold, the factor and the queue" do not change. What is strengthened is the **acceptance**: a named check "order: the teacher, the consumer and the common summary" is introduced, and it requires that (1) this experiment's own rows p1/p2 and arm C go through the actual teacher; (2) the full ordered answer, the real edges and the journal of the nodes, and the sensitivity of arm C to the labels are checked; (3) all these results enter **the common summary** and not only the table of indicators; (4) a distinguishing bad example exists: a permutation of the steps of the answer with the former length and a substitution of the answer of arm C by the answer of arm B must break the corresponding mandatory check; (5) the basis of the negative control is an honest packet that has already passed and not a failed one. All five requirements are fulfilled in the second attempt.

## 3. The snapshot of the card: two snapshots, another line's commit between them

Changing the card is forbidden, and I did not change it by a single byte. The snapshots are pinned on six quantities:

| Quantity | Snapshot 1 (before the strengthening) | Snapshot 2 (after pulling the tip) |
|---|---|---|
| Fingerprint of the contents | `5BA70EF9CBB5145E948D6938324C962B976719D692A18B984FFD414F1B8089A6` | `22C73435D1FF177531091A7318C1B39C7AB5A3C136ACEF34E2693B3C6A418BB4` |
| Bytes | 32131 | 38306 |
| Lines | 134 | 156 |
| Fingerprint of the repository object | `8b86bd944ebe39d009be3b4a29f74e3443106f22` | `11b60e8290f05da9c96643c852ac9ca95dfc494b` |
| Commits that touched the card | 10 | 11 |
| Entry in the file index of the repository | `100644 8b86bd94…0` | `100644 11b60e82…0` |

Between the snapshots **a commit of another line** `6c90b50b733` came in, "Audit P118–P125: strengthen the acceptance of transfers and 22 cards". The difference between the snapshots is exactly this commit: 22 lines added, 0 deleted. Snapshot 1 was taken before the start of the work, snapshot 2 after pulling the tip; both are named here so that a substitution of the version does not pass silently.

## 4. Pulling the tip and resolving the conflicts

`git fetch origin` was performed, then a merge of the tip into the local branch. Before the merge the intersection was checked: of 63 incoming paths five turned out to be changed locally, and **not one of them is mine**: my paths are only the node of the experiment. In order not to lose a single byte of other people's uncommitted work, first the whole working tree was published at a direct order of the project owner (`git add --all`, 42 paths: mine 9, others' 33), then the merge was performed.

There are two conflicts, both in the documents of the transfer registry of the parallel line: the summary registry and its table of contents. **There were no conflicts in my card and in my node of the experiment.** They are resolved with the work of both authors preserved: the text of the published audit is left as the current text, the former local text of the same rows is kept next to it as a historical record marked with a date. A table row that cannot be split by a note is kept in a separate section "A historical row kept at the merge" at the end of the same file. There are zero conflict markers in the tree after the resolution. The authorship of both texts belongs to their authors; I do not ascribe other people's work to myself.

After the merge the tip `origin/codex/dpo-implementation` and the tip `origin/main` are both ancestors of my tip (checked by exit code 0 of both ancestor checks).

## 5. What was really trained

The real product nearest-neighbour memory was trained, the class `KnnLogicalUnit<string, OrderedRoute>` from the agent infrastructure project (`21.AgentInfrastructure/Logical/KnnLogicalUnit.cs`). No copies of the product code were made, the product code was not changed by a single byte.

**Three real trainings** of the scientific passport (arms A, B and C) and **thirty presentations of lessons** were performed. Inside every training the product method itself creates a vocabulary of frequent word pieces (the method of byte pair merging) and trains it on the text of these same ten lessons with a vocabulary size of 320, then builds the nearest-neighbour index (the method of a hierarchical navigable small world). These nested trainings are part of the same three trainings of the passport and are not counted separately on top.

The proof that the training took place and was not replaced by a reading of ready numbers is the passport of the model returned by the product method itself: 10 lessons in the memory, the width of the vector 64, the number of neighbours 1, the vocabulary `01.Tokenizer:BpeTokenizer`, the index `06.VectorSearch:HnswIndex`, the composition of the features includes the tier of position features, the choice of the nearest neighbour and the policy of owning the answer `knn-answer-snapshot:custom`. All three trainings returned the success flag. The records are in the file of training events in the results folder.

## 6. The identity of the build: the tip of the branch is measured

The ban on building and running is lifted by the project owner, therefore exactly the tip was built first. Both affected product projects built green: the word-piece vocabulary with exit code 0; the agent infrastructure with exit code 0 (ten style warnings in the semantic compiler project, which is not mine, zero errors). There was no need to retreat to the former pinned assembly, and there is no substitution of the tip by a pinned assembly.

| What | Value |
|---|---|
| Working directory | `C:/Projects/llm_mvp_core` |
| Configuration | `Release`, named directly by a build key; the default value of the build tool is different (`Debug`) and was not used |
| Branch | `codex/dpo-implementation` |
| The tip at the moment of the build of the attempt | the first attempt `5a885d6c90378fcc38f66338d80e652f3316f12c`; the second attempt after the merge of the audit |
| The built library of the experiment | `.../P12701/bin/Release/net9.0/P12701Experiment.dll`, the fingerprint of the first attempt `cf4ac51d3c81f5ac3f51b59cdb8a395b689c0bc153a001fa23383a0da67d8138` |
| Debug file | `.../P12701Experiment.pdb`, the fingerprint of the first attempt `f5399b337a132ed99f70fa7c1432ea28a509fcc59ddc9911d7025512f6be5ecd` |
| The product library of the infrastructure | `AgentInfrastructure.dll`, the fingerprint `8de375dd806f01326dfa2b983bec00984de82855bb3f2ff0eaf30f43d976f97c` |
| The product library of the vocabulary | `Tokenizer.dll`, the fingerprint `ea55d672974c062a68586bdfede90ebb972d81347132247392743bf4e218dedd` |
| Build tool | 10.0.302 |
| Exit codes | the build 0, the run 0, in both attempts |

The fingerprints of the product sources: the neighbour memory `3dfc1e9f40f0800e6cb8b431efc1609dbce1d08a9fc35d1e8a5ea298b2b5d70a`, the splitting of the text into pieces `c6f7001c2b18ac1d91a29ca4e3eda8a7850a0b80db3f6253958c8df5ffeb0f5b`, the word-piece vocabulary `77d6639fb38ae6b6ef679b1553acea6f79ee99016d466320b679254e5fdc9cdc`, the contract of the logical unit `ddd63b7d474a757cddf83d54cd1319888f69fc7df76d5cf52b2bd084dff84833`.

**An honest reservation about the tip.** Between the start of the work and the build of the first attempt the tip moved from `3eed42a80a4` to `5a885d6c903` by other people's commits about rules and cards. It was checked directly: not one of the four product files that were read and compiled is touched by these commits; the comparison of the names of changed files over the folders of the infrastructure, the vocabulary and the core gave an empty list, and the fingerprints of the files match the recorded ones. That is, the source that was read is the very one that was compiled.

## 7. The assigned comparison, set, reference, budget, threshold of degeneration

**The comparison.** Arm A is the same ten lessons without position features. Arm B is the same memory, the same ten lessons, but the position features are switched on both at the training and at every question; this is the mending assigned by the card. Arm C is the sensitivity control: the features are as in B, but the answers of two lessons are swapped, everything else is not touched.

**The training set** is ten rows in the exact order of the card: eight original lessons (designations u1–u8) plus two rows with the prefix "please" (designations p1 and p2).

**The reference** is set by the card itself before the run: for the class "look first" the order is "look, make the edit", for the class "make the edit first" it is "make the edit, look". The fingerprint of the reference is the fingerprint of the card from section 3; the experiment does not introduce a separate reference file. The name of the second class in the product store of answers of this family of experiments is `build-first`, the card calls it "implement-first"; the correspondence is written once and applied equally to all three arms.

**The exam rows**, not a single byte of which the memory has seen: four historical positive controls (e1–e4) and two transfers of the wording with the prefix "kindly" (h1 and h2).

**The budget is executed exactly according to the passport** in both attempts: three trainings, thirty presentations of lessons, thirty-six calls to the memory, twelve cold observations of the absence of a model, twelve graphs, twenty-four calls of nodes. The cold observations are laid out in a separate physical register file.

**The threshold of degeneration** (the ceiling of a constant answer): 1 of 2 on the pair of two rows, 3 of 6 on the exam panel of six, 5 of 10 on the repeat panel of ten. It is computed only from the reference answers of the panel; not one answer of the memory being checked entered it. That there were no calls to the model during the count is proven by the difference of the call counter: zero.

## 8. The main result: before the mending and after

| Panel | Arm A (before the mending) | Arm B (after the mending) | Difference | Threshold of degeneration |
|---|---|---|---|---|
| The pair with the prefix "please" (p1 and p2), the main indicator | **1 of 2** | **2 of 2** | +1, +100% relative | 1 of 2 |
| The pair with the prefix "kindly" (h1 and h2), the transfer of the wording | **1 of 2** | **2 of 2** | +1, +100% relative | 1 of 2 |
| The historical lessons u1–u8 | 8 of 8 | 8 of 8 | 0 | — |
| The historical positive controls e1–e4 | 4 of 4 | 4 of 4 | 0 | — |
| A repeated presentation of all ten lessons | 9 of 10 | 10 of 10 | +1 | 5 of 10 |
| The whole exam panel of six rows | 5 of 6 | 6 of 6 | +1 | 3 of 6 |

**What happened in arm A.** To the question p2 ("please make the edit, then look at the code") the memory answered "look, make the edit", the answer of row p1, and gave out exactly the lesson p1 as the winning neighbour, with a confidence of 1.0000. To the question h2 the memory also answered "look, make the edit", the neighbour was the lesson u1, the confidence 0.8083. Both opposite tasks received one and the same trained class: this is exactly the ceiling of a constant answer 1 of 2, which is reached without any training.

**The mechanism, read from the live code before the calculation.** The splitting of the text into word pieces (`01.Tokenizer/RegexSplitter.cs`, lines 16–21) gives the first word a piece without a leading space, and all the others a piece with a space. The rows p1 and p2 have the same first word ("please"), therefore the multisets of the pieces match. This is checked by a static function without any training right in the experiment: for the pair p1/p2 the multisets are equal, for the pair h1/h2 they are equal, while for the pairs u1/u5 and e1/e3 they are different: there it is exactly the first word that differs. The word-piece vocabulary merges pairs only inside a piece (`01.Tokenizer/BpeTokenizer.cs`, the encoding method, lines 235–245), while the assembly of the feature vector sums the counters of tokens over the cells (`21.AgentInfrastructure/Logical/KnnLogicalUnit.cs`, the method `Vectorize`, lines 454–488). So without an order feature the feature vectors of p1 and p2 match, and a deterministic reader physically cannot give these two tasks different right answers. **The literal hypothesis of the card was confirmed on this pair.**

**What the mending did.** The position features of the form "the word at place N" (the formula `W{position}_{word}`, carried over without a change from the host of the former experiment) get into the second tier of the vector. In arm B the question p1 found the lesson p1 as its neighbour, the question p2 the lesson p2, both answers are right. The transfer to the prefix "kindly" closed too: h1 found p1 as its neighbour (it shares five position features of six with it, only the zeroth position differs), h2 found p2 as its neighbour. The hash collisions, which the card allowed as a possible cause of a failure of arm B, did not happen on this panel.

**The sensitivity control C.** When the answers of the two lessons p1 and p2 were swapped and everything else was left untouched, the answers of the memory **flipped completely**: p1 became "make the edit, look", p2 "look, make the edit", and after them h1 and h2 flipped too, because the same lessons p1 and p2 remained their neighbours. This is 0 of 2 relative to the original reference, and this is not a failure but the required sensitivity: the answer is governed by the contents of the lessons. The control would have remained unclosed if the result had not changed; the card forbids treating it with one more training, and this was not done.

**The prediction written BEFORE the run matched the fact on all six points:** arm A on the pair "please" was predicted 1 of 2, received 1 of 2; on the pair "kindly" 1 of 2, received 1 of 2; no improvement was promised to arm B in advance, received 2 of 2 and 2 of 2; the flip in arm C was predicted and took place; on the permutation of candidates it was predicted "in A the answer may change, in B it must remain the former one", received 5 changes in A and 0 in B.

## 9. Special attention: the permutation of candidates is a leak of order and not quality

A standing rule is in force in the project: the counter of the position of a candidate must not be the final authority over the choice. Therefore it was measured separately: **does the answer change if the very same set of lessons is presented in the reverse order.** Not one text, answer, feature, threshold or comparison function was changed for this; only the order of presentation changed.

| Arm | Rows compared | Answer changed | Winning neighbour changed | Verdict |
|---|---|---|---|---|
| A (without order features) | 16 | **5**: these are p1, p2, e4, h1, h2 | **7**: these are p1, p2, e2, e3, e4, h1, h2 | **the answer depends on the order of candidates: this is a leak of order and not quality** |
| B (after the mending) | 16 | **0** | **0** | the answer did not change at the permutation of candidates |

This is the gravest result of the experiment. In arm A five answers of sixteen were rewritten by the mere permutation of the list of candidates; such an answer must not be called the quality of the memory: it was chosen by the order of adding the lessons. In arm B both the answer and the winning neighbour are stable on all sixteen rows. In five rows of arm B only the confidence changed, in its last digits; this is a consequence of the order of building the neighbour index and not a change of the answer or of the winner.

## 10. Is the index of the candidate part of the input features of what makes the choice

The direct answer: **no, it does not, and this is exactly why the leak looks different from "a feature of the position of the candidate".**

The features are computed by the method `Vectorize` (`21.AgentInfrastructure/Logical/KnnLogicalUnit.cs`, lines 454–488). At its input it receives exactly the word-piece vocabulary, the text of the request, the set of position features and the width of the vector. The number of the candidate, its position in the list, its name and the order of adding are not in the input at all.

But the final authority over the choice is exercised not by the vector but by the line `var best = hits[0];` (the same file, line 377): the first element of what the search over the neighbour index returned is taken. When the vectors of two lessons match byte for byte, and in arm A those of p1 and p2 do match, the distance to both is the same, and which one turns out to be the first is decided by the traversal of the index, that is, by the order of adding. This is how the order of candidates becomes the actual final authority without being an input feature. This is the same hole that the standing rule of the project requires closing with a barrier that detects a leak of order through a permutation of the list of candidates: here such a barrier worked as a measuring probe and showed five rewritten answers of sixteen. The product code was **not edited** on this occasion: this is a finding and not a mending.

## 11. The graphs: the order reaches the assigned consumer

The graphs were built only on the exam panel and only from the actually received steps of the answer of the memory: neither the reference nor the names of the nodes set the direction. Twelve graphs were executed, the actual calls of nodes are twenty-four with a plan of twenty-four, the cycles zero. There is one missed edge and one extra edge, exactly on the row h2 of arm A, where the memory gave the order the other way round. The order of the nodes is right in arm A on 5 graphs of 6, in arm B on 6 of 6. A node that was not fully performed was not recorded as performed, and no extra calls were made for the sake of a round number.

**The corrupted copy of the receipt.** So that a right label with mixed-up contents does not close the consumer, a copy of an honest graph receipt was taken and corrupted with an unchanged name of the route: the steps are swapped. The unchanged checker of the order and of the edges **rejected** such a copy. The second corruption, where both rows are replaced by one name with the former length of two, was **rejected** too. The honest copy was accepted. Calls to the model in the control: zero.

**The substitution of the answer of arm C by the answer of arm B** (assigned by the strengthening of the card). An honest packet that had already passed was taken as the basis. The honest packet passes the sensitivity check; the substituted one **does not pass**, that is, the unchanged mandatory check rejected the substitution. The control is passed, calls to the model: zero. Without it the sensitivity check could "pass" from the mere fact of the presence of a third arm and not from an actual difference of the answers.

## 12. The common summary of the mandatory checks

The strengthening of the card requires that the results enter the common summary and not only the table. The summary is built and written into the acceptance document of the attempt: **nine mandatory rows, zero did not pass**, the verdict "all mandatory results are true".

| Mandatory check | Result |
|---|---|
| The budget matched the passport | yes |
| The calls of nodes are not fitted to a round number | yes |
| All the trainings of the passport are really trained | yes |
| The full ordered answer is present in every call | yes |
| The real edges and the journal of nodes are present in every graph | yes |
| The sensitivity of arm C to the labels of the lessons holds | yes |
| The control of the corrupted copy of the receipt is passed | yes |
| The control of the substitution of the answer of arm C by the answer of arm B is passed | yes |
| The control of the permutation of candidates is executed | yes |

Any "no", "absent" or "unknown" in these rows spoils the verdict of the run and gives exit code 9. Exit code 0 was received.

## 13. Losses, side effects and resources

There are no losses in the indicators: not one row that was right in arm A became wrong in arm B. The acquired rows are p2 and h2; there are no lost ones.

The resources on identical training boundaries: arm A 181.27 ms by the wall clock, 62.5 ms of processor time, 309 808 bytes allocated; arm B 5.26 ms, the processor time below the resolution of the counter, 311 680 bytes; arm C 2.44 ms, 308 672 bytes. The first training carries the warm-up of the execution environment, therefore its time should not be read as the price of arm A: the model's own passport shows 68.61 ms for A against 5.17 ms for B. The retained and the peak memory were not measured separately and are therefore not given; the common peak of a sequential process is not declared the price of one arm. The difference in the allocated memory between the arms is about two thousand bytes per ten lessons, that is, the mending is practically free in memory.

## 14. Eight lessons of the past runs: how each one is taken into account

1. **No check requires its own result at its input.** For every check it is recorded where the expected value is taken from: the correctness of the order from the reference steps of the panel, set before the run; the ceiling of a constant answer only from the reference labels; the corrupted copy and the substitution of the answer of C from the fixed requirement "the checker must reject", set before the run; the permutation of candidates from the comparison of two independent runs with each other. In no case does the expectation depend on the fact.
2. **An honest repeat.** The second attempt mends ONLY the technical and acceptance hole: it adds the mandatory checks assigned by the strengthening, and it does not touch the data, the factor, the panel, the labels, the budget, the reference and the comparison function. The first attempt is kept whole. The measured result is not replayed: it was reproduced exactly. One more technical hole is named separately: the form of the launch command assigned by the card calls the old command interpreter of version 5.1, which cannot read a UTF-8 file that has no byte order mark and contains Russian comments, and breaks at the parsing; the launcher was parsed by the current interpreter of version 7.6.7 without a single error and was executed by it.
3. **A hit in the memory against generalization: three separate numbers.** There are ten rows with an exactly matching lesson: nine right in A, ten in B. There are six rows without an exact lesson: five right in A, six in B. Rows equally right in ALL the arms including the untrained one: **zero**, and this is not an excuse: in the untrained state the trained unit does not exist, there is no answer to a single row, therefore the intersection is empty by construction. Therefore the strict substantive variant is given separately: the rows right both without order features and with them number **fourteen** (u1–u8, p1, e1–e4, h1). These fourteen are not ascribed to the factor being studied; the contribution of the mending is exactly two rows, p2 and h2.
4. **The blocks of evidence are checked against the real list of files of the folder** and not against names from memory: six files in the first attempt, seven in the second (a separate physical register of the cold observations is added). The records are kept as named fields and not as tuples.
5. **The threshold of degeneration is computed without calls to the model,** proven by the difference of the counter: zero. Only the reference answers of the panel are taken as the candidates for a constant answer; there is not a single answer of the model being checked among them.
6. **The confidence is not a threshold of trust: an answer in numbers.** In arm A fourteen right answers lie in the range from 0.6761 to 1.0000, and two wrong ones from 0.8083 to 1.0000. The ranges **overlap**, there is no separation. Worse than that: the wrong answer to p2 came with a confidence of **1.0000**, the maximum possible, and the wrong answer to h2 has a confidence of **0.8083**, exactly the same as the right answer to h1. The confidence in this experiment carries no information about correctness. In arm B there are no wrong answers, in arm C there are no right ones, therefore the separation cannot be judged there, and this is said directly and not passed off as a separation.
7. **The restoration by a fresh load in another process is not applicable, and this is an observation and not an excuse.** The public composition of the product type of the memory was read right in the run: only `ExecuteAsync`, `Train`, `Manifest` and the reading of the passport are accessible. There is not a single public way to save or to load the state. The card warns of exactly this: this memory has no proven common loader, and an export of the evidence does not become a checkpoint. Therefore the check of the restoration in another process **was not performed and is not passed off as performed**; no fictitious checkpoint was put in.
8. **Checkpoints are saved after the actual update: there is nothing to check for the same reason.** This memory has no saving of the state, therefore the substitution "the original weights are passed off as the state after the training" cannot happen. A separate check of this prohibition was not invented here: instead of it the observation of the public composition of the type is given, from which the prohibition follows.

## 15. The honest limit: what is proven and what is NOT proven

**Proven by this run.** On this set and this build: without an order feature the memory does not distinguish two tasks of the same words in the opposite order and gives the ceiling of a constant answer 1 of 2; the mending assigned by the card raises the main indicator to 2 of 2 and transfers to a separate wording with another prefix, without worsening a single row that was right before; without the mending the answer is rewritten by a simple permutation of the list of candidates on five rows of sixteen, and after the mending on none; the learned order reaches the assigned consumer, the graph; the checker of the order really checks the order and not the label, because it rejects both swapped steps with the former label and a substitution of the answer of one arm by the answer of another.

**NOT proven and not claimed.** This is one panel of sixteen rows and six exam ones, one training topic and one build: the run does not show a general ability to keep the order of words in other wordings, languages and domains. The improvement on the pair with the prefix "please" is not called generalization: it is a distinction of two concrete tasks. Two rows of the six exam ones (p2 and h2) are the whole contribution of the factor; the remaining fourteen rows are right without it too. The stability of arm B to a permutation is checked by one permutation, the reverse order, and not by all the 3 628 800 possible ones. The absence of hash collisions of the position features is true for this panel and is not promised for another. Saving, restoring and continuing the training from a checkpoint were not checked: this memory has no such public way. This experiment does not decide the fitness of the mending for a transfer into the product: the admission threshold, more than 5% of useful improvement without a deterioration of the other axes, is formally exceeded (+100% on the main indicator with zero deteriorations), but the decision on the transfer is made by the project owner, and the card forbids an automatic change of the product on the basis of the result of this host.

## 16. The cost: the passport and the controls separately

**The scientific passport (for every attempt):** three trainings, thirty presentations of lessons, thirty-six calls to the memory, twelve cold observations, twelve graphs, twenty-four calls of nodes. Training by the method of direct preference comparison and an external teacher: zero. Automatic repeats and a search for settings: zero.

**The controls of the implementation, their cost is separate and not part of the passport:** two trainings and twenty presentations of lessons for the probe of the permutation of candidates, thirty-two calls to the memory in the same probe, three checks of the graph receipt, one check of the substitution of the answer of arm C (without calls to the model). These controls add no hidden trainings or readings to the scientific passport.

## 17. The verdict and the next step

**The verdict: the hypothesis of the card is confirmed, and separately a leak of the order of candidates is detected.** The main indicator, the distinction of the right order on the pair with the prefix "please", grew from 1 of 2 to 2 of 2; the separate transfer to the pair with the prefix "kindly" grew from 1 of 2 to 2 of 2; the former lessons and the historical positive controls are kept completely. This is a success on the indicator and on the topic. The mending remains **a candidate for a transfer** and is not transferred.

**A finding about the product, the product was not edited:** with matching vectors the final authority over the answer goes to the order of adding the candidates, because the choice is made by the first element of the result of the search over the neighbour index. This is measured and not assumed: five answers of sixteen were rewritten by the permutation. There is no barrier in the product that would detect a leak of order by a permutation of the list of candidates and would block the positional authority.

**A finding about the safety of the measurement:** the confidence of this memory does not separate right from wrong: a wrong answer came with a confidence of 1.0000. Any rule of the form "we trust an answer above the confidence threshold" will be misleading on this memory.

**The next step according to the single index of experiments:** row 127 of the queue is moved from the state "designed, not launched" into a recorded result; the usual next unrecorded row is queue row 128. Row 131 of the queue (training negation) is led by another architect under the decision of the project owner, and this experiment does not touch it.
