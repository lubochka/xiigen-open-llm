# LF-03: clarification of the saved result

20 October 2026. Only a reading of the saved [A raw](A/arm-result.json), [B raw](B/arm-result.json) and [study](study.json); this session did not start LF. Both COMPLETED/error=null, issued=completed=1, optimizerAfter1. Raw/report/study/manifest remain without a change; this document specifies the conclusions.

| Saved axis | A | B | Observation |
|---|---:|---:|---|
| Train allocated bytes | 1 848 491 176 | 1 847 844 360 | −646816, a local useful shift |
| Wall ms | 15270.2952 | 17178.4596 | +1908.1644 |
| CPU ms | 14406.25 | 15015.625 | +609.375 |
| Peak working set bytes | 830795776 | 787300352 | −43495424; the peak is measured |
| GC0/1/2 | 93/8/6 | 90/5/3 | −3/−3/−3 |
| Changed adapter/base tensors | 16/0 | 16/0 | the update took place, the base was kept |
| TRAIN-first-token NLL before→after | 6.814549566480718→6.814264388510441 | the same | a limited positive signal |
| First-token rank / predicted / exact | 221→221 / 589 / false | the same | the rank and the wrong first-token answer were kept |

Exactly four diagnostic forwards on A0/A1/B0/B1 read the last prompt logit against the first Encode(chosen)[0]. This is **not a full-response TRAINv2**: the full chosen sequence/mask, token/full-response exact and retention are not measured. The lesson f06-008: prompt75/chosen46/rejected43, T121/V629. The recorded final policy hashes A/B coincided. They do not prove a universal equivalence of the training or a mastery of a skill.

The current A/B Tensor diff is the external initialGradient.Data.ToArray()→initialGradient.Data, the protective TensorStorage.ToArray() is kept. The source gives a lower estimate payload4M=608872; the measured −646816 must not be declared in full a guaranteed effect of this line. One fixed A→B does not establish a causal wall/CPU/peak gain/regression; a change of the sign of the time by itself does not prove the cause either.

**Custody gap:** the manifest armSources.Core/Tensor.cs.bSha256 remains APPLIED_AFTER_FACTOR_EDIT; the manifest bridge hash d0035590… diverges from the current eb765f3a… after the addition of the diagnostics. The current source and the Variant A/B build chain are traced; the exact connection of the post-edit source with the executed historical binary is not confirmed. In the saved logs there are Build succeeded/0errors and BOTH_ARMS_DONE: these are logs of others, not our build. The raw factor/measured_path correctly give Tensor.Backward, and the limitation «нулевойLoRA» ("zero LoRA") is outdated relative to the 16 changed adapters.

[The primary paths/lines and the full scope](../../../../2026-10-20-63-883-evidence.md). Do not correct the raw files retroactively and do not repeat LF to remove the custody/diagnostic gap. Do not add a new panel. The next one not completed is No. 08 N63-INGRESS-LENGTH.

