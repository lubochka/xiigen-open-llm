# E48: the negative result kept a positive early effect

16 October 2026. `READ_ONLY_RESEARCH`. A continuation of the earlier found E48 in [37, section 3](37-new-helper-findings-data-history-and-language.md); the early positive effect is not declared a new discovery. Additionally checked are the Git origin and the backward of the small learner. Read are the archive JSON, C# and the Git history. New training, experiments, tests and product changes were not executed.

## The result in human language

In E48 a preliminary training on another part of the corpus really was accompanied by a better result at a small number of new examples. The final `passed=false` does not cancel this: it belonged to **the last point**, where the advantage disappeared. Therefore E48 is worth keeping as a positive donor of the hypothesis on accelerating early training, and not throwing it away entirely.

However this is a small network for predicting the next **predicate number**, with an update of all its matrices. It was not the present Student with a frozen base and q/v LoRA. In its own backward one more difference is found: the gradient of the previous layer is computed already through the updated matrix of the next layer. The archive behaviour really could improve with such code; this does not make it a reference of a right gradient for RP01.

## What is recorded in the primary result

Both saved files [30 April](C:/Projects/llm_mvp_core/35.ExperimentsV2/results/E48-DOMAIN-BOOTSTRAPPER/results/run-2026-04-30-001.json) and [1 May](C:/Projects/llm_mvp_core/35.ExperimentsV2/results/E48-DOMAIN-BOOTSTRAPPER/results/run-2026-05-01-001.json) are read. The numbers and the configuration in them coincide; these are two archive files, and not two independent data sets or seeds.

| New predicates, N | Cold, as rounded in notes | Warm, as rounded in notes |
|---:|---:|---:|
| 22 | 14% | 14% |
| 56 | 14% | 34% |
| 112 | 30% | 34% |
| 224 | 30% | 30% |

The exact final metric in the JSON: `0.3036 → 0.3036`; `passed=false`. `scaling_signal=1.375` means a relative gain of 137.5% at the chosen early point by the formula of the source. The text string `effGain=+1381%` does not correspond to it; it must not be copied as a reliable percentage. The rounded 14%/34% do not allow restoring all the original predictions.

Composition: `warmPreds=600`, `newPreds=281`, `newVal=57`. Checked are 56 neighbouring transitions in the validation sequence, and not 57 independent tasks with human answers. The individual forecasts and their subject correctness are not represented by these two JSON.

## What exactly was trained

[E48DomainBootstrapper.cs:20](C:/Projects/llm_mvp_core/35.ExperimentsV2/Experiments/E48DomainBootstrapper.cs:20): the first 60% of the files are assigned as the warm corpus, the remaining ones — as the new one. `ExtractPreds` collects the results of `LogicExtractor` into one list. The choice of a really nearest domain, despite the comment of the class, is not computed here. Then 80% of the sequence of the new corpus serve for training, the remaining tail — for checking.

[ProbeNeuralNetwork.cs:25](C:/Projects/llm_mvp_core/35.ExperimentsV2/Core/ProbeNeuralNetwork.cs:25) creates an embedding and two fully connected layers with ReLU. E48 passes vocabulary=22, hidden=32. `TrainStep(currentToken,nextToken)` updates the embedding, both matrices and both biases; this is a real change of parameters, not only a dictionary or a counter. [Evaluate:112](C:/Projects/llm_mvp_core/35.ExperimentsV2/Core/ProbeNeuralNetwork.cs:112) checks one next predicate, having only the current one. A free generation of explanations and DPO preferences are absent here.

Each point of the curve trains a new instance with seed 42. In the warm arm it first passes the whole warm corpus, then the same new part as cold. This is an advantage by the volume of **new** data, but not a comparison at an identical full amount of computation. The files may contain related examples; the split by position itself does not prove the separateness of the meaning families.

`ExtractPreds` merges the files without boundaries, and TrainStep/Evaluate use the neighbouring elements of the final list. Therefore transitions between the end of one file and the start of another are possible. This is the related [E09 question on boundaries](49-multiple-contrasts-and-e09-file-boundaries.md), but here the recipient is a neural probe. The influence of the artificial transitions on the published numbers is not measured.

## Why the old backward must not be copied without a check

[ProbeNeuralNetwork.cs:79](C:/Projects/llm_mvp_core/35.ExperimentsV2/Core/ProbeNeuralNetwork.cs:79) first changes `_w2[i,j]`, and in the next line uses this new value for `dH`. Similarly [94–102](C:/Projects/llm_mvp_core/35.ExperimentsV2/Core/ProbeNeuralNetwork.cs:94): `_w1` is changed, then `dEmb` is computed through it.

An ordinary gradient of one forward requires the matrix of the same forward. Here for the first of these transitions one gets:

`dH = W2_oldᵀ·δ − learningRate·h·Σ(δ²)`.

The additional term follows from the order of operations; this is an analytic conclusion, not an executed numeric experiment. Because of it the update does not coincide with an ordinary simultaneous SGD by the gradient of the original loss. **One cannot conclude that the archive gain is false**, or that the same error is present in the current Tensor autograd. This small probe has its own code; the present DPO/LoRA/attention chains researched earlier are described in [41](41-current-dpo-gradient-chain-source-review.md) and [47](47-current-attention-backprop-and-position-contract.md).

A direct search of `new ProbeNeuralNetwork` found E11, E28V2, E29V2, E31V2, E44V2, E45V2 and E48 in `35.ExperimentsV2`. Therefore this caveat concerns the interpretation of historical donor experiments. A direct caller from RP01 is not found by this search; the absence of all possible external callers is not claimed.

## The binding to history and to cost

`git log` links E48 with `76f8737577` of 1 May 2026, ProbeNeuralNetwork — with `4dee09a4a5` of 30 April. The bodies of both files at `76f8737577` coincide with the present ones after removing the late licence header and the CRLF differences. This is a check of the text line of origin, not an attestation of the really executed binary.

In E48 there is a separate `warmSrcNet` trained before the measured intervals ([43–45](C:/Projects/llm_mvp_core/35.ExperimentsV2/Experiments/E48DomainBootstrapper.cs:43)). Its weights are not copied further and it is not assessed. At each warm point the training of the original corpus is executed anew. Therefore the values `baseline_time_ms=62.2`, `enhanced_time_ms=101.1` from the May JSON are not the full cost of the program; the preliminary unused work is outside the timers. This is not the time of RP01 and not a ground to promise an acceleration on the modern Student.

## A small future comparison

A proposal, **not a launch**:

1. Keep E48 as a separate historical line. For restoring its mechanism take a fixed source-family split and file boundaries, the same validation transitions, seed and budget. Do not change the transitions, the warm corpus and the backward at the same time.
2. A separate small check of the probe: an identical forward and weights, a numeric gradient against the current sequential update and a variant which first computes all the gradients. It establishes a math contract, and not an ability to translate or to write code.
3. For the hypothesis of early training compare cold/warm curves by **new examples** and by **the full cost**, including the preparation. Record the early gain and the final equality separately.
4. A transfer to RP01 is a separate experiment with the real Student, its allowed parameters and an identical independent domain exam. The old 34% do not become its expected result. First one must determine which state must acquire the basic ability: the whole base, separate allowed layers or another trained mechanism.

None of these items was executed. E48 helps not to lose a real early training inside the old `FAIL`, but is not yet that very established transfer "a failed matrix → a successful kNN function" which has to be found.
