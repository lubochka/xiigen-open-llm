# The prediction of the hundredth experiment before the first build

The experiment: "Exactly K candidates with equal weights" (the passport of the hundredth experiment `P100-PRIMARY-01`, the hundredth row of the queue in the single index `cards/00-execution-index.md`).
The host: `C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P10001`, the attempt `results/attempt-0001`.
Written: before the first build of the host, before the first reading of the bytes of the trained state (`S0.weights.bin`, `S0.optimizer.bin`, `S0.rng.json`) and before the first call of the model.

What I read before the prediction and what I deliberately did not read:
- I read the live product code of the selection of candidates, of the generator, of the training step, of the updater of the weights, of the adapters, of the word-piece vocabulary and of the tensor base (the references to lines are below);
- I read the description of the common trained start: the structure of the model (`generation.json`), the training material (`data.source.jsonl`, `data.material.json`), the manifest of the start (`bundle.json`);
- I did NOT read the bytes of the weights, of the moments of the updater and of the state of randomness. Their first reading will take place already in the run. Therefore no number below was peeked from the trained state.

---

## 1. What exactly is measured

The logic being measured is the selection of a set number of candidates before the random choice of the next token: `09.Inference/Sampler.cs`, the private method of the mask by the number of candidates (lines 59–75) and its wrapper (lines 55–56), which is called by the common sampling entry point (lines 41–42).

The heart of the factor is line 72:

```csharp
filtered[i] = logits.Data[i] >= threshold ? logits.Data[i] : float.NegativeInfinity;
```

The threshold is taken as the smallest of the k largest values (lines 65–66). The comparison is non-strict, therefore with equal weights at the boundary more than k candidates survive.

- Arm A (as in the product now): a threshold by the k-th weight, all equal ones at the boundary remain.
- Arm B (the edit being checked): a sorting by descending weight, with equal weights by the ascending number of the token; exactly the first K are taken, then a renormalisation.
- The arm "mending" (it will appear only after I find a flaw in B): exactly K candidates, but with equal weights at the boundary the choice of the participants is made honestly by the seed and not by the number of the token.

The training (real, by the product path): the restoration of the common trained start and four real training steps on a labelled answer: `04.TrainingLoop/Trainer.cs`, lines 67–159 (the forward pass at line 135, the loss at 136, the backward pass at 143, the clipping of the gradient norm at 144, the step of the updater at 146, the growth of the counter at 156). Only the trainable adapters at the projections of the query and of the value are updated (`10.LoRA/LoraApplicator.cs`, lines 79–101), the moments of the updater are transferred from step 400 (`04.TrainingLoop/Optimizers/AdamW.cs`, lines 234–289).

The reading of the answer (without training): the generator's own detailed generation mode `09.Inference/TextGenerator.cs`, lines 129–133 and the common path 155–251, one new token, temperature 0, that is, the choice of the maximum `00.TensorCore/Core/TensorOps.cs`, lines 1076–1085.

---

## 2. Predictions that can be refuted by a number

I number them so as to count the hits and misses honestly afterwards.

**(1) The accessibility of a substitution of the sampler in the real generator.** I predict: it is closed to my host. In `09.Inference/TextGenerator.cs` the constructor with a substitution of the sampler is marked `internal` (lines 58–62), and only the test assembly is declared a friend (line 11: `[assembly: InternalsVisibleTo("LlmFromScratch.Tests")]`). So arm B cannot be led through the real generator without changing the product. The check: a build of the host with an attempt of such a call does not compile; I do not make such an attempt in the main build but record the limitation as a finding. The expected consequence: arm A goes through the real generator, arm B through a literal copy of the sequence of the calls of the generator with an indication of the file and the lines of the source.

**(2) The support with four equal weights, K=2.** The vector `[0,0,0,0]`. I predict: A leaves 4 candidates with probabilities of 0.25 each; B leaves 2 candidates (numbers 0 and 1) with probabilities of 0.5 each. This is the oracle from the passport, and it is also a reference with an answer known in advance for my counter of the support.

**(3) The support with different weights, K=2.** The vector `[4,3,2,1]`. I predict: A and B give one and the same support of 2 candidates (numbers 0 and 1) and probabilities identical byte for byte. This is the "lawful case" that the edit must not break.

**(4) An equality at the very boundary.** The vector `[5,3,3,1]`, K=2. I predict: A leaves 3 candidates (weights 5, 3, 3), B exactly 2 (numbers 0 and 1). The third candidate with the same weight 3 is lost in B only because of the number.

**(5) The connection of the choice with one and the same seed.** With one draw of the random value (`09.Inference/Sampler.cs`, lines 133–143: exactly one call of the generator, stretched to the actual total mass) on the vector `[0,0,0,0]` I predict a rigid connection: the number chosen by B equals the integer part of half of the number chosen by A. In other words, with A = 0 or 1 B will have 0; with A = 2 or 3 B will have 1. This is a checkable structural prediction and not a wish.

