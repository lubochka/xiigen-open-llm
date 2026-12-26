# P05Q01: 400 steps of ordinary training, 0 of 6 right full answers

**400 steps of ordinary training on right examples (SFT)** are performed. Before the training, in the best intermediate measurement and after the training there are **0 of 6** right full answers. All 20 checks after every 20 steps gave the same result. Even with permitted synonyms there are 0 of 6 right full answers. Not one of the 126 answers ended with the set line feed LF: each reached the limit of 9 tokens. The process was completed in the regular way: TERMINAL_UNQUALIFIED, exit 0.

The loss on the four new training rows decreased, and on the two rows of the previous skill it grew. The updates really changed the model and its training loss, but a right full free answer with LF did not appear. The common prepared point S1 is not reached, therefore the comparison of the sum and the average A/B **was not started**; its hypothesis is **NOT_TESTED** and not refuted. The training goal is OPEN, the transfer HOLD. The limit of 400 steps, the seed, the data and the rule of reading an answer did not change. S1 restore, EXAM, A/B DPO, 32 factor generations, 128 candidate Forward and formula controls are NOT_RUN.

## How to read the actual answers

The tables show the real byte/token IDs. The ASCII bytes are left visible; the others are written as `\xNN`. LF equals `\x0A`. Invalid UTF-8 bytes explain the replacement characters in ProducedRaw; this is the output of the model and not a damage of the UTF-8 logs. The numbers of the tokens are saved directly at the generation and not restored from the decoded text. All the rows shown have 9 tokens without LF.

The "best" panel is update 20, the first of 20 identical results 0/6; there was no separate search for a checkpoint or a new run. The strict qualification demands the exact teaching target, including the long positive/negative and LF. An admissible synonym does not close the mastering of the long teaching target.

## The initial panel S0: strict 0/6, semantic 0/6

| ID | Exact teaching target, bytes | Actual bytes, ASCII escapes | Actual token IDs | Stop |
|---|---|---|---|---|
| T1 | `"+\x0A"` | `"\xA7r\xE3\x10x\x22\xBEY\xBC"` | `[167,114,227,16,120,34,190,89,188]` | LENGTH_LIMIT |
| T2 | `"negative\x0A"` | `"*Q\x08\xA9\x80\xDD\xECJ\xED"` | `[42,81,8,169,128,221,236,74,237]` | LENGTH_LIMIT |
| T3 | `"positive\x0A"` | `"\xFFl\xF4\x89\x15:\x18\xF7\x89"` | `[255,108,244,137,21,58,24,247,137]` | LENGTH_LIMIT |
| T4 | `"-\x0A"` | `"\xFFl\xF4\x89\x15:\x18\xF7\x89"` | `[255,108,244,137,21,58,24,247,137]` | LENGTH_LIMIT |
| R-T1 | `"+\x0A"` | `"+xEN-\x9C\xBEY7"` | `[43,120,69,78,45,156,190,89,55]` | LENGTH_LIMIT |
| R-T2 | `"-\x0A"` | `"+x\x22\xFBU\xFFX\x1D:"` | `[43,120,34,251,85,255,88,29,58]` | LENGTH_LIMIT |

## The best by strict, the first draw: update 20, strict 0/6, semantic 0/6

| ID | Exact teaching target, bytes | Actual bytes, ASCII escapes | Actual token IDs | Stop |
|---|---|---|---|---|
| T1 | `"+\x0A"` | `"*\xD2\x15:\xC9iy:\x00"` | `[42,210,21,58,201,105,121,58,0]` | LENGTH_LIMIT |
| T2 | `"negative\x0A"` | `"\xA9\x0By\xBE\xF7\xC3\xC2\xDE\xD8"` | `[169,11,121,190,247,195,194,222,216]` | LENGTH_LIMIT |
| T3 | `"positive\x0A"` | `"\xFF\xBE\xF7\x89\x15:\xBE\xDE\xD8"` | `[255,190,247,137,21,58,190,222,216]` | LENGTH_LIMIT |
| T4 | `"-\x0A"` | `"\xFFl\xF4\x89\x15:\xBE\xF7\x89"` | `[255,108,244,137,21,58,190,247,137]` | LENGTH_LIMIT |
| R-T1 | `"+\x0A"` | `"+9\x1B\xED\xC5qO\xCC\xB0"` | `[43,57,27,237,197,113,79,204,176]` | LENGTH_LIMIT |
| R-T2 | `"-\x0A"` | `"+\x5C@-\x02\xBEY\xF7\xC3"` | `[43,92,64,45,2,190,89,247,195]` | LENGTH_LIMIT |

## The final panel: update 400, strict 0/6, semantic 0/6

| ID | Exact teaching target, bytes | Actual bytes, ASCII escapes | Actual token IDs | Stop |
|---|---|---|---|---|
| T1 | `"+\x0A"` | `"\xCC\x9B\xFFXZ\x8A\xD3\xB4\x81"` | `[204,155,255,88,90,138,211,180,129]` | LENGTH_LIMIT |
| T2 | `"negative\x0A"` | `"n:\xFF\xBE\xC0\x10\xA4\xAD\xBC"` | `[110,58,255,190,192,16,164,173,188]` | LENGTH_LIMIT |
| T3 | `"positive\x0A"` | `"\xCE\xE2\xC0 \x13\x06\xF3\x89r"` | `[206,226,192,32,19,6,243,137,114]` | LENGTH_LIMIT |
| T4 | `"-\x0A"` | `"n: $\xD3\x15\xBE5r"` | `[110,58,32,36,211,21,190,53,114]` | LENGTH_LIMIT |
| R-T1 | `"+\x0A"` | `"+g=\xD9-(\xC4\x0B\xFB"` | `[43,103,61,217,45,40,196,11,251]` | LENGTH_LIMIT |
| R-T2 | `"-\x0A"` | `"+\x18\xB7:\xD7\xD9<O="` | `[43,24,183,58,215,217,60,79,61]` | LENGTH_LIMIT |

