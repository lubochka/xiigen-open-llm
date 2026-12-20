# The experiment about a cached reading of a trained state (passport P09-PRIMARY-01, subcase P09.1): two paths of reading gave a bitwise identical answer, and the path of the cache cost 91 712 bytes more

The domain (the subject topic of the training): documentation, an explanation of the behaviour of an expression in C# through the sign of the result of an integer difference.
The executor: Claude Opus 5 (`claude-opus-5`), the default model of the session, without an override.
Checker: the check was not performed.

execution_status: **COMPLETED**. The exit code of the host of the experiment is 0, all the assigned stages are completed.
learning_validity: **VALID_FOR_NAMED_UNIT**. The unit is the q/v adapters of one block of the model H64 (4 trainable arrays). The raw before/after: `before.json` (the row T1 is right before the intervention) and `after.json` (the row T1 is right after), the transition of the state is confirmed by the fingerprints of the trainable numbers `ee306c2ab10eb985…` → `37e94d41663ddd6a…` and by the step counter of the optimizer 400 → 404 in `metrics.json`.
hypothesis_status: **SUPPORTED_FOR_NAMED_METRIC**. The named indicator is the numerical match of the two paths of reading one trained state: the largest absolute difference is 0 with a tolerance of 1e-5, the largest relative one 0 with a tolerance of 1e-4, a match of the main candidate at all 84 corresponding positions, a match of the whole one-character answer on all 4 rows.

The sources: the passport `docs/plans/replanning-possible-diffs/experimets/cards/P09-cached-forward.md` (section P09-PRIMARY-01), the training program H64-RD from `experimets/36-diagnostic-learning-programmes.md`, the contract of execution `experimets/34-P-experiment-execution-contract.md`, the rules of validity `experimets/30-failure-recovery-and-learning-validity.md`. The raw evidence of this attempt: `before.json`, `arms.json`, `arms-logits.json`, `after.json`, `metrics.json`, `status.json`, `gold-oracle.json`, `source-hashes.json`, `one-factor.diff`, `build.log`, `run.log`, the snapshots of the state `S1.weights.bin` / `S1.optimizer.bin` / `S1.rng.json`. The command: `pwsh -NoProfile -File C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P0901/Run-Experiment.ps1`, issued once. The completed updates are recorded separately from any errors of saving; there were no errors of saving. The unperformed arm (the control with zero adapters) is recorded as "not measured" and not as a zero.

## What was changed

One factor: by which of the two open product entries **one and the same** trained state is read on **one and the same** numbers of characters:

- **arm A** is a full forward pass: `03.TransformerModel/LlmModel.cs::Forward(tokenIds, training: false)`, the whole prompt in one call, the store of keys and values does not take part;
- **arm B** is a prefill of an empty store: `03.TransformerModel/LlmModel.cs::ForwardWithCache(tokenIds, cache)`, where `cache` is a just created `09.Inference/KvCache` of zero length; the same prompt, the same one call.

There are **no copies of the product algorithm at all** in this experiment: both arms are real product methods of one and the same file. Only the line of the call in the host of the experiment differs. The exact text of the difference is assembled during the run from the real bytes of both files and lies in `one-factor.diff`; the fingerprints are there too: the file of the model `2306b84a8487bc21…`, the file of the host `f55033d86980494f…`. The algorithms of attention and positions did not change, only measurements are added.

Where the lesson writes the skill and who reads it: the lesson is written by the ordinary trainer `04.TrainingLoop/Trainer.cs::TrainSupervisedNextTokenStep` into the q/v adapters (`lora.block_0000.q_proj.lora_a`, `…q_proj.lora_b`, `…v_proj.lora_a`, `…v_proj.lora_b`) through `AdamW`; it is read by both arms and by the ordinary generator of the answer `09.Inference/TextGenerator.cs::GenerateDetailed`.

## What it was checked on

**The initial state.** The common saved trained start `_shared-learned-starts/h64-rms-row/v1`. All seven inputs plus the inventory are compared by the fingerprints before the first access to the model; the weights `8721dd57b11fa61b…` matched the fingerprint from the passport, the step counter of the optimizer 400 matched. Restored are the weights, the moments of the optimizer and the state of the generator of random numbers. The configuration: vocabulary 256, window 64, width 64, 1 layer, 4 query heads, 2 heads of keys/values, 176 in the fully connected layer; q/v adapters of rank 4, amplification 8, dropout 0. There are 4 trainable arrays, 12 frozen.

