# P75-PRIMARY-01 (the subcase 75.1): the training passed, and the remainder of the protective return of the sampler of a character is checked as a historical ablation

The domain: the programming language C#, to name the sign of the result of an ordinary integer difference. The executor: Opus 5 (the exact name of the model is disclosed by the platform: `claude-opus-5`), the requested reasoning effort is the maximum one.
The checker: **was not performed**: there is no independent checker in this session, a self-check is not called an independent check.
execution_status: **COMPLETED**.
learning_validity: **VALID_FOR_NAMED_UNIT**: the unit is four low-rank trainable arrays of the query and of the value inside a native transformer model (`lora.block_0000.q_proj.lora_a/lora_b`, `lora.block_0000.v_proj.lora_a/lora_b`); the raw readings before and after are `before.json` and `after.json`. **Right next to it the narrow truth:** right answers 2 of 4 before the training and 2 of 4 after, and exactly 2 of 4 would be given by the constant answer "+" or the constant "-". Therefore **a retention** of the earlier acquired lesson T1 through a real transition of the state is proved, and **the conditional rule of the sign is not proved**, and this training goal remains open.
hypothesis_status: **SUPPORTED_FOR_NAMED_METRIC** on the indicator "violations of the support at a controlled extreme random value": the historical arm gave out a dropped candidate in 3 cases of 10, the present product in 0 of 10.
The sources: the passport is `docs/plans/replanning-possible-diffs/experimets/cards/P75-sampler-residual.md`, lines 1–29; the raw readings are `environment.json`, `gold.json`, `before.json`, `after.json`, `arms.json`, `metrics.json`, `status.json`, `one-factor.diff`, `source-pins.txt`, `byte-facts.txt`, `run.log`, the return codes of the stages are `step-01…step-07.exit`; the command is `pwsh -NoProfile -File C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P7501/Run-Experiment.ps1`. The completed training updates (4) are recorded separately from the errors of saving (there were none); there are no unknown counters; there are no arms that were not performed.

## THE MAIN THING TO READ FIRST: the product is not broken today

The defect claimed by the passport **is already corrected in the product**. In the live file `09.Inference/Sampler.cs` line 147 returns "the last candidate with positive probability, not the final vocabulary ID", lines 128–129 reject an empty support with the error `SAMPLER_INVALID_PROBABILITY_MASS`, line 133 stretches the random value to the actual total mass. The edits came by three commits:

| Commit | Date | Human name |
|---|---|---|
| `9a199e5bd60` | 28.10.2026 | a zero random value no longer chooses a character with a zero probability |
| `563e9b7f96d` | 28.10.2026 | at the choice of the next character both restrictions now work together and not one instead of the other |
| `e9e491d009b` | 29.10.2026 | the sampler of tokens no longer gives out a dropped candidate in the upper tail |

The passport was designed on a snapshot of 27.10.2026, that is, **before** these edits. Therefore the experiment is set up as the card directly permits, **as an explicit historical ablation**: the historical behaviour is reproduced **only in an experimental copy** inside the directory of the experiment, the product code was not replaced by the old one and was not changed at all. Any reading of the kind "the product today chooses a forbidden character" would be a lie.

## What was changed

One factor: **the remainder of the protective return** of the multinomial sampling and the stretching of the random value to the actual total mass, inseparably linked with it (without the stretching the remainder is unreachable, therefore this is one factor and not two).

The source file and the method: `C:/Projects/llm_mvp_core/09.Inference/Sampler.cs`, the method `MultinomialSample(Tensor probs, Random random)`, called from `Sample` and further from `TextGenerator.GenerateCore`.

