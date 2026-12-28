# Corruption 1: in standard restoration the factory gets the absence of a ledger

## What exactly was changed

* File: `18.CapabilityTraining/TeachingRegistryPersistence.cs`, creation of the factory
  of the restored flow. The line number, measured by a search over the final state
  of the file in the evidence-accounting round: **1028**.
* Before: `deliveryLedger)));` — the wired output ledger goes into the factory.
* After: `null)));` — the factory gets the absence of a ledger, although the calling side passed it.
* The corruption stays IN BOUNDS: the code keeps working, the ordinary output still
  returns a successful answer to the user, but the address of a future correction is lost.
* The file was returned to its original state immediately after the run. The fingerprint "immediately after the restore"
  was **removed from this note as unmeasurable in the evidence-accounting round**: after the second corruption the file
  got two more edits — added human comments to the lines that pass the ledger —
  so that byte-for-byte state no longer exists, and there is nothing to reconcile with it. The numbers measured in
  the accounting round: the current fingerprint of the file `25e08f88cf5a299cbdc9399d105d3436bbc545ab`,
  the published fingerprint `33f80aaba5d58f34130d9c25b5dea0c32451fb50`. The restore itself was checked
  independently — by reading the place of the edit and by a green run.

## What was observed (run log 04, results file 04)

| Check (name) | Outcome |
|---|---|
| `LoadIntoRegistries_DeliveryLedgerLetsOrdinaryAnswerTrainTheSelectedOwner` | Failed |
| `LoadIntoRegistries_WithoutDeliveryLedgerKeepsPreviousBehaviourAndRefusesUnknownDelivery` | Passed |

1 of 2 turned red. The assertion on which it turned red: reading the flag "output remembered"
in the run metrics. The failure message:

```
System.Collections.Generic.KeyNotFoundException : The given key 'answered_delivery_recorded'
was not present in the dictionary.
```

## The class of the red

**A thrown exception**, class `KeyNotFoundException` — a missing dictionary key.

A correction of the accounting, made in the evidence-accounting round. The first revision of this note searched only for
three crash classes — out of array bounds, null reference dereference, overflow —
and got 0 matches, from which the conclusion "not a crash failure" was drawn. This was a narrow
measurement: the class "missing dictionary key" was not in the search, and the red was caused
precisely by it. The numbers re-measured in the accounting round by the extended list of seven classes — out
of array bounds, null reference dereference, overflow, division by zero,
missing dictionary key, unhandled exception, failed type cast: **1 match**
**in the run log and 2 in the results file**; the exception class actually mentioned in
the log is `KeyNotFoundException`, one mention.

What stays true: the product worked to the end and gave the user a successful answer, and
the corruption stayed within the bounds of the code's work. What was presented wrongly: the red was called
equal to a value comparison, while it came from a thrown exception. The instrument was corrected separately —
the assertion was split into two steps, and a repeat of this same corruption on the two-step assertion now turns red
with a named assertion (note on the repeat, run 09).

## Why the second check stayed GREEN

The short check of the former path describes exactly the state that the corruption created:
the ledger is not wired, there are no output flags, and the correction delivery gets the named refusal
"the output was not remembered". The corruption made the behaviour with a ledger the same as without a ledger,
so the check of the former path is still correct and must stay green. It is the first check
that catches the wiring — this is exactly the separation of their areas.
