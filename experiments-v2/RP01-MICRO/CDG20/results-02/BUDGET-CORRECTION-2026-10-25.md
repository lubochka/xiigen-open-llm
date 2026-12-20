# A correction of the accounting of expenses of 25 October 2026: experiment 94 (COLLISION-DPO-VS-SFT-RECOVERY-01)

This is **a correction of the accounting and not a new run**. Training was not launched: not a single new
training step, not a single new call of the model. The original records of this experiment are not changed and not
rewritten; the correction lies next to them.

## What the saved record says

In the passport of the experiment (`n63c-probe.json`) `armSftUpdates = 200` and `dpoUpdates = 2` are recorded.

## What really lies in the raw files

**The training lessons by arms.** The arm "a recovery by lessons" has 100 lessons; the arm "a recovery by preferences" has 90 lessons. The sum over the arms is **190 lessons** and not 200.

**The common preparation.** Before the arms branch off, 60 lessons of acquiring
the original state are performed once. They are common for both arms and are not doubled. Therefore in total there are
**250** training lessons in this experiment.

**The preference steps.** **3 preference steps** and not 2: two original ones plus one additional step of the recovery in the arm of preferences. This additional step must not be counted as one more training lesson: it is a preference step.

## How this is checked

The count is taken directly from the disk, without recomputing the model:

- the length of the dose curve of every arm (`<arm>/dose-curve.json`): this is the number of training
  lessons of this arm;
- the number of preference steps: this is the number of receipt files `<arm>/checkpoints/dpo_step_*.json`;
  a receipt is created for every performed step, so their count is the actual outcome.

Separate records of the restoration and of the prevention (`recalibration-curve.json`,
`prevention-curve.json`, `recovery-dpo.json`) describe **the same** steps as the receipts, and
they must not be added to the receipts: this would be a double record of one and the same steps.

## What this correction does NOT change

The conclusion of the experiment in substance stays the former one. The comparison of the two mechanisms of recovery is kept, but the doses of the mechanisms are not equal: 100 lessons against 90 lessons and one additional preference step. The regular refusal of the protection on a collision of checkpoints in the first generation is kept as a fact and is not repaired by switching the protection off.

## The limit

This is a comparison of the saved data and not a new measurement of time, memory or quality. The correction does not
restore the full expense of the processor and the memory and does not claim that the original conclusion
is wrong: it corrects only the accounting of the number of performed training applications.
