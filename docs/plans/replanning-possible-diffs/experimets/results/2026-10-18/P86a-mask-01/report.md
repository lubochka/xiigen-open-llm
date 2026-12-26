# P86.a, the fractional mask: the performed check of the real DPO component

18 October 2026. **The inconsistency is confirmed on the current native float32 component.** For the masks `[0.25,1]` and `[0.75,1]` the real legacy backward gives a different scale of the derivative than the numerical derivative of its own weighted score. The experimental coefficient `mask_i/sum(mask)` agrees with it on the whole chosen grid. The binary control and the zero separate token pass. The production code was not fixed; training was not launched.

This is the result of one limited P86.a, with one stopped preliminary attempt on an outdated DLL and one successful measuring launch. The 216 rows of coordinates/steps are not 216 experiments, check passes or independent experiments. There is no independent reviewer in this package yet; the parent assigns the check separately.

## What was really called

HEAD `7be28a0d24937e3100af8ffa7701518e1022745c`, branch `codex/dpo-implementation`. The harness calls the real `DpoTrainer.ComputeTargetLogProbs` and `DpoTrainer.BackwardLogProbs` through reflection; the private `PolicyLogProbGraph` contains artificial logits. The gradient is measured over the logits, and not over a LoRA parameter. A neural network, tokenizer, checkpoint, optimizer, inference and `Step` are not created and not called.

The existing `11.DPO/bin/Release/net9.0/DPO.dll` was used, SHA-256 `0f9197d7786483e7b67d4a6518eba500a7efd758ed8c358ac2f082c98e563b1e`. Checked: the checksum of the document in the portable PDB, the PDB content ID against the DLL debug entry and the hash of the actually loaded DLL. The four checks correspond to the current `DpoTrainer.cs`, `DpoExactPairMaterial.cs`, `DpoBatch.cs` and `Tensor.cs`. This is a concrete check of these sources and builds, not an audit of the whole repository. The full SHA/MVID/methods/IL hashes: [native-provenance.json](native-provenance.json); the loaded assemblies and the environment: [environment.json](environment.json).

The first Debug candidate was rejected before computing the derivatives: the checksum of the source did not match. Its build exit 0, run exit 2 are kept in [attempt-01-stale-debug](attempt-01-stale-debug/command-receipts.json). The Release candidate passed the same guard. The production project and its dependencies were not rebuilt; only the harness was built. The change of the reference path before the measurement is described in [amendment-01-before-measurement.md](amendment-01-before-measurement.md). The inputs and tolerance did not change.

## Inputs, method and result

Before the launch [preregistration.md](preregistration.md), [inputs.json](inputs.json) and [frozen-before-run.json](frozen-before-run.json) were saved. Logits: two active rows; the third has no next-token target; vocab=3, IDs `[0,2,1]`, the full mask `[0,m0,m1]`. The logits, IDs and masks are identical in all A/B. The main function `S = sum(mask*log p)/sum(mask)`; upstream=1. Beta/reference are fixed only as context: the full DPO loss was not checked here.

For float32 h `{1e-2,3e-3,1e-3}*max(1,abs(theta))` was used, abs tolerance `3e-4`, rel tolerance `5e-3`, tiny `1e-7`. For float64 `{1e-4,3e-5,1e-5}`, abs `1e-8`, rel `1e-6`, tiny `1e-12`. The central difference takes into account the actual representable theta+ and theta−. Passing is defined by the abs OR rel tolerance; the sign and the stability of the grid are recorded separately.

| Mask of two targets | Maximal abs error of native A | Maximal abs error of B against the native score | A: within tolerance | B: within tolerance |
|---|---:|---:|---:|---:|
| `[0.25,1]` | 0.1510076504 | 0.0000505245 | 9/27 | 27/27 |
| `[0.75,1]` | 0.0359692049 | 0.0000441325 | 9/27 | 27/27 |
| `[1,1]` | 0.0000252796 | 0.0000252796 | 27/27 | 27/27 |
| `[0,1]` | 0.0000408073 | 0.0000408073 | 27/27 | 27/27 |

In each row 9 coordinates × 3 h. For the fractional masks only three unused coordinates pass in A; **all six active coordinates diverge at each h**. This is a difference of scale, not of sign: sign mismatches=0 in all cases. All 9 coordinates of each case are stable by the sweep criterion written in advance. Zero-token gives exactly zero gradient over the excluded row.

For example, for `[0.25,1]`, coordinate 2, h=0.003: A=0.2421885431, B=0.0968754217, numerical=0.0968767385. For coordinate 4: A=0.2516269088, B=0.4026030600, numerical=0.4025868235. A divides the upstream equally between the two positive targets; B uses 0.2 and 0.8. For `[0.75,1]` B uses 3/7 and 4/7. This is the only changed mathematical factor.

