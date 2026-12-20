# A correction of the accounting of expenses of 25 October 2026: experiment 83 (COLLISION-LATE-REGRESSION-SET-01)

This is **a correction of the accounting and not a new run**. Training was not launched: not a single new
training step, not a single new call of the model. The original records of this experiment are not changed and not
rewritten; the correction lies next to them.

## What the saved record says

In the passport of the experiment (`n63c-probe.json`) `armSftUpdates = 200` and `dpoUpdates = 2` are recorded.

## What really lies in the raw files

**The training lessons by arms.** The arm "a late repair of the target only" has 200 lessons; the arm "a late repair of the whole set" has 200 lessons. The sum over the arms is **400 lessons** and not 200.

**The common preparation.** Before the arms branch off, 60 lessons of acquiring
the original state are performed once. They are common for both arms and are not doubled. Therefore in total there are
**460** training lessons in this experiment.

**The preference steps.** 2 preference steps, as many as recorded, no correction is needed.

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

The conclusion of the experiment in substance stays the former one. This is the corrected second generation of the experiment; the first generation is marked as defective and stays on the disk as history. The correction concerns only the accounting: both corrected curves contain 200 lessons each, that is 400 over the arms and not 200.

## The limit

This is a comparison of the saved data and not a new measurement of time, memory or quality. The correction does not
restore the full expense of the processor and the memory and does not claim that the original conclusion
is wrong: it corrects only the accounting of the number of performed training applications.