**The lessons.** The bytes are taken from the donor `data.source.jsonl` and compared byte for byte with the ready material `data.material.json`: T1 "C# result sign: 9-4 =" → "+", T2 "C# result sign: 4-9 =" → "-". The length of the prompt is 21 characters, the total length of a lesson 22, the only scored position of the answer is the last one, the number of the character of the answer is 43 ("+") and 45 ("-"). There is no invented line feed. The order of the training is T1, T2, T1, T2: exactly four real steps, the learning rate is a constant 0.001, AdamW 0.9/0.95/1e-8, decay 0, the limit of the gradient 1, batch 1, window 64, there is no warm-up, there is no accumulation of the gradient.

**The examination and the panel.** E1 "C# result sign: 8-3 =" → "+", E2 "C# result sign: 3-8 =" → "-". T1 and T2 are considered retention and not a held-out check. The panel of four rows is one and the same before the training, in both arms and in the ordinary output.

**The reference.** It is computed independently from the prompt itself by an ordinary integer difference, written to disk in `gold-oracle.json` **earlier** than its consumer and read by the consumer already from disk; it is not passed into the generation of the answer.

**The settings of the reading.** One new character, temperature 0, the cut-off by the number of candidates is switched off, the cut-off by the total probability is switched off, the checked final marker is absent, the seed of the output is 20261027. Before the training the open point `GenerateWithFirstDecision` is used: this is the same internal path of generation as in `GenerateDetailed`, but it additionally gives out the numbers of the same single prefill pass: in this way the logarithmic probabilities are obtained without a separate forward pass beyond the budget. After the training the ordinary `GenerateDetailed` is performed.

**The planned and the actual budget.**

| Indicator | Plan of the passport | Fact |
|---|---:|---:|
| Forward passes of the model | no more than 20 | 20 |
| of them readings before the training | 4 | 4 |
| of them training ones | 4 | 4 |
| of them arm A (full pass) | 4 | 4 |
| of them arm B (prefill of the cache) | 4 | 4 |
| of them ordinary outputs after the training | 4 | 4 |
| Backward passes | 4 | 4 |
| Updates of the optimizer | 4 | 4 |
| Outputs of the generator (together with those before the training) | 8 | 8 |
| Repeated runs | 0 | 0 |

There are no superfluous operations. The logarithmic probabilities after the training are taken from the already obtained numbers of arm A: no separate passes are spent on them. The build is 98.238 s with a limit of 600 s; the run 5.78 s with a limit of 1200 s; together about 104 s with a common limit of 1800 s.

## What came out

### The training transition took place

| Indicator | Before the training | After the training | Change and meaning |
|---|---:|---:|---|
| Step counter of the optimizer | 400 | 404 | Four real updates, exactly as in the recipe |
| Fingerprint of the trainable numbers | `ee306c2ab10eb985…` | `37e94d41663ddd6a…` | The writing into the trainable arrays really happened |
| Fingerprint of the frozen base | `7a3fef561118070b…` | `7a3fef561118070b…` | The base is not touched by a single byte |
| Losses of the four steps | — | 1.146562 · 1.209005 · 1.142293 · 1.203877 | Each loss is computed before its own update |

All four trainable arrays shifted: the largest change of one number is 0.004357 (`q_proj.lora_a`), 0.003465 (`q_proj.lora_b`), 0.004044 (`v_proj.lora_a`), 0.003673 (`v_proj.lora_b`). The moments of the optimizer shifted too: the largest change of the first estimate is 0.002726 (`v_proj.lora_b`), of the second estimate 0.001150 (`q_proj.lora_b`). The twelve frozen arrays remained the same byte for byte.

### The answers of the panel and the reference

| Row | Prompt | Reference | Answer before the training | Answer after the training | Answer of arm A | Answer of arm B |
|---|---|:--:|:--:|:--:|:--:|:--:|
| T1 (training) | `C# result sign: 9-4 =` | `+` | `+` right | `+` right | `+` | `+` |
| T2 (training) | `C# result sign: 4-9 =` | `-` | `+` wrong | `+` wrong | `+` | `+` |
| E1 (examination) | `C# result sign: 8-3 =` | `+` | `-` wrong | `-` wrong | `-` | `-` |
| E2 (examination) | `C# result sign: 3-8 =` | `-` | `-` right | `-` right | `-` | `-` |

