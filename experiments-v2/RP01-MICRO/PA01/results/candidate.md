# A candidate: a trained state is adopted as a parent, and the discovery finds it itself

The method: to add a path of the adoption of a trained snapshot into the storage of trained artefacts:
a checked candidate is put into a separate directory of those waiting, and at the adoption it is published
as an adopted set with the next ordinal number; a full set contains the weights, the moments
of the optimiser with the number of the step, the vocabulary, the state of the randomness and the receipt of the origin.
The discovery of the last compatible set enumerates only the six-digit directories
of the adopted ones, rechecks the fingerprints of each file and chooses the maximal **order of the adoption**
and not the maximal number of the training step. The restoration puts the adapters before the loading of the weights, then
transfers the moments and compares each bit of both moments and the number of the step with the adopted set.

Where this lives now: the module `SftAcceptedParent` inside a copy of the library of continuous training
in the node of the experiment, `experiments-v2/RP01-MICRO/PA01/host/SftAcceptedParent.cs`, the fingerprint
`5f457541ea…`. The product code is not changed.

The metric and the subject: which parent the discovery chooses and with which state the next
real training starts. The subject is the documentation of code in C#.

Measured by a valid comparison of two arms with one and the same checked candidate: the set
chosen 1 against 2, the step of the optimiser at the start 0 against 1000, the average surprise on
the training answers 6.689562 against 4.766696, the average rank of the right character 139.300 against 51.825,
right characters of the answer 0 of 40 against 3 of 40. The base is published into both storages the same
bit for bit, the candidate is imported into both the same bit for bit: the divergence is created only by
the adoption.

The limitations: full right answers 0 of 2 in both arms, the training goal of a full answer remains
open; the examination and the control did not improve by the right characters; two updates per arm do not
prove a continuation of the training in the large; there was no independent check; no transfer into the product
is performed.

Status: a candidate for a decision of Luba. The analysis: [`report.md`](report.md).
