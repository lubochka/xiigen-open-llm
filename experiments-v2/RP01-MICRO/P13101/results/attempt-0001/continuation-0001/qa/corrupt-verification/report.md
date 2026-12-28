Integrity: INVALID_MEASUREMENT. A scientific conclusion is admissible: False.

Integrity of the measurement: INVALID_MEASUREMENT. The scientific conclusion is not accepted.

# Four lessons of negative translation

Integrity of the measurement: INVALID_MEASUREMENT. This is an experiment on the memory of the existing TranslationMachine; the product code is not changed.

B learns four whole negative phrases. C receives the same inputs with cyclically permuted answers. H are new verbs; X are new combinations. Neither H nor X is passed into the training.

| Group | B before | B after | C after | B after the load | Difference of B, p.p. |
|---|---:|---:|---:|---:|---:|
| P | 8/8 | 8/8 | 8/8 | 8/8 | 0.0 |
| N | 0/4 | 4/4 | 0/4 | 4/4 | 100.0 |
| H | 0/4 | 0/4 | 0/4 | 0/4 | 0.0 |
| X | 0/4 | 0/4 | 0/4 | 0/4 | 0.0 |

| Arm / group | Acquired | Lost |
|---|---|---|
| B/P | none | none |
| B/N | N1, N2, N3, N4 | none |
| B/H | none | none |
| B/X | none | none |
| C/P | none | none |
| C/N | none | none |
| C/H | none | none |
| C/X | none | none |

The control of the dependence on the assigned target: the assigned targets changed the answers on N; the detailed actual answers are saved. A zero improvement with a sound procedure is an admissible scientific result. The success on N shows the mastering of the presented lessons; the transfer is assessed separately on H and X.

| ID | Source | Reference | B before → after → restored | C after |
|---|---|---|---|---|
| P1 | validate the file | «проверь файл» | «проверь файл» → «проверь файл» → «проверь файл» | «проверь файл» |
| P2 | delete the cache | «удали кэш» | «удали кэш» → «удали кэш» → «удали кэш» | «удали кэш» |
| P3 | copy the report | «скопируй отчёт» | «скопируй отчёт» → «скопируй отчёт» → «скопируй отчёт» | «скопируй отчёт» |
| P4 | move the config | «перемести конфигурацию» | «перемести конфигурацию» → «перемести конфигурацию» → «перемести конфигурацию» | «перемести конфигурацию» |
| P5 | upload the image | «загрузи изображение» | «загрузи изображение» → «загрузи изображение» → «загрузи изображение» | «загрузи изображение» |
| P6 | download the package | «скачай пакет» | «скачай пакет» → «скачай пакет» → «скачай пакет» | «скачай пакет» |
| P7 | save the draft | «сохрани черновик» | «сохрани черновик» → «сохрани черновик» → «сохрани черновик» | «сохрани черновик» |
| P8 | archive the log | «архивируй журнал» | «архивируй журнал» → «архивируй журнал» → «архивируй журнал» | «архивируй журнал» |
| N1 | do not delete the cache | «не удаляй кэш» | «удали кэш» ("delete the cache") → «не удаляй кэш» → «не удаляй кэш» | «не загружай изображение» ("do not upload the image") |
| N2 | do not upload the image | «не загружай изображение» | «загрузи изображение» ("upload the image") → «не загружай изображение» → «не загружай изображение» | «не копируй отчёт» ("do not copy the report") |
| N3 | do not copy the report | «не копируй отчёт» | «скопируй отчёт» ("copy the report") → «не копируй отчёт» → «не копируй отчёт» | «не перемещай конфигурацию» ("do not move the config") |
| N4 | do not move the config | «не перемещай конфигурацию» | «перемести конфигурацию» ("move the config") → «не перемещай конфигурацию» → «не перемещай конфигурацию» | «не удаляй кэш» ("do not delete the cache") |
| H1 | do not save the draft | «не сохраняй черновик» | «сохрани черновик» ("save the draft") → «сохрани черновик» → «сохрани черновик» | «сохрани черновик» |
| H2 | do not archive the log | «не архивируй журнал» | «архивируй журнал» ("archive the log") → «архивируй журнал» → «архивируй журнал» | «архивируй журнал» |
| H3 | do not validate the file | «не проверяй файл» | «проверь файл» ("validate the file") → «проверь файл» → «проверь файл» | «проверь файл» |
| H4 | do not download the package | «не скачивай пакет» | «скачай пакет» ("download the package") → «скачай пакет» → «скачай пакет» | «скачай пакет» |
| X1 | do not delete the file | «не удаляй файл» | «удали файл» ("delete the file") → «удали файл» → «удали файл» | «удали файл» |
| X2 | do not upload the package | «не загружай пакет» | «загрузи пакет» ("upload the package") → «загрузи пакет» → «загрузи пакет» | «загрузи пакет» |
| X3 | do not copy the draft | «не копируй черновик» | «скопируй черновик» ("copy the draft") → «скопируй черновик» → «скопируй черновик» | «скопируй черновик» |
| X4 | do not move the image | «не перемещай изображение» | «перемести изображение» ("move the image") → «перемести изображение» → «перемести изображение» | «перемести изображение» |

