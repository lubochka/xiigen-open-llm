# E-OPT-STEP: clarification of the saved result

20 October 2026. A document reading; this session did not start EOPT. [A raw](A/arm-result.json), [B raw](B/arm-result.json), [study](study.json) are kept without a change. Both arms COMPLETED/error=null, issued=completed=2; four step receipts with optimizerAfter1/2. A new TRAINv2 panel is absent; it is not to be added and the experiment is not to be repeated.

| Saved axis | A | B | Change |
|---|---:|---:|---|
| Train allocated bytes | 3 764 994 488 | 3 764 526 544 | −467 944, a local useful observation |
| Peak working set bytes | 840 916 992 | 1 045 463 040 | +204 546 048, a deterioration |
| GC0/1/2 | 193 / 19 / 13 | 189 / 14 / 10 | −4 / −5 / −3 |
| Changed adapter/base tensors | 16 / 0 | 16 / 0 | the update took place, the base was kept |
| Two DPO loss | .91264373 / .9189987 | .91264373 / .9189987 | different lessons, not before/after of one target |

The recorded final state hashes coincided. This is local evidence of the preservation of the recorded indicators, not a mastery of the own answers and not a universal equivalence. The time/CPU/peak of one fixed A→B do not establish a causal gain.

**A conflict of metadata:** the raw factor/measured_path/core_commit are inherited from the N62-R1 frozen-base comparison; they do not describe the requested EOPT. The current A/B texts show the first RNG step-number reader: ReadOptimizerStepForRandomState → AdamW.ReadPortableMetadata → RequireAllowedMetadata; the callback Capture in the bridge is nonzero, the other full Exports are kept. The source props separate Variant/local libraries. But the bSha256 of the three changed sources in the manifest remain APPLIED_AFTER_FACTOR_EDIT, without a post-edit hash. Therefore the current text/build chain is visible, but the exact historical B binary is not attested. An isolated causal gain of the edit must not be declared on the basis of a stale label. [Addressed source evidence](../../../../2026-10-20-63-883-evidence.md).

Raw/study/manifest are not corrected retroactively. LF-03 is also completed during the reading: its separate erratum keeps the first-token signal and the custody gap, a repetition is not assigned. The order source factor→manifest→build belongs to future IDs not executed yet. The next one in the current queue is No. 08 N63-INGRESS-LENGTH.
