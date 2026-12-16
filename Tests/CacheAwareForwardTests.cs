// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Inference;
using LoRA;
using TensorCore.Core;
using TensorCore.Init;
using TensorCore.Layers;
using TrainingLoop.Optimizers;
using TransformerModel;
using TransformerModel.Caching;
using TransformerModel.Config;

namespace LlmFromScratch.Tests;

public sealed class CacheAwareForwardTests
{
    [Fact]
    public void ForwardWithCache_EmptyPrefillMatchesOrdinaryForward()
    {
        var config = TinyConfig();
        var model = new LlmModel(config);
        var tokenIds = TokenIds(1, 2, 3, 4);
        using var cache = new KvCache(config.NumLayers);

        var expected = model.Forward(tokenIds, training: false);
        var actual = model.ForwardWithCache(tokenIds, cache);

        AssertTensorClose(expected, actual);
        Assert.Equal(4, cache.GetUniformSequenceLength());
    }

    [Fact]
    public void ForwardWithCache_ChunkedGqaLogitsMatchTheSameAbsoluteFullContextPositions()
    {
        var config = TinyConfig();
        Assert.True(config.NumHeads > config.NumKvHeads);
        var model = new LlmModel(config);
        var allTokens = TokenIds(1, 2, 3, 4, 5);
        using var cache = new KvCache(config.NumLayers);

        var full = model.Forward(allTokens, training: false);
        var first = model.ForwardWithCache(TokenIds(1, 2), cache);
        var second = model.ForwardWithCache(TokenIds(3, 4), cache);
        var third = model.ForwardWithCache(TokenIds(5), cache);

        AssertLogitWindowClose(full, first, firstFullPosition: 0);
        AssertLogitWindowClose(full, second, firstFullPosition: 2);
        AssertLogitWindowClose(full, third, firstFullPosition: 4);
        Assert.Equal(5, cache.GetUniformSequenceLength());
    }

    [Fact]
    public void ForwardWithCache_VisitsLayersInOrderAndStoresUnrepeatedKvHeads()
    {
        var config = TinyConfig();
        var model = new LlmModel(config);
        var cache = new RecordingCache(config.NumLayers);

        _ = model.ForwardWithCache(TokenIds(1, 2), cache);

        Assert.Equal(Enumerable.Range(0, config.NumLayers), cache.UpdatedLayers);
        Assert.All(cache.UpdatedKeyHeadCounts, heads => Assert.Equal(config.NumKvHeads, heads));
        Assert.All(cache.UpdatedKeyShapes, shape =>
            Assert.Equal(new[] { 1, config.NumKvHeads, 2, config.HeadDim }, shape));
    }

    [Fact]
    public void ForwardWithCache_PreflightRejectionsPreserveTheExistingCache()
    {
        var config = TinyConfig(contextLength: 4);
        var model = new LlmModel(config);

        var rankCache = SeededCache(config, sequenceLength: 1);
        var rankException = Assert.Throws<ArgumentException>(() =>
            model.ForwardWithCache(new Tensor(new float[1], new TensorShape(1, 1, 1)), rankCache));
        Assert.Equal("LLM_KV_TOKEN_IDS_RANK_INVALID", rankException.Message);
        AssertCacheUnchanged(rankCache, 1);

        var layerCountCache = new RecordingCache(layerCount: config.NumLayers - 1);
        var layerCountException = Assert.Throws<InvalidOperationException>(() =>
            model.ForwardWithCache(TokenIds(1), layerCountCache));
        Assert.Equal("LLM_KV_CACHE_LAYER_COUNT_MISMATCH", layerCountException.Message);
        AssertCacheUnchanged(layerCountCache, 0);

        var skewedCache = new RecordingCache(config.NumLayers);
        skewedCache.SeedLayer(0, sequenceLength: 1, config);
        var skewedException = Assert.Throws<InvalidOperationException>(() =>
            model.ForwardWithCache(TokenIds(1), skewedCache));
        Assert.Equal("TEST_CACHE_SKEWED", skewedException.Message);
        Assert.Equal(new[] { 1, 0 }, skewedCache.SequenceLengths);
        Assert.Equal(0, skewedCache.UpdateCount);
        Assert.Equal(0, skewedCache.ClearCount);

        var overflowCache = SeededCache(config, sequenceLength: config.ContextLen);
        var overflowException = Assert.Throws<InvalidOperationException>(() =>
            model.ForwardWithCache(TokenIds(1), overflowCache));
        Assert.Equal("LLM_KV_CONTEXT_LENGTH_EXCEEDED", overflowException.Message);
        AssertCacheUnchanged(overflowCache, config.ContextLen);

        var preCancelledCache = SeededCache(config, sequenceLength: 1);
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();
        Assert.Throws<OperationCanceledException>(() =>
            model.ForwardWithCache(TokenIds(1), preCancelledCache, cancellation.Token));
        AssertCacheUnchanged(preCancelledCache, 1);

        var nullTokenCache = SeededCache(config, sequenceLength: 1);
        Assert.Throws<ArgumentNullException>(() => model.ForwardWithCache(null!, nullTokenCache));
        AssertCacheUnchanged(nullTokenCache, 1);
    }

