# Q63 / WT: what exactly was corrected in 05e05f2 and what has not yet been transferred

Source: the files `lubochka/llm_mvp_core@2227b2c99215c0b198101f8387eb216acafa6ce4` and the full commit `05e05f2bb6698e5b70fa896639716235243d1e9a` (8 changed files) were obtained again. There are no new runs.

**Conclusion: 05e05f2 corrected the selection list of the training scenario in the assistant, not the Labels of the trainable model. The two parts must not be closed with one status.**

## What is kept as done

In `05e05f2` the only changed product `.cs` is `15.OrchestratorModel/Logical/LogicalOrchestratorAssistant.cs`: +4 lines, of them two enum lines and two comments. In `IsProjectWikiTrainingRoute` the following were added:

- `SystemBoundaryMapperTraining`;
- `CrossStackBusinessFlowGraphTraining`.

These values are present in the current source now as well, lines 1392–1407 (the two values themselves on 1396 and 1398). The number of **training kinds in this predicate** went 11→13. This is not the size of the learned label space.

The ordinary chain is kept: `LogicalOrchestratorAssistant.PrepareRunRequest:794–805` calls the **static** `ProjectWikiRequestRouterUnit.Route`; that one recognizes both targets from the text (`ProjectWikiRequestRouterUnit.cs:61–65`); the corrected predicate selects `ProjectWikiTrainingFlowAdapter` instead of the adaptive scenario. `ProjectWikiTrainingOrchestrator.cs:205–223` contains calls of the two real handlers `RunOneBatchAsync`.

In the same commit two tests of the ordinary `CreateDefault → RunAsync` and the saved TRX were added. The commit itself writes explicitly: "The publication admission of the trainable wiki router is not affected: the trainable model was not changed". This agrees with the diff. The two predicate lines must not be added again or assigned as not done.

## What remains in the trainable classifier

The `42.ProjectWikiDomain/ProjectWikiRequestRoutingTrainableModel.cs` obtained again at `2227b2c...` contains exactly **15** names of `Labels` on lines 25–42. Neither `SystemBoundaryMapperTraining` nor `CrossStackBusinessFlowGraphTraining` is there.

- `Train:59–72` creates the weights from `Labels.Length` and takes `expected=LabelIndex(row.ExpectedRouteKind)`.
- `LabelIndex:472–475` maps an unknown enum to `Labels.Length-1`, that is, to the current `NotProjectWiki`.
- `DecideOrDefer:274–291` does not have the two corresponding decoding branches.
- `FromSnapshot:103–110` accepts vectors through `NormalizeVector` without checking the named list `snapshot.Labels`; `NormalizeVector:622+` fits the vector to the current `Labels.Length`.
- `ToSnapshot:121–145` keeps the current 15 names.

Therefore the WT transfer **15→17**, the explicit definition of the index `NotProjectWiki`, the decoding of the new classes and the addressed compatibility of the old snapshot are **not done** yet. Successful delivery through the static assistant does not replace them. The migration must not be removed from the plan under the claim "two Wiki classes are already corrected".

## How to update card 14 carefully

On pinned-current `14-wiki-routing-taxonomy.md`:

- lines 10–14 correctly keep 15 outputs and the held admission;
- lines 17–19 are outdated: they still say that the two targets are missing in `IsProjectWikiTrainingRoute`;
- §2, lines 118–130, correctly assigns the compatible changes of Labels/LabelIndex/decoder/FromSnapshot/ToSnapshot **for a separate permitted WT transfer**;
- line 26 and the current status forbid enabling a checkpoint that has not passed the gate; 05e05f2 did not change this.

Replace only the outdated paragraph about the ordinary entry with the executed chain with `05e05f2`, then state explicitly: "This repair changed the classification of the training scenario 11→13 in the assistant. The output space of the trainable model stays 15; the WT15→17 transfer and the snapshot migration stay a separate untransferred part with the current publication restriction".

**Do not assign a new common run or retraining.** For the current documentary clarification the diff that was read and the fresh source are enough. When WT is separately admitted to work, its already recorded minimal transfer must include the 15→17 named-coordinate migration; the current gate is kept, the old snapshot is not automatically declared admitted. This is not a repeated proof of WT.

## Recommended wording for the report

> The two Wiki targets are already restored in the ordinary static choice of the training scenario (`05e05f2`); we do not repeat this work. The trainable Wiki classifier still has 15 outputs. Therefore the extension to 17 and the compatibility of snapshots stay a separate unfinished transfer; the former restriction on the WT admission is kept.

The short "two Wiki directions corrected" from the former four-week §01 is acceptable only with this clarification; "two learned labels corrected" would be wrong.
