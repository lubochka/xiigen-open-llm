# CREATE_ONLY: writing candidates and the next stream

The commands work from any current directory. Open prompt.md in the current Kiro session and create real pairs in draft.jsonl. prepare itself does not generate data.

After writing perform one structural finish; change unknown only to the observed name of the model:

```powershell
& 'C:\Python314\python.exe' 'C:\Users\usr01\Documents\xiigen\llm mvp\learning-sets\preparation\tools\batches.py' finish --input 'C:\Users\usr01\Documents\xiigen\llm mvp\learning-sets\OR-ROUTE-INTENT\base\M004\draft.jsonl' --request 'C:\Users\usr01\Documents\xiigen\llm mvp\learning-sets\OR-ROUTE-INTENT\base\M004\request.json' --model 'unknown'
```

After DRAFT_CREATED go to the next ID given in the result. The substantive evaluation stays NOT_ESTABLISHED. Do not launch blind/review/oracle/accept/export/training.

After a compaction or with an already existing folder:

```powershell
& 'C:\Python314\python.exe' 'C:\Users\usr01\Documents\xiigen\llm mvp\learning-sets\preparation\tools\batches.py' resume --request 'C:\Users\usr01\Documents\xiigen\llm mvp\learning-sets\OR-ROUTE-INTENT\base\M004\request.json'
```

resume reads the actual files and does not launch a generation. Append to a partial draft keeping the rows already created and the assigned family IDs; do not delete the folder and do not create a duplicate. If the user said «следующий» ("next"), go over immediately without finishing the past work. At «стоп» ("stop") cease the actions.
