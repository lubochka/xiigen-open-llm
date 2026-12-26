# Check of the execution of rows 37–56 of the queue of experiments on possible edits

23 October 2026. Checker: Claude Opus 5 in Claude Code, the default model of the session.
This is **a check by reading the already saved results**, and not a repeated run. A repeated
run is forbidden here twice: each card refuses when a results root is found
("the attempt is already issued, keep it and do not launch", "do not delete old experiments"), and the standing
instruction of Luba says "do not touch other experiments and logic". A repetition would require
deleting the recorded evidence.

Why the record: by the correspondence one could not tell "the experiment is performed" from "a file with
the name of a report lies on the disk". Below, for each row the single factor and the actually measured
numbers, read from its own report, are named.

## The outcome

**All twenty rows 37–56** are executed. There are no unfinished executions: among all state files
of these nodes not a single one was found with a value other than "completed"
(the only exception is the node of the checking unit, where the state file has another scheme
without this field, and the three statuses are written in the report itself).

| No. | Node | The single factor | The measured outcome |
|---|---|---|---|
| 37 | AGC1 | the external copy of the first gradient contribution in accumulation is removed | allocated 1 847 691 280 → 1 761 735 608 bytes (−4.652 %); the training is bitwise the same, step 0→1 |
| 38 | FBM1 | the backward broadcast map is not created when both sides do not require a gradient | the training is bitwise the same; the panel 46 of 46 exact signs before and after |
| 39 | QVA01 | an apostrophe inside a word stopped being a boundary of parsing a remark | `brother` was written into the memory instead of `brother's`; after the edit the term is kept |
| 40 | RD01 | sequential reading of a row instead of coordinate copies in summing over an axis | 4.8 % fewer allocations; four losses and the weights matched to the bit |
| 41 | AT01 | direct offsets instead of a coordinate array per element in the attention transposition | allocated 13 640 016 → 12 457 296 bytes (−8.67 %); in time +4.26 ms, an improvement is not claimed |
| 42 | JO1 | the JSON parsing settings are created once, and not for each lesson | 61.7 % less memory for training at a bitwise identical learned state |
| 43 | SC01 | the last target is taken at an input one character shorter | pairs accepted for training 0 of 2 → 2 of 2; 400 updates, 1672 forward, 808 backward — exactly as assigned |
| 44 | IDX01 | the identity index after real training on an example | 11 → 19 right of 24; the cost hypothesis is **not confirmed** in a valid comparison |
| 45 | SEXP01 | the exponential in the backward pass is counted once and remembered | time 39.647 → 27.281 ms; the training is bitwise the same; memory +7 504 bytes (performed on 23.10) |
| 46 | SILU01 | reuse of the denominator of the smoothing function in the backward pass | execution completed, training valid, an improvement in training time |
| 47 | HNQ01 | the query norm is computed once per call of the search method | both arms completed, training qualified, the hypothesis stays open |
| 48 | N61-MODE1 | retention of the learned plan against a competing lesson | after the third lesson the control loses retention, the change keeps it |
| 49 | KR01 | reading the really learned route keys by the ordinary flow | before the lessons both arms refuse at the edge of knowledge; after, the routes differ |
| 50 | PQ01 | the set of pairs of neighbouring query labels is assembled once per answer | 28 right of 32 in both arms; reading memory 3 050 752 → 1 799 040 bytes (−41 %) |
| 51 | HCL01 | the local number is read in its own cluster | 24 trainings, 208 predictions — exactly as assigned; 6→10 against 6→16 on 16 queries |
| 52 | SVD01 | the directed decomposition: source and target instead of source-source | 3→2 right in the control against 3→5 in the change, of 5 |
| 53 | CS01 | skipping future attention cells with the backward pass kept | the training did not change by a bit; the time of four updates 110 → 85 ms |
| 54 | FSR01 | a static field does not require a null check of the receiver | 7 of 11 → 10 of 11 right answers |
| 55 | MB01 | the address of the backward averaging is computed by division | 860 160 bytes less allocated, exactly 21 504 objects of 40 bytes; the training is bitwise the same |
| 56 | AC01 | an extra pass of copying the input in the attention normalization is removed | the training is bitwise the same; the gain on this model is not distinguishable by measurement |

## What this check proves and what it does not prove

It proves: each of the twenty rows has its own report with the named single
factor, numbers before and after and saved raw, and all these nodes are under version control.

It does not prove: that each of them would be reproduced anew today — repeated runs are
forbidden by the cards. It does not prove an independent check: the reports of rows 37–44 and 46–52
were written in former sessions and were not confirmed by a separate checker; rows 45 and 53–56
were performed by this session and also without an independent checker.

The execution index ends with row 56; there is no row 57 in it.
