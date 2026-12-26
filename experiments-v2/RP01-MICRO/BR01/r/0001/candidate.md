# A candidate: the count of pairs by the number of executable replacements

**The axis and the profile of the gain.** The compression on the profile lambda: 12 → 9 tokens (−25 %); the training corpus 27 → 23 against 27 → 24 (−1 token). The reverse parse is exact.

**All regressions next to it.** The profile comment 9 → 9 against 9 → 5 (+4 tokens); the whole panel EXAM 21 against 20 (+1 token). The neutral row is without changes. The allocation of memory and the garbage collections are the same.

**The original method.** `01.Tokenizer/BpeTokenizer.cs::CountPairs` (commit `883496bc…`): every neighbouring position increases the counter, so a series of L identical tokens gives L−1, although `MergeChunk` with the step `i += 2` will execute only floor(L/2).

**The exact change.** The counter `selfEdges` inside a chunk: a pair with identical identifiers is credited on every odd occurrence in a row, otherwise the counter is reset. Other pairs are not affected.

**The limitation.** It is measured only with a vocabulary of 257 and one merge. The benefit with vocab320, the influence on the KNN chain and on the accuracy were not checked.

**The decision about a transfer to the product is made by Luba.** There is no automatic transfer.
