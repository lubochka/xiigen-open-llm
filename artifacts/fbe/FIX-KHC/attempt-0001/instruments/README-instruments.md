# Instruments of this attempt: what exactly the builds, runs and comparisons were done with

Here lie COPIES of the scripts with which the work was done. Copies, not moves:
the originals kept working during the copying, so that the ongoing run would not
break. The point of these copies is reproducibility: without the launcher the run is
not reproducible, and so the evidence is incomplete.

| File | What it does | Where it was copied from |
|---|---|---|
| `fixkhc_stage.sh` | one stage: a condition on zero occupancy, rebuild, discovery, run of the eleven existing checks, run of the new one, library fingerprints before and after the runs | `C:/Users/usr01/AppData/Local/Temp/fixkhc_stage.sh` |
| `full_suite.sh` | a full run of the check project without a rebuild, with the occupancy condition and library fingerprints | `C:/Users/usr01/AppData/Local/Temp/full_suite.sh` |
| `wait_build_slot.sh` | a queue for the shared build directory under the rule of two zeros in a row, a limit of ten minutes, every attempt is written into the queue log | `C:/Users/usr01/AppData/Local/Temp/wait_build_slot.sh` |
| `busy_check.ps1` | the occupancy instrument: counts foreign builds AND runs on the shared directory, excluding processes with their own output directory and its own process | `C:/Users/usr01/AppData/Local/Temp/busy_check.ps1` |
| `parse_trx.py` | parse of the result file by markup nodes: counters and result rows with outcome and message | `C:/Users/usr01/AppData/Local/Temp/parse_trx.py` |
| `trx_sets.py` | comparison of two runs by the difference of the sets of full names: regressions, new failures, fixed ones, vanished ones | `C:/Users/usr01/AppData/Local/Temp/trx_sets.py` |
| `apply_khc_transfer.py` | making the transfer itself according to the card's ready form in the two named files | `C:/Users/usr01/AppData/Local/Temp/apply_khc_transfer.py` |

Run numbers are counted by listing the result rows according to the schema, not by the "total"
field: this field is self-referential and does not prove coverage.
