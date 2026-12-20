# E30: the memory lost the condition of the transition; V2 checked already another task

Date: 2026-10-16. READ_ONLY_RESEARCH. A primary comparison of the new helper reports N26 by core `259c61769c3c`. No E30 algorithms, proxies or experiments were executed here.

## A confirmed error of the setup of the training object

In [E30PredicateCache.cs](../../../35.ExperimentsV2/Experiments/E30PredicateCache.cs), lines 91–102, from each source C# file a sequence of predicates is extracted. For **the whole file** one vector is built; then it is attached to each transition `(Current, Next)`.

At the filling of the memory (`:43–45`) only `(Vec, Next)` are kept. At a cache hit (`:50–56`) the current predicate is not used. It is taken into account only in the fallback bigram model at the absence of a suitable neighbourhood (`:60–61`).

This is a concrete case where the system learns an answer having lost a necessary part of the question. For a conditional sequence A→B→C two transitions get an identical address V, but different expected answers B and C. A choice by V cannot distinguish these two situations. The example follows from the construction of the data; its runtime reproduction was not executed, the frequency of such conflicts in the old corpus is not counted.

In [PredicateCache.cs](../../../35.ExperimentsV2/Infrastructure/PredicateCache.cs), lines 33–41, the vector contains the frequencies of 22 predicates; the position of the transition and the current predicate are not in it. `Lookup :21–30` changes the chosen answer only at a strictly larger cosine. At an exact equality the first record remains. So adding a correcting record does not guarantee its use.

## The saved results are not hidden and not renamed into a success

| Source | Task and volume | Saved result |
|---|---|---|
| [E30, 1 May](../../../35.ExperimentsV2/results/E30-PREDICATE-CACHE/results/run-2026-05-01-001.json) | The next C# predicate; 588 training transitions, 276 control | Bigram 0.3225, cache+fallback 0.1667; 128 hits, of them right 2.3%. |
| [E30V2, 1 May](../../../35.ExperimentsV2/results/E30V2-PREDICATE-CACHE/results/run-2026-05-01-001.json) | The category of an English order; 16 memory records, 16 requests | Predicate cosine 0.1875, word Jaccard 0.125; 6 and 1 hits respectively. |

The first saved negative result agrees with the danger of a substitution of a useful current context by a bad cache hit, but does not isolate it as the only cause. The second is not a successful repeat of the first: the input domain, the target label, the baseline and the control panel are changed.

In [E30PredicateCacheV2.cs](../../../35.ExperimentsV2/Experiments/E30PredicateCacheV2.cs), lines 93–141, in each of the eight categories there are exactly two examples both in the memory and in the control set. In both branches at a miss label 0 is chosen (`:42–43,65–66`), although the comment calls it the most frequent label. In these lists there is no uniquely most frequent label. This fallback also affects the meaning of the final accuracy.

An additional correction to the reading of the source: the V2 comment `:26–28` promises zero vectors for all natural-language rows and the absence of hits. **The saved report contains six baseline hits.** Therefore the comment must not be passed off as a fact of the old launch. The sources and the artifact do not contain a full attestation of the executed binary here; the contradiction must be kept, and not removed by an invented explanation.

## The link with the present product

The addressed `git grep` over the tracked C# found `new PredicateCache` only in E30 itself. This does not prove the absence of any alternative consumer, but gives no link with the present RP01. The check of other branches by the helpers is not declared here our repeated full comparison of these branches.

The conclusion is applicable as an architectural hypothesis: for the prediction of a transition the memory address must keep the condition of the transition, and not only the similarity of the whole document. From it follow neither a ban of kNN, nor a proven usefulness of word-Jaccard, nor a need to replace everything by a neural network.

## A small future experiment

For one fixed C# panel compare the former address `FileVector` and the address with an additional `Current`, keeping the same corpus, threshold, tie-policy and fallback. Research the order of conflicting records by a separate experiment. Count the correctness of the next predicate, the quality only among the hits, the share of refusals and the cases where the cache spoiled a right bigram answer. Do not change at the same time the task to an English classification.

First one can search for a saved pair of such runs. If there is none, a future launch requires a separate order of the user. Now only the source/raw comparison is executed. The exact historical case "a failed matrix → a successful kNN function" is still not localized; E30 is not declared to be it.
