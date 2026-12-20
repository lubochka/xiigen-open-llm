# DPO-TOKENIZER-SNAPSHOT-01, one closed snapshot of the tokenizer per preparation

The domain is the documentation of programs in C#; the mechanism is the preparation of exact pairs and an update of q/v-LoRA. The executor is the default model of the session, there was no checker.

**The execution is performed.** The build of both branches, the producer and both arms went through with the code 0; the budget is the assigned one.

**The validity of the training: valid.** The producer: 1000 updates, before the training both rows are wrong, after it both are exact; the qualification is confirmed. The arms start from here, therefore their panel shows a retention and not a transition from zero.

**The hypothesis is confirmed: an equivalence with a gain in the memory of the preparation.** The copies 2 against 1, the material and the final weights matched, the allocations are smaller; the time and the processor of the preparation of B are higher.

## What was changed

The only factor is the number of closed copies of the tokenizer. Before the encoding of **each** pair the original code serialises the tokenizer, loads the copy and counts the fingerprint. Arm B makes the snapshot once per preparation, lazily, after the original checks of the text and of the inequality of the sides; with an active observer the snapshot is reset and the former path works. The order of the checks, the masks, the tensors, the fingerprints, the version of the material and the training did not change; the counter of copies is the same in both arms.

## What it was checked on

Two pinned pairs about the direction of a subtraction; one call of the preparation and one update per arm from the common start.

## What came out

| The only measured preparation | A | B | B−A |
|---|---:|---:|---:|
| Closed copies of the tokenizer | 2 | 1 | −1 |
| Bytes allocated | 3 967 792 | 3 496 456 | −471 336 (−11.88%) |
| Time, ms | 255.883 | 630.713 | +374.830 |
| Processor, ms | 93.750 | 218.750 | +125.000 |

| Equivalence | Result |
|---|---|
| Lengths of the request/chosen/rejected side | 91 / 124 / 124 in both arms, both rows |
| Fingerprint of a pair and fingerprint of the state of the tokenizer | matched |
| Loss and reward margin of the step | 0.34322196 and 1.212183 in both |
| Shift of the weights | 2.307347e−3 by the norm, 1.007318e−5 by the maximum: matched |
| Final weights | the same bit for bit |
| Step of the optimiser | 0 → 1 in both |

| Panel of answers | before the update | after the update |
|---|---|---|
| Both rows, both arms | exact, the error 0.000166 and 0.000168 | exact, the same values |

The producer: 1000 updates, the loss 7.4142 → 0.00616, 39.3 minutes, both rows are acquired. The arms: 1 update each, 8 training and 4 diagnostic passes, 4 backward ones, generations 0.

## The gains and the deteriorations

The gain: with completely matching inputs, update and final weights the preparation of the corrected arm allocated 471 336 bytes fewer (−11.88%).

The deteriorations next to it: the time of the preparation of B is higher by 374.8 ms, the processor time by 125 ms; this is the first and only call in the process, no causality is established. The peak of the memory of the process of B is higher by 131 MB. The time of the training step differs by 12.6 s, but the factor does not concern this phase.

## The border of the conclusion and the candidate of a correction

The update is performed, but the answers of the panel did not change: both rows were exact and remained exact; this is a retention, not a growth of the quality. A held-out sample and a generation were not measured. The saving is proportional to the number of pairs in a preparation: on one pair there is none. The equivalence is proved for an owner that does not change the tokenizer in parallel. The candidate is in `candidate.md`, the product was not changed.
