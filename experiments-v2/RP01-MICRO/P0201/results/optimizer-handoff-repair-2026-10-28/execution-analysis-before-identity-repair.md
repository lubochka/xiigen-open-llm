# P02: the transfer of AdamW into the DPO, the run of 28 October 2026

**4 new SFT and 8 new DPO updates** are performed. In the new run A continued AdamW **400→404**, B performed four ordinary lessons **400→404** and then the DPO **404→408**. Both arms answer the same **2 of 4** tasks right before and after the training. This experiment did not show an improvement of the correctness and a speed-up of the training.

The execution is completed with the code **0**, but the full conformity to the card is **not closed**. In passing the RNG the real streams, seeds and cursors are preserved, but the host replaced two container identifiers of the original bundle. This is an unnecessary deviation from the demand to preserve the identities. The raw `status.json` writes `VALID_FOR_NAMED_UNIT`; after the check it must not be read as a confirmation that the card is fully observed. A separate checked repair of passing the identifiers is needed, without a repetition of the training.

This report and [post-run-reader.json](post-run-reader.json) are a later reading of the saved data. They do not change the original JSON, the binary states, the log and the snapshot of the executed code. There was no packet of an independent reviewer before this report; the parent's reading of the sources and results is not called a separate independent review.

## What was violated and what really changed

The historical [attempt-0001](../attempt-0001/report.md) contained a real training but created a DPO trainer with a fresh AdamW: A began the DPO from 0, B after SFT400→404 also began the DPO from 0. Its negative result in the correctness is not an error of the run. The violation was the reset of the state of the optimizer contrary to the recipe. The old 4 SFT + 8 DPO remain a separate paid trajectory and are not renamed into the new result.

In the executed code the weights, moments, step and RNG are saved and read back before the DPO. The native continuation proof is connected with the exact saved bytes; then `TryRestoreContinuationState` is called, the exported optimizer bytes are compared with the passed ones. The admission is obtained through the server authority and a live lease. The guard of the receiver of the parameters and of the unchanged reference is preserved. Both references are separate models of the original S0; B404 was not used as a reference.

The full `state-A400`, `state-B400` and `state-B401`…`state-B404` are written at the boundaries of the stages. B404 contains the weights, the portable optimizer and the RNG. Its parameter hash `60f543d08c8a42af5e3a3aaf80c1b06b634f962962da92ca8c47fcb29fddb829` matched the earlier saved hash after the four SFT of the old experiment. The common preparation of 800 SFT was not repeated. After each DPO its own policy/optimizer/random-state files with the absolute numbers A401–404 and B405–408 are saved.

The executed recipe: the model V256/C64/H64/L1/Q4/KV2/FF176, LoRA rank4/alpha8/dropout0, q_proj/v_proj, 4 trainable arrays of 16. SFT: T1,T2,T1,T2, full next-token sequence, LR0.001, decay0, clip1. DPO: LR0.00001, beta0.1, AdamW beta1=0.9/beta2=0.95/epsilon=1e-8, decay0.01, without clipping. The effective native settings are written in `dpo-arm-A/continuation.json` and `dpo-arm-B/continuation.json`.

## The full tasks and the ordinary answers

The taking of the panel uses the ordinary `GenerateDetailed`: exactly one new token, temperature0, top_k0, top_p1, seed62001, EOS is not set. The consumer gets only the prompt; Gold is compared with an already obtained string. All 16 answers ended with `LENGTH_LIMIT`. T1/T2 are training rows, E1/E2 are held-out ones. The ids are unique; Kind/Gold/full Prompt are compared between before and after. There was no intermediate generation of B404.

| Id | Kind | Full prompt | Gold | A400 before | A404 after | B400 before | B408 after |
|---|---|---|---|---|---|---|---|
| T1 | TRAIN_RETENTION | `C# result sign: 9-4 =` | `+` | `+` | `+` | `+` | `+` |
| T2 | TRAIN_RETENTION | `C# result sign: 4-9 =` | `-` | `+` | `+` | `+` | `+` |
| E1 | EXAM | `C# result sign: 8-3 =` | `+` | `-` | `-` | `-` | `-` |
| E2 | EXAM | `C# result sign: 3-8 =` | `-` | `-` | `-` | `-` | `-` |

In each arm the training part remained 1/2, the held-out one 1/2, the whole panel 2/4. T1 is retained and the right answer E2 is retained; T2 and E1 are not corrected. The old reset trajectory had the same rows of answers and the same scores.

## The probabilities and the sign of the preference