    [Fact]
    public void ForwardWithCache_CancellationAfterFirstOrLastUpdateClearsEveryLayer()
    {
        var config = TinyConfig();
        var model = new LlmModel(config);

        using (var cancellation = new CancellationTokenSource())
        {
            var cache = new RecordingCache(config.NumLayers, cancellation, cancelAfterUpdate: 1);
            Assert.Throws<OperationCanceledException>(() =>
                model.ForwardWithCache(TokenIds(1), cache, cancellation.Token));
            AssertCacheWasCleared(cache);
        }

        using (var cancellation = new CancellationTokenSource())
        {
            var cache = new RecordingCache(
                config.NumLayers,
                cancellation,
                cancelAfterUpdate: config.NumLayers);
            Assert.Throws<OperationCanceledException>(() =>
                model.ForwardWithCache(TokenIds(1), cache, cancellation.Token));
            AssertCacheWasCleared(cache);
        }
    }

    [Fact]
    public void ForwardWithCache_UpdateFailureClearsAndPreservesTheOperationException()
    {
        var config = TinyConfig();
        var model = new LlmModel(config);
        var cache = new RecordingCache(config.NumLayers, throwOnUpdate: 2);

        var exception = Assert.Throws<InvalidOperationException>(() =>
            model.ForwardWithCache(TokenIds(1), cache));

        Assert.Equal("TEST_UPDATE_FAILURE", exception.Message);
        AssertCacheWasCleared(cache);
    }

    [Fact]
    public void ForwardWithCache_ClearFailureAggregatesOperationAndResetFailures()
    {
        var config = TinyConfig();
        var model = new LlmModel(config);
        var cache = new RecordingCache(config.NumLayers, throwOnUpdate: 1, throwOnClear: true);

        var exception = Assert.Throws<AggregateException>(() =>
            model.ForwardWithCache(TokenIds(1), cache));

        Assert.Contains("LLM_KV_CACHE_RESET_FAILED", exception.Message, StringComparison.Ordinal);
        Assert.Equal(2, exception.InnerExceptions.Count);
        Assert.Equal("TEST_UPDATE_FAILURE", exception.InnerExceptions[0].Message);
        Assert.Equal("TEST_CLEAR_FAILURE", exception.InnerExceptions[1].Message);
        Assert.Equal(1, cache.ClearCount);
    }

    [Fact]
    public void ForwardWithCache_FinalLengthMismatchClearsTheCache()
    {
        var config = TinyConfig();
        var model = new LlmModel(config);
        var cache = new RecordingCache(config.NumLayers) { ReportedUniformLength = 0 };

        var exception = Assert.Throws<InvalidOperationException>(() =>
            model.ForwardWithCache(TokenIds(1), cache));

        Assert.Equal("LLM_KV_CACHE_FINAL_LENGTH_MISMATCH", exception.Message);
        AssertCacheWasCleared(cache);
    }

    [Fact]
    public void Forward_DefaultLiteralRemainsTheInferenceBooleanOverload()
    {
        var model = new LlmModel(TinyConfig());
        var tokenIds = TokenIds(1, 2);

        var defaultLiteral = model.Forward(tokenIds, default);
        var inference = model.Forward(tokenIds, training: false);

        AssertTensorClose(inference, defaultLiteral);
    }

    // ── Strengthening the already existing coverage with a real trained state ─────────
    //
    // The two checks above work on a RANDOMLY created tiny model: they
    // prove the cache mechanism itself (prefilling an empty cache repeats an ordinary pass,
    // chunks repeat the same absolute positions of the full context) but say nothing
    // about preserving an already learned answer. The two checks below close
    // precisely this gap and keep TWO DIFFERENT levels of proof apart:
    //
    //   the RECEIPT level: a file of numbers is read that the experiment on cached reading
    //     of a trained state wrote to disk; the model is not called even
    //     once in the process. Such a check confirms only the saved record;
    //
    //   the REAL MODEL level: the regular trained state is restored from
    //     disk, and both product reading entries are called anew. Such a check
    //     confirms today's consumer and not a past record.
    //
    // They must not be mixed: a match of the numbers in the file does not prove that the product
    // gives the same today, and a match of the two live paths does not prove that
    // the saved receipt is honest.