A separate **float64 simulation**, not a native double: the maximal error of B was `1.2854e-10` for `[0.25,1]`, `9.1339e-11` for `[0.75,1]`; in all four cases B passes 27/27. The mathematical model of A reproduces the expected divergence. These numbers are not passed off as the precision of the real Single component. All 216 records, including the failed A and the zero coordinates: [coordinates.json](coordinates.json). Summary and stability: [summary.json](summary.json).

## Edge cases and applicability

For the all-zero mask and sequence length=1 (no predicted token) native returns score=0 and a finite zero gradient without an exception. The experimental B refuses at a zero sum. The refusal contract desired in advance is **not met** by native; the actual behaviour is zero/no-op. This is a separate question of the contract, not NaN and not a proof of a mathematically defined weighted mean. [edges.json](edges.json) contains both cases. It does not follow from this experiment that the existing contract officially promised an exception.

The real `DpoExactPairMaterial.CaptureAndValidate` accepted the legacy batches with `[0,0.25,1]` and `[0,0.75,1]` and kept the values: [legacy-caller.json](legacy-caller.json). This proves the admission of a fractional mask at the capture level of the component. The further admission, mutation permit, `Step` and subject consumer were not executed. By the source, `Step` uses `CaptureBatch` → `ForwardPolicyBatchLogProbs` → `BackwardLogProbs`, but the full path is not checked by this launch.

The current exact-v2 creates masks of 0/1 (`DpoExactPairMaterial.cs:178–181`) and chooses a different sumTargets objective. **A cause of the quality of RP01 does not follow** from this P86.a. It is not established which ordinary user consumer really supplies fractional legacy masks. There are no eight subject wins and no improvement of translation, programming or documentation here.

## Four groups of observations

| Group | Actual observation and limit |
|---|---|
| Speed | Updates=0; the training speed, the training token/s and time-to-quality are not applicable. One measurement of 1000 native calls after 100 warmup: 4.6841 ms, 4.6841 μs/call. The creation of Tensor/graph, score and reflection are included. This is not a pure backward kernel and not training throughput. The B timing was not measured: its mathematical surface is different; a speed-up of the product is not claimed. |
| Accuracy | The consistency of the derivative on the chosen panel improved: B passes the whole float32 sweep; A does not pass the active fractional coordinates. The subject accuracy and the learner quality were not measured. There are no sign losses; the binary control does not change. |
| Memory | Only the harness process: WorkingSet before timing 39.3555 MiB, after 41.6055 MiB; process peak 46.7227 MiB. 2,832,040 bytes of managed allocations in the timing loop. This is not the whole group build/processes, not the full cost of the computer and not independent A/B peaks. VRAM is not applicable: there are no GPU calls. Checkpoint/index/optimizer are absent; trainable parameters/updates=0. |
| Layers and levels | Total/trainable neural layers and Unit/Flow levels are not applicable: the model and Unit/Flow were not created. The value of the derivative of the logits is not passed off as a reached depth of the network. |

The successful build took 3.162 s, the run command 0.790 s; inside the process up to the writing of the timing receipt 0.337 s. The first stopped attempt additionally required a build of 5.521 s and a run of 0.732 s. The full cost of the preparation, of the work of the tools and of the whole group of processes was not measured. [command-receipts.json](command-receipts.json), [timing-memory.json](timing-memory.json), [build.log](build.log), [run.log](run.log).

## Reproducibility and limits

The exact build command and the exact command `dotnet <harness.dll> <run-folder>` are written in the receipts. The script [run.ps1](run.ps1) performed them in sequence; since it writes fixed names, it must not be repeated over this package — the next launch must get a new folder/ID. The check source [Program.cs](harness/Program.cs) and [csproj](harness/P86Harness.csproj) stay next to the result. The original production DLLs are kept only as existing local dependencies and hashes; a future machine must get builds matching these hashes, or register a new build separately.

The permission and requested model/effort are written in the prereg and the daily journal; runtime model attestation is not available. The executor is `/root/p86_native_mask_experiment`. It wrote the harness itself and performed the commands; it did not launch child agents. The card P86 and the metric were read in full; the strategy and the big governance/skills were used by the applicable chosen fragments and the parent's indexing. A full repeated load of the huge governance files is not claimed by this worker.

Only the results in this run and the daily Markdown index/log were changed. Not launched: broad tests/CI/coverage, neural training, inference, optimizer updates, git commit/push. There are no fixes of production DPO, weights, dataset or tokenizer.

The next boundary of proof for P86: at a separately assigned bounded continuation, go through an admissible real legacy caller up to a LoRA coordinate and, if P86.b is needed, a separate identical A/B training with an own answer of the consumer. The current package completes only the component part of P86.a; it does not prove the quality of a trained model.
