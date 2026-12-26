# P02: the state is transferred without a reset of AdamW

Two variants are compared: **A: four steps of preference training straight away; B: four additional ordinary lessons before the same four preference steps.** Both variants begin with one saved S400 and use a separate unchanged reference S0.

The transfer of the state is corrected and checked: **A400, B404, the final A404 and B408** are restored through the common native handoff with the original donor identities, a full comparison of the weights/AdamW/RNG and of the unchanged reference S0. The separate recovery was completed with **exit 0**, without a new training or a computation of answers.

**The quality did not improve: both arms remained 2/4→2/4.** These numerical results are obtained **before the correction of the RNG identity** in an already paid run. The recovery confirmed the fitness of the corrected saved states for an import; it is not a repeated training or a new measurement of the quality.

## The tasks and the answers

In all four panels the ordinary `GenerateDetailed` got only the full prompt, without gold: max_new_tokens=1, temperature=0, top_k=0, top_p=1, seed=62001, EOS is not set. All the answers ended with `LENGTH_LIMIT`.

| Id / kind | Full prompt | Gold | A before → after | B before → after |
|---|---|---|---|---|
| T1 / training | `C# result sign: 9-4 =` | `+` | `+` → `+` | `+` → `+` |
| T2 / training | `C# result sign: 4-9 =` | `-` | `+` → `+` | `+` → `+` |
| E1 / held-out | `C# result sign: 8-3 =` | `+` | `-` → `-` | `-` → `-` |
| E2 / held-out | `C# result sign: 3-8 =` | `-` | `-` → `-` | `-` → `-` |

The training and the held-out parts remained at 1/2 each. In B logP(gold) grew on T1/T2/E2 but decreased on E1; in A it grew only on T1. The margin of the right sign against the wrong one on E1 got worse in both arms, more strongly in B. Not one sign of the margin changed. Both training pairs shifted relative to S0 in the right direction, however T2 is still answered wrong: reference-relative improvement does not equal correctness. A speed-up is not established by one sequential A/B.

The full logP, margins, the old reset baseline and the pre-update DPO loss/rewards are saved in the [detailed analysis before the identity repair](execution-analysis-before-identity-repair.md) and in the [reader of the numerical run](post-run-reader.json). These documents reflect the state of the check before the present repair. The local `dpo_step_metrics.Step` there equals 1–4; the absolute inputs of the DPO are A400–403/B404–407, the output checkpoints are A401–404/B405–408. The panel of the generation of B404 was not taken separately. The last pre-update loss/reward is not called a metric of the final checkpoint.

## What is corrected and what is checked

The historical `attempt-0001` really performed 4 SFT and 8 DPO but reset AdamW before the DPO. The new numerical run transferred the moments and the step: A DPO 400→404; B SFT 400→404 on T1, T2, T1, T2, then DPO 404→408. Both independent references remained the original S0.

In this new run the host needlessly changed two RNG container identities. An independent [review /root/p02_review](identity-preserving-readback/review-before-repair.md) established: the hashes do not feed the numerical RNG, Forward or AdamW; the real stream/seeds/cursors was preserved. Therefore the training was not repeated. This is **one review before the repair** with an explicitly limited reading; it is not a check of the new execution or a full personal reload of the reviewer.

Now the training and the recovery use one path: admission → recipient/profile → exact-byte continuation proof → native trainer → `TryRestoreContinuationState` → a full readback. The training entry still rejects updateCount<1. The recovery has a separate entry and ends with `ReadbackOnly`; the loop `RunUpdates/StepVector` is not passed to it. The expected identity is checked against the pinned donor RNG, the generation recipe and the original RD01 identity recipe, and is not taken on faith from the snapshot being corrected.

| Separate readback | Imported step before → after | Weights / full AdamW / RNG | Reference S0 |
|---|---|---|---|
| [A400](identity-preserving-readback/A400-readback.json) | 400→400 | matched | unchanged |
| [B404](identity-preserving-readback/B404-readback.json) | 404→404 | matched | unchanged |
| [A404 final](identity-preserving-readback/A404-final-readback.json) | 404→404 | matched | unchanged |
| [B408 final](identity-preserving-readback/B408-final-readback.json) | 408→408 | matched | unchanged |

