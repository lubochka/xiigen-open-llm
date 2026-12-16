// The working program of experiment P25-LEARNED-RESTORE-02 (queue Q125),
// subcase P25.2, check profile D04 (the translation from English into Russian).
//
// WHAT IS CHECKED. An empty translation memory passes a panel of 24 questions
// (the cold state), then learns exactly once on eight lessons, again
// passes the same panel (the trained state) and exports a checkpoint.
// The second process loads EXACTLY this checkpoint and passes the same
// panel a third time (the restored state) without learning anything.
// A positive conclusion is possible only if nonzero learned answers
// survived the export and the loading.
//
// ONE PROGRAM, TWO PROCESSES. The role is passed by the first argument: writer or
// reader. The launcher first brings the writer to the end, then the reader.
//
// STABILITY (the lesson of past experiments). Non-numeric values are written
// as named strings; the states are saved to the disk BEFORE the measurements are written;
// the absence of an optional observation does not bring the experiment down but is recorded as
// "not measured".
//
// The product code does not change: the program only calls its public methods.

using System.Diagnostics;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using AgentInfrastructure.Logical;
using TranslationDomain;

internal static class Program
{
    // ── The common settings of writing and reading ──────────────────────────────────────

    // The writing of the results: non-numeric values (NaN, infinity) come out
    // as named strings, Cyrillic is written as it is.
    private static readonly JsonSerializerOptions OutJson = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        NumberHandling = JsonNumberHandling.AllowNamedFloatingPointLiterals,
        Converters = { new JsonStringEnumConverter() }
    };

    // The reading of the original sets: the names of the fields in the sets are in lower camel case.
    private static readonly JsonSerializerOptions InJson = new(JsonSerializerDefaults.Web)
    {
        NumberHandling = JsonNumberHandling.AllowNamedFloatingPointLiterals,
        Converters = { new JsonStringEnumConverter() }
    };

    // The counters of the budget: how many times what was called during the life of this process.
    private static int _ordinaryFlowCalls;   // the ordinary passes of the panel
    private static int _trainCalls;          // the calls of training by a batch
    private static int _stateSnapshots;      // the snapshots of the state in memory (for the comparison)
    private static int _checkpointFileWrites; // the exports of a checkpoint to the disk
    private static int _importCalls;         // the loadings of a checkpoint from the disk

    private static string _resultRoot = "";

    // The product sources whose fingerprints are fixed before the first
    // call of the mechanism.
    private static readonly string[] ProductSources =
    {
        "27.TranslationDomain/TranslationMachine.cs",
        "27.TranslationDomain/TranslationCheckpointContracts.cs",
        "27.TranslationDomain/TranslationTrainedUnits.cs",
        "27.TranslationDomain/TranslationUnitContracts.cs",
        "27.TranslationDomain/TranslationRoutingFlow.cs",
        "27.TranslationDomain/TranslationSemanticTokenizer.cs",
        "27.TranslationDomain/TranslationDirectionAdapters.cs",
        "27.TranslationDomain/TranslationMemorySourceLaw.cs"
    };

    private static async Task<int> Main(string[] args)
    {
        if (args.Length < 4)
        {
            Console.Error.WriteLine("нужны доводы: <роль writer|reader> <каталог результатов> <корень репозитория> <каталог исходных наборов>");
            return 64;
        }

        string role = args[0];
        _resultRoot = Path.GetFullPath(args[1]);
        string repository = Path.GetFullPath(args[2]);
        string fixtures = Path.GetFullPath(args[3]);

        Directory.CreateDirectory(_resultRoot);
        Directory.CreateDirectory(Path.Combine(_resultRoot, "states"));

        var clock = Stopwatch.StartNew();
        using var self = Process.GetCurrentProcess();

        try
        {
            int code = role switch
            {
                "writer" => await RunWriterAsync(repository, fixtures),
                "reader" => await RunReaderAsync(repository, fixtures),
                _ => throw new InvalidOperationException("неизвестная роль процесса: " + role)
            };

            self.Refresh();
            Save($"cost-{role}.json", new
            {
                role,
                elapsedMs = clock.Elapsed.TotalMilliseconds,
                cpuMs = self.TotalProcessorTime.TotalMilliseconds,
                workingSetBytes = self.WorkingSet64,
                peakWorkingSetBytes = self.PeakWorkingSet64,
                managedAllocatedBytes = GC.GetTotalAllocatedBytes(true),
                ordinaryFlowCalls = _ordinaryFlowCalls,
                trainCalls = _trainCalls,
                inMemoryStateSnapshots = _stateSnapshots,
                checkpointFileWrites = _checkpointFileWrites,
                checkpointFileLoads = _importCalls,
                neuralUpdates = 0,
                neuralComment = "нейронных обновлений нет: обучается дискретная память переводчика, не веса сети",
                vram = "не измерено: обращений к видеопамяти нет",
                modelLayers = "неприменимо: нейронной модели нет",
                scope = "счётчики этого процесса целиком, включая разбор наборов и запись результатов"
            });
            return code;
        }
        catch (Exception ex)
        {
            // A failure is saved with the text, the stage and the actual counters;
            // it does not turn into a zero accuracy and is not swallowed.
            Save($"failure-{role}.json", new
            {
                role,
                utc = DateTimeOffset.UtcNow,
                error = ex.ToString(),
                ordinaryFlowCalls = _ordinaryFlowCalls,
                trainCalls = _trainCalls,
                inMemoryStateSnapshots = _stateSnapshots,
                checkpointFileWrites = _checkpointFileWrites,
                checkpointFileLoads = _importCalls
            });
            Console.Error.WriteLine(ex);
            return 2;
        }
    }

    // ── The writer process ─────────────────────────────────────────────────────

    private static async Task<int> RunWriterAsync(string repository, string fixtures)
    {
        // 0. Fixing the origin: the fingerprints of the product sources,
        //    of the original sets and of the loaded assembly BEFORE the first call.
        var provenance = BuildProvenance(repository, fixtures);
        Save("source-provenance.json", provenance);

        var panel = ReadJson<Panel>(Path.Combine(fixtures, "eval-inputs.json"));
        var gold = ReadJson<GoldDoc>(Path.Combine(fixtures, "panel-gold.json"));
        var trainDoc = ReadJson<TrainDoc>(Path.Combine(fixtures, "train.json"));
        string batchPath = Path.Combine(fixtures, "independent-review", "rerun", "training-batch-B.json");
        var savedBatch = ReadJson<TranslationLearningBatch>(batchPath);

        if (panel.Cases.Count != 24) throw new InvalidOperationException($"панель должна содержать 24 вопроса, получено {panel.Cases.Count}");
        if (gold.Cases.Count != 24) throw new InvalidOperationException($"эталон должен содержать 24 строки, получено {gold.Cases.Count}");
        if (trainDoc.Lessons.Count != 8) throw new InvalidOperationException($"уроков должно быть 8, получено {trainDoc.Lessons.Count}");
        if (savedBatch.Examples.Count != 8) throw new InvalidOperationException($"в сохранённой партии должно быть 8 примеров, получено {savedBatch.Examples.Count}");

        string owner = TranslationUnitIds.ExecutorFor(TranslationDirection.EN_RU);
        if (savedBatch.Examples.Any(e => e.UnitId != owner))
            throw new InvalidOperationException("в сохранённой партии есть пример не для англо-русского исполнителя");
        if (savedBatch.Examples.Any(e => e.HeldOut))
            throw new InvalidOperationException("в сохранённой партии есть отложенный пример; отложенных быть не должно");

        // 1. An empty native translation machine and its cold state.
        var machine = new TranslationMachine();
        var coldCheckpoint = Export(machine);
        var coldMemory = Flatten(coldCheckpoint);
        Save("states/memory-cold.json", coldMemory);

        // 2. The panel of 24 questions on an empty memory.
        var coldAnswers = await RunPanelAsync(machine, "cold", panel);
        Save("raw-cold.json", coldAnswers);

        // 3. Exactly ONE call of training by a batch of eight lessons.
        //    The identifier of the run is new, the origin of the original batch is preserved.
        string runBatchId = "P2502-LEARNED-RESTORE-02-B";
        var batch = savedBatch with { BatchId = runBatchId };
        var trainTimer = Stopwatch.StartNew();
        _trainCalls++;
        var trainResult = await machine.TrainStructuredBatchAsync(batch);
        trainTimer.Stop();

        var trainedCheckpoint = trainResult.IsSuccess ? Export(machine) : coldCheckpoint;
        var trainedMemory = trainResult.IsSuccess ? Flatten(trainedCheckpoint) : coldMemory;
        // The state is put on the disk BEFORE any measurements and conclusions.
        if (trainResult.IsSuccess) Save("states/memory-trained.json", trainedMemory);

        bool memoryChanged = !DictEqual(coldMemory, trainedMemory);
        bool rowsOk = trainResult.IsSuccess && trainResult.Value.RowsTrained == 8;
        bool promotedOk = trainResult.IsSuccess
                          && trainResult.Value.PromotedUnitIds != null
                          && trainResult.Value.PromotedUnitIds.Count == 1
                          && trainResult.Value.PromotedUnitIds[0] == owner;
        bool learningEstablished = trainResult.IsSuccess && rowsOk && promotedOk && memoryChanged;

        var receipt = new
        {
            batchIdUsed = runBatchId,
            originalBatchId = savedBatch.BatchId,
            domainTag = batch.DomainTag,
            ownerUnitId = owner,
            lessons = batch.Examples.Count,
            trainCalls = _trainCalls,
            elapsedMs = trainTimer.Elapsed.TotalMilliseconds,
            success = trainResult.IsSuccess,
            errorMessage = trainResult.IsSuccess ? null : trainResult.ErrorMessage,
            errorCode = trainResult.IsSuccess ? null : trainResult.ErrorCode,
            rowsTrained = trainResult.IsSuccess ? trainResult.Value.RowsTrained : (int?)null,
            promotedUnitIds = trainResult.IsSuccess ? trainResult.Value.PromotedUnitIds : null,
            accuracyBefore = trainResult.IsSuccess ? trainResult.Value.AccuracyBefore : (double?)null,
            accuracyAfter = trainResult.IsSuccess ? trainResult.Value.AccuracyAfter : (double?)null,
            rewardMargin = trainResult.IsSuccess ? trainResult.Value.RewardMargin : (double?)null,
            checks = new
            {
                success = trainResult.IsSuccess,
                rowsTrainedIsEight = rowsOk,
                promotedExactlyEnRuExecutor = promotedOk,
                memoryChanged,
                memoryKeysCold = coldMemory.Count,
                memoryKeysTrained = trainedMemory.Count
            },
            learningEstablished
        };
        Save("training-receipt.json", receipt);

        if (!learningEstablished)
        {
            // An honest outcome: no training took place. The raw data are saved,
            // a checked cold restoration is NOT declared.
            Save("writer-status.json", new
            {
                status = "LEARNING_NOT_ESTABLISHED",
                reason = !trainResult.IsSuccess ? "вызов обучения вернул отказ"
                        : !rowsOk ? "число обученных строк не равно восьми"
                        : !promotedOk ? "продвинут не ровно англо-русский исполнитель"
                        : "память не изменилась после обучения",
                coldAnswers = coldAnswers.Count,
                trainedAnswers = 0
            });
            Console.Error.WriteLine("обучение не состоялось: " + (trainResult.IsSuccess ? "проверки партии не прошли" : trainResult.ErrorMessage));
            return 11;
        }

        // 4. The same panel on the trained memory.
        var trainedAnswers = await RunPanelAsync(machine, "trained", panel);
        Save("raw-trained.json", trainedAnswers);

        // 5. The export of a checkpoint into the directory of the results (exactly one).
        string statePath = Path.Combine(_resultRoot, "states", "trained-checkpoint.json");
        if (File.Exists(statePath))
            throw new InvalidOperationException("отказ перезаписать уже существующую контрольную точку: " + statePath);
        _checkpointFileWrites++;
        var saved = await machine.SaveCheckpointAsync(statePath);
        if (!saved.IsSuccess)
            throw new InvalidOperationException("выгрузка контрольной точки не удалась: " + saved.ErrorMessage + " / " + saved.ErrorCode);

        var stateBytes = File.ReadAllBytes(statePath);
        var handoff = new
        {
            utc = DateTimeOffset.UtcNow,
            checkpointPath = statePath,
            checkpointBytes = stateBytes.LongLength,
            checkpointSha256 = Hash(stateBytes),
            memoryTrainedSha256 = HashOfMap(trainedMemory),
            memoryColdSha256 = HashOfMap(coldMemory),
            memoryKeysTrained = trainedMemory.Count,
            ownerUnitId = owner,
            panelCases = panel.Cases.Count,
            writerPid = Environment.ProcessId
        };
        Save("writer-handoff.json", handoff);

        // The evaluation of two states of the writer by the reference.
        var coldScore = Score(coldAnswers, gold);
        var trainedScore = Score(trainedAnswers, gold);
        Save("writer-status.json", new
        {
            status = "WRITER_COMPLETED",
            learningEstablished = true,
            cold = coldScore,
            trained = trainedScore,
            ordinaryFlowCalls = _ordinaryFlowCalls,
            trainCalls = _trainCalls,
            checkpointFileWrites = _checkpointFileWrites,
            inMemoryStateSnapshots = _stateSnapshots
        });

        Console.WriteLine($"писатель: холодных ответов {coldAnswers.Count}, обученных {trainedAnswers.Count}, обучений 1, строк обучено {trainResult.Value.RowsTrained}.");
        Console.WriteLine($"писатель: строгая правильность холодного {coldScore.StrictCorrect}/24, обученного {trainedScore.StrictCorrect}/24.");
        return 0;
    }

    // ── The reader process ─────────────────────────────────────────────────────

    private static async Task<int> RunReaderAsync(string repository, string fixtures)
    {
        // 0. The same fixings of the origin in a NEW process.
        Save("source-provenance-reader.json", BuildProvenance(repository, fixtures));

        var panel = ReadJson<Panel>(Path.Combine(fixtures, "eval-inputs.json"));
        var gold = ReadJson<GoldDoc>(Path.Combine(fixtures, "panel-gold.json"));
        var handoff = ReadJson<Handoff>(Path.Combine(_resultRoot, "writer-handoff.json"));
        var coldAnswers = ReadJson<List<Answer>>(Path.Combine(_resultRoot, "raw-cold.json"));
        var trainedAnswers = ReadJson<List<Answer>>(Path.Combine(_resultRoot, "raw-trained.json"));
        // The map is read by an ordinary dictionary and is at once carried over into one ordered
        // by bytes: so the comparison of the keys does not depend on language rules.
        var trainedMemoryRaw = ReadJson<Dictionary<string, string>>(Path.Combine(_resultRoot, "states", "memory-trained.json"));
        var trainedMemory = new SortedDictionary<string, string>(trainedMemoryRaw, StringComparer.Ordinal);

        // 1. The checksum of the written state before any loading.
        string statePath = handoff.CheckpointPath;
        if (!File.Exists(statePath)) throw new InvalidOperationException("контрольная точка писателя не найдена: " + statePath);
        var stateBytes = File.ReadAllBytes(statePath);
        string actualSha = Hash(stateBytes);
        bool shaMatches = actualSha == handoff.CheckpointSha256;
        Save("state-integrity.json", new
        {
            checkpointPath = statePath,
            expectedSha256 = handoff.CheckpointSha256,
            actualSha256 = actualSha,
            expectedBytes = handoff.CheckpointBytes,
            actualBytes = stateBytes.LongLength,
            matches = shaMatches
        });
        if (!shaMatches) throw new InvalidOperationException("контрольная сумма записанного состояния не совпала; загрузка отменена");

        // 2. The loading of exactly this full checkpoint in a NEW machine.
        _importCalls++;
        var loaded = await TranslationMachine.LoadCheckpointAsync(statePath);
        if (!loaded.IsSuccess)
            throw new InvalidOperationException("загрузка контрольной точки не удалась: " + loaded.ErrorMessage + " / " + loaded.ErrorCode);
        var restoredMachine = loaded.Value.Machine;

        // 3. The same panel with the same inputs, without a substitution of the reference, without training.
        var restoredAnswers = await RunPanelAsync(restoredMachine, "restored", panel);
        Save("raw-restored.json", restoredAnswers);

        // 4. The comparison of the typed memory and of EVERY literal answer.
        var restoredCheckpoint = Export(restoredMachine);
        var restoredMemory = Flatten(restoredCheckpoint);
        Save("states/memory-restored.json", restoredMemory);

        var memoryDiff = Compare(trainedMemory, restoredMemory);
        Save("memory-comparison.json", new
        {
            keysBeforeSave = trainedMemory.Count,
            keysAfterLoad = restoredMemory.Count,
            shaBeforeSave = HashOfMap(trainedMemory),
            shaAfterLoad = HashOfMap(restoredMemory),
            identical = memoryDiff.Identical,
            missingAfterLoad = memoryDiff.MissingInB,
            extraAfterLoad = memoryDiff.ExtraInB,
            changedValues = memoryDiff.Changed
        });

        var literalDiff = CompareAnswers(trainedAnswers, restoredAnswers);
        Save("literal-output-comparison.json", literalDiff);

        // 5. Three artificial copies of the snapshot: the check that the comparer catches
        //    a difference by a concrete key. These copies are NOT imported.
        var controls = BuildArtificialControls(restoredMemory);
        Save("comparator-controls.json", controls);

        // 6. The measurements over three states.
        var coldScore = Score(coldAnswers, gold);
        var trainedScore = Score(trainedAnswers, gold);
        var restoredScore = Score(restoredAnswers, gold);
        var ceiling = ConstantAnswerCeiling(gold);

        var gained = new List<object>();
        var lost = new List<object>();
        foreach (var g in gold.Cases)
        {
            bool c = coldScore.PerCase[g.Id].StrictOk;
            bool r = restoredScore.PerCase[g.Id].StrictOk;
            if (!c && r) gained.Add(new { id = g.Id, bucket = BucketOf(panel, g.Id), coldAnswer = AnswerOf(coldAnswers, g.Id), restoredAnswer = AnswerOf(restoredAnswers, g.Id) });
            if (c && !r) lost.Add(new { id = g.Id, bucket = BucketOf(panel, g.Id), coldAnswer = AnswerOf(coldAnswers, g.Id), restoredAnswer = AnswerOf(restoredAnswers, g.Id) });
        }

        var retentionLost = new List<object>();
        foreach (var g in gold.Cases)
        {
            if (trainedScore.PerCase[g.Id].StrictOk && !restoredScore.PerCase[g.Id].StrictOk)
                retentionLost.Add(new { id = g.Id, trainedAnswer = AnswerOf(trainedAnswers, g.Id), restoredAnswer = AnswerOf(restoredAnswers, g.Id) });
        }

        // The retention of nonzero learned answers is obligatory for a positive conclusion.
        int nonEmptyTrainedCorrect = trainedScore.StrictCorrect;
        bool retentionProven = memoryDiff.Identical
                               && literalDiff.AllEqual
                               && nonEmptyTrainedCorrect > 0
                               && restoredScore.StrictCorrect == trainedScore.StrictCorrect
                               && retentionLost.Count == 0;

        var metrics = new
        {
            panelCases = panel.Cases.Count,
            constantAnswerCeiling = ceiling,
            strictCorrect = new { cold = coldScore.StrictCorrect, trained = trainedScore.StrictCorrect, restored = restoredScore.StrictCorrect },
            componentCorrect = new { cold = coldScore.ComponentCorrect, trained = trainedScore.ComponentCorrect, restored = restoredScore.ComponentCorrect },
            byBucket = BucketTable(panel, coldScore, trainedScore, restoredScore),
            outputParityTrainedVsRestored = new { equal = literalDiff.EqualCount, total = literalDiff.Total, allEqual = literalDiff.AllEqual },
            outputParityColdVsTrained = CompareAnswers(coldAnswers, trainedAnswers).EqualCount,
            memoryIdenticalAfterRestore = memoryDiff.Identical,
            gainedVsCold = gained,
            lostVsCold = lost,
            lostVsTrained = retentionLost,
            retentionProven,
            budget = new
            {
                plannedTrainCalls = 1,
                plannedLessons = 8,
                plannedOrdinaryFlowCalls = 72,
                plannedExport = 1,
                plannedImport = 1,
                plannedProcesses = 2,
                actualOrdinaryFlowCallsThisProcess = _ordinaryFlowCalls,
                actualCheckpointFileLoadsThisProcess = _importCalls,
                actualInMemorySnapshotsThisProcess = _stateSnapshots,
                actualTrainCallsThisProcess = _trainCalls,
                snapshotNote = "снимки состояния в памяти — это чтение состояния для сравнения, а не выгрузка файла; выгрузка на диск одна, загрузка одна"
            }
        };
        Save("metrics.json", metrics);

        Save("reader-status.json", new
        {
            status = retentionProven ? "RESTORE_VERIFIED" : "RESTORE_NOT_VERIFIED",
            stateShaMatches = shaMatches,
            memoryIdentical = memoryDiff.Identical,
            literalOutputsIdentical = literalDiff.AllEqual,
            controlsAllDetected = controls.AllDetected,
            restoredStrictCorrect = restoredScore.StrictCorrect,
            trainedStrictCorrect = trainedScore.StrictCorrect
        });

        Console.WriteLine($"читатель: восстановленных ответов {restoredAnswers.Count}; совпадение буквальных ответов {literalDiff.EqualCount}/{literalDiff.Total}; память идентична: {memoryDiff.Identical}.");
        Console.WriteLine($"читатель: строгая правильность холодного {coldScore.StrictCorrect}/24, обученного {trainedScore.StrictCorrect}/24, восстановленного {restoredScore.StrictCorrect}/24; потолок постоянного ответа {ceiling.BestCount}/24.");
        Console.WriteLine($"читатель: искусственные контроли обнаружены: {controls.AllDetected}.");
        return retentionProven && controls.AllDetected ? 0 : 12;
    }

    // ── The ordinary flow: one panel of 24 questions ────────────────────────────

    private static async Task<List<Answer>> RunPanelAsync(TranslationMachine machine, string phase, Panel panel)
    {
        var orchestratorResult = await machine.GetOrchestratorAsync();
        if (!orchestratorResult.IsSuccess)
            throw new InvalidOperationException("исполнитель потока недоступен: " + orchestratorResult.ErrorMessage);
        var orchestrator = orchestratorResult.Value;

        var answers = new List<Answer>();
        foreach (var item in panel.Cases)
        {
            var request = new LogicalOrchestratorRequest(
                $"P2502-{phase}-{item.Id}",
                TranslationRoutingFlow.ScenarioId,
                item.Source,
                new LogicalExecutionFlags(),
                new Dictionary<string, object>
                {
                    { "source_language", panel.SourceLanguage },
                    { "target_language", panel.TargetLanguage },
                    { "topic_domain", panel.TopicDomain }
                });

            var timer = Stopwatch.StartNew();
            _ordinaryFlowCalls++;
            var result = await orchestrator.RunAsync(request);
            timer.Stop();

            var flow = result.Value?.FlowResult;
            answers.Add(new Answer
            {
                Phase = phase,
                Id = item.Id,
                Bucket = item.Bucket,
                Source = item.Source,
                Success = result.IsSuccess,
                Error = result.IsSuccess ? null : result.ErrorMessage,
                ErrorCode = result.IsSuccess ? null : result.ErrorCode,
                Actual = result.Value?.FinalHumanResult,
                Verdict = result.Value?.OverallVerdict,
                SelectedFlow = result.Value?.SelectedFlowId,
                AdapterId = flow?.Metrics != null && flow.Metrics.TryGetValue("adapter_id", out var ad) ? ad : null,
                Summary = flow?.Summary?.ToString(),
                ElapsedMs = timer.Elapsed.TotalMilliseconds
            });
        }
        return answers;
    }

    // ── The typed memory: a flat map "key → value" ───────────────

    // A flat map makes a difference addressable: the comparer names the exact
    // key and not only a counter or the name of a route.
    private static SortedDictionary<string, string> Flatten(TranslationMachineCheckpoint cp)
    {
        var map = new SortedDictionary<string, string>(StringComparer.Ordinal);
        map["machine.schema_version"] = cp.SchemaVersion.ToString(CultureInfo.InvariantCulture);
        map["machine.machine_id"] = cp.MachineId;
        map["machine.domain_tag"] = cp.DomainTag;
        map["machine.version"] = cp.Version;
        map["machine.has_structured_training"] = cp.HasStructuredTraining ? "true" : "false";
        map["machine.accuracy_after_last_batch"] = cp.AccuracyAfterLastBatch.ToString("R", CultureInfo.InvariantCulture);

        foreach (var e in cp.Executors.OrderBy(x => x.Direction.ToString(), StringComparer.Ordinal))
        {
            string d = e.Direction.ToString();
            foreach (var w in e.WordMap) map[$"executor[{d}].word[{w.Lemma}|{w.Concept}]"] = w.Target;
            foreach (var s in e.SurfaceWordMap) map[$"executor[{d}].surface[{s.Key}]"] = s.Value;
            foreach (var p in e.PhraseMap) map[$"executor[{d}].phrase[{p.Key}]"] = p.Value;
            foreach (var x in e.ExactSourceMap) map[$"executor[{d}].exact_source[{x.Key}]"] = x.Value;
            map[$"executor[{d}].counts"] = $"word={e.WordMap.Count};surface={e.SurfaceWordMap.Count};phrase={e.PhraseMap.Count};exact={e.ExactSourceMap.Count}";
        }

        foreach (var k in cp.KnnStore.Entries) map[$"knn[{k.Signature}|{k.Source}]"] = k.Target;
        map["knn.count"] = cp.KnnStore.Entries.Count.ToString(CultureInfo.InvariantCulture);

        foreach (var pc in cp.SemanticTokenizer.PatternCorrections) map[$"tokenizer.pattern[{pc.Signature}]"] = pc.Pattern.ToString();
        foreach (var sc in cp.SemanticTokenizer.SignatureCorrections) map[$"tokenizer.signature[{sc.NormalizedRawText}]"] = $"{sc.Pattern}|{sc.TokenizerSignature}";

        foreach (var cr in cp.QualityVerifier.ConceptRules) map[$"verifier.concept_rule[{cr}]"] = "present";
        foreach (var rt in cp.QualityVerifier.RequiredTermsBySignature) map[$"verifier.required_by_signature[{rt}]"] = "present";
        foreach (var rm in cp.QualityVerifier.RequiredTermsBySourceMarker) map[$"verifier.required_by_marker[{rm}]"] = "present";
        map["verifier.counts"] = $"concept={cp.QualityVerifier.ConceptRules.Count};by_signature={cp.QualityVerifier.RequiredTermsBySignature.Count};by_marker={cp.QualityVerifier.RequiredTermsBySourceMarker.Count}";
        map["tokenizer.counts"] = $"pattern={cp.SemanticTokenizer.PatternCorrections.Count};signature={cp.SemanticTokenizer.SignatureCorrections.Count}";

        var identities = cp.StructuredTrainingIdentities ?? new List<TranslationStructuredTrainingIdentityCheckpoint>();
        for (int i = 0; i < identities.Count; i++)
        {
            var id = identities[i];
            // The set of the origin: it is addressed by the number of the example.
            map[$"provenance[{id.ExampleId}]"] = $"{id.SourceId}|{id.UnitId}|{id.BatchId}";
            // The order of the origin: it is addressed by the position so that a permutation
            // is visible even with an unchanged set.
            map[$"provenance_order[{i:00}]"] = id.ExampleId;
        }
        map["provenance.count"] = identities.Count.ToString(CultureInfo.InvariantCulture);

        for (int i = 0; i < cp.TrainingHistory.Count; i++)
        {
            var h = cp.TrainingHistory[i];
            map[$"history[{i:00}]"] = $"{h.BatchId}|rows={h.RowsTrained}|promoted={string.Join(",", h.PromotedUnitIds ?? new List<string>())}";
        }
        map["history.count"] = cp.TrainingHistory.Count.ToString(CultureInfo.InvariantCulture);
        return map;
    }

    private static TranslationMachineCheckpoint Export(TranslationMachine machine)
    {
        _stateSnapshots++;
        var r = machine.ExportCheckpoint();
        if (!r.IsSuccess) throw new InvalidOperationException("выгрузка состояния в память не удалась: " + r.ErrorMessage);
        return r.Value;
    }

    // ── The comparer ─────────────────────────────────────────────────────────

    // One difference found: the exact key and two values.
    private sealed record KeyChange(string Key, string Before, string After);

    private sealed class DiffResult
    {
        public bool Identical { get; set; }
        public List<string> MissingInB { get; set; } = new();
        public List<string> ExtraInB { get; set; } = new();
        public List<KeyChange> Changed { get; set; } = new();
    }

    private static DiffResult Compare(IDictionary<string, string> a, IDictionary<string, string> b)
    {
        var d = new DiffResult();
        foreach (var kv in a)
        {
            if (!b.TryGetValue(kv.Key, out var v)) d.MissingInB.Add(kv.Key);
            else if (!string.Equals(v, kv.Value, StringComparison.Ordinal))
                d.Changed.Add(new KeyChange(kv.Key, kv.Value, v));
        }
        foreach (var kv in b) if (!a.ContainsKey(kv.Key)) d.ExtraInB.Add(kv.Key);
        d.Identical = d.MissingInB.Count == 0 && d.ExtraInB.Count == 0 && d.Changed.Count == 0;
        return d;
    }

    private static bool DictEqual(IDictionary<string, string> a, IDictionary<string, string> b) => Compare(a, b).Identical;

    // ── Three artificial copies of the snapshot (without new passes) ──────────────────

    private sealed class ControlsResult
    {
        public bool AllDetected { get; set; }
        public string Note { get; set; } = "";
        public List<object> Controls { get; set; } = new();
    }

    private static ControlsResult BuildArtificialControls(SortedDictionary<string, string> snapshot)
    {
        var res = new ControlsResult
        {
            Note = "Три копии снимка строятся в памяти читателя и НЕ импортируются в модель. " +
                   "Проверяется только то, что сравниватель называет точный ключ различия."
        };

        // (a) delete one learned record.
        string removableKey = snapshot.Keys.FirstOrDefault(k => k.Contains(".exact_source[", StringComparison.Ordinal))
                              ?? snapshot.Keys.FirstOrDefault(k => k.StartsWith("knn[", StringComparison.Ordinal));
        var copyA = new SortedDictionary<string, string>(snapshot, StringComparer.Ordinal);
        bool detectedA = false;
        object detailA;
        if (removableKey == null)
        {
            detailA = new { control = "а_удалена_запись", applied = false, reason = "в снимке нет выученной записи для удаления" };
        }
        else
        {
            copyA.Remove(removableKey);
            var dA = Compare(snapshot, copyA);
            detectedA = !dA.Identical && dA.MissingInB.Count == 1 && dA.MissingInB[0] == removableKey;
            detailA = new { control = "а_удалена_запись", applied = true, mutatedKey = removableKey, detected = detectedA, reportedMissing = dA.MissingInB, reportedChanged = dA.Changed };
        }
        res.Controls.Add(detailA);

        // (b) keep the name and the size but replace the answer.
        string swapKey = snapshot.Keys.Where(k => k.Contains(".exact_source[", StringComparison.Ordinal))
                                      .Skip(1).FirstOrDefault()
                         ?? snapshot.Keys.FirstOrDefault(k => k.Contains(".phrase[", StringComparison.Ordinal));
        var copyB = new SortedDictionary<string, string>(snapshot, StringComparer.Ordinal);
        bool detectedB = false;
        object detailB;
        if (swapKey == null)
        {
            detailB = new { control = "б_подменён_ответ", applied = false, reason = "в снимке нет подходящей записи для подмены" };
        }
        else
        {
            string original = copyB[swapKey];
            // The length is kept: only the content of the value changes.
            string swapped = new string('x', original.Length);
            copyB[swapKey] = swapped;
            var dB = Compare(snapshot, copyB);
            detectedB = !dB.Identical && dB.MissingInB.Count == 0 && dB.ExtraInB.Count == 0 && dB.Changed.Count == 1;
            detailB = new
            {
                control = "б_подменён_ответ",
                applied = true,
                mutatedKey = swapKey,
                keyCountUnchanged = copyB.Count == snapshot.Count,
                valueLengthUnchanged = swapped.Length == original.Length,
                detected = detectedB,
                reportedChanged = dB.Changed
            };
        }
        res.Controls.Add(detailB);

        // (c) permute the origin: the set is the same, the order is another.
        var orderKeys = snapshot.Keys.Where(k => k.StartsWith("provenance_order[", StringComparison.Ordinal)).OrderBy(k => k, StringComparer.Ordinal).ToList();
        var copyC = new SortedDictionary<string, string>(snapshot, StringComparer.Ordinal);
        bool detectedC = false;
        object detailC;
        if (orderKeys.Count < 2)
        {
            detailC = new { control = "в_переставлено_происхождение", applied = false, reason = "в снимке меньше двух строк происхождения" };
        }
        else
        {
            string first = orderKeys[0], last = orderKeys[^1];
            (copyC[first], copyC[last]) = (copyC[last], copyC[first]);
            var dC = Compare(snapshot, copyC);
            var changedKeys = dC.Changed.Select(o => o.Key).OrderBy(k => k, StringComparer.Ordinal).ToList();
            detectedC = !dC.Identical && changedKeys.Count == 2 && changedKeys[0] == first && changedKeys[1] == last;
            detailC = new
            {
                control = "в_переставлено_происхождение",
                applied = true,
                mutatedKeys = new[] { first, last },
                setOfProvenanceRowsUnchanged = true,
                detected = detectedC,
                reportedChanged = dC.Changed
            };
        }
        res.Controls.Add(detailC);

        res.AllDetected = detectedA && detectedB && detectedC;
        return res;
    }

    // ── The evaluation by the reference ────────────────────────────────────────────────────

    private sealed class CaseScore
    {
        public string Id { get; set; }
        public string Actual { get; set; }
        public string Normalized { get; set; }
        public bool StrictOk { get; set; }
        public bool ActionOk { get; set; }
        public bool ObjectOk { get; set; }
        public bool ModeOk { get; set; }
        public bool ComponentOk { get; set; }
    }

    private sealed class PanelScore
    {
        public int StrictCorrect { get; set; }
        public int ComponentCorrect { get; set; }
        public int Empty { get; set; }
        public Dictionary<string, CaseScore> PerCase { get; set; } = new();
    }

    private static string Norm(string s)
    {
        if (string.IsNullOrWhiteSpace(s)) return "";
        var t = s.ToLowerInvariant().Replace('ё', 'е'); // «ё» -> «е»
        t = Regex.Replace(t, @"\s+", " ").Trim();
        t = t.Trim(' ', '.', ',', '!', '?', ';', ':', '"', '\'', '«', '»', '-', '—', '–');
        t = Regex.Replace(t, @"\s+", " ").Trim();
        return t;
    }

    private static PanelScore Score(List<Answer> answers, GoldDoc gold)
    {
        var score = new PanelScore();
        var byId = answers.ToDictionary(a => a.Id, a => a);
        foreach (var g in gold.Cases)
        {
            string raw = byId.TryGetValue(g.Id, out var a) ? (a.Actual ?? "") : "";
            string n = Norm(raw);
            bool strict = g.Accepted.Any(acc => Norm(acc) == n) && n.Length > 0;
            bool actionOk = n.Length > 0 && !string.IsNullOrEmpty(g.Action) && n.Contains(g.Action, StringComparison.Ordinal);
            bool objectOk = n.Length > 0 && !string.IsNullOrEmpty(g.Object) && Regex.IsMatch(n, g.Object);
            bool modeOk = g.Mode switch
            {
                "negative" => Regex.IsMatch(n, @"(^|\s)не(\s|$)"),
                "quantity" => !string.IsNullOrEmpty(g.Quantity) && Regex.IsMatch(n, g.Quantity),
                "two_objects" => !string.IsNullOrEmpty(g.SecondObject) && Regex.IsMatch(n, g.SecondObject),
                "question" => raw.Contains('?') || Regex.IsMatch(n, @"(^|\s)ли(\s|$)"),
                _ => n.Length > 0
            };
            bool componentOk = actionOk && objectOk && modeOk;
            if (strict) score.StrictCorrect++;
            if (componentOk) score.ComponentCorrect++;
            if (n.Length == 0) score.Empty++;
            score.PerCase[g.Id] = new CaseScore
            {
                Id = g.Id,
                Actual = raw,
                Normalized = n,
                StrictOk = strict,
                ActionOk = actionOk,
                ObjectOk = objectOk,
                ModeOk = modeOk,
                ComponentOk = componentOk
            };
        }
        return score;
    }

    // The ceiling of a constant answer: how many questions of the panel one and the
    // same constant string closes. A result above this number is not explained
    // by a constant answer.
    private sealed record Ceiling(string BestConstant, int BestCount, int PanelSize, int CandidatesConsidered, string Meaning);

    private static Ceiling ConstantAnswerCeiling(GoldDoc gold)
    {
        var candidates = gold.Cases.SelectMany(c => c.Accepted).Select(Norm).Distinct(StringComparer.Ordinal).ToList();
        string best = "";
        int bestCount = 0;
        foreach (var cand in candidates)
        {
            int hit = gold.Cases.Count(c => c.Accepted.Any(acc => Norm(acc) == cand));
            if (hit > bestCount) { bestCount = hit; best = cand; }
        }
        return new Ceiling(
            best,
            bestCount,
            gold.Cases.Count,
            candidates.Count,
            "Столько вопросов панели можно закрыть одной и той же постоянной строкой; результат выше этого числа не объясняется постоянным ответом.");
    }

    private sealed class AnswerDiff
    {
        public int Total { get; set; }
        public int EqualCount { get; set; }
        public bool AllEqual { get; set; }
        public List<object> Differences { get; set; } = new();
    }

    private static AnswerDiff CompareAnswers(List<Answer> a, List<Answer> b)
    {
        var diff = new AnswerDiff { Total = a.Count };
        var byId = b.ToDictionary(x => x.Id, x => x);
        foreach (var left in a)
        {
            if (!byId.TryGetValue(left.Id, out var right))
            {
                diff.Differences.Add(new { id = left.Id, reason = "нет ответа во втором состоянии" });
                continue;
            }
            bool same = string.Equals(left.Actual ?? "", right.Actual ?? "", StringComparison.Ordinal)
                        && left.Success == right.Success
                        && string.Equals(left.Verdict ?? "", right.Verdict ?? "", StringComparison.Ordinal);
            if (same) diff.EqualCount++;
            else diff.Differences.Add(new
            {
                id = left.Id,
                before = left.Actual,
                after = right.Actual,
                beforeVerdict = left.Verdict,
                afterVerdict = right.Verdict
            });
        }
        diff.AllEqual = diff.EqualCount == diff.Total && diff.Total > 0;
        return diff;
    }

    private static object BucketTable(Panel panel, PanelScore cold, PanelScore trained, PanelScore restored)
    {
        var rows = new List<object>();
        foreach (var bucket in panel.Cases.Select(c => c.Bucket).Distinct())
        {
            var ids = panel.Cases.Where(c => c.Bucket == bucket).Select(c => c.Id).ToList();
            rows.Add(new
            {
                bucket,
                cases = ids.Count,
                coldStrict = ids.Count(i => cold.PerCase.ContainsKey(i) && cold.PerCase[i].StrictOk),
                trainedStrict = ids.Count(i => trained.PerCase.ContainsKey(i) && trained.PerCase[i].StrictOk),
                restoredStrict = ids.Count(i => restored.PerCase.ContainsKey(i) && restored.PerCase[i].StrictOk)
            });
        }
        return rows;
    }

    private static string BucketOf(Panel p, string id) => p.Cases.FirstOrDefault(c => c.Id == id)?.Bucket ?? "не измерено";
    private static string AnswerOf(List<Answer> a, string id) => a.FirstOrDefault(x => x.Id == id)?.Actual ?? "";

    // ── The origin, the reading and the writing ───────────────────────────────────────

    private static object BuildProvenance(string repository, string fixtures)
    {
        var sources = new List<object>();
        foreach (var rel in ProductSources)
        {
            string full = Path.Combine(repository, rel);
            sources.Add(File.Exists(full)
                ? new { source = rel, sha256 = Hash(File.ReadAllBytes(full)), bytes = new FileInfo(full).Length, present = true }
                : (object)new { source = rel, sha256 = "не измерено: файл отсутствует", bytes = 0L, present = false });
        }

        var fixtureFiles = new[]
        {
            "train.json",
            "eval-inputs.json",
            "panel-gold.json",
            Path.Combine("independent-review", "rerun", "training-batch-B.json")
        };
        var fixtureHashes = new List<object>();
        foreach (var rel in fixtureFiles)
        {
            string full = Path.Combine(fixtures, rel);
            fixtureHashes.Add(File.Exists(full)
                ? new { fixture = rel.Replace('\\', '/'), sha256 = Hash(File.ReadAllBytes(full)), bytes = new FileInfo(full).Length, present = true }
                : (object)new { fixture = rel.Replace('\\', '/'), sha256 = "не измерено: файл отсутствует", bytes = 0L, present = false });
        }

        string assemblyLocation = typeof(TranslationMachine).Assembly.Location;
        string assemblySha = "не измерено: расположение сборки недоступно";
        try { if (assemblyLocation.Length > 0 && File.Exists(assemblyLocation)) assemblySha = Hash(File.ReadAllBytes(assemblyLocation)); }
        catch (Exception ex) { assemblySha = "не измерено: " + ex.GetType().Name; }

        return new
        {
            utc = DateTimeOffset.UtcNow,
            pid = Environment.ProcessId,
            runtime = System.Runtime.InteropServices.RuntimeInformation.FrameworkDescription,
            os = System.Runtime.InteropServices.RuntimeInformation.OSDescription,
            architecture = System.Runtime.InteropServices.RuntimeInformation.ProcessArchitecture.ToString(),
            productSources = sources,
            fixtures = fixtureHashes,
            fixtureRoot = fixtures.Replace('\\', '/'),
            translationAssembly = assemblyLocation.Replace('\\', '/'),
            translationAssemblySha256 = assemblySha,
            translationModuleVersionId = typeof(TranslationMachine).Module.ModuleVersionId.ToString(),
            executorModelNote = "модель исполнителя опыта — модель его сессии по умолчанию; обучаемая единица — переводная память продукта, не языковая модель"
        };
    }

    private static T ReadJson<T>(string path)
    {
        if (!File.Exists(path)) throw new FileNotFoundException("не найден обязательный файл набора: " + path, path);
        var text = File.ReadAllText(path, Encoding.UTF8);
        var value = JsonSerializer.Deserialize<T>(text, InJson);
        if (value == null) throw new InvalidOperationException("пустой разбор файла: " + path);
        return value;
    }

    private static void Save(string name, object value)
    {
        string full = Path.Combine(_resultRoot, name);
        Directory.CreateDirectory(Path.GetDirectoryName(full));
        File.WriteAllText(full, JsonSerializer.Serialize(value, OutJson).Replace("\r\n", "\n"), new UTF8Encoding(false));
    }

    private static string Hash(byte[] data) => Convert.ToHexString(SHA256.HashData(data)).ToLowerInvariant();

    private static string HashOfMap(IDictionary<string, string> map)
    {
        var sb = new StringBuilder();
        foreach (var kv in map.OrderBy(k => k.Key, StringComparer.Ordinal)) sb.Append(kv.Key).Append('\u0001').Append(kv.Value).Append('\u0002');
        return Hash(Encoding.UTF8.GetBytes(sb.ToString()));
    }

    // ── Simple data carriers ───────────────────────────────────────────

    private sealed class Panel
    {
        public string SourceLanguage { get; set; }
        public string TargetLanguage { get; set; }
        public string TopicDomain { get; set; }
        public string Direction { get; set; }
        public List<PanelCase> Cases { get; set; } = new();
    }

    private sealed class PanelCase
    {
        public string Id { get; set; }
        public string Bucket { get; set; }
        public string Source { get; set; }
    }

    private sealed class GoldDoc
    {
        public string Normalization { get; set; }
        public List<GoldCase> Cases { get; set; } = new();
    }

    private sealed class GoldCase
    {
        public string Id { get; set; }
        public List<string> Accepted { get; set; } = new();
        public string Action { get; set; }
        public string Object { get; set; }
        public string Mode { get; set; }
        public string Quantity { get; set; }
        public string SecondObject { get; set; }
    }

    private sealed class TrainDoc
    {
        public string SourceId { get; set; }
        public string SourceFixture { get; set; }
        public string SourceSha256 { get; set; }
        public List<TrainLesson> Lessons { get; set; } = new();
    }

    private sealed class TrainLesson
    {
        public string Id { get; set; }
        public string Source { get; set; }
        public string Chosen { get; set; }
    }

    private sealed class Answer
    {
        public string Phase { get; set; }
        public string Id { get; set; }
        public string Bucket { get; set; }
        public string Source { get; set; }
        public bool Success { get; set; }
        public string Error { get; set; }
        public string ErrorCode { get; set; }
        public string Actual { get; set; }
        public string Verdict { get; set; }
        public string SelectedFlow { get; set; }
        public string AdapterId { get; set; }
        public string Summary { get; set; }
        public double ElapsedMs { get; set; }
    }

    private sealed class Handoff
    {
        public string CheckpointPath { get; set; }
        public long CheckpointBytes { get; set; }
        public string CheckpointSha256 { get; set; }
        public string MemoryTrainedSha256 { get; set; }
        public string MemoryColdSha256 { get; set; }
        public int MemoryKeysTrained { get; set; }
        public string OwnerUnitId { get; set; }
        public int PanelCases { get; set; }
        public int WriterPid { get; set; }
    }
}
