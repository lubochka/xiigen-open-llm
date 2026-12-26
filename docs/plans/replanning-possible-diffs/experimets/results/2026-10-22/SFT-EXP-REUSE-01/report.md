# SFT-EXP-REUSE-01: reuse of the exponential in the backward pass

The experiment "reuse of the exponential in the backward pass"
(number 45 in the execution index). The area is training the model on C# with an ordinary
training pass. The executor is the default model of the session; there was no separate
checker.

**Execution: not started.** The assigned precondition artifact is absent,
therefore the external command of the experiment was not issued: builds 0, forward passes 0,
model updates 0.

**Learning validity: not evaluated.** Not a single training was performed;
there is nothing to compare.

**Hypothesis: open.** The experiment neither refuted nor confirmed a gain; it simply
did not take place.

| Passport | Value |
|---|---|
| Three statuses | `execution_status=NOT_STARTED`, `learning_validity=NOT_EVALUATED`, `hypothesis_status=OPEN` |
| Reason by the card | `DEPENDENCY_NOT_READY` |
| Spending | 0 builds, 0 forward passes, 0 backward passes, 0 updates, 0 calls to the teacher |
| Root of the experiment results | **intentionally not created** — see the section "Why the results root is empty" |
| What was checked by reading only | the pinned sources, the dependencies and the donor weights |

## What this experiment had to check

Inside the private method that computes the loss of the training loop, the exponential
is computed twice: once when summing the denominator, the second time anew when
computing the gradient. The single factor of the experiment is to compute it once,
keep it in an array as long as the vocabulary and take the ready value in the second loop.

The expectation of the card author is arithmetic: for N shifted rows and a vocabulary V
the original arm makes 2NV exponential computations, the changed one NV; together with
the cross-entropy the named loss operations go from 3NV to 2NV. For
four lessons at N=35 and V=256 this is 107 520 against 71 680. In exchange an
array of 4096 bytes appears for four updates. What outweighs — the gain in time
or the added memory — the run was to show.

Both arms are obliged to train **from one and the same accepted trained
parent**, otherwise the comparison loses its meaning: different starting weights would give
a second independent factor.

## Why the experiment did not take place

The card names exactly one precondition and forbids looking for a replacement for it.

> Prerequisite only the concrete PA01: `PA01/results/status.json` has
> `technicalStatus=COMPLETED` and `handoffReady=true`, the handoff/source receipts
> exist and match the reader. If not — DEPENDENCY_NOT_READY,
> 0 build/Forward/updates
> — the card of experiment 45, line 74

A second, even stricter line of the same card requires the common module
for reading the accepted parent to be **a bytewise copy of the actually executed**
producer experiment, with the hash from its own receipt:

> The module SftAcceptedParent.cs is a bytewise copy of **the actually executed
> PA01** with the hash from its source receipt … Do not replace the module with a direct
> LoadCheckpoint donor.
> — the card of experiment 45, line 62

That is, what is missing here is not a tool, not a library and not an installation.
What is missing is the result of another experiment of the programme, which has not yet been executed.
Writing such a module oneself is impossible by definition: a copy of
what really ran is required, together with its receipt.

### Evidence

| Check | Result |
|---|---|
| The execution index row for the experiment "acceptance of the trained parent" (number 10) | `DESIGNED_NOT_RUN; точные host, entry, inputs и бюджет назначены` (the exact host, entry, inputs and budget are assigned) |
| Directory `experiments-v2/RP01-MICRO/PA01` | absent (`find … -maxdepth 1 -iname "PA01*"` → 0 matches) |
| State file `PA01/results/status.json` | absent |
| Handover `PA01/results/accepted-parent-handoff.json` | absent |
| Mirror of the results of experiment number 10 | absent in `results/2026-10-18|19|20` |

Limitation: these checks prove the absence of the artifact on the disk and
the assigned status in the index. They do not prove that experiment number 10
is impossible — only that it has not been executed yet.

