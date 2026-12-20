# WIKI-TAXONOMY-01, a candidate of a transfer: to give the new subjects of the domain their own training classes

The status: a candidate for a decision of Luba. The main code of the project is not changed by this experiment. The measured grounds are `report.md` and the raw data next to it.

## What exactly to correct

File: `42.ProjectWikiDomain/ProjectWikiRequestRoutingTrainableModel.cs`.

1. The list of the labels `Labels`: to add `SystemBoundaryMapperTraining` and `CrossStackBusinessFlowGraphTraining` **after** all fifteen existing labels. The order of the old labels is not to be changed: the indices 0–14 remain as before, the new ones get the coordinates 15 and 16.
2. The method `LabelIndex`: for a value absent from the list to return the explicit index of the label `NotProjectWiki` and not "the last by count" (`Labels.Length - 1`). Now these two variants match by accident, and after the addition of labels the old expression would begin to write unknown values into the coordinate of a new subject.
3. The decoder of the decision (a switch by the kind of the route): to add two branches with exact target units and required inputs: `system-boundary-mapper-unit` (the inputs: the signs of the project, the markers of routes and calls, the markers of data, the taxonomy of boundaries) and `cross-stack-business-flow-graph-unit` (the inputs: the map of the boundaries of the system, the markers of the client, the markers of the server interface, the markers of stored procedures, the markers of consumers of the interface).

Items 1–3 are one change. Only the labels without the branches of the decoder leave the mechanism incomplete: the class is learned, but the decision cannot name the target unit.

The forbidden variants of the same edit: to use the enumeration instead of the list of labels (`Enum.GetValues`), the ordinal numbers of the enumeration do not match the present order of the model; to rearrange the existing labels; to insert the new labels into the middle of the list.

## What this is grounded on

On six held-out rows: right choices 2 of 6 of the present logic against 4 of 6 of the candidate, erroneous ones 4 against 1. Two new subjects are unreachable for the present logic: all four of their rows get a confident "not our domain"; for the candidate three of four are right, one is postponed. The old positive subject is preserved.

The price: parameters of the state 570 → 935, the snapshot of the state 9 224 → 14 885 bytes, the allocations for the training transition +7 024 bytes, updates 3 → 7.

## What must be decided and checked **before** a transfer

1. **A regression of the negative control.** The request for a translation ("Translate a polite greeting into English.") goes off in the candidate into the new subject "a cross-level graph". On this slice this is one row of one; a separate experiment must show whether this is removed by an extension of the negative training examples and whether it is not a consequence of a too small set.
2. **The loading of old snapshots.** The reading of a saved state goes by position (`FromSnapshot`). Before a real integration a named matching of the labels at a loading must be checked separately: an old snapshot with fifteen coordinates must not silently get a new semantics. This experiment worked only with a fresh zero state and did **not** check a cold migration.
3. **The common product router.** `ProjectWikiTrainingOrchestrator` still calls a static choice of the route, therefore a local result does not prove that a trained snapshot is already used in the product.
4. **The generator of training and examination sets.** So that an ordinary evaluation notices the coverage of the new routes, they must be added to the generator; this is a separate subsequent volume, not a part of this change.

## The limits

The experiment measured one pair of starts on a small set of English paraphrases of commands. It did not measure a generalisation to other wordings and languages, the building of the graphs and boundaries themselves, neural training, publication, a restoration of the state and a stability of the gain in time. The sign of the permission of the publication is switched off in both arms; a transfer into the product remains a decision of Luba.
