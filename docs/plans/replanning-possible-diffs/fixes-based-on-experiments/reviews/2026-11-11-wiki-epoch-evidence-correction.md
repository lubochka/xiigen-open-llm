# Correction to the conclusion about the empty epochs of Wiki — 11 November 2026

The core slice `009bf226174441fa0fbf0336e74ad2f2b7174d92`. The addressed carriers: `docs/plans/replanning-possible-diffs/claude-transfer-benefit-filter-2026-11-10.md:537–589`, `artifacts/fbe/FIX-WC/attempt-0001/mutation-table.md:69–84`, `claim-boundaries.md:51–54`, [card 33](../33-wiki-training-feature-reuse.md). The original documents/raw results are kept; the big benefit filter is not declared here as read in full.

## What is established and what is specified

The archived native mutation 18→17 left the parameters and the internal readouts the former ones; only the comparison of the snapshot bytes failed, because EpochCount is kept in the metadata. This is a useful observation, but it does not measure the number of epochs with updates. In the benefit filter first the conclusion "seven corrections → epochs 8–18 are empty" was made, and then it was rightly recorded that a correction of the weights and an epoch are not the same. These two wordings have to be read with the present correction.

A new source-equivalent Python replay of the exact eight-row WC01 fixture by the current deterministic Train gave updates_by_epoch=[2,2,2,1,0,0,0,0,0,0,0,0,0,0,0,0,0,0]. In total 7 corrections, 4 epochs with corrections and 14 without. All 3975 parameters coincided with the archived after-snapshot by double bit patterns, including the signs of zeros. SHA256 fixture: `e684017bcf44cb96c2951e2a49926d08cc9a869f38e5f229bedcda8cc23f8210`; snapshot: `4950d3a7fedca6ca0f1709e3162cdd4aa934e02cf42e1300ad5cafdc773bde2c`; model source: `0da0243648fcbc2e9803017887bfcd9fee3d2e2af76222806416d01e495caf47`.

This is **a new analytical replay, not a native C# run**, not a resource measurement and not a common proof of the sufficiency of 4 epochs. In the current product Featurize is already moved before the loop (`Train:65`), therefore the empty epochs repeat scoring/prediction, and do not extract the features anew.

## What is required from the future research

- To separate the number of Train, epochs, presentations, calls of the optimizer and actual updates. A native updates_by_epoch is needed; the total sum 7 does not replace it.
- To compare separately the parameters, the answers and the snapshot metadata. Different whole-file hashes with identical parameters do not prove a change of a skill.
- To check the common stop criterion after a full epoch without changes on an unchanged corpus/order/features. For this panel the fifth, the first empty epoch has to be executed, in order to learn about the convergence; 4 or 7 must not be hardcoded in advance.
- Not to accept skipped nonnumeric scores as a lawful error-free convergence. Any skip/rejection counter has its own cause.
- For ascribing a gain, to measure the native Train on coinciding inputs/windows and to keep all deteriorations; the old percentages of feature reuse are not added up with the supposed saving of scoring.

Neither the 18→17 mutation nor this replay allow the epochs inside FIX-WC to be changed: this is a separate candidate with its own factor and proof. A reduction of the costs can be a useful success with an unchanged result; its size is unknown so far.
