# New materials of the helpers: translation DPO and the recipient of training

Date: 16.10.2026. The research continues. Phase: `READ_ONLY_RESEARCH`.

The checked local core: `83590a462b2f8aedc9d3ab4cb775193eb9c25ce5`. The read planning HEAD: `a9f66a6ca3ffe77b1bb33d969ab06115516c2576`. The user updated planning; the author of this analysis did not perform `git pull`.

## What this adds to the search for the cause

In the new reports two different ways of losing the result of training were found. The first: the model gets a cut condition of the task, although the source text and its checksum are saved correctly. The second: the system counts a row as trained, although it did not find the Unit that must process it. Both sections were read directly in the current code.

This is not yet an established cause of the negative RP01. The translation bridge, the structured Units and the current RP01 exact-v2 are different routes. A link with a concrete failed run must be confirmed by its real call and settings. Not a single new experiment, test, inference or training was performed in this analysis. The scripts of the helpers are read as sources, not as an assignment for a run.

## 1. The condition of the translation can disappear before DPO

### The chain that was read

1. [TranslationDpoTrainingHandoff.BuildTrainingRecord](../../../27.TranslationDomain/TranslationDpoTrainingHandoff.cs), lines 244–279, gets the admitted pair and puts `BuildTrainerPrompt(trainReady)` into `TrainerPair.Prompt`. The method on lines 429–430 puts the input being translated **after** the instruction: `pair.Prompt + "\nInput: " + pair.ASide`.
2. [TranslationDpoTrainerBridge.cs](../../../27.TranslationDomain/TranslationDpoTrainerBridge.cs), lines 314–328, adds seven service lines before this prompt: domain, machine, direction, capability, unit, source, target.
3. In the same place, lines 13–15: the default values are vocabulary 512 and context 64. `BuildTrainDpoBatches`, lines 401–417, really substitutes these values if no settings are passed, and calls the existing featurizer.
4. `EncodeSide`, lines 230–251, keeps the first `prefixBudget` tokens of this heading with the prompt. With context 64 the total budget of the body equals 61, and the budget of the prefix does not exceed 30. The answer gets a separate remainder of the budget. Later words of the source condition may not get into the input of the model.
5. `BuildRecord`, lines 203–216, keeps `PromptFingerprint` of the **full** prefix. Consequently, a correct binding to the source text by itself does not prove that the model got the whole text.

This is a loss of information before training. Additional epochs or a larger LoRA will not restore an invisible difference between two conditions. But the fact of the cutting itself does not yet show how many real rows are affected and what the loss of quality is.

### What in the helper report has not been repeated yet

[The report on the loss of the condition](<C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/replanning/possibleDifs/16-TRANSLATION-DPO-BRIDGE-TOKEN-ERASURE-2026-10-16.md>) contains a separate shadow computation: with a certain heading `Input: bank` ends up beyond the boundary of 30 tokens. This is a result of another author who reproduced the formula outside .NET. Here the source operations and their order were checked; a native result for this example was not obtained. The number of affected rows in the historical translation set is not established.

### Limitation and the next search

[TranslationDpoTrainEvaluateRunnerOptions](../../../27.TranslationDomain/TranslationDpoTrainEvaluateRunner.cs), lines 15–27, allows passing `TokenizationSettings`; lines 712 and 817 pass the settings further. Therefore the context 64 must not be considered a fact of every saved run. Its actual settings, the input corpus and the link with the consumer need to be found. The current RP01 simulation uses a separate exact-v2 material; the difference of this bridge does not explain its 0/4 without an additional link.

### A small future check: only a design

For two translation conditions chosen in advance that differ by an important tail, compare the real input IDs up to the separator with the saved settings. First establish whether the task itself survived. To check the influence on quality, change the placement of the condition separately with an unchanged context length, answer budget, data, initial state, optimizer and independent tasks; provide a control with an empty source with the same formatting. Measure the correctness of the semantic difference, and not only hash or loss. The experiment is not implemented and not run here.

A clarification from the next user pull `a9f66a6ca3 → ba56fae4da` was read through an exact git diff: the [protocol MICRO-16.03](<C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/replanning/possibleDifs/16-MICRO-KNN-CORRECTION-AND-DPO-NOOP-PROTOCOL.md>) now starts with the real handoff producer. Increasing ContextLength64→128 is useful for checking the visibility of the source, but at the same time changes the answer budget; it **does not isolate** the influence of the saved condition on quality. The new point is a clarification of a future design, not a new result of a run.