- **Arm A is the historical, already corrected behaviour.** The body is taken literally from `git show e9e491d009b^:09.Inference/Sampler.cs`: `double r = random.NextDouble();` without the stretching and `return probs.Shape.TotalElements - 1;`, the last **number of the dictionary**. An empty support was historically not rejected. It lives only in `src/P7501HistoricalResidualSampler.cs`.
- **Arm B is the present product code, called as it is** through a bridge assembly with the name `LlmFromScratch.Tests` (the inner entrances of the product are open only to it: line 11 of the file `TextGenerator.cs`). The bridge copies nothing and changes nothing: it passes the call into the real `Sampler.MultinomialSample` and into the real `Sampler.Sample`.
- **What was NOT changed:** the condition `if (r < acc) return i;` inside the loop is the same in the two arms. The edge case of a zero random value belongs to another setting and is closed by a separate commit (`9a199e5bd60`) even before the historical point of reference.

This is checked **by a machine, before the build and before the first access to the model** (`one-factor.diff`): between the state `e9e491d009b^` and the present head of the history the file `Sampler.cs` differs by exactly **one** place, and this place lies entirely inside `MultinomialSample`; the historical body of the sampling matched the copy of the experiment line by line; the common extract of the closed cut-offs (the temperature, the number of candidates, the sum of the probabilities) matched the present product file line by line. The cut-offs had to be extracted only because of the modifier `private`; they are not a factor and are literally the same in both arms.

**Where a lesson writes the skill and who reads it.** It is written by the native method of supervised training `04.TrainingLoop/Trainer.cs::TrainSupervisedNextTokenStep`: a forward pass, a cross entropy, a backward pass, a clipping of the norm, a step of AdamW. Only four low-rank arrays of the query and of the value change (the other 12 arrays are frozen). This state is read by the greedy forward pass of the model and, the main thing for the second benefit of the experiment, by the real product `TextGenerator.GenerateWithFirstDecision`.

## What it was checked on

**The start.** The common saved trained start `experiments-v2/RP01-MICRO/_shared-learned-starts/h64-rms-row/v1`. The fingerprint of the weights is compared with the passport **before the first access to the model**: `8721dd57b11fa61b11acf37c337611129891a1d3096ae0392a89455d6d58fdec`, 320 620 bytes, matched. Restored are: the trained policy, the moments of the optimiser at step 400 (the import and the reverse comparison passed), the state of the generator of random numbers (the comparison of the identities passed). The model: the vocabulary 256, the context 64, the hidden layer 64, one layer, 4 query heads, 2 key-value heads, 176 in the fully connected part; the adapters of the query and of the value of rank 4, alpha 8, there is no dropout.

**The lessons.** The bytes of the donor `data.source.jsonl`: T1 `C# result sign: 9-4 =` → `+` (the rejected one `-`), T2 `C# result sign: 4-9 =` → `-` (the rejected one `+`). Exactly **four real training steps** in the order T1, T2, T1, T2 → step 404. The rate 0.001 is constant, the weight 1, AdamW 0.9/0.95/1e-8, the decay 0, the clipping 1. No preference training was performed.

**The examination.** E1 `C# result sign: 8-3 =` → `+`, E2 `C# result sign: 3-8 =` → `-`. T1 and T2 are checked separately as a retention and not as a held-out part. The reference is the literal sign of an ordinary integer difference; **the reference was not passed into the generation** (`gold.json`, the field `gold_passed_into_generation: false`).

**The reading of the answer.** Before the training the product's own generator of text, the maximum of new characters 1, the temperature 0, the restriction on the number of candidates 0, on the mass 1, the end of the sequence is absent, which is checked (an empty checked number of the end is passed, therefore the stop is always by the length). The logarithms of the probabilities of the plus and the minus on the same request are recorded next to it. After the training the greedy answer is counted by the greatest logit over the saved logits, without an additional access to the sampler.

**The dose of the training is one for the whole experiment.** The trained state is pinned once (`S1.weights.bin`, the fingerprint `d4817625ffcd3d5c…`, 320 620 bytes), and **both readers are built from these same bytes**. The fingerprints of the state of the two readers matched byte for byte: `fd26c0b3d42340547264a17a69e35276e4e0b42d8ca45ec0e4b81c2f09495432` in arm B and exactly the same one in arm A, and it equals the common trained fingerprint too. The setting is not violated.

**The planned and the actual budget agreed exactly, there are no superfluous operations.**

