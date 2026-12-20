# E22: a late positive result and a change of the meaning of a training label

16 October 2026. READ_ONLY_RESEARCH. A research of the parent: reading the saved results, the code and the Git history. There are no new launches, tests, training or product changes. This packet continues the search for a historically successful mechanism; it does not close the whole investigation.

**E22 cannot be written off entirely as a failure. A late positive result is found: macro-F1 0.4709 → 0.5646, 360 training and 90 control examples. However between the early and the late experiment the corpus and the building of one of the target labels changed. Therefore the gain cannot automatically be attributed to the transfer of the class into production.** An ordinary product consumer of exactly this trained router is not found in the checked tracked C#.

## What is really kept

Read are the fields of all 20 tracked E22 run JSON from `35.ExperimentsV2/results`, including the nested archive of 7 May. Nineteen have `passed=false`, one — `true`. These are twenty saved records with repeats of data, and not twenty independent experiments. The last positive JSON is additionally read fully.

| Saved result | Baseline → kNN | Composition and the limit of the conclusion |
|---|---|---|
| [1 May, 002](C:/Projects/llm_mvp_core/35.ExperimentsV2/results/E22-DATASET-ROUTER/results/run-2026-05-01-002.json) | 0.4892 → 0.4944 | 325 examples: 260/65; a weak positive shift, status FAIL. |
| [7 May, 001](C:/Projects/llm_mvp_core/35.ExperimentsV2/results/e01-e53-tier4-20260507-190227/E22-DATASET-ROUTER/results/run-2026-05-07-001.json) | 0.4762 → 0.4762 | A small set of 17: 13/4; no advantage. |
| [7 May, 002](C:/Projects/llm_mvp_core/35.ExperimentsV2/results/e01-e53-tier4-20260507-190227/E22-DATASET-ROUTER/results/run-2026-05-07-002.json:5) | **0.4709 → 0.5646** | 450 examples: 360/90; +0.0937 of absolute macro-F1, recorded are +19.89% of relative improvement and PASS. |

The late receipt is added by commit `88a880abf473f74981e32740dbe0ed4b5065b106`. The bodies of the present `E22DatasetRouter` and `PredicateDatasetRouter` differ from this snapshot only by the licence headers. This is a link of the saved source code and the result file, not a proof of the SHA of the really launched binary.

In [the old map of results:54](C:/Projects/llm_mvp_core/docs/EXPERIMENT-RESULTS-MAP.md:54) and [plan v3:49–57](<C:/Users/usr01/Documents/xiigen/llm mvp/orchestrator implementation/PLAN-KNN-MATRIX-INTEGRATION-v3.md:49>) a negative summary of E22 remains. It does not describe the whole available archive. The reverse summary [experiment_knn_state:144–150](<C:/Users/usr01/Documents/xiigen/llm mvp/orchestrator implementation/experiment_knn_state.json:144>) is also inexact: it writes about a comparison with 16.7% precision, whereas the considered receipts explicitly use `top3freq` and macro-F1. One must not choose a convenient summary instead of the result of a concrete launch.

## What this mechanism learned

[E22:27–47](C:/Projects/llm_mvp_core/35.ExperimentsV2/Experiments/E22DatasetRouter.cs:27) extracts predicates from the source files, automatically labels six dataset buckets, takes the first 80% of the rows for Train and the last 20% for checking. In this code itself there is no shuffling, grouping of families or a check of non-overlapping meaning templates. The order and the composition of the old input corpus cannot be restored from one receipt.

[PredicateDatasetRouter:25–48](C:/Projects/llm_mvp_core/22.AgentAlgorithms/Context/PredicateDatasetRouter.cs:25) keeps the training examples and for a request finds the three nearest sets of predicates by Jaccard, voting separately for each dataset bucket. This is a real use of the saved training memory. LoRA weights are not updated here and no new text of the Student is generated.

