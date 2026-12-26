# N-KU-01: what was launched, with what result and how long it ran

All commands were performed from `C:\Projects\llm_mvp_core`, 20.10.2026, time UTC. The source of the rows is `run-log.txt` and `order-check-BA/run-log.txt`; the hash of the script that performed them is written there too.

The scripts were launched like this: `powershell -NoProfile -ExecutionPolicy Bypass -File <script file>`. The permission for the script acts only for this one process; the system setting did not change. Long commands were moved into files, because the terminal prints them character by character and can break them off.

| No. | What was done | How | Exit code | How long it ran | What remained |
|---|---|---|---|---|---|
| 1 | Fixing the hashes and the first build attempt | One long command in the terminal: writing the hashes, then `dotnet build … *> build.log` | Build: unknown | Hashes written at 08:37:29 | `freeze-before-run.txt`; `build.log` contains only the package restore. The terminal closed; the `bin\Release\net9.0` folder of the launcher stayed empty. This is not a confirmation of the build and not a proof of its error |
| 2 | Second build attempt | `run-nku01.ps1 -Step build` → `dotnet build …\runner\NKu01Runner.csproj -c Release -nologo -nodeReuse:false` | 0 | 61.7 s (the build itself 59.0 s) | `build-20261020-084316.log`: 0 warnings, 0 errors |
| 3 | Arm A, a separate process | `run-nku01.ps1 -Step arms` → `dotnet …\NKu01Runner.dll --arm A --repo C:\Projects\llm_mvp_core --out <this folder>` | 0 | 3155 ms | `arm-A.json`, `arm-A-20261020-084440.console.txt` |
| 4 | Arm B, a separate process | the same script → `--arm B` | 0 | 945 ms | `arm-B.json`, `arm-B-20261020-084440.console.txt` |
| 5 | Comparison with the right answers | `run-nku01.ps1 -Step compare` → `--compare --out <this folder>` | 0 | 902 ms | `comparison.json`, `answers.md`, `compare-20261020-084505.console.txt` |
| 6 | Additionally: the same arms in the reversed order | `run-order-check-ba.ps1` → B, then A, then the comparison in `order-check-BA/` | 0, 0, 0 | 1663, 930 and 447 ms | All the content of `order-check-BA/` |
| 7 | A check that the proposal for the product applies | `check-proposal-applies.ps1` → `git apply --check -v` | 0 | — | `proposal-apply-check.txt`; the product file before and after the check is the blob `ef7a88a3` |
| 8 | The final read-only check | `final-check.ps1`: blobs of the product files, changed code, staged, deleted files, hashes of the experiment files | 0 | — | `final-check.txt` (09:00:55): the code is not changed, staged 0, deleted 0. After it two phrases were corrected in `report.md`, therefore its hash there is from before the edit |

Before the second build the terminal of the first attempt already had the status "completed", and the output folder was empty. I did not check separately for leftover `dotnet` processes.

The build of the launcher also built in Release mode all projects referenced by `35.ExperimentsV2` (21 projects, including the product libraries, each into its own folder `bin\Release`). The product sources did not change at that; the `bin` and `obj` folders are excluded from Git.

## Fingerprints

| What | SHA256 |
|---|---|
| `run-nku01.ps1` | EE3814200FB08144293AD4348E21E6B38792BA699B476FE5F3590DB1D932BF71 |
| `run-order-check-ba.ps1` | EF428163DA8A5B4CA35D9E2D430438DFE685C34B8AD4EC77E5011226AA830C36 |
| `check-proposal-applies.ps1` | 52A8CB8915C48575B95F3440709F349AB5BA3D0F911FF9F301046E5FD8177258 |
| `final-check.ps1` | 7DA84DB4691F827F7C58B39A7560E74E839A9AE7CB42595419A8531B10A0282A |
| `NKu01Runner.dll` | B23F54EF92F2BCFB6F8CF4DA4011D544A3E77EE243877AFF72DC92B1D27CFB58 |
| `ExperimentsV2.dll` next to the launcher | 5BF14CC66B31796B457C6B77528F82EC24F124B833A25EFF1BBAE9863A180FE2 |

The hashes of the copies, of the common input, of the launcher, of the lessons and of the product files are in `freeze-before-run.txt` (the decoding of the first row is `freeze-format-note.md`) and in the field `sourceHashes` of the files `arm-A.json` and `arm-B.json`.

Environment: Windows NT 10.0.26300.0, .NET runtime 9.0.18, SDK 10.0.302, machine HOST_NAME.

## How to repeat

The launcher writes `arm-A.json` and `arm-B.json` into the `--out` folder, therefore a repetition is done into a new folder with copies of `inputs.json` and `gold.json`:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File experiments-v2\RP01-MICRO\N-KU-01\runner\run-nku01.ps1 -Step all -Out <new folder>
```

## Editorial edits of the report

The edits change only the wording of `report.md`; the raw data, the hash fixing and `final-check.txt` did not change; the experiment was not repeated.

| When | What was changed | SHA256 before | SHA256 after |
|---|---|---|---|
| 20.10, right after the final check | Two phrases of the summary and of the mechanism names, the row about `final-check.txt` in the file table | D57B7DA04D903016813344DD0D9283DB8DC8D114DBA2193F51035BAC9948A6D0 | 74FEA5B930EDD17EFB0A3CC98D27C2014500F08D96BB9AF6CEEDD898A3AE8C91 |
| 20.10, recording of the candidate by Luba's instruction | The status of the candidate and the link to the list of required changes, the experiment passport, the verbatim assignment, the teacher scheme, four groups of observations; the repetition in the reversed order is separated from the main comparison | 74FEA5B930EDD17EFB0A3CC98D27C2014500F08D96BB9AF6CEEDD898A3AE8C91 | 1E173FA46FE47E949DCE193DF22C8CAC6A3D059C78C4B3E989E0E18315A9E13F |