`logP(gold)` is the logarithm of the probability of the right sign by a separate scoring Forward. The higher it is, the better for gold. `margin = logP(gold) − logP(other sign)`; a positive margin means that the right sign is more probable than the second sign. This is a comparison of two signs and not an independent check of an ordinary generation over the whole vocabulary.

| Id | logP(gold) before | logP(gold) A after | Δ A | logP(gold) B after | Δ B |
|---|---:|---:|---:|---:|---:|
| T1 | -1.3478642 | -1.3449564 | +0.0029078 | -1.3247919 | +0.0230723 |
| T2 | -2.4280252 | -2.4297233 | -0.0016981 | -2.4046450 | +0.0233802 |
| E1 | -3.0501600 | -3.0616238 | -0.0114638 | -3.0612555 | -0.0110955 |
| E2 | -2.5475588 | -2.5516630 | -0.0041042 | -2.5303288 | +0.0172300 |

| Id | Margin before | Margin A after | Δ A | Margin B after | Δ B |
|---|---:|---:|---:|---:|---:|
| T1 | +1.86123630 | +1.86771850 | +0.00648220 | +1.89682200 | +0.03558570 |
| T2 | -0.19842625 | -0.19067383 | +0.00775242 | -0.16405678 | +0.03436947 |
| E1 | -0.47885656 | -0.48585534 | -0.00699878 | -0.50378704 | -0.02493048 |
| E2 | +0.38618255 | +0.39344144 | +0.00725889 | +0.41110325 | +0.02492070 |

In B the probabilities of gold rose on T1/T2/E2, but got worse on E1. The margin of E1 got worse in both arms, more strongly in B. In A the margin of T2 improved, although the absolute probability of gold decreased: the probability of the wrong sign decreased even more strongly. All the signs of the margin remained as before; the shift of the weights did not turn into a corrected answer.

A comparison of the new final states with the old reset ends shows a changed trajectory and not a new victory in the correctness:

| Arm/Id | Old logP(gold) | New minus old logP(gold) | Old margin | New minus old margin |
|---|---:|---:|---:|---:|
| A/T1 | -1.3401961 | -0.0047603 | +1.8790083 | -0.0112898 |
| A/T2 | -2.4331780 | +0.0034547 | -0.1827326 | -0.0079412 |
| A/E1 | -3.0769408 | +0.0153170 | -0.4945805 | +0.0087252 |
| A/E2 | -2.5579062 | +0.0062432 | +0.4021782 | -0.0087368 |
| B/T1 | -1.3200488 | -0.0047431 | +1.9082718 | -0.0114498 |
| B/T2 | -2.4081535 | +0.0035085 | -0.1560287 | -0.0080281 |
| B/E1 | -3.0765360 | +0.0152805 | -0.5123933 | +0.0086063 |
| B/E2 | -2.5366840 | +0.0063552 | +0.4197502 | -0.0086469 |

The differences are computed by the saved numbers rounded by the JSON writer. The old and the new final states have a different history of AdamW; the old end is not a reference that the new one is obliged to surpass.

## DPO: to which state the indicators refer

The loss and the rewards are computed **before** the update. The native `Metrics.Step` denotes the number of the update being performed/of the output checkpoint, therefore below the input state is stated separately. `metrics.arm_a/arm_b.dpo_step_metrics.Step` is the old local index 1–4; this is not the absolute optimizer step. For the absolute states read `dpo_observations` or the separate `dpo-A-1.json`…`dpo-B-4.json`. The mask of the old files `dpo_step_00000*.json` is unsuitable for the new steps.

| Arm | Input → saved output | Loss of the input | Chosen reward | Rejected reward | Average reward margin | Share of pairs improved relative to S0 |
|---|---|---:|---:|---:|---:|---:|
| A | 400→401 | 0.75090945 | 0 | 0 | 0 | 0/2 |
| A | 401→402 | 0.75085460 | 0.000011467933 | -0.000089800360 | 0.00010126829 | 2/2 |
| A | 402→403 | 0.75076700 | 0.000026112797 | -0.000236952310 | 0.00026306510 | 2/2 |
| A | 403→404 | 0.75065500 | 0.000042760374 | -0.000427055350 | 0.00046981574 | 2/2 |
| B | 404→405 | 0.74940836 | 0.0022607030 | -0.0005125165 | 0.0027732193 | 2/2 |
| B | 405→406 | 0.74935246 | 0.0022727074 | -0.00060389045 | 0.0028765977 | 2/2 |
| B | 406→407 | 0.74926317 | 0.0022877932 | -0.00075381994 | 0.0030416134 | 2/2 |
| B | 407→408 | 0.74914956 | 0.0023046494 | -0.0009470940 | 0.0032517435 | 2/2 |

