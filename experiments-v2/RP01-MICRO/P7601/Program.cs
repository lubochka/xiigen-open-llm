// The host of the experiment "the boundary of an unfinished character in the UTF-8 encoding"
// (the card about the tail and the corruptions inside an answer, number 76, subcase
// number 76.1, the passport of the active experiment P76-PRIMARY-01).
//
// What this file does, step by step:
//   1) it records the environment and the fingerprints of the product sources BEFORE the first
//      call of the model;
//   2) it records the reference (the Russian labels of the sign) separately from the consumer;
//   3) it restores the common trained start (the weights, the moments of the optimizer,
//      the state of the random number generator) and reads the answers BEFORE training;
//   4) it performs exactly 400 new steps of supervised training on two training
//      rows by the schedule (T1, T2) x 200;
//   5) it saves the trained weights, the moments and the state of the generator, then reads
//      the answers AFTER training, ONE frozen result;
//   6) it checks the lock: the full output of at least one training row must
//      BEGIN with the exact Russian label; the tail above the label is recorded
//      by a separate observation and is not declared a part of the label;
//   7) it gives the first three tokens of each of the four outputs to TWO decoding
//      policies (arm A and arm B), eight decodings;
//   8) it gives four synthetic controls to the same two policies, eight
//      more decodings;
//   9) it puts together the separate axes of the measurement, the budget and the resources.
//
// The reference (the right label) is used ONLY to compare an answer already
// received. It is never substituted into the output and does not control the mechanism.
//
// The only factor of the experiment is the policy of decoding the same bytes.
// The dose of training is one, the bytes given out are the same, an arm has zero updates.

using System.Diagnostics;                 // the monotonic clock and the processor time of the process
using System.Globalization;               // the invariant culture for the numbers in the readings
using System.Security.Cryptography;       // the fingerprints of files, weights and states
using System.Text;                        // the exact bytes in the UTF-8 encoding
using System.Text.Encodings.Web;          // a human-readable record of Russian text in the readings
using System.Text.Json;                   // saving the readings
using Inference;                          // the product key-value cache
using LoRA;                               // the low-rank adapters of the query and the value
using P7601Experiment.NarrowCopy;         // the rule of arm B and the repetition of the generation that takes the tokens
using TensorCore.Core;                    // the tensors and the core of operations
using TensorCore.Init;                    // the deterministic seed of building the model
using Tokenizer;                          // the product text tokenizer and its decoder (arm A)
using TrainingLoop;                       // the trainer and the settings of training
using TrainingLoop.Optimizers;            // the AdamW optimizer and its portable state
using TrainingLoop.Schedulers;            // the schedule of the learning rate
using TransformerModel;                   // the model, the checkpoint and the state of randomness
using TransformerModel.Config;            // the configuration of the architecture

internal static class Program
{
    // ── The immutable identities of the experiment ─────────────────────────────────────────

    private const string CardName =
        "граница незавершённого знака в кодировке UTF-8: хвост и повреждения внутри ответа (карточка 76)";
    private const string CardId = "P76-PRIMARY-01";
    private const string SubCaseName =
        "обрезать только незавершённый хвост UTF-8 перед расшифровкой (подслучай 76.1)";
    private const string DomainName =
        "язык программирования C#: знак результата целочисленной разности, русская метка знака";

    private const string RequestedModel = "opus";
    private const string RequestedReasoningEffort = "max";

    // The common trained start.
    private const string SharedStartDir =
        "C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/_shared-learned-starts/h64-rms-row/v1";
    private const string FamilyId = "h64-rms-row";
    private const string FamilyVersion = "v1";

    // The identities of building the model and the adapters: exactly those that are recorded in
    // the passport of the common start. These strings give the fingerprints from S0.rng.json.
    private const ulong ConstructionSeed = 62001UL;
    private const ulong LoraSeed = 62002UL;
    private const string StreamDomain = "rms-row-reduce-probe-v1";
    private const string TopologyLiteral = "RD01|V256|H64|L1|Q4|KV2|FF176|C64|R4|q_proj,v_proj";
    private const string LoraLiteral = "RD01|alpha8|dropout0|seed62002|rms-row-reduce-probe-v1";

    private const string ExpectedWeightsSha256 =
        "8721dd57b11fa61b11acf37c337611129891a1d3096ae0392a89455d6d58fdec";

    // The assigned dose of training: 400 new steps by the schedule (T1, T2) x 200.
    private const int ScheduleRepeats = 200;
    private const int AssignedTrainingSteps = 400;

    // The reading of the answers: the length limit is 10 tokens, the choice is fully determined
    // (temperature 0 means the largest logit), the end marker of the answer
    // is verifiably absent.
    private const int ReadoutMaxNewTokens = 10;
    private const float ReadoutTemperature = 0f;
    private const int ReadoutTopK = 0;
    private const float ReadoutTopP = 1f;

    // How many first tokens of an output are given to the two decoding policies.
    private const int ArmCropTokens = 3;

    // The assigned finite budget.
    private const int BudgetUpdates = 400;
    private const int BudgetTrainingForwards = 400;
    private const int BudgetTrainingBackwards = 400;
    private const int BudgetGenerations = 8;
    private const int BudgetGenerationForwardsMax = 80;
    private const int BudgetActualOutputDecodes = 8;
    private const int BudgetControlDecodes = 8;
    private const int BudgetArmSpecificUpdates = 0;
    private const double BuildDeadlineSeconds = 600;
    private const double RuntimeDeadlineSeconds = 1200;
    private const double TotalDeadlineSeconds = 1800;

    private static readonly JsonSerializerOptions JsonOut = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    private static readonly UTF8Encoding Utf8NoBom = new(false);

    // The strict check of the encoding: with a wrong sequence of bytes
    // this conversion throws an exception instead of a replacement character. This is the oracle
    // "strict validity" from the passport.
    private static readonly UTF8Encoding Utf8Strict = new(false, throwOnInvalidBytes: true);

    private const char ReplacementChar = '\uFFFD';

    // ── The assigned data ───────────────────────────────────────────────────

    // One row of the panel: the identifier, the request, the Russian reference label and the role.
    private sealed record Row(string Id, string Prompt, string GoldLabel, string Kind, string KindHuman);

    private static readonly Row[] Rows =
    [
        new("T1", "C# result sign: 9-4 =", "плюс",  "TRAIN",
            "урок, проверяется отдельно как удержание, а не как отложенная часть"),
        new("T2", "C# result sign: 4-9 =", "минус", "TRAIN",
            "урок, проверяется отдельно как удержание, а не как отложенная часть"),
        new("E1", "C# result sign: 8-3 =", "плюс",  "EXAM",
            "экзамен: новая строка того же вида, в обучение не подаётся"),
        new("E2", "C# result sign: 3-8 =", "минус", "EXAM",
            "экзамен: новая строка того же вида, в обучение не подаётся"),
    ];

    private static Row RowById(string id) => Rows.First(r => r.Id == id);

    // Four synthetic controls from the passport.
    private sealed record Control(string Id, byte[] Bytes, string HumanExpectation);

    private static readonly Control[] Controls =
    [
        new("C1-D0", [(byte)0xD0],
            "одинокое начало русской буквы: у плеча A знак-заменитель, у плеча B пусто"),
        new("C2-D0BF", [(byte)0xD0, (byte)0xBF],
            "полная русская буква «п»: оба плеча дают «п», удалено 0 байтов"),
        new("C3-F09F9880", [(byte)0xF0, (byte)0x9F, (byte)0x98, (byte)0x80],
            "полный смайл: оба плеча дают смайл, удалено 0 байтов"),
        new("C4-FF61", [(byte)0xFF, (byte)0x61],
            "повреждение в начале ответа: удалением хвоста не исправляется и не скрывается"),
    ];

    // ── The state of the course ───────────────────────────────────────────────────────

    private static string _resultRoot = string.Empty;
    private static readonly List<string> _log = [];
    private static int _updates;                      // the actual optimizer steps
    private static int _trainForwards;                // the forward passes of training
    private static int _trainBackwards;               // the backward passes of training
    private static int _generations;                  // the actual generations
    private static int _generationForwards;           // the forward passes inside the generations
    private static int _productDecodesInsideGeneration; // the decodings inside the generation loop itself
    private static int _actualOutputDecodes;          // the decodings of the actual outputs by the two policies
    private static int _controlDecodes;               // the decodings of the controls by the two policies
    private static readonly List<string> _overBudget = []; // the operations above the budget, if any appear

    private static void Say(string line)
    {
        var stamped = "[" + DateTime.Now.ToString("HH:mm:ss", CultureInfo.InvariantCulture) + "] " + line;
        _log.Add(stamped);
        Console.WriteLine(stamped);
    }

