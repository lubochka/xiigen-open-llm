# FIX-BPE / BPE-NO-MATCH-COPY-01: transfer of the memory saving inside the training of the tokenizer

**R11 · Transferred and measured.** In MergeChunk the original fragment can be returned when the chosen pair is absent. When there is a match, the caller must receive correctly merged tokens. The check `MergesStillApplyWhereThePairDoesOccur` trains on the repeating «ab», then `Encode("ab")` must return one learned token that is decoded back into «ab». Returning the original list on all inputs will fail this check. [The check of the pair](../../../../Tests/BpeNoMatchCopyTests.cs). The late acceptance of R11 on the original profile is published.

**A good example for the acceptance.** Compare the allocations around one and the same Train on the same profile and separately check the result of the merge. **A bad example.** Wait again for the publication of an already accepted run, or take a saving of allocations for a saving of CPU. [The analysis of the original experiment and of the history](<audits/2026-11-15/additional-16-transfer-audit.md#follow-r11>).

### R11. How to read the measurement of memory

**A good example.** `MergeChunk` looks for a pair. When there is no pair, it returns the former list; when there is one, it builds the result of the merge. This is the working change `f317cd7ee32`. In a comparison on one corpus of 2 303 bytes the original and the corrected variant allocated 761 776 and 599 824 bytes per `Train`. When there is a pair, the search finds the first match, then the loop that assembles the result starts the traversal from position zero. The saving refers to the copy of the list when there is no pair. The number of inspected elements for all inputs is not reduced to one by this transfer. [The working code](../../../../01.Tokenizer/BpeTokenizer.cs) · [Where the two measurements come from](../../../../artifacts/fbe/R11-BPE-NOMATCH-ALLOCATIONS/attempt-0001/приёмка-архитектора.md).

**A bad example.** Take the positive byte counter in the test from `09caf52aa53` for a proof of the saving, or demand the former 71.1% on this corpus. The test limits the window to one training call and prints one value. The saving of 161 952 bytes (21.26%) is obtained by a comparison of two variants. [The limits of the measurement and the assertion of the test](../../../../Tests/BpeNoMatchCopyTests.cs).

### What the accepted transfer confirms · 15 November

**A good example.** In R11 watch the allocations in the window of `Train` itself and that the trained encoder really applies the merges and reads the intended strings. Use the accepted receipt `09caf52aa53` for this transfer.

**A bad example.** Call four successful `Decode(Encode(s))` evidence of the acquisition of useful merges. A reversible character-by-character encoder can return the same text. For the saving of copying the measured effect of its own branch is sufficient.

<!-- transfer-entry-reload -->
**Entry point for the executor.** [R11](01-registry.md#work-fix-bpe). The mechanism already exists. For this order the observation named below on the working path is sufficient. Before every transfer and after a restoration of the context, read again completely the agent files, the assigned skills, the corrected list of Luba, the current index and the card. [How to apply what was read to this work](03-test-and-execution-contract.md#read-and-apply) · [What to take now](01-registry.md#executor-next).

<a id="r11-next"></a>
**State as of 14 November.** The measurement below was performed in `09caf52aa53`. For the C# profile with the same weighting of repetitions the control allocated 761 776 B per Train, the transfer 599 824 B. The difference is 161 952 B, or 21.26% of the control. The state coincided, and on four control strings the tokens coincided. The pair of historical numbers below refers to another base of comparison. For future resource cards keep both original values, the unit, the arm of the divisor and the setting of the neighbouring optimization. [The protocols of both arms](../../../../artifacts/fbe/R11-BPE-NOMATCH-ALLOCATIONS/attempt-0001/tests).

## R11. The conditions of the performed measurement

In [MergeChunk](../../../../01.Tokenizer/BpeTokenizer.cs) the original list is returned when there is no pair. The existing [BPE checks](../../../../Tests/BpeNoMatchCopyTests.cs) and the measurement per Train published in `09caf52aa53` close this work. Below the conditions of the comparison are preserved for reading its result.

1. Take only the C# profile from [the saved input](../experimets/results/2026-10-20/BPE-NO-MATCH-COPY-01/B/code-doc.json). The fields `train_strings` (5 strings), `corpus_repeat_count` (8), `target_vocabulary` (320) and `exam_strings` (4 strings) are already recorded. Join the training strings in order through LF, without a final LF. The exam strings go only for reading. In this experiment BPE itself is trained.
2. The accepted method `BpeNoMatchCopyTests.TrainingTheSavedCodeProfileReportsHowManyBytesItAllocates` measured the allocated bytes around an ordinary Train on one corpus. In the control the absence of a pair led to copying, in the transfer the original list was returned. In both variants the repetitions were weighted in the same way. [The published acceptance](../../../../artifacts/fbe/R11-BPE-NOMATCH-ALLOCATIONS/attempt-0001/приёмка-архитектора.md).
3. One substantive training per variant. In one and the same synchronous window around `Train` record the difference of `GC.GetAllocatedBytesForCurrentThread()`; keep the assembly of the corpus, the check and the output of the report outside the window. After the training record the number of merges, the sizes of the vocabulary and the number of strings where `Decode(Encode(text))` returned the original text. On the old panel this is 64 merges, a vocabulary of 320, an exact reading 4/4 for both versions. For a pair that occurred the ordinary merge is preserved. For an absent pair the copy changes the memory expense with the same tokens.
4. Launch `dotnet test Tests/LlmFromScratch.Tests.csproj -c Release --filter FullyQualifiedName~TrainingTheSavedCodeProfileReportsHowManyBytesItAllocates` from the root of core. To save the numbers add `--logger "trx;LogFileName=bpe.trx" --results-directory <variant-directory>` to every launch, with different directories for the control and the transfer. Write out into the report the name of the test that measured, both values, the difference and the result of the decoding. When there is a mismatch, first check the corpus, the version of the branch and the limits of the measurement. After the result go to the [queue](01-registry.md#executor-next).

In the original experiment C# required 3 904 664 → 1 126 744 B per training. CPU grew from 31.25 to 46.875 ms. The second profile EN→RU separately gave 2 892 824 → 893 656 B, a restoration of EXAM 4/4 and the same CPU. Today's measurement reports its own numbers. The historical instructions below about two new projects, all profiles, a full repetition and the invariability of every byte refer to the initial plan. [The saved results of both profiles](../experimets/results/2026-10-20/BPE-NO-MATCH-COPY-01/report.md).

<!-- EXECUTOR-CONTEXT-120:START -->
## The mandatory entry into the chosen transfer or owner section

[Contract 120](120-executor-context-and-test-repair-contract-2026-11-02.md) is mandatory: before a new audit/assignment read freshly and in full local/canonical AGENTS, CLAUDE, the 12 main skills and the additional experiment-design/test-integrity by role; restore truncations. The model is the default one without an override. This entry does not permit a run and does not change the data, budget, commands or the queue.

**Area:** this entry relates to each FIX/TEST/R/RF/C chosen below and to its own acceptance, and does not turn the whole file into one order. Do not reopen the already accepted parts; first reconcile the current source and the saved receipts of exactly the chosen owner.

**Applicable risks BPE:** For BpeTokenizer.Train, separately requested/achieved/merges/reason and the real reader of the outcome; the lawful roundtrip is kept, the shortfall is not hidden. All nested and twin BPE fits are part of the full budget; a larger request does not prove a larger achieved vocab.

**What is expected from the test.** Use the data of this ID and the ordinary path named in its current row. The initial evidence is preserved. Open the additional diagnostics from the former plan at a concrete divergence. For a training result write down what was before the lesson and what came after. Call a technical check of a format or of a route exactly that.

**The check by the executor.** Build the affected project and perform the assigned small scenario on your own build. State the called method, the input and the actual result. For trained behaviour compare the meaning of the answer and of the chosen receiver. For a resource measure the named value over the same call. If the check fails, save the input, the expectation and the error. The executor can repair a defect of the test by an independent criterion and repeat this check. A fingerprint is needed when the provenance of a file or of a build is analysed. Wait for the started check to finish. Then move on by the current queue. The right to perform the transfer is determined by the assignment in force.
<!-- EXECUTOR-CONTEXT-120:END -->


<!-- BEGIN audit-91-applicability -->
## Addition of 28.10: the actual output and the provenance of the readings

Check the actual vocabulary/merges learned in this fixture and the IDs obtained by them at the input of the assigned downstream learner/reader. A substitution of archived token IDs for the output of the new tokenizer proves only the downstream component. Time/allocations are measured by their own window, a placeholder does not count as measured; the absence of a comparative peak is not recorded as 0.

For FIX-BPE the original data, doses, model, domain area and the oracle of the owner are preserved. This is an addressed condition of the future acceptance, not evidence of a check already passed and not a new launch. The source of the error and the exact repairs are in [91/92](92-positive-transfer-followup-plan-2026-10-28.md).
<!-- END audit-91-applicability -->


<!-- BEGIN audit-84-applicability -->
## Clarification of the execution by the audit P02/P08/P09

The saving in the training of the tokenizer is checked together with the result of the learned merges/IDs and the original training volume. Do not mix the number of presented repetitions with the number of unique fragments or token positions; every indicator has its own denominator. The control uses the learned tokenizer and the same real downstream reader, and not only the constructor. The resource window includes stages named beforehand, without ascribing writer allocations to the training algorithm.

Applicability: FIX-BPE. The ground and the addressed checks are in [plan 85](85-reporting-sampling-cache-repair-plan-2026-10-27.md) and [the common contract 03](03-test-and-execution-contract.md). This is a strengthening of the setup, not a claim that every given source has a defect and not a new launch. The original experiment/budget/status of admission are preserved; the continuation of a missed stage uses the same trained state, a new independent program must contain the assigned real training. At STOP/NEXT follow the direct instruction of the user, do not continue the former task.
<!-- END audit-84-applicability -->


<!-- BEGIN audit-87-applicability -->
## Acceptance and the state of training: the audit of 28 October

Preserve the assigned real stage of the training of the tokenizer and its weights of repetitions; before/after compare the same unique strings and an unchanged gold. The number of Train calls, of processed fragments and of really changed merges are different counters. The acceptance includes the quality of the downstream trained model and all mandatory controls, and not only an unchanged overall percentage or a successful exit of the runner.

Applicability: FIX-BPE. The control of the report: the exact panel, the real training stage, the terminal completion and the performed mandatory checks are separate fields; the success of one axis is not equal to a common admission. The requirements under [plan 88](88-gradient-warmup-transfer-repair-plan-2026-10-28.md) are added to the original recipe, do not change the historical results and do not assign a repetition of the training. The checks of a saved receipt use the raw of the training already performed; a new independent program must contain the assigned Train. If a new call of the model is needed, first assign the full budget explicitly, and do not hide it in diagnostics. This is a preventive applicability, not an established defect of every given source. STOP/NEXT and the waiting for the original process handle from the card are preserved.
<!-- END audit-87-applicability -->

**Addressed strengthening after R4, 27 October:** [FU-04/67](67-transfer-repair-followup-audit-2026-10-27.md), [U4/68](68-transfer-repair-followup-plan-2026-10-27.md). The old ordered hashes/IDs are already pinned; the resource axis of no-match remains open. `BpeWeightedChunkTests` with the ratio 8×/1× protects BW, not this factor: the same superfluous copy in both arms can improve the ratio. A good check requires the same list object on no-match and a right new result on match; then it measures the native Train with the same BW in both arms. A bad one is only roundtrip/hash or the ratio of a neighbouring experiment. Expected is taken from the old tokenizer, not from the second candidate. The comparator does not add a Train; the native expense stays in the recipe of this card. Do not declare full readiness by the former phrase of 66 "nothing open".

**Clarification of the execution, 27 October 2026.** The code is introduced in `f317cd7ee32`; it does not need to be transferred again. `BpeNoMatchCopyTests` compares two trainings by the new implementation: this is determinism, not equality to the old algorithm. Pin the full old tokenizer and the ordered merges from the assigned experiment, compare the token IDs on both panels and check that a change of the public result of Encode does not change the next answer. Confirm the saving of copies on a real Train; a round-trip by itself does not prove it.

Common examples of a right and an erroneous check are in [contract 03§24](03-test-and-execution-contract.md#transfer-audit-20261027). This is an addition to the plan; new checks were not launched now.

Status: **a plan of a candidate**, 21 October 2026. The new code and the new tests are not written yet, there were no launches in this documentary session. The ground is the already performed `BPE-NO-MATCH-COPY-01`. The checked current code: `4f35cb71b3db482bfe7ebe611c652c78d89d5db1`; the historical code of the experiment: `62bcc8f2368840e22d2ea98ef16d9bd526ad9a39`.

The order of execution is set by the [registry](01-registry.md). The mandatory common conditions: [the state and the sets](02-learning-state-and-fixtures.md), [testing and execution](03-test-and-execution-contract.md). The executor uses its own default model. This plan requires execution only after a separate decision of the user about the transfer.

## Why transfer it and what is new in the plan

In the training of BPE the chosen pair occurs only in a small part of the pieces of the text. Now every call of `MergeChunk` allocates a new list and copies the whole piece even when the pair is absent. The successful experiment removed these copies and preserved the learned merges and the encoded answers. The transfer is needed to reduce the cost of the real training of the vocabulary; an improvement of the accuracy of the translation or of the KNN answers is not proven by this experiment.

The [registry of candidates](../required-changes.md#bpe-no-match-copy-01) already has the result and the address of the change. Here the missing decisions are added: the ownership boundary of the returned list, an immutable test set, concrete product tests, rules for correcting possible failures and a check of the call from the trainable unit. This is not a new card and not a repetition of the old experiment.

## The measured ground

Primary sources: [A/code-doc](https://github.com/lubochka/llm_mvp_core/blob/4f35cb71b3db482bfe7ebe611c652c78d89d5db1/docs/plans/replanning-possible-diffs/experimets/results/2026-10-20/BPE-NO-MATCH-COPY-01/A/code-doc.json), [B/code-doc](https://github.com/lubochka/llm_mvp_core/blob/4f35cb71b3db482bfe7ebe611c652c78d89d5db1/docs/plans/replanning-possible-diffs/experimets/results/2026-10-20/BPE-NO-MATCH-COPY-01/B/code-doc.json), [A/en-ru](https://github.com/lubochka/llm_mvp_core/blob/4f35cb71b3db482bfe7ebe611c652c78d89d5db1/docs/plans/replanning-possible-diffs/experimets/results/2026-10-20/BPE-NO-MATCH-COPY-01/A/en-ru.json), [B/en-ru](https://github.com/lubochka/llm_mvp_core/blob/4f35cb71b3db482bfe7ebe611c652c78d89d5db1/docs/plans/replanning-possible-diffs/experimets/results/2026-10-20/BPE-NO-MATCH-COPY-01/B/en-ru.json), [the report with the limitations](../experimets/results/2026-10-20/BPE-NO-MATCH-COPY-01/report.md).

| Indicator | C# / documentation | EN→RU |
|---|---:|---:|
| Bytes allocated per Train: A → B | 3 904 664 → 1 126 744 | 2 892 824 → 893 656 |
| Saving | 2 777 920 bytes, 71.1% | 1 999 168 bytes, 69.1% |
| Mean number of EXAM tokens: before → after | 43 → 21.75 in both arms | 48 → 21.75 in both arms |
| Learned vocabulary / merges | 256/0 → 320/64 | 256/0 → 320/64 |
| Exact restoration of EXAM | 4/4 before and after | 4/4 before and after |
| CPU: A → B | 31.25 → 46.875 ms | 46.875 → 46.875 ms |
| Pieces without the pair in B | 41 152 of 42 432 | 28 424 of 30 144 |

The hash of the final state coincided between A and B inside each topic. The success refers to the memory allocations during the training; a growth of the accuracy is not needed for this. The growth of CPU on the first topic is shown alongside. The time and the memory peak of one process are observations without a proven causality: there was one A→B, without a permutation of the order. The zero A counters mean that there is no additional B instrumentation, not that there are no copies in A. Do not average the two domains into one training set.

## Points of the transfer and the exact algorithm

The path of the training: [`BpeTokenizer.Train`](https://github.com/lubochka/llm_mvp_core/blob/4f35cb71b3db482bfe7ebe611c652c78d89d5db1/01.Tokenizer/BpeTokenizer.cs#L42) → `CountPairs` → `MergeAll` → [`MergeChunk`](https://github.com/lubochka/llm_mvp_core/blob/4f35cb71b3db482bfe7ebe611c652c78d89d5db1/01.Tokenizer/BpeTokenizer.cs#L548). The product consumer is [`KnnLogicalUnit<TInput,TOutput>.Train`](https://github.com/lubochka/llm_mvp_core/blob/4f35cb71b3db482bfe7ebe611c652c78d89d5db1/21.AgentInfrastructure/Logical/KnnLogicalUnit.cs#L136): it trains BPE on the texts of the lessons, then builds the vectors for HNSW with this tokenizer. The change takes part in the training directly.

The only product file of the first edit: `01.Tokenizer/BpeTokenizer.cs`. Change only the body of `MergeChunk`:

1. Start the pass without a new list. Find the first match of the chosen pair from left to right.
2. If there is no match, return the input `ids` without writing into it.
3. At the first match create `List<int>(ids.Count)`, copy the unchanged prefix, add `newToken`, continue the former left-to-right pass with a stride of two at a merge.
4. Preserve the semantics of non-overlapping merges: for four equal tokens perform two merges; for three, one, and leave the tail. Do not change the choice of the pair, the resolution of ties, the order of `_merges`, UTF-8, the vocabulary or the serialization.

Ownership: `MergeChunk` does not mutate the input under any outcome. A list without a match can be the same object; the current `MergeAll`, `ApplyMerges` and `Encode` only replace the reference/read it. There is no cache between the calls. Do not replace `TensorStorage`, KNN, HNSW, the numeric vectors or the learning policy for the sake of this optimization. If during the transfer a new caller is found that mutates the returned list on the assumption of a separate copy, first record this caller and correct its ownership; do not hide the difference by rewriting the expected answers.

## The set and the saved result for the test

Create two immutable fixture files **during the implementation**: `Tests/Fixtures/ExperimentFixes/v1/BpeNoMatchCopy01/code-doc.json` and `en-ru.json`. Transfer from the corresponding raw A only `train_strings`, `corpus_repeat_count`, `train_sha256`, `exam_strings`, `before`, `after`, `state_before_sha256`, `state_after_sha256`, `target_vocabulary` and a link to the source. Do not generate the values anew. The assembly of the corpus: the exact strings ×8 and LF from the original raw; check the UTF-8 SHA256 before Train.

| Topic | SHA256 TRAIN | SHA256 of the state after |
|---|---|---|
| code-doc | `4525d08f34536fa86c97f0123ad1140585838496afba4f4a483bede8a863bccb` | `9910827ac8c1eb65e75081fcb593115328ad44b092bc22dd2e5ff87779d5b9d8` |
| en-ru | `a6774ee12d42c83fe1f40275184dea9c7d224df7c333e804784b3bc030cdde9a` | `4b35570ece5bde6ad5461928a7fbe4e078ded7a2d0eaa836bd2490a352b16824` |

The minimal training transition for one topic: a new BPE → `Train("",256)` → four BEFORE-readout → `Train(corpus,320)` → four AFTER-readout. One readout means one Encode and one Decode. Per topic: eight readout and two Train, one of them substantive. For both topics: 4 Train, 16 Encode and 16 Decode. The assembly of the corpus is `string.Join("\n", trainStrings repeated eight times)`, without a final LF; the lengths 2303/2615 UTF-8 bytes and the SHA are reconciled with raw. Never add EXAM into TRAIN; the row of repetitions is a separate, explicitly designated control of the composition, not a proof of a far generalization. Check every array of token IDs, `ComputeStateSha256()`, 64 merges, the exact Decode. The base model, LoRA, SFT and DPO are not needed in this test: the learning mechanism is BPE.

The tokenizer saved after Train is needed as an independent golden and for the reload; the test of the change of Train itself must not start from an already trained tokenizer, otherwise the changed learning writer will not be executed. This is a justified exception from the reuse of a trained start. Do not overwrite the historical results.

## Tests and possible failures

Below is a plan of future tests, not a claim that they are already written or that the current test set fails. In this session build/test were not launched.

| File / test | What to check or change during the transfer |
|---|---|
| New `Tests/TokenizerLearningTransferTests.cs`, `BpeNoMatchCopy_PreservesBothLearningTransitions` | Two `[Theory]` cases by separate fixtures; BEFORE/AFTER, the exact IDs/Decode and the canonical hash from the table. It calls the real Tokenizer project, without a linked copy of the file as the main tested path. |
| The same file, `BpeNoMatchCopy_PreservesPrefixOverlapAndUnmatchedTail` | Through the real Train/Encode on small strings confirm the first match after a prefix, the absence of the pair, the pair at the beginning/end, odd repetitions and Unicode. Record the results from an independent manual analysis/from the historical A, do not compute them by the new MergeChunk. |
| The same file, `BpeNoMatchCopy_DoesNotMutatePriorEncodedResults` | On **the same instance** of the tokenizer encode a string and save the returned List and its copy; perform other Encode calls, check that the first result is unchanged. Then change one element of the public returned List and Encode the original string again: the new IDs must coincide with golden, not with the changed list. This is a check of the independence of the public results; do not declare it a direct check of the identity of the private MergeChunk List. An isolated other tokenizer is not sufficient for a check of aliasing. |
| `Tests/TokenizerTests.cs`, `SaveAndStateFingerprintShareCanonicalCompleteSerialization`, `SaveLoad_PreservesVocab` | Preserve the strict checks of canonical bytes, SHA and reload. A mismatch after the edit is an error of the product, not a reason to update golden. |
| `Tests/TokenizerEdgeCaseTests.cs`, `Encode_LongerTextAfterTraining_ProducesFewerTokensThanBytes`, `SaveLoad_EncodesIdenticallyAfterReload` | Preserve the checks of the real training and of the reload; add the exact fixtures only into the new file, do not replace the old scenarios. |
| `Tests/KnnLogicalUnitTests.cs`, `KnnLogicalUnit_TrainsWithBpeAndHnswThenPredictsNearestOutput` | Leave it as a check of the real downstream Train and Unit. Do not declare its one exact-query an independent quality on EXAM. |

Set up the resource measurement of the acceptance **in a separately assigned implementation** in the new `Tests.Support/BpeNoMatchCopy01/Runner.csproj` and `Tests.Support/BpeNoMatchCopy01/Program.cs`. This is a clarification of future paths: existing files or experiments are not moved. The former planned address inside project 35 is not used, because the SDK glob of the parent `35.ExperimentsV2/ExperimentsV2.csproj` would include the new Program and the baseline sources into another assembly. [The common prerequisite, 02§10](02-learning-state-and-fixtures.md#native-build-prerequisite) excludes only the archived Rp01Micro, therefore the new runner should not be placed under project 35 and Remove should not be extended to it. The new short path is outside projects 35 and Tests; the product Theory stays in `Tests/TokenizerLearningTransferTests.cs`.

The two future projects have `TargetFramework=net9.0`, `ImplicitUsings=enable`, `Nullable=enable` and `EnableDefaultCompileItems=false`. Their exact composition:

| Future file | Composition of the assembly |
|---|---|
| `Tests.Support/BpeNoMatchCopy01/Runner.csproj` | `OutputType=Exe`, `AssemblyName=Xiigen.Fbe.BpeNoMatchCopy01.Runner`; a single `Compile Include="Program.cs"`; `ProjectReference Include="../../01.Tokenizer/Tokenizer.csproj"` for B and `ProjectReference Include="Baseline/BpeNoMatchCopyBaseline.csproj"` for A |
| `Tests.Support/BpeNoMatchCopy01/Baseline/BpeNoMatchCopyBaseline.csproj` | `OutputType=Library`, `AssemblyName=Xiigen.Fbe.BpeNoMatchCopy01.Baseline`; exactly `Compile Include="BpeTokenizer.cs"` and `Compile Include="RegexSplitter.cs"`; no ProjectReference to project 35 or to the native Tokenizer |
| `Tests.Support/BpeNoMatchCopy01/Baseline/BpeTokenizer.cs`, `RegexSplitter.cs` | The original texts of both files from `01.Tokenizer/` at `4f35cb71b3db482bfe7ebe611c652c78d89d5db1`, with a single replacement, of `namespace Tokenizer;` by `namespace Xiigen.Fbe.BpeNoMatchCopy01.Baseline;`; the algorithms, using, serialization, Train and MergeChunk are not rewritten |

`RegexSplitter` is mandatory: the original BPE calls it in [Train/Encode:53,76](https://github.com/lubochka/llm_mvp_core/blob/7eab1172bb3787eed9c1d966931a856df95f4976/01.Tokenizer/BpeTokenizer.cs#L53-L76), and [the separate RegexSplitter](https://github.com/lubochka/llm_mvp_core/blob/4f35cb71b3db482bfe7ebe611c652c78d89d5db1/01.Tokenizer/RegexSplitter.cs) belongs to the same namespace. Its absence in the baseline assembly or the use of the current changed copy would be another baseline. The check of the text diff of every baseline source admits only the assigned namespace replacement. Save the source commit, the original file SHA-256/Git blob, the namespace transformation and a separate SHA-256 of the actual compiled source bytes; these two groups of hashes must not be declared the same. Write the manifest into `Tests.Support/BpeNoMatchCopy01/Baseline/source-manifest.json` before the launch and copy the link/hash into the resource receipts.

The runner chooses A/B only by `--arm`; B creates the real `Tokenizer.BpeTokenizer`, A creates `Xiigen.Fbe.BpeNoMatchCopy01.Baseline.BpeTokenizer`. Do not refer to the baseline from Tests/35 and do not add a recursive `Compile Include`; the runner does not compile the Baseline files again. Before the first Train in each of the four processes already assigned record AssemblyName/Location/SHA256 of the chosen type, the SHA of the source-manifest and of the current product commit. For B the library `Tokenizer` is expected; for A, `Xiigen.Fbe.BpeNoMatchCopy01.Baseline`. This check uses the same process, it does not add a readout or a training.

After the creation of the future projects and before the four processes make only an evaluation of their composition, without targets/restore:

```powershell
dotnet msbuild Tests.Support/BpeNoMatchCopy01/Runner.csproj -nologo -p:Configuration=Release -getProperty:AssemblyName -getItem:Compile,ProjectReference
dotnet msbuild Tests.Support/BpeNoMatchCopy01/Baseline/BpeNoMatchCopyBaseline.csproj -nologo -p:Configuration=Release -getProperty:AssemblyName -getItem:Compile,ProjectReference
```

Save the outputs as `artifacts/fbe/FIX-BPE/attempt-0001/build/bpe-runner-items.json` and `bpe-baseline-items.json`, CreateNew. Require exactly the assigned direct Compile and ProjectReference, do not include generated targets. Do not launch a separate build/Train for the sake of this check: `dotnet run` below will build its assigned host. The common Tests prerequisite by document 02 applies to the separate Tests command, it does not turn these resource processes into a new launch of project 35. All the listed files **are planned**, the runner is not created now and the commands were not executed. The arguments of the runner are fixed: `--arm A|B --domain code-doc|en-ru --fixture <one of the two assigned fixtures> --out <the assigned directory of the arm>`.



**The summary budget of the transfer.** The 4 Train / 16 Encode / 16 Decode stated above refer only to the two product Theory cases. Each of the four resource A/B×domain processes performs the same minimal transition: one empty Train256 and one substantive Train320, four before and four after readout. The resource part adds 8 Train (4 empty + 4 substantive), 32 Encode and 32 Decode. Together the main product+resource checks: **12 Train (6 empty + 6 substantive), 48 Encode and 48 Decode**. These are six substantive trainings of BPE, not twelve neural launches. The corpora/number of merges are not extended; the resource processes do not repeat the work of each other. The Malformed/alias/small chunk companions and the existing regression suite have separate test receipts and are not presented as a part of this training A/B. The Save/load checks use the state already obtained: a repeated Train for the sake of a restoration is forbidden. If a concrete test method requires additional calls, their count is stated before the launch; they are not hidden inside the 48 readout.

After the implementation launch exactly four separate processes in the order A/code-doc, B/code-doc, A/en-ru, B/en-ru with the same `Release` and runtime. Measure only the substantive Train, save the allocated bytes and the full learning readouts. The root of the result is strictly `artifacts/fbe/FIX-BPE/attempt-0001/resources/`; the four directories of the arms below are assigned beforehand. CreateNew without an autosuffix: if the directory of the corresponding arm already exists, read its result and the original handle, do not launch again, do not delete and do not choose attempt-0002. Do not launch the old consumed experiment. The fully assigned future commands from the root of the repository:

```powershell
dotnet run --project Tests.Support/BpeNoMatchCopy01/Runner.csproj -c Release -- --arm A --domain code-doc --fixture Tests/Fixtures/ExperimentFixes/v1/BpeNoMatchCopy01/code-doc.json --out artifacts/fbe/FIX-BPE/attempt-0001/resources/code-doc/A
dotnet run --project Tests.Support/BpeNoMatchCopy01/Runner.csproj -c Release -- --arm B --domain code-doc --fixture Tests/Fixtures/ExperimentFixes/v1/BpeNoMatchCopy01/code-doc.json --out artifacts/fbe/FIX-BPE/attempt-0001/resources/code-doc/B
dotnet run --project Tests.Support/BpeNoMatchCopy01/Runner.csproj -c Release -- --arm A --domain en-ru --fixture Tests/Fixtures/ExperimentFixes/v1/BpeNoMatchCopy01/en-ru.json --out artifacts/fbe/FIX-BPE/attempt-0001/resources/en-ru/A
dotnet run --project Tests.Support/BpeNoMatchCopy01/Runner.csproj -c Release -- --arm B --domain en-ru --fixture Tests/Fixtures/ExperimentFixes/v1/BpeNoMatchCopy01/en-ru.json --out artifacts/fbe/FIX-BPE/attempt-0001/resources/en-ru/B
```

This is a new check of the transfer into the real product after the implementation is assigned. Do not present a comparison of the historical Windows raw with another new runtime as a strict A/B. In the ordinary CI do not require the literal historical milliseconds/percentages. The correctness of the state and of Encode is strict; count the useful resource result by the measured direction of the change with the same data/runtime, without a requirement of a growth of the accuracy.

Diagnostics of a failure: if the IDs/hash/order of merges changed, correct MergeChunk. If the fixture hash does not match, correct the loading of bytes/LF, not the corpus. If only a time threshold fails, remove the unproven time oracle and leave the measurement in the receipt; show the original loss of time explicitly. If the test was built on a separate copy of the native file, switch precisely the checked B path to `ProjectReference`, preserving the baseline only in the comparison test bench.

Commands from the root of the repository, **after the implementation**:

```powershell
dotnet test Tests/LlmFromScratch.Tests.csproj -c Release --filter "FullyQualifiedName~TokenizerLearningTransferTests|FullyQualifiedName~TokenizerTests|FullyQualifiedName~TokenizerEdgeCaseTests|FullyQualifiedName~KnnLogicalUnitTests" --logger "trx;LogFileName=bpe-transfer.trx" --results-directory artifacts/fbe/FIX-BPE/attempt-0001/tests
```

If the tests directory already exists, first read the existing result and handle, and do not overwrite the TRX or assign another attempt. The expected result: all chosen tests passed; the training A/B data coincide in every row; every new test is really discovered by `--list-tests` after it is added. An empty list of chosen tests is an error of the assignment. Launch the full Windows/solution chain only if a concrete changed contract requires it by the common plan, not as a preliminary condition for acknowledging an already measured gain.

## Archive of the initial order

For the current acceptance the executor takes [R11 and its command](#r11-next).

> The current entry of this task to hand over (02.11.2026): read in full the card C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/12-bpe-no-match-copy.md. A fresh full reading of AGENTS/CLAUDE and of the main skill stack: C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/fixes-based-on-experiments/120-executor-context-and-test-repair-contract-2026-11-02.md, §1; additional roles and the result of their application: C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/experimets/40-effective-executor-context-2026-11-02.md, §2; the check of applicability and the analysis of failures: C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/experimets/codex-42-postmerge-executor-checks-2026-11-02.md. The short lists of skills below only supplement this entry. Only the ID/stage directly assigned by the user is executed; the old imperative "implement/launch" does not permit execution under a documentary order. The data, one factor, the model, the commands, the budget and the good/bad examples are taken from this full card; an unresolved contradiction is not resolved by fitting gold, by new training or by a foreign mechanism.
>
> Execute only the accepted plan `12-bpe-no-match-copy.md` in `codex/dpo-implementation`. Read the common contract 03, the state 02, the registry 01 and the project `docs/skills/intent-to-plan-SKILL.md`, `phase-planning-SKILL.md`, `plan-review-SKILL.md`, `generated-code-review-SKILL.md`, `test-integrity-SKILL.md`, `human-communication-GLOSSARY.md`. The model is your current default. Change only the listed product method and tests; do not delete and do not relabel the original experiments/results. Work with separate TRAIN/EXAM and two topics. The report is in Russian: the mechanism before/after, the exact data, the source, commands/exit, the useful indicator, all deteriorations, what is not proven. Any measured improvement of a useful indicator inside the training is a success on this indicator and topic; do not require a growth of the accuracy. Wait for a live process with the standard wait by its original handle; do not launch a repetition because there is no log. A direct command STOP immediately stops the work. At a direct NEXT immediately pass on a short actual status and go to the named ID; it is forbidden to continue the former experiment, to finish writing its report, to mend past tests or to launch it anew. Take the next ID only from the registry, not from an old ordinal number. DPO is not generated here; if a separate accepted task requires it, an external open Chinese model creates chosen/rejected, CODEX with `astra 6 ultracode` performs the human choice and the quality evaluation; do not ascribe such an evaluation to the current test.



## Separation from the late FIX-BW

<!-- OWNER-CONTEXT-120 --> **Self-check of the chosen section:** BPE under contract 120 at the entry of the file; the own source/caller/data/dose and the negative+positive of this row are obligatory. Do not reopen an old completed result; on a failure keep input/expected/actual/stack+SHA, do not change the oracle for the sake of green. Examples of another owner do not add checks or Train to this section.

[FIX-BW](31-bpe-weighted-chunks.md) is added, on the basis of the completed BW01, as the next ID after FIX-BPE. Its factor is the weighted representatives in Train/CountPairs/MergeAll, and here only the no-match copy in MergeChunk remains. In a separately chosen joint transfer the already accepted edit is present in the same way in both arms of the next A/B; do not glue the resource percentages together and do not replace one experiment by the other. This card's own fixtures, runner, budget and assertions are preserved. For the exact next ID use 01; this clarification does not assign a launch of BW01 or an implementation of both candidates at once.