## 2. The saved DPO rows can differ, while the ones presented to the model coincide

In the same `BuildRecord`, lines 180–201, both sides pass `StripReservedDiagnosticsForModel`, then `EncodeSide`. There is a refusal for an empty text, but in the method that was read there is no comparison of the final IDs of the chosen and the rejected side. `EncodeSide` also cuts the answer; `ToStableTokenId`, lines 338–343, maps words through SHA256 into a finite set of IDs.

Three different mechanisms are able to remove the difference: the cleaning of the only differing diagnostic fragment; the cutting of the differing tail; a collision of the mapping of words. Removing hints from the answer is useful, but after the transformation one needs to understand whether the subject difference of the pair survived. The original fingerprint and the legal admission are not a check of this ability of the material.

[The second report of the helpers](<C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/replanning/possibleDifs/16-TRANSLATION-DPO-MODEL-VISIBLE-PAIR-COLLAPSE.md>) describes concrete collisions. They were not computed anew here and are not declared detected in the real corpus. The inevitability of collisions when mapping a large enough vocabulary into a limited number of IDs does not determine their frequency or severity on this domain.

One more directly read difference: the bridge creates `DpoBatch` without response masks and the version of the exact material. [DpoBatch.cs](../../../11.DPO/Models/DpoBatch.cs), lines 22–27, leaves the legacy full-sequence mean for such a call; the exact CodeDocumentation chooses response targets and sum. These are different goals of optimization. A separate decrease of loss in these routes must not be compared as one scale of quality.

A future check must first establish on the real material which differences survived each transformation, then check one cause of the loss of the signal in a paired experiment. Combining a change of the vocabulary, the masks, the length and the architecture into one “repair” is not allowed: the source of the effect would remain unknown. Now only a search and an analysis of the sources are performed.

## 3. A row can be counted as trained without a call of a Unit

The following was read in [TranslationMachine.TrainStructuredBatchAsync](../../../27.TranslationDomain/TranslationMachine.cs), lines 89–145:

- On lines 107–110 an unknown `UnitId` leads to `continue`.
- On lines 112–113 `TrainOnExample` is called only for a found recipient; only then does the Unit get into `trainedUnits`.
- On line 135 `RowsTrained` counts all records not marked held-out, including the skipped ones.
- On line 131 the version is increased regardless of the number of found recipients.
- On line 129 `_hasStructuredTraining` is replaced by the result of exactly the current batch. This is a separate question: a batch empty of recipients can reset the flag, although the memory trained earlier is not deleted by this fragment.

The human meaning: a positive counter and a new version do not guarantee that the lesson reached the needed executor. However, as long as a concrete historical batch with a wrong UnitId has not been found, this is not a measured number of lost lessons.

The source of the helpers: [structured Unit silent dispatch](<C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/replanning/possibleDifs/17-STRUCTURED-UNIT-TRAINING-SILENT-DISPATCH.md>). It itself links the finding with `NEW-16.03` of the neighbouring report; this is one mechanism, and not two independent defects.

The next search: compare the actual UnitId from the saved data with the registry of the same run; find the checkpoint and the record of a really changed memory. A future experiment needs, separately: the number of accepted rows, the number of called recipients, the change of the state and the quality of the answer through the ordinary Flow. A corrected counter by itself does not raise the quality.

## 4. ProductHost: a repeated confirmation of a known fork

The new [report on generation/retrieval](<C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/replanning/possibleDifs/18-PRODUCTHOST-GENERATION-RETRIEVAL-BYPASS.md>) agrees with the chain already read in [section 09](09-domain-functions-and-sibling-branches.md): `GetServingRuntime → TextGenerator` does not equal `KnnUnit.ExecuteAsync`. It is not counted here as a new discovery.

What needs to be studied is which consumer the architecture promises for each result. An improvement of memorization and of the choice of a ready answer can be real but not appear in free generation if it does not call this mechanism. The reverse conclusion is also wrong: a high accuracy of retrieval does not prove a change of the generative abilities of the weights.

## 5. A late lesson is recorded, but early candidates can cover it