The accuracy is 2 of 4 before and 2 of 4 after. The rows **T2 and E1 are 0 → 0**: they were wrong both before and after, and it is recorded here directly that they are declared neither an acquisition nor a retention. The qualification of the training comparison rests only on the row T1, which was right before the intervention and remained right after it: exactly this row is marked in the inventory of the saved start as the only acquired one.

The logarithmic probabilities of the same one sign (the lead "right minus wrong"):

| Row | Lead before | Lead after | Change |
|---|---:|---:|---:|
| T1 | +1.8612 | +1.8904 | +0.0292: the retention strengthened slightly |
| T2 | −0.1984 | −0.1720 | +0.0264: a shift towards the right one, but the sign did not turn over |
| E1 | −0.4789 | −0.4966 | −0.0177: a deterioration |
| E2 | +0.3861 | +0.4037 | +0.0176: an improvement |

### The main measurement: two paths of reading matched exactly

| Indicator and scope | Arm A (full pass) | Arm B (empty cache) | Change and meaning |
|---|---:|---:|---|
| Largest absolute difference of the numbers, 4 rows × 21 positions × 256 candidates | 0 | 0 | The tolerance of the passport is 1e-5; the actual match is bitwise |
| Largest relative difference | 0 | 0 | The tolerance of the passport is 1e-4 |
| Positions with an identical main candidate | 84 of 84 | 84 of 84 | The match is full and not only at the last position |
| The whole one-character answer matched | 4 of 4 | 4 of 4 | A decoding by the real tokenizer |
| Matched the ordinary output `GenerateDetailed` | 4 of 4 | 4 of 4 | The ordinary generator goes exactly by the path of the cache and gives the same thing |

**The obligatory guard of the cache is performed inside the main panel for each row:** the initial length 0, the final one 21, the final one equals the length of the input, on all four rows. Each row had its own separate cache.

**The repeated numbers of characters are left as a natural edge** and are counted: in each of the four prompts the space (number 32) occurs 4 times and the letter "s" (number 115) 2 times, in all 6 repeated characters of 21. This did not influence the match of the arms.

**The unchangeability of the trained state during the reading is proved by five fingerprints before and after all the readings:** the trainable numbers `37e94d41663ddd6a…` = `37e94d41663ddd6a…`, the frozen base `7a3fef561118070b…` = `7a3fef561118070b…`, the moments of the optimizer `7b35c9cf47f601f7…` = `7b35c9cf47f601f7…`, the state of the generator `46471795e76adde1…` = `46471795e76adde1…`, the q/v adapters themselves `37e94d41663ddd6a…` = `37e94d41663ddd6a…`. Both arms read one and the same state.

### The price of each path, separately

| Indicator | Arm A (full pass) | Arm B (empty cache) | B − A |
|---|---:|---:|---:|
| Calls | 4 | 4 | 0 |
| Time of the whole arm, ms | 100.110 | 35.314 | −64.796 |
| Time by the calls, ms | 6.423 · 65.413 · 6.020 · 7.607 | 6.137 · 7.512 · 14.080 · 7.067 | — |
| Median of the time of a call, ms | 7.015 | 7.289 | +0.274 |
| Processor time, ms | 46.875 | 15.625 | −31.250 |
| Memory allocated, bytes | 7 010 408 | 7 102 120 | **+91 712** |
| Peak of the working set of the process after the arm, bytes | 54 415 360 | 54 452 224 | cannot be attributed to an arm |

The other separate lines of the expenses: the training stretch is 293.608 ms, the processor time 93.75 ms, 10 941 712 bytes allocated; four ordinary outputs after the training 63.264 ms, 7 437 296 bytes allocated; the whole run 2 382.159 ms, the processor time 1 093.75 ms, the peak of the working set of the process 71 245 824 bytes. The layers of the model: 1 transformer layer in all, 4 trainable arrays, 12 frozen. The levels Unit/Flow are not applicable: the experiment works at the level of the model and of its output.

## The gains and the deteriorations

