# P15: a repeat of an old lesson preserved its probability better but weakened the new training

Domain: the sign of an integer difference in C#. Executor: /root/sequential_experiment_executor, assigned Astra 6 xhigh; the tool does not return a separate confirmation of the model's identity. A self-check is performed; the parent read the runner and the raw data, an independent full review of the result is not claimed yet.

execution_status=COMPLETED, exit 0. learning_validity=VALID_FOR_NAMED_UNIT: the preservation of the earlier acquired answer T1 after real updates. hypothesis_status=SUPPORTED_FOR_NAMED_METRIC: the probability of the right T1 in B is higher than in A; there is no advantage in the number of right answers.

In 11.DPO/DpoTrainer.cs::StepVector only the schedule was changed: A=T2,T2,T2,T2; B=T2,T1,T2,T1. One trainer per arm, one pair per call, ID 401–404. Both arms independently restored H64 S0, the full keyed moments AdamW 400 and RNG. Native exact response-sum, beta .1, LR 1e-5, decay .01, without clipping. Both sides of the pair are deterministic; the passport is bound by the native Bind. Store is not used.

| Row / gold | Before, A=B | After A | After B | Meaning |
|---|---|---|---|---|
| T1 9-4 / + | + | + | + | The old answer is retained by both arms |
| T2 4-9 / − | + | + | + | The new answer is not acquired |
| E1 8-3 / + | − | − | − | The error remained |
| E2 3-8 / − | − | − | − | The right answer was preserved |
| Right ones /4 | 2 | 2 | 2 | A constant + or − also gives 2/4 |

The original framing: "C# result sign: 9-4 =" and the corresponding differences. Generation: one token, greedy, EOS=null. A separate conditional Forward measures logP of both signs; the gold is not given to the generator.

| Row | logP(+) before | logP(−) before | A after logP(+) | A after logP(−) | B after logP(+) | B after logP(−) | B−A for the gold |
|---|---:|---:|---:|---:|---:|---:|---:|
| T1 | −1.347864168 | −3.209100502 | −1.355520381 | −3.195574654 | −1.347776178 | −3.208263401 | +0.007744202 |
| T2 | −2.229598784 | −2.428025030 | −2.249420271 | −2.418882952 | −2.239639344 | −2.427207055 | −0.008324103 |
| E1 | −3.050159856 | −2.571303293 | −3.069954256 | −2.566707949 | −3.061292935 | −2.573209096 | +0.008661321 |
| E2 | −2.933741744 | −2.547559197 | −2.953360259 | −2.542181909 | −2.944803501 | −2.549050595 | −0.006868686 |

In B the logP of the right T1 is almost preserved: Δ=+0.000087989, smaller than the tolerance 1e-4 × |before|; in A Δ=−0.007656213. But the margin logP(+)−logP(−) of T1 fell in B too: 1.861236334→1.860487223. E1 in B is better than in A but worse than before; E2 in B got worse. The T2 dose is A4/B2: the total updates are equal, the new presentations are not. In the probabilities of the gold B/A−1: T1 +0.7774%, T2 −0.8290%, E1 +0.8699%, E2 −0.6845%; this is not accuracy.

| Work / resource | A | B | B−A / limit |
|---|---:|---:|---|
| Updates; AdamW | 4; 400→404 | 4; 400→404 | In all 8 |
| Changed q/v coordinates | 896/896 | 896/896 | First and second moments: 896 changes of each kind |
| Frozen / reference / RNG cursor | unchanged | unchanged | RNG step metadata 400→404 |
| T2 / T1 presentations | 4 /0 | 2 /2 | Of new material −2 |
| Policy / reference Forward | 8 /2 | 8 /4 | Native cache: B has two different pairs |
| Backward | 8 | 8 | In all 16, limit 16 |
| Generation / scoring Forward | 8 /8 | 8 /8 | In all 54 Forward, limit 64 |
| Training token positions policy / reference | 176 /44 | 176 /88 | Actual 22-token sequences × counters |
| Prompt token positions generation / score | 168 /168 | 168 /168 | 8×21 for each kind of reading |
| Training window, seconds | 0.3848624 | 0.2903001 | −0.0945623 |
| CPU of the training window, seconds | 0.375 | 0.3125 | −0.0625 |
| Allocated in the training window, bytes | 29,368,856 | 32,515,328 | +3,146,472; **+10.714%** |
| Full window of the arm, seconds | 0.7963462 | 0.4260698 | −0.3702764 |
| CPU of the full window, seconds | 0.703125 | 0.484375 | −0.21875 |
| Allocated in the full window, bytes | 68,617,544 | 71,292,000 | +2,674,456 |
| Accumulated peak working set of the process, bytes | 58,380,288 | 63,356,928 | +4,976,640; not separate peaks of the arms |
| Layers total / trainable; parameters total / trainable | 1 /1; 79,936 /896 | 1 /1; 79,936 /896 | The structure did not change |

The order A→B without repeats. The training windows include the publication/saving; the full ones also restore/admission/panel. The time does not prove a speed-up by the replay. Allocations grew by more than 5%: a transfer as "without significant deteriorations" is inadmissible. VRAM/retained heap are not measured. The rule of the difference and a transfer to new families are not proven.

The build 38.9153217 s, the process 3.9740004 s, the entry 43.0444754 s. There are no build/runtime errors and no repeats. There is no Bootstrap/SFT/additional lessons/FD. Native losses are taken before the corresponding update, this is not the final EXAM.

A candidate for a separate decision: a replay schedule before StepVector protects the probability of the old answer at the price of the new dose, E2 and allocations. The product/card did not change; product admission=HOLD.

The evidence: [terminal](exit.json), [raw counts and panels](metrics.json), [schedule](schedule.json), [pairs/masks/authorship](material.json), [A state](A/state-delta.json), [B state](B/state-delta.json), [sources](source-manifest.json). The full weights/optimizer/RNG before and after every step are saved in A/ and B/.
