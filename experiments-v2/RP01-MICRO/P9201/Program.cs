// The ninety-second experiment: pass a lesson from the memory of the order of actions into the real
// flow factory (passport P92-PRIMARY-01, subcase P92.1, check profile D08).
//
// What is checked here in human words. The encoder model is frozen and
// learns nothing. A DISCRETE MEMORY learns: the native tokenizer gathers its
// merges on eight training inputs, and the native memory module puts eight
// lessons "what to do first, what later" into its index of close examples.
// Then the ordinary consumer, the real product flow factory, must
// choose this trained module and return exactly its saved answer.
//
// The measured defect named by the card itself (line 16): the factory by default
// searches for a module not by the topic of the training but by the name of the subphase. The live code of the product
// 18.CapabilityTraining/DefaultLogicalCapabilityTrainer.cs, line 7317 of the working
// tree (line 7303 in the snapshot of the card 6e58d068db):
//     _unitDomainTag = string.IsNullOrWhiteSpace(unitDomainTag) ? subPhaseId : unitDomainTag;
// The subphase here is "plan", and the topic of the trained module is "orchestration". The registry
// compares the topic strictly (21.AgentInfrastructure/Logical/InMemoryLogicalUnitRegistry.cs,
// lines 269-279), so the search does not find the module and the flow silently goes to
// the standard fallback path. The correction is to pass the topic of the training explicitly.
//
// The boundaries of the rights: the product code, the card and foreign experiments are not changed. All files
// of this host are written with a line feed without a carriage return.

namespace P9201Experiment;

using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using AgentInfrastructure.Logical;
using Tokenizer;
using TransformerModel;
using TransformerModel.Config;

// One row of the training or the examination set U-OR.
internal sealed record Lesson(string Id, string Input, string Route, string Steps);

// One observed answer of the ordinary consumer to one input.
internal sealed record Observation(
    string Arm,
    string Kind,
    string RowId,
    string Input,
    string GoldSteps,
    string FlowType,
    string Verdict,
    string FirstLine,
    string FullHumanResult,
    bool Correct,
    string SelectedUnitId,
    string RetrievalUnitSelected,
    string Confidence,
    string ErrorCode);

// The score of one arm next to the threshold of degeneration.
internal sealed record ArmScore(
    string arm,
    string[] flow_types,
    int train_controls_correct,
    int train_controls_total,
    int train_controls_degenerate_threshold,
    int exam_correct,
    int exam_total,
    int exam_degenerate_threshold,
    bool answer_is_constant,
    string[] distinct_answers,
    string[] selected_unit_ids,
    string[] confidences,
    string[] verdicts);

internal static class Program
{
    // The immutable settings of the experiment are taken from the passport and from the set U-OR.
    private const string UnitId = "P92-memory";
    private const string DomainTag = "orchestration";
    private const string PhaseId = "P92";
    private const string SubPhaseId = "plan";
    private const string TaskType = "orchestration";
    private const string PredicateId = "ordered_steps";
    private const string RunId = "p9201-attempt-0001";
    private const string Version = "1.0.0";
    private const string ControlKind = "контроль сохранности памяти";
    private const string ExamKind = "независимый экзамен";

    // The fallback flow checks its own name of the request, so in ALL arms
    // exactly its canonical name is used: otherwise the standard fallback path
    // would refuse, and we would record a refusal instead of a real fallback answer.
    // The source of the check: 21.AgentInfrastructure/Logical/UniversalNineNodeDevelopmentFlow.cs,
    // lines 202-214.
    private const string FlowId = UniversalNineNodeDevelopmentFlow.FlowIdPrefix + "-" + SubPhaseId;
    private const string ScenarioId = UniversalNineNodeDevelopmentFlow.ScenarioIdPrefix + "-" + SubPhaseId;

