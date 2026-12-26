# Independent check of the experimental addition

Checker: `/root/transfer_audit`; 12 November 2026. A check of documents and sources, without a native run and without edits to another author's package.

Read: `codex-post-admission-experiment-review.md`, `codex-post-admission-experiments.py`, the manifest and three new insertions in planning. The script was run on the pinned inputs into a new file `experiment-audit/peer-transfer-experiment-recheck.json`. On the variant with 29 inputs, the JSON result exactly matched the author's published local result.

Confirmed: P48: 12/16 for both arms, three gains and three losses; P49: the named gain B is a known new-TRAIN pair; P52: cold 0/4, constant ceiling 2/4, answer 4/4 in both arms with tense 1/4→3/4; P58: in all three arms 1/1 on the corrected row e1, 0/7 on the other literal sources. The seven rows are not qualified as independent source families; the future alias-ledger is not presented as an executed check.

The training-bearing Facts and helper calls were personally reviewed. In addition, three producer helpers on the same core f089a7d were read:

- `27.TranslationDomain/TranslationStructuredBatchBuilder.cs`, blob `e0f8fb71e1c53059a225ab2562a789222266c463`: three `examples.Add` per pair, lines 146/164/176.
- `experiments-v2/RP01-MICRO/P5801/src/CorrectiveLessonCounterExampleArms.cs`, blob `82e37c8bf2ae126b8d466e4e8593f82297a4c508`: passes one corrective pair to the shared builder.
- `experiments-v2/RP01-MICRO/P5201/src/RejectedAnnotationAddressArms.cs`, blob `9b450ae67bac8e2b94409cf52b6c4d66d7564501`: changes the annotation field, keeping the number of pairs.

Thus, 261 Unit lesson calls /104 direct output reads for the full P58 class and 36/28 for P52 are confirmed under an explicitly stated condition: each present Fact once, full successful execution, without retries. This is not the sum of the historical process, not native discovery, not the number of unique training pairs and not a measurement of the full process expense. These limits are kept in the report.

The original prefix and the new SHA256 of the three planning files were checked: all original bytes are kept. No substantive objection requiring the publication to stop was found. The only reproducibility clarification was handed to the author: the three helpers must be included in the manifest, otherwise a change of only the producer would not be detected by the script with unchanged test files. The files and SHAs were handed to the author; this note records the reviewed version and does not claim a repeat performed after its future changes.

## Addition of 12 November 2026: repeated check of v2

The remark about the incomplete binding of the multipliers is resolved. The new function `pinned_cardinalities` was read; the three helpers are present in the manifest with the same Git blob SHAs that the checker had independently read earlier. All 32 inputs were checked in the repeat. The multipliers are now derived from the pinned successful paths: 3 Unit examples per pair; P58 setup 8×3=24, correction 1×3=3, in total 27 per arm; P52 2×3=6 per arm. The form check is limited to these sources and is not presented as C# execution or a count of all nested runtime operations.

Executed: `python3 codex-post-admission-experiments.py --core core --output peer-transfer-experiment-recheck-v2.json` from the experiment-audit directory. The new file was created separately. It matched `codex-post-admission-recomputed-v2.json` byte for byte; the sums stayed P58 261/104 and P52 36/28. The historical local v1 `codex-post-admission-recomputed.json` matches the first independent peer output byte for byte: the former result is kept.

P58 now explicitly uses `other_literal_source_*` and `partition_rule`: a split only by literal `Source` relative to one corrective row. The absence of normalized aliases, identical model keys or related source families is not derived from it. Thus the former inaccuracy of the name is not carried into the final conclusion. Acceptance of the alias-ledger stays in the future; no new native experiments were run.

Result of the limited repeated review: the remark about the three producer pins is closed, the former caveats are kept, and no new obstacles to the publication of this documentary package were found. The planning files were not changed by the checker.