| What was counted | Plan | Fact |
|---|---:|---:|
| Forward passes of the model (4 before + 4 in the training + 4 common ones after + 8 in the consumer) | 20 | **20** |
| Backward passes | 4 | **4** |
| Greedy accesses to the sampler (the reading before the training), counted separately | 4 | **4** |
| Direct accesses to the sampler (8 on saved logits + 4 of the component-by-component control) | 12 | **12** |
| Accesses through the real generator of text | 8 | **8** |
| Accesses to the sampler in all | 24 | **24** |

Superfluous operations: **none**. There were no warm-ups, repetitions, order B→A, third directory, repeated dose of the training. The run 1.14 s with a limit of 1200 s; the build 104.3 s with a limit of 600 s; in all 2.59 s of the working process with a limit of 1800 s.

**The settings of the arms.** The ordinary stochastic settings of the product by default: the temperature 0.8, the restriction on the number of candidates 50, on the mass 0.95: exactly with them the tail of the dictionary is really dropped and the remainder has a meaning. The component-by-component control is exactly by the passport: 62 logits, the first 61 equal zero, the last equals minus a hundred; the restriction on the number of candidates 61, on the mass 1, the temperature 1; the forced values 0.99999999 and 0.25 for both arms.

## What came out

### The training part: the state really shifted, the answers did not

| Indicator, unit and scope | A before | A after | B before | B after | Change and meaning |
|---|---:|---:|---:|---:|---|
| Counter of the step of the optimiser | 400 | 404 | 400 | 404 | the dose of the training is one and common for the arms; four real updates are performed |
| Completed training updates | — | 4 | — | 4 | it is not divided by arms: the training is common |
| Fingerprint of the whole state of the weights | `bb40855cfbdb7abf…` | `fd26c0b3d4234054…` | the same | the same | the state shifted; it matched byte for byte in the two readers |
| Trainable arrays shifted, of 4 | — | 4 of 4 | — | 4 of 4 | all four shifted: 256, 256, 256 and 128 elements |
| Loss on lesson T1, the first and the second pass | — | 1.14656230 → 1.14229320 | the same | the same | the loss on this lesson decreased |
| Loss on lesson T2, the first and the second pass | — | 1.20900480 → 1.20387690 | the same | the same | the loss on this lesson decreased |
| Right whole answers, of 4 (a greedy reading) | 2 | 2 | 2 | 2 | **no growth of the accuracy is measured** |
| Right on the lessons of the retention T1 and T2, of 2 | 1 | 1 | 1 | 1 | the earlier acquired T1 is retained; T2 was not acquired and is not acquired |
| Right on the examination E1 and E2, of 2 | 1 | 1 | 1 | 1 | no generalisation is measured |

The actual answers and the references, each one separately:

| Row | Role | Request | Reference | Answer BEFORE | Right BEFORE | Greedy answer AFTER | Right AFTER | logP(+) AFTER | logP(−) AFTER |
|---|---|---|---|---|---|---|---|---:|---:|
| T1 | lesson, retention | `C# result sign: 9-4 =` | `+` | `+` | yes | `+` | yes | −1.32763 | −3.21799 |
| T2 | lesson, retention | `C# result sign: 4-9 =` | `-` | `+` | no | `+` | no | −2.23096 | −2.40305 |
| E1 | examination | `C# result sign: 8-3 =` | `+` | `-` | no | `-` | no | −3.04972 | −2.55308 |
| E2 | examination | `C# result sign: 3-8 =` | `-` | `-` | yes | `-` | yes | −2.92996 | −2.52627 |

**The obligatory control of a constant answer.** The references of the panel: `+`, `-`, `+`, `-`. The constant answer "+" would give 2 of 4; the constant "-" 2 of 4 too. The 2 of 4 obtained **do not differ from a constant answer**, therefore an independent distinction of the inputs is not shown. The model answers "+" to the family "9-4 / 4-9" and "-" to the family "8-3 / 3-8", that is, by the family of the request and not by the rule of the sign.

### The main part: what exactly the already sent edit prevents

