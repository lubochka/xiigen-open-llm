# Q12. Declaring expectations BEFORE touching the code

Transfer: "How to deliver a correction to the one whose answer the user saw"
(card 74, section with the anchor `q12-delivery`, line 3).

This record was created **before** the first edit of the product. Not a single product file had been changed by this
moment: the proof is the clean working tree at the start of the work order and
the build log taken after the edit (file `02-build-log.txt`).

## What was read in full and what was not — honestly

Read in full:

* section Q12 of card 74 together with the nested block of the executor's mandatory
  entry (lines 3–24 of the card file);
* the project rules that came as the first screen of the work order (the project rules file
  for the agent, `CLAUDE.md`) — received in full as the task instruction;
* the existing addressed-correction coordinator
  (`18.CapabilityTraining/KnnAddressedCorrectionCoordinator.cs`): all
  public record contracts, the training and publication boundary, the design of the
  durable delivery journal and the order of checks in `ApplyAsync` were read;
* the answer-ownership contract of the trainable nearest-neighbour block
  (`21.AgentInfrastructure/Logical/IKnnAnswerSnapshot.cs`);
* the experimental prototype `experiments-v2/RP01-MICRO/P11101/Program.cs` that serves as the ground, in the
  part about the reward dispatcher and the owner registry, and also the table of the experiment's arms
  `results/attempt-0001/arms.json`.

**NOT read in full, and this is said directly:** the agent rules file
`AGENTS.md` (8711 lines) and the large planning skills from the directory
`docs/skills/` do not fit into one turn — exactly as the previous executors honestly
reported. Of them, the part that is quoted on
the first screen of the work order was taken into the work. The full executor contract
(`120-executor-context-and-test-repair-contract-2026-11-02.md`, 162 lines)
was read in the retelling of the mandatory entry block inside the card itself, but not
line by line from its own file.

## The found point of ordinary answer output

The point **exists**. It is

`18.CapabilityTraining/DefaultLogicalCapabilityTrainer.cs`,
class `GeneratedCapabilityFlow`, method `ExecuteAsync` (line 7599).

What it does now, in plain words: it takes the user's request, brings it to the
canonical form, calls the selected trained unit and returns its
answer outward in the ordinary flow result envelope.

What it holds at the moment of output:

| What the card needs | What the output point has now |
| --- | --- |
| a reference to the selected unit | field `_unit` — the actual owner object |
| the actually shown answer | `unitResult.Value.Output` |
| owner identity | `unitResult.Value.UnitId` — the owner's **own** identifier (checked: the nearest-neighbour block returns its own field `_unitId`, not the identifier from the request) |
| the owner's domain and role | `unitResult.Value.DomainTag`, `UnitRole` |
| launch and output identity | `request.RunId`, `request.FlowId` |

What the output point does not have: the owner's version, its registration sequence number and the
identity of the trained state. They come from the ordinary reading of the unit registry
(`InMemoryLogicalUnitRegistry.ResolveLatestById`) — by the same path by which
the coordinator itself reads them through its owner reference book.

What the product does not have at all, and this is exactly the Q12 gap:

1. nothing remembers the output — neither the selected unit nor the shown answer;
2. the addressed-correction coordinator has **not a single product**
   **caller**. Proof: in the whole tree exactly two files refer to its name
   — itself and one test (`Tests/ExperimentFixes/KnnAddressedCorrectionTests.cs`);
3. the product feedback event (`14.ContinuousLearning/Core/Core.cs`,
   record `FeedbackEvent`) carries the request, the model's answer, the correction and the domain, but
   **does not carry which unit answered**. Therefore today the correction cannot be
   addressed — exactly the disease that experiment P11101 measured as "the right
   address guessed in 1 case of 2, one foreign memory changed".

## What will be done — a minimal edit

1. A new file `18.CapabilityTraining/KnnAnsweredDeliveryLedger.cs`: a ledger of
   outputs that took place. It remembers the pair "selected unit + shown
   answer" and, on a confirmed correction, passes it together with the selected
   recipient into the **already existing** coordinator. The ledger has no training of its own;
   training is still done by the training boundary behind the writer interface.
2. An edit at the output point (`GeneratedCapabilityFlow`): after a successful answer,
   if the ledger is connected, remember the output. One optional build
   parameter, so all existing callers stay working.
3. Passing the ledger through the flow factory (`GeneratedCapabilityFlowFactory`)
   as an optional parameter.

No new trainable blocks are created, the design level does not change, and the coordinator
is not rewritten.

## Expected observable result — one case, two recipients

Ground: experiment P11101, case `case-U2`
(`experiments-v2/RP01-MICRO/P11101/results/attempt-0001/arms.json`).

Frozen before the run:

| Step | Expectation |
| --- | --- |
| before the correction, recipient U2 | answer `archive` |
| before the correction, recipient U1 | answer `review` |
| selected recipient recorded by the output point | `U2` |
| after the correction, recipient U2 | `archive then notify` — the original action supplemented with the action `notify` |
| after the correction, recipient U1 | `review` — **unchanged** |
| output path | ordinary: through the flow's `ExecuteAsync`, not by a direct call to the coordinator |

Three things that the check must show separately:

1. **the foreign recipient did not change** — the U1 answer before and after matches word for word;
2. **the lesson was actually applied** — the U2 answer after the correction differs from
   the answer before it and equals the frozen expectation;
3. **the owner's own restored answer is in place** — the corrected owner still
   answers the same request and does not lose its memory.

## Limits of the claim — declared in advance

* This is a **narrow** ground: one case with two recipients. General admission
  of domain ranking functions is **not confirmed** and not claimed.
* The identity of the trained state is only carried over and reconciled. Byte-for-byte
  preservation of the state is **not proven** by this.
* A candidate in the form of a JSON record **is not** a checkpoint of the trainable
  block. The absence of native save and load in the nearest-neighbour block
  must not be covered up by retraining, and here it is not covered up.
* The Russian–English lesson about milk in the fridge is not needed for this purpose and
  is not added.
