# The passport of the third attempt of the experiment about the warm start of a trial network

## Why a third attempt and not a write into the second

In the directory of the results of this experiment two attempts lay at the moment of the beginning of the work:
the first of nineteen files and the second of forty-five. The inventory of the repository showed
that **all** these files are tracked, that is, they are published
evidence. One must never write into a tracked attempt: a write erases
other people's published bytes. The first free number is the third, and this directory
is it.

The rule by which the number is chosen: before writing, check which attempts already
exist and which of them are tracked by the repository, and take the first free
number. The number is declared in the harness by one value, from which both the directory
being written to and the number field in all the receipts are derived, therefore they cannot diverge.

## What this attempt adds to the two former ones

The audit of the ninth of November added exactly thirteen lines to the card of the experiment and named in
them a concrete remainder of the measuring instrument of the second attempt: the finiteness of the numbers is computed
but does not govern the verdict. It is checked against the bytes of the previous program: the twelve
checks of the completeness of the comparison stand in lines 520–538, and not one of them is about
the finiteness; the verdict of the training fitness in lines 660–664 depends only on these
checks, on the fitness of the start and on the presence of an acquisition in at least one arm;
the count of the finiteness of the weights stands separately in line 1062 and is not part of this chain.

The third attempt makes the finiteness of the final state and of all the readings of **each**
arm a governing condition of the fitness of the comparison and proves this by a distinguishing
control with deliberate corruption in two places.

## What was not changed in this attempt

The product code was not changed. The first and the second attempts were not changed by a single byte:
the negative control corrupts a copy of the snapshot of the state in memory and not a file on
the disk. The card of the experiment, the index of the experiments and the registry of transfers are not
edited by this attempt. It did not create its own, third copy of the network: the published copy
of the second attempt is taken as it is, in the mode of the right order of the derivatives.

## How it is proved that this is the same experiment and not a similar one

Four fingerprints of the states matched the published fingerprints of the second attempt:
the reconciliation gave a full match of all four.
The fingerprint is computed over the raw bytes of the snapshot of the weights in the same way as in the second
attempt, otherwise the reconciliation would be impossible.

- the initial state: `9d356f4e165b89d6387af3fe42e018bcec289f40a0f5fff4c849823aae1b0e6a`
- the warm state: `40e731b8c8fcb42fa467bb6f71f3adee8e48343364885bd6f644e94fb8db79fa`
- after the cold arm: `4d388f41bbbd90df8d73c5378d0e1aa5e965d367e1e037c16cafeeb57d9631c4`
- after the warm arm: `56078ceac5c151bf67671338113882a8359385d84643cbf7d6f52f6ccc67af75`

## The composition of the files of this attempt

- `passport-attempt-0003.md` is this passport.
- `overlap-and-ceilings.json` is the limits of distinguishability of the panel and the intersection of the exam
  with the training, computed before any comparison of the arms.
- `arms.json` is the frozen set, the panel, the fingerprints and all the readings taken.
- `negative-control.json` is the distinguishing negative control of the measuring instrument.
- `metrics.json` is the measurements, the budget, the price separately and the verdicts of the two contracts.
- `status.json` is a short receipt of the state.
- `report.md` is the Russian report.
- `raw/run-train.stdout.txt` is the protocol of the run.