The baseline [E22:49–76](C:/Projects/llm_mvp_core/35.ExperimentsV2/Experiments/E22DatasetRouter.cs:49) chooses the three most frequent dataset buckets by TRAIN. Both variants are then compared with the same automatic labels. The positive result shows a better reproduction of this labelling by predicates, but not yet an independent human correctness of the choice of the domain.

In the late result the F1 by categories: Generic 1.00; CSharp 0.99; TypeScript 0; BugFix 0.82; Orchestration 0.57; Tests 0. There is no per-bucket baseline, therefore one cannot claim that the whole gain was given exactly by Orchestration. The three zeros also do not prove an identical cause: to distinguish absent positive examples from errors the composition of the corresponding control part is needed.

The time of the receipt: baseline 0.1 ms, enhanced 100.5 ms. The enhanced timer starts in [line 80](C:/Projects/llm_mvp_core/35.ExperimentsV2/Experiments/E22DatasetRouter.cs:80), after extracting the features, building the labels and `router.Train`. This is the cost of the control pass, not of the whole training/preparation/use on the PC.

## At the transfer not only the placement of the class was changed

The commit `10364aef4016ceeb66877f0f62dac8cf6fecd43d` of 6 May switched E22 from the experimental `DatasetRouter` to `AgentAlgorithms.PredicateDatasetRouter`. Its diff is read. The original predecessor: `d7b25cbd5b668c0935b51faeb1c20b90ab0da069`. **A specification of the lineage after packet 66:** this SHA is not an ancestor of the receipt `88a880abf4`; in its ancestry is `cb88fee44619ed00b59ebd6e4830676146e6bf4b`. The blobs of E22 and of the router in all three refs are byte-for-byte equal. The comparison of the algorithms is kept, but the direct historical chain should be denoted through cb88; [details and the mixed SourceLink snapshots of the ZIP](66-e22-corpus-lineage-and-positive-run-boundary.md:26).

In this predecessor `35.ExperimentsV2/Infrastructure/DatasetRouter.cs:65–69` determines part of BugFix through `ActionLabelGenerator.Label`. The latter, `Infrastructure/ActionLabelGenerator.cs:19–36`, analyses the AST: a member access in the body of a method and the absence of null/is-pattern in the `if` condition of this method. In the present [NeedsNullCheck:76–81](C:/Projects/llm_mvp_core/22.AgentAlgorithms/Context/PredicateDatasetRouter.cs:76) a string check remained: there is a dot in the full file and nowhere ` null`/`is null`.

These are different meaning contracts:

- `namespace A.B` gives a dot even without a dereference inside a method. The new feature may trigger; the old AST feature does not follow from this.
- A null guard in one method may suppress the new feature in the whole file, although another method contains an unprotected access. The old algorithm considers methods separately.
- Comments and string literals are visible to the string rule; their position in the AST matters for the former rule.

This is an analysis of the conditions by the source, **not executed examples**. The old AST-heuristic oracle is also not declared ideal: the presence of any `IsPatternExpression` in a condition does not necessarily protect the needed object. One should check the correctness of a concrete subject case, and not only the coincidence with the old heuristic.

A separate earlier commit `8b3f4b2d6835a4dab44cead3fa681919d9d9fb98` already changed the baseline and its counting: predict-all is replaced with top3freq with per-bucket macro-F1. The comment "predict-all mathematically dominates macro-F1 regardless of precision" is not a true general property of F1; a perfect classifier with precision=recall=1 will give more. The late results cannot be compared with the headline 16.7% as with the same metric.

**A practical gap:** at the transfer the name of the experiment was kept, but the label function was changed. Even the positive late result cannot be treated as a clean check of the former task. At the current corpus shift this is one more changed factor, and not a proven cause of a gain or a drop.

## Did the gain reach the ordinary user

The tracked `git grep PredicateDatasetRouter HEAD -- '*.cs'` found the class, E22, E24, the experimental `AttributedRouter` and tests. An ordinary production caller outside the experiments/tests is not found in this text search; reflection/external builds are not excluded.

