# Check of the execution of rows 01–36 of the experiment queue: by commits and by measurements

23 October 2026. Checker: Claude Opus 5 in Claude Code, the default model of the session.
A continuation of [the check of rows 37–56](execution-verification-37-56.md).

The check is double, as the order of work requires: **by the commit history** — with which commit
the result of a row got into the branch, and **by substance** — whether its report has a real before-and-after measurement
on two arms. There are no repeated runs: the cards refuse when a results root is found and
forbid deleting old experiments.

**Important about the numbering.** The number in old commit messages ("17th experiment results") is
a counter of the runs of former sessions, and not the row number of the index. They diverged: for example row
19 came with the commit "17th", row 20 with the commit "18th". Therefore a gap of a number in the commit
messages means nothing by itself; one must reconcile the node path, which is done below.

## The outcome

**All rows 01–36** are executed. Two of them were unclosed and were closed today: row 10 did not
have its own report and verdict, row 11 had no node at all — it also could not
take place while there was no accepted trained parent from row 10.

| No. | Node | Result commit | The single factor → the measured outcome |
|---|---|---|---|
| 01 | N-KU-01 | `9622b575a6` | the label of the do-while loop in the trained decision table |
| 02 | NEURAL-FROZEN-TRANSPOSE-01 | `c7da8e20d3` | the real transposition of the frozen base |
| 03 | BPE01 | `0b76ab950d` | a copy at no match in the vocabulary training |
| 04 | N62-R1 | `883496bca1` | the price of the frozen base check |
| 05 | N62-R2 | `66947785d1` | the number of arrays in preference training |
| 06 | E-OPT-STEP | `827a1acdbe` | the optimizer step |
| 07 | LF-03 | `6e3e886493` | the copy of the initial gradient |
| 08 | N63I | `dd150aa521` | input length; the former setup, the learning goal stayed open |
| 09 | N63R | `fb9175cc75` | replay capacity |
| 10 | PA01 | **`1acbfeeb94`** | acceptance of the candidate → the search chose set 1 against 2, step 0 against 1000, right signs 0 of 40 against 3 of 40 |
| 11 | N63IL | **`c58d08bcc2`** | dropping a row that does not fit → 0 updates against 200, right signs 3 of 42 against 4 of 42 |
| 12 | N63C | `256f603e70` | collision of corrections → the T1 margin 0.2279687 → 0.2314248 |
| 13 | WT01 | `43cb1c40a7` | 15 classes against 17 → right routes 2 of 6 against 4 of 6 |
| 14 | WM01 | `43cb1c40a7` | the indent as a feature → updates 0 against 1, right 0 of 4 against 2 of 4 |
| 15 | N60-E1 | `26332500f7` | admission of the checking unit → the paraphrase is accepted, the loss is missed |
| 16 | N61-REF-CACHE | `0cf3634ce0` | reuse of the reference → 8 phases against 6, time 6 651 ms against 3 051 ms |
| 17 | N61-MODE1 | `4f35cb71b3` | retention of the plan → the control loses retention, the change keeps it |
| 18 | T-TRAIN-CONTEXT-01 | `2297566a5c` | the learning context → `book` against «книга» (book) on four questions |
| 19 | MS01 | `f9cd4029d3` | the answer mask → D1 +0.0078 against −0.0133 |
| 20 | MC01 | `38dd9fed12` | carrying over the optimizer memory → exam 3 → 2 against 3 → 3 |
| 21 | PD01 | `4e993a33c9` | the own length of the pair → the learning signal matched within the precision |
| 22 | OR01 | `fd12a0ca4d` | the order of preferences and lessons → the weight shift 0.03162499 against 0.03161401 |
| 23 | KHC | `213f0c9b05` | one tree when preparing a row → no answers before, 4 of 4 after in both arms |
| 24 | KHE | `c8b0d8a029` | admission by fit rows → retention of own answers 0 of 4 against 4 of 4 |
| 25 | KGB | `6f07624056` | a walk along the row → quality 2 of 2 in both, calls of the section equal |
| 26 | RMS01 | `7a9fa58d55` | arithmetic without a coordinate array → the quality did not change in either arm |
| 27 | TS01 | `b1f41cae62` | one copy of the vocabulary per preparation → quality 2 of 2 in both |
| 28 | BW01 | `7a9fa58d55` | weighted chunks → vocabulary 320 and 64 merges in both, the same fingerprint |
| 29 | WK01 | `31b8888a8a` | separate feature keys → 3 right routes of 6 in both |
| 30 | WC01 | `1fa9bac16f` | the features are computed once → 4 of 4 in both |
| 31 | NH01 | `885745ba5c` | only the evaluated rows → 33 of 33 before and after in both |
| 32 | MKSC01 | `3acae42f7e` | the scope of the outer method → right 2 against 4 of 4 |
| 33 | RPE01 | `d2ec9b3091` | a frequency table at training → «9-4» wrong → right after 400 steps |
| 34 | AST01 | `d2ec9b3091` | a cache of neighbouring nodes → 12 of 16 in the narrow, 7 of 16 in the wide, identical in the arms |
| 35 | NG01 | `70062c090a` | the label of the protection from a null reference → 3 against 4 right of 4 |
| 36 | BR01 | `70062c090a` | counting executable merges → learned `//` against `=>`, tokens 12 → 12 against 12 → 9 |

## What this check proves and what it does not prove

It proves: each row has its own commit with which its node and result got into the
branch, and its own report with the named factor and the numbers of two arms.

It does not prove: reproducibility today — repeated runs are forbidden by the cards. It does not
prove an independent check: the reports of rows 01–09 and 12–36 were written by former sessions and
were not confirmed by a separate checker; rows 10 and 11 were performed by this session, also without
an independent checker.
