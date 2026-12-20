# 60. One lesson may take a place twice in one kNN bucket

2026-10-16. **READ_ONLY_RESEARCH**. An addressed reconciliation of three N34 files from `caae0e29e8..1ebc4bac58` with the core `019cb5a43e2fb817d4353c4218f6d5a90342ea0c`. The JS is read as text, another's JSON as a saved result; nothing was launched. The product code and the memory were not changed.

**The condition of a double record is confirmed by the code.** But this is not yet an established cause of the quality of RP01: this concerns the memory of the structured TranslationMachine, whereas the neural RP01 used another adapter. The specifications below make the future check more concrete and do not require erroneous translations in the training data.

## The chain of writing and reading

1. [Tokenizer](C:/Projects/llm_mvp_core/27.TranslationDomain/TranslationSemanticTokenizer.cs:124) builds the full signature from all meaningful concept occurrences and rule tags; the prefix — from the first two occurrences and the first three tags. At their small number the strings coincide.
2. [Executor.TrainOnExample](C:/Projects/llm_mvp_core/27.TranslationDomain/TranslationTrainedUnits.cs:404) calls AddPair for `example.SemanticSignature`, the recomputed prefix and the structure. The list of keys is not deduplicated.
3. [AddPair](C:/Projects/llm_mvp_core/27.TranslationDomain/TranslationUnitContracts.cs:203) unconditionally appends source/target to the list. The record has no lesson ID, direction or a separate weight of evidence.
4. [Cascade](C:/Projects/llm_mvp_core/27.TranslationDomain/TranslationUnitContracts.cs:246) first applies source-law/similarity, then Take(k). It returns the first non-empty level. [Executor](C:/Projects/llm_mvp_core/27.TranslationDomain/TranslationTrainedUnits.cs:333) requests k=5 and only after the limit checks the language/compatibility of the target. There is no unique-lesson selection.
5. [Export/Import](C:/Projects/llm_mvp_core/27.TranslationDomain/TranslationUnitContracts.cs:328) keep all triples. Import clears the store, then inserts each record once. **Restore keeps the former duplicates, but by itself does not double them anew.** The order inside a bucket is kept; the comment on a separate sorting of the source does not correspond to the shown LINQ.

This differs from a repeated training of the same ExampleId: for the alias one call is enough. At full=prefix one lesson takes two places in one bucket and one in another structure bucket. The number of memory records is therefore not equal to the number of independent lessons or evidences.

## Where the condition really may appear

The helper says "one or two different concepts". More exactly: the code does not call Distinct; what matters are **occurrences**, not the number of different values. Three identical meaningful concepts already give three components of full, but two of the prefix.

The basic English `null property` has the concept NULL_LITERAL, and `property` has UNKNOWN; pattern=SVO. BuildRuleTags returns an empty set for non-ru. Therefore the basic full and prefix coincide (`SVO|NULL_LITERAL`), the structure differs (`SVO|TECH_TERM|NOUN`). This is a conclusion from the branches of the source, not a result of calling the tokenizer. [POS/concept](C:/Projects/llm_mvp_core/27.TranslationDomain/TranslationSemanticTokenizer.cs:260), [pattern](C:/Projects/llm_mvp_core/27.TranslationDomain/TranslationSemanticTokenizer.cs:351), [language tags](C:/Projects/llm_mvp_core/27.TranslationDomain/TranslationSemanticTokenizer.cs:153).

But in [the batch builder](C:/Projects/llm_mvp_core/27.TranslationDomain/TranslationStructuredBatchBuilder.cs:94) the default ExactPair adds `|PAIR:id`, then tags from rejected may be added. Such a `example.SemanticSignature` no longer has to equal the prefix. In the Structural mode without additional tags the condition is kept. ProductHeldOutRunner really uses [Structural](C:/Projects/llm_mvp_core/27.TranslationDomain/TranslationProductHeldOutRunner.cs:125), but the concrete material of its launch is not read here. The alias cannot be declared present in all accepted sets.

There are also earlier consumers: exact-source, phrase-map and word-map return the answer **before kNN**. For observing an effect on the answer one must confirm that the request reached the memory. [The order](C:/Projects/llm_mvp_core/27.TranslationDomain/TranslationTrainedUnits.cs:264).

## What the saved proxy proves

[JS](<C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/replanning/possibleDifs/34-MICRO-KNN-ALIAS-TOPK-SOURCE-PROXY.mjs>) sets in advance identical full/prefix and four lessons. [JSON](<C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/replanning/possibleDifs/34-MICRO-KNN-ALIAS-TOPK-SOURCE-PROXY-RESULT.json>) contains bucket=8, top5=[A,A,B,B,C], there is no chosen admissible D; at a single record of each lesson bucket=4 and D is available.

This is a correct illustration of spending the limit on duplicates. The proxy does not compute real signatures, admission, the source law, early maps, the verifier or the final Flow. The first three RU_EN targets in it contain Cyrillic; their fitness as real training pairs is not proven. Therefore "D became visible in the JS" is not equal to "the translation improved after training".

For a future honest control there is another possibility: the common store is really shared between [six directions](C:/Projects/llm_mvp_core/27.TranslationDomain/TranslationMachine.cs:714). Right Spanish/Hebrew targets for their directions may be incompatible with EN_RU, which [requires Cyrillic without Latin](C:/Projects/llm_mvp_core/27.TranslationDomain/TranslationTrainedUnits.cs:924). Then the early records incompatible for the current request do not have to be erroneous training answers. The reachability of the common key, the similarity, the absence of early maps and an independent gold still must be established before the launch. This is a proposal, not a ready checked fixture.

## A small future discrimination

Fix one structured checkpoint, one query and four admissible lessons. In both variants the order, source/target, k, the laws, the maps and the verifier are identical. The only difference is a repeated addition of an identical key **inside one training call** or a list of distinct keys. Do not remove independent lessons globally by an identical text.

Capture the bucket before Take(5), the unique source/lesson evidences, the chosen target and the final answer of the Flow. Two controls: full≠prefix and a request correctly served by an early map. Check the preservation of the result after restore, if this stage is separately allowed. A change of the number of hits without an improvement of the final meaning is an absence of a shown quality gain, and not a success of training.

Do not mix this factor with a fix of the namespace of directions, FIFO/ranking or an increase of k. These differences are already described in [53](53-translation-composition-and-direction-consumers.md); here is an additional cause of spending the same limit. The interaction of the factors is important, but it cannot be attributed to one fix without a separate control.

Applicability: structured translation and memory learning. The neural C#500/ENRU500 does not read this store through its [research adapter](C:/Projects/llm_mvp_core/27.TranslationDomain/ResearchCheckpointEnRuAdapter.cs:25); a link with their free answers is not established. The frequency of the alias in the real corpus, the native final quality and a concrete checkpoint with such a state remain open. A new experiment is only described.