[TranslationKnnStore](../../../27.TranslationDomain/TranslationUnitContracts.cs), lines 202–292, was read. `AddPair` adds a pair to the end of the list. The comment on line 215 assumes a larger preference signal of late pairs, but there is no numerical signal in the stored `(Source, Target)`. `FindNearest` returns the first `k`; the cascade also keeps the order after the filter and ends with `Take(k)`.

[ExecutorUnit.TrySelectKnnCandidate](../../../27.TranslationDomain/TranslationTrainedUnits.cs), lines 333–361, requests five candidates and accepts the first fit one. Therefore an example added later does not have to get into consideration if there are already five suitable ones before it. This contradicts the idea “a late record corrects the memory by itself”. Reordering all examples by novelty without a check is also not allowed: a newer example is not necessarily more correct and can refer to another context.

An important clarification of the new helper finding: **the subject filter already exists**. Lines 277–280 call `TranslationMemorySourceLaw.Compare` before the limit `k`, excluding the detected contradiction. So five early examples that this law will reject do not block the sixth. The condition of the risk: the early candidates pass the acting filter, but at the same time are worse than a later admissible correction. This section must not be recorded as a full absence of domain constraints or automatically used to explain the former negative experiment.

One `TranslationKnnStore` is really passed to six language Executors in [CreateRuntime](../../../27.TranslationDomain/TranslationMachine.cs), lines 714–745. The key of the store is a structural signature; there is no separate field of the target language in the record. `IsTargetCompatibleForDirection` of the Executor is checked after five candidates are received. This is one more possible way to leave the needed answer outside the list. The actual features of the chosen path are needed: the exact/phrase memory can answer earlier than KNN and hide this effect.

Source: [NEW-16.01/02](<C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/replanning/possibleDifs/16-INDEPENDENT-NEW-GAPS-KNN-CORRECTIONS-AND-UNIT-TRUTH-2026-10-16.md>). The source operations are confirmed by reading; the real loss of quality and its frequency were not measured. A future check must keep the set of admissible pairs unchanged and separately change the priority of the correction or the filtering of the direction, then evaluate new paraphrases through the real Flow. These are two separate factors, not one combined repair.

## 6. The indicator “trained” can mean the coverage of a Unit instead of accuracy

In addition to the skipping of an unknown recipient, [SemanticTokenizerUnit.TrainOnExample](../../../27.TranslationDomain/TranslationTrainedUnits.cs), lines 123–140, was read. After the deserialization of `ChosenOutputJson` the method returns if the result is `null`. The `TrainStructuredBatchAsync` that called it still adds the known Unit to `trainedUnits`. The return `void` does not report whether the trainable memory changed.

If there are no held-out rows, `AccuracyAfter` gets [MeasureUnitCoverage](../../../27.TranslationDomain/TranslationMachine.cs), lines 674–684: a share of three given Units: semantic tokenizer, RU→EN executor, quality verifier. This is an indicator of the coverage of the recipients. It does not measure the correctness of translation, and the training of the EN→RU executor is not among these three names at all. If there are held-out rows, lines 662–671 average the accuracies by groups of Units with an equal weight of the group. This is another metric; a different number of examples in the groups does not change their weight.

These operations do not prove that the saved successes are fictitious. They require clarifying **which indicator was recorded in a concrete successful run**. A growth of coverage, a change of memory, a correct answer to an old input and a transfer to a new task are different observations. The next search: the raw reports of these calls and the composition of the corresponding batches, without a new run.

## 7. The common evaluator of translation hard-codes RU→EN

[TranslateForEvaluationAsync](../../../27.TranslationDomain/TranslationMachine.cs), lines 686–704, was read: every request gets `source_language=ru`, `target_language=en`, `topic_domain=general`. This is a concrete limitation of this method. If EN→RU was evaluated through it, a search for a confirming caller and artifact is needed: an error of the direction is able to distort the evaluation, even if the memory of the correct direction exists.

**This is not an explanation of RP01 ENRU500:** that run has its own generative evaluator. The new helper [NEW-16.05](<C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/replanning/possibleDifs/16-INDEPENDENT-NEW-GAPS-KNN-CORRECTIONS-AND-UNIT-TRUTH-2026-10-16.md>) directly keeps this boundary. The report does not transfer the defect of another consumer to RP01 because of one common word “translation”.

