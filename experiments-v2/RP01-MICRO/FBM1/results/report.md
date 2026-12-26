# FROZEN-BROADCAST-MAP-01: do not store the reverse mapping of indices in a frozen multiplication

The domain: the documentation of C#. The executor: the default model of the session (Claude Opus 5 in Claude Code).
The checker: a separate independent check was not performed; everything below is a self-check against the saved raw files.
The status: execution_status `COMPLETED`; learning_validity `VALID_FOR_NAMED_UNIT`; hypothesis_status `SUPPORTED_FOR_NAMED_METRIC` (the axis is the allocated bytes of one real preference update).

The source of the code: commit `883496bca18113bf37e0afe683c75b05a0075048`. The common trained start: the family `h512-postfix-one/v1`, `learning_qualified=true`, optimizerStep 1000, the acquired row `simulation-csharp-doc-f06-008`.
The raw files: `A/metrics.json`, `B/metrics.json`, `A/state.before.json`, `A/state.after.json`, `B/state.before.json`, `B/state.after.json`, `comparison.json`, `study.json`, `../source-manifest.json`, `../dependency-manifest.json`, `../preparation-notes.json`, `common/preparation.json`.

## What was changed

One branch of one method: `00.TensorCore/Core/TensorOps.cs::MultiplyBroadcast(Tensor, Tensor, CancellationToken)`.

- **Arm A** (the source): the array of the reverse mapping `mappedBIndices = new int[data.Length]` is always created, even when both sides are frozen and there will be no backward pass.
- **Arm B** (the factor): with `!a.RequiresGrad && !b.RequiresGrad` the method computes the same product and returns before this array is created.

Identical are: the coordinate algorithm `FlatToIndices` and all its allocations, the same arithmetic of the multiplication and the alignment to the right edge, the frequency of the check of the cancellation, the branch with the gradient and its backward pass, the protective copy inside the constructor of the tensor, `Tensor`/`TensorShape`, the masks, the trainer of preferences, the model, the reference, the q/v-LoRA adapters, the optimizer, the generator of random numbers and the publication. The trainable unit is the former Student q/v-LoRA (16 trainable tensors of the adapters, 53 248 values). The entry observer of the calls is added to the common copy of the core and is called identically in both arms; it counts once per call and allocates nothing.

## What it was checked on

One pinned simulation pair `simulation-csharp-doc-f06-008` (the postfix increment), the carrier is the checked `ChosenIds[0..121)`, 75 tokens of the request, 46 evaluated positions of the answer, the digest of the carrier `f7083c1c…`. The starting state of both arms is the common S0 after a one-time preparation (the fingerprint of the values of the adapters `75a2e4e5…`); both sides received one and the same carrier and an independent frozen reference B0.

The actual expenses:

| Stage | updates | training forward | backward | readout forward |
|---|---:|---:|---:|---:|
| One-time producer (paid for separately, card number 37) | 1000 | 1000 | 1000 | 2 |
| Arm A | 1 | 4 | 2 | 2 |
| Arm B | 1 | 4 | 2 | 2 |

Generations: 0, calls of external models: 0, common updates inside the consumer: 0, common readings inside the consumer: 0.

## What came out

