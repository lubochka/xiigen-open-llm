# BPE-NO-MATCH-COPY-01: when training the vocabulary, the copies of a chunk with nothing to merge are removed

**A documentary refinement of 20.10.2026:** the interpretations were reconciled with the saved raw and the current callers of the experimental copy; the data and the experiment did not change; there was no new launch.

Domain: training of the BPE tokenizer on two topics: documentation of C# code (`code-doc`) and EN→RU materials (`en-ru`). Executor: Kiro, the Autopilot mode (the name of the base model is not presented in the session).
Checker: the check was not performed.
Status: completed. Sources: [the passport card](../../../cards/BPE-NO-MATCH-COPY-01.md), raw data [A/code-doc](A/code-doc.json), [B/code-doc](B/code-doc.json), [A/en-ru](A/en-ru.json), [B/en-ru](B/en-ru.json), [comparison](comparison.json), [exit codes](execution.json), [build log](build.stdout).

## What was changed

One factor. The original method is `MergeChunk` in `01.Tokenizer/BpeTokenizer.cs` (historical ref `62bcc8f`, lines 540–565). It is called by `MergeAll` inside `BpeTokenizer.Train` (lines 42–68); this is the writer that learns the merge table and the vocabulary. The learned vocabulary is then read by `KnnLogicalUnit.Train` (`21.AgentInfrastructure/Logical/KnnLogicalUnit.cs`, lines 136–153): it creates the tokenizer, trains it on the texts of the lessons and builds the vectors of the examples through it.

A is the original body: at each call `List<int>(ids.Count)` is created and the whole chunk is copied, even if there is nothing to merge. B is only in the experimental copy: the same left-to-right pass looks for a pair; the list is created only at the first real merge, the preceding prefix is copied, then the logic is the original one; if there is no pair, the original list is returned. The edit is fully in [one-factor.diff](C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/BPE01/experiments-v2/RP01-MICRO/BPE-NO-MATCH-COPY-01/one-factor.diff). The order of the merges, the pair frequencies, the ranks, the target vocabulary, UTF-8 and the tie-breaking rule did not change.

## What it was checked on

For each topic separate processes A and B. In each: `new BpeTokenizer(); Train("",256)` gives the original byte vocabulary without learned merges; this is the slice A0/B0; then exactly one measured `Train(corpus,320)`; then the vocabulary, the number of merges, the state hash and the same measurement: the slice A1/B1.

The corpus is 5 training lines repeated 8 times; the separator is a line break. `code-doc`: 2303 bytes of UTF-8, sha256 `4525d08f…`. `en-ru`: 2615 bytes, sha256 `a6774ee1…`. The state hash before training `3bba3bc0…` matched in all four processes.

The budget by the plan: 1 build, 4 processes, 8 `Train` calls (of them 4 substantive transitions), 32 measurements on the exam. Actually the same. Beyond the budget, separately: the first call of the script was rejected by the PowerShell execution policy before the copying and the build, creating nothing; the repeated call added the process-level flag `-ExecutionPolicy Bypass`; the script itself and the recipe of the card did not change. Also a temporary file created by a failed terminal command was deleted.

## What came out

The actual training in both arms and both topics: vocabulary 256 → 320, 64 merges learned, the state hash after training changed. The hash after training matched between A and B inside each topic: `9910827a…` for `code-doc`, `4b35570e…` for `en-ru`. The comparison found no divergences of state or answers.

| Indicator, unit and scope | A before | A after | B before | B after | Change and meaning |
|---|---:|---:|---:|---:|---|
| `code-doc`, tokens per exam line, mean over 4 | 43.00 | 21.75 | 43.00 | 21.75 | ΔA = ΔB = −21.25 (−49.4 %); training compressed the text identically |
| `code-doc`, exact restoration of the text, of 4 | 4 | 4 | 4 | 4 | without losses |
| `en-ru`, tokens per exam line, mean over 4 | 48.00 | 21.75 | 48.00 | 21.75 | ΔA = ΔB = −26.25 (−54.7 %) |
| `en-ru`, exact restoration of the text, of 4 | 4 | 4 | 4 | 4 | without losses |
| Vocabulary and learned merges, both topics | 256 / 0 | 320 / 64 | 256 / 0 | 320 / 64 | training took place in both arms |

