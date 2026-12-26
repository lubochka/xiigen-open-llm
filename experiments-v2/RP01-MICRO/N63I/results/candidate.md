# N63-INGRESS-LENGTH: the candidate: compute the admission plan before the transaction of the training

20 October 2026. **Status: a candidate of a transfer; the main code is not changed by this experiment; the decision about the transfer is separate.**

**What to correct.** `14.ContinuousLearning`: the forming of the training plan before the hash of the candidate and the mutation: `ContinuousLearningPipeline` (lines 169–180) and `IncrementalTrainer` (385–475). First compute from the tokenizer and the configuration the lists of the admitted and of the postponed sources, then bind the admitted identifiers to the origin and the hash of the candidate. The rows must not be skipped inside an already hashed loop: `examples[index]`, `tokenSequences[index]`, the manifest of the sources and the identity of the transaction will diverge. Do not weaken the check of the length in the trainer, do not cut the text.

**The gain is only in the availability of the update.** From 0 updates to 2 real ones; the hash of the state changed. This is a mechanical fact: the error code, the number of steps, the hash.

**The training verdict is invalid.** There are no right tokens either before, or after, in any arm: the accuracy is 0, there is no exact match of the answer. Under the reliability rule such a test is not considered a valid test of training, therefore the shifts of the loss (−0.000588…−0.004170) remain observations of one gradient step and not a mastering of the lesson.

**The cost and the limits.** The coverage is 2 of 3: the long file (221 tokens against a limit of 65) is not trained, its loss is not measured. Inside the budget of the card (2 steps, a learning rate of 0.0003) a valid training verdict is unreachable; the card forbids increasing the steps. The time/CPU/peak are observations; the zero work of A does not make it faster. Splitting long files is a separate experiment.

The evidence: [the report](report.md), [the admission plan](admission-plan.json), [the arms](arms.json), [the panel](per-row.json).
