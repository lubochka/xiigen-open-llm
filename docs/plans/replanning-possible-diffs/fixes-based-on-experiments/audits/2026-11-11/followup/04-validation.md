# Check of the documentary package

11 November 2026. Scope: the continuation of the audit and addressed descriptions, not runtime acceptance.

## Checks performed

- All 18 changed existing documents were compared with the pinned base blobs. Removing exactly the dated insertion restores every former file byte for byte. The 14 core cards/contracts, the one core plan and the three planning setups were checked separately.
- The numerical product calculations were performed with ordinary Python; the independent reviewer repeated them with a new output and got a byte-for-byte equal JSON. An additional guard forbids Python -O/-OO, under which assert would be disabled; an optimized invocation is rejected before output.
- The evidence calculations check 50 input blobs, parse three raw guard TRX files and recount console/ROW124. The portable variant has a required --core/--output and an exclusive output; a repeat onto an existing file is rejected. No historical raw was overwritten.
- The combined set of 58 inputs was obtained as 9+50−1; the metadata/meaning of each level of proof is described in the main report. After the late 109, the combined 24 cards/contracts were obtained as 11 former + 17 current − 4 overlaps. The repair-plan itself is counted separately.
- The independent review revealed and closed R1–R5 at the construction level: assert guard, concurrent delivery, authority receipts, PairId/import and the actual P49 row. The root separately read and accepted the reviewer's five insertions; the reviewer checked the root's 12 insertions and the final report.

- The late compare05caa against 0b2 revealed a new B01 helper without wiring. It was checked separately and kept; the two allocation receipts were recounted with the same strict comparator<. These are 2 more new inputs, 60 in total for the three calculations. The acceptance of another executor's nativerun27/29 is not passed off as our own run.

## Links and composition

28 new documents/insertions and 85 relative links (37 unique targets) were checked: missing targets 0. The new followup files and the preserved original documents were taken into account. 43 external links were checked syntactically; no separate live request to all external URLs was made by this procedure. The primary GitHub sources were obtained during the corresponding source check.

The link check applies to the new documents and the new insertions. Old links of the historical corpus, for example C:/Projects, are not rewritten by this work order and are not declared sound. The insertion of a new pointer is not passed off as a full audit of the whole large carrier.

## Publication

Every publication is built on top of a fresh branch head with a checked base blob. The branches are updated with an expected SHA and force=false. The parallel results d9fc/3fb, DRAFT6a/merge05caa and the new board 45cd22 are preserved. All 15 bases of the core files being changed were reconciled again at 45cd22 and matched the prepared bases. The prepared blob hashes are reconciled with the Git tree before the ref is updated; the result is read from the created commit SHA. These publication checks do not mean a build or native tests.

Intermediate commits: core 8322da46 and 0b2cca56; planning 405e7e5b. The planning checkpoint has already been read from the commit, with an exact match of all four files. The final core commit and the closing planning note are recorded after the commit is created; this document's own SHA, which did not yet exist, is not invented.

## Not performed

.NET/PowerShell build/test, the current discovery/full-suite, native product mutations, new scientific Train/Predict/Flow/Load, binary/LFS restoration. The main 22 MB TRX was not obtained and not parsed. Acceptance of these limits remains UNRUN, as stated in the plan.
