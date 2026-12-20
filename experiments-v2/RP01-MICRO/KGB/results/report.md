# GRADB-LOCALITY-01: the order of going round the right gradient in a real preference update

The domain is the documentation of C# methods; the mechanism is q/v-LoRA and a preference update. The executor is the default model of the session.

**The execution is performed.** Both arms came out with the code 0, two real updates each. The previous attempt is preserved: it refused before the model because of the absence of a common start; its files are not touched and are recorded in the current issue, the number of the run is the previous one.

**The validity of the training: valid.** The common start is qualified: before a thousand steps both rows are wrong, after them exact; the arms retain both answers.

**The hypothesis is confirmed: an equivalence with a gain on the stretch itself.** The work of the stretch matched to the last operation, the final weights are identical bit for bit, the time of the stretch in B is 62% less.

## What was changed

The only factor is the order of the three nested loops of the right gradient. A goes round batch → inner index → column → row, B goes batch → row → inner index, taking the left number outside. The offsets, the array of the result and the accumulation of the gradient are as before; the meter is identical in both arms.

## What it was checked on and how the signal went

Two pinned lessons about the direction of a subtraction, one update per lesson. The chain: the common start → the policy and the frozen reference → the admission and the lease → the update → 16 trainable tensors → the reading of the panel.

## Facts and expenses

| What was compared | A | B | B−A / limit |
|---|---:|---:|---|
| Updates / calls of the stretch / multiplications with addition | 2 / 46 per step / 123 420 672 | 2 / 46 per step / 123 420 672 | the work matched to the operation |
| Time of a step, ms (lesson 1 / lesson 2) | 14 739.9 / 11 664.7 | 9 197.3 / 8 835.6 | −37.6% / −24.3%; causality is not established |
| Processor time of the steps, ms (in all) | 23 796.9 | 17 750.0 | −25.4% |
| Bytes allocated (the whole training) | 3 765 261 568 | 3 765 294 024 | +32 456 (+0.0009%) |
| **Nested time of the stretch, ms** | 558.9 / 570.5 | 209.1 / 224.4 | **−62.6% / −60.7%**; not to be added to the time of the step |
| Online loss of the lesson; reward margin | 0.3575644 / 0.3298104; 1.1646881 / 1.2564831 | the same values | not a held-out sample |
| Shift of the weights; final weights | 2.307378e−3 and 1.603898e−3 | the same values | the final weights matched bit for bit |
| Peak memory of the process | 1 552 293 888 | 965 988 352 | −586 305 536 |
| New answers / accuracy | 2 of 2 before and after | 2 of 2 before and after | there are no generations |

The carriers matched: the lengths 91/124/124, the fingerprints of the pairs are identical. The step of the optimizer is 0 → 2, there are 4 diagnostic readings per arm.

## The gains and the deteriorations

The gain: on the stretch itself, with a matching work and final weights identical bit for bit, the time fell by 349.8 and 346.1 ms (62.6% and 60.7%), twice.

The deteriorations next to it: B allocated 32 456 bytes more, a negligible share. A reservation in the other direction is more important: the whole step is shorter by 5 542.6 and 2 829.1 ms, while the stretch explains only about 350 ms and takes 3.8–4.9% of the step; the rest is not attributed to the factor: one start per arm. The peak memory of B is 586 MB lower, the cause is not established.

## The limit of the conclusion and the candidate

The updates are performed, but the answers of the panel did not change: both rows were exact and remained exact: a retention and not a growth of the quality. A held-out sample and generation were not measured. The gain is proved for this stretch on this topology. The candidate is in `candidate.md`, the product did not change.
