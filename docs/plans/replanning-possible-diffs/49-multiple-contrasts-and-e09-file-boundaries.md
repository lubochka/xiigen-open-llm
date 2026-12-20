# Several errors per question and the file boundaries of E09

16 October 2026. READ_ONLY_RESEARCH. The sources of the helpers N32 are matched with the current code. The script and the JSON are read as other people's materials; native Inspect, Roslyn, training and proxy were not launched here.

**Two different results.** The simulation importer really forbids a repeat of a prompt, even if the rejected is different. The historical E09 really creates transitions between files. Both conditions are confirmed by the sources, but their influence on the quality is still to be measured in a separate allowed phase. They do not automatically explain the zero improvement of RP01.

## 1. The importer forbids several contrasts of one question

The primary [CodeDocumentationSimulationDpoExperiment.Inspect,39–75](C:/Projects/llm_mvp_core/14.ContinuousLearning/Training/CodeDocumentationSimulationDpoExperiment.cs:39) checks separately the unique id, prompt and content fingerprint. A repeat of an exact prompt leads to a refusal of the whole input. No rows are silently thrown away.

Thus `(P,chosen,rejected1)` and `(P,chosen,rejected2)` with different rejected and id do not pass together. This is a restriction separate from the protection against a full duplicate. The comment of line 51 explains the intention to prevent an overweight of repeated records. However different subject errors on one question may be independent training contrasts; the desirability of such weighting is a question of the design of a future set, and not a ground for silently removing the guard.

A real caller exists: [offline CLI,77](C:/Projects/llm_mvp_core/tools/Rp01SimulationDpo/Program.cs:77), then [Run,106–119](C:/Projects/llm_mvp_core/14.ContinuousLearning/Training/CodeDocumentationSimulationDpoExperiment.cs:106) again uses Inspect before preparing the exact material. This path belongs to the bounded simulation research, and not to all production DPO authorities.

**An important specification of the EN→RU limit.** In [44–45](C:/Projects/llm_mvp_core/14.ContinuousLearning/Training/CodeDocumentationSimulationDpoExperiment.cs:44) EN→RU is additionally bound to one DatasetSha256 and exactly 500 rows. Therefore a small two-row EN→RU fixture through this method will be refused before the prompt check. The native fixtures proposed by the helper correctly use the C# domain; carrying them over to EN→RU without accounting for this limit does not isolate the needed condition.

The present C#500/ENRU500 have already passed this importer. So the found guard is not a silent loss of rows inside a training that took place. The possible effect is a restriction of which sets can be expressed and accepted at all. There is no data that multi-negative pairs excluded in this way were really prepared for the former experiment.

A future check, not a launch: first three valid C# inputs — different negatives at an identical prompt; different prompts; an exact duplicate. Only after a permission of a separate training experiment compare two different kinds of error with a repeat of one kind at an identical number of updates, weight of the question, chosen, initial state and an independent exam. **A repeat in the control is a specially defined intervention of the future experiment, not a permission to reuse the already consumed current pair.** The admission of the data/the number of optimizer steps and the subject quality are different results.

## 2. E09 teaches transitions across file boundaries

The primary [E09StructuralKnn,102–126](C:/Projects/llm_mvp_core/35.ExperimentsV2/Experiments/E09StructuralKnn.cs:102) adds the AST nodes of all files into one sequence. [Train,30–47 and 64–67](C:/Projects/llm_mvp_core/35.ExperimentsV2/Experiments/E09StructuralKnn.cs:30) builds neighbouring pairs without a boundary check. The baseline does the same; the validation [50–77](C:/Projects/llm_mvp_core/35.ExperimentsV2/Experiments/E09StructuralKnn.cs:50) also counts the neighbouring targets over the merged list. A transition "the last node of file A → the first node of file B" is not a link inside the AST of one file.

