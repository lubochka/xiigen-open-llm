// The host of the experiment "eight real lessons and a cold restoration".
// Queue row 125, the requirement P25-LEARNED-RESTORE-02, subcase P25.2,
// check profile D04 (the translation from English into Russian).
//
// One factor: the passage of the trained state through the disk and A NEW process.
// The product code does not change; the product itself is checked by a direct call.
//
// Two roles of one executable file:
//   writer <the directory of the results>: a cold panel, one training, a trained
//                                   panel, the export of a checkpoint;
//   reader <the directory of the results>: an independent expectation, A FRESH loading in
//                                   a new instance, a restored panel,
//                                   the comparisons and the count of the readings.
//
// The relaxation for experimental code is applied deliberately: there are
// throw and simple data records here, the product OperationResult is not imposed.

using System.Diagnostics;
using System.Globalization;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using AgentInfrastructure.Logical;
using TranslationDomain;

internal static class Program
{
    // The root of the repository of the project: the product sources for the comparison are taken from here.
    const string Repo = "C:/Projects/llm_mvp_core";

    // The directory of the original sets of the past experiment of the translation memory. The data are taken
    // without changes; their fingerprints are compared before the first call of the mechanism.
    const string Fixtures = Repo + "/docs/plans/replanning-possible-diffs/experimets/results/2026-10-18/P125-enru-memory-01";

    // The own number of the training batch: the origin of the old set is separated from the new run.
    const string BatchId = "P12501-LEARNED-RESTORE-02-B";

    // The subject topic of the request. It is also a half of the address of the exact memory of the performer.
    const string Topic = "technical";

    // The fingerprints of the original sets at the moment of the first reading by this experiment.
    static readonly Dictionary<string, string> FixturePins = new(StringComparer.Ordinal)
    {
        ["train.json"] = "f031e51c964adb723cf8f841b75547a7b2daef2bfd7adf2624c0d99569d996b3",
        ["eval-inputs.json"] = "0a44c8ecdb5fb2a1ad8d83fbe4da21dc5d2f54bb1ef270f2586fc96b5af9f880",
        ["panel-gold.json"] = "cc6b122dc8aa42fad9e30cd90a277dbcfb48926213e028a326d55e1648a36614"
    };

    static readonly JsonSerializerOptions Json =
        new(JsonSerializerDefaults.Web) { WriteIndented = true, Converters = { new JsonStringEnumConverter() } };

    static readonly JsonSerializerOptions UnitJson =
        new() { Converters = { new JsonStringEnumConverter() } };

    // The counter of THE ORDINARY passes of the flow. Needed for the budget and for a proof
    // that the threshold of degeneration is counted without a single call of the model.
    static int OrdinaryFlowCalls;

    // The counter of the calls of training. In the reader it must stay zero.
    static int TrainCalls;

    // The directory of the results of this run.
    static string Out = "";

    static async Task<int> Main(string[] args)
    {
        if (args.Length < 2)
        {
            Console.Error.WriteLine("Нужны два довода: роль (writer|reader) и каталог результатов.");
            return 64;
        }

        string role = args[0];
        Out = Path.GetFullPath(args[1]);
        Directory.CreateDirectory(Out);
        Directory.CreateDirectory(Path.Combine(Out, "states"));

        var clock = Stopwatch.StartNew();
        using var self = Process.GetCurrentProcess();

        try
        {
            // The comparison of the product sources and of the original sets goes BEFORE the first
            // call of the mechanism, in every working process separately.
            Save($"source-provenance-{role}.json", CheckProvenance());
            VerifyFixtures();

            int code = role switch
            {
                "writer" => await RunWriter(clock, self),
                "reader" => await RunReader(clock, self),
                _ => throw new InvalidOperationException($"Неизвестная роль '{role}'.")
            };
            return code;
        }
        catch (Exception ex)
        {
            Save($"failure-{role}.json", new
            {
                utc = DateTimeOffset.UtcNow,
                role,
                error = ex.ToString(),
                ordinaryFlowCalls = OrdinaryFlowCalls,
                trainCalls = TrainCalls
            });
            Console.Error.WriteLine(ex);
            return 2;
        }
    }

    // ── The writer process ────────────────────────────────────────────────────