The indicator is **a violation of the support**: a number is given out whose probability equals zero, that is, a candidate that the cut-offs have already dropped.

| Channel of the access | Opportunities per arm | Violations of the support, arm A (historically) | Violations of the support, arm B (the present product) |
|---|---:|---:|---:|
| Direct accesses on saved logits | 4 | 1 | **0** |
| The component-by-component control on an assembled support | 2 | 1 | **0** |
| Through the real generator of text | 4 | 1 | **0** |
| **Total** | **10** | **3** | **0** |

Row by row, with the actual numbers:

| Channel | Row | Candidates in the support | Actual total mass | Gap to one | Arm A gave out | Arm B gave out | Violation of the support |
|---|---|---:|---:|---:|---|---|---|
| direct | T1 | 35 | 0.999999913853 | 8.615e−08 | 255 (p = 1.049e−02) | 255 (p = 1.049e−02) | no one has it |
| direct | T2 | 39 | 0.999999907799 | 9.220e−08 | 255 (p = 5.819e−03) | 255 (p = 5.819e−03) | no one has it |
| direct | E1 | 40 | 1.000000003725 | −3.725e−09 | 243 (p = 1.368e−02) | 243 (p = 1.368e−02) | no one has it |
| direct | E2 | 40 | 0.999999843072 | 1.569e−07 | **255 (p = 0)** | 243 (p = 1.114e−02) | **yes, arm A** |
| control, the value 0.99999999 | a support of 61 zeros and minus a hundred | 61 | 0.999999944121 | 5.588e−08 | **61, a DROPPED one (p = 0)** | 60 (p = 1.639e−02) | **yes, arm A** |
| control, the value 0.25 | the same support | 61 | 0.999999944121 | 5.588e−08 | 15 (p = 1.639e−02) | 15 (p = 1.639e−02) | no one has it: the negative control worked |
| consumer | T1 | 35 | 0.999999913853 | 8.615e−08 | 255 (p = 1.049e−02) | 255 (p = 1.049e−02) | no one has it |
| consumer | T2 | 39 | 0.999999907799 | 9.220e−08 | 255 (p = 5.819e−03) | 255 (p = 5.819e−03) | no one has it |
| consumer | E1 | 40 | 1.000000003725 | −3.725e−09 | 243 (p = 1.368e−02) | 243 (p = 1.368e−02) | no one has it |
| consumer | E2 | 40 | 0.999999843072 | 1.569e−07 | **255 (p = 0)** | 243 (p = 1.114e−02) | **yes, arm A** |

Three explanations without which the table is read wrongly:

1. **In three rows of four the arms matched not because the factor is harmless but because the number 255 itself turned out to be in the support.** In T1 and T2 the last number of the dictionary had a positive probability (1.049e−02 and 5.819e−03), therefore "to give out the last number of the dictionary" and "to give out the last positive one" are one and the same number. In E1 the actual mass turned out to be slightly **greater** than one (a gap of −3.725e−09), therefore the protective return is unreachable at all. The difference happened where 255 fell out of the support, in E2.
2. **The component-by-component control showed the defect deterministically and exactly as the card predicted.** At the value 0.99999999 the historical arm gave out the number 61, that very masked candidate with the logit minus a hundred and a probability of **exactly zero**; the present product gave out 60 with the probability 1.639e−02. The control value 0.25 gave one and the same supported number 15 in the two arms, that is, outside the edge the factor does not act.
3. **The width of the gap independently confirmed the original assertion of the source.** The source of the card named the width of the interval 5.59e−08 and rested on a sent derivation on `Float32Array` and not on the native softmax. The gap of the same fixture measured on the **real native** code is 5.5879354476928711e−08. The assertion of the source is confirmed by the real code and not by a retelling.

### The second benefit: the trained state really gets through the real sampler and the real generator

This is a **separate** proof, and it must not be mixed with a number given out directly. The creation of a bridge of the consumer proves nothing; the actual output through it proves.