**A gain in the reliability (measured).** The path of the cache begun from zero reproduces the full forward pass not "within the tolerance" but exactly: the difference is exactly 0 on all 21 504 compared numbers (4 rows × 21 positions × 256 candidates). This qualifies the path of serving the trained state: the ordinary output, which always goes through the cache, does not distort what the model gives without the cache. The useful axis is the reliability of the reading of a trained state in this domain and on this panel.

**A gain in the retention (measured, small).** The lead of the right answer on the only acquired row T1 grew from 1.8612 to 1.8904 after four steps; the answer remained right.

**A deterioration by the memory (measured).** The path of the cache allocated 91 712 bytes more over four calls, that is, 22 928 bytes per call (+1.31 % of the allocations of the arm). This is an expected payment for the storage of keys and values: the data alone take 1 layer × 2 heads × 21 positions × 16 numbers × 4 bytes × 2 arrays = 5 376 bytes per call, the rest falls on the copies at the adding and on the detached snapshots. An exact breakdown by the copies was not measured in this experiment.

**There is no deterioration by the accuracy of the answer, but there is no improvement either.** The accuracy remained 2 of 4 before and after; the lead on E1 got worse by 0.0177. A growth of the accuracy was not required by the passport anyway.

**The difference in time and in processor time must not be attributed to the factor.** The total time of arm A (100.110 ms) is larger than the time of arm B (35.314 ms) almost entirely because of one outlier: the second call of arm A took 65.413 ms against 6.0–7.6 ms of the other three. The medians of the calls are practically equal: 7.015 ms against 7.289 ms. The processor time is taken by a counter with a step of 15.625 ms, that is, 3 ticks against 1 tick: this is the limit of the resolution of the measurer and not a proved difference. There was no separate control of the warm-up and of the order of starting the arms in this experiment, therefore neither "warm-up", nor "noise", nor "the path of the cache is faster" is declared proved here.

**An expectation is not a result.** All the numbers given are taken from the actual outputs of one run.

## The limit of the conclusion and the candidate of a change

**What the measurement proves.** On one trained state H64, on four one-character rows of the profile "the sign of a C# result", a prefill of an empty store of keys and values gives bit for bit the same numbers at each corresponding position, the same main candidate and the same whole one-character answer as a full forward pass; the guard of the length of the cache (0 → the length of the input) holds; the trained state does not change in the process.

**What the measurement did not prove.**

- This is not a law about reading in general: 4 rows of one profile are checked, an input length of 21 characters, one layer, one seed of randomness, one run. The spread was not estimated.
- The match of the numbers and the match of the final character are shown as two separate axes; they matched here, but this is not a general rule.
- The control with zero adapters **was not performed**, and it is marked exactly as a control and not as a training. The reason is exact: the finite budget of the passport "no more than 20 forward passes of the model" is spent by the assigned program completely (4 + 4 + 4 + 4 + 4), and it is forbidden to raise the dose. Instead of it a free check of the identity of the adapters is performed: both arms read one and the same set of numbers of the q/v adapters, the fingerprint matched before and after all the readings. For a real control with zero adapters a separate assigned attempt with its own budget is needed.
- The positional split "a full sequence against pieces" (subcase P09.2) is directly excluded by the passport and was not started.
- The time and the processor time are noisy and do not form a causal conclusion (see above).
- An independent check by another worker **was not performed**: this is recorded honestly and does not require a search for another model.
- A generalisation is not proved: the rows T2 and E1 are wrong both before and after; 0 → 0 is not counted.

**The exact source method and the proposed candidate for a decision of Luba.** The main code does not change automatically. The candidate is to pin the measured identity by a permanent check: for `03.TransformerModel/LlmModel.cs::Forward` (lines 219–242) and `03.TransformerModel/LlmModel.cs::ForwardWithCache` (lines 156–217) add a product check that, on one and the same state and the same numbers of characters, compares the numbers of all positions of both paths and demands an exact match of the main candidate, and also checks the length of the cache 0 → the length of the input. Now `ForwardWithCache` already contains an internal guard of the final length (lines 196–197), but there is no comparison with the path without a cache in the product, and the present match rests only on the fact that nobody broke it. The second, narrower candidate is to fix the observed payment of the path of the cache (22 928 bytes per call with an input length of 21) as the expected quantity, so that its growth is noticeable. Both candidates are a proposal and not a performed edit; no new runs were made for the sake of the report.