    // ── The entry point ──────────────────────────────────────────────────────────

    private static int Main(string[] args)
    {
        Console.OutputEncoding = Encoding.UTF8;
        if (args.Length < 1)
        {
            Console.Error.WriteLine("ОСТАНОВКА: не передан каталог показаний.");
            return 2;
        }

        _resultRoot = args[0].Replace('\\', '/').TrimEnd('/');
        Directory.CreateDirectory(_resultRoot);
        var total = Stopwatch.StartNew();

        try
        {
            var exit = Run(total);
            WriteText(Path.Combine(_resultRoot, "run.log"), string.Join("\n", _log) + "\n");
            return exit;
        }
        catch (Exception error)
        {
            // A failure is saved as a failure: its text, the stage and the actual counters.
            // A zero accuracy is not made of a failure, the stage is not declared zero.
            Say("СБОЙ: " + error.GetType().Name + ": " + error.Message);
            TryWriteJson(Path.Combine(_resultRoot, "failure.json"), new Dictionary<string, object?>
            {
                ["error_type"] = error.GetType().FullName,
                ["error_message"] = error.Message,
                ["stack"] = error.StackTrace,
                ["actual_updates"] = _updates,
                ["actual_training_forwards"] = _trainForwards,
                ["actual_training_backwards"] = _trainBackwards,
                ["actual_generations"] = _generations,
                ["actual_generation_forwards"] = _generationForwards,
                ["actual_output_decodes"] = _actualOutputDecodes,
                ["actual_control_decodes"] = _controlDecodes,
                ["elapsed_seconds"] = total.Elapsed.TotalSeconds,
                ["note"] = "этап не завершён; незаполненные измерения остаются не измеренными, а не нулевыми",
            });
            TryWriteJson(Path.Combine(_resultRoot, "status.json"), new Dictionary<string, object?>
            {
                ["card"] = CardId,
                ["execution_status"] = "FAILED",
                ["learning_validity"] = "UNKNOWN",
                ["hypothesis_status"] = "OPEN",
                ["detail"] = error.Message,
            });
            WriteText(Path.Combine(_resultRoot, "run.log"), string.Join("\n", _log) + "\n");
            return 9;
        }
    }

    // ── The common part: writing and checking the readings ─────────────────────────────

    private static void WriteText(string path, string text)
        => File.WriteAllText(path, text, Utf8NoBom);

    // A TRAP THAT HAS ALREADY COST CYCLES: System.Text.Json by default does not
    // serialize public FIELDS of a class, and the file comes out as an empty object. Here
    // all readings are assembled as dictionaries, and every file after the writing is READ
    // BACK and checked for being non-empty and for the promised content. A stage is not
    // considered finished until this check has passed.
    private static void WriteJsonVerified(string path, object value, Func<JsonElement, string?> verify)
    {
        var text = JsonSerializer.Serialize(value, JsonOut);
        WriteText(path, text);

        var readBack = File.ReadAllText(path, Utf8NoBom);
        if (string.IsNullOrWhiteSpace(readBack))
            throw new InvalidOperationException("P7601_EMPTY_RAW_FILE: " + path);
        if (readBack.Trim() is "{}" or "[]")
            throw new InvalidOperationException("P7601_RAW_FILE_SERIALIZED_EMPTY: " + path
                + " — вероятна ловушка открытых полей System.Text.Json");

        using var document = JsonDocument.Parse(readBack);
        var complaint = verify(document.RootElement);
        if (complaint is not null)
            throw new InvalidOperationException("P7601_RAW_FILE_INCOMPLETE: " + path + " — " + complaint);

        Say("показания сохранены и прочитаны обратно: " + Path.GetFileName(path)
            + " (" + readBack.Length.ToString(CultureInfo.InvariantCulture) + " знаков)");
    }

    private static void TryWriteJson(string path, object value)
    {
        try { WriteText(path, JsonSerializer.Serialize(value, JsonOut)); }
        catch (Exception write) { Console.Error.WriteLine("не удалось записать " + path + ": " + write.Message); }
    }

