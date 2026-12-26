# Q010/P09: the restoration of the state and a comparison of the saved numbers

**ROOT_ACCEPTED_SAVED_EVIDENCE_AND_BYTE_REPAIR: 4 November 2026.** Root accepted the exact restoration of S1 and the comparison of the saved data. 10/131 are accepted, 121 remain. The main result of Q010 is published by root: core `7fd19eee3dbbe0f2b85756cdd420a75f754ad163`, planning `0cf7a4890fae3779c817163a3c73ed9fa4e9fd72`; the push and separate ls-remote ended with exit0. Q011 is not assigned and not begun yet.

The original is taken from the pointer of exactly P0901 in 239d7557f468044bc87de57340999ec3362755c3:320620 bytes/d4817625…7b1e78. The commit 187b54b8844 deleted two CR; the source of the normalisation is unknown. The other 21 previous files are kept. A static parse confirmed 16 finite arrays, 4 sets of moments, step400→404, the unchangeability of 12 arrays of the base and a change of 896/896 LoRA numbers. Root confirmed the published pointer, the LFS refetch and the live bytes; a checkout was not performed. This is neither a native Load nor a proof of the correctness of the derivatives.

Historically, 4SFT(T1,T2,T1,T2),20 Forward,4 Backward,8 generations were performed; the common donor of 400SFT is counted separately. The loss of each lesson is computed before the update over all 21 next-token positions and not the NLL of the answer. The change of the NLL below refers to the common training and not to the way of reading.

The saved full pass and the prefill of the empty cache matched: 21 504 pairs of Float32, 84 argmax, the difference 0. The accuracy is 2/4, TRAIN1/2, EXAM1/2; acquired/lost answers 0. The wrong T2/E1 are not a retained skill. On E1 the lead of the right sign over the opposite one (+/−) got worse: logP(gold)−logP(the opposite sign). This is not the lead over the strongest other token of the vocabulary; root independently compared all four values.

| Row | gold | Before → A/B/ordinary answer | NLL before → after | Lead of the right sign over the opposite one (+/−), before → after |
|---|---|---|---|---|
| T1 | + | + → + | 1.347864 → 1.327626 | 1.861236 → 1.890369 |
| T2 | - | + → + | 2.428025 → 2.403050 | -0.198426 → -0.172094 |
| E1 | + | - → - | 3.050160 → 3.049721 | -0.478857 → -0.496642 |
| E2 | - | - → - | 2.547559 → 2.526272 | 0.386183 → 0.403687 |

91 712 bytes is the difference of wide windows of the arms that include the preparation and the parse of the output; 22 928=the difference/4, not a constant cost of nativeForward. The medians of the calls are 7.0148→7.2893 ms. The cause of the differences in time is not established by one sequential run; the peak of the memory refers to the whole process.

| Resource of the historical attempt-0001 | A | B |
|---|---:|---:|
| Window of the arm: wall / CPU, ms |100.1104 /46.875|35.3144 /15.625|
| Allocated bytes |7 010 408|7 102 120|
| T1/T2/E1/E2: call, ms |6.4229 /65.4134 /6.0201 /7.6067|6.1371 /7.5121 /14.0804 /7.0665|
| Common process |wall2382.1586 ms;CPU1093.75 ms|peak71 245 824 bytes|
| Separate timers |status2525.5363 ms;outer run5.78 s|MSBuild95.36 s;outer build98.238 s|

The saved checker was started twice: the original package exit0; one substitution of a non-leading logit: exit2,NUMERICAL_PARITY/FULL_CACHE_LOGIT_MISMATCH. This is a JavaScript projection of the saved data and not a native check. New Train/Forward/Generate/Load/build/tests0.

The original 9 source-bindings matched producerbe1c9e56… and result239d7557…; the current Trainer/tokenizer/generator differ. The current CacheAwareForwardTests already contains a trained 7/7/7 but was not run here. The historical ordinary output used an object in memory and not a repeated load; its separate logits/IDs are absent. The zero adapters, a fresh native acceptance and the transfer remain UNRUN/NOT_MEASURED. The launcher does not enforce the printed deadlines.

[Commands, sources and limits](codex-evidence.json) · [checker](codex-check-saved.mjs) · [the original report](../attempt-0001/report.md) · [the correction of the resource boundary R28](../attempt-0001/report-corrections/r28/README.md).