The share of the pairs here is the native indicator of reference-relative improvement and not the accuracy of ordinary answers. After the training both training pairs shifted relative to S0 in the right direction: 2/2 in A and B. But the policy itself prefers gold only in 1/2 of the training pairs, and the generation is right only in 1/2. The input B404 already differs from S0 by four SFT, therefore its first positive reward margin must not be attributed to the first DPO update.

The observed gain of the average reward margin between the first and the fourth inputs of the DPO: A **0.00046981574**, B **0.00047852425**; the difference is about **0.00000870851**. These are three intervals between input states and not a measurement of the full effect of all four updates. The old reset gains were about 0.0012550415 and 0.0012739184. The final panel is taken after the fourth update, but a separate post-update DPO loss/reward was not computed. There is no intermediate panel of generation of B404, therefore the full effect of the SFT separately from the DPO is not measured by ordinary answers. One sequential A/B does not prove a speed-up.

## How much this cost

The new budget is kept: **12 updates = 4 SFT + 8 DPO**, **16 presentations of pairs**, **16 generation**, **16 scoring Forward**. The old run cost another 4 SFT + 8 DPO; the two runs in total 8 SFT + 16 DPO, without a new common bootstrap. B has eight updates against four of A: four SFT are added, that is, 100% more optimizer updates with the same four DPO.

The native `DpoStepVectorTiming` measured **32 policy Forward + 8 reference Forward, 32 Backward, 8 optimizer calls**. The other reference Forward are served by the cache. Four SFT Forward/Backward and 16 generation Forward are counted structurally by the executed calls and not by this native timer. It comes out as **44 training Forward ≤68**, **36 training Backward ≤36**; with generation/scoring **76 Forward**. The number 76 is not compared with the limit of 68: the limit refers only to the training. All four SFT calls were completed; the native timings are written separately for each of the eight DPO updates.

| Measured boundary | Old reset run | New run |
|---|---:|---:|
| Internal wall time up to the assembly of the final metrics, ms | 7303.4098 | 10143.9147 |
| CPU in the same metric, ms | 3828.125 | 3562.5 |
| Peak working set, bytes | 66322432 | 74874880 |
| Arm A: creation/admission of the DPO, training and saving, ms | 2765.5887 | 3759.4371 |
| Arm B: DPO with preparation/saving, ms | 1386.5887 | 1582.1099 |
| Arm B: 4 SFT + per-step persistence/readback, ms | not measured | 993.9141 |

The new total wall time is higher by **38.89%**, the CPU is lower by **6.94%**, the peak memory is higher by **12.90%**. These are observations of two different runs with a changed saving/measurement; no causal conclusion about the speed of the algorithm follows from them. A is performed first and carries the warm-up. There was no separate control of the order of starting.

The right new source of the price of the SFT is [sft-cost.json](sft-cost.json): wall993.9141 ms, CPU437.5 ms, allocated26700784 bytes. This boundary includes four lessons and the saving/reading of the states; this is not a pure time of the training kernels. The fields `metrics.cost.wall_ms_arm_b_sft=null`, `wall_ms_arm_b_sft_measured=false` and the text "the stopwatch was not switched on" remained from the previous writer and are **outdated for this run**. The raw file is kept; the reader sidecar explicitly uses `sft_cost`.

The sum of the windows of the eight `StepVector` with the native publication: wall3665.5548 ms, CPU1578.125 ms, allocated109560800 bytes. This is not the whole host and not the peak memory. In the old run there was no comparable allocation counter. The provider token/money cost was not measured.

## The contract of the RNG that is not closed

The original donor has `TopologySha256=96829954a8fec676965d4d845aafdee407dd75172e5093344a08f1028232f699` and `LoraConfigurationSha256=5fd70f9b39b0e936eba429f9e922a1d1ca22e0470f0a3e0aa2d610d56bfc4ad1`. The executed host first restored this snapshot under the original identities and then saved the real RNG entries under the computed `9d2cf5531adf663ba3c2ae80d74cac7572d61000467036eb7e4a06de49aef22e` / `5e0a655afb2974c2e46d12c3b2487d98b9c64ae396a74357db200529dc4f64bc`.

