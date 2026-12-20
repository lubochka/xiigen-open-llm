# E25/E26: a successful subject memory and a different algorithm under the same name

16 October 2026. READ_ONLY_RESEARCH, a continuation of the search for historical positive mechanisms. The sources were read in core `0eccbdc3c4efb90adf1d699806cbfa9f5610998d` and in the historical `0c23a17b72de7730dde27acafc7f65b29bf85de7`. There are no runs. This is not yet the established exact case that Luba remembers as a transfer from an unsuccessful matrix into a successful kNN function.

## The main discovery

For E25 a positive result of **34.38% → 87.5%** of the classification of the syntactic order is kept. The experiment really used training examples and kNN over neighbouring parts of speech. But `SemanticCompiler29.PatternClassifier`, which now gives the structural bonus in the transformer kNN, does not contain this memory: it assigns parts of speech by short lists of words and applies fixed conditions. Its comment still has a reference to +154.6% from another algorithm.

This is a concrete divergence of the transfer, and not an objection against deterministic algorithms in general. Rules can be useful. However, the result of the trained kNN does not confirm the quality of the rules that replaced it.

## K-01. What E25 really checked

Primary receipts:

- [1 May](../../../35.ExperimentsV2/results/E25-PATTERN-CLASSIFIER/results/run-2026-05-01-001.json): tier1, 160 examples, 32 validation; baseline .3438, enhanced .875; hard 28 cases, .8571; time .4/15.4 ms.
- [7 May](../../../35.ExperimentsV2/results/e01-e53-tier4-20260507-190227/E25-PATTERN-CLASSIFIER/results/run-2026-05-07-001.json): the same shares and sizes, time .4/6.6 ms. Despite the name of the parent folder `tier4`, the field of this receipt is **tier=1**.

These are historical saved results. Not one of them is our repeated run; the exact SHA of the binary is not given in these JSON.

[E25PatternClassifier.cs](../../../35.ExperimentsV2/Experiments/E25PatternClassifier.cs):20–47 creates POS sequences, splits 80/20, calls `Train(train)` and compares `PredictByRules` with kNN. The current alias in [GlobalUsings.cs](../../../35.ExperimentsV2/GlobalUsings.cs):11 leads to `SemanticCompiler.PatternClassifier` of project 12. Its [source](../../../12.SemanticCompiler/Translation/PatternClassifier.cs):34–86 keeps the train set, computes Jaccard over **POS bigrams**, takes k=3 and votes by the labels of eight structures.

The historical `35.ExperimentsV2/Infrastructure/SentencePatternClassifier.cs@0c23a17b72:29–81` contained the same essential path train → POS-bigram distance → top3 → label vote. Later `dcc1a5c206` removed the duplicate and added the alias. There is a small difference of the untrained fallback: the old file returned `IMPERATIVE_V`, the current project 12 returns `PredictByRules`. The trained experiment fills the memory before Predict; the texts of the two classes must not be passed off as fully identical.

**The boundaries of the success.** The generator `:89–113` chooses from fixed POS templates, sometimes inserts ADJ, then shuffles. The random split does not separate whole template families. The exact intersection of the created train/validation sequences was not restored here. This is a real success of the chosen representation on this synthetic task, and not a check of all languages or of the quality of the translation of a whole sentence. The comment “95% technical prompts” has no confirming corpus in the generator that was read.

## K-02. What got into the production class and fusion

[SemanticCompiler29.PatternClassifier](../../../29.SemanticCompiler/Translation/PatternClassifier.cs):24–65 accepts words. `InferPos` distinguishes only action-word, structure-word and everything else as NOUN. `Train`, learned state and kNN are absent in it. There is a fixed choice SVO/SOV/IMPERATIVE; the interrogative variants and TOPIC_OV from E25 are not represented.

There is an additional narrowing in the branching: the condition `firstVerb == 1 && tags[0] == 10` is unreachable with this `InferPos`, which returns only 7/8/3. With `firstVerb == 0` there cannot be a noun before the verb; consequently, the provided return `VSO` is not reached in this implementation. This is a conclusion from the code that was read, not an executed test case.

Both production files appeared already in this form in the commit **`0c23a17b72…` of 1 May**, named “full E01–E27 pipeline”. The targeted diff to HEAD shows only license headers. The mention of 877 tests in the commit message is a historical statement of the author, not a confirmation of the transfer of the researched algorithm and not our run.

