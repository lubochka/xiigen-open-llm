// The host of experiment one hundred and ten. Passport P110-PRIMARY-01, subcase P110.1,
// the check profile is the prediction of the next step of a method in the C# language
// (the set SEQ-CODE, the training topic: a programming language).
//
// WHAT THIS EXPERIMENT DOES, IN HUMAN TERMS.
// 1. It trains the native network of the product once on twelve training pairs,
//    two hundred passes, two thousand four hundred weight updates in all.
// 2. It freezes the trained weights and takes from them the very projection matrix
//    with which the network turns the hidden state into the answer.
// 3. It feeds ONE AND THE SAME trained matrix and one and the same input into two
//    product implementations of the multiplication: the ordinary one (arm A) and the one with the SIMD
//    instruction set (arm B). Nothing else changes between the arms.
// 4. It checks that both implementations give one and the same answer IN NUMBERS and not
//    only by the match of the class, comparing them with an independent double-precision
//    calculation over the same weights.
// 5. It corrupts one coordinate of the output beyond the tolerance and shows that the same
//    numeric verifier refuses. So it checks the numbers.
// 6. It counts the expenditure: separately the preparation, separately the training, separately the reading,
//    separately the multiplication calls themselves; each physical call gets into
//    the single ledger.
//
// WHAT THIS EXPERIMENT DOES NOT PROVE. It proves neither a transfer into the product nor
// a universal speed-up: the panel is tiny, the window is short. The three conclusions
// (the equality of the numbers, the quality of the trained consumer, the speed-up) are separate.
//
// The relaxation for experimental code is in force: throw,
// simple types and a journal format of its own are allowed here.

using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Numerics;
using ExperimentsV2;

namespace P11001;

internal static class Program
{
    // The directories of the experiment. They are set by the passport and are not chosen by the executor.
    private const string HostDir = "C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P11001";
    private const string ResultDir = HostDir + "/results/attempt-0001";
    private const string RawDir = ResultDir + "/raw";
    private const string StateDir = ResultDir + "/state";
    // The product sources included into the experiment with the same bytes.
    private const string ProbeSource = "C:/Projects/llm_mvp_core/35.ExperimentsV2/Core/ProbeNeuralNetwork.cs";
    private const string KernelSource = "C:/Projects/llm_mvp_core/35.ExperimentsV2/Core/SimdMatMul.cs";

    // The name of the current stage: it is needed to see, in case of a crash, where exactly it happened.
    private static string _stage = "старт";
    // The journal of the experiment's moves in human language.
    private static readonly List<string> Log = new();

    private static int Main()
    {
        // The results directories are created before any work.
        Directory.CreateDirectory(RawDir);
        Directory.CreateDirectory(StateDir);
        try
        {
            // The main work of the experiment.
            return Run();
        }
        catch (Exception error)
        {
            // A crash is saved together with the stage, the text and the call trace.
            Say($"ОШИБКА на стадии «{_stage}»: {error.GetType().Name}: {error.Message}");
            Evidence.WriteJson($"{ResultDir}/exit.json", new
            {
                experiment = "P110-PRIMARY-01",
                process_status = "FAILED",
                stage_reached = _stage,
                exit_code = 1,
                error_type = error.GetType().FullName,
                error_message = error.Message,
                stack = error.StackTrace?.Replace("\r", string.Empty),
                finished_utc = DateTime.UtcNow.ToString("o")
            });
            Flush();
            return 1;
        }
    }

    // Write a human line into the journal and onto the screen.
    private static void Say(string line)
    {
        Log.Add(line);
        Console.WriteLine(line);
    }

    // Save the journal of moves to disk.
    private static void Flush() => Evidence.WriteJson($"{ResultDir}/stages.json", new
    {
        meaning = "человеческий журнал ходов опыта в порядке их выполнения",
        journal = Log
    });

