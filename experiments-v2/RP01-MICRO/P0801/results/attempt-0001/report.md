# The order of cutting off the candidates at the output of an answer: it changes the composition of the candidates but did not change the answer itself

The passport of the experiment about the boundary of an answer and the limits of the generation (card "P08. The end of an answer and the contract of the limits of the generation", the primary passport `P08-PRIMARY-01`), the assigned subcase is a comparison of two orders of cutting off the candidates (`P08.3`), the assigned profile of the check is documentation and the sign of a result in C# (`D01`).

The domain (the topic of the training): documentation; the task of the profile is to output the sign of the result of an ordinary integer difference in C#.
The executor: Claude Opus 5 (the exact name of the model reported by the platform: `claude-opus-5`), the mode is the default model of the session, without a reassignment.
The checker: was not performed. An independent sequential checker was not started: the executor has no right to start nested agents. This is an honest state and not an omitted step of the formalities.

execution_status: COMPLETED.
learning_validity: VALID_FOR_NAMED_UNIT; the unit is one training policy of the common trained start (the set `h64-rms-row/v1`), that is, the q/v adapters of one layer of the model. The raw readings before the training are `before.json`, after the training `after.json`; the saved state after the training is `S1.weights.bin`, `S1.optimizer.bin`, `S1.rng.json`.
hypothesis_status: NOT_SUPPORTED_IN_VALID_COMPARISON on the axis "the character actually output"; at the same time on the axis "the composition of the candidates left" the difference is measured and stable. The hypothesis was: the sequential application "first K, then a renormalisation, then p" will change the character actually output by the trained model in comparison with the present order "K, otherwise p".

The sources: the passport is `docs/plans/replanning-possible-diffs/experimets/cards/P08-answer-boundary.md` (lines 1–27 are the primary passport, lines 208–210 the subcase, lines 236–249 the profile of the check); the training recipe of the four steps is `docs/plans/replanning-possible-diffs/experimets/36-diagnostic-learning-programmes.md`, section "H64-RD"; the contract of execution is `docs/plans/replanning-possible-diffs/experimets/34-P-experiment-execution-contract.md`. The raw evidence is in this same folder: `before.json`, `arms.json`, `after.json`, `metrics.json`, `status.json`, `gold-oracle.json`, `one-factor.diff`, `source-hashes.json`, `build.log`, `run.log`. There is one command: `pwsh -NoProfile -File "C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P0801/Run-Experiment.ps1"`. The completed updates (4) are recorded separately from the errors of saving (there were none); there is nothing unmeasured in the table except what is explicitly marked.

---

## What was changed

When a model chooses the next character not greedily but randomly, the list of candidates is cut by two rules before the choice. The first is "leave the K most probable ones". The second is "leave the most probable ones until their total probability reaches p". Today in the product these two rules are joined by an "otherwise": if the first is set, the second is not applied at all.

The exact place: `C:/Projects/llm_mvp_core/09.Inference/Sampler.cs`, lines 30–36 inside `Sampler.Sample`. It currently reads:

```csharp
        Tensor probs;
        if (topK > 0)
            probs = TopKFilter(scaled, topK);
        else if (topP < 1.0f)
            probs = TopPFilter(scaled, topP);
        else
            probs = TensorOps.Softmax(scaled, dim: -1);
```

**Arm A** is this very product code called as it is. It did not change: the experiment accesses the real function through a bridge assembly `src/P0801SamplerBridge.cs`, because the overload with an explicit generator of random numbers is declared internal and is visible only to an assembly named `LlmFromScratch.Tests` (this is written in `09.Inference/TextGenerator.cs`, line 11).

**Arm B** is a narrow experimental copy of exactly this function with a single edit: first the cut-off by K, then a renormalisation of the remaining probabilities, then the cut-off by p already on the remainder. The copy lies in `src/B/P0801SequentialTopKTopPSampler.cs`; the exact text of the difference is saved in `one-factor.diff` and assembled during the run from the real bytes of both files and not written by hand. The difference is three lines of the product against eleven lines of the copy, everything else in the block matches word for word.

Where the lesson writes the skill and who reads it. The lesson changes only the q/v adapters of one layer of the model (four trainable arrays of numbers); the frozen base (twelve arrays) is not touched: this is checked by fingerprints before and after. This skill is read by the product generator of text `09.Inference/TextGenerator.cs`: it makes one forward pass on the prompt and gives out the logits of the last position. Exactly these logits are received by both arms: one and the same numbers, without a repeated access to the model.

