# A correction of the accounting of the expense of 25 October 2026: experiment 70 (COLLISION-RECALIBRATION-01)

This is **a correction of the accounting and not a new run**. Training was not launched: not a single new
training step, not a single new call of the model. The original records of this experiment are not changed and not
rewritten; the correction lies next to them.

## What the saved record says

In the passport of the experiment (`n63c-probe.json`) `armSftUpdates = 200` and `dpoUpdates = 2` are recorded.

## What really lies in the raw files

**Training lessons by arms.** The arm "damaged, then preferences": 100 lessons; the arm "numbness, then preferences": 100 lessons. The sum over the arms is **200 lessons** and not 200.

**The common preparation.** Before the arms branch off, 60 lessons of acquiring
the original state are performed once. They are common for both arms and are not doubled. Therefore in total there are
**260** training lessons in this experiment.

**Preference steps.** **22 preference steps** and not 2: one initial per arm plus ten steps of recalibration in each arm (the records of the recalibration contain 10 rows per arm).

## How this is checked

The count is taken directly from the disk, without recomputing the model:

- the length of the dose curve of every arm (`<arm>/dose-curve.json`): this is the number of training
  lessons of this arm;
- the number of preference steps: this is the number of receipt files `<arm>/checkpoints/dpo_step_*.json`;
  a receipt is created for every performed step, so their count is the actual total.

Separate records of the restoration and of the prevention (`recalibration-curve.json`,
`prevention-curve.json`, `recovery-dpo.json`) describe **the same** steps as the receipts, and
they must not be added to the receipts: this would be a double record of one and the same steps.

## What this correction does NOT change

The substantive conclusion of the experiment remains the same. The negative effectiveness of the recalibration is measured correctly; the correction only shows that it cost twenty two preference steps and not two.

## The limit

This is a reconciliation of the saved data and not a new measurement of time, memory or quality. The correction does not
restore the full expense of the processor and the memory and does not claim that the original conclusion
is wrong: it corrects only the accounting of the number of performed training applications.
