# The candidate is rejected: a reuse of the norm of the query in a search over the graph of neighbours

The experiment "HNSW-QUERY-NORM-REUSE-01", the run `run01`, 23 October 2026.
The product code is not changed.

## What was proposed

In the file `06.VectorSearch/HnswIndex.cs` three methods of going round the graph, the greedy
descent `GreedySearch`, the search of a layer `SearchLayer` and the choice of neighbours
`SelectNeighbours`, compute the sum of the squares of the query once per call and
pass it ready into the calculation of the cosine; five places of comparison inside them
go over to this calculation. The scalar product, the norm of the stored vector,
the single precision, the threshold of a small denominator and the order of the candidates remain
as before.

## Why it is rejected

The training in the comparison is valid, and the memory of the two arms matched exactly:
the fingerprint of the saved index is one and the same, all twenty four answers
matched character by character together with the bits of the confidence and the evidence, the description
of the model matched in all meaningful fields. But there is no gain on the measured axis.

| Indicator of the main panel | Original calculation | With the reuse |
|---|---:|---:|
| Complete training, milliseconds | 3.1809 | 3.9071 (+22.83 %) |
| Allocated over the training, bytes | 590 816 | 590 872 (+56) |
| Constructions of the sum of the squares of the query | 56 | 14 (−75 %) |

The removed arithmetic is real and counted exactly: forty two constructions of the norm
and two thousand six hundred and eighty eight added elements. But on a graph of
eight nodes this drowns: the training takes about three milliseconds, of which
the main part is the training of the vocabulary that splits words, and not going round the graph.

The measured difference must not be attributed to the change. The first insertion of each
training does not make a single comparison, that is, the change does not concern it
at all, and it too turned out to be slower by the same approximately twenty
per cent. The warm panel gave the opposite sign: there the arm with
the change was faster, by 17.7 milliseconds. The difference is explained by the spread between
runs.

The small deterioration in memory is explained completely: plus eight bytes per
each call of the choice of neighbours, because the closure captures one field
more.

## What this does not close

A graph of eight nodes does not include the reverse pruning of the links and simultaneous
access. On a large index, where there are many more comparisons per one construction of the norm,
the ratio can be different: for this
a separate experiment at another size is needed and not a repetition of this one.

The raw files: `results/A`, `results/B`, the summary `results/metrics.json`, the origin
`results/provenance.json`.
