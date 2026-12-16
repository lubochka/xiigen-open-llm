# Resuming one batch — CREATE_ONLY

Stream: `CODE-SQL-SAVEPOINT/base`. Next: `TR08-RESTORE-OR-PRESERVE/ru-en`.

1. Read `C:\Projects\llm_mvp_core\learning-sets\CODE-SQL-SAVEPOINT\base\CS401B002\state.json` and `C:\Projects\llm_mvp_core\learning-sets\CODE-SQL-SAVEPOINT\base\CS401B002\request.json`.
2. If DRAFT_CREATED, go to the next stream; do not open a review.
3. Otherwise read `C:\Projects\llm_mvp_core\learning-sets\CODE-SQL-SAVEPOINT\base\CS401B002\prompt.md` and continue writing `C:\Projects\llm_mvp_core\learning-sets\CODE-SQL-SAVEPOINT\base\CS401B002\draft.jsonl`.
4. With a live process continue one saved handle by the standard wait/resume; the absence of output does not mean a refusal.
5. After writing exactly the assigned number of pairs perform finish from commands.md.

Model: the current Kiro, without an override. Not more than one helper. The sources and the schema are already included in the prompt; the absolute paths are in request.paths. Do not look for them in another project. Old experiments, files and versions are kept. Direct NEXT and STOP have priority.