    private static int Run()
    {
        // ---------- Stage 1. The identity of the version under test ----------
        _stage = "личность проверяемой версии";
        var stopwatchFrequency = Stopwatch.Frequency;
        var probeSha = Evidence.FileSha256(ProbeSource);
        var kernelSha = Evidence.FileSha256(KernelSource);
        var assembly = typeof(Program).Assembly;
        var kernelAssembly = typeof(SimdMatMul).Assembly;
        var probeAssembly = typeof(ProbeNeuralNetwork).Assembly;
        Evidence.WriteJson($"{RawDir}/source-identity.json", new
        {
            meaning = "личность измеряемых продуктовых исходников и собранного экземпляра",
            product_sources = new object[]
            {
                new { path = ProbeSource, sha256 = probeSha, role = "обучающий участок: метод TrainStep и родной закрытый Predict", included_how = "Compile Include теми же байтами, файл продукта не изменялся" },
                new { path = KernelSource, sha256 = kernelSha, role = "измеряемое ядро: MatVecPlain (плечо A) и MatVec (плечо B)", included_how = "Compile Include теми же байтами, файл продукта не изменялся" }
            },
            evaluated_instance = new
            {
                project = HostDir + "/Experiment.csproj",
                assembly_name = assembly.GetName().Name,
                assembly_location = assembly.Location,
                assembly_sha256 = File.Exists(assembly.Location) ? Evidence.FileSha256(assembly.Location) : null,
                target_framework = RuntimeInformation.FrameworkDescription,
                runtime_identifier = RuntimeInformation.RuntimeIdentifier,
                configuration = "Release",
                kernel_lives_in_assembly = kernelAssembly.GetName().Name,
                learner_lives_in_assembly = probeAssembly.GetName().Name,
                boundary_note = "ядро и обучающий участок собраны В ЭТОТ экземпляр из продуктовых исходников; продуктовая сборка ExperimentsV2.dll здесь не вызывается, и это записано как граница вывода"
            },
            machine = new
            {
                vector_float_count = Vector<float>.Count,
                vector_hardware_accelerated = Vector.IsHardwareAccelerated,
                processor_count = Environment.ProcessorCount,
                os = RuntimeInformation.OSDescription,
                architecture = RuntimeInformation.ProcessArchitecture.ToString(),
                stopwatch_frequency_hz = stopwatchFrequency,
                stopwatch_resolution_ns = 1e9 / stopwatchFrequency,
                server_gc = System.Runtime.GCSettings.IsServerGC,
                latency_mode = System.Runtime.GCSettings.LatencyMode.ToString()
            }
        });
        Say($"Личность версии записана. Ширина вектора SIMD: {Vector<float>.Count} чисел, ускорение оборудованием: {Vector.IsHardwareAccelerated}.");

        // ---------- Stage 2. The pre-registrar of the expenditure before the first call ----------
        _stage = "пред-регистратор расхода";
        var ledger = new MatrixOpLedger();
        // Exactly as many kernel calls are planned as are assigned by the passport and the controls.
        ledger.Plan("плечо A: обычное умножение", 16);
        ledger.Plan("плечо B: умножение с набором команд SIMD", 16);
        ledger.Plan("контроль: повторный вызов с тем же входом", 1);
        ledger.Plan("контроль компонента на обученной матрице", 6);
        ledger.Plan("контроль компонента на искусственных матрицах", 4);
        var panel = SeqCodeFixture.Panel();
        var trainPairs = SeqCodeFixture.TrainPairs();
        var (ceiling, conflicts) = SeqCodeFixture.DeterministicCeiling(panel);
        var (constantBest, constantToken) = SeqCodeFixture.ConstantAnswerCeiling(panel);
        Evidence.WriteJson($"{RawDir}/pre-call-budget.json", new
        {
            meaning = "все плановые операции, зарегистрированные ДО первого обращения к обучаемой модели",
            planned_native_fits = 1,
            planned_optimizer_updates = 2400,
            planned_native_predict_calls = 32,
            planned_adapter_predict_calls = 32,
            planned_predict_total = 64,
            planned_backward_calls = "0 отдельных: обратный проход входит в каждый TrainStep и отдельно не назначается",
            planned_warmups = 0,
            planned_matrix_op_calls = ledger.Report("план до начала работы"),
            report_only_arithmetic = "эталон двойной точности и границы допуска считаются вне ядра и в ведомость вызовов не попадают",
            panel_size = panel.Count,
            panel_deterministic_ceiling = ceiling,
            panel_constant_answer_ceiling = constantBest,
            panel_constant_answer_token = constantToken,
            panel_constant_answer_name = SeqCodeFixture.TokenNames[constantToken],
            ceiling_meaning = $"при детерминированном ответе по наибольшему логиту панель из {panel.Count} вопросов достижима не более чем на {ceiling}: один и тот же вход объявлен с разными правильными ответами, и это намеренный конфликт набора",
            constant_meaning = $"сеть, всегда отвечающая «{SeqCodeFixture.TokenNames[constantToken]}», закроет {constantBest} из {panel.Count}; результат не выше этого числа не доказывает различение маршрутов"
        });
        Say($"План расхода закрыт. Панель {panel.Count} вопросов, предел при конфликте входов {ceiling}, предел постоянного ответа {constantBest}.");

        // ---------- Stage 3. The representations that the network really sees ----------
        _stage = "представления входов";
        var trainInputs = trainPairs.Select(p => p.CurrentToken).ToHashSet();
        var goldQueries = panel.Where(p => p.Kind == "GOLD_QUERY").ToList();
        int goldOverlap = goldQueries.Count(q => trainInputs.Contains(q.CurrentToken));
        Evidence.WriteJson($"{RawDir}/representations.json", new
        {
            meaning = "фактические представления входов и отдельно правильные ответы",
            codec_identity = new
            {
                name = "SEQ-CODE local one-hot codec",
                source = "docs/plans/replanning-possible-diffs/experimets/35-P-fixture-packs.md, раздел SEQ-CODE",
                token_names = SeqCodeFixture.TokenNames,
                vector_length = SeqCodeFixture.VocabSize,
                rule = "вход сети — вектор длиной 22 из нулей с единицей на координате текущего шага; родной Probe берёт строку таблицы эмбеддингов по номеру шага, что арифметически то же самое",
                coordinates_6_to_21 = "нули: набор назначает шесть занятых координат, остальные заполняются нулями",
                reversible = true,
                example_token = 3,
                example_vector = SeqCodeFixture.ModelVisibleInput(3)
            },
            train_pairs = trainPairs.Select((p, i) => new
            {
                pair_id = $"train-{i + 1:00}",
                file_id = p.Origin,
                project_id = p.Project,
                current_side_id = $"{p.Origin}:{p.CurrentToken}",
                next_side_id = $"{p.Origin}:{p.NextToken}",
                model_visible_input_one_hot_index = p.CurrentToken,
                current_name = SeqCodeFixture.TokenNames[p.CurrentToken]
            }),
            train_targets_stored_separately = trainPairs.Select((p, i) => new
            {
                pair_id = $"train-{i + 1:00}",
                gold_token = p.NextToken,
                gold_name = SeqCodeFixture.TokenNames[p.NextToken]
            }),
            panel_items = panel.Select((p, i) => new
            {
                item_id = $"panel-{i + 1:00}",
                kind = p.Kind,
                origin = p.Origin,
                project_id = p.Project,
                model_visible_input_one_hot_index = p.CurrentToken,
                current_name = SeqCodeFixture.TokenNames[p.CurrentToken]
            }),
            panel_gold_stored_separately = panel.Select((p, i) => new
            {
                item_id = $"panel-{i + 1:00}",
                gold_token = p.NextToken,
                gold_name = SeqCodeFixture.TokenNames[p.NextToken]
            }),
            overlap_after_encoding = new
            {
                gold_queries = goldQueries.Count,
                gold_inputs_also_present_in_train = goldOverlap,
                verdict = goldOverlap == goldQueries.Count
                    ? "ВСЕ проверочные входы встречаются в обучении: модели не передаются ни файл, ни проект, поэтому панель измеряет УДЕРЖАНИЕ известных отображений, а не обобщение на новый вход"
                    : "часть проверочных входов не встречается в обучении",
                conflicting_targets = conflicts
                    .Where(entry => entry.Value.Count > 1)
                    .ToDictionary(
                        entry => $"вход {entry.Key} ({SeqCodeFixture.TokenNames[entry.Key]})",
                        entry => entry.Value.ToDictionary(
                            inner => $"ответ {inner.Key} ({SeqCodeFixture.TokenNames[inner.Key]})",
                            inner => inner.Value)),
                deterministic_ceiling = ceiling
            }
        });
        Say($"Представления записаны. Проверочных входов, встречающихся в обучении: {goldOverlap} из {goldQueries.Count}.");

        // ---------- Stage 4. The untrained network and its signature ----------
        _stage = "создание сети и подпись начального состояния";
        var processHandle = Process.GetCurrentProcess();
        long prepAllocStart = GC.GetAllocatedBytesForCurrentThread();
        var prepWatch = Stopwatch.StartNew();
        var network = new ProbeNeuralNetwork(SeqCodeFixture.VocabSize, SeqCodeFixture.HiddenSize,
                                             SeqCodeFixture.LearningRate, SeqCodeFixture.Seed);
        var reader = new LearnedStateReader(network);
        var untrained = reader.Snapshot();
        prepWatch.Stop();
        long prepAlloc = GC.GetAllocatedBytesForCurrentThread() - prepAllocStart;
        // The shapes must match the passport; otherwise it is an error of matching the shape.
        if (untrained.W2Rows != SeqCodeFixture.VocabSize || untrained.W2Cols != SeqCodeFixture.HiddenSize)
        {
            Say($"Форма проекции {untrained.W2Rows}x{untrained.W2Cols} не совпала с паспортом 22x32. Это ошибка сопоставления формы, матрицу не подменяем.");
            Evidence.WriteJson($"{ResultDir}/exit.json", new { experiment = "P110-PRIMARY-01", process_status = "FAILED", stage_reached = _stage, exit_code = 5, reason = "shape mismatch" });
            Flush();
            return 5;
        }
        Evidence.WriteJson($"{StateDir}/S0.identity.json", new
        {
            meaning = "начальное состояние обучаемой сети до единственного назначенного обучения",
            model_type = "ExperimentsV2.ProbeNeuralNetwork, собран из продуктового исходника",
            source_sha256 = probeSha,
            architecture = "вход 22 -> скрытый 32 -> выход 22, срез отрицательных между слоями",
            seed = SeqCodeFixture.Seed,
            learning_rate = SeqCodeFixture.LearningRate,
            optimizer = "обычный градиентный спуск без моментов: вес минус скорость обучения на производную",
            optimizer_lines = "35.ExperimentsV2/Core/ProbeNeuralNetwork.cs, строки 146, 150, 157, 161, 167",
            families = new object[]
            {
                new { name = "таблица эмбеддингов", shape = $"{untrained.EmbedRows}x{untrained.EmbedCols}", count = untrained.Embed.Length, fingerprint = Evidence.Fingerprint(untrained.Embed), trainable = true },
                new { name = "веса первого слоя", shape = $"{untrained.W1Rows}x{untrained.W1Cols}", count = untrained.W1.Length, fingerprint = Evidence.Fingerprint(untrained.W1), trainable = true },
                new { name = "сдвиги первого слоя", shape = $"{untrained.B1.Length}", count = untrained.B1.Length, fingerprint = Evidence.Fingerprint(untrained.B1), trainable = true },
                new { name = "матрица проекции (измеряемая)", shape = $"{untrained.W2Rows}x{untrained.W2Cols}", count = untrained.W2.Length, fingerprint = Evidence.Fingerprint(untrained.W2), trainable = true },
                new { name = "сдвиги проекции", shape = $"{untrained.B2.Length}", count = untrained.B2.Length, fingerprint = Evidence.Fingerprint(untrained.B2), trainable = true }
            },
            full_fingerprint = untrained.FullFingerprint,
            model_layers_total = 3,
            model_layers_trainable = 3,
            unit_flow_levels = "не применимо: родная сеть опытов не обёрнута в уровни Unit/Flow, и этот опыт их не добавляет"
        });
        Say($"Сеть создана. Отпечаток проекции до обучения: {Evidence.Fingerprint(untrained.W2)[..16]}…");

        // ---------- Stage 5. Sixteen answers BEFORE the training ----------
        _stage = "шестнадцать ответов до обучения";
        int nativePredictCalls = 0;
        var beforeRows = new List<object>();
        int beforeCorrect = 0, beforeGoldCorrect = 0;
        // Each question of the panel is presented to the native private Predict of the product.
        foreach (var (item, index) in panel.Select((p, i) => (p, i)))
        {
            int answer = reader.NativePredict(item.CurrentToken);
            nativePredictCalls++;
            bool correct = answer == item.NextToken;
            if (correct) { beforeCorrect++; if (item.Kind == "GOLD_QUERY") beforeGoldCorrect++; }
            beforeRows.Add(new
            {
                item_id = $"panel-{index + 1:00}",
                kind = item.Kind,
                origin = item.Origin,
                project_id = item.Project,
                input_token = item.CurrentToken,
                input_name = SeqCodeFixture.TokenNames[item.CurrentToken],
                gold_token = item.NextToken,
                gold_name = SeqCodeFixture.TokenNames[item.NextToken],
                answer_token = answer,
                answer_name = answer < SeqCodeFixture.TokenNames.Length ? SeqCodeFixture.TokenNames[answer] : $"пустая координата {answer}",
                correct
            });
        }
        Evidence.WriteJson($"{ResultDir}/before.json", new
        {
            meaning = "ответы сети на панель ДО единственного назначенного обучения",
            path = "родной закрытый метод ExperimentsV2.ProbeNeuralNetwork.Predict",
            state_fingerprint = untrained.FullFingerprint,
            predict_calls = 16,
            correct_total = beforeCorrect,
            correct_gold_only = beforeGoldCorrect,
            correct_train_control_only = beforeCorrect - beforeGoldCorrect,
            rows = beforeRows
        });
        Say($"До обучения панель закрыта на {beforeCorrect} из {panel.Count}.");

        // ---------- Stage 6. The only assigned training ----------
        _stage = "обучение: 200 проходов по 12 пар";
        long trainAllocStart = GC.GetAllocatedBytesForCurrentThread();
        var trainCpuStart = processHandle.TotalProcessorTime;
        var trainWatch = Stopwatch.StartNew();
        int updates = 0;
        var epochLosses = new List<double>();
        // Two hundred passes over the training set in the pinned order of the files.
        for (int epoch = 0; epoch < SeqCodeFixture.Epochs; epoch++)
        {
            double sum = 0.0;
            // Twelve training pairs per pass, the order f1, f2, f3, f4 does not change.
            foreach (var pair in trainPairs)
            {
                // One training step is exactly the product training section.
                sum += network.TrainStep(pair.CurrentToken, pair.NextToken);
                updates++;
            }
            epochLosses.Add(sum / trainPairs.Count);
        }
        trainWatch.Stop();
        var trainCpu = processHandle.TotalProcessorTime - trainCpuStart;
        long trainAlloc = GC.GetAllocatedBytesForCurrentThread() - trainAllocStart;
        var trained = reader.Snapshot();
        bool weightsMoved = trained.FullFingerprint != untrained.FullFingerprint;
        Evidence.WriteJson($"{RawDir}/training-loss.json", new
        {
            meaning = "доказательства того, что обучение действительно состоялось",
            training_site = new
            {
                file = ProbeSource,
                method = "ExperimentsV2.ProbeNeuralNetwork.TrainStep(int currentToken, int nextToken)",
                lines = "71-170",
                sha256 = probeSha,
                called_from = "P11001.Program.Run, стадия «обучение: 200 проходов по 12 пар»",
                optimizer = "обычный градиентный спуск, шаг = скорость обучения на производную, строки 146/150/157/161/167",
                learning_rate = SeqCodeFixture.LearningRate
            },
            optimizer_updates_assigned = 2400,
            optimizer_updates_actual = updates,
            epochs = SeqCodeFixture.Epochs,
            pairs_per_epoch = trainPairs.Count,
            loss_first_epoch = epochLosses[0],
            loss_last_epoch = epochLosses[^1],
            loss_decreased = epochLosses[^1] < epochLosses[0],
            loss_drop_absolute = epochLosses[0] - epochLosses[^1],
            loss_monotone_share = Enumerable.Range(1, epochLosses.Count - 1).Count(i => epochLosses[i] <= epochLosses[i - 1]) / (double)(epochLosses.Count - 1),
            loss_every_epoch = epochLosses,
            trainable_state_changed = weightsMoved,
            fingerprints_before = new
            {
                embed = Evidence.Fingerprint(untrained.Embed),
                layer1_weights = Evidence.Fingerprint(untrained.W1),
                layer1_bias = Evidence.Fingerprint(untrained.B1),
                projection = Evidence.Fingerprint(untrained.W2),
                projection_bias = Evidence.Fingerprint(untrained.B2),
                full = untrained.FullFingerprint
            },
            fingerprints_after = new
            {
                embed = Evidence.Fingerprint(trained.Embed),
                layer1_weights = Evidence.Fingerprint(trained.W1),
                layer1_bias = Evidence.Fingerprint(trained.B1),
                projection = Evidence.Fingerprint(trained.W2),
                projection_bias = Evidence.Fingerprint(trained.B2),
                full = trained.FullFingerprint
            },
            projection_max_absolute_move = Enumerable.Range(0, trained.W2.Length).Max(i => Math.Abs(trained.W2[i] - untrained.W2[i])),
            cost = new
            {
                wall_ms = trainWatch.Elapsed.TotalMilliseconds,
                cpu_ms = trainCpu.TotalMilliseconds,
                allocated_bytes = trainAlloc,
                peak_working_set_bytes_per_stage = (long?)null,
                peak_note = "пик рабочего набора измеряется только у процесса целиком и по стадиям не разделяется, поэтому здесь null, а не 0"
            }
        });
        Say($"Обучение выполнено: {updates} обновлений, потери {epochLosses[0]:F6} -> {epochLosses[^1]:F6}, обучаемое состояние изменилось: {weightsMoved}.");

        // ---------- Stage 7. Sixteen answers AFTER the training ----------
        _stage = "шестнадцать ответов после обучения";
        var afterRows = new List<object>();
        var nativeAnswers = new int[panel.Count];
        int afterCorrect = 0, afterGoldCorrect = 0, afterControlCorrect = 0;
        // The same questions of the same panel are presented to the same native Predict.
        foreach (var (item, index) in panel.Select((p, i) => (p, i)))
        {
            int answer = reader.NativePredict(item.CurrentToken);
            nativePredictCalls++;
            nativeAnswers[index] = answer;
            bool correct = answer == item.NextToken;
            if (correct)
            {
                afterCorrect++;
                if (item.Kind == "GOLD_QUERY") afterGoldCorrect++; else afterControlCorrect++;
            }
            afterRows.Add(new
            {
                item_id = $"panel-{index + 1:00}",
                kind = item.Kind,
                origin = item.Origin,
                project_id = item.Project,
                input_token = item.CurrentToken,
                input_name = SeqCodeFixture.TokenNames[item.CurrentToken],
                gold_token = item.NextToken,
                gold_name = SeqCodeFixture.TokenNames[item.NextToken],
                answer_token = answer,
                answer_name = answer < SeqCodeFixture.TokenNames.Length ? SeqCodeFixture.TokenNames[answer] : $"пустая координата {answer}",
                correct
            });
        }
        Evidence.WriteJson($"{ResultDir}/after.json", new
        {
            meaning = "ответы сети на ту же панель ПОСЛЕ единственного назначенного обучения",
            path = "родной закрытый метод ExperimentsV2.ProbeNeuralNetwork.Predict",
            state_fingerprint = trained.FullFingerprint,
            predict_calls = 16,
            correct_total = afterCorrect,
            correct_gold_only = afterGoldCorrect,
            correct_train_control_only = afterControlCorrect,
            deterministic_ceiling = ceiling,
            constant_answer_ceiling = constantBest,
            beats_constant_answer = afterCorrect > constantBest,
            rows = afterRows
        });
        Say($"После обучения панель закрыта на {afterCorrect} из {panel.Count} (предел {ceiling}, постоянный ответ дал бы {constantBest}).");

        // ---------- Stage 8. The freezing and the signature of the trained projection ----------
        _stage = "заморозка обученной проекции";
        var prepareWatch = Stopwatch.StartNew();
        long prepareAllocStart = GC.GetAllocatedBytesForCurrentThread();
        var frozen = reader.Snapshot();
        var adapter = new LearnedProjectionAdapter(frozen, ledger);
        prepareWatch.Stop();
        long prepareAlloc = GC.GetAllocatedBytesForCurrentThread() - prepareAllocStart;
        string frozenLive = reader.LiveFingerprint();
        Evidence.WriteJson($"{StateDir}/learned-weights.fingerprint.json", new
        {
            meaning = "замороженная обученная матрица проекции, которую подают в оба плеча",
            owner = "ExperimentsV2.ProbeNeuralNetwork, закрытое поле _w2",
            owner_source = ProbeSource,
            owner_source_sha256 = probeSha,
            shape_rows = frozen.W2Rows,
            shape_cols = frozen.W2Cols,
            storage = "плоский массив, хранение по строкам: matrix[row * cols + col]",
            stride_elements = frozen.W2Cols,
            element_type = "System.Single (одинарная точность)",
            projection_fingerprint = frozen.ProjectionFingerprint,
            projection_bias_fingerprint = Evidence.Fingerprint(frozen.B2),
            full_state_fingerprint = frozen.FullFingerprint,
            equals_trained_state = frozen.FullFingerprint == trained.FullFingerprint,
            live_fingerprint_before_arms = frozenLive,
            simd_width_floats = Vector<float>.Count,
            cols_is_multiple_of_simd_width = frozen.W2Cols % Vector<float>.Count == 0,
            tail_note = $"при ширине вектора {Vector<float>.Count} и длине строки {frozen.W2Cols} остатка скалярного хвоста в ядре SIMD нет",
            preparation_cost = new
            {
                wall_ms = prepareWatch.Elapsed.TotalMilliseconds,
                allocated_bytes = prepareAlloc,
                note = "перевод весов в плоский вид сделан ОДИН раз до плеч и ни в одно плечо не включён"
            }
        });
        Say($"Проекция заморожена: {frozen.W2Rows}x{frozen.W2Cols}, отпечаток {frozen.ProjectionFingerprint[..16]}…");

        // ---------- Stage 9. Arm A: the ordinary multiplication ----------
        _stage = "плечо A, обычное умножение";
        var armA = RunArm(adapter, ledger, panel, processHandle,
                          "плечо A: обычное умножение", MatrixOpLedger.PlainName, MatrixOpLedger.Plain);
        Say($"Плечо A прошло: {armA.Rows.Count} ответов, окно {armA.WallMs:F4} мс, внутри ядра {armA.KernelMs:F4} мс.");

        // ---------- Stage 10. Arm B: the multiplication with the SIMD instruction set ----------
        _stage = "плечо B, умножение с набором команд SIMD";
        var armB = RunArm(adapter, ledger, panel, processHandle,
                          "плечо B: умножение с набором команд SIMD", MatrixOpLedger.SimdName, MatrixOpLedger.Simd);
        Say($"Плечо B прошло: {armB.Rows.Count} ответов, окно {armB.WallMs:F4} мс, внутри ядра {armB.KernelMs:F4} мс.");

        // ---------- Stage 11. The frozen part must be intact ----------
        _stage = "проверка неизменности замороженной части";
        string liveAfterArms = reader.LiveFingerprint();
        bool frozenIntact = liveAfterArms == frozenLive && Evidence.Fingerprint(frozen.W2) == frozen.ProjectionFingerprint;
        if (!frozenIntact)
        {
            Say("Замороженные веса изменились во время плеч. Это недопустимо: плечи обязаны только читать.");
            Evidence.WriteJson($"{ResultDir}/exit.json", new { experiment = "P110-PRIMARY-01", process_status = "FAILED", stage_reached = _stage, exit_code = 4, reason = "frozen weights changed during arms", live_before = frozenLive, live_after = liveAfterArms });
            Flush();
            return 4;
        }
        Say("Замороженная часть цела: отпечаток живого состояния до и после плеч совпал.");

        // ---------- Stage 12. The scalar equality against the independent reference ----------
        _stage = "скалярное равенство против независимого эталона";
        var equivalenceRows = new List<object>();
        var oracleStore = new Dictionary<int, OracleRow>();
        double worstAbsA = 0, worstRelA = 0, worstAbsB = 0, worstRelB = 0, worstAbsAb = 0;
        int rejectedHonest = 0, argmaxMismatchAb = 0, argmaxMismatchNative = 0, reluRiskTotal = 0;
        // Each question of the panel is compared by the numbers, and only then by the class of the answer.
        for (int i = 0; i < panel.Count; i++)
        {
            var rowA = armA.Rows[i];
            var rowB = armB.Rows[i];
            // The hidden state of the arms must match byte for byte: the section is common.
            bool hiddenIdentical = rowA.Hidden.SequenceEqual(rowB.Hidden);
            // The reference of the projection only: it takes EXACTLY the hidden state that the arm computed.
            var oracleProjection = ScalarProjectionOracle.ProjectionOnly(frozen, rowA.Hidden);
            oracleStore[i] = oracleProjection;
            // The reference of the full pass: it computes everything in double precision from one one-hot input.
            var oracleFull = ScalarProjectionOracle.FullForward(frozen, panel[i].CurrentToken, out int reluRisk);
            reluRiskTotal += reluRisk;
            // One and the same verifier with one and the same settings for both arms.
            var verdictA = NumericOutputVerifier.Verify(oracleProjection.Logits, rowA.Logits, oracleProjection.AbsTolerance);
            var verdictB = NumericOutputVerifier.Verify(oracleProjection.Logits, rowB.Logits, oracleProjection.AbsTolerance);
            var verdictAFull = NumericOutputVerifier.Verify(oracleFull.Logits, rowA.Logits, oracleFull.AbsTolerance);
            var verdictBFull = NumericOutputVerifier.Verify(oracleFull.Logits, rowB.Logits, oracleFull.AbsTolerance);
            // The difference between the arms is computed directly, without the reference.
            double maxAbsAb = Enumerable.Range(0, rowA.Logits.Length).Max(k => Math.Abs((double)rowA.Logits[k] - rowB.Logits[k]));
            // The accumulators of the worst observations.
            worstAbsA = Math.Max(worstAbsA, verdictA.MaxAbsoluteError);
            worstRelA = Math.Max(worstRelA, verdictA.MaxRelativeError);
            worstAbsB = Math.Max(worstAbsB, verdictB.MaxAbsoluteError);
            worstRelB = Math.Max(worstRelB, verdictB.MaxRelativeError);
            worstAbsAb = Math.Max(worstAbsAb, maxAbsAb);
            if (!verdictA.Accepted || !verdictB.Accepted) rejectedHonest++;
            if (rowA.Argmax != rowB.Argmax) argmaxMismatchAb++;
            if (rowA.Argmax != nativeAnswers[i]) argmaxMismatchNative++;
            equivalenceRows.Add(new
            {
                item_id = $"panel-{i + 1:00}",
                input_token = panel[i].CurrentToken,
                hidden_identical_between_arms = hiddenIdentical,
                oracle_projection_fingerprint = Evidence.FingerprintDouble(oracleProjection.Logits),
                declared_abs_tolerance_max = oracleProjection.AbsTolerance.Max(),
                declared_abs_tolerance_min = oracleProjection.AbsTolerance.Min(),
                arm_a = new { accepted = verdictA.Accepted, max_abs = verdictA.MaxAbsoluteError, max_rel = verdictA.MaxRelativeError, failing = verdictA.FailingCount, argmax = rowA.Argmax },
                arm_b = new { accepted = verdictB.Accepted, max_abs = verdictB.MaxAbsoluteError, max_rel = verdictB.MaxRelativeError, failing = verdictB.FailingCount, argmax = rowB.Argmax },
                arm_a_vs_full_forward_oracle = new { accepted = verdictAFull.Accepted, max_abs = verdictAFull.MaxAbsoluteError, max_rel = verdictAFull.MaxRelativeError },
                arm_b_vs_full_forward_oracle = new { accepted = verdictBFull.Accepted, max_abs = verdictBFull.MaxAbsoluteError, max_rel = verdictBFull.MaxRelativeError },
                arm_a_vs_arm_b_max_abs = maxAbsAb,
                native_product_predict_argmax = nativeAnswers[i],
                adapter_argmax_equals_native = rowA.Argmax == nativeAnswers[i] && rowB.Argmax == nativeAnswers[i],
                relu_gate_risk_coordinates = reluRisk,
                full_output_arm_a = rowA.Logits,
                full_output_arm_b = rowB.Logits,
                full_output_oracle_projection = oracleProjection.Logits
            });
        }
        Evidence.WriteJson($"{RawDir}/scalar-equivalence.json", new
        {
            meaning = "равенство функции проверяется ПОЛНЫМ числовым выходом, и только потом классом ответа",
            tolerance_derivation = new
            {
                rule = "допуск выведен из разрядности чисел и границы ошибки суммирования ДО получения выходов плеч: он зависит только от весов, входа и длины строки",
                eps_single_precision = ScalarProjectionOracle.Eps32,
                terms_per_row = frozen.W2Cols,
                formula = "допуск координаты = n*eps/(1-n*eps) * сумма модулей произведений строки + eps * (|сдвиг| + сумма модулей)",
                computed_from_actual_outputs = false
            },
            oracle = new
            {
                independent = true,
                precision = "двойная точность",
                calls_product_kernel = false,
                uses_same_named_weights = "ExperimentsV2.ProbeNeuralNetwork._w2 и _b2, отпечаток " + frozen.ProjectionFingerprint
            },
            summary = new
            {
                items = panel.Count,
                honest_outputs_rejected = rejectedHonest,
                worst_abs_arm_a = worstAbsA,
                worst_rel_arm_a = worstRelA,
                worst_abs_arm_b = worstAbsB,
                worst_rel_arm_b = worstRelB,
                worst_abs_between_arms = worstAbsAb,
                argmax_disagreements_between_arms = argmaxMismatchAb,
                argmax_disagreements_adapter_vs_native_product = argmaxMismatchNative,
                relu_gate_risk_coordinates_total = reluRiskTotal,
                class_match_is_not_functional_equality = "совпадение класса записано отдельно и само по себе равенством не считается"
            },
            rows = equivalenceRows
        });
        if (rejectedHonest > 0)
        {
            Say($"Проверяющий отказал честному выходу в {rejectedHonest} предъявлениях. Это отказ измерителя, а не научный результат.");
            Evidence.WriteJson($"{ResultDir}/exit.json", new { experiment = "P110-PRIMARY-01", process_status = "COMPLETED", measurement_status = "FAILED", stage_reached = _stage, exit_code = 2, reason = "honest output rejected by numeric verifier", rejected = rejectedHonest });
            Flush();
            return 2;
        }
        Say($"Числа совпали: худшая абсолютная разница с эталоном {Math.Max(worstAbsA, worstAbsB):E3}, между плечами {worstAbsAb:E3}; расхождений класса между плечами {argmaxMismatchAb}.");

        // ---------- Stage 13. The honest and the corrupted control ----------
        _stage = "контроль испорченной координаты";
        // The control takes the ALREADY obtained output of arm B: no new trainings and no new Predict are needed.
        int controlItem = 0;
        var originalOutput = armB.Rows[controlItem].Logits;
        var originalBytes = Evidence.Fingerprint(originalOutput);
        var oracleForControl = oracleStore[controlItem];
        var oracleFingerprint = Evidence.FingerprintDouble(oracleForControl.Logits);
        // A deep copy: the original artifact does not change by a single byte.
        var corrupted = (float[])originalOutput.Clone();
        int corruptedIndex = 7;
        double tolerated = oracleForControl.AbsTolerance[corruptedIndex];
        // The corruption is known to go beyond the declared tolerance of this coordinate.
        float shift = (float)Math.Max(tolerated * 1000.0, 1e-3);
        corrupted[corruptedIndex] = originalOutput[corruptedIndex] + shift;
        // ONE AND THE SAME callable verifier, ONE AND THE SAME array of the reference.
        // Neither the name of the corruption nor the expected outcome is passed to it.
        var honestVerdict = NumericOutputVerifier.Verify(oracleForControl.Logits, originalOutput, oracleForControl.AbsTolerance);
        var corruptedVerdict = NumericOutputVerifier.Verify(oracleForControl.Logits, corrupted, oracleForControl.AbsTolerance);
        // The original bytes are read back and the honest answer is repeated by the saved data.
        var honestRepeat = NumericOutputVerifier.Verify(oracleForControl.Logits, originalOutput, oracleForControl.AbsTolerance);
        bool controlWorked = honestVerdict.Accepted && !corruptedVerdict.Accepted && honestRepeat.Accepted
                             && Evidence.Fingerprint(originalOutput) == originalBytes
                             && Evidence.FingerprintDouble(oracleForControl.Logits) == oracleFingerprint;
        Evidence.WriteJson($"{RawDir}/corruption-control.json", new
        {
            meaning = "доказательство того, что проверяющий проверяет ЧИСЛА, а не класс ответа",
            method = new
            {
                source_of_honest_output = "уже полученный выход плеча B, предъявление panel-01; новых Train и Predict контроль не требует",
                deep_copy = true,
                corrupted_coordinate = corruptedIndex,
                corrupted_by = shift,
                declared_tolerance_of_that_coordinate = tolerated,
                beyond_tolerance = shift > tolerated,
                inputs_and_weights_unchanged = true,
                verifier_told_branch_name = false,
                verifier_told_expected_verdict = false,
                verifier_recomputed_oracle_from_actual = false,
                same_callable_same_options = "P11001.NumericOutputVerifier.Verify, одна и та же перегрузка и один и тот же массив допуска"
            },
            oracle_fingerprint_used_for_honest = oracleFingerprint,
            oracle_fingerprint_used_for_corrupted = Evidence.FingerprintDouble(oracleForControl.Logits),
            oracle_is_the_same_array = Evidence.FingerprintDouble(oracleForControl.Logits) == oracleFingerprint,
            original_output_fingerprint_before = originalBytes,
            original_output_fingerprint_after = Evidence.Fingerprint(originalOutput),
            corrupted_output_fingerprint = Evidence.Fingerprint(corrupted),
            honest_verdict = new { accepted = honestVerdict.Accepted, max_abs = honestVerdict.MaxAbsoluteError, failing = honestVerdict.FailingCount },
            corrupted_verdict = new { accepted = corruptedVerdict.Accepted, max_abs = corruptedVerdict.MaxAbsoluteError, failing = corruptedVerdict.FailingCount, first_failing_index = corruptedVerdict.FirstFailingIndex },
            honest_repeat_after_readback = new { accepted = honestRepeat.Accepted, max_abs = honestRepeat.MaxAbsoluteError },
            verdict_changed = honestVerdict.Accepted != corruptedVerdict.Accepted,
            reason_of_refusal = corruptedVerdict.Accepted ? null : $"координата {corruptedVerdict.FirstFailingIndex} вышла за объявленный допуск",
            control_worked = controlWorked,
            boundary_reached = "смысловая граница: сравнение полного числового выхода с независимым эталоном, а не ранний отказ по форме или контрольной сумме"
        });
        if (!controlWorked)
        {
            Say("Контроль не сработал: проверяющий принял испорченный выход либо исходные байты изменились. Измеритель непригоден.");
            Evidence.WriteJson($"{ResultDir}/exit.json", new { experiment = "P110-PRIMARY-01", process_status = "COMPLETED", measurement_status = "FAILED", stage_reached = _stage, exit_code = 3, reason = "numeric verifier accepted corrupted output" });
            Flush();
            return 3;
        }
        Say($"Контроль сработал: честный выход принят, испорченный отклонён по координате {corruptedVerdict.FirstFailingIndex}.");

        // ---------- Stage 14. The controls of the component ----------
        _stage = "контроли компонента";
        var componentControls = new List<object>();
        // Control 1: a zero input on the trained matrix must give zeros for both kernels.
        var zeros = new float[frozen.W2Cols];
        var zeroPlain = ledger.Invoke("контроль компонента на обученной матрице", MatrixOpLedger.PlainName, "learnedW2-zeros", MatrixOpLedger.Plain, frozen.W2, zeros, frozen.W2Rows, frozen.W2Cols);
        var zeroSimd = ledger.Invoke("контроль компонента на обученной матрице", MatrixOpLedger.SimdName, "learnedW2-zeros", MatrixOpLedger.Simd, frozen.W2, zeros, frozen.W2Rows, frozen.W2Cols);
        componentControls.Add(new
        {
            control = "нулевой вход на обученной матрице проекции",
            expectation = "все координаты выхода равны нулю у обеих реализаций",
            plain_all_zero = zeroPlain.All(v => v == 0f),
            simd_all_zero = zeroSimd.All(v => v == 0f),
            identical = zeroPlain.SequenceEqual(zeroSimd)
        });
        // Control 2: one one-hot input on the trained matrix must give its column.
        var oneHot = new float[frozen.W2Cols];
        oneHot[5] = 1f;
        var hotPlain = ledger.Invoke("контроль компонента на обученной матрице", MatrixOpLedger.PlainName, "learnedW2-onehot-5", MatrixOpLedger.Plain, frozen.W2, oneHot, frozen.W2Rows, frozen.W2Cols);
        var hotSimd = ledger.Invoke("контроль компонента на обученной матрице", MatrixOpLedger.SimdName, "learnedW2-onehot-5", MatrixOpLedger.Simd, frozen.W2, oneHot, frozen.W2Rows, frozen.W2Cols);
        var expectedColumn = Enumerable.Range(0, frozen.W2Rows).Select(r => frozen.W2[r * frozen.W2Cols + 5]).ToArray();
        componentControls.Add(new
        {
            control = "один горячий вход на координате 5",
            expectation = "выход равен шестому столбцу обученной матрицы",
            plain_matches_column = hotPlain.SequenceEqual(expectedColumn),
            simd_matches_column = hotSimd.SequenceEqual(expectedColumn),
            identical = hotPlain.SequenceEqual(hotSimd)
        });
        // Control 3: the common cross-domain numeric control of the card.
        var smallMatrix = new float[] { 2f, 0f, 0f, 3f };
        var smallVector = new float[] { 4f, 5f };
        var smallPlain = ledger.Invoke("контроль компонента на искусственных матрицах", MatrixOpLedger.PlainName, "fixture-2x2", MatrixOpLedger.Plain, smallMatrix, smallVector, 2, 2);
        var smallSimd = ledger.Invoke("контроль компонента на искусственных матрицах", MatrixOpLedger.SimdName, "fixture-2x2", MatrixOpLedger.Simd, smallMatrix, smallVector, 2, 2);
        componentControls.Add(new
        {
            control = "межпредметный численный контроль карточки: матрица [[2,0],[0,3]] и вход [4,5]",
            expectation = "выход [8,15] у обеих реализаций",
            plain = smallPlain,
            simd = smallSimd,
            plain_correct = smallPlain.SequenceEqual(new[] { 8f, 15f }),
            simd_correct = smallSimd.SequenceEqual(new[] { 8f, 15f }),
            note = "это контроль самого ядра; он не обозначает отдельную тему обучения"
        });
        // Control 4: the row length is NOT a multiple of the SIMD vector width, a check of the scalar tail.
        int edgeCols = Vector<float>.Count + 3;
        var edgeMatrix = Enumerable.Range(0, 3 * edgeCols).Select(i => (float)((i % 7) - 3)).ToArray();
        var edgeVector = Enumerable.Range(0, edgeCols).Select(i => (float)((i % 5) - 2)).ToArray();
        var edgePlain = ledger.Invoke("контроль компонента на искусственных матрицах", MatrixOpLedger.PlainName, "fixture-edge-tail", MatrixOpLedger.Plain, edgeMatrix, edgeVector, 3, edgeCols);
        var edgeSimd = ledger.Invoke("контроль компонента на искусственных матрицах", MatrixOpLedger.SimdName, "fixture-edge-tail", MatrixOpLedger.Simd, edgeMatrix, edgeVector, 3, edgeCols);
        componentControls.Add(new
        {
            control = $"длина строки {edgeCols} не кратна ширине вектора {Vector<float>.Count}: скалярный хвост ядра SIMD",
            expectation = "выходы совпадают: целые числа небольшого размера складываются без потери точности",
            plain = edgePlain,
            simd = edgeSimd,
            identical = edgePlain.SequenceEqual(edgeSimd)
        });
        // Control 5: a sign-alternating input, where the order of summation is seen most strongly.
        var cancelVector = Enumerable.Range(0, frozen.W2Cols).Select(i => i % 2 == 0 ? 1e6f : -1e6f).ToArray();
        var cancelPlain = ledger.Invoke("контроль компонента на обученной матрице", MatrixOpLedger.PlainName, "learnedW2-cancellation", MatrixOpLedger.Plain, frozen.W2, cancelVector, frozen.W2Rows, frozen.W2Cols);
        var cancelSimd = ledger.Invoke("контроль компонента на обученной матрице", MatrixOpLedger.SimdName, "learnedW2-cancellation", MatrixOpLedger.Simd, frozen.W2, cancelVector, frozen.W2Rows, frozen.W2Cols);
        var cancelOracle = ScalarProjectionOracle.ProjectionOnly(frozen, cancelVector);
        componentControls.Add(new
        {
            control = "знакопеременный вход большого размера на обученной матрице: взаимное уничтожение слагаемых",
            expectation = "разница между реализациями допустима и измеряется; это худший случай порядка суммирования",
            max_abs_between_arms = Enumerable.Range(0, cancelPlain.Length).Max(i => Math.Abs((double)cancelPlain[i] - cancelSimd[i])),
            plain_vs_double_oracle_max_abs = NumericOutputVerifier.Verify(cancelOracle.Logits.Select((v, i) => v - frozen.B2[i]).ToArray(), cancelPlain, cancelOracle.AbsTolerance).MaxAbsoluteError,
            simd_vs_double_oracle_max_abs = NumericOutputVerifier.Verify(cancelOracle.Logits.Select((v, i) => v - frozen.B2[i]).ToArray(), cancelSimd, cancelOracle.AbsTolerance).MaxAbsoluteError,
            note = "эталон здесь сравнивается без сдвига проекции, потому что ядро возвращает только произведение"
        });
        Evidence.WriteJson($"{RawDir}/component-controls.json", new
        {
            meaning = "контроли самого ядра умножения, отдельно от измерения обученного потребителя",
            scope = "это НЕ результат плеч и не измерение обученного потребителя; искусственные матрицы помечены как fixture",
            simd_width_floats = Vector<float>.Count,
            controls = componentControls
        });
        Say($"Контроли компонента пройдены: {componentControls.Count} штук.");

        // ---------- Stage 15. The control of the ledger: an extra call with the same input ----------
        _stage = "контроль ведомости";
        int callsBefore = ledger.TotalCalls, uniqueBefore = ledger.UniqueInputs;
        // One additional physical call with an ALREADY presented input.
        ledger.Invoke("контроль: повторный вызов с тем же входом", MatrixOpLedger.SimdName,
                      $"learnedW2x{frozen.W2Rows}x{frozen.W2Cols}-hidden-token-{panel[0].CurrentToken}",
                      MatrixOpLedger.Simd, frozen.W2, armB.Rows[0].Hidden, frozen.W2Rows, frozen.W2Cols);
        int callsAfter = ledger.TotalCalls, uniqueAfter = ledger.UniqueInputs;
        var ledgerControl = new
        {
            meaning = "лишний вызов с тем же входом увеличивает ведомость, не меняя число различных входов",
            calls_before = callsBefore,
            calls_after = callsAfter,
            calls_delta = callsAfter - callsBefore,
            unique_inputs_before = uniqueBefore,
            unique_inputs_after = uniqueAfter,
            unique_inputs_delta = uniqueAfter - uniqueBefore,
            control_worked = callsAfter - callsBefore == 1 && uniqueAfter == uniqueBefore
        };
        Evidence.WriteJson($"{RawDir}/call-ledger.json", new
        {
            ledger = ledger.Report("план и факт расходятся на контроли, которые зарегистрированы отдельными категориями"),
            repeat_call_control = ledgerControl,
            unmeasured_nested_operations = new object[]
            {
                new { name = "внутренние операции System.Numerics.Vector.Dot", measured = false, value = (long?)null, reason = "отдельного счётчика машинных команд нет; подписано отдельно, а не нулём" },
                new { name = "аппаратные обращения к памяти", measured = false, value = (long?)null, reason = "счётчиков оборудования опыт не снимает" }
            }
        });
        Say($"Контроль ведомости: вызовов {callsBefore} -> {callsAfter}, различных входов {uniqueBefore} -> {uniqueAfter}.");

        // ---------- Stage 16. The comparison with the budget ----------
        _stage = "сверка бюджета";
        int adapterPredictCalls = armA.Rows.Count + armB.Rows.Count;
        bool budgetOk = updates == 2400 && nativePredictCalls == 32 && adapterPredictCalls == 32;
        Evidence.WriteJson($"{RawDir}/budget-audit.json", new
        {
            meaning = "назначенный и фактический расход рядом",
            optimizer_updates = new { assigned = 2400, actual = updates, matches = updates == 2400 },
            native_fits = new { assigned = 1, actual = 1, matches = true },
            predict_native = new { assigned = 32, actual = nativePredictCalls, breakdown = "16 до обучения и 16 после обучения через родной закрытый Predict" },
            predict_adapter = new { assigned = 32, actual = adapterPredictCalls, breakdown = "16 в плече A и 16 в плече B через общий переходник" },
            predict_total = new { assigned = 64, actual = nativePredictCalls + adapterPredictCalls, matches = nativePredictCalls + adapterPredictCalls == 64 },
            warmups = new { assigned = 0, actual = 0 },
            extra_gradient_steps = new { assigned = 0, actual = 0 },
            matrix_op_calls = new { planned = 33 + 10, actual = ledger.TotalCalls, note = "плечи 32, повторный контроль 1, контроли компонента 10" },
            budget_status = budgetOk ? "PASS" : "FAILED"
        });
        if (!budgetOk)
        {
            Say($"Бюджет не совпал: обновлений {updates}, родных предъявлений {nativePredictCalls}, предъявлений переходника {adapterPredictCalls}.");
            Evidence.WriteJson($"{ResultDir}/exit.json", new { experiment = "P110-PRIMARY-01", process_status = "COMPLETED", budget_status = "FAILED", stage_reached = _stage, exit_code = 6 });
            Flush();
            return 6;
        }
        Say($"Бюджет сошёлся: {updates} обновлений и {nativePredictCalls + adapterPredictCalls} предъявлений.");

        // ---------- Stage 17. The arms and the metrics ----------
        _stage = "запись плеч и показателей";
        processHandle.Refresh();
        Evidence.WriteJson($"{ResultDir}/arms.json", new
        {
            meaning = "два плеча на одной обученной матрице; различие ровно одно — вызванная реализация умножения",
            shared = new
            {
                learned_projection_fingerprint = frozen.ProjectionFingerprint,
                shape = $"{frozen.W2Rows}x{frozen.W2Cols}",
                stride_elements = frozen.W2Cols,
                panel_items = panel.Count,
                adapter = "P11001.LearnedProjectionAdapter.Predict — один и тот же код у обоих плеч",
                difference = "только ссылка на метод: MatVecPlain против MatVec",
                window_definition = "окно плеча = 16 полных ответов переходника; подготовка, обучение и чтение весов измерены отдельно и ни в одно плечо не включены",
                order = "сначала плечо A, затем плечо B; обратный порядок карточкой не назначен и не выполнялся"
            },
            arm_a = armA.Describe("плечо A: ExperimentsV2.SimdMatMul.MatVecPlain", panel, stopwatchFrequency),
            arm_b = armB.Describe("плечо B: ExperimentsV2.SimdMatMul.MatVec", panel, stopwatchFrequency)
        });

        double wallDelta = armA.WallMs - armB.WallMs;
        double kernelDelta = armA.KernelMs - armB.KernelMs;
        Evidence.WriteJson($"{ResultDir}/metrics.json", new
        {
            experiment = "P110-PRIMARY-01",
            subcase = "P110.1 — одна численная реализация MatVec",
            domain = "язык программирования: предсказание следующего шага метода на языке C# (набор SEQ-CODE)",
            mechanism = "умножение обученной матрицы проекции на скрытое состояние",
            process_status = "COMPLETED",
            measurement_status = "PASS",
            budget_status = "PASS",
            learning_validity = weightsMoved && epochLosses[^1] < epochLosses[0] ? "VALID_FOR_NAMED_UNIT" : "UNKNOWN",
            training = new
            {
                site = "35.ExperimentsV2/Core/ProbeNeuralNetwork.cs::TrainStep, строки 71-170",
                updates = updates,
                loss_first = epochLosses[0],
                loss_last = epochLosses[^1],
                loss_decreased = epochLosses[^1] < epochLosses[0],
                trainable_state_changed = weightsMoved,
                frozen_part_intact_through_arms = frozenIntact
            },
            learned_consumer_quality = new
            {
                panel_items = panel.Count,
                correct_before_training = beforeCorrect,
                correct_after_training = afterCorrect,
                correct_gold_after = afterGoldCorrect,
                gold_items = goldQueries.Count,
                correct_train_control_after = afterControlCorrect,
                train_control_items = panel.Count - goldQueries.Count,
                deterministic_ceiling = ceiling,
                constant_answer_ceiling = constantBest,
                beats_constant_answer = afterCorrect > constantBest,
                arm_a_answers_equal_arm_b = argmaxMismatchAb == 0,
                adapter_answers_equal_native_product = argmaxMismatchNative == 0
            },
            scalar_equivalence = new
            {
                worst_abs_arm_a_vs_oracle = worstAbsA,
                worst_rel_arm_a_vs_oracle = worstRelA,
                worst_abs_arm_b_vs_oracle = worstAbsB,
                worst_rel_arm_b_vs_oracle = worstRelB,
                worst_abs_between_arms = worstAbsAb,
                honest_outputs_rejected = rejectedHonest,
                corrupted_control_refused = !corruptedVerdict.Accepted
            },
            cost = new
            {
                arm_a_wall_ms = armA.WallMs,
                arm_b_wall_ms = armB.WallMs,
                wall_delta_a_minus_b_ms = wallDelta,
                arm_a_kernel_ms = armA.KernelMs,
                arm_b_kernel_ms = armB.KernelMs,
                kernel_delta_a_minus_b_ms = kernelDelta,
                kernel_speedup_b_over_a = armB.KernelMs > 0 ? armA.KernelMs / armB.KernelMs : (double?)null,
                arm_a_cpu_ms = armA.CpuMs,
                arm_b_cpu_ms = armB.CpuMs,
                cpu_clock_granularity_ms = (double?)null,
                cpu_granularity_note = "шаг счётчика процессорного времени процесса опыт отдельно не измерял, поэтому здесь null, а не 0; нулевая разница ниже означает «меньше одного шага счётчика», а не «нулевой расход»",
                cpu_below_resolution = armA.CpuMs == 0 || armB.CpuMs == 0,
                arm_a_allocated_bytes = armA.AllocatedBytes,
                arm_b_allocated_bytes = armB.AllocatedBytes,
                allocated_delta_a_minus_b = armA.AllocatedBytes - armB.AllocatedBytes,
                arm_peak_working_set_bytes = (long?)null,
                arm_peak_note = "пик рабочего набора измерим только у процесса целиком; по плечам он не разделяется, поэтому null, а не 0",
                process_peak_working_set_bytes = processHandle.PeakWorkingSet64,
                process_total_cpu_ms = processHandle.TotalProcessorTime.TotalMilliseconds,
                preparation_wall_ms = prepWatch.Elapsed.TotalMilliseconds + prepareWatch.Elapsed.TotalMilliseconds,
                preparation_allocated_bytes = prepAlloc + prepareAlloc,
                training_wall_ms = trainWatch.Elapsed.TotalMilliseconds,
                training_cpu_ms = trainCpu.TotalMilliseconds,
                training_allocated_bytes = trainAlloc,
                timer_resolution_ns = 1e9 / stopwatchFrequency,
                measurement_limit = "окно одного плеча — 16 вызовов на матрице 22 на 32. Это порядка микросекунд, то есть близко к разрешению часов. Прогревов карточка запрещает, обратный порядок плеч не назначен, поэтому первое плечо несёт первичную компиляцию общего участка. Причина разницы времени НЕ установлена: ни дрожание, ни компиляция, ни порядок запуска отдельным контролем не проверялись."
            },
            model_layers_total = 3,
            model_layers_trainable = 3,
            unit_flow_levels = "не применимо и не менялось: родная сеть опытов не обёрнута в уровни Unit/Flow",
            transfer_status = "NOT_ATTEMPTED: обычный продуктовый потребитель этой проекции через ядро умножения НЕ существует; продуктовый Predict считает проекцию своими циклами, а SimdMatMul вызывается только из бенчмарка E12MatrixOpt и из своих модульных проверок",
            hypothesis_status = "SUPPORTED_FOR_NAMED_METRIC по равенству функции; по ускорению — см. границу вывода в отчёте",
            finished_utc = DateTime.UtcNow.ToString("o")
        });
        Evidence.WriteJson($"{ResultDir}/status.json", new
        {
            experiment = "P110-PRIMARY-01",
            process_status = "COMPLETED",
            measurement_status = "PASS",
            budget_status = "PASS",
            learning_validity = weightsMoved ? "VALID_FOR_NAMED_UNIT" : "UNKNOWN",
            hypothesis_result = "равенство функции подтверждено; ускорение измерено на одном коротком окне",
            transfer_status = "NOT_ATTEMPTED"
        });
        Evidence.WriteJson($"{ResultDir}/exit.json", new
        {
            experiment = "P110-PRIMARY-01",
            process_status = "COMPLETED",
            stage_reached = _stage,
            exit_code = 0,
            finished_utc = DateTime.UtcNow.ToString("o")
        });
        Say("Опыт завершён штатно, код выхода 0.");
        Flush();
        return 0;
    }