In the initial and in the final answers R-T1 begins with byte43 (`+`) but then continues with outside bytes and does not output LF. This narrow previous one-character criterion is not counted as a full right answer; a cut-off by gold was not applied.

## What really changed in the training

The native Trainer returned 400 successful calls; each of them corresponds to an observed AdamW step delta+1, continuously 0→400. An offline reading of the full saved weights found 896 changed numbers in 4 LoRA arrays; max|delta|=0.245890655. The frozen base: 0 changed arrays. This proves a real update of the state but not a mastered full answer.

| Named array | Changed numbers | max abs delta | L2 delta |
|---|---:|---:|---:|
| `lora.block_0000.q_proj.lora_a` | 256/256 | 0.245890655 | 1.2502665 |
| `lora.block_0000.q_proj.lora_b` | 256/256 | 0.188669693 | 0.977406943 |
| `lora.block_0000.v_proj.lora_a` | 256/256 | 0.24528715 | 1.25386784 |
| `lora.block_0000.v_proj.lora_b` | 128/128 | 0.14312315 | 0.597990998 |

The fresh SFT optimizer really had step 0 and 0 materialised moment entries. The final typed optimizer: step 400, 4 records. The nonzero first/second moments are read from the binary payload; the full arrays remain in optimizer.bin.

| Optimizer key | First moment nonzero / count | Second moment nonzero / count |
|---|---:|---:|
| `lora.block_0000.q_proj.lora_a` | 256/256 | 256/256 |
| `lora.block_0000.q_proj.lora_b` | 256/256 | 256/256 |
| `lora.block_0000.v_proj.lora_a` | 256/256 | 256/256 |
| `lora.block_0000.v_proj.lora_b` | 128/128 | 128/128 |

The actual readback settings: LRmin=max.001, warmup0, clip1, weightDecay0, AdamW β1=.9/β2=.95/ε=1e−8; only four q/v LoRA arrays are permitted. The original topology/LoRA RNG identities and two stream entries are kept; the RNG provenance step 400→800 is recorded separately from the new optimizer epoch 0→400.

## The loss on one and the same example

Below first/last refer to one row and one target. The loss of the native SFT is computed over the whole sequence, including the prompt, BEFORE the corresponding update; this is neither the NLL of the answer on the final S400 nor the accuracy of the full answer. The common first and last updates belong to different rows; they must not be presented as a homogeneous comparison. The loss of all four new TRAIN rows decreased, and that of both donor rows grew. There is a measured shift in the training goal, but it did not turn into a right full free answer with LF.

| ID | Presentations | First update / loss | Last update / loss |
|---|---:|---:|---:|
| T1 | 67 | 1 / 4.975466 | 397 / 2.343217 |
| T2 | 67 | 2 / 5.4902077 | 398 / 2.8058827 |
| T3 | 67 | 3 / 5.7669573 | 399 / 3.0759358 |
| T4 | 67 | 4 / 4.941308 | 400 / 2.4875133 |
| R-T1 | 66 | 5 / 1.5358833 | 395 / 1.68935 |
| R-T2 | 66 | 6 / 1.5967542 | 396 / 1.8290699 |

## The real cost and the limits

- Directly observed were 400 started/completed native SFT calls and 400 checked optimizer step deltas. The internal 400 Forward+400 Backward are derived from the native Trainer source; these are not internal hooks.
- The copy of the generator directly observed 1134 started/completed ForwardWithCache and 1134 sampler calls. Generations 126:6 initial+20×6 qualification; all have 9 tokens.
- The total account: 1534/2400 Forward, 400/464 Backward, 400/408 updates. DPO optimizer/backward, factor generation, scoring and additional postprocess model calls: 0. The unused budget is not spent.
- Runtime host status wall=11.4210945s; external process wall=11.9314531s; PID=5508, build=build-003, timeout=false. These are different time boundaries.
- The total process wall of the three builds=213.4052706s/600s. The Build003 native log elapsed 31.97s and process wall 33.3404309s also have different boundaries.

The full states are saved before the reader every 20 updates: `states/warm-020`…`states/warm-400`; there is `states/S0-fresh-sft`. There are no qualified S1 and A/B states. The formulas of the DPO and the full transactional/cache parity with the native DpoTrainer were not checked by this run; full-step parity is NOT_MEASURED.

## The kept evidence and the remainder

The original runtime report is saved as [report.runtime-original.md](report.runtime-original.md). The machine offline readback and all 20 qualifications: [report-analysis.json](report-analysis.json). The primary [status.json](status.json), [events.ndjson](events.ndjson), [effective-SFT-settings.json](effective-SFT-settings.json), the panels and the binary states are not changed. The executed source snapshot and the build binding are in `../../preparation/build-003/`, the process receipts in `../../launch/attempt-0001/`.

The remainder: this bounded recipe did not prepare a qualified full answer, therefore the factor training goal of P05 remains OPEN. The cause of the gap between the decrease of the SFT loss and a free full answer is not localised by this experiment. To repeat these 400 paid updates, to change the dose or to make a new model probe for the presentation of the result is not required and was not done here.