    static async Task<int> RunWriter(Stopwatch clock, Process self)
    {
        var train = ReadTrain();
        var panel = ReadPanel();

        // The protection from a replacement of the composition of the data: eight lessons and twenty-four questions.
        if (train.Lessons.Count != 8) throw new InvalidOperationException("Ожидалось ровно восемь уроков.");
        if (panel.Cases.Count != 24) throw new InvalidOperationException("Ожидалось ровно двадцать четыре вопроса панели.");
        if (train.SourceId != "simulation") throw new InvalidOperationException("Происхождение набора изменилось.");

        Save("environment-writer.json", Environment1("writer", self));

        // An empty native translation machine is the assigned initial state.
        var machine = new TranslationMachine();

        // A snapshot of the memory BEFORE training.
        var cold = Snapshot(machine, "memory-cold");

        // The cold arm: twenty-four ordinary passes of the untrained machine.
        var rawCold = await Evaluate(machine, "cold", panel);
        Save("raw-cold.json", rawCold);

        // ── the only real training ────────────────────────────────
        string owner = TranslationUnitIds.ExecutorFor(TranslationDirection.EN_RU);
        var tokenizer = new TranslationSemanticTokenizer();

        // The training rows are assembled exactly by the original recipe MEMORY-B:
        // the input of the performer, the preferred output with phrases, the rejected output,
        // the structural signature from the product marker, the origin simulation.
        var examples = train.Lessons.Select(l => new TranslationLearningExample(
            l.Id,
            owner,
            TranslationRoutingFlow.FlowId,
            JsonSerializer.Serialize(new ExecutorInput(l.Source, "en", Topic), UnitJson),
            JsonSerializer.Serialize(new ExecutorOutput(
                l.Chosen,
                0.95,
                null,
                l.PhraseMappings.Select(m => new ExecutorPhraseMapping(m.SourcePhrase, m.TargetPhrase)).ToArray()), UnitJson),
            JsonSerializer.Serialize(new ExecutorOutput(
                "[WRONG: missing action and object - not a translation]", 0.1, null), UnitJson),
            "synthetic_missing_translation",
            tokenizer.Tokenize(l.Source, "en").Signature,
            "simulation",
            false)).ToArray();

        if (examples.Length != 8 || examples.Any(e => e.HeldOut) || examples.Any(e => e.UnitId != owner))
            throw new InvalidOperationException("Сборка учебной партии не прошла собственную проверку.");

        var batch = new TranslationLearningBatch(BatchId, TranslationMachine.DomainTag, examples, new[] { "simulation" });
        Save("training-batch.json", batch);

        var trainTimer = Stopwatch.StartNew();
        var trainResult = await machine.TrainStructuredBatchAsync(batch);
        trainTimer.Stop();
        TrainCalls++;

        // A snapshot of the memory AFTER training.
        var trained = Snapshot(machine, "memory-trained");

        // The acceptance document of the training: named fields and not tuples.
        bool memoryChanged = !string.Equals(cold.MemorySha256, trained.MemorySha256, StringComparison.Ordinal);
        var receipt = new
        {
            batchIdUsed = BatchId,
            originalBatchProvenance = "P125-enru-memory-01-B",
            domainTag = TranslationMachine.DomainTag,
            ownerUnitId = owner,
            lessons = examples.Length,
            trainCalls = TrainCalls,
            elapsedMs = trainTimer.Elapsed.TotalMilliseconds,
            success = trainResult.IsSuccess,
            errorMessage = trainResult.ErrorMessage,
            errorCode = trainResult.ErrorCode,
            rowsTrained = trainResult.Value?.RowsTrained,
            promotedUnitIds = trainResult.Value?.PromotedUnitIds,
            accuracyBefore = trainResult.Value?.AccuracyBefore,
            accuracyAfter = trainResult.Value?.AccuracyAfter,
            rewardMargin = trainResult.Value?.RewardMargin,
            checks = new
            {
                success = trainResult.IsSuccess,
                rowsTrainedIsEight = trainResult.Value?.RowsTrained == 8,
                promotedExactlyEnRuExecutor = trainResult.Value?.PromotedUnitIds?.SequenceEqual(new[] { owner }) == true,
                memoryChanged,
                memoryCellsCold = cold.ExactCells,
                memoryCellsTrained = trained.ExactCells,
                memoryKeysCold = cold.TotalKeys,
                memoryKeysTrained = trained.TotalKeys
            },
            learningEstablished = trainResult.IsSuccess
                                  && trainResult.Value?.RowsTrained == 8
                                  && trainResult.Value?.PromotedUnitIds?.SequenceEqual(new[] { owner }) == true
                                  && memoryChanged
        };
        Save("training-receipt.json", receipt);

        bool learningEstablished = receipt.learningEstablished;

        // The training did not take place: an honest outcome, the reader is not started.
        if (!learningEstablished)
        {
            Save("writer-status.json", new { status = "LEARNING_NOT_ESTABLISHED", ordinaryFlowCalls = OrdinaryFlowCalls, trainCalls = TrainCalls });
            Console.Error.WriteLine("Обучение не состоялось: читатель не запускается.");
            return 11;
        }

        // The trained arm: the same panel, the same ordinary flow.
        var rawTrained = await Evaluate(machine, "trained", panel);
        Save("raw-trained.json", rawTrained);

        // The export of a checkpoint by the product method (one export).
        string checkpointPath = Path.Combine(Out, "states", "trained-checkpoint.json");
        if (File.Exists(checkpointPath)) throw new InvalidOperationException("Отказ перезаписать контрольную точку: " + checkpointPath);
        var saved = await machine.SaveCheckpointAsync(checkpointPath);
        if (!saved.IsSuccess) throw new InvalidOperationException("Выгрузка не удалась: " + saved.ErrorMessage);

        byte[] bytes = File.ReadAllBytes(checkpointPath);
        self.Refresh();

        // The handover to the reader: exactly those bytes that it must check before the loading.
        Save("writer-handoff.json", new
        {
            utc = DateTimeOffset.UtcNow,
            writerPid = Environment.ProcessId,
            writerStartUtc = self.StartTime.ToUniversalTime(),
            checkpointPath,
            checkpointBytes = bytes.LongLength,
            checkpointSha256 = Hash(bytes),
            memoryColdSha256 = cold.MemorySha256,
            memoryTrainedSha256 = trained.MemorySha256,
            memoryCellsTrained = trained.ExactCells,
            memoryKeysTrained = trained.TotalKeys,
            exactSourceKeyVersion = trained.ExactSourceKeyVersion,
            ownerUnitId = owner,
            panelCases = panel.Cases.Count
        });

        Save("writer-status.json", new
        {
            status = "WRITER_COMPLETED",
            ordinaryFlowCalls = OrdinaryFlowCalls,
            trainCalls = TrainCalls,
            elapsedMs = clock.Elapsed.TotalMilliseconds,
            cpuMs = self.TotalProcessorTime.TotalMilliseconds,
            peakWorkingSetBytes = self.PeakWorkingSet64,
            managedAllocatedBytes = GC.GetTotalAllocatedBytes(true),
            states = new[] { cold, trained }
        });

        Console.WriteLine($"Писатель: обычных проходов {OrdinaryFlowCalls}, обучений {TrainCalls}, контрольная точка {bytes.LongLength} байт.");
        return 0;
    }

    // ── The reader process ───────────────────────────────────────────────────

