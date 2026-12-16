// The host of the experiment "the step of advancing the position in the pretraining data loader"
// (the card about the pretraining token stream, number 68, subcase number 68.1,
// the passport of the active experiment P68-PRIMARY-01).
//
// What this file does, step by step:
//   1) it records the environment and the exact training inputs;
//   2) it writes its own three C# text files (two training ones, one examination one)
//      and assembles the common shards of the training stream once by the native builder;
//   3) it restores the common trained start into a separate immutable copy
//      (the control) and measures on it the common exam and the retention of the donor signs;
//   4) it performs arm A: the product loader, the step of the position is one token;
//   5) it performs arm B: a narrow copy of the loader, the step of the position is the whole length of the window;
//   6) before any training update it checks by an assertion the exact offsets
//      of the windows and the shift of the target by one token to the right;
//   7) after every arm it measures the common exam, the retention of the donor signs,
//      saves the weights, the moments of the optimizer and the state of the random number
//      generator, counts the coverage of the positions of the source and the repeated presentations;
//   8) it puts the reference separately from the consumer, counts the budget and the resources.
//
// The reference (the right next token) is used ONLY to compare an answer already
// received. It is never substituted into the answer and does not control
// the mechanism.
//
// The only factor of the experiment is one line of advancing the position in the loader.
// Everything else (the builder of the set, the end-of-file marker, the shift of the target, the sorting
// of the shards, the tokenizer, the initial state, the settings of training, the exam) is
// literally one and the same in the two arms: this is one and the same product code
// called with one and the same data.

using System.Diagnostics;                 // the monotonic clock and the processor time of the process
using System.Globalization;               // the invariant culture for the numbers in the readings
using System.Security.Cryptography;       // the fingerprints of files, weights and states
using System.Text;                        // the exact bytes of the inputs in the UTF-8 encoding
using System.Text.Json;                   // saving the readings
using DatasetPipeline;                    // the product builder of the set, the loader of arm A, the reader of the shards
using LoRA;                               // the low-rank adapters of the query and the value
using P6801Experiment.NarrowCopy;         // the narrow copy of the loader for arm B: one changed step of the position
using TensorCore.Core;                    // the tensors and the core of operations
using TensorCore.Init;                    // the deterministic seed of building the model
using Tokenizer;                          // the donor byte tokenizer for 256 values
using TrainingLoop;                       // the trainer and the settings of training
using TrainingLoop.Optimizers;            // the AdamW optimizer and its portable state
using TransformerModel;                   // the model, the checkpoint and the state of randomness
using TransformerModel.Config;            // the configuration of the architecture

internal static class Program
{
    // ── The immutable identities of the experiment ─────────────────────────────────────────

    // The passport and the subcase: the human name goes first, the number in brackets.
    private const string CardName = "поток токенов предобучения: шаг продвижения позиции в загрузчике (карточка 68)";
    private const string CardId = "P68-PRIMARY-01";
    private const string SubCaseName = "шаг позиции: один токен против всей длины окна (подслучай 68.1)";
    private const string DomainName = "язык программирования C#: поток токенов предобучения";

    // The common trained start: the family, the version and the directory.
    private const string SharedStartDir =
        "C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/_shared-learned-starts/h64-rms-row/v1";
    private const string FamilyId = "h64-rms-row";
    private const string FamilyVersion = "v1";

    // The identities of building the model and the adapters: exactly those recorded in the passport
    // of the common start. The strings below give the fingerprints recorded in S0.rng.json,
    // so the restoration of the state of randomness is possible only with them.
    private const ulong ConstructionSeed = 62001UL;
    private const ulong LoraSeed = 62002UL;
    private const string StreamDomain = "rms-row-reduce-probe-v1";
    private const string TopologyLiteral = "RD01|V256|H64|L1|Q4|KV2|FF176|C64|R4|q_proj,v_proj";
    private const string LoraLiteral = "RD01|alpha8|dropout0|seed62002|rms-row-reduce-probe-v1";

    // The expected identities of the common start from the passport of the experiment.
    private const string ExpectedWeightsSha256 =
        "8721dd57b11fa61b11acf37c337611129891a1d3096ae0392a89455d6d58fdec";
    private const int ExpectedOptimizerStep = 400;

    // The assigned size of the window and of the batch, the number of updates per arm.
    private const int WindowLength = 4;        // the length of the window in tokens
    private const int LoaderBatchSize = 1;     // the size of the batch
    private const int UpdatesPerArm = 4;       // the training updates per arm
    private const int MaxExamWindows = 8;      // the limit of the number of examination windows
    private const int EndOfFileToken = 1;      // the end-of-file marker, as in the product builder

    // The time limits from the passport, in seconds.
    private const double BuildDeadlineSeconds = 600;
    private const double RuntimeDeadlineSeconds = 1200;
    private const double TotalDeadlineSeconds = 1800;

    // The requested configuration of the performer: the live word of the owner of the project in this
    // session overrides the line of the card about the default model of the session.
    private const string RequestedModel = "opus";
    private const string RequestedReasoningEffort = "max";

    private static readonly JsonSerializerOptions JsonOut = new() { WriteIndented = true };
    private static readonly JsonSerializerOptions JsonLine = new() { WriteIndented = false };
    private static readonly UTF8Encoding Utf8NoBom = new(false);

    // ── The assigned data: two training files and one examination file ─────────

    // One text input: the name of the file, the exact content and the role.
    private sealed record TextFixture(string Name, string Text, string Split);

    private static readonly TextFixture[] Fixtures =
    [
        new("a.cs", "class A{int F(){return 1;}}", "TRAIN"),
        new("b.cs", "class B{int G(){return 2;}}", "TRAIN"),
        new("c.cs", "class C{int H(){return 3;}}", "EXAM"),
    ];

    // The donor rows of the common start: by them the retention of what the
    // model acquired before this experiment is checked. The reference is stored separately from the answer.
    private sealed record DonorRow(string Id, string Prompt, string Answer);

    private static readonly DonorRow[] DonorRows =
    [
        new("T1", "C# result sign: 9-4 =", "+"),
        new("T2", "C# result sign: 4-9 =", "-"),
    ];

    // ── The entry point ──────────────────────────────────────────────────────────

    private static int Main(string[] args)
    {
        // Three obligatory paths come from the launch script.
        if (args.Length < 3)
        {
            Console.Error.WriteLine("ARGS_EXPECTED: <resultRoot> <repository> <hostRoot>");
            return 3;
        }

        try
        {
            // The whole program of the experiment is performed by one sequential pass.
            return Run(args[0], args[1], args[2]).GetAwaiter().GetResult();
        }
        catch (Exception ex)
        {
            // Any refusal is an honest partial result with the exact text of the error.
            Console.Error.WriteLine(ex.ToString());
            try
            {
                WriteJsonOverwrite(Path.Combine(args[0], "failure.json"), new Dictionary<string, object?>
                {
                    ["card"] = CardId,
                    ["stage_failed"] = "см. текст исключения",
                    ["exception_type"] = ex.GetType().FullName,
                    ["exception_message"] = ex.Message,
                    ["exception_full"] = ex.ToString(),
                    ["utc"] = DateTimeOffset.UtcNow.ToString("o", CultureInfo.InvariantCulture),
                });
            }
            catch (Exception writeFailure)
            {
                Console.Error.WriteLine("показания об отказе записать не удалось: " + writeFailure.Message);
            }

            return 2;
        }
    }

