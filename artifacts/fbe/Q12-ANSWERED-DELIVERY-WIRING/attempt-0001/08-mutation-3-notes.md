# Corruption 3: the neighbour is substituted as the addressee instead of the one that answered

This is the heart of the repair: the corruption must leave the flag "output remembered" equal to `True`,
bring the check to the assertions about addressing and spoil precisely the addressing.

## What exactly was changed

* File: `18.CapabilityTraining/KnnAnsweredDeliveryLedger.cs`, the method that delivers a confirmed
  correction. The line number, measured by a search over the final state of the file in the evidence-accounting
  round: **253**.
* Before: `var owner = found.Value.Owner;` — the addressee is taken from the record of the output that took place.
* After: the addressee is resolved through the owner reference book by a FOREIGN identity
  (`ResolveLatestOwnerById("trust-boundary-generated-unit")`), and the owner identity
  is composed from the live description of the neighbour. That is, the neighbour is substituted instead of the one that answered.
* Clarification to the coordinator's order: the owner reference book can resolve an owner ONLY
  by identity — there is no method "by role and domain" in the interface
  (`IAddressedCorrectionOwnerDirectory`, the only member `ResolveLatestOwnerById`). Besides,
  resolution by role and domain would return the LAST registered one, and that is exactly the
  one that answered, so no substitution would happen. Therefore the essence of the order — "substitute the neighbour for the
  one that answered" — was carried out by resolving the neighbour by identity.
* The corruption stays IN BOUNDS: the code worked to the end, the ordinary output went normally,
  the output was remembered, but the lesson went to a foreign address.
* The file was returned immediately after the run. The fingerprint was **re-measured in the evidence-accounting round** and matched
  the former number, because after the restore this file was not edited any more:
  `2de034659173c597cd3a78ce96b6c214adac4f21`. There are no differences from the published version —
  re-measured by the same round.

## What was observed (run log 08, results file 08)

| Check (name) | Outcome |
|---|---|
| `LoadIntoRegistries_DeliveryLedgerLetsOrdinaryAnswerTrainTheSelectedOwner` | Failed |
| `LoadIntoRegistries_WithoutDeliveryLedgerKeepsPreviousBehaviourAndRefusesUnknownDelivery` | Passed |

The early assertions passed: the flag "output remembered" stayed `True`, and the identity of the selected
recipient in the run metrics stayed correct. The assertion about the owner in the
coordinator receipt turned red:

```
Assert.Equal() Failure: Strings differ
Expected: "q12-wiring-second-owner"
Actual:   "trust-boundary-generated-unit"
```

## The class of the red

**Value comparison**, no thrown exception. A search for the seven crash classes — out of
array bounds, null reference dereference, overflow, division by zero, missing
dictionary key, unhandled exception, failed type cast — gives **0 matches** both in the
run log and in the results file; the numbers were **re-measured in the evidence-accounting round**.

## What this corruption proved and what it did NOT prove

Proven by a live red: the assertion "the receipt names the selected recipient, not the
neighbour" really works — a substitution of the addressee is caught by it.

NOT proven: three assertions further along the chain — "training happened exactly once",
"the actual object of the selected owner was passed to training", "the neighbour's answer did not change" —
and the assertion "the answer of the one that answered became `archive then notify`". The reason is named directly: the addressing
defect is intercepted EARLIER by the assertion about the owner in the receipt, and the check
stops at the first assertion that did not match. For exactly these to turn red, separate
corruptions are needed, each in a separate run: a double call of the coordinator (caught by the training
counter), a substitution of the former shown answer for the corrected one (caught by the answer
`archive then notify`). They were not performed within the time limit of this work order.

## Why the second check stayed GREEN

The changed line lies in the correction delivery path, which the short check of the former path
does not go through: its ledger is not wired, and the delivery stops earlier, at the named
refusal "the output was not remembered".