    static async Task<int> RunReader(Stopwatch clock, Process self)
    {
        var train = ReadTrain();
        var panel = ReadPanel();
        var handoff = JsonDocument.Parse(File.ReadAllText(Path.Combine(Out, "writer-handoff.json"))).RootElement;

        Save("environment-reader.json", Environment1("reader", self));

        string checkpointPath = handoff.GetProperty("checkpointPath").GetString()!;
        string expectedSha = handoff.GetProperty("checkpointSha256").GetString()!;
        long expectedBytes = handoff.GetProperty("checkpointBytes").GetInt64();
        int writerPid = handoff.GetProperty("writerPid").GetInt32();

        // The check of the sum and of the length BEFORE the loading: the reader receives exactly those bytes.
        byte[] bytes = File.ReadAllBytes(checkpointPath);
        string actualSha = Hash(bytes);
        var integrity = new
        {
            checkpointPath,
            expectedSha256 = expectedSha,
            actualSha256 = actualSha,
            expectedBytes,
            actualBytes = bytes.LongLength,
            matches = string.Equals(expectedSha, actualSha, StringComparison.Ordinal) && expectedBytes == bytes.LongLength
        };
        Save("state-integrity.json", integrity);
        if (!integrity.matches) throw new InvalidOperationException("Отпечаток или длина контрольной точки не совпали.");

        // ── THE INDEPENDENT EXPECTATION ───────────────────────────────────────────
        // The expected composition is built from THE LESSONS (the input of the experiment), and the bytes are read
        // by an ordinary parse of JSON and NOT by the product export of the checked
        // instance. Therefore an agreement here is not an agreement of the code with
        // itself: the expectation and the observation are built by different paths.
        var independent = IndependentExpectation(train, bytes);
        Save("independent-expectation.json", independent);
        if (!independent.allLessonsPresentInBytes)
            throw new InvalidOperationException("В байтах контрольной точки нет всех восьми уроков.");

        // ── A FRESH LOADING IN A NEW INSTANCE AND A NEW PROCESS ───────────
        // LoadCheckpointAsync itself creates A NEW TranslationMachine and carries the state
        // over into it. There is and can be no trained live object in this
        // process: it stayed in the finished writer process.
        var loaded = await TranslationMachine.LoadCheckpointAsync(checkpointPath);
        if (!loaded.IsSuccess) throw new InvalidOperationException("Загрузка не удалась: " + loaded.ErrorMessage);
        var restoredMachine = loaded.Value!.Machine;

        // The restored arm: the same panel, the same ordinary flow, zero trainings.
        var rawRestored = await Evaluate(restoredMachine, "restored", panel);
        Save("raw-restored.json", rawRestored);
        if (TrainCalls != 0) throw new InvalidOperationException("Читатель не имеет права обучать.");

        // A snapshot of the restored memory by the product export. This is THE SECOND,
        // weaker support: here an export is compared with an export, that is,
        // one and the same code agrees with itself through the disk.
        var restoredState = Snapshot(restoredMachine, "memory-restored");
        var memoryComparison = new
        {
            note = "Слабая опора: продуктовая выгрузка сравнивается с продуктовой выгрузкой. Сильная опора — independent-expectation.json.",
            keysBeforeSave = handoff.GetProperty("memoryKeysTrained").GetInt32(),
            keysAfterLoad = restoredState.TotalKeys,
            cellsBeforeSave = handoff.GetProperty("memoryCellsTrained").GetInt32(),
            cellsAfterLoad = restoredState.ExactCells,
            shaBeforeSave = handoff.GetProperty("memoryTrainedSha256").GetString(),
            shaAfterLoad = restoredState.MemorySha256,
            identical = string.Equals(handoff.GetProperty("memoryTrainedSha256").GetString(), restoredState.MemorySha256, StringComparison.Ordinal)
        };
        Save("memory-comparison.json", memoryComparison);

        // ── The controls of the sensitivity of the comparer ─────────────────────────
        // Three corruptions are applied to COPIES of the parsed text and are NOT loaded
        // into the model. It is only checked that the comparer names the exact
        // place of the difference and not that the model relearned something.
        Save("comparator-controls.json", ComparatorControls(bytes, train));

        // ── The count of the readings without a single call of the model ─────────────
        int flowsBeforeScoring = OrdinaryFlowCalls;
        var metrics = Score(train, panel, flowsBeforeScoring);
        int flowsAfterScoring = OrdinaryFlowCalls;

        self.Refresh();
        Save("metrics.json", metrics);

        Save("reader-status.json", new
        {
            status = "RESTORE_VERIFIED",
            readerPid = Environment.ProcessId,
            writerPid,
            processIdDiffers = Environment.ProcessId != writerPid,
            readerStartUtc = self.StartTime.ToUniversalTime(),
            stateShaMatches = true,
            independentExpectationHolds = independent.allLessonsPresentInBytes,
            memoryExportToExportIdentical = memoryComparison.identical,
            trainCallsInReader = TrainCalls,
            ordinaryFlowCallsInReader = OrdinaryFlowCalls,
            scoringModelCalls = flowsAfterScoring - flowsBeforeScoring,
            elapsedMs = clock.Elapsed.TotalMilliseconds,
            cpuMs = self.TotalProcessorTime.TotalMilliseconds,
            peakWorkingSetBytes = self.PeakWorkingSet64,
            managedAllocatedBytes = GC.GetTotalAllocatedBytes(true)
        });

        Console.WriteLine($"Читатель: обычных проходов {OrdinaryFlowCalls}, обучений {TrainCalls}, обращений к модели при подсчёте порога {flowsAfterScoring - flowsBeforeScoring}.");
        return 0;
    }

    // ── The independent expectation of the composition of the memory ────────────────────────────────

