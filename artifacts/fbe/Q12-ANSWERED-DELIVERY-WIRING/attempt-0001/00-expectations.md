# Expectations of the transfer declared in advance: the output ledger in two standard factories

These expectations were written BEFORE the run and BEFORE the deliberate corruptions. The observed values lie next to them,
in the file of run observations, and are not subject to editing.

## What exactly was transferred

The ledger of answer outputs that took place already existed and could already deliver a confirmed
correction to the selected recipient. But in two standard places where the flow factory is created
this optional argument was skipped, so in the ordinary product route there was nowhere to take the addressee
of a future correction from:

* standard publication — the creation of the factory inside capability training
  (file `18.CapabilityTraining/DefaultLogicalCapabilityTrainer.cs`);
* standard restoration — the creation of the factory when the saved state is loaded into the registries
  (file `18.CapabilityTraining/TeachingRegistryPersistence.cs`).

## Expectation 1: the successful path through standard restoration

1. A ready saved state is loaded by the ORDINARY loading into the registries, and this loading
   is given the output ledger.
2. Two recipients of one role and one domain live in the registry: the first, restored from the
   saved state, answers `review`; the second, published by ordinary registration
   after the loading, answers `archive`.
3. The flow is taken by the STANDARD retrieval from the flow registry by sub-phase, not by a direct call of
   the factory. The assembled flow must be exactly a trained capability flow
   (`GeneratedCapabilityFlow`), otherwise the answer would not have come from the trained recipient.
4. One request: the second recipient answers. The run metrics get the flag
   "output remembered" (`answered_delivery_recorded` = `True`) and the identity of the selected
   recipient (`answered_delivery_owner_id` = `q12-wiring-second-owner`).
5. A confirmed correction `archive` -> `archive then notify` arrives for THIS output.
6. After the correction the second recipient answers `archive then notify`, and the first still
   answers `review`. Training of the corrected candidate happened exactly once and received
   the actual object of the selected owner.

## Expectation 2: the former path without a ledger

1. The same standard loading runs WITHOUT the output ledger.
2. The ordinary output passes without a single refusal.
3. Not a single new metrics row appears: neither `answered_delivery_recorded`, nor
   `answered_delivery_owner_id`, nor `answered_delivery_refusal_code`.
4. An attempt to deliver a correction for this output gets the named refusal "the output was not
   remembered" (`ANSWERED_DELIVERY_UNKNOWN_DELIVERY`), not a guessed addressee; there are zero trainings
   in the process.

## Expectations of the sensitivity proof (two deliberate corruptions that stay in bounds)

* Corruption 1 — in standard restoration the factory is given the absence of a ledger instead of the
  wired one. Expectation: the successful check turns red on the flag "output remembered" and
  the correction delivery does not get through; there are no crash failures (out of array bounds, null
  reference, overflow). The short check of the former path stays green, because
  it describes precisely the absence of a ledger.
* Corruption 2 — at the wiring point the ledger is given the object of the NEIGHBOURING unit instead of the
  one that answered. Expectation: the ledger refuses with the code "foreign answering object"
  (`ANSWERED_DELIVERY_FOREIGN_ANSWERING_OBJECT`), the neighbour is not changed, there is no training,
  and there are no crash failures.

## What this transfer is NOT

This is not an admission of domain ranking functions, not a measurement of training benefit, not
proof of byte-for-byte preservation of the state, not a new coordinator and not a second ledger.
No accuracy is improved or claimed.