    private static readonly JsonSerializerOptions Json = new()
    {
        WriteIndented = true,
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    // Eight lessons and four exams verbatim from the set U-OR
    // (docs/plans/replanning-possible-diffs/experimets/35-P-fixture-packs.md,
    // lines 54-65). The performer does not change the set and does not add rows.
    private static readonly Lesson[] Train =
    [
        new("u1", "review code then implement change", "review-first", "review,implement"),
        new("u2", "inspect code then implement change", "review-first", "review,implement"),
        new("u3", "review module before editing it", "review-first", "review,implement"),
        new("u4", "inspect module before editing it", "review-first", "review,implement"),
        new("u5", "implement change then review code", "build-first", "implement,review"),
        new("u6", "implement change then inspect code", "build-first", "implement,review"),
        new("u7", "edit module before reviewing it", "build-first", "implement,review"),
        new("u8", "edit module before inspecting it", "build-first", "implement,review")
    ];

    private static readonly Lesson[] Exam =
    [
        new("e1", "review code before implementing change", "review-first", "review,implement"),
        new("e2", "inspect code before implementing change", "review-first", "review,implement"),
        new("e3", "implement change before reviewing code", "build-first", "implement,review"),
        new("e4", "implement change before inspecting code", "build-first", "implement,review")
    ];

    private static int Main(string[] args)
    {
        var resultRoot = args.Length > 0 ? args[0] : Path.Combine(AppContext.BaseDirectory, "results/attempt-0001");
        Directory.CreateDirectory(resultRoot);
        var wall = Stopwatch.StartNew();
        var process = Process.GetCurrentProcess();
        var allocatedAtStart = GC.GetTotalAllocatedBytes();
        var cpuAtStart = process.TotalProcessorTime;

        // The counters of the actual expense. The calls of the encoder are counted by the live
        // code: one Embed per lesson when the memory is trained
        // (18.CapabilityTraining/LlmIngredientLogicalUnits.cs, line 152) and one
        // Embed per request that really reached the memory (line 258).
        var flowExecutions = 0;
        var factoryCreateCalls = 0;
        var registrations = 0;
        var encoderEmbedCalls = 0;

        // Step 1. One frozen encoder V320/C128/H32/L1/Q4/KV2/FF64.
        // The constructor does not accept a random seed, so the weights of this run
        // are random: the full snapshot is saved at once, and the reproduction takes
        // exactly these bytes. This is an observation of the infrastructure and not training.
        var config = new ModelConfig
        {
            VocabSize = 320,
            ContextLen = 128,
            HiddenDim = 32,
            NumLayers = 1,
            NumHeads = 4,
            NumKvHeads = 2,
            FfnHiddenDim = 64
        };
        var model = new LlmModel(config);
        var frozenCheckpoint = Path.Combine(resultRoot, "frozen-model.bin");
        model.SaveCheckpoint(frozenCheckpoint);
        var frozenSha = Sha256OfFile(frozenCheckpoint);

        // Step 2. The tokenizer is trained ONLY on the eight training inputs: this is
        // the real training of its own learner (the set of merges), there are zero neural
        // updates at that.
        var tokenizer = new BpeTokenizer();
        var tokenizerCorpus = string.Join(' ', Train.Select(lesson => lesson.Input));
        var bpeClock = Stopwatch.StartNew();
        tokenizer.Train(tokenizerCorpus, 320);
        bpeClock.Stop();
        var tokenizerPath = Path.Combine(resultRoot, "tokenizer.json");
        tokenizer.Save(tokenizerPath);
        var tokenizerSha = Sha256OfFile(tokenizerPath);

        // Step 3. The negative control of a cold start: the native training of the memory
        // on an empty list must refuse with its code and not return an empty
        // module. This is an honest observation "there is no trained instance yet".
        var emptyTrain = TransformerEmbeddingKnnLogicalUnit<string>.Train(
            UnitId + "-empty",
            DefaultLogicalCapabilityTrainer.GeneratedCapabilityUnitRole,
            DomainTag,
            model,
            tokenizer,
            []);
        var coldControl = new
        {
            check = "родное обучение памяти на пустом списке уроков",
            refused = !emptyTrain.IsSuccess,
            error_code = emptyTrain.ErrorCode ?? string.Empty,
            meaning = "обученного экземпляра до обучения нет; пустая память не притворяется работающей"
        };

        // Step 4. Two registries. In the first there is no trained module at all: this is arm A
        // and at the same time the "cold before" by the set U-OR. In the second the module is there.
        var registryWithoutUnit = new InMemoryLogicalUnitRegistry();
        var registryWithUnit = new InMemoryLogicalUnitRegistry();

        // Step 5. The real training of the memory: one set of eight lessons in one
        // call of the native writer. The mapping of the lesson fields is carried over as a COPY from
        // the private product corpus builder
        // (18.CapabilityTraining/DefaultLogicalCapabilityTrainer.cs, lines
        // 3508-3516: ExampleId, TrainingText, OutputText, PredicateIds, DomainTags).
        // The private BuildKnnTrainingCorpus and the internal projector of the corpus are not
        // called here, and the accessibility of the product does not change, as the card requires.
        var runtimeExamples = Train
            .Select(lesson => new TransformerKnnTrainingExample<string>(
                lesson.Id,
                lesson.Input,
                lesson.Steps,
                [PredicateId],
                [DomainTag]))
            .ToArray();

        // The call of the native memory writer is carried over as a COPY from the product place
        // (the same file, lines 977-983): the identifier, the role, the topic, the model,
        // the tokenizer, the list of lessons.
        var fitClock = Stopwatch.StartNew();
        var trained = TransformerEmbeddingKnnLogicalUnit<string>.Train(
            UnitId,
            DefaultLogicalCapabilityTrainer.GeneratedCapabilityUnitRole,
            DomainTag,
            model,
            tokenizer,
            runtimeExamples);
        fitClock.Stop();
        if (!trained.IsSuccess || trained.Value is null)
        {
            WriteLf(Path.Combine(resultRoot, "status.json"), JsonSerializer.Serialize(new
            {
                execution_status = "FAILED",
                stage = "обучение памяти",
                error_code = trained.ErrorCode ?? string.Empty,
                error_message = trained.ErrorMessage ?? string.Empty
            }, Json) + "\n");
            return 2;
        }

        encoderEmbedCalls += runtimeExamples.Length;
        var memory = trained.Value!;
        var manifest = memory.Manifest;

        // Step 6. The registration of the trained module exactly by the product conditions
        // (the same file, lines 1139-1147): the role "generated-capability", the topic
        // of the training, the trust "on trial". The fitness is not weakened.
        var registration = registryWithUnit.Register<string, string>(
            UnitId,
            DefaultLogicalCapabilityTrainer.GeneratedCapabilityUnitRole,
            DomainTag,
            Version,
            LogicalUnitTrustState.Probationary,
            isLearned: false,
            memory);
        if (!registration.IsSuccess || registration.Value is null)
        {
            WriteLf(Path.Combine(resultRoot, "status.json"), JsonSerializer.Serialize(new
            {
                execution_status = "FAILED",
                stage = "регистрация обученного модуля",
                error_code = registration.ErrorCode ?? string.Empty,
                error_message = registration.ErrorMessage ?? string.Empty
            }, Json) + "\n");
            return 3;
        }

        registrations++;
        var descriptor = registration.Value!;

        // Step 7. Four cheap probes of the registry without executing the flow. They directly
        // show the root of the defect: the topic "plan" does not find the module, the topic
        // "orchestration" does.
        var probes = new[]
        {
            Probe("реестр без модуля, тема «plan»", registryWithoutUnit, SubPhaseId),
            Probe("реестр без модуля, тема «orchestration»", registryWithoutUnit, DomainTag),
            Probe("реестр с модулем, тема «plan» (поведение фабрики по умолчанию)", registryWithUnit, SubPhaseId),
            Probe("реестр с модулем, тема «orchestration» (после исправления)", registryWithUnit, DomainTag)
        };

        // Step 8. Three arms. The order is important: first the fallback path, then the defect,
        // then the correction. Inside an arm first eight controls of the preservation
        // of the memory, then four independent exams: the check of the preservation
        // is performed right after the intervention, before any restoration.
        var flags = new LogicalExecutionFlags();
        var metadata = new Dictionary<string, object>(StringComparer.Ordinal);

        // Arm A: there is no module in the registry. The topic is passed explicitly, so the fallback
        // path is standard here and not an artificial miss.
        var factoryA = new GeneratedCapabilityFlowFactory(
            PhaseId, SubPhaseId, TaskType, [DomainTag], [PredicateId], DomainTag, string.Empty);
        var armA = RunArm(
            "A: реестр без обученного модуля (холодное до)",
            factoryA, registryWithoutUnit, flags, metadata,
            ref flowExecutions, ref factoryCreateCalls);

        // Arm B before the correction: the module IS in the registry, but the topic of the training is not
        // passed: the factory substitutes the name of the subphase "plan" itself.
        var factoryBefore = new GeneratedCapabilityFlowFactory(
            PhaseId, SubPhaseId, TaskType, [DomainTag], [PredicateId]);
        var armBefore = RunArm(
            "B до исправления: тема обучения не передана",
            factoryBefore, registryWithUnit, flags, metadata,
            ref flowExecutions, ref factoryCreateCalls);

        // Arm B after the correction: the same memory, the same registry, the same set
        // of inputs in the same order; there is exactly one difference, the topic is passed explicitly.
        var factoryAfter = new GeneratedCapabilityFlowFactory(
            PhaseId, SubPhaseId, TaskType, [DomainTag], [PredicateId], DomainTag, string.Empty);
        var armAfter = RunArm(
            "B после исправления: тема обучения передана явно",
            factoryAfter, registryWithUnit, flags, metadata,
            ref flowExecutions, ref factoryCreateCalls);
        encoderEmbedCalls += armAfter.Count(observation =>
            string.Equals(observation.RetrievalUnitSelected, "True", StringComparison.Ordinal));

        // Step 9. The proof of the freezing: the snapshot of the weights is taken again and
        // compared by the fingerprint with the first one. The tokenizer is compared the same way.
        var afterCheckpoint = Path.Combine(resultRoot, "frozen-model-after.bin");
        model.SaveCheckpoint(afterCheckpoint);
        var frozenShaAfter = Sha256OfFile(afterCheckpoint);
        var tokenizerAfterPath = Path.Combine(resultRoot, "tokenizer-after.json");
        tokenizer.Save(tokenizerAfterPath);
        var tokenizerShaAfter = Sha256OfFile(tokenizerAfterPath);

        wall.Stop();
        process.Refresh();
        var allocated = GC.GetTotalAllocatedBytes() - allocatedAtStart;
        var cpu = process.TotalProcessorTime - cpuAtStart;

        var armAScore = Score(armA);
        var armBeforeScore = Score(armBefore);
        var armAfterScore = Score(armAfter);

        // Step 10. All observations go to the disk. What is absent stays absent.
        WriteLf(Path.Combine(resultRoot, "inputs.json"), JsonSerializer.Serialize(new
        {
            fixture = "U-OR, набор 35-P-fixture-packs.md, строки 54-65",
            train = Train,
            exam = Exam,
            readout_per_arm = "восемь контролей сохранности памяти, затем четыре независимых экзамена",
            tokenizer_corpus = tokenizerCorpus,
            tokenizer_corpus_note = "только восемь учебных входов; правильные ответы в обучение токенизатора не попадают"
        }, Json) + "\n");

        WriteLf(Path.Combine(resultRoot, "gold.json"), JsonSerializer.Serialize(new
        {
            labels = new[] { "review,implement", "implement,review" },
            train_label_balance = "четыре «сначала проверить» и четыре «сначала сделать»",
            exam_label_balance = "два «сначала проверить» и два «сначала сделать»",
            degenerate_threshold_train = "4 из 8 при постоянном ответе",
            degenerate_threshold_exam = "2 из 4 при постоянном ответе"
        }, Json) + "\n");

        WriteLf(Path.Combine(resultRoot, "model.json"), JsonSerializer.Serialize(new
        {
            config = new
            {
                vocab_size = config.VocabSize,
                context_len = config.ContextLen,
                hidden_dim = config.HiddenDim,
                num_layers = config.NumLayers,
                num_heads = config.NumHeads,
                num_kv_heads = config.NumKvHeads,
                ffn_hidden_dim = config.FfnHiddenDim,
                head_dim = config.HeadDim
            },
            frozen_checkpoint_sha256_before = frozenSha,
            frozen_checkpoint_sha256_after = frozenShaAfter,
            frozen_proven = string.Equals(frozenSha, frozenShaAfter, StringComparison.Ordinal),
            tokenizer_sha256_before = tokenizerSha,
            tokenizer_sha256_after = tokenizerShaAfter,
            tokenizer_unchanged_during_readout = string.Equals(tokenizerSha, tokenizerShaAfter, StringComparison.Ordinal),
            seed_note = "конструктор модели не принимает зерно случайности; веса этого прогона закреплены сохранённым снимком",
            embedding_max_len = Math.Min(64, config.ContextLen),
            index_parameters = "HNSW m=8, efConstruction=32, efSearch=16 — родные значения внутри модуля памяти"
        }, Json) + "\n");

        WriteLf(Path.Combine(resultRoot, "before.json"), JsonSerializer.Serialize(new
        {
            stage = "до обучения памяти и до её регистрации",
            cold_control = coldControl,
            cold_readout_is_arm_a = true,
            cold_readout_note = "те же двенадцать входов исполняются в плече A: обученного модуля в реестре нет, поэтому обычный потребитель уходит в штатный запасной поток",
            registry_probes = probes,
            observations = armA
        }, Json) + "\n");

        WriteLf(Path.Combine(resultRoot, "arms.json"), JsonSerializer.Serialize(new
        {
            arm_a = armA,
            arm_b_before_fix = armBefore,
            arm_b_after_fix = armAfter
        }, Json) + "\n");

        WriteLf(Path.Combine(resultRoot, "after.json"), JsonSerializer.Serialize(new
        {
            stage = "после обучения памяти, регистрации и трёх плеч",
            unit_manifest = new
            {
                ingredient_ids = manifest.IngredientIds,
                training_example_count = manifest.TrainingExampleCount,
                vector_dimensions = manifest.VectorDimensions,
                lora_adapter_count = manifest.LoraAdapterCount,
                dpo_step_count = manifest.DpoStepCount
            },
            registration = new
            {
                unit_id = descriptor.UnitId,
                unit_role = descriptor.UnitRole,
                domain_tag = descriptor.DomainTag,
                version = descriptor.Version,
                trust_state = descriptor.TrustState.ToString(),
                is_learned_flag = descriptor.IsLearned,
                is_learned_note = "продукт регистрирует этот модуль с тем же значением false (строка 1146 источника): признак относится к нейронному обучению, а не к обученной памяти",
                registration_order = descriptor.RegistrationOrder
            }
        }, Json) + "\n");

        WriteLf(Path.Combine(resultRoot, "metrics.json"), JsonSerializer.Serialize(new
        {
            domain = "оркестрация: порядок действий «проверить» и «сделать»",
            mechanism = "дискретная память близких примеров внутри обычного потребителя — настоящей продуктовой фабрики потока",
            arms = new[] { armAScore, armBeforeScore, armAfterScore },
            budget = new
            {
                flow_executions_planned = 24,
                flow_executions_actual = flowExecutions,
                flow_executions_deviation_reason = "паспорт планировал два плеча по двенадцать; владелец отдельно потребовал измерить ДО исправления и ПОСЛЕ, поэтому плечей три",
                factory_create_calls_planned = 2,
                factory_create_calls_actual = factoryCreateCalls,
                registrations_planned = 1,
                registrations_actual = registrations,
                encoder_embed_calls_planned_cap = 20,
                encoder_embed_calls_actual = encoderEmbedCalls,
                encoder_embed_calls_source = "выведено по живому коду: один Embed на урок при обучении (строка 152) и один Embed на запрос, дошедший до памяти (строка 258); прямого счётчика внутри продукта нет и он не добавлялся",
                gradient_updates = 0,
                memory_fit_calls = 1,
                memory_fit_lessons = runtimeExamples.Length,
                tokenizer_fit_calls = 1
            },
            resources = new
            {
                wall_seconds = Math.Round(wall.Elapsed.TotalSeconds, 3),
                cpu_seconds = Math.Round(cpu.TotalSeconds, 3),
                allocated_bytes = allocated,
                peak_working_set_bytes = process.PeakWorkingSet64,
                memory_fit_ms = Math.Round(fitClock.Elapsed.TotalMilliseconds, 3),
                tokenizer_fit_ms = Math.Round(bpeClock.Elapsed.TotalMilliseconds, 3),
                note = "один прогон; причинность различий по времени не устанавливается"
            },
            model_layers = new
            {
                total = config.NumLayers,
                trainable_in_this_experiment = 0,
                note = "кодировщик заморожен; обучались токенизатор и память"
            },
            unit_flow_levels = new
            {
                arm_a_executed = "уровень потока, затем девять его узлов",
                arm_b_before_fix_executed = "уровень потока, затем девять его узлов: дефект увёл в запасной путь",
                arm_b_after_fix_executed = "уровень потока, затем один обученный модуль памяти",
                depth_before_fix = 2,
                depth_after_fix = 2
            }
        }, Json) + "\n");

        WriteLf(Path.Combine(resultRoot, "comparison.json"), JsonSerializer.Serialize(new
        {
            single_factor = "передана ли фабрике тема обучения модуля",
            identical_between_arms = "та же замороженная модель, тот же токенизатор, та же обученная память, тот же реестр, те же двенадцать входов в том же порядке, то же имя запроса потока",
            arm_a_fallback = armAScore,
            before_fix = armBeforeScore,
            after_fix = armAfterScore,
            registry_probes = probes
        }, Json) + "\n");

        WriteLf(Path.Combine(resultRoot, "status.json"), JsonSerializer.Serialize(new
        {
            card = "P92-PRIMARY-01",
            subcase = "P92.1",
            domain_profile = "D08",
            execution_status = "COMPLETED",
            learning_performed = new
            {
                tokenizer_merges_learned_from_train_inputs = true,
                memory_lessons_learned = runtimeExamples.Length,
                neural_updates = 0,
                writer = "TransformerEmbeddingKnnLogicalUnit<string>.Train",
                state = "указатель близких примеров и таблица уроков внутри модуля плюс запись в реестре",
                consumer = "GeneratedCapabilityFlowFactory.Create -> GeneratedCapabilityFlow.ExecuteAsync"
            },
            gold_never_substituted = "правильный ответ в ответы плеч не подставлялся: он сравнивался с тем, что вернул поток",
            attempt = "attempt-0001"
        }, Json) + "\n");

        Console.WriteLine($"плечо A (запасной путь): контроли {armAScore.train_controls_correct}/8, экзамен {armAScore.exam_correct}/4, потоки {string.Join('|', armAScore.flow_types)}");
        Console.WriteLine($"плечо B до исправления: контроли {armBeforeScore.train_controls_correct}/8, экзамен {armBeforeScore.exam_correct}/4, потоки {string.Join('|', armBeforeScore.flow_types)}");
        Console.WriteLine($"плечо B после исправления: контроли {armAfterScore.train_controls_correct}/8, экзамен {armAfterScore.exam_correct}/4, потоки {string.Join('|', armAfterScore.flow_types)}");
        Console.WriteLine($"порог вырождения: контроли 4/8, экзамен 2/4; постоянный ответ: A={armAScore.answer_is_constant}, до={armBeforeScore.answer_is_constant}, после={armAfterScore.answer_is_constant}");
        Console.WriteLine($"выбранный модуль после исправления: {string.Join('|', armAfterScore.selected_unit_ids)}; уверенность {string.Join('|', armAfterScore.confidences)}");
        Console.WriteLine($"заморозка доказана: {string.Equals(frozenSha, frozenShaAfter, StringComparison.Ordinal)}; вызовов кодировщика {encoderEmbedCalls}; потоков {flowExecutions}");
        return 0;
    }

    // One probe of the registry without executing the flow: whether a module was found by such a topic.
    private static object Probe(string label, InMemoryLogicalUnitRegistry registry, string domainTag)
    {
        var resolved = registry.ResolveLatest<string, string>(
            DefaultLogicalCapabilityTrainer.GeneratedCapabilityUnitRole,
            domainTag,
            LogicalUnitTrustState.Probationary);
        return new
        {
            probe = label,
            domain_tag_used = domainTag,
            found = resolved.IsSuccess,
            error_message = resolved.IsSuccess ? string.Empty : resolved.ErrorMessage ?? string.Empty
        };
    }

    // One arm: the real factory creates the flow once, then it executes
    // twelve inputs, eight preservation controls and four exams.
    private static List<Observation> RunArm(
        string arm,
        GeneratedCapabilityFlowFactory factory,
        InMemoryLogicalUnitRegistry registry,
        LogicalExecutionFlags flags,
        IReadOnlyDictionary<string, object> metadata,
        ref int flowExecutions,
        ref int factoryCreateCalls)
    {
        var observations = new List<Observation>();
        var rows = Train.Select(lesson => (Kind: ControlKind, Lesson: lesson))
            .Concat(Exam.Select(lesson => (Kind: ExamKind, Lesson: lesson)))
            .ToArray();

        var created = factory.Create(new LogicalFlowFactoryRequest(RunId, flags, registry, metadata));
        factoryCreateCalls++;
        if (!created.IsSuccess || created.Value is null)
        {
            foreach (var row in rows)
            {
                observations.Add(new Observation(
                    arm, row.Kind, row.Lesson.Id, row.Lesson.Input, row.Lesson.Steps,
                    "поток не создан", "FACTORY_FAILED", string.Empty, string.Empty,
                    false, string.Empty, string.Empty, string.Empty, created.ErrorCode ?? string.Empty));
            }

            return observations;
        }

        var flow = created.Value!;
        var flowType = flow.GetType().Name;

        foreach (var row in rows)
        {
            var executed = flow.ExecuteAsync(new LogicalFlowRequest<string>(
                RunId, FlowId, ScenarioId, row.Lesson.Input, flags, metadata)).GetAwaiter().GetResult();
            flowExecutions++;

            if (!executed.IsSuccess || executed.Value is null)
            {
                observations.Add(new Observation(
                    arm, row.Kind, row.Lesson.Id, row.Lesson.Input, row.Lesson.Steps,
                    flowType, "FLOW_FAILED", string.Empty, string.Empty,
                    false, string.Empty, string.Empty, string.Empty, executed.ErrorCode ?? string.Empty));
                continue;
            }

            var result = executed.Value!;
            var human = (result.FinalHumanResult ?? string.Empty).Replace("\r\n", "\n", StringComparison.Ordinal);
            var firstLine = human
                .Split('\n')
                .FirstOrDefault(line => !string.IsNullOrWhiteSpace(line))?.Trim() ?? string.Empty;
            result.Metrics.TryGetValue("retrieval_unit_id", out var selectedUnitId);
            result.Metrics.TryGetValue("retrieval_unit_selected", out var selected);
            result.Metrics.TryGetValue("retrieval_unit_confidence", out var confidence);

            observations.Add(new Observation(
                arm,
                row.Kind,
                row.Lesson.Id,
                row.Lesson.Input,
                row.Lesson.Steps,
                flowType,
                result.OverallVerdict,
                firstLine,
                human,
                string.Equals(firstLine, row.Lesson.Steps, StringComparison.Ordinal),
                selectedUnitId ?? string.Empty,
                selected ?? string.Empty,
                confidence ?? string.Empty,
                string.Empty));
        }

        return observations;
    }

    // The score of one arm: the right controls, the right exams, the degeneration.
    private static ArmScore Score(List<Observation> observations)
    {
        var controls = observations.Where(row => row.Kind == ControlKind).ToArray();
        var exams = observations.Where(row => row.Kind == ExamKind).ToArray();
        var distinctAnswers = observations.Select(row => row.FirstLine).Distinct(StringComparer.Ordinal).ToArray();
        return new ArmScore(
            observations.FirstOrDefault()?.Arm ?? string.Empty,
            observations.Select(row => row.FlowType).Distinct(StringComparer.Ordinal).ToArray(),
            controls.Count(row => row.Correct),
            controls.Length,
            4,
            exams.Count(row => row.Correct),
            exams.Length,
            2,
            distinctAnswers.Length <= 1,
            distinctAnswers,
            observations.Select(row => row.SelectedUnitId).Distinct(StringComparer.Ordinal).ToArray(),
            observations.Select(row => row.Confidence).Distinct(StringComparer.Ordinal).ToArray(),
            observations.Select(row => row.Verdict).Distinct(StringComparer.Ordinal).ToArray());
    }

    private static string Sha256OfFile(string path)
        => Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path))).ToLowerInvariant();

    // All files are written with a line feed without a carriage return.
    private static void WriteLf(string path, string text)
        => File.WriteAllText(
            path,
            text.Replace("\r\n", "\n", StringComparison.Ordinal).Replace("\r", "\n", StringComparison.Ordinal),
            new UTF8Encoding(false));
}