At A400/B400 and all SFT boundaries B401–404 Algorithm=`splitmix64/v1`, FormatVersion=1 and all Entries of the original donor match. The domain `rms-row-reduce-probe-v1` is kept; q_proj has InitializationSeed=10418805808970986838, DropoutSeed=13825104321788942230; v_proj 4744849168154493013 and 10168552674308913324 respectively; both cursors equal 0. RandomStateStep corresponds to the optimizer step. This is a comparison of saved data, without a repeated model.

`LlmModel.CaptureRandomState` takes the entries from the real adapters but gets the container hashes from the caller. `RestoreRandomState` compares the passed identity and the actual adapter domain/seeds. `LoraRandomStateIdentity` includes in the hashes also the declared reference domain `rms-row-reduce-probe-ref-v1`; the real reference of this host is restored as S0 with the original policy domain. Such a declaration of the reference domain did not change the seed of the real policy: the derivation of each adapter depends on its own domain. It does not prove the correctness of the new container hashes relative to the pair actually installed.

`DpoContinuationProof` connects the passed random snapshot and the bytes, and the restore uses callbacks. This API **does not require** a replacement of the donor identities with `ComputeTopologySha256`/`ComputeLoraConfigurationSha256`. Therefore the numerical preservation of the stream does not close the literal violation of the card. The correction of the optimizer handoff and the real updates are confirmed; a full observance of the RNG identity is not confirmed yet.

The proposed next narrow step, **not performed** yet: after an independent review keep the original donor identities in the live Program/bridge and separately check a real native proof + `TryRestoreContinuationState` for the saved A400/B404 without `StepVector`, Forward, Backward and generation. Do not change the original payloads of this run and do not repeat the paid training. A separate proof of the readback will not become a new training run in hindsight.

## The run, the evidence and the remaining remarks

The only issued entry:

```powershell
rtk proxy pwsh -NoProfile -File C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P0201/Run-Experiment.ps1 -RunHost
```

The provider session is **32805**, the last wait is cell103. After a part of the tool output was lost at an overflow of the context the provider had already answered `Unknown process id 32805` and `exec cell 103 not found`. Therefore the final exit is confirmed by the saved process receipts and not by an invented, supposedly successfully obtained final stdout.

Build pid22920: 10:01:00.4099501→10:03:25.7947517 UTC, exit0, timeout=false; compiler summary: 33 warnings, 0 errors. The successful build and execution confirmed the availability of `SaveCheckpointToStream` and `DpoStepVectorTimingSnapshot` in the local Libs build. Runtime pid19312: 10:03:37.8550864→10:03:50.0043903 UTC, exit0, timeout=false. `entry-exit.json`: total170833.7867 ms, build_exit0, exit_code0. All the deadlines build600s/runtime1200s/total1800s are kept. `status.elapsed_ms=10328.9712` measures another, internal boundary and not the time of the external process.

Before the first model call [source-manifest.json](source-manifest.json), `executed-source/`, [assembly-manifest.json](assembly-manifest.json), [recipe.json](recipe.json) and the assigned command are saved. The manifest covers the host and the listed direct native algorithms; this is not a statement about a copying of the whole repository. The protection of an existing result stands before the failure writer in Program and in the runner; a separate negative runtime for the sake of its check was not started.

The main data: [before-A](before-A.json), [before-B](before-B.json), [after-A](after-A.json), [after-B](after-B.json), [arms](arms.json), [SFT steps](sft-steps.json), [metrics](metrics.json), [reader](post-run-reader.json), [build exit](build-1-exit.json), [run exit](run-exit.json), [entry exit](entry-exit.json). The full checkpoint files lie in `state-*` and `dpo-arm-A/B`; they are saved for a continuation without a retraining.

Four remarks are open: the RNG container identities; outdated legacy cost fields; hard-wired references to `attempt-0001` in the text definitions of the new metrics; the encoding of stdout. `run.log` contains 1175 characters `?` and not one Cyrillic character: the Russian messages were lost at the redirection. This log must not be rewritten as if the text had been preserved. The numeric JSON and the full prompts/answers are available and used above. The generator of the report and the encoding were not corrected at this post-runtime stage.

Changed are only the live Program.cs, Run-Experiment.ps1, src/Bridge/P0201DpoAdmissionBridge.cs and the new directory of the result P0201. The card, the production source/tests, other experiments, attempt-0001 and the learning-sets were not changed by this worker. The worker did not perform Git add/commit/push. The reading and the arithmetic after the terminal added no model calls. The full obligatory reading was completed before this experiment was chosen; a new full reload between the stages of P02 was not made.
