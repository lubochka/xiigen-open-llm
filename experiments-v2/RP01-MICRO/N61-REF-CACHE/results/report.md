# N61 / LC-REF-CACHE: a reuse of the scores of the frozen reference

The domain: C# and the documentation of code, the direction does not depend on RU (the pairs are "code → an explanation of the behaviour").
The executor: Claude Opus 5 (the default model of the session, without an override). The checker: the check was not performed.

execution_status: COMPLETED for both measured arms, PARTIAL for the common preparation. The preparation performed all 1000 steps of the training and wrote the weights, after which it failed at the check of the artefact (my mistake with the overload, see below); the state of the optimizer and the snapshot of the generator of random numbers are not captured. The receipt of the preparation is completed by a separate step from the already saved weights: 8 forward passes, 0 updates. Both arms then went through with the exit code 0.

learning_validity: VALID_FOR_NAMED_UNIT. The trainable unit is a policy on the root `rp01-csharp-small/v1` with q/v adapters (55 tensors: 39 base ones + 16 trainable ones); the reference is an independent frozen copy of the same root. The root is officially untrained (`InitialBaselineNoUpdate`, step 1, there is no parent), therefore the trained start S0 is created by the preparation. The qualification is passed in a strong form: **both** pinned rows were reproduced wrong before the preparation and exactly after it (`acquired_ids` = 2 of 2). The reverse loading of the saved weights into a fresh copy: all 55 tensors matched byte for byte. The starts of the arms are identical: A0 = B0 in the losses, the margins, the number of right tokens and the exact-answer flag.

hypothesis_status: SUPPORTED_FOR_NAMED_METRIC: a reuse of the scores of the reference saves the time of the reference pass and the allocations of memory with a result of the training **unchanged byte for byte**.

The sources: the card `docs/plans/replanning-possible-diffs/experimets/cards/N61-dpo-reference-reuse.md`; the copy of the logic `35.ExperimentsV2/Experiments/Rp01Micro/N61RefCache` (101 source files: 6 of the training loop, 14 of the preference training, 81 of the continuous learning, plus the bridge of the experiment); the binary boundary is 27 ready assemblies from `tools/Rp01SimulationDpo/bin/Release/net9.0`; the data are two pinned rows with the hash `75fa380a51e96083332c9609ae69ce368b04e29011fab4af0c0fc161335202c8`; the raw ones are `common/preparation.json`, `A/arm-result.json`, `B/arm-result.json`, `pair-summary.json`, the snapshots of the states and the logs.

**The deviations from the recipe are recorded honestly.** (1) I did not check the checksums of the copies: under Luba's direct rule, baseline checks are not needed. (2) The first run failed **before** the attempt was issued: the wrapper created the directory of the results in advance by an ordinary command, while the native boundary demands a directory with its own rights of the owner; no claim and no data came about, the attempt is not spent, the wrapper is corrected. (3) The second run went through 1000 steps and wrote the weights, then failed: I had called an overload of the check of the artefact that compares the file only with the base configuration (39 parameters), while the full checkpoint contains 55; corrected to the overload with an explicit scheme of the slots of the adapters. (4) `S0.optimizer.bin` and `S0.rng.json` are not written and cannot be recreated without a repeated training; on Luba's decision the variant of completing the receipt without a repeated training was chosen. (5) The arms **do not restore** the common snapshot of the generator of random numbers: they load the weights S0, and the trainer keeps its own cycle of the state of the generator through native callbacks. This is a deviation from the description of the section of the card of 21.10; under the card itself the state of the optimizer of the training with a teacher is not imported into the preference training anyway.

## What was changed

The only factor is a reuse of the scores of the frozen reference inside one instance of the preference trainer. Arm A is the original trainer without a cache. Arm B is the same trainer with a cache for two pairs: the key is assembled from an exact digest of the whole pair, the already checked identity of the reference (it is taken from the life cycle of the recipient and not computed anew), the identity and the size of the vocabulary of the tokenizer and the versions of the material, of the layout and of the target function. The scores of the preferred and of the rejected answer are stored separately and written only after both are obtained. The cache is empty before the first update, the price of the first miss and of building the key is part of the measurement, the capacity is 2, a new trainer means an empty cache. The scoring path `EvaluateMany` does not read the cache and does not warm it up. The difference of copies A and B is exactly three places of one file `DpoTrainer.cs` (69 added lines, 6 replaced ones), the other 100 files are identical byte for byte.

## What it was checked on

