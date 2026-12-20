# The candidate is accepted: the set of pairs of words of the request is assembled once per answer

The experiment "one set of pairs of words of the request at a reading of the trained memory of parts of speech"
(`POS-QUERY-SET-ONCE-01`), 23 October 2026. The product code is not changed.

## What is proposed

In the file `12.SemanticCompiler/Translation/PatternClassifier.cs`: in the method `Predict`, right after
the check for an empty memory, to build the set of pairs of adjacent labels of the request once and to pass it into
the comparison; in the closed method `SequenceDistance` to make the ready set the first argument and to remove
only the repeated assembly of the set of the request.

```csharp
var queryBigrams = new HashSet<(int, int)>();
for (int i = 0; i < posSequence.Length - 1; i++) queryBigrams.Add((posSequence[i], posSequence[i + 1]));
return _train.OrderBy(t => SequenceDistance(queryBigrams, t.PosSeq)) /* further without changes */;
...
private static double SequenceDistance(HashSet<(int, int)> bigramsA, int[] b)
```

Nothing more: the assembly of the set of a row of the memory, the intersection, the union, the rule `union == 0 ? 0`,
the order of the enumeration, the stability at equal distances, three neighbours and the vote are the former ones.

## Why it is accepted

There is one request for the whole answer, and 128 rows of the memory, therefore the original reader assembled one and the same
set anew 128 times per answer.

| Indicator | The present reader | With the prepared set |
|---|---:|---:|
| Allocated by a panel of 32 readings of the trained memory, bytes | 3 050 752 | **1 799 040 (−41.0 %)** |
| Assemblies of the set of the request per panel | 4 096 | **32** |
| Right answers of 32 | 28 | 28 |
| Divergences of the answers between the arms | — | **0 of 64** |

The trained memory of the two arms matched completely (0 → 128 rows, the same order and fingerprint),
therefore it is exactly the reading that gives the gain. Exactly 308 bytes are saved for each assembly of the set
not made; the saving per answer equals (the number of rows of the memory − 1) × 308 bytes.

## The deteriorations and the limits

- The quality does not change: the difference of the growths between the arms is 0. For a factor of the cost this is expected.
- The growth of the quality of the training itself (11 → 28 of 32) rests on literal repetitions: 26 of 32
  examination rows are in the training; on the six unfamiliar rows 2 of 6 both before and after.
- The gain in time (20.5 → 16.1 ms) is obtained by one pair of runs in a fixed order;
  a stable speed-up is not proved. The processor time differs by one step of the counter.
- 128 rows of the memory and short sequences are checked; a large memory, long sentences
  and a simultaneous access were not checked.

The raw files: `arms.json`, `per-row.json`, `costs.json`; the full analysis is `report.md` in this directory.
