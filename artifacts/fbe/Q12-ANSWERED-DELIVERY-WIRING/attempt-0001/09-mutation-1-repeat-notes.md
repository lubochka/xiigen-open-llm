# Repeat of corruption 1 on the two-step assertion

## Why a repetition

In the first round the assertion read the flag "output remembered" with the dictionary indexer, so
the case "no key" failed with an indexer exception rather than a value comparison, and the two different
cases — "no flag" and "the flag exists but equals False" — were not distinguished by the instrument.
The assertion was split into two steps: first the presence of the metrics row, then the comparison of the
value. The same was done for the identity of the selected recipient.

## What exactly was changed in the product

* File: `18.CapabilityTraining/TeachingRegistryPersistence.cs`, creation of the factory
  of the restored flow.
* Before: `deliveryLedger)));` — the wired ledger goes into the factory.
* After: `null)));` — the factory gets the absence of a ledger, although the calling side
  passed it. The corruption stays in bounds: the product worked to the end and gave a successful answer.
* The file was returned immediately after the run. The fingerprint, **measured anew in the evidence-accounting round**:
  `25e08f88cf5a299cbdc9399d105d3436bbc545ab`.
* Why the number differs from the note of the first round: after the second corruption this file got
  two more edits — added human comments to the lines that pass the ledger — so
  its fingerprint is lawfully different; the byte-for-byte state "before the second corruption" has not been published
  anywhere, and there is nothing to reconcile with it. The former number
  `ff6d6da988d74dd6c58c0c8a70cf67201c3275c4` was carried over from the note of the first round without
  re-measurement and is removed here. For reconciliation: the published fingerprint of the file is
  `33f80aaba5d58f34130d9c25b5dea0c32451fb50` (measured in the evidence-accounting round).

## What was observed (run log 09, results file 09)

| Check (name) | Outcome |
|---|---|
| `LoadIntoRegistries_DeliveryLedgerLetsOrdinaryAnswerTrainTheSelectedOwner` | Failed |
| `LoadIntoRegistries_WithoutDeliveryLedgerKeepsPreviousBehaviourAndRefusesUnknownDelivery` | Passed |

The red message is an assertion named in plain words, not a crash:

```
"В показателях прогона нет признака «выдача запомнена»." (the run metrics have no flag "output remembered")
```

## The class of the red

**Value comparison (a named assertion)**. A search for the seven crash classes — out of the bounds
of an array, null reference dereference, overflow, division by zero, missing
dictionary key, unhandled exception, failed type cast — gives **0 matches** both in the
run log and in the results file; the numbers were **re-measured in the evidence-accounting round**. Comparison
with the first round: back then the same corruption
turned red with a thrown exception `KeyNotFoundException` (note on corruption 1 of the first round); now
it turns red with a named assertion, and the case "no key" can be told apart from the case "the key exists, but
the value is False", which is caught by the second corruption.

## Why the second check stayed GREEN

The reason is the same as in the first round: the short check of the former path describes exactly
the state "no ledger" that the corruption created, so it must stay green.