## 8. Vector features: three different questions to different owners

[KnnLogicalUnit.Vectorize](../../../21.AgentInfrastructure/Logical/KnnLogicalUnit.cs), lines 265–299, was read directly: the first half is counters of BPE buckets with an increment of 1; the second is predicate buckets with an increment of 2; the whole vector is normalized by one norm. So the relative share of the predicate features depends on the frequencies of the text. This is a property separate from the loss of the order of tokens and from the choice of the first neighbour. The [helper on tier balance](<C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/replanning/possibleDifs/16-NEW-CAUSAL-GAPS-KNN-TIER-DPO-ZERO-WEIGHT-KV-2026-10-16.md>) gives an arithmetic counterexample; its `.mjs` and the proxy result were not executed by us and are not an observation of the current native KNN. For a domain-law decision an identical fixed weight of all predicates should also not be considered obviously correct: the significance and the reliability of the features differ.

In **another** owner, [TransformerEmbeddingKnnLogicalUnit](../../../18.CapabilityTraining/LlmIngredientLogicalUnits.cs), lines 68–95,114–135, the index is built from embeddings, and the Unit keeps a reference to the same encoder. [EmbeddingModel](../../../05.Embeddings/EmbeddingModel.cs), lines 16–36,77–83, reads `ForwardHidden` and cuts the input to `_maxLen`; this Unit sets a maximum of 64 tokens. This confirms a snapshot of the index vectors, a live encoder for new requests and a limit of the length of the embedding input.

But a change of the encoder **after** the building of the index in the same live owner is not established yet. Therefore the [helper stale-index](<C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/replanning/possibleDifs/16-LIVE-ENCODER-INDEX-VERSION-DRIFT.md>) remains a conditional chain: a concrete writer and order of events are needed, not only a mutable reference. There are no grounds to declare that the current RP01 trained with an old index. The lexical part of fusion can also distinguish the tail of the text that did not enter the embedding; a general match of the final answer does not follow from one truncation.

In [DpoTrainer.StepVectorCore](../../../11.DPO/DpoTrainer.cs), lines 861–913, the lower bound of the weight is really `0.01`, and the teaching vector scales the gradient. The comment directly defines the weight as the relative strength of an already admitted pair, and not a way of exclusion. So reading `Weight=0` as quarantine would be a mismatch of contracts. The current RP01 passes `1f`; this helper finding does not explain the saved C#500/ENRU500. The numerical full/cache parity is researched separately in 12 along the Student path; the absence of an already found result is not passed off as a proven error.

## 9. E13: a different boundary of training is confirmed, the exact intersection is not restored yet

[E13MethodLevelKnn.cs](../../../35.ExperimentsV2/Experiments/E13MethodLevelKnn.cs), lines 43–80, was read directly. The baseline gets the first 80% **of the pairs of neighbouring methods**; KNN gets the first 80% **of all methods**, from which its owner builds its memory. These are different operations of splitting. They can have a different composition of knowledge before one and the same check.

[Helper N17](<C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/replanning/possibleDifs/17-HISTORICAL-E13-TRAIN-VALIDATION-BOUNDARY.md>) keeps the positive 5/7 versus 2/7 in the May run and separately limits their interpretation. The exact list of the 48 methods of that executable is not restored here, therefore the number of intersections of validation with KNN train is not declared established. A real useful structural training and an advantage in the composition of the data can coexist. A future comparable check must use the same train pairs for both methods; a new run was not performed here.

## What remains of the new intake

23 changed/new files relative to `470a01fbd2` arrived. Their names and headings were examined, a part of the reports and the primary sources indicated above were read in substance; this is not a full substantive audit of all files. Topic/domain and the building of sub-units are continued in [13](13-domain-context-and-dpo-subunits.md). Concrete next links are open: the runtime writer of the encoder after the index build; the composition of the historical E13 split; the frequency of the model-visible collapse on the actual bridge corpus; the materialization of the helper fixtures and the origin of their ready proxy/shadow results. The `.mjs` scripts and experimental JSON are not run.

A separate Astra researcher `/root/rp01_diff_investigation_astra` traces E35/E38/E40 at this time; these chains are not substituted by a new list of helper findings. The general cause of the deterioration of RP01 is not established yet; the search continues.
