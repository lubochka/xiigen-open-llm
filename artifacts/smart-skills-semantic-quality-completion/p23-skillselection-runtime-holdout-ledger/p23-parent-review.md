# Parent review P23 - SkillSelection runtime holdout ledger

## Verdict

P23 is accepted as honest holdout-ledger gap evidence. No accepted runtime holdout rows were created, because the local candidates do not prove runtime readiness, source-family disjointness and pair-id disjointness against both compared checkpoints at the same time.

## What was checked

1. The accepted ledger is deliberately empty: `acceptedHoldoutRowCount=0`.
2. The gap ledger contains 36 rejected candidates with reasons.
3. The side-by-side comparison is not permitted and was not run.
4. P16E/P16E2 stay schema-only evidence; P21 has `sourceDisjointProven=false`; P22 has zero accepted rows.
5. P16B/P17C must not be renamed to holdout, because they are train-side/adaptive/candidate evidence or have no accepted runtime-ready proof.
6. The Common/candidate checkpoint files were not changed.
7. The focused P23 test passed; JSON/JSONL parse, UTF-8 scan, no-overclaim scan and model diff passed.

## Parent repair

The parent review corrected two quality issues of the P23 artifacts before acceptance:

- the human-facing next repair text was partly in English; the generator now writes a Russian line into the Markdown/evidence card;
- two analyzer warnings in the new P23 test were replaced with `Assert.DoesNotContain`.

After that the focused P23 test was rerun and the artifacts were generated anew.

## Not proven

- semantic quality;
- SkillSelection readiness;
- full API readiness;
- runtime promotion;
- common model update;
- trained-model readiness.

## Next step

P24 must create new redacted local SkillSelection runtime holdout rows from approved source families that are neither in the common checkpoint nor in the P17E candidate checkpoint. Every row must have a pair-id/source-family exclusion proof and a runtimeInvocationReady proof before any side-by-side comparison.
