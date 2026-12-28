# Who consumes the mandatory evidence

The owner of the readiness is `SavedEvidence.Validate` in the built P12901Experiment.dll; `Run` returns 9 at a refusal of the positive packet or at an insensitivity to an addressed corruption. `Run-Experiment.ps1` passes this exit into the common `Get-CombinedExit` together with producer/child. Only all zeros give shell0. Not one listed mandatory flag remains an informational decoration.

| Field/artifact | Consumer and the predicate of refusal | Influence |
|---|---|---|
| 7 *.state.json + *.live.json | stages → CheckState: an absent file, wrong version/readiness/keys/contents/history/identity; publication≠the expected one; an unknown executor | Validate problem → verify9 → shell9 |
| A/B atomicity booleans | atomicity: each of same_holder/same_state/same_publication/no_restore_before_snapshot/retained_keep/new_answer_still_absent must be true | the same |
| pre/failure hash and live identity | the actual normalized full state S0=pre=failure; JsonNode.DeepEquals live stamps; the declared hash is compared with the actual one | the same |
| bundle ready and 3 checkpoints | checkpoint-bytes: a real locator/size/SHA/BOM from the same bytes; content CheckState; the checkpoint matches the last snapshot | the same; the child additionally compares the bytes before the native Load |
| terminal/process producer and child | exit0, completed=true, timed_out=false, a match of the PID, problems=[]; raw stdout/stderr are mandatory | the same; the shell checks the OS exits separately |
| counters producer/child | a full JsonNode equality with the given keys and values; the terminal counters match | the same |
| identity configuration and processPID | Release; producerPID≠childPID | the same |
| 20 answers | exact stage/source/row_id keyset, gold and actual/verdict, expected correctness, an exact-source adapter for a right one, finite confidence 0..1 | the same |
| cost in admissions/answers/terminal | elapsed/CPU/allocations/peak are present, the numbers are finite and ≥0 | the same |
| *.iterations.json / admission | raw resumed+HeldOut=false in the concrete native source487 are recomputed independently of the declared counter; the number is 1 at native and 0 at a wrapper refusal; the RowsTrained of the successful ones is compared | the same |
| *.batch.json | exact row IDs/order and unit; A exception owner MeasureAccuracy; B refusal code and offending row | the same |
| events.ndjson | after the UPDATE_RETURNED of the malformed batch the next event must be an explicit-export failure; Load/restore before it is forbidden | the same |
| validation controls | the honest packet is accepted, each of the 10 concrete corruptions is rejected by the same consumer | Run9 when the expected result does not match |

Nullable native metrics at a refusal are not mandatory measured numbers: null means "the native value was not returned". Source-derived AddPair/internalExecute do not replace runtime counters. The external peak_working_set_bytes=null of ProcessTools is explicitly disclosed as unavailable; it is not passed off as a measurement. The native checkpoint histories and the inner process costs contain real numbers. The read-only report-derived metrics/observations are a representation of the raw data already accepted, not additional model operations and not an independent external acceptance.
