# The repair of the findings of audit 30 — 2026-10-27

Assigned by Luba by a direct instruction. The classes: an ID conflict (30 lines), an extra result chosen/rejected (17 lines of A128), letter operations (25 lines). The originals are saved in REPAIR-2026-10-27-AUDIT30.jsonl (before/after for every line); the corrected lines carry metadata.repair and derived_from; the ready IDs did not change.

## 1. The ID conflict — 30 lines superseded

The canonical owners (the first attempts, assigned earlier on the same day): D314 (CODE-SQL-SAVEPOINT), D313 (DOC-SQL-SAVEPOINT), D315 (DOC-CS-SNAPSHOT) — not touched. The repeated attempts CS401, DS401, S501 reused the assigned family+pair IDs for other content: all 30 lines are marked metadata.training_allowed=false and linked with the canonical attempt; the content is kept as evidence. A reissue of these scenarios is only under new non-conflicting IDs by a new assignment.

## 2. A128 — 17 lines

15 lines ":10" (B0010, B0013–B0017, B0019–B0021, B0024, B0025, B0028–B0031): the chosen no longer adds an unset message; then contains only the observed result from the visible condition. B0002:7 and B0010:7: the rejected is changed in exactly one assigned property (the activity of the button / the presence of the button), the second unset action is deleted.

## 3. Letter operations — 25 lines

OMISSION (T403/T405, lines 3/7): the index of the deletion is corrected to the exact one («Ученик»→«Ученк»: 4; «Пальто»→«Палто»: 3); raw already corresponded. TRANSPOSE (21 lines): raw_token, source_raw and the visible word in the prompt are corrected to the exact result of a neighbouring swap: shop→shpo [2,3]; driver→drvier [2,3]; לחם→לםח [1,2]; עיפרון→עיפרןו [4,5]; טלפון→טלפןו [3,4]; סוכר→סורכ [2,3]; «дорога»→«доорга» [2,3]; «водитель»→«водитеьл» [6,7]; «сахар»→«схаар» [1,2]. The canonical text and the translations did not change.

In total 73 records of the manifest (conflicts: 30, A128: 17, letter ones: 22).


## An addition after the check (the same day)

- 4 lines CS401/DS401 (2 in each, F0000010/F0000011) have no collision with the canonical attempts (those have only 10 lines, F0000000–F0000009) and do not enter the 30 findings of the audit. They are restored to live: the flag training_allowed is removed, the action is recorded as `reviewed_no_collision_kept_live`. The final manifest: 76 records (30 superseded, 4 reviewed-no-collision, 15 extra_result, 2 two_result, 25 letter_operation, including 3 old ones of M001).
- The check after the repair: all affected files parse as JSON, UTF-8 without signs of mojibake; the letter results are recomputed exactly (shpo, drvier, לםח, עיפרןו, טלפןו, סורכ, «доорга», «водитеьл», «схаар»; the deletions by the indices 4/3/2; «кно», «писмо»); for A128 chosen/rejected follow only from the visible condition.