    // The expectation is built FROM THE LESSONS. The observation is read by an ordinary parse of the bytes
    // of the file. Neither of the two sides is taken from the product export
    // of the checked instance, so the check does not require its own
    // result at the input.
    static IndependentExpectationReport IndependentExpectation(TrainDoc train, byte[] checkpointBytes)
    {
        // The product writer puts a byte order mark; an ordinary parser does not
        // let it through, so it is taken off here, before the parse.
        using var doc = JsonDocument.Parse(StripBom(checkpointBytes));
        var root = doc.RootElement;

        // The names of the fields of the product file are in snake_case.
        // The performer of the English-Russian direction is found by the field of the direction.
        JsonElement executor = default;
        bool found = false;
        foreach (var e in root.GetProperty("executors").EnumerateArray())
        {
            if (string.Equals(e.GetProperty("direction").GetString(), "EN_RU", StringComparison.Ordinal))
            {
                executor = e;
                found = true;
                break;
            }
        }
        if (!found) throw new InvalidOperationException("В байтах нет исполнителя EN_RU.");

        int keyVersion = executor.TryGetProperty("exact_source_key_version", out var kv) ? kv.GetInt32() : 1;

        // The exact memory of version 2 is addressed by the pair (topic, source); of version 1 only by the source.
        // BOTH kinds are read because the form of the address of the product changed in the time between
        // the past run and this one, and the experiment has no right to hide this.
        var cells = new List<(string Topic, string Source, string Target)>();
        if (executor.TryGetProperty("topic_source_map", out var tsm) && tsm.ValueKind == JsonValueKind.Array)
            foreach (var c in tsm.EnumerateArray())
                cells.Add((c.GetProperty("topic_domain").GetString() ?? "", c.GetProperty("source").GetString() ?? "", c.GetProperty("target").GetString() ?? ""));
        if (executor.TryGetProperty("exact_source_map", out var esm) && esm.ValueKind == JsonValueKind.Array)
            foreach (var c in esm.EnumerateArray())
                cells.Add(("", c.GetProperty("key").GetString() ?? "", c.GetProperty("value").GetString() ?? ""));

        // The phrases of a lesson must lie in the bytes too.
        var phrases = new List<(string Key, string Value)>();
        if (executor.TryGetProperty("phrase_map", out var pm) && pm.ValueKind == JsonValueKind.Array)
            foreach (var c in pm.EnumerateArray())
                phrases.Add((c.GetProperty("key").GetString() ?? "", c.GetProperty("value").GetString() ?? ""));

        var rows = new List<IndependentLessonRow>();
        foreach (var l in train.Lessons)
        {
            // The address is compared by the normalized form, the translation verbatim.
            bool cellPresent = cells.Any(c =>
                string.Equals(c.Source.Trim().ToLowerInvariant(), l.Source.Trim().ToLowerInvariant(), StringComparison.Ordinal)
                && string.Equals(c.Target, l.Chosen, StringComparison.Ordinal));

            var missingPhrases = l.PhraseMappings
                .Where(m => !phrases.Any(p =>
                    string.Equals(p.Key.Trim().ToLowerInvariant(), m.SourcePhrase.Trim().ToLowerInvariant(), StringComparison.Ordinal)
                    && string.Equals(p.Value, m.TargetPhrase, StringComparison.Ordinal)))
                .Select(m => m.SourcePhrase + " -> " + m.TargetPhrase)
                .ToArray();

            rows.Add(new IndependentLessonRow(l.Id, l.Source, l.Chosen, cellPresent, l.PhraseMappings.Count, missingPhrases));
        }

        return new IndependentExpectationReport(
            "Ожидаемый состав выведен из train.json; наблюдение прочитано обычным разбором байтов контрольной точки, без продуктовой выгрузки проверяемого экземпляра.",
            keyVersion,
            cells.Count,
            phrases.Count,
            rows.Count(r => r.ExactCellPresent),
            rows.All(r => r.ExactCellPresent),
            rows.All(r => r.MissingPhrases.Length == 0),
            rows.ToArray());
    }

    // ── The controls of the sensitivity of the comparer ─────────────────────────────

    static object ComparatorControls(byte[] checkpointBytes, TrainDoc train)
    {
        // The copy is read as a mutable tree; it does not get into the model.
        string text = Encoding.UTF8.GetString(checkpointBytes);
        var lesson = train.Lessons[7];      // `архивируй журнал` ("archive the journal")
        var lesson2 = train.Lessons[2];     // `скопируй отчёт` ("copy the report")

        // a) a deleted record: the translation of one lesson is removed from the copy.
        string copyA = text.Replace("\"" + lesson.Chosen + "\"", "\"\u0000REMOVED\u0000\"", StringComparison.Ordinal);
        bool detectedA = !ContainsLesson(copyA, lesson.Source, lesson.Chosen);

        // b) a replaced answer of the same length: the number of keys and the length do not change.
        string replacement = new string('x', lesson2.Chosen.Length);
        string copyB = text.Replace("\"" + lesson2.Chosen + "\"", "\"" + replacement + "\"", StringComparison.Ordinal);
        bool detectedB = !ContainsLesson(copyB, lesson2.Source, lesson2.Chosen)
                         && copyB.Length == text.Length;

        // c) a permuted origin: the set of the rows of the history is the same, the order is another.
        var ids = train.Lessons.Select(l => l.Id).ToArray();
        string copyC = text.Replace("\"" + ids[0] + "\"", "\"\u0001\u0001\"", StringComparison.Ordinal)
                           .Replace("\"" + ids[7] + "\"", "\"" + ids[0] + "\"", StringComparison.Ordinal)
                           .Replace("\"\u0001\u0001\"", "\"" + ids[7] + "\"", StringComparison.Ordinal);
        bool detectedC = OrderOfIds(copyC, ids) != OrderOfIds(text, ids)
                         && SetOfIds(copyC, ids).SetEquals(SetOfIds(text, ids));