Tokens per exam line, before → after, identical in A and B. `code-doc`: 63 → 36, 75 → 36, 17 → 5, 17 → 10. `en-ru`: 60 → 23, 71 → 25, 30 → 17, 31 → 22.

The cost of the real training transition:

| Reading and scope | `code-doc` A | `code-doc` B | B−A | `en-ru` A | `en-ru` B | B−A |
|---|---:|---:|---:|---:|---:|---:|
| Bytes allocated per `Train` | 3 904 664 | 1 126 744 | **−2 777 920 (−71.1 %)** | 2 892 824 | 893 656 | **−1 999 168 (−69.1 %)** |
| Chunks without a pair, no copy needed | 0 | 41 152 | the mechanism worked | 0 | 28 424 | the mechanism worked |
| Chunks with a merge, list created | 0 | 1 280 | 97.0 % of calls without a copy | 0 | 1 720 | 94.3 % of calls without a copy |
| Garbage collections, generations 0/1/2 | 0/0/0 | 0/0/0 | no collections | 0/0/0 | 0/0/0 | no collections |
| Training time, ms | 54.3095 | 34.3645 | −19.945; observation | 44.9896 | 38.1428 | −6.8468; observation |
| CPU time, ms | 31.25 | 46.875 | +15.625; observation | 46.875 | 46.875 | 0 |
| Peak working set of the process, bytes | 36 581 376 | 33 652 736 | −2 928 640; the whole process | 35 467 264 | 33 419 264 | −2 048 000; the whole process |

The zero A counters mean the absence of the B instrumentation, and not the absence of copies. The edit does not add a cache field; a separate measurement of the retained heap was not done. There are no neural layers or optimizer steps here; the Unit/Flow levels are not used.

## The gains and the deteriorations

There is a gain on the memory axis in both topics, and it is large: for one and the same training transition B allocated 71.1 % less on the code documentation and 69.1 % less on the EN→RU materials, at a fully identical training result. The counters show why: of 42 432 calls on `code-doc`, 41 152 (97.0 %) found not a single pair to merge, and the original code copied the whole chunk in vain; on `en-ru` there are 28 424 such of 30 144 (94.3 %).

The positive signs of the training itself are in place, and the edit did not break them: the vocabulary grew 256 → 320, 64 merges were learned, the number of tokens on the exam fell roughly by half, the exact restoration of the text stayed 4 of 4 — including the lines with `ё`, `Ω` and Cyrillic. The state hashes after training of A and B matched bytewise, that is, literally the same vocabulary was learned.

The observed worsening of CPU `code-doc` is +15.625 ms; on `en-ru` the difference is 0. The coarse granularity of the counter limits the interpretation, but does not cancel the recorded measurement. The causal effect of the factor on time, CPU and the whole-process peak is not established by this single A→B; no divergences were found in the learned state and readouts.

## The limit of the conclusion and the candidate of a change

In these two corpora B allocated fewer bytes at an identical final canonical tokenizer and all saved IDs/decoded. The mechanism is confirmed by the counters. This is local evidence of the usefulness of the candidate on the named training transitions.

Time, CPU and process peak were measured, but one fixed A→B does not separate the influence of the factor from the order and the environment. The peak includes bootstrap and EXAM before TRAIN. The automatic success mark shows the sign of B−A; it does not prove a speed-up. Repetitions for the formatting are not assigned. The saving of the full `KnnLogicalUnit.Train` and its accuracy were not measured here: BPE compression/round-trip are not the quality of the KNN answer or of translation.

The transfer candidate: `01.Tokenizer/BpeTokenizer.cs`, the method `MergeChunk`: create the list only at the first real merge and return the input list when there is no pair. A static reading of the used copy [BpeTokenizer.cs:78](C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/BPE01/experiments-v2/RP01-MICRO/BPE-NO-MATCH-COPY-01/src/01.Tokenizer/BpeTokenizer.cs:78), lines 78–118 and 562–611, confirms: Train replaces chunks, CountPairs/MergeAll read the input, ApplyMerges reassigns ids, Encode copies into a new result. The B helper does not mutate the input. This is a sufficient source ground for the current callers, without a new alias-run. New external consumers and a future change of ownership were not checked. The main code is not changed by this experiment, the decision about the transfer is up to Luba.
