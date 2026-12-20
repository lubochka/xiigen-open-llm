# WIKI-MARGIN-01: at an "already right" answer no training happened at all

The domain: orchestration, the choice of the intention and of the route of the processing of a request (the profile D07 of the dictionary of subjects). In the single index the row is marked "Documentation / Wiki", because the requests of the project wiki are routed; by the acting rule of the dictionary of subjects the subject of a router being trained is orchestration, even when the input asks for a translation or a documentation.
The executor: Claude Opus 5 (the default model of the session, without an override).
Checker: the check was not performed.
execution_status: COMPLETED. All the stages returned the exit code 0: the restoration of the packages, the build, arm A, arm B, the comparison. Both arms are executed completely.
learning_validity: VALID_FOR_NAMED_UNIT. The trainable unit is the classifier of the route of the wiki (`ProjectWikiRequestRoutingTrainableModel`), the method `Train`; the changing state is the weights of the tokens and the shifts of the classes; the reader is `RouteForEvaluation`, the same one that is called in the training run. The initial state of both arms is zero (`Train([])`). Arm B was trained: 1 real update, the state changed (features 0 → 15, parameters 15 → 240, the snapshot 1 256 → 4 474 bytes). Arm A performed all 36 presentations and made **0** updates, the state did not change; this is the measured defect of the criterion and not an arm not executed and not an invalid comparison: on the same data and with the same reader B was trained and gave right routes. If only the present criterion is considered the training goal, its result 0 → 0 is what means "is not trained at all".
hypothesis_status: SUPPORTED_FOR_NAMED_METRIC for the group `router_training` (right choices 0 → 2 of 2) and for the very fact of the training (updates 0 → 1). It is not confirmed as a readiness for an integration: the negative domains regressed.
The sources: the passport is `docs/plans/replanning-possible-diffs/experimets/cards/WIKI-MARGIN-01.md`; the raw ones are `A/report.json`, `B/report.json`, `comparison.json`, the snapshots before/after, the logs `restore.log`, `build.log`, `A-process.log`, `B-process.log`, `compare.log`; the fixture `e17e8c84fde0b0aa2108c1778b8df21e6f4fec413bf4d88d48d0e07a8cae5303`; the environment .NET 9.0.18, the start 2026-10-21 03:13:54 UTC.

A deviation from the recipe of the card, recorded honestly: the block of the one-time check of the checksums of the copies in the launching script was not executed, by the direct present instruction of Luba "basic checks such as tests and checksums are not needed". The rest of the recipe, the data, the factor and the budget are without changes. The file `checksums.sha256` is copied but was not compared.

tool_wait_binding: the means of the start is the background PowerShell shell of the present session (Windows PowerShell 5.1); issued once by the command `powershell -NoProfile -File .../WM01/Run.ps1`; the handle of the background task `bkgkup2qn`; the sign of an incompleteness is the status `running`, the terminal one is the status `completed` with the exit code; the waiting is one blocking waiting for the same handle with a limit of 60 s; the time of the issue 2026-10-21 06:13:25+03:00, the completion within the first waiting. There was no repeated issue and no fast empty polling. The host is `.../WM01/experiments-v2/RP01-MICRO/WIKI-MARGIN-01`, the results are `.../WM01/results`.

## What was changed

One factor is the condition under which a lesson causes a real update of the weights. Arm A is the present logic: if the predicted class matched the expected one, the lesson is skipped. Arm B is the same update, but the decision is made by the margin: the best score **among all the classes except the expected one** is taken, and if the difference `балл(ожидаемый) − лучший конкурент` (the score of the expected class − the best competitor) is less than 0.10, the very same native update is performed (`+0,14·признак` (+0.14·feature) to the expected one, `−0,14·признак` (−0.14·feature) to the competitor, the shifts ±0.14). The threshold 0.10 is set in advance as a part of the factor and was not selected by the examination.

The edit is only in an experimental copy (`CandidateModel.cs` against `BaselineModel.cs`); the product code was not changed. All 15 labels and their order, 18 epochs, the extraction of the features, the rate of the training, the reader and the thresholds of the inference, the input data and the examination are the same. The initial equivalence is complete: 15 labels, zero shifts, an empty vocabulary, the same hash of the state.

Why the defect arises exactly here: on a zero model all the scores equal zero, and the first maximum is the label with the index 0, that is, `ProjectWikiRequestRouterTraining`. For a lesson of this same class the condition "predicted = expected" is fulfilled at once, the lesson is skipped, the model remains zero, and so for all 18 epochs.

## What it was checked on

Two lessons of one class (training of the router of wiki requests) and four held-out examination rows: two close positive requests and two outside domains (translation, the planning of a trip). The examination is given only as the text of the request, the reference remains in the test bench; the state before and after the examination did not change (checked by the hash). The planned and the actual consumption matched: 2 calls of the training per arm (an empty one and a non-empty one, 4 in all), 36 presentations of rows each (72 in all), 8 readings of the examination each (16 in all). There were no superfluous operations and no repetitions.

## What came out

