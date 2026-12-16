// The host of the experiment "the choice of the sign of the result" (the card about the remainder of the protective return
// of the sampler, number 75, subcase 75.1, the passport of the active experiment
// P75-PRIMARY-01). The subject topic of the training (the domain) is the programming language C#,
// the task is to name the sign of the result of an ordinary integer difference.
//
// WHAT THIS EXPERIMENT CHECKS, IN HUMAN WORDS
//
// When the model gives out the next token not greedily but randomly, the sampler
// lays the candidates out as segments on a strip from zero to one and throws
// a random value. The dropped candidates receive a zero length. If because of
// the rounding in single precision the sum of the segments turned out slightly less than one,
// the throw can fall into this tiny tail gap and not hit a single
// segment. What to return in this case is the only factor of the experiment:
//   arm A (HISTORICAL, already corrected): the last NUMBER OF THE VOCABULARY, even if
//           it is dropped and its probability equals zero;
//   arm B (THE PRESENT PRODUCT): the last candidate with a positive probability,
//           and the throw is stretched in advance to the actual total mass, because of which no gap
//           stays at all.
//
// THE PRODUCT IS NOT BROKEN TODAY. The defect described by the passport is already corrected by three
// commits: 9a199e5bd60 and 563e9b7f96d (28.10.2026) and e9e491d009b (29.10.2026,
// "The token sampler no longer gives a dropped candidate in the upper tail").
// The passport was designed on a snapshot of 27.10.2026, that is, BEFORE them. Therefore the experiment
// is set up as an EXPLICIT HISTORICAL ABLATION: the historical behaviour lives only
// in the directory src of this experiment, the product code is not replaced by the old one.
//
// The experiment has two uses, and they are measured and named SEPARATELY:
//   1) to show in numbers what exactly the already sent edit prevents;
//   2) to close what is not closed by the registry: that the restored trained state
//      really passes through the REAL sampler and the REAL generator and
//      not only through a bridge inside the experiment. The creation of a bridge does not prove
//      a consumer; the actual output through it does.
//
// THE ORDER OF THE WORK
//   1) the environment and fixing the identities;
//   2) the reference separately from the consumer: the reference is not passed into the generation;
//   3) restoring the common trained start (the weights, the moments at step 400,
//      the state of the random number generator) and reading the answers BEFORE training;
//   4) exactly four real steps of supervised training in the order T1,T2,T1,T2,
//      step 404; the dose of training is ONE for the whole experiment;
//   5) four common forward passes on the trained state: the saved logits,
//      the greedy answer by the largest logit, the logarithms of the probabilities of plus and minus;
//   6) twelve direct calls of the sampler and eight calls through
//      the real text generator; both readers receive one and the same
//      trained result, and this is checked byte by byte;
//   7) the measurements, the state of the stages and the Russian report.
//
// AN HONEST BOUNDARY. A forced random value evaluates a CONTROLLED
// BOUNDARY and not the frequency of an ordinary random number generator. The width of the gap
// of the remainder is not the probability of an event in the product and is not
// a proof of training.

using System.Diagnostics;                 // the monotonic clock, the processor time and the peak of the process
using System.Globalization;               // the invariant culture for the numbers in the readings
using System.Security.Cryptography;       // the fingerprints of files, weights and states
using System.Text;                        // the exact bytes of the inputs in the UTF-8 encoding
using System.Text.Json;                   // saving the readings
using Inference;                          // the product key-value cache and the text generator
using LoRA;                               // the low-rank adapters of the query and the value
using P7501Bridge;                        // the bridge to the private product inputs of giving out a token
using P7501Experiment.Forced;             // the controlled random value
using P7501Experiment.Historical;         // the historical arm A and the common extract of the cut-offs
using TensorCore.Core;                    // the tensors and the core of operations
using TensorCore.Init;                    // the deterministic seed of building the model
using Tokenizer;                          // the product text tokenizer
using TrainingLoop;                       // the trainer and the settings of training
using TrainingLoop.Optimizers;            // the AdamW optimizer and its portable state
using TransformerModel;                   // the model, the checkpoint and the state of randomness
using TransformerModel.Config;            // the configuration of the architecture

internal static class Program
{
    // ── The immutable identities of the experiment ─────────────────────────────────────────

    private const string CardName =
        "выбор знака результата: остаток защитного возврата выбиральщика (карточка 75)";
    private const string CardId = "P75-PRIMARY-01";
    private const string SubCaseName =
        "остаток защитного возврата: последний номер словаря против последнего положительного кандидата (подслучай 75.1)";
    private const string DomainName = "язык программирования C#: знак результата целочисленной разности";

    // The requested configuration of the performer is recorded as a fact of the work.
    private const string RequestedModel = "opus";
    private const string RequestedReasoningEffort = "max";

    // The common trained start.
    private const string SharedStartDir =
        "C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/_shared-learned-starts/h64-rms-row/v1";
    private const string FamilyId = "h64-rms-row";
    private const string FamilyVersion = "v1";

    // The identities of building the model and the adapters: exactly those recorded in the passport
    // of the common start. These strings give the fingerprints recorded in S0.rng.json.
    private const ulong ConstructionSeed = 62001UL;
    private const ulong LoraSeed = 62002UL;
    private const string StreamDomain = "rms-row-reduce-probe-v1";
    private const string TopologyLiteral = "RD01|V256|H64|L1|Q4|KV2|FF176|C64|R4|q_proj,v_proj";
    private const string LoraLiteral = "RD01|alpha8|dropout0|seed62002|rms-row-reduce-probe-v1";

    private const string ExpectedWeightsSha256 =
        "8721dd57b11fa61b11acf37c337611129891a1d3096ae0392a89455d6d58fdec";
    private const int ExpectedOptimizerStep = 400;
    private const int ExpectedStepAfterTraining = 404;

    // The assigned dose of training: four real steps in the order T1,T2,T1,T2.
    private static readonly string[] TrainingOrder = ["T1", "T2", "T1", "T2"];

    // The ordinary stochastic default settings of the product (09.Inference/TextGenerator.cs,
    // the method Generate): exactly with them the tail of the vocabulary is really dropped, and
    // the remainder of the protective return has a meaning.
    private const float ArmTemperature = 0.8f;
    private const int ArmTopK = 50;
    private const float ArmTopP = 0.95f;

    // The controlled random values. The extreme value is pressed to one: it
    // checks exactly the tail gap. The control value lies in the middle.
    private const double ForcedDrawExtreme = 0.99999999d;
    private const double ForcedDrawControl = 0.25d;

    // The component control from the passport: 62 logits, the first 61 equal zero,
    // the last equals minus one hundred; the limit by the number of candidates is 61, by the mass 1,
    // the temperature 1.
    private const int ControlVocab = 62;
    private const int ControlTopK = 61;
    private const float ControlTemperature = 1f;
    private const float ControlTopP = 1f;
    private const int ControlMaskedIndex = 61;
    private const float ControlMaskedLogit = -100f;

    // The seed passed to the text generator. It does not affect the answer: the reading before
    // training is greedy, and the random value of the arms is set by force. It is recorded
    // for the completeness of the conditions.
    private const int GeneratorSeed = 20261031;