    // The RECEIPT level. The numbers of both arms already written to disk by the experiment are compared.
    // The real model is not called here: zero forward passes, zero updates.
    [Fact]
    public void SavedTrainedStateReadingReceipt_FullForwardAndCachePrefillNumbersAreIdentical()
    {
        // The saved receipt of the experiment: the full numbers of all positions of both arms.
        using var receipt = JsonDocument.Parse(
            File.ReadAllBytes(TrainedStateReadingArtifact("arms-logits.json")));
        // The vocabulary width of the receipt must match the passport one: 256 candidates per position.
        Assert.Equal(TrainedStateReadingVocabularySize, receipt.RootElement.GetProperty("vocabulary_size").GetInt32());

        // The arm of the full forward pass, recorded by the experiment.
        var fullForwardRows = receipt.RootElement.GetProperty("arm_a").EnumerateArray().ToArray();
        // The arm of prefilling an empty cache, recorded by the same experiment.
        var cachePrefillRows = receipt.RootElement.GetProperty("arm_b").EnumerateArray().ToArray();
        // The experiment panel consists of exactly four rows, and there are as many of them in each arm.
        Assert.Equal(TrainedStateReadingRowIds.Length, fullForwardRows.Length);
        Assert.Equal(TrainedStateReadingRowIds.Length, cachePrefillRows.Length);

        var comparedValueCount = 0; // How many numbers were actually compared between the arms.
        var differingValueCount = 0; // How many numbers diverged by even one bit.
        foreach (var rowIdentifier in TrainedStateReadingRowIds)
        {
            // The row of each arm is looked up by its own identifier, not by its place in the file.
            var fullForwardRow = fullForwardRows.Single(row => row.GetProperty("row_id").GetString() == rowIdentifier);
            var cachePrefillRow = cachePrefillRows.Single(row => row.GetProperty("row_id").GetString() == rowIdentifier);

            // The full pass has no cache length at all: the storage took no part in this arm.
            Assert.Equal(JsonValueKind.Null, fullForwardRow.GetProperty("cache_length_before").ValueKind);
            Assert.Equal(JsonValueKind.Null, fullForwardRow.GetProperty("cache_length_after").ValueKind);
            // On the cache path the length must be zero at the start and equal to the input length at the end.
            Assert.Equal(0, cachePrefillRow.GetProperty("cache_length_before").GetInt32());
            Assert.Equal(TrainedStateReadingPromptLength, cachePrefillRow.GetProperty("cache_length_after").GetInt32());
            // The top candidate of the last position is exactly the single-character answer of the row.
            Assert.Equal(
                fullForwardRow.GetProperty("last_position_argmax").GetInt32(),
                cachePrefillRow.GetProperty("last_position_argmax").GetInt32());

            var fullForwardPositions = fullForwardRow.GetProperty("logits_by_position").EnumerateArray().ToArray();
            var cachePrefillPositions = cachePrefillRow.GetProperty("logits_by_position").EnumerateArray().ToArray();
            // The receipt has exactly as many positions as there are characters in the input of the row.
            Assert.Equal(TrainedStateReadingPromptLength, fullForwardPositions.Length);
            Assert.Equal(TrainedStateReadingPromptLength, cachePrefillPositions.Length);

            for (var position = 0; position < fullForwardPositions.Length; position++)
            {
                // The numbers of a position are carried over from the file without rounding and without recalculation.
                var fullForwardValues = fullForwardPositions[position].EnumerateArray().Select(value => value.GetSingle()).ToArray();
                var cachePrefillValues = cachePrefillPositions[position].EnumerateArray().Select(value => value.GetSingle()).ToArray();
                // All 256 candidates of the vocabulary must be present at every position.
                Assert.Equal(TrainedStateReadingVocabularySize, fullForwardValues.Length);
                Assert.Equal(TrainedStateReadingVocabularySize, cachePrefillValues.Length);
                for (var candidate = 0; candidate < fullForwardValues.Length; candidate++)
                {
                    comparedValueCount++; // One more compared number of the receipt.
                    // The comparison is bitwise: there is no tolerance and no rounding here at all.
                    if (BitConverter.SingleToInt32Bits(fullForwardValues[candidate])
                        != BitConverter.SingleToInt32Bits(cachePrefillValues[candidate]))
                        differingValueCount++;
                }
            }
        }

        // The receipt must contain exactly 21 504 numbers: 4 rows × 21 positions × 256 candidates.
        Assert.Equal(TrainedStateReadingReceiptValueCount, comparedValueCount);
        // Not a single compared number diverged: this is exactly the content of the saved receipt.
        Assert.Equal(0, differingValueCount);
    }

