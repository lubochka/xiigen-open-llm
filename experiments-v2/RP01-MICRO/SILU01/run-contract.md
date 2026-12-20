# The contract of the start of the experiment SILU-SIGMOID-REUSE-01 (number 46)

This file records the facts about the created host that were checked by the author before the only
permitted start. The card of the experiment was not changed: the acting order of Luba
directly forbids editing the card, therefore the information about the SDK,
the command and the paths assigned by the card is recorded here.

## The only entry

    pwsh -NoProfile -File C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/SILU01/Run.ps1

Without parameters. The only identifier of the start is `SILU01-R1`.

## Exactly two sequential commands inside the entry

The working directory of both commands is the root of the host
`C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/SILU01`.

    dotnet C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/SILU01/Runner.csproj -c Release --nologo   (the build command: dotnet build <project> -c Release --nologo)
    dotnet C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/SILU01/bin/Release/net9.0/SILU01.dll

The second command is performed without arguments.

## The paths

| Purpose | Full path |
|---|---|
| Root of the host | C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/SILU01 |
| Output of the build | C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/SILU01/bin/ |
| Intermediate files | C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/SILU01/obj/ |
| Built program | C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/SILU01/bin/Release/net9.0/SILU01.dll |
| Common trained start (S) | C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/_shared-learned-starts/h64-silu/v1 |
| Saved start of the producer | C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/SILU01/s0/SILU01-R1 |
| Root of the results (R) | C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/SILU01/results/SILU01-R1 |
| Journals of the start | C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/SILU01/logs |
| Claim of the start | C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/SILU01/execution-SILU01-R1.claim |
| Claim of the native entry | C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/SILU01/study-SILU01-R1.claim |

The longest planned path of a source is 115 characters, the limit of the card is 220.

## The actual environment observed before the start

| What | The observed value |
|---|---|
| `dotnet --version` | 10.0.302 |
| Installed SDKs | 9.0.316; 10.0.302 |
| Runtimes Microsoft.NETCore.App | 8.0.29; 9.0.18; 10.0.10 |
| `pwsh` | 7.6.7 |
| `global.json` in the root of the repository | absent |

`net9.0` is the target platform of the build and not the version of the installed SDK. The build goes
by the kit 10.0.302, the execution by the runtime 9.0.18.

## The pinning of the sources

| What | Value |
|---|---|
| Pinning commit | fb9175cc752d41e1cb525e0609b7c96140940217 |
| Fingerprint of the tree `src` | e448640bd1f2fe2c65adcc0b5ffcb02e7f5539e6 |
| Files copied | 36 of 36, all the fingerprints matched the table of the card |
| The only file changed | src/00.TensorCore/Core/TensorOps.cs, the method `Silu(Tensor, CancellationToken)` |
| Difference of the only factor | factor.patch |
| Table of the sources | source-manifest.tsv |

## The draft check of readiness before the start

It is performed outside the directory of the experiment and outside the common set, in the draft directory of the session. Not
a single update of the model and not a single training step; the results do not enter the budget
of the experiment and are not a proof of the hypothesis.

| Check | Result |
|---|---|
| Build of the real program of the experiment with the pinned sources | successful, 0 warnings, 0 errors |
| Composition of the model | 4 trainable arrays, 12 frozen ones |
| Records of the checkpoint and bindings of the optimiser | 16 and 16, there are no repeated keys and objects |
| Names of the trainable arrays | lora.block_0000.q_proj.lora_a/lora_b; lora.block_0000.v_proj.lora_a/lora_b |
| Circle of the checkpoint | 320620 bytes, the typed check passed, a fresh loading gave the same weights |
| Circle of the state of the generator | matched completely; the fingerprint of the topology c8d4a2f9…, the fingerprint of the setting of the adapters 53ac9cf8… |
| The only factor on a direct call of SiLU | the gradients matched bit for bit; arrays of the denominator 0 with the switch off and 1 with it on; the payload 14784 bytes |
| Reachability of SiLU in a training pass | one node of the graph, 3696 elements, which equals 21 positions by 176 of the width |

The expected payload of one array of the denominator from the card, 21×176×4 =
14784 bytes, was confirmed by an observation.
