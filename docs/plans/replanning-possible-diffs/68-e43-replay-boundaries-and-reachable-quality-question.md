# E43: the usefulness of replay and an unreachable exam for a bigram table

16 October 2026. READ_ONLY_RESEARCH. The parent read the new packet N34, the current E43, the historical receipt and addressed versions of neighbouring branches. Scripts, .NET, training and tests were not launched. Only the research Markdown is changed.

**Cross-file transitions in E43 are really created, but their harm must be checked without requiring the impossible from this learner.** It chooses the next predicate only among the earlier seen continuations of the same predicate. If `(контекст, правильное продолжение)` ("context, the right continuation") is absent in the whole actually used training, a right top-1 for such a pair is impossible. A zero `nonoverlap_accuracy` therefore does not refute the usefulness of keeping the memory.

## What the primary code confirms

[E43:23–36](C:/Projects/llm_mvp_core/35.ExperimentsV2/Experiments/E43ReplayBuffer.cs:23) divides **the input order of files in half**, then sends the first 80% of the resulting old pairs into oldTrain, the tail into oldVal. The names CODE_Q/SECURITY in the comment are not supported here by a domain classification: the code does not check the belonging of the files to these two domains. Each such division cannot be called a Code→Security transfer experiment without a separate composition of the corpus.

[ExtractPairs:78–86](C:/Projects/llm_mvp_core/35.ExperimentsV2/Experiments/E43ReplayBuffer.cs:78) really adds all extracted predicates of the corresponding half into one sequence, then takes the neighbours. Between F non-empty sequences F−1 cross-file positions arise. Some values of such a pair may coincide with a correct pair inside another file; the problem is a false origin of a concrete observation, not a necessary impossibility of the transition itself in the domain. Old and new are processed separately, so a transition directly across the boundary of these two halves is not created.

[BuildBigram:89–98](C:/Projects/llm_mvp_core/35.ExperimentsV2/Experiments/E43ReplayBuffer.cs:89) builds the frequency dictionary anew. [Run:38–55](C:/Projects/llm_mvp_core/35.ExperimentsV2/Experiments/E43ReplayBuffer.cs:38) creates three separate dictionaries: oldTrain; newPairs; newPairs plus the chosen replay. This is not a sequential update of one neural model with an optimizer state. Such a rebuilding of the memory may be useful, but its effect is not equal to a catastrophic forgetting of the weights.

[The historical JSON of 1 May](C:/Projects/llm_mvp_core/35.ExperimentsV2/results/E43-REPLAY-BUFFER/results/run-2026-05-01-001.json:5) is kept without a reassessment: oldPairs465, newPairs414, replay177; accuracy0.3226→0.3978; relative gain23.33%; PASS. Old-only in notes34.4%, retention ratio1.1562. A ratio above 1 means exceeding this old-only baseline on this panel, and not a preservation of 115.62% of all knowledge of the system. The time 0.1/5.8 ms belongs to the corresponding sections of building/assessing the dictionaries, not to LoRA.

In `DesignToCode` and `language_translate` the same AddRange/Zip/BuildBigram/MaxBy are read in an addressed way. This is a historically existing mechanism, and not an established new regression of RP01. The full branches and the old binaries are not audited. A link with the direct Student free generation is not found.

## Where the proposed experiment requires a specification

Fully read are [finding N34](<C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/replanning/possibleDifs/34-E43-POSITIVE-REPLAY-FILE-BOUNDARY-CAUSAL-GAP-2026-10-16.md>), [micro protocol](<C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/replanning/possibleDifs/34-MICRO-E43-REPLAY-CAUSAL-PROTOCOL-2026-10-16.md>), its 52-line [JS source](<C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/replanning/possibleDifs/34-E43-FILE-BOUNDARY-SOURCE-PROXY.mjs>) and [JSON](<C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/replanning/possibleDifs/34-E43-FILE-BOUNDARY-SOURCE-PROXY-RESULT.json>). The JS works with already given whole lists: it does not call LogicExtractor, the learner or the final consumer. The saved observation of others 7→4 pairs and 3 boundary positions is an example of the mechanics of concatenation, not a quality gain. It was not repeated here.