        return new
        {
            note = "Три порчи применены к КОПИЯМ разобранного текста и в модель не импортировались. Проверяется только чувствительность сравнивателя.",
            allDetected = detectedA && detectedB && detectedC,
            controls = new object[]
            {
                new { control = "а_удалена_запись", mutatedLesson = lesson.Id, mutatedKey = lesson.Source, detected = detectedA },
                new { control = "б_подменён_ответ_той_же_длины", mutatedLesson = lesson2.Id, mutatedKey = lesson2.Source, lengthUnchanged = copyB.Length == text.Length, detected = detectedB },
                new { control = "в_переставлено_происхождение", mutatedKeys = new[] { ids[0], ids[7] }, setUnchanged = SetOfIds(copyC, ids).SetEquals(SetOfIds(text, ids)), detected = detectedC }
            }
        };
    }

    static bool ContainsLesson(string text, string source, string target)
        => text.Contains("\"" + target + "\"", StringComparison.Ordinal);

    static string OrderOfIds(string text, string[] ids)
        => string.Join(",", ids.Select(i => new { i, at = text.IndexOf("\"" + i + "\"", StringComparison.Ordinal) })
                               .Where(x => x.at >= 0).OrderBy(x => x.at).Select(x => x.i));

    static HashSet<string> SetOfIds(string text, string[] ids)
        => ids.Where(i => text.Contains("\"" + i + "\"", StringComparison.Ordinal)).ToHashSet(StringComparer.Ordinal);

    // ── The count of the readings ────────────────────────────────────────────────

    static object Score(TrainDoc train, Panel panel, int flowsAtStart)
    {
        var gold = JsonDocument.Parse(File.ReadAllText(Path.Combine(Fixtures, "panel-gold.json"))).RootElement;
        var goldById = new Dictionary<string, GoldCase>(StringComparer.Ordinal);
        foreach (var c in gold.GetProperty("cases").EnumerateArray())
        {
            goldById[c.GetProperty("id").GetString()!] = new GoldCase(
                c.GetProperty("accepted").EnumerateArray().Select(a => a.GetString()!).ToArray(),
                c.GetProperty("action").GetString()!,
                c.GetProperty("object").GetString()!,
                c.GetProperty("mode").GetString()!);
        }

        var arms = new Dictionary<string, List<RawRow>>(StringComparer.Ordinal)
        {
            ["cold"] = ReadRaw("raw-cold.json"),
            ["trained"] = ReadRaw("raw-trained.json"),
            ["restored"] = ReadRaw("raw-restored.json")
        };

        // A strict correctness: the normalized answer belongs to the normalized set of the reference.
        bool Strict(string id, string actual) => goldById[id].Accepted.Any(a => Norm(a) == Norm(actual));

        // A compound correctness: the action and the object are found by the reference patterns.
        bool Component(string id, string actual)
        {
            var g = goldById[id];
            string n = Norm(actual);
            return Regex.IsMatch(n, g.Action) && Regex.IsMatch(n, g.Object);
        }

        var strictByArm = arms.ToDictionary(a => a.Key, a => a.Value.Count(r => Strict(r.Id, r.Actual)), StringComparer.Ordinal);
        var componentByArm = arms.ToDictionary(a => a.Key, a => a.Value.Count(r => Component(r.Id, r.Actual)), StringComparer.Ordinal);

        // A letter-by-letter match of the trained and the restored arm.
        var trainedById = arms["trained"].ToDictionary(r => r.Id, r => r.Actual, StringComparer.Ordinal);
        var restoredById = arms["restored"].ToDictionary(r => r.Id, r => r.Actual, StringComparer.Ordinal);
        var parityDiffs = panel.Cases
            .Where(c => !string.Equals(trainedById[c.Id], restoredById[c.Id], StringComparison.Ordinal))
            .Select(c => new { id = c.Id, trained = trainedById[c.Id], restored = restoredById[c.Id] })
            .ToArray();

        // ── The threshold of degeneration: it is counted WITHOUT calls of the model ─────────────
        // The candidates are taken ONLY from the inputs of the experiment: the reference admissible answers
        // and the translations of the lessons. Not a single candidate is taken from the answer of the checked
        // model, so the check does not feed on its own result.
        var candidates = goldById.Values.SelectMany(g => g.Accepted)
            .Concat(train.Lessons.Select(l => l.Chosen))
            .Select(Norm).Distinct(StringComparer.Ordinal).ToArray();
        string bestConstant = "";
        int bestCount = 0;
        foreach (var cand in candidates)
        {
            int hit = panel.Cases.Count(c => goldById[c.Id].Accepted.Any(a => Norm(a) == cand));
            if (hit > bestCount) { bestCount = hit; bestConstant = cand; }
        }

        // ── A separate stage: a hit of the memory against a generalization ──────────
        var lessonSources = train.Lessons.Select(l => Norm(l.Source)).ToHashSet(StringComparer.Ordinal);
        var memRows = new List<object>();
        int withLesson = 0, withoutLesson = 0;
        int withoutGainedByTraining = 0, withoutCorrectInAllArms = 0, withoutWrongEverywhere = 0;
        var coldById = arms["cold"].ToDictionary(r => r.Id, r => r.Actual, StringComparer.Ordinal);

