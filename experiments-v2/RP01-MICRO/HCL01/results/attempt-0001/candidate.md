# The candidate is accepted: read the trained row using the history of the target cluster

The experiment "address the trained state inside the right cluster"
(`HIERARCHICAL-LOCAL-HISTORY-01`), 23 October 2026. The product code is not changed.
The candidate is recorded only in the result of this experiment; the common list of possible edits was not touched.

## What is proposed

In the file `34.Experiments/Experiments/E05HierarchicalPrediction.cs`, lines 125–147: store
the last observed local state for each cluster and feed into the model of the predicted
cluster the state of **the same** cluster and not the local number of the current token from another cluster's list.
Reset the history between independent sequences. The training of lines 108–123 remains
as before.

```csharp
// now: the number of the current token from another cluster is fed into the target model
int curLocal = tokenToLocal.GetValueOrDefault(curToken, 0);
var localPred = wb.Predict(curLocal);

// must become: the last observed state of the same target cluster is fed
lastObservedLocal[curCluster] = tokenToLocal.GetValueOrDefault(curToken, 0);
if (lastObservedLocal.TryGetValue(predCluster, out int targetLocal))
{
    var localPred = wb.Predict(targetLocal);
}
```

The choice of the next cluster, the selection of the subsequence, the formula of the counters, the resolution of ties,
the rollback and the semantic labels do not change.

## Why it is accepted

| Indicator on the 16 assigned queries after the training | The present reading | With the history of the target cluster |
|---|---:|---:|
| Right answers | 10 of 16 | **16 of 16** |
| Right intercluster ones | 6 of 12 | **12 of 12** |
| Answers that did not change with a renumbering of the members of the cluster | 4 of 16 | **16 of 16** |
| The direction "check → save", the canonical order | 0 of 6 | **6 of 6** |
| The direction "save → check", the rearranged order | 0 of 6 | **6 of 6** |

The trained tables in both arms matched by the fingerprint, so it is exactly the reading that gives the gain.
The present "10 of 16" is not a half of a skill: with a rearrangement of the members of the cluster the same sum
is kept, but other queries break, that is, half of the hits are a coincidence of the numbering.

## The deteriorations and the limits

- There is no gain in the expense: the allocations for the training matched byte for byte, the allocations for reading the panel
  are practically equal, the retained state is identical. Only a small dictionary of the history
  per cluster is added.
- The four heartbeat control queries do not tell the arms apart: there the source and the target are in one cluster.
- The clustering is set in advance; the external kMeans and the division of words into parts were not started. This is not
  a repetition of the complete hierarchical experiment and not a check of the neural part of RP01.
- The set is synthetic, on one topic: 7 events, 152 training tokens, 16 queries.
- The behaviour with a complete absence of the history of the target cluster is not investigated: the laboratory control
  never fired (0 of 128).

The raw files: `metrics.json`, `predictions.jsonl`, `verdict.json`; the full analysis is `report.md` next to it.