The current actual consumer was found: [LlmIngredientLogicalUnits.cs](../../../18.CapabilityTraining/LlmIngredientLogicalUnits.cs):213–214 creates exactly the **SemanticCompiler29** classifier; `:288–293` feeds `TrainingVectorBuilder.NormalizeRoots` to it, and `:227–238` turns the equality of labels into a bonus of .20. That is, the role changed too: the experiment chose a syntactic label by POS; production uses a coarse label as one feature of the similarity of saved answers. The quality of this transformation is not measured separately by the found E25 receipts.

The read [SemanticCompilerPipeline.cs](../../../29.SemanticCompiler/Pipeline/SemanticCompilerPipeline.cs):18–87 consists of AST/stack/domain/normalizer/family/logic stages; there is no call of E25/E26 inside its `Compile`. The name “full pipeline” in the commit does not replace this call. Other external consumers cannot be excluded by one look at the pipeline.

**A future small check, not performed.** First, on identical POS structures set in advance compare the preserved learned classifier, its rule baseline and the production rules; do not add the error of extracting POS from text into this comparison. Then as a separate factor check the real text→POS and the use of the label in an unchanged fusion pool. Count the errors of the structure and the correctness of the chosen answer separately. A change of the label without an improvement of the answer is only an intermediate effect. For a C# request the structure must take into account the corresponding law/AST, and not automatically borrow SVO from translation.

## K-03. E26 also does not match the production dictionary of the same name

The saved [E26 of 1 May](../../../35.ExperimentsV2/results/E26-CONTEXTUAL-DICTIONARY/results/run-2026-05-01-003.json) and [of 7 May](../../../35.ExperimentsV2/results/e01-e53-tier4-20260507-190227/E26-CONTEXTUAL-DICTIONARY/results/run-2026-05-07-004.json) show .4 → 1.0 on **15** cases, 6 of them hard. The values tier3/tier4 do not enlarge the panel: [E26ContextualDictionary.Run](../../../35.ExperimentsV2/Experiments/E26ContextualDictionary.cs):20–64 does not use tier for creating new cases. `BuildTestCases:70–98` checks the Russian technical words «поток» (stream, flow or thread), «запрос» (request or query), «вернуть» (return) and the neighbouring POS.

In the namespace ExperimentsV2 the class [Infrastructure/ContextualDictionary.cs](../../../35.ExperimentsV2/Infrastructure/ContextualDictionary.cs):29–113 is filled by `BuildDefault` with a table of meanings and left/right POS contexts. The search chooses the nearest record, then the priority. The field k exists, but `TranslateWithContext` returns the first record after sorting: there is no voting of several neighbours here. This is a useful contextual dictionary; this runner does not prove the acquisition of new meanings from DPO.

And [SemanticCompiler29.ContextualDictionary](../../../29.SemanticCompiler/Translation/ContextualDictionary.cs):21–60 is a separate static table **null/record/request** with the signals SELECT/WHERE/csharp/http and the first four context words. It has no separate left/right POS context, no addition of training entries and no selection of neighbours. The words, the representation and the task are changed, although the comment refers to “+150%”.

A targeted `git grep` over tracked C# found the construction of contextual dictionaries of project 12 and experiments, but not `SemanticCompiler29.ContextualDictionary`; the current pipeline does not call it either. This is a bounded negative search, not a proof of the absence of a reflection/external consumer. For RP01 a link with it is not established.

**A future small contrast.** On one chosen domain check the influence of separately given left/right contexts on an ambiguous word: without context, with the former POS memory and with the current static table on identical cases. Define the common contract and a closed gold in advance; count the unsupported words directly, without equating the fallback with a correct translation. A new training change is required only for the question of the acquisition of a meaning, and not for a repeated demonstration of a dictionary filled in advance.

## How this refines the general search

Two more cases of **a divergence of a really checked mechanism and a component with an inherited name/percentage** were found. E25 is especially essential for kNN: the former POS-bigram learner survived in another project, but the found fusion consumer uses the fixed-rule version. It must not be considered fully lost from the repository or an already proven cause of the RP01 Student failure.

The exact remembered failed-matrix → successful-function donor remains open. The search should continue along the linked E18/E27 and real trainable arbiters/ranking: which features of the representation and the consumer gave the improvement, which were replaced by a heuristic at the integration. Only the research Markdown was changed here.
