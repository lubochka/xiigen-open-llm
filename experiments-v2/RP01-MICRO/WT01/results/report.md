# WIKI-TAXONOMY-01: the new subjects of the domain stopped collapsing into the negative class

The domain: orchestration, the choice of the intention and of the route of the processing of a request (the profile D07 of the dictionary of subjects). In the single index the row is marked "Documentation / Wiki", because the requests of the project wiki are routed; by the acting rule of the dictionary of subjects the subject of a router being trained is orchestration, even when the input asks for a translation or a documentation.
The executor: Claude Opus 5 (the default model of the session, without an override).
Checker: the check was not performed.
execution_status: COMPLETED. All the stages went through and returned the exit code 0: the restoration of the packages (175 ms), the build (5.97 s), arm A, arm B, the comparison.
learning_validity: VALID_FOR_NAMED_UNIT. The trainable unit is the classifier of the route of the wiki (`ProjectWikiRequestRoutingTrainableModel`); the changing state is the weights of the tokens and the shifts of the classes; the reader of the state is the same one that is called in the training run (`RouteForEvaluation`). The initial state of both arms is zero (`Train([])`, features 0, all the shifts 0), the final one is obtained from four lessons. The state changed: updates A=3, B=7; the raw before/after are `A/before-snapshot.json`, `A/after-snapshot.json`, `B/before-snapshot.json`, `B/after-snapshot.json`.
hypothesis_status: SUPPORTED_FOR_NAMED_METRIC, the share of rightly chosen routes and the share of erroneous choices on six held-out rows.
The sources: the passport of the experiment is `docs/plans/replanning-possible-diffs/experimets/cards/WIKI-TAXONOMY-01.md`; the raw data are `A/report.json`, `B/report.json`, `comparison.json`, the snapshots of the states, the logs `restore.log`, `build.log`, `A-process.log`, `B-process.log`, `compare.log`; the fixture `b1c03bee21330c79c0c8dc8b04f7f7250e313f0ce119f36830feda76d26e0850`; the environment is .NET 9.0.18, the start 2026-10-21 02:57:30 UTC. The completed updates are accounted separately from the status of the stages; there are no arms not executed, both are executed.

tool_wait_binding: the means of the start is the background PowerShell shell of the present session (Windows PowerShell 5.1); issued once by the command `powershell -NoProfile -File .../WT01/Run.ps1`; the handle of the background task `bsbpvdkfq`; the scheme is read from the description of the tool (the background mode keeps the process between the moves and notifies of the exit); the sign of an incompleteness is the status `running`, the terminal sign is the status `completed` with the exit code; the waiting is one blocking waiting for the same handle with a limit of 60 s; the time of the issue 2026-10-21 05:57:15+03:00, the completion is within the first waiting. There was no repeated issue, no fast empty polling and no change of the directory of the results. The host is `.../WT01/experiments-v2/RP01-MICRO/WIKI-TAXONOMY-01`, the results are `.../WT01/results`.

## What was changed

One factor is the space of admissible classes at the writer and at the reader at the same time. Arm A is the present logic with 15 outputs. Arm B is 17 outputs: two labels are added **after** all the old ones, an unknown value of the enumeration is explicitly mapped into the index of the negative class (`NotProjectWiki`) instead of "the last by count", and two branches with exact identifiers of the target units are added to the decoder. The edit is made only in an experimental copy (`CandidateModel.cs` against `BaselineModel.cs`); the main code of the project was not changed. The number of epochs (18), the rate of the training (0.14), the extraction of the features, the order of the lessons, the condition of the update and the threshold of the margin at the inference are the same.

Why this place is a participation in the training: a lesson writes the coefficients by the index of the class obtained from the list of labels. While the needed class is not in the list, its lesson is written into the coordinate of the negative class; the training physically cannot distinguish a new subject from "not our domain".

## What it was checked on

Four lessons (the new subject "boundaries of the system", the new subject "a cross-level graph of a business process", the old positive subject "tracing of code", the negative control "a translation of a greeting") and six held-out examination rows that do not match the training ones. The examination is given only as the text of the request, the reference remains in the test bench. The planned and the actual consumption matched: 2 calls of the training per arm (an empty initial one and a non-empty one, 4 in all), 72 presentations of rows each (144 in all), 12 readings of the examination each (24 in all). There were no superfluous operations, repeated starts and additional sets.

## What came out

