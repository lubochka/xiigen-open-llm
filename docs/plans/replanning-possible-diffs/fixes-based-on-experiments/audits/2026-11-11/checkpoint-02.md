# XIIGEN — transfer audit, checkpoint 02

> A historical checkpoint prepared before the intermediate commit/push at the direct instruction of the owner. The phrases about unchanged branches refer to the moment of its preparation. The audit and the strengthening of the cards continue; this is not the final acceptance of the product.

Continuation of checkpoint 01. Pinned core: 009bf226174441fa0fbf0336e74ad2f2b7174d92; planning: 04ae31e9232d7c8763bd393a36fc163ac2fd0149. Status: the audit continues, product acceptance is not claimed.

## New confirmation: seven updates are not equal to seven epochs

The FIX-WC materials published the conclusion «11 empty epochs of 18». It was obtained by subtracting 7 weight edits from 18 epochs. But one epoch presents 8 lessons and can contain several edits.

An independent reproduction of the deterministic Train loop on the pinned WC01 fixture gave:

| Epoch | Weight updates |
|---|---:|
| 1 | 2 |
| 2 | 2 |
| 3 | 2 |
| 4 | 1 |
| 5–18 | 0 in each |

In total 7 updates, 4 epochs with updates, 14 empty ones. The final 3975 parameters coincided exactly with the published after-snapshot; maximum difference 0.0. This is a source-equivalent Python replay, NOT nativeC# and not a measurement of time savings. `recompute_wiki_epoch_ledger.py` and `wiki_epoch_recomputation.json` are included. Before changing the training, a native ledger by epoch and a comparison of the A/B state are needed; 18 must not simply be replaced by 4 on the basis of one fixture.

## P52: the baseline error remains

The current writer and the saved P5201 attempt-0002 call the cold result 0/4 «the limit of the constant answer». The panel has two different gold strings, each occurring twice: the best single answer for all four cases gives 2/4. The correctness of the product answers 4/4→4/4 and the improvement of the address 1/4→3/4 are separate results; correcting the denominator does not cancel them.

A repair of the writer and a dated correction to the old raw are needed, without rewriting history. The corrected P58 does not close P52. The detailed independent reconciliation of sources and the preparation of card edits continue.

## What was removed from the list of new faults

- P48 finite-verdict already takes NaN/+Infinity/−Infinity in both arms into account and has negative controls. The old literal-valid finding is not repeated.
- The writers of P48/P49 already use ExperimentEvidenceSink. The preservation of the whole attempt and of the runner's external files is checked separately.
- P49 explicitly distinguishes the warm/cold overlap and the full preparation cost. What should be checked is the moment the terminal status is published, not demanding again, as missing, fields that already exist.

## Check of coverage and environment

- 124 unique work anchors were independently extracted from the current registry; duplicates: 0.
- 131 unique Q rows were independently extracted from the experiment index. This is an inventory, not 131 scientific PASSes and not 124 native acceptances.
- In the available system and working directories the executables dotnet/pwsh were not found. Native runs of this audit: 0. The working recomputation of the saved artefacts and the sourceSHA control continue.
- The large saved TRX of the full run and the TRX of the inventory guard repair are being loaded for an independent count of outcomes. Until the parsing, no new numbers of the full set are declared.

## The next part to be saved

Targeted repairs: preservation of evidence; P52/P58 and terminal status; active target revision and correction provenance; clipped loss; wiki mutation/epochs; the resource limit of P54; carrying these requirements over into concrete neighbouring cards. The final package will contain a separate plan, exact corrections, patches and the limits of each conclusion.
