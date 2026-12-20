# Q004 / P03-PRIMARY-01: a check of 3–4 November 2026

`attempt-0001` from `a27d3507373` is checked. A native step B is saved: A kept 2/4, B got worse 2/4→1/4, having lost E2. There are no new right answers. A repetition is not required.

| Row | Reference | Before A/B | After A | After B | Loss of the answer before A/B = after A | After B |
|---|---|---|---|---|---:|---:|
| T1, lesson 9−4 | + | + | + | + | 1.347864 | 1.117266 |
| T2, retention 4−9 | − | + | + | + | 2.428025 | 2.815772 |
| E1, examination 8−3 | + | − | − | U+FFFD | 3.050160 | 2.932496 |
| E2, examination 3−8 | − | − | − | U+FFFD | 2.547559 | 2.917466 |

Only T1 was presented: 22 tokens, 21 positions of prediction. The historical Trainer computes the average loss **over all 21 positions before the update**: 1.1465623. The message run.log:14 about the mask of the answer describes this call wrongly. The loss of the answer in the table is a separate measurement of the last position. The TRAIN panel T1/T2 does not mean two presented lessons.

A correction to report.md:32–34,149–155: the equality of one loss does not prove the identity of the states or a single factor. The consistency is supported by the code of the restoration, the common lesson, the fingerprints of the parameters, the named deltas and the identical starting panels. AdamW is deliberately fresh: step 0→1, decay 0; A zeroes the gradients, B calls BackwardLoss. The deltas 0/896 and 896/896 are a diagnostic observation. The deltas by themselves do not prove the correctness of the derivatives or an acquired skill; finite differences were not performed.

The final full weights, the moments, the RNG, the gradients, the logits and the generated token IDs are not saved. U+FFFD is the observed text; the exact token ID is unknown. The historical Trainer is confirmed by the fingerprint; the current one differs.

The historical counters of the host: 2 optimizer, 2 training forward, 1 backward, 16 generation, 16 scoring forward; these are counters after the calls and not an independent trace. New Train/Forward/Generate/native Load/build/tests: **0**.

The cost: metrics wall 1921.4518 ms; status wall 1964.8129 ms is a later count. CPU 1062.5 ms; the peak of RAM 58531840 bytes. build.log:18 reports 38.71 s; the boundaries of the 51 s from the old report are not confirmed.

The sources: [before](../attempt-0001/before.json), [arms](../attempt-0001/arms.json), [after](../attempt-0001/after.json), [metrics](../attempt-0001/metrics.json), [status](../attempt-0001/status.json), [run](../attempt-0001/run.log), [build](../attempt-0001/build.log), [the old report](../attempt-0001/report.md), [the addresses of the sources and the limits of the check](codex-evidence.json).

The diagnostic observation is kept. A native acceptance, a generalisation and 49/50 are not proved. The old files are kept; Q005 is assigned by the parent.
