# Q12. The result in plain words and the map of evidence

Transfer: "How to deliver a correction to the one whose answer the user saw"
(card 74, section with the anchor `q12-delivery`).

## What was broken, in plain words

The user asked a question, saw an answer and corrected it. The correction went
"somewhere". The addressed-correction coordinator, which can deliver a lesson
exactly to the unit that answered without touching the neighbours, already existed in the product — but
**not a single product path led** to it. Proof: in the whole tree exactly two files referred to
its name — itself and one test. Meanwhile the ordinary answer output point
remembered nothing about itself: neither the selected unit nor the shown
answer. Therefore, with two recipients with the same request text, the right
addressee was guessed by registration order — in the experiment this gave exactly half
of the right addresses (1 of 2) and one change of a **foreign** memory.

## What was done — a minimal edit

One changed product file and one new one.

1. **The ordinary output point** — `18.CapabilityTraining/DefaultLogicalCapabilityTrainer.cs`,
   class `GeneratedCapabilityFlow`, method `ExecuteAsync`. Right after the
   answer is received from the selected unit and before it goes to the user,
   the output is remembered: the object of the selected unit and the actually shown answer.
   The flag "output remembered" and the identity of the selected recipient are visible in the
   metrics of the run itself, not only inside the ledger. A failure of the write **does not**
   cancel the answer already received, but it is not hidden either — its reason is named by a refusal
   code.
2. **The path to the coordinator** — new file `18.CapabilityTraining/KnnAnsweredDeliveryLedger.cs`.
   The output ledger remembers the pair "selected unit + shown answer", and on a
   confirmed correction for this output it passes that correction together with the selected
   recipient into the **already existing** coordinator. The ledger takes the owner identity
   by the ordinary reading of the unit registry and in addition checks that the answering
   **object** is indeed the registered owner under this name: the same
   role name of two owners cannot be an address, while the object always distinguishes them.
3. The flow factory (`GeneratedCapabilityFlowFactory`) carries the ledger to the output
   point as an optional parameter.

The ledger is optional: without it the flow behaves exactly as before, so all
existing callers stayed working.

No new trainable blocks were created, the design level did not change, and the coordinator was not
rewritten.

## What was observed in the run — one case, two recipients

Ground: experiment P11101, case `case-U2`.

| What | Expected (frozen before the run) | Observed |
| --- | --- | --- |
| output path | ordinary flow, not a direct call to the coordinator | `GeneratedCapabilityFlow`, assembled by the product factory |
| selected recipient recorded by the output point | `U2` | `U2` |
| recipient U2 before the correction | `archive` | `archive` |
| recipient U2 after the correction | `archive then notify` | `archive then notify` |
| recipient U1 before the correction | `review` | `review` |
| recipient U1 after the correction | `review` (unchanged) | `review` |
| owner in the coordinator receipt | `U2` | `U2` |
| published version | new | `1.0.1` |
| trainings of the corrected candidate | exactly 1 | 1 |

The three things named by the card are shown separately:

1. **the foreign recipient did not change** — the U1 answer before and after matches word for word;
2. **the lesson was actually applied** — the U2 answer changed and equals the frozen
   expectation, and the training received the **actual object** of the selected owner
   (comparison by reference, not by record fields);
3. **the owner's own restored answer is in place** — the corrected owner still
   answers the same request, and its memory is not lost.

## Map of evidence

| Evidence file | What it proves |
| --- | --- |
| `01-expectations-before-code.md` | the expectations were declared **before** touching the code; what was read in full and what was not |
| `02-build-log.txt` | build of the capability training project: 0 errors |
| `03-run-log.txt` | the exact run command and its result: 1 check, 1 passed |
| `04-observed-run-values.md` | the observed selected recipient and all four answers (U2 and U1, before and after) |
| `05-ordinary-path-proof.md` | the output went by the ordinary path: zero calls of `ApplyAsync` on the coordinator in the check, and the flag of the output record physically lives at the product output point |
| `06-neighbour-tests-log.txt` | neighbouring check families: 165 passed, 1 failed **not because of this edit** (analysis below) |
| `07-human-summary-and-evidence-map.md` | this summary |

Results file of the run: `Tests/TestResults/q12-addressed-delivery.trx`;
the neighbouring ones: `Tests/TestResults/q12-neighbours.trx`.

## Limits of the claim — what is NOT proven

* This is a **narrow** ground: one case with two recipients. **General admission**
  **of domain ranking functions is not confirmed** and not claimed.
* The identity of the trained state is **composed** from the owner identity in the
  registry and is then only reconciled. **Byte-for-byte preservation of the trained**
  **state is not proven by this.**
* The training writer is part of the **check**, not of the product. It trains with the native
  training of the nearest-neighbour block, but keeps the owner's lesson set itself,
  because **the nearest-neighbour block has no native save and load**.
  Retraining from the check's set is **not a checkpoint of the trainable block**,
  and the absence of native save is **not covered up** by it. The admitted product
  writer belongs to its owner and is absent in this slice.
* A candidate in the form of a JSON record **is not** a checkpoint of the trainable block.
* The Russian–English lesson about milk in the fridge is not needed for this purpose and was not
  added.
* The capability output path of the product host
  (`50.ProductHost/CapabilityServing`) does **not** connect the output ledger yet: it
  takes the flow through its own factory with its own allowed bindings. This is
  separate work, and here it is not claimed as done.

## A foreign defect that was found — not caused by this edit

The neighbouring check `CapabilityResultTranslatorAndDeeperModelTests.DeeperModel_CompletesOneDpoStep`
fails with the refusal `DPO_PAIR_ADMISSION_MISSING: A DPO pair admission passport is
required before trainer mutation.`

Why this does not come from this edit — the evidence:

* there is one changed product file (`18.CapabilityTraining/DefaultLogicalCapabilityTrainer.cs`,
  +49/−3 lines), and its diff has **zero** mentions of preference training
  (`DpoTrainer`, `DpoBatch`, `DpoPair`);
* the failed check assembles a set of pairs and makes a preference-training step; in its
  vicinity there are **zero** mentions of the output point, the output ledger and the new metrics;
* the refusal arises in the product gate `RequirePairAdmission(DpoBatch batch)`
  (`11.DPO/DpoTrainer.cs`): the check creates the set of pairs **without** the pair admission
  passport, although it passes permission to change the weights. The last edit of this product file
  was on 9 November, before the present work.

Conclusion: this is a **pre-existing** discrepancy between the check and the contract in preference
training. Mending it is not part of this work order; I pass it to the architect as a separate
work item.

## A documentation edit that is needed but forbidden to me

The directory `docs/**` is forbidden to this executor. I name the edits needed there:

1. `docs/COMPONENT-INTERFACES.md` — add the contract of the output-recording boundary
   (`IAnsweredDeliveryLedger<TOutput>`), the record of an output that took place
   (`AnsweredDelivery<TOutput>`) and the output ledger `KnnAnsweredDeliveryLedger<TOutput>`
   with its two actions: remember an output and pass a confirmed correction
   to the existing coordinator.
2. `docs/ARCHITECTURE.md` — add the link "ordinary output → output ledger →
   addressed-correction coordinator" to the description of the path of trained units, stating
   directly that the ledger is a deterministic link, not a trainable block.
3. Card 74, section Q12 — mark the transfer as done with this narrow
   ground and with the limits of the claim above.
