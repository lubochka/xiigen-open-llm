# Resuming one batch — CREATE_ONLY

Stream: `OR-ROUTE-INTENT/base`. Next: `TR07-OMISSION/en-ru`.

1. Read `C:\Users\usr01\Documents\xiigen\llm mvp\learning-sets\OR-ROUTE-INTENT\base\M004\state.json` and `C:\Users\usr01\Documents\xiigen\llm mvp\learning-sets\OR-ROUTE-INTENT\base\M004\request.json`.
2. If DRAFT_CREATED, go to the next stream; do not open a review.
3. Otherwise read `C:\Users\usr01\Documents\xiigen\llm mvp\learning-sets\OR-ROUTE-INTENT\base\M004\prompt.md` and continue writing `C:\Users\usr01\Documents\xiigen\llm mvp\learning-sets\OR-ROUTE-INTENT\base\M004\draft.jsonl`.
4. With a live process continue one saved handle by the standard wait/resume; the absence of output does not mean a refusal.
5. After writing exactly the assigned number of pairs perform finish from commands.md.

Model: the current Kiro, without an override. Not more than one helper. The sources and the schema are already included in the prompt; the absolute paths are in request.paths. Do not look for them in another project. Old experiments, files and versions are kept. Direct NEXT and STOP have priority.
