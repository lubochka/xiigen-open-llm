# WIKI-FEATURES-ONCE-01, the features are built once per training: the price fell almost nine times with a matching trained state

## 1. The status and the area

Performed: both arms are trained and read, a useful gain is measured. The area is the native lexical router of the requests of the wiki (a perceptron with 15 classes, 18 epochs, the rate of the training 0.14); the subject of the training is orchestration, the task is to choose the route of a request. The source code is the pinned state `ab583032562d6656de9dd5ca6fa0a325fd4b1f30`; the data are simulated by the author of the card, the fingerprint `e684017bcf44cb96c2951e2a49926d08cc9a869f38e5f229bedcda8cc23f8210`. The executor is the default model of the session, without a substitution; there was no separate checker. The actual counters are from the start and not from the plan: 8 training and 4 examination rows, 2 calls of the training per arm (one of them an empty one), 144 presentations of rows each, 7 updates of the weights each, 8 readings of the examination each.

## 2. The useful change

The main indicator is the allocated bytes of the non-empty training: 1 321 440 in A against 150 656 in B, 1 170 784 bytes fewer (−88.6%). Next to it the other axes: the time 23.22 → 10.54 ms (−54.6%); the growth of the managed heap over the training 1 318 856 → 149 112 bytes (−88.7%); the peak of the memory of the process 35 819 520 → 34 603 008 bytes. The processor time of 0 ms in both arms is below a step of the system counter, therefore it proves nothing in anyone's favour. The saved state is the same: 59 834 bytes. **There are no measured deteriorations**; the quality did not change, and by the rule of the card its growth is not required.

## 3. The tables

The quality on one and the same frozen panel of 4 requests:

| Indicator | A before | A after | B before | B after | ΔA | ΔB | ΔB−ΔA |
|---|---:|---:|---:|---:|---:|---:|---:|
| The route and the goal chosen rightly | 0 | 4 | 0 | 4 | +4 | +4 | 0 |
| Chosen wrongly | 0 | 0 | 0 | 0 | 0 | 0 | 0 |
| Refusal of a choice | 4 | 0 | 4 | 0 | −4 | −4 | 0 |
| The group "code trace", right of 2 | 0 | 2 | 0 | 2 | +2 | +2 | 0 |
| The group "answer by the wiki", right of 2 | 0 | 2 | 0 | 2 | +2 | +2 | 0 |
| Features learned | 0 | 264 | 0 | 264 | +264 | +264 | 0 |
| Non-zero weights | 0 | 590 | 0 | 590 | +590 | +590 | 0 |

The price of the non-empty training, only A against B; the empty initialisation is not a base:

| Indicator | Training of A | Training of B | B−A |
|---|---:|---:|---|
| **Bytes allocated (the main indicator)** | 1 321 440 | 150 656 | **−1 170 784 (−88.6%)** |
| Time, ms (ticks at a frequency of 10 000 000) | 23.2227 (232 227) | 10.5390 (105 390) | −12.6837 (−54.6%) |
| Processor time, ms | 0 | 0 | 0; below a step of the counter |
| Managed heap before → after, bytes | 1 364 144 → 2 683 000 | 1 364 632 → 1 513 744 | the growth −1 169 744 (−88.7%) |
| Peak of the memory of the process, bytes | 35 819 520 | 34 603 008 | −1 216 512 |
| Saved state, bytes | 59 834 | 59 834 | 0 |

## 4. It really was trained

The native `Train` writes the weights, the native `RouteForEvaluation` reads the answers; the reference is not passed to the reader. The training is a real one: the state changed (the fingerprint `68d95518…` → `e81f918f…`), features 264, parameters 3975, non-zero ones 590, 7 updates over 144 presentations. Before the training both arms refused to choose on all four requests ("a second pass is needed", the route "not the wiki"), after it they chose all four rightly: C-Q1 and C-Q2 to the training of the builder of the trace, C-Q3 and C-Q4 to the answer by the wiki; wrong ones and refusals zero.

The equality of the final state is checked and not supposed: the fingerprints of the trained state of A and B matched (`e81f918fd69a627c…`), the number of features, of parameters, of non-zero weights and the size of the snapshot matched, and all four examination answers matched together with the diagnostic confidence (0.9132 / 0.8966 / 0.8734 / 0.8582) and the lead over the second place (0.3496 / 0.2491 / 0.1293 / 0.0543). There is no divergence of the meaning.

## 5. The limits

The panel is small and simulated: 8 training and 4 examination rows, one short process per arm; the time includes the warm-up of the environment and a one-time compilation, the processor counter is coarser than the quantity being measured. I did not count the number of buildings of the features: by the source code there are 144 of them in A and 8 in B, this is a consequence of the code and not a measured quantity. The live memory of the cache is not covered by a separate measurement: the growth of the heap after the training and the peak of the process of B are lower, but this is not a measurement of the peak of the live memory during the epochs. The conclusion refers to this lexical router and to the exactly established callers of this same `Train`; it is not transferred to a vocabulary of pieces, a structural search of neighbours or changing online features. No causal connection with any past unsuccessful run is declared; the publication gate is closed, no readiness of the product is declared.

## 6. The candidate

There is a useful measurement, therefore a candidate is written out: in `42.ProjectWikiDomain/ProjectWikiRequestRoutingTrainableModel.cs`, in `Train` (lines 58–83), to build the features of each row once before the loop of the epochs and to reuse them in all 18 epochs; `LabelIndex`, `PredictIndex`, `Score`, the condition of the skip, the size of the update and the reader do not change, the cache remains a local variable and does not get into the snapshot. The details are in [candidate.md](candidate.md). The decision about a transfer into the product remains with the owner.

The raw data: [arm A](A/report.json), [arm B](B/report.json), the snapshots before and after in [A](A/before-snapshot.json) and [B](B/before-snapshot.json) (after: [A](A/after-snapshot.json), [B](B/after-snapshot.json)), [the only factor](../../one-factor.diff), [the origin](../../source-provenance.json). Next to it: `intent.json`, the receipts of the phases `phase-1`/`phase-2` in each arm, the receipts of the issue and of the return of the arms, the output of the arms, the journals `sdk`, `restore`, `build`, the copies of the data and of the origin inside each arm.
