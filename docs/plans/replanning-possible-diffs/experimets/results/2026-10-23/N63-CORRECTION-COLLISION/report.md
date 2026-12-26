# N63-CORRECTION-COLLISION (row 12): a documentary mirror: both arms are measured

23 October 2026. The full report and raw:
[the run report](../../../../../../../experiments-v2/RP01-MICRO/N63C-PROBE/results-03/report.md),
[the summary of the numbers](../../../../../../../experiments-v2/RP01-MICRO/N63C-PROBE/results-03/n63c-probe.json),
[the course of the work](../../../../../../../experiments-v2/RP01-MICRO/N63C-PROBE/results-03/progress.log).
The card's own attempt was not repeated and is kept untouched in
[`N63C/results`](../../../../../../../experiments-v2/RP01-MICRO/N63C/results).

## What was not right

Row 12 **did not pass**: its own report says "arm B was not executed" and "this is not
a valid learning test". Of the four assigned updates two were performed, of the thirty-six
reads eighteen, and there were zero right answer signs in all states, because
four updates at a rate of 1e-5 give no learning. A mechanical refusal is kept separately:
the native writer of the randomness state accepts only the canonical file name, and item 7
of the card required another name — the requirements are incompatible.

The last attempt of the card's instrument failed on a lock of the output file by a former hung
run. That process had long ceased to exist; the build passed, and the run took place.

## What is measured now

Both arms were restored from one and the same **really trained** state
(0 → 22 right signs of 23 in 60 lessons), got the same correcting step of preference
training and then 20 lessons each, equal in number: A with the outdated wrong text,
bytewise equal to the rejected side, B with the corrected one.

| State | Right T1 | Margin of the right over the wrong |
|---|---|---:|
| Untrained base | 0 of 23 | +0.2279687 |
| Acquired behaviour | 22 of 23 | +0.8254118 |
| A after the correcting preference | 22 of 23 | +0.8356108 |
| **A after the outdated lesson** | **20 of 23** | **−0.6125487** |
| B after the correcting preference | 22 of 23 | +0.8356108 |
| **B after the corrected lesson** | **22 of 23** | **+0.8769186** |

The correcting preference gave numbers identical to the last digit in both arms — so
only the source of the lesson creates the difference. The outdated lesson **reverses** the lawful margin;
the corrected one keeps it.

## The deteriorations

On the exam rows the picture is the opposite: arm A improved the surprisal of both (Q1
6.7388 → 6.2908; Q2 6.4020 → 6.0768), and arm B worsened both and **lost one right
sign on Q2** (2 → 1). Neither arm has right signs on Q1 in any state.
There is no full right answer anywhere.

## The limits

This is the card's instrument, and not its own run: the card did not change, its attempt was not
repeated. The instrument declares its differences itself: the acquisition training rate 0.003 instead of
1e-5, 60 acquisition lessons, 20 lessons per arm instead of one, an added state of
acquired behaviour. Without them "before" is empty and there is nothing to measure. Arm B retrains exactly
the text that was acquired, therefore its retention is almost trivial; the measured quantity is
the destruction force in arm A. There was no independent check; the product code is not changed.
