# Reuse of lessons: ranking does not yet mean a change of training

Date: 2026-10-16. Phase: `READ_ONLY_RESEARCH`. The sources and the materials of the helpers are read; new computational checks, training and code changes were not executed. Core snapshot: `32ac6e741ce4cfb2dd8ac024716e470f8d0f18f7`.

## What could be specified

The finding of the helpers on the limit "three or four old lessons" really corresponds to the selection code. But the proposed fix of the order of three lessons **may not change the DPO input at all**: the next component sorts them by date again. Besides, the JavaScript check of the helper uses another formula than the checked C# class. Therefore its numbers cannot be considered a numeric reproduction of the product ranking.

This finding belongs to capability training and to the created retrieval Unit. The presence of such a class does not prove its participation in the already finished RP01 Main500.

## 1. Where the limit by the number of candidates exists

[ReplayFusionRanker.cs:13](../../../18.CapabilityTraining/ReplayFusionRanker.cs#L13) accepts `topK=3`. At `manifests.Count <= topK` the original order is returned without computing the relevance (lines 18–21). At a bigger number BM25 and the intersection of token sets are computed, then the first three are chosen (23–37).

The real calling section [DefaultLogicalCapabilityTrainer.cs:1870](../../../18.CapabilityTraining/DefaultLogicalCapabilityTrainer.cs#L1870) passes candidates pre-ordered by descending date and uses three places. Thus:

- with three available lessons the selection excludes none of them;
- with four lessons not only the order changes: one lesson may already not get into the three;
- adding a fourth lesson also changes the corpus for BM25. This is not a clean change of one ranking switch.

## 2. DPO sorts these three again

[AutonomousLearningReplayMixer.BuildPreferences](../../../18.CapabilityTraining/LogicalExperimentOptimizations.cs#L152) computes the number of replay pairs, then applies `OrderByDescending(CreatedAtUtc).Take(replayCount)` (171–175). The second overload does the same (182–210). Then a fixed shuffle is executed, and not a new assessment of relevance (253–266).

For **the same three manifests with different dates** a forced ranking instead of the early return will not change the pairs chosen by this mixer and their order. This follows from the chain of sorts; a runtime run was not made. At identical dates one must separately account for the stable sort order. At a changed composition of the three this conclusion is no longer applicable.

Consequently, an improvement of `law-relevant@1` in a separately called ranker does not prove an improvement of training. First one must compare the exact IDs and hashes of the material that actually entered DPO. The helper's protocol already provides the output `ORDER_ONLY_NOT_CAUSAL`; reading the downstream code makes this caveat necessary for its R1.

## 3. The kNN branch has another order contract

The previous conclusion must not be carried over to the whole capability system. [BuildKnnTrainingCorpus](../../../18.CapabilityTraining/DefaultLogicalCapabilityTrainer.cs#L3467) takes all chosen replay manifests in reverse order and adds the current branches. [GeneratedCapabilityKnnCorpusProjector](../../../18.CapabilityTraining/GeneratedCapabilityExecutableManifestProjector.cs#L333) keeps this order in its own array and hash. [TransformerEmbeddingKnnLogicalUnit.Train](../../../18.CapabilityTraining/LlmIngredientLogicalUnits.cs#L98) adds the vectors into HNSW sequentially in the same order.

Therefore a forced permutation of the same three may change the order of insertion into the index, even if the DPO material stayed the same. This is not yet a proof of a change of the answer: at execution the Unit requests candidates and ranks them anew, breaking ties of equal final scores by `ExampleId` ([175–243](../../../18.CapabilityTraining/LlmIngredientLogicalUnits.cs#L175)). One must distinguish the composition of the memory, the order of its building, the found candidates and the final answer. The insertion sequence by itself is not a gain of quality.

## 4. A correspondence error in the provided proxy

In the read `31-MICRO-REPLAY-SCORE-AND-ORDER-SOURCE-PROXY.mjs` the lexical score is divided by the maximal BM25 among the candidates: `l/maxLex`. But [ReplayFusionRanker.cs:27](../../../18.CapabilityTraining/ReplayFusionRanker.cs#L27) adds the **raw** BM25 to the other components:

`0.45 × Jaccard + 0.35 × BM25 + 0.20 × Jaccard`.

A normalization to the maximum is in **another** class — [TransformerEmbeddingKnnLogicalUnit.ScoreCandidates:233](../../../18.CapabilityTraining/LlmIngredientLogicalUnits.cs#L233). These are two different consumers. The proxy actually mixed parts of their formulas. Its declared limitation on simplified ASCII stems does not cover this additional difference.

The saved proxy JSON is read as a result of the helper. We did not recompute it. Even if the concrete winner on the constructed example coincides, a general numeric equivalence to the product is not proven. Fixing the helper's file or launching it in this phase is not required; the divergence is kept here for a future executor.

Additionally R2 in the proxy and the fixture uses `topK=1` and two candidates. This is an admissible separate check of the scorer, but the real capability call with `topK=3` on two candidates falls into the early return. The text of the native protocol proposes at least four candidates for R2; these two formulations must not be merged into one result.

## 5. The "structural" component really repeats the token intersection

In `ReplayFusionRanker` line 29 literally sets `pattern = vector`, where `vector` is the Jaccard of normalized words, and not a transformer vector and not relations between arguments. Therefore the weights 0.45 and 0.20 here add up to 0.65 of one feature.

For C# the order of arguments, for SQL the sides of a join, for EN→RU the actor and the object of the action may change the correctness at an identical set of words. These are subject reasons to check the representation. However the replacement with an equality of the whole string, used in one proxy, does not yet implement the laws of the domain and does not prove a generalization to new formulations.

## How to check later — without a launch now

1. Fix one allowed collection of manifests, dates, `topK`, requests and the source of tokenization. Separate panels: three candidates; four and more; identical dates as a boundary case.
2. For the panel of three candidates compare the original and the forcibly sorted list, then **the exact DPO pairs after the mixer**. If they coincided, do not launch two identical trainings for the sake of a difference of `top1`.
3. Separately compare the ordered kNN corpus, the insertion, the found IDs and the final answer. Do not attribute a change of retrieval to the work of the optimizer.
4. For the structural hypothesis use at least four candidates in the real calling path and a difference of a concrete domain chosen in advance. Change one feature; keep BM25, the other weights and the data set.
5. Count the subject correctness of the answer, the preservation of former decisions, the share of chosen admissible lessons and the cost. At unchanged inputs/answers record the absence of a found influence, and not a "fixed training".

This is a description of a future check, and not a permission or an order to launch it.

## The materials of the helpers considered for this conclusion

Folder: `C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/replanning/possibleDifs`.

- `31-NEW-REPLAY-COUNT-CLIFF-AND-PSEUDOSTRUCTURE-2026-10-16.md` — the original hypothesis on the limit and the repeated feature.
- `31-MICRO-REPLAY-RANKING-NATIVE-CAUSAL-PROTOCOL-2026-10-16.md` — the future native protocol and its own refutation conditions.
- `31-MICRO-REPLAY-CAUSAL-FIXTURE-2026-10-16.json` — 12 synthetic scorer scenarios, not accepted DPO and not a product gold.
- `31-MICRO-REPLAY-SCORE-AND-ORDER-SOURCE-PROXY.mjs` and `31-MICRO-REPLAY-SCORE-AND-ORDER-PROXY-RESULT.json` — read as text and a saved external result; not launched.

A new causal check of the quality of the Student by this material is not yet executed. An independent source of quality losses of RP01 is not established by this reading.
