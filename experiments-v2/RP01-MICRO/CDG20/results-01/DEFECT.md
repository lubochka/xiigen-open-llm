# This run fell at the step of the recovery and is kept as a proof

24 October 2026. The run `results-01` of the node of experiment 94 **is not finished**: arm A went through whole,
arm B fell right after ninety lessons, at the preference step.

## What happened

```
System.InvalidOperationException: DPO_CHECKPOINT_COLLISION:
step 000001 already has a published policy and metrics pair.
```

## The cause

This is **a protection in the product code and not a breakdown**. I called the second preference step with the same
step number `1` that was already taken by the first, correcting step at the beginning of the arm. The trainer
`DpoTrainer` does not let two different checkpoints be published under one number and
stops, exactly the behaviour expected from it.

## The correction

The number of the step of the recovery is changed to `2`. The corrected run is `results-02`.

## What of this run is usable

Arm A finished completely and matched the arm "a narrow recovery" of experiment 93 byte for byte
over all hundred lessons and eleven fields; this comparison is credited. Arm B reached the end of the lessons
and wrote `T1 correct=20/23` into the journal before the fall, but its final panel is not saved,
and no conclusions are made from it.
