# learning-sets

**4 November — the preparation of the use in transfers:** [plan 158](../docs/plans/replanning-possible-diffs/fixes-based-on-experiments/codex-158-learning-sets-transfer-coverage-2026-11-04.md) chooses real batches and explains the missing review/EXAM/native stages. A separate [folder of simulations](simulations/transfer-coverage-2026-11-04/README.md) so far contains only a description, without new pairs. The existing batches are kept; the historical list of M001 below is not the full current catalogue. The planned assignment permits an update of the preparation instructions in the library but does not launch their commands.

The working tree of the project's training batches (DPO candidates). The rules and the cards are in the library `C:/Users/usr01/Documents/xiigen/llm mvp/learning-sets/preparation` (read only); here are only the results of launches and pinned copies of the sources.

## The agreement on naming the sets

Exported data sets are named like this:

```
<domain>_<type-of-model>_<number>_<size>_<date>.json
```

For example: `tr-en_student_001_1000_2026-10-25.json`. Intermediate working folders of batches are named by the stream and the launch: `<OBJECTIVE>/<profile>/<RUN_ID>/` (for example, `TR07-OMISSION/ru-en/M001/`).

## The stages of a batch

1. **candidate** — draft.jsonl is generated, only the structural check is passed (`batches.py check`, the status STRUCTURE_ONLY). The meaning is not checked, the quality is not established.
2. **accepted** — blind + an independent semantic review + `batches.py accept` are passed; the file accepted.jsonl. The status `DATA_REVIEWED_NOT_NATIVE_TRAIN_READY`.
3. **export** — `batches.py export` by the accepted batches; an interchange format `INTERCHANGE_FORMAT_ONLY`, not a native input of training.

Training is a separate stage outside this preparation tree and was not launched in these folders.

## The pinned copy of the RAG (an honest note)

`_sources/xiigen-rag-97d61ed38a20` — a byte-by-byte copy of 58 RAG fragments + the manifest, extracted from the commit `97d61ed38a20fe0a6128ca5648b97fb9520dc17a` of the repository `C:/Users/usr01/Documents/xiigen`. Every fragment was compared by SHA-256 with the current `sources.lock.json` before the write (58 matches, 0 missing). The originally assigned pin `48566132e35d` is replaced, since it was outdated by one commit and covered 57 of 58 sources (RAG-DATA-001 was absent).

## The current content

- `TR07-OMISSION/ru-en/M001/` — the first trial batch (10 pairs, train). Status: **accepted** (DATA_REVIEWED_NOT_NATIVE_TRAIN_READY) — accepted after an independent blind bilingual check by a separate session (10/10 valid, tie/invalid = 0). The stages blind/review/accept/export: DONE; there is `export/dpo.train.jsonl` (10 pairs, train) — the interchange format INTERCHANGE_FORMAT_ONLY, not a native input of training; training: NOT_RUN.