| Indicator | A0 | A1 | B0 | B1 | ΔA / ΔB / difference |
|---|---:|---:|---:|---:|---|
| DIAG_TRAIN_PANEL: the average NLL of the target | 1.3250273e-05 | 1.3182895e-05 | 1.3250273e-05 | 1.3182895e-05 | −6.7378e-09 / −6.7378e-09 / 0 |
| DIAG_TRAIN_PANEL: the average rank of the right token | 1.0 | 1.0 | 1.0 | 1.0 | 0 / 0 / 0 |
| DIAG_TRAIN_PANEL: exact tokens of 46 | 46 | 46 | 46 | 46 | 0 / 0 / 0 |
| DIAG_TRAIN_PANEL: the whole answer is exact | yes | yes | yes | yes | no change |
| The named weights of the adapters (SHA-256 of the values) | `75a2e4e5bca0f70d…` | `ac1e9e5945d8b362…` | `75a2e4e5bca0f70d…` | `ac1e9e5945d8b362…` | matched bitwise |
| The file of the final weights (SHA-256, 47 899 519 B) | — | `8cbe9ccbbdbed652…` | — | `8cbe9ccbbdbed652…` | matched bitwise |
| The shift of the weights per transition, L2 / max | — | 0.00225587145855641 / 1.0013580e-05 | — | 0.00225587145855641 / 1.0013580e-05 | the difference is 0 |
| The step of the preference optimizer | 0 | 1 | 0 | 1 | the same |
| The price of the transition: bytes allocated | — | 1 847 680 544 | — | 1 837 788 968 | **−9 891 576 B (−0.535 %)** |
| Price of the transition: time, ms | — | 10 357.8 | — | 10 559.1 | +201.3 (worse) |
| Price of the transition: processor time, ms | — | 8 890.6 | — | 10 531.3 | +1 640.6 (worse) |
| Garbage collections Gen0 / Gen1 / Gen2 per arm | — | 108 / 7 / 4 | — | 110 / 9 / 7 | +2 / +2 / +3 (worse) |
| Retained heap right after the transition, B | — | 622 051 000 | — | 534 046 256 | −88 004 744 |
| Retained heap after a full collection, B | — | 99 654 872 | — | 99 605 200 | −49 672 |
| The peak of the working set of the process, B | — | 986 337 280 | — | 728 317 952 | −258 019 328 |
| Multiplications with a broadcast per transition (all / completely frozen) | — | 72 / 40 | — | 72 / 40 | identical |
| Elements of the result on the frozen calls | — | 2 478 080 | — | 2 478 080 | identical |

`TRAIN_STEP_PRE_UPDATE` (StepVector returned it before the optimizer step, this is not A1/B1): the loss 1.9336709e-05, the reward of the chosen side 35.547302, of the rejected one 24.470661, the gap 11.076641, the accuracy 1, the same in both arms.
Post-update native DPO loss/margin: not measured (not assigned in the budget of the card).
The price of the panel separately: the reading before the transition 1180.7 ms / 326 815 440 B (A) and 1949.5 ms / 326 300 912 B (B); the reading after the transition 795.9 ms / 326 788 736 B (A) and 1152.8 ms / 326 297 144 B (B). This price is not subtracted from the price of training and is not credited as a saving of the factor.
The inner segments of the transition, ms: the reference passes 2940.6 (A) against 2269.0 (B), the passes of the model being trained 1676.3 against 2090.8, the backward passes 1579.6 against 2293.9, the optimizer step 434.3 against 626.6.

## The gains and the deteriorations

**The gain on the assigned axis.** One and the same real training transition allocated 9 891 576 bytes less in arm B (−0.535 % of 1 847 680 544). The quantity to be removed, calculated from the trace, is 9 912 320 bytes (4 bytes × 2 478 080 elements of the result over 40 completely frozen calls that were reached); the measurement differs from the calculation by 20 744 bytes, that is, by 0.21 %. This is an agreement of the calculation and the measurement and not a substitution of one for the other.

**The equivalence of the training is kept.** The weights of the adapters after the transition, the file of the final weights, the shift of the weights, the loss and the reward gap, the optimizer step and the whole panel DIAG_TRAIN matched; `allEqual=true` in `comparison.json`. The number of reached calls of the multiplication with a broadcast and the total length of their result are identical in the arms, that is, the factor did not change any of these paths and did not skip a single reference pass.

**The deteriorations next to it.** The time of the transition is larger in arm B by 201.3 ms, the processor time by 1 640.6 ms. There are more garbage collections: Gen0 110 against 108, Gen1 9 against 7, Gen2 7 against 4. These numbers were taken from one cold process per arm; they do not establish causality, and the slower run is not declared a consequence of the factor.

**Observations in favour of B that are not a proof either.** The retained managed heap right after the transition is 88 004 744 bytes lower in arm B, and the peak of the working set of the process is 258 019 328 bytes lower. This refers to the whole process and to one start; the card did not promise a gain in the peak memory, and it is not claimed here.

**Not measured:** a held-out sample, free generation, a stable throughput, the behaviour with other sequence lengths and with several updates in a row, video memory.

## The border and the candidate

The experiment isolates one branch of one method on one real preference update with a restored common start. It does not prove a gain on other shapes of the graph, on long sequences or on multi-step training and does not measure throughput. The source of a possible change of the product is only `00.TensorCore/Core/TensorOps.cs::MultiplyBroadcast`, the exact diff is recorded in `../source-manifest.json` (the field `a_b_diff`) and in `candidate.md`. The product code was not changed in this experiment: the source was read from the pinned state. The transfer to the product is decided by Luba.
