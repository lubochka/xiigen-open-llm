# Q007 / P06-PRIMARY-01: a check of 4 November 2026

Two original checkpoints were restored from the LFS of the commit `b6e688bf383`: the four CR bytes deleted in `187b54b8844` were returned. The process of the normalisation is unknown. The other 22 previous files of P0601 are not changed. PRIMARY was not repeated.

Historically, two real updates were performed: the optimizer 400→401 in each arm. The sources, the receipts and the final states agree: all 896 coordinates of LoRA and both sets of moments changed; 12 frozen arrays match S0. The final weights, moments, RNG and panels of A/B are identical. The formula counts the occupied cells of the vector, therefore a permutation of the signs with the same density does not change the multiplier. This confirms a narrow mechanism but not an acquisition of a skill and not an equality of the gradient arrays, which were not saved.

| Row | Section; gold | Before → after A/B | Gold NLL before → after |
|---|---|---|---|
| T1 | TRAIN; + | + → + | 1.3478643 → 1.3475094 |
| T2 | TRAIN; − | + → + | 2.4280250 → 2.4281518 |
| E1 | EXAM; + | − → − | 3.0501600 → 3.0517914 |
| E2 | EXAM; − | − → − | 2.5475590 → 2.5480332 |

Both arms keep 2/4: TRAIN 1/2, EXAM 1/2; acquired/lost answers 0. In the donor, only T1 is qualified. The NLL gets worse on T2/E1/E2, although three margins gold/other grow. The loss of the step 0.7162521 is measured **before** the update; the row-by-row unscaled loss from the saved pairs is 0.6931472. The accuracy of the answers, chosen>rejected and the improvement relative to the reference are different indicators. The current UnscaledLoss and its two consumers were checked against the sources, without a new training.

A fresh isolated reader loaded both states and compared all 16 arrays, four pairs of moments, step 401 and the RNG with the independently parsed originals. Seven negative cases distinguish a refusal of the format, the native guard and a separate full check. **The product import accepts empty and NaN moments**; the guard of the new reader rejects them before the application. The product was not corrected.

The first reader stopped after one Load because of an error in matching the v1/v2 keys; the refusal is saved. After a targeted correction: 9/9 cases, exit0; in total 1+18 load/parse calls out of 20. New Train/Step/Forward/Generate: 0. The answers of the model after the repeated load were not checked anew; the historical generated IDs, the full logits and the gradients are absent. Two logit controls of the derivative do not cover all the parameters.

| Measurement | Historical PRIMARY | Fresh technical check |
|---|---|---|
| Dose | 2 optimizer; 4 pairs; 16 F / 8 B | 0 updates |
| Reading | 16 generation +16 score +3 control F | Only state loaders |
| Wall | metrics 4.6551013 s; status 4.7366453 s | build 19.3523+18.2860 s; reader outer 0.8947+0.7212 s |
| CPU / peak | 1.9375 s /72 921 088 B | inside the reader 0.078125+0.140625 s /35 434 496 and 45 584 384 B |
| Build log | 114.97 s;48 warnings;0 errors | Both exit0;0 warnings/errors |

The 176 training-token presentations exclude the reference; 352 positions of all training Forward are derived from the code. Panel688/control66 are counted separately. A causal gain of the speed is not established.

[Evidence and the exact bytes](codex-evidence.json), [native002](native-result-002.json), [the saved refusal001](native-result-001.json), [the historical raw files](../attempt-0001/metrics.json), [the source step](../../src/P0601PreferenceStep.cs). The technical acceptance is narrow; the product transfer is HOLD.
