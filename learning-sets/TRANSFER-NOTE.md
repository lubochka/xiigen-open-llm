# The transfer of the waves 1–3 of the campaign CREATE_ONLY into this root

Date: 25.10.2026. By a direct instruction of Luba all sets being created lie in
`C:\Projects\llm_mvp_core\learning-sets`. The first three waves (9 launches, 101
candidate pairs) were wrongly written into the root of the planning library
(`C:\Users\usr01\Documents\xiigen\llm mvp\learning-sets`), because the fresh
planned files (`paths.json`, document 20) assigned it as the root of the delivery;
Luba's direct assignment in the session (`llm_mvp_core\learning-sets`) has priority.

## What was transferred (byte by byte, the library originals are kept and were not deleted)

| Launch | Pairs | Stream |
|---|---:|---|
| DOC-CS-NULL\base\M002 | 10 | C# documentation: a substitution only instead of null |
| CODE-CS-NULL\base\M003 | 10 | C# code: an implementation of a substitution only instead of null |
| OR-ROUTE-INTENT\base\M004 | 21 | orchestration: the choice of a route by the intent |
| TR07-OMISSION\en-ru\M001 | 10 | a typo with a missing letter, English→Russian |
| TR07-OMISSION\ru-he\M001 | 10 | the same, Russian→Hebrew |
| TR07-OMISSION\he-ru\M001 | 10 | the same, Hebrew→Russian |
| TR07-OMISSION\en-he\M001 | 10 | the same, English→Hebrew |
| TR07-OMISSION\he-en\M001 | 10 | the same, Hebrew→English |
| TR07-OMISSION\ru-en\M001-create-only | 10 | the same, Russian→English |

## The resolution of a collision

`TR07-OMISSION\ru-en\M001` in this root is taken by the first checked batch
(the blind check, the acceptance and the export were performed earlier). The wave launch of the same
stream is transferred as `M001-create-only` without an overwrite; both contents
are kept. The statuses of the transferred batches did not change: candidates
(DRAFT_CREATED), the semantic acceptance was not performed (review_status=not_requested),
training was not launched.

## The further root of production

New waves are created directly in this root (the parameter `--work-root` of the acting
preparation tool points here). The next stream of the queue:
TR07-TRANSPOSE/ru-en (launch M005).