In the separate `identity-preserving-readback/states/*` the weights and the optimizer are saved without a change of the bytes. In the RNG only TopologySha256/LoraConfigurationSha256 are changed; the version/algorithm/entries/absolute step are preserved. The final original XRGN are read by the standard `RepositoryOwnedDpoRandomStateFile.OpenAndValidate`. The new `rng.json` are honestly marked typed JSON containers, really deserialised and imported, and not JSON under the guise of XRGN. For each state there is a provenance with the exact original files, the old/new identity and the connection with the paid weights.

The recovery added **0 SFT, 0 DPO, 0 Forward/Backward, 0 generation/scoring, 0 optimizer updates**. The zero delta of the optimizer step and the empty step receipts are observed in the real result; the absence of computing calls is grounded on the stated executed chain without the training/inference API, and not on constants passed off as telemetry. The creation of the models and the import of the state were really performed. The proof is limited to these four states; the old intermediate checkpoints were not rewritten.

## The price and the exact limits

The new numerical run cost **4 SFT + 8 DPO**, 16 presentations of pairs, 16 generation and 16 scoring. Separately, the old 4 SFT + 8 DPO were paid earlier. A ready S400 is used; **new bootstrap updates 0**, we do not recompute the historical preparation here.

The native timing of the new training: 32 policy Forward + 8 reference Forward, 32 Backward, 8 optimizer calls. Together with the structurally counted SFT: 44 training Forward/36 Backward with the limits of 68/36. All Forward with generation/scoring are 76; this is a mixed count and not only native telemetry.

| Measured price | Old reset run | New numerical run |
|---|---:|---:|
| Internal wall time, ms | 7303.4098 | 10143.9147 |
| CPU, ms | 3828.125 | 3562.5 |
| Peak working set, bytes | 66322432 | 74874880 |
| 4 SFT together with persistence/readback, ms | not measured | 993.9141 |

The wall time grew by 38.89%, the CPU decreased by 6.94%, the peak grew by 12.90%. The saving/measurement and the conditions of the run changed; these numbers do not prove a speed-up or a slow-down of the algorithm. B got four additional SFT: eight optimizer updates against four of A.

In the raw file of the numerical run the legacy cost fields wrongly say that the SFT was not measured; the right source is [sft-cost.json](sft-cost.json), including persistence/readback: CPU 437.5 ms, allocated 26700784 bytes. The future writer is corrected and compiled, as are the references to the current metrics and the designation of the local/absolute steps; a new training run for the sake of a check of the writer was not performed.

The separate recovery cost **2793.6737 ms of the external process**, the target build 62301.8479 ms; the whole official entry 76862.1648 ms. This is an additional price of the correction and the check of the state and not additional lessons. The CPU/allocation of the recovery were not measured separately; the provider's monetary cost is unknown.

## The execution and the remaining check

One official entry, provider session 45592, a real terminal exit 0:

```powershell
rtk proxy pwsh -NoProfile -File C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P0201/Run-Experiment.ps1 -RecoverIdentity
```

[Build](identity-preserving-readback/build-1-exit.json): exit 0, 32 warnings / 0 errors; [recovery](identity-preserving-readback/recovery-exit.json): exit 0, timeout=false; [entry](identity-preserving-readback/entry-exit.json): exit 0. The limits of build 600 s / recovery 120 s are kept. The executed sources/config/command and the DLL identities are pinned inside the separate recovery output before the import. The guard against a repeated result acts before the writer, including the direct DLL entry; a separate negative runtime was not started.

UTF-8 is corrected on the side of the producer. The same runner capture preserved a real string: «Успешно восстановлены четыре состояния без дополнительного обучения и без порождения ответов.» (Four states are successfully restored without additional training and without a generation of answers.) It is read from [recovery.log](identity-preserving-readback/recovery.log). The old damaged stdout and the original raw/status/exit/snapshots were not reconstructed.

The detailed previous report is saved separately; the card, the production source/tests, other experiments and attempt-0001 were not changed by this worker. It did not mutate Git. [The final independent review /root/p02_review](identity-preserving-readback/review-after-repair.md) **accepted the narrow repair without blocking findings**: the corrected handoff and the import of the four states, including the final A404/B408, are confirmed. The publication of the particular P02 candidate is recommended without a repeated training. This is not a whole-project PASS, not a new measurement of the quality and not a confirmation of an already performed publication.