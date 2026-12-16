# Commands from the directory preparation

Open prompt.md in the chosen Kiro session. The generator writes draft.jsonl; it does not invent results of a review and does not launch training.

```powershell
python tools/batches.py check --input "C:\Projects\llm_mvp_core\learning-sets\TR07-OMISSION\ru-en\M001\draft.jsonl" --request "C:\Projects\llm_mvp_core\learning-sets\TR07-OMISSION\ru-en\M001\request.json"
python tools/batches.py blind --input "C:\Projects\llm_mvp_core\learning-sets\TR07-OMISSION\ru-en\M001\draft.jsonl" --request "C:\Projects\llm_mvp_core\learning-sets\TR07-OMISSION\ru-en\M001\request.json" --out "C:\Projects\llm_mvp_core\learning-sets\TR07-OMISSION\ru-en\M001\blind.jsonl"
```

A separate checker reads blind.review.prompt.md and blind.jsonl; do not give it the draft, the key, the rationale or ready marks. It fills in blind.review.template.json and saves review.json. Do not pass a template off as a completed review.

```powershell
python tools/batches.py accept --input "C:\Projects\llm_mvp_core\learning-sets\TR07-OMISSION\ru-en\M001\draft.jsonl" --request "C:\Projects\llm_mvp_core\learning-sets\TR07-OMISSION\ru-en\M001\request.json" --blind "C:\Projects\llm_mvp_core\learning-sets\TR07-OMISSION\ru-en\M001\blind.jsonl" --key "C:\Projects\llm_mvp_core\learning-sets\TR07-OMISSION\ru-en\M001\blind.key.json" --review "C:\Projects\llm_mvp_core\learning-sets\TR07-OMISSION\ru-en\M001\review.json" --out "C:\Projects\llm_mvp_core\learning-sets\TR07-OMISSION\ru-en\M001\accepted.jsonl"
python tools/batches.py export --inputs "C:\Projects\llm_mvp_core\learning-sets\TR07-OMISSION\ru-en\M001\accepted.jsonl" --out "C:\Projects\llm_mvp_core\learning-sets\TR07-OMISSION\ru-en\M001\export"
```

If there are already other batches, add --against <paths of the other accepted JSONL> to check/accept/export. The connectivity check is limited to the given files; a hidden semantic kinship requires a review. For a correction keep draft.v2.jsonl and the new blind/review side by side. At «следующий» ("next") immediately go to the named ID, do not continue this report. At «стоп» ("stop") cease the work.