| Indicator, unit and scope | A before | A after | B before | B after | Change and meaning |
|---|---:|---:|---:|---:|---|
| Right choice (the route and the target unit), rows of 6 | 0 | 2 | 0 | 4 | B is better by 2 rows; the difference of the changes +0.3333 |
| Erroneous choice, rows of 6 | 0 | 4 | 0 | 1 | B is better by 3 rows; the difference of the changes −0.5000 |
| Refusal of a decision (a second pass), rows of 6 | 6 | 0 | 6 | 1 | B refuses on 1 row; a diagnostics, not an independent success |
| The new subject "boundaries of the system", right of 2 | 0 | 0 | 0 | 1 | A decides both rows wrongly; B one rightly, one it postpones |
| The new subject "a cross-level graph", right of 2 | 0 | 0 | 0 | 2 | A full success of B, in A both are wrong |
| The old subject "tracing of code", right of 1 | 0 | 1 | 0 | 1 | The old positive class is preserved in both arms |
| The negative control "translation", right of 1 | 0 | 1 | 0 | 0 | **A deterioration of B**: the request for a translation drove off into "a cross-level graph" |
| Updates of the model, pieces | 0 | 3 | 0 | 7 | B makes more real updates on the same 72 presentations |
| Features in the table of the weights, pieces | 0 | 37 | 0 | 54 | A consequence of the same factor, not a second factor: the rule skips rows already predicted rightly, therefore B has more updates and more tokens got into the table |
| Parameters of the state, pieces | 0 | 570 | 0 | 935 | The price of representability: 17 classes against 15 plus more features |
| Non-zero parameters, pieces | 0 | 78 | 0 | 157 | The density of the trained state grew |
| Size of the snapshot of the state, bytes | not measured | 9 224 | not measured | 14 885 | B is larger by 5 661 bytes |

The cost of the training transition itself (the non-empty training): A = 1.6224 ms, B = 1.6013 ms, B−A = −0.0211 ms. The processor time: A = 0 ms, B = 15.625 ms; this is exactly one tick of the Windows system timer, that is, the limit of the resolution and not a measured difference of 15 ms. The allocations of memory in the present thread: A = 189 824 bytes, B = 196 848 bytes, B−A = +7 024 bytes. The managed heap before/after: A 1 019 928 → 1 208 312 bytes, B 1 022 576 → 1 216 536 bytes. The peak of the working set **of the whole process**: A = 32 874 496 bytes, B = 32 821 248 bytes, B−A = −53 248 bytes.

The layers of the model: one linear layer (the weights of the tokens and the shifts), trainable parameters 570 against 935. The levels "Unit/Flow" are not involved in this test bench, the test bench calls the trainable model and its reader directly: not measured. The sign of the permission of the publication is switched off in both arms; the service field of the number of training rows in the snapshot equals 0, because the sensor is not connected, the actual number of rows is 4.

Each actual answer after the training:

| Row | Reference | A answered | B answered |
|---|---|---|---|
| Q1 boundaries of the system | `SystemBoundaryMapperTraining` | `NotProjectWiki`, chosen, confidence 0.8889, wrong | `NotProjectWiki`, a second pass, confidence 0.1368, margin 0.0056, a refusal |
| Q2 boundaries of the system | `SystemBoundaryMapperTraining` | `NotProjectWiki`, chosen, wrong | `SystemBoundaryMapperTraining`, chosen, confidence 0.8560, right |
| Q3 a cross-level graph | `CrossStackBusinessFlowGraphTraining` | `NotProjectWiki`, chosen, wrong | right, confidence 0.9114, margin 0.3380 |
| Q4 a cross-level graph | `CrossStackBusinessFlowGraphTraining` | `NotProjectWiki`, chosen, wrong | right, confidence 0.9048, margin 0.2965 |
| Q5 tracing of code | `CodeTraceTraining` | right, confidence 0.8660 | right, confidence 0.8836 |
| Q6 translation (a control) | `NotProjectWiki` | right, confidence 0.8857 | `CrossStackBusinessFlowGraphTraining`, chosen, wrong |

## The gains and the deteriorations

The gain in quality on the named indicators and in this domain: the right choices became 4 of 6 instead of 2 of 6, the erroneous ones 1 instead of 4. Both new subjects became reachable: of their four examination rows B decides three rightly and postpones one, while A decides all four confidently wrong. The old positive subject is preserved in both arms. The gain in the peak of the memory of the process (−53 KB) and in the time of the training transition (−0.02 ms) are observations of one start: no causality is established, the difference is of the same order as the noise of the measurement.

The deteriorations next to it: the negative control is broken, the request for a translation drove off into a new subject (it was right, it became wrong); one refusal of a decision appeared; the state and the consumption grew: parameters 570 → 935, the snapshot 9 224 → 14 885 bytes, the allocations +7 024 bytes, updates 3 → 7. The decrease of the refusals in A from 6 to 0 is **not** declared a success: the safe refusals were replaced by four wrong decisions.

## The limit of the conclusion and the candidate of a change

The measurement proves: on this small set the extension of the space of classes at the writer and at the reader gives a real trainable classifier of the wiki the possibility to learn two new subjects, and it learns them; the present logic with 15 outputs does not have such a possibility and confidently answers "not our domain". The measurement does **not** prove: a generalisation beyond the English paraphrases of commands, the fitness for the common product router (it still calls a static choice), the preservation of old snapshots at a loading by position, a stability of the gain in time and the reason of the difference in time. Six examination rows are a small slice; the regression of the negative control is an independent open question and not noise.

The candidate of a transfer (the decision is up to Luba, the main code was not changed): `42.ProjectWikiDomain/ProjectWikiRequestRoutingTrainableModel.cs`: to add two labels after all the old ones to the list `Labels`, to return from `LabelIndex` the explicit index `NotProjectWiki` for an unknown value of the enumeration and to add two branches of the decoder with exact target units and required inputs. The details and the conditions are in `candidate.md` next to this report. No new launches were performed for the sake of writing the report.
