# The check of the own arrow targets of a method

The integrity of the procedure: INVALID. The block training controls: PRESERVED. The check of the overall outcome: not reached. The original data are unchanged: True.

KNN remembers pairs of neighbouring methods. Variant B reads the own expression of the target method; variant A preserves the regular behaviour. For example, `=> await R()` must pass the feature of awaiting into the real trained target. A nested lambda is not considered an executed body of the owner.

| Panel | Before / 4 | After / 4 | Acquired | Lost | E2/E4 after |
|---|---:|---:|---|---|---:|
| A-k1 | 1 | 2 | E2,E4 | E3 | 2/2 |
| B-k1 | 1 | 4 | E1,E2,E4 |  | 2/2 |
| A-k5 | 1 | 2 | E2,E4 | E3 | 2/2 |
| B-k5 | 1 | 4 | E1,E2,E4 |  | 2/2 |

At k=1 the additional difference B−A is 2/4 (50 percentage points). The scientific outcome: a local gain of the accuracy. This is not a condition of exit0.

At k=5 the additional difference B−A is 2/4 (50 percentage points). The scientific outcome: a local gain of the accuracy. This is not a condition of exit0.

| Panel / request | Independent gold | Before → after | Acquisition / loss | Connected training source of the target |
|---|---|---|---|---|
| A-k1/E1 | Async | Mixed → Simple | not acquired | T1; fileId=0, target index=1 |
| A-k1/E2 | Async | Mixed → Async | acquired | T2; fileId=1, target index=1 |
| A-k1/E3 | Mixed | Mixed → Simple | lost | T3; fileId=2, target index=1 |
| A-k1/E4 | Simple | Mixed → Simple | acquired | T4; fileId=3, target index=1 |
| B-k1/E1 | Async | Mixed → Async | acquired | T1; fileId=0, target index=1 |
| B-k1/E2 | Async | Mixed → Async | acquired | T2; fileId=1, target index=1 |
| B-k1/E3 | Mixed | Mixed → Mixed | preserved | T3; fileId=2, target index=1 |
| B-k1/E4 | Simple | Mixed → Simple | acquired | T4; fileId=3, target index=1 |
| A-k5/E1 | Async | Mixed → Simple | not acquired | T1; fileId=0,1,2, target index=1 |
| A-k5/E2 | Async | Mixed → Async | acquired | T2; fileId=3,4,5, target index=1 |
| A-k5/E3 | Mixed | Mixed → Simple | lost | T3; fileId=6,7,8, target index=1 |
| A-k5/E4 | Simple | Mixed → Simple | acquired | T4; fileId=9,10,11, target index=1 |
| B-k5/E1 | Async | Mixed → Async | acquired | T1; fileId=0,1,2, target index=1 |
| B-k5/E2 | Async | Mixed → Async | acquired | T2; fileId=3,4,5, target index=1 |
| B-k5/E3 | Mixed | Mixed → Mixed | preserved | T3; fileId=6,7,8, target index=1 |
| B-k5/E4 | Simple | Mixed → Simple | acquired | T4; fileId=9,10,11, target index=1 |

Actually called: Train 4, presentations of pairs 32, Predict 32. The empty memory and the result after the training refer to one object of each panel.

The simple rule of always answering Async gives 2/4 on this gold. The cold fallback Mixed by chance matches the gold in 1/4; this is not an acquired skill. The features of the examination repeat Current: what is measured is the acquisition of the assigned pairs, a generalisation is not measured. In k5 three copies of each of the four families are a multiplicity of the vote, not independent successes. The column "Connected training source of the target" connects the material and the actual pair; the native neighbour trace chosen is not opened. There is no Save/Load API; the snapshot of `_pairs` is an observation and not a checkpoint.

The resources below the resolution are recorded as UNKNOWN/null. One-time windows may include JIT. There is no separate warm-up; the obligatory preflight extractions were already performed before the training panels, therefore the extraction is not completely cold. The order is fixed: A-k1, B-k1, A-k5, B-k5. CPU is a window of the process, allocations an exact counter of the present thread, peak an accumulated maximum of the process. The observation of the source and of the memory is measured separately; the writing of the files enters only the external runtime. Retained is an estimate of the managed heap after GC, it includes the record of the measurement of Train and excludes the late reflection snapshot; this is not the size of the trained table.

| Panel | Extraction wall ms | Train wall ms | Train CPU ms | Train allocations bytes | Cold Predict wall ms | Post Predict wall ms | Retained estimate bytes |
|---|---:|---:|---:|---:|---:|---:|---:|
| A-k1 | 1.3921 | 4.1171 | UNKNOWN | 1576 | 1.5229 | 18.2722 | 464 |
| B-k1 | 1.8693000000000002 | 0.0934 | UNKNOWN | 1800 | UNKNOWN | 0.0794 | 872 |
| A-k5 | 5.131 | 0.0786 | UNKNOWN | 3984 | 0.0021 | 3.1049999999999995 | 1832 |
| B-k5 | 5.8596 | 0.0683 | UNKNOWN | 4656 | 0.0024 | 0.1119 | 2504 |

The change of the costs B/A, k=1 (a minus means smaller costs): extraction 34.2791466130307%; Train wall -97.73141288771222%; Train CPU UNKNOWN; Train allocations 14.213197969543149%; cold Predict UNKNOWN; post Predict -99.56546009785357%. Because of one window this is an observation and not a proved stable saving.

The change of the costs B/A, k=5 (a minus means smaller costs): extraction 14.199961021243423%; Train wall -13.10432569974555%; Train CPU UNKNOWN; Train allocations 16.867469879518072%; cold Predict 14.285714285714283%; post Predict -96.3961352657005%. Because of one window this is an observation and not a proved stable saving.

The observer: 58 separate windows, wall=46.17740000000002 ms. Peak working set of the process: 53272576 bytes. The full windows of the extraction and of the observer are saved in metrics.json; their cost is not hidden inside Train.

The admission of a transfer: HOLD until an independent assessment of the benefit and the regressions with regard to the limited precision of one-time measurements. The product source is not changed. The build and the further external acceptance are described by a separate receipt of the shell.

Not passed: SCOPE_TARGET: scope problems=1.
Not passed: ACTUAL_NATIVE_PAIRS: problems=1.