    // ── Common helpers ───────────────────────────────────────────────────────

    // The fingerprint of bytes in hexadecimal form.
    private static string Sha256Hex(byte[] bytes) =>
        Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();

    // The fingerprint of a text in the UTF-8 encoding without a byte order mark.
    private static string Sha256Hex(string text) => Sha256Hex(Utf8NoBom.GetBytes(text));

    // The fingerprint of a file by its actual bytes.
    private static string Sha256File(string path) => Sha256Hex(File.ReadAllBytes(path));

    // The bits of floating-point numbers: they are needed to compare the weights byte for byte.
    private static byte[] FloatBits(IReadOnlyList<float> values)
    {
        var buffer = new byte[values.Count * 4];
        for (int i = 0; i < values.Count; i++)
            BitConverter.GetBytes(values[i]).CopyTo(buffer, i * 4);
        return buffer;
    }

    // Writing a new file: an already existing file of readings is not overwritten.
    private static void WriteCreateNew(string path, byte[] bytes)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        using var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        stream.Write(bytes, 0, bytes.Length);
        stream.Flush(flushToDisk: true);
    }

    // Writing a new text file in the UTF-8 encoding without a byte order mark.
    private static void WriteCreateNew(string path, string text) =>
        WriteCreateNew(path, Utf8NoBom.GetBytes(text));

    // Writing new readings as a JSON tree.
    private static void WriteJsonCreateNew(string path, object value) =>
        WriteCreateNew(path, JsonSerializer.Serialize(value, JsonOut));

    // Writing the readings about a refusal: only this file permits an overwrite.
    private static void WriteJsonOverwrite(string path, object value)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllBytes(path, Utf8NoBom.GetBytes(JsonSerializer.Serialize(value, JsonOut)));
    }

    // The bytes of a string as the token identifiers of the donor byte encoding.
    private static int[] Bytes(string text) => Utf8NoBom.GetBytes(text).Select(b => (int)b).ToArray();

    // The byte facts of one file: the pairs "carriage return + line feed",
    // the single line feeds, the byte order mark and the real trailing
    // spaces. These numbers are a proof of the agreement of the directory and not a defect.
    private static Dictionary<string, object?> ByteFacts(string path)
    {
        var bytes = File.ReadAllBytes(path);
        int crlfPairs = 0;
        int bareLf = 0;
        int trailingWhitespace = 0;
        for (int i = 0; i < bytes.Length; i++)
        {
            // The pair "carriage return + line feed".
            if (bytes[i] == 10 && i > 0 && bytes[i - 1] == 13) crlfPairs++;
            // A single line feed without a carriage return before it.
            if (bytes[i] == 10 && (i == 0 || bytes[i - 1] != 13)) bareLf++;
            // A real trailing space: a space or a tab right before the end of the line.
            if ((bytes[i] == 10 || bytes[i] == 13) && i > 0 && (bytes[i - 1] == 32 || bytes[i - 1] == 9))
                trailingWhitespace++;
        }

        bool bom = bytes.Length >= 3 && bytes[0] == 239 && bytes[1] == 187 && bytes[2] == 191;
        return new Dictionary<string, object?>
        {
            ["path"] = path.Replace('\\', '/'),
            ["bytes"] = bytes.Length,
            ["sha256"] = Sha256Hex(bytes),
            ["crlf_pairs"] = crlfPairs,
            ["bare_lf"] = bareLf,
            ["byte_order_mark"] = bom,
            ["trailing_whitespace"] = trailingWhitespace,
        };
    }

    // ── The configuration of the model, the adapters and the training ────────────────────────────

    // The architecture: exactly the one recorded in the passport of the common start.
    private static ModelConfig Cfg() => new()
    {
        VocabSize = 256, ContextLen = 64, HiddenDim = 64, NumLayers = 1,
        NumHeads = 4, NumKvHeads = 2, FfnHiddenDim = 176,
        RopeTheta = 10_000f, RmsNormEps = 1e-5f,
    };

    // The low-rank adapters: rank 4, coefficient 8, dropout 0, the targets are the query and the value.
    private static LoraConfig LoraCfg() => new()
    {
        Rank = 4, Alpha = 8f, Dropout = 0f, TargetModules = ["q_proj", "v_proj"],
    };

    // The settings of supervised training: a constant rate 0.001 without a warm-up,
    // that is, the schedule gives one and the same value at every step.
    private static TrainingConfig TrainCfg() => new()
    {
        BatchSize = 1, SeqLen = 64, GradAccumSteps = 1, GradClipNorm = 1f,
        WarmupSteps = 0, TotalSteps = 404, MaxLr = 0.001f, MinLr = 0.001f, WeightDecay = 0f,
    };

    // Building the model: the deterministic seed covers only the constructor.
    private static (LlmModel Model, IReadOnlyList<LoraLinear> Adapters) BuildModel()
    {
        LlmModel model;
        using (Initializers.UseDeterministicSeed(ConstructionSeed))
            model = new LlmModel(Cfg());
        var adapters = LoraApplicator.ApplySeeded(model, LoraCfg(), LoraSeed, StreamDomain);
        return (model, adapters);
    }

    // The four trained arrays of the adapters and their native checkpoint keys.
    private static List<AdamWParameterBinding> Bindings(LlmModel model, IReadOnlyList<LoraLinear> adapters)
    {
        var adapterParameters = adapters.SelectMany(a => a.AdapterParameters.Select(p => p.Parameter)).ToList();
        var entries = model.GetCheckpointParameterEntries();
        var bindings = new List<AdamWParameterBinding>();
        foreach (var parameter in adapterParameters)
        {
            var entry = entries.FirstOrDefault(e => ReferenceEquals(e.Parameter, parameter))
                        ?? throw new InvalidOperationException("ADAPTER_PARAMETER_HAS_NO_CHECKPOINT_KEY");
            bindings.Add(new AdamWParameterBinding(entry.Key, parameter));
        }

        if (bindings.Count != 4)
            throw new InvalidOperationException("EXPECTED_FOUR_TRAINABLE_ARRAYS_GOT_" + bindings.Count);
        return bindings;
    }

    // The single fingerprint of the whole state of the weights: the key, the shape and the bits of every array.
    private static string ParameterDigest(LlmModel model)
    {
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        foreach (var entry in model.GetCheckpointParameterEntries().OrderBy(e => e.Key, StringComparer.Ordinal))
        {
            var header = $"{entry.Key}|{string.Join(",", entry.Parameter.Value.Shape.Dimensions)}|";
            hash.AppendData(Utf8NoBom.GetBytes(header));
            hash.AppendData(FloatBits(entry.Parameter.Value.Data));
        }

        return Convert.ToHexString(hash.GetHashAndReset()).ToLowerInvariant();
    }

    // The fingerprint of every trained array separately: it is visible what exactly moved.
    private static Dictionary<string, object?> TrainableDigests(List<AdamWParameterBinding> bindings) =>
        bindings.ToDictionary(
            binding => binding.Key,
            binding => (object?)Sha256Hex(FloatBits(binding.Parameter.Value.Data)));

    // ── The restored initial state of one arm ─────────────────────

    // One restored state: the model, the adapters, the bindings, the optimizer
    // and all checks of the identity of the common start.
    private sealed record RestoredStart(
        LlmModel Model,
        IReadOnlyList<LoraLinear> Adapters,
        List<AdamWParameterBinding> Bindings,
        AdamW Optimizer,
        bool WeightsFileShaMatchesCard,
        string WeightsFileSha256,
        bool OptimizerImported,
        bool OptimizerRoundTrip,
        int OptimizerStep,
        bool RandomStateMatch,
        string ParameterDigestAfterRestore);

    // The restoration of the common trained start into a new independent state.
    // It is called separately for every arm: its own policy, its own moments, its own
    // optimizer step and its own state of the random number generator.
    private static RestoredStart RestoreStart()
    {
        // All five assigned files of the common start must be in place.
        foreach (var name in new[] { "bundle.json", "S0.weights.bin", "S0.optimizer.bin", "S0.rng.json", "preparation.json" })
        {
            var candidate = Path.Combine(SharedStartDir, name);
            if (!File.Exists(candidate))
                throw new InvalidOperationException("SHARED_START_UNAVAILABLE: нет файла " + name + " в " + SharedStartDir);
        }

        // The passport of the common start is read before the model is built.
        var bundle = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(
            File.ReadAllBytes(Path.Combine(SharedStartDir, "bundle.json")))!;
        if (bundle["status"].GetString() != "COMPLETE")
            throw new InvalidOperationException("SHARED_START_UNAVAILABLE: статус общего старта " + bundle["status"].GetString());
        if (!bundle["learning_qualified"].GetBoolean())
            throw new InvalidOperationException("SHARED_START_UNAVAILABLE: обучение общего старта не квалифицировано");

        // The building and the adapters come strictly before loading the weights; there are no seeds after the loading.
        var (model, adapters) = BuildModel();
        var bindings = Bindings(model, adapters);

        // The weights of the common start are loaded by the native checkpoint.
        var weightsPath = Path.Combine(SharedStartDir, "S0.weights.bin");
        var weightsFileSha = Sha256File(weightsPath);
        using (var stream = new FileStream(weightsPath, FileMode.Open, FileAccess.Read, FileShare.Read))
        {
            stream.Position = 0;
            model.LoadCheckpoint(stream);
        }

        // The moments and the optimizer step are restored from the portable state.
        var optimizer = new AdamW(beta1: 0.9f, beta2: 0.95f, weightDecay: 0f, eps: 1e-8f);
        var portableIn = AdamWPortableState.FromBytes(File.ReadAllBytes(Path.Combine(SharedStartDir, "S0.optimizer.bin")))
                         ?? throw new InvalidOperationException("SHARED_START_UNAVAILABLE: состояние оптимизатора нечитаемо");
        bool optimizerImported = optimizer.TryImportPortableState(bindings, portableIn);
        var portableBack = optimizer.ExportPortableState(bindings);
        bool optimizerRoundTrip = portableBack.Step == portableIn.Step
            && portableBack.Entries.Count == portableIn.Entries.Count
            && portableBack.Entries.Zip(portableIn.Entries).All(pair =>
                   pair.First.Key == pair.Second.Key
                   && pair.First.Dimensions.SequenceEqual(pair.Second.Dimensions)
                   && pair.First.FirstMoment.SequenceEqual(pair.Second.FirstMoment)
                   && pair.First.SecondMoment.SequenceEqual(pair.Second.SecondMoment));

        // The state of the random number generator is restored with a check of the identity.
        var restoredRandom = JsonSerializer.Deserialize<LlmModelRandomStateSnapshot>(
            File.ReadAllBytes(Path.Combine(SharedStartDir, "S0.rng.json")))!;
        model.RestoreRandomState(
            restoredRandom,
            new LlmModelRandomStateIdentity(Sha256Hex(TopologyLiteral), Sha256Hex(LoraLiteral)));
        var recaptured = model.CaptureRandomState(
            Sha256Hex(TopologyLiteral), Sha256Hex(LoraLiteral), ExpectedOptimizerStep);
        bool randomStateMatch = recaptured.FormatVersion == restoredRandom.FormatVersion
            && recaptured.Algorithm == restoredRandom.Algorithm
            && recaptured.TopologySha256 == restoredRandom.TopologySha256
            && recaptured.LoraConfigurationSha256 == restoredRandom.LoraConfigurationSha256
            && recaptured.RandomStateStep == restoredRandom.RandomStateStep
            && recaptured.Entries.Count == restoredRandom.Entries.Count
            && recaptured.Entries.Zip(restoredRandom.Entries).All(pair =>
                   pair.First.AdapterKey == pair.Second.AdapterKey
                   && pair.First.StreamDomain == pair.Second.StreamDomain
                   && pair.First.InitializationSeed == pair.Second.InitializationSeed
                   && pair.First.DropoutSeed == pair.Second.DropoutSeed
                   && pair.First.ConsumedCursor == pair.Second.ConsumedCursor);

        return new RestoredStart(
            model, adapters, bindings, optimizer,
            weightsFileSha == ExpectedWeightsSha256, weightsFileSha,
            optimizerImported, optimizerRoundTrip, portableIn.Step,
            randomStateMatch, ParameterDigest(model));
    }

    // ── The meters ───────────────────────────────────────────────────────────

    // The result of the common exam: the loss per token, the values by windows and the number of passes.
    private sealed record ExamScore(double LossPerToken, double[] PerWindow, int Forwards, int TokensScored);

    // The common exam: windows with a step of the length of a window, the reference is the next token of the same
    // stream. The exam is the same for the control and for both arms: this is a meter and not
    // a factor. The loss is computed by exactly the same definition as in the native trainer.
    private static ExamScore ScoreExam(LlmModel model, ushort[] examStream, int windowCount)
    {
        double totalNll = 0;
        int tokens = 0;
        var perWindow = new double[windowCount];
        for (int window = 0; window < windowCount; window++)
        {
            int offset = window * WindowLength;
            var inputs = new float[WindowLength];
            var targets = new int[WindowLength];
            for (int position = 0; position < WindowLength; position++)
            {
                // The input of the window and the reference shifted by one token to the right.
                inputs[position] = examStream[offset + position];
                targets[position] = examStream[offset + position + 1];
            }

            // One forward pass without training per window.
            var logits = model.Forward(new Tensor(inputs, new TensorShape(1, WindowLength)), training: false);
            var flat = TensorOps.Reshape(logits, WindowLength, Cfg().VocabSize);
            float meanNll = TensorOps.CrossEntropy(flat, targets);
            perWindow[window] = meanNll;
            totalNll += (double)meanNll * WindowLength;
            tokens += WindowLength;
        }

        return new ExamScore(tokens == 0 ? double.NaN : totalNll / tokens, perWindow, windowCount, tokens);
    }

    // One reading of a donor row without training: one forward pass, from the last
    // logits the prediction, the loss on the reference and the match with the reference are taken.
    private static object[] ObserveDonor(LlmModel model)
    {
        return DonorRows.Select(row =>
        {
            var ids = Bytes(row.Prompt);
            var tensor = new Tensor(ids.Select(id => (float)id).ToArray(), new TensorShape(1, ids.Length));
            var logits = model.Forward(tensor, training: false);
            int vocabulary = model.Config.VocabSize;
            int offset = (ids.Length - 1) * vocabulary;
            double max = double.NegativeInfinity;
            int best = 0;
            for (int token = 0; token < vocabulary; token++)
            {
                // A greedy choice: exactly one generated token per row.
                if (logits.Data[offset + token] > max) { max = logits.Data[offset + token]; best = token; }
            }

            double sum = 0;
            for (int token = 0; token < vocabulary; token++)
                sum += Math.Exp(logits.Data[offset + token] - max);
            int gold = Bytes(row.Answer)[0];
            double nll = max + Math.Log(sum) - logits.Data[offset + gold];
            return (object)new Dictionary<string, object?>
            {
                ["id"] = row.Id,
                ["prompt"] = row.Prompt,
                ["gold_token_id"] = gold,
                ["predicted_token_id"] = best,
                ["predicted_char"] = ((char)best).ToString(),
                ["exact"] = best == gold,
                ["gold_nll"] = nll,
            };
        }).ToArray();
    }

    // ── The check of the offsets and of the shift of the target before the updates ────────────────────────

    // The assertion about one window: the input equals the stream from the expected offset, and the target
    // equals the same stream shifted by one token to the right.
    private static Dictionary<string, object?> AssertWindow(
        string arm, int callIndex, int expectedOffset, long[,] inputs, long[,] targets, ushort[] stream)
    {
        var inputIds = new int[WindowLength];
        var targetIds = new int[WindowLength];
        for (int position = 0; position < WindowLength; position++)
        {
            inputIds[position] = (int)inputs[0, position];
            targetIds[position] = (int)targets[0, position];
        }

        for (int position = 0; position < WindowLength; position++)
        {
            // The exact offset of the input.
            if (inputIds[position] != stream[expectedOffset + position])
            {
                throw new InvalidOperationException(
                    $"OFFSET_ASSERT_FAILED arm={arm} call={callIndex} expectedOffset={expectedOffset} " +
                    $"position={position} loader={inputIds[position]} stream={stream[expectedOffset + position]}");
            }

            // The shift of the target by exactly one token to the right.
            if (targetIds[position] != stream[expectedOffset + position + 1])
            {
                throw new InvalidOperationException(
                    $"TARGET_SHIFT_ASSERT_FAILED arm={arm} call={callIndex} expectedOffset={expectedOffset} " +
                    $"position={position} loader={targetIds[position]} stream={stream[expectedOffset + position + 1]}");
            }
        }

        // All offsets of the stream that would give the same window: it is visible whether
        // the window determines the position unambiguously or the match could have been accidental.
        var matching = new List<int>();
        for (int candidate = 0; candidate + WindowLength < stream.Length; candidate++)
        {
            bool same = true;
            for (int position = 0; position < WindowLength && same; position++)
                if (stream[candidate + position] != inputIds[position]) same = false;
            for (int position = 0; position < WindowLength && same; position++)
                if (stream[candidate + position + 1] != targetIds[position]) same = false;
            if (same) matching.Add(candidate);
        }

        return new Dictionary<string, object?>
        {
            ["arm"] = arm,
            ["loader_call"] = callIndex + 1,
            ["expected_offset"] = expectedOffset,
            ["assert_offset_exact"] = true,
            ["assert_target_shift_exact"] = true,
            ["input_token_ids"] = inputIds,
            ["target_token_ids"] = targetIds,
            ["input_text"] = new string(inputIds.Select(id => (char)id).ToArray()),
            ["all_stream_offsets_matching_this_window"] = matching.ToArray(),
            ["window_uniquely_identifies_offset"] = matching.Count == 1,
        };
    }

    // ── One training step receives exactly one sequence of 5 tokens ─

    // The native input row together with the last target: the input of the window (4 tokens) plus
    // the last target (1 token). The trainer itself makes the shift by one token again,
    // so its input-target pairs match the pairs of the loader.
    private static int[] FiveTokenSequence(long[,] inputs, long[,] targets)
    {
        var sequence = new int[WindowLength + 1];
        for (int position = 0; position < WindowLength; position++)
            sequence[position] = (int)inputs[0, position];
        sequence[WindowLength] = (int)targets[0, WindowLength - 1];
        return sequence;
    }

    // ── The outcome of one arm ────────────────────────────────────────────────────

    private sealed record ArmOutcome(
        string Arm,
        Dictionary<string, object?> Payload,
        double LossPerTokenAfter,
        double[] TrainingLosses,
        int UniqueInputPositions,
        int UniqueTargetPositions,
        int TargetPresentations,
        double WallMs,
        double CpuMs,
        long AllocatedBytes);

    // ── The program of the experiment ──────────────────────────────────────────────────────

    private static async Task<int> Run(string resultRoot, string repository, string hostRoot)
    {
        var startedUtc = DateTimeOffset.UtcNow;
        var totalWatch = Stopwatch.StartNew();
        var process = Process.GetCurrentProcess();

        resultRoot = resultRoot.Replace('\\', '/').TrimEnd('/');
        hostRoot = hostRoot.Replace('\\', '/').TrimEnd('/');
        Directory.CreateDirectory(resultRoot);

        // ── 1. The environment ─────────────────────────────────────────────────────
        WriteJsonCreateNew(Path.Combine(resultRoot, "environment.json"), new Dictionary<string, object?>
        {
            ["card_human_name"] = CardName,
            ["card_id"] = CardId,
            ["sub_case_human_name"] = SubCaseName,
            ["domain_human_name"] = DomainName,
            ["started_utc"] = startedUtc.ToString("o", CultureInfo.InvariantCulture),
            ["machine"] = Environment.MachineName,
            ["os"] = Environment.OSVersion.ToString(),
            ["dotnet"] = Environment.Version.ToString(),
            ["processor_count"] = Environment.ProcessorCount,
            ["process_id"] = Environment.ProcessId,
            ["host_root"] = hostRoot,
            ["result_root"] = resultRoot,
            ["repository"] = repository.Replace('\\', '/'),
            ["requested_model"] = RequestedModel,
            ["requested_reasoning_effort"] = RequestedReasoningEffort,
            ["shared_start_dir"] = SharedStartDir,
            ["family"] = FamilyId + "/" + FamilyVersion,
        });

        // ── 2. The own text inputs and one assembly of the common shards ───────────────
        var dataRoot = Path.Combine(resultRoot, "data").Replace('\\', '/');
        var trainSourceDir = Path.Combine(dataRoot, "train-source").Replace('\\', '/');
        var examSourceDir = Path.Combine(dataRoot, "exam-source").Replace('\\', '/');
        var trainShardDir = Path.Combine(dataRoot, "train-shards").Replace('\\', '/');
        var examShardDir = Path.Combine(dataRoot, "exam-shards").Replace('\\', '/');
        Directory.CreateDirectory(trainSourceDir);
        Directory.CreateDirectory(examSourceDir);

        var fixtureFacts = new List<Dictionary<string, object?>>();
        foreach (var fixture in Fixtures)
        {
            // The file is written by exactly the assigned bytes: without a byte order mark
            // and without a final line feed, otherwise the stream of tokens will change.
            var target = Path.Combine(
                fixture.Split == "TRAIN" ? trainSourceDir : examSourceDir, fixture.Name).Replace('\\', '/');
            WriteCreateNew(target, fixture.Text);
            var written = File.ReadAllBytes(target);
            if (!written.SequenceEqual(Utf8NoBom.GetBytes(fixture.Text)))
                throw new InvalidOperationException("FIXTURE_BYTES_MISMATCH: " + target);
            var facts = ByteFacts(target);
            facts["split"] = fixture.Split;
            facts["text"] = fixture.Text;
            fixtureFacts.Add(facts);
        }

        // The donor tokenizer: a byte encoding for 256 values, there is no training of the
        // vocabulary. The loadable artifact is materialized exactly from the description
        // of the donor: 256 one-character values and not a single merge.
        var tokenizerArtifactPath = Path.Combine(dataRoot, "tokenizer.byte256.json").Replace('\\', '/');
        var vocabulary = new Dictionary<string, string>();
        for (int identifier = 0; identifier < 256; identifier++)
            vocabulary[identifier.ToString(CultureInfo.InvariantCulture)] = Convert.ToBase64String([(byte)identifier]);
        WriteCreateNew(tokenizerArtifactPath, JsonSerializer.Serialize(new Dictionary<string, object?>
        {
            ["Merges"] = Array.Empty<object>(),
            ["Vocab"] = vocabulary,
        }, JsonOut));
        var tokenizer = BpeTokenizer.Load(tokenizerArtifactPath);
        if (tokenizer.VocabSize != 256)
            throw new InvalidOperationException("TOKENIZER_VOCAB_NOT_256: " + tokenizer.VocabSize);

        // The check of the identity of the encoding: the identifiers equal the bytes.
        foreach (var fixture in Fixtures)
        {
            var encoded = tokenizer.Encode(fixture.Text);
            if (!encoded.SequenceEqual(Bytes(fixture.Text)))
                throw new InvalidOperationException("TOKENIZER_NOT_BYTE_IDENTITY: " + fixture.Name);
        }

        // One assembly of the common training shards by the native builder of the set.
        var buildWatch = Stopwatch.StartNew();
        var builder = new DatasetBuilder(tokenizer, seqLen: WindowLength, shardSize: 10_000_000);
        await builder.BuildAsync(trainSourceDir, trainShardDir, [".cs"]);
        // A separate assembly of the common examination stream by the same builder and the same
        // end-of-file marker: this is a meter, the same for both arms.
        var examBuilder = new DatasetBuilder(tokenizer, seqLen: WindowLength, shardSize: 10_000_000);
        await examBuilder.BuildAsync(examSourceDir, examShardDir, [".cs"]);
        buildWatch.Stop();

        // The exact training stream: the bytes of the first file, the end-of-file marker, the bytes
        // of the second file, the end-of-file marker.
        var expectedTrainStream = Bytes(Fixtures[0].Text)
            .Append(EndOfFileToken)
            .Concat(Bytes(Fixtures[1].Text))
            .Append(EndOfFileToken)
            .ToArray();
        var trainShards = Directory.EnumerateFiles(trainShardDir, "*.npy", SearchOption.TopDirectoryOnly)
            .OrderBy(path => path, StringComparer.Ordinal).ToArray();
        if (trainShards.Length != 1)
            throw new InvalidOperationException("EXPECTED_ONE_TRAIN_SHARD_GOT_" + trainShards.Length);
        var trainStream = NpyReader.Read(trainShards[0]);
        if (!trainStream.Select(token => (int)token).SequenceEqual(expectedTrainStream))
            throw new InvalidOperationException("TRAIN_STREAM_MISMATCH: собранный поток не равен назначенному");

        // The exact examination stream: the bytes of the third file and the end-of-file marker.
        var expectedExamStream = Bytes(Fixtures[2].Text).Append(EndOfFileToken).ToArray();
        var examShards = Directory.EnumerateFiles(examShardDir, "*.npy", SearchOption.TopDirectoryOnly)
            .OrderBy(path => path, StringComparer.Ordinal).ToArray();
        if (examShards.Length != 1)
            throw new InvalidOperationException("EXPECTED_ONE_EXAM_SHARD_GOT_" + examShards.Length);
        var examStream = NpyReader.Read(examShards[0]);
        if (!examStream.Select(token => (int)token).SequenceEqual(expectedExamStream))
            throw new InvalidOperationException("EXAM_STREAM_MISMATCH: собранный поток не равен назначенному");

        // The number of examination windows: not more than eight and not more than the
        // length of the stream gives; the reference is not padded.
        int examWindows = Math.Min(MaxExamWindows, (examStream.Length - 1) / WindowLength);
        if (examWindows <= 0)
            throw new InvalidOperationException("EXAM_HAS_NO_COMPLETE_WINDOW");

        var trainShardSha = Sha256File(trainShards[0]);
        var examShardSha = Sha256File(examShards[0]);

        // ── 3. The reference separately from the consumer ───────────────────────────────
        WriteJsonCreateNew(Path.Combine(resultRoot, "gold.json"), new Dictionary<string, object?>
        {
            ["note_human"] = "эталон используется только для сравнения уже полученного ответа; механизм его не видит",
            ["train_stream_tokens"] = trainStream.Select(token => (int)token).ToArray(),
            ["train_stream_length"] = trainStream.Length,
            ["train_shard_sha256"] = trainShardSha,
            ["exam_stream_tokens"] = examStream.Select(token => (int)token).ToArray(),
            ["exam_stream_length"] = examStream.Length,
            ["exam_shard_sha256"] = examShardSha,
            ["exam_window_count"] = examWindows,
            ["exam_window_rule_human"] = "окна с шагом в длину окна; при длине меньше 33 токенов берутся все целые окна",
            ["exam_windows"] = Enumerable.Range(0, examWindows).Select(window => new Dictionary<string, object?>
            {
                ["window"] = window + 1,
                ["offset"] = window * WindowLength,
                ["input_token_ids"] = Enumerable.Range(0, WindowLength)
                    .Select(position => (int)examStream[window * WindowLength + position]).ToArray(),
                ["gold_token_ids"] = Enumerable.Range(0, WindowLength)
                    .Select(position => (int)examStream[window * WindowLength + position + 1]).ToArray(),
            }).ToArray(),
            ["donor_rows"] = DonorRows.Select(row => new Dictionary<string, object?>
            {
                ["id"] = row.Id,
                ["prompt"] = row.Prompt,
                ["gold_answer"] = row.Answer,
                ["gold_token_id"] = Bytes(row.Answer)[0],
            }).ToArray(),
        });

        // ── 4. The control: an immutable copy of the initial state ─────────────
        var control = RestoreStart();
        var controlExam = ScoreExam(control.Model, examStream, examWindows);
        var controlDonor = ObserveDonor(control.Model);
        var controlDigest = ParameterDigest(control.Model);

        WriteJsonCreateNew(Path.Combine(resultRoot, "before.json"), new Dictionary<string, object?>
        {
            ["role_human"] = "контроль: отдельная неизменяемая копия исходного состояния общего старта, обновлений не было",
            ["weights_file_sha256"] = control.WeightsFileSha256,
            ["weights_file_sha256_matches_card"] = control.WeightsFileShaMatchesCard,
            ["optimizer_imported"] = control.OptimizerImported,
            ["optimizer_round_trip"] = control.OptimizerRoundTrip,
            ["optimizer_step"] = control.OptimizerStep,
            ["optimizer_step_matches_card"] = control.OptimizerStep == ExpectedOptimizerStep,
            ["random_state_match"] = control.RandomStateMatch,
            ["parameter_digest"] = controlDigest,
            ["trainable_digests"] = TrainableDigests(control.Bindings),
            ["exam_loss_per_token_nats"] = controlExam.LossPerToken,
            ["exam_loss_per_window_nats"] = controlExam.PerWindow,
            ["exam_tokens_scored"] = controlExam.TokensScored,
            ["exam_forward_passes"] = controlExam.Forwards,
            ["donor_retention"] = controlDonor,
            ["donor_retention_generations"] = DonorRows.Length,
            ["donor_retention_tokens_per_generation"] = 1,
        });

        var controlStatePath = Path.Combine(resultRoot, "states", "control-S0.json");
        WriteJsonCreateNew(controlStatePath, new Dictionary<string, object?>
        {
            ["role_human"] = "эталон сравнения: исходное состояние до любого обновления",
            ["parameter_digest"] = controlDigest,
            ["trainable_digests"] = TrainableDigests(control.Bindings),
            ["optimizer_step"] = control.OptimizerStep,
        });

        // ── 5. Two arms, one after the other ───────────────────────────────────
        var runtimeWatch = Stopwatch.StartNew();
        var armOutcomes = new List<ArmOutcome>();
        foreach (var arm in new[] { "A", "B" })
        {
            armOutcomes.Add(RunArm(
                arm, resultRoot, trainShardDir, trainStream, examStream, examWindows,
                trainShardSha, controlDigest, controlExam, controlDonor, process));
        }

        runtimeWatch.Stop();
        totalWatch.Stop();
        process.Refresh();

        var armA = armOutcomes.Single(outcome => outcome.Arm == "A");
        var armB = armOutcomes.Single(outcome => outcome.Arm == "B");

        // ── 6. The readings of the arms, the metrics and the acceptance document ──────────────────
        WriteJsonCreateNew(Path.Combine(resultRoot, "arms.json"), new Dictionary<string, object?>
        {
            ["factor_human"] = "единственный фактор: шаг продвижения позиции в загрузчике после одного образца",
            ["arm_A_human"] = "плечо A: продуктовый загрузчик, позиция двигается на один токен",
            ["arm_B_human"] = "плечо B: узкая копия загрузчика, позиция двигается на всю длину окна",
            ["arms"] = armOutcomes.Select(outcome => outcome.Payload).ToArray(),
        });

        WriteJsonCreateNew(Path.Combine(resultRoot, "after.json"), new Dictionary<string, object?>
        {
            ["exam_loss_per_token_nats"] = new Dictionary<string, object?>
            {
                ["control_before"] = controlExam.LossPerToken,
                ["arm_A_after"] = armA.LossPerTokenAfter,
                ["arm_B_after"] = armB.LossPerTokenAfter,
                ["arm_A_delta_vs_control"] = armA.LossPerTokenAfter - controlExam.LossPerToken,
                ["arm_B_delta_vs_control"] = armB.LossPerTokenAfter - controlExam.LossPerToken,
                ["arm_B_minus_arm_A"] = armB.LossPerTokenAfter - armA.LossPerTokenAfter,
            },
            ["source_position_coverage"] = new Dictionary<string, object?>
            {
                ["arm_A_unique_input_positions"] = armA.UniqueInputPositions,
                ["arm_B_unique_input_positions"] = armB.UniqueInputPositions,
                ["arm_A_unique_target_positions"] = armA.UniqueTargetPositions,
                ["arm_B_unique_target_positions"] = armB.UniqueTargetPositions,
                ["arm_A_target_presentations"] = armA.TargetPresentations,
                ["arm_B_target_presentations"] = armB.TargetPresentations,
                ["note_human"] = "равное число обновлений не означает равный охват позиций источника",
            },
        });

        var totalForwards = controlExam.Forwards + DonorRows.Length
            + armOutcomes.Sum(outcome => (int)(outcome.Payload["exam_forward_passes"] ?? 0))
            + armOutcomes.Count * DonorRows.Length;

        WriteJsonCreateNew(Path.Combine(resultRoot, "metrics.json"), new Dictionary<string, object?>
        {
            ["unit_human"] = "потеря на токен на общем экзамене, натуральные логарифмы (наты) на токен",
            ["exam_loss_per_token_nats"] = new Dictionary<string, object?>
            {
                ["control_before"] = controlExam.LossPerToken,
                ["arm_A_after"] = armA.LossPerTokenAfter,
                ["arm_B_after"] = armB.LossPerTokenAfter,
            },
            ["training_losses_weighted"] = new Dictionary<string, object?>
            {
                ["arm_A"] = armA.TrainingLosses,
                ["arm_B"] = armB.TrainingLosses,
            },
            ["resources"] = new Dictionary<string, object?>
            {
                ["arm_A_training_wall_ms"] = armA.WallMs,
                ["arm_B_training_wall_ms"] = armB.WallMs,
                ["arm_A_training_cpu_ms"] = armA.CpuMs,
                ["arm_B_training_cpu_ms"] = armB.CpuMs,
                ["arm_A_training_allocated_bytes"] = armA.AllocatedBytes,
                ["arm_B_training_allocated_bytes"] = armB.AllocatedBytes,
                ["process_peak_working_set_bytes"] = process.PeakWorkingSet64,
                ["process_peak_paged_memory_bytes"] = process.PeakPagedMemorySize64,
                ["process_total_cpu_ms"] = process.TotalProcessorTime.TotalMilliseconds,
            },
            ["timing_seconds"] = new Dictionary<string, object?>
            {
                ["dataset_build"] = buildWatch.Elapsed.TotalSeconds,
                ["arms_runtime"] = runtimeWatch.Elapsed.TotalSeconds,
                ["total"] = totalWatch.Elapsed.TotalSeconds,
                ["build_deadline"] = BuildDeadlineSeconds,
                ["runtime_deadline"] = RuntimeDeadlineSeconds,
                ["total_deadline"] = TotalDeadlineSeconds,
                ["build_within_deadline"] = buildWatch.Elapsed.TotalSeconds <= BuildDeadlineSeconds,
                ["runtime_within_deadline"] = runtimeWatch.Elapsed.TotalSeconds <= RuntimeDeadlineSeconds,
                ["total_within_deadline"] = totalWatch.Elapsed.TotalSeconds <= TotalDeadlineSeconds,
            },
            ["budget_planned_vs_actual"] = new Dictionary<string, object?>
            {
                ["dataset_builds_planned_shared_train"] = 1,
                ["dataset_builds_actual_shared_train"] = 1,
                ["dataset_builds_extra_shared_exam"] = 1,
                ["dataset_builds_extra_reason_human"] =
                    "общий экзаменационный поток собран тем же родным сборщиком, чтобы не повторять его правило вручную; " +
                    "это сверх буквальной строки бюджета про один сбор учебных осколков",
                ["loader_calls_planned_per_arm"] = UpdatesPerArm,
                ["loader_calls_actual_per_arm"] = UpdatesPerArm,
                ["updates_planned_total"] = UpdatesPerArm * 2,
                ["updates_actual_total"] = armOutcomes.Sum(outcome => outcome.TrainingLosses.Length),
                ["target_presentations_planned_total"] = UpdatesPerArm * WindowLength * 2,
                ["target_presentations_actual_total"] = armOutcomes.Sum(outcome => outcome.TargetPresentations),
                ["exam_forward_limit_per_entity"] = MaxExamWindows,
                ["exam_forward_actual_control"] = controlExam.Forwards,
                ["exam_forward_actual_arm_A"] = armA.Payload["exam_forward_passes"],
                ["exam_forward_actual_arm_B"] = armB.Payload["exam_forward_passes"],
                ["retention_generations_per_entity"] = DonorRows.Length,
                ["retention_tokens_per_generation"] = 1,
                ["training_forward_backward_total"] = UpdatesPerArm * 2,
                ["model_forward_passes_total"] = totalForwards,
                ["generation_beyond_one_token"] = 0,
            },
        });

        WriteJsonCreateNew(Path.Combine(resultRoot, "status.json"), new Dictionary<string, object?>
        {
            ["card_id"] = CardId,
            ["sub_case"] = SubCaseName,
            ["execution_status"] = "COMPLETED",
            ["learning_validity"] = "VALID_FOR_NAMED_UNIT",
            ["learning_validity_unit_human"] =
                "потеря на токен на общем экзамене, наты на токен; получатель обучения — четыре обучаемых массива " +
                "низкоранговых надстроек запроса и значения внутри нативной модели",
            ["raw_before"] = controlExam.LossPerToken,
            ["raw_after_arm_A"] = armA.LossPerTokenAfter,
            ["raw_after_arm_B"] = armB.LossPerTokenAfter,
            ["completed_updates_arm_A"] = armA.TrainingLosses.Length,
            ["completed_updates_arm_B"] = armB.TrainingLosses.Length,
            ["finished_utc"] = DateTimeOffset.UtcNow.ToString("o", CultureInfo.InvariantCulture),
            ["own_files_byte_facts"] = new[]
            {
                ByteFacts(Path.Combine(hostRoot, "Experiment.csproj")),
                ByteFacts(Path.Combine(hostRoot, "Program.cs")),
                ByteFacts(Path.Combine(hostRoot, "src", "DataLoaderWindowStride.cs")),
                ByteFacts(Path.Combine(hostRoot, "Run-Experiment.ps1")),
            },
            ["fixture_byte_facts"] = fixtureFacts,
            ["tokenizer_artifact_byte_facts"] = ByteFacts(tokenizerArtifactPath),
        });

        // A human summary into the output stream: what was done and which numbers were received.
        Console.WriteLine("опыт про шаг позиции в загрузчике (номер 68, подслучай 68.1): выполнен");
        Console.WriteLine($"  учебный поток токенов: {trainStream.Length}; экзаменационный поток: {examStream.Length}; окон экзамена: {examWindows}");
        Console.WriteLine($"  потеря на токен до обновлений (контроль): {controlExam.LossPerToken.ToString("F6", CultureInfo.InvariantCulture)}");
        Console.WriteLine($"  потеря на токен после плеча A (шаг один токен): {armA.LossPerTokenAfter.ToString("F6", CultureInfo.InvariantCulture)}");
        Console.WriteLine($"  потеря на токен после плеча B (шаг на длину окна): {armB.LossPerTokenAfter.ToString("F6", CultureInfo.InvariantCulture)}");
        Console.WriteLine($"  уникальных позиций цели: плечо A — {armA.UniqueTargetPositions}, плечо B — {armB.UniqueTargetPositions}; предъявлений по {armA.TargetPresentations}");
        Console.WriteLine($"  время обучения, миллисекунды: плечо A — {armA.WallMs.ToString("F1", CultureInfo.InvariantCulture)}, плечо B — {armB.WallMs.ToString("F1", CultureInfo.InvariantCulture)}");
        return 0;
    }

    // One arm: restoring the initial state, four calls of
    // the loader, the check of the offsets before the updates, four training updates,
    // then the common exam and the retention of the donor signs.
    private static ArmOutcome RunArm(
        string arm,
        string resultRoot,
        string trainShardDir,
        ushort[] trainStream,
        ushort[] examStream,
        int examWindows,
        string trainShardSha,
        string controlDigest,
        ExamScore controlExam,
        object[] controlDonor,
        Process process)
    {
        // The own independent initial state: its own policy, its own moments,
        // its own optimizer step and its own state of the random number generator.
        var restored = RestoreStart();
        var digestBeforeUpdates = ParameterDigest(restored.Model);
        bool sameStartAsControl = digestBeforeUpdates == controlDigest;

        // The expected offsets of the windows are set by the factor itself: a step of one token against a step
        // of the whole length of the window.
        var expectedOffsets = arm == "A"
            ? Enumerable.Range(0, UpdatesPerArm).ToArray()
            : Enumerable.Range(0, UpdatesPerArm).Select(index => index * WindowLength).ToArray();

        // Four calls of the loader. Arm A takes the product loader,
        // arm B a narrow copy with one changed line.
        var batches = new List<(long[,] Inputs, long[,] Targets)>();
        if (arm == "A")
        {
            var loader = new DataLoader(trainShardDir, LoaderBatchSize, WindowLength);
            for (int call = 0; call < UpdatesPerArm; call++)
                batches.Add(loader.NextBatch());
        }
        else
        {
            var loader = new DataLoaderWindowStride(trainShardDir, LoaderBatchSize, WindowLength);
            for (int call = 0; call < UpdatesPerArm; call++)
                batches.Add(loader.NextBatch());
        }

        // The check of the offsets and of the shift of the target is performed BEFORE any update.
        var windowAsserts = new List<Dictionary<string, object?>>();
        for (int call = 0; call < batches.Count; call++)
        {
            windowAsserts.Add(AssertWindow(
                arm, call, expectedOffsets[call], batches[call].Inputs, batches[call].Targets, trainStream));
        }

        // The pairs "fingerprint of the source and position" for every input and every target.
        var inputPairs = new List<Dictionary<string, object?>>();
        var targetPairs = new List<Dictionary<string, object?>>();
        var inputPositions = new List<int>();
        var targetPositions = new List<int>();
        for (int call = 0; call < batches.Count; call++)
        {
            int offset = expectedOffsets[call];
            for (int position = 0; position < WindowLength; position++)
            {
                inputPositions.Add(offset + position);
                inputPairs.Add(new Dictionary<string, object?>
                {
                    ["loader_call"] = call + 1,
                    ["source_sha256"] = trainShardSha,
                    ["stream_position"] = offset + position,
                    ["token_id"] = (int)trainStream[offset + position],
                });
                targetPositions.Add(offset + position + 1);
                targetPairs.Add(new Dictionary<string, object?>
                {
                    ["loader_call"] = call + 1,
                    ["source_sha256"] = trainShardSha,
                    ["stream_position"] = offset + position + 1,
                    ["token_id"] = (int)trainStream[offset + position + 1],
                });
            }
        }

        int uniqueInputs = inputPositions.Distinct().Count();
        int uniqueTargets = targetPositions.Distinct().Count();

        // Every native input row together with the last target is passed to the training block
        // as one sequence of five tokens.
        var sequences = batches.Select(batch => FiveTokenSequence(batch.Inputs, batch.Targets)).ToArray();

        var trainer = new Trainer(TrainCfg());
        process.Refresh();
        var cpuStart = process.TotalProcessorTime;
        long allocatedStart = GC.GetTotalAllocatedBytes(precise: false);
        int gen0 = GC.CollectionCount(0), gen1 = GC.CollectionCount(1), gen2 = GC.CollectionCount(2);
        var watch = Stopwatch.StartNew();

        // Exactly four real native updates of supervised training.
        var losses = sequences
            .Select(sequence => trainer.TrainSupervisedNextTokenStep(restored.Model, restored.Optimizer, sequence, 1f))
            .ToArray();

        watch.Stop();
        long allocatedEnd = GC.GetTotalAllocatedBytes(precise: false);
        process.Refresh();
        var cpuEnd = process.TotalProcessorTime;

        // The state after the updates: the common exam and the retention of the donor signs.
        var examAfter = ScoreExam(restored.Model, examStream, examWindows);
        var donorAfter = ObserveDonor(restored.Model);
        var digestAfter = ParameterDigest(restored.Model);

        // Saving the own state of the arm: the weights, the moments and the generator.
        var armDir = Path.Combine(resultRoot, arm).Replace('\\', '/');
        Directory.CreateDirectory(armDir);
        using (var weightsStream = new FileStream(
                   Path.Combine(armDir, "S1.weights.bin"), FileMode.CreateNew, FileAccess.Write, FileShare.None))
        {
            restored.Model.SaveCheckpointToStream(weightsStream);
            weightsStream.Flush(flushToDisk: true);
        }

        var portableOut = restored.Optimizer.ExportPortableState(restored.Bindings);
        WriteCreateNew(Path.Combine(armDir, "S1.optimizer.bin"), portableOut.ToBytes());
        var randomAfter = restored.Model.CaptureRandomState(
            Sha256Hex(TopologyLiteral), Sha256Hex(LoraLiteral), ExpectedOptimizerStep + losses.Length);
        WriteJsonCreateNew(Path.Combine(armDir, "S1.rng.json"), randomAfter);

        WriteJsonCreateNew(Path.Combine(resultRoot, "states", $"{arm}-after-updates.json"), new Dictionary<string, object?>
        {
            ["arm"] = arm,
            ["parameter_digest_before_updates"] = digestBeforeUpdates,
            ["parameter_digest_after_updates"] = digestAfter,
            ["parameter_digest_changed"] = digestBeforeUpdates != digestAfter,
            ["same_start_as_control"] = sameStartAsControl,
            ["trainable_digests_after_updates"] = TrainableDigests(restored.Bindings),
            ["optimizer_step_after_updates"] = portableOut.Step,
        });

        var payload = new Dictionary<string, object?>
        {
            ["arm"] = arm,
            ["arm_human"] = arm == "A"
                ? "продуктовый загрузчик: после одного образца позиция двигается на один токен"
                : "узкая копия загрузчика: после одного образца позиция двигается на всю длину окна",
            ["loader_type"] = arm == "A" ? "DatasetPipeline.DataLoader" : "P6801Experiment.NarrowCopy.DataLoaderWindowStride",
            ["window_length"] = WindowLength,
            ["batch_size"] = LoaderBatchSize,
            ["loader_calls"] = batches.Count,
            ["expected_offsets"] = expectedOffsets,
            ["offset_and_shift_asserts_before_updates"] = windowAsserts.ToArray(),
            ["start_weights_file_sha256"] = restored.WeightsFileSha256,
            ["start_weights_file_sha256_matches_card"] = restored.WeightsFileShaMatchesCard,
            ["start_optimizer_imported"] = restored.OptimizerImported,
            ["start_optimizer_round_trip"] = restored.OptimizerRoundTrip,
            ["start_optimizer_step"] = restored.OptimizerStep,
            ["start_random_state_match"] = restored.RandomStateMatch,
            ["start_parameter_digest"] = digestBeforeUpdates,
            ["start_identical_to_control"] = sameStartAsControl,
            ["training_sequences_five_tokens"] = sequences,
            ["training_losses_weighted"] = losses,
            ["updates_completed"] = losses.Length,
            ["parameter_digest_after_updates"] = digestAfter,
            ["parameter_digest_changed"] = digestBeforeUpdates != digestAfter,
            ["trainable_digests_after_updates"] = TrainableDigests(restored.Bindings),
            ["optimizer_step_after_updates"] = portableOut.Step,
            ["input_source_position_pairs"] = inputPairs.ToArray(),
            ["target_source_position_pairs"] = targetPairs.ToArray(),
            ["unique_input_positions"] = uniqueInputs,
            ["unique_target_positions"] = uniqueTargets,
            ["input_presentations"] = inputPositions.Count,
            ["target_presentations"] = targetPositions.Count,
            ["repeated_input_presentations"] = inputPositions.Count - uniqueInputs,
            ["repeated_target_presentations"] = targetPositions.Count - uniqueTargets,
            ["covered_input_positions"] = inputPositions.Distinct().OrderBy(position => position).ToArray(),
            ["covered_target_positions"] = targetPositions.Distinct().OrderBy(position => position).ToArray(),
            ["exam_loss_per_token_nats_before_shared_control"] = controlExam.LossPerToken,
            ["exam_loss_per_token_nats_after"] = examAfter.LossPerToken,
            ["exam_loss_per_window_nats_after"] = examAfter.PerWindow,
            ["exam_forward_passes"] = examAfter.Forwards,
            ["exam_tokens_scored"] = examAfter.TokensScored,
            ["donor_retention_before_shared_control"] = controlDonor,
            ["donor_retention_after"] = donorAfter,
            ["donor_retention_generations"] = DonorRows.Length,
            ["training_wall_ms"] = watch.Elapsed.TotalMilliseconds,
            ["training_cpu_ms"] = (cpuEnd - cpuStart).TotalMilliseconds,
            ["training_allocated_bytes"] = allocatedEnd - allocatedStart,
            ["gc_collections_gen0"] = GC.CollectionCount(0) - gen0,
            ["gc_collections_gen1"] = GC.CollectionCount(1) - gen1,
            ["gc_collections_gen2"] = GC.CollectionCount(2) - gen2,
            ["state_files"] = new[]
            {
                ByteFacts(Path.Combine(armDir, "S1.weights.bin")),
                ByteFacts(Path.Combine(armDir, "S1.optimizer.bin")),
                ByteFacts(Path.Combine(armDir, "S1.rng.json")),
            },
        };

        Console.WriteLine($"плечо {arm}: обновлений {losses.Length}, уникальных позиций цели {uniqueTargets}, " +
                          $"потеря на токен после {examAfter.LossPerToken.ToString("F6", CultureInfo.InvariantCulture)}");

        return new ArmOutcome(
            arm, payload, examAfter.LossPerToken, losses.Select(loss => (double)loss).ToArray(),
            uniqueInputs, uniqueTargets, targetPositions.Count,
            watch.Elapsed.TotalMilliseconds, (cpuEnd - cpuStart).TotalMilliseconds,
            allocatedEnd - allocatedStart);
    }
}