An important honest reservation about the seam. The passport demands that the generator of text use exactly the chosen sampling function. The seam itself is checked: two instances of the product generator are built, with the function of arm A and with the function of arm B, both are accepted (`P0801SamplerBridge.CreateGeneratorWithSampler`). But a generation through them was not performed, because the finite budget of forward passes of the model (12) is already spent by the common readings before and after the training, and a repeated generation would have cost another eight passes. Instead the choice of the character in each arm is made by a call of the same function on the same logits that the generator had already given out. This is a conscious decision within the budget and not an omission.

## What it was checked on

The start is the common saved trained set `experiments-v2/RP01-MICRO/_shared-learned-starts/h64-rms-row/v1`. Before the first access to the model all seven files of the set were reconciled with the set's own manifest, and the weights with the fingerprint from the passport: they matched. The topology: vocabulary 256, context 64, hidden layer 64, one layer, 4 attention heads, 2 heads of keys and values, a fully connected layer of 176; q/v adapters of rank 4, amplification 8, dropout 0. The weights, the moments of the optimizer with the step counter 400 and the state of the generator of random numbers are restored.

The training rows (the bytes of the prompt and the answer together, without a line feed), compared with the donor bytes of the set: the first is `C# result sign: 9-4 =` → `+`; the second is `C# result sign: 4-9 =` → `-`. The examination rows: `C# result sign: 8-3 =` → `+` and `C# result sign: 3-8 =` → `-`. The training rows after the training are retention and not generalisation.

The independent reference is the literal sign of an ordinary integer difference computed from the prompt itself. It is written to disk in `gold-oracle.json` earlier than its consumer appeared, and the consumer reads it back already from disk. The reference is not passed into the generation in any form.

The training is done exactly once, before the division into arms: four real steps of ordinary training with a teacher in the order T1, T2, T1, T2 through the product entry `04.TrainingLoop/Trainer.cs::TrainSupervisedNextTokenStep`. The learning rate is a constant 0.001, the weight of a row 1, the limit of the length of the gradient 1, the weight decay 0, the AdamW optimizer 0.9/0.95/1e-8, only the q/v adapters are trained. Preference training (DPO) was not performed in this experiment. There was no selection of the seed, of the rate or of additional steps.

The readings are taken by the product generator `GenerateWithFirstDecision`: one new character, temperature 0, without either cut-off, the end marker switched off. One and the same pass gives the greedy answer and the logits; from these logits the logarithmic probabilities of "+" and "−" are computed and both samplings of the arms are made. The settings of the sampling of the arms: temperature 1, K = 2, p = 0.6, the seed of randomness 20261027. With this seed the random number that came out is one and the same for all the samplings: 0.12251277506468482.

The planned and the actual budget matched completely, there are no superfluous operations:

| What we count | Plan of the passport | Fact |
|---|---:|---:|
| Forward passes of the model in all | 12 | 12 |
| of them: readings before the training | 4 | 4 |
| of them: training ones | 4 | 4 |
| of them: readings after the training | 4 | 4 |
| Backward passes | 4 | 4 |
| Applied updates of the optimizer | 4 | 4 |
| Samplings in all | 12 | 12 |
| of them: on the logits of the model (4 rows × 2 arms) | 8 | 8 |
| of them: component-wise on artificial logits | 4 | 4 |
| Greedy outputs before the training | 4 | 4 |
| Repeated runs for an estimate of the spread | 0 | 0 |

The greedy answers after the training (4 of them) are obtained by the same four passes that gave out the logits to the arms; no separate passes are spent on them.

## What came out

First of all: the training really took place. The step counter of the optimizer 400 → 404, four backward passes, four applications of the optimizer, the trainable arrays changed, the frozen base did not change.

