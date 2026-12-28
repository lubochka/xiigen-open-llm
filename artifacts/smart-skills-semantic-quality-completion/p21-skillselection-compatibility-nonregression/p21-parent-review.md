# P21 parent review

Verdict: `PASS_AS_COMPATIBILITY_GAP_EVIDENCE_PENDING_COMMIT`.

## What is accepted

P21 is accepted as side-by-side compatibility/non-regression evidence. It loaded the existing common checkpoint and the P17E candidate checkpoint into separate `SkillSelectionMachine` instances and ran one and the same set of 12 P16E-derived scenarios.

## What this proved

- Both checkpoints can be loaded separately.
- The scenarios can be run through `DecideFromTrainedState`.
- On this fixture the P17E candidate shows more matches with the expected skill than the existing common checkpoint.
- `models/skill-selection/skill-selection-v1` was not changed.

## What this did not prove

P21 does not prove a source-disjoint runtime eval for promotion, because the source of the scenarios, P16E, is itself marked as schema/evidence-only, not a production runtime evaluation. Therefore:

- `compatibility_pass=false`;
- `source_disjoint_proven=false`;
- `promotion_allowed=false`;
- semantic quality/readiness are not claimed.

## Parent review

The initial alarm was about possible mojibake in the P21 output. The Byte/codepoint scan showed that this was a channel-rendering artifact: the P21 files and the focused test contain no U+00D0/U+00D1/U+FFFD markers and no question-mark replacement runs. The focused test also checks all files of the P21 artifact directory.

## The next correct step

The next bounded slice must close not promotion but the source of the block: prepare or find a real source-disjoint runtime eval set for SkillSelection and rerun the side-by-side comparison on it. Until then, runtime/common promotion is forbidden.
