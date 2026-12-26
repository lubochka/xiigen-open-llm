# XIIGEN — audit checkpoint 03

> A historical checkpoint prepared before the intermediate commit/push at the direct instruction of the owner. The phrases about unchanged branches refer to the moment of its preparation. The audit and the strengthening of the cards continue; this is not the final acceptance of the product.

Date of the task: 11 November 2026. Slice core: `009bf226174441fa0fbf0336e74ad2f2b7174d92`; planning: `04ae31e9232d7c8763bd393a36fc163ac2fd0149`. The work continues: concrete strengthenings of the cards were prepared; the summary report and the patch are still going through integration. There are no new .NET runs.

## Independently checked results

### 1. The narrow mending of the test census is confirmed

Three saved raw TRX were analysed with Python, including the match of names: reverse mutation 24 passed/36 failed; fix 45/15; restore 45/15, each time 60. Exactly 21 previously red checks became green, 15 stayed red, not a single former green one turned red. The current source of the corrected `TestSuiteBatchManifest` coincides with the saved fingerprint of the accepted repair.

The remainder did not disappear: 119 classes from the 15 failures still have no suitable explicit positive filter in the current `batches.tsv`. This is a static check of the current table, not a new C# discovery and not a promise that the present guard will return exactly 45/15.

### 2. «14 346» does not mean the whole executed set

An independent recount of the console and a matching of all names with the author's JSON confirmed **13 751 passed + 501 failed + 94 skipped = 14 346 registered results**. The log ends with `Test Run Aborted.`. Therefore 501 is a lower bound of the registered failures of the historical run; the completeness of discovery is unknown. The author has already added this caveat: it is kept as a completed correction of the report.

The full 22MB `full-suite.trx` could not be obtained; its own analysis is not claimed here. The available small raw TRX260/260 and 9/9 were analysed separately, without adding them to the main set. Subtracting 21 from 501 and calling 480 the current result is forbidden: these are different runs and areas.

### 3. A conflict of the new phrase planner with the subsequent admission was found

The current planner chooses the maximum of covered words, then the minimum of phrases. The calling code admits coverage≥85% **or** at least two phrases with coverage≥50%. An independent full enumeration on synthetic normalised inputs showed two counterexamples within the limit of 8 words:

| Input | Admissible former plan | Chosen new plan | Consequence |
|---|---|---|---|
|8 words, phrases`a1 a2`,`a5 a6`,`a2 a3 a4 a5 a6 a7`|4/8, 2 phrases, admitted|6/8, 1 phrase, refused|The larger coverage lost the admissible variant|
|6 words, phrases`a1 a2`,`a3 a4`,`a2 a3 a4 a5`|4/6, 2 phrases, admitted|4/6, 1 phrase, refused|The tie rule preferred the inadmissible variant|

This is a confirmation of incompatible criteria in the source, **not** a native run of tokenizer/trainer/facade and not a measurement of the quality of the final fallback. The repair must make the search consistent with the admission in force and keep the alternatives, not lower the threshold for the sake of a green test.

### 4. The clarification of the observation about empty epochs was reproduced personally

A Python replay of the exact loop of the fixed WC01 fixture gives updates by epoch `2,2,2,1,0,…,0`: 7 updates, 4 active epochs, 14 empty of 18. All 3975 parameters coincided exactly with the saved A snapshot, maximum difference 0.0. The number 11 comes from an unlawful identification of 7 updates with 7 epochs. The late note of benefit-filter already has a caveat about this difference; the new data clarify the number for the concrete fixture. The speed and usefulness of early-stop were not measured by this recomputation.

## Changes of descriptions already prepared

- Card 15: a concrete typed state of the active revision of the target, the sequence A→B1→B2→save/load→B3, exclusion of the historical A from choosing the current body, an honest migration of ambiguous old checkpoints and the disclosed budget 5batches/25readouts.
- Card 106: a receipt of the actual answer with request/direction/topic/receiver/state, the chosen producer in `TranslationMachine.InlineTranslationOrchestrator.RunAsync`, keeping the guard rejected≠verified and giving up the unproven equality rejected=source as a sign of substitution.
- Common evidence contract: exclusive ownership of the directory before Train, keeping uncommitted/interrupted attempts, a ban on overwrite, a separate measurement result and an external final runner result.
- Experiment cards: separate cold score and constant ceiling; input overlap separate from exact-pair overlap; a budget violation takes part in all final verdicts; negative-path is checked through the real host, not only through the function that composes the JSON.

A separate numerical counterexample for the loss was also recomputed: for logits `[0,-20]` the reported clipped loss≈16.118, the real cross-entropy≈20, the derivative of the clipped loss=0, while the p−y used≈−1. The repair concerns the consistency of the **reported loss function** with the correct gradient. The gradient should not be zeroed at the clipping boundary.

## What remains until the final package

1. Reconcile the exact conclusions of P48/P49/P50/P52/P58 with the current corrections and saved attempts.
2. Finish the targeted additions to the source cards of both repositories and check that the patch applies to the pinned bytes.
3. Carry out an independent cross-check of the summary report and of the concrete repairs.
4. Save the full package: audit, order of repair, changed cards, both patches, source fingerprints, reproducible recomputations and coverage limits.

Product files, published raw evidence and GitHub branches were not changed by this audit. The native acceptance of the proposed repairs remains future work, explicitly singled out in the plan.
