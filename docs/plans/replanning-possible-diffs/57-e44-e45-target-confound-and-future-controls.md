# E44/E45: the new materials specify the already found mixing of factors

16 October 2026. `READ_ONLY_RESEARCH`. This is a continuation of [37, section 4](37-new-helper-findings-data-history-and-language.md), and not a declaration of the former finding as new. Read are the C#, the May JSON, the new N33 protocol, the JavaScript and its saved result. The script was not executed, the code and the data were not changed.

## The main thing

The negative results of E44/E45 are real archive records. But they do not allow claiming that the drop was caused **only by the weight ×10** or **only by the curriculum order**. In the compared branches the target transitions themselves, the number of updates and the order changed. The new materials of the helpers rightly single out this difference. For a future experiment one must keep the original pair `(вход, правильный следующий элемент)` ("input, the right next element") whole when shuffling.

This belongs to the historical ProbeNeuralNetwork, and not to an established error of the RP01 exact DPO. An erroneous interpretation of the historical FAIL could have influenced architecture decisions; the presence of such an influence on a concrete commit still has to be traced.

## The checked chain

| Source | What the code does | What must not be concluded |
|---|---|---|
| [E44V2:40](C:/Projects/llm_mvp_core/35.ExperimentsV2/Experiments/E44DatasetWeighterV2.cs:40) → [StratifiedSplit:23](C:/Projects/llm_mvp_core/35.ExperimentsV2/Infrastructure/StratifiedSplit.cs:23) | Splits and shuffles separate predicate IDs, then separately shuffles the merged train/val lists | The obtained neighbouring pair did not necessarily exist in the original file |
| [E44 baseline:48](C:/Projects/llm_mvp_core/35.ExperimentsV2/Experiments/E44DatasetWeighterV2.cs:48) | Shuffles the general+security tokens again and trains neighbouring transitions | This is not just a random order of the same ready pairs |
| [E44 enhanced:63](C:/Projects/llm_mvp_core/35.ExperimentsV2/Experiments/E44DatasetWeighterV2.cs:63) | Separately passes the neighbouring general, then security; trains each security transition ten times in a row | This is not one derivative multiplied by 10: after each TrainStep the weights are already different |
| [E45:27](C:/Projects/llm_mvp_core/35.ExperimentsV2/Experiments/E45CurriculumOrganizerV2.cs:27) | Assigns easy/hard by the position of the files; the baseline shuffles the tokens, enhanced keeps the neighbourhood inside two groups | The effect of difficulty and of the order of presenting identical examples is not isolated |

In E44 the validation is also already shuffled by separate predicates. In E45 `hardVal` is taken as the tail of the original stream and does not pass StratifiedSplit. This concrete E44 defect cannot automatically be attributed to E45. Merging several files into one stream remains a separate question of boundaries.

The metric of E44 is named `weighted_f1`, but the formula [54/72](C:/Projects/llm_mvp_core/35.ExperimentsV2/Experiments/E44DatasetWeighterV2.cs:54) is `0.7 × security accuracy + 0.3 × general accuracy`, not the F1 from precision/recall. The saved [E44 JSON](C:/Projects/llm_mvp_core/35.ExperimentsV2/results/E44V2-DATASET-WEIGHTER/results/run-2026-05-01-001.json): 0.1663→0.0039, general predicates6, security875, general accuracy0% in both arms, security23.8%→0.6%. By one such result one cannot even localize "the forgetting of the general domain": the general score is already zero. The drop in the measured security part is really recorded, its cause is not singled out.

[E45 JSON](C:/Projects/llm_mvp_core/35.ExperimentsV2/results/E45V2-CURRICULUM-ORGANIZER/results/run-2026-05-01-001.json): 0.3623→0.3478, `passed=false`; hardVal70 means 69 transitions by [Evaluate](C:/Projects/llm_mvp_core/35.ExperimentsV2/Core/ProbeNeuralNetwork.cs:112), not 70 independent tasks. The negative difference is kept in the history, and not replaced by a new convenient explanation.

## Where a too strong conclusion became a rule

In [experiment-design-SKILL.md:73](C:/Projects/llm_mvp_core/docs/skills/experiment-design-SKILL.md:73) D-09 justifies the dynamic max_weight by the phrase that the constant ×10 caused catastrophic forgetting in E44v2. From the read experiment **an isolated causality of ×10 does not follow**. This is a limitation of the justification, not a permission to cancel the policy and not a proof of the usefulness of ×10.

D-08 in the same skill requires StratifiedSplit. The stratification method itself may be useful, but the unit must be whole independent examples/families, when the target is already determined. Its application to separate tokens **before creating the next target** changes the task. The skill was not edited: here the ground for a later subject revision is kept.

## What the new proxy shows and what it does not show

Read are `33-N33-PAIR-TARGET-SYNTHETIC-PROXY.mjs` and the JSON. In them Xorshift/Fisher–Yates, a bigram-count lookup and artificial sequences 1..6; this is not .NET Random and not the neural Probe. The result file reports 26 right train transitions, 29 legacy-baseline and 28 unweighted-enhanced; toy answers 10/10, 0/10, 3/10. They were not recomputed here.

The toy validation repeats the types of transitions already represented in train, and its two groups have separate sets of token IDs. Therefore 10/10 valid×1 and valid×10 do not prove a transfer to new rules and do not check competing security/general labels. This is a useful illustration of a change of the target set, not a causal assessment of the modern model and not a justification of the constant ×10.

## Corrections to the future small experiment

The new `33-MICRO-E44-E45-FACTORIAL-QUALITY-PILOT-2026-10-16.md` rightly requires ready pairs and an identical heldout. It should be read with several limitations:

1. For the curriculum compare one and the same multiset of pairs with identical multiplicities. Only the order changes. If easy/hard are not defined independently of the position of the file, call this simply the order of two groups.
2. For weighting at an identical number of steps the comparison of sampling×10 with uniform checks **the distribution of the budget**, and not literally the historical tenfold increase of the number of consecutive updates. Restoring the old result and a new honest assessment of the method are different tasks.
3. First make an immutable inventory of pairs/labels/families, then separately choose the matched effect. Rebuilding the split, removing cross-file transitions, changing the learner backward and the sampling at the same time will not allow establishing the cause.
4. The Probe has its own order of updating W2/W1 before computing the derivative of the previous layer, see [54](54-e48-early-learning-and-probe-gradient-boundary.md). For restoring the archive effect this is part of the original mechanism; check the mathematical correction separately, without mixing it into the effect of the curriculum.
5. Account for general/security separately, errors and refusals, the time and the number of real updates. The correctness of a transition from the source code is not identical to a full meaning ability of C#/SQL/translation.

The helper's proposal to assign the expensive Astra as the executor does not correspond to the current user restriction. Here a future order to a cheaper executor is described; neither it nor the experiments are launched now. So far established are the difference of the algorithms and the insufficiency of the former causal interpretation, and not the usefulness of a new architecture.
