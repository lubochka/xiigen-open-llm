# N-HEAD-01: the language head only over the scored rows: the result matched bit for bit, the gain is negligible

## What was changed

One factor. In arm A the language head is computed over all the rows, as in the original code. In arm B the full prefix, the attention and the normalisation are computed as before, and the head is applied only to the rows whose next tokens are scored by the answer mask; the choice of the rows is differentiable, the gradient returns to the original positions. The goal, the masks, the identifiers, the padding, the reference, the adapters, the optimizer, the generator of random numbers and the publication are as before. The observation of the logits and gradients is identical in the arms and is not a factor. The pinned state of the code is `ab583032562d6656de9dd5ca6fa0a325fd4b1f30`; 124 sources are copied with a check of each fingerprint.

## What it was checked on

The common trained start is `h512-dt-segmented/v1` (ready, the training is qualified); the preparation was not performed here: 0 common updates and readings. The data: two pinned rows, the fingerprint `91f9409b…`, the prompt 91 tokens, the answer 124, 33 scored rows. The budget of an arm: 2 preference updates, 8 training passes, 4 backward ones, 4 diagnostic readings, generations 0. The diagnostic reading goes with the full head in both arms, therefore the panel is comparable.

## A0/A1 against B0/B1 and the price of the training

| Indicator | A | B | B−A |
|---|---:|---:|---|
| Start A0/B0: weights of the adapters | set | **the same bit for bit** | 0 |
| Logits of the scored rows, 8 comparisons | — | **the same bit for bit** | maxAbs 0 |
| Gradients of the adapters before the step, 32 records | — | **the same bit for bit** | maxAbs 0 |
| Loss of step 1 / step 2 | 0.3575644 / 0.3298104 | the same | 0 |
| Reward margin of step 1 / step 2 | 1.1646881 / 1.2564831 | the same | 0 |
| Shift of the weights per step, L2 | 0.0023074 / 0.0016039 | the same | 0 |
| A1/B1: moments of the optimizer, step 2 | set | **the same bit for bit** | 0 |
| Final file of the weights, 47 899 519 bytes | set | **the same fingerprint** | 0 |
| **Allocated over the training, bytes** | 3 768 492 880 | 3 763 341 608 | **−5 151 272 (−0.14%)** |
| Processor time, ms | 31 296.9 | 31 390.6 | +93.8 (+0.3%) |
| Training time, ms | 34 925.9 | 39 406.1 | +4 480.2 (+12.8%) |
| Peak memory of the process, bytes | 1 190 719 488 | 1 017 573 376 | −173 146 112 |
| Garbage collections 0/1/2 | 223/16/10 | 224/16/10 | +1/0/0 |
| Choice of rows in B: passes / with a gradient / backward ones | — | 8 / 4 / 4 | rows 264 / 132 |
| Training panel before → after, right targets of 33 | 33 → 33 | 33 → 33 | 0 |
| Average loss of the answer before → after, D-T1 / D-T2 | 0.00016607 → 0.00016610 / 0.00016750 → 0.00016793 | the same | 0 |

## The gains and the deteriorations

There is one gain and it is measured: 5 151 272 bytes less are allocated (−0.14%), identically at both steps (−2 571 552 and −2 579 720). This is a success on the axis of the allocations, not more. The deteriorations next to it: the processor time is 0.3% larger, the training time is 12.8% larger, the average loss of the answer after the training grew slightly in both arms. I do not consider the difference in time a signal: the step of the optimizer, which performs provably identical work on gradients identical bit for bit, diverged by +621 and −271 ms: the own spread of the measurement is larger than the effect of the factor.

## The border and the candidate

The equivalence is proved strictly: the logits, the losses, the margins, the gradients, the final weights, the moments and the whole file of the weights matched, so the choice of rows is connected correctly and not one gradient is lost. The saving is negligible because of the construction of the model: with 124 tokens, 33 scored rows, 4 layers and a hidden size of 512 the head is only a few per cent of the work of an update. A candidate is not written out: there is no useful gain that would justify an edit of the product, and the axis of the time is not interpreted with one start per arm. The verdict: `NO_GAIN` by the time and the processor, `INCONCLUSIVE` for a large model or a long answer, where the share of the head is higher. The decision about the product remains up to the owner.

The raw data are here: [the comparison of the arms](comparison.json); for each arm `metrics.json`, `state.before.json`, `state.after.json`, `observations.json`, `gradients.json`, the checkpoints and the final weights; the logs of the environment and of the builds, the receipts of the arms. In the host: [the only factor](../../one-factor.diff), [the research](../../study.json), [the origin](../../source-manifest.json), [the dependencies](../../dependency-manifest.json).
