# A corrected description of the resource limit of the experiment about a cached reading of a trained state

28 October 2026. This is **a correction of the description of already recorded numbers**, and neither a new experiment nor
a new measurement. The model was not started: zero forward passes, zero backward passes,
zero generations, zero updates of the optimizer. Not one historical file of the attempt is
rewritten or deleted; the report of the experiment itself is left exactly as it was written.

## The source of the numbers

| What | Value |
|---|---|
| Original report | `experiments-v2/RP01-MICRO/P0901/results/attempt-0001/report.md` (left without changes) |
| Fingerprint of the original report (SHA-256) | `d01ee3a5b3592d86e5dd47316a4ee285328bd94baf6273fc92bb2cbab481db91` |
| Size of the original report | 26 390 bytes |
| Original file of the readings | `experiments-v2/RP01-MICRO/P0901/results/attempt-0001/metrics.json` |
| Fingerprint of the file of the readings (SHA-256) | `5794aa69922f20a37a2881231fb7cf8c8c299df8e458d0b8e0f074114e93fca8` |
| Size of the file of the readings | 45 766 bytes |
| Where exactly in the report | line 122 ("22 928 bytes per call") and line 144 (the second proposed candidate) |
| Where the counters stand in the host of the experiment | `experiments-v2/RP01-MICRO/P0901/Program.cs`, lines 510–530 and 535–560 |

## What was said inexactly

The report of the experiment wrote: the path of the cache "allocated 91 712 bytes more over four calls, that
is, 22 928 bytes per call". The division by four is performed rightly here, but the name
of the result is not right. 22 928 bytes is **a quarter of the difference between two wide windows
of the measurement** and not a measured constant size of one call of a reading with the cache.

## Why the windows are wide

The counter of the allocated memory is switched on **before** the whole arm and taken **after** the whole
arm. Therefore not only the call of the model itself gets into each window but also all
the wrapping of the row:

| What gets into the window | Arm of the full pass | Arm of the empty cache |
|---|---|---|
| Creation of the numbers of the characters of the prompt | yes | yes |
| Creation of the input tensor | yes | yes |
| Creation of the store of keys and values itself | no | yes |
| Two queries of the length of the store (the guard of the beginning and of the end) | no | yes |
| Assembly of the reading of the row: the slicing of the numbers by positions, the search for the main candidate, the decoding of the answer | yes | yes |
| The stopwatch of one call | yes | yes |
| The update and the reading of the indicators of the process at the end of the arm | yes | yes |

The wrapping of the arms is **different**: in the path of the cache the window additionally contains the creation of the store,
its release and two queries of the length. The experiment did not take a separate baseline of the wrapping,
therefore it is impossible to separate the payment for the call itself from the payment for the wrapping by these numbers.

Hence a direct consequence: 91 712 bytes is an honestly recorded difference of **two windows**, and
22 928 is simply this difference divided by the four rows of the panel. Neither the one nor the other is
a measured size of one call.

The arithmetic estimate of the data of the store themselves from the report (1 layer × 2 heads of keys and
values × 21 positions × 16 numbers × 4 bytes × 2 arrays = 5 376 bytes per call) remains
a **computed** and not a measured quantity: it explains the order of the number but is not obtained
by a counter.

## What to do with the second candidate of the report

The second candidate of the report, "to fix the observed payment of the path of the cache (22 928 bytes per
call with an input length of 21) as the expected quantity", **must not be applied in this form**.
The reasons, each of which is sufficient by itself:

1. The number being pinned is obtained from the difference of wide windows, and it was going to be called the payment
   for one call. The check would then guard not what its name promises.
2. The wrapping in the two windows is different and is not subtracted, therefore the 22 928 also include the payment for the wrapping
   of the path of the cache and not only the payment for the reading itself.
3. The number is taken by **one** run and averaged over four rows. The spread was not estimated,
   there were no repetitions, therefore the "expected quantity" has neither boundaries nor an error.
4. The quantity depends on the length of the input (21 characters), the number of layers and the number of heads of keys and
   values. A pinned number without these conditions will begin to fire falsely at the very first
   change of any of them.

The recorded numbers are at the same time kept as **a historical observation together with its
limit of measurement**: 91 712 bytes of difference of two windows over four rows in one run.
This is an observation and not a norm.

## What will be required for an honest resource measurement

| Requirement | What exactly needs to be done |
|---|---|
| A fixed window and unit | Declare in advance what exactly enters the window and to what the number refers: to one call, to one row or to the whole arm |
| A taken baseline of the wrapping or an identical wrapping | Either measure the wrapping separately and subtract it, or make the wrapping of both arms identical byte for byte and say this directly |
| A limit from repeatable measurements | Take the boundary from several runs with an alternation of the order of the arms and a visible spread, and not from one average |
| Separate indicators | The time, the processor time, the peak of the working set of the process and the allocations of managed memory are **four different quantities**; they must not be mixed, and one must not be derived from another |
| Named conditions | The length of the input, the number of layers, the number of heads of keys and values and the bit width of the numbers are written next to the result |

Until these conditions are fulfilled the state of the resource axis of the path of the cache is **not measured**.

## The limit of this record

This record changes only **the name and the limit** of already recorded numbers. It does not change
the algorithm of the cache, does not add measurements, does not improve the training and does not close the omitted
control with zero adapters: as it was, so it remains "not measured". The main
result of the experiment, the bitwise match of the numbers of the two paths of reading on all 21 504
compared numbers, is not touched by this record and remains in force.