The full indicators of refusals, polarity, dangerous flips and confidence are in metrics.json. The polarity does not replace the correctness of the translation; a refusal is not counted as right. The value null means "not measured"/"not applicable" and not zero.

The restoration compares all 20 answers, route, adapter, verdict, confidence and the full state. The process-local state_version is saved in raw, but after a load it starts from 2, while after B Train it equals 3; this is not a serialized version of the memory. The chosen branch is visible only through the actual adapter_id; the concrete neighbour and the KNN level are not disclosed by the product. The presence of an exact key is recorded separately and is not declared the chosen path.

Resources: wall is Stopwatch, CPU is Process.TotalProcessorTime, peak is the accumulated Process.PeakWorkingSet64, allocations is GC.GetTotalAllocatedBytes. The native history cpu_ms is actually based on TickCount64 (wall), peak_ram_mb on GC.GetTotalMemory (managed heap); these fields are kept as native payload and do not replace the independent measurements. One window without a warm-up does not prove a stable saving.

Calls: Train 3, presentations 16, Flow 128, external Save/Load 2/4.

| Operation | Calls | Wall, ms | CPU, ms | Allocations, bytes | Accumulated peak, bytes |
|---|---:|---:|---:|---:|---:|
| ExportCheckpoint | 17 | 128.001 | 171.875 | 7401176 | 65871872 |
| Flow | 128 | 128.030 | 93.750 | 1628544 | 65785856 |
| TrainStructuredBatchAsync | 3 | 64.488 | 62.500 | 1497552 | 62881792 |
| SaveCheckpointAsync | 2 | 16.297 | 31.250 | 117088 | 65880064 |
| LoadCheckpointAsync | 4 | 98.066 | 78.125 | 1503384 | 61976576 |

Sizes of the checkpoint: S0 9642 bytes; B 13651 bytes. CPU=0 on a short window means a value below the resolution of the counter. The full windows, the inner source-derived operations and the expenses per arm are saved in ledger.json. The total time of the shell, the build and the checks is in status.json and process receipts.

A general language skill, neural training and the readiness of the product are not established by this experiment. The decision on the transfer remains a separate assessment by the parent.


Technical causes:
[
  {
    "id": "SOURCE_BINDING",
    "passed": false,
    "reason": "STATE_OR_ASSEMBLY_BINDING"
  },
  {
    "id": "DATA_BINDING",
    "passed": true,
    "reason": "PASS"
  },
  {
    "id": "DOSE",
    "passed": true,
    "reason": "PASS"
  },
  {
    "id": "S0_QUALIFIED",
    "passed": true,
    "reason": "PASS"
  },
  {
    "id": "INITIAL_IDENTITIES",
    "passed": true,
    "reason": "PASS"
  },
  {
    "id": "TRAINING",
    "passed": true,
    "reason": "PASS"
  },
  {
    "id": "STATE_EXPECTATION",
    "passed": false,
    "reason": "EXPECTED_LIVE/knn_store/entries/0/target: VALUE; EXPECTED_READER/knn_store/entries/0/target: VALUE"
  },
  {
    "id": "RESTORE",
    "passed": false,
    "reason": "CHECKPOINT_RESTORE_BINDING"
  },
  {
    "id": "RAW_ROWS",
    "passed": false,
    "reason": "ROW_STATE_IDENTITY"
  },
  {
    "id": "CONTROLS",
    "passed": false,
    "reason": "STATE_COMPARER_CONTROL"
  }
]