[46, the analysis of E24](46-e24-rehabilitation-and-unused-trained-router.md:40) already showed: E24 trains this dataset router, but then assesses another segment router. Therefore the presence of Train in the neighbouring experiment does not close the consumer gap. The direct RP01 neural endpoint is also not established as a consumer of these bool vectors.

E22 is an additional positive historical signal and an example of a lost precision of a summary. It is **not yet identified** with the successful transfer of a matrix algorithm into a kNN function mentioned by the user: here the old and the new implementations both already use kNN. The old name `DatasetRouter` and the new file path by themselves do not prove such a transition.

## A small future experiment — only a description

Additionally the producer is traced: [ExperimentRunner:20–41](C:/Projects/llm_mvp_core/35.ExperimentsV2/ExperimentRunner.cs:20) calls DatasetLoader and passes `ds.Files` into E22 at 182. [DatasetLoader:30–38](C:/Projects/llm_mvp_core/35.ExperimentsV2/Infrastructure/DatasetLoader.cs:30) takes **only .cs**, excluding obj/bin; inside a folder Directory.GetFiles is not supplemented by an explicit sorting. For tier≥3 [the folders are chosen by a numeric prefix and sorted:57–68](C:/Projects/llm_mvp_core/35.ExperimentsV2/Infrastructure/DatasetLoader.cs:57). Then E22 throws away part of the files and cuts the remaining order 80/20. Therefore 450 are the accepted examples, and not an established number of all read files. The categories TypeScript/Tests are not equal to independently collected domain corpora.

[ResultWriter:46–67](C:/Projects/llm_mvp_core/35.ExperimentsV2/Infrastructure/ResultWriter.cs:46) keeps aggregates/notes, without a file list, hashes and labels. In the concrete archive catalogue of E22 only two JSON and their MD are found; [the positive companion MD](C:/Projects/llm_mvp_core/35.ExperimentsV2/results/e01-e53-tier4-20260507-190227/E22-DATASET-ROUTER/results/run-2026-05-07-002.md) is read fully and also does not contain these data. This is not a global proof of the absence of a separate journal. Loader/runner since 88a880abf4 changed only the license header. The Tier4 proposed there uses the same ResolveFolders branch as Tier3: without a change of the corpus it does not automatically ensure a new scale. Neither the loader nor the Tier4 instruction was launched.

After a separate permission fix a small set of real C# files with separate families and a manual gold for the meaning of BugFix; separately mark the dataset relevance. First compare the old AST labelling and the present string one on the same texts, keeping the labels of each file. Then at identical predicates, split, k and baseline train two memories differing only by the TRAIN label function; assess both by one external gold. Include a namespace dot, a comment with `null`, two methods with a different protection and cases where both rules are right. Do not change the extractor and the corpus at the same time.

A separate consumer control must show which ordinary route reads the result of the router. If there is no such route, an improvement of the experimental F1 is not considered an improvement of the product. A subsequent transfer of the useful mechanism requires its own limited task; now neither a runner, nor a fixture, nor product wiring were created.

## The limit of reading and the continuation

Fully read are the present E22 (139 lines), PredicateDatasetRouter (93), the old DatasetRouter (91) and ActionLabelGenerator (108), two addressed git diffs; the fields of all 20 E22 and of three E47 receipts. E47 in these three records remains 1.0→0.9167, despite `Positive` in the JSON summary; its full algorithm is not researched here. Of v1/v3 and experiment_knn_state the addressed parts are read, not the whole library. The historical GlobalUsings not found through git show returned 128 and is not counted as a source.

Core `216a1f3d6af3f40ceef081dc168b07e4ce3934f9`, the scoped source status is clean. The historical sources were read through git show without checkout; the corpus of the old launch and the binary are not reproduced. The next limited trace is who formed the list of 450 files and its order for the positive E22, and whether there are saved separate labels. This allows assessing the transfer between domains and the preservation of the oracle without launching a new experiment.