## The exact producing experiment and the expected evidence

The recovery contract requires naming the producer by name, and not
advising to "find a trained model". I name it.

**Producer:** the experiment "accept a trained SFT candidate and choose it as the
parent of the next start" (number 10 in the execution index, card file
`PARENT-ADOPTION-01.md`). Its own first screen says:
`DESIGNED_NOT_MATERIALIZED / NOT_RUN`, "The H files are not created now", and directly
requires **a separate direct assignment of exactly this experiment** before any
implementation, build and training.

**The expected evidence after its execution:**

1. `PA01/results/status.json` with `technicalStatus=COMPLETED` and
   `handoffReady=true`;
2. `PA01/results/accepted-parent-handoff.json`, created once, with the path and
   the hash of the manifest of the accepted parent;
3. the accepted set at the address
   `PA01/repos/B/training-artifacts/models/code-documentation/sft/rp01-ingress-h16/v1/checkpoints/000002`
   with the role "imported checked snapshot", optimizer step 1000 and
   the scheme `rp01-reviewed-sft-accepted-bundle-v1`;
4. the actually executed module `PA01/host/SftAcceptedParent.cs` together with
   the receipt of its sources — it is exactly its bytewise copy that experiment 45 takes;
5. the expected fingerprint of the model state
   `db44f1a437653299b345dc83c85523aad1ba1c55d3285865fe92501e5e78e386`.

Experiment number 10 is not part of the assigned sequence (it started from
number 37), and its own card forbids execution without a separate
direct assignment. Besides, it has one single attempt: any
created results root forever means "the attempt is spent".
Therefore executing it along the way, to unblock experiment 45, is not allowed — that
would burn its single attempt outside its own assignment.

## Why the results root is empty

The card of experiment 45 sets:

> **Any already existing R, results/study/claim/arm/raw/partial inside
> it, even without an H claim, means ALREADY_ATTEMPTED:** keep it and do not
> launch the preparation/build/model.
> — the card of experiment 45, line 110

If I had written this report inside `experiments-v2/RP01-MICRO/SEXP01/results/attempt-0001`,
experiment 45 would have become "already executed" forever — and after the missing
artifact appears, it could not have been performed. Therefore the results root of the experiment and
the host directory were not created at all, and the documentary record lies here, in
the allowed results mirror. For experiment 45 this keeps the attempt whole.

## What is already ready for the experiment

So that the experiment can be performed at once when the missing artifact appears, everything
else was checked by reading and has no divergences. Not a single build and not
a single call to the model were performed at that.

| What was checked | Result |
|---|---|
| The pinning commit of the sources `fb9175cc752d41e1cb525e0609b7c96140940217` | present in the repository |
| 81 copies of the sources of the continuous learning library | match the pinned state bytewise |
| 6 files of the training loop, including the changed one | match the pinned state bytewise |
| 28 needed ready assemblies | present, the fingerprints matched, divergences 0 |
| Donor weights (43 500 bytes) and optimizer state (1112 bytes) | present as real bytes, the fingerprints matched |
| The text of the single factor in the private loss method | read; the place of the edit is unambiguous |

In other words, exactly one thing is missing: the accepted trained parent, which
experiment number 10 is obliged to produce.

## What is next

1. Experiment 45 stays **open** and waits for its artifact; its attempt is whole.
2. Only the execution of the experiment "acceptance of the trained
   parent" (number 10) can unblock it, and it requires a separate direct assignment by Luba.
3. The assigned sequence continues with the next experiment in order —
   "reuse of the sigmoid in the backward pass" (number 46), which
   does not depend on the missing artifact.

## The limits of this record

The record proves the absence of the assigned artifact and names its
producer. It does not claim that the hypothesis of experiment 45 is wrong, that a gain
is absent or that the experiment ever failed: it was not performed. The numbers 2NV,
NV and 107 520 against 71 680 are taken from the card as the author's expectation, and not as
a measurement.
