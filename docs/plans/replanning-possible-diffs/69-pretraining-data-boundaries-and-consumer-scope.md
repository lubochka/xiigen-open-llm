# 69. The preparation of pretraining: document boundaries, the overlap of windows and the real consumer

16 October 2026. READ_ONLY_RESEARCH. Read are the sources and the saved illustration of the helpers; training, builds, tests, proxy and generations were not launched. Only the Markdown is changed. The original reading of the core `216a1f3d6af3f40ceef081dc168b07e4ce3934f9`; at the completion `793d7b755b23aac90445da3ac6661b1bff7e6672`. The addressed Git diff of the considered tokenizer/pipeline/trainer/runner between the SHAs is empty.

**A strong overlap of windows and an ambiguous end-of-file marker exist in the code. They deserve a check in a future pretraining, but do not explain the current RP01 yet: here is another input into training.** Separately a conditional risk of an admixture of old shard files at a repeated assembly of the set into the same catalogue is found. A fact of such an admixture in an executed experiment is not found.

## What was checked by the sources

| Property | Observation and its meaning |
|---|---|
| File boundary | [DatasetBuilder:19](C:/Projects/llm_mvp_core/02.DatasetPipeline/DatasetBuilder.cs:19), [42–49](C:/Projects/llm_mvp_core/02.DatasetPipeline/DatasetBuilder.cs:42) adds ID=1 after a file. [BpeTokenizer:37–49](C:/Projects/llm_mvp_core/01.Tokenizer/BpeTokenizer.cs:37) sets the basic byte IDs 0…255, and EosToken as the last ID of the vocabulary. ID=1 is an ordinary SOH; the last merge also does not become a special EOD only because of the name of the property. This cannot be "fixed" by a simple substitution of EosToken. |
| Training windows | [DataLoader:43–56](C:/Projects/llm_mvp_core/02.DatasetPipeline/DataLoader.cs:43) does `_pos++` after each row. Neighbouring windows of length L overlap by L−1 positions. This is an admissible sliding-window mode; the influence depends on the length of the context, the corpus and the budget. At a small number of updates it may present one section many times instead of new constructions. |
| Transition between shards | [EnsureAvailable:60–76](C:/Projects/llm_mvp_core/02.DatasetPipeline/DataLoader.cs:60) does not join the context of two shards, skips too short ones, limits the search by the number of shards and throws an error if none fits. This is **not an infinite loop**. After the last admissible shard a new traversal is possible. All final tokens of a long shard may get into the last full window; it is wrong to declare the whole tail lost. Lost are the cross-shard windows and the corresponding starting positions. |
| Saving IDs | [DatasetBuilder:48](C:/Projects/llm_mvp_core/02.DatasetPipeline/DatasetBuilder.cs:48) limits the ID to the value 65535, then writes a ushort. [NpyWriter:16](C:/Projects/llm_mvp_core/02.DatasetPipeline/NpyWriter.cs:16) and [NpyReader](C:/Projects/llm_mvp_core/02.DatasetPipeline/NpyReader.cs) save/read this type. Different IDs above 65535 irreversibly merge. For the admissible IDs of the present vocabulary of 629 this condition does not arise. |
| Order and size | [DatasetBuilder:29–65](C:/Projects/llm_mvp_core/02.DatasetPipeline/DatasetBuilder.cs:29) uses Directory.GetFiles without its own sorting, merges the documents and cuts the stream by shardSize. The field seqLen does not align the boundaries of the saved shards. Consequently, the order of the sources is able to change the neighbourhoods and the distribution of the early windows. |

An ordinary rare separator token may still be learned by the model. The absence of a special ID or of an attention reset by itself does not mean that the document boundaries are fully invisible or that training is impossible. A check of a concrete policy and ability is needed, and not only a comparison of the numbers 1 and 628.

> Note 31.10.2026 (executor). The rows of the table "Training windows" and "Transition
> between shards" above describe the code BEFORE the transfer of the result of the experiment on the step
> of advancing the position (experiment number 68) and are kept as the original wording.
> What changed in the product after the transfer:
>
> 1. The step of advancing the reading position became a configurable fourth argument
>    of the loader constructor. The default value equals the window length, that is,
>    the neighbouring windows of a batch go one after another and no longer overlap by the window length
>    minus one token. The former behaviour is available by an explicit argument
>    `positionStride: 1`, and exactly so the checks that
>    fixed the overlap of windows are now written. Therefore the phrase "after each row does
>    `_pos++`" describes no longer the default behaviour, but a special case of an explicitly
>    set step of one token.
> 2. The statement "all final tokens of a long shard may get into the last
>    full window; it is wrong to declare the whole tail lost" was true at
>    a step of one token and stopped being true by itself at a step equal to
>    the window length: the positions that are multiples of the step do not reach the tail. This is measured
>    by a check that prints the exact numbers of the unread positions. Therefore, in
>    the same piece of work, the method of ensuring availability got one
>    last window of the shard, pressed against its end with an overlap of the previous
>    window. With this repair the original statement is true again, but now it is
>    true thanks to the pressed window, and not because the tail gets into a window by itself.
>
> Where this is recorded: the transfer report and the frozen prediction are in the catalogue
> of evidence `experiments-v2/_runners/TRANSFER-DATALOADER-STRIDE-attempt-0001`;
> the passport of the experiment itself is in the catalogue `experiments-v2/RP01-MICRO/P6801/results/attempt-0001`.

## Is this code reached in training

