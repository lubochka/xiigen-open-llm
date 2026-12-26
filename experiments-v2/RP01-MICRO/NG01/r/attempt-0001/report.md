# NG01: the influence of a numeric pattern on the training of a null-guard advice

execution_status: `COMPLETED`. The build, arm A and arm B are performed once each, the status is `A-and-B-completed`.
learning_validity: `VALID_FOR_NAMED_UNIT`. The unit is a native copy of `FileActionKnnPredictor`, k=3, 30 features. The memory grew from 0 to 12 rows in both arms; before the training the guard closed all 4 logical queries (`rowsBefore=0`, `guardBlocked=4`), after the training 4 real `Predict` were performed in each. The raw before/after are `arm-A.json`, `arm-B.json`.
hypothesis_status: `SUPPORTED_FOR_NAMED_METRIC`: the correctness of the actually used training labels and the answer on the target query.
The sources: `source-origin.json`, `arm-A.json`, `arm-B.json`, `events.jsonl`, `status.json`. There are no arms that were not performed.
The domain: programming in C#, the recognition of a needed protection of a nullable receiver. The executor: the default model of the session (Claude Opus 4.5 in Claude Code).
The check: a self-check against the saved raw data; it is not called an independent review.
The source: commit `0b76ab9…`, blob `ef7a88a3…`, `FileActionKnn.cs::ActionLabelGenerator.Label`.

## What was compared

A is the original label: any `IsPatternExpression` inside `if` is considered a sign of a check for null. B: only a direct relational pattern on a parameter written as `int` is excluded. One `Train` on 12 sources; 30 features, k=3, the vectors of the queries matched bit for bit.

## The actual answers

| Query | A before | A after | B before | B after | Gold |
|---|---|---|---|---|---|
| Q1, null risk | closed by the guard | ADD_METHOD | closed by the guard | **ADD_NULL_CHECK** | ADD_NULL_CHECK |
| Q2, null literal | closed by the guard | ADD_METHOD | closed by the guard | ADD_METHOD | ADD_METHOD under the current policy |
| Q3, type pattern | closed by the guard | ADD_METHOD | closed by the guard | ADD_METHOD | ADD_METHOD under the current policy |
| Q4, nullable int | closed by the guard | ADD_METHOD | closed by the guard | ADD_METHOD | ADD_METHOD under the current policy |

| Indicator | A | B |
|---|---:|---:|
| Right training labels | 9 of 12 (T01–T03 are wrong) | **12 of 12** |
| Right answers after the training | 3 of 4 | **4 of 4** |
| Target class null-guard | 0 of 1 | **1 of 1** |
| Controls Q2–Q4 | 3 of 3 | 3 of 3 |
| Rows in the memory before → after | 0 → 12 | 0 → 12 |
| Allocated in the training section, bytes | 221 720 | 220 296 (−1 424) |
| Time / processor, ms | 52.60 / 15.63 | 29.62 / 31.25 |
| Payload of the rows, bytes | 1 488 | 1 488 |

## The useful effect and the deteriorations

The useful effect: the teacher stopped making mistakes on three rows of the family "an irrelevant int" (9 of 12 → 12 of 12); the student gave the right answer on the target query (0 of 1 → 1 of 1) without a false ADD_NULL_CHECK on the controls. 1 424 bytes less are allocated (−0.6%).

Deteriorations: not one measured. The processor 15.625 → 31.25 ms is one and two steps of the counter, the resolution of the meter. The wall time 52.6 → 29.6 ms is an observation of one cold process. The peak memory, the retained heap, VRAM and the end-to-end quality of RP01 are not measured.

## The border and the candidate

This is not a full null analyzer: receiver binding, dominance, local functions, composite patterns, the alias `System.Int32` are not solved. This is family recall on the same four structural families and not a generalisation to independent families; `ADD_LOOP` and `REFACTOR_EXTRACT` are not mastered. ADD_METHOD on the controls is the current policy and not a proved usefulness. The full facade was not started, the product code did not change. The candidate is `candidate.md`.

The preparation of the host: there is no PowerShell 7 on the machine, Prepare was started by Windows PowerShell; the same check of the type of the parameter is written as `predefined.Keyword.RawKind == (int)SyntaxKind.IntKeyword`, because the extension `IsKind` for `SyntaxToken` requires a namespace that the pinned file does not import. The factor, the data, k, the features, the budget and the measurements did not change: `preparation-notes.json`.