**A correction to the helper's formulation:** FileId is not lost completely. It is inside `TokenWithVector.Vector`: [StructuralVector.FileId,23](C:/Projects/llm_mvp_core/12.SemanticCompiler/Prediction/StructuralKnn.cs:23), [Extract,93](C:/Projects/llm_mvp_core/12.SemanticCompiler/Prediction/StructuralKnn.cs:93), and E09 passes fileId into Extract. The boundary is available, but is not used when creating the pairs. DistanceTo [27–35](C:/Projects/llm_mvp_core/12.SemanticCompiler/Prediction/StructuralKnn.cs:27) also does not use FileId. The latter is not an error by itself: excluding an arbitrary ID from the distance may help the transfer to new files. For a right training-target boundary it is not required to add the ID as a semantic coordinate.

Another's [JS proxy](<C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/replanning/possibleDifs/32-MICRO-ADMISSION-E09-SOURCE-PROXY.mjs>) and [receipt](<C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/replanning/possibleDifs/32-MICRO-ADMISSION-E09-SOURCE-PROXY-RESULT.json>) use three artificial files of 4 nodes each. From 9 train nodes 8 transitions are obtained, 2 of them cross-file. This is a consistent arithmetic of this example, **not a measured 25% of bad pairs of the historical C# corpus**. The proxy does not call Roslyn, StructuralKnnPredictor or Inspect and does not check the quality for the user. The recorded 7 assertions are a statement of another's receipt, not our executed tests.

A positive counter-evidence against a wide transfer of the problem: production [StructuralKnnPredictor.TrainFromSource,123–141](C:/Projects/llm_mvp_core/12.SemanticCompiler/Prediction/StructuralKnn.cs:123) builds pairs within one passed source. The cross-file gluing is in the experiment E09, and not automatically in all consumers of StructuralKnn. The difference label/tie/opt-in of the transfer is already analysed in [38](38-e09-transfer-labels-and-opt-in-consumer.md), it is not counted as a new finding.

## 3. Which source E09 actually reads

`csharpSource` [18–26](C:/Projects/llm_mvp_core/35.ExperimentsV2/Experiments/E09StructuralKnn.cs:18) is used only for a non-emptiness check; the AST is built from `files[i].Text`. [ExperimentsV2Dispatcher,48–53](C:/Projects/llm_mvp_core/35.ExperimentsV2/ExperimentsV2Dispatcher.cs:48) passes both arguments. Therefore a change of one non-empty csharpSource at unchanged files does not change this computation of the metrics. The time may differ for external reasons.

This is an input contract, not necessarily a defect: if files is the canonical corpus, the behaviour may be intended. The full chain of forming both CLI arguments is not traced in this packet. Two assumed paths Program.cs/ExperimentV2Runner.cs were absent; a negative conclusion over the whole repository is not made from this error. Earlier [38](38-e09-transfer-labels-and-opt-in-consumer.md) separately establishes the production consumer; the E09 API does not substitute for it.

## 4. A correction to the future experiment of the helper

[MICRO-N32](<C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/replanning/possibleDifs/32-MICRO-ONE-FACTOR-LEARNING-CONTRAST-AND-E09-2026-10-16.md>) rightly proposes to change only the cross-file training pairs and to assess both branches on the same intra-file cases. At the same time the proposed separate permutation of the files **will not be a clean check of the order**, if after it the first 80% are taken anew: the train/validation membership changes at the same time. For such a contrast one must fix in advance the membership and the target of each pair by `(file,span)` and keep the same records in both arms.

A permutation may also change the order of equal neighbours at `OrderBy(distance).Take(k)`; this tie dependence must be a separate observation. One must not fix the boundary, local kindMap, target IDs, split and tie policy at the same time, and then attribute the result to one fix.

For the first future bounded experiment it is enough: an identical frozen corpus/split, A with the joint training pairs, B without them; one fixed intra-file val panel, per-file denominators, real predictions and the cost. A change of the number of records is a direct consequence of removing unwanted transitions, which should be shown. Keep the historical positive E09 receipts; a matched check will specify their mechanism, not rewrite the past.

## Sources and the limit

Read are N32-A, N32-B, the common N32 register, the micro-protocol, the whole JS and JSON. The main source fragments are listed above. The core changed by an external action from 79082340f01b to 32ac6e741ce4; the read-only diff of these HEADs contains only research Markdown, not the considered product files. The parent did not do commit/push. The uniqueness of these hypotheses among all files is not claimed. The causal influence on the quality, the native behaviour and the future training are **not checked by a launch**.