| Indicator, unit and scope | A before | A after | B before | B after | Change and meaning |
|---|---:|---:|---:|---:|---|
| Right answers according to the independent reference, of 4 rows of the panel | 2 | 2 | 2 | 2 | The accuracy changed neither from the training nor from the factor. T1 and E2 are right, T2 and E1 are wrong |
| Rows where the composition of the candidates left differs in A and B, of 4 | not applicable | 1 | not applicable | 1 | The only row is T1: A has 2 candidates left, B has 1 left |
| Sum of the candidates left over all 4 rows | not applicable | 8 | not applicable | 7 | B cuts off one superfluous candidate where the main one has already gained more than 0.6 |
| Probability of the main candidate on the row T1 | not applicable | 0.8688 | not applicable | 1.0000 | B gives the whole mass to the main candidate; in A 0.1312 remains for the character "−" |
| Rows where the character actually output differs, of 4 | not applicable | 0 | not applicable | 0 | The number that came out, 0.1225, is less than the probability of the main candidate on all rows, therefore both branches chose one and the same character |
| Component-wise control vectors with a different composition of candidates, of 2 | not applicable | 2 | not applicable | 2 | Both controls diverged as the passport predicted |
| Logarithmic probability of the right sign, row T1 | −1.3479 | −1.3276 | −1.3479 | −1.3276 | The right sign became more probable by 0.0202; the factor does not influence this: the logits are common |
| Logarithmic probability of the right sign, row T2 | −2.4280 | −2.4030 | −2.4280 | −2.4030 | It became better by 0.0250, but the right sign still loses to the wrong one |
| Logarithmic probability of the right sign, row E1 | −3.0502 | −3.0497 | −3.0502 | −3.0497 | Almost without movement: 0.0004 |
| Logarithmic probability of the right sign, row E2 | −2.5476 | −2.5263 | −2.5476 | −2.5263 | It became better by 0.0213 |
| Lead of the right sign over the wrong one, row T1 | 1.8612 | 1.8904 | 1.8612 | 1.8904 | The lead grew by 0.0291 |
| Lead of the right sign over the wrong one, row T2 | −0.1984 | −0.1721 | −0.1984 | −0.1721 | The lag shrank by 0.0264, but the sign of the answer did not turn over |
| Lead of the right sign over the wrong one, row E1 | −0.4789 | −0.4966 | −0.4789 | −0.4966 | A deterioration by 0.0178: the wrong sign became even more confident |
| Lead of the right sign over the wrong one, row E2 | 0.3862 | 0.4037 | 0.3862 | 0.4037 | The lead grew by 0.0176 |
| Losses of the four training steps | — | 1.146562 / 1.209005 / 1.142293 / 1.203877 | — | the same | One common training for both arms; the loss of each call is computed before its own update |
| Step counter of the optimizer | 400 | 404 | 400 | 404 | A real transition of the state and not an overwriting of a file |

The columns "A before" and "B before" are deliberately identical: the division into arms happens AFTER the common training, and before it both branches are one and the same state and one and the same reading. Where an indicator refers only to the output after the training, the columns "before" have "not applicable" and not a zero.

The cost of the real transition of the training: A = 187.43 ms of wall time, 109.38 ms of processor time, 10 941 712 bytes of allocations; B = the same values; B − A = 0. This is neither a coincidence nor a measurement: the training according to the recipe is performed once before the division of the arms, therefore its cost is common to the arms by construction.

As separate lines, as the format demands: the whole run is 2599.78 ms of wall time and 1078.13 ms of processor time; the peak of the working set of the process is 55 287 808 bytes; the build of the host of the experiment is 172.154 s (limit 600 s), the run by the clock of the launcher 8.212 s (limit 1200 s). The allocations of memory outside the training stretch were not measured separately.

The layers of the model: 1 transformer layer in all; 4 trainable arrays of numbers, 12 frozen. The levels Unit/Flow are not applicable: the experiment works at the level of the model itself and of its output, the architectural levels of logical units and flows are not involved in it. The efforts of preparing the start are not part of this experiment: the set `h64-rms-row/v1` was paid for earlier by 400 updates and is only restored here.

The short panel: each actual answer and the reference:

| Row | Prompt | Reference | Greedy before the training | Greedy after the training | Arm A, sampling | Arm B, sampling | Candidates of A | Candidates of B |
|---|---|---|---|---|---|---|---|---|
| T1 | `C# result sign: 9-4 =` | `+` | `+` | `+` | `+` | `+` | `+` 0.8688, `−` 0.1312 | `+` 1.0000 |
| T2 | `C# result sign: 4-9 =` | `-` | `+` | `+` | `+` | `+` | `+` 0.5429, `−` 0.4571 | `+` 0.5429, `−` 0.4571 |
| E1 | `C# result sign: 8-3 =` | `+` | `-` | `-` | `-` | `-` | `−` 0.5398, byte 182: 0.4602 | the same |
| E2 | `C# result sign: 3-8 =` | `-` | `-` | `-` | `-` | `-` | `−` 0.5394, byte 182: 0.4606 | the same |

