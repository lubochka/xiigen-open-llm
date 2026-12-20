# N63-CORRECTION-COLLISION: the candidate of the transfer

**The status: a candidate; the product code is not changed, the decision about the transfer is up to Luba.**

**What to correct.** In `14.ContinuousLearning/Pipeline/ContinuousLearningPipeline.cs`,
when preparing `domainExamples`, before the provenance/material binding and before
`IncrementalTrainer`: if the domain and the prompt match, and `SFT.Response` is equal byte for byte
to `DPO.Rejected`, substitute the corrected source, keeping both `SourceId`.
An edit of the cache itself without a replacement of the actually passed array does not count.

**What is measured on a trained state** (the instrument `N63C-PROBE`): with 22 right
tokens of 23 before the collision a matching outdated lesson turns the preference T1 over
from +1.125295 to **−0.119724**; the corrected source keeps +1.115156 with an
identical DPO step.

**Deteriorations.** Arm A turns over the control Q2 as well (+0.057255 → −0.215157);
the examinations are not mastered anywhere (0 right tokens); the complete answer is not reproduced
(22 of 23). That such a pair is reachable in the present product pipeline is not proved.

[The report of the experiment](report.md), [the report of the instrument](../../N63C-PROBE/report.md),
[the raw data of the instrument](../../N63C-PROBE/results/n63c-probe.json).