| Indicator, unit and scope | A before | A after | B before | B after | Change and meaning |
|---|---:|---:|---:|---:|---|
| Real updates of the weights, pieces | 0 | **0** | 0 | **1** | The main fact: the present criterion is not trained a single time over 36 presentations |
| The state changed | no | **no** | no | **yes** | In A features 0 → 0, non-zero parameters 0 |
| Right choice (the route and the target unit), rows of 4 | 0 | 0 | 0 | 2 | The difference of the changes +0.50 |
| Erroneous choice, rows of 4 | 0 | 0 | 0 | 2 | **A deterioration of B** by 2 rows; the difference of the changes +0.50 |
| Refusal of a decision (a second pass), rows of 4 | 4 | 4 | 4 | 0 | In A everything remained refusals; in B there are no refusals |
| The group "training of the router", right of 2 | 0 | 0 | 0 | **2** | The goal of the experiment is reached exactly here |
| The negative domain "translation", right of 1 | 0 | 0 | 0 | 0 | In A a refusal, in B **an erroneous choice** |
| The negative domain "trip", right of 1 | 0 | 0 | 0 | 0 | In A a refusal, in B **an erroneous choice** |
| Match of the label of the route without an account of the status, rows | 2 | 2 | 2 | 2 | A diagnostics: in A a refusal answers `NotProjectWiki`, this is not a right choice |
| Features in the table of the weights, pieces | 0 | 0 | 0 | 15 | |
| Parameters of the state, pieces | 15 | 15 | 15 | 240 | In A only the shifts, all zero |
| Non-zero parameters, pieces | 0 | 0 | 0 | 32 | |
| Size of the snapshot of the state, bytes | 1 256 | 1 256 | 1 256 | 4 474 | B is larger by 3 218 bytes |

The cost of the training transition: A = 2.7038 ms, B = 2.0533 ms. **This is not a comparable work**: A made not one update, its time is only the pass of the predictions, therefore the smaller time of B is not declared a gain in speed. The processor time: 0 ms in both, below the resolution of the measuring instrument, there is no difference. The allocations of memory in the present thread: A = 82 848 bytes, B = 85 920 bytes (+3 072). The managed heap: A 1 003 480 → 1 085 464 bytes, B 1 011 704 → 1 093 688 bytes. The peak of the working set **of the whole process**: A = 32 804 864, B = 32 825 344 bytes (+20 480).

The layers of the model: one linear layer; trainable parameters 15 (only the shifts, all zeros) against 240. The levels "Unit/Flow" are not involved in this test bench, the test bench calls the trainable model and its reader directly: not measured. The permission of the publication is switched off in both arms; the service field of the number of training rows in the snapshot equals 0, because the sensor is not connected, the actual rows are 2.

Each actual answer after the training:

| Row | Reference | A answered | B answered |
|---|---|---|---|
| Q1 training of the router | `ProjectWikiRequestRouterTraining` | a refusal (a second pass), confidence 0, margin 0 | right, chosen, confidence 0.8938, margin 0.2333 |
| Q2 training of the router | `ProjectWikiRequestRouterTraining` | a refusal (a second pass), confidence 0 | right, chosen, confidence 0.8955, margin 0.2427 |
| Q3 translation (a negative one) | `NotProjectWiki` | a refusal (a second pass); the label matched, but this is the answer of a refusal, not a right choice | `ProjectWikiRequestRouterTraining`, chosen, confidence 0.8754, **wrong** |
| Q4 trip (a negative one) | `NotProjectWiki` | a refusal (a second pass); the same remark | `ProjectWikiRequestRouterTraining`, chosen, confidence 0.8754, **wrong** |

## The gains and the deteriorations

The main measured result is a proved defect: the present condition of the update does not train the model a single time at a zero start, 0 updates over 36 presentations, the state remains zero, and all four examination rows get a refusal with zero confidence. The edit by the margin makes the training an actual one (1 update) and gives a right learned route on the target group: 2 of 2 right, with a margin of 0.23–0.24.

The deteriorations next to it: both outside domains went from a safe refusal to a wrong choice (0 → 2 erroneous). The decrease of the refusals from 4 to 0 is **not** declared an improvement of the quality: the safe refusals were replaced by two wrong decisions. The state and the consumption grew: parameters 15 → 240, the snapshot 1 256 → 4 474 bytes, the allocations +3 072 bytes, the peak of the process +20 480 bytes. No gain in time is declared: the work of the arms is not comparable.

Separately: one update brought the margin above the threshold, and the other 35 presentations were skipped. That is, the edit does not "train more" but "trains when otherwise nothing is trained at all".

## The limit of the conclusion and the candidate of a change

The measurement proves: on a one-class training set and at a zero start the present criterion "predicted = expected" completely blocks the training, and the criterion by the margin unblocks it and gives a right route on the target group. The measurement does **not** prove: the fitness for sets mixed by classes, the preservation of the behaviour on outside domains (here it is broken), the acceptability of the cost in a real volume, a benefit for the common product router and a stability in time. Four examination rows are a small slice; a one-class set by itself inclines any classifier that has been trained towards the only class, therefore the regression of the outside domains is expected and requires a separate experiment with a balanced set.

The candidate of a transfer (the decision is up to Luba, the product code was not changed): `42.ProjectWikiDomain/ProjectWikiRequestRoutingTrainableModel.cs`, the method `Train`: to replace the condition of the skip of a lesson with a check of the margin to the best competing class. The details, the threshold and the obligatory preliminary checks are in `candidate.md` next to this report. `DecideOrDefer` was not changed. No new starts were performed for the sake of the report.
