# E35/E36: what the old PASS/FAIL correspond to and where feedback must go

16 October 2026. READ_ONLY_RESEARCH. Planning `9ef3402ffdbd`, core `0eccbdc3c4efb90adf1d699806cbfa9f5610998d`. The new helper Python/JS files were not run; the sources and the saved JSON were read.

## Why this thread matters

E36 must choose the recipient of a user correction: decomposition, stop signal, the search for a similar episode, dependencies or the merging of answers. This is a useful trainable function even without a change of a large neural matrix. An error of the choice of the recipient is able to make a good lesson useless. But neither the old FAIL nor the short PASS show yet how such a function works in the ordinary product.

The new input materials: [helper 23](<C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/replanning/possibleDifs/23-NEW-E35-E36-COUPLED-RNG-AND-FALSE-KNN-PASS-2026-10-16.md>) and [helper 24](<C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/replanning/possibleDifs/24-NEW-E36-FEEDBACK-KNN-SPLIT-AND-ROUTING-2026-10-16.md>). Their claims are separated below and checked directly against the indicated sources.

## FB-01. E36 really has a trainable correspondence of features and addressee

[E36FeedbackCorrector.cs](../../../35.ExperimentsV2/Experiments/E36FeedbackCorrector.cs):20–52 creates the train memory `(FamilyCollapser.CollapseString(correction), TargetComponent)`. For a new correction the three nearest by Jaccard of tag sets are chosen, then a majority vote by component. Unlike E35, the train labels are really read at prediction. This is not LoRA/DPO, but this is a choice dependent on the training memory.

The generator `:77–107` contains **16 templates**, and not 15 as in helper 24: four DECOMPOSER and three each of STOP_SIGNAL, QUERY_MATCH, DEPENDENCY, MERGER. The count was made by the rows of the source array, the generator was not run. The number should also be corrected in the future design, otherwise the declared independence will be wrong already at the level of the inventory.

The examples are drawn with replacement from this small list. A possible intersection train/validation of exact phrases was not counted: a raw case-level split was not found here. The number `tier × 40` means the number of records, not of new independent kinds of corrections.

## FB-02. The saved results cover only two classes of five

The primary [tier1 of 1 May](../../../35.ExperimentsV2/results/E36-FEEDBACK-CORRECTOR/results/run-2026-05-01-001.json), [tier2 of 1 May](../../../35.ExperimentsV2/results/E36-FEEDBACK-CORRECTOR/results/run-2026-05-01-002.json) and [tier1](../../../35.ExperimentsV2/results/e01-e53-tier4-20260507-190227/E36-FEEDBACK-CORRECTOR/results/run-2026-05-07-001.json)/[tier2 of 7 May](../../../35.ExperimentsV2/results/e01-e53-tier4-20260507-190227/E36-FEEDBACK-CORRECTOR/results/run-2026-05-07-002.json) were read.

| Saved panel | Train majority | kNN | Coverage of validation classes |
|---|---:|---:|---:|
| tier1, train32 / val8 | 0/8 | 2/8 | .40, that is 2/5 |
| tier2, train64 / val16 | 0/16 | 0/16 | .40, that is 2/5 |

The May folder with the name `tier4` does not make these receipts an experiment on tier4: the JSON reports tier1 and tier2. The field `improvement_pct=25` with baseline0 must not be understood as a relative gain over zero; the observed difference is 25 percentage points on eight cases.

`E36:22–24` creates the source examples with `Random(42)` and independently starts another `Random(42)` for sorting. The generator `:105–106` makes one `Next(templateCount)` per row. This is a concrete construction able to couple the choice of the template and the sort key, instead of an independent split. The helper gives a Python reproduction of the old System.Random; it was **not re-executed** and does not replace a check of the actual runtime version. The saved coverage 2/5 is a direct observation from the archived JSON, not a conclusion of our proxy.

The negative tier2 does not mean a proven uselessness of the trainable feedback kNN on real new requests. The positive tier1 also does not confirm five addressees or a stable improvement after an increase of the corpus. Separate matched data and real recipients are needed.

## FB-03. A clarification to E35: all 20 validation examples were PARALLEL

[E35DependencyDetector.cs](../../../35.ExperimentsV2/Experiments/E35DependencyDetector.cs):18–50 and 74–99 contains the same pair seed42-generation/seed42-sort. The generator has 14 templates: eight SEQUENTIAL, then six PARALLEL. In the [tier2 receipt](../../../35.ExperimentsV2/results/E35-DEPENDENCY-DETECTOR/results/run-2026-04-30-002.json) `pairs=100`, `parallels=20`; by the code validation is the last 20%. Consequently, all 20 validation were PARALLEL. The baseline “always sequential” gets 0 by the very composition of the panel.

The saved .30 enhanced means six correctly found parallel cases on this panel. **This panel does not check the refusal of a dangerous parallelization of dependent tasks**, since sequential cases are absent. This refines [10](10-historical-function-transfer-and-learning.md), where the fixed rule and training are already separated.

In the enhanced E35 itself there is no learner: `IsSequential` uses CREATE/UPDATE→GET or at least two common tags. The positive signal of the rule is kept as a historical result on its cases; it must not be transferred into a proof of a trained kNN memory. In the current DependencyGraph the actual gated consumer was found; it is described in 10, therefore the conclusion “not transferred at all” is also wrong.

## FB-04. The consumer of E36 and the context of the correction are not established yet

A targeted `git grep` of the current tracked C# by `FeedbackCorrector` and the combinations feedback/kNN found the E36 definition and `ExperimentsV2Dispatcher:146`. It did not find a production call of **this** class. This is a bounded search: another name, an interface, reflection or an implementation in a neighbouring branch remain open sources. The lineage E36 → the current generic kNN is not proven yet.

The very content of some templates requires context: “split further into substeps” and “this must be a separate sub-episode” are assigned to different components. Without the current Graph/Flow and the cause of the error the correctness of such a gold cannot be determined only by the number of words. This is a hypothesis about an ambiguous addressee, not a retroactive change of the old labels.

## A future small check, not a permission of a run

1. First restore the archived split by the real owner of the data and save the IDs of the templates, train/val and the classes. This is a separate check of the design, not a new quality experiment. The helper Python must not be used as a proof of native parity.
2. For a new experiment choose in advance independent wordings of all five types of feedback and a subject oracle with the current state of the Flow. Compare the former kNN and the majority baseline on **one** panel. Change the split separately; separately the presence of the context. An increase of k, a change of the features and an addition of the context at the same time do not localize the cause.
3. After the real consumer is established, check that the correction was received by the needed Unit and changed the subsequent subject answer. The accuracy of the choice of the addressee without an updated Unit is only an intermediate metric. A shuffle of the train labels serves as a control of the dependence on training.

The next search: the historical consumers of correction routing and a saved successful training of the function, and not a recognition of this thread as the exact remembered donor. The research continues; no new data/code/runtime artifacts were created.