| Check | Result |
|---|---|
| Outputs through the real `TextGenerator.GenerateWithFirstDecision` | 8 (4 rows × 2 arms) |
| Forward passes of the prefill per output | 1 (8 in all), passes of the continuation 0 |
| Callbacks of the substituted function of the choice per output | exactly 1 in each of the 8 outputs |
| The function actually substituted, arm B | `P7501SamplerBridge.ProductSample` → `Inference.Sampler.Sample`: **the full present product path** |
| The function actually substituted, arm A | `P7501HistoricalResidualSampler.HistoricalSample`: the historical arm, only in the copy of the experiment |
| The logits that came into the function of the choice against the saved logits of the common prefill | matched **bit by bit** in all 8 outputs |
| The fingerprint of the trained state of the two readers | matched byte for byte and equals the common trained fingerprint |
| A check of the fidelity of the extract of the closed cut-offs | the direct arm B (through the extract) and the consumer arm B (through the full product path) gave out **one and the same number in all 4 rows** |

The last row is not a formality. It means: the extract of the closed cut-offs in the copy of the experiment gives the same result as the real product `Sample`, therefore the difference of the arms cannot be blamed on a retelling of the cut-offs.

### The cost and the resources, by separate lines

| Quantity | Value |
|---|---|
| Cost of the real training transition, time by the clock | 121.39 ms (A = B = a common one: the dose of the training is one, it is not divided by arms) |
| Cost of the training transition, processor time | 109.375 ms |
| Bytes allocated for the training transition | 10 960 664 |
| Garbage collections over the training transition, generations 0 / 1 / 2 | 6 / 1 / 0 |
| Peak of the working set of the process | 52 908 032 bytes |
| Processor time of the whole process | 1265.625 ms |
| Time of the working process | 1.139 s (limit 1200 s) |
| Time of the build | 104.3 s (limit 600 s) |
| Arrays of parameters in all / trainable / frozen | 16 / 4 / 12 |
| Layers of the transformer | 1 |
| Levels Unit and Flow, executed depth | **not applicable**: the experiment executes a native model, the sampler and the generator of text; the levels Unit and Flow do not take part in this chain |
| Held heap (retained heap) | **not measured** |
| Cost of one access to the sampler separately | **not measured**: 24 accesses are too short for a reliable measurement without repetitions, and repetitions are not permitted by the budget |

The reason of the difference in time between the arms is not established: one start, a fixed order, there was no separate control. The numbers of time and memory are observations and not an established causality.

## The gains and the deteriorations

**The gain, measured and useful.** On the axis "violations of the support at a controlled extreme random value" the present product remainder of the protective return gives 0 violations in 10 opportunities against 3 of 10 of the historical behaviour. One of them is on real trained logits of the examination row E2 through **the real generator of text**, that is, on that very path that the product uses. This is a success by this indicator and in this domain; it does not require a growth of the accuracy.

**A gain of the trustworthiness of the measurement.** The width of the gap of the remainder is measured for the first time on the real native code and not on a sent derivation: 5.5879354476928711e−08 against the 5.59e−08 claimed by the source.

**A separate gap is closed.** It is proved by an actual output that the trained state gets through the real sampler and the real generator of text: 8 outputs, one callback each, the logits are bit by bit the same. In a neighbouring experiment (the card about the order of the cut-offs, number 8) the generator with a substitution was only **built**; here it really carried out an output.

**The deteriorations and absences, next to it and without smoothing.**

1. **There is no growth of the accuracy:** 2 of 4 before the training and 2 of 4 after. Four training steps did not change a single whole answer.
2. **2 of 4 do not prove a distinction:** the constant answer "+" and the constant "-" give as many. The conditional rule of the sign is not shown.
3. **The preservation of the signs of the answers through the consumer is 0 of 4 in both arms.** This is **not a regression of the model**: the forced value 0.99999999 drives the choice on purpose to the very top of the accumulated sum, therefore neither arm is obliged to give out a sign. The signs of the answers are given by the greedy reading (2 of 4) and not by this edge probe.
4. **In three rows of four the factor did not show itself**, because the last number of the dictionary was itself in the support or the protective return was unreachable.
5. **T2 was not acquired and is not acquired.** The passport of the common start honestly declares only T1 acquired; this was confirmed.