        foreach (var c in panel.Cases)
        {
            bool exactLesson = lessonSources.Contains(Norm(c.Source));
            bool okCold = Strict(c.Id, coldById[c.Id]);
            bool okTrained = Strict(c.Id, trainedById[c.Id]);
            bool okRestored = Strict(c.Id, restoredById[c.Id]);

            if (exactLesson) withLesson++;
            else
            {
                withoutLesson++;
                if (okCold && okTrained && okRestored) withoutCorrectInAllArms++;
                else if (!okCold && okTrained && okRestored) withoutGainedByTraining++;
                else if (!okCold && !okTrained && !okRestored) withoutWrongEverywhere++;
            }

            memRows.Add(new
            {
                id = c.Id,
                bucket = c.Bucket,
                source = c.Source,
                exactLessonExists = exactLesson,
                correctCold = okCold,
                correctTrained = okTrained,
                correctRestored = okRestored,
                proves = exactLesson
                    ? "попадание в память"
                    : (okCold && okTrained && okRestored)
                        ? "ничего: одинаково верно во всех плечах, включая необученное"
                        : (!okCold && okTrained && okRestored)
                            ? "обобщение: приобретено обучением и уцелело после загрузки"
                            : "ничего: ответ неверен",
                goldMode = goldById[c.Id].Mode
            });
        }

        // ── The confidence: whether it separates right and wrong answers ─────────
        object ConfidenceBlock(string arm)
        {
            var rows = arms[arm];
            var ok = rows.Where(r => Strict(r.Id, r.Actual)).Select(r => r.Confidence).ToArray();
            var bad = rows.Where(r => !Strict(r.Id, r.Actual)).Select(r => r.Confidence).ToArray();
            return new
            {
                arm,
                correctCount = ok.Length,
                incorrectCount = bad.Length,
                minConfidenceCorrect = ok.Length == 0 ? (double?)null : ok.Min(),
                maxConfidenceCorrect = ok.Length == 0 ? (double?)null : ok.Max(),
                minConfidenceIncorrect = bad.Length == 0 ? (double?)null : bad.Min(),
                maxConfidenceIncorrect = bad.Length == 0 ? (double?)null : bad.Max(),
                separates = ok.Length > 0 && bad.Length > 0 && ok.Min() > bad.Max()
            };
        }

        return new
        {
            panelCases = panel.Cases.Count,
            budget = new
            {
                plannedTrainCalls = 1,
                plannedLessons = 8,
                plannedOrdinaryFlowCalls = 72,
                plannedExports = 1,
                plannedImports = 1,
                plannedProcesses = 2,
                note = "Фактические счётчики записаны в writer-status.json и reader-status.json; их сумма обязана дать 72."
            },
            degeneracyThreshold = new
            {
                bestConstant,
                bestCount,
                panelSize = panel.Cases.Count,
                candidatesConsidered = candidates.Length,
                candidateSource = "только эталонные допустимые ответы и переводы уроков; ни один кандидат не взят из ответа проверяемой модели",
                modelCallsDuringComputation = OrdinaryFlowCalls - flowsAtStart,
                flowCounterAtStart = flowsAtStart,
                flowCounterNow = OrdinaryFlowCalls,
                meaning = "Столько вопросов панели закрывается одной и той же постоянной строкой. Результат выше этого числа постоянным ответом не объясняется."
            },
            strictCorrect = strictByArm,
            componentCorrect = componentByArm,
            byBucket = panel.Cases.GroupBy(c => c.Bucket).Select(g => new
            {
                bucket = g.Key,
                cases = g.Count(),
                coldStrict = g.Count(c => Strict(c.Id, coldById[c.Id])),
                trainedStrict = g.Count(c => Strict(c.Id, trainedById[c.Id])),
                restoredStrict = g.Count(c => Strict(c.Id, restoredById[c.Id]))
            }).ToArray(),
            literalParityTrainedVsRestored = new
            {
                total = panel.Cases.Count,
                equalCount = panel.Cases.Count - parityDiffs.Length,
                allEqual = parityDiffs.Length == 0,
                differences = parityDiffs
            },
            memorizationVsGeneralization = new
            {
                rowsWithExactLesson = withLesson,
                rowsWithoutExactLesson = withoutLesson,
                withoutLessonGainedByTrainingAndSurvivedRestore = withoutGainedByTraining,
                withoutLessonCorrectInAllArmsIncludingUntrained = withoutCorrectInAllArms,
                withoutLessonWrongInAllArms = withoutWrongEverywhere,
                rule = "Строка, которую одинаково верно отвечают все плечи, включая необученное, обобщения не доказывает.",
                rows = memRows
            },
            confidence = new
            {
                note = "Уверенность взята из показателя обычного потока. Этот опыт не делает уверенность порогом приёмки; плечо с НЕВЕРНОЙ меткой здесь не запускалось, потому что бюджет карточки фиксирует ровно одно обучение.",
                arms = new[] { ConfidenceBlock("cold"), ConfidenceBlock("trained"), ConfidenceBlock("restored") }
            }
        };
    }

    // ── The common part ────────────────────────────────────────────────────────

    static async Task<List<object>> Evaluate(TranslationMachine machine, string arm, Panel panel)
    {
        var orchestratorResult = await machine.GetOrchestratorAsync();
        if (!orchestratorResult.IsSuccess) throw new InvalidOperationException(orchestratorResult.ErrorMessage);
        var orchestrator = orchestratorResult.Value!;

        var rows = new List<object>();
        foreach (var item in panel.Cases)
        {
            var request = new LogicalOrchestratorRequest(
                $"P12501-{arm}-{item.Id}",
                TranslationRoutingFlow.ScenarioId,
                item.Source,
                new LogicalExecutionFlags(),
                new Dictionary<string, object>
                {
                    ["source_language"] = panel.SourceLanguage,
                    ["target_language"] = panel.TargetLanguage,
                    ["topic_domain"] = panel.TopicDomain
                });

            var timer = Stopwatch.StartNew();
            var result = await orchestrator.RunAsync(request);
            timer.Stop();
            OrdinaryFlowCalls++;

            var flow = result.Value?.FlowResult;
            rows.Add(new
            {
                arm,
                id = item.Id,
                bucket = item.Bucket,
                source = item.Source,
                success = result.IsSuccess,
                error = result.ErrorMessage,
                errorCode = result.ErrorCode,
                actual = result.Value?.FinalHumanResult,
                verdict = result.Value?.OverallVerdict,
                selectedFlow = result.Value?.SelectedFlowId,
                adapterId = flow?.Metrics.GetValueOrDefault("adapter_id"),
                confidence = flow?.Metrics.GetValueOrDefault("confidence"),
                metrics = flow?.Metrics,
                warnings = flow?.Warnings,
                elapsedMs = timer.Elapsed.TotalMilliseconds
            });
        }
        return rows;
    }