    // The level of the REAL MODEL. The regular trained state is restored, and both
    // product read entries are called again on the same four original prompts.
    //
    // The origin of the state being restored (it is also checked below against facts
    // and not taken on trust): four lessons of ordinary teacher training in
    // the order "first training row, second, first, second"; the step counter of the
    // optimizer 400 → 404; exactly four trainable arrays of the query and value
    // adapters of one block changed; the answer of the first training row was retained: it was
    // correct before the intervention and stayed correct after it.
    [Fact]
    public void RestoredTrainedStateOfTheReadingExperiment_EmptyCachePrefillMatchesOrdinaryForward()
    {
        // ── The origin of the state: what exactly the experiment recorded about its training ──────
        using var savedMetrics = JsonDocument.Parse(File.ReadAllBytes(TrainedStateReadingArtifact("metrics.json")));
        var savedLearning = savedMetrics.RootElement.GetProperty("learning");
        // Four lessons of ordinary teacher training; the order is fixed by the recipe.
        Assert.Equal(4, savedLearning.GetProperty("updates_applied").GetInt32());
        Assert.Equal(
            new[] { "T1", "T2", "T1", "T2" },
            savedLearning.GetProperty("order").EnumerateArray().Select(value => value.GetString()).ToArray());
        // The optimizer step counter went 400 → 404: one step per lesson.
        Assert.Equal(400, savedLearning.GetProperty("optimizer_step_before").GetInt32());
        Assert.Equal(404, savedLearning.GetProperty("optimizer_step_after").GetInt32());
        // Exactly four trainable arrays of the query and value adapters changed.
        var changedArrays = savedLearning.GetProperty("weight_deltas").EnumerateArray()
            .Where(entry => entry.GetProperty("changed").GetBoolean())
            .Select(entry => entry.GetProperty("name").GetString())
            .ToArray();
        Assert.Equal(TrainedStateReadingAdapterArrayNames, changedArrays);
        // The answer of the first training row was correct before the lessons and stayed correct after them.
        Assert.True(savedLearning.GetProperty("acquired_t1_before").GetBoolean());
        Assert.True(savedLearning.GetProperty("acquired_t1_after").GetBoolean());

        // The step counter is also read from the saved bytes of the moments of both states:
        // the initial state lies in the shared saved start, the final one lies in this attempt.
        var startOptimizerState = AdamWPortableState.FromBytes(
            File.ReadAllBytes(Path.Combine(SharedLearnedStartDirectory(), "S0.optimizer.bin")));
        var trainedOptimizerState = AdamWPortableState.FromBytes(
            File.ReadAllBytes(TrainedStateReadingArtifact("S1.optimizer.bin")));
        Assert.NotNull(startOptimizerState);
        Assert.NotNull(trainedOptimizerState);
        Assert.Equal(400, startOptimizerState!.Step);
        Assert.Equal(404, trainedOptimizerState!.Step);

        // The bytes of the trained weights themselves must be the same ones that the experiment recorded.
        var trainedWeightsPath = TrainedStateReadingArtifact("S1.weights.bin");
        Assert.Equal(
            savedLearning.GetProperty("saved_state").GetProperty("weights_sha256").GetString(),
            Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(trainedWeightsPath))).ToLowerInvariant());

        // ── Restoring the regular trained state ──────────────────────────
        // The numeric configuration is taken from the description of how the shared start was produced.
        using var generationDocument = JsonDocument.Parse(
            File.ReadAllBytes(Path.Combine(SharedLearnedStartDirectory(), "generation.json")));
        var modelBlock = generationDocument.RootElement.GetProperty("model");
        var config = new ModelConfig
        {
            VocabSize = modelBlock.GetProperty("VocabSize").GetInt32(), // Vocabulary size.
            ContextLen = modelBlock.GetProperty("ContextLen").GetInt32(), // Attention window length.
            HiddenDim = modelBlock.GetProperty("HiddenDim").GetInt32(), // Hidden layer width.
            NumLayers = modelBlock.GetProperty("NumLayers").GetInt32(), // Number of layers.
            NumHeads = modelBlock.GetProperty("NumHeads").GetInt32(), // Number of query heads.
            NumKvHeads = modelBlock.GetProperty("NumKvHeads").GetInt32(), // Number of key and value heads.
            FfnHiddenDim = modelBlock.GetProperty("FfnHiddenDim").GetInt32(), // Width of the fully connected layer.
            RopeTheta = modelBlock.GetProperty("RopeTheta").GetSingle(), // Base of the rotary positions.
            RmsNormEps = modelBlock.GetProperty("RmsNormEps").GetSingle() // Normalization smoothing.
        };

        LlmModel model; // The model is declared outside the seed block so that it lives on.
        // The frozen base is built with the same seed that the producer of the set used to build it.
        using (Initializers.UseDeterministicSeed(TrainedStateReadingBaseSeed))
            model = new LlmModel(config);
        // The query and value adapters are applied with the same seed and the same stream.
        LoraApplicator.ApplySeeded(
            model,
            new LoraConfig { Rank = 4, Alpha = 8f, Dropout = 0f, TargetModules = ["q_proj", "v_proj"] },
            TrainedStateReadingAdapterSeed,
            TrainedStateReadingAdapterStream);
        // The saved trained weights of this attempt are laid on top of the initial values.
        model.LoadCheckpoint(trainedWeightsPath);

        // Exactly the four named adapter arrays must remain trainable.
        Assert.Equal(
            TrainedStateReadingAdapterArrayNames,
            model.GetCheckpointParameterEntries()
                .Where(entry => entry.Parameter.Value.RequiresGrad)
                .Select(entry => entry.Key)
                .OrderBy(key => key, StringComparer.Ordinal)
                .ToArray());

        // The fingerprint of the restored trainable numbers must match the one recorded by the experiment:
        // this is proof that precisely the trained state is being read, not a foreign one.
        var trainableParameters = model.Parameters().Where(parameter => parameter.Value.RequiresGrad).ToArray();
        var trainableHashBeforeReading = ParametersHash(trainableParameters);
        Assert.Equal(savedLearning.GetProperty("trainable_after_sha256").GetString(), trainableHashBeforeReading);

        // ── The same four original prompts that the experiment read ──────────────────────────
        using var savedGold = JsonDocument.Parse(File.ReadAllBytes(TrainedStateReadingArtifact("gold-oracle.json")));
        var promptByRowId = savedGold.RootElement.GetProperty("rows").EnumerateArray()
            .ToDictionary(row => row.GetProperty("id").GetString()!, row => row.GetProperty("prompt").GetString()!);
        using var savedReceipt = JsonDocument.Parse(File.ReadAllBytes(TrainedStateReadingArtifact("arms-logits.json")));
        var receiptFullForwardRows = savedReceipt.RootElement.GetProperty("arm_a").EnumerateArray().ToArray();

        var comparedValueCount = 0; // How many live numbers were compared between the two paths.
        var differingValueCount = 0; // How many live numbers diverged by at least one bit.
        foreach (var rowIdentifier in TrainedStateReadingRowIds)
        {
            // The character numbers are computed from the prompt text itself: the experiment's vocabulary is byte-level.
            var tokenIdentifiers = Encoding.UTF8.GetBytes(promptByRowId[rowIdentifier]).Select(value => (int)value).ToArray();
            // The length of the experiment's prompt is 21 characters; otherwise a different input would be read.
            Assert.Equal(TrainedStateReadingPromptLength, tokenIdentifiers.Length);
            // This same input is recorded in the experiment's receipt: the live prompt and the recorded one match.
            var receiptRow = receiptFullForwardRows.Single(row => row.GetProperty("row_id").GetString() == rowIdentifier);
            Assert.Equal(
                receiptRow.GetProperty("prompt_token_ids").EnumerateArray().Select(value => value.GetInt32()).ToArray(),
                tokenIdentifiers);

            // The path without a cache: the whole prompt in one ordinary forward pass.
            var ordinaryForward = model.Forward(TokenIds(tokenIdentifiers), training: false);
            // The cache path: the same prompt in one call; the row has its own freshly created cache.
            using var cache = new KvCache(config.NumLayers);
            // The start guard: before the call the storage must be empty.
            Assert.Equal(0, cache.GetUniformSequenceLength());
            var cachePrefillForward = model.ForwardWithCache(TokenIds(tokenIdentifiers), cache);
            // The end guard: after the call the length must equal the input length, that is, 21.
            Assert.Equal(TrainedStateReadingPromptLength, cache.GetUniformSequenceLength());

            // The shapes of the outputs must match down to every single axis size.
            Assert.Equal(ordinaryForward.Shape.Dimensions, cachePrefillForward.Shape.Dimensions);
            for (var index = 0; index < ordinaryForward.Data.Length; index++)
            {
                comparedValueCount++; // One more compared live number.
                // The comparison is bitwise: retention of the already learned answer is checked without a tolerance.
                if (BitConverter.SingleToInt32Bits(ordinaryForward.Data[index])
                    != BitConverter.SingleToInt32Bits(cachePrefillForward.Data[index]))
                    differingValueCount++;
            }

            // The top candidate of the last position is the single-character answer of the row.
            var expectedAnswerTokenId = receiptRow.GetProperty("last_position_argmax").GetInt32();
            Assert.Equal(expectedAnswerTokenId, LastPositionArgmax(ordinaryForward, config.VocabSize));
            Assert.Equal(expectedAnswerTokenId, LastPositionArgmax(cachePrefillForward, config.VocabSize));
            // Retention of the first training row: its correct answer is the "plus" character, number 43.
            if (rowIdentifier == "T1")
                Assert.Equal(TrainedStateReadingPlusTokenId, expectedAnswerTokenId);

            // ── Transfer R30-C1: the same prompt in three consecutive windows ──────
            // The trained state is read not in one piece but in parts, as the
            // real continuation of a conversation does: the row has its own separate empty
            // cache, the very same input is split into 7/7/7 characters, the absolute starts
            // of the windows are 0/7/14, and the storage length grows 0 → 7 → 14 → 21. Each window
            // is compared with the same piece of the ordinary pass already computed above;
            // no second ordinary pass is made for this.
            using var chunkedCache = new KvCache(config.NumLayers);
            Assert.Equal(0, chunkedCache.GetUniformSequenceLength()); // The start guard: the storage is empty.

            Tensor? lastWindow = null; // The last window: its tail gives the answer of the row.
            var consumedTokens = 0; // How many characters the previous windows have already read.
            foreach (var windowLength in TrainedStateReadingWindowLengths)
            {
                var windowTokenIdentifiers = tokenIdentifiers.Skip(consumedTokens).Take(windowLength).ToArray();
                Assert.Equal(windowLength, windowTokenIdentifiers.Length);

                var windowForward = model.ForwardWithCache(TokenIds(windowTokenIdentifiers), chunkedCache);
                // The numbers of the window must match the same piece of the ordinary pass.
                // Bitwise identity of a different order of computation is not required here;
                // the tolerance is set in advance and is not loosened on a divergence.
                AssertLogitWindowClose(ordinaryForward, windowForward, firstFullPosition: consumedTokens);

                consumedTokens += windowLength;
                // The storage length after a window equals the number of characters already read.
                Assert.Equal(consumedTokens, chunkedCache.GetUniformSequenceLength());
                lastWindow = windowForward;
            }

            // The three windows read exactly the whole prompt, no more and no less.
            Assert.Equal(TrainedStateReadingPromptLength, consumedTokens);
            // The answer read in parts matched the answer read in one piece and the one recorded in the receipt.
            Assert.Equal(expectedAnswerTokenId, LastPositionArgmax(lastWindow!, config.VocabSize));
        }

        // Exactly as many live numbers were compared as the experiment's receipt contains.
        Assert.Equal(TrainedStateReadingReceiptValueCount, comparedValueCount);
        // Not a single live number of the two paths diverged on the restored trained state.
        Assert.Equal(0, differingValueCount);
        // Reading does not change the trained state: there are zero additional updates here.
        Assert.Equal(trainableHashBeforeReading, ParametersHash(trainableParameters));
    }

    // Identifiers of the four rows of the experiment's panel on cached reading of the trained state.
    private static readonly string[] TrainedStateReadingRowIds = ["T1", "T2", "E1", "E2"];

    // Names of the four trainable arrays of the query and value adapters of one block.
    private static readonly string[] TrainedStateReadingAdapterArrayNames =
    [
        "lora.block_0000.q_proj.lora_a",
        "lora.block_0000.q_proj.lora_b",
        "lora.block_0000.v_proj.lora_a",
        "lora.block_0000.v_proj.lora_b"
    ];

    // Three consecutive reading windows of one prompt: 7 + 7 + 7 characters give 21 in total.
    private static readonly int[] TrainedStateReadingWindowLengths = [7, 7, 7];

    private const int TrainedStateReadingPromptLength = 21; // Length of each prompt of the experiment in characters.
    private const int TrainedStateReadingVocabularySize = 256; // Width of the experiment's vocabulary.
    private const int TrainedStateReadingReceiptValueCount = 21_504; // 4 rows × 21 positions × 256 candidates.
    private const int TrainedStateReadingPlusTokenId = 43; // Number of the "plus" character in the byte-level vocabulary.
    private const ulong TrainedStateReadingBaseSeed = 62001UL; // Seed of the frozen base of the set.
    private const ulong TrainedStateReadingAdapterSeed = 62002UL; // Seed of the adapters of the set.
    private const string TrainedStateReadingAdapterStream = "rms-row-reduce-probe-v1"; // Random number stream of the adapters.

    // Path to the saved evidence of the experiment attempt on cached reading of the trained state.
    private static string TrainedStateReadingArtifact(string fileName) => Path.Combine(
        FindRepositoryRoot(), "experiments-v2", "RP01-MICRO", "P0901", "results", "attempt-0001", fileName);

    // Path to the shared saved trained start from which the experiment began its four lessons.
    private static string SharedLearnedStartDirectory() => Path.Combine(
        FindRepositoryRoot(), "experiments-v2", "RP01-MICRO", "_shared-learned-starts", "h64-rms-row", "v1");

    // Climbs from the build folder to the repository root so that the paths do not depend on the launch location.
    private static string FindRepositoryRoot()
    {
        var current = new DirectoryInfo(AppContext.BaseDirectory);
        while (current is not null)
        {
            if (File.Exists(Path.Combine(current.FullName, "LlmFromScratch.sln")))
                return current.FullName;

            current = current.Parent;
        }

        throw new DirectoryNotFoundException("CACHE_AWARE_FORWARD_TESTS_REPOSITORY_ROOT_NOT_FOUND");
    }

    // Number of the most probable candidate at the last position of the output: this is the answer of the row.
    private static int LastPositionArgmax(Tensor output, int vocabularySize)
    {
        var offset = output.Data.Length - vocabularySize; // Offset of the last position in the flat numbers.
        var best = 0; // Number of the most probable candidate.
        for (var candidate = 1; candidate < vocabularySize; candidate++)
            if (output.Data[offset + candidate] > output.Data[offset + best]) best = candidate;
        return best;
    }

    // Fingerprint of the set of trainable arrays: the shapes and all the numbers in the declared order.
    // It repeats exactly the method by which the experiment recorded its fingerprint of the trained numbers.
    private static string ParametersHash(IEnumerable<Parameter> parameters)
    {
        using var stream = new MemoryStream(); // Buffer for the shapes and the numbers.
        using var writer = new BinaryWriter(stream, Encoding.UTF8, leaveOpen: true); // Binary write without conversions.
        foreach (var parameter in parameters)
        {
            writer.Write(parameter.Value.Shape.Rank); // Number of axes of the array.
            foreach (var dimension in parameter.Value.Shape.Dimensions) writer.Write(dimension); // Length of each axis.
            foreach (var value in parameter.Value.Data) writer.Write(value); // All the numbers of the array.
        }

        writer.Flush(); // The buffer is flushed to the end before the fingerprint is taken.
        return Convert.ToHexString(SHA256.HashData(stream.ToArray())).ToLowerInvariant();
    }

    private static ModelConfig TinyConfig(int contextLength = 8) => new()
    {
        VocabSize = 32,
        ContextLen = contextLength,
        HiddenDim = 16,
        NumLayers = 2,
        NumHeads = 4,
        NumKvHeads = 2,
        FfnHiddenDim = 32
    };

    private static Tensor TokenIds(params int[] values) =>
        new(values.Select(value => (float)value).ToArray(), new TensorShape(1, values.Length));

    private static RecordingCache SeededCache(ModelConfig config, int sequenceLength)
    {
        var cache = new RecordingCache(config.NumLayers);
        for (var layer = 0; layer < config.NumLayers; layer++)
            cache.SeedLayer(layer, sequenceLength, config);
        return cache;
    }

    private static void AssertCacheUnchanged(RecordingCache cache, int expectedLength)
    {
        Assert.All(cache.SequenceLengths, length => Assert.Equal(expectedLength, length));
        Assert.Equal(0, cache.UpdateCount);
        Assert.Equal(0, cache.ClearCount);
    }

    private static void AssertCacheWasCleared(RecordingCache cache)
    {
        Assert.Equal(1, cache.ClearCount);
        Assert.All(cache.SequenceLengths, length => Assert.Equal(0, length));
    }

    private static void AssertLogitWindowClose(Tensor full, Tensor window, int firstFullPosition)
    {
        Assert.Equal(full.Shape.Dimensions[0], window.Shape.Dimensions[0]);
        Assert.Equal(full.Shape.Dimensions[2], window.Shape.Dimensions[2]);
        var vocabulary = full.Shape.Dimensions[2];
        for (var position = 0; position < window.Shape.Dimensions[1]; position++)
        for (var token = 0; token < vocabulary; token++)
        {
            AssertClose(
                full.Data[((firstFullPosition + position) * vocabulary) + token],
                window.Data[(position * vocabulary) + token]);
        }
    }

    private static void AssertTensorClose(Tensor expected, Tensor actual)
    {
        Assert.Equal(expected.Shape.Dimensions, actual.Shape.Dimensions);
        for (var index = 0; index < expected.Data.Length; index++)
            AssertClose(expected.Data[index], actual.Data[index]);
    }

    private static void AssertClose(float expected, float actual)
    {
        const float tolerance = 2e-5f;
        Assert.True(
            MathF.Abs(expected - actual) <= tolerance,
            $"Expected {expected:R}, actual {actual:R}, tolerance {tolerance:R}.");
    }

    private sealed class RecordingCache : ITransformerKvCache
    {
        private readonly Tensor?[] _keys;
        private readonly Tensor?[] _values;
        private readonly CancellationTokenSource? _cancellation;
        private readonly int? _cancelAfterUpdate;
        private readonly int? _throwOnUpdate;
        private readonly bool _throwOnClear;

        public RecordingCache(
            int layerCount,
            CancellationTokenSource? cancellation = null,
            int? cancelAfterUpdate = null,
            int? throwOnUpdate = null,
            bool throwOnClear = false)
        {
            _keys = new Tensor?[layerCount];
            _values = new Tensor?[layerCount];
            _cancellation = cancellation;
            _cancelAfterUpdate = cancelAfterUpdate;
            _throwOnUpdate = throwOnUpdate;
            _throwOnClear = throwOnClear;
        }

        public int LayerCount => _keys.Length;
        public int UpdateCount { get; private set; }
        public int ClearCount { get; private set; }
        public int? ReportedUniformLength { get; set; }
        public List<int> UpdatedLayers { get; } = [];
        public List<int> UpdatedKeyHeadCounts { get; } = [];
        public List<int[]> UpdatedKeyShapes { get; } = [];
        public int[] SequenceLengths => Enumerable.Range(0, LayerCount)
            .Select(GetSequenceLength)
            .ToArray();

        public int GetSequenceLength(int layer) => _keys[layer]?.Shape.Dimensions[2] ?? 0;

        public int GetUniformSequenceLength()
        {
            if (ReportedUniformLength is not null)
                return ReportedUniformLength.Value;

            var length = GetSequenceLength(0);
            for (var layer = 1; layer < LayerCount; layer++)
            {
                if (GetSequenceLength(layer) != length)
                    throw new InvalidOperationException("TEST_CACHE_SKEWED");
            }

            return length;
        }

        public (Tensor keys, Tensor values) Update(int layer, Tensor newK, Tensor newV)
        {
            UpdatedLayers.Add(layer);
            UpdatedKeyHeadCounts.Add(newK.Shape.Dimensions[1]);
            UpdatedKeyShapes.Add(newK.Shape.Dimensions.ToArray());
            UpdateCount++;

            if (_cancelAfterUpdate == UpdateCount)
                _cancellation!.Cancel();
            if (_throwOnUpdate == UpdateCount)
                throw new InvalidOperationException("TEST_UPDATE_FAILURE");

            _keys[layer] = Append(_keys[layer], newK);
            _values[layer] = Append(_values[layer], newV);
            return (Clone(_keys[layer]!), Clone(_values[layer]!));
        }

        public void Clear()
        {
            ClearCount++;
            if (_throwOnClear)
                throw new InvalidOperationException("TEST_CLEAR_FAILURE");

            Array.Clear(_keys);
            Array.Clear(_values);
        }

        public void SeedLayer(int layer, int sequenceLength, ModelConfig config)
        {
            var shape = new TensorShape(1, config.NumKvHeads, sequenceLength, config.HeadDim);
            _keys[layer] = new Tensor(new float[shape.TotalElements], shape);
            _values[layer] = new Tensor(new float[shape.TotalElements], shape);
        }

        private static Tensor Append(Tensor? existing, Tensor append)
        {
            if (existing is null)
                return Clone(append);

            var dimensions = append.Shape.Dimensions;
            Assert.Equal(existing.Shape.Dimensions[0], dimensions[0]);
            Assert.Equal(existing.Shape.Dimensions[1], dimensions[1]);
            Assert.Equal(existing.Shape.Dimensions[3], dimensions[3]);
            var existingLength = existing.Shape.Dimensions[2];
            var appendLength = dimensions[2];
            var mergedLength = checked(existingLength + appendLength);
            var shape = new TensorShape(dimensions[0], dimensions[1], mergedLength, dimensions[3]);
            var data = new float[shape.TotalElements];
            var existingBlockLength = checked(existingLength * dimensions[3]);
            var appendBlockLength = checked(appendLength * dimensions[3]);
            var mergedBlockLength = checked(mergedLength * dimensions[3]);
            for (var block = 0; block < dimensions[0] * dimensions[1]; block++)
            {
                Array.Copy(existing.Data, block * existingBlockLength, data, block * mergedBlockLength, existingBlockLength);
                Array.Copy(append.Data, block * appendBlockLength, data, (block * mergedBlockLength) + existingBlockLength, appendBlockLength);
            }

            return new Tensor(data, shape);
        }

        private static Tensor Clone(Tensor source) =>
            new(source.Data.ToArray(), new TensorShape(source.Shape.Dimensions.ToArray()));
    }
}