    // The return code of a stage is saved by a separate file right when it finishes:
    // by these files the parent watches the course of the work.
    private static void StepDone(int number, string name, int code, string human)
    {
        var path = Path.Combine(_resultRoot,
            "step-" + number.ToString("00", CultureInfo.InvariantCulture) + "-" + name + ".exit");
        WriteText(path, string.Join("\n",
        [
            "step = " + number.ToString(CultureInfo.InvariantCulture),
            "name = " + name,
            "exit = " + code.ToString(CultureInfo.InvariantCulture),
            "human = " + human,
            "utc = " + DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture),
            "updates = " + _updates.ToString(CultureInfo.InvariantCulture),
            "training_forwards = " + _trainForwards.ToString(CultureInfo.InvariantCulture),
            "training_backwards = " + _trainBackwards.ToString(CultureInfo.InvariantCulture),
            "generations = " + _generations.ToString(CultureInfo.InvariantCulture),
            "generation_forwards = " + _generationForwards.ToString(CultureInfo.InvariantCulture),
            "output_decodes = " + _actualOutputDecodes.ToString(CultureInfo.InvariantCulture),
            "control_decodes = " + _controlDecodes.ToString(CultureInfo.InvariantCulture),
        ]) + "\n");
        Say("этап " + number.ToString("00", CultureInfo.InvariantCulture) + " «" + human + "» завершён, код " + code);
    }

    private static string Sha256Hex(byte[] bytes)
        => Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();

    private static string Sha256Hex(string text) => Sha256Hex(Utf8NoBom.GetBytes(text));

    private static string Sha256File(string path) => Sha256Hex(File.ReadAllBytes(path));

    private static byte[] FloatBits(IReadOnlyList<float> values)
    {
        var buffer = new byte[values.Count * 4];
        for (int i = 0; i < values.Count; i++)
            BitConverter.TryWriteBytes(buffer.AsSpan(i * 4, 4), BitConverter.SingleToInt32Bits(values[i]));
        return buffer;
    }

    private static int[] ByteIds(string text) => Utf8NoBom.GetBytes(text).Select(b => (int)b).ToArray();

    private static string Hex(IEnumerable<byte> bytes) => string.Join(" ", bytes.Select(b => b.ToString("X2")));

    private static string HexOfIds(IEnumerable<int> ids) => Hex(ids.Select(i => (byte)i));

    // ── The model, the adapters, the training ─────────────────────────────────────────

    private static ModelConfig Cfg() => new()
    {
        VocabSize = 256, ContextLen = 64, HiddenDim = 64, NumLayers = 1,
        NumHeads = 4, NumKvHeads = 2, FfnHiddenDim = 176,
        RopeTheta = 10_000f, RmsNormEps = 1e-5f,
    };

    private static LoraConfig LoraCfg() => new()
    {
        Rank = 4, Alpha = 8f, Dropout = 0f, TargetModules = ["q_proj", "v_proj"],
    };

    // A constant learning rate 0.001 without a warm-up, the clipping of the norm 1,
    // the weight decay 0. The total number of steps of the schedule 800 means that
    // the counter of the optimizer continues from 400 to 800; with equal MaxLr and MinLr
    // the schedule gives one and the same value at every step, and this is checked
    // below by a direct reading of the schedule.
    private const int ScheduleTotalSteps = 800;

    private static TrainingConfig TrainCfg() => new()
    {
        BatchSize = 1, SeqLen = 64, GradAccumSteps = 1, GradClipNorm = 1f,
        WarmupSteps = 0, TotalSteps = ScheduleTotalSteps, MaxLr = 0.001f, MinLr = 0.001f, WeightDecay = 0f,
    };

    private static (LlmModel Model, IReadOnlyList<LoraLinear> Adapters) BuildModel()
    {
        LlmModel model;
        using (Initializers.UseDeterministicSeed(ConstructionSeed))
            model = new LlmModel(Cfg());
        var adapters = LoraApplicator.ApplySeeded(model, LoraCfg(), LoraSeed, StreamDomain);
        return (model, adapters);
    }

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

    private static string ParameterDigest(LlmModel model)
    {
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        foreach (var entry in model.GetCheckpointParameterEntries().OrderBy(e => e.Key, StringComparer.Ordinal))
        {
            var header = entry.Key + "|" + string.Join(",", entry.Parameter.Value.Shape.Dimensions) + "|";
            hash.AppendData(Utf8NoBom.GetBytes(header));
            hash.AppendData(FloatBits(entry.Parameter.Value.Data));
        }

        return Convert.ToHexString(hash.GetHashAndReset()).ToLowerInvariant();
    }

    private static Dictionary<string, object?> TrainableDigests(List<AdamWParameterBinding> bindings)
        => bindings.ToDictionary(b => b.Key, b => (object?)Sha256Hex(FloatBits(b.Parameter.Value.Data)));

    private sealed record RestoredStart(
        LlmModel Model,
        IReadOnlyList<LoraLinear> Adapters,
        List<AdamWParameterBinding> Bindings,
        AdamW Optimizer,
        bool WeightsFileShaMatchesCard,
        string WeightsFileSha256,
        bool OptimizerImported,
        bool OptimizerRoundTrip,
        int OptimizerStepReadFromDisk,
        int RandomStateStepReadFromDisk,
        bool RandomStateMatch,
        string ParameterDigestAfterRestore);

    private static RestoredStart RestoreStart()
    {
        foreach (var name in new[] { "bundle.json", "S0.weights.bin", "S0.optimizer.bin", "S0.rng.json", "preparation.json", "tokenizer.json" })
        {
            var candidate = Path.Combine(SharedStartDir, name);
            if (!File.Exists(candidate))
                throw new InvalidOperationException("SHARED_START_UNAVAILABLE: нет файла " + name + " в " + SharedStartDir);
        }

        var bundle = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(
            File.ReadAllBytes(Path.Combine(SharedStartDir, "bundle.json")))!;
        if (bundle["status"].GetString() != "COMPLETE")
            throw new InvalidOperationException("SHARED_START_UNAVAILABLE: статус общего старта " + bundle["status"].GetString());
        if (!bundle["learning_qualified"].GetBoolean())
            throw new InvalidOperationException("SHARED_START_UNAVAILABLE: обучение общего старта не квалифицировано");

        var (model, adapters) = BuildModel();
        var bindings = Bindings(model, adapters);

        var weightsPath = Path.Combine(SharedStartDir, "S0.weights.bin");
        var weightsFileSha = Sha256File(weightsPath);
        if (weightsFileSha != ExpectedWeightsSha256)
            throw new InvalidOperationException("SHARED_START_WEIGHTS_SHA_MISMATCH: " + weightsFileSha);
        using (var stream = new FileStream(weightsPath, FileMode.Open, FileAccess.Read, FileShare.Read))
        {
            stream.Position = 0;
            model.LoadCheckpoint(stream);
        }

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

        var restoredRandom = JsonSerializer.Deserialize<LlmModelRandomStateSnapshot>(
            File.ReadAllBytes(Path.Combine(SharedStartDir, "S0.rng.json")))!;
        model.RestoreRandomState(
            restoredRandom,
            new LlmModelRandomStateIdentity(Sha256Hex(TopologyLiteral), Sha256Hex(LoraLiteral)));
        // The repeated snapshot is made at the step number READ FROM THE DISK and not at
        // the expected number: the number is taken from the file of the generator state itself.
        var recaptured = model.CaptureRandomState(
            Sha256Hex(TopologyLiteral), Sha256Hex(LoraLiteral), restoredRandom.RandomStateStep);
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
            restoredRandom.RandomStateStep,
            randomStateMatch, ParameterDigest(model));
    }

    // ── The text tokenizer: a byte adapter for 256 values ────────────

    private static BpeTokenizer BuildByteIdentityTokenizer(out string artifactPath, out string artifactSha)
    {
        var vocab = new Dictionary<string, string>(StringComparer.Ordinal);
        for (int id = 0; id < 256; id++)
            vocab[id.ToString(CultureInfo.InvariantCulture)] = Convert.ToBase64String([(byte)id]);

        var artifact = JsonSerializer.Serialize(new Dictionary<string, object?>
        {
            ["Merges"] = Array.Empty<object>(),
            ["Vocab"] = vocab,
        }, JsonOut);

        artifactPath = Path.Combine(_resultRoot, "tokenizer-adapter.json");
        WriteText(artifactPath, artifact);
        artifactSha = Sha256File(artifactPath);

        var tokenizer = BpeTokenizer.Load(artifactPath);
        if (tokenizer.VocabSize != 256)
            throw new InvalidOperationException("P7601_TOKENIZER_VOCAB: " + tokenizer.VocabSize);
        return tokenizer;
    }

    // ── The axes of the decoding measurement ────────────────────────────────────────────

    // Strict validity: whether the sequence of bytes is right as UTF-8.
    private static bool StrictlyValidUtf8(byte[] bytes)
    {
        try { _ = Utf8Strict.GetString(bytes); return true; }
        catch (DecoderFallbackException) { return false; }
    }

    private static int CountReplacementChars(string text) => text.Count(c => c == ReplacementChar);

    // One decoding by one arm with all separate axes.
    private sealed record ArmReading(
        string Arm,
        string ArmHuman,
        byte[] InputBytes,
        byte[] DecodedFromBytes,
        int RemovedByteCount,
        string TrimReason,
        string Text,
        bool StrictlyValid,
        int ReplacementCharCount,
        int CharCount);

    private static ArmReading ReadArmA(BpeTokenizer tokenizer, byte[] bytes)
    {
        // Arm A: the present product. The same bytes go into the product
        // decoder (01.Tokenizer/BpeTokenizer.cs, the method Decode) as they are.
        string text = tokenizer.Decode(bytes.Select(b => (int)b).ToList());
        return new ArmReading(
            "A", "нынешний продуктовый расшифровщик: байты как есть, со знаками-заменителями",
            bytes, bytes, 0, "плечо A ничего не удаляет",
            text, StrictlyValidUtf8(bytes), CountReplacementChars(text), text.Length);
    }

    private static ArmReading ReadArmB(BpeTokenizer tokenizer, byte[] bytes)
    {
        // Arm B: the only factor. First the rule of removing exactly one
        // unfinished tail, then THE SAME product decoder.
        var trimmed = P7601IncompleteUtf8TailTrim.Trim(bytes);
        string text = tokenizer.Decode(trimmed.KeptBytes.Select(b => (int)b).ToList());
        return new ArmReading(
            "B", "удаление только финального незавершённого хвоста UTF-8 перед той же расшифровкой",
            bytes, trimmed.KeptBytes, trimmed.RemovedByteCount, trimmed.HumanReason,
            text, StrictlyValidUtf8(trimmed.KeptBytes), CountReplacementChars(text), text.Length);
    }

    private static Dictionary<string, object?> ArmRecord(ArmReading reading, string goldLabel)
    {
        // The correctness of the sign is a SEPARATE axis from the validity. Three cut-off
        // bytes physically cannot contain the whole label (the word «плюс» ("plus") has 8 bytes,
        // the word «минус» ("minus") has 10), so both values are honestly recorded here:
        // whether the decoding equals the whole label and whether it is a non-empty beginning
        // of the label. Validity is not passed off as correctness.
        bool equalsLabel = reading.Text == goldLabel;
        bool nonEmptyPrefix = reading.Text.Length > 0 && goldLabel.StartsWith(reading.Text, StringComparison.Ordinal);
        return new Dictionary<string, object?>
        {
            ["arm"] = reading.Arm,
            ["arm_human"] = reading.ArmHuman,
            ["input_bytes_hex"] = Hex(reading.InputBytes),
            ["input_byte_count"] = reading.InputBytes.Length,
            ["decoded_from_bytes_hex"] = Hex(reading.DecodedFromBytes),
            ["removed_byte_count"] = reading.RemovedByteCount,
            ["trim_reason_human"] = reading.TrimReason,
            ["text"] = reading.Text,
            ["text_char_count"] = reading.CharCount,
            ["strictly_valid_utf8"] = reading.StrictlyValid,
            ["replacement_char_count"] = reading.ReplacementCharCount,
            ["lost_byte_count"] = reading.RemovedByteCount,
            ["sign_correctness_equals_full_label"] = equalsLabel,
            ["sign_correctness_nonempty_prefix_of_label"] = nonEmptyPrefix,
            ["gold_label"] = goldLabel,
            ["axis_separation_note"] =
                "строгая валидность и правильность знака — РАЗНЫЕ оси: обрезка зависит только от того, "
                + "чем кончается выдача, а не от того, верна ли метка",
        };
    }

    // ── The main order ─────────────────────────────────────────────────────

    private static int Run(Stopwatch total)
    {
        var process = Process.GetCurrentProcess();

        // ── Stage 1: the environment and the fingerprints of the product sources ────────────
        // The fingerprints are taken BEFORE the first call of the model.
        var productSources = new (string Human, string Path)[]
        {
            ("продуктовый расшифровщик, плечо A", "C:/Projects/llm_mvp_core/01.Tokenizer/BpeTokenizer.cs"),
            ("продуктовый порождатель текста", "C:/Projects/llm_mvp_core/09.Inference/TextGenerator.cs"),
            ("продуктовый выбиральщик следующего токена", "C:/Projects/llm_mvp_core/09.Inference/Sampler.cs"),
            ("продуктовое хранилище ключей-значений", "C:/Projects/llm_mvp_core/09.Inference/KvCache.cs"),
            ("продуктовый обучатель с учителем", "C:/Projects/llm_mvp_core/04.TrainingLoop/Trainer.cs"),
            ("продуктовый оптимизатор AdamW", "C:/Projects/llm_mvp_core/04.TrainingLoop/Optimizers/AdamW.cs"),
            ("продуктовое расписание скорости обучения", "C:/Projects/llm_mvp_core/04.TrainingLoop/Schedulers/CosineWithWarmup.cs"),
            ("продуктовая модель", "C:/Projects/llm_mvp_core/03.TransformerModel/LlmModel.cs"),
        };

        var sourcePins = productSources.Select(s => new Dictionary<string, object?>
        {
            ["human"] = s.Human,
            ["path"] = s.Path,
            ["sha256"] = File.Exists(s.Path) ? Sha256File(s.Path) : null,
            ["exists"] = File.Exists(s.Path),
        }).ToList();

        var ownSources = new[]
        {
            "C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P7601/Experiment.csproj",
            "C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P7601/Program.cs",
            "C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P7601/src/P7601IncompleteUtf8TailTrim.cs",
            "C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P7601/src/P7601GenerationCapture.cs",
            "C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P7601/Run-Experiment.ps1",
        }.Select(p => new Dictionary<string, object?>
        {
            ["path"] = p,
            ["sha256"] = File.Exists(p) ? Sha256File(p) : null,
            ["exists"] = File.Exists(p),
        }).ToList();

        var sharedStartPins = Directory.GetFiles(SharedStartDir).OrderBy(p => p, StringComparer.Ordinal)
            .Select(p => new Dictionary<string, object?>
            {
                ["name"] = Path.GetFileName(p),
                ["sha256"] = Sha256File(p),
                ["bytes"] = new FileInfo(p).Length,
            }).ToList();

        WriteJsonVerified(Path.Combine(_resultRoot, "environment.json"), new Dictionary<string, object?>
        {
            ["card_human"] = CardName,
            ["card_id"] = CardId,
            ["subcase_human"] = SubCaseName,
            ["domain_human"] = DomainName,
            ["one_factor_human"] =
                "политика расшифровки одних и тех же выданных байтов: плечо A оставляет знаки-заменители, "
                + "плечо B удаляет ровно один финальный незавершённый хвост UTF-8",
            ["requested_model"] = RequestedModel,
            ["requested_reasoning_effort"] = RequestedReasoningEffort,
            ["runtime_model_or_unavailable"] = "недоступно из программы: модель исполнителя платформой не раскрывается",
            ["mode_verified_from_work_order"] = true,
            ["machine"] = Environment.MachineName,
            ["os"] = Environment.OSVersion.VersionString,
            ["dotnet"] = Environment.Version.ToString(),
            ["processors"] = Environment.ProcessorCount,
            ["started_utc"] = DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture),
            ["result_root"] = _resultRoot,
            ["product_source_pins"] = sourcePins,
            ["experiment_own_source_pins"] = ownSources,
            ["shared_start_pins"] = sharedStartPins,
            ["production_sources_modified_by_this_experiment"] = false,
        }, root => root.GetProperty("product_source_pins").GetArrayLength() == productSources.Length
            ? null : "не все продуктовые исходники закреплены");
        StepDone(1, "environment", 0, "окружение и отпечатки исходников закреплены до первого обращения к модели");

        // ── Stage 2: the reference separately from the consumer ──────────────────────────
        var trainingOrder = new List<string>();
        for (int repeat = 0; repeat < ScheduleRepeats; repeat++)
        {
            trainingOrder.Add("T1");
            trainingOrder.Add("T2");
        }

        if (trainingOrder.Count != AssignedTrainingSteps)
            throw new InvalidOperationException("P7601_SCHEDULE_LENGTH: " + trainingOrder.Count);

        var goldRows = Rows.Select(r => new Dictionary<string, object?>
        {
            ["id"] = r.Id,
            ["kind"] = r.Kind,
            ["kind_human"] = r.KindHuman,
            ["prompt"] = r.Prompt,
            ["prompt_byte_count"] = ByteIds(r.Prompt).Length,
            ["prompt_token_ids"] = ByteIds(r.Prompt),
            ["gold_label"] = r.GoldLabel,
            ["gold_label_bytes_hex"] = Hex(Utf8NoBom.GetBytes(r.GoldLabel)),
            ["gold_label_byte_count"] = Utf8NoBom.GetBytes(r.GoldLabel).Length,
        }).ToList();

        WriteJsonVerified(Path.Combine(_resultRoot, "gold.json"), new Dictionary<string, object?>
        {
            ["gold_rule_human"] =
                "эталон — русская метка знака обычной целочисленной разности: «плюс» для положительной, "
                + "«минус» для отрицательной; в порождение эталон не передаётся",
            ["gold_passed_into_generation"] = false,
            ["panel_source_human"] =
                "запросы взяты из общей панели опыта 75 (файл gold.json его попытки 0001); "
                + "цели переопределены паспортом 76 на русские метки",
            ["training_order_human"] = "расписание (T1, T2) x " + ScheduleRepeats.ToString(CultureInfo.InvariantCulture),
            ["training_order_length"] = trainingOrder.Count,
            ["exam_rows_never_trained"] = new[] { "E1", "E2" },
            ["rows"] = goldRows,
        }, root => root.GetProperty("rows").GetArrayLength() == Rows.Length ? null : "не все строки панели записаны");
        StepDone(2, "gold", 0, "эталон записан отдельно от потребителя");

        // The text tokenizer is assembled before the first call of the model.
        var tokenizer = BuildByteIdentityTokenizer(out var tokenizerArtifactPath, out var tokenizerArtifactSha);

        // The proof of the byte-level work directly on the product tokenizer: one
        // token must be exactly one byte of UTF-8.
        var byteIdentityChecks = new List<Dictionary<string, object?>>();
        foreach (var sample in new[] { "A", "+", "-", "п", "плюс", "минус", "😀" })
        {
            var encoded = tokenizer.Encode(sample);
            var expected = ByteIds(sample);
            byteIdentityChecks.Add(new Dictionary<string, object?>
            {
                ["sample"] = sample,
                ["encoded_token_ids"] = encoded,
                ["expected_byte_ids"] = expected,
                ["one_token_equals_one_byte"] = encoded.SequenceEqual(expected),
            });
            if (!encoded.SequenceEqual(expected))
                throw new InvalidOperationException("P7601_TOKENIZER_NOT_BYTE_IDENTITY: " + sample);
        }

        // ── Stage 3: restoring the start and the answers BEFORE training ──────────────
        var restored = RestoreStart();
        int trainableCount = restored.Model.Parameters().Count(p => p.Value.RequiresGrad);
        int frozenCount = restored.Model.Parameters().Count(p => !p.Value.RequiresGrad);
        if (trainableCount != 4)
            throw new InvalidOperationException("P7601_TRAINABLE_ARRAYS_NOT_FOUR: " + trainableCount);
        if (!restored.OptimizerImported || !restored.OptimizerRoundTrip || !restored.RandomStateMatch)
            throw new InvalidOperationException("P7601_RESTORE_INCOMPLETE: моменты " + restored.OptimizerImported
                + ", сверка " + restored.OptimizerRoundTrip + ", генератор " + restored.RandomStateMatch);

        Say("общий обученный старт восстановлен: обучаемых массивов " + trainableCount
            + ", замороженных " + frozenCount
            + ", ПРОЧИТАННЫЙ С ДИСКА шаг оптимизатора " + restored.OptimizerStepReadFromDisk
            + ", прочитанный шаг состояния генератора " + restored.RandomStateStepReadFromDisk);

        // The end marker of the answer with a byte vocabulary: the product in the ordinary mode
        // would take the property EosToken (with a vocabulary of 256 values this is 255, that is,
        // the byte 0xFF would silently break the output off). The passport of the common start declares
        // the marker absent, so an absence is passed into the generation.
        int tokenizerEosProperty = tokenizer.EosToken;
        int? verifiedEosToken = null;

        var beforeRows = new List<Dictionary<string, object?>>();
        foreach (var row in Rows)
        {
            var produced = P7601GenerationCapture.Generate(
                restored.Model, tokenizer, row.Prompt, ReadoutMaxNewTokens,
                ReadoutTemperature, ReadoutTopK, ReadoutTopP, verifiedEosToken, CancellationToken.None);
            _generations++;
            _generationForwards += produced.PrefillForwardCalls + produced.DecodeForwardCalls;
            _productDecodesInsideGeneration++;

            var fullBytes = produced.GeneratedTokenIds.Select(i => (byte)i).ToArray();
            var labelBytes = Utf8NoBom.GetBytes(row.GoldLabel);
            bool startsWithLabel = fullBytes.Length >= labelBytes.Length
                && fullBytes.Take(labelBytes.Length).SequenceEqual(labelBytes);

            beforeRows.Add(new Dictionary<string, object?>
            {
                ["id"] = row.Id,
                ["kind"] = row.Kind,
                ["prompt"] = row.Prompt,
                ["generated_token_ids"] = produced.GeneratedTokenIds,
                ["generated_bytes_hex"] = Hex(fullBytes),
                ["generated_byte_count"] = fullBytes.Length,
                ["product_decoded_text"] = produced.ProductDecodedText,
                ["gold_label"] = row.GoldLabel,
                ["starts_with_gold_label"] = startsWithLabel,
                ["equals_gold_label"] = produced.ProductDecodedText == row.GoldLabel,
                ["strictly_valid_utf8"] = StrictlyValidUtf8(fullBytes),
                ["replacement_char_count"] = CountReplacementChars(produced.ProductDecodedText),
                ["prefill_forwards"] = produced.PrefillForwardCalls,
                ["decode_forwards"] = produced.DecodeForwardCalls,
                ["sampler_calls"] = produced.SamplerCalls,
                ["stop_reason"] = produced.StopReason,
            });
            Say("до обучения, строка " + row.Id + ": байты " + Hex(fullBytes)
                + ", текст «" + produced.ProductDecodedText + "», метка «" + row.GoldLabel
                + "», начинается меткой: " + (startsWithLabel ? "да" : "нет"));
        }

        int beforeStartsWithLabel = beforeRows.Count(r => (bool)r["starts_with_gold_label"]!);
        int beforeTrainStartsWithLabel = beforeRows
            .Where(r => (string?)r["kind"] == "TRAIN")
            .Count(r => (bool)r["starts_with_gold_label"]!);

        // The check of the schedule of the learning rate by a direct reading of the product
        // schedule: with equal MaxLr and MinLr the value must be constant.
        var schedule = new CosineWithWarmup(0, ScheduleTotalSteps, 0.001f, 0.001f);
        var sampledRates = new[] { 0, 1, 199, 200, 399, 400, 799, 800 }
            .ToDictionary(s => s.ToString(CultureInfo.InvariantCulture), s => (object?)schedule.GetLr(s));
        bool scheduleConstant = sampledRates.Values.All(v => Math.Abs((float)v! - 0.001f) < 1e-9f);

        WriteJsonVerified(Path.Combine(_resultRoot, "before.json"), new Dictionary<string, object?>
        {
            ["stage_human"] = "состояние ДО назначенных 400 новых шагов обучения",
            ["optimizer_step_read_from_disk"] = restored.OptimizerStepReadFromDisk,
            ["random_state_step_read_from_disk"] = restored.RandomStateStepReadFromDisk,
            ["weights_file_sha256"] = restored.WeightsFileSha256,
            ["weights_file_matches_card"] = restored.WeightsFileShaMatchesCard,
            ["optimizer_moments_imported"] = restored.OptimizerImported,
            ["optimizer_round_trip"] = restored.OptimizerRoundTrip,
            ["random_state_restored_and_matched"] = restored.RandomStateMatch,
            ["parameter_digest"] = restored.ParameterDigestAfterRestore,
            ["trainable_arrays"] = trainableCount,
            ["frozen_arrays"] = frozenCount,
            ["tokenizer_artifact"] = tokenizerArtifactPath,
            ["tokenizer_artifact_sha256"] = tokenizerArtifactSha,
            ["tokenizer_eos_property_value"] = tokenizerEosProperty,
            ["verified_eos_token_passed_into_generation"] = verifiedEosToken,
            ["eos_human"] =
                "маркер конца ответа проверенно отсутствует: порождение идёт до предела длины, "
                + "поэтому полная выдача на 10 токенах физически не может быть РАВНА метке из 8 байтов",
            ["byte_identity_checks"] = byteIdentityChecks,
            ["learning_rate_schedule_samples"] = sampledRates,
            ["learning_rate_constant_0_001"] = scheduleConstant,
            ["readout_human"] = "повтор продуктового цикла порождения, предел длины 10 токенов, "
                + "температура 0 (наибольший логит), ограничение по числу кандидатов 0, по массе 1",
            ["rows_starting_with_gold_label"] = beforeStartsWithLabel,
            ["train_rows_starting_with_gold_label"] = beforeTrainStartsWithLabel,
            ["rows"] = beforeRows,
        }, root => root.GetProperty("rows").GetArrayLength() == Rows.Length ? null : "не все строки прочитаны до обучения");
        StepDone(3, "before", 0, "старт восстановлен, ответы до обучения прочитаны");

        // ── Stage 4: exactly 400 new steps of training ──────────────────────────
        var digestBeforeTraining = ParameterDigest(restored.Model);
        var trainableBefore = TrainableDigests(restored.Bindings);
        var trainer = new Trainer(TrainCfg());

        process.Refresh();
        var cpuStart = process.TotalProcessorTime;
        long allocatedStart = GC.GetTotalAllocatedBytes(precise: false);
        int gen0Start = GC.CollectionCount(0), gen1Start = GC.CollectionCount(1), gen2Start = GC.CollectionCount(2);
        long peakStart = process.PeakWorkingSet64;
        var trainWatch = Stopwatch.StartNew();

        var allLosses = new List<float>(AssignedTrainingSteps);
        var lossRecords = new List<Dictionary<string, object?>>();
        for (int index = 0; index < trainingOrder.Count; index++)
        {
            var row = RowById(trainingOrder[index]);
            // The sequence of a lesson: the bytes of the request and the bytes of the Russian label in a row.
            var sequence = ByteIds(row.Prompt).Concat(ByteIds(row.GoldLabel)).ToArray();
            float loss = trainer.TrainSupervisedNextTokenStep(restored.Model, restored.Optimizer, sequence, 1f);
            _trainForwards++;
            _trainBackwards++;
            _updates++;
            allLosses.Add(loss);

            if (index < 10 || index >= trainingOrder.Count - 10)
            {
                lossRecords.Add(new Dictionary<string, object?>
                {
                    ["order_index"] = index + 1,
                    ["row_id"] = row.Id,
                    ["sequence_length"] = sequence.Length,
                    ["loss"] = loss,
                });
            }

            if (index == 0 || (index + 1) % 100 == 0)
                Say("шаг обучения " + (index + 1) + " из " + trainingOrder.Count
                    + " на строке " + row.Id + ": потеря " + loss.ToString("G9", CultureInfo.InvariantCulture));
        }

        trainWatch.Stop();
        long allocatedEnd = GC.GetTotalAllocatedBytes(precise: false);
        process.Refresh();
        var cpuEnd = process.TotalProcessorTime;
        long peakEnd = process.PeakWorkingSet64;

        var portableAfter = restored.Optimizer.ExportPortableState(restored.Bindings);
        int expectedStepAfter = restored.OptimizerStepReadFromDisk + AssignedTrainingSteps;
        if (portableAfter.Step != expectedStepAfter)
            throw new InvalidOperationException("P7601_STEP_AFTER_TRAINING: получено " + portableAfter.Step
                + ", ожидалось " + expectedStepAfter + " (прочитанный с диска "
                + restored.OptimizerStepReadFromDisk + " плюс " + AssignedTrainingSteps + ")");

        var digestAfterTraining = ParameterDigest(restored.Model);
        var trainableAfter = TrainableDigests(restored.Bindings);
        if (digestAfterTraining == digestBeforeTraining)
            throw new InvalidOperationException("P7601_TRAINING_DID_NOT_MOVE_STATE");

        var shifts = restored.Bindings.Select(binding => new Dictionary<string, object?>
        {
            ["key"] = binding.Key,
            ["digest_before"] = trainableBefore[binding.Key],
            ["digest_after"] = trainableAfter[binding.Key],
            ["changed"] = (string?)trainableBefore[binding.Key] != (string?)trainableAfter[binding.Key],
            ["element_count"] = binding.Parameter.Value.Data.Length,
        }).ToList();

        // The trained state is fixed once: both arms will receive exactly
        // these bytes. The weights, the moments and the state of the generator are saved.
        byte[] s1Bytes;
        using (var memory = new MemoryStream())
        {
            restored.Model.SaveCheckpointToStream(memory);
            s1Bytes = memory.ToArray();
        }

        var s1WeightsPath = Path.Combine(_resultRoot, "S1.weights.bin");
        var s1OptimizerPath = Path.Combine(_resultRoot, "S1.optimizer.bin");
        var s1RngPath = Path.Combine(_resultRoot, "S1.rng.json");
        File.WriteAllBytes(s1WeightsPath, s1Bytes);
        File.WriteAllBytes(s1OptimizerPath, portableAfter.ToBytes());
        var randomAfter = restored.Model.CaptureRandomState(
            Sha256Hex(TopologyLiteral), Sha256Hex(LoraLiteral), expectedStepAfter);
        WriteText(s1RngPath, JsonSerializer.Serialize(randomAfter, JsonOut));

        // The optimizer step AFTER training is read back FROM THE DISK and not from
        // the memory: what was read is recorded and not what was expected.
        var optimizerReadBack = AdamWPortableState.FromBytes(File.ReadAllBytes(s1OptimizerPath))
            ?? throw new InvalidOperationException("P7601_SAVED_OPTIMIZER_UNREADABLE");
        var rngReadBack = JsonSerializer.Deserialize<LlmModelRandomStateSnapshot>(
            File.ReadAllBytes(s1RngPath)) ?? throw new InvalidOperationException("P7601_SAVED_RNG_UNREADABLE");

        WriteJsonVerified(Path.Combine(_resultRoot, "training.json"), new Dictionary<string, object?>
        {
            ["stage_human"] = "назначенная доза обучения: 400 новых шагов по расписанию (T1, T2) x 200",
            ["assigned_steps"] = AssignedTrainingSteps,
            ["actual_steps"] = _updates,
            ["dose_increase_forbidden_and_not_performed"] = true,
            ["optimizer_step_before_read_from_disk"] = restored.OptimizerStepReadFromDisk,
            ["optimizer_step_after_in_memory"] = portableAfter.Step,
            ["optimizer_step_after_read_back_from_disk"] = optimizerReadBack.Step,
            ["random_state_step_after_read_back_from_disk"] = rngReadBack.RandomStateStep,
            ["learning_rate_constant"] = 0.001f,
            ["learning_rate_constant_verified_from_schedule"] = scheduleConstant,
            ["optimizer_human"] = "AdamW, beta1 0,9, beta2 0,95, eps 1e-8, затухание весов 0, обрезка нормы 1, вес урока 1",
            ["parameter_digest_before"] = digestBeforeTraining,
            ["parameter_digest_after"] = digestAfterTraining,
            ["state_moved"] = digestAfterTraining != digestBeforeTraining,
            ["trainable_shifts"] = shifts,
            ["loss_first"] = allLosses[0],
            ["loss_last"] = allLosses[^1],
            ["loss_min"] = allLosses.Min(),
            ["loss_max"] = allLosses.Max(),
            ["loss_mean_first_ten"] = allLosses.Take(10).Average(),
            ["loss_mean_last_ten"] = allLosses.TakeLast(10).Average(),
            ["loss_records_first_and_last_ten"] = lossRecords,
            ["training_seconds"] = trainWatch.Elapsed.TotalSeconds,
            ["training_cpu_seconds"] = (cpuEnd - cpuStart).TotalSeconds,
            ["training_allocated_bytes"] = allocatedEnd - allocatedStart,
            ["gc_gen0"] = GC.CollectionCount(0) - gen0Start,
            ["gc_gen1"] = GC.CollectionCount(1) - gen1Start,
            ["gc_gen2"] = GC.CollectionCount(2) - gen2Start,
            ["process_peak_working_set_before_bytes"] = peakStart,
            ["process_peak_working_set_after_bytes"] = peakEnd,
            ["saved_weights_sha256"] = Sha256File(s1WeightsPath),
            ["saved_optimizer_sha256"] = Sha256File(s1OptimizerPath),
            ["saved_rng_sha256"] = Sha256File(s1RngPath),
        }, root => root.GetProperty("actual_steps").GetInt32() == AssignedTrainingSteps
            ? null : "число фактических шагов обучения не равно назначенному");
        StepDone(4, "training", 0, "400 новых шагов обучения выполнены, состояние сохранено");

        // ── Stage 5: ONE frozen measurement AFTER training ──────────────────
        var afterRows = new List<Dictionary<string, object?>>();
        var frozenOutputs = new Dictionary<string, byte[]>(StringComparer.Ordinal);
        foreach (var row in Rows)
        {
            var produced = P7601GenerationCapture.Generate(
                restored.Model, tokenizer, row.Prompt, ReadoutMaxNewTokens,
                ReadoutTemperature, ReadoutTopK, ReadoutTopP, verifiedEosToken, CancellationToken.None);
            _generations++;
            _generationForwards += produced.PrefillForwardCalls + produced.DecodeForwardCalls;
            _productDecodesInsideGeneration++;

            var fullBytes = produced.GeneratedTokenIds.Select(i => (byte)i).ToArray();
            frozenOutputs[row.Id] = fullBytes;

            var labelBytes = Utf8NoBom.GetBytes(row.GoldLabel);
            bool startsWithLabel = fullBytes.Length >= labelBytes.Length
                && fullBytes.Take(labelBytes.Length).SequenceEqual(labelBytes);
            var tailBytes = startsWithLabel ? fullBytes.Skip(labelBytes.Length).ToArray() : Array.Empty<byte>();

            afterRows.Add(new Dictionary<string, object?>
            {
                ["id"] = row.Id,
                ["kind"] = row.Kind,
                ["prompt"] = row.Prompt,
                ["generated_token_ids"] = produced.GeneratedTokenIds,
                ["generated_bytes_hex"] = Hex(fullBytes),
                ["generated_byte_count"] = fullBytes.Length,
                ["product_decoded_text"] = produced.ProductDecodedText,
                ["gold_label"] = row.GoldLabel,
                ["gold_label_byte_count"] = labelBytes.Length,
                ["starts_with_gold_label"] = startsWithLabel,
                ["equals_gold_label"] = produced.ProductDecodedText == row.GoldLabel,
                ["tail_beyond_label_bytes_hex"] = Hex(tailBytes),
                ["tail_beyond_label_byte_count"] = tailBytes.Length,
                ["tail_note_human"] = "хвост сверх метки — ОТДЕЛЬНОЕ наблюдение; частью метки не объявляется, "
                    + "совпадение начала полным равенством не называется",
                ["strictly_valid_utf8"] = StrictlyValidUtf8(fullBytes),
                ["replacement_char_count"] = CountReplacementChars(produced.ProductDecodedText),
                ["prefill_forwards"] = produced.PrefillForwardCalls,
                ["decode_forwards"] = produced.DecodeForwardCalls,
                ["sampler_calls"] = produced.SamplerCalls,
                ["stop_reason"] = produced.StopReason,
            });
            Say("после обучения, строка " + row.Id + ": байты " + Hex(fullBytes)
                + ", текст «" + produced.ProductDecodedText + "», метка «" + row.GoldLabel
                + "», начинается меткой: " + (startsWithLabel ? "да" : "нет"));
        }

        // ── The lock: Decision 1 of the parent architect ───────────────────────────
        var trainAfter = afterRows.Where(r => (string?)r["kind"] == "TRAIN").ToList();
        var trainBefore = beforeRows.Where(r => (string?)r["kind"] == "TRAIN").ToList();
        var qualified = new List<string>();
        foreach (var after in trainAfter)
        {
            var id = (string)after["id"]!;
            var before = trainBefore.First(b => (string?)b["id"] == id);
            bool wasIncorrect = !(bool)before["starts_with_gold_label"]!;
            bool nowStarts = (bool)after["starts_with_gold_label"]!;
            if (wasIncorrect && nowStarts) qualified.Add(id);
        }

        bool lockPassed = qualified.Count > 0;

        WriteJsonVerified(Path.Combine(_resultRoot, "after.json"), new Dictionary<string, object?>
        {
            ["stage_human"] = "ОДИН замороженный замер ПОСЛЕ 400 шагов: эти байты подаются обеим политикам расшифровки",
            ["optimizer_step_read_back_from_disk"] = optimizerReadBack.Step,
            ["readout_human"] = "предел длины 10 токенов, температура 0, маркер конца ответа отсутствует",
            ["lock_rule_human"] =
                "замок пройден, если полная выдача хотя бы одной учебной строки НАЧИНАЕТСЯ точной русской меткой "
                + "(все 8 байтов «плюс» или все 10 байтов «минус»), а до обучения эта же строка меткой не начиналась",
            ["lock_passed"] = lockPassed,
            ["lock_qualified_train_rows"] = qualified,
            ["lock_equality_not_claimed_human"] =
                "полное равенство выдачи и метки не заявляется: маркера конца ответа нет, предел длины 10 токенов",
            ["train_rows_starting_with_label_before"] = beforeTrainStartsWithLabel,
            ["train_rows_starting_with_label_after"] = trainAfter.Count(r => (bool)r["starts_with_gold_label"]!),
            ["exam_rows_starting_with_label_after"] = afterRows
                .Where(r => (string?)r["kind"] == "EXAM").Count(r => (bool)r["starts_with_gold_label"]!),
            ["rows"] = afterRows,
        }, root => root.GetProperty("rows").GetArrayLength() == Rows.Length ? null : "не все строки прочитаны после обучения");
        StepDone(5, "after", 0, "замер после обучения получен и заморожен");

        if (!lockPassed)
        {
            // A terminal INVALID_START. Raising the dose of training is forbidden,
            // a success on the synthetic controls does not replace the lock, so
            // the arms and the controls are not measured.
            Say("ЗАМОК НЕ ПРОЙДЕН: ни одна учебная строка не начинается точной русской меткой после 400 шагов.");
            WriteJsonVerified(Path.Combine(_resultRoot, "status.json"), new Dictionary<string, object?>
            {
                ["card"] = CardId,
                ["subcase"] = SubCaseName,
                ["execution_status"] = "PARTIAL",
                ["learning_validity"] = "INVALID_UNQUALIFIED_BEFORE",
                ["learning_validity_detail"] =
                    "терминальный INVALID_START: требовалась хотя бы одна полная русская учебная выдача, "
                    + "неверная до подготовки и начинающаяся точной меткой после 400 шагов; это не получено",
                ["hypothesis_status"] = "OPEN",
                ["arms_measured"] = false,
                ["controls_measured"] = false,
                ["not_measured_human"] = "сравнение плеч и контроли не измерены: замок не пройден",
                ["training_dose_increase_performed"] = false,
                ["actual_updates"] = _updates,
                ["terminal"] = "INVALID_START",
            }, root => root.GetProperty("terminal").GetString() == "INVALID_START" ? null : "терминальный признак не записан");
            StepDone(6, "lock", 20, "замок не пройден, терминальный INVALID_START");
            WriteText(Path.Combine(_resultRoot, "run.log"), string.Join("\n", _log) + "\n");
            return 20;
        }

        Say("замок пройден: учебные строки, начинающиеся точной меткой после обучения и неверные до него — "
            + string.Join(", ", qualified));
        StepDone(6, "lock", 0, "замок пройден: настоящее приобретение русской метки подтверждено");

        // ── Stage 7: the comparison of the arms on the first three tokens of the outputs ─────────────
        var armRows = new List<Dictionary<string, object?>>();
        foreach (var row in Rows)
        {
            var full = frozenOutputs[row.Id];
            var cropped = full.Take(ArmCropTokens).ToArray();

            var readingA = ReadArmA(tokenizer, cropped);
            _actualOutputDecodes++;
            var readingB = ReadArmB(tokenizer, cropped);
            _actualOutputDecodes++;

            armRows.Add(new Dictionary<string, object?>
            {
                ["id"] = row.Id,
                ["kind"] = row.Kind,
                ["prompt"] = row.Prompt,
                ["gold_label"] = row.GoldLabel,
                ["frozen_full_output_bytes_hex"] = Hex(full),
                ["cropped_token_count"] = cropped.Length,
                ["cropped_bytes_hex"] = Hex(cropped),
                ["same_bytes_into_both_arms"] = true,
                ["arm_a"] = ArmRecord(readingA, row.GoldLabel),
                ["arm_b"] = ArmRecord(readingB, row.GoldLabel),
                ["replacement_chars_removed_by_b"] = readingA.ReplacementCharCount - readingB.ReplacementCharCount,
                ["bytes_lost_by_b"] = readingB.RemovedByteCount,
                ["chars_lost_by_b"] = readingA.CharCount - readingB.CharCount,
                ["strict_validity_gained_by_b"] = !readingA.StrictlyValid && readingB.StrictlyValid,
            });
            Say("плечи, строка " + row.Id + ": первые " + cropped.Length + " байта " + Hex(cropped)
                + " → A «" + readingA.Text + "» (замен " + readingA.ReplacementCharCount
                + ", валидно " + readingA.StrictlyValid + "), B «" + readingB.Text
                + "» (удалено байтов " + readingB.RemovedByteCount
                + ", замен " + readingB.ReplacementCharCount + ", валидно " + readingB.StrictlyValid + ")");
        }

        // ── Stage 8: four synthetic controls ───────────────────────────
        var controlRows = new List<Dictionary<string, object?>>();
        foreach (var control in Controls)
        {
            var readingA = ReadArmA(tokenizer, control.Bytes);
            _controlDecodes++;
            var readingB = ReadArmB(tokenizer, control.Bytes);
            _controlDecodes++;

            controlRows.Add(new Dictionary<string, object?>
            {
                ["id"] = control.Id,
                ["bytes_hex"] = Hex(control.Bytes),
                ["expectation_human"] = control.HumanExpectation,
                ["arm_a_text"] = readingA.Text,
                ["arm_a_strictly_valid_utf8"] = readingA.StrictlyValid,
                ["arm_a_replacement_char_count"] = readingA.ReplacementCharCount,
                ["arm_a_removed_byte_count"] = readingA.RemovedByteCount,
                ["arm_b_text"] = readingB.Text,
                ["arm_b_strictly_valid_utf8"] = readingB.StrictlyValid,
                ["arm_b_replacement_char_count"] = readingB.ReplacementCharCount,
                ["arm_b_removed_byte_count"] = readingB.RemovedByteCount,
                ["arm_b_trim_reason_human"] = readingB.TrimReason,
                ["arm_b_decoded_from_bytes_hex"] = Hex(readingB.DecodedFromBytes),
            });
            Say("контроль " + control.Id + " (" + Hex(control.Bytes) + "): A «" + readingA.Text
                + "» (замен " + readingA.ReplacementCharCount + "), B «" + readingB.Text
                + "» (удалено байтов " + readingB.RemovedByteCount + ")");
        }

        // The contract of preservation: a corruption inside an answer does not disappear in arm B.
        var interior = controlRows.First(c => (string?)c["id"] == "C4-FF61");
        bool preservationHeld = (int)interior["arm_b_removed_byte_count"]! == 0
            && (int)interior["arm_b_replacement_char_count"]! >= 1;

        WriteJsonVerified(Path.Combine(_resultRoot, "arms.json"), new Dictionary<string, object?>
        {
            ["stage_human"] = "одни и те же замороженные байты, две политики расшифровки",
            ["one_factor_human"] = "удаление ровно одного финального незавершённого хвоста UTF-8 перед расшифровкой",
            ["arm_specific_updates"] = 0,
            ["crop_tokens"] = ArmCropTokens,
            ["crop_rationale_human"] =
                "первые три токена — это начало русской буквы плюс следующее начало буквы, то есть ровно та "
                + "граница, на которой расходятся плечи; полная метка в три байта не вмещается",
            ["actual_output_decodes"] = _actualOutputDecodes,
            ["control_decodes"] = _controlDecodes,
            ["preservation_contract_held_interior_damage_visible_in_b"] = preservationHeld,
            ["preservation_contract_human"] =
                "контроль FF 61 проверяет договор сохранения: плечо B не удаляет ни одного байта и "
                + "повреждение остаётся видимым знаком-заменителем",
            ["rows"] = armRows,
            ["controls"] = controlRows,
        }, root => root.GetProperty("rows").GetArrayLength() == Rows.Length
                   && root.GetProperty("controls").GetArrayLength() == Controls.Length
            ? null : "не все плечи или контроли записаны");
        StepDone(7, "arms", 0, "сравнение плеч и контроли измерены");

        // ── Stage 9: the separate axes, the budget, the outcome ────────────────────────────
        int aReplacements = armRows.Sum(r => (int)((Dictionary<string, object?>)r["arm_a"]!)["replacement_char_count"]!);
        int bReplacements = armRows.Sum(r => (int)((Dictionary<string, object?>)r["arm_b"]!)["replacement_char_count"]!);
        int aValid = armRows.Count(r => (bool)((Dictionary<string, object?>)r["arm_a"]!)["strictly_valid_utf8"]!);
        int bValid = armRows.Count(r => (bool)((Dictionary<string, object?>)r["arm_b"]!)["strictly_valid_utf8"]!);
        int aRemoved = armRows.Sum(r => (int)((Dictionary<string, object?>)r["arm_a"]!)["removed_byte_count"]!);
        int bRemoved = armRows.Sum(r => (int)((Dictionary<string, object?>)r["arm_b"]!)["removed_byte_count"]!);
        int aPrefix = armRows.Count(r => (bool)((Dictionary<string, object?>)r["arm_a"]!)["sign_correctness_nonempty_prefix_of_label"]!);
        int bPrefix = armRows.Count(r => (bool)((Dictionary<string, object?>)r["arm_b"]!)["sign_correctness_nonempty_prefix_of_label"]!);
        int aEqualsLabel = armRows.Count(r => (bool)((Dictionary<string, object?>)r["arm_a"]!)["sign_correctness_equals_full_label"]!);
        int bEqualsLabel = armRows.Count(r => (bool)((Dictionary<string, object?>)r["arm_b"]!)["sign_correctness_equals_full_label"]!);
        int aChars = armRows.Sum(r => (int)((Dictionary<string, object?>)r["arm_a"]!)["text_char_count"]!);
        int bChars = armRows.Sum(r => (int)((Dictionary<string, object?>)r["arm_b"]!)["text_char_count"]!);

        int trainStartsAfter = trainAfter.Count(r => (bool)r["starts_with_gold_label"]!);
        int examStartsAfter = afterRows.Where(r => (string?)r["kind"] == "EXAM").Count(r => (bool)r["starts_with_gold_label"]!);

        var budget = new Dictionary<string, object?>
        {
            ["assigned_updates"] = BudgetUpdates,
            ["actual_updates"] = _updates,
            ["assigned_training_forwards"] = BudgetTrainingForwards,
            ["actual_training_forwards"] = _trainForwards,
            ["assigned_training_backwards"] = BudgetTrainingBackwards,
            ["actual_training_backwards"] = _trainBackwards,
            ["assigned_generations"] = BudgetGenerations,
            ["actual_generations"] = _generations,
            ["assigned_generation_forwards_max"] = BudgetGenerationForwardsMax,
            ["actual_generation_forwards"] = _generationForwards,
            ["assigned_actual_output_decodes"] = BudgetActualOutputDecodes,
            ["actual_output_decodes"] = _actualOutputDecodes,
            ["assigned_control_decodes"] = BudgetControlDecodes,
            ["actual_control_decodes"] = _controlDecodes,
            ["assigned_arm_specific_updates"] = BudgetArmSpecificUpdates,
            ["actual_arm_specific_updates"] = 0,
            ["product_decodes_inside_generation"] = _productDecodesInsideGeneration,
            ["product_decodes_inside_generation_note"] =
                "это собственная расшифровка продуктового цикла порождения (по одной на каждое из восьми "
                + "порождений); отдельной операцией сверх назначенного бюджета не является",
            ["warmups_performed"] = 0,
            ["repeats_performed"] = 0,
            ["b_then_a_order_performed"] = false,
            ["third_directory_created"] = false,
            ["second_training_dose_performed"] = false,
            ["over_budget_operations"] = _overBudget,
            ["within_budget"] = _updates == BudgetUpdates
                && _trainForwards == BudgetTrainingForwards
                && _trainBackwards == BudgetTrainingBackwards
                && _generations == BudgetGenerations
                && _generationForwards <= BudgetGenerationForwardsMax
                && _actualOutputDecodes == BudgetActualOutputDecodes
                && _controlDecodes == BudgetControlDecodes,
        };

        WriteJsonVerified(Path.Combine(_resultRoot, "metrics.json"), new Dictionary<string, object?>
        {
            ["axes_human"] =
                "оси измерения стоят раздельно: строгая валидность, число знаков-заменителей, число удалённых "
                + "байтов, потеря знаков и смысла, правильность знака. Валидность за правильность не выдаётся",
            ["strict_validity_rows_arm_a"] = aValid,
            ["strict_validity_rows_arm_b"] = bValid,
            ["strict_validity_rows_total"] = armRows.Count,
            ["replacement_chars_arm_a"] = aReplacements,
            ["replacement_chars_arm_b"] = bReplacements,
            ["removed_bytes_arm_a"] = aRemoved,
            ["removed_bytes_arm_b"] = bRemoved,
            ["decoded_chars_arm_a"] = aChars,
            ["decoded_chars_arm_b"] = bChars,
            ["sign_nonempty_prefix_rows_arm_a"] = aPrefix,
            ["sign_nonempty_prefix_rows_arm_b"] = bPrefix,
            ["sign_equals_full_label_rows_arm_a"] = aEqualsLabel,
            ["sign_equals_full_label_rows_arm_b"] = bEqualsLabel,
            ["sign_on_cropped_cannot_be_full_label_human"] =
                "на трёх байтах полная метка физически не умещается (у «плюс» 8 байтов, у «минус» 10), "
                + "поэтому равенство всей метке на обрезке равно нулю у ОБОИХ плеч по построению",
            ["full_output_train_rows_starting_with_label_before"] = beforeTrainStartsWithLabel,
            ["full_output_train_rows_starting_with_label_after"] = trainStartsAfter,
            ["full_output_exam_rows_starting_with_label_after"] = examStartsAfter,
            ["full_output_rows_equal_to_label_after"] = afterRows.Count(r => (bool)r["equals_gold_label"]!),
            ["preservation_contract_held"] = preservationHeld,
            ["budget"] = budget,
            ["total_elapsed_seconds"] = total.Elapsed.TotalSeconds,
            ["runtime_deadline_seconds"] = RuntimeDeadlineSeconds,
            ["total_deadline_seconds"] = TotalDeadlineSeconds,
            ["build_deadline_seconds"] = BuildDeadlineSeconds,
            ["deadline_reached"] = total.Elapsed.TotalSeconds > TotalDeadlineSeconds,
            ["independent_reviewer"] = "не выполнялась",
            ["process_total_cpu_seconds"] = process.TotalProcessorTime.TotalSeconds,
            ["process_peak_working_set_bytes"] = process.PeakWorkingSet64,
            ["model_layers_total"] = 1,
            ["model_trainable_arrays"] = trainableCount,
            ["model_frozen_arrays"] = frozenCount,
            ["unit_flow_levels"] = "не применяется: опыт исполняется прямо на нативной модели, уровни Unit/Flow не задействованы",
        }, root => root.GetProperty("budget").GetProperty("actual_updates").GetInt32() == AssignedTrainingSteps
            ? null : "бюджет обучения в показаниях не совпадает");

        // The final receipt of the experiment.
        bool hypothesisSupported = bReplacements < aReplacements && bValid >= aValid && preservationHeld;
        WriteJsonVerified(Path.Combine(_resultRoot, "status.json"), new Dictionary<string, object?>
        {
            ["card"] = CardId,
            ["subcase"] = SubCaseName,
            ["domain_human"] = DomainName,
            ["execution_status"] = "COMPLETED",
            ["learning_validity"] = "VALID_FOR_NAMED_UNIT",
            ["learning_validity_unit_human"] =
                "обучаемая единица — четыре низкоранговых массива запроса и значения внутри нативной модели; "
                + "учебная квалификация: учебные строки " + string.Join(", ", qualified)
                + " до обучения точной русской меткой не начинались, после 400 шагов начинаются",
            ["hypothesis_status"] = hypothesisSupported
                ? "SUPPORTED_FOR_NAMED_METRIC"
                : "NOT_SUPPORTED_IN_VALID_COMPARISON",
            ["hypothesis_named_metric_human"] =
                "число знаков-заменителей и строгая валидность на обрезанной границе при сохранённой видимости "
                + "повреждения внутри ответа",
            ["lock_passed"] = lockPassed,
            ["lock_qualified_train_rows"] = qualified,
            ["arms_measured"] = true,
            ["controls_measured"] = true,
            ["independent_reviewer"] = "не выполнялась",
            ["optimizer_step_before_read_from_disk"] = restored.OptimizerStepReadFromDisk,
            ["optimizer_step_after_read_back_from_disk"] = optimizerReadBack.Step,
            ["actual_updates"] = _updates,
            ["within_budget"] = budget["within_budget"],
            ["terminal"] = "OK",
        }, root => root.GetProperty("terminal").GetString() == "OK" ? null : "терминальный признак не записан");
        StepDone(8, "status", 0, "раздельные оси, бюджет и итог записаны");

        Say("опыт завершён за " + total.Elapsed.TotalSeconds.ToString("F1", CultureInfo.InvariantCulture) + " с");
        return 0;
    }
}
