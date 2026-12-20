# A candidate: the exponential in the backward pass is counted once and remembered

The method: in the closed method of the count of the error of the training loop the exponential for each
character of the vocabulary is computed twice, at the addition of the denominator and anew at the count of the gradient.
The edit sets up one array with the length of the vocabulary, remembers the exponential in the first loop and takes
the ready one in the second. The search for the maximum, the order of the addition and of the division, the unit label, the weight,
the backward call, the cross entropy, the clipping of the norm, the schedule and the optimiser are preserved.

The only difference: `04.TrainingLoop/Trainer.cs`, the closed method `BackwardLoss`:
[`../../one-factor.diff`](../../one-factor.diff).

The metric and the subject: the time and the allocations of memory for four real updates of a training with a teacher
on C# rows, the start is an adopted trained parent with the step of the optimiser 1000.

Measured: the time 39.647 → 27.281 ms (−12.366); on the warmed-up third and fourth updates
−1.245 ms (about −15 %). The allocations 6 230 688 → 6 238 192 bytes (+7 504). Garbage collections 0 in
both arms. 35 840 computations of the exponential of 71 680 over four updates are removed.

The equivalence is proved bit for bit: four values of the losses, the final weights, both moments
of the optimiser, step 1004 and the panels before and after matched; the builds of the training loop of the arms are different.

The limitations: **one run with the rigid order A→B**, and the overall difference in time is overstated
by the cold start of the first process (the loading 289.0 against 133.9 ms). Only the warmed-up part
is worth defending. The added memory is real by construction (about 4 192 bytes over four
updates) but is not resolved by the measurement: the spread between the updates reaches 8 200 bytes.
The accuracy did not change: 3 right characters of the answer of 40 and 0 full answers of 2 in both arms.

Status: a candidate for a decision of Luba. The analysis: [`report.md`](report.md).
