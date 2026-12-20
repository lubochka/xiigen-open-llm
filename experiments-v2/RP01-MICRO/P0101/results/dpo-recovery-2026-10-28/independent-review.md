# An independent check of P01: the received packet and the addressed corrections

The checker: `/root/p01_review`. Received on 28.10.2026 through collaboration; the original packet was not a file. This text is a recording of the summary of the packet passed by the parent `/root`, with the answer of the executor explicitly separated. The verdict of the checker: **REVIEW_NEEDS_FIX**. This is one independent check; the following readback of the parent and this repair are not a second independent check.

## Three remarks of the checker

1. **P1: a repeated direct start of the DLL destroys the completed results.** In the executed edition of `RecoveryProgram.cs:96` the existing-result guard throws an exception inside `Run`; the catch of `Main` at lines 88–90 overwrites status/report. A refusal before this catch is required.
2. **P2: the time binding of the DPO metrics.** `DpoTrainer.cs:964` gets the policy forward and loss/rewards before `ApplyOptimizer` at line 1001. For `metrics.Step=401..404` the input states have steps 400..403; the output weights/optimizer have steps 401..404. The number of the publication is not the number of the state on which the loss is computed.
3. **P2: the clarity of the report.** The meaning of rank 4/8 has to be explained, the full prompts and TRAIN/EXAM have to be given, the performed repair of the admission has to be separated from the conclusions about the quality.

## What the checker confirmed

- RecoveryProgram, NativeAccess, the csproj and the runner are read completely; PRIMARY and the needed native methods are read at their addresses.
- The binary optimizer states: the format XIIGADWS/v2, steps 400..404, four keys, finite nonzero moments and the exact EOF.
- The new S400 are numerically equal to the old S400. Each DPO transition changes only four q/v tensors; the base is unchanged. The native checkpoints match the saved state-DPO.
- The materialiser uses the exact masks; gold is not fed to the generator. The live lease/mutation guards and the integrity of the reference are checked.
- The eight raw DPO records agree with metrics/native: 32 policy Forward, 8 reference Forward, 32 Backward, 8 optimizer calls. The total budget of 880 Forward/832 Backward agrees.
- The checker read build/run/exit0; did not perform these commands personally.

The limits of the check: there were no new build/tests/inference/train/checksum; the files were not edited; the common instructions are read at their addresses and not completely. No git delta is found for the old attempt; cards that were dirty in advance must not be attributed to the executor. A complete immutability of the product tree and the identity of the executed DLL are not checked independently.

## The answer of the executor after the check

- P1: in the current `src/RecoveryProgram.cs` the check of the existing status is at the beginning of Main, before Directory.CreateDirectory and before try/catch; it outputs the cause to stderr and returns 3. A direct repetition of the DLL **was not performed**. The old source is kept byte for byte before the edit: [executed-source/RecoveryProgram.cs.txt](executed-source/RecoveryProgram.cs.txt). The behaviour of the training stretch is not changed.
- P2 of the metrics: [reader-metadata.json](reader-metadata.json) is added with the input and the output optimizer step for each of the eight records. The primary raw/state/status/exit are not rewritten.
- P2 of the report: [report.md](report.md) is rewritten by the existing data, with the full tasks, the regressions, the price and the limits of the conclusion. The previous edition is kept as [report.generated-at-run.md](report.generated-at-run.md); this snapshot contains also the addition about the price made after the run.

After the execution the source is changed only by the move of the guard and by explanatory comments. The description of the recovery is made more precise in the csproj. One target build after the repair ended with exit 0: 0 warnings, 0 errors, 27.33 s; the original process handle is 41862. The log is [post-review-build.log](post-review-build.log), the initial `build.log` did not change. New results of a training or a repeated runtime check of the guard are not claimed by this repair.