A real chain is found: [PretrainingRunner Production:923–929](C:/Projects/llm_mvp_core/tools/PretrainingRunner/Program.cs:923) creates DataLoader, LlmModel, AdamW, Trainer; [944–959](C:/Projects/llm_mvp_core/tools/PretrainingRunner/Program.cs:944) calls Trainer.TrainAsync. [Trainer:150–165](C:/Projects/llm_mvp_core/04.TrainingLoop/Trainer.cs:150) takes NextBatch, [205–233](C:/Projects/llm_mvp_core/04.TrainingLoop/Trainer.cs:205) executes the forward, cross-entropy by targets and backward. This is pretraining; the response-masked DPO and a separate supervised input cannot be considered the same route.

At the same time an exact search of the word `DatasetBuilder` over the tracked C# gave only the declaration of the class and of its constructor. An automatic call of exactly this builder from PretrainingRunner is not found: the runner gets a ready NPY directory. This is a limitation of the trace, not a proof of the absence of an external tool. The fragment `DesignConversionDpoDatasetBuilder` with the same name is another component and is not a caller of this class.

[ValidateData:685–701](C:/Projects/llm_mvp_core/tools/PretrainingRunner/Program.cs:685) checks the presence of a regular `.npy`, creates a loader, reads the first batch and checks the range of IDs. This is not a check of the origin of all shards and not a restoration of the original IDs before the ushort clamp. If 65535 is admissible in a big vocabulary, the range check will not distinguish it from an erroneously collapsed 70000. This function is now only read, not called.

## An additional conditional risk: old shards in a new set

BuildAsync creates the catalogue and writes `shard_0000.npy`, `shard_0001.npy` and further; in the read method there is no removal of former files or an atomic replacement of the manifest. If the first set had more shards, and the next one is written into the same catalogue with a smaller number, the higher old names may remain. [DataLoader:33](C:/Projects/llm_mvp_core/02.DatasetPipeline/DataLoader.cs:33) collects all top-level `.npy` and sorts the names; a remaining shard then becomes a candidate of the next traversal.

This is a conclusion from the composition of the methods **under the condition of reusing the catalogue**, and not an observed contamination of the RP01 corpus. It may mix domains, tokenizer versions or an old split, if the external owner does not create a clean catalogue. The external data preparation and the full existing NPY set are not researched here. For a future check it is enough to match the expected list/hashes of the shards with the catalogue really passed to the loader; reproducing training for discovering an admixture is not necessary.

## What the neighbouring branches and the illustration of others say

For `DesignToCode` the addressed lines builder/loader are read. `EndOfFileToken=1`, the clamp and stride1 already exist there. In `DesignToCode`, `language_translate`, `external_domains` the corresponding old blobs are equal: builder `5e76bcbc992b240973d90b695d1664bbfd8ade22`, loader `85927cc9db7e1ed53d6a0035a8e85ccfb30be96b`. These are inherited mechanisms, **not an established loss of a fix at the transfer**. A full identity of the present loader with the old one is not claimed: the modern checks differ.

Fully read are [the conclusions of N34](<C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/replanning/possibleDifs/34-NEW-PRETRAIN-SOURCE-AND-BATCHING-GAPS-2026-10-16.md>), [the future protocol](<C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/replanning/possibleDifs/34-MICRO-PRETRAIN-DOMAIN-AB-EXPERIMENTS-2026-10-16.md>), [the proxy source](<C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/replanning/possibleDifs/34-SOURCE-ONLY-DATA-PIPELINE-PROXY.mjs>), and all fields of [the ready JSON](<C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/replanning/possibleDifs/34-SOURCE-ONLY-DATA-PIPELINE-PROXY-RESULT.json>) are analysed. The proxy was not launched. It illustrates the windows of a ready array of IDs, the arithmetic of the markers and the clamp; it does not call the real tokenizer, NPY writer/reader or the learner and does not model the EnsureAvailable transition between shards.

Its `actualUniqueInputIds=6` and `alternativeUniqueInputIds=12` are the number of different **token ID values** in a specially non-repeating sequence. This is not a universal counter of unique training positions: repeating words give an identical ID in different places. In the future the accounting of coverage requires `(source hash, token position)` and the number of presentations of a target; the diversity of the vocabulary is measured separately.

## How to specify the future causal check

The proposal remains a design, not a permission to launch. For one domain take one saved corpus/tokenizer/model state and first choose **one** factor, for example the stride. Separately compare an identical number of optimizer updates and an identical coverage of the original positions: at identical batch/seqLen both budgets usually will not coincide at the same time. Do not call these two different questions one equal budget.

For the document boundary do not change the ID, the attention reset and the loss mask at the same time without an explicit admission of a composite change. For EN→RU measure negation/role/direction on new sources; for C# — the difference of operators, conditions and the result. Keep the results by domains: for a short corpus the overlap may help, for another one — limit the coverage.

The helper's condition "no embedding gradient — the model in fact does not learn" is too broad. [The research of the detached paths](56-autograd-reachability-and-sft-caller-controls.md) separates the unavailability of a concrete parameter from the training of the other layers. A future control must confirm the change of the parameters needed exactly by its hypothesis; the absence of one gradient does not automatically zero all training. The old helper instructions about the role of the external author do not change the current instructions of the user about simulation and the present research phase.

An open primary trace: which tool actually created the NPY for the concrete positive pretraining, which tokenizer and list of shards were passed to the runner. Without this one cannot bind the found properties to the drop of RP01 or declare a future replacement of the stride a quality fix.