**(6) The bias by the number of the token in B.** On the vector of four equal ones I predict: with any permutation of the numbers of the tokens B always leaves the two smallest numbers of the equal ones, that is, the share "each equal candidate is admitted at least once" is 2 of 4 = 0.5 in B and 4 of 4 = 1.0 in A. This is the price of "exactly K".

**(7) Equal weights in real trained weights.** I predict: among the actual real-valued weights of the trained model there will be no equality at the boundary of the two best candidates in any of the four rows of the panel (0 of 4). Consequently on the trained answers arms A and B will give one and the same token, and the effect of equal weights on the subject accuracy will NOT be proved, exactly as the passport warns.

**(8) The degeneracy of the indicator of detecting equalities: I declare it BEFORE the run.** If prediction (7) is right, a detector of equalities that always answers "there are no equal ones" will give 4 of 4 = 100% on the real panel. So the indicator "detection of equalities" is degenerate on the real panel, and it can be trusted only on the artificial references (2), (3), (4). Into the raw data I write the field "the indicator is degenerate" with the value "yes" for the real panel and "no" for the artificial one.

**(9) The degeneracy of the subject accuracy: I declare it BEFORE the run.** The examination consists of two rows with the answers "plus" and "minus". The rule of a constant answer ("always plus") gives 1 of 2 = 0.5. So 0.5 is the threshold of degeneration and not a result. I predict: both before and after the four training steps the examination rows will give one and the same single token, that is, an accuracy of 1 of 2 = at the threshold of degeneration; a generalisation to the unseen numbers 8-3 and 3-8 will not appear over four steps.

**(10) The retention of what was learned.** According to the manifest of the start, only the first training row was acquired. I predict: before the intervention the first training row ("9-4 =") will give "plus" (the retention is confirmed), the second ("4-9 =") will NOT give "minus". After four steps (first, second, first, second) I predict that the second row will become "minus" with a probability below a half: the learning step is small (0.001), and only the adapters of rank 4 are updated.

**(11) The fingerprints: the training changes them, the reading does not.** I predict by two independent signs. The first sign is the bytes of the parameters: after four steps the fingerprint of the trainable parameters changes, the fingerprint of the other parameters remains the same; after twelve operations of reading both fingerprints do not change at all. The second sign is the state of the updater and the counters: the step of the updater 400 turns into 404, the moments change; the reading leaves the step, the moments and the state of the randomness of the model unchanged. The numbers: exactly 4 training updates, exactly 0 updates over the whole reading.

**(12) The choice of the maximum with equal ones.** `TensorOps.Argmax` (lines 1076–1085) uses a strict greater-than comparison, therefore with equal maxima it chooses the smallest number. I predict: the greedy reading already has the very same bias by the number for which arm B is blamed; on an equal vector the greedy reading will always give the number 0.

**(13) The calibration of the measurer of the correctness of an answer.** I predict that the check "the answer equals the reference" must be a comparison of the whole single token and not a search for a piece of text: on the references "plus" against "plus" it is right, "minus" against "plus" is wrong, "plus-plus" against "plus" is WRONG, an empty string against "plus" is wrong. If I compared by an occurrence of a substring, the third reference would give a false "right". This is the same trap in which the ninety-ninth experiment got "already" instead of "ready".

**(14) The calibration of the copy against the product.** I predict that my copy of the sequence of the calls of the generator with the copy of arm A will give the same token as the real generator in all four rows of the panel (4 of 4), with the same seed 20261027. If not, the copy must not be trusted, and this will be said directly and not smoothed over.

**(15) The budget.** I predict exactly 20 forward passes of the model: 4 for the reading before the training, 4 training ones, 4 common ones after the training, 8 through the consumer. Accesses to the sampler: 4 greedy plus 12 direct plus 8 through the consumer = 24. The steps of the mending arm run on the already saved weights and cost 0 forward passes; I count them separately.

---

## 3. What this measurement will certainly NOT prove

- It will not prove that "exactly K" is better: in arm B a bias by the number of the token appears, and a decrease of the support by itself is not quality.
- It will not prove an influence of equal weights on the subject accuracy if there are no equalities in the real trained weights (prediction 7).
- It will not prove that four training steps are sufficient for a generalisation: the panel is tiny, and the threshold of degeneration of the accuracy equals 0.5.
- It will not prove anything about the product behaviour of the real generator in arm B while the substitution of the sampler is closed (prediction 1). This is a limitation of the product and not a result of the experiment.
- It will not measure the cost under load: one run, short measurements, the resolution of the time measurer is coarser than the difference.

## 4. How I will analyse a miss

I analyse each refuted prediction down to the mechanism: I name the line of code from which my expectation followed, and the line that actually decided the outcome. A miss on the structural connection (5) means that the draw of the random value is spent differently from what I read in lines 133–143. A miss on the equalities (7) means real equal weights in the trained model, and then the effect of the factor is measured directly on the subject panel. A miss on the calibration (14) means that the copy is wrong, and all the conclusions about arm B are cancelled until it is corrected.