In finding:40 a positive replay gain is proposed at the absence of coinciding pairs. In protocol:49 `nonoverlap_accuracy` is treated as a separation of memorization from cross-family generalization. This requires distinguishing **the non-overlap of files/families** and **the absence of the values of a pair in the support of the learner**.

[Evaluate:101–109](C:/Projects/llm_mvp_core/35.ExperimentsV2/Experiments/E43ReplayBuffer.cs:101) returns false if the context is absent; otherwise it chooses the continuation key from the dictionary of this context. All such keys are entered by BuildBigram only from the training pairs. So for a pair which is not in the actual newPairs+chosen replay a right answer is impossible. This is a conclusion from the area of possible answers, without a computational launch. At an empty nonoverlap subset the indicator is not defined at all as a separate assessment; the denominator must be kept.

A new file may contain an already known regularity. A successful application of this regularity to a new file is useful and does not automatically become a leakage. A leakage arises, for example, when the held-out sources/labels themselves are used for TRAIN, for tuning the ratio or for choosing the best split. A new value of a pair requires another mechanism of generalization; one must not silently require it from an exact conditional-count model.

## A permutation of files changes more than one factor

In [Run:50–52](C:/Projects/llm_mvp_core/35.ExperimentsV2/Experiments/E43ReplayBuffer.cs:50) the random numbers are assigned **in the order of enumerating** oldTrain: `OrderBy(_ => rng.Next()).Take(replayCount)`. An identical seed at another order of the rows does not guarantee the choice of the same meaning examples. Therefore even after removing the boundary pairs a change of the order of the files may change the replay composition. In a future control it is not enough to say «fixed RNG»; one should keep the chosen source/pair occurrence IDs or deterministically bind the choice to stable IDs.

Besides, the size of the replay is derived from the number of newPairs. Removing the boundary pairs changes this number, and at an insufficient oldTrain the choice is limited by its length. The comment 70/30 does not guarantee exactly 30% in any configuration. The counters of the sizes and the actual share are needed separately. MaxBy has no explicitly written domain tie-break: one should fix the choice at equal frequencies, without mixing it with the effect of the boundaries.

An observation of file-order sensitivity by itself does not localize the cause on false transitions: a changed replay composition, equal frequencies or the original division old/new/val are possible. This is a specification of a future control, and not a statement that a concrete old launch was wrong.

## A small future experiment — three different questions

After a separate direct permission, to a cheap executor:

1. **Boundaries:** fix the real files, the extracted sequences and one held-out set of files/families; assess both sides only on true intra-file transitions. Compare concat and per-file at an identical set of admissible TRAIN sources. Keep the exact boundary occurrences and the support of each right continuation.
2. **Memory:** on the same external set compare the absence of replay and a fixed chosen replay. Separately show the known pair values in new files and fully unknown pairs. A success on the first measures the preservation/application of known links; a zero on the second is expected by the architecture and does not disqualify the memory. For the question of creating new links a separately chosen learner will be required, and not a new threshold for the old one.
3. **Order:** permute the files inside fixed partitions, holding the selected replay occurrence IDs and the rule of resolving equal frequencies. Then the full historical procedure with a random choice by position can be checked separately, as another composite load.

First establish whether the old skill was measured at all; at a zero old-only result the retention ratio is uninformative. Do not carry the 7.52 percentage points of this experiment over to RP01, do not promise a definite gain and do not reject a useful deterministic storage only because it does not create new pair values.

## The limit of the proof

The whole present 117-line E43 and one concrete historical JSON are read; the branch reading is limited to the indicated mechanics. The exact file list/labels of the old Tier2 and the real matches oldTrain/oldVal are not restored. The scripts/protocols of others were not executed. A real difference of data and a limitation of the proposed check are found; the quantitative influence on the quality remains a task of a future allowed experiment.