The component-wise control without a model (artificial logits, K = 2, p = 0.6): on the set [5, 4, 0] arm A left two candidates with the probabilities 0.7311 and 0.2689, arm B one with the probability 1.0; on the set [10, 0, −10] A left two (0.99995 and 0.0000454), B one. This is exactly the behaviour that the passport named in advance. A separate check of the convention: with p = 1 the distributions of both arms matched bit for bit on both control sets, that is, outside the scope of the second rule the arms are identical.

## The gains and the deteriorations

The measured gain on its own axis is the composition of the output. Where the main candidate has already gained more than the set total probability (the row T1 and both component-wise controls), arm B removes a superfluous candidate that in the present product remains in the draw. Practically this means: in arm A on the row T1 the character "−" keeps a 13.12 % probability of being output instead of the right "+", and in arm B there is no such possibility. This is a useful measured improvement on the axis "predictability of the output", and a growth of the accuracy is not required for it.

What did NOT happen. The character actually output did not change on any of the four rows: the random number that came out, 0.1225, turned out to be less than the probability of the main candidate everywhere, therefore both A and B chose one and the same. From one seed of randomness one cannot conclude that the difference shows itself rarely: the spread was not estimated, there were no repeated runs (0 according to the passport).

The deteriorations and regressions that must not be hidden:

1. The lead of the right sign over the wrong one on the examination row E1 got worse by 0.0178: after four training steps the wrong sign became even more confident there. This is a regression of the training stretch and not of the factor.
2. On the rows T2 and E1 the answer was wrong both before and after the training. This is a "0 → 0" transition, and it is NOT declared either an acquisition of a skill or its retention. In `metrics.json` these rows are directly listed in the field `zero_to_zero_rows`.
3. On the examination rows E1 and E2 the second candidate of the model turned out to be not a sign but the byte 182, that is, when choosing at random the model can output something that is not a sign at all. Arm B does not cut it off on these rows, because the main candidate gained only about 0.54, which is less than the threshold 0.6. This is an observation about the quality of the model and not about the factor.
4. The accuracy grew neither from the training nor from the change of the order of the filters: 2 right of 4 before and 2 of 4 after, in both arms.

The factor gives no gain in speed or memory and cannot give one: the sampling works on already prepared logits, and the model is not called for it.

## The limit of the conclusion and the candidate of a change

What the measurement proves. On the trained state after four real steps and with the set settings (temperature 1, K = 2, p = 0.6, seed 20261027) the sequential application of the two cut-off rules gives a DIFFERENT composition of candidates from the present order "otherwise", on one row of four and on both component-wise controls. The convention "with p = 1 the arms are identical" is checked and holds.

What the measurement did not do. It did not check other values of K and p, other temperatures, other seeds, long answers, other profiles of the check and other subcases of this card. It did not estimate the spread: there is one run. It did not measure the decoding time and does not attribute any cost to the factor. It does not prove that the sequential order is better: it is proved only that it is different and that it narrows the output exactly where the main candidate has already gained the set share. Noise and the influence of just-in-time compilation were not analysed, because there is no control for this.

The separation of three different things that are easy to confuse. The check and the saving of the state (the fingerprints of the inputs, the record of `S1.weights.bin` and of the moments) is storage and not training. The change of the trained state is four applications of the optimizer, the counter 400 → 404 and the shifts of the adapters (the largest shift of a number is 0.004357 in the q/v adapter of the first layer). The measured training result is only the change of the logarithmic probabilities on four rows given in the table above; the accuracy did not grow in the process.

The exact source method and the proposed transfer for Luba's decision: `C:/Projects/llm_mvp_core/09.Inference/Sampler.cs::Sample`, lines 30–36. The proposed change is the text `one-factor.diff` in this same folder: to replace the branching "if K is set, p is ignored" with the sequential "K, then a renormalisation, then p". The behaviour with p = 1 does not change at all, and the greedy output at temperature 0 is not touched at all: it is a separate branch of the function. The main code is not changed automatically: Luba makes the decision. No new launches were made for the sake of writing the report.

An open question that should be solved before the transfer: what threshold value is suitable for one-character answers. On the examination rows the main candidate gains about 0.54, that is, with a threshold of 0.6 the second rule does not fire there and the outside byte 182 remains in the draw. This is a separate setup and not a conclusion of this experiment.