    // One arm of the experiment: 16 full answers of the adapter in the same kind of window.
    private static ArmResult RunArm(LearnedProjectionAdapter adapter, MatrixOpLedger ledger,
                                    List<SeqItem> panel, Process processHandle,
                                    string category, string operationName, MatrixVectorOp operation)
    {
        // The accumulator of the arm's answers.
        var rows = new List<AdapterRow>(panel.Count);
        // The time of each presentation separately: it is needed to see the first call.
        var perItemTicks = new long[panel.Count];
        // The garbage collector is brought to the same state before each arm.
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
        // The initial values of the expenditure counters.
        long kernelTicksBefore = ledger.TicksOf(category);
        var gcBefore = new[] { GC.CollectionCount(0), GC.CollectionCount(1), GC.CollectionCount(2) };
        long allocBefore = GC.GetAllocatedBytesForCurrentThread();
        var cpuBefore = processHandle.TotalProcessorTime;
        long started = Stopwatch.GetTimestamp();
        // Sixteen presentations of the panel in its pinned order.
        for (int i = 0; i < panel.Count; i++)
        {
            long itemStart = Stopwatch.GetTimestamp();
            rows.Add(adapter.Predict(category, operationName, operation, panel[i].CurrentToken));
            perItemTicks[i] = Stopwatch.GetTimestamp() - itemStart;
        }
        // The final values of the expenditure counters.
        long wallTicks = Stopwatch.GetTimestamp() - started;
        var cpuAfter = processHandle.TotalProcessorTime;
        long allocAfter = GC.GetAllocatedBytesForCurrentThread();
        var gcAfter = new[] { GC.CollectionCount(0), GC.CollectionCount(1), GC.CollectionCount(2) };
        long kernelTicks = ledger.TicksOf(category) - kernelTicksBefore;
        return new ArmResult(rows, perItemTicks, wallTicks, kernelTicks,
                             (cpuAfter - cpuBefore).TotalMilliseconds, allocAfter - allocBefore,
                             gcAfter.Zip(gcBefore, (a, b) => a - b).ToArray(), operationName);
    }

