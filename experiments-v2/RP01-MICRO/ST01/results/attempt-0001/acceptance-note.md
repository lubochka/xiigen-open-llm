# Q130: the result of one training attempt, 3 November 2026

**The recorded result is accepted by the parent for RESULT_RECORDED.** The procedure is VALID. In both modes k1/k5 the regular projection A gave 2/4 right answers, the projection B 4/4: an additional difference of +50 percentage points on the four assigned families. This is an experiment with an experimental copy of the extractor and a real native learner; the product source is not changed.

B preserves the own expression of the target: for `N()=>await R()` the actual trained `Next.KindBag` contains `Await,Call`, for `N()=>Calc()` `Call`. In A both projections are empty. IDs, payload, owner/span and actual pairs are checked; lambda S1 and local function S2 are excluded. The API does not open the native neighbour trace chosen: a connection with the material is not passed off as such a trace.

| Request | Gold | Before in all the panels | A after, k1/k5 | B after, k1/k5 |
|---|---|---|---|---|
| E1 | Async | Mixed | Simple | Async |
| E2 | Async | Mixed | Async | Async |
| E3 | Mixed | Mixed | Simple | Mixed |
| E4 | Simple | Mixed | Simple | Simple |

B acquired E1/E2/E4 and preserved the match of E3; A acquired E2/E4 but lost E3. E2/E4 are preserved 2/2 in all the panels. The cold Mixed by chance gives 1/4, the simple rule "always Async" 2/4. The features of the examination repeat Current: this is an acquisition of the assigned pairs, not an unseen generalization. In k5 three copies of each family are an assigned multiplicity, not independent families.

## The actual execution and the checks

From `C:/Projects/llm_mvp_core` it is performed once:

```powershell
pwsh -NoProfile -File experiments-v2/RP01-MICRO/ST01/Run-Experiment.ps1 -AttemptId attempt-0001
```

The original tool handle is `session_id=1741`, launch chunk `8e7d6e`, terminal chunk `28aef1`, exit 0. The waiting continued through the same handle. Runner PID 6932; build PID 20336; the only producer PID 19664. There was no repeated runner/producer. The preparatory `dotnet --info`, `dotnet --list-sdks`, `dotnet --list-runtimes` were read-only; the build was performed only inside the runner.

The dose: **4 native Train, 32 presentations of pairs, 32 native Predict** (16 cold + 16 post). In addition 54 extractions and 58 windows of observation are performed; they are neither lessons nor Predict. Build/restore took **23.427 s**, the whole runtime after the build about **7.73 s**, total **34.50 s** with the limits of 300/120/600 s. The build: **0 errors, 10 RS1034 warnings** in the unchanged files `12.SemanticCompiler/Compression/SemanticTokenizerPipeline.cs` and `12.SemanticCompiler/Prediction/FileActionKnn.cs`. The baseline of these warnings was not measured.

The honest verifier before the spoiling: inner PID 24568 → 0, outer PID 18920 → 0. In a separate copy only the T1/B target bag `Await,Call` → `Call` is changed with the former ID/counts: inner PID 19000 → 9, outer PID 17124 → 9. SOURCE_BINDING remained true; `SCOPE/TARGET_KIND_MISMATCH` and `ACTUAL_NEXT_BINDING` are reached. The original honest set after the control: inner PID 17520 → 0, outer PID 15628 → 0. All these processes are completed; there is no additional Train/Predict in the saved checks.

In each honest check 10 obligatory checks, 52 addressed cases of the common finalizer, 3 synthetic counterfactuals and 9 schema controls are recorded. These are checks of the scorer on saved data, not new scientific experiments. A completely wrong E2 leaves the procedure VALID and the training goal OPEN; an omitted answer is INVALID. Omitted obligatory fields are rejected at SCHEMA, an explicit nullable CPU is accepted. 64 compile-input hashes and the DLLs executed are compared; 54 raw files matched the saved honest inventory.

## The price and the limits of the conclusion

| Resource | k1, A → B | k5, A → B |
|---|---:|---:|
| Extraction wall, ms | 1.3921 → 1.8693 (**+34.28%**) | 5.1310 → 5.8596 (**+14.20%**) |
| Native Train allocations, bytes | 1576 → 1800 (**+14.21%**) | 3984 → 4656 (**+16.87%**) |
| Native Train wall, ms | 4.1171 → 0.0934 | 0.0786 → 0.0683 |
| Post-Predict wall, ms | 18.2722 → 0.0794 | 3.1050 → 0.1119 |
| Retained estimate, bytes | 464 → 872 | 1832 → 2504 |

**The general metric-based transfer is on HOLD:** the measured costs grew by more than 5%. A separate consideration of the permitted logical correction of the right answers is not automatically closed by this HOLD.

N1 and the fixed order A-k1, B-k1, A-k5, B-k5 do not prove a stable production speed-up. There was no separate warm-up, but the obligatory preflight extractions preceded the training panels; JIT could enter the windows. The CPU of all Train is UNKNOWN. The observer took 46.1774 ms in total. Retained is an estimate of the managed heap that includes the record of the measurement, not the size of the native table. Peak working set 53 272 576 bytes is the accumulated maximum of the process. Checkpoint/restore, facade/Compile and a generalisation are not measured. The Timeout/exception cleanup is looked through in the code, the regular run did not call these branches; no runtime PASS is declared for them.

## The sources and the volume of the acceptance

- The unchanged [generated report](report.md), [raw metrics](raw/metrics.json), [runtime identity](raw/runtime-identity.json), [status](status.json), [build stdout](process/build/stdout.txt).
- [Honest before](verification/honest-before/validation.json), [corrupt validation](qa/corrupt-verification/validation.json), [honest after](verification/honest-after/validation.json), [the real external exits](qa/real-exit-control.json).
- The base of the preparation: `468b2c4c30b7d5036bb9535a23e568c405142ebf`; the exact source/card/assembly SHA are saved in raw. The check after the execution found no divergences.

The parent `/root` read report/status, all 32 answers and the snapshots of Next for 32 pairs, both honest validations, the real outer 0/9/0, the build tail; in addition it checked the inner PID 24568/19000/17520 with the exits 0/9/0, SOURCE_BINDING=true and the addressed refusals on the spoiled input, the match of all 54 raw files with the honest inventory. This is a **parent review**, not a new independent sub-agent audit. By its direct message the result is accepted for RESULT_RECORDED; the publication is performed by the parent personally.

The note is created by the executor `/root/experiment_130` from the already saved evidence. This separate note does not rewrite the generated report/raw and does not create new Train/Predict. The card Q130 was not changed; Q131 is not started by this document.