Two pinned rows about an observable behaviour of C# code, in an unchanged order, with exact material from the native builder of batches. The common paid preparation: exactly 1000 steps of training with a teacher (500 presentations of each row, a learning rate of 0.001, batch 1, length 2048) on a carrier from checked exact material, without padding, without inserted markers. Then for each arm: a fresh process, a loading of the same S0, a reading before the training, **two** calls of the preference training, each sees **both** pairs, a reading after the training. The planned and the actual expense matched: 2 steps of the optimizer and 4 paired updates per arm, 2 assessments `EvaluateMany` each, 8 passes of the panel each. Generation 0, there is no external teacher. The assessment is made on the same training pairs, that is, this is **not** a held-out accuracy.

## What came out

| Indicator | A (without a cache) | B (with a cache) | Difference B−A |
|---|---:|---:|---|
| Reuse: attempts / hits / misses / writes | there is no cache | 4 / 2 / 2 / 2 | the factor worked |
| Calls of the phase of the reference pass (the native counter) | 8 | 6 | −2; four reference passes of the second step are excluded |
| Time of the reference pass, ms | 6 651.5 | 3 051.2 | **−3 600.3 (−54%)** |
| Time of the whole training, ms | 23 096.6 | 19 375.9 | **−3 720.7 (−16%)** |
| Allocations of memory over the training, bytes | 7 331 104 632 | 6 010 567 464 | **−1 320 537 168 (−1.23 GB, −18%)** |
| Time of the policy pass, ms | 6 918.1 | 8 222.7 | +1 304.6: the work is identical, this is the spread of a single measurement |
| Time of the backward pass, ms | 6 339.8 | 6 385.5 | +45.7 (0.7%) |
| Time of the optimizer, ms | 417.8 | 446.5 | +28.7 |
| Peak of the working set of the process, bytes | 1 808 465 920 | 1 807 183 872 | −1 282 048 (noise) |
| Steps of the optimizer | 2 | 2 | 0 |

The result of the training is identical byte for byte: the loss of the first step, 0.00015316108, and of the second, 0.00014381408, are the same in both arms; `EvaluateMany` after the training gives a zero difference in the loss and in the margin; on each row the difference of the negative logarithm of the likelihood and of the margin equals **0.0**, the exact answer is reproduced in both arms, there are 46 and 44 right tokens respectively.

| Row | Right tokens | Exact answer | Margin after the training |
|---|---:|---|---:|
| `simulation-csharp-doc-f06-008` | 46 of 46 in both arms | yes in both | 1.700693 in both |
| `simulation-csharp-doc-f21-001` | 44 of 44 in both arms | yes in both | 1.914538 in both |

The preparation: 1000 updates, the loss 0.0113 → 0.006418; before the preparation both rows are inexact, after it both are exact; the reverse loading of the weights is identical.

## The gains and the deteriorations

The gain on the named axes with a **valid** training comparison: the time of scoring the reference is 54% less, the allocations of memory for the training transition are 1.23 GB (18%) less, the total time of the training transition is 16% less. In the process, the learned state and all the answers match byte for byte: the saving is not bought by a change of the result.

The deteriorations and the limits, side by side: the time of the policy pass in B is 1.3 s longer with identical work: this is the measured spread of a single start on this machine, and it sets the scale of the noise for the time axes; the backward pass and the optimizer differ by 0.7% and less. Therefore I consider the gain in the **allocations of memory** structural (four reference passes are really not performed), and the gain in **time** an observation of one pair of starts that agrees with it and not a proved stable speed-up. The memory of the process did not change. The cache adds two records of the state per trainer, that is, the price in memory is two pairs of numbers.

## The limit of the conclusion and the candidate of a transfer

One A/B, one fresh process per arm, without a warm-up, repetitions and a rearrangement of the order. The measurement proves: with two presentations of one and the same exact pair inside one trainer the second scoring of the frozen reference is not needed, and its exclusion changes neither the losses, nor the gradients, nor the final answers. The measurement does **not** prove: the stability of the gain in time, the benefit on large sets with rare repetitions of pairs, the correctness with a changing reference and the quality on held-out data. Two training lessons are a narrow check and not a general rule.

The candidate of the transfer (the decision is up to Luba, the product code did not change): `11.DPO/DpoTrainer.cs`, the method `StepVectorCore`, the calls of the scoring of the reference: add a limited cache of the scores of the frozen reference keyed by an exact digest of the pair, the checked identity of the reference, the identity of the tokenizer and the versions of the mode; fill it only after both scores are obtained; do not cache the logits of the policy and the graphs; leave the scoring path and the legacy pairs without a reuse. The details are in `candidate.md` next to this report. No new starts were performed for the sake of the report.
