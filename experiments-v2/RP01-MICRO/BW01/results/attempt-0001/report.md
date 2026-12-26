# BPE-WEIGHTED-CHUNKS-01: learn identical chunks once, keeping their frequency

The topics are the documentation of programs and translation; a real vocabulary of byte merges is learned. The executor is the default model of the session.

**The execution is done.** Four trainings (two profiles, two arms), the vocabulary 256 → 320 and 64 merges in each. The controller crashed while reading its receipts; the trainings were not repeated, the comparison was completed from the recorded data.

**The validity of the training: valid.** There were zero merges, there are 64; half as many tokens on the examination with an exact restoration of the text.

**The hypothesis is confirmed: an equivalence with a large gain.** The fingerprint of the state and all outputs of the examination matched, the work and the allocations fell several times.

## What was changed

The only factor is the storage of the repetitions. The original code makes a separate list of tokens for every occurrence of an identical chunk and at every iteration counts the pairs over all copies anew. Arm B keeps one list per unique string, its multiplicity and the number of the first appearance; the contribution to the count of pairs is multiplied by the multiplicity, the merge is applied once to the representative. The frequencies, the order, the choice of the merge and the encoding did not change. The diagnostic counters are the same in the arms, so the price of A is not clean.

## What it was checked on

Two profiles from the pinned file: the documentation of C# and the pair English → Russian. A block of five rows is repeated eight times. The examination is four other rows, they did not get into the training.

## What came out

| Indicator | A before | A after | B before | B after | B−A |
|---|---:|---:|---:|---:|---|
| Documentation: the vocabulary / merges | 256 / 0 | 320 / 64 | 256 / 0 | 320 / 64 | matched |
| Documentation: the fingerprint of the state | — | given | — | the same | matched |
| Documentation: tokens on the examination | 172 | 87 | 172 | 87 | matched; the text is restored exactly |
| Documentation: positions of pairs | — | 46 992 | — | 5 011 | −89.3% |
| Documentation: calls of the merge | — | 42 432 | — | 2 368 | −94.4% |
| Documentation: bytes allocated | — | 3 926 152 | — | 767 328 | **−3 158 824 (−80.5%)** |
| Documentation: time / processor, ms | — | 36.15 / 31.25 | — | 9.66 / 0.00 | −73.3%; the processor is below the step of the counter |
| Translation: the vocabulary / merges | 256 / 0 | 320 / 64 | 256 / 0 | 320 / 64 | matched |
| Translation: tokens on the examination | 192 | 87 | 192 | 87 | matched; the text is restored exactly |
| Translation: positions of pairs | — | 60 584 | — | 4 632 | −92.4% |
| Translation: calls of the merge | — | 30 144 | — | 1 728 | −94.3% |
| Translation: bytes allocated | — | 2 907 816 | — | 567 672 | **−2 340 144 (−80.5%)** |
| Translation: time / processor, ms | — | 34.86 / 31.25 | — | 8.32 / 15.63 | −76.1% |
| The peak memory of the process, bytes | — | 37 277 696 and 36 302 848 | — | 33 964 032 and 33 566 720 | lower in B |

There are 663 chunks in the documentation with 37 unique ones; in the translation 471 with 27. Zero garbage collections. The budget is the assigned one: 4 trainings, 4 initializations, 32 readings, zero generations.

## The gains and the deteriorations

The gain: with a matched fingerprint of the state and bitwise identical outputs of the examination the allocations fell by 80.5% in both profiles, the positions of pairs by 89–92%, the calls of the merge by 94%.

No deteriorations are recorded. A reservation: the time and the processor are measured with one launch lasting about 35 ms; the zero processor time of B is below the step of the counter.

## The limit of the conclusion and the candidate correction

The corpus is repetitive on purpose: there are several times fewer unique chunks than the total number, and this is the case the edit is meant for. On an almost unique corpus there may be no gain; it was not checked here. The reversibility of the tokenization and the number of tokens are measured; the quality of the search and the accuracy of translation were not measured. The candidate is in `candidate.md`.

The raw files: [documentation A](A-code-doc.json), [B](B-code-doc.json), [translation A](A-en-ru.json), [B](B-en-ru.json), [the comparison](comparison.json), [the design](intent.json), [the course](status.json), [the factor](../../one-factor.diff).