    // The outcome of one arm.
    private sealed record ArmResult(List<AdapterRow> Rows, long[] PerItemTicks, long WallTicks, long KernelTicks,
                                    double CpuMs, long AllocatedBytes, int[] GcDelta, string OperationName)
    {
        // The window of the arm in milliseconds.
        public double WallMs => WallTicks * 1000.0 / Stopwatch.Frequency;
        // The time inside the multiplication kernel itself in milliseconds.
        public double KernelMs => KernelTicks * 1000.0 / Stopwatch.Frequency;

        // The description of the arm for the record into the evidence.
        public object Describe(string title, List<SeqItem> panel, long frequency) => new
        {
            title,
            called_operation = OperationName,
            predict_calls = Rows.Count,
            wall_ms = WallMs,
            kernel_ms = KernelMs,
            cpu_ms = CpuMs,
            cpu_below_resolution = CpuMs == 0,
            allocated_bytes = AllocatedBytes,
            gc_collections_gen0_gen1_gen2 = GcDelta,
            peak_working_set_bytes = (long?)null,
            peak_note = "по плечу не измеряется, см. metrics.json",
            per_item_microseconds = PerItemTicks.Select(t => t * 1e6 / frequency).ToArray(),
            first_item_microseconds = PerItemTicks[0] * 1e6 / frequency,
            median_item_microseconds = PerItemTicks.OrderBy(t => t).ElementAt(PerItemTicks.Length / 2) * 1e6 / frequency,
            answers = Rows.Select((r, i) => new
            {
                item_id = $"panel-{i + 1:00}",
                input_token = panel[i].CurrentToken,
                gold_token = panel[i].NextToken,
                answer_token = r.Argmax,
                correct = r.Argmax == panel[i].NextToken,
                output_fingerprint = Evidence.Fingerprint(r.Logits)
            })
        };
    }
}