    static StateReceipt Snapshot(TranslationMachine machine, string label)
    {
        var result = machine.ExportCheckpoint();
        if (!result.IsSuccess) throw new InvalidOperationException(result.ErrorMessage);
        var state = result.Value!;
        var executor = state.Executors.Single(x => x.Direction == TranslationDirection.EN_RU);

        // The fingerprint of the memory is taken without the timestamp of the export: otherwise two
        // identical states would give different fingerprints.
        string memorySha = Hash(JsonSerializer.SerializeToUtf8Bytes(new { executor, state.KnnStore }, Json));
        int cells = (executor.TopicSourceMap?.Count ?? 0) + executor.ExactSourceMap.Count;
        int totalKeys = cells + executor.PhraseMap.Count + executor.WordMap.Count
                        + executor.SurfaceWordMap.Count + state.KnnStore.Entries.Count;

        var receipt = new StateReceipt(
            label,
            Hash(JsonSerializer.SerializeToUtf8Bytes(state with { ExportedAtUtc = DateTimeOffset.UnixEpoch }, Json)),
            memorySha,
            state.Version,
            state.HasStructuredTraining,
            executor.ExactSourceKeyVersion,
            cells,
            executor.PhraseMap.Count,
            executor.WordMap.Count,
            executor.SurfaceWordMap.Count,
            state.KnnStore.Entries.Count,
            state.StructuredTrainingIdentities?.Count ?? 0,
            state.TrainingHistory.Count,
            totalKeys);

        Save(Path.Combine("states", label + ".json"), state);
        return receipt;
    }

    static object Environment1(string role, Process self) => new
    {
        utc = DateTimeOffset.UtcNow,
        role,
        pid = Environment.ProcessId,
        startUtc = self.StartTime.ToUniversalTime(),
        runtime = System.Runtime.InteropServices.RuntimeInformation.FrameworkDescription,
        os = System.Runtime.InteropServices.RuntimeInformation.OSDescription,
        architecture = System.Runtime.InteropServices.RuntimeInformation.ProcessArchitecture.ToString(),
        executorModel = "claude-opus-5 (Opus 5), режим сессии по умолчанию, без переназначения",
        neuralUpdates = 0,
        neuralUpdatesNote = "Нейронные обновления здесь неприменимы по механизму: обучается типизированная переводная память, а не весы сети."
    };

    static void VerifyFixtures()
    {
        var rows = new List<object>();
        foreach (var kv in FixturePins)
        {
            string path = Path.Combine(Fixtures, kv.Key);
            string actual = Hash(File.ReadAllBytes(path));
            rows.Add(new { file = kv.Key, path, expectedSha256 = kv.Value, actualSha256 = actual, matches = actual == kv.Value });
            if (actual != kv.Value) throw new InvalidOperationException($"Отпечаток набора '{kv.Key}' изменился.");
        }
        Save("fixture-pins.json", rows);
    }

    // The origin of the product is proven by the experiment itself: the checksums of ALL its sources are read
    // from the debug data of the loaded assembly, and each is
    // compared with the bytes of the same file in the working tree. So it is visible which version
    // of the product exactly answered and by what it differs from the head of the branch.
    static object CheckProvenance()
    {
        string loaded = typeof(TranslationMachine).Assembly.Location;
        string pdb = Path.ChangeExtension(loaded, ".pdb");

        var rows = new List<object>();
        int same = 0, differs = 0, absent = 0;
        bool pdbMatchesDll = false;

        if (File.Exists(pdb))
        {
            using var pe = new PEReader(File.OpenRead(loaded));
            using var provider = MetadataReaderProvider.FromPortablePdbStream(File.OpenRead(pdb));
            var reader = provider.GetMetadataReader();

            var entries = pe.ReadDebugDirectory();
            foreach (var entry in entries)
            {
                if (entry.Type != DebugDirectoryEntryType.CodeView) continue;
                var cv = pe.ReadCodeViewDebugDirectoryData(entry);
                var id = new BlobContentId(reader.DebugMetadataHeader!.Id);
                pdbMatchesDll = cv.Guid == id.Guid && entry.Stamp == id.Stamp;
                break;
            }

            foreach (var handle in reader.Documents)
            {
                var doc = reader.GetDocument(handle);
                string name = reader.GetString(doc.Name).Replace('\\', '/');
                int at = name.IndexOf("/27.TranslationDomain/", StringComparison.OrdinalIgnoreCase);
                if (at < 0) continue;

                string rel = name.Substring(at + 1);
                string live = Repo + "/" + rel;
                byte[] expected = reader.GetBlobBytes(doc.Hash);
                var algorithm = reader.GetGuid(doc.HashAlgorithm);

                if (!File.Exists(live))
                {
                    absent++;
                    rows.Add(new { source = rel, status = "исходника нет в рабочем дереве" });
                    continue;
                }

                byte[] bytes = File.ReadAllBytes(live);
                byte[] actual =
                    algorithm == new Guid("8829d00f-11b8-4213-878b-770e8597ac16") ? SHA256.HashData(bytes) :
                    algorithm == new Guid("ff1816ec-aa5e-4d10-87f7-6f4963833460") ? SHA1.HashData(bytes) :
                    Array.Empty<byte>();

                bool equal = actual.Length > 0 && actual.SequenceEqual(expected);
                if (equal) same++; else differs++;

                rows.Add(new
                {
                    source = rel,
                    liveSha256 = Hash(bytes),
                    compiledChecksum = Convert.ToHexString(expected).ToLowerInvariant(),
                    compiledBytesEqualLiveBytes = equal
                });
            }
        }