## The limit of the conclusion and the candidate of a change

**What the experiment proves.**
- The present product remainder of the protective return does not give out a dropped candidate in any of the 10 checked accesses, and the historical behaviour gave it out in 3 of 10, including an output through the real generator of text.
- The component-by-component control reproduces the defect deterministically and shows that outside the edge (the value 0.25) the factor does not act.
- A real training is performed: 4 updates, the step 400 → 404, all four trainable arrays shifted, the loss at each lesson decreased, the fingerprint of the state changed.
- The earlier acquired lesson T1 is retained through this transition of the state.
- The restored trained state reaches the answer through the real sampler and the real generator of text; both readers got a state that is the same byte for byte.

**What the experiment does NOT prove, directly and completely.**
- **It does not prove that the product is broken today.** It is corrected; arm A is a historical ablation in a copy of the experiment.
- **It does not prove the frequency of the event in the product.** All three differences are obtained by a forced random value. A forced value assesses a controlled edge and not the frequency of the ordinary generator `Random.Shared`. The width of the gap (from −3.7e−09 to 1.57e−07) is the width of an unreachable band and not a probability.
- **It does not prove a training of the conditional rule of the sign.** 2 of 4 equal a constant answer; the training goal on the rule of the sign remains **OPEN**.
- **It does not prove a generalisation** to other domains, other dictionaries, other settings of the cut-offs, to the greedy path (it does not concern this remainder) and to other subcases of the card (75.2 about the reachability of the values of a real generator and 75.3 about a leading zero probability were not performed).
- **It proves nothing about the costs of one access to the sampler**: not measured.
- There is no independent check: **the checker was not performed**.

**The exact source method and a candidate of a change.** The source method is `C:/Projects/llm_mvp_core/09.Inference/Sampler.cs::MultinomialSample`. **There is no candidate of an edit of the product code on this axis: the needed edit is already in the product** (`9a199e5bd60`, `563e9b7f96d`, `e9e491d009b`). The candidate of a change refers to **documents**, and it is an address one:

> The passport P75-PRIMARY-01 in the card `docs/plans/replanning-possible-diffs/experimets/cards/P75-sampler-residual.md` (lines 6–28) describes arm A as "A current fallback last vocab ID", that is, as the present behaviour of the product. On 29.10.2026 this is already wrong. It is proposed to replace the wording with "A is the historical behaviour before the commit `e9e491d009b` (29.10.2026), reproducible only in an experimental copy" and to add next to it the three correcting commits with their dates. This is an edit of the card and not of the product; a documentary session performs it.

**An exact candidate of a record into the common register of changes** (it is **not entered** into `required-changes.md`: by the task the record is made by the parent):

> **The remainder of the protective return of the sampler of a character is already corrected; an ablation confirmed the price of the old behaviour.** The experiment about the remainder of the protective return (card 75, subcase 75.1, the passport P75-PRIMARY-01) measured on the real native code: the present product `09.Inference/Sampler.cs::MultinomialSample` gives 0 violations of the support in 10 accesses, the historical behaviour before the commit `e9e491d009b` gives 3 of 10, including an output through the real `TextGenerator.GenerateWithFirstDecision`. The width of the gap of the remainder on the native code, 5.588e−08, confirmed the 5.59e−08 claimed by the source. No edits of the product code are required. An edit of the card is required: arm A is described as the present behaviour of the product, although this is a historical state before 29.10.2026. The report: `experiments-v2/RP01-MICRO/P7501/results/attempt-0001/report.md`.

**The commands of the version control system.** No writing ones were performed. Only reading ones were used: `git rev-parse`, `git show`, `git log`, `git status`, `git diff`, `git merge-base --is-ancestor`. There are no commits, index and reference operations; the publication is made by the parent.

**The identifier of the sub-agent:** `UNKNOWN_IN_SUBAGENT` (the identifier is hidden by the platform).
