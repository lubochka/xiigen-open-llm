# Corruption 2: the identity of the one that answered is mismatched with the object that gave the answer

## What exactly was changed

* File: `18.CapabilityTraining/DefaultLogicalCapabilityTrainer.cs`, the ordinary output point
  inside the trained capability flow (the call that writes the output to the ledger). The line number,
  measured by a search over the final state of the file in the evidence-accounting round: **7703**.
* Before: `unitResult.Value.UnitId,` — the ledger is given the identity of the unit that
  actually answered.
* After: `"trust-boundary-generated-unit",` — the ledger is given the identity of the NEIGHBOURING
  unit, while the object passed is still the one that answered. The identity and the object
  are mismatched.
* The corruption stays IN BOUNDS: the code keeps working, the user gets the answer,
  but the address of a future lesson points at a foreign memory.
* The file was returned to its original state immediately after the run. The fingerprint was **re-measured in the evidence-accounting**
  **round** and matched the former number, because after the restore this file was not
  edited any more: `d6dcea536575f18b119d33be647210005b37ca61`.

## What was observed (run log 05, results file 05)

| Check (name) | Outcome |
|---|---|
| `LoadIntoRegistries_DeliveryLedgerLetsOrdinaryAnswerTrainTheSelectedOwner` | Failed |
| `LoadIntoRegistries_WithoutDeliveryLedgerKeepsPreviousBehaviourAndRefusesUnknownDelivery` | Passed |

1 of 2 turned red. The assertion on which it turned red: the flag "output remembered" must
be `True`. The failure message is a value comparison, not a crash:

```
Assert.Equal() Failure: Strings differ
Expected: "True"
Actual:   "False"
```

That is, the ledger refused to remember the output: the reconciliation "the answering object is indeed the
registered owner" did not pass, no training happened, and the neighbour's memory did not change.

## The class of the refusal

The search was **re-measured in the evidence-accounting round** by the extended list of seven classes — out of
array bounds, null reference dereference, overflow, division by zero, missing
dictionary key, unhandled exception, failed type cast — and gives **0 matches both in**
**the run log and in the results file**. This is a pure wrong VALUE within the bounds of the code's
work, not a crash failure.

## The honest limit of the observation

In this run the flag "output remembered" = `False` was observed. The refusal code itself
("foreign answering object") is not visible in the run log, because the check stops
at the first assertion that did not match and does not read this code. Therefore an observation of
precisely the refusal code must not be claimed: what was observed is only that the output was not remembered and training did not
take place.

## Why the second check stayed GREEN

The changed line lies inside the branch "ledger passed". In the short check of the former path
the ledger is not passed at all, so this line is not executed even once, and the check must
stay green.