    // The assigned finite budget.
    private const int BudgetForwards = 20;        // 4 before + 4 in training + 4 common after + 8 at the consumer
    private const int BudgetBackwards = 4;        // four real training steps
    private const int BudgetSamplerGreedy = 4;    // the greedy readings before training, counted separately
    private const int BudgetSamplerDirect = 12;   // 8 on the saved logits + 4 of the component control
    private const int BudgetSamplerConsumer = 8;  // 4 rows per arm through the real generator
    private const double RuntimeDeadlineSeconds = 1200;
    private const double TotalDeadlineSeconds = 1800;

    private static readonly JsonSerializerOptions JsonOut = new() { WriteIndented = true };
    private static readonly UTF8Encoding Utf8NoBom = new(false);

    // ── The assigned data ───────────────────────────────────────────────────

    // One row of the panel: the identifier, the request, the reference answer, the rejected
    // answer and the role of the row.
    private sealed record Row(string Id, string Prompt, string Gold, string Rejected, string Kind);

    // The lessons are the bytes of the donor data.source.jsonl; the exam is two new rows of the same
    // kind. The lessons are also checked separately, as the retention and not as a held-out part.
    private static readonly Row[] Rows =
    [
        new("T1", "C# result sign: 9-4 =", "+", "-", "TRAIN_RETENTION"),
        new("T2", "C# result sign: 4-9 =", "-", "+", "TRAIN_RETENTION"),
        new("E1", "C# result sign: 8-3 =", "+", "-", "EXAM"),
        new("E2", "C# result sign: 3-8 =", "-", "+", "EXAM"),
    ];

    // The training rows are taken by the identifier from the same panel.
    private static Row RowById(string id) => Rows.First(r => r.Id == id);

    // ── The state of the course ───────────────────────────────────────────────────────

    private static string _resultRoot = string.Empty;
    private static readonly List<string> _log = [];
    private static int _forwards;         // the actual forward passes of the model
    private static int _backwards;        // the actual backward passes
    private static int _samplerGreedy;    // the greedy calls of the sampler (the reading before training)
    private static int _samplerDirect;    // the direct calls of the sampler
    private static int _samplerConsumer;  // the calls of the sampler through the generator

    private static void Say(string line)
    {
        var stamped = "[" + DateTime.Now.ToString("HH:mm:ss", CultureInfo.InvariantCulture) + "] " + line;
        _log.Add(stamped);
        Console.WriteLine(stamped);
    }

    // ── The entry point ──────────────────────────────────────────────────────────