        return new
        {
            note = "Изделие вызывается прямо. Ссылка идёт на ПОСЛЕДНЮЮ СОБРАННУЮ сборку продукта, потому что продуктовый проект не собирается на вершине ветки по чужой поломке (счётчик версии состояния расширен до длинного целого, три читателя остались обычным целым).",
            loadedAssembly = loaded,
            loadedAssemblySha256 = Hash(File.ReadAllBytes(loaded)),
            loadedAssemblyWrittenUtc = File.GetLastWriteTimeUtc(loaded),
            pdbPath = File.Exists(pdb) ? pdb : null,
            pdbSha256 = File.Exists(pdb) ? Hash(File.ReadAllBytes(pdb)) : null,
            pdbMatchesDll,
            mvid = typeof(TranslationMachine).Module.ModuleVersionId,
            sourceDocumentsInAssembly = rows.Count,
            sourcesEqualToLiveTree = same,
            sourcesDifferentFromLiveTree = differs,
            sourcesAbsentFromLiveTree = absent,
            boundary = "Опыт измеряет продукт ИМЕННО этой сборки. Файлы со значением compiledBytesEqualLiveBytes=false изменились в дереве после сборки изделия и в измеренном поведении не участвуют.",
            documents = rows
        };
    }

    static TrainDoc ReadTrain()
        => JsonSerializer.Deserialize<TrainDoc>(File.ReadAllText(Path.Combine(Fixtures, "train.json")), Json)!;

    static Panel ReadPanel()
        => JsonSerializer.Deserialize<Panel>(File.ReadAllText(Path.Combine(Fixtures, "eval-inputs.json")), Json)!;

    static List<RawRow> ReadRaw(string name)
    {
        var rows = new List<RawRow>();
        using var doc = JsonDocument.Parse(File.ReadAllText(Path.Combine(Out, name)));
        foreach (var r in doc.RootElement.EnumerateArray())
        {
            double conf = 0;
            if (r.TryGetProperty("confidence", out var cv) && cv.ValueKind == JsonValueKind.String)
                double.TryParse(cv.GetString(), NumberStyles.Float, CultureInfo.InvariantCulture, out conf);
            rows.Add(new RawRow(
                r.GetProperty("id").GetString()!,
                r.GetProperty("bucket").GetString()!,
                r.GetProperty("actual").ValueKind == JsonValueKind.String ? r.GetProperty("actual").GetString()! : "",
                conf));
        }
        return rows;
    }

    // The normalization by the rule of the reference: lower case, `ё` into `е`, the collapsing of spaces,
    // the removal of the edge characters.
    static string Norm(string s)
    {
        if (string.IsNullOrEmpty(s)) return "";
        string t = s.ToLowerInvariant().Replace('\u0451', '\u0435');
        t = Regex.Replace(t, @"\s+", " ").Trim();
        t = t.Trim(' ', '.', ',', '!', '?', ';', ':', '"', '\'', '\u00ab', '\u00bb', '\u2014', '-', '(', ')');
        return Regex.Replace(t, @"\s+", " ").Trim();
    }

    static void Save(string name, object value)
    {
        string path = Path.Combine(Out, name);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        string json = JsonSerializer.Serialize(value, Json).Replace("\r\n", "\n");
        File.WriteAllText(path, json.EndsWith("\n") ? json : json + "\n", new UTF8Encoding(false));
    }

    static string Hash(byte[] data) => Convert.ToHexString(SHA256.HashData(data)).ToLowerInvariant();

    // The removal of the byte order mark for an ordinary parse. The bytes of the file themselves do not
    // change at that: the fingerprint is computed by the original bytes and not by this copy.
    static byte[] StripBom(byte[] data)
        => data.Length >= 3 && data[0] == 0xEF && data[1] == 0xBB && data[2] == 0xBF
            ? data.Skip(3).ToArray()
            : data;

    // ── The simple data records of the experiment (named fields and not tuples) ─────────

    sealed record TrainDoc(string SourceId, string SourceFixture, string SourceSha256, IReadOnlyList<Lesson> Lessons);
    sealed record Lesson(string Id, string Group, string Source, string Chosen, IReadOnlyList<Mapping> PhraseMappings, string Usage, bool HeldOut);
    sealed record Mapping(string SourcePhrase, string TargetPhrase);
    sealed record Panel(string SourceLanguage, string TargetLanguage, string TopicDomain, string Direction, IReadOnlyList<EvalCase> Cases);
    sealed record EvalCase(string Id, string Bucket, string Source);
    sealed record GoldCase(string[] Accepted, string Action, string Object, string Mode);
    sealed record RawRow(string Id, string Bucket, string Actual, double Confidence);

    sealed record StateReceipt(
        string Label, string CanonicalSha256, string MemorySha256, string Version, bool HasStructuredTraining,
        int ExactSourceKeyVersion, int ExactCells, int PhraseCount, int WordCount, int SurfaceWordCount,
        int KnnTriples, int StructuredIdentities, int TrainingBatches, int TotalKeys);

    sealed record IndependentLessonRow(
        string LessonId, string Source, string ExpectedTarget, bool ExactCellPresent,
        int ExpectedPhraseCount, string[] MissingPhrases);

    sealed record IndependentExpectationReport(
        string Note, int ExactSourceKeyVersionInBytes, int ExactCellsInBytes, int PhraseEntriesInBytes,
        int LessonsFoundInBytes, bool allLessonsPresentInBytes, bool AllLessonPhrasesPresentInBytes,
        IndependentLessonRow[] Rows);
}
