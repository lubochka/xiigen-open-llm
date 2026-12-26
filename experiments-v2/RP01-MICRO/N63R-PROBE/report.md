# N63R-PROBE: the same factor of eviction, but on a really trained "before"

This is a diagnostic instrument and not an experiment of the queue. The card `N63-AR-CAP` did not
change and was not repeated: its nine updates are performed separately, the result is in
`experiments-v2/RP01-MICRO/N63R/results/`.

## Why it is needed

The card has only nine updates. At such a volume the model has **zero** right
tokens of the answer both before and after, and under Luba's rule such a verdict about training
is invalid. The instrument makes the "before" really trained and only then
measures the same single factor, the policy of eviction from a common memory of two
records.

## What is done

The copies `ReplayBuffer.A.cs` and `ReplayBuffer.B.cs` are taken without changes. The order:

1. the common teacher CODE_Q: 1000 updates on A01/A07, the loss 6.7940 → 2.7084;
2. the state is saved by the real mechanisms (the weights + the moments of the optimizer);
3. the teacher of the other domain, BUG: 400 updates on B01/B02, the loss 6.5655 → 2.8022;
   then both groups are added to both copies of the buffer;
4. both arms are restored from one trained state and went through a **long**
   phase of new lessons: only on it can forgetting show itself at all;
5. a control arm **C** is added: the data are as in A (without a repetition), but there are as many
   updates as in B. It separates "more updates" from "the content
   of the repetition". Arm C is forbidden in the card, here it is needed for honesty.

The first loss matched to the digit in all three arms, 4.097212, so the starting
state was really the same.

## There is a training before the phase of new lessons

| Row | NLL | Right tokens of the answer |
|---|---|---|
| A01 (old lesson) | 2.862940 | 23 |
| A07 (old lesson) | 3.252996 | 22 |
| EO02 (examination, old rule) | 3.734772 | 15 |
| EO01 (examination, old rule) | 4.761489 | 6 |

This is a successful training "before": 45 right tokens on the old lessons against
zero on the untrained base.

## The main measurement: A07, the lesson whose place only arm B kept

| State | NLL of A07 | Right tokens |
|---|---|---|
| The untrained base W0 | 6.941995 | 0 |
| The trained "before" | 3.252996 | 22 |
| After A: the original FIFO, 800 updates | 5.588743 | 2 |
| **After B: a place for the domain, 1200 updates** | **3.593689** | **15** |
| After C: the control, the same 1200 updates without a repetition | 5.751105 | 4 |

Arm B kept 15 of 22 right tokens and almost did not lose the likelihood.
Arms A and C collapsed to 2 and 4. The control C proves that the matter is in **the content
of the repetition** and not in the number of updates.

The examination of the old rule confirms it: EO02 trained 3.734772 / 15 right →
A 5,683662 / 1, **B 3,964404 / 15**, C 5,706138 / 3.

## The deteriorations side by side

| What got worse | The trained "before" | A | B | C |
|---|---|---|---|---|
| A01, NLL / right (it is not in either buffer) | 2.862940 / 23 | 5.844672 / 2 | 5.328763 / **1** | 5.933332 / 2 |
| N01, a new lesson | 5.912074 / 0 | 1.861159 / 22 | 2.333224 / **18** | 1.643243 / 24 |
| N02, a new lesson | 6.219554 / 0 | 1.838808 / 28 | 2.122250 / **25** | 1.620443 / 28 |
| EO01, NLL / right | 4.761489 / 6 | 5.730533 / 1 | 5.598339 / **0** | 5.802862 / 1 |
| EN02, examination of the new | 6.207363 / 0 | **5.144570 / 3** | 5.300626 / 1 | 5.287029 / 1 |

A repetition protects only what lies in the buffer: A01 is forgotten in all three arms, and
in right tokens B is even worse there. B masters the new lessons more weakly than A and C:
this is the direct price of mixing in an old row.

## The price

| Resource | A | B | C |
|---|---|---|---|
| Updates | 800 | 1200 | 1200 |
| Training tokens | 63 600 | 118 800 | 95 400 |
| Time, ms | 12 217.55 | 28 327.05 | 17 791.14 |
| Processor time, ms | 10 406.25 | 22 125.00 | 16 484.38 |
| Memory allocated, bytes | 5 863 987 776 | 12 124 886 728 | 8 795 992 464 |

The peak memory of the process is 70 754 304 bytes, one common for all the arms. One process and
the order A→B→C: the time and the memory are kept as observations with a causality that is not
established.

## The conclusion

On a trained "before" the factor gives a real, measurable gain in the preservation of a lesson
of its own domain: 15 right tokens against 2 for the original FIFO and 4 for the control with
an equal number of updates. The price is noticeably worse new lessons, twice as many
updates and twice as much memory, and no protection for a row that did not get into the buffer.
Not one row reproduced the complete answer in any state, so this is
a preservation of a partial skill and not a command of the task. The product code is not changed,
`AutonomousTrainer` was not called, nothing is accepted into the canonical tree.

The raw data: `results/n63r-probe.json`. The logs: `build.log`, `cycle.log`, `run.log`.
