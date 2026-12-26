# Continuation of the audit: checkpoint of reproducible calculations

11 November 2026. Status: **DRAFT, the calculations are finished; the targeted additions to the cards are still being prepared**.

This is a continuation of `codex-followup-01-scope.md`, published by commit `8322da463bf3b40bb07f0cb6f4cfc025abbdde11`. During the check, the previous session published the result F01–F13 in core `d9fc526b61a11312baefef5b1246064552bc4c85` and the planning strengthenings `3fb0519e4a37e72bcf65b4dde85bab154d23511f`. These changes are kept and used as the ground of the continuation. The former temporary wording «the list of 13 is not yet published» no longer describes the current branch.

## What has already been reproduced

The inputs are pinned at core `55cfd9d00bbebdeae04da7c505b84d0b1cb9b747`; nine files were reconciled by Git blob SHA1 and SHA256. After the calculation they did not change. The later publication d9fc changed only documents, not these inputs.

| Check | Fresh result | Strength of evidence |
|---|---|---|
| P54, F01/B01 | Both cases lose the admissible alternative in the current single-variant DP. The proposed DP with categories of the number of spans 0/1/≥2 coincided with an independent full enumeration on 33 866 graphs for lengths 1–5; 0 discrepancies. | A synthetic normalised model, without C# tokenizer/facade and without a memory measurement. |
| Wiki, F11/B02 | Updates by epoch `[2,2,2,1,0,…,0]`: 7 updates, 4 active and 14 empty epochs. All 3 975 double parameters coincided with the archive bit for bit. | A repeat of the method of the former analytical replay on checked source bytes; not a new native Train. |
| P49, F07 | Warm+new: input overlap 4/4 and pair overlap 4/4. New-only: input overlap 3/4, pair overlap 2/4; one familiar input with a new target and only one new input. | Independent classification of the rows of the frozen panel. |
| P52, F06/B03 | Ceiling by answer 2/4, by tense 2/4. In the actually saved attempt-0002 the field `предел_постоянного_ответа.верных_ответов` (the limit of a constant answer . correct answers) equals 0. | Recomputation of the gold and reading of the saved JSON, without new model calls. |
| Loss, F10/B04 | With logits `[0,-20]` the clipped loss 16.11809565 has a numerical derivative of 0; CE 20.00000000 and the implemented gradient about −1. | Independent scalar check of the formula. |

## How to repeat

In a checkout where the source files match the [manifest](source-manifest.json), run:

```bash
python docs/plans/replanning-possible-diffs/fixes-based-on-experiments/audits/2026-11-11/followup/recompute_product_measurements.py --core . --output /tmp/xiigen-audit-followup-new-result.json
```

The output path must not exist yet. The script checks the source blobs before the calculation, reconciles the bytes again after it and creates the result without overwriting. If the sources have changed, it refuses on the SHA instead of attributing the old conclusion to the new version. The published [result](product-recomputation.json) is not a place for the next run.

The audit environment has no .NET SDK and no PowerShell. New native runs, production model calls and scientific experiments: **0**. The proposed product repairs are not implemented by this save. The next publication will add the completed evidence review, the F/B map, exact acceptance criteria and the changes of the working cards.
