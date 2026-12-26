# N63-AR-CAP: the candidate of the transfer

**The status: a candidate; the product code is not changed, the decision about the transfer is up to Luba.**

**What to correct.** `16.AutonomousLearning/Training/ReplayBuffer.cs`, the method `Add`:
on an overflow delete not the oldest record in general but the oldest record
of the domain that has more than one record. So each domain keeps a place.
Do not change `Sample`, the coefficient 0.3 and the filter by domain.

**What is measured on a trained state** (the instrument `N63R-PROBE`): the lesson A07: 22
right tokens of the answer before, **15 after** against 2 for the original FIFO and 4 for
the control with an equal number of updates; the examination EO02 kept 15 of 15.

**Deteriorations.** The new lessons are weaker (N01 18 against 22 and 24); a row outside the buffer
is forgotten identically; +50 % of updates, tokens, time and memory. The complete answer is not
reproduced in any state.

[The report of the experiment](report.md), [the report of the instrument](../../N63R-PROBE/report.md),
[the raw data](n63-ar-cap.json), [the raw data of the instrument](../../N63R-PROBE/results/n63r-probe.json).
