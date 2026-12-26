# N62-R1: the comparison of the bits of the frozen base inside the real DPO update is switched to byte ranges

Domain: documentation of C# code. Executor: Kiro, the Autopilot mode (the name of the base model is not presented in the session).
Checker: the check was not performed.
Status: completed. Sources: [the passport card](../../../cards/N62-neural-update-costs.md#queue-r1), [the launch passport](study.json), [provenance](provenance.json), [input](train.jsonl), raw data [arm A](A/arm-result.json) and [arm B](B/arm-result.json), [the source manifest](C:/Projects/llm_mvp_core/35.ExperimentsV2/Experiments/Rp01Micro/N62-R1/source-manifest.json), [the dependency manifest](C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/N62-R1/dependency-manifest.json).

## What was changed

One factor. The original method is `DpoProjectLoraRecipient.RequireValid` in `11.DPO/DpoTrainer.cs` (lines 228–272 at ref `62bcc8f`). It checks that the frozen base of the policy and of the reference matches bitwise, and it is called before and after the mutation and inside the update transaction, and not only in the report. In the original code the comparison goes element by element: `Select(BitConverter.SingleToInt32Bits).SequenceEqual` over each of the 39 base tensors.

A is the full original copy. B: only this comparison is replaced by `MemoryMarshal.AsBytes(...).SequenceEqual(...)`. Kept: the surrounding negation, `bases.Contains`, `Invalid()`, the order of the checks, the reconciliation of shapes and names, `HashReference` and the constant-time comparison. Both paths compare the full bits, including the signed zero and the NaN payload, and not numeric equality. For an array whose byte length is not representable in Int32, the original comparison is kept.

The former q/v-LoRA adapter of rank 8 on all four blocks is trained; the lesson is written into 16 trainable tensors; they are read by `DpoTrainer.StepVector` through the native AdamW.

## What it was checked on

The two lessons of the card verbatim, the order D-T1 → D-T2, batch 1, exactly two updates per arm. The input is `train.jsonl`, 2 pairs, sha256 `abb353b3…`.

The initial state is the real saved B0 `rp01-csharp-small/v1` of step 1 without a parent, weights `a65887cc…`, manifest `c5f4f7da…`, 55 checkpoint tensors and 39 base ones. Loaded three times by the canonical loader: the policy, an independent reference, a fresh readback. The policy hash before training matched the reference: `2ba6bd6d…` in both arms.

The build: three full experimental libraries `TrainingLoop`, `DPO`, `ContinuousLearning` of 101 copied files plus a thin executable, on an unchangeable boundary of 27 ready assemblies. The check after the reference resolution confirmed that the replaced assemblies come only from the local projects of the current arm. The mutation permission was issued by the real chain authority → lease → capability; external teachers, scorers, Evaluate and Generate: zero.

The budget by the plan: one build per arm, 4 calls of `StepVector` in total. Actually the same. Beyond the budget, separately: the first build failed on `GenerateDepsFile` with a duplicate key `TrainingLoop`; the launch did not start at that; the cause is that the transitive resolution pulled in the original DLL of the same name; the dependency search is switched off in `Directory.Build.props`. The first study preparation broke off on the method `RandomNumberGenerator::Fill`, which is absent in PowerShell 5.1, and completed at the second attempt without overwriting the inputs. Three preparation scripts are tooling beyond the exact list of Host-root files.

## What came out

By the saved receipts both arms performed two updates each; the recorded final hashes and metrics matched. The TRAIN target quality was not measured separately. This edit of the report refines the conclusions; the raw and the launch did not change.

| Indicator, unit and scope | A before | A after | B before | B after | Change and meaning |
|---|---:|---:|---:|---:|---|
| Policy hash, all 55 tensors | `2ba6bd6d…` | `7676e8b1…` | `2ba6bd6d…` | `7676e8b1…` | matched bytewise; the factor did not change the training |
| Changed adapter tensors, of 16 | — | 16 | — | 16 | a real writing of the parameters |
| Changed base tensors, of 39 | — | 0 | — | 0 | the base stayed bitwise frozen |
| Reference hash | `2ba6bd6d…` | `2ba6bd6d…` | `2ba6bd6d…` | `2ba6bd6d…` | the reference did not change |
| DPO loss, step 1 | — | 0.91264373 | — | 0.91264373 | matched |
| DPO loss, step 2 | — | 0.9189987 | — | 0.9189987 | matched |
| Preference margin, step 2 | — | −0.009629821 | — | −0.009629821 | matched and is still negative |
| Pair accuracy, step 2 | — | 0 | — | 0 | matched |

Readback in both arms: optimizer step 2, the optimizer bytes equal the live ones, the fresh weights equal the live ones, the RNG state is reopened.

The cost of two real updates:

| Reading and scope | A | B | B−A |
|---|---:|---:|---:|
| Bytes allocated | 3 764 969 984 | 3 764 879 480 | −90 504 (−0.002 %) |
| The phase `applyOptimizer`, which includes the recipient check, ms | 1 873.27 | 378.60 | **−1 494.67 (−79.8 %)** |
| Forward pass of the reference, ms | 8 921.34 | 7 267.89 | −1 653.45 — the factor does not change this |
| Forward pass of the policy, ms | 6 486.17 | 6 144.64 | −341.53 — the factor does not change this |
| Backward pass, ms | 7 882.82 | 6 488.21 | −1 394.61 — the factor does not change this |
| Total training time, ms | 40 977.32 | 24 298.85 | observation, causality not established |
| CPU time, ms | 32 578.13 | 22 140.63 | observation, causality not established |
| The peak of the working set of the process, bytes | 996 343 808 | 962 547 712 | observation, causality not established |
| Generation 0 garbage collections | 188 | 189 | +1, a numeric worsening; significance not established |
| Generation 1 garbage collections | 12 | 13 | +1, a numeric worsening; significance not established |
| Generation 2 garbage collections | 9 | 10 | +1, a numeric worsening; significance not established |

## The gains and the deteriorations

The measured time of the phase `applyOptimizer` with the recipient check: 1 873.27→378.60 ms, a ratio of about 4.95×. In A over two different lessons 993.13/880.13 ms, in B 192.71/185.89 ms. This is a useful observation with an unestablished causality: the same phase name and two steps inside an arm do not remove the fixed A→B/process confound. The timer does not isolate RequireValid; a stable speed-up of this check and its size are not proven.

In allocated bytes a small useful decrease was recorded: 3 764 969 984→3 764 879 480, −90 504 bytes (about −0.002404%). By the rule of a useful measured effect this is a local success on its axis. This is not the retained heap, not the clone payload and not a proven economic gain; the exact mechanism of such a small difference is not isolated by the data.

The GC0/1/2 counters grew by one each: [188,12,9]→[189,13,10]. The numeric worsening is kept next to it; its significance and cause are not established.

There is evidence of an actual update: 16 adapter tensors changed, the base stayed frozen, saving/readback of the state were recorded. This by itself is not a positive learning output. The preference margin of the second lesson is −0.009629821 and the pair accuracy 0; the metrics of two different lessons must not be treated as before/after of one target. In this saved launch Evaluate/Generate=0, the TRAIN target NLL/rank/answer panel is absent; the later card does not add these measurements retroactively.

## The limit of the conclusion and the candidate of a change

By the recorded receipts in this A/B the final hashes of the weights/optimizer, both losses, the margin and the accuracy matched; the base stayed frozen. This is local evidence of keeping the behaviour on the assigned budget, without a universal conclusion for any training. The phase became shorter by the saved measurements; the causal share of RequireValid and a speed-up of the check itself are not established.

A speed-up of the whole update is not proven either. The full time differs by 16.7 s, CPU by 10.4 s; outside applyOptimizer the untouched phases changed too. The first step A: 21 948.09 ms, the second: 15 126.89; B: 11 688.37/11 891.42. A warm-up of the process is a possible explanation, not an established cause. New runs to find out the cause are not assigned; do not repeat the saved R1.

Also not measured: the quality of answers, the transfer of the gain to long schedules and to models of another size.

The transfer candidate: `11.DPO/DpoTrainer.cs`, the method `DpoProjectLoraRecipient.RequireValid`: compare the frozen base through `MemoryMarshal.AsBytes(...).SequenceEqual(...)`, keeping the original comparison as a fallback path for arrays whose byte length is not representable in Int32. The semantics of the comparison do not change: the same bits are compared. The main code is not changed by this experiment, the decision about the transfer is up to Luba.