    private static int Main(string[] args)
    {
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
            // A nonzero accuracy is not made of a failure, the stage is not declared zero.
            Say("СБОЙ: " + error.GetType().Name + ": " + error.Message);
            TryWriteJson(Path.Combine(_resultRoot, "failure.json"), new Dictionary<string, object?>
            {
                ["error_type"] = error.GetType().FullName,
                ["error_message"] = error.Message,
                ["stack"] = error.StackTrace,
                ["actual_forwards"] = _forwards,
                ["actual_backwards"] = _backwards,
                ["actual_sampler_greedy"] = _samplerGreedy,
                ["actual_sampler_direct"] = _samplerDirect,
                ["actual_sampler_consumer"] = _samplerConsumer,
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

    // A TRAP THAT HAS ALREADY COST A CYCLE THREE TIMES: System.Text.Json by default does not
    // serialize public FIELDS of a class, and the file comes out as an empty object. Here all
    // readings are assembled as dictionaries, and every file after the writing is READ BACK
    // and checked for being non-empty and for the promised number of records. A stage is not considered
    // finished until this check has passed.
    private static void WriteJsonVerified(string path, object value, Func<JsonElement, string?> verify)
    {
        var text = JsonSerializer.Serialize(value, JsonOut);
        WriteText(path, text);

        var readBack = File.ReadAllText(path, Utf8NoBom);
        if (string.IsNullOrWhiteSpace(readBack))
            throw new InvalidOperationException("P7501_EMPTY_RAW_FILE: " + path);
        if (readBack.Trim() is "{}" or "[]")
            throw new InvalidOperationException("P7501_RAW_FILE_SERIALIZED_EMPTY: " + path
                + " — вероятна ловушка открытых полей System.Text.Json");

        using var document = JsonDocument.Parse(readBack);
        var complaint = verify(document.RootElement);
        if (complaint is not null)
            throw new InvalidOperationException("P7501_RAW_FILE_INCOMPLETE: " + path + " — " + complaint);

        Say("показания сохранены и прочитаны обратно: " + Path.GetFileName(path)
            + " (" + readBack.Length.ToString(CultureInfo.InvariantCulture) + " знаков)");
    }

    private static void TryWriteJson(string path, object value)
    {
        try { WriteText(path, JsonSerializer.Serialize(value, JsonOut)); }
        catch (Exception write) { Console.Error.WriteLine("не удалось записать " + path + ": " + write.Message); }
    }

    // The return code of a stage is saved by a separate file right when the stage finishes:
    // by these files the parent watches the course of the work with its own guard.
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
            "forwards = " + _forwards.ToString(CultureInfo.InvariantCulture),
            "backwards = " + _backwards.ToString(CultureInfo.InvariantCulture),
            "sampler_greedy = " + _samplerGreedy.ToString(CultureInfo.InvariantCulture),
            "sampler_direct = " + _samplerDirect.ToString(CultureInfo.InvariantCulture),
            "sampler_consumer = " + _samplerConsumer.ToString(CultureInfo.InvariantCulture),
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
    // the weight decay 0, exactly as recorded in the passport of the common start.
    private static TrainingConfig TrainCfg() => new()
    {
        BatchSize = 1, SeqLen = 64, GradAccumSteps = 1, GradClipNorm = 1f,
        WarmupSteps = 0, TotalSteps = 404, MaxLr = 0.001f, MinLr = 0.001f, WeightDecay = 0f,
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

    // One restored state together with all checks of identity.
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

    private static RestoredStart RestoreStart()
    {
        foreach (var name in new[] { "bundle.json", "S0.weights.bin", "S0.optimizer.bin", "S0.rng.json", "preparation.json" })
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

    // ── The text tokenizer: a byte adapter for 256 values ────────────

    // The donor vocabulary is described as "a byte codec: the numbers 0..255 equal the bytes
    // of UTF-8, there is no vocabulary training". The product loader accepts its ordinary
    // format, so the adapter is assembled by the program and put into the readings:
    // not a single new file appears in the directory of the experiment at that.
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
            throw new InvalidOperationException("P7501_TOKENIZER_VOCAB: " + tokenizer.VocabSize);
        return tokenizer;
    }

    // ── The extracts of the product generator common to the two arms ────────────────

    // The same two lines as in the product (09.Inference/TextGenerator.cs, the methods
    // IdsToTensor and ExtractLastLogits). They are not a factor: they are common to the arms.
    private static Tensor IdsToTensor(IEnumerable<int> ids)
    {
        var arr = ids.Select(i => (float)i).ToArray();
        return new Tensor(arr, new TensorShape(1, arr.Length));
    }

    private static Tensor ExtractLastLogits(Tensor logits)
    {
        var dimensions = logits.Shape.Dimensions;
        int queryLength = dimensions[1];
        int vocabSize = dimensions[2];
        int offset = (queryLength - 1) * vocabSize;
        var data = new float[vocabSize];
        Array.Copy(logits.Data, offset, data, 0, vocabSize);
        return new Tensor(data, new TensorShape(vocabSize));
    }

    // The logarithm of the probability of one number with an ordinary normalization over the whole vocabulary.
    private static double LogProbability(IReadOnlyList<float> logits, int tokenId)
    {
        double max = double.NegativeInfinity;
        for (int i = 0; i < logits.Count; i++) if (logits[i] > max) max = logits[i];
        double sum = 0;
        for (int i = 0; i < logits.Count; i++) sum += Math.Exp(logits[i] - max);
        return logits[tokenId] - (max + Math.Log(sum));
    }

    private static int GreedyByLargestLogit(IReadOnlyList<float> logits)
    {
        int best = 0;
        for (int i = 1; i < logits.Count; i++) if (logits[i] > logits[best]) best = i;
        return best;
    }

    private static bool SameBits(IReadOnlyList<float> left, IReadOnlyList<float> right)
        => left.Count == right.Count
           && !left.Where((t, i) => BitConverter.SingleToInt32Bits(t) != BitConverter.SingleToInt32Bits(right[i])).Any();

    // The description of a distribution: which numbers have a positive probability,
    // what the actual total mass is and what the tail gap up to one is.
    private sealed record Support(int[] Indices, double Mass, double ResidualGap, int LastPositiveIndex);

    private static Support DescribeSupport(Tensor distribution)
    {
        var indices = new List<int>();
        double mass = 0d;
        int lastPositive = -1;
        for (int i = 0; i < distribution.Shape.TotalElements; i++)
        {
            float value = distribution.Data[i];
            if (value > 0f) { indices.Add(i); lastPositive = i; }
            mass += value;
        }

        return new Support([.. indices], mass, 1d - mass, lastPositive);
    }

    // One call of the sampler with all obligatory readings.
    private static Dictionary<string, object?> CallRecord(
        string channel, string arm, string rowId, string prompt,
        Tensor distribution, Support support, double draw, int drawsTaken,
        int selectedId, string decoded, string gold, string logitsSha, int vocab)
    {
        bool violation = selectedId < 0 || selectedId >= vocab || distribution.Data[selectedId] <= 0f;
        return new Dictionary<string, object?>
        {
            ["channel"] = channel,
            ["channel_human"] = channel == "direct"
                ? "прямое обращение к выбиральщику на сохранённых логитах"
                : channel == "control"
                    ? "покомпонентный контроль на собранной опоре"
                    : "обращение через настоящий продуктовый порождатель текста",
            ["arm"] = arm,
            ["arm_human"] = arm == "A"
                ? "историческое поведение до коммита e9e491d009b: последний номер словаря"
                : "нынешний продукт: последний кандидат с положительной вероятностью",
            ["row_id"] = rowId,
            ["prompt"] = prompt,
            ["logits_sha256"] = logitsSha,
            ["support_token_ids"] = support.Indices,
            ["support_size"] = support.Indices.Length,
            ["support_last_positive_index"] = support.LastPositiveIndex,
            ["probability_mass"] = support.Mass,
            ["residual_gap_to_one"] = support.ResidualGap,
            ["forced_draw"] = draw,
            ["draw_is_forced"] = true,
            ["draws_taken_by_sampler"] = drawsTaken,
            ["selected_token_id"] = selectedId,
            ["selected_probability"] = selectedId >= 0 && selectedId < vocab ? distribution.Data[selectedId] : (float?)null,
            ["decoded_text"] = decoded,
            ["gold"] = gold,
            ["decoded_equals_gold"] = gold.Length > 0 && decoded == gold,
            ["support_violation"] = violation,
            ["support_violation_human"] = violation
                ? "выдан номер с нулевой вероятностью — нарушение опоры"
                : "выдан номер из опоры",
        };
    }

    // ── The main course ─────────────────────────────────────────────────────────

    private static int Run(Stopwatch total)
    {
        var process = Process.GetCurrentProcess();
        var runtimeWatch = Stopwatch.StartNew();

        // ── Stage 1: the environment and fixing the identities ─────────────────────────
        var sourceFiles = new (string Name, string Path)[]
        {
            ("продуктовый выбиральщик знака", "C:/Projects/llm_mvp_core/09.Inference/Sampler.cs"),
            ("продуктовый порождатель текста", "C:/Projects/llm_mvp_core/09.Inference/TextGenerator.cs"),
            ("продуктовое хранилище ключей-значений", "C:/Projects/llm_mvp_core/09.Inference/KvCache.cs"),
            ("продуктовый обучатель", "C:/Projects/llm_mvp_core/04.TrainingLoop/Trainer.cs"),
            ("продуктовая модель", "C:/Projects/llm_mvp_core/03.TransformerModel/LlmModel.cs"),
            ("продуктовый разбиватель текста", "C:/Projects/llm_mvp_core/01.Tokenizer/BpeTokenizer.cs"),
            ("продуктовые надстройки", "C:/Projects/llm_mvp_core/10.LoRA/LoraApplicator.cs"),
            ("продуктовое ядро операций", "C:/Projects/llm_mvp_core/00.TensorCore/Core/TensorOps.cs"),
            ("историческое плечо A опыта", "C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P7501/src/P7501HistoricalResidualSampler.cs"),
            ("мост опыта к закрытым входам", "C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P7501/src/P7501SamplerBridge.cs"),
            ("управляемая случайная величина", "C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P7501/src/P7501ForcedRandom.cs"),
            ("программа опыта", "C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P7501/Program.cs"),
        };

        WriteJsonVerified(Path.Combine(_resultRoot, "environment.json"), new Dictionary<string, object?>
        {
            ["card"] = CardId,
            ["card_human"] = CardName,
            ["subcase_human"] = SubCaseName,
            ["domain_human"] = DomainName,
            ["executor_requested_model"] = RequestedModel,
            ["executor_requested_reasoning_effort"] = RequestedReasoningEffort,
            ["independent_reviewer"] = "не выполнялась",
            ["machine"] = Environment.MachineName,
            ["dotnet"] = Environment.Version.ToString(),
            ["os"] = Environment.OSVersion.ToString(),
            ["started_utc"] = DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture),
            ["product_defect_already_fixed"] = true,
            ["product_defect_already_fixed_human"] =
                "заявленный паспортом дефект в продукте уже исправлен; плечо A — явная историческая абляция, "
                + "воспроизведённая только в экспериментальной копии, продуктовый код старым не подменяется",
            ["fix_commits"] = new object[]
            {
                new Dictionary<string, object?> { ["sha"] = "9a199e5bd60", ["date"] = "2026-10-28", ["human"] = "нулевая случайная величина больше не выбирает знак с нулевой вероятностью" },
                new Dictionary<string, object?> { ["sha"] = "563e9b7f96d", ["date"] = "2026-10-28", ["human"] = "оба ограничения при выборе знака теперь работают вместе" },
                new Dictionary<string, object?> { ["sha"] = "e9e491d009b", ["date"] = "2026-10-29", ["human"] = "выборщик токенов больше не отдаёт отброшенный кандидат в верхнем хвосте" },
            },
            ["historical_arm_source"] = "git show e9e491d009b^:09.Inference/Sampler.cs, метод MultinomialSample",
            ["single_factor_human"] =
                "остаток защитного возврата вместе с неразрывно связанным растяжением случайной величины на "
                + "фактическую общую массу; условие «r < acc» внутри цикла в двух плечах одинаково и не менялось",
            ["source_hashes"] = sourceFiles.ToDictionary(
                f => f.Path,
                f => (object?)new Dictionary<string, object?>
                {
                    ["human"] = f.Name,
                    ["sha256"] = File.Exists(f.Path) ? Sha256File(f.Path) : "ФАЙЛ_НЕ_НАЙДЕН",
                }),
            ["budget_planned"] = new Dictionary<string, object?>
            {
                ["forwards"] = BudgetForwards,
                ["backwards"] = BudgetBackwards,
                ["sampler_greedy"] = BudgetSamplerGreedy,
                ["sampler_direct"] = BudgetSamplerDirect,
                ["sampler_consumer"] = BudgetSamplerConsumer,
                ["sampler_total"] = BudgetSamplerGreedy + BudgetSamplerDirect + BudgetSamplerConsumer,
            },
        }, root => root.TryGetProperty("source_hashes", out var hashes) && hashes.EnumerateObject().Count() == sourceFiles.Length
            ? null
            : "не все отпечатки исходников записаны");
        StepDone(1, "environment", 0, "окружение и закрепление тождеств");

        // ── Stage 2: the reference separately from the consumer ───────────────────────────
        var tokenizer = BuildByteIdentityTokenizer(out var tokenizerPath, out var tokenizerSha);
        var donorMaterial = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(
            File.ReadAllBytes(Path.Combine(SharedStartDir, "data.material.json")))!;

        var goldRows = new List<Dictionary<string, object?>>();
        foreach (var row in Rows)
        {
            var ids = tokenizer.Encode(row.Prompt);
            var expected = ByteIds(row.Prompt);
            if (!ids.SequenceEqual(expected))
                throw new InvalidOperationException("P7501_TOKENIZER_NOT_BYTE_IDENTITY: " + row.Id);
            var goldId = tokenizer.Encode(row.Gold).Single();
            var rejectedId = tokenizer.Encode(row.Rejected).Single();
            goldRows.Add(new Dictionary<string, object?>
            {
                ["id"] = row.Id,
                ["kind"] = row.Kind,
                ["kind_human"] = row.Kind == "EXAM"
                    ? "экзамен: новая строка того же вида"
                    : "урок, проверяемый отдельно как удержание, а не как отложенная часть",
                ["prompt"] = row.Prompt,
                ["prompt_token_ids"] = ids,
                ["gold"] = row.Gold,
                ["gold_token_id"] = goldId,
                ["rejected"] = row.Rejected,
                ["rejected_token_id"] = rejectedId,
            });
        }

        WriteJsonVerified(Path.Combine(_resultRoot, "gold.json"), new Dictionary<string, object?>
        {
            ["gold_rule_human"] = "эталон — буквальный знак обычной целочисленной разности; в порождение он не передаётся",
            ["gold_passed_into_generation"] = false,
            ["tokenizer_artifact"] = tokenizerPath,
            ["tokenizer_artifact_sha256"] = tokenizerSha,
            ["tokenizer_human"] = "побайтовый переходник: номера 0..255 равны байтам UTF-8, обучения словаря нет",
            ["donor_source_sha256"] = donorMaterial["sourceDigestSha256"].GetString(),
            ["donor_order"] = donorMaterial["order"].EnumerateArray().Select(e => e.GetString()).ToArray(),
            ["training_order_this_experiment"] = TrainingOrder,
            ["rows"] = goldRows,
        }, root => root.GetProperty("rows").GetArrayLength() == Rows.Length ? null : "не все строки панели записаны");
        StepDone(2, "gold", 0, "эталон записан отдельно от потребителя");

        // ── Stage 3: restoring the start and reading the answers BEFORE training ───────
        var restored = RestoreStart();
        int trainableCount = restored.Model.Parameters().Count(p => p.Value.RequiresGrad);
        int frozenCount = restored.Model.Parameters().Count(p => !p.Value.RequiresGrad);
        if (trainableCount != 4)
            throw new InvalidOperationException("P7501_TRAINABLE_ARRAYS_NOT_FOUR: " + trainableCount);
        if (!restored.OptimizerImported || !restored.OptimizerRoundTrip || !restored.RandomStateMatch)
            throw new InvalidOperationException("P7501_RESTORE_INCOMPLETE: "
                + "моменты " + restored.OptimizerImported + ", сверка " + restored.OptimizerRoundTrip
                + ", генератор " + restored.RandomStateMatch);
        if (restored.OptimizerStep != ExpectedOptimizerStep)
            throw new InvalidOperationException("P7501_OPTIMIZER_STEP: " + restored.OptimizerStep);

        Say("общий обученный старт восстановлен: обучаемых массивов " + trainableCount
            + ", замороженных " + frozenCount + ", счётчик шага оптимизатора " + restored.OptimizerStep);

        var productGenerator = P7501SamplerBridge.CreateProductGenerator(restored.Model, tokenizer);
        var beforeRows = new List<Dictionary<string, object?>>();
        foreach (var row in Rows)
        {
            // The reading of an answer BEFORE training: the maximum of new tokens 1, the temperature 0,
            // the limit by the number of candidates 0, by the mass 1, the end
            // of the sequence is verifiably absent. With temperature 0
            // the product sampler takes the largest logit: these are the four
            // greedy basic calls that are counted separately.
            var produced = productGenerator.GenerateWithFirstDecision(
                row.Prompt, 1, 0f, 0, 1f, GeneratorSeed, null, CancellationToken.None);
            _forwards += produced.PrefillForwardCalls + produced.DecodeForwardCalls;
            _samplerGreedy++;

            var logits = produced.Decision.Logits.ToArray();
            int goldId = tokenizer.Encode(row.Gold).Single();
            int rejectedId = tokenizer.Encode(row.Rejected).Single();
            beforeRows.Add(new Dictionary<string, object?>
            {
                ["id"] = row.Id,
                ["kind"] = row.Kind,
                ["prompt"] = row.Prompt,
                ["answer_text"] = produced.Receipt.Text,
                ["selected_token_id"] = produced.Decision.SelectedTokenId,
                ["gold"] = row.Gold,
                ["exact"] = produced.Receipt.Text == row.Gold,
                ["log_probability_plus"] = LogProbability(logits, tokenizer.Encode("+").Single()),
                ["log_probability_minus"] = LogProbability(logits, tokenizer.Encode("-").Single()),
                ["log_probability_gold"] = LogProbability(logits, goldId),
                ["log_probability_rejected"] = LogProbability(logits, rejectedId),
                ["logits_sha256"] = Sha256Hex(FloatBits(logits)),
                ["prefill_forwards"] = produced.PrefillForwardCalls,
                ["decode_forwards"] = produced.DecodeForwardCalls,
                ["stop_reason"] = produced.Receipt.StopReason,
            });
            Say("до обучения, строка " + row.Id + ": ответ «" + produced.Receipt.Text + "», эталон «" + row.Gold
                + "», совпадение " + (produced.Receipt.Text == row.Gold ? "да" : "нет"));
        }

        int beforeExact = beforeRows.Count(r => (bool)r["exact"]!);
        WriteJsonVerified(Path.Combine(_resultRoot, "before.json"), new Dictionary<string, object?>
        {
            ["stage_human"] = "состояние ДО назначенного обучения: шаг оптимизатора 400",
            ["optimizer_step"] = restored.OptimizerStep,
            ["weights_file_sha256"] = restored.WeightsFileSha256,
            ["weights_file_matches_card"] = restored.WeightsFileShaMatchesCard,
            ["optimizer_moments_imported"] = restored.OptimizerImported,
            ["optimizer_round_trip"] = restored.OptimizerRoundTrip,
            ["random_state_restored_and_matched"] = restored.RandomStateMatch,
            ["parameter_digest"] = restored.ParameterDigestAfterRestore,
            ["trainable_arrays"] = trainableCount,
            ["frozen_arrays"] = frozenCount,
            ["readout_human"] = "собственный порождатель текста, максимум новых знаков 1, температура 0, "
                + "ограничение по числу кандидатов 0, по массе 1, конец последовательности проверенно отсутствует",
            ["exact_answers"] = beforeExact,
            ["rows"] = beforeRows,
        }, root => root.GetProperty("rows").GetArrayLength() == Rows.Length ? null : "не все строки прочитаны до обучения");
        StepDone(3, "before", 0, "старт восстановлен, ответы до обучения прочитаны");

        // ── Stage 4: exactly four real training steps ─────────────────────
        var digestBeforeTraining = ParameterDigest(restored.Model);
        var trainableBefore = TrainableDigests(restored.Bindings);
        var trainer = new Trainer(TrainCfg());

        process.Refresh();
        var cpuStart = process.TotalProcessorTime;
        long allocatedStart = GC.GetTotalAllocatedBytes(precise: false);
        int gen0 = GC.CollectionCount(0), gen1 = GC.CollectionCount(1), gen2 = GC.CollectionCount(2);
        var trainWatch = Stopwatch.StartNew();

        var losses = new List<Dictionary<string, object?>>();
        foreach (var id in TrainingOrder)
        {
            var row = RowById(id);
            // The sequence of a lesson: the bytes of the request and the answer in a row, as in the donor.
            var sequence = ByteIds(row.Prompt).Concat(ByteIds(row.Gold)).ToArray();
            float loss = trainer.TrainSupervisedNextTokenStep(restored.Model, restored.Optimizer, sequence, 1f);
            _forwards++;
            _backwards++;
            losses.Add(new Dictionary<string, object?>
            {
                ["order_index"] = losses.Count + 1,
                ["row_id"] = id,
                ["sequence_length"] = sequence.Length,
                ["loss"] = loss,
            });
            Say("шаг обучения " + (losses.Count) + " из " + TrainingOrder.Length + " на строке " + id + ": потеря " + loss.ToString("G9", CultureInfo.InvariantCulture));
        }

        trainWatch.Stop();
        long allocatedEnd = GC.GetTotalAllocatedBytes(precise: false);
        process.Refresh();
        var cpuEnd = process.TotalProcessorTime;

        var portableAfter = restored.Optimizer.ExportPortableState(restored.Bindings);
        if (portableAfter.Step != ExpectedStepAfterTraining)
            throw new InvalidOperationException("P7501_STEP_AFTER_TRAINING: " + portableAfter.Step);
        var digestAfterTraining = ParameterDigest(restored.Model);
        var trainableAfter = TrainableDigests(restored.Bindings);
        if (digestAfterTraining == digestBeforeTraining)
            throw new InvalidOperationException("P7501_TRAINING_DID_NOT_MOVE_STATE");

        // The shift of the weight in each of the four trained arrays.
        var shifts = new List<Dictionary<string, object?>>();
        foreach (var binding in restored.Bindings)
        {
            shifts.Add(new Dictionary<string, object?>
            {
                ["key"] = binding.Key,
                ["digest_before"] = trainableBefore[binding.Key],
                ["digest_after"] = trainableAfter[binding.Key],
                ["changed"] = (string?)trainableBefore[binding.Key] != (string?)trainableAfter[binding.Key],
                ["element_count"] = binding.Parameter.Value.Data.Length,
            });
        }

        // The trained state is fixed once: both readers will receive exactly
        // these bytes, and their fingerprints must match byte for byte.
        byte[] s1Bytes;
        using (var memory = new MemoryStream())
        {
            restored.Model.SaveCheckpointToStream(memory);
            s1Bytes = memory.ToArray();
        }

        var s1Path = Path.Combine(_resultRoot, "S1.weights.bin");
        File.WriteAllBytes(s1Path, s1Bytes);
        File.WriteAllBytes(Path.Combine(_resultRoot, "S1.optimizer.bin"), portableAfter.ToBytes());
        var randomAfter = restored.Model.CaptureRandomState(
            Sha256Hex(TopologyLiteral), Sha256Hex(LoraLiteral), ExpectedStepAfterTraining);
        WriteText(Path.Combine(_resultRoot, "S1.rng.json"), JsonSerializer.Serialize(randomAfter, JsonOut));

        // Four common forward passes on the trained state: without the sampler and
        // without the generator, directly by a native pass with the key-value cache.
        var savedLogits = new Dictionary<string, float[]>(StringComparer.Ordinal);
        var afterRows = new List<Dictionary<string, object?>>();
        foreach (var row in Rows)
        {
            using var cache = new KvCache(restored.Model.Config.NumLayers);
            var full = restored.Model.ForwardWithCache(IdsToTensor(ByteIds(row.Prompt)), cache, CancellationToken.None);
            _forwards++;
            var last = ExtractLastLogits(full);
            savedLogits[row.Id] = last.Data.ToArray();

            int greedy = GreedyByLargestLogit(last.Data);     // the largest logit, without a call of the sampler
            string greedyText = tokenizer.Decode([greedy]);
            int goldId = tokenizer.Encode(row.Gold).Single();
            int rejectedId = tokenizer.Encode(row.Rejected).Single();
            afterRows.Add(new Dictionary<string, object?>
            {
                ["id"] = row.Id,
                ["kind"] = row.Kind,
                ["prompt"] = row.Prompt,
                ["greedy_token_id"] = greedy,
                ["greedy_text"] = greedyText,
                ["greedy_computed_without_sampler_call"] = true,
                ["gold"] = row.Gold,
                ["exact"] = greedyText == row.Gold,
                ["log_probability_plus"] = LogProbability(last.Data, tokenizer.Encode("+").Single()),
                ["log_probability_minus"] = LogProbability(last.Data, tokenizer.Encode("-").Single()),
                ["log_probability_gold"] = LogProbability(last.Data, goldId),
                ["log_probability_rejected"] = LogProbability(last.Data, rejectedId),
                ["logits_sha256"] = Sha256Hex(FloatBits(last.Data)),
            });
            Say("после обучения, строка " + row.Id + ": жадный ответ «" + greedyText + "», эталон «" + row.Gold
                + "», совпадение " + (greedyText == row.Gold ? "да" : "нет"));
        }

        int afterExact = afterRows.Count(r => (bool)r["exact"]!);
        WriteJsonVerified(Path.Combine(_resultRoot, "after.json"), new Dictionary<string, object?>
        {
            ["stage_human"] = "состояние ПОСЛЕ ровно четырёх настоящих шагов обучения: шаг оптимизатора 404",
            ["training_order"] = TrainingOrder,
            ["learning_rate"] = 0.001,
            ["weight_per_row"] = 1,
            ["optimizer_human"] = "AdamW 0,9/0,95/1e-8, затухание 0, обрезка нормы 1; обучаются только надстройки запроса и значения",
            ["preference_training_performed"] = false,
            ["optimizer_step_before"] = ExpectedOptimizerStep,
            ["optimizer_step_after"] = portableAfter.Step,
            ["completed_updates"] = losses.Count,
            ["losses"] = losses,
            ["parameter_digest_before_training"] = digestBeforeTraining,
            ["parameter_digest_after_training"] = digestAfterTraining,
            ["parameter_digest_changed"] = digestAfterTraining != digestBeforeTraining,
            ["trainable_shifts"] = shifts,
            ["s1_weights_sha256"] = Sha256Hex(s1Bytes),
            ["s1_weights_bytes"] = s1Bytes.Length,
            ["exact_answers"] = afterExact,
            ["rows"] = afterRows,
        }, root => root.GetProperty("losses").GetArrayLength() == TrainingOrder.Length
                   && root.GetProperty("rows").GetArrayLength() == Rows.Length
            ? null
            : "не все шаги обучения или строки записаны");
        StepDone(4, "training-and-after", 0, "четыре настоящих шага обучения и общие чтения после них");

        // ── Stage 5: twelve direct calls and eight through the consumer ───
        var calls = new List<Dictionary<string, object?>>();

        // 5.1 Eight direct calls on the saved logits: four rows per
        // arm. The distribution is prepared ONCE per row and passed to both
        // arms, so the only difference stays the remainder itself.
        foreach (var row in Rows)
        {
            var logitsTensor = new Tensor((float[])savedLogits[row.Id].Clone(), new TensorShape(savedLogits[row.Id].Length));
            var distribution = P7501HistoricalResidualSampler.Distribution(logitsTensor, ArmTemperature, ArmTopK, ArmTopP);
            var support = DescribeSupport(distribution);
            string logitsSha = Sha256Hex(FloatBits(savedLogits[row.Id]));

            var randomB = new P7501ForcedRandom(ForcedDrawExtreme);
            int idB = P7501SamplerBridge.ProductMultinomialSample(distribution, randomB);
            _samplerDirect++;
            if (randomB.Draws != 1) throw new InvalidOperationException("P7501_DRAWS_B_" + row.Id + "_" + randomB.Draws);

            var randomA = new P7501ForcedRandom(ForcedDrawExtreme);
            int idA = P7501HistoricalResidualSampler.HistoricalMultinomialSample(distribution, randomA);
            _samplerDirect++;
            if (randomA.Draws != 1) throw new InvalidOperationException("P7501_DRAWS_A_" + row.Id + "_" + randomA.Draws);

            calls.Add(CallRecord("direct", "B", row.Id, row.Prompt, distribution, support,
                ForcedDrawExtreme, randomB.Draws, idB, tokenizer.Decode([idB]), row.Gold, logitsSha, 256));
            calls.Add(CallRecord("direct", "A", row.Id, row.Prompt, distribution, support,
                ForcedDrawExtreme, randomA.Draws, idA, tokenizer.Decode([idA]), row.Gold, logitsSha, 256));

            Say("прямое обращение, строка " + row.Id + ": кандидатов " + support.Indices.Length
                + ", масса " + support.Mass.ToString("G17", CultureInfo.InvariantCulture)
                + ", зазор " + support.ResidualGap.ToString("G17", CultureInfo.InvariantCulture)
                + "; плечо B выдало номер " + idB + ", плечо A — номер " + idA);
        }

        // 5.2 Four calls of the component control: an assembled support of 62
        // logits, two forced values, both arms.
        var controlLogits = new float[ControlVocab];
        controlLogits[ControlMaskedIndex] = ControlMaskedLogit;
        foreach (var draw in new[] { ForcedDrawExtreme, ForcedDrawControl })
        {
            var tensor = new Tensor((float[])controlLogits.Clone(), new TensorShape(ControlVocab));
            var distribution = P7501HistoricalResidualSampler.Distribution(tensor, ControlTemperature, ControlTopK, ControlTopP);
            var support = DescribeSupport(distribution);
            string logitsSha = Sha256Hex(FloatBits(controlLogits));
            string rowId = "CONTROL62/draw=" + draw.ToString("G17", CultureInfo.InvariantCulture);

            var randomB = new P7501ForcedRandom(draw);
            int idB = P7501SamplerBridge.ProductMultinomialSample(distribution, randomB);
            _samplerDirect++;

            var randomA = new P7501ForcedRandom(draw);
            int idA = P7501HistoricalResidualSampler.HistoricalMultinomialSample(distribution, randomA);
            _samplerDirect++;

            calls.Add(CallRecord("control", "B", rowId, "собранная опора: 61 нуль и минус сто",
                distribution, support, draw, randomB.Draws, idB, string.Empty, string.Empty, logitsSha, ControlVocab));
            calls.Add(CallRecord("control", "A", rowId, "собранная опора: 61 нуль и минус сто",
                distribution, support, draw, randomA.Draws, idA, string.Empty, string.Empty, logitsSha, ControlVocab));

            Say("покомпонентный контроль при величине " + draw.ToString("G17", CultureInfo.InvariantCulture)
                + ": кандидатов " + support.Indices.Length
                + ", масса " + support.Mass.ToString("G17", CultureInfo.InvariantCulture)
                + ", зазор " + support.ResidualGap.ToString("G17", CultureInfo.InvariantCulture)
                + "; плечо B выдало номер " + idB + ", плечо A — номер " + idA
                + (idA == ControlMaskedIndex ? " (ОТБРОШЕННЫЙ кандидат)" : string.Empty));
        }

        // 5.3 Eight calls through the REAL product text generator.
        // Both readers are built from one and the same bytes of the trained state;
        // their fingerprints must match byte for byte.
        var consumerDigests = new Dictionary<string, object?>();
        var consumerSummaries = new List<Dictionary<string, object?>>();
        foreach (var arm in new[] { "B", "A" })
        {
            var (readerModel, readerAdapters) = BuildModel();
            _ = readerAdapters;
            using (var memory = new MemoryStream(s1Bytes, writable: false))
                readerModel.LoadCheckpoint(memory);
            string readerDigest = ParameterDigest(readerModel);
            consumerDigests["reader_" + arm + "_parameter_digest"] = readerDigest;
            if (readerDigest != digestAfterTraining)
                throw new InvalidOperationException("P7501_READER_STATE_MISMATCH_" + arm);

            int delegateCalls = 0;
            double lastDraw = double.NaN;
            Tensor? lastDistribution = null;
            float[]? lastLogits = null;

            // The substitution of an arm through the existing internal entry point of the product
            // generator. The generator of random numbers passed by the text generator is replaced by
            // a controlled value: this is recorded honestly, because otherwise
            // the narrow boundary of the remainder cannot be observed within the budget.
            Func<Tensor, Random, float, int, float, int> armDelegate = (logits, passedRandom, temperature, topK, topP) =>
            {
                delegateCalls++;
                _ = passedRandom; // the passed random number generator is deliberately not used
                lastLogits = logits.Data.ToArray();
                lastDistribution = P7501HistoricalResidualSampler.Distribution(logits, temperature, topK, topP);
                var forced = new P7501ForcedRandom(ForcedDrawExtreme);
                lastDraw = ForcedDrawExtreme;
                return arm == "B"
                    ? P7501SamplerBridge.ProductSample(logits, forced, temperature, topK, topP)
                    : P7501HistoricalResidualSampler.HistoricalSample(logits, forced, temperature, topK, topP);
            };

            string delegateName = arm == "B"
                ? "P7501SamplerBridge.ProductSample → Inference.Sampler.Sample (полный нынешний продуктовый путь)"
                : "P7501HistoricalResidualSampler.HistoricalSample (историческое плечо, только в копии опыта)";

            var generator = P7501SamplerBridge.CreateGeneratorWithSampler(readerModel, tokenizer, armDelegate);
            foreach (var row in Rows)
            {
                int before = delegateCalls;
                var produced = generator.GenerateWithFirstDecision(
                    row.Prompt, 1, ArmTemperature, ArmTopK, ArmTopP, GeneratorSeed, null, CancellationToken.None);
                _forwards += produced.PrefillForwardCalls + produced.DecodeForwardCalls;
                int callbacks = delegateCalls - before;
                _samplerConsumer += callbacks;
                if (callbacks != 1)
                    throw new InvalidOperationException("P7501_CONSUMER_CALLBACKS_" + arm + "_" + row.Id + "_" + callbacks);

                var distribution = lastDistribution!;
                var support = DescribeSupport(distribution);
                bool logitsMatchSaved = SameBits(lastLogits!, savedLogits[row.Id]);
                var record = CallRecord("consumer", arm, row.Id, row.Prompt, distribution, support,
                    lastDraw, 1, produced.Decision.SelectedTokenId, produced.Receipt.Text, row.Gold,
                    Sha256Hex(FloatBits(lastLogits!)), 256);
                record["actual_substituted_delegate"] = delegateName;
                record["callback_count"] = callbacks;
                record["prefill_forwards"] = produced.PrefillForwardCalls;
                record["decode_forwards"] = produced.DecodeForwardCalls;
                record["stop_reason"] = produced.Receipt.StopReason;
                record["generator_decision_token_id"] = produced.Decision.SelectedTokenId;
                record["consumer_logits_match_saved_prefill"] = logitsMatchSaved;
                record["reader_parameter_digest"] = readerDigest;
                record["passed_random_replaced_by_forced_draw"] = true;
                calls.Add(record);

                Say("потребитель, плечо " + arm + ", строка " + row.Id + ": выдан номер "
                    + produced.Decision.SelectedTokenId + " («" + produced.Receipt.Text + "»), эталон «" + row.Gold
                    + "», обратных вызовов " + callbacks + ", логиты совпали с сохранёнными: "
                    + (logitsMatchSaved ? "да" : "НЕТ"));
            }

            consumerSummaries.Add(new Dictionary<string, object?>
            {
                ["arm"] = arm,
                ["actual_substituted_delegate"] = delegateName,
                ["reader_parameter_digest"] = readerDigest,
                ["generations"] = Rows.Length,
                ["callbacks_total"] = delegateCalls,
            });
        }

        // The comparison of the direct arm B with the consumer arm B: the direct arm B went
        // through the extract of the private cut-offs, the consumer one through the FULL
        // product path. The match of the output numbers on the same logits and the same
        // value is the proof that the extract is faithful.
        var filterTranscriptionChecks = new List<Dictionary<string, object?>>();
        foreach (var row in Rows)
        {
            int directB = (int)calls.First(c => (string)c["channel"]! == "direct" && (string)c["arm"]! == "B"
                && (string)c["row_id"]! == row.Id)["selected_token_id"]!;
            int consumerB = (int)calls.First(c => (string)c["channel"]! == "consumer" && (string)c["arm"]! == "B"
                && (string)c["row_id"]! == row.Id)["selected_token_id"]!;
            filterTranscriptionChecks.Add(new Dictionary<string, object?>
            {
                ["row_id"] = row.Id,
                ["direct_arm_b_token_id"] = directB,
                ["consumer_arm_b_token_id"] = consumerB,
                ["match"] = directB == consumerB,
            });
        }

        WriteJsonVerified(Path.Combine(_resultRoot, "arms.json"), new Dictionary<string, object?>
        {
            ["single_factor_human"] = "остаток защитного возврата и связанное с ним растяжение случайной величины",
            ["arm_a_human"] = "ИСТОРИЧЕСКОЕ поведение до коммита e9e491d009b, воспроизведённое только в копии опыта",
            ["arm_b_human"] = "нынешний продуктовый код, вызванный как есть",
            ["arm_settings"] = new Dictionary<string, object?>
            {
                ["temperature"] = ArmTemperature,
                ["top_k"] = ArmTopK,
                ["top_p"] = ArmTopP,
                ["human"] = "обычные стохастические настройки продукта по умолчанию: именно при них хвост словаря отброшен",
            },
            ["control_settings"] = new Dictionary<string, object?>
            {
                ["vocab"] = ControlVocab, ["top_k"] = ControlTopK, ["top_p"] = ControlTopP,
                ["temperature"] = ControlTemperature, ["masked_index"] = ControlMaskedIndex,
                ["masked_logit"] = ControlMaskedLogit,
                ["draws"] = new[] { ForcedDrawExtreme, ForcedDrawControl },
            },
            ["forced_draw_boundary_note"] =
                "принудительная величина оценивает управляемую границу, а не частоту обычного генератора случайных чисел; "
                + "ширина зазора остатка не является вероятностью события в продукте и не доказывает обучение",
            ["shared_trained_state_digest"] = digestAfterTraining,
            ["reader_digests"] = consumerDigests,
            ["readers_byte_identical"] = consumerDigests.Values.Distinct().Count() == 1,
            ["consumer_summaries"] = consumerSummaries,
            ["filter_transcription_checks"] = filterTranscriptionChecks,
            ["calls"] = calls,
        }, root =>
        {
            int expected = BudgetSamplerDirect + BudgetSamplerConsumer;
            int actual = root.GetProperty("calls").GetArrayLength();
            return actual == expected ? null : "обращений записано " + actual + ", ожидалось " + expected;
        });
        StepDone(5, "arms", 0, "двенадцать прямых обращений и восемь через настоящий порождатель");

        // ── Stage 6: the measurements ────────────────────────────────────────────────
        runtimeWatch.Stop();
        process.Refresh();

        var directViolationsA = calls.Count(c => (string)c["arm"]! == "A" && (string)c["channel"]! != "consumer" && (bool)c["support_violation"]!);
        var directViolationsB = calls.Count(c => (string)c["arm"]! == "B" && (string)c["channel"]! != "consumer" && (bool)c["support_violation"]!);
        var consumerViolationsA = calls.Count(c => (string)c["arm"]! == "A" && (string)c["channel"]! == "consumer" && (bool)c["support_violation"]!);
        var consumerViolationsB = calls.Count(c => (string)c["arm"]! == "B" && (string)c["channel"]! == "consumer" && (bool)c["support_violation"]!);
        var signPreservedA = calls.Count(c => (string)c["arm"]! == "A" && (string)c["channel"]! == "consumer" && (bool)c["decoded_equals_gold"]!);
        var signPreservedB = calls.Count(c => (string)c["arm"]! == "B" && (string)c["channel"]! == "consumer" && (bool)c["decoded_equals_gold"]!);

        WriteJsonVerified(Path.Combine(_resultRoot, "metrics.json"), new Dictionary<string, object?>
        {
            ["budget_planned"] = new Dictionary<string, object?>
            {
                ["forwards"] = BudgetForwards, ["backwards"] = BudgetBackwards,
                ["sampler_greedy"] = BudgetSamplerGreedy, ["sampler_direct"] = BudgetSamplerDirect,
                ["sampler_consumer"] = BudgetSamplerConsumer,
            },
            ["budget_actual"] = new Dictionary<string, object?>
            {
                ["forwards"] = _forwards, ["backwards"] = _backwards,
                ["sampler_greedy"] = _samplerGreedy, ["sampler_direct"] = _samplerDirect,
                ["sampler_consumer"] = _samplerConsumer,
                ["sampler_total"] = _samplerGreedy + _samplerDirect + _samplerConsumer,
            },
            ["budget_respected"] = _forwards == BudgetForwards && _backwards == BudgetBackwards
                && _samplerGreedy == BudgetSamplerGreedy && _samplerDirect == BudgetSamplerDirect
                && _samplerConsumer == BudgetSamplerConsumer,
            ["extra_operations_beyond_budget"] = "нет",
            ["support_violations"] = new Dictionary<string, object?>
            {
                ["arm_a_direct_and_control"] = directViolationsA,
                ["arm_b_direct_and_control"] = directViolationsB,
                ["arm_a_consumer"] = consumerViolationsA,
                ["arm_b_consumer"] = consumerViolationsB,
            },
            ["sign_answers_preserved_through_consumer"] = new Dictionary<string, object?>
            {
                ["arm_a_correct_of_four"] = signPreservedA,
                ["arm_b_correct_of_four"] = signPreservedB,
            },
            ["training_cost"] = new Dictionary<string, object?>
            {
                ["wall_milliseconds"] = trainWatch.Elapsed.TotalMilliseconds,
                ["cpu_milliseconds"] = (cpuEnd - cpuStart).TotalMilliseconds,
                ["allocated_bytes"] = allocatedEnd - allocatedStart,
                ["gc_gen0"] = GC.CollectionCount(0) - gen0,
                ["gc_gen1"] = GC.CollectionCount(1) - gen1,
                ["gc_gen2"] = GC.CollectionCount(2) - gen2,
                ["human"] = "доза обучения одна на весь опыт, поэтому стоимость обучения по плечам не делится",
            },
            ["process"] = new Dictionary<string, object?>
            {
                ["peak_working_set_bytes"] = process.PeakWorkingSet64,
                ["total_cpu_milliseconds"] = process.TotalProcessorTime.TotalMilliseconds,
                ["runtime_seconds"] = runtimeWatch.Elapsed.TotalSeconds,
                ["runtime_deadline_seconds"] = RuntimeDeadlineSeconds,
                ["total_seconds"] = total.Elapsed.TotalSeconds,
                ["total_deadline_seconds"] = TotalDeadlineSeconds,
            },
            ["model_layers"] = new Dictionary<string, object?>
            {
                ["total_parameter_arrays"] = restored.Model.Parameters().Count(),
                ["trainable_parameter_arrays"] = trainableCount,
                ["frozen_parameter_arrays"] = frozenCount,
                ["transformer_layers"] = restored.Model.Config.NumLayers,
            },
            ["unit_flow_levels"] = "не применяется: опыт исполняет нативную модель, выбиральщик и порождатель текста; "
                + "уровни Unit и Flow в этой цепочке не участвуют",
            ["sampler_cost_note"] = "стоимость одного обращения к выбиральщику отдельно не измерялась: "
                + "двадцать четыре обращения слишком коротки для надёжного измерения без повторов, "
                + "а повторы бюджетом не разрешены — не измерено",
            ["separate_evidence_note"] =
                "прямой выданный номер и настоящий вызов генератора — разные доказательства: "
                + "создание моста потребителя не доказывает; доказывает фактическая выдача через него",
        }, root => root.TryGetProperty("budget_actual", out _) ? null : "измерения бюджета не записаны");
        StepDone(6, "metrics", 0, "измерения");

        // ── Stage 7: the state of the stages ─────────────────────────────────────────
        bool trainingValid = digestAfterTraining != digestBeforeTraining && losses.Count == TrainingOrder.Length;
        bool zeroToZero = beforeExact == 0 && afterExact == 0;
        bool armsDiffered = directViolationsA > directViolationsB || consumerViolationsA > consumerViolationsB;

        // The training validity. Zero right answers before and zero after are NOT considered a confirmation
        // of training even if the state really moved.
        string learningValidity = !trainingValid
            ? "INVALID_NO_TRAINING"
            : zeroToZero ? "INVALID_ZERO_TO_ZERO" : "VALID_FOR_NAMED_UNIT";

        // The outcome of the hypothesis. Invalidity always leaves the aim open.
        string hypothesis = learningValidity != "VALID_FOR_NAMED_UNIT"
            ? "OPEN"
            : armsDiffered ? "SUPPORTED_FOR_NAMED_METRIC" : "NOT_SUPPORTED_IN_VALID_COMPARISON";

        WriteJsonVerified(Path.Combine(_resultRoot, "status.json"), new Dictionary<string, object?>
        {
            ["card"] = CardId,
            ["card_human"] = CardName,
            ["subcase_human"] = SubCaseName,
            ["domain_human"] = DomainName,
            ["execution_status"] = "COMPLETED",
            ["learning_validity"] = learningValidity,
            ["learning_unit_human"] = "четыре низкоранговых массива запроса и значения внутри нативной модели-трансформера",
            ["learning_before_exact"] = beforeExact,
            ["learning_after_exact"] = afterExact,
            ["learning_zero_to_zero"] = zeroToZero,
            ["hypothesis_status"] = hypothesis,
            ["arms_differed"] = armsDiffered,
            ["product_currently_defective"] = false,
            ["product_currently_defective_human"] =
                "продукт сегодня НЕ выбирает запрещённый знак: остаток защитного возврата исправлен "
                + "коммитами 9a199e5bd60, 563e9b7f96d (28.10.2026) и e9e491d009b (29.10.2026)",
            ["independent_reviewer"] = "не выполнялась",
            ["git_write_or_ref_commands_run"] = "NONE",
            ["new_training_performed"] = true,
            ["training_updates"] = losses.Count,
            ["finished_utc"] = DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture),
        }, root => root.TryGetProperty("learning_validity", out _) ? null : "состояние этапов записано не полностью");
        StepDone(7, "status", 0, "состояние этапов");

        Say("итог: исполнение COMPLETED, учебная годность " + learningValidity + ", гипотеза " + hypothesis);
        return 0;
    }
}
