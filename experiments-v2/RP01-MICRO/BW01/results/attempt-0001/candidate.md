# BPE-WEIGHTED-CHUNKS-01: a candidate: one list per unique chunk plus its multiplicity

In `01.Tokenizer/BpeTokenizer.cs`, in `Train`, instead of a list of tokens for every occurrence of a chunk introduce a representative for a unique original string: its identifiers, the multiplicity and the number of the first appearance, the comparison of strings is ordinal, the order is the first appearance. In `CountPairs` add the multiplicity instead of one at every neighbouring position of the representative; in `MergeAll` call the unchanged `MergeChunk` once per representative. The vocabulary, the merges, the choice of the maximum, the stop conditions, `Encode`, the saving and the loading do not change.

The grounds: on both profiles the fingerprint of the trained state and all examination outputs matched, 80.5% less was allocated, there are 89–92% fewer positions of pairs and 94% fewer calls of the merge.

The deteriorations: not recorded; on an almost unique corpus there may be no gain. The details are in `report.md`.
