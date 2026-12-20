# WIKI-FEATURES-ONCE-01, a candidate: the features are built once per call of the training

In `42.ProjectWikiDomain/ProjectWikiRequestRoutingTrainableModel.cs`, in `Train` (lines 58–83), to assemble `prepared = rows.Select(row => (Row: row, Features: Featurize(row.Prompt))).ToArray()` before the loop of the epochs; inside an epoch to go over `prepared`, to take `var row = item.Row` and `var features = item.Features`. `LabelIndex` remains inside an epoch; `PredictIndex`, `Score`, the condition of the skip, the size of the update, the biases and the reader do not change; the cache is a local variable, it does not get into the snapshot.

The grounds: the fingerprint of the trained state, the number of features, of non-zero weights, the size of the snapshot and all four examination answers with their confidence matched bit for bit; 1 170 784 bytes fewer are allocated (−88.6%), the time −54.6%, the growth of the heap −88.7%.

The deteriorations: none are recorded; the processor time is below a step of the counter, the peak of the live memory of the cache is not measured separately. The details are in `report.ru.md`